using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Perfiles;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/perfiles")]
[Authorize(Policy = PermisosSistema.PerfilesAdministrar)]
public sealed class PerfilesController(
    IPerfilService perfilService,
    IUsuarioService usuarioService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PerfilDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PerfilDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken cancellationToken) =>
        Ok(await perfilService.ListarPerfilesAsync(activo, cancellationToken));

    [HttpGet("permisos")]
    [ProducesResponseType<IReadOnlyList<PermisoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PermisoDto>>> ListarPermisos(
        CancellationToken cancellationToken) =>
        Ok(await perfilService.ListarPermisosAsync(cancellationToken));

    [HttpGet("usuario/{usuarioId:int}")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UsuarioDto>> ObtenerUsuario(
        int usuarioId,
        CancellationToken cancellationToken) =>
        Ok(await usuarioService.ObtenerAsync(usuarioId, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<PerfilConPermisosDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PerfilConPermisosDto>> Obtener(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await perfilService.ObtenerAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<PerfilDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PerfilDto>> Crear(
        CrearPerfilRequest request,
        CancellationToken cancellationToken)
    {
        var perfil = await perfilService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = perfil.Id }, perfil);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<PerfilDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PerfilDto>> Actualizar(
        int id,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken) =>
        Ok(await perfilService.ActualizarAsync(id, request, cancellationToken));

    [HttpPost("{usuarioId:int}/asignar")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UsuarioDto>> Asignar(
        int usuarioId,
        AsignarPerfilesRequest request,
        CancellationToken cancellationToken)
    {
        await perfilService.AsignarAsync(
            usuarioId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            "CAMBIO_DE_PERFIL",
            cancellationToken);

        return Ok(await usuarioService.ObtenerAsync(usuarioId, cancellationToken));
    }
}
