using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using TourSmart.Web.Models;

namespace TourSmart.Web.Controllers;

[Authorize(Roles = "Administrador")]
[Route("panel/configuracion/metodos-pago")]
public sealed class MetodosPagoAdminController(IHttpClientFactory factory, IMemoryCache cache) : Controller
{
    private string? Token()
    {
        var sesion = User.FindFirstValue("SessionId");
        return sesion is not null && cache.TryGetValue("jwt:" + sesion, out object? valor)
            ? valor as string : null;
    }

    private static HttpRequestMessage CrearPeticion(HttpMethod metodo, string ruta, string jwt)
    {
        var request = new HttpRequestMessage(metodo, ruta);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return request;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var jwt = Token();
        if (string.IsNullOrWhiteSpace(jwt)) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var req = CrearPeticion(HttpMethod.Get, "api/MetodosPago", jwt);
            using var resp = await factory.CreateClient("TourSmart.Comprobantes").SendAsync(req, ct);
            if (resp.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return Forbid();
            resp.EnsureSuccessStatusCode();
            var metodos = await resp.Content.ReadFromJsonAsync<List<MetodoPagoAdminItem>>(cancellationToken: ct);
            Response.Headers.CacheControl = "private, no-store";
            return View(new MetodosPagoAdminViewModel { Metodos = metodos ?? new() });
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "No fue posible consultar los métodos. Comprueba que la API esté iniciada.";
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            TempData["Error"] = "La consulta tardó demasiado. Intenta de nuevo.";
        }
        return View(new MetodosPagoAdminViewModel());
    }

    [HttpPost("habilitar-transferencia")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HabilitarTransferencia(CancellationToken ct)
    {
        var jwt = Token();
        if (string.IsNullOrWhiteSpace(jwt)) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var req = CrearPeticion(HttpMethod.Post, "api/MetodosPago/asegurar-transferencia", jwt);
            using var resp = await factory.CreateClient("TourSmart.Comprobantes").SendAsync(req, ct);
            if (resp.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created)
                TempData["Exito"] = resp.StatusCode == HttpStatusCode.Created
                    ? "Transferencia bancaria habilitada. Ya puedes revisar los comprobantes pendientes."
                    : "Transferencia bancaria ya estaba configurada. No se creó un duplicado.";
            else
                TempData["Error"] = resp.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? "No tienes permisos para configurar métodos de pago."
                    : "No fue posible habilitar Transferencia bancaria. Revisa la conexión a la API.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "No hubo conexión con la API. Revisa los métodos existentes antes de reintentar.";
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            TempData["Error"] = "La operación tardó demasiado. Revisa los métodos existentes antes de reintentar.";
        }
        return RedirectToAction(nameof(Index));
    }
}
