namespace Inventario.Api.Domain.Entities;

public sealed class RecepcionOrdenCompra
{
    public int Id { get; set; }
    public int OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;
    public DateTimeOffset FechaRecepcion { get; set; } = DateTimeOffset.UtcNow;
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public string? Documento { get; set; }
    public string? Observacion { get; set; }
    public decimal Total { get; set; }
    public string ReferenciaKardex { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<RecepcionOrdenCompraDetalle> Detalles { get; set; } = [];
}
