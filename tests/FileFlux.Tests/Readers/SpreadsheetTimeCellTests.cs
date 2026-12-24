using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using FileFlux.Core.Infrastructure.Readers;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// A cell reads as the sheet shows it: a time or a percentage is stored as a bare number, and only its format says which.
/// </summary>
public class SpreadsheetTimeCellTests
{
    [Theory]
    [InlineData("h:mm", 0.7048611111111112, "16:55")]
    [InlineData("hh:mm;@", 0.375, "09:00")]
    [InlineData("[h]:mm", 1.1041666666666667, "26:30")]
    [InlineData("h:mm:ss", 0.2638888888888889, "06:20:00")]
    [InlineData("0%", 0.25, "25%")]
    [InlineData("yyyy-mm-dd", 46082, "2026-03-01")]
    public async Task ACell_ReadsAsItsFormatShowsIt_InTheTextAndInTheTables(string format, double value, string expected)
    {
        using var stream = Workbook(format, value);

        var content = await new ExcelDocumentReader().ExtractAsync(stream, "times.xlsx", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains(expected, content.Text, StringComparison.Ordinal);
        Assert.Contains(content.Tables.SelectMany(t => t.Cells).SelectMany(row => row), cell => cell == expected);
    }

    private static MemoryStream Workbook(string format, double value)
    {
        var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbook = document.AddWorkbookPart();
            workbook.AddNewPart<WorkbookStylesPart>().Stylesheet = new Stylesheet(
                new NumberingFormats(new NumberingFormat { NumberFormatId = 200, FormatCode = format }),
                new Fonts(new Font()), new Fills(new Fill()), new Borders(new Border()),
                new CellFormats(new CellFormat(), new CellFormat { NumberFormatId = 200, ApplyNumberFormat = true }));
            var sheet = workbook.AddNewPart<WorksheetPart>();
            sheet.Worksheet = new Worksheet(new SheetData(
                new Row(Label("A1", "name"), Label("B1", "value")) { RowIndex = 1 },
                new Row(Label("A2", "alpha"), new Cell { CellReference = "B2", StyleIndex = 1, CellValue = new CellValue(value) }) { RowIndex = 2 }));
            workbook.Workbook = new Workbook(new Sheets(new Sheet { Id = workbook.GetIdOfPart(sheet), SheetId = 1, Name = "Times" }));
        }
        stream.Position = 0;
        return stream;
    }

    private static Cell Label(string reference, string text) =>
        new() { CellReference = reference, DataType = CellValues.InlineString, InlineString = new InlineString(new Text(text)) };
}
