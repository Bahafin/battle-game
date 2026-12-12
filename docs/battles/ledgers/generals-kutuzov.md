# Claim ledger: the general Kutuzov (generals-kutuzov)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (id `kutuzov`, era `napoleonic`, no home battle, ability "Refuse battle"). Date of check: 2026-12-12. Checked by: Claude Sonnet 5.5, **with `tools/factcheck`**. No independent reviewer yet. No Wikipedia is used.

This is a **replacement draft** for the Kutuzov half of `generals-napoleon-kutuzov.md` (which leans on Wikipedia and web summaries and read no period text). It is for the owner to review; the old file is untouched.

**How the sources were read.** OCR scans of public-domain books held in the private corpus: Stutterheim, *A Detailed Account of the Battle of Austerlitz* (an Austrian staff officer, 1807; spells the name "Koutousoff"), Burton, *From Boulogne to Austerlitz* (1912; "Kutusoff"), Marbot, *Memoirs* (French officer, English 1892). For 1812, the campaign the ability is named after, the corpus has only Ségur (a French aide of Napoleon, 1825), a hostile witness. OCR can misread words and numbers; the quotes below were matched by the tool.

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 2 |
| DEBATED | 1 |
| INFERENCE | 0 |
| SCENARIO | 2 |
| UNVERIFIED | 1 |

(6 rows, one tag each.)

**Five weakest claims:**
1. Row 4: that Kutuzov refused a decisive battle on purpose in 1812. The only 1812 text read is Ségur, a hostile French witness who covers the Moscow retreat period and does not state the strategy. [UNVERIFIED]
2. Row 2: his real authority at Austerlitz. The army was his by title but both emperors were present with their own headquarters and the plan came from Weyrother. [DEBATED]
3. Row 3: that the 1805 retreat was a plan to avoid battle until reinforced, rather than events forcing it. Both texts describe the retreat; neither states his intention in the quoted words. [ATTESTED, as a fact of the retreat]
4. Row 5: the passive ("your routers are cut down at 90%") has no historical basis. [SCENARIO]
5. Row 6: his era and dates were not read in any text. [SCENARIO]

**What was NOT verified (plain words):**
- 1812 beyond what Ségur's volumes show: Borodino and the retreat before Moscow, and any Russian view. Clausewitz's 1843 English translation was not found as a scan; the modern editions are copyrighted.
- His life before 1805 and his dates.
- Russian-language sources.

**Recommended wording:** "style inspired by" the 1805 retreat to Moravia; do not call the card a portrait of 1812 until a 1812 source is read.

**Owner decision needed:** (a) keep Kutuzov without a home battle (his command at Austerlitz is [DEBATED], row 2); (b) whether to look for a Russian-side 1812 source.

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | Kutuzov commanded the Russian army in the 1805 campaign | `generals.json` kutuzov (no home battle) | n/a | [ATTESTED] | Stutterheim (the Russian army "under the command of the General in Chief Koutousoff"); Burton (Kutusoff with 40,000 Russians at Braunau on 20 October); Marbot (the Russians "under General Kutusoff", 50,000 in his count). | Three authors; an Austrian, an English historian (1912) and a French participant. | "under the command of the General in Chief Koutousoff" (stutterheim-austerlitz-1807, 0) "under General Kutusoff" (marbot-memoirs-1-1892, 0) |
| 2 | Kutuzov commanded at Austerlitz, 2 December 1805 | no home entry (kept off the Russian side in `austerlitz.json`) | none | [DEBATED] | Stutterheim (Koutousoff's headquarters at Hodiegitz, those "of the two Emperors" at Krzizanowitz near Austerlitz); Burton (the battle was fought "in accordance with a plan drawn up by Weyrother"). | He held the army command by title; the Emperors had their own headquarters and the plan was Weyrother's: nominal, not full command. | "those of the two Emperors" (stutterheim-austerlitz-1807, 0) "in accordance with a plan drawn up ... by Weyrother" (burton-boulogne-austerlitz-1912, 0) |
| 3 | In 1805 Kutuzov retreated before Napoleon, from the Inn to Moravia, hoping to join the second Russian army | ability "Refuse battle" | n/a | [ATTESTED] | Stutterheim (he "executed a difficult retreat from the river Inn upon Moravia"); Burton (he "judged it better to retire" and later "continued his retreat to Molk"). | Both describe the retreat. His intention (to save the army and join the second Russian army) is Burton's reading; Stutterheim states the fact. | "executed a difficult retreat from the river Inn upon Moravia" (stutterheim-austerlitz-1807, 0) "judged it better to retire hoping to join the second" (burton-boulogne-austerlitz-1912, 0) |
| 4 | In 1812 Kutuzov avoided a decisive battle with Napoleon's army and wore it down | ability "Refuse battle" flavour | n/a | [UNVERIFIED] | Ségur (a French aide of Napoleon, 1825) vol. 2: Kutusoff "deceived by this feint was still waiting for the grand army"; the Russian attack at Malo-Yaroslavets "directed by Kutusoff was feeble"; the Russian generals, an English observer (Wilson) reports, suspected their commander. | One hostile French witness, not a Russian one: Ségur shows a general who did not fight when he could, but the passages do not establish a strategy; whether it was a plan, caution or incapacity is not settled by what was read. A review rightly asked for a source that states the strategy. The retreat before Moscow and Borodino are not covered by the volumes read. | "directed by Kutusoff was feeble" (segur-russia-2-1825, 0) "deceived by this feint was still waiting for the grand army" (segur-russia-2-1825, 0) |
| 5 | His troops cut down routers at 90% (passive) | passive "cutDownOwn 90" | 90 | [SCENARIO] | none; game design. | A balance choice. | |
| 6 | Kutuzov's era is "napoleonic" (1789 to 1830); "Refuse battle" withdraws a formation one extra hex and cuts damage taken 3% | `generals.json` era and ability | napoleonic; withdraw +1, taken 97 | [SCENARIO] | The game's era table (docs/design/generals.md section 2.3); game design. | A definition and a balance value. | |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| none | no historical number is used in the card (army strengths were seen in the sources but are not claims here) | | |

## Sources actually read
| Source | Reference | How much read | Reliability note |
|---|---|---|---|
| Stutterheim | 1807 English translation (scan) | the passages quoted | an Austrian staff officer's account |
| Burton | 1912 (scan) | the passages quoted | a British military historian, secondary |
| Marbot, *Memoirs* | English 1892 (scan) | the passage quoted | a French participant, written decades later |

## Review (adversarial pass)
Two independent model reviews were run on 2026-12-12 (MiniMax and NVIDIA Nemotron via the owner's NVIDIA key). Applied: row 3 narrowed, row 4 retagged UNVERIFIED, the strength row removed. A human reviewer is still wanted.
