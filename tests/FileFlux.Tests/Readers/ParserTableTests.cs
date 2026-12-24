using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using FileFlux.Infrastructure;
using FileFlux.Infrastructure.Conversion;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// Readers carry the parsers' tables as <see cref="TableData"/>: the parsers expose table structure only in their JSON,
/// and their Markdown flattens it (Undoc pads a vertical merge twice — undoc #792). One renderer
/// (<see cref="TableMarkdown"/>) writes every table, and refinement never writes a table into the text a second time.
/// </summary>
public class ParserTableTests
{
    private static readonly string VerticalMergeFixture =
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "vertical-merge.xlsx");

    // ---- a merged label on every row it covers ----------------------------------------------------------------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Excel_AValueMergedOverRows_IsRepeated_UnlessTurnedOff(bool repeat)
    {
        var options = repeat ? null : new ExtractOptions { RepeatMergedCells = false };
        var content = await new ExcelDocumentReader().ExtractAsync(VerticalMergeFixture, options, TestContext.Current.CancellationToken);

        var table = content.Tables[0];
        var merge = table.MergedCells.First(m => m.EndRow > m.StartRow);
        Assert.Equal(string.Empty, table.Cells[merge.EndRow][merge.StartCol]);
        var lines = content.Text.Split('\n').Where(l => l.StartsWith('|')).ToList();
        Assert.Equal(repeat ? merge.EndRow - merge.StartRow + 1 : 1, lines.Count(l => l.Contains($"| {merge.Content} |", StringComparison.Ordinal)));
    }

    [Fact]
    public void Render_RepeatsDownNotAcross_AndNeverFromTheHeader()
    {
        var table = new TableData
        {
            HasHeader = true,
            Cells = [["Region", "Hall", "Seats"], ["North", "", "1"], ["", "", "2"], ["Total", "", ""], ["", "x", "3"]],
            MergedCells =
            [
                new MergedCell { StartRow = 1, EndRow = 2, StartCol = 0, EndCol = 1, Content = "North" },
                new MergedCell { StartRow = 3, EndRow = 3, StartCol = 0, EndCol = 2, Content = "Total" },
                new MergedCell { StartRow = 0, EndRow = 4, StartCol = 2, EndCol = 2, Content = "Seats" }
            ]
        };

        Assert.Equal(
            "| Region | Hall | Seats |\n| --- | --- | --- |\n| North |  | 1 |\n| North |  | 2 |\n| Total |  |  |\n|  | x | 3 |",
            TableMarkdown.Render(table, repeatMergedCells: true));
        Assert.Contains("|  |  | 2 |", TableMarkdown.Render(table), StringComparison.Ordinal);
        Assert.Equal("", table.Cells[2][0]);
    }

    // ---- grid expansion: a row under a vertical merge has no cell at the covered position ----------------------

    [Fact]
    public void ReadTables_UndocStyle_RowUnderAVerticalMerge_KeepsEveryValueInItsColumn()
    {
        // Undoc (0.14.0+, every format): the row under a row_span has no cell at the covered position.
        const string json = """
            {"sections":[{"name":"S","content":[{"type":"Table","rows":[
              {"is_header":true,"cells":[{"content":[{"runs":[{"text":"Group"}]}],"is_header":true},{"content":[{"runs":[{"text":"Item"}]}],"is_header":true}]},
              {"cells":[{"content":[{"runs":[{"text":"A"}]}],"row_span":2},{"content":[{"runs":[{"text":"x"}]}]}]},
              {"cells":[{"content":[{"runs":[{"text":"y"}]}]}]}
            ]}]}]}
            """;

        var table = ParserTableJson.ReadTables(json, layoutInferred: false).Single().Table;

        Assert.Equal([["Group", "Item"], ["A", "x"], ["", "y"]], table.Cells);
        var merge = Assert.Single(table.MergedCells);
        Assert.Equal((1, 2, 0, 0), (merge.StartRow, merge.EndRow, merge.StartCol, merge.EndCol));
        Assert.Equal("S", table.Props["section_name"]);
        Assert.Equal(TableDetectionMethod.Structured, table.DetectionMethod);
    }

    [Fact]
    public void EmptyTable_IsNotReturned()
    {
        // A sheet with no cells: the parser writes a table with no rows. It has no text block, so returning it as a
        // TableData would break matching tables to text blocks by order.
        const string json = """
            {"sections":[
              {"name":"Empty","content":[{"type":"Table","rows":[]}]},
              {"name":"Data","content":[{"type":"Table","rows":[{"cells":[{"content":[{"runs":[{"text":"a"}]}]}]}]}]}
            ]}
            """;

        var sections = ParserTableJson.ReadSections(json);
        Assert.Empty(sections[0].Items);
        var table = Assert.IsType<TableData>(Assert.Single(sections[1].Items));
        Assert.Equal(0, table.Order);
        Assert.Equal("a", Assert.Single(ParserTableJson.ReadTables(json, layoutInferred: false)).Table.Cells[0][0]);
    }

    [Fact]
    public void ReadTables_UnpdfStyle_SkipsThePositionAMergeStillCovers()
    {
        // Unpdf/Unhwp naming (rowspan/colspan, nested content); the row under a rowspan is one cell short.
        const string json = """
            {"pages":[{"number":3,"elements":[{"type":"table","header_rows":1,"caption":"Totals","rows":[
              {"is_header":true,"cells":[{"content":[{"content":[{"type":"text","text":"Group"}]}],"rowspan":1,"colspan":1},{"content":[{"content":[{"type":"text","text":"Item"}]}],"rowspan":1,"colspan":1}]},
              {"is_header":false,"cells":[{"content":[{"content":[{"type":"text","text":"A"}]}],"rowspan":2,"colspan":1},{"content":[{"content":[{"type":"text","text":"x"}]}],"rowspan":1,"colspan":1}]},
              {"is_header":false,"cells":[{"content":[{"content":[{"type":"text","text":"y"}]}],"rowspan":1,"colspan":1}]}
            ]}]}]}
            """;

        var located = ParserTableJson.ReadTables(json, layoutInferred: true).Single();

        Assert.Equal([["Group", "Item"], ["A", "x"], ["", "y"]], located.Table.Cells);
        Assert.Equal(3, located.Table.PageNumber);
        Assert.Equal("Totals", located.Table.Caption);
        // A layout-inferred table says its header is the parser's default, not a detection.
        Assert.Equal(TableDetectionMethod.Heuristic, located.Table.DetectionMethod);
        Assert.True(located.Table.Confidence < 1.0);
    }

    [Fact]
    public void ReadTables_ColumnSpan_AnchorsAtItsStartColumn()
    {
        const string json = """
            {"sections":[{"content":[{"type":"Table","rows":[
              {"cells":[{"content":[{"runs":[{"text":"Basic"}]}],"col_span":2,"is_header":true},{"content":[{"runs":[{"text":"Contact"}]}],"is_header":true}]},
              {"cells":[{"content":[{"runs":[{"text":"No"}]}],"is_header":true},{"content":[{"runs":[{"text":"Name"}]}],"is_header":true},{"content":[{"runs":[{"text":"Mail"}]}],"is_header":true}]},
              {"cells":[{"content":[{"runs":[{"text":"1"}]}]},{"content":[{"runs":[{"text":"Kim"}]}]},{"content":[{"runs":[{"text":"k@x"}]}]}]}
            ]}]}]}
            """;

        var table = ParserTableJson.ReadTables(json, layoutInferred: false).Single().Table;

        Assert.Equal(["Basic", "", "Contact"], table.Cells[0]);
        Assert.Equal(2, table.Props["header_rows"]);
    }

    // ---- the renderer -----------------------------------------------------------------------------------------------

    [Fact]
    public void Render_DelimiterIsAsWideAsTheGrid_AndCellsAreEscaped()
    {
        var markdown = TableMarkdown.Render(new TableData
        {
            Cells = [["a", "b|c", "d"], ["line1\nline2", "", "e"]],
        });

        var lines = markdown.Split('\n');
        Assert.Equal("| a | b\\|c | d |", lines[0]);
        Assert.Equal("| --- | --- | --- |", lines[1]);
        Assert.Equal("| line1<br>line2 |  | e |", lines[2]);
    }

    [Fact]
    public void Render_NoHeader_GetsAnEmptyHeaderRowNotInventedNames()
    {
        var markdown = TableMarkdown.Render(new TableData { Cells = [["1", "2"]], HasHeader = false });

        Assert.Equal("|  |  |\n| --- | --- |\n| 1 | 2 |", markdown);
    }

    // ---- xlsx: text written from the JSON (#778) ------------------------------------------------------------------

    [Fact]
    public async Task Xlsx_VerticalMerge_EveryRowHasTheSheetsColumnCount_AndTheTableIsCarried()
    {
        var content = await new ExcelDocumentReader().ExtractAsync(VerticalMergeFixture, cancellationToken: TestContext.Current.CancellationToken);

        var tableLines = content.Text.Split('\n').Where(l => l.StartsWith('|')).ToList();
        Assert.Equal(5, tableLines.Count); // header, delimiter, 3 data rows
        Assert.All(tableLines, line => Assert.Equal(3, line.Count(ch => ch == '|') - 1));
        Assert.Contains("| A | y | 2. upgrade |", tableLines); // the merged label, on the row it covers
        Assert.Contains("## Procedure", content.Text, StringComparison.Ordinal);

        var table = Assert.Single(content.Tables);
        Assert.Equal("2. upgrade", table.Cells[2][2]);
        Assert.Single(table.MergedCells);
        var span = Assert.Single(content.Spans);
        Assert.Equal(1, span.Page);
        Assert.Equal((0, content.Text.Length), (span.Start, span.End));
    }

    [Fact]
    public async Task Xlsx_ReadAsync_ReportsTheRealSheetNames()
    {
        var result = await new ExcelDocumentReader().ReadAsync(VerticalMergeFixture, TestContext.Current.CancellationToken);

        Assert.Equal("Procedure", Assert.Single(result.Pages).Props["sheet_name"]);
    }

    // ---- refinement never writes a carried table a second time ------------------------------------------------------

    [Fact]
    public async Task Refine_TablesCarriedNextToTheText_AppearOnceInTheRefinedText()
    {
        var content = await new ExcelDocumentReader().ExtractAsync(VerticalMergeFixture, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEmpty(content.Tables);
        var refiner = new DocumentRefiner(new MarkdownConverter(), logger: NullLogger<DocumentRefiner>.Instance);

        var refined = await refiner.RefineAsync(content, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, CountOccurrences(refined.Text, "2. upgrade"));
        Assert.Equal(1, CountOccurrences(refined.Text, "3. verify"));
    }

    // ---- chunks keep what the table-aware chunker recorded -------------------------------------------------------

    [Fact]
    public async Task Process_TablePieces_CarryTheChunkersTableKeys()
    {
        await using var processor = DocumentProcessorFactoryBuilder.CreateDefault().Build().Create(VerticalMergeFixture);

        await processor.ProcessAsync(new ProcessingOptions
        {
            Chunking = new ChunkingOptions { Strategy = "Token", MaxChunkSize = 200, OverlapSize = 20 },
            IncludeLlmRefine = false,
        }, TestContext.Current.CancellationToken);

        var table = Assert.Single(processor.Result.Chunks!, c => c.Props.ContainsKey("table"));
        Assert.Equal(true, table.Props["table"]);
        Assert.Equal(0, table.Props["table_index"]);
        Assert.Equal(1, table.Props["table_pieces"]);
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + value.Length, StringComparison.Ordinal))
            count++;
        return count;
    }
}
