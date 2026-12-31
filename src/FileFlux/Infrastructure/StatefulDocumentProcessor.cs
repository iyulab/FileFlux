using System.Diagnostics;
using System.Runtime.CompilerServices;
using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using FileFlux.Infrastructure.Adapters;
using FluxCurator.Core;
using FluxCurator.Core.Core;
using FluxCurator.Core.Infrastructure.Refining;
using FluxImprover;
using Microsoft.Extensions.Logging;
using FluxCuratorStrategy = FluxCurator.Core.Domain.ChunkingStrategy;
using FluxCuratorChunkOptions = FluxCurator.Core.Domain.ChunkOptions;

namespace FileFlux.Infrastructure;

/// <summary>
/// Stateful document processor implementing the 5-stage pipeline.
/// Each instance processes a single document and maintains state.
/// </summary>
/// <remarks>
/// Pipeline: Extract → Refine → LLM-Refine → Chunk → Enrich
/// LLM-Refine stage is optional and gracefully skips if no LLM service is available.
/// </remarks>
public sealed partial class StatefulDocumentProcessor : IDocumentProcessor
{
    private readonly IDocumentReaderFactory _readerFactory;
    private readonly IChunkerFactory _chunkerFactory;
    private readonly IDocumentRefiner? _documentRefiner;
    private readonly ILlmRefiner? _llmRefiner;
    private readonly IDocumentEnricher? _documentEnricher;
    private readonly FluxImproverServices? _improverServices;
    private readonly TextRefiner _textRefiner;
    private readonly IMarkdownConverter? _markdownConverter;
    private readonly ILogger<StatefulDocumentProcessor> _logger;

    private readonly Stream? _stream;
    private readonly byte[]? _content;
    private readonly string _extension;
    private readonly string? _fileName;

    private ProcessorState _state = ProcessorState.Created;
    private string? _failedStage;
    private bool _disposed;

    /// <inheritdoc/>
    public ProcessingResult Result { get; } = new();

    /// <inheritdoc/>
    public string FilePath { get; }

    /// <inheritdoc/>
    public ProcessorState State => _state;

    #region Constructors

    /// <summary>
    /// Create processor for file path.
    /// </summary>
    internal StatefulDocumentProcessor(
        string filePath,
        IDocumentReaderFactory readerFactory,
        IChunkerFactory chunkerFactory,
        IDocumentRefiner? documentRefiner,
        ILlmRefiner? llmRefiner,
        IDocumentEnricher? documentEnricher,
        FluxImproverServices? improverServices,
        IMarkdownConverter? markdownConverter,
        ILogger<StatefulDocumentProcessor> logger)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}");

        FilePath = filePath;
        _extension = Path.GetExtension(filePath);
        _fileName = Path.GetFileName(filePath);

        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _chunkerFactory = chunkerFactory ?? throw new ArgumentNullException(nameof(chunkerFactory));
        _documentRefiner = documentRefiner;
        _llmRefiner = llmRefiner;
        _documentEnricher = documentEnricher;
        _improverServices = improverServices;
        _markdownConverter = markdownConverter;
        _textRefiner = new TextRefiner();
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StatefulDocumentProcessor>.Instance;
    }

    /// <summary>
    /// Create processor for stream.
    /// </summary>
    internal StatefulDocumentProcessor(
        Stream stream,
        string extension,
        IDocumentReaderFactory readerFactory,
        IChunkerFactory chunkerFactory,
        IDocumentRefiner? documentRefiner,
        ILlmRefiner? llmRefiner,
        IDocumentEnricher? documentEnricher,
        FluxImproverServices? improverServices,
        IMarkdownConverter? markdownConverter,
        ILogger<StatefulDocumentProcessor> logger)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (string.IsNullOrWhiteSpace(extension))
            throw new ArgumentException("Extension is required for stream processing", nameof(extension));

        _stream = stream;
        _extension = extension.StartsWith('.') ? extension : $".{extension}";
        _fileName = $"stream{_extension}";
        FilePath = $"stream://{_fileName}";

        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _chunkerFactory = chunkerFactory ?? throw new ArgumentNullException(nameof(chunkerFactory));
        _documentRefiner = documentRefiner;
        _llmRefiner = llmRefiner;
        _documentEnricher = documentEnricher;
        _improverServices = improverServices;
        _markdownConverter = markdownConverter;
        _textRefiner = new TextRefiner();
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StatefulDocumentProcessor>.Instance;
    }

    /// <summary>
    /// Create processor for byte array.
    /// </summary>
    internal StatefulDocumentProcessor(
        byte[] content,
        string extension,
        string? fileName,
        IDocumentReaderFactory readerFactory,
        IChunkerFactory chunkerFactory,
        IDocumentRefiner? documentRefiner,
        ILlmRefiner? llmRefiner,
        IDocumentEnricher? documentEnricher,
        FluxImproverServices? improverServices,
        IMarkdownConverter? markdownConverter,
        ILogger<StatefulDocumentProcessor> logger)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrWhiteSpace(extension))
            throw new ArgumentException("Extension is required for content processing", nameof(extension));

        _content = content;
        _extension = extension.StartsWith('.') ? extension : $".{extension}";
        _fileName = fileName ?? $"content{_extension}";
        FilePath = $"memory://{_fileName}";

        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _chunkerFactory = chunkerFactory ?? throw new ArgumentNullException(nameof(chunkerFactory));
        _documentRefiner = documentRefiner;
        _llmRefiner = llmRefiner;
        _documentEnricher = documentEnricher;
        _improverServices = improverServices;
        _markdownConverter = markdownConverter;
        _textRefiner = new TextRefiner();
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StatefulDocumentProcessor>.Instance;
    }

    /// <summary>
    /// Create processor over content that was already read: it starts at the Extracted stage.
    /// </summary>
    internal StatefulDocumentProcessor(
        RawContent content,
        IDocumentReaderFactory readerFactory,
        IChunkerFactory chunkerFactory,
        IDocumentRefiner? documentRefiner,
        ILlmRefiner? llmRefiner,
        IDocumentEnricher? documentEnricher,
        FluxImproverServices? improverServices,
        IMarkdownConverter? markdownConverter,
        ILogger<StatefulDocumentProcessor> logger)
    {
        ArgumentNullException.ThrowIfNull(content);

        var extension = content.File.Extension;
        _extension = string.IsNullOrWhiteSpace(extension) ? ".txt" : extension.StartsWith('.') ? extension : $".{extension}";
        _fileName = string.IsNullOrWhiteSpace(content.File.Name) ? $"content{_extension}" : content.File.Name;
        FilePath = $"memory://{_fileName}";

        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _chunkerFactory = chunkerFactory ?? throw new ArgumentNullException(nameof(chunkerFactory));
        _documentRefiner = documentRefiner;
        _llmRefiner = llmRefiner;
        _documentEnricher = documentEnricher;
        _improverServices = improverServices;
        _markdownConverter = markdownConverter;
        _textRefiner = new TextRefiner();
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StatefulDocumentProcessor>.Instance;

        Result.Raw = content;
        Result.Metrics.OriginalCharCount = content.Text.Length;
        _state = ProcessorState.Extracted;
    }

    #endregion

    #region Stage 1: Extract

    /// <inheritdoc/>
    public async Task ExtractAsync(ExtractOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();

        if (_state >= ProcessorState.Extracted)
        {
            LogStageSkipped(_logger, "Extract");
            return;
        }

        var sw = Stopwatch.StartNew();
        LogStartingStage(_logger, "extraction", FilePath);

        try
        {
            RawContent rawContent;

            if (_content != null)
            {
                rawContent = await ExtractFromBytesAsync(options, cancellationToken).ConfigureAwait(false);
            }
            else if (_stream != null)
            {
                rawContent = await ExtractFromStreamAsync(options, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                rawContent = await ExtractFromFileAsync(options, cancellationToken).ConfigureAwait(false);
            }

            Result.Raw = rawContent;
            Result.Metrics.ExtractDuration = sw.Elapsed;
            Result.Metrics.SourceFileSize = rawContent.File.Size;
            Result.Metrics.OriginalCharCount = rawContent.Text.Length;

            _state = ProcessorState.Extracted;
            LogExtracted(_logger, rawContent.Text.Length, rawContent.File.Name, sw.Elapsed.TotalSeconds);
            foreach (var warning in rawContent.Warnings)
                LogExtractionWarning(_logger, rawContent.File.Name, warning);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            Fail("Extract");
            if (ex is FileFluxException)
            {
                throw;
            }

            throw new DocumentProcessingException(FilePath, $"Extraction failed: {ex.Message}", ex);
        }
    }

    private async Task<RawContent> ExtractFromFileAsync(ExtractOptions? options, CancellationToken cancellationToken)
    {
        var detected = FormatSignature.DetectFile(FilePath);
        var reader = _readerFactory.GetReader(FilePath, detected)
            ?? throw new UnsupportedFileFormatException(FilePath, $"No reader found for: {FilePath}");
        var raw = await reader.ExtractAsync(FilePath, options, cancellationToken).ConfigureAwait(false);
        FormatSignature.NoteDeclaredMismatch(raw, FilePath, detected);
        EmptyExtraction.Note(raw, new FileInfo(FilePath).Length);
        return raw;
    }

    private async Task<RawContent> ExtractFromStreamAsync(ExtractOptions? options, CancellationToken cancellationToken)
    {
        // A non-seekable stream cannot be probed without consuming it; the declared extension decides.
        var detected = FormatSignature.DetectStream(_stream!);
        var reader = _readerFactory.GetReader(_extension, detected)
            ?? throw new UnsupportedFileFormatException(_extension, $"No reader found for extension: {_extension}");
        var raw = await reader.ExtractAsync(_stream!, _fileName ?? $"stream{_extension}", options, cancellationToken).ConfigureAwait(false);
        FormatSignature.NoteDeclaredMismatch(raw, _extension, detected);
        EmptyExtraction.Note(raw, _stream!.CanSeek ? _stream.Length : null);
        return raw;
    }

    private async Task<RawContent> ExtractFromBytesAsync(ExtractOptions? options, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(_content!);
        var detected = FormatSignature.DetectBytes(_content!);
        var reader = _readerFactory.GetReader(_extension, detected)
            ?? throw new UnsupportedFileFormatException(_extension, $"No reader found for extension: {_extension}");
        var raw = await reader.ExtractAsync(stream, _fileName ?? $"content{_extension}", options, cancellationToken).ConfigureAwait(false);
        FormatSignature.NoteDeclaredMismatch(raw, _extension, detected);
        EmptyExtraction.Note(raw, _content!.Length);
        return raw;
    }

    #endregion

    #region Stage 2: Refine

    /// <inheritdoc/>
    public async Task RefineAsync(RefineOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();

        if (_state >= ProcessorState.Refined)
        {
            LogStageSkipped(_logger, "Refine");
            return;
        }

        // Auto-run previous stage if needed
        if (_state < ProcessorState.Extracted)
        {
            await ExtractAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        options ??= RefineOptions.Default;
        var sw = Stopwatch.StartNew();
        LogStartingStage(_logger, "refinement", FilePath);

        try
        {
            var raw = Result.Raw!;
            RefinedContent refined;

            // Delegate to IDocumentRefiner if available
            if (_documentRefiner != null)
            {
                refined = await _documentRefiner.RefineAsync(raw, options, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                // Fallback to internal refinement logic
                refined = await RefineInternalAsync(raw, options, cancellationToken).ConfigureAwait(false);
            }

            Result.Refined = refined;
            Result.Metrics.RefineDuration = sw.Elapsed;
            Result.Metrics.RefinedCharCount = refined.Text.Length;
            Result.Metrics.StructuresExtracted = refined.Structures.Count;

            _state = ProcessorState.Refined;
            LogRefined(_logger, raw.Text.Length, refined.Text.Length, refined.Structures.Count, sw.Elapsed.TotalSeconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            Fail("Refine");
            if (ex is FileFluxException)
            {
                throw;
            }

            throw new DocumentProcessingException(FilePath, $"Refinement failed: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Internal refinement logic used when no IDocumentRefiner is injected.
    /// </summary>
    private async Task<RefinedContent> RefineInternalAsync(RawContent raw, RefineOptions options, CancellationToken cancellationToken)
    {
        var refinedText = SourceSpanMarkers.Insert(raw.Text, raw.Spans);
        var structures = new List<StructuredElement>();

        // Step 1: Clean noise
        if (options.CleanNoise)
        {
            refinedText = MarkdownFences.Shielded(refinedText, CleanContent);
        }

        // Step 2: Convert to markdown if converter available
        if ((options.ConvertTablesToMarkdown || options.ConvertBlocksToMarkdown) && _markdownConverter != null)
        {
            // Convert the text as cleaned so far, not the raw content (which would undo Step 1).
            var markdownResult = await _markdownConverter.ConvertAsync(raw.WithText(refinedText), new MarkdownConversionOptions
            {
                PreserveHeadings = true,
                ConvertTables = true,
                PreserveLists = true,
                IncludeImagePlaceholders = true,
                DetectCodeBlocks = true,
                NormalizeWhitespace = true
            }, cancellationToken).ConfigureAwait(false);

            if (markdownResult.IsSuccess)
            {
                refinedText = markdownResult.Markdown;
            }
        }

        // Step 3: Extract structured elements
        if (options.ExtractStructures)
        {
            var extractedStructures = ExtractStructuredElements(refinedText);
            structures.AddRange(extractedStructures);
        }

        // Step 4: Text-level refinement via FluxCurator (Standard includes token optimization)
        var textRefineOptions = FluxCurator.Core.Domain.TextRefineOptions.Standard;
        refinedText = MarkdownFences.Shielded(refinedText, text => _textRefiner.Refine(text, textRefineOptions));
        (refinedText, var spans) = SourceSpanMarkers.Extract(refinedText, raw.Spans);

        // Build sections from text
        var sections = options.BuildSections ? BuildSections(refinedText) : [];

        return new RefinedContent
        {
            RawId = raw.Id,
            Text = refinedText,
            Sections = sections,
            Spans = spans,
            Structures = structures,
            Metadata = BuildMetadata(raw),
            Quality = new RefinementQuality
            {
                OriginalCharCount = raw.Text.Length,
                RefinedCharCount = refinedText.Length,
                StructureScore = structures.Count > 0 ? 0.8 : 0.5,
                CleanupScore = 0.7,
                RetentionScore = Math.Min(1.0, (double)refinedText.Length / raw.Text.Length),
                ConfidenceScore = 0.75
            },
            Info = new RefinementInfo
            {
                RefinerType = "StatefulDocumentProcessor",
                UsedLlm = options.UseLlm,
                Duration = TimeSpan.Zero
            }
        };
    }

    #endregion

    #region Stage 2.5: LLM Refine

    /// <inheritdoc/>
    public async Task LlmRefineAsync(LlmRefineOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();

        if (_state >= ProcessorState.LlmRefined)
        {
            LogStageSkipped(_logger, "LLM Refine");
            return;
        }

        // Auto-run previous stage if needed
        if (_state < ProcessorState.Refined)
        {
            await RefineAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        options ??= LlmRefineOptions.Default;
        var sw = Stopwatch.StartNew();
        LogStartingStage(_logger, "LLM refinement", FilePath);

        try
        {
            // If no improvements are enabled, skip LLM refinement
            if (!options.HasAnyImprovementEnabled)
            {
                LogLlmRefinementDisabled(_logger);
                Result.LlmRefined = LlmRefinedContent.FromRefinedContent(Result.Refined!);
                _state = ProcessorState.LlmRefined;
                return;
            }

            // Use ILlmRefiner if available
            if (_llmRefiner != null && _llmRefiner.IsAvailable)
            {
                Result.LlmRefined = options.Scope == LlmRefineScope.Pages
                    ? await PageScopedRefinement.RefineAsync(_llmRefiner, Result.Refined!, Result.Raw?.Quality.Pages ?? [],
                        options, cancellationToken).ConfigureAwait(false)
                    : await _llmRefiner.RefineAsync(Result.Refined!, options, cancellationToken).ConfigureAwait(false);
                Result.Metrics.LlmRefineDuration = sw.Elapsed;
                Result.Metrics.LlmRefineTokens = Result.LlmRefined.Info.InputTokens + Result.LlmRefined.Info.OutputTokens;

                _state = ProcessorState.LlmRefined;
                LogLlmRefined(_logger, Result.Refined!.Text.Length,
                    Result.LlmRefined.Text.Length,
                    Result.LlmRefined.Info.Improvements.Count,
                    sw.Elapsed.TotalSeconds);
                return;
            }

            // Fallback to passthrough if LLM service not available
            LogLlmRefinerNotAvailable(_logger);
            Result.LlmRefined = LlmRefinedContent.FromRefinedContent(Result.Refined!);
            Result.Metrics.LlmRefineDuration = sw.Elapsed;

            _state = ProcessorState.LlmRefined;
            LogLlmRefinePassthrough(_logger, sw.Elapsed.TotalSeconds);
        }
        catch (Exception ex) when ((ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) && (ex is not FileFluxException))
        {
            // On LLM failure, create passthrough result instead of failing the whole pipeline
            LogLlmRefinementFailed(_logger, ex);
            Result.LlmRefined = LlmRefinedContent.FromRefinedContent(Result.Refined!);
            Result.Metrics.LlmRefineDuration = sw.Elapsed;
            _state = ProcessorState.LlmRefined;
        }
    }

    #endregion

    #region Stage 3: Chunk

    /// <summary>
    /// What the chunk stage reads: the LLM-refined content when the LLM stage ran, otherwise the refined content —
    /// the contract of <see cref="IDocumentProcessor.ChunkAsync"/>. When an LLM rewrite changed the text but passed
    /// the rule-refined sections through (their offsets describe a different text), the sections are rebuilt from
    /// the text being chunked so heading paths stay aligned with chunk offsets.
    /// </summary>
    private static SourceLocation WithSpans(SourceLocation location, IReadOnlyList<SourceSpan> spans)
    {
        SourceSpanMarkers.Apply(location, spans);
        return location;
    }

    private RefinedContent ChunkSource()
    {
        var refined = Result.Refined!;
        if (Result.LlmRefined is not { } llm || ReferenceEquals(llm.Text, refined.Text) || llm.Text == refined.Text)
            return refined;

        var sections = ReferenceEquals(llm.Sections, refined.Sections) || llm.Sections.SequenceEqual(refined.Sections)
            ? (refined.Sections.Count > 0 ? BuildSections(llm.Text) : [])
            : llm.Sections.ToList();

        return new RefinedContent
        {
            Id = refined.Id,
            RawId = refined.RawId,
            Text = llm.Text,
            Topic = refined.Topic,
            Summary = refined.Summary,
            Keywords = refined.Keywords,
            Sections = sections,
            // Spans a page-scoped refinement re-expressed over its text; empty after a whole-document rewrite.
            Spans = llm.Spans,
            Structures = llm.Structures,
            Metadata = llm.Metadata,
            Quality = refined.Quality,
            Info = refined.Info,
            RefinedAt = llm.RefinedAt,
        };
    }

    /// <inheritdoc/>
    public async Task ChunkAsync(ChunkingOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();
        // Reject an unknown strategy before any stage runs — not after extraction and refinement have been paid for.
        ChunkingStrategyMap.ToFluxCurator(options?.Strategy);


        if (_state >= ProcessorState.Chunked)
        {
            LogStageSkipped(_logger, "Chunk");
            return;
        }

        // Auto-run previous stage if needed
        if (_state < ProcessorState.Refined)
        {
            await RefineAsync(null, cancellationToken).ConfigureAwait(false);
        }

        options ??= new ChunkingOptions();
        var sw = Stopwatch.StartNew();

        try
        {
            var refined = ChunkSource();
            LogStartingChunking(_logger, refined.Text.Length, options.Strategy, FilePath);

            if (string.IsNullOrWhiteSpace(refined.Text))
            {
                Result.Chunks = [];
                _state = ProcessorState.Chunked;
                return;
            }

            // Execute chunking via FluxCurator
            var fcOptions = ToFluxCuratorOptions(options);
            var chunker = CreateChunkerFor(options.Strategy, refined.Text, fcOptions);

            var fcChunks = await ChunkSizing.FinishAsync(
                await chunker.ChunkAsync(refined.Text, fcOptions, cancellationToken).ConfigureAwait(false), refined.Text, fcOptions, cancellationToken).ConfigureAwait(false);

            // Convert to FileFlux DocumentChunks from FluxCurator DocumentChunks.
            // Lift the heading level before the structural marker is stripped (no info loss),
            // then strip all internal markers so consumers receive clean content. This must use the
            // same single-source-of-truth helpers as FluxCuratorChunkAdapter so every chunk-producing
            // path (native IDocumentProcessor included) yields marker-free Content.
            // Section offsets are computed over refined.Text (DocumentRefiner.BuildSections), the
            // same text the chunker ran on, so chunk char offsets align with section offsets.
            var flatSections = SectionPathCalculator.Flatten(refined.Sections);

            var chunks = new List<DocumentChunk>(fcChunks.Count);
            foreach (var fc in fcChunks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                chunks.Add(ToChunk(fc, chunks.Count, chunker.StrategyName, refined, flatSections));
            }

            // Link structures to chunks
            LinkStructuresToChunks(chunks, refined.Structures, cancellationToken);

            Result.Chunks = chunks;
            Result.Metrics.ChunkDuration = sw.Elapsed;
            Result.Metrics.TotalChunks = chunks.Count;
            Result.Metrics.TotalTokens = chunks.Sum(c => c.Tokens);

            _state = ProcessorState.Chunked;
            LogCreatedChunks(_logger, chunks.Count, Result.Metrics.TotalTokens, sw.Elapsed.TotalSeconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            Fail("Chunk");
            if (ex is FileFluxException)
            {
                throw;
            }

            throw new DocumentProcessingException(FilePath, $"Chunking failed: {ex.Message}", ex);
        }
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<DocumentChunk> ChunkStreamAsync(
        ChunkingOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();
        // Reject an unknown strategy before any stage runs — not after extraction and refinement have been paid for.
        ChunkingStrategyMap.ToFluxCurator(options?.Strategy);

        // Auto-run previous stage if needed
        if (_state < ProcessorState.Refined)
        {
            await RefineAsync(null, cancellationToken).ConfigureAwait(false);
        }

        options ??= new ChunkingOptions();
        var sw = Stopwatch.StartNew();
        var refined = ChunkSource();
        LogStartingChunking(_logger, refined.Text.Length, options.Strategy, FilePath);

        if (string.IsNullOrWhiteSpace(refined.Text))
        {
            Result.Chunks = [];
            _state = ProcessorState.Chunked;
            yield break;
        }

        var fcOptions = ToFluxCuratorOptions(options);
        var chunker = CreateChunkerFor(options.Strategy, refined.Text, fcOptions);

        // Use ChunkAsync and yield results (IChunker doesn't have streaming)
        var fcChunks = await ChunkSizing.FinishAsync(
                await chunker.ChunkAsync(refined.Text, fcOptions, cancellationToken).ConfigureAwait(false), refined.Text, fcOptions, cancellationToken).ConfigureAwait(false);
        var chunks = new List<FileFlux.Core.DocumentChunk>();
        var idx = 0;
        var flatSections = SectionPathCalculator.Flatten(refined.Sections);

        foreach (var fc in fcChunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var chunk = ToChunk(fc, idx++, chunker.StrategyName, refined, flatSections);
            chunks.Add(chunk);
            yield return chunk;
        }

        Result.Chunks = chunks;
        Result.Metrics.ChunkDuration = sw.Elapsed;
        Result.Metrics.TotalChunks = chunks.Count;
        Result.Metrics.TotalTokens = chunks.Sum(c => c.Tokens);

        _state = ProcessorState.Chunked;
    }

    #endregion

    #region Stage 4: Enrich

    /// <inheritdoc/>
    public async Task EnrichAsync(EnrichOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfFailed();

        if (_state >= ProcessorState.Enriched)
        {
            LogStageSkipped(_logger, "Enrich");
            return;
        }

        // Auto-run previous stage if needed
        if (_state < ProcessorState.Chunked)
        {
            await ChunkAsync(null, cancellationToken).ConfigureAwait(false);
        }

        options ??= EnrichOptions.Default;
        var sw = Stopwatch.StartNew();
        LogStartingStage(_logger, "enrichment", FilePath);

        try
        {
            var chunks = Result.Chunks!.ToList();

            if (chunks.Count == 0)
            {
                Result.Graph = new DocumentGraph { DocumentId = Result.DocumentId };
                _state = ProcessorState.Enriched;
                return;
            }

            // Delegate to IDocumentEnricher if available
            if (_documentEnricher != null)
            {
                var enrichResult = await _documentEnricher.EnrichAsync(
                    chunks,
                    Result.Refined!,
                    options,
                    cancellationToken).ConfigureAwait(false);

                // Apply enrichment results back to chunks
                ApplyEnrichmentResults(chunks, enrichResult);

                // Set graph from enrichment result
                Result.Graph = enrichResult.Graph ?? new DocumentGraph { DocumentId = Result.DocumentId };
                Result.Metrics.GraphNodes = Result.Graph.NodeCount;
                Result.Metrics.GraphEdges = Result.Graph.EdgeCount;
                Result.Metrics.EnrichDuration = sw.Elapsed;

                _state = ProcessorState.Enriched;
                LogEnriched(_logger, chunks.Count, Result.Graph.NodeCount, Result.Graph.EdgeCount, sw.Elapsed.TotalSeconds);
                return;
            }

            // Fallback to internal enrichment logic
            await EnrichInternalAsync(chunks, options, cancellationToken).ConfigureAwait(false);

            Result.Metrics.EnrichDuration = sw.Elapsed;
            _state = ProcessorState.Enriched;
            LogEnriched(_logger, chunks.Count, Result.Graph!.NodeCount, Result.Graph.EdgeCount, sw.Elapsed.TotalSeconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            Fail("Enrich");
            if (ex is FileFluxException)
            {
                throw;
            }

            throw new DocumentProcessingException(FilePath, $"Enrichment failed: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Internal enrichment logic used when no IDocumentEnricher is injected.
    /// </summary>
    private async Task EnrichInternalAsync(List<DocumentChunk> chunks, EnrichOptions options, CancellationToken cancellationToken)
    {
        // Step 1: LLM enrichment (if available)
        if (_improverServices != null)
        {
            await EnrichWithLlmAsync(chunks, options, cancellationToken).ConfigureAwait(false);
        }

        // Step 2: Build graph
        if (options.BuildGraph)
        {
            var graph = BuildDocumentGraph(chunks);
            Result.Graph = graph;
            Result.Metrics.GraphNodes = graph.NodeCount;
            Result.Metrics.GraphEdges = graph.EdgeCount;
        }
        else
        {
            Result.Graph = new DocumentGraph { DocumentId = Result.DocumentId };
        }
    }

    /// <summary>
    /// Apply enrichment results back to DocumentChunks.
    /// </summary>
    private static void ApplyEnrichmentResults(List<DocumentChunk> chunks, EnrichmentResult enrichResult)
    {
        foreach (var enrichedChunk in enrichResult.Chunks)
        {
            var chunk = chunks.FirstOrDefault(c => c.Id == enrichedChunk.Chunk.Id);
            if (chunk == null) continue;

            if (!string.IsNullOrEmpty(enrichedChunk.Summary))
                chunk.Props[ChunkPropsKeys.EnrichedSummary] = enrichedChunk.Summary;

            if (enrichedChunk.Keywords != null && enrichedChunk.Keywords.Count > 0)
                chunk.Props[ChunkPropsKeys.EnrichedKeywords] = enrichedChunk.KeywordList;

            if (!string.IsNullOrEmpty(enrichedChunk.ContextualText))
                chunk.Props[ChunkPropsKeys.EnrichedContextualText] = enrichedChunk.ContextualText;

            if (enrichedChunk.Topics != null && enrichedChunk.Topics.Count > 0)
                chunk.Props["topics"] = enrichedChunk.Topics;
        }
    }

    private async Task EnrichWithLlmAsync(List<DocumentChunk> chunks, EnrichOptions options, CancellationToken cancellationToken)
    {
        if (_improverServices == null) return;

        var improverChunks = chunks.Select(c => new FluxImprover.Models.Chunk
        {
            Id = c.Id.ToString(),
            Content = c.Content,
            Metadata = c.Props
        }).ToList();

        // Enrichment via FluxImprover
        if (options.GenerateSummaries || options.ExtractKeywords)
        {
            var enrichmentOptions = new FluxImprover.Options.EnrichmentOptions();
            var enrichedChunks = await _improverServices.ChunkEnrichment
                .EnrichBatchAsync(improverChunks, enrichmentOptions, cancellationToken)
                .ConfigureAwait(false);

            for (int i = 0; i < chunks.Count && i < enrichedChunks.Count; i++)
            {
                if (options.GenerateSummaries && enrichedChunks[i].Summary != null)
                    chunks[i].Props[ChunkPropsKeys.EnrichedSummary] = enrichedChunks[i].Summary!;
                if (options.ExtractKeywords && enrichedChunks[i].Keywords != null)
                    chunks[i].Props[ChunkPropsKeys.EnrichedKeywords] = enrichedChunks[i].Keywords!;
            }
        }

        // Contextual retrieval
        if (options.AddContextualText && Result.Raw != null)
        {
            var contextualChunks = await _improverServices.ContextualEnrichment
                .EnrichBatchAsync(improverChunks, Result.Raw.Text, null, cancellationToken)
                .ConfigureAwait(false);

            for (int i = 0; i < chunks.Count && i < contextualChunks.Count; i++)
            {
                chunks[i].Props[ChunkPropsKeys.EnrichedContextualText] = contextualChunks[i].GetContextualizedText();
            }
        }
    }

    #endregion

    #region Convenience Methods

    /// <inheritdoc/>
    public async Task ProcessAsync(ProcessingOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= ProcessingOptions.Default;
        // Reject an unknown strategy before any stage runs — not after extraction and refinement have been paid for.
        ChunkingStrategyMap.ToFluxCurator(options.Chunking?.Strategy);


        await ExtractAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await RefineAsync(options.Refine, cancellationToken).ConfigureAwait(false);

        if (options.IncludeLlmRefine)
        {
            await LlmRefineAsync(options.LlmRefine, cancellationToken).ConfigureAwait(false);
        }

        await ChunkAsync(options.Chunking, cancellationToken).ConfigureAwait(false);

        if (options.IncludeEnrich)
        {
            await EnrichAsync(options.Enrich, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<DocumentChunk> ProcessStreamAsync(
        ProcessingOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        options ??= ProcessingOptions.Default;
        // Reject an unknown strategy before any stage runs — not after extraction and refinement have been paid for.
        ChunkingStrategyMap.ToFluxCurator(options.Chunking?.Strategy);


        await ExtractAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await RefineAsync(options.Refine, cancellationToken).ConfigureAwait(false);

        if (options.IncludeLlmRefine)
        {
            await LlmRefineAsync(options.LlmRefine, cancellationToken).ConfigureAwait(false);
        }

        await foreach (var chunk in ChunkStreamAsync(options.Chunking, cancellationToken))
        {
            yield return chunk;
        }

        if (options.IncludeEnrich)
        {
            await EnrichAsync(options.Enrich, cancellationToken).ConfigureAwait(false);
        }
    }

    #endregion

    #region Helper Methods

    private static string CleanContent(string text)
    {
        // Remove artificial paragraph headings
        text = System.Text.RegularExpressions.Regex.Replace(
            text,
            @"^#{1,6}\s*Paragraph\s+\d+\s*$",
            "",
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Clean whitespace
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\n{3,}", "\n\n");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"[ \t]{2,}", " ");

        return text.Trim();
    }

    private static List<StructuredElement> ExtractStructuredElements(string text)
    {
        var structures = new List<StructuredElement>();

        // Extract code blocks
        var codeBlockPattern = @"```(\w+)?\s*\n([\s\S]*?)```";
        var codeMatches = System.Text.RegularExpressions.Regex.Matches(text, codeBlockPattern);
        foreach (System.Text.RegularExpressions.Match match in codeMatches)
        {
            var language = match.Groups[1].Value;
            var code = match.Groups[2].Value.Trim();
            var codeData = new CodeBlockData
            {
                Language = string.IsNullOrEmpty(language) ? "text" : language,
                Content = code
            };

            structures.Add(new StructuredElement
            {
                Type = StructureType.Code,
                Caption = $"Code block ({codeData.Language})",
                Data = StructureJsonContext.ToElement(codeData),
                Location = new StructureLocation
                {
                    StartChar = match.Index,
                    EndChar = match.Index + match.Length
                }
            });
        }

        // Extract markdown tables
        var tablePattern = @"^\|.+\|\s*\n\|[-:\s|]+\|\s*\n(\|.+\|\s*\n)+";
        var tableMatches = System.Text.RegularExpressions.Regex.Matches(text, tablePattern, System.Text.RegularExpressions.RegexOptions.Multiline);
        foreach (System.Text.RegularExpressions.Match match in tableMatches)
        {
            var tableData = ParseMarkdownTable(match.Value);
            if (tableData.Count > 0)
            {
                structures.Add(new StructuredElement
                {
                    Type = StructureType.Table,
                    Caption = "Markdown table",
                    Data = StructureJsonContext.ToElement(tableData),
                    Location = new StructureLocation
                    {
                        StartChar = match.Index,
                        EndChar = match.Index + match.Length
                    }
                });
            }
        }

        return structures;
    }

    private static List<Dictionary<string, string>> ParseMarkdownTable(string tableText)
    {
        var lines = tableText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 3) return [];

        var headers = lines[0].Split('|', StringSplitOptions.RemoveEmptyEntries)
            .Select(h => h.Trim())
            .ToArray();

        var rows = new List<Dictionary<string, string>>();
        for (int i = 2; i < lines.Length; i++)
        {
            var cells = lines[i].Split('|', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim())
                .ToArray();

            var row = new Dictionary<string, string>();
            for (int j = 0; j < Math.Min(headers.Length, cells.Length); j++)
            {
                row[headers[j]] = cells[j];
            }
            rows.Add(row);
        }

        return rows;
    }

    private static List<Section> BuildSections(string text) =>
        SectionPathCalculator.BuildSections(text);

    private static DocumentMetadata BuildMetadata(RawContent raw)
    {
        return FrontMatter.Apply(new DocumentMetadata
        {
            FileName = raw.File.Name,
            FileType = raw.File.Extension.TrimStart('.').ToUpperInvariant(),
            FileSize = raw.File.Size,
            Title = DocumentTitle.Of(raw),
            CreatedAt = raw.File.CreatedAt,
            ModifiedAt = raw.File.ModifiedAt
        }, raw);
    }

    private static void LinkStructuresToChunks(List<DocumentChunk> chunks, IReadOnlyList<StructuredElement> structures, CancellationToken cancellationToken)
    {
        foreach (var structure in structures)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var startChar = structure.Location.StartChar;
            var chunk = chunks.FirstOrDefault(c =>
                c.Location.StartChar <= startChar && c.Location.EndChar >= startChar);

            if (chunk != null)
            {
                ((StructuredElement)structure).SourceChunkId = chunk.Id;
            }
        }
    }

    private DocumentGraph BuildDocumentGraph(List<DocumentChunk> chunks)
    {
        var nodes = new List<ChunkNode>();
        var edges = new List<ChunkEdge>();

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var node = new ChunkNode
            {
                ChunkId = chunk.Id,
                Index = i,
                Summary = chunk.EnrichedSummary,
                Keywords = chunk.EnrichedKeywords?.ToList() ?? [],
                SectionPath = chunk.Location.HeadingPath,
                Position = new ChunkPosition
                {
                    Sequence = i,
                    PreviousId = i > 0 ? chunks[i - 1].Id : null,
                    NextId = i < chunks.Count - 1 ? chunks[i + 1].Id : null,
                    Depth = chunk.Location.HeadingPath.Count
                }
            };
            nodes.Add(node);

            // Sequential edges
            if (i > 0)
            {
                edges.Add(new ChunkEdge
                {
                    SourceId = chunks[i - 1].Id,
                    TargetId = chunk.Id,
                    Type = EdgeType.Sequential,
                    Weight = 1.0,
                    Label = "follows"
                });
            }
        }

        return new DocumentGraph
        {
            DocumentId = Result.DocumentId,
            Nodes = nodes,
            Edges = edges
        };
    }

    /// <summary>
    /// Creates the chunker for the requested strategy, resolving <c>Auto</c> to a concrete
    /// strategy by content analysis (FluxCurator's ChunkingStrategyResolver — same behavior
    /// as the IFluxCurator orchestrator path). Without this, Auto silently degraded to the
    /// factory's Sentence fallback.
    /// </summary>
    /// <summary>
    /// A FileFlux chunk from a FluxCurator chunk — one conversion for <see cref="ChunkAsync"/> and
    /// <see cref="ChunkStreamAsync"/>. Two copies had drifted: the streaming one set no <see cref="SourceMetadataInfo"/>
    /// at all, and neither carried the language the chunker segmented with, so every chunk reported the default "en".
    /// The heading level is lifted before the structural markers are stripped (no information lost).
    /// </summary>
    // The fenced blocks of the refined text, found once for all the chunks cut from it (not once per chunk).
    private (string Text, IReadOnlyList<(int Start, int End)> Ranges)? _fenceRanges;

    private IReadOnlyList<(int Start, int End)> FenceRangesOf(string text)
    {
        if (_fenceRanges is not { } cached || !ReferenceEquals(cached.Text, text))
        {
            cached = (text, FluxCuratorChunkAdapter.FenceRanges(text));
            _fenceRanges = cached;
        }

        return cached.Ranges;
    }

    private FileFlux.Core.DocumentChunk ToChunk(
        FluxCurator.Core.Domain.DocumentChunk fc,
        int index,
        string strategyName,
        RefinedContent refined,
        List<Section> flatSections)
    {
        var headingLevel = FluxCuratorChunkAdapter.TryExtractHeadingLevel(fc.Content);
        var headingPath = SectionPathCalculator.CalculateHeadingPath(
            flatSections, fc.Location.StartPosition, fc.Location.EndPosition);
        var sourceInfo = new SourceMetadataInfo
        {
            SourceId = Result.DocumentId.ToString(),
            SourceType = refined.Metadata.FileType ?? "unknown",
            Title = refined.Metadata.Title ?? refined.Metadata.FileName,
            FilePath = FilePath
        };
        if (!string.IsNullOrEmpty(fc.Metadata.LanguageCode))
        {
            sourceInfo.Language = fc.Metadata.LanguageCode;
            sourceInfo.LanguageConfidence = 1.0;
        }

        var chunk = new FileFlux.Core.DocumentChunk
        {
            RawId = Result.Raw!.Id,
            Content = FluxCuratorChunkAdapter.StripInternalMarkers(
                fc.Content, FluxCuratorChunkAdapter.IsPartOfCutFence(FenceRangesOf(refined.Text), fc)),
            ChunkIndex = index,
            Tokens = fc.Metadata.EstimatedTokenCount,
            Strategy = strategyName,
            Location = WithSpans(new SourceLocation
            {
                StartChar = fc.Location.StartPosition,
                EndChar = fc.Location.EndPosition,
                HeadingPath = headingPath,
                Section = headingPath.Count > 0 ? headingPath[^1] : null
            }, refined.Spans),
            Metadata = refined.Metadata,
            SourceInfo = sourceInfo
        };

        // What the chunker recorded about the chunk (a table piece's table_* keys, for instance) travels with it, as it
        // does through FluxCuratorChunkAdapter.
        if (fc.Metadata.Custom is { Count: > 0 } custom)
        {
            foreach (var (key, value) in custom)
                chunk.Props[key] = value;
        }

        if (headingLevel is int level)
        {
            chunk.Props[ChunkPropsKeys.HierarchyHeadingLevel] = level;
        }
        if (headingPath.Count > 0)
        {
            chunk.Props[ChunkPropsKeys.HierarchyPath] = string.Join(" > ", headingPath);
        }

        return chunk;
    }

    /// <summary>
    /// The FluxCurator options for <paramref name="options"/> — one mapping for <see cref="ChunkAsync"/> and
    /// <see cref="ChunkStreamAsync"/>. Two copies had drifted: the streaming one passed only the three sizes, and neither
    /// passed <see cref="ChunkingOptions.LanguageCode"/>, so the segmentation profile was always auto-detected.
    /// </summary>
    private static FluxCuratorChunkOptions ToFluxCuratorOptions(ChunkingOptions options) => new()
    {
        MaxChunkSize = options.MaxChunkSize,
        MinChunkSize = options.MinChunkSize,
        OverlapSize = options.OverlapSize,
        TargetChunkSize = options.MaxChunkSize / 2,
        LanguageCode = options.LanguageCode is null or "auto" ? null : options.LanguageCode,
        PreserveParagraphs = options.PreserveParagraphs,
        PreserveSentences = options.PreserveSentences,
        EnableChunkBalancing = options.EnableChunkBalancing
    };

    private IChunker CreateChunkerFor(string strategy, string text, FluxCuratorChunkOptions fcOptions)
    {
        var fcStrategy = ChunkingStrategyMap.ToFluxCurator(strategy);
        if (fcStrategy == FluxCuratorStrategy.Auto)
        {
            fcOptions.Strategy = FluxCuratorStrategy.Auto;
            fcStrategy = FluxCurator.Core.Infrastructure.Chunking.ChunkingStrategyResolver.Resolve(text, fcOptions);
            LogAutoStrategyResolved(_logger, fcStrategy);
        }

        return _chunkerFactory.CreateChunker(fcStrategy);
    }


    private void Fail(string stage)
    {
        _state = ProcessorState.Failed;
        _failedStage = stage;
    }

    /// <summary>
    /// A processor whose stage failed has no result for the later stages: reusing it throws instead of returning an
    /// empty result (every stage would otherwise see a state past its own and skip itself).
    /// </summary>
    private void ThrowIfFailed()
    {
        if (_state == ProcessorState.Failed)
        {
            throw new InvalidOperationException(
                $"The processor failed during the {_failedStage} stage and has no result to continue from. " +
                "Create a new processor to process the document again.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            _state = ProcessorState.Disposed;
            throw new ObjectDisposedException(nameof(StatefulDocumentProcessor));
        }
    }

    #endregion

    #region LoggerMessage

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Stage} already completed, skipping")]
    private static partial void LogStageSkipped(ILogger logger, string stage);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Starting {Stage}: {FilePath}")]
    private static partial void LogStartingStage(ILogger logger, string stage, string filePath);

    [LoggerMessage(Level = LogLevel.Information, Message = "Extracted {CharCount} chars from {FileName} in {Duration:F2}s")]
    private static partial void LogExtracted(ILogger logger, int charCount, string fileName, double duration);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Extraction warning for {FileName}: {Warning}")]
    private static partial void LogExtractionWarning(ILogger logger, string fileName, string warning);

    [LoggerMessage(Level = LogLevel.Information, Message = "Refined {OriginalChars} -> {RefinedChars} chars, {StructureCount} structures in {Duration:F2}s")]
    private static partial void LogRefined(ILogger logger, int originalChars, int refinedChars, int structureCount, double duration);

    [LoggerMessage(Level = LogLevel.Debug, Message = "LLM refinement disabled via options, skipping")]
    private static partial void LogLlmRefinementDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "LLM Refined {OriginalChars} -> {RefinedChars} chars, {Improvements} improvements in {Duration:F2}s")]
    private static partial void LogLlmRefined(ILogger logger, int originalChars, int refinedChars, int improvements, double duration);

    [LoggerMessage(Level = LogLevel.Debug, Message = "LLM refiner not available, creating passthrough result")]
    private static partial void LogLlmRefinerNotAvailable(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "LLM Refine stage completed (passthrough) in {Duration:F2}s")]
    private static partial void LogLlmRefinePassthrough(ILogger logger, double duration);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LLM refinement failed, creating passthrough result")]
    private static partial void LogLlmRefinementFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Information, Message = "Chunking {TextChars} chars, strategy {Strategy}: {FilePath}")]
    private static partial void LogStartingChunking(ILogger logger, int textChars, string strategy, string filePath);

    [LoggerMessage(Level = LogLevel.Information, Message = "Auto strategy resolved to {ResolvedStrategy} by content analysis")]
    private static partial void LogAutoStrategyResolved(ILogger logger, FluxCuratorStrategy resolvedStrategy);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created {ChunkCount} chunks, {TotalTokens} tokens in {Duration:F2}s")]
    private static partial void LogCreatedChunks(ILogger logger, int chunkCount, int totalTokens, double duration);

    [LoggerMessage(Level = LogLevel.Information, Message = "Enriched {ChunkCount} chunks, graph: {NodeCount} nodes, {EdgeCount} edges in {Duration:F2}s")]
    private static partial void LogEnriched(ILogger logger, int chunkCount, int nodeCount, int edgeCount, double duration);

    #endregion

    #region IDisposable / IAsyncDisposable

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _state = ProcessorState.Disposed;
        Result.Clear();
        _stream?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _state = ProcessorState.Disposed;
        Result.Clear();
        if (_stream != null)
        {
            await _stream.DisposeAsync().ConfigureAwait(false);
        }
    }

    #endregion
}
