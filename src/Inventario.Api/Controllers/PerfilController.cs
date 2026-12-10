using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/perfil")]
[Authorize]
public sealed class PerfilController(IUsuarioService usuarioService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UsuarioDto>> Obtener(CancellationToken cancellationToken)
    {
        return Ok(await usuarioService.ObtenerAsync(User.GetUsuarioId(), cancellationToken));
    }

    [HttpPost("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CambiarPassword(
        [FromBody] CambiarPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await usuarioService.CambiarPasswordAsync(
            User.GetUsuarioId(),
            request,
            ClientIp,
            cancellationToken);

        return NoContent();
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
}
