using System.Text;
using System.Text.Json;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// Reads one content item of a parser's <c>ToJson</c> output (Unpdf, Undoc, Unhwp) as a <see cref="TextBlock"/>: the text
/// as the document has it, without Markdown escapes or list markers, and what the parser says it is.
/// </summary>
/// <remarks>
/// The shapes differ. Undoc: <c>{"type":"Paragraph","runs":[…],"heading":"H1","list_info":{…}}</c>. Unpdf:
/// <c>{"type":"paragraph","content":[…],"style":{"heading_level":1,"list_info":{…}}}</c>. Unhwp wraps the item in its kind:
/// <c>{"Paragraph":{"style":{…},"content":[{"Text":{…}},"LineBreak"]}}</c>.
/// </remarks>
internal static class ParserBlockJson
{
    /// <summary>The item without the kind wrapper Unhwp puts around it, and its kind in lower case.</summary>
    internal static (string Kind, JsonElement Body) Unwrap(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return (string.Empty, item);
        if (item.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String)
            return (type.GetString()!.ToLowerInvariant(), item);

        using var properties = item.EnumerateObject();
        if (properties.MoveNext())
        {
            var only = properties.Current;
            if (!properties.MoveNext() && only.Value.ValueKind == JsonValueKind.Object)
                return (only.Name.ToLowerInvariant(), only.Value);
        }

        return (string.Empty, item);
    }

    /// <summary>The block <paramref name="body"/> is, without its page and order; null when it has no text (an image, a break).</summary>
    internal static TextBlock? Read(string kind, JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object || kind == "image")
            return null;

        var isCode = kind == "code";
        var text = TextSanitizer.RemoveNullBytes(Text(body));
        // Indentation is part of a code block; around any other text it is layout.
        text = isCode ? text.TrimEnd().TrimStart('\n', '\r') : text.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var block = new TextBlock { Content = text };
        if (isCode)
        {
            block.Type = BlockType.CodeBlock;
            return block;
        }

        if (kind == "note")
        {
            block.Type = BlockType.Note;
            if (String(body, "label") is { Length: > 0 } label)
                block.Props["label"] = label;
            return block;
        }

        var style = body.TryGetProperty("style", out var s) && s.ValueKind == JsonValueKind.Object ? s : default;
        if (HeadingLevel(body, style) is { } heading)
        {
            block.Type = BlockType.Heading;
            block.HeadingLevel = heading;
        }

        ReadList(body, style, block);
        return block;
    }

    private static int? HeadingLevel(JsonElement body, JsonElement style)
    {
        // Undoc "H1".."H6" ("None" for body text); Unpdf and Unhwp a number, 0 or null for body text.
        if (String(body, "heading") is ['H' or 'h', var digit] && digit is >= '1' and <= '6')
            return digit - '0';
        return Int(style, "heading_level") is int level and > 0 ? Math.Min(level, 6) : null;
    }

    private static void ReadList(JsonElement body, JsonElement style, TextBlock block)
    {
        string? kind = null;
        int? level = null;
        string? marker = null;

        if ((Object(body, "list_info") ?? Object(style, "list_info")) is { } info)
        {
            kind = String(info, "list_type") ?? (Object(info, "style") is { } listStyle ? String(listStyle, "type") : null);
            level = Int(info, "level");
            marker = String(info, "marker_text");
        }
        else if (style.ValueKind == JsonValueKind.Object && style.TryGetProperty("list_style", out var hwp)
                 && hwp.ValueKind is JsonValueKind.String or JsonValueKind.Object)
        {
            // Unhwp: "Ordered", "Unordered", or {"CustomBullet":"■"}.
            kind = hwp.ValueKind == JsonValueKind.String ? hwp.GetString() : "bullet";
            level = Int(style, "indent_level");
            marker = String(hwp, "CustomBullet");
        }

        if (kind is null || kind.Equals("none", StringComparison.OrdinalIgnoreCase))
            return;

        // A numbered heading stays a heading; its number is still not in the text, so it is kept beside it.
        if (block.Type != BlockType.Heading)
        {
            block.Type = BlockType.ListItem;
            block.ListLevel = level ?? 0;
            block.IsOrderedList = kind.Equals("numbered", StringComparison.OrdinalIgnoreCase)
                                  || kind.Equals("ordered", StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrEmpty(marker))
            block.Props["marker"] = marker;
    }

    private static string Text(JsonElement body)
    {
        var sb = new StringBuilder();
        AppendContent(body, sb);
        return sb.ToString();
    }

    private static void AppendContent(JsonElement holder, StringBuilder sb)
    {
        if (String(holder, "text") is { } own)
        {
            // Text a tracked change deleted is not in the document any more.
            if (string.Equals(String(holder, "revision"), "deleted", StringComparison.OrdinalIgnoreCase))
                return;
            sb.Append(own);
            if (holder.TryGetProperty("line_break", out var lineBreak) && lineBreak.ValueKind == JsonValueKind.True)
                sb.Append('\n');
            return;
        }

        foreach (var name in (ReadOnlySpan<string>)["runs", "content"])
        {
            if (!holder.TryGetProperty(name, out var content))
                continue;
            if (content.ValueKind == JsonValueKind.String)
                sb.Append(content.GetString());
            else if (content.ValueKind == JsonValueKind.Array)
                AppendItems(content, sb);
        }
    }

    private static void AppendItems(JsonElement items, StringBuilder sb)
    {
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                if (item.ValueEquals("LineBreak"))
                    sb.Append('\n');
                continue;
            }

            if (item.ValueKind != JsonValueKind.Object || ParserTableJson.IsTable(item))
                continue;

            var (kind, inner) = Unwrap(item);
            if (kind is "linebreak" or "line_break")
            {
                sb.Append('\n');
                continue;
            }

            if (kind == "image")
                continue;

            // A paragraph inside a note starts its own line; a run does not.
            if (sb.Length > 0 && sb[^1] != '\n' && (inner.TryGetProperty("runs", out _) || inner.TryGetProperty("content", out _)))
                sb.Append('\n');
            AppendContent(inner, sb);
        }
    }

    private static string? String(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? Int(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt32(out var number)
            ? number
            : null;

    private static JsonElement? Object(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object
            ? value
            : null;
}
