using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/reposicion")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed partial class ReposicionController(IReposicionService reposicionService) : ControllerBase
{
    [HttpGet("sugerencias")]
    [ProducesResponseType<SugerenciasReposicionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SugerenciasReposicionDto>> ObtenerSugerencias(
        [FromQuery] int sucursalId,
        [FromQuery] int? proveedorId,
        [FromQuery] bool incluirSinProveedor = true,
        CancellationToken cancellationToken = default)
    {
        return Ok(await reposicionService.ObtenerSugerenciasAsync(
            sucursalId,
            proveedorId,
            incluirSinProveedor,
            cancellationToken));
    }
}

