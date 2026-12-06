namespace AgenciaToursAPI.Security;

/// <summary>
/// Un cliente puede completar el saldo de una reserva confirmada.
/// El vencimiento del adelanto solo aplica mientras está pendiente;
/// nunca permitimos reportes o aprobaciones de reservas canceladas o tours iniciados.
/// </summary>
public static class ReglasComprobantesReserva
{
    public static bool PuedeReportar(string estado, DateTime? vencePendienteUtc, DateTime ahoraUtc,
        bool tourIniciado, bool cierreOperativo)
    {
        if (tourIniciado || cierreOperativo) return false;
        if (estado == EstadosReserva.Confirmada) return true;
        return estado == EstadosReserva.Pendiente &&
               (!vencePendienteUtc.HasValue || vencePendienteUtc.Value > ahoraUtc);
    }

    public static bool PuedeAprobar(string estado, bool tourIniciado, bool cierreOperativo)
        => !tourIniciado && !cierreOperativo &&
           (estado == EstadosReserva.Pendiente || estado == EstadosReserva.Confirmada);
}
