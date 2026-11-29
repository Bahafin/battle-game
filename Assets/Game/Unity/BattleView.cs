using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Scoring;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>
    /// M0 prototype view. Builds everything in code, so any scene works: the map, the tokens, tap and controller
    /// input, and a simple on-screen UI. All rules come from BattleSession in the core; this class only shows
    /// state and turns taps into orders.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<BattleView>() == null) new GameObject("BattleView").AddComponent<BattleView>();
        }

        enum Screen { SideSelect, Deploy, Command, Animating, Result }

        const string BattleId = "cannae";
        const float AnimSeconds = 0.4f;

        Screen _screen = Screen.SideSelect;
        BattleDefinition _def;
        string _loadError;
        BattleSession _session;
        BattleResult _result;
        bool _cadet;

        Camera _cam;
        Material _mat;
        Font _font;
        Transform _mapRoot, _unitRoot, _lineRoot;
        readonly Dictionary<Hex, Mesh> _tiles = new Dictionary<Hex, Mesh>();
        readonly Dictionary<Hex, Color> _tileColors = new Dictionary<Hex, Color>();
        readonly Dictionary<string, UnitToken> _tokens = new Dictionary<string, UnitToken>();
        readonly Dictionary<string, LineRenderer> _orderLines = new Dictionary<string, LineRenderer>();
        Quaternion _viewRotation = Quaternion.identity;

        Formation _selected;
        Formation _inspected;
        bool _chargeMode;
        string _message = "";
        readonly List<string> _log = new List<string>();
        bool _logExpanded;
        float _animT;

        // Input
        Vector2 _pressPos;
        bool _pressing;
        Hex _cursor;
        bool _cursorVisible;
        readonly List<Rect> _uiRects = new List<Rect>();
        readonly List<Rect> _uiRectsNext = new List<Rect>();

        // UI scale: buttons are at least 44 points tall on phones.
        float _ui = 1f;
        GUIStyle _button, _label, _title, _box, _small;
        Vector2 _scroll;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            Application.targetFrameRate = 60;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _mat = new Material(shader);

            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.12f, 0.13f, 0.11f);
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 50f;

            _mapRoot = new GameObject("Map").transform;
            _unitRoot = new GameObject("Units").transform;
            _lineRoot = new GameObject("Orders").transform;

            var text = Resources.Load<TextAsset>("Battles/" + BattleId);
            if (text == null) { _loadError = "Missing Resources/Battles/" + BattleId + ".json"; return; }
            try
            {
                _def = BattleLoader.FromJson(text.text);
                var errors = BattleValidator.Validate(_def);
                if (errors.Count > 0) _loadError = "Battle file errors:\n" + string.Join("\n", errors);
            }
            catch (BattleDataException e) { _loadError = e.Message; }
            if (_def != null) BuildMap();
        }

        void BuildMap()
        {
            for (int row = 0; row < _def.Height; row++)
                for (int col = 0; col < _def.Width; col++)
                {
                    var h = Hex.FromOffset(col, row);
                    var color = TerrainColor(_def.TerrainAt(col, row));
                    var mesh = MeshFactory.Hexagon(HexLayout.Size * 0.95f, color);
                    MeshFactory.Create("Hex " + h, _mapRoot, mesh, _mat, HexLayout.ToWorld(h, 0.5f));
                    _tiles[h] = mesh;
                    _tileColors[h] = color;
                }
            _cursor = Hex.FromOffset(_def.Width / 2, _def.Height / 2);
        }

        static Color TerrainColor(Terrain t)
        {
            switch (t)
            {
                case Terrain.Forest: return new Color(0.24f, 0.42f, 0.24f);
                case Terrain.Hill: return new Color(0.64f, 0.55f, 0.38f);
                case Terrain.River: return new Color(0.28f, 0.48f, 0.78f);
                case Terrain.Marsh: return new Color(0.38f, 0.50f, 0.44f);
                case Terrain.Road: return new Color(0.72f, 0.66f, 0.52f);
                default: return new Color(0.58f, 0.67f, 0.40f);
            }
        }

        void StartBattle(int side)
        {
            foreach (var t in _tokens.Values) Destroy(t.Root);
            _tokens.Clear();
            foreach (var l in _orderLines.Values) Destroy(l.gameObject);
            _orderLines.Clear();
            _log.Clear();
            _result = null;

            ulong seed = (ulong)System.DateTime.UtcNow.Ticks;
            _session = BattleSession.Start(_def, side, _cadet ? Difficulty.Cadet : Difficulty.Normal, seed);

            // The player's side is always at the bottom of the screen.
            bool playerAtTop = _def.Sides[side].HomeEdge == "north";
            _viewRotation = playerAtTop ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;

            foreach (var f in _session.State.Units)
                _tokens[f.Id] = new UnitToken(f, _unitRoot, _mat, _font);
            SyncTokens(snap: true);
            _selected = null;
            _inspected = null;
            _message = "Deployment: tap a formation, then a highlighted hex to move it. Tap Begin when ready.";
            _screen = Screen.Deploy;
            RefreshHighlights();
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            FitCamera();
            if (_def == null) return;

            if (_screen == Screen.Animating)
            {
                _animT += Time.deltaTime / AnimSeconds;
                foreach (var t in _tokens.Values) t.Animate(Mathf.Min(1f, _animT));
                if (_animT >= 1f) FinishTurnAnimation();
                return;
            }
            if (_screen == Screen.Deploy || _screen == Screen.Command)
            {
                HandlePointer();
                HandleGamepad();
            }
        }

        void FitCamera()
        {
            if (_def == null) return;
            var min = HexLayout.ToWorld(Hex.FromOffset(0, 0));
            var max = min;
            for (int row = 0; row < _def.Height; row++)
                for (int col = 0; col < _def.Width; col++)
                {
                    var p = HexLayout.ToWorld(Hex.FromOffset(col, row));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            var center = (min + max) / 2f;
            float halfW = (max.x - min.x) / 2f + 1.2f;
            float halfH = (max.y - min.y) / 2f + 1.2f;
            // Leave room for the top and bottom UI bars (about 30% of the screen together).
            float usable = 0.70f;
            float aspect = (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height);
            _cam.orthographicSize = Mathf.Max(halfH / usable, halfW / aspect / usable);
            // Shift the map up slightly because the bottom bar is taller than the top bar.
            var offset = _viewRotation * new Vector3(0, -_cam.orthographicSize * 0.06f, 0);
            _cam.transform.SetPositionAndRotation(new Vector3(center.x, center.y, -10f) + offset, _viewRotation);
        }

        // ------------------------------------------------------------------ input

        void HandlePointer()
        {
            var p = Pointer.current;
            if (p == null) return;
            if (p.press.wasPressedThisFrame)
            {
                _pressPos = p.position.ReadValue();
                _pressing = !OverUi(_pressPos);
            }
            if (p.press.wasReleasedThisFrame && _pressing)
            {
                _pressing = false;
                var pos = p.position.ReadValue();
                if ((pos - _pressPos).magnitude < 40f * _ui && !OverUi(pos))
                {
                    _cursorVisible = false;
                    var world = _cam.ScreenToWorldPoint(new Vector3(pos.x, pos.y, 10f));
                    OnTap(HexLayout.FromWorld(world));
                }
            }
        }

        void HandleGamepad()
        {
            var g = Gamepad.current;
            if (g == null) return;
            int dc = 0, dr = 0;
            if (g.dpad.up.wasPressedThisFrame) dr = -1;
            if (g.dpad.down.wasPressedThisFrame) dr = 1;
            if (g.dpad.left.wasPressedThisFrame) dc = -1;
            if (g.dpad.right.wasPressedThisFrame) dc = 1;
            if (_viewRotation != Quaternion.identity) { dc = -dc; dr = -dr; }
            if (dc != 0 || dr != 0)
            {
                _cursorVisible = true;
                int col = Mathf.Clamp(_cursor.Col + dc, 0, _def.Width - 1);
                int row = Mathf.Clamp(_cursor.Row + dr, 0, _def.Height - 1);
                _cursor = Hex.FromOffset(col, row);
                RefreshHighlights();
            }
            if (g.buttonSouth.wasPressedThisFrame) { _cursorVisible = true; OnTap(_cursor); }
            if (g.buttonEast.wasPressedThisFrame) { Deselect(); }
            if (_selected != null && _screen == Screen.Command)
            {
                if (g.buttonNorth.wasPressedThisFrame) Issue(Order.Hold(_selected.Id));
                if (g.buttonWest.wasPressedThisFrame) { _chargeMode = !_chargeMode; }
            }
            if (g.startButton.wasPressedThisFrame)
            {
                if (_screen == Screen.Deploy) BeginCommand();
                else if (_screen == Screen.Command) EndTurn();
            }
        }

        bool OverUi(Vector2 screenPos)
        {
            var gui = new Vector2(screenPos.x, UnityEngine.Screen.height - screenPos.y);
            foreach (var r in _uiRects) if (r.Contains(gui)) return true;
            return false;
        }

        void OnTap(Hex h)
        {
            var state = _session.State;
            if (!state.Map.Contains(h)) { Deselect(); return; }
            var unit = state.UnitAt(h);
            int player = _session.PlayerSide;

            if (_screen == Screen.Deploy)
            {
                if (_selected != null && (unit == null || unit.Side == player) && unit != _selected)
                {
                    if (_session.TryDeploy(_selected.Id, h, out var err)) { SyncTokens(snap: true); _message = _selected.Name + " redeployed."; }
                    else _message = err;
                    Deselect(keepMessage: true);
                    return;
                }
                if (unit != null && unit.Side == player) { Select(unit); return; }
                _inspected = unit;
                Deselect(keepMessage: false);
                return;
            }

            // Command phase
            // A friend that has been ordered away leaves its hex free, so the selected formation may be sent there.
            if (unit != null && unit.Side == player && _selected != null && unit != _selected && _selected.OnField
                && PlannedVacated(_selected).Contains(h)
                && Pathfinder.Reachable(state, _selected, treatAsEmpty: PlannedVacated(_selected)).Exists(r => r.Hex == h))
            {
                Issue(Order.Move(_selected.Id, h));
                return;
            }
            if (unit != null && unit.Side == player)
            {
                if (_selected == unit) Deselect(); else Select(unit);
                return;
            }
            if (_selected != null)
            {
                if (unit != null) Issue(_chargeMode ? Order.Charge(_selected.Id, unit.Id) : Order.Attack(_selected.Id, unit.Id));
                else Issue(Order.Move(_selected.Id, h));
                return;
            }
            _inspected = unit;
            RefreshHighlights();
        }

        /// <summary>Hexes of the player's other formations that have orders taking them away this turn.</summary>
        HashSet<Hex> PlannedVacated(Formation except)
        {
            var result = new HashSet<Hex>();
            foreach (var u in _session.State.Units)
            {
                if (u == except || u.Side != _session.PlayerSide || !u.OnField) continue;
                var o = _session.PendingOrder(u.Id);
                if (o == null) continue;
                if (o.Type == OrderType.Move && o.Destination != u.Position) result.Add(u.Position);
                else if (o.Type == OrderType.Withdraw) result.Add(u.Position);
            }
            return result;
        }

        void Select(Formation f)
        {
            _selected = f;
            _inspected = null;
            _chargeMode = false;
            _message = "";
            RefreshHighlights();
        }

        void Deselect(bool keepMessage = false)
        {
            _selected = null;
            _chargeMode = false;
            if (!keepMessage) _message = "";
            RefreshHighlights();
        }

        void Issue(Order order)
        {
            if (_session.TryIssueOrder(order, out var err))
            {
                _message = _session.State.Find(order.UnitId).Name + ": " + Describe(order);
                UpdateOrderLine(order.UnitId);
                Deselect(keepMessage: true);
            }
            else _message = err;
        }

        string Describe(Order o)
        {
            switch (o.Type)
            {
                case OrderType.Attack: return "attack " + _session.State.Find(o.TargetId).Name;
                case OrderType.Charge: return "charge " + _session.State.Find(o.TargetId).Name;
                case OrderType.Move: return "move";
                default: return o.Type.ToString().ToLowerInvariant();
            }
        }

        void BeginCommand()
        {
            _session.BeginBattle();
            foreach (var e in _session.TurnStartEvents) _log.Add(e.Text);
            _screen = Screen.Command;
            _message = "Tap a formation, then tap a hex to move or an enemy to attack. End the turn when ready.";
            Deselect(keepMessage: true);
            SyncTokens(snap: true);
        }

        void EndTurn()
        {
            int turn = _session.State.Turn;
            var report = _session.EndTurn();
            _log.Clear();
            _log.Add("Turn " + turn);
            foreach (var e in report.Events)
                if (e.Kind != BattleEventKind.Moved) _log.Add(e.Text);
            foreach (var l in _orderLines.Values) l.enabled = false;
            Deselect();
            _inspected = null;
            _animT = 0f;
            SyncTokens(snap: false);
            _screen = Screen.Animating;
        }

        void FinishTurnAnimation()
        {
            SyncTokens(snap: true);
            if (_session.Phase == BattlePhase.Ended)
            {
                _result = _session.GetResult();
                _screen = Screen.Result;
            }
            else
            {
                _screen = Screen.Command;
                _message = "";
            }
            RefreshHighlights();
        }

        // ------------------------------------------------------------------ visuals

        void SyncTokens(bool snap)
        {
            foreach (var f in _session.State.Units)
                if (_tokens.TryGetValue(f.Id, out var t)) t.Sync(f, _viewRotation, snap);
        }

        void RefreshHighlights()
        {
            foreach (var kv in _tiles) MeshFactory.SetColor(kv.Value, _tileColors[kv.Key]);
            if (_session == null) return;
            foreach (var t in _tokens.Values) t.SetRing(Color.clear);
            var state = _session.State;

            if (_screen == Screen.Deploy)
            {
                var zone = _def.Sides[_session.PlayerSide].Deployment;
                foreach (var kv in _tiles)
                    if (zone.Contains(kv.Key)) MeshFactory.SetColor(kv.Value, Color.Lerp(_tileColors[kv.Key], Color.white, 0.25f));
            }
            else if (_selected != null && _selected.OnField)
            {
                var reach = Pathfinder.Reachable(state, _selected, treatAsEmpty: PlannedVacated(_selected));
                foreach (var r in reach)
                    if (_tiles.TryGetValue(r.Hex, out var mesh)) MeshFactory.SetColor(mesh, Color.Lerp(_tileColors[r.Hex], Color.white, 0.35f));
                foreach (var e in state.Units)
                    if (e.Side != _selected.Side && e.OnField && Tactics.BestAttackHex(state, _selected, e, reach, out _))
                        _tokens[e.Id].SetRing(new Color(0.95f, 0.2f, 0.15f));
            }
            if (_selected != null) _tokens[_selected.Id].SetRing(new Color(1f, 0.92f, 0.2f));
            if (_inspected != null && _tokens.TryGetValue(_inspected.Id, out var it)) it.SetRing(new Color(0.8f, 0.8f, 0.8f));
            if (_cursorVisible && _tiles.TryGetValue(_cursor, out var cm)) MeshFactory.SetColor(cm, new Color(1f, 1f, 0.6f));
        }

        void UpdateOrderLine(string unitId)
        {
            var order = _session.PendingOrder(unitId);
            var unit = _session.State.Find(unitId);
            if (!_orderLines.TryGetValue(unitId, out var line))
            {
                var go = new GameObject("Order " + unitId);
                go.transform.SetParent(_lineRoot, false);
                line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = _mat;
                line.positionCount = 2;
                line.widthMultiplier = 0.1f;
                line.useWorldSpace = true;
                _orderLines[unitId] = line;
            }
            if (order == null || (order.Type != OrderType.Move && order.Type != OrderType.Attack && order.Type != OrderType.Charge))
            {
                line.enabled = false;
                return;
            }
            Hex to = order.Type == OrderType.Move ? order.Destination : _session.State.Find(order.TargetId).Position;
            Color c = order.Type == OrderType.Move ? new Color(1f, 1f, 1f, 0.85f) : order.Type == OrderType.Charge ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.2f, 0.2f);
            line.startColor = line.endColor = c;
            line.SetPosition(0, HexLayout.ToWorld(unit.Position, -0.3f));
            line.SetPosition(1, HexLayout.ToWorld(to, -0.3f));
            line.enabled = true;
        }

        // ------------------------------------------------------------------ UI (IMGUI for the prototype)

        void SetupStyles()
        {
            float dpi = UnityEngine.Screen.dpi;
            _ui = dpi > 0 ? Mathf.Max(1f, dpi / 160f) : UnityEngine.Screen.height / 720f;
            _ui = Mathf.Clamp(_ui, 1f, 4f);
            if (_button != null && Mathf.Approximately(_button.fontSize, Mathf.RoundToInt(17 * _ui))) return;
            _button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(17 * _ui), wordWrap = true };
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * _ui), wordWrap = true, richText = true };
            _small = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(13 * _ui) };
            _title = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(28 * _ui), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _box = new GUIStyle(GUI.skin.box);
        }

        bool Button(Rect r, string text)
        {
            _uiRectsNext.Add(r);
            return GUI.Button(r, text, _button);
        }

        void Panel(Rect r)
        {
            _uiRectsNext.Add(r);
            GUI.Box(r, GUIContent.none, _box);
            GUI.Box(r, GUIContent.none, _box);
        }

        void OnGUI()
        {
            SetupStyles();
            if (Event.current.type == EventType.Layout) { _uiRects.Clear(); _uiRects.AddRange(_uiRectsNext); _uiRectsNext.Clear(); }

            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            float pad = 8 * _ui, btnH = Mathf.Max(44 * _ui, 44f);

            if (_loadError != null)
            {
                GUI.Label(new Rect(pad, pad, w - 2 * pad, h - 2 * pad), _loadError, _label);
                return;
            }

            switch (_screen)
            {
                case Screen.SideSelect: DrawSideSelect(w, h, pad, btnH); break;
                case Screen.Result: DrawResult(w, h, pad, btnH); break;
                default: DrawBattleHud(w, h, pad, btnH); break;
            }
        }

        void DrawSideSelect(float w, float h, float pad, float btnH)
        {
            var panel = new Rect(w * 0.1f, h * 0.06f, w * 0.8f, h * 0.88f);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            GUILayout.Label(_def.Name + " (" + _def.Year + ")", _title);
            GUILayout.Space(pad);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            GUILayout.Label(_def.Briefing, _label);
            GUILayout.Space(pad);
            for (int s = 0; s < 2; s++)
            {
                var side = _def.Sides[s];
                GUILayout.Label("<b>" + side.Name + "</b> (" + side.Commander + ", " + side.DifficultyTag + "): " + ObjectivesText(side) +
                                ". Score to beat: " + Scorer.Benchmark(_def, s) + ".", _label);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(pad);
            _cadet = GUILayout.Toggle(_cadet, _cadet ? "  Cadet difficulty (easier)" : "  Normal difficulty", _button, GUILayout.Height(btnH));
            GUILayout.BeginHorizontal();
            for (int s = 0; s < 2; s++)
                if (GUILayout.Button("Command " + _def.Sides[s].Name, _button, GUILayout.Height(btnH * 1.3f))) StartBattle(s);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        static string ObjectivesText(SideDefinition side)
        {
            var parts = new List<string>();
            foreach (var o in side.Objectives) parts.Add(o.Description ?? o.Type.ToString());
            return string.Join("; ", parts);
        }

        void DrawBattleHud(float w, float h, float pad, float btnH)
        {
            var state = _session.State;
            // Top bar: turn and army status.
            var top = new Rect(0, 0, w, btnH + pad * 2);
            Panel(top);
            string phase = _screen == Screen.Deploy ? "Deployment" : "Turn " + Mathf.Min(state.Turn, _def.MaxTurns) + " of " + _def.MaxTurns;
            string status = phase + "    " + _def.Sides[0].Name + " broken " + state.BrokenPermille(0) / 10 + "%    " +
                            _def.Sides[1].Name + " broken " + state.BrokenPermille(1) / 10 + "%    You: " + _def.Sides[_session.PlayerSide].Name;
            GUI.Label(new Rect(pad, pad, w - btnH * 4, btnH), status, _label);

            var endRect = new Rect(w - btnH * 3.2f - pad, pad, btnH * 3.2f, btnH);
            if (_screen == Screen.Deploy) { if (Button(endRect, "Begin battle")) BeginCommand(); }
            else if (_screen == Screen.Command) { if (Button(endRect, "End turn")) EndTurn(); }

            // Combat log, tap to expand.
            if (_log.Count > 0)
            {
                int lines = _logExpanded ? Mathf.Min(_log.Count, 14) : Mathf.Min(_log.Count, 3);
                float lineH = 20 * _ui;
                var logRect = new Rect(pad, top.height + pad, Mathf.Min(w * 0.45f, 520 * _ui), lines * lineH + pad * 2);
                Panel(logRect);
                int start = _logExpanded ? 0 : Mathf.Max(0, _log.Count - lines);
                for (int i = 0; i < lines && start + i < _log.Count; i++)
                    GUI.Label(new Rect(logRect.x + pad, logRect.y + pad + i * lineH, logRect.width - pad * 2, lineH), _log[start + i], _small);
                if (GUI.Button(logRect, GUIContent.none, GUIStyle.none)) _logExpanded = !_logExpanded;
            }

            // Bottom bar: the selected or inspected formation, and order buttons.
            var bottom = new Rect(0, h - btnH * 2 - pad * 3, w, btnH * 2 + pad * 3);
            Panel(bottom);
            var shown = _selected ?? _inspected;
            string info = shown == null ? _message :
                shown.Name + " (" + TypeName(shown.Type) + ")   " + shown.Strength + " men   morale " + shown.Morale + "   " + shown.State +
                (_session.PendingOrder(shown.Id) != null ? "   order: " + Describe(_session.PendingOrder(shown.Id)) : "") +
                (_message.Length > 0 && shown == _selected ? "\n" + _message : "");
            if (_chargeMode) info = "Charge: tap the enemy to charge.";
            GUI.Label(new Rect(pad, bottom.y + pad, w - pad * 2, btnH), info, _label);

            if (_screen == Screen.Command && _selected != null)
            {
                float bw = Mathf.Min(btnH * 3f, (w - pad * 6) / 5f);
                float y = bottom.y + btnH + pad * 2;
                float x = pad;
                if (Button(new Rect(x, y, bw, btnH), "Hold")) Issue(Order.Hold(_selected.Id));
                x += bw + pad;
                if (_selected.Type != UnitType.Ranged && Button(new Rect(x, y, bw, btnH), _chargeMode ? "Charge..." : "Charge")) _chargeMode = !_chargeMode;
                x += bw + pad;
                if (Button(new Rect(x, y, bw, btnH), "Withdraw")) Issue(Order.Withdraw(_selected.Id));
                x += bw + pad;
                if (Button(new Rect(x, y, bw, btnH), "Rally")) Issue(Order.Rally(_selected.Id));
                x += bw + pad;
                if (Button(new Rect(x, y, bw, btnH), "Cancel")) Deselect();
            }
        }

        static string TypeName(UnitType t)
        {
            switch (t)
            {
                case UnitType.HeavyInfantry: return "heavy infantry";
                case UnitType.Cavalry: return "cavalry";
                case UnitType.Ranged: return "ranged";
                default: return "infantry";
            }
        }

        void DrawResult(float w, float h, float pad, float btnH)
        {
            var r = _result;
            var side = _def.Sides[r.PlayerSide];
            var panel = new Rect(w * 0.1f, h * 0.05f, w * 0.8f, h * 0.9f);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            GUILayout.Label(Scorer.VerdictText(r.Verdict), _title);
            GUILayout.Label((r.Winner == r.PlayerSide ? "Victory" : "Defeat") + " after " + r.TurnsPlayed + " turns.   Your score " +
                            r.Score.Total + " / 100   vs " + side.Commander + "'s " + r.Benchmark, _label);
            GUILayout.Space(pad);
            foreach (var c in r.Score.Categories)
                GUILayout.Label(c.Category + ":  " + (c.Tenths / 10f).ToString("0.0") + " of " + c.Weight, _label);
            GUILayout.Space(pad);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            GUILayout.Label("What actually happened", _label);
            GUILayout.Label(_def.HistorySummary, _small);
            GUILayout.EndScrollView();
            if (GUILayout.Button("Play again", _button, GUILayout.Height(btnH))) { _screen = Screen.SideSelect; _scroll = Vector2.zero; }
            GUILayout.EndArea();
        }
    }
}
