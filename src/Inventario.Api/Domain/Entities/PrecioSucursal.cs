namespace Inventario.Api.Domain.Entities;

public sealed class PrecioSucursal
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public decimal PrecioVenta { get; set; }
    public decimal? PrecioMinimo { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset VigenteDesde { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];
}
