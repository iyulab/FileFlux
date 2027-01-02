# FileFlux

> .NET document processing library for RAG systems

[![NuGet](https://img.shields.io/nuget/v/FileFlux.svg)](https://www.nuget.org/packages/FileFlux)
[![Downloads](https://img.shields.io/nuget/dt/FileFlux.svg)](https://www.nuget.org/packages/FileFlux)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-purple)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

## Overview

FileFlux is a .NET library that transforms various document formats into optimized chunks for RAG (Retrieval-Augmented Generation) systems. Built on high-performance Rust FFI libraries for document parsing.

### Key Features

- **5-Stage Stateful Pipeline**: Extract → Rule-Refine → LLM-Refine → Chunk → Enrich
- **Native Document Readers**: Rust FFI-based readers (Unpdf, Undoc, Unhwp). The native binaries ship inside the parser NuGet packages, pinned per FileFlux release; nothing is downloaded at run time
- **Multiple Document Formats**: PDF, DOCX, XLSX, PPTX, HWP, HWPX, Markdown, HTML, TXT, JSON, CSV
- **Chunking Strategies**: Auto, Sentence, Paragraph, Token, Hierarchical, Semantic (`ChunkingStrategies` — see [Chunking Strategies](#chunking-strategies)); no chunk is over `MaxChunkSize` tokens, a single long table row aside
- **Interface-Driven AI**: Define AI service interfaces, implement with your preferred provider
- **Document Graph**: Inter-chunk relationship tracking with sequential, hierarchical, and semantic edges
- **Structural Metadata**: HeadingPath, page numbers, ContextDependency scores for enhanced RAG
- **Language Detection**: Automatic language detection using NTextCat (Hangul/Kana/Han by script); text too short to tell apart (a few words) is `unknown` rather than a guess, and the confidence rises with the evidence (a sentence is about 0.6, a paragraph 0.8-0.97)
- **Document Metadata Extraction** (standalone service, not a pipeline stage): `AIMetadataEnricher` — `EnrichAsync(content, MetadataSchema)` returns topics, keywords, a description and schema-specific fields (General, ProductManual, TechnicalDoc) through your `IDocumentAnalysisService`, with a rule-based fallback and a content cache. Construct it with a `RuleBasedMetadataExtractor` and an `IMemoryCache` and call it on the text you want described
- **IEnrichedChunk Interface**: Standardized interface for RAG system integration
- **Extensible Architecture**: Interface-based design for easy customization
- **Async Processing**: chunk-by-chunk enumeration (`ProcessStreamAsync`) and parallel batch processing
- **Trimmed, Native AOT and file-based apps**: `FileFlux.Core` and `FileFlux` are `IsAotCompatible` — nothing in them needs reflection-based JSON. `FileSystemOutputWriter` (the CLI's disk output) writes UTF-8 JSON without a byte order mark; a `Props` value of a type it does not know is serialized by reflection where the app allows it and written as its `ToString()` text where it does not

## Installation

### Full RAG Pipeline
```bash
dotnet add package FileFlux
```

### Extraction Only (Minimal Dependencies)
```bash
dotnet add package FileFlux.Core
```

**Package Comparison**:
| Feature | FileFlux.Core | FileFlux |
|---------|---------------|----------|
| Document Readers (PDF, DOCX, etc.) | ✅ | ✅ |
| Core Interfaces & Models | ✅ | ✅ |
| AI Service Interfaces (`IDocumentAnalysisService`, `IImageToTextService`, `IAudioToTextService`) | ❌ | ✅ |
| Chunking Strategies | ❌ | ✅ |
| FluxCurator & FluxImprover | ❌ | ✅ |
| DocumentProcessor | ❌ | ✅ |
| Use Case | Custom chunking | Full RAG pipeline |

`FileFlux.Providers.LMSupply` adds local AI implementations of those interfaces ([below](#local-ai-with-lmsupply-v0200)), and
`FileFlux.CLI` is a command-line tool over the same pipeline (`dotnet tool install -g FileFlux.CLI`).

## Quick Start

### Basic Usage

`AddFileFlux()` registers an `IDocumentProcessorFactory`. A processor handles one document: create it from a path (or a
`Stream`/`byte[]` with its extension), run the pipeline, and read the chunks from `Result` — which is itself the chunk
sequence.

```csharp
using FileFlux;
using FileFlux.Core;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddFileFlux();   // no logger or AI service required
using var provider = services.BuildServiceProvider();

var factory = provider.GetRequiredService<IDocumentProcessorFactory>();
await using var processor = factory.Create("document.pdf");

await processor.ProcessAsync();   // Extract → Refine → (LLM refine, skipped without an AI service) → Chunk

foreach (var chunk in processor.Result)
{
    Console.WriteLine($"Chunk {chunk.ChunkIndex}: {chunk.Content}");
}
```

Without a container, `DocumentProcessorFactoryBuilder.CreateDefault().Build()` gives the same factory `AddFileFlux()` registers (kept equal by a test); `With…` methods replace a part (`WithLlmRefiner`, `WithDocumentEnricher`, `WithLoggerFactory`, …).

> **Clean chunk content.** Before a chunk is surfaced, FileFlux removes **all HTML comments**
> (`<!-- ... -->`) from `chunk.Content`. This covers the internal structural markers FileFlux emits and
> consumes during boundary detection (`<!-- HEADING_START:H2 -->`, `<!-- TABLE_START -->`,
> `<!-- DOCUMENT_IMAGES_START -->`, etc.), so consumers no longer need their own marker-removal step.
> Note that any HTML comment authored in your source document is also stripped from chunk content. When a
> chunk begins with a heading marker, its level (1-6) is preserved in
> `chunk.Props[ChunkPropsKeys.HierarchyHeadingLevel]`.
>
> Markdown **link reference definitions** (`[label]: https://…`) are likewise excluded from chunk
> content — they are document metadata, not body text. The referencing link keeps its display text and
> resolved target inline, so no content is lost.
>
> _Known limitation:_ if a chunker splits a marker across a chunk boundary (e.g. `<!-- HEADING_ST` |
> `ART:H1 -->`), neither half matches and both leak — identical to a downstream `<!--.*?-->` regex.

### Streaming Processing

`ProcessStreamAsync` runs extraction, refinement and chunking, then yields the chunks one at a time. The stages are not incremental, so the first chunk arrives once chunking is done; enumerate to handle chunks one by one (for example, embed each as you read it). `Result.Chunks` holds all of them once the enumeration ends.

```csharp
var factory = provider.GetRequiredService<IDocumentProcessorFactory>();
await using var processor = factory.Create("document.pdf");

await foreach (var chunk in processor.ProcessStreamAsync())
{
    Console.WriteLine($"Chunk {chunk.ChunkIndex}: {chunk.Content.Length} chars");
}
```

### Chunking Options

```csharp
var factory = provider.GetRequiredService<IDocumentProcessorFactory>();
await using var processor = factory.Create("document.pdf");

await processor.ProcessAsync(new ProcessingOptions
{
    Chunking = new ChunkingOptions
    {
        Strategy = ChunkingStrategies.Auto,   // see Chunking Strategies below
        MaxChunkSize = 512,                   // maximum chunk size (default 1024)
        OverlapSize = 64                      // overlap between chunks (default 128)
    }
});
```

### Stateful Pipeline (v0.9.0+)

The new stateful pipeline provides explicit control over each processing stage:

```csharp
using FileFlux.Core;

// Create processor via factory
var factory = provider.GetRequiredService<IDocumentProcessorFactory>();
using var processor = factory.Create("document.pdf");

// Execute stages explicitly
await processor.ExtractAsync();     // Stage 1: Raw content extraction
await processor.RefineAsync();      // Stage 2: Rule-based text cleaning
await processor.LlmRefineAsync();   // Stage 3: LLM-powered refinement (optional)
await processor.ChunkAsync();       // Stage 4: Content chunking
await processor.EnrichAsync();      // Stage 5: LLM-powered enrichment (optional)

// Access results at each stage
Console.WriteLine($"State: {processor.State}");
Console.WriteLine($"Raw text length: {processor.Result.Raw?.Text.Length}");
Console.WriteLine($"Sections found: {processor.Result.Refined?.Sections.Count}");
Console.WriteLine($"Chunks created: {processor.Result.Chunks?.Count}");

// Or run full pipeline at once
await processor.ProcessAsync(new ProcessingOptions
{
    IncludeEnrich = true,
    Enrich = new EnrichOptions { BuildGraph = true }
});

// Text you extracted earlier and stored: start at the Extracted stage, keep the source locations
using var stored = factory.Create(new RawContent
{
    Text = storedText,
    Spans = storedSpans,   // SourceSpan(start, end) { Page = 3 } / { StartTime = …, EndTime = … }
    File = new SourceFileInfo { Name = "report.md", Extension = ".md" },
});
await stored.ChunkAsync();         // each chunk's Location.StartPage/EndPage/StartTime/EndTime comes from the spans

// Access the document graph
if (processor.Result.Graph != null)
{
    Console.WriteLine($"Graph nodes: {processor.Result.Graph.NodeCount}");
    Console.WriteLine($"Graph edges: {processor.Result.Graph.EdgeCount}");
}
```

**Pipeline Stages**:
| Stage | Interface | AI | Description |
|-------|-----------|:--:|-------------|
| Extract | `IDocumentReader` | ❌ | Raw content extraction from files |
| Rule-Refine | `IDocumentRefiner` | ❌ | Text cleaning, normalization, structure analysis |
| LLM-Refine | `ILlmRefiner` | ✅ | AI-powered noise removal, sentence restoration |
| Chunk | `IChunkerFactory` | Optional | Content segmentation with various strategies |
| Enrich | `IDocumentEnricher` | ✅ | LLM-powered summaries, keywords, contextual text |

**Page-scoped, checked LLM refinement.** By default `LlmRefineAsync` rewrites the whole document in one pass, and the
page spans are lost. With `Scope = LlmRefineScope.Pages`, each selected page goes to the refiner alone. An output is kept
only if it keeps `MinNativeCoverage` (0.95) of the page's text and, with `RequireSameNumbers`, exactly its numbers.
Coverage finds each of the page's words in the output however it is spaced, so joining words a line wrap split
(«대응하 여» → «대응하여») keeps everything while a dropped or reworded passage does not. Otherwise the page keeps its
text. The page spans are re-expressed over the result, so chunks still carry their pages. `Result.LlmRefined.Pages`
lists every page's outcome (`Refined` / `Native` / `Rejected` / `Skipped`), its reason, both coverage views
(`NativeCoverage`, and `TokenCoverage` by whitespace-separated words), the refiner's `Passes` (`LlmRefinementPass`:
`NotNeeded` / `Kept` / `Applied` / `Failed` with `truncated` · `context_too_small` · `empty_output` · `code_block_lost` ·
`error`) and its `Notes`. A closed fenced code block is never sent to the model: each is one marker line in the text the
model sees and comes back exactly as written; an answer that loses, repeats, moves or wraps a marker is not applied
(`code_block_lost`), and neither is a text that already holds a marker line of its own (a fence that is never closed on the
page or text sent is not a block). A `Native` page says why the model did not change it: `no_pass_needed` (no call was made) or `passes_failed`
(every call failed) — no reason means the model kept the page.
`SelectPages` picks pages from the reader's page record (`RawContent.Quality.Pages`).

```csharp
await processor.LlmRefineAsync(new LlmRefineOptions
{
    Scope = LlmRefineScope.Pages,
    SelectPages = page => page.ReplacementCharacters > 0 || page.SuppressedTextRuns > 0,
    MaxPageCharacters = 12_000,   // a longer page is skipped, not cut
});
foreach (var page in processor.Result.LlmRefined!.Pages)
    Console.WriteLine($"page {page.Page}: {page.Outcome} {page.Reason}");
```

### AI Service Interfaces

FileFlux defines AI service interfaces - consumer applications provide implementations.

#### Available Interfaces

| Interface | Purpose | Example Implementations |
|-----------|---------|------------------------|
| `IDocumentAnalysisService` | Text generation, intelligent chunking. Override `GenerateAsync(prompt, GenerationSettings, ct)` so `LlmRefineOptions`/`ParsingOptions` `Temperature`/`MaxTokens` reach your model, and throw `GenerationTruncatedException` (or, from a service on the shared completion port, its base `Flux.Abstractions.TextCompletionTruncatedException`) when the model stops at the token limit so a cut-off rewrite is never adopted. Set `ProviderInfo.MaxContextLength` and the refiner will not send a pass that cannot fit | OpenAI, Anthropic, LMSupply |
| `IImageToTextService` | Image captioning, OCR; also makes picture files readable (0.69.0+, see the Picture row of the format table; none registered = pictures unsupported). An implementation that calls a vision model can take its prompt from `ImageExtractionPromptBuilder.BuildPrompt(options)`, which asks the model to answer `EXTRACTION_FAILED: <reason>` when it cannot read the image — the marker the PDF reader recognises | OpenAI Vision, LMSupply Captioner/OCR |
| `IAudioToTextService` | Speech transcription — makes audio files readable (0.30.0+); without one, audio is unsupported | LMSupply Transcriber |
| `IEmbeddingGenerator<string, Embedding<float>>` (Microsoft.Extensions.AI) | Embeddings for `Semantic` chunking — `AddFileFlux()` hands the container's generator to FluxCurator as its `IEmbedder` (see [Chunking Strategies](#chunking-strategies)). FileFlux has no embedding interface of its own (since 0.64.0) | OpenAI, Azure OpenAI, Ollama, IronHive, LMSupply Embedder |

`OpenAICompatibleDocumentAnalysisService` (in `FileFlux`) is a ready `IDocumentAnalysisService` for OpenAI, Azure OpenAI,
Ollama and other OpenAI-compatible endpoints.

#### Example: Custom AI Provider

```csharp
using FileFlux;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// Your implementations, registered before or after AddFileFlux() — the pipeline resolves them when it runs
services.AddSingleton<IDocumentAnalysisService>(myAnalysisService);   // LLM refine, enrichment
services.AddSingleton<IImageToTextService>(myVisionService);          // images inside documents

services.AddFileFlux();
```

`AddFileFlux(ServiceLifetime.Singleton)` registers the pipeline with the lifetime of a singleton or hosted consumer (default
`Scoped`); `AddDocumentReader<T>()` / `AddDocumentParser<T>()` add your own reader or parser for a format — an added reader wins
over the built-in one for its extensions, registered before or after `AddFileFlux()`.

#### Local AI with LMSupply (v0.20.0+)

For local AI processing without external API calls or keys, reference the
[`FileFlux.Providers.LMSupply`](https://github.com/iyulab/FileFlux) package (built on
[LMSupply](https://github.com/iyulab/lm-supply)) — it mirrors the
`FluxIndex.Providers.LMSupply` convention used elsewhere in the ecosystem:

```bash
dotnet add package FileFlux.Providers.LMSupply
```

```csharp
using FileFlux;
using FileFlux.Providers.LMSupply.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddLMSupplyDocumentAnalysis();          // "default": LMSupply picks a GGUF model for this host
services.AddLMSupplyEmbedding("default");        // the container's IEmbeddingGenerator; also the embedder of Semantic chunking
services.AddLMSupplyCaptioner();   // or AddLMSupplyOcr() for scanned/text-bearing images; the registered one also makes .png/.jpg/... files readable
services.AddLMSupplyTranscriber(); // .wav/.mp3 become readable; chunks carry Location.StartTime/EndTime
// services.AddLMSupplyTranscriber(configure: o => { o.Diarize = true; o.NumSpeakers = 3; }); // label who said what

services.AddFileFlux();
```

An ONNX Runtime GenAI model id (for example `microsoft/Phi-4-mini-instruct-onnx`) also needs the
`LMSupply.Generator.Onnx` package, registered with `OnnxGeneratorBackend.Register()` at startup.

`LMSupplyServiceFactory` (also in this package) offers lazy/cached service creation with
download-progress reporting for interactive apps like the FileFlux CLI, which consumes this
package the same way rather than carrying its own copy.

**Note**: `FileFlux.Providers.LMSupply` is a separate, optional package — `FileFlux` itself has no
LMSupply dependency. Fully custom providers (Example above) remain the way to integrate any other
AI backend.

## Supported Document Formats

| Format | Extension | Reader | Features |
|--------|-----------|--------|----------|
| PDF | .pdf | Unpdf (Rust FFI) | Text, tables, hyperlinks as Markdown links, image extraction (each image with its `PageNumber`) |
| Word | .docx, .doc | Undoc (Rust FFI) | Style and structure preservation; Word 97-2003 `.doc` since 0.50.0 and Word 6.0/95 `.doc` (text and structure; its notes, headers and pictures are not read) |
| Excel | .xlsx, .xls | Undoc (Rust FFI) | Multi-sheet and table structure (text + `RawContent.Tables`); the pictures a workbook shows in `RawContent.Images`, each with its sheet (`PageNumber`); binary `.xls` of Excel 2.x-2003 in the same layout as `.xlsx` (an Excel 5.0/95 file without a codepage is decoded from its fonts' charset, else Windows-1252) |
| PowerPoint | .pptx, .ppt | Undoc (Rust FFI) | Slide and notes extraction; PowerPoint 97-2003 `.ppt` since 0.50.0; each image with the slide that shows it (`PageNumber`, since 0.50.1; every slide for a reused picture in `PageNumbers`) |
| HWP | .hwp, .hwpx | Unhwp (Rust FFI) | Native Korean document support. The body of a distribution document (배포용 문서) is encrypted and not read: `Text` is empty, `Hints["extraction_failure_reason"] = "distribution_document"`, and the notice the file carries instead is in `Hints["distribution_notice"]` |
| Markdown | .md | Built-in | Structure preservation. YAML front matter (a `---` block at the very start) is metadata, not text: its keys are in `DocumentMetadata.CustomProperties` (`title` and `author` also in `Title` and `Author`), the block as written in `RawContent.Hints["front_matter"]` |
| HTML | .html, .htm | Built-in | Web content extraction |
| CSV/TSV | .csv, .tsv | Built-in (CsvHelper) | Header-aware markdown table serialization; UTF-8/BOM + CP949 (EUC-KR) fallback decoding |
| Text | .txt, .json | Built-in | Basic text processing; text, Markdown, HTML and CSV share one decoder: byte order mark (UTF-8/16/32), UTF-16 without one (recognised by its NULs), strict UTF-8, the page's declared charset (HTML), then CP949 (EUC-KR) |
| Picture | .png, .jpg, .jpeg, .webp, .bmp, .gif, .tif, .tiff — only the ones the registered service reads | `IImageToTextService` (e.g. `AddLMSupplyOcr()`) | The service's text is the document (a photographed receipt or a scanned page saved as an image). The claimed extensions are the intersection with the service's `SupportedImageFormats` (with or without a leading dot, any case) — `AddLMSupplyOcr()` reads no TIFF, so with it `.tif`/`.tiff` stay unsupported; with no service registered pictures stay unsupported. An empty read reports `Hints["extraction_failure_reason"] = "no_text_in_image"`; a service that answers with an error message is a failed read (`Status = Failed`, error code `image_read_failed`). A consumer that wants OCR text and a caption composes them in its own `IImageToTextService`. To see the current list: `IDocumentReaderFactory.GetAllReaders()` (each reader's `SupportedExtensions` is evaluated on every call); a DI-less `DocumentReaderFactory` takes `RegisterReader(new ImageDocumentReader(service))` and `GetSupportedExtensions()` changes at once |
| Audio | .wav, .mp3 | `IAudioToTextService` (e.g. `AddLMSupplyTranscriber()`) | Speech as text, one paragraph per segment (speaker-labelled when the service separates speakers); chunks carry `Location.StartTime`/`EndTime`. Unsupported when no service is registered |

> **Picture alt text is content only when an author wrote it** (Word, PowerPoint, Excel, HWP) — that text reaches the
> body (`![alt](…)`) and `ImageInfo.Caption`, on one line. A file path or bare file name Office recorded when the picture
> was inserted is dropped. A description Office generated (ending with its AI disclaimer in any of its wordings —
> «AI-generated content may be incorrect», «AI 생성 콘텐츠는 정확하지 않을 수 있습니다», … — or the older «Description
> automatically generated»; a Korean one is also recognized by its «…이(가) 표시된 사진» template) stays out of the body
> and is exposed as `ImageInfo.Properties["generated_alt_text"]`, without the disclaimer.

> **A picture's name in the text is not its `ImageInfo.Id`.** The Markdown of Word, PowerPoint and Excel refers to a picture by the
> media part's file name (`![](image3.png)`) while `ImageInfo.Id` is the resource id (`rId11`). The name the text uses is
> `ImageInfo.Properties["reference_name"]` (`image3.png`), so a consumer that stores images under their id maps a reference in the text to the
> stored file by that value (it is absent when the reader has no such name).

> **The name is a claim, the content decides (since 0.35.0)** — when a file's name selects the wrong
> reader, or none, reader selection consults the content: a PDF (`%PDF-` header), an OOXML
> package (`.docx` / `.xlsx` / `.pptx`, told apart by the package's part folders), an HWPX
> package (its `mimetype` entry), a compound file whose directory holds an HWP 5 document, a
> legacy workbook (since 0.36.0), or a Word or PowerPoint 97-2003 document (since 0.50.0), or an
> Excel 2.x-4.0 workbook (a bare BIFF2-4 stream, by its leading BOF record) is read by
> the reader for what it is. A browser's "Save as PDF"
> kept under a `.docx` name, an `.hwp` sent as `.doc`, or a download named `.bin`, extracts instead
> of failing. The result says so: `RawContent.File.Extension` is the format that was parsed, the
> `declared_extension` hint keeps the name's claim, and a warning carries `[extension_mismatch]`.
> Content the detector cannot tell apart (text, HTML, an encrypted Office file, a damaged package)
> keeps the declared reader. A reader handed content another reader parses — a workbook under a
> `.docx` name, given to the Word reader directly — fails with `container_mismatch` and
> `detected_extension` rather than returning that content as its own format. `FormatSignature` (`DetectFile` /
> `DetectStream` / `DetectBytes`) is public, and `IDocumentReaderFactory.GetReader(fileName,
> detectedExtension)` selects with it; the PDF, Office and HWP readers accept content
> they parse whatever its name.
>
> **Mislabelled workbooks (since 0.17.0)** — the Excel reader reads the content rather than the
> declared extension, in both directions: a binary (`.xls`) workbook named `.xlsx` and an OOXML
> package named `.xls` both extract. `RawContent.File.Extension` reports the format that was actually
> parsed, not the name the file arrived under. Content that is no workbook at all fails with
> `extraction_failure_reason=container_mismatch` instead of the ZIP parser's "could not find EOCD",
> which reads as corruption when the file is simply not a workbook. When the content is a format
> another reader parses, the message names it as `detected_extension` (for example `.pdf`).

> **A non-empty file that read as empty (since the next release)** — when any reader returns no text, no image and no table for a source that has bytes, and has not said why itself, the extraction carries `Hints["extraction_failure_reason"] = "empty_extraction"` and a warning ending in `[empty_extraction]`, so "read but found nothing" is not mistaken for a short document. A reader's own reason (the PDF reasons below) is never overwritten. `EmptyExtraction.Note(rawContent, sourceLength)` applies the same mark for a caller that runs a reader directly.

## Known Limitations

### Documents Without Text
- A Word, PowerPoint, Excel or HWP document that holds images and nothing else (scanned pages pasted into it) reports `Hints["extraction_failure_reason"] = "no_text_layer"` with a warning, like a scanned PDF. The hint describes the document: it stays when an image service adds descriptions of the images to `Text`.

### PDF Processing
- **Tables**: a PDF has no table structure, so tables are inferred from the page — from drawn rules (a grid, a table open on its sides, a table ruled only above, under its header and below) or from text alignment. They reach the text as Markdown tables and `RawContent.Tables` as `TableData` with `DetectionMethod = TableDetectionMethod.Heuristic`. A merged cell (a header over two columns, a row label over several rows) is one entry in `TableData.MergedCells`; in the Markdown its text sits in the first position it covers and the other positions are empty, so every row is as wide as the table. A table that exists only as a picture is an image, not a table.
- **Complex Multi-column Layouts**: Documents with intricate multi-column arrangements may have suboptimal text ordering.
- **Scanned Documents**: OCR is not included; scanned PDFs require pre-processing with external OCR tools. When a PDF parses but yields no text — nothing, or only the references to its extracted images (a scanned page renders as `![](page1_Im0.png)`) — the reader sets `Hints["extraction_failure_reason"]` to `"no_text_layer"` (image-only/scanned — pages draw images without a readable text layer, via Unpdf page introspection, including a scan wrapped in a form XObject), `"text_not_extracted"` (a page content stream could not be decoded, so content is missing and the page is neither known blank nor known scanned; `Hints["undecodable_content_streams"]` gives the count, and is also set with a warning when other text did come out), `"document_damaged"` (nothing could be read and the file is damaged — pages missing from its page tree, or its cross-reference table rebuilt — so it is not known to be blank), or `"blank_page"` (an intact document with no text or image content at all), plus an explanatory warning (the reason's warning comes first) — so consumers can classify these distinctly from parse errors. Text drawn inside form XObjects is extracted like any other text.
- **Page Quality**: `RawContent.Quality.Pages` holds one `PageQuality` per PDF page — the length of its span and the U+FFFD count in `Text`, `TextCharacters` (its text without image references and whitespace), the parser's text/image/form/fill operator counts, `IsBlank` (nothing known to show), whether an unreadable OCR layer was dropped, and the suppressed text runs and undecodable content streams on that page (`HasTextLayer` = text operators and no dropped OCR layer), and the parser's layout outcome: `ImageCoverage` (share of the page painted by images — a full-page scan is near 1), `ColumnCount`, `ReadingRegions`, `AmbiguousLayoutRegions` (where the reading order had to guess between two columns), `RotatedTextRuns`, `RuledGrids`/`RuledTables` and `Rotation`. Use it to pick the pages you read another way (for example a scanned page: `!p.HasTextLayer && p.ImageCoverage > 0.5`); the thresholds are yours. `RawContent.PagesWithoutText` lists the pages that show something but gave no text; the hint `pages_without_text` (`"2,5-7"`) and a warning say the same. Other formats leave `Pages` empty.
- **Page Reading** (PDF, opt-in): `ExtractOptions.PageReading = new PageReadingOptions { SelectPages = p => … }` renders each selected page (`Dpi`, default 150; `MaxPages` budget) and reads it through the registered `IImageToTextService`. The read replaces the page's text only where the page could not be read — no text layer, or lost content when the read keeps `MinNativeCoverage` of the page's text (each word, however spaced), or a picture page: pictures cover at least `PicturePageMinCoverage` (0.5) of it and it has at most `PicturePageMaxCharacters` (50) of its own, like a page number over image strips; that text stays in front of the read when the read lacks it — and never from a render that could not paint everything, nor over a page with tables. Every selected page gets a `RawContent.PageReads` entry (`Outcome`, `Reason`, the read `Text`, what the render could not paint), so a kept read is still yours to use. Through a processor: `await processor.ExtractAsync(new ExtractOptions { PageReading = … })` before refining or chunking (the multimodal PDF reader `AddFileFlux` registers does the reading).
- **Page Rendering** (PDF, opt-in): a chart or diagram a page draws with lines and shapes is no embedded picture, so its labels reach the text and the drawing is lost. `ExtractOptions.PageRendering = new PageRenderingOptions { SelectPages = p => p.TextCharacters > 50 && p.FillOperators + p.StrokeOperators > 100 }` adds each selected page to `RawContent.Images` as a PNG with its `PageNumber` and `RenderedPage` (`Dpi`, default 150; `MaxPages`; the hint `rendered_pages` counts them) and leaves the text alone. `StrokeOperators` counts drawn lines, the rules of a table among them. With an `IImageToTextService` registered, each picture is described into the text as `Page N (rendered):` (`Purpose = PageDrawing`); a page `PageReading` replaced is not described again.
- **Slide Rendering** (`.pptx`, opt-in): a slide drawn with shapes, connectors, charts or SmartArt keeps its labels in the text but loses the drawing. `ExtractOptions.SlideRendering = new SlideRenderingOptions { SelectSlides = SlideRenderingOptions.DrawnSlides }` renders the selected slides (`Dpi`, default 150; `MaxSlides`) and adds each to `RawContent.Images` as a PNG with its slide number (`PageNumber`) and `RenderedPage` (size, and what the renderer could not paint: shapes, pictures, text runs, charts, graphic frames). `SelectSlides` receives each slide's `SlideComposition` (placeholders, text boxes, drawn shapes, connectors, pictures, graphic frames) — `DrawnSlides` picks any connector or graphic frame or three drawn shapes; `AllSlides` every slide. With an `IImageToTextService` registered (`AddFileFlux`), the multimodal presentation reader describes each rendered slide into the text as `Slide N (rendered):`, on the file and the stream path alike. Fonts are not bundled: pass `FontDirectories`, or install fonts for the slides' scripts — in a container without CJK fonts the text of a Korean slide is not drawn (`RenderedPage.UnpaintedTextRuns`).
- **Partial Extraction**: When whole-document extraction fails, FileFlux automatically falls back to per-page extraction. Pages that cannot be extracted are skipped and recorded in `RawContent.Errors`. `RawContent.Status` is set to `ProcessingStatus.Partial` when some pages fail, allowing RAG pipelines to use the successfully extracted content rather than losing the entire document.
- **Parse Failures**: `extraction_failure_reason` above covers documents that parse but yield no text; `extraction_error_kind` covers documents that fail to parse, naming Unpdf's structured failure classification (`PdfParse`, `UnknownFormat`, `Encrypted`, `Corrupted`, `Io`, `MissingObject`, …) so consumers can classify without matching on message prose. On partial extraction it arrives as `Hints["extraction_error_kind"]`, listing every distinct kind seen across the skipped pages (`"PdfParse+MissingObject"`). When extraction fails entirely there is no `RawContent` to carry hints, so the same value is embedded in the thrown `DocumentProcessingException.Message` as a `extraction_error_kind=<kind>` token:

```csharp
try
{
    var content = await reader.ExtractAsync("scan.pdf");
    if (content.Hints.TryGetValue("extraction_error_kind", out var kind))
        logger.LogWarning("Some pages unreadable: {Kind}", kind);   // e.g. "PdfParse"
}
catch (DocumentProcessingException ex)
{
    // ex.Message contains "... [extraction_error_kind=Corrupted]"
    logger.LogError(ex, "PDF could not be parsed");
}
```

A value from a newer native build passes through as its number rather than being dropped, so unknown kinds stay reportable. Kinds numbered 100 and above are raised at the native library's interop boundary rather than by the document, so a failure carrying one is a library-side problem to report upstream, not a defect in the file — the thrown message says so instead of filing it under parse failure.

- **Incomplete Extraction**: A damaged PDF does not always fail. If part of its page tree cannot be read, the parser recovers the rest and extraction succeeds over a *shorter* document. FileFlux flags that with `Hints["pages_incomplete"] = true` and `RawContent.Status = ProcessingStatus.Partial`, plus a warning — so a page that never arrived is not indexed as a page that never existed. `Hints["declared_page_count"]` carries the count the document declares, to compare against the extracted `page_count`. The flag is deliberately a boolean and never a loss figure: one unresolved page-tree node can cost a single page or a whole subtree, so the number of lost pages is not knowable. A file whose cross-reference table cannot be used (cut short, or saved with offsets that point where its objects are not) is opened by rebuilding that table from the objects in the file: FileFlux sets `Hints["xref_reconstructed"] = true` (and `declared_page_count` when the document declares one) with a warning. That flag alone does not lower the status — the text is what the file still holds, and `pages_incomplete` says whether pages are known to be missing.

```csharp
var content = await reader.ExtractAsync("damaged.pdf");
if (content.Hints.ContainsKey("pages_incomplete"))
{
    // declared_page_count is absent when the document's own declaration was unreadable —
    // itself a damage signal, so the flag can be set without a number to compare against.
    content.Hints.TryGetValue("declared_page_count", out var declared);
    logger.LogWarning("Indexing an incomplete document: declared {Declared}, extracted {Extracted}",
        declared ?? "unknown", content.Hints["page_count"]);
}
```

`ReadAsync` (stage 0) carries the same signal in `DocumentProps`, with `ReadResult.Status` set to `Partial` — that stage reports the page count, so it is where a short page set most easily passes for a whole document.

- **Suppressed Text Runs**: Some PDFs use fonts whose character codes the decoder cannot resolve — emitting the raw bytes would produce mojibake rather than text, so the decoder discards the run instead. FileFlux surfaces that with `Hints["suppressed_text_runs"]` (the discarded run count) and `RawContent.Status = ProcessingStatus.Partial`, plus a warning. When every run in the document was discarded, the empty result gets `Hints["extraction_failure_reason"] = "text_runs_suppressed"` instead of `"no_text_layer"` — this is not a scanned document, and does not need OCR.

```csharp
var content = await reader.ExtractAsync("broken-font.pdf");
if (content.Hints.TryGetValue("suppressed_text_runs", out var runs))
    logger.LogWarning("Document lost {Runs} text run(s) to an unresolvable font", runs);
```

`ReadAsync` (stage 0) carries the same signal in `DocumentProps`, with `ReadResult.Status` set to `Partial`.

### Tables
Tables come out twice, in step: inline in `RawContent.Text` as GFM tables, and as structured `RawContent.Tables`
(`TableData` — `Cells` grid, `HasHeader`, `MergedCells`, `PageNumber`, `Caption`, `DetectionMethod`, `Confidence`;
for sheets and sections `Props["section_name"]`). Filled by the PDF, Word, PowerPoint, Excel (.xlsx, .xls) and HWP readers
from the table structure (a section with an empty table yields none). The text is authoritative: refinement never writes `Tables` into the text again.
- **Excel** (.xlsx and legacy .xls): the text is written from the table structure (`TableMarkdown`), one `## sheet name` section per sheet, so
  every value under a merged cell keeps its column; a value merged over several rows is repeated on each of them, so a chunk that starts
  below the first row still names its group (`ExtractOptions.RepeatMergedCells = false` leaves the rows empty); each sheet is a `RawContent.Spans` entry (`Page` = sheet position).
- **Cell comments** (Excel): a comment stands after the value of its cell, on one line: `| pump [Comment: replaced in 2021] | 3 |`. In `Tables` it is
  apart from the value, in `TableData.Comments` (`Row`, `Column`, `Text`).
- **Hidden content** (Word, PowerPoint, Excel): hidden text, sheets, rows, columns and slides are left out of the text, tables, blocks and images, and
  the hints `hidden_sections` / `hidden_rows` / `hidden_columns` / `hidden_characters` / `hidden_images` and a warning say how much. Rows that a filter
  leaves out of view are read (hint `filtered_rows`). `ExtractOptions.IncludeHiddenContent = true` reads them like the rest.
- **PDF**: tables are inferred from page layout by the parser — `DetectionMethod = Heuristic`, `Confidence = 0.5`, and
  the header flag is the parser's default rather than a detection.
- `TableMarkdown.Render(table, repeatMergedCells)` renders any `TableData` the same way (without the repeat, merged cells: text in the first position, the
  covered positions empty; the delimiter row is always as wide as the grid).

### Blocks
`RawContent.Blocks` is the text around the tables as the document has it, for a consumer that splits or quotes the source
itself: no Markdown escapes, each `TextBlock` with its `Type`, `HeadingLevel` or `ListLevel`, `PageNumber` (PDF page, slide or
sheet; 0 for Word and HWP) and `Order`. A list marker is in `Props["marker"]`. Tables count in the same order
(`Props["block_order"]`). Filled by the PDF, Word, PowerPoint, Excel and HWP readers.

### Document-Specific Notes
- **Excel**: Very large worksheets (>100K rows) may impact memory usage
- **PowerPoint**: Embedded objects are extracted as placeholder text
- **HTML**: JavaScript-rendered content is not supported

## Chunking Strategies

| Strategy | Output characteristics | Prerequisites |
|----------|------------------------|---------------|
| `Auto` (default) | Resolved to a concrete strategy by content analysis: short text → Sentence, 4+ paragraphs → Paragraph, sentence-structured → Sentence, otherwise Token. The resolved strategy is logged and recorded in each chunk's `Strategy`. | — |
| `Sentence` | Sentence-boundary chunks, language-aware | — |
| `Paragraph` | Paragraph-boundary chunks; best for Markdown/blogs; oversized paragraphs fall back to sentence splits | — |
| `Token` | Token-budget chunks for unstructured text | — |
| `Hierarchical` | Heading-structure-aware chunks | — |
| `Semantic` | Embedding-similarity boundaries | Needs an embedder: a Microsoft.Extensions.AI `IEmbeddingGenerator<string, Embedding<float>>` in the container (e.g. `AddLMSupplyEmbedding`) or a FluxCurator `IEmbedder` registered before `AddFileFlux()` (which wins) — otherwise chunker creation throws `ArgumentException` |

Structural metadata: every `ProcessAsync`/`ChunkAsync` chunk carries `Location.StartChar/EndChar`
(offsets into the refined text, which keeps the structural marker lines that chunk content leaves out — so
`EndChar - StartChar` can exceed `Content.Length`), `Location.HeadingPath`/`Section` (hierarchical heading context,
e.g. `Root Title > Sub Section`), and `Props[ChunkPropsKeys.HierarchyPath]` (`"hierarchy.path"`) — on the streaming `ChunkStreamAsync` too.
`DocumentMetadata.Title` is the title the document names itself: `title` in Markdown front matter, the title in the file's
properties (Office, PDF, the HTML `title` element), or its only level-1 heading; null when there is none.
`Location.StartPage/EndPage` name the first and last source page of the chunk's text for PDFs (0.30.0+), and
`Location.StartTime/EndTime` carry the source time range for timed sources.

These come from `RawContent.Spans`: a reader describes where each stretch of its text came from (`SourceSpan` —
`Page`, `StartTime`/`EndTime`), refinement carries the spans onto `RefinedContent.Spans`, and chunking writes the
spans each chunk overlaps onto its `Location`. A custom `IDocumentReader` fills `Spans` to get the same. Spans are
dropped (and chunk pages left null) when a step rebuilds the text from scratch — an LLM rewrite.

## Advanced Features

AI services are optional — see [AI Service Interfaces](#ai-service-interfaces). With an `IDocumentAnalysisService` registered,
the LLM refine stage runs (noise removal, sentence restoration) and `EnrichAsync` builds summaries, keywords and the document
graph; without one those stages are skipped. 📖 See [Tutorial](docs/TUTORIAL.md) for AI service implementation examples.

### 📊 Which strategy finds the answers

Measure it on your own documents: [`benchmarks/ChunkingBench.cs`](benchmarks/README.md) takes them with some thirty questions and the
sentences that answer them, and reports how often each strategy and size returns the answer. The results on public documents are in
[Quality Benchmarks](docs/QUALITY-BENCHMARKS.md).

## Documentation

- [**Tutorial**](docs/TUTORIAL.md) - Detailed usage guide and examples
- [**Architecture**](docs/ARCHITECTURE.md) - System design and pipeline documentation
- [**Quality Benchmarks**](docs/QUALITY-BENCHMARKS.md) - Results on public benchmarks for PDF conversion and chunking, and the formats none covers
- [**Benchmarks**](benchmarks/README.md) - The programs, including a chunking comparison on your own documents
- [**Changelog**](CHANGELOG.md) - Version history and release notes

## Project Structure

```
FileFlux/
├── src/
│   ├── FileFlux.Core/                 # Extraction only (zero AI dependencies)
│   │   ├── Contracts/                 # IDocumentProcessor, ProcessingResult
│   │   ├── Core/                      # IDocumentRefiner, IDocumentEnricher
│   │   └── Domain/                    # DocumentGraph, RefinedContent, StructuredElement
│   ├── FileFlux/                      # Full RAG pipeline (interface-driven)
│   │   └── Infrastructure/            # StatefulDocumentProcessor, DocumentRefiner, DocumentEnricher
│   └── FileFlux.Providers.LMSupply/   # Optional local-AI provider package (v0.20.0+)
├── cli/                               # CLI (published: `dotnet tool install -g FileFlux.CLI`)
│   └── FileFlux.CLI/
├── tests/
│   └── FileFlux.Tests/                # Test suite (343+ tests)
└── samples/
    └── FileFlux.SampleApp/            # Usage examples
```

## Contributing

1. Create and discuss an issue
2. Work on a feature branch
3. Add/modify tests
4. Submit a pull request

## License

MIT License - See [LICENSE](LICENSE) file

## Support

- **Issue Reports**: [GitHub Issues](https://github.com/iyulab/FileFlux/issues)
- **Feature Requests**: [GitHub Discussions](https://github.com/iyulab/FileFlux/discussions)
