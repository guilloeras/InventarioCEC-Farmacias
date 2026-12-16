using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class ConsumoExternoLinea
{
    public long Id { get; set; }
    public long ConsumoExternoId { get; set; }
    public ConsumoExterno ConsumoExterno { get; set; } = null!;
    public string CodigoExterno { get; set; } = string.Empty;
    public int? ArticuloId { get; set; }
    public Articulo? Articulo { get; set; }
    public int? LoteId { get; set; }
    public Lote? Lote { get; set; }
    public string? CodigoLote { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public int CantidadRevertida { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal PorcentajeImpuesto { get; set; }
    public TipoImpuestoArticulo TipoImpuesto { get; set; }
    public ModoImpuestoConsumo ModoImpuesto { get; set; }
    public decimal TotalLinea { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal CostoLinea { get; set; }
    public string? MensajeError { get; set; }

    public ICollection<ConsumoExternoReversionLinea> Reversiones { get; set; } = [];
}
