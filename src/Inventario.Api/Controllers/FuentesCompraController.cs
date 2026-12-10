using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/fuentes-compra")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed class FuentesCompraController(IArticuloProveedorService fuenteService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ArticuloProveedorDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ArticuloProveedorDto>>> Listar(
        [FromQuery] int? articuloId,
        [FromQuery] int? proveedorId,
        [FromQuery] bool? activo,
        CancellationToken cancellationToken = default)
    {
        return Ok(await fuenteService.ListarAsync(
            articuloId,
            proveedorId,
            activo,
            cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ArticuloProveedorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArticuloProveedorDto>> Crear(
        [FromBody] UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var fuente = await fuenteService.CrearAsync(request, cancellationToken);
        return Created($"/api/fuentes-compra/{fuente.Id}", fuente);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ArticuloProveedorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArticuloProveedorDto>> Actualizar(
        int id,
        [FromBody] UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await fuenteService.ActualizarAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await fuenteService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
