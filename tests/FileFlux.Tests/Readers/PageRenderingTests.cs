using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using FileFlux.Infrastructure.Readers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// <see cref="ExtractOptions.PageRendering"/>: a page with readable text and a drawing keeps its text and also comes out as
/// a picture, so the drawing is not lost.
/// </summary>
public class PageRenderingTests
{
    private const string Text = "BT /F1 14 Tf 20 100 Td (Readable text) Tj ET\n";
    private const string Chart = Text + "10 10 20 50 re f 40 10 20 80 re f 70 10 20 30 re f\n";
    private const string Picture = "q 300 0 0 200 0 0 cm /Im1 Do Q\n";

    private static readonly byte[] s_png = [0x89, 0x50, 0x4E, 0x47];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ASelectedPage_IsAPicture_AndKeepsItsText()
    {
        var plain = await ExtractAsync(null, Text, Chart);
        var content = await ExtractAsync(
            new ExtractOptions { PageRendering = new PageRenderingOptions { SelectPages = p => p.FillOperators >= 3, Dpi = 72 } }, Text, Chart);

        Assert.Equal(plain.Text, content.Text);
        Assert.Empty(plain.Images);
        var image = Assert.Single(content.Images);
        Assert.Equal((2, "image/png", "page-render-2"), (image.PageNumber, image.MimeType, image.Id));
        Assert.Equal(s_png, image.Data![..4]);
        Assert.Equal((72, 300, 200), (image.RenderedPage!.Dpi, image.RenderedPage.Width, image.RenderedPage.Height));
        Assert.True(image.RenderedPage.IsComplete);
        Assert.Equal(1, content.Hints["rendered_pages"]);
        Assert.Equal(1, content.Hints["image_count"]);
    }

    // A line chart fills nothing: only the stroke count tells its page from a page of text.
    [Fact]
    public async Task APageDrawnWithLinesAlone_CanBeSelected()
    {
        const string lines = Text + "10 10 m 60 80 l 110 40 l S 10 10 m 10 90 l S 20 20 30 30 re B\n";

        var content = await ExtractAsync(
            new ExtractOptions { PageRendering = new PageRenderingOptions { SelectPages = p => p.StrokeOperators >= 3, Dpi = 72 } }, Text, lines);

        Assert.Equal([(0, 0), (1, 3)], content.Quality.Pages.Select(p => (p.FillOperators, p.StrokeOperators)));
        Assert.Equal(2, Assert.Single(content.Images).PageNumber);
    }

    [Fact]
    public async Task PagesPastTheBudget_AreNamed()
    {
        var content = await ExtractAsync(
            new ExtractOptions { PageRendering = new PageRenderingOptions { SelectPages = _ => true, MaxPages = 1 } }, Chart, Chart, Chart);

        Assert.Single(content.Images);
        Assert.Contains(content.Warnings, w => w.Contains("page(s) 2-3 ", StringComparison.Ordinal) && w.Contains("MaxPages 1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task WithExtractImagesOff_NothingIsRendered_AndAWarningSaysSo()
    {
        var content = await ExtractAsync(
            new ExtractOptions { ExtractImages = false, PageRendering = new PageRenderingOptions { SelectPages = _ => true } }, Chart);

        Assert.Empty(content.Images);
        Assert.Contains(content.Warnings, w => w.StartsWith("PageRendering", StringComparison.Ordinal));
    }

    // The scan is read into the text, so only the chart page is left to describe; with descriptions off, not even that.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARenderedPage_IsDescribed_UnlessItsReadReplacedIt(bool describe)
    {
        var service = new PurposeService();
        var reader = new MultiModalPdfDocumentReader(new ServiceCollection().AddSingleton<IImageToTextService>(service).BuildServiceProvider());
        using var stream = new MemoryStream(PartlyScannedPdfTests.Build(Chart, Picture));

        var content = await reader.ExtractAsync(stream, "chart.pdf", new ExtractOptions
        {
            DescribeImages = describe,
            PageReading = new PageReadingOptions { SelectPages = p => !p.HasTextLayer },
            PageRendering = new PageRenderingOptions { SelectPages = _ => true },
        }, Ct);

        (ImageToTextPurpose, int?)[] described = describe ? [(ImageToTextPurpose.PageDrawing, 1)] : [];
        Assert.Equal([(ImageToTextPurpose.PageRender, 2), .. described], service.Calls);
        Assert.Equal(describe, content.Text.Contains("Page 1 (rendered):", StringComparison.Ordinal));
        Assert.DoesNotContain("Page 2 (rendered):", content.Text, StringComparison.Ordinal);
    }

    private static async Task<RawContent> ExtractAsync(ExtractOptions? options, params string[] pages)
    {
        using var stream = new MemoryStream(PartlyScannedPdfTests.Build(pages));
        return await new PdfDocumentReader().ExtractAsync(stream, "pages.pdf", options, Ct);
    }

    private sealed class PurposeService : IImageToTextService
    {
        public List<(ImageToTextPurpose, int?)> Calls { get; } = [];

        public IEnumerable<string> SupportedImageFormats => ["png"];

        public string ProviderName => "Purpose";

        public Task<ImageToTextResult> ExtractTextAsync(byte[] imageData, ImageToTextOptions? options = null, CancellationToken cancellationToken = default)
        {
            Calls.Add((options!.Purpose, options.PageNumber));
            return Task.FromResult(new ImageToTextResult { ExtractedText = "What the picture shows." });
        }

        public Task<ImageToTextResult> ExtractTextAsync(Stream imageStream, ImageToTextOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ImageToTextResult> ExtractTextAsync(string imagePath, ImageToTextOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
