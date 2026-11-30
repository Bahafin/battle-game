# Refought: free options for before/after and gameplay videos

Research date: 2026-11-30. Public sources only. Nothing was installed, downloaded, signed up for or changed; nothing was committed. Claims marked **(unverified)** came from search snippets, secondary sources or memory, not from a page I read. Claims marked **(untested)** are commands I wrote but could not run, because ffmpeg is not installed here.

## 0. What this PC and repo already have

| Item | Finding |
|---|---|
| OS | Windows 10 Home 22H2 (build 19045) |
| Hardware | Intel i5-7200U (2 cores), 8 GB RAM, Intel HD Graphics 620 only, no NVIDIA/AMD GPU |
| Unity editor | `C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe` (also a second folder `C:\Program Files\Unity 6000.3.29f1`) |
| Xbox Game Bar | Installed (`Microsoft.XboxGamingOverlay`, `XboxGameOverlay`) |
| Not found | ffmpeg, OBS, DaVinci Resolve, Shotcut, Kdenlive, Blender, ImageMagick, NVIDIA/AMD tools. `where`/`Get-Command` and Program Files scans found nothing. Python 3.15 and git exist. |
| Snipping Tool video | **Not usable here.** Snipping Tool screen recording is a Windows 11 feature (secondary sources, **unverified**). This PC is Windows 10. |
| Repo | Windows player exists at `Builds\Windows\Refought.exe` (built 2026-11-29). `Builds\HistoricalBattles-Windows.zip` is dated 2026-11-28 22:48. |
| CI | `.github/workflows/ci.yml` Unity jobs are skipped unless `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` secrets exist. |

Consequence: the PC is weak (integrated GPU, 2 cores). Recording at 1280x720 is fine. Heavy editing, 4K, or DaVinci Resolve will be slow; prefer a lighter editor (Shotcut or ffmpeg) unless the owner has a better machine.

Code facts that matter for recording (read from the repo):
- UI is IMGUI: `BattleView.OnGUI()` in `Assets/Game/Unity/BattleView.cs`. IMGUI draws straight to the screen after cameras, so it is not part of any camera render texture.
- `BattleView.cs` starts a battle with `seed = DateTime.UtcNow.Ticks`, so a battle is **not** reproducible today. Some effects use `UnityEngine.Random` (hit shakes), also unseeded. `Application.targetFrameRate = 60` is set in the view.
- The simulation in `Assets/Game/Core` (`BattleSession`, `TurnResolver`) is plain C# and takes a seed plus orders, so a scripted run is feasible, but a small driver is missing (see 1.2).
- Presentation (tweens, camera, replay steps) runs on Unity's frame time, so `Time.captureFramerate` would make it frame-exact, provided nothing uses real time. I did not audit this.

## 1. Capturing gameplay for free (ranked for this project)

### Ranking

| Rank | Method | Cost | Fit |
|---|---|---|---|
| 1 | **OBS Studio** on the Windows player (windowed 1280x720) | Free | Best default. Reliable, no time limit, no watermark, records the real IMGUI look. |
| 2 | **ffmpeg** `gdigrab` of the player window | Free | Scriptable, repeatable, no GUI. Good for automation by the assistant. Weak on a 2-core CPU at 60 fps (use `-preset ultrafast`, or record near-lossless and re-encode later). |
| 3 | **Deterministic offline render** (scripted run + `Time.captureFramerate` + `ScreenCapture`), frames then ffmpeg | Free | Best quality (no dropped frames, any frame rate), best for before/after of the *new* build. Needs about half a day of code. |
| 4 | **Xbox Game Bar** (Win+Alt+R) | Free | Zero setup, built in. Fixed quality presets, can only record one app window, no scene control. Fine for quick dev-log clips. |
| 5 | **iPhone built-in screen recording** | Free | Only way to show the real iOS look and safe-area layout. Needs a TestFlight or dev build on a device (iOS signing is still pending per project notes). |
| 6 | Unity Recorder package | Free | Works, but editor-only and needs workarounds for IMGUI (see 1.2). Rank below the deterministic route. |
| 7 | NVIDIA ShadowPlay / AMD ReLive | Free | **Not applicable**: this PC has neither GPU. Intel has no equivalent that I verified. |
| n/a | Windows 11 Snipping Tool video | Free | Not available on this Windows 10 PC. |
| n/a | GitHub Actions headless render | Free tier | Not realistic now (see 1.4). |

### 1.1 Recording the Windows build

**OBS Studio.** Official page describes it as "Free and open source software for video recording and live streaming", with Windows 10/11, macOS and Linux builds, version 33.0.3 listed, and no watermark or limit mentioned. Source: https://obsproject.com/. Licence name (GPL-2.0) not confirmed on that page **(unverified)**. Suggested settings: Window Capture or Game Capture of `Refought.exe`, base and output 1280x720, 30 or 60 fps, MKV or MP4 (`Settings > Output`, "Hardware (QSV)" for Intel to save CPU; **untested** on this machine), then remux. Note: the owner must download and install it; I am not allowed to. A portable zip install avoids admin rights.

**ffmpeg.** `gdigrab` is documented at https://ffmpeg.org/ffmpeg-devices.html (inputs `desktop`, `title=window_title`, `hwnd=`; options `framerate`, `draw_mouse`, `offset_x/offset_y`, `video_size`). Example (**untested**):

```
ffmpeg -f gdigrab -framerate 30 -draw_mouse 0 -i title=Refought -c:v libx264 -preset ultrafast -crf 16 -pix_fmt yuv420p raw.mp4
```

`ddagrab` (Desktop Duplication, lower overhead than GDI) exists as a filter source in section 18 of https://ffmpeg.org/ffmpeg-filters.html. I could not read its option list through the fetch tool, so the following is from memory **(unverified, untested)**:

```
ffmpeg -f lavfi -i ddagrab=framerate=60:output_idx=0:draw_mouse=0:video_size=1280x720:offset_x=0:offset_y=0,hwdownload,format=bgra -c:v libx264 -preset ultrafast -crf 16 -pix_fmt yuv420p raw.mp4
```

`ddagrab` captures a monitor region, not a window, so the game window must sit at known coordinates. Caveat: a windowed 1280x720 player on a laptop with display scaling at 125% or 150% can shift coordinates; run at 100% scaling or capture by window title with `gdigrab`.

**Xbox Game Bar.** Frame rate setting offers 30 or 60 fps (Microsoft: Settings > Gaming > Captures; quality sets both fps and bitrate). The specific Microsoft page I tried returned 404, so I rely on a search summary of a Microsoft Learn answer: https://learn.microsoft.com/en-us/answers/a/7385367 . Maximum recording length is configurable; a claim of "up to 4 hours" came from a third-party guide **(unverified)**. Output is MP4 into `Videos\Captures`. Limits (from general knowledge, **unverified**): records only a focused app window, not the desktop or File Explorer.

**NVIDIA/AMD recorders:** n/a on this hardware.

### 1.2 Recording from inside Unity

**Unity Recorder package** (`com.unity.recorder`, docs v5.1.8):
- Free package from the Unity registry; outputs video, animated GIF, image sequences, EXR, audio. Source: https://docs.unity3d.com/Packages/com.unity.recorder@5.1/manual/index.html .
- The docs say it "is designed to work only in the Unity Editor in Play mode", so it cannot record a built player.
- **Batch mode: does not work for recording.** Known issues: "Recording never starts when the Editor runs with `-batchmode`" because the graphics pipeline is not initialised. Source: https://docs.unity3d.com/Packages/com.unity.recorder@5.1/manual/KnownIssues.html . (The manual also has a command-line section; that route needs a graphics-enabled editor run, not `-batchmode`. I could not load that page, 404.)
- Movie Recorder records the focused Game view only; Simulator view is not recordable. Only built-in Unity audio is recorded.
- Unity 6 compatibility: no package version statement in the pages I read. A forum thread reports "Movie from Game View returns black" on Unity 6.1/6.2 **(unverified, search title only)**: https://discussions.unity.com/t/unity-recorder-movie-from-game-view-returns-black-unity-6-1-6-2/1679336
- **IMGUI:** no documentation says whether `OnGUI` content is captured. A forum report says an OnGUI-based UI was not captured **(unverified)**: https://adventurecreator.org/forum/discussion/comment/23607 . Treat OnGUI capture as "must test before relying on it".
- Verdict: not the first choice for this project because the UI is IMGUI, and the PC is slow. Use only if a quick test shows the Game View source includes the UI.

**Deterministic offline render (recommended for the polished "after" clips).** Idea: replay a recorded run (seed + orders) in the editor or a player, force a fixed time step, and write one PNG per frame, then encode with ffmpeg. Design:
1. Add a tiny "replay driver" (a MonoBehaviour or `-executeMethod`): reads a JSON with `seed`, battle id and per-turn orders, starts `BattleSession.Start(def, side, difficulty, seed)` instead of `DateTime.UtcNow.Ticks`, then feeds each turn's orders and triggers the existing turn replay. Needs a seed override on `BattleView` and a seeded `UnityEngine.Random.InitState(seed)` (hit shakes use it).
2. Set `Time.captureFramerate = 30` (or 60) at start. Unity then advances `Time.deltaTime` by exactly 1/30 s per frame and renders as slowly as needed, so no frame is dropped. Reference page: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/time/captureframerate (it only documents that the value is the rounded inverse of `captureDeltaTime`; audio and `timeScale` behaviour are not described there). Caveats: it is an integer (30, 60, not 29.97); anything that reads real time (`Time.realtimeSinceStartup`, `DateTime`, Coroutines with `WaitForSecondsRealtime`) will not follow it. Also `Application.targetFrameRate` (set to 60 in `BattleView`) must not fight it (set it to -1 or leave it; captureFramerate takes priority, **unverified**).
3. Each frame, at end of frame, call `ScreenCapture.CaptureScreenshot(path)` (the common pattern; it captures what the screen shows, which I expect includes IMGUI, **unverified, test first**) or `ScreenCapture.CaptureScreenshotAsTexture()` inside `yield return new WaitForEndOfFrame()`. Do **not** use a camera `RenderTexture`: it will miss all OnGUI elements.
4. Encode: `ffmpeg -framerate 30 -i frames/%05d.png -c:v libx264 -crf 14 -pix_fmt yuv420p out.mp4` (**untested**).
5. Run it as a **windowed (non-batch) player or editor** on the PC. `-batchmode` disables rendering, and `-nographics` makes it worse. Do not use either.
Cost and size: PNG at 1280x720 is about 1 to 1.5 MB per frame (estimate); a 30 s clip at 30 fps is about 900 frames, about 1 GB, so write to a scratch folder and delete it afterward. On this PC expect render slower than real time but fine.

IMGUI notes: all UI goes through `OnGUI`, which fires per rendered frame, so with `captureFramerate` it stays in step with the simulation. Mouse input is not replayed; the driver must call the same methods the buttons call, not click them. Screen-size dependent layout (`ScreenLayout`, safe area) is computed at runtime; set the player resolution to the target size (e.g. 1920x1080 or a portrait 886x1920) before recording, and an iPhone-shaped portrait frame needs the same safe-area inputs as on a device (use `Screen.safeArea` simulation, which I did not check).

### 1.3 iPhone screen recording

- Built in (Control Centre > Screen Recording); records at the device's native resolution, can include mic audio. The result is the app's real look, notch and safe areas included. Apple's App Store preview page says previews must be captured to spec (see section 4); an iPhone recording is the standard source for those.
- Requirements: the app on a device. iOS signing and bundle id are still pending (per project memory), so this is blocked until a signed TestFlight or Xcode build exists. Fallback: use the Windows player at a portrait resolution (e.g. 886x1920) to mimic the layout; label it as "preview" and do not submit it as the real iOS capture.
- Transfer: AirDrop or USB to a Mac. Without a Mac, Windows Photos import or iCloud for Windows works **(unverified)**.
- To avoid the status bar and touch dots clutter: enable Do Not Disturb, and the iOS "Show touches" is only in Accessibility settings (AssistiveTouch). Not tested.

### 1.4 CI route

**Not realistic now.** (a) The Unity jobs in `ci.yml` are disabled until Unity licence secrets exist. (b) Standard GitHub-hosted runners have no GPU (GPU runners are "larger runners" on Team/Enterprise plans, https://docs.github.com/en/actions/concepts/runners/github-hosted-runners), so rendering would need software rendering (Mesa llvmpipe with Xvfb on Linux, or a Windows runner with WARP) and a Unity licence activated for a rendering run. That is possible in principle but fragile and slow, and the IMGUI-capture questions remain. (c) Free minutes and exact runner specs: not confirmed (the page did not list them). Recommendation: skip; render locally.

## 2. "Before" footage

The first playtest build is identifiable and **already built**:
- Commit `b490a99` (2026-11-28 22:47:36 -0500, "Windows: windowed 1280x720 player, CI Windows build").
- `Builds\HistoricalBattles-Windows.zip` was written at 2026-11-28 22:48, one minute later: 181 files, contains `HistoricalBattles.exe` (the game was renamed Refought later, commit `f0af8ab`). This is almost certainly that build.
- So the cheapest "before" is: unzip that file into a **new empty folder outside the repo** (it is untrusted build output from our own repo, but extract it separately anyway) and record it with OBS. Expected time: about 5 minutes. I did not run it.
- Caveat: that build's seed and AI are random per run, and its UI is not step-by-step replay, so "before" footage will not match "after" turn for turn. For a true like-for-like, the old build needs the same scripted driver, or the owner accepts the same scenario (Cannae, same side) with similar opening moves.

If a rebuild is needed (for example, to add the driver to the old code or capture at another size):
1. `git worktree add ..\refought-before b490a99` (a separate folder next to the repo; or `git clone` + `git checkout`). Do not touch the main working tree.
2. Run: `"C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath ..\refought-before -executeMethod <the BuildWindows method in Assets/Game/Editor/BuildScript.cs> -buildTarget Win64 -logFile before.log` (the exact method name and argument names must be read from `BuildScript.cs`, lines 56 to 90; it has `BuildWindows()` and an `Arg()` helper; argument names not checked). A Unity licence must be active on the PC.
3. Time: first open of a fresh project folder means a full import plus script compile. The current project's `Library` is 4.8 GB. Estimate on this i5-7200U with 8 GB RAM: 10 to 25 minutes for the first import, then 2 to 5 minutes for the build itself **(estimate, unverified)**. Close any open Unity instance on the same folder; two editors cannot share a project folder, which is why a second folder is needed. Disk: roughly 5 GB for the second `Library` (89 GB free on C:).
4. Record as in 1.1 or 1.2.

Other pre-design candidates if the owner wants a more refined "before": `0f49167` or its child `81f277b` (both 2026-11-29, before the first design commit `aa1ec2c`, the step-by-step replay). The build at `b490a99` is the one with no replay at all.

## 3. Editing, compositing, captions, audio

### 3.1 Editors

| Tool | Cost and limits | Notes |
|---|---|---|
| **Shotcut** | Free, open source. Store listing says no resolution/time/watermark limits (search summary of https://shotcut.org/ and the Microsoft Store page; licence text not read, **unverified**). | Lightest of the full editors; good for a 2-core PC. Has built-in text, wipe/transition filters, and keyframes. |
| **Kdenlive** | Free, open source (**licence unverified**; the official page was not reached). Windows installer exists. | More powerful timeline; heavier. |
| **OpenShot** | Free, open source (**unverified**). | Simple but less stable on long projects (opinion, **unverified**). |
| **DaVinci Resolve (free)** | Free version: Ultra HD up to 3840x2160 and up to 60 fps, 8-bit; Studio ($295) adds beyond-4K, 10-bit up to 120 fps and AI features. Source: https://www.blackmagicdesign.com/products/davinciresolve . Free-version Windows H.264/H.265 encoding is software only (GPU acceleration is Studio-only), per forum and Puget Systems pages (**mixed, unverified**). Requires a capable GPU and recommends 16 GB RAM (**unverified**) | **Not recommended on this PC** (Intel HD 620, 8 GB). No watermark in free export (not stated on the page I read; widely reported, **unverified**). Sign-in is not required to use it (**unverified**). |
| **CapCut (desktop/web)** | Free tier is **mixed**. CapCut help says exports are usually watermark-free but a watermark can appear with template ending clips, attribution-requiring stock assets, or the default outro; cancelling the Pro prompt on export gives a watermark "even at 1080p" (https://www.capcut.com/help/how-to-export-video-without-watermark, via search summary). Pro-tagged materials need Pro, **paid**; prices conflicted across sources ($7.99 to $19.99 per month), so **verify**. 4K may be limited on free (**unverified**). | **Terms (read, updated April 15, 2026, https://www.capcut.com/clause/terms-of-service):** you keep ownership ("We don't own your User Content"), but grant CapCut a "non-exclusive, royalty-free, perpetual, worldwide license that is transferable and sublicensable" for operating, developing and providing the services, plus use of your name/likeness as source. The terms say nothing explicit about AI training. Music: "NO RIGHTS ARE LICENSED WITH RESPECT TO SOUND RECORDINGS" unless the Materials License Agreement says otherwise. It needs an account. Recommendation: **avoid** for unreleased game footage; the owner must decide. |
| **Blender VSE** | Free, open source (licence not checked). | Can edit and render without extra tools. Heavy for a slow PC. Reasonable fallback for compositing. |
| **ffmpeg only** | Free. | Fully scriptable; best for the assistant to automate. No GUI timeline. |

Suggested: **Shotcut** for taste-driven edits (titles, music, pacing), **ffmpeg** for assembling, before/after and vertical crops.

### 3.2 ffmpeg: split-screen and animated wipe (all **untested**; ffmpeg not installed here)

Both assume `before.mp4` and `after.mp4`, same frame rate, 1280x720.

**Static split screen** (left half of "before", right half of "after", divider line, labels). Font path on Windows needs the escaped colon:

```
ffmpeg -i before.mp4 -i after.mp4 -filter_complex "[0:v]scale=1280:720,setsar=1,crop=640:720:0:0[l];[1:v]scale=1280:720,setsar=1,crop=640:720:640:0[r];[l][r]hstack=inputs=2[s];[s]drawbox=x=638:y=0:w=4:h=720:color=white:t=fill,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='BEFORE':x=20:y=20:fontsize=36:fontcolor=white:box=1:boxcolor=black@0.5,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='AFTER':x=660:y=20:fontsize=36:fontcolor=white:box=1:boxcolor=black@0.5[v]" -map "[v]" -c:v libx264 -crf 18 -pix_fmt yuv420p -shortest split.mp4
```

(Shows the left half of the old frame and the right half of the new frame at the same screen position, so the line sweeps nicely if the same scene is framed alike. To show whole frames side by side instead, use `hstack` of the two scaled to 960x540 and a 1920x540 canvas.)

**Animated wipe** (a slider moves left to right between t=1 s and t=4 s, revealing "after" over "before"), using `blend` with the pixel position (`X`, `W`, `T` are documented blend expression variables, **verify on your build**) plus a white bar via `overlay` with a per-frame x:

```
ffmpeg -i before.mp4 -i after.mp4 -f lavfi -i color=c=white:s=4x720:r=30 -filter_complex "[0:v][1:v]blend=all_expr='if(lte(X,W*clip((T-1)/3,0,1)),B,A)'[w];[w][2:v]overlay=x='W*clip((t-1)/3,0,1)-2':y=0:eval=frame:shortest=1[v]" -map "[v]" -c:v libx264 -crf 18 -pix_fmt yuv420p -t 8 wipe.mp4
```

(A = first input = before, B = after. If `T` in `blend` is unavailable in your build, the simpler fallback is a built-in transition: `ffmpeg -i before.mp4 -i after.mp4 -filter_complex "[0:v][1:v]xfade=transition=wipeleft:duration=1.5:offset=4[v]" -map "[v]" ...`, which needs both clips at the same size, frame rate and timebase, and gives a cut from the end of the first clip to the start of the second rather than a same-moment slider.)

### 3.3 Captions and subtitles
- Shotcut and Kdenlive have text and subtitle tracks. Burn in a `.srt` with ffmpeg: `ffmpeg -i in.mp4 -vf "subtitles=captions.srt:force_style='FontSize=28'" out.mp4` (**untested**; needs a build with libass, the common Windows builds have it, **unverified**).
- Most clips for social are watched muted, so burned-in captions are better than a sidecar file; for Steam and App Store use burned-in text or none (they have no caption-upload for trailers that I verified).

### 3.4 Free music and sound (commercial game trailer)

| Source | Licence (as read) | Obligation |
|---|---|---|
| **Kevin MacLeod / incompetech** | CC BY 4.0. FAQ: https://incompetech.com/music/royalty-free/faq.html | Credit format given: "Title Kevin MacLeod (incompetech.com)" and "Licensed under Creative Commons: By Attribution 4.0". Monetised YouTube allowed with credit. For games: put credits on a "Credits" screen and, if the game will be streamed, email the author to request whitelisting. Trailers are not specifically addressed ("probably fine with credit"). A paid licence exists for uses where credit cannot be shown (e.g. TV or radio ads). The music is copyrighted, not public domain. The page has no Content ID guidance; claims on YouTube can still happen, so keep the track title and ISRC to dispute them. The game's Credits screen already exists (title screen has credits). |
| **Pixabay** | "Pixabay Content License", terms last updated 20 October 2026. https://pixabay.com/service/terms/ and https://pixabay.com/service/license-summary/ | Free commercial and non-commercial use, modification allowed, **no attribution required** (Section 6: "You do not need to credit Pixabay or the contributor"). Prohibited: selling or distributing Content "on a Standalone basis", misleading or deceptive use, and use of recognisable people or marks in bad ways. The pages I read say nothing about Content ID or YouTube claims for music, so a claim risk remains **(unverified)**. Downloads may need a free account for some formats **(unverified)**; I did not sign up. |
| **Freesound** | Per sound: CC0, CC BY, CC BY-NC, or legacy Sampling+. https://freesound.org/help/faq/ | CC0: no credit needed. CC BY: credit sound title, uploader, link and licence. **CC BY-NC is not allowed for commercial use** and Sampling+ forbids commercial advertising, so filter to CC0 or CC BY only (the "Free Cultural Works" filter does this). **A registered account is required to download**; the owner must create it. |

Also consider (not verified here): Kenney.nl and OpenGameArt CC0 packs, YouTube Audio Library. Do not use any track found only via a CapCut library (the terms above give no rights to sound recordings).

Keep a `docs/marketing/music-credits.md` listing each track, URL, licence, and download date, so credits and disputes are easy.

## 4. Formats and platforms

### App Store app previews (source: https://developer.apple.com/help/app-store-connect/reference/app-information/app-preview-specifications/ , read)
- Optional; up to 3 per device size and language.
- Length 15 to 30 seconds. Max file size 500 MB. Frame rate **max 30 fps**. Poster frame default 5 s.
- Formats: .mov, .m4v, .mp4 with H.264 (up to High Profile Level 4.0, progressive, target 10 to 12 Mbps); .mov for ProRes 422 HQ (about 220 Mbps VBR).
- Audio: stereo AAC 256 kbps, 44.1 or 48 kHz.
- iPhone: 6.9", 6.7", 6.3", 6.1": **886x1920 portrait or 1920x886 landscape**. 5.5": 1080x1920 / 1920x1080. 4.7": 750x1334 / 1334x750. 4" : 1080x1920 / 1920x1080. 3.5" not supported. Smaller sizes are scaled from larger ones; if UI is the same you only need the largest.
- iPad: 13" 1200x1600 / 1600x1200, others similar (listed on the page).
- Content rules: the page lists none beyond the above. Apple's separate App Review Guidelines also require previews to show the app in use (**unverified**); do not use mock-ups or generative fakes (see 5).
- Our game's design is landscape-first, so use 1920x886 or 1920x1080 as needed. Convert to 30 fps: `-r 30`.

### Steam trailer (source: https://partner.steamgames.com/doc/store/trailer , read)
- Highest quality up to 1920x1080; 16:9 preferred (4:3 accepted); 30/29.97 or 60/59.94 fps; at least 5,000 kbps; .mov, .wmv, .mp4; H.264 + AAC preferred; 44 or 48 kHz audio, downmixed to stereo.
- No required length or file size on the page. Viewers decide in about 10 s, so open on gameplay. Steam recommends leading with gameplay from the player's view and ideally the in-game HUD.
- Custom thumbnail: a 1920x1080 frame from the video as .jpg or .png, avoid text. Processing can block a release if the trailer is still converting.

### Short-form vertical (TikTok, Reels, Shorts)
All sources I found are third-party, **not official**, and disagree on length and file size, so check each app before posting: most say 1080x1920 (9:16). Reels: up to about 3 minutes recorded in-app, uploads longer (sources differ, 90 s to 15 min); TikTok: up to 60 min in-feed, but 15 to 30 s performs best (per Sendible); Shorts: up to 3 minutes. See https://www.sendible.com/insights/social-media-video-specs , https://www.socialpilot.co/insights/social-media-video-sizes-cheat-sheet . Keep important content inside the central safe zone (platform UI covers bottom and right edges; **unverified**).

### Free vertical crops
- ffmpeg crop from a 1920x1080 recording (608x1080 slice, then scale up):
  `ffmpeg -i in.mp4 -vf "crop=608:1080:656:0,scale=1080:1920:flags=lanczos" -c:v libx264 -crf 18 -pix_fmt yuv420p vertical.mp4` (**untested**). 1.78x upscale, a bit soft; a 1920x1080 game capture is better than 1280x720 for this. The slice must be positioned (x=656 above) on the interesting part; a moving crop (follow the action) is a Shotcut keyframe job.
- Blur-pad, keeps whole frame:
  `ffmpeg -i in.mp4 -filter_complex "[0:v]split[a][b];[a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=30:5[bg];[b]scale=1080:-2[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2[v]" -map "[v]" -c:v libx264 -crf 18 -pix_fmt yuv420p vertical.mp4` (**untested**).
- Best of all: render the replay at a portrait resolution via the deterministic route in 1.2 so the layout is the game's own portrait/safe-area layout rather than a crop.

## 5. AI / generative video

Recommendation: **do not use generative video to depict gameplay or the UI.** Reasons: (1) generated video cannot reproduce exact hex maps, counters, text and unit numbers consistently (generic known weakness, not specifically verified here); (2) it would misrepresent the product, which App Store review and consumer-law rules treat as misleading; Apple's preview spec above expects captures of the app; (3) it creates disclosure obligations; (4) the project already documents an AI art policy and log (`docs/design/ai-art-log.md`, `docs/design/art-direction.md`; I did not read them, check them before any use).

Free tiers: I did not research any specific tool's current free tier, since the recommendation is not to use them for gameplay. If the owner wants, AI is acceptable for non-gameplay items such as a title-card background or a voice-over draft, but then the licence, free-tier limits, watermarks and commercial-use terms of that exact tool must be checked first. **No tool is recommended here.**

Disclosure rules:
- **Steam:** the Steamworks content survey (https://partner.steamgames.com/doc/gettingstarted/contentsurvey , read) disclosure concerns AI content that ships with the game and is consumed by players; development "efficiency" tools are "not the focus". That page did **not** state whether marketing assets need disclosure. Secondary news (PC Gamer, GamingOnLinux, January 2026 rewrite; **unverified**) says the survey's threshold question covers generative AI used for the game, store page, community assets and marketing materials, shown publicly in "About This Game". Treat marketing AI as **disclosable** and check the survey form itself.
- **Apple App Store:** I did not find an AI-specific rule for previews; the page I read lists none. Treat as **unknown**; fake or misleading previews risk rejection under the general guidelines (**unverified**).
- This also applies to AI music or voice. Pixabay's licence and CapCut's music terms (section 3) are separate issues.

## 6. Recommendation

### Pipeline (all free; owner approves the downloads)
1. **Before footage (30 min once):** unzip `Builds\HistoricalBattles-Windows.zip` into a new empty folder, record 1280x720 in OBS. Rebuild from `b490a99` only if needed (section 2).
2. **After footage, quick path (per clip about 20 to 40 min):** record `Builds\Windows\Refought.exe` in OBS at 1280x720 (or 1920x1080 for the vertical crops). Take 3 or 4 attempts, keep the best.
3. **After footage, polished path (one-time about half a day of coding, then about 5 min per clip):** seed override, replay driver, `captureFramerate`, `ScreenCapture` frames, ffmpeg encode. Gives repeatable clips, any resolution (886x1920 portrait for the App Store, 1080x1920 for socials), and exact before/after alignment if the old build also gets the driver (it would need a small backport, extra effort).
4. **Edit (about 30 to 60 min per clip):** Shotcut for titles and music; ffmpeg for the split and wipe, 30 fps conversion, and vertical outputs.
5. **Audio:** one Kevin MacLeod track with credit (add to Credits screen and video description), or Pixabay (no credit needed), sound effects from Freesound CC0 only.
6. **Deliver:** MP4 H.264 AAC, 1920x1080 30 or 60 fps (Steam), 30 fps (App Store), 1080x1920 (socials).

### First five clips
1. **Before/after wipe**, same opening (Cannae, same side): flat hexes and instant resolution to the parchment map and counters; 10 to 15 s; the hero marketing clip.
2. **Turn replay**: orders issued, then step-by-step replay with arrows and summary card; 15 to 30 s (also the App Store preview candidate once on an iPhone).
3. **Flank attack** at Cannae: Carthaginian cavalry or wing envelops; 10 to 20 s.
4. **Rout**: a formation breaks and flees; 10 s (good for shorts).
5. **Briefing and title screen**: battle briefing, 10 to 15 s (also a Thermopylae teaser; the data exist).

### Decisions or approvals needed from the owner
- Approve installing OBS Studio, ffmpeg and Shotcut (all free; downloads need the owner's consent; I can't install). Installers go to the PC without admin if portable.
- Whether to avoid CapCut (recommended) and DaVinci Resolve (recommended against on this hardware).
- Music: choose among Kevin MacLeod (credit needed), Pixabay or Freesound CC0; approve creating a Freesound account, since I may not create accounts.
- Whether to spend developer time on the replay driver (half a day) or accept hand-recorded clips.
- Which commit is "before": `b490a99` (the zip) recommended.
- Marketing disclosure stance if any AI-made asset is used (recommended: none).
- Anything costing money: nothing in this plan costs money. Items that would: DaVinci Resolve Studio ($295), CapCut Pro, Kevin MacLeod standard licence (price not checked).

### What the assistant can automate vs. what needs a person
- **I can do end to end:** write the replay driver and seed override; write the PNG-sequence capture script; write all ffmpeg commands and a script that builds the before/after, wipes, vertical and App Store versions; unzip the old build; build the old commit in a worktree with Unity batch mode; set up a credits file; validate outputs with ffprobe (resolution, fps, codec, length) against the specs above.
- **Needs a person:** installing the tools, running OBS or Game Bar for hand-recorded clips, anything on a real iPhone (recording, signing), picking music and approving licences/accounts, taste decisions (pacing, which moments to show, captions copy), and the first look at each clip for quality. The first test of whether IMGUI is captured must be seen by a human (or checked by me by reading a frame).

### Open verification items
IMGUI capture by `ScreenCapture` and Unity Recorder; `ddagrab` syntax; `blend` `T` variable; whether the old zip's UI is really the "flat hexes" look (not run); Resolve free export codecs on Windows; Windows 11 Snipping Tool details; official specs for social platforms.
