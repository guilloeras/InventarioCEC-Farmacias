namespace Inventario.Web.Models;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}

public class ArticuloDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? FormaFarmaceutica { get; set; }
    public string? Concentracion { get; set; }
    public string UnidadMedida { get; set; } = "UNIDAD";
    public bool EsControlado { get; set; }
    public bool RequiereReceta { get; set; }
    public int StockMinimo { get; set; }
    public decimal CostoCompra { get; set; }
    public bool Activo { get; set; }
}

public class SucursalDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public bool Activo { get; set; }
}

public class UsuarioDto
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public int? SucursalId { get; set; }
    public string? SucursalNombre { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public IReadOnlyList<string> Perfiles { get; set; } = [];
    public IReadOnlyList<string> Permisos { get; set; } = [];
}

public class PermisoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Modulo { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class PerfilDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public bool EsAdministrador { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public IReadOnlyList<int> PermisoIds { get; set; } = [];
}

public class PerfilConPermisosDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public bool EsAdministrador { get; set; }
    public IReadOnlyList<PermisoDto> Permisos { get; set; } = [];
}

public class CrearPerfilRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public bool EsAdministrador { get; set; }
    public IReadOnlyList<int> PermisoIds { get; set; } = [];
}

public class ActualizarPerfilRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public bool EsAdministrador { get; set; }
    public IReadOnlyList<int> PermisoIds { get; set; } = [];
}

public class AsignarPerfilesRequest
{
    public string PerfilPrincipal { get; set; } = string.Empty;
    public IReadOnlyList<string> PerfilesAdicionales { get; set; } = [];
}

public class StockLoteDto
{
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string? PrincipioActivo { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int StockFisico { get; set; }
    public int StockReservado { get; set; }
    public int StockDisponible { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal ValorCosto { get; set; }
    public bool LoteActivo { get; set; }
}

public class EntradaCompraLineaRequest
{
    public int ArticuloId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public class EntradaCompraRequest
{
    public int SucursalId { get; set; }
    public string? Documento { get; set; }
    public string? Proveedor { get; set; }
    public DateTimeOffset? FechaDocumento { get; set; }
    public List<EntradaCompraLineaRequest> Items { get; set; } = [];
    public string? Observacion { get; set; }
}

public class EntradaCompraLineaResultado
{
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
    public decimal CostoPromedioArticulo { get; set; }
}

public class EntradaCompraResultado
{
    public string Referencia { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public DateTimeOffset FechaEntrada { get; set; }
    public decimal CostoTotal { get; set; }
    public List<EntradaCompraLineaResultado> Lineas { get; set; } = [];
}

public class TraspasoItemRequest
{
    public int ArticuloId { get; set; }
    public int Cantidad { get; set; }
}

public class TraspasoRequest
{
    public int SucursalOrigenId { get; set; }
    public int SucursalDestinoId { get; set; }
    public List<TraspasoItemRequest> Items { get; set; } = [];
    public string? Observacion { get; set; }
}

public class TraspasoLineaResultado
{
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public class TraspasoResultado
{
    public string Referencia { get; set; } = string.Empty;
    public int SucursalOrigenId { get; set; }
    public int SucursalDestinoId { get; set; }
    public DateTimeOffset FechaTraspaso { get; set; }
    public List<TraspasoLineaResultado> Lineas { get; set; } = [];
}

public class MotivoMermaDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public string TipoMovimiento { get; set; } = string.Empty;
}

public class UpsertMotivoMermaRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}

public class MermaRequest
{
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public int Cantidad { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
}

public class MermaResultado
{
    public long MovimientoId { get; set; }
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string MotivoNombre { get; set; } = string.Empty;
    public string TipoMovimiento { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public DateTimeOffset FechaMovimiento { get; set; }
}

public class SalidaFefoRequest
{
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public int Cantidad { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
}

public class MovimientoFefoDto
{
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
}

public class SalidaFefoResultado
{
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public int CantidadSolicitada { get; set; }
    public decimal CostoTotal { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public DateTimeOffset FechaMovimiento { get; set; }
    public List<MovimientoFefoDto> Movimientos { get; set; } = [];
}

public class PrecioSucursalDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public decimal PrecioVenta { get; set; }
    public decimal? PrecioMinimo { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset VigenteDesde { get; set; }
}

public class UpsertPrecioSucursalRequest
{
    public int SucursalId { get; set; }
    public int ArticuloId { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal? PrecioMinimo { get; set; }
    public DateTimeOffset? VigenteDesde { get; set; }
    public bool Activo { get; set; } = true;
}

public class ConfiguracionPrecioDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string Modo { get; set; } = "Manual";
    public decimal MargenVentaPorcentaje { get; set; }
    public decimal MargenMinimoPorcentaje { get; set; }
    public int Decimales { get; set; }
}

public class UpsertConfiguracionPrecioRequest
{
    public int SucursalId { get; set; }
    public string Modo { get; set; } = "Manual";
    public decimal MargenVentaPorcentaje { get; set; } = 30m;
    public decimal MargenMinimoPorcentaje { get; set; } = 15m;
    public int Decimales { get; set; } = 2;
}

public class PrecioSugeridoDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public decimal CostoCompra { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal PrecioMinimo { get; set; }
    public string Modo { get; set; } = string.Empty;
}

public class RecalcularPreciosRequest
{
    public int SucursalId { get; set; }
}

public class ConvenioDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Aseguradora { get; set; } = string.Empty;
    public decimal PorcentajeCoaseguro { get; set; }
    public decimal CopagoFijo { get; set; }
    public DateOnly VigenteDesde { get; set; }
    public DateOnly? VigenteHasta { get; set; }
    public bool Activo { get; set; }
}

public class CrearConvenioRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Aseguradora { get; set; } = string.Empty;
    public decimal PorcentajeCoaseguro { get; set; }
    public decimal CopagoFijo { get; set; }
    public DateOnly VigenteDesde { get; set; }
    public DateOnly? VigenteHasta { get; set; }
}

public class ActualizarConvenioRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Aseguradora { get; set; } = string.Empty;
    public decimal PorcentajeCoaseguro { get; set; }
    public decimal CopagoFijo { get; set; }
    public DateOnly VigenteDesde { get; set; }
    public DateOnly? VigenteHasta { get; set; }
    public bool Activo { get; set; } = true;
}

public class TarifarioPrecioDto
{
    public int Id { get; set; }
    public int ConvenioId { get; set; }
    public string ConvenioCodigo { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public decimal PrecioConvenio { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public bool Activo { get; set; }
}

public class UpsertTarifarioPrecioRequest
{
    public int ArticuloId { get; set; }
    public decimal PrecioConvenio { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public bool Activo { get; set; } = true;
}

public class KardexMovimientoDto
{
    public long Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public string? UsuarioNombre { get; set; }
    public string TipoMovimiento { get; set; } = string.Empty;
    public int? MotivoMermaId { get; set; }
    public string? MotivoMermaCodigo { get; set; }
    public string? MotivoMermaNombre { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public DateTimeOffset FechaMovimiento { get; set; }
}

public class ValoracionInventarioDto
{
    public DateTimeOffset GeneradoEn { get; set; }
    public long TotalUnidades { get; set; }
    public decimal ValorCostoTotal { get; set; }
    public List<ValoracionSucursalDto> Sucursales { get; set; } = [];
}

public class ValoracionSucursalDto
{
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public string TipoSucursal { get; set; } = string.Empty;
    public long Unidades { get; set; }
    public decimal ValorCosto { get; set; }
    public int Articulos { get; set; }
    public int Lotes { get; set; }
}

public class AntiguedadVencimientoDto
{
    public DateTimeOffset GeneradoEn { get; set; }
    public DateOnly FechaCorte { get; set; }
    public List<AntiguedadVencimientoSucursalDto> Sucursales { get; set; } = [];
}

public class AntiguedadVencimientoSucursalDto
{
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public long VencidoUnidades { get; set; }
    public decimal VencidoValor { get; set; }
    public long Dias0a30Unidades { get; set; }
    public decimal Dias0a30Valor { get; set; }
    public long Dias31a60Unidades { get; set; }
    public decimal Dias31a60Valor { get; set; }
    public long Dias61a90Unidades { get; set; }
    public decimal Dias61a90Valor { get; set; }
    public long Dias91a180Unidades { get; set; }
    public decimal Dias91a180Valor { get; set; }
    public long MasDe180Unidades { get; set; }
    public decimal MasDe180Valor { get; set; }
    public long TotalUnidades { get; set; }
    public decimal TotalValor { get; set; }
}

/// <summary>
/// Identidad visual global. El tema se envía como texto para no acoplar el
/// frontend al enum de la API; Bootstrap y el layout usan los mismos valores.
/// </summary>
public class AparienciaDto
{
    public int Id { get; set; }
    public string NombreAplicacion { get; set; } = "Inventario CEC";
    public string? LogoUrl { get; set; }
    public bool LogoSubido { get; set; }
    public string? LogoNombre { get; set; }
    public string Tema { get; set; } = "Claro";
    public string ColorAcentoClaro { get; set; } = "#2563eb";
    public string ColorFondoClaro { get; set; } = "#f7f8fa";
    public string ColorSuperficieClaro { get; set; } = "#ffffff";
    public string ColorTextoClaro { get; set; } = "#1d2939";
    public string ColorBordeClaro { get; set; } = "#e4e7ec";
    public string ColorAcentoOscuro { get; set; } = "#60a5fa";
    public string ColorFondoOscuro { get; set; } = "#0f172a";
    public string ColorSuperficieOscuro { get; set; } = "#1e293b";
    public string ColorTextoOscuro { get; set; } = "#e5e7eb";
    public string ColorBordeOscuro { get; set; } = "#334155";

    public static AparienciaDto PorDefecto() => new();

    public string TemaCss => Tema switch
    {
        "Oscuro" => "dark",
        "Automatico" => "auto",
        _ => "light"
    };
}

public class UpsertAparienciaRequest
{
    public string NombreAplicacion { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string Tema { get; set; } = "Claro";
    public string ColorAcentoClaro { get; set; } = "#2563eb";
    public string ColorFondoClaro { get; set; } = "#f7f8fa";
    public string ColorSuperficieClaro { get; set; } = "#ffffff";
    public string ColorTextoClaro { get; set; } = "#1d2939";
    public string ColorBordeClaro { get; set; } = "#e4e7ec";
    public string ColorAcentoOscuro { get; set; } = "#60a5fa";
    public string ColorFondoOscuro { get; set; } = "#0f172a";
    public string ColorSuperficieOscuro { get; set; } = "#1e293b";
    public string ColorTextoOscuro { get; set; } = "#e5e7eb";
    public string ColorBordeOscuro { get; set; } = "#334155";
}
