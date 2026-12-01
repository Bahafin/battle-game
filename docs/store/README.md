# Store assets

## App Store screenshots
`tools/store/make-screenshots.ps1` makes them from the Windows build, for every battle, with the game playing itself on a fixed seed (same build and seed give the same pictures). Four per battle and size: briefing, a fight (a hit landing, with its loss number and badges), the end-of-turn summary, and the result.

```
powershell -File tools\store\make-screenshots.ps1 -Exe Builds\Windows\Refought.exe -Out docs\store\screenshots
```

| Size set | Pixels | Made by default | Notes |
|---|---|---|---|
| iPhone 6.9-inch, landscape | 2868 x 1320 | yes | window 956x440, captured at 3x |
| iPad 13-inch, landscape | 2752 x 2064 | yes | window 1376x1032, captured at 2x |
| iPhone 6.9-inch, portrait | 1320 x 2868 | only with `-Sizes iphone-portrait` | the app is landscape-only and its layout is not designed for portrait: do not upload |

The PNGs are 1 to 5 MB each, so `docs/store/screenshots/**/*.png` is git-ignored; only `contact-sheet.jpg` (all pictures, small) is kept in git. Re-run the script to regenerate them.

How it works: `ShotOptions.cs` (command-line switches) and `BattleViewShots.cs` (the driver). A window cannot be larger than the desktop, so the game runs in a smaller window and Unity saves the PNG at a multiple of it, with the interface sized in points as on the device. No score is sent, nothing is saved, tips are off.

Before uploading, look at the pictures: the fixed seed shows an AI-played battle, so check each shows a moment worth showing, and that no text is cut off. Apple reviews screenshots against the app, so they must show the real game (they do: they are the game).

## Not here yet
- App preview videos: `tools/video/make-video.ps1`.
- Store capsule art, description text, keyword list and age-rating answers.
