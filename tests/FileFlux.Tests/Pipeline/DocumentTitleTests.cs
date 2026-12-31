using AwesomeAssertions;
using FileFlux.Core;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FileFlux.Tests.Pipeline;

/// <summary>
/// <see cref="DocumentMetadata.Title"/> is what the document calls itself, on the refined document and on its chunks.
/// A folder of files named by number is searched by title, and the file name is there already.
/// </summary>
public class DocumentTitleTests
{
    [Theory]
    [InlineData("md", "# Aspirin 100 mg\n\n## Use\n\nFor pain.\n\n## Storage\n\nKeep dry.\n", "Aspirin 100 mg")]
    [InlineData("md", "---\ntitle: From front matter\n---\n\n# Heading\n\nText.\n", "From front matter")]
    [InlineData("html", "<html><head><title>Page title</title></head><body><h1>Heading</h1><p>Text.</p></body></html>", "Page title")]
    [InlineData("md", "# Chapter 1\n\nText.\n\n# Chapter 2\n\nText.\n", null)]
    [InlineData("md", "Intro.\n\n## Part\n\nText.\n", null)]
    [InlineData("md", "Intro.\n\n```sh\n# a comment in code\nls\n```\n\nText.\n", null)]
    [InlineData("txt", "1. Purpose\n\nThis plan says why.\n\nMore text about the purpose.\n", null)]
    public async Task Title_IsTheDocumentsOwn_OrNull(string extension, string content, string? expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var path = Path.Combine(Path.GetTempPath(), $"197400559-{Guid.NewGuid():N}.{extension}");
        await File.WriteAllTextAsync(path, content, ct);
        try
        {
            var services = new ServiceCollection();
            services.AddFileFlux(ServiceLifetime.Singleton);
            await using var provider = services.BuildServiceProvider();
            await using var processor = provider.GetRequiredService<IDocumentProcessorFactory>().Create(path);
            await processor.RefineAsync(null, ct);
            await processor.ChunkAsync(null, ct);

            processor.Result.Refined!.Metadata.Title.Should().Be(expected);
            var chunk = processor.Result.Chunks![0];
            chunk.Metadata.Title.Should().Be(expected);
            chunk.Metadata.FileName.Should().Be(Path.GetFileName(path));
            chunk.SourceInfo.Title.Should().Be(expected ?? Path.GetFileName(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
