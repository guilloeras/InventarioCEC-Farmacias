using Inventario.Api.Contracts.Reportes;
using Inventario.Api.Domain;
using Inventario.Api.Services;
using Inventario.Api.Services.Exports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Policy = PermisosSistema.OperacionInventario)]
public sealed class ReportesController(IReporteService reporteService) : ControllerBase
{
    [HttpGet("valoracion-inventario")]
    [Authorize(Policy = PermisosSistema.ReportesFinancieros)]
    [ProducesResponseType<ValoracionInventarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ValoracionInventarioDto>> ObtenerValoracionInventario(
        CancellationToken cancellationToken)
    {
        var resultado = await reporteService.ObtenerValoracionInventarioAsync(cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("valoracion-inventario/export")]
    [Authorize(Policy = PermisosSistema.ReportesFinancieros)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarValoracionInventario(
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var r = await reporteService.ObtenerValoracionInventarioAsync(cancellationToken);
        var headers = new[] { "Sucursal", "Tipo", "Artículos", "Lotes", "Unidades", "Valor costo" };
        var rows = r.Sucursales.Select(s => (IReadOnlyList<object?>)new object?[]
        {
            $"{s.SucursalCodigo} - {s.SucursalNombre}",
            s.TipoSucursal.ToString(),
            s.Articulos,
            s.Lotes,
            s.Unidades,
            s.ValorCosto
        }).ToList();
        rows.Add(new object?[] { "TOTAL", "", r.Sucursales.Sum(x => x.Articulos), r.Sucursales.Sum(x => x.Lotes), r.TotalUnidades, r.ValorCostoTotal });
        return Export(formato, "ValoracionInventario", $"Generado: {r.GeneradoEn.LocalDateTime:dd/MM/yyyy HH:mm}", headers, rows, landscape: false);
    }

    [HttpGet("antiguedad-vencimientos")]
    [ProducesResponseType<AntiguedadVencimientoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AntiguedadVencimientoDto>> ObtenerAntiguedadVencimientos(
        CancellationToken cancellationToken)
    {
        var resultado = await reporteService.ObtenerAntiguedadVencimientosAsync(cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("antiguedad-vencimientos/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarAntiguedadVencimientos(
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var r = await reporteService.ObtenerAntiguedadVencimientosAsync(cancellationToken);
        var headers = new[] { "Sucursal", "Vencido (uds)", "Vencido ($)", "0-30 (uds)", "0-30 ($)", "31-60 (uds)", "31-60 ($)", "61-90 (uds)", "61-90 ($)", "91-180 (uds)", "91-180 ($)", ">180 (uds)", ">180 ($)", "Total (uds)", "Total ($)" };
        var rows = r.Sucursales.Select(s => (IReadOnlyList<object?>)new object?[]
        {
            $"{s.SucursalCodigo} - {s.SucursalNombre}",
            s.VencidoUnidades, s.VencidoValor,
            s.Dias0a30Unidades, s.Dias0a30Valor,
            s.Dias31a60Unidades, s.Dias31a60Valor,
            s.Dias61a90Unidades, s.Dias61a90Valor,
            s.Dias91a180Unidades, s.Dias91a180Valor,
            s.MasDe180Unidades, s.MasDe180Valor,
            s.TotalUnidades, s.TotalValor
        }).ToList();
        return Export(formato, "AntiguedadVencimientos", $"Fecha corte: {r.FechaCorte:dd/MM/yyyy}", headers, rows, landscape: true);
    }

    private static IActionResult Export(string formato, string nombre, string subtitulo, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, bool landscape)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmm");
        if (string.Equals(formato, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            var pdf = ExportFileBuilder.Pdf(nombre, subtitulo, headers, rows, landscape);
            return new FileContentResult(pdf, "application/pdf") { FileDownloadName = $"{nombre}-{stamp}.pdf" };
        }

        var xlsx = ExportFileBuilder.Excel(nombre, headers, rows);
        return new FileContentResult(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
        {
            FileDownloadName = $"{nombre}-{stamp}.xlsx"
        };
    }
}
