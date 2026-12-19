"""What figures do the sources give near a phrase?  A first, model-free step toward spotting contradictions.

`numbers_near` finds a phrase in the corpus and lists the numbers (digits or spelled out) that stand next to it, with
the source and locator of each.  Seeing "seventy thousand" (one author) beside "forty-five thousand five hundred"
(another) next to the same phrase is how a disagreement between sources shows up; the tool puts them side by side,
each with the passage it came from, and a person decides whether they really conflict (different things counted,
different dates, a different edition).  Nothing here decides truth.
"""
from __future__ import annotations

from dataclasses import dataclass

from .claims import _numbers
from .corpus import Corpus
from .search import search


@dataclass
class Found:
    source: str
    locator: str
    figures: list[str]
    context: str


def _is_year_like(n: str) -> bool:
    return n.isdigit() and len(n) in (3, 4) and 100 <= int(n) <= 2100


def numbers_near(corpus: Corpus, phrase: str, sources: list[str] | None = None, locator: str | None = None,
                 window: int = 10, min_value: int = 10, drop_years: bool = False) -> list[Found]:
    hits = search(corpus, phrase, sources, False, window, None, locator)
    out: list[Found] = []
    for h in hits:
        keep = [n for n in _numbers(h.context)
                if n.isdigit() and int(n) >= min_value and not (drop_years and _is_year_like(n))]
        figs = sorted(keep, key=int)
        if figs:
            out.append(Found(h.source_id, h.locator, figs, h.context))
    return out


def render(found: list[Found], phrase: str, show_context: bool = True) -> str:
    if not found:
        return f"no figures found near {phrase!r} (try a different phrase, --window, or --min 1)"
    lines = []
    for f in found:
        tail = f"\n      ...{f.context}..." if show_context else ""
        lines.append(f"[{f.source} {f.locator}]  figures: {', '.join(f.figures)}{tail}")
    by: dict[str, set[str]] = {}
    for f in found:
        by.setdefault(f.source, set()).update(f.figures)
    lines += ["", f"Figures near {phrase!r}, by source:"]
    for sid, figs in sorted(by.items()):
        lines.append(f"  {sid}: {', '.join(sorted(figs, key=int))}")
    allf = set().union(*by.values())
    if len(by) > 1 and len(allf) > 1:
        lines += ["", "More than one source gives figures near this phrase: compare the passages above (different things "
                      "counted, different dates or editions are not conflicts)."]
    return "\n".join(lines)
