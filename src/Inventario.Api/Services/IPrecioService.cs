using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Precios;

namespace Inventario.Api.Services;

public interface IPrecioService
{
    Task<PagedResult<PrecioSucursalDto>> ListarPorSucursalAsync(
        int sucursalId,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PrecioSucursalDto> UpsertAsync(
        UpsertPrecioSucursalRequest request,
        CancellationToken cancellationToken);

    Task DesactivarAsync(int id, CancellationToken cancellationToken);

    Task<int> RecalcularAsync(int sucursalId, CancellationToken cancellationToken);

    Task<PrecioSugeridoDto> CalcularSugeridoAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken);
}
