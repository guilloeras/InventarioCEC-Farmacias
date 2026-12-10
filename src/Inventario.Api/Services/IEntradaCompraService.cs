using Inventario.Api.Contracts.Entradas;

namespace Inventario.Api.Services;

public interface IEntradaCompraService
{
    Task<EntradaCompraResultado> RegistrarAsync(
        EntradaCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken);
}
