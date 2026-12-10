using Inventario.Api.Contracts.Reportes;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed class ReportesController(IReporteService reporteService) : ControllerBase
{
    [HttpGet("valoracion-inventario")]
    [Authorize(Policy = PermisosSistema.ReportesFinancieros)]
    [ProducesResponseType<ValoracionInventarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ValoracionInventarioDto>> ObtenerValoracionInventario(
        CancellationToken cancellationToken)
    {
        var resultado = await reporteService.ObtenerValoracionInventarioAsync(cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("antiguedad-vencimientos")]
    [ProducesResponseType<AntiguedadVencimientoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AntiguedadVencimientoDto>> ObtenerAntiguedadVencimientos(
        CancellationToken cancellationToken)
    {
        var resultado = await reporteService.ObtenerAntiguedadVencimientosAsync(cancellationToken);
        return Ok(resultado);
    }
}
