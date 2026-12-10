namespace Inventario.Api.Contracts.Precios;

public sealed class PrecioSugeridoDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public decimal CostoCompra { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal PrecioMinimo { get; set; }
    public string Modo { get; set; } = string.Empty;
}
