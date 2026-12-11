using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/articulos")]
[Authorize]
public sealed partial class ArticulosController(IArticuloService articuloService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ArticuloDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ArticuloDto>>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await articuloService.ListarAsync(
            buscar,
            activo,
            page,
            pageSize,
            cancellationToken,
            sort,
            desc));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ArticuloDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticuloDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await articuloService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.ArticulosAdministrar)]
    [ProducesResponseType<ArticuloDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArticuloDto>> Crear(
        [FromBody] CrearArticuloRequest request,
        CancellationToken cancellationToken)
    {
        var articulo = await articuloService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = articulo.Id }, articulo);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.ArticulosAdministrar)]
    [ProducesResponseType<ArticuloDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticuloDto>> Actualizar(
        int id,
        [FromBody] ActualizarArticuloRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await articuloService.ActualizarAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.ArticulosAdministrar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await articuloService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}

