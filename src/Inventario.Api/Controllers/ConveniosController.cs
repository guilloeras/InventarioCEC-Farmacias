using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Convenios;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/convenios")]
[Authorize]
public sealed partial class ConveniosController(IConvenioService convenioService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ConvenioDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ConvenioDto>>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await convenioService.ListarAsync(
            buscar,
            activo,
            page,
            pageSize,
            cancellationToken,
            sort,
            desc));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ConvenioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConvenioDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await convenioService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.ConveniosAdministrar)]
    [ProducesResponseType<ConvenioDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConvenioDto>> Crear(
        [FromBody] CrearConvenioRequest request,
        CancellationToken cancellationToken)
    {
        var convenio = await convenioService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = convenio.Id }, convenio);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.ConveniosAdministrar)]
    [ProducesResponseType<ConvenioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConvenioDto>> Actualizar(
        int id,
        [FromBody] ActualizarConvenioRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await convenioService.ActualizarAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.ConveniosAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await convenioService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/tarifarios")]
    [ProducesResponseType<PagedResult<TarifarioPrecioDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TarifarioPrecioDto>>> ListarTarifarios(
        int id,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return Ok(await convenioService.ListarTarifariosAsync(
            id,
            activo,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpPut("{id:int}/tarifarios")]
    [Authorize(Policy = PermisosSistema.ConveniosAdministrar)]
    [ProducesResponseType<TarifarioPrecioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TarifarioPrecioDto>> UpsertTarifario(
        int id,
        [FromBody] UpsertTarifarioPrecioRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await convenioService.UpsertTarifarioAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}/tarifarios/{tarifarioId:int}")]
    [Authorize(Policy = PermisosSistema.ConveniosAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DesactivarTarifario(
        int id,
        int tarifarioId,
        CancellationToken cancellationToken)
    {
        await convenioService.DesactivarTarifarioAsync(tarifarioId, cancellationToken);
        return NoContent();
    }
}

