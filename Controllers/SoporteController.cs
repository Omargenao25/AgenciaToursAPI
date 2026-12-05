using System.Data;
using System.Security.Claims;
using AgenciaToursAPI.Data;
using AgenciaToursAPI.DTOs;
using AgenciaToursAPI.Models;
using AgenciaToursAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AgenciaToursAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/soporte")]
public sealed class SoporteController(ApplicationDbContext db) : ControllerBase
{
    private int? UsuarioId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    private bool EsPersonal => User.IsInRole(Roles.Administrador) || User.IsInRole(Roles.Operador);

    // Entregamos solo datos necesarios; no exponemos información de otros usuarios ni tokens.
    private static object Resumen(TicketSoporte t) => new
    {
        t.Id, t.Tipo, t.Asunto, t.Estado, t.ReservaId, t.CreadoUtc, t.ActualizadoUtc
    };

    [Authorize(Roles = Roles.Cliente)]
    [HttpGet("mis-tickets")]
    public async Task<IActionResult> MisTickets(CancellationToken ct)
    {
        var id = UsuarioId();
        if (id is null) return Unauthorized();
        var items = await db.TicketsSoporte.AsNoTracking()
            .Where(t => t.ClienteUsuarioId == id)
            .OrderByDescending(t => t.ActualizadoUtc)
            .Take(100)
            .Select(t => new { t.Id, t.Tipo, t.Asunto, t.Estado, t.ReservaId, t.CreadoUtc, t.ActualizadoUtc })
            .ToListAsync(ct);
        return Ok(items);
    }

    [Authorize(Roles = Roles.Personal)]
    [HttpGet("bandeja")]
    public async Task<IActionResult> Bandeja(CancellationToken ct)
    {
        var items = await db.TicketsSoporte.AsNoTracking()
            .OrderBy(t => t.Estado == "Cerrada" ? 1 : 0)
            .ThenByDescending(t => t.ActualizadoUtc)
            .Take(200)
            .Select(t => new
            {
                t.Id, t.Tipo, t.Asunto, t.Estado, t.ReservaId, t.CreadoUtc, t.ActualizadoUtc,
                Cliente = t.ClienteUsuario.Nombre
            }).ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var usuarioId = UsuarioId();
        if (usuarioId is null) return Unauthorized();
        var item = await db.TicketsSoporte.AsNoTracking()
            .Where(t => t.Id == id && (EsPersonal || t.ClienteUsuarioId == usuarioId))
            .Select(t => new
            {
                t.Id, t.Tipo, t.Asunto, t.Estado, t.ReservaId, t.CreadoUtc, t.ActualizadoUtc,
                Cliente = t.ClienteUsuario.Nombre,
                Mensajes = t.Mensajes.OrderBy(m => m.CreadoUtc).ThenBy(m => m.Id)
                    .Select(m => new { m.Id, m.Contenido, m.EsPersonal, m.CreadoUtc, Autor = m.AutorUsuario.Nombre })
            }).SingleOrDefaultAsync(ct);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Roles = Roles.Cliente)]
    [EnableRateLimiting("registro")]
    [HttpPost("mis-tickets")]
    public async Task<IActionResult> Crear(CrearTicketSoporteDto dto, CancellationToken ct)
    {
        var usuarioId = UsuarioId();
        if (usuarioId is null) return Unauthorized();
        var cuenta = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == usuarioId && u.Rol == Roles.Cliente && u.ClienteId != null)
            .Select(u => new { u.ClienteId }).SingleOrDefaultAsync(ct);
        if (cuenta?.ClienteId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(dto.Asunto) || dto.Asunto.Trim().Length < 5 ||
            string.IsNullOrWhiteSpace(dto.Mensaje) || dto.Mensaje.Trim().Length < 10)
            return BadRequest("Asunto y mensaje deben contener texto válido.");

        // Una reserva opcional debe pertenecer al mismo cliente autenticado.
        if (dto.ReservaId is int reservaId &&
            !await db.Reservas.AnyAsync(r => r.Id == reservaId && r.ClienteId == cuenta.ClienteId.Value, ct))
            return BadRequest("La reserva seleccionada no pertenece a tu cuenta.");

        var ahora = DateTime.UtcNow;
        var ticket = new TicketSoporte
        {
            ClienteUsuarioId = usuarioId.Value,
            ReservaId = dto.ReservaId,
            Tipo = dto.Tipo,
            Asunto = dto.Asunto.Trim(),
            Estado = "Abierta",
            CreadoUtc = ahora,
            ActualizadoUtc = ahora,
            Mensajes = new List<MensajeSoporte>
            {
                new() { AutorUsuarioId = usuarioId.Value, EsPersonal = false,
                    Contenido = dto.Mensaje.Trim(), CreadoUtc = ahora }
            }
        };
        db.TicketsSoporte.Add(ticket);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, Resumen(ticket));
    }

    [EnableRateLimiting("registro")]
    [HttpPost("{id:int}/responder")]
    public async Task<IActionResult> Responder(int id, ResponderTicketSoporteDto dto, CancellationToken ct)
    {
        var usuarioId = UsuarioId();
        if (usuarioId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(dto.Mensaje)) return BadRequest("Escribe un mensaje.");

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var ticket = await db.TicketsSoporte
            .FromSqlInterpolated($"SELECT * FROM dbo.TicketsSoporte WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}")
            .SingleOrDefaultAsync(ct);
        if (ticket is null || (!EsPersonal && ticket.ClienteUsuarioId != usuarioId.Value))
            return NotFound();
        if (ticket.Estado == "Cerrada")
            return Conflict("El caso está cerrado. Abre uno nuevo si necesitas más ayuda.");

        var personal = EsPersonal;
        db.MensajesSoporte.Add(new MensajeSoporte
        {
            TicketSoporteId = id, AutorUsuarioId = usuarioId.Value,
            EsPersonal = personal, Contenido = dto.Mensaje.Trim(), CreadoUtc = DateTime.UtcNow
        });
        ticket.Estado = personal ? "Respondida" : "Abierta";
        ticket.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return NoContent();
    }

    [Authorize(Roles = Roles.Personal)]
    [HttpPost("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, EstadoTicketSoporteDto dto, CancellationToken ct)
    {
        var ticket = await db.TicketsSoporte.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null) return NotFound();
        ticket.Estado = dto.Estado;
        ticket.ActualizadoUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
