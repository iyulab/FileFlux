using FileFlux.Core;
using FileFlux.Infrastructure;

namespace FileFlux.Tests.Pipeline;

/// <summary>
/// <see cref="ChunkingOptions.MaxChunkSize"/> holds for every strategy, also for a text with few places to cut at (a list, a
/// log): such a text came out in chunks twenty times the maximum, which an embedding model cuts off without a word.
/// </summary>
public sealed class ChunkSizeLimitTests
{
    private const int Max = 256;

    private static readonly string[] Entries = [.. Enumerable.Range(1, 600).Select(i => $"Panel {i} ; painted oak for the north chapel , {1900 + (i % 90)}")];

    private static async Task<IReadOnlyList<DocumentChunk>> ChunkAsync(RawContent raw, string strategy, bool balancing = true)
    {
        await using var processor = DocumentProcessorFactoryBuilder.CreateDefault().Build().Create(raw);
        await processor.ChunkAsync(
            new ChunkingOptions { Strategy = strategy, MaxChunkSize = Max, OverlapSize = 32, MinChunkSize = 32, EnableChunkBalancing = balancing },
            TestContext.Current.CancellationToken);
        return processor.Result.Chunks!;
    }

    private static RawContent Raw(string text) => new() { Text = text, File = new SourceFileInfo { Name = "stored.md", Extension = ".md" } };

    [Theory]
    [InlineData(nameof(ChunkingStrategies.Auto))]
    [InlineData(nameof(ChunkingStrategies.Sentence))]
    [InlineData(nameof(ChunkingStrategies.Paragraph))]
    [InlineData(nameof(ChunkingStrategies.Hierarchical))]
    [InlineData(nameof(ChunkingStrategies.Token))]
    public async Task A_list_without_sentence_ends_is_held_to_the_maximum(string strategy)
    {
        var chunks = await ChunkAsync(Raw(string.Join('\n', Entries)), strategy);

        Assert.All(chunks, c => Assert.True(c.Tokens <= Max, $"{c.Tokens} tokens"));
        Assert.Equal(Enumerable.Range(0, chunks.Count), chunks.Select(c => c.ChunkIndex));

        // Nothing is lost: every entry is in the chunks, whole or across two of them
        var joined = Dense(string.Concat(chunks.Select(c => c.Content)));
        Assert.All(Entries, e => Assert.Contains(Dense(e)[..^6], joined, StringComparison.Ordinal));

        static string Dense(string s) => string.Concat(s.Where(c => !char.IsWhiteSpace(c)));
    }

    [Fact]
    public async Task A_code_block_over_the_maximum_comes_out_once()
    {
        var steps = Enumerable.Range(0, 60).Select(i => $"    Run({i});   // step {i} of the build").ToArray();
        var prose = string.Concat(Enumerable.Repeat("The build runs every step in order. ", 6)).Trim();
        var text = $"{prose}\n\n```csharp\n{string.Join('\n', steps)}\n```\n\n{prose}";

        var chunks = await ChunkAsync(Raw(text), ChunkingStrategies.Auto);

        // The overlap (32 tokens) may repeat a few lines at a cut, not the block
        var written = steps.Select(step => chunks.Sum(c => c.Content.Split(step.Trim()).Length - 1)).ToArray();
        Assert.All(written, count => Assert.InRange(count, 1, 2));
        Assert.True(written.Count(count => count == 2) <= 4 * chunks.Count, $"{written.Count(count => count == 2)} lines twice in {chunks.Count} chunks");
        Assert.All(chunks, c => Assert.DoesNotMatch(@"^\s*(`{1,3}\s*(\n|$)|-->|CODE_END)", c.Content));
    }

    [Fact]
    public async Task Without_balancing_the_strategys_own_chunks_are_kept()
    {
        var chunks = await ChunkAsync(Raw(string.Join('\n', Entries)), ChunkingStrategies.Sentence, balancing: false);

        Assert.Contains(chunks, c => c.Tokens > Max);
    }

    [Fact]
    public async Task A_piece_knows_its_own_page_and_place()
    {
        var pages = Entries.Chunk(200).Select(lines => string.Join('\n', lines) + "\n").ToArray();
        var text = string.Concat(pages);
        var spans = new List<SourceSpan>();
        for (int i = 0, start = 0; i < pages.Length; start += pages[i++].Length)
            spans.Add(new SourceSpan(start, start + pages[i].Length) { Page = i + 1 });

        var raw = Raw(text);
        raw = new RawContent { Text = text, Spans = spans, File = raw.File };
        var chunks = await ChunkAsync(raw, ChunkingStrategies.Sentence);

        foreach (var chunk in chunks)
        {
            var numbers = chunk.Content.Split('\n').Where(l => l.StartsWith("Panel ", StringComparison.Ordinal) && l.Contains(';', StringComparison.Ordinal))
                .Select(l => int.Parse(l.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture)).ToList();
            if (numbers.Count == 0)
                continue;

            Assert.Equal(((numbers[0] - 1) / 200) + 1, chunk.Location.StartPage);
            Assert.Equal(((numbers[^1] - 1) / 200) + 1, chunk.Location.EndPage);
        }
    }

    [Fact]
    public async Task A_table_row_is_not_cut()
    {
        var cell = string.Join(' ', Enumerable.Range(1, 600).Select(i => $"value{i}"));
        var chunks = await ChunkAsync(Raw($"# Report\n\n| Name | Values |\n|---|---|\n| first | {cell} |\n| second | short |\n"), ChunkingStrategies.Sentence);

        Assert.Contains(chunks, c => c.Content.Contains("| first | value1 ", StringComparison.Ordinal) && c.Content.Contains("value600 |", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_document_that_is_one_table_has_no_empty_chunk(bool balancing)
    {
        await using var processor = DocumentProcessorFactoryBuilder.CreateDefault().Build().Create("| a | b |\n|---|---|\n| 1 | 2 |\n"u8.ToArray(), ".md");
        await processor.ChunkAsync(new ChunkingOptions { EnableChunkBalancing = balancing }, TestContext.Current.CancellationToken);

        var chunk = Assert.Single(processor.Result.Chunks!);
        Assert.Contains("| 1 | 2 |", chunk.Content, StringComparison.Ordinal);
        Assert.Equal(0, chunk.ChunkIndex);
    }
}
