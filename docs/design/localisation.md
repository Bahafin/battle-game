# Refought: interface text and localisation

## How it works
All interface sentences are in one table, `Assets/Game/Resources/Strings/en.txt`: one `key = text` per line, `\n` for a line break, `#` for comments. The code calls `S.T("key")` for plain text and `S.F("key", args...)` for text with `{0}`, `{1}` holes (`Assets/Game/Unity/Strings.cs`). Numbers are formatted with the invariant culture so the table, not the device, decides.

To add a language: copy `en.txt` to `Strings/<code>.txt`, translate the text after ` = ` (keep keys, holes and tags like `<b>`), and call `S.Load("<code>")` (nothing picks the language yet; a setting and the device language need adding). A language file may leave keys out: missing keys fall back to English. A key missing everywhere shows as `[key]` and is logged once.

## Tests (`StringsTests`, edit mode)
- the table file exists and parses; no duplicate keys, every line is `key = text`;
- every key used in code exists in the table (so a typo cannot reach a player);
- every key in the table is used in code (no dead text);
- keys used with `S.F` have a `{0}` hole and keys used with `S.T` have none.
Use a literal key in each call (`cond ? S.T("a") : S.T("b")`, not `S.T(cond ? "a" : "b")`): the test finds keys by reading the source.

## What is in the table
About 190 keys: every button, heading, dialog, tip, help section, status line, info line, order preview, summary card sentence, ledger, result screen line, settings label, online screen text, floating battle labels (SHAKEN, FLANK!...), unit type and state names. The English text is unchanged: Windows screenshots of the briefing and result screens before and after the move are pixel-identical, and the summary card differs in 0.4% of sampled pixels (moving effects).

## What is NOT in the table yet (needed before a real translation)
1. **Sentences made by the rules code** (`Assets/Game/Core`, not mine): `BattleEvent.Text`, for example "Hasdrubal's Heavy Cavalry charges Triarii Reserve in the rear: 708 lost", shown in the replay banner and the summary card's highlight list. A translation needs the event to carry its kind and numbers (it already does: `Kind`, `UnitId`, `OtherId`, `DefenderLosses`, `Position`) and the view to compose the sentence from a table. Unit and formation names (`Formation.Name`) come from the battle JSON.
2. **Battle texts**: briefing, history summary, objective descriptions, side and commander names live in each battle's JSON file; a translation would add per-language fields there.
3. **Score labels** from `Scorer`: the category names (Objective, Casualties, Tempo, Survival, Tactical flair) and the verdict words ("Worse than history"...).
4. **The share message** (`ReviewPolicy.ShareMessage`, tested) and a few single words built from enum names.
5. **Text that is part of images or the store listing**, and the Credits text lives in the table but still says art is placeholder.
6. **Plurals and word order**: `{0}` holes assume English order; languages that need plural forms or a different order need per-language format text (the table already allows it, but "1 formation has / 2 formations have" is two keys, not a plural rule).
7. **Fonts**: the serif font is a system font; it may lack glyphs for some scripts, and Large text was only checked in English.
