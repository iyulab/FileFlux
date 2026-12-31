using System.Text.RegularExpressions;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// The YAML front matter of a Markdown file: a block between a first line <c>---</c> and a closing <c>---</c> or <c>...</c>
/// that holds the document's metadata. Markdown itself has no such block and reads it as a rule followed by a heading.
/// </summary>
/// <remarks>
/// A document may also open with a rule, so the block counts as front matter only when it reads as a YAML mapping: no blank
/// line after the opening <c>---</c>, and every line at the left margin a key, a list item or a comment. Values are read as
/// text and lists of text; a nested mapping is left to the raw block in <see cref="HintKey"/>.
/// </remarks>
internal static partial class FrontMatter
{
    /// <summary>The <see cref="RawContent.Hints"/> key that holds the block's YAML, without its fences.</summary>
    internal const string HintKey = "front_matter";

    /// <summary>
    /// Splits <paramref name="markdown"/> into its front matter and the rest. False, with the text unchanged, when it has none.
    /// </summary>
    internal static bool TrySplit(string markdown, out string yaml, out string body)
    {
        yaml = string.Empty;
        body = markdown;
        if (!markdown.StartsWith("---", StringComparison.Ordinal))
            return false;

        var lines = markdown.ReplaceLineEndings("\n").Split('\n');
        if (lines[0].TrimEnd() != "---" || lines.Length < 3 || string.IsNullOrWhiteSpace(lines[1]))
            return false;

        var close = Array.FindIndex(lines, 1, line => line.TrimEnd() is "---" or "...");
        if (close < 0)
            return false;

        var block = lines[1..close];
        if (!IsMapping(block))
            return false;

        yaml = string.Join('\n', block);
        body = string.Join('\n', lines[(close + 1)..]);
        return true;
    }

    /// <summary>The top-level keys in order: a <see cref="string"/> or a <c>string[]</c> each. Keys with a nested mapping or no value are left out.</summary>
    internal static IEnumerable<KeyValuePair<string, object>> Parse(string yaml)
    {
        var lines = yaml.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (KeyLine().Match(lines[i]) is not { Success: true } match)
                continue;

            var nested = new List<string>();
            while (i + 1 < lines.Length && !KeyLine().IsMatch(lines[i + 1]))
                nested.Add(lines[++i]);

            var value = Value(match.Groups["value"].Value.Trim(), nested);
            if (value is not null)
                yield return new(Unquote(match.Groups["key"].Value.Trim()), value);
        }
    }

    /// <summary>
    /// Puts the front matter of <paramref name="raw"/>, if it has one, on <paramref name="metadata"/>: every key in
    /// <see cref="DocumentMetadata.CustomProperties"/>, and <c>title</c>, <c>author</c> also in the properties of those names.
    /// </summary>
    internal static DocumentMetadata Apply(DocumentMetadata metadata, RawContent raw)
    {
        if (!raw.Hints.TryGetValue(HintKey, out var hint) || hint is not string yaml)
            return metadata;

        foreach (var (key, value) in Parse(yaml))
        {
            metadata.CustomProperties[key] = value;
            var text = value as string ?? string.Join(", ", (string[])value);
            if (key.Equals("title", StringComparison.OrdinalIgnoreCase))
                metadata.Title = text;
            else if (key.Equals("author", StringComparison.OrdinalIgnoreCase))
                metadata.Author = text;
        }

        return metadata;
    }

    private static bool IsMapping(string[] block)
    {
        var hasKey = false;
        foreach (var line in block)
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] is ' ' or '\t' or '#')
                continue;
            if (KeyLine().IsMatch(line))
                hasKey = true;
            else if (!hasKey || !(line == "-" || line.StartsWith("- ", StringComparison.Ordinal)))
                return false;
        }

        return hasKey;
    }

    private static object? Value(string inline, List<string> nested)
    {
        if (inline.Length > 0 && inline[0] is '|' or '>')
        {
            var text = string.Join(inline[0] == '|' ? '\n' : ' ', nested.Select(l => l.Trim())).Trim();
            return text.Length > 0 ? text : null;
        }

        if (inline.Length > 1 && inline[0] == '[' && WithoutComment(inline) is var list && list[^1] == ']')
        {
            var items = FlowItem().Matches(list[1..^1]).Select(m => Unquote(m.Value.Trim())).Where(v => v.Length > 0).ToArray();
            return items.Length > 0 ? items : null;
        }

        var content = nested.Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList();
        if (WithoutComment(inline) is { Length: > 0 } first)
        {
            // A plain or quoted value may run on over indented lines.
            var whole = content.Count == 0 ? first : first + " " + string.Join(' ', content);
            return whole[0] == '{' ? null : Unquote(whole) is { Length: > 0 } scalar ? scalar : null;
        }

        if (content.Count == 0 || !content.All(l => l.StartsWith("- ", StringComparison.Ordinal)))
            return null;

        var entries = content.Select(l => WithoutComment(l[2..].Trim())).ToArray();
        return entries.Any(e => KeyLine().IsMatch(e)) ? null : entries.Select(Unquote).Where(v => v.Length > 0).ToArray();
    }

    private static string WithoutComment(string value)
    {
        if (value.Length == 0 || value[0] == '#')
            return string.Empty;
        if (value[0] is '"' or '\'')
            return value.IndexOf(value[0], 1) is var end and > 0 && CommentStart().Match(value, end) is { Success: true } after
                ? value[..after.Index].TrimEnd()
                : value;
        return CommentStart().Match(value) is { Success: true } comment ? value[..comment.Index].TrimEnd() : value;
    }

    private static string Unquote(string value)
    {
        if (value.Length < 2 || value[0] != value[^1])
            return value;
        return value[0] switch
        {
            '"' => value[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal),
            '\'' => value[1..^1].Replace("''", "'", StringComparison.Ordinal),
            _ => value,
        };
    }

    [GeneratedRegex("""^(?<key>"[^"]+"|'[^']+'|[^\s:#\-\[\]{},&*!|>'"%@`][^:]*?)\s*:(?:\s+(?<value>.*))?$""")]
    private static partial Regex KeyLine();

    [GeneratedRegex("""\s*(?:"(?:[^"\\]|\\.)*"|'(?:[^']|'')*'|[^,]+)""")]
    private static partial Regex FlowItem();

    [GeneratedRegex(@"\s#")]
    private static partial Regex CommentStart();
}
