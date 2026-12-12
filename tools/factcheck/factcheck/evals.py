"""A benchmark of known citation errors and known-good citations.

Each case says: "verify this quote at this source and locator, and the answer must be <status>".  The cases come
from real errors found in the battle ledgers (a figure credited to the wrong author, a section off by two, an
invented quote) plus matching good citations.  Running them tells you whether the corpus and the tool still catch
the errors we already know about, and gives a number (cases caught / cases runnable) to track as the corpus grows.

Cases whose source is not in this PC's corpus are skipped, never failed, so the same file works on any machine.
"""
from __future__ import annotations

import json
from dataclasses import dataclass
from pathlib import Path

from .corpus import Corpus
from .search import verify_quote

DEFAULT_CASES = Path(__file__).resolve().parent.parent / "evals" / "known_errors.json"


@dataclass
class CaseResult:
    case_id: str
    outcome: str  # pass | fail | skipped
    expected: str
    actual: str
    message: str
    note: str = ""


def load_cases(path: Path | None = None) -> list[dict]:
    p = Path(path) if path else DEFAULT_CASES
    data = json.loads(p.read_text(encoding="utf-8"))
    if not isinstance(data, list):
        raise ValueError("cases file must hold a JSON list")
    return data


def run_case(corpus: Corpus, case: dict) -> CaseResult:
    cid = str(case.get("id", "?"))
    expected = str(case["expect"])
    source = str(case["source"])
    needs = [source] + [str(x) for x in case.get("needs", [])]
    missing = [s for s in needs if s not in corpus.sources or not corpus.sources[s].has_text]
    if missing:
        return CaseResult(cid, "skipped", expected, "-", "source not in this corpus: " + ", ".join(missing),
                          case.get("note", ""))
    v = verify_quote(corpus, source, str(case["locator"]), str(case["quote"]))
    ok = v.status == expected
    where = case.get("expect_in_message")
    if ok and where and str(where).lower() not in v.message.lower():
        ok = False
    return CaseResult(cid, "pass" if ok else "fail", expected, v.status, v.message, case.get("note", ""))


def run_all(corpus: Corpus, cases: list[dict]) -> list[CaseResult]:
    return [run_case(corpus, c) for c in cases]


def render(results: list[CaseResult]) -> str:
    lines = []
    for r in results:
        mark = {"pass": "PASS", "fail": "FAIL", "skipped": "skip"}[r.outcome]
        extra = "" if r.outcome == "pass" else f"  (expected {r.expected}, got {r.actual}: {r.message[:140]})"
        lines.append(f"{mark}  {r.case_id}{extra}")
    runnable = [r for r in results if r.outcome != "skipped"]
    passed = sum(1 for r in runnable if r.outcome == "pass")
    lines.append("")
    lines.append(f"{passed} of {len(runnable)} runnable cases behave as expected; "
                 f"{len(results) - len(runnable)} skipped (source not in this corpus).")
    return "\n".join(lines)
