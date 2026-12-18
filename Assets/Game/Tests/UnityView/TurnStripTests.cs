using System.IO;
using BattleGame.Core.Sim;
using NUnit.Framework;
using UnityEngine;

namespace BattleGame.UnityView.Tests
{
    /// <summary>Turn-order strip: the class divider labels exist in the string table, and the manual states the order.</summary>
    public class TurnStripTests
    {
        static string Root => Directory.GetParent(Application.dataPath).FullName;

        [Test]
        public void ClassLabels_AreInTheStringTable()
        {
            var table = S.ParseText(File.ReadAllText(Path.Combine(Root, "Assets/Game/Resources/Strings/en.txt")));
            for (int c = 0; c < 4; c++) Assert.IsTrue(table.ContainsKey(TurnOrder.ClassLabelKey(c)), "class " + c);
            Assert.IsTrue(table.ContainsKey("turnorder.you_lead"));
            Assert.IsTrue(table.ContainsKey("turnorder.foe_leads"));
        }

        [Test]
        public void Manual_StatesTheActOrder_AndThatSidesAlternate()
        {
            string text = File.ReadAllText(Path.Combine(Root, "Assets/Game/Resources/Manual/manual-pages.txt"));
            StringAssert.Contains("turnOrderNames.0", text);
            StringAssert.Contains("sides alternate", text);
        }
    }
}
