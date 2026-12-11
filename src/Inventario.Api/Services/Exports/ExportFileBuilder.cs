using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Inventario.Api.Services.Exports;

public static class ExportFileBuilder
{
    static ExportFileBuilder()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Excel(string titulo, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SafeSheetName(titulo));

        for (var c = 0; c < headers.Count; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF4FF");
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            for (var c = 0; c < headers.Count && c < row.Count; c++)
            {
                SetCell(sheet.Cell(r + 2, c + 1), row[c]);
            }
        }

        if (headers.Count > 0)
        {
            var range = sheet.Range(1, 1, Math.Max(1, rows.Count + 1), headers.Count);
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorder = XLBorderStyleValues.Hair;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents(1, 60);
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] Pdf(string titulo, string? subtitulo, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, bool landscape = true)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(20);
                page.DefaultTextStyle(x => x.FontSize(9));
                page.Header().Column(col =>
                {
                    col.Item().Text(titulo).FontSize(14).SemiBold().FontColor(Colors.Blue.Darken2);
                    if (!string.IsNullOrWhiteSpace(subtitulo))
                        col.Item().Text(subtitulo).FontSize(9).FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingBottom(5).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        foreach (var _ in headers)
                            cols.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        foreach (var h in headers)
                        {
                            header.Cell().Element(HeaderCellStyle).Text(h).SemiBold();
                        }
                    });

                    foreach (var row in rows)
                    {
                        for (var c = 0; c < headers.Count; c++)
                        {
                            var value = c < row.Count ? row[c] : null;
                            table.Cell().Element(BodyCellStyle).Text(FormatValue(value));
                        }
                    }
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Generado: ").FontColor(Colors.Grey.Medium);
                    x.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontColor(Colors.Grey.Medium);
                    x.Span("  |  Pág. ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static IContainer HeaderCellStyle(IContainer container) =>
        container.Background(Colors.Blue.Lighten5).BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(3).PaddingHorizontal(4);

    private static IContainer BodyCellStyle(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3).PaddingVertical(2).PaddingHorizontal(4);

    private static void SetCell(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                cell.Value = string.Empty;
                break;
            case string s:
                cell.Value = s;
                break;
            case int i:
                cell.Value = i;
                cell.Style.NumberFormat.Format = "0";
                break;
            case long l:
                cell.Value = l;
                cell.Style.NumberFormat.Format = "0";
                break;
            case decimal d:
                cell.Value = d;
                cell.Style.NumberFormat.Format = "#,##0.00";
                break;
            case double db:
                cell.Value = db;
                cell.Style.NumberFormat.Format = "#,##0.00";
                break;
            case DateTime dt:
                cell.Value = dt;
                cell.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                break;
            case DateTimeOffset dto:
                cell.Value = dto.LocalDateTime;
                cell.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                break;
            case DateOnly donly:
                cell.Value = donly.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "dd/MM/yyyy";
                break;
            case bool b:
                cell.Value = b ? "Sí" : "No";
                break;
            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    private static string FormatValue(object? value) => value switch
    {
        null => string.Empty,
        DateTime dt => dt.ToString("dd/MM/yyyy HH:mm"),
        DateTimeOffset dto => dto.LocalDateTime.ToString("dd/MM/yyyy HH:mm"),
        DateOnly d => d.ToString("dd/MM/yyyy"),
        decimal dec => dec.ToString("N2"),
        double db => db.ToString("N2"),
        bool b => b ? "Sí" : "No",
        _ => value.ToString() ?? string.Empty
    };

    private static string SafeSheetName(string name)
    {
        var invalid = new[] { '\\', '/', '?', '*', '[', ']', ':' };
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? ' ' : ch).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Exportacion";
        return cleaned.Length <= 31 ? cleaned : cleaned[..31];
    }
}
