using System.Text;
using AwesomeAssertions;
using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FileFlux.Tests.Readers;

public class MarkdownFrontMatterTests
{
    private const string Report = "---\nkind: weekly\ntitle: \"Weekly: 47\"\nperiod_start: 2026-11-16 # Monday\ntags: [ops, 'a, b']\nteams:\n  - north\n  - south\nauthor: Kim\nowner:\n  name: x\n---\n\n# Weekly report\n\n- received 7\n";

    private static async Task<RawContent> ReadAsync(string markdown)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
        return await new MarkdownDocumentReader().ExtractAsync(stream, "doc.md", cancellationToken: TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task FrontMatter_IsNotInTheText_AndIsKeptAsWritten(string newLine)
    {
        var raw = await ReadAsync(Report.ReplaceLineEndings(newLine));

        raw.Text.Should().Contain("Weekly report").And.Contain("received 7");
        raw.Text.Should().NotContain("kind").And.NotContain("---").And.NotContain("HEADING_START:H2");
        raw.Hints["front_matter"].Should().BeOfType<string>().Which.Should().StartWith("kind: weekly\n").And.EndWith("  name: x");
    }

    [Fact]
    public async Task Keys_ReachTheMetadataOfTheRefinedDocumentAndItsChunks()
    {
        var path = Path.Combine(Path.GetTempPath(), $"front-matter-{Guid.NewGuid():N}.md");
        await File.WriteAllTextAsync(path, Report, TestContext.Current.CancellationToken);
        try
        {
            var services = new ServiceCollection();
            services.AddFileFlux(ServiceLifetime.Singleton);
            await using var provider = services.BuildServiceProvider();
            await using var processor = provider.GetRequiredService<IDocumentProcessorFactory>().Create(path);
            await processor.RefineAsync(null, TestContext.Current.CancellationToken);
            await processor.ChunkAsync(null, TestContext.Current.CancellationToken);

            processor.Result.Refined!.Text.Should().NotContain("kind: weekly");
            processor.Result.Refined.Sections.Should().ContainSingle().Which.Title.Should().Be("Weekly report");
            foreach (var metadata in new[] { processor.Result.Refined.Metadata, processor.Result.Chunks![0].Metadata })
            {
                metadata.Title.Should().Be("Weekly: 47");
                metadata.Author.Should().Be("Kim");
                metadata.CustomProperties["kind"].Should().Be("weekly");
                metadata.CustomProperties["period_start"].Should().Be("2026-11-16");
                metadata.CustomProperties["tags"].Should().BeOfType<string[]>().Which.Should().Equal("ops", "a, b");
                metadata.CustomProperties["teams"].Should().BeOfType<string[]>().Which.Should().Equal("north", "south");
                metadata.CustomProperties.Should().NotContainKey("owner", "a nested mapping stays in the raw block");
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("---\n\nNote: a rule, then prose.\n\n---\n\nMore.", "Note: a rule")]
    [InlineData("---\nPlain prose after a rule.\n---\n\nMore.", "Plain prose")]
    [InlineData("---\nkey: value\n\nno closing line", "key: value")]
    [InlineData("Intro.\n\n---\nkey: value\n---\n", "key: value")]
    public async Task ABlockThatIsNotFrontMatter_StaysInTheText(string markdown, string kept)
    {
        var raw = await ReadAsync(markdown);

        raw.Text.Should().Contain(kept);
        raw.Hints.Should().NotContainKey("front_matter");
    }

    [Fact]
    public async Task AFileOfFrontMatterOnly_KeepsItAsItsText()
    {
        var raw = await ReadAsync("---\nkind: weekly\nstate: open\n---\n");

        raw.Text.Should().Contain("kind: weekly").And.Contain("state: open").And.NotContain("HEADING_START");
    }

    [Theory]
    [InlineData("a: 'it''s'", "it's")]
    [InlineData("a: \"x # y\" # note", "x # y")]
    [InlineData("a: >\n  one\n  two", "one two")]
    [InlineData("a: |\n  one\n  two", "one\ntwo")]
    [InlineData("a: http://host/#frag", "http://host/#frag")]
    public void Values_AreReadAsYamlWritesThem(string yaml, string expected) =>
        FrontMatter.Parse(yaml).Should().ContainSingle().Which.Value.Should().Be(expected);

    [Theory]
    [InlineData("a:")]
    [InlineData("a: # note")]
    [InlineData("a: { b: c }")]
    public void AKeyWithoutATextValue_IsLeftOut(string yaml) => FrontMatter.Parse(yaml).Should().BeEmpty();
}
