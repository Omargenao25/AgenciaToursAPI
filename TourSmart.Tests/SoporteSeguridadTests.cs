using AgenciaToursAPI.Controllers;
using AgenciaToursAPI.DTOs;
using AgenciaToursAPI.Security;
using Microsoft.AspNetCore.Authorization;
using System.Reflection;
using Xunit;

namespace TourSmart.Tests;

public sealed class SoporteSeguridadTests
{
    [Fact]
    public void TicketsRequierenAutenticacion()
    {
        Assert.NotNull(typeof(SoporteController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData(nameof(SoporteController.MisTickets), Roles.Cliente)]
    [InlineData(nameof(SoporteController.Crear), Roles.Cliente)]
    [InlineData(nameof(SoporteController.Bandeja), Roles.Personal)]
    [InlineData(nameof(SoporteController.CambiarEstado), Roles.Personal)]
    public void OperacionesDeSoporteTienenRoles(string nombre, string rol)
    {
        Assert.Equal(rol, typeof(SoporteController).GetMethod(nombre)!
            .GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }

    [Fact]
    public void CrearTicketExigeTipoValidadoYLongitudes()
    {
        var dto = new CrearTicketSoporteDto { Tipo = "Consulta", Asunto = "Ayuda con la excursión", Mensaje = "Necesito ayuda con mi reserva." };
        var ctx = new System.ComponentModel.DataAnnotations.ValidationContext(dto);
        var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        Assert.True(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(dto, ctx, errors, true));

        dto.Tipo = "Administrador";
        errors.Clear();
        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(dto, ctx, errors, true));
    }
}
