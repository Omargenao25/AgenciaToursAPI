# TourSmart RD — Corrección de tiempos de espera en registro y correo

## Síntomas
El navegador mostraba «La solicitud tardó demasiado» en recuperación de contraseña, registro y reenviar/verificar correo. Ese texto lo emite la **Web** al agotar su tiempo de espera al comunicarse con la API; no significa necesariamente que el correo o la contraseña sean incorrectos.

## Causa hallada en código
- `TourSmart.Web/Program.cs`: `AuthApiClient` y `MiCuentaApiClient` tenían timeout de **8 segundos**.
- `CorreoRecuperacionService`: la API puede esperar hasta **20 segundos** por SMTP, más consultas SQL.
- `VerificacionCorreoService`: envío SMTP asíncrono no estaba limitado por un token de cancelación (el `Timeout` de `SmtpClient` no acota `SendMailAsync`).
- Si el envío demora, la Web termina de esperar primero. La operación incluso puede haberse guardado, por lo que repetir registro a ciegas puede terminar en correo/documento duplicado.

## Corrección
- Timeout de 30 segundos para clientes de cuenta `IAuthApiClient` e `IMiCuentaApiClient`; otras peticiones conservan sus límites existentes.
- Límite asíncrono de 12 segundos para el SMTP de verificación. Los errores del envío se registran en la API sin incluir correo, token ni contraseña. **La cuenta creada puede quedar pendiente de verificar** si Gmail no entrega el correo; eso requiere resolver SMTP y usar «Reenviar verificación».
- Script seguro `scripts/Test-TourSmartCorreoDiagnostico.ps1`, solo lectura: GET catálogo API, GET Web, prueba de conexión TCP hacia el SMTP (puerto por defecto 587). La conexión TCP no demuestra que Gmail haya aceptado la clave ni entregado el correo.

## Instalación local
Detener ambas terminales (Ctrl+C). En la rama del rediseño:
```powershell
git status
git switch feature/toursmart-visual-530
git pull --ff-only origin feature/toursmart-visual-530
dotnet build AgenciaToursAPI.sln
dotnet test .\TourSmart.Tests\TourSmart.Tests.csproj
```
Si tu SQL local editado impide actualizar, usar `git stash push -m "Respaldo SQL antes de corregir correo" -- Script-Sql/AgenciaToursDB.sql`, actualizar con `git pull --ff-only` y recuperar con `git stash apply 'stash@{0}'` **solo** después de revisar `git stash list` y confirmar cuál es el respaldo correcto. Nunca borrar `uploads/`; no hacer `reset --hard`.

Iniciar API y Web en terminales separadas:
```powershell
dotnet run --project .\AgenciaToursAPI.csproj --launch-profile http
```
```powershell
dotnet run --project .\TourSmart.Web\TourSmart.Web.csproj --launch-profile http
```
En una tercera terminal:
```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test-TourSmartCorreoDiagnostico.ps1
```

## Diagnóstico posterior
1. Si falla API en localhost:5290, revisar terminal API, cadena de conexión SQL Server, servicio SQL y puerto. No repetir solicitudes de registro mientras API no responda.
2. Si API/Web responden pero SMTP no conecta, revisar internet, DNS, firewall y salida TCP 587 hacia Gmail. No reenviar contraseñas de aplicación por chat.
3. Si SMTP conecta pero no llega el correo: comprobar únicamente **presencia** de `Notifications:SmtpHost`, `Notifications:SmtpUser`, `Notifications:SmtpPassword`, `Notifications:FromEmail`, `EmailVerification:Enabled`, `EmailVerification:PublicBaseUrl` en los secretos locales; no compartir valores privados.
4. Enviar recuperación solo para una **cuenta Cliente existente**, no para una cuenta Administrador si el endpoint solo admite viajeros. La respuesta de recuperación es intencionalmente genérica para no revelar qué cuentas existen.
5. Probar un correo ya registrado y consultar Spam. Si la cuenta fue creada antes del error y está pendiente, usar «Reenviar verificación» en lugar de registrarse de nuevo.
6. Consultar terminal de API para error SMTP (tipo de error) o errores SQL; no compartir contraseñas, tokens de verificación, JWT ni cadenas de conexión.

## Limitaciones
GitHub Actions confirma que compila, pasan los xUnit y publica los artefactos, pero no prueba Gmail ni SQL Server de la PC del usuario. Si SQL está lento o Gmail no es alcanzable, pueden seguir fallando operaciones hasta corregir el entorno.

## Revisión integral de recuperación — fase de depuración (28 nov 2026)

### Causas comprobadas por inspección del repositorio
1. **Tiempo de espera:** el cliente Web antes esperaba 8 s mientras el SMTP de recuperación llegaba a 20 s. En los logs aportados por el usuario, dos llamadas a `POST /api/Recuperacion/solicitar` tardaron aproximadamente 20–21 segundos y devolvieron HTTP 200. Esto es compatible con un timeout de envío de correo, pero **no demuestra por sí solo** que Gmail estuviera caído.
2. **Respuesta engañosamente exitosa:** `RecuperacionController.Solicitar` devuelve HTTP 200 tanto cuando la cuenta no existe como cuando el envío SMTP falla, para evitar enumeración de correos. Un 200 NO garantiza entrega.
3. **Ámbito de la recuperación:** solo se recuperan cuentas de rol `Cliente`. Administradores y Operadores no reciben enlace desde ese endpoint.
4. **Bloqueo posterior al fallo:** el token de recuperación se guarda antes del intento SMTP y se limita a uno cada dos minutos. Si falla, un nuevo intento inmediato recibe 200 sin reenviar el correo. La verificación de correo también registra un token previo al envío y aplica restricciones de frecuencia.
5. **Configuración silenciosa:** falta de credenciales SMTP completas o URL pública válida hace `CorreoRecuperacionService.Configurado=false`; aun así se devuelve 200. Puede haber credenciales separadas `Recovery:...` o reutilizar `Notifications:...`.
6. **SQL Server:** los logs aportados mostraron consultas EF completadas en 15 ms; eso no prueba todas las operaciones SQL, pero hace menos probable que el retardo de 20 s observado se deba al catálogo o a las consultas de fondo.

### Correcciones añadidas en código
- `CorreoRecuperacionService.EnviarAsync`: usa el token de cancelación HTTP enlazado a un límite SMTP explícito de 12 s; registra el tiempo de aceptación por SMTP, timeout o código de fallo SMTP/socket, sin destinatarios ni credenciales.
- `RecuperacionController`: propaga cancelación y registra si la solicitud quedó limitada por intervalo o si falta SMTP/URL. Mantiene respuesta HTTP indistinguible para cuentas existentes/inexistentes.
- `scripts/Test-TourSmartCorreoDiagnostico.ps1`: verifica API, Web, puerto SMTP y **solo presencia** de claves necesarias en User Secrets. No imprime sus valores, no envía correos ni modifica usuarios.
- `TourSmart.Tests/CorreoConfiguracionTests.cs`: pruebas sin red de configuración completa, fallback de notificaciones y URLs válidas.

### Qué sigue pendiente comprobar en la PC del desarrollador
- Si el SMTP configurado existe realmente en el proceso API y utiliza el puerto/salida correcta. Un secreto puede estar en variables de entorno y no aparecer en `user-secrets list`.
- Si Gmail acepta la contraseña **de aplicación** y el remitente autorizado. No usar la contraseña habitual de Gmail ni subir claves al repositorio.
- Si la cuenta destinataria existe y tiene `Rol='Cliente'`, y si no está en la ventana de dos minutos entre envíos. No revelar esto mediante el endpoint público.
- Si el token llega pero acaba en Spam/Promociones; Gmail puede aceptar un mensaje sin asegurar su entrega final.
- Si hay un error en la terminal **API**: buscar las líneas `SMTP de recuperación`, `No fue posible enviar un correo de recuperación` o `Recuperación SMTP deshabilitada` después de un intento. No confundir la búsqueda en el código fuente con los logs de ejecución.
- Confirmar que GitHub Actions termina verde y efectuar prueba real desde equipo con SQL/Gmail configurados.

### Comandos seguros de diagnóstico
```powershell
# Tras actualizar la rama visual y reiniciar API + Web
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test-TourSmartCorreoDiagnostico.ps1

# Comprueba únicamente el puerto; no verifica credenciales ni entrega
Test-NetConnection smtp.gmail.com -Port 587

# Consultas de solo lectura en SSMS, sin mostrar contraseñas ni hashes:
SELECT Rol, CorreoConfirmado, COUNT(*) AS Cuentas
FROM dbo.Usuarios GROUP BY Rol, CorreoConfirmado;
```
No compartir capturas que incluyan emails de clientes, contraseñas, JWT, tokens ni cadenas de conexión.

### Notas de seguridad
No se ha desactivado verificación por correo, ni se han aceptado tokens sin comprobar, ni se han restablecido contraseñas automáticamente. El envío SMTP síncrono en el request sigue siendo una limitación de arquitectura; a futuro conviene una cola persistente/outbox para controlar reintentos reales. El intento fallido puede bloquear un segundo envío durante dos minutos, por lo que no debe repetirse continuamente.
