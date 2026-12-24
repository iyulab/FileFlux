namespace FileFlux.Core;

/// <summary>
/// Which PDF pages to add to <see cref="RawContent.Images"/> as a picture of the whole page, and how
/// (<see cref="ExtractOptions.PageRendering"/>). A chart or diagram a page draws with lines and shapes is no embedded
/// picture, so its labels reach the text and the drawing is lost. The page keeps its text; unlike
/// <see cref="PageReadingOptions"/>, nothing is replaced and no service is needed.
/// </summary>
/// <remarks>
/// With an image-to-text service registered, the picture is described like the embedded ones. A page whose text
/// <see cref="ExtractOptions.PageReading"/> replaced has its picture marked <see cref="ImageInfo.ReadAsPage"/>: what it
/// shows is in the text already.
/// </remarks>
public sealed class PageRenderingOptions
{
    /// <summary>
    /// Which pages to render, from the reader's page record. Null: none. <see cref="PageQuality.FillOperators"/> and
    /// <see cref="PageQuality.StrokeOperators"/> tell a page with filled shapes or drawn lines from a page of text; a ruled
    /// table is lines too (<see cref="PageQuality.RuledTables"/>).
    /// </summary>
    public Func<PageQuality, bool>? SelectPages { get; set; }

    /// <summary>Render resolution in dots per inch. Default 150.</summary>
    public int Dpi { get; set; } = 150;

    /// <summary>The most pages one document renders; selected pages past it are named in the warnings. Null: no limit.</summary>
    public int? MaxPages { get; set; }
}
