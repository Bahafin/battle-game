# Claim ledger: the general Wellington (generals-wellington)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (id `wellington`, era `napoleonic`, home `waterloo` side 1, ability "Reverse slope"). Date of check: 2026-12-12. Checked by: Claude Sonnet 5.5, **with `tools/factcheck`**. No independent reviewer yet. No Wikipedia is used.

**How the sources were read.** Public-domain books held in the private corpus as OCR scans: Siborne, *The Waterloo Campaign* (1844, by chapter), Siborne (ed.), *Waterloo Letters* (1891, letters from officers who were there; whole work), Ropes, *The Campaign of Waterloo* (1893; whole work). Siborne's book prints Wellington's own despatch of 19 June 1815 (in its last chapter), the primary source. Ropes, Chesney, Kennedy and Houssaye are also in the corpus; Houssaye gives the French view. OCR can misread words and numbers; the quotes below were matched by the tool, figures should be checked against the page image before use.

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 3 |
| DEBATED | 1 |
| INFERENCE | 1 |
| SCENARIO | 3 |
| UNVERIFIED | 0 |

(8 rows, one tag each. Row 4 is single-witness by the ledger's own marker.)

**Five weakest claims:**
1. Row 3: that Wellington *deliberately* chose the reverse slope to shelter infantry from artillery. The accounts show troops sheltered behind the crest; whether this was his design on the day or a use of the ground is an interpretation. [DEBATED]
2. Row 4: his age at Waterloo comes from one author. [ATTESTED, single witness]
3. Row 5: "defensive general" as a description of his style is a summary, not a documented fact. [INFERENCE]
4. Row 6: the era label "napoleonic" is the game's table, and his dates (1769 to 1852) were not read in any text. [SCENARIO]
5. Row 1: Siborne and Ropes are not independent of Wellington's own despatch (both build on it); the despatch is the only true primary witness here. [ATTESTED]

**What was NOT verified (plain words):**
- No Wellington text beyond the Waterloo despatch was read (his Peninsular orders and later letters were not).
- The idea that he *invented* the reverse-slope method (it was an old one) was not tested.
- Whether Wellington personally ordered each withdrawal behind the crest: the officers' letters describe it, not who gave the order.
- His birth and death dates; his command of the allied army at Quatre Bras.

**Recommended wording:** cards say "style inspired by": the ability is about sheltering troops behind a ridge, not a claim that Wellington devised it.

**Owner decision needed:** none.

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | Wellington commanded the Anglo-allied army at Waterloo, 18 June 1815 | `generals.json` wellington home; `waterloo.json` side 1 | home waterloo s1 | [ATTESTED] | Siborne, chapter 20 (appendix: the Duke of Wellington's despatch to Earl Bathurst, Waterloo, 19 June 1815, his own report of the battle); Houssaye (the French side names the opposing force "Wellington's army" in Napoleon's plan). | Wellington's own despatch is the primary source; Siborne reprints it. Houssaye, a French historian working from French archives, is an independent second witness that the army was his. | "the Duke of Wellington to Earl Bathurst" (siborne-waterloo-1844, 20) "destroy Wellington's army to his left in the evening" (houssaye-1815-waterloo-1900, 0) |
| 2 | The allied army stood on a ridge (Mont-Saint-Jean) whose rear slope hid the troops from the French guns | ability "Reverse slope" | taken -10% for one formation | [ATTESTED] | Siborne ch. 9 (the ground behind the ridge was a "gently inclined reverse slope along nearly the whole extent of the ridge"); Ropes ("the reverse slope offered excellent protection for infantry lying behind it"). | Both describe the ground. Ropes may follow Siborne on topography, so the pair is a weak two-source pair. | "presenting a gently inclined reverse slope along nearly the whole extent of the ridge" (siborne-waterloo-1844, 9) "The reverse slope offered excellent protection for infantry lying behind it" (ropes-campaign-waterloo-1893, 0) |
| 3 | Wellington had troops withdrawn behind the crest so as to be out of the French artillery's sight | ability design | n/a | [DEBATED] | Siborne, *Waterloo Letters* (officers' letters): troops "withdrawn behind the crest of the main position so as to be under cover from the Enemy's Artillery". | The letters show it happened and why; whether Wellington ordered it as a plan is not shown in the text read. | "withdrawn behind the crest of the main position so as to be under cover from the Enemy's Artillery" (siborne-waterloo-letters-1891, 0) |
| 4 | Wellington was 46 at Waterloo and had never met Napoleon before | card flavour / design doc | n/a | [ATTESTED] [single-witness: only Ropes states it in the texts read] | Ropes: "having just passed his forty-sixth birthday"; "He had never met Napoleon before". | A birth in 1769 follows from the age; no second text read. | "He had never met Napoleon before" (ropes-campaign-waterloo-1893, 0) "having just passed his forty-sixth birthday" (ropes-campaign-waterloo-1893, 0) |
| 5 | Wellington's style was defensive: he chose good ground and held it | passive "all damage taken -2%" | taken 99 | [INFERENCE] | Ropes (the Waterloo ridge was "admirably suited for defensive purposes"); Wellington's despatch (the army held its position). | A summary drawn from this battle only; his Peninsular record was not read. | "The ridge was admirably suited for defensive purposes" (ropes-campaign-waterloo-1893, 0) |
| 6 | Wellington's era is "napoleonic" (1789 to 1830) | `generals.json` era | napoleonic | [SCENARIO] | The game's era table (docs/design/generals.md section 2.3). | A definition, not a history claim. | |
| 7 | "Reverse slope" gives one formation -10% damage for a turn | ability | taken 90 | [SCENARIO] | none; game design. | Numbers are balance values. | |
| 8 | "Rout spread -3" and "all taken 99" are the passive | passive | taken 99 | [SCENARIO] | none; game design. | Numbers are balance values. | |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| none | no historical number is used in the card | | |

## Sources actually read
| Source | Reference | How much read | Reliability note |
|---|---|---|---|
| Siborne, *The Waterloo Campaign* | 1844 (scan; chapters 9 and 20) | the passages quoted | detailed, written 29 years after, used officers' letters; the despatch is reprinted in an appendix |
| Siborne (ed.), *Waterloo Letters* | 1891 (scan) | the passage quoted | participants' letters, collected years later: memory, not contemporary notes |
| Ropes, *The Campaign of Waterloo* | 1893 (scan) | the passages quoted | an American historian; a careful secondary account |

## Review (adversarial pass)
Not yet done. The same model family wrote and checks this ledger; an independent reviewer should try to disprove rows 1 to 3.
