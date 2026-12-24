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
