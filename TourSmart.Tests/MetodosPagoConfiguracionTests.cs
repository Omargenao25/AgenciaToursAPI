using System.Reflection;
using AgenciaToursAPI.Controllers;
using AgenciaToursAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TourSmart.Web.Controllers;
using TourSmart.Web.Models;
using Xunit;

namespace TourSmart.Tests;

public sealed class MetodosPagoConfiguracionTests
{
    [Fact]
    public void EndpointHabilitarTransferenciaSoloAdmiteAdministrador()
    {
        var metodo = typeof(MetodosPagoController).GetMethod("AsegurarTransferencia")!;
        Assert.Equal(Roles.Administrador, metodo.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.Equal("asegurar-transferencia", metodo.GetCustomAttribute<HttpPostAttribute>()?.Template);
    }

    [Theory]
    [InlineData("PostMetodoPago")]
    [InlineData("PutMetodoPago")]
    [InlineData("DeleteMetodoPago")]
    public void MutacionesDeMetodosRequierenAdministrador(string metodo)
    {
        Assert.Equal(Roles.Administrador,
            typeof(MetodosPagoController).GetMethod(metodo)!
                .GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }

    [Fact]
    public void PanelConfiguracionSoloAdmiteAdministrador()
    {
        Assert.Equal("Administrador",
            typeof(MetodosPagoAdminController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.NotNull(typeof(MetodosPagoAdminController)
            .GetMethod("HabilitarTransferencia")!
            .GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    [Theory]
    [InlineData("Transferencia bancaria", true)]
    [InlineData("Transferencia", true)]
    [InlineData("Pago por TRANSFERENCIA", true)]
    [InlineData("Efectivo", false)]
    public void PanelIdentificaTransferenciasSinDuplicados(string nombre, bool esperado)
    {
        var modelo = new MetodosPagoAdminViewModel
        {
            Metodos = new() { new MetodoPagoAdminItem { Id = 1, Nombre = nombre } }
        };
        Assert.Equal(esperado, modelo.TransferenciaConfigurada);
    }
}
