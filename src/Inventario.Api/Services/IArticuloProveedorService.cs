using Inventario.Api.Contracts.Reposicion;

namespace Inventario.Api.Services;

public interface IArticuloProveedorService
{
    Task<IReadOnlyList<ArticuloProveedorDto>> ListarAsync(
        int? articuloId,
        int? proveedorId,
        bool? activo,
        CancellationToken cancellationToken);

    Task<ArticuloProveedorDto> CrearAsync(
        UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken);

    Task<ArticuloProveedorDto> ActualizarAsync(
        int id,
        UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken);

    Task DesactivarAsync(int id, CancellationToken cancellationToken);
}
