using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Usuarios;

public sealed class CambiarPasswordRequest
{
    [Required]
    [StringLength(128)]
    public string PasswordActual { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string PasswordNueva { get; init; } = string.Empty;
}
