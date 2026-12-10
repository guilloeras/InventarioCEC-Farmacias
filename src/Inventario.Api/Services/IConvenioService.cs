using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Convenios;

namespace Inventario.Api.Services;

public interface IConvenioService
{
    Task<PagedResult<ConvenioDto>> ListarAsync(
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool desc = false);

    Task<ConvenioDto> ObtenerAsync(int id, CancellationToken cancellationToken);
    Task<ConvenioDto> CrearAsync(CrearConvenioRequest request, CancellationToken cancellationToken);
    Task<ConvenioDto> ActualizarAsync(int id, ActualizarConvenioRequest request, CancellationToken cancellationToken);
    Task DesactivarAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<TarifarioPrecioDto>> ListarTarifariosAsync(
        int convenioId,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<TarifarioPrecioDto> UpsertTarifarioAsync(
        int convenioId,
        UpsertTarifarioPrecioRequest request,
        CancellationToken cancellationToken);

    Task DesactivarTarifarioAsync(int id, CancellationToken cancellationToken);
}
