using Inventario.Api.Contracts.Reportes;

namespace Inventario.Api.Services;

public interface IReporteService
{
    Task<ValoracionInventarioDto> ObtenerValoracionInventarioAsync(CancellationToken cancellationToken = default);
    Task<AntiguedadVencimientoDto> ObtenerAntiguedadVencimientosAsync(CancellationToken cancellationToken = default);
}
