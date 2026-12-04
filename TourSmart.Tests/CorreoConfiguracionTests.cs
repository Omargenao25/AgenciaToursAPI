using AgenciaToursAPI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace TourSmart.Tests;

public sealed class CorreoConfiguracionTests
{
    private static CorreoRecuperacionService Crear(IDictionary<string, string?> valores)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        return new CorreoRecuperacionService(config, NullLogger<CorreoRecuperacionService>.Instance);
    }

    private static Dictionary<string, string?> DatosBase() => new()
    {
        ["Notifications:SmtpHost"] = "smtp.example.test",
        ["Notifications:SmtpUser"] = "agencia@example.test",
        ["Notifications:SmtpPassword"] = "solo-prueba-no-se-usa",
        ["Notifications:FromEmail"] = "agencia@example.test",
        ["EmailVerification:PublicBaseUrl"] = "http://localhost:5291"
    };

    [Fact]
    public void ConfirmarTokenEmitidoNoDependeDeSmtpDisponible()
    {
        var valores = DatosBase();
        valores["EmailVerification:Enabled"] = "true";
        valores.Remove("Notifications:SmtpPassword");
        var config = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        // No se consulta la DB al comprobar políticas de configuración.
        var servicio = new VerificacionCorreoService(null!, config,
            NullLogger<VerificacionCorreoService>.Instance);
        Assert.True(servicio.ConfirmacionHabilitada);
        Assert.False(servicio.Habilitado);
    }

    [Fact]
    public void VerificacionDesactivadaImpideConfirmar()
    {
        var valores = DatosBase();
        valores["EmailVerification:Enabled"] = "false";
        var config = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        var servicio = new VerificacionCorreoService(null!, config,
            NullLogger<VerificacionCorreoService>.Instance);
        Assert.False(servicio.ConfirmacionHabilitada);
        Assert.False(servicio.Habilitado);
    }

    [Fact]
    public void RecuperacionUsaConfiguracionSmtpCompletaDeNotifications()
    {
        Assert.True(Crear(DatosBase()).Configurado);
    }

    [Fact]
    public void RecuperacionNoSeHabilitaSinClaveSmtp()
    {
        var valores = DatosBase();
        valores.Remove("Notifications:SmtpPassword");
        Assert.False(Crear(valores).Configurado);
    }

    [Fact]
    public void RecuperacionNoAceptaUrlsInsegurasExternas()
    {
        var valores = DatosBase();
        valores["EmailVerification:PublicBaseUrl"] = "http://example.test";
        Assert.False(Crear(valores).Configurado);
    }

    [Fact]
    public void RecuperacionNoAceptaBaseUrlConParametros()
    {
        var valores = DatosBase();
        valores["EmailVerification:PublicBaseUrl"] = "https://example.test/?token=ejemplo";
        Assert.False(Crear(valores).Configurado);
    }

    [Fact]
    public void RecuperacionUsaConfiguracionPropiaCuandoEstaCompleta()
    {
        var valores = DatosBase();
        valores.Remove("Notifications:SmtpPassword");
        valores["Recovery:SmtpHost"] = "smtp.example.test";
        valores["Recovery:SmtpUser"] = "agencia@example.test";
        valores["Recovery:SmtpPassword"] = "solo-prueba-no-se-usa";
        valores["Recovery:FromEmail"] = "agencia@example.test";
        valores["Recovery:PublicBaseUrl"] = "https://app.example.test";
        Assert.True(Crear(valores).Configurado);
    }
}
