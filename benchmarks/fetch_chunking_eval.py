"""Downloads the documents and questions of chunking_evaluation (github.com/brandonstarxel/chunking_evaluation, MIT) and writes
them the way ChunkingBench.cs reads them:

    python fetch_chunking_eval.py data/chunking-eval
    -> data/chunking-eval/docs/*.md, data/chunking-eval/questions.tsv (document, question, evidence, more evidence, ...)
"""
import csv
import io
import json
import pathlib
import re
import sys
import urllib.request

BASE = ("https://raw.githubusercontent.com/brandonstarxel/chunking_evaluation/main/"
        "chunking_evaluation/evaluation_framework/general_evaluation_data/")


def get(path):
    with urllib.request.urlopen(BASE + path) as response:
        return response.read().decode("utf-8")


out = pathlib.Path(sys.argv[1])
(out / "docs").mkdir(parents=True, exist_ok=True)
rows = list(csv.DictReader(io.StringIO(get("questions_df.csv"))))
for corpus in sorted({row["corpus_id"] for row in rows}):
    (out / "docs" / f"{corpus}.md").write_text(get(f"corpora/{corpus}.md"), encoding="utf-8", newline="\n")

flat = lambda text: re.sub(r"\s+", " ", text).strip()
with open(out / "questions.tsv", "w", encoding="utf-8", newline="\n") as file:
    for row in rows:
        evidence = [flat(reference["content"]) for reference in json.loads(row["references"])]
        file.write("\t".join([row["corpus_id"] + ".md", flat(row["question"]), *evidence]) + "\n")
print(f"{len(rows)} questions")
