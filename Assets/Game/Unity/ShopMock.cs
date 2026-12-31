using System;
using System.Collections.Generic;
using BattleGame.Core.Generals;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// MOCK ONLY. Fake data for the generals shop screens (docs/design/generals-ui.md, generals.md section 6): prices, owned and trial state are invented
    /// and kept in PlayerPrefs under "mock.*". There is no store code behind this; nothing is bought and nothing is verified. The whole thing is
    /// behind <see cref="Enabled"/>: on in the editor, in development builds and with the command-line flag -shop-mock; off in a release build.
    /// The roster is generals.md v2 section 3.1 (era-neutral); it is not the generals.json catalog (which holds only the written generals). Which are free, and the weekly general, come from offers.json.
    /// </summary>
    public static class ShopMock
    {
        public static bool Enabled
        {
            get
            {
                if (_enabled.HasValue) return _enabled.Value;
                bool on = Application.isEditor || Debug.isDebugBuild;
#if REFOUGHT_TESTER
                on = true;   // TestFlight tester build (ios.yml passes -testerBuild yes): paid generals can be "bought" for free
#endif
                foreach (var a in Environment.GetCommandLineArgs()) if (a == "-shop-mock") on = true;
                _enabled = on;
                return on;
            }
        }
        static bool? _enabled;

        public sealed class Item
        {
            public string Id, Name, Era, Price;
            /// <summary>Permanently free: read from Resources/Generals/offers.json, never set here, so the shop and the picker cannot disagree.</summary>
            public bool Free => Offers != null && Offers.IsPermanentlyFree(Id);
            public Item(string id, string name, string era, string price) { Id = id; Name = name; Era = era; Price = price; }
        }

        public static readonly Item[] Roster =
        {
            new Item("hannibal", "Hannibal", "ancient", ""),
            new Item("alexander", "Alexander", "ancient", "$1.99"),
            new Item("caesar", "Caesar", "ancient", "$1.99"),
            new Item("leonidas", "Leonidas", "ancient", "$1.99"),
            new Item("saladin", "Saladin", "medieval", "$1.99"),
            new Item("genghis", "Genghis Khan", "medieval", "$1.99"),
            new Item("mehmed", "Mehmed II", "medieval", "$1.99"),
            new Item("suleiman", "Suleiman I", "earlymodern", ""),
            new Item("gustavus", "Gustavus Adolphus", "earlymodern", "$1.99"),
            new Item("frederick", "Frederick II", "earlymodern", "$1.99"),
            new Item("sobieski", "Jan III Sobieski", "earlymodern", "$1.99"),
            new Item("napoleon", "Napoleon", "napoleonic", "$2.99"),
            new Item("wellington", "Wellington", "napoleonic", ""),
            new Item("kutuzov", "Kutuzov", "napoleonic", "$1.99"),
            new Item("ataturk", "Atatürk", "modern", "$1.99"),
            new Item("moltke", "Moltke the Elder", "modern", "$1.99"),
        };

        static GeneralOffers _offers;
        static bool _offersTried;

        /// <summary>The free set and the weekly rotation (Resources/Generals/offers.json), or null if the file cannot be read.</summary>
        public static GeneralOffers Offers
        {
            get
            {
                if (_offersTried) return _offers;
                _offersTried = true;
                try
                {
                    var asset = Resources.Load<TextAsset>("Generals/offers");
                    if (asset != null) _offers = GeneralLoader.OffersFromJson(asset.text);
                }
                catch (Exception e) { Debug.LogWarning("Generals offers not available: " + e.Message); _offers = null; }
                return _offers;
            }
        }

        /// <summary>The general of the week from the offers file, or null when it has no rotation or the date is before its start. Ends is the first moment after it.</summary>
        public static string Weekly(out DateTime endsUtc)
        {
            endsUtc = DateTime.UtcNow;
            var pick = Offers?.WeeklyAt(GeneralOffers.DayOf(DateTime.UtcNow));
            if (pick == null) return null;
            endsUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(pick.EndDay);
            return pick.Id;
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
