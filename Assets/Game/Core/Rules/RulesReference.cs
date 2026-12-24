using System;
using System.Collections.Generic;
using System.Text;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Json;
using BattleGame.Core.Scoring;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Rules
{
    /// <summary>One fire strike of a gunpowder profile at one distance, against line infantry on open ground.</summary>
    public sealed class FireRangeInfo
    {
        public int Distance;
        /// <summary>Men removed from a full-strength line infantry formation in one strike (no luck).</summary>
        public int Dealt;
        /// <summary>Dealt divided by what line infantry deals hand to hand head-on, per mille.</summary>
        public int RatioPermille;
        public int RatioPercent => (RatioPermille + 5) / 10;
    }

    /// <summary>
    /// One unit profile, as the manual shows it. The four ancient profiles keep the ids the manual always used
    /// (infantry, heavy_infantry, cavalry, ranged); the others use their profile id (musketeers, pike_shot, ...).
    /// </summary>
    public sealed class UnitTypeInfo
    {
        /// <summary>The counter class (the matchup matrix is indexed by it).</summary>
        public UnitType Type;
        public UnitProfile Profile;
        /// <summary>The profile's own id as battle files name it (heavy, musketeers).</summary>
        public string ProfileId;
        /// <summary>The counter class's id (heavy_infantry): the key into <c>matchups</c>.</summary>
        public string ClassId;
        public string ClassName;
        public bool Mounted, Spear, Firearm, Guns, CanChargeFromRange, Square;
        public int FirepowerPercent;
        /// <summary>The traits in plain words.</summary>
        public readonly List<string> Traits = new List<string>();
        /// <summary>For firearms and guns: one entry per distance the unit can strike from (empty for everyone else).</summary>
        public readonly List<FireRangeInfo> Fire = new List<FireRangeInfo>();
        public string Id;
        public string Name;
        public int MovePoints;
        /// <summary>Hexes the type walks in one turn over open ground (measured with the real pathfinder).</summary>
        public int OpenHexesPerTurn;
        public int Attack;
        public int Defense;
        public int Range;
        public int ChargeBonusPercent;
        public int Initiative;
        /// <summary>1 = acts first in a turn.</summary>
        public int ActsInGroup;
        public bool Shoots;
        public bool CanCharge;
        /// <summary>A charge into this type's front gets no charge bonus.</summary>
        public bool StopsFrontalCharge;
        public int WithdrawHexes;
        /// <summary>Per mille of a routing enemy's men this type cuts down each turn it stays next to it (0 = none).</summary>
        public int CutsDownRoutersPermille;
        public readonly List<string> SpecialRules = new List<string>();
    }

    /// <summary>One terrain type, as the manual shows it.</summary>
    public sealed class TerrainInfo
    {
        public Terrain Terrain;
        public string Id;
        public string Name;
        public char Symbol;
        /// <summary>Movement points to enter one hex, by unit type id.</summary>
        public readonly Dictionary<string, int> MoveCost = new Dictionary<string, int>();
        /// <summary>Hexes per turn across this terrain, by unit type id (measured with the real pathfinder).</summary>
        public readonly Dictionary<string, int> HexesPerTurn = new Dictionary<string, int>();
        /// <summary>Defence percent of a unit standing here (100 = normal).</summary>
        public int DefensePercent;
        /// <summary>Damage a unit standing here takes, percent of what it takes on open ground (measured through Combat).</summary>
        public int DamageTakenPercent;
        /// <summary>Melee damage a unit standing here deals into open ground, percent of normal (measured through Combat).</summary>
        public int MeleeFromHerePercent;
        public readonly List<string> SpecialRules = new List<string>();
    }

    /// <summary>One order, its plain meaning and when it can be given.</summary>
    public sealed class OrderInfo
    {
        public OrderType Type;
        public string Id;
        public string Name;
        public string Summary;
        public string WhenToUse;
        public bool NeedsTarget;
        public bool NeedsDestination;
        /// <summary>The formation keeps the hold bonus against frontal attacks this turn.</summary>
        public bool KeepsHoldBonus;
        /// <summary>A routing formation may be given this order.</summary>
        public bool AllowedWhileRouting;
        /// <summary>The order still has an effect while an enemy is adjacent.</summary>
        public bool WorksInContact;
        public readonly List<string> Conditions = new List<string>();
    }

    /// <summary>Damage numbers for one attack position in a matchup.</summary>
    public sealed class MatchupCell
    {
        /// <summary>Men the attacker removes from the defender in one exchange.</summary>
        public int Dealt;
        /// <summary>Men the attacker loses to the defender striking back in the same exchange.</summary>
        public int TakenBack;
        /// <summary>Dealt divided by what the defender would deal attacking head-on, per mille (1000 = even).</summary>
        public int RatioPermille;
        public string Rating;
    }

    /// <summary>Attacker type vs defender type on open ground, equal strength and morale.</summary>
    public sealed class MatchupInfo
    {
        public UnitType Attacker;
        public UnitType Defender;
        public bool Ranged;
        /// <summary>What the defender deals attacking the attacker head-on (the ratio's yardstick).</summary>
        public int Mirror;
        public MatchupCell Front, Flank, Rear, ChargeFront, ChargeFlank, ChargeRear;
    }

    public sealed class MoraleInfo
    {
        public int ShakenAt, RoutAt;
        public int ShakenDamagePercent;
        public int HitRoutingPercent;
        public int FlankShock, RearShock;
        public int PanicSpread;
        public int DestroyedBelowPercent;
        public int RecoveryPerTurn;
        public int RallyGain;
        public int RallyFromRoutGain;
        public int RallyFromRoutMinimum;
        public bool RallyWorksInContact;
        public int SurroundedLoss;
        public int DefaultBreakPercent;
        /// <summary>Morale lost for every 1% of its starting men a formation loses.</summary>
        public int MoralePerPercentLost;
    }

    public sealed class CombatInfo
    {
        public int MeleeBase, ShootBase;
        public int FlankPercent, RearPercent;
        public int HoldDefensePercent, HoldAttackPercent;
        public int StrikeBackFrontPercent, StrikeBackFlankPercent;
        public bool StrikeBackFromRear;
        public bool StrikeBackAtRange;
        public int FullFrontage;
        public int ExtraMenPercent;
        public int RandomMinPercent, RandomMaxPercent;
        public int FrontHexes, FlankHexes, RearHexes;
        public int FlairFlank, FlairRear, FlairSurround;
        public bool ChargeNeedsMove;
    }

    public sealed class ScoringInfo
    {
        public readonly List<string> Categories = new List<string>();
        public int MatchBand;
        public int CasualtiesNone, CasualtiesAsHistory, CasualtiesDoubleHistory;
        public readonly List<string> RankNames = new List<string>();
        public readonly List<int> RankThresholds = new List<int>();
        public readonly List<string> Verdicts = new List<string>();
    }

    /// <summary>
    /// The manual's numbers, worked out from the real rule tables and by running the real Combat, Morale, Pathfinder and
    /// TurnResolver code on tiny scratch battles. Nothing here is typed in by hand except the prose, so the manual cannot
    /// drift from the rules: change a rule and these values change with it. Read-only; never used by the simulation.
    /// docs/design/manual-tables.json is <see cref="ToJson"/> written out (BalanceRunner --manual).
    /// </summary>
    public static class RulesReference
    {
        /// <summary>Both sides of a matchup start with this many men (one full frontage) and this morale.</summary>
        public const int SampleStrength = 5000, SampleMorale = 80;
        /// <summary>Ratio (per mille) at or above which a matchup is strong; the weak line is its inverse.</summary>
        public const int StrongPermille = 1250, WeakPermille = 800;
        public const string Strong = "strong", Even = "even", Weak = "weak";

        static List<UnitTypeInfo> _units;
        static List<TerrainInfo> _terrains;
        static List<OrderInfo> _orders;
        static List<MatchupInfo> _matchups;
        static MoraleInfo _morale;
        static CombatInfo _combat;
        static ScoringInfo _scoring;
        static Dictionary<string, object> _table;

        public static UnitType[] UnitTypes => (UnitType[])Enum.GetValues(typeof(UnitType));
        public static Terrain[] TerrainTypes => (Terrain[])Enum.GetValues(typeof(Terrain));
        public static OrderType[] OrderTypes => (OrderType[])Enum.GetValues(typeof(OrderType));

        // ---------------- ids and names ----------------

        /// <summary>HeavyInfantry -> heavy_infantry.</summary>
        public static string IdOf(string enumName)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < enumName.Length; i++)
            {
                char c = enumName[i];
                if (char.IsUpper(c) && i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>HeavyInfantry -> Heavy infantry.</summary>
        public static string NameOf(string enumName)
        {
            string id = IdOf(enumName).Replace('_', ' ');
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        public static string IdOf(UnitType t) => IdOf(t.ToString());
        public static string IdOf(Terrain t) => IdOf(t.ToString());
        public static string IdOf(OrderType t) => IdOf(t.ToString());

        public static string RatingOf(int ratioPermille) =>
            ratioPermille >= StrongPermille ? Strong : ratioPermille <= WeakPermille ? Weak : Even;

        // ---------------- scratch battles ----------------

        /// <summary>An empty battle: side 0 (south) is the player, side 1 (north); no objectives, no AI damage bonus.</summary>
        static BattleDefinition Field(int width, int height, Terrain fill = Terrain.Open)
        {
            var def = new BattleDefinition
            {
                Id = "rules-reference", Name = "Rules reference", MaxTurns = 99, Width = width, Height = height,
                Terrain = new Terrain[width * height],
            };
            for (int i = 0; i < def.Terrain.Length; i++) def.Terrain[i] = fill;
            for (int i = 0; i < 2; i++)
                def.Sides[i] = new SideDefinition { Index = i, Name = i == 0 ? "South" : "North", HomeEdge = i == 0 ? "south" : "north", AiDamagePercent = 100 };
            return def;
        }

        static void Put(BattleDefinition def, string id, int side, UnitType type, int col, int row, int facing) =>
            Put(def, id, side, UnitRules.ClassProfile(type), col, row, facing);

        static void Put(BattleDefinition def, string id, int side, UnitProfile profile, int col, int row, int facing)
        {
            def.Units.Add(new UnitDefinition
            {
                Id = id, Name = id, Side = side, Type = profile.Class, Profile = profile, Position = Hex.FromOffset(col, row), Facing = facing,
                Strength = SampleStrength, Morale = SampleMorale,
            });
        }

        static BattleState State(BattleDefinition def) => new BattleState(def, 0, Difficulty.Normal, 1);

        static void SetTerrain(BattleDefinition def, int col, int row, Terrain t) => def.Terrain[row * def.Width + col] = t;

        /// <summary>
        /// One strike with no luck (roll 100), as Combat.Resolve would make it: the striker's natural mode (a shooter shoots
        /// from 2 hexes, everyone else fights hand to hand), from the given position.
        /// </summary>
        public static int Strike(UnitType attacker, UnitType defender, AttackPosition pos, bool charge,
            Terrain attackerOn = Terrain.Open, Terrain defenderOn = Terrain.Open, int extraPercent = 100) =>
            Strike(UnitRules.ClassProfile(attacker), UnitRules.ClassProfile(defender), pos, charge, attackerOn, defenderOn, extraPercent);

        /// <summary>The same for profiles: a firearm unit volleys (it is fire) unless it charges.</summary>
        public static int Strike(UnitProfile attacker, UnitProfile defender, AttackPosition pos, bool charge,
            Terrain attackerOn = Terrain.Open, Terrain defenderOn = Terrain.Open, int extraPercent = 100)
        {
            var def = Field(3, 3);
            Put(def, "a", 0, attacker, 1, 2, HexDir.N);
            Put(def, "d", 1, defender, 1, 1, HexDir.S);
            SetTerrain(def, 1, 2, attackerOn);
            SetTerrain(def, 1, 1, defenderOn);
            var s = State(def);
            var a = s.Find("a");
            var d = s.Find("d");
            bool ranged = Tactics.IsRanged(a);
            bool fire = ranged || Combat.IsFire(a, 1, charge);
            return Combat.ComputeLosses(s, a, a.Position, d, pos, fire, charge && !ranged, extraPercent, 100);
        }

        /// <summary>Losses of one fire strike at <paramref name="distance"/> against line infantry on open ground (no luck).</summary>
        public static int FireStrike(UnitProfile attacker, int distance)
        {
            var def = Field(3, 3);
            Put(def, "a", 0, attacker, 1, 2, HexDir.N);
            Put(def, "d", 1, UnitRules.InfantryProfile, 1, 1, HexDir.S);
            var s = State(def);
            var a = s.Find("a");
            return Combat.ComputeLosses(s, a, a.Position, s.Find("d"), distance, AttackPosition.Front, true, false, 100, 100);
        }

        /// <summary>What the defender strikes back after losing <paramref name="defenderLosses"/> men (0 from the rear or at range).</summary>
        static int StrikeBack(UnitType attacker, UnitType defender, AttackPosition pos, int defenderLosses)
        {
            var def = Field(3, 3);
            Put(def, "a", 0, attacker, 1, 2, HexDir.N);
            Put(def, "d", 1, defender, 1, 1, HexDir.S);
            var s = State(def);
            var a = s.Find("a");
            var d = s.Find("d");
            if (Tactics.IsRanged(a) || pos == AttackPosition.Rear) return 0;
            d.Strength -= defenderLosses;
            if (d.Strength <= 0) return 0;
            int pct = pos == AttackPosition.Front ? Combat.RetaliateFrontPercent : Combat.RetaliateFlankPercent;
            // The attacker has turned to face its target, so the answer always lands on its front.
            return Combat.ComputeLosses(s, d, d.Position, a, AttackPosition.Front, false, false, pct, 100);
        }

        static int HexesPerTurn(UnitProfile type, Terrain t)
        {
            var def = Field(21, 21, t);
            Put(def, "u", 0, type, 10, 10, HexDir.N);
            var s = State(def);
            int max = 0;
            foreach (var r in Pathfinder.Reachable(s, s.Find("u"))) max = Math.Max(max, r.Steps);
            return max;
        }

        static TurnReport RunTurn(BattleState s, params Order[] orders) => TurnResolver.Resolve(s, orders);

        static int WithdrawHexes(UnitProfile type)
        {
            var def = Field(9, 9);
            Put(def, "u", 0, type, 4, 4, HexDir.N);
            Put(def, "foe", 1, UnitType.Infantry, 4, 1, HexDir.S);
            var s = State(def);
            var u = s.Find("u");
            var start = u.Position;
            RunTurn(s, Order.Withdraw("u"), Order.Move("foe", s.Find("foe").Position));
            return start.DistanceTo(u.Position);
        }

        static int CutDownPermille(UnitProfile type)
        {
            var def = Field(9, 9);
            Put(def, "r", 0, UnitType.Infantry, 4, 4, HexDir.N);
            Put(def, "foe", 1, type, 4, 3, HexDir.S);
            var s = State(def);
            var r = s.Find("r");
            r.State = FormationState.Routing;
            r.Morale = 10;
            var report = RunTurn(s, Order.Move("foe", s.Find("foe").Position));
            foreach (var e in report.Events)
                if (e.Kind == BattleEventKind.CutDown && e.UnitId == "r") return (int)((long)e.DefenderLosses * 1000 / SampleStrength);
            return 0;
        }

        // ---------------- tables ----------------

        /// <summary>One entry per unit profile: the four ancient ones first (in class order), then the gunpowder ones.</summary>
        public static List<UnitTypeInfo> Units()
        {
            if (_units != null) return _units;
            var list = new List<UnitTypeInfo>();
            var initiatives = new SortedSet<int>();
            foreach (var p in UnitRules.AllProfiles) initiatives.Add(p.Stats.Initiative);
            var order = new List<int>(initiatives);
            int infantryMelee = Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false);
            foreach (var p in UnitRules.AllProfiles)
            {
                var st = p.Stats;
                var def = Field(3, 3);
                Put(def, "u", 0, p, 1, 1, HexDir.N);
                var f = State(def).Find("u");
                var info = new UnitTypeInfo
                {
                    Type = p.Class, Profile = p, ProfileId = p.Id, ClassId = IdOf(p.Class), ClassName = NameOf(p.Class.ToString()),
                    // The ancient profiles keep the ids the manual always used; the others use the profile id.
                    Id = p.IsAncient ? IdOf(p.Class) : p.Id,
                    Name = p.IsAncient ? NameOf(p.Class.ToString()) : NameOf(p.Id),
                    Mounted = p.Mounted, Spear = p.Spear, Firearm = p.Firearm, Guns = p.Guns, CanChargeFromRange = p.CanChargeFromRange, Square = p.Square,
                    FirepowerPercent = p.FirepowerPercent,
                    MovePoints = st.MovePoints, OpenHexesPerTurn = HexesPerTurn(p, Terrain.Open),
                    Attack = st.Attack, Defense = st.Defense, Range = st.Range, ChargeBonusPercent = st.ChargeBonus,
                    Initiative = st.Initiative, ActsInGroup = order.IndexOf(st.Initiative) + 1,
                    Shoots = Tactics.IsRanged(f),
                    WithdrawHexes = WithdrawHexes(p),
                    CutsDownRoutersPermille = CutDownPermille(p),
                };
                info.CanCharge = Tactics.CanCharge(f) && st.ChargeBonus > 0;
                // A charging line infantry unit gains nothing against this type's front: the spear rule.
                info.StopsFrontalCharge = Strike(UnitRules.InfantryProfile, p, AttackPosition.Front, true) == Strike(UnitRules.InfantryProfile, p, AttackPosition.Front, false)
                                          && UnitRules.Stats(UnitType.Infantry).ChargeBonus > 0;
                if (p.Firearm || p.Guns)
                    for (int dist = 1; dist <= st.Range; dist++)
                    {
                        int dealt = FireStrike(p, dist);
                        info.Fire.Add(new FireRangeInfo { Distance = dist, Dealt = dealt, RatioPermille = (int)((long)dealt * 1000 / Math.Max(1, infantryMelee)) });
                    }
                list.Add(info);
            }
            foreach (var u in list)
            {
                if (u.Shoots) u.SpecialRules.Add("Shoots up to " + u.Range + " hexes away; a target it shoots cannot strike back.");
                if (u.Shoots && !u.CanCharge) u.SpecialRules.Add("Cannot charge. Holding, it fires at the weakest enemy in range.");
                if (u.CanCharge) u.SpecialRules.Add("Charge adds +" + u.ChargeBonusPercent + "% after moving at least one hex.");
                if (u.StopsFrontalCharge) u.SpecialRules.Add("Charges into its front get no charge bonus.");
                if (u.WithdrawHexes > 1) u.SpecialRules.Add("Withdraws " + u.WithdrawHexes + " hexes instead of 1.");
                if (u.CutsDownRoutersPermille > 0)
                    u.SpecialRules.Add("Cuts down " + u.CutsDownRoutersPermille / 10 + "% of a routing enemy it touches, every turn.");
                foreach (var t in TerrainTypes)
                {
                    int foot = TerrainRules.MoveCost(t, UnitType.Infantry), mine = TerrainRules.MoveCost(t, u.Profile);
                    if (mine >= TerrainRules.Impassable && foot < TerrainRules.Impassable) u.SpecialRules.Add("Cannot enter " + IdOf(t) + ".");
                    else if (mine > foot) u.SpecialRules.Add("Slowed more in " + IdOf(t) + " (" + mine + " points a hex, foot pay " + foot + ").");
                }
                if (u.ActsInGroup == 1) u.SpecialRules.Add("Acts first in every turn.");

                // Traits in plain words, every figure from the Combat constants and the profile.
                if (u.Firearm)
                    u.Traits.Add("Firearm volleys: attacking or holding next to the enemy it fires a volley instead of fighting hand to hand ("
                                 + u.Fire[0].RatioPercent + "% of a line infantry blow; holding it fires at " + Combat.HoldFirePercent
                                 + "% strength). Only firearms and guns return fire.");
                if (u.Firearm || u.Guns)
                    u.Traits.Add("A charge into its front from a ready unit meets a volley first, at " + Combat.ClosingVolleyPercent + "% strength.");
                if (u.Guns)
                {
                    u.Traits.Add("Cannot fire after moving.");
                    u.Traits.Add("Fires with " + u.FirepowerPercent + "% firepower up to " + u.Range + " hexes: "
                                 + Combat.GunRangePercent(1) + "% at 1 hex (canister), " + Combat.GunRangePercent(2) + "% at 2, "
                                 + Combat.GunRangePercent(3) + "% at 3.");
                    u.Traits.Add("Every hit shakes the target's morale by " + Combat.GunMoraleHit + " extra. Answers a frontal melee attack with canister.");
                }
                if (u.Spear) u.Traits.Add("Spear against cavalry charges: a charge into its front gets no charge bonus.");
                if (u.CanChargeFromRange) u.Traits.Add("Can shoot while charging: it shoots up to " + u.Range + " hexes away and can still charge home.");
                if (u.Square)
                    u.Traits.Add("Forms square: holding with enemy horse within " + Combat.SquareRadius + " hexes, it takes " + Combat.SquareVsHorsePercent
                                 + "% damage from horse (no flank, rear or charge bonus) but " + Combat.SquareVsGunsPercent + "% from guns, and strikes at "
                                 + Combat.SquareOwnStrikePercent + "%.");
                if (u.Profile.Elephant)
                    u.Traits.Add("War elephants: take " + Combat.ElephantVsMissilesPercent + "% damage from arrows and javelins and lose " + Combat.ElephantMissileMoraleHit
                                 + " extra morale for each volley that hits. When they break, friends next to them lose " + Combat.ElephantTramplePermille / 10 + "% of their men to the stampede.");
                if (u.Mounted) u.Traits.Add("Mounted: pays more in forest, marsh and rivers, withdraws " + u.WithdrawHexes + " hexes and cuts down routers.");
            }
            return _units = list;
        }

        /// <summary>The unit entry of a profile.</summary>
        public static UnitTypeInfo UnitOf(UnitProfile p)
        {
            foreach (var u in Units()) if (u.Profile == p) return u;
            return null;
        }

        /// <summary>The ancient entry of a counter class.</summary>
        static UnitTypeInfo ClassUnit(UnitType t) => UnitOf(UnitRules.ClassProfile(t));

        public static List<TerrainInfo> Terrains()
        {
            if (_terrains != null) return _terrains;
            var list = new List<TerrainInfo>();
            int openTaken = Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false);
            int openShot = Strike(UnitType.Ranged, UnitType.Infantry, AttackPosition.Front, false);
            foreach (var t in TerrainTypes)
            {
                var info = new TerrainInfo
                {
                    Terrain = t, Id = IdOf(t), Name = NameOf(t.ToString()), Symbol = TerrainRules.ToChar(t),
                    DefensePercent = TerrainRules.DefensePercent(t),
                    DamageTakenPercent = Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false, Terrain.Open, t) * 100 / openTaken,
                    MeleeFromHerePercent = Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false, t, Terrain.Open) * 100 / openTaken,
                };
                foreach (var u in Units())
                {
                    info.MoveCost[u.Id] = TerrainRules.MoveCost(t, u.Profile);
                    info.HexesPerTurn[u.Id] = HexesPerTurn(u.Profile, t);
                }
                int shotTaken = Strike(UnitType.Ranged, UnitType.Infantry, AttackPosition.Front, false, Terrain.Open, t) * 100 / openShot;
                int shotFrom = Strike(UnitType.Ranged, UnitType.Infantry, AttackPosition.Front, false, t, Terrain.Open) * 100 / openShot;
                if (info.DamageTakenPercent < 100) info.SpecialRules.Add("Defenders here take " + (100 - info.DamageTakenPercent) + "% less damage.");
                if (info.DamageTakenPercent > 100) info.SpecialRules.Add("Defenders here take " + (info.DamageTakenPercent - 100) + "% more damage.");
                // Shots round differently (smaller numbers), so only a real difference counts.
                if (Math.Abs(shotTaken - info.DamageTakenPercent) > 2) info.SpecialRules.Add("Against arrows the change is " + shotTaken + "% instead.");
                if (info.MeleeFromHerePercent > 100)
                {
                    int sameAgain = Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false, t, t) * 100
                                    / Math.Max(1, Strike(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false, Terrain.Open, t));
                    info.SpecialRules.Add("Fighting down from here hits " + (info.MeleeFromHerePercent - 100) + "% harder"
                                          + (sameAgain == 100 ? " (not against a unit on the same terrain)." : "."));
                }
                if (info.MeleeFromHerePercent < 100) info.SpecialRules.Add("Units fighting out of here hit " + (100 - info.MeleeFromHerePercent) + "% softer.");
                if (shotFrom == 100 && info.MeleeFromHerePercent != 100) info.SpecialRules.Add("Shooting from here is not affected.");
                if (TerrainRules.IsWallLine(t)) info.SpecialRules.Add("Foot can only climb onto it as a unit's one free first step; horse and guns cannot enter. Guns that hit a unit standing on it can open a breach.");
                if (t == Terrain.Breach) info.SpecialRules.Add("Rubble left where guns broke a wall or gate; everyone can cross it.");
                list.Add(info);
            }
            return _terrains = list;
        }

        public static MoraleInfo MoraleRules()
        {
            if (_morale != null) return _morale;
            var m = new MoraleInfo
            {
                ShakenAt = Morale.ShakenThreshold, RoutAt = Morale.RoutThreshold,
                FlankShock = Combat.FlankMoraleHit, RearShock = Combat.RearMoraleHit,
                PanicSpread = Morale.RoutSpread, DestroyedBelowPercent = Morale.DestroyedPermille / 10,
                DefaultBreakPercent = new BattleDefinition().BreakThreshold / 10,
            };

            // Shaken and routing modifiers, through Combat.
            {
                var def = Field(3, 3);
                Put(def, "a", 0, UnitType.Infantry, 1, 2, HexDir.N);
                Put(def, "d", 1, UnitType.Infantry, 1, 1, HexDir.S);
                var s = State(def);
                var a = s.Find("a"); var d = s.Find("d");
                int baseHit = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100);
                a.State = FormationState.Shaken;
                m.ShakenDamagePercent = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100) * 100 / baseHit;
                a.State = FormationState.Ready;
                d.State = FormationState.Routing;
                m.HitRoutingPercent = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100) * 100 / baseHit;
            }

            {
                var def = Field(3, 3);
                Put(def, "u", 0, UnitType.Infantry, 1, 1, HexDir.N);
                m.MoralePerPercentLost = Combat.MoraleLoss(State(def).Find("u"), SampleStrength / 100);
            }

            // Rally, through Morale.Rally.
            {
                var def = Field(9, 9);
                Put(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
                Put(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
                var s = State(def);
                var u = s.Find("u");
                var log = new List<BattleEvent>();
                u.Morale = 40; u.State = FormationState.Shaken;
                Morale.Rally(s, u, log);
                m.RallyGain = u.Morale - 40;
                u.Morale = 10; u.State = FormationState.Routing;
                Morale.Rally(s, u, log);
                m.RallyFromRoutGain = u.Morale - 10;
                u.Morale = 0; u.State = FormationState.Routing;
                Morale.Rally(s, u, log);
                m.RallyFromRoutMinimum = u.Morale;

                var foe = s.Find("foe");
                foe.Position = u.Position.Neighbor(HexDir.N);
                u.Morale = 40; u.State = FormationState.Shaken;
                Morale.Rally(s, u, log);
                m.RallyWorksInContact = u.Morale != 40;
            }

            // Recovery out of contact, through a whole turn.
            {
                var def = Field(9, 9);
                Put(def, "u", 0, UnitType.Infantry, 4, 6, HexDir.N);
                Put(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
                var s = State(def);
                var u = s.Find("u");
                u.Morale = 50; u.State = FormationState.Ready;
                RunTurn(s, Order.Hold("u"), Order.Hold("foe"));
                m.RecoveryPerTurn = u.Morale - 50;
            }

            // Surrounded: enemies on three sides, none of them attacking.
            m.SurroundedLoss = -SurroundProbe(out _);
            return _morale = m;
        }

        /// <summary>Morale change and enemy flair points when a formation ends a turn with enemies on three sides.</summary>
        static int SurroundProbe(out int flair)
        {
            var def = Field(9, 9);
            Put(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var centre = Hex.FromOffset(4, 4);
            int[] dirs = { HexDir.N, HexDir.SE, HexDir.SW };
            for (int i = 0; i < dirs.Length; i++)
            {
                var h = centre.Neighbor(dirs[i]);
                Put(def, "e" + i, 1, UnitType.Infantry, h.Col, h.Row, HexDir.Opposite(dirs[i]));
            }
            var s = State(def);
            var orders = new List<Order> { Order.Rally("u") };
            for (int i = 0; i < dirs.Length; i++) orders.Add(Order.Move("e" + i, s.Find("e" + i).Position));
            int before = s.Find("u").Morale, flairBefore = s.Stats[1].FlairPoints;
            TurnResolver.Resolve(s, orders);
            flair = s.Stats[1].FlairPoints - flairBefore;
            return s.Find("u").Morale - before;
        }

        public static CombatInfo CombatRules()
        {
            if (_combat != null) return _combat;
            var c = new CombatInfo
            {
                MeleeBase = Combat.MeleeBase, ShootBase = Combat.RangedBase,
                FlankPercent = Combat.FlankPercent, RearPercent = Combat.RearPercent,
                HoldDefensePercent = Combat.HoldDefensePercent, HoldAttackPercent = Combat.HoldAttackPercent,
                StrikeBackFrontPercent = Combat.RetaliateFrontPercent, StrikeBackFlankPercent = Combat.RetaliateFlankPercent,
                FullFrontage = Combat.Frontage, ExtraMenPercent = Combat.OverFrontagePercent,
            };
            c.StrikeBackFromRear = StrikeBackSeen(AttackPosition.Rear, false);
            c.StrikeBackAtRange = StrikeBackSeen(AttackPosition.Front, true);

            // The luck roll, measured: the spread of real Combat.Resolve results over many seeds.
            {
                var def = Field(3, 3);
                Put(def, "a", 0, UnitType.Infantry, 1, 2, HexDir.N);
                Put(def, "d", 1, UnitType.Infantry, 1, 1, HexDir.S);
                var s = State(def);
                var a = s.Find("a"); var d = s.Find("d");
                int plain = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100);
                int min = int.MaxValue, max = 0;
                for (ulong seed = 1; seed <= 300; seed++)
                {
                    var s2 = new BattleState(def, 0, Difficulty.Normal, seed);
                    var a2 = s2.Find("a"); var d2 = s2.Find("d");
                    var ev = Combat.Resolve(s2, a2, d2, false, 100, new List<BattleEvent>());
                    min = Math.Min(min, ev.DefenderLosses); max = Math.Max(max, ev.DefenderLosses);
                }
                c.RandomMinPercent = (int)Math.Round(min * 100.0 / plain);
                c.RandomMaxPercent = (int)Math.Round(max * 100.0 / plain);
            }

            for (int d = 0; d < 6; d++)
            {
                var p = Combat.PositionOf(new Hex(0, 0), HexDir.N, new Hex(0, 0).Neighbor(d));
                if (p == AttackPosition.Front) c.FrontHexes++;
                else if (p == AttackPosition.Flank) c.FlankHexes++;
                else c.RearHexes++;
            }

            c.FlairFlank = FlairFor(AttackPosition.Flank);
            c.FlairRear = FlairFor(AttackPosition.Rear);
            SurroundProbe(out c.FlairSurround);
            c.ChargeNeedsMove = ChargeFromStandstillIsPlain();
            return _combat = c;
        }

        static Hex HexAt(Hex defender, AttackPosition p)
        {
            for (int d = 0; d < 6; d++)
                if (Combat.PositionOf(defender, HexDir.N, defender.Neighbor(d)) == p) return defender.Neighbor(d);
            return defender.Neighbor(HexDir.N);
        }

        static bool StrikeBackSeen(AttackPosition p, bool ranged)
        {
            var def = Field(9, 9);
            var target = Hex.FromOffset(4, 4);
            var from = HexAt(target, p);
            if (ranged) from = from.Neighbor(target.DirectionToNeighbor(from));
            Put(def, "a", 0, ranged ? UnitType.Ranged : UnitType.Infantry, from.Col, from.Row, HexDir.N);
            Put(def, "d", 1, UnitType.Infantry, 4, 4, HexDir.N);
            var s = State(def);
            var ev = Combat.Resolve(s, s.Find("a"), s.Find("d"), false, 100, new List<BattleEvent>());
            return ev.AttackerLosses > 0;
        }

        static int FlairFor(AttackPosition p)
        {
            var def = Field(9, 9);
            var from = HexAt(Hex.FromOffset(4, 4), p);
            Put(def, "a", 0, UnitType.Infantry, from.Col, from.Row, HexDir.N);
            Put(def, "d", 1, UnitType.Infantry, 4, 4, HexDir.N);
            var s = State(def);
            Combat.Resolve(s, s.Find("a"), s.Find("d"), false, 100, new List<BattleEvent>());
            return s.Stats[0].FlairPoints;
        }

        /// <summary>True when a Charge order given to a unit already in contact lands as a plain attack.</summary>
        static bool ChargeFromStandstillIsPlain()
        {
            int Losses(OrderType type)
            {
                var def = Field(9, 9);
                Put(def, "a", 0, UnitType.Cavalry, 4, 5, HexDir.N);
                Put(def, "d", 1, UnitType.Infantry, 4, 4, HexDir.S);
                var s = State(def);
                var o = type == OrderType.Charge ? Order.Charge("a", "d") : Order.Attack("a", "d");
                var report = TurnResolver.Resolve(s, new[] { o, Order.Move("d", s.Find("d").Position) });
                foreach (var e in report.Events) if (e.Kind == BattleEventKind.Attacked && e.UnitId == "a") return e.DefenderLosses;
                return -1;
            }
            return Losses(OrderType.Charge) == Losses(OrderType.Attack);
        }

        public static List<MatchupInfo> Matchups()
        {
            if (_matchups != null) return _matchups;
            var list = new List<MatchupInfo>();
            foreach (var a in UnitTypes)
                foreach (var d in UnitTypes)
                {
                    int mirror = Strike(d, a, AttackPosition.Front, false);
                    var m = new MatchupInfo
                    {
                        Attacker = a, Defender = d, Mirror = mirror,
                        Ranged = ClassUnit(a).Shoots,
                        Front = Cell(a, d, AttackPosition.Front, false, mirror),
                        Flank = Cell(a, d, AttackPosition.Flank, false, mirror),
                        Rear = Cell(a, d, AttackPosition.Rear, false, mirror),
                        ChargeFront = Cell(a, d, AttackPosition.Front, true, mirror),
                        ChargeFlank = Cell(a, d, AttackPosition.Flank, true, mirror),
                        ChargeRear = Cell(a, d, AttackPosition.Rear, true, mirror),
                    };
                    list.Add(m);
                }
            return _matchups = list;
        }

        static MatchupCell Cell(UnitType a, UnitType d, AttackPosition p, bool charge, int mirror)
        {
            int dealt = Strike(a, d, p, charge);
            int ratio = (int)((long)dealt * 1000 / Math.Max(1, mirror));
            return new MatchupCell { Dealt = dealt, TakenBack = StrikeBack(a, d, p, dealt), RatioPermille = ratio, Rating = RatingOf(ratio) };
        }

        public static MatchupInfo Matchup(UnitType attacker, UnitType defender)
        {
            foreach (var m in Matchups()) if (m.Attacker == attacker && m.Defender == defender) return m;
            return null;
        }

        public static List<OrderInfo> Orders()
        {
            if (_orders != null) return _orders;
            var units = Units();
            var c = CombatRules();
            var m = MoraleRules();
            var list = new List<OrderInfo>();
            foreach (var t in OrderTypes)
            {
                var o = new OrderInfo
                {
                    Type = t, Id = IdOf(t), Name = NameOf(t.ToString()),
                    NeedsTarget = t == OrderType.Attack || t == OrderType.Charge,
                    NeedsDestination = t == OrderType.Move,
                    KeepsHoldBonus = KeepsHoldBonus(t),
                    AllowedWhileRouting = AllowedWhileRouting(t),
                    WorksInContact = t != OrderType.Rally || m.RallyWorksInContact,
                };
                string charger = "";
                int bestCharge = 0;
                foreach (var u in units)
                    if (u.CanCharge && u.ChargeBonusPercent > bestCharge) { bestCharge = u.ChargeBonusPercent; charger = u.Name.ToLowerInvariant(); }
                switch (t)
                {
                    case OrderType.Hold:
                        o.Summary = "Stay put and fight. Enemies attacking your front do " + (100 - 10000 / c.HoldDefensePercent) + "% less damage. "
                                    + "It strikes the weakest enemy in its front arc at " + c.HoldAttackPercent + "% strength; shooters fire at the weakest enemy in range.";
                        o.WhenToUse = "Defending a good position, waiting for the enemy to come to you, or keeping a line steady.";
                        o.Conditions.Add("A formation with no order holds.");
                        o.Conditions.Add("The bonus protects the front only, not the flanks or rear.");
                        break;
                    case OrderType.Move:
                        o.Summary = "March to a hex. No attack this turn.";
                        o.WhenToUse = "Getting into position: round a flank, onto a hill, into a gap.";
                        o.Conditions.Add("Stops as soon as it steps next to an enemy.");
                        o.Conditions.Add("Other formations, friend or foe, block the way.");
                        o.Conditions.Add("Too far away: it goes as far as it can.");
                        break;
                    case OrderType.Attack:
                        o.Summary = "Move up to an enemy and strike it. Melee units pick the rear, then a flank, then the front.";
                        o.WhenToUse = "Hitting an enemy you can reach, best from the side or behind.";
                        o.Conditions.Add("Pick an enemy formation.");
                        o.Conditions.Add("Out of reach this turn: it advances toward the target instead.");
                        o.Conditions.Add("No hold bonus this turn.");
                        break;
                    case OrderType.Charge:
                        o.Summary = "Attack with a bonus for the run-up (" + charger + ": +" + bestCharge + "%).";
                        o.WhenToUse = "Smashing into an enemy one or more hexes away, best into a flank or the rear.";
                        if (c.ChargeNeedsMove) o.Conditions.Add("Must move at least one hex first; from a standstill it is a plain attack.");
                        {
                            string exceptions = "";
                            foreach (var u in units)
                                if (u.Shoots && u.CanCharge) exceptions += (exceptions.Length > 0 ? ", " : "") + u.Name.ToLowerInvariant();
                            o.Conditions.Add(exceptions.Length > 0 ? "Shooters cannot charge, except " + exceptions + "." : "Shooters cannot charge.");
                        }
                        foreach (var u in units)
                            if (u.StopsFrontalCharge) o.Conditions.Add("No bonus against the front of " + u.Name.ToLowerInvariant() + ".");
                        o.Conditions.Add("No hold bonus this turn.");
                        break;
                    case OrderType.Withdraw:
                        o.Summary = "Step back away from the nearest enemy, still facing it.";
                        o.WhenToUse = "Pulling a tired formation out of a losing fight before it breaks, or luring the enemy forward.";
                        foreach (var u in units)
                            o.Conditions.Add(u.Name + ": " + u.WithdrawHexes + (u.WithdrawHexes == 1 ? " hex." : " hexes."));
                        o.Conditions.Add("No hold bonus this turn.");
                        break;
                    case OrderType.Rally:
                        o.Summary = "Steady the men: +" + m.RallyGain + " morale, or turn a rout back into shaken.";
                        o.WhenToUse = "A shaken or routing formation that has got clear of the enemy.";
                        if (!m.RallyWorksInContact) o.Conditions.Add("Does nothing while an enemy is next to it.");
                        o.Conditions.Add("The only order a routing formation will take.");
                        o.Conditions.Add("Cannot raise morale above where it started the battle.");
                        break;
                }
                list.Add(o);
            }
            return _orders = list;
        }

        static bool KeepsHoldBonus(OrderType t)
        {
            var def = Field(9, 9);
            Put(def, "u", 0, UnitType.Infantry, 4, 6, HexDir.N);
            Put(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
            var s = State(def);
            Order o;
            switch (t)
            {
                case OrderType.Move: o = Order.Move("u", Hex.FromOffset(4, 5)); break;
                case OrderType.Attack: o = Order.Attack("u", "foe"); break;
                case OrderType.Charge: o = Order.Charge("u", "foe"); break;
                case OrderType.Withdraw: o = Order.Withdraw("u"); break;
                case OrderType.Rally: o = Order.Rally("u"); break;
                default: o = Order.Hold("u"); break;
            }
            TurnResolver.Resolve(s, new[] { o, Order.Hold("foe") });
            return s.Find("u").Holding;
        }

        static bool AllowedWhileRouting(OrderType t)
        {
            var def = Field(9, 9);
            Put(def, "u", 0, UnitType.Infantry, 4, 6, HexDir.N);
            Put(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
            var session = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            session.BeginBattle();
            session.State.Find("u").State = FormationState.Routing;
            var o = new Order { UnitId = "u", Type = t, TargetId = "foe", Destination = Hex.FromOffset(4, 7) };
            return session.TryIssueOrder(o, out _);
        }

        public static ScoringInfo ScoringRules()
        {
            if (_scoring != null) return _scoring;
            var sc = new ScoringInfo { MatchBand = Scorer.MatchBand };
            var side = new SideDefinition { Weights = new ScoreWeights { Objective = 20, Casualties = 20, Tempo = 20, Survival = 20, Flair = 20 } };
            foreach (var cat in Scorer.Score(side, new OutcomeStats(), 10).Categories) sc.Categories.Add(cat.Category);
            sc.CasualtiesNone = Scorer.CasualtyRating(0, 300) / 10;
            sc.CasualtiesAsHistory = Scorer.CasualtyRating(300, 300) / 10;
            sc.CasualtiesDoubleHistory = Scorer.CasualtyRating(600, 300) / 10;
            sc.RankNames.AddRange(CareerRecord.RankNames);
            sc.RankThresholds.AddRange(CareerRecord.RankThresholds);
            foreach (Verdict v in Enum.GetValues(typeof(Verdict))) sc.Verdicts.Add(Scorer.VerdictText(v));
            return _scoring = sc;
        }

        // ---------------- export ----------------

        /// <summary>
        /// Everything above as plain dictionaries and lists, keyed by id, so a path such as units.cavalry.movePoints
        /// names one number (the manual text uses these paths as {{tokens}}). Built once and shared: treat it as read-only.
        /// </summary>
        public static Dictionary<string, object> ToTable()
        {
            if (_table != null) return _table;
            var root = new Dictionary<string, object>
            {
                { "about", "Generated from the rules code by RulesReference (BalanceRunner --manual). Do not edit by hand." },
                { "sampleStrength", SampleStrength },
                { "sampleMorale", SampleMorale },
                { "strongPermille", StrongPermille },
                { "weakPermille", WeakPermille },
            };

            var units = new Dictionary<string, object>();
            var turnOrder = new List<object>();
            var turnOrderNames = new List<object>();
            var byGroup = new SortedDictionary<int, List<object>>();
            foreach (var u in Units())
            {
                units[u.Id] = new Dictionary<string, object>
                {
                    { "name", u.Name }, { "movePoints", u.MovePoints }, { "openHexesPerTurn", u.OpenHexesPerTurn },
                    { "attack", u.Attack }, { "defense", u.Defense }, { "range", u.Range },
                    { "chargeBonusPercent", u.ChargeBonusPercent }, { "initiative", u.Initiative }, { "actsInGroup", u.ActsInGroup },
                    { "shoots", u.Shoots }, { "canCharge", u.CanCharge }, { "stopsFrontalCharge", u.StopsFrontalCharge },
                    { "withdrawHexes", u.WithdrawHexes }, { "cutsDownRoutersPercent", u.CutsDownRoutersPermille / 10 },
                    { "specialRules", new List<object>(u.SpecialRules) },
                    { "profileId", u.ProfileId }, { "classId", u.ClassId }, { "className", u.ClassName },
                    { "mounted", u.Mounted }, { "spear", u.Spear }, { "firearm", u.Firearm }, { "guns", u.Guns },
                    { "canChargeFromRange", u.CanChargeFromRange }, { "square", u.Square }, { "firepowerPercent", u.FirepowerPercent },
                    { "traits", new List<object>(u.Traits) },
                    { "fire", FireTable(u) },
                };
                if (!byGroup.ContainsKey(u.ActsInGroup)) byGroup[u.ActsInGroup] = new List<object>();
                byGroup[u.ActsInGroup].Add(u.Id);
            }
            foreach (var g in byGroup) turnOrder.AddRange(g.Value);
            foreach (string id in turnOrder) turnOrderNames.Add(((string)((Dictionary<string, object>)units[id])["name"]).ToLowerInvariant());
            root["units"] = units;
            root["turnOrder"] = turnOrder;
            root["turnOrderNames"] = turnOrderNames;

            var terrains = new Dictionary<string, object>();
            foreach (var t in Terrains())
            {
                var cost = new Dictionary<string, object>();
                foreach (var kv in t.MoveCost) cost[kv.Key] = kv.Value;
                var hexes = new Dictionary<string, object>();
                foreach (var kv in t.HexesPerTurn) hexes[kv.Key] = kv.Value;
                terrains[t.Id] = new Dictionary<string, object>
                {
                    { "name", t.Name }, { "symbol", t.Symbol.ToString() }, { "moveCost", cost }, { "hexesPerTurn", hexes },
                    { "defensePercent", t.DefensePercent }, { "damageTakenPercent", t.DamageTakenPercent },
                    { "meleeFromHerePercent", t.MeleeFromHerePercent }, { "specialRules", new List<object>(t.SpecialRules) },
                };
            }
            root["terrain"] = terrains;
            int minHexes = int.MaxValue;
            foreach (var t in Terrains()) foreach (var kv in t.HexesPerTurn) minHexes = Math.Min(minHexes, kv.Value);
            root["minHexesPerTurn"] = minHexes;

            var orders = new Dictionary<string, object>();
            foreach (var o in Orders())
            {
                orders[o.Id] = new Dictionary<string, object>
                {
                    { "name", o.Name }, { "summary", o.Summary }, { "whenToUse", o.WhenToUse },
                    { "needsTarget", o.NeedsTarget }, { "needsDestination", o.NeedsDestination },
                    { "keepsHoldBonus", o.KeepsHoldBonus }, { "allowedWhileRouting", o.AllowedWhileRouting },
                    { "worksInContact", o.WorksInContact }, { "conditions", new List<object>(o.Conditions) },
                };
            }
            root["orders"] = orders;

            // Combat is indexed by counter class, so a profile's row and column are its class's (a musketeers row equals the
            // infantry row). Every unit id is a key so a table built from Units() resolves; the fire summaries live on the units.
            var matchups = new Dictionary<string, object>();
            foreach (var ua in Units())
                foreach (var ud in Units())
                {
                    var m = Matchup(ua.Type, ud.Type);
                    if (!matchups.TryGetValue(ua.Id, out var row)) matchups[ua.Id] = row = new Dictionary<string, object>();
                    ((Dictionary<string, object>)row)[ud.Id] = new Dictionary<string, object>
                    {
                        { "ranged", m.Ranged }, { "mirror", m.Mirror },
                        { "front", CellTable(m.Front) }, { "flank", CellTable(m.Flank) }, { "rear", CellTable(m.Rear) }, { "chargeFront", CellTable(m.ChargeFront) },
                        { "chargeFlank", CellTable(m.ChargeFlank) }, { "chargeRear", CellTable(m.ChargeRear) },
                    };
                }
            root["matchups"] = matchups;

            var c = CombatRules();
            root["combat"] = new Dictionary<string, object>
            {
                { "meleeBasePermille", c.MeleeBase }, { "shootBasePermille", c.ShootBase },
                { "flankPercent", c.FlankPercent }, { "rearPercent", c.RearPercent },
                { "flankBonusPercent", c.FlankPercent - 100 }, { "rearBonusPercent", c.RearPercent - 100 },
                { "holdDefensePercent", c.HoldDefensePercent }, { "holdDamageCutPercent", 100 - 10000 / c.HoldDefensePercent },
                { "holdAttackPercent", c.HoldAttackPercent },
                { "strikeBackFrontPercent", c.StrikeBackFrontPercent }, { "strikeBackFlankPercent", c.StrikeBackFlankPercent },
                { "strikeBackFromRear", c.StrikeBackFromRear }, { "strikeBackAtRange", c.StrikeBackAtRange },
                { "fullFrontage", c.FullFrontage }, { "extraMenPercent", c.ExtraMenPercent },
                { "randomMinPercent", c.RandomMinPercent }, { "randomMaxPercent", c.RandomMaxPercent },
                { "frontHexes", c.FrontHexes }, { "flankHexes", c.FlankHexes }, { "rearHexes", c.RearHexes },
                { "flairFlank", c.FlairFlank }, { "flairRear", c.FlairRear }, { "flairSurround", c.FlairSurround },
                { "chargeNeedsMove", c.ChargeNeedsMove },
                { "cadetDealtBonusPercent", Combat.CadetPlayerDealtPercent - 100 }, { "cadetTakenCutPercent", 100 - Combat.CadetPlayerTakenPercent },
            };

            var mo = MoraleRules();
            root["morale"] = new Dictionary<string, object>
            {
                { "shakenAt", mo.ShakenAt }, { "routAt", mo.RoutAt },
                { "shakenDamagePercent", mo.ShakenDamagePercent }, { "shakenDamageCutPercent", 100 - mo.ShakenDamagePercent },
                { "hitRoutingPercent", mo.HitRoutingPercent }, { "hitRoutingBonusPercent", mo.HitRoutingPercent - 100 },
                { "flankShock", mo.FlankShock }, { "rearShock", mo.RearShock }, { "panicSpread", mo.PanicSpread },
                { "destroyedBelowPercent", mo.DestroyedBelowPercent }, { "recoveryPerTurn", mo.RecoveryPerTurn },
                { "rallyGain", mo.RallyGain }, { "rallyFromRoutGain", mo.RallyFromRoutGain }, { "rallyFromRoutMinimum", mo.RallyFromRoutMinimum },
                { "rallyWorksInContact", mo.RallyWorksInContact }, { "surroundedLoss", mo.SurroundedLoss },
                { "defaultBreakPercent", mo.DefaultBreakPercent }, { "moralePerPercentLost", mo.MoralePerPercentLost },
            };

            var sc = ScoringRules();
            var ranks = new List<object>();
            for (int i = 0; i < sc.RankNames.Count; i++)
                ranks.Add(new Dictionary<string, object> { { "name", sc.RankNames[i] }, { "points", sc.RankThresholds[i] } });
            root["scoring"] = new Dictionary<string, object>
            {
                { "categories", new List<object>(sc.Categories) }, { "categoryCount", sc.Categories.Count },
                { "matchBand", sc.MatchBand },
                { "casualtiesNone", sc.CasualtiesNone }, { "casualtiesAsHistory", sc.CasualtiesAsHistory }, { "casualtiesDoubleHistory", sc.CasualtiesDoubleHistory },
                { "ranks", ranks }, { "topRank", sc.RankNames[sc.RankNames.Count - 1] },
                { "topRankPoints", sc.RankThresholds[sc.RankThresholds.Count - 1] },
                { "verdicts", new List<object>(sc.Verdicts) },
            };
            return _table = root;
        }

        /// <summary>units.musketeers.fire.1.dealt: the fire summary by distance (empty for units that do not fire).</summary>
        static Dictionary<string, object> FireTable(UnitTypeInfo u)
        {
            var t = new Dictionary<string, object>();
            foreach (var f in u.Fire)
                t[f.Distance.ToString()] = new Dictionary<string, object>
                {
                    { "dealt", f.Dealt }, { "ratioPermille", f.RatioPermille }, { "ratioPercent", f.RatioPercent },
                };
            return t;
        }

        static Dictionary<string, object> CellTable(MatchupCell c) => new Dictionary<string, object>
        {
            { "dealt", c.Dealt }, { "takenBack", c.TakenBack }, { "ratioPermille", c.RatioPermille }, { "rating", c.Rating },
        };

        /// <summary>The tables as pretty JSON with \n line ends: the content of docs/design/manual-tables.json.</summary>
        public static string ToJson() => MiniJson.Write(ToTable(), pretty: true).Replace("\r\n", "\n") + "\n";

        /// <summary>
        /// Looks up a dotted path (units.cavalry.movePoints, scoring.ranks.0.name) in <see cref="ToTable"/>.
        /// Returns null when the path does not exist.
        /// </summary>
        public static object Lookup(string path)
        {
            object cur = ToTable();
            foreach (var part in path.Split('.'))
            {
                if (cur is Dictionary<string, object> d) { if (!d.TryGetValue(part, out cur)) return null; }
                else if (cur is List<object> l && int.TryParse(part, out int i) && i >= 0 && i < l.Count) cur = l[i];
                else return null;
            }
            return cur;
        }
    }
}
