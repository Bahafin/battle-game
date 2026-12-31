---
name: battle-fact-check
description: Research or fact-check a historical battle for the game. Builds a claim ledger (every number and event with sources and confidence), prefers primary sources, requires two independent sources per number, and ends with a sign-off sheet. Use when adding a battle, changing battle data, or auditing one.
---

# Battle fact-check and research procedure

Goal: every historical claim the game makes (strengths, casualties, terrain, timing, who did what) is traceable to a source, with an honest confidence label. The game may simplify, but it must never present a scenario choice as established history.

## Ground rules
- Public sources only; no accounts, no purchases, no downloads of unknown executables.
- Wikipedia is a starting point and a pointer to sources, never the final authority for a number.
- Primary sources first when they are free and readable: Perseus (perseus.tufts.edu), Wikisource, Project Gutenberg, Internet Archive full texts, Livius.org, Fordham Sourcebook, Gallica, Hathitrust public-domain books. Try several mirrors when one fails (Perseus XML, Wikisource, Gutenberg, archive.org).
- Modern books (Krentz, Lazenby, Chandler...) are not readable in full. Cite them only for what you actually saw quoted on a public page and say where. Never attribute a claim to a book you did not read; tag it [UNVERIFIED] instead.
- Never invent a source, page number or quote. If you cannot find it, say so.
- Do not copy long passages. Summarise in your own words; quotations under 15 words.

## Confidence tags (use exactly these)
- [ATTESTED]: stated by two independent sources you read (independent means one does not copy the other: later authors who retell an earlier one, or two transmitters of one lost source, count once). Owner decision, 2026-12-11: the two-source rule stays; where only one witness survives (common for ancient events) the row says so with `[single-witness: reason]`, which the tool accepts and lists but does not hide. A marker without a reason still warns.
- [DEBATED]: sources you read disagree. List the range and who says what.
- [INFERENCE]: derived by you from attested facts (show the arithmetic).
- [SCENARIO]: a game design choice, not history (strengths scaled for balance, map layout, scripted events, loss permille targets).
- [UNVERIFIED]: from memory or from a source you could not read.

## Steps
1. Read the battle file (`Assets/Game/Resources/Battles/<id>.json`) and the existing research sheet (`docs/battles/<id>-research.md`).
2. Build the claim ledger in `docs/battles/ledgers/<id>.md` from `docs/battles/ledgers/TEMPLATE.md`. One row per claim: strengths per formation and per side, casualties, commanders, terrain features, the sequence of events used in `events` and `aiScript`, the date, the historical winner, the briefing and historySummary sentences (each factual sentence is a claim).
3. For each claim find sources: at least one primary where one exists, and at least two independent sources for every NUMBER. Record source, location (chapter/section or URL), what it says, and the tag.
4. Reconcile: where numbers conflict, record the range, pick the game's value, and mark it [SCENARIO] with the reason (usually balance or readability).
5. Adversarial pass (a separate reviewer, preferably a different model): try to disprove each [ATTESTED] row, check that quotes and chapter references exist, and look for claims in the briefing/history text that have no row. Record the result in the ledger's "Review" section.
6. Produce the one-page sign-off sheet at the top of the ledger: counts of ATTESTED / DEBATED / INFERENCE / SCENARIO / UNVERIFIED, the five weakest claims, and a recommended wording change for anything the game states too confidently (e.g. 'about', 'according to Herodotus').
7. Never edit the battle JSON during a fact-check; list proposed changes in the ledger. The owner (or the App dev session on the owner's instruction) applies them.

## Optional tool support
The fact-check tool is now a separate project (`C:\projects\factcheck`, private repo `Bahafin/factcheck`); see `docs/FACTCHECK.md` for how to call it. It keeps a local corpus of public-domain texts outside any repo and can search them, verify a quote against a source and locator, and lint a ledger (`python C:\projects\factcheck\fc.py check-ledger docs/battles/ledgers/<id>.md`): it flags citations to sections that do not exist, quotes that are not where the row says, and ATTESTED rows whose sources share one lineage. It checks citations, not truth, and does not replace the adversarial review in step 5. Optional quote convention: `LEDGER-QUOTES.md` in that project. First run on Cannae: `docs/battles/ledgers/TOOL-FINDINGS.md`.

## Output quality bar
- Every ledger row has a tag and a source or an explicit 'none found'.
- No row is [ATTESTED] on a single modern source, and none on one witness unless it carries the single-witness marker and its reason.
- The sign-off sheet says in plain words what was NOT verified.
