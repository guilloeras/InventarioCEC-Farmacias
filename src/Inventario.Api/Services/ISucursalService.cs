using Inventario.Api.Contracts.Sucursales;

namespace Inventario.Api.Services;

public interface ISucursalService
{
    Task<IReadOnlyList<SucursalDto>> ListarAsync(bool? activo, CancellationToken cancellationToken);
    Task<SucursalDto> ObtenerAsync(int id, CancellationToken cancellationToken);
    Task<SucursalDto> CrearAsync(CrearSucursalRequest request, CancellationToken cancellationToken);
    Task<SucursalDto> ActualizarAsync(int id, ActualizarSucursalRequest request, CancellationToken cancellationToken);
    Task DesactivarAsync(int id, CancellationToken cancellationToken);
}
