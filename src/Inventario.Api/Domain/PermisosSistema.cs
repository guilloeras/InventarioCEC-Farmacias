namespace Inventario.Api.Domain;

/// <summary>
/// Catálogo inicial de códigos de permiso. Los permisos se persisten en BD y se
/// pueden activar/desactivar, pero estos códigos son la convención que consumen
/// las políticas de autorización.
/// </summary>
public static class PermisosSistema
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

    public static readonly IReadOnlyList<(string Codigo, string Nombre, string Modulo)> Definiciones =
    [
        (OperacionInventario, "Operación de inventario", "Inventario"),
        (GestionBodega, "Gestión de bodega", "Inventario"),
        (ReportesFinancieros, "Reportes financieros", "Reportes"),
        (UsuariosAdministrar, "Administrar usuarios", "Seguridad"),
        (PerfilesAdministrar, "Administrar perfiles y permisos", "Seguridad"),
        (PreciosAdministrar, "Administrar precios", "Precios"),
        (ConveniosAdministrar, "Administrar convenios", "Precios"),
        (ArticulosAdministrar, "Administrar artículos", "Catálogos"),
        (SucursalesAdministrar, "Administrar sucursales", "Catálogos"),
        (ProveedoresAdministrar, "Administrar proveedores", "Reposición"),
        (ReposicionAdministrar, "Administrar reposición", "Reposición"),
        (OrdenesCompraAdministrar, "Administrar órdenes de compra", "Reposición"),
        (InventarioAdministrar, "Administrar entradas y traspasos", "Inventario"),
        (AparienciaAdministrar, "Administrar logo, colores y tema", "Configuración")
    ];

    public static readonly IReadOnlyList<string> TodosLosCodigos =
        Definiciones.Select(x => x.Codigo).ToArray();
}
