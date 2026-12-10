using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Perfiles;

public sealed class AsignarPerfilesRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string PerfilPrincipal { get; init; } = string.Empty;

    public IReadOnlyList<string> PerfilesAdicionales { get; init; } = [];
}
