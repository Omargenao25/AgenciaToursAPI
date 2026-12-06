using AgenciaToursAPI.Security;
using Xunit;

namespace TourSmart.Tests;

public sealed class ReglasComprobantesReservaTests
{
    private static readonly DateTime Ahora = new(2026, 12, 5, 21, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(EstadosReserva.Pendiente)]
    [InlineData(EstadosReserva.Confirmada)]
    public void PermiteReportarYSometerARevisionPagosDeReservasActivas(string estado)
    {
        Assert.True(ReglasComprobantesReserva.PuedeReportar(
            estado, Ahora.AddHours(2), Ahora, false, false));
        Assert.True(ReglasComprobantesReserva.PuedeAprobar(estado, false, false));
    }

    [Fact]
    public void ConfirmadaPuedeAbonarSaldoAunqueVencioPlazoDelAdelanto()
    {
        Assert.True(ReglasComprobantesReserva.PuedeReportar(
            EstadosReserva.Confirmada, Ahora.AddDays(-20), Ahora, false, false));
    }

    [Fact]
    public void PendienteVencidaNoPuedeRegistrarComprobanteNuevo()
    {
        Assert.False(ReglasComprobantesReserva.PuedeReportar(
            EstadosReserva.Pendiente, Ahora.AddMinutes(-1), Ahora, false, false));
    }

    [Theory]
    [InlineData(EstadosReserva.Cancelada)]
    [InlineData("EstadoDesconocido")]
    public void RechazaEstadosNoActivos(string estado)
    {
        Assert.False(ReglasComprobantesReserva.PuedeReportar(estado, null, Ahora, false, false));
        Assert.False(ReglasComprobantesReserva.PuedeAprobar(estado, false, false));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void BloqueaPagosDeToursIniciadosOCerrados(bool iniciado, bool cerrado)
    {
        Assert.False(ReglasComprobantesReserva.PuedeReportar(
            EstadosReserva.Confirmada, null, Ahora, iniciado, cerrado));
        Assert.False(ReglasComprobantesReserva.PuedeAprobar(
            EstadosReserva.Confirmada, iniciado, cerrado));
    }

    [Fact]
    public void PendingConPlazoAbiertoYAdelantoMinimoSigueValido()
    {
        Assert.True(ReglasComprobantesReserva.PuedeReportar(
            EstadosReserva.Pendiente, Ahora.AddHours(1), Ahora, false, false));
    }
}
