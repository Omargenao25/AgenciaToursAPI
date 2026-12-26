# ADR-001 — Evolución de TourSmart RD a SaaS multiagencia

**Estado:** Propuesto para revisión técnica  
**Rama:** `feature/toursmart-saas-v2`  
**Base:** `upgrade/toursmart-net10` (`eb6cc231ad8505b0f583e5eba89ddf2c69de686e`)

## Contexto

TourSmart RD nació como sistema para una agencia turística, con ASP.NET Core Web MVC, API REST, EF Core y SQL Server. El código actual utiliza roles globales de usuario y las entidades operativas no contienen una identidad de agencia obligatoria. Por tanto, no es todavía seguro ofrecer una única instancia a empresas distintas.

## Decisión arquitectónica inicial

1. Mantener el monolito modular .NET (Web MVC + API) mientras se construye la base SaaS.
2. Usar una base SQL Server compartida y aislamiento lógico por `AgenciaId` para la primera versión comercial. Revisar esta elección cuando se conozcan requisitos contractuales o de cumplimiento.
3. Separar la identidad global (`Usuario`) de la membresía a empresas (`UsuarioAgencia`), con rol y estado de membresía independientes.
4. Crear un `TenantContext` de alcance por solicitud. La agencia activa debe validarse contra membresías/permisos del usuario autenticado. **Nunca** confiar en un `AgenciaId` de un DTO, query string o cabecera no validada.
5. Todo recurso privado (tours, reservas, clientes, pagos, comprobantes, tickets, reportes, guías, transportes, configuraciones y archivos) debe pertenecer de forma verificable a una agencia. Definir expresamente si los catálogos geográficos son globales o privados.
6. Aplicar una estrategia de defensa en profundidad: filtros de consulta EF Core, verificación de pertenencia en servicios/controladores, restricciones SQL con claves compuestas cuando proceda, índices por `AgenciaId` y pruebas de aislamiento de lectura **y escritura**.
7. No activar filtros globales que oculten los datos históricos antes de migrar la base existente de forma recuperable.
8. Conservar intacta la aplicación actualmente desplegada. Desarrollar y probar la migración en una base de datos clonada y con datos no sensibles.

## Secuencia de migración propuesta

- **M0 — Baseline:** respaldo/restauración verificada, inventario de tablas y dependencias; pruebas existentes en verde.
- **M1 — Estructura:** incorporar `Agencia`, `UsuarioAgencia`, permisos y contexto de agencia, sin exigir aún columna `AgenciaId` en todos los recursos.
- **M2 — Backfill:** crear agencia legado/demo y asignar de forma controlada los registros existentes. Auditar filas sin asignar y relaciones cruzadas.
- **M3 — Enforcement:** agregar restricciones, índices y claves extranjeras por agencia; activar servicios y filtros. Rechazar solicitudes sin agencia validada.
- **M4 — Seguridad:** pruebas de cambio de tenant, IDOR, consultas/exports, subida/descarga de archivos, background jobs y autenticación.
- **M5 — Piloto:** dos agencias ficticias; prueba end-to-end de operaciones simultáneas y rollback ejercitado.

## Bloqueadores para el primer piloto SaaS

| ID | Prioridad | Trabajo | Criterio de aceptación |
|---|---|---|---|
| TS-001 | P0 | Baseline y respaldo | Restore funcional y pruebas registradas. |
| TS-002 | P0 | Modelo Agencia + UsuarioAgencia | Un usuario puede tener roles distintos por agencia. |
| TS-003 | P0 | TenantContext validado | Tenant de petición ausente o no autorizado = denegación. |
| TS-004 | P0 | Migración de datos legado | Cero relaciones de negocio sin tenant y cero cruces entre empresas. |
| TS-005 | P0 | Consulta y escritura aisladas | APIs y reportes no exponen datos de otra agencia. |
| TS-006 | P0 | Aislamiento de pagos y comprobantes | No se pueden aprobar, descargar ni relacionar recursos de otra agencia. |
| TS-007 | P0 | Pruebas de aislamiento automatizadas | Lectura/escritura y roles cruzados entre dos agencias denegados. |
| TS-008 | P1 | Sesiones distribuidas/seguras | Reinicios o escalado no invalidan/filtran sesiones de forma inesperada. |
| TS-009 | P1 | Archivos persistentes privados | Comprobantes y uploads aislados, respaldados y no expuestos públicamente. |
| TS-010 | P1 | Jobs y correo confiables | Procesamiento sin duplicados entre instancias y colas observables. |
| TS-011 | P1 | Health checks y monitoreo | Despliegue con métricas, logs sin secretos y alertas útiles. |
| TS-012 | P1 | CI de SaaS | Build, tests de aislamiento, análisis de dependencias y migraciones en entorno de ensayo. |

## Riesgos identificados en la revisión estática

- `Controllers/UsuariosController.cs` utiliza el rol global `Administrador` para enumerar usuarios.
- `Controllers/ToursController.cs` expone el listado global de tours como endpoint anónimo.
- `Controllers/ReportesFinancierosController.cs` agrega pagos sin filtro de agencia.
- `TourSmart.Web/Program.cs` almacena JWT de sesión en `IMemoryCache`.
- `Services/VencimientoReservasService.cs` y `Services/RecordatoriosExcursionesService.cs` se ejecutan dentro de la API.
- Los controladores de reservas y pagos ya contienen transacciones `Serializable` y bloqueos SQL; deben conservarse y adaptarse, no descartarse.

**Alcance de la auditoría:** inspección estática de fuentes en GitHub. No se han ejecutado pruebas ni modificado infraestructura. Este ADR no constituye certificación de seguridad.

## Reglas de colaboración

- Toda modificación funcional debe pasar por PR, revisión de código y CI.
- Nunca registrar secretos ni datos reales de clientes en Git.
- No realizar migraciones destructivas en producción sin respaldo, ensayo de restauración y plan de rollback.
- No desplegar automáticamente la rama SaaS sobre el servicio de la versión académica.
