using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Inventario;

namespace Inventario.Api.Services;

public interface IInventarioService
{
    Task<PagedResult<StockLoteDto>> ObtenerStockAsync(
        int? sucursalId,
        int? articuloId,
        string? buscar,
        bool soloConStock,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false);

    Task<IReadOnlyList<StockLoteDto>> ObtenerStockParaExportacionAsync(
        int? sucursalId,
        int? articuloId,
        string? buscar,
        bool soloConStock,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false);

    Task<PagedResult<KardexMovimientoDto>> ObtenerKardexAsync(
        int? sucursalId,
        int? articuloId,
        int? loteId,
        string? tipoMovimiento,
        DateOnly? desde,
        DateOnly? hasta,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false,
        string? buscar = null);

    Task<IReadOnlyList<KardexMovimientoDto>> ObtenerKardexParaExportacionAsync(
        int? sucursalId,
        int? articuloId,
        int? loteId,
        string? tipoMovimiento,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false,
        string? buscar = null);

    Task<SalidaFefoResultado> DescontarStockFefoAsync(
        SalidaFefoRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<MovimientoFefoDto> Movimientos, decimal CostoTotal)> EjecutarFefoAsync(
        int sucursalId,
        int articuloId,
        int cantidad,
        Domain.Enums.TipoMovimientoKardex tipoMovimiento,
        string referencia,
        string? observacion,
        int usuarioId,
        DateTimeOffset fechaMovimiento,
        DateOnly fechaCorte,
        CancellationToken cancellationToken = default);

    Task<TraspasoResultado> TrasladarAsync(
        TraspasoRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default);

    Task<MermaResultado> RegistrarMermaAsync(
        MermaRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MotivoMermaDto>> ObtenerMotivosMermaAsync(
        bool soloActivos,
        CancellationToken cancellationToken = default);

    Task<MotivoMermaDto> ObtenerMotivoMermaAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<MotivoMermaDto> CrearMotivoMermaAsync(
        UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken = default);

    Task<MotivoMermaDto> ActualizarMotivoMermaAsync(
        int id,
        UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken = default);

    Task DesactivarMotivoMermaAsync(
        int id,
        CancellationToken cancellationToken = default);
}

