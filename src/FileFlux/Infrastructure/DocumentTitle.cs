using FileFlux.Core;

namespace FileFlux.Infrastructure;

/// <summary>
/// The title a document gives itself. Front matter goes before it (<c>FrontMatter.Apply</c>); a document that names no
/// title has none, and the file name stays in <see cref="DocumentMetadata.FileName"/>.
/// </summary>
internal static class DocumentTitle
{
    // Office and PDF readers write document_title or Title, the HTML reader title (its <title> element).
    private static readonly string[] HintKeys = ["document_title", "Title", "title"];

    /// <summary>
    /// The title in the file's own properties, otherwise the only level-1 heading of the text as it was read; null when
    /// there is neither. Several level-1 headings are chapters, not a title. The refined text is not asked: refinement
    /// also makes headings of numbered lines (<c>1. Purpose</c>).
    /// </summary>
    internal static string? Of(RawContent raw)
    {
        foreach (var key in HintKeys)
        {
            if (raw.Hints.TryGetValue(key, out var hint) && hint is string title && !string.IsNullOrWhiteSpace(title))
                return title.Trim();
        }

        return SectionPathCalculator.OnlyTopHeading(raw.Text);
    }
}
