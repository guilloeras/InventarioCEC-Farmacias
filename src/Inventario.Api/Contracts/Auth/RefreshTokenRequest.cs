using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Auth;

public sealed class RefreshTokenRequest
{
    [Required(ErrorMessage = "El refresh token es obligatorio.")]
    [StringLength(512)]
    public string RefreshToken { get; init; } = string.Empty;
}
