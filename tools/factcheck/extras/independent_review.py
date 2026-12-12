"""Ask a non-Claude model on NVIDIA's API catalog to review a ledger (an independent adversarial pass).

Opt-in and outside the core tool. What it does and does not do:
- It sends the LEDGER TEXT and the fact-check procedure to https://integrate.api.nvidia.com. It never sends corpus
  text. Do not use it on a ledger that quotes anything you are not willing to send.
- The key is read from the environment variable NVIDIA_API_KEY and is never printed or stored.
- The reviewer has no access to the sources; its remarks are LEADS. Models can state history wrongly with
  confidence, so every point must be checked with the tool (search, verify-quote) or by a person before a ledger changes.

Usage:  python extras/independent_review.py docs/battles/ledgers/generals-hannibal.md out.md [model]
Models that worked on the free tier (2026-12): minimaxai/minimax-m3.1-flash (fast, default),
nvidia/nemotron-3-ultra-550b-a55b (slower). mistralai/mistral-large-4-1t-a52b timed out.
"""
from __future__ import annotations

import json
import os
import sys
import time
import urllib.request
from pathlib import Path

URL = "https://integrate.api.nvidia.com/v1/chat/completions"
DEFAULT_MODEL = "minimaxai/minimax-m3.1-flash"
SKILL = Path(__file__).resolve().parents[3] / ".claude" / "skills" / "battle-fact-check" / "SKILL.md"


def main(argv: list[str]) -> int:
    if len(argv) < 3:
        print(__doc__)
        return 2
    key = os.environ.get("NVIDIA_API_KEY")
    if not key:
        print("NVIDIA_API_KEY is not set")
        return 2
    ledger, out = Path(argv[1]), Path(argv[2])
    model = argv[3] if len(argv) > 3 else DEFAULT_MODEL
    rules = SKILL.read_text(encoding="utf-8") if SKILL.exists() else "(procedure file not found)"
    system = ("You are an independent, sceptical reviewer of a historical claim ledger for a strategy game. You are NOT the "
              "author and must try to DISPROVE rows. You have no access to the sources, only to the ledger text. Do not "
              "invent sources, quotes or section numbers. When you rely on your own memory of history, say so and give "
              "your confidence (high, medium, low); low-confidence points are leads, not findings.")
    user = ("PROCEDURE:\n" + rules + "\n\nLEDGER TO REVIEW:\n" + ledger.read_text(encoding="utf-8") +
            "\n\nTASK: For each row say OK or list problems: a tag stronger than the sources support; a claim beyond the "
            "quoted words; a statement you believe wrong (with confidence); sources that are not independent; game text with "
            "no row. End with the 3 rows to change first. Under 700 words. Table: Row | Verdict (OK/CHANGE) | Problem | Confidence.")
    body = json.dumps({"model": model, "messages": [{"role": "system", "content": system}, {"role": "user", "content": user}],
                       "max_tokens": 8000, "temperature": 0.2}).encode()
    req = urllib.request.Request(URL, data=body, headers={"Authorization": "Bearer " + key, "Content-Type": "application/json"})
    t = time.time()
    with urllib.request.urlopen(req, timeout=900) as r:
        data = json.load(r)
    text = data["choices"][0]["message"].get("content") or ""
    out.write_text(f"model: {model}\nledger: {ledger.name}\nseconds: {round(time.time() - t)}\n\n{text}\n", encoding="utf-8")
    print(f"wrote {out} ({len(text)} chars, {round(time.time() - t)} s)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
