# Tactia: app icon and launch screen

Status: v1, 2026-12-02. Made in code, in the game's own painted style, under the free-assets policy in `art-direction.md` (no AI image model, nothing downloaded).

## Update 2026-12-05: the game is now called Tactia, with a new icon (concept E)
The owner approved the name **Tactia** (trademark and domain checks are theirs). The product name and company name in PlayerSettings are "Tactia"; the bundle identifier `com.refought.game`, the repository, the Windows exe name `Refought.exe` (build and CI paths) and code identifiers stay as they were.
The icon is **concept E, "before and after"** from `icon-concepts-neutral/`: a ghosted dashed hex (what really happened) behind a solid gold hex (your version) with a red path that departs from the ghost's. Chosen over D (board, standard, orders) and F (map pin) because it carries the game's pitch, has no period cue, uses no letters, and is the most legible at 60 px (one gold hex and a ghost). A T monogram was considered and not used: nothing clearly beat E, and a letter on a hex is hard to keep legible at 60 px.
It is drawn by `tools/art/make_brand_tactia.ps1` (GDI+) into `Assets/Game/Art/Brand` (icon, Android adaptive layers, launch images, `Resources/Brand/TitleLogo.png`), and `BrandTool.Make` now only imports and wires those files (default icon, six Android adaptive slots, iOS launch images). The sections below describe the first (hex, wood and counters) version.

## What it is
A painted hexagon (parchment rim, ink line, the game's plain-and-river ground) on the dark wooden table, with a gold counter carrying a sword and a red counter carrying a shield: the two armies, on the board. It is the game's own look at icon size, so the store icon matches what the player sees.

## Files (Assets/Game/Art/Brand)
- `AppIcon-1024.png`: 1024x1024, RGB, **no alpha** (App Store requirement), no rounded corners (the OS rounds them).
- `Launch-landscape-1600x1200.png` and `Launch-portrait-1200x1600.png`: the emblem centred on the wood, with room round it for any screen shape.

## How it is made and wired
`Battle Game > Make Icon And Splash` (or `Unity.exe -batchmode -quit -projectPath . -executeMethod BattleGame.EditorTools.BrandTool.Make`) paints the images with `ArtKitBrand.cs`, imports them (icon with alpha off), sets the **default icon** and the iOS launch screen (image on the table colour, iPhone and iPad), makes a small title logo, and fills the Android adaptive icon slots. Run it again after changing the art; it overwrites the same files.

**Correction (2026-12-02):** the first version of this tool also tried to set a scaled icon for every iPhone, iPad, desktop and Android size. Those textures were made in memory, and Unity can only save asset-backed textures into the player settings, so they came out empty (`m_Icon: {fileID: 0}`) and were never in the build. Nothing was lost: with the platform slots empty Unity makes every size from the default icon. The tool now sets only the default icon plus the two Android adaptive layers, which are saved as PNG assets (`Android-adaptive-background-432.png`, `Android-adaptive-foreground-432.png`).

## Not done / needs a decision
- **No wordmark** on the launch image or icon: text would need a font rasteriser in the editor. The title screen shows the name right after launch. An icon without text is normal for the App Store.
- **Android icons:** adaptive icon layers (wood background, emblem foreground drawn inside the 66% safe zone) are set in all six adaptive slots. The legacy and round slots use the default icon. Not seen on an Android launcher; Android is not shipping yet. Android 12+ shows a system splash made from the app icon.
- **Unity splash:** "Made with Unity" is still on (`m_ShowUnitySplashScreen`). Turning it off is allowed on current Unity Personal but is the owner's call and a licence-terms question.
- **Not seen on a device:** the iOS launch image scaling on notched phones and iPads, and the icon on a home screen, are unchecked. Check on the next TestFlight build.
- Icon art is simple on purpose (reads at 60 px). A painted or illustrated icon would be a paid or AI step and needs the owner's decision.
