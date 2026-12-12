# Independent review of the five generals ledgers by non-Claude models (2026-12-12)

The ledgers were written and checked by Claude, which the tool flags as one model family reviewing itself. The owner asked for a free model on NVIDIA's API catalog (their key, an environment variable; never printed or stored) to act as an independent reviewer. Only ledger text was sent; no corpus text.

## Which model
Tried: `minimaxai/minimax-m3.1-flash` (fast, about 20 s per ledger), `nvidia/nemotron-3-ultra-550b-a55b` (about 30 s), `mistralai/mistral-large-4-1t-a52b` (timed out on a ledger, about 3 tokens a second), `z-ai/glm-5.3-flash` (slow here). Used: MiniMax as the main reviewer and Nemotron as a second opinion, all five ledgers, both models.

**Caution found in testing:** a model asked from memory said Herodotus gives 10,000 Athenians at Marathon (wrong: it is Nepos and Justin). So a reviewer that cannot see the sources can be confidently wrong. Every point below was checked against the corpus or the project's rules before any change.

## What the reviewers found that was valid (applied)
- Hannibal: the Alps row cited a river crossing (Polybius 3.46) as the Alpine passage; the right passage is 3.55 (fixed). The Zama row had no passage naming both Hannibal and Scipio (added 15.15). The envelopment row lacked a quote for the Africans on the wings (added, 3.115). The death-year value was not in the texts read (reworded). The sign-off note named only row 9 as single-witness; it is rows 9 and 10.
- Wellington: the sheltering behind the crest does not show Wellington ordered it (claim narrowed, tag corrected). "Defensive style" was narrowed to what Waterloo shows. The reconciliation table now lists the game numbers.
- Napoleon: the dates were not in the quoted words (quotes for 2 December and 18 June added). The Austerlitz "trap" row was retagged DEBATED (the two sources support different things). The 1815 plan was kept separate from "a lifelong style".
- Kutuzov: the 1812 row was retagged UNVERIFIED (Ségur, a hostile French witness, does not state a strategy); the retreat claim was narrowed to what the two quotes say; an unneeded strength row was removed.
- Suleiman: "led" narrowed to "was present"; the Hungarian "pushed the front back" narrowed; the drowning marked single-witness and worded as tradition; the reign dates retagged ATTESTED with a single-witness marker (one modern article).

## What was not applied, and why
- Both models repeatedly said Livy and Polybius may not be two witnesses. The tool already warns on that and it is an open owner question; the rows were not changed.
- Nemotron said ATTESTED with a single-witness marker contradicts the rules. The owner's decision (2026-12-11) is exactly that form, so it stays.
- MiniMax miscounted the Kutuzov sign-off (the ledger's count was right) and asked for the `generals.json` text to be reproduced in each ledger; both were not changed.
- Points that rest only on the reviewer's memory of history were not applied without a source.

## Limits
Two models, one pass each, no access to the sources: it is an adversarial read of the argument, not a re-verification. A human or a reviewer with the sources open is still wanted. The reviewer script is `tools/factcheck/extras/independent_review.py` and is opt-in.
