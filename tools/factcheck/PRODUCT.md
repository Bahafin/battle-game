# Where this could go: the end product (draft for the owner)

Status: a working internal tool for the Tactia battle ledgers, not a product. This note records what building it showed, what a larger version would have to be, and the choices that are the owner's to make. Nothing here is validated with outside users.

## What it is today, in one paragraph

A private corpus of source texts, each mapped to the standard citation scheme of its work (Herodotus 6.111.3, Pausanias 1.32.3), with lineage ("this author copies that one"). Commands (and a read-only MCP server) answer four questions about a claim in a ledger: does the cited place exist; do the quoted words appear there; if not, where are they (wrong locator or wrong source); and do "two sources" really count as two. It does not decide what is true, and it says so.

## What building it taught us

1. **The hard part is aligning editions, not searching.** Every text needed hand work: cutting one Life out of a volume, finding that a typed edition lost chapter numbers 7.29, 7.35 and 7.216, repairing OCR headings, dropping the Greek facing page, discovering that one scan has chapters but not sections. A product is the automation of "take this edition and give me the standard citations for it". The aligned texts plus lineage are the asset that compounds; the code is easy to copy.
2. **It catches the errors RAG cannot.** Retrieval by meaning returns passages that sound relevant. It cannot tell you that Pausanias's line about lost ships is 1.32.3 and not 1.32.1, that the "10,000 Athenians" is Nepos and Justin and not Herodotus, that the Spartan total is Plutarch's and not Xenophon's, or that a plausible sentence was invented. These are exactly the errors found in the battle ledgers. `evals/known_errors.json` holds 13 such cases and the tool catches all 13 on this corpus. That is a regression baseline, not an accuracy score: each expected answer was written after seeing the corpus. A real measure needs cases written beforehand by someone who has not seen the output.
3. **Licensing decides what can ever be hosted.** Three tiers: public domain and CC0 (Gutenberg, pre-1929 Loeb scans, EEBO-TCP) could be served; non-commercial texts (Perseus, which also carries 20th-century Loeb translations) can be used privately but never in a paid or hosted offer; copyrighted books stay on the user's machine (bring your own). So a hosted "knowledge pack" can only be built from the first tier, which for the ancient world is older translations (Shuckburgh, Rawlinson, Watson, Perrin), and that is acceptable for checking citations but not always the translation a modern writer quotes.
4. **Ledger discipline matters as much as the tool.** Several ledgers cite by short keys with no locator (`Sib`, `Ropes`, `EnWP`), which no linter can follow. A product needs a ledger format (the Quote column, locators, the `[single-witness: reason]` marker are a start) that people can write.
5. **One-witness history is the normal case for the ancient world.** Keeping the two-independent-sources rule but allowing a recorded single-witness acceptance is the honest middle: nothing is hidden, nothing is silently upgraded.

## Shape of an end product (options, cheapest first)

| Step | What | Cost | Status |
|---|---|---|---|
| 1 | CLI plus read-only MCP server so any agent can check a citation | zero | built; the server loads and warms the corpus once per process |
| 2 | A published citation-scheme registry: for each work, the standard locators, the editions aligned, known gaps | zero, labour | started (profiles, `known_gaps`) |
| 3 | Claim finder: list sentences in briefing and history text that have no ledger row | zero with rules; better with a local model | **built (rule-based, offline)**: `find-claims`, MCP tool `find_claims`; a candidate finder with known false positives and misses |
| 4 | Contradiction finder across sources (the same event with different numbers) | zero with number extraction | first step built: `numbers` lists the figures near a phrase, by source and locator, side by side; deciding that they conflict is still a person's job |
| 5 | Semantic search as a candidate finder only: it proposes passages, `verify-quote` decides | needs a local embedding model (an install, not a bill) | not built |
| 6 | Hosted, shared, access-controlled corpus | has running costs; only public-domain packs | not built; the board's conditions apply |

The owner's original idea (agents that read books and build a knowledge graph) fits after step 3: a graph whose every edge carries a verified citation is more valuable than one built from summaries, because the verification layer already exists.

## Honest unknowns

- **Who else wants this.** Nobody outside the owner has been asked. The board's conditions (ask about ten prospects in one niche; test a paid, done-for-you source audit before building any hosted product) are owner actions, not things this work did.
- **Market size, price and acquisition cost** are unknown; the earlier $9 to $39 tiers were a chatbot's hypotheses.
- **Whether lineage calls can be shared.** They are judgements ("Livy may copy Polybius"). A product would need them to be visible, argued and changeable, with the evidence beside each. The current list is in `docs/battles/ledgers/TOOL-FINDINGS-2.md`.
- **Accuracy at scale.** Fixed by the benchmark only if its cases are written independently.

## Decisions for the owner

1. Keep the Perseus texts private and non-commercial, or remove them (they are not public domain).
2. Whether to build step 3 (claim finder) next, since it finds the claims that have no ledger row at all.
3. Whether to start asking prospects about a paid source audit, or stay internal until the ledgers are done.
4. Which lineage calls to settle: Livy and Polybius; Plutarch and Herodotus on Marathon; Nepos and Justin.

## Product roadmap (2026-12-18, after the first product-level review)

What exists is a working core. What a product still needs, in order:

1. **Prove it in use by someone other than its author.** The MCP server is built; the next step is another agent using it on real research and reporting what failed, what was confusing and what was missing. That feedback decides the next build more than any plan here.
2. **Source discovery and edition alignment as tools, not hand work.** *Started (2026-12-19):* `discover` lists candidate open copies on archive.org and Gutenberg (metadata only) and `profile-scan` ranks locator profiles by evidence (it picked the right profile for the Gutenberg Herodotus unaided). Still manual: slicing a work out of a volume, repairing OCR headings, recovering lost chapter numbers, and the licence judgement.
3. **An accuracy measure that is not circular.** *Built for the verifier's mechanics (2026-12-19):* `selftest` generates cases from random real passages with the citation damaged in six known ways (seeded); 900 cases on the real corpus gave 0 wrong answers, with a small number of safe abstentions next to known gaps. Still missing: an accuracy measure for paraphrase and translation differences, and for the *judgement* tags (ATTESTED, DEBATED), which need human-written cases.
4. **Claim finder quality.** *Measured once (2026-12-19), see `docs/battles/ledgers/experiments/CLAIM-FINDER-EVAL.md`.* A rule-based finder is a prompt to a human with known false positives and misses; the measurement used one non-Claude model as the labeller, a noisy yardstick. Next: a second labeller and human labels; consider an optional model as a second pass that proposes, never decides.
5. **Packaging.** A pip-installable package, one command to register the MCP server with a client, a documented ledger format, and a corpus manager that records the licence tier of every source and refuses to export non-public-domain text.
6. **Only then** the questions about hosting, customers and price (see the board's conditions in the notes folder): ask about ten prospects in one niche, test a paid source audit.
