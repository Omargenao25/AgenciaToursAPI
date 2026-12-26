using AgenciaToursAPI.Data;
using AgenciaToursAPI.Models;
using AgenciaToursAPI.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace TourSmart.Tests;

/// <summary>
/// Contrato estructural inicial. NO sustituye pruebas de aislamiento entre agencias;
/// estas se implementan una vez exista TenantContext y migracion de datos.
/// </summary>
public sealed class ModeloMultiagenciaTests
{
    private static ApplicationDbContext CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=TourSmart_SaaS_Model_Test;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public void SlugDeAgenciaEsUnico()
    {
        using var db = CrearContexto();
        var entidad = db.Model.FindEntityType(typeof(Agencia));
        Assert.NotNull(entidad);
        Assert.Contains(entidad.GetIndexes(), i =>
            i.IsUnique && i.Properties.Count == 1 && i.Properties[0].Name == nameof(Agencia.Slug));
    }

    [Fact]
    public void MembresiaEsUnicaPorAgenciaYUsuario()
    {
        using var db = CrearContexto();
        var entidad = db.Model.FindEntityType(typeof(UsuarioAgencia));
        Assert.NotNull(entidad);
        Assert.Contains(entidad.GetIndexes(), i =>
            i.IsUnique && i.Properties.Select(p => p.Name)
                .SequenceEqual(new[] { nameof(UsuarioAgencia.AgenciaId), nameof(UsuarioAgencia.UsuarioId) }));
    }

    [Fact]
    public void MembresiaTieneClavesForaneasValidas()
    {
        using var db = CrearContexto();
        var entidad = db.Model.FindEntityType(typeof(UsuarioAgencia));
        Assert.NotNull(entidad);
        Assert.Contains(entidad.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Agencia));
        Assert.Contains(entidad.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Usuario));
    }

    [Theory]
    [InlineData(RolesAgencia.Propietario)]
    [InlineData(RolesAgencia.Administrador)]
    [InlineData(RolesAgencia.Operador)]
    [InlineData(RolesAgencia.Finanzas)]
    [InlineData(RolesAgencia.Guia)]
    [InlineData(RolesAgencia.Transporte)]
    public void RolesDeAgenciaAceptados(string rol) => Assert.True(RolesAgencia.EsValido(rol));

    [Theory]
    [InlineData("")]
    [InlineData("Superadmin")]
    [InlineData("Cliente")]
    public void RolesNoPertenecientesAAgenciaRechazados(string rol) =>
        Assert.False(RolesAgencia.EsValido(rol));
}
