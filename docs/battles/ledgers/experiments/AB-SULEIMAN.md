# Experiment 2: the Suleiman ledger with and without the tool

Date: 2026-12-12. Second small trial, on the hardest of the five generals (no free English Ottoman text). Same method as `AB-HANNIBAL.md`: a fresh agent wrote `suleiman-without-tool.md` with no tool, no corpus, no earlier Mohács ledger and no Wikipedia; I wrote `generals-suleiman.md` with the tool. The no-tool agent's 8 claims became 10 rows (it split the dates); the tool ledger covers the same claims in 9 rows.

## What happened
- **The no-tool agent found the sources.** It located the Brodarics excerpt (a modern Hungarian translation), the *Mohács 500 Dialogue* volume and the Fodor and Pap article. I then downloaded those three PDFs, ingested them and checked quotes against them. So on source discovery the no-tool arm did the real work; the tool arm added verification.
- **Facts agree.** Both ledgers reach the same position on commander, Janissaries and guns, the range of army sizes, the king's drowning, the short duration and the dates. Every Brodarics page reference the no-tool agent gave (pages 3, 6, 9, 10) matched the page the tool found.
- **Where they differ:** (1) the no-tool ledger tagged the Hungarian-charge claim ATTESTED for the part the sources support; the tool ledger tagged it DEBATED because the words "broke the first line" are in neither text and Brodarics reads the retreat as a trap. (2) The no-tool ledger tagged 7 of 10 rows ATTESTED, the tool ledger 4 of 9: it left claims at DEBATED or UNVERIFIED unless two independent quotes could be matched. (3) The tool arm's quotes all verify word for word (some in Hungarian, because that is the edition held); the no-tool arm paraphrased modern translations, which is the honest choice when you cannot quote, but then nothing can be re-checked.
- **A real tool limit surfaced:** the tool's page locators are PDF page numbers. The no-tool agent cited the volume's printed page numbers (for example 179), the tool finds the same passage at PDF page 181. A ledger that mixes the two will mis-cite. Both arms were right about their own scheme.

## What this adds to the first trial
1. Careful no-tool work again produced no wrong citation. The tool's value on a hard battle is still auditability and a stricter tag discipline, not catching mistakes the other arm made.
2. The tool is weakest where the sources are weakest: with only modern translations and student papers, "verified" means "the modern text says it", not "the Ottoman chronicle says it". The ledger says so in its sign-off sheet.
3. Source discovery is worth automating. The most useful thing the no-tool agent did was find three open PDFs.

Limits: two trials, one claim set each chosen by me, the same model family on both sides, and the tool author doing the scoring.
