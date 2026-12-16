using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Integraciones;

public sealed class ConsumoExternoLineaResultadoDto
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
    public TipoImpuestoArticulo TipoImpuesto { get; set; }
    public ModoImpuestoConsumo ModoImpuesto { get; set; }
    public decimal TotalLinea { get; set; }
    public decimal CostoTotal { get; set; }
    public IReadOnlyList<ConsumoLoteDto> Lotes { get; set; } = [];
}

public sealed class ConsumoLoteDto
{
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal CostoLinea { get; set; }
}

public sealed class ConsumoExternoResultadoDto
{
    public long Id { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public EstadoConsumoExterno Estado { get; set; }
    public DateTimeOffset FechaEvento { get; set; }
    public DateTimeOffset FechaProcesado { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public decimal CostoTotal { get; set; }
    public bool Idempotente { get; set; }
    public int Intentos { get; set; }
    public string? MensajeError { get; set; }
    public IReadOnlyList<ConsumoExternoLineaResultadoDto> Lineas { get; set; } = [];
}

