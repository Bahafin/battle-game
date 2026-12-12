# Optional convention: quote plus locator in a ledger

Existing ledgers need no changes; `check-ledger` reads them as they are. To let the tool verify a quote, add either of the following (both are optional and can be mixed).

Quotes are checked against the exact edition stored in the corpus under the given source id, so quote that edition's words (a Latin quote will not verify against an English translation). Keep quotes under 15 words, as the fact-check procedure requires.

## 1. A `Quote` column

Add a column whose header starts with `Quote`. Each entry is `"quoted words" (source-id, locator)`; put several in one cell, separated by spaces.

```
| # | Claim | Where | Value | Tag | Sources | Notes | Quote |
|---|---|---|---|---|---|---|---|
| 22 | ... | briefing | ... | [INFERENCE] | Polybius 3.109 | ... | "nearly double of the enemy in number" (polybius-3-shuckburgh, 3.109) |
```

## 2. Quote lines under the table

A blockquote line anywhere in the file, tied to a row:

```
> [row 22] "nearly double of the enemy in number" (polybius-3-shuckburgh, 3.109)
> row 22: "nearly double ... in number" (polybius-3-shuckburgh, 3.109)
```

Or a free-standing quote with no row, checked on its own:

```
> "nearly double of the enemy in number" (polybius-3-shuckburgh, 3.109)
```

One quote per line. `[row N]` uses the first column of the table.

## Rules

- `source-id` is the corpus id (`python fc.py list`). `locator` is `3.109`, `3.113-115`, `22.43`, `p.12` or a comma list.
- `...` or the ellipsis character inside a quote means "other words in between"; the pieces must occur in order within the cited locator.
- Matching ignores case, punctuation, whitespace, accents and line-break hyphenation.
- Results: verified (ok); wrong locator (FAIL, with the real locator); found in another source (FAIL, with that source); near match (WARN); not found (FAIL); source id not in the corpus or locator outside the ingested books (UNCHECKED, never fails).
- A quoted source counts as a cited source for the ATTESTED independence check.

## Source citations in the Sources cell

Without a Quote, the tool recognises `Alias locator` patterns, where the alias comes from the corpus metadata (`--alias Livy`): `Livy 22.43`, `Livy (Latin) 22.54`, `Polybius 3.107, 3.110-113`, `Livy 22.43/22.46`. Write the locator immediately after the author's name and put free text in parentheses or after a semicolon, so "Livy 22.46 (dust wind); Appian 22" reads cleanly. Text such as "Polybius gives no end time" is read as a mention, not as support. A single capitalised work title right after the author name is allowed (`Plutarch *Fabius* 16.1`, `Xenophon Hellenica 6.4.8`). For an author with several ingested works, register work-specific aliases (`--alias "Plutarch"` on one, and distinct locator coverage via `--only-books`); the tool picks the source whose ingested books cover the locator.

## Single-witness marker

The tool requires two independent source lineages for an ATTESTED row. When only one witness survives, say so in the row (any column):

```
| 1 | The battle was on 2 August | ... | ATTESTED | Macrobius 1.16.26; Gellius 5.17.5 | Both transmit one lost annalist. [single-witness: Quadrigarius is the only source] |
```

The row is then reported as "single witness accepted by the ledger", is listed in the report summary, and is not a warning or failure. A marker without a reason (`[single-witness]`) still warns. The marker does not make a claim true; it records that the lack of a second witness was seen and accepted.
