using TourSmart.Web.Models;
using Xunit;

namespace TourSmart.Tests;

public sealed class DisponibilidadPagoClienteTests
{
    private static AdelantoClienteViewModel Reserva(string estado = "Confirmada") => new()
    {
        EstadoReserva = estado,
        Total = 10000m,
        Pagado = 3000m,
        Devuelto = 0m,
        VencePendienteUtc = DateTime.UtcNow.AddDays(1)
    };

    [Fact]
    public void ConfirmadaConSaldoPermiteCompletarPago() =>
        Assert.True(Reserva().PuedeReportarPago);

    [Fact]
    public void ConfirmadaConPlazoDeAdelantoVencidoTodaviaPermitePagar()
    {
        var model = Reserva();
        model.VencePendienteUtc = DateTime.UtcNow.AddDays(-5);
        Assert.True(model.PuedeReportarPago);
    }

    [Fact]
    public void TourIniciadoBloqueaFormulario()
    {
        var model = Reserva();
        model.TourIniciado = true;
        Assert.False(model.PuedeReportarPago);
    }

    [Fact]
    public void CierreOperativoBloqueaFormulario()
    {
        var model = Reserva();
        model.CerradoOperativo = true;
        Assert.False(model.PuedeReportarPago);
    }

    [Fact]
    public void CanceladaBloqueaFormulario() =>
        Assert.False(Reserva("Cancelada").PuedeReportarPago);

    [Fact]
    public void SaldoEnCeroBloqueaFormulario()
    {
        var model = Reserva();
        model.Pagado = 10000m;
        Assert.False(model.PuedeReportarPago);
    }

    [Fact]
    public void ComprobantePendienteBloqueaNuevoEnvio()
    {
        var model = Reserva();
        model.Comprobantes.Add(new ComprobanteListaItem { Estado = "Pendiente" });
        Assert.False(model.PuedeReportarPago);
    }

    [Fact]
    public void PendienteVencidaBloqueaFormulario()
    {
        var model = Reserva("Pendiente");
        model.VencePendienteUtc = DateTime.UtcNow.AddDays(-1);
        Assert.False(model.PuedeReportarPago);
    }
}
