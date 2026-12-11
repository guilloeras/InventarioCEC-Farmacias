using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class ProveedoresController
{
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = new List<ProveedorDto>();
        for (var page = 1; page <= 100; page++)
        {
            var result = await proveedorService.ListarAsync(buscar, activo, page, 200, cancellationToken);
            items.AddRange(result.Items);
            if (items.Count >= result.TotalItems || result.Items.Count == 0) break;
        }

        var headers = new[] { "Código", "Nombre", "Razón social", "Contacto", "Teléfono", "Email", "Días entrega", "Mín. compra", "Fuentes", "Activo" };
        var rows = items.Select(p => (IReadOnlyList<object?>)new object?[]
        {
            p.Codigo, p.Nombre, p.RazonSocial ?? "", p.Contacto ?? "", p.Telefono ?? "", p.Email ?? "",
            p.DiasEntrega, p.MinimoCompra, p.Fuentes, p.Activo
        }).ToList();

        return ExportHelpers.File(formato, "Proveedores", "Catálogo de proveedores", headers, rows, landscape: true);
    }
}
