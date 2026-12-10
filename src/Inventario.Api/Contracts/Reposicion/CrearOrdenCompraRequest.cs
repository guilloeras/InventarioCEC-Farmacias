using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class CrearOrdenCompraLineaRequest
{
    [Range(1, int.MaxValue)]
    public int ArticuloId { get; init; }

    [Range(1, int.MaxValue)]
    public int ArticuloProveedorId { get; init; }

    [Range(1, int.MaxValue)]
    public int Cantidad { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal CostoUnitario { get; init; }

    [StringLength(60)]
    public string? CodigoProveedor { get; init; }
}

public sealed class CrearOrdenCompraRequest
{
    [Range(1, int.MaxValue)]
    public int ProveedorId { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalSolicitanteId { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }

    public bool MarcarComoOrdenada { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "El pedido debe incluir al menos una línea.")]
    public IReadOnlyList<CrearOrdenCompraLineaRequest> Lineas { get; init; } = [];
}
