"""Normalisation, tokenising and fuzzy matching helpers (standard library only)."""
from __future__ import annotations

import bisect
import difflib
import re
import unicodedata
from dataclasses import dataclass, field
from functools import lru_cache

# A word: letters/digits, joined by apostrophes, thousands commas (70,000), or a
# hyphen that sits at a line break (hyphenation).  Ordinary hyphens split words.
_WORD = re.compile(
    r"[^\W_]+(?:(?:[’'`]|(?<=\d),(?=\d)|-[ \t]*\r?\n[ \t]*)[^\W_]+)*",
    re.UNICODE,
)
_QUOTE_CHARS = "’'`"


@lru_cache(maxsize=400_000)  # a corpus repeats a small vocabulary; this makes loading a large corpus fast
def norm_word(raw: str) -> str:
    """Normalise one raw word token: case, accents, hyphenation, apostrophes, digit commas."""
    w = re.sub(r"-[ \t]*\r?\n[ \t]*", "", raw)
    w = w.replace(",", "")
    for q in _QUOTE_CHARS:
        w = w.replace(q, "")
    w = unicodedata.normalize("NFKD", w)
    w = "".join(c for c in w if not unicodedata.combining(c))
    return w.casefold()


def tokenize(text: str) -> list[tuple[str, int, int]]:
    """Return (normalised_word, start, end) for every word in text."""
    out = []
    for m in _WORD.finditer(text):
        w = norm_word(m.group(0))
        if w:
            out.append((w, m.start(), m.end()))
    return out


def norm_words(text: str) -> list[str]:
    return [w for w, _, _ in tokenize(text)]


def norm_text(text: str) -> str:
    return " ".join(norm_words(text))


_FOOTNOTE_REF = re.compile(r"\[\d{1,4}\]")
_SIDENOTE = re.compile(r"\[Sidenote:.*?\]", re.S)
_ELLIPSIS = re.compile(r"\.\.\.|…|\[\s*\.\.\.\s*\]|\[\s*…\s*\]")


def split_ellipsis(quote: str) -> list[str]:
    return [p.strip() for p in _ELLIPSIS.split(quote) if p.strip()]


@dataclass
class Segment:
    locator: str
    text: str


@dataclass
class TextIndex:
    """Word-level index over a list of located segments."""

    segments: list[Segment]
    words: list[str] = field(default_factory=list)
    seg_starts: list[int] = field(default_factory=list)  # word offset where each segment begins
    positions: dict[str, list[int]] = field(default_factory=dict)
    _spans: dict[int, list[tuple[int, int]]] = field(default_factory=dict)  # segment idx -> (start, end) of each word, built on demand

    @classmethod
    def build(cls, segments: list[Segment]) -> "TextIndex":
        idx = cls(segments=segments)
        for si, seg in enumerate(segments):
            idx.seg_starts.append(len(idx.words))
            for w, s, e in tokenize(seg.text):
                idx.positions.setdefault(w, []).append(len(idx.words))
                idx.words.append(w)
                idx._spans.setdefault(si, []).append((s, e))
        return idx

    @classmethod
    def from_words(cls, segments: list[Segment], words: list[str], seg_starts: list[int]) -> "TextIndex":
        """Rebuild from a saved word list (no tokenising, which is the slow part)."""
        idx = cls(segments=segments, words=words, seg_starts=seg_starts)
        pos = idx.positions
        for i, w in enumerate(words):
            pos.setdefault(w, []).append(i)
        return idx

    def _segment_spans(self, si: int) -> list[tuple[int, int]]:
        if si not in self._spans:
            self._spans[si] = [(s, e) for _, s, e in tokenize(self.segments[si].text)]
        return self._spans[si]

    def segment_of(self, wordpos: int) -> int:
        return bisect.bisect_right(self.seg_starts, wordpos) - 1

    def find_exact(self, qwords: list[str], lo: int = 0, hi: int | None = None) -> list[int]:
        """Word offsets where the word sequence occurs (within [lo, hi))."""
        if not qwords:
            return []
        hi = len(self.words) if hi is None else hi
        out = []
        n = len(qwords)
        for p in self.positions.get(qwords[0], []):
            if p < lo or p + n > hi:
                continue
            if self.words[p : p + n] == qwords:
                out.append(p)
        return out

    def context(self, wordpos: int, n: int, before: int = 12, after: int = 12) -> str:
        """Original-text context around a match, with the match in angle brackets."""
        a, b = max(0, wordpos - before), min(len(self.words), wordpos + n + after)
        pieces = []
        for p in range(a, b):
            si = self.segment_of(p)
            s, e = self._segment_spans(si)[p - self.seg_starts[si]]
            word = self.segments[si].text[s:e]
            word = re.sub(r"\s+", " ", word)
            pieces.append(word)
        m0 = wordpos - a
        pieces[m0] = "<<" + pieces[m0]
        pieces[m0 + n - 1] = pieces[m0 + n - 1] + ">>"
        return " ".join(pieces)

    def near_matches(self, qwords: list[str], min_ratio: float = 0.6, top: int = 5, lo: int = 0,
                     hi: int | None = None) -> list[tuple[float, int, int]]:
        """Fuzzy: (ratio, start word, length) of the best windows resembling the quote."""
        hi = len(self.words) if hi is None else hi
        n = len(qwords)
        if n == 0:
            return []
        votes: dict[int, int] = {}
        for qi, w in enumerate(qwords):
            plist = self.positions.get(w)
            if not plist or len(plist) > 400:  # skip very common words
                continue
            for p in plist:
                start = p - qi
                if start < lo - n or start > hi:
                    continue
                key = start // 3  # bucket to tolerate small insertions/deletions
                votes[key] = votes.get(key, 0) + 1
        ranked = sorted(votes.items(), key=lambda kv: -kv[1])[:30]
        found: list[tuple[float, int, int]] = []
        for key, v in ranked:
            if v < max(2, int(0.3 * n)):
                continue
            best = None
            for start in range(max(lo, key * 3 - 3), min(hi, key * 3 + 6)):
                for length in (n, n + 2, max(1, n - 2)):
                    seg = self.words[start : start + length]
                    if not seg:
                        continue
                    r = difflib.SequenceMatcher(None, qwords, seg, autojunk=False).ratio()
                    if best is None or r > best[0]:
                        best = (r, start, length)
            if best and best[0] >= min_ratio:
                found.append(best)
        found.sort(key=lambda t: -t[0])
        out: list[tuple[float, int, int]] = []
        for r, s, l in found:  # drop overlapping windows
            if all(abs(s - s2) > max(l, l2) // 2 for _, s2, l2 in out):
                out.append((r, s, l))
            if len(out) >= top:
                break
        return out


def clean_for_index(text: str) -> str:
    """Remove editorial noise that is not the author's words (sidenotes, [12] footnote refs)."""
    text = _SIDENOTE.sub(" ", text)
    return _FOOTNOTE_REF.sub(" ", text)
