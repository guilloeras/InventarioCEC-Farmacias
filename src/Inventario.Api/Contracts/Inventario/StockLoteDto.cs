namespace Inventario.Api.Contracts.Inventario;

public sealed class StockLoteDto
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
