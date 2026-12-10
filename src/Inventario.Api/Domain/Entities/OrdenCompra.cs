using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class OrdenCompra
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;

    /// <summary>Sucursal que origina la necesidad.</summary>
    public int SucursalSolicitanteId { get; set; }
    public Sucursal SucursalSolicitante { get; set; } = null!;

    /// <summary>Sucursal que recibe físicamente la mercadería. Por decisión del negocio es Bodega Central.</summary>
    public int SucursalRecepcionId { get; set; }
    public Sucursal SucursalRecepcion { get; set; } = null!;

    public EstadoOrdenCompra Estado { get; set; } = EstadoOrdenCompra.Borrador;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FechaOrden { get; set; }
    public DateOnly? FechaEsperada { get; set; }
    public DateTimeOffset? FechaRecepcion { get; set; }
    public decimal CostoEstimado { get; set; }
    public string? Observacion { get; set; }
    public int? CreadoPorUsuarioId { get; set; }
    public Usuario? CreadoPorUsuario { get; set; }
    public int? RecibidoPorUsuarioId { get; set; }
    public Usuario? RecibidoPorUsuario { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<OrdenCompraLinea> Lineas { get; set; } = [];
    public ICollection<RecepcionOrdenCompra> Recepciones { get; set; } = [];
}
