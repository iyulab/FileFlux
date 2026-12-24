using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using FileFlux.Core;
using FileFlux.Domain;
using System.Globalization;

namespace FileFlux.Infrastructure.Services;

/// <summary>
/// Image processing service for extracting and analyzing images from document content
/// </summary>
public class ImageProcessor
{
    private readonly OutputOptions _options;
    private readonly bool _verbose;

    public ImageProcessor(OutputOptions options)
    {
        _options = options;
        _verbose = options.Verbose;
    }

    /// <summary>
    /// Process pre-extracted images from RawContent.Images (e.g., HTML embedded images)
    /// </summary>
    public async Task<ImageProcessingResult> ProcessPreExtractedImagesAsync(
        string content,
        IReadOnlyList<ImageInfo> preExtractedImages,
        string imagesDirectory,
        IImageToTextService? imageToTextService,
        CancellationToken cancellationToken = default)
    {
        var result = content;
        var processedImages = new List<ProcessedImage>();
        var skippedCount = 0;
        var savedIndex = 0;

        if (_verbose)
        {
            Trace.TraceInformation($"[Verbose] Processing {preExtractedImages.Count} pre-extracted images, filters: minSize={_options.MinImageSize}bytes, minDimension={_options.MinImageDimension}px");
        }

        foreach (var imageInfo in preExtractedImages)
        {
            // Skip images without binary data (external URLs)
            if (imageInfo.Data == null || imageInfo.Data.Length == 0)
            {
                skippedCount++;
                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Skipped {imageInfo.Id}: no binary data (external URL)");
                }
                // Remove placeholder for external images without data
                result = result.Replace($"![{imageInfo.Caption}](embedded:{imageInfo.Id})", $"[External image: {imageInfo.Caption ?? imageInfo.Id}]");
                result = result.Replace($"![](embedded:{imageInfo.Id})", $"[External image: {imageInfo.Id}]");
                continue;
            }

            // Check file size
            if (imageInfo.Data.Length < _options.MinImageSize)
            {
                skippedCount++;
                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Skipped {imageInfo.Id}: size={imageInfo.Data.Length}bytes < {_options.MinImageSize}bytes");
                }
                // Remove placeholder from content
                result = result.Replace($"![{imageInfo.Caption}](embedded:{imageInfo.Id})", "");
                result = result.Replace($"![]( embedded:{imageInfo.Id})", "");
                continue;
            }

            // Check dimensions - detect actual format from magic bytes
            var mimeFormat = GetFormatFromMimeType(imageInfo.MimeType);
            var detectedFormat = DetectImageFormat(imageInfo.Data);
            var format = detectedFormat ?? mimeFormat;
            var dimensions = GetImageDimensions(imageInfo.Data, format);
            if (_verbose)
            {
                Trace.TraceInformation($"[Verbose] {imageInfo.Id}: mimeFormat={mimeFormat}, detectedFormat={detectedFormat ?? "unknown"}, size={imageInfo.Data.Length}bytes, dimensions={dimensions.Width}x{dimensions.Height}");
            }
            if (IsSmallerThanMinimum(dimensions))
            {
                skippedCount++;
                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Skipped {imageInfo.Id}: dimensions={dimensions.Width}x{dimensions.Height} < {_options.MinImageDimension}px");
                }
                result = result.Replace($"![{imageInfo.Caption}](embedded:{imageInfo.Id})", "");
                result = result.Replace($"![](embedded:{imageInfo.Id})", "");
                continue;
            }

            savedIndex++;
            var fileName = $"image_{savedIndex}.{format}";
            var filePath = Path.Combine(imagesDirectory, fileName);

            try
            {
                // Create directory on first image
                if (!Directory.Exists(imagesDirectory))
                {
                    Directory.CreateDirectory(imagesDirectory);
                }

                await File.WriteAllBytesAsync(filePath, imageInfo.Data, cancellationToken).ConfigureAwait(false);

                var processedImage = new ProcessedImage
                {
                    FileName = fileName,
                    FileSize = imageInfo.Data.Length,
                    Width = dimensions.Width,
                    Height = dimensions.Height
                };

                // AI image-to-text if enabled
                if (imageToTextService != null && _options.EnableAI)
                {
                    try
                    {
                        if (_verbose)
                        {
                            Trace.TraceInformation($"[Verbose] Analyzing image {savedIndex} with AI...");
                        }
                        var aiResult = await imageToTextService.ExtractTextAsync(
                            imageInfo.Data, new ImageToTextOptions { Purpose = ImageToTextPurpose.EmbeddedImage }, cancellationToken).ConfigureAwait(false);
                        ImageToTextCancellation.ThrowIfCancelledBehindError(aiResult, cancellationToken);
                        processedImage.AIDescription = aiResult.ExtractedText;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                    {
                        if (_verbose)
                        {
                            Trace.TraceInformation($"[Verbose] AI analysis failed: {ex.Message}");
                        }
                        processedImage.AIError = ex.Message;
                    }
                }

                processedImages.Add(processedImage);

                // Build replacement text
                var relativePath = $"./images/{fileName}";
                var replacement = BuildImageReplacement(processedImage, relativePath, imageInfo.Caption ?? "", savedIndex);

                // Replace embedded placeholder with actual file path
                result = result.Replace($"![{imageInfo.Caption}](embedded:{imageInfo.Id})", replacement);
                result = result.Replace($"![](embedded:{imageInfo.Id})", replacement);

                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Extracted: {fileName} ({dimensions.Width}x{dimensions.Height}, {imageInfo.Data.Length} bytes)");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                result = result.Replace($"![{imageInfo.Caption}](embedded:{imageInfo.Id})", $"[Image {savedIndex}: {ex.Message}]");
            }
        }

        if (_verbose && skippedCount > 0)
        {
            Trace.TraceInformation($"[Verbose] Skipped {skippedCount} small images (icons/decorations)");
        }

        return new ImageProcessingResult
        {
            ProcessedContent = result,
            Images = processedImages,
            SkippedCount = skippedCount
        };
    }

    /// <summary>
    /// A size that could not be read (0x0: a format whose header is not parsed here) is not a small size.
    /// </summary>
    private bool IsSmallerThanMinimum((int Width, int Height) dimensions) =>
        dimensions is { Width: > 0, Height: > 0 } &&
        (dimensions.Width < _options.MinImageDimension || dimensions.Height < _options.MinImageDimension);

    private static string GetFormatFromMimeType(string? mimeType)
    {
        return mimeType?.ToLowerInvariant() switch
        {
            "image/png" => "png",
            "image/jpeg" => "jpg",
            "image/jpg" => "jpg",
            "image/gif" => "gif",
            "image/webp" => "webp",
            "image/bmp" => "bmp",
            "image/svg+xml" => "svg",
            "image/tiff" => "tiff",
            "image/emf" => "emf",
            "image/wmf" => "wmf",
            "image/vnd.ms-photo" => "wdp",
            "image/jp2" => "jp2",
            "image/j2c" => "j2c",
            null or "" => "png",
            // Named for what is known: an unidentified image written as .png opens as a damaged file.
            _ => "bin"
        };
    }

    /// <summary>
    /// Process images in content - extract to files and optionally analyze with AI
    /// </summary>
    public async Task<ImageProcessingResult> ProcessImagesAsync(
        string content,
        string imagesDirectory,
        IImageToTextService? imageToTextService,
        CancellationToken cancellationToken = default)
    {
        var pattern = @"!?\[([^\]]*)\]\(data:image/(\w+);base64,((?>[A-Za-z0-9+/\s]+)=*)\)";
        var regex = new Regex(pattern, RegexOptions.Compiled);

        var result = content;
        var matches = regex.Matches(content);
        var processedImages = new List<ProcessedImage>();
        var skippedCount = 0;
        var imageIndex = 0;

        if (_verbose)
        {
            Trace.TraceInformation($"[Verbose] Found {matches.Count} images, filters: minSize={_options.MinImageSize}bytes, minDimension={_options.MinImageDimension}px");
        }

        var dirName = Path.GetFileName(imagesDirectory);

        foreach (Match match in matches)
        {
            var altText = match.Groups[1].Value;
            var imageFormat = match.Groups[2].Value.ToLowerInvariant();
            var base64Data = match.Groups[3].Value;

            var cleanBase64 = Regex.Replace(base64Data, @"\s", "");
            var imageBytes = Convert.FromBase64String(cleanBase64);

            // Check file size
            if (imageBytes.Length < _options.MinImageSize)
            {
                skippedCount++;
                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Skipped: size={imageBytes.Length}bytes < {_options.MinImageSize}bytes");
                }
                result = result.Replace(match.Value, "");
                continue;
            }

            // Check dimensions
            var dimensions = GetImageDimensions(imageBytes, imageFormat);
            if (IsSmallerThanMinimum(dimensions))
            {
                skippedCount++;
                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Skipped: dimensions={dimensions.Width}x{dimensions.Height} < {_options.MinImageDimension}px");
                }
                result = result.Replace(match.Value, "");
                continue;
            }

            imageIndex++;
            var fileName = $"image_{imageIndex}.{imageFormat}";
            var filePath = Path.Combine(imagesDirectory, fileName);

            try
            {
                // Create directory on first image
                if (!Directory.Exists(imagesDirectory))
                {
                    Directory.CreateDirectory(imagesDirectory);
                }

                await File.WriteAllBytesAsync(filePath, imageBytes, cancellationToken).ConfigureAwait(false);

                var processedImage = new ProcessedImage
                {
                    FileName = fileName,
                    FileSize = imageBytes.Length,
                    Width = dimensions.Width,
                    Height = dimensions.Height
                };

                // AI image-to-text if enabled
                if (imageToTextService != null && _options.EnableAI)
                {
                    try
                    {
                        if (_verbose)
                        {
                            Trace.TraceInformation($"[Verbose] Analyzing image {imageIndex} with AI...");
                        }
                        var aiResult = await imageToTextService.ExtractTextAsync(
                            imageBytes, new ImageToTextOptions { Purpose = ImageToTextPurpose.EmbeddedImage }, cancellationToken).ConfigureAwait(false);
                        ImageToTextCancellation.ThrowIfCancelledBehindError(aiResult, cancellationToken);
                        processedImage.AIDescription = aiResult.ExtractedText;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                    {
                        if (_verbose)
                        {
                            Trace.TraceInformation($"[Verbose] AI analysis failed: {ex.Message}");
                        }
                        processedImage.AIError = ex.Message;
                    }
                }

                processedImages.Add(processedImage);

                // Build replacement text
                var relativePath = $"./images/{fileName}";
                var replacement = BuildImageReplacement(processedImage, relativePath, altText, imageIndex);
                result = result.Replace(match.Value, replacement);

                if (_verbose)
                {
                    Trace.TraceInformation($"[Verbose] Extracted: {fileName} ({dimensions.Width}x{dimensions.Height}, {imageBytes.Length} bytes)");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                result = result.Replace(match.Value, $"[Image {imageIndex}: {ex.Message}]");
            }
        }

        if (_verbose && skippedCount > 0)
        {
            Trace.TraceInformation($"[Verbose] Skipped {skippedCount} small images (icons/decorations)");
        }

        return new ImageProcessingResult
        {
            ProcessedContent = result,
            Images = processedImages,
            SkippedCount = skippedCount
        };
    }

    /// <summary>
    /// Remove all base64 images from content (for non-extraction mode)
    /// </summary>
    public static string RemoveBase64Images(string content)
    {
        var pattern = @"!?\[([^\]]*)\]\(data:image/\w+;base64,(?>[A-Za-z0-9+/\s]+)=*\)";
        var regex = new Regex(pattern, RegexOptions.Compiled);
        return regex.Replace(content, "");
    }

    private static string BuildImageReplacement(ProcessedImage image, string relativePath, string altText, int index)
    {
        var sb = new StringBuilder();

        // Image reference with descriptive alt text
        var displayAlt = string.IsNullOrEmpty(altText) ? $"Image {index}" : altText;
        sb.AppendLine(CultureInfo.InvariantCulture, $"![{displayAlt}]({relativePath})");

        // AI description if available
        if (!string.IsNullOrEmpty(image.AIDescription))
        {
            sb.AppendLine();
            sb.AppendLine(CultureInfo.InvariantCulture, $"> **AI Analysis**: {image.AIDescription}");
        }
        else
        {
            // Fallback: provide basic image metadata as caption
            var size = image.Width > 0 ? $"{image.Width}x{image.Height}px, " : string.Empty;
            sb.AppendLine();
            sb.AppendLine(CultureInfo.InvariantCulture, $"> *Image {index}: {size}{FormatFileSize(image.FileSize)}*");
        }

        return sb.ToString();
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }

    private static (int Width, int Height) GetImageDimensions(byte[] imageBytes, string format)
    {
        try
        {
            // First, detect actual format from magic bytes (more reliable than MIME type)
            var detectedFormat = DetectImageFormat(imageBytes);
            var formatToUse = detectedFormat ?? format.ToLowerInvariant();

            return formatToUse switch
            {
                "png" => GetPngDimensions(imageBytes),
                "jpg" or "jpeg" => GetJpegDimensions(imageBytes),
                "gif" => GetGifDimensions(imageBytes),
                "bmp" => GetBmpDimensions(imageBytes),
                "webp" => GetWebpDimensions(imageBytes),
                _ => (0, 0)
            };
        }
        catch
        {
            return (0, 0);
        }
    }

    /// <summary>
    /// Detect image format from magic bytes
    /// </summary>
    private static string? DetectImageFormat(byte[] data)
    {
        if (data.Length < 8) return null;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
            data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
            return "png";

        // JPEG: FF D8 FF
        if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return "jpeg";

        // GIF: GIF87a or GIF89a
        if (data[0] == 'G' && data[1] == 'I' && data[2] == 'F' && data[3] == '8')
            return "gif";

        // BMP: BM
        if (data[0] == 'B' && data[1] == 'M')
            return "bmp";

        // WebP: RIFF....WEBP
        if (data.Length >= 12 &&
            data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' &&
            data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
            return "webp";

        return null;
    }

    private static (int Width, int Height) GetPngDimensions(byte[] data)
    {
        // PNG header: 8 bytes signature + IHDR chunk
        // IHDR: 4 bytes length + 4 bytes "IHDR" + 4 bytes width + 4 bytes height
        if (data.Length < 24) return (0, 0);

        // Verify PNG signature
        if (data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47)
            return (0, 0);

        var width = (data[16] << 24) | (data[17] << 16) | (data[18] << 8) | data[19];
        var height = (data[20] << 24) | (data[21] << 16) | (data[22] << 8) | data[23];

        // Sanity check for valid dimensions
        if (width <= 0 || width > 65535 || height <= 0 || height > 65535)
            return (0, 0);

        return (width, height);
    }

    private static (int Width, int Height) GetJpegDimensions(byte[] data)
    {
        if (data.Length < 2) return (0, 0);

        var i = 2;
        while (i < data.Length - 1)
        {
            if (data[i] != 0xFF) break;

            var marker = data[i + 1];
            if (marker == 0xC0 || marker == 0xC1 || marker == 0xC2)
            {
                if (i + 9 >= data.Length) return (0, 0);
                var height = (data[i + 5] << 8) | data[i + 6];
                var width = (data[i + 7] << 8) | data[i + 8];
                return (width, height);
            }

            if (i + 3 >= data.Length) break;
            var segmentLength = (data[i + 2] << 8) | data[i + 3];
            i += 2 + segmentLength;
        }
        return (0, 0);
    }

    private static (int Width, int Height) GetGifDimensions(byte[] data)
    {
        if (data.Length < 10) return (0, 0);
        var width = data[6] | (data[7] << 8);
        var height = data[8] | (data[9] << 8);
        return (width, height);
    }

    private static (int Width, int Height) GetBmpDimensions(byte[] data)
    {
        if (data.Length < 26) return (0, 0);
        var width = data[18] | (data[19] << 8) | (data[20] << 16) | (data[21] << 24);
        var height = data[22] | (data[23] << 8) | (data[24] << 16) | (data[25] << 24);
        return (width, Math.Abs(height));
    }

    private static (int Width, int Height) GetWebpDimensions(byte[] data)
    {
        if (data.Length < 30) return (0, 0);
        if (data[12] == 'V' && data[13] == 'P' && data[14] == '8' && data[15] == ' ')
        {
            var width = ((data[26] | (data[27] << 8)) & 0x3FFF);
            var height = ((data[28] | (data[29] << 8)) & 0x3FFF);
            return (width, height);
        }
        return (0, 0);
    }
}

/// <summary>
/// Result of image processing
/// </summary>
public class ImageProcessingResult
{
    public string ProcessedContent { get; set; } = string.Empty;
    public List<ProcessedImage> Images { get; set; } = new();
    public int SkippedCount { get; set; }
}
