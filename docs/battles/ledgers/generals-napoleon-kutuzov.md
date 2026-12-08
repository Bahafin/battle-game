# Claim ledger: the generals Napoleon and Kutuzov (generals-napoleon-kutuzov)

Procedure: `.claude/skills/battle-fact-check/SKILL.md`. Data: `Assets/Game/Resources/Generals/generals.json` (ids `napoleon`, `kutuzov`), `austerlitz.json` and `waterloo.json` (side 0 names `napoleon`). Date of check: 2026-12-08. Checked by: Claude Sonnet 5.5. Adversarial pass: a self-review only (see "Review"), not an independent second model.

**How the sources were read.** Every source below was fetched this session with the WebFetch tool, which returns a summary written by a small model, not the page text: so nothing here is quoted, only summarised, and a reader who needs a quotation must open the page. Wikipedia pages were only read as far as the first 100,000 characters of each page. Britannica's own site returned HTTP 403 for every page tried (so the modern Britannica was not read; the 1911 Britannica on Wikisource was). The two Wikipedia articles used for one claim count as one lineage, never as two sources. Cross-references to `austerlitz.md` and `waterloo.md` in this folder are pointers, not sources.

## Sign-off sheet
| Tag | Count |
|---|---|
| ATTESTED | 6 |
| DEBATED | 3 |
| INFERENCE | 4 |
| SCENARIO | 4 |
| UNVERIFIED | 2 |

(19 rows, one tag each; counts are of the first tag in each row.)

**Five weakest claims:**
1. Row 12: "Concentrate the blow" as a description of Napoleon's style. The article read describes spotting weaknesses, splitting armies and a central position; it does not use the word "concentrate". The ability is a game mechanic named after a loose reading. [INFERENCE]
2. Row 3: Kutuzov's effective control at Austerlitz. Wikipedia and napoleon.org (citing a memoir by Langeron) say nominal; the 1911 Britannica shows him giving orders on the Pratzen. [DEBATED]
3. Row 7: that Kutuzov's 1812 retreat was a plan to refuse a decisive battle, rather than events forcing it. Sources read lean to "deliberate" but a search summary notes other pages disagree. [DEBATED]
4. Row 16: Kutuzov's era. Only his 1805 and 1812-13 service was read; his earlier wars were not. [INFERENCE]
5. Row 9: Napoleon's era dates rest on Wikipedia alone. [UNVERIFIED]

**What was NOT verified (plain words):**
- No primary source was read for any claim here. Napoleon's own bulletin on Austerlitz and Wellington's despatch are named in the battle ledgers but were not re-read.
- Modern Britannica, Russian-language and French-language sources were not readable (403 or not tried).
- Kutuzov's life before 1805, and Napoleon's life outside the campaigns named.
- Whether any historian calls an ability "Refuse battle" or "Concentrate the blow"; these are the game's names.
- Whether Ney acted on Napoleon's orders at Waterloo (see `waterloo.md`).

**Recommended wording:** cards say "style inspired by", never "invented". For Kutuzov at Austerlitz say "nominal commander-in-chief" (the battle file already does).

**Owner decision needed:** (a) Kutuzov's home battle: his command at Austerlitz is [DEBATED], so he is **not** named on the Russian side of `austerlitz.json` and has no `home` entry. After a sign-off the whole change is two data lines: `"general": "kutuzov"` on side 1 of `austerlitz.json` and `"home": [ { "battle": "austerlitz", "side": 1 } ]` on Kutuzov. (b) Anachronism: any general may lead either side in any battle (design rule); Kutuzov died in 1813, so he can be the Allied AI general at Waterloo, which is a game choice, not history.

## Ledger
| # | Claim (as the game states or implies it) | Where in the game | Value in game | Tag | Sources (location, what it says) | Notes / range / reasoning |
|---|---|---|---|---|---|---|
| 1 | Napoleon commanded the French army at Austerlitz, 2 December 1805 | `austerlitz.json` side 0 `general: napoleon`; Napoleon `home` | austerlitz s0 | [ATTESTED] | (a) Wikipedia, "Battle of Austerlitz": French side led by Napoleon I, date 2 Dec 1805 near Austerlitz in Moravia. (b) 1911 Encyclopaedia Britannica, "Austerlitz" (Wikisource): Napoleon led the French with Soult, Davout, Lannes and Murat under him | Independent of each other (a modern wiki and a 1911 encyclopaedia). Primary (Napoleon's 30th bulletin) is in `austerlitz.md` |
| 2 | Napoleon commanded the French army at Waterloo, 18 June 1815 | `waterloo.json` side 0 `general: napoleon`; Napoleon `home` | waterloo s0 | [ATTESTED] | (a) Wikipedia, "Battle of Waterloo": Napoleon was the overall French commander, date 18 June 1815. (b) National Army Museum page on the battle (nam.ac.uk/explore/battle-waterloo): French army under Napoleon, Wellington for the Anglo-allied army, Blucher for the Prussians | Two independent institutions |
| 3 | Kutuzov was the Russian (Allied) commander-in-chief at Austerlitz, but with little real control | `austerlitz.json` side 1 commander text "Alexander I (Kutuzov, nominal commander-in-chief)"; **no** `general` or `home` | not named | [DEBATED] | Wikipedia "Battle of Austerlitz": appointed C-in-C, the Tsar took his authority and gave it to Weyrother, he stayed nominal commander. Wikipedia "Mikhail Kutuzov", section Austerlitz: little real authority. napoleon.org (Kutuzov biography): commander in name only, citing Langeron's memoir. Against: 1911 Britannica "Austerlitz": he led the senior Russian response on the Pratzen, turned his line and called up reserves | Appointed C-in-C is agreed; effective control is the dispute. Hence no home battle until the owner decides. See also `austerlitz.md` rows 43-44 |
| 4 | Kutuzov advised against giving battle at Austerlitz and was overruled | Kutuzov ability text and card (style) | style only | [ATTESTED] | (a) Encyclopedia.com (Encyclopedia of Modern Europe, "Kutuzov, Mikhail"): he advised withdrawal; the Tsar overruled him. (b) Wikipedia "Mikhail Kutuzov", section Austerlitz: he advised waiting for reinforcements and was forced to leave the Pratzen | Both agree he was against fighting then; the details (retreat to the Carpathians vs waiting for reinforcements) differ slightly |
| 5 | Kutuzov was made Russian commander-in-chief in 1812 | card text | none | [ATTESTED] | (a) Wikipedia "Mikhail Kutuzov", "Patriotic War (1812)". (b) napoleon.org biography: took command late August 1812 | |
| 6 | Kutuzov fought Borodino (7 Sep 1812) and then gave up Moscow | card text | none | [ATTESTED] | (a) Wikipedia "Mikhail Kutuzov", sections Borodino and Further events. (b) Encyclopedia.com: Borodino then the retreat including Moscow. (c) napoleon.org: offered battle at Borodino, retreated, abandoned Moscow | |
| 7 | Kutuzov deliberately refused a decisive battle after Moscow, wearing the French down (the idea behind the ability "Refuse battle") | ability name and effect (SCENARIO mechanic) | style | [DEBATED] | Encyclopedia.com: deliberate withdrawal and shadowing, avoided decisive battle. Wikipedia "Mikhail Kutuzov": at Tarutino he refused frontal battles and was criticised by Bennigsen and the Tsar for it. napoleon.org: scorched-earth retreat. A web-search summary notes that other mirrors disagree on whether the retreat was intended | Whether the plan was foresight or forced is argued. The game states the style, not the intention |
| 8 | Kutuzov kept his army alive after Borodino (the passive "his routers are cut down less") | Kutuzov passive `cutDownOwn 90` (mechanic SCENARIO) | style | [INFERENCE] | From rows 6-7: the Russian army survived Borodino and the retreat (Wikipedia, Encyclopedia.com) | A style reading, no source says "fewer routers were cut down" |
| 9 | Napoleon's campaigns run from 1796 to 1815 | era `napoleonic` (1789-1830) | era | [UNVERIFIED] | Wikipedia "Napoleon" (1796-97 Italy, 1805 Austerlitz, 1815 Waterloo) and Wikipedia "Military career of Napoleon Bonaparte" | Two articles of one lineage; no independent source read |
| 10 | Napoleon's era is napoleonic | `era` | napoleonic | [INFERENCE] | Row 9: 1796 is at or after 1789 and 1815 is before 1830, so every campaign named is inside the era | Rule of `generals.md` section 4, row 10 |
| 11 | Kutuzov died on 28 April 1813 (born 1745) | era arithmetic | era | [ATTESTED] | (a) Wikipedia "Mikhail Kutuzov": born 16 Sep 1745 (OS 5 Sep), died 28 Apr 1813 at Bunzlau. (b) napoleon.org: died 28 April 1813 | Birth only from Wikipedia; death from two |
| 12 | Napoleon's style is concentrating force on a weak point and striking (the ability "Concentrate the blow") | ability name and effect | style | [INFERENCE] | Wikipedia "Military career of Napoleon Bonaparte", battle record: spots weakness and strikes (Rivoli, Friedland), splits armies (Italy, Six Days), a central gap; the word "concentrate" is not used there. Wikipedia "Battle of Austerlitz": the plan weakened the right to lure the Allies, premeditation disputed in `austerlitz.md` rows 36-38 | One lineage only; the link from these to "a group fights harder for a turn" is mine. The first idea, "seize the initiative" (act first), was dropped for balance (`generals-balance.md`) |
| 13 | Ney led much of the French action at Waterloo, with Napoleon's orders disputed | none in the data | none | [DEBATED] | Wikipedia "Battle of Waterloo": Ney directed most of the French forces for much of the battle. A search summary says Napoleon criticised Ney's unsupported cavalry but let it go on (not read on the page itself) | Detail in `waterloo.md`; this is why the game names Napoleon as the commander, not as the man who fought every phase |
| 14 | Napoleon's passive "cavalry cut-down of routers 105%" (pursuit) | `passive.cutDownCav 105` | scenario | [SCENARIO] | none: a game number | Chosen so the passive moves no cell more than the era bonus does (balance tables) |
| 15 | Napoleon's ability: one formation and friends within 2 hexes deal 106% for one turn | `ability` target own, radius 2, `dealt all 106` | scenario | [SCENARIO] | none | The only tested variant with no cell worse than -10 |
| 16 | Kutuzov's era is napoleonic | `era` | napoleonic | [INFERENCE] | Rows 4-7 and 11: his service read here is 1805-1813, all inside 1789-1830. His earlier Russo-Turkish wars were not read | If most of his well-known campaigns were earlier the era would move; not checked |
| 17 | Kutuzov's ability: one formation and friends within 2 hexes withdraw one hex further and take 97% damage for one turn | `ability` target own, radius 2, `withdrawAdd 1`, `taken all 97` | scenario | [SCENARIO] | none | The first version (everyone, ignore zones of control) swung cells by up to 44 points and was dropped |
| 18 | The numbers of both generals sit inside the same caps as the free three | validator, balance tables | scenario | [SCENARIO] | `docs/design/generals-balance.md` | |
| 19 | Napoleon was Hundred Days ruler returning in 1815 (card text, if shown) | none in the data | none | [UNVERIFIED] | National Army Museum page says he had returned to power earlier that year (seen in a summary) | Not used by the game; listed so nobody adds it unchecked |

## Reconciliation of numbers
| Number | Sources and values | Game value | Why |
|---|---|---|---|
| Napoleon cutDownCav | none | 105 | [SCENARIO]: smallest step that keeps the sweep inside the free three's spread |
| Kutuzov cutDownOwn | none | 90 | [SCENARIO]: same reason; 85 with recovery +2 moved some cells by 20 or more points |
| Abilities | none | dealt 106 (Napoleon), taken 97 and withdraw +1 (Kutuzov), radius 2 | [SCENARIO]: strongest variants that stay inside the free three's spread |

## Sources actually read
| Source | URL or reference | How much read | Reliability note |
|---|---|---|---|
| Wikipedia, Battle of Austerlitz | en.wikipedia.org/wiki/Battle_of_Austerlitz | first 100,000 of about 220,000 characters, via summary | tertiary |
| Wikipedia, Battle of Waterloo | en.wikipedia.org/wiki/Battle_of_Waterloo | first 100,000 of about 296,000 characters, via summary | tertiary |
| Wikipedia, Mikhail Kutuzov | en.wikipedia.org/wiki/Mikhail_Kutuzov | first 100,000 of about 164,000 characters, via summary | tertiary |
| Wikipedia, Napoleon; Military career of Napoleon Bonaparte | en.wikipedia.org/wiki/Napoleon, .../Military_career_of_Napoleon_Bonaparte | first 100,000 characters each, via summary | tertiary, one lineage |
| 1911 Encyclopaedia Britannica, Austerlitz | en.wikisource.org/wiki/1911_Encyclopædia_Britannica/Austerlitz | whole entry, via summary | old but independent of the wikis |
| Encyclopedia.com, Kutuzov, Mikhail | encyclopedia.com/history/.../kutuzov-mikhail | whole entry, via summary | reference work |
| napoleon.org, Kutuzov biography | napoleon.org/en/history-of-the-two-empires/biographies/kutuzov-mikhail-illarionovich-golenishchev/ | whole page, via summary | Fondation Napoleon; cites Langeron |
| National Army Museum, Battle of Waterloo | nam.ac.uk/explore/battle-waterloo | whole page, via summary | museum |
| Failed | britannica.com (3 pages), worldhistory.org Waterloo, Wikisource 1911 Kutuzov, Waterloo Campaign and Napoleon entries | HTTP 403 or 404 | not read |

## Review (adversarial pass)
- Reviewer / model: the same model that wrote the ledger, after the rows; **not independent**. An independent reviewer is recommended before the owner signs off.
- Rows challenged and outcome: row 1 and 2 (are the two sources independent?) kept [ATTESTED]; row 9 downgraded to [UNVERIFIED] because both of its pages are Wikipedia; row 12 kept [INFERENCE]; row 3 kept [DEBATED].
- Claims in the text with no row: the card text "style inspired by" is not written yet; when it is, each factual line needs a row.
- Broken or unverifiable references found: the Britannica pages (403) and Wikisource pages for Kutuzov, Napoleon and the Waterloo campaign (404) could not be used.
