namespace Inventario.Api.Domain.Entities;

public sealed class ConsumoExternoReversionLinea
{
    public long Id { get; set; }
    public long ReversionId { get; set; }
    public ConsumoExternoReversion Reversion { get; set; } = null!;
    public long ConsumoExternoLineaId { get; set; }
    public ConsumoExternoLinea ConsumoExternoLinea { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal MontoReintegrado { get; set; }
    public decimal CostoUnitario { get; set; }
}
