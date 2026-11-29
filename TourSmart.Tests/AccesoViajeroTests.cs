using System.Net;
using System.Net.Http.Json;
using TourSmart.Web.Services;
using Xunit;

namespace TourSmart.Tests;

public sealed class AccesoViajeroTests
{
    private sealed class Responder(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/Auth/login", request.RequestUri?.AbsolutePath);
            var response = new HttpResponseMessage(status)
            {
                Content = JsonContent.Create<object>(status == HttpStatusCode.OK
                    ? new { Token = "jwt-de-prueba", Nombre = "Viajera", Rol = "Cliente",
                            Expiracion = DateTime.UtcNow.AddMinutes(30) }
                    : new { mensaje = "No se pudo iniciar sesion." })
            };
            return Task.FromResult(response);
        }
    }

    private static AuthApiClient Cliente(HttpStatusCode estado) =>
        new(new HttpClient(new Responder(estado))
        {
            BaseAddress = new Uri("http://localhost:5290/")
        });

    [Fact]
    public async Task ContraseñaCorrectaYCorreoPendienteSeDistingueDeClaveInvalida()
    {
        var respuesta = await Cliente(HttpStatusCode.Forbidden)
            .LoginAsync("viajero@example.test", "ClaveDePrueba", CancellationToken.None);
        Assert.True(respuesta.CorreoPendiente);
        Assert.Null(respuesta.Sesion);
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.Estado);
    }

    [Fact]
    public async Task CredencialesInvalidasNoRevelanEstadoDeVerificacion()
    {
        var respuesta = await Cliente(HttpStatusCode.Unauthorized)
            .LoginAsync("viajero@example.test", "ClaveInvalida", CancellationToken.None);
        Assert.False(respuesta.CorreoPendiente);
        Assert.Null(respuesta.Sesion);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.Estado);
    }

    [Fact]
    public async Task LoginCorrectoConCorreoVerificadoConservaSesion()
    {
        var respuesta = await Cliente(HttpStatusCode.OK)
            .LoginAsync("viajero@example.test", "ClaveCorrecta", CancellationToken.None);
        Assert.False(respuesta.CorreoPendiente);
        Assert.NotNull(respuesta.Sesion);
        Assert.Equal("Cliente", respuesta.Sesion!.Rol);
    }
}
