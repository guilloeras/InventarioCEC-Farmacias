using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/reposicion/configuracion")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed class ConfiguracionReposicionController(
    IConfiguracionReposicionService configuracionService) : ControllerBase
{
    [HttpGet("articulos/{articuloId:int}")]
    [ProducesResponseType<ConfiguracionReposicionArticuloDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfiguracionReposicionArticuloDto>> ObtenerArticulo(
        int articuloId,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionService.ObtenerArticuloAsync(
            articuloId,
            cancellationToken));
    }

    [HttpPut("articulos/{articuloId:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ConfiguracionReposicionArticuloDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfiguracionReposicionArticuloDto>> UpsertArticulo(
        int articuloId,
        [FromBody] UpsertConfiguracionReposicionArticuloRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionService.UpsertArticuloAsync(
            articuloId,
            request,
            cancellationToken));
    }

    [HttpGet("sucursales/{sucursalId:int}")]
    [ProducesResponseType<IReadOnlyList<ConfiguracionReposicionSucursalDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ConfiguracionReposicionSucursalDto>>> ListarSucursal(
        int sucursalId,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionService.ListarSucursalAsync(
            sucursalId,
            cancellationToken));
    }

    [HttpGet("sucursales/{sucursalId:int}/articulos/{articuloId:int}")]
    [ProducesResponseType<ConfiguracionReposicionSucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfiguracionReposicionSucursalDto>> ObtenerSucursal(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionService.ObtenerSucursalAsync(
            sucursalId,
            articuloId,
            cancellationToken));
    }

    [HttpPut("sucursales/{sucursalId:int}/articulos/{articuloId:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<ConfiguracionReposicionSucursalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfiguracionReposicionSucursalDto>> UpsertSucursal(
        int sucursalId,
        int articuloId,
        [FromBody] UpsertConfiguracionReposicionSucursalRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await configuracionService.UpsertSucursalAsync(
            sucursalId,
            articuloId,
            request,
            cancellationToken));
    }

    [HttpDelete("sucursales/{sucursalId:int}/articulos/{articuloId:int}")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EliminarSucursal(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        await configuracionService.EliminarSucursalAsync(
            sucursalId,
            articuloId,
            cancellationToken);

        return NoContent();
    }
}
