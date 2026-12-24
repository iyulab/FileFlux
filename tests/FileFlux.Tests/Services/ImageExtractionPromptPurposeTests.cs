using FileFlux.Core;
using Xunit;

namespace FileFlux.Tests.Services;

public class ImageExtractionPromptPurposeTests
{
    [Fact]
    public void OnlyAPageRender_AsksForAWholeTranscription()
    {
        Assert.Contains("whole page", ImageExtractionPromptBuilder.BuildPrompt(new ImageToTextOptions { Purpose = ImageToTextPurpose.PageRender }), StringComparison.Ordinal);
        Assert.Equal(
            ImageExtractionPromptBuilder.BuildPrompt(new ImageToTextOptions()),
            ImageExtractionPromptBuilder.BuildPrompt(new ImageToTextOptions { Purpose = ImageToTextPurpose.EmbeddedImage }));
    }
}
