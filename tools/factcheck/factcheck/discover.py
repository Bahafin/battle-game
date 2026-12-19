"""Source discovery and locator-profile scanning: the two steps that used to be done by hand for every new text.

discover      find candidate open copies of a work on the hosts the tool is allowed to fetch from (archive.org,
              Project Gutenberg).  Metadata only: nothing is downloaded or ingested.  It marks a candidate as likely
              US public domain by publication year (1929 or earlier), which is a hint to check, never a licence.
profile-scan  try every built-in locator profile on a text and report which one finds the most complete numbering,
              with the gaps it would leave, so you pick a profile (or write a regex) by evidence, not by guessing.
"""
from __future__ import annotations

import json
import re
import urllib.parse
import urllib.request
from dataclasses import dataclass

from .corpus import CorpusError
from .ingest import PROFILES, USER_AGENT, coverage, fetch_url, host_allowed, segment_text


@dataclass
class Candidate:
    host: str
    ident: str
    title: str
    creator: str
    year: str
    ingest_url: str
    likely_pd: bool


def _get(url: str, timeout: int = 40) -> str:
    if not host_allowed(url):
        raise CorpusError(f"host not allowed: {url}")
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return r.read(3_000_000).decode("utf-8", "replace")


def search_archive(query: str, rows: int = 10, max_year: int = 1929) -> list[Candidate]:
    words = [w for w in re.findall(r"[\w'-]+", query) if len(w) > 1]
    if not words:
        return []
    q = " AND ".join(f"(title:{w} OR creator:{w})" for w in words) + " AND mediatype:texts"
    url = ("https://archive.org/advancedsearch.php?q=" + urllib.parse.quote(q) +
           "&fl%5B%5D=identifier&fl%5B%5D=title&fl%5B%5D=creator&fl%5B%5D=year&rows=" + str(rows * 3) + "&output=json")
    docs = json.loads(_get(url))["response"]["docs"]
    out = []
    for d in docs:
        year = str(d.get("year", ""))
        creator = d.get("creator", "")
        creator = ", ".join(creator) if isinstance(creator, list) else str(creator)
        ident = str(d.get("identifier", ""))
        pd = bool(year.isdigit() and int(year) <= max_year)
        out.append(Candidate("archive.org", ident, str(d.get("title", ""))[:90], creator[:40], year,
                             f"https://archive.org/download/{ident}/{ident}_djvu.txt", pd))
    out.sort(key=lambda c: (not c.likely_pd, c.year or "9999"))
    return out[:rows]


def search_gutenberg(query: str, rows: int = 10) -> list[Candidate]:
    html = _get("https://www.gutenberg.org/ebooks/search/?query=" + urllib.parse.quote_plus(query))
    out = []
    for m in re.finditer(r'<li class="booklink">.*?href="/ebooks/(\d+)".*?<span class="title">(.*?)</span>.*?'
                         r'(?:<span class="subtitle">(.*?)</span>)?\s*</span>', html, re.S):
        ident, title, creator = m.group(1), re.sub(r"<[^>]+>", "", m.group(2)).strip(), re.sub(r"<[^>]+>", "", m.group(3) or "").strip().splitlines()[0] if (m.group(3) or "").strip() else ""
        out.append(Candidate("gutenberg.org", ident, re.sub(r"\s+", " ", title)[:90], creator[:40], "",
                             f"https://www.gutenberg.org/cache/epub/{ident}/pg{ident}.txt", True))
        if len(out) >= rows:
            break
    return out


def render_candidates(cands: list[Candidate]) -> str:
    if not cands:
        return "no candidates found"
    lines = []
    for c in cands:
        flag = "likely public domain (check the edition)" if c.likely_pd else "year unknown or after 1929: check the licence"
        lines.append(f"{c.host:14s} {c.ident:34s} {c.year:5s} {c.title} | {c.creator}\n    {flag}\n    {c.ingest_url}")
    lines.append("")
    lines.append("Next: python fc.py profile-scan <url>   (find the locator profile), then ingest-url with --license public-domain "
                 "only after checking the edition and translation.")
    return "\n".join(lines)


def scan_profiles(text: str, top: int = 4) -> list[dict]:
    """Run every built-in profile over the text and rank by how much clean numbering it finds."""
    results = []
    for name, prof in PROFILES.items():
        if name == "plain":
            continue
        try:
            body, stats = segment_text(text, prof["book_re"], prof["section_re"], None, None, prof.get("inline_re"),
                                       prof.get("stop_re"), prof.get("max_skip", 0))
        except Exception:
            continue
        cov = coverage(body)
        sections = sum(c["sections"] for h, c in cov.items() if h or not any(k for k in cov if k))
        books = sorted({h.split(".")[0] for h in cov if h and h.split(".")[0].isdigit()}, key=int)
        missing = sum(len(c["missing"]) for c in cov.values())
        results.append({"profile": name, "sections": sections, "books": len(books), "missing": missing,
                        "skipped": len(stats.get("skipped_numbered_lines", []))})
    results = [r for r in results if r["sections"] > 0]
    results.sort(key=lambda r: (-(r["sections"] - 3 * r["missing"]), r["missing"]))
    return results[:top]


def render_scan(results: list[dict], size: int) -> str:
    if not results:
        return ("No built-in profile found numbered sections in this text.\n"
                "Use --profile plain with --book-re / --section-re, or --granularity whole if the edition has no numbering.")
    lines = [f"Scanned {size:,} characters. Profiles that found numbering (best first):", ""]
    lines.append(f"{'profile':22s} {'sections':>8s} {'books':>6s} {'missing':>8s} {'non-sequential lines':>22s}")
    for r in results:
        lines.append(f"{r['profile']:22s} {r['sections']:>8d} {r['books']:>6d} {r['missing']:>8d} {r['skipped']:>22d}")
    lines += ["", "Pick the profile with many sections and few missing, then check one or two numbers by eye (a stray table of",
              "contents can steal the numbering: use --slice-start with --slice-skip 1).  Start with:",
              f"  python fc.py ingest-url|ingest-file ... --profile {results[0]['profile']}"]
    return "\n".join(lines)


def load_text(target: str) -> str:
    if target.startswith("http"):
        text, _ = fetch_url(target)
        return text
    from pathlib import Path
    from .ingest import read_local
    text, marked = read_local(Path(target))
    return text
