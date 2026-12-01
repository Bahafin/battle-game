# Refought: accessibility audit and options

Status: first pass, 2026-12-02. Checked in a Windows build at 932x430 (an iPhone 14 Pro Max landscape size) with fake notch margins. Nothing was tested on a device or with a screen reader.

## Options (Settings, Accessibility)

| Option | What it does | Default |
|---|---|---|
| Large text | All text 25% larger. Top and bottom bands grow with it (90% of the text increase), so status, info and buttons do not clip. Battle cards size themselves to their text. | off |
| Colour-blind friendly colours | The two sides become orange and blue (they also differ strongly in lightness) instead of gold and red. Takes effect for the next battle. | off |
| Reduce motion | No lunging, no shaking when hit, no wobble on state changes. Floating numbers and labels stay. | off |

Test switches for layouts (no clicking through Settings): launch with `-text-scale=1.25` and/or `-colour-blind`.

## Audit

| Area | Finding | Status |
|---|---|---|
| Tap targets | Buttons are 44 pt or more tall (44 pt = `44 * points-to-pixels`). Camera buttons, Undo, Menu, Confirm, Show, Skip tips and dialog buttons all meet it. The coach strip's Skip button was 35 pt and is now 44 pt. A tap near a friendly token (within 26 pt) selects it, so tokens count as 52 pt targets. | done |
| Text size | Body 17 pt, small 14 pt, info 15 pt, buttons 14 to 17 pt, titles 28 pt (before: 16/13/14). Large text adds 25%. World text (loss numbers, labels) is drawn in the map, sized to the token, with a dark outline. | done |
| Colour alone | Side: colour plus token shape (round counter vs hexagonal rim) plus facing pip. Orders: colour plus a badge glyph (arrow, sword, chevrons, shield, back arrow, flag). State: text label (SHAKEN, ROUTING). Strength: bar length plus colour. Attack range: red ring plus the order text. | done |
| Contrast | Ink (very dark brown) on parchment is about 11:1 for body text. Buttons are ink on tan, about 7:1. White-on-dark captions in video mode. Tips: ink on gold. | OK |
| Colour-blind palette | Gold and red differ in lightness (about 0.62 vs 0.18) so they stay distinguishable in most red-green colour blindness; the blue and orange option is for people who want more separation. | done |
| Motion | Replay speed 1x, 2x, 4x, Pause, Next, Skip; Reduce motion removes shaking and lunging. The camera still eases between beats. | partly |
| Screen readers | The UI is drawn with Unity's IMGUI, which does not talk to VoiceOver or TalkBack, so a blind player cannot use the game. Fixing this needs the UI Toolkit rebuild plus accessibility labels, or a separate accessible UI layer. | OPEN |
| Dynamic Type / system font size | Not read from the OS. Large text is an in-game option instead. | OPEN |
| Keyboard / controller | Arrows/WASD pan, Enter confirms, Esc cancels, Ctrl+Z undoes, Space pauses the replay, N for next; gamepad: D-pad moves the cursor, A selects, B cancels, Start ends turn. No full keyboard navigation of menus. | partly |
| Haptics and sound | There is no sound yet, so nothing to caption; a sound placeholder setting is planned. | n/a |
| Small windows | Layouts checked at 932x430 and 1280x720. Portrait and tablets not checked. | OPEN |

## Known gaps to decide with the owner

1. Screen reader support is the biggest gap and an App Store accessibility-nutrition-label question: the store form asks which features are supported, and the honest answer today is "none for VoiceOver".
2. Colour-blind palette and large text apply on the next battle or screen; no live preview.
3. The two palettes are written in code (`UnitToken.SetColourBlindPalette`), not data; a battle that uses other colours would need a rule.
