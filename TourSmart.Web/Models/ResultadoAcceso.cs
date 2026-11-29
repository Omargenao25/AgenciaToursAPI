using System.Net;

namespace TourSmart.Web.Models;

public sealed class ResultadoAcceso
{
    public HttpStatusCode Estado { get; init; }
    public RespuestaLogin? Sesion { get; init; }
    public bool CorreoPendiente => Estado == HttpStatusCode.Forbidden;
}
