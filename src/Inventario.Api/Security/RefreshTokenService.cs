using System.Security.Cryptography;
using System.Text;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Inventario.Api.Security;

public sealed class RefreshTokenService(
    ApplicationDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    ILogger<RefreshTokenService> logger) : IRefreshTokenService
{
    private static readonly TimeSpan RetencionTokensRevocados = TimeSpan.FromDays(30);

    public async Task<RefreshTokenEmitido> EmitirAsync(
        int usuarioId,
        string? ip,
        CancellationToken cancellationToken)
    {
        var ahora = timeProvider.GetUtcNow();
        var token = GenerarToken();
        var entidad = new RefreshToken
        {
            UsuarioId = usuarioId,
            TokenHash = HashToken(token),
            CreadoEn = ahora,
            ExpiraEn = ahora.AddDays(jwtOptions.Value.RefreshTokenDays),
            CreadoPorIp = ip
        };

        dbContext.RefreshTokens.Add(entidad);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new RefreshTokenEmitido(token, entidad.ExpiraEn);
    }

    public async Task<RefreshTokenRotado?> RotarAsync(
        string token,
        string? ip,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var ahora = timeProvider.GetUtcNow();
        var hash = HashToken(token);

        var existente = await dbContext.RefreshTokens
            .Include(x => x.Usuario)
            .SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);

        if (existente is null)
        {
            return null;
        }

        if (existente.RevocadoEn is not null)
        {
            if (existente.ReemplazadoPorTokenHash is not null)
            {
                logger.LogWarning(
                    "Se detectó reutilización de un refresh token rotado para el usuario {UsuarioId}. Se revocan todas las sesiones.",
                    existente.UsuarioId);

                await RevocarTodosAsync(
                    existente.UsuarioId,
                    ip,
                    "REUTILIZACION_DETECTADA",
                    cancellationToken);
            }

            return null;
        }

        if (existente.ExpiraEn <= ahora)
        {
            existente.RevocadoEn = ahora;
            existente.RevocadoPorIp = ip;
            existente.MotivoRevocacion = "EXPIRADO";
            await dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }

        if (!existente.Usuario.Activo)
        {
            existente.RevocadoEn = ahora;
            existente.RevocadoPorIp = ip;
            existente.MotivoRevocacion = "USUARIO_INACTIVO";
            await dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }

        var nuevoToken = GenerarToken();
        var nuevoHash = HashToken(nuevoToken);
        var expiraEn = ahora.AddDays(jwtOptions.Value.RefreshTokenDays);

        existente.RevocadoEn = ahora;
        existente.RevocadoPorIp = ip;
        existente.MotivoRevocacion = "ROTACION";
        existente.ReemplazadoPorTokenHash = nuevoHash;

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UsuarioId = existente.UsuarioId,
            TokenHash = nuevoHash,
            CreadoEn = ahora,
            ExpiraEn = expiraEn,
            CreadoPorIp = ip
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning(
                "Se detectó una rotación concurrente del refresh token para el usuario {UsuarioId}.",
                existente.UsuarioId);

            return null;
        }

        return new RefreshTokenRotado(
            existente.Usuario,
            new RefreshTokenEmitido(nuevoToken, expiraEn));
    }

    public async Task RevocarAsync(
        string token,
        string? ip,
        string motivo,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        var hash = HashToken(token);

        var existente = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == hash && x.RevocadoEn == null, cancellationToken);

        if (existente is null)
        {
            return;
        }

        existente.RevocadoEn = timeProvider.GetUtcNow();
        existente.RevocadoPorIp = ip;
        existente.MotivoRevocacion = motivo;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> RevocarTodosAsync(
        int usuarioId,
        string? ip,
        string motivo,
        CancellationToken cancellationToken)
    {
        var ahora = timeProvider.GetUtcNow();

        return await dbContext.RefreshTokens
            .Where(x => x.UsuarioId == usuarioId && x.RevocadoEn == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.RevocadoEn, ahora)
                    .SetProperty(x => x.RevocadoPorIp, ip)
                    .SetProperty(x => x.MotivoRevocacion, motivo),
                cancellationToken);
    }

    public async Task<int> LimpiarExpiradosAsync(CancellationToken cancellationToken)
    {
        var corte = timeProvider.GetUtcNow().Subtract(RetencionTokensRevocados);

        return await dbContext.RefreshTokens
            .Where(x => x.ExpiraEn < corte || (x.RevocadoEn != null && x.RevocadoEn < corte))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static string GenerarToken() =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
