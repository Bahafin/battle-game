# Claim ledger: Battle of Waterloo (waterloo)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. **There is no `Assets/Game/Resources/Battles/waterloo.json` yet.** The scenario does not exist, so this ledger has no briefing, historySummary or unit data to audit. It does three things instead: (a) it checks the historical claims in `docs/battles/waterloo-1815-research.md` against sources actually read, (b) it records which numbers and times the future scenario can safely use, and (c) it lists the scenario decisions (map, sides, deployments, objectives, scripted Prussian arrival, the Imperial Guard attack, what is scaled) as `[SCENARIO]` items so none of them is ever shown as history. "Where in the game" below therefore points to the research sheet section or to the proposed scenario item. Nothing in the repo outside this file was edited.

Date of check: 2026-12-06. Checked by: Claude Sonnet 5.5, with one advisor consult (Claude Opus-class reviewer) on source independence and on which conflicts matter. The adversarial pass at the end is a self-review of the same model plus mechanical re-greps of every quoted phrase and figure against the saved text files; it is **not** an independent reviewer, and the sign-off sheet says so.

## What was read

The earlier research sheet read no primary source and no book. Now read in full or by section, as raw text (not a summary):

- **Wellington's Waterloo despatch** to Bathurst, 19 June 1815, as printed in the *London Gazette Extraordinary* of 22 June 1815. Read in full. Wikisource, "A Sketch of the Battle of Waterloo/Despatch from field-marshal the duke of Wellington to earl Bathurst" (a reprint of the Gazette text, with typos).
- **The Prussian official report**, "Marshal Blucher's Official Report ... subscribed by General Gneisenau", same Wikisource work. Read from the start of 17 June to the end (the battle section in full).
- **Siborne**, *The Waterloo Campaign, 1815*, Project Gutenberg #58268 (a later, abridged edition; the editor omits the appendix of returns, so Siborne's own returns tables are not here). The full table of contents with its chapter summaries was read, plus the passages searched below. Not read cover to cover (1.5 MB).
- **Ropes**, *The Campaign of Waterloo* (3rd ed., US, 1892), Project Gutenberg #56995. The battle chapter (chapter XVI) was read in full, the strength passage and footnotes, and several searches. Ropes takes his order of battle from Siborne and from Charras, Damitz and the French *Documents inédits*; for numbers he is not independent of Siborne.
- **English Wikipedia** *Battle of Waterloo*: the plain-text extract (98,000 characters, which stops before the last part of the article) and the **infobox wikitext** (with its footnotes naming Clodfelter, Barbero, Hofschröer, Bodart, Chesney, Hamilton-Williams). **French Wikipedia** *Bataille de Waterloo*: infobox wikitext only (names Logie 2003 and Robin 2004).

Not read (named only as footnotes on Wikipedia pages): Barbero, Clodfelter, Hofschröer, Chesney, Bodart, Logie, Robin, Hamilton-Williams, Adkin, Houssaye, Charras, Chandler, Weller, Uffindell, Corum, Clark-Kennedy, Wood, Müffling. I cite them only as "per en/fr Wikipedia infobox/text", never as read. Mercer's journal (Gutenberg #75872) was downloaded but not used.

## Source independence (read before trusting a tag)

- The despatch (Wellington) and the Prussian report (Gneisenau) are the two genuine, mutually independent primaries. Both are self-serving victory reports; neither gives a casualty count (the despatch says "immense"). Siborne reprints the despatch text, so he is **not** a second witness to it.
- **Siborne and Ropes are one lineage for strengths**: Ropes's allied total (67,661, 156 guns) is Siborne's table, and his French total (71,947, 246 guns) is footnoted to Siborne. Charras's 72,447 men and 240 guns is a separate lineage but I saw it only quoted in a Ropes footnote. Clodfelter's 67,661 (per the Wikipedia footnote) is very likely the same lineage. So allied strength has effectively **one** independent source plus the 74,326 figure whose origin I could not see.
- Ropes and Siborne are independent as narrators of the day (Ropes argues from French and allied witnesses), so times and sequence can reach `[ATTESTED]` when both agree and a primary or Wikipedia text confirms.
- English Wikipedia's text draws on books I did not open; it counts as one modern secondary source.

Source keys: **Desp** (despatch), **Gneis** (Prussian report), **Sib** (Siborne, with "ToC" where only the chapter summary was read), **Ropes**, **EnWP** (text), **EnWP-IB** / **FrWP-IB** (infoboxes).

## Sign-off sheet

| Tag | Count |
|---|---|
| ATTESTED | 37 |
| DEBATED | 23 |
| INFERENCE | 3 |
| SCENARIO | 38 |
| UNVERIFIED | 12 |

(Machine-counted from the 80 ledger rows plus the 31 scenario-decision items, which are all [SCENARIO]. A row with two tags counts under each, so the total is 113, not 111.)

**Five weakest claims:**
1. **Allied army size (about 68,000 vs 74,326).** The 67,661 figure is Siborne's table, copied by Ropes and, by the look of the footnote, by Clodfelter. That is one source. The 74,326 figure in the Wikipedia body adds staff and engineers by its own wording, but I could not see where it comes from. The 17,000 men at Halle appear only in English Wikipedia, and Ropes never mentions Halle.
2. **Casualties.** No primary gives a count. French killed and wounded run from 25,000 (Clodfelter, Barbero via the English infobox) to about 23,000 plus 8,000-10,000 prisoners (Logie via the French infobox); the Prussian report claims two thirds of the army. Allied and Prussian figures differ by thousands between the two infoboxes. All of this rests on infobox footnotes I could not open.
3. **Time of La Haye Sainte's fall.** Ropes puts it shortly before 4 pm, before the cavalry charges; Siborne's order of events puts it after about six. The research sheet's "mid-to-late afternoon" and the brief's "about 18:00" cannot both be right. It decides when the allied centre becomes vulnerable, which is the key turn in the scenario.
4. **Composition of the Imperial Guard attack.** English Wikipedia says five Middle Guard battalions led and three Old Guard stayed in reserve. Ropes says eight battalions, the 3rd and 4th Grenadiers (Old Guard) and 3rd and 4th Chasseurs (Middle Guard), about 3,000 men under Friant. The sheet's "Old Guard attack" wording is therefore not safe; the scenario should say "Imperial Guard".
5. **Arrival time of Zieten's corps.** English Wikipedia says about 18:00; Gneisenau and Ropes put its first column at Smohain or Papelotte around 19:30. The sheet scheduled it for 18:00. The scripted Prussian arrival is the central design choice and one of its two clocks is contradicted by the primary source.

**What was NOT verified (plain words):**
- No modern book was read. All Wikipedia-listed scholars (Barbero, Adkin, Hofschröer, Chandler and others) are known only through Wikipedia footnotes.
- The Prussian IV Corps strength ("about 30,000") was not found in any text read. Gneisenau says only that two brigades attacked first.
- Siborne's returns and appendix are missing from the edition read. No Waterloo-day casualty return of any army was seen. All casualty numbers come from infobox footnotes.
- The Halle detachment, the 400-man La Haye Sainte garrison, "Legros with an axe", the 5,000 / 12,700 Hougoumont casualty split and the 9,000 cavalry in 67 squadrons are each one English Wikipedia statement.
- Distances (valley width, hex scale) were not checked against a map or survey. Only the order of features (ridge, valley, roads, farms) is attested.
- The wider Wikipedia article was read only to character 98,000 of the extract; it was not re-read in full here.
- No French primary (Napoleon's own accounts, Ney's report, Soult, Drouot) was read. The French view comes through Ropes and Siborne.

**Recommended wording for the future briefing / history text:**
- Say "Wellington's despatch dates the first French attack on Hougoumont to about ten o'clock; most modern accounts say about half-past eleven." Do not give a single start time as fact.
- Say "Imperial Guard", not "Old Guard", for the last attack. Say the Guard's attack was repulsed, not that the Old Guard was.
- Give the strengths as "about 68,000 (Wellington) and about 72,000 (Napoleon), with about 50,000 Prussians" and say they differ by source; do not show 74,326 or 74,500 as the real figure.
- Do not say Plancenoit "changed hands five times". Say "was fought over in repeated attacks".
- Give casualties as "roughly 17,000 (Anglo-allied), 7,000 (Prussian) and 25,000 or more (French), plus thousands taken prisoner"; say all are estimates.
- Say the Prussians' arrival began around half-past four (Bülow) and their main weight reached the field's left around half-past seven (Zieten), and that Wellington's own despatch called Bülow's move "a most decisive one".
- Do not state that Napoleon was ill, or that the Guard's repulse was the sole cause of the rout. Neither is in a source read.

**Owner decision needed** (every one is a design choice, not history):
1. **Clock.** Turn 1 = 11:30 (Siborne, Ropes) rather than about 10:00 (Wellington, Gneisenau)? Recommended: 11:30, with the sources line saying so.
2. **Zieten's arrival turn.** Recommended: first Prussian elements turn 10 (about 18:15), main body turn 11 (about 19:00). See Scenario table.
3. **Guard attack turn and name.** Recommended: turn 11, called "the Imperial Guard attack".
4. **La Haye Sainte falls** around turn 7 (about 16:00, Ropes) or turn 9 (about 18:00, Siborne's order)? Recommended: it may fall from turn 6 once its garrison has run short of ammunition; do not script a fall time.
5. **Whether the Prussians are scored.** Recommended: the player commands Wellington's army alone; Prussians are scripted and not scored, as the research sheet suggests.
6. **Unit scale versus the frontage cap.** S3 keeps 1 man = 1 strength point and S4 asks for 9-12 units a side, which makes an average unit about 5,700-7,500 men (68,000 / 12 to 72,000 / 9.6). The research sheet mentions a 5,000-man frontage cap per unit (from the Leuctra sheet), not confirmed here. Nearly every unit would exceed it. Options: scale strengths down; use about 14-16 units a side; or confirm the cap with the engine owner. This ledger does not choose.
7. **Hougoumont garrison size**: no source gives one; see S12 and row 73.

## Ledger

| # | Claim | Where in the game | Value | Tag | Sources (location, what it says) | Notes |
|---|---|---|---|---|---|---|
| 1 | Battle fought 18 June 1815 | research §0; future briefing | 18 June 1815 | [ATTESTED] | Desp: dated 19 June, the French collected "yesterday morning". Gneis: heading "BATTLE OF THE 18TH". Sib and Ropes: 18 June. | Two primaries, independent. |
| 2 | Wellington's position: Mont-Saint-Jean ridge south of the village of Waterloo | research §3 | ridge | [ATTESTED] | Desp: position "in front of Waterloo" crossing the Charleroi and Nivelles roads. Gneis: heights of Mont St. Jean. EnWP: low ridge south of Waterloo. | Two primaries. |
| 3 | Wellington had reconnoitred the position the previous year | research §3 | | [UNVERIFIED] | EnWP only ("reconnoitred the previous year"). Ropes (fn 688-689) says the plan was an engineer's sketch of the position, drawn up earlier. | Not needed in game text. Skip it. |
| 4 | Anglo-allied army: 67,661 men, 156 guns (49,608 infantry, 12,408 cavalry, 5,645 artillery) | research §2.1 | "about 68,000", 156 guns | [DEBATED] | Ropes (strength passage, fn 692): 67,661 and 156 guns, the table by nation. Sib (table): same total and gun count; infantry printed as 49,411 in the table, 49,608 in Ropes. EnWP-IB: about 68,000 (Hamilton-Williams, Hofschröer citing Siborne) and a note that Clodfelter gives 67,661. EnWP text: 74,326 (53,607 foot, 13,400 horse, 5,596 gunners, 156 guns "plus engineers and staff"). | One lineage (Siborne) for 67,661. The 74,326 does not reconcile with its own components: 53,607 + 13,400 + 5,596 = 72,603 (my arithmetic, [INFERENCE]), still about 4,900 above 67,661, and I could not see where the rest or the total comes from. Both agree on 156 guns. Game value is a scenario choice (row 70). |
| 5 | Composition of the allied army by nation | research §2.1 | British + KGL 29,815; Hanoverian 11,220; Brunswick 5,962; Nassau 2,880; Dutch-Belgian 17,784 | [DEBATED] | Ropes (fn 692, table) and Sib (table): the figures at left, total 67,661. EnWP text: 27,985 British, 7,686 KGL, 21,035 Dutch-Belgian and Nassau, 11,496 Hanoverian (percentages given) under the 74,326 total. EnWP-IB: 31,000 British, 17,000 Dutch-Belgian, 11,000 Hanoverian, 6,000 Brunswick, 3,000 Nassau. | The British share is 29,815 (Siborne) vs 35,671 (EnWP text). Round "about 40% British, with KGL and Hanoverians a quarter more." Siborne lineage only. |
| 6 | 17,000 allied troops were left at Halle and not present | research §2.1 | not in game | [UNVERIFIED] | EnWP text only (a further 17,000 troops "at Halle, 8 miles (13 km) away to the west", mostly Dutch under Prince Frederick). Ropes: no mention found. Desp: no mention. | One source. The sheet's inference that Halle explains 68,000 vs 74,326 does not hold: the gap is 74,326 - 67,661 = 6,665, not 17,000. Drop the inference. |
| 7 | French army: about 72,000 men, 246 guns (48,950 infantry, 15,765 cavalry, 7,232 artillery) | research §2.2 | "about 72,000", about 250 guns | [DEBATED] | Ropes: 71,947 (48,950 / 15,765 / 7,232) and 246 guns, footnoted to Siborne vol. 1 p. 461; fn 700 adds Charras: 72,447 men and 240 guns. EnWP-IB: 72,000-73,000 (Clodfelter 71,947; Bodart 72,000; Hofschröer 73,000), 246-252 guns. EnWP text: 74,500 (54,014 infantry, 15,830 cavalry, 8,775 artillery), 254 guns; those three components sum to 78,619 (my arithmetic, [INFERENCE]), so that source does not agree with its own total. FrWP-IB: 58,650 infantry, 15,765 cavalry, 252 guns. | Siborne/Ropes/Clodfelter likely one lineage; Charras separate. Range 71,947-74,500; 240-254 guns. |
| 8 | French left wing under Ney, right under Grouchy, reserve under Napoleon | research §2.2 | | [ATTESTED] | EnWP text (division of the army into wings and reserve); Ropes (Ney commands the attack on Wellington; Napoleon directs Lobau and the Guard against the Prussians). | |
| 9 | Grouchy's separate force, about 33,000, was at Wavre and did not reach the field | research §2.2 | absent | [ATTESTED] (absence) / [UNVERIFIED] (33,000) | Desp: the 3rd and 4th corps had been "sent to observe" Blücher. Gneis: Thielmann's 3rd Corps attacked at Wavre by a considerable French corps (news about six o'clock). EnWP text: 33,000 under Grouchy. | The figure 33,000 is EnWP alone. The absence is two primaries. |
| 10 | Prussian army that reached the field: about 48,000-50,000 with 126 guns | research §2.3 | "about 50,000" | [DEBATED] | EnWP text: 50,000 arriving, 48,000 in action (two and a half corps). EnWP-IB: 50,000 (Chesney), 45,000 with 44 guns in action (Clodfelter), 52,300 (Bodart); 126 guns (Bowden). FrWP-IB: 50,000 (Robin). Gneis: gives no figure for its own force. | The 126 guns is the whole army, not the guns in action (44, Clodfelter). |
| 11 | Prussian IV Corps (Bülow) about 30,000 | research §2.3 | | [UNVERIFIED] | Not found in any text read. Gneis: only two brigades and a cavalry corps went in first. Sib ToC: "Relative strength of Bülow's and Lobau's forces" (p. 497), body not read. | Do not use 30,000. |
| 12 | Gneisenau's own numbers: allies "about 80,000", French "above 130,000" | none | not used | [DEBATED] | Gneis (the 18th, first paragraph). | A contemporary claim far above every order of battle (68,000 and 72,000). Record it, do not use it as an estimate. |
| 13 | The allied army was weaker in quality: many inexperienced, many foreign troops | research §2.1 | | [DEBATED] | EnWP text: Wellington called it "an infamous army, very weak and ill-equipped"; Barbero (via EnWP) disputes that the mix mattered under fire. Ropes: the Duke "placed no great reliance" on some foreign troops and mixed them among British and KGL. | Do not give foreign units a flat quality malus without saying it is a scenario choice. |
| 14 | Command casualties on the allied side: Picton killed, Ponsonby killed, Uxbridge and Orange wounded, De Lancey killed | research §2.1; objective note | | [ATTESTED] | Desp (body and postscript): Picton fell leading a bayonet charge; Uxbridge wounded by almost the last shot; Orange shot through the shoulder; Ponsonby reported killed; De Lancey killed by a cannon shot. Sib ToC: Picton's death, Uxbridge falls. | Primary. |
| 15 | Napoleon was in the field; Ney led the assault on Wellington while Napoleon dealt with the Prussians | research §2.2, §4.2 | | [ATTESTED] | Ropes (chapter XVI): Napoleon left the conduct to Ney because Bülow occupied him. Sib ToC: Napoleon in detail on the Prussian side. EnWP text. | Napoleon's illness appears in no source read: do not state it. |
| 16 | Blücher, Bülow, Zieten, Pirch commanded the Prussians on the field | research §2.3 | | [ATTESTED] | Gneis (the 18th): Bülow's 4th Corps, Pirch's part of the 2nd, Zieten's 1st. Desp names Bülow and Blücher. | |
| 17 | Allied line: right at Merbe Braine, left at Tier la Haye, across the Charleroi and Nivelles roads | research §3 | | [ATTESTED] | Desp: "right thrown back to a ravine near Merbe Braine ... left extended to a height above the hamlet Tier la Haye". Gneis: right wing at Braine-Lalleud, centre near Mont St. Jean. | Primary. |
| 18 | Hougoumont stood in front of the allied right centre; held by a detachment of Byng's Guards brigade | research §3 | strongpoint | [ATTESTED] | Desp: "in front of the right centre ... a detachment from general Byng's brigade of guards". Sib ToC: Light Companies of the 1st Brigade of Guards, Coldstream companies, 3rd Guards companies. EnWP: four light companies of Guards plus Hanoverian Jäger and Nassau in the wood. | |
| 19 | Hougoumont was held all day, the house burned | research §3 | | [ATTESTED] | Desp: "maintained throughout the day". Sib ToC: château set on fire by the French. | The chapel surviving: EnWP only. |
| 20 | A French soldier named Legros broke the north gate with an axe | research §3 | not needed | [UNVERIFIED] | EnWP only. Sib ToC: the French force "the great Gate; which, however, is soon closed". | The gate episode is attested; the name is not. |
| 21 | La Haye Sainte lay in front of the left centre, held by a KGL light battalion under Major Baring | research §3 | strongpoint | [ATTESTED] | Desp: "in front of the left centre, we occupied the farm of La Haie Sainte"; "the light battalion of the legion". Ropes (fn at the position passage): "a battalion of the King's German Legion under Major Baring". Sib: "Major Baring's detachment". | |
| 22 | La Haye Sainte garrison about 400 | research §3 | | [UNVERIFIED] | EnWP only. | |
| 23 | La Haye Sainte fell because the garrison ran out of ammunition | research §4.2 | scripted event | [ATTESTED] | Desp: the light battalion "had expended all its ammunition". Sib: Baring's repeated requests for ammunition unmet. | Two independent. |
| 24 | The Ohain road along the ridge crest was a sunken lane | research §3 | cavalry penalty hexes | [ATTESTED] | EnWP: "a deep sunken lane" along the crest. Sib (Ompteda's charge): a "narrow sunken road" crossed. Ropes calls the ridge road "the Wavre road". | Name differs by author; sunken in at least part. Sunk along its whole length is not established. |
| 25 | Papelotte, La Haye and Smohain were held on the allied left by Dutch-Belgian and Nassau troops | research §3 | strongpoint cluster | [ATTESTED] | Ropes: Bernhard of Saxe-Weimar's brigade held Smohain, Papelotte and La Haye. Sib ToC: troops in Smohain, La Haye, Papelotte. EnWP: Papelotte fortified, Nassau garrison. Desp: Tier la Haye held. | |
| 26 | The Brussels-Charleroi road ran through the centre; La Belle Alliance stood on it on the French ridge | research §3 | road line | [ATTESTED] | Gneis: La Belle Alliance in the middle of the French position on the height. Ropes: La Haye Sainte on the turnpike. | |
| 27 | Plancenoit lay behind the French right | research §3 | | [ATTESTED] | Gneis: the village "which he had on his rear". Sib ToC: Bülow's attacks on Planchenoit. | |
| 28 | The Prussians came by the defile of St. Lambert and the Wood of Paris, slowly | research §2.3 | | [ATTESTED] | Gneis: difficulties of the St. Lambert passage delayed the march. Sib ToC: 15th and 16th Brigades reached the Wood of Paris. | |
| 29 | Heavy rain the night before made the ground soft | research §3 | mud | [ATTESTED] | Ropes (chapter XVI, rain passage): rain until about eight or nine. EnWP: mud and rain. | |
| 30 | Wellington used the reverse slope to shelter his infantry | research §4.2 | | [ATTESTED] | Ropes: English infantry on the reverse of the slope. EnWP: reverse slope defence. | |
| 31 | Start time of the battle | research §4.1 | turn 1 | [DEBATED] | Desp: "about ten o'clock" the attack on Hougoumont began. Gneis: "about ten o'clock in the morning". Sib ToC: "about half past eleven". Ropes: Napoleon dictated the plan before eleven; Reille ordered at 11.30. EnWP: both times. | Primaries earlier; two later authors 11:30. |
| 32 | Napoleon delayed the start because of the soft ground | research §4.1 | | [DEBATED] | Ropes: Drouot advised delaying two to three hours; Napoleon yielded and set the main attack for about one o'clock; Ropes says the rain stopped by eight, so he could have begun by nine. EnWP: delay because of mud. | Whether the delay was needed is disputed. |
| 33 | The attack on Hougoumont was meant as a diversion | research §4.2 | | [ATTESTED] | Ropes: "intended only as a diversion". EnWP text: the same. | |
| 34 | Troops used at Hougoumont: 14,000 French, 12,000 Allied | research §3 | | [DEBATED] | EnWP text: 33 battalions (14,000) and 21 battalions (12,000) over the afternoon. EnWP-IB (Clodfelter): 12,700 French engaged, 5,000 lost; British and Hanoverian 2,200 engaged, 847 lost. Ropes: II Corps about 12,000 foot, "not more than half" used there. | Totals depend on counting relief units. |
| 35 | Grand Battery: about 80 guns | research §4.2 | | [DEBATED] | Ropes: seventy-eight guns, firing about an hour and a half before 1:30. EnWP text: 80 guns, opening 11:50 (Hill) or noon-13:30. | 78-80 guns. |
| 36 | D'Erlon's attack at about 13:30, about 14,000 men in four columns | research §4.2 | turn 3 | [ATTESTED] (time) / [UNVERIFIED] (14,000) | Ropes: "At half-past one Napoleon ordered d'Erlon forward", four columns in échelon. EnWP text: 13:30, about 14,000 men on a 1,000 m front. Sib ToC: the grand attack. | Time: two sources. The 14,000 is EnWP alone. |
| 37 | The columns were exceptionally deep and unwieldy | research §4.2 | deep-column penalty | [UNVERIFIED] | Ropes: 24-27 ranks, "unwieldy", exceptional. No second source read for the formation. | Single source. |
| 38 | Heavy cavalry (Union and Household Brigades) charged d'Erlon's columns; two eagles captured; Ponsonby killed | research §4.2 | one-time charge event | [ATTESTED] | Desp: Somerset's and Ponsonby's brigades charged, "an eagle" taken; Ponsonby killed (postscript). Desp's closing "two eagles". Sib ToC: eagles of the 45th and 105th. Ropes: two eagles. | The tally of eagles (two) is agreed by Ropes and Sib. |
| 39 | The heavy cavalry were disorganised after the charge and took heavy loss | research §4.2 | disorder 2 turns | [ATTESTED] | Sib ToC: "Disordered state of the two British Cavalry Brigades" (one entry) and, separately, that the cavalry sustained "a heavy loss". Ropes: "very severely handled on returning". | Whether they were "destroyed" is [DEBATED] (EnWP cites Chandler et al. vs Clark-Kennedy and Wood, not read). |
| 40 | Heavy-cavalry strengths and losses: 2,651 on paper, about 2,000; 1,205 men and 1,303 horses lost | research §4.2 | | [UNVERIFIED] | EnWP text only ("official" figures; Barbero estimate). | |
| 41 | Ney's massed cavalry attack came between about four and six | research §4.2 | turns 7-9 | [DEBATED] | Ropes: "from 4 to 6 P.M." the divisions of Milhaud, Lefebvre-Desnoëttes, Kellermann and Guyot. EnWP: from a little before 16:00. Sib ToC: after the Hougoumont fire and before La Haye Sainte falls. | Start about 16:00; end 18:00 or so. |
| 42 | The cavalry attack had no infantry support, and failed to break a square | research §4.2 | | [ATTESTED] | Ropes: made "with cavalry alone"; "they had not broken a single square". Desp: attacks "uniformly unsuccessful". EnWP: same. | |
| 43 | About 9,000 French cavalry in 67 squadrons | research §4.2 | | [UNVERIFIED] | EnWP text only. Ropes names four divisions with no total. | |
| 44 | Napoleon thought the charge premature and did not stop it; the Guard cavalry went in without his order | research §4.2 | | [ATTESTED] | Ropes: it was "his own opinion"; Guyot's division went in "without his orders" (Heymès denies Ney ordered it). EnWP: "an hour too soon". | |
| 45 | La Haye Sainte fell at about 16:00 / about 18:00 | research §4.2 | turns 7-9 | [DEBATED] | Ropes (fn 712): taken "shortly before 4 P.M."; placed before the cavalry attacks. Sib ToC: falls after the cavalry attacks; the narrative at "about six o'clock" still has it held. Desp: carried "in one of these" attacks, no time. | Two hours apart. The brief's "about 18:00" matches Siborne's order. |
| 46 | Bülow's two brigades began their attack at about 16:30 | research §2.3, §4.2 | turn 7 | [ATTESTED] | Gneis: "half-past four o'clock ... two brigades of the 4th corps" attacked. Sib ToC: "half past four o'clock". Ropes: IVth Corps "moved out about 4.30 P.M." EnWP: 16:30. | Four sources; primary agrees. |
| 47 | Napoleon sent Lobau's corps against Bülow and the Young Guard into Plancenoit | research §4.2 | | [ATTESTED] | Sib ToC. Ropes: Young Guard, eight battalions, 24 guns. EnWP: all eight Young Guard battalions. | |
| 48 | Plancenoit changed hands "five times" | research §3 | | [UNVERIFIED] | EnWP (the sheet's own claim, not found again in the extract). Sib ToC: Prussians driven out twice, then a third attack. Gneis: carried "after several bloody attacks". | Do not state a count. |
| 49 | Old/Middle Guard battalions sent to retake Plancenoit | research §4.2 | | [DEBATED] | EnWP: two battalions. Ropes: three battalions of the Old and Middle Guard. Sib ToC: two Old Guard battalions, then another under Pelet. | Two to three. |
| 50 | Prussians continued after hearing Thielmann was attacked at Wavre | research §4.3 | | [ATTESTED] | Gneis: news "towards six o'clock"; Blücher not deterred. Sib ToC: "about six o'clock". | |
| 51 | Zieten's corps reached the allied left at about 18:00 / about 19:30 | research §2.3, §4.2 | turn 10-11 | [DEBATED] | EnWP text: Zieten's I Corps engaged "about 18:00"; by 19:30 the French right was bent back. Gneis: "half an hour past seven ... first column of general Ziethen arrived ... near the village of Smonhen". Ropes: the van reached Papelotte "about 7.30 P.M." Sib ToC: the advanced guard joins the allied left during the Guard attack. | The primary is later than the sheet. |
| 52 | Blücher had promised Wellington support | research §2.3 | | [ATTESTED] | Desp: "promised me ... he would support me with one or more corps". Gneis: promised "to come with his whole army". | Independent. |
| 53 | Wellington's despatch calls Bülow's operation "a most decisive one" | research §5 | | [ATTESTED] | Desp, in the closing paragraphs. | Wellington's own wording. Quote is five words. |
| 54 | The Prussian role was necessary to the result | research §5 | | [DEBATED] | Desp (above) and Ropes ("necessity of Blücher's support", citing Shaw-Kennedy) say yes. Hofschröer, Parkinson, Steele (via EnWP) are not read. | The scenario script must keep the arrival, see Scenario decisions. |
| 55 | The Imperial Guard's last attack came at about 19:00-19:30 | research §4.2 | turn 11 | [DEBATED] | Desp: the cavalry and infantry effort "about seven in the evening". Ropes: Guard handed over to Ney about 7 pm. EnWP: about 19:30. Sib narrative: the Guard's repulse is followed by Adam's brigade near La Belle Alliance at about 8:15. | 19:00-19:30; end of the repulse by about 20:00. |
| 56 | Composition of the Guard attack | research §4.2 | | [DEBATED] | EnWP: five Middle Guard battalions, three Old Guard battalions in reserve, not the grenadiers or chasseurs of the Old Guard. Ropes: eight (perhaps six) battalions: 3rd and 4th Grenadiers (Old Guard) and 3rd and 4th Chasseurs (Middle Guard), about 3,000 men, under Friant. | The research sheet's "Old Guard attack" is a mis-label. Use "Imperial Guard". |
| 57 | Maitland's Guards, lying down, rose and fired on the advancing Guard | research §4.2 | | [ATTESTED] | Sib ToC: the leading column "completely defeated" by Maitland's brigade. EnWP text: 1,500 Guards lay down, rose, point-blank volleys. | The "1,500" is EnWP. |
| 58 | Colborne's 52nd struck the flank of the second column | research §4.2 | | [ATTESTED] | Sib ToC: second column "charged in flank by the 52nd Regiment". Ropes: Colborne's charge, the Guard broke. EnWP: 52nd, 150 lost. | |
| 59 | Chassé's Dutch-Belgian division advanced on his own initiative (EnWP) | research §4.2 | | [DEBATED] | EnWP: Chassé "on his own initiative"; artillery under Krahmer de Bichin. Ropes: Wellington ordered Chassé forward to a place behind the Guards earlier. Sib ToC: d'Aubremé's brigade took part. | Who ordered what is disputed. Avoid "initiative". |
| 60 | Wellington's army then advanced and the French broke | research §4.2 | | [ATTESTED] | Desp: "advanced the whole line of infantry ... the enemy fled in the utmost confusion". Gneis: "the whole English line advanced". | |
| 61 | Squares of the Guard covered the retreat | research §4.2 | | [ATTESTED] | Sib ToC: three squares of the Imperial Guard on the height; Napoleon takes shelter in one. EnWP text: four squares of the Old Guard. | Three or four. |
| 62 | Blücher and Wellington met near La Belle Alliance after dark | research §4.2 | | [ATTESTED] | Gneis: they met "in the dark" at La Belle Alliance. Desp: on the same road, Blücher assured pursuit. | |
| 63 | The pursuit lasted through the night, to Genappe | research §4.2 | | [ATTESTED] | Gneis: pursuit by moonlight, Genappe taken. Desp: continued "long after dark". | |
| 64 | Captured guns: 150 / about 300 / 220 | research §2.4 | | [DEBATED] | Desp: "as far as I could judge" 150 pieces left on the field, plus 60 more of the Guard at Genappe by Prussian report. Gneis: "about 300 cannon" taken so far. EnWP-IB: 220 guns lost (Clodfelter). EnWP text: 78 guns by evening. | Scopes differ (field, pursuit, whole campaign). |
| 65 | French killed and wounded about 25,000; about 8,000 captured; about 15,000 deserted | research §2.4 | | [DEBATED] | EnWP-IB: 25,000 killed or wounded (Clodfelter), 24,000-26,000 (Barbero); 8,000 captured; 15,000 deserted after the battle (Barbero). FrWP-IB (Logie 2003): about 5,000 dead, 18,000 wounded, 8,000-10,000 prisoners, 220 guns, 32,000 in all. Gneis: "two thirds" killed, wounded or prisoners. | 25,000-32,000 including prisoners; the Prussian claim is propaganda. |
| 66 | Anglo-allied losses about 17,000 (3,500 / 10,200 / 3,300) | research §2.4 | | [DEBATED] | EnWP-IB: 17,000 (Barbero). The infobox notes Clodfelter's component sum conflicts with his own total (15,596 vs 15,096). FrWP-IB (Logie): by contingent, British 1,747 dead, 4,923 wounded, 592 missing; KGL 362, 1,009, 218; Dutch-Belgian 352, 1,550, 1,228; Hanoverian 294, 1,028, 210; Brunswick 154, 456, 50; Nassau 254, 389 (no missing). | Sum of Logie's allied contingents: 14,816 (my arithmetic, row 71). |
| 67 | Prussian losses about 6,604-7,000 | research §2.4 | | [DEBATED] | EnWP-IB: 6,604 (Clodfelter) to 7,000 (Barbero); 1,144-1,200 killed, 4,155-4,400 wounded, 1,305-1,400 missing. FrWP-IB (Logie): 1,226 dead, 4,287 wounded, 1,373 missing = 6,886 (my sum). | |
| 68 | Spot figures: Young Guard 96% losses; Lobau's corps two-thirds destroyed | research §2.4 | | [UNVERIFIED] | EnWP text only. | Not needed. |
| 69 | Napoleon abdicated within days (22-24 June); surrendered to HMS Bellerophon on 15 July | research §4.3 | | [DEBATED] | EnWP text says "four days later" (22 June) and later "announced his second abdication on 24 June". Bellerophon 15 July: EnWP. | EnWP is inconsistent with itself. The sheet's "24 June" is one of two. Say "within a week". |
| 70 | The game's army sizes (when built) | scenario | e.g. allies ~68,000, French ~72,000 | [SCENARIO] | Rows 4, 7. | See Reconciliation. |
| 71 | Ratios: Anglo-allied loss 219-251 per mille; French 347-459 per mille | research §6.5 | lossPermille | [INFERENCE] | 14,816 / 67,661 = 219; 17,000 / 67,661 = 251; French 25,000 / 71,947 = 347; (25,000 + 8,000) / 71,947 = 459; 32,000 / 71,947 = 445. | Arithmetic from rows 4, 7, 65, 66. |
| 72 | Prussian loss per mille | research §6.5 | | [INFERENCE] | 6,604-7,000 over 45,000-50,000 = 132-156. | |
| 73 | Hougoumont garrison in the scenario | scenario | Guards, strong | [SCENARIO] | Row 18. | Garrison strength is not a number in any source read. |
| 74 | The cavalry charge bonus and then disorder | scenario | | [SCENARIO] | Rows 38-39. | Mechanic. |
| 75 | The deep-column penalty for d'Erlon's corps | scenario | | [SCENARIO] | Row 37, single source. | Treat as an optional modifier. |
| 76 | The Prussian arrival script | scenario | turns 7, 10, 11 (table under S18) | [SCENARIO] | Rows 46, 51. | See Scenario decisions. |
| 77 | The La Haye Sainte ammunition event | scenario | | [SCENARIO] | Rows 23, 45. | |
| 78 | The mud modifier for turns 1-2 | scenario | | [SCENARIO] | Rows 29, 32. | |
| 79 | Wellington did not know when the Prussians would reach him | scenario framing | | [INFERENCE] | Desp (a promise, "as might be necessary"); Sib ToC: Wellington sends Fremantle to the left "to seek for the Prussian forces expected". | Supports making the arrival a script the player cannot change. |
| 80 | The battle's winner: the Anglo-allied and Prussian armies | scenario | | [ATTESTED] | Desp and Gneis both claim victory over the French. | |

## Scenario decisions (all [SCENARIO])

Every item below is a design choice, not history. Historical data (with tags) sits in the right-hand column so the designer sees how far the choice departs from it.

### Sides and what the player commands
| # | Decision | Value | History beside it |
|---|---|---|---|
| S1 | The player commands Wellington's Anglo-allied army (turn-based, two sides: Allied and French). The Prussians are a scripted, uncontrolled force that reinforces the Allied side. | player = Wellington; French AI or second player | Wellington could not control the Prussian arrival (rows 52, 79). Do not make it optional or hasten it. |
| S2 | The same scenario can be played from the French side; then the Allies and Prussians are scripted. | | |
| S3 | Strength scale: about 1 man = 1 strength point, kept as the order-of-battle shares. | allies about 68,000; French about 72,000; Prussians in action about 45,000-50,000 | rows 4, 7, 10. Not 74,326 or 74,500: their components do not add up to their totals (rows 4, 7). |
| S4 | Unit = brigade or regiment cluster; about 9-12 units per side. | | The Ropes table gives nations by arm, not brigades; unit strengths must be built from a brigade-level order of battle not read here. |

### Map (about 13 x 11) and hex scale
| # | Decision | History beside it |
|---|---|---|
| S5 | North edge: the Mont-Saint-Jean ridge with the Ohain (Wavre) road as a hedge or sunken hex row; reverse-slope cover behind it. | rows 17, 24, 30 |
| S6 | Centre: the Brussels-Charleroi road runs north-south; La Haye Sainte is a strongpoint hex on it below the allied centre. | rows 21, 26 |
| S7 | West (allied right): Hougoumont strongpoint with orchard and wood hexes in front of the right centre. | row 18 |
| S8 | East (allied left): a Papelotte, La Haye, Smohain strongpoint cluster; the Prussian entry edge is the north-east or east. | row 25 |
| S9 | South: the French ridge with La Belle Alliance on the road; south-east: Plancenoit as the French right-rear objective. | rows 26, 27 |
| S10 | Distances are compressed: one hex about 200-250 m, so the valley is about 4-6 hexes wide. The real valley width and field length were **not** checked against a map. | EnWP front about 2.5 miles (row-less, single source). |
| S11 | A mud modifier on flat valley hexes for turns 1-2 slows cavalry and artillery. | rows 29, 32 |

### Deployments
| # | Decision | History beside it |
|---|---|---|
| S12 | Allies start on the ridge: right at Merbe Braine, left at Tier la Haye, Hougoumont and La Haye Sainte occupied, a brigade at Papelotte; reserves behind the ridge. | row 17 (Desp) |
| S13 | French start on the southern ridge, the Grand Battery in the centre, Reille's corps facing Hougoumont, d'Erlon's corps facing the allied left-centre, Lobau and the Guard in reserve. | rows 15, 35, 36 |
| S14 | The 17,000 at Halle and Grouchy's 33,000 are absent and not modelled. | rows 6, 9 |

### Objectives
| # | Decision | History beside it |
|---|---|---|
| S15 | French (attacker): break the allied centre and open the Brussels road, or drive the Allies off the ridge before the Prussians decide the battle; the clock is the Prussian arrival. Side goals: take Hougoumont; keep Plancenoit; keep the Guard above a floor. | History: Hougoumont held; La Haye Sainte fell; the Guard was repulsed (rows 19, 23, 56). |
| S16 | Allies (defender): hold the ridge to the last turn with the road line intact. Side goals: hold Hougoumont and La Haye Sainte (historically only Hougoumont held), keep infantry in squares during cavalry attacks, repel the Guard. | |
| S17 | Do not script the death of Wellington or Napoleon. Picton and Ponsonby died historically (row 14); a "named kill" rule is optional. | |

### The Prussian arrival (scripted event)
Clock: turn 1 = 11:30, 45 minutes per turn, 12 turns, ending about 20:30 (S27). Turn n begins at 11:30 + 45 (n - 1) minutes:

| Turn | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Clock | 11:30-12:15 | 12:15-13:00 | 13:00-13:45 | 13:45-14:30 | 14:30-15:15 | 15:15-16:00 | 16:00-16:45 | 16:45-17:30 | 17:30-18:15 | 18:15-19:00 | 19:00-19:45 | 19:45-20:30 |

| # | Event | Turn (clock) | Historical time beside it |
|---|---|---|---|
| S18 | Bülow's first two brigades appear on the French right (north-east or east edge) and attack toward Lobau and Plancenoit. | turn 7 (16:00-16:45) | about 16:30 (row 46, four sources) |
| S19 | The French may send Lobau's corps and the Young Guard to Plancenoit; the Prussian attack on the village is repeated, not a fixed count. | turns 7-9 | rows 47-49 |
| S20 | Zieten's first elements reach the allied left (Papelotte, Smohain). | turn 10 (18:15-19:00) | EnWP about 18:00; Gneis and Ropes about 19:30. A deliberate compromise. |
| S21 | Zieten's main body engages the French right and the allied left is relieved. | turn 11 (19:00-19:45) | Gneis and Ropes about 19:30 (row 51) |
| S22 | The Prussian pursuit joins the rout. | turns 11-12 | rows 62-63 |

The arrival turns cannot be moved by the player. If the owner prefers a stricter clock, use turn 7 for Bülow and turn 11 for Zieten and drop S20.

### The Imperial Guard attack
| # | Decision | History beside it |
|---|---|---|
| S23 | The French may order an "Imperial Guard attack" from turn 11 (19:00-19:45) against the allied centre-right, unless Plancenoit has fallen to the Prussians. The scenario does not say "Old Guard". | rows 55-56 (19:00-19:30; 5 vs 8 battalions) |
| S24 | If the attack is repulsed, a French rout check applies and the Allies may advance (Wellington's general advance). | rows 57-60 |
| S25 | The Guard's strength is a scenario unit strength of 2,500-4,000, in line with Ropes's "about 3,000", not the whole Imperial Guard of 24 battalions. | row 56 |

### What is scaled for play
| # | Item | Scaled how |
|---|---|---|
| S26 | Units per side | Brigade level, 9-12 units; real army had hundreds of battalions and squadrons. |
| S27 | Time | 45-minute turns; 12 turns cover about 9 hours; the real battle ran about ten hours; the pursuit and the night meeting are not played. |
| S28 | Distance | Compressed; see S10. |
| S29 | The artillery | The Grand Battery (78-80 guns) is a single massed ranged unit; Allied batteries are folded into infantry or ranged units; the engine currently has only infantry, heavy, cavalry and ranged types (per the research sheet; not re-checked here). |
| S30 | Casualty targets | Historical targets (rows 71-72) are scored per side on its own force: Anglo-allied 220-250, French 350-450; the scorer's definition was not re-read; confirm with the engine owner. |
| S31 | Squares | A formation mechanic: squares are strong against cavalry and weak against artillery. History: squares held (row 42) but were worn down by guns and skirmishers (Ropes, quoted in rows 42-45). |

## Reconciliation of numbers

| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Allied army | Siborne/Ropes 67,661; EnWP-IB about 68,000; EnWP text 74,326 | about 68,000 | Siborne's figure is the one with a visible table. The 74,326 has a stated breakdown that sums to 72,603 and an origin I could not see, so it is not used (row 4). |
| French army | Ropes/Siborne 71,947; Charras 72,447; EnWP-IB 72,000-73,000; EnWP text 74,500 | about 72,000 | Mid-range. The 74,500 has components that sum to 78,619 (row 7), so it is not used. |
| Allied guns | Ropes, Siborne, EnWP text, EnWP-IB 156 | 156 guns | No conflict. |
| French guns | Ropes 246; Charras 240; EnWP-IB 246-252; EnWP text 254; FrWP-IB 252 | about 250 | |
| Prussians in action | EnWP text 48,000; EnWP-IB 45,000-52,300 | about 48,000 | Mid-range. |
| Start time | Desp and Gneis about 10:00; Siborne and Ropes 11:30 | 11:30 | Later accounts agree on 11:30 for the first move (Reille's order). Owner decision 1. |
| Bülow's attack | Gneis, Sib, Ropes, EnWP 16:30 | turn 7 | Four sources agree. |
| Zieten | EnWP 18:00; Gneis, Ropes 19:30 | turn 10 first elements, turn 11 main | Splits the debate (S20-S21). |
| Guard attack | Desp about 19:00; Ropes about 19:00-19:30; EnWP 19:30 | turn 11 | |
| La Haye Sainte | Ropes about 16:00; Siborne after about 18:00 | falls no earlier than turn 6, unscripted | The scenario lets the ammunition rule decide. |
| French casualties | 25,000 (+8,000 prisoners); Logie about 32,000 in all | 400 per mille | Mid of 347-459 (rows 71). |
| Allied casualties | 17,000; Logie 14,816 | 240 per mille | Mid of 219-251. |
| Prussian casualties | 6,604-7,000 | not scored | |

## Sources actually read

| Source | URL or reference | How much read | Reliability note |
|---|---|---|---|
| Wellington's despatch, 19 June 1815 | https://en.wikisource.org/wiki/A_Sketch_of_the_Battle_of_Waterloo/Despatch_from_field-marshal_the_duke_of_Wellington_to_earl_Bathurst (Gazette text) | Full | Primary; victory report written the day after; contains typos from the transcription; no casualty count. |
| Blücher / Gneisenau report | https://en.wikisource.org/wiki/A_Sketch_of_the_Battle_of_Waterloo/Marshal_Blucher%27s_Official_Report_of_the_Operations_of_the_Prussian_Army_of_the_Lower_Rhine | The 16th-19th June narrative in full | Primary; partisan (claims two thirds of the French destroyed, allied 80,000 vs French 130,000). |
| Siborne, *The Waterloo Campaign, 1815* | https://www.gutenberg.org/ebooks/58268 | Table of contents and chapter summaries in full; strength table; passages at the Hougoumont, La Haye Sainte, cavalry, Prussian and Guard sections | A later abridged edition without the returns appendix; the despatch text is reprinted inside it. |
| Ropes, *The Campaign of Waterloo* | https://www.gutenberg.org/ebooks/56995 | Chapters XVI-XVII in full; strength and position passages; many searches | 1892 American analysis; takes strengths from Siborne and Charras; critical of Napoleon and Ney. |
| English Wikipedia *Battle of Waterloo* | https://en.wikipedia.org/wiki/Battle_of_Waterloo (API extract and infobox wikitext) | Extract about 98,000 characters; full infobox | Tertiary; footnotes name books I did not open. |
| French Wikipedia *Bataille de Waterloo* | https://fr.wikipedia.org/wiki/Bataille_de_Waterloo (infobox wikitext) | Infobox only | Casualty figures attributed to Logie (2003). |

## Review (adversarial pass)

- Reviewer / model: Claude Sonnet 5.5, a **self-review** (same model as the author). A stronger model was consulted twice through the advisor tool, once before writing (source independence, the main conflicts) and once on the finished draft (turn arithmetic, misquotes, unsupported reasons). It is not an independent reviewer and did not read the sources itself. No separate reviewer ran the ledger.
- What actually ran:
  - Mechanical grep: a first list of 53 figures and short phrases from the despatch (12), Gneisenau (11), Ropes (16), Siborne (6) and English Wikipedia (8) was searched, after normalising quotes and whitespace, in the saved text files. 52 matched. One did not: row 42 quoted Ropes as "by cavalry alone"; Ropes writes "with cavalry alone". Fixed.
  - A second, complete pass then searched every quoted string in the ledger table and scenario rows (94 strings, split at "..." into segments, normalised, against the despatch, Gneisenau, Siborne, Ropes and both Wikipedia files). 15 did not match. Of those, 6 are the ledger's own labels or paraphrases in quote marks and were left or unquoted (for example "about 68,000" as a game value, "Imperial Guard attack"); 3 differ only by the sources' typos or punctuation (Gazette "avanced", Ropes "Blüchers", a comma); 3 were real misquotes or misattributed quotes and were fixed (Gneisenau "near the village of Smonhen", the English Wikipedia "on his own initiative" wording, and a "32,000" figure that is Logie's total, not a quote); 3 more of the 15 are the ledger's own labels.
  - Advisor read-through of the draft found three more problems that the grep list had not covered, because the phrases were not on it: row 20 gave a Siborne table-of-contents entry in altered words; row 6 put "eight miles west" in quotes though Wikipedia writes "8 miles (13 km) away to the west"; row 39 joined two separate table-of-contents entries into one quote. All three were rewritten. The grep was not re-run over every quoted string in the file after these edits, so the fixes made after the second pass are checked by reading only.
  - Arithmetic errors found by the advisor and fixed: the Prussian-arrival turn windows (turn 7 is 16:00-16:45, not 16:15-17:00), three turn references in rows 41, 45 and owner decision 4, the row 71 claim cell (now 219-251 and 347-459 to match its working), and an unsupported reason for dropping 74,326 and 74,500 (their own components sum to 72,603 and 78,619).
- Tagging decisions made while writing (not challenges by a second reader):
  - Row 4 allied strength is [DEBATED], not [ATTESTED], because Siborne and Ropes are one lineage and Wikipedia gives another total.
  - Row 6 and the sheet's inference that Halle explains the 68,000 / 74,326 gap: dropped; the gap is 6,665.
  - Row 9 is split: absence is [ATTESTED], the 33,000 is [UNVERIFIED].
  - Row 20 is split: the gate episode is attested, the name is not.
  - Row 36 is split: the time has two sources, the 14,000 men one.
  - Row 45 is [DEBATED] (Ropes against Siborne's order).
  - Row 48 ("five times") is [UNVERIFIED]; it is not in the extract read.
  - Row 51 is [DEBATED]: the research sheet's 18:00 is contradicted by Gneisenau.
  - Rows 55-56 use "Imperial Guard": no account read has the Old Guard alone making the attack.
  - Row 69: Wikipedia gives two abdication dates; the research sheet's "24 June" is one of them.
- Claims in the research sheet with no row (now rowed or dropped): "Napoleon was unwell" (no source: dropped); "Napoleon delegated to Ney because ill" (not in any source); the sheet's valley width of 1-1.5 km (not checked: left out); "about 12 assaults" by the cavalry (single source: not rowed); Wellington's "nearest-run thing" remark (a later saying, English Wikipedia only: not used).
- Broken or unverifiable references found: the Siborne edition read omits the appendix of returns, so any "Siborne appendix" figure (such as the Appendix XXXI that Ropes footnotes) was not seen directly. The Wikipedia infobox footnotes (Barbero 2005 pp. 419-420, Clodfelter 2017 pp. 169-170, Logie 2003 p. 153) were not opened, so those figures are cited through Wikipedia only.

## Count check
Rows in the ledger table: 80 (tags counted by script: ATTESTED 37, DEBATED 23, UNVERIFIED 12, SCENARIO 7, INFERENCE 3). Scenario-decision items S1-S31: 31, all [SCENARIO], giving the 38 above.

## Battle files and balance values as shipped

History-weighted gate (French army = historical loser, side 0; Anglo-allied army = historical winner, side 1). Cells are win % for French / Anglo-allied; Normal turtle <=15, counter French <=35 and Anglo <=55, greedy and AI vs AI French 20-40 and Anglo 60-80; Cadet greedy French 45-70 and Anglo 75-95, turtle <=25, counter <=60. Scenario levers only; no army size, position, map, objective type or text changed.

| File | Normal turtle | Normal counter | Normal greedy | Normal AI vs AI | Cadet greedy | Cadet turtle | Cadet counter |
|---|---|---|---|---|---|---|---|
| waterloo (Classic) | 0 / 0 | 7 / 41 | 29 / 68 | 26 / 74 | 56 / 76 | 0 / 0 | 13 / 57 |
| waterloo_unit | 0 / 0 | 3 / 36 | 36 / 62 | 33 / 67 | 59 / 77 | 0 / 1 | 8 / 46 |

Values: waterloo: French `aiDamagePercent` 117, Anglo-allied 108, every Anglo-allied unit's `quality` +7 (capped at 125; units without one now 107), French aiScript kept. waterloo_unit: French 58, Anglo-allied 146, aiScript emptied (the Jerome attacks on Hougoumont are removed). All cells are inside the gate. Fragile: waterloo Cadet Anglo greedy 76 and counter 57; waterloo_unit Anglo greedy 62 and Cadet Anglo greedy 77. French percent has a cliff near 58-64 (unit-turn) and the AI vs AI cell jumps between 152 and 154 (unit) and 106 and 107 (Classic) on the Anglo percent.
