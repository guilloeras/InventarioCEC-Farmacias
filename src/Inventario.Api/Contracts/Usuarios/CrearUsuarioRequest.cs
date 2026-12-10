using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Usuarios;

public sealed class CrearUsuarioRequest
{
    [Required]
    [StringLength(80, MinimumLength = 3)]
    public string NombreUsuario { get; init; } = string.Empty;

    [Required]
    [StringLength(180, MinimumLength = 3)]
    public string NombreCompleto { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Rol { get; init; } = string.Empty;

    public IReadOnlyList<string> PerfilesAdicionales { get; init; } = [];

    public int? SucursalId { get; init; }
}
