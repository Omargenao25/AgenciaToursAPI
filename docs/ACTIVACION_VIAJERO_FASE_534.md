# TourSmart RD — Fase 5.34: activación del viajero después del registro

## Problema detectado
- Después de crear cuenta, `MiCuentaWebController.Registro` redirigía inmediatamente al login con una notificación pequeña, sin explicar el paso obligatorio de verificación.
- `AuthController.Login` devolvía 401 tanto para credenciales incorrectas como para credenciales **correctas con correo pendiente de verificar**.
- `AuthApiClient.LoginAsync` descartaba todo 401 y devolvía `null`; `CuentaController.Acceder` lo traducía a «Correo o contraseña incorrectos». Por eso viajeros registrados pensaban que habían escrito mal la contraseña.
- El login no tenía una ruta destacada hacia las instrucciones de activación, aunque el enlace de reenvío existía.

## Solución implementada
1. **API:** cuando correo+contraseña son correctos pero el rol Cliente requiere verificar, responde `403 Forbidden` con código `CORREO_NO_VERIFICADO`. Las credenciales incorrectas permanecen como `401 Unauthorized`, sin revelar la existencia de una cuenta a quien no conozca su contraseña. **No se emite JWT** si el correo no está confirmado.
2. **Web:** el cliente de autenticación conserva el código HTTP de la respuesta; `CuentaController.Acceder` distingue un 403 de un 401 y envía al viajero a la pantalla de activación. El login solo se permite cuando ya existe `CorreoConfirmado=true`.
3. **Registro:** el éxito `201 Created` abre `/viajero/verificacion-pendiente` en lugar de ir al login. El formulario advierte claramente antes de registrarse que es obligatorio verificar.
4. **Nueva pantalla:** instrucciones en 3 pasos, revisar Spam/Promociones, enlace con vigencia de 30 minutos, botón de «No recibí el correo» para ir a reenvío y enlace a login después de verificar.
5. **Diseño:** componentes responsive en el CSS premium, sin cambios SQL ni migraciones.

## Qué no cambia
- El endpoint de reenvío conserva una respuesta genérica para evitar enumerar emails; enviar una solicitud de reenvío **no garantiza** que SMTP haya entregado el mensaje.
- No se activa ninguna cuenta sin consumir un token válido. No se elimina la restricción de 2 minutos entre envíos ni la de 5 solicitudes diarias; tampoco se implementa acceso provisional.
- La recuperación de contraseña sigue siendo un flujo diferente y no debe usarse para activar una cuenta pendiente.
- La configuración Gmail, su contraseña de aplicación y la conectividad SMTP todavía necesitan una prueba real en la PC.

## Probar en entorno aislado
1. Detén API y Web con Ctrl+C; revisa `git status`. Conserva cambios SQL y fotografías locales.
2. Actualiza la rama visual:
```powershell
git switch feature/toursmart-visual-530
git pull --ff-only origin feature/toursmart-visual-530
dotnet build AgenciaToursAPI.sln
dotnet test .\TourSmart.Tests\TourSmart.Tests.csproj
```
Si SQL editado bloquea el pull, respáldalo con `git stash push -m "SQL antes activacion viajero" -- Script-Sql/AgenciaToursDB.sql`, actualiza y recupera el respaldo correcto solo tras comprobar `git stash list`; si hay conflictos, detente. No uses `reset --hard` ni `clean -fd`.
3. Inicia API y Web en terminales separadas.
4. Con un correo **de prueba** accesible y un documento ficticio admitido por la base de demo, crea una cuenta nueva: debería mostrar **Activa tu cuenta**, no login.
5. Antes de confirmar, intenta ingresar con las credenciales correctas: debería ir a instrucciones de activación. Intenta clave incorrecta: debe dar el error normal, sin revelar estado pendiente.
6. Abre el enlace de verificación enviado por SMTP (enlace de un solo uso); confirma y después intenta login: debe funcionar.
7. Si el correo no llega, espera al menos 2 minutos y prueba «No recibí el correo»; revisar API + Gmail en entorno local. Un 200 en reenvío no garantiza entrega.
8. Prueba también cuenta verificada, cuenta inexistente y administrador para verificar que conservan su comportamiento.
9. Comprueba navegación móvil y foco con teclado en la pantalla nueva.

## Validación automática
GitHub Actions compila, ejecuta xUnit y publica Web/API. No entrega correos reales ni ejecuta el navegador con usuarios de prueba; esas verificaciones deben efectuarse localmente antes de fusionar a la rama estable.
