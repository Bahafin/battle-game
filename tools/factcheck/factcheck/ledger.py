"""Ledger linter: parse claim-ledger markdown tables and check citations against the corpus."""
from __future__ import annotations

import re
from dataclasses import dataclass, field
from pathlib import Path

from .corpus import Corpus
from .search import locator_status, parse_locator_list, verify_quote
from .textutil import norm_words, split_ellipsis

TAGS = ("ATTESTED", "DEBATED", "INFERENCE", "SCENARIO", "UNVERIFIED")
_TAG_RE = re.compile(r"\b(" + "|".join(TAGS) + r")\b")
_QUOTE = re.compile(r"[\"“]([^\"“”]{3,}?)[\"”]\s*\(\s*([a-z0-9][a-z0-9._-]*)\s*,\s*([^)]+?)\s*\)")
_QUOTE_LINE_ROW = re.compile(r"^>\s*(?:\[row\s+([\w-]+)\]|row\s+([\w-]+):)\s*(.*)$", re.I)
_LOC = re.compile(r"(?<![\d.,])\d{1,3}(?:\.\d{1,3}){1,3}(?:\s*[-–—]\s*\d{1,3}(?:\.\d{1,3})?)?(?![\d])")
_INLINE_QUOTE = re.compile(r"[\"“]([^\"“”]{12,}?)[\"”]")
_UNKNOWN_MENTION = re.compile(r"\b([A-Z][a-z]{3,})\s*(?:\([^)]*\)\s*)?,?\s*(?:[A-Z][a-z.]*\s*)?\d{1,3}\.\d{1,3}")
_NOT_SOURCES = {"Row", "Round", "Rows", "Section", "Sections", "Chapter", "Wikipedia"}

# [single-witness: reason]: the ledger itself says only one witness survives (common for ancient events)
_SINGLE_WITNESS = re.compile(r"\[\s*single[- ]witness\s*(?::\s*([^\]]*))?\]", re.I)

FAMILIES = {"claude": "claude", "sonnet": "claude", "opus": "claude", "haiku": "claude", "anthropic": "claude",
            "gpt": "openai", "openai": "openai", "chatgpt": "openai", "gemini": "google", "llama": "meta",
            "mistral": "mistral"}


@dataclass
class Finding:
    level: str  # fail | warn | unchecked | info
    text: str


@dataclass
class Cite:
    source_id: str
    locators: list[str]
    origin: str = "cell"  # cell | quote


@dataclass
class Row:
    rid: str
    tag: str
    line: int
    sources_cell: str
    claim: str = ""
    quotes: list[tuple[str, str, str]] = field(default_factory=list)  # (quote, source id, locator)
    findings: list[Finding] = field(default_factory=list)
    single_witness: str | None = None  # None: no marker; "": marker without a reason; else the reason
    cells: dict[str, str] = field(default_factory=dict)  # every cell by lower-case header (claim finder uses claim/value/where)

    @property
    def status(self) -> str:
        for lv in ("fail", "unchecked", "warn"):
            if any(f.level == lv for f in self.findings):
                return lv
        return "ok"


def split_cells(line: str) -> list[str]:
    cells, buf, tick = [], [], False
    i = 0
    while i < len(line):
        ch = line[i]
        if ch == "\\" and i + 1 < len(line) and line[i + 1] == "|":
            buf.append("|")
            i += 2
            continue
        if ch == "`":
            tick = not tick
        if ch == "|" and not tick:
            cells.append("".join(buf).strip())
            buf = []
        else:
            buf.append(ch)
        i += 1
    cells.append("".join(buf).strip())
    if cells and cells[0] == "":
        cells = cells[1:]
    if cells and cells[-1] == "":
        cells = cells[:-1]
    return cells


@dataclass
class Ledger:
    path: str
    rows: list[Row]
    free_quotes: list[tuple[int, str, str, str]]  # (line, quote, source id, locator)
    author_models: list[str]
    reviewer_models: list[str]


def parse_ledger(path: Path) -> Ledger:
    lines = path.read_text(encoding="utf-8").splitlines()
    rows: list[Row] = []
    by_id: dict[str, Row] = {}
    free: list[tuple[int, str, str, str]] = []
    row_quote_lines: list[tuple[int, str, str]] = []  # (line, row id, text)
    i = 0
    while i < len(lines):
        line = lines[i]
        if line.lstrip().startswith("|") and i + 1 < len(lines) and re.match(r"^\s*\|[\s:|-]+\|\s*$", lines[i + 1]):
            header = [h.lower() for h in split_cells(line)]
            tag_i = next((k for k, h in enumerate(header) if h == "tag" or h.startswith("tag")), None)
            src_i = next((k for k, h in enumerate(header) if h.startswith("source")), None)
            quote_i = next((k for k, h in enumerate(header) if h.startswith("quote")), None)
            claim_i = 1 if len(header) > 1 else 0
            i += 2
            if tag_i is None or src_i is None:
                while i < len(lines) and lines[i].lstrip().startswith("|"):
                    i += 1
                continue
            while i < len(lines) and lines[i].lstrip().startswith("|"):
                cells = split_cells(lines[i])
                if len(cells) > max(tag_i, src_i):
                    m = _TAG_RE.search(cells[tag_i])
                    row = Row(rid=cells[0], tag=m.group(1) if m else "", line=i + 1, sources_cell=cells[src_i],
                              claim=cells[claim_i] if claim_i < len(cells) else "")
                    if quote_i is not None and quote_i < len(cells):
                        for q, sid, loc in _QUOTE.findall(cells[quote_i]):
                            row.quotes.append((q, sid, loc))
                    row.cells = {header[k]: cells[k] for k in range(min(len(header), len(cells)))}
                    sw = _SINGLE_WITNESS.search(lines[i])
                    if sw:
                        row.single_witness = (sw.group(1) or "").strip()
                    rows.append(row)
                    by_id.setdefault(row.rid, row)
                i += 1
            continue
        m = _QUOTE_LINE_ROW.match(line)
        if m:
            row_quote_lines.append((i + 1, m.group(1) or m.group(2), m.group(3)))
        elif re.match(r"^>\s*[\"“]", line):
            for q, sid, loc in _QUOTE.findall(line):
                free.append((i + 1, q, sid, loc))
        i += 1
    for ln, rid, text in row_quote_lines:
        found = _QUOTE.findall(text)
        if rid in by_id:
            by_id[rid].quotes.extend(found)
        else:
            for q, sid, loc in found:
                free.append((ln, q, sid, loc))
    full = "\n".join(lines)
    author = re.findall(r"Checked by:\s*([^.(\n]+)", full)
    reviewers = re.findall(r"Reviewer\s*/\s*model:\s*([^\n]+)", full)
    reviewers += re.findall(r"[Ii]ndependent (?:review|pass|reviewer)[^\n(]*\(([^)\n]*)\)", full)
    return Ledger(str(path), rows, free, author, reviewers)


def family_of(text: str) -> str | None:
    low = text.lower()
    for key, fam in FAMILIES.items():
        if re.search(r"\b" + key, low):
            return fam
    return None


def _strip_md(s: str) -> str:
    return re.sub(r"[*_`]", "", s)


def _drop_parens(s: str) -> str:
    prev = None
    while prev != s:
        prev = s
        s = re.sub(r"\([^()]*\)", " ", s)
    return s


def alias_pattern(corpus: Corpus):
    names: dict[str, list[str]] = {}  # alias -> every source that uses it (several editions share "Herodotus")
    for sid, src in corpus.sources.items():
        for a in src.aliases:
            names.setdefault(a.lower(), []).append(sid)
    if not names:
        return None, names
    pat = re.compile(r"\b(" + "|".join(re.escape(n) for n in sorted(names, key=len, reverse=True)) + r")\b", re.I)
    return pat, names


def extract_cites(corpus: Corpus, cell: str) -> tuple[list[Cite], list[str]]:
    """Cites need an alias followed by at least one locator; a bare mention is not a citation."""
    text = _strip_md(cell)
    pat, names = alias_pattern(corpus)
    cites: list[Cite] = []
    mentions: list[str] = []
    unresolved: set[str] = set()
    if pat:
        ms = list(pat.finditer(text))
        for k, m in enumerate(ms):
            end = ms[k + 1].start() if k + 1 < len(ms) else len(text)
            region = text[m.end():end]
            region = region.split(";")[0]
            region = _drop_parens(region)
            # one capitalised work title right after the alias ("Plutarch Fabius 16.1") is part of the citation
            tm = re.match(r"^\s*,?\s*([A-Z][a-z]{2,})\.?(?=\s+\d)", region)
            work_title = tm.group(1) if tm else ""
            region = re.sub(r"^\s*,?\s*[A-Z][a-z]{2,}\.?(?=\s+\d)", " ", region)
            other = re.search(r"[A-Z][a-z]{3,}", region)  # another (unrecognised) source name starts here
            if other:
                region = region[: other.start()]
            locs = []
            for lm in _LOC.finditer(region):
                loc = re.sub(r"\s+", "", lm.group(0)).replace("–", "-").replace("—", "-")
                loc = re.sub(r"-(\d+)\.(\d+)$", lambda x: "-" + x.group(2), loc)
                if not loc.startswith("0."):
                    locs.append(loc)
            cands = names[m.group(1).lower()]
            # choose the corpus source that covers this locator when several share an alias
            if locs:
                sid = _pick(corpus, cands, locs[0], work_title)
                if sid is None:
                    # several sources share the alias and the citation does not say which: never guess
                    unresolved.add(f"{m.group(1)} {work_title}".strip() + f" {locs[0]}")
                else:
                    cites.append(Cite(sid, locs))
            else:
                mentions.append(cands[0])
    unknown = set()
    for m in _UNKNOWN_MENTION.finditer(text):
        name = m.group(1)
        if name in _NOT_SOURCES or (pat and pat.fullmatch(name)):
            continue
        unknown.add(name)
    unknown |= {f"{u} (ambiguous: which edition or Life?)" for u in unresolved}
    return cites, sorted(unknown)


def _pick(corpus: Corpus, cands: list[str], loc: str, title: str = "") -> str | None:
    """Among sources sharing an alias, take the one that covers the locator; if the citation names a work
    ("Plutarch, Fabius 16.1") prefer the source whose id, title or aliases mention that work."""
    from .corpus import top_level
    ok = []
    for sid in cands:
        s = corpus.sources[sid]
        if not s.covers or top_level(loc) in s.covers:
            ok.append(sid)
    with_text = [sid for sid in ok if corpus.sources[sid].has_text]
    if with_text:  # a source we can read beats a metadata-only stub that shares its alias
        ok = with_text
    if len(ok) == 1:
        return ok[0]
    # two translations of one work share the alias (Dryden whole-Life v Perrin with chapters): the one with
    # chapter numbers is the more precise check
    finer = [sid for sid in ok if corpus.sources[sid].granularity != "whole"]
    if len(finer) == 1 and len(finer) < len(ok):
        return finer[0]
    if title:
        t = title.lower()
        named = [sid for sid in ok if t in " ".join([sid, corpus.sources[sid].title, corpus.sources[sid].work,
                                                      *corpus.sources[sid].aliases]).lower()]
        if len(named) > 1:  # two translations of the same Life: the one with chapter numbers is the more precise check
            finer = [sid for sid in named if corpus.sources[sid].granularity != "whole"]
            if len(finer) == 1:
                named = finer
        if len(named) == 1:
            return named[0]
    # several editions of the SAME work (for example Shilleto, Jones and Perseus Pausanias): any of them can
    # answer "does this section exist", so take the one that numbers the cited locator exactly.  Different
    # works that share an alias are never guessed between.
    if ok and len({corpus.sources[sid].work or sid for sid in ok}) == 1:
        from .search import is_coarse, locator_status
        exact = [sid for sid in ok if locator_status(corpus.sources[sid], loc) == "ok"
                 and not is_coarse(corpus.sources[sid], loc)]
        return sorted(exact or ok)[0]
    return None


def check_row(corpus: Corpus, row: Row, strict: bool = False, ledger_sources: set[str] | None = None) -> None:
    F = row.findings
    cites, unknown = extract_cites(corpus, row.sources_cell)
    # explicit quotes
    for q, sid, loc in row.quotes:
        if sid not in corpus.sources:
            F.append(Finding("unchecked", f"quote cites source id {sid!r} which is not in the corpus"))
            cites.append(Cite(sid, [loc], "quote"))
            continue
        v = verify_quote(corpus, sid, loc, q)
        snippet = q if len(q) < 60 else q[:57] + "..."
        if v.status == "verified":
            F.append(Finding("info", f'quote "{snippet}" verified at {sid} {loc}'))
        elif v.definite_failure:
            F.append(Finding("fail", f'quote "{snippet}" ({sid}, {loc}): {v.message}'))
        elif v.status == "near":
            F.append(Finding("warn", f'quote "{snippet}" ({sid}, {loc}): {v.message}'))
        else:
            F.append(Finding("unchecked", f'quote "{snippet}" ({sid}, {loc}): {v.message}'))
        cites.append(Cite(sid, [loc], "quote"))
    # locator existence for cell citations
    for c in cites:
        if c.origin != "cell" or c.source_id not in corpus.sources:
            continue
        src = corpus.sources[c.source_id]
        if not src.has_text:
            F.append(Finding("unchecked", f"cites {c.source_id} {', '.join(c.locators)}: metadata-only stub, "
                                          "the text is not in the corpus"))
            continue
        for loc in c.locators:
            st = locator_status(src, loc)
            if st == "missing":
                F.append(Finding("fail", f"cites {c.source_id} {loc}: no such section in the ingested text "
                                         f"(misattributed or mistyped locator)"))
            elif st == "unchecked" and src.has_text and any(p in src.known_gaps for p in parse_locator_list(loc)):
                F.append(Finding("unchecked", f"cites {c.source_id} {loc}: a section this edition's typing lost "
                                              "(known gap); its text sits in a neighbouring section"))
            elif st == "unchecked" and src.has_text:
                F.append(Finding("unchecked", f"cites {c.source_id} {loc}: outside ingested range "
                                              f"({', '.join(src.covers) or '?'})"))
    # inline quoted phrases in the sources cell: informational, translations differ
    ids = sorted({c.source_id for c in cites if c.source_id in corpus.sources})
    text_ids = [i for i in ids if corpus.sources[i].has_text]
    for m in _INLINE_QUOTE.finditer(row.sources_cell):
        q = m.group(1)
        frags = [norm_words(f) for f in split_ellipsis(q)]
        if sum(len(f) for f in frags) < 3:
            continue
        hit = None
        for sid in text_ids:
            idx = corpus.sources[sid].index()
            if all(idx.find_exact(f) for f in frags if f):
                hit = sid
                break
        if hit:
            F.append(Finding("info", f'inline quote "{q[:50]}" found in {hit}'))
            continue
        other = None
        # a short generic phrase ("in full force") turns up by chance in a large corpus, so the
        # "found in a different source" warning needs at least 5 words
        for oid, o in corpus.sources.items():
            if sum(len(f) for f in frags) < 5:
                break
            if ledger_sources is not None and oid not in ledger_sources:
                continue  # only sources this ledger cites somewhere can be a plausible misattribution
            if (o.has_text and oid not in text_ids and o.may_contain([w for f in frags for w in f])
                    and all(o.index().find_exact(f) for f in frags if f)):
                other = oid
                break
        if other:
            F.append(Finding("warn", f'inline quote "{q[:50]}" is not in the cited source(s) but IS in {other} '
                                     "(possible misattribution)"))
        elif text_ids:
            F.append(Finding("info", f'inline quote "{q[:50]}" not found in cited corpus text '
                                     "(different translation or language?)"))
    # independence for ATTESTED rows
    if row.tag == "ATTESTED":
        known = sorted({c.source_id for c in cites if c.source_id in corpus.sources})
        if not known:
            F.append(Finding("unchecked", "ATTESTED: no citation to a corpus source was recognised. Cite as the source's alias then a "
                                          "locator in the Sources cell (\"Polybius 3.116\", \"Livy 22.51\"), or add a Quote column entry "
                                          "\"words\" (source-id, locator); a source with no section numbers needs the Quote form "
                                          "(use locator 0). `fc.py list` shows each source's id and parts."))
        else:
            groups = corpus.lineage_groups(known)
            weak = corpus.lineage_groups(known, weak=True)
            ind: Finding | None = None  # the independence verdict, which a single-witness marker may accept
            if len(groups) >= 2:
                if len(weak) < 2:
                    ind = Finding("warn", "ATTESTED: " + ", ".join(known) + " are independent only if the "
                                  "disputed derivation is rejected (possibly_derives_from links them)")
            elif len(known) >= 2:
                ind = Finding("fail", "ATTESTED but NOT independent: " + ", ".join(known) +
                              " share one lineage, so they count once")
            elif unknown:
                F.append(Finding("unchecked", f"ATTESTED: only {known[0]} is in the corpus; also cited but not in "
                                              f"corpus: {', '.join(unknown)}"))
            else:
                ind = Finding("fail" if strict else "warn",
                              f"ATTESTED: only one source recognised ({known[0]}); a second independent source "
                              "is required (or the row cites it without a parsable locator)")
            if ind is not None:
                if row.single_witness is None:
                    F.append(ind)
                elif row.single_witness == "":
                    F.append(Finding("warn", "single-witness marker has no reason: write "
                                             "[single-witness: why only one witness survives]"))
                    F.append(ind)
                else:
                    F.append(Finding("info", f"single witness accepted by the ledger ({row.single_witness}); "
                                             f"the tool would otherwise report: {ind.text}"))
    return None


def check_ledger(corpus: Corpus, ledger: Ledger, strict: bool = False) -> dict:
    cited: set[str] = set()
    for row in ledger.rows:
        cs, _ = extract_cites(corpus, row.sources_cell)
        cited.update(c.source_id for c in cs)
        cited.update(sid for _, sid, _ in row.quotes)
    for row in ledger.rows:
        check_row(corpus, row, strict, cited)
    free_findings: list[tuple[int, Finding]] = []
    for ln, q, sid, loc in ledger.free_quotes:
        if sid not in corpus.sources:
            free_findings.append((ln, Finding("unchecked", f"quote cites source id {sid!r} not in the corpus")))
            continue
        v = verify_quote(corpus, sid, loc, q)
        lv = "info" if v.ok else "fail" if v.definite_failure else "warn" if v.status == "near" else "unchecked"
        free_findings.append((ln, Finding(lv, f'quote "{q[:50]}" ({sid}, {loc}): {v.message}')))
    notes: list[Finding] = []
    if ledger.reviewer_models:
        a = {family_of(x) for x in ledger.author_models} - {None}
        r = {family_of(x) for x in ledger.reviewer_models} - {None}
        if a and r and r <= a:
            notes.append(Finding("warn", "same model family wrote and reviewed this ledger "
                                         f"({', '.join(sorted(a))}); an independent review should use another "
                                         "family or a human"))
    else:
        notes.append(Finding("info", "no independent reviewer recorded in the ledger"))
    counts = {"fail": 0, "unchecked": 0, "warn": 0, "ok": 0}
    for r in ledger.rows:
        counts[r.status] += 1
    counts["fail"] += sum(1 for _, f in free_findings if f.level == "fail")
    single = [r.rid for r in ledger.rows if any(f.text.startswith("single witness accepted") for f in r.findings)]
    return {"counts": counts, "free": free_findings, "notes": notes, "single_witness": single}


def unchecked_reason(text: str) -> str:
    t = text.lower()
    if "no citation to a corpus source was recognised" in t:
        return "no citation recognised (cite as alias + locator, or add a Quote entry)"
    if "stub" in t:
        return "cited source is a stub (its text is not in the corpus)"
    if "outside ingested range" in t or "outside the ingested" in t:
        return "locator outside the part of the source that is ingested"
    if "typing lost" in t or "known gap" in t:
        return "section lost in the edition's typing (known gap)"
    if "ambiguous" in t:
        return "citation ambiguous between editions or works"
    if "also cited but not in corpus" in t:
        return "a second cited source is not in the corpus"
    if "not in the corpus" in t:
        return "a quoted source id is not in the corpus"
    return "other"


def render_report(corpus: Corpus, ledger: Ledger, result: dict, verbose: bool = False, only: str | None = None) -> str:
    out = [f"Ledger check: {ledger.path}", f"Corpus: {corpus.root} ({len(corpus.sources)} sources: "
           f"{', '.join(sorted(corpus.sources)) or 'none'})", ""]
    mark = {"fail": "FAIL", "unchecked": "UNCHECKED", "warn": "WARN", "info": "ok", "ok": "ok"}
    for r in ledger.rows:
        if only and r.status != only:
            continue
        if r.status == "ok" and not verbose and not only:
            continue
        out.append(f"Row {r.rid} [{r.tag or 'no tag'}] (line {r.line}): {mark[r.status]}")
        for f in r.findings:
            if f.level == "info" and not verbose:
                continue
            out.append(f"    {mark[f.level]}: {f.text}")
    for ln, f in result["free"]:
        if f.level != "info" or verbose:
            out.append(f"Line {ln}: {mark[f.level]}: {f.text}")
    for f in result["notes"]:
        if f.level != "info" or verbose:
            out.append(f"Note: {mark[f.level]}: {f.text}")
    reasons: dict[str, int] = {}
    for r in ledger.rows:
        if r.status == "unchecked":
            for why in {unchecked_reason(f.text) for f in r.findings if f.level == "unchecked"}:
                reasons[why] = reasons.get(why, 0) + 1
    if reasons:
        out += ["", "UNCHECKED rows by reason (a row can have more than one; list them with --only unchecked):"]
        out += [f"  {n:3d}  {why}" for why, n in sorted(reasons.items(), key=lambda kv: -kv[1])]
    c = result["counts"]
    if result.get("single_witness"):
        out += ["", "Single-witness rows accepted by the ledger (not hidden): " + ", ".join(result["single_witness"])]
    out += ["", f"Rows checked: {len(ledger.rows)}  FAIL: {c['fail']}  UNCHECKED: {c['unchecked']}  "
                f"WARN: {c['warn']}  nothing flagged: {c['ok']}",
            "Exit code is nonzero only for FAIL (definite failures)."]
    return "\n".join(out)
