# New battle candidates (2026-12-18)

Update 2026-12-24: **Zama and Carrhae are built** (ledgers `docs/battles/ledgers/zama.md` and `carrhae.md`, Classic and unit-turn files, balanced). The free pack now has six battles. Zama added the elephant unit. The list below is otherwise unchanged.

Status: proposal only. Facts below come from general knowledge and are NOT fact-checked. Every pick must go through the
`battle-fact-check` skill (claim ledger, two independent sources per number) before a JSON file is written. Source
availability marked "likely free" is unverified; see the corpus catalogue for hosts that have been checked.

## What we have

| Era | Battles |
|---|---|
| Ancient (free) | Marathon, Thermopylae, Leuctra, Cannae |
| Medieval / early gunpowder | Constantinople 1453, Mohacs 1526 |
| Early modern | Vienna 1683 |
| Napoleonic | Austerlitz, Waterloo |

Gaps: only four ancient battles for the free era, no true medieval field battle (knights, longbows), nothing between
Mohacs and Vienna, nothing outside Europe and the Ottoman wars, one battle with a siege wall (Constantinople).

## Selection test

A battle earns a slot when it (1) has a clear, different tactical idea the player can feel, (2) fits the engine as it is
(four counter classes plus musketeers, pike and shot, artillery, horse archers, line), or the extra rule is small,
(3) has free primary or public-domain sources for the numbers, and (4) is balanced enough to give both sides a fair fight.

## Shortlist, best first

| # | Battle | Era pack | Tactical idea | Engine fit | Sources (unverified) | Notes |
|---|---|---|---|---|---|---|
| 1 | Zama, 202 BC | Ancient (free) | Scipio vs Hannibal, the Cannae rematch; lanes through the line to defuse elephants, then a late cavalry return | Needs elephants: a small new profile (heavy, panics when hit by missiles) | Polybius 15, Livy 30 (Livy 22 already in corpus, same translators) | Best story fit for the free era. Natural "play Hannibal again" hook |
| 2 | Carrhae, 53 BC | Ancient (free) | Horse archers kite a legion in square; the legion cannot close | Fits: `horse_archers` and heavy infantry already exist; tests the kiting AI | Plutarch's Crassus (Gutenberg 674 is in the catalogue) | Strong test of unit-turn mode and the archer/cavalry balance |
| 3 | Agincourt, 1415 | Medieval | Longbows and stakes against a French charge over mud on a narrow front | Fits: `ranged` + heavy infantry + cavalry; needs a mud/narrow-field terrain feel (existing terrain may do) | Chronicles and the Gesta Henrici; English translations likely free | First true medieval field battle. Archers must not be overpowered here, so use it as a balance check |
| 4 | Panipat, 1526 | Medieval / gunpowder | Babur's guns and carts behind a laager against a larger Delhi army with elephants | Fits like Mohacs (artillery, cavalry); elephants optional | Baburnama (Beveridge translation, public domain, likely free) | Same year as Mohacs, first non-European battle, a first-hand account by the winner |
| 5 | Gaugamela, 331 BC | Ancient (free) | Alexander's oblique advance and a wedge into a gap; scythed chariots and a huge Persian army | Needs chariots (new profile) or a scenario that has them already run past | Arrian (Perseus, Thayer), Diodorus 17 (weakest gap, see catalogue), Curtius | Famous, but source quality for numbers is poor; do after 1 and 2 |
| 6 | Hastings, 1066 | Medieval | Shield wall on a ridge, archers, a feigned retreat that breaks the line | Fits: `heavy` with the spear flag on high ground; the feigned flight is a scripted event | Anglo-Saxon Chronicle, William of Poitiers (partisan), Bayeux Tapestry | Very well known to players. Numbers disputed, so it needs honest ranges |
| 7 | Hattin, 1187 | Medieval | Thirsty crusader column surrounded by horse archers; no water | Fits: `horse_archers`; needs a "no water, wear down" morale rule or a scripted event | Arab chronicles in English (Ibn al-Athir, Imad ad-Din), partisan on both sides | Strong asymmetry, so balance will be hard. Pairs with the generals plan (Saladin) |
| 8 | Breitenfeld, 1631 | Early modern | Gustavus Adolphus's flexible brigades and light guns against Tilly's tercios | Fits: `pike_shot`, `musketeers`, `artillery`, cavalry | Contemporary pamphlets; modern books are not free | Fills the 1526 to 1683 gap and the Gustavus general |
| 9 | Borodino, 1812 | Napoleonic | Assault on fortified redoubts, grinding attrition, no clear winner | Fits: `line`, `artillery`, cavalry, with works terrain (already used for Constantinople) | Tolstoy is fiction, avoid; Clausewitz and memoirs in translation | Good for the Napoleonic pack, and Kutuzov is already on the generals list (still UNVERIFIED) |
| 10 | Alesia, 52 BC | Ancient (free) | Caesar besieged inside his own siegeworks, hit from both sides | Fits only with a two-front scenario and `works` terrain; large scenario work | Caesar, Gallic War book 7 (Gutenberg, likely free; he is a self-serving witness) | Unique hook, but the most work |

## Recommendation

1. **Free era first:** Carrhae (cheapest, no new profile) then Zama (needs the elephant profile). These two plus the four
   we have give the free pack six battles and showcase horse archers and the Cannae rematch.
2. **Medieval pack:** Agincourt, Hastings and Hattin, in that order, because they supply the knights-and-archers
   fantasy that the two current medieval battles lack. Constantinople and Mohacs stay as the late medieval pair.
3. **Early modern or Napoleonic pack:** Panipat and Breitenfeld, then Borodino.

Skip for now: Gettysburg and other rifled-musket battles (the engine has no rifle rules), naval battles (no ships), and
Alesia until a two-front scenario exists.

## Before building any of them

- Run the `battle-fact-check` skill and keep the claim ledger with the battle.
- Check each source's licence and host before downloading (the catalogue lists which hosts are reachable).
- Zama needs an elephant profile and Gaugamela needs chariots: write that as an engine task with tests before the data.
- New battles must meet the balance gate (turtle 15% or less, counter 35% or less, greedy 35 to 65%, AI-vs-AI 35 to 65%).

## Corpus coverage (checked with the fact-check tool, 2026-12-19)

Checked against the private corpus listing and a few searches. This says what text we hold, not that any claim is true.

| Battle | In the corpus now | Gap |
|---|---|---|
| Gaugamela | Diodorus 17 (Oldfather, Perseus). The scythed chariots and the phalanx answer at 17.57.6 and 17.58.2 are present; one quote was verified | Arrian, Curtius, Plutarch's Alexander |
| Zama | Polybius 15 (Perseus, as part of the Histories); Appian | Livy 30 is missing (only Livy 21-22). A search for "Scipio drew up" found nothing, so Polybius 15's wording needs a direct look |
| Borodino | Ségur, Russia vol. 2 (French view, 1825) | A Russian-side source |
| Carrhae, Agincourt, Hastings, Hattin, Panipat, Breitenfeld, Alesia | nothing | everything. Plutarch's Crassus, Caesar's Gallic War and Beveridge's Baburnama are public domain and can be ingested |
