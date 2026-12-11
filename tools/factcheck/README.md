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

- MCP wrapper so a session can call search / verify-quote / check-ledger directly.
- Embedding or semantic search over the corpus (paraphrase, translation variants, number words).
- Claim extraction from briefing and history text, so claims with no ledger row are found automatically.
- Contradiction detection across sources (conflicting numbers for the same event), and automatic number matching (`70,000` v `seventy thousand`) per row.
- Parallel-edition support (Latin/Greek original, several translations) so a Latin quote verifies against the right text.
- A hosted version with a shared, access-controlled corpus (only for sources whose licenses allow it).
- Ledger template and linter integration in CI (needs a shared corpus).
