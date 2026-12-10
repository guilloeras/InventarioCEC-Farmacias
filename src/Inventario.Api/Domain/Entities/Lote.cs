namespace Inventario.Api.Domain.Entities;

public sealed class Lote
{
    public int Id { get; set; }
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public decimal CostoUnitario { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<StockSucursal> Stocks { get; set; } = [];
    public ICollection<KardexMovimiento> Movimientos { get; set; } = [];
    public ICollection<RecepcionOrdenCompraDetalle> RecepcionesOrdenCompra { get; set; } = [];
}
