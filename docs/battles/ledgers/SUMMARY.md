# Fact-check summary (round 2, 2026-12-07)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. No battle JSON was changed; every proposed change is listed in the battle's own ledger (section "Proposed changes (not applied to JSON)" where present) and waits for the owner or the App dev session. Owner stance (2026-12-07): "assume what we have is enough"; sources will be supplied later. The Army Press CSI Cannae PDF is unavailable, so its column stays "pending CSI".

Round 2 for Cannae, Thermopylae, Marathon and Leuctra: a fresh independent reviewer (Claude Opus, different from the Sonnet author) re-read raw primary texts, re-tagged rows and recounted. An earlier `REVIEW.md` (2026-12-04) already existed; much of its proposed wording had since been applied to the JSON, so the ledgers were synced to the current JSON (tag changes on those rows reflect changed game wording, not new evidence). Austerlitz, Mohacs, Waterloo and Vienna were not re-run this round (they already have review sections); their status is from their ledgers. Constantinople has a research sheet but no ledger.

| Battle | A / D / I / S / U | Status |
|---|---|---|
| Cannae | 27 / 4 / 4 / 9 / 2 | Round 2 done; CSI pending |
| Thermopylae | 31 / 15 / 7 / 13 / 2 | Round 2 done |
| Marathon | 30 / 12 / 3 / 12 / 4 | Round 2 done |
| Leuctra | 35 / 8 / 5 / 12 / 1 | Round 2 done |
| Mohacs | 25 / 10 / 6 / 8 / 3 | Reviewed earlier; text corrections applied |
| Austerlitz | 32 / 27 / 2 / 7 / 9 | Reviewed earlier |
| Waterloo | 37 / 23 / 3 / 38 / 12 | Reviewed earlier |
| Vienna 1683 | 36 / 24 / 0 / 28 design choices (S1-S28) / 25 | Reviewed earlier; owner decisions DECIDED |

(A=ATTESTED, D=DEBATED, I=INFERENCE, S=SCENARIO, U=UNVERIFIED; from each ledger's sign-off sheet.)

## Cannae
- Open rows: Julian equivalent of the date (Macrobius and Gellius give 2 Sextilis, now ATTESTED); Appian section numbering; Goldsworthy unread; every CSI cell pending.
- Proposed changes: P1 (most important) the Rome note says Livy has about 10,000 survivors at Canusium and Venusia, but Livy gives about 4,500 at Venusia and about 10,000 at Canusium. P2-P5 optional: sources field, month name, "crossed", five "Legion" units v eight legions.
- Findings: in Livy 22.48 Hasdrubal does not charge the Roman rear himself (Polybius has him do so); Livy's 87,200 equals the paper strength of eight legions plus allies; Plutarch Fabius 15-16 added. Polybius 3.110.2 calls the plain flat and treeless, so the map's hills are contradicted.
- Owner must decide: keep Roman total 58,800 v Polybius's 86,000; keep the hill tiles; call the Hasdrubal sequence "Polybius's version"; supply the CSI book.

## Thermopylae
- Open rows: 7 (900 helots), 60 (modern books unread), 2 (date), modern casualty estimates (rows 47, 49).
- Findings: historySummary says Leonidas learned "at dawn" but Herodotus 7.219.1 and Diodorus 11.8.5-11.9.1 put the first warning at night (row 35, now DEBATED); the year has no ancient source (INFERENCE); Diodorus's totals are at 11.5.2-3; Ctesias (via Photius) gives 40,000 on the mountain path.
- Proposed changes not yet in JSON: "with the Immortals" (inference), "best troops" in event turn 3, last stand not credited to Herodotus, Persian casualty range unsupported by anything read, gaps in the sources line.
- Owner must decide: apply those wording changes; keep Locrians as a 1,000-man infantry unit; show Persian numbers as scenario-scaled.

## Marathon
- Open rows: 35 (Krentz, Sekunda, Hammond unread), 58 (Krentz's Persian dead, second-hand), 31 (20,000 lower bound, second-hand); Latin of Nepos 5 unresolved; Synesius unread.
- Findings: Pausanias cited as 1.32.1 should be 1.32.3; the thin centre is presented as Miltiades's plan but Herodotus 6.111.3 says it "happened"; Athenian units total 7,000 but the text says "about nine thousand"; the Athens note credits the 10,000 total to Herodotus though it comes from Nepos and Justin; the Suda says the cavalry was "away", not re-embarked.
- Owner must decide: unit totals v text (rescale or fix text); state the thin centre as a plan or not; say cavalry is left out; which denominator lossPermille uses. (The older owner item "commission the independent pass" is now done.)

## Leuctra
- Open rows: 57 (modern books unread).
- Findings: Plutarch Pelopidas 20.1's "2,000 hoplites" is a misprint (Greek: 10,000 hoplites and 1,000 horse), so Plutarch gives an ancient Spartan total of 11,000 and the old "no ancient total" note was wrong; Xenophon section numbers confirmed; unit sums 7,600 v 7,050 invert the ratio the sources give.
- Proposed changes not yet in JSON: the Spartan note credits "about 11,000" to Xenophon but it is Plutarch's; "fifty deep" should read "at least fifty deep"; cite Plutarch 20.1 and Nepos in the sources line.
- Owner must decide: raise the Spartan side toward 11,000 or change the wording; the 120 and 40 loss targets; keep the objective "Reach the Spartan camp" (not historical) and the Sacred Band as a separate unit; the low rise position.

## Mohacs (not re-run)
- Weak rows: plunder event (no primary supports it; row 24), Hungarian handgunner unit (row 44).
- Owner must decide: plunder v lure; army sizes (27,500 v 30,000 against sources of 24-25,000 and 45,000-100,000); time scale (Brodarics: 90 minutes); label Louis II as commander; keep h_hand.

## Austerlitz (not re-run)
- 27 DEBATED and 9 UNVERIFIED rows; the numbers are inherently contested.
- Owner must decide: Kutuzov label (Napoleon and Kutuzov as generals were added by another session; generals files untouched here); loss scoring with prisoners; engine limits forcing 12 formations a side and a rotated map; ice transition; who plays which side.

## Waterloo (not re-run)
- 38 scenario rows; 12 UNVERIFIED (Hougoumont garrison size, unit scale v frontage cap).
- Owner must decide: clock (11:30 v about 10:00), Zieten's arrival turn, Guard attack turn and name, La Haye Sainte fall time, whether Prussians are scored, unit scale, Hougoumont garrison.

## Vienna 1683
- DECIDED 2026-12-07: all five proposal defaults (scale, playable Ottoman options, one neutral sentence on the two killings, charge rule, ten 90-minute turns).
- Open: 25 UNVERIFIED rows (Ottoman strength and casualties, council decisions, Wallachian bridge story, ten mines). No Ottoman primary text read. Recommended text: do not say "Holy League", drop "largest cavalry charge in history", hedge strengths as estimates.
- Owner must decide: nothing further on design; supply Ottoman sources when available.

## Constantinople 1453
- No ledger exists (research sheet only). Build one before adding or shipping that battle.

## Biggest cross-battle findings
1. Plutarch's "2,000 hoplites" at Leuctra is a misprint for 10,000; Plutarch's 11,000 Spartan total is attested.
2. Game text contradicts its own sources in places (Thermopylae dawn v night warning; Marathon thin centre as a plan, nine thousand v 7,000 units).
3. Cannae: the Roman survivor note misreads Livy; the map hills contradict Polybius.
4. Several ledgers were stale against the JSON; they are now synced.
