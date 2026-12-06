# Independent adversarial review: vienna-1683 claim ledger

Procedure: `.claude/skills/battle-fact-check/SKILL.md`, step 5. Ledger reviewed: `wt-vienna/docs/battles/ledgers/vienna-1683.md` (80 rows, S1-S28, proposed player-facing text). Date: 2026-12-06. Reviewer: Claude Opus 5.5 (not the ledger's author). Nothing in the ledger or the repo was edited.

## Method

Every citation below was re-searched in the raw text files the author used (scratchpad `src/` and `tr/bel.txt`), with Read/Grep only. Chapter numbers for Malden come from the CHAPTER headings in `malden.txt` (IV = lines 1005-1389, V = 1390-1652, VI = 1653-1850, VII = 1851-2186). Belleten page numbers come from the running page headers in `bel.txt` (p. 1064 ends at line 866; p. 1065 begins at 868; p. 1081 at 1580; p. 1082 at 1624; p. 1083 at 1666; p. 1084 at 1708; p. 1085 at 1753; p. 1086 at 1797; p. 1087 at 1839). No source beyond those files was read.

Verdict key (same as `REVIEW.md`): **confirmed** = right as written; **corrected** = the tag, note or citation must change but the substance survives; **wrong** = tag or claim is false; **unverifiable** = I could not read the source needed. The **Game text** column judges the proposed player-facing text: ok / overstated / contradicted / one-sided / n/a.

---

## 1. Rows challenged (68 rows re-checked: all 38 [ATTESTED] rows and 30 others)

### 1a. [ATTESTED] rows (all 38 checked)

| Row | Verdict | Game text | Evidence and exact correction |
|---|---|---|---|
| 1 Sunday 12 Sept | confirmed (chapter fix) | ok | Dal l.126 "Sunday the twelfth of September"; Bel p.1083 "12 Eylül Pazar günü"; Malden's "Sunday, the 12th" is **ch. VI** l.1801 (also "Saturday, September 11", l.1791), not ch. VII as the row says (ch. VII l.1892-1893 has the date but not "Sunday"). Three lineages. |
| 2 Siege from 14 July; operations 17 July | confirmed | ok | Mal ch. IV l.1123-1139 (13 July cavalry, 14 July position, 16 July Leopoldstadt bridged, "investment ... now completed"); EnWP l.118 "arrived at Vienna on 14 July", l.125 "Siege operations started on 17 July". |
| 3 Battle NW of city, Kahlenberg | confirmed | n/a | Mal ch. V l.1613-1615; Bel p.1083 (10th/11th). |
| 4 Danube crossing at Tulln and Krems | confirmed | n/a | Mal ch. V l.1555-1556, l.1576-1579 (pontoons sank); EnWP l.140 (6 Sept, Tulln); Bel p.1082 l.1633-1635 (6-9 Sept, Tulln plain). Malden's 8 Sept is "concentration ... being completed" (l.1585), as stated. |
| 5 March 10th, ridge evening 11th | confirmed | ok | Mal ch. V l.1617; ch. VI l.1698-1703 (Saxons first, main body evening of 11th, guns abandoned); Bel p.1083 l.1680. |
| 6 Signals | confirmed | n/a | Mal ch. V l.1618-1622 (6th, rockets); EnWP l.214 (bonfires, Kulczycki); Bel p.1083 l.1683-1685. |
| 7 Poles right, Germans centre and left | confirmed (note) | n/a | SL l.246 "my right wing"; SL l.256 puts **Lorraine and the prince of Saxony** (not "the Germans" generally) "on the very end of the left wing". Mal ch. VI l.1779-1783. EnWP l.219 (Lorraine left), l.228 (Poles from the west). Note: Dal l.128-130 says the king "mixed his hussars, and other Polish troops among those of the Empire", and Malden's order of battle (ch. VI l.1763-1777) puts Austrian divisions in all three lines of the right wing. S10's clean "Poles right / Germans centre" is a simplification; label it [SCENARIO]. |
| 13 Commanders present | **corrected** | n/a | The note "EnWP infobox lists them" is false: the EnWP infobox (en_clean l.33) lists Sobieski, Jabłonowski, Sieniawski, Lorraine, Saxe-Lauenburg, John George III, Waldeck, Starhemberg, **not Max Emanuel and not Louis of Baden**. EnWP text names Louis William of Baden (l.232) and Max Emanuel only for later campaigns (l.269); DeWP infobox lists Max Emanuel. The tag survives (SL/Mal + EnWP text + DeWP). Replace the citation: "EnWP infobox (five of the seven) and text (Louis of Baden); DeWP infobox (Max Emanuel)". |
| 17 A great cavalry charge ended the battle | confirmed (citation fix) | overstated (see §4) | Mal ch. VII l.2031-2032 and fn 23 (SL); EnWP l.230; Bel p.1084 l.1739. Fix: Bel does **not** cite "the chronicler Terifatçıbaşı" for the centre breaking. "Terifatçıbaşı" is the pdf's loss of **Teşrifatçıbaşı**, an office (master of ceremonies), not a personal name; Bel cites him only for the image of the allies as "a black flood" (l.1734-1736). The wing/centre narrative is footnote 153 (Türkal, Yılmaz, İnan, Mustafa Nuri, Râşid, Kantemir, Jorga, Uzunçarşılı). Also: Malden says the charge was "German and Polish" cavalry; the history text should not make it Polish-only. |
| 20 Lithuanians absent | confirmed | n/a | SL l.320; EnWP l.120 (Sapieha); Mal ch. V l.1471-1473. |
| 21 About 150 Cossacks | confirmed | n/a | EnWP l.120 (1,200 recruited, about 150 marched); SL l.320; Mal ch. V l.1474-1476. |
| 25 Janissaries and siege guns kept in the trenches | confirmed | ok | SL l.239; Dal l.131-133 (same lineage); Mal ch. VII l.1873-1877, l.1946-1948; EnWP l.220. |
| 27 Tatars ineffective | confirmed | n/a | EnWP l.205, l.212; SL l.276; Bel p.1083 l.1670-1673 (35,000 Poles warning), p.1085 l.1772-1773. |
| 28 Khan = Murad Giray | confirmed | n/a | Bel p.1083 l.1672 ("Kırım Hanı Murad Giray"), p.1085 l.1776; EnWP infobox l.32; DeWP infobox. ES (ebsco l.118) indeed says Selim Giray. |
| 29 Wallachians abandoned the Brigittenau bridge (see also §1b) | n/a (DEBATED) | n/a | Listed here only for the page fix: EnWP l.219 (by midday) vs l.212 (joined the retreat after the charge), l.205 (vassals held retreat bridges): the internal contradiction is real. Bel's Apafi-at-the-Győr-bridge sentence (l.1763-1764) is on **p.1085**, not 1086. Verdict on the row: confirmed. |
| 30 Vizier commanded from the Türkenschanze | **corrected** | n/a | Only EnWP (l.225, l.228) puts the vizier at the Türkenschanze. Malden fn 20 (l.2167) identifies the *battery between Währing, Gersthof and Weinhaus* as the Türkenschanze; he never places the vizier there (his vizier stands where Maligni's mound overlooks him, l.2020-2021). Dal l.167-168: a red tent "at the head of his main body", unnamed. Bel p.1084 l.1740: he fell back "to his tent (otağ)". Split: "the vizier commanded from a forward post before the camp" [ATTESTED: Dal + EnWP]; "that post was the Türkenschanze" [UNVERIFIED, EnWP only]. |
| 36 Garrison close to collapse | confirmed (note) | ok | Mal ch. IV l.1237-1238 (5,000, more than a third of regulars), ch. VI l.1656-1657 ("a mere heap of ruins"); Bel p.1082 l.1628-1629 (6,000 dead; "could fall at any moment"); SL l.245 (five days). EnWP's "on the verge of defeat" (l.138) refers to **August**, before Bisamberg, not to September; its 12,000 is the infobox siege-casualty line (l.89), and its text says the 10,000 garrison and civilians lost "about half" (l.243). Reword the EnWP clause accordingly. |
| 38 Attack on Burg/Löwel bastions and Burg ravelin, west side | confirmed | ok | Mal ch. IV l.1141-1144 ("western and south-western face ... from the Scottish gate to the Burg bastion"), l.1210-1212; EnWP l.144; DeWP; SL l.245. **S16 contradicts this row** (see §3). |
| 39 Starhemberg commanded; "no time to be lost" | corrected (split) | n/a | "Starhemberg commanded the garrison": [ATTESTED] (SL l.256, Mal, EnWP l.103, Bel). The **message** is one lineage by the ledger's own note (Mal and Bel share the Thürheim/Schimmer line): mark that part [UNVERIFIED], as for row 51. Location: Malden quotes it twice, as the postscript of the **27 August** despatch (ch. IV l.1318-1320) and as "the last despairing message" brought by a swimmer (ch. V l.1627-1629); Bel p.1083 l.1682-1683. Add "ch. IV" and note Malden's two placings. |
| 40 Garrison sallied on the evening of the 12th | confirmed (citation fix) | ok | Mal ch. VII l.2088-2091 (at seven); EnWP l.230. **Drop SL**: SL l.240 says "even the townspeople have come out" to dismantle tents over "two nights and a day"; that is plundering after the battle, not a sortie. |
| 42 Ottoman dawn attack | confirmed | ok | Dal l.125-128; EnWP l.219 (4 a.m.); Mal ch. VII l.1897-1899 says only that Lorraine "was engaged" soon after daybreak after the Ottomans pushed outposts forward (Malden does not say who attacked first). |
| 43 Nussdorf and Heiligenstadt taken | confirmed (detail) | ok | Mal ch. VII l.1921-1952; EnWP l.219. Malden has one counter-attack "in three columns" (l.1924), then a pursuit after Croÿ's repulse, then "a third time" (l.1938): "three counter-attacks" is a fair reading but say "repeated counter-attacks". Croÿ wounded / brother killed is also in SL l.269-271 ("Prince de Croy fell, [his] brother has been shot"), so it is SL/Mal lineage, not Malden alone. |
| 46 Döbling cleared; Währing redoubt taken | corrected | n/a | Döbling: Mal l.2003-2004 + EnWP l.225 (5 p.m.). **The capture of the Währing redoubt is Malden only** (l.2004-2006); EnWP says only that Imperial forces "closed in on" the Türkenschanze (l.225). Note that in the row; S15's objective "take the Währing redoubt (Türkenschanze)" rests on Malden plus Malden's own fn 20 identification. |
| 47 Vizier pulled infantry from trenches at midday | corrected (narrow) | n/a | EnWP l.220 says only "launched counterattacks with most of his forces". "From the trenches", "at midday" and "against the Poles" come from Mal ch. VII l.1989-1993 and SL l.246, one lineage. Narrow the [ATTESTED] part to "the vizier committed most of his force to counter-attacks"; the specifics are [UNVERIFIED]. |
| 48 Bavarians **and Saxons** under Waldeck steadied the Poles | **wrong (tag)** | n/a | One lineage: Mal ch. VII l.1994-1997 + SL l.246 are the SL/Mal lineage by the ledger's own rule. No EnWP, Bel or DeWP support. Malden says Waldeck moved up "his **Bavarians**"; the Saxons were clearing Döbling on the left (l.2003-2004). Correct to: "Waldeck brought the Bavarians from the centre to steady the Polish right" [UNVERIFIED, one lineage]. |
| 49 Dawn to dusk | confirmed | n/a | Dal l.143; Mal ch. VII l.2060-2061; EnWP l.219, l.232. |
| 50 Limited pursuit | confirmed | n/a | Mal ch. VII l.2076-2088; SL l.276; EnWP l.262. |
| 51 Captives killed, "most of them women and children" | **wrong (tag), corrected (wording)** | contradicted (timing) | One lineage (SL l.240-242, Mal ch. VII l.2120-2123, Dal silent). The ledger itself says so and keeps [ATTESTED] "because the primary eyewitness letter states it": that breaks the rule stated in "Independence of sources". Tag: [UNVERIFIED] (single lineage, primary witness), or ask the owner for an explicit exception. Wording: SL says "especially women and commoners"; Malden "men, women, and children, but for the most part of women". Use "many of them women". **Timing**: Malden says the vizier ordered the massacre **before the battle** (l.2121); SL gives no hour. The history text's "killed that night" is unsupported for the captives. |
| 52 Janissaries in the trenches killed | **wrong (tag)** | ok if attributed | SL l.239; Mal ch. VII l.2088-2091; Dal l.160 ("The night was spent in slaughter") is the same lineage. [UNVERIFIED], one lineage. Malden's time is "at seven" (evening). |
| 53 Vizier's tents with baths, gardens, fountains | **wrong (tag)** | n/a | SL l.244, Dal l.206-209, Mal ch. VII l.2111-2114: all three are the one SL lineage. [UNVERIFIED]; harmless as it is unused. |
| 60 Executed Belgrade 25 Dec 1683, strangled | confirmed (page fix) | overstated (see §4) | EnWP l.256; KM l.91; ES l.121; Bel. **Bel page is 1086, not 1087** (the sentence is at l.1829, before the p.1087 header at l.1839). |
| 62 Never besieged again; Karlowitz 1699 | confirmed | ok | EnWP l.254, l.262, l.269; ES l.123-124; Mal ch. VII l.2057-2059 (says no such expedition "was sent forth ... again"). |
| 63 Neither commander died | confirmed | n/a | |
| 64 Authorised against Győr and Komárom; vizier aimed at Vienna | confirmed | ok | EnWP l.114; ES l.111 (says the objectives were "rumored"); Bel p.1064 l.842-844. KM l.87, l.89: sultan unaware; Bel p.1064 l.847-848: vizier held the sultan's hatt giving full authority. |
| 66 No general assault; Janissaries complained | confirmed (note to add) | n/a | Bel p.1081 l.1591-1602; Mal ch. IV l.1340-1344, l.1358-1365. **Add**: Bel l.1597-1598 gives the vizier's own stated reason, that he did not want to go against an (unspecified) order of the Sultan, before the "one claim" about the treasure; and l.1601-1602 says it was then decided to take the city by capitulation (*vire*). That is the Ottoman-side explanation and belongs in the row for balance. |
| 68 Crossings and defiles not contested | confirmed (page fix) | n/a | Mal ch. V l.1423-1426; EnWP l.212. **Bel page is 1085** (l.1772-1773, the Khan blamed for not stopping the Polish passage), not 1083. |
| 71 Broken ground | confirmed | n/a | Mal ch. VII l.1856-1860; ch. VI l.1753-1755; DeWP "leicht hügeligen Ebene". |
| 72 Villages | corrected | n/a | EnWP names Nussdorf, Heiligenstadt, Unter-/Oberdöbling and Gersthof (l.219, l.223, l.225) but **not Währing**. Währing is Malden only. |
| 78 Treaty 31 March / 1 April 1683 | **wrong (tag)** | n/a | EnWP gives only "the 1683 Treaty of Warsaw" (l.116); its "31 March" (l.118) is the date an **Ottoman declaration reached Vienna**, not the treaty. The date rests on PlWP alone (pl_clean l.29). [UNVERIFIED] for the day; [ATTESTED] only for "1683". |

All other [ATTESTED] rows (none further) were checked; their cited locations say what the row claims.

### 1b. Other rows checked (DEBATED / UNVERIFIED)

| Row | Verdict | Game text | Evidence and exact correction |
|---|---|---|---|
| 8 Relief army total | confirmed (location fix) | ok | 85,400 / 46,700 / 38,700 / 168 guns are ch. VI l.1784-1786; **"77,000 available" and "85,000" are ch. V** l.1559-1563. Podhorodecki sum 74,000 is right. Note: Şakul's infobox parts (18,500 + 28,500 + 18,000 + 5,000) sum to **70,000**, while EnWP's text gives Şakul's total as 65,000 (l.205); state both. |
| 9 Poles | confirmed | n/a | Mal ch. V l.1560-1561; EnWP infobox l.52, l.57, l.67, text l.205. |
| 10 Contingents | confirmed (gap) | n/a | EnWP l.49-67; Mal fn 19 (Thürheim + SL). Şakul's **5,000 Hungarians** (l.53) are in no row and not in S3. |
| 11 Guns | confirmed (location) | n/a | 168 is ch. V l.1563 and ch. VI l.1786 (not VII); "few fired", Kouski: ch. VI l.1704-1710. |
| 22 Ottoman strength | **corrected** | n/a | Misreading of SL. SL l.240 (translation): "In my estimate there were three times a hundred thousand of them, not counting the Tatars; **others** reckon the tents alone to be three times a hundred thousand and assume ... three men to a tent ... Myself, I reckon the number of tents to be a hundred thousand at least." So in SL the 300,000 is Sobieski's own estimate of men, and the three-per-tent arithmetic belongs to "others" and is applied to 300,000 tents. The 100,000-tents-times-three reading is **Dal's** alone (l.136-142); Malden (ch. VI l.1724-1725) gives "one hundred thousand tents and three hundred thousand men" side by side without the arithmetic. Fix the row and Weakest claim 2 ("Sobieski's own '300,000' counts tents"): say "the 300,000 is Sobieski's estimate of men; Dalairac explains it as 100,000 tents at three men each; the translations differ". Also: EnWP l.105 gives a different set (28,400 or about 50,000 "during the siege"; campaign 90,000 with 35,000 at Győr and 50,000 at Vienna) not in the row; DeWP infobox gives about 100,000. |
| 23 48,544 siege dead | confirmed | n/a | EnWP l.203: parts 10,000 + 12,000 + 16,000 + 6,000 + 2,000 + 2,000 = 48,000, as the ledger says. Add: the infobox (l.77-82) lists only five parts (no provincial sipahis) = **46,000**, and calls them "combatants" although the text calls beldars "non-combatant helpers". Malden's 48,500 is fn 17 (ch. VI), no breakdown. |
| 26 Vizier threw his army at the Polish right | corrected | n/a | Add the sides in Bel p.1084 l.1736-1739: İbrahim Pasha held the Ottoman **right** wing and gave way quickly; Hüseyin Pasha, beylerbey of Damascus, held the **left** and resisted briefly. Bel does not add "of Buda" at this point (his identity is inferred from p.1082/1085). Add Dal l.170-173: the vizier attacked "the wing of the Imperialists" and the king brought troops "of his left wing" to it, which contradicts SL's "my right wing" inside the SL lineage. |
| 31 How the vizier left | confirmed (detail) | n/a | Bel p.1084-85 l.1740-1756: the two men are **the Sipahi Agha (Sipahiler Ağası) Osman Ağa and Amca Hasan Ağa**; "household officers" is loose. Page 1084-85, not 1085. |
| 32 Banner to Rome | confirmed | n/a | SL l.219; Mal ch. VII l.2101-2103; Bel l.1742-1755 (Sancak-ı Şerif); PlWP l.33. |
| 33 Spoils | confirmed | n/a | Mal l.2098-2101 also gives "five million pounds of powder" (add to the powder note). EnWP l.136 (130 + 19). |
| 34 Garrison | confirmed | n/a | Mal ch. IV l.1094-1096, l.1230; EnWP l.39-44, l.125, l.243; KM l.87. |
| 35 Garrison artillery | **corrected (upgrade)** | n/a | Malden's 321 is only the Imperial arsenal's share; **fn 8 (l.1377) adds 42 guns and 8 howitzers from the city arsenal, total 371**, which matches EnWP's 370 (l.125, l.136). Two lineages agree on about 370; only the EnWP infobox's 312/141 differs. Tag can become [ATTESTED] "about 370". |
| 37 Mines, ravelin date | confirmed | n/a | Mal ch. VI l.1658-1663 (3, 4, 6 Sept); Bel p.1082 l.1630-1631 (4 and 6 Sept); DeWP (6 Sept, Löwelbastei); EnWP l.144 (ravelin **8 September**), l.220 (ten mines). All figures exist as cited. |
| 44 Midday lull | confirmed (note) | n/a | Mal ch. VII l.1963-1967. EnWP is not silent: "The German forces **resumed** the offensive on the left front at 3:30 pm" (l.225) implies a pause on the left. Still one lineage for the Poles eating. |
| 45 Polish right "late" | confirmed (location) | n/a | "A two days' affair" is Malden quoting **the 3 a.m. letter of 12 Sept in ch. VI** (l.1801-1815), not ch. VII. The ledger says the 3 a.m. letter was not read; it was read through Malden's paraphrase. |
| 54 Vizier-Khan exchange | confirmed | n/a | SL l.276; Dal l.191-200 (via deserters and renegades); Mal fn 24 (attendants). |
| 55 Venimus, vidimus | confirmed | n/a | EnWP l.232; absent from SL. |
| 56 Relief casualties | confirmed (attribution) | ok | EnWP l.243: "approximately 3,500 dead and wounded, including 1,300 Poles" is not explicitly Podhorodecki's (the 15,000 in the previous clause is); Tucker 4,500 is explicit. PlWP l.35, DeWP. |
| 57 Ottoman casualties | confirmed | ok | EnWP l.86, l.243; PlWP l.35; DeWP. |
| 61 Ibrahim Pasha executed, Khan deposed | confirmed (add who) | n/a | Bel p.1085 l.1763-1776: both on **the vizier's** order at Győr after 14 Sept (Ibrahim had fled first to Győr; the Khan refused to appear; Hacı Giray appointed). Footnote 154 cites Türkal, Yılmaz, Râşid, Mustafa Nuri, Kantemir. |
| 65 27 June council at İstolni Belgrad | **corrected** | overstated | "İstolni Belgrad" (pdf: "stol-ni-Belgrad", l.840-841) is the Ottoman name of **Székesfehérvár** (Stuhlweissenberg): reading right. But **who advised what is wrong**: at the council only the **Crimean Khan** spoke against; he proposed taking Győr and Komárom, raiding, and leaving Vienna "to the next year" (p.1065 l.873-876). Sarı Hüseyin Pasha answered "the order is yours, the service ours" (l.871-872). The Buda governor **Arnavud İbrahim Pasha was not invited to the council** ("bu meclise davet etmediği", l.879); the vizier asked him separately and he too opposed, arguing the two castles should come first (fn 72). **Thököly's** objection (that Vienna was "the fortress of Christendom"; postpone) is reported without placing it at the council (l.883-885). Bel also says the decision "had in fact long been taken" (l.888). Rewrite: "At a war council at Székesfehérvár on 27 June Kara Mustafa proposed Vienna; the Khan argued for Győr and Komárom first and Vienna the next year. The Buda governor İbrahim Pasha (consulted separately) and Thököly also opposed." Citation: fn 71 also cites Mehtap Yılmaz. |
| 67 Pashas advised lifting the siege | corrected | ok | Bel p.1082-83 l.1642-1669: İbrahim Pasha (Budin beylerbeyi) advised lifting the siege at once and marching on the enemy; "**apart from a few pashas, the other pashas** made the same request" (l.1645-1646), not "several other pashas". The vizier's stated reasons (effort spent, the dead unavenged, morale) should be in the note. Kantemir pp. 58-63 + Göker İnan (fn 146): right. Mal ch. VI l.1671-1673 (Pasha of Pesth, Wien, "Wienersberg"): right. |
| 69 Vizier dismissed warnings | confirmed | n/a | Bel p.1083 l.1670-1679: "three-four thousand Poles and five-ten thousand Germans"; fn 147 cites Türkal, Mustafa Nuri Paşa, Uğur Demir and Wheatcroft (not only Türkal and Wheatcroft). |
| 73-75 Fronts, distances | confirmed | n/a | Mal ch. VII l.1854-1855 (4 miles from the left wing), l.1864-1871; ch. VI l.1759-1761 (half a Polish mile = 1.75 miles = 2.8 km); ch. V l.1604-1605 (900 feet). |
| 76 Ottoman Danube flank "left" vs "right" | **corrected (resolve)** | n/a | Not a real dispute: Malden (l.1866-1867 "Their right rested upon the Danube") and **DeWP** ("Karl V. von Lothringen zerschlug den schwachen rechten Flügel der Osmanen"; Lorraine fought on the Danube side) agree. EnWP mirrors the whole field consistently: it also has the Poles advance "on the Ottoman **right** flank" (l.223). Tag [ATTESTED]: the Ottoman right was on the Danube; note EnWP's mirrored usage. |
| 79 "Holy League" | corrected | n/a | "Not in any source read" is false. Malden ch. II (l.590-596) uses "the 'Holy League' against the Turks" for the 1683 alliance, and his chronology (l.140) lists "1683. League of the Empire, Poland and the Pope". EnWP l.116 has an alliance with "Poland, Venice and Pope Innocent XI" before the siege. The recommendation (avoid the label) can stand, but the row should read [DEBATED]: Malden uses the term loosely for 1683; the formal league of 1684 is from memory, unsourced. |
| 80 Mass on 8 Sept | confirmed (page) | n/a | Mal ch. V l.1585-1590 and fn 15 (l.1643-1648). Bel's dawn blessing at the Leopoldsberg starts on p.**1083** (l.1695-1696) and runs to 1084. |

---

## 2. Re-search of every quoted phrase and figure

Found as cited: 85,400; 46,700; 38,700; 168 guns; 77,000; "more than twenty-six thousand"; 168,000 muster roll ("certainly exceeds the truth"); 48,500 (Mal fn 17); 48,544 (EnWP); 321 guns (Mal ch. IV); 370 / 312 / 141 (EnWP); 3 Sept (Mal) and 8 Sept (EnWP) ravelin; 4 and 6 Sept mines (Mal, Bel); 27 June council (Bel p.1064); 25 Dec execution (EnWP, KM, ES, Bel); 24,700 / 16,000 / 8,700 / 15,000 / 10,000 garrison; 28,400 to 50,000; 90,000 Kunitz; 120,000 and 156 guns; 30,000 in castles; 18,000 horse / 3,000 hussars; 120 hussars; 4 a.m., 3:30, 4, 5, 6 p.m.; 6,000 dead in the fortress (Bel); 80,000 foot and 40,000 horse (Bel); 35,000 Poles (Bel); "no time to be lost"; "two days' affair"; "a mere heap of ruins"; "fourteen or fifteen hours"; "all, absolutely all his army"; "killed whomever they could"; "five days"; "one horse"; "Mohammedan war banner"; "listened to me".

Misattributed or wrong:

| Item | Problem |
|---|---|
| Row 22 / Weakest 2: SL "counting 100,000 tents at three men each" | SL attributes the three-per-tent method to "others" and to 300,000 tents; the 100,000 x 3 reading is Dal's (Malden gives both numbers without the arithmetic). |
| Row 29: Bel p.1086 (Apafi at the Győr bridge) | p.1085 (l.1763-1764). |
| Row 1: "Mal ch. VII (date and 'Sunday')" | "Sunday" is ch. VI l.1801. |
| Row 13: "EnWP infobox lists them" | Infobox lacks Max Emanuel and Louis of Baden. |
| Row 78: EnWP for 31 March | EnWP's 31 March is an Ottoman declaration, not the treaty. |
| Row 17: "citing the chronicler Terifatçıbaşı" | Teşrifatçıbaşı is an office; cited for imagery only. |
| Row 65: Ibrahim Pasha and Thököly at the council | İbrahim not invited; Thököly not placed at the council. |
| Row 67: "several other pashas" | Bel: all but a few. |
| Row 60: Bel p.1087 | p.1086. |
| Row 68: Bel p.1083 | p.1085. |
| Row 80: Bel p.1084 | p.1083-84. |
| Row 8: "Mal ch. VI ... 77,000" | ch. V. |
| Row 11: "Mal ch. VI-VII: 168" | ch. V-VI. |
| Row 45: "Mal ch. VII ... 'a two days' affair'" | ch. VI (3 a.m. letter). |
| Row 39: "Mal ch. V-VI" | also ch. IV (27 Aug despatch). |
| Row 40: SL townspeople | Not a sortie. |
| Row 48: "and Saxons" | Malden: Bavarians only. |
| Row 72: EnWP for Währing | Not in EnWP. |
| Row 79: "Not in any source read" | Malden uses "Holy League". |
| Row 36: EnWP "on the verge of defeat" | Refers to August. |

No figure was found to be invented.

---

## 3. Scenario decisions: missing rows, arithmetic, contradictions, design-as-history

**Arithmetic (all checked, all correct):** S3 24,000 + 18,000 + 9,000 + 10,000 + 9,000 = 70,000. S4 40,000 + 12,000 + 6,000 + 3,000 = 61,000. Podhorodecki 74,000. S8 4,200/70,000 = 60 permille; 3,500 and 5,000 give 50 and 71; 15,000/52,000 = 288; 8,000 and 25,000 give 154 and 481. S1 13 x 11 hexes x 750 m = 9.75 x 8.25 km; 4 miles = 6.4 km. S2 ten 90-minute turns, 04:00 to 19:00, and the turn windows listed are right.

**Inconsistencies in the arithmetic's basis:**
- S8 computes the Ottoman 300 permille on **52,000** (field + trench) while S4 puts **61,000** on the map. 300 permille of 61,000 is 18,300. Say which force the target counts, and make S28 match.
- S8 measures the relief side as "killed and wounded" (row 56) and the Ottoman side as "dead and captured" (row 57). Use one definition, or say they differ.

**Contradictions with the ledger:**
- **S16** puts the Burg and Löbel bastions and the Burg ravelin "on the north-west corner". Row 38 says the city's west; Malden ch. IV l.1141-1144 says the approaches enveloped "the western and south-western face ... from the Scottish gate to the Burg bastion", with the vizier's tents opposite the Burg bastion in St Ulrich (l.1130-1131). Correct S16 to "west / south-west face".
- **S20** "Historical default: held until the end" conflicts with row 47 (infantry brought from the trenches at midday, Mal l.1990). Say "partly released at midday; the elite stayed (rows 25, 47)".
- **S27** cites "Row 62 (much of the army reached Győr)"; row 62 says nothing about Győr. A row is missing (below).
- **S4** places 3,000 vassals on the map; row 29 (EnWP l.205) says the Transylvanian, Wallachian and Moldavian vassals held bridges on retreat routes and did not take part. Mark the vassal unit [SCENARIO] and say so.
- **S10** Poles cleanly on the right: Dal l.128-130 (hussars "mixed" among the Empire's troops) and Malden's order of battle (Austrian divisions in the right wing) say otherwise. Fine as a design choice; label it.
- **S15** Nussdorf and Heiligenstadt "by turn 5" (ends 11:30); Malden says noon (inside T6). Design choice; say it is earlier than history.

**Missing rows:**
1. **Ottoman retreat and survival** (basis for S27): Bel p.1085 l.1763-1764 (vizier at the Győr plain 14 Sept); DeWP (rallied part of his troops beyond the Schwechat and led them to Győr); Mal ch. VII l.2051-2052 (fugitives to "their army that lay before Raab"); PlWP l.35 ("a large part of the Turkish army managed to escape"); ES l.121 ("much of his army was intact"). Several lineages: [ATTESTED] for "a large part of the army escaped toward Győr".
2. **Tatar strength**: EnWP l.212 gives the Khan's force as 30,000-40,000; EnWP l.118 argues Crimea could field about 18,000 at most; EnWP table l.177 has 50,000. S4's 6,000 needs this row to show why it is "deliberately low".
3. **Hungarian contingent** (Şakul 5,000, EnWP l.53): neither in a row nor in S3.
4. **German/Imperial cavalry in the final charge**: Mal l.2031-2032 ("German and Polish"), l.2036-2037 (German cuirassiers); EnWP l.230 (one of four contingents from the Empire). Needed for neutral history text.
5. **Earlier killing of prisoners**: Bel p.1081 l.1582-1584 (150 prisoners killed before the Leylek tent in July on the vizier's order). Not for the game; record it so the "two killings" policy is a deliberate choice with all known events on the table.
6. Row 16's woods: the history text says the Polish cavalry "came out of the woods" but does not cite row 16; EnWP l.228 ("emerged from a nearby forest") + Malden make that part two-lineage. Split row 16: woods [ATTESTED], Dornbach [UNVERIFIED].

**Design choice presented as history:** none serious. S12, S14, S24 and S26 are labelled. Two small ones: S21's bolded "historical default" ("Press the siege to take a bastion before the relief army arrives") describes an August policy in a one-day scenario; Bel l.1601-1602 says the policy was to take the city by capitulation. Write "historical default: no general assault; city to be taken by capitulation (row 66)". S23's bolded "Accept the relief army's descent in the open" omits that the vizier did throw up "some slight works towards the Kahlenberg" (Mal ch. VI l.1674-1675).

---

## 4. Proposed player-facing text

| Clause | Verdict | Fix |
|---|---|---|
| Relief briefing: "estimated at 65,000 to 80,000", "30,000 to 50,000 in the field" | ok | |
| Ottoman briefing: "reported by Ottoman chroniclers and modern historians" | overstated | No chronicler was read; the council rests on one modern article. Say "according to a modern Turkish study that draws on Ottoman chroniclers". |
| Ottoman briefing: "In June your council debated whether to go for Vienna" | ok after row 65 fix | |
| History: "a large cavalry charge, led by Sobieski with the hussars" | one-sided | Malden (German and Polish) and EnWP (an Imperial contingent) put German cavalry in the charge. Say "a combined charge of Polish and Imperial cavalry, led by Sobieski with the Polish hussars at its head". |
| History: "Captives in the camp and the Janissaries left in the trenches were killed that night." | contradicted (captives' timing), one lineage | Malden says the captives were killed on the vizier's order **before** the battle; SL gives no hour. Both facts are SL/Mal lineage only. The passive voice also hides who killed whom, which reads as evasive. Suggested (actors named in both clauses): "According to Sobieski's letter, Ottoman troops killed many of the captives in the camp, many of them women, before abandoning it, and the relief troops and the garrison killed the Janissaries left in the trenches that evening." (SL l.240: "they killed whomever they could"; Mal l.2088-2091 for the trenches.) |
| History: "executed ... on the sultan's order" | overstated against row 60's own [DEBATED] | Either drop "on the sultan's order", or change row 60 to say the sultan's order has three sources (KM, ES, Bel) against EnWP's "Janissary Agha" and tag that part [ATTESTED]. |
| History: Ottoman losses 8,000-20,000 dead; relief 3,500-5,000 | ok | |
| History: Karlowitz 1699; never besieged again | ok | |

Neutrality of the ledger's own wording is good: "Ottoman army", "relief army", no "infidel" or "Turks" as a label in the scenario or proposed text. The only imbalance is the Polish-only charge above and the missing Ottoman stated reason in row 66.

---

## 5. Sign-off count after this review

If all corrections are taken: rows 48, 51, 52, 53, 78 move from [ATTESTED] to [UNVERIFIED]; rows 30, 39 and 47 are split or narrowed (their one-lineage specifics become [UNVERIFIED]); rows 35 and 76 move up to [ATTESTED]; row 79 moves to [DEBATED]. The counts in the sign-off sheet (38 / 24 / 18 = 80, which are correct for the ledger as written) must then be recomputed.

## 6. Not verified by this reviewer

The Wilanów translation against the Polish original (the 300,000 / tents sentence is the point to check there); any Ottoman chronicle; Thürheim, Kantemir, Şakul, Podhorodecki, Tucker; the EnWP reference list. The PlWP fragments were too thin to test beyond the lines cited.
