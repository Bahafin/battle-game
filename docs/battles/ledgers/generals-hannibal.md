# Claim ledger: the general Hannibal (generals-hannibal)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (id `hannibal`, era `ancient`, home `cannae` side 0, ability "The jaws close"). Date of check: 2026-12-11. Checked by: Claude Sonnet 5.5, **with `tools/factcheck`** (every quoted text below was checked by the tool against the exact edition named). No independent reviewer yet.

**How the sources were read.** Texts in the private corpus, public translations: Polybius (Shuckburgh 1889), Livy (Foster, Loeb 1929, and Spillan and Edmonds), Plutarch *Fabius* (Perrin, Loeb 1916), Appian (White 1899), Nepos (Watson 1853). Perseus-digitised texts (Foster Livy, Perseus Polybius, Perseus Appian) are free for non-commercial use and are private. Section numbers are Perseus's; Plutarch's are chapter-level only (Perrin scan, no section numbers). No Wikipedia is used anywhere. Quotes are checked by `python tools/factcheck/fc.py check-ledger` (see the Quote column).

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 5 |
| DEBATED | 4 |
| INFERENCE | 1 |
| SCENARIO | 2 |
| UNVERIFIED | 1 |

(13 rows, one tag each. Rows 9 and 10 carry the single-witness marker.)

**Five weakest claims:**
1. Row 2: the day (2 August) is known to me only from the battle ledger; I did not read Macrobius or Gellius, who both depend on one lost annalist. [UNVERIFIED]
2. Row 5: Roman losses. Polybius says seventy thousand dead; Livy (Foster) gives 45,500 foot and 2,700 horse; the older Spillan translation reads "forty thousand foot". [DEBATED]
3. Row 8: the wind. Plutarch and Appian make it a plan; Polybius (the best witness for the battle) does not mention it. [DEBATED]
4. Row 9: the Maharbal anecdote. Only Livy tells it in the texts read. [DEBATED, single witness]
5. Row 11: Hannibal's life dates. The birth year is an inference from "nine years old" and a date for his father's expedition that is not in the texts read; the death rests on Nepos. [INFERENCE]

**What was NOT verified (plain words):**
- Macrobius and Gellius (the 2 August date) were not read; they exist in the corpus only as metadata.
- No Greek or Latin original was read; Plutarch's section numbers (16.1) are not checkable in the scan (chapter 16 only).
- The year of Hannibal's death and whether the Maharbal exchange happened are open.
- Livy 21 sections that the Perseus typing lost (21.35 among them) cannot be checked.
- Whether the game's ability is a fair summary of his style is a design judgement, not a historical fact.

**Recommended wording:** cards say "style inspired by", and the ability text should not say Hannibal "used the wind".

**Owner decision needed:** none; two rows (8, 9) are the ones to keep out of any card text.

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | Hannibal commanded the Carthaginian army at Cannae | `generals.json` hannibal home; `cannae.json` side 0 | home cannae s0 | [ATTESTED] | Polybius 3.116 (Hannibal in the centre of his line); Livy 22.46 (Hannibal crosses the river and arrays his corps). | Two ancient authors; Livy's account is not independent of Polybius with certainty (shared-source question). | "he too had taken his place on the centre" (polybius-3-shuckburgh, 3.116) |
| 2 | The battle was fought on 2 August 216 BC | `cannae.json` history text | date | [UNVERIFIED] | Not read. The Cannae ledger row 1 cites Macrobius 1.16.26 and Gellius 5.17.5; both are metadata-only in the corpus. | The year follows from Polybius's consuls; the day is one witness (Quadrigarius through two transmitters). | |
| 3 | Cannae was a double envelopment: the centre advanced in a crescent and gave way, the Africans on the wings turned inward, the cavalry closed behind | ability "The jaws close", passive flank and rear | flankAdd 4, rearAdd 4 | [ATTESTED] | Polybius 3.113 (line "crescent shaped"); 3.115 (the Gauls "gave way and retired to the rear"); 3.116 (cavalry "charging the Roman legions on the rear"); Livy 22.46 (Africans at both ends, Gauls and Spaniards between). | The word "envelopment" is modern; the ancient accounts describe the crescent, the retreat and the charge in the rear. Both authors agree in outline. Polybius 3.115 also says the Romans were "caught between two hostile lines of Libyans" (the Africans on the wings). | "the Romans were caught between two hostile lines of Libyans" (polybius-3-shuckburgh, 3.115) "the whole line became crescent shaped" (polybius-3-shuckburgh, 3.113) "they gave way and retired to the rear" (polybius-3-shuckburgh, 3.115) "charging the Roman legions on the rear" (polybius-3-shuckburgh, 3.116) |
| 4 | Hasdrubal's cavalry on the left beat the Roman cavalry, then rode round to the rear | none (battle detail) | n/a | [ATTESTED] | Polybius 3.116 (Hasdrubal, "after all but annihilating the cavalry by the river", then charges the legions in the rear); Livy 22.47 (the Gallic and Spanish horse on the left defeat the Roman cavalry). | Livy does not make Hasdrubal the leader in this passage; Polybius names him. | "after all but annihilating the cavalry by the river, came from the left" (polybius-3-shuckburgh, 3.116) |
| 5 | Roman dead at Cannae: tens of thousands | `cannae.json` | n/a | [DEBATED] | Polybius 3.117 (seventy thousand dead, ten thousand captured); Livy 22.49 (Foster: forty-five thousand five hundred foot and two thousand seven hundred horse); Livy 22.49 (Spillan: "forty thousand foot", a different reading of the same sentence). | The Foster Latin figure agrees with the Cannae ledger's 45,500; the Spillan translation reads differently: different printed editions of the Latin read different numbers, so the figure depends on the edition used. | "to the number of seventy thousand" (polybius-3-shuckburgh, 3.117) "forty-five thousand five hundred foot and two thousand seven hundred horse" (livy-21-22-foster-perseus, 22.49) "forty thousand foot" (livy-22-spillan-edmonds, 22.49) |
| 6 | Hannibal crossed the Alps with elephants (218 BC) | none | n/a | [ATTESTED] | Polybius 3.55 (on the Alpine path, after three days' labour "he got his elephants across"); Polybius 3.46 (the earlier crossing of the Rhone by raft); Livy 21.37 (the descent: "even the elephants could be led down"). | Livy 21.35 (the climb) is a known gap in the Perseus typing, so it is not cited. A reviewer pointed out that 3.46 alone is the river, not the Alps; 3.55 is the Alpine passage. | "after three days' difficult and painful labour he got his elephants across" (polybius-shuckburgh-perseus, 3.55) "The mode of getting the elephants across was as follows" (polybius-shuckburgh-perseus, 3.46) |
| 7 | Hannibal won the Trebia and Lake Trasimene before Cannae | none | n/a | [ATTESTED] | Polybius 3.74 (Trebia: killed by the elephants and cavalry on the bank); 3.84 (Trasimene: caught "between the lake and the cliff"); Livy 22.4 (the ambush where Trasumennus meets the Cortona hills). | Polybius and Livy overlap heavily; independence is the open question. | "where Trasumennus approaches closest to the mountains of Cortona" (livy-21-22-foster-perseus, 22.4.2) "between the lake and the cliff perished" (polybius-shuckburgh-perseus, 3.84) |
| 8 | Hannibal used the wind and dust at Cannae | ability text avoids it; a Cannae briefing line uses it | n/a | [DEBATED] | Plutarch, Fabius 16 (the wind "like a fiery hurricane"); Appian 7.20 and 7.22 (he chose ground "to have the wind at his back"; a "blinding wind" blew dust into the Romans' eyes). Polybius 3.113 to 3.117 does not mention it (searched "wind" and "dust" in his book 3: not there). | Plutarch and Appian may follow a common source; Polybius, the best witness for the battle, is silent. Do not write it as established. | "This wind came down like a fiery hurricane" (plutarch-fabius-perrin, 16) "he should have the wind at his back" (appian-foreign-wars-white-perseus, 7.20) |
| 9 | After Cannae Hannibal did not march on Rome; Maharbal told him he knew how to win but not how to use a victory | none | n/a | [DEBATED] [single-witness: only Livy tells the Maharbal exchange in the texts read] | Livy 22.51 (Maharbal urges an immediate march; "you know how to gain a victory, Hannibal"). | Whether the exchange happened is doubted by modern writers (not read here); Plutarch's Fabius does not tell it. | "you know how to gain a victory, Hannibal" (livy-21-22-foster-perseus, 22.51) |
| 10 | Hannibal was defeated by Scipio at Zama in 202 BC | none | n/a | [ATTESTED] [single-witness: Polybius is the only account of Zama in the corpus] | Polybius 15.15 ("Hannibal, escaping with a few horsemen, did not draw rein until he arrived safely at Adrumetum"; Scipio pursues to the Carthaginian camp); 15.14 (the rout). | Livy 30 and Appian's Punic War are not ingested for this battle, so I cannot give a second witness yet. | "Hannibal, escaping with a few horsemen" (polybius-shuckburgh-perseus, 15.15) "Scipio pushed on in pursuit as far as the Carthaginian camp" (polybius-shuckburgh-perseus, 15.15) "the rout of the enemy" (polybius-shuckburgh-perseus, 15.14) |
| 11 | Hannibal's life: born about 247 BC, died by poison (the year, about 183 BC, is not in the texts read) | era assignment | ancient | [INFERENCE] | Polybius 2.1 and 3.11 (he was "nine years old" when his father left for Iberia: the year of that departure is not in the texts read); Nepos, Hannibal 13 (he took poison). | The birth year is arithmetic from an outside date; the death year is disputed and not stated in the Nepos text read. | "his son Hannibal then nine years old" (polybius-shuckburgh-perseus, 2.1) "he took poison" (nepos-lives-watson, 0) |
| 12 | The era is "ancient" (to AD 500) | `generals.json` era | ancient | [SCENARIO] | The game's era table (docs/design/generals.md section 2.3). | A definition, not a history claim. | |
| 13 | "The jaws close" and the flank and rear bonuses are numbers for the style | `generals.json` ability and passive | flank +10, rear +10 (design doc); 4 in data | [SCENARIO] | none; game design. | No ancient text uses the image of jaws; it is a modern metaphor. | |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Roman dead | Polybius 70,000; Livy 45,500 foot plus 2,700 horse (Foster); Spillan reads 40,000 foot | not stated in the general's card | a range; Polybius is the earlier writer |

## Sources actually read
| Source | Reference | How much read | Reliability note |
|---|---|---|---|
| Polybius, Histories | Shuckburgh 1889 (Gutenberg, book 3; Perseus, all books) | 3.113 to 3.117, 3.46, 3.74, 3.84, 2.1, 3.11, 15.14 | contemporary-ish (2nd century BC); the standard source for Cannae |
| Livy, Ab Urbe Condita | Foster 1929 (Perseus) and Spillan and Edmonds | 21.37, 22.4, 22.46 to 22.51 | writes 150 years after Polybius; may follow him |
| Plutarch, Fabius | Perrin, Loeb 1916 (scan) | chapter 16 | late, a biography; chapter-level only |
| Appian, Hannibalic War | White 1899 (Perseus) | 7.20, 7.22 | late (2nd century AD) |
| Nepos, Hannibal | Watson 1853 (scan, whole work) | the death passage | brief, late republican |

## Review (adversarial pass)
Two independent model reviews were run on 2026-12-12 (MiniMax and NVIDIA Nemotron, via the owner's NVIDIA key). Their valid points (rows 3, 5, 6, 10, 11 and the sign-off note) are applied. They also questioned whether Livy and Polybius count as two witnesses; the tool already warns, and it is an open owner question. A human reviewer is still wanted. The same model family wrote this ledger and would review it, so the tool warns. An independent human or another model family should try to disprove rows 1, 3, 4 and 6.
