using System.ComponentModel.DataAnnotations;

namespace AgenciaToursAPI.Models;

/// <summary>Empresa que utiliza TourSmart como espacio de trabajo independiente.</summary>
public sealed class Agencia
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    // Identificador estable para URL y selección de agencia.
    [Required, MaxLength(80)]
    [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Estado { get; set; } = "Activa";

    public DateTime CreadaUtc { get; set; } = DateTime.UtcNow;

    public ICollection<UsuarioAgencia> Membresias { get; set; } = new List<UsuarioAgencia>();
}
