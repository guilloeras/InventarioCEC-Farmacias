using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class RecibirOrdenCompraLoteRequest
{
    [Range(1, int.MaxValue)]
    public int OrdenCompraLineaId { get; init; }

    [Required]
    [StringLength(60, MinimumLength = 1)]
    public string CodigoLote { get; init; } = string.Empty;

    public DateOnly? FechaFabricacion { get; init; }

    [Required]
    public DateOnly FechaVencimiento { get; init; }

    [Range(1, int.MaxValue)]
    public int Cantidad { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal CostoUnitario { get; init; }
}

public sealed class RecibirOrdenCompraRequest
{
    [StringLength(100)]
    public string? Documento { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }

    /// <summary>
    /// Si es true, la diferencia no recibida se cierra y el pedido queda CerradaCorta.
    /// Si es false y falta mercadería, el pedido queda Parcial.
    /// </summary>
    public bool CerrarCorto { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "La recepción debe incluir al menos un lote.")]
    public IReadOnlyList<RecibirOrdenCompraLoteRequest> Lotes { get; init; } = [];
}
