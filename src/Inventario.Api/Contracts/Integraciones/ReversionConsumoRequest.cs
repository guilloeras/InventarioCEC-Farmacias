using System.ComponentModel.DataAnnotations;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Integraciones;

public sealed class ReversionConsumoLineaRequest
{
    public long? ConsumoExternoLineaId { get; init; }

    [StringLength(80)]
    public string? CodigoExterno { get; init; }

    [Range(1, int.MaxValue)]
    public int Cantidad { get; init; }
}

public sealed class ReversionConsumoRequest
{
    [Required, StringLength(50)]
    public string Sistema { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string ReferenciaExterna { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string ReferenciaReversion { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Motivo { get; init; }

    /// <summary>Tipo de evento: Anulacion o Devolucion (distintos eventos de negocio).</summary>
    public TipoReversionConsumo Tipo { get; init; } = TipoReversionConsumo.Devolucion;

    [MinLength(1)]
    public List<ReversionConsumoLineaRequest> Lineas { get; init; } = [];
}
