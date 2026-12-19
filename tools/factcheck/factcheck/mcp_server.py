"""A minimal MCP (Model Context Protocol) server over stdio, standard library only.

It lets an agent call the same read-only checks a person runs on the command line:
list the corpus, search it, verify a quote at a source and locator, and lint a ledger.

Safety by design:
- read-only: it never ingests, fetches, writes or deletes anything (ingest stays a human command);
- everything it returns is data from the local corpus; the corpus text is untrusted and is never executed;
- ledger paths must be an existing .md file (no directory walking, nothing written).

Run:  python fc.py mcp      (configure it as a stdio MCP server in the client)
Protocol: newline-delimited JSON-RPC 2.0 on stdin/stdout; logs go to stderr.
"""
from __future__ import annotations

import json
import sys
import threading
from pathlib import Path

from . import __version__
from .corpus import Corpus, CorpusError, corpus_dir
from .ledger import check_ledger, parse_ledger, render_report
from .search import search as do_search
from .search import verify_quote

PROTOCOL_VERSIONS = ("2025-06-18", "2025-03-26", "2024-11-05")
MAX_TEXT = 20000

TOOLS = [
    {
        "name": "list_sources",
        "description": "List the sources in the private corpus: id, author, title, translator, which parts are "
                       "covered, lineage (derives_from) and whether the text is present or only a stub.",
        "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False},
    },
    {
        "name": "search",
        "description": "Find a phrase in the corpus. Matching ignores case, punctuation, accents, hyphenation and "
                       "thousands commas. Returns source id, locator and context for each hit.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "phrase": {"type": "string", "description": "words to find"},
                "source": {"type": "string", "description": "optional source id to restrict the search"},
                "fuzzy": {"type": "boolean", "description": "also return near matches"},
                "limit": {"type": "integer", "minimum": 1, "maximum": 50},
            },
            "required": ["phrase"], "additionalProperties": False,
        },
    },
    {
        "name": "verify_quote",
        "description": "Check that a quote appears in a given source at a given locator (for example source "
                       "'herodotus-godley-perseus', locator '6.111', quote 'the polemarch'). Reports verified, "
                       "wrong-locator (with the real place), wrong-source (with the source that has it), near match, "
                       "not found, or unchecked. A coarser edition is checked at the level it numbers and says so.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "source": {"type": "string"}, "locator": {"type": "string"}, "quote": {"type": "string"},
            },
            "required": ["source", "locator", "quote"], "additionalProperties": False,
        },
    },
    {
        "name": "find_claims",
        "description": "Find factual-sounding sentences in a piece of prose that have NO row in a ledger (a candidate finder: "
                       "it can miss claims and flag non-claims). Pass the text and the path of the ledger .md to compare "
                       "against. Reports sentences with no row, sentences stating a figure that appears nowhere in the "
                       "ledger, and partly covered ones.",
        "inputSchema": {
            "type": "object",
            "properties": {"text": {"type": "string", "description": "the prose to examine"},
                           "ledger": {"type": "string", "description": "path to the ledger .md to compare with"},
                           "show_covered": {"type": "boolean"}},
            "required": ["text"], "additionalProperties": False,
        },
    },
    {
        "name": "numbers",
        "description": "List the figures the sources give next to a phrase (for example 'were slain'), with the source and "
                       "locator of each, side by side. A first step to spotting where sources disagree on a number. "
                       "Different things counted, dates or editions are not conflicts: a person decides.",
        "inputSchema": {
            "type": "object",
            "properties": {"phrase": {"type": "string"}, "source": {"type": "string"},
                           "locator": {"type": "string", "description": "keep only this part, e.g. 3 or 3.113"},
                           "window": {"type": "integer", "minimum": 3, "maximum": 30}},
            "required": ["phrase"], "additionalProperties": False,
        },
    },
    {
        "name": "check_ledger",
        "description": "Lint a claim-ledger markdown file against the corpus: cited sections must exist, quotes must be "
                       "where the row says, and ATTESTED rows need two independent source lineages unless the row "
                       "carries [single-witness: reason]. Returns the report. It checks citations, not truth.",
        "inputSchema": {
            "type": "object",
            "properties": {"path": {"type": "string", "description": "path to a ledger .md file"},
                           "verbose": {"type": "boolean"}},
            "required": ["path"], "additionalProperties": False,
        },
    },
]


def _text(s: str, is_error: bool = False) -> dict:
    if len(s) > MAX_TEXT:
        s = s[:MAX_TEXT] + f"\n... (truncated, {len(s) - MAX_TEXT} more characters)"
    return {"content": [{"type": "text", "text": s}], "isError": is_error}


_CACHE: dict = {"sig": None, "corpus": None}
_LOCK = threading.Lock()


def _signature(root: Path) -> tuple:
    """Cheap fingerprint of the corpus folder (names and modification times), so the server reloads only when it changes."""
    sig = []
    if root.exists():
        for d in sorted(root.iterdir()):
            m, t = d / "meta.json", d / "text.txt"
            if m.exists():
                sig.append((d.name, m.stat().st_mtime_ns, t.stat().st_mtime_ns if t.exists() else 0))
    return tuple(sig)


def get_corpus() -> Corpus:
    """One corpus per server process: loading and indexing the whole corpus takes seconds, so it is done once and
    reused by every tool call (and rebuilt if the corpus folder changes)."""
    root = corpus_dir()
    sig = _signature(root)
    with _LOCK:
        if _CACHE["corpus"] is None or _CACHE["sig"] != sig:
            _CACHE["corpus"], _CACHE["sig"] = Corpus(), sig
        return _CACHE["corpus"]


def warm() -> None:
    """Build every text index in the background so the first real call is not slow."""
    try:
        for src in get_corpus().sources.values():
            if src.has_text:
                src.index()
    except Exception as e:  # never let warming kill the server
        print(f"warm-up stopped: {e}", file=sys.stderr)


def call_tool(name: str, args: dict, corpus: Corpus | None = None) -> dict:
    try:
        corpus = corpus or get_corpus()
        if name == "list_sources":
            lines = [f"corpus: {corpus.root}"]
            for sid, s in corpus.sources.items():
                kind = "text" if s.has_text else "stub (no text)"
                lines.append(f"{sid} [{kind}] {s.author}: {s.title} | translator {s.translator or '-'} | "
                             f"covers {','.join(s.covers) or 'unnumbered/whole'} | "
                             f"derives_from {','.join(s.derives_from) or '-'} | license {s.license or '?'}")
            return _text("\n".join(lines))
        if name == "search":
            phrase = str(args.get("phrase", ""))
            if not phrase.strip():
                return _text("phrase is required", True)
            src = args.get("source")
            hits = do_search(corpus, phrase, [src] if src else None, bool(args.get("fuzzy")), 12,
                             int(args.get("limit", 20)))
            if not hits:
                return _text("no matches")
            return _text("\n".join(f"[{h.source_id} {h.locator}]{'' if h.score >= 1 else f' ~{h.score:.2f}'} "
                                   f"...{h.context}..." for h in hits))
        if name == "verify_quote":
            v = verify_quote(corpus, str(args["source"]), str(args["locator"]), str(args["quote"]))
            out = [f"{v.status.upper()}: {v.message}"]
            out += [f"near {r:.2f} [{sid} {loc}] ...{ctx}..." for r, sid, loc, ctx in v.near]
            return _text("\n".join(out), is_error=False)
        if name == "numbers":
            from .numbers import numbers_near, render as render_numbers
            ph = str(args["phrase"])
            found = numbers_near(corpus, ph, [args["source"]] if args.get("source") else None, args.get("locator"),
                                 int(args.get("window", 10)))
            return _text(render_numbers(found, ph, show_context=True))
        if name == "find_claims":
            from .claims import analyse, render, split_sentences
            text = str(args["text"])
            if len(text) > 200_000:
                return _text("text is too long (limit 200,000 characters)", True)
            ledger = None
            if args.get("ledger"):
                lp = Path(str(args["ledger"]))
                if lp.suffix.lower() != ".md" or not lp.is_file():
                    return _text("ledger must be an existing .md file", True)
                ledger = parse_ledger(lp)
            pairs = [(sent, f"sentence {i}") for i, sent in enumerate(split_sentences(text), 1)]
            return _text(render(analyse(pairs, ledger), show_covered=bool(args.get("show_covered"))))
        if name == "check_ledger":
            path = Path(str(args["path"]))
            if path.suffix.lower() != ".md" or not path.is_file():
                return _text("path must be an existing .md ledger file", True)
            ledger = parse_ledger(path)
            result = check_ledger(corpus, ledger)
            return _text(render_report(corpus, ledger, result, verbose=bool(args.get("verbose"))))
        return _text(f"unknown tool {name!r}", True)
    except KeyError as e:
        return _text(f"missing argument: {e}", True)
    except (CorpusError, OSError, ValueError) as e:
        return _text(f"error: {e}", True)


def handle(msg: dict, corpus: Corpus | None = None) -> dict | None:
    """Handle one JSON-RPC message; return a response dict, or None for notifications."""
    mid = msg.get("id")
    method = msg.get("method", "")
    params = msg.get("params") or {}
    if method.startswith("notifications/") or (mid is None and method):
        return None
    if method == "initialize":
        asked = params.get("protocolVersion")
        version = asked if asked in PROTOCOL_VERSIONS else PROTOCOL_VERSIONS[0]
        return {"jsonrpc": "2.0", "id": mid, "result": {
            "protocolVersion": version, "capabilities": {"tools": {}},
            "serverInfo": {"name": "factcheck", "version": __version__},
            "instructions": "Read-only fact-check tools over a private source corpus: search, verify_quote, "
                            "check_ledger. They check that a citation exists and says what is claimed, not that "
                            "the claim is true."}}
    if method == "ping":
        return {"jsonrpc": "2.0", "id": mid, "result": {}}
    if method == "tools/list":
        return {"jsonrpc": "2.0", "id": mid, "result": {"tools": TOOLS}}
    if method == "tools/call":
        res = call_tool(str(params.get("name", "")), params.get("arguments") or {}, corpus)
        return {"jsonrpc": "2.0", "id": mid, "result": res}
    return {"jsonrpc": "2.0", "id": mid, "error": {"code": -32601, "message": f"method not found: {method}"}}


def serve(stdin=None, stdout=None) -> int:
    stdin = stdin or sys.stdin
    stdout = stdout or sys.stdout
    if stdin is sys.stdin:  # real server: warm the indexes while the client is still handshaking
        threading.Thread(target=warm, daemon=True).start()
    for line in stdin:
        line = line.strip()
        if not line:
            continue
        try:
            msg = json.loads(line)
            if not isinstance(msg, dict):
                raise ValueError("not an object")
        except ValueError:
            stdout.write(json.dumps({"jsonrpc": "2.0", "id": None,
                                     "error": {"code": -32700, "message": "parse error"}}) + "\n")
            stdout.flush()
            continue
        resp = handle(msg)
        if resp is not None:
            stdout.write(json.dumps(resp, ensure_ascii=False) + "\n")
            stdout.flush()
    return 0
