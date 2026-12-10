using Inventario.Api.Contracts.Apariencia;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/apariencia")]
public sealed class AparienciaController(IAparienciaService aparienciaService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<AparienciaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AparienciaDto>> Obtener(CancellationToken cancellationToken) =>
        Ok(await aparienciaService.ObtenerAsync(cancellationToken));

    [HttpGet("logo")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerLogo(CancellationToken cancellationToken)
    {
        var logo = await aparienciaService.ObtenerLogoAsync(cancellationToken);
        if (logo is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=3600";
        return File(logo.Value.Contenido, logo.Value.ContentType);
    }

    [HttpPut]
    [Authorize(Policy = PermisosSistema.AparienciaAdministrar)]
    [ProducesResponseType<AparienciaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AparienciaDto>> Actualizar(
        UpsertAparienciaRequest request,
        CancellationToken cancellationToken) =>
        Ok(await aparienciaService.ActualizarAsync(request, cancellationToken));

    [HttpPost("logo")]
    [Authorize(Policy = PermisosSistema.AparienciaAdministrar)]
    [RequestSizeLimit(4 * 1024 * 1024)]
    [ProducesResponseType<AparienciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubirLogo(
        IFormFile? archivo,
        CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return BadRequest(new { detail = "Seleccione una imagen de logo." });
        }

        if (archivo.Length > AparienciaService.TamanoMaximoLogo)
        {
            return BadRequest(new { detail = "El logo no puede superar los 2 MB." });
        }

        using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, cancellationToken);

        var actualizado = await aparienciaService.SubirLogoAsync(
            memoria.ToArray(), archivo.FileName, cancellationToken);

        return Ok(actualizado);
    }

    [HttpDelete("logo")]
    [Authorize(Policy = PermisosSistema.AparienciaAdministrar)]
    [ProducesResponseType<AparienciaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AparienciaDto>> EliminarLogo(CancellationToken cancellationToken) =>
        Ok(await aparienciaService.EliminarLogoAsync(cancellationToken));
}
