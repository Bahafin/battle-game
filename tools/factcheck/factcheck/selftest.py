"""A mechanical accuracy measure for the quote verifier that nobody wrote by hand.

The 13-case benchmark in evals/ was written after looking at what the corpus holds, so it cannot measure accuracy.
This module builds its test cases from the corpus itself: it takes real passages, then damages the citation in
known ways, and checks that `verify_quote` notices.  Because the cases are generated mechanically from random
samples (seeded, so a run can be repeated) the author's expectations cannot shape the result.

Case types (each generated from a random window of 7 to 12 words that occurs exactly once in its source):
- correct        the window at its true locator              -> must be VERIFIED
- ellipsis       first and last words with "..." between      -> must be VERIFIED
- wrong-locator  the window cited at a distant section         -> must be WRONG-LOCATOR naming the true locator
- wrong-source   the window cited to another source            -> must be WRONG-SOURCE naming the true source
- invented-word  one inner content word replaced by a nonsense word -> must NOT be verified
- changed-number a number in the window changed                -> must NOT be verified

What it does not measure: paraphrase, translation differences, or whether a claim is true.
"""
from __future__ import annotations

import random
from dataclasses import dataclass, field

from .corpus import Corpus, locator_matches
from .search import verify_quote

TYPES = ("correct", "ellipsis", "wrong-locator", "wrong-source", "invented-word", "changed-number")
NONSENSE = "zephyrquill"


@dataclass
class Outcome:
    kind: str
    source: str
    locator: str
    passed: bool
    detail: str = ""

    @property
    def abstained(self) -> bool:
        """The verifier said UNCHECKED (for example the cited section is next to a chapter the typing lost): it did not
        give a wrong answer, it declined to answer, which is safe and is counted apart from a real miss."""
        return not self.passed and self.detail == "unchecked"


@dataclass
class Report:
    outcomes: list[Outcome] = field(default_factory=list)

    def rate(self, kind: str) -> tuple[int, int]:
        sel = [o for o in self.outcomes if o.kind == kind]
        return sum(1 for o in sel if o.passed), len(sel)

    def missed(self, kind: str) -> int:
        return sum(1 for o in self.outcomes if o.kind == kind and not o.passed and not o.abstained)

    def abstained(self, kind: str) -> int:
        return sum(1 for o in self.outcomes if o.kind == kind and o.abstained)


def _eligible(corpus: Corpus, only: list[str] | None):
    out = []
    for sid, src in corpus.sources.items():
        if only and sid not in only:
            continue
        if not src.has_text or src.granularity == "whole":
            continue
        idx = src.index()
        segs = [(i, s.locator) for i, s in enumerate(idx.segments)
                if s.locator not in ("0", "front") and not s.locator.endswith(".0")]
        if len(segs) >= 6:
            out.append((sid, src, idx, segs))
    return out


def _window(idx, seg_i: int, rng: random.Random, want_digit: bool = False):
    lo = idx.seg_starts[seg_i]
    hi = idx.seg_starts[seg_i + 1] if seg_i + 1 < len(idx.seg_starts) else len(idx.words)
    if hi - lo < 16:
        return None
    for _ in range(12):
        n = rng.randint(7, 12)
        start = rng.randint(lo, hi - n)
        words = idx.words[start:start + n]
        if want_digit and not any(w.isdigit() for w in words):
            continue
        if len(idx.find_exact(words)) == 1:
            return start, words
    return None


def _distant(segs, here_i: int, here_loc: str, rng: random.Random):
    """A section at least five places away that is neither inside nor above the true one."""
    pool = [(i, loc) for i, loc in segs if abs(i - here_i) >= 5
            and not locator_matches(loc, here_loc) and not locator_matches(here_loc, loc)]
    return rng.choice(pool) if pool else None


def run(corpus: Corpus, per_type: int = 20, seed: int = 1, only: list[str] | None = None) -> Report:
    rng = random.Random(seed)
    elig = _eligible(corpus, only)
    rep = Report()
    if not elig:
        return rep
    guard = 0
    counts = {k: 0 for k in TYPES}
    while min(counts.values()) < per_type and guard < per_type * 60:
        guard += 1
        kind = min(counts, key=counts.get)
        sid, src, idx, segs = rng.choice(elig)
        seg_i, loc = rng.choice(segs)
        got = _window(idx, seg_i, rng, want_digit=(kind == "changed-number"))
        if not got:
            continue
        start, words = got
        quote = " ".join(words)
        true_loc = idx.segments[idx.segment_of(start)].locator
        if kind == "correct":
            v = verify_quote(corpus, sid, true_loc, quote)
            rep.outcomes.append(Outcome(kind, sid, true_loc, v.status == "verified", v.status))
        elif kind == "ellipsis":
            q = " ".join(words[:3]) + " ... " + " ".join(words[-3:])
            v = verify_quote(corpus, sid, true_loc, q)
            rep.outcomes.append(Outcome(kind, sid, true_loc, v.status == "verified", v.status))
        elif kind == "wrong-locator":
            d = _distant(segs, seg_i, loc, rng)
            if not d:
                continue
            v = verify_quote(corpus, sid, d[1], quote)
            ok = v.status == "wrong-locator" and any(a[1] == true_loc for a in v.actual)
            rep.outcomes.append(Outcome(kind, sid, f"{d[1]} (true {true_loc})", ok, v.status))
        elif kind == "wrong-source":
            others = [(o_sid, o) for o_sid, o, _i, _s in elig if o_sid != sid and not o.may_contain(words)]
            if not others:
                continue
            o_sid, o = rng.choice(others)
            o_loc = _eligible_loc(elig, o_sid, rng)
            v = verify_quote(corpus, o_sid, o_loc, quote)
            ok = v.status == "wrong-source" and any(a[0] == sid for a in v.actual)
            rep.outcomes.append(Outcome(kind, f"{o_sid} (true {sid})", o_loc, ok, v.status))
        elif kind == "invented-word":
            inner = [i for i in range(2, len(words) - 2) if len(words[i]) > 3]
            if not inner:
                continue
            w2 = list(words)
            w2[rng.choice(inner)] = NONSENSE
            v = verify_quote(corpus, sid, true_loc, " ".join(w2))
            rep.outcomes.append(Outcome(kind, sid, true_loc, v.status != "verified", v.status))
        elif kind == "changed-number":
            digits = [i for i, w in enumerate(words) if w.isdigit()]
            if not digits:
                continue
            w2 = list(words)
            j = rng.choice(digits)
            w2[j] = str(int(w2[j]) + rng.choice([1, 7, 100]))
            v = verify_quote(corpus, sid, true_loc, " ".join(w2))
            rep.outcomes.append(Outcome(kind, sid, true_loc, v.status != "verified", v.status))
        counts[kind] += 1
    return rep


def _eligible_loc(elig, sid, rng):
    for o_sid, _o, _i, segs in elig:
        if o_sid == sid:
            return rng.choice(segs)[1]
    return "1"


def render(rep: Report, show_failures: int = 8) -> str:
    lines = ["Mechanical self-test of the quote verifier (cases generated from the corpus, seeded)", ""]
    lines.append(f"{'case type':16s} {'caught / cases':>16s}   {'abstained':>9s} {'MISSED':>7s}")
    for k in TYPES:
        ok, n = rep.rate(k)
        pct = ("(" + format(100 * ok / n, ".0f") + "%)") if n else "(no cases made)"
        lines.append(f"{k:16s} {ok:>8d} / {n:<5d} {pct:8s} {rep.abstained(k):>6d} {rep.missed(k):>8d}")
    bad = [o for o in rep.outcomes if not o.passed]
    if bad:
        lines += ["", "Failures (first %d):" % show_failures]
        for o in bad[:show_failures]:
            lines.append(f"  {o.kind}: {o.source} {o.locator} -> {o.detail}")
    lines += ["", "abstained = the verifier answered UNCHECKED (a known gap in the edition): safe, not a wrong answer.",
              "MISSED = the verifier gave a wrong answer (said verified, or named the wrong place). Those are the real defects.",
              "", "Cases are real passages with the citation damaged in a known way; this measures the verifier's",
              "mechanics (locators, sources, wording, ellipsis, numbers), not paraphrase or whether a claim is true."]
    return "\n".join(lines)
