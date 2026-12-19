"""Phrase search and quote verification over the local corpus."""
from __future__ import annotations

import re
from dataclasses import dataclass, field

from .corpus import Corpus, Source, expand_locator, locator_matches, top_level
from .textutil import TextIndex, norm_words, split_ellipsis

NEAR_RATIO = 0.85


@dataclass
class Hit:
    source_id: str
    locator: str
    context: str
    score: float = 1.0  # 1.0 = exact (normalised)


def search(corpus: Corpus, phrase: str, source_ids: list[str] | None = None, fuzzy: bool = False,
           context_words: int = 12, limit: int | None = 20, locator_prefix: str | None = None,
           per_source: int | None = None) -> list[Hit]:
    """limit=None returns every hit.  locator_prefix keeps only hits inside that part (for example "15" or "3.113");
    per_source caps the hits kept from any one source so a busy source does not bury the rest."""
    qwords = norm_words(phrase)
    if not qwords:
        return []
    hits: list[Hit] = []
    for sid, src in corpus.sources.items():
        if source_ids and sid not in source_ids:
            continue
        if not src.has_text or (not fuzzy and not src.may_contain(qwords)):
            continue
        idx = src.index()
        for p in idx.find_exact(qwords):
            hits.append(Hit(sid, idx.segments[idx.segment_of(p)].locator,
                            idx.context(p, len(qwords), context_words, context_words)))
        if fuzzy:
            exact_starts = set(idx.find_exact(qwords))
            for ratio, start, length in idx.near_matches(qwords, min_ratio=0.6):
                if start in exact_starts:
                    continue
                hits.append(Hit(sid, idx.segments[idx.segment_of(start)].locator,
                                idx.context(start, length, context_words, context_words), ratio))
    if locator_prefix:
        pre = locator_prefix.strip()
        hits = [h for h in hits if h.locator == pre or h.locator.startswith(pre + ".") or pre.startswith(h.locator + ".")]
    if per_source:
        seen: dict[str, int] = {}
        kept = []
        for h in sorted(hits, key=lambda h: -h.score):
            seen[h.source_id] = seen.get(h.source_id, 0) + 1
            if seen[h.source_id] <= per_source:
                kept.append(h)
        hits = kept
    hits.sort(key=lambda h: -h.score)
    return hits if limit is None else hits[:limit]


def summarize(hits: list[Hit]) -> list[tuple[str, int, list[str]]]:
    """Per source: number of hits and the locators with the most hits, busiest source first."""
    by: dict[str, dict[str, int]] = {}
    for h in hits:
        by.setdefault(h.source_id, {})
        by[h.source_id][h.locator] = by[h.source_id].get(h.locator, 0) + 1
    out = []
    for sid, locs in by.items():
        top = sorted(locs.items(), key=lambda kv: -kv[1])[:6]
        out.append((sid, sum(locs.values()), [l for l, _ in top]))
    return sorted(out, key=lambda t: -t[1])


def parse_locator_list(loc: str) -> list[str]:
    """'3.107, 3.110-113' -> ['3.107', '3.110', '3.111', '3.112', '3.113']"""
    out: list[str] = []
    for part in loc.replace(";", ",").replace("/", ",").split(","):
        part = part.strip()
        if part:
            out.extend(expand_locator(part))
    return out


def _book_only(src: Source) -> set[str]:
    """Books whose only segment is the bare book marker 'N.0' (the edition has no numbered chapters in it)."""
    cached = getattr(src, "_book_only", None)
    if cached is None:
        count: dict[str, int] = {}
        for sg in src.index().segments:
            head = sg.locator.rsplit(".", 1)[0] if "." in sg.locator else ""
            count[head] = count.get(head, 0) + 1
        cached = {h for h, n in count.items() if n == 1 and h}
        src._book_only = cached
    return cached


def seg_matches(src: Source, segment_locator: str, wanted: str) -> bool:
    """A segment satisfies a wanted locator if it equals it, is a sub-section of it, or is a coarser ancestor of it
    (the edition numbers chapters but the ledger cites a section, e.g. cites 6.4.8 and the text stops at 6.4).
    A 'whole' source has a single unnumbered text and matches every locator."""
    if src.granularity == "whole":
        return True
    if locator_matches(segment_locator, wanted):
        return True
    if segment_locator.endswith(".0") and segment_locator[:-2] in _book_only(src):
        # a book-level segment ("2.0": the edition has books but no chapter numbers) holds everything in book 2
        base = segment_locator[:-2]
        return wanted == base or wanted.startswith(base + ".")
    return segment_locator != "0" and wanted.startswith(segment_locator + ".")


def is_coarse(src: Source, wanted: str) -> bool:
    """True if the cited locator is finer than anything the stored edition numbers."""
    if src.granularity == "whole":
        return True
    locs = [s.locator for s in src.index().segments]
    if any(locator_matches(l, wanted) and not l.endswith(".0") for l in locs):
        return False
    return any(seg_matches(src, l, wanted) for l in locs)


def locator_status(src: Source, loc: str) -> str:
    """'ok', 'missing' (inside the ingested range but no such section) or 'unchecked'."""
    if not src.has_text:
        return "unchecked"
    pieces = parse_locator_list(loc)
    if not pieces:
        return "unchecked"
    idx = src.index()
    locs = [s.locator for s in idx.segments]
    for piece in pieces:
        if src.covers and top_level(piece) not in src.covers and "." in piece:
            return "unchecked"
        if piece in src.known_gaps:
            return "unchecked"
        if not any(seg_matches(src, l, piece) for l in locs):
            return "missing"
    return "ok"


def _parts(loc: str) -> tuple[str, int] | None:
    m = re.match(r"^((?:[A-Za-z]+\.?)?(?:\d+\.)*)(\d+)(?:\.\d+)*$", loc.strip())
    return (m.group(1), int(m.group(2))) if m else None


def near_gap(src: Source, loc: str, reach: int = 2) -> bool:
    """True if loc is within `reach` sections of a chapter the ingest could not delimit.  Next to such a gap the
    stored section boundaries may be shifted by one paragraph, so a wrong-locator verdict is not reliable."""
    a = _parts(loc)
    if not a or not src.known_gaps:
        return False
    for g in src.known_gaps:
        b = _parts(g)
        if b and b[0] == a[0] and abs(b[1] - a[1]) <= reach:
            return True
    return False


def _runs(idx: TextIndex, pieces: list[str], src: Source | None = None) -> list[tuple[int, int]]:
    """Word ranges [lo, hi) of contiguous runs of segments matching the locator pieces."""
    if src is not None:
        flags = [any(seg_matches(src, s.locator, p) for p in pieces) for s in idx.segments]
    else:
        flags = [any(locator_matches(s.locator, p) for p in pieces) for s in idx.segments]
    runs = []
    i = 0
    while i < len(flags):
        if flags[i]:
            j = i
            while j + 1 < len(flags) and flags[j + 1]:
                j += 1
            lo = idx.seg_starts[i]
            hi = idx.seg_starts[j + 1] if j + 1 < len(idx.seg_starts) else len(idx.words)
            runs.append((lo, hi))
            i = j + 1
        else:
            i += 1
    return runs


def _find_fragments(idx: TextIndex, fragments: list[list[str]], lo: int, hi: int) -> int | None:
    """Find all fragments in order inside [lo, hi); return first fragment's word offset."""
    pos, first = lo, None
    for f in fragments:
        found = idx.find_exact(f, pos, hi)
        if not found:
            return None
        if first is None:
            first = found[0]
        pos = found[0] + len(f)
    return first


@dataclass
class Verification:
    status: str  # verified | wrong-locator | wrong-source | near | not-found | locator-missing | no-text | unchecked
    message: str
    actual: list[tuple[str, str]] = field(default_factory=list)  # (source id, locator)
    near: list[tuple[float, str, str, str]] = field(default_factory=list)  # (ratio, source, locator, context)
    context: str = ""  # the matched passage with the quote in << >>, so a reader can see what was verified

    @property
    def ok(self) -> bool:
        return self.status == "verified"

    @property
    def definite_failure(self) -> bool:
        return self.status in ("wrong-locator", "wrong-source", "not-found", "locator-missing")


def verify_quote(corpus: Corpus, source_id: str, locator: str, quote: str) -> Verification:
    src = corpus.get(source_id)
    if not src.has_text:
        return Verification("no-text", f"{source_id} is a metadata-only stub (no text to check against)")
    frags = [norm_words(f) for f in split_ellipsis(quote)]
    frags = [f for f in frags if f]
    if not frags:
        return Verification("not-found", "quote is empty after normalisation")
    if sum(len(f) for f in frags) < 3:
        return Verification("unchecked", "quote is shorter than 3 words; too short to verify meaningfully")
    idx = src.index()
    pieces = parse_locator_list(locator)
    st = locator_status(src, locator)
    if st == "unchecked" and any(piece in src.known_gaps for piece in pieces):
        return Verification("unchecked", f"locator {locator!r} names a chapter this edition's typing lost (known "
                                         "gap); its text sits in a neighbouring section, so it cannot be checked")
    if st == "unchecked":
        return Verification("unchecked", f"locator {locator!r} is outside the ingested part of {source_id} "
                                         f"(covers: {', '.join(src.covers) or 'unknown'})")
    if st == "missing":
        return Verification("locator-missing", f"locator {locator!r} does not exist in {source_id}")
    for lo, hi in _runs(idx, pieces, src):
        first = _find_fragments(idx, frags, lo, hi)
        if first is not None:
            coarse = [p for p in pieces if is_coarse(src, p)]
            note = (" (checked only to the level this edition numbers; it has no finer sections: "
                    + ", ".join(coarse) + ")") if coarse else ""
            return Verification("verified", f"quote found at {source_id} {locator}{note}",
                                context=idx.context(first, len(frags[0]), 8, 14))
    # elsewhere in the same source?
    where: list[tuple[str, str]] = []
    start = _find_fragments(idx, frags, 0, len(idx.words))
    if start is not None:
        loc = idx.segments[idx.segment_of(start)].locator
        if any(near_gap(src, p) for p in pieces) and near_gap(src, loc, 4):
            return Verification("unchecked", f"quote is not in {source_id} {locator} but is at {loc}, next to a "
                                             "chapter this edition's typing lost (known gap); the section "
                                             "boundary may be shifted, so this is not reported as a failure")
        return Verification("wrong-locator",
                            f"quote is NOT at {source_id} {locator}; it appears at {source_id} {loc}",
                            [(source_id, loc)])
    # near match at the cited locator, then anywhere in the source
    flat = [w for f in frags for w in f]
    near_here = []
    for lo, hi in _runs(idx, pieces, src):
        for r, s, l in idx.near_matches(flat, 0.6, 3, lo, hi):
            near_here.append((r, source_id, idx.segments[idx.segment_of(s)].locator, idx.context(s, l, 6, 6)))
    near_here.sort(key=lambda t: -t[0])
    if near_here and near_here[0][0] >= NEAR_RATIO:
        return Verification("near", f"near match ({near_here[0][0]:.2f}) at {source_id} {near_here[0][2]}; "
                                    "wording differs slightly (translation, ellipsis or punctuation?)",
                            near=near_here[:3])
    # a different source in the corpus?
    for oid, other in corpus.sources.items():
        if oid == source_id or not other.has_text or not other.may_contain(flat):
            continue
        oidx = other.index()
        p = _find_fragments(oidx, frags, 0, len(oidx.words))
        if p is not None:
            where.append((oid, oidx.segments[oidx.segment_of(p)].locator))
    if where:
        w = "; ".join(f"{a} {b}" for a, b in where)
        return Verification("wrong-source", f"quote is NOT in {source_id}; found instead in: {w}", where)
    near_any = [(r, source_id, idx.segments[idx.segment_of(s)].locator, idx.context(s, l, 6, 6))
                for r, s, l in idx.near_matches(flat, 0.6, 3)]
    near_any.sort(key=lambda t: -t[0])
    if near_any and near_any[0][0] >= NEAR_RATIO:
        return Verification("wrong-locator", f"no exact match; near match ({near_any[0][0]:.2f}) is at "
                                             f"{source_id} {near_any[0][2]}, not {locator}",
                            [(source_id, near_any[0][2])], near_any[:3])
    return Verification("not-found", f"quote not found in {source_id} {locator} or anywhere else in the corpus",
                        near=(near_here or near_any)[:3])


# ---------------- spelling variants (names are spelled differently in different books) ----------------
def skeleton(word: str) -> str:
    """A rough consonant skeleton so transliterations meet: Kutuzov, Kutusoff and Koutousoff all give 'ktsf'."""
    w = word.lower()
    for a, b in (("ph", "f"), ("ck", "k"), ("kh", "k"), ("ch", "k"), ("sch", "s"), ("sh", "s"), ("th", "t"), ("qu", "kw")):
        w = w.replace(a, b)
    out = []
    for i, ch in enumerate(w):
        ch = {"c": "k", "q": "k", "v": "f", "w": "f", "z": "s", "x": "s", "y": "i", "j": "i"}.get(ch, ch)
        if ch in "aeiou" and i > 0 or not ch.isalpha():
            continue
        if ch in "aeiou":
            ch = "a"  # a leading vowel is kept as a marker
        if not out or out[-1] != ch:
            out.append(ch)
    return "".join(out)


def variants_of(corpus: Corpus, word: str, limit: int = 8) -> list[str]:
    """Words in the corpus that look like another spelling of `word` (same skeleton, or a close edit match)."""
    import difflib
    w = word.lower()
    if len(w) < 4:
        return []
    vocab = corpus.vocabulary()
    sk = skeleton(w)
    cands = [v for v in vocab if v != w and len(v) >= 4 and skeleton(v) == sk and abs(len(v) - len(w)) <= 4]
    close = difflib.get_close_matches(w, [v for v in vocab if v[0] == w[0] and abs(len(v) - len(w)) <= 3], n=limit, cutoff=0.78)
    seen, out = set(), []
    for v in cands + close:
        if v != w and v not in seen:
            seen.add(v)
            out.append(v)
    return out[:limit]
