using System.Text;
using FileFlux.Core.Infrastructure.Readers;

namespace FileFlux.Tests.Readers;

/// <summary>
/// The Markdown reader delivers the words of the document: notation the parser gives a meaning of its own (an alphabetic list, a
/// formula, a subscript, an abbreviation) is written as the document wrote it, not renumbered, replaced or dropped.
/// </summary>
public sealed class MarkdownInlineFidelityTests
{
    private static async Task<string> ReadAsync(string markdown)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
        var content = await new MarkdownDocumentReader().ExtractAsync(stream, "document.md", null, TestContext.Current.CancellationToken);
        return content.Text;
    }

    [Theory]
    [InlineData("P. falciparum appears to be streamlined.")]
    [InlineData("A. Smith wrote this.")]
    [InlineData("I. Newton was born in 1642.")]
    [InlineData("It cost $ 14,000 at first. Later it was $ 30,000 in all.")]
    [InlineData("It cost $14,000 at first. Later it was $30,000 in all.")]
    [InlineData("Energy is $E = mc^2$ here, and $$x_1 + y_1$$ there.")]
    [InlineData("The price is 3~5 won, then 4~6 won.")]
    [InlineData("From 10^3 to 10^6 items, H~2~O, ==marked== and ++added++.")]
    [InlineData("Some *slanted*, **strong**, ***both*** and ~~gone~~ words.")]
    [InlineData("It returns List<string>, or <file-name> when <unk> is met.")]
    [InlineData("*[HTML]: Hyper Text\nHTML is good.")]
    public async Task Text_is_delivered_as_written(string markdown)
        => Assert.Equal(markdown, await ReadAsync(markdown));

    [Theory]
    [InlineData("See <https://example.com/a>.", "See https://example.com/a.")]
    [InlineData("AT&amp;T and &lt;b&gt;", "AT&T and <b>")]
    [InlineData("Press <kbd>Ctrl</kbd> and <b>go</b>.", "Press Ctrl and go.")]
    public async Task Markup_gives_the_text_it_stands_for(string markdown, string expected)
        => Assert.Equal(expected, await ReadAsync(markdown));

    [Fact]
    public async Task A_task_list_says_what_is_done()
    {
        var text = await ReadAsync("- [ ] open task\n- [x] done task");

        Assert.Contains("[ ] open task", text, StringComparison.Ordinal);
        Assert.Contains("[x] done task", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_footnote_and_its_reference_share_a_label()
    {
        var text = await ReadAsync("First[^a] and second[^2].\n\n[^a]: The first note.\n[^2]: The second note.");

        Assert.Contains("First[^a] and second[^2].", text, StringComparison.Ordinal);
        Assert.Contains("[^a]: The first note.", text, StringComparison.Ordinal);
        Assert.Contains("[^2]: The second note.", text, StringComparison.Ordinal);
    }
}
