namespace Inventario.Api.Contracts.Auth;

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    DateTimeOffset ExpiraEn,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiraEn,
    int UsuarioId,
    string NombreUsuario,
    string NombreCompleto,
    string Rol,
    IReadOnlyList<string>? Perfiles = null,
    IReadOnlyList<string>? Permisos = null);
