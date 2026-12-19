"""Local corpus: one folder per source holding meta.json and text.txt.

text.txt is plain text divided into located segments by marker lines of the form
"@@ <locator>" (for example "@@ 3.107" or "@@ p.12").  Markers are data, never code.
A source with no text.txt is a "stub": metadata only, used for lineage.
"""
from __future__ import annotations

import hashlib
import json
import os
import re
from dataclasses import dataclass, field
from pathlib import Path

from .textutil import Segment, TextIndex, clean_for_index

INDEX_VERSION = 1  # bump when tokenising or index layout changes
MARKER = "@@ "
ID_RE = re.compile(r"^[a-z0-9][a-z0-9._-]{0,63}$")
PD_LICENSES = {"public-domain", "pd", "cc0"}


class CorpusError(Exception):
    pass


def corpus_dir() -> Path:
    env = os.environ.get("FACTCHECK_CORPUS")
    return Path(env).expanduser() if env else Path.home() / ".refought" / "corpus"


def inside_git_repo(path: Path) -> bool:
    p = path.resolve()
    for d in [p, *p.parents]:
        if (d / ".git").exists():
            return True
    return False


@dataclass
class Source:
    id: str
    title: str = ""
    author: str = ""
    work: str = ""  # the work this edition belongs to (lineage is per work)
    edition: str = ""
    language: str = ""
    translator: str = ""
    license: str = ""
    derives_from: list[str] = field(default_factory=list)  # works/ids this text copies or derives from
    possibly_derives_from: list[str] = field(default_factory=list)  # suspected, scholars disagree
    obtained: str = ""
    url: str = ""
    aliases: list[str] = field(default_factory=list)  # names used to recognise citations in ledgers
    covers: list[str] = field(default_factory=list)  # top-level locator parts present (e.g. ["3"])
    sha256: str = ""
    ingested_at: str = ""
    notes: str = ""
    # "whole": the edition has no usable internal numbering (for example one Life of Plutarch in a translation
    # without chapter numbers), so any locator inside the work is accepted and quotes are checked against the
    # whole text.  Empty means normal locators.
    granularity: str = ""
    # sections the ingest could not find (lost numbering in the source typing); a citation to one of these is
    # UNCHECKED rather than a failure, because the text exists inside the neighbouring section
    known_gaps: list[str] = field(default_factory=list)
    path: Path | None = None
    _index: TextIndex | None = None
    _blob: str | None = None

    @property
    def node(self) -> str:
        """Lineage node name: the work, falling back to the id."""
        return self.work or self.id

    @property
    def has_text(self) -> bool:
        return bool(self.path and (self.path / "text.txt").exists())

    def to_json(self) -> dict:
        d = {k: v for k, v in self.__dict__.items() if not k.startswith("_") and k != "path"}
        return d

    def segments(self) -> list[Segment]:
        if not self.has_text:
            return []
        raw = (self.path / "text.txt").read_text(encoding="utf-8")
        segs: list[Segment] = []
        loc, buf = "start", []
        for line in raw.splitlines():
            if line.startswith(MARKER):
                if buf:
                    segs.append(Segment(loc, "\n".join(buf)))
                loc, buf = line[len(MARKER):].strip(), []
            else:
                buf.append(line)
        if buf:
            segs.append(Segment(loc, "\n".join(buf)))
        return [Segment(s.locator, clean_for_index(s.text)) for s in segs]

    def _read_cache(self):
        """(meta, words-as-text) from index.cache if it exists and matches the current text, else None."""
        if not self.path or not (self.path / "text.txt").exists():
            return None
        cache = self.path / "index.cache"
        if not cache.exists():
            return None
        try:
            digest = hashlib.sha256((self.path / "text.txt").read_bytes()).hexdigest()
            head, _, body = cache.read_text(encoding="utf-8").partition("\n")
            meta = json.loads(head)
            if meta.get("version") == INDEX_VERSION and meta.get("sha256") == digest:
                return meta, body
        except (OSError, ValueError, KeyError):
            pass
        return None

    def may_contain(self, words: list[str]) -> bool:
        """Fast pre-check: can every one of these (already normalised) words occur in this text?  False means certainly
        not, so the slow index need not be built; True means maybe.  Uses the cached word list when there is one."""
        if self._index is not None:
            return all(w in self._index.positions for w in words)
        if self._blob is None:
            c = self._read_cache()
            self._blob = " " + c[1] + " " if c else ""
        if not self._blob:
            return True  # no cache yet: cannot tell without building the index
        return all((" " + w + " ") in self._blob for w in words)

    def vocabulary(self) -> set[str]:
        """Every distinct normalised word in this text (from the cached word list when there is one)."""
        if self._index is not None:
            return set(self._index.positions)
        c = self._read_cache()
        return set(c[1].split()) if c else set(self.index().positions)

    def index(self) -> TextIndex:
        """The word index.  Tokenising a book is slow (seconds), so the word list is cached next to the text in
        `index.cache` (derived data, inside the corpus folder, never committed) and reused while the text is unchanged."""
        if self._index is None:
            segs = self.segments()
            c = self._read_cache()
            if c and c[0].get("segments") == len(segs):
                self._index = TextIndex.from_words(segs, c[1].split(), c[0]["seg_starts"])
            else:
                self._index = TextIndex.build(segs)
                if self.path and (self.path / "text.txt").exists():
                    try:
                        digest = hashlib.sha256((self.path / "text.txt").read_bytes()).hexdigest()
                        head = json.dumps({"version": INDEX_VERSION, "sha256": digest, "segments": len(segs),
                                           "seg_starts": self._index.seg_starts})
                        tmp = (self.path / "index.cache").with_suffix(".tmp")
                        tmp.write_text(head + "\n" + " ".join(self._index.words), encoding="utf-8")
                        tmp.replace(self.path / "index.cache")
                    except OSError:
                        pass  # a read-only corpus still works, just without the speed-up
        return self._index

    def locators(self) -> list[str]:
        return [s.locator for s in self.index().segments]


class Corpus:
    def __init__(self, root: Path | None = None):
        self.root = Path(root) if root else corpus_dir()
        self.sources: dict[str, Source] = {}
        self._vocab: set[str] | None = None
        self.load()

    def load(self) -> None:
        self.sources = {}
        if not self.root.exists():
            return
        for d in sorted(self.root.iterdir()):
            meta = d / "meta.json"
            if d.is_dir() and meta.exists():
                try:
                    data = json.loads(meta.read_text(encoding="utf-8"))
                except (OSError, json.JSONDecodeError) as e:
                    raise CorpusError(f"bad metadata in {meta}: {e}")
                fields = {k: v for k, v in data.items() if k in Source.__dataclass_fields__ and not k.startswith("_")}
                fields.pop("path", None)
                src = Source(**fields)
                src.path = d
                self.sources[src.id] = src

    def get(self, sid: str) -> Source:
        if sid not in self.sources:
            raise CorpusError(f"source id not in corpus: {sid!r} (corpus: {self.root})")
        return self.sources[sid]

    def save(self, src: Source, text: str | None = None) -> None:
        if not ID_RE.match(src.id):
            raise CorpusError(f"bad source id {src.id!r}: use lowercase letters, digits, . _ -")
        if inside_git_repo(self.root):
            raise CorpusError(
                f"refusing to write the corpus inside a git working tree ({self.root}). "
                "Corpus files must never be committed; set FACTCHECK_CORPUS to a folder outside the repo."
            )
        d = self.root / src.id
        d.mkdir(parents=True, exist_ok=True)
        (d / "meta.json").write_text(json.dumps(src.to_json(), indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        if text is not None:
            (d / "text.txt").write_text(text, encoding="utf-8")
        src.path = d
        src._index = None
        self.sources[src.id] = src

    def vocabulary(self) -> set[str]:
        if self._vocab is None:
            v: set[str] = set()
            for src in self.sources.values():
                if src.has_text:
                    v |= src.vocabulary()
            self._vocab = v
        return self._vocab

    # ---------------- lineage ----------------
    def ancestors(self, sid: str, weak: bool = False) -> set[str]:
        """Lineage nodes reachable through derives_from (plus possibly_derives_from if weak).

        Nodes are works: two editions of the same work share a node.  Targets in
        derives_from may name works that are not in the corpus (e.g. lost sources).
        """
        by_node: dict[str, list[Source]] = {}
        for s in self.sources.values():
            by_node.setdefault(s.node, []).append(s)
            by_node.setdefault(s.id, []).append(s)
        start = self.sources[sid].node
        seen = {start}
        stack = [start]
        while stack:
            n = stack.pop()
            for s in by_node.get(n, []):
                parents = list(s.derives_from) + (list(s.possibly_derives_from) if weak else [])
                for p in parents:
                    # a parent given as a source id resolves to that source's work node
                    pn = self.sources[p].node if p in self.sources else p
                    if pn not in seen:
                        seen.add(pn)
                        stack.append(pn)
        return seen

    def lineage_groups(self, ids: list[str], weak: bool = False) -> list[list[str]]:
        """Group source ids that share any lineage ancestor (each group counts once)."""
        anc = {i: self.ancestors(i, weak) for i in ids}
        groups: list[list[str]] = []
        for i in ids:
            merged = [g for g in groups if any(anc[i] & anc[j] for j in g)]
            new = [i]
            for g in merged:
                new.extend(g)
                groups.remove(g)
            groups.append(new)
        return groups


# ---------------- locators ----------------
_LOC_RANGE = re.compile(r"^(?P<prefix>(?:[A-Za-z]+\.?)?(?:\d+\.)*)(?P<a>\d+)(?:\s*[-–—]\s*(?P<b>\d+))?$")


def expand_locator(loc: str) -> list[str]:
    """'3.113-114' -> ['3.113','3.114'];  '22.43' -> ['22.43'].  Trailing range only."""
    loc = loc.strip().rstrip(".,;:")
    m = _LOC_RANGE.match(loc)
    if not m:
        return [loc]
    prefix, a, b = m.group("prefix"), int(m.group("a")), m.group("b")
    if b is None:
        return [loc]
    hi = int(b)
    if hi < a or hi - a > 200:
        return [loc]
    return [f"{prefix}{n}" for n in range(a, hi + 1)]


def locator_matches(segment_locator: str, wanted: str) -> bool:
    """Wanted '3.113' matches segment '3.113' and sub-sections like '3.113.2'."""
    return segment_locator == wanted or segment_locator.startswith(wanted + ".")


def top_level(locator: str) -> str:
    m = re.match(r"^([A-Za-z]*\.?\d+)", locator)
    return m.group(1) if m else locator
