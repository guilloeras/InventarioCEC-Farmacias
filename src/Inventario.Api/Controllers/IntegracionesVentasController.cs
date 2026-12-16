using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/integraciones/ventas")]
[Authorize]
[Produces("application/json")]
public sealed partial class IntegracionesVentasController(
    IIntegracionConsumoService integracionConsumoService) : ControllerBase
{
    [HttpPost("consumo")]
    [Authorize(Policy = PermisosSistema.IntegracionesConsumir)]
    [ProducesResponseType<ConsumoExternoResultadoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ConsumoExternoResultadoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConsumoExternoResultadoDto>> RegistrarConsumo(
        [FromBody] ConsumoExternoRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await integracionConsumoService.RegistrarConsumoAsync(request, User.GetUsuarioId(), cancellationToken);
        return resultado.Idempotente ? Ok(resultado) : StatusCode(StatusCodes.Status201Created, resultado);
    }

    [HttpGet("consumo/{sistema}/{referenciaExterna}")]
    [Authorize(Policy = PermisosSistema.IntegracionesVer)]
    [ProducesResponseType<ConsumoExternoResultadoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsumoExternoResultadoDto>> ObtenerConsumo(
        [FromRoute] string sistema,
        [FromRoute] string referenciaExterna,
        CancellationToken cancellationToken)
    {
        var resultado = await integracionConsumoService.ObtenerPorReferenciaAsync(sistema, referenciaExterna, cancellationToken);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    [HttpPost("consumo/{sistema}/{referenciaExterna}/reintentar")]
    [Authorize(Policy = PermisosSistema.IntegracionesConsumir)]
    [ProducesResponseType<ConsumoExternoResultadoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConsumoExternoResultadoDto>> ReintentarConsumo(
        [FromRoute] string sistema,
        [FromRoute] string referenciaExterna,
        CancellationToken cancellationToken)
    {
        var actual = await integracionConsumoService.ObtenerPorReferenciaAsync(sistema, referenciaExterna, cancellationToken);
        if (actual is null) return NotFound();
        return Ok(await integracionConsumoService.ReintentarConsumoAsync(actual.Id, User.GetUsuarioId(), cancellationToken));
    }

    [HttpPost("reversion")]
    [Authorize(Policy = PermisosSistema.IntegracionesRevertir)]
    [ProducesResponseType<ReversionConsumoResultadoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ReversionConsumoResultadoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReversionConsumoResultadoDto>> RevertirConsumo(
        [FromBody] ReversionConsumoRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await integracionConsumoService.RevertirConsumoAsync(request, User.GetUsuarioId(), cancellationToken);
        return resultado.Idempotente ? Ok(resultado) : StatusCode(StatusCodes.Status201Created, resultado);
    }

    [HttpGet("reversion/{sistema}/{referenciaReversion}")]
    [Authorize(Policy = PermisosSistema.IntegracionesVer)]
    [ProducesResponseType<ReversionConsumoResultadoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReversionConsumoResultadoDto>> ObtenerReversion(
        [FromRoute] string sistema,
        [FromRoute] string referenciaReversion,
        [FromQuery] string? referenciaConsumo = null,
        CancellationToken cancellationToken = default)
    {
        var resultado = await integracionConsumoService.ObtenerReversionAsync(
            sistema, referenciaReversion, referenciaConsumo, cancellationToken);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    [HttpGet("consumos")]
    [Authorize(Policy = PermisosSistema.IntegracionesVer)]
    [ProducesResponseType<Contracts.Common.PagedResult<ConsumoExternoResumenDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Contracts.Common.PagedResult<ConsumoExternoResumenDto>>> ListarConsumos(
        [FromQuery] string? sistema = null,
        [FromQuery] EstadoConsumoExterno? estado = null,
        [FromQuery] int? sucursalId = null,
        [FromQuery] DateTimeOffset? desde = null,
        [FromQuery] DateTimeOffset? hasta = null,
        [FromQuery] string? buscar = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = true,
        CancellationToken cancellationToken = default)
        => Ok(await integracionConsumoService.ListarConsumosAsync(
            sistema, estado, sucursalId, desde, hasta, buscar, page, pageSize, sort, desc, cancellationToken));
}

