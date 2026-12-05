# Centro de Ayuda y Reclamaciones — TourSmart RD

Implementación v1 (2026-12-04) en rama `feature/toursmart-centro-ayuda-538`.

## Accesos
- Viajero autenticado: menú **Ayuda**, ruta `/ayuda`. Crear consulta, reclamación o sugerencia; vincular opcionalmente una reserva propia; leer y responder sus casos.
- Administrador/Operador: **Atención al cliente**, ruta `/ayuda`. Ver bandeja, leer conversaciones, responder y cambiar estado.
- Estados: `Abierta`, `EnRevision`, `Respondida`, `Cerrada`. No se puede responder a casos cerrados; un operador puede reabrirlos.

## Seguridad
- API bajo JWT y `[Authorize]`. La autoría se obtiene del token, jamás de campos de formulario.
- Un viajero solo puede consultar su historial y los tickets cuyo `ClienteUsuarioId` coincida con su identidad.
- El identificador opcional de reserva debe corresponder al `ClienteId` vinculado a la cuenta.
- Solo personal autorizado accede a la bandeja y actualiza estados.
- POST del frontend exige antiforgery y controles de longitud; texto mostrado por Razor se codifica, sin HTML arbitrario.
- El módulo no modifica `Reservas`, `PagosReserva` ni `ReembolsosReserva`.

## Migración
Archivo `Migrations/20261204221500_CentroAyudaTickets.cs` añade `TicketsSoporte` y `MensajesSoporte`, índices y claves ajenas. Snapshot actualizado.

**No ejecutar directamente en Azure antes de respaldar la base y comprobar en un SQL Server de desarrollo.** Para revisión local:
```powershell
dotnet build AgenciaToursAPI.sln -c Release
dotnet test TourSmart.Tests/TourSmart.Tests.csproj -c Release
dotnet ef migrations list --project AgenciaToursAPI.csproj
dotnet ef migrations script 20261120234000_DatosSalidaExcursiones 20261204221500_CentroAyudaTickets --project AgenciaToursAPI.csproj --output soporte-review.sql
```
Inspeccionar el SQL resultante antes de aplicarlo. No ejecutar `database update` apuntando a Azure de forma accidental.

## Pruebas manuales obligatorias antes de fusionar
1. Cliente A crea consulta vinculada a su reserva: 201; ve su ticket y mensaje.
2. Cliente A intenta vincular reserva de B: 400.
3. Cliente B intenta GET `/api/soporte/{id}` del cliente A: 404.
4. Cliente B intenta responder a ticket A: 404; no se crea ningún mensaje.
5. Cliente no puede acceder a `/api/soporte/bandeja` ni a cambio de estado: 403.
6. Personal puede listar, responder y cerrar ticket; al responder queda `Respondida`.
7. Ticket cerrado rechaza nuevos mensajes: 409; personal puede reabrirlo.
8. Validar campos vacíos, textos muy largos, CSRF, recarga en teléfono y múltiples solicitudes.
9. Confirmar que los módulos de pagos, reservas y correos conservan sus pruebas.

## Límites deliberados
Sin adjuntos, chat en tiempo real ni correos de alerta en la primera versión. Las respuestas se consultan dentro de la plataforma. La API necesita una base migrada para operar el módulo. El alojamiento cloud sigue pendiente.
