# TourSmart RD — Auditoría de estabilización (4 días)

Fecha de revisión: 2026-12-04. Rama auditada: `upgrade/toursmart-net10`.
Revisión estática de controladores API, servicios de correo, pagos, vencimientos, recordatorios, MVC, configuración y tests. **No equivale a una prueba end-to-end ni a certificar ausencia de fallos.**

## Correcciones implementadas en esta rama

1. **Activación de correo independiente de SMTP:** `VerificacionCorreoService.ConfirmarAsync` ya no exige que el servidor SMTP, la contraseña de envío o la URL pública sigan configurados después de emitir el token. Sí exige `EmailVerification:Enabled=true`, token válido/no consumido/no expirado, usuario de rol Cliente y transacción SQL. Envío y reenvío conservan su política de configuración. Se añadieron pruebas de configuración.
2. **Identidad de cliente consistente:** `UsuariosController.PutUsuario` impide que un administrador cambie `Usuarios.Correo` de una cuenta vinculada a `ClienteId` sin actualizar `Clientes.Correo` y repetir la verificación. Permite conservar la dirección existente y editar el nombre. Requiere flujo dedicado si posteriormente se desea permitir cambio de correo.
3. **CI:** activada la compilación y las pruebas de la rama de auditoría.

## Riesgos confirmados que todavía NO están resueltos

**P0 — antes de alojar clientes reales**
- El frontend almacena JWT de sesión en `IMemoryCache` (`TourSmart.Web/Program.cs` y `CuentaController.cs`). Un reinicio invalida sesiones y el despliegue con varias instancias no las comparte. Requiere almacenamiento distribuido o rediseño antes de escalar.
- Las imágenes se escriben en `wwwroot/uploads/tours` y `wwwroot/uploads/portada` (`ImagenesAdminController.cs`, `PortadaAdminController.cs`). En un alojamiento efímero, un redeploy puede perderlas. Configurar almacenamiento persistente, migrar las imágenes y verificar respaldos.
- `VencimientoReservasService` y `RecordatoriosExcursionesService` corren como BackgroundService en la API. Si el alojamiento se duerme, los vencimientos y avisos pueden ejecutarse tarde. El App Service F1 que se intentó no garantiza ejecución continua; elegir un scheduler externo/plan siempre activo para uso real.
- `Program.cs` usa `UseSqlServer` sin una política de reintentos Azure SQL. Azure SQL Serverless puede hacer pausa y las primeras conexiones fallar. **No agregar `EnableRetryOnFailure` sin reestructurar las transacciones manuales** (`BeginTransactionAsync`): EF retrying execution strategy exige agrupar la unidad transaccional en `CreateExecutionStrategy().ExecuteAsync`.
- El despliegue Azure App Service F1 falló por cuota cero; no se debe afirmar que Web/API ya están publicados. Verificar disponibilidad/costo del proveedor, SMTP saliente, HTTPS, variables de entorno, límites y acceso de IP al SQL.
- Las llamadas de SMTP y las notificaciones requieren pruebas con un proveedor real. La aceptación del servidor de correo no garantiza entrega.

**P1 — regresión funcional y coherencia**
- `UsuariosController.PutUsuario` ahora rechaza explícitamente editar el correo de viajeros vinculados; crear un flujo de cambio con reverificación si es requisito.
- `NotificacionesReservaService` y `NotificacionesAdelantoService`: probar escenarios de correo tras transacciones, y reintentos sin mensajes duplicados.
- `RecordatoriosExcursionesService` usa `Reminders:Enabled`, `Notifications:Enabled`, `Reminders:HoursBefore` y la hora civil de RD. Asegurar configuración y pruebas de ventanas de tiempo.
- Las 29 pruebas previas cubren una fracción de escenarios; faltan pruebas de integración SQL de reservas bajo concurrencia, roles y comprobantes reales.
- Confirmar que 26 registros EF y 18 tablas de Azure SQL siguen iguales, **sin correr migraciones otra vez automáticamente**.

## Guion de aceptación para la entrega
1. `dotnet restore AgenciaToursAPI.sln`
2. `dotnet build AgenciaToursAPI.sln --configuration Release`
3. `dotnet test TourSmart.Tests/TourSmart.Tests.csproj --configuration Release`
4. `dotnet package list --project AgenciaToursAPI.csproj --vulnerable --include-transitive`
5. Probar registro, link de activación de uso único, expiración, reenvío, inicio de sesión, restablecimiento de clave, roles y denegaciones cruzadas.
6. Probar reserva sin cupos, dos reservas concurrentes al último cupo, informe de comprobante válido/duplicado, aprobación/rechazo, adelanto 30%, cancelación, reembolso y cierre operativo.
7. Confirmar que un tour confirmado próximo genera máximo un recordatorio y que el servicio reacciona correctamente a cancelaciones y ventanas vencidas.
8. Probar carga y persistencia de fotos tras reinicio/redeploy; refrescar páginas y verificar diseño en móvil.
9. Probar entorno cloud real desde red distinta, con URL HTTPS estable y base SQL autorizada, sin usar datos de clientes.
10. Ejecutar respaldo y documentar cómo restaurar SQL y uploads. Volver a probar después del despliegue.

No se han realizado escrituras a Azure SQL ni despliegues desde esta auditoría.
