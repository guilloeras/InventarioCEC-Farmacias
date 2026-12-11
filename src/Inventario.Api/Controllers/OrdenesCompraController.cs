using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/ordenes-compra")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed partial class OrdenesCompraController(IOrdenCompraService ordenService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<OrdenCompraDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrdenCompraDto>>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] EstadoOrdenCompra? estado,
        [FromQuery] int? proveedorId,
        [FromQuery] int? sucursalSolicitanteId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return Ok(await ordenService.ListarAsync(
            buscar,
            estado,
            proveedorId,
            sucursalSolicitanteId,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrdenCompraDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrdenCompraDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await ordenService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<OrdenCompraDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrdenCompraDto>> Crear(
        [FromBody] CrearOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        var orden = await ordenService.CrearAsync(
            request,
            User.GetUsuarioId(),
            cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = orden.Id }, orden);
    }

    [HttpPost("{id:int}/marcar-ordenada")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<OrdenCompraDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrdenCompraDto>> MarcarOrdenada(
        int id,
        [FromBody] MarcarOrdenadaOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await ordenService.MarcarOrdenadaAsync(
            id,
            request,
            User.GetUsuarioId(),
            cancellationToken));
    }

    [HttpPost("{id:int}/recepcion")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<RecepcionOrdenCompraResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RecepcionOrdenCompraResultado>> Recibir(
        int id,
        [FromBody] RecibirOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await ordenService.RecibirAsync(
            id,
            request,
            User.GetUsuarioId(),
            cancellationToken));
    }

    [HttpPost("{id:int}/cerrar-corto")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<OrdenCompraDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrdenCompraDto>> CerrarCorto(
        int id,
        [FromBody] CerrarCortoOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await ordenService.CerrarCortoAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/cancelar")]
    [Authorize(Policy = PermisosSistema.GestionBodega)]
    [ProducesResponseType<OrdenCompraDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrdenCompraDto>> Cancelar(
        int id,
        [FromBody] CancelarOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await ordenService.CancelarAsync(id, request, cancellationToken));
    }
}

