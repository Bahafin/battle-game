# factcheck tool: proof run on the Cannae ledger

Date: 2026-12-10. Tool: `tools/factcheck/` (v1). Ledger checked: `docs/battles/ledgers/cannae.md` (not edited). No ledger or battle file was changed. This is a proof that the tool works on real data; it is not a new review of Cannae, and a human or other-family reviewer still has to decide each point below.

## Corpus used (kept outside the repo)

Both ingested with the tool's own `ingest-url` command from Project Gutenberg (public domain). Section completeness was checked on ingest.

| id | Text | Edition and translator | Sections | Check |
|---|---|---|---|---|
| `polybius-3-shuckburgh` | Polybius, Histories book 3 | Shuckburgh, Macmillan 1889 (Gutenberg 44125) | 3.1 to 3.118 | 118 sections, no gaps |
| `livy-22-spillan-edmonds` | Livy book 22 | D. Spillan and C. Edmonds, literal translation (Gutenberg 10907, "Books 09 to 26"; not the Roberts translation) | 22.1 to 22.61 | 61 sections, no gaps |

Anchor spot-checks passed: Polybius 3.113 "eighty thousand infantry and a little more than six thousand horse"; 3.114 foot "not more than forty thousand", horse ten thousand; 3.117 "seventy thousand" dead, "ten thousand" captured, "four thousand Celts, fifteen hundred Iberians and Libyans"; Livy 22.36 "eighty seven thousand two hundred"; 22.52 "eight thousand of his bravest men".

Two metadata-only stubs (Macrobius, Gellius; no text in the corpus) were added only to test lineage. The corpus folder is outside the repo, so this table is the only reviewable copy of the lineage assumptions I encoded. They are my assumptions; the owner or a historian should confirm them. The 20-row Polybius plus Livy WARN count below is driven entirely by the first one.

| id | Kind | Alias | Lineage encoded | Basis |
|---|---|---|---|---|
| `livy-22-spillan-edmonds` | ingested text | Livy | `possibly_derives_from` Polybius (weak link) | Ledger row 9 itself says Livy "probably follows Polybius or a shared source"; scholarly opinion is divided |
| `macrobius-saturnalia` | stub | Macrobius | `derives_from` Claudius Quadrigarius, *Annals* | Cannae ledger row 1 says Macrobius cites Quadrigarius |
| `gellius-attic-nights` | stub | Gellius | `derives_from` Claudius Quadrigarius, *Annals* | Same row says Gellius cites him too |

Appian and Plutarch were not added as stubs, so rows that rest on them show as UNCHECKED.

## Result of `check-ledger cannae.md`

46 rows (27 ATTESTED). FAIL 1, UNCHECKED 4, WARN 22, nothing flagged 19. Exit code 1 (one definite failure). Of the 27 ATTESTED rows: 1 FAIL, 20 WARN (Polybius plus Livy), 2 WARN (single recognised source), 4 UNCHECKED.

### True findings (for the owner or reviewer to weigh)

1. **Row 1 (2 August date) is ATTESTED on two sources that are one witness.** Macrobius and Gellius both cite Quadrigarius, so the independence rule counts them once. The row's own notes already say "two transmitters of one lost annalist, so one witness", so the tag and the note disagree. Under SKILL.md a single primary source you read is enough for ATTESTED, but the new rule asked for two independent ones; the owner should decide which rule governs. Possible retag: keep ATTESTED with the note, or move to a single-witness label.
2. **20 ATTESTED rows rest only on Polybius plus Livy** (rows 3, 4, 5, 6, 7, 9, 11, 12, 13, 14, 16, 17, 18, 19, 20, 23, 26, 38, 42, 43). The tool treats them as independent only if the possible Livy-from-Polybius link is rejected. Row 9's note already concedes this for one row; it applies to all 20. Whether the shared-source question matters for each claim is a judgement call, but these are the rows to look at first when a third source is added.
3. **Two ATTESTED rows have one recognised corpus source and nothing else parsable:** row 27 (Livy 22.59; Appian is named without a locator) and row 39 (Livy only, by design). Row 39 is a single-source row tagged ATTESTED.
4. **Same model family wrote and reviewed this ledger** (Claude Sonnet author, Claude Opus round 2 reviewer). The ledger's own Review section says no independent review was done in round 1. The summary still calls the round 2 reviewer "independent".
5. **Edition variants where the corpus text differs from the ledger's Latin-based numbers.** In the Gutenberg Spillan and Edmonds text, Livy 22.49 gives "forty thousand foot, two thousand seven hundred horse" (ledger row 10 says about 45,500 foot and 2,700 horse) and 22.54 gives "four thousand foot and horse" at Venusia (ledger row 39 says about 4,500). This does not show the ledger is wrong (the ledger worked from Latin, and manuscripts and editions vary), but it shows the figure depends on the text, and it was not verified against any English translation. Worth a reader checking the Loeb or Latin once more before the number is called ATTESTED.
6. **Positive control, run and passed.** Row 22 was corrected from Polybius 3.108 to 3.109 in round 2. `verify-quote polybius-3-shuckburgh 3.108 "nearly double of the enemy in number"` returns WRONG-LOCATOR and names 3.109; at 3.109 it verifies. The same kind of error in the Plutarch, Nepos and Pausanias cases would be caught the same way once those texts are in the corpus (not ingested in this run, so not shown here).

### Tool limitations seen (not ledger errors)

- Ledgers quote Paton, Perrin and Latin Livy; the corpus holds Shuckburgh and Spillan. Inline quotes such as "as Hannibal had designed" are reported only as information ("different translation or language?"), never as a failure. Parallel editions are a v2 item.
- Rows 21 and 46 (Livy or Polybius plus Plutarch), and rows 24 and 25 (which only say "see rows 10 and 11") are UNCHECKED; no Plutarch text was ingested and cross-references are not followed.
- No FAIL was produced for a missing locator: every Polybius and Livy section the ledger cites in book 3 or book 22 exists. Citations to other books are UNCHECKED. (During the run the parser briefly credited a Plutarch locator, "Fabius 15.1", to Livy; that was a tool bug, fixed, and is not in the results above.)
- No explicit quote conventions are used in the existing ledger, so quote verification was exercised only on the synthetic fixtures, the row 22 control, and ad-hoc `search` and `verify-quote` runs.

## Smoke test across all ledgers

`check-ledger` ran without a crash on every file in `docs/battles/ledgers/` (including Vienna's S-numbered tables and files with no claim table). Results on other battles are not reported here: only Polybius book 3 and Livy book 22 are in the corpus, so most of their rows are UNCHECKED.

## What the owner should decide

See the v2 list in `tools/factcheck/README.md`. The decision most worth making first is whether to supply or fetch the next public-domain texts (Plutarch, Appian, Herodotus, Xenophon, Nepos, Justin, Pausanias, Diodorus) so the misattribution cases named in the tool brief can be checked end to end.
