# Refought: screen layout contract (safe area and bands)

Rule: **a hex is never under a panel.** The map camera renders only into the part of the screen that no UI band uses, so every hex that is on screen can be tapped, and UI can never swallow a map tap.

## How it works

- `Assets/Game/Unity/ScreenLayout.cs` holds the pure maths (no UnityEngine types, unit-tested):
  - `SafeAreaTopLeft`: converts `Screen.safeArea` (physical pixels, origin bottom-left) to a top-left-origin box clamped to the screen. An empty or missing safe area falls back to the whole screen.
  - `Split`: cuts the safe area into a top band, a bottom band, a right band and the map in the rest.
  - `ToCameraRect`: converts the map box to the bottom-left normalised rectangle `Camera.rect` needs.
- `BattleView.ApplyLayout()` runs every frame (so rotation, safe-area changes and panels opening or closing are all handled): it reads the safe area, builds the bands, and sets the map camera's viewport with `CameraRig.SetViewport`. A second "backdrop" camera paints the table colour behind everything, so the bands and notch margins have a background.
- IMGUI works in the same physical pixels as `Screen.safeArea`, with the origin at the top-left. All UI is drawn inside a `GUI.BeginGroup(safe)`, and band rectangles are converted to group-local coordinates. UI sizes are scaled by points-to-pixels (`CameraRig.PixelsPerPoint`).
- Map input only starts inside the map viewport (`InMap`), and panels also register their rectangles, so a tap is either UI or map, never both.
- `CameraRig.SetViewport` keeps the on-screen hex size when the viewport changes, so a panel opening crops the map instead of zooming it. After a turn replay (which zooms out to show every order) the camera returns to the framing the player had.

## Bands in battle

| Band | Contents |
|---|---|
| Top | Turn, phase, both armies' broken % and the break threshold, Menu, End turn / Begin battle |
| Bottom | Unit info and the order buttons (Hold, Charge, Withdraw, Rally, Clear, Cancel) in the same row, or the replay banner and Pause / Next / Speed / Skip during a replay |
| Right | Camera buttons (+, -, Fit, Foe moves). When the turn summary is open it sits to the left of them, widening this band; Hide closes it |

Title, briefing and result screens are full-screen panels inside the safe area (no map interaction there).

## What is verified

- Unit tests (`Assets/Game/Tests/UnityView/ScreenLayoutTests.cs`, run in Unity edit mode, 9 tests) use iPhone 14 Pro Max landscape numbers: 932x430 pt at 3x = 2796x1290 px, safe insets 59 pt left and right and 21 pt at the bottom, so Unity's safe area is x=177, y=63, w=2442, h=1227 px. They check the flip to top-left origin, the point values, portrait, empty and oversized safe areas, that bands never overlap the map, that no sampled map pixel lies under a band, and the camera rectangle.
- A launch argument fakes insets on a desktop window: `Refought.exe -screen-width 932 -screen-height 430 -safe-insets=59,0,59,21` (insets are L,T,R,B in pixels). Played Deployment, a selection, an order, End turn, Skip and the summary at that size: bands stay inside the margins, the map fills the middle, taps work on hexes beside the open summary.

## What could NOT be verified (no device)

- That Unity on a real iPhone reports `Screen.safeArea` as in the unit tests, including right after launch and after rotating (the code reads it every frame to cover this).
- That the IMGUI scale (points to pixels from `Screen.dpi`) matches the real device; on iPhone `dpi` is about 460, which gives a 2.875 scale, about 42 pt for a "44 pt" control.
- Android cutouts, iPad, portrait on a real device.
- Touch gestures (pan, pinch) on a device.
- TestFlight builds come from `main`; none of this is on `main` until the PR is merged.
