# Claim ledger: the general Suleiman I (generals-suleiman)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (id `suleiman`, era `earlymodern`, home `mohacs` side 0, ability "Volley of the Janissaries"). Date of check: 2026-12-12. Checked by: Claude Sonnet 5.5, **with `tools/factcheck`**. No independent reviewer yet. No Wikipedia is used.

**How the sources were read.** This is the hardest of the five generals: no free English text of the Ottoman chronicles exists in the corpus. The sources are (1) an excerpt of Brodarics's eyewitness account in a modern Hungarian translation (Kulcsár), the only eyewitness text; (2) *Mohács 500 Dialogue* (2026, an open-access volume of scholarly chapters and secondary-school student papers, which quotes the Sultan's victory letter and the chronicler Kemalpaşazâde); (3) Fodor and Pap (Acta Orientalia 2018) for dates. (1) is copyright and (2) and (3) are repository files with unchecked licences, so all three are **private local use only**; quotes below are short. Brodarics quotes are in Hungarian because that is the edition read.

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 5 |
| DEBATED | 2 |
| INFERENCE | 0 |
| SCENARIO | 1 |
| UNVERIFIED | 1 |

(9 rows, one tag each.)

**Five weakest claims:**
1. Row 2: the importance of Janissary firearms and guns rests on a modern summary of Kemalpaşazâde and on Brodarics's hearsay about "the guns", not on a first-hand Ottoman text. [ATTESTED, thinly]
2. Row 3: army sizes. Brodarics gives 24,000 to 25,000 Hungarians and 300,000 Ottomans (a guess); the 2026 volume says about 100,000 Ottomans. [DEBATED]
3. Row 4: that the Hungarian charge "broke the first line". The sources say the Hungarian front lines attacked and the enemy began to give ground, "to draw us into the guns" (Brodarics's own suspicion). [DEBATED]
4. Row 6: Suleiman's birth year was not read. [UNVERIFIED]
5. Row 1: the Sultan was present and in command in the sense of the Ottoman victory letter; Ibrahim Pasha and Bâli Bey planned the advance. [ATTESTED]

**What was NOT verified (plain words):**
- Any Ottoman primary text directly (Suleiman's diary, Feridun, Kemalpaşazâde, Celalzade): only through modern summaries.
- The Latin of Brodarics (a public-domain scan exists at mek.oszk.hu but has no text layer; OCR is the next step).
- Hungarian army size from independent counts; the number of guns beyond "about eighty" in Brodarics.
- Suleiman's birth date.

**Recommended wording:** "Janissary firearms and guns" as part of the Ottoman army, not as the single cause; give the Hungarian size as "about 25,000 (Brodarics)" and the Ottoman as "estimates from tens of thousands to about 100,000".

**Owner decision needed:** none (army sizes are a SCENARIO choice).

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | Suleiman was present with the Ottoman army at Mohács, 29 August 1526 (Ibrahim Pasha and Bâli Bey directed the advance) | `generals.json` suleiman home; `mohacs.json` side 0 | home mohacs s0 | [ATTESTED] | Brodarics p. 6 (it became known that the emperor was among the Janissaries); Mohács 500 p. 181 (the Sultan's victory letter: "we combated for two hours"). | An eyewitness on the losing side and the Sultan's own letter, as quoted by a modern scholar: independent. Ibrahim Pasha and Bâli Bey planned the advance (Mohács 500 p. 35). | "hogy a császár köztük volt" (brodarics-kulcsar-excerpt, p.6) "we combated for two hours" (mohacs-500-dialogue-2026, p.181) |
| 2 | The Ottoman army had Janissaries with firearms and strong artillery, important to the result | ability "Volley of the Janissaries"; passive firearm bonus | firearm dealt 102, ability +12% | [ATTESTED] | Brodarics p. 6 (the guns were placed "as in a valley" so that our men could not reach them); Mohács 500 p. 35 (Kemalpaşazâde: Ottoman forces were armed with Janissaries and cannons, "primary factors affecting the outcome"). | The two witnesses are independent (a Hungarian eyewitness; an Ottoman chronicler summarised by a modern author). Neither is a first-hand description of Janissary volleys. | "Az ágyúk úgy helyezkedtek itt el mint valami völgyben" (brodarics-kulcsar-excerpt, p.6) "armed with Janissaries and cannons" (mohacs-500-dialogue-2026, p.35) |
| 3 | Army sizes: Hungarian about 25,000 (Louis II); Ottoman far larger | `mohacs.json` unit strengths | scenario values | [DEBATED] | Brodarics p. 3 ("vagy huszonnégy huszonötezer ember": about 24 or 25,000; the emperor's army "háromszázezer" strong); Mohács 500 p. 191 (historical sources suggest 100,000 Ottomans). | The Ottoman 300,000 is an eyewitness impression; the modern figure is much lower. Game values are a SCENARIO choice. | "vagy huszonnégy huszonötezer ember" (brodarics-kulcsar-excerpt, p.3) "historical sources suggest 100,000" (mohacs-500-dialogue-2026, p.191) |
| 4 | The Hungarian front lines attacked and the Ottoman line was seen to fall back, which Brodarics suspected was a ruse to draw them to the guns | event script | n/a | [DEBATED] | Brodarics p. 7 ("az ellenség hátrálni kezdett", the enemy began to fall back, or to draw us on to the guns); Mohács 500 p. 24 (a flawed Hungarian command structure led to the defeat). | Brodarics suspects a trap; the claim that the charge "broke" the line is not in the texts read. | "az ellenség hátrálni kezdett" (brodarics-kulcsar-excerpt, p.7) |
| 5 | King Louis II died after the battle fleeing, according to the tradition that he drowned in a stream | event / history text | n/a | [ATTESTED] [single-witness: Brodarics reports it as hearsay and the later source repeats the tradition] | Brodarics p. 10 (the king's body was sought; some said he "vízbe fulladt", drowned, with his horse in armour); Mohács 500 p. 40 (the king fell off his horse and drowned in the muddy river). | Brodarics reports it as hearsay; the later source follows the tradition. | "itt fulladt vízbe lovastul" (brodarics-kulcsar-excerpt, p.10) "fell off his horse and drowned" (mohacs-500-dialogue-2026, p.40) |
| 6 | Suleiman was born in 1494 | character card | 1494 | [UNVERIFIED] | Not read in any text. | Do not print a birth day. | |
| 7 | Suleiman reigned 1520 to 1566 and occupied Buda in 1541 | `generals.json` era | earlymodern | [ATTESTED] [single-witness: one modern article, Fodor and Pap] | Fodor and Pap p. 1 (acceded 1 October 1520; died at Szigetvár on 7 September 1566; "In 1541 Süleyman occupied Buda"). | The dates are attested in one modern source; the era label is the game's. | "In 1541 Süleyman occupied Buda" (fodor-pap-2018, p.1) |
| 8 | Era "early modern" (1500 to 1789); "Volley of the Janissaries" gives one firearm formation +12% damage for a turn | era and ability | earlymodern; dealt x112% | [SCENARIO] | none; game design. | A balance value. | |
| 9 | The battle was short: about two hours or less | event timing | about 2 hours | [ATTESTED] | Brodarics p. 9 ("körülbelül másfél órán keresztül tartott": the regular engagement lasted about an hour and a half); Mohács 500 p. 181 (the Sultan's letter: "we combated for two hours") and p. 23 ("no more than two hours"). | Three statements, two independent witnesses (Brodarics, the Ottoman letter); the later volume repeats them. | "körülbelül másfél órán keresztül tartott" (brodarics-kulcsar-excerpt, p.9) "no more than two hours" (mohacs-500-dialogue-2026, p.23) |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Hungarian army | Brodarics about 24,000 to 25,000; Mohács 500 up to about 29,000 to 32,000 (by one cited author) | scenario | an eyewitness against a later estimate |
| Ottoman army | Brodarics 300,000 (an impression); Mohács 500 about 100,000, 200,000 called exaggerated | scenario | estimates only; no count read |

## Sources actually read
| Source | Reference | How much read | Reliability note |
|---|---|---|---|
| Brodarics, *De conflictu Hungarorum cum Solymano* | Kulcsár's Hungarian translation, excerpt of 13 pages | all 13 pages | eyewitness chancellor, writing in 1527; modern translation, copyright |
| *Mohács 500 Dialogue* | PPKE repository, 2026 | the passages quoted | mixed: scholarly chapters and student papers; secondary |
| Fodor and Pap | Acta Orientalia Hungarica 71(2), 2018 | pp. 1 to 2 | Hungarian Academy scholars; secondary |

## Review (adversarial pass)
Two independent model reviews were run on 2026-12-12 (MiniMax and NVIDIA Nemotron via the owner's NVIDIA key). Applied: row 1 narrowed to presence, row 4 narrowed, row 5 marked single-witness and worded as tradition, row 7 retagged ATTESTED with a single-witness marker, era moved to row 8. A human reviewer should still check the Brodarics page references (the excerpt's own pages).
