"""Measure the rule-based claim finder against labels from two non-Claude models (opt-in; needs NVIDIA_API_KEY).

It samples sentences from public-domain history books in the corpus, asks two models on NVIDIA's API catalog whether
each sentence states a specific checkable historical fact, keeps the sentences both models agree on as the reference,
and reports precision, recall and F1 of the claim finder at several thresholds.  Only sentences from the sampled
public-domain texts are sent (never private corpus texts).  Model labels are a noisy yardstick, not truth: the report
also gives how often the two models agree with each other.

Usage: python extras/eval_claim_finder.py [n_sentences] [seed]
"""
from __future__ import annotations

import json
import os
import random
import re
import sys
import time
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from factcheck.claims import score_sentence, split_sentences  # noqa: E402
from factcheck.corpus import Corpus  # noqa: E402

PD_SOURCES = ["ropes-campaign-waterloo-1893", "houssaye-1815-waterloo-1900", "burton-boulogne-austerlitz-1912",
              "pears-constantinople-1903", "malden-vienna-1883", "gibbon-decline-fall-7-bury",
              "stutterheim-austerlitz-1807", "marbot-memoirs-1-1892", "siborne-waterloo-1844",
              "plutarch-fabius-dryden", "plutarch-themistocles-dryden", "polybius-3-shuckburgh"]
MODELS = os.environ.get("CLAIM_EVAL_MODELS", "google/gemma-3-12b-it,nvidia/nemotron-3-ultra-550b-a55b").split(",")
URL = "https://integrate.api.nvidia.com/v1/chat/completions"


def sample(corpus: Corpus, n: int, seed: int) -> list[str]:
    rng = random.Random(seed)
    pool: list[str] = []
    for sid in PD_SOURCES:
        if sid not in corpus.sources or not corpus.sources[sid].has_text:
            continue
        text = " ".join(s.text for s in corpus.sources[sid].segments())
        paras = [p for p in re.split(r"\s{2,}|(?<=[.!?])\s(?=[A-Z][a-z])", text) if len(p) > 200]
        for _ in range(60):
            para = rng.choice(paras) if paras else ""
            for sent in split_sentences(para)[:6]:
                words = sent.split()
                letters = sum(c.isalpha() for c in sent) / max(1, len(sent))
                if 8 <= len(words) <= 55 and letters > 0.8 and sent[0].isupper():
                    pool.append(sent)
    pool = list(dict.fromkeys(pool))
    rng.shuffle(pool)
    return pool[:n]


def ask(model: str, sents: list[str], key: str) -> list[str]:
    numbered = "\n".join(f"{i + 1}. {s}" for i, s in enumerate(sents))
    prompt = ("You are helping to test a fact-checking tool. For each numbered sentence from a history book, answer Y if "
              "it states a SPECIFIC, CHECKABLE historical fact that a fact-checker would want to log in a claim ledger "
              "(an event, a number or date, who did or commanded what, a cause stated as fact), and N if it is "
              "description of scenery or feeling, opinion, rhetoric, a transition, a general remark, or not checkable. "
              "Reply with ONLY a JSON list of \"Y\"/\"N\" strings, one per sentence, in order.\n\n" + numbered)
    body = json.dumps({"model": model, "messages": [{"role": "user", "content": prompt}],
                       "max_tokens": 8000, "temperature": 0}).encode()
    req = urllib.request.Request(URL, data=body, headers={"Authorization": "Bearer " + key, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=240) as r:
        text = json.load(r)["choices"][0]["message"].get("content") or ""
    m = re.search(r"\[[^\]]*\]", text, re.S)
    labels = re.findall(r"[YN]", m.group(0)) if m else []
    return labels if len(labels) == len(sents) else []


def main(argv: list[str]) -> int:
    key = os.environ.get("NVIDIA_API_KEY")
    if not key:
        print("NVIDIA_API_KEY is not set")
        return 2
    n = int(argv[1]) if len(argv) > 1 else 150
    seed = int(argv[2]) if len(argv) > 2 else 1
    sents = sample(Corpus(), n, seed)
    labels: dict[str, list[str]] = {m: [] for m in MODELS}
    for model in MODELS:
        for i in range(0, len(sents), 10):
            batch = sents[i:i + 10]
            got = []
            for attempt in range(3):
                try:
                    got = ask(model, batch, key)
                except Exception as e:
                    print("retry", model, str(e)[:80])
                    time.sleep(3)
                if got:
                    break
            labels[model] += got if got else ["?"] * len(batch)
    a = labels[MODELS[0]]
    b = labels[MODELS[1]] if len(MODELS) > 1 else a  # one labeller: no agreement figure, treat its labels as the reference
    ref = [(s, x) for s, x, y in zip(sents, a, b) if x == y and x in "YN"]
    agree = len(ref) / max(1, len([1 for x, y in zip(a, b) if x in "YN" and y in "YN"]))
    print(f"sentences {len(sents)}; both models labelled {sum(1 for x, y in zip(a, b) if x in 'YN' and y in 'YN')}; "
          f"they agree on {len(ref)} ({agree:.0%}); reference claims {sum(1 for _, x in ref if x == 'Y')}, non-claims {sum(1 for _, x in ref if x == 'N')}")
    print("threshold  precision  recall  F1   (reference = both models agree)")
    for th in (1, 2, 3, 4):
        tp = sum(1 for s, x in ref if x == "Y" and score_sentence(s)[0] >= th)
        fp = sum(1 for s, x in ref if x == "N" and score_sentence(s)[0] >= th)
        fn = sum(1 for s, x in ref if x == "Y" and score_sentence(s)[0] < th)
        p = tp / (tp + fp) if tp + fp else 0
        r = tp / (tp + fn) if tp + fn else 0
        f = 2 * p * r / (p + r) if p + r else 0
        print(f"{th:^9d}  {p:9.2f}  {r:6.2f}  {f:4.2f}   tp {tp} fp {fp} fn {fn}")
    out = Path(os.environ.get("CLAIM_EVAL_OUT", Path(os.environ.get("TEMP", ".")) / "claim_finder_eval_last.json"))
    out.write_text(json.dumps([{"s": s, "model_labels": [x, y], "score": score_sentence(s)[0]} for s, x, y in zip(sents, a, b)], indent=1), encoding="utf-8")
    print("details:", out)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
