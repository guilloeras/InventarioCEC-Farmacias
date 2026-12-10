namespace Inventario.Api.Domain.Entities;

public sealed class AlertaStockMinimo
{
    public long Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int StockActual { get; set; }
    public int StockMinimo { get; set; }
    public DateTimeOffset FechaDeteccion { get; set; } = DateTimeOffset.UtcNow;
    public bool Atendida { get; set; }
    public DateTimeOffset? FechaAtencion { get; set; }
    public string? Mensaje { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
