using Inventario.Api.Contracts.Convenios;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class ConveniosController
{
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = new List<ConvenioDto>();
        for (var page = 1; page <= 100; page++)
        {
            var result = await convenioService.ListarAsync(buscar, activo, page, 200, cancellationToken);
            items.AddRange(result.Items);
            if (items.Count >= result.TotalItems || result.Items.Count == 0) break;
        }

        var headers = new[] { "Código", "Nombre", "Aseguradora", "Coaseguro %", "Copago fijo", "Vigente desde", "Vigente hasta", "Activo" };
        var rows = items.Select(c => (IReadOnlyList<object?>)new object?[]
        {
            c.Codigo, c.Nombre, c.Aseguradora, c.PorcentajeCoaseguro, c.CopagoFijo, c.VigenteDesde, c.VigenteHasta, c.Activo
        }).ToList();

        return ExportHelpers.File(formato, "Convenios", "Convenios y tarifarios", headers, rows, landscape: false);
    }
}

