# Benchmarks

The programs behind the numbers in [docs/QUALITY-BENCHMARKS.md](../docs/QUALITY-BENCHMARKS.md). They measure the published packages;
the version stands at the top of each file. Needs the .NET 10 SDK or later and Python 3.10. Run everything from this folder.

## Which chunking finds the answer — on your documents

```bash
dotnet run ChunkingBench.cs -- --docs my-documents --questions my-questions.tsv
```

`my-questions.tsv` has one question per line, its cells separated by tabs: the document (a path below `--docs`, any format FileFlux
reads), the question, and the sentence that answers it, copied from the document. More than one sentence: one cell each. Thirty
questions show a large difference; the interval in the table says when they do not.

The documents, the questions and the search (BM25 over words) stay the same; only the strategy and the size change. A question counts
as found when every answer sentence is whole inside a retrieved chunk, and chunks are retrieved up to a budget of characters, not a
number of chunks, since a fixed number favours large ones. `--strategies Auto,Token` and `--sizes 256,512` narrow the run.

The public set of the results page:

```bash
python fetch_chunking_eval.py data/chunking-eval
dotnet run ChunkingBench.cs -- --docs data/chunking-eval/docs --questions data/chunking-eval/questions.tsv
```

## PDF conversion — olmOCR-Bench

1. From [`allenai/olmOCR-bench`](https://huggingface.co/datasets/allenai/olmOCR-bench) (revision `54a96a6fb6`) put `bench_data/pdfs` and
   the `.jsonl` files into `data/olmocr`, without `arxiv_math`, `old_scans_math` and their files: those checks compare LaTeX, which a
   text layer does not carry.
2. Write one Markdown file per page, for FileFlux and for its PDF reader alone:

   ```bash
   dotnet run OlmOcrBench.cs -- --pdfs data/olmocr/pdfs --out data/olmocr/fileflux
   dotnet run UnpdfOlmOcr.cs -- --pdfs data/olmocr/pdfs --out data/olmocr/unpdf
   ```

3. Score with the benchmark's own grader: check out [`allenai/olmocr`](https://github.com/allenai/olmocr) at `f7cfe4c`, install
   `rapidfuzz fuzzysearch tqdm beautifulsoup4 lxml numpy pypdf pillow playwright`, put the checkout on `PYTHONPATH`, and

   ```bash
   python run_olmocr_grader.py --dir data/olmocr --candidate fileflux
   python run_olmocr_grader.py --dir data/olmocr --candidate unpdf
   ```
