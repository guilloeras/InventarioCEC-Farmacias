using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Auth;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [StringLength(80, MinimumLength = 3)]
    public string NombreUsuario { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;
}
