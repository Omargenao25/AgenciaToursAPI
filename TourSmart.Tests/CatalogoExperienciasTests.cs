using TourSmart.Web.Models;
using TourSmart.Web.Services;
using Xunit;

namespace TourSmart.Tests;

public sealed class CatalogoExperienciasTests
{
    private static readonly DateTime Ahora = new(2026, 12, 5, 12, 0, 0);

    private static TourCard Tour(DateTime fecha, bool cerrado, string estado) => new()
    {
        Id = 1, Fecha = fecha.Date, Hora = fecha.TimeOfDay,
        CerradoOperativo = cerrado, Estado = estado, CuposDisponibles = 10,
        CapacidadMaxima = 10
    };

    [Fact]
    public void UnaExcursionPasadaSinCierreNoSePresentaComoRealizada()
    {
        var anterior = Tour(Ahora.AddDays(-2), false, "Finalizado");
        Assert.False(CatalogoExperiencias.FueRealizada(anterior, Ahora));
        Assert.Empty(CatalogoExperiencias.Proximas(new[] { anterior }, Ahora));
    }

    [Fact]
    public void UnaExcursionFinalizadaConCierreApareceEnNuestrasAventuras()
    {
        var realizada = Tour(Ahora.AddDays(-2), true, "Finalizado");
        Assert.True(CatalogoExperiencias.FueRealizada(realizada, Ahora));
        Assert.Single(CatalogoExperiencias.Realizadas(new[] { realizada }, Ahora));
        Assert.Empty(CatalogoExperiencias.Proximas(new[] { realizada }, Ahora));
    }

    [Fact]
    public void NoSePresentaUnaExcursionFuturaComoRealizadaAunqueTengaCierre()
    {
        var futura = Tour(Ahora.AddDays(2), true, "Disponible");
        Assert.False(CatalogoExperiencias.FueRealizada(futura, Ahora));
        Assert.Single(CatalogoExperiencias.Proximas(new[] { futura }, Ahora));
    }

    [Fact]
    public void UnaExcursionEnCursoNoEsHistoriaRealizada()
    {
        var enCurso = Tour(Ahora.AddHours(-1), true, "En curso");
        Assert.False(CatalogoExperiencias.FueRealizada(enCurso, Ahora));
    }

    [Fact]
    public void ToursFuturosSinCuposSiguenEnCatalogoParaInformarAgotado()
    {
        var futura = Tour(Ahora.AddDays(1), false, "Disponible");
        futura.CuposDisponibles = 0;
        Assert.Single(CatalogoExperiencias.Proximas(new[] { futura }, Ahora));
    }
}
