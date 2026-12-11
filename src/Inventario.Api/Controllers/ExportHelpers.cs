using Inventario.Api.Services.Exports;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Api.Controllers;

internal static class ExportHelpers
{
    public static IActionResult File(string formato, string nombre, string subtitulo, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, bool landscape = true)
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
