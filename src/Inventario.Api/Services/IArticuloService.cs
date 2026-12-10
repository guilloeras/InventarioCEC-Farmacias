using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Common;

namespace Inventario.Api.Services;

public interface IArticuloService
{
    Task<PagedResult<ArticuloDto>> ListarAsync(
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool desc = false);

    Task<ArticuloDto> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task<ArticuloDto> CrearAsync(CrearArticuloRequest request, CancellationToken cancellationToken);

    Task<ArticuloDto> ActualizarAsync(int id, ActualizarArticuloRequest request, CancellationToken cancellationToken);

    Task DesactivarAsync(int id, CancellationToken cancellationToken);
}
