using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Undoc;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// What an Office document hides — hidden text, sheets, rows, columns and slides
/// (<see cref="ExtractOptions.IncludeHiddenContent"/>). Undoc keeps it, marked, in its JSON; this takes it out, so the
/// tables, blocks and pictures read from there are the ones of the text. A row that a filter leaves out of view is not
/// hidden: a filter is the view the workbook was last saved in.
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
        if (!json.Contains("\"hidden\"", StringComparison.Ordinal) && !json.Contains("\"visibility\"", StringComparison.Ordinal)
            && !json.Contains("\"hidden_columns\"", StringComparison.Ordinal))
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

        // Read like any other row; the hint only says that the saved view showed fewer.
        if (hidden.FilteredRows > 0)
            hints["filtered_rows"] = hidden.FilteredRows;

        var parts = new List<string>();
        Add(hidden.Sections, "hidden_sections", "hidden sheet(s) or slide(s)");
        Add(hidden.Rows, "hidden_rows", "hidden row(s)");
        Add(hidden.Columns, "hidden_columns", "hidden column(s)");
        Add(hidden.Characters, "hidden_characters", "character(s) of hidden text");
        Add(hidden.Images, "hidden_images", "picture(s) in hidden text");
        if (parts.Count == 0)
            return;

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
                if (container["cells"] is null && container["visibility"] is JsonValue visibility && visibility.TryGetValue<string>(out var state) && state != "visible")
                {
                    foreach (var name in container.Where(p => p.Value is JsonArray or JsonObject).Select(p => p.Key).ToList())
                        container.Remove(name);
                    container["content"] = new JsonArray();
                    return;
                }

                if (container["rows"] is JsonArray rows)
                    PruneTable(container, rows);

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

    /// <summary>
    /// Takes the hidden rows and columns out of a table. The parser records a merged cell once, on the first row it covers,
    /// and a reader places the cells of a row left to right past the merges from above; so a merge is moved to the first
    /// row and column of it that stay, and spans only those.
    /// </summary>
    private static void PruneTable(JsonObject table, JsonArray rows)
    {
        var hiddenColumns = (table["hidden_columns"] as JsonArray)?.Select(c => c!.GetValue<int>()).ToHashSet() ?? [];
        var all = rows.OfType<JsonObject>().ToList();
        var shown = all.Select(row => !IsHiddenRow(row)).ToArray();
        if (all.Count != rows.Count || all.Any(row => row["cells"] is not JsonArray) || (hiddenColumns.Count == 0 && shown.All(s => s)))
            return;

        var kept = all.Select(_ => new List<(int Column, JsonObject Cell)>()).ToArray();
        var coveredUntil = new Dictionary<int, int>(); // the last row a merge from above covers, per column
        for (var r = 0; r < all.Count; r++)
        {
            var cells = (JsonArray)all[r]["cells"]!;
            var placed = cells.OfType<JsonObject>().ToList();
            cells.Clear();
            var column = 0;
            foreach (var cell in placed)
            {
                while (coveredUntil.TryGetValue(column, out var last) && last >= r)
                    column++;

                var rowSpan = Math.Min(Span(cell, "row_span"), all.Count - r);
                var columnSpan = Span(cell, "col_span");
                for (var c = column; rowSpan > 1 && c < column + columnSpan; c++)
                    coveredUntil[c] = r + rowSpan - 1;

                // The sheet's number of the cell's column; the parser marks hidden columns with it.
                var number = cell["sheet_column"]?.GetValue<int>() ?? column + 1;
                var columnsLeft = Enumerable.Range(0, columnSpan).Where(i => !hiddenColumns.Contains(number + i)).ToList();
                var rowsLeft = Enumerable.Range(r, rowSpan).Where(i => shown[i]).ToList();
                if (columnsLeft.Count > 0 && rowsLeft.Count > 0)
                {
                    SetSpan(cell, "row_span", rowsLeft.Count);
                    SetSpan(cell, "col_span", columnsLeft.Count);
                    kept[rowsLeft[0]].Add((column + columnsLeft[0], cell));
                }

                column += columnSpan;
            }
        }

        table.Remove("hidden_columns");
        for (var r = all.Count - 1; r >= 0; r--)
        {
            if (!shown[r])
            {
                rows.RemoveAt(r);
                continue;
            }

            var cells = (JsonArray)all[r]["cells"]!;
            foreach (var (_, cell) in kept[r].OrderBy(k => k.Column))
                cells.Add((JsonNode)cell);
        }
    }

    private static bool IsHiddenRow(JsonObject row) =>
        row["visibility"] is JsonValue value && value.TryGetValue<string>(out var state) && state is not ("visible" or "filtered");

    private static int Span(JsonObject cell, string name) =>
        cell[name] is JsonValue value && value.TryGetValue<int>(out var span) && span > 1 ? span : 1;

    private static void SetSpan(JsonObject cell, string name, int span)
    {
        if (span > 1)
            cell[name] = span;
        else
            cell.Remove(name);
    }

    private static bool IsTrue(JsonNode? node) => node is JsonValue value && value.TryGetValue<bool>(out var set) && set;
}
