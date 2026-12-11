using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/inventario")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed partial class InventarioController(IInventarioService inventarioService) : ControllerBase
{
    [HttpGet("stock")]
    [ProducesResponseType<PagedResult<StockLoteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StockLoteDto>>> ObtenerStock(
        [FromQuery] int? sucursalId,
        [FromQuery] int? articuloId,
        [FromQuery] string? buscar,
        [FromQuery] bool soloConStock = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await inventarioService.ObtenerStockAsync(
            sucursalId,
            articuloId,
            buscar,
            soloConStock,
            page,
            pageSize,
            cancellationToken,
            sort,
            desc));
    }

    [HttpGet("kardex")]
    [ProducesResponseType<PagedResult<KardexMovimientoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<KardexMovimientoDto>>> ObtenerKardex(
        [FromQuery] int? sucursalId,
        [FromQuery] int? articuloId,
        [FromQuery] int? loteId,
        [FromQuery] string? tipoMovimiento,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        [FromQuery] string? buscar = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await inventarioService.ObtenerKardexAsync(
            sucursalId,
            articuloId,
            loteId,
            tipoMovimiento,
            desde,
            hasta,
            page,
            pageSize,
            cancellationToken,
            sort,
            desc,
            buscar));
    }

    [HttpGet("kardex/tipos")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> ObtenerTiposKardex()
    {
        return Ok(Enum.GetNames<TipoMovimientoKardex>());
    }

    [HttpPost("salidas-fefo")]
    [ProducesResponseType<SalidaFefoResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SalidaFefoResultado>> DescontarFefo(
        [FromBody] SalidaFefoRequest request,
        CancellationToken cancellationToken)
    {
        var usuarioId = User.GetUsuarioId();
        var resultado = await inventarioService.DescontarStockFefoAsync(request, usuarioId, cancellationToken);
        return Ok(resultado);
    }

    [HttpPost("traspasos")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<TraspasoResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TraspasoResultado>> Trasladar(
        [FromBody] TraspasoRequest request,
        CancellationToken cancellationToken)
    {
        var usuarioId = User.GetUsuarioId();
        var resultado = await inventarioService.TrasladarAsync(request, usuarioId, cancellationToken);
        return Ok(resultado);
    }

    [HttpPost("mermas")]
    [ProducesResponseType<MermaResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MermaResultado>> RegistrarMerma(
        [FromBody] MermaRequest request,
        CancellationToken cancellationToken)
    {
        var usuarioId = User.GetUsuarioId();
        var resultado = await inventarioService.RegistrarMermaAsync(request, usuarioId, cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("mermas/motivos")]
    [ProducesResponseType<IReadOnlyList<MotivoMermaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MotivoMermaDto>>> ObtenerMotivosMerma(
        [FromQuery] bool activo = true,
        CancellationToken cancellationToken = default) =>
        Ok(await inventarioService.ObtenerMotivosMermaAsync(activo, cancellationToken));

    [HttpGet("mermas/motivos/{id:int}")]
    [ProducesResponseType<MotivoMermaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MotivoMermaDto>> ObtenerMotivoMerma(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await inventarioService.ObtenerMotivoMermaAsync(id, cancellationToken));

    [HttpPost("mermas/motivos")]
    [Authorize(Policy = PermisosSistema.InventarioAdministrar)]
    [ProducesResponseType<MotivoMermaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MotivoMermaDto>> CrearMotivoMerma(
        [FromBody] UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken)
    {
        var motivo = await inventarioService.CrearMotivoMermaAsync(request, cancellationToken);
        return CreatedAtAction(nameof(ObtenerMotivoMerma), new { id = motivo.Id }, motivo);
    }

    [HttpPut("mermas/motivos/{id:int}")]
    [Authorize(Policy = PermisosSistema.InventarioAdministrar)]
    [ProducesResponseType<MotivoMermaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MotivoMermaDto>> ActualizarMotivoMerma(
        int id,
        [FromBody] UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken) =>
        Ok(await inventarioService.ActualizarMotivoMermaAsync(id, request, cancellationToken));

    [HttpDelete("mermas/motivos/{id:int}")]
    [Authorize(Policy = PermisosSistema.InventarioAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesactivarMotivoMerma(
        int id,
        CancellationToken cancellationToken)
    {
        await inventarioService.DesactivarMotivoMermaAsync(id, cancellationToken);
        return NoContent();
    }
}

