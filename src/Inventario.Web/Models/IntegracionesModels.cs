namespace Inventario.Web.Models;

public sealed class ConsumoExternoLineaRequestWeb
{
    public string CodigoExterno { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal? PrecioUnitario { get; set; }
    public decimal? BaseImponible { get; set; }
    public decimal? Impuesto { get; set; }
    public decimal? PorcentajeImpuesto { get; set; }
    public string? TipoImpuesto { get; set; }
    public decimal? TotalLinea { get; set; }
    public string? ModoImpuesto { get; set; }
}

public sealed class ConsumoExternoRequestWeb
{
    public string Sistema { get; set; } = string.Empty;
    public string? SucursalCodigoExterno { get; set; }
    public int? SucursalId { get; set; }
    public string ReferenciaExterna { get; set; } = string.Empty;
    public DateTimeOffset? FechaEvento { get; set; }
    public string? Observacion { get; set; }
    public string? ModoImpuesto { get; set; }
    public List<ConsumoExternoLineaRequestWeb> Lineas { get; set; } = [];
}

public sealed class ConsumoLoteWeb
{
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal CostoLinea { get; set; }
}

public sealed class ConsumoExternoLineaResultadoWeb
{
    public long LineaId { get; set; }
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public int CantidadRevertida { get; set; }
    public string? MensajeError { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal PorcentajeImpuesto { get; set; }
    public string TipoImpuesto { get; set; } = string.Empty;
    public string ModoImpuesto { get; set; } = string.Empty;
    public decimal TotalLinea { get; set; }
    public decimal CostoTotal { get; set; }
    public List<ConsumoLoteWeb> Lotes { get; set; } = [];
}

public sealed class ConsumoExternoResultadoWeb
{
    public long Id { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaEvento { get; set; }
    public DateTimeOffset FechaProcesado { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public decimal CostoTotal { get; set; }
    public bool Idempotente { get; set; }
    public int Intentos { get; set; }
    public string? MensajeError { get; set; }
    public List<ConsumoExternoLineaResultadoWeb> Lineas { get; set; } = [];
}

public sealed class ConsumoExternoResumenWeb
{
    public long Id { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaEvento { get; set; }
    public DateTimeOffset FechaProcesado { get; set; }
    public int CantidadLineas { get; set; }
    public int Intentos { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public decimal CostoTotal { get; set; }
    public decimal TotalReintegrado { get; set; }
    public string? MensajeError { get; set; }
}

public sealed class ReversionConsumoLineaRequestWeb
{
    public long? ConsumoExternoLineaId { get; set; }
    public string? CodigoExterno { get; set; }
    public int Cantidad { get; set; }
}

public sealed class ReversionConsumoRequestWeb
{
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public string ReferenciaReversion { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public List<ReversionConsumoLineaRequestWeb> Lineas { get; set; } = [];
}

public sealed class ReversionConsumoLineaResultadoWeb
{
    public long ConsumoExternoLineaId { get; set; }
    public string CodigoExterno { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal MontoReintegrado { get; set; }
    public decimal CostoUnitario { get; set; }
}

public sealed class ReversionConsumoResultadoWeb
{
    public long Id { get; set; }
    public long ConsumoExternoId { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public string ReferenciaReversion { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string? Motivo { get; set; }
    public string EstadoConsumo { get; set; } = string.Empty;
    public decimal TotalReintegrado { get; set; }
    public bool Idempotente { get; set; }
    public List<ReversionConsumoLineaResultadoWeb> Lineas { get; set; } = [];
}

public sealed class MapeoArticuloExternoDtoWeb
{
    public int Id { get; set; }
    public int IntegracionSistemaId { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int? SucursalId { get; set; }
    public string? SucursalCodigo { get; set; }
    public string? SucursalNombre { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class MapeoArticuloExternoFormWeb
{
    public string Sistema { get; set; } = string.Empty;
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public int? SucursalId { get; set; }
    public bool Activo { get; set; } = true;
}
