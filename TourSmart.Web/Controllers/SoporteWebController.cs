using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using TourSmart.Web.Models;

namespace TourSmart.Web.Controllers;

[Authorize]
[Route("ayuda")]
public sealed class SoporteWebController(IHttpClientFactory factory, IMemoryCache cache) : Controller
{
    private HttpClient Api() => factory.CreateClient("TourSmart.Soporte");
    private bool EsPersonal => User.IsInRole("Administrador") || User.IsInRole("Operador");

    private string? Jwt()
    {
        var session = User.FindFirstValue("SessionId");
        return session is not null && cache.TryGetValue("jwt:" + session, out object? cached)
            ? cached as string : null;
    }

    private static HttpRequestMessage Solicitud(HttpMethod method, string path, string jwt)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return request;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var jwt = Jwt();
        if (jwt is null) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var request = Solicitud(HttpMethod.Get,
                EsPersonal ? "api/soporte/bandeja" : "api/soporte/mis-tickets", jwt);
            using var response = await Api().SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var items = await response.Content.ReadFromJsonAsync<List<TicketSoporteItem>>(cancellationToken: ct) ?? new();
            ViewBag.EsPersonal = EsPersonal;
            Response.Headers.CacheControl = "private, no-store";
            return View(items);
        }
        catch (HttpRequestException ex)
        {
            // No redirigir silenciosamente al panel: parecía que el enlace de Ayuda
            // no hacía nada. Dejar visible el problema y permitir abrir el formulario.
            ViewBag.ErrorSoporte = ex.StatusCode switch
            {
                HttpStatusCode.InternalServerError =>
                    "No se pudo leer el Centro de Ayuda. Comprueba que la migración CentroAyudaTickets esté aplicada a la base de datos utilizada por la API.",
                HttpStatusCode.NotFound =>
                    "La API aún no reconoce el módulo de soporte. Reinicia la API con la rama feature/toursmart-centro-ayuda-538.",
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "La API rechazó la sesión. Cierra sesión y vuelve a iniciar.",
                _ => "No se pudieron consultar las solicitudes. Comprueba que la API esté encendida."
            };
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            ViewBag.ErrorSoporte = "La consulta de soporte tardó demasiado. Verifica la API y la conexión SQL.";
        }
        ViewBag.EsPersonal = EsPersonal;
        Response.Headers.CacheControl = "private, no-store";
        return View(new List<TicketSoporteItem>());
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet("nuevo")]
    public IActionResult Nuevo(int? reservaId) => View(new NuevoTicketSoporte { ReservaId = reservaId });

    [Authorize(Roles = "Cliente")]
    [HttpPost("nuevo")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Nuevo(NuevoTicketSoporte model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var jwt = Jwt();
        if (jwt is null) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var request = Solicitud(HttpMethod.Post, "api/soporte/mis-tickets", jwt);
            request.Content = JsonContent.Create(model);
            using var response = await Api().SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                TempData["Exito"] = "Recibimos tu solicitud. Nuestro equipo la revisará.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", response.StatusCode == HttpStatusCode.BadRequest
                ? "Revisa los datos y asegúrate de que la reserva sea tuya."
                : "No pudimos registrar la solicitud. Comprueba los datos e intenta nuevamente.");
        }
        catch (HttpRequestException) { ModelState.AddModelError("", "No se pudo conectar con la agencia."); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            ModelState.AddModelError("", "La solicitud tardó demasiado. Revisa Mis solicitudes antes de repetir.");
        }
        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var jwt = Jwt();
        if (jwt is null) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var request = Solicitud(HttpMethod.Get, $"api/soporte/{id}", jwt);
            using var response = await Api().SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return NotFound();
            response.EnsureSuccessStatusCode();
            var ticket = await response.Content.ReadFromJsonAsync<TicketSoporteDetalle>(cancellationToken: ct);
            if (ticket is null) return NotFound();
            ViewBag.EsPersonal = EsPersonal;
            Response.Headers.CacheControl = "private, no-store";
            return View(ticket);
        }
        catch (HttpRequestException) { TempData["Error"] = "No pudimos cargar este caso."; }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { TempData["Error"] = "La consulta tardó demasiado."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/responder")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Responder(int id, RespuestaTicketSoporte model, CancellationToken ct)
    {
        if (id <= 0) return BadRequest();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Escribe una respuesta de hasta 3000 caracteres.";
            return RedirectToAction(nameof(Detalle), new { id });
        }
        var jwt = Jwt();
        if (jwt is null) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var request = Solicitud(HttpMethod.Post, $"api/soporte/{id}/responder", jwt);
            request.Content = JsonContent.Create(model);
            using var response = await Api().SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return NotFound();
            TempData[response.IsSuccessStatusCode ? "Exito" : "Error"] =
                response.IsSuccessStatusCode ? "Tu mensaje quedó registrado." :
                response.StatusCode == HttpStatusCode.Conflict ? "Este caso está cerrado." :
                "No se pudo registrar la respuesta.";
        }
        catch (HttpRequestException) { TempData["Error"] = "No se pudo contactar con la agencia."; }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { TempData["Error"] = "La respuesta tardó demasiado. Revisa el historial antes de repetir."; }
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [Authorize(Roles = "Administrador,Operador")]
    [HttpPost("{id:int}/estado")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Estado(int id, string estado, CancellationToken ct)
    {
        if (id <= 0 || estado is not ("Abierta" or "EnRevision" or "Respondida" or "Cerrada"))
            return BadRequest();
        var jwt = Jwt();
        if (jwt is null) return RedirectToAction("Acceder", "Cuenta");
        try
        {
            using var request = Solicitud(HttpMethod.Post, $"api/soporte/{id}/estado", jwt);
            request.Content = JsonContent.Create(new { Estado = estado });
            using var response = await Api().SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return NotFound();
            TempData[response.IsSuccessStatusCode ? "Exito" : "Error"] =
                response.IsSuccessStatusCode ? "Estado del caso actualizado." : "No se pudo actualizar el estado.";
        }
        catch (HttpRequestException) { TempData["Error"] = "No se pudo contactar con la API."; }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { TempData["Error"] = "La actualización tardó demasiado."; }
        return RedirectToAction(nameof(Detalle), new { id });
    }
}
