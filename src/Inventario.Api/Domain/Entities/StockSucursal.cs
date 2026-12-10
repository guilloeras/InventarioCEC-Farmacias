namespace Inventario.Api.Domain.Entities;

public sealed class StockSucursal
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int LoteId { get; set; }
    public Lote Lote { get; set; } = null!;
    public int StockFisico { get; set; }
    public int StockReservado { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
