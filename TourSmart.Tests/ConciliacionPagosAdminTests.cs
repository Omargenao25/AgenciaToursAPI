using AgenciaToursAPI.DTOs;
using TourSmart.Web.Models;
using Xunit;

namespace TourSmart.Tests;

public sealed class ConciliacionPagosAdminTests
{
    [Fact]
    public void ReportarComprobanteNoAcreditaDineroHastaLaAprobacion()
    {
        var resumen = new EstadoPagosReservaDto
        {
            EstadoReserva = "Pendiente", Total = 10000m,
            Comprobantes = new()
            {
                new ComprobantePagoAdminDto
                {
                    MontoReportado = 3000m,
                    Referencia = "BANCO-1234",
                    Estado = "Pendiente"
                }
            }
        };
        Assert.Equal(1, resumen.ComprobantesPendientes);
        Assert.Equal(0m, resumen.Pagado);
        Assert.Equal(10000m, resumen.Saldo);
    }

    [Fact]
    public void AprobadoSeContabilizaUnicamenteComoPagoYNoSeSumaDosVeces()
    {
        var resumen = new EstadoPagosReservaDto
        {
            EstadoReserva = "Confirmada", Total = 10000m, Pagado = 3000m, Saldo = 7000m,
            Comprobantes = new()
            {
                new ComprobantePagoAdminDto
                {
                    MontoReportado = 3000m, Estado = "Aprobado", PagoReservaId = 42
                }
            }
        };
        Assert.Equal(0, resumen.ComprobantesPendientes);
        Assert.Equal(3000m, resumen.NetoRecibido);
        Assert.Equal(7000m, resumen.Saldo);
    }

    [Fact]
    public void ConComprobantePendienteNoSeOfrecePagoManual()
    {
        var estado = new EstadoPagosReserva
        {
            EstadoReserva = "Confirmada", Total = 10000m, Pagado = 3000m,
            Comprobantes = new()
            {
                new ComprobantePagoAdminItem { Estado = "Pendiente", MontoReportado = 7000m }
            }
        };
        Assert.False(estado.PuedeRegistrarManual);
        Assert.Equal(7000m, estado.MontoReportadoPendiente);
        Assert.Equal(7000m, estado.Saldo);
    }

    [Theory]
    [InlineData("Cancelada", 3000, false)]
    [InlineData("Confirmada", 10000, false)]
    [InlineData("Confirmada", 3000, true)]
    public void PagoManualDependeDeEstadoSaldoYComprobantes(string reserva, int pagado, bool puede)
    {
        var estado = new EstadoPagosReserva
        {
            EstadoReserva = reserva, Total = 10000m, Pagado = pagado,
            Saldo = 10000m - pagado // La Web deserializa el saldo calculado por la API.
        };
        Assert.Equal(puede, estado.PuedeRegistrarManual);
    }
}
