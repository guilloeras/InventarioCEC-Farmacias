using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/sucursales")]
[Authorize]
public sealed class SucursalesController(ISucursalService sucursalService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SucursalDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SucursalDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken cancellationToken)
    {
        return Ok(await sucursalService.ListarAsync(activo, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<SucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SucursalDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await sucursalService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.SucursalesAdministrar)]
    [ProducesResponseType<SucursalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SucursalDto>> Crear(
        [FromBody] CrearSucursalRequest request,
        CancellationToken cancellationToken)
    {
        var sucursal = await sucursalService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = sucursal.Id }, sucursal);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.SucursalesAdministrar)]
    [ProducesResponseType<SucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SucursalDto>> Actualizar(
        int id,
        [FromBody] ActualizarSucursalRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await sucursalService.ActualizarAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.SucursalesAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await sucursalService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
