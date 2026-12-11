using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = PermisosSistema.UsuariosAdministrar)]
public sealed partial class UsuariosController(IUsuarioService usuarioService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<UsuarioDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UsuarioDto>>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] string? rol,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return Ok(await usuarioService.ListarAsync(
            buscar,
            rol,
            activo,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> Obtener(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await usuarioService.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioDto>> Crear(
        [FromBody] CrearUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        var usuario = await usuarioService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = usuario.Id }, usuario);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> Actualizar(
        int id,
        [FromBody] ActualizarUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await usuarioService.ActualizarAsync(
            id,
            request,
            User.GetUsuarioId(),
            ClientIp,
            cancellationToken));
    }

    [HttpPost("{id:int}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        int id,
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await usuarioService.ResetPasswordAsync(id, request, ClientIp, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Desactivar(
        int id,
        CancellationToken cancellationToken)
    {
        await usuarioService.DesactivarAsync(id, User.GetUsuarioId(), ClientIp, cancellationToken);
        return NoContent();
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
}

