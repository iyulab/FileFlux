using FileFlux.Infrastructure.Adapters;
using FluxCurator.Core.Domain;
using FluxCurator.Core.Infrastructure.Chunking;
using FluxCuratorChunk = FluxCurator.Core.Domain.DocumentChunk;

namespace FileFlux.Infrastructure;

/// <summary>
/// Holds the chunks of every strategy to <see cref="ChunkOptions.MaxChunkSize"/>. A strategy cuts where a sentence, a paragraph or
/// a section ends, so a text with few such places (a list, a log, a transcript) came out in chunks many times the maximum.
/// </summary>
internal static class ChunkSizing
{
    /// <summary>
    /// <paramref name="chunks"/> of <paramref name="text"/> with every oversized one split and the empty ones gone: a chunk that
    /// holds only FileFlux's own markers (the TABLE_START line above a table) has no text left once they are removed.
    /// Merging small ones is left to the strategies: across them it joined a table to the prose beside it and a section to the
    /// next, and a search found no more for it (benchmarks/ChunkingBench.cs).
    /// </summary>
    public static async Task<IReadOnlyList<FluxCuratorChunk>> FinishAsync(
        IReadOnlyList<FluxCuratorChunk> chunks, string text, ChunkOptions options, CancellationToken cancellationToken)
    {
        var split = options.EnableChunkBalancing;
        var fences = FluxCuratorChunkAdapter.FenceRanges(text);

        // No minimum: nothing is undersized, so the balancer only splits
        var splitting = new ChunkOptions
        {
            MaxChunkSize = options.MaxChunkSize,
            TargetChunkSize = options.TargetChunkSize,
            MinChunkSize = 0,
            PreserveParagraphs = options.PreserveParagraphs,
            PreserveSentences = options.PreserveSentences,
        };

        var result = new List<FluxCuratorChunk>(chunks.Count);
        foreach (var chunk in chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(FluxCuratorChunkAdapter.StripInternalMarkers(chunk.Content, FluxCuratorChunkAdapter.IsPartOfCutFence(fences, chunk))))
                continue;

            if (!split || !IsOversized(chunk, options))
            {
                result.Add(chunk);
                continue;
            }

            var pieces = await ChunkBalancer.Instance.BalanceAsync([chunk], splitting, cancellationToken).ConfigureAwait(false);
            Locate(pieces, chunk, text);
            result.AddRange(pieces);
        }

        for (var i = 0; i < result.Count; i++)
        {
            result[i].ChunkIndex = i;
            result[i].TotalChunks = result.Count;
        }

        return result;
    }

    // A table piece is already cut between its rows; one still too large is a single long row, and half a row has no columns.
    private static bool IsOversized(FluxCuratorChunk chunk, ChunkOptions options)
        => chunk.Metadata.EstimatedTokenCount > options.MaxChunkSize && chunk.Metadata.Custom?.ContainsKey("table") != true;

    // The balancer counts a piece's position from the start of the chunk's content, which begins with the overlap of the chunk
    // before it: the page, the time and the heading of a chunk are read from its position, so it is looked up in the text.
    private static void Locate(IReadOnlyList<FluxCuratorChunk> pieces, FluxCuratorChunk chunk, string text)
    {
        var end = Math.Min(chunk.Location.EndPosition, text.Length);
        var from = Math.Clamp(end - chunk.Content.Length - (chunk.Metadata.OverlapFromPrevious?.Length ?? 0), 0, Math.Clamp(chunk.Location.StartPosition, 0, end));
        foreach (var piece in pieces)
        {
            var at = text.IndexOf(piece.Content, from, end - from, StringComparison.Ordinal);
            if (at < 0)
            {
                piece.Location.StartPosition = Math.Min(piece.Location.StartPosition, end);
                piece.Location.EndPosition = Math.Min(piece.Location.EndPosition, end);
                continue;
            }

            piece.Location.StartPosition = at;
            piece.Location.EndPosition = from = at + piece.Content.Length;
        }
    }
}
