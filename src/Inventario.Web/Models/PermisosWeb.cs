namespace Inventario.Web.Models;

/// <summary>
/// Espejo de los códigos de permiso de la API. Se usa para registrar las
/// políticas de autorización del frontend sin acoplar proyectos.
/// </summary>
public static class PermisosWeb
{
    public const string OperacionInventario = "OperacionInventario";
    public const string GestionBodega = "GestionBodega";
    public const string ReportesFinancieros = "ReportesFinancieros";
    public const string UsuariosAdministrar = "Usuarios.Administrar";
    public const string PerfilesAdministrar = "Perfiles.Administrar";
    public const string PreciosAdministrar = "Precios.Administrar";
    public const string ConveniosAdministrar = "Convenios.Administrar";
    public const string ArticulosAdministrar = "Articulos.Administrar";
    public const string SucursalesAdministrar = "Sucursales.Administrar";
    public const string ProveedoresAdministrar = "Proveedores.Administrar";
    public const string ReposicionAdministrar = "Reposicion.Administrar";
    public const string OrdenesCompraAdministrar = "OrdenesCompra.Administrar";
    public const string InventarioAdministrar = "Inventario.Administrar";
    public const string AparienciaAdministrar = "Apariencia.Administrar";
    public const string IntegracionesVer = "Integraciones.Ver";
    public const string IntegracionesConsumir = "Integraciones.Consumir";
    public const string IntegracionesRevertir = "Integraciones.Revertir";
    public const string IntegracionesMapeosAdministrar = "Integraciones.Mapeos.Administrar";

    public static readonly IReadOnlyList<string> TodosLosCodigos =
    [
        OperacionInventario,
        GestionBodega,
        ReportesFinancieros,
        UsuariosAdministrar,
        PerfilesAdministrar,
        PreciosAdministrar,
        ConveniosAdministrar,
        ArticulosAdministrar,
        SucursalesAdministrar,
        ProveedoresAdministrar,
        ReposicionAdministrar,
        OrdenesCompraAdministrar,
        InventarioAdministrar,
        AparienciaAdministrar,
        IntegracionesVer,
        IntegracionesConsumir,
        IntegracionesRevertir,
        IntegracionesMapeosAdministrar
    ];
}
