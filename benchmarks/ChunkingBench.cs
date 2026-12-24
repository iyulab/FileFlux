// Which way of cutting a document lets a search find the passage that answers? The same documents, the same questions and the
// same keyword search (BM25); only the chunking changes. Runs on your own documents:
//
//   dotnet run ChunkingBench.cs -- --docs <folder> --questions <file.tsv> [--sizes 256,512,1024] [--strategies Auto,Token]
//
// Each line of the questions file is: document <tab> question <tab> evidence [<tab> more evidence ...]
//   document  the file the evidence is in, relative to --docs (any format FileFlux reads)
//   evidence  a sentence or two copied from the document; only its letters and digits are compared
//
// A question counts as found when every piece of its evidence is whole inside one of the chunks retrieved. Chunks are taken in
// rank order until their text would pass the budget (2,000, 4,000 or 8,000 characters), so a strategy with larger chunks gets
// fewer of them: counting the first five chunks would only reward size.
#:package FileFlux@0.74.0
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true

using System.Globalization;
using System.Text;
using FileFlux;
using FileFlux.Core;
using FileFlux.Infrastructure;

string Arg(string name, string? fallback = null)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback ?? throw new ArgumentException(name + " is required");
}

int[] budgets = [2000, 4000, 8000];
var docs = Arg("--docs");
var sizes = Arg("--sizes", "256,512,1024").Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
var strategies = Arg("--strategies", "Auto,Sentence,Paragraph,Token,Hierarchical").Split(',');
var questions = File.ReadLines(Arg("--questions"))
    .Select(line => line.Split('\t', StringSplitOptions.RemoveEmptyEntries))
    .Where(cells => cells.Length >= 3)
    .Select(cells => (Document: cells[0], Text: cells[1], Evidence: cells[2..].Select(Letters).Where(e => e.Length > 0).ToArray()))
    .ToList();

var factory = DocumentProcessorFactoryBuilder.CreateDefault().Build();

// Evidence that is not in the text FileFlux reads cannot be found by any chunking. Such a question stays in the count, as not found:
// the document said it. A large number here means the evidence was not copied from the document, or that its text is not read.
var texts = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var document in questions.Select(q => q.Document).Distinct(StringComparer.Ordinal))
{
    await using var processor = factory.Create(Path.Combine(docs, document));
    await processor.RefineAsync();
    texts[document] = Letters(processor.Result.Refined?.Text ?? "");
}

var unread = questions.Count(q => !q.Evidence.All(e => texts[q.Document].Contains(e, StringComparison.Ordinal)));
Console.WriteLine($"{texts.Count} documents, {questions.Count} questions ({unread} with evidence that is not in the text FileFlux reads)");
Console.WriteLine();
Console.WriteLine("| Strategy | MaxChunkSize | Chunks | Median characters | " + string.Join(" | ", budgets.Select(b => $"Found in {b:N0} characters")) + " |");
Console.WriteLine("|---|---|---|---|" + string.Concat(budgets.Select(_ => "---|")));

foreach (var strategy in strategies)
{
    foreach (var size in sizes)
    {
        var chunks = new List<(string Document, string Text, string Letters)>();
        foreach (var document in texts.Keys)
        {
            await using var processor = factory.Create(Path.Combine(docs, document));
            await processor.ProcessAsync(new ProcessingOptions
            {
                Chunking = new ChunkingOptions { Strategy = strategy, MaxChunkSize = size, OverlapSize = size / 8, MinChunkSize = Math.Min(200, size / 4) },
            });
            chunks.AddRange(processor.Result.Select(c => (document, c.Content, Letters(c.Content))));
        }

        var search = new Bm25(chunks.Select(c => c.Text));
        var found = budgets.Select(_ => new bool[questions.Count]).ToArray();
        for (var q = 0; q < questions.Count; q++)
        {
            var ranked = search.Rank(questions[q].Text);
            for (var b = 0; b < budgets.Length; b++)
            {
                var left = budgets[b];
                var taken = ranked.TakeWhile(i => (left -= chunks[i].Text.Length) >= 0).ToList();
                found[b][q] = questions[q].Evidence.All(e => taken.Any(i =>
                    chunks[i].Document == questions[q].Document && chunks[i].Letters.Contains(e, StringComparison.Ordinal)));
            }
        }

        var lengths = chunks.Select(c => c.Text.Length).Order().ToArray();
        Console.WriteLine($"| {strategy} | {size} | {chunks.Count} | {lengths[lengths.Length / 2]} | " + string.Join(" | ", found.Select(Share)) + " |");
    }
}

// The share of questions found, with a 95% bootstrap interval over the questions.
static string Share(bool[] found)
{
    var random = new Random(1);
    var draws = Enumerable.Range(0, 1000).Select(_ => 100.0 * Enumerable.Range(0, found.Length).Count(_ => found[random.Next(found.Length)]) / found.Length).Order().ToArray();
    return $"{100.0 * found.Count(f => f) / found.Length:0.0}% ({draws[25]:0.0} – {draws[974]:0.0})";
}

static string Letters(string text) => string.Concat(text.Normalize(NormalizationForm.FormKC).Where(char.IsLetterOrDigit)).ToLowerInvariant();

/// <summary>BM25 (k1 1.2, b 0.75) over words; Hangul, Han and kana words also give their character pairs, as no word splitter is used.</summary>
internal sealed class Bm25
{
    private readonly Dictionary<string, List<(int Chunk, int Count)>> _postings = new(StringComparer.Ordinal);
    private readonly int[] _lengths;
    private readonly double _average;

    public Bm25(IEnumerable<string> texts)
    {
        var all = texts.Select(t => Terms(t).ToList()).ToList();
        _lengths = [.. all.Select(t => t.Count)];
        _average = _lengths.Average();
        for (var i = 0; i < all.Count; i++)
        {
            foreach (var term in all[i].GroupBy(t => t, StringComparer.Ordinal))
            {
                if (!_postings.TryGetValue(term.Key, out var list)) _postings[term.Key] = list = [];
                list.Add((i, term.Count()));
            }
        }
    }

    public List<int> Rank(string question)
    {
        var scores = new Dictionary<int, double>();
        foreach (var term in Terms(question).Distinct(StringComparer.Ordinal))
        {
            if (!_postings.TryGetValue(term, out var list)) continue;
            var idf = Math.Log(1 + ((_lengths.Length - list.Count + 0.5) / (list.Count + 0.5)));
            foreach (var (chunk, count) in list)
            {
                scores[chunk] = scores.GetValueOrDefault(chunk) + (idf * count * 2.2 / (count + (1.2 * (0.25 + (0.75 * _lengths[chunk] / _average)))));
            }
        }

        return [.. scores.OrderByDescending(s => s.Value).ThenBy(s => s.Key).Select(s => s.Key)];
    }

    private static IEnumerable<string> Terms(string text)
    {
        var word = new StringBuilder();
        foreach (var c in text.Append(' '))
        {
            if (char.IsLetterOrDigit(c))
            {
                word.Append(char.ToLowerInvariant(c));
                continue;
            }

            if (word.Length == 0) continue;
            var term = word.ToString();
            word.Clear();
            yield return term;
            if (term[0] < 0x1100) continue;
            for (var i = 0; i + 2 < term.Length + 1 && term.Length > 2; i++) yield return term.Substring(i, 2);
        }
    }
}
