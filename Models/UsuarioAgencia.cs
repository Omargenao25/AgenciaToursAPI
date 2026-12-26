using System.ComponentModel.DataAnnotations;

namespace AgenciaToursAPI.Models;

/// <summary>Relacion entre una identidad global y una agencia, con permisos independientes.</summary>
public sealed class UsuarioAgencia
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public int AgenciaId { get; set; }
    public Agencia Agencia { get; set; } = null!;

    [Required, MaxLength(25)]
    public string Rol { get; set; } = "Operador";

    [Required, MaxLength(20)]
    public string Estado { get; set; } = "Activa";

    public DateTime CreadaUtc { get; set; } = DateTime.UtcNow;
}
