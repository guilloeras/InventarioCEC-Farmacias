using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;

namespace Inventario.Api.Services;

public interface IOrdenCompraService
{
    Task<PagedResult<OrdenCompraDto>> ListarAsync(
        string? buscar,
        Domain.Enums.EstadoOrdenCompra? estado,
        int? proveedorId,
        int? sucursalSolicitanteId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<OrdenCompraDto> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task<OrdenCompraDto> CrearAsync(
        CrearOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken);

    Task<OrdenCompraDto> MarcarOrdenadaAsync(
        int id,
        MarcarOrdenadaOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken);

    Task<OrdenCompraDto> CancelarAsync(
        int id,
        CancelarOrdenCompraRequest request,
        CancellationToken cancellationToken);

    Task<OrdenCompraDto> CerrarCortoAsync(
        int id,
        CerrarCortoOrdenCompraRequest request,
        CancellationToken cancellationToken);

    Task<RecepcionOrdenCompraResultado> RecibirAsync(
        int id,
        RecibirOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken);
}
