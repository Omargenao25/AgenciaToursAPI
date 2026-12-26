namespace AgenciaToursAPI.Security;

/// <summary>
/// Roles por empresa. No reemplazan todavía los roles globales existentes:
/// se activarán únicamente después de incorporar TenantContext y autorización.
/// </summary>
public static class RolesAgencia
{
    public const string Propietario = "Propietario";
    public const string Administrador = "Administrador";
    public const string Operador = "Operador";
    public const string Finanzas = "Finanzas";
    public const string Guia = "Guia";
    public const string Transporte = "Transporte";

    public static bool EsValido(string? rol) =>
        rol is Propietario or Administrador or Operador or Finanzas or Guia or Transporte;
}
