using Inventario.Api.Contracts.Reposicion;

namespace Inventario.Api.Services;

public interface IConfiguracionReposicionService
{
    Task<ConfiguracionReposicionArticuloDto> ObtenerArticuloAsync(
        int articuloId,
        CancellationToken cancellationToken);

    Task<ConfiguracionReposicionArticuloDto> UpsertArticuloAsync(
        int articuloId,
        UpsertConfiguracionReposicionArticuloRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ConfiguracionReposicionSucursalDto>> ListarSucursalAsync(
        int sucursalId,
        CancellationToken cancellationToken);

    Task<ConfiguracionReposicionSucursalDto> ObtenerSucursalAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken);

    Task<ConfiguracionReposicionSucursalDto> UpsertSucursalAsync(
        int sucursalId,
        int articuloId,
        UpsertConfiguracionReposicionSucursalRequest request,
        CancellationToken cancellationToken);

    Task EliminarSucursalAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken);
}
