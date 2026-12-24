using System.Text;
using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// A PDF with text on some pages and only a picture on others says which pages gave no text; a blank page is not one of
/// them, and image references do not count as a page's text.
/// </summary>
public class PartlyScannedPdfTests
{
    private const string Text = "BT /F1 14 Tf 20 100 Td (Readable text) Tj ET\n";
    private const string Picture = "q 300 0 0 200 0 0 cm /Im1 Do Q\n";
    private const string Outlines = "10 10 50 50 re f 80 10 50 50 re f\n";

    [Fact]
    public async Task PagesThatShowSomethingButGaveNoText_AreNamed()
    {
        var content = await ExtractAsync(Text, Picture, "", Outlines, Text, Picture + "BT /F1 9 Tf 150 100 Td (6) Tj ET\n");

        Assert.Equal(ProcessingStatus.Completed, content.Status);
        Assert.Equal([2, 4], content.PagesWithoutText);
        Assert.Equal("2,4", content.Hints["pages_without_text"]);
        Assert.Contains(content.Warnings, w => w.Contains("page(s) 2,4,", StringComparison.Ordinal));

        var pages = content.Quality.Pages;
        Assert.Equal([12, 0, 0, 0, 12, 1], pages.Select(p => p.TextCharacters));
        Assert.Equal([false, false, true, false, false, false], pages.Select(p => p.IsBlank));
        Assert.True(pages[5].Characters > pages[5].TextCharacters);
        Assert.Equal(2, pages[3].FillOperators);
    }

    [Fact]
    public async Task ADocumentWithTextOnEveryPage_SaysNothing()
    {
        var content = await ExtractAsync(Text, "", Text);

        Assert.Empty(content.PagesWithoutText);
        Assert.False(content.Hints.ContainsKey("pages_without_text"));
        Assert.Empty(content.Warnings);
    }

    [Fact]
    public async Task AScan_HasTheHint_AndOneWarning()
    {
        var content = await ExtractAsync(Picture, Picture);

        Assert.Equal("1-2", content.Hints["pages_without_text"]);
        Assert.Equal("no_text_layer", content.Hints["extraction_failure_reason"]);
        Assert.Single(content.Warnings);
    }

    [Theory]
    [InlineData(new[] { 1 }, "1")]
    [InlineData(new[] { 1, 2, 3, 5, 7, 8 }, "1-3,5,7-8")]
    public void Ranges(int[] pages, string expected) => Assert.Equal(expected, PagesWithoutTextNote.Ranges(pages));

    private static async Task<RawContent> ExtractAsync(params string[] pages)
    {
        using var stream = new MemoryStream(Build(pages));
        return await new PdfDocumentReader().ExtractAsync(stream, "mixed.pdf", cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>One page per content stream; /F1 is Helvetica and /Im1 a 100 x 100 gray image.</summary>
    internal static byte[] Build(params string[] pages)
    {
        var objects = new List<string>
        {
            "<</Type/Catalog/Pages 2 0 R>>",
            $"<</Type/Pages/Kids[{string.Join(' ', pages.Select((_, i) => $"{5 + i * 2} 0 R"))}]/Count {pages.Length}>>",
            "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>",
            "<</Type/XObject/Subtype/Image/Width 100/Height 100/ColorSpace/DeviceGray/BitsPerComponent 8/Length 10000>>stream\n"
                + new string('x', 10000) + "\nendstream"
        };
        for (var i = 0; i < pages.Length; i++)
        {
            objects.Add("<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 200]/Resources<</Font<</F1 3 0 R>>/XObject<</Im1 4 0 R>>>>"
                + $"/Contents {6 + i * 2} 0 R>>");
            objects.Add($"<</Length {pages[i].Length}>>stream\n{pages[i]}endstream");
        }

        using var buffer = new MemoryStream();
        void Write(string s) => buffer.Write(Encoding.ASCII.GetBytes(s));
        Write("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(buffer.Position);
            Write($"{i + 1} 0 obj{objects[i]}endobj\n");
        }

        var xref = buffer.Position;
        Write($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            Write($"{offset:D10} 00000 n \n");
        Write($"trailer<</Size {objects.Count + 1}/Root 1 0 R>>\nstartxref\n{xref}\n%%EOF\n");
        return buffer.ToArray();
    }
}
