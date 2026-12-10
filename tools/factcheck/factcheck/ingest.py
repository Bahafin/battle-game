"""Ingest plain text, PDF, EPUB, or public-domain URLs into the corpus.

Everything read here is untrusted data: it is decoded, stored as text, and never executed.
"""
from __future__ import annotations

import hashlib
import io
import re
import shutil
import subprocess
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from datetime import datetime, timezone
from html.parser import HTMLParser
from pathlib import Path

from .corpus import MARKER, PD_LICENSES, Corpus, CorpusError, Source

MAX_BYTES = 40 * 1024 * 1024
ALLOWED_HOSTS = ("gutenberg.org", "perseus.tufts.edu", "wikisource.org", "archive.org")
USER_AGENT = "factcheck-tool/0.1 (internal research; public-domain texts only)"

_ROMAN = {"I": 1, "V": 5, "X": 10, "L": 50, "C": 100, "D": 500, "M": 1000}


def roman_to_int(s: str) -> int:
    s = s.upper()
    if s.isdigit():
        return int(s)
    total = 0
    for i, ch in enumerate(s):
        v = _ROMAN[ch]
        total += -v if i + 1 < len(s) and _ROMAN[s[i + 1]] > v else v
    return total


# Locator profiles: how to find books and numbered sections in a plain text.
PROFILES = {
    "plain": {"book_re": None, "section_re": None},
    # Gutenberg Polybius (Shuckburgh): "BOOK III" on its own line; chapters start "+107.+ "
    "polybius-shuckburgh": {"book_re": r"^BOOK ([IVXLC]+)\s*$", "section_re": r"^\s*\+(\d+)\.\+\s*"},
    # Gutenberg Livy (Roberts): "BOOK XXII." on its own line; chapters start "43. "
    # (some chapter numbers also appear glued to the end of the previous paragraph: "...compliance.43. Hannibal")
    "livy-gutenberg": {"book_re": r"^BOOK ([IVXLC]+)\.?\s*$", "section_re": r"^\s*(\d+)\.\s+(?=\S)",
                       "inline_re": r"(?<=[.;:!?\"”])(\d{1,3})\.\s+(?=[A-Z“\"])"},
    "numbered-sections": {"book_re": None, "section_re": r"^\s*(\d+)\.\s+(?=\S)"},
}


def segment_text(raw: str, book_re: str | None, section_re: str | None, only_books: set[int] | None = None,
                 fixed_book: str | None = None, inline_re: str | None = None) -> tuple[str, dict]:
    """Insert '@@ <locator>' markers.  Section numbers must run sequentially (1, 2, 3 ...) within a
    book so that stray numbered lines cannot create false markers.  Returns (text, stats)."""
    bre = re.compile(book_re) if book_re else None
    sre = re.compile(section_re) if section_re else None
    ire = re.compile(inline_re) if inline_re else None
    out: list[str] = []
    book = fixed_book
    last = 0
    started = fixed_book is not None or bre is None
    skipped_numbers: list[tuple[str, int]] = []
    if started:
        out.append(f"{MARKER}{book + '.' if book else ''}0")
    for line in raw.splitlines():
        if line.startswith(MARKER):  # neutralise lookalike markers from untrusted text
            line = " " + line
        if bre:
            m = bre.match(line)
            if m:
                book = str(roman_to_int(m.group(1)))
                last = 0
                started = True
                if only_books is None or int(book) in only_books:
                    out.append(f"{MARKER}{book}.0")
                continue
        if not started:
            continue
        if only_books is not None and (book is None or int(book) not in only_books):
            continue
        if sre:
            m = sre.match(line)
            if m:
                n = int(m.group(1))
                if n == last + 1:
                    last = n
                    out.append(f"{MARKER}{book + '.' if book else ''}{n}")
                    line = line[m.end():]
                else:
                    skipped_numbers.append((book or "", n))
        while ire:
            hit = next((im for im in ire.finditer(line) if int(im.group(1)) == last + 1), None)
            if not hit:
                break
            out.append(line[: hit.start()])
            last += 1
            out.append(f"{MARKER}{book + '.' if book else ''}{last}")
            line = line[hit.end():]
        out.append(line)
    return "\n".join(out) + "\n", {"skipped_numbered_lines": skipped_numbers}


def coverage(text: str) -> dict[str, dict]:
    """Per top-level part: number of sections, highest number, and missing numbers."""
    locs = [l[len(MARKER):].strip() for l in text.splitlines() if l.startswith(MARKER)]
    parts: dict[str, set[int]] = {}
    for loc in locs:
        if loc.split(".")[-1].isdigit():
            head, num = (loc.rsplit(".", 1) if "." in loc else ("", loc))
            parts.setdefault(head, set()).add(int(num))
    res = {}
    for head, nums in parts.items():
        real = {n for n in nums if n > 0}
        top = max(real) if real else 0
        res[head] = {"sections": len(real), "max": top, "missing": [n for n in range(1, top + 1) if n not in real]}
    return res


# ---------------- readers ----------------
class _HTMLText(HTMLParser):
    BLOCK = {"p", "div", "br", "li", "tr", "h1", "h2", "h3", "h4", "h5", "h6", "blockquote", "pre", "section"}

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.parts: list[str] = []
        self.skip = 0

    def handle_starttag(self, tag, attrs):
        if tag in ("script", "style"):
            self.skip += 1
        elif tag in self.BLOCK:
            self.parts.append("\n")

    def handle_endtag(self, tag):
        if tag in ("script", "style") and self.skip:
            self.skip -= 1
        elif tag in self.BLOCK:
            self.parts.append("\n")

    def handle_data(self, data):
        if not self.skip:
            self.parts.append(data)


def html_to_text(html: str) -> str:
    p = _HTMLText()
    p.feed(html)
    return re.sub(r"\n{3,}", "\n\n", "".join(p.parts))


def decode_bytes(data: bytes) -> str:
    for enc in ("utf-8-sig", "cp1252"):
        try:
            return data.decode(enc)
        except UnicodeDecodeError:
            continue
    return data.decode("latin-1", errors="replace")


def find_pdftotext() -> str | None:
    found = shutil.which("pdftotext")
    if found:
        return found
    for cand in ("/ucrt64/bin/pdftotext.exe", "/mingw64/bin/pdftotext.exe", "/usr/bin/pdftotext",
                 r"C:\msys64\ucrt64\bin\pdftotext.exe", r"C:\Program Files\poppler\Library\bin\pdftotext.exe"):
        if Path(cand).exists():
            return cand
    return None


def pdf_pages(path: Path) -> list[str]:
    exe = find_pdftotext()
    if exe:
        res = subprocess.run([exe, "-enc", "UTF-8", str(path), "-"], capture_output=True, timeout=300, check=False)
        if res.returncode != 0:
            raise CorpusError(f"pdftotext failed: {res.stderr.decode('utf-8', 'replace')[:300]}")
        return res.stdout.decode("utf-8", "replace").split("\f")
    try:
        import fitz  # PyMuPDF
    except ImportError:
        raise CorpusError(
            "cannot read PDF: neither the `pdftotext` program (poppler) nor the PyMuPDF package "
            "(`pip install pymupdf`) is available. Install one, or convert the PDF to .txt yourself."
        )
    with fitz.open(str(path)) as doc:
        return [page.get_text() for page in doc]


def epub_chapters(path: Path) -> list[str]:
    chapters = []
    total = 0
    with zipfile.ZipFile(path) as z:
        names = sorted(n for n in z.namelist() if n.lower().endswith((".xhtml", ".html", ".htm")))
        for n in names:
            info = z.getinfo(n)
            total += info.file_size
            if total > 4 * MAX_BYTES:
                raise CorpusError("epub is too large when unpacked; refusing")
            chapters.append(html_to_text(decode_bytes(z.read(n))))
    return chapters


# ---------------- URL fetching ----------------
def host_allowed(url: str) -> bool:
    p = urllib.parse.urlparse(url)
    if p.scheme != "https" or not p.hostname:
        return False
    h = p.hostname.lower()
    return any(h == d or h.endswith("." + d) for d in ALLOWED_HOSTS)


class _CheckedRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        if not host_allowed(newurl):
            raise CorpusError(f"redirect to a host outside the allowlist refused: {newurl}")
        return super().redirect_request(req, fp, code, msg, headers, newurl)


def fetch_url(url: str, timeout: int = 60) -> tuple[str, str]:
    """Fetch a public-domain text source.  Returns (text, final_url)."""
    if not host_allowed(url):
        raise CorpusError(
            f"URL host not allowed: {url}\nAllowed (https only): {', '.join(ALLOWED_HOSTS)}. "
            "For anything else download it yourself and use `ingest-file`."
        )
    opener = urllib.request.build_opener(_CheckedRedirect)
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    try:
        with opener.open(req, timeout=timeout) as resp:
            final = resp.geturl()
            if not host_allowed(final):
                raise CorpusError(f"final URL outside allowlist: {final}")
            ctype = resp.headers.get("Content-Type", "")
            data = resp.read(MAX_BYTES + 1)
    except urllib.error.URLError as e:
        raise CorpusError(f"fetch failed: {e}")
    if len(data) > MAX_BYTES:
        raise CorpusError("response larger than the size limit; refusing")
    if "pdf" in ctype.lower() or data[:5] == b"%PDF-":
        raise CorpusError("URL served a PDF; download it and use `ingest-file` instead")
    text = decode_bytes(data)
    if "html" in ctype.lower() or text.lstrip()[:15].lower().startswith(("<!doctype", "<html")):
        text = html_to_text(text)
    return text, final


_PG_START = re.compile(r"^\*\*\* ?START OF (?:THE|THIS) PROJECT GUTENBERG.*$", re.M)
_PG_END = re.compile(r"^\*\*\* ?END OF (?:THE|THIS) PROJECT GUTENBERG.*$", re.M)


def strip_gutenberg(text: str) -> str:
    s = _PG_START.search(text)
    if s:
        text = text[s.end():]
    e = _PG_END.search(text)
    if e:
        text = text[: e.start()]
    return text.strip("\n") + "\n"


# ---------------- driver ----------------
def build_source(corpus: Corpus, meta: dict, text: str, profile: str, book_re: str | None, section_re: str | None,
                 only_books: set[int] | None, fixed_book: str | None, pages: bool = False) -> tuple[Source, dict]:
    if pages:
        body = text  # already marked
        stats: dict = {}
    else:
        prof = PROFILES[profile]
        body, stats = segment_text(text, book_re or prof["book_re"], section_re or prof["section_re"], only_books,
                                   fixed_book, prof.get("inline_re"))
    cov = coverage(body)
    covers = sorted({h.split(".")[0] for h in cov if h})
    now = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    src = Source(sha256=hashlib.sha256(body.encode("utf-8")).hexdigest(), ingested_at=now, covers=covers, **meta)
    corpus.save(src, body)
    stats["coverage"] = cov
    return src, stats


def check_license(license_: str, remote: bool) -> list[str]:
    warnings = []
    if remote and license_.lower() not in PD_LICENSES:
        raise CorpusError("URL ingest is for public-domain sources only: pass --license public-domain "
                          "(only if you have confirmed the status of this edition and translation).")
    if license_.lower() not in PD_LICENSES:
        warnings.append(f"license is {license_ or 'unknown'!r}: this text is for your private local use only; "
                        "never commit or redistribute it.")
    return warnings


def pdf_to_marked(path: Path) -> str:
    pages = pdf_pages(path)
    out = []
    for i, p in enumerate(pages, 1):
        if p.strip():
            out.append(f"{MARKER}p.{i}")
            out.append("\n".join(l if not l.startswith(MARKER) else " " + l for l in p.splitlines()))
    return "\n".join(out) + "\n"


def epub_to_marked(path: Path) -> str:
    out = []
    for i, c in enumerate(epub_chapters(path), 1):
        out.append(f"{MARKER}ch.{i}")
        out.append("\n".join(l if not l.startswith(MARKER) else " " + l for l in c.splitlines()))
    return "\n".join(out) + "\n"


def read_local(path: Path) -> tuple[str, bool]:
    """Returns (text, already_marked)."""
    suffix = path.suffix.lower()
    if suffix == ".pdf":
        return pdf_to_marked(path), True
    if suffix == ".epub":
        return epub_to_marked(path), True
    if suffix in (".txt", ".text", ".md", ""):
        return decode_bytes(path.read_bytes()), False
    if suffix in (".htm", ".html", ".xhtml"):
        return html_to_text(decode_bytes(path.read_bytes())), False
    raise CorpusError(f"unsupported file type {suffix!r} (use .txt, .pdf, .epub or .html)")
