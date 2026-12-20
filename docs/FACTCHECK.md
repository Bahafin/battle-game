# Fact-check tool: how to call it

The tool moved out of this repo (it was `tools/factcheck/`). It is a separate project now: `C:\projects\factcheck` (private GitHub repo `Bahafin/factcheck`). Older ledger notes that say `tools/factcheck/` mean that project.

## Call it

Command line, from anywhere (standard library only, no network at check time):

```
python C:\projects\factcheck\fc.py check-ledger docs/battles/ledgers/<id>.md
python C:\projects\factcheck\fc.py verify-quote <source-id> <locator> "<quote>"
python C:\projects\factcheck\fc.py search "<phrase>"
python C:\projects\factcheck\fc.py find-claims <prose.md> --ledger docs/battles/ledgers/<id>.md
python C:\projects\factcheck\fc.py numbers "<phrase>"
python C:\projects\factcheck\fc.py list
```

As an MCP server (read-only; tools list_sources, search, verify_quote, check_ledger, find_claims, numbers): register `python C:\projects\factcheck\fc.py mcp` as a stdio server. Registering it is the owner's call.

Docs: `C:\projects\factcheck\README.md` (commands, corpus, ledger format).

## The corpus

The source texts are NOT in any repo. They live in `~/.factcheck/corpus` (or the older `~/.refought/corpus`, used while the new folder does not exist). Override with the environment variable `FACTCHECK_CORPUS`. Some texts (Perseus) are non-commercial and private; never copy them into this repo.

## Rules that still apply

- The tool checks that a citation exists and says what the row quotes. It does not decide what is true.
- Do not edit the tool from this repo. Report problems or feature requests to the fact-check session, or edit `C:\projects\factcheck` directly.
- Results from a run are leads: a person decides.
