"""Command line interface."""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

from . import __version__
from .corpus import Corpus, CorpusError, Source, corpus_dir
from .ingest import PROFILES, build_source, check_license, coverage, fetch_url, find_pdftotext, read_local, strip_gutenberg
from .ledger import check_ledger, parse_ledger, render_report
from .search import search as do_search
from .search import verify_quote


def _split(v: str | None) -> list[str]:
    return [x.strip() for x in (v or "").split(",") if x.strip()]


def _add_meta_args(p: argparse.ArgumentParser) -> None:
    p.add_argument("--id", required=True, help="source id: lowercase letters, digits, . _ -")
    p.add_argument("--title", default="")
    p.add_argument("--author", default="")
    p.add_argument("--work", default="", help="the work this edition belongs to (lineage is per work)")
    p.add_argument("--edition", default="")
    p.add_argument("--language", default="")
    p.add_argument("--translator", default="")
    p.add_argument("--license", default="", help="public-domain, or a note such as 'copyright: private use'")
    p.add_argument("--derives-from", default="", help="comma list of works/ids this text copies or derives from")
    p.add_argument("--possibly-derives-from", default="", help="comma list of suspected (disputed) sources")
    p.add_argument("--alias", action="append", default=[], help="name used to recognise citations in ledgers "
                   "(repeatable), e.g. --alias Polybius")
    p.add_argument("--notes", default="")
    p.add_argument("--granularity", default="", choices=["", "whole"],
                   help="'whole' for an edition with no usable numbering (any locator inside the work is accepted)")


def _add_locator_args(p: argparse.ArgumentParser) -> None:
    p.add_argument("--profile", choices=sorted(PROFILES), default="plain", help="locator profile for .txt/.html")
    p.add_argument("--book-re", help="regex with one group capturing a book number (arabic or roman)")
    p.add_argument("--section-re", help="regex with one group capturing a section number at line start")
    p.add_argument("--only-books", help="comma list of book numbers to keep, e.g. 3 or 22")
    p.add_argument("--book", help="fixed book number for a single-book text")
    p.add_argument("--max-skip", type=int, default=None, help="tolerate up to N lost section numbers in a row "
                   "(a gap is reported as MISSING and its citations are UNCHECKED)")
    p.add_argument("--english-filter", choices=["greek-script", "stopwords"], default=None,
                   help="for a Greek/English facing-page scan: drop the Greek page (greek-script: lines containing Greek "
                   "letters; stopwords: OCR noise, keep lines with common English words)")
    p.add_argument("--slice-start", help="regex: keep the text from the line this matches (cut one work out of a file)")
    p.add_argument("--slice-end", help="regex: stop before the first line this matches after the start")
    p.add_argument("--slice-skip", type=int, default=0, help="ignore this many earlier matches of --slice-start "
                   "(for example 1 to pass a table of contents)")


def _meta(a, obtained: str, url: str = "") -> dict:
    return dict(id=a.id, title=a.title, author=a.author, work=a.work, edition=a.edition, language=a.language,
                translator=a.translator, license=a.license, derives_from=_split(a.derives_from),
                possibly_derives_from=_split(a.possibly_derives_from), obtained=obtained, url=url,
                aliases=a.alias or ([a.author.split()[-1]] if a.author else []), notes=a.notes,
                granularity=a.granularity)


def _slice(a):
    return (a.slice_start, a.slice_end, a.slice_skip)


def _report_ingest(src, stats) -> None:
    print(f"ingested {src.id}: covers {', '.join(src.covers) or '(no numbered sections)'}; sha256 {src.sha256[:12]}")
    cov = sorted(stats.get("coverage", {}).items())
    if len(cov) > 30:  # section-level texts have hundreds of chapters: summarise, list only the ones with gaps
        gaps = [(h, c) for h, c in cov if c["missing"]]
        print(f"  {len(cov)} divisions, {sum(c['sections'] for _, c in cov)} sections; "
              f"{len(gaps)} divisions with missing numbers")
        for head, c in gaps[:40]:
            print(f"  {head or '(top)'}: MISSING {c['missing'][:20]}")
        cov = []
    for head, c in cov:
        miss = c["missing"]
        print(f"  {head or '(top)'}: {c['sections']} sections, highest {c['max']}"
              + (f", MISSING {miss[:20]}" if miss else ", no gaps"))
    skipped = stats.get("skipped_numbered_lines")
    if skipped:
        print(f"  note: {len(skipped)} numbered lines were not sequential and were treated as text")


def cmd_ingest_file(a) -> int:
    corpus = Corpus()
    path = Path(a.path)
    for w in check_license(a.license, remote=False):
        print("warning:", w)
    text, marked = read_local(path)
    only = {int(x) for x in _split(a.only_books)} or None
    src, stats = build_source(corpus, _meta(a, f"local file {path.name}"), text, a.profile, a.book_re, a.section_re,
                              only, a.book, pages=marked, slice_args=_slice(a), max_skip=a.max_skip, english_filter=a.english_filter)
    _report_ingest(src, stats)
    return 0


def cmd_ingest_url(a) -> int:
    corpus = Corpus()
    check_license(a.license, remote=True)
    text, final = fetch_url(a.url)
    if "gutenberg.org" in final:
        text = strip_gutenberg(text)
    only = {int(x) for x in _split(a.only_books)} or None
    src, stats = build_source(corpus, _meta(a, "downloaded (public-domain text)", final), text, a.profile, a.book_re,
                              a.section_re, only, a.book, slice_args=_slice(a), max_skip=a.max_skip, english_filter=a.english_filter)
    _report_ingest(src, stats)
    return 0


def cmd_add_stub(a) -> int:
    corpus = Corpus()
    corpus.save(Source(**_meta(a, "metadata only (text not in corpus)")))
    print(f"stub {a.id} saved (no text; used for lineage and citation recognition only)")
    return 0


def _parts(s) -> str:
    """Which parts of the work this source holds: books, else the first and last locator, else the whole work."""
    if not s.has_text:
        return "no text (stub)"
    if s.covers:
        return "books " + ",".join(sorted(s.covers, key=lambda c: (len(c), c)))
    locs = [l[3:].strip() for l in (s.path / "text.txt").read_text(encoding="utf-8").splitlines() if l.startswith("@@ ")]
    locs = [l for l in locs if l not in ("0", "front")]
    return f"{locs[0]} to {locs[-1]} ({len(locs)} parts)" if len(locs) > 1 else "whole work, one block"


def cmd_list(a) -> int:
    corpus = Corpus()
    print(f"corpus: {corpus.root}")
    kw = (a.filter or "").lower()
    n = 0
    for sid, s in corpus.sources.items():
        hay = " ".join([sid, s.author, s.title, s.work, s.translator, s.edition, s.notes, " ".join(s.aliases)]).lower()
        if kw and not all(k in hay for k in kw.split()):
            continue
        n += 1
        print(f"  {sid} [{'text' if s.has_text else 'stub'}] {s.author}: {s.title} | {_parts(s)} | license {s.license[:28] or '?'} | "
              f"derives_from {','.join(s.derives_from) or '-'} | possibly {','.join(s.possibly_derives_from) or '-'}")
    if kw and not n:
        print(f"  no source matches {a.filter!r}")
    return 0


def cmd_info(a) -> int:
    corpus = Corpus()
    s = corpus.get(a.id)
    for k, v in s.to_json().items():
        print(f"{k}: {v}")
    if s.has_text:
        cov = coverage((s.path / "text.txt").read_text(encoding="utf-8"))
        for head, c in sorted(cov.items()):
            print(f"sections[{head or '-'}]: {c['sections']} (max {c['max']}, missing {c['missing'][:20]})")
    return 0


def cmd_search(a) -> int:
    corpus = Corpus()
    from .search import summarize
    everything = a.summary
    from .search import variants_of
    from .textutil import norm_words
    phrases = [a.phrase]
    words = norm_words(a.phrase)
    if a.variants and len(words) == 1:  # a name: also search the other spellings found in the corpus
        phrases += variants_of(corpus, words[0], 14)
        print("searching spellings: " + ", ".join(phrases))
    hits = []
    for ph in phrases:
        hits += do_search(corpus, ph, a.source, a.fuzzy, a.context, None, a.locator, a.per_source)
    hits.sort(key=lambda h: -h.score)
    if not everything:
        hits = hits[:a.limit]
    if not hits:
        print("no matches" + ("" if a.fuzzy else " (try --fuzzy)"))
        vocab = corpus.vocabulary()
        missing = [w for w in words if w not in vocab]
        for w in missing:
            alt = variants_of(corpus, w)
            if alt:
                print(f"'{w}' is not in the corpus; similar spellings that are: {', '.join(alt)}  (search again with one of them, or add --variants)")
        return 1
    if not everything:
        for h in hits:
            tag = "" if h.score >= 1.0 else f" ~{h.score:.2f}"
            print(f"[{h.source_id} {h.locator}]{tag} ...{h.context}...")
        print()
    print("hits by source: " + "; ".join(f"{sid} ({n}: {', '.join(locs[:4])})" for sid, n, locs in summarize(hits)[:12]))
    return 0


def cmd_verify_quote(a) -> int:
    corpus = Corpus()
    v = verify_quote(corpus, a.source, a.locator, a.quote)
    print(f"{v.status.upper()}: {v.message}")
    if v.context:
        print(f"  matched: ...{v.context}...")
    for r, sid, loc, ctx in v.near:
        print(f"  near {r:.2f} [{sid} {loc}] ...{ctx}...")
    return 0 if v.ok else (1 if v.definite_failure else 3)


def cmd_check_ledger(a) -> int:
    corpus = Corpus()
    ledger = parse_ledger(Path(a.ledger))
    result = check_ledger(corpus, ledger, strict=a.strict)
    print(render_report(corpus, ledger, result, verbose=a.verbose, only=a.only))
    return 1 if result["counts"]["fail"] else 0


def cmd_find_claims(a) -> int:
    from .claims import analyse, render, sentences_from_file
    ledger = parse_ledger(Path(a.ledger)) if a.ledger else None
    pairs = []
    for f in a.files:
        pairs += sentences_from_file(Path(f), _split(a.json_keys) or None, tables=bool(a.facts))
    from .claims import load_facts
    facts = load_facts(a.facts) if a.facts else None
    results = analyse(pairs, ledger, a.threshold, facts)
    if a.facts:
        import datetime as _dt
        print("Facts files (a figure can differ because a file is an older or newer build than the copy):")
        for f in a.facts:
            fp = Path(f)
            print(f"  {fp.parent.name + '/' if fp.name == 'index.html' else ''}{fp.name}  modified {_dt.date.fromtimestamp(fp.stat().st_mtime)}")
        print()
        import re as _re
        newest = max((Path(f).stat().st_mtime for f in a.facts), default=0)
        for f in a.files:
            if Path(f).suffix.lower() in (".json",):
                continue
            m = _re.search(r"(20\d\d-\d\d-\d\d)", Path(f).read_text(encoding="utf-8", errors="replace")[:3000])
            if m and _dt.date.fromisoformat(m.group(1)) < _dt.date.fromtimestamp(newest):
                print(f"WARNING: {Path(f).name} is dated {m.group(1)}, older than the newest facts file ({_dt.date.fromtimestamp(newest)}): its figures may be stale.")
                print()
    from .claims import sanity_warnings
    import json as _json
    names = [Path(f).stem for f in a.files]
    for f in a.files:
        if Path(f).suffix.lower() == ".json":
            try:
                d = _json.loads(Path(f).read_text(encoding="utf-8"))
                names += [str(d[k]) for k in ("id", "name", "title") if isinstance(d, dict) and k in d]
            except (OSError, ValueError):
                pass
    warns = sanity_warnings(results, names, a.ledger)
    for w in warns:
        print(w)
    if warns:
        print()
    print(render(results, show_covered=a.show_covered, show_matches=a.show_matches,
                 only_facts=bool(a.facts) and not a.show_claims))
    return 1 if (a.strict and any(r.status == "uncovered" for r in results)) else 0


def cmd_selftest(a) -> int:
    from .selftest import TYPES, render, run
    rep = run(Corpus(), a.per_type, a.seed, a.source)
    print(render(rep))
    return 0 if all(rep.missed(k) == 0 for k in TYPES) else 1


def cmd_discover(a) -> int:
    from .discover import render_candidates, search_archive, search_gutenberg
    cands = []
    if a.host in ("all", "gutenberg"):
        try:
            cands += search_gutenberg(a.query, a.limit)
        except Exception as e:
            print(f"gutenberg search failed: {e}", file=sys.stderr)
    if a.host in ("all", "archive"):
        try:
            cands += search_archive(a.query, a.limit, a.max_year)
        except Exception as e:
            print(f"archive.org search failed: {e}", file=sys.stderr)
    print(render_candidates(cands))
    return 0 if cands else 1


def cmd_profile_scan(a) -> int:
    from .discover import load_text, render_scan, scan_profiles
    text = load_text(a.target)
    if a.slice_start:
        from .ingest import slice_text
        text = slice_text(text, a.slice_start, a.slice_end, a.slice_skip)
    print(render_scan(scan_profiles(text), len(text)))
    return 0


def cmd_numbers(a) -> int:
    from .numbers import numbers_near, render as render_numbers
    found = numbers_near(Corpus(), a.phrase, a.source, a.locator, a.window, a.min, a.drop_years)
    print(render_numbers(found, a.phrase, not a.brief))
    return 0 if found else 1


def cmd_eval(a) -> int:
    from .evals import load_cases, render, run_all
    results = run_all(Corpus(), load_cases(Path(a.cases) if a.cases else None))
    print(render(results))
    return 1 if any(r.outcome == "fail" for r in results) else 0


def cmd_mcp(a) -> int:
    from .mcp_server import serve
    return serve()


def cmd_doctor(a) -> int:
    import importlib.util
    d = corpus_dir()
    print(f"corpus dir: {d} ({'exists' if d.exists() else 'missing; created on first ingest'})")
    print("override with env var FACTCHECK_CORPUS")
    exe = find_pdftotext()
    print(f"pdftotext: {exe or 'NOT FOUND'}")
    print(f"PyMuPDF: {'installed' if importlib.util.find_spec('fitz') else 'not installed'}")
    if not exe and not importlib.util.find_spec("fitz"):
        print("PDF ingest unavailable: install poppler (pdftotext) or `pip install pymupdf`")
    return 0


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(prog="factcheck", description="Offline fact-check support for battle ledgers.")
    p.add_argument("--version", action="version", version=__version__)
    sub = p.add_subparsers(dest="cmd", required=True)

    s = sub.add_parser("ingest-file", help="ingest a local .txt/.pdf/.epub/.html file")
    s.add_argument("path")
    _add_meta_args(s)
    _add_locator_args(s)
    s.set_defaults(fn=cmd_ingest_file)

    s = sub.add_parser("ingest-url", help="fetch a public-domain plain-text source (allowlisted hosts only)")
    s.add_argument("url")
    _add_meta_args(s)
    _add_locator_args(s)
    s.set_defaults(fn=cmd_ingest_url)

    s = sub.add_parser("add-stub", help="register a source without text (lineage and aliases only)")
    _add_meta_args(s)
    s.set_defaults(fn=cmd_add_stub)

    s = sub.add_parser("list", help="list corpus sources (--filter keyword narrows by author, title, work, translator or notes)")
    s.add_argument("--filter", help="keep sources whose id, author, title, work, translator, edition or notes contain all these words")
    s.set_defaults(fn=cmd_list)
    s = sub.add_parser("info", help="show one source's metadata and coverage")
    s.add_argument("id")
    s.set_defaults(fn=cmd_info)

    s = sub.add_parser("search", help="phrase search (normalised exact; --fuzzy for near matches)")
    s.add_argument("phrase")
    s.add_argument("--source", action="append", help="limit to a source id (repeatable)")
    s.add_argument("--fuzzy", action="store_true")
    s.add_argument("--context", type=int, default=12, help="words of context each side")
    s.add_argument("--limit", type=int, default=20)
    s.add_argument("--locator", help="keep only hits inside this part, e.g. 15 or 3.113 (a locator prefix)")
    s.add_argument("--per-source", type=int, help="keep at most N hits from any one source")
    s.add_argument("--summary", action="store_true", help="only list which sources and locators have hits (all of them)")
    s.add_argument("--variants", action="store_true", help="for a one-word query (a name), also search the other spellings found in the corpus (Kutuzov, Kutusoff, Koutousoff)")
    s.set_defaults(fn=cmd_search)

    s = sub.add_parser("verify-quote", help="check that a quote appears at source+locator")
    s.add_argument("source")
    s.add_argument("locator", help="where it should be: 3.113, p.12, ch.4; for a whole-work source with no numbering any value works (use 0); `fc.py list` shows what each source holds")
    s.add_argument("quote")
    s.set_defaults(fn=cmd_verify_quote)

    s = sub.add_parser("check-ledger", help="lint a claim ledger against the corpus")
    s.add_argument("ledger")
    s.add_argument("--strict", action="store_true", help="fail ATTESTED rows with only one recognised source")
    s.add_argument("-v", "--verbose", action="store_true")
    s.add_argument("--only", choices=["fail", "unchecked", "warn", "ok"], help="list only rows with this status")
    s.set_defaults(fn=cmd_check_ledger)

    s = sub.add_parser("find-claims", help="find factual-sounding sentences in a text that have no ledger row")
    s.add_argument("files", nargs="+", help=".txt, .md or .json files of prose (JSON: every string value)")
    s.add_argument("--ledger", help="the ledger .md to compare against (omit to just list claim-like sentences)")
    s.add_argument("--json-keys", help="comma list: only JSON strings whose path contains one of these words")
    s.add_argument("--threshold", type=int, default=2, help="claim-likeness score needed (default 2)")
    s.add_argument("--show-covered", action="store_true")
    s.add_argument("--show-claims", action="store_true", help="with --facts: also list the claim-like sentences (hidden by default in facts mode)")
    s.add_argument("--show-matches", action="store_true", help="with --facts: list which facts file each figure was found in")
    s.add_argument("--facts", action="append", help="a file whose figures the text may state (JSON, CSV, HTML or text; repeatable): "
                   "any other figure in the text is reported (copy that drifted from the data)")
    s.add_argument("--strict", action="store_true", help="exit 1 if any claim-like sentence has no row")
    s.set_defaults(fn=cmd_find_claims)

    s = sub.add_parser("selftest", help="mechanical accuracy test of verify-quote: real passages, damaged citations, seeded")
    s.add_argument("--per-type", type=int, default=20, help="cases of each type (default 20)")
    s.add_argument("--seed", type=int, default=1)
    s.add_argument("--source", action="append", help="limit to a source id (repeatable)")
    s.set_defaults(fn=cmd_selftest)

    s = sub.add_parser("numbers", help="list the figures the sources give next to a phrase, side by side (a first step to spotting disagreements)")
    s.add_argument("phrase")
    s.add_argument("--source", action="append", help="limit to a source id (repeatable)")
    s.add_argument("--locator", help="keep only this part, e.g. 3 or 3.113")
    s.add_argument("--window", type=int, default=10, help="words each side of the phrase to look in (default 10)")
    s.add_argument("--min", type=int, default=10, help="ignore figures below this (default 10)")
    s.add_argument("--drop-years", action="store_true", help="hide figures between 100 and 2100 (they may be years, but also real counts like 1,500)")
    s.add_argument("--brief", action="store_true", help="no passage text, only figures and the by-source summary")
    s.set_defaults(fn=cmd_numbers)

    s = sub.add_parser("discover", help="find candidate open copies of a work (archive.org, Gutenberg); metadata only")
    s.add_argument("query", help='author and title words, e.g. "plutarch lives perrin"')
    s.add_argument("--host", choices=["all", "archive", "gutenberg"], default="all")
    s.add_argument("--limit", type=int, default=8)
    s.add_argument("--max-year", type=int, default=1929, help="mark editions up to this year as likely public domain (US: 1929)")
    s.set_defaults(fn=cmd_discover)

    s = sub.add_parser("profile-scan", help="try every locator profile on a text (file or allowed URL) and rank them")
    s.add_argument("target")
    s.add_argument("--slice-start")
    s.add_argument("--slice-end")
    s.add_argument("--slice-skip", type=int, default=0)
    s.set_defaults(fn=cmd_profile_scan)

    s = sub.add_parser("eval", help="run the known-error benchmark (evals/known_errors.json) against this corpus")
    s.add_argument("--cases", help="a different cases file")
    s.set_defaults(fn=cmd_eval)

    s = sub.add_parser("mcp", help="run a read-only MCP server on stdio (search, verify_quote, check_ledger)")
    s.set_defaults(fn=cmd_mcp)

    s = sub.add_parser("doctor", help="show corpus location and PDF tooling")
    s.set_defaults(fn=cmd_doctor)
    return p


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)
    try:
        return args.fn(args)
    except (CorpusError, FileNotFoundError) as e:
        print(f"error: {e}", file=sys.stderr)
        return 2
