using System.Globalization;
using Unpdf;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// Renders the pages <see cref="PageRenderingOptions.SelectPages"/> picks and adds each to the extracted images as a PNG
/// with its page number — the PDF counterpart of <see cref="SlideRenderer"/>.
/// </summary>
internal static class PageRenderer
{
    public static void Render(
        UnpdfDocument doc,
        IReadOnlyList<PageQuality> pages,
        ExtractOptions? options,
        List<ImageInfo> images,
        List<string> warnings,
        Dictionary<string, object> hints,
        CancellationToken cancellationToken)
    {
        var rendering = options?.PageRendering;
        if (rendering?.SelectPages is not { } select)
            return;

        if (options!.ExtractImages is false)
        {
            warnings.Add("PageRendering was set but ExtractImages is false; no page was rendered.");
            return;
        }

        var rendered = 0;
        var overBudget = new List<int>();
        foreach (var page in pages.Where(select).Select(q => q.Page))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (rendering.MaxPages is { } max && rendered >= max)
            {
                overBudget.Add(page);
                continue;
            }

            Unpdf.RenderedPage render;
            try
            {
                render = doc.RenderPage(page, new RenderPageOptions { Dpi = rendering.Dpi });
            }
            catch (UnpdfException ex)
            {
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"PageRendering: page {page} could not be rendered: {ex.Message}"));
                continue;
            }

            var gaps = render.Gaps;
            images.Add(new ImageInfo
            {
                Id = string.Create(CultureInfo.InvariantCulture, $"page-render-{page}"),
                PageNumber = page,
                MimeType = "image/png",
                Data = render.Png,
                OriginalSize = render.Png.Length,
                SourceUrl = string.Create(CultureInfo.InvariantCulture, $"rendered:page/{page}"),
                RenderedPage = new RenderedPage
                {
                    Dpi = rendering.Dpi,
                    Width = (int)render.Width,
                    Height = (int)render.Height,
                    UnpaintedShapes = Saturate((long)gaps.Shadings + gaps.Annotations),
                    UnpaintedImages = Saturate((long)gaps.Images + gaps.InlineImages),
                    UnpaintedTextRuns = Saturate(gaps.TextRuns),
                    UnpaintedContentStreams = Saturate(gaps.UndecodableContentStreams),
                    ApproximatedFills = Saturate((long)gaps.Colors + gaps.SoftMasks),
                    SubstitutedTextRuns = Saturate(render.SubstitutedTextRuns),
                },
            });
            rendered++;
        }

        if (overBudget.Count > 0)
        {
            warnings.Add(string.Create(CultureInfo.InvariantCulture,
                $"PageRendering: page(s) {PagesWithoutTextNote.Ranges(overBudget)} were selected but not rendered (MaxPages {rendering.MaxPages})."));
        }

        hints["rendered_pages"] = rendered;
    }

    private static int Saturate(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
}
