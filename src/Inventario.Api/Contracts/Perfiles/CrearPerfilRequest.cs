using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Perfiles;

public sealed class CrearPerfilRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(300)]
    public string? Descripcion { get; init; }

    public bool Activo { get; init; } = true;
    public bool EsAdministrador { get; init; }
    public IReadOnlyList<int> PermisoIds { get; init; } = [];
}
