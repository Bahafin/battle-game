#!/usr/bin/env python3
"""Short promo videos (Instagram style) for each battle, horizontal 16:9 (1920x1080) and vertical 9:16 (1080x1920).

  python tools/video/make_promo.py --battle cannae --exe C:\\path\\Refought.exe          # records the battle, then makes both formats
  python tools/video/make_promo.py --battle cannae --clip raw.mp4                        # reuse an existing recording
  python tools/video/make_promo.py --battle cannae --frames C:\\path\\frames_dir          # reuse recorder PNG frames
  python tools/video/make_promo.py --all --exe ...                                       # every battle in promos.json
Options: --format 16x9|9x16|both  --seconds 24  --out out/promos  --size 1280x720  --maxseconds 90  --vcrop 0.62  --skip 0

Footage comes from the in-game recorder (RecordingOptions.cs: -record -battle -side -seed -fps -maxseconds): the AI plays itself, the
same seed gives the same footage. The recording is sped up to fit the target length, then: a hook in the first 2 seconds, timed captions
from promos.json (each tagged with its ledger row), an end card, and a synthesised audio bed (sine drone plus soft drum pulse; no
music, no samples, nothing copyrighted). Needs ffmpeg and ffprobe on PATH and the Georgia font (falls back to any serif).
Output goes to out/ by default, which is git-ignored.
"""
import argparse, json, os, shutil, subprocess, sys, tempfile, textwrap

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = "C\\:/Windows/Fonts/georgia.ttf"
FONT_B = "C\\:/Windows/Fonts/georgiab.ttf"
INK = "0x2B1C12"
FORMATS = {"16x9": (1920, 1080), "9x16": (1080, 1920)}


def run(cmd, cwd=None):
    r = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True)
    if r.returncode != 0:
        raise SystemExit("command failed: %s\n%s" % (" ".join(cmd[:6]), r.stderr[-1500:]))
    return r.stdout


def duration(path):
    return float(run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path]).strip())


def record(exe, battle, side, seed, size, maxseconds, workdir):
    frames = os.path.join(workdir, "frames")
    os.makedirs(frames, exist_ok=True)
    w, h = size.split("x")
    subprocess.run([exe, "-screen-fullscreen", "0", "-screen-width", w, "-screen-height", h, "-record", frames, "-battle", battle, "-side", str(side),
                    "-seed", str(seed), "-fps", "30", "-maxseconds", str(maxseconds)], check=False)
    return frames


def frames_to_clip(frames, out):
    if len([n for n in os.listdir(frames) if n.startswith("frame_")]) < 10:
        raise SystemExit("fewer than 10 frames in %s: the game did not record (is the build newer than RecordingOptions.cs?)" % frames)
    run(["ffmpeg", "-loglevel", "error", "-y", "-framerate", "30", "-i", os.path.join(frames, "frame_%06d.png"), "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", out])


def write_text(workdir, name, text, width):
    path = os.path.join(workdir, name)
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(textwrap.wrap(text, width)))
    return name


def drawtext(textfile, size, y, t0, t1, bold=False, fade=0.25):
    return ("drawtext=fontfile='%s':textfile=%s:fontsize=%d:fontcolor=white:borderw=3:bordercolor=%s:box=1:boxcolor=%s@0.6:boxborderw=22:line_spacing=10:"
            "x=(w-text_w)/2:y=%s:enable='between(t,%s,%s)':alpha='min(1,(t-%s)/%s)'") % (FONT_B if bold else FONT, textfile, size, INK, INK, y, t0, t1, t0, fade)


def build(battle, spec, end, clip, fmt, total, out_path, workdir, vcrop, skip=0.0):
    W, H = FORMATS[fmt]
    vertical = fmt == "9x16"
    main_len = total - 3.0
    wrap = 22 if vertical else 40
    fs_hook, fs_cap = (84, 54) if vertical else (92, 50)
    factor = max((duration(clip) - skip) / main_len, 0.25)
    chain = []
    if vertical:   # blurred, darkened copy as background; the centre of the footage fills the middle band
        chain.append("[0:v]trim=start=%.2f,setpts=PTS-STARTPTS,setpts=PTS/%.4f,trim=duration=%.2f,setpts=PTS-STARTPTS,split[a][b]" % (skip, factor, main_len))
        chain.append("[a]scale=%d:%d:force_original_aspect_ratio=increase,crop=%d:%d,boxblur=30:5,eq=brightness=-0.18[bg]" % (W, H, W, H))
        chain.append("[b]crop=iw*%s:ih,scale=%d:-2[fg]" % (vcrop, W))
        chain.append("[bg][fg]overlay=(W-w)/2:(H-h)/2[v0]")
    else:
        chain.append("[0:v]trim=start=%.2f,setpts=PTS-STARTPTS,setpts=PTS/%.4f,trim=duration=%.2f,setpts=PTS-STARTPTS,scale=%d:%d:force_original_aspect_ratio=decrease,pad=%d:%d:(ow-iw)/2:(oh-ih)/2:color=%s[v0]" % (skip, factor, main_len, W, H, W, H, INK))
    texts = []
    hook = write_text(workdir, "hook.txt", spec["hook"], 16 if vertical else 30)
    filters = [drawtext(hook, fs_hook, "h*0.10" if vertical else "h*0.10", 0.0, 2.0, bold=True, fade=0.15)]
    caps = spec["captions"]
    span = (main_len - 2.2) / len(caps)
    for i, c in enumerate(caps):
        t0 = 2.2 + i * span
        name = write_text(workdir, "cap%d.txt" % i, c["text"], wrap)
        filters.append(drawtext(name, fs_cap, "h*0.80" if vertical else "h*0.78", "%.2f" % t0, "%.2f" % (t0 + span - 0.15)))
    # a small title chip after the hook
    chip = write_text(workdir, "chip.txt", spec["title"], 30)
    filters.append(drawtext(chip, 40 if vertical else 36, "h*0.06" if vertical else "h*0.05", 2.0, "%.2f" % main_len, bold=True))
    chain.append("[v0]" + ",".join(filters) + "[v1]")
    # end card
    e1 = write_text(workdir, "end1.txt", end["line1"], 20)
    e2 = write_text(workdir, "end2.txt", end["line2"], 30 if vertical else 40)
    chain.append("color=c=%s:s=%dx%d:d=3:r=30,format=yuv420p,%s,%s[v2]" % (INK, W, H, drawtext(e1, 150 if vertical else 140, "(h-text_h)/2-110", 0, 3, bold=True, fade=0.3),
                                                                      drawtext(e2, 54 if vertical else 50, "(h-text_h)/2+70", 0.4, 3, fade=0.3)))
    chain.append("[v1]format=yuv420p,fps=30[v1f]")
    chain.append("[v1f][v2]concat=n=2:v=1:a=0[v]")
    # synthesised audio: drone (two sines) plus a soft drum pulse, faded in and out
    aud = ("aevalsrc='0.10*sin(2*PI*82.4*t)+0.07*sin(2*PI*123.5*t)+0.35*sin(2*PI*58*t)*exp(-7*mod(t,0.9))*(0.5+0.5*sin(2*PI*t/%.1f))':d=%.2f:s=44100,"
           "afade=t=in:d=1.2,afade=t=out:st=%.2f:d=1.5,aformat=channel_layouts=stereo[a]") % (total, total, total - 1.5)
    chain.append(aud)
    cmd = ["ffmpeg", "-loglevel", "error", "-y", "-i", clip, "-filter_complex", ";".join(chain), "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-crf", "20",
           "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", "-t", "%.2f" % total, out_path]
    run(cmd, cwd=workdir)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--battle"); ap.add_argument("--all", action="store_true")
    ap.add_argument("--exe"); ap.add_argument("--clip"); ap.add_argument("--frames")
    ap.add_argument("--format", default="both", choices=["16x9", "9x16", "both"])
    ap.add_argument("--seconds", type=float, default=24.0)
    ap.add_argument("--out", default=os.path.join(HERE, "..", "..", "out", "promos"))
    ap.add_argument("--size", default="1280x720"); ap.add_argument("--maxseconds", type=int, default=90)
    ap.add_argument("--vcrop", default="0.62")
    ap.add_argument("--skip", type=float, default=0.0, help="seconds of raw footage to drop at the start (the map takes a few seconds to paint)")
    a = ap.parse_args()
    data = json.load(open(os.path.join(HERE, "promos.json"), encoding="utf-8"))
    ids = list(data["battles"]) if a.all else [a.battle]
    if not ids or ids == [None]: raise SystemExit("give --battle <id> or --all")
    os.makedirs(a.out, exist_ok=True)
    for b in ids:
        spec = data["battles"][b]
        work = tempfile.mkdtemp(prefix="promo_" + b + "_")
        try:
            clip = a.clip
            if not clip:
                frames = a.frames or record(a.exe, b, spec["side"], spec["seed"], a.size, a.maxseconds, work) if (a.frames or a.exe) else None
                if not frames: raise SystemExit("give --exe, --frames or --clip")
                clip = os.path.join(work, "raw.mp4")
                frames_to_clip(frames, clip)
            for fmt in (["16x9", "9x16"] if a.format == "both" else [a.format]):
                out = os.path.abspath(os.path.join(a.out, "%s_%s.mp4" % (b, fmt)))
                build(b, spec, data["end"], os.path.abspath(clip), fmt, a.seconds, out, work, a.vcrop, a.skip)
                print("wrote", out)
        finally:
            shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    main()
