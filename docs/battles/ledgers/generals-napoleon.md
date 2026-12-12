# Claim ledger: the general Napoleon (generals-napoleon)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (id `napoleon`, era `napoleonic`, home `austerlitz` side 0 and `waterloo` side 0, ability "Concentrate the blow"). Date of check: 2026-12-12. Checked by: Claude Sonnet 5.5, **with `tools/factcheck`**. No independent reviewer yet. No Wikipedia is used.

This is a **replacement draft** for the Napoleon half of `generals-napoleon-kutuzov.md`, which leans on Wikipedia and web summaries (20 mentions) and read no primary or period text. It is offered for the owner to review; the old file is untouched.

**How the sources were read.** OCR scans of public-domain books in the private corpus: Stutterheim, *A Detailed Account of the Battle of Austerlitz* (an Austrian staff officer, 1807), Marbot, *Memoirs* (a French officer present, written decades later, English 1892), Wellington's despatch of 19 June 1815 as printed in Siborne (1844), Ropes, *The Campaign of Waterloo* (1893), Houssaye, *1815: Waterloo* (a French historian, English 1900). OCR can misread words and numbers; the tool matched each quote below to its text.

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 2 |
| DEBATED | 1 |
| INFERENCE | 1 |
| SCENARIO | 2 |
| UNVERIFIED | 1 |

(7 rows, one tag each.)

**Five weakest claims:**
1. Row 5: that Napoleon's cavalry were a particular menace to routing troops. No text read supports the passive "cut down routers"; it is a game choice. [UNVERIFIED]
2. Row 3: "concentrate the blow" as his style. The texts read show the 1815 plan (central position, defeat in detail), one campaign; generalising to his whole career is an inference. [INFERENCE]
3. Row 4: the Austerlitz trap rests on Marbot (wrote decades later); an Austrian account describes an allied error, not a trap. [DEBATED]
4. Row 2: Waterloo command is certain, but every source here is one side's or later retelling of the same despatch.
5. Row 6: his birth year and age were not read in any text. [SCENARIO]

**What was NOT verified (plain words):**
- Napoleon's own bulletins, orders and correspondence (not in the corpus).
- Whether he used the central position or the "feigned weak right" at Austerlitz as a plan fixed in advance (Marbot says so; sources disagree on how much was foresight).
- His life dates; the 1796 to 1815 career as a whole; any modern scholarship (Chandler, Duffy, and others are copyrighted and not read).

**Recommended wording:** "style inspired by" and "concentrate" for the decisive blow, not "invented"; do not use "cut down routers" as a historical claim.

**Owner decision needed:** none.

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | Napoleon commanded the French army at Austerlitz, 2 December 1805 | `generals.json` napoleon home; `austerlitz.json` side 0 | home austerlitz s0 | [ATTESTED] | Stutterheim (the Emperor Napoleon at Brunn, placing his army); Marbot (the trap laid by Napoleon at Austerlitz). | An Austrian staff officer and a French participant: independent of each other. The date comes from neither passage quoted. | "The Emperor Napoleon established himself on the 20th November at Brunn" (stutterheim-austerlitz-1807, 0) "falling into the trap laid by Napoleon" (marbot-memoirs-1-1892, 0) "the action of the 2d of December" (stutterheim-austerlitz-1807, 0) |
| 2 | Napoleon commanded the French army at Waterloo, 18 June 1815 | `generals.json` napoleon home; `waterloo.json` side 0 | home waterloo s0 | [ATTESTED] | Wellington's despatch of 19 June 1815, printed in Siborne ch. 20 ("Bonaparte, having collected the First, Second, Third, Fourth, and Sixth Corps"); Houssaye (his campaign plan: the French side's own account). | The Duke's despatch is the enemy's report; Houssaye works from French records: two sides. | "Bonaparte, having collected the First, Second, Third, Fourth, and Sixth Corps" (siborne-waterloo-1844, 20) "to attack the enemy without giving him time to concentrate his forces" (houssaye-1815-waterloo-1900, 0) "on the 18th of June" (houssaye-1815-waterloo-1900, 0) |
| 3 | In 1815 his plan was to take a central position and beat the enemy's armies one at a time; as a lifelong style ("concentrate the blow") this is an inference from that campaign | ability "Concentrate the blow" | dealt +6% in radius 2 | [INFERENCE] | Ropes (the plan of 1815: "taking a central position and of attacking them one at a time"); Houssaye (attack "without giving him time to concentrate"). | Both texts describe the 1815 campaign only; a general statement about his career is an inference from one campaign. Marbot and Stutterheim show the same cast of mind at Austerlitz (row 4). | "of taking a central position and of attacking them one at a time" (ropes-campaign-waterloo-1893, 0) "to attack the enemy without giving him time to concentrate his forces" (houssaye-1815-waterloo-1900, 0) |
| 4 | At Austerlitz he made a show of keeping close to the pools, and the allied left fell into a trap | event script / briefing | n/a | [DEBATED] | Marbot (the enemy's left "falling into the trap laid by Napoleon when he made a show of keeping close to the pools"); Stutterheim (Napoleon saw at once "how ill combined" the allied movement was). | Marbot wrote decades later and was a junior officer; Stutterheim is the Austrian view and does not name a trap. The two sources support different things: Marbot a feint and a trap (a plan), Stutterheim an allied movement that was "ill combined" (an error Napoleon exploited). Which it was is argued, so the row is DEBATED. | "when he made a show of keeping close to the pools" (marbot-memoirs-1-1892, 0) "immediately saw how ill combined was the" (stutterheim-austerlitz-1807, 0) |
| 5 | Napoleon's cavalry cut down routing troops (passive) | passive "cut down routers 105" | cutDownCav 105 | [UNVERIFIED] | Not supported by any text read. | A game choice for a cavalry-pursuit flavour; do not present as history. | |
| 6 | Napoleon's era is "napoleonic" (1789 to 1830) | `generals.json` era | napoleonic | [SCENARIO] | The game's era table (docs/design/generals.md section 2.3). | A definition, not a history claim. | |
| 7 | "Concentrate the blow" gives one formation and friends within two hexes +6% damage for a turn | ability | dealt x106% (+6%) | [SCENARIO] | none; game design. | A balance value, set after the 2026-12-07 sweep. | |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| game numbers only | cavalry cut-down 105, dealt x106% | as stated | balance values, not history |

## Sources actually read
| Source | Reference | How much read | Reliability note |
|---|---|---|---|
| Stutterheim | 1807 English translation (scan) | the passages quoted | an Austrian staff officer's account; the losing side |
| Marbot, *Memoirs* | English 1892, vol. 1 (scan) | the passages quoted | a participant, written decades later, apt to flatter |
| Siborne | 1844 (scan, ch. 20 appendix) | Wellington's despatch | the Duke's report of 19 June 1815 |
| Ropes | 1893 (scan) | the passages quoted | careful secondary account |
| Houssaye | English 1900 (scan) | the passages quoted | a French historian drawing on French archives |

## Review (adversarial pass)
Two independent model reviews were run on 2026-12-12 (MiniMax and NVIDIA Nemotron via the owner's NVIDIA key). Applied: dates now quoted (rows 1 and 2), row 3 narrowed to 1815, row 4 retagged DEBATED, row 7 clarified. A human reviewer is still wanted.
