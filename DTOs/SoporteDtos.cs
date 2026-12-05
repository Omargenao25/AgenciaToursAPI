using System.ComponentModel.DataAnnotations;

namespace AgenciaToursAPI.DTOs;

public sealed class CrearTicketSoporteDto
{
    [Required, RegularExpression("^(Consulta|Reclamacion|Sugerencia)$")]
    public string Tipo { get; set; } = "Consulta";
    [Required, StringLength(120, MinimumLength = 5)]
    public string Asunto { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 10)]
    public string Mensaje { get; set; } = "";
    public int? ReservaId { get; set; }
}

public sealed class ResponderTicketSoporteDto
{
    [Required, StringLength(3000, MinimumLength = 1)]
    public string Mensaje { get; set; } = "";
}

public sealed class EstadoTicketSoporteDto
{
    [Required, RegularExpression("^(Abierta|EnRevision|Respondida|Cerrada)$")]
    public string Estado { get; set; } = "";
}
