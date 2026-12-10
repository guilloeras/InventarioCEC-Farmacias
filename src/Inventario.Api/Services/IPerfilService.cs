using Inventario.Api.Contracts.Perfiles;

namespace Inventario.Api.Services;

public interface IPerfilService
{
    Task<IReadOnlyList<PerfilDto>> ListarPerfilesAsync(bool? activo, CancellationToken cancellationToken);
    Task<IReadOnlyList<PermisoDto>> ListarPermisosAsync(CancellationToken cancellationToken);
    Task<PerfilConPermisosDto> ObtenerAsync(int id, CancellationToken cancellationToken);
    Task<PerfilDto> CrearAsync(CrearPerfilRequest request, CancellationToken cancellationToken);
    Task<PerfilDto> ActualizarAsync(int id, ActualizarPerfilRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ObtenerCodigosPerfilesAsync(int usuarioId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ObtenerCodigosPermisosAsync(int usuarioId, CancellationToken cancellationToken);
    Task<bool> ExistePerfilActivoAsync(string codigo, CancellationToken cancellationToken);
    Task<bool> EsAdministradorAsync(string codigo, CancellationToken cancellationToken);
    Task<bool> ExisteOtroAdministradorActivoAsync(int usuarioId, CancellationToken cancellationToken);
    Task AsignarAsync(
        int usuarioId,
        AsignarPerfilesRequest request,
        string? ip,
        string motivo,
        CancellationToken cancellationToken);
    Task AsignarAsync(
        int usuarioId,
        string perfilPrincipal,
        IEnumerable<string> perfilesAdicionales,
        string? ip,
        string motivo,
        CancellationToken cancellationToken);
}
