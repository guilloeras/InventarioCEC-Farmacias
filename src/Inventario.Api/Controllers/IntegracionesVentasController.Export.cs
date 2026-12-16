using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class IntegracionesVentasController
{
    [HttpGet("consumos/export")]
    [Authorize(Policy = PermisosSistema.IntegracionesVer)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarConsumos(
        [FromQuery] string? sistema = null,
        [FromQuery] EstadoConsumoExterno? estado = null,
        [FromQuery] int? sucursalId = null,
        [FromQuery] DateTimeOffset? desde = null,
        [FromQuery] DateTimeOffset? hasta = null,
        [FromQuery] string? buscar = null,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = true,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = await integracionConsumoService.ListarConsumosParaExportacionAsync(
            sistema, estado, sucursalId, desde, hasta, buscar, sort, desc, cancellationToken);

        var headers = new[]
        {
            "ID", "Sistema", "Referencia", "Sucursal", "Estado", "Fecha evento", "Fecha proceso",
            "Líneas", "Base imponible", "Impuesto", "Total", "Costo", "Reintegrado", "Intentos", "Error"
        };
        var rows = items.Select(x => (IReadOnlyList<object?>)new object?[]
        {
            x.Id, x.Sistema, x.ReferenciaExterna, x.SucursalNombre, x.Estado.ToString(),
            x.FechaEvento.LocalDateTime, x.FechaProcesado.LocalDateTime, x.CantidadLineas,
            x.BaseImponible, x.Impuesto, x.Total, x.CostoTotal, x.TotalReintegrado, x.Intentos,
            x.MensajeError ?? string.Empty
        }).ToList();

        return ExportHelpers.File(formato, "ConsumosExternos", "Auditoría de consumos POS/HIS", headers, rows, landscape: true);
    }
}
