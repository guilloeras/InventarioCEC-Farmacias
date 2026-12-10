namespace Inventario.Api.Domain.Entities;

public sealed class RecepcionOrdenCompraDetalle
{
    public int Id { get; set; }
    public int RecepcionOrdenCompraId { get; set; }
    public RecepcionOrdenCompra Recepcion { get; set; } = null!;
    public int OrdenCompraLineaId { get; set; }
    public OrdenCompraLinea OrdenCompraLinea { get; set; } = null!;
    public int LoteId { get; set; }
    public Lote Lote { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
