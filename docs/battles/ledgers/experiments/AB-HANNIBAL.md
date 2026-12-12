# Experiment: the same ledger with and without the tool (Hannibal)

Date: 2026-12-11. One small trial, not a study. Treat it as a first look at what the tool adds.

## Setup
- **Claims:** the same 10 claims about Hannibal (commander at Cannae and the date, the double envelopment, Hasdrubal's cavalry, Roman losses, the Alps and elephants, Trebia and Trasimene, the wind, the Maharbal anecdote, Zama, life dates).
- **With the tool:** `docs/battles/ledgers/generals-hannibal.md`, written by me using `tools/factcheck` (search, verify-quote, check-ledger) over the private corpus of public-domain and non-commercial texts.
- **Without the tool:** `hannibal-without-tool.md`, written by a fresh sub-agent that was forbidden to use the tool, the corpus, any earlier Cannae ledger or Wikipedia. It worked from public web pages through a fetch tool that returns a model-written digest of each page, not the raw text (the agent said so in its ledger).
- **Scoring:** after both were written, I checked the no-tool ledger's quotes and section numbers against the corpus with the tool (`check-ledger` plus targeted `search`).
- **Limits:** one battle, one claim set I chose, both authors the same model family, and I know the tool well. The two arms also had different sources (the corpus has Shuckburgh, Foster, Perrin; the no-tool agent read Paton and Roberts through digests), so quote wording differs even when the facts agree.

## Result in one paragraph
The careful no-tool ledger made **no wrong citation that I could find**: every chapter-level locator that could be checked was correct (Polybius 3.74, 3.84, 3.115 to 3.118, 15; Livy 22.7, 22.43, 22.46, 22.49, 22.51; Appian sections 21, 22, 25; Nepos, Hannibal 13). It was honest about gaps (the date, the year of Zama and the Alps, Livy 39.51). The tool did not catch an error the other process made. What the tool added is **verifiability and a few findings the digest route could not reach**.

## What differed
| Point | Without the tool | With the tool |
|---|---|---|
| Quotes | about 18 quoted phrases; 7 appear word for word in a corpus text, the rest are from other translations (Paton, Roberts, Watson) or digest paraphrases, so they cannot be checked | 17 quotes, all verified by the tool at the stated section in the named edition (I checked before writing, which is what the tool is for) |
| Section numbers | subsection numbers such as 3.116.5, 3.74.11, 3.84.7 taken from digests; the chapters match, the subsections cannot be confirmed in the editions held | chapter or section as the edition numbers it, with the coarse level stated where an edition has no sections |
| Roman dead at Cannae | 70,000 (Polybius), 45,500 plus 2,700 (Livy), 50,000 (Appian); flagged as a range | the same range, plus the edition finding: the Spillan translation of Livy 22.49 reads "forty thousand foot", the Foster translation "forty-five thousand five hundred" |
| The wind | ATTESTED for the wind, intent INFERENCE; noted Polybius is silent | DEBATED: Plutarch and Appian have it, Polybius (searched, "wind" and "dust" in his Cannae chapters) does not |
| Independence | marked three rows single-witness by hand, "Livy follows Polybius" | the tool shows the same pair as a warning unless the derivation is rejected; marked one row (Zama) single-witness |
| OCR | not applicable | a Watson Nepos scan reads "Flamiuius" for Flaminius: scan text must be checked, and fuzzy search finds it |
| Ledger-level checking | none | `check-ledger` runs in seconds and can be re-run after any change |

## What this says about the end goal
1. **The value is auditability more than error prevention, on this evidence.** A careful researcher got the citations right. The tool makes every quote and locator re-checkable by anyone, against a named edition, without trusting a summary. That matters for a ledger that other people (or a later model) will rely on; it matters less if the author is already careful.
2. **Where it did catch real things:** edition differences in numbers (Livy), the absence of a claim in the best witness (Polybius and the wind), and exact wording. The error types found earlier in the battle ledgers (wrong section, wrong author) came from less careful runs; the tool is the safety net for those.
3. **A digest tool is the weak link in the no-tool arm.** Summaries returned by a fetch tool are not quotations. The no-tool agent knew and said so; a less careful one might not.
4. **Not shown by this trial:** speed, cost, whether a different reviewer would trust the no-tool ledger less, and whether the result holds on harder sources. One more trial on a medieval or early-modern general (Suleiman) would test the harder case, where free primary texts are scarce.
