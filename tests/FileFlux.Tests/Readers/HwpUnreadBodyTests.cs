using DocumentFormat.OpenXml.Packaging;
using FileFlux.Core.Infrastructure.Readers;

namespace FileFlux.Tests.Readers;

/// <summary>
/// An extraction that read none of the document's text says so in <c>extraction_failure_reason</c>, whatever the format: a
/// distribution document's notice is not its body, and a reference to a picture is not text.
/// </summary>
public class HwpUnreadBodyTests
{
    private static readonly string s_fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<RawContent> ExtractHwpAsync(string file, bool fromStream)
    {
        var reader = new HwpDocumentReader();
        var path = Path.Combine(s_fixtures, file);
        if (!fromStream)
            return await reader.ExtractAsync(path, null, Ct);

        await using var stream = File.OpenRead(path);
        return await reader.ExtractAsync(stream, file, null, Ct);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_distribution_document_gives_its_reason_and_not_its_notice_as_text(bool fromStream)
    {
        var raw = await ExtractHwpAsync("distribution.hwp", fromStream);

        Assert.Equal("distribution_document", raw.Hints[EmptyExtraction.HintKey]);
        Assert.Equal("", raw.Text);
        Assert.Empty(raw.Blocks);
        Assert.Contains("배포용 문서", (string)raw.Hints["distribution_notice"]);
        Assert.Contains(raw.Warnings, w => w.Contains("[distribution_document]"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_document_that_holds_only_a_picture_has_no_text_layer(bool fromStream)
    {
        var raw = await ExtractHwpAsync("image-only.hwp", fromStream);

        Assert.Equal("no_text_layer", raw.Hints[EmptyExtraction.HintKey]);
        Assert.NotEmpty(raw.Images);
        Assert.Contains(raw.Warnings, w => w.Contains("[no_text_layer]"));
    }

    [Fact]
    public async Task Leaving_the_images_out_of_the_result_does_not_hide_the_reason()
    {
        var raw = await new HwpDocumentReader().ExtractAsync(
            Path.Combine(s_fixtures, "image-only.hwp"), new ExtractOptions { ExtractImages = false }, Ct);

        Assert.Empty(raw.Images);
        Assert.Equal("no_text_layer", raw.Hints[EmptyExtraction.HintKey]);
    }

    /// <summary>The Office readers answer the same: the text of a copy of a document with pictures is removed, its pictures are not.</summary>
    [Fact]
    public async Task A_Word_document_that_holds_only_pictures_has_no_text_layer_and_one_with_text_has_a_text()
    {
        var withText = Path.Combine(s_fixtures, "demo.docx");
        var picturesOnly = Path.Combine(Path.GetTempPath(), $"fileflux-pictures-{Guid.NewGuid():N}.docx");
        File.Copy(withText, picturesOnly);
        try
        {
            using (var package = WordprocessingDocument.Open(picturesOnly, true))
            {
                // Keep the paragraphs that hold a picture, without their text.
                var body = package.MainDocumentPart!.Document!.Body!;
                package.MainDocumentPart.DeleteParts(new OpenXmlPart?[] { package.MainDocumentPart.FootnotesPart, package.MainDocumentPart.EndnotesPart }.OfType<OpenXmlPart>());
                foreach (var block in body.ChildElements.Where(e => e is not DocumentFormat.OpenXml.Wordprocessing.SectionProperties
                             && (e is not DocumentFormat.OpenXml.Wordprocessing.Paragraph || !e.Descendants<DocumentFormat.OpenXml.Wordprocessing.Drawing>().Any())).ToList())
                    block.Remove();
                foreach (var run in body.Descendants<DocumentFormat.OpenXml.Wordprocessing.Run>()
                             .Where(r => !r.Descendants<DocumentFormat.OpenXml.Wordprocessing.Drawing>().Any()).ToList())
                    run.Remove();
                foreach (var list in body.Descendants<DocumentFormat.OpenXml.Wordprocessing.ParagraphProperties>().ToList())
                    list.Remove();
            }

            var reader = new WordDocumentReader();
            var original = await reader.ExtractAsync(withText, null, Ct);
            var stripped = await reader.ExtractAsync(picturesOnly, null, Ct);

            Assert.NotEmpty(original.Images);
            Assert.False(original.Hints.ContainsKey(EmptyExtraction.HintKey));
            Assert.NotEmpty(stripped.Images);
            Assert.Equal("no_text_layer", stripped.Hints[EmptyExtraction.HintKey]);
        }
        finally
        {
            File.Delete(picturesOnly);
        }
    }
}
