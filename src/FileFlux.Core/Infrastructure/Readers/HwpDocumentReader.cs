using System.Text.RegularExpressions;
using FileFlux.Core;
using Unhwp;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// HWP/HWPX document reader using Unhwp (Rust FFI).
/// High-performance native library for Korean word processor document extraction.
/// </summary>
public sealed partial class HwpDocumentReader : IDocumentReader
{
    /// <summary>
    /// <see cref="EmptyExtraction.HintKey"/> value: an HWP 5.0 distribution document (배포용 문서). Its body is encrypted and
    /// was not read, so <see cref="RawContent.Text"/> is empty.
    /// </summary>
    public const string DistributionDocument = "distribution_document";

    /// <summary>
    /// The <see cref="RawContent.Hints"/> key that holds the notice a distribution document carries in place of its body.
    /// </summary>
    public const string DistributionNoticeKey = "distribution_notice";

    public string ReaderType => "HwpReader";

    public IEnumerable<string> SupportedExtensions => [".hwp", ".hwpx"];

    /// <summary>
    /// The HWP generation actually parsed: the content's when it is recognised (a misnamed file reaches this reader
    /// by content), the name's otherwise.
    /// </summary>
    private static string HwpExtension(string? detected, string name)
        => detected is ".hwp" or ".hwpx" ? detected : Path.GetExtension(name).ToLowerInvariant();

    public bool CanRead(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return false;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension is ".hwp" or ".hwpx";
    }

    // ========================================
    // Stage 0: Read (Document Structure)
    // ========================================

    public async Task<ReadResult> ReadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"HWP document not found: {filePath}");

        if (!FormatSignature.Accepts(SupportedExtensions, filePath, () => FormatSignature.DetectFile(filePath)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(filePath)}", nameof(filePath));

        var startTime = DateTime.UtcNow;
        var fileInfo = new FileInfo(filePath);
        var extension = HwpExtension(FormatSignature.DetectFile(filePath), filePath);

        try
        {
            var result = new ReadResult
            {
                File = new SourceFileInfo
                {
                    Name = FileNameHelper.ExtractSafeFileName(fileInfo),
                    Extension = extension,
                    Size = fileInfo.Length,
                    CreatedAt = fileInfo.CreationTimeUtc,
                    ModifiedAt = fileInfo.LastWriteTimeUtc
                },
                ReaderType = ReaderType
            };

            result.DocumentProps["hwp_format"] = extension == ".hwpx" ? "HWPX" : "HWP5";
            result.DocumentProps["file_type"] = "hwp_document";

            using var doc = UnhwpDocument.ParseFile(filePath);
            result.DocumentProps["section_count"] = doc.SectionCount;
            result.DocumentProps["resource_count"] = doc.ResourceCount;

            // HWP documents are treated as single logical page
            result.Pages.Add(new PageInfo
            {
                Number = 1,
                HasContent = fileInfo.Length > 0,
                Props =
                {
                    ["file_type"] = "hwp_document",
                    ["format"] = extension == ".hwpx" ? "HWPX" : "HWP5"
                }
            });

            result.Duration = DateTime.UtcNow - startTime;
            return await Task.FromResult(result).ConfigureAwait(false);
        }
        catch (UnhwpException ex)
        {
            throw new DocumentProcessingException(filePath, $"Failed to read HWP document: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(filePath, $"Failed to read HWP document: {ex.Message}", ex);
        }
    }

    public async Task<ReadResult> ReadAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!FormatSignature.Accepts(SupportedExtensions, fileName, () => FormatSignature.DetectStream(stream)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(fileName)}", nameof(fileName));

        var startTime = DateTime.UtcNow;

        try
        {
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
            var bytes = memoryStream.ToArray();
            var extension = HwpExtension(FormatSignature.DetectBytes(bytes), fileName);

            var result = new ReadResult
            {
                File = new SourceFileInfo
                {
                    Name = fileName,
                    Extension = extension,
                    Size = bytes.Length,
                    CreatedAt = DateTime.UtcNow,
                    ModifiedAt = DateTime.UtcNow
                },
                ReaderType = ReaderType
            };

            result.DocumentProps["hwp_format"] = extension == ".hwpx" ? "HWPX" : "HWP5";
            result.DocumentProps["file_type"] = "hwp_document";

            using var doc = UnhwpDocument.ParseBytes(bytes);
            result.DocumentProps["section_count"] = doc.SectionCount;
            result.DocumentProps["resource_count"] = doc.ResourceCount;

            result.Pages.Add(new PageInfo
            {
                Number = 1,
                HasContent = bytes.Length > 0,
                Props = { ["file_type"] = "hwp_document" }
            });

            result.Duration = DateTime.UtcNow - startTime;
            return result;
        }
        catch (UnhwpException ex)
        {
            throw new DocumentProcessingException(fileName, $"Failed to read HWP document from stream: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(fileName, $"Failed to read HWP document from stream: {ex.Message}", ex);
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
            throw new FileNotFoundException($"HWP document not found: {filePath}");

        if (!FormatSignature.Accepts(SupportedExtensions, filePath, () => FormatSignature.DetectFile(filePath)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(filePath)}", nameof(filePath));

        try
        {
            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractHwpContent(filePath, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UnhwpException ex)
        {
            throw new DocumentProcessingException(filePath, $"Failed to extract HWP document: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(filePath, $"Failed to extract HWP document: {ex.Message}", ex);
        }
    }

    public async Task<RawContent> ExtractAsync(Stream stream, string fileName, ExtractOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!FormatSignature.Accepts(SupportedExtensions, fileName, () => FormatSignature.DetectStream(stream)))
            throw new ArgumentException($"File format not supported: {Path.GetExtension(fileName)}", nameof(fileName));

        try
        {
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
            var bytes = memoryStream.ToArray();

            return ImageExtractionPolicy.Apply(await Task.Run(() => ExtractHwpContentFromBytes(bytes, fileName, cancellationToken), cancellationToken).ConfigureAwait(false), options);
        }
        catch (UnhwpException ex)
        {
            throw new DocumentProcessingException(fileName, $"Failed to extract HWP document from stream: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is not FileFluxException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            throw new DocumentProcessingException(fileName, $"Failed to extract HWP document from stream: {ex.Message}", ex);
        }
    }

    private static RawContent ExtractHwpContent(string filePath, CancellationToken cancellationToken)
    {
        var fileInfo = new FileInfo(filePath);
        using var doc = UnhwpDocument.ParseFile(filePath);

        return BuildContent(doc, new SourceFileInfo
        {
            Name = FileNameHelper.ExtractSafeFileName(fileInfo),
            Extension = HwpExtension(FormatSignature.DetectFile(filePath), filePath),
            Size = fileInfo.Length,
            CreatedAt = fileInfo.CreationTimeUtc,
            ModifiedAt = fileInfo.LastWriteTimeUtc
        });
    }

    private static RawContent ExtractHwpContentFromBytes(byte[] bytes, string fileName, CancellationToken cancellationToken)
    {
        using var doc = UnhwpDocument.ParseBytes(bytes);

        return BuildContent(doc, new SourceFileInfo
        {
            Name = fileName,
            Extension = HwpExtension(FormatSignature.DetectBytes(bytes), fileName),
            Size = bytes.Length,
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        });
    }

    private static RawContent BuildContent(UnhwpDocument doc, SourceFileInfo file)
    {
        var warnings = new List<string>();
        var structuralHints = new Dictionary<string, object>();
        var extractedImages = new List<ImageInfo>();

        var markdown = ImageAltText.CleanMarkdown(TextSanitizer.RemoveNullBytes(doc.ToMarkdown(ParserMarkdownOptions.Hwp()))).Trim();

        structuralHints["hwp_format"] = file.Extension == ".hwpx" ? "HWPX" : "HWP5";
        structuralHints["section_count"] = doc.SectionCount;

        if (doc.IsDistribution)
        {
            // The body is encrypted; what the parser returns is the file's notice that it needs a newer viewer. That is not
            // the document's text, so it does not leave as text.
            structuralHints[EmptyExtraction.HintKey] = DistributionDocument;
            if (markdown.Length > 0)
                structuralHints[DistributionNoticeKey] = markdown;
            warnings.Add(
                "This is an HWP distribution document: its body is encrypted and was not read. The notice the file carries " +
                $"in place of its body is in Hints[\"{DistributionNoticeKey}\"]. [{DistributionDocument}]");
            markdown = string.Empty;
        }

        // Extract embedded resources (images)
        var resourceIds = doc.GetResourceIds();
        foreach (var id in resourceIds)
        {
            var data = doc.GetResourceData(id);
            if (data != null)
            {
                var imageInfo = new ImageInfo
                {
                    Id = id,
                    MimeType = ImageMimeTypeDetector.Detect(data, id),
                    Data = data,
                    OriginalSize = data.Length,
                    SourceUrl = $"embedded:{id}"
                };
                extractedImages.Add(imageInfo);
            }
        }

        structuralHints["file_type"] = "hwp_document";
        structuralHints["character_count"] = markdown.Length;
        structuralHints["word_count"] = CountWords(markdown);
        structuralHints["conversion_method"] = "unhwp_native";

        if (extractedImages.Count > 0)
        {
            structuralHints["image_count"] = extractedImages.Count;
            structuralHints["has_images"] = true;
        }

        // Detect structural elements
        if (HeaderRegex().IsMatch(markdown)) structuralHints["has_headers"] = true;
        if (MarkdownTables.Contains(markdown)) structuralHints["has_tables"] = true;
        if (ListRegex().IsMatch(markdown)) structuralHints["has_lists"] = true;

        // A distribution document's structure is its notice's, so it has none of its own.
        var (tables, blocks) = doc.IsDistribution
            ? ([], [])
            : ParserTableJson.TryReadStructure(
                () => doc.ToJson(compact: true), layoutInferred: false, sectionsArePages: false, warnings);

        var raw = new RawContent
        {
            Tables = tables,
            Blocks = blocks,
            Text = markdown,
            File = file,
            Hints = structuralHints,
            Warnings = warnings,
            Images = extractedImages,
            ReaderType = "HwpReader"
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

    // Generated regex patterns for performance
    [GeneratedRegex(@"^#{1,6}\s", RegexOptions.Multiline)]
    private static partial Regex HeaderRegex();

    [GeneratedRegex(@"^[\*\-\+]\s|^\d+\.\s", RegexOptions.Multiline)]
    private static partial Regex ListRegex();
}
