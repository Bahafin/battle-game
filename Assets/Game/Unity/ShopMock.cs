using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// MOCK ONLY. Fake data for the generals shop screens (docs/design/generals-ui.md, generals.md section 6): prices, owned and trial state are invented
    /// and kept in PlayerPrefs under "mock.*". There is no store code behind this; nothing is bought and nothing is verified. The whole thing is
    /// behind <see cref="Enabled"/>: on in the editor, in development builds and with the command-line flag -shop-mock; off in a release build.
    /// The roster is generals.md v2 section 3.1 (era-neutral); it is not the generals.json catalog, which holds only the free three today.
    /// </summary>
    public static class ShopMock
    {
        public static bool Enabled
        {
            get
            {
                if (_enabled.HasValue) return _enabled.Value;
                bool on = Application.isEditor || Debug.isDebugBuild;
                foreach (var a in Environment.GetCommandLineArgs()) if (a == "-shop-mock") on = true;
                _enabled = on;
                return on;
            }
        }
        static bool? _enabled;

        public sealed class Item
        {
            public string Id, Name, Era, Price;
            public bool Free;
            public Item(string id, string name, string era, string price, bool free = false) { Id = id; Name = name; Era = era; Price = price; Free = free; }
        }

        public static readonly Item[] Roster =
        {
            new Item("hannibal", "Hannibal", "ancient", "", true),
            new Item("alexander", "Alexander", "ancient", "$1.99"),
            new Item("caesar", "Caesar", "ancient", "$1.99"),
            new Item("leonidas", "Leonidas", "ancient", "$1.99"),
            new Item("saladin", "Saladin", "medieval", "$1.99"),
            new Item("genghis", "Genghis Khan", "medieval", "$1.99"),
            new Item("mehmed", "Mehmed II", "medieval", "$1.99"),
            new Item("suleiman", "Suleiman I", "earlymodern", "", true),
            new Item("gustavus", "Gustavus Adolphus", "earlymodern", "$1.99"),
            new Item("frederick", "Frederick II", "earlymodern", "$1.99"),
            new Item("sobieski", "Jan III Sobieski", "earlymodern", "$1.99"),
            new Item("napoleon", "Napoleon", "napoleonic", "$2.99"),
            new Item("wellington", "Wellington", "napoleonic", "", true),
            new Item("kutuzov", "Kutuzov", "napoleonic", "$1.99"),
            new Item("ataturk", "Atatürk", "modern", "$1.99"),
            new Item("moltke", "Moltke the Elder", "modern", "$1.99"),
        };

        // General of the week: an explicit ordered list, no server (generals.md 6.3). Only generals that can be sold today.
        static readonly string[] WeeklyList = { "alexander", "caesar", "leonidas", "gustavus", "frederick" };
        static readonly DateTime EpochDay = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        public static string Weekly(out DateTime endsUtc)
        {
            int days = Mathf.Max(0, (int)(DateTime.UtcNow.Date - EpochDay).TotalDays);
            int week = days / 7;
            endsUtc = EpochDay.AddDays((week + 1) * 7);
            return WeeklyList[week % WeeklyList.Length];
        }

        public static bool IsOwned(string id) => Get("mock.owned." + id);
        public static bool TrialUsed(string id) => Get("mock.trial." + id);
        public static void Own(string id) => Set("mock.owned." + id, true);
        public static void UseTrial(string id) => Set("mock.trial." + id, true);

        /// <summary>Forget all fake purchases and trials (a clean slate for testing).</summary>
        public static void Reset()
        {
            foreach (var g in Roster) { Set("mock.owned." + g.Id, false); Set("mock.trial." + g.Id, false); }
        }

        /// <summary>Mock "Restore purchases": pretends the store returned the generals this device already owns. Returns how many.</summary>
        public static int Restore()
        {
            int n = 0;
            foreach (var g in Roster) if (!g.Free && IsOwned(g.Id)) n++;
            return n;
        }

        public static IEnumerable<Item> OfEra(string era) { foreach (var g in Roster) if (g.Era == era) yield return g; }

        static bool Get(string k) { try { return PlayerPrefs.GetInt(k, 0) == 1; } catch (Exception) { return false; } }
        static void Set(string k, bool v) { try { PlayerPrefs.SetInt(k, v ? 1 : 0); } catch (Exception) { } }
    }
}
