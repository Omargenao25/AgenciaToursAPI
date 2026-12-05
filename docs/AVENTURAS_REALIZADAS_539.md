# Fase 5.39 — Nuestras aventuras realizadas

## Objetivo
Separar la vitrina comercial de TourSmart RD del historial público de excursiones que **sí** se realizaron.

## Rutas
- `/tours` — solo salidas con fecha/hora de inicio futuras; pueden figurar agotadas, sin reservar si no hay cupos.
- `/aventuras` — exclusivamente tours con `Estado == "Finalizado"` **y** `CerradoOperativo == true`.
- `/tours/{id}` — detalles. Si es histórico, no muestra precio actual, cupos ni botón para reservar.

No se altera la API ni se añaden tablas: `CerradoOperativo` ya viene del endpoint `GET /api/Tours` y se calcula a partir de `CierresOperativosTour`. El estado `Finalizado` se determina según la hora civil de Santo Domingo y `FechaFin`.

## Por qué no aparecen todos los tours pasados
La fecha pasada no significa que una excursión realmente se llevó a cabo. Para no presentar como realizados tours cancelados o sin operación, esta v1 exige cierre operativo. El cierre operativo se registra desde las herramientas administrativas existentes. Los tours antiguos sin cierre no aparecen ni como próximas experiencias ni como aventuras realizadas. No se fabrican entradas históricas.

## Pruebas
1. Crear tour futuro: debe figurar en `/tours` y no en `/aventuras`.
2. Fecha pasada sin cierre: no anunciarlo como realizado.
3. Tour finalizado y con cierre operativo: visible en `/aventuras`, sin botón de reserva.
4. Tour en curso, aunque tenga cierre: no anunciar como completado.
5. Futuro sin cupos: aparecer como agotado, sin posibilidad de reservar.
6. Verificar pestañas, enlaces desde Inicio, footer y versión móvil.
7. Ejecutar `dotnet build AgenciaToursAPI.sln -c Release` y `dotnet test TourSmart.Tests/TourSmart.Tests.csproj -c Release`.

La galería usa la foto de tour o destino existente, **no** afirma que sea una foto auténtica de la salida ya realizada. No se requiere SQL nuevo ni ejecutar EF migrations.
