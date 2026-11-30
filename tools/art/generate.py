#!/usr/bin/env python3
"""Generate Refought art with the Gemini image models ("Nano Banana") from a manifest.

Usage:
  python tools/art/generate.py tools/art/manifest-test.json [--only id1,id2] [--model MODEL] [--n 1] [--dry-run]

The API key is read from the GEMINI_API_KEY environment variable, or from ~/.refought/gemini_api_key.
It is never written to the repo, the logs or the output files.

For every image it writes:
  <out>.png          the image
  <out>.json         the exact request (prompt, model, aspect ratio, reference images), for reproducing it
and appends a row to docs/design/ai-art-log.md (the Steam AI-disclosure source).

Manifest format: see tools/art/manifest-test.json. The style bible in docs/design/art-prompts.md is prepended to every
prompt via "style_file" so all assets share one look.
"""
import argparse, base64, datetime, json, os, pathlib, sys, urllib.error, urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[2]
API = "https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent"
LOG = ROOT / "docs" / "design" / "ai-art-log.md"


def api_key():
    k = os.environ.get("GEMINI_API_KEY")
    if k:
        return k.strip()
    f = pathlib.Path.home() / ".refought" / "gemini_api_key"
    if f.exists():
        return f.read_text().strip()
    sys.exit("No API key: set GEMINI_API_KEY or put it in ~/.refought/gemini_api_key")


def call(model, parts, aspect, key):
    body = {
        "contents": [{"parts": parts}],
        "generationConfig": {"responseModalities": ["IMAGE"]},
    }
    if aspect:
        body["generationConfig"]["imageConfig"] = {"aspectRatio": aspect}
    req = urllib.request.Request(
        API.format(model=model),
        data=json.dumps(body).encode(),
        headers={"Content-Type": "application/json", "x-goog-api-key": key},
    )
    try:
        with urllib.request.urlopen(req, timeout=180) as r:
            return json.load(r)
    except urllib.error.HTTPError as e:
        msg = e.read().decode(errors="replace")[:400]
        raise RuntimeError(f"HTTP {e.code}: {msg}")


def extract_image(resp):
    for c in resp.get("candidates", []):
        for p in c.get("content", {}).get("parts", []):
            d = p.get("inlineData") or p.get("inline_data")
            if d and d.get("data"):
                return base64.b64decode(d["data"])
    reason = [c.get("finishReason") for c in resp.get("candidates", [])] or resp.get("promptFeedback")
    raise RuntimeError(f"No image in response ({reason})")


def log_row(date, rel, use, model, prompt):
    LOG.parent.mkdir(parents=True, exist_ok=True)
    row = (f"| {date} | `{rel}` | {use} | Google Gemini API (\"Nano Banana\") | {model} | "
           f"see Gemini API terms, checked in this log's header | prompt saved in `{rel[:-4]}.json` | none yet |\n")
    text = LOG.read_text(encoding="utf-8")
    marker = "| | | | | | | | |\n"
    if marker in text:
        text = text.replace(marker, row, 1)
    else:
        # keep the table contiguous: insert after the last table row
        lines = text.split("\n")
        idx = max(i for i, l in enumerate(lines) if l.startswith("|"))
        lines.insert(idx + 1, row.rstrip("\n"))
        text = "\n".join(lines)
    LOG.write_text(text, encoding="utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("manifest")
    ap.add_argument("--only", default="")
    ap.add_argument("--model", default="")
    ap.add_argument("--n", type=int, default=1, help="variants per asset")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    m = json.loads(pathlib.Path(a.manifest).read_text(encoding="utf-8"))
    style = ""
    if m.get("style_file"):
        style = (ROOT / m["style_file"]).read_text(encoding="utf-8")
        # only the fenced block labelled STYLE is sent
        if "```style" in style:
            style = style.split("```style", 1)[1].split("```", 1)[0].strip()
    model_default = a.model or m.get("model", "gemini-2.5-flash-image")
    only = set(filter(None, a.only.split(",")))
    key = None if a.dry_run else api_key()
    today = datetime.date.today().isoformat()

    for asset in m["assets"]:
        if only and asset["id"] not in only:
            continue
        model = a.model or asset.get("model") or model_default
        prompt = (style + "\n\n" if asset.get("use_style", True) else "") + asset["prompt"]
        if asset.get("negative"):
            prompt += "\n\nAvoid: " + asset["negative"]
        parts = [{"text": prompt}]
        for ref in asset.get("refs", []):
            data = base64.b64encode((ROOT / ref).read_bytes()).decode()
            parts.append({"inlineData": {"mimeType": "image/png", "data": data}})
        for i in range(a.n):
            suffix = f"_v{i+1}" if a.n > 1 else ""
            out = ROOT / (asset["out"][:-4] + suffix + ".png")
            print(f"[{asset['id']}] {model} -> {out.relative_to(ROOT)}")
            if a.dry_run:
                print(prompt[:300] + "...\n")
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            try:
                img = extract_image(call(model, parts, asset.get("aspect"), key))
            except RuntimeError as e:
                print("  FAILED:", e)
                continue
            out.write_bytes(img)
            out.with_suffix(".json").write_text(json.dumps({
                "id": asset["id"], "model": model, "aspect": asset.get("aspect"),
                "prompt": prompt, "refs": asset.get("refs", []), "date": today}, indent=2), encoding="utf-8")
            log_row(today, str(out.relative_to(ROOT)).replace("\\", "/"), asset.get("use", ""), model, prompt)
            print("  ok", len(img) // 1024, "KB")


if __name__ == "__main__":
    main()
