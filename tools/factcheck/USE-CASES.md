# Using this tool outside history: what carries over, with a trip planner as the case

The tool was built for historical battle ledgers, but its core is domain-neutral: *a claim should be traceable to a named source at a named place, and a number in prose should be one the sources or data actually contain.* This note records what applies to a consumer trip-planning product (the Far Enough site, `C:\projects\travel-app`, was read for this, read-only) and what does not.

## What a trip planner publishes
A read of the project (README, TODO, a generated page, a social draft) shows three kinds of statement:

| Kind | Examples | Where it comes from | Risk |
|---|---|---|---|
| **Derived figures** | "5 nights from Toronto about $4,136; flights from $327; seen 24 November" | the pricing engine and cached fares | copy elsewhere (social posts, SEO articles, emails) drifts from the live site |
| **Hand-entered facts** | ground fares and hours (`ground.csv`, "from memory, rough"), "what to do" lines (`themes.csv`) | the owner or an agent, unsourced | wrong or stale; the to-do list already says "spot-check the ground trip prices" |
| **Claims about the world in marketing copy** | advisories, best season, visa or entry rules, "direct flights from X", distances | agents writing pages and posts | unsourced claims on a site people use to spend money |

## What helps now
1. **Copy-versus-data check (built).** `python fc.py find-claims draft.md --facts page.html --facts data.json` lists every figure in a draft that none of the facts files contain. On a real social draft checked against all generated pages, one figure ("Kingston $1,530") was on no page while the draft's other figures of 32 or more were: it is either stale or rounded differently, and worth a look before posting (not yet checked by the draft's owner). Facts files can be the generated pages, `data.json`, or a CSV. The same check is available to agents as the MCP tool `find_claims`.
2. **Claim finder on drafts.** Posts and SEO articles contain unsourced claims about places; the finder lists the factual-sounding sentences so a person decides which need a source before publishing.
3. **Sourced facts for hand-entered data.** Each `ground.csv` fare or `themes.csv` line can become a ledger row with a quote and locator from an official page (operator fare page, tourism board, government advisory), checked by `check-ledger`. This turns "from memory, rough" into "from this page, on this date".
4. **Numbers across sources.** `numbers "one-way adult fare"` style lookups put figures from several saved pages side by side.

## What does not carry over, yet
- **Time-sensitive sources.** The corpus holds books that do not change. A fare page or an advisory changes weekly. The tool needs a source type with a **retrieval date**, a **stale-after** period and a re-fetch step, and an honest "this was true on that date" in the report.
- **Structured data.** Facts here live in JSON and CSV. Today they only serve as a set of allowed figures; a row-level link (this price came from this fare record) is not built.
- **HTML pages as sources.** Ingest reads text and TEI; saved web pages should be cleaned and dated on ingest. Licensing differs (website terms), and Wikipedia and open-edit sites remain excluded.
- **Boilerplate.** The claim finder is tuned for prose; on a generated page full of tables and price rows it flags most lines (63 of 129 on one page). A "copy only" mode that skips tables and attribution lines is needed.

## Suggested first steps (for the owner of that project to decide)
1. Run `find-claims --facts` on social and SEO drafts before they are scheduled (a one-line step for the social agent).
2. Pick the 10 most-quoted hand-entered facts and give each a sourced ledger row.
3. Decide whether time-dated web sources are worth building into the tool; it is the one change that makes it useful beyond books.
