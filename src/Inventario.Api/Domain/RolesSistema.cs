namespace Inventario.Api.Domain;

public static class RolesSistema
{
    public const string JefeBodega = "JefeBodega";
    public const string CajeroFarmacia = "CajeroFarmacia";
    public const string AdministradorClinico = "AdministradorClinico";

    public const string OperacionInventario = JefeBodega + "," + CajeroFarmacia + "," + AdministradorClinico;
    public const string GestionBodega = JefeBodega + "," + AdministradorClinico;
    public const string ReportesFinancieros = JefeBodega + "," + AdministradorClinico;

    public static readonly IReadOnlyList<string> TodosLosRoles =
    [
        JefeBodega,
        CajeroFarmacia,
        AdministradorClinico
    ];

    public static bool EsValido(string? rol) =>
        !string.IsNullOrWhiteSpace(rol)
        && TodosLosRoles.Contains(rol, StringComparer.Ordinal);
}
