using FileFlux.Core;
using Undoc;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// Microsoft PowerPoint presentation reader (.pptx, and PowerPoint 97-2003 .ppt) using Undoc (Rust FFI).
/// High-performance native library for Office document extraction.
/// </summary>
public class PowerPointDocumentReader : IDocumentReader
{
    public string ReaderType => "PowerPointReader";

    // The OOXML package and its 97-2003 compound-file predecessor; the Office parser reads both.
    private static readonly string[] Formats = [".pptx", ".ppt"];

    public IEnumerable<string> SupportedExtensions => Formats;

    /// <summary>The extension of what was parsed: the container, not the file name.</summary>
    private static string ExtensionOf(OfficeContainer container)
        => container == OfficeContainer.CompoundFile ? ".ppt" : ".pptx";

    public bool CanRead(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return false;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension is ".pptx" or ".ppt";
    }

    // ========================================
    // Stage 0: Read (Document Structure)
    // ========================================

    public async Task<ReadResult> ReadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"PowerPoint document not found: {filePath}");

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

            FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectFile(filePath), Formats, filePath, "Failed to read PowerPoint document");
            using var doc = UndocDocument.ParseFile(filePath);

            if (!string.IsNullOrWhiteSpace(doc.Title))
                result.DocumentProps["title"] = doc.Title;
            if (!string.IsNullOrWhiteSpace(doc.Author))
                result.DocumentProps["author"] = doc.Author;

            result.DocumentProps["slide_count"] = doc.SectionCount;

            // Each section represents a slide
            for (int i = 1; i <= doc.SectionCount; i++)
            {
                result.Pages.Add(new PageInfo
                {
                    Number = i,
                    HasContent = true,
                    Props =
                    {
                        ["slide_number"] = i,
                        ["file_type"] = "powerpoint_slide"
                    }
                });
            }

            result.Duration = DateTime.UtcNow - startTime;
            return await Task.FromResult(result).ConfigureAwait(false);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, filePath, $"Failed to read PowerPoint document: {ex.Message}");
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(filePath, $"Failed to read PowerPoint document: {ex.Message}", ex);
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

            FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectBytes(bytes), Formats, fileName, "Failed to read PowerPoint document");
            using var doc = UndocDocument.ParseBytes(bytes);

            if (!string.IsNullOrWhiteSpace(doc.Title))
                result.DocumentProps["title"] = doc.Title;
            if (!string.IsNullOrWhiteSpace(doc.Author))
                result.DocumentProps["author"] = doc.Author;

            result.DocumentProps["slide_count"] = doc.SectionCount;

            for (int i = 1; i <= doc.SectionCount; i++)
            {
                result.Pages.Add(new PageInfo
                {
                    Number = i,
                    HasContent = true,
                    Props =
                    {
                        ["slide_number"] = i,
                        ["file_type"] = "powerpoint_slide"
                    }
                });
            }

            result.Duration = DateTime.UtcNow - startTime;
            return result;
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, fileName, $"Failed to read PowerPoint document from stream: {ex.Message}");
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(fileName, $"Failed to read PowerPoint document from stream: {ex.Message}", ex);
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
            throw new FileNotFoundException($"PowerPoint document not found: {filePath}");

        if (!FormatSignature.Accepts(SupportedExtensions, filePath, () => FormatSignature.DetectFile(filePath)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(filePath)}", nameof(filePath));

        try
        {
            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractPowerPointContent(filePath, options, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, filePath, ContainerSignature.AnnotateFailure($"Failed to extract PowerPoint document: {ex.Message}", ContainerSignature.DetectFile(filePath), FormatSignature.DetectFile(filePath), OfficeContainer.Zip, OfficeContainer.CompoundFile));
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(
                filePath,
                ContainerSignature.AnnotateFailure($"Failed to extract PowerPoint document: {ex.Message}", ContainerSignature.DetectFile(filePath), FormatSignature.DetectFile(filePath), OfficeContainer.Zip, OfficeContainer.CompoundFile),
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

            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractPowerPointContentFromBytes(bytes, fileName, options, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UndocException ex)
        {
            throw UndocErrorKindFormatting.ToFailure(ex, fileName, ContainerSignature.AnnotateFailure($"Failed to extract PowerPoint document from stream: {ex.Message}", ContainerSignature.Detect(bytes), FormatSignature.DetectBytes(bytes), OfficeContainer.Zip, OfficeContainer.CompoundFile));
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(
                fileName,
                ContainerSignature.AnnotateFailure($"Failed to extract PowerPoint document from stream: {ex.Message}", ContainerSignature.Detect(bytes), FormatSignature.DetectBytes(bytes), OfficeContainer.Zip, OfficeContainer.CompoundFile),
                ex);
        }
    }

    private static RawContent ExtractPowerPointContent(string filePath, ExtractOptions? options, CancellationToken cancellationToken)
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

        FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectFile(filePath), Formats, filePath, "Failed to extract PowerPoint document");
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

        structuralHints["slide_count"] = doc.SectionCount;

        // Extract embedded resources (images)
        var resources = UndocImageResources.Shown(doc, includeHidden);
        var slides = UndocImageResources.SectionsOfResources(doc);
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
                    SourceUrl = $"embedded:{resourceId}",
                    // The slides that show it; empty for media no slide references
                    PageNumbers = slides.TryGetValue(resourceId, out var shownOn) ? shownOn : []
                };
                ImageAltText.Attach(imageInfo, altText);
                UndocImageResources.AttachReference(imageInfo, referenceName);
                extractedImages.Add(imageInfo);
            }
        }

        SlideRenderer.Render(doc, () => SourceFile.OpenRead(filePath), ContainerSignature.DetectFile(filePath) == OfficeContainer.CompoundFile,
            options, extractedImages, warnings, structuralHints, cancellationToken);

        structuralHints["file_type"] = "powerpoint_presentation";
        structuralHints["character_count"] = markdown.Length;
        structuralHints["conversion_method"] = "undoc_native";

        if (extractedImages.Count > 0)
        {
            structuralHints["image_count"] = extractedImages.Count;
            structuralHints["has_images"] = true;
        }

        // PowerPoint often has headers/sections
        structuralHints["has_headers"] = true;

        var (tables, blocks) = ParserTableJson.TryReadStructure(
            () => HiddenOfficeContent.Json(doc, includeHidden), layoutInferred: false, sectionsArePages: true, warnings);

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
            ReaderType = "PowerPointReader"
        };
        EmptyExtraction.NoteImageOnly(raw);
        return raw;
    }

    private static RawContent ExtractPowerPointContentFromBytes(byte[] bytes, string fileName, ExtractOptions? options, CancellationToken cancellationToken)
    {

        // Same check as the file path — see ExtractWordContent / ExtractPowerPointContent.
        CompoundFileEncryption.ThrowIfEncrypted(bytes, fileName);
        var warnings = new List<string>();
        var structuralHints = new Dictionary<string, object>();
        var extractedImages = new List<ImageInfo>();

        FormatSignature.ThrowIfAnotherReadersFormat(FormatSignature.DetectBytes(bytes), Formats, fileName, "Failed to extract PowerPoint document");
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

        structuralHints["slide_count"] = doc.SectionCount;

        // Extract embedded resources (images)
        var resources = UndocImageResources.Shown(doc, includeHidden);
        var slides = UndocImageResources.SectionsOfResources(doc);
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
                    SourceUrl = $"embedded:{resourceId}",
                    // The slides that show it; empty for media no slide references
                    PageNumbers = slides.TryGetValue(resourceId, out var shownOn) ? shownOn : []
                };
                ImageAltText.Attach(imageInfo, altText);
                UndocImageResources.AttachReference(imageInfo, referenceName);
                extractedImages.Add(imageInfo);
            }
        }

        SlideRenderer.Render(doc, () => new MemoryStream(bytes, writable: false), ContainerSignature.Detect(bytes) == OfficeContainer.CompoundFile,
            options, extractedImages, warnings, structuralHints, cancellationToken);

        structuralHints["file_type"] = "powerpoint_presentation";
        structuralHints["character_count"] = markdown.Length;
        structuralHints["conversion_method"] = "undoc_native";

        if (extractedImages.Count > 0)
        {
            structuralHints["image_count"] = extractedImages.Count;
            structuralHints["has_images"] = true;
        }

        structuralHints["has_headers"] = true;

        var (tables, blocks) = ParserTableJson.TryReadStructure(
            () => HiddenOfficeContent.Json(doc, includeHidden), layoutInferred: false, sectionsArePages: true, warnings);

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
            ReaderType = "PowerPointReader"
        };
        EmptyExtraction.NoteImageOnly(raw);
        return raw;
    }

}
