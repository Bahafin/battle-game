# Independent adversarial review of four claim ledgers

Procedure: `.claude/skills/battle-fact-check/SKILL.md`, step 5. Ledgers reviewed: `cannae.md`, `thermopylae.md`, `marathon.md`, `leuctra.md` in this folder; battle files in `Assets/Game/Resources/Battles/`. Date: 2026-12-04. Reviewer: Claude Opus 5.5 (a different model from the ledgers' author, Claude Sonnet 5.5). No ledger and no battle JSON was edited.

## How this review read the sources (method)

Unlike the ledgers, which mostly read sources through a summarising fetch, this review downloaded the raw text of each source and searched it directly. Chapter references below are from those texts.

| Source | Copy read (raw text) | Notes |
|---|---|---|
| Polybius 3.107-118 | Thayer/LacusCurtius, Loeb 1922 (W. R. Paton, named on the page), `penelope.uchicago.edu/Thayer/E/Roman/Texts/Polybius/3*.html` | Chapter and section numbers shown on the page. |
| Livy 22 (English) | Wikisource, Roberts (1905) translation, `en.wikisource.org/wiki/From_the_Founding_of_the_City/Book_22`; cross-copy at yorku.ca (same Roberts text, so not independent) | Chapter numbers from the Wikisource section headings. |
| Livy 22 (Latin) | `thelatinlibrary.com/livy/liv.22.shtml` | Read only for 22.43 and 22.46 (wind and facing). |
| Macrobius, Saturnalia 1.16.26; Gellius 5.17.5 (Latin) | Thayer Latin pages | Date of Cannae. |
| Appian, Hannibalic War 21-25 | livius.org translation (`appian-war-against-hannibal-5`) | Section numbers as on that page. |
| Herodotus 6, 7, 8 | PerseusDL `tlg0016.tlg001.perseus-eng2.xml` (Godley, modernised by S. Ott), from GitHub | Extracted by book and chapter. |
| Diodorus 11 and 15 | Thayer, Loeb pages `11A*` and `15C*` | Translator not named on either page; the Leuctra ledger's "Oldfather" for book 15 is not confirmed (Loeb vol. VII is usually credited to C. L. Sherman; not checked). |
| Plutarch, On the Malice of Herodotus | PerseusDL `tlg0007.tlg123.perseus-eng2.xml` (Goodwin) | Perseus section numbers 31-33. |
| Plutarch, Aristides 5; Pelopidas 16-23 | Thayer, Loeb (Perrin) | |
| Pausanias 1.32, 9.13, 10.20 | theoi.com (Jones and Ormerod), which prints section numbers | |
| Nepos, Miltiades 4-5 | tertullian.org, J. S. Watson translation (1853) | The Latin was not read (thelatinlibrary page failed). |
| Justin 2.9 | attalus.org (Watson) | |
| Xenophon, Hellenica 6.4 | Gutenberg 1174 (Dakyns) | No section numbers in this edition. |
| Thucydides 4.93 | PerseusDL `tlg0003.tlg001.perseus-eng6.xml` | Only to test the Leuctra novelty claim. |

Not read by this reviewer: any Greek text, any modern book, Plutarch's *Fabius*, the Suda, Ctesias, Krentz, Hammond, Lazenby, Cartledge, Buckler, Hanson, Goldsworthy. Perseus Hopper refused automated requests (error 405).

Verdict key (judges the ledger row only): **confirmed** = the row is right as written; **corrected** = the row needs a changed tag, note or citation, but its substance survives; **wrong** = the row's tag or claim is false; **unverifiable** = I could not read the source needed.

The separate **Game text** column judges what the player sees: **ok**; **overstated** (true only with a hedge or attribution); **contradicted** (a primary source read here says otherwise); **one-sided** (states one side of an ancient dispute); **n/a** (not in the game text).

---

## 1. Cannae

### 1a. High-stakes rows re-checked

| Row | Verdict (ledger row) | Game text | Evidence (source and location) |
|---|---|---|---|
| 1 Date "2 August 216 BC" | corrected | overstated | Macrobius, *Saturnalia* 1.16.26 and Gellius 5.17.5 both cite Q. Claudius (Quadrigarius), *Annals* book 5: Cannae fell "ante diem quartum Nonas Sextiles", that is 2 Sextilis by the Roman (pre-Julian) calendar. Two transmitters of one lost annalist, so one witness. The Roman-calendar date is now [ATTESTED]; its Julian equivalent stays unverified. The briefing should say "by the Roman calendar". |
| 7 "the largest army Rome has ever fielded" | corrected | overstated | Polybius 3.107.9: Rome decided to field eight legions, a step "never been done before". Livy 22.36 says the authorities disagree on how large the additions were. Upgrade from [UNVERIFIED] to "attested as Polybius's claim"; wording should attribute it. |
| 8 Roman total about 86,000 | confirmed | ok | Polybius 3.113: about 80,000 foot and "rather more than six thousand horse". Livy 22.36: 87,200, given only as what some writers say. [DEBATED] is right. |
| 9 Carthage 40,000 foot and 10,000 horse | confirmed | ok | Polybius 3.114; Livy 22.46 (40,000 and 10,000). The ledger's warning that Livy may follow Polybius stands. |
| 10 Roman dead 48,000-70,000 | confirmed | ok | Polybius 3.117 (about 70,000); Livy 22.49 (45,500 foot, 2,700 horse); Appian 25 (50,000). Livy 22.59 (the prisoners' speech) also says 50,000. |
| 11 and 24 Prisoners and "perhaps 15,000 escaped" | confirmed | contradicted | No author gives 15,000 escapees. Polybius 3.117: about 3,000 foot escaped, 70 horse with Terentius, about 300 allied horse; the 10,000 camp men were captured. Livy 22.49-52: 7,000 to the small camp and 10,000 to the large one, both camps later surrendered; 600 broke out (22.50) and 4,000 foot and 200 horse reached Canusium (22.52); Varro reports about 10,000 men gathered (22.54, 22.56). Appian 24: about 15,000 fled to the two camps, where Hannibal besieged them. The game's 15,000 matches Appian's camp figure, which counts men who were then besieged, not men who escaped. |
| 12 Carthaginian dead 5,700-8,000 | confirmed | ok | Polybius 3.117 (4,000 Celts, 1,500 Spaniards and Africans, 200 horse); Livy 22.52 (about 8,000, "it is said"). |
| 15 Hasdrubal's sequence | corrected | overstated | Polybius 3.116 matches the game: Hasdrubal routs the Roman horse by the river, comes up to help the Numidians, the allied horse flee, he leaves the pursuit to the Numidians and charges the legions' rear. Polybius does not say he "rode behind the Roman army"; he says only that Hasdrubal "came up from the left". Livy 22.48 (Roberts): Hasdrubal sends Numidians in pursuit and the Spanish and Gallic horse to help the Africans. I did not find Hasdrubal himself attacking the legions' rear in Livy, although the ledger cites "22.48.4 per the study page". The 500 feigned deserters are Livy 22.48; Appian 22-23 has 500 Celtiberians. |
| 19 Event: Hannibal and Mago "fight among the Gauls" | corrected | overstated | Polybius 3.114 and Livy 22.46 put both brothers in the centre. Polybius 3.116 says Hannibal was in that part of the field throughout and fought and exhorted his men, so this is better attested than the ledger's [INFERENCE]. Mago's fighting and the motive "to keep the line from breaking" are not in either text. |
| 20 and 21 Event: dawn, "hot south-easterly wind, the Volturnus" | corrected | overstated | Livy 22.43 (Latin): Hannibal camped with his back to the Volturnus, which carries dust over plains described as "torridis siccitate" (parched with drought). Livy 22.46: the wind blew dust into the Romans' faces. Appian 22: a dust-laden wind. Polybius has no wind; 3.113 has the Romans moving out "just after sunrise". "Hot" fits the parched plains but no text calls the wind hot. "South-easterly" is not in any text read; Roberts' "Sirocco" is the translator's word. |
| 27 "broken late in the day" | corrected | ok | Appian 25: from after the second hour until within two hours of nightfall. Livy 22.59 (prisoners' speech): they fought on until close to nightfall. Two ancient sources, so the row can be upgraded, with the caveat that one of them is a speech. |
| 29 Carthaginian unit splits (6,500 / 4,000 / 5,000 x 2 / 2,000) | confirmed | n/a | Polybius 3.113-114 and Livy 22.46 give only the totals (about 40,000 foot, 10,000 horse) and name the contingents; neither gives a figure for any one contingent. Polybius 3.113 mentions slingers but no number. The splits are scenario values. |
| 34 Rome faced south, Carthage north | confirmed | ok | Polybius 3.113-114: Romans facing south. Roberts' English of Livy 22.46 says the Romans faced north, but the Latin reads "Romanis in meridiem, Poenis in septentrionem uersis", so the Romans faced south. This is a translation error, not a dispute between sources. The game map is right. |

Other checks: row 28 is confirmed. Polybius 3.107.12 does say the allied cavalry is usually three times the Roman, so the clash with the 6,000-horse total in 3.113 belongs to Polybius, not to the ledger author. Polybius 3.109 (not 3.108) has Aemilius say the Romans outnumber the enemy "by more than two to one". Polybius 3.115 says the encirclement happened "as Hannibal had designed", which supports the briefing's "Hannibal means to let them". Polybius 3.110.2 confirms the plain was "flat and treeless", so row 35 (hills) stays [SCENARIO] and contradicts the source.

### 1b. Sentences with no ledger row, and tagging problems

- historySummary "his veteran African infantry": no source read calls them veterans. Polybius 3.114 and Livy 22.46 say only that they carried captured Roman arms. No row covers "veteran".
- historySummary "rode behind the Roman army": no row covers the route (see row 15).
- Unit name "Hasdrubal's Heavy Cavalry": Polybius 3.113 and Livy 22.46 call it Spanish and Celtic (Gallic) horse. "Heavy" has no source. The ledger mentions this in its wording list but not in any row.
- Event 1 "south-easterly": no row covers the compass direction.
- Row 33's Livy-based figure of 66,500 has no working shown. My reconstruction from Livy 22.49-52 (48,200 dead, plus 4,500 captured on the field, plus about 14,200 camp and village men later captured) gives about 66,900, so the figure is plausible.
- Row 2 (year) is tagged [UNVERIFIED], while the other ledgers tag the year [ATTESTED] or [INFERENCE] on similar evidence. The tagging is inconsistent across ledgers (see Section 5).

### 1c. Arithmetic

The units sum correctly. Carthage: 6,500 + 5,000 + 5,000 + 5 x 4,400 + 2,000 + 4,000 = 44,500. Rome: 2,016 + 5 x 8,400 + 5,040 + 6,720 + 3,024 = 58,800. Dividing by 0.84 gives 70,000. The permille arithmetic in row 33 is right: 5,700 / 50,000 = 114 and 8,000 / 50,000 = 160.

---

## 2. Thermopylae

### 2a. High-stakes rows re-checked

| Row | Verdict (ledger row) | Game text | Evidence (source and location) |
|---|---|---|---|
| 3b Xerxes waited four days | confirmed | ok | Herodotus 7.210: four days passed and he attacked on the fifth. Single primary source. |
| 5 Three hundred Spartans | confirmed | ok | Herodotus 7.202, 7.205 (with Godley's note on the "had sons" problem); Diodorus 11.4.2 and 11.4.6 give 1,000 men asked for and 4,000 who reached the pass; the ledger's Diodorus 11.4.5 (300 Spartiates within the 1,000) was not re-read here. |
| 12 Peloponnesian contingents | confirmed | ok | Herodotus 7.202 gives the numbers. Pausanias 10.20.1 repeats them but splits the Tegeans and Mantineans 500 each; it is derived from Herodotus, so it is not independent. The epitaph in 7.228 says 4,000. |
| 16 Locrians | confirmed | ok | Herodotus 7.203: "in full force". Diodorus 11.4.7: 1,000. Pausanias 10.20.2 reasons by analogy with Marathon that they "cannot have exceeded" 6,000. That is a ceiling, not an estimate. |
| 22 Pass "barely wide enough for a few hundred men abreast" | confirmed | contradicted | Herodotus 7.176: fifty feet at the narrowest by Trachis, and the width of a single cart-way at Alpeni and at the Phoenix stream. [DEBATED] is the right tag for the modern width, but no source supports "a few hundred abreast". |
| 23 "the largest army the world has seen" | corrected | overstated | Herodotus 7.20-21: "by far the greatest of all expeditions that we know of". Diodorus 11.3-5 (exact section not confirmed on the Loeb page): "the greatest forces" in any historical record. The superlative is an ancient Greek claim, so the game must attribute it. The ledger said 7.20 was not read; it is now. |
| 26 Immortals numbered 10,000 | confirmed | ok | Herodotus 7.83 (always kept at 10,000; Hydarnes their general). Herodotus 7.211 says Hydarnes led them on the first day. Single primary source. |
| 28 Medes and Cissians sent to take them alive | confirmed | ok | Herodotus 7.210; Diodorus 11.6-7. |
| 31 Xerxes leapt up three times | confirmed | ok | Herodotus 7.212 opens with "It is said". The game's hedge "is said to have" is correct. |
| 32 Ephialtes the Malian | confirmed | ok | Herodotus 7.213 (Malian), 7.214 (calls him a Trachinian and rejects the Onetes story); Diodorus 11.8.4 (an unnamed Trachinian). |
| 35 Warning at dawn; event turn 7 "deserters report" at dawn | confirmed | contradicted | Herodotus 7.219: the deserters came "while it was still night"; only the third report, from the lookouts, came at dawn. Diodorus 11.8.5-9.1: Tyrrhastiadas deserted in the night and the Greeks met about midnight. The historySummary's "at dawn ... learned" is loose but defensible. The event text, which places the deserters at dawn, is not. |
| 39 and 40 Thebans | confirmed | ok (summary); one-sided (note) | Herodotus 7.222: kept "against their will" as hostages. Herodotus 7.225: everyone went to the hill "except the Thebans". Herodotus 7.233: they surrendered and were branded. Plutarch, *Malice* 31-33 (Perseus sections): disputes this and says their commander was Anaxander, not Leontiades. Diodorus 11.4.7: Thebans "of the other party". |
| 46 Herodotus claims 20,000 Persian dead | confirmed | ok | Herodotus 8.24: as many as 20,000, of whom Xerxes left about 1,000 unburied. Herodotus 8.25: 1,000 Persians and 4,000 Greeks visible. |
| 53 Fleet "withdrew intact" thanks to the delay | confirmed | contradicted | Herodotus 8.18: the Greeks came off badly, half the Athenian ships were damaged, and they now planned to withdraw to inner Greek waters. Herodotus 8.21: they left in order once Abronichus brought news of Leonidas. Herodotus 8.15 confirms the sea and land battles fell on the same days. Nothing supports "intact" or "the delay let". |
| 27 and 60 Hydarnes' column; "some modern writers think about 2,000" | confirmed (27); unverifiable (60) | overstated (sources line) | Herodotus 7.215: Xerxes sent out "Hydarnes and the men under Hydarnes command", with no number. Diodorus 11.8.5: twenty thousand soldiers, no commander named. No source read gives 2,000; the JSON attributes it to unnamed modern writers. |
| 1 Year 480 BC | wrong | ok | Tagged ATTESTED, but no text cited states the BC year: Herodotus has no absolute date, and Livius and Wikipedia are modern (Wikipedia is a pointer only). It should be [INFERENCE], as for Leuctra. The game's year itself is not in doubt. |
| 62 Pausanias 10.20.2 | corrected | ok | The theoi.com text of Jones's translation prints [10.20.2] at exactly the Locrian and 11,200 passage. The JSON citation is right. |

Also confirmed: row 42. Diodorus 11.10.1-4 and Plutarch *Malice* 32 describe a night attack on the king's tent, while Herodotus 7.223-225 has a daytime fight outside the wall and a retreat to the hill. The game follows Herodotus without saying so.

### 2b. Sentences with no ledger row, and tagging problems

- Briefing "Every hour they hold the pass is an hour for Greece to arm its ships": no row. The ledger admits this. It is a modern strategic reading, and Herodotus 8.15 only says the two battles ran on the same days.
- Briefing "The Hot Gates": no row. A gloss of the name is not in the English text read; the hot springs are in Herodotus 7.176. This is low stakes.
- Event turn 3 "Watching his best troops fail": Herodotus 7.212 says Xerxes leapt up "in fear for his army". "Best troops" is an inference from 7.211 (the Immortals).
- Row 1 (year 480) is tagged ATTESTED, but none of the cited texts gives "480 BC": Herodotus has no absolute date, and Livius and Wikipedia are modern. Under the skill's rules this is two modern sources, one of which (Wikipedia) is a pointer only. It should be [INFERENCE] or [UNVERIFIED], consistent with Cannae.
- Rows 3b, 8, 14 and 26 are tagged ATTESTED on a single primary while the game states the numbers flatly. The skill allows this, but the briefing should attribute them: "Herodotus says four days".

### 2c. Arithmetic

All sums check out. Greek units: 2,400 + 1,400 + 1,600 + 1,500 + 1,200 + 800 + 1,000 + 1,100 = 11,000. Persian units: 3,735 + 3,320 + 3,320 + 2,490 + 2,905 + 2,075 = 17,845. Herodotus 7.202 Peloponnesians: 3,100; with Thespians, Thebans and Phocians the total is 5,200. Diodorus: 4,000 + 1,000 + 1,000 + 1,000 + 400 = 7,400. 420 permille of 11,000 is 4,620.

---

## 3. Marathon

### 3a. High-stakes rows re-checked

| Row | Verdict (ledger row) | Game text | Evidence (source and location) |
|---|---|---|---|
| 4 A thousand Plataeans | confirmed | ok | Herodotus 6.108: "in full force", no number. Nepos, *Miltiades* 5.1 (Watson): Plataea sent a thousand. Justin 2.9.9: a thousand auxiliaries. |
| 5 "twice their numbers" | confirmed | contradicted | No ancient text gives "twice". Nepos 5.5 has the Athenians rout "ten times the number"; Justin 2.9.9 gives 600,000. The game's own units are 1.44 to 1. |
| 6 "the best archers in the world" | confirmed | overstated | Herodotus 6.112 says the *Athenians* came on without cavalry or archers. No text read rates Persian archery. |
| 7 "waited five days" | confirmed | overstated | Herodotus 6.109-110 gives no count. Nepos 5.3: they camped, and "the next day" fought. Justin 2.9.9: four days is the *Spartan* delay, which may be the origin of the confusion. |
| 9 Thin centre, strong wings, line matching the Persian length | confirmed | ok | Herodotus 6.111. The translation has "it happened that" the line was as long as the Median line. |
| 10 "as Miltiades planned" | confirmed | overstated | Herodotus 6.111 frames the length of the line as something that "happened", and neither 6.111 nor 6.113 calls it a plan. |
| 11 "If the centre breaks first, the army is lost" | confirmed | contradicted | Herodotus 6.113: the Persians and Sacae broke the centre and pursued inland, and the wings still won. |
| 12 The run, "the last mile" | confirmed | ok | Herodotus 6.112: no less than eight stadia. Justin 2.9.11: a mile between the armies. 8 x about 185 m = about 1.5 km. |
| 18 Flight through the marsh | confirmed | ok | Pausanias 1.32.7: men fell into the marshy lake through ignorance of the roads. Herodotus 6.113 only has them pursued to the sea. |
| 20 192 and 6,400 dead | confirmed | ok | Herodotus 6.117: "about six thousand four hundred" foreigners and 192 Athenians. |
| 24 Back to Athens "in a day" | confirmed | ok | Plutarch, *Aristides* 5.4: they reached the city "that very day". Herodotus 6.116: they marched as fast as they could and arrived first. |
| 28 and 29 "Nine thousand Athenians" | corrected | ok (text); units inconsistent | The text is supportable. Nepos 5.1 says the Plataean thousand made the total ten thousand, implying 9,000 Athenians (my inference). Pausanias 10.20.2 (section confirmed): "not more than nine thousand" Athenians. Justin 2.9.9 instead gives 10,000 Athenians plus 1,000. The error is the units (7,000 Athenians), not the event text. |
| 49 Nepos and the "felled trees" | corrected | overstated | Watson's English of Nepos 5.3 says trees "had been strewed in many directions" to hinder the cavalry. The ledger's OCR Latin reads trees as sparse. This looks like a textual variant (the reading behind "strewed" against the one behind "sparse"); I could not read a critical edition. Do not call the JSON's phrase an error; hedge it instead. |
| 34 Persian cavalry absent | confirmed | one-sided (sources line) | Against absence: Nepos 5.4 (Watson) has Datis lead out 100,000 foot and 10,000 horse; Nepos 5.3 has the trees placed to hinder the enemy cavalry; Pausanias 1.32.7 mentions the stone stables of Artaphernes' horses. Herodotus 6.102: Marathon was chosen as the best ground for horses; 6.112 is silent on Persian horse in the battle. For absence: only the Suda, which neither pass read. [DEBATED] is right. |
| 35 Hammond as the source of "cavalry re-embarked" | unverifiable | ok | Neither Hammond (JHS 1968) nor the Suda was read by this reviewer. |
| 45 Year 490 BC | wrong | ok | Tagged [ATTESTED] on Wikipedia plus a summarised repost of Rhodes, both read through a summarising fetch. That breaks "No row is [ATTESTED] on a single modern source" in spirit, because Wikipedia is a pointer only. Not re-checked from a primary source here; Herodotus gives no absolute year. |

Also confirmed: row 26 (Herodotus 6.112, the first Greeks "whom we know of" to charge at a run; the game drops the hedge), row 19 (Herodotus 6.115, seven ships), and row 40 (Herodotus 6.94 names Datis and Artaphernes).

### 3b. Sentences with no ledger row, and tagging problems

- All briefing and summary sentences have rows. The ledger's own orphan sweep was thorough.
- The briefing's "hold the hills": Nepos 5.3 (Watson) has the line formed at the foot of high hills. Herodotus 6.108 says they were drawn up in the precinct of Heracles. Row 3 should cite Nepos's "foot of the hills" as partial support.
- Row 2's "to punish Athens" relies on Herodotus 6.94, which is outside the JSON's cited range (6.102-120). This is a minor citation gap.

### 3c. Arithmetic

All sums check out. Athenian units: 1,600 + 3 x 800 + 1,500 + 1,500 = 7,000, plus 1,000 Plataeans. Persian units: 1,750 + 2,000 + 1,750 + 1,500 + 1,500 + 1,500 + 750 + 750 = 11,500, a ratio of 1.44. 250 permille of 11,500 is 2,875. The JSON note "about 250 per mille of about 25,000" (6,400 / 25,000 = 256) uses a denominator the game does not use; the ledger flags this correctly.

---

## 4. Leuctra

### 4a. High-stakes rows re-checked

| Row | Verdict (ledger row) | Game text | Evidence (source and location) |
|---|---|---|---|
| 2 700 Spartiates | confirmed | ok | Xenophon, *Hellenica* 6.4 (Dakyns): of the seven hundred Spartans on the field, "something like four hundred" died. Single source. |
| 6 Fifty deep | confirmed | overstated | Xenophon 6.4: "not less than fifty shields deep". This is a minimum. |
| 7 Spartans twelve deep | confirmed | n/a | Xenophon 6.4 opens with "it is said". |
| 9 Sacred Band of 300 | confirmed | ok | Plutarch, *Pelopidas* 18.1 (three hundred chosen men) and 23.2 (his band of three hundred). Same author twice. |
| 10 Pelopidas not a boeotarch | confirmed | ok | Plutarch, *Pelopidas* 23.4. |
| 11 Epaminondas in command | confirmed | ok | Diodorus 15.52.1 (general, with six boeotarchs as advisers); Pausanias 9.13.6-7. Xenophon does not name him. |
| 19 and 20 Cavalry first; Spartan horse beaten and thrown back into its own infantry | confirmed | ok | Xenophon 6.4: the Spartan horse was "speedily worsted" and in flight "became involved with their own heavy infantry". Single source. |
| 21 Oblique advance, elite wing forward | confirmed | ok | Diodorus 15.55.2 (the bravest on one wing, the weakest told to withdraw, "oblique formation"); Plutarch, *Pelopidas* 23.1 (drawing the phalanx obliquely to the left). |
| 24-26 Cleombrotus's wounding, death and the fight over his body | confirmed | contradicted (event 5) | Xenophon 6.4: his men "brought him back alive". Diodorus 15.55.5-56.1: he died fighting, and the Spartans recovered the body before being forced back. Pausanias 9.13.10: he fell. Event 5 has him carried off *and then* fought over, which matches neither account. |
| 28 and 29 About 1,000 dead, 400 of 700 Spartiates | confirmed | overstated | Xenophon 6.4: "nearly a thousand" of the total *Lacedaemonian* troops. Pausanias 9.13.12: more than a thousand. Diodorus 15.56.4: more than four thousand. The game's "Spartan dead" should read "Lacedaemonian dead". |
| 30 Boeotian dead 47 to 300 | confirmed | ok | Pausanias 9.13.12 (47); Diodorus 15.56.4 (about 300). |
| 38 "does something no Greek commander has done" | corrected | contradicted | Thucydides 4.93.4: at Delium (424) the Thebans formed twenty-five shields deep. Diodorus 15.55.1 calls Epaminondas's arrangement only "unusual". A very deep Theban wing was not new. Fifty deep, combined with the refused wing, is what the sources single out. The ledger's [UNVERIFIED] should become [DEBATED] or a note saying the claim is contradicted. |
| 39 "For a generation no one has beaten Sparta in open battle" | confirmed | contradicted | The ledger already tagged this [DEBATED] and cited Tegyra and Lechaeum; the raw text strengthens it. Plutarch, *Pelopidas* 16-17: at Tegyra (375) the Sacred Band routed a larger Lacedaemonian force; Plutarch calls it a prelude to Leuctra and says such a defeat had never happened before. The Lechaeum incident (390) is also a Spartan defeat. Pelopidas 23.4: the rout at Leuctra was such "as had never before been seen". The game can say Leuctra was the first great defeat of a full Spartan army, but not that no one had beaten Sparta for a generation. |
| 58 Xenophon "6.4.1-15" | unverifiable | ok | The Gutenberg Dakyns text has no section numbers. The events sit in the right part of 6.4, before the Jason passage (which the Loeb note dates to 6.4.20-26). |

Also confirmed: row 1 (Plutarch, *Pelopidas* 20.1, as printed: 2,000 men-at-arms and 1,000 horse); row 3 (Diodorus 15.52.2, "not more than six thousand"); row 47 (Xenophon: a trench in front of the camp, pitched "on a somewhat steep incline"); row 32 (Diodorus 15.54.5 brings Jason before the battle with 1,500 foot and 500 horse; the Loeb note says Xenophon puts him after). Diodorus 15.55.1 also puts Archidamus on the field as a wing commander, which reinforces row 33's [DEBATED].

### 4b. Sentences with no ledger row, and tagging problems

- All briefing and summary sentences have rows. "Theban column ... fifty deep (Epaminondas)" in the unit name is covered by row 6.
- Row 34 (year 371) is [INFERENCE] here, [UNVERIFIED] for Cannae and [ATTESTED] for Thermopylae and Marathon on similar evidence. This is inconsistent (see Section 5).
- Rows 2, 6 and 29 are single-source numbers that the game states without attribution ("fifty ranks deep", "four hundred of them"). The text should say "according to Xenophon".

### 4c. Arithmetic

All sums check out. Boeotians: 3,000 + 300 + 3 x 1,200 + 2 x 350 = 7,600. Spartan side: 1,050 + 975 + 4 x 975 + 375 + 2 x 375 = 7,050. The game therefore makes the Spartan side *smaller* than the Theban one, while its sources line says "about 11,000" and every source (Diodorus 15.53.2-3: the Boeotians are astounded at the size of the Spartan army, which outnumbers them "many times", the latter phrase as quoted by the ledger) has Sparta larger. The permille arithmetic in rows 52-53 is right: 1,000 / 11,000 = 91, 1,000 / 7,050 = 142, 47 / 7,000 = 7 and 300 / 7,600 = 39.

---

## 5. Cross-ledger findings

- **The year is tagged four different ways for the same kind of evidence:** Cannae [UNVERIFIED], Thermopylae [ATTESTED], Marathon [ATTESTED], Leuctra [INFERENCE]. In every case the BC year is a modern conversion that no primary text read here states. Recommend one rule: [INFERENCE] ("modern chronology, not in the ancient text"). The game can keep the years; they are not in serious dispute.
- **Single-primary numbers stated flatly in player text:** Thermopylae's four days and 10,000 Immortals; Marathon's seven ships and 6,400; Leuctra's fifty deep, 700 and 400. Each should carry "according to Herodotus" or "according to Xenophon" where it appears in player-facing text, or the ledger should say why it does not need to.
- **Tag formatting:** the Thermopylae ledger writes tags without brackets (`ATTESTED` rather than `[ATTESTED]`). This is cosmetic, but it breaks any script that counts `[ATTESTED]`.

## 6. Statements that could read as taking sides, or that present a scenario choice as history (listed neutrally)

National or ethnic framing:
1. Thermopylae briefing, "the largest army the world has seen": a Greek boast (Herodotus 7.20, Diodorus 11.3-5) given in the narrator's voice.
2. Marathon briefing, "the best archers in the world": an unsourced superlative about one side.
3. Thermopylae, the unit name "Imperial levies" with morale 55, and the levies driven by whips: the whips are sourced (Herodotus 7.223), but a low-morale, whipped Persian mass can read as a Greek stereotype. Herodotus 7.211 and 8.15 also show Persian troops attacking repeatedly.
4. Thermopylae JSON note, "the Thebans surrendered": this states Herodotus's version (7.233) of an episode that Plutarch (*Malice* 31-33) accuses Herodotus of distorting out of hostility to Thebes. The historySummary handles it well ("whether willingly is disputed"); the note does not.
5. Cannae, "his weakest troops, the Gauls and Spaniards": the sources (Polybius 3.115, Livy 22.47) call the formation thin, not the peoples weak. As written, it ranks ethnic contingents.
6. Thermopylae briefing, "an hour for Greece to arm its ships": treats "Greece" as one state acting with a plan. Diodorus 11.3 (section not confirmed) lists many Greek peoples who sided with Persia.
7. Marathon briefing, "to punish Athens": the Persian aim as the Greek sources give it (Herodotus 6.94 "enslave"; Nepos 4.1 and Plutarch, *Aristides* 5.1 call it a pretext). It would be neutral if attributed.

Religious content: none of the four game texts states a religious claim as fact. Thermopylae event 7 ("reads death in the sacrifices") and the Xerxes anecdote are already framed as reported events. The Leuctra omens (Xenophon 6.4; the Leuctra maidens) are not used by the game.

Scenario choices presented as history:
1. Marathon event 5, "as Miltiades planned" (Herodotus 6.111 says it "happened").
2. Marathon briefing, "If the centre breaks first, the army is lost" (contradicted by Herodotus 6.113).
3. Cannae map hills at the south edge (contradicted by Polybius 3.110.2, "flat and treeless").
4. Leuctra objective "Reach the Spartan camp": the Thebans did not take the camp. Xenophon 6.4 has them set up a trophy and return the dead under truce.
5. Thermopylae event 5, "Hydarnes sets out with the Immortals": an inference from Herodotus 7.83 and 7.215, not stated by him.
6. Leuctra unit totals (7,050 against 7,600): they invert the historical odds without saying so.

---

## 7. Proposed wording changes (exact old text -> new text), most important first

These are proposals only; the owner or the App dev session applies them.

### Priority 1: contradicted by a primary source read in raw text

1. **Thermopylae, historySummary**
   - Old: `The Persians had broken the position, but the delay let the Greek fleet withdraw intact, and it won at Salamis a few weeks later.`
   - New: `The Persians had forced the pass. The Greek fleet at Artemisium, which had fought on the same days and taken heavy damage, withdrew when the news arrived; later that year the Greeks won at sea off Salamis.`
2. **Thermopylae, briefing**
   - Old: `a pass barely wide enough for a few hundred men abreast`
   - New: `a pass that Herodotus says narrowed to the width of a single cart track`
3. **Leuctra, briefing**
   - Old: `For a generation no one has beaten Sparta in open battle.`
   - New: `Sparta's army is still thought unbeatable in a full pitched battle, though a few years earlier a small Theban force under Pelopidas defeated a larger Spartan detachment at Tegyra.`
4. **Leuctra, briefing**
   - Old: `The Theban general Epaminondas does something no Greek commander has done: he abandons the usual line, packs his best troops fifty ranks deep on the left`
   - New: `The Theban general Epaminondas tries something unusual: he abandons the usual line, packs his best troops on the left, at least fifty shields deep according to Xenophon`
5. **Cannae, Rome historical.note**
   - Old: `Of about 86,000, roughly 48,000-70,000 killed and most of the rest captured; perhaps 15,000 escaped.`
   - New: `Of about 86,000 (Polybius), roughly 48,000-70,000 were killed and many of the rest captured. Polybius says only about 3,400 escaped; Livy has about 10,000 survivors rallying at Canusium and Venusia.`
6. **Marathon, briefing**
   - Old: `If the wings win and turn inward, the Persians can be caught. If the centre breaks first, the army is lost.`
   - New: `If the wings win and turn inward, they can catch whatever breaks through the thin centre.`
7. **Marathon, event turn 5**
   - Old: `The Persians break the thin Athenian centre. On both wings the Athenians turn inward, as Miltiades planned.`
   - New: `The Persians break the thin Athenian centre. Victorious on both wings, the Athenians turn inward against them.`
8. **Thermopylae, event turn 7**
   - Old: `Dawn. The seer Megistias reads death in the sacrifices and deserters report the Persians on the heights.`
   - New: `Dawn. The seer Megistias has read death in the sacrifices, deserters came in during the night, and now the lookouts run down from the heights.`
9. **Leuctra, event turn 5**
   - Old: `King Cleombrotus is carried wounded from the line and dies. The Spartans fight on around his body, but the right wing is breaking.`
   - New: `King Cleombrotus falls, mortally wounded. The Spartans fight hard to recover him, but the right wing is breaking.`

### Priority 2: overstated, or a superlative given in the narrator's voice

10. **Cannae, briefing**
    - Old: `Apulia, 2 August 216 BC.`
    - New: `Apulia, 2 August 216 BC by the Roman calendar.`
11. **Cannae, briefing**
    - Old: `faces the largest army Rome has ever fielded`
    - New: `faces eight Roman legions and their allies, a force larger, says Polybius, than Rome had ever put into one field`
12. **Thermopylae, briefing**
    - Old: `King Xerxes of Persia has the largest army the world has seen, and has waited four days for the Greeks to go away.`
    - New: `King Xerxes of Persia leads an army the Greeks called the greatest ever gathered, and, says Herodotus, has waited four days for the Greeks to go away.`
13. **Marathon, briefing**
    - Old: `the Persians have twice their numbers and the best archers in the world. The Athenian generals have waited five days.`
    - New: `the Persians outnumber them, by how much the sources disagree, and are known for their archers. The Athenian generals have waited several days.`
14. **Marathon, event turn 1**
    - Old: `Nine thousand Athenians and a thousand Plataeans face a Persian army twice their size.`
    - New: `About nine thousand Athenians and a thousand Plataeans face a larger Persian army.`
    - Note: this also needs the owner's decision on the units, which sum to 7,000 Athenians.
15. **Cannae, historySummary**
    - Old: `Hannibal placed his weakest troops, the Gauls and Spaniards, in a crescent`
    - New: `Hannibal placed the Gauls and Spaniards in a thin crescent`
16. **Cannae, historySummary**
    - Old: `with his veteran African infantry held back on both wings`
    - New: `with his African infantry, armed with captured Roman equipment, held back on both wings`
17. **Cannae, historySummary**
    - Old: `Hasdrubal's heavy cavalry beat the Roman horse by the river, rode behind the Roman army to help the Numidians rout the allied cavalry, then fell on the legions from behind.`
    - New: `According to Polybius, Hasdrubal's Spanish and Gallic cavalry beat the Roman horse by the river, crossed to help the Numidians rout the allied cavalry, then fell on the legions from behind.`
18. **Cannae, event turn 1**
    - Old: `A hot south-easterly wind, the Volturnus, blows dust into Roman faces.`
    - New: `The wind the locals call the Volturnus blows dust off the parched plain into Roman faces.`
19. **Cannae, unit name**
    - Old: `Hasdrubal's Heavy Cavalry`
    - New: `Hasdrubal's Spanish and Gallic Cavalry`
20. **Leuctra, historySummary**
    - Old: `Xenophon counts about a thousand Spartan dead, four hundred of them full Spartiates out of seven hundred present.`
    - New: `Xenophon counts nearly a thousand Lacedaemonian dead, about four hundred of them full Spartiates out of seven hundred present; Diodorus gives over four thousand.`
21. **Leuctra, historySummary**
    - Old: `The Sacred Band and the deep Theban column drove into the Spartan right, where the king stood. Cleombrotus was wounded and died, and after a hard fight around his body the Spartans gave way.`
    - New: `The deep Theban column, and, Plutarch adds, the Sacred Band, drove into the Spartan right, where the king stood. Cleombrotus was mortally wounded; Diodorus describes a hard fight around his body before the Spartans gave way.`
22. **Marathon, historySummary**
    - Old: `The Athenians ran the last mile across the plain, losing few men to the arrows. The Persian centre, the best troops, broke the thin Athenian centre`
    - New: `The Athenians charged at a run across a gap Herodotus puts at no less than eight stades. The Persians and Sacae in the centre broke the thin Athenian centre`
23. **Marathon, historySummary**
    - Old: `but the army marched back in a day and found it guarded`
    - New: `but the army marched back the same day, says Plutarch, and reached the city first`
24. **Marathon, event turn 2**
    - Old: `The Athenians break into a run for the last mile, to cross the arrow-fire quickly. No Greek had ever charged Persians at a run.`
    - New: `The Athenians break into a run. Herodotus calls them the first Greeks he knew of to charge at a run.`
25. **Thermopylae, historySummary**
    - Old: `For two days the Medes, Cissians and the Immortals threw themselves at the Greek line`
    - New: `For two days the Persians, first the Medes and Cissians, then the Immortals, threw themselves at the Greek line`
26. **Thermopylae, briefing**
    - Old: `Every hour they hold the pass is an hour for Greece to arm its ships.`
    - New: `At sea, off Artemisium, the Greek fleet is fighting on the same days.`

### Priority 3: notes and sources fields

27. **Thermopylae, Greek historical.note**
    - Old: `the Thebans surrendered;`
    - New: `the Thebans, according to Herodotus, surrendered (Plutarch disputes his account);`
28. **Thermopylae, Greek historical.note**
    - Old: `All the Spartans and Thespians died;`
    - New: `Almost all the Spartans and Thespians died;`
    - Note: this follows the ledger's citation of Herodotus 7.229-231 (Aristodemus and Pantites); I did not re-read those chapters.
29. **Cannae, sources**
    - Old: `Livy, History of Rome (Ab Urbe Condita), Book 22, chapters 44-50`
    - New: `Livy, History of Rome (Ab Urbe Condita), Book 22, chapters 43-52`
    - Reason: the wind is in 22.43 and the 8,000 Carthaginian dead in 22.52.
30. **Cannae, sources**
    - Old: `Polybius, The Histories, Book 3, chapters 107-117`
    - New: `Polybius, The Histories, Book 3, chapters 107-117; Macrobius, Saturnalia 1.16.26 (the date); Appian, Hannibalic War 21-25`
31. **Marathon, sources**
    - Old: `Cornelius Nepos, Miltiades (a later account of the tactics and the felled trees)`
    - New: `Cornelius Nepos, Miltiades 4-5 (a later account of the tactics and of trees used to hinder the Persian cavalry)`
32. **Marathon, sources**
    - Old: `modern estimates run from 15,000 to 100,000`
    - New: `modern estimates run from about 20,000 to 100,000`
    - Reason: the lower bound comes from the ledger (Wikipedia, Hignett via Rhodes); I did not re-read it.
33. **Marathon, sources**
    - Old: `Pausanias, Description of Greece 1.32 (the marsh and the dead)`
    - New: `Pausanias, Description of Greece 1.32 (the marsh and the dead) and 10.20.2 (nine thousand Athenians)`
34. **Leuctra, sources**
    - Old: `the Spartan side about 11,000 including the Peloponnesian allies and cavalry`
    - New: `the Spartan side about 11,000 in modern estimates (the game's units total 7,050, pending an owner decision)`
35. **Leuctra, sources**
    - Old: `The low rise, the army positions and all strengths are scenario choices`
    - New: `The low rise's position, the army positions and all strengths are scenario choices (Xenophon puts the Theban camp on rising ground and the Spartan camp on a slope)`

36. **Thermopylae, sources**
    - Old: `Hydarnes' column is a detachment of the Immortals (Herodotus implies the whole corps; some modern writers think about 2,000).`
    - New: `Hydarnes' column is a detachment of the Immortals (Herodotus gives no number but names Hydarnes, who commanded the Immortals; Diodorus gives 20,000).`
37. **Marathon, sources**
    - Old: `Cavalry is omitted (the theory that the horse had re-embarked, Hammond).`
    - New: `Cavalry is omitted as a scenario choice. Nepos and Pausanias place Persian horse at Marathon; a modern theory, based on a late lexicon entry, holds that it had re-embarked.`

## 8. What is still unverified

- The Julian dates of all four battles, and the absolute BC years, from any primary source.
- Every modern scholar cited in the JSON `sources` lines (Goldsworthy, Cartledge, Lazenby, Fields, Wallace, Krentz, Sekunda, Hammond, Hanson, Buckler). Nothing in this review rests on them.
- Greek and Latin originals, except Livy 22.43 and 22.46 and the Macrobius and Gellius date passages. In particular:
  - Nepos, *Miltiades* 5.3: the trees reading (Watson's "strewed" against the ledger's OCR "sparse") could not be settled.
  - Livy 22.48: whether Hasdrubal himself charges the legions' rear could not be read in the Latin.
- Section numbers inside Xenophon, *Hellenica* 6.4 (the Gutenberg edition has none).
- The modern identification of the Volturnus as a south-easterly wind (Pliny and Seneca not read).
- Herodotus 7.229-232 (Spartan survivors), Diodorus 11.4.5 (300 Spartiates within 1,000), and Justin beyond 2.9: taken from the ledgers, not re-read.
- Ctesias, the Suda, and Plutarch's *Fabius*: not read by either the ledgers or this review.
- The Cannae "south-easterly" wind and the Marathon "five days": no ancient source found by either pass.
