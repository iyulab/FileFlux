using System.Globalization;

namespace FileFlux.Core.Infrastructure.Readers;

/// <summary>
/// Says in a document's hints and warnings which of its pages gave no text (<see cref="RawContent.PagesWithoutText"/>). A
/// document with text on its other pages is otherwise <see cref="ProcessingStatus.Completed"/> with nothing to show that
/// some pages are missing from the text.
/// </summary>
internal static class PagesWithoutTextNote
{
    /// <summary>The hint: the page numbers as ranges, <c>"2,5-7"</c>. Absent when every page gave text.</summary>
    internal const string HintKey = "pages_without_text";

    private const string WarningStart = "No text came from page(s) ";

    /// <summary>
    /// Sets the hint and the warning from <paramref name="content"/> as it is now, replacing what an earlier call set.
    /// A document without any text already says why (<c>extraction_failure_reason</c>), so it gets the hint alone.
    /// </summary>
    internal static void Update(RawContent content)
    {
        content.Hints.Remove(HintKey);
        content.Warnings.RemoveAll(w => w.StartsWith(WarningStart, StringComparison.Ordinal));

        var pages = content.PagesWithoutText;
        if (pages.Count == 0)
            return;

        var ranges = Ranges(pages);
        content.Hints[HintKey] = ranges;
        if (!content.Hints.ContainsKey(EmptyExtraction.HintKey))
        {
            content.Warnings.Add(WarningStart + ranges + ", although something is drawn there: a scan, a picture, or text " +
                                 "that is drawn as shapes or could not be decoded. The extracted text does not cover them.");
        }
    }

    internal static string Ranges(IReadOnlyList<int> pages)
    {
        var parts = new List<string>();
        for (var i = 0; i < pages.Count; i++)
        {
            var first = pages[i];
            while (i + 1 < pages.Count && pages[i + 1] == pages[i] + 1)
                i++;
            parts.Add(pages[i] == first
                ? first.ToString(CultureInfo.InvariantCulture)
                : string.Create(CultureInfo.InvariantCulture, $"{first}-{pages[i]}"));
        }

        return string.Join(',', parts);
    }
}
