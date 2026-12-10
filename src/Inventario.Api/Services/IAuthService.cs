using Inventario.Api.Contracts.Auth;

namespace Inventario.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        string? ip,
        CancellationToken cancellationToken);

    Task<LoginResponse?> RefreshAsync(
        RefreshTokenRequest request,
        string? ip,
        CancellationToken cancellationToken);

    Task LogoutAsync(
        LogoutRequest request,
        string? ip,
        CancellationToken cancellationToken);
}
