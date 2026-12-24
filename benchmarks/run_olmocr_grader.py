"""Runs the olmOCR-Bench grader (allenai/olmocr, olmocr/bench/benchmark.py) on Windows.

The grader builds file names with os.path.relpath and matches them against the "/" paths of its jsonl files, so it only works
where the separator is "/". This wrapper makes relpath return "/" and then runs the grader unchanged:

    python run_olmocr_grader.py --dir <bench dir> --candidate <folder> [grader options]

Needs PYTHONPATH to include a checkout of allenai/olmocr and its bench dependencies (rapidfuzz, fuzzysearch, tqdm,
beautifulsoup4, lxml, numpy, pypdf, pillow, playwright - math checks are not run here, see README.md).
"""
import os
import runpy
import sys

_relpath = os.path.relpath
os.path.relpath = lambda *a, **k: _relpath(*a, **k).replace("\\", "/")

sys.argv[0] = "olmocr.bench.benchmark"
runpy.run_module("olmocr.bench.benchmark", run_name="__main__")
