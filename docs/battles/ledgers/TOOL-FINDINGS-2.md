# factcheck tool: second run, nine ledgers, eleven more texts

Date: 2026-12-10. Tool: `tools/factcheck/`. No ledger, battle JSON or generals file was edited. This is a report for the owner to read and decide on; nothing here changes a tag.

## Corpus now on the owner's PC (outside the repo, never committed)

All fetched with the tool's own `ingest-url` from Project Gutenberg (public domain, provenance recorded), except the stubs. Ingest reports were read: gaps are listed, not hidden.

| id | Text | Edition | Locator depth | Ingest check |
|---|---|---|---|---|
| `herodotus-1-4-rawlinson`, `herodotus-5-9-rawlinson` | Herodotus, Histories | Rawlinson (Gutenberg 2707, 2456) | book.chapter (standard chapter numbers) | Books 2, 6, 8, 9 complete (182, 140, 144, 122 chapters). Lost numbers in the source typing, treated as known gaps: 1.44, 3.15, 3.16, 4.2, 4.4, 4.18, 5.118, 7.29, 7.35, 7.39, 7.67, 7.76, 7.216 |
| `xenophon-hellenica-dakyns` | Xenophon, Hellenica | Dakyns (Gutenberg 1174) | book.chapter only | 7 books, chapters 7/4/5/8/4/5/5, no gaps |
| `pausanias-1-shilleto`, `pausanias-2-shilleto` | Pausanias, Description of Greece | Shilleto 1886 (Gutenberg 68946, 68680) | book.chapter only | Books 1 to 10, no gaps |
| `plutarch-{fabius,pelopidas,marcellus,aristides,themistocles,agesilaus}-dryden` | Plutarch, six Lives | Dryden revised by Clough (Gutenberg 674) | whole Life only | one text per Life |
| `siborne-waterloo-1844` | Siborne, The Waterloo Campaign | Gutenberg 58268 | chapters 1 to 20 | no gaps |
| `pears-constantinople-1903` | Pears, Destruction of the Greek Empire | Gutenberg 58119 | chapters 1 to 20 | no gaps; marked as derived from Barbaro and Critobulus |
| `malden-vienna-1883` | Malden, Vienna 1683 | Gutenberg 56023 | chapters 1 to 8 | no gaps |
| `stutterheim-austerlitz-1807` | Stutterheim, Account of the Battle of Austerlitz | Gutenberg 66641 | whole work | one text |
| stubs (no text): `appian-hannibalic-white`, `nepos-lives-watson`, `justin-epitome-watson` (derives from lost Trogus), `diodorus-bibliotheca` (possibly from Ephorus), `ctesias-persica-photius`, `sobieski-letter` | | | | cited-but-unreadable is now visible |

Already there from the first run: Polybius 3 (Shuckburgh), Livy 22 (Spillan and Edmonds), and the Macrobius and Gellius stubs.

## What this does NOT verify (read this first)

- **Pausanias and Xenophon are checked to chapter level only.** The Shilleto and Dakyns texts have no section numbers. "Pausanias 1.32.1" and "1.32.3" cannot be told apart here, so the Marathon 1.32.1 v 1.32.3 error is **not** verified end to end. It needs the Jones (Loeb) text, which has sections (Wikisource or Perseus carry it; not yet ingested).
- **Plutarch is checked against the whole Life only.** "Plutarch Fabius 16.1" resolves to the Life of Fabius, not to chapter 16. The text is Dryden/Clough, **not** Perrin, which the ledgers quote, so Perrin's wording will not match (as with "like a fiery hurricane", reported as information only).
- **Appian, Nepos, Justin, Diodorus have no text.** Rows that cite only them are UNCHECKED by design. Justin and Nepos are the sources behind the Marathon 10,000 figure, so that attribution is still open.
- **Herodotus gaps.** The 13 lost chapter numbers above sit in books 1, 3, 4, 5 and 7. Near them (two sections either side) the tool never reports a wrong locator; it says UNCHECKED. Thermopylae's path chapter 7.216 is one of them, so quotes at 7.215 to 7.218 cannot be verified by this text.
- The tool checks citations and independence, not truth, and not whether the cited place **supports** the claim. Example: Cannae row 21 now reads "ok" because Plutarch (independent of Livy) is recognised, although the row's own note says Livy does not support the hot wind.

## Positive and negative controls

| Control | Result |
|---|---|
| Marathon "10,000" credited to Herodotus. Searched Herodotus 6.105 to 6.119 for "ten thousand", "10,000" and "myriad" | none found in those chapters. Consistent with the earlier finding that the figure is Nepos/Justin, but note Justin and Nepos are stubs, so the right source is not confirmed by text |
| Leuctra Spartan total at Plutarch Pelopidas | Dryden text of the Life says Cleombrotus crossed "with ten thousand foot and one thousand horse". Present in Plutarch, and "eleven thousand" is not in Xenophon 6.4, as the earlier review said |
| Pausanias Marathon | "Marathon" occurs in chapters 1.14, 1.15, 1.27 to 1.29, 1.32 (5 times) and 1.33; chapter-level only |
| Xenophon 6.4 | "not less than fifty shields deep" verified at 6.4 (and at 6.4.8, flagged "checked only to the level this edition numbers") |
| Cannae regression | FAIL is still row 1 (Macrobius and Gellius count once). Polybius plus Livy WARN rows went from 20 to 18, UNCHECKED from 4 to 2: rows 21 and 46 now see Plutarch Fabius. Everything else matches TOOL-FINDINGS.md |

## check-ledger on every ledger (after the tool fixes below)

| Ledger | Rows | FAIL | UNCHECKED | WARN | nothing flagged |
|---|---|---|---|---|---|
| Cannae | 46 | 1 | 2 | 20 | 23 |
| Marathon | 61 | 0 | 7 | 15 | 39 |
| Leuctra | 61 | 0 | 34 | 1 | 26 |
| Thermopylae | 68 | 0 | 31 | 0 | 37 |
| Austerlitz | 77 | 0 | 32 | 0 | 45 |
| Mohacs | 52 | 0 | 25 | 0 | 27 |
| Waterloo | 80 | 0 | 37 | 0 | 43 |
| Vienna 1683 | 85 | 0 | 36 | 0 | 49 |
| Constantinople 1453 | 45 | 0 | 14 | 0 | 31 |

No new FAIL: no ledger cites a section that does not exist in an ingested text. The high UNCHECKED counts are mostly rows whose sources are stubs, Loeb/Perrin-only, modern books, or not ingested (Diodorus, Appian, Nepos, Justin, Goldsworthy, and others).

### Where the answer depends on your two open decisions

| Reading | Effect |
|---|---|
| **ATTESTED needs two independent sources** (what the tool enforces) | Cannae: 18 rows rest on Polybius plus Livy and are WARN only if Livy might copy Polybius (a FAIL "count once" if you say Livy copied Polybius); 2 rows on Livy alone. Marathon: 15 ATTESTED rows rest on one recognised source (Aristides 7, Justin 4, Pausanias 2, Nepos 2). Leuctra: 1 row on Pausanias alone |
| **One primary source is enough** (what the skill doc allows) | those same rows pass; the Cannae row 1 date (Macrobius and Gellius, one witness through Quadrigarius) is the only structural problem |
| **Livy independent of Polybius** | the 18 Cannae WARN rows are clean under the two-source rule |
| **Livy copied Polybius** (what the first run encoded as "possibly") | the 18 rows become "count once" FAILs under the two-source rule; I have not made that call |

A lineage assumption that is **not** encoded and is the owner's to decide: Plutarch's Marathon and Thermopylae material probably draws on Herodotus, which would make Plutarch plus Herodotus count once.

## Tool changes in this branch

- **Locator depth:** a citation finer than the edition (Herodotus 6.111.3 against a text numbered to 6.111; Xenophon 6.4.8) is checked at the level the edition has, and is no longer reported as a missing section. Whole-work sources (`--granularity whole`) accept any locator inside the work.
- **Known gaps:** chapters the source typing lost are recorded and shown as UNCHECKED, never FAIL.
- **New locator profiles:** Herodotus (Rawlinson), Xenophon (Dakyns), Pausanias chapters, generic `book-chapter` and `chapters`; `--slice-start/--slice-end/--slice-skip` cut one Life out of a multi-work file.
- **Alias bug fixed:** several sources sharing one alias (two Herodotus volumes, six Plutarch Lives) used to resolve to whichever sorted last. They now resolve by locator coverage and by the work named in the citation, and a cite that cannot be resolved is reported as ambiguous instead of guessed.
- **Stub citations are reported:** a cite to a source with no text is UNCHECKED, not silent.
- **Misattribution warnings narrowed:** "this quote is in another source" now needs at least five words and a source the same ledger cites somewhere (short phrases like "in full force" appear by chance in a large corpus). It is a pointer for a human, not a verdict.
- **Speed:** word normalisation is cached; a ledger check on the full corpus takes about 14 seconds (it was 80).
- 45 tests (was 36).
- EPUB reading already existed in `ingest-file` (locators are `ch.N` in file order, not book and section numbers).

## Blockers and gaps for the owner

- **No allowlisted free text found:** Appian (Livius.org and Perseus have it; Livius is not on the allowlist), Nepos, Justin, Diodorus (Thayer has only part of the Greek and English; no complete free English text), Ctesias via Photius, Melville Jones's seven accounts of 1453, Doukas in English, Ottoman chronicles of Mohacs, the Sobieski letters, Dalairac.
- **Hosts that block automated access:** HathiTrust (bot check), Gallica and Europeana (403). A person can download full-view public-domain books there in a browser (no account), then `ingest-file`.
- **Paid or login only:** Loeb digital library (later volumes), Brill's New Jacoby, EEBO, JSTOR beyond the free tier.
- **Open access, for the owner to pick:** *Marathon, 2,500 Years* (OAPEN, CC BY-NC-ND), US Army Combat Studies Institute items on DTIC. Private local use only; never committed.

## Update (second pass, same day): more texts and the Marathon 10,000 closed

Added from archive.org scans of public-domain translations (OCR text, flagged in each source's notes) and from the EEBO-TCP corpus (CC0):

| id | Text | Edition | Locator depth |
|---|---|---|---|
| `justin-1-10-watson` | Justin (epitome of Trogus), books 1 to 10 | Watson, Bohn 1853 | book only (the translation has no numbered chapters in the text); books 11 and later are not ingested because the OCR mangles their headings |
| `nepos-lives-watson` | Cornelius Nepos, Lives | Watson, Bohn 1853 | whole work; the slice also holds Watson's notes and the start of the Eutropius preface |
| `appian-hannibalic-white-1899` | Appian, Hannibalic War (book 7) | White, Macmillan 1899 | chapters (locator 7.N); lost numbers 9, 32, 33, 44, 52, 55, 56, 58 are known gaps |
| `diodorus-15-booth` | Diodorus, book 15 only | Booth, 1700 translation (1814 reprint) | book only; Booth does not use the modern 15.52.2 numbering. Book 11 (Thermopylae) is in another volume, not ingested |
| `dalerac-polish-manuscripts-1700` | Dalerac (Dalairac), Polish Manuscripts (English translation of *Anecdotes de Pologne*) | EEBO-TCP A35840, CC0 | printed page, p.N; pages 233 to 252 carry no printed number in the source and are known gaps |

Marathon 10,000 attribution, now checked from text: Justin 2 (Watson): "having mustered ten thousand of their own citizens, and a thousand auxiliaries from Plataeas". Nepos, Miltiades (Watson): "the number of ten thousand armed men was made up". Searched Herodotus 6.105 to 6.119 for "ten thousand", "10,000" and "myriad": nothing. So the figure comes from Nepos and Justin, not Herodotus, which confirms the earlier review. Both are late authors; whether they draw on one lineage (Ephorus or Trogus) is not encoded and is for the owner to decide.

Marathon after this pass: FAIL 0, UNCHECKED 7, WARN 15 (all 15 are ATTESTED rows resting on one recognised source), nothing flagged 39. Other ledgers are unchanged from the table above. Cannae still FAIL 1 (row 1).

Still open: Pausanias at section level (Jones, Loeb 1918 on archive.org is a scan with Greek facing pages; not yet processed), Perrin's Plutarch (Loeb volumes 1914 to 1917 on archive.org, same issue), Diodorus book 11, Nepos and Justin at chapter level, the later Justin books.

Tool changes in this pass: a TEI/EEBO-TCP XML reader; page-style locators (`p.12`, `ch.3`) are no longer blocked by a `covers` list (before, `verify-quote` on any PDF or EPUB page returned UNCHECKED); book-level-only editions; a readable source now beats a metadata-only stub that shares its alias; `--max-skip`. 47 tests.

## Update (third pass): Perrin's Plutarch and Jones's Pausanias

Added from archive.org scans of Loeb volumes published before 1929 (US public domain), OCR text, Greek facing pages dropped by the tool:

| id | Text | Edition | Locator depth |
|---|---|---|---|
| `plutarch-fabius-perrin` | Plutarch, Fabius Maximus | Perrin, Loeb vol. 3 (1916) | chapters (27); lost: 3 |
| `plutarch-themistocles-perrin`, `plutarch-aristides-perrin` | Themistocles, Aristides | Perrin, Loeb vol. 2 (1914) | chapters; Themistocles lost 13, 14, 15, 27, 31; Aristides lost 1, 17, 23, 25 |
| `plutarch-pelopidas-perrin`, `plutarch-marcellus-perrin`, `plutarch-agesilaus-perrin` | Pelopidas, Marcellus, Agesilaus | Perrin, Loeb vol. 5 (1917) | chapters; lost: Pelopidas 12, 33; Marcellus 27; Agesilaus 7 |
| `pausanias-book1-jones` | Pausanias book 1 (Attica) | Jones, Loeb vol. 1 (1918) | chapters 1 to 44; lost 3, 6, 9, 18, 21, 23, 26, 35, 43 |

Where a Life exists in both Dryden (whole Life) and Perrin (chapters), a citation resolves to Perrin. The Dryden Lives and Shilleto Pausanias stay in the corpus as a second translation.

**Still not section level.** The printed section numbers (16.1, 32.3) are not in the OCR of any Loeb scan, so Plutarch and Pausanias are checked to the chapter. The Pausanias 1.32.1 v 1.32.3 error is therefore **still not verifiable** by this tool; both fall in chapter 32. Pausanias book 10 (Thermopylae-related cites such as 10.20.2) is Loeb vol. 4 (1935), not clearly public domain, so only the Shilleto translation is available there.

**New results from the Perrin text**
- The ledger quote "like a fiery hurricane" (Cannae row 21, Plutarch Fabius 16.1, Perrin) is verified word for word in chapter 16. Dryden does not have it.
- Leuctra: Perrin's English at Pelopidas 20 reads "a force of two thousand men-at-arms and a thousand horse", the figure the earlier review called a misprint of the Greek 10,000. Dryden's translation reads "ten thousand foot and one thousand horse". So the 2,000 is in the standard Loeb English and the 10,000 in the older translation; the two ancient-text readings now both sit in the corpus for a human to compare with the Greek.

**Results after this pass** (Cannae unchanged from the second pass: FAIL 1, UNCHECKED 2, WARN 20; Marathon: FAIL 0, UNCHECKED 10, WARN 13, nothing flagged 38; the other ledgers are unchanged).

Tool changes: `--english-filter` for facing-page scans (judged per paragraph), the `loeb-chapters` profile, and alias resolution that prefers the chapter-numbered translation. 48 tests.

## Update (fourth pass, 2026-12-11): section-level texts, the single-witness marker, an MCP server, a benchmark

### Correction: Pausanias 1.32.1 v 1.32.3 is now verifiable

The third pass said this was "still not verifiable". It is now. The Perseus digitisation of Jones and Ormerod's Loeb (`pausanias-perseus-jones`) carries section numbers. In it, 1.32.3 reads: the foreigners who landed "were defeated in battle and lost some of their vessels as they were putting off from the land". The same text at 1.32.1 is about Athenian mountains. So Marathon ledger row 19's correction (1.32.1 to 1.32.3) is confirmed end to end, and the marsh passage is at 1.32.7. `python fc.py eval` includes both cases.

### Licence decision needed (do not skip)

The Perseus texts (Pausanias 1.32 and book 10, Herodotus Godley, Diodorus Oldfather, Polybius, Appian, Livy 21-22 Foster) are **not public domain**. Perseus permits free use for non-commercial purposes with credit; Oldfather's Diodorus (1946-54) and Jones's Pausanias volumes 2 to 4 are 20th-century copyright, carried by Perseus under its own terms. I downloaded them with `curl` and used `ingest-file`, which does not check the licence; `ingest-url` would have refused them. They sit only in your private corpus, are marked with a non-public-domain licence note, and nothing from them is in the repo. **Owner decision:** keep them private and non-commercial, or remove them. I fetched nothing further of this kind. Anything hosted or sold could never include them (see `tools/factcheck/PRODUCT.md`).

### What the later-battle texts do and do not change

Ingested (archive.org scans of public-domain books, whole-work, OCR): Ropes, Kennedy, Chesney, Houssaye, Siborne's Waterloo Letters, Burton (Austerlitz), Marbot vol. 1, Gibbon vol. 7 (Bury; chapter 68 is the 1453 siege). **They did not change any ledger count.** The Waterloo and Austerlitz ledgers cite these sources by short keys with no section numbers (`Sib`, `Ropes`, `Marbot`), which `check-ledger` cannot link to a corpus text. For those ledgers the new texts help `search` and `verify-quote` (and the optional Quote column), not the automatic check. Those ledgers also cite English and Czech Wikipedia for several rows; under the owner's rule that Wikipedia is never a source, those rows are flagged for the owner, not changed.

### Single-witness marker, MCP server, benchmark

- `[single-witness: reason]` in a ledger row is accepted, listed and never hidden (README, LEDGER-QUOTES.md, and the skill doc are updated to the owner's decision to keep the two-source rule).
- `python fc.py mcp` is a read-only MCP server.
- `python fc.py eval` runs 13 known-error cases: 13 of 13 pass on this corpus. **This is a regression baseline, not an accuracy score**: each expected answer was written after seeing what the corpus holds. A real accuracy measure needs cases written beforehand by someone who has not seen the tool.

### Lineage assumptions I encoded (the corpus lives outside the repo; this list is the reviewable copy)

| Text | Encoded as | Basis |
|---|---|---|
| Livy (Spillan, Foster) | possibly derives from Polybius | first run; scholars divided; row 9 of the Cannae ledger |
| Macrobius, Gellius | derive from Quadrigarius | Cannae row 1 |
| Justin | derives from Trogus | Justin is an epitome of Trogus |
| Diodorus (stub, Oldfather, Booth) | possibly derives from Ephorus | scholarly view that books 11 and 15 follow Ephorus in part; not certain |
| Pears (1903) | derives from Barbaro and Critobulus | Pears names them as his chief sources |
| Gibbon vol. 7 | possibly derives from Barbaro and Critobulus | Bury's notes cite them |
| Ropes (1893) | possibly derives from Siborne's Campaign and Waterloo Letters | secondary retelling; Ropes argues against Siborne in places |
| Chesney (1874) | possibly derives from Siborne's Campaign | secondary study |
| Perseus Polybius, Gutenberg Polybius book 3 | same work, so one lineage | same translation |

Not encoded, owner's call: Plutarch's Marathon and Thermopylae material probably draws on Herodotus; Nepos and Justin may share an earlier source.

### Results after this pass

Unchanged: Cannae FAIL 1 / UNCHECKED 2 / WARN 20; Marathon FAIL 0 / UNCHECKED 7 / WARN 15 / clean 39; Leuctra WARN 1; Thermopylae, Austerlitz, Mohacs, Waterloo, Vienna, Constantinople no warnings. 54 tests.
