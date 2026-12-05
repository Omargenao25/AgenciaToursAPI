using System.ComponentModel.DataAnnotations;

namespace TourSmart.Web.Models;

public sealed class TicketSoporteItem
{
    public int Id { get; set; }
    public string Tipo { get; set; } = "";
    public string Asunto { get; set; } = "";
    public string Estado { get; set; } = "";
    public int? ReservaId { get; set; }
    public string Cliente { get; set; } = "";
    public DateTime CreadoUtc { get; set; }
    public DateTime ActualizadoUtc { get; set; }
}

public sealed class MensajeSoporteItem
{
    public long Id { get; set; }
    public string Contenido { get; set; } = "";
    public bool EsPersonal { get; set; }
    public string Autor { get; set; } = "";
    public DateTime CreadoUtc { get; set; }
}

public sealed class TicketSoporteDetalle : TicketSoporteItem
{
    public List<MensajeSoporteItem> Mensajes { get; set; } = new();
}

public sealed class NuevoTicketSoporte
{
    [Required, RegularExpression("^(Consulta|Reclamacion|Sugerencia)$")]
    public string Tipo { get; set; } = "Consulta";
    [Required, StringLength(120, MinimumLength = 5)]
    public string Asunto { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 10)]
    public string Mensaje { get; set; } = "";
    [Range(1, int.MaxValue)]
    public int? ReservaId { get; set; }
}

public sealed class RespuestaTicketSoporte
{
    [Required, StringLength(3000, MinimumLength = 1)]
    public string Mensaje { get; set; } = "";
}
