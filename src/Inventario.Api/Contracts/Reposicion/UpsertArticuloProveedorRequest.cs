using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class UpsertArticuloProveedorRequest
{
    [Range(1, int.MaxValue)]
    public int ProveedorId { get; init; }

    [Range(1, int.MaxValue)]
    public int ArticuloId { get; init; }

    [StringLength(60)]
    public string? CodigoProveedor { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal PrecioCompra { get; init; }

    [Range(1, 100000)]
    public int UnidadesPorEmpaque { get; init; } = 1;

    [Range(0, 365)]
    public int? DiasEntrega { get; init; }

    [Range(1, 100000)]
    public int CantidadMinima { get; init; } = 1;

    public bool Preferida { get; init; }
    public bool Activo { get; init; } = true;
}
