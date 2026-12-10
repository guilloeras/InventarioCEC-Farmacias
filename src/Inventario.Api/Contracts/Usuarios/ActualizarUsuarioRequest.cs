using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Usuarios;

public sealed class ActualizarUsuarioRequest
{
    [Required]
    [StringLength(180, MinimumLength = 3)]
    public string NombreCompleto { get; init; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Rol { get; init; } = string.Empty;

    public IReadOnlyList<string> PerfilesAdicionales { get; init; } = [];

    public int? SucursalId { get; init; }
    public bool Activo { get; init; } = true;
}
