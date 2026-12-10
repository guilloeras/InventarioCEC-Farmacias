using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Usuarios;

namespace Inventario.Api.Services;

public interface IUsuarioService
{
    Task<PagedResult<UsuarioDto>> ListarAsync(
        string? buscar,
        string? rol,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<UsuarioDto> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, CancellationToken cancellationToken);

    Task<UsuarioDto> ActualizarAsync(
        int id,
        ActualizarUsuarioRequest request,
        int usuarioActualId,
        string? ip,
        CancellationToken cancellationToken);

    Task DesactivarAsync(
        int id,
        int usuarioActualId,
        string? ip,
        CancellationToken cancellationToken);

    Task ResetPasswordAsync(
        int id,
        ResetPasswordRequest request,
        string? ip,
        CancellationToken cancellationToken);

    Task CambiarPasswordAsync(
        int usuarioId,
        CambiarPasswordRequest request,
        string? ip,
        CancellationToken cancellationToken);
}
