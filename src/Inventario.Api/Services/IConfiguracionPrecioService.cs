using Inventario.Api.Contracts.Precios;

namespace Inventario.Api.Services;

public interface IConfiguracionPrecioService
{
    Task<ConfiguracionPrecioSucursalDto> ObtenerPorSucursalAsync(
        int sucursalId,
        CancellationToken cancellationToken);

    Task<ConfiguracionPrecioSucursalDto> UpsertAsync(
        UpsertConfiguracionPrecioSucursalRequest request,
        CancellationToken cancellationToken);
}
