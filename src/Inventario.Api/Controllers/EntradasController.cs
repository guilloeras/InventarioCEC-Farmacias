using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/entradas")]
[Authorize(Policy = PermisosSistema.GestionBodega)]
public sealed class EntradasController(IEntradaCompraService entradaCompraService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<EntradaCompraResultado>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntradaCompraResultado>> Registrar(
        [FromBody] EntradaCompraRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await entradaCompraService.RegistrarAsync(
            request,
            User.GetUsuarioId(),
            cancellationToken);

        return Created($"/api/entradas/{Uri.EscapeDataString(resultado.Referencia)}", resultado);
    }
}
