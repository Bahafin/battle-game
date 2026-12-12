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
from pathlib import Path

from . import __version__
from .corpus import Corpus, CorpusError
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


def call_tool(name: str, args: dict, corpus: Corpus | None = None) -> dict:
    try:
        corpus = corpus or Corpus()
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
