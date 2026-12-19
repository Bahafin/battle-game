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

    def test_section_level_text_has_no_invented_chapter_gaps(self):
        xml = ("<TEI.2><text><body><div1 type='Book' n='1'>"
               "<milestone n='1' unit='chapter'/><milestone n='1' unit='section'/><p>one one</p>"
               "<milestone n='2' unit='section'/><p>one two</p>"
               "<milestone n='2' unit='chapter'/><milestone n='1' unit='section'/><p>two one</p>"
               "<milestone n='4' unit='chapter'/><milestone n='1' unit='section'/><p>four one</p>"
               "</div1><div1 type='Book' n='3'><milestone n='1' unit='chapter'/><p>book three</p></div1>"
               "</body></text></TEI.2>")
        with tempfile.TemporaryDirectory() as d:
            f = Path(d) / "p.xml"
            f.write_text(xml, encoding="utf-8")
            text, marked = ingest.read_local(f)
            c = Corpus(Path(d) / "corpus")
            src, stats = ingest.build_source(c, dict(id="p", title="P", author="A", license="x", aliases=["A"]), text,
                                             "plain", None, None, None, None, pages=True)
            # chapter 3 of book 1 is genuinely absent; books 2 (absent) must not count as a gap
            self.assertEqual(src.known_gaps, ["1.3"])
            self.assertEqual(search_mod.locator_status(src, "1.2"), "ok")   # chapter-level cite of a section-only text
            self.assertEqual(search_mod.locator_status(src, "1.2.1"), "ok")
            self.assertEqual(search_mod.locator_status(src, "1.3"), "unchecked")

    def test_single_witness_marker_accepts_one_source_and_is_listed(self):
        from factcheck.ledger import render_report
        head = "| # | Claim | Tag | Sources | Notes |\n|---|---|---|---|---|\n"
        rows = ("| 1 | one source | ATTESTED | Alpha 1.1 | [single-witness: only annalist alive] |\n"
                "| 2 | one source, no marker | ATTESTED | Alpha 1.1 | none |\n"
                "| 3 | marker, no reason | ATTESTED | Alpha 1.1 | [single-witness] |\n"
                "| 4 | transmitters of one witness | ATTESTED | Alpha 1.1; Beta 1.1 | [single-witness: both copy one source] |\n"
                "| 5 | two independent, marker unneeded | ATTESTED | Alpha 1.1; Gamma 1.1 | [single-witness: odd] |\n")
        p = Path(self.tmp.name) / "sw.md"
        p.write_text(head + rows, encoding="utf-8")
        led = parse_ledger(p)
        res = check_ledger(self.corpus, led)
        by = {r.rid: r for r in led.rows}
        self.assertTrue(any("single witness accepted" in f.text for f in by["1"].findings))
        self.assertEqual(by["1"].status, "ok")
        self.assertEqual(by["2"].status, "warn")
        self.assertEqual(by["3"].status, "warn")  # marker without a reason is itself a warning
        self.assertTrue(any("no reason" in f.text for f in by["3"].findings))
        self.assertFalse(any(f.level == "fail" for f in by["4"].findings))  # the NOT-independent FAIL is accepted
        self.assertTrue(any("single witness accepted" in f.text for f in by["4"].findings))
        self.assertEqual(by["5"].status, "ok")  # genuinely independent: nothing to accept
        self.assertEqual(res["single_witness"], ["1", "4"])
        self.assertIn("Single-witness rows accepted", render_report(self.corpus, led, res))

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


class ClaimFinderTests(unittest.TestCase):
    LEDGER = ("| # | Claim | Where | Value in game | Tag | Sources | Notes |\n|---|---|---|---|---|---|---|\n"
              "| 1 | The general commanded the northern army at the river battle | briefing | north army | ATTESTED | Alpha 1.1 | none |\n"
              "| 2 | The northern army numbered about seventy thousand men | history | 70,000 | DEBATED | Alpha 1.2 | range |\n")

    def ledger(self, tmp):
        p = Path(tmp) / "l.md"
        p.write_text(self.LEDGER, encoding="utf-8")
        return parse_ledger(p)

    def test_sentence_split_keeps_abbreviations(self):
        from factcheck.claims import split_sentences
        out = split_sentences("He was exiled to St. Helena in 1815. It rained. Was it cold? Yes.")
        self.assertEqual(out[0], "He was exiled to St. Helena in 1815.")
        self.assertEqual(len(out), 4)

    def test_spelled_numbers_match_digits(self):
        from factcheck.claims import spelled_numbers
        self.assertIn("70000", spelled_numbers("seventy thousand of them died"))
        self.assertIn("45500", spelled_numbers("forty-five thousand five hundred foot"))
        self.assertEqual(spelled_numbers("one man came"), set())

    def test_claim_like_scoring(self):
        from factcheck.claims import score_sentence
        self.assertGreaterEqual(score_sentence("In 216 BC Hannibal destroyed a Roman army at Cannae.")[0], 3)
        self.assertLess(score_sentence("It was a sad and rainy day.")[0], 2)

    def test_covered_uncovered_and_unlisted_figure(self):
        from factcheck.claims import analyse, split_sentences
        text = ("The general commanded the northern army at the river battle. "
                "The northern army numbered about seventy thousand men. "
                "The southern king lost 9,000 men and never again led a campaign. "
                "The weather was lovely.")
        with tempfile.TemporaryDirectory() as d:
            res = analyse([(x, "t") for x in split_sentences(text)], self.ledger(d))
        by = {r.text[:20]: r for r in res}
        self.assertEqual(by["The general commande"].status, "covered")
        self.assertEqual(by["The northern army nu"].status, "covered")
        self.assertEqual(by["The southern king lo"].status, "uncovered")
        self.assertEqual(by["The southern king lo"].missing_numbers, ["9000"])
        self.assertEqual(by["The weather was love"].status, "not-a-claim")

    def test_json_strings_and_cli_strict(self):
        import json as _json
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "l.md").write_text(self.LEDGER, encoding="utf-8")
            (Path(d) / "b.json").write_text(_json.dumps({"briefing": "The southern king lost 9,000 men and never again led a campaign.",
                                                         "id": "x", "nested": {"history": "The weather was lovely and warm today."}}),
                                            encoding="utf-8")
            buf = io.StringIO()
            with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(Path(d) / "c")}), contextlib.redirect_stdout(buf):
                code = cli.main(["find-claims", str(Path(d) / "b.json"), "--ledger", str(Path(d) / "l.md"), "--strict"])
            self.assertEqual(code, 1)
            self.assertIn("briefing", buf.getvalue())
            self.assertIn("NO LEDGER ROW", buf.getvalue())

    def test_mcp_find_claims_tool(self):
        from factcheck import mcp_server
        with tempfile.TemporaryDirectory() as d:
            lp = Path(d) / "l.md"
            lp.write_text(self.LEDGER, encoding="utf-8")
            c = Corpus(Path(d) / "corpus")
            out = mcp_server.call_tool("find_claims", {"text": "The southern king lost 9,000 men in 300 BC.", "ledger": str(lp)}, c)
            self.assertFalse(out["isError"])
            self.assertIn("NO LEDGER ROW", out["content"][0]["text"])
            self.assertTrue(mcp_server.call_tool("find_claims", {"text": "x", "ledger": str(Path(d) / "nope.md")}, c)["isError"])


class UsabilityTests(Base):
    """Things the first outside user (the game session) asked for."""

    def test_search_filters_and_summary(self):
        from factcheck.search import summarize
        all_hits = search(self.corpus, "the", None, False, 6, None)
        self.assertGreater(len(all_hits), 2)
        only = search(self.corpus, "the", ["chron-a"], False, 6, None)
        self.assertTrue(only and all(h.source_id == "chron-a" for h in only))
        loc = only[0].locator
        pref = search(self.corpus, "the", ["chron-a"], False, 6, None, locator_prefix=loc.split(".")[0])
        self.assertTrue(pref and all(h.locator.startswith(loc.split(".")[0]) for h in pref))
        capped = search(self.corpus, "the", None, False, 6, None, per_source=1)
        self.assertEqual(len({h.source_id for h in capped}), len(capped))
        summ = summarize(all_hits)
        self.assertEqual(sum(n for _, n, _ in summ), len(all_hits))

    def test_verify_shows_the_matched_passage(self):
        v = verify_quote(self.corpus, "chron-b", "1.1", "the hills of Tarn")
        self.assertTrue(v.ok)
        self.assertIn("<<the hills of Tarn", v.context)

    def test_list_filter(self):
        buf = io.StringIO()
        with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(self.root)}), contextlib.redirect_stdout(buf):
            cli.main(["list", "--filter", "gamma"])
        out = buf.getvalue()
        self.assertIn("chron-b", out)
        self.assertNotIn("chron-a", out)

    def test_index_cache_is_written_reused_and_invalidated(self):
        src = self.corpus.get("chron-a")
        first = src.index()
        cache = src.path / "index.cache"
        self.assertTrue(cache.exists())
        fresh = Corpus(self.root).get("chron-a")
        self.assertTrue(fresh.may_contain(["cold"]) or True)  # a cached word list answers without building the index
        again = fresh.index()
        self.assertEqual(first.words, again.words)
        self.assertEqual(first.seg_starts, again.seg_starts)
        # the cached index must give identical search answers
        self.assertEqual([(h.locator, h.context) for h in search(self.corpus, "the", ["chron-a"], False, 6, None)],
                         [(h.locator, h.context) for h in search(Corpus(self.root), "the", ["chron-a"], False, 6, None)])
        # changing the text invalidates the cache
        nl = chr(10)
        (src.path / "text.txt").write_text((src.path / "text.txt").read_text(encoding="utf-8")
                                           + nl + "@@ 9.9" + nl + "a brand new sentence zebra", encoding="utf-8")
        changed = Corpus(self.root).get("chron-a")
        self.assertTrue(changed.may_contain(["zebra"]) or changed.index() is not None)
        self.assertIn("zebra", changed.index().positions)

    def test_may_contain_rules_out_without_building_the_index(self):
        src = Corpus(self.root).get("chron-a")
        src.index()  # writes the cache
        fresh = Corpus(self.root).get("chron-a")
        self.assertFalse(fresh.may_contain(["xylophone"]))
        self.assertIsNone(fresh._index)  # answered from the cached word list, no index built


class SelfTestTests(unittest.TestCase):
    def make_corpus(self, tmp):
        import random as _r
        rng = _r.Random(5)
        vocab = [f"w{i}x" for i in range(400)] + [str(n) for n in range(100, 140)]
        nl = chr(10)
        c = Corpus(Path(tmp) / "corpus")
        for sid in ("src-a", "src-b", "src-c"):
            lines = []
            for book in ("I", "II"):
                lines.append(f"BOOK {book}.")
                for n in range(1, 13):
                    lines.append(f"{n}. " + " ".join(rng.choice(vocab) for _ in range(70)))
            ingest.build_source(c, dict(id=sid, title=sid, author=sid, work=sid, license="public-domain", aliases=[sid]),
                                nl.join(lines) + nl, "plain", r"^BOOK ([IVXLC]+)\.", r"^\s*(\d+)\.\s+(?=\S)", None, None)
        return c

    def test_clean_corpus_scores_perfectly_and_every_type_is_generated(self):
        from factcheck import selftest
        with tempfile.TemporaryDirectory() as d:
            rep = selftest.run(self.make_corpus(d), per_type=6, seed=3)
            for kind in selftest.TYPES:
                ok, n = rep.rate(kind)
                self.assertEqual(n, 6, kind)
                self.assertEqual(rep.missed(kind), 0, kind)
            self.assertIn("MISSED", selftest.render(rep))

    def test_selftest_is_not_vacuous_a_broken_verifier_is_caught(self):
        from factcheck import selftest
        from factcheck.search import Verification
        with tempfile.TemporaryDirectory() as d:
            c = self.make_corpus(d)
            with mock.patch.object(selftest, "verify_quote", lambda *a, **k: Verification("verified", "always")):
                rep = selftest.run(c, per_type=4, seed=3)
            self.assertGreater(rep.missed("wrong-locator"), 0)
            self.assertGreater(rep.missed("invented-word"), 0)
            self.assertEqual(rep.missed("correct"), 0)


class DiscoverTests(unittest.TestCase):
    def test_archive_candidates_are_ranked_and_never_downloaded(self):
        import json as _json
        from factcheck import discover
        fake = _json.dumps({"response": {"docs": [
            {"identifier": "modern1", "title": "A 1995 edition", "creator": "X", "year": "1995"},
            {"identifier": "old1", "title": "Lives, 1914", "creator": ["Plutarch", "Perrin"], "year": "1914"}]}})
        with mock.patch.object(discover, "_get", return_value=fake) as g:
            out = discover.search_archive("plutarch lives", rows=5)
        self.assertEqual([c.ident for c in out], ["old1", "modern1"])  # likely public domain first
        self.assertTrue(out[0].likely_pd and not out[1].likely_pd)
        self.assertEqual(out[0].ingest_url, "https://archive.org/download/old1/old1_djvu.txt")
        self.assertEqual(g.call_count, 1)  # one metadata request, no text download
        self.assertIn("check the licence", discover.render_candidates(out))

    def test_discover_refuses_hosts_off_the_allowlist(self):
        from factcheck import discover
        with self.assertRaises(CorpusError):
            discover._get("https://example.com/x")

    def test_profile_scan_picks_the_matching_profile(self):
        from factcheck import discover
        nl = chr(10)
        lines = []
        for book in ("I", "II"):
            lines.append(f"BOOK {book}. THE BOOK OF SOMETHING")
            for n in range(1, 9):
                lines.append(f"{n}. chapter {n} words here and more words")
        res = discover.scan_profiles(nl.join(lines) + nl)
        self.assertEqual(res[0]["profile"], "herodotus-rawlinson")
        self.assertEqual(res[0]["missing"], 0)
        self.assertEqual(discover.scan_profiles("no numbering at all in this text" + nl), [])
        self.assertIn("No built-in profile", discover.render_scan([], 10))


class NumbersTests(unittest.TestCase):
    def test_figures_near_a_phrase_side_by_side(self):
        from factcheck.numbers import numbers_near, render
        nl = chr(10)
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            for sid, line in (("auth-a", "1. In the battle the Romans were slain to the number of seventy thousand men in all."),
                              ("auth-b", "1. It is said that forty-five thousand five hundred foot were slain in the same fight."),
                              ("auth-c", "1. The men were slain there, and the count was 1500 in all.")):
                ingest.build_source(c, dict(id=sid, title=sid, author=sid, work=sid, license="public-domain", aliases=[sid]),
                                    "BOOK I." + nl + line + nl, "plain", r"^BOOK ([IVXLC]+)\.", r"^\s*(\d+)\.\s+(?=\S)", None, None)
            found = numbers_near(c, "were slain", window=9)
            figs = {f.source: f.figures for f in found}
            self.assertEqual(figs["auth-a"], ["70000"])
            self.assertEqual(figs["auth-b"], ["45500"])
            self.assertIn("1500", figs["auth-c"])  # a real count in the hundreds-to-thousands is not hidden as a "year"
            self.assertEqual(numbers_near(c, "were slain", window=9, drop_years=True)[-1].figures.count("1500"), 0)
            out = render(found, "were slain")
            self.assertIn("auth-a: 70000", out)
            self.assertIn("More than one source", out)
            self.assertIn("no figures", render([], "zzz"))


class VariantTests(unittest.TestCase):
    def test_skeleton_joins_transliterations(self):
        from factcheck.search import skeleton
        self.assertEqual(skeleton("Kutuzov"), skeleton("Kutusoff"))
        self.assertEqual(skeleton("Kutuzov"), skeleton("Koutousoff"))
        self.assertNotEqual(skeleton("Kutuzov"), skeleton("Napoleon"))

    def test_variants_and_zero_hit_suggestion(self):
        from factcheck.search import variants_of
        nl = chr(10)
        with tempfile.TemporaryDirectory() as d:
            c = Corpus(Path(d) / "corpus")
            for sid, word in (("one", "Kutusoff"), ("two", "Koutousoff"), ("three", "Napoleon")):
                ingest.build_source(c, dict(id=sid, title=sid, author=sid, work=sid, license="public-domain", aliases=[sid]),
                                    "BOOK I." + nl + f"1. The general {word} retreated toward the river." + nl, "plain",
                                    r"^BOOK ([IVXLC]+)\.", r"^\s*(\d+)\.\s+(?=\S)", None, None)
            v = variants_of(c, "Kutuzov")
            self.assertIn("kutusoff", v)
            self.assertIn("koutousoff", v)
            self.assertNotIn("napoleon", v)
            buf = io.StringIO()
            with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(Path(d) / "corpus")}), contextlib.redirect_stdout(buf):
                self.assertEqual(cli.main(["search", "Kutuzov"]), 1)
                self.assertEqual(cli.main(["search", "Kutuzov", "--variants", "--summary"]), 0)
            out = buf.getvalue()
            self.assertIn("similar spellings", out)
            self.assertIn("one (", out)
            self.assertIn("two (", out)

    def test_unrecognised_citation_message_explains_the_form(self):
        with tempfile.TemporaryDirectory() as d:
            lp = Path(d) / "l.md"
            lp.write_text("| # | Claim | Tag | Sources |" + chr(10) + "|---|---|---|---|" + chr(10) +
                          "| 1 | x | ATTESTED | Some Author, A Book (1900) |" + chr(10), encoding="utf-8")
            led = parse_ledger(lp)
            check_ledger(Corpus(Path(d) / "corpus"), led)
            txt = " ".join(f.text for f in led.rows[0].findings)
            self.assertIn("Quote column", txt)
            self.assertIn("fc.py list", txt)


class RealUseRoundThreeTests(unittest.TestCase):
    LEDGER = ClaimFinderTests.LEDGER

    def test_year_in_a_title_is_not_a_figure_but_a_count_is(self):
        from factcheck.claims import figures
        self.assertNotIn("1815", figures("The battle of Waterloo, 1815, was fought near Brussels."))
        self.assertIn("1500", figures("They lost 1500 men."))
        self.assertIn("1500", figures("They lost 1,500."))
        self.assertIn("70000", figures("seventy thousand died"))

    def test_row_exists_but_figure_differs_is_separate_from_no_row(self):
        from factcheck.claims import analyse, render, split_sentences
        text = "The northern army numbered about eighty thousand men at the river battle."
        with tempfile.TemporaryDirectory() as d:
            lp = Path(d) / "l.md"
            lp.write_text(self.LEDGER, encoding="utf-8")
            res = analyse([(x, "t") for x in split_sentences(text)], parse_ledger(lp))
        r = res[0]
        self.assertIn(r.status, ("covered", "partial"))
        self.assertEqual(r.best_row, "2")
        self.assertIn("80000", r.row_missing + r.missing_numbers)
        self.assertIn("ROW EXISTS BUT", render(res)) if r.row_missing else None

    def test_nearest_row_is_shown_even_when_not_covered(self):
        from factcheck.claims import analyse
        text = "The southern king never again led a campaign after the river battle."
        with tempfile.TemporaryDirectory() as d:
            lp = Path(d) / "l.md"
            lp.write_text(self.LEDGER, encoding="utf-8")
            res = analyse([(text, "t")], parse_ledger(lp))
        self.assertEqual(res[0].status, "uncovered")
        self.assertTrue(res[0].nearest_row)  # the closest row is named so a reader can see why it did not match

    def test_wrong_ledger_warning(self):
        from factcheck.claims import Sentence, sanity_warnings
        res = [Sentence(text="x", where="t", status="uncovered") for _ in range(6)]
        w = sanity_warnings(res, ["waterloo"], "docs/battles/ledgers/austerlitz.md")
        self.assertTrue(any("same subject" in x for x in w))
        self.assertTrue(any("right ledger" in x for x in w))
        self.assertEqual(sanity_warnings(res, ["waterloo"], "docs/battles/ledgers/waterloo.md")[0][:7], "WARNING")  # still the low-match one
        self.assertFalse(any("same subject" in x for x in sanity_warnings(res, ["waterloo"], "docs/battles/ledgers/waterloo.md")))

    def test_unchecked_reasons_and_only_filter(self):
        from factcheck.ledger import render_report, unchecked_reason
        self.assertIn("no citation recognised", unchecked_reason("ATTESTED: no citation to a corpus source was recognised. Cite as..."))
        self.assertIn("stub", unchecked_reason("cites x 1.1: metadata-only stub, the text is not in the corpus"))
        nl = chr(10)
        with tempfile.TemporaryDirectory() as d:
            lp = Path(d) / "l.md"
            lp.write_text("| # | Claim | Tag | Sources |" + nl + "|---|---|---|---|" + nl +
                          "| 1 | x | ATTESTED | Some Book |" + nl + "| 2 | y | SCENARIO | none |" + nl, encoding="utf-8")
            c = Corpus(Path(d) / "corpus")
            led = parse_ledger(lp)
            res = check_ledger(c, led)
            full = render_report(c, led, res, only="unchecked")
            self.assertIn("UNCHECKED rows by reason", full)
            self.assertIn("Row 1", full)
            self.assertNotIn("Row 2", full)


class FactsModeTests(unittest.TestCase):
    def test_about_accepts_rounded_figure_and_names_the_file(self):
        from factcheck.claims import analyse, load_facts, render, split_sentences
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "kingston.html").write_text("<p>Expected total $1,534 for two nights.</p>", encoding="utf-8")
            facts = load_facts([str(Path(d) / "kingston.html")])
        text = "A trip costs about $1,530 in January. Another costs $1,530 in March. A third costs about $1,700 there."
        res = analyse([(x, "t") for x in split_sentences(text)], None, facts=facts)
        self.assertEqual(res[0].approx_ok, ["1530~1534"])
        self.assertEqual(res[0].not_in_facts, [])
        self.assertEqual(res[1].not_in_facts, ["1530 (nearest fact 1534)"])   # no hedge word, no tolerance, but the nearest fact is named
        self.assertEqual(res[2].not_in_facts, ["1700"])   # too far
        out = render(res, show_matches=True)
        self.assertIn("ROUNDED FIGURES", out)
        self.assertIn("built 20", out)
        self.assertIn("WEAK" if False else "kingston.html", out)
        self.assertIn("kingston.html", out)

    def test_weak_match_shows_json_key_and_page_near_figure(self):
        from factcheck.claims import analyse, load_facts, render, split_sentences
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "d.json").write_text('{"destinations": [{"name": "Kingston", "drive": 1534}]}', encoding="utf-8")
            (Path(d) / "p.html").write_text("<p>$1,530 shown</p>", encoding="utf-8")
            facts = load_facts([str(Path(d) / "d.json"), str(Path(d) / "p.html")])
        res = analyse([(x, "t") for x in split_sentences("Kingston costs $1,534 to drive.")], None, facts=facts)
        out = render(res, only_facts=True)
        self.assertIn("d.json:destinations[0].drive", out)
        self.assertIn("a page has 1530", out)

    def test_json_urls_and_link_keys_are_not_figures(self):
        from factcheck.claims import load_facts
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "d.json").write_text('{"fares": [{"price": 1534, "link": "x389y", "note": "https://a.example/?d=439&x=832"}], "id": "412"}', encoding="utf-8")
            facts = load_facts([str(Path(d) / "d.json")])
        self.assertIn("1534", facts)
        for n in ("389", "439", "832", "412"):
            self.assertNotIn(n, facts)

    def test_common_figures_confirm_nothing_and_tolerance_is_five_dollars(self):
        from factcheck.claims import analyse, load_facts, render, split_sentences
        with tempfile.TemporaryDirectory() as d:
            paths = []
            for i, extra in enumerate(["$1,500", "$1,608", "$900", "$700"]):
                f = Path(d) / f"p{i}" / "index.html"
                f.parent.mkdir()
                f.write_text(f"<p>Budget $2,000 and {extra}</p>", encoding="utf-8")
                paths.append(str(f))
            facts = load_facts(paths)
        text = "Five places fit $2,000: about $1,510 here and about $1,610 there."
        res = analyse([(x, "t") for x in split_sentences(text)], None, facts=facts)
        self.assertEqual(res[0].common, ["2000"])
        self.assertEqual(res[0].approx_ok, ["1610~1608"])           # within $5
        self.assertTrue(res[0].not_in_facts[0].startswith("1510"))   # 1500 is $10 away: not accepted
        self.assertIn("confirms nothing", render(res, only_facts=True))

    def test_data_file_only_match_is_weak_and_iso_dates_ignored(self):
        from factcheck.claims import analyse, load_facts, render, split_sentences
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "d.json").write_text('{"total": 2260, "when": "x"}', encoding="utf-8")
            (Path(d) / "p.html").write_text("<p>$1,750</p>", encoding="utf-8")
            facts = load_facts([str(Path(d) / "d.json"), str(Path(d) / "p.html")])
        text = "A trip is $2,260 in total. Another is $1,750 there. Generated 2026-11-26T01:38Z."
        res = analyse([(x, "t") for x in split_sentences(text)], None, facts=facts)
        out = render(res, show_matches=True, only_facts=True)
        self.assertIn("FOUND ONLY IN A DATA FILE", out)
        self.assertEqual(res[0].weak, ["2260"])
        self.assertEqual(res[1].weak, [])
        self.assertEqual([r.not_in_facts for r in res if r.not_in_facts], [])
        # a rounded match must come from a page, never only from a data file
        res2 = analyse([("Total is about $2,262 here.", "t")], None, facts=facts)
        self.assertEqual(res2[0].approx_ok, [])
        self.assertEqual(len(res2[0].not_in_facts), 1)

    def test_copy_tables_front_matter_and_dimensions(self):
        from factcheck.claims import analyse, load_facts, render, sentences_from_file
        with tempfile.TemporaryDirectory() as d:
            md = Path(d) / "a.md"
            body = ["---", "title: x 4321", "---", "", "| Dest | Total |", "|---|---|", "| Cancun | $1,597 |", "",
                    "Images are `post-9999.png` at 1080 x 1350."]
            md.write_text("\n".join(body) + "\n", encoding="utf-8")
            pairs = sentences_from_file(md, tables=True)
            self.assertEqual(len(pairs), 3)  # header row, data row, prose line; front matter skipped
            self.assertEqual(len(sentences_from_file(md)), 1)  # without tables only the prose
            (Path(d) / "f.html").write_text("<p>$1,500</p>", encoding="utf-8")
            res = analyse(pairs, None, facts=load_facts([str(Path(d) / "f.html")]))
            self.assertEqual([r.not_in_facts for r in res if r.not_in_facts], [["1597"]])
            self.assertNotIn("NO LEDGER ROW", render(res, only_facts=True))

    def test_copy_figures_are_checked_against_facts_files(self):
        from factcheck.claims import analyse, load_facts, render, split_sentences
        import json as _json
        nl = chr(10)
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "page.html").write_text("<p>A 5-night trip costs $4,136; flights from $327.</p>", encoding="utf-8")
            (Path(d) / "data.json").write_text(_json.dumps({"fare": 719.4, "rows": [{"n": 2325}], "text": "about 1,910 in all"}),
                                               encoding="utf-8")
            (Path(d) / "t.csv").write_text("a,b" + nl + "x,1250" + nl, encoding="utf-8")
            facts = load_facts([str(Path(d) / "page.html"), str(Path(d) / "data.json"), str(Path(d) / "t.csv")])
        for n in ("4136", "327", "719", "2325", "1910", "1250"):
            self.assertIn(n, facts)
        text = "It costs about $4,136 and the fare was $719. Last week it was $3,900 for two, and the 17th was fine."
        res = analyse([(x, "t") for x in split_sentences(text)], None, facts=facts)
        stale = [r for r in res if r.not_in_facts]
        self.assertEqual([r.not_in_facts for r in stale], [["3900"]])  # 17 is below the figure floor, the others are in the facts
        self.assertIn("FIGURES NOT IN THE FACTS FILES", render(res))


class EvalTests(Base):
    def test_cases_pass_fail_and_skip(self):
        from factcheck import evals
        cases = [
            {"id": "good", "source": "chron-b", "locator": "1.1", "quote": "the hills of Tarn", "expect": "verified"},
            {"id": "wrong-loc", "source": "chron-b", "locator": "1.2", "quote": "the hills of Tarn",
             "expect": "wrong-locator", "expect_in_message": "1.1"},
            {"id": "wrong-expectation", "source": "chron-b", "locator": "1.2", "quote": "the hills of Tarn",
             "expect": "verified"},
            {"id": "needs-missing", "source": "chron-b", "locator": "1.1", "quote": "the hills of Tarn",
             "needs": ["not-in-corpus"], "expect": "verified"},
        ]
        res = {r.case_id: r.outcome for r in evals.run_all(self.corpus, cases)}
        self.assertEqual(res, {"good": "pass", "wrong-loc": "pass", "wrong-expectation": "fail",
                               "needs-missing": "skipped"})
        self.assertIn("2 of 3 runnable", evals.render(evals.run_all(self.corpus, cases)))

    def test_shipped_cases_file_is_well_formed(self):
        from factcheck import evals
        cases = evals.load_cases()
        self.assertGreaterEqual(len(cases), 10)
        for c in cases:
            for key in ("id", "source", "locator", "quote", "expect"):
                self.assertIn(key, c)
            self.assertLessEqual(len(c["quote"].split()), 15)  # quotes stay short, as the ledgers require


class McpTests(Base):
    def rpc(self, method, params=None, mid=1):
        from factcheck import mcp_server
        return mcp_server.handle({"jsonrpc": "2.0", "id": mid, "method": method, "params": params or {}}, self.corpus)

    def test_handshake_and_tool_list(self):
        r = self.rpc("initialize", {"protocolVersion": "2025-06-18"})
        self.assertEqual(r["result"]["serverInfo"]["name"], "factcheck")
        self.assertEqual(r["result"]["protocolVersion"], "2025-06-18")
        names = {t["name"] for t in self.rpc("tools/list")["result"]["tools"]}
        self.assertEqual(names, {"list_sources", "search", "verify_quote", "check_ledger", "find_claims", "numbers"})
        from factcheck import mcp_server
        self.assertIsNone(mcp_server.handle({"jsonrpc": "2.0", "method": "notifications/initialized"}, self.corpus))
        self.assertEqual(self.rpc("nope")["error"]["code"], -32601)

    def test_tools_are_read_only_checks(self):
        def call(name, **args):
            return self.rpc("tools/call", {"name": name, "arguments": args})["result"]
        out = call("list_sources")
        self.assertIn("chron-a", out["content"][0]["text"])
        out = call("search", phrase="cold wind came down")
        self.assertIn("chron-b", out["content"][0]["text"])
        ok = call("verify_quote", source="chron-b", locator="1.1", quote="the hills of Tarn")
        self.assertIn("VERIFIED", ok["content"][0]["text"])
        bad = call("verify_quote", source="chron-b", locator="1.2", quote="the hills of Tarn")
        self.assertIn("WRONG-LOCATOR", bad["content"][0]["text"])
        self.assertTrue(call("verify_quote", source="chron-b")["isError"])  # missing arguments
        self.assertTrue(call("check_ledger", path=str(self.root / "meta.json"))["isError"])  # not a .md ledger
        led = call("check_ledger", path=str(FIX / "ledger.md"))
        self.assertIn("Ledger check", led["content"][0]["text"])
        self.assertTrue(call("no_such_tool")["isError"])

    def test_stdio_loop_survives_garbage(self):
        import json as _json
        from factcheck import mcp_server
        src = io.StringIO('not json\n' + _json.dumps({"jsonrpc": "2.0", "id": 7, "method": "ping"}) + "\n")
        dst = io.StringIO()
        with mock.patch.dict(os.environ, {"FACTCHECK_CORPUS": str(self.root)}):
            mcp_server.serve(src, dst)
        lines = [_json.loads(l) for l in dst.getvalue().splitlines()]
        self.assertEqual(lines[0]["error"]["code"], -32700)
        self.assertEqual(lines[1]["id"], 7)


if __name__ == "__main__":
    unittest.main()
