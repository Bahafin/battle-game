# Claim finder: how well does it find factual-sounding sentences? (2026-12-19)

**Method.** The rule-based finder (`find-claims`) scores a sentence from numbers and dates, event verbs, names and absolute words, and calls it claim-like at a score of 2 or more. To measure it, 120 sentences were sampled at random from public-domain history books in the corpus (Ropes, Houssaye, Burton, Pears, Malden, Gibbon, Stutterheim, Marbot, Siborne, Plutarch, Polybius), and `nvidia/nemotron-3-ultra-550b-a55b` (a non-Claude model, on the owner's NVIDIA key) labelled each Y or N: does the sentence state a specific checkable historical fact a fact-checker would log? Only these public-domain sentences were sent. The script is `tools/factcheck/extras/eval_claim_finder.py`.

**Limits.** One labeller (the other free models timed out or were retired that day), so labels are a noisy yardstick, not truth, and there is no agreement figure. Samples are 120 sentences each. The rule added after run 1 was designed while looking at run 1's misses, so run 1 is not a clean test of it; run 2 (a fresh sample, different seed, rules frozen) is.

## Results (default threshold 2)
| Run | Rules | Claims in sample | Precision | Recall | F1 |
|---|---|---|---|---|---|
| 1 (seed 1) | before the "named party acting" rule | 80 of 120 | 0.75 | 0.56 | 0.64 |
| 1 (seed 1) | after | 80 of 120 | 0.75 | 0.95 | 0.84 (tuned on this sample) |
| 2 (seed 2, fresh) | after | 81 of 120 | 0.71 | 0.94 | 0.81 |

At threshold 1 recall is 0.99 and precision 0.68; at 3 recall falls to 0.48. So the default of 2 is a reasonable balance for a *candidate finder*, where missing a claim costs more than flagging a non-claim.

## What it still gets wrong
- False positives (about 3 in 10 flagged sentences): descriptive or rhetorical sentences with a name and a verb ("The French directed the march of their two masses of infantry with great coolness").
- It cannot tell whether a claim matters, only that it sounds factual. Whether a flagged sentence has a ledger row is a separate check (word and number overlap), measured only on synthetic text so far.
- Next steps: a second labeller, human labels on a subset, and a measurement of the ledger-matching step on real briefing text.
