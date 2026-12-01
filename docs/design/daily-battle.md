# Refought: daily battle ("Battle of the day") design note, not built

Status: idea for the owner to accept, change or drop, 2026-12-02 (renamed from `battle-of-the-day.md`). Nothing here is built. Nothing here costs money by itself; the one cost question is at the end.

## The idea
Once a day the game offers one featured battle, on one side, with one fixed seed, the same for every player. You refight it, get your 0-100 score against the real commander as always, and see how you rank against everyone who played the same day. Tomorrow it is a different battle.

Why it suits Refought:
- The core is deterministic, so a fixed seed means everyone faces exactly the same opposition. A daily score is comparable without any extra rules.
- It gives a reason to open the game every day without adding content: four battles and two sides each already give eight rotations.
- Short battles (10 to 15 minutes) are the right size for a daily habit.
- The store page and the video recorder already work from seeds, so a daily battle also gives a repeatable clip per day.

## How it would work for the player
1. **Title screen card** above Play: "Today: Battle of Marathon, as Athens and Plataea. Ends in 6 h 12 min. Your best today: 61." (A gold card in the same parchment style; hidden if the player has no connection and no cached day.)
2. **Same flow as a normal battle**, but the side and difficulty are fixed (Normal; Cadet is excluded so the board is fair) and the briefing says "Daily challenge".
3. **Result screen** adds the daily rank: "Rank 148 of 912 today" with the board below it, and a streak line ("4 days in a row").
4. **Unlimited tries, best counts.** Replaying is allowed; only the best score of the day goes on the board. (Alternative: one attempt a day, stricter and more tense, but frustrating after a bad tap. Owner's call.)
5. **No spoiler pressure:** the history text of the day's battle stays hidden until after the result, as it is now.

## Rules that keep it fair
- **Which battle:** chosen by date, not by the server's whim: `index = hash(UTC date) mod (number of battles x 2 sides)`, with a rule that the same battle never appears two days in a row. Every device computes the same answer offline.
- **Seed:** `hash("refought-daily", UTC date)`. The day changes at 00:00 UTC for everyone (local time zones would split the leaderboard). The card shows the countdown in the player's own time.
- **Packs:** the daily battle is drawn only from battles the player owns, or from the free pack for everyone, so nobody is shown a battle they cannot play. Decide with the owner (pack pricing is not set).
- **Cheating:** the shared board already stores a seed with each result, and `ReplayVerifier` can replay seed plus orders to check a score. The daily board should require the submitted seed to equal that day's seed and should be verified server-side before it shows. Without that, a hacked client can post any score. This is the same gap noted in `docs/features/online-setup.md`.
- **Offline:** a player with no connection can still play today's battle (the date and seed need no server); the result queues like any other and is submitted later if the day's board is still open (boards accept results for 24 hours after the day ends, so a flight does not lose a score).

## What it needs (build list, in the order I would build it)
1. **Core (not mine, so a request to the app session):** a pure function `DailyChallenge.For(utcDate, catalog)` returning battle id, side and seed, with tests that the same date gives the same answer and that two consecutive days differ. Plus a board key for the daily board.
2. **Online:** one extra Unity leaderboard per day, or a single board with a daily reset schedule (Unity Leaderboards supports scheduled resets, so the board empties itself at 00:00 UTC). A reset board is simpler and cheaper than creating boards daily. The score submission needs the `DailyChallenge` seed to be verifiable.
3. **UI (mine):** the title card, the "Daily challenge" briefing variant, the daily rank and streak on the result screen, a Daily tab on the leaderboard screen, and the countdown.
4. **Local streak:** saved on the device (and later on the account) as the last day played and the count; reset if a day is missed.

Rough size: UI about 2 to 3 days, core and online about 2 days (app session), no new art.

## Open questions for the owner
- **One attempt or many?** (above). Many is friendlier; one is more dramatic and more shareable.
- **Both sides or one?** Alternate the side by date, or show both and let the player choose (two boards a day).
- **Does it need an account?** Guest accounts already work. Showing the board needs a connection; playing does not.
- **Rewards:** none planned (no currency exists). A streak badge on the result screen is the lightest option.
- **Is it free?** Suggested: always free, using only the free pack's battles until packs exist, so it can bring in new players.
- **Cost:** Unity Leaderboards is "free for a limited time" (see the online setup note). A daily board adds one board and a daily write per player; check the plan's limits before launch. Nothing is bought by this design.
- **Moderation:** names appear on a public board. The existing name rules apply; a report or hide control is a later question.

## Not in this note
Weekly or seasonal events, friend boards, sharing a result as an image (the screenshot tool could make that card), and push notifications for "today's battle is live".

## Seed and board in one page (for the app session)
- **Fixed seed:** `seed = hash("refought-daily", yyyy-mm-dd UTC)`; battle and side from `hash(date) mod (battles x 2)`, never the same battle two days running. All pure functions of the date, so offline devices agree. Cadet excluded.
- **Daily board:** one Unity leaderboard with a daily reset (`ugs/leaderboards/daily.lb`, sort descending, reset 00:00 UTC), score key `ScoreSubmission.RankValue`, keep best. A submission carries the seed; the server rejects a seed that is not that day's and, once built, replays it with `ReplayVerifier` before it counts.
- **Needed in Core:** `DailyChallenge.For(utcDate, catalog)` (battle id, side, seed), `BoardKey` for the daily board, tests for determinism and for consecutive days differing.
- **Needed in the view (design lead):** title card with countdown and best-today, a "Daily challenge" briefing variant, daily rank and streak on the result screen, a Daily tab on the leaderboard.
