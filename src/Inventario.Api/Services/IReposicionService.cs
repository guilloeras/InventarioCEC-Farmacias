using Inventario.Api.Contracts.Reposicion;

namespace Inventario.Api.Services;

public interface IReposicionService
{
    Task<SugerenciasReposicionDto> ObtenerSugerenciasAsync(
        int sucursalId,
        int? proveedorId,
        bool incluirSinProveedor,
        CancellationToken cancellationToken);
}
