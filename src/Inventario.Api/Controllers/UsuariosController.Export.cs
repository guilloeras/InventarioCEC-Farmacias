using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class UsuariosController
{
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? buscar,
        [FromQuery] string? rol,
        [FromQuery] bool? activo,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = new List<UsuarioDto>();
        for (var page = 1; page <= 100; page++)
        {
            var result = await usuarioService.ListarAsync(buscar, rol, activo, page, 200, cancellationToken);
            items.AddRange(result.Items);
            if (items.Count >= result.TotalItems || result.Items.Count == 0) break;
        }

        var headers = new[] { "Usuario", "Nombre completo", "Rol", "Sucursal", "Perfiles", "Activo", "Fecha creación" };
        var rows = items.Select(u => (IReadOnlyList<object?>)new object?[]
        {
            u.NombreUsuario, u.NombreCompleto, u.Rol, u.SucursalNombre ?? "",
            string.Join(", ", u.Perfiles), u.Activo, u.FechaCreacion
        }).ToList();

        return ExportHelpers.File(formato, "Usuarios", "Usuarios del sistema", headers, rows, landscape: true);
    }
}
