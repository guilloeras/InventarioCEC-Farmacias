namespace Inventario.Web.Models;

public class ProveedorDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? RazonSocial { get; set; }
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public string? Notas { get; set; }
    public int DiasEntrega { get; set; }
    public decimal MinimoCompra { get; set; }
    public bool Activo { get; set; }
    public int Fuentes { get; set; }
}

public class ProveedorForm
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? RazonSocial { get; set; }
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public string? Notas { get; set; }
    public int DiasEntrega { get; set; } = 3;
    public decimal MinimoCompra { get; set; }
    public bool Activo { get; set; } = true;
}

public class ArticuloProveedorDto
{
    public int Id { get; set; }
    public int ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string? CodigoProveedor { get; set; }
    public decimal PrecioCompra { get; set; }
    public int UnidadesPorEmpaque { get; set; }
    public int? DiasEntrega { get; set; }
    public int CantidadMinima { get; set; }
    public bool Preferida { get; set; }
    public bool Activo { get; set; }
}

public class UpsertArticuloProveedorRequest
{
    public int ProveedorId { get; set; }
    public int ArticuloId { get; set; }
    public string? CodigoProveedor { get; set; }
    public decimal PrecioCompra { get; set; }
    public int UnidadesPorEmpaque { get; set; } = 1;
    public int? DiasEntrega { get; set; }
    public int CantidadMinima { get; set; } = 1;
    public bool Preferida { get; set; }
    public bool Activo { get; set; } = true;
}

public class ConfiguracionReposicionArticuloDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int StockMinimoGlobal { get; set; }
    public int? CantidadFijaReposicion { get; set; }
    public int? DiasCobertura { get; set; }
    public int DiasSeguridad { get; set; }
}

public class UpsertConfiguracionReposicionArticuloRequest
{
    public int? CantidadFijaReposicion { get; set; }
    public int? DiasCobertura { get; set; }
    public int DiasSeguridad { get; set; } = 3;
}

public class ConfiguracionReposicionSucursalDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int StockMinimoGlobal { get; set; }
    public int? StockMinimoLocal { get; set; }
}

public class UpsertConfiguracionReposicionSucursalRequest
{
    public int? StockMinimoLocal { get; set; }
}

public class SugerenciaReposicionDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string? PrincipioActivo { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public int StockFisico { get; set; }
    public int StockReservado { get; set; }
    public int StockDisponible { get; set; }
    public int StockEnPedido { get; set; }
    public int StockProyectado { get; set; }
    public int StockMinimoGlobal { get; set; }
    public int? StockMinimoLocal { get; set; }
    public int UmbralEfectivo { get; set; }
    public int? DiasCoberturaConfigurados { get; set; }
    public double? DiasCoberturaActuales { get; set; }
    public double? DemandaDiaria { get; set; }
    public int DiasHistorial { get; set; }
    public int CantidadSugerida { get; set; }
    public int? CantidadFijaReposicion { get; set; }
    public bool Agotado { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int? ProveedorId { get; set; }
    public string? ProveedorNombre { get; set; }
    public string? ProveedorEmail { get; set; }
    public decimal MinimoCompraProveedor { get; set; }
    public int? ArticuloProveedorId { get; set; }
    public string? CodigoProveedor { get; set; }
    public decimal? PrecioCompra { get; set; }
    public int? UnidadesPorEmpaque { get; set; }
    public int? DiasEntrega { get; set; }
    public int? CantidadMinima { get; set; }
    public bool EsFuenteMasBarata { get; set; }
    public int? SucursalExcedenteId { get; set; }
    public string? SucursalExcedenteNombre { get; set; }
    public int? CantidadTraspasoSugerida { get; set; }
}

public class GrupoSugerenciasProveedorDto
{
    public int? ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public string? ProveedorEmail { get; set; }
    public int? DiasEntrega { get; set; }
    public decimal MinimoCompra { get; set; }
    public decimal CostoEstimado { get; set; }
    public bool AlcanzaMinimoCompra { get; set; }
    public List<SugerenciaReposicionDto> Lineas { get; set; } = [];
}

public class SugerenciasReposicionDto
{
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public DateTimeOffset GeneradoEn { get; set; }
    public int TotalLineas { get; set; }
    public List<GrupoSugerenciasProveedorDto> Grupos { get; set; } = [];
}

public class OrdenCompraLineaDto
{
    public int Id { get; set; }
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string UnidadMedida { get; set; } = string.Empty;
    public int ArticuloProveedorId { get; set; }
    public string? CodigoProveedor { get; set; }
    public int CantidadSolicitada { get; set; }
    public int CantidadRecibida { get; set; }
    public int CantidadPendiente { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal Subtotal { get; set; }
    public bool Activa { get; set; }
}

public class RecepcionOrdenCompraDetalleDto
{
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public class RecepcionOrdenCompraDto
{
    public int Id { get; set; }
    public DateTimeOffset FechaRecepcion { get; set; }
    public string? Documento { get; set; }
    public string? Observacion { get; set; }
    public decimal Total { get; set; }
    public string ReferenciaKardex { get; set; } = string.Empty;
    public List<RecepcionOrdenCompraDetalleDto> Detalles { get; set; } = [];
}

public class OrdenCompraDto
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public string? ProveedorEmail { get; set; }
    public int SucursalSolicitanteId { get; set; }
    public string SucursalSolicitanteNombre { get; set; } = string.Empty;
    public int SucursalRecepcionId { get; set; }
    public string SucursalRecepcionNombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset? FechaOrden { get; set; }
    public DateOnly? FechaEsperada { get; set; }
    public DateTimeOffset? FechaRecepcion { get; set; }
    public decimal CostoEstimado { get; set; }
    public string? Observacion { get; set; }
    public List<OrdenCompraLineaDto> Lineas { get; set; } = [];
    public List<RecepcionOrdenCompraDto> Recepciones { get; set; } = [];
}

public class CrearOrdenCompraLineaRequest
{
    public int ArticuloId { get; set; }
    public int ArticuloProveedorId { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public string? CodigoProveedor { get; set; }
}

public class CrearOrdenCompraRequest
{
    public int ProveedorId { get; set; }
    public int SucursalSolicitanteId { get; set; }
    public string? Observacion { get; set; }
    public bool MarcarComoOrdenada { get; set; }
    public List<CrearOrdenCompraLineaRequest> Lineas { get; set; } = [];
}

public class MarcarOrdenadaOrdenCompraRequest
{
    public DateOnly? FechaEsperada { get; set; }
    public string? Observacion { get; set; }
}

public class RecibirOrdenCompraLoteRequest
{
    public int OrdenCompraLineaId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public class RecibirOrdenCompraRequest
{
    public string? Documento { get; set; }
    public string? Observacion { get; set; }
    public bool CerrarCorto { get; set; }
    public List<RecibirOrdenCompraLoteRequest> Lotes { get; set; } = [];
}

public class RecepcionOrdenCompraLineaResultado
{
    public int OrdenCompraLineaId { get; set; }
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int CantidadPendiente { get; set; }
}

public class RecepcionOrdenCompraResultado
{
    public int OrdenCompraId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Referencia { get; set; } = string.Empty;
    public DateTimeOffset FechaRecepcion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal TotalRecibido { get; set; }
    public List<RecepcionOrdenCompraLineaResultado> Lineas { get; set; } = [];
}

public class CerrarCortoOrdenCompraRequest
{
    public string? Motivo { get; set; }
}

public class CancelarOrdenCompraRequest
{
    public string? Motivo { get; set; }
}
