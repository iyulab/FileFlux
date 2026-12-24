// The PDF reader alone: Unpdf's own Markdown for each olmOCR-Bench PDF, in the grader's file layout. The arm to put next to
// OlmOcrBench.cs, so what FileFlux's refining adds or removes is visible.
//   dotnet run UnpdfOlmOcr.cs -- --pdfs <dir> --out <dir>
#:package Unpdf@0.60.0
#:property PublishAot=false

using Unpdf;

string Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException(name + " is required"); }
var pdfs = Arg("--pdfs");
var outDir = Arg("--out");
int done = 0, failed = 0, empty = 0;
foreach (var path in Directory.GetFiles(pdfs, "*.pdf", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
{
    var target = Path.Combine(outDir, Path.ChangeExtension(Path.GetRelativePath(pdfs, path), null) + "_pg1_repeat1.md");
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    var text = "";
    try
    {
        using var doc = UnpdfDocument.ParseFile(path);
        text = doc.ToMarkdown();
    }
    catch (Exception ex) { failed++; Console.WriteLine($"{Path.GetFileName(path)}: {ex.GetType().Name}"); }
    if (string.IsNullOrWhiteSpace(text)) empty++;
    File.WriteAllText(target, text);
    done++;
}
Console.WriteLine($"done {done}, failed {failed}, empty {empty}");
