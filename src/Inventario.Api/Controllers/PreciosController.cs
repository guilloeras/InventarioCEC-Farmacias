using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/precios")]
[Authorize]
public sealed class PreciosController(
    IPrecioService precioService,
    IConfiguracionPrecioService configuracionPrecioService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<PrecioSucursalDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<PrecioSucursalDto>>> Listar(
        [FromQuery] int sucursalId,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return Ok(await precioService.ListarPorSucursalAsync(
            sucursalId,
            activo,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpPut]
    [Authorize(Policy = PermisosSistema.PreciosAdministrar)]
    [ProducesResponseType<PrecioSucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PrecioSucursalDto>> Upsert(
        [FromBody] UpsertPrecioSucursalRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await precioService.UpsertAsync(request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.PreciosAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await precioService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("configuracion")]
    [ProducesResponseType<ConfiguracionPrecioSucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfiguracionPrecioSucursalDto>> ObtenerConfiguracion(
        [FromQuery] int sucursalId,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionPrecioService
            .ObtenerPorSucursalAsync(sucursalId, cancellationToken));
    }

    [HttpPut("configuracion")]
    [Authorize(Policy = PermisosSistema.PreciosAdministrar)]
    [ProducesResponseType<ConfiguracionPrecioSucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConfiguracionPrecioSucursalDto>> GuardarConfiguracion(
        [FromBody] UpsertConfiguracionPrecioSucursalRequest request,
        CancellationToken cancellationToken)
    {
        var configuracion = await configuracionPrecioService
            .UpsertAsync(request, cancellationToken);

        if (configuracion.Modo == Domain.Enums.ModoCalculoPrecio.Automatico)
        {
            await precioService.RecalcularAsync(request.SucursalId, cancellationToken);
        }

        return Ok(configuracion);
    }

    [HttpPost("recalcular")]
    [Authorize(Policy = PermisosSistema.PreciosAdministrar)]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> Recalcular(
        [FromBody] RecalcularPreciosRequest request,
        CancellationToken cancellationToken)
    {
        var actualizados = await precioService.RecalcularAsync(request.SucursalId, cancellationToken);
        return Ok(new { Actualizados = actualizados });
    }

    [HttpGet("sugerido")]
    [ProducesResponseType<PrecioSugeridoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PrecioSugeridoDto>> CalcularSugerido(
        [FromQuery] int sucursalId,
        [FromQuery] int articuloId,
        CancellationToken cancellationToken)
    {
        return Ok(await precioService.CalcularSugeridoAsync(sucursalId, articuloId, cancellationToken));
    }
}
