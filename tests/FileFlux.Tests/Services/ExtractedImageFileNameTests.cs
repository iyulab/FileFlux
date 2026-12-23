using FileFlux.Core;
using FileFlux.Domain;
using FileFlux.Infrastructure;
using FileFlux.Infrastructure.Services;

namespace FileFlux.Tests.Services;

public class ExtractedImageFileNameTests
{
    [Theory]
    [InlineData("image/png", "image_1.png")]
    [InlineData("image/tiff", "image_1.tiff")]
    [InlineData("image/svg+xml", "image_1.svg")]
    [InlineData("image/emf", "image_1.emf")]
    [InlineData("image/wmf", "image_1.wmf")]
    [InlineData("image/vnd.ms-photo", "image_1.wdp")]
    [InlineData("image/jp2", "image_1.jp2")]
    [InlineData("image/j2c", "image_1.j2c")]
    [InlineData("application/octet-stream", "image_1.bin")]
    [InlineData(null, "image_1.png")]
    public async Task AnExtractedImage_IsWrittenWithTheExtensionOfItsFormat(string? mimeType, string expected)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"image-name-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var processor = new ImageProcessor(new OutputOptions { MinImageSize = 0, MinImageDimension = 0 });
            var images = new List<ImageInfo> { new() { Id = "img1", Data = [1, 2, 3, 4], MimeType = mimeType! } };

            var result = await processor.ProcessPreExtractedImagesAsync(
                "![](embedded:img1)", images, directory, null, TestContext.Current.CancellationToken);

            Assert.Equal(expected, Assert.Single(result.Images).FileName);
            Assert.True(File.Exists(Path.Combine(directory, expected)));
            Assert.Contains(expected, result.ProcessedContent);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ADefaultDimensionFilter_KeepsAnImageOfUnknownSize_AndStillDropsASmallOne()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"image-name-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            // A 1x1 PNG header: its size is read, and it is small.
            byte[] smallPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0, 1, 0, 0, 0, 1];
            var processor = new ImageProcessor(new OutputOptions { MinImageSize = 0 });
            var images = new List<ImageInfo>
            {
                new() { Id = "small", Data = smallPng, MimeType = "image/png" },
                new() { Id = "tiff", Data = [0x49, 0x49, 0x2A, 0x00, 8, 0, 0, 0], MimeType = "image/tiff" },
            };

            var result = await processor.ProcessPreExtractedImagesAsync(
                "![](embedded:small) ![](embedded:tiff)", images, directory, null, TestContext.Current.CancellationToken);

            Assert.Equal("image_1.tiff", Assert.Single(result.Images).FileName);
            Assert.Equal(1, result.SkippedCount);
            Assert.DoesNotContain("0x0", result.ProcessedContent);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
