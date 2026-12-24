using System.Reflection;
using Iyu.Conventions.Testing;
using Xunit;

namespace FileFlux.Tests;

/// <summary>
/// Every public option in this library is read by the library. An option nothing reads is a promise it does not keep:
/// a caller sets it, and nothing changes and nothing is reported. The roster fails both ways — a new unread option,
/// and a listed one that has since been wired — so each change is recorded on purpose.
/// </summary>
public class OptionsReachabilityRosterTests
{
    internal static readonly Assembly[] Libraries =
    [
        Assembly.Load("FileFlux"),
        Assembly.Load("FileFlux.Core"),
        Assembly.Load("FileFlux.Providers.LMSupply"),
    ];

    /// <summary>
    /// Options accepted as unread today. Shrink this list; never grow it silently.
    /// <para>
    /// Opening baseline (2026-09-20): 58 unread public options across 15 types, recorded as found rather than
    /// as judged - none has been investigated, so none carries a reason of its own. Recording them is what makes
    /// the gate start green and makes the *next* unread option a failure instead of silently joining a crowd.
    /// </para>
    /// <para>
    /// The assembly list above must cover every assembly this repository ships. Scanning only the main one
    /// reports options that a sibling assembly reads as unread - that mistake inflated an early baseline elsewhere threefold.
    /// </para>
    /// </summary>
    private static readonly Dictionary<string, string[]> KnownUnread = new()
    {
        // Verdicts: A = no implementation anywhere,
        // B = the feature is driven by another type's member, C = a same-class duplicate, D = a hard-coded literal
        // sits where the option should be read. Six D entries were wired in 0.24.2 and left this list.
        // 0.25.0 verdicts for what used to be here — A = no implementation anywhere, B = another
        // member drives it, C = a same-class duplicate, D = a literal sits where the option should be read:
        // ChunkingOptions: MaxHeaderParagraphLength/MaxHeaderParagraphs/SeparateDocumentHeader/MaxHeadingLevel/
        //   StrategyOptions A — removed (CustomProperties is the one bag; MarkdownConversionOptions.MaxHeadingLevel is a
        //   different, read concept). DeduplicateOverlaps/RecognizeKoreanSectionMarkers B — removed.
        // ExtractOptions: ExtractTables/DetectBlockTypes/PreserveCoordinates/MinTableConfidence/CustomOptions A — removed
        //   (no reader filled RawContent.Tables/Blocks then; since 0.41.0 readers fill Tables from parser structure). ExtractImages/MaxImageSize wired 0.24.2 (ImageExtractionPolicy).
        // GraphBuildOptions.IncludeReferenceEdges A (three edge builders, none for Reference) — removed.
        // LlmRefineOptions: VerboseLogging A — removed. CustomInstructions/DocumentType/TargetLanguage are CONTRACT
        //   members: a consumer's own ILlmRefiner may read them (FluxIndex carried one that did, and removed it as dead code);
        //   this repository's own LlmRefiner did not (D) — wired in 0.25.0 (ContextRules). MaxTokens/Temperature wired 0.25.0.
        // MetadataEnrichmentOptions.EnableAdaptiveSampling A — removed (ExtractionStrategy is the sampling knob).
        // ParsingOptions.Extra A — removed. RefineOptions.LlmModel/MaxLlmTokens A (DocumentRefiner calls no LLM) — removed.
        // The document cache options' MinHitRatio A (no hit ratio is computed) — removed; the cache service and its
        //   options were later removed whole (nothing used them).
        // DocumentParsingOptions.CustomSettings/StructuringLevel (+ enum) A — removed (BasicDocumentParser has one prompt).
        // ImageToTextOptions.CustomOptions A — removed (no implementation in the tree reads it, unlike Language).
        // LMSupplyOptions.AutoSelectMultilingualModel A — removed with GetEmbeddingModelForLanguage (no callers); the CLI
        //   set it to true and never got a per-language model (one index = one vector space, by design).
        // Types removed whole: LateChunkingOptions, HierarchicalEnrichmentOptions, EmbeddingOptions (+ PoolingStrategy).
        //
        // Still here, each with its reason:
        // ExtractOptions.PageRange D — PdfDocumentReader's ExtractPerPage all-pages loop + whole-document fast path;
        //   needs a multi-page PDF fixture to wire with a fact.
        ["FileFlux.Core.ExtractOptions"] = ["PageRange"],
        // ImageToTextOptions.Language D — a contract member the consumer's IImageToTextService reads (the CLI's three
        // vision providers do); the library's five call sites pass the literal "auto" where a pipeline knob would be, and
        // the shipped LMSupply OCR takes its hint from LMSupplyOptions.OcrLanguageHint at load time (knob design open).
        // ImageToTextOptions.PageNumber D — likewise for the consumer's service (which page a render or picture is from).
        ["FileFlux.ImageToTextOptions"] = ["Language", "PageNumber"],
    };

    /// <summary>
    /// The other direction (Iyu.Conventions.Testing 0.7.0): <c>ImageToTextOptions</c> is also the request the pipeline fills
    /// for an <c>IImageToTextService</c> (DocumentProcessor, ImageDescriptions, PageVisionReading). The fields it never sets
    /// reach a service only from a caller that invokes the service directly - the pipeline has no knob for them.
    /// </summary>
    [Fact]
    public void ImageRequestFields_ThePipelineNeverSends_AreKnown()
    {
        var report = OutboundAssignment.Scan(Libraries, t => t == typeof(FileFlux.ImageToTextOptions));

        // An empty or partial roster also matches a scan that found no request type.
        Assert.Equal([typeof(FileFlux.ImageToTextOptions)], report.OutboundTypes);
        Assert.Contains("FileFlux.ImageToTextOptions.ExtractStructure", report.Assigned);
        report.ShouldMatchRoster(new Dictionary<string, string[]>
        {
            // CustomPrompt is honoured by ImageExtractionPromptBuilder and ExtractMetadata by the LMSupply OCR and captioner
            // services, for a direct caller. The pipeline sends their defaults; a pipeline knob is for the first consumer that
            // asks for one.
            ["FileFlux.ImageToTextOptions"] = ["CustomPrompt", "ExtractMetadata"],
        });
    }

    [Fact]
    public void EveryPublicOption_IsRead() =>
        OptionsReachability.Scan(Libraries, OptionsTypes.WithNestedSettings(Libraries, OptionsTypes.NamedWith("Options", "Config")))
            .ShouldMatchRoster(KnownUnread);
}
