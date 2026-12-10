using Inventario.Api.Domain.Entities;

namespace Inventario.Api.Security;

public sealed record RefreshTokenEmitido(string Token, DateTimeOffset ExpiraEn);

public sealed record RefreshTokenRotado(Usuario Usuario, RefreshTokenEmitido Token);

public interface IRefreshTokenService
{
    Task<RefreshTokenEmitido> EmitirAsync(int usuarioId, string? ip, CancellationToken cancellationToken);
    Task<RefreshTokenRotado?> RotarAsync(string token, string? ip, CancellationToken cancellationToken);
    Task RevocarAsync(string token, string? ip, string motivo, CancellationToken cancellationToken);
    Task<int> RevocarTodosAsync(int usuarioId, string? ip, string motivo, CancellationToken cancellationToken);
    Task<int> LimpiarExpiradosAsync(CancellationToken cancellationToken);
}
