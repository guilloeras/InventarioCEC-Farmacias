using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Integraciones;

namespace Inventario.Api.Services;

public interface IMapeoArticuloExternoService
{
    Task<PagedResult<MapeoArticuloExternoDto>> ListarAsync(
        string? sistema,
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default);

    Task<MapeoArticuloExternoDto> CrearAsync(MapeoArticuloExternoForm form, CancellationToken cancellationToken = default);
    Task<MapeoArticuloExternoDto> ActualizarAsync(int id, MapeoArticuloExternoForm form, CancellationToken cancellationToken = default);
    Task DesactivarAsync(int id, CancellationToken cancellationToken = default);
}
