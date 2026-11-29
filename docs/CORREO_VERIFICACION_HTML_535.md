# TourSmart RD — Correo HTML y enlace de verificación (fase 5.35)

## Qué cambia
- El correo de activación usa un diseño HTML responsive con botón **Confirmar mi correo**, enlace de respaldo y alternativa de texto.
- El nombre del viajero y la URL se codifican antes de incluirse en el HTML.
- El formulario de confirmación existente conserva el antiforgery y confirma el token con POST en la API.
- Después de confirmar se muestra una pantalla de éxito y se permite iniciar sesión.
- No se cambia la caducidad de 30 minutos, el uso único ni los límites de reenvío de 2 minutos y 5 por día.

## Importante: la URL pública se configura en el servidor, no en el correo
La captura recibida mostraba `http://localhost:5291/...`. Desde otro teléfono, localhost apunta al teléfono, no al servidor.
El botón nuevo utiliza exactamente `EmailVerification:PublicBaseUrl`: **debe apuntar a la Web, no a la API** y ser accesible desde el dispositivo del viajero.

- Para pruebas en **la misma PC**, `http://localhost:5291` sirve solo dentro de la PC.
- Para clientes desde otros dispositivos o internet, configura el sitio web con **HTTPS público**, por ejemplo `https://TU-DOMINIO-REAL`, y usa esa URL real. El ejemplo NO es un dominio desplegado.
- Las solicitudes hechas con enlaces antiguos continuarán apuntando a localhost. Solicita un nuevo enlace luego de configurar la URL.
- Si no hay dominio/despliegue HTTPS, no se puede prometer verificación desde móviles externos. No se debe cambiar a un IP HTTP público para evitar exponer tokens.

En el equipo del desarrollador, configura User Secrets o una variable de entorno **del proceso API**, por ejemplo:

```powershell
# Ejemplo: reemplazar por una URL HTTPS real donde TourSmart.Web ya esté desplegada.
$env:EmailVerification__PublicBaseUrl = "https://TU-DOMINIO-REAL"
```

Mantén las credenciales SMTP fuera del repositorio. Las configuraciones existentes `EmailVerification:Enabled` y `Notifications:...` deben seguir presentes; no compartas secretos, capturas de tokens ni contraseñas.

## Verificación manual
1. Actualizar rama, detener y volver a iniciar la API y la Web para cargar el código y la configuración.
2. Ejecutar `dotnet build AgenciaToursAPI.sln` y `dotnet test .\TourSmart.Tests\TourSmart.Tests.csproj`.
3. Registrar un viajero de prueba o solicitar reenvío tras esperar 2 minutos (máximo 5 envíos/día).
4. Abrir el nuevo mensaje en Gmail desde un teléfono **que realmente pueda abrir la URL pública**.
5. Pulsar el botón; confirmar desde el formulario, comprobar pantalla de éxito e iniciar sesión.
6. Reutilizar el enlace: debe rechazarse; verificar también enlace expirado y botón de reenvío.
7. Comprobar Spam y logs SMTP si no llega el correo. La aceptación SMTP no garantiza entrega.

## Seguridad y limitaciones
La pantalla GET de éxito solo se abre después del POST satisfactorio mediante TempData; entrar directamente redirige a la pantalla de activación. No se ha probado Gmail, SQL Server ni una URL pública desde esta integración: son pruebas pendientes del entorno real.
