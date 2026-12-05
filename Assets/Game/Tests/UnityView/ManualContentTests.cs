using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace BattleGame.UnityView.Tests
{
    /// <summary>The Manual reads docs/design/manual-content.md through RulesReference; these tests keep the copy and the tokens honest.</summary>
    public class ManualContentTests
    {
        static string Root => Directory.GetParent(Application.dataPath).FullName;

        [SetUp] public void Fresh() { ManualContent.Reset(); ManualContent.Problems.Clear(); }

        [Test]
        public void ResourcesCopy_MatchesTheDocsPages()
        {
            string doc = File.ReadAllText(Path.Combine(Root, "docs/design/manual-content.md")).Replace("\r\n", "\n");
            int a = doc.IndexOf("<!-- PAGES-START -->") + "<!-- PAGES-START -->".Length, b = doc.IndexOf("<!-- PAGES-END -->");
            string expected = doc.Substring(a, b - a).Trim('\n') + "\n";
            string copy = File.ReadAllText(Path.Combine(Root, "Assets/Game/Resources/Manual/manual-pages.txt")).Replace("\r\n", "\n");
            Assert.AreEqual(expected, copy, "copy the PAGES section of manual-content.md into Resources/Manual/manual-pages.txt");
        }

        [Test]
        public void EveryTokenResolves_AndThereAreTenPages()
        {
            Assert.AreEqual(10, ManualContent.Count);
            for (int i = 0; i < ManualContent.Count; i++)
                foreach (var b in ManualContent.Blocks(i))
                {
                    Assert.IsFalse((b.Text ?? "").Contains("{{"), "unresolved token on page " + (i + 1));
                    Assert.IsTrue(b.Text != null || b.Rows != null);
                }
            Assert.IsEmpty(ManualContent.Problems, "tokens that did not resolve: " + string.Join(", ", ManualContent.Problems));
        }

        [Test]
        public void MatchupTables_AreBuiltFromEveryUnitInTheRules()
        {
            int tables = 0;
            for (int i = 0; i < ManualContent.Count; i++)
                foreach (var b in ManualContent.Blocks(i))
                    if (b.Rows != null && b.Rows[0].Length > 3 && b.Rows.Count == b.Rows[0].Length) tables++;
            Assert.GreaterOrEqual(tables, 2);
        }
    }
}
