"""Tests use synthetic fixtures and a temporary corpus; they never touch ~/.refought."""
import contextlib
import io
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))

from factcheck import cli, ingest  # noqa: E402
from factcheck import search as search_mod  # noqa: E402
from factcheck.corpus import Corpus, CorpusError, Source, expand_locator  # noqa: E402
from factcheck.ledger import check_ledger, parse_ledger  # noqa: E402
from factcheck.search import search, verify_quote  # noqa: E402
from factcheck.textutil import norm_text  # noqa: E402

FIX = HERE / "fixtures"


def make_corpus(root: Path) -> Corpus:
    c = Corpus(root)
    meta = dict(title="Chronicle A", author="Alpha", work="alpha-work", license="public-domain", aliases=["Alpha"])
    text = (FIX / "chronicle_a.txt").read_text(encoding="utf-8")
    ingest.build_source(c, dict(id="chron-a", **meta), text, "plain", r"^BOOK ([IVXLC]+)\s*$",
                        r"^\s*(\d+)\.\s+(?=\S)", None, None)
    textb = (FIX / "chronicle_b.txt").read_text(encoding="utf-8")
    ingest.build_source(c, dict(id="chron-b", title="Chronicle B", author="Gamma", work="gamma-work",
                                license="public-domain", aliases=["Gamma"]), textb, "plain", None,
                        r"^\s*(\d+)\.\s+(?=\S)", None, "1")
    c.save(Source(id="chron-copy", title="Copy of A", author="Beta", work="beta-work", derives_from=["alpha-work"],
                  aliases=["Beta"]))
    return c


class Base(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name) / "corpus"
        self.corpus = make_corpus(self.root)

    def tearDown(self):
        self.tmp.cleanup()


class TextTests(unittest.TestCase):
    def test_normalisation(self):
        self.assertEqual(norm_text("Pro-\nclaimed,  THE   Army's  70,000!"), "proclaimed the armys 70000")
        self.assertEqual(norm_text("south-east"), "south east")

    def test_expand_locator(self):
        self.assertEqual(expand_locator("3.113-115"), ["3.113", "3.114", "3.115"])
        self.assertEqual(expand_locator("22.43"), ["22.43"])


class SegmentTests(unittest.TestCase):
    def test_sequential_and_inline_markers(self):
        raw = "BOOK I\n1. One here.\n7. stray number\n2. Two here.2. dup\nends sentence.3. Three here.\n"
        text, stats = ingest.segment_text(raw, r"^BOOK ([IVXLC]+)\s*$", r"^\s*(\d+)\.\s+(?=\S)", None, None,
                                          r"(?<=[.])(\d{1,3})\.\s+(?=[A-Z])")
        self.assertIn("@@ 1.1", text)
        self.assertIn("@@ 1.2", text)
        self.assertIn("@@ 1.3", text)
        self.assertEqual(ingest.coverage(text)["1"]["missing"], [])
        self.assertEqual(stats["skipped_numbered_lines"], [("1", 7)])

    def test_forged_marker_is_neutralised(self):
        text, _ = ingest.segment_text("@@ 9.9\nplain\n", None, None)
        self.assertNotIn("\n@@ 9.9", "\n" + text)

    def test_roman(self):
        self.assertEqual(ingest.roman_to_int("XXII"), 22)
        self.assertEqual(ingest.roman_to_int("IV"), 4)


class CorpusTests(Base):
    def test_coverage_and_sections(self):
        src = self.corpus.get("chron-a")
        self.assertEqual(src.covers, ["1", "2"])
        self.assertIn("1.3", src.locators())

    def test_refuses_corpus_inside_git_repo(self):
        bad = Path(self.tmp.name) / "repo"
        (bad / ".git").mkdir(parents=True)
        with self.assertRaises(CorpusError):
            Corpus(bad / "corpus").save(Source(id="x"))

    def test_lineage(self):
        groups = self.corpus.lineage_groups(["chron-a", "chron-copy", "chron-b"])
        self.assertEqual(len(groups), 2)

    def test_env_var(self):
        with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(self.root)}):
            self.assertEqual(Corpus().root, self.root)


class SearchTests(Base):
    def test_exact_across_hyphenation_and_case(self):
        hits = search(self.corpus, "PROCLAIMED purpose of the MARCH")
        self.assertEqual([(h.source_id, h.locator) for h in hits], [("chron-a", "1.1")])
        self.assertIn("<<", hits[0].context)

    def test_number_with_comma(self):
        self.assertEqual(search(self.corpus, "12000 archers")[0].locator, "1.2")

    def test_fuzzy(self):
        self.assertEqual(search(self.corpus, "cold wind came up from the hills of Tarn", ["chron-a"]), [])
        hits = search(self.corpus, "cold wind came up from the hills of Tarn", ["chron-a"], fuzzy=True)
        self.assertTrue(hits and hits[0].locator == "1.3" and hits[0].score < 1.0)


class VerifyTests(Base):
    def v(self, loc, quote, sid="chron-a"):
        return verify_quote(self.corpus, sid, loc, quote)

    def test_verified_and_range(self):
        self.assertEqual(self.v("1.2", "four thousand five hundred spearmen").status, "verified")
        self.assertEqual(self.v("1.1-1.3".replace("1.3", "3"), "quillon counted four thousand").status, "verified")

    def test_ellipsis(self):
        self.assertEqual(self.v("1.2", "Quillon counted ... according to the scribe Vemar").status, "verified")

    def test_wrong_locator_reports_actual(self):
        r = self.v("1.1", "a cold wind came down from the fictional hills")
        self.assertEqual(r.status, "wrong-locator")
        self.assertEqual(r.actual, [("chron-a", "1.3")])

    def test_wrong_source(self):
        r = self.v("1.3", "soldiers of Quillon shivered at the ford")
        self.assertEqual(r.status, "wrong-source")
        self.assertEqual(r.actual[0][0], "chron-b")

    def test_not_found_and_near(self):
        self.assertEqual(self.v("1.2", "no such words appear anywhere at all").status, "not-found")
        r = self.v("1.3", "a cold wind came down from the distant fictional hills of Tarn")
        self.assertIn(r.status, ("near", "wrong-locator"))

    def test_locator_missing_and_uncovered(self):
        self.assertEqual(self.v("1.9", "anything at all here").status, "locator-missing")
        self.assertEqual(self.v("7.1", "anything at all here").status, "unchecked")

    def test_stub_has_no_text(self):
        self.assertEqual(self.v("1.1", "a b c d", "chron-copy").status, "no-text")


class LedgerTests(Base):
    def run_ledger(self, strict=False):
        led = parse_ledger(FIX / "ledger.md")
        res = check_ledger(self.corpus, led, strict)
        return {r.rid: r for r in led.rows}, led, res

    def levels(self, row):
        return {f.level for f in row.findings}

    def test_independent_row_with_verified_quote_is_clean(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["1"].status, "ok")

    def test_non_independent_pair_fails(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["2"].status, "fail")
        self.assertIn("NOT independent", rows["2"].findings[-1].text)

    def test_missing_locator_fails(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["3"].status, "fail")

    def test_quote_at_wrong_locator_fails(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["4"].status, "fail")
        self.assertIn("chron-a 1.3", " ".join(f.text for f in rows["4"].findings))

    def test_unknown_source_is_unchecked_not_fail(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["5"].status, "unchecked")

    def test_scenario_row_not_checked_for_independence(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["6"].status, "ok")

    def test_quote_in_other_source_fails(self):
        rows, _, _ = self.run_ledger()
        self.assertEqual(rows["7"].status, "fail")

    def test_quote_lines_and_family_note(self):
        rows, led, res = self.run_ledger()
        self.assertTrue(any("row 6" in str(f.text) or "cold wind" in f.text for f in rows["6"].findings))
        fails = [f for _, f in res["free"] if f.level == "fail"]
        self.assertEqual(len(fails), 1)
        self.assertTrue(any("same model family" in f.text for f in res["notes"]))

    def test_exit_code(self):
        buf = io.StringIO()
        with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(self.root)}), contextlib.redirect_stdout(buf):
            code = cli.main(["check-ledger", str(FIX / "ledger.md")])
        self.assertEqual(code, 1)
        self.assertIn("NOT independent", buf.getvalue())

    def test_weak_lineage_warns_only(self):
        self.corpus.save(Source(id="chron-weak", title="W", author="Wick", work="wick-work",
                                possibly_derives_from=["alpha-work"], aliases=["Wick"]))
        text = "| # | Claim | Tag | Sources |\n|---|---|---|---|\n| 1 | c | [ATTESTED] | Alpha 1.1; Wick 4.4 |\n"
        p = Path(self.tmp.name) / "l.md"
        p.write_text(text, encoding="utf-8")
        led = parse_ledger(p)
        check_ledger(self.corpus, led)
        # the stub (no text) is reported as UNCHECKED, which outranks the lineage WARN in the row status;
        # the WARN itself must still be present, and it must not be a FAIL
        self.assertNotEqual(led.rows[0].status, "fail")
        self.assertTrue(any(f.level == "warn" and "disputed derivation" in f.text for f in led.rows[0].findings))
        self.assertTrue(any(f.level == "unchecked" and "stub" in f.text for f in led.rows[0].findings))

    def test_work_title_after_alias(self):
        from factcheck.ledger import extract_cites
        cites, _ = extract_cites(self.corpus, "Alpha *Fabius* 1.2; Gamma Hellenica 1.1-2")
        self.assertEqual([(c.source_id, c.locators) for c in cites],
                         [("chron-a", ["1.2"]), ("chron-b", ["1.1-2"])])
        cites, unknown = extract_cites(self.corpus, "Alpha 1.1, Zeta *Fabius* 15.1 (x)")
        self.assertEqual([(c.source_id, c.locators) for c in cites], [("chron-a", ["1.1"])])
        self.assertEqual(unknown, ["Zeta"])

    def test_shared_alias_resolves_each_cite_to_the_right_source(self):
        from factcheck.ledger import extract_cites
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            for sid, body in (("herod-a", "BOOK I.\n1. alpha words here.\nBOOK II.\n1. beta words.\n"),
                              ("herod-b", "BOOK VI.\n1. gamma words here.\n")):
                ingest.build_source(c, dict(id=sid, title="Histories", author="Herodotus", work="herod",
                                            license="public-domain", aliases=["Herodotus"]), body,
                                    "herodotus-rawlinson", None, None, None, None)
            cites, unknown = extract_cites(c, "Herodotus 1.1; Herodotus 6.1")
            self.assertEqual([(x.source_id, x.locators) for x in cites], [("herod-a", ["1.1"]), ("herod-b", ["6.1"])])
            self.assertEqual(unknown, [])

    def test_titled_cite_matching_no_whole_work_source_is_not_guessed(self):
        from factcheck.ledger import extract_cites
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            for title in ("Aardvark", "Fabius"):  # the cited Life sorts FIRST, so a "last wins" bug would miss it
                ingest.build_source(c, dict(id="plut-" + title.lower(), title=title, author="Plutarch",
                                            work="plut-" + title.lower(), license="public-domain",
                                            aliases=["Plutarch"], granularity="whole"),
                                    "LIFE\ntext of " + title + "\n", "plain", None, None, None, None)
            cites, unknown = extract_cites(c, "Plutarch, Aardvark 3.1")
            self.assertEqual([x.source_id for x in cites], ["plut-aardvark"])
            cites, unknown = extract_cites(c, "Plutarch, Cimon 13.4")
            self.assertEqual(cites, [])
            self.assertTrue(any("ambiguous" in u for u in unknown))
            cites, unknown = extract_cites(c, "Plutarch 13.4")  # no title, two Lives: still ambiguous
            self.assertEqual(cites, [])

    def test_cite_to_stub_is_unchecked_not_silent(self):
        p = Path(self.tmp.name) / "stub.md"
        p.write_text("| # | Claim | Tag | Sources |\n|---|---|---|---|\n| 1 | c | ATTESTED | Beta 1.1 |\n",
                     encoding="utf-8")
        led = parse_ledger(p)
        check_ledger(self.corpus, led)
        self.assertEqual(led.rows[0].status, "unchecked")
        self.assertTrue(any("stub" in f.text for f in led.rows[0].findings))

    def test_lost_chapter_number_becomes_a_known_gap_and_is_not_failed(self):
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            raw3 = ("BOOK VII. THE SEVENTH BOOK\n1. one words.\n2. two words alpha beta gamma delta.\n"
                    "4. four words epsilon zeta eta theta.\n5. five words.\n6. six words.\n9. nine words.\n")
            src, _ = ingest.build_source(c, dict(id="h", title="H", author="Herodotus", work="h",
                                                 license="public-domain", aliases=["Herodotus"]), raw3,
                                         "herodotus-rawlinson", None, None, None, None)
            self.assertEqual(src.known_gaps, ["7.3", "7.7", "7.8"])
            self.assertEqual(search_mod.locator_status(src, "7.3"), "unchecked")
            v = verify_quote(c, "h", "7.3", "four words epsilon zeta")
            self.assertEqual(v.status, "unchecked")
            self.assertIn("lost", v.message)
            # quote really sits at 7.4, cited at the neighbouring 7.2: next to a gap, so not a hard failure
            v = verify_quote(c, "h", "7.2", "four words epsilon zeta eta")
            self.assertEqual(v.status, "unchecked")

    def test_tei_pages_become_p_locators_and_header_is_dropped(self):
        xml = ("<TEI><teiHeader><fileDesc>HEADER WORDS MUST NOT APPEAR</fileDesc></teiHeader><text><body>"
               "<pb facs='tcp:1:1'/><p>Title page words.</p>"
               "<pb n='1' facs='tcp:1:2'/><p>The Turks besieged the city of Vienna with a great army.</p>"
               "<pb n='1' facs='tcp:1:2'/><p>Second half of the same page.</p>"
               "<pb n='2' facs='tcp:1:3'/><p>@@ p.99 forged marker line</p>"
               "</body></text></TEI>")
        with tempfile.TemporaryDirectory() as d:
            f = Path(d) / "t.xml"
            f.write_text(xml, encoding="utf-8")
            text, marked = ingest.read_local(f)
            self.assertTrue(marked)
            self.assertNotIn("HEADER WORDS", text)
            self.assertIn("@@ img.1", text)
            self.assertEqual(text.count("@@ p.1\n"), 1)  # the repeated <pb n='1'> stays one segment
            self.assertIn("Second half of the same page", text)
            self.assertNotIn("\n@@ p.99", text)
            c = Corpus(Path(d) / "corpus")
            ingest.build_source(c, dict(id="t", title="T", author="Dalairac", license="public-domain",
                                        aliases=["Dalairac"]), text, "plain", None, None, None, None, pages=True)
            self.assertTrue(verify_quote(c, "t", "p.1", "besieged the city of Vienna").ok)
            self.assertEqual(verify_quote(c, "t", "p.2", "besieged the city of Vienna").status, "wrong-locator")

    def test_two_translations_of_one_life_prefer_the_chapter_numbered_one(self):
        from factcheck.ledger import extract_cites
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            ingest.build_source(c, dict(id="fab-dryden", title="Fabius", author="Plutarch", work="plut-fabius",
                                        license="public-domain", aliases=["Plutarch", "Plutarch Fabius"],
                                        granularity="whole"), "LIFE\nwhole life words\n", "plain",
                                None, None, None, None)
            ingest.build_source(c, dict(id="fab-perrin", title="Fabius", author="Plutarch", work="plut-fabius",
                                        license="public-domain", aliases=["Plutarch", "Plutarch Fabius"]),
                                "XV. chapter fifteen words here.\nXVI. chapter sixteen words here.\n",
                                "loeb-chapters", None, None, None, None)
            for cell in ("Plutarch, Fabius 16.1", "Plutarch *Fabius* 16.1"):
                cites, unknown = extract_cites(c, cell)
                self.assertEqual([x.source_id for x in cites], ["fab-perrin"], cell)
                self.assertEqual(unknown, [], cell)

    def test_book_level_only_edition_and_stub_preference(self):
        from factcheck.ledger import extract_cites
        raw = "BOOK I.\nfirst book words about marathon and ten thousand citizens\nBOOK II.\nsecond book words\n"
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            ingest.build_source(c, dict(id="jus", title="Epitome", author="Justin", work="jus",
                                        license="public-domain", aliases=["Justin"]), raw, "plain",
                                r"^BOOK ([IVXLC]+)\.", None, None, None)
            c.save(Source(id="jus-stub", title="Epitome stub", author="Justin", work="jus-stub", aliases=["Justin"]))
            src = c.get("jus")
            self.assertEqual(search_mod.locator_status(src, "1.9.9"), "ok")   # deeper than book level: fine
            self.assertEqual(search_mod.locator_status(src, "3.1"), "unchecked")  # book 3 not ingested
            v = verify_quote(c, "jus", "1.9.9", "ten thousand citizens")
            self.assertTrue(v.ok)
            self.assertEqual(verify_quote(c, "jus", "2.1", "ten thousand citizens").status, "wrong-locator")
            cites, unknown = extract_cites(c, "Justin 1.9.9")  # the readable source beats the stub with the same alias
            self.assertEqual([x.source_id for x in cites], ["jus"])
            self.assertEqual(unknown, [])


class IngestSafetyTests(unittest.TestCase):
    def test_host_allowlist(self):
        self.assertTrue(ingest.host_allowed("https://www.gutenberg.org/cache/epub/1/pg1.txt"))
        self.assertTrue(ingest.host_allowed("https://en.wikisource.org/wiki/X"))
        self.assertFalse(ingest.host_allowed("http://www.gutenberg.org/x"))
        self.assertFalse(ingest.host_allowed("https://evilgutenberg.org/x"))
        self.assertFalse(ingest.host_allowed("https://example.com/book.txt"))

    def test_url_ingest_needs_public_domain(self):
        with self.assertRaises(CorpusError):
            ingest.check_license("", remote=True)
        self.assertEqual(ingest.check_license("public-domain", remote=True), [])
        self.assertTrue(ingest.check_license("copyright", remote=False))

    def test_pdf_without_tools_says_so(self):
        with mock.patch.object(ingest, "find_pdftotext", return_value=None), \
                mock.patch.dict(sys.modules, {"fitz": None}):
            with self.assertRaises(CorpusError) as cm:
                ingest.pdf_pages(Path("nope.pdf"))
        self.assertIn("neither", str(cm.exception))

    def test_strip_gutenberg(self):
        t = "head\n*** START OF THE PROJECT GUTENBERG EBOOK X ***\nbody\n*** END OF THE PROJECT GUTENBERG EBOOK X ***\nlicense"
        self.assertEqual(ingest.strip_gutenberg(t).strip(), "body")

    def test_html_is_text(self):
        self.assertEqual(ingest.html_to_text("<p>a<script>x()</script></p><p>b</p>").split(), ["a", "b"])


class CliTests(unittest.TestCase):
    def test_ingest_file_and_search_roundtrip(self):
        with tempfile.TemporaryDirectory() as d, mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": d + "/c"}):
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                self.assertEqual(cli.main(["ingest-file", str(FIX / "chronicle_b.txt"), "--id", "chron-b",
                                           "--alias", "Gamma", "--profile", "numbered-sections", "--book", "1",
                                           "--license", "public-domain"]), 0)
                self.assertEqual(cli.main(["search", "cold wind came down"]), 0)
                self.assertEqual(cli.main(["verify-quote", "chron-b", "1.1", "the hills of Tarn"]), 0)
                self.assertEqual(cli.main(["verify-quote", "chron-b", "1.2", "the hills of Tarn"]), 1)
            self.assertIn("[chron-b 1.1]", out.getvalue())

class ProfileTests(unittest.TestCase):
    def _corpus(self, tmp):
        return Corpus(Path(tmp) / "corpus")

    def test_herodotus_heading_with_title_and_notes_cut(self):
        raw = ("BOOK VI. THE SIXTH BOOK OF THE HISTORIES\n1. First chapter text here.\n2. Second chapter.\n"
               "NOTES TO BOOK VI.\n3. a note that must not become chapter 3.\n"
               "BOOK VII. THE SEVENTH BOOK\n1. Seventh first.\n")
        prof = ingest.PROFILES["herodotus-rawlinson"]
        text, _ = ingest.segment_text(raw, prof["book_re"], prof["section_re"], stop_re=prof["stop_re"])
        self.assertIn("@@ 6.2", text)
        self.assertNotIn("@@ 6.3", text)
        self.assertNotIn("must not become", text)
        self.assertIn("@@ 7.1", text)

    def test_roman_chapters_under_book(self):
        prof = ingest.PROFILES["xenophon-dakyns"]
        raw = "preface\nBOOK VI\n\nI\nfirst chapter words\n\nII\nsecond chapter words\nBOOK VII\nI\nnext\n"
        text, _ = ingest.segment_text(raw, prof["book_re"], prof["section_re"])
        self.assertEqual(ingest.coverage(text)["6"]["sections"], 2)
        self.assertIn("@@ 7.1", text)
        prof = ingest.PROFILES["pausanias-chapters"]
        text, _ = ingest.segment_text("BOOK I.--ATTICA.\nCHAPTER I.\nsome text\nCHAPTER II.\nmore\n",
                                      prof["book_re"], prof["section_re"])
        self.assertIn("@@ 1.2", text)

    def test_slice_one_life_out_of_a_file(self):
        raw = "CONTENTS\nFABIUS\nPELOPIDAS\nFABIUS\nlife text\nCOMPARISON OF X WITH FABIUS\nmore\n"
        out = ingest.slice_text(raw, r"^FABIUS\s*$", r"^COMPARISON", skip=1)
        self.assertIn("life text", out)
        self.assertNotIn("PELOPIDAS", out)
        self.assertNotIn("more", out)
        with self.assertRaises(CorpusError):
            ingest.slice_text(raw, r"^NOSUCH", None)

    def test_citation_deeper_than_the_edition_is_checked_coarsely_not_failed(self):
        with tempfile.TemporaryDirectory() as d:
            c = self._corpus(d)
            raw = "BOOK VI\nI\nplain words about a battle at noon\nII\nother words\n"
            ingest.build_source(c, dict(id="xen", title="Hellenica", author="Xenophon", work="xen-work",
                                        license="public-domain", aliases=["Xenophon"]), raw, "xenophon-dakyns",
                                None, None, None, None)
            src = c.get("xen")
            self.assertEqual(search_mod.locator_status(src, "6.1.8"), "ok")
            self.assertEqual(search_mod.locator_status(src, "6.3.1"), "missing")
            v = verify_quote(c, "xen", "6.1.8", "words about a battle at noon")
            self.assertTrue(v.ok)
            self.assertIn("checked only to the level", v.message)
            self.assertEqual(verify_quote(c, "xen", "6.2.1", "words about a battle at noon").status, "wrong-locator")

    def test_whole_work_source_and_title_pick(self):
        with tempfile.TemporaryDirectory() as d:
            c = self._corpus(d)
            for sid, title, body in (("plut-fab", "Fabius", "the dictator delayed and wore Hannibal down"),
                                     ("plut-pel", "Pelopidas", "the sacred band stood at Thebes")):
                ingest.build_source(c, dict(id=sid, title=title, author="Plutarch", work="plut-" + title.lower(),
                                            license="public-domain", aliases=["Plutarch"], granularity="whole"),
                                    "LIFE\n" + body + "\n", "plain", None, None, None, None)
            self.assertTrue(verify_quote(c, "plut-fab", "16.1", "dictator delayed and wore hannibal").ok)
            self.assertEqual(verify_quote(c, "plut-fab", "16.1", "sacred band stood at thebes").status,
                             "wrong-source")
            p = Path(d) / "l.md"
            p.write_text("| # | Claim | Tag | Sources |\n|---|---|---|---|\n"
                         "| 1 | x | ATTESTED | Plutarch, Pelopidas 20.1 |\n", encoding="utf-8")
            led = parse_ledger(p)
            result = check_ledger(c, led)
            texts = " ".join(f.text for f in led.rows[0].findings)
            self.assertNotIn("no such section", texts)
            self.assertEqual(result["counts"]["fail"], 0)


if __name__ == "__main__":
    unittest.main()
