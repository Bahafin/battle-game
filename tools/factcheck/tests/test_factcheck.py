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
        self.assertEqual(led.rows[0].status, "warn")

    def test_work_title_after_alias(self):
        from factcheck.ledger import extract_cites
        cites, _ = extract_cites(self.corpus, "Alpha *Fabius* 1.2; Gamma Hellenica 1.1-2")
        self.assertEqual([(c.source_id, c.locators) for c in cites],
                         [("chron-a", ["1.2"]), ("chron-b", ["1.1-2"])])
        cites, unknown = extract_cites(self.corpus, "Alpha 1.1, Zeta *Fabius* 15.1 (x)")
        self.assertEqual([(c.source_id, c.locators) for c in cites], [("chron-a", ["1.1"])])
        self.assertEqual(unknown, ["Zeta"])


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


if __name__ == "__main__":
    unittest.main()
