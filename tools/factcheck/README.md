# factcheck: internal fact-check support for the battle ledgers

A small offline tool (Python standard library only, no network except the optional URL fetcher, no LLM calls). It exists because the ledgers kept hitting the same failures:

- quotes and citations credited to the wrong author or the wrong section (Plutarch's figure credited to Xenophon, Nepos/Justin credited to Herodotus, Pausanias 1.32.1 v 1.32.3);
- "independent" sources that are not independent (a later author who copies an earlier one counts once);
- sources that could not be read (blocked or too large PDFs);
- a ledger written and reviewed by the same model family.

It does not decide what is true. It checks that what a ledger says a source says can be found in that source, and that "two sources" really are two lineages.

## Setup

Python 3 (developed and tested on 3.15; the code avoids newer-only syntax but older versions are untested). No installs. Run from `tools/factcheck/`:

```
python fc.py doctor              # shows corpus dir and PDF tooling
python -m unittest discover -s tests
```

(`python -m factcheck ...` is the same as `python fc.py ...`.)

PDF ingest uses `pdftotext` (poppler) if found, else PyMuPDF (`pip install pymupdf`) if installed. If neither exists the command says so and stops; convert the PDF to `.txt` yourself and use that. `doctor` reports what was detected.

## The corpus (outside the repo, never committed)

Default `~/.refought/corpus`; override with the environment variable `FACTCHECK_CORPUS`. The tool refuses to write a corpus inside any git working tree. Each source is a folder:

- `meta.json`: id, title, author, work, edition, language, translator, license, `derives_from`, `possibly_derives_from`, how obtained, URL, `aliases` (names used to recognise it in ledgers), `covers` (which books/parts are present), sha256, ingest time.
- `text.txt`: plain text divided by marker lines `@@ <locator>` (for example `@@ 3.107` for book 3 section 107, or `@@ p.12` for a PDF page).

A source with only `meta.json` is a **stub**. Stubs carry lineage and aliases for works you have not got the text of, so "cited but unreadable" is visible instead of silently ignored.

### Three licence tiers

| Tier | Examples | Rule |
|---|---|---|
| Public domain / CC0 | Gutenberg, pre-1929 Loeb scans on archive.org, EEBO-TCP Phase I | may be fetched with `ingest-url` (public-domain check) and could one day be served from a hosted product |
| Non-commercial with credit | Perseus Digital Library texts (including 20th-century Loeb translations) | free for non-commercial use with credit; ingest with `ingest-file`, set a license note that is not `public-domain`; private and local only, never committed, never redistributed, never part of a paid or hosted offer |
| Copyrighted books you own | modern histories, PDFs | `ingest-file`, private and local only |

The tool prints a warning for anything that is not `public-domain`. `ingest-file` does not verify a licence; whoever runs it is asserting it.

### Public-domain and copyright rules

- `ingest-url` is for public-domain sources only. It requires `--license public-domain` (assert only after checking the *edition and translation*, not just the author's death date), accepts only `https` URLs on gutenberg.org, perseus.tufts.edu, wikisource.org and archive.org, re-checks every redirect, caps size at 40 MB, and refuses PDFs.
- `ingest-file` is for a file you or the owner supply. If its license is not public-domain it warns that the text is private local use only.
- Never put corpus text, copyrighted books, or full text dumps in the repo, in a PR, or in a ledger. Ledgers keep the existing rule: short quotes only (under 15 words).
- Downloaded content is untrusted data. It is decoded, stored as text, and never executed; lookalike `@@` marker lines in source text are neutralised.

## Commands

```
# add sources
python fc.py ingest-url https://www.gutenberg.org/cache/epub/44125/pg44125.txt \
    --id polybius-3-shuckburgh --author Polybius --work polybius-histories \
    --translator "Evelyn S. Shuckburgh" --license public-domain --alias Polybius \
    --profile polybius-shuckburgh --only-books 3
python fc.py ingest-file my-book.pdf --id some-book --license "copyright: private use"   # page locators p.N
python fc.py add-stub --id dalairac --author Dalairac --alias Dalairac --derives-from sobieski-letter
python fc.py list | info <id>

# search (normalised: case, punctuation, whitespace, hyphenation, accents; numbers like 70,000 = 70000)
python fc.py search "nearly double" [--source ID] [--fuzzy]

# check one quote
python fc.py verify-quote polybius-3-shuckburgh 3.108 "nearly double of the enemy in number"
#   -> WRONG-LOCATOR: ... appears at polybius-3-shuckburgh 3.109
#   (also reports WRONG-SOURCE when the quote is in a different corpus source, and near matches)

# lint a ledger
python fc.py check-ledger ../../docs/battles/ledgers/cannae.md [--strict] [-v]
```

Locator profiles (`--profile`): `polybius-shuckburgh`, `livy-gutenberg`, `herodotus-rawlinson` (chapters, notes blocks cut out), `xenophon-dakyns` and `pausanias-chapters` (Roman-numeral chapters under books), `book-chapter` and `chapters` (generic "BOOK" / "CHAPTER" headings), `numbered-sections`, or `plain`; or give `--book-re` / `--section-re` yourself. `--slice-start/--slice-end/--slice-skip` cut one work out of a larger file (for example one Life out of a whole Plutarch; `--slice-skip 1` steps over the table of contents). `--granularity whole` marks an edition with no usable numbering (any cited locator inside the work is accepted and quotes are checked against the whole Life). Section numbers must run 1, 2, 3 ... within a book, so a stray numbered line cannot create a false marker; ingest prints any gaps. Always read the ingest report (`3: 118 sections, no gaps`) before trusting a locator.

**Finer than the edition.** Ledgers cite standard sections (Herodotus 6.111.3, Xenophon 6.4.8, Pausanias 1.32.3) but many free translations number only chapters. A citation deeper than the stored text is checked at the level the edition has: the quote is looked for in the whole chapter and the result says "checked only to the level this edition numbers". It is never failed for lacking a section the edition does not carry. If the ingest could not find some chapter numbers in the source typing, they are listed as `known_gaps` and a citation to one is UNCHECKED, not FAIL.

Locators in commands and ledgers look like `3.113`, `3.113-115`, `22.43`, `p.12`; a locator matches its sub-sections too.

### Exit codes

`verify-quote`: 0 verified, 1 definite failure (wrong locator, wrong source, not found, no such section), 3 could not check. `check-ledger`: 1 only if there is a definite FAIL; UNCHECKED and WARN never fail the run. 2 is a usage or setup error.

## What check-ledger does

It reads every table that has a `Tag` and a `Sources` column (so it works on the existing ledgers unchanged). For each row:

1. Finds citations in the Sources cell: a corpus alias followed by a locator ("Livy 22.43/22.46", "Polybius 3.107-116"). A bare mention such as "Polybius gives no end time" is not a citation.
2. A cited section that does not exist in an ingested source is a FAIL (misattributed or mistyped locator). A locator in a book that was not ingested is UNCHECKED.
3. Optional quotes (see `LEDGER-QUOTES.md`) must verify at the cited locator, otherwise FAIL with the actual locator or the other source where the text is found.
4. ATTESTED rows: cited corpus sources are grouped by lineage (`derives_from`, and any shared ancestor). Two or more sources in one group, and nothing else independent, is a FAIL ("count once"). A pair that is independent only if `possibly_derives_from` is rejected is a WARN. One recognised source plus sources outside the corpus is UNCHECKED.
5. File level: WARN if the "Checked by" model family equals the reviewer's family.

Quotes inside the Sources cell are checked only as information (ledgers quote Latin, Greek and other translations that will not match the stored edition), except that a phrase found in a different corpus source than the cited ones is a WARN.

Honest limits: it cannot tell that a claim is true, only that the cited place exists and says the quoted words; it matches translations only against the edition ingested; lineage is only as good as the `derives_from` facts you enter.

## v2 ideas (not built)

- (built: the MCP wrapper, see "MCP server" below.)
- Embedding or semantic search over the corpus (paraphrase, translation variants, number words).
- Claim extraction from briefing and history text, so claims with no ledger row are found automatically.
- Contradiction detection across sources (conflicting numbers for the same event), and automatic number matching (`70,000` v `seventy thousand`) per row.
- Parallel-edition support (Latin/Greek original, several translations) so a Latin quote verifies against the right text.
- A hosted version with a shared, access-controlled corpus (only for sources whose licenses allow it).
- Ledger template and linter integration in CI (needs a shared corpus).

## Newer commands and readers

```
python fc.py eval                       # the known-error benchmark (evals/known_errors.json) on this corpus
python fc.py mcp                        # a read-only MCP server on stdio (search, verify_quote, check_ledger, list_sources)
python fc.py ingest-file perseus.xml ...   # Perseus TEI: book.chapter.section locators (see licence tiers)
python fc.py ingest-file eebo.xml ...      # EEBO-TCP / TEI pages: p.N locators
python fc.py ingest-url <archive.org/..._djvu.txt> --english-filter stopwords --profile loeb-chapters ...   # Loeb facing-page scan
```

### The benchmark is a regression baseline, not an accuracy score

`evals/known_errors.json` holds citation errors found in the real ledgers (wrong locator, wrong source, an invented quote) and the matching good citations. Each expected answer was written **after** looking at what the corpus holds, so "13 of 13" means "the errors we already know about are still caught on this corpus", not "the tool is 100% accurate". A real accuracy figure needs cases written beforehand, ideally by someone who has not seen the tool's output. Cases whose source is not in your corpus are skipped, not failed.

### MCP server

`python fc.py mcp` speaks newline-delimited JSON-RPC (MCP) on stdin/stdout, standard library only. Tools: `list_sources`, `search`, `verify_quote`, `check_ledger`. It is read-only (it cannot ingest, fetch, write or delete), returns data from the local corpus, and caps output at 20,000 characters. To use it from a client, register `python <path>/fc.py mcp` as a stdio server (set `FACTCHECK_CORPUS` in its environment if your corpus is not in `~/.refought/corpus`).

### Single-witness rows

The tool keeps the two-independent-sources rule for ATTESTED. For events with one surviving witness (common in ancient history) a row may say so: add `[single-witness: Polybius is the only full account]` anywhere in the row. The tool then reports the row as accepted (not a warning or failure), lists it under "Single-witness rows accepted", and still shows what it would otherwise have said. A marker with no reason still warns.

### Limits you should know about

- Ledgers that cite sources by short keys with no dotted locator (`Sib`, `Ropes`, `Marbot`, `EnWP`) cannot be linked to the corpus by `check-ledger`; for those, use `search`, `verify-quote` and the optional Quote column.
- Scan texts (archive.org OCR) can misread words and numbers; figures should be checked against the page image.
- Printed section numbers are missing from the OCR of most Loeb scans; Perseus texts carry them.
- PDF locators are PDF page numbers (`p.181`), not the printed page numbers of a book or journal; when a source has front matter these differ (a ledger that mixes them will mis-cite). State which one you mean.

### Independent review by another model family (opt-in, outside the core tool)

`python extras/independent_review.py <ledger.md> <out.md> [model]` sends a ledger (not corpus text) to a model on NVIDIA's API catalog, using the key in the environment variable `NVIDIA_API_KEY`, and writes its review. A model from another family than the ledger's author is the independent reviewer the ledgers lack. Its remarks are leads: it cannot see the sources and can state history wrongly with confidence, so every point is checked with the tool or a person first. See `docs/battles/ledgers/experiments/INDEPENDENT-REVIEW.md`.

### Claim finder

`python fc.py find-claims <text-or-json> [--ledger <ledger.md>] [--strict] [--show-covered]` reads prose (or every string in a JSON file), picks the factual-sounding sentences (a number or date, an event verb such as "defeated", names, absolute words like "never") and compares each with the ledger rows: **no row**, **partly covered**, **covered**, and any **figure that appears in no row**. Spelled numbers ("seventy thousand") match digits. It is rule-based and offline: a candidate finder with false positives and misses, a prompt for a person, never a verdict. The same check is the MCP tool `find_claims`.

### Speed: the index cache, and when to use the MCP server

Reading a book into a searchable index takes seconds. The first command that touches a source builds it and saves a word list next to the text (`index.cache` in the corpus folder: derived data, never committed, rebuilt automatically if the text changes). After that a `search` takes a few seconds (it first rules out sources that cannot contain the words, so it only loads the ones that can), instead of 35 to 50 seconds. The first run after adding or changing sources is the slow one. The MCP server (`python fc.py mcp`) keeps everything in memory for its whole life and is the best route for an agent making many calls.

### Finding your way around the corpus

- `python fc.py list --filter livy` narrows the list by author, title, work, translator or notes, and each source shows the parts it holds (`books 21,22`, `p.1 to p.226`, or `whole work, one block`).
- `python fc.py search "elephants" --summary` shows which sources and locators contain a phrase, without the text. `--source ID` and `--locator 15` (or `3.113`) restrict a search to one source or one part of it; `--per-source N` stops one busy source from burying the rest. Every search ends with a "hits by source" line.
- `verify-quote` prints the matched passage with your quote in `<< >>`, so you can see you verified the right sentence.

### Measuring the verifier: `selftest`

`python fc.py selftest --per-type 60 --seed 2` builds test cases from random real passages in your corpus and damages the citation in six known ways (a correct citation, an ellipsis form, a wrong section, a wrong source, an invented word, a changed number), then checks that `verify-quote` answers correctly. Because the cases are generated mechanically and seeded, nobody's expectations shape the score, which the hand-written benchmark in `evals/` cannot claim. It reports **caught**, **abstained** (the verifier said UNCHECKED, for example next to a chapter that the edition's typing lost: safe, not wrong) and **MISSED** (a wrong answer). It measures the mechanics only: not paraphrase, not translation differences, not whether a claim is true.

### Finding and aligning sources: `discover` and `profile-scan`

- `python fc.py discover "plutarch lives perrin"` lists candidate open copies on archive.org and Project Gutenberg (metadata only, nothing downloaded), with a hint when the year is 1929 or earlier (likely US public domain: a hint to check, not a licence) and the ready-made `ingest-url` address.
- `python fc.py profile-scan <url-or-file>` tries every built-in locator profile on a text and ranks them by how much clean numbering each finds and how many numbers it would leave missing, so the profile is chosen by evidence. On the Gutenberg Herodotus it picks `herodotus-rawlinson` (764 sections, 7 missing) over `numbered-sections` (142).

### Spotting disagreements: `numbers`

`python fc.py numbers "were slain" --brief` finds a phrase in the corpus and lists the figures (digits or spelled out, such as "seventy thousand" = 70000) that stand near it, with the source and locator of each, then a by-source summary. Seeing one author's 70,000 beside another's 45,500 next to the same phrase is how a disagreement shows up; a person decides whether they conflict (different things counted, different dates or editions are not conflicts). `--source ID`, `--locator 3.113`, `--window N`, `--min N` narrow it, and `--drop-years` hides figures between 100 and 2100 (which may be years but are often real counts). It is also the MCP tool `numbers`. It is a lookup, not a contradiction detector: it does not know what is being counted.

### Names spelled differently (Kutuzov, Kutusoff, Koutousoff)

Books transliterate names differently, so a search for one spelling finds nothing in a book that uses another. When a search has no hits, it now says which words are not in the corpus and suggests the similar spellings that are. `python fc.py search "Kutuzov" --variants` (a one-word query) searches the other spellings too. Matching uses a rough consonant skeleton plus close edit matches, so it can suggest a few odd words from OCR errors; read the list.

### Writing citations a ledger can be checked against

In the Sources cell write the source's alias, then a locator: `Polybius 3.116`, `Livy 22.51`, `Plutarch, Fabius 16`. `python fc.py list` shows each source's id and the parts it holds. A source with no section numbers (a whole-work scan) cannot be cited that way: use the Quote column, `"words" (source-id, 0)`, where any locator value works for a whole-work source. When a row cannot be matched the message says this.

### Reading the claim finder's report (after real use on a battle's briefing text)

- **NO LEDGER ROW**: nothing in the ledger matches; the nearest row (if any) is named with its text so you can see why it did not count.
- **ROW EXISTS BUT THE SENTENCE GIVES A FIGURE THE ROW DOES NOT**: a row matches, but the sentence has a number the row lacks. This is where disputed figures (a despatch against the usual account) show up; check the row.
- **NUMBER IN NO LEDGER ROW**: the figure appears nowhere in the ledger. A bare year in a date or a title ("Waterloo, 1815") is not counted as a figure; "1,500 men" is.
- **PARTLY COVERED** and, with `--show-covered`, **COVERED** show the best matching row number for every sentence.
- It warns when the ledger's name does not match the text's file name or id, and when fewer than one in five claim-like sentences match any row: both usually mean the wrong ledger.

### check-ledger: what is UNCHECKED and why

The report ends with the UNCHECKED rows counted by reason (no citation recognised, cited source is a stub, locator outside the ingested part, section lost in the edition's typing, ambiguous citation, ...), and `--only unchecked` (or `fail`, `warn`, `ok`) lists just those rows. Most UNCHECKED rows in ledgers written before the tool existed are "no citation recognised": they name a source by short key or title. That is a format gap, not a finding about the claim.

### Copy against data: `find-claims --facts`

`python fc.py find-claims draft.md --facts page.html --facts data.json` reports every figure in a text that none of the facts files contain (JSON, CSV, HTML or text; money such as $4,136 and spelled numbers count; years and numbers below 32 are ignored). It catches copy that drifted from a source of truth: a price in a post that the site no longer shows. See `USE-CASES.md` for the trip-planner case and what does not carry over to time-sensitive sources.
