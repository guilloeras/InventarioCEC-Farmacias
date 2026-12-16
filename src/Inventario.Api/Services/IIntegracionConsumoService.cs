using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Services;

public interface IIntegracionConsumoService
{
    Task<ConsumoExternoResultadoDto> RegistrarConsumoAsync(ConsumoExternoRequest request, int usuarioId, CancellationToken cancellationToken = default);
    Task<ConsumoExternoResultadoDto?> ObtenerPorReferenciaAsync(string sistema, string referenciaExterna, CancellationToken cancellationToken = default);
    Task<ConsumoExternoResultadoDto> ReintentarConsumoAsync(long id, int usuarioId, CancellationToken cancellationToken = default);
    Task<ReversionConsumoResultadoDto> RevertirConsumoAsync(ReversionConsumoRequest request, int usuarioId, CancellationToken cancellationToken = default);
    Task<ReversionConsumoResultadoDto?> ObtenerReversionAsync(
        string sistema,
        string referenciaReversion,
        string? referenciaConsumo = null,
        CancellationToken cancellationToken = default);
    Task<PagedResult<ConsumoExternoResumenDto>> ListarConsumosAsync(
        string? sistema,
        EstadoConsumoExterno? estado,
        int? sucursalId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? buscar,
        int page,
        int pageSize,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsumoExternoResumenDto>> ListarConsumosParaExportacionAsync(
        string? sistema,
        EstadoConsumoExterno? estado,
        int? sucursalId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? buscar,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default);
}
