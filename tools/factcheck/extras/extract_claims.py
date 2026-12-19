"""Prototype: a model PROPOSES claims from a passage, the verifier DECIDES which proposals survive (opt-in; NVIDIA_API_KEY).

For a source and locator it asks a non-Claude model on NVIDIA's API catalog to list the specific factual claims the
passage makes, each with a short VERBATIM quote as evidence.  Every proposed quote is then checked with verify_quote
at the cited locator: only claims whose quote is really there are kept; the rest are reported as rejected.  The counts
(proposed / verified / rejected) are the measured hallucination rate of the extractor on that passage.  What survives
are *candidate* ledger rows for a person to review: nothing is tagged ATTESTED by this script.

Only the passage text is sent to the model, so use it on public-domain sources (never on private texts).

Usage: python extras/extract_claims.py <source-id> <locator> [model]
"""
from __future__ import annotations

import json
import os
import re
import sys
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from factcheck.corpus import Corpus, locator_matches  # noqa: E402
from factcheck.search import verify_quote  # noqa: E402

URL = "https://integrate.api.nvidia.com/v1/chat/completions"
DEFAULT_MODEL = "nvidia/nemotron-3-ultra-550b-a55b"


def passage(corpus: Corpus, source: str, locator: str) -> str:
    segs = [s for s in corpus.get(source).segments() if locator_matches(s.locator, locator)]
    return "\n".join(f"[{s.locator}] {' '.join(s.text.split())}" for s in segs)


def propose(text: str, model: str, key: str) -> list[dict]:
    prompt = ("List the specific factual claims made in this passage from a history book: who did what, numbers, places, dates. "
              "For each give: \"claim\" (one plain sentence), \"quote\" (EXACT consecutive words copied from the passage, 5 to 14 "
              "words, nothing changed), and \"locator\" (the [bracketed] locator the quote is in). Reply with ONLY a JSON list of "
              "objects.\n\nPASSAGE:\n" + text[:9000])
    # reasoning models can spend the whole budget thinking and return nothing: ask for no extended thinking and give room
    body = json.dumps({"model": model, "messages": [{"role": "system", "content": "detailed thinking off"},
                                                    {"role": "user", "content": prompt}],
                       "max_tokens": 14000, "temperature": 0}).encode()
    req = urllib.request.Request(URL, data=body, headers={"Authorization": "Bearer " + key, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=420) as r:
        data = json.load(r)["choices"][0]
    out = data["message"].get("content") or ""
    if not out and data.get("finish_reason") == "length":
        raise RuntimeError("the model used its whole budget thinking and returned nothing; try another model")
    m = re.search(r"\[.*\]", out, re.S)
    try:
        return json.loads(m.group(0)) if m else []
    except ValueError:
        return []


def main(argv: list[str]) -> int:
    key = os.environ.get("NVIDIA_API_KEY")
    if len(argv) < 3 or not key:
        print(__doc__)
        return 2
    source, locator = argv[1], argv[2]
    model = argv[3] if len(argv) > 3 else DEFAULT_MODEL
    corpus = Corpus()
    proposals = propose(passage(corpus, source, locator), model, key)
    kept, rejected = [], []
    for p in proposals:
        q, loc = str(p.get("quote", "")), str(p.get("locator", locator)).strip("[] ") or locator
        v = verify_quote(corpus, source, loc, q) if q else None
        (kept if v and v.ok else rejected).append((p, v.status if v else "no quote"))
    print(f"{source} {locator} via {model}: proposed {len(proposals)}, verified {len(kept)}, rejected {len(rejected)}")
    print("\nVERIFIED candidate rows (for a person to review; none is tagged):")
    for p, _ in kept:
        print(f"  - {p.get('claim')}  [{source} {p.get('locator')}]  \"{p.get('quote')}\"")
    if rejected:
        print("\nREJECTED (the quote is not in the source at that place):")
        for p, st in rejected:
            print(f"  x {p.get('claim')}  -> {st}: \"{p.get('quote')}\"")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
