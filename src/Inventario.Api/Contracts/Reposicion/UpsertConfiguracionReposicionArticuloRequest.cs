using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class UpsertConfiguracionReposicionArticuloRequest
{
    [Range(1, 100000)]
    public int? CantidadFijaReposicion { get; init; }

    [Range(1, 365)]
    public int? DiasCobertura { get; init; }

    [Range(0, 365)]
    public int DiasSeguridad { get; init; } = 3;
}
