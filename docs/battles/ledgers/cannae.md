# Claim ledger: Battle of Cannae (cannae)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Battle file: `Assets/Game/Resources/Battles/cannae.json`. Date of check: 2026-12-04. Checked by: Claude Sonnet 5.5 (single agent; see the Review section for what that means). Polybius re-check against raw translated text: 2026-12-06 (section "Polybius raw-text pass" below). Army Press CSI book: **pending** (file not yet on this machine).

**Update 2026-12-06.** Polybius 3.107-118 has now been read as raw text (E. S. Shuckburgh's 1889 translation, modernised by J. S. Arkenberg, Fordham Internet Ancient History Sourcebook, PDF hosted at Richmond). Every row is re-checked against it in the section "Polybius raw-text pass". It is a translation of one primary author: it settles what Polybius says but is **not independent** of Polybius-derived claims, and Livy 22.43-52 partly follows Polybius or a shared source. The US Army CSI book on Cannae was supplied as a second source but could not be downloaded (HTTP 403); every row is marked "pending CSI" and a follow-up will fill that column once the file is on disk.

**Method caveat for everything else (read first).** Every other source below was read through a *summarising fetch* (a small model answering my questions about the page), not as raw text. Chapter-level claims therefore follow those summaries. Numbers that appear in two separate summaries or two separate authors are treated as read; nothing is quoted. No Greek or Latin was checked. There is no existing `cannae-research.md`; the only prior material is the JSON's own `sources` field.

## Sign-off sheet

Counts after the round 2 review (2026-12-07), recounted from the Tag column of the main ledger rows 1-46:

| Tag | Count |
|---|---|
| ATTESTED | 27 |
| DEBATED | 4 |
| INFERENCE | 4 |
| SCENARIO | 9 |
| UNVERIFIED | 2 |

Caution on the ATTESTED count: rows 7, 11, 21 and 23 are attested only as one named author's claim (Polybius or Plutarch), and many two-author rows pair Livy with Polybius, whom Livy partly follows.

(Before round 2: ATTESTED 14, DEBATED 6, INFERENCE 6, SCENARIO 6, UNVERIFIED 5, over 37 rows.) The US Army CSI Cannae book is still unread: every "pending CSI" cell stays pending, and no tag here rests on it.

**Five weakest claims (round 2):**
1. Carthaginian unit splits (row 29): 6,500 / 4,000 / 2 x 5,000 / 5 x 4,400 / 2,000. No ancient text gives any per-contingent figure; scenario values.
2. Hasdrubal's sequence (row 15): Polybius only. Livy 22.48 has the 500 feigned deserters hit the rear and Hasdrubal send the Numidians in pursuit and reinforce the Africans; he does not charge the rear himself. The game attributes its version to Polybius, which is correct.
3. Roman total about 86,000 (row 8): Polybius alone, and Polybius is inconsistent with himself on the horse (see row 28 and the round 2 arithmetic).
4. Rome note "Livy has about 10,000 survivors rallying at Canusium and Venusia" (row 39): loose; Livy gives about 4,500 at Venusia and about 10,000 at Canusium.
5. Julian date (row 1), Appian section numbering (row 40) and Goldsworthy (row 41): not verified.

All earlier wording changes below (and every Cannae item in REVIEW.md section 7: items 5, 10, 11, 15-19, 29, 30) are already in `cannae.json` as of 2026-12-07. Remaining proposals are in the round 2 section, table "Proposed changes (not applied to JSON)".

**What was NOT verified (plain words):**
- Update: Polybius 3.107-118 is now read as raw translated text (see the raw-text pass), so the Polybius readings above are first-hand for the translation, though no Greek was checked. The Army Press CSI book is unread (pending).
- Livy 22.43-52 was read only through summarising fetches (and the earlier Polybius summaries are superseded); originally: Polybius 3.107-118 and Livy 22.43-52 were read only through summarising fetches (Loeb text on Thayer's page, Perseus table of contents plus chapter 113 and 117 text, a Livy 22 page at York University, a side-by-side study page by John Clare). No raw text, no quotation check.
- Appian was read at livius.org, section numbers 21-25 of that translation (not the 17-26 you named); I did not find a separate Hannibalic War 17-20 text. Plutarch *Fabius* was not read at all (a web search gave nothing usable). Goldsworthy, Lazenby, Daly, Samuels, Derow and Macrobius were not read; they appear only as Wikipedia reports them, so nothing is tagged ATTESTED on them.
- Polybius's and Livy's strengths are not independent where Livy follows Polybius or a common source (the study page marks parts of Livy 22.44-52 as probably Polybian). Two matching numbers from them are weaker evidence than two independent ones.
- The game's per-unit numbers (all of `units`), map terrain, morale values and all `historical` permille values have no source; they are scenario design.

**Recommended wording changes in the briefing / history text (round 1; all applied in the JSON except the optional Polybius "107-118" citation, kept for history):**
- Briefing: "2 August 216 BC" to "Summer 216 BC (traditionally dated 2 August)", or keep the date and add the caveat to the sources field.
- Briefing: "the largest army Rome has ever fielded" to "the largest army Rome had yet raised" (or "about 86,000 men by Polybius's count").
- historySummary: "most of the rest captured" to "many of the rest captured" or "the rest captured or scattered".
- historySummary: "tens of thousands were killed" is safe. Add "according to Polybius about 70,000, Livy about 48,000" in the sources field (already half there).
- historySummary: "Hasdrubal's heavy cavalry" to "Hasdrubal's Spanish and Gallic cavalry" (Polybius and Livy name the left-wing horse as Iberian and Celtic; "heavy" is not in my sources). Add "according to Polybius" to the rear-charge sentence.
- historySummary: "weakest troops" to "his less steady troops" or "the Gauls and Spaniards" (Polybius says he fronted them and kept the Libyans back; "weakest" is an interpretation).
- Carthage `historical.note`: the range "5,700 (Polybius) to 8,000 (Livy)" is correct. Rome `historical.note`: "of about 86,000" is Polybius's total including the camp garrison; say so, and "perhaps 15,000 escaped" fits neither author cleanly (Polybius about 3,000 plus about 370 horse; Livy roughly 14,000 to 20,000 depending on how camp survivors are counted).
- Event turn 1: drop "hot" unless a source is found (Livy and Appian give a dust-laden wind, not heat).
- sources field: Polybius range should read 107-118, matching the chapters that include the casualty chapter 117 and its aftermath; the current "107-117" is fine for the battle itself.

**Owner decision needed:**
- Whether to keep Roman strength total at 58,800 after scaling (see row 28) given Polybius's 86,000 (or about 76,000 with the camp garrison excluded). The scaling squeezes the ratio from about 1.5-1.7 to 1.3.
- Whether the HH hill tiles at the south edge should stay; no source places hills on the Cannae field and Polybius 3.110 describes the plain as flat and favouring cavalry.
- Whether to describe the Hasdrubal sequence as Polybius's version.

## Ledger

| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning |
|---|---|---|---|---|---|---|
| 1 | The battle was on 2 August 216 BC by the Roman calendar | briefing | 2 August 216 BC by the Roman calendar | [ATTESTED] | Round 2, raw Latin (Thayer): Macrobius, *Sat.* 1.16.26 and Gellius 5.17.5 both cite Q. Claudius (Quadrigarius), *Annals* book 5: Cannae fell "ante diem quartum Nonas Sextiles" (= 2 Sextilis). Polybius and Livy give no calendar date. | Attested for the Roman (pre-Julian) calendar only; two transmitters of one lost annalist, so one witness. The month was then called Sextilis. The Julian equivalent (Derow's 1 July, via Wikipedia) stays unverified. |
| 2 | Year 216 BC | `year`, briefing | 216 BC | [INFERENCE] | Livy 22.35: Varro and Paullus elected consuls for the year after Trasimene. Wikipedia and the study-page title say 216 BC. | The absolute year comes from modern consular-year reckoning; I saw it only in secondary form. Not in doubt among scholars, but I did not verify it from a primary source. Round 2: re-tagged [INFERENCE] ("modern chronology, not in the ancient text") per REVIEW.md section 5. |
| 3 | Setting: Apulia, near Cannae on the Aufidus | briefing, event turn 1 | Apulia | [ATTESTED] | Polybius 3.107 (Hannibal seizes Cannae, Roman supply base), 3.110-113 (Aufidus camps and crossing); Livy 22.43-45 (Hannibal moves into Apulia, camps near Cannae, Aufidus supplies water). | Two authors. Exact site (north or south bank) is a modern debate I did not research. |
| 4 | Hannibal's army: Africans, Gauls, Spaniards, Numidians | briefing | list | [ATTESTED] | Polybius 3.113-114 (Libyan heavy infantry, Spanish and Celtic foot and horse, Balearic slingers, Numidian horse); Livy 22.46 (Gauls, Spaniards, Africans in captured Roman arms, Numidians). | Matches. |
| 5 | Roman consuls were Varro and Paullus | briefing, side commander | Varro and Paullus | [ATTESTED] | Polybius 3.107-116 (Aemilius and Terentius; both present); Livy 22.35, 22.45; Appian (livius.org translation, sections 23-25). | Names: Lucius Aemilius Paullus, Gaius Terentius Varro. |
| 6 | Varro held command on the day of battle, consuls alternated daily | implied (Varro first in name list) | not stated | [ATTESTED] | Polybius 3.110-113 (consuls hold command on alternate days; Terentius leads out across the river); Livy 22.45 (Paullus's day passed quietly, next day was Varro's and he gave the signal). | Game's side commander string "Varro and Paullus" is fine. |
| 7 | "The largest army Rome has ever fielded" | briefing | claim | [ATTESTED] | Polybius 3.107: Rome raises eight legions of about 5,000 foot and 300 horse each, against the usual four of about 4,000 foot. Livy 22.36: writers disagree on the size of the levy (only 10,000 extra men by some, four new legions by others). | Raw Polybius 3.107 says raising eight legions had never been done at Rome before, so the claim is attested as Polybius's statement (single primary author, so keep the attribution; the briefing now says "says Polybius"). Livy does not confirm a record. |
| 8 | Roman and allied total about 86,000 (80,000 foot, a little over 6,000 horse) | Rome `historical.note`; briefing (implied by "largest") | about 86,000 | [DEBATED] | Polybius 3.113: about 80,000 foot and a little over 6,000 horse including allies. Livy 22.36: one writer's figure of 87,200 in the camp, which Livy declines to vouch for; others say Rome added only 10,000 men to an already large force. Wikipedia derives 86,000 from Polybius and includes about 10,000 camp garrison. | Only Polybius states the 80,000/6,000 figures. No two independent sources agree on a number, so not ATTESTED. Polybius 3.117 says the 10,000 later captured in the camp had not fought, so the fighting force is about 76,000 on his numbers [INFERENCE: 86,000 minus 10,000]. |
| 9 | Carthaginian army about 40,000 foot and 10,000 horse (about 50,000) | Carthage `historical.note` ("roughly 50,000") | 50,000 | [ATTESTED] | Polybius 3.114 (foot "not more than" 40,000 including the Celts, horse 10,000; the earlier "just over" reading was wrong, see raw-text pass); Livy 22.46 (40,000 foot, 10,000 horse). | Caveat: Livy probably follows Polybius or a shared source here, so the two are not truly independent. Wikipedia reports a 40,000-50,000 range and Daly's caution that all figures are doubtful (secondary, not read). |
| 10 | Roman dead about 70,000 (Polybius) to about 48,000 (Livy); about 50,000 (Appian) | Rome `historical.note` ("48,000-70,000") | range | [DEBATED] | Polybius 3.117: about 70,000 foot dead (and most of 6,000 horse lost). Livy 22.49: about 45,500 foot and 2,700 horse dead (48,200). Appian (livius.org): about 50,000 dead. Wikipedia lists Eutropius about 43,500 and Quintilian 60,000 (not read). | Game range matches the two main sources. Appian sits in between. |
| 11 | Roman prisoners and escapees (round 2: game now says "many of the rest captured. Polybius says only about 3,400 escaped") | Rome `historical.note` | about 3,400 escaped (Polybius) | [ATTESTED] | Polybius 3.117: about 10,000 captured (camp garrison), about 3,000 foot escaped to towns, about 70 horse with Terentius, about 300 allied horse. Livy 22.49-52: about 7,000 into the small camp, 10,000 into the large camp, 2,000 at Cannae village, about 3,000 foot and 1,500 horse captured on the field; about 4,000 foot and 200 horse reached Canusium; most camp men later surrendered. Appian (livius.org): about 15,000 reached two camps, about 2,000 surrendered, a few reached Canusium. | "About 15,000 escaped" is not a figure I found in any text. Appian's 15,000 is men who reached the camps, most of whom were then captured. Needs rewording. Round 2: the 15,000 is gone from the JSON. The note's "about 3,400" matches Polybius 3.117 (3,000 + 70 + 300) and is attributed, so ATTESTED as Polybius's figure. Plutarch *Fabius* 16.8 (raw, Thayer/Perrin): 4,000 taken alive on the field and no fewer than 10,000 captured in the two camps. The Livy half of the note is row 39. |
| 12 | Carthaginian dead about 5,700 (Polybius) to about 8,000 (Livy) | Carthage `historical.note` | range | [ATTESTED] | Polybius 3.117: about 4,000 Celts, 1,500 Iberians and Libyans, 200 horse (about 5,700). Livy 22.52: Hannibal buried about 8,000 of his best men. | Two ancient authors agree on order of magnitude (several thousand, not tens of thousands). They disagree on the figure, so the game quotes the range; ATTESTED applies to "a few thousand". |
| 13 | Rome's deployment: cavalry on the right by the river, allied cavalry on the left, light troops in front, maniples packed closer and deeper than usual | units (Roman positions), history | positions | [ATTESTED] | Polybius 3.113; Livy 22.45. | Aemilius on the right, Terentius on the left, Atilius and Servilius in the centre (Polybius 3.114); Livy names Servilius Geminus for the centre. |
| 14 | Hannibal formed a crescent bulging toward the Romans, Gauls and Spaniards in the centre, Africans held back on the wings | history, units | crescent | [ATTESTED] | Polybius 3.113-114 (Spanish and Gallic troops forward, half the Libyans on each side in reserve); Livy 22.46-47. | The wing placement: half the Africans each side (Polybius). |
| 15 | Hasdrubal's cavalry beat the Roman horse by the river, rode behind the Roman army to help the Numidians rout the allied cavalry, then fell on the legions from behind | history | sequence | [DEBATED] | Polybius 3.115-116: Hasdrubal's horse on the left defeats the Roman cavalry; he then rides to help the Numidians against the allied horse; the Numidians pursue and Hasdrubal's horse hit the legions' rear. Livy 22.47-48: Roman cavalry quickly beaten; 500 Numidians feigning desertion strike the Roman rear; Hasdrubal draws the Numidians off to pursue and sends Spanish and Gallic horse to relieve the Africans; he attacks the legions in the rear (22.48.4 per the study page). | Both authors agree that his cavalry won on the left and ended up in the Roman rear. They differ on the intermediate steps. The game follows Polybius. The Livy 500-deserters ruse is omitted by the game. Round 2, raw Latin of Livy 22.48 (Latin Library): the 500 Numidians strike the rear; Hasdrubal sends the Numidians after the fugitives and joins Spaniards and Gauls to the Africans. He does not charge the rear himself, so the "22.48.4" citation above fails. Text variant: the Latin Library reads *pedites* (foot) where Roberts' English (Wikisource) has "horse"; not resolved, no game impact. The game text now says "According to Polybius", so the game wording is fine; row stays DEBATED between authors. |
| 16 | The Roman legions pushed the Gallic and Spanish centre until it bent inward, then the Africans turned inward on both flanks | history | sequence | [ATTESTED] | Polybius 3.115 (centre gives way, Romans pour in, Africans wheel inward); Livy 22.47 (centre concave, Africans close in). | |
| 17 | The Roman army, surrounded, was too tightly packed to fight (round 2: game now says "Surrounded and pressed into an ever-smaller circle") | history | claim | [ATTESTED] | Polybius 3.113 (maniples closer and deeper than usual), 3.115 (Romans crowded toward the centre, then trapped); Livy 22.47 (cavalry jammed with no room). | The "too tightly to fight" wording is the game's gloss on the combination; I found no sentence saying the infantry could not fight. Round 2: the current wording matches Polybius 3.116 (outer ranks cut down as the circle contracts) and Livy 22.47 (Latin: shut in, facing troops poured round them, tired against fresh). ATTESTED for the current text (Livy partly follows Polybius). |
| 18 | Right wing by the river (Roman right, Carthaginian left): the Spanish and Gallic horse fought the Roman horse hand to hand, dismounting | not in game text | not stated | [ATTESTED] | Polybius 3.115 (dismounted fighting; confirmed in raw text); Livy 22.47 (cramped fight between river and infantry). | Not in the game; recorded because an event could use it. |
| 19 | Hannibal and his brother Mago fought among the Gauls of the centre "to keep the line from breaking" (round 2: event now reads Hannibal in the centre, Mago beside him, Hannibal "fights and cheers his men on") | event turn 4 | event | [ATTESTED] | Polybius 3.114 and Livy 22.46: Hannibal and Mago stationed in the centre. | Placement is attested. The purpose ("to keep the line from breaking") and the "fought among the Gauls" detail are not in the sources I read. Round 2, raw Paton: 3.116 says Hannibal, in that part of the field from the start, did as Aemilius did (fought and exhorted his men); Livy 22.46 (Latin) has Hannibal and Mago hold the centre. The current event text is ATTESTED; Mago is only "beside him", which both texts support. |
| 20 | Dawn; a south-easterly Volturnus wind blew dust into the Roman faces | event turn 1 | event | [ATTESTED] | Livy 22.43 (Hannibal camps with the Volturnus at his back, carrying dust toward Rome), 22.46 (dust wind into Roman eyes, low sun oblique to both lines). Appian (livius.org section 22): a dust-laden wind blinds the Romans. Polybius 3.113-114: battle at sunrise; does not mention wind in my summary. | The game's "hot" is not in any source I read (see row 21). "Dawn": Polybius says the army went out at sunrise. Appian (section 25) has the fight starting after the second hour. |
| 21 | The wind was "hot" (round 2: no longer in game text; event now says dust "off the parched plain") | event turn 1 (removed) | none | [ATTESTED] | Round 2: Plutarch *Fabius* 16.1 (Perrin, Thayer, raw): the wind came down "like a fiery hurricane". Livy 22.43 (Latin) calls the plains *torridis siccitate* (parched with drought), not the wind hot. | Attested only as Plutarch's description, in translation (Greek not checked). The game no longer says "hot"; no change needed. |
| 22 | Rome "means to crush him with weight of numbers in the centre" (round 2: Hannibal's half split out to row 46) | briefing | intent | [INFERENCE] | Polybius 3.109 (round 2 correction from 3.108, per REVIEW.md; Aemilius's speech says the Romans outnumber the enemy), 3.113 (deep dense formation); 3.114 (Hannibal holds the Libyans in reserve). | Interpretive summary of intentions. Acceptable but should not read as a sourced statement of Hannibal's plan. |
| 23 | The Gauls and Spaniards were Hannibal's "weakest troops" (round 2: no longer in game text; now "a thin crescent") | history (removed) | none | [ATTESTED] | Polybius 3.114 (Spanish and Celtic foot in front, Libyans held in reserve); Wikipedia calls the centre weaker. Round 2: Plutarch *Fabius* 16.2 (Perrin, raw) says Hannibal manned the centre with his poorest soldiers. Livy 22.47 (Latin) calls the wedge too thin and so not strong (the formation, not the men). | Attested only as Plutarch's claim; Polybius and Livy rank no troops. REVIEW.md section 6 item 5 (ranking ethnic contingents) still applies: this tag is not licence to restore "weakest". Current "thin crescent" is supported by Polybius 3.113 and Livy 22.47. |
| 24 | Most of the Roman army was killed and "most of the rest captured" (round 2: game now says "tens of thousands were killed and many of the rest captured") | history | claim | [ATTESTED] | See rows 10 and 11. Polybius: 70,000 dead, 10,000 captured, 3,000 escaped. Livy: about 48,200 dead and about 4,500 captured on the field, with 19,000 men in the camps later mostly captured. | True on Polybius; loose on Livy. The Livy figures depend on how the camp garrisons are classed. Round 2: "many of the rest captured" holds on Polybius 3.117, Livy 22.49-52 (both camps surrendered) and Plutarch *Fabius* 16.8 (4,000 + 10,000 captured), so ATTESTED for the current wording. |
| 25 | Hannibal lost "a few thousand" | history | claim | [ATTESTED] | Row 12. | |
| 26 | Historical winner: Carthage | `historicalWinner` | Carthage | [ATTESTED] | Polybius 3.116-118; Livy 22.49-52; Appian (livius.org 24-25). | |
| 27 | Battle ended late in the day; Roman army "broken late in the day" | Carthage `historical.note` | claim | [ATTESTED] | Appian (livius.org section 25, raw): begun after the second hour, ended within two hours of nightfall. Round 2: Livy 22.59 (Latin, prisoners' speech): they dragged the fight out until near night (*prope ad noctem*). Polybius gives no end time. | Two ancient authors; one is a speech Livy composed, so moderate weight. |
| 28 | Roman units (game): 5 "legions" at 8,400, triarii 5,040, velites 6,720, cavalry 2,016 and allied cavalry 3,024; total 58,800 | `units` | 58,800 | [INFERENCE] | Divide by the 0.84 scale: legions 10,000 each (50,000), triarii 6,000, velites 8,000, cavalry 2,400, allied cavalry 3,600; total 70,000 (64,000 foot, 6,000 horse). Polybius 3.107: 8 legions at about 5,000 foot and 300 horse (2,400 horse). | The unscaled Roman force is 70,000, not 86,000, so the scenario already drops about 16,000 (or about 6,000 against the 76,000 fighting force) before scaling. Allied horse at 3,600 is 1.5 times the legion horse, not the 3 times Polybius 3.107 gives in my summary (3.107 would give about 7,200 allied horse; his 3.113 total of a little over 6,000 horse does not fit, so my summary of 3.107 may be loose). |
| 29 | Carthaginian units (game): Hasdrubal's cavalry 6,500, Numidians 4,000, African infantry 5,000 each wing, Gauls and Spaniards 5 x 4,400, Balearic slingers 2,000; total 44,500 | `units` | 44,500 | [SCENARIO] | Totals 34,000 foot (including slingers) and 10,500 horse against Polybius's 40,000 and 10,000. No source I read gives the African, Numidian, Spanish-and-Gallic cavalry or slinger numbers. | The splits are not from sources. Totals are close to Polybius and Livy. Round 2: re-tagged [SCENARIO] (design values; REVIEW.md 1a and raw Polybius 3.113-114 and Livy 22.46 confirm no contingent figures exist). |
| 30 | Roman strengths scaled by 0.84 | `units` | 0.84 | [SCENARIO] | Game design. | Reason (not stated in the JSON): fit 10 formations per side and keep the match playable. A Carthage `aiDamagePercent` of 120 compensates for human-side advantage. Result: Rome 58,800 vs Carthage 44,500, a ratio of about 1.32 against about 1.5-1.7 historically. |
| 31 | Carthage AI deals 100 percent damage (was 120 until the 2026-12-13 balance pass) | Carthage `aiDamagePercent` | 100 | [SCENARIO] | Game balance. | Not a historical claim. The owner's memory notes record Cannae as balanced against human-proxy players. |
| 32 | Morale values (65-85), `breakThreshold` 700, `maxTurns` 12, event morale shifts | `units`, top level, `events` | various | [SCENARIO] | Game design. | Event turn 1 gives Rome -5 morale for the wind; turn 4 gives Carthage +5 for Hannibal and Mago's presence. |
| 33 | `historical` benchmark: Carthage lossPermille 130, Rome 850, completedTurn 10, savedPermille, flairPoints | `sides[].historical` | various | [SCENARIO] | Carthage: 130 permille sits inside 114-160 permille, derived from 5,700-8,000 over 50,000 [INFERENCE]. Rome: 850 permille is near the Polybian dead+captured share (80,000 of 86,000, about 930) and the Livy-based share (about 66,500 of 86,000, about 770), midpoint about 850. | Benchmark targets, not history. |
| 34 | Aufidus river on the west edge; Rome faces south, Carthage faces north; Roman cavalry on the river side | `map`, `homeEdge`, unit positions | column 0 river | [INFERENCE] | Polybius 3.113 (Roman cavalry on the right by the river, army facing south); 3.114 (Carthaginian left cavalry by the river). Facing south, the Roman right is west, so the river lies to the west. | Game orientation agrees: Hasdrubal's cavalry at col 1, Roman cavalry at col 1, Numidians col 10, allied cavalry col 9. |
| 35 | Hills ("H") at the south centre of the map | `map` | HH at row 9-10 | [SCENARIO] | None found. Polybius 3.110: Aemilius wanted to avoid the flat treeless ground favouring Hannibal's cavalry. | Terrain contradicts the flat plain in the sources. Owner decision above. |
| 36 | AI script: Carthaginian centre withdraws turns 2-3; Africans hold; Roman legions advance turn 1 | `aiScript` | scripted | [SCENARIO] | Mechanics of the scripted opening; it follows rows 14 and 16 in outline. | |
| 37 | The Carthaginian right commander (not named in game) | not in game | n/a | [DEBATED] | Polybius 3.114: Hanno on the right. Livy 22.46: Maharbal on the right. | Recorded only because the JSON could later name him. |
| 38 | The African infantry carried captured Roman equipment (round 2 row) | historySummary | claim | [ATTESTED] | Polybius 3.114 (Libyans in Roman arms taken in earlier battles); Livy 22.46 (Latin: arms taken at the Trebia and mostly at Trasimene). | Livy may follow Polybius here. |
| 39 | "Livy has about 10,000 survivors rallying at Canusium and Venusia" (round 2 row) | Rome `historical.note` | about 10,000 | [ATTESTED] | Livy (Latin) 22.54: about 4,500 foot and horse reached the consul at Venusia; the crowd at Canusium was already about 10,000; Varro then moved his men to Canusium. 22.56: Varro's letter says about 10,000 men with him at Canusium. 22.50: 600 broke out of the large camp; 22.52: about 4,000 foot and 200 horse reached Canusium. | Attested as Livy's figure, but loose: Livy's ~10,000 is the Canusium figure (22.54), or the combined force after Venusia joined (22.56). See proposed change P1. |
| 40 | Sources field: "Appian, Hannibalic War 21-25" | `sources` | 21-25 | [UNVERIFIED] | livius.org translation labels its Cannae sections [21]-[25] (raw page). The Loeb/standard numbering could not be checked (Thayer has no Appian *Hannibalic War* page). | The task brief's "17-26" may be the standard numbering; not verified either way. |
| 41 | Sources field: Goldsworthy, *Cannae* (2001) | `sources` | citation | [UNVERIFIED] | Not read by either pass. | Nothing in the ledger rests on it. |
| 42 | Unit name "Hasdrubal's Spanish and Gallic Cavalry" (round 2 row) | `units` c_hcav | name | [ATTESTED] | Livy 22.46 (Latin: *Gallos Hispanosque equites* by the bank on the left wing); Polybius 3.113-114 (Iberian and Celtic horse on the left under Hasdrubal). | |
| 43 | Event 1 "Dawn by the Aufidus ... dust off the parched plain" (round 2 row) | event turn 1 | event | [ATTESTED] | Dawn: Polybius 3.113 (just after sunrise), Livy 22.46 (*luce prima*), Plutarch *Fabius* 15.1 (break of day). Aufidus: Livy 22.44. Volturnus and dust: Livy 22.43, 22.46; Appian 22 (dust-laden wind); Plutarch 16.1. Parched plain: Livy 22.43 *campis torridis siccitate*. | Polybius has no wind. |
| 44 | Five units named "Legion I"-"Legion V" while the briefing says eight legions (round 2 row) | `units` | 5 | [SCENARIO] | Polybius 3.107; Livy 22.36: eight legions. | Five game blocks stand for eight legions plus allied infantry; consider a name like "Legions (left)" if the mismatch matters. |
| 45 | "Triarii Reserve" as one army-level unit (round 2 row) | `units` r_triarii | 5,040 | [SCENARIO] | Polybius describes the triarii as a line within each legion (book 6, not re-read here). | Abstraction, not history. |
| 46 | Hannibal "means to let them" (his plan to let the centre give way) (round 2 row, split from 22) | briefing | intent | [ATTESTED] | Polybius 3.115 (Paton, raw: the encirclement happened "as Hannibal had designed"); Plutarch *Fabius* 16.2 (raw: describes the plan in advance, the centre to give way and the wings to close in). | Two ancient authors. |

## Polybius raw-text pass (2026-12-06)

Source: Polybius, *Histories* 3.107-118, trans. E. S. Shuckburgh (1889), text modernised by J. S. Arkenberg, Fordham Internet Ancient History Sourcebook; PDF at https://facultystaff.richmond.edu/~wstevens/romanhistory/history222texts/polybiuscannae.pdf (downloaded into a fresh temp folder, text extracted without running anything from it; all 12 chapters present). This is a translation of the primary ancient author, so it counts as the primary source for Polybius's claims, but it is **one witness**: it cannot upgrade a claim that rests on Polybius alone to two independent sources, and Livy is partly derived from Polybius. The translation carries editor's bracket notes (for example "about 90,000 men" after 3.107); those are the sourcebook editor's gloss, not Polybius, and are not used here. Quotations are not reproduced.

Verdict key: confirms / contradicts / silent, about Polybius only. "CSI" column: pending CSI (Army Press book not yet read).

| # | Polybius (raw) | Where | What it says | CSI |
|---|---|---|---|---|
| 1 | silent | n/a | No calendar date; only a harvest-season setting (3.107). | pending CSI |
| 2 | silent | n/a | No consular year or BC year in the text; "216" is the sourcebook's title. Keep as modern chronology. | pending CSI |
| 3 | confirms | 3.107, 3.110-113 | Hannibal seizes the citadel of Cannae, the Roman supply point from Canusium; the Aufidus runs between the camps. | pending CSI |
| 4 | confirms | 3.113-114 | Libyans (in captured Roman arms), Iberian and Celtic foot and horse, Numidian horse, Balearic slingers and spearmen. | pending CSI |
| 5 | confirms | 3.107, 3.110, 3.114 | Lucius Aemilius and Caius Terentius, consuls of 216; Atilius and Servilius (the previous year's consuls) on the Roman centre. | pending CSI |
| 6 | confirms | 3.110, 3.113 | Consuls command on alternate days; Terentius held the command on the day he led the army out. | pending CSI |
| 7 | confirms (as Polybius's claim) | 3.107 | Eight legions raised, never done at Rome before; usual levy four legions, normally two to a consul. Tag raised to ATTESTED. | pending CSI |
| 8 | confirms the figure | 3.113 | 80,000 foot and a little over 6,000 horse, allies included. Note that 3.107's own arithmetic (8 x 5,000 citizens plus an equal number of allies) gives the 80,000 foot, but 3.107's allied horse "three times" the citizens' (8 x 300 = 2,400; so 7,200 allied) would give about 9,600 horse, which does not fit "a little over 6,000" in 3.113. Polybius is inconsistent with himself on horse. Not independent of Livy 22.36 (87,200 attributed to unnamed writers); stays DEBATED. | pending CSI |
| 9 | confirms, with a correction | 3.114 | Cavalry 10,000; foot "not more than" 40,000 including the Celts. The earlier ledger wrote "just over 40,000"; Polybius gives an upper bound. | pending CSI |
| 10 | confirms | 3.117 | About 70,000 foot dead (the 6,000 horse nearly all lost). | pending CSI |
| 11 | confirms; adds detail | 3.116-117 | About 3,000 foot escaped to nearby towns; 70 horse with Terentius to Venusia; about 300 allied horse to towns; 10,000 foot captured; a further 2,000 routed cavalry were later rounded up by the Numidians. So about 3,370 escaped on Polybius's count. No 15,000 anywhere. Internal oddity: the 10,000 camp men are said to be "captured", yet the same chapter says 2,000 of them were killed in the camp assault and the rest taken, i.e. about 8,000. | pending CSI |
| 12 | confirms | 3.117 | 4,000 Celts, 1,500 Iberians and Libyans, about 200 horse (about 5,700). | pending CSI |
| 13 | confirms | 3.113-114 | Roman horse on the right along the river, foot beside them, maniples closer than usual and several times deeper than wide; allied horse on the left; light troops slightly in front; Aemilius right, Terentius left, Atilius and Servilius centre. "Several times greater than its front" is the only depth statement; no number of ranks. | pending CSI |
| 14 | confirms | 3.113-114 | Slingers and spearmen forward; left to right: Iberian and Celtic horse, half the Libyans, Iberian and Celtic foot, other half of the Libyans, Numidian horse. Crescent, thinning toward the ends; Libyans held as a reserve; Iberians and Celts open the fight. Hasdrubal commands the left, Hanno the right, Hannibal with Mago the centre. | pending CSI |
| 15 | confirms | 3.115-116 | Hasdrubal all but wipes out the Roman horse by the river, comes "from the left" to support the Numidians, the allied horse flee, he leaves pursuit to the Numidians and charges the legions in the rear. Polybius never says he rode "behind the Roman army". | pending CSI |
| 16 | confirms | 3.115 | The Romans push back the Iberians and Celts, the crescent is broken, Libyans on each wing face inward and strike the Roman flanks, and the text says this happened "as Hannibal had planned". | pending CSI |
| 17 | partly contradicts the gloss | 3.115-116 | Romans lose their line and fight in maniples or singly against the flank attacks; they hold out while a front remains, and the outer files fall as the circle contracts until all are killed. Nothing says they were too packed to fight; the contracting circle is the better wording. Stays INFERENCE. | pending CSI |
| 18 | confirms | 3.115 | The fight on the river wing is man to man, the Iberian and Celtic horsemen dismounting. | pending CSI |
| 19 | partly confirms | 3.114, 3.116 | Hannibal in the centre "from the commencement", attended by Mago; 3.116 says he, like Aemilius, joined the fight and cheered on his men. Mago's fighting and the motive "to keep the line from breaking" are not in the text. | pending CSI |
| 20 | partly confirms, partly silent | 3.113-114 | The Romans move out just after sunrise; the rising sun troubled neither side (the Romans faced south). Polybius mentions no wind or dust; those are Livy 22.43/22.46 and Appian. Not a contradiction. | pending CSI |
| 21 | silent | n/a | No wind at all, hot or otherwise. | pending CSI |
| 22 | partly confirms | 3.108-109, 3.113, 3.115 | Aemilius's speech stresses the Roman numbers (nearly double); Hannibal's Libyan reserve and "as Hannibal had planned" support the plan being his. No statement that Rome meant to crush him by weight in the centre; that remains an inference from the deep formation. | pending CSI |
| 23 | silent | 3.113-115 | The Iberians and Celts open the fight, the Libyans are held back, the Celts are drawn up thin and the Celts' swords need room (3.114). No ranking of quality. Stays INFERENCE. | pending CSI |
| 24 | confirms on Polybius's numbers | 3.117 | 70,000 dead, 10,000 captured, about 3,000 escaped (plus the cavalry roundup): "most of the rest captured" holds for Polybius alone. Livy differs, so the row stays DEBATED. | pending CSI |
| 25 | confirms | 3.117 | About 5,700 Carthaginian dead. | pending CSI |
| 26 | confirms | 3.117-118 | Carthaginian victory. | pending CSI |
| 27 | silent | 3.113-117 | Start just after sunrise; no end time or mention of nightfall (3.110's nightfall refers to the earlier skirmish). Needs Appian or Livy. | pending CSI |
| 28 | confirms the inputs | 3.107, 3.113 | See row 8. The game's allied-to-citizen horse ratio of 1.5 matches the 3.113 total (about 2,400 citizen horse and about 3,700 allied) and not the "three times" of 3.107. Unscaled game foot is 64,000 against Polybius's 80,000: a scenario cut. | pending CSI |
| 29 | silent | 3.113-114 | Only the totals (40,000 foot at most, 10,000 horse) and who stood where. No per-contingent number, no number for the slingers or the Numidians. Splits remain scenario. | pending CSI |
| 30-33 | not applicable | n/a | Game design rows. | pending CSI |
| 34 | confirms the premise | 3.113-114 | Roman army faces south, Carthaginian faces north, Roman horse on the right by the river; the river-on-the-west deduction is still ours. | pending CSI |
| 35 | contradicts the game map | 3.110-111 | The ground is flat and bare; Hannibal calls it ideal for his cavalry. The HH hill tiles have no support (owner decision, map data not touched). | pending CSI |
| 36 | confirms the outline | 3.115 | Centre pushed back, Libyans close on both flanks. | pending CSI |
| 37 | confirms Polybius's side | 3.114 | Hanno on the Carthaginian right. Livy says Maharbal, so DEBATED stands. | pending CSI |

### Text check against `cannae.json` as it stands now (after the 37 corrections)

Already correct and supported by raw Polybius: "eight Roman legions ... larger, says Polybius, than Rome had ever put into one field"; the crescent with Gauls and Spaniards forward and the Africans (in captured Roman equipment) on the wings; "According to Polybius, Hasdrubal's Spanish and Gallic cavalry beat the Roman horse by the river"; Carthage note 5,700 (Polybius) to 8,000 (Livy); Rome note "about 3,400 escaped" (Polybius gives about 3,000 foot, 70 and 300 horse, so about 3,370); "Dawn", "Aufidus"; consuls Varro and Paullus.

Corrections that raw Polybius clearly supports, applied as text-only edits (no unit, map, balance or `historical` numbers touched):
1. historySummary: "Surrounded and packed too tightly to fight" becomes a contracting circle, as Polybius 3.116 describes.
2. historySummary: "most of the rest captured" becomes "many of the rest captured", matching the Rome note and the fact that Livy's numbers do not support "most".
3. Event turn 4: Mago is attested only as standing beside Hannibal, and the motive is not in Polybius; reworded to what 3.114 and 3.116 say. Effects (morale +5) unchanged.

Noted, not changed:
- Briefing date "2 August 216 BC by the Roman calendar": Polybius is silent; the date rests on Macrobius and Gellius via REVIEW.md.
- Event turn 1 dust and wind: Livy and Appian, not Polybius; Polybius says only that the sun did not bother either side.
- Map hills (row 35) and the Roman/Carthaginian unit splits (rows 28-29): scenario, owner decision.
- The `sources` field could cite Polybius 3.107-118 (chapter 118 is the aftermath); optional, left alone.

## Reconciliation of numbers

| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Roman and allied strength | Polybius 80,000 foot + 6,000+ horse (about 86,000). Livy 22.36: 87,200 as one writer's claim, other figures lower. | About 86,000 in the note; 58,800 after scaling and unit design | Scenario scaling (rows 28, 30). |
| Carthaginian strength | Polybius and Livy: 40,000 foot + 10,000 horse (non-independent). | About 50,000 in the note; 44,500 in units | Close to history; splits unsourced (row 29). |
| Roman dead | Polybius about 70,000; Livy about 48,200; Appian about 50,000. | 48,000-70,000 in the note | Range shown honestly. |
| Carthaginian dead | Polybius about 5,700; Livy about 8,000. | 130 permille benchmark | Inside the range, rounded. |
| Roman escapees | Polybius about 3,000 foot + about 370 horse; Livy about 4,200 to Canusium plus camp survivors; Appian about 15,000 to the camps. | "perhaps 15,000 escaped" | Needs rewording (row 11). |
| Date | 2 August (via Macrobius); 1 July (Derow); both via Wikipedia only. | 2 August | Left as is; flagged (row 1). |

## Sources actually read

| Source | URL or reference | How much read | Reliability note |
|---|---|---|---|
| Polybius, Histories 3.92-118 (Loeb vol. II, 1922) | https://penelope.uchicago.edu/Thayer/E/Roman/Texts/Polybius/3*.html | 3.107-118 via summarising fetch; translator not named on the page | Primary source, secondary reading. Summary level only. |
| Polybius 3.113 and 3.117 | Perseus hopper, text 1999.01.0234 (Polybius book 3) | Chapters 113 and 117 text; other chapters table-of-contents only | Two independent summaries of ch. 113 agree. |
| Livy 22.34-37 | https://www.yorku.ca/pswarney/Texts/livy-22.htm | Sections 22.34-22.37 | Summary level; page was truncated mid-22.37 in the first fetch. |
| Livy 22.43-52 | https://www.yorku.ca/pswarney/Texts/livy-22.htm (second part) | Sections 22.43-22.52 via summarising fetch | Livy's Carthaginian dead (8,000) appears only here. Translator unnamed. |
| Polybius 3.110-118 and Livy 22.44-52, side by side | https://johndclare.net/AncientHistory/Hannibal_Sources6.html | Two summarised passes | Study page, not an edition; used as a cross-check on chapter and section numbers. |
| Appian, Hannibalic War (livius.org translation) | https://www.livius.org/sources/content/appian/appian-war-against-hannibal/appian-war-against-hannibal-5/ | Sections 21-25 | Section numbers differ from the 17-26 you named. |
| Wikipedia, Battle of Cannae | https://en.wikipedia.org/wiki/Battle_of_Cannae | First 100,000 characters via summarising fetch | Pointer only; used for date debate and modern figures, never as sole support for ATTESTED. |
| Polybius 3.107-118, Shuckburgh trans. (Richmond PDF of the Fordham Sourcebook text) | https://facultystaff.richmond.edu/~wstevens/romanhistory/history222texts/polybiuscannae.pdf | Whole text, raw, 2026-12-06 | Translation of the primary source; one witness, not independent of Livy where Livy follows Polybius. Editor's bracket notes not used. |
| US Army Combat Studies Institute, *Cannae* (Army Press) | https://www.armyupress.army.mil/Portals/7/combat-studies-institute/csi-books/cannae.pdf | **Not read.** Download returned HTTP 403; owner to place the file locally. | Pending. A modern secondary study: when read, it can confirm or contradict rows but cannot upgrade a Polybius- or Livy-based row to two independent sources, since it relies on those same ancient authors. |
| Plutarch *Fabius* | none | Not read; search found nothing usable | |
| Goldsworthy, Lazenby, Daly, Samuels, Derow, Macrobius | none | Not read | Cited in the game's sources field (Goldsworthy) or via Wikipedia only. |

## Review (adversarial pass)
- Reviewer / model: none independent. This pass was done by the same agent that built the ledger (Claude Sonnet 5.5), so it does not meet step 5 of the procedure. A separate reviewer, preferably a different model, should run it.
- Rows challenged and outcome: rows 9, 12 and 15 were re-checked against two separate fetches each (Thayer and Clare for Polybius; York and Clare for Livy); numbers held. Row 28 shows an internal tension in my own reading of Polybius 3.107 (allied cavalry three times the legions' horse versus the stated total); I could not resolve this without the raw text.
- Claims in the text with no row: the briefing's "Rome means to crush him with weight of numbers in the centre" and "Hannibal means to let them" (row 22 covers them as inference). The "pocket" and "bent inward" wording is covered by row 16.
- Broken or unverifiable references found: the game's `sources` field cites "Polybius, Book 3, chapters 107-117" and "Livy 22.44-50"; both exist and contain the battle, but Livy 22.51-52 (Maharbal and the Carthaginian dead of about 8,000) fall outside the cited range, and the game's note quotes Livy's 8,000 from that chapter. Recommend extending the citation to 22.44-52. Goldsworthy (2001) was not checked.

### Round 2 independent review (2026-12-07, Claude Opus)

Method: raw text downloaded with curl into a scratch folder and searched directly (no summarising fetch): Livy 22 Latin (thelatinlibrary.com, `liv.22.shtml`) and Roberts' English (Wikisource raw); Polybius 3 (Paton, Loeb 1922, Thayer); Macrobius *Sat.* 1.16 and Gellius 5.17 (Latin, Thayer); Appian (livius.org); Plutarch *Fabius* (Perrin, Loeb, Thayer). Not read: any Greek, the US Army CSI book (unavailable), Goldsworthy and other modern books. Short Latin phrases only; English quotes under 15 words.

Rows challenged and outcome:

| Row | Challenge | Outcome |
|---|---|---|
| 1 | Is the date read first-hand? | Yes: Macrobius 1.16.26 and Gellius 5.17.5 (Latin) both cite Q. Claudius *Annals* 5, "a.d. IV Nonas Sextiles". UNVERIFIED -> ATTESTED (Roman calendar only; Julian date open). |
| 2 | Year | UNVERIFIED -> INFERENCE (modern chronology), REVIEW.md section 5 rule. |
| 6 | Alternate command | Held; Livy 22.45 (Latin) and Plutarch *Fabius* 15.1 add support. |
| 7 | "Larger than Rome had ever put into one field" | Held as Polybius's claim: Paton 3.107.9, eight legions "a thing which had never been done before". Livy 22.36 (Latin): authors disagree on the size of the levy, but agree the effort was greater than in earlier years. Game attributes it to Polybius: ok. |
| 8 / 28 | Roman total; Polybius's horse inconsistency | Held DEBATED. [INFERENCE] Livy 22.36's 87,200 is exactly the paper establishment: 8 legions x 5,000 foot x 2 (allies equal) = 80,000 foot; 8 x 300 = 2,400 citizen horse + 4,800 allied (double) = 7,200 horse; total 87,200. So Livy's figure shares Polybius's 80,000 foot and is not a headcount; the disagreement is horse only: 6,000+ (Polybius 3.113), 7,200 (Livy's rule), 9,600 (Polybius 3.107's "three times" rule). |
| 9 | Carthaginian 40,000 foot | Held. Wording varies by translation: Paton "did not much exceed forty thousand", Shuckburgh "not more than"; Livy 22.46 Latin: 40,000 foot, 10,000 horse. |
| 10 | Roman dead | Held DEBATED. New witness: Plutarch *Fabius* 16.8, 50,000 fell (also Appian 25: 50,000; Livy 22.49: 45,500 foot + 2,700 horse). |
| 11, 24 | Escapees, "many of the rest captured" | JSON now matches Polybius; re-tagged ATTESTED on current wording; Plutarch 16.8 adds 4,000 + 10,000 captured. |
| 15 | Hasdrubal sequence | Held DEBATED. Livy 22.48 Latin read: Hasdrubal does not charge the rear himself (closes REVIEW.md section 8's open item). Variant: Latin Library *pedites* vs Roberts "horse". |
| 17, 19 | Contracting circle; Hannibal fights in centre | Current game text matches Paton 3.116 and Livy 22.46-47: INFERENCE -> ATTESTED. |
| 18 | Dismounted cavalry fight | Held; Livy 22.47 and 22.49 (Latin) and Plutarch 16.4 agree. |
| 21, 23 | "Hot" wind; "weakest troops" (both removed from game) | Plutarch 16.1 ("fiery") and 16.2 ("poorest soldiers") attest them as his claims; tags ATTESTED, with the neutrality caveat on 23. No game change. |
| 22 | Intent | Split: Hannibal's plan (new row 46) ATTESTED from Polybius 3.115 and Plutarch 16.2; Rome's intent stays INFERENCE. Citation 3.108 corrected to 3.109. |
| 27 | Late in the day | Appian 25 + Livy 22.59 (*prope ad noctem*, in a speech): UNVERIFIED -> ATTESTED. |
| 29 | Carthaginian splits | UNVERIFIED -> SCENARIO (no source has contingent numbers). |
| 34 | Facing | Held; Livy 22.46 Latin *Romanis in meridiem*; Roberts' "faced the north" is a translation error (confirmed in the Wikisource raw text). |
| 35 | Hills | Still contradicted: Paton 3.110 (flat and treeless ground), and Livy 22.44 (Latin: ground made for cavalry fighting). |

Claims in the game text that had no row: captured Roman equipment (row 38), Livy's survivors in the Rome note (39), Appian numbering (40), Goldsworthy (41), unit name "Spanish and Gallic Cavalry" (42), event 1 dawn and parched plain (43), five "Legion" blocks against eight legions (44), "Triarii Reserve" (45), Hannibal's intent (46). No attempt to disprove an ATTESTED row succeeded; none was downgraded.

REVIEW.md section 1 status: every Cannae wording item in REVIEW.md section 7 (5, 10, 11, 15, 16, 17, 18, 19, 29, 30) and the section 1b items ("veteran", "rode behind", "Heavy Cavalry", "south-easterly") are already in `cannae.json`. What was missing was in this ledger (tags for rows 1, 2, 19, 27 and the 3.109 citation), now applied.

#### Proposed changes (not applied to JSON)

| # | Field | Current text/value | Proposed text/value | Evidence |
|---|---|---|---|---|
| P1 | Rome `historical.note` | `Livy has about 10,000 survivors rallying at Canusium and Venusia.` | `Livy has about 4,500 reaching Varro at Venusia and about 10,000 gathered at Canusium.` | Livy 22.54 (Latin); 22.56 gives about 10,000 with Varro at Canusium after the two groups joined, so the current text is loose rather than wrong. |
| P2 | `sources[0]` | `Polybius, The Histories, Book 3, chapters 107-117; ... Appian, Hannibalic War 21-25` | `Polybius, The Histories, Book 3, chapters 107-118; ... Appian, Hannibalic War 21-25 (livius.org numbering); Plutarch, Fabius 15-16` | 3.118 is the aftermath; Plutarch now supports rows 6, 10, 11, 21, 23, 43, 46; Appian numbering unverified (row 40). Optional. |
| P3 | briefing | `Apulia, 2 August 216 BC by the Roman calendar.` | Optional: `Apulia, 2 August (then called Sextilis) 216 BC by the Roman calendar.` | Macrobius 1.16.26, Gellius 5.17.5 name the month Sextilis. Current text is acceptable. |
| P4 | historySummary | `crossed to help the Numidians` | Optional: `came across from the left to help the Numidians` | Paton 3.116: "came up from the left"; "crossed" could be read as crossing the river. |
| P5 | unit names `r_leg1`-`r_leg5` | `Legion I` ... `Legion V` | Owner choice, e.g. keep, or `Legions and allies (1/5)` | Briefing says eight legions (Polybius 3.107); five blocks is scenario (row 44). |

**Owner must decide:**
- Map hills HH at the south centre (row 35): contradicted by Polybius 3.110 and Livy 22.44.
- Roman scaling to 58,800 (rows 28, 30) against Polybius's 86,000 (about 76,000 fighting).
- Carthaginian contingent splits (row 29) stay as scenario values, or are flagged in `sources`.
- Whether to apply P1-P5.

**CSI rows remain pending.** The US Army Press CSI *Cannae* book was not available to this review. Every "pending CSI" cell above is left as "pending CSI"; nothing was guessed, and no tag depends on it.

## Battle files and balance values as shipped (history-weighted gate, 2026-12-25)

Historical winner Carthage (side 0, tag Normal); Rome is the historical loser (side 1, tag Hard). Cells are win % side 0 / side 1 (Carthage / Rome); 100 runs per human cell, 200 AI vs AI. Normal: turtle <=15, counter <=35 loser and <=55 winner, greedy and AI vs AI loser 20-40 and winner 60-80. Cadet: greedy loser 45-70 and winner 75-95, turtle <=25, counter <=60. All cells below are inside the gate. Scenario levers only (no army size, position, map, objective or text changed).

| File | Cell | Normal | Cadet |
|---|---|---|---|
| cannae (Classic) | turtle | 0 / 5 | 0 / 23 |
| cannae | counter | 42 / 29 | 57 / 54 |
| cannae | greedy | 65 / 23 | 89 / 62 |
| cannae | AI vs AI | 65 / 35 | n/a |
| cannae_unit | turtle | 0 / 0 | 0 / 0 |
| cannae_unit | counter | 19 / 12 | 22 / 55 |
| cannae_unit | greedy | 76 / 32 | 75 / 54 |
| cannae_unit | AI vs AI | 75 / 24 | n/a |

Before (Normal): cannae greedy 56 / 37, AI vs AI 55 / 45, Cadet greedy 80 / 94; cannae_unit greedy 40 / 48, AI vs AI 41 / 59, Cadet greedy 72 / 74, Cadet counter Rome 68.

Levers changed: cannae: Carthage aiDamagePercent 100 to 102, Rome aiDamagePercent (new) 97, Carthage aiScript entries for `c_afr_l` (turns 1-3 holds) removed. cannae_unit: Carthage aiDamagePercent 168 to 172 (Rome stays 85), Roman `r_velites` and `r_leg1` quality 99, Carthage aiScript entry added (`c_gaul2` holds on turn 1). Fragile: Cadet greedy Carthage 75 in cannae_unit sits on the band edge; Rome-human cells in Classic jump between 14 and 72 as Carthage's percent moves (100 to 160), and one extra script hold moves AI vs AI by 30 to 90 points.
