using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Usuarios;

public sealed class ResetPasswordRequest
{
    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string PasswordNueva { get; init; } = string.Empty;
}
