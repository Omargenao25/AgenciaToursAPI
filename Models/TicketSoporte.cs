using System.ComponentModel.DataAnnotations;

namespace AgenciaToursAPI.Models;

public sealed class TicketSoporte
{
    public int Id { get; set; }
    public int ClienteUsuarioId { get; set; }
    public Usuario ClienteUsuario { get; set; } = null!;
    public int? ReservaId { get; set; }
    public Reserva? Reserva { get; set; }

    [Required, MaxLength(20)]
    public string Tipo { get; set; } = "Consulta";
    [Required, MaxLength(120)]
    public string Asunto { get; set; } = "";
    [Required, MaxLength(20)]
    public string Estado { get; set; } = "Abierta";
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoUtc { get; set; } = DateTime.UtcNow;
    public List<MensajeSoporte> Mensajes { get; set; } = new();
}
