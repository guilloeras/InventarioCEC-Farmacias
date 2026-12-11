using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class OrdenesCompraController
{
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? buscar,
        [FromQuery] EstadoOrdenCompra? estado,
        [FromQuery] int? proveedorId,
        [FromQuery] int? sucursalSolicitanteId,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = new List<OrdenCompraDto>();
        for (var page = 1; page <= 100; page++)
        {
            var result = await ordenService.ListarAsync(buscar, estado, proveedorId, sucursalSolicitanteId, page, 200, cancellationToken);
            items.AddRange(result.Items);
            if (items.Count >= result.TotalItems || result.Items.Count == 0) break;
        }

        var headers = new[] { "Número", "Estado", "Proveedor", "Sucursal solicitante", "Fecha creación", "Creado por", "Fecha recepción", "Líneas", "Monto total" };
        var rows = items.Select(o => (IReadOnlyList<object?>)new object?[]
        {
            o.Numero, o.Estado.ToString(), o.ProveedorNombre, o.SucursalSolicitanteNombre ?? "",
            o.FechaCreacion, "", o.FechaRecepcion, o.Lineas.Count, o.CostoEstimado
        }).ToList();

        return ExportHelpers.File(formato, "OrdenesCompra", "Órdenes de compra", headers, rows, landscape: true);
    }
}

