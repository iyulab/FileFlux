# Quality Benchmarks

Which public benchmarks measure FileFlux's own responsibility — turning a document into faithful Markdown (text, reading
order, headings, tables) — and which formats no benchmark covers.

## Native PDF text: olmOCR-Bench and READoc

Both ship real PDFs, so they exercise the native text-layer path rather than OCR.

| Benchmark | Data | Metric |
|---|---|---|
| [olmOCR-Bench](https://huggingface.co/datasets/allenai/olmOCR-bench) ([paper](https://arxiv.org/abs/2502.18443), ODC-BY) | 1,403 single-page PDFs, 7,010 pass/fail checks, English | pass rate on text presence/absence, reading order, table-neighbour and math checks |
| [READoc](https://huggingface.co/datasets/lazyc/READoc) ([paper](https://arxiv.org/abs/2409.05137), MIT) | 3,576 multi-page PDFs (arXiv, GitHub, Zenodo; 27 languages in the Zenodo part) | edit distance per element (text, headings), table TEDS, reading order |

## Tables with merged cells: OmniDocBench tables

[OmniDocBench](https://github.com/opendatalab/OmniDocBench) (CVPR 2025) scores tables with TEDS / TEDS-S and marks merged
cells (`with_span`). Its pages are images, so it measures the OCR path; the subset that matters here is its tables with
`with_span = true`. Its data is for research use only, and its whole-page scores are near saturation at the top of its
leaderboard.

## Where no established benchmark exists

DOCX, PPTX, XLSX, HWP/HWPX and HTML conversion, chunking quality on its own, and Korean document parsing: the only
comparisons we found are vendor-run. These stay measured by this repository's extraction goldens, and chunking by a comparison
that keeps the documents, the questions and the search and changes only the cutting ([below](#chunking-is-the-answer-in-the-chunks-a-search-returns)).

Checked again in 2026-10 for Korean and HWP/HWPX:

| Candidate | Verdict | Why |
|---|---|---|
| [opendataloader-bench](https://github.com/opendataloader-project/opendataloader-bench) (Apache-2.0 code, MIT data from DP-Bench, 200 PDFs) | Not adopted for now | All 200 documents are English; reading order and tables are already covered by olmOCR-Bench, READoc and OmniDocBench. Its heading metric (MHS) is the one new axis. |
| Korean RAG and document sets on Hugging Face (RAG answering, key-field extraction, synthetic OCR images) | Not adopted | None annotates parsed structure or text; they measure answering, field extraction or OCR training. |
| AI-Hub Korean document datasets | Not adopted | Access needs identity verification and approval, and redistribution is forbidden — public tooling cannot fetch them. |
| HWP/HWPX with ground truth | None exists | |

The direction for Korean and HWP/HWPX is a measure that needs no hand-made gold: public documents released under the
Korea Open Government License type 1 often ship the same text as HWPX and PDF, so parsing both and comparing the
extracted text (character-level similarity, with tables compared cell by cell) shows what one reader loses that the other
keeps.

## Results

[benchmarks/](../benchmarks/README.md) has the programs and the commands.

### PDF: olmOCR-Bench

The five sets without mathematics (845 pages, 3,634 checks), scored by the benchmark's own grader, December 2026. No OCR and no vision
service was configured. «Reader alone» is the Markdown of Unpdf 0.60.0, the parser FileFlux uses, so the difference is what FileFlux's
refining adds or loses. «Main» is the main branch after 0.75.0.

| Set | Checks | FileFlux 0.74.0 | FileFlux main | Reader alone |
|---|---|---|---|---|
| Multi-column pages (reading order) | 884 | 69.2% | 69.8% | 69.8% |
| Tables | 1,022 | 59.7% | 59.7% | 59.6% |
| Headers and footers (must be absent) | 760 | 47.6% | 47.8% | 47.6% |
| Long pages of small type | 442 | 41.9% | 41.9% | 41.9% |
| Old scans | 526 | 13.3% | 13.3% | 13.3% |
| All | 3,634 | 50.6% | 50.8% | 50.7% |

- FileFlux's refining is neutral on this test: the result is the reader's. In 0.74.0 it lost five checks, all because a list marker
  such as `(C)` was replaced with a bullet; the main branch keeps the marker.
- The old scans have no text layer. They pass only checks for something being absent; reading them takes an OCR or vision service.
- FileFlux keeps running headers, footers and page numbers of a single page: it removes them when they repeat over the pages of a
  document, and each test file is one page.
- The grader's headline average also counts a check that each page gave any output at all. It is left out here: a scanned page passes
  it with an image reference and no text.

### Chunking: is the answer in the chunks a search returns?

The documents and questions of [chunking_evaluation](https://github.com/brandonstarxel/chunking_evaluation): five English corpora (a
speech, encyclopedia articles, financial tables, chat logs, medical papers) and 472 questions. The search is BM25 over words. A
question is found when all of its evidence is whole inside chunks of at most 8,000 characters together. Brackets are 95% intervals
over the questions.

| Strategy | `MaxChunkSize` | FileFlux 0.74.0 | FileFlux main |
|---|---|---|---|
| `Auto` | 256 | 64.0% (60.0 – 68.4) | 77.5% (73.5 – 81.4) |
| `Auto` | 512 | 63.6% (59.3 – 67.6) | 83.5% (79.9 – 86.7) |
| `Auto` | 1024 (default) | 57.4% (52.8 – 61.9) | 76.7% (72.7 – 80.5) |
| `Sentence` | 512 | 62.1% (57.4 – 66.3) | 82.8% (79.4 – 86.0) |
| `Paragraph` | 512 | 63.8% (59.3 – 67.8) | 83.5% (79.9 – 86.7) |
| `Hierarchical` | 512 | 62.1% (57.4 – 66.3) | 82.8% (79.4 – 86.0) |
| `Token` | 512 | 83.1% (79.4 – 86.2) | 87.9% (84.7 – 90.9) |

- 0.74.0 let every strategy but `Token` return chunks far over `MaxChunkSize` where a text has few sentence ends: up to 41,631
  characters at 512 tokens. The main branch splits them.
- 0.74.0 also lost words of the Markdown files themselves (a species name `P. falciparum` became `16. falciparum`, `<unk>` and the text
  between two amounts in dollars were dropped), so 29 questions had no evidence to find.
- 512 tokens did best at this budget: with room for about two chunks of 1024, fewer answers fit.
- `Token` is ahead by about four points, which the intervals do not settle. These corpora are long running text with hardly any
  headings, so they show nothing of what `Hierarchical` is for, and a semantic search was not measured. Your own documents decide:
  `ChunkingBench.cs` runs on them.

READoc and the OmniDocBench tables are not yet measured.
