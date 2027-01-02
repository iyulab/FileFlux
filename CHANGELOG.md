# Changelog

All notable changes to FileFlux will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Dependencies
- Re-pinned sibling package(s) `FluxCurator` 0.30.0 -> 0.31.0, `LMSupply.Captioner` 0.148.0 -> 0.149.0, `LMSupply.Core` 0.148.0 -> 0.149.0, `LMSupply.Embedder` 0.148.0 -> 0.149.0, `LMSupply.Generator` 0.148.0 -> 0.149.0, `LMSupply.Ocr` 0.148.0 -> 0.149.0, `LMSupply.Transcriber` 0.148.0 -> 0.149.0.

## [0.82.0] - 2027-01-02

### Added
- `TableData.Comments`: the comments (notes) on the cells of a worksheet, each with its row, column and text, apart from the values in `Cells`.

### Fixed
- **Breaking (observed output): comments on worksheet cells are in the text again**, after the value of their cell:
  `| pump [Comment: replaced in 2021] | 3 |`. They were missing since 0.75.0, without a warning, for `.xlsx` and `.xls`. Extract workbooks with comments
  again. The values in `Tables` stay without them.

### Dependencies
- Re-pinned sibling package(s) `FluxImprover` 0.27.0 -> 0.28.0, `FluxImprover.LMSupply` 0.27.0 -> 0.28.0.

## [0.81.0] - 2027-01-01

### Changed
- **Breaking (observed output): hidden columns of a worksheet are left out like its hidden rows.** They were read although hidden content is left out by
  default. Migration: `ExtractOptions.IncludeHiddenContent = true` reads hidden sheets, rows and columns.
- **Breaking (observed output): an English sentence that ends with a bracket, a quote or `%` ends there (FluxCurator 0.30)**, so a chunk of a text with many
  citations no longer starts in the middle of a sentence. Migration: index documents again to have it.

### Fixed
- **A hidden row no longer drops its whole sheet.** One hidden row in an Excel sheet left the sheet without any row, the visible ones included (since hidden
  content is left out by default). Now only that row is missing. Extract such workbooks again.
- **Rows that an AutoFilter leaves out of view are read.** A filter is the view a workbook was last saved in, not hidden content; the hint `filtered_rows`
  counts them.
- The warning and the hints say how many rows and columns were left out (`hidden_rows`, `hidden_columns`); the warning was empty after its colon.

### Dependencies
- Re-pinned sibling package(s) `FluxCurator` 0.29.0 -> 0.30.0.

## [0.80.0] - 2027-01-01

### Changed
- **Breaking (observed output): `DocumentMetadata.Title` is the document's title, not the file name.** The refined document and its chunks always said the file
  name unless a Markdown file had a `title` in its front matter, even for a file that names its title. It is now that `title`, the title in the file's
  properties (Office, PDF, the HTML `title` element), or the only level-1 heading; null when there is none. `SourceInfo.Title` follows it and falls back to
  the file name. Migration: where you want a name in any case, use `Title ?? FileName`.
- **Breaking (observed output): chunks are cut at better places (FluxCurator 0.29).** A chunk no longer ends inside a word or right after the number of a list
  item, and an unpaired quote in a Korean text no longer hides the sentence ends after it. Migration: index documents again to have it.
- A log line says when chunking starts, with the text's length and the strategy, so a long step is not silent.

### Fixed
- **Refining and chunking a long text end soon after they are cancelled.** The steps of the refiner, the Markdown conversion and the work after the chunker
  ran to their end first: several seconds on a text of tens of millions of characters.
- **A long Korean text is chunked in seconds, not hours**, and so is a text without sentence ends or blank lines, such as a log (FluxCurator 0.28).

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.147.0 -> 0.148.0, `LMSupply.Core` 0.147.0 -> 0.148.0, `LMSupply.Embedder` 0.147.0 -> 0.148.0, `LMSupply.Generator` 0.147.0 -> 0.148.0, `LMSupply.Ocr` 0.147.0 -> 0.148.0, `LMSupply.Transcriber` 0.147.0 -> 0.148.0.
- Re-pinned sibling package(s) `FluxCurator` 0.27.0 -> 0.29.0.

## [0.79.0] - 2026-12-31

### Fixed
- **Breaking (observed output): YAML front matter in a Markdown file is metadata, not text.** The `---` block at the start of a file came out as a rule and a
  heading made of its first keys (`## kind: weekly`), ahead of the document's own first heading. Its keys are now in `DocumentMetadata.CustomProperties`
  as text or lists of text, `title` and `author` also in `Title` and `Author`, and the block as written in `RawContent.Hints["front_matter"]`. A file that opens
  with a rule and ordinary text is read as before, and a file that holds only front matter keeps it as its text. Read such files again to have it.

## [0.78.0] - 2026-12-31

### Changed
- **Breaking (observed output): the text of Office, Korean HWP and PDF documents changes with the new parsers.** Index such documents again to have it.
  - Word and PowerPoint: comments are in the text, with who wrote each. A chart's title stands over its table, and the made-up heading `Category` is gone.
  - Excel: a number and an error read as the sheet shows them (`1,234`, `#REF!`), and values under an empty merged cell stay in their columns.
  - HWP and HWPX: page headers and footers are no longer paragraphs of the body, notes and memos are notes and memos, and headings are at their own level.
  - PDF: a paragraph that runs over a page break is one paragraph, and a table without rules whose cells wrap is read by its rows.

### Fixed
- **A PDF with large pictures no longer takes over a gigabyte of memory to read.** A 3 MB paper with 14 pictures took 1.2 GB, and four such files read side by
  side 3.7 GB, enough to end a process on a small server. They now take 131 MB and 161 MB. Such files take longer: 3.5 s instead of 2.4 s for one, and files with
  large pictures wait for one another, so four at once take 12 s instead of 4 s. The text is the same.

### Dependencies
- Re-pinned: `Undoc` 0.34.0 -> 0.40.0, `Unhwp` 0.26.0 -> 0.29.1, `Unpdf` 0.66.0 -> 0.69.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.146.0 -> 0.147.0, `LMSupply.Core` 0.146.0 -> 0.147.0, `LMSupply.Embedder` 0.146.0 -> 0.147.0, `LMSupply.Generator` 0.146.0 -> 0.147.0, `LMSupply.Ocr` 0.146.0 -> 0.147.0, `LMSupply.Transcriber` 0.146.0 -> 0.147.0.
- Re-pinned `Spectre.Console` 0.57.2 -> 0.58.0 (`FileFlux.CLI`).

## [0.77.0] - 2026-12-29

### Removed
- **Breaking: `ChunkQualityEngine` and its scores are gone.** The README advised them for comparing strategies, and they pointed the wrong way: they rated
  small chunks highest where a search finds more with larger ones, gave the same words repeated a perfect score, and rated Korean below the same text in
  English. With it go `ChunkingQualityMetrics`, `InformationDensityMetrics`, `StructuralCoherenceMetrics`, `ComprehensiveQualityMetrics`,
  `QualityRecommendation`, `RecommendationType` and `RecommendationPriority`, which nothing else used. Migration: compare strategies with
  `benchmarks/ChunkingBench.cs` on your own documents and questions.

### Fixed
- **`fileflux evaluate --verbose` says NOT SCORED for a pair no metric could score.** It said FAIL, although the pair counts as neither passed nor failed.

### Dependencies
- Re-pinned: `Unpdf` 0.64.1 -> 0.66.0. The title of a PDF figure stays with its number instead of coming out after the labels inside the figure.
- Re-pinned sibling package(s) `FluxCurator` 0.25.0 -> 0.26.0, `LMSupply.Captioner` 0.145.0 -> 0.146.0, `LMSupply.Core` 0.145.0 -> 0.146.0, `LMSupply.Embedder` 0.145.0 -> 0.146.0, `LMSupply.Generator` 0.145.0 -> 0.146.0, `LMSupply.Ocr` 0.145.0 -> 0.146.0, `LMSupply.Transcriber` 0.145.0 -> 0.146.0.
- Re-pinned sibling package(s) `FluxCurator` 0.26.0 -> 0.27.0.
- Re-pinned sibling package(s) `FluxImprover` 0.26.1 -> 0.27.0, `FluxImprover.LMSupply` 0.26.1 -> 0.27.0.

## [0.76.0] - 2026-12-27

### Added
- **`benchmarks/ChunkingBench.cs` compares chunking strategies and sizes on your own documents and questions**: how often the answer is in what a search returns. `docs/QUALITY-BENCHMARKS.md` has the first results, and those of olmOCR-Bench next to the PDF reader alone.

### Fixed
- **Breaking (observed output): no strategy returns chunks over `MaxChunkSize`.** `ChunkingOptions.EnableChunkBalancing` was accepted and never read, so a text with few sentence ends came out in chunks up to twenty times the maximum, which an embedding model cuts off. They are split now, and there are more chunks. `EnableChunkBalancing = false` keeps the strategy's own chunks. A row of a table is still never cut.
- **Breaking (observed output): Markdown notation the parser reads in its own way no longer changes the text.** `P. falciparum` came out as `16. falciparum` and `A. Smith` as `1. Smith`; `3~5 won, 4~6 won` as `3__5 won, 4__6 won`; an inline formula (`$E = mc^2$`), the text between two amounts written `$ 5`, a word defined as an abbreviation, `<file-name>` and the `<string>` of `List<string>` were dropped, and so were the address of `<https://…>`, `&amp;`, the state of a task (`[x]`) and the label of a footnote. All are written as the document has them. `*slanted*` stays `*slanted*` instead of becoming bold.
- **Breaking (observed output): a code block larger than the chunk size comes out once.** The overlap repeated the whole block, so the same code was in two chunks, and a chunk could begin inside the closing fence.
- **A chunk that held only FileFlux's own markers is gone.** A document that begins or ends with a table gave an empty chunk beside it.
- **Breaking (observed output): a list marker in parentheses or brackets keeps its text.** `(C) For purposes…` became `- For purposes…`, so the paragraph a statute or a contract refers to had lost its name; it is `- (C) For purposes…`. `(1)` and `[1]` are kept the same way instead of becoming `1.`, and `1)` stays `1)`. Code that matched `1.` for those has to accept the marker as written.

### Changed
- **Text of PDF documents changes with the new parser.** A table whose first column holds groups keeps its columns apart, emphasis that runs over a line end is one span, and the bold entries of a contents list are paragraphs of their own instead of headings. An address that breaks at its own hyphen keeps the hyphen.

### Dependencies
- Re-pinned: `Unpdf` 0.60.0 -> 0.64.1.
- Re-pinned sibling package(s) `FluxCurator` 0.23.0 -> 0.25.0.

## [0.75.0] - 2026-12-24

### Added
- **`PageQuality.StrokeOperators` counts the drawn lines of a PDF page**, next to `FillOperators`, so a line chart, a circuit or a flow diagram can be picked for `PageRendering` or `PageReading`. The rules of a table are lines too.

### Changed
- **Breaking: a time or percentage cell of a workbook reads as the sheet shows it**, in `Text`, `Tables` and `Blocks`, for `.xlsx` and `.xls`: `16:55` instead of `0.7048611111111112`, `26:30` for an elapsed time, `25%` instead of `0.25`. No digit is rounded away (`25.34%` under a `0%` format). **Migration**: code that parses such a cell as a number parses a time or drops the percent sign.
- **Breaking: `PageQuality.IsBlank` is false for a page with drawn lines only**, and such a page is named in `RawContent.PagesWithoutText`. It counted as blank.
- **Text of PDF documents changes with the new parser.** Lines of a title page are kept apart more often, and a contents entry stays with its page number.

### Fixed
- **`PageReading` replaces a page whose embedded font does not say which characters it draws.** The page was painted whole, but its spaces were counted as text that could not be painted, so the read was refused as `render_gaps`. Text in an embedded font under a CMap other than `Identity-H` is now painted; it was missing.
- **Dates of a workbook that counts from 1904 are right.** They were four years and a day early. A number format with a quoted word (`0 "days"`) is no longer taken for a date.

### Dependencies
- Re-pinned: `Unpdf` 0.59.3 -> 0.60.0, `Undoc` 0.33.0 -> 0.34.0, `FluxCurator` 0.22.0 -> 0.23.0.

## [0.74.0] - 2026-12-24

### Added
- **`RawContent.Blocks` is filled: the document's text without Markdown, for the PDF, Word, PowerPoint, Excel and HWP readers.** Each block has its text unescaped (`1. a*b`, not `1\. a\*b`), its kind, heading or list level, page, slide or sheet number, and `Order`; a list marker is in `Props["marker"]`. Tables stay in `Tables`, and their `Props["block_order"]` counts in the same order.
- **A PDF says which of its pages gave no text.** `RawContent.PagesWithoutText`, the hint `pages_without_text` (`"2,5-7"`) and a warning name the pages that show something but have no text, such as scanned pages among typed ones. Such a document came out as completed with nothing to show for it. Pages read through `PageReading` are taken off the list.
- **`PageQuality.TextCharacters`, `FillOperators` and `IsBlank`.** `TextCharacters` is the page's text without image references and whitespace; `Characters` counts them, so a page of picture strips had 312. `IsBlank` tells an empty page from text drawn as outlines, which `FillOperators` hints at.
- **`ExtractOptions.DescribeImages = false`** keeps the images of PDF, Word, PowerPoint and Excel documents, rendered pages and slides included, away from the registered `IImageToTextService`, for a service registered only for `PageReading` or a consumer that describes images itself.
- **`ExtractOptions.PageRendering` adds chosen PDF pages to `RawContent.Images` as pictures of the whole page.** A chart drawn with lines and shapes on a page with readable text is no embedded picture, so nothing carried it. `SelectPages` picks pages by their `PageQuality`; the text stays as it is. `RenderedPage.UnpaintedContentStreams` counts what such a page could not show.
- **`ImageToTextOptions.Purpose` and `PageNumber`** tell the service what it was sent: a page to transcribe, a page whose drawings to describe, a picture in a document, a slide render or a picture file. `ImageExtractionPromptBuilder` asks for a whole transcription of a page render.

### Changed
- **Breaking: a workbook's text repeats a value merged over several rows on each of those rows.** Only the first row had it, so after chunking the other rows no longer said which group they belong to. A value merged over columns is still written once, and `Tables` is unchanged. **Migration**: `ExtractOptions.RepeatMergedCells = false` for the text as before.
- **`PageReading` replaces a page that is almost only pictures.** A page with a page number over image strips counted as readable and kept its strips. It is now replaced when pictures cover at least `PicturePageMinCoverage` (0.5) of it and it has at most `PicturePageMaxCharacters` (50) of its own; text the read left out stays in front of the read. Its pictures are marked `ReadAsPage`.
- **Breaking: content a Word, PowerPoint or Excel document hides is left out by default.** Hidden text, hidden and very hidden sheets, and hidden slides came out like the rest, so a reader of the output saw what the document does not show. They are now in neither `Text`, `Tables`, `Blocks` nor `Images`; the other sheets and slides keep their numbers. A warning and the hints `hidden_sections`, `hidden_characters` and `hidden_images` say how much was left out. **Migration**: `ExtractOptions.IncludeHiddenContent = true` reads it like the rest.
- **Text of PDF and Word documents changes with the new parsers.** PDF heading levels are ranked over the whole document instead of page by page, and footnotes and bullets no longer join the paragraph beside them. A Word paragraph numbered by its style comes out as a list item, and equations come out as text instead of being lost. Re-index if stored chunks should follow.

### Fixed
- **A scan that `PageReading` read no longer reports `extraction_failure_reason = no_text_layer`** with a warning that it needs OCR.
- **Image references no longer lower `PageRead.NativeCoverage`.** Their file names counted as words of the page, so a read that kept all its text could be refused.
- **A JPEG 2000 image is named as one.** Images a PDF stores with `JPXDecode` came out as `application/octet-stream`. They are now `image/jp2` (a JP2-family file, or the `.jp2` / `.jpx` extension) or `image/j2c` (a bare codestream, or `.j2k` / `.j2c`). The bytes are still passed through unconverted.
- **Extracted images in formats other than PNG, JPEG, GIF, BMP and WebP are no longer dropped.** SVG, TIFF, EMF, WMF, JPEG XR and JPEG 2000 images counted as 0x0 pixels, so the default `MinImageDimension` (`--min-image-dimension`, 100) removed them as small. The dimension filter now applies only where the size can be read; `MinImageSize` still applies to all.
- **An extracted image file has the extension of its own format.** With the dimension filter off, those images were written as `.png`. One of an unidentified format is written as `.bin`.

### Dependencies
- Re-pinned third-party packages: `Undoc` 0.31.0 -> 0.33.0, `Unpdf` 0.57.0 -> 0.59.3.
- Re-pinned third-party packages: `HtmlAgilityPack` 1.13.1 -> 1.13.2, `Markdig` 1.6.0 -> 1.8.0.

## [0.73.0] - 2026-12-23

### Added
- **A Word, PowerPoint, Excel or HWP document that holds only images reports `extraction_failure_reason = no_text_layer`**, with a warning, as a scanned PDF does. Its text was image references alone and nothing said so.

### Changed
- **Breaking: the notice inside an HWP distribution document (배포용 문서) is no longer returned as the document's text.** The body of such a file is encrypted and is not read; `Text` held the sentence that asks for a newer viewer, with no warning, and it was indexed as content. `Text` is now empty, `Hints["extraction_failure_reason"]` is `distribution_document`, a warning says so, and the notice is in `Hints["distribution_notice"]`. **Migration**: branch on the hint instead of matching the sentence.
- **Built with the .NET 11 SDK; the packages and the `fileflux` tool (`FileFlux.CLI`) still target `net10.0`.** The rewrites its analyzers asked for change no behaviour: a count check instead of `Any()` in the `chunk` command.

### Dependencies
- `Unhwp` 0.25.0 -> 0.26.0. HWPX text that was lost now comes out: footnotes and endnotes, text after a text box or a note in the same run, line breaks, and non-breaking and fixed-width spaces. A table whose caption holds a table is read whole.
- Re-pinned sibling package(s) `FluxCurator` 0.21.0 -> 0.22.0, `FluxImprover` 0.26.0 -> 0.26.1, `FluxImprover.LMSupply` 0.26.0 -> 0.26.1.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.144.0 -> 0.145.0, `LMSupply.Core` 0.144.0 -> 0.145.0, `LMSupply.Embedder` 0.144.0 -> 0.145.0, `LMSupply.Generator` 0.144.0 -> 0.145.0, `LMSupply.Ocr` 0.144.0 -> 0.145.0, `LMSupply.Transcriber` 0.144.0 -> 0.145.0.

## [0.72.1] - 2026-12-10

### Changed
- **Section titles above PDF tables come out as headings, not as a split header row.** With `Unpdf` 0.57.0 a numbered title set on its own line above a table (for example `9) ...` or `4) ...` in a Korean guide) is read as a `##` heading followed by the table with its real header row. Before, the title was split across the table's first row. Re-extracted PDFs of that shape change text; other measured PDF, DOCX and HWPX samples are byte-identical.

### Dependencies
- Re-pinned third-party packages: `Unpdf` 0.55.1 -> 0.57.0, `Undoc` 0.29.0 -> 0.31.0, `Unhwp` 0.24.1 -> 0.25.0, `Microsoft.Extensions.AI.Abstractions` 11.0.0 -> 11.0.1.
- Re-pinned third-party packages: `Microsoft.Extensions.AI.Abstractions` 11.0.1 -> 11.1.0, `Microsoft.Extensions.Caching.Memory` 11.0.0 -> 11.0.1, `Microsoft.Extensions.DependencyInjection.Abstractions` 11.0.0 -> 11.0.1, `Microsoft.Extensions.Logging.Abstractions` 11.0.0 -> 11.0.1, `Microsoft.Extensions.ObjectPool` 11.0.0 -> 11.0.1, `Microsoft.Extensions.Options.ConfigurationExtensions` 11.0.0 -> 11.0.1.

## [0.72.0] - 2026-12-02

### Changed
- **Breaking (by observation): consecutive `.docx` paragraphs in a code style are read as one fenced code block.** Paragraphs styled `Source Code`, `HTML Preformatted` or `Code` (or based on one of them) come out between code fences with their line breaks and leading spaces kept (in a table cell, as code spans); `HTML Preformatted` and `Code` need a monospaced face, and a paragraph with any text in a proportional face stays prose. They used to come out as separate prose paragraphs without their indentation. Paragraphs that only set a monospace font on the text, with no code style, are unchanged. Re-index `.docx` files that use these styles if stored chunks should follow.
- **`fileflux` help and errors follow `System.CommandLine` 3.** The usage line names the tool command (`fileflux`) instead of the assembly name, a missing required argument is named in the error (`Required argument '<name>' missing for command: '<command>'.`), and an option with a default shows it once as `[default: ...]` (the hand-written «(default: ...)» in those descriptions is removed). Exit codes are unchanged.

### Dependencies
- `Undoc` 0.28.0 -> 0.29.0.
- Re-pinned third-party packages: `Unhwp` 0.24.0 -> 0.24.1, `Unpdf` 0.55.0 -> 0.55.1.
- **Breaking: the `Microsoft.Extensions.*` 11 line.** Re-pinned `Microsoft.Extensions.AI.Abstractions` 10.11.0 -> 11.0.0, `Microsoft.Extensions.Caching.Memory` 10.0.14 -> 11.0.0, `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.14 -> 11.0.0, `Microsoft.Extensions.Logging.Abstractions` 10.0.14 -> 11.0.0, `Microsoft.Extensions.ObjectPool` 10.0.14 -> 11.0.0, `Microsoft.Extensions.Options.ConfigurationExtensions` 10.0.14 -> 11.0.0. The packages keep their `net10.0` target; on a .NET 10 runtime an app now loads the 11.0 builds of `System.Text.Json`, `System.Diagnostics.DiagnosticSource` and the other packages these depend on, app-local over the runtime's own. Migration: a consumer that pins any of these at 10.x directly gets NU1605 on restore - move those pins to 11.0.0 in the same change.
- Re-pinned sibling package(s) `FluxCurator` 0.20.0 -> 0.21.0, `FluxImprover` 0.25.0 -> 0.26.0, `FluxImprover.LMSupply` 0.25.0 -> 0.26.0, `LMSupply.Captioner` 0.143.0 -> 0.144.0, `LMSupply.Core` 0.143.0 -> 0.144.0, `LMSupply.Embedder` 0.143.0 -> 0.144.0, `LMSupply.Generator` 0.143.0 -> 0.144.0, `LMSupply.Ocr` 0.143.0 -> 0.144.0, `LMSupply.Transcriber` 0.143.0 -> 0.144.0.

## [0.71.0] - 2026-11-23

### Fixed
- **Breaking (by observation): the paragraphs of an HTML page are separated by a blank line, and a list item that holds a paragraph keeps its text on the marker's line.** `<p>` elements (and `div` / `section` / `article` blocks that hold text of their own) were written one line apart, which Markdown reads as one paragraph and the paragraph-aware chunkers treat as one: a page of `<p>` elements was cut in the middle of a paragraph, where the same text as Markdown is cut between two. A `<li><p>text</p></li>` was written as a bare marker (`-`) with its text on the next line. Migration: re-index stored HTML documents; chunk boundaries and, for such pages, chunk text change. Paragraphs inside a list item, table cell or definition are not separated further.

- **Breaking (by observation): a definition list (`dl`) of an HTML page is written as one line per term, `Term: definition`.** The terms and definitions were run together on one line (`Term A Definition of A. Term B Definition of B.`), so which definition belongs to which term was lost. Several terms in a row share the definitions after them (`Term C, Term D: ...`); several definitions of one term are joined; a term with no definition stays as it is. Migration: re-index stored HTML documents that use `dl`.

- **Breaking (by observation): a `blockquote` of an HTML page keeps its quote marker.** The quoted paragraphs were written as plain paragraphs, so a quotation read as the author's own text. Each line of a quote is now prefixed with `> ` (an empty line with `>`; a nested quote doubles it), and the paragraphs inside are separated by a `>` line. A code block inside a quote keeps its fence and indentation at column zero (the fence scan that spares code from the refiner does not look through a quote marker). Migration: re-index stored HTML documents that use `blockquote`.

### Dependencies
- Re-pinned third-party packages: `Microsoft.Testing.Extensions.HangDump` 2.5.2 -> 2.5.3.
- Re-pinned third-party packages: `CsvHelper` 34.0.0 -> 34.1.0.
- Re-pinned third-party packages: `Unhwp` 0.23.1 -> 0.24.0.
- Re-pinned sibling package(s) `FluxImprover` 0.24.1 -> 0.25.0, `FluxImprover.LMSupply` 0.24.1 -> 0.25.0.

## [0.70.0] - 2026-11-17

### Changed
- **No change in behavior: the fenced-code scan comes from `FluxCurator.Core` instead of an internal copy.** The 472-line internal `MarkdownFences` is removed; the readers and chunkers call the public `MarkdownFences` of `FluxCurator.Core` (0.20.0, already the pinned floor), so a scan fix is made once.

### Fixed
- **Word and PDF files can be read again on Ubuntu 24.04 and other Linux systems with glibc older than 2.43.** 0.69.0 (and 0.68.0 for Word) pinned `Undoc` 0.27.3 and `Unpdf` 0.54.0, whose `linux-x64` native libraries need glibc 2.43; on a glibc 2.39 system (Ubuntu 24.04, the .NET SDK images) every `.docx`, `.pptx` and `.pdf` failed with `Unable to load shared library 'undoc'` / `'unpdf'` (`GLIBC_2.43 not found`). Both packages are re-pinned to builds that need glibc 2.35 (`Undoc` 0.28.0, `Unpdf` 0.55.0). The CI now also runs on Ubuntu 24.04, where such a library fails to load.
- **Breaking by observation: Word and PowerPoint text changes with `Undoc` 0.28.0 - re-index stored Office documents.** Bullet and list paragraphs of a presentation are written as `- ` list items instead of plain paragraphs, the same bullets inside a Word table cell are `- ` items after the `<br>`, and shapes of a slide are listed in a different order in a file with pictures. Over 20 public Office files 3 changed this way; the rest are identical. A PDF read with `Unpdf` 0.55.0 differs in 4 of 19 public files (a form table's header cells, two press releases, and the bar-chart page of a model card, whose axis and bar labels come out as grid rows instead of loose lines); the HWP / PDF agreement over the public set is the same within 0.004.

### Dependencies
- `Undoc` 0.27.3 -> 0.28.0, `Unpdf` 0.54.0 -> 0.55.0 (see Fixed).

## [0.69.0] - 2026-11-16

### Added
- **A picture file (`.png`, `.jpg`, `.jpeg`, `.webp`, `.bmp`, `.gif`, `.tif`, `.tiff`) is read through the registered `IImageToTextService`.** `ImageDocumentReader` (registered by `AddFileFlux`) turns what the service returns as text into the document, so a photographed receipt or a scanned page saved as an image becomes searchable like the PDF that holds the same scan. It claims only the picture extensions the service lists in `SupportedImageFormats` (compared with or without a leading dot, any case) and none when no service is registered, so a consumer without one keeps «no reader» for pictures — `AddLMSupplyOcr()` reads no TIFF, so with it `.tif`/`.tiff` stay unsupported. A read that found no text carries `Hints["extraction_failure_reason"] = "no_text_in_image"` and a warning; a service that answers with an error message is a failed read (`Status = Failed`, error code `image_read_failed`); a service that throws propagates. The supported extensions can be re-read at any time (`IDocumentReaderFactory.GetAllReaders()`; a DI-less `DocumentReaderFactory` takes `RegisterReader(new ImageDocumentReader(service))` and `GetSupportedExtensions()` changes at once).

### Fixed
- **Breaking by observation: `.tmp` is no longer a supported extension of the text reader.** `TextDocumentReader` claimed `.tmp` next to `.txt`, `.md` and `.json`, so a consumer that builds its «can be memorized» set from the readers' `SupportedExtensions` took every scratch file or unfinished write for a document (a watched folder memorized the scratch files a program dropped every few seconds). `IDocumentReaderFactory.IsExtensionSupported(".tmp")` is `false` now, `GetExtensionReaderMapping()` has no `.tmp` entry and `GetReader("x.tmp")` returns no reader, so a `.tmp` file is an unsupported format like any other unknown extension. Migration: a consumer that really keeps text in `.tmp` files copies or renames them to `.txt` (or reads them itself) before handing them to FileFlux.
- **An HTML `<pre>` code block comes out as a fenced block with the code as it was written.** The reader added one empty line before the closing fence to every block whose code ended with a line break (almost every highlighted block), and it opened every block with three backticks, so a code sample that held a fence line (a Markdown sample in a page) closed the block early. The line break that ends the code is now the one before the closing fence, and the fence is longer than any run of backticks that starts a line of the code. Measured over seven real pages with code (71 indented lines, blank runs, comment-looking text): every line was already kept; only the trailing empty line and the fence collision were wrong. A line break right after a bare `<pre>` start tag (`<pre>\ncode`) is dropped as browsers do instead of becoming an empty first line of the code; a line break inside `<code>` stays.
- **A line that starts with `(1)` and continues a line ending in a colon, comma or semicolon is no section title.** The numbered-section step read a paragraph wrapped at a column (`... trigger:` / `(1) The server is exposed to an untrusted network ...`) as a level-3 heading, so the chunk heading path of everything after it named a clause of a sentence. A numbered line directly under a line that has not finished its sentence stays text; one after a blank line, a finished sentence or a heading is a title as before.
- **A code block that is larger than a chunk keeps its HTML comments, its indentation and its blank lines in both parts.** A block cut across two chunks is not a closed fence in either (the head has an unclosed fence, the tail starts with a closing fence), so the removal of internal markers from the chunk text took every HTML comment out of it and collapsed its blank lines. A chunk that is part of a cut block - found from the chunk position in the text it was cut from, so a piece from the middle of a block that holds no fence line is covered too, and from the chunk text itself (an unclosed fence, an odd number of fence lines) for chunks without a position - now loses only FileFlux own structural markers (the closed set the readers write: `<!-- CODE_START -->`, `<!-- HEADING_START:H2 -->`, `<!-- LIST_START:UNORDERED -->`, `<!-- TABLE_START -->`, the image and image-section markers, the three table notes, the source-span marker); any other comment - also one with the shape of a marker, like `<!-- FOOTER_END -->` - and the blank lines stay, and the first line of the tail keeps its indentation. A chunk without a cut fence is cleaned as before (every comment outside code goes, closed code blocks are untouched). The same removal also repairs a structural marker that a chunker had glued to the fence line after it (`<!-- CODE_START -->```xml`, from the overlap seam fixed in FluxCurator).
- **A text, Markdown, HTML or CSV file that another program holds open for writing is read on Windows.** The readers opened the file asking to deny writers, so a document its editor had open was refused with «being used by another process» exactly when it was most often asked about; they open it shared for read, write and delete now, as do the format probe and the Word, Excel and PowerPoint paths that read the file's bytes, the slide renderer and the metadata cache key. Word, PDF, Excel and PowerPoint documents were read through parsers that already shared, so only the text-based readers changed behaviour; nothing changes on macOS or Linux, which do not enforce share modes.
- **A text, Markdown, HTML or CSV file saved as UTF-16 without a byte order mark is read as text.** It used to come out with a NUL between every character (NUL is valid UTF-8, so the strict UTF-8 step accepted it) or, for a Korean-only file, as garbage; no warning was given. The shared decoder now recognises UTF-16 (either byte order) by its NULs when there is no byte order mark; a file with a byte order mark, UTF-8 and CP949 are read as before.
- **A text, Markdown, HTML or CSV file saved as UTF-32 without a byte order mark is read as text too.** Like UTF-16 before it, such a file came out with three NULs between every ASCII character (NUL is valid UTF-8, so the strict UTF-8 step accepted it). The shared decoder now recognises UTF-32 (either byte order) when every character has the shape of a code point (its highest byte 0, the next at most 0x10); UTF-8 and CP949 text, which has no NUL, is never taken for it, and a file with a byte order mark is read by the mark as before. An HTML page saved as UTF-16 whose `<meta charset>` says `utf-8` was already read by its bytes (checked, now pinned by facts).
- **Breaking by observation: cancelling a read that goes through an image-to-text service now cancels, even when that service answers the cancelled call with an error message.** `ImageDocumentReader` and the PDF page reading (`ExtractOptions.PageReading`) counted such an answer as a failed read (a PDF came back with every selected page marked `read_failed`, a picture as a failed extraction), and the image description of the Word, PowerPoint, Excel and PDF readers, `RefiningOptions.ProcessImagesToText` and the image processor of the output writer took it for a picture without text - a call nobody was waiting for any more returned as a finished one. All of them now throw `OperationCanceledException` when the caller's token is cancelled. Services that let the cancellation propagate (the LMSupply OCR and captioner services do) are unaffected; an adapter that turns every exception into an error message needs no change.

- **A line that starts with `#` inside a fenced code block (a shell comment, a preprocessor directive) is no longer read as a heading.** The chunks after such a block carried a `Location.HeadingPath` (and `HierarchyPath`) made of the comment text, with the real heading above it lost. Every step that reads Markdown headings now skips fenced blocks - backtick and tilde fences, a fence closed only by an equal or longer one, an unclosed fence running to the end of the text, a fence inside a list item: the section/heading-path calculation of both processors, the numbered-section conversion, the Markdown normalizer's heading rules (it no longer removes a lone `#`, demotes a `# (note)` or re-levels a `#####` line inside a block) and the converter's blank-line rule. Chunk boundaries were not affected (measured with the paragraph strategy).
- **The default refining no longer deletes the closing fence of a code block.** `FluxDocumentProcessor` removed any short line without lowercase letters that occurs three or more times as a «running header» - so a document with three or more fenced code blocks lost every closing `` ``` `` (and the `<!-- CODE_END -->` marker), which left the first block unclosed to the end of the text. The refining steps now leave fenced blocks alone (a line of code that looks like a page number, a separator or a repeated all-caps word is code), a line with no letter and a structural marker comment are never taken for a header, and `ConvertBlocksToMarkdown` no longer adds a blank line before a block's closing fence.
- **A fenced code block comes out of both processors exactly as it went in.** The cleaning, normalizing and deduplicating steps treated a block as prose: every line lost its indentation (a Python or YAML sample changed meaning), a line that repeats (`}` `}` `}`, `END` `END`) was collapsed to one, runs of blank lines inside the block were cut to one (the legacy parser also cut the block at its blank lines and trimmed each piece), trailing spaces and tabs were stripped. The refining steps of `FluxDocumentProcessor` and the stateful processor, the Markdown normalizer, the parser's section rebuild and the chunk content cleanup now hide each fenced block from the step (one placeholder line) and put it back as written; a step that loses the placeholder is skipped for that text instead of losing code. The Markdown reader still writes every fence with backticks (a `~~~` fence comes out as a backtick fence; a backtick in a tilde fence's info string is dropped, which would have turned the opening line into text). The same hiding now covers the converter's whitespace step (blank lines inside a block), the chunk content cleanup (an HTML comment that is part of a sample is no longer deleted from the chunk text) and the table-of-contents demotion; the converter finds a block by its fence (a ```` ````md ```` block that shows a fence is no longer cut at its inner fence lines); a closing fence indented more than three columns deeper than its opening is code, not the end of the block; the Markdown normalizer's action line numbers and the legacy parser's section offsets refer to the text that was passed in, not to a text with the blocks folded away. Only a closed fence is hidden from a text step, and a bare line of four or more tildes is a separator.
- **The LLM refinement (`LlmRefiner`) no longer sends fenced code to the model, and no longer rewrites it.** Each pass told the model to join lines that end without punctuation, fix look-alike characters, drop what repeats and re-level `#` lines, and a model followed that on code: with a local model the OCR pass rewrote the identifier `O0` to `00` in a code block. Each closed block is now hidden from every pass (one marker line each) and put back exactly as written (a fence that is never closed in the text sent is not a block); a pass is no longer started because code looks like a scan error (`O0`, `100`, `rn`), a broken line (`cd build` above `make all`) or a heading (`# comment`), and code does not count toward the length a pass needs. An answer that loses, repeats, moves or wraps a marker is not applied, and a text that already holds a marker line of its own is not sent: the pass is reported as `Failed` with the new reason `LlmRefinementPass.CodeBlockLost` (`code_block_lost`) and the text is kept. A text with no fenced block gets the prompts it always got.
- **A `{...}` in the text of a Markdown file is kept.** The Markdown reader's Markdig pipeline had the generic-attributes extension on, which reads a `{...}` after a word or in a heading as an attribute list and takes it out of the text: a heading such as ``### Options `{...}` `` or ``### GET /messages/{id}`` came out as «Options `» / «GET /messages/», so the chunks' `Location.HeadingPath` and `Section` named a heading that does not exist, and a paragraph's `{placeholder}` vanished. The reader uses no attributes, so the extension is off; **Breaking by observation:** a `{#id}` or `{.class}` after a heading, or a `{width=50%}` / `{target=_blank}` after an image or a link, which used to be removed, now stays in the text as the document wrote it.
- **A numbered line that holds two sentences is no longer promoted to a heading.** With `BuildSections` a line starting with `③`, `(1)` or `1.` counts as a section title when it is short and does not end in a full stop; a paragraph hard-wrapped at its points («… ② …⏎③ …한다. 추천의 근거는 …») put a clause of that paragraph into the chunks' heading path. A title is one phrase now: a sentence end followed by more words (`한다. 추천의`, `done. Then`) rules the line out; a short abbreviation before the stop (`vs.`, `e.g.`, `Fig.`, `Dr.`) or a stop followed by a digit is no break, so `Closed vs. open model refusal comparison`, `Fig. 3 Results` and `Version 2.0 notes` are still titles.
- **A numbered item of a list in a Markdown file is no longer promoted to a heading.** With `BuildSections` the refining turns a numbered line that looks like a title into a heading; an item written as «1. open the page» with a detail line under it, which is not a run of consecutive numbered lines, was taken for a section title, so a chunk's `Location.HeadingPath` carried the whole item as its last element (37 of 49 wrong path elements over 204 Markdown files). Lines inside the Markdown reader's list markers are items now and are left alone; numbered lines of text without structure are promoted as before.
- **A fenced code block under a list item, a definition or a quote keeps its blank lines.** The Markdown reader writes such a block indented (or prefixed with `> `) and dropped every empty line while doing so, so a sample in a numbered step lost the blank lines between its statements (found by reading 204 Markdown files with 2088 code blocks through the default path: the nine files with a changed block were all blocks under a list item). Blank lines between blocks are still dropped.
- **The default refining no longer deletes every line that starts with `주`.** The company-name header rule was written as `^(주)|(주식회사)\s*\S+$` - a regular-expression alternation whose first branch matched any line beginning with `주` (`주요 기능`, `주의: …`), so those lines vanished from `FluxDocumentProcessor` output. It now matches the header forms `(주) <name>` and `주식회사 <name>` only.
- **A chunk that starts at a heading has only that heading's section in its heading path.** A section ended on the character where the next heading of its level starts and was still counted as containing it, so a chunk starting at `## C` got `A > B > C` instead of `A > C`.
- **The Markdown reader writes a code block that shows a fence with a longer fence.** A ```` ```markdown ```` sample inside a ```` ```` ```` block ended the block at its first inner fence line; the fence of the written block is now longer than any run of backticks in its code.

### Changed
- **Breaking: the detected language of short Latin-script text is `unknown` instead of a guess, and its confidence now means something.** `LanguageDetector.Detect` (document `Language` / `LanguageConfidence` in the metadata, a chunk's language, the LMSupply OCR service's `DetectedLanguage`) labelled a few words with whatever NTextCat's best candidate was — `Invoice` and `Importo totale: 42,00 EUR` came out `pt`, `Factuur` `fr` — and reported a confidence of 0.50-0.51 for every Latin-script text, right or wrong, so `IsLanguage(text, code)` with its default 0.6 could never be true for one. It now answers `("unknown", 0.0)` when the best candidate is not measurably better than the second (a relative distance gap under 0.002; every wrong label measured sat at 0.0012 or less, every sentence of 42+ characters at 0.0043 or more), and the confidence spends the observed range (about 0.6 for a short sentence, 0.8-0.97 for a paragraph). Sentences keep their label; Hangul/Kana/Han detection is unchanged. `LanguageDetector.DetectMultiple` is calibrated the same way: its confidences were about 0.33 each for three candidates whatever the text (inverse NTextCat distances, all near 4000, normalised); they are now a distribution over the candidates that sums to 1 - near 1 for a paragraph, spread evenly for a few words - and a Korean, Japanese or Chinese text is answered by that one language, as `Detect` does, instead of by Latin-profile guesses. Migration: treat `unknown` as «not enough text to tell» (it was already a possible value); a threshold you set on the old 0.5-scale confidence should be re-read — a sentence-length text now clears 0.6.
- **Breaking: a language hint the speech model does not decode now throws.** `LMSupplyTranscriberService` and `LMSupplyTranscriberOptions.Language` pass the hint to LMSupply 0.140.0, which checks it: an ISO 639-1 code, an English name (`"korean"`) or a code with a region (`"ko-KR"`) becomes the code; `null`, empty or white space mean *identify the language*; any other value (`"xx"`, `"kor"`), or a code the chosen model does not transcribe, throws an `ArgumentException` listing the accepted codes. Before, such a value was dropped, the model chose a language of its own and `AudioTranscript.Language` echoed the wrong code. Migration: pass `null` for automatic detection.

### Dependencies
- Re-pinned sibling package(s) `FluxImprover` 0.23.0 -> 0.24.0, `FluxImprover.LMSupply` 0.23.0 -> 0.24.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.139.0 -> 0.140.0, `LMSupply.Core` 0.139.0 -> 0.140.0, `LMSupply.Embedder` 0.139.0 -> 0.140.0, `LMSupply.Generator` 0.139.0 -> 0.140.0, `LMSupply.Ocr` 0.139.0 -> 0.140.0, `LMSupply.Transcriber` 0.139.0 -> 0.140.0.
- Re-pinned third-party packages: `xunit.v3` 4.0.2 -> 4.0.3.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.140.0 -> 0.141.0, `LMSupply.Core` 0.140.0 -> 0.141.0, `LMSupply.Embedder` 0.140.0 -> 0.141.0, `LMSupply.Generator` 0.140.0 -> 0.141.0, `LMSupply.Ocr` 0.140.0 -> 0.141.0, `LMSupply.Transcriber` 0.140.0 -> 0.141.0.
- Re-pinned sibling package(s) `FluxImprover` 0.24.0 -> 0.24.1, `FluxImprover.LMSupply` 0.24.0 -> 0.24.1.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.141.0 -> 0.142.0, `LMSupply.Core` 0.141.0 -> 0.142.0, `LMSupply.Embedder` 0.141.0 -> 0.142.0, `LMSupply.Generator` 0.141.0 -> 0.142.0, `LMSupply.Ocr` 0.141.0 -> 0.142.0, `LMSupply.Transcriber` 0.141.0 -> 0.142.0.
- Re-pinned sibling package(s) `FluxCurator` 0.19.0 -> 0.20.0, `LMSupply.Captioner` 0.142.0 -> 0.143.0, `LMSupply.Core` 0.142.0 -> 0.143.0, `LMSupply.Embedder` 0.142.0 -> 0.143.0, `LMSupply.Generator` 0.142.0 -> 0.143.0, `LMSupply.Ocr` 0.142.0 -> 0.143.0, `LMSupply.Transcriber` 0.142.0 -> 0.143.0.

## [0.68.0] - 2026-11-09

### Added
- **`ImageInfo.Properties["reference_name"]` names the picture the way the extracted text does.** The Markdown of a Word, PowerPoint or Excel file refers to a picture by the media part's file name (`![](image3.png)`) while `ImageInfo.Id` is the resource id (`rId11`), and nothing connected the two: a consumer that stores the image under its id could not find the file a reference names. Every reference in a Word document's text now matches the `reference_name` of exactly one image (PowerPoint and Excel set the same key from the same source); the text itself is unchanged.
- **`fileflux extract` / `chunk` / `process` show the reader's notes and a note for a file that gave no text.** A non-empty file that produced 0 characters (a workbook or document in a layout the reader does not understand, a blank page) printed "Extracted successfully" with a table row of zero and nothing else; `RawContent.Warnings` was never shown. The notes now print as `Warning:` lines under the result and are written to `info.json` as a `warnings` array (only when there is something to say, so the `info.json` of a clean run is unchanged). The exit code is still success.
  Library: `ExtractionResult.Warnings` carries them from `ExtractToDirectoryAsync` / `ChunkToDirectoryAsync`; `ExtractionWarnings.Collect(rawContent, fileSize, text)` builds the list for a caller that runs its own pipeline.
- **Any reader's "read but found nothing" is now marked, not only the PDF reader's.** `ExtractAsync` (and the stateful processor) set `Hints["extraction_failure_reason"] = "empty_extraction"` and add a warning ending in `[empty_extraction]` when a non-empty source gives no text, no image and no table and the reader has given no reason of its own (the PDF reasons `no_text_layer`, `blank_page`, … are never overwritten). A consumer that stores the hints (FluxFeed passes them through) can tell an empty read from a short document. `EmptyExtraction.Note(rawContent, sourceLength)` is the same mark for a caller that runs a reader directly.

### Dependencies
- Undoc 0.27.1 -> 0.27.3 (see Fixed).
- Re-pinned third-party packages: `Markdig` 1.5.1 -> 1.6.0, `Unpdf` 0.53.1 -> 0.54.0.

### Changed
- **Breaking** (behaviour): PDF reading moves from Unpdf 0.52.1 to 0.53.1, and more PDF tables now come out as Markdown tables where they were flowing text.
  A table ruled across only (horizontal rules, no vertical rules; Word draws each such rule as one rectangle per cell), a table drawn with double rules, records ruled
  apart inside a frame (a short key with a wrapped description) and a table whose title spans its columns are now read as tables; a header band
  that does not line up in columns stays in its table, and a chart's axis labels, a diagram's boxes or an equation read as a grid of mostly empty cells are written as one
  paragraph per row. A page turned by `/Rotate` is read as it is shown, and a page body set in two columns is no longer read as a table. On 188 table pages of a public
  document-parsing benchmark, 44 pages came out with no table before and 39 now; across its five non-math sets the benchmark's own scorer goes from 53.4 % to 54.5 %
  (71 checks gained, 5 lost; the 5 are tables with narrow gaps between columns in 3 files that now read as fewer columns), and 99 of its 845 outputs differ.
  Styled text that contains a link is written as one emphasis around the whole run (`**Read [the docs](url) now**`) instead of separate bold pieces around the link; the words are the same (7 of 845 benchmark PDFs differ, none in any check).
  The words of a chart or figure (axis labels, bar values) can come out in a different order, and a value that used to be dropped from a chart is kept; the header cell that spans several columns of a table can sit one column over.
  Migration: none for code; a consumer that stored PDF chunks keeps the old text until the document is re-indexed.

### Fixed
- **Breaking by observation: the rule-based metadata extractor labels a document by its language, not by one character.** `RuleBasedMetadataExtractor` (the metadata fallback when no AI enricher answers) reported `language: "ko"` for any text containing a single Hangul syllable, `"zh"` for any text containing a CJK ideograph (checked before kana, so ordinary Japanese with kanji read as Chinese) and `"en"` for every other script, French and German included. It now uses the shared `LanguageDetector` (script ratios for Korean, Japanese and Chinese; a statistical identifier for the rest) and reports `"unknown"` when it cannot tell instead of guessing English. The stored `language` of English documents that quote one Korean name, of Japanese documents with kanji, and of non-English Latin-script documents changes: re-extract rather than diff.
- **A nested Markdown list, and anything else under a list item, is no longer dropped.** The reader kept only the first paragraphs of each top-level bullet, so `- Mike` with `  - November` and `    - Oscar` under it was stored as `Mike` alone - every nested item, and a code block, quote or table inside an item, vanished without a trace. Each level is now written indented under its parent (`• Mike` / `  • November` / `    • Oscar`), and an item's second paragraph, code block and quote follow it indented; only the outermost list carries the `LIST_START` / `LIST_END` markers. Chunks you already stored keep the old text until the document is re-indexed.
- **An HTML line break inside Markdown text, or inside a heading, link, caption or table cell of an HTML page, no longer fuses the words around it.** `Golf<br>Hotel` in Markdown was stored as `GolfHotel` and `<td>Anna<br>Berta</td>` in HTML as `AnnaBerta`; the same held for two paragraphs in one cell. A `<br>` in Markdown text is now a line break, in a Markdown table cell it stays `<br>`, and in the HTML text of a heading, link, caption or cell a line break or the edge of a block element counts as a space. Markup inside a word (`un<b>believ</b>able`) still adds none.
- **A text, Markdown or HTML file saved in CP949 / EUC-KR keeps its Korean.** The readers decoded every file as UTF-8 with the replacement fallback (the intended fall-back to another code page never fired, because that decoder does not throw), so an older Korean `.txt`, `.md` or web page came out as a run of U+FFFD with no error; only the CSV reader had the CP949 fall-back. One decoder now serves the text, Markdown, HTML and CSV readers: a byte order mark (UTF-8, UTF-16, UTF-32), then strict UTF-8, then - for HTML - the charset the page declares (`<meta charset>`, `ks_c_5601-1987`, `windows-1252`, ...), then CP949. A file that is valid UTF-8 reads as before. Chunks you already stored from such a file hold the replacement characters until the document is re-indexed.
- **An HTML nested list or a table inside a cell is no longer written twice.** `<ul><li>Jakob<ul><li>Kaufmann</li></ul></li></ul>` came out with `Kaufmann` once as an item of the outer list and again as the inner list; a nested ordered list was numbered `1. Norbert`, `1. Otto`, `2. Otto`; the rows of a table inside a cell were repeated after the outer table. Each item and row is now written once, in its own list or table (the inner table's text stays with its cell). Chunks you already stored keep the repeated text until the document is re-indexed.
- **Three more Markdown alterations are gone.** A list that starts at `3.` is numbered 3, 4, ... (it was renumbered from 1); the term of a definition list (`Term` then `: definition`) is written with its definitions (only the definitions came out); and a literal pipe in a table cell (`a \| b`) stays escaped (it was written bare, which cut the cell in two and gave the row a column the header does not have).
- **Breaking by observation: the words on either side of a soft line break in a Word or PowerPoint file stay two words.** A Shift+Enter line break inside a paragraph (an address, a form label, a verse, a signature block) was dropped by the Markdown conversion, so `Street 1<break>City` was stored as `Street 1City` and a search for either word missed; a Word page break fused the same way. The words are now separated by a space (a hard break is not written by default; Undoc's `preserve_line_breaks` render option exists for callers that want lines kept). The change applies to `.docx`, `.pptx` and the legacy `.doc`/`.ppt` readers (via Undoc 0.27.3, which also keeps a full stop inside bold text where it was written). Over 246 public and generated Office files only one output changed; stored text of files that contain a soft line break changes - re-index them.
- **An .xlsx written by the Open XML SDK is no longer read as an empty document.** A workbook whose spreadsheet XML spells its elements with a prefix (`x:worksheet`, `x:row`, `x:c`; what the SDK writes for a part built from typed elements, so any .NET report generator produces it) gave no sheets, no rows and no error with Undoc 0.27.1; it now reads like its unprefixed twin. A Word document with another prefix (`ns0:`, `x:`) reads as well. A workbook that declares no sheet, or a sheet whose part is missing, still reads as empty.
- **A sentence that names an image marker is no longer replaced by an image.** In plain text and Markdown, a line such as `Write [image:diagram] where a picture belongs.`, a line mentioning `[img_5]`, or one mentioning an `<!-- IMAGE_START:IMG_1 -->` comment was stored as just `![diagram](embedded:img_000)`
  (or the image reference of the first marker), dropping every other word of the line. Only a line that is a placeholder by itself is converted now; a line that already holds an embedded image reference is kept as written. Chunks you already stored keep the old text until the document is re-indexed.
- **A `#` inside a line no longer cuts the paragraph or the table around it.** Plain text, Markdown, HTML, PowerPoint and CSV content went through a blank-line rule that took `# ` anywhere in a line for a heading: `I write C# daily` followed by `and enjoy it.` was split into two paragraphs, and a table row whose cell began with `# ` (a CSV cell `# not a heading`) ended the table there, so the rest of its rows came out under a `<!-- table: Complex table structure (missing separator) -->` hint without a header. The rule applies to a heading at the start of a line only (and the same for a bare code fence). Words were never lost; chunk boundaries and table structure were wrong.

## [0.67.0] - 2026-11-03

### Changed
- **Breaking** (behaviour): PDF reading moves from Unpdf 0.48.0 to 0.52.1, and extracted PDF text changes in three ways. **Hyperlinks now come out as Markdown links**
  (`[text](https://...)`; a 16-link model card went from plain text to links), so a consumer that chunks or embeds PDF text sees URLs in it. Table rows whose decimals were split
  across lines (`0. 899`) read whole, and a form row whose label and options were interleaved across columns reads in order. A page set in a fixed-pitch font stays prose
  (Unpdf 0.50.0 - 0.51.0 rendered it as a single code block). On 18 real PDFs (8 forms, 10 press releases) 16 extractions are
  byte-identical and 2 differ only by the form-row and heading gains. Migration: strip `[text](url)` to `text` before chunking if URLs are unwanted.
- **Breaking: CSV/TSV parsing moves to CsvHelper 34.0.0** (a major release that replaced `CsvParser`/`CsvConfiguration` with a new
  `CsvReader`). The extracted tables are unchanged on 56 constructed cases and 86 real CSV/TSV files except for two malformed inputs:
  a quoted field followed by more text keeps its escaped quote (`"x""y"z` reads `x"yz`, was `xyz`), and a U+FEFF at the very start of
  already-decoded text is dropped. Migration: a consumer that references CsvHelper directly alongside FileFlux must move to 34.x
  (the new reader API; `CsvHelper.Configuration` no longer exists).

### Fixed
- **A paragraph that starts with a link keeps its link text**: in Markdown, plain-text and HTML input (`<p><a href="u">FileFlux</a> reads ...`), `[FileFlux](https://...) reads` came out as
  `- (https://...) reads` - the link text lost and the paragraph turned into a list item; `[1](...)` became a numbered item. A `]` followed by `(`, `[` or `:` closes a link, a
  reference or a definition, not a list marker. Present in every earlier release; PDF links (Unpdf 0.52.1) make it more likely to be met.
- **Sentences and headings that start like a list marker keep their text** (plain-text, Markdown and PDF input): `Dr. Smith arrived` came out as `- Smith arrived`, `v1.2 was released` as
  `- 2 was released`, `U.S. policy` as `- S. policy`, `No. 5 is next` as `- 5 is next`, `3.14 is pi` as `3. 14 is pi`; in PDFs a numbered heading read `2. 1 Quantization` and a decimal `93. 4`.
  A list marker is now a number of up to three digits, one letter or a short roman numeral closed by `)` (`1)`, `(a)`, `ii)`), or a bracketed `[1]`/`[a]` followed by a space;
  letters or digits followed by `.` are text (`1. item` was and stays Markdown). Behaviour change for a consumer that relied on `a. item` or `Note) item` becoming `- item`.
  Present in every earlier release.
- **HTML: the word after an inline link or inline code is no longer fused to it**: `Read <a href="u">the docs</a> for more` extracted as `Read [the docs](u)for more` and
  `Run <code>x</code> first` as `Run `x`first`. The reader wrote every text node followed by a space but left none after a link or inline code. Present in every earlier release.

### Dependencies
- Re-pinned third-party package `Unpdf` 0.48.0 -> 0.52.1 (PDF reading; see Changed).
- Re-pinned third-party package `Undoc` 0.27.0 -> 0.27.1 (Word, Excel, PowerPoint reading): extracts the same text on 21 public Office files.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.136.0 -> 0.137.0, `LMSupply.Core` 0.136.0 -> 0.137.0, `LMSupply.Embedder` 0.136.0 -> 0.137.0, `LMSupply.Generator` 0.136.0 -> 0.137.0, `LMSupply.Ocr` 0.136.0 -> 0.137.0, `LMSupply.Transcriber` 0.136.0 -> 0.137.0. LMSupply 0.137.0 changes the token estimate it falls back to when a local server reports no usage: Korean text now counts about 2.5x more tokens than before, English slightly fewer, digits more.
- Re-pinned third-party packages: 13 .NET servicing pins (Microsoft.EntityFrameworkCore, Microsoft.Extensions) 10.0.13 -> 10.0.14 (the 10.0.14 security servicing release); `Microsoft.SourceLink.GitHub` 10.0.402 -> 10.0.403; `Markdig` 1.4.2 -> 1.5.0; `Spectre.Console` 0.55.2 -> 0.57.2; `System.CommandLine` 2.0.13 -> 2.0.14.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.137.0 -> 0.138.0, `LMSupply.Core` 0.137.0 -> 0.138.0, `LMSupply.Embedder` 0.137.0 -> 0.138.0, `LMSupply.Generator` 0.137.0 -> 0.138.0, `LMSupply.Ocr` 0.137.0 -> 0.138.0, `LMSupply.Transcriber` 0.137.0 -> 0.138.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.138.0 -> 0.139.0, `LMSupply.Core` 0.138.0 -> 0.139.0, `LMSupply.Embedder` 0.138.0 -> 0.139.0, `LMSupply.Generator` 0.138.0 -> 0.139.0, `LMSupply.Ocr` 0.138.0 -> 0.139.0, `LMSupply.Transcriber` 0.138.0 -> 0.139.0.
- Re-pinned third-party packages: `Markdig` 1.5.0 -> 1.5.1.

## [0.66.0] - 2026-10-26

### Changed
- **Breaking** (behaviour): the LLM refiner's prompt-token estimate comes from FluxCurator's per-character-kind estimate (o200k_base ratios) instead of a local
  rule — Korean text counts about 2.5× more tokens than before (it was read near English), English about the same. No code change;
  limits compared with these counts are reached sooner on Korean text.

### Dependencies
- `FluxCurator` 0.18.1 -> 0.19.0 (its per-character-kind token estimate; chunk sizes follow it).

## [0.65.3] - 2026-10-24

### Fixed
- **HWPX body text no longer comes out struck through.** Unhwp 0.23.1 (from 0.23.0) stops reading a character shape's `3D`
  strikeout line kind as a strike, which Hancom writes on ordinary text: government press releases in HWPX had headings and
  whole paragraphs wrapped in `~~…~~` (7 of 10 in a press-release set; 0 after). HWP 5.0 superscript, subscript and strikeout
  are read from the right bits.

### Dependencies
- `HtmlAgilityPack` 1.12.4 -> 1.13.1, `Markdig` 1.3.2 -> 1.4.2, `System.CommandLine` 2.0.8 -> 2.0.13.
- `Unpdf` 0.44.0 -> 0.48.0, `Undoc` 0.25.0 -> 0.27.0 — extraction output unchanged on a 19-document set (13 PDF, 5 PPTX, 1 DOCX; byte-identical apart from timestamps).

## [0.65.2] - 2026-10-23

### Fixed
- **The CLI's local (LMSupply) completion provider now formats prompts with the model's chat template and honours thinking mode
  and `ThrowOnTruncation`.** It used a hand-written `User:`/`Assistant:` transcript; generation now goes through `FluxImprover.LMSupply`.
  Default temperature (0.7) and the 2048-token limit are unchanged.
- **`IMetadataEnricher.EnrichBatchAsync`'s documentation no longer promises a token-optimised single request.** It answers
  cached requests from the cache and makes one `EnrichAsync` call per other request, in order — as the tutorial says.

### Dependencies
- Re-pinned sibling package(s) `FluxCurator` 0.18.0 -> 0.18.1, `LMSupply.Captioner` 0.131.0 -> 0.132.0, `LMSupply.Core` 0.131.0 -> 0.132.0, `LMSupply.Embedder` 0.131.0 -> 0.132.0, `LMSupply.Generator` 0.131.0 -> 0.132.0, `LMSupply.Ocr` 0.131.0 -> 0.132.0, `LMSupply.Transcriber` 0.131.0 -> 0.132.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.132.0 -> 0.133.0, `LMSupply.Core` 0.132.0 -> 0.133.0, `LMSupply.Embedder` 0.132.0 -> 0.133.0, `LMSupply.Generator` 0.132.0 -> 0.133.0, `LMSupply.Ocr` 0.132.0 -> 0.133.0, `LMSupply.Transcriber` 0.132.0 -> 0.133.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.133.0 -> 0.134.0, `LMSupply.Core` 0.133.0 -> 0.134.0, `LMSupply.Embedder` 0.133.0 -> 0.134.0, `LMSupply.Generator` 0.133.0 -> 0.134.0, `LMSupply.Ocr` 0.133.0 -> 0.134.0, `LMSupply.Transcriber` 0.133.0 -> 0.134.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.134.0 -> 0.136.0, `LMSupply.Core` 0.134.0 -> 0.136.0, `LMSupply.Embedder` 0.134.0 -> 0.136.0, `LMSupply.Generator` 0.134.0 -> 0.136.0, `LMSupply.Ocr` 0.134.0 -> 0.136.0, `LMSupply.Transcriber` 0.134.0 -> 0.136.0.
- Re-pinned sibling package(s) `FluxImprover` 0.22.0 -> 0.23.0, `FluxImprover.LMSupply` 0.22.0 -> 0.23.0.

## [0.65.1] - 2026-10-20

### Changed
- **HWP: automatic paragraph numbering and bullets are in the text** (Unhwp 0.23.0). A head that comes from the document's
  numbering definition — «1. 행사 개요», a «■» bullet — was missing, or written as a literal «1. »/«-» whatever the
  definition said. Also from that release: a floating text box inside a table cell (an addressee list, a seal line) follows
  its table instead of sitting in the cell, and an HWP 5.0 document with outline styles finds its numbered section titles
  as headings (fewer false headings from formula or date lines). On eight public law.go.kr forms read as HWP and as PDF, no
  character of the old text is lost; the two heads above are now there, matching an independent extraction of the PDF.

### Dependencies
- `Unhwp` 0.20.0 -> 0.23.0.
- Re-pinned sibling package(s) `FluxCurator` 0.16.0 -> 0.17.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.122.0 -> 0.123.0, `LMSupply.Core` 0.122.0 -> 0.123.0, `LMSupply.Embedder` 0.122.0 -> 0.123.0, `LMSupply.Generator` 0.122.0 -> 0.123.0, `LMSupply.Ocr` 0.122.0 -> 0.123.0, `LMSupply.Transcriber` 0.122.0 -> 0.123.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.123.0 -> 0.124.0, `LMSupply.Core` 0.123.0 -> 0.124.0, `LMSupply.Embedder` 0.123.0 -> 0.124.0, `LMSupply.Generator` 0.123.0 -> 0.124.0, `LMSupply.Ocr` 0.123.0 -> 0.124.0, `LMSupply.Transcriber` 0.123.0 -> 0.124.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.124.0 -> 0.125.0, `LMSupply.Core` 0.124.0 -> 0.125.0, `LMSupply.Embedder` 0.124.0 -> 0.125.0, `LMSupply.Generator` 0.124.0 -> 0.125.0, `LMSupply.Ocr` 0.124.0 -> 0.125.0, `LMSupply.Transcriber` 0.124.0 -> 0.125.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.125.0 -> 0.126.0, `LMSupply.Core` 0.125.0 -> 0.126.0, `LMSupply.Embedder` 0.125.0 -> 0.126.0, `LMSupply.Generator` 0.125.0 -> 0.126.0, `LMSupply.Ocr` 0.125.0 -> 0.126.0, `LMSupply.Transcriber` 0.125.0 -> 0.126.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.126.0 -> 0.127.0, `LMSupply.Core` 0.126.0 -> 0.127.0, `LMSupply.Embedder` 0.126.0 -> 0.127.0, `LMSupply.Generator` 0.126.0 -> 0.127.0, `LMSupply.Ocr` 0.126.0 -> 0.127.0, `LMSupply.Transcriber` 0.126.0 -> 0.127.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.127.0 -> 0.128.0, `LMSupply.Core` 0.127.0 -> 0.128.0, `LMSupply.Embedder` 0.127.0 -> 0.128.0, `LMSupply.Generator` 0.127.0 -> 0.128.0, `LMSupply.Ocr` 0.127.0 -> 0.128.0, `LMSupply.Transcriber` 0.127.0 -> 0.128.0.
- .NET runtime packages 10.0.12 -> 10.0.13 (`Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore.Sqlite`) — the servicing band LMSupply's next release requires.
- Re-pinned sibling package(s) `FluxCurator` 0.17.0 -> 0.18.0, `FluxImprover` 0.20.0 -> 0.21.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.128.0 -> 0.129.0, `LMSupply.Core` 0.128.0 -> 0.129.0, `LMSupply.Embedder` 0.128.0 -> 0.129.0, `LMSupply.Generator` 0.128.0 -> 0.129.0, `LMSupply.Ocr` 0.128.0 -> 0.129.0, `LMSupply.Transcriber` 0.128.0 -> 0.129.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.129.0 -> 0.131.0, `LMSupply.Core` 0.129.0 -> 0.131.0, `LMSupply.Embedder` 0.129.0 -> 0.131.0, `LMSupply.Generator` 0.129.0 -> 0.131.0, `LMSupply.Ocr` 0.129.0 -> 0.131.0, `LMSupply.Transcriber` 0.129.0 -> 0.131.0.
- Re-pinned sibling package(s) `FluxImprover` 0.21.0 -> 0.22.0.

## [0.65.0] - 2026-10-16

### Fixed
- **Breaking: a password-protected PDF fails with `EncryptedDocumentException` and
  `[extraction_failure_reason=encrypted_document]`, as a password-protected Office file does.** It was a
  `DocumentProcessingException` carrying only the Unpdf diagnostic `[extraction_error_kind=Encrypted]`, so a consumer that
  maps the failure reason showed the raw message for every encrypted PDF. Other Unpdf failures are unchanged. Migration:
  catch `EncryptedDocumentException` (or read the failure reason) where you matched the error kind.

## [0.64.0] - 2026-10-16

### Changed
- **Breaking** — **FileFlux takes embeddings from the container's Microsoft.Extensions.AI `IEmbeddingGenerator<string,
  Embedding<float>>`; its own `IEmbeddingService` and `EmbeddingPurpose` are removed.** `Semantic` chunking gets its embedder
  from that generator through FluxCurator's `EmbeddingGeneratorEmbedder` (an `IEmbedder` registered before `AddFileFlux()`
  still wins), so OpenAI, Azure OpenAI, Ollama, IronHive and LMSupply generators work with no FileFlux-specific adapter.
  `AddLMSupplyEmbedding` now registers `LMSupplyEmbedderService` as that generator (it owns and disposes the model);
  `MockEmbeddingService` is removed. Migration: register an `IEmbeddingGenerator<string, Embedding<float>>` instead of an
  `IEmbeddingService` (for an implementation of your own, implement the generator interface or wrap your client with its
  Microsoft.Extensions.AI adapter); code that called `GenerateEmbeddingAsync(text, purpose)` calls
  `GenerateVectorAsync(text)`.

### Dependencies
- Re-pinned sibling package(s) `FluxCurator` 0.14.0 -> 0.15.0.
- `FluxCurator` 0.15.0 -> 0.16.0: its generator embedder reads the dimension when it is used, so the `IEmbedder` FileFlux
  builds from the container's generator no longer fails at resolution — and with it every FileFlux service — for a
  generator that reports no dimension; only semantic chunking with it fails, naming the dimension to pass.

## [0.63.1] - 2026-10-15

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.121.0 -> 0.122.0, `LMSupply.Core` 0.121.0 -> 0.122.0, `LMSupply.Embedder` 0.121.0 -> 0.122.0, `LMSupply.Generator` 0.121.0 -> 0.122.0, `LMSupply.Ocr` 0.121.0 -> 0.122.0, `LMSupply.Transcriber` 0.121.0 -> 0.122.0. No source changes.

## [0.63.0] - 2026-10-15

### Added
- **Word 6.0 and Word 95 `.doc` files are read.** They failed with `extraction_error_kind=UnsupportedFormat`; the Word
  reader now extracts their text and structure (headings from paragraph styles, tables, bold/italic/underline) like a
  Word 97-2003 file. Their notes, headers and pictures are not read yet.

### Changed
- **Word: a body paragraph that starts like a list item, a heading or a quote stays a paragraph.** A paragraph
  Word does not number or style that begins `* `, `- `, `1. `, `# ` or `> ` was written as is and rendered as a list
  item, a heading or a block quote; the marker is now escaped (`\*`, `1\.`, `\#`, `\>`). A `<` that could open a tag
  (`<angle>`, `Vec<String>`) and a `&` that starts a character reference are escaped too. **Extracted text changes**
  wherever body text holds such characters. A link to a place in the same document (a table-of-contents entry, a
  bookmark link in a `.doc`) is written as its text, not as a link to an anchor the output does not have.
- **PowerPoint: a line break inside a paragraph ends its line, and a field (slide number, date) keeps its text.** The
  words either side of a break used to run together and a field was dropped; table cells keep underline and
  strikethrough.
- **PDF: the parser moves from Unpdf 0.43.0 to 0.44.0, and extracted text changes for datasheets, papers and forms with
  tables, formulas or titles over columns.** Measured on 24 PDFs: 12 change, none fails. What changes:
  - The 0.62.0 regressions are gone: a register map's end labels `bit 7` … `bit 0` stay in their own columns, row labels
    of a rotated table stay apart (`AF11` … `AF15`, values back in their rows), and a table caption keeps its subscript
    (`Table 59. SCL frequency (fPCLK1 = 50 MHz, …)` whole).
  - A superscript or subscript stays on its line (`VDD`, `fADC`, footnote marks), a title over columns no longer pulls
    their first rows into it, and a byline centred over columns is read before them. Wrapped lines of a table cell stay
    in their row, and several Korean two-column tables that came out as loose text are tables.
  - Text is escaped where Markdown would read it as syntax (`<EOS>` → `\<EOS>`, a `|` inside a cell), so table column
    counts are consistent and the HTML fallback for uneven tables is used less.
  - Known regressions, reported to the parser: a figure caption at the top of a page can lose its title to the line after
    the page header (`FIGURE 1-3:` … `I2C BUS TIMING DATA`), and a numbered title directly above a table can become its
    first header row (3 of 53 in one document). A value spanning Min/Typ/Max columns stays in its first position in
    Markdown (the structured `TableData` keeps the span).

### Documentation
- **`docs/QUALITY-BENCHMARKS.md` names the public benchmarks for conversion quality**: olmOCR-Bench and READoc for
  native PDFs, OmniDocBench tables with merged cells (TEDS), and the formats no benchmark covers.

### Fixed
- **A short all-caps line is no longer turned into a title-cased heading in text that already has headings.** Refine
  promoted any all-caps line of up to 100 characters to `##` and rewrote it in title case, so a datasheet's pin and
  register labels (`VSS`, `SDA`, `START`) became headings (`## Vss`, `## Start`) and the label text itself changed. Text
  that already carries Markdown headings (from the parser's font sizes or styles) keeps its labels as they are; plain text
  without any heading still gets its all-caps lines as headings, now in their own case (`## USB CONFIGURATION`, not
  `## Usb Configuration`). **Extracted text changes**: on two datasheets 140 and 115 invented headings are gone, and a
  heading under a removed one moves up a level.
- **The legacy processor no longer deletes a short all-caps line that occurs once.** Its header/footer filter removed
  every all-caps line under 20 characters as a «repeated header» without checking that it repeated — a `WARNING`, an
  acronym on its own line, or a heading went missing (a two-page document whose pages read `PAGE ONE` / `PAGE TWO` came out
  with no chunks). Such a line is now removed only when it occurs three times or more.
- **Breaking** — **A PDF cut short is reported as damaged, not blank.** A file that lost its page tree or its content streams yielded no
  text and was classified `extraction_failure_reason = blank_page` with «every page is blank» as the first warning — a
  consumer that maps the reason told the user the document is empty. When no text was read and pages are missing or the
  cross-reference table had to be rebuilt, the reason is now **`document_damaged`** and its warning («the file is damaged …
  not known to be blank») comes first. An intact document without content is still `blank_page`. Migration: a consumer that maps
  `extraction_failure_reason` handles `document_damaged` (a damaged file, worth re-obtaining) apart from `blank_page`.

### Dependencies
- Undoc 0.24.0 -> 0.25.0, Unhwp 0.19.0 -> 0.20.0, Unpdf 0.43.0 -> 0.44.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.120.0 -> 0.121.0, `LMSupply.Core` 0.120.0 -> 0.121.0, `LMSupply.Embedder` 0.120.0 -> 0.121.0, `LMSupply.Generator` 0.120.0 -> 0.121.0, `LMSupply.Ocr` 0.120.0 -> 0.121.0, `LMSupply.Transcriber` 0.120.0 -> 0.121.0.

## [0.62.0] - 2026-10-13

### Added
- **A PDF whose cross-reference table is damaged opens, and says it was repaired.** A file cut short or saved with
  offsets that point where its objects are not used to fail with `PdfParse`; the parser now rebuilds the table from the
  objects in the file. The reader reports it as `Hints["xref_reconstructed"] = true` (`DocumentProps` on `ReadAsync`)
  with a warning, plus `declared_page_count` when the document declares one. The status is not lowered for the rebuild
  alone — `pages_incomplete` still says whether pages are known to be missing.

### Changed
- **PDF: the parser moves from Unpdf 0.41.0 to 0.43.0, and extracted text changes for PDFs with ruled tables, merged
  cells or rotated text.** Measured on 24 PDFs (papers, datasheets, manuals, Korean forms and proposals): 13 change, none
  fails. What changes:
  - A ruled table whose sides are not drawn keeps its first and last columns. Before, their header cells were appended to
    the text above and their data cells became a second table or loose text.
  - Merged cells are read as one cell (`구 분`, not `구` | `분`), and every Markdown row is as wide as the table: the
    merged text sits in the first position it covers, the others are empty. PDF tables in `RawContent.Tables` now carry
    `TableData.MergedCells`.
  - A table ruled only above, under its header and below has one row per record, where all values of a column used to
    share one cell.
  - Text turned on the page (axis labels, turned column heads, a stamp up the margin) is a line of its own, no longer
    mixed into the text beside it or taken for a heading. Two columns under a short running head are read one after the
    other. A word gap drawn with character spacing is a space (`abilityand` → `ability and`).
  - Known regressions, reported to the parser: in datasheet register maps the end labels `bit 7` … `bit 0` become one
    cell, and row labels of a rotated table can merge (`AF11 AF12 AF13 AF14 AF15`), moving values between rows; a value
    spanning Min/Typ/Max columns is written under Min in Markdown (the structured `TableData` keeps the span); in one
    document a wrapped cell of a table without body rules was split into one row per line.

### Fixed
- **A paragraph that contains pipes is no longer merged into the table after it.** A body paragraph such as
  `… 과 |파이프|`, followed by a table, became that table's header row: the blank line between them was dropped and a
  delimiter row was put after the paragraph, which pushed the real header down as a data row. The rule that re-attaches a
  header row a parser separated from its body now applies only to a row that starts with a pipe, and only before a body
  without a delimiter row of its own.
- **Characters in Word and PowerPoint body text that Markdown reads as syntax are escaped again**: `a*b*c` →
  `a\*b\*c`, backticks, `[` `]` and backslashes. Since 0.59.3 they reached the refined Markdown unescaped, so a
  renderer showed emphasis, code spans and links that the document does not have, and dropped a backslash of a path. The
  readers had asked the parsers for no escaping, and the parsers' current releases honour that. HWP/HWPX and the Excel
  fallback (a workbook without sheet structure) take the same reader option now. **Extracted text changes** wherever body
  text holds such characters.
  - Not yet: a body paragraph that starts with `#`, `1.`, `* ` or `> ` is still written as is, and so renders as a
    heading, a list item or a quote. Reported to the parser.

## [0.61.0] - 2026-10-13

### Fixed
- **Hyperlink text in Word documents is no longer wrapped in `<u>…</u>`** — a link's underline came from Word's
  `Hyperlink` style and was written as emphasis (since 0.59.3), including every table-of-contents entry. Text underlined
  outside a link keeps `<u>`.
- **`has_tables` is set for a Word, HWP or PDF document whose tables have aligned columns.** The hint looked for the text
  `|---`, so a table whose delimiter row starts with an alignment marker (`| :---: |`) was missed. A document whose every
  table is centred reported no tables.

### Changed
- **Extracted text of `.docx` tables changes**: a centred column's delimiter is `:---:` (and `:---` / `---:` for left and
  right), and table cells are read like body paragraphs — per `Undoc` 0.24.0, a hyperlink in a cell is a link, and cells
  keep line breaks, super/subscript and note references, and a `HYPERLINK` field in a `.docx` is a link. Documents
  extracted with 0.60.0 or earlier should be extracted again if their tables or links matter.

### Dependencies
- `Undoc` 0.23.0 -> 0.24.0.

## [0.60.0] - 2026-10-13

### Fixed
- **Body paragraphs of Word, HWP and HWPX documents are separate Markdown paragraphs again.** Since 0.59.3, consecutive
  paragraphs arrived on adjacent lines with no blank line between them, so a Markdown renderer showed one run-on paragraph
  and a paragraph-based chunker saw one block. Headings were not affected.
  - **Extracted text changes** for `.docx`, `.doc`, `.hwp` and `.hwpx` (every body paragraph now ends with a blank line),
    and for `.xlsx` workbooks that come back without sheet structure. PDF, PPTX and the table text of workbooks do not
    change. Documents extracted with 0.59.3 should be extracted again.
  - Cause: the readers asked the parsers for no paragraph spacing. Up to `Undoc` 0.19 / `Unhwp` 0.15 that option only
    removed *extra* spacing; from `Undoc` 0.23 / `Unhwp` 0.19 it removes the blank line itself. Every reader now takes its
    parser options from one definition, which keeps the blank line.

### Removed
- **Breaking: the separate native Office reader is gone — `AddNativeOfficeReader()`, `AddFileFluxWithNativeOffice()`,
  `OfficeNativeDocumentReader` and the `FileFlux.Core.Infrastructure.Interop` types (`UndocNativeLoader`, `UndocDocument`,
  `UndocMarkdownFlags` and their companions), along with the `FILEFLUX_NATIVE_AUTOUPDATE` variable.** The reader ran the same
  native library the built-in DOCX/XLSX/PPTX readers already use through the `Undoc` package, but downloaded its own copy
  from GitHub at run time instead of using the one that package ships, and that download no longer matched the release's
  file names: on a machine without a cached copy, every Office document failed with «Could not find library asset». The
  built-in readers also return tables as `TableData`, which this reader did not.
  - Migration: remove the call. `AddFileFlux()` serves `.docx`, `.xlsx` and `.pptx` with the built-in readers.

### Documentation
- **The examples in `docs/ARCHITECTURE.md` match the library and are compiled by the tests.** The custom reader example
  implements every `IDocumentReader` member (the stream overloads were missing); the package-selection example gets a reader
  from `IDocumentReaderFactory` and a processor from `IDocumentProcessorFactory` (it named a `PdfDocumentReader` that does not
  exist and the old `IDocumentProcessor.ProcessAsync(path)` call); the LMSupply example uses the
  `FileFlux.Providers.LMSupply` registration extensions; the custom chunker names FluxCurator's `DocumentChunk`.

## [0.59.3] - 2026-10-13

### Fixed
- **A table-of-contents entry no longer becomes a section heading.** A line with a dot leader and a page number
  ("2.5.1 Harmony Chat Format . . . . 6", "HOST Interface ........ 11") is a contents entry, whether it stands on its own
  line or the reader marked it as a heading. Before, each such entry became a second, empty section in front of the real
  one. The newer PDF extractor puts every contents entry on its own line, so a PDF with a contents page got one false
  section per entry.

### Dependencies
- Parser libraries moved to their current releases: `Unpdf` 0.35.0 -> 0.41.0, `Undoc` 0.19.0 -> 0.23.0, `Unhwp` 0.15.0 -> 0.19.0.
  - **Known issue (found after release): this move changed the extracted text of Word and HWP documents.** Body
    paragraphs lost the blank line between them (fixed in 0.60.0). The new `Undoc` also writes text formatted by a
    paragraph or character style (Emphasis, Strong, Intense Emphasis) as Markdown emphasis, and wraps hyperlink text in
    `<u>…</u>`.
- Re-pinned sibling packages `LMSupply.Captioner`, `LMSupply.Core`, `LMSupply.Embedder`, `LMSupply.Generator`, `LMSupply.Ocr` and `LMSupply.Transcriber` 0.118.0 -> 0.120.0.

## [0.59.2] - 2026-10-12

### Fixed
- **A third wording of Office's Korean AI disclaimer no longer leaves generated picture descriptions in the body.**
  - «AI 생성 콘텐츠는 정확하지 않을 수 있습니다.» drops the «가 생성한» of the other two Korean wordings, so the family
    match (subject fixed, predicate free) missed it. The subject now varies too: «AI가 생성한 / AI 생성 콘텐츠는 … 수
    있습니다», and «AI-generated / AI generated content may|might|could …» in English.
  - A Korean description is also recognized by Office's template «<명사 나열>이(가) 표시된 사진», so a disclaimer wording not
    seen yet no longer puts it in the body. The description moves to `ImageInfo.Properties["generated_alt_text"]`.

## [0.59.1] - 2026-10-12

### Fixed
- **Two kinds of picture alt text no longer reach the body: a second localization of Office's AI disclaimer, and a UNC path
  in the Markdown body.**
  - The generated-description check matched the disclaimer as exact sentences. A Korean deck carries «AI가 생성한 콘텐츠는
    부정확할 수 있습니다.», not «…올바르지 않을 수 있습니다.», so its descriptions stayed in the text.
  - The disclaimer is now matched as a family: «AI-generated content may be …» / «AI가 생성한 콘텐츠는 … 수 있습니다» at the
    end. The description moves to `ImageInfo.Properties["generated_alt_text"]`, as before.
  - In the Markdown body every backslash is escaped, so a UNC path began with four backslashes and was not recognized as a
    path (the caption, read from the raw value, was already right). The body's alt is now classified on the text it stands
    for. An authored alt keeps its escapes.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.117.0 -> 0.117.1, `LMSupply.Core` 0.117.0 -> 0.117.1, `LMSupply.Embedder` 0.117.0 -> 0.117.1, `LMSupply.Generator` 0.117.0 -> 0.117.1, `LMSupply.Ocr` 0.117.0 -> 0.117.1, `LMSupply.Transcriber` 0.117.0 -> 0.117.1.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.117.1 -> 0.118.0, `LMSupply.Core` 0.117.1 -> 0.118.0, `LMSupply.Embedder` 0.117.1 -> 0.118.0, `LMSupply.Generator` 0.117.1 -> 0.118.0, `LMSupply.Ocr` 0.117.1 -> 0.118.0, `LMSupply.Transcriber` 0.117.1 -> 0.118.0.

## [0.59.0] - 2026-10-11

### Removed
- **Breaking: the document-type optimizer and the context-dependency analyzer are gone** — `IDocumentTypeOptimizer`,
  `DocumentTypeOptimizer`, `DocumentTypeInfo`, `DocumentCategory`, `DocumentStructuralElement`, `PerformanceMetrics` and
  `ContextDependencyAnalyzer`. The pipeline never called them: chunking strategy resolution is FluxCurator's, and a chunk's
  context-dependency score comes from the chunker adapter. Migration: delete the use.

### Documentation
- **The README names the DI-free entry point and the image-prompt helper** — `DocumentProcessorFactoryBuilder.CreateDefault()`
  and `ImageExtractionPromptBuilder.BuildPrompt` for `IImageToTextService` implementations.

### Changed
- **The nuget.org «Release Notes» of every package link to the GitHub release of its version**, whose notes are this CHANGELOG's section for that version.

### Dependencies
- Re-pinned sibling package(s) `FluxImprover` 0.19.0 -> 0.20.0, `LMSupply.Captioner` 0.116.0 -> 0.117.0, `LMSupply.Core` 0.116.0 -> 0.117.0, `LMSupply.Embedder` 0.116.0 -> 0.117.0, `LMSupply.Generator` 0.116.0 -> 0.117.0, `LMSupply.Ocr` 0.116.0 -> 0.117.0, `LMSupply.Transcriber` 0.116.0 -> 0.117.0.

## [0.58.0] - 2026-10-11

### Changed
- **The packages from this repository depend on each other at exactly the same version** (`[x.y.z]`), not a floor.
  A consumer that moves one of them while a family member it depends on resolves at an older version now gets restore warning NU1608 naming
  the pair (an error where warnings are errors) — before, the mixed versions restored silently and could fail at run time.
  A member that reaches you only through another package's floor is not covered: pin every member you load and move them together.

### Removed
- **Breaking** — **`FileFlux.Domain.SectionType` is removed.** Its only users were the analysis result types removed in
  0.57.0 and the adapters that filled them. Migration: none expected; a caller that used it keeps its own enum.
- **Breaking** — **The legacy `FluxDocumentProcessor.ProcessStreamAsync(path, …)` and `ChunkStreamAsync(parsed, …)` are
  removed.** Both ran the whole batch method and then yielded its array, and nothing called them. Migration: call
  `ProcessAsync`/`ChunkAsync` and iterate the array, or use `IDocumentProcessor.ProcessStreamAsync`.

### Fixed
- **The streaming methods' documentation says what they do.** `IDocumentProcessor.ProcessStreamAsync` and
  `ChunkStreamAsync` complete extraction, refinement and chunking before the first chunk is yielded; chunking is not
  incremental. The README said «yields chunks as they are produced». `ProcessAsync`/`ProcessStreamAsync` also run Enrich
  when `ProcessingOptions.IncludeEnrich` is set; their XML docs said Enrich was never included.

### Dependencies
- Re-pinned sibling package(s) `FluxImprover` 0.18.3 -> 0.19.0.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.115.1 -> 0.116.0, `LMSupply.Core` 0.115.1 -> 0.116.0, `LMSupply.Embedder` 0.115.1 -> 0.116.0, `LMSupply.Generator` 0.115.1 -> 0.116.0, `LMSupply.Ocr` 0.115.1 -> 0.116.0, `LMSupply.Transcriber` 0.115.1 -> 0.116.0.

## [0.57.0] - 2026-10-10

### Changed
- **Breaking** — **a document processor's failures arrive as what they are.** Old → new, per case:
  - The caller cancels through the `CancellationToken`: `DocumentProcessingException` («Extraction failed: … A task was
    canceled») and a `Failed` processor → `OperationCanceledException`. The processor is not failed; the interrupted stage
    runs again on the next call. Every reader's `ReadAsync`/`ExtractAsync` passes the cancellation through as well; before,
    each wrapped it in `DocumentProcessingException`.
  - No registered reader takes the file: `DocumentProcessingException` wrapping `UnsupportedFileFormatException` →
    `UnsupportedFileFormatException`.
  - A reader's own `DocumentProcessingException` (for example a PDF that cannot be parsed, with its
    `extraction_error_kind=<kind>` token): wrapped in a second `DocumentProcessingException` («Extraction failed: …») → the
    reader's exception. Any other `FileFluxException` from a later stage also arrives as itself and now fails the
    processor; before, it left the stage unfinished without failing it.
  - Calling a stage on a processor that failed: it skipped every stage and returned with `Result.Chunks == null` →
    `InvalidOperationException` naming the stage that failed.
  Migration: catch `FileFluxException` (the base of both) where you caught `DocumentProcessingException`, catch
  `OperationCanceledException` for cancellation, and create a new processor to retry a failed document.
- **Markdown reader output uses `\n` line endings on every platform.** On Windows the text mixed `\r\n` (from block
  separators) with `\n` (inside paragraphs and code), and quoted lines kept a stray `\r`.

- **Breaking** — **`BasicDocumentParser` no longer invents section titles.** A document without headings is split into
  paragraph sections whose `Title` was `Paragraph 1`, `Paragraph 2`, …; such a title could reach a chunk's heading path
  as if the author had written it. Old → new: `Section.Title` `"Paragraph N"` → empty (`Type` stays `"Paragraph"`, `Id`
  stays `paragraph_N`). Migration: use `Id` or the position if you need a label.
- **Rule-based keywords and topics skip English function words.** `BasicDocumentParser` ranked words longer than three
  letters by frequency with no stop list, so `Keywords` led with «that», «with», «this» and `Topic` was often one of
  them. It now uses the same stop list as the rule-based metadata extractor and the chunk quality engine, which had two
  different lists of their own; the quality engine's «meaningful word» count shifts slightly with the shared list.
- **Breaking** (CLI) — **`chunk --enrich` without `--ai` is an error.** Enrichment calls the AI provider; without `--ai`
  the flag was dropped without a word and the command exited 0 with no enrichment. It now exits 1 before reading the input
  and says to add `--ai` or drop `--enrich`.

- **PDF, Word and Excel documents get image descriptions on the stream path too, and the image options decide what is
  described.** With an `IImageToTextService` registered (`AddFileFlux`), the multimodal PDF, Word and Excel readers
  re-opened the file to find images. They described every image even with `ExtractOptions.ExtractImages = false` or
  above `MaxImageSize`, and a processor created from a `Stream` or bytes got no descriptions at all. They now describe the
  images the base reader extracted (as the PowerPoint reader already did), on both paths. Old → new:
  - stream/bytes processors: no descriptions, `ReaderType` `PdfReader`/… → the same `IMAGE_START` blocks and
    `HasImages`/`TotalImageCount` hints as the file path, `ReaderType` `MultiModal…Reader`;
  - `ExtractImages = false`: every image still sent to the service → none;
  - `MaxImageSize`: ignored for descriptions → an image above it is neither extracted nor described.
- **`WordDocumentReader` applies `ExtractOptions.ExtractImages` and `MaxImageSize`** (it ignored both), and
  **`ExcelDocumentReader` returns the workbook's pictures in `RawContent.Images`** (bytes, MIME type, alt text, the sheet
  as `PageNumber`) with `has_images`/`image_count` hints. The workbook text is unchanged; directory output now also writes
  workbook images.
- **An image description block starts on its own line.** When a document's text did not end with a line break, the first
  marker was appended to its last line (`| Q4 | 120 |<!-- DOCUMENT_IMAGES_START -->`), breaking a trailing table row or
  heading.

### Removed
- **Breaking** — **`IDocumentAnalysisService` loses the four members nothing in FileFlux called:** `AnalyzeStructureAsync`,
  `SummarizeContentAsync`, `ExtractMetadataAsync` and `AssessQualityAsync`, with their result types `StructureAnalysisResult`,
  `SectionInfo`, `CoreDocumentStructure`, `ContentSummary`, `MetadataExtractionResult` and `QualityAssessment`. FileFlux uses
  the two `GenerateAsync` overloads, `ProviderInfo` and `IsAvailableAsync`. Migration: delete those members from your
  implementation; `OpenAICompatibleDocumentAnalysisService` and the LMSupply service no longer have them.

- **Breaking** — **The shared-entity graph edge is removed: nothing could produce it.** `EnrichedDocumentChunk.Entities` had
  no writer anywhere (FileFlux's enricher fills keywords, summaries and topics; FluxImprover's entity option is not
  implemented), so `GraphBuildOptions.IncludeSharedEntityEdges` (default true) never added an edge and the
  `entities` chunk property never appeared. Removed: `EnrichedDocumentChunk.Entities`,
  `GraphBuildOptions.IncludeSharedEntityEdges`, `EdgeType.SharedEntity`. The other `EdgeType` values keep their numbers
  (4 stays unused). Migration: delete the property assignments; graphs are unchanged.

- **Breaking** — **`DocumentProcessorFactory` no longer takes an `IImageToTextService`, and
  `DocumentProcessorFactoryBuilder.WithImageToTextService` is removed.** The factory handed the service to the processor,
  which never used it: image descriptions come from the readers, which take the service registered by `AddFileFlux`
  (`AddFileFlux(…, imageToTextService)` stays). A caller passing a service to the factory got no descriptions. Migration:
  drop the argument (it is the parameter before `loggerFactory`), and register the service with `AddFileFlux` instead.

### Documentation
- **The rest of the tutorial uses the API that exists, and its samples are compiled by the test suite.** The stateful
  pipeline, document formats, multimodal processing, quality analysis, RAG integration, error handling and customization
  sections called members that do not exist (`chunk.Index`, `result.IsSuccess`/`result.Result`/`result.Progress` from
  `ProcessStreamAsync`, `processor.ProcessAsync("document.pdf")`, `processor.EnrichStreamAsync()`, `edge.FromIndex`,
  `IDocumentReaderFactory.GetSupportedExtensions()`, `IChunkingStrategy`, `TextCompletionOptions`, `ImageToTextResult.IsSuccess`).
  They now show one processor per document from `IDocumentProcessorFactory`, the chunk graph's real edges, enrichment
  results through `DocumentChunk.EnrichedSummary`/`EnrichedKeywords`, an `IImageToTextService` and an
  `IDocumentAnalysisService` implementation with every member, reader selection through `IDocumentReaderFactory`, and
  the failure contract above. Claims without code behind them are gone:
  the format table's per-format feature list (replaced by a link to the README's), a custom chunking strategy interface,
  per-file progress, and a `HasImages` chunk property.

## [0.56.0] - 2026-10-10

### Changed
- **`AIMetadataEnricher` waits longer before each further retry: `MetadataEnrichmentOptions.RetryDelayMs` now doubles per
  retry** (1 s, 2 s, 4 s … for the default 1000), as the option's documentation always said. The wait grew linearly
  (1 s, 2 s, 3 s); the first two retries — all of them with the default `MaxRetries = 2` — wait as long as before.
- **Breaking** — **`AIMetadataEnricher` caches a result per schema and options, not per key alone.**
  `EnrichWithCacheAsync` and `EnrichBatchAsync` store and look up an entry under your key combined with the schema,
  `ExtractionStrategy`, `MaxTokens`, `MinConfidence` and `CustomPrompt`, so two calls with the same key but a different
  prompt or strategy no longer return the same cached metadata. Migration: nothing for callers that go through these
  methods; code that reads or writes the `IMemoryCache` entry directly under its own key no longer finds it.
- **Breaking** (CLI) — **A `-f`/`--format` value the command does not write is an error.** Every command now checks the
  value before reading the input and exits with code 1 and a message that lists the formats it writes: `extract` and
  `refine` md, json; `chunk` and `process` md, json, jsonl; `enrich`, `qa` and `evaluate` json, jsonl. Before, `chunk -f
  markdown` wrote no chunk files and `extract -f jsonl` wrote Markdown, both exiting 0. Known values are accepted in any
  case (`-f JSON`).

### Removed
- **Breaking** — **The standalone batch processors are gone**: `FileFlux.Infrastructure.Optimization.MemoryEfficientProcessor`,
  `IMemoryEfficientProcessor`, `MemoryOptimizationOptions`, `BatchProcessingResult`, `MemoryStatistics`,
  `ParallelBatchProcessor`, `IParallelBatchProcessor`, `BatchResult`, `DocumentProcessingResult` and
  `FileFlux.Infrastructure.Optimization.ProcessingError` (`FileFlux.Core.ProcessingError` stays), together with the LRU
  cache only they used (`FileFlux.Infrastructure.Caching.LruMemoryCache`, `LruMemoryCacheExtensions`,
  `FileFlux.Core.IDocumentCache`, `FileFlux.Core.CacheStatistics`). Nothing used them: no registration, no caller.
  Migration: create one processor per file with `IDocumentProcessorFactory.Create(path)` and call `ProcessAsync`,
  running files in parallel yourself (for example `Parallel.ForEachAsync`).
- **Breaking** — **The document result cache is gone**: `FileFlux.Infrastructure.Caching.DocumentCacheService`,
  `FileFlux.IDocumentCacheService`, `CachedDocumentResult`, `DocumentCacheOptions`, `DocumentCacheStats`. It was never
  registered and nothing called it. Migration: cache processed chunks in the host (for example `IMemoryCache`).
- **Breaking** — **The late-chunking contract is gone**: `FileFlux.Core.ILateChunkingProvider`, `LateChunkingDocument`
  and `FileFlux.Core.ChunkBoundary`. It had no implementation. Migration: take chunk spans from
  `DocumentChunk.Location` (`StartChar`/`EndChar`).
- **Breaking** — **The unwired boundary and coherence analyzers are gone**: `FileFlux.Infrastructure.Services.ChunkCoherenceAnalyzer`,
  `FileFlux.IChunkCoherenceAnalyzer`, `CoherenceAnalysisResult`, `FileFlux.ChunkBoundary`, `CoherenceIssue`,
  `CoherenceIssueType`, `IssueSeverity`, `CohesionLevel`; `HybridBoundaryDetector`, `FileFlux.IHybridBoundaryDetector`,
  `HybridDetectionOptions`, `HybridBoundaryResult`, `HybridBoundaryPoint`; `SemanticBoundaryDetector`,
  `FileFlux.ISemanticBoundaryDetector`, `BoundaryDetectionResult`, `BoundaryPoint`, `BoundaryType`;
  `MockStatisticalBoundaryDetector`, `FileFlux.IStatisticalBoundaryDetector`, `StatisticalBoundaryResult`,
  `TokenProbability`, `StatisticalBoundaryPoint`. No chunking strategy or registration used them. Migration: choose a
  chunking strategy (`ChunkingOptions.Strategy`, for example `ChunkingStrategies.Semantic`) instead.
- **Breaking** — **`FileFlux.Infrastructure.Services.ChunkMetadataEnricher` and `FileFlux.Domain.DocumentContext` are
  gone** (`FileFlux.DocumentContext`, used by image relevance evaluation, stays). Nothing called the enricher, so no
  chunk ever carried the scores it computed. Migration: compute such scores in the host, or use `IMetadataEnricher`.
- **Breaking** — **`FileFlux.Core.DocumentContent`, `TableInfo` and `ContentSection` are gone** (package `FileFlux.Core`);
  `ImageInfo` stays. Nothing produced or read them. Migration: read `RawContent` (`Text`, `Tables`, `Images`) from an
  `IDocumentReader`.
- **Breaking** — **`ChunkPropsKeys` keeps only the keys FileFlux writes** (package `FileFlux.Core`). 32 constants are
  gone because no FileFlux code ever put a value under them, so a reader of those keys always got nothing:
  `context.breadcrumb|documentTitle|documentType`, `nav.previousChunkId|nextChunkId|parentChunkId`,
  `quality.semanticCompleteness|contextIndependence|informationDensity|boundarySharpness|overall|relevanceScore|completeness`,
  `hierarchy.level|type|chunkType|mergeGroupId|childChunkIds`, `source.startPage|endPage|startOffset|endOffset`,
  `embedding.vector|model|dimensions`, `metadata.language|tokenCount|wordCount|createdAt`,
  `content.type|structuralRole`, `enriched.topics`. The keys that remain are `hierarchy.path`, `hierarchy.headingLevel`,
  `document.topic`, `document.keywords` and `enriched.*` (`summary`, `keywords`, `contextualText`, `qualityScore`,
  `skipped`). Migration: a value under these keys never existed; drop the lookup. Where FileFlux has the fact, it is a
  typed member of `DocumentChunk` (`Location.StartPage`/`EndPage`/`StartChar`/`EndChar`/`HeadingPath`, `Tokens`,
  `Quality`).
- **Breaking** — **`FileFlux.Domain.ProcessingInfo` is gone.** Nothing in FileFlux wrote or read it. Migration: none; it
  carried no data any API produced.
- (CLI) **The unused output writers in the `fileflux` tool are gone**: `FileFlux.CLI.Output.IOutputWriter`,
  `JsonOutputWriter`, `JsonLinesOutputWriter`, `MarkdownOutputWriter`, `ChunkedOutputWriter`, `ExtractOutputWriter`,
  `ProcessingInfoWriter` and `ProcessingInfo`. No command used them; the commands write through the library's
  `FileSystemOutputWriter`. The library packages are unaffected.

### Fixed
- **`enriched.qualityScore` and `enriched.skipped` are now set when conditional enrichment runs.** The processor looked
  for the enrichment service's quality score and skip flag under names the service never used, so neither key was ever
  written and the output's `skippedEnrichments` count was always 0.
- **The CLI's "enriched chunks" count in the run summary counts enriched chunks.** It matched an `enriched_` key prefix
  that no chunk carries and always showed 0.
- **Breaking** — **Cancelling `AIMetadataEnricher.EnrichAsync` throws `OperationCanceledException`.** A cancelled call was
  logged as a failed attempt and, on the last attempt (every time with `MaxRetries = 0`) with
  `ContinueOnEnrichmentFailure = true`, answered with the rule-based metadata as if the model had failed. A call that
  runs past `TimeoutMs` without the caller cancelling still counts as a failed attempt. `EnrichWithCacheAsync` and
  `EnrichBatchAsync`, which call it, propagate the cancellation too. Migration: handle `OperationCanceledException`
  where you cancel the call.
- **Breaking** — **A model reply without a `confidence` value is used, with confidence 0.5.** It threw inside the
  enricher, counted as a failed attempt, was retried and in the end replaced by the rule-based result, so a usable reply
  never reached the caller. It is now treated like a reply that could not be parsed: confidence 0.5, which with the
  default `MinConfidence` (0.6) merges it with the rule-based result (`extractionMethod = "hybrid"`). A `confidence` that
  is not a number is treated the same way. Migration: none; `extractionMethod` is `"ai"` or `"hybrid"` where it was
  `"rule-based"` for such replies.
- **Chunks from `FluxDocumentProcessor` (`ProcessAsync`, `ChunkAsync`) carry their document's metadata.**
  `DocumentChunk.Metadata` was empty (`FileName` "", `FileSize` 0, no language or page count) although the parsed
  document had it; it is now the document's `DocumentMetadata`, as on the `IDocumentProcessor` path.
- **Document keywords and the parsed summary no longer contain the readers' structural markers.** Keywords were counted
  over text that still held markers such as `<!-- HEADING_START:H1 -->`, so `RefinedContent.Keywords` and the chunk
  property `document.keywords` listed tokens like `heading_start:h1`, and `RefinedContent.Summary` could start with a
  marker. Both are now taken from the text without markers.
- **Breaking** — **`FluxDocumentProcessor` chunks name the headings they sit under, not paragraph numbers.**
  `Location.HeadingPath` and the `hierarchy.path` property held "Paragraph 1", "Paragraph 5" and so on — the parser's
  numbered paragraphs, whose offsets refer to a different text than the chunk offsets. They now hold the Markdown heading
  path of the place the chunk starts (`["Installation Guide", "Steps"]`, `"Installation Guide > Steps"`), like the
  `IDocumentProcessor` path. Migration: a chunk of text without headings has an empty `HeadingPath` and no
  `hierarchy.path` property; do not expect "Paragraph N" values.
- **A chunk that starts at a heading has that heading in its path.** The heading-start marker a reader writes before a
  heading was outside the heading's section, so a chunk beginning there got only the enclosing headings — the first
  chunk of a Markdown document got an empty heading path. Sections built from the text (`RefinedContent.Sections` from
  `RefineOptions.BuildSections`) now start at that marker.

### Documentation
- **The tutorial's metadata enrichment section describes the API that exists.** It showed enrichment switched on through
  `ChunkingOptions.CustomProperties` keys and results read from `enriched_*` chunk properties; nothing reads those keys or
  writes those properties. The section now shows `AIMetadataEnricher`/`IMetadataEnricher` as the standalone service it is
  (construction, `EnrichAsync` and its returned keys, what each `MetadataSchema` asks for, every
  `MetadataEnrichmentOptions` member, `EnrichWithCacheAsync`, `EnrichBatchAsync`), and those samples are now compiled
  by the test suite.
- **The CLI README's output section matches what the CLI writes**: a `<input>_output/` directory with per-chunk files,
  `chunks.jsonl` and `info.json`, instead of a single JSON array with `enriched_topics`/`quality_score` properties. The
  `-o` and `-f` option descriptions and examples now say directory and `md` (the default).
- **The architecture guide's `Props` example uses keys FileFlux writes** (`ChunkPropsKeys`) and names
  `DocumentChunk.ChunkIndex` correctly.
- **Chunk offsets are documented.** `SourceLocation.StartChar`/`EndChar` index the text that was chunked
  (`RefinedContent.Text`), which keeps the structural marker lines that chunk content leaves out, so `EndChar - StartChar`
  can be larger than the content's length. The README and the CLI README say so; the CLI README names
  `extract/extracted.md` (or `refine/refined.md`) as that text.
- **`MetadataExtractionStrategy` describes what it does**: the first 2,000 / 4,000 / 8,000 characters go into the prompt,
  with no sampling of later parts. The `MetadataEnrichmentOptions` members describe the confidence default, the retries
  and the doubling retry delay; the tutorial's metadata enrichment section describes cancellation and the cache key.
- **The tutorial's Basic Usage section uses the API that exists** (`IDocumentProcessorFactory.Create`, `ProcessAsync`,
  `Result`, `ChunkIndex`) instead of `processor.ProcessAsync("document.pdf")` and `chunk.Index`, and the test suite now
  compiles it. Its Chunking Strategies section lists the strategy names that exist (`Auto`, `Sentence`, `Paragraph`,
  `Token`, `Hierarchical`, `Semantic`); `Smart`, `Intelligent`, `MemoryOptimizedIntelligent` and `FixedSize` throw.
- **The CLI README matches `--help`**: the strategy list, the `-l` short form of `--overlap`, `chunk --enrich` doing
  nothing without `--ai`, and `process --no-refine`/`--no-ai`.

### Dependencies
- Undoc 0.18.0 -> 0.19.0. Slide rendering (`ExtractOptions.SlideRendering`) now paints the pictures and backgrounds a slide
  inherits from its layout and master. A template deck with a picture background and white text rendered as an almost
  blank page before, with the pictures counted in `RenderedPage.UnpaintedImages`. Tables, SmartArt and gradients are now
  drawn too.

## [0.55.0] - 2026-10-09

### Added
- **Presentation slides can be rendered as images.** `ExtractOptions.SlideRendering` (`.pptx`): the slides
  `SlideRenderingOptions.SelectSlides` picks are rendered (Undoc 0.18.0) and added to `RawContent.Images` as PNGs with
  their slide number and `ImageInfo.RenderedPage` (size and what the renderer could not paint). Selection reads each
  slide's `SlideComposition`; `SlideRenderingOptions.DrawnSlides` picks slides drawn with connectors, charts/SmartArt
  or several shapes — the flow and architecture diagrams that reach the text only as a list of labels. With an
  image-to-text service the multimodal reader describes each rendered slide as `Slide N (rendered):`.

### Fixed
- **Breaking** — **The multimodal presentation reader describes images on the stream path.** It described pictures only
  when given a file path; a caller reading from a stream got none. Both paths now describe the images the base reader
  extracted, so `ExtractImages = false` and `MaxImageSize` apply to the descriptions too. Migration: stream callers with
  an `IImageToTextService` registered see image descriptions appended to the text, as file callers always did.

### Dependencies
- `Undoc` 0.17.0 → 0.18.0 (slide rendering).

## [0.54.0] - 2026-10-09

### Changed
- **Breaking** — **`fileflux` exits with code 1 when a command fails** (missing input, no AI provider, an error while
  reading or processing, an unknown configuration key); it exited 0 after printing the error, so a script or CI step could
  not tell failure from success. A command that only warns that its input holds no chunks or QA pairs still exits 0. The
  CLI README lists the codes. Migration: a script that ran `fileflux` and ignored failures now sees them.

### Fixed
- **The CLI's default Anthropic and Google models work again.** With no `ANTHROPIC_MODEL`/`GOOGLE_MODEL` set the CLI asked
  for `claude-3-haiku-20240307`, `claude-3-5-sonnet-20241022` or `gemini-2.0-flash`, which the providers no longer serve.
  The defaults are now `claude-haiku-5-5` and `gemini-flash-latest`, defined once (`OPENAI_MODEL` still defaults to
  `gpt-5-nano`).
- **`fileflux info` says a format is supported when FileFlux reads it.** It checked a fixed list that left out `.doc`,
  `.xls`, `.ppt`, `.hwp`, `.hwpx`, audio and more; it now asks the registered readers.
- **`fileflux set`/`get` accept every key the CLI reads**: `GOOGLE_API_KEY`, `GOOGLE_MODEL` and the `LMSUPPLY_*` keys were
  read from the configuration file but refused by `set`. `fileflux get` shows each model key's default.
- The CLI banner shows the installed version (it always said 0.4.4).

## [0.53.0] - 2026-10-09

### Changed
- **Breaking** — **`.xls` workbooks are read by the Excel reader, through the same parser and into the same layout as
  `.xlsx`** (Excel 2.x-4.0, 5.0/95 and 97-2003). What a reader of the output sees change, measured on Excel 4.0, 5.0/95 and
  97-2003 files:
  - fully empty rows inside a sheet are dropped (they were empty table rows);
  - an empty worksheet keeps its `## name` heading and its span, as in an `.xlsx`, instead of being left out with a
    «N of M worksheet(s) contain no data» warning;
  - numbers keep their full precision (`0.48462104689852326`; they were rounded to 12 decimal places);
  - the one sheet of an Excel 2.x-4.0 file is named `Sheet1` (was `Sheet`);
  - an Excel 5.0/95 file that declares no codepage is decoded from its fonts' character set (Korean fonts read as Korean),
    else as Windows-1252; it was always decoded as CP949;
  - `RawContent.ReaderType` is `ExcelReader` (`MultiModalExcelReader` through `AddFileFlux()`), was `LegacyExcelReader`;
    `Hints["conversion_method"]` is `undoc_native`, was `exceldatareader`.

  On the 97-2003 workbooks measured the text was otherwise identical. A password-protected `.xls` still fails with
  `EncryptedDocumentException`. Migration: compare `ReaderType` against `ExcelReader` where it was compared against
  `LegacyExcelReader`.

### Added
- **An Excel 2.x-4.0 workbook is recognised by its content** (`FormatSignature` reports `.xls` for a bare BIFF2-4
  stream), so one saved under another name is read as a workbook and carries `[extension_mismatch]`.

### Removed
- **Breaking** — **`LegacyExcelDocumentReader` is gone.** `ExcelDocumentReader` reads `.xls`, and `AddFileFlux()` and
  `DocumentReaderFactory` already route `.xls` to it. Migration: replace `new LegacyExcelDocumentReader()` with
  `new ExcelDocumentReader()`; nothing else is needed.
- **`FileFlux.Core` no longer depends on `ExcelDataReader`.**

### Fixed
- **Picture bullets, shapes filled with a picture and slide backgrounds name the slide that shows them.** Their
  `ImageInfo.PageNumbers` was empty because the parser did not reference them from the slide; with Undoc 0.17.0 a filled
  shape is an image of its slide, and FileFlux also follows the picture a bullet uses and the picture a slide (or a table
  cell) has as its background.
- **A picture description with a blank line or a `]` no longer breaks the image Markdown** of Word, PowerPoint and Excel
  documents (Undoc 0.17.0 writes the alt text on one line and escapes it).
- **`Hints["has_tables"]` of a workbook says whether it has a table.** It was always `true`, also for a workbook whose sheets
  are all empty.
- **The FileFlux CLI prints an error whose message contains square brackets instead of crashing on it** (for example the
  `[extraction_failure_reason=encrypted_document]` of a password-protected file): the message was read as console markup.

### Dependencies
- `Undoc` 0.16.0 -> 0.17.0 (the parser reads every `.xls` generation, Excel 2.x to 2003, which lets the Excel reader take over `.xls`).
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.113.0 -> 0.115.1, `LMSupply.Core` 0.113.0 -> 0.115.1, `LMSupply.Embedder` 0.113.0 -> 0.115.1, `LMSupply.Generator` 0.113.0 -> 0.115.1, `LMSupply.Ocr` 0.113.0 -> 0.115.1, `LMSupply.Transcriber` 0.113.0 -> 0.115.1.

## [0.52.0] - 2026-10-09

### Removed
- **Breaking** — **`UnhwpNativeLoader` is gone.** No reader used it: HWP and HWPX are read through the `Unhwp` package's
  bundled native binary, which is unchanged. The class only downloaded and self-updated a second copy of that binary from
  GitHub releases. Migration: drop any `UnhwpNativeLoader.AutoUpdateEnabled` assignment; `UndocNativeLoader` and the
  `FILEFLUX_NATIVE_AUTOUPDATE` variable are unaffected.

### Fixed
- **A PDF line that starts with a negative number keeps its sign.** A statistical table drawn as text lines (`-0.2 4.5`)
  came out as a list item without the sign (`- 0.2 4.5`). Unpdf 0.35.0 reads a dash printed against a digit as the number's
  sign; a dash followed by a space (`- 2023년 …`) is still a list item. On a 45 MB Korean annual report, lines that lost their
  sign went from 65 to 0. Unpdf 0.35.0 also reads composite fonts with an embedded or inline CMap and vertical writing, so
  some CJK PDFs that extracted no text now do.
- **An embedding service registered for FileFlux drives `Semantic` chunking.** Semantic chunking runs on FluxCurator, which
  reads its own `IEmbedder`, so `AddLMSupplyEmbedding()` (or any `IEmbeddingService`) with `Strategy = "Semantic"` failed with
  «requires an embedder». `AddFileFlux()` now presents a singleton `IEmbeddingService` to FluxCurator as an `IEmbedder`; an
  `IEmbedder` registered before `AddFileFlux()` still wins.
- **The `FileFlux.Core`, `FileFlux.Providers.LMSupply` and `FileFlux.CLI` package pages show the README.** The packages carried
  `README.md` but did not declare it, so the gallery showed only the one-line description.
- **The disk output writer works in trimmed, Native AOT and file-based apps.** `FileSystemOutputWriter` serialized
  anonymous objects and `DocumentChunk.Props` through reflection-based JSON, which those apps turn off — every write threw
  «Reflection-based serialization has been disabled». It now builds the JSON as `JsonNode` trees; the `FileFlux` package is
  `IsAotCompatible` like `FileFlux.Core`. A `Props` value of a type the writer does not know is serialized by reflection
  where the app allows it (as before) and written as its `ToString()` text where it does not.
- **JSON and JSON Lines output files have no byte order mark** (RFC 8259); a JSON Lines reader no longer finds three stray
  bytes before the first record, and Markdown front matter starts with `---`.
- **Breaking: with format `jsonl`, the document is written to `content.md`.** It was Markdown written to `content.jsonl`.
- **Breaking: `chunks.jsonl` names the metadata members in camelCase** (`fileName`, `pageCount`, …), like every other key in
  the line and like the `json` format. They were PascalCase. Migration: read `metadata.fileName` instead of
  `metadata.FileName`.

## [0.51.0] - 2026-10-08

### Added
- **An image a presentation shows on several slides names every slide** — `ImageInfo.PageNumbers` (ascending;
  `PageNumber` stays the first). A picture reused across slides was attributed to its first slide only. Readers that know
  a single page (PDF) report it alone; the multimodal PowerPoint reader labels such a description
  `Presentation Image 2 (slides 1, 4):`. Picture bullets and picture fills still carry no slide — the parser does not
  reference them from slide content yet.

### Changed
- **Breaking** — **`LMSupplyOcrService` no longer accepts TIFF.** LMSupply 0.113.0 replaced its image library and decodes
  JPEG, PNG, WebP, GIF (first frame) and BMP; a TIFF now fails with `InvalidDataException`, and `SupportedImageFormats` no
  longer lists `tiff`. Migration: convert TIFF pages to PNG before OCR, or route `.tif`/`.tiff` to another
  `IImageToTextService`.
- **`LMSupplyEmbedderService` embeds with the model's default prefix on prefix-trained models** (LMSupply 0.112.0
  `EmbedAsync`): with an E5 or Nomic model (the `fast` alias is multilingual-e5-small) the semantic-chunking similarities
  change; the `default` model (BGE-M3, no prefix) is unchanged.

### Fixed
- **Picture alt text no longer carries the author's file paths or Office's generated descriptions into the body.** Word,
  PowerPoint, Excel and HWP readers keep a picture's alt text (`![alt](…)` in the text, `ImageInfo.Caption`) only when
  an author wrote it. An absolute path, `file:` URI or bare image file name recorded at insert time is dropped; a
  description Office generated (its «AI-generated content may be incorrect» disclaimer, or «Description automatically
  generated») moves to `ImageInfo.Properties["generated_alt_text"]` without the disclaimer. Alt text spanning several
  lines is joined, so the image reference stays one Markdown image instead of leaving its tail as a paragraph.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.111.0 -> 0.113.0, `LMSupply.Core` 0.111.0 -> 0.113.0, `LMSupply.Embedder` 0.111.0 -> 0.113.0, `LMSupply.Generator` 0.111.0 -> 0.113.0, `LMSupply.Ocr` 0.111.0 -> 0.113.0, `LMSupply.Transcriber` 0.111.0 -> 0.113.0.

## [0.50.1] - 2026-10-08

### Fixed
- **Images from a presentation carry the slide that shows them** (`ImageInfo.PageNumber`, 1-based), pictures inside groups
  included; media no slide references keeps it unset. The field was set for PDF images only, so an image
  description from a deck could not be attributed to its slide. The multimodal PowerPoint reader labels each described
  image with its slide (`Presentation Image 2 (slide 3):`).

## [0.50.0] - 2026-10-08

### Added
- **Word 97-2003 (`.doc`) and PowerPoint 97-2003 (`.ppt`) documents are read** by the Word and PowerPoint readers —
  paragraphs, headings, tables (also as `RawContent.Tables`), slides with their notes. `RawContent.File.Extension` is
  `.doc` / `.ppt`; a `.doc` saved under a `.docx` name is read and carries `[extension_mismatch]`. A Word 6.0/95 file
  fails with `extraction_error_kind=UnsupportedFormat`.

### Fixed
- **A password-protected `.doc`, `.ppt` or `.xls` fails with `EncryptedDocumentException`**, as an encrypted OOXML
  file does. The legacy `.xls` reader threw that type already, but with the file path as its whole message — no
  `extraction_failure_reason=encrypted_document` token and no `FileName`; both are set now
  (`EncryptedDocumentException.ForDocument`).
- **A reader handed another reader's format says so instead of reading it as its own.** The Office parser reads any
  Office container, so a workbook given to the Word reader under a `.docx` name could come back as a Word document; it now
  fails with `container_mismatch` and `detected_extension` (the reader factory routes such a file by its content, as
  before).

### Changed
- **Korean, Chinese and Japanese PDF text no longer splits words at line breaks** (Unpdf 0.33.0 -> 0.34.0). A word
  broken across lines used to come out with a space inside it (`둔 화`, `기준금리 를`), so a search for the word missed
  the sentence. On a justified Korean annual report about 1,800 such breaks are now joined; about one in five joins two
  separate words (`중앙은행들은정책금리를`) where the layout gives no way to tell them apart. Page numbers set in a side
  margin are no longer read into the body text (`증 8 가` -> `증가`); superscripts set with a text rise and text in a
  horizontally scaled matrix keep their place and size.
  Unchanged and now more frequent (22 lines on the same report, 14 before): a negative number that begins a line of
  text outside a detected table is read as a list item and loses its sign (`-0.2` -> `- 0.2`); reported upstream.
- **A `.docx` paragraph that starts at a tab stop is no longer a code block** (Undoc 0.15.0 -> 0.16.0).
- Unhwp 0.14.0 -> 0.15.0 (no change to extracted text).

## [0.49.2] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.13.0 -> 0.14.0, `FluxImprover` 0.18.2 -> 0.18.3, `Iyu.Conventions.Testing` 0.4.0 -> 0.5.0, `LMSupply.Captioner` 0.110.0 -> 0.111.0, `LMSupply.Core` 0.110.0 -> 0.111.0, `LMSupply.Embedder` 0.110.0 -> 0.111.0, `LMSupply.Generator` 0.110.0 -> 0.111.0, `LMSupply.Ocr` 0.110.0 -> 0.111.0, `LMSupply.Transcriber` 0.110.0 -> 0.111.0. No source changes.

## [0.49.1] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.109.0 -> 0.110.0, `LMSupply.Core` 0.109.0 -> 0.110.0, `LMSupply.Embedder` 0.109.0 -> 0.110.0, `LMSupply.Generator` 0.109.0 -> 0.110.0, `LMSupply.Ocr` 0.109.0 -> 0.110.0, `LMSupply.Transcriber` 0.109.0 -> 0.110.0. No source changes.
- Re-pinned sibling package(s) `FluxImprover` 0.18.1 -> 0.18.2.

## [0.49.0] - 2026-10-07

### Fixed
- **The OpenAI-compatible analysis service, AI metadata enrichment and the native Office readers work in apps that turn
  reflection-based JSON off** — trimmed and native AOT publishes, and file-based `dotnet run app.cs`, where it is off by
  default. `OpenAICompatibleDocumentAnalysisService` threw «Reflection-based serialization has been disabled» on its
  first call (0.48.1 measured), so every LLM refinement pass through it failed. Its request and response, the Office
  parser's resource JSON and the enricher's metadata are now read without reflection. The language detector finds its
  profile next to the application in a single-file app.

### Changed
- **Breaking**: `StructuredElement.GetData<T>()`, `GetTableData()`, `GetSpecData()` and `GetCodeData()` are removed — no
  caller in this repository or its consumers, and the generic one cannot be made trim-safe. Migration: read
  `StructuredElement.Data` (a `JsonElement`) directly.
- `FileFlux.Core` builds with trim/AOT analysis as errors, so a new reflection-based call fails its build.
  `AddDocumentReader<T>` / `AddDocumentParser<T>` keep `T`'s public constructors for the trimmer.
- Still reflection-based: writing extract/chunk output to disk (`ExtractToDirectoryAsync`, `ChunkToDirectoryAsync`,
  `ProcessToDirectoryAsync`, the CLI).

## [0.48.1] - 2026-10-07

### Fixed
- **A page every refinement pass failed on is no longer recorded as `Refined`.** A page's span carries its surrounding
  whitespace and the refiner trims its output, so a page that came back unchanged except for that trim was judged a
  refinement (with the page's own text kept). It is now `Native` with its reason (`passes_failed`, `no_pass_needed`);
  measured on a public central-bank report, 11 of 11 pages were mislabelled this way when the model endpoint failed.
- **`NativeCoverage` is 1.0 for an output that keeps every word.** Matching longest words first anywhere let a long word
  take the place a straddled shorter one needed, so a page compared with itself scored 0.991–0.998 on real Korean pages
  («ab bbb» scored 0.6). Words are now matched in the page's order, each from where the previous one ended.

## [0.48.0] - 2026-10-07

### Changed
- **Breaking**: **page-scoped refinement no longer rejects a re-spacing as lost content.** `LlmRefineOptions.MinTokenCoverage`
  is now `MinNativeCoverage` (default 0.95) and measures something else: each of the page's words counts as kept when it
  occurs in the output with spaces and punctuation removed (case- and compatibility-folded, weighted by length), so
  joining words a line wrap split («대응하 여» → «대응하여») keeps 1.0 where the old whitespace-word count dropped below
  0.9 on most Korean pages. A dropped or reworded passage still lowers it. `PageRefinement.NativeCoverage` is the gated
  number; `TokenCoverage` stays as the word view for comparison. Migration: rename `MinTokenCoverage` to
  `MinNativeCoverage`.
- **Breaking**: **`PageReadingOptions.MinNativeCoverage` and `PageRead.NativeCoverage` use the same measure**, so a
  vision read that spaces words differently from the text layer is no longer kept back as low coverage. A threshold
  tuned against the old word count may now let more reads replace their page.
- **The sentence and OCR passes look for their trigger in every script.** `RestoreSentences` was sent only when a line
  ended and the next began with an ASCII lowercase letter, so it never ran on Korean, Japanese or Chinese text; it now
  fires on lowercase and caseless letters (and on CRLF text). The OCR pass's spaced-letter trigger is widened the same way.

- **Parsers re-pinned: Unpdf 0.33.0, Undoc 0.15.0, Unhwp 0.14.0.** What changes in the output:
  - Emphasis markers sit where Markdown reads them: punctuation goes outside `*`/`**` and a punctuation-only styled run is
    written plain (a Korean report's `**｢**한국은행법**｣**` is now `｢한국은행법｣`). PDF italic is now read from the font
    descriptor too, so italic captions and run-in headings gain `*…*` where they had none.
  - Word and PowerPoint text no longer gets a space where two differently formatted runs meet (`H<sub>2</sub>O`, a word
    with one bold letter).
  - A page rendered for `PageReading` paints text in standard and common system fonts that are not embedded with a
    stand-in face, so such a page is no longer kept back as `render_gaps` and its read may replace a lost text layer.
    Composite (CJK), Type 3 and symbolic fonts that are not embedded still count as gaps.
  - The renderer no longer depends on an unmaintained font parser (RUSTSEC-2026-0192).

### Added
- **Every enabled refinement pass reports what became of it.** `LlmRefinementInfo.Passes` lists `LlmRefinementPass`
  entries (`NotNeeded` — no call made, `Kept`, `Applied`, `Failed` with `Reason` `truncated` / `context_too_small` /
  `empty_output` / `error` and the note). An empty answer is now a failure with a note instead of a silent "no change".
- **A `Native` page in page-scoped refinement says why.** `PageRefinement.Reason` is `no_pass_needed` when no pass
  applied to the page and `passes_failed` when every pass that was sent failed (also listed in the document's warnings);
  no reason means the model kept the page. `PageRefinement.Passes` and `Notes` carry the refiner's report for the page
  instead of dropping it.

## [0.47.0] - 2026-10-07

### Added
- **A PDF page can be rendered and read by a vision model.** `ExtractOptions.PageReading` (`PageReadingOptions`:
  `SelectPages` over the page record, `Dpi` default 150, `MaxPages`, `MinNativeCoverage` default 0.9) renders each
  selected page (Unpdf `RenderPage`) and reads it through the registered `IImageToTextService`. The read replaces the
  page's text — and the page spans are re-expressed — only where the page could not be read: no text layer, or lost
  content (undecodable streams, discarded text runs, U+FFFD) when the read keeps the page's own words. A render that
  could not paint everything (fonts not embedded, image codecs, inline images) never replaces text, and neither does a
  read of a page with tables. Every selected page gets a `RawContent.PageReads` entry with its outcome, reason, the read
  text and the render's gaps. Off unless `SelectPages` is set; on the multimodal PDF reader, file and stream alike.
- **`PageQuality` reports the page's layout and image coverage.** `ImageCoverage` (0–1, a full-page scan is near 1),
  `ColumnCount`, `ReadingRegions`, `AmbiguousLayoutRegions` (where the reading order guessed across two columns),
  `RotatedTextRuns`, `RuledGrids`/`RuledTables` and `Rotation`, from the parser's page statistics.
- **An image on a page replaced by its read is marked `ImageInfo.ReadAsPage`.** What it shows is already in the page's
  text (a full-page scan is the common case), so a describer can skip it; the multimodal reader's own image pass skips it
  instead of appending its text a second time.

### Changed
- **Breaking**: `IDocumentProcessor.ExtractAsync(ExtractOptions? options = null, CancellationToken cancellationToken = default)`
  replaces `ExtractAsync(CancellationToken)`, like `RefineAsync(RefineOptions?, …)`. Migration: a caller that passed the
  token positionally writes `ExtractAsync(cancellationToken: token)`; an implementation adds the parameter.

### Fixed
- **Extraction options reach the reader through a processor.** `StatefulDocumentProcessor` (what `AddFileFlux` and
  `IDocumentProcessorFactory` hand out) always called its reader with no options, so `ExtractImages`, `MaxImageSize` and
  `PageRange` could only be set by calling a reader directly. Pass them to `ExtractAsync(options)`; a stage that extracts
  on its own (refine, chunk) still uses the defaults.

## [0.46.1] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.12.0 -> 0.13.0, `FluxImprover` 0.18.0 -> 0.18.1, `LMSupply.Captioner` 0.108.0 -> 0.109.0, `LMSupply.Core` 0.108.0 -> 0.109.0, `LMSupply.Embedder` 0.108.0 -> 0.109.0, `LMSupply.Generator` 0.108.0 -> 0.109.0, `LMSupply.Ocr` 0.108.0 -> 0.109.0, `LMSupply.Transcriber` 0.108.0 -> 0.109.0. No source changes.

## [0.46.0] - 2026-10-07

### Changed
- **PDF text is read by Unpdf 0.31.0 (was 0.26.0).** What changes in extracted text:
  - Text outside a page's visible area — the slug of a print-ready page, a stamp or notice in the margin of a larger
    page placed on a smaller one — is no longer extracted, and running heads are looked for in the crop box's margins.
  - Two columns of running text are no longer read as a table, and pages with a table keep their column reading order
    (a column is read to its end, the table where it stands). On a 13-page Korean central-bank report excerpt this removed 42 of
    46 «table» rows that held sentences out of order and every repeated watermark/stamp line.
  - Bold that a font declares (weight, ForceBold, the embedded program's weight) counts as bold, and a short bold line
    titling what follows, or a numbered title such as «01 - Introduction», becomes a heading.
  - Text in embedded Type 1 / bare CFF fonts reads through the font's own encoding (TeX ligatures, quotes, dashes and
    math symbols no longer turn into other characters).
  Extracted text changes for such PDFs — a vault that re-extracts on extractor minor changes picks this up.
- **Office documents are read by Undoc 0.14.0 (was 0.13.4).** A PowerPoint's images are the media its slides show;
  media used only by a slide layout or master is no longer returned. A spreadsheet row under a vertical merge has no
  cell at the covered position, as in Word.

### Added
- **Legacy `.xls` workbooks return their tables.** Each non-empty sheet is a `TableData` in `RawContent.Tables` (first
  row as header, merged ranges as `MergedCells`, `PageNumber` = the sheet's position, `Props["section_name"]` = sheet
  name) and a `RawContent.Spans` entry, as for `.xlsx`. The text is written the same way as `.xlsx` too — sheets
  separated by a rule, fully empty trailing columns trimmed — so `.xls` text changes slightly.
- **An Office image carries its alt text.** Word and PowerPoint images returned in `RawContent.Images` have
  `ImageInfo.Caption` set to the picture's description (alt text) when the document has one.

### Fixed
- **A table with no cells is not returned.** A worksheet (or other section) holding an empty table produced a
  `TableData` with 0 rows and no text block, so matching `Tables` to the text's table blocks by order went off by one.
- **One picture is returned once.** Word and PowerPoint images are the resources Undoc marks as `primary`; the SVG
  original Office writes beside a picture's raster rendering (`alternate`) and an HD Photo effects layer (`layer`) are
  no longer returned as images of their own.

## [0.45.0] - 2026-10-06

### Changed
- **A table header of several rows becomes one header row that names every column.** A merged group row above column
  labels (a spreadsheet's «기본 정보» over «연번 · 구분 · …») is written as `기본 정보 / 연번 | 기본 정보 / 구분 | …`. Before,
  Markdown's single header row held only the group labels and the column labels became the first data row, so a table
  chunk, which repeats only the header row, lost the column names after its first piece. Applies to header rows the
  parser declares and to any top row with a horizontally merged cell; `TableData.Cells` is unchanged. Table text
  changes for such tables — a vault that re-extracts on extractor minor changes picks this up.
- Re-pinned sibling package(s) `FluxImprover` 0.17.0 -> 0.18.0.

## [0.44.0] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.11.0 -> 0.12.0.

### Fixed
- **An Office HD Photo effects layer is no longer returned as an image.** PowerPoint stores an artistic-effects layer
  (`.wdp`) beside the picture it belongs to; the Word, PowerPoint and Excel readers (and their multimodal wrappers) now
  return only resources the parser reports as images, so the layer no longer reaches an image enricher as an «image the
  model cannot read». The picture itself is still returned.
- **TIFF and JPEG XR images are named by their type.** Their bytes are now recognised (`image/tiff`,
  `image/vnd.ms-photo`), and `.tif`/`.tiff`/`.wdp`/`.jxr`/`.hdp` ids fall back to those types, instead of
  `application/octet-stream`. Image lists change for documents with such parts — a vault that re-extracts on extractor
  minor changes picks this up.

## [0.43.0] - 2026-10-06

### Added
- **Per-page extraction quality for PDFs.** `RawContent.Quality.Pages` carries one `PageQuality` per page: the page's
  character count and U+FFFD count in `Text`, the parser's text/image/form operator counts, whether an unreadable OCR
  layer was dropped, and the suppressed text runs and undecodable content streams on that page. A consumer can pick the
  pages to read another way (a scanned page, a page with known loss, a garbled page) without re-parsing.
- **Page-scoped, checked LLM refinement.** `LlmRefineOptions.Scope = LlmRefineScope.Pages` sends each selected page
  (`SelectPages`, over the page record) to the refiner alone. Pages longer than `MaxPageCharacters` are skipped, not cut.
  An output is kept only if it keeps `MinTokenCoverage` (default 0.95) of the page's words and, with
  `RequireSameNumbers` (default on), exactly its numbers; otherwise the page keeps its text. The page spans are
  re-expressed over the result, so chunks keep their pages. `LlmRefinedContent.Pages` reports each page's outcome and
  reason. Works with any `ILlmRefiner`. The default scope stays `Document`.
- **`LlmRefinedContent.Spans`.** Carried when the text is unchanged or refined page by page; empty after a whole-document
  rewrite, as before.

### Changed
- **The multimodal readers return everything their base reader produced.** They rebuilt the result member by member
  and dropped what they did not list (`Quality`, `Duration`, `ReadId`); they now copy it and change only the text,
  hints, warnings and reader type.

### Removed
- **Breaking**: `ExtractionQuality.Confidence`, `CharCount`, `Language` and `Issues`. No reader ever set them
  (`Confidence` always read 1.0). Migration: use `Quality.Pages`, or `Text.Length` for the character count.

## [0.42.0] - 2026-10-06

### Changed
- **PDF text follows the columns of a two-column page.** Lines of the left and right column that share a baseline are no
  longer joined, and a word hyphenated at the end of a column line is rejoined within its column instead of with the
  other column's text (Unpdf 0.26.0). Extracted PDF text changes for multi-column documents — a vault that re-extracts
  on extractor minor changes picks this up.
- **PDF tables come out as GFM tables.** The header row is followed by a delimiter row and the body rows directly, so a
  table's header no longer reads as a separate paragraph (Unpdf 0.26.0).

### Dependencies
- Unpdf 0.26.0, Undoc 0.13.4, Unhwp 0.13.3.

## [0.41.1] - 2026-10-06

### Fixed
- **`ProcessAsync` chunks carry what the chunker recorded.** The chunking step behind `ProcessAsync`/`ChunkAsync` dropped
  the chunker's metadata, so table pieces from FluxCurator 0.11.0 reached consumers without their `table`,
  `table_index`, `table_piece`/`table_pieces` and `table_row_start`/`table_row_end` keys (only the adapter path kept
  them). They now arrive in `DocumentChunk.Props`.
- **Refining works in an app that disables reflection-based JSON** (trimmed, native AOT, file-based `dotnet run app.cs`).
  The code, table and list data attached to structured elements is serialized with generated code; it used reflection and
  `RefineAsync`/`ProcessAsync` failed with "Reflection-based serialization has been disabled". The JSON shape is unchanged.

## [0.41.0] - 2026-10-06

### Added
- **Readers carry tables as data.** The PDF, Word, PowerPoint, Excel (.xlsx) and HWP readers fill
  `RawContent.Tables` (`TableData`: cell grid, header flag, merged cells, page or sheet, caption, detection method and
  confidence) from the parser's table structure — the same tables the text carries inline. PDF tables are inferred
  from page layout and say so (`DetectionMethod = Heuristic`, `Confidence = 0.5`: the header flag is the parser's
  default). New `TableMarkdown.Render(TableData)` renders any table the way FileFlux does.
- **Excel sheets are spans.** Each sheet is a `RawContent.Spans` entry (`Page` = the sheet's position), so chunks know
  their sheet; `ReadAsync` reports the real sheet names instead of `Sheet1`, `Sheet2`, ….

### Fixed
- **A merged cell in an .xlsx sheet no longer shifts the values to its right.** Sheet text is now written from the
  parser's table structure instead of its Markdown, which padded a vertically merged cell twice (a 3-column sheet came
  out as a 4-column table with values one column off).
- Multimodal PDF/Word/PowerPoint/Excel readers kept the base reader's tables but dropped its page spans, status and
  errors; they now carry all of them.

### Changed
- **`DocumentProcessorFactoryBuilder.CreateDefault()` refines like `AddFileFlux`.** It now composes the same Markdown
  converter, normaliser and refiner that dependency injection registers, so the same file yields the same refined text
  from either; before, a harness built on `CreateDefault()` measured a different pipeline from production.
- **The refine path no longer damages tables.** A header row separated from its body by a blank line is re-attached
  (it was validated alone and demoted to text, and the first data row promoted to header); a delimiter row is as wide as
  the table (it counted one cell too many); a table with consistent columns is no longer broken up because one cell is
  long; and a table that cannot stay GFM keeps its pipes, so an empty cell (a merge position) still places the values
  after it. A pipe block without a delimiter row gets an empty header instead of promoting its first data row.
- Re-pinned sibling package(s) `FluxCurator` 0.10.4 -> 0.11.0, `LMSupply.Captioner` 0.107.0 -> 0.108.0, `LMSupply.Core` 0.107.0 -> 0.108.0, `LMSupply.Embedder` 0.107.0 -> 0.108.0, `LMSupply.Generator` 0.107.0 -> 0.108.0, `LMSupply.Ocr` 0.107.0 -> 0.108.0, `LMSupply.Transcriber` 0.107.0 -> 0.108.0.
- Re-pinned sibling package(s) `FluxImprover` 0.16.3 -> 0.17.0.

### Removed
- **Breaking — the pipeline no longer rebuilds or extends the text from `RawContent.Tables`/`Blocks`.** The refiner
  replaced the whole text with a rendering of the structured view whenever a reader filled it (dropping cleanup and page
  spans, and writing tables twice), the Markdown converter prepended the tables, and the extract-to-directory output
  appended a `## Tables` section; all three rendered the header row twice. `RawContent.Text` is the document; `Tables`
  is a structured view of the tables already in it. Migration: a custom `IDocumentReader` that filled `Tables` or
  `Blocks` without writing them into `Text` must write them into `Text` (for tables, `TableMarkdown.Render`).

## [0.40.0] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.106.1 -> 0.107.0, `LMSupply.Core` 0.106.1 -> 0.107.0, `LMSupply.Embedder` 0.106.1 -> 0.107.0, `LMSupply.Generator` 0.106.1 -> 0.107.0, `LMSupply.Ocr` 0.106.1 -> 0.107.0, `LMSupply.Transcriber` 0.106.1 -> 0.107.0.
- Re-pinned sibling package(s) `FluxImprover` 0.16.2 -> 0.16.3.

### Removed
- **Breaking: public types that nothing used are removed.** No code path in this library constructed, returned or accepted them, and no implementation existed where they were interfaces. Code that never named them is unaffected; code that did can delete the reference - there was no behaviour behind it.
  Removed: `DocumentQualityReport`, and the native-interop leftovers `HwpFormat`, `UnhwpErrorCodes`, `UndocJsonFormat`.

## [0.39.1] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.106.0 -> 0.106.1, `LMSupply.Core` 0.106.0 -> 0.106.1, `LMSupply.Embedder` 0.106.0 -> 0.106.1, `LMSupply.Generator` 0.106.0 -> 0.106.1, `LMSupply.Ocr` 0.106.0 -> 0.106.1, `LMSupply.Transcriber` 0.106.0 -> 0.106.1.
- Re-pinned sibling package(s) `FluxImprover` 0.16.1 -> 0.16.2.

### Fixed
- **Breaking** (released as a patch) — **cancelling a call now cancels it.** 46 method(s) that take a `CancellationToken` caught every exception to
  return a fallback (`null`, an empty result, a failure value) or to log and continue, and treated the caller's own
  cancellation the same way. They now let the caller's `OperationCanceledException` through; other failures behave
  as before. Affected: document readers, enrichment, LLM refinement, image processing, semantic boundary detection and the LMSupply OCR/captioner services.
  Migration: code that relied on a cancelled call returning `null`, an empty result or a failure value now
  receives `OperationCanceledException` — catch it where a cancellation is expected.

## [0.39.0] - 2026-10-06

### Removed
- **Breaking:** `FileSystemResultStorage` (with `ProcessingSummary`) and `TestResultsStorage`. Nothing in FileFlux used
  them and neither was documented — a debugging aid for dumping pipeline stages to disk and a test helper that shipped
  in the package. Serialize `RawContent` / `RefinedContent` / `DocumentChunk` yourself if you were writing them out.

## [0.38.3] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.16.0 -> 0.16.1, `LMSupply.Captioner` 0.105.2 -> 0.106.0, `LMSupply.Core` 0.105.2 -> 0.106.0, `LMSupply.Embedder` 0.105.2 -> 0.106.0, `LMSupply.Generator` 0.105.2 -> 0.106.0, `LMSupply.Ocr` 0.105.2 -> 0.106.0, `LMSupply.Transcriber` 0.105.2 -> 0.106.0. No source changes.

## [0.38.2] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.12 -> 0.16.0. No source changes.

## [0.38.1] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.11 -> 0.15.12, `LMSupply.Captioner` 0.105.1 -> 0.105.2, `LMSupply.Core` 0.105.1 -> 0.105.2, `LMSupply.Embedder` 0.105.1 -> 0.105.2, `LMSupply.Generator` 0.105.1 -> 0.105.2, `LMSupply.Ocr` 0.105.1 -> 0.105.2, `LMSupply.Transcriber` 0.105.1 -> 0.105.2. No source changes.

## [0.38.0] - 2026-10-05

### Removed
- **Breaking: the unused result wrappers `ProcessingResult<T>` (in both `FileFlux.Core` and `FileFlux.Domain`) and the
  `FileFlux.Domain` copies of `ProcessingProgress` / `ProcessingStage`.** Nothing returned the wrappers — processing
  reports failures as exceptions — and the second copies duplicated the `FileFlux.Core` types under another namespace.
  Migration: use `FileFlux.Core.ProcessingProgress` / `ProcessingStage`; the non-generic `ProcessingResult` (the chunk
  list) is unchanged.

## [0.37.2] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.105.0 -> 0.105.1, `LMSupply.Core` 0.105.0 -> 0.105.1, `LMSupply.Embedder` 0.105.0 -> 0.105.1, `LMSupply.Generator` 0.105.0 -> 0.105.1, `LMSupply.Ocr` 0.105.0 -> 0.105.1, `LMSupply.Transcriber` 0.105.0 -> 0.105.1.
- Re-pinned sibling package(s) `FluxImprover` 0.15.10 -> 0.15.11.

### Dependencies
- OpenAI 2.14.0.

## [0.37.1] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.9 -> 0.15.10, `LMSupply.Captioner` 0.104.0 -> 0.105.0, `LMSupply.Core` 0.104.0 -> 0.105.0, `LMSupply.Embedder` 0.104.0 -> 0.105.0, `LMSupply.Generator` 0.104.0 -> 0.105.0, `LMSupply.Ocr` 0.104.0 -> 0.105.0, `LMSupply.Transcriber` 0.104.0 -> 0.105.0. No source changes.

## [0.37.0] - 2026-10-04

### Fixed
- **A PDF whose text is drawn inside form XObjects yields its text.** Such documents (one form per page is common in
  exported reports) used to give 0 characters; two real reports now give about 18,000 and 34,000 characters with page
  locations and their images. Images inside forms are extracted too. (Unpdf 0.22.0 -> 0.25.0.)
- **A scanned PDF whose page image is extracted is reported as `no_text_layer`.** Its text was the image reference
  alone (`![](page1_Im0.png)`), which counted as text, so the scan carried no failure reason and no warning. The
  classification now looks at text besides image references. A scan wrapped in a form XObject is `no_text_layer` too,
  no longer `text_not_extracted`.
- **A page content stream the parser cannot decode is no longer reported as a blank page.** The stream was left out and
  the page read as `blank_page`. It is now `text_not_extracted` with `Hints["undecodable_content_streams"]`, and when the
  rest of the document did yield text, the hint and a warning say the text is not complete (status `Partial`).

### Changed
- **`extraction_failure_reason = "text_not_extracted"` now means undecodable content**, not "drawn through a form XObject
  the parser did not read" — the parser reads forms.
- Embedded image ids keep their extension-free form (`page20_Im6`) although the parser's resource ids now carry the file
  extension; the page an image is drawn on comes from the parser's resource metadata instead of the id.
- Undoc 0.13.0 -> 0.13.2, Unhwp 0.13.0 -> 0.13.1.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.103.0 -> 0.104.0, `LMSupply.Core` 0.103.0 -> 0.104.0, `LMSupply.Embedder` 0.103.0 -> 0.104.0, `LMSupply.Generator` 0.103.0 -> 0.104.0, `LMSupply.Ocr` 0.103.0 -> 0.104.0, `LMSupply.Transcriber` 0.103.0 -> 0.104.0.
- Re-pinned sibling package(s) `FluxImprover` 0.15.8 -> 0.15.9.

## [0.36.2] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.7 -> 0.15.8, `LMSupply.Captioner` 0.102.0 -> 0.103.0, `LMSupply.Core` 0.102.0 -> 0.103.0, `LMSupply.Embedder` 0.102.0 -> 0.103.0, `LMSupply.Generator` 0.102.0 -> 0.103.0, `LMSupply.Ocr` 0.102.0 -> 0.103.0, `LMSupply.Transcriber` 0.102.0 -> 0.103.0. No source changes.

## [0.36.1] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.6 -> 0.15.7, `LMSupply.Captioner` 0.101.0 -> 0.102.0, `LMSupply.Core` 0.101.0 -> 0.102.0, `LMSupply.Embedder` 0.101.0 -> 0.102.0, `LMSupply.Generator` 0.101.0 -> 0.102.0, `LMSupply.Ocr` 0.101.0 -> 0.102.0, `LMSupply.Transcriber` 0.101.0 -> 0.102.0. No source changes.

## [0.36.0] - 2026-10-03

### Added
- **HWP and HWPX documents, and legacy workbooks, are recognised by content too.** An `.hwp` sent as `.doc`, an HWPX
  package under any name (its `mimetype` entry says `application/hwp+zip`), or an `.xls` workbook under a `.docx`
  name is read by the HWP or legacy Excel reader, with the same `declared_extension` hint and `[extension_mismatch]`
  warning as 0.35.0's PDF/OOXML routing. A compound file is identified by its directory streams (`FileHeader` +
  `BodyText`/`DocInfo`, or `Workbook`/`Book`), never by a byte scan; an encrypted Office file is still left to its
  declared reader, which reports it as encrypted.

### Changed
- An `.xls` workbook under an `.xlsx` name, read through the document processor, now carries the
  `[extension_mismatch]` note like every other routed file (the Excel reader used to switch readers silently).
- The HWP and legacy Excel readers accept content they parse whatever its name; the HWP reader reports the generation
  it parsed (`File.Extension`, `hwp_format`) from the content.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.100.0 -> 0.101.0, `LMSupply.Core` 0.100.0 -> 0.101.0, `LMSupply.Embedder` 0.100.0 -> 0.101.0, `LMSupply.Generator` 0.100.0 -> 0.101.0, `LMSupply.Ocr` 0.100.0 -> 0.101.0, `LMSupply.Transcriber` 0.100.0 -> 0.101.0.
- Re-pinned sibling package(s) `FluxImprover` 0.15.5 -> 0.15.6.

## [0.35.0] - 2026-10-03

### Added
- **A document whose name claims the wrong format is read as what it is.** When the name selects the wrong reader (a
  browser's "Save as PDF" kept under a `.docx` name) or none (a PDF downloaded as `.bin`), reader selection consults the
  content: a PDF, or an OOXML package told apart as `.docx` / `.xlsx` / `.pptx` by its part folders, goes to the reader
  for that format. `RawContent.File.Extension` is the format that was parsed, the `declared_extension` hint keeps the
  name's claim, and a warning carries `[extension_mismatch]`. Content that cannot be told apart (text, HTML, legacy
  compound files, damaged packages) keeps the declared reader. Applies to file, stream (seekable) and byte inputs of the
  document processor and to `FluxDocumentProcessor.ExtractAsync`.
- `FormatSignature` (`Detect` / `DetectFile` / `DetectStream` / `DetectBytes` / `NoteDeclaredMismatch`) and
  `IDocumentReaderFactory.GetReader(string fileName, string? detectedExtension)`.

### Changed
- **The PDF, Word, Excel and PowerPoint readers accept content they parse whatever its name.** A caller holding one of
  these readers is no longer refused with "File format not supported" when the content is that reader's format.
- **A container mismatch names the format the content actually is.** When an Office reader is handed content that is a
  format another reader parses, the failure carries `[detected_extension=.pdf]` (for example) next to
  `[extraction_failure_reason=container_mismatch]`, instead of only "not a document this reader can parse".
  `ContainerSignature.AnnotateFailure` takes the detected format as a new parameter (**Breaking** for direct callers).
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.99.0 -> 0.100.0, `LMSupply.Core` 0.99.0 -> 0.100.0, `LMSupply.Embedder` 0.99.0 -> 0.100.0, `LMSupply.Generator` 0.99.0 -> 0.100.0, `LMSupply.Ocr` 0.99.0 -> 0.100.0, `LMSupply.Transcriber` 0.99.0 -> 0.100.0.
- Re-pinned sibling package(s) `FluxImprover` 0.15.4 -> 0.15.5.

### Fixed
- The README's "Mislabelled workbooks" note sat inside the supported-formats table and cut it in two; it now follows the
  table.

## [0.34.3] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.15.3 -> 0.15.4, `LMSupply.Captioner` 0.98.2 -> 0.99.0, `LMSupply.Core` 0.98.2 -> 0.99.0, `LMSupply.Embedder` 0.98.2 -> 0.99.0, `LMSupply.Generator` 0.98.2 -> 0.99.0, `LMSupply.Ocr` 0.98.2 -> 0.99.0, `LMSupply.Transcriber` 0.98.2 -> 0.99.0. No source changes.

## [0.34.2] - 2026-10-02

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.98.1 -> 0.98.2, `LMSupply.Core` 0.98.1 -> 0.98.2, `LMSupply.Embedder` 0.98.1 -> 0.98.2, `LMSupply.Generator` 0.98.1 -> 0.98.2, `LMSupply.Ocr` 0.98.1 -> 0.98.2, `LMSupply.Transcriber` 0.98.1 -> 0.98.2. No source changes.
- Re-pinned sibling package(s) `FluxImprover` 0.15.2 -> 0.15.3.

## [0.34.1] - 2026-10-02

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.10.3 -> 0.10.4, `FluxImprover` 0.15.1 -> 0.15.2, `LMSupply.Captioner` 0.98.0 -> 0.98.1, `LMSupply.Core` 0.98.0 -> 0.98.1, `LMSupply.Embedder` 0.98.0 -> 0.98.1, `LMSupply.Generator` 0.98.0 -> 0.98.1, `LMSupply.Ocr` 0.98.0 -> 0.98.1, `LMSupply.Transcriber` 0.98.0 -> 0.98.1. No source changes.

## [0.34.0] - 2026-10-02

### Added
- **PDF images carry the page they are drawn on.** `ImageInfo.PageNumber` (1-based, the numbering of the document's page
  spans, so it agrees with the page of the surrounding text). Null for formats without pages and when the reader cannot
  tell.

### Fixed
- **A PDF whose text is drawn through form XObjects is no longer reported as a scan.** The PDF parser does not yet read
  text inside form XObjects and counts each form invocation as an image, so such a document came back empty with
  `extraction_failure_reason=no_text_layer` and the "image-only/scanned, requires OCR" warning. When no image is found
  the reason is now `text_not_extracted`, and the warning says the cause is undetermined: text inside form XObjects (not
  read yet; no OCR needed) or a scanned image wrapped in one (OCR needed) — the parser sees neither. The text itself is
  still lost until the parser reads form XObjects.
- **`StatefulDocumentProcessor` logs extraction warnings.** They were attached to the result but never logged, so an
  empty extraction showed only "Extracted 0 chars"; `DocumentProcessor` already logged them.
- **Packages now carry the license text.** Each `.nupkg` includes `LICENSE` next to the `MIT` expression, so an
  application that ships third-party notices can copy the copyright line from the package.

## [0.33.12] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `Flux.Abstractions` 0.26.0 -> 0.27.0, `FluxCurator` 0.10.2 -> 0.10.3, `FluxImprover` 0.14.24 -> 0.15.1. No source changes.

## [0.33.11] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.23 -> 0.14.24, `LMSupply.Captioner` 0.97.0 -> 0.98.0, `LMSupply.Core` 0.97.0 -> 0.98.0, `LMSupply.Embedder` 0.97.0 -> 0.98.0, `LMSupply.Generator` 0.97.0 -> 0.98.0, `LMSupply.Ocr` 0.97.0 -> 0.98.0, `LMSupply.Transcriber` 0.97.0 -> 0.98.0. No source changes.

## [0.33.10] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.22 -> 0.14.23, `LMSupply.Captioner` 0.96.0 -> 0.97.0, `LMSupply.Core` 0.96.0 -> 0.97.0, `LMSupply.Embedder` 0.96.0 -> 0.97.0, `LMSupply.Generator` 0.96.0 -> 0.97.0, `LMSupply.Ocr` 0.96.0 -> 0.97.0, `LMSupply.Transcriber` 0.96.0 -> 0.97.0. No source changes.

## [0.33.9] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.21 -> 0.14.22, `LMSupply.Captioner` 0.95.0 -> 0.96.0, `LMSupply.Core` 0.95.0 -> 0.96.0, `LMSupply.Embedder` 0.95.0 -> 0.96.0, `LMSupply.Generator` 0.95.0 -> 0.96.0, `LMSupply.Ocr` 0.95.0 -> 0.96.0, `LMSupply.Transcriber` 0.95.0 -> 0.96.0. No source changes.

## [0.33.8] - 2026-09-30

### Changed
- **Documentation comments describe behaviour only.** Build comments, test descriptions and a path example in `FileNameHelper` no longer carry internal references.
- Re-pinned sibling package(s) `FluxCurator` 0.10.1 -> 0.10.2, `LMSupply.Captioner` 0.94.0 -> 0.95.0, `LMSupply.Core` 0.94.0 -> 0.95.0, `LMSupply.Embedder` 0.94.0 -> 0.95.0, `LMSupply.Generator` 0.94.0 -> 0.95.0, `LMSupply.Ocr` 0.94.0 -> 0.95.0, `LMSupply.Transcriber` 0.94.0 -> 0.95.0.
- Re-pinned sibling package(s) `FluxImprover` 0.14.20 -> 0.14.21.

## [0.33.7] - 2026-09-30

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.10.0 -> 0.10.1, `FluxImprover` 0.14.19 -> 0.14.20, `LMSupply.Captioner` 0.93.1 -> 0.94.0, `LMSupply.Core` 0.93.1 -> 0.94.0, `LMSupply.Embedder` 0.93.1 -> 0.94.0, `LMSupply.Generator` 0.93.1 -> 0.94.0, `LMSupply.Ocr` 0.93.1 -> 0.94.0, `LMSupply.Transcriber` 0.93.1 -> 0.94.0. No source changes.

## [0.33.6] - 2026-09-30

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.9.1 -> 0.10.0, `FluxImprover` 0.14.18 -> 0.14.19, `LMSupply.Captioner` 0.93.0 -> 0.93.1, `LMSupply.Core` 0.93.0 -> 0.93.1, `LMSupply.Embedder` 0.93.0 -> 0.93.1, `LMSupply.Generator` 0.93.0 -> 0.93.1, `LMSupply.Ocr` 0.93.0 -> 0.93.1, `LMSupply.Transcriber` 0.93.0 -> 0.93.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.5] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.17 -> 0.14.18, `LMSupply.Captioner` 0.92.1 -> 0.93.0, `LMSupply.Core` 0.92.1 -> 0.93.0, `LMSupply.Embedder` 0.92.1 -> 0.93.0, `LMSupply.Generator` 0.92.1 -> 0.93.0, `LMSupply.Ocr` 0.92.1 -> 0.93.0, `LMSupply.Transcriber` 0.92.1 -> 0.93.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.4] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.16 -> 0.14.17, `LMSupply.Captioner` 0.92.0 -> 0.92.1, `LMSupply.Core` 0.92.0 -> 0.92.1, `LMSupply.Embedder` 0.92.0 -> 0.92.1, `LMSupply.Generator` 0.92.0 -> 0.92.1, `LMSupply.Ocr` 0.92.0 -> 0.92.1, `LMSupply.Transcriber` 0.92.0 -> 0.92.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.3] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.15 -> 0.14.16, `LMSupply.Captioner` 0.91.0 -> 0.92.0, `LMSupply.Core` 0.91.0 -> 0.92.0, `LMSupply.Embedder` 0.91.0 -> 0.92.0, `LMSupply.Generator` 0.91.0 -> 0.92.0, `LMSupply.Ocr` 0.91.0 -> 0.92.0, `LMSupply.Transcriber` 0.91.0 -> 0.92.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.2] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.14 -> 0.14.15, `LMSupply.Captioner` 0.90.0 -> 0.91.0, `LMSupply.Core` 0.90.0 -> 0.91.0, `LMSupply.Embedder` 0.90.0 -> 0.91.0, `LMSupply.Generator` 0.90.0 -> 0.91.0, `LMSupply.Ocr` 0.90.0 -> 0.91.0, `LMSupply.Transcriber` 0.90.0 -> 0.91.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.1] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.13 -> 0.14.14, `LMSupply.Captioner` 0.89.0 -> 0.90.0, `LMSupply.Core` 0.89.0 -> 0.90.0, `LMSupply.Embedder` 0.89.0 -> 0.90.0, `LMSupply.Generator` 0.89.0 -> 0.90.0, `LMSupply.Ocr` 0.89.0 -> 0.90.0, `LMSupply.Transcriber` 0.89.0 -> 0.90.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.33.0] - 2026-09-29

### Changed
- **An unknown `ChunkingOptions.Strategy` throws `ArgumentException`, before any stage runs.** It used to run as `Auto` without a
  word, so a typo — or a name from an older release such as `Smart`, `Intelligent`, `FixedSize` or `PageLevel` — chunked the document
  some other way than the caller asked. Names are matched case-insensitively; an unset strategy is still `Auto`.
- **A reader you add wins over the built-in reader for its extensions, whichever side of `AddFileFlux()` it is registered on.**
  `AddNativeOfficeReader()` (documented as «call before `AddFileFlux()`») and `AddFileFluxWithNativeOffice()` registered the native
  DOCX/XLSX/PPTX reader before the built-ins, and the reader factory prefers the reader registered last — so the native reader never
  ran. It does now; so does a reader added with `AddDocumentReader<T>()` before `AddFileFlux()`.

### Fixed
- **Stateful chunks report their language.** Every chunk from `ProcessAsync`/`ChunkAsync` reported `SourceInfo.Language = "en"` (the
  default) — a Korean document included — because the conversion dropped the language the chunker segmented with. Chunks from
  `ChunkStreamAsync`/`ProcessStreamAsync` also carried no `SourceInfo` at all (no source id, file path or title); they do now.
- **`ChunkingOptions.LanguageCode` reaches the chunker** on the stateful path (it did only on the legacy processor), and the streaming
  path honours `PreserveParagraphs`, `PreserveSentences` and `EnableChunkBalancing` too — it passed only the three sizes.
- The XML docs of the `ChunkingOptions` members only the legacy `FluxDocumentProcessor` reads (conditional enrichment, `CustomProperties`,
  `RefiningOptions`) say so and name where the stateful pipeline takes those settings.
- The document-type optimizer's default recommendation and the quality engine's boundary advice named strategies that do not exist
  (`Intelligent`); they name `Auto` and `Paragraph`. `ChunkMetadataEnricher` computes `quality.completeness` for every chunk — it
  was computed only for a `Smart` strategy, which no chunk ever had.
- **The README's Quick Start runs.** It resolved an `IDocumentProcessor` that `AddFileFlux()` never registers, called a
  `ProcessAsync(path)` the interface does not have and read `chunk.Index` (the property is `ChunkIndex`). It now goes through
  `IDocumentProcessorFactory.Create(path)` → `ProcessAsync()` → `Result`, and the streaming and options examples do too.
- **The README no longer advertises chunking strategies or keys that do not exist** — `Smart`/`Intelligent`/`FixedSize`/`PageLevel`,
  `Props["HierarchyPath"]` (the key is `hierarchy.path`, `ChunkPropsKeys.HierarchyPath`), `StructuralHints` (`RawContent.Hints`) —
  nor a metadata-enrichment option set the pipeline does not read. The package table puts the AI service interfaces in `FileFlux`,
  where they are, and says `IEmbeddingService` is not consumed by the pipeline.

## [0.32.0] - 2026-09-28

### Changed
- **PDF extraction uses Unpdf 0.22.0** (and Undoc / Unhwp 0.13.0). On a 33-page encyclopedia PDF, 0.21.0 gave 25 headings, five of them
  cut or split mid-word (`# oncept`, `# Carbon concentrating m echanism s`), and lost six more. 0.22.0 gives all 31 intact, keeps
  about 1,600 more digits (volume numbers, citation ids), and stops turning prose beside figures into tables.

### Fixed
- **A paragraph that starts with a number is not a heading.** The Markdown conversion promoted any line of the form «number, space,
  capital» — a whole paragraph beginning with an equation (`2 H2O + 2 NADP+ → …`) became `##`. It now applies the same title rule as
  numbered sections: short, not ending like a sentence.
- **A numbered label that starts lowercase is not a section title.** A diagram legend (`1. outer membrane`, `2. intermembrane space`)
  interleaved with body text became `##` headings. In scripts with letter case, a title does not start with a lowercase letter.

## [0.31.13] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.12 -> 0.14.13, `LMSupply.Captioner` 0.88.0 -> 0.89.0, `LMSupply.Core` 0.88.0 -> 0.89.0, `LMSupply.Embedder` 0.88.0 -> 0.89.0, `LMSupply.Generator` 0.88.0 -> 0.89.0, `LMSupply.Ocr` 0.88.0 -> 0.89.0, `LMSupply.Transcriber` 0.88.0 -> 0.89.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.12] - 2026-09-28

### Fixed

- **Numbered list items no longer become section headings.** With `RefineOptions.BuildSections` (the default), every
  line starting `1.`, `3-1.`, `①` or `(1)` was rewritten to a `##`/`###` heading, so a numbered reference list, footnotes,
  inline numbered points and tables of contents became sections. In a 33-page encyclopedia PDF, 116 of 141 headings
  were whole references, and the section titles came to 48,180 characters. A numbered line now becomes a heading only
  when it reads as a section title: at most 80 characters, not ending like a sentence, not next to another numbered
  line of the same kind, with body text after it, and outside code fences. Numbered sections separated by body text
  (`1. 개요` …) still become headings. The same PDF now has 25 headings, the ones its PDF extraction marks.

## [0.31.11] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.11 -> 0.14.12, `LMSupply.Captioner` 0.87.0 -> 0.88.0, `LMSupply.Core` 0.87.0 -> 0.88.0, `LMSupply.Embedder` 0.87.0 -> 0.88.0, `LMSupply.Generator` 0.87.0 -> 0.88.0, `LMSupply.Ocr` 0.87.0 -> 0.88.0, `LMSupply.Transcriber` 0.87.0 -> 0.88.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.10] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.10 -> 0.14.11 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.9] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.86.0 -> 0.87.0, `LMSupply.Core` 0.86.0 -> 0.87.0, `LMSupply.Embedder` 0.86.0 -> 0.87.0, `LMSupply.Generator` 0.86.0 -> 0.87.0, `LMSupply.Ocr` 0.86.0 -> 0.87.0, `LMSupply.Transcriber` 0.86.0 -> 0.87.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.8] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.9 -> 0.14.10, `LMSupply.Captioner` 0.85.0 -> 0.86.0, `LMSupply.Core` 0.85.0 -> 0.86.0, `LMSupply.Embedder` 0.85.0 -> 0.86.0, `LMSupply.Generator` 0.85.0 -> 0.86.0, `LMSupply.Ocr` 0.85.0 -> 0.86.0, `LMSupply.Transcriber` 0.85.0 -> 0.86.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.7] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.8 -> 0.14.9, `LMSupply.Captioner` 0.84.0 -> 0.85.0, `LMSupply.Core` 0.84.0 -> 0.85.0, `LMSupply.Embedder` 0.84.0 -> 0.85.0, `LMSupply.Generator` 0.84.0 -> 0.85.0, `LMSupply.Ocr` 0.84.0 -> 0.85.0, `LMSupply.Transcriber` 0.84.0 -> 0.85.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.6] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.7 -> 0.14.8, `LMSupply.Captioner` 0.83.0 -> 0.84.0, `LMSupply.Core` 0.83.0 -> 0.84.0, `LMSupply.Embedder` 0.83.0 -> 0.84.0, `LMSupply.Generator` 0.83.0 -> 0.84.0, `LMSupply.Ocr` 0.83.0 -> 0.84.0, `LMSupply.Transcriber` 0.83.0 -> 0.84.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.5] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.6 -> 0.14.7, `LMSupply.Captioner` 0.81.1 -> 0.83.0, `LMSupply.Core` 0.81.1 -> 0.83.0, `LMSupply.Embedder` 0.81.1 -> 0.83.0, `LMSupply.Generator` 0.81.1 -> 0.83.0, `LMSupply.Ocr` 0.81.1 -> 0.83.0, `LMSupply.Transcriber` 0.81.1 -> 0.83.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.4] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.5 -> 0.14.6, `LMSupply.Captioner` 0.80.0 -> 0.81.1, `LMSupply.Core` 0.80.0 -> 0.81.1, `LMSupply.Embedder` 0.80.0 -> 0.81.1, `LMSupply.Generator` 0.80.0 -> 0.81.1, `LMSupply.Ocr` 0.80.0 -> 0.81.1, `LMSupply.Transcriber` 0.80.0 -> 0.81.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.3] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.4 -> 0.14.5, `LMSupply.Captioner` 0.79.2 -> 0.80.0, `LMSupply.Core` 0.79.2 -> 0.80.0, `LMSupply.Embedder` 0.79.2 -> 0.80.0, `LMSupply.Generator` 0.79.2 -> 0.80.0, `LMSupply.Ocr` 0.79.2 -> 0.80.0, `LMSupply.Transcriber` 0.79.2 -> 0.80.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.2] - 2026-09-26

### Changed
- Audio from a stream goes straight to the LMSupply transcriber instead of through a temporary file — LMSupply 0.79.2 decodes a stream as it decodes a file (MP3 recognised from its bytes, mixed down, resampled to 16 kHz).
- Re-pinned sibling package(s) `LMSupply.*` 0.79.1 -> 0.79.2.

## [0.31.1] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.3 -> 0.14.4, `LMSupply.Captioner` 0.79.0 -> 0.79.1, `LMSupply.Core` 0.79.0 -> 0.79.1, `LMSupply.Embedder` 0.79.0 -> 0.79.1, `LMSupply.Generator` 0.79.0 -> 0.79.1, `LMSupply.Ocr` 0.79.0 -> 0.79.1, `LMSupply.Transcriber` 0.79.0 -> 0.79.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.31.0] - 2026-09-26

### Added
- **A recording of several people can read as who said what.** `AddLMSupplyTranscriber(configure: o => o.Diarize = true)` (or the new `LMSupplyTranscriberOptions`) labels each passage with its speaker (`S1: …`), and `NumSpeakers` fixes the count when it is known. Speaker separation downloads two small models on first use and is off by default.
- **Content read earlier can be refined and chunked with its source locations.** `IDocumentProcessorFactory.Create(RawContent)` starts a processor at the Extracted stage: no reader runs, and each chunk's `Location` (pages, times) comes from `RawContent.Spans`. A pipeline that stores extracted text and chunks it later no longer loses where each chunk came from.

### Fixed
- **Disposing a service provider with `Dispose()` no longer throws when an LMSupply service is registered.** The six LMSupply services (transcriber, captioner, OCR, embedder, generator, and the service factory) implemented only `IAsyncDisposable`, and a container disposed synchronously throws on such a singleton; they now implement `IDisposable` too.

### Changed
- Re-pinned sibling package(s) `LMSupply.*` 0.78.0 -> 0.79.0 (speaker separation in the transcriber).
- Re-pinned sibling package(s) `FluxImprover` 0.14.2 -> 0.14.3 — re-consumption of already-consumed iyulab packages.

## [0.30.0] - 2026-09-26

### Added
- **PDF chunks name their pages.** `Location.StartPage`/`EndPage` are filled for PDFs on every processor path
  (`ChunkAsync`, `ChunkStreamAsync`, the one-call `ProcessAsync`) — they existed but were always null.
- `RawContent.Spans` / `RefinedContent.Spans` (`SourceSpan`: `Page`, `StartTime`, `EndTime`): a reader says where each
  stretch of its text came from; refinement carries it and chunking writes it onto `Location`. `SourceLocation` gains
  `StartTime`/`EndTime` for timed sources.
- **Audio files are readable** (`.wav`, `.mp3`) when an `IAudioToTextService` is registered — the new port, which
  `FileFlux.Providers.LMSupply` implements with `AddLMSupplyTranscriber()` (a local transcriber, loaded on first use).
  The speech becomes the text, one paragraph per segment, and every chunk carries the time range of the recording it
  covers (`Location.StartTime`/`EndTime`, absolute across the file). Without a registered service audio stays
  unsupported, as before.

### Fixed
- `ChunkStreamAsync` sets `Location.HeadingPath`/`Section` and `Props["HierarchyPath"]` like `ChunkAsync` (they were
  empty on the streaming path).
- **Refinement with the default markdown converter keeps the cleanup done before it.** With the converter the default
  registration provides, the refiner handed the converter the raw text and replaced its own result with the output,
  so noise cleaning (artificial `Paragraph N` headings, collapsed runs of whitespace and blank lines), the PDF
  header/footer filter and numbered-section headings never reached the chunks. The converter now receives the text
  as cleaned so far — in `DocumentRefiner`, in the stateful processor's built-in refine, and in the legacy
  processor's refine step. **Behaviour change**: chunk text on the default path is cleaner; re-index if you compare
  chunks across versions.
- **After `LlmRefineAsync`, chunking reads the LLM's text**, as `IDocumentProcessor.ChunkAsync` documents ("uses
  LlmRefinedContent if available"). Both `ChunkAsync` and `ChunkStreamAsync` read the rule-refined text, so the LLM
  pass was paid for and discarded. When a rewrite changed the text, sections are rebuilt from it (by `LlmRefiner`, and
  by the processor when a refiner passes the old sections through), so heading paths match chunk offsets.
  **Behaviour change** for callers that run the LLM stage: chunks now carry its output.

### Removed
- The internal page mapping that read a `Hints["PageRanges"]` value no reader wrote.

## [0.29.2] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.14.1 -> 0.14.2, `LMSupply.Captioner` 0.77.0 -> 0.78.0, `LMSupply.Core` 0.77.0 -> 0.78.0, `LMSupply.Embedder` 0.77.0 -> 0.78.0, `LMSupply.Generator` 0.77.0 -> 0.78.0, `LMSupply.Ocr` 0.77.0 -> 0.78.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.29.1] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.13.3 -> 0.14.1, `LMSupply.Captioner` 0.76.0 -> 0.77.0, `LMSupply.Core` 0.76.0 -> 0.77.0, `LMSupply.Embedder` 0.76.0 -> 0.77.0, `LMSupply.Generator` 0.76.0 -> 0.77.0, `LMSupply.Ocr` 0.76.0 -> 0.77.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.29.0] - 2026-09-25

### Fixed
- **`FileFlux.Providers.LMSupply` loads a model with its defaults.** The default generator model was an ONNX Runtime
  GenAI id, which LMSupply loads only with the separate `LMSupply.Generator.Onnx` package registered — this package
  does not reference it, so `AddLMSupplyDocumentAnalysis()` and `new LMSupplyOptions()` failed on load with
  `NotSupportedException`. The default is now `"default"`, LMSupply's hardware-aware selection (a GGUF model). The
  CLI's `LMSUPPLY_MODEL` default follows.
- **The LMSupply service answers instead of continuing the prompt.** Every call went through the raw completion path,
  which hands an instruct model the bare prompt; it continued the text and ran to the token limit. Calls now go
  through the model's chat template as a user turn, with thinking off so a reasoning model does not spend the budget
  before answering.
- **FluxImprover's per-call options reach the analysis service.** The adapter that lets FluxImprover (summaries,
  keywords, contextual text) use an `IDocumentAnalysisService` dropped `CompletionOptions`: every call ran under the
  service's default token limit and temperature, without its system prompt, so a summary sized for 512 tokens was cut
  off under a smaller default and reported as truncated. `MaxTokens` and `Temperature` now arrive as
  `GenerationSettings`, and the system prompt precedes the prompt.

### Changed
- **Breaking**: `LMSupplyOptions.GeneratorModel` and `AddLMSupplyDocumentAnalysis(modelId)` default to `"default"`
  instead of `microsoft/Phi-4-mini-instruct-onnx`. To keep an ONNX model, pass its id and add
  `LMSupply.Generator.Onnx` with `OnnxGeneratorBackend.Register()` at startup.
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.75.0 -> 0.76.0, `LMSupply.Core` 0.75.0 -> 0.76.0, `LMSupply.Embedder` 0.75.0 -> 0.76.0, `LMSupply.Generator` 0.75.0 -> 0.76.0, `LMSupply.Ocr` 0.75.0 -> 0.76.0 — re-consumption of already-consumed iyulab packages. No source changes.
- Re-pinned sibling package(s) `FluxImprover` 0.13.2 -> 0.13.3 — re-consumption of already-consumed iyulab packages. No source changes.

### Dependencies
- Parser floors raised to the current releases: `Unpdf` 0.15.0 -> 0.21.0, `Undoc` 0.8.0 -> 0.12.0,
  `Unhwp` 0.11.0 -> 0.12.0. A consumer following FileFlux no longer resolves months-old parsers.

## [0.28.2] - 2026-09-24

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.13.1 -> 0.13.2, `LMSupply.Captioner` 0.74.0 -> 0.75.0, `LMSupply.Core` 0.74.0 -> 0.75.0, `LMSupply.Embedder` 0.74.0 -> 0.75.0, `LMSupply.Generator` 0.74.0 -> 0.75.0, `LMSupply.Ocr` 0.74.0 -> 0.75.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.28.1] - 2026-09-24

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.13.0 -> 0.13.1, `LMSupply.Captioner` 0.73.0 -> 0.74.0, `LMSupply.Core` 0.73.0 -> 0.74.0, `LMSupply.Embedder` 0.73.0 -> 0.74.0, `LMSupply.Generator` 0.73.0 -> 0.74.0, `LMSupply.Ocr` 0.73.0 -> 0.74.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.28.0] - 2026-09-23

### Changed
- **`LMSupplyGeneratorService.GenerateAsync` throws `GenerationTruncatedException` when the local model stopped at
  `MaxTokens`**, like the OpenAI-compatible service has since 0.26.0. Before, a rewrite cut off mid-text came back as if
  it were whole and a refiner could adopt it. **Breaking** for callers of the LMSupply provider that relied on getting
  the partial text: catch the exception, or raise `GenerationSettings.MaxTokens`. The other calls of the service
  (analysis, summaries, keywords) are unchanged.
- Re-pinned sibling package(s) `FluxImprover` 0.12.20 -> 0.13.0 — re-consumption of already-consumed iyulab packages. No source changes.

### Dependencies
- `LMSupply.*` 0.72.1 -> 0.73.0.

## [0.27.1] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.9.0 -> 0.9.1, `FluxImprover` 0.12.19 -> 0.12.20 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.27.0] - 2026-09-23

### Changed
- **`GenerationTruncatedException` derives from `Flux.Abstractions.TextCompletionTruncatedException`** (Flux.Abstractions
  0.26.0), the exception services on the shared completion port throw when the model stopped at the output token limit.
  One `catch (TextCompletionTruncatedException)` now covers both; `MaxTokens` is inherited. Existing `catch
  (GenerationTruncatedException)` code keeps working.

### Fixed
- **LLM refinement also refuses a truncation reported by the shared completion port.** `LlmRefiner` recognised only its
  own `GenerationTruncatedException`; a service built on `ITextCompletionService` that reported truncation with the
  port's exception was skipped with a generic warning instead of the truncation note. It now matches the base type.

### Dependencies
- `Flux.Abstractions` 0.25.0 -> 0.26.0.

## [0.26.1] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.18 -> 0.12.19, `LMSupply.Captioner` 0.72.0 -> 0.72.1, `LMSupply.Core` 0.72.0 -> 0.72.1, `LMSupply.Embedder` 0.72.0 -> 0.72.1, `LMSupply.Generator` 0.72.0 -> 0.72.1, `LMSupply.Ocr` 0.72.0 -> 0.72.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.26.0] - 2026-09-23

### Fixed
- **LLM refinement no longer replaces a document with a cut-off copy of it.** Each pass rewrites the whole text, and
  with `LlmRefineOptions.MaxTokens` unset the OpenAI-compatible service asked for 1000 output tokens, so any document
  past roughly 4 KB came back truncated — and a truncated rewrite, being shorter, passed the "noise removed" /
  "duplicates merged" checks and was adopted. A truncated response is now never adopted, the output budget is sized
  from the text, and a pass that was not applied is reported in `LlmRefinementInfo.Warnings` (previously declared and
  never filled) and logged at Warning (was Debug).
- **`LlmRefiner` reads `DocumentAnalysisServiceInfo.MaxContextLength`.** A pass whose prompt and output budget exceed
  the declared context is not sent (0 = not declared, not checked). The property had no reader before.

### Added
- **`GenerationTruncatedException`** — thrown by `IDocumentAnalysisService.GenerateAsync(prompt, GenerationSettings, ct)`
  when the model stopped at the output token limit. The OpenAI-compatible service throws it (`finish_reason = "length"`);
  the LMSupply service cannot observe the completion reason yet and returns the text as generated. An outside
  implementation that can observe the reason should throw it too.

### Changed
- **Breaking**: `LlmRefineOptions.MaxTokens` unset (null or 0) now means a budget sized from the text being refined
  (half its character count plus 256), not the service's default. Set it explicitly to keep a fixed limit.
- **Breaking**: `OpenAICompatibleDocumentAnalysisService.GenerateAsync` throws `GenerationTruncatedException` instead of
  returning a cut-off answer. `LlmRefiner` handles it; a direct caller that relied on partial text must catch it.

## [0.25.1] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.17 -> 0.12.18, `LMSupply.Captioner` 0.71.0 -> 0.72.0, `LMSupply.Core` 0.71.0 -> 0.72.0, `LMSupply.Embedder` 0.71.0 -> 0.72.0, `LMSupply.Generator` 0.71.0 -> 0.72.0, `LMSupply.Ocr` 0.71.0 -> 0.72.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.25.0] - 2026-09-22

### Added
- **`IDocumentAnalysisService.GenerateAsync(prompt, GenerationSettings, ct)`** — a default-implemented overload that
  carries the caller's sampling settings (`GenerationSettings(Temperature, MaxTokens)`, null = the service's default).
  The two shipped implementations honour it; an outside implementation keeps compiling and, until it overrides the
  overload, ignores the settings (the default forwards to the two-argument method).

### Changed
- **`LlmRefineOptions.MaxTokens` is `int?` (null = the service's default; 0 still means the same) and
  `ParsingOptions.Temperature` is `double`** — the two option types now spell the same two settings the same way.
  Assignments compile unchanged.

### Removed
- **Eight public options that another member already drives, or that nothing drives.** Each was declared with a
  default and read by nothing; the member that actually does the job is named here and in the survivor's XML doc:
  - `ChunkingOptions.DeduplicateOverlaps` — overlap de-duplication is part of `RefiningOptions.TextRefinementPreset`.
  - `ChunkingOptions.RecognizeKoreanSectionMarkers` — section markers follow `ChunkingOptions.LanguageCode`.
  - `ParsingOptions.LlmModel` — the model is the registered `IDocumentAnalysisService`'s.
  - `RefineOptions.ProcessImages` (also dropped from the `Minimal`/`Full` presets) — `RefiningOptions.ProcessImagesToText`.
  - `RefiningOptions.UseAIForDescriptions` — duplicate of `RefiningOptions.ProcessImagesToText`.
  - `RefiningOptions.UseAIForOCRCorrection` — `LlmRefineOptions.CorrectOcrErrors`.
  - `DocumentParsingOptions.DocumentTypeHint` / `Language` — the parser always infers both (`Metadata` reports them).
  An assignment to one of these no longer compiles; delete it or move the value to the member named above.
- **Three option types no library method ever received, and the enum only one of them used.** Fourteen more
  roster entries were properties of types that reach nothing: `LateChunkingOptions` (`ILateChunkingProvider` takes
  `ChunkingOptions`, whose `OverlapSize`/`PreserveSectionHeaders`/`Respect*Boundaries` are the live twins),
  `HierarchicalEnrichmentOptions` (the enrichment ordering helper takes only the chunks; parents-first is unconditional)
  and `EmbeddingOptions` (`IEmbeddingService` takes `EmbeddingPurpose`; model and dimensions are the loaded model's
  and `LMSupplyOptions.EmbeddingModel`), plus `PoolingStrategy`. Constructing one of these no longer compiles; there
  is nothing to move the values to.
- **Twenty-one more options that nothing anywhere read — the rest of the 0.25.0 audit.** Each was declared with a
  default and a promise, and no code in this repository, in its CLI, or in any sibling package acted on it. An
  assignment no longer compiles; there is nothing to move the value to unless named here:
  - `ChunkingOptions.MaxHeadingLevel`, `SeparateDocumentHeader`, `MaxHeaderParagraphs`, `MaxHeaderParagraphLength`
    (no header-separation or heading-level chunking exists; `MarkdownConversionOptions.MaxHeadingLevel` is a
    different, live setting) and `StrategyOptions` (`CustomProperties` is the one extension bag).
  - `ExtractOptions.ExtractTables`, `DetectBlockTypes`, `PreserveCoordinates`, `MinTableConfidence`, `CustomOptions` —
    no reader fills `RawContent.Tables`/`Blocks`; tables arrive as Markdown in the text. `TextOnly`/`Full` now differ
    only in `ExtractImages`.
  - `GraphBuildOptions.IncludeReferenceEdges` (also dropped from `Minimal`/`Full`) — the graph builder has sequential,
    hierarchical and shared-entity edges and no reference edge.
  - `LlmRefineOptions.VerboseLogging` — the `ILogger` level is the gate.
  - `MetadataEnrichmentOptions.EnableAdaptiveSampling` — `ExtractionStrategy`/`MaxTokens` are the sampling knobs.
  - `ParsingOptions.Extra`, `DocumentParsingOptions.CustomSettings`, `ImageToTextOptions.CustomOptions` — extension
    bags with no reader.
  - `DocumentParsingOptions.StructuringLevel` and the `StructuringLevel` enum — the parser has one prompt.
  - `RefineOptions.LlmModel`, `MaxLlmTokens` — `DocumentRefiner` calls no LLM; the LLM refinement pass is
    `LlmRefineOptions`.
  - `DocumentCacheOptions.MinHitRatio` — no hit ratio is computed.
  - `LMSupplyOptions.AutoSelectMultilingualModel` with `GetEmbeddingModelForLanguage` and the `MultilingualEmbeddingModel`
    constant — the per-document language switch was never called, so the CLI, which set it to `true`, always
    embedded with `EmbeddingModel`. That is also the right behaviour: one index is one vector space. Set
    `EmbeddingModel = "multilingual"` for non-English corpora.

### Fixed
- **`LlmRefineOptions.DocumentType`, `TargetLanguage` and `CustomInstructions` now reach every refinement prompt** of the
  library's own refiner — one rule each (document type description, output language, extra instructions). The
  `ForPdf`/`ForOcr` presets, which set `DocumentType`, therefore change the prompt for the first time. The FluxIndex
  `ILlmRefiner` implementation already honoured all three; the two implementations of the contract now agree.
- **`LlmRefineOptions.Temperature`/`MaxTokens` and `ParsingOptions.Temperature`/`MaxTokens` now reach the model.**
  They were declared with defaults and read by nothing: every refinement and structuring call used the service's
  literals (temperature 0.7, 1000 tokens for the OpenAI-compatible service, `LMSupplyOptions.MaxGenerationTokens` for
  LMSupply). Now the refiner passes them on every call and `DocumentProcessor` copies the parsing pair into
  `DocumentParsingOptions.Temperature`/`MaxTokens` (new members) for the structuring call. **Effective behaviour
  change**: with the options' declared defaults (0.3) those calls are now more deterministic than before; set
  `Temperature = 0.7` to keep the old sampling. `MaxTokens` 0/null still means the service's default.

- **Six public options that a hard-coded literal stood in for now do what they say.** Of the 58 options the
  reachability roster listed as read by nothing, 12 had the feature implemented with a literal in the option's
  place; these six are wired (defaults reproduce the previous behaviour):
  - `ExtractOptions.ExtractImages` / `MaxImageSize` — applied by **every** reader (PDF, DOCX/XLSX, PPTX, HWP)
    through one `ImageExtractionPolicy`: off drops images and image hints; an image above the limit is dropped
    and named in `RawContent.Warnings`.
  - `DocumentParsingOptions.ExtractMetadata` — false yields empty parse metadata (counts, title, language).
  - `ImageToTextOptions.ExtractMetadata` — false leaves the OCR/caption result's `Metadata` empty (both providers).
  - `MetadataEnrichmentOptions.MaxTokens` — bounds the content sampled into the enrichment prompt (~4 chars/token);
    null keeps the strategy default.
  - `LlmRefineOptions.PreserveFormatting` — a formatting rule in the noise, OCR and restructuring prompts (the OCR
    prompt's fixed "preserve intentional formatting" line is now this rule; the other two gained it).
  The roster now carries a verdict for each of the remaining 26 (23 with no implementation, 3 literals still to wire).

## [0.24.1] - 2026-09-22

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.16 -> 0.12.17 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.24.0] - 2026-09-22

### Changed
- **Breaking: `LMSupplyOptions.MaxSequenceLength` is `int?` and defaults to `null` ("the model decides").** It used to
  default to 512 and pass that as an explicit value, so a model declaring a longer length (nomic-embed-text-v1.5: 8192)
  was silently truncated to 512 on every embedding; with `null`, LMSupply 0.71.0 uses the model's own declaration, then
  its catalog entry, then 512. Assignments compile unchanged; code that reads the property as a non-nullable value
  handles `null`. Vectors embedded from inputs longer than 512 tokens under the old default differ from those embedded now —
  LMSupply's `IEmbeddingModel.VectorSpaceRevision` tells a store when re-embedding is due.
- Re-pinned `LMSupply.Captioner`, `LMSupply.Core`, `LMSupply.Embedder`, `LMSupply.Generator`, `LMSupply.Ocr` 0.70.0 -> 0.71.0
  (the release whose `null` sequence-length default the change above relies on).

## [0.23.20] - 2026-09-21

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.15 -> 0.12.16, `LMSupply.Captioner` 0.69.0 -> 0.70.0, `LMSupply.Core` 0.69.0 -> 0.70.0, `LMSupply.Embedder` 0.69.0 -> 0.70.0, `LMSupply.Generator` 0.69.0 -> 0.70.0, `LMSupply.Ocr` 0.69.0 -> 0.70.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.19] - 2026-09-21

### Changed
- The FluxCurator chunking path no longer sets `ChunkOptions.IncludeMetadata`, which FluxCurator 0.9.0 removed. The option gated
  nothing — chunk metadata is always produced — so chunking output is unchanged.
- Re-pinned sibling package(s) `FluxCurator` 0.8.3 -> 0.9.0, `FluxImprover` 0.12.14 -> 0.12.15, `LMSupply.Captioner` 0.68.3 -> 0.69.0, `LMSupply.Core` 0.68.3 -> 0.69.0, `LMSupply.Embedder` 0.68.3 -> 0.69.0, `LMSupply.Generator` 0.68.3 -> 0.69.0, `LMSupply.Ocr` 0.68.3 -> 0.69.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.18] - 2026-09-19

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.13 -> 0.12.14, `LMSupply.Captioner` 0.68.2 -> 0.68.3, `LMSupply.Core` 0.68.2 -> 0.68.3, `LMSupply.Embedder` 0.68.2 -> 0.68.3, `LMSupply.Generator` 0.68.2 -> 0.68.3, `LMSupply.Ocr` 0.68.2 -> 0.68.3 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.17] - 2026-09-18

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.11 -> 0.12.13, `LMSupply.Captioner` 0.68.0 -> 0.68.2, `LMSupply.Core` 0.68.0 -> 0.68.2, `LMSupply.Embedder` 0.68.0 -> 0.68.2, `LMSupply.Generator` 0.68.0 -> 0.68.2, `LMSupply.Ocr` 0.68.0 -> 0.68.2 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.16] - 2026-09-17

### Changed
- Re-pinned sibling package(s) `FluxCurator` 0.8.2 -> 0.8.3, `FluxImprover` 0.12.10 -> 0.12.11, `LMSupply.Captioner` 0.67.0 -> 0.68.0, `LMSupply.Core` 0.67.0 -> 0.68.0, `LMSupply.Embedder` 0.67.0 -> 0.68.0, `LMSupply.Generator` 0.67.0 -> 0.68.0, `LMSupply.Ocr` 0.67.0 -> 0.68.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.15] - 2026-09-17

### Changed
- Microsoft.Extensions.* / Microsoft.Data.Sqlite / EF Core pins raised to 10.0.12 (September 2026 .NET servicing).

## [0.23.14] - 2026-09-17

### Fixed
- `LMSupplyOptions.UseGpuAcceleration = true` now asks LMSupply for `ExecutionProvider.Auto` instead of pinning `DirectML` (in `LMSupplyEmbedderService`, `LMSupplyGeneratorService` and the CLI's `LMSupplyCompletionService`). LMSupply 0.67.0 dropped the DirectML provider — ONNX Runtime 1.25+ does not ship it — and refuses an explicit request; on a Windows machine without CUDA the old pin was already landing on CPU after a failed download on every session. `Auto` picks CUDA / CoreML / CPU for ONNX sessions and Vulkan for llama-server on AMD/Intel GPUs.

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.66.1 -> 0.67.0, `LMSupply.Core` 0.66.1 -> 0.67.0, `LMSupply.Embedder` 0.66.1 -> 0.67.0, `LMSupply.Generator` 0.66.1 -> 0.67.0, `LMSupply.Ocr` 0.66.1 -> 0.67.0.

## [0.23.13] - 2026-09-16

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.9 -> 0.12.10 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.12] - 2026-09-16

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.8 -> 0.12.9, `LMSupply.Captioner` 0.66.0 -> 0.66.1, `LMSupply.Core` 0.66.0 -> 0.66.1, `LMSupply.Embedder` 0.66.0 -> 0.66.1, `LMSupply.Generator` 0.66.0 -> 0.66.1, `LMSupply.Ocr` 0.66.0 -> 0.66.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.11] - 2026-09-16

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.65.1 -> 0.66.0, `LMSupply.Core` 0.65.1 -> 0.66.0, `LMSupply.Embedder` 0.65.1 -> 0.66.0, `LMSupply.Generator` 0.65.1 -> 0.66.0, `LMSupply.Ocr` 0.65.1 -> 0.66.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.10] - 2026-09-15

### Changed
- Raised `Unhwp` 0.5.1 -> 0.11.0 (HWP/HWPX reader native library; six minor releases behind the published package). No FileFlux source changes.

## [0.23.9] - 2026-09-15

### Changed
- Re-pinned sibling package(s) `Flux.Abstractions` 0.24.0 -> 0.25.0, `FluxCurator` 0.8.1 -> 0.8.2, `FluxImprover` 0.12.7 -> 0.12.8 — re-consumption of already-consumed iyulab packages. No source changes.
- Raised `Microsoft.Extensions.*` package references to 10.0.12 (latest servicing release). `FluxCurator` 0.8.2 declares `Microsoft.Extensions.DependencyInjection.Abstractions >= 10.0.11`, so the previous 10.0.8 references failed restore with a package-downgrade error.

## [0.23.8] - 2026-09-14

### Fixed
- `AddFileFlux` no longer calls `AddMemoryCache(o => o.SizeLimit = 100)`. `MemoryCacheOptions` configuration accumulates regardless of registration order, so the limit applied to the host's shared `IMemoryCache`, and every other component in the same container that stored an entry without a `Size` threw `InvalidOperationException: Cache entry must specify a value for Size when SizeLimit is set`. Nothing `AddFileFlux` registers resolves `IMemoryCache`, so the call had no effect inside FileFlux.

### Changed
- `AddFileFlux` registers no `IMemoryCache`. A host that resolved one without calling `AddMemoryCache()` itself must now register it; the shared cache and its size policy belong to the host.

## [0.23.7] - 2026-09-14

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.6 -> 0.12.7 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.6] - 2026-09-13

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.65.0 -> 0.65.1, `LMSupply.Core` 0.65.0 -> 0.65.1, `LMSupply.Embedder` 0.65.0 -> 0.65.1, `LMSupply.Generator` 0.65.0 -> 0.65.1, `LMSupply.Ocr` 0.65.0 -> 0.65.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.5] - 2026-09-13

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.5 -> 0.12.6 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.4] - 2026-09-12

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.4 -> 0.12.5, `LMSupply.Captioner` 0.64.0 -> 0.65.0, `LMSupply.Core` 0.64.0 -> 0.65.0, `LMSupply.Embedder` 0.64.0 -> 0.65.0, `LMSupply.Generator` 0.64.0 -> 0.65.0, `LMSupply.Ocr` 0.64.0 -> 0.65.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.3] - 2026-09-12

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.3 -> 0.12.4, `LMSupply.Captioner` 0.63.0 -> 0.64.0, `LMSupply.Core` 0.63.0 -> 0.64.0, `LMSupply.Embedder` 0.63.0 -> 0.64.0, `LMSupply.Generator` 0.63.0 -> 0.64.0, `LMSupply.Ocr` 0.63.0 -> 0.64.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.2] - 2026-09-11

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.2 -> 0.12.3, `LMSupply.Captioner` 0.62.0 -> 0.63.0, `LMSupply.Core` 0.62.0 -> 0.63.0, `LMSupply.Embedder` 0.62.0 -> 0.63.0, `LMSupply.Generator` 0.62.0 -> 0.63.0, `LMSupply.Ocr` 0.62.0 -> 0.63.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.1] - 2026-09-10

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.1 -> 0.12.2, `LMSupply.Captioner` 0.61.0 -> 0.62.0, `LMSupply.Core` 0.61.0 -> 0.62.0, `LMSupply.Embedder` 0.61.0 -> 0.62.0, `LMSupply.Generator` 0.61.0 -> 0.62.0, `LMSupply.Ocr` 0.61.0 -> 0.62.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.23.0] - 2026-09-10

### Added
- `EncryptedDocumentException` — thrown when a document cannot be extracted because it is
  password-protected. It carries `IsPermanent`, which is what a caller needs to stop retrying: the
  input cannot succeed on a later attempt, since no retry supplies a password.
- `CompoundFileEncryption.IsEncryptedDocument` — recognizes an encrypted Office document from the
  streams its compound-file container holds, before any parse is attempted.

### Fixed
- **A password-protected `.xlsx` no longer reports itself as a damaged workbook.** An encrypted
  OOXML document is, on disk, an OLE2 compound file holding `EncryptionInfo`/`EncryptedPackage`
  rather than the `Workbook`/`Book` streams the legacy reader looks for. Routing it there followed
  correctly from the magic bytes, but the reader then failed with `Neither stream 'Workbook' nor
  'Book' was found in file` — which reads as data corruption. The file is not corrupt; it opens with
  its password. Reported from a production upload where two files failed this way and were each
  retried three times, because nothing in the failure said it was permanent. Encryption is now
  detected from the container's directory before dispatch, and reported as
  `EncryptedDocumentException`.

  > Detection walks the compound-file directory rather than scanning the file for those names, so a
  > workbook whose cell data happens to contain them is not mislabelled.

- **A legacy `.xls` protected the old way is reported the same way.** Those carry a BIFF `FILEPASS`
  record rather than an `EncryptedPackage` stream, so the container probe cannot see them —
  `ExcelDataReader`'s `InvalidPasswordException` is where it becomes knowable, and it now maps to
  `EncryptedDocumentException` instead of a generic read failure. Same condition, same answer.
- **The same applies to `.docx` and `.pptx`.** Those readers have no legacy counterpart, so a
  compound file was always reported as a container mismatch — accurate for a misdeclared legacy
  document, wrong for an encrypted one, and the two have different remedies. Only one of them is a
  mistake somebody made. A genuinely misdeclared file still reports the mismatch it always did.


## [0.22.14] - 2026-09-10

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.12.0 -> 0.12.1, `LMSupply.Captioner` 0.60.0 -> 0.61.0, `LMSupply.Core` 0.60.0 -> 0.61.0, `LMSupply.Embedder` 0.60.0 -> 0.61.0, `LMSupply.Generator` 0.60.0 -> 0.61.0, `LMSupply.Ocr` 0.60.0 -> 0.61.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.13] - 2026-09-09

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.8 -> 0.12.0, `LMSupply.Captioner` 0.59.1 -> 0.60.0, `LMSupply.Core` 0.59.1 -> 0.60.0, `LMSupply.Embedder` 0.59.1 -> 0.60.0, `LMSupply.Generator` 0.59.1 -> 0.60.0, `LMSupply.Ocr` 0.59.1 -> 0.60.0 — re-consumption of already-consumed iyulab packages. No source changes.
- Bumped `Microsoft.SourceLink.GitHub` 10.0.103 -> 10.0.112: its `Microsoft.Build.Tasks.Git` dependency 10.0.102..10.0.110 is flagged by CVE-2026-62900 (GHSA-23fw-v26w-5fgq, moderate; NuGet audit NU1902 fails the build under `TreatWarningsAsErrors`). Build-time only (`PrivateAssets=All`); no runtime surface change.

## [0.22.12] - 2026-09-09

### Fixed
- `AddFileFlux` no longer shadows a consumer's own FluxImprover registration. It registered
  `FluxImproverServices` unconditionally with a factory that returned null when FileFlux had no
  `IDocumentAnalysisService`; because it used `Add`, that null-returning descriptor won over the one
  FluxImprover's `AddFluxImprover`/`AddFluxImproverWithLMSupply` had placed earlier, and every
  FluxImprover facade in the same container (contextual enrichment, summarization, …) failed with
  "No service for type FluxImproverServices". The descriptor is now `TryAdd`, and when FileFlux has
  no analysis service of its own it builds `FluxImproverServices` from FluxImprover's
  `ITextGenerationService` if one is registered — so `AddFileFlux` and `AddFluxImprover` compose in
  either order. Behaviour with neither service is unchanged (no improver).

## [0.22.11] - 2026-09-09

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.7 -> 0.11.8, `LMSupply.Captioner` 0.59.0 -> 0.59.1, `LMSupply.Core` 0.59.0 -> 0.59.1, `LMSupply.Embedder` 0.59.0 -> 0.59.1, `LMSupply.Generator` 0.59.0 -> 0.59.1, `LMSupply.Ocr` 0.59.0 -> 0.59.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.10] - 2026-09-08

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.6 -> 0.11.7, `LMSupply.Captioner` 0.58.0 -> 0.59.0, `LMSupply.Core` 0.58.0 -> 0.59.0, `LMSupply.Embedder` 0.58.0 -> 0.59.0, `LMSupply.Generator` 0.58.0 -> 0.59.0, `LMSupply.Ocr` 0.58.0 -> 0.59.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.9] - 2026-09-08

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.5 -> 0.11.6, `LMSupply.Captioner` 0.57.0 -> 0.58.0, `LMSupply.Core` 0.57.0 -> 0.58.0, `LMSupply.Embedder` 0.57.0 -> 0.58.0, `LMSupply.Generator` 0.57.0 -> 0.58.0, `LMSupply.Ocr` 0.57.0 -> 0.58.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.8] - 2026-09-07

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.4 -> 0.11.5, `LMSupply.Captioner` 0.55.4 -> 0.57.0, `LMSupply.Core` 0.55.4 -> 0.57.0, `LMSupply.Embedder` 0.55.4 -> 0.57.0, `LMSupply.Generator` 0.55.4 -> 0.57.0, `LMSupply.Ocr` 0.55.4 -> 0.57.0 — re-consumption of already-consumed iyulab packages. No source changes.
- Updated third-party pins: `Markdig` 1.2.0 -> 1.3.2, `OpenAI` 2.10.0 -> 2.12.0 (2.12.x because Microsoft.Extensions.AI.OpenAI 10.9.0 caps OpenAI below 2.13.0). No source changes.

## [0.22.7] - 2026-09-07

### Changed
- Re-pinned sibling package(s) `LMSupply.Captioner` 0.55.0 -> 0.55.4, `LMSupply.Core` 0.55.0 -> 0.55.4, `LMSupply.Embedder` 0.55.0 -> 0.55.4, `LMSupply.Generator` 0.55.0 -> 0.55.4, `LMSupply.Ocr` 0.55.0 -> 0.55.4 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.6] - 2026-09-06

### Changed
- Re-pinned sibling package(s) `FluxImprover` 0.11.2 -> 0.11.4 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.22.5] - 2026-09-05

### Fixed
- Re-pinned `LMSupply.Core`/`.Embedder`/`.Generator`/`.Captioner`/`.Ocr` from `0.54.0` to `0.55.0`
  — `0.54.0` was never actually published to nuget.org for these packages (their published history
  jumps `0.45.0` -> `0.55.0`), so `0.22.4`'s restore failed with NU1603 escalated to error and no
  nupkg for `0.22.4` was ever produced.

## [0.22.4] - 2026-09-04

### Changed
- Re-pinned `LMSupply.Core`/`.Embedder`/`.Generator`/`.Captioner`/`.Ocr` from `0.42.10` to `0.54.0`
  — patch re-consumption of already-consumed sibling packages (cold-GPU-kernel-hang protection
  propagated to all ONNX-backed lm-supply modules). No source changes.

## [0.22.3] - 2026-09-04

### Fixed
- `LanguageDetector` always returned `("unknown", 0.0)` for every input, silently. NTextCat ships
  its `Core14.profile.xml` language profile as a legacy NuGet `content/` file (pre-PackageReference
  convention), which SDK-style projects never copy to the output directory - so the profile never
  actually loaded, and the failure was swallowed with no exception, log, or warning. FileFlux now
  embeds its own copy of the profile as a resource, and logs a warning via `Trace.TraceWarning` if
  no profile can be found from any source. Also fixed the CLI README's "build from source" path
  (`src/FileFlux.CLI` -> `cli/FileFlux.CLI`).

## [0.22.2] - 2026-09-01

### Changed
- Re-pinned `FluxImprover` from `0.11.1` to `0.11.2` — patch re-consumption of an already-consumed
  sibling package. No source changes.

## [0.22.1] - 2026-09-01

### Changed
- Re-pinned `LMSupply.*` (`Core`/`Embedder`/`Generator`/`Captioner`/`Ocr`) from `0.42.2` to
  `0.42.10` — patch/minor re-consumption of an already-consumed sibling package, not a new
  dependency. No source changes.

## [0.22.0] - 2026-08-29

### Removed
- **`LMSupplyImageToTextService`** (main `FileFlux` package) — a combined OCR+captioning
  `IImageToTextService` implementation that was never wired into any `AddFileFlux...()` DI
  extension, so it was unreachable by consumers except through direct instantiation. The same
  capability is available, DI-wireable, via `FileFlux.Providers.LMSupply`'s
  `AddLMSupplyOcr()`/`AddLMSupplyCaptioner()`. Removing the unreachable duplicate also drops the
  main package's direct `LMSupply.Ocr`/`LMSupply.Captioner` dependencies, shrinking its surface
  toward the package's "thin core" direction. Consumers using the removed class directly should
  migrate to `FileFlux.Providers.LMSupply`.

## [0.21.0] - 2026-08-28

### Added
- **`PdfDocumentReader` now extracts embedded raster images into `RawContent.Images`**, matching the
  existing docx/pptx/hwp readers' parity. Previously PDFs never populated `Images` at all — the
  underlying Unpdf resource inventory (`GetResourceIds`/`GetResourceData`) was permanently off with
  no opt-in until Unpdf 0.15.0 added `ParseOptions.ExtractResources`. Inline images
  (content-stream `BI`/`ID`/`EI` operators with no resource-dictionary entry) and full-page
  rasterizations of scanned documents are out of scope — the resource inventory does not surface
  either.
- `MultiModalPdfDocumentReader`'s image-captioning pipeline (`IImageToTextService`) now actually
  receives images — it already called the resource APIs, but without the same opt-in they always
  returned an empty inventory, so the pipeline had never processed a real image regardless of
  configuration.

### Changed
- Bumped `Unpdf` 0.14.0 → 0.15.0 (adds the `ParseOptions.ExtractResources` opt-in above, plus a
  `/FlateDecode`-filtered image XObject fix on the native side).

## [0.20.2] - 2026-08-24

### Changed
- Bumped `FluxImprover` 0.11.0 → 0.11.1 (dependency freshness, no known breaking changes consumed).

## [0.20.1] - 2026-08-24

### Changed
- **PDF empty-document classification now uses Unpdf 0.14.0's per-page `PageStats.SuppressedTextRuns`**
  instead of relying solely on the whole-document `ExtractionQuality.SuppressedTextRuns` total to infer
  `text_runs_suppressed`. The document-level total is still read and still reported (unchanged
  behavior for the `suppressed_text_runs` hint), but classification during the empty-document path now
  checks each page's own count first, alongside the existing `OcrTextSuppressed` check — falling back
  to the document total only when no single page reported it.
- Bumped `Unpdf` 0.13.0 → 0.14.0, `FluxCurator` 0.8.0 → 0.8.1, `FluxImprover` 0.9.1 → 0.11.0,
  `LMSupply.*` 0.42.1 → 0.42.2 (dependency freshness, no known breaking changes consumed).

## [0.20.0] - 2026-08-24

### Added
- **New package `FileFlux.Providers.LMSupply`.** Local LMSupply-based adapters for
  `IDocumentAnalysisService`/`IEmbeddingService`/`IImageToTextService` (document analysis, embedding,
  OCR, and image captioning) — previously these existed only inside `FileFlux.CLI` (a `dotnet tool`
  executable, not a reusable library reference), so a FileFlux library consumer wanting local-model
  document analysis had to reimplement the same adapter code. This mirrors the
  `FluxIndex.Providers.LMSupply` package's convention: `AddLMSupplyDocumentAnalysis()`,
  `AddLMSupplyEmbedding()`, `AddLMSupplyOcr()`, `AddLMSupplyCaptioner()` extension methods on
  `IServiceCollection`, plus a `LMSupplyServiceFactory` for lazy/cached multi-service access with
  download-progress reporting. `FileFlux.CLI` itself now consumes this package instead of carrying
  its own copy — no behavior change for CLI users.

## [0.19.1] - 2026-08-23

### Changed
- `LMSupply.Core`/`.Embedder`/`.Generator`/`.Captioner`/`.Ocr` dependencies raised `0.34.17` →
  `0.42.1` (dependency-freshness gate, no FileFlux API surface change).

## [0.19.0] - 2026-08-22

### Added
- **`suppressed_text_runs` diagnostic for the PDF reader.** Some PDFs use a font whose
  character codes the decoder cannot resolve; emitting the raw bytes would produce
  mojibake, so Unpdf discards the run instead — previously that loss was invisible,
  reported as a plain successful (possibly empty) extraction. `Hints["suppressed_text_runs"]`
  now carries the discarded-run count and `RawContent.Status` becomes
  `ProcessingStatus.Partial`. When every run in the document was discarded, the
  empty-document classification returns `extraction_failure_reason=text_runs_suppressed`
  instead of `no_text_layer` — this case is not a scanned document and does not need OCR,
  which the `no_text_layer` wording would incorrectly imply. `ReadAsync` (stage 0) carries
  the same signal in `DocumentProps`.

### Changed
- `Unpdf` dependency raised `0.11.0` → `0.13.0`. Also fixes: a batch-rendered document with
  images previously emitted only an HTML comment placeholder instead of a real image link
  (0.12.1); the streaming renderer now honors `table_fallback` for merged-cell tables,
  matching the batch renderer instead of silently losing the merge structure (0.12.1); a
  link/image destination containing a space now round-trips as valid CommonMark instead of
  being read as literal brackets and parentheses by downstream consumers (0.12.2).

## [0.18.0] - 2026-08-11

### Fixed
- **Spreadsheets with a merged-cell, multi-row header no longer collapse into a malformed table.**
  A workbook whose header spans two or more rows — one merged row of group labels above a row of
  column labels, a shape common in real reporting spreadsheets — used to come back with its group
  labels shifted to the far right of the row and a fabricated `#` cell injected into the first
  column, with no error or warning. Undoc 0.8.0 anchors merged cells to their start column instead.
  Content was never lost, only misplaced; a workbook with a flat (single-row) header was never
  affected. The column-label row still renders as the table's first data row rather than as the
  markdown header — Markdown cannot express a two-row header natively, and this flattening is
  unchanged, intentional behavior, not a defect.

### Added
- **`extraction_error_kind` diagnostic for the Excel, Word, and PowerPoint readers.** These readers
  delegate parsing to Undoc; a parse failure now carries the underlying `UndocErrorKind` (e.g.
  `ZipArchive`, `UnknownFormat`, `Encrypted`) as a `[extraction_error_kind=<value>]` token on the
  thrown exception's message, matching the channel the PDF reader already exposes for Unpdf. A
  consumer can distinguish a damaged file from an unsupported one without parsing prose.

### Changed
- `Undoc` dependency raised `0.5.2` → `0.8.0`. Also fixes a legacy binary Office file (`.doc`/`.xls`)
  being misreported as a corrupted ZIP archive (now correctly classified as an unsupported format),
  and a plain-text output path silently dropping cells beyond the declared column count.

## [0.17.1] - 2026-08-05

### Added
- **`container_mismatch` diagnostic when a Word or PowerPoint file is not what its extension says.**
  There is no reader for the legacy CFB formats (`.doc`, `.ppt`), so a file carrying one of those
  containers under a modern extension cannot be routed anywhere useful. It now says which container
  was actually found instead of failing with an error about the format it was assumed to be.

## [0.17.0] - 2026-08-05

### Fixed
- **Excel readers route on the container, not on the declared extension.** A workbook saved as
  legacy CFB (`D0CF11E0`) but named `.xlsx` — or the reverse — was handed to the reader for the
  name rather than for the bytes, and failed hard on a file the other reader would have read.
  Routing now inspects the container signature.

  The check lives inside the reader rather than in the factory: the factory receives only a name,
  and both of its call sites pass an extension, so a signature check placed there would have left
  a path that silently kept the old behavior.

## [0.16.2] - 2026-08-02

### Changed
- `Flux.Abstractions` re-pinned to `0.24.0`. The contract package now ships from its own
  repository with an independent version line; previously it was produced inside a package that
  consumes this one, which made the graph cyclic and kept this pin frozen several releases back.
  No API change — the types are identical to the pinned `0.13.14`.

## [0.16.0] - 2026-07-31

### Added
- **`pages_incomplete` diagnostic for PDFs that extract successfully but not entirely.**
  A damaged page tree does not fail the parse — the parser recovers what it can and returns a
  shorter document, so a page that never arrived was indistinguishable from a page that never
  existed and the surviving fraction was indexed as the whole. Unpdf 0.11.0 reports the shortfall,
  and the PDF reader now publishes it as `Hints["pages_incomplete"] = true` with
  `RawContent.Status = ProcessingStatus.Partial` and a warning. `Hints["declared_page_count"]`
  carries the count the document declares, for comparison against the extracted `page_count`.
  The flag is a boolean, never a loss count: one unresolved page-tree node can cost a single page
  or an entire subtree, so no number of lost pages is knowable — and one asserted here would be
  reported onward to users as fact. `ReadAsync` (stage 0) carries the same signal in
  `DocumentProps` with `ReadResult.Status = Partial`; that stage is the one that reports the page
  count, so it is where a short page set most easily passes for a whole document.

### Changed
- **Unpdf 0.10.0 → 0.11.0.** Text extraction no longer fails on documents whose text contains
  control bytes: control characters are removed from every text surface at the source instead of
  aborting the page. PDF string literals may legitimately contain them (`\000` is a valid octal
  escape), so this was an output-normalization gap, not invalid input. The release also stops
  promoting bullet and enumeration items to headings (bullet-glyph coverage widened, enclosed
  enumerators added), which changes chunk boundaries for documents that use them.
- **The every-page-failed message no longer asserts a cause it cannot support.** It used to file
  every such failure under `parse error` and append "If this is a scanned/image-only PDF … (OCR
  required)" regardless of the actual kind, pointing consumers at parser robustness and OCR when
  neither was involved. Scanned documents never reach that path anyway — a page with no text layer
  extracts as empty and is classified as `extraction_failure_reason=no_text_layer`. The message now
  reports the failure and leaves the cause to the `extraction_error_kind` token; when the kind is
  in the interop-boundary band (100+), it says the boundary raised it and that this is worth
  reporting upstream rather than treating as a defect in the file.

## [0.15.0] - 2026-07-30

### Added
- **`extraction_error_kind` diagnostic for PDF parse failures.** `extraction_failure_reason`
  already explains the non-exception outcomes (`no_text_layer` / `blank_page`); this is the missing
  half — it names *why the parse itself failed*, using the structured error classification
  Unpdf 0.10.0 exposes (`UnpdfException.Kind`: `PdfParse`, `UnknownFormat`, `Encrypted`,
  `Corrupted`, `Io`, `MissingObject`, …). It reaches consumers on two channels:
  - **Partial extraction** (some pages readable): `Hints["extraction_error_kind"]`, listing every
    distinct kind observed across the skipped pages (`PdfParse+MissingObject`).
  - **Total failure** (the reader throws): a `extraction_error_kind=<kind>` token inside
    `DocumentProcessingException.Message`. The throwing path has no `RawContent` to carry hints,
    and consumers persist only the message, so the kind travels as a producer-emitted `key=value`
    token rather than as prose to be pattern-matched.
  Per-page failures additionally record the kind in `ProcessingError.Details`, and a document
  whose whole-document extraction failed before the per-page retry now says so in a warning
  naming the kind — previously that kind was discarded without a trace.
- Values from a newer native build pass through as their number instead of collapsing to null,
  since Unpdf's ABI assigns new reasons new numbers and never reuses old ones.

### Fixed
- **Aggregate page-failure exception carried no usable classification.** When every page failed,
  the reader fabricated an `UnpdfException` from a message-only constructor — which assigns
  `Other`, erasing the classification for precisely the case that most needs it. The aggregate is
  now an internal signal carrying the kinds actually observed on the failed pages.
- Korean (and other non-ASCII) file paths in parse-error messages are no longer mangled: Unpdf
  0.10.0 fixes the error-message decoding on the managed side, and those messages are what
  FileFlux propagates to consumers. Unpdf pin 0.9.0 → 0.10.0.
- `PdfNoTextLayerClassificationTests` reference case probed a directory that does not exist and
  early-returned, so it passed without ever running; it now uses the committed real-world PDF.

### Changed
- Public-facing sources, tests and changelog entries no longer name the private consumer
  application that reported individual defects; the conditions are described in library terms.

## [0.14.0] - 2026-07-23

### Changed
- **PDF empty-document classification refined via Unpdf 0.9.0 page introspection**
  (`GetPageStats`): `Hints["extraction_failure_reason"]` now distinguishes
  `"no_text_layer"` (a page draws images without a readable text layer — scanned;
  searchable scans whose unreadable OCR layer was discarded count via
  `OcrTextSuppressed`) from `"blank_page"` (no text or image content at all).
  Introspection failure falls back to the 0.13.0 single-label behavior. The
  misleading `resource_count` hint is removed (always 0 on the FFI parse path,
  per upstream semantics documentation). Closes the FileFlux-side acceptance (AC4)
  of the unpdf introspection proposal; Unpdf pin 0.7.0 → 0.9.0.

## [0.13.0] - 2026-07-23

### Added
- **Legacy `.xls` (BIFF) reader**: `LegacyExcelDocumentReader` based on ExcelDataReader (MIT,
  read-only) — per-sheet markdown tables (same serialization contract as the CSV/xlsx readers),
  empty-sheet skip with warning, CP949 (EUC-KR) `FallbackEncoding` configured for codepage-less
  BIFF5/7 files (defensive convention-alignment with `CsvDocumentReader`; fixture teeth cover the
  BIFF8 Korean path, where strings are Unicode and the fallback is not exercised).
  `DocumentType.Excel` now advertises `[".xlsx", ".xls"]`; registered in both the `AddFileFlux()`
  DI set and the DI-less `DocumentReaderFactory` default set. Reported from consumer field data
  (current-business Korean `.xls` quotations failing with "No reader found").
- **PDF no-text-layer classification**: a PDF that parses but yields no text (image-only/scanned
  or blank) now returns empty content with `Hints["extraction_failure_reason"] = "no_text_layer"`
  and an explanatory warning instead of a silently-empty result. The all-pages-failed exception
  message now carries the first per-page parse error plus scanned-document guidance. Note: PDFs
  whose pages fail with genuine parse errors still throw (fail-loud) — non-throwing
  classification for that path needs unpdf page introspection (upstream proposal filed).

## [0.12.0] - 2026-07-22

### Added
- Structure-aware `CsvDocumentReader` (`.csv`/`.tsv`): header-aware markdown table serialization,
  UTF-8/BOM + CP949 (EUC-KR) fallback decoding; closed advertised-format drift (`.json` routing,
  Hwp default-factory registration) with `DocumentTypeReaderConsistencyTests` teeth (`5eefb64`).

## [0.11.0] - 2026-07-17

### Added
- Populate `HeadingPath`/`Section` on the `ProcessAsync` path + real `Auto` chunking strategy
  resolution (`1c10b02`).

## [0.10.15] - 2026-06-29

### Fixed
- **Captive dependency**: `AddFileFlux` registered `IDocumentParserFactory` and `IMarkdownConverter`
  as hardcoded Singletons even though they capture `IDocumentAnalysisService`, which consumers commonly
  register as Scoped (e.g. FluxIndex's `FluxIndexTextCompletionAdapter`). This captive dependency forced
  consumers to disable global scope validation (`ValidateScopes=false`), masking other captive bugs. Both are
  now registered with the method's shared `lifetime` parameter (default Scoped), so the graph validates under
  `ValidateScopes=true`. The Markdown normalizer remains Singleton (no DI captures).

### Changed
- Build: NU1903 (CVE-2025-6965 in transitive `SQLitePCLRaw.lib.e_sqlite3`, via the sample app's EFCore.Sqlite)
  moved to `WarningsNotAsErrors` (matches the FluxIndex convention) — keeps the warning visible while unblocking
  the build until a patched native package ships.
- Tests: tagged the file-based `DocumentReadersIntegrationTests` with `[Trait("Category", "Integration")]` so the
  `Category!=Integration` CI filter excludes it (it requires external test-data files).

## [0.10.14] - 2026-06-19

### Changed
- **Native reader dependency bump**: deliver accumulated extraction-quality
  improvements that were stranded behind stale NuGet pins.
  - `Undoc` 0.3.0 → 0.5.2: XLSX "Place in Cell" rich-value image extraction,
    DOCX VML legacy image extraction, bare CR/CRLF newline normalization,
    PPTX slide layout/master text inheritance, DOCX streaming for large files
  - `Unhwp` 0.3.2 → 0.5.1: tab/leader (`hp:tab`) rendering, floating image
    (stamp/signature) handling, `<hp:t>` whitespace-loss fix, stronger image
    extraction
  - `Unpdf` 0.6.4 → 0.7.0: WebAssembly target support
  - Now that native self-update is opt-in/off-by-default (NuGet-pinned binaries
    are what actually loads), keeping these pins current is structurally required.

## [0.10.0] - 2025-01-28

### Added
- **5-Stage Pipeline**: Extract → Rule-Refine → LLM-Refine → Chunk → Enrich
  - `ILlmRefiner`: Interface for LLM-based text refinement
  - `LlmRefiner`: Implementation using IDocumentAnalysisService
  - `LlmRefinedContent`: Output type for LLM refinement stage
  - `LlmRefineOptions`: Options for LLM refinement (temperature, instructions)
  - `ProcessorState.LlmRefined`: New state for LLM refinement
- **Undoc Integration**: High-performance Rust FFI for Office documents
  - `WordDocumentReader`: Migrated to Undoc for DOCX processing
  - `ExcelDocumentReader`: Migrated to Undoc for XLSX processing
  - `PowerPointDocumentReader`: Migrated to Undoc for PPTX processing
  - `MultiModalWordDocumentReader`: Migrated to Undoc
  - `MultiModalExcelDocumentReader`: Migrated to Undoc
  - `MultiModalPowerPointDocumentReader`: Migrated to Undoc
- **Unhwp Integration**: Native HWP document processing via NuGet
  - `HwpDocumentReader`: Migrated to Unhwp NuGet package
  - Supports both .hwp and .hwpx formats
- **Unpdf Integration**: High-performance Rust FFI for PDF documents
  - `PdfDocumentReader`: Migrated to Unpdf for PDF to Markdown conversion
  - `MultiModalPdfDocumentReader`: Migrated to Unpdf 0.1.5 for image extraction
  - Simplified implementation: ~300 lines vs ~2000 lines with PdfPig
  - Complete PdfPig removal - all PDF processing now uses Unpdf
- **DI Enhancements**:
  - `ILlmRefiner` registration in ServiceCollectionExtensions
  - `DocumentProcessorFactory` support for ILlmRefiner
  - `WithLlmRefiner()` method in DocumentProcessorFactoryBuilder

### Changed
- **Document Processing**: Undoc provides 2-5x faster Office document parsing
- **Memory Usage**: Lower memory footprint with Rust FFI implementation
- **Korean Text Handling**: Optimized processing via Undoc/Unhwp

### Removed
- **PdfPig**: Completely replaced by Unpdf for all PDF processing including image extraction
- **DocumentFormat.OpenXml**: Replaced by Undoc for all Office formats
- **Mammoth**: Replaced by Undoc for Word to Markdown conversion
- **ReverseMarkdown**: Replaced by Undoc's native Markdown output
- **DocxTableComplexityAnalyzer**: Removed (incompatible with Undoc architecture)
- **Native Interop folder**: Replaced by Unhwp NuGet package

### Fixed
- **PDF Header/Footer Filter**: Repetitive line pattern detection and removal
  - `PdfHeaderFooterFilter`: Detects lines appearing on multiple pages (configurable threshold)
  - `RefineOptions.FilterPdfHeaderFooter`: Opt-in feature for PDF noise reduction
  - `RefineOptions.PdfHeaderFooterThreshold`: Configurable ratio (default 0.5 = 50% of pages)
- **PPTX Slide Title Extraction**: Enhanced title detection in presentations
  - Improved title placeholder detection using shape type analysis
  - Better handling of slides without explicit title shapes
- **XLSX Markdown Table Output**: Enhanced spreadsheet to Markdown conversion
  - Proper column alignment detection and formatting
  - Improved cell content handling for complex data
- **Auto Chunking Strategy Selection**: Document structure-based strategy selection
  - `SelectChunkingStrategy()`: Analyzes document for headings and numbered sections
  - `AnalyzeDocumentStructure()`: Detects Markdown headings, numbered patterns
  - Documents with 5+ numbered sections use Paragraph strategy (prevents mid-step breaks)
  - Documents with 3+ Markdown headings use Hierarchical strategy
- **Document-Level Analysis in info.json**: Aggregated metadata from all chunks
  - `AggregateDocumentAnalysis()`: Collects keywords, topics, summary across chunks
  - `documentAnalysis` field in info.json with document-wide insights
- **Enhanced Image Processing**: Improved caption and placeholder handling
  - Fallback captions with image dimensions when AI unavailable
  - External image placeholder cleanup for embedded references
- **Numbered Section to Heading Conversion**: Automatic Markdown structure improvement
  - `ConvertNumberedSectionsToHeadings()`: Converts numbered markers to headings
  - Patterns: `1.` → H2, `3-1.` → H3, `4-2-3.` → H4, `①` → H3, `(1)` → H3
- **Metadata JSON Files**: Per-stage metadata output
  - `extract.json`: Extraction stage metadata (file info, timing)
  - `refine.json`: Refinement metrics (quality scores, structure info)
- **Enrichment Output Files**: Dedicated enrich/ folder output
  - Individual chunk enrichment JSONs
  - `index.json` with document-level analysis summary
- **CJK Text Detection**: Automatic detection and chunk size adjustment for Korean/Chinese/Japanese content
  - `GetCjkRatio()`: Calculates ratio of CJK characters in content
  - `GetCjkChunkSizeMultiplier()`: Calculates chunk size multiplier based on CJK ratio
  - Detects Hangul, CJK Unified Ideographs, Hiragana, Katakana
  - Adjusts chunk size proportionally to CJK content ratio (up to 85% reduction for pure CJK)
- **Model-Aware Chunking**: Automatic chunk size adjustment based on AI model context limits
  - Detects local model constraints (e.g., Phi-4-mini: 512 tokens)
  - Reduces chunk size from default 512 to model-appropriate size
  - Displays adjustment notice in CLI output

### Fixed
- **OGA Memory Leak**: Proper disposal of ONNX GenAI resources
  - `FluxImproverResult`: Wrapper with `IAsyncDisposable` for proper cleanup
  - Ensures GPU/memory resources are released after processing
- **BasicDocumentParser Hierarchical Section Truncation**: Fixed 98.7% content loss in HWP files
  - `FormatStructuredText()` now recursively processes `Children` sections
  - Added `FormatSectionsRecursively()` helper method
  - HWP output increased from 445 to 33,737 chars after fix
- **SemanticBoundaryDetector TopicChange Detection**: Fixed incorrect boundary type classification
  - Low similarity (< 0.5) now correctly returns `TopicChange` regardless of punctuation
  - Sentence/Paragraph distinction only applies when similarity ≥ 0.5

### Known Issues
- **LMSupply Integration Hang**: Process may hang when AI enrichment is enabled with local models
  - Workaround: Use `--no-ai` or `--no-enrich` flags
  - Issue occurs during model warmup or progress display interaction

## [0.9.0] - 2025-12-17

### Added
- **Stateful Document Processor**: 4-stage pipeline with explicit state management
  - `IDocumentProcessor`: Stage-by-stage execution with auto-dependency resolution
  - `StatefulDocumentProcessor`: Stateful implementation holding per-document state
  - `IDocumentProcessorFactory`: Factory pattern for creating processors
  - `ProcessorState`: State tracking (Created → Extracted → Refined → Chunked → Enriched)
  - `ProcessingResult`: Accumulated results across all stages
- **IDocumentRefiner (Stage 2)**: Content refinement and structure extraction
  - `IDocumentRefiner`: Interface for text cleaning, normalization, structure analysis
  - `DocumentRefiner`: Implementation with markdown conversion support
  - `RefinedContent`: Structured output with sections, metadata, quality scores
  - `StructuredElement`: Code blocks, tables, images with source locations
  - `RefineOptions`: Configuration for cleaning, markdown conversion, structure extraction
- **IDocumentEnricher (Stage 4)**: LLM-powered chunk enrichment
  - `IDocumentEnricher`: Interface for chunk enrichment and graph building
  - `DocumentEnricher`: FluxImprover integration for summaries, keywords, contextual text
  - `EnrichedDocumentChunk`: Chunks with LLM-generated metadata
  - `EnrichmentResult`: Enrichment output with stats and optional graph
  - `DocumentGraph`: Inter-chunk relationship graph with nodes and edges
  - `GraphBuildOptions`: Configuration for sequential, hierarchical, semantic edges
- **Pipeline Tests**: Comprehensive test suite for new pipeline components
  - `StatefulDocumentProcessorTests`: Full pipeline execution tests
  - `DocumentRefinerTests`: Refinement and structure extraction tests
  - `DocumentEnricherTests`: Enrichment and graph building tests

### Changed
- `DocumentProcessorFactory`: Updated to inject `IDocumentRefiner` and `IDocumentEnricher`
- `ServiceCollectionExtensions`: Registered new interfaces with DI container
- Test count increased from 302 to 343 (41 new tests)

### Architecture
- **4-Stage Pipeline**: Extract → Refine → Chunk → Enrich
- **Delegation Pattern**: StatefulDocumentProcessor delegates to specialized interfaces
- **Factory Pattern**: Processors created via factory for proper dependency injection
- **Idempotent Stages**: Each stage checks and skips if already completed

## [0.8.7] - 2025-12-16

### Added
- **Refine Stage Pipeline Integration**: 5단계 파이프라인 완성
  - Extract → Parse → **Refine** → Chunk → Enhance
  - `ChunkingOptions.RefiningOptions`: 기본 활성화 (Markdown 변환 포함)
  - `RefiningOptions.ConvertToMarkdown`: 기본값 `true` (RAG 품질 향상)
  - `RefiningOptions.ProcessImagesToText`: opt-in 방식 (비용 고려)
- **IMarkdownConverter Integration**: Refine 단계에서 Markdown 변환 자동 적용
- **IImageToTextService Integration**: 이미지 텍스트 추출 파이프라인 통합
- **Factory Methods**: `RefiningOptions.ForRAG`, `RefiningOptions.ForRAGWithImages`

### Changed
- `ChunkingOptions.RefiningOptions` 기본값: `null` → `new RefiningOptions()` (자동 활성화)
- `RefiningOptions.ConvertToMarkdown` 기본값: `false` → `true` (RAG 최적화)
- `FluxDocumentProcessor` 생성자: `IMarkdownConverter?`, `IImageToTextService?` 선택적 의존성 추가

## [0.8.6] - 2025-12-16

### Added
- **IMarkdownConverter Interface**: RAG 청킹 품질 향상을 위한 Markdown 변환 기능
  - `IMarkdownConverter`: 구조화된 Markdown 변환 인터페이스
  - `MarkdownConverter`: 휴리스틱 기반 변환 구현체
  - `MarkdownConversionOptions`: 변환 옵션 설정
  - `MarkdownConversionResult`: 변환 결과 및 통계
- **헤딩 감지 및 변환**
  - 기존 Markdown 헤딩 보존 (`#`, `##`, `###`)
  - ALL CAPS 텍스트 → 헤딩 변환
  - 번호 섹션 → 헤딩 변환
  - 헤딩 레벨 제약 옵션 (MinHeadingLevel, MaxHeadingLevel)
- **리스트 변환**
  - Unicode 글머리 기호 변환 (`•`, `●`, `○`, `■` → `-`)
  - 대체 형식 변환 (`1)`, `a)`, `(1)` → 표준 Markdown)
- **테이블 처리**: 헤더 구분선 자동 추가
- **이미지 플레이스홀더 변환**: 표준 Markdown 이미지 형식
- **공백 정규화**: Windows/Unix 줄바꿈 호환
- **선택적 LLM 향상**: `IDocumentAnalysisService` DI를 통한 LLM 통합 지원

### Changed
- MultiModal readers에서 디버그용 Console.WriteLine 제거

## [0.8.0] - 2025-12-15

### Added
- **LMSupply Integration**: Complete Locally running AI processing capabilities without external API dependencies
  - `LMSupplyEmbedderService`: Local embedding generation using LMSupply.Embedder
  - `LMSupplyGeneratorService`: Local text generation using LMSupply.Generator
  - `LMSupplyCaptionerService`: Local image captioning using LMSupply.Captioner
  - `LMSupplyOcrService`: Local OCR text extraction using LMSupply.Ocr
- **LMSupplyServiceFactory**: Thread-safe factory for lazy initialization of LMSupply services
- **LMSupplyOptions**: Centralized configuration for all LMSupply services
  - GPU acceleration support (DirectML, CUDA, CoreML)
  - Configurable model selection
  - Warmup and caching options
- **New DI Extension Methods**:
  - `AddFileFluxWithLMSupply()`: Register all LMSupply services
  - `AddLMSupplyEmbedder()`: Register embedding service only
  - `AddLMSupplyGenerator()`: Register text generation service only
  - `AddLMSupplyCaptioner()`: Register image captioning service only
  - `AddLMSupplyOcr()`: Register OCR service only

### Changed
- **Architecture Refactoring**: Cleaner separation between Core and main package
  - FileFlux.Core: Pure document extraction (zero AI dependencies)
  - FileFlux: LMSupply integrated RAG pipeline
- **Dependency Management**: Debug/Release conditional references
  - Debug: Project references to local `../lm-supply` source
  - Release: NuGet package references for distribution

### Removed
- **LocalEmbedder Dependency**: Replaced with LMSupply ecosystem
  - Archived package replaced with actively maintained LMSupply modules

## [0.7.3] - 2025-12-13

### Added
- **PDF Table Confidence Scoring**: New algorithm evaluates table extraction quality (0.0-1.0)
  - Considers column consistency, content density, and column count reasonableness
  - Tables below threshold (0.5) automatically fall back to plain text
- **StructuralHints for Tables**: New hints exposed for consumer applications
  - `TablesDetected`: Total number of tables found in document
  - `LowConfidenceTables`: Count of tables using plain text fallback
  - `MinTableConfidence`: Lowest confidence score among all tables
- **Known Limitations Section**: Added to README documenting PDF processing constraints

### Fixed
- **PDF Table Extraction Quality**: Major improvements to table detection and formatting
  - Adaptive column detection using character-width-based bucket sizing
  - Column merging to prevent over-fragmentation from whitespace
  - Empty cell handling with deduplication and normalization
  - Maximum column limit (10) prevents false positives
- **Garbled Table Output**: Low-confidence tables now render as clean plain text instead of malformed markdown

### Changed
- **PdfDocumentReader**: Enhanced table extraction with confidence-based fallback mechanism

## [0.7.0] - 2025-12-10

### Added
- **Base64 Image Extraction**: HtmlDocumentReader now extracts embedded base64 images
  - Replaces base64 data in text with placeholder: `![alt](embedded:img_000)`
  - Stores binary image data in `RawContent.Images` collection
  - Dramatically reduces text output size (4.4MB → ~50KB for documents with embedded images)
  - Improves RAG embedding quality by removing non-semantic base64 noise
- **ImageInfo Extended**: Enhanced image metadata model
  - `MimeType`: Image MIME type (e.g., "image/png", "image/jpeg")
  - `Data`: Optional binary data for embedded images
  - `SourceUrl`: External URL or "embedded:{id}" reference
  - `OriginalSize`: Original base64 data size in bytes
- **RawContent.Images**: New property to access extracted images immediately after extraction
- **Structural Hints**: `embedded_image_count` and `embedded_images_extracted` hints added

### Changed
- **HtmlDocumentReader**: ProcessImage method now detects and extracts base64 images
- External image URLs are preserved as-is with metadata in Images collection

## [0.6.2] - 2025-12-08

### Added
- **TextSanitizer Utility**: New utility class for text sanitization in FileFlux.Core
  - `RemoveNullBytes()` - Removes null bytes (0x00) from text
  - `Sanitize()` - Comprehensive text sanitization with optional control character removal
  - `ContainsNullBytes()` - Check for null byte presence
  - `IsValidUtf8()` - Validate UTF-8 compatibility

### Fixed
- **UTF-8 Null Byte Issue**: PDF and DOCX text extraction now removes null bytes
  - Prevents PostgreSQL and other database UTF-8 encoding errors
  - Handles embedded binary objects, form field data, and legacy encoding artifacts
  - Applied in PdfDocumentReader.NormalizeText() and WordDocumentReader.CleanupMarkdown()

## [0.5.0] - 2025-12-01

### Added
- **FileFlux.Core Package**: Standalone document extraction with zero AI dependencies
  - All 12 document readers (PDF, DOCX, XLSX, PPTX, MD, TXT, JSON, CSV, HTML, MultiModal variants)
  - Core interfaces (IDocumentReader, IDocumentParser, IChunkingStrategy)
  - AI service interfaces (IDocumentAnalysisService, IImageToTextService)
- **ChunkPropsKeys Enhancement**: Standardized property keys with typed accessors
  - `DocumentTopic`, `DocumentKeywords`, `QualityRelevanceScore`, `QualityCompleteness`
  - `ContentType`, `StructuralRole` for content classification
  - Helper methods: `TryGetValue<T>()`, `GetValueOrDefault<T>()`
- **DocumentChunk Typed Accessors**: `EnrichedSummary`, `EnrichedKeywords`, `EnrichedContextualText`, `HasEnrichment`
- **ChunkMetadataEnricher**: Generic metadata enricher (renamed from Context7MetadataEnricher)
- **DocumentContext**: Separate domain class for document-level context
- **Google Gemini AI Support**: Fourth AI provider alongside OpenAI, Anthropic, and local embedder
- **FluxCurator v0.4.0 Integration**: TextRefiner with presets (Light, Standard, ForKorean, ForWebContent, ForPdfContent)

### Changed
- **Architecture**: Split into FileFlux.Core (extraction) and FileFlux (full RAG pipeline)
- **RefiningOptions**: Added `TextRefinementPreset` for FluxCurator integration
- **DocumentProcessor**: Delegated text refinement to FluxCurator TextRefiner

### Removed
- Legacy string literals for Props keys (replaced with ChunkPropsKeys constants)
- Duplicate refinement logic (now handled by FluxCurator)

### Fixed
- Props vs CustomProperties confusion in enrichment counting
- Inconsistent property key naming across codebase

## [0.4.8] - 2025-11-29

### Added
- **ILanguageProfile Enhancement**: Extended multilingual text segmentation support
  - WritingDirection enum (LeftToRight, RightToLeft, TopToBottom)
  - NumberFormat struct with presets (Standard, European, SpaceSeparated, NoGrouping)
  - QuotationMarks struct with language-specific conventions
  - CategorizedAbbreviations with Prepositive/Postpositive/General types
  - ScriptCode property (ISO 15924: Latn, Hang, Hans, Arab, Deva, Cyrl, Jpan)
- **11 Language Profiles**: Complete language support with extended properties
  - English, Korean, Chinese, Japanese, Spanish, French, German, Portuguese, Russian, Hindi
  - Arabic (RTL writing direction support)
- **DefaultLanguageProfileProvider**: Unicode script-based language auto-detection

### Improved
- Sentence boundary detection with language-aware abbreviation handling
- RTL text processing support for Arabic language

## [0.4.0] - 2025-11-23

### Added
- **IEnrichedChunk Interface**: Standardized interface for RAG system integration with structural metadata
- **LanguageDetector Service**: Automatic language detection using NTextCat library
  - Supports 30+ languages with confidence scoring
  - Document-level and chunk-level detection
  - Auto-detection integrated into chunking pipeline
- **ContextDependencyAnalyzer**: Calculates context dependency scores (0-1) for chunks
  - Pronoun analysis (it, this, that, they, etc.)
  - Reference detection (above, below, previous, following, etc.)
  - Conjunction analysis for cross-chunk dependencies
- **ChunkingHelper**: Common utilities for all chunking strategies
  - HeadingPath resolution from document sections
  - Page number tracking with PageRanges
  - Unified chunk enrichment across strategies
- **PageRanges Support**: Dictionary mapping page numbers to character positions in PDF documents
- **SourceMetadataInfo**: Rich source metadata including title, page count, word count, language
- **SourceLocation**: Precise location tracking with HeadingPath, page numbers, character positions

### Changed
- **DocumentChunk**: Added ContextDependency, SourceInfo, and Location properties
- **DocumentContent**: Added PageRanges and Sections for structural metadata
- **SemanticChunkingStrategy**: Integrated ChunkingHelper.EnrichChunk for consistent metadata
- Upgraded to .NET 10.0 target framework

### Improved
- All chunking strategies now provide consistent structural metadata
- Better RAG integration with IEnrichedChunk standardization
- Enhanced test coverage with 329 passing tests

## [0.3.18] - 2025-11-20

### Changed
- Updated package references to remove version numbers for central package management
- Updated System.CommandLine to version 2.0.0
- Refactored command argument handling in CLI

## [0.3.17] - 2025-11-15

### Added
- Comprehensive quality analysis features
- IDocumentAnalysisService integration guide
- Q&A benchmark generation for RAG testing

### Improved
- Documentation organization and clarity

## [0.3.16] - 2025-11-10

### Added
- ZIP archive processing with automatic extraction
- Security validation (path traversal, zip bomb detection)
- Configurable resource limits for archive processing

### Security
- Path traversal protection
- Compression ratio validation
- Safe extraction with automatic cleanup

## [0.3.15] - 2025-11-05

### Added
- Metadata enrichment with AI-powered extraction
- MetadataSchema support (General, Academic, Technical, Legal, Medical)
- Caching and fallback for metadata enrichment

## [0.3.14] - 2025-11-01

### Added
- HierarchicalChunkingStrategy for nested document structures
- PageLevelChunkingStrategy for page-based processing

### Improved
- Chunking strategy selection in Auto mode

## [0.3.13] - 2025-10-25

### Added
- HTML document reader with structure preservation
- CSV document reader with header support

### Fixed
- Memory optimization in large document processing

## [0.3.12] - 2025-10-20

### Added
- IImageToTextService interface for multimodal processing
- Vision API support in CLI

### Improved
- PDF image extraction quality

## [0.3.11] - 2025-10-15

### Added
- IDocumentAnalysisService interface for AI integration
- Mock implementations for testing

### Changed
- Removed direct AI provider dependencies
- Interface-based design for consumer flexibility

## [0.3.10] - 2025-10-10

### Added
- MemoryOptimizedIntelligentStrategy for large documents
- Streaming processing with ProcessStreamAsync

### Improved
- Memory efficiency in document processing
- Progress reporting for long operations

## [0.3.0] - 2025-10-01

### Added
- IntelligentChunkingStrategy with AI-powered boundary detection
- SmartChunkingStrategy for legal/medical/academic documents
- SemanticChunkingStrategy for general documents

### Changed
- Unified project structure (merged Core, Domain, Infrastructure)
- Simplified API with single entry point

## [0.2.0] - 2025-09-15

### Added
- PowerPoint (.pptx) document reader
- Excel (.xlsx) document reader
- JSON document reader
- Auto strategy for automatic chunking selection

### Improved
- Document structure preservation
- Metadata extraction accuracy

## [0.1.0] - 2025-09-01

### Added
- Initial release
- PDF document reader
- Word (.docx) document reader
- Markdown document reader
- Text document reader
- Basic chunking strategies (FixedSize, Paragraph)
- Dependency injection support with AddFileFlux()

[0.5.0]: https://github.com/iyulab/FileFlux/compare/v0.4.8...v0.5.0
[0.4.8]: https://github.com/iyulab/FileFlux/compare/v0.4.0...v0.4.8
[0.4.0]: https://github.com/iyulab/FileFlux/compare/v0.3.18...v0.4.0
[0.3.18]: https://github.com/iyulab/FileFlux/compare/v0.3.17...v0.3.18
[0.3.17]: https://github.com/iyulab/FileFlux/compare/v0.3.16...v0.3.17
[0.3.16]: https://github.com/iyulab/FileFlux/compare/v0.3.15...v0.3.16
[0.3.15]: https://github.com/iyulab/FileFlux/compare/v0.3.14...v0.3.15
[0.3.14]: https://github.com/iyulab/FileFlux/compare/v0.3.13...v0.3.14
[0.3.13]: https://github.com/iyulab/FileFlux/compare/v0.3.12...v0.3.13
[0.3.12]: https://github.com/iyulab/FileFlux/compare/v0.3.11...v0.3.12
[0.3.11]: https://github.com/iyulab/FileFlux/compare/v0.3.10...v0.3.11
[0.3.10]: https://github.com/iyulab/FileFlux/compare/v0.3.0...v0.3.10
[0.3.0]: https://github.com/iyulab/FileFlux/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/iyulab/FileFlux/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/iyulab/FileFlux/releases/tag/v0.1.0
