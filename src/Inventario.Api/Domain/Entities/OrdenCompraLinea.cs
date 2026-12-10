namespace Inventario.Api.Domain.Entities;

public sealed class OrdenCompraLinea
{
    public int Id { get; set; }
    public int OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int ArticuloProveedorId { get; set; }
    public ArticuloProveedor ArticuloProveedor { get; set; } = null!;

    /// <summary>Código del proveedor al momento de crear el pedido (snapshot).</summary>
    public string? CodigoProveedor { get; set; }
    public int CantidadSolicitada { get; set; }
    public int CantidadRecibida { get; set; }
    public decimal CostoUnitario { get; set; }
    public bool Activa { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<RecepcionOrdenCompraDetalle> Recepciones { get; set; } = [];
}
