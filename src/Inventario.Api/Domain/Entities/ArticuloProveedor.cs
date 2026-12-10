namespace Inventario.Api.Domain.Entities;

public sealed class ArticuloProveedor
{
    public int Id { get; set; }
    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public string? CodigoProveedor { get; set; }
    public decimal PrecioCompra { get; set; }
    public int UnidadesPorEmpaque { get; set; } = 1;
    public int? DiasEntrega { get; set; }
    public int CantidadMinima { get; set; } = 1;
    public bool Preferida { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<OrdenCompraLinea> LineasOrdenCompra { get; set; } = [];
}
