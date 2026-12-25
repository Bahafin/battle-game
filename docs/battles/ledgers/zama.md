# Claim ledger: Battle of Zama (zama)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Battle file: **none yet** (`Assets/Game/Resources/Battles/zama.json` does not exist; this is a docs-only proposal, nothing in the game was edited). The "Where in the game" column therefore says "proposed briefing / history / unit / event / script / objective", all defined in the section "Game proposal" at the end. Date of check: 2026-12-23. Checked by: Claude Sonnet 5.5 (single agent, author pass; the adversarial pass at the end was done by the same agent and is **not** independent). Research narrative: `docs/battles/zama-research.md`.

## How the sources relate (read this before counting "two sources")

All texts were read as raw translated text in the local corpus (`python C:/projects/factcheck/fc.py`), not through summaries. No Greek or Latin was checked, and no modern book was read.

| Source (corpus id) | What was read | Lineage |
|---|---|---|
| Polybius, *Histories* 15.3-19 (`polybius-shuckburgh-perseus`, Shuckburgh 1889 via Perseus) | the whole battle account (15.5-16) and the terms (15.17-19) | **P**: the earliest and fullest surviving account (the text contains the "Hannibal as general" assessment at 15.15-16). |
| Livy 30.29-37 (`livy-30-roberts-perseus`, Roberts) | the whole run-up, parley, battle, aftermath | **L**: follows Polybius closely for the battle (same lanes, same elephant panic, same cavalry return, same casualty figures). The corpus marks Livy as possibly derived from Polybius. **P and L count as ONE lineage.** Livy adds a few items found in no other text (Macedonian legion, Bruttians, 132 standards, 11 elephants, Valerius Antias's variant). |
| Appian, *Libyca* (Punic Wars) 8.31-48, 8.49 (`appian-foreign-wars-white-perseus`, White) | the whole Zama section | **A**: differs from P/L on the camps, the order of battle, the elephants' effect, the course of the infantry fight and the casualty figures. Treated as an **independent second lineage**; a common ultimate source cannot be excluded, but the differences are large and the corpus metadata gives no derivation. |
| Nepos, *Hannibal* (`nepos-lives-watson`, Watson 1853, OCR, whole-work locator) | the Zama passage (about ten lines) | **N**: very thin independent voice (parley, "at Zama", flight to Hadrumetum). |

**Not in the corpus:** Cassius Dio via Zonaras, Diodorus book 27 (the corpus Diodorus stops at book 17 on Perseus and 15 on Booth), Plutarch (the *Fabius* in the corpus ends before Zama and Plutarch's *Marcellus* does not reach it), Silius Italicus, Frontinus, Valerius Antias directly, and every modern book. A search of the corpus for "Zama" returns only Polybius 15.5, Livy 30.29.1, Appian 8.36, Nepos, and Gibbon's index. The tool metadata for Livy shows `possibly derives from polybius-histories`. **Consequence:** only Appian is a second lineage for the fighting itself, so most battle-detail rows are either DEBATED (P/L against A) or carry a single-witness marker.

## Sign-off sheet

Counts are recomputed from the Tag column of rows 1-85 (see the count line under the table "Counts"). Rows tagged ATTESTED with a single-witness marker are counted as ATTESTED but listed separately.

| Tag | Count |
|---|---|
| ATTESTED | 42 (of which 17 carry a single-witness marker, so 25 rest on two lineages) |
| DEBATED | 16 |
| INFERENCE | 5 |
| SCENARIO | 18 |
| UNVERIFIED | 4 |

**Five weakest claims:**
1. **Both army sizes (rows 25-27).** No text in the corpus gives Scipio's total except Appian (about 23,000 foot and 1,500 horse, plus Masinissa and Dacamas), and only Appian gives Hannibal's total (about 50,000). Polybius gives just the 12,000 mercenaries and Masinissa's 6,000 foot and about 4,000 horse (Livy repeats Polybius). Every game strength is a scaled scenario value, and the parity between the sides is a design choice, not a historical finding.
2. **The decisive blow (row 49).** "The returning Roman cavalry hit Hannibal's rear and decided it" is Polybius (and Livy, who follows him). Appian tells a different story: Masinissa's arrival, Scipio's personal fight, Hannibal throwing in his Italian reserve and then the Spanish and Celtic troops from a hill. It is the headline of the battle and it is DEBATED, so the game text must say "according to Polybius".
3. **What the elephants did (rows 35-39).** The panic of some elephants back into their own Numidian horse (row 39) is Polybius and Livy only, one lineage (single-witness). Appian says they were wounded by darts and withdrawn, and that those in the centre trampled Roman infantry until Scipio's dismounted horsemen stabbed them. The new `elephants` unit rests on this row.
4. **Where the armies stood and the camps (rows 5-7).** Polybius has Scipio at Naragara and Hannibal on a hill thirty stades off; Livy says four miles; Appian has Hannibal on a hill near Cilla, then marching waterless across a plain. The battle site is not named by Polybius at all, so "Battle of Zama" is a convention, not an attested place name for the field.
5. **The wing assignments (row 31).** Polybius and Livy: Laelius with Italian horse on the Roman left, Masinissa with Numidians on the right. Appian: Numidians on the wings, Italian horse in the rear, Laelius on the right and Octavius on the left. A scenario choice had to be made.

**What was NOT verified (plain words):**
- No second lineage exists in the corpus beyond Appian. Cassius Dio via Zonaras, Diodorus, Plutarch and every modern work (Lazenby, Goldsworthy, Scullard, Daly, Rankov and others) were not read. Every figure attributed to a modern scholar by memory is excluded from the ledger; I name no modern estimate of army size.
- No Greek or Latin was checked; the English translations are Shuckburgh, Roberts and White. Nepos is an OCR scan (whole-work locator), so the quote check there is coarse.
- The calendar date, the season and the exact battlefield are unknown to me from the corpus: no ancient text read here dates the battle or places it on a map. The year 202 BC is modern chronology (row 1).
- Polybius and Appian disagree on how the battle ran, and I could not tell from the corpus which one used which earlier source. "Appian is independent" is a working assumption, stated in the table above.
- The per-formation strengths, morale, positions and the scripted opening in "Game proposal" have no source; they are [SCENARIO].
- The new `elephants` profile is a design proposal for the engine; none of its numbers is historical.

**Recommended wording for the briefing / history text (written to be safe; full proposed text is in "Game proposal"):**
- Say "202 BC" only as "traditionally dated 202 BC", or keep the year and add the caveat to `sources`.
- Say "about eighty elephants" (Polybius: more than eighty; Livy and Appian: eighty).
- Say "according to Polybius" before the cavalry return and before the elephants turning on their own side. Do not state the casualties as fact: "at least 20,000 Carthaginians killed (Polybius, Livy; Appian says 25,000)".
- Do not say "the battle took place at Zama"; say "near Zama" or "the battle traditionally called Zama".
- Do not call the Italy veterans "Bruttians" (Livy only) or add a Macedonian legion (Livy only).

**Owner decision needed:**
1. Whether to accept a rough parity (about 30,000 a side) in the scenario even though Appian has the Romans outnumbered about two to one on his totals (rows 25-27).
2. Whether the engine team agrees with the proposed `elephants` rules (panic from missiles, rampage onto adjacent friendlies, strong charge) and the counter class, before any JSON is written.
3. Which wing assignment to use (row 31: Polybius and Livy, recommended, against Appian).
4. Whether Rome starts as side 0 (the historical winner; the JSON convention in Cannae gives side 0 to the winner) or Carthage as in Cannae's player order.

## Ledger

Quote lines are in the last column (`"quote" (source-id, locator)`); every quote was checked with `fc.py verify-quote`.

| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning | Quote |
|---|---|---|---|---|---|---|---|
| 1 | The battle was fought in 202 BC | proposed `year`, briefing | 202 BC | [INFERENCE] | Livy 30.26.1 names the consuls Servilius and Tiberius Claudius Nero for the year that contains the Zama campaign (30.27-30.35). | The absolute year comes from modern consular chronology; no ancient text read here gives "202 BC". Derived: the narrative of 30.26-30.35 sits inside those consuls' year. Livy 30.36.8's "17 December" is the Numidian fight under Octavius **after** the battle, so it gives only a latest-date bound. | "Tiberius Claudius Nero were the consuls" (livy-30-roberts-perseus, 30.26) |
| 2 | Calendar day and season of the battle | none (the game must not state one) | not stated | [UNVERIFIED] | none found in Polybius 15, Livy 30, Appian 8, Nepos. | A date such as an October day is familiar from modern books, from memory only. The proposal states no day. | |
| 3 | Hannibal marched from the coast (Hadrumetum) to Zama, five days from Carthage, and the armies met in Africa | briefing | near Zama, Africa | [ATTESTED] | Polybius 15.5 (camp near Zama, five days' march from Carthage); Appian 8.36 (a cavalry engagement near Zama) and 8.33 (Hannibal lands at Hadrumetum); Nepos Hannibal (battle with Scipio at Zama). | Livy 30.29.1 repeats Polybius's five-day figure. Appian's Zama is a preliminary cavalry skirmish, not the main battle. | "ZAMA, a town about five days' march to the west of Carthage" (polybius-shuckburgh-perseus, 15.5) |
| 4 | The field was called "Zama" by the ancient authors | briefing wording | "near Zama" | [DEBATED] | Polybius 15.5 puts Hannibal's camp at Zama and Scipio's at Naragara; Polybius 15.9-14 never names the battlefield. Livy 30.29 gives Zama and "Naragarra"; Nepos says "at Zama"; Appian 8.36 mentions Zama only for a skirmish and 8.40 locates the battle by the town of Cilla. | The battle's name is a convention that attaches the name of Hannibal's earlier camp. The game should say "near Zama" or "the battle traditionally called Zama". | "he came to battle with Scipio at Zama" (nepos-lives-watson, 0) |
| 5 | Scipio's camp was at Naragara with water within a javelin's throw | proposed event / map note | Roman camp | [ATTESTED] [single-witness: Livy repeats Polybius 15.5; Appian places the Roman camp elsewhere (row 7)] | Polybius 15.5; Livy 30.29.9. | Not used as a hex feature. | |
| 6 | Hannibal camped on a hill about thirty stades (Polybius) or four miles (Livy) from Scipio, with water far off | proposed event | morale effect (row 78) | [DEBATED] | Polybius 15.6 (hill, thirty stades, water fetched from far); Livy 30.29.10 (rising ground, four miles, water from a distance); Appian 8.40 (Hannibal was caught on a plain without water, dug wells all night). | The distance is the same in the two lineages: 30 stades, about 5.5 km at 185 m, against 4 Roman miles, about 5.9 km (see row 79 for the arithmetic). Appian differs on where Hannibal's camp stood but agrees that water was short. | "cut off in the midst of a plain without water" (appian-foreign-wars-white-perseus, 8.40) |
| 7 | The positions of the camps and the battlefield: Naragara and a hill (Polybius, Livy) against Cilla and Partha (Appian) | not used (flat open map) | no camps on the map | [DEBATED] | Polybius 15.5-6; Livy 30.29.9-10; Appian 8.39-40 (Scipio took Partha and camped near Hannibal; a hill near Cilla; Hannibal cut off in a plain). | Two incompatible itineraries. The proposal uses a featureless plain, which both accounts allow. | |
| 8 | Hannibal's spies were shown round Scipio's camp and sent back | proposed briefing sentence (optional) | spies | [ATTESTED] | Polybius 15.5 (a tribune showed them everything; Hannibal then asked for a parley); Appian 8.39 (three spies shown round the camp and army); Livy 30.29.2-3. | Livy follows Polybius; Appian is an independent version with the same incident. | |
| 9 | Hannibal had been recalled from Italy and Scipio had carried the war to Africa | proposed briefing | background | [ATTESTED] | Livy 30.30.14 (Hannibal's own words in the parley: Scipio crossed to Africa and "dragged" him from Italy); Appian 8.33-35 (Hannibal sails to Africa; Carthage summons him and his army). | Hannibal's speech in Livy is a speech, not a record; the narrative fact is in both. Polybius 15.7 (Hannibal's speech) also has him say he is now in Libya. | |
| 10 | Carthage broke an armistice before the battle (Roman supply ships seized, Roman envoys ill-treated) | proposed briefing (as "Roman view") | background | [ATTESTED] | Polybius 15.4 (the outrage on the Roman envoys); Appian 8.34 (plunder of Scipio's stores, attack on his messengers). | Told from the Roman side in both; the briefing says "after Carthage broke an armistice, in the Roman account". | |
| 11 | Hannibal and Scipio met between the camps and parted without terms | proposed briefing; event | parley | [ATTESTED] | Polybius 15.6-9 (the two speeches; they "parted without coming to any terms"); Livy 30.29.8-31.9 (the parley; "no understanding was arrived at"); Appian 8.39 (Hannibal's offer, Scipio's refusal); Nepos Hannibal (conference, conditions not agreed). | Four accounts; the words of the speeches differ and are not used. | "parted without coming to any terms" (polybius-shuckburgh-perseus, 15.9) |
| 12 | The battle followed the next morning | proposed briefing (as "soon after") | timing | [DEBATED] | Polybius 15.9 (next morning by daybreak both drew out); Livy 30.32.4 (on the morrow); Nepos (a few days after); Appian 8.39-40 (each went back to his camp, then Hannibal moved and was caught in the plain). | The game says "soon after the parley", not "next day". | "next morning by daybreak both generals drew out their forces" (polybius-shuckburgh-perseus, 15.9) |
| 13 | Hannibal had about eighty war elephants, placed in front of his army | proposed briefing, unit `elephants` | about 80 | [ATTESTED] | Polybius 15.11 ("more than eighty", in the van of the whole army); Appian 8.40 (eighty, front line, at intervals); Livy 30.33.4 (eighty, "more than he had ever brought into action before"). | Polybius, Livy and Appian agree on both the number and the front position. Livy follows Polybius; Appian is the independent second. | "elephants, which numbered more than eighty, he placed in the van" (polybius-shuckburgh-perseus, 15.11) |
| 14 | Hannibal's first line behind the elephants: mercenaries (Ligurians, Celts, Balearic slingers, Moorish troops) | proposed units `c_lig`, `c_celt`, `c_balear`, `c_maur` | 4 formations | [ATTESTED] | Polybius 15.11 (Ligurians, Celts, Baliarians, Mauretani); Appian 8.40 (Celts and Ligurians with Moorish and Balearic archers and slingers mixed in); Livy 30.33.5 (Ligurians, Gauls, Balearics, Moors). | The composition agrees across the two lineages. | |
| 15 | The mercenary line was about 12,000 men | proposed strengths (scaled) | 12,000 | [ATTESTED] [single-witness: only Polybius 15.11 gives the number; Livy and Appian give none] | Polybius 15.11. | Appian instead says Hannibal drew up about 50,000 in all (row 26). | "mercenaries, amounting to twelve thousand" (polybius-shuckburgh-perseus, 15.11) |
| 16 | Behind the mercenaries stood the Carthaginians and Libyans (Africans) | proposed units `c_carth`, `c_lib` | second line | [ATTESTED] | Polybius 15.11 ("native Libyans and Carthaginians"); Appian 8.40 ("Carthaginians and Africans"); Livy 30.33.5. | Both lineages agree. Livy adds "a legion of Macedonians" in this line (row 17). | |
| 17 | A legion of Macedonians stood in the second line | not used | none | [ATTESTED] [single-witness: only Livy 30.33.5 has it; Polybius and Appian are silent] | Livy 30.33.5. | Not made a formation. | "a legion of Macedonians" (livy-30-roberts-perseus, 30.33) |
| 18 | Hannibal's veterans from Italy formed a third line, held back in reserve | proposed units `c_vet1`, `c_vet2` | reserve | [ATTESTED] | Polybius 15.11 ("the men whom he had brought from Italy", at the rear, more than a stade behind) and 15.12 (they "remained in their original position"); Appian 8.40 (third line of Italians, "in whom he placed the greatest confidence") and 8.45 (still in reserve and not demoralised); Livy 30.33.6 (Italian troops in reserve). | Three accounts agree on a third, reserve line. | "third line consisted of Italians" (appian-foreign-wars-white-perseus, 8.40) |
| 19 | The reserve stood somewhat more than a stade behind the second line | proposed deployment (a two-hex gap) | gap | [ATTESTED] [single-witness: Polybius 15.11 only; Livy says "a short distance", Appian gives no distance] | Polybius 15.11; Livy 30.33.6. | A stade is roughly 185 m; the hex gap is [SCENARIO]. | |
| 20 | What the reserve was: Hannibal's seasoned army of Italy (Polybius), men he trusted most (Appian), or mostly Bruttians he doubted (Livy) | proposed wording ("veterans from Italy") | description | [DEBATED] | Polybius 15.11 (his "army of Italy", 17 years together) and 15.16 (the most warlike and steady part, kept back); Appian 8.40 (the Italians he trusted most, who feared defeat); Livy 30.33.6 and 30.35.9 (mainly Bruttians, he doubted whether they would prove friends or foes, so put them last). | The game says "the troops he had brought from Italy" and does not say who they were or how he regarded them. | |
| 21 | The Italy army had served Hannibal for sixteen or seventeen years | not used | n/a | [DEBATED] | Polybius 15.11 (seventeen years, in his speech); Livy 30.32.6 and 30.30.14 (sixteen years). | Not used in the proposed text. | |
| 22 | Hannibal's cavalry stood on the wings: Numidians on his left, Carthaginian horse on his right | proposed units `c_numid`, `c_cart_cav` | wings | [ATTESTED] | Polybius 15.11 (Numidian allies on the left wing, Carthaginian horse on the right); Appian 8.40 (cavalry on the wings) and 8.44 (Laelius's wing routs the opposing Numidians, who therefore stood opposite the Roman right, i.e. Hannibal's left); Livy 30.33.7. | Appian does not name the wings in 8.40 but 8.44 fits Polybius. | |
| 23 | Hannibal was weak in cavalry, so he called in a Numidian chief with 2,000 horse (Polybius), or took 1,000 horse from another chief and Syphax's son (Appian) | proposed briefing sentence ("Hannibal is short of horse") | n/a | [DEBATED] | Polybius 15.3 (too weak in cavalry; sends to Tychaeus, who joins with 2,000 horse); Appian 8.33 (Mesotulus brings 1,000 horse; Verminia, a son of Syphax, also joins; he kills 4,000 suspect Numidian deserters). | Two incompatible lists of reinforcements. Both agree he gathered Numidian horse in Africa. The claim "Scipio had the stronger cavalry" is row 24. | |
| 24 | Scipio was stronger in cavalry than Hannibal | proposed briefing sentence | comparative | [ATTESTED] [single-witness: Polybius 15.3 ("too weak in cavalry") and the fact that Masinissa brought about 4,000 horse (15.5); Livy follows Polybius; Appian gives no comparison and 8.41 has Hannibal with a central horse reserve of 4,000 against Scipio's 2,000] | Polybius 15.3, 15.5; Livy 30.29.4. | Appian's central reserve (4,000 against 2,000) points the other way, so the sentence in the game should read "Hannibal is short of horse (Polybius)". | |
| 25 | Masinissa joined Scipio just before the battle with about 6,000 foot and about 4,000 horse | proposed units (Numidian horse and foot) | 6,000 / 4,000 | [ATTESTED] [single-witness: Livy 30.29.4 repeats Polybius 15.5; Appian 8.41 has "a large number" of Numidian horse and a second prince, Dacamas, with 1,600 horse, and gives no foot] | Polybius 15.5; Livy 30.29.4; Appian 8.41. | The number is from one lineage. Appian's Dacamas is an unconfirmed second ally. | "Massanissa arrived with six thousand infantry and about four thousand cavalry" (polybius-shuckburgh-perseus, 15.5) |
| 26 | Scipio had about 23,000 foot and 1,500 horse of his own | proposed strengths (scaled) | 23,000 / 1,500 | [ATTESTED] [single-witness: only Appian 8.41 gives a figure; Polybius and Livy give no total for Scipio] | Appian 8.41. | No second source for any Roman total. | "Scipio had about 23,000 foot and 1500 Italian and Roman horse" (appian-foreign-wars-white-perseus, 8.41) |
| 27 | Hannibal drew up about 50,000 men and eighty elephants | proposed strengths (scaled) | 50,000 | [ATTESTED] [single-witness: only Appian 8.40 gives a total; Polybius gives just the 12,000 mercenaries] | Appian 8.40. | If Polybius's 12,000 is a quarter of the infantry, the total would be much larger than Scipio's; that arithmetic is [INFERENCE] and is not used. | "about 50,000 men and eighty elephants" (appian-foreign-wars-white-perseus, 8.40) |
| 28 | Scipio drew up his men in three lines (hastati, principes, triarii) | proposed units | three lines | [ATTESTED] | Polybius 15.9 (hastati first, then principes, then triarii); Appian 8.41 (three lines, "like those of Hannibal", of cohorts); Livy 30.33.1. | Polybius and Livy name the three classes; Appian says "cohorts" and does not name classes. | |
| 29 | The Roman lines were opened into lanes so the elephants could pass through | proposed deployment; `elephants` design | lanes | [ATTESTED] | Polybius 15.9 (the principes stood directly behind the hastati rather than covering the gaps, "because the enemy was so strong in elephants"); Livy 30.33.1 (large intervals "for the enemy elephants to be driven through"); Appian 8.41 (cohorts in straight lines with open spaces). | Appian speaks of spaces for cavalry to pass, not elephants, but the same layout. | "because the enemy was so strong in elephants" (polybius-shuckburgh-perseus, 15.9) |
| 30 | Roman light troops stood in the gaps ahead of the line and were to give way before the elephants | proposed units `r_vel1`, `r_vel2` | skirmishers | [ATTESTED] | Polybius 15.9 (velites in the intervals: retire through the lanes or step aside if entangled); Livy 30.33.3 (velites at the head of the lanes: retire or run to the sides and let the beasts pass); Appian 8.41 (men with iron-shod stakes in front of each cohort told to turn aside and hurl javelins and hamstring). | Appian's stake-men are a different arrangement with the same idea: do not stand against the charge. | |
| 31 | Laelius with the Italian horse on the Roman left, Masinissa with the Numidians on the right | proposed units `r_laelius`, `r_masin` | left / right | [DEBATED] | Polybius 15.9 and Livy 30.33.2 (Laelius left with the Italian cavalry, Masinissa right with the Numidians); Appian 8.41 (Numidians on both wings, Italian horse in the rear, Laelius commanding the right and Octavius the left). | The game uses Polybius's version (Livy agrees, being a copy). The Appian layout would put no Italian horse on the wings. | |
| 32 | Hannibal's veterans, in the original reserve position, took no part in the first advance | proposed script | hold | [ATTESTED] | Polybius 15.12 (the army of Italy stayed where it was while the others advanced); Appian 8.44-45 (Hannibal brings the second line to help the Celts and Ligurians, and uses the Italians only after the line breaks). | Both accounts keep the Italians back at first. | "which remained in its original position" (polybius-shuckburgh-perseus, 15.12) |
| 33 | The two Numidian cavalry bodies skirmished before the main action | proposed script (cavalry in contact turn 1) | skirmish | [ATTESTED] [single-witness: Polybius 15.12 only; Appian 8.36 describes an earlier, separate cavalry engagement near Zama] | Polybius 15.12. | | |
| 34 | Hannibal opened the battle with the elephants, with trumpets on both sides | proposed event turn 1 | trumpets | [ATTESTED] | Polybius 15.12 (the order to the elephant drivers to charge; horns and trumpets); Appian 8.43 (Hannibal's trumpet, Scipio's reply; the elephants, urged with goads, begin the fight); Livy 30.33 (it is the Roman horns and trumpets that unsettle them). | Who sounded first differs (Livy: the Romans) but the elephants open the fight in all three. | |
| 35 | The elephants were frightened by the noise and by missiles | `elephants` design | panic trigger | [ATTESTED] | Polybius 15.12 (horns and trumpets "all round them" and darts); Appian 8.43 (wounded by Numidian darts and put to flight); Livy 30.33. | The causes differ (noise in Polybius and Livy, darts in Appian) but not the effect: panic. | |
| 36 | Some elephants turned back and ran into their own Numidian cavalry on Hannibal's left | `elephants` design (rampage onto friends); proposed script | rampage | [ATTESTED] [single-witness: Livy 30.33 repeats Polybius 15.12; Appian 8.43 has them withdrawn by their drivers, not charging their own side] | Polybius 15.12 (some "rushed back upon the Numidian contingents"); Livy 30.33 ("turned upon the Moors and Numidians behind them"). | The unit's trample-your-own-side rule rests on this row. | "turned upon the Moors and Numidians behind them" (livy-30-roberts-perseus, 30.33) |
| 37 | That disorder let Masinissa strip Hannibal's left wing of its cavalry | proposed script (Roman cavalry advance) | cavalry duel | [ATTESTED] | Polybius 15.12 (Massanissa deprives the left wing of its cavalry support); Livy 30.33; Appian 8.44 (the Roman wing, under Laelius, routs the opposing Numidians, whose line Hannibal then restores). | Appian has the Numidians routed but then rallied by Hannibal in person. | |
| 38 | The other elephants charged the velites in the lanes and hurt them, while taking heavy losses themselves | `elephants` design | charge | [ATTESTED] [single-witness: Polybius 15.12 and Livy 30.33 are one lineage; Appian 8.43 has the centre elephants trampling Roman infantry] | Polybius 15.12; Livy 30.33. | See row 40 for the dispute. | |
| 39 | Elephants that entered the lanes passed through the Roman line harmlessly | `elephants` design | lane behaviour | [DEBATED] | Polybius 15.12 (the Romans "letting them pass harmlessly", as ordered; others ran to the right under darts from the cavalry); Livy 30.33 (the velites sprang aside, javelins from both sides, the elephants driven out on to their own side); Appian 8.43 (the centre elephants trampled the infantry, who could not avoid them in heavy armour, until Scipio's horsemen dismounted and stabbed them). | Polybius and Livy against Appian. | |
| 40 | Elephants driven out of the Roman line put the Carthaginian cavalry on Hannibal's right wing to flight | proposed script | right-wing cavalry | [ATTESTED] [single-witness: only Livy 30.33; Polybius has them run to the right and out of the field, Appian is silent] | Livy 30.33. | Not used as a scripted effect. | |
| 41 | Rome's cavalry then forced Hannibal's cavalry into headlong flight and pursued | proposed script | pursuit | [ATTESTED] | Polybius 15.12 (Laelius forces the Carthaginian cavalry to flee, with Massanissa, a vigorous pursuit); Livy 30.33.16 and 30.35.1; Appian 8.44 (the Roman right puts the Numidians to flight, but Hannibal restores their line). | In Appian the cavalry is not driven from the field for good. | |
| 42 | The heavy infantry advanced and closed with the mercenaries, who at first had the better of the clash (Polybius) | proposed script | first clash | [DEBATED] | Polybius 15.13 (the mercenaries' dexterity wounds many Romans at first, then the Romans' steadiness tells); Livy 30.34.1-3 (the Romans push the enemy back from the first charge); Appian 8.44 (the Celts and Ligurians hold a "doubtful battle" against the Roman left). | The sources agree that the front line eventually gave way. | |
| 43 | The mercenaries broke and fought the Carthaginians behind them, who refused to let them in | proposed script (event) | rout into own line | [DEBATED] | Polybius 15.13 (the mercenaries kill men of the second line who would not support them; many die in the mutual slaughter) and Livy 30.34.5-8; Appian 8.44 (Hannibal rallies his left and brings the second line of Carthaginians and Africans up to help the Celts and Ligurians). | A fight between the first two Carthaginian lines is Polybius and Livy only; Appian has the second line advance to help. | |
| 44 | Corpses and blood hindered the Roman advance; Scipio halted the pursuit and re-formed his line | proposed script | reform | [ATTESTED] | Polybius 15.14 (the field covered with blood and corpses, the hastati recalled by bugle, principes and triarii brought up on the wings); Appian 8.47 (Scipio recalls the Romans from a disorderly pursuit and forms a stronger line); Livy 30.34.9-11. | Appian's re-forming comes later in the fight (after Hannibal's last counter-stroke) but the act is the same. | |
| 45 | The second phase of the infantry fight was long and indecisive | proposed script (turns 5-8) | stalemate | [ATTESTED] | Polybius 15.14 ("for a long time undecided"); Appian 8.44-45 (the battle was "long and undecided"). | Both lineages. | |
| 46 | At that stage Hannibal's second line and veterans were roughly equal in numbers, spirit and arms to the Romans | proposed script | parity | [ATTESTED] [single-witness: Polybius 15.14; Livy 30.34.12 repeats it; Appian gives no comparison] | Polybius 15.14; Livy 30.34.12. | | |
| 47 | Hannibal tried to throw in a last reserve of Italians, Spanish and Celts | not used | Appian only | [ATTESTED] [single-witness: Appian 8.45-47 only; Polybius and Livy have the veterans fighting in the line] | Appian 8.45-47. | Appian has a duel between Hannibal and Scipio (8.45) and between Hannibal and Masinissa (8.46); not used. | |
| 48 | Hannibal rode against Scipio and Masinissa in single combat | not used (flavour only) | none | [ATTESTED] [single-witness: only Appian 8.45-46 has the duels] | Appian 8.45-46. | | |
| 49 | The Roman and Numidian cavalry came back from the pursuit and charged Hannibal's rear | proposed script / arrival turn | rear charge | [DEBATED] | Polybius 15.14 (Masinissa's and Laelius's divisions return "in the very nick of time" and charge Hannibal's rear; most of his men are cut down in their ranks); Livy 30.35.1-2 (attack the enemy in the rear, "this at last decided the action"); Appian 8.45-47 (Masinissa arrives; Scipio and the infantry rout the Carthaginians; Hannibal flees and is pursued by Masinissa). | Polybius and Livy against Appian. The game text must say "according to Polybius". | "arrived providentially in the very nick of time" (polybius-shuckburgh-perseus, 15.14) |
| 50 | The terrain was flat enough for the cavalry to run men down | proposed map | open plain | [ATTESTED] | Polybius 15.14 (the horsemen "close at their heels and the ground was quite level"); Appian 8.40 (Hannibal "cut off in the midst of a plain"). | | "the ground was quite level" (polybius-shuckburgh-perseus, 15.14) |
| 51 | Hannibal escaped with a few horsemen to Hadrumetum | proposed history | escape | [ATTESTED] | Polybius 15.15 (flees with a few horsemen to Adrumetum); Appian 8.47 (twenty horsemen, a flight of two nights and days to Hadrumetum, 3,000 stades); Livy 30.35.3; Nepos (retreat to Adrumetum in two days and two nights). | Appian's 3,000 stades and Nepos's three hundred miles are two figures for the same ride and not used. | |
| 52 | Roman casualties: over 1,500 (Polybius, Livy); 2,500, with Masinissa's losses higher (Appian) | proposed history, `historical.note` | 1,500 to 2,500 | [DEBATED] | Polybius 15.14 ("over fifteen hundred"); Livy 30.35.3 (1,500); Appian 8.48 (2,500 Romans, Masinissa "rather more"). | | "over fifteen hundred, on the Carthaginian over twenty thousand" (polybius-shuckburgh-perseus, 15.14) |
| 53 | Carthaginian dead: over 20,000 (Polybius, Livy) or 25,000 (Appian) | proposed history | at least 20,000 | [ATTESTED] | Polybius 15.14 (over 20,000); Appian 8.48 (25,000); Livy 30.35.2 (above 20,000). | "At least 20,000 killed" is attested in both lineages; the exact figure is DEBATED (row 54). | "Above 20,000 of the Carthaginians and their allies perished" (livy-30-roberts-perseus, 30.35) |
| 54 | Carthaginian prisoners: almost as many as the dead (Polybius, Livy) or 8,500 (Appian) | proposed history | n/a | [DEBATED] | Polybius 15.14 ("almost as numerous"); Livy 30.35.2 (almost as many); Appian 8.48 (8,500). | | "25,000 killed, and 8500 taken prisoners" (appian-foreign-wars-white-perseus, 8.48) |
| 55 | Livy: 132 standards and eleven elephants were taken | not used | n/a | [ATTESTED] [single-witness: Livy 30.35.3 only] | Livy 30.35.3. | | |
| 56 | Valerius Antias had Hannibal beaten in an earlier "first battle" with 12,000 killed and 1,700 prisoners, then talks | not used | n/a | [DEBATED] | Livy 30.29.7 (Valerius Antias's version); Polybius 15.5-9 and Appian 8.39 give no such battle. | A variant tradition recorded and not endorsed by Livy. | "he was defeated by Scipio in the first battle" (livy-30-roberts-perseus, 30.29) |
| 57 | Scipio's victory ended the war: Carthage accepted terms soon after | proposed history | war ended | [ATTESTED] | Polybius 15.15-19 (Scipio's terms and Carthage's acceptance); Appian 8.49-54 (ambassadors, Scipio's terms); Livy 30.36-37. | The terms themselves are not in the game text. | |
| 58 | Roman cavalry beat Hannibal's cavalry, so the infantry were attacked from behind | proposed history | same as row 49 | [DEBATED] | See row 49. | Kept for the history sentence; it is the same dispute. | |
| 59 | The battle decided the war and Rome's mastery of the Mediterranean | proposed briefing sentence (as "decided the war") | outcome | [ATTESTED] | Polybius 15.15 (a battle on which everything depended); Livy 30.35.11 (Hannibal told the senate he had lost the war); Appian 8.49 (Carthage then sues for peace). | "Rome's mastery of the Mediterranean" is hindsight and is not in the text; the proposal says "decided the war". | |
| 60 | Hannibal was a veteran of Italy who had fought Rome for many years; Scipio was young | proposed briefing sentence (optional) | background | [ATTESTED] [single-witness: both are speeches of one tradition; Livy follows Polybius] | Polybius 15.7 (Hannibal calls Scipio a young man); Livy 30.30.10 (his youth and unbroken success). Livy follows Polybius in the speech. | Dropped from the proposed text. | |
| 61 | The two forces were of comparable size | proposed briefing wording (not stated) | n/a | [SCENARIO] | none | The proposed text does not say it; the game makes the sides roughly even (row 66) for balance, which is not a historical finding. | |
| 62 | Tags for the new elephants unit are history-based | `elephants` profile | profile | [SCENARIO] | Polybius 15.12 and Livy 30.33 (row 36). | The numbers of the profile are design, not history. | |
| 63 | The Roman player is side 0 (the historical winner) | proposed `sides` order | Rome first | [SCENARIO] | none | The existing battles list the historical winner first and give it `historicallyWon`. | |
| 64 | `homeEdge` and orientation: Rome south, Carthage north | proposed map | south / north | [SCENARIO] | none | No ancient text gives a compass direction for either army. | |
| 65 | Map: 13 columns by 11 rows of open ground, no features | proposed `map` | all open (`.`) | [SCENARIO] | Row 50 (flat plain). | The flat plain is attested, the grid size is the Cannae format. | |
| 66 | Formation counts: Rome 12, Carthage 13, strengths roughly 30,000 a side | proposed `units` | 12 vs 13 | [SCENARIO] | Rows 13-16, 18, 25-28 for what the sides contained. | See section "Game proposal". The total is not a historical result. | |
| 67 | Elephant formation strength: three formations of 1,500 | proposed `units` | 3 x 1,500 | [SCENARIO] | Row 13 (80 elephants). | Eighty animals into three formations is 27 each; the strength value is meant to read as "men and beasts" like other units. | |
| 68 | Elephant stats and counter class | `elephants` profile | see proposal | [SCENARIO] | Row 62. | | |
| 69 | Elephant panic and rampage rule values | `elephants` profile | see proposal | [SCENARIO] | Rows 35-36 for the idea. | | |
| 70 | Scripted opening: east elephants bolt; two elephant formations charge the lanes; the veterans hold until turn 5; cavalry return in turn 6 | proposed `aiScript`, `events` | script | [SCENARIO] | Rows 32, 34-37, 49 for the sequence. | | |
| 71 | Returning cavalry arrive as a reinforcement behind the Carthaginian line on turn 6 | proposed unit `arrives` | turn 6 | [SCENARIO] | Row 49. | A mechanism, not a historical turn number. | |
| 72 | Morale and quality values per formation | proposed `units` | see proposal | [SCENARIO] | none | | |
| 73 | `maxTurns` 12, `breakThreshold` 700 | proposed header | 12 / 700 | [SCENARIO] | none | Same as Cannae. | |
| 74 | Objectives: Rome breaks Hannibal's army; Carthage survives and breaks half of Rome's | proposed `objectives` | see proposal | [SCENARIO] | Row 59 (decided the war). | | |
| 75 | `historical` permille values and notes | proposed `historical` | see proposal | [SCENARIO] | Rows 52-54. | Rome: 70 per thousand lost. Carthage: 750. The arithmetic is in row 82. | |
| 76 | Difficulty tags: Rome Normal, Carthage Hard | proposed `difficultyTag` | tags | [SCENARIO] | none | | |
| 77 | Weights and flair targets copied from Cannae | proposed `weights` | copy | [SCENARIO] | none | | |
| 78 | Event turn 1: Hannibal's camp had little water; morale -5 for Carthage | proposed event | -5 | [SCENARIO] | Row 6. | The fact (water short) is attested, the effect is design. | |
| 79 | 30 stades is about 5.5 km, four Roman miles about 5.9 km | notes only | n/a | [INFERENCE] | Polybius 15.6 (thirty stades); Livy 30.29.10 (four miles). | 30 x 185 m = 5,550 m; 4 x 1,480 m = 5,920 m. The agreement within about 7 percent suggests the two texts describe the same distance. The stade and mile lengths are modern conventions, not in the text. | |
| 80 | One game formation of elephants stands for about 27 animals | `elephants` strength | 27 | [INFERENCE] | Row 13 (80 or a few more). | 80 / 3 = 26.7. | |
| 81 | Scipio's total on Appian's figures: 23,000 + 1,500 + Masinissa's horse | not used | about 29,000 to 33,000 | [INFERENCE] | Rows 25-26. | 23,000 + 1,500 = 24,500; plus Masinissa's 4,000 horse (Polybius) = 28,500; plus 6,000 foot = 34,500. Two lineages mixed; not a historical total. | |
| 82 | Loss permille: Rome 70, Carthage 750 | `historical` | see proposal | [INFERENCE] | Rows 26, 27, 52-54. | Rome: 1,500 to 2,500 of about 24,500 to 34,500 is 4 to 10 percent; 70 chosen. Carthage: (20,000 dead + 20,000 prisoners) / 50,000 is 800; (25,000 + 8,500) / 50,000 is 670; 750 chosen. | |
| 83 | No ancient text read gives a full Roman order of battle | n/a | n/a | [UNVERIFIED] | none found in Polybius, Livy or Nepos; the only figure is Appian's. | See row 26. | |
| 84 | Modern estimates of both armies and modern identification of the field | none | none | [UNVERIFIED] | none read. | No modern book was read; no modern figure appears in the game proposal. | |
| 85 | Silius Italicus and Frontinus tell the battle or parts of it | none | none | [UNVERIFIED] | not in the corpus; recalled from memory only. | Not used. | |

## Counts

The sign-off figures come from counting the first tag in each of rows 1-85 (a script over the table): ATTESTED 42, DEBATED 16, INFERENCE 5, SCENARIO 18, UNVERIFIED 4. Rows with a single-witness marker: 5, 15, 17, 19, 24, 25, 26, 27, 33, 36, 38, 40, 46, 47, 48, 55, 60 (17; the tool lists 16 because row 25 also cites Appian for a related point).

## Reconciliation of numbers

| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Elephants | P over 80; L 80; A 80 | 3 formations (about 27 each, 80 total) | Three agree. |
| Hannibal's mercenaries | P 12,000 only | 4 formations, 8,400 men (scaled) | One lineage. |
| Hannibal's total | A about 50,000 only | about 29,700 men (scaled) | Scale and balance. |
| Scipio's total | A about 23,000 foot + 1,500 horse | about 30,400 (scaled) | One lineage; scenario parity. |
| Masinissa | P/L 6,000 foot + about 4,000 horse; A "large number" + Dacamas 1,600 | 3,600 horse + 2,200 foot | One lineage; scaled. |
| Roman dead | P/L 1,500; A 2,500 (Masinissa more) | permille 70 | Range. |
| Carthaginian dead | P/L over 20,000; A 25,000 | permille 750 with prisoners | Range. |
| Carthaginian prisoners | P/L almost 20,000; A 8,500 | included in permille | Range. |

## Game proposal

**This section is design, not history. No JSON or code exists yet. Every item marked [SCENARIO] is a choice, and every item marked with a row number is attested or derived there.** The proposal needs one engine change before it can ship: a new unit profile `elephants` (below). Until then the battle cannot be built.

### Sides and headline

- **Side 0: Rome, Scipio.** `historicallyWon: true`, `difficultyTag: "Normal"`, `homeEdge: "south"` [SCENARIO, rows 63, 64, 76].
- **Side 1: Carthage, Hannibal.** `general: "hannibal"` (the Hannibal profile already exists), `historicallyWon: false`, `difficultyTag: "Hard"`, `homeEdge: "north"`, `aiDamagePercent: 100` [SCENARIO].
- **Name:** "Battle of Zama" with `year` "202 BC" (rows 1, 4). `era: "ancient"`, `maxTurns: 12`, `breakThreshold: 700`, `historicalWinner: 0` [SCENARIO, rows 73].

### Map

13 columns by 11 rows, all open ground (`.`), no hills, no river [SCENARIO, row 65; flat terrain attested at row 50]. Rome deploys in rows 6-10 on the south edge and Carthage in rows 0-4 on the north edge. The two armies start with two empty rows between the elephants and the Roman velites. Deployment boxes copy Cannae: Rome `minRow 6, maxRow 10`; Carthage `minRow 0, maxRow 4`.

### Formations

All positions and strengths are [SCENARIO] (rows 66, 72). Strengths are men (and animals plus crews for elephants) after scaling to about 30,000 a side. Column and row are `[col, row]`; Rome faces north (`N`), Carthage faces south (`S`). The Roman lanes (empty hexes at columns 5 and 7 in rows 7-9) are deliberate (row 29).

**Rome (12 formations, about 30,400):**

| id | Name | Profile | At | Strength | Morale | Grounding |
|---|---|---|---|---|---|---|
| `r_vel1` | Velites (west lane) | ranged | [5, 7] | 1,800 | 70 | row 30 |
| `r_vel2` | Velites (east lane) | ranged | [7, 7] | 1,800 | 70 | row 30 |
| `r_has1` | Hastati | heavy | [4, 7] | 3,000 | 80 | row 28 |
| `r_has2` | Hastati | heavy | [6, 7] | 3,000 | 80 | row 28 |
| `r_has3` | Hastati | heavy | [8, 7] | 3,000 | 80 | row 28 |
| `r_prin1` | Principes | heavy | [4, 8] | 2,600 | 85 | row 28 |
| `r_prin2` | Principes | heavy | [6, 8] | 2,600 | 85 | row 28 |
| `r_prin3` | Principes | heavy | [8, 8] | 2,600 | 85 | row 28 |
| `r_triar` | Triarii | heavy | [6, 9] | 2,000 | 90 | row 28 |
| `r_laelius` | Laelius, Italian cavalry | cavalry | [1, 7] | 2,200 | 80 | row 31 |
| `r_masin` | Masinissa, Numidian cavalry | cavalry | [11, 7] | 3,600 | 80 | rows 25, 31 |
| `r_numfoot` | Numidian foot | infantry | [10, 8] | 2,200 | 70 | row 25 |

**Carthage (13 formations, about 29,700):**

| id | Name | Profile | At | Strength | Morale | Grounding |
|---|---|---|---|---|---|---|
| `c_ele_w` | Elephants (west) | **elephants** | [4, 4] | 1,500 | 70 | rows 13, 36 |
| `c_ele_c` | Elephants (centre) | **elephants** | [6, 4] | 1,500 | 70 | rows 13, 36 |
| `c_ele_e` | Elephants (east) | **elephants** | [8, 4] | 1,500 | 70 | rows 13, 36 |
| `c_lig` | Ligurians | infantry | [3, 3] | 2,600 | 70 | row 14 |
| `c_celt` | Celts and Gauls | infantry | [5, 3] | 2,600 | 70 | row 14 |
| `c_balear` | Balearic slingers | ranged | [7, 3] | 1,600 | 65 | row 14 |
| `c_maur` | Moorish javelin troops | ranged | [9, 3] | 1,600 | 65 | row 14 |
| `c_carth` | Carthaginian citizen troops | infantry | [4, 2] | 3,200 | 60 | row 16 |
| `c_lib` | Libyan infantry | heavy | [8, 2] | 3,200 | 75 | row 16 |
| `c_vet1` | Hannibal's veterans | heavy | [5, 0] | 2,800 | 90 | row 18 |
| `c_vet2` | Hannibal's veterans | heavy | [7, 0] | 2,800 | 90 | row 18 |
| `c_numid` | Numidian cavalry (Hannibal's left, east) | cavalry | [11, 3] | 2,800 | 75 | row 22 |
| `c_cart_cav` | Carthaginian cavalry (Hannibal's right, west) | cavalry | [1, 3] | 2,000 | 75 | row 22 |

The veterans start with `lockedUntil 5` (they hold and take no orders before turn 5; rows 32, 70). The mercenary line is about 8,400 men; Polybius's 12,000 (row 15) is scaled by about 0.7. Parity at about 30,000 each is a balance choice and does not claim the armies were equal (rows 26, 27, 61). The Livy-only Macedonian legion and the "Bruttian" label are not used (rows 17, 20).

### New unit type: `elephants` (intended behaviour, for the engine session)

All values are [SCENARIO]; the behaviour is grounded on Polybius 15.12 and Livy 30.33 (rows 35, 36, 38, 39) and on Appian 8.43 (row 39).

- **Class.** Heavy, mounted-style shock troops, but not Spear (a frontal charge into it gets the charge bonus). Suggested counter class for the matrix: attacks as Cavalry class, defends as Heavy class. The engine session is free to choose another mapping.
- **Stats (starting values):** MovePoints 5, Attack 15, Defense 9, Range 1, ChargeBonus 100 (the strongest in the game: cavalry is 60), Initiative 0.
- **Strong charge.** A charge of two or more hexes into infantry or cavalry gets the large bonus. Against units in a lane (see below) the bonus is reduced.
- **Panic from missiles.** Any Range 2 or higher attack on elephants costs them double morale. Below a morale of 40 they are Panicked.
- **Panic from noise.** A scripted trumpet event (turn 1) can cost the named elephant formations morale (row 36).
- **Rampage.** A Panicked elephant formation routs. Its rout move runs straight away from the nearest enemy, but every friendly formation in the hexes it crosses takes damage equal to about 10 percent of the elephants' strength and a morale loss of 10, and the elephants do not stop. This is the "trample its own side" rule (Polybius 15.12, Livy 30.33).
- **Lanes.** An elephant formation that moves through an empty lane between two enemy formations does no damage to them; it takes missile fire from both sides (Polybius 15.12 "letting them pass harmlessly", Livy 30.33). If the lane is blocked it fights instead (row 39's Appian version).
- **Tough but not immune.** Strength 1,500 with Defense 9 means they can be worn down by velites and cavalry; heavy infantry hits them hard.
- **Not repairable.** A routed elephant formation leaves the field.

### Terrain

All open [SCENARIO, row 65]. Polybius 15.14 and Appian 8.40 both describe level ground, so the open plain is the only attested terrain. No camps, rivers or hills are placed.

### Scripted opening (Carthage AI; Rome's script runs only when Rome is AI)

All [SCENARIO] (rows 70, 71); sequence from rows 32-37, 49. Orders use the existing `hold`, `move`, `charge`, `withdraw` words.

1. **Turn 1:** `c_ele_c` and `c_ele_w` `charge` toward the nearest velites (row 38). `c_ele_e` `move` to [10, 3] next to `c_numid`, to represent the elephants that turned back on the Numidians (row 36). Event: "Roman horns and trumpets sound; the elephants on Hannibal's left lose their heads" with a morale change of -15 for `c_ele_e` and -5 for `c_numid` (row 70).
2. **Turns 1 to 4:** `c_vet1` and `c_vet2` `hold` (rows 18, 32). `r_masin` and `r_laelius` `charge` the enemy cavalry on their wing (rows 37, 41); `c_numid` and `c_cart_cav` `withdraw` from turn 3.
3. **Turn 5:** the veterans are released. The lines of the two armies meet in the middle.
4. **Turn 6:** the cavalry return. Rather than script a pursuit and a return, the proposal gives each Roman cavalry unit a **second formation** that `arrives` on turn 6 at a hex behind the Carthaginian line: `r_masin_ret` at [8, 1] and `r_laelius_ret` at [4, 1], each with half the starting strength, so the original pair stays at the front and the returned pair strikes the rear (rows 49, 71). Event: "Laelius and Masinissa return from the pursuit" (flagged in the text as Polybius's version). If the engine session prefers, the original pair may instead be told to `move` to those hexes.
5. **Event turn 1 (Carthage):** "Hannibal's men have little water near their camp" with -5 morale for Carthage (rows 6, 78). Not shown as a fact in the briefing.

### Objectives (both [SCENARIO], row 74)

- **Rome:** `breakEnemy` target 700, "Break Hannibal's army".
- **Carthage:** `survive` 10 turns "Keep the army in the field"; and `breakEnemy` target 500, "Break Scipio's army".
- Weights and flair targets: Rome takes the values Cannae gives its winner (Carthage there), Carthage those Cannae gives its loser (Rome there) [SCENARIO, row 77].
- `historical` (Rome): `lossPermille 70, objectivePermille 1000, completedTurn 9, savedPermille 930, turnsSurvived 12, flairPoints 20`, note: "Polybius and Livy give over 1,500 Romans killed, Appian 2,500." (Carthage): `lossPermille 750, objectivePermille 100, completedTurn 0, savedPermille 250, turnsSurvived 9, flairPoints 0`, note: "At least 20,000 killed and a similar number captured (Polybius, Livy); Appian has 25,000 killed and 8,500 captured." [SCENARIO, row 75; arithmetic row 82]

### Proposed player-facing text (neutral, factual; each sentence has a row)

**Briefing (proposed):**
"Near Zama in North Africa, 202 BC (traditional date). Scipio has carried the war to Africa and Hannibal has been recalled from Italy. After Carthage broke an armistice, the two commanders met between their camps and parted without terms. Hannibal fields about eighty war elephants in front of his army, mercenaries and Carthaginian and Libyan troops behind them, and the troops he brought from Italy held back in reserve. Scipio has opened lanes through his lines for the elephants and screens them with light troops. Hannibal is short of horse; Scipio has Masinissa's Numidian cavalry. The result will decide the war."

Rows: Zama and year (1, 3, 4); Scipio and Hannibal background (9); armistice (10, said as Roman account); parley (11); elephants (13); first line, second line, reserve (14, 16, 18); lanes and light troops (29, 30); cavalry (23, 24, 25); decided the war (59).

**historySummary (proposed):**
"Hannibal opened with his elephants. According to Polybius, the noise of the Roman horns and trumpets drove some of them back into their own Numidian horse, which let Masinissa strip Hannibal's left wing of its cavalry; the others charged the light troops in the lanes between the Roman lines, were showered with missiles and ran, or were let through the lanes harmlessly. Appian instead has Roman infantry trampled until Scipio's horsemen stabbed the beasts. The Roman and allied cavalry drove Hannibal's horse off the field. Polybius and Livy then have the mercenaries break and fall back on the Carthaginian second line, and a long, even fight between the main lines followed. According to Polybius, it was decided when Laelius and Masinissa returned from the pursuit and struck Hannibal's rear; Appian tells it differently. Polybius and Livy give over 20,000 Carthaginians killed and nearly as many captured, against about 1,500 Romans killed (Appian: 25,000 killed, 8,500 captured, 2,500 Romans). Carthage accepted Roman terms."

Rows: elephants (35-39); Masinissa (37); cavalry pursuit (41); mercenaries (42, 43); long fight (45); rear charge (49); casualties (52-54); peace (57).

**`sources` field (proposed):**
- Polybius, Histories 15.5-19; Livy, History of Rome 30.29-37 (follows Polybius); Appian, Libyca (Punic Wars) 8.39-49; Nepos, Hannibal (Zama passage).
- "Unit strengths are scaled to 12-13 formations a side; no text gives a full order of battle for both armies; parity is a balance choice."

### [SCENARIO] choices in this proposal, labelled

Rows 61-78: side order (63), home edges (64), map (65), formation counts and strengths (66), elephant strength and stats (67-69), scripted opening (70), return of the cavalry as a reinforcement (71), morale values (72), turn limits (73), objectives (74), historical block (75), difficulty (76), weights (77), the Carthaginian water event (78).

## Sources actually read

| Source | URL or reference | How much read | Reliability note |
|---|---|---|---|
| Polybius, Histories 15.3-19 | corpus `polybius-shuckburgh-perseus` (Shuckburgh 1889, Perseus) | all of 15.3-15.19 | Earliest surviving account; translation. |
| Livy 30.26-37 | corpus `livy-30-roberts-perseus` (Roberts, Perseus) | 30.26.1, 30.29.1-30.37.13 | Follows Polybius closely for the battle. |
| Appian, Libyca 8.31-8.49, 8.54 | corpus `appian-foreign-wars-white-perseus` (White, Perseus) | whole Zama section | Independent in detail; different order of battle. |
| Nepos, Hannibal | corpus `nepos-lives-watson` (Watson 1853, OCR) | the Zama paragraph | OCR scan; whole-work locator. |
| Plutarch *Fabius*, Diodorus, Cassius Dio via Zonaras | corpus listing only | not read; no Zama text present | Absent from the corpus. |

## Review (adversarial pass)

- Reviewer / model: the same agent (Claude Sonnet 5.5), second pass after drafting. **Not independent.** A different-model reviewer should repeat it before the rows are relied on.
- Rows challenged and outcome: every [ATTESTED] row was tested by looking for the Appian version. Row 29 (lanes) holds because Appian also leaves spaces. Row 30 (velites) holds in substance only; Appian uses stake-men. Row 33 (skirmish) carries a single-witness marker. Row 36 (elephants turn on their own side) holds only in Polybius and Livy and is single-witness. Row 41 (cavalry drive Hannibal's cavalry off) was weakened: Appian has Hannibal restoring the Numidian line. Row 49 (rear charge) was moved to DEBATED after reading Appian 8.45-47. Row 52 and 53 were split into a "range" row and an "at least" row. Rows 3, 11, 13, 14, 16, 18, 22, 28, 34, 35, 44, 45, 50, 51, 57 survived the challenge with two lineages.
- Claims in the text with no row: "mastery of the Mediterranean" and "decided the war"; the first is dropped (row 59). "Scipio has Masinissa's Numidian cavalry" has a row (25) but its strength is single-witness; the briefing says it as a plain fact and that is acceptable only because the name and role are in both lineages.
- Broken or unverifiable references found: none by `verify-quote` (one near match for the Valerius Antias quote: wording differs from the translation by a few words). The date in row 1 is the only reference that is not in any text. The Nepos quote is checked against a whole-work block, so its locator is "0".

## As built (zama.json and zama_unit.json) [SCENARIO]

The battle files now exist: `Assets/Game/Resources/Battles/zama.json` (Classic) and `zama_unit.json` (unit-turn, identical units, map, objectives and text). Changes against the "Game proposal", all [SCENARIO] and none sourced:

- **Formation caps.** The validator allows at most 12 formations a side. Rome has 12: the two cavalry formations stay at the front and one returning formation (`r_return`, 2,400 men, `arrives` 6 at [6, 1], behind the Carthaginian line) stands for Laelius and Masinissa coming back; the Numidian foot (`r_numfoot`) was dropped and the returning pair is one formation. Carthage has 12: Ligurians and Celts/Gauls are merged into `c_gaul` (5,200 men at [4, 3]); the Carthaginian citizen troops moved to [3, 2].
- **Elephants.** Unit type `elephants` with the engine's numbers (not rewritten). Starting morale 90 instead of 70 (the three formations are identical in both files) so they do not stampede through their own line before the velites have done their work; without this the human-Carthage proxies could not be balanced.
- **Script.** Carthage: elephants charge the velites on turn 1, `c_ele_e` moves to [10, 3], the veterans hold turns 1-4 (also locked until turn 5), the cavalry withdraws turns 3-4. Rome has no script (its turn-1 cavalry charges were removed in balancing: they made the AI-vs-AI cells unreachable). The returning cavalry is the reinforcement, not a script entry.
- **Events.** Turn 1: Roman horns and trumpets, -15 morale on `c_ele_e`, -5 on `c_numid`; the water event, -5 for Carthage; turn 6: the return of the cavalry, +5 Rome.
- **Levers** (cells: Rome / Carthage as the human side; AI-vs-AI is Rome / Carthage wins):
  - zama (Classic): Rome `aiDamagePercent` 130, Carthage 124.
  - zama_unit: Rome `aiDamagePercent` 68, Carthage 172, every Carthaginian unit `quality` 116 (the Classic file has none).
  - `difficultyTag`: Rome Normal, Carthage Hard in both.
- **Result (100 runs per human cell, 200 AI vs AI, 2026-12-23):**

| File | turtle | counter | greedy | AI vs AI |
|---|---|---|---|---|
| zama (Rome / Carthage) | 0 / 0 | 20 / 1 | 53 / 47 | 51 / 49 |
| zama_unit (Rome / Carthage) | 0 / 0 | 12 / 13 | 55 / 56 | 55 / 44 |

Before tuning (first draft with proposal values and Rome script, AI 100 / 100): zama turtle 0/0, counter 40/0, greedy 93/2, AI vs AI 100/0; zama_unit counter 79/1, greedy 100/0, AI vs AI 100/0.
Hannibal's roster entry (`generals.json`) now lists Zama side 1 as a home battle (a test requires every battle's general to list it).
Fragile: Carthage greedy swings 69 to 23 for Rome `aiDamagePercent` 125 to 136 (Classic) and 66 to 41 for 66 to 70 (unit-turn); the elephants' morale of 90 is what lets the counter and greedy proxies both stay in band.

## Battle files and balance values as shipped (history-weighted gate, 2026-12-25)

Historical winner Rome (side 0, tag Normal); Carthage is the historical loser (side 1, tag Hard). Cells are win % side 0 / side 1 (Rome / Carthage); 100 runs per human cell, 200 AI vs AI. Gate as in the Cannae section. All cells inside the gate. Scenario levers only.

| File | Cell | Normal | Cadet |
|---|---|---|---|
| zama (Classic) | turtle | 0 / 0 | 0 / 0 |
| zama | counter | 19 / 6 | 21 / 24 |
| zama | greedy | 62 / 34 | 92 / 54 |
| zama | AI vs AI | 62 / 38 | n/a |
| zama_unit | turtle | 0 / 0 | 0 / 0 |
| zama_unit | counter | 22 / 12 | 35 / 10 |
| zama_unit | greedy | 69 / 38 | 77 / 57 |
| zama_unit | AI vs AI | 71 / 28 | n/a |

Before (Normal): zama greedy 53 / 47, AI vs AI 51 / 49, Cadet greedy 69 / 79; zama_unit greedy 55 / 56, AI vs AI 55 / 44, Cadet greedy 67 / 80.

Levers changed: zama: Rome aiDamagePercent 130 to 142, Carthage 124 to 118. zama_unit: Rome 68 to 72, Carthage 172 to 160. Fragile: Classic Rome greedy 62 and AI vs AI 62 are two points above the floor; Rome's AI-vs-AI result falls from 87 to 49 across Carthage 112 to 121; zama_unit Carthage Cadet greedy moves 57 to 41 between Rome 72 and 76.
