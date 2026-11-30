# TourSmart RD — Preparación para nube 5.36

## Estado
Esta rama prepara contenedores de Web y API. **No realiza un despliegue, no crea recursos cloud, no migra la base de datos ni habilita usuarios reales.** Las imágenes locales deben probarse y la configuración final dependerá del proveedor.

## Arquitectura objetivo
- Web ASP.NET Core MVC (Dockerfile.web), servicio HTTPS público, 1 instancia inicial.
- API ASP.NET Core 8 (Dockerfile.api), servicio separado; preferir conexión privada Web→API si ambos están en la misma plataforma.
- Azure SQL Database o SQL Server administrado, con respaldos y conexión cifrada. La instancia SQL Server de la laptop NO debe usarse desde producción.
- Almacenamiento persistente para `/app/wwwroot/uploads` de la Web: el controlador ImagenesAdminController escribe allí. Preparar migración de fotos locales antes de activar el sitio. Para escalado a múltiples instancias, sustituir por almacenamiento de objetos.
- SMTP confiable o una API de correo transaccional. Confirmar que el proveedor permite conexiones salientes a Gmail SMTP 587: algunos planes de alojamiento las bloquean.
- Secretos protegidos en la configuración de cada servicio, nunca en GitHub.

## Docker local (solo pruebas de compilación)
Desde la raíz del repositorio:

```powershell
docker build -f Dockerfile.api -t toursmart-api:dev .
docker build -f Dockerfile.web -t toursmart-web:dev .
```

Los contenedores requieren configuración y recursos externos para funcionar; compilar imágenes NO habilita SQL ni los correos. En producción usar `ASPNETCORE_ENVIRONMENT=Production`. Ambos Dockerfiles escuchan en el puerto 8080 del contenedor.

## Variables del servicio API (nombres, NO valores)
- `ConnectionStrings__Conexion` — cadena SQL Server/Azure SQL cifrada, permisos mínimos
- `Jwt__Key` — valor aleatorio fuerte guardado como secreto
- `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpireMinutes`
- `EmailVerification__Enabled=true`
- `EmailVerification__PublicBaseUrl=https://DOMINIO-WEB-REAL`
- `Notifications__SmtpHost`, `Notifications__SmtpPort`, `Notifications__SmtpUser`, `Notifications__SmtpPassword`, `Notifications__FromEmail`
- Configuración adicional que requieran otros servicios de recuperación/notificaciones; comprobar cada clave durante el despliegue

## Variables del servicio Web
- `Api__BaseUrl=https://DOMINIO-API-REAL/` (la Web exige HTTPS en Production)
- `ASPNETCORE_ENVIRONMENT=Production`

En despliegues administrados, configurar cabeceras de proxy confiable, límites de acceso, HTTPS, disponibilidad y almacenamiento de claves Data Protection. Si se utilizan múltiples instancias Web, mover el caché de sesiones JWT a un caché distribuido antes de escalar.

## Bloqueadores antes de activar producción
1. **Datos**: exportar y restaurar base de datos SQL Server de forma segura, aplicar migraciones en entorno de prueba, verificar collation, usuarios y roles. No publicar la base local.
2. **Imágenes**: montar almacenamiento persistente en Web y migrar las fotos existentes.
3. **Sesiones**: hoy usan IMemoryCache en Web; reinicios invalidan sesiones, y varias réplicas no comparten caché. Definir persistencia de Data Protection y sesiones.
4. **Correo**: verificar envío transaccional desde proveedor. No basta con que SMTP funcione en la laptop.
5. **Seguridad**: DNS, HTTPS, secretos, configuración de proxy, copias de seguridad, vigilancia de costos, pruebas de autenticación/roles, protección de endpoints, pruebas de carga y revisión de datos personales.
6. **Comportamiento en producción**: pruebas reales de registro, verificación, recuperación, tours, reservas, pagos, subida de imágenes y tareas automáticas.
7. **Disponibilidad**: elegir plan que no suspenda servicios por inactividad. Los planes gratis de algunas plataformas pueden dormir; 24/7 no equivale a garantía 100 % sin interrupciones.

## Orden recomendado
1. Validar `dotnet build AgenciaToursAPI.sln` y `dotnet test TourSmart.Tests/TourSmart.Tests.csproj`, construir contenedores.
2. Elegir proveedor, región, presupuesto y base de datos; preparar un entorno de staging sin datos reales.
3. Desplegar base SQL administrada y restaurar una copia de prueba.
4. Desplegar API con secretos del entorno y acceso cifrado a SQL.
5. Desplegar Web conectada a API, almacenamiento y Data Protection.
6. Sustituir las URLs de desarrollo por dominios estables HTTPS, configurar correo y probar desde móvil.
7. Tras respaldos y checklist de seguridad, promover a producción.

## Estado de pruebas
Archivos preparados en GitHub; no se ejecutaron Docker, tests ni un despliegue en este entorno. No realizar cambios manuales irreversibles en la base local.
