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
| Marathon | 61 | 0 | 32 | 9 | 20 |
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
