using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public sealed class RolesController(IPerfilService perfilService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> Listar(CancellationToken cancellationToken)
    {
        var perfiles = await perfilService.ListarPerfilesAsync(activo: true, cancellationToken);
        return Ok(perfiles.Select(x => x.Codigo).ToList());
    }
}
