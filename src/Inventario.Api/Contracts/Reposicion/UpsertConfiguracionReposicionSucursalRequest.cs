using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class UpsertConfiguracionReposicionSucursalRequest
{
    [Range(0, 1000000)]
    public int? StockMinimoLocal { get; init; }
}
