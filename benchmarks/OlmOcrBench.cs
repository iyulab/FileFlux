// Runs the published FileFlux over the olmOCR-Bench PDFs and writes one Markdown file per PDF in the layout the benchmark's own
// grader reads (olmocr/bench/benchmark.py): <out>/<category>/<pdf name without .pdf>_pg1_repeat1.md. Scoring is the grader's job
// (the bench dataset's checks: text present / absent, reading order, tables) - this program only produces the candidate output.
// Output is FileFlux's refined text: what a consumer gets from RefineAsync on a native-text PDF (no OCR is configured).
// Input: <pdfs>/<category>/*.pdf (olmOCR-Bench bench_data/pdfs). Run from this directory:
//   dotnet run OlmOcrBench.cs -- --pdfs <dir> --out <dir> [--limit N] [--parallel P]
#:package FileFlux@0.74.0
#:property PublishAot=false

using System.Diagnostics;
using FileFlux;
using FileFlux.Core;
using FileFlux.Infrastructure;

string Arg(string name, string fallback) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback; }
var pdfs = Arg("--pdfs", "");
var outDir = Arg("--out", "");
if (pdfs.Length == 0 || outDir.Length == 0) throw new ArgumentException("--pdfs <dir> and --out <dir> are required");
var limit = int.Parse(Arg("--limit", "0"));
var parallel = int.Parse(Arg("--parallel", Math.Max(1, Environment.ProcessorCount / 2).ToString()));

var files = Directory.GetFiles(pdfs, "*.pdf", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList();
if (limit > 0) files = files.Take(limit).ToList();
Console.WriteLine($"{files.Count} PDFs, parallel {parallel}, out {outDir}");

var factory = DocumentProcessorFactoryBuilder.CreateDefault().Build();
var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
var millis = new System.Collections.Concurrent.ConcurrentBag<double>();
var empty = 0;
var done = 0;
var total = Stopwatch.StartNew();

await Parallel.ForEachAsync(files, new ParallelOptions { MaxDegreeOfParallelism = parallel }, async (path, ct) =>
{
    var rel = Path.GetRelativePath(pdfs, path);
    var target = Path.Combine(outDir, Path.ChangeExtension(rel, null) + "_pg1_repeat1.md");
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    var text = "";
    var watch = Stopwatch.StartNew();
    try
    {
        await using var processor = factory.Create(path);
        await processor.RefineAsync();
        text = processor.Result.Refined?.Text ?? "";
    }
    catch (Exception ex)
    {
        failures.Add($"{rel}: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
    }

    millis.Add(watch.Elapsed.TotalMilliseconds);
    if (string.IsNullOrWhiteSpace(text)) Interlocked.Increment(ref empty);
    await File.WriteAllTextAsync(target, text, ct);
    var n = Interlocked.Increment(ref done);
    if (n % 100 == 0) Console.WriteLine($"  {n}/{files.Count} ({total.Elapsed.TotalSeconds:0} s)");
});

var sorted = millis.Order().ToArray();
Console.WriteLine($"done {done} PDFs in {total.Elapsed.TotalSeconds:0} s; median {sorted[sorted.Length / 2]:0} ms, p95 {sorted[(int)(sorted.Length * 0.95)]:0} ms");
Console.WriteLine($"exceptions {failures.Count}, empty outputs {empty}");
foreach (var f in failures.Order().Take(20)) Console.WriteLine("  " + f);
