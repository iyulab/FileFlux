using System.Text.RegularExpressions;
using FileFlux.Core;
using Undoc;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// Microsoft Word document reader (.docx, and .doc from Word 6.0/95 through 97-2003) using Undoc (Rust FFI).
/// High-performance native library for Office document extraction.
/// </summary>
public partial class WordDocumentReader : IDocumentReader
{
    public string ReaderType => "WordReader";

    // The OOXML package and its 97-2003 compound-file predecessor; the Office parser reads both.
    private static readonly string[] Formats = [".docx", ".doc"];

    public IEnumerable<string> SupportedExtensions => Formats;

    /// <summary>The extension of what was parsed: the container, not the file name.</summary>
    private static string ExtensionOf(OfficeContainer container)
        => container == OfficeContainer.CompoundFile ? ".doc" : ".docx";

    public bool CanRead(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return false;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension is ".docx" or ".doc";
    }

    // ========================================
    // Stage 0: Read (Document Structure)
    // ========================================

    public async Task<ReadResult> ReadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Word document not found: {filePath}");

        if (!FormatSignature.Accepts(SupportedExtensions, filePath, () => FormatSignature.DetectFile(filePath)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(filePath)}", nameof(filePath));

        var startTime = DateTime.UtcNow;
        var fileInfo = new FileInfo(filePath);

        try
        {
            var result = new ReadResult
            {
                File = new SourceFileInfo
                {
                    Name = FileNameHelper.ExtractSafeFileName(fileInfo),
                    Extension = ExtensionOf(ContainerSignature.DetectFile(filePath)),
                    Size = fileInfo.Length,
                    CreatedAt = fileInfo.CreationTimeUtc,
                    ModifiedAt = fileInfo.LastWriteTimeUtc
                },
                ReaderType = ReaderType
            };

            FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectFile(filePath), Formats, filePath, "Failed to read Word document");
            using var doc = UndocDocument.ParseFile(filePath);

            if (!string.IsNullOrWhiteSpace(doc.Title))
                result.DocumentProps["title"] = doc.Title;
            if (!string.IsNullOrWhiteSpace(doc.Author))
                result.DocumentProps["author"] = doc.Author;

            result.DocumentProps["section_count"] = doc.SectionCount;
            result.DocumentProps["resource_count"] = doc.ResourceCount;

            result.Pages.Add(new PageInfo
            {
                Number = 1,
                HasContent = fileInfo.Length > 0,
                Props = { ["file_type"] = "word_document" }
            });

            result.Duration = DateTime.UtcNow - startTime;
            return await Task.FromResult(result).ConfigureAwait(false);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, filePath, $"Failed to read Word document: {ex.Message}");
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(filePath, $"Failed to read Word document: {ex.Message}", ex);
        }
    }

    public async Task<ReadResult> ReadAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!FormatSignature.Accepts(SupportedExtensions, fileName, () => FormatSignature.DetectStream(stream)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(fileName)}", nameof(fileName));

        var startTime = DateTime.UtcNow;

        // Hoisted so the catch blocks can classify the container they were handed.
        byte[] bytes = [];

        try
        {
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
            bytes = memoryStream.ToArray();

            var result = new ReadResult
            {
                File = new SourceFileInfo
                {
                    Name = fileName,
                    Extension = ExtensionOf(ContainerSignature.Detect(bytes)),
                    Size = bytes.Length,
                    CreatedAt = DateTime.UtcNow,
                    ModifiedAt = DateTime.UtcNow
                },
                ReaderType = ReaderType
            };

            FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectBytes(bytes), Formats, fileName, "Failed to read Word document");
            using var doc = UndocDocument.ParseBytes(bytes);

            if (!string.IsNullOrWhiteSpace(doc.Title))
                result.DocumentProps["title"] = doc.Title;
            if (!string.IsNullOrWhiteSpace(doc.Author))
                result.DocumentProps["author"] = doc.Author;

            result.DocumentProps["section_count"] = doc.SectionCount;
            result.DocumentProps["resource_count"] = doc.ResourceCount;

            result.Pages.Add(new PageInfo
            {
                Number = 1,
                HasContent = bytes.Length > 0,
                Props = { ["file_type"] = "word_document" }
            });

            result.Duration = DateTime.UtcNow - startTime;
            return result;
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, fileName, $"Failed to read Word document from stream: {ex.Message}");
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(fileName, $"Failed to read Word document from stream: {ex.Message}", ex);
        }
    }

    // ========================================
    // Stage 1: Extract (Raw Content)
    // ========================================

    public async Task<RawContent> ExtractAsync(string filePath, ExtractOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Word document not found: {filePath}");

        if (!FormatSignature.Accepts(SupportedExtensions, filePath, () => FormatSignature.DetectFile(filePath)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(filePath)}", nameof(filePath));

        try
        {
            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractWordContent(filePath, options, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, filePath, ContainerSignature.AnnotateFailure($"Failed to extract Word document: {ex.Message}", ContainerSignature.DetectFile(filePath), FormatSignature.DetectFile(filePath), OfficeContainer.Zip, OfficeContainer.CompoundFile));
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(
                filePath,
                ContainerSignature.AnnotateFailure($"Failed to extract Word document: {ex.Message}", ContainerSignature.DetectFile(filePath), FormatSignature.DetectFile(filePath), OfficeContainer.Zip, OfficeContainer.CompoundFile),
                ex);
        }
    }

    public async Task<RawContent> ExtractAsync(Stream stream, string fileName, ExtractOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!FormatSignature.Accepts(SupportedExtensions, fileName, () => FormatSignature.DetectStream(stream)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(fileName)}", nameof(fileName));

        // Hoisted so the catch blocks can classify the container they were handed.
        byte[] bytes = [];

        try
        {
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
            bytes = memoryStream.ToArray();

            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractWordContentFromBytes(bytes, fileName, options, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, fileName, ContainerSignature.AnnotateFailure($"Failed to extract Word document from stream: {ex.Message}", ContainerSignature.Detect(bytes), FormatSignature.DetectBytes(bytes), OfficeContainer.Zip, OfficeContainer.CompoundFile));
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(
                fileName,
                ContainerSignature.AnnotateFailure($"Failed to extract Word document from stream: {ex.Message}", ContainerSignature.Detect(bytes), FormatSignature.DetectBytes(bytes), OfficeContainer.Zip, OfficeContainer.CompoundFile),
                ex);
        }
    }

    private static RawContent ExtractWordContent(string filePath, ExtractOptions? options, CancellationToken cancellationToken)
    {

        // An encrypted document is a compound file wrapping the real package, so without this it
        // arrives at the parser looking like an ordinary container mismatch. It is a more specific
        // condition with a different remedy, and unlike a misdeclared file it is nobody's mistake.
        if (ContainerSignature.DetectFile(filePath) == OfficeContainer.CompoundFile)
            CompoundFileEncryption.ThrowIfEncrypted(SourceFile.ReadAllBytes(filePath), Path.GetFileName(filePath));
        var fileInfo = new FileInfo(filePath);
        var warnings = new List<string>();
        var structuralHints = new Dictionary<string, object>();
        var extractedImages = new List<ImageInfo>();

        FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectFile(filePath), Formats, filePath, "Failed to extract Word document");
        using var doc = UndocDocument.ParseFile(filePath);

        // Convert to Markdown using Undoc native library
        var includeHidden = (options ?? ExtractOptions.Default).IncludeHiddenContent;
        HiddenOfficeContent.Note(doc, includeHidden, structuralHints, warnings);
        var markdown = doc.ToMarkdown(ParserMarkdownOptions.Office(includeHidden));

        // Remove null bytes
        markdown = ImageAltText.CleanMarkdown(TextSanitizer.RemoveNullBytes(markdown));

        // Extract metadata
        if (!string.IsNullOrWhiteSpace(doc.Title))
            structuralHints["document_title"] = doc.Title;
        if (!string.IsNullOrWhiteSpace(doc.Author))
            structuralHints["author"] = doc.Author;

        structuralHints["section_count"] = doc.SectionCount;

        // Extract embedded resources (images)
        var resources = UndocImageResources.Shown(doc, includeHidden);
        foreach (var (resourceId, altText, referenceName) in resources)
        {
            var resourceData = doc.GetResourceData(resourceId);
            if (resourceData != null)
            {
                var imageInfo = new ImageInfo
                {
                    Id = resourceId,
                    MimeType = ImageMimeTypeDetector.Detect(resourceData, resourceId),
                    Data = resourceData,
                    OriginalSize = resourceData.Length,
                    SourceUrl = $"embedded:{resourceId}"
                };
                ImageAltText.Attach(imageInfo, altText);
                UndocImageResources.AttachReference(imageInfo, referenceName);
                extractedImages.Add(imageInfo);
            }
        }

        // Update structural hints
        structuralHints["file_type"] = "word_document";
        structuralHints["character_count"] = markdown.Length;
        structuralHints["word_count"] = CountWords(markdown);
        structuralHints["paragraph_count"] = CountParagraphs(markdown);
        structuralHints["conversion_method"] = "undoc_native";

        if (extractedImages.Count > 0)
        {
            structuralHints["image_count"] = extractedImages.Count;
            structuralHints["has_images"] = true;
        }

        // Detect structural elements
        var hasHeaders = HeaderRegex().IsMatch(markdown);
        var hasTables = MarkdownTables.Contains(markdown);
        var hasLists = ListRegex().IsMatch(markdown);
        var hasLinks = LinkRegex().IsMatch(markdown);

        if (hasHeaders) structuralHints["has_headers"] = true;
        if (hasTables) structuralHints["has_tables"] = true;
        if (hasLists) structuralHints["has_lists"] = true;
        if (hasLinks) structuralHints["has_links"] = true;

        var (tables, blocks) = ParserTableJson.TryReadStructure(
            () => HiddenOfficeContent.Json(doc, includeHidden), layoutInferred: false, sectionsArePages: false, warnings);

        var raw = new RawContent
        {
            Tables = tables,
            Blocks = blocks,
            Text = markdown.Trim(),
            File = new SourceFileInfo
            {
                Name = FileNameHelper.ExtractSafeFileName(fileInfo),
                Extension = ExtensionOf(ContainerSignature.DetectFile(filePath)),
                Size = fileInfo.Length,
                CreatedAt = fileInfo.CreationTimeUtc,
                ModifiedAt = fileInfo.LastWriteTimeUtc
            },
            Hints = structuralHints,
            Warnings = warnings,
            Images = extractedImages,
            ReaderType = "WordReader"
        };
        EmptyExtraction.NoteImageOnly(raw);
        return raw;
    }

    private static RawContent ExtractWordContentFromBytes(byte[] bytes, string fileName, ExtractOptions? options, CancellationToken cancellationToken)
    {

        // Same check as the file path — see ExtractWordContent / ExtractPowerPointContent.
        CompoundFileEncryption.ThrowIfEncrypted(bytes, fileName);
        var warnings = new List<string>();
        var structuralHints = new Dictionary<string, object>();
        var extractedImages = new List<ImageInfo>();

        FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectBytes(bytes), Formats, fileName, "Failed to extract Word document");
        using var doc = UndocDocument.ParseBytes(bytes);

        // Convert to Markdown using Undoc native library
        var includeHidden = (options ?? ExtractOptions.Default).IncludeHiddenContent;
        HiddenOfficeContent.Note(doc, includeHidden, structuralHints, warnings);
        var markdown = doc.ToMarkdown(ParserMarkdownOptions.Office(includeHidden));

        // Remove null bytes
        markdown = ImageAltText.CleanMarkdown(TextSanitizer.RemoveNullBytes(markdown));

        // Extract metadata
        if (!string.IsNullOrWhiteSpace(doc.Title))
            structuralHints["document_title"] = doc.Title;
        if (!string.IsNullOrWhiteSpace(doc.Author))
            structuralHints["author"] = doc.Author;

        structuralHints["section_count"] = doc.SectionCount;

        // Extract embedded resources (images)
        var resources = UndocImageResources.Shown(doc, includeHidden);
        foreach (var (resourceId, altText, referenceName) in resources)
        {
            var resourceData = doc.GetResourceData(resourceId);
            if (resourceData != null)
            {
                var imageInfo = new ImageInfo
                {
                    Id = resourceId,
                    MimeType = ImageMimeTypeDetector.Detect(resourceData, resourceId),
                    Data = resourceData,
                    OriginalSize = resourceData.Length,
                    SourceUrl = $"embedded:{resourceId}"
                };
                ImageAltText.Attach(imageInfo, altText);
                UndocImageResources.AttachReference(imageInfo, referenceName);
                extractedImages.Add(imageInfo);
            }
        }

        // Update structural hints
        structuralHints["file_type"] = "word_document";
        structuralHints["character_count"] = markdown.Length;
        structuralHints["word_count"] = CountWords(markdown);
        structuralHints["paragraph_count"] = CountParagraphs(markdown);
        structuralHints["conversion_method"] = "undoc_native";

        if (extractedImages.Count > 0)
        {
            structuralHints["image_count"] = extractedImages.Count;
            structuralHints["has_images"] = true;
        }

        // Detect structural elements
        var hasHeaders = HeaderRegex().IsMatch(markdown);
        var hasTables = MarkdownTables.Contains(markdown);
        var hasLists = ListRegex().IsMatch(markdown);
        var hasLinks = LinkRegex().IsMatch(markdown);

        if (hasHeaders) structuralHints["has_headers"] = true;
        if (hasTables) structuralHints["has_tables"] = true;
        if (hasLists) structuralHints["has_lists"] = true;
        if (hasLinks) structuralHints["has_links"] = true;

        var (tables, blocks) = ParserTableJson.TryReadStructure(
            () => HiddenOfficeContent.Json(doc, includeHidden), layoutInferred: false, sectionsArePages: false, warnings);

        var raw = new RawContent
        {
            Tables = tables,
            Blocks = blocks,
            Text = markdown.Trim(),
            File = new SourceFileInfo
            {
                Name = fileName,
                Extension = ExtensionOf(ContainerSignature.Detect(bytes)),
                Size = bytes.Length,
                CreatedAt = DateTime.UtcNow,
                ModifiedAt = DateTime.UtcNow
            },
            Hints = structuralHints,
            Warnings = warnings,
            Images = extractedImages,
            ReaderType = "WordReader"
        };
        EmptyExtraction.NoteImageOnly(raw);
        return raw;
    }

    private static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        return text.Split([' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static int CountParagraphs(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        // Count paragraphs by splitting on double newlines
        var paragraphs = text.Split(["\n\n", "\r\n\r\n"], StringSplitOptions.RemoveEmptyEntries);
        return Math.Max(1, paragraphs.Length);
    }

    // Generated regex patterns for performance
    [GeneratedRegex(@"^#{1,6}\s", RegexOptions.Multiline)]
    private static partial Regex HeaderRegex();

    [GeneratedRegex(@"^[\*\-\+]\s|^\d+\.\s", RegexOptions.Multiline)]
    private static partial Regex ListRegex();

    [GeneratedRegex(@"\[.+?\]\(.+?\)")]
    private static partial Regex LinkRegex();
}
