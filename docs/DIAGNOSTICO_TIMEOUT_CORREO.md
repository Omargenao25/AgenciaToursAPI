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
