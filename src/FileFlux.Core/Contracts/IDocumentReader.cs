namespace FileFlux.Core;

/// <summary>
/// Document reader interface - Stage 0: Read (file parsing).
/// Parses document structure without content extraction.
/// </summary>
public interface IDocumentReader
{
    /// <summary>
    /// Gets the list of supported file extensions.
    /// </summary>
    IEnumerable<string> SupportedExtensions { get; }

    /// <summary>
    /// Gets the reader type identifier (for logging/debugging).
    /// </summary>
    string ReaderType { get; }

    /// <summary>
    /// Checks if this reader can read the given file.
    /// </summary>
    /// <param name="fileName">File name to check.</param>
    /// <returns>True if the file can be read by this reader.</returns>
    bool CanRead(string fileName);

    /// <summary>
    /// Stage 0: Read - Parses document and returns structural information.
    /// </summary>
    /// <param name="filePath">Path to the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Parsed document structure.</returns>
    Task<ReadResult> ReadAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stage 0: Read - Parses document from stream.
    /// </summary>
    /// <param name="stream">Document stream.</param>
    /// <param name="fileName">Original file name (for extension detection).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Parsed document structure.</returns>
    Task<ReadResult> ReadAsync(Stream stream, string fileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stage 1: Extract - Extracts raw content from parsed document (no markdown conversion).
    /// </summary>
    /// <param name="filePath">Path to the file.</param>
    /// <param name="options">Extraction options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Extracted raw content with structured data.</returns>
    Task<RawContent> ExtractAsync(string filePath, ExtractOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stage 1: Extract - Extracts raw content from stream (no markdown conversion).
    /// </summary>
    /// <param name="stream">Document stream.</param>
    /// <param name="fileName">Original file name (for extension detection).</param>
    /// <param name="options">Extraction options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Extracted raw content with structured data.</returns>
    Task<RawContent> ExtractAsync(Stream stream, string fileName, ExtractOptions? options = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Options for content extraction stage.
/// </summary>
/// <remarks>
/// The readers shipped here produce Markdown text (tables and headings inline) plus images. The PDF, Word, PowerPoint,
/// Excel and HWP readers also fill <see cref="RawContent.Tables"/> with the same tables as structured data and
/// <see cref="RawContent.Blocks"/> with the text around them, without Markdown. The four switches that promised structured table/block extraction
/// (<c>ExtractTables</c>, <c>DetectBlockTypes</c>, <c>PreserveCoordinates</c>, <c>MinTableConfidence</c>) and the
/// <c>CustomOptions</c> bag were read by nothing and were removed in 0.25.0.
/// </remarks>
public class ExtractOptions
{
    /// <summary>
    /// Whether to extract images from document.
    /// </summary>
    /// <remarks>Applied by every reader (PDF, DOCX/XLSX, PPTX, HWP) through <c>ImageExtractionPolicy</c>: when false
    /// the result carries no images and no image hints. Before 0.24.2 no reader read this member.</remarks>
    public bool ExtractImages { get; set; } = true;

    /// <summary>
    /// Maximum image size in bytes (null for no limit).
    /// </summary>
    /// <remarks>An image whose data is larger is dropped from the result and named in <c>RawContent.Warnings</c>
    /// (every reader, same rule). Before 0.24.2 no reader read this member.</remarks>
    public int? MaxImageSize { get; set; }

    /// <summary>
    /// Page range to extract (null for all pages).
    /// </summary>
    public (int Start, int End)? PageRange { get; set; }

    /// <summary>
    /// Whether the PDF, Word, PowerPoint and Excel readers send the images of a document — the embedded pictures, and the
    /// pages and slides drawn through <see cref="PageRendering"/> and <see cref="SlideRendering"/> — to the registered
    /// <c>IImageToTextService</c> and append its descriptions to the text. Default true. False leaves them in
    /// <see cref="RawContent.Images"/> undescribed, for a consumer that describes images itself or registers the service
    /// only for <see cref="PageReading"/>, which this does not affect.
    /// </summary>
    public bool DescribeImages { get; set; } = true;

    /// <summary>
    /// Whether what a Word, Excel or PowerPoint document hides — hidden text, hidden sheets, rows and columns, hidden
    /// slides and pictures in them — is read like the rest. Default false: it is left out of the text, tables,
    /// blocks and images, and a warning and the hints <c>hidden_sections</c>, <c>hidden_rows</c>, <c>hidden_columns</c>,
    /// <c>hidden_characters</c> and <c>hidden_images</c> say how much that was. A row that a filter leaves out of view is not
    /// hidden and is always read; the hint <c>filtered_rows</c> counts those.
    /// </summary>
    public bool IncludeHiddenContent { get; set; }

    /// <summary>
    /// Whether a workbook's text repeats the value of a cell merged over several rows on each row it covers, so that a
    /// row on its own (a table split into chunks) still says which group it belongs to. Default true. A cell merged only
    /// over columns is written once, and <see cref="RawContent.Tables"/> keeps the merge as it is
    /// (<see cref="TableData.MergedCells"/>). Applies to <c>.xlsx</c>/<c>.xls</c>, whose tables FileFlux writes itself.
    /// </summary>
    public bool RepeatMergedCells { get; set; } = true;

    /// <summary>
    /// Render pages the page record selects and read them through the registered <c>IImageToTextService</c> (PDF, with
    /// the multimodal reader that <c>AddFileFlux</c> registers). Null (default): no page is rendered.
    /// </summary>
    public PageReadingOptions? PageReading { get; set; }

    /// <summary>
    /// Render the PDF pages <see cref="PageRenderingOptions.SelectPages"/> picks and add each to
    /// <see cref="RawContent.Images"/> as a PNG with its page number, for charts and diagrams drawn on a page that has
    /// readable text. The text stays as it is. Null (default): no page is rendered. With <see cref="ExtractImages"/> false
    /// nothing is rendered and a warning says so.
    /// </summary>
    public PageRenderingOptions? PageRendering { get; set; }

    /// <summary>
    /// Render the presentation slides <see cref="SlideRenderingOptions.SelectSlides"/> picks and add each to
    /// <see cref="RawContent.Images"/> as a PNG with its slide number (<c>.pptx</c>). Null (default): no slide is rendered.
    /// With <see cref="ExtractImages"/> false nothing is rendered and a warning says so.
    /// </summary>
    public SlideRenderingOptions? SlideRendering { get; set; }

    /// <summary>
    /// Default extraction options.
    /// </summary>
    public static ExtractOptions Default => new();

    /// <summary>
    /// Minimal extraction (text only, no images). Every reader converts tables it finds to Markdown in the text;
    /// there is no separate table/block extraction to switch off (see the class remarks).
    /// </summary>
    public static ExtractOptions TextOnly => new()
    {
        ExtractImages = false
    };

    /// <summary>
    /// Full extraction (images included).
    /// </summary>
    public static ExtractOptions Full => new()
    {
        ExtractImages = true
    };
}

/// <summary>
/// Factory for creating document readers.
/// </summary>
public interface IDocumentReaderFactory
{
    /// <summary>
    /// Gets a reader capable of reading the specified file.
    /// </summary>
    /// <param name="fileName">File name to get a reader for.</param>
    /// <returns>A document reader, or null if no suitable reader is found.</returns>
    IDocumentReader? GetReader(string fileName);

    /// <summary>
    /// Gets the reader for content whose name may not tell the truth.
    /// </summary>
    /// <param name="fileName">The declared file name (or just its extension).</param>
    /// <param name="detectedExtension">
    /// The format the content was recognised as (<see cref="FileFlux.Core.Infrastructure.Readers.FormatSignature"/>),
    /// or <see langword="null"/> when the content is not decisive.
    /// </param>
    /// <returns>
    /// The reader the name selects when it reads the detected format or nothing was detected;
    /// otherwise the reader for the detected format, falling back to the name's reader when none is
    /// registered for it. A file whose name selects no reader at all is still read when its content
    /// is recognised.
    /// </returns>
    IDocumentReader? GetReader(string fileName, string? detectedExtension);

    /// <summary>
    /// Gets all registered readers.
    /// </summary>
    /// <returns>Collection of all available readers.</returns>
    IEnumerable<IDocumentReader> GetAllReaders();

    /// <summary>
    /// Checks if any reader can handle the specified file.
    /// </summary>
    /// <param name="fileName">File name to check.</param>
    /// <returns>True if a suitable reader exists.</returns>
    bool CanRead(string fileName);
}
