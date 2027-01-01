using System.IO.Compression;
using FileFlux.Core.Infrastructure.Readers;

namespace FileFlux.Tests.Readers;

/// <summary>
/// What an Office document hides is left out of the text, the tables, the blocks and the pictures alike, and counted;
/// <see cref="ExtractOptions.IncludeHiddenContent"/> reads it like the rest.
/// </summary>
public sealed class HiddenOfficeContentTests : IDisposable
{
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private readonly string _dir = Directory.CreateTempSubdirectory("fileflux-hidden-").FullName;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hidden_sheets_are_read_only_on_request_and_the_others_keep_their_position(bool include)
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(
            WriteWorkbook(("Cover", "hidden", "secretcover"), ("Data", null, "shownvalue"), ("Deep", "veryHidden", "deepvalue")),
            new ExtractOptions { IncludeHiddenContent = include }, Ct);

        Assert.Contains("shownvalue", raw.Text);
        Assert.Contains(raw.Tables, t => Cells(t).Contains("shownvalue") && t.PageNumber == 2);
        foreach (var hidden in new[] { "secretcover", "deepvalue" })
        {
            Assert.Equal(include, raw.Text.Contains(hidden, StringComparison.Ordinal));
            Assert.Equal(include, raw.Tables.Any(t => Cells(t).Contains(hidden)));
        }

        Assert.Equal(include, !raw.Hints.ContainsKey("hidden_sections"));
        if (!include)
        {
            Assert.Equal(2, raw.Hints["hidden_sections"]);
            Assert.Contains(raw.Warnings, w => w.Contains(nameof(ExtractOptions.IncludeHiddenContent), StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hidden_word_text_is_read_only_on_request(bool include)
    {
        var raw = await new WordDocumentReader().ExtractAsync(
            WriteDocx(
                $"<w:p>{Run("Shown ")}{Run("hiddenrun", hidden: true)}{Run(" end")}</w:p><w:p>{Run("hiddenparagraph", hidden: true)}</w:p>" +
                "<w:tbl><w:tblPr/><w:tblGrid><w:gridCol w:w=\"2000\"/><w:gridCol w:w=\"2000\"/></w:tblGrid><w:tr>" +
                $"<w:tc><w:p>{Run("cell")}</w:p></w:tc><w:tc><w:p>{Run("beside ")}{Run("hiddencell", hidden: true)}</w:p></w:tc></w:tr></w:tbl>"),
            new ExtractOptions { IncludeHiddenContent = include }, Ct);

        Assert.Contains("Shown", raw.Text);
        Assert.Contains(raw.Blocks, b => b.Content.Contains("Shown", StringComparison.Ordinal));
        Assert.Contains("beside", raw.Text);

        Assert.Equal(include, raw.Text.Contains("hidden", StringComparison.Ordinal));
        Assert.Equal(include, raw.Blocks.Any(b => b.Content.Contains("hidden", StringComparison.Ordinal)));
        Assert.Equal(include, raw.Tables.Any(t => Cells(t).Contains("hiddencell")));
        Assert.Equal(include, !raw.Hints.ContainsKey("hidden_characters"));
    }

    [Fact]
    public async Task A_document_that_hides_nothing_says_nothing()
    {
        var raw = await new WordDocumentReader().ExtractAsync(WriteDocx($"<w:p>{Run("Shown")}</w:p>"), null, Ct);

        Assert.DoesNotContain(raw.Hints.Keys, k => k.StartsWith("hidden_", StringComparison.Ordinal));
        Assert.DoesNotContain(raw.Warnings, w => w.Contains("hides", StringComparison.Ordinal));
    }

    [Fact]
    public void A_word_in_the_text_is_not_a_hidden_mark()
    {
        const string json = """{"sections":[{"content":[{"text":"\"hidden\" and \"visibility\""}]}]}""";

        Assert.Contains("visibility", HiddenOfficeContent.WithoutHidden(json));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_rows_and_columns_hidden_by_hand_are_left_out_of_a_sheet(bool include)
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(
            WriteSheet("<cols><col min=\"2\" max=\"2\" hidden=\"1\"/></cols>", "", hiddenRows: [3, 5]), new ExtractOptions { IncludeHiddenContent = include }, Ct);

        var table = Assert.Single(raw.Tables);
        Assert.Equal(include ? ["A1", "A2", "A3", "A4", "A5"] : ["A1", "A2", "A4"], table.Cells.Select(row => row[0]));
        Assert.Equal(include ? ["A2", "B2", "C2"] : ["A2", "C2"], table.Cells[1]);
        Assert.Equal(include, raw.Text.Contains("A5", StringComparison.Ordinal));
        Assert.Equal(include, raw.Text.Contains("B1", StringComparison.Ordinal));
        Assert.Equal(include, !raw.Hints.ContainsKey("hidden_rows"));
        if (!include)
        {
            Assert.Equal(2, raw.Hints["hidden_rows"]);
            Assert.Equal(1, raw.Hints["hidden_columns"]);
            Assert.Contains(raw.Warnings, w => w.Contains("2 hidden row(s), 1 hidden column(s)", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Rows_a_filter_leaves_out_of_view_are_read()
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(WriteSheet("",
            "<autoFilter ref=\"A1:C5\"><filterColumn colId=\"0\"><filters><filter val=\"A2\"/><filter val=\"A4\"/></filters></filterColumn></autoFilter>",
            hiddenRows: [3, 5]), null, Ct);

        Assert.Equal(["A1", "A2", "A3", "A4", "A5"], Assert.Single(raw.Tables).Cells.Select(row => row[0]));
        Assert.Equal(2, raw.Hints["filtered_rows"]);
        Assert.DoesNotContain(raw.Warnings, w => w.Contains("hides", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("B2:B4", new[] { 2 }, "", "A1|B1|C1/A3|B2|C3/A4||C4/A5|B5|C5")]
    [InlineData("B2:B4", new[] { 3 }, "", "A1|B1|C1/A2|B2|C2/A4||C4/A5|B5|C5")]
    [InlineData("B2:B3", new[] { 2, 3 }, "", "A1|B1|C1/A4|B4|C4/A5|B5|C5")]
    [InlineData("A2:B2", new[] { 5 }, "<cols><col min=\"1\" max=\"1\" hidden=\"1\"/></cols>", "B1|C1/A2|C2/B3|C3/B4|C4")]
    [InlineData("A2:B3", new[] { 2 }, "<cols><col min=\"2\" max=\"2\" hidden=\"1\"/></cols>", "A1|C1/A2|C3/A4|C4/A5|C5")]
    public async Task A_merged_cell_keeps_its_value_and_place_when_part_of_it_is_hidden(string merge, int[] hiddenRows, string columns, string expected)
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(
            WriteSheet(columns, $"<mergeCells count=\"1\"><mergeCell ref=\"{merge}\"/></mergeCells>", hiddenRows), null, Ct);

        Assert.Equal(expected, string.Join('/', Assert.Single(raw.Tables).Cells.Select(row => string.Join('|', row))));
    }

    [Fact]
    public async Task A_sheet_whose_rows_are_all_hidden_has_no_table()
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(WriteSheet("", "", hiddenRows: [1, 2, 3, 4, 5]), null, Ct);

        Assert.Empty(raw.Tables);
        Assert.DoesNotContain("A2", raw.Text);
        Assert.Equal(5, raw.Hints["hidden_rows"]);
    }

    private static string Cells(TableData table) =>
        string.Join('|', table.Cells.SelectMany(row => row).Concat(table.Headers ?? []));

    private static string Run(string text, bool hidden = false) =>
        $"<w:r>{(hidden ? "<w:rPr><w:vanish/></w:rPr>" : "")}<w:t xml:space=\"preserve\">{text}</w:t></w:r>";

    private string WriteDocx(string body) => WritePackage("docx",
        ("[Content_Types].xml", ContentTypes(("/word/document.xml", "wordprocessingml.document.main+xml"))),
        ("_rels/.rels", Relationships(("officeDocument", "word/document.xml"))),
        ("word/document.xml", $"<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>{body}</w:body></w:document>"));

    private string WriteWorkbook(params (string Name, string? State, string Value)[] sheets)
    {
        var parts = new List<(string, string)>
        {
            ("[Content_Types].xml", ContentTypes(
                [("/xl/workbook.xml", "spreadsheetml.sheet.main+xml"),
                 .. sheets.Select((_, i) => ($"/xl/worksheets/sheet{i + 1}.xml", "spreadsheetml.worksheet+xml"))])),
            ("_rels/.rels", Relationships(("officeDocument", "xl/workbook.xml"))),
            ("xl/workbook.xml", $"<workbook xmlns=\"{SheetNs}\" xmlns:r=\"{RelNs}\"><sheets>" + string.Concat(sheets.Select((s, i) =>
                $"<sheet name=\"{s.Name}\" sheetId=\"{i + 1}\"{(s.State is null ? "" : $" state=\"{s.State}\"")} r:id=\"rId{i + 1}\"/>")) + "</sheets></workbook>"),
            ("xl/_rels/workbook.xml.rels", Relationships([.. sheets.Select((_, i) => ("worksheet", $"worksheets/sheet{i + 1}.xml"))])),
        };
        parts.AddRange(sheets.Select((s, i) => ($"xl/worksheets/sheet{i + 1}.xml",
            $"<worksheet xmlns=\"{SheetNs}\"><sheetData><row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>Name</t></is></c></row>" +
            $"<row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>{s.Value}</t></is></c></row></sheetData></worksheet>")));
        return WritePackage("xlsx", [.. parts]);
    }

    /// <summary>One sheet of five rows and three columns whose cells hold their own reference.</summary>
    private string WriteSheet(string before, string after, int[] hiddenRows) => WritePackage("xlsx",
        ("[Content_Types].xml", ContentTypes(("/xl/workbook.xml", "spreadsheetml.sheet.main+xml"), ("/xl/worksheets/sheet1.xml", "spreadsheetml.worksheet+xml"))),
        ("_rels/.rels", Relationships(("officeDocument", "xl/workbook.xml"))),
        ("xl/workbook.xml", $"<workbook xmlns=\"{SheetNs}\" xmlns:r=\"{RelNs}\"><sheets><sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>"),
        ("xl/_rels/workbook.xml.rels", Relationships(("worksheet", "worksheets/sheet1.xml"))),
        ("xl/worksheets/sheet1.xml", $"<worksheet xmlns=\"{SheetNs}\">{before}<sheetData>" + string.Concat(Enumerable.Range(1, 5).Select(r =>
            $"<row r=\"{r}\"{(hiddenRows.Contains(r) ? " hidden=\"1\"" : "")}>" + string.Concat("ABC".Select(c =>
                $"<c r=\"{c}{r}\" t=\"inlineStr\"><is><t>{c}{r}</t></is></c>")) + "</row>")) + $"</sheetData>{after}</worksheet>"));

    private static string ContentTypes(params (string Part, string Type)[] overrides) =>
        "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
        string.Concat(overrides.Select(o => $"<Override PartName=\"{o.Part}\" ContentType=\"application/vnd.openxmlformats-officedocument.{o.Type}\"/>")) + "</Types>";

    private static string Relationships(params (string Type, string Target)[] items) =>
        $"<Relationships xmlns=\"{PackageRelNs}\">" + string.Concat(items.Select((r, i) =>
            $"<Relationship Id=\"rId{i + 1}\" Type=\"{RelNs}/{r.Type}\" Target=\"{r.Target}\"/>")) + "</Relationships>";

    private string WritePackage(string extension, params (string Name, string Xml)[] parts)
    {
        var path = Path.Combine(_dir, $"{Guid.NewGuid():N}.{extension}");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, xml) in parts)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new System.Text.UTF8Encoding(false));
            writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
        }

        return path;
    }
}
