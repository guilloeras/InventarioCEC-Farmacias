using Inventario.Api.Contracts.Auth;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class AuthService(
    ApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IRefreshTokenService refreshTokenService,
    IPerfilService perfilService) : IAuthService
{
    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var nombreUsuario = request.NombreUsuario.Trim();

        var usuario = await dbContext.Usuarios
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.NombreUsuario == nombreUsuario && x.Activo,
                cancellationToken);

        if (usuario is null)
        {
            passwordHasher.Verify(request.Password, Pbkdf2PasswordHasher.DummyHash);
            return null;
        }

        if (!passwordHasher.Verify(request.Password, usuario.PasswordHash))
        {
            return null;
        }

        var perfiles = await perfilService.ObtenerCodigosPerfilesAsync(usuario.Id, cancellationToken);
        var permisos = await perfilService.ObtenerCodigosPermisosAsync(usuario.Id, cancellationToken);
        var accessToken = tokenService.Generar(usuario, perfiles, permisos);
        var refreshToken = await refreshTokenService.EmitirAsync(usuario.Id, ip, cancellationToken);

        return CrearRespuesta(usuario, accessToken, refreshToken, perfiles, permisos);
    }

    public async Task<LoginResponse?> RefreshAsync(
        RefreshTokenRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var rotado = await refreshTokenService.RotarAsync(request.RefreshToken, ip, cancellationToken);

        if (rotado is null)
        {
            return null;
        }

        var perfiles = await perfilService.ObtenerCodigosPerfilesAsync(rotado.Usuario.Id, cancellationToken);
        var permisos = await perfilService.ObtenerCodigosPermisosAsync(rotado.Usuario.Id, cancellationToken);
        var accessToken = tokenService.Generar(rotado.Usuario, perfiles, permisos);
        return CrearRespuesta(rotado.Usuario, accessToken, rotado.Token, perfiles, permisos);
    }

    public Task LogoutAsync(
        LogoutRequest request,
        string? ip,
        CancellationToken cancellationToken) =>
        refreshTokenService.RevocarAsync(request.RefreshToken, ip, "LOGOUT", cancellationToken);

    private static LoginResponse CrearRespuesta(
        Usuario usuario,
        TokenGenerado accessToken,
        RefreshTokenEmitido refreshToken,
        IReadOnlyList<string> perfiles,
        IReadOnlyList<string> permisos) =>
        new(
            accessToken.AccessToken,
            "Bearer",
            accessToken.ExpiraEnSegundos,
            accessToken.ExpiraEn,
            refreshToken.Token,
            refreshToken.ExpiraEn,
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.Rol,
            perfiles,
            permisos);
}
