using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;

namespace Inventario.Api.Services;

public interface IProveedorService
{
    Task<PagedResult<ProveedorDto>> ListarAsync(
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ProveedorDto> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task<ProveedorDto> CrearAsync(
        CrearProveedorRequest request,
        CancellationToken cancellationToken);

    Task<ProveedorDto> ActualizarAsync(
        int id,
        ActualizarProveedorRequest request,
        CancellationToken cancellationToken);

    Task DesactivarAsync(int id, CancellationToken cancellationToken);
}
