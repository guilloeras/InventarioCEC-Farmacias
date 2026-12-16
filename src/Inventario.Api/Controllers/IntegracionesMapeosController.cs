using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/integraciones/mapeos")]
[Authorize]
[Produces("application/json")]
public sealed class IntegracionesMapeosController(IMapeoArticuloExternoService mapeoService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermisosSistema.IntegracionesVer)]
    [ProducesResponseType<PagedResult<MapeoArticuloExternoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MapeoArticuloExternoDto>>> Listar(
        [FromQuery] string? sistema = null,
        [FromQuery] string? buscar = null,
        [FromQuery] bool? activo = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        CancellationToken cancellationToken = default)
        => Ok(await mapeoService.ListarAsync(sistema, buscar, activo, page, pageSize, sort, desc, cancellationToken));

    [HttpPost]
    [Authorize(Policy = PermisosSistema.IntegracionesMapeosAdministrar)]
    [ProducesResponseType<MapeoArticuloExternoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MapeoArticuloExternoDto>> Crear(
        [FromBody] MapeoArticuloExternoForm form,
        CancellationToken cancellationToken)
    {
        var dto = await mapeoService.CrearAsync(form, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.IntegracionesMapeosAdministrar)]
    [ProducesResponseType<MapeoArticuloExternoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MapeoArticuloExternoDto>> Actualizar(
        int id,
        [FromBody] MapeoArticuloExternoForm form,
        CancellationToken cancellationToken)
        => Ok(await mapeoService.ActualizarAsync(id, form, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.IntegracionesMapeosAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await mapeoService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
