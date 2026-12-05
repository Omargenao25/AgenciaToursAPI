using System.ComponentModel.DataAnnotations;
using AgenciaToursAPI.Models;
using TourSmart.Web.Controllers;
using Xunit;

namespace TourSmart.Tests;

public sealed class DuracionDestinoTests
{
    [Fact]
    public void DestinoDeSoloCuatroHorasEsValidoEnApiYFormulario()
    {
        var destino = new Destino
        {
            Nombre = "Samaná", PaisId = 1, DuracionDias = 0, DuracionHoras = 4
        };
        var formulario = new DestinoFormulario
        {
            Nombre = "Samaná", PaisId = 1, DuracionDias = 0, DuracionHoras = 4
        };

        Assert.True(EsValido(destino));
        Assert.True(EsValido(formulario));
    }

    [Fact]
    public void DiasYHorasNegativasSeRechazan()
    {
        Assert.False(EsValido(new Destino { Nombre = "Samaná", PaisId = 1, DuracionDias = -1, DuracionHoras = 4 }));
        Assert.False(EsValido(new DestinoFormulario { Nombre = "Samaná", PaisId = 1, DuracionDias = 0, DuracionHoras = -1 }));
    }

    private static bool EsValido(object value) =>
        Validator.TryValidateObject(value, new ValidationContext(value), new List<ValidationResult>(), true);
}
