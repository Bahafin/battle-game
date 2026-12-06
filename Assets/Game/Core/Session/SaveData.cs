using System;
using System.Collections.Generic;
using System.Globalization;
using BattleGame.Core.Hexes;
using BattleGame.Core.Json;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Session
{
    /// <summary>
    /// A versioned save: the battle, side, difficulty, seed and every player action.
    /// The platform layer writes the JSON to disk (Unity: Application.persistentDataPath) after every turn.
    /// </summary>
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public sealed class Deployment
        {
            public string UnitId;
            public int Col, Row;
            public int Facing;
            public bool FacingOnly;
        }

        public int Version = CurrentVersion;
        public string BattleId;
        public int PlayerSide;
        public Difficulty Difficulty;
        public ulong Seed;
        public bool Started;
        public readonly List<Deployment> Deployments = new List<Deployment>();
        public readonly List<List<Order>> Turns = new List<List<Order>>();

        public string ToJson()
        {
            var deployments = new List<object>();
            foreach (var d in Deployments)
            {
                var o = new Dictionary<string, object> { { "unit", d.UnitId }, { "at", new List<object> { d.Col, d.Row } } };
                if (d.FacingOnly) { o["facing"] = HexDir.Name(d.Facing); o["facingOnly"] = true; }
                deployments.Add(o);
            }
            var turns = new List<object>();
            foreach (var t in Turns)
            {
                var orders = new List<object>();
                foreach (var order in t)
                {
                    var o = new Dictionary<string, object> { { "unit", order.UnitId }, { "order", order.Type.ToString().ToLowerInvariant() } };
                    if (order.TargetId != null) o["target"] = order.TargetId;
                    if (order.AttackHex.HasValue) o["from"] = new List<object> { order.AttackHex.Value.Col, order.AttackHex.Value.Row };
                    if (order.Type == OrderType.Move) o["to"] = new List<object> { order.Destination.Col, order.Destination.Row };
                    orders.Add(o);
                }
                turns.Add(orders);
            }
            var root = new Dictionary<string, object>
            {
                { "version", Version },
                { "battle", BattleId },
                { "side", PlayerSide },
                { "difficulty", Difficulty.ToString().ToLowerInvariant() },
                // As a string: a 64-bit seed does not survive a JSON number round trip in every parser.
                { "seed", Seed.ToString(CultureInfo.InvariantCulture) },
                { "started", Started },
                { "deployments", deployments },
                { "turns", turns },
            };
            return MiniJson.Write(root);
        }

        public static SaveData FromJson(string json)
        {
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) throw new JsonException("Save must be a JSON object");
            int version = root.TryGetValue("version", out var v) && v is long lv ? (int)lv : 0;
            if (version < 1 || version > CurrentVersion) throw new JsonException("Unsupported save version " + version);

            var save = new SaveData
            {
                Version = version,
                BattleId = root["battle"] as string,
                PlayerSide = (int)(long)root["side"],
                Difficulty = (root["difficulty"] as string) == "cadet" ? Difficulty.Cadet : Difficulty.Normal,
                Seed = ulong.Parse((string)root["seed"], CultureInfo.InvariantCulture),
                Started = root.TryGetValue("started", out var st) && st is bool b && b,
            };
            foreach (var item in (List<object>)root["deployments"])
            {
                var o = (Dictionary<string, object>)item;
                var at = (List<object>)o["at"];
                var d = new Deployment { UnitId = (string)o["unit"], Col = (int)(long)at[0], Row = (int)(long)at[1] };
                if (o.TryGetValue("facingOnly", out var fo) && fo is bool fob && fob)
                {
                    d.FacingOnly = true;
                    d.Facing = HexDir.Parse((string)o["facing"]);
                }
                save.Deployments.Add(d);
            }
            foreach (var turn in (List<object>)root["turns"])
            {
                var orders = new List<Order>();
                foreach (var item in (List<object>)turn)
                {
                    var o = (Dictionary<string, object>)item;
                    if (!Order.TryParseType(o["order"] as string, out var type)) throw new JsonException("Unknown order in save");
                    var order = new Order { UnitId = (string)o["unit"], Type = type };
                    if (o.TryGetValue("target", out var t)) order.TargetId = t as string;
                    if (o.TryGetValue("to", out var to) && to is List<object> hex) order.Destination = Hex.FromOffset((int)(long)hex[0], (int)(long)hex[1]);
                    if (o.TryGetValue("from", out var af) && af is List<object> ah) order.AttackHex = Hex.FromOffset((int)(long)ah[0], (int)(long)ah[1]);
                    orders.Add(order);
                }
                save.Turns.Add(orders);
            }
            return save;
        }
    }
}
