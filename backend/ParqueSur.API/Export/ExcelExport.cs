using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace ParqueSur.API.Export;

/// <summary>Cómo se escribe el valor de una columna.</summary>
public enum ExcelFormat
{
    Text,
    Number,
    /// <summary>Pesos con dos decimales.</summary>
    Money,
    /// <summary>Fecha (<see cref="DateOnly"/>) como fecha de Excel, dd/mm/aaaa.</summary>
    Date,
}

/// <param name="Value">El valor de la fila: texto, número o <see cref="DateOnly"/> (null = celda vacía).</param>
public sealed record ExcelColumn<T>(string Header, Func<T, object?> Value, ExcelFormat Format = ExcelFormat.Text);

/// <summary>
/// Arma un .xlsx de una hoja con una tabla: encabezado en negrita y fijo, autofiltro y anchos según el contenido (sin
/// medir fuentes: en el contenedor de la API no hay fuentes instaladas).
/// </summary>
public static class ExcelExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const int MinWidth = 8;
    private const int MaxWidth = 60;

    /// <summary>El archivo para descargar: <c>{fileName}-aaaa-mm-dd.xlsx</c>, con la fecha del club.</summary>
    public static FileContentResult File<T>(
        string fileName, string sheetName, IReadOnlyList<ExcelColumn<T>> columns, IEnumerable<T> rows, DateOnly today) =>
        new(Build(sheetName, columns, rows), ContentType) { FileDownloadName = $"{fileName}-{today:yyyy-MM-dd}.xlsx" };

    public static byte[] Build<T>(string sheetName, IReadOnlyList<ExcelColumn<T>> columns, IEnumerable<T> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(sheetName);
        var widths = new int[columns.Count];

        for (var c = 0; c < columns.Count; c++)
        {
            sheet.Cell(1, c + 1).Value = columns[c].Header;
            widths[c] = columns[c].Header.Length;
        }

        var row = 1;
        foreach (var item in rows)
        {
            row++;
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = sheet.Cell(row, c + 1);
                var text = Write(cell, columns[c].Value(item), columns[c].Format);
                widths[c] = Math.Max(widths[c], text.Length);
            }
        }

        var header = sheet.Range(1, 1, 1, columns.Count);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8ECF7");
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, row, columns.Count).SetAutoFilter();
        for (var c = 0; c < columns.Count; c++)
            sheet.Column(c + 1).Width = Math.Clamp(widths[c] + 2, MinWidth, MaxWidth);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>Escribe el valor en la celda y devuelve su largo aproximado (para el ancho de la columna).</summary>
    private static string Write(IXLCell cell, object? value, ExcelFormat format)
    {
        switch (value)
        {
            case null:
                return string.Empty;
            case DateOnly date:
                cell.Value = date.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "dd/mm/yyyy";
                return "00/00/0000";
            case decimal amount:
                cell.Value = amount;
                if (format == ExcelFormat.Money)
                    cell.Style.NumberFormat.Format = "\"$\" #,##0.00";
                return $"$ {amount:N2}";
            case int or long:
                cell.Value = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
                return value.ToString()!;
            case bool flag:
                var yesNo = flag ? "Sí" : "No";
                cell.Value = yesNo;
                return yesNo;
            default:
                var text = value.ToString() ?? string.Empty;
                cell.Value = text;
                // Ya es texto y no fórmula; con el prefijo sigue siéndolo si alguien edita la celda
                if (text is ['=' or '+' or '-' or '@', ..])
                    cell.Style.IncludeQuotePrefix = true;
                return text;
        }
    }
}
