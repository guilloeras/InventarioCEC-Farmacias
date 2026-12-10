using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class CerrarCortoOrdenCompraRequest
{
    [StringLength(500)]
    public string? Motivo { get; init; }
}

public sealed class CancelarOrdenCompraRequest
{
    [StringLength(500)]
    public string? Motivo { get; init; }
}
