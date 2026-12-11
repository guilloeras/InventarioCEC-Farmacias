using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/proveedores")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed partial class ProveedoresController(IProveedorService proveedorService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ProveedorDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProveedorDto>>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return Ok(await proveedorService.ListarAsync(
            buscar,
            activo,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProveedorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProveedorDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await proveedorService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ProveedorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProveedorDto>> Crear(
        [FromBody] CrearProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var proveedor = await proveedorService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = proveedor.Id }, proveedor);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ProveedorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProveedorDto>> Actualizar(
        int id,
        [FromBody] ActualizarProveedorRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await proveedorService.ActualizarAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        await proveedorService.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}

