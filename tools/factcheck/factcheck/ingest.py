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
    # Gutenberg Herodotus (Rawlinson): "BOOK VI. THE SIXTH BOOK ..." then chapters "111. text"; the
    # "NOTES TO BOOK VI" block that follows each book is cut out.  Chapter numbers are the standard ones (6.111).
    # (The Gutenberg typing has a few chapter numbers followed by a comma, "36, and as ...", and some glued
    # to the end of the previous paragraph, so both are accepted; ingest prints any chapter still missing.)
    "herodotus-rawlinson": {"book_re": r"^BOOK ([IVXLC]+)\.", "section_re": r"^\s*(\d+)[.,]?(?:\s+|[—-]|$)",
                            "inline_re": r"(?<=[.;:!?\"”])(\d{1,3})\.\s+(?=[A-Z“\"])",
                            "stop_re": r"^NOTES TO BOOK", "max_skip": 2},
    # Gutenberg Xenophon Hellenica (Dakyns): "BOOK VI" then a lone Roman numeral per chapter.  No section
    # numbers, so a ledger citation such as 6.4.8 can only be checked to chapter 6.4.
    "xenophon-dakyns": {"book_re": r"^BOOK ([IVXLC]+)\s*$", "section_re": r"^\s*([IVXLC]+)\s*$"},
    # Gutenberg Pausanias (Shilleto): "BOOK I.--ATTICA." then "CHAPTER XXXII." (chapters only, no sections)
    "pausanias-chapters": {"book_re": r"^BOOK ([IVXLC]+)\.", "section_re": r"^CHAPTER ([IVXLC]+)\.?\s*$"},
    # Generic: "BOOK II" or "BOOK II." headings and "CHAPTER IV." headings (Roman or Arabic).
    "book-chapter": {"book_re": r"^BOOK ([IVXLC]+|\d+)\b", "section_re": r"^CHAPTER ([IVXLC]+|\d+)\b"},
    # Chapters only (no books): "CHAPTER IV" headings.
    "chapters": {"book_re": None, "section_re": r"^CHAPTER ([IVXLC]+|\d+)\b"},
    # Loeb scans: a chapter starts a line with its Roman number then text ("XVI. In the battle Hannibal ...").
    # Section numbers inside a chapter are not in the OCR, so cites are checked to chapter level.
    "loeb-chapters": {"book_re": None, "section_re": r"^\s*([IVXLC]+)\.\s+(?=\S)", "max_skip": 6},
}


def slice_text(raw: str, start_re: str | None, end_re: str | None, skip: int = 0) -> str:
    """Keep the lines from the (skip+1)-th match of start_re up to (not including) the first match of end_re
    after it.  Used to cut one Life out of a multi-work file (a table of contents repeats the headings,
    so --slice-skip 1 passes over it)."""
    lines = raw.splitlines()
    sre = re.compile(start_re) if start_re else None
    ere = re.compile(end_re) if end_re else None
    begin = 0
    if sre:
        seen = 0
        begin = None
        for i, line in enumerate(lines):
            if sre.match(line):
                if seen == skip:
                    begin = i
                    break
                seen += 1
        if begin is None:
            raise CorpusError(f"slice start pattern {start_re!r} not found (skipping {skip})")
    end = len(lines)
    if ere:
        for i in range(begin + 1, len(lines)):
            if ere.match(lines[i]):
                end = i
                break
        else:
            raise CorpusError(f"slice end pattern {end_re!r} not found after the start")
    return "\n".join(lines[begin:end]) + "\n"


_ENGLISH_WORDS = {"the", "and", "of", "to", "in", "he", "his", "was", "that", "which", "for", "with", "as", "by",
                  "on", "were", "had", "but", "they", "their", "is", "it", "not", "this", "from", "at", "be", "who",
                  "them", "when", "are", "have", "or", "an", "him", "so", "all", "there", "then", "said", "has", "a"}


def filter_english(text: str, mode: str) -> str:
    """Drop the Greek facing page of a Loeb scan.  'greek-script': drop lines with Greek letters (the OCR kept the
    script).  'stopwords': the OCR turned Greek into Latin-letter noise, so keep only lines that contain at least
    two common English words, plus bare chapter-number lines."""
    out = []
    for line in text.splitlines():
        if mode == "greek-script":
            greek = sum(1 for ch in line if "Ͱ" <= ch <= "Ͽ" or "ἀ" <= ch <= "῿")
            if greek > 2:
                continue
            out.append(line)
        elif mode == "stopwords":
            pass  # handled per paragraph below
        else:
            raise CorpusError(f"unknown english filter {mode!r}")
    if mode == "stopwords":
        # Greek OCR'd as Latin-letter noise has almost no English function words; an English paragraph has many.
        # Judge whole paragraphs (blank-line separated), not single lines, so a short English line survives.
        for block in re.split(r"\n\s*\n", text):
            words = re.findall(r"[A-Za-z']+", block.lower())
            hits = sum(1 for w in words if w in _ENGLISH_WORDS)
            if (len(words) >= 5 and hits / len(words) >= 0.25) or re.match(r"^\s*[IVXLC]+\.\s*$", block):
                out.append(block)
                out.append("")
    return "\n".join(out) + "\n"


def _num(s: str) -> int:
    return int(s) if s.isdigit() else roman_to_int(s)


def segment_text(raw: str, book_re: str | None, section_re: str | None, only_books: set[int] | None = None,
                 fixed_book: str | None = None, inline_re: str | None = None,
                 stop_re: str | None = None, max_skip: int = 0) -> tuple[str, dict]:
    """Insert '@@ <locator>' markers.  Section numbers must run sequentially (1, 2, 3 ...) within a
    book so that stray numbered lines cannot create false markers.  Returns (text, stats)."""
    bre = re.compile(book_re) if book_re else None
    sre = re.compile(section_re) if section_re else None
    ire = re.compile(inline_re) if inline_re else None
    tre = re.compile(stop_re) if stop_re else None
    paused = False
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
                paused = False
                if only_books is None or int(book) in only_books:
                    out.append(f"{MARKER}{book}.0")
                continue
        if not started:
            continue
        if tre and tre.match(line):
            paused = True  # e.g. "NOTES TO BOOK VI": ignore until the next book heading
        if paused:
            continue
        if only_books is not None and (book is None or int(book) not in only_books):
            continue
        if sre:
            m = sre.match(line)
            if m:
                try:
                    n = _num(m.group(1))
                except KeyError:
                    n = -1
                if last + 1 <= n <= last + 1 + max_skip:
                    # max_skip > 0 tolerates a chapter number that the source typing lost; the gap shows up
                    # in the ingest report as MISSING so it is never silent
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
    multi_level = False
    for loc in locs:
        pieces = loc.split(".")
        if sum(1 for p in pieces if p.isdigit()) >= 2:
            multi_level = True
        # a locator 21.37.3 shows that chapter 37 of book 21 exists, so register every numbered level:
        # book 21 under the top, chapter 37 under "21", section 3 under "21.37".  (Chapters of a section-level
        # text have no text of their own, so judging "present" by chapter-level markers alone invents gaps.)
        for i, piece in enumerate(pieces):
            if piece.isdigit():
                parts.setdefault(".".join(pieces[:i]), set()).add(int(piece))
    res = {}
    for head, nums in parts.items():
        real = {n for n in nums if n > 0}
        top = max(real) if real else 0
        missing = [n for n in range(1, top + 1) if n not in real]
        if head == "" and multi_level:
            missing = []  # books may be partial (volume 2 of Herodotus holds books 5 to 9): not a gap
        res[head] = {"sections": len(real), "max": top, "missing": missing}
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
                 only_books: set[int] | None, fixed_book: str | None, pages: bool = False,
                 slice_args: tuple | None = None, max_skip: int | None = None,
                 english_filter: str | None = None) -> tuple[Source, dict]:
    if pages:
        body = text  # already marked
        stats: dict = {}
    else:
        prof = PROFILES[profile]
        if slice_args and (slice_args[0] or slice_args[1]):
            text = slice_text(text, *slice_args)
        if english_filter:
            text = filter_english(text, english_filter)
        body, stats = segment_text(text, book_re or prof["book_re"], section_re or prof["section_re"], only_books,
                                   fixed_book, prof.get("inline_re"), prof.get("stop_re"),
                                   prof.get("max_skip", 0) if max_skip is None else max_skip)
    cov = coverage(body)
    covers = sorted({h.split(".")[0] for h in cov if h and h.split(".")[0].isdigit()})  # page/chapter-style locators (p.12, ch.3) are not restricted by book
    now = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    gaps = [f"{h + '.' if h else ''}{n}" for h, c in sorted(cov.items()) for n in c["missing"]]
    src = Source(sha256=hashlib.sha256(body.encode("utf-8")).hexdigest(), ingested_at=now, covers=covers,
                 known_gaps=gaps, **meta)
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


_PB = re.compile(r"<pb\b([^>]*?)/?>", re.I)
_PB_N = re.compile(r"""\bn\s*=\s*["']([^"']*)["']""")
_TEI_HEADER = re.compile(r"<teiHeader\b.*?</teiHeader>", re.I | re.S)


def tei_to_marked(path: Path) -> str:
    """EEBO-TCP / TEI XML: one segment per printed page, locator p.N from the <pb n="N"> attribute.
    Pages without a printed number (title page, front matter) are labelled img.K by their page-image
    number.  Plain regex and text extraction only: nothing in the file is parsed as code or fetched."""
    raw = decode_bytes(path.read_bytes())
    raw = _TEI_HEADER.sub(" ", raw)
    parts = _PB.split(raw)
    out: list[str] = []
    # split() with one group gives [text0, attrs1, text1, attrs2, text2, ...]
    last_label = None
    img = 0
    chunks = [("", parts[0])]
    for k in range(1, len(parts), 2):
        attrs, text = parts[k], parts[k + 1]
        m = _PB_N.search(attrs)
        img += 1
        label = f"p.{m.group(1).strip()}" if m and m.group(1).strip() else f"img.{img}"
        chunks.append((label, text))
    for label, text in chunks:
        body = html_to_text(text).strip()
        body = "\n".join(" " + l if l.startswith(MARKER) else l for l in body.splitlines())  # forged markers
        if not label:
            label = "front"
        if not body:
            continue
        if label == last_label:  # TCP often repeats a <pb> for the same page: keep one segment
            out.append(body)
        else:
            out.append(f"{MARKER}{label}")
            out.append(body)
        last_label = label
    return "\n".join(out) + "\n"


_STRUCT = re.compile(r"(<div[123]\b[^>]*>|<milestone\b[^>]*\bunit\s*=\s*[\"'](?:book|chapter|section)[\"'][^>]*>)", re.I)
_ATTR_N = re.compile(r"""\bn\s*=\s*["']([^"']*)["']""")
_ATTR_TYPE = re.compile(r"""\btype\s*=\s*["']([^"']*)["']""")
_ATTR_UNIT = re.compile(r"""\bunit\s*=\s*["']([^"']*)["']""")
_NOTE = re.compile(r"<note\b.*?</note>", re.I | re.S)
_HEAD = re.compile(r"<head\b.*?</head>", re.I | re.S)


def is_perseus_tei(raw: str) -> bool:
    return bool(re.search(r"""<milestone\b[^>]*\bunit\s*=\s*["'](?:chapter|section)["']|<div2\b[^>]*\btype\s*=\s*["']chapter["']""",
                          raw[:3_500_000], re.I))


def perseus_tei_to_marked(path: Path) -> str:
    """Perseus Digital Library TEI (dltext): locators book.chapter.section from the <div1> book and the
    <milestone unit="chapter"/"section"> elements.  Translator notes and editorial headings are dropped.
    Perseus texts are free for non-commercial use with credit (not public domain): keep them private."""
    raw = decode_bytes(path.read_bytes())
    raw = _TEI_HEADER.sub(" ", raw)
    raw = _NOTE.sub(" ", raw)
    raw = _HEAD.sub(" ", raw)
    parts = _STRUCT.split(raw)
    book = chap = sec = None
    out: list[str] = []
    last = None

    def locator() -> str:
        return ".".join(x for x in (book, chap, sec) if x)

    def emit(chunk: str) -> None:
        nonlocal last
        body = html_to_text(chunk).strip()
        if not body:
            return
        body = "\n".join(" " + l if l.startswith(MARKER) else l for l in body.splitlines())
        loc = locator() or "front"
        if loc != last:
            out.append(f"{MARKER}{loc}")
            last = loc
        out.append(body)

    emit(parts[0])
    for k in range(1, len(parts), 2):
        tag, chunk = parts[k], parts[k + 1]
        n_m = _ATTR_N.search(tag)
        n = n_m.group(1).strip() if n_m else None
        if tag.lower().startswith("<div"):
            t = (_ATTR_TYPE.search(tag).group(1).lower() if _ATTR_TYPE.search(tag) else "")
            idm = re.search(r"""\bid\s*=\s*["']b(\w+?)c(\w+)["']""", tag)
            if tag.lower().startswith("<div1") and t == "chapter" and idm and n:
                # Appian: the divisions carry the war (book) in their id (b7c3); the standard cite is the
                # running section number, "Hannibalic War 17" = 7.17, so the division number is not a locator part
                book, chap, sec = idm.group(1), None, None
            elif tag.lower().startswith("<div1") and t in ("book", "work", "") and n:
                book, chap, sec = n, None, None
            elif tag.lower().startswith("<div2") and t in ("chapter", "section") and n:
                chap, sec = n, None
            elif tag.lower().startswith("<div3") and t == "section" and n:
                sec = n
        else:
            unit = _ATTR_UNIT.search(tag).group(1).lower()
            if unit == "book" and n:
                book, chap, sec = n, None, None
            elif unit == "chapter" and n:
                chap, sec = n, None
            elif unit == "section" and n:
                sec = n
        emit(chunk)
    return "\n".join(out) + "\n"


def read_local(path: Path) -> tuple[str, bool]:
    """Returns (text, already_marked)."""
    suffix = path.suffix.lower()
    if suffix == ".xml":
        if is_perseus_tei(decode_bytes(path.read_bytes())):
            return perseus_tei_to_marked(path), True
        return tei_to_marked(path), True
    if suffix == ".pdf":
        return pdf_to_marked(path), True
    if suffix == ".epub":
        return epub_to_marked(path), True
    if suffix in (".txt", ".text", ".md", ""):
        return decode_bytes(path.read_bytes()), False
    if suffix in (".htm", ".html", ".xhtml"):
        return html_to_text(decode_bytes(path.read_bytes())), False
    raise CorpusError(f"unsupported file type {suffix!r} (use .txt, .pdf, .epub or .html)")
