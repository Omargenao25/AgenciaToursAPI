using System.ComponentModel.DataAnnotations;

namespace AgenciaToursAPI.Models;

public sealed class MensajeSoporte
{
    public long Id { get; set; }
    public int TicketSoporteId { get; set; }
    public TicketSoporte TicketSoporte { get; set; } = null!;
    public int AutorUsuarioId { get; set; }
    public Usuario AutorUsuario { get; set; } = null!;
    public bool EsPersonal { get; set; }
    [Required, MaxLength(3000)]
    public string Contenido { get; set; } = "";
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
}
