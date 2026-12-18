using ClosedXML.Excel;
using ParqueSur.API.Export;

namespace ParqueSur.API.Tests;

public class ExcelExportTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"https://sitio.test\")", true)]
    [InlineData("+5491123456789", true)]
    [InlineData("@SUM(A1)", true)]
    [InlineData("Juana", false)]
    [InlineData("", false)]
    public void Build_TextThatLooksLikeAFormula_IsText(string value, bool quoted)
    {
        var file = ExcelExport.Build("Hoja", [new ExcelColumn<string>("Dato", v => v)], [value]);

        using var workbook = new XLWorkbook(new MemoryStream(file));
        var cell = workbook.Worksheet(1).Cell(2, 1);
        Assert.False(cell.HasFormula);
        Assert.Equal(value, cell.GetString());
        Assert.Equal(quoted, cell.Style.IncludeQuotePrefix);
    }
}
