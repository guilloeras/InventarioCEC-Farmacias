using System.ComponentModel.DataAnnotations;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Integraciones;

public sealed class ConsumoExternoLineaRequest
{
    [Required, StringLength(80)]
    public string CodigoExterno { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Cantidad { get; init; }

    public decimal? PrecioUnitario { get; init; }
    public decimal? BaseImponible { get; init; }
    public decimal? Impuesto { get; init; }
    public decimal? PorcentajeImpuesto { get; init; }
    public TipoImpuestoArticulo? TipoImpuesto { get; init; }
    public decimal? TotalLinea { get; init; }
    public ModoImpuestoConsumo? ModoImpuesto { get; init; }
}

public sealed class ConsumoExternoRequest
{
    [Required, StringLength(50)]
    public string Sistema { get; init; } = string.Empty;

    [StringLength(60)]
    public string? SucursalCodigoExterno { get; init; }

    public int? SucursalId { get; init; }

    [Required, StringLength(100)]
    public string ReferenciaExterna { get; init; } = string.Empty;

    public DateTimeOffset? FechaEvento { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }

    public ModoImpuestoConsumo? ModoImpuesto { get; init; }

    [MinLength(1)]
    public List<ConsumoExternoLineaRequest> Lineas { get; init; } = [];
}
