namespace FileFlux.Core;

/// <summary>
/// Stage 1 output: Raw content extraction result.
/// Contains structured raw data before markdown conversion.
/// </summary>
public class RawContent
{
    /// <summary>
    /// Unique extraction ID.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Reference to ReadResult ID (if available).
    /// </summary>
    public Guid? ReadId { get; set; }

    /// <summary>
    /// Extracted raw text (plain text, no markdown).
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// A shallow copy carrying <paramref name="text"/> — for a pipeline step that hands the text as cleaned so far to
    /// a component typed on <see cref="RawContent"/>. A memberwise copy, so a member added later is carried too.
    /// </summary>
    internal RawContent WithText(string text)
    {
        var copy = (RawContent)MemberwiseClone();
        copy.Text = text;
        return copy;
    }

    /// <summary>
    /// Where the text came from in the source — pages, time ranges — as ordered spans over <see cref="Text"/>.
    /// A reader that knows it fills this; refinement carries the spans to <see cref="RefinedContent.Spans"/>, and
    /// chunking writes them onto each chunk's <see cref="SourceLocation"/>. Empty when the reader does not know.
    /// </summary>
    public IReadOnlyList<SourceSpan> Spans { get; set; } = [];

    /// <summary>
    /// The document's text as a list of blocks — paragraphs, headings, list items, code, notes — as the document has it:
    /// no Markdown escapes, and a list item's marker (<c>1.</c>, <c>•</c>) in <c>Props["marker"]</c> instead of the text.
    /// Filled by the PDF, Word, PowerPoint, Excel and HWP readers; empty for the others.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Tables are not blocks: they are in <see cref="Tables"/>, and <see cref="TextBlock.Order"/> and a table's
    /// <c>Props["block_order"]</c> count in one order, so the two together give the document back. Running headers and
    /// footers a parser reports apart from the body are not included.
    /// </para>
    /// <para>
    /// The blocks are the parser's structure, not a split of <see cref="Text"/>: descriptions appended to the text have no
    /// block. A page replaced by a read (<see cref="ExtractOptions.PageReading"/>) has one block with the read.
    /// </para>
    /// </remarks>
    public List<TextBlock> Blocks { get; set; } = [];

    /// <summary>
    /// The tables of <see cref="Text"/> as structured data — the same tables the text carries inline, not additional
    /// ones. <see cref="Text"/> stays authoritative: nothing in the pipeline writes these into the text again.
    /// </summary>
    public List<TableData> Tables { get; set; } = [];

    /// <summary>
    /// Extracted images from document.
    /// </summary>
    public List<ImageInfo> Images { get; set; } = [];

    /// <summary>
    /// Source file information.
    /// </summary>
    public SourceFileInfo File { get; set; } = new();

    /// <summary>
    /// Extraction quality metrics.
    /// </summary>
    public ExtractionQuality Quality { get; set; } = new();

    /// <summary>
    /// Pages rendered and read through an image-to-text service because <see cref="ExtractOptions.PageReading"/>
    /// selected them, one record per selected page; empty when page reading was not asked for.
    /// </summary>
    public IReadOnlyList<PageRead> PageReads { get; set; } = [];

    /// <summary>
    /// Extraction timestamp.
    /// </summary>
    public DateTime ExtractedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Processing duration.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Reader type used for extraction.
    /// </summary>
    public string ReaderType { get; set; } = string.Empty;

    /// <summary>
    /// Structural hints detected by reader.
    /// </summary>
    public Dictionary<string, object> Hints { get; set; } = [];

    /// <summary>
    /// Extraction warnings.
    /// </summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    /// Processing status.
    /// </summary>
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Completed;

    /// <summary>
    /// Errors encountered during extraction.
    /// </summary>
    public List<ProcessingError> Errors { get; set; } = [];

    /// <summary>
    /// Success indicator.
    /// </summary>
    public bool IsSuccess => Status == ProcessingStatus.Completed && Errors.Count == 0;

    /// <summary>
    /// Whether content has structured blocks.
    /// </summary>
    public bool HasBlocks => Blocks.Count > 0;

    /// <summary>
    /// The 1-based numbers of the PDF pages that show something but gave no text — a scan, a picture, text drawn as
    /// shapes or lost in decoding — and were not replaced by a read (<see cref="ExtractOptions.PageReading"/>).
    /// <see cref="Text"/> does not cover them. A page with a few characters over a picture is not listed: compare
    /// <see cref="PageQuality.TextCharacters"/> with <see cref="PageQuality.ImageCoverage"/>.
    /// </summary>
    public IReadOnlyList<int> PagesWithoutText
    {
        get
        {
            var read = PageReads.Where(r => r.Outcome == PageReadOutcome.Replaced).Select(r => r.Page).ToHashSet();
            return Quality.Pages
                .Where(q => q.TextCharacters == 0 && !q.IsBlank && !read.Contains(q.Page))
                .Select(q => q.Page)
                .ToList();
        }
    }

    /// <summary>
    /// Whether content has tables.
    /// </summary>
    public bool HasTables => Tables.Count > 0;

    /// <summary>
    /// Whether content has images.
    /// </summary>
    public bool HasImages => Images.Count > 0;

    /// <summary>
    /// Total table count.
    /// </summary>
    public int TableCount => Tables.Count;

    /// <summary>
    /// Count of tables needing LLM assistance.
    /// </summary>
    public int LowConfidenceTableCount => Tables.Count(t => t.NeedsLlmAssist);
}

/// <summary>
/// Source file metadata.
/// </summary>
public class SourceFileInfo
{
    /// <summary>
    /// File name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// File extension.
    /// </summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// File creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// File modification timestamp.
    /// </summary>
    public DateTime ModifiedAt { get; set; }
}

/// <summary>
/// How well the source was read, page by page. A reader that knows fills it; empty when it does not.
/// </summary>
public sealed class ExtractionQuality
{
    /// <summary>
    /// One record per page, in page order — page numbers as in <see cref="RawContent.Spans"/>. Empty when the reader
    /// has no page signals (only the PDF reader reports them today).
    /// </summary>
    public IReadOnlyList<PageQuality> Pages { get; init; } = [];
}

/// <summary>
/// What a reader can say about one page's extraction — the facts a consumer needs to decide whether that page should
/// be read another way (for example rendered and read by a vision model). Thresholds are the consumer's.
/// </summary>
/// <param name="Page">1-based page number, the numbering of <see cref="RawContent.Spans"/>.</param>
public sealed record PageQuality(int Page)
{
    /// <summary>
    /// Length of this page's span in <see cref="RawContent.Text"/>, Markdown and image references included; 0 when the page
    /// produced none. For how much text the page has, use <see cref="TextCharacters"/>.
    /// </summary>
    public int Characters { get; init; }

    /// <summary>
    /// The page's characters other than whitespace, image references (<c>![](…)</c>) left out. 0 for a scan whose span is
    /// only the reference to its picture.
    /// </summary>
    public int TextCharacters { get; init; }

    /// <summary>U+FFFD replacement characters in this page's text — decode failures that survived as glyphs.</summary>
    public int ReplacementCharacters { get; init; }

    /// <summary>Text-showing operators the parser found on the page.</summary>
    public int TextOperators { get; init; }

    /// <summary>Image paints the parser found on the page.</summary>
    public int ImageOperators { get; init; }

    /// <summary>
    /// Form XObject paints on the page. The text and images drawn inside a form are already counted in
    /// <see cref="TextOperators"/> and <see cref="ImageOperators"/>.
    /// </summary>
    public int FormOperators { get; init; }

    /// <summary>
    /// Path-filling operators on the page. Many, with no text operator, can be text drawn as filled outlines. Lines that
    /// are only stroked are counted in <see cref="StrokeOperators"/>.
    /// </summary>
    public int FillOperators { get; init; }

    /// <summary>
    /// Path-stroking operators on the page: the lines of a line chart, a circuit or a flow diagram, and also the rules of a
    /// table (see <see cref="RuledGrids"/>). A path both filled and stroked is counted here and in <see cref="FillOperators"/>.
    /// </summary>
    public int StrokeOperators { get; init; }

    /// <summary>The parser dropped this page's OCR text layer because it could not be read.</summary>
    public bool OcrLayerSuppressed { get; init; }

    /// <summary>Text runs the font decoder could not read and discarded on this page; that text is missing.</summary>
    public int SuppressedTextRuns { get; init; }

    /// <summary>Content streams of this page the parser could not decode and left out; what they draw is missing.</summary>
    public int UndecodableContentStreams { get; init; }

    /// <summary>
    /// Share of the page painted by images, 0 to 1, clipped to what the page shows. Tells a full-page scan (near 1) from a
    /// logo (a few hundredths) when both report one image paint.
    /// </summary>
    public double ImageCoverage { get; init; }

    /// <summary>The most text regions set side by side at any height: 1 for one column, 2 for two, 0 for no text.</summary>
    public int ColumnCount { get; init; }

    /// <summary>Text regions the reading order read one after another.</summary>
    public int ReadingRegions { get; init; }

    /// <summary>
    /// Regions read line by line across although their text looked like two columns — where the reading order had to
    /// guess, so the page's text may interleave two columns.
    /// </summary>
    public int AmbiguousLayoutRegions { get; init; }

    /// <summary>Text runs not set horizontally left to right (rotated, vertical, upside down); their order may be wrong.</summary>
    public int RotatedTextRuns { get; init; }

    /// <summary>Ruling-line grids drawn on the page.</summary>
    public int RuledGrids { get; init; }

    /// <summary>Tables built from the page's ruling-line grids; fewer than <see cref="RuledGrids"/> means a drawn grid produced no table.</summary>
    public int RuledTables { get; init; }

    /// <summary>The page's rotation: 0, 90, 180 or 270 degrees clockwise.</summary>
    public int Rotation { get; init; }

    /// <summary>The page has a text layer the parser could read: text operators, and no suppressed OCR layer.</summary>
    public bool HasTextLayer => TextOperators > 0 && !OcrLayerSuppressed;

    /// <summary>
    /// Nothing on the page is known to show: no text, picture, filled shape or line, and nothing the parser had to leave out.
    /// Rendering such a page yields an empty sheet.
    /// </summary>
    public bool IsBlank => TextCharacters == 0 && ImageOperators == 0 && FillOperators == 0 && StrokeOperators == 0
                           && SuppressedTextRuns == 0 && UndecodableContentStreams == 0 && !OcrLayerSuppressed;
}

/// <summary>
/// Processing status enumeration.
/// </summary>
public enum ProcessingStatus
{
    /// <summary>
    /// Processing completed successfully.
    /// </summary>
    Completed,

    /// <summary>
    /// Processing failed.
    /// </summary>
    Failed,

    /// <summary>
    /// Processing partially completed.
    /// </summary>
    Partial
}

/// <summary>
/// Processing error details.
/// </summary>
public class ProcessingError
{
    /// <summary>
    /// Error code.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Error message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Pipeline stage where error occurred.
    /// </summary>
    public string Stage { get; set; } = string.Empty;

    /// <summary>
    /// Additional error details.
    /// </summary>
    public Dictionary<string, object> Details { get; set; } = new();

    /// <summary>
    /// Error timestamp.
    /// </summary>
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
