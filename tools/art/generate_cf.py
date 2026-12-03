#!/usr/bin/env python3
"""Generate Refought art with Black Forest Labs FLUX models on Cloudflare Workers AI, from a manifest.

  python tools/art/generate_cf.py tools/art/manifest-test.json [--only id1,id2] [--model @cf/black-forest-labs/flux-1-schnell]
         [--out-dir DIR] [--n 1] [--steps 6] [--width 1024 --height 576] [--dry-run]

Credentials (never written to the repo, logs or outputs): CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID, or the files
~/.refought/cloudflare_token and ~/.refought/cloudflare_account.

Same manifest as generate.py (the Gemini tool): the style block of docs/design/art-prompts.md is prepended to every prompt. For each
image it writes <out>.png and <out>.json (exact prompt, model, size, steps, seed) and, unless --out-dir is given, a row in docs/design/ai-art-log.md.
"""
import argparse, base64, datetime, json, os, pathlib, random, sys, urllib.error, urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[2]
LOG = ROOT / "docs" / "design" / "ai-art-log.md"
DEFAULT_MODEL = "@cf/black-forest-labs/flux-1-schnell"


def secret(env, fname):
    v = os.environ.get(env)
    if v:
        return v.strip()
    f = pathlib.Path.home() / ".refought" / fname
    if f.exists():
        return f.read_text().strip()
    sys.exit(f"Missing {env} (or ~/.refought/{fname})")


def multipart(fields):
    boundary = "----refought" + str(random.getrandbits(48))
    body = b""
    for k, v in fields.items():
        body += f'--{boundary}\r\nContent-Disposition: form-data; name="{k}"\r\n\r\n{v}\r\n'.encode()
    body += f"--{boundary}--\r\n".encode()
    return body, f"multipart/form-data; boundary={boundary}"


def run(model, params, token, account):
    url = f"https://api.cloudflare.com/client/v4/accounts/{account}/ai/run/{model}"
    if "flux-2" in model:  # the FLUX.2 models take a multipart form
        data, ctype = multipart({k: str(v) for k, v in params.items()})
    else:
        data, ctype = json.dumps(params).encode(), "application/json"
    req = urllib.request.Request(url, data=data, headers={"Authorization": f"Bearer {token}", "Content-Type": ctype})
    try:
        with urllib.request.urlopen(req, timeout=240) as r:
            raw = r.read()
            ct = r.headers.get("Content-Type", "")
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"HTTP {e.code}: {e.read().decode(errors='replace')[:400]}")
    if ct.startswith("image/"):
        return raw
    d = json.loads(raw)
    img = (d.get("result") or {}).get("image") or d.get("image")
    if not img:
        raise RuntimeError("No image in response: " + str(d)[:300])
    return base64.b64decode(img)


def log_row(date, rel, use, model, prompt_file):
    text = LOG.read_text(encoding="utf-8")
    row = f"| {date} | `{rel}` | {use} | Cloudflare Workers AI | {model} | BFL terms of service (see log header) | prompt in `{prompt_file}` | none yet |"
    marker = "| | | | | | | | |"
    if marker in text:
        text = text.replace(marker, row, 1)
    else:
        lines = text.split("\n")
        idx = max(i for i, l in enumerate(lines) if l.startswith("|"))
        lines.insert(idx + 1, row)
        text = "\n".join(lines)
    LOG.write_text(text, encoding="utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("manifest")
    ap.add_argument("--only", default="")
    ap.add_argument("--model", default=DEFAULT_MODEL)
    ap.add_argument("--out-dir", default="")
    ap.add_argument("--n", type=int, default=1)
    ap.add_argument("--steps", type=int, default=6)
    ap.add_argument("--width", type=int, default=0)
    ap.add_argument("--height", type=int, default=0)
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    m = json.loads(pathlib.Path(a.manifest).read_text(encoding="utf-8"))
    style = ""
    if m.get("style_file"):
        style = (ROOT / m["style_file"]).read_text(encoding="utf-8")
        if "```style" in style:
            style = style.split("```style", 1)[1].split("```", 1)[0].strip()
    only = set(filter(None, a.only.split(",")))
    token = account = None
    if not a.dry_run:
        token, account = secret("CLOUDFLARE_API_TOKEN", "cloudflare_token"), secret("CLOUDFLARE_ACCOUNT_ID", "cloudflare_account")
    today = datetime.date.today().isoformat()
    sizes = {"1:1": (1024, 1024), "16:9": (1024, 576), "3:4": (768, 1024), "4:3": (1024, 768)}

    for asset in m["assets"]:
        if only and asset["id"] not in only:
            continue
        prompt = (style + "\n\n" if asset.get("use_style", True) else "") + asset["prompt"]
        if asset.get("negative"):
            prompt += "\n\nAvoid: " + asset["negative"]
        w, h = (a.width, a.height) if a.width and a.height else sizes.get(asset.get("aspect", "1:1"), (1024, 1024))
        for i in range(a.n):
            seed = random.randint(1, 2**31 - 1)
            suffix = f"_v{i+1}" if a.n > 1 else ""
            base = (pathlib.Path(a.out_dir) / pathlib.Path(asset["out"]).name) if a.out_dir else ROOT / asset["out"]
            out = base.with_name(base.stem + suffix + ".png")
            print(f"[{asset['id']}] {a.model} {w}x{h} seed {seed} -> {out}")
            if a.dry_run:
                continue
            params = {"prompt": prompt, "width": w, "height": h, "seed": seed}
            if "schnell" in a.model:
                params = {"prompt": prompt, "steps": a.steps}   # schnell takes only a prompt and steps (no seed, no size)
            try:
                img = run(a.model, params, token, account)
            except RuntimeError as e:
                print("  FAILED:", e)
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_bytes(img)
            meta = out.with_suffix(".json")
            meta.write_text(json.dumps({"id": asset["id"], "model": a.model, "width": w, "height": h, "seed": seed, "steps": a.steps,
                                        "prompt": prompt, "date": today}, indent=2), encoding="utf-8")
            if not a.out_dir:
                log_row(today, str(out.relative_to(ROOT)).replace("\\", "/"), asset.get("use", ""), a.model, str(meta.relative_to(ROOT)).replace("\\", "/"))
            print("  ok", len(img) // 1024, "KB")


if __name__ == "__main__":
    main()
