namespace FileFlux.Core;

/// <summary>
/// RAG-optimized chunking configuration options (minimal settings for best quality)
/// </summary>
public class ChunkingOptions
{
    /// <summary>
    /// Chunking strategy (default: Auto - automatically selects optimal strategy after document analysis)
    /// </summary>
    public string Strategy { get; set; } = ChunkingStrategies.Auto;

    /// <summary>
    /// Maximum chunk size (default: 1024 tokens - RAG optimal size)
    /// </summary>
    public int MaxChunkSize { get; set; } = 1024;

    /// <summary>
    /// Overlap size between chunks (default: 128 tokens - context preservation)
    /// </summary>
    public int OverlapSize { get; set; } = 128;

    /// <summary>
    /// Minimum chunk size (default: 200 chars - ensures meaningful search units)
    /// Chunks smaller than this are auto-merged with adjacent chunks
    /// </summary>
    public int MinChunkSize { get; set; } = 200;

    /// <summary>
    /// Preserve paragraph boundaries (for semantic chunking)
    /// </summary>
    public bool PreserveParagraphs { get; set; } = true;

    /// <summary>
    /// Preserve sentence boundaries (for semantic chunking)
    /// </summary>
    public bool PreserveSentences { get; set; } = true;

    /// <summary>
    /// Custom properties for advanced settings. The keys read are <c>enableEnhancement</c>, <c>useContextualRetrieval</c>
    /// and <c>enrichKeywords</c> (each <c>true</c> to turn it on). <c>StrategyOptions</c>, which nothing read, was removed
    /// in 0.25.0.
    /// <para>Read by the legacy <c>FluxDocumentProcessor.ProcessAsync(path, options)</c> only. The stateful
    /// <c>IDocumentProcessor</c> takes enrichment through <c>EnrichAsync</c> / <c>ProcessingOptions.Enrich</c>.</para>
    /// </summary>
    public Dictionary<string, object> CustomProperties { get; } = new();

    /// <summary>
    /// ISO 639-1 language code for text segmentation ("auto" = detect). Language-specific section markers (Korean
    /// included) follow this code — the former <c>RecognizeKoreanSectionMarkers</c> was read by nothing and was removed
    /// in 0.25.0. Overlap de-duplication is part of the text refinement preset
    /// (<c>RefiningOptions.TextRefinementPreset</c>), not a chunking switch — the former <c>DeduplicateOverlaps</c> was
    /// removed for the same reason.
    /// </summary>
    public string? LanguageCode { get; set; } = "auto";

    /// <summary>
    /// Hold every chunk to <see cref="MaxChunkSize"/> (default: true). A strategy cuts where a sentence, a paragraph or a section
    /// ends; a chunk still over the maximum - a list, a log, text without sentence ends - is split again. False keeps the
    /// strategy's own chunks. A table row is never cut, so a chunk of one very long row can be larger.
    /// </summary>
    public bool EnableChunkBalancing { get; set; } = true;

    /// <summary>
    /// Enable conditional enrichment based on chunk quality assessment (default: false)
    /// When enabled, chunks are pre-assessed and may skip unnecessary LLM enrichment operations.
    /// This can reduce LLM API costs by 30-50% for well-structured documents.
    /// <para>Read by the legacy <c>FluxDocumentProcessor.ProcessAsync(path, options)</c> only. The stateful
    /// <c>IDocumentProcessor</c> takes enrichment through <c>EnrichAsync</c> / <c>ProcessingOptions.Enrich</c>.</para>
    /// </summary>
    public bool EnableConditionalEnrichment { get; set; }

    /// <summary>
    /// Quality score threshold above which enrichment is skipped (0.0 - 1.0)
    /// Chunks with OverallScore >= this value skip summarization and keyword extraction.
    /// Only used when EnableConditionalEnrichment is true.
    /// Default: 0.8
    /// <para>Read by the legacy <c>FluxDocumentProcessor.ProcessAsync(path, options)</c> only. The stateful
    /// <c>IDocumentProcessor</c> takes enrichment through <c>EnrichAsync</c> / <c>ProcessingOptions.Enrich</c>.</para>
    /// </summary>
    public float ConditionalEnrichmentThreshold { get; set; } = 0.8f;

    /// <summary>
    /// Minimum content length (characters) to enable summarization (default: 500)
    /// Chunks shorter than this skip summarization even if otherwise recommended.
    /// Only used when EnableConditionalEnrichment is true.
    /// <para>Read by the legacy <c>FluxDocumentProcessor.ProcessAsync(path, options)</c> only. The stateful
    /// <c>IDocumentProcessor</c> takes enrichment through <c>EnrichAsync</c> / <c>ProcessingOptions.Enrich</c>.</para>
    /// </summary>
    public int MinSummarizationLength { get; set; } = 500;

    /// <summary>
    /// Refining options to apply before chunking (default: enabled with Markdown conversion).
    /// The Refine stage is executed between Parse and Chunk stages.
    /// Set to null to disable refining, or use RefiningOptions.WithImageProcessing for image processing.
    /// <para>Read by the legacy <c>FluxDocumentProcessor.ProcessAsync(path, options)</c> only. The stateful
    /// <c>IDocumentProcessor</c> takes refinement through <c>RefineAsync</c> / <c>ProcessingOptions.Refine</c>.</para>
    /// </summary>
    public RefiningOptions? RefiningOptions { get; set; } = new();
}

/// <summary>
/// Chunking strategies (delegated to FluxCurator)
/// </summary>
public static class ChunkingStrategies
{
    /// <summary>Auto-select best strategy based on document analysis</summary>
    public const string Auto = nameof(Auto);

    /// <summary>Sentence-based chunking</summary>
    public const string Sentence = nameof(Sentence);

    /// <summary>Paragraph-based chunking</summary>
    public const string Paragraph = nameof(Paragraph);

    /// <summary>Token-based chunking (fixed size)</summary>
    public const string Token = nameof(Token);

    /// <summary>Semantic chunking with embeddings (requires embedder)</summary>
    public const string Semantic = nameof(Semantic);

    /// <summary>Hierarchical structure-aware chunking</summary>
    public const string Hierarchical = nameof(Hierarchical);

    /// <summary>All available strategies</summary>
    public static readonly string[] All = [Auto, Sentence, Paragraph, Token, Semantic, Hierarchical];
}
