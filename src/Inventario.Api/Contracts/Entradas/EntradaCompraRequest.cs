using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Entradas;

public sealed class EntradaCompraLineaRequest
{
    [Range(1, int.MaxValue)]
    public int ArticuloId { get; init; }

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

public sealed class EntradaCompraRequest
{
    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [StringLength(100)]
    public string? Documento { get; init; }

    [StringLength(150)]
    public string? Proveedor { get; init; }

    public DateTimeOffset? FechaDocumento { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "La entrada debe incluir al menos una línea.")]
    public IReadOnlyList<EntradaCompraLineaRequest> Items { get; init; } = [];

    [StringLength(500)]
    public string? Observacion { get; init; }
}
