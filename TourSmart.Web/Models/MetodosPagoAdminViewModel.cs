namespace TourSmart.Web.Models;

public sealed class MetodoPagoAdminItem
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public sealed class MetodosPagoAdminViewModel
{
    public List<MetodoPagoAdminItem> Metodos { get; set; } = new();
    public bool TransferenciaConfigurada =>
        Metodos.Any(m => m.Nombre.Contains("transfer", StringComparison.OrdinalIgnoreCase));
}
