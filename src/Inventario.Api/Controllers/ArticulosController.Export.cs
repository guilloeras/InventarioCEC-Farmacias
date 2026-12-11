using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class ArticulosController
{
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? buscar,
        [FromQuery] bool? activo,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = new List<ArticuloDto>();
        for (var page = 1; page <= 100; page++)
        {
            var result = await articuloService.ListarAsync(buscar, activo, page, 200, cancellationToken, sort, desc);
            items.AddRange(result.Items);
            if (items.Count >= result.TotalItems || result.Items.Count == 0) break;
        }

        var headers = new[] { "Código", "Nombre", "Principio activo", "Forma", "Concentración", "Unidad", "Controlado", "Receta", "Stock mín.", "Costo compra", "Activo" };
        var rows = items.Select(a => (IReadOnlyList<object?>)new object?[]
        {
            a.Codigo, a.Nombre, a.PrincipioActivo ?? "", a.FormaFarmaceutica ?? "", a.Concentracion ?? "",
            a.UnidadMedida, a.EsControlado, a.RequiereReceta, a.StockMinimo, a.CostoCompra, a.Activo
        }).ToList();

        return ExportHelpers.File(formato, "Articulos", "Catálogo de artículos", headers, rows, landscape: true);
    }
}
