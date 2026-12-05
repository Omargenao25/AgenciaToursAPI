using TourSmart.Web.Models;
using Xunit;

namespace TourSmart.Tests;

public sealed class PagoFlexibleTests
{
    [Fact]
    public void EnReservaNuevaSePuedeElegirAdelantoOTotal()
    {
        var reserva = new AdelantoClienteViewModel
        {
            Total = 10000m,
            Pagado = 0m,
            Devuelto = 0m,
            PorcentajeAdelanto = 30
        };
        Assert.Equal(3000m, reserva.AdelantoMinimo);
        Assert.Equal(3000m, reserva.FaltanteAdelanto);
        Assert.Equal(10000m, reserva.Saldo);
    }

    [Fact]
    public void SiHayAbonoRegistradoSeCalculaSoloElSaldoPendiente()
    {
        var reserva = new AdelantoClienteViewModel
        {
            Total = 10000m,
            Pagado = 2000m,
            Devuelto = 0m,
            PorcentajeAdelanto = 30
        };
        Assert.Equal(1000m, reserva.FaltanteAdelanto);
        Assert.Equal(8000m, reserva.Saldo);
    }

    [Fact]
    public void PagoCompletoVerificadoDejaSaldoCero()
    {
        var reserva = new AdelantoClienteViewModel
        {
            Total = 10000m,
            Pagado = 10000m,
            PorcentajeAdelanto = 30
        };
        Assert.Equal(0m, reserva.FaltanteAdelanto);
        Assert.Equal(0m, reserva.Saldo);
    }
}
