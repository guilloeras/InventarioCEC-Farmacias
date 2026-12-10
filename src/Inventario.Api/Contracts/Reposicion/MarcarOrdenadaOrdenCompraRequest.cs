using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class MarcarOrdenadaOrdenCompraRequest
{
    public DateOnly? FechaEsperada { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }
}
