"""Claim finder: which factual-sounding sentences in a text have no row in a claim ledger?

A ledger only protects the claims somebody wrote down. The risky ones are the sentences nobody thought to log.
This module reads prose (a briefing, a history summary, card text, a JSON file of strings, a chapter draft),
picks the sentences that sound like factual claims, and compares each with the rows of a ledger.

It is rule-based and offline (no model, no network). It is deliberately a *candidate finder*: it can miss claims
and can flag sentences that are not claims. Its job is to point a person at what to check, never to decide.

How a sentence is judged
- claim-like: it scores enough points from numbers, dates, named things, historical verbs, absolute words
  ("first", "never", "largest"), see CLAIM_THRESHOLD;
- covered: the best-matching ledger row shares most of the sentence's content words (and its numbers);
- partly covered: some overlap, so a row exists but the sentence says more than the row;
- uncovered: no row about it;
- figure in no row: the sentence states a number that appears nowhere in the ledger.
"""
from __future__ import annotations

import json
import re
from dataclasses import dataclass, field
from pathlib import Path

from .ledger import Ledger
from .textutil import norm_words

CLAIM_THRESHOLD = 2
COVERED = 0.5
PARTIAL = 0.25

_STOP = set("""a an the and or but of to in on at by for with from as is are was were be been being it its this that these those
he she they them his her their him we you i not no nor so than then there here which who whom whose what when where while
also into over after before during about against between through up down out off again further once all any both each few
more most other some such only own same too very can will just should now""".split())

_VERBS = set("""commanded led defeated died killed crossed besieged captured won lost ordered advanced retreated fled founded
born ruled reigned invaded destroyed surrendered marched attacked charged conquered occupied annexed signed crowned elected
assassinated betrayed sacked burned fought slain wounded drowned poisoned abdicated exiled
murdered executed outnumbered encircled enveloped routed withdrew seized""".split())

_IRREGULAR = set("""told began sent made took led fell rose came went left ran gave saw found brought kept wrote said set met
 held stood sat knew thought felt became lay""".split())

_ABSOLUTE = set("""first last only never always largest greatest biggest smallest decisive famous legendary
entire whole all every none unbeaten undefeated victorious""".split())

_NUMBER_WORDS = set("""one two three four five six seven eight nine ten eleven twelve twenty thirty forty fifty sixty seventy
eighty ninety hundred thousand million billion dozen half double triple""".split())

_YEAR = re.compile(r"\b(?:1[0-9]{3}|20[0-9]{2}|[1-9][0-9]{2})\b|\b[0-9]{1,4}\s*(?:BC|BCE|AD|CE)\b", re.I)
_DIGITS = re.compile(r"\d[\d,.]*")
_ABBREV = re.compile(r"\b(?:Mr|Mrs|Dr|St|Mt|Gen|Col|Capt|Lt|Sgt|Prof|vs|etc|No|Fr|Jr|Sr|c|ca|cf|e\.g|i\.e)\.$")


@dataclass
class Sentence:
    text: str
    where: str  # a path or line label, for the report
    score: int = 0
    reasons: list[str] = field(default_factory=list)
    status: str = "not-a-claim"  # not-a-claim | covered | partial | uncovered
    best_row: str = ""
    best_overlap: float = 0.0
    missing_numbers: list[str] = field(default_factory=list)  # figures that appear in NO ledger row
    row_missing: list[str] = field(default_factory=list)  # figures absent from the best-matching row (a row exists)
    nearest_row: str = ""  # the closest row even when it is too far to count as covering the sentence
    nearest_overlap: float = 0.0
    nearest_claim: str = ""
    not_in_facts: list[str] = field(default_factory=list)  # figures in the sentence that no facts file contains
    matched: dict = field(default_factory=dict)  # figure -> files that contain it (facts mode)
    weak_notes: dict = field(default_factory=dict)  # weak figure -> where it sits in the data file, and any page figure within tolerance
    approx_info: dict = field(default_factory=dict)  # "1773~1783" -> "file, built date" for each file holding the fact
    common: list[str] = field(default_factory=list)  # figures found on most pages (a budget like 2000): they confirm nothing
    weak: list[str] = field(default_factory=list)  # figures found only in a data file (json/csv) when pages were also given
    approx_ok: list[str] = field(default_factory=list)  # "1530~1534": accepted because the sentence says "about" and a fact is close


def split_sentences(text: str) -> list[str]:
    text = re.sub(r"\s+", " ", text.strip())
    out: list[str] = []
    buf = ""
    for part in re.split(r"(?<=[.!?])\s+(?=[A-Z\"“‘(\[])", text):
        piece = buf + part if buf else part
        if _ABBREV.search(piece):  # "St. Helena" must not split
            buf = piece + " "
            continue
        buf = ""
        if piece.strip():
            out.append(piece.strip())
    if buf.strip():
        out.append(buf.strip())
    return out


def _content_words(text: str) -> set[str]:
    return {w for w in norm_words(text) if len(w) >= 3 and w not in _STOP}


_UNITS = {"one": 1, "two": 2, "three": 3, "four": 4, "five": 5, "six": 6, "seven": 7, "eight": 8, "nine": 9, "ten": 10,
          "eleven": 11, "twelve": 12, "thirteen": 13, "fourteen": 14, "fifteen": 15, "sixteen": 16, "seventeen": 17,
          "eighteen": 18, "nineteen": 19, "twenty": 20, "thirty": 30, "forty": 40, "fifty": 50, "sixty": 60,
          "seventy": 70, "eighty": 80, "ninety": 90}
_SCALES = {"hundred": 100, "thousand": 1000, "million": 1000000}


def spelled_numbers(text: str) -> set[str]:
    """'seventy thousand' -> 70000, 'forty-five thousand five hundred' -> 45500 (runs of number words)."""
    out: set[str] = set()
    words = norm_words(text)
    i = 0
    while i < len(words):
        if words[i] in _UNITS or words[i] in _SCALES:
            j, total, cur, scaled = i, 0, 0, False
            while j < len(words) and (words[j] in _UNITS or words[j] in _SCALES or words[j] == "and"):
                w = words[j]
                if w in _UNITS:
                    cur += _UNITS[w]
                elif w in _SCALES:
                    scaled = True
                    if w == "hundred":
                        cur = max(cur, 1) * 100
                    else:
                        total += max(cur, 1) * _SCALES[w]
                        cur = 0
                j += 1
            value = total + cur
            if scaled or value >= 20:
                out.add(str(value))
            i = j
        else:
            i += 1
    return out


def _numbers(text: str) -> set[str]:
    out = set()
    for m in _DIGITS.finditer(text):
        n = m.group(0).rstrip(".,").replace(",", "")
        if n:
            out.add(n)
    return out | spelled_numbers(text)


_COUNTED = set("men horse horsemen foot guns cannon soldiers killed dead ships troops infantry cavalry prisoners wounded "
               "slain battalions regiments squadrons ducats florins talents drachmas pieces thousand hundred".split())


def figures(text: str) -> set[str]:
    """Numbers worth comparing: digits and spelled numbers, but not a bare year in a date or title ("Waterloo, 1815").
    A 4-digit number from 1400 to 2100 counts as a year unless a counted noun follows it ("1,500 men")."""
    out = set(spelled_numbers(text))
    for m in _DIGITS.finditer(text):
        core = m.group(0).rstrip(".,")
        n = core.replace(",", "")
        if not n:
            continue
        if n.isdigit() and len(n) == 4 and 1400 <= int(n) <= 2100 and "," not in core:
            nxt = re.match(r"\s+([A-Za-z]+)", text[m.end():])
            if not (nxt and nxt.group(1).lower() in _COUNTED):
                continue
        out.add(n)
    return out


def score_sentence(sentence: str) -> tuple[int, list[str]]:
    reasons: list[str] = []
    score = 0
    words = norm_words(sentence)
    low = set(words)
    if _YEAR.search(sentence):
        score += 2
        reasons.append("a date")
    if _DIGITS.search(sentence) or (low & _NUMBER_WORDS):
        score += 2 if not reasons or "a date" not in reasons else 1
        reasons.append("a number")
    tokens = re.findall(r"[A-Za-z][A-Za-z'’-]*", sentence)
    names = [t for i, t in enumerate(tokens) if i > 0 and t[0].isupper() and t.lower() not in _STOP
             and t.upper() not in ("BC", "BCE", "AD", "CE")]
    if names:
        score += 1
        reasons.append("a name (" + ", ".join(dict.fromkeys(names[:3])) + ")")
    if names and (any(w.endswith("ed") and len(w) > 4 for w in words) or low & _IRREGULAR):
        score += 1
        reasons.append("a named party acting")
    if low & _VERBS:
        score += 2  # a strong event verb ("defeated", "commanded", "died") is a claim on its own
        reasons.append("a historical verb")
    if low & _ABSOLUTE:
        score += 1
        reasons.append("an absolute word")
    return score, reasons


def _row_text(row) -> str:
    c = row.cells or {}
    parts = [row.claim]
    for key, val in c.items():
        if key.startswith(("value", "where", "note")):
            parts.append(val)
    return " ".join(parts)


def analyse(sentences: list[tuple[str, str]], ledger: Ledger | None, threshold: int = CLAIM_THRESHOLD,
            facts: set[str] | None = None, min_figure: int = 100) -> list[Sentence]:
    rows = [(r.rid, _content_words(_row_text(r)), _numbers(_row_text(r) + " " + r.sources_cell)) for r in (ledger.rows if ledger else [])]
    claim_of = {r.rid: r.claim for r in (ledger.rows if ledger else [])}
    all_nums = set().union(*[n for _, _, n in rows]) if rows else set()
    # words found in most rows (the subject's name, "battle") say little about WHICH row a sentence belongs to
    df: dict[str, int] = {}
    for _, rwords, _n in rows:
        for w in rwords:
            df[w] = df.get(w, 0) + 1
    common = {w for w, n in df.items() if rows and n / len(rows) >= 0.3}
    out: list[Sentence] = []
    for text, where in sentences:
        s = Sentence(text=text, where=where)
        s.score, s.reasons = score_sentence(text)
        if facts is not None:  # copy-vs-data check: every figure the sentence states must be in the facts
            hedged = bool(APPROX_RE.search(text))
            check = ISO_RE.sub(" ", DIMENSION_RE.sub(" ", re.sub("`[^`]*`", " ", text)))  # file names in backticks and sizes like 1080 x 1350 are not claims
            files = getattr(facts, "files", {})
            data_only = (".json", ".csv")
            has_pages = any(not x.lower().endswith(data_only) for fl in files.values() for x in fl)
            page_facts = {f for f, fl in files.items() if any(not x.lower().endswith(data_only) for x in fl)} if has_pages else facts
            page_labels = {x for fl in files.values() for x in fl if not x.lower().endswith(data_only)}
            for n in sorted((n for n in figures(check) if n.isdigit() and int(n) >= min_figure), key=int):
                if n in facts:
                    s.matched[n] = sorted(files.get(n, []))
                    on_pages = [x for x in files.get(n, []) if x in page_labels]
                    if len(page_labels) >= 3 and len(on_pages) >= max(3, 0.6 * len(page_labels)):
                        s.common.append(n)  # on most pages: says nothing about this sentence
                        continue
                    if has_pages and n not in page_facts:
                        s.weak.append(n)  # found, but only in a raw data file: a coincidence in a big numeric file proves little
                        bits = [x for x in getattr(facts, "paths", {}).get(n, [])[:2]]
                        pg = _nearest_fact(int(n), page_facts)
                        note = ("at " + "; ".join(bits)) if bits else ""
                        if pg is not None:
                            note += f"{'; ' if note else ''}a page has {pg} (within tolerance)"
                        s.weak_notes[n] = note
                    continue
                near = _nearest_fact(int(n), page_facts) if hedged else None
                if near is not None:
                    s.matched[f"{n}~{near}"] = sorted(files.get(str(near), []))
                    s.approx_ok.append(f"{n}~{near}")
                    dts = getattr(facts, "dates", {})
                    s.approx_info[f"{n}~{near}"] = "; ".join(f"{x}, built {dts.get(x, '?')}" for x in sorted(files.get(str(near), []))[:3])
                else:
                    nf = _nearest_fact(int(n), page_facts, 0.03)
                    s.not_in_facts.append(n + (f" (nearest fact {nf})" if nf is not None else ""))
        if s.score < threshold:
            out.append(s)
            continue
        words = _content_words(text)
        nums = _numbers(text)
        best = ("", 0.0, set())
        for rid, rwords, rnums in rows:
            if not words:
                continue
            weight = {w: (0.35 if w in common else 1.0) for w in words}
            overlap = sum(weight[w] for w in words & rwords) / sum(weight.values())
            if any(len(n) >= 3 and n in rnums for n in nums):  # the same figure is a strong hint it is the same claim
                overlap += 0.25
            if overlap > best[1]:
                best = (rid, overlap, rnums)
        s.best_row, s.best_overlap = best[0], round(best[1], 2)
        if best[0] and best[1] >= 0.1:
            s.nearest_row, s.nearest_overlap, s.nearest_claim = best[0], round(best[1], 2), claim_of.get(best[0], "")[:80]
        if best[1] >= COVERED:
            s.status = "covered"
        elif best[1] >= PARTIAL:
            s.status = "partial"
        else:
            s.status = "uncovered"
            s.best_row = ""
        if rows:  # a figure that appears in no row at all is the most useful thing to point at
            fig = figures(text)
            s.missing_numbers = sorted(n for n in fig if n not in all_nums and len(n) >= 2)
            if s.status in ("covered", "partial"):  # a row exists: which of the sentence's figures does it not have?
                s.row_missing = sorted(n for n in fig if n not in best[2] and n not in s.missing_numbers and len(n) >= 2)
        out.append(s)
    return out


APPROX_RE = re.compile(r"\b(?:about|around|roughly|approximately|approx|nearly|almost|likely|estimated|typically|between|range)\b|~|\u2248", re.I)


def _nearest_fact(n: int, facts: set[str], rel: float = 0.005) -> int | None:
    """A fact within $5 or 0.3% of n (whichever is larger: copy that says 'about' is usually rounded to the nearest 10); the closest one."""
    tol = max(5, n * 0.003) if rel <= 0.005 else n * rel  # "about" usually means rounded to the nearest 10, so +-5
    best = None
    for f in facts:
        if f.isdigit() and abs(int(f) - n) <= tol and (best is None or abs(int(f) - n) < abs(best - n)):
            best = int(f)
    return best


NON_FIGURE_KEYS = {"link", "url", "href", "id", "uuid", "slug", "image", "img", "flightsearch", "flight_search", "booking_url", "affiliate", "tracking"}
ISO_RE = re.compile(r"\d{4}-\d{2}-\d{2}(?:T\d{2}:\d{2}(?::\d{2})?Z?)?")
DIMENSION_RE = re.compile(r"\d+\s*[x\u00d7]\s*\d+")


class Facts(set):
    """The figures in the facts files, remembering which files each came from."""
    def __init__(self):
        super().__init__()
        self.files: dict[str, set[str]] = {}
        self.dates: dict[str, str] = {}  # file label -> modified date
        self.paths: dict[str, list[str]] = {}  # figure -> where in a JSON file it sits (first few key paths)

    def add_from(self, name: str, figs):
        for f in figs:
            self.add(f)
            self.files.setdefault(f, set()).add(name)


def load_facts(paths: list[str]) -> set[str]:
    """The figures found in 'facts' files: the numbers a piece of copy is allowed to state.  JSON (every number and every
    string's figures), CSV (every cell), HTML (visible text) or any text.  Money like $4,136 and spelled numbers count."""
    import csv
    from .ingest import html_to_text
    out: set[str] = set()
    result = Facts()

    cur: dict[str, str] = {}

    def note(figs, trail):
        for x in figs:
            cur.setdefault(x, trail)

    def walk(node, trail=""):
        if isinstance(node, bool):
            return
        if isinstance(node, (int, float)):
            if abs(node) >= 1:
                out.add(str(int(round(node))))
                note([str(int(round(node)))], trail)
                if isinstance(node, float):
                    out.add(str(int(node)))
                    note([str(int(node))], trail)
        elif isinstance(node, str):
            if re.match(r"^(?:https?:)?//|^[a-z][a-z0-9+.-]*://", node.strip(), re.I):
                return  # digits inside a URL (dates, ids, tracking codes) are not figures
            fg = figures(node)
            out.update(fg)
            note(fg, trail)
        elif isinstance(node, dict):
            for k, v in node.items():
                if isinstance(v, str) and str(k).lower() in NON_FIGURE_KEYS:
                    continue  # link/url/id-like strings carry digits that are not figures
                walk(v, f"{trail}.{k}" if trail else str(k))
        elif isinstance(node, list):
            for i, v in enumerate(node):
                walk(v, f"{trail}[{i}]")

    for f in paths:
        path = Path(f)
        out = set()
        cur.clear()
        raw = path.read_text(encoding="utf-8", errors="replace")
        suf = path.suffix.lower()
        if suf == ".json":
            walk(json.loads(raw))
        elif suf == ".csv":
            for row in csv.reader(raw.splitlines()):
                for cell in row:
                    out.update(figures(cell))
        elif suf in (".html", ".htm"):
            out.update(figures(html_to_text(raw)))
        else:
            out.update(figures(raw))
        label = path.name if path.name != "index.html" else f"{path.parent.name}/index.html"
        result.add_from(label, out)
        import datetime as _dt
        result.dates[label] = str(_dt.date.fromtimestamp(path.stat().st_mtime))
        for fg, tr in cur.items():
            lst = result.paths.setdefault(fg, [])
            if len(lst) < 3:
                lst.append(f"{label}:{tr}")
    return result


def sentences_from_file(path: Path, json_keys: list[str] | None = None, tables: bool = False) -> list[tuple[str, str]]:
    raw = path.read_text(encoding="utf-8")
    pairs: list[tuple[str, str]] = []
    if path.suffix.lower() == ".json":
        data = json.loads(raw)

        def walk(node, trail):
            if isinstance(node, str):
                if len(node) >= 25 and (not json_keys or any(k in trail for k in json_keys)):
                    for sent in split_sentences(node):
                        pairs.append((sent, trail))
            elif isinstance(node, dict):
                for k, v in node.items():
                    walk(v, f"{trail}.{k}" if trail else k)
            elif isinstance(node, list):
                for i, v in enumerate(node):
                    walk(v, f"{trail}[{i}]")
        walk(data, "")
        return pairs
    lines = raw.splitlines()
    start = 0
    if lines and lines[0].strip() == "---":  # YAML front matter is metadata, not prose
        for j in range(1, len(lines)):
            if lines[j].strip() == "---":
                start = j + 1
                break
    in_fence = False
    for n, line in enumerate(lines, 1):
        if n <= start:
            continue
        st = line.strip()
        if st.startswith("```"):
            in_fence = not in_fence
            continue
        if in_fence or st.startswith(("#", "---")):
            continue  # headings, rules and code fences are not prose
        if st.startswith("|"):
            if not tables or set(st) <= set("|-: "):
                continue  # a ledger table is not prose; copy tables (tables=True) are read cell by cell
            pairs.append((" ; ".join(c.strip() for c in st.strip("|").split("|") if c.strip()), f"line {n} (table)"))
            continue
        for sent in split_sentences(line):
            pairs.append((sent, f"line {n}"))
    return pairs


def render(results: list[Sentence], show_covered: bool = False, show_matches: bool = False, only_facts: bool = False) -> str:
    claims = [r for r in results if r.status != "not-a-claim"]
    uncovered = [r for r in claims if r.status == "uncovered"]
    partial = [r for r in claims if r.status == "partial"]
    covered = [r for r in claims if r.status == "covered"]
    mism = [r for r in claims if r.missing_numbers]
    differs = [r for r in claims if r.row_missing]
    stale = [r for r in results if r.not_in_facts]
    lines = [] if only_facts else [f"Sentences read: {len(results)}  claim-like: {len(claims)}  covered: {len(covered)}  "
             f"partly covered: {len(partial)}  NO ROW: {len(uncovered)}  "
             f"row exists but figure differs: {len(differs)}  figure in no row: {len(mism)}", ""]

    def block(title: str, items: list[Sentence], extra: str = ""):
        if not items:
            return
        lines.append(title)
        for r in items:
            tail = f"  [{', '.join(r.reasons)}]"
            if r.status == "uncovered" and r.nearest_row:
                tail += f"  nearest row {r.nearest_row} (overlap {r.nearest_overlap}: {r.nearest_claim})"
            elif r.best_row:
                tail += f"  best row {r.best_row} (overlap {r.best_overlap})"
            if extra == "none" and r.missing_numbers:
                tail += f"  figure(s) in no row: {', '.join(r.missing_numbers)}"
            if extra == "differs" and r.row_missing:
                tail += f"  figure(s) not in row {r.best_row}: {', '.join(r.row_missing)}"
            lines.append(f"  {r.where}: {r.text}{tail}")
        lines.append("")

    approx = [r for r in results if r.approx_ok]
    hits = [r for r in results if r.matched or r.not_in_facts or r.common]
    if hits:
        lines.append("PER SENTENCE (distinct figures: confirmed on a page / only in a data file / rounded match / nowhere):")
        for r in hits:
            exact = [n for n in r.matched if "~" not in n]
            conf = [n for n in exact if n not in r.weak and n not in r.common]
            lines.append(f"  {r.where} \"{r.text[:40]}\": {len(conf)} on a page, {len(r.weak)} only in data, "
                         f"{len(r.approx_ok)} rounded, {len(r.not_in_facts)} nowhere" + (f", {len(r.common)} on most pages (confirms nothing: {', '.join(r.common)})" if r.common else ""))
        lines.append("")
    if approx:
        lines.append("ROUNDED FIGURES (the sentence says 'about' and a PAGE has a figure within $5 or 0.3%; this approves that figure only, not the sentence; check it is the right place):")
        for r in approx:
            lines.append(f"  {r.where} \"{r.text[:50]}\"")
            for k in r.approx_ok:
                lines.append(f"      {k}  ({r.approx_info.get(k, '')})")
        lines.append("")
    weak = [r for r in results if r.weak]
    if weak:
        lines.append("FOUND ONLY IN A DATA FILE (not confirmed: a lone hit in a big numeric file may be a coincidence; check the page the reader sees):")
        for r in weak:
            lines.append(f"  {r.where}: {r.text}  -> " + ", ".join(f"{n}" + (f" [{r.weak_notes[n]}]" if r.weak_notes.get(n) else "") for n in r.weak))
        lines.append("")
    if show_matches and hits:
        lines.append("WHERE EACH FIGURE WAS FOUND (rounded matches show the fact's own number):")
        for r in hits:
            for n, fl in r.matched.items():
                shown = ", ".join(fl[:4]) + (f" (+{len(fl) - 4} more)" if len(fl) > 4 else "")
                lines.append(f"  {r.where}: {n} -> {shown}")
        lines.append("")
    if stale:
        lines.append(f"FIGURES NOT IN THE FACTS FILES ({len(stale)} sentences: copy may be stale, rounded differently, or invented):")
        for r in stale:
            lines.append(f"  {r.where}: {r.text}  -> not in the facts: {', '.join(r.not_in_facts)}")
        lines.append("")
    if only_facts:
        lines.append("(the claim-candidate lists are hidden in facts mode; add --show-claims to see them)")
        return "\n".join(lines)
    block("NO LEDGER ROW (candidates to log or check):", uncovered)
    block("ROW EXISTS BUT THE SENTENCE GIVES A FIGURE THE ROW DOES NOT (a different figure, or a disputed one; check the row):", differs, "differs")
    block("NUMBER IN NO LEDGER ROW (the text states a figure that appears nowhere in the ledger):", mism, "none")
    block("PARTLY COVERED (a row exists but the sentence says more):", partial)
    if show_covered:
        block("COVERED (best matching row shown):", covered)
    lines.append("This is a candidate finder: it can miss claims and flag non-claims. A person decides.")
    return "\n".join(lines)


def sanity_warnings(results: list[Sentence], input_names: list[str], ledger_path: str | None) -> list[str]:
    """Warn when the ledger may be the wrong one for this text (a wrong-battle ledger gives a plausible but wrong result)."""
    out: list[str] = []
    if not ledger_path:
        return out
    from pathlib import Path as _P
    stem = _P(ledger_path).stem.lower()
    names = " ".join(input_names).lower()
    if stem and names.strip() and stem not in names and not any(tok in names for tok in stem.split("-") if len(tok) > 3):
        out.append(f"WARNING: the ledger is '{_P(ledger_path).name}' but the text comes from {', '.join(input_names)}: "
                   "make sure they are about the same subject.")
    claims = [r for r in results if r.status != "not-a-claim"]
    matched = [r for r in claims if r.status in ("covered", "partial")]
    if len(claims) >= 5 and len(matched) / len(claims) < 0.2:
        out.append(f"WARNING: only {len(matched)} of {len(claims)} claim-like sentences match any row at all: "
                   "is this the right ledger for this text?")
    return out
