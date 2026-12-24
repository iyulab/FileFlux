using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Undoc;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// What an Office document hides — hidden text, sheets and slides (<see cref="ExtractOptions.IncludeHiddenContent"/>).
/// Undoc leaves it out of its Markdown and keeps it, marked, in its JSON; this takes it out of the JSON too, so the
/// tables, blocks and pictures read from there are the ones of the text.
/// </summary>
internal static class HiddenOfficeContent
{
    /// <summary>The document's JSON: without what it hides unless <paramref name="include"/>.</summary>
    internal static string Json(UndocDocument doc, bool include)
    {
        var json = doc.ToJson(compact: true);
        return include ? json : WithoutHidden(json);
    }

    /// <summary>
    /// <paramref name="json"/> without the elements it marks hidden. A hidden sheet or slide keeps its place, empty, so
    /// the numbers of the others are the document's own.
    /// </summary>
    internal static string WithoutHidden(string json)
    {
        // Most documents hide nothing; they are not parsed a second time.
        if (!json.Contains("\"hidden\"", StringComparison.Ordinal) && !json.Contains("\"visibility\"", StringComparison.Ordinal))
            return json;

        var root = JsonNode.Parse(json);
        if (root is null)
            return json;

        Prune(root);
        return root.ToJsonString();
    }

    /// <summary>Whether a sheet or slide is marked hidden.</summary>
    internal static bool IsHiddenSection(JsonElement section) =>
        section.TryGetProperty("visibility", out var visibility) && visibility.ValueKind == JsonValueKind.String
        && !visibility.ValueEquals("visible");

    /// <summary>Says how much was left out, in the hints and a warning; nothing when the document hides nothing.</summary>
    internal static void Note(UndocDocument doc, bool include, Dictionary<string, object> hints, List<string> warnings)
    {
        if (include)
            return;

        HiddenContent hidden;
        try
        {
            hidden = doc.GetHiddenContent();
        }
        catch (UndocException)
        {
            return;
        }

        if (hidden.IsEmpty)
            return;

        var parts = new List<string>();
        Add(hidden.Sections, "hidden_sections", "hidden sheet(s) or slide(s)");
        Add(hidden.Characters, "hidden_characters", "character(s) of hidden text");
        Add(hidden.Images, "hidden_images", "picture(s) in hidden text");
        warnings.Add($"Content this document hides was left out: {string.Join(", ", parts)}. " +
                     $"{nameof(ExtractOptions)}.{nameof(ExtractOptions.IncludeHiddenContent)} reads it like the rest.");

        void Add(long count, string hint, string what)
        {
            if (count == 0)
                return;
            hints[hint] = count > int.MaxValue ? int.MaxValue : (int)count;
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{count} {what}"));
        }
    }

    private static void Prune(JsonNode node)
    {
        switch (node)
        {
            case JsonObject container:
                if (container["visibility"] is JsonValue visibility && visibility.TryGetValue<string>(out var state) && state != "visible")
                {
                    foreach (var name in container.Where(p => p.Value is JsonArray or JsonObject).Select(p => p.Key).ToList())
                        container.Remove(name);
                    container["content"] = new JsonArray();
                    return;
                }

                foreach (var (_, value) in container)
                {
                    if (value is not null)
                        Prune(value);
                }

                break;

            case JsonArray items:
                for (var i = items.Count - 1; i >= 0; i--)
                {
                    if (items[i] is not { } item)
                        continue;
                    if (item is JsonObject candidate && (IsTrue(candidate["hidden"]) || IsTrue((candidate["style"] as JsonObject)?["hidden"])))
                        items.RemoveAt(i);
                    else
                        Prune(item);
                }

                break;
        }
    }

    private static bool IsTrue(JsonNode? node) => node is JsonValue value && value.TryGetValue<bool>(out var set) && set;
}
