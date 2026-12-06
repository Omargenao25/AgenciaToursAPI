using TourSmart.Web.Models;

namespace TourSmart.Web.Services;

/// <summary>Separación del catálogo público usando la hora civil de República Dominicana.</summary>
public static class CatalogoExperiencias
{
    // Las experiencias futuras pueden mostrar "sin cupos", pero nunca tours ya iniciados.
    public static bool EsProxima(TourCard tour, DateTime ahora) =>
        tour.Fecha.Date.Add(tour.Hora) > ahora;

    // Un tour que simplemente pasó de fecha NO demuestra que se realizó.
    // La existencia del cierre operativo es la evidencia registrada por la agencia.
    public static bool FueRealizada(TourCard tour, DateTime ahora) =>
        tour.CerradoOperativo && tour.Estado == "Finalizado" && !EsProxima(tour, ahora);

    public static IReadOnlyList<TourCard> Proximas(IEnumerable<TourCard> tours, DateTime ahora) =>
        tours.Where(t => EsProxima(t, ahora)).OrderBy(t => t.Fecha).ThenBy(t => t.Hora).ToList();

    public static IReadOnlyList<TourCard> Realizadas(IEnumerable<TourCard> tours, DateTime ahora) =>
        tours.Where(t => FueRealizada(t, ahora)).OrderByDescending(t => t.Fecha).ThenByDescending(t => t.Hora).ToList();
}
