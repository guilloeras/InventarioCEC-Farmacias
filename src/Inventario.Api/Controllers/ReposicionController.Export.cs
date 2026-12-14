using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class ReposicionController
{
    [HttpGet("sugerencias/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportarSugerencias(
        [FromQuery] int sucursalId,
        [FromQuery] int? proveedorId,
        [FromQuery] bool incluirSinProveedor = true,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var data = await reposicionService.ObtenerSugerenciasAsync(sucursalId, proveedorId, incluirSinProveedor, cancellationToken);

        var headers = new[] { "Proveedor", "Email proveedor", "Artículo", "Nombre artículo", "Disponible", "En pedido", "Proyectado", "Umbral", "Sugerido", "Costo unit.", "Costo línea", "Días entrega", "Estado", "Observación" };
        var rows = new List<IReadOnlyList<object?>>();
        foreach (var grupo in data.Grupos)
        {
            foreach (var l in grupo.Lineas)
            {
                var costoUnitario = l.PrecioCompra ?? 0m;
                rows.Add(new object?[]
                {
                    grupo.ProveedorNombre,
                    grupo.ProveedorEmail ?? "",
                    l.ArticuloCodigo,
                    l.ArticuloNombre,
                    l.StockDisponible,
                    l.StockEnPedido,
                    l.StockProyectado,
                    l.UmbralEfectivo,
                    l.CantidadSugerida,
                    costoUnitario,
                    costoUnitario * l.CantidadSugerida,
                    l.DiasEntrega,
                    l.Estado.ToString(),
                    l.CantidadTraspasoSugerida.HasValue ? $"Traspaso sugerido desde {l.SucursalExcedenteNombre}: {l.CantidadTraspasoSugerida}" : ""
                });
            }
        }

        var subtitulo = $"Sucursal: {data.SucursalNombre} | Generado: {data.GeneradoEn:yyyy-MM-dd HH:mm} | Lineas: {data.TotalLineas}";
        return ExportHelpers.File(formato, "SugerenciasReposicion", subtitulo, headers, rows, landscape: true);
    }
}

