using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Services;
using Inventario.Api.Services.Exports;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

public sealed partial class InventarioController
{
    [HttpGet("stock/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarStock(
        [FromQuery] int? sucursalId,
        [FromQuery] int? articuloId,
        [FromQuery] string? buscar,
        [FromQuery] bool soloConStock = true,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = await inventarioService.ObtenerStockParaExportacionAsync(
            sucursalId, articuloId, buscar, soloConStock, cancellationToken, sort, desc);

        var headers = new[] { "Sucursal", "Artículo", "Lote", "Vence", "Estado", "Físico", "Reservado", "Disponible", "Costo", "Valor" };
        var rows = items.Select(s => (IReadOnlyList<object?>)new object?[]
        {
            $"{s.SucursalCodigo} - {s.SucursalNombre}",
            $"{s.ArticuloCodigo} - {s.ArticuloNombre}",
            s.CodigoLote,
            s.FechaVencimiento,
            EstadoVencimiento(s.FechaVencimiento),
            s.StockFisico,
            s.StockReservado,
            s.StockDisponible,
            s.CostoUnitario,
            s.ValorCosto
        }).ToList();

        return Export(formato, "Stock", "Inventario por lote (FEFO)", headers, rows, landscape: true);
    }

    [HttpGet("kardex/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarKardex(
        [FromQuery] int? sucursalId,
        [FromQuery] int? articuloId,
        [FromQuery] int? loteId,
        [FromQuery] string? tipoMovimiento,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] string? buscar,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false,
        [FromQuery] string formato = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var items = await inventarioService.ObtenerKardexParaExportacionAsync(
            sucursalId, articuloId, loteId, tipoMovimiento, desde, hasta, cancellationToken, sort, desc, buscar);

        var headers = new[] { "Fecha", "Sucursal", "Artículo", "Lote", "Tipo", "Cantidad", "Costo unit.", "Saldo ant.", "Saldo post.", "Referencia", "Usuario" };
        var rows = items.Select(m => (IReadOnlyList<object?>)new object?[]
        {
            m.FechaMovimiento,
            m.SucursalCodigo,
            $"{m.ArticuloCodigo} - {m.ArticuloNombre}",
            m.CodigoLote,
            EtiquetaMovimiento(m),
            CantidadConSigno(m),
            m.CostoUnitario,
            m.SaldoAnterior,
            m.SaldoPosterior,
            m.Referencia ?? string.Empty,
            m.UsuarioNombre ?? string.Empty
        }).ToList();

        return Export(formato, "Kardex", "Movimientos de inventario", headers, rows, landscape: true);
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

    private static string EstadoVencimiento(DateOnly fechaVencimiento)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (fechaVencimiento < hoy) return "Vencido";
        if (fechaVencimiento <= hoy.AddDays(30)) return "Por vencer";
        return "Vigente";
    }

    private static bool EsSalida(TipoMovimientoKardex tipo) =>
        tipo is TipoMovimientoKardex.SalidaVenta
            or TipoMovimientoKardex.SalidaTraspaso
            or TipoMovimientoKardex.MermaCaducado
            or TipoMovimientoKardex.MermaRoturaEmpaque
            or TipoMovimientoKardex.MermaGeneral
            or TipoMovimientoKardex.AjusteNegativo;

    private static int CantidadConSigno(KardexMovimientoDto m) => EsSalida(m.TipoMovimiento) ? -m.Cantidad : m.Cantidad;

    private static string EtiquetaMovimiento(KardexMovimientoDto movimiento) =>
        movimiento.TipoMovimiento == TipoMovimientoKardex.MermaGeneral && !string.IsNullOrWhiteSpace(movimiento.MotivoMermaNombre)
            ? movimiento.MotivoMermaNombre
            : movimiento.TipoMovimiento switch
            {
                TipoMovimientoKardex.EntradaCompra => "Entrada compra",
                TipoMovimientoKardex.EntradaTraspaso => "Entrada traspaso",
                TipoMovimientoKardex.SalidaVenta => "Salida venta",
                TipoMovimientoKardex.SalidaTraspaso => "Salida traspaso",
                TipoMovimientoKardex.MermaCaducado => "Merma caducado",
                TipoMovimientoKardex.MermaRoturaEmpaque => "Merma rotura",
                TipoMovimientoKardex.MermaGeneral => "Merma (configurable)",
                TipoMovimientoKardex.AjustePositivo => "Ajuste positivo",
                TipoMovimientoKardex.AjusteNegativo => "Ajuste negativo",
                _ => movimiento.TipoMovimiento.ToString()
            };
}
