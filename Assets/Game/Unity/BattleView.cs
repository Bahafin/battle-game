using System;
using System.Collections;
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
    /// The battle view. Builds everything in code, so any scene works: the map, the tokens, tap and controller
    /// input, the turn replay and an on-screen UI. All rules come from BattleSession in the core; this class only
    /// shows state and turns taps into orders.
    /// </summary>
    public sealed partial class BattleView : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<BattleView>() == null) new GameObject("BattleView").AddComponent<BattleView>();
        }

        enum Mode { Title, BattleSelect, SideSelect, Deploy, Command, Replay, Result, Leaderboard, Account }
        enum MenuPage { Main, Settings, Credits }

        /// <summary>A formation's state as the replay has reached it. The session's real state is already the end of the turn.</summary>
        struct Snap
        {
            public Hex Pos;
            public int Facing, Strength, StartStrength;
            public FormationState State;
            public UnitType Type;
            public static Snap Of(Formation f) => new Snap { Pos = f.Position, Facing = f.Facing, Strength = f.Strength, StartStrength = f.StartStrength, State = f.State, Type = f.Type };
        }

        static readonly float[] Speeds = { 1f, 2f, 4f };

        Mode _mode = Mode.Title;
        MenuPage _page = MenuPage.Main;
        bool _confirmLeave;
        Rect _safe;
        BattleDefinition _def;
        List<CatalogEntry> _catalog = new List<CatalogEntry>();
        readonly Dictionary<string, BattleDefinition> _defs = new Dictionary<string, BattleDefinition>();
        Texture2D _mapTex;
        Vector2 _battleScroll;
        string _loadError;
        BattleSession _session;
        BattleResult _result;
        bool _cadet;

        Camera _cam;
        CameraRig _rig;
        MapFx _fx;
        Material _mat;
        Font _font;
        Transform _mapRoot, _unitRoot, _lineRoot;
        readonly Dictionary<Hex, Mesh> _tiles = new Dictionary<Hex, Mesh>();
        readonly Dictionary<Hex, Color> _tileColors = new Dictionary<Hex, Color>();
        readonly Dictionary<string, UnitToken> _tokens = new Dictionary<string, UnitToken>();
        readonly Dictionary<string, OrderArrow> _orderArrows = new Dictionary<string, OrderArrow>();
        readonly List<OrderArrow> _replayArrows = new List<OrderArrow>();
        readonly HashSet<Hex> _reachSet = new HashSet<Hex>();
        Quaternion _viewRotation = Quaternion.identity;

        Formation _selected;
        Formation _inspected;
        bool _chargeMode;

        // Order flow: preview, confirm, undo
        sealed class OrderPreview { public Order Order; public string Text; public Hex? GhostAt; public Hex Target; }
        OrderPreview _preview;
        OrderArrow _previewArrow;
        GameObject _ghost;
        Mesh _ghostMesh;
        readonly Stack<KeyValuePair<string, Order>> _undo = new Stack<KeyValuePair<string, Order>>();
        bool _confirmOrders, _warnNoOrders = true, _confirmEnd, _dontAskAgain;
        int _unorderedCursor;
        string _message = "";
        readonly List<string> _log = new List<string>();
        bool _logExpanded;

        // Turn summary and last-turn memory
        sealed class SummaryLine { public string Text; public Hex At; public bool HasAt; public int Score; public string Display; }
        sealed class TurnSummary
        {
            public int Turn;
            public int[] Lost = new int[2], Destroyed = new int[2], Fled = new int[2], Routed = new int[2];
            public int[] BrokenBefore = new int[2], BrokenAfter = new int[2];
            public readonly List<SummaryLine> Lines = new List<SummaryLine>();
            public string EnemyLine;
            public string Title, SideText0, SideText1, EnemyText, LedgerTextAll;
        }
        TurnSummary _summary;
        bool _summaryOpen;
        TurnReport _lastReport;
        Dictionary<string, Snap> _lastPre;
        int _lastTail, _lastTurnNum;
        readonly Dictionary<string, string> _lastTurnText = new Dictionary<string, string>();
        readonly List<OrderArrow> _ghosts = new List<OrderArrow>();
        bool _showGhosts = true;
        Vector2 _sumScroll;

        // Replay
        Coroutine _replay;
        bool _paused, _next, _skipBeat, _skipAll, _beatLive;
        int _speedIdx;
        string _banner = "";
        int[] _brokenBefore = new int[2];
        bool _moraleShown;
        Dictionary<string, Snap> _run;

        // Input
        Vector2 _pressPos, _lastPos;
        bool _pressing, _panning;
        float _lastPinch;
        Hex _cursor;
        bool _cursorVisible;
        readonly List<Rect> _uiRects = new List<Rect>();
        readonly List<Rect> _uiRectsNext = new List<Rect>();

        // UI scale: buttons are at least 44 points tall on phones.
        float _ui = 1f;
        GUIStyle _button, _label, _title, _box, _small, _banner2, _info, _btnSmall, _card;
        ViewBands _bands;
        Mode _layoutMode = (Mode)(-1);
        Camera _backdrop;
        Vector2 _scroll;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (RecordingOptions.Active)
            {
                Application.runInBackground = true; // keep rendering when the window is not focused
                UnityEngine.Random.InitState((int)(RecordingOptions.Seed ?? 1UL));
                StartCoroutine(RecordingOptions.Capture());
            }
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _mat = new Material(shader);
            try { _speedIdx = Mathf.Clamp(PlayerPrefs.GetInt("replaySpeed", 0), 0, Speeds.Length - 1); } catch (Exception) { _speedIdx = 0; }
            try
            {
                // Touch players confirm each order by default; mouse players give orders with one click and can undo.
                int c = PlayerPrefs.GetInt("confirmOrders", -1);
                _confirmOrders = c < 0 ? Touchscreen.current != null : c == 1;
                _warnNoOrders = PlayerPrefs.GetInt("warnNoOrders", 1) == 1;
            }
            catch (Exception) { }

            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            // The map camera draws only into the part of the screen no UI band uses (see ScreenLayout). A second camera
            // behind it paints the table colour everywhere else, so the bands and safe-area margins have a background.
            _cam.clearFlags = CameraClearFlags.Depth;
            _cam.depth = 0f;
            _backdrop = new GameObject("Backdrop camera").AddComponent<Camera>();
            _backdrop.clearFlags = CameraClearFlags.SolidColor;
            _backdrop.backgroundColor = ArtKit.Table;
            _backdrop.cullingMask = 0;
            _backdrop.depth = -10f;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 50f;
            _rig = new CameraRig(_cam);

            _mapRoot = new GameObject("Map").transform;
            _unitRoot = new GameObject("Units").transform;
            _lineRoot = new GameObject("Orders").transform;
            _fx = new MapFx(_mat, _font);
            _previewArrow = new OrderArrow(_lineRoot, _mat, "Order preview");
            _ghost = new GameObject("Order ghost");
            _ghostMesh = ArtKit.TexturedCircle(UnitToken.BodyRadius, new Color(1, 1, 1, 0.5f));
            MeshFactory.Create("Ghost disc", _ghost.transform, _ghostMesh, ArtKit.CounterMaterial(), Vector3.zero);
            _ghost.SetActive(false);

            LoadCatalog();
            if (_loadError == null) SelectBattle(RecordingOptions.Battle ?? _catalog[0].Id);
            if (_loadError == null) LoadSaveInfo();
            LoadTutorialPref();
            if (ShotOptions.Active && _loadError == null) StartCoroutine(ShotRoutine());
            if (PerfActive && _loadError == null) StartCoroutine(PerfRoutine());
            LoadAccessibilityPrefs();
        }

        /// <summary>Reads Resources/Battles/index.json (the battle list) and every battle in it. -battle in recording mode still picks one by id.</summary>
        void LoadCatalog()
        {
            var idx = Resources.Load<TextAsset>("Battles/index");
            // The unit-turn variants are not cards of their own: the battle-select screen lists the Classic entries and the briefing offers the mode (one card, two modes).
            try { _catalog = idx != null ? BattleCatalog.FromJson(idx.text, includeUnitTurn: true) : new List<CatalogEntry>(); }
            catch (BattleDataException e) { _loadError = e.Message; return; }
            _unitEntries = _catalog.FindAll(c => c.IsUnitTurn);
            _catalog.RemoveAll(c => c.IsUnitTurn);
            if (RecordingOptions.Battle != null && !_catalog.Exists(c => c.Id == RecordingOptions.Battle))
                _catalog.Add(new CatalogEntry { Id = RecordingOptions.Battle, Pack = "free" });
            if (_catalog.Count == 0) _catalog.Add(new CatalogEntry { Id = "cannae", Pack = "free" });

            var errorsAll = new List<string>();
            var toLoad = new List<CatalogEntry>(_catalog);
            toLoad.AddRange(_unitEntries);
            foreach (var entry in toLoad)
            {
                var text = Resources.Load<TextAsset>("Battles/" + entry.Id);
                if (text == null) { errorsAll.Add("Missing Resources/Battles/" + entry.Id + ".json"); _catalog.Remove(entry); continue; }
                try
                {
                    var def = BattleLoader.FromJson(text.text);
                    var errors = BattleValidator.Validate(def);
                    if (errors.Count > 0) { errorsAll.Add("Battle file errors in " + entry.Id + ":\n" + string.Join("\n", errors)); _catalog.Remove(entry); continue; }
                    _defs[entry.Id] = def;
                }
                catch (BattleDataException e) { errorsAll.Add(entry.Id + ": " + e.Message); _catalog.Remove(entry); }
            }
            foreach (var u in _unitEntries)
                if (u.BaseId != null && _defs.ContainsKey(u.Id) && _defs.ContainsKey(u.BaseId)) { _variantOf[u.BaseId] = u.Id; _baseOf[u.Id] = u.BaseId; }
            if (_catalog.Count == 0) _loadError = string.Join("\n", errorsAll);
            else if (errorsAll.Count > 0) Debug.LogWarning(string.Join("\n", errorsAll));
        }

        /// <summary>Makes a battle the current one and paints its map.</summary>
        bool SelectBattle(string id)
        {
            if (!_defs.TryGetValue(id, out var def)) return false;
            if (_def == def && _tiles.Count > 0) return true;
            _def = def;
            foreach (Transform child in _mapRoot) Destroy(child.gameObject);
            foreach (var m in _tiles.Values) Destroy(m);
            _tiles.Clear();
            _tileColors.Clear();
            _breachMarks.Clear(); // their objects were children of the map root, destroyed just above
            BuildMap();
            return true;
        }

        Coroutine _paintRoutine;
        int _paintId;
        bool _painting;

        IEnumerator PaintMap(BattleDefinition def, Vector3 min, Vector3 max, int id)
        {
            _painting = true;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Texture2D tex = null;
            Rect rect = default;
            yield return ArtKit.BuildMapTextureRoutine(def, min, max, (t, r) => { tex = t; rect = r; });
            if (id != _paintId || tex == null) { if (tex != null) Destroy(tex); yield break; }
            if (_mapTex != null) Destroy(_mapTex);
            _mapTex = tex;
            MeshFactory.Create("Painted map", _mapRoot, ArtKit.QuadMesh(rect, Color.white), ArtKit.TextureMaterial(tex), new Vector3(0, 0, 0.6f));
            _painting = false;
            Debug.Log("Map " + def.Id + " painted in " + sw.ElapsedMilliseconds + " ms (" + tex.width + "x" + tex.height + ")");
        }

        void BuildMap()
        {
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue), max = new Vector3(float.MinValue, float.MinValue);
            for (int row = 0; row < _def.Height; row++)
                for (int col = 0; col < _def.Width; col++)
                {
                    var h = Hex.FromOffset(col, row);
                    // Transparent overlay hexes: used only to tint reachable and selected hexes over the painted map.
                    var mesh = MeshFactory.Hexagon(HexLayout.Size * 0.97f, Color.clear);
                    MeshFactory.Create("Hex " + h, _mapRoot, mesh, _mat, HexLayout.ToWorld(h, 0.3f));
                    _tiles[h] = mesh;
                    _tileColors[h] = Color.clear;
                    var p = HexLayout.ToWorld(h);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            _cursor = Hex.FromOffset(_def.Width / 2, _def.Height / 2);
            _rig.Configure(min, max, Quaternion.identity);

            // The painted board: wooden table, painted parchment map, thin ink hex lines.
            var table = MeshFactory.Create("Table", _mapRoot, ArtKit.QuadMesh(Rect.MinMaxRect(-80f, -80f, 80f, 80f), Color.white, 26f), ArtKit.TableMaterial(), new Vector3(0, 0, 0.9f));
            MeshFactory.Create("Hex lines", _mapRoot, ArtKit.HexInkMesh(_def, 0.035f, new Color(ArtKit.Ink.r, ArtKit.Ink.g, ArtKit.Ink.b, 0.42f)), _mat, new Vector3(0, 0, 0.5f));
            // The painted map is made over several frames, so choosing a battle never freezes the game.
            if (_paintRoutine != null) StopCoroutine(_paintRoutine);
            _paintRoutine = StartCoroutine(PaintMap(_def, min, max, ++_paintId));
        }

        void StartBattle(int side, BattleSession resumed = null)
        {
            StopReplay();
            foreach (var t in _tokens.Values) Destroy(t.Root);
            _tokens.Clear(); _orderKey = -1;
            foreach (var l in _orderArrows.Values) l.Destroy();
            _orderArrows.Clear();
            ClearReplayArrows();
            ClearGhosts();
            _summary = null;
            _summaryOpen = false;
            _undo.Clear();
            ClearPreview();
            _lastTurnText.Clear();
            _fx.ClearAll();
            _log.Clear();
            _banner = "";
            _result = null;
            _newBest = false;
            _abilityOpen = _abilityTargeting = false;
            ClearReserveMarks(); ClearBreachMarks(); _badgeFrame = -100;
            _actor = null; _viewPos = _viewCur = -1; _chips = null; _chipKey = int.MinValue; _freezeQueue = false; _ringId = null; _roundPre = null; _seen = 0;

            if (resumed != null) { _session = resumed; side = resumed.PlayerSide; }
            else
            {
                ulong seed = ShotOptions.Active ? ShotOptions.Seed : RecordingOptions.Seed ?? (ulong)DateTime.UtcNow.Ticks;
                _session = BattleSession.Start(_def, side, _cadet ? Difficulty.Cadet : Difficulty.Normal, seed, _general, _general != null ? Generals : null);
            }

            // The player's side is always at the bottom of the screen.
            bool playerAtTop = _def.Sides[side].HomeEdge == "north";
            _viewRotation = playerAtTop ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
            _rig.SetRotation(_viewRotation);
            _fx.SetTextRotation(_viewRotation);

            foreach (var f in _session.State.Units)
                _tokens[f.Id] = new UnitToken(f, _unitRoot, _mat, _font, f.Side != side);
            SyncTokens(snap: true);

            var centroid = Vector3.zero;
            int n = 0;
            foreach (var f in _session.State.Units) { centroid += HexLayout.ToWorld(f.Position); n++; }
            _mode = Mode.Deploy;
            ApplyLayout();
            _rig.DefaultFrame(n > 0 ? centroid / n : Vector3.zero);

            _selected = null;
            _inspected = null;
            if (resumed != null && resumed.Phase == BattlePhase.Command)
            {
                _mode = Mode.Command;
                _message = S.F("msg.resumed", Mathf.Min(_session.State.Turn, _def.MaxTurns)) + (_session.TurnStartEvents.Count > 0 ? " " + string.Join(" ", _session.TurnStartEvents.ConvertAll(e => e.Text)) : "");
                _lastReport = null;
                if (UnitTurn) UtOnResume();
            }
            else
            {
                _message = S.T("view.deployment_tap_a_formation_then");
                _mode = Mode.Deploy;
            }
            RefreshHighlights();
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (_def == null) return;
            if (RecordingOptions.Active) AutoDrive();
            UpdateTutorial();
            UpdateReviewPrompt();
            // The menus are still pictures, so they run at 30 frames a second: half the interface garbage and half the battery. Battle screens stay at 60.
            if (!PerfActive && !RecordingOptions.Active && !ShotOptions.Active)
            {
                int wantFps = _mode == Mode.Deploy || _mode == Mode.Command || _mode == Mode.Replay ? 60 : 30;
                if (Application.targetFrameRate != wantFps) Application.targetFrameRate = wantFps;
            }
            ApplyLayout();
            _rig.Tick(Time.deltaTime);
            _fx.Tick(Frozen ? 0f : Time.deltaTime * Speeds[_speedIdx]);
            TickActingPulse();
            UtTickRing();
            if (_manualOpen || _pickerOpen || _abilityOpen || _shopOpen) return;
            HandleCameraKeys();
            HandleOrderKeys();
            if (_mode == Mode.Replay)
            {
                HandlePointer(allowTap: false);
                HandleReplayKeys();
                return;
            }
            if (_mode == Mode.Deploy || _mode == Mode.Command)
            {
                HandlePointer(allowTap: true);
                HandleGamepad();
            }
        }

        /// <summary>Video recording only (see RecordingOptions): the game plays itself from the title to the result.</summary>
        void AutoDrive()
        {
            switch (_mode)
            {
                case Mode.Title:
                case Mode.SideSelect: StartBattle(RecordingOptions.Side); break;
                case Mode.Deploy: BeginCommand(); break;
                case Mode.Command: if (UnitTurn) { UtAutoRest(); break; } _session.AutoOrderPlayer(); EndTurn(); break;
                case Mode.Result: RecordingOptions.Finished = true; break;
            }
        }

        // ------------------------------------------------------------------ input

        /// <summary>
        /// Splits the screen into HUD bands and gives the map camera only what is left, every frame, so rotation, safe-area
        /// changes and panels opening or closing are all handled in one place. In battle modes no hex lies under a band.
        /// </summary>
        void ApplyLayout()
        {
            float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
            var sa = SafeAreaPixels();
            var safe = ScreenLayout.SafeAreaTopLeft(sw, sh, sa.x, sa.y, sa.width, sa.height);
            bool battle = (_mode == Mode.Deploy || _mode == Mode.Command || _mode == Mode.Replay) && !RecordingOptions.Active;
            float ui = CameraRig.PixelsPerPoint, pad = 8 * ui, btnH = 44 * ui;
            if (battle)
            {
                float rightW = btnH + pad * 2;
                if (_summaryOpen && _mode == Mode.Command) rightW += Mathf.Min(safe.W * 0.38f, 440 * ui);
                float bandH = (btnH + pad * 2) * (1f + (_textScale - 1f) * 0.9f); // taller bands keep larger text from clipping
                // A selected formation gets a second row: its information on top, its order buttons below, each the full width.
                bool unitBar = _mode == Mode.Command && _selected != null && _preview == null;
                _topRowH = bandH;
                _stripH = Mathf.Round(btnH * 0.82f);
                _bands = ScreenLayout.Split(safe, bandH + _stripH, bandH + (unitBar ? btnH + pad : 0f) + (CoachTip() != null ? CoachHeight : 0f), rightW);
                _rig.SetViewport(ScreenLayout.ToCameraRect(_bands.Map, sw, sh));
            }
            else
            {
                _bands = ScreenLayout.Split(safe, 0, 0, 0);
                _rig.SetViewport(new NormRect(0, 0, 1, 1));
                if (_layoutMode != _mode) _rig.FitAll();
            }
            _layoutMode = _mode;
            // Menu screens show only the painted backdrop: switch the map camera off so no hex, unit or table peeks out beneath it.
            _cam.enabled = RecordingOptions.Active || !IsMenuMode(_mode);
        }

        static bool _insetsParsed, _hasDebugInsets;
        static Vector4 _debugInsets;

        /// <summary>
        /// Screen.safeArea in pixels (origin bottom-left). Test hook: the launch argument -safe-insets=L,T,R,B (pixels) fakes
        /// insets on a desktop window, e.g. -safe-insets=59,0,59,21 with a 932x430 window mimics an iPhone 14 Pro Max in landscape.
        /// </summary>
        static Rect SafeAreaPixels()
        {
            if (!_insetsParsed)
            {
                _insetsParsed = true;
                foreach (var arg in Environment.GetCommandLineArgs())
                {
                    if (!arg.StartsWith("-safe-insets=")) continue;
                    var parts = arg.Substring("-safe-insets=".Length).Split(',');
                    if (parts.Length == 4 && float.TryParse(parts[0], out var l) && float.TryParse(parts[1], out var t) && float.TryParse(parts[2], out var r) && float.TryParse(parts[3], out var b))
                    {
                        _debugInsets = new Vector4(l, t, r, b);
                        _hasDebugInsets = true;
                    }
                }
            }
            if (_hasDebugInsets)
                return new Rect(_debugInsets.x, _debugInsets.w, UnityEngine.Screen.width - _debugInsets.x - _debugInsets.z, UnityEngine.Screen.height - _debugInsets.y - _debugInsets.w);
            return UnityEngine.Screen.safeArea;
        }

        bool InMap(Vector2 screenPos) => _rig.ViewPixels.Contains(screenPos);

        void HandleCameraKeys()
        {
            var k = Keyboard.current;
            if (k == null || _mode == Mode.SideSelect || _mode == Mode.Result) return;
            float dt = Time.deltaTime;
            Vector2 pan = Vector2.zero;
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) pan.x += 1;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) pan.x -= 1;
            if (k.upArrowKey.isPressed || k.wKey.isPressed) pan.y -= 1;
            if (k.downArrowKey.isPressed || k.sKey.isPressed) pan.y += 1;
            if (pan != Vector2.zero) _rig.Pan(pan * 700f * dt);
            if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) _rig.ZoomStep(0.8f);
            if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) _rig.ZoomStep(1.25f);
            if (k.fKey.wasPressedThisFrame) _rig.FitAll();
        }

        void HandleOrderKeys()
        {
            var k = Keyboard.current;
            if (k == null || _mode != Mode.Command) return;
            if (k.enterKey.wasPressedThisFrame && _preview != null) ConfirmPreview();
            else if (k.escapeKey.wasPressedThisFrame) { if (_preview != null) { ClearPreview(); RefreshHighlights(); } else if (_selected != null) Deselect(); }
            if (k.zKey.wasPressedThisFrame && k.ctrlKey.isPressed) Undo();
        }

        void HandleReplayKeys()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.spaceKey.wasPressedThisFrame) _paused = !_paused;
                if (k.nKey.wasPressedThisFrame) ReplayNext();
                if (k.enterKey.wasPressedThisFrame) _skipAll = true;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                if (g.buttonSouth.wasPressedThisFrame) _paused = !_paused;
                if (g.buttonEast.wasPressedThisFrame) ReplayNext();
                if (g.startButton.wasPressedThisFrame) _skipAll = true;
            }
        }

        void HandlePointer(bool allowTap)
        {
            // Two fingers: pinch to zoom.
            var ts = Touchscreen.current;
            if (ts != null)
            {
                int count = 0;
                Vector2 a = default, b = default;
                foreach (var t in ts.touches)
                {
                    if (!t.isInProgress) continue;
                    if (count == 0) a = t.position.ReadValue(); else if (count == 1) b = t.position.ReadValue();
                    count++;
                }
                if (count >= 2)
                {
                    float d = (a - b).magnitude;
                    if (_lastPinch > 1f && d > 1f) _rig.Zoom(_lastPinch / d, (a + b) / 2f);
                    _lastPinch = d;
                    _pressing = false;
                    _panning = false;
                    return;
                }
                _lastPinch = 0f;
            }

            var p = Pointer.current;
            if (p == null) return;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !OverUi(mouse.position.ReadValue()) && InMap(mouse.position.ReadValue()))
                    _rig.Zoom(scroll > 0 ? 0.87f : 1.15f, mouse.position.ReadValue());
            }

            var pos = p.position.ReadValue();
            if (p.press.wasPressedThisFrame)
            {
                _pressPos = _lastPos = pos;
                _pressing = !OverUi(pos) && InMap(pos);
                _panning = false;
            }
            if (_pressing && p.press.isPressed)
            {
                // A drag longer than 12 points pans the map; anything shorter is still a tap.
                if (!_panning && (pos - _pressPos).magnitude > 12f * _ui) _panning = true;
                if (_panning) _rig.Pan(pos - _lastPos);
                _lastPos = pos;
            }
            if (p.press.wasReleasedThisFrame && _pressing)
            {
                _pressing = false;
                if (!_panning && allowTap && !OverUi(pos))
                {
                    _cursorVisible = false;
                    TapScreen(pos);
                }
                _panning = false;
            }
        }

        /// <summary>Turns a tap into a hex. A tap that misses every unit selects the nearest friendly token within 26 points.</summary>
        void TapScreen(Vector2 pos)
        {
            var world = _cam.ScreenToWorldPoint(new Vector3(pos.x, pos.y, 10f));
            var hex = HexLayout.FromWorld(world);
            var state = _session.State;
            if (state.Map.Contains(hex) && state.UnitAt(hex) == null && !_reachSet.Contains(hex))
            {
                Formation best = null;
                float bestD = 26f * _ui;
                foreach (var u in state.Units)
                {
                    if (!u.OnField || u.Side != _session.PlayerSide) continue;
                    float d = _rig.ScreenDistance(HexLayout.ToWorld(u.Position), pos);
                    if (d < bestD) { bestD = d; best = u; }
                }
                if (best != null) hex = best.Position;
            }
            OnTap(hex);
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
                _rig.Focus(HexLayout.ToWorld(_cursor));
                RefreshHighlights();
            }
            if (g.buttonSouth.wasPressedThisFrame) { _cursorVisible = true; OnTap(_cursor); }
            if (g.buttonEast.wasPressedThisFrame) { Deselect(); }
            if (_selected != null && _mode == Mode.Command)
            {
                if (g.buttonNorth.wasPressedThisFrame) { if (UnitTurn) TryOrder(Order.Hold(_selected.Id)); else Issue(Order.Hold(_selected.Id)); } // unit-turn: previewed first, it happens at once
                if (g.buttonWest.wasPressedThisFrame) { _chargeMode = !_chargeMode; }
            }
            if (g.startButton.wasPressedThisFrame)
            {
                if (_mode == Mode.Deploy) BeginCommand();
                else if (_mode == Mode.Command) TryEndTurn();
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
            if (_abilityTargeting && TapAbilityTarget(h)) return;
            if (_pick != null)
            {
                if (TapAttackHex(h)) return;
                if (unit == null || unit.Id != _pick.TargetId) ClearPick();
            }

            if (_mode == Mode.Deploy)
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
            if (UnitTurn)
            {
                // One formation acts at a time: a friendly formation is never selected; with nobody to act the map is only for looking.
                if (_actor == null) return;
                if (unit != null && unit.Side == player) { UtTapFriend(unit); return; }
            }
            // A friend that has been ordered away leaves its hex free, so the selected formation may be sent there.
            if (unit != null && unit.Side == player && _selected != null && unit != _selected && _selected.OnField
                && PlannedVacated(_selected).Contains(h)
                && Pathfinder.Reachable(state, _selected, treatAsEmpty: PlannedVacated(_selected)).Exists(r => r.Hex == h))
            {
                TryOrder(Order.Move(_selected.Id, h));
                return;
            }
            if (unit != null && unit.Side == player)
            {
                if (_selected == unit) Deselect(); else Select(unit);
                return;
            }
            if (_selected != null)
            {
                if (unit != null && TryStartAttackPick(_selected, unit)) return; // more than one hex to attack from: let the player choose
                ClearPick();
                TryOrder(unit != null ? (_chargeMode ? Order.Charge(_selected.Id, unit.Id) : Order.Attack(_selected.Id, unit.Id)) : Order.Move(_selected.Id, h));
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
            ClearPick();
            ClearPreview();
            _selected = f;
            GameAudio.Play(SoundCue.SelectUnit);
            _inspected = null;
            _chargeMode = false;
            _message = "";
            _rig.Focus(HexLayout.ToWorld(f.Position), 0.25f);
            RefreshHighlights();
        }

        void Deselect(bool keepMessage = false)
        {
            ClearPick();
            ClearPreview();
            _selected = null;
            _chargeMode = false;
            if (!keepMessage) _message = "";
            if (_actor != null && _mode == Mode.Command && UnitTurn) _selected = _actor; // unit-turn: the formation to act stays selected
            RefreshHighlights();
        }

        void Issue(Order order)
        {
            if (UnitTurn) { UtIssue(order); return; }
            var prev = _session.PendingOrder(order.UnitId);
            if (_session.TryIssueOrder(order, out var err))
            {
                GameAudio.Play(SoundCue.OrderGiven);
                _undo.Push(new KeyValuePair<string, Order>(order.UnitId, prev));
                _message = _session.State.Find(order.UnitId).Name + ": " + Describe(order);
                UpdateOrderLine(order.UnitId);
                Deselect(keepMessage: true);
                RefreshOrderBadges();
            }
            else _message = err;
        }

        static bool SameOrder(Order a, Order b) =>
            a.Type == b.Type && a.Stance == b.Stance && a.UnitId == b.UnitId && a.TargetId == b.TargetId && a.AttackHex == b.AttackHex && (a.Type != OrderType.Move || a.Destination == b.Destination);

        /// <summary>
        /// A tap on a destination or an enemy. With "confirm orders" on it only previews (ghost, arrow, words); a second tap
        /// on the same spot, or the Confirm button, gives the order. With it off, it gives the order straight away (and Undo is there).
        /// </summary>
        void TryOrder(Order o)
        {
            if (_selected != null && _selected.State == FormationState.Routing && o.Type != OrderType.Rally)
            {
                _message = _selected.Name + ": " + S.T(OrderAdvice.ReasonKey(true, _session.State.AdjacentEnemies(_selected).Count > 0));
                return;
            }
            if (!_confirmOrders && !UnitTurn) { Issue(o); return; } // unit-turn: an order happens at once, so it is always previewed first
            if (_preview != null && SameOrder(_preview.Order, o)) { ConfirmPreview(); return; }
            ClearPreview();
            _preview = BuildPreview(o);
            ShowPreview();
            RefreshHighlights();
        }

        OrderPreview BuildPreview(Order o)
        {
            var state = _session.State;
            var u = state.Find(o.UnitId);
            var p = new OrderPreview { Order = o };
            if (o.Type == OrderType.Move)
            {
                bool reach = _reachSet.Contains(o.Destination);
                p.Target = o.Destination;
                p.GhostAt = reach ? o.Destination : (Hex?)null;
                p.Text = (reach ? S.F("preview.move", u.Name) : S.F("preview.move_far", u.Name));
                return p;
            }
            if (o.TargetId == null) { p.Target = u.Position; p.Text = UtPreviewText(o, u); return p; } // hold, wait, defend, withdraw, rally (unit-turn)
            var t = state.Find(o.TargetId);
            p.Target = t.Position;
            bool charge = o.Type == OrderType.Charge;
            var reachable = Pathfinder.Reachable(state, u, treatAsEmpty: PlannedVacated(u));
            if (Tactics.BestAttackHex(state, u, t, reachable, out var from))
            {
                if (o.AttackHex.HasValue) from = o.AttackHex.Value; // the player chose the hex
                var pos = Combat.PositionOf(t, from);
                string where = pos == AttackPosition.Rear ? S.T("preview.from_behind") : pos == AttackPosition.Flank ? S.T("preview.in_the_flank") : S.T("preview.from_the_front");
                p.Text = charge ? S.F("preview.charge", t.Name, where, u.Strength.ToString("N0"), t.Strength.ToString("N0"))
                                : S.F("preview.attack", t.Name, where, u.Strength.ToString("N0"), t.Strength.ToString("N0"));
                if (from != u.Position) p.GhostAt = from;
            }
            else p.Text = S.F("preview.unreachable", t.Name, u.Name);
            return p;
        }

        void ShowPreview()
        {
            if (_preview == null) return;
            var u = _session.State.Find(_preview.Order.UnitId);
            var o = _preview.Order;
            Color c = o.Type == OrderType.Move ? new Color(1f, 1f, 1f, 0.85f) : o.Type == OrderType.Charge ? new Color(1f, 0.55f, 0.15f, 0.9f) : new Color(1f, 0.3f, 0.25f, 0.9f);
            if (UnitTurn && !_rig.IsInView(HexLayout.ToWorld(_preview.Target), 0.06f)) _rig.CenterOn((HexLayout.ToWorld(u.Position) + HexLayout.ToWorld(_preview.Target)) / 2f); // show both ends of the order
            if (o.TargetId == null && o.Type != OrderType.Move) _previewArrow.Hide();
            else _previewArrow.Show(HexLayout.ToWorld(u.Position, -0.35f), HexLayout.ToWorld(_preview.Target, -0.35f), c, 0.16f, -0.35f);
            if (_preview.GhostAt.HasValue)
            {
                var sc = UnitToken.SideColors[u.Side];
                MeshFactory.SetColor(_ghostMesh, new Color(sc.r, sc.g, sc.b, 0.55f));
                _ghost.transform.position = HexLayout.ToWorld(_preview.GhostAt.Value, -0.2f);
                _ghost.SetActive(true);
            }
            else _ghost.SetActive(false);
        }

        void ClearPreview()
        {
            _preview = null;
            if (_previewArrow != null) _previewArrow.Hide();
            if (_ghost != null) _ghost.SetActive(false);
        }

        void ConfirmPreview()
        {
            if (_preview == null) return;
            var o = _preview.Order;
            ClearPreview();
            Issue(o);
        }

        void Undo()
        {
            if (UnitTurn) { if (_mode == Mode.Command && _preview != null) { ClearPreview(); RefreshHighlights(); } return; } // unit-turn: undo is only the preview, before Confirm
            if (_undo.Count == 0 || _mode != Mode.Command) return;
            var e = _undo.Pop();
            ClearPreview();
            GameAudio.Play(SoundCue.OrderCleared);
            if (e.Value == null) _session.ClearOrder(e.Key); else _session.TryIssueOrder(e.Value, out _);
            UpdateOrderLine(e.Key);
            RefreshOrderBadges();
            RefreshHighlights();
            _message = S.F("msg.undid", _session.State.Find(e.Key).Name);
        }

        /// <summary>Shows or hides the pending-order badge on each of the player's tokens.</summary>
        void RefreshOrderBadges()
        {
            foreach (var f in _session.State.Units)
            {
                if (!_tokens.TryGetValue(f.Id, out var t)) continue;
                OrderType? type = null;
                if (_mode == Mode.Command && f.Side == _session.PlayerSide && f.OnField)
                {
                    var o = _session.PendingOrder(f.Id);
                    if (o != null) type = o.Type;
                }
                t.SetOrderBadge(type);
            }
        }

        int UnorderedCount()
        {
            int n = 0;
            foreach (var u in _session.State.Units)
                if (u.Side == _session.PlayerSide && u.OnField && _session.PendingOrder(u.Id) == null) n++;
            return n;
        }

        void SelectNextUnordered()
        {
            var units = _session.State.Units;
            for (int k = 1; k <= units.Count; k++)
            {
                var u = units[(_unorderedCursor + k) % units.Count];
                if (u.Side != _session.PlayerSide || !u.OnField || _session.PendingOrder(u.Id) != null) continue;
                _unorderedCursor = units.IndexOf(u);
                Select(u);
                return;
            }
        }

        void TryEndTurn()
        {
            if (_mode != Mode.Command) return;
            if (UnitTurn) { UtMainAction(); return; }
            if (UnorderedCount() > 0 && _warnNoOrders) { _confirmEnd = true; _dontAskAgain = false; return; }
            EndTurn();
        }

        void ClearSelectedOrder()
        {
            if (_selected == null) return;
            string id = _selected.Id;
            var prevOrder = _session.PendingOrder(id);
            if (_session.ClearOrder(id)) { _undo.Push(new KeyValuePair<string, Order>(id, prevOrder)); RefreshOrderBadges(); UpdateOrderLine(id); _message = S.F("msg.order_cleared", _selected.Name); }
            else _message = S.T("view.no_order_to_clear");
            RefreshHighlights();
        }

        /// <summary>The player-facing name of a formation's state.</summary>
        static string StateName(FormationState s)
        {
            switch (s)
            {
                case FormationState.Ready: return S.T("state.ready");
                case FormationState.Shaken: return S.T("state.shaken");
                case FormationState.Routing: return S.T("state.routing");
                case FormationState.Destroyed: return S.T("state.destroyed");
                case FormationState.Fled: return S.T("state.fled");
                case FormationState.Reserve: return S.T("state.reserve");
                default: return s.ToString();
            }
        }

        string Describe(Order o)
        {
            switch (o.Type)
            {
                case OrderType.Attack: return S.F("order.attack", _session.State.Find(o.TargetId).Name);
                case OrderType.Charge: return S.F("order.charge", _session.State.Find(o.TargetId).Name);
                case OrderType.Move: return S.T("order.move");
                case OrderType.Hold: return o.Stance == OrderStance.Wait ? S.T("ut.order_wait") : o.Stance == OrderStance.Defend ? S.T("ut.order_defend") : S.T("order.hold");
                case OrderType.Withdraw: return S.T("order.withdraw");
                case OrderType.Rally: return S.T("order.rally");
                default: return o.Type.ToString().ToLowerInvariant();
            }
        }

        void BeginCommand()
        {
            _session.BeginBattle();
            SaveGame();
            foreach (var e in _session.TurnStartEvents) _log.Add(e.Text);
            _mode = Mode.Command;
            _undo.Clear();
            _message = _session.TurnStartEvents.Count > 0 ? string.Join(" ", _session.TurnStartEvents.ConvertAll(e => e.Text)) : "";
            Deselect(keepMessage: true);
            SyncTokens(snap: true);
            if (UnitTurn) UtEnterRoundReady();
        }

        // ------------------------------------------------------------------ turn replay

        bool Frozen => _paused && !_beatLive;
        float Speed => Speeds[_speedIdx];

        void EndTurn()
        {
            var state = _session.State;
            int turn = state.Turn;

            // EndTurn changes the session's state in place, so the replay starts from a copy taken now.
            var pre = new Dictionary<string, Snap>();
            foreach (var f in state.Units) pre[f.Id] = Snap.Of(f);
            _brokenBefore[0] = state.BrokenPermille(0);
            _brokenBefore[1] = state.BrokenPermille(1);

            var report = _session.EndTurn();
            if (_session.Phase == BattlePhase.Ended) DeleteSave(); else SaveGame();
            // Events after the resolution belong to the next turn's start (scripted events, morale effects).
            int tail = _session.Phase == BattlePhase.Ended ? 0 : _session.TurnStartEvents.Count;

            _log.Clear();
            _log.Add(S.F("log.turn", turn));
            foreach (var e in report.Events)
                if (e.Kind != BattleEventKind.Moved) _log.Add(e.Text);

            foreach (var l in _orderArrows.Values) l.Hide();
            Deselect();
            _inspected = null;
            _message = "";

            _lastReport = report; _lastPre = pre; _lastTail = tail; _lastTurnNum = turn;
            _summaryOpen = false;
            _undo.Clear();
            ClearGhosts();
            _mode = Mode.Replay;
            RefreshOrderBadges();
            StopReplay();
            _replay = StartCoroutine(PlayTurn(report, pre, tail, turn, again: false));
        }

        void StopReplay()
        {
            if (_replay != null) StopCoroutine(_replay);
            _replay = null;
            ClearActing();
            _orderKey = -1;
            _pendingBreach = null; _breachBusy = false; // SyncBreaches draws any breach the replay did not get to
            _paused = _next = _skipBeat = _skipAll = _beatLive = false;
        }

        void ReplayNext() { _next = true; _skipBeat = true; }
        void ReplayPause() { _paused = !_paused; }
        void ReplaySkip() { _skipAll = true; _paused = false; }
        void ReplaySpeed()
        {
            _speedIdx = (_speedIdx + 1) % Speeds.Length;
            try { PlayerPrefs.SetInt("replaySpeed", _speedIdx); } catch (Exception) { }
        }

        IEnumerator Tween(float seconds, Action<float> apply)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (_skipAll || _skipBeat) break;
                if (!Frozen) t += Time.deltaTime * Speed;
                apply(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            apply(1f);
        }

        IEnumerator BeatStart()
        {
            while (_paused && !_next && !_skipAll) yield return null;
            _next = false;
            _skipBeat = false;
            _beatLive = _paused;
        }

        void BeatEnd()
        {
            _next = false;
            _skipBeat = false;
            _beatLive = false;
        }

        void ApplySnap(string id, Snap s)
        {
            var t = _tokens[id];
            bool onField = s.State != FormationState.Destroyed && s.State != FormationState.Fled && s.State != FormationState.Reserve;
            t.Root.SetActive(onField);
            t.SetBodyOffset(Vector3.zero);
            t.SetBodyScale(1f);
            t.Position = HexLayout.ToWorld(s.Pos);
            t.SetFacing(s.Facing);
            t.ShowState(s.State);
            t.ShowStrength(s.Strength, s.StartStrength);
            t.SetUiRotation(_viewRotation);
            t.SetRing(Color.clear);
        }

        Vector3 Up(float amount) => _viewRotation * new Vector3(0, amount, 0);

        string OrderSummary(int side)
        {
            int move = 0, attack = 0, charge = 0, hold = 0, withdraw = 0, rally = 0;
            foreach (var o in _lastOrders)
            {
                if (_session.State.Find(o.UnitId)?.Side != side) continue;
                switch (o.Type)
                {
                    case OrderType.Move: move++; break;
                    case OrderType.Attack: attack++; break;
                    case OrderType.Charge: charge++; break;
                    case OrderType.Withdraw: withdraw++; break;
                    case OrderType.Rally: rally++; break;
                    default: hold++; break;
                }
            }
            var parts = new List<string>();
            if (attack > 0) parts.Add(S.F("orders.attack", attack));
            if (charge > 0) parts.Add(S.F("orders.charge", charge));
            if (move > 0) parts.Add(S.F("orders.advance", move));
            if (withdraw > 0) parts.Add(S.F("orders.withdraw", withdraw));
            if (rally > 0) parts.Add(S.F("orders.rally", rally));
            if (hold > 0) parts.Add(S.F("orders.hold", hold));
            return parts.Count == 0 ? S.T("orders.none") : string.Join(", ", parts);
        }

        List<Order> _lastOrders = new List<Order>();

        void ClearReplayArrows()
        {
            foreach (var a in _replayArrows) a.Destroy();
            _replayArrows.Clear();
        }

        IEnumerator PlayTurn(TurnReport report, Dictionary<string, Snap> pre, int tail, int turn, bool again)
        {
            var state = _session.State;
            _run = new Dictionary<string, Snap>(pre);
            var viewBefore = _rig.SaveView();
            _lastOrders = report.Orders;
            _moraleShown = false;
            foreach (var kv in pre) ApplySnap(kv.Key, kv.Value);
            _fx.ClearFloaters();
            ClearPick();
            ClearActing();

            // Beat 1: everyone's orders at once, with the whole field in view.
            yield return BeatStart();
            _rig.FitAll();
            int player = _session.PlayerSide;
            _banner = S.F("banner.orders", turn, _def.Sides[1 - player].Name, OrderSummary(1 - player), OrderSummary(player));
            ClearReplayArrows();
            foreach (var o in report.Orders)
            {
                if (!pre.TryGetValue(o.UnitId, out var fromSnap)) continue;
                var unit = state.Find(o.UnitId);
                Hex? to = null;
                float width = 0.1f;
                if (o.Type == OrderType.Move && o.Destination != fromSnap.Pos) to = o.Destination;
                else if ((o.Type == OrderType.Attack || o.Type == OrderType.Charge) && o.TargetId != null && pre.TryGetValue(o.TargetId, out var tgt))
                {
                    to = tgt.Pos;
                    width = o.Type == OrderType.Charge ? 0.2f : 0.15f;
                }
                if (to == null) continue;
                bool mine = unit.Side == player;
                Color c = UnitToken.SideColors[unit.Side];
                if (!mine) c = Color.Lerp(c, Color.white, 0.15f);
                var arrow = new OrderArrow(_lineRoot, _mat, "Replay " + o.UnitId);
                arrow.Show(HexLayout.ToWorld(fromSnap.Pos, -0.3f), HexLayout.ToWorld(to.Value, -0.3f), c, width);
                _replayArrows.Add(arrow);
            }
            yield return Tween(2.2f, _ => { });
            ClearReplayArrows();
            // Back to the player's zoom for the action: on a phone the whole-field view made the hexes too small to follow.
            _rig.ZoomTo(viewBefore.size);
            BeatEnd();

            int mainCount = report.Events.Count - tail;
            for (int i = 0; i < report.Events.Count; i++)
            {
                if (i == mainCount && tail > 0)
                {
                    yield return BeatStart();
                    _banner = S.F("banner.turn_begins", turn + 1);
                    yield return Tween(0.8f, _ => { });
                    BeatEnd();
                }
                var ev = report.Events[i];
                yield return BeatStart();
                NoteActing(ev);
                yield return HandleEvent(ev, turn);
                BeatEnd();
                // The log has "opens a breach" just before the shot that did it: the rubble appears once that shot has played.
                if (_pendingBreach != null && ev.Kind == BattleEventKind.Attacked)
                {
                    var b = _pendingBreach; _pendingBreach = null;
                    yield return BeatStart();
                    yield return OpenBreach(b);
                    BeatEnd();
                }
            }
            if (_pendingBreach != null) { var b = _pendingBreach; _pendingBreach = null; yield return BeatStart(); yield return OpenBreach(b); BeatEnd(); }

            _rig.RestoreView(viewBefore);
            FinishReplay(again);
        }

        IEnumerator HandleEvent(BattleEvent ev, int turn)
        {
            UnitToken tok = ev.UnitId != null && _tokens.TryGetValue(ev.UnitId, out var t0) ? t0 : null;
            var unit = ev.UnitId != null ? _session.State.Find(ev.UnitId) : null;
            if (ev.Text != null) _banner = ev.Text;
            if (ev.Kind == BattleEventKind.Message && tok != null && _run.TryGetValue(ev.UnitId, out var arriving) && arriving.State == FormationState.Reserve)
            {
                // A reinforcement enters: show it where it arrives.
                arriving.State = FormationState.Ready; arriving.Pos = ev.From;
                _run[ev.UnitId] = arriving;
                ApplySnap(ev.UnitId, arriving);
                _rig.Focus(HexLayout.ToWorld(ev.From));
                yield return Tween(0.6f, _ => { });
                yield break;
            }

            if (IsNewBreachEvent(ev))
            {
                // A gun opens a breach: the hex is repainted (with a dust puff) after the shot that did it, which is the next event.
                _pendingBreach = ev;
                yield return Tween(0.3f, _ => { });
                yield break;
            }

            switch (ev.Kind)
            {
                case BattleEventKind.Moved:
                {
                    if (tok == null) yield break;
                    var run = _run[ev.UnitId];
                    if (run.State == FormationState.Routing) yield return MoraleBanner();
                    var a = tok.Position;
                    var b = HexLayout.ToWorld(ev.To, -0.1f);
                    tok.FaceTowards(b - a);
                    _rig.Focus(b);
                    GameAudio.Play(SoundCue.Move);
                    float dur = Mathf.Clamp(0.28f * ev.From.DistanceTo(ev.To), 0.3f, 0.9f);
                    bool horse = !_reduceMotion && _session.State.Find(ev.UnitId) is Formation mover && mover.Profile.Mounted;
                    float nextDust = 0f;
                    yield return Tween(dur, p =>
                    {
                        tok.Position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, p));
                        if (horse && p >= nextDust) { nextDust = p + 0.35f; var d = b - a; d.z = 0; if (d.sqrMagnitude > 0.0001f) _fx.Dust(tok.Position, d.normalized); }
                    });
                    run.Pos = ev.To;
                    _run[ev.UnitId] = run;
                    yield return Tween(0.12f, _ => { });
                    break;
                }
                case BattleEventKind.Attacked:
                {
                    if (tok == null || !_tokens.TryGetValue(ev.OtherId, out var def)) yield break;
                    var a = tok.Position;
                    var d = def.Position;
                    var dir = d - a; dir.z = 0;
                    dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                    tok.FaceTowards(dir);
                    _rig.Focus((a + d) / 2f);
                    bool hit = false;
                    float reach = _reduceMotion ? 0f : ev.Charge ? 1.15f : ev.Ranged ? 0.25f : 0.8f;
                    if (ev.Ranged && !_reduceMotion)
                    {
                        var shooter = _session.State.Find(ev.UnitId);
                        if (shooter != null && (shooter.Profile.Firearm || shooter.Profile.Guns)) _fx.Smoke(a, dir, shooter.Profile.Guns);
                    }
                    yield return Tween(ev.Charge ? 0.3f : 0.4f, p =>
                    {
                        tok.SetBodyOffset(dir * reach * Mathf.Sin(Mathf.PI * p));
                        if (p >= 0.5f && !hit)
                        {
                            hit = true;
                            ApplyAttackImpact(ev, tok, def, d, a);
                        }
                        if (hit && p < 1f) def.SetBodyOffset(UnityEngine.Random.insideUnitCircle * (_reduceMotion ? 0f : 0.1f));
                        else if (p >= 1f) { def.SetBodyOffset(Vector3.zero); def.SetRing(Color.clear); }
                    });
                    tok.SetBodyOffset(Vector3.zero);
                    yield return Tween(0.55f, _ => { });
                    break;
                }
                case BattleEventKind.Shaken:
                case BattleEventKind.Routed:
                case BattleEventKind.Rallied:
                {
                    if (tok == null) yield break;
                    var run = _run[ev.UnitId];
                    run.State = ev.Kind == BattleEventKind.Shaken ? FormationState.Shaken :
                                ev.Kind == BattleEventKind.Routed ? FormationState.Routing : FormationState.Ready;
                    _run[ev.UnitId] = run;
                    tok.ShowState(run.State);
                    GameAudio.Play(ev.Kind == BattleEventKind.Shaken ? SoundCue.Shaken : ev.Kind == BattleEventKind.Routed ? SoundCue.Rout : SoundCue.Rally);
                    _rig.Focus(tok.Position);
                    string word = ev.Kind == BattleEventKind.Shaken ? S.T("pop.shaken") : ev.Kind == BattleEventKind.Routed ? S.T("pop.routed") : S.T("pop.rallied");
                    var col = ev.Kind == BattleEventKind.Rallied ? new Color(0.45f, 0.95f, 0.5f) : ev.Kind == BattleEventKind.Routed ? Color.white : new Color(1f, 0.85f, 0.25f);
                    Pop(tok.Position + Up(1.0f), word, col, 0.1f);
                    yield return Wobble(tok, ev.Kind == BattleEventKind.Rallied ? 0.05f : 0.12f, 0.35f);
                    yield return Tween(0.4f, _ => { });
                    break;
                }
                case BattleEventKind.Surrounded:
                {
                    if (tok == null) yield break;
                    yield return MoraleBanner();
                    _banner = ev.Text;
                    _rig.Focus(tok.Position);
                    GameAudio.Play(SoundCue.Surrounded);
                    Pop(tok.Position + Up(1.0f), S.T("view.surrounded"), new Color(1f, 0.35f, 0.25f), 0.09f);
                    yield return Wobble(tok, 0.08f, 0.3f);
                    yield return Tween(0.4f, _ => { });
                    break;
                }
                case BattleEventKind.CutDown:
                {
                    if (tok == null) yield break;
                    yield return MoraleBanner();
                    _banner = ev.Text;
                    var run = _run[ev.UnitId];
                    run.Strength = Mathf.Max(0, run.Strength - ev.DefenderLosses);
                    _run[ev.UnitId] = run;
                    tok.ShowStrength(run.Strength, run.StartStrength);
                    _rig.Focus(tok.Position);
                    Pop(tok.Position + Up(1.0f), "-" + ev.DefenderLosses, new Color(1f, 0.3f, 0.25f), 0.13f);
                    Pop(tok.Position + Up(1.75f), S.T("view.cut_down"), new Color(1f, 0.55f, 0.2f), 0.07f);
                    yield return Wobble(tok, 0.14f, 0.4f);
                    yield return Tween(0.4f, _ => { });
                    break;
                }
                case BattleEventKind.Fled:
                {
                    if (tok == null) yield break;
                    yield return MoraleBanner();
                    var run = _run[ev.UnitId];
                    // The unit leaves through its own side's home edge: north is the top row, which is world +y.
                    var dirOut = _def.Sides[unit.Side].HomeEdge == "north" ? Vector3.up : Vector3.down;
                    var a = tok.Position;
                    var edge = HexLayout.ToWorld(ev.From) + dirOut * (HexLayout.Size * 0.87f);
                    _rig.Focus(edge);
                    GameAudio.Play(SoundCue.Escaped);
                    Pop(a + Up(1.0f), S.T("view.escaped"), new Color(0.8f, 0.9f, 1f), 0.09f);
                    tok.FaceTowards(dirOut);
                    var b = a + dirOut * 2.4f;
                    yield return Tween(0.8f, p =>
                    {
                        tok.Position = Vector3.Lerp(a, b, p * p);
                        tok.SetBodyScale(1f - 0.5f * p);
                    });
                    tok.Root.SetActive(false);
                    tok.SetBodyScale(1f);
                    run.State = FormationState.Fled;
                    _run[ev.UnitId] = run;
                    _fx.AddEscaped(edge, dirOut, turn, "Escaped: " + unit.Name + " (" + run.Strength + ")", UnitToken.SideColors[unit.Side]);
                    yield return Tween(0.35f, _ => { });
                    break;
                }
                case BattleEventKind.Destroyed:
                {
                    if (tok == null) yield break;
                    var run = _run[ev.UnitId];
                    _rig.Focus(tok.Position);
                    GameAudio.Play(SoundCue.Destroyed);
                    Pop(tok.Position + Up(1.0f), S.T("view.destroyed"), new Color(1f, 0.3f, 0.25f), 0.1f);
                    var pos = tok.Position;
                    yield return Tween(0.7f, p =>
                    {
                        tok.SetBodyOffset(p < 0.5f ? UnityEngine.Random.insideUnitCircle * (_reduceMotion ? 0f : 0.12f) : Vector3.zero);
                        tok.SetBodyScale(p < 0.5f ? 1f : 1f - (p - 0.5f) * 2f);
                    });
                    tok.Root.SetActive(false);
                    tok.SetBodyScale(1f);
                    tok.SetBodyOffset(Vector3.zero);
                    run.State = FormationState.Destroyed;
                    run.Strength = 0;
                    _run[ev.UnitId] = run;
                    _fx.AddFallen(pos, turn, UnitToken.Letter(run.Type));
                    yield return Tween(0.4f, _ => { });
                    break;
                }
                case BattleEventKind.BattleEnded:
                    yield return Tween(1.5f, _ => { });
                    break;
                default: // Message: scripted historical event, held long enough to read.
                    GameAudio.Play(SoundCue.Message);
                    yield return Tween(2.6f, _ => { });
                    break;
            }
        }

        void ApplyAttackImpact(BattleEvent ev, UnitToken att, UnitToken def, Vector3 defPos, Vector3 attPos)
        {
            GameAudio.Play(ev.Charge ? SoundCue.Charge : ev.Ranged ? SoundCue.Volley : SoundCue.Clash);
            if (ev.Position != AttackPosition.Front) GameAudio.Play(SoundCue.Flank);
            NoteImpactForShots(ev);
            var d = _run[ev.OtherId];
            d.Strength = Mathf.Max(0, d.Strength - ev.DefenderLosses);
            _run[ev.OtherId] = d;
            def.ShowStrength(d.Strength, d.StartStrength);
            var a = _run[ev.UnitId];
            a.Strength = Mathf.Max(0, a.Strength - ev.AttackerLosses);
            _run[ev.UnitId] = a;
            att.ShowStrength(a.Strength, a.StartStrength);
            def.SetRing(Color.white);

            Pop(defPos + Up(1.0f), "-" + ev.DefenderLosses, new Color(1f, 0.3f, 0.25f), 0.14f);
            if (ev.AttackerLosses > 0) Pop(attPos + Up(1.0f), "-" + ev.AttackerLosses, new Color(1f, 0.65f, 0.25f), 0.09f);
            string badge = null;
            Color bc = Color.white;
            if (ev.Position == AttackPosition.Rear) { badge = S.T("pop.rear"); bc = new Color(1f, 0.4f, 0.1f); }
            else if (ev.Position == AttackPosition.Flank) { badge = S.T("pop.flank"); bc = new Color(1f, 0.62f, 0.15f); }
            else if (ev.Charge) { badge = S.T("pop.charge"); bc = new Color(1f, 0.75f, 0.35f); }
            else if (ev.Ranged) { badge = S.T("pop.volley"); bc = new Color(0.85f, 0.9f, 1f); }
            if (badge != null) Pop(attPos + Up(1.75f), badge, bc, 0.09f);
        }

        void Pop(Vector3 world, string text, Color color, float size)
        {
            if (_skipAll) return;
            _fx.Float(world, text, color, size);
        }

        IEnumerator Wobble(UnitToken tok, float amount, float seconds)
        {
            if (_reduceMotion) { yield return Tween(seconds * 0.5f, _ => { }); yield break; }
            yield return Tween(seconds, p => tok.SetBodyOffset(p < 1f ? (Vector3)(UnityEngine.Random.insideUnitCircle * amount * (1f - p)) : Vector3.zero));
        }

        IEnumerator MoraleBanner()
        {
            if (_moraleShown) yield break;
            _moraleShown = true;
            _banner = S.T("view.morale_phase_beaten_units_break");
            yield return Tween(1.0f, _ => { });
        }

        void FinishReplay(bool again)
        {
            _replay = null;
            _paused = _next = _skipBeat = _skipAll = _beatLive = false;
            _fx.ClearFloaters();
            ClearReplayArrows();
            SyncTokens(snap: true);
            _banner = "";
            if (_session.Phase == BattlePhase.Ended)
            {
                _result = _session.GetResult();
                NoteResultForReview();
                GameAudio.Play(_result.Winner == _result.PlayerSide ? SoundCue.Victory : SoundCue.Defeat);
                // Cadet (easy) runs stay on the player's own history; only normal games go on the shared boards.
                if (!_cadet && _session.PlayerGeneral == null && !RecordingOptions.Active && !ShotOptions.Active && !PerfActive && BattleGame.Online.OnlineHost.Service != null)
                {
                    var submission = new BattleGame.Core.Online.ScoreSubmission
                    {
                        Board = new BattleGame.Core.Online.BoardKey(_def.Id, _result.PlayerSide),
                        Score = _result.Score.Total,
                        Turns = _result.TurnsPlayed,
                        Seed = _session.Seed,
                        TurnMode = _def.TurnMode,
                    };
                    if (submission.CanPostOnline(out _)) _newBest = BattleGame.Online.OnlineHost.Service.Report(submission); // unit-turn results have no online board yet
                }
                _mode = Mode.Result;
            }
            else if (UnitTurn && _actor != null) UtResumeCommand(); // mid-round: the next player formation is up
            else
            {
                _mode = Mode.Command;
                _message = "";
                GameAudio.Play(SoundCue.TurnBegins);
                RefreshOrderBadges();
                if (UnitTurn) { _brokenBefore[0] = _roundBroken[0]; _brokenBefore[1] = _roundBroken[1]; }
                if (!again || _summary == null) BuildSummary();
                _summaryOpen = true;
                BuildGhosts();
                if (UnitTurn) UtEnterRoundReady();
            }
            RefreshHighlights();
        }

        void ReplayLastTurn()
        {
            if (_lastReport == null || _mode != Mode.Command) return;
            if (UnitTurn) { UtReplayRound(); return; }
            _summaryOpen = false;
            ClearGhosts();
            _fx.RemoveMarkersFrom(_lastTurnNum);
            _mode = Mode.Replay;
            RefreshOrderBadges();
            StopReplay();
            _replay = StartCoroutine(PlayTurn(_lastReport, _lastPre, _lastTail, _lastTurnNum, again: true));
        }

        // ------------------------------------------------------------------ summary, ledger, last-turn arrows

        int SideOf(string unitId) => _session.State.Find(unitId).Side;

        void BuildSummary()
        {
            var st = _session.State;
            var sum = new TurnSummary { Turn = _lastTurnNum };
            sum.BrokenBefore[0] = _brokenBefore[0]; sum.BrokenBefore[1] = _brokenBefore[1];
            sum.BrokenAfter[0] = st.BrokenPermille(0); sum.BrokenAfter[1] = st.BrokenPermille(1);
            _lastTurnText.Clear();
            int main = _lastReport.Events.Count - _lastTail;
            for (int i = 0; i < main; i++)
            {
                var ev = _lastReport.Events[i];
                int score = 0;
                Hex at = ev.From;
                switch (ev.Kind)
                {
                    case BattleEventKind.Attacked:
                        sum.Lost[SideOf(ev.OtherId)] += ev.DefenderLosses;
                        sum.Lost[SideOf(ev.UnitId)] += ev.AttackerLosses;
                        score = ev.DefenderLosses + (ev.Position == AttackPosition.Rear ? 1000 : ev.Position == AttackPosition.Flank ? 500 : 0) + (ev.Charge ? 100 : 0);
                        at = ev.To;
                        _lastTurnText[ev.UnitId] = ev.Text;
                        _lastTurnText[ev.OtherId] = ev.Text;
                        break;
                    case BattleEventKind.CutDown: sum.Lost[SideOf(ev.UnitId)] += ev.DefenderLosses; score = 800 + ev.DefenderLosses; break;
                    case BattleEventKind.Destroyed: sum.Destroyed[SideOf(ev.UnitId)]++; score = 3000; break;
                    case BattleEventKind.Fled: sum.Fled[SideOf(ev.UnitId)]++; score = 1500; break;
                    case BattleEventKind.Routed: sum.Routed[SideOf(ev.UnitId)]++; score = 2000; break;
                    case BattleEventKind.Surrounded: score = 1200; break;
                    case BattleEventKind.Shaken: score = 300; break;
                    case BattleEventKind.Rallied: score = 400; break;
                    case BattleEventKind.Message: score = 2500; at = default; break;
                    case BattleEventKind.Moved:
                        _lastTurnText[ev.UnitId] = ev.Text;
                        continue;
                    default: continue;
                }
                if (ev.UnitId != null && ev.Kind != BattleEventKind.Message && ev.Kind != BattleEventKind.Attacked) _lastTurnText[ev.UnitId] = ev.Text;
                sum.Lines.Add(new SummaryLine { Text = ev.Text, At = at, HasAt = ev.Kind != BattleEventKind.Message, Score = score });
            }
            sum.Lines.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (sum.Lines.Count > 5) sum.Lines.RemoveRange(5, sum.Lines.Count - 5);
            int player = _session.PlayerSide;
            sum.EnemyLine = _def.Sides[1 - player].Name + " ordered: " + OrderSummary(1 - player) + ".";
            _summary = sum;
        }

        /// <summary>Whole-battle casualty ledger for a side, read from the real state: men lost, men escaped, formations destroyed.</summary>
        string LedgerText(int side)
        {
            int lost = 0, escaped = 0, destroyed = 0, fled = 0;
            foreach (var u in _session.State.Units)
            {
                if (u.Side != side) continue;
                lost += u.StartStrength - u.Strength;
                if (u.State == FormationState.Destroyed) destroyed++;
                if (u.State == FormationState.Fled) { fled++; escaped += u.Strength; }
            }
            return S.F("ledger.line", _def.Sides[side].Name, lost.ToString("N0"), destroyed, fled, escaped.ToString("N0"));
        }

        void ClearGhosts()
        {
            foreach (var g in _ghosts) g.Destroy();
            _ghosts.Clear();
        }

        /// <summary>Faint arrows showing where each enemy formation moved last turn.</summary>
        void BuildGhosts()
        {
            ClearGhosts();
            if (!_showGhosts || _lastPre == null) return;
            int player = _session.PlayerSide;
            foreach (var u in _session.State.Units)
            {
                if (u.Side == player || !_lastPre.TryGetValue(u.Id, out var pre)) continue;
                if (pre.State == FormationState.Destroyed || pre.State == FormationState.Fled) continue;
                if (!u.OnField || pre.Pos == u.Position) continue;
                var c = UnitToken.SideColors[u.Side];
                var arrow = new OrderArrow(_lineRoot, _mat, "Last turn " + u.Id);
                arrow.Show(HexLayout.ToWorld(pre.Pos, -0.25f), HexLayout.ToWorld(u.Position, -0.25f), new Color(c.r, c.g, c.b, 0.75f), 0.13f, -0.25f);
                _ghosts.Add(arrow);
            }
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
            _reachSet.Clear();
            if (_session == null) return;
            foreach (var t in _tokens.Values) t.SetRing(Color.clear);
            var state = _session.State;

            if (_mode == Mode.Deploy)
            {
                var zone = _def.Sides[_session.PlayerSide].Deployment;
                foreach (var kv in _tiles)
                    if (zone.Contains(kv.Key)) MeshFactory.SetColor(kv.Value, new Color(1f, 0.95f, 0.55f, 0.30f));
            }
            else if (_selected != null && _selected.OnField)
            {
                var reach = Pathfinder.Reachable(state, _selected, treatAsEmpty: PlannedVacated(_selected));
                foreach (var r in reach)
                {
                    _reachSet.Add(r.Hex);
                    if (_tiles.TryGetValue(r.Hex, out var mesh)) MeshFactory.SetColor(mesh, new Color(1f, 1f, 0.85f, 0.42f));
                }
                foreach (var e in state.Units)
                    if (e.Side != _selected.Side && e.OnField && Tactics.BestAttackHex(state, _selected, e, reach, out _))
                        _tokens[e.Id].SetRing(new Color(0.95f, 0.2f, 0.15f));
            }
            ColourPickHexes();
            if (_preview != null && _preview.Order.TargetId != null && _tokens.TryGetValue(_preview.Order.TargetId, out var pt)) pt.SetRing(new Color(1f, 0.55f, 0.1f));
            if (_selected != null) _tokens[_selected.Id].SetRing(new Color(1f, 0.92f, 0.2f));
            if (_inspected != null && _tokens.TryGetValue(_inspected.Id, out var it)) it.SetRing(new Color(0.8f, 0.8f, 0.8f));
            if (_cursorVisible && _tiles.TryGetValue(_cursor, out var cm)) MeshFactory.SetColor(cm, new Color(1f, 1f, 0.6f, 0.55f));
        }

        void UpdateOrderLine(string unitId)
        {
            var order = _session.PendingOrder(unitId);
            var unit = _session.State.Find(unitId);
            if (!_orderArrows.TryGetValue(unitId, out var arrow))
            {
                arrow = new OrderArrow(_lineRoot, _mat, "Order " + unitId);
                _orderArrows[unitId] = arrow;
            }
            if (order == null || (order.Type != OrderType.Move && order.Type != OrderType.Attack && order.Type != OrderType.Charge))
            {
                arrow.Hide();
                return;
            }
            Hex to = order.Type == OrderType.Move ? order.Destination : _session.State.Find(order.TargetId).Position;
            Color c = order.Type == OrderType.Move ? new Color(1f, 1f, 1f, 0.9f) : order.Type == OrderType.Charge ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.2f, 0.2f);
            arrow.Show(HexLayout.ToWorld(unit.Position, -0.3f), HexLayout.ToWorld(to, -0.3f), c, order.Type == OrderType.Charge ? 0.2f : 0.13f);
        }

        // ------------------------------------------------------------------ UI (IMGUI until the UI Toolkit rebuild)

        void SetupStyles()
        {
            _ui = CameraRig.PixelsPerPoint;
            if (_button != null && Mathf.Approximately(_button.fontSize, Mathf.RoundToInt(17 * _ui * _textScale))) return;
            _button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(17 * _ui * _textScale), wordWrap = true };
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17 * _ui * _textScale), wordWrap = true, richText = true };
            _small = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(14 * _ui * _textScale) };
            _title = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(28 * _ui * _textScale), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _banner2 = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(19 * _ui * _textScale), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _info = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(15 * _ui * _textScale), alignment = TextAnchor.MiddleLeft };
            _box = new GUIStyle(GUI.skin.box);
            ArtKit.ApplySkin(_box, _button, _label, _small, _title, _banner2, _info);
            _title.font = ArtKit.TitleFont;
            _card = new GUIStyle(_button) { alignment = TextAnchor.UpperLeft, wordWrap = true, richText = true, fontStyle = FontStyle.Normal, fontSize = Mathf.RoundToInt(14 * _ui * _textScale), padding = new RectOffset(Mathf.RoundToInt(12 * _ui), Mathf.RoundToInt(12 * _ui), Mathf.RoundToInt(6 * _ui), Mathf.RoundToInt(6 * _ui)) };
            _btnSmall = new GUIStyle(_button) { fontSize = Mathf.RoundToInt(14 * _ui * Mathf.Min(_textScale, 1.1f)), wordWrap = false, clipping = TextClipping.Clip };
        }

        bool Button(Rect r, string text)
        {
            _uiRectsNext.Add(new Rect(r.x + _safe.x, r.y + _safe.y, r.width, r.height));
            return GUI.Button(r, text, _button);
        }

        void Panel(Rect r)
        {
            _uiRectsNext.Add(new Rect(r.x + _safe.x, r.y + _safe.y, r.width, r.height));
            GUI.Box(r, GUIContent.none, _box);
        }

        void OnGUI()
        {
            SetupStyles();
            if (Event.current.type == EventType.Layout) { _uiRects.Clear(); _uiRects.AddRange(_uiRectsNext); _uiRectsNext.Clear(); }

            // Keep every control inside the safe area (notch, rounded corners, home bar). Desktop: the whole window.
            var sa = SafeAreaPixels();
            _safe = new Rect(sa.x, UnityEngine.Screen.height - sa.yMax, sa.width, sa.height);
            float w = _safe.width, h = _safe.height;
            float pad = 8 * _ui, btnH = 44f * _ui;

            // Menu screens: the painting fills the whole window edge to edge (under the notch and home bar too); the map is not drawn.
            if (!RecordingOptions.Active && _loadError == null && IsMenuMode(_mode) && Event.current.type == EventType.Repaint)
                DrawBackdrop(UnityEngine.Screen.width, UnityEngine.Screen.height);

            GUI.BeginGroup(_safe);
            if (_loadError != null)
            {
                GUI.Label(new Rect(pad, pad, w - 2 * pad, h - 2 * pad), _loadError, _label);
            }
            else if (RecordingOptions.Active)
            {
                DrawRecordingOverlay(w, h, pad, btnH);
            }
            else
            {
                bool underManual = _manualOpen || _pickerOpen || _abilityOpen || _shopOpen;
                if (underManual) GUI.enabled = false; // the manual is modal: nothing underneath reacts
                switch (_mode)
                {
                    case Mode.Title: DrawTitle(w, h, pad, btnH); break;
                    case Mode.BattleSelect: DrawBattleSelect(w, h, pad, btnH); break;
                    case Mode.Leaderboard: DrawLeaderboard(w, h, pad, btnH); break;
                    case Mode.Account: DrawAccount(w, h, pad, btnH); break;
                    case Mode.SideSelect: DrawSideSelect(w, h, pad, btnH); break;
                    case Mode.Result: DrawResult(w, h, pad, btnH); break;
                    default: DrawBattleHud(w, h, pad, btnH); break;
                }
                if (underManual) GUI.enabled = true;
                if (_manualOpen) DrawManual(w, h, pad, btnH);
                else if (_shopOpen) DrawShop(w, h, pad, btnH);
                else if (_pickerOpen) DrawGeneralPicker(w, h, pad, btnH);
                else if (_abilityOpen && HasAbility) DrawAbilityPanel(w, h, pad, btnH);
                if (_confirmEnd && _mode == Mode.Command) { if (UnitTurn) DrawUtAutoConfirm(w, h, pad, btnH); else DrawEndConfirm(w, h, pad, btnH); }
                if (_confirmLeave && (_mode == Mode.Deploy || _mode == Mode.Command || _mode == Mode.Replay || _mode == Mode.Result)) DrawLeaveConfirm(w, h, pad, btnH);
            }
            if (_painting && !RecordingOptions.Active)
                GUI.Label(new Rect(pad, pad, w * 0.5f, btnH), S.T("view.painting_the_battlefield"), _info);
            GUI.EndGroup();
        }

        static bool IsMenuMode(Mode m) => m == Mode.Title || m == Mode.BattleSelect || m == Mode.SideSelect || m == Mode.Leaderboard || m == Mode.Account;

        void DrawLeaveConfirm(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            float pw = Mathf.Min(w * 0.7f, 560 * _ui), ph = btnH * 3.8f + pad * 4;
            var r = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
            Panel(r);
            string leaveText = _session != null && _session.Phase == BattlePhase.Command
                ? "Leave this battle? It is saved each time you end a turn, so you can resume from the title screen. Orders for the turn in progress are lost."
                : _mode == Mode.Result ? "Leave the result screen?" : "Leave this battle? It is only saved once the battle begins, so deployment will be lost.";
            GUI.Label(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, btnH * 2.1f), leaveText, _label);
            float bw = (r.width - pad * 3) / 2f;
            if (Button(new Rect(r.x + pad, r.yMax - btnH - pad, bw, btnH), S.T("view.stay"))) _confirmLeave = false;
            if (Button(new Rect(r.x + pad * 2 + bw, r.yMax - btnH - pad, bw, btnH), S.T("view.leave")))
            {
                _confirmLeave = false;
                StopReplay();
                ClearGhosts();
                _mode = Mode.Title;
                _page = MenuPage.Main;
            }
        }

        string _versionLabel;
        float _versionUi;
        string _resumeLabel;
        SaveData _resumeFor;
        Formation _contactFor; int _contactTurn; Hex _contactPos; bool _inContactCache;
        int _infoKey; string _infoText;
        int _statusKey;
        string _statusText;
        /// <summary>A row of buttons of exactly equal width (GUILayout sizes buttons by their text, so rows do not line up). Returns the index pressed, or -1.</summary>
        int ButtonRow(float height, params string[] labels)
        {
            var row = GUILayoutUtility.GetRect(1f, height, GUILayout.ExpandWidth(true));
            float gap = 4f * _ui;
            row.x += gap; row.width -= gap * 2f; // line up with the full-width button above (its margin)
            float bw = (row.width - gap * (labels.Length - 1)) / labels.Length;
            int pressed = -1;
            for (int i = 0; i < labels.Length; i++)
                if (GUI.Button(new Rect(row.x + i * (bw + gap), row.y, bw, row.height), labels[i], labels.Length > 2 || _textScale > 1f ? _btnSmall : _button)) pressed = i;
            return pressed;
        }

        Texture2D _titleLogo;
        bool _titleLogoTried;

        Texture2D TitleLogo()
        {
            if (!_titleLogoTried) { _titleLogoTried = true; _titleLogo = Resources.Load<Texture2D>("Brand/TitleLogo"); }
            return _titleLogo;
        }

        void DrawTitle(float w, float h, float pad, float btnH)
        {
            bool wide = w > h * 1.25f && _page == MenuPage.Main;
            // Wide screens: the menu sits at the right and the painting shows on the left.
            float pw = wide ? Mathf.Min(w * 0.44f, 400 * _ui) : Mathf.Min(w * (w < h ? 0.92f : 0.6f), 560 * _ui);
            var panel = new Rect(wide ? w - pw - pad * 2 : (w - pw) / 2f, h * 0.04f, pw, h * 0.92f);
            bool logoColumn = false;
            bool compact = panel.height < 430f * _ui;   // a short landscape phone: drop the emblem and the tagline so every button fits
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            if (_page == MenuPage.Main)
            {
                var logo = TitleLogo();
                GUILayout.BeginHorizontal(Opt.ExpandH);
                // Left: the emblem (the same picture as the app icon), the name and the promise.
                if (logoColumn && logo != null)
                {
                    GUILayout.BeginVertical(Opt.W(pw * 0.40f));
                    GUILayout.FlexibleSpace();
                    float side = Mathf.Min(pw * 0.34f, panel.height * 0.52f);
                    var lr = GUILayoutUtility.GetRect(side, side, GUILayout.ExpandWidth(false));
                    lr.x += (pw * 0.40f - side) / 2f - pad;
                    GUI.DrawTexture(lr, logo, ScaleMode.ScaleToFit, true);
                    GUILayout.Space(pad);
                    GUILayout.Label(S.T("view.refought"), _title);
                    GUILayout.Label(S.T("view.refight_history_beat_the_real"), _banner2);
                    GUILayout.FlexibleSpace();
                    GUILayout.EndVertical();
                    GUILayout.Space(pad * 2);
                }
                GUILayout.BeginVertical();
                GUILayout.FlexibleSpace();
                if (!logoColumn || logo == null)
                {
                    if (logo != null && !compact)
                    {
                        float ls = Mathf.Min(panel.height * 0.2f, 70f * _ui);
                        var lr2 = GUILayoutUtility.GetRect(ls, ls, GUILayout.ExpandWidth(false));
                        lr2.x += (panel.width - pad * 4 - ls) / 2f;
                        GUI.DrawTexture(lr2, logo, ScaleMode.ScaleToFit, true);
                    }
                    GUILayout.Label(S.T("view.refought"), _title);
                    if (!compact) GUILayout.Label(S.T("view.refight_history_beat_the_real"), _banner2);
                    GUILayout.FlexibleSpace();
                }
                if (_save != null && !RecordingOptions.Active)
                {
                    if (GUILayout.Button(ResumeLabel(), _button, Opt.H(btnH * 1.4f))) { _saveNotice = ""; ResumeGame(); }
                    GUILayout.Space(pad);
                }
                if (!string.IsNullOrEmpty(_saveNotice)) GUILayout.Label("<i>" + _saveNotice + "</i>", _small);
                if (GUILayout.Button(_save != null ? S.T("view.new_battle") : S.T("view.play"), _button, Opt.H(btnH * (_save != null ? 1.0f : 1.4f)))) { _mode = _catalog.Count > 1 ? Mode.BattleSelect : Mode.SideSelect; _scroll = Vector2.zero; _battleScroll = Vector2.zero; }
                GUILayout.Space(pad);
                int pick = ButtonRow(btnH, S.T("view.leaderboards"), S.T("view.account"));
                if (pick == 0) OpenLeaderboard(_def != null ? _def.Id : null, 0, Mode.Title);
                else if (pick == 1) OpenAccount(Mode.Title);
                GUILayout.Space(pad);
                int pick2 = ButtonRow(btnH, S.T("view.how_to_play"), S.T("view.settings"), S.T("view.credits"));
                if (pick2 == 0) OpenManual();
                else if (pick2 == 1) _page = MenuPage.Settings;
                else if (pick2 == 2) _page = MenuPage.Credits;
                GUILayout.FlexibleSpace();
                if (_versionLabel == null || _versionUi != _ui) { _versionUi = _ui; _versionLabel = "<size=" + Mathf.RoundToInt(11 * _ui) + ">" + Application.productName + " " + Application.version + "</size>"; }
                if (!(compact && _textScale > 1f)) GUILayout.Label(_versionLabel, _small);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
            else if (_page == MenuPage.Settings)
            {
                DrawSettingsPage(pad, btnH);
            }
            else
            {
                GUILayout.Label(S.T("view.credits"), _title);
                GUILayout.Space(pad);
                GUILayout.Label(S.T("view.refought_is_a_work_in"), _label);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(S.T("view.back"), _button, Opt.H(btnH))) _page = MenuPage.Main;
            }
            GUILayout.EndArea();
        }

        static string FirstSentences(string text, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
            int cut = text.LastIndexOf('.', max);
            return cut > max / 3 ? text.Substring(0, cut + 1) : text.Substring(0, max).TrimEnd() + "...";
        }

        static string PackLabel(string pack) => EraCatalog.PackLabel(pack);

        void DrawBattleSelect(float w, float h, float pad, float btnH)
        {
            var panel = w < h ? new Rect(w * 0.03f, h * 0.04f, w * 0.94f, h * 0.92f) : new Rect(w * 0.1f, h * 0.06f, w * 0.8f, h * 0.88f);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            GUILayout.Label(S.T("view.choose_a_battle"), _title);
            GUILayout.Space(pad);
            _battleScroll = TouchScroll(_battleScroll, "battles", Opt.ExpandH);
            string lastEra = null;
            foreach (var entry in _catalog)
            {
                var def = _defs[entry.Id];
                string era = EraCatalog.EraOf(entry.Pack);
                float cardWidth = panel.width - pad * 4 - 24f * _ui;
                if (era != lastEra) { lastEra = era; DrawEraHeader(era, cardWidth, btnH); }
                var thumb = BattleArt(entry.Id) ?? BattleArt(EraCatalog.ThumbArtId(entry.Id)); // the briefing painting, wide; the code-drawn thumb is the fallback
                if (!_battleCards.TryGetValue(entry.Id, out var card) || card.width != Mathf.RoundToInt(cardWidth) || card.scale != _textScale)
                {
                    string text = "<size=" + Mathf.RoundToInt(19 * _ui * _textScale) + "><b>" + def.Name + "</b></size>\n" + def.Year + "   <b>[" + PackLabel(entry.Pack) + "]</b>\n" +
                              FirstSentences(def.Briefing, 120) + "\n<i>" + def.Sides[0].Name + " (" + def.Sides[0].DifficultyTag + ") against " + def.Sides[1].Name + " (" + def.Sides[1].DifficultyTag + "), " + def.MaxTurns + " turns</i>";
                    card = MakeCard(text, thumb, cardWidth, btnH * 2.0f);
                    _battleCards[entry.Id] = card;
                }
                if (CardButton(card, thumb))
                {
                    PickBattleCard(entry.Id);
                    _mode = Mode.SideSelect;
                    _scroll = Vector2.zero;
                }
                GUILayout.Space(pad);
            }
            DrawComingSoon(panel.width - pad * 4 - 24f * _ui, pad, btnH);
            DrawLegalLinks(btnH);
            EndTouchScroll("battles");
            if (GUILayout.Button(S.T("view.menu"), _button, Opt.H(btnH))) { _mode = Mode.Title; _page = MenuPage.Main; }
            GUILayout.EndArea();
        }

        /// <summary>Locked "coming soon" cards for the paid eras. Not pressable; a promo or taster badge goes in the slot under the title when one is set.</summary>
        void DrawComingSoon(float cardWidth, float pad, float btnH)
        {
            foreach (var c in EraCatalog.ComingSoon)
            {
                bool playable = false;
                foreach (var e in _catalog) if (EraCatalog.EraOf(e.Pack) == c.Id) playable = true;
                if (playable) continue; // this era already has a battle in the list above
                GUILayout.Label(S.F("era.coming_soon_header", S.T(c.NameKey)), _label);
                string key = "coming:" + c.Id;
                string promo = EraCatalog.PromoBadge(c.Id);
                var eraArt = BattleArt(EraCatalog.EraArtId(c.Id));
                if (!_battleCards.TryGetValue(key, out var card) || card.width != Mathf.RoundToInt(cardWidth) || card.scale != _textScale)
                {
                    string text = "<b>" + S.T(c.NameKey) + "</b>  " + S.T(c.YearsKey) + "    [" + S.T("era.locked") + "]\n" + S.T(c.BlurbKey) + "\n<i>" + S.T("era.coming_soon") + "</i>";
                    card = MakeCard(text, eraArt, cardWidth, btnH * 1.6f, portraitArt: true);
                    _battleCards[key] = card;
                }
                bool old = GUI.enabled;
                GUI.enabled = false;
                CardButton(card, eraArt);
                GUI.enabled = old;
                if (promo != null) GUILayout.Label("<b>" + promo + "</b>", _small);
                GUILayout.Space(pad);
            }
        }

        sealed class BattleCard { public string text; public int width; public float scale, height, artW, artH; public bool stacked; public GUIStyle style; }

        /// <summary>
        /// A selectable card whose picture (a battle thumbnail or an era card) sits at the left, with the text indented past it.
        /// With no picture (the image is missing from Resources/Art) it is the plain text card it always was.
        /// </summary>
        BattleCard MakeCard(string text, Texture2D art, float cardWidth, float minHeight, bool portraitArt = false)
        {
            var card = new BattleCard { text = text, width = Mathf.RoundToInt(cardWidth), scale = _textScale, style = _card };
            if (art != null && art.width > 0)
            {
                // Landscape thumbnails take 30% of the card width; portrait era cards are drawn narrower, about the height of the text.
                int gap = Mathf.RoundToInt(10 * _ui);
                if (cardWidth < 520f * _ui && !portraitArt)
                {
                    // Narrow screen: the picture sits above the text, full width, so the title is not squeezed into a thin column.
                    card.stacked = true;
                    card.artW = cardWidth - 28f * _ui;
                    card.artH = card.artW * art.height / art.width;
                    card.style = new GUIStyle(_card) { padding = new RectOffset(_card.padding.left, _card.padding.right, _card.padding.top + Mathf.RoundToInt(card.artH) + gap, _card.padding.bottom) };
                }
                else
                {
                    card.artW = Mathf.Min(cardWidth * (portraitArt ? 0.20f : 0.36f), (portraitArt ? 80f : 190f) * _ui);
                    card.artH = card.artW * art.height / art.width;
                    card.style = new GUIStyle(_card) { padding = new RectOffset(_card.padding.left + Mathf.RoundToInt(card.artW) + gap, _card.padding.right, _card.padding.top, _card.padding.bottom) };
                }
            }
            card.height = Mathf.Max(minHeight, card.style.CalcHeight(new GUIContent(text), cardWidth), card.artH + 14f * _ui);
            return card;
        }

        /// <summary>Draws the card as a button and its picture over the button's left edge. Returns true when pressed.</summary>
        bool CardButton(BattleCard card, Texture2D art)
        {
            bool pressed = GUILayout.Button(card.text, card.style, Opt.H(card.height));
            if (art != null && card.artW > 0f && Event.current.type == EventType.Repaint)
            {
                var r = GUILayoutUtility.GetLastRect();
                var pic = card.stacked ? new Rect(r.x + 14f * _ui, r.y + 8f * _ui, card.artW, card.artH) : new Rect(r.x + 8f * _ui, r.y + (r.height - card.artH) / 2f, card.artW, card.artH);
                var old = GUI.color;
                GUI.color = new Color(ArtKit.Ink.r, ArtKit.Ink.g, ArtKit.Ink.b, old.a);
                GUI.DrawTexture(new Rect(pic.x - 2f, pic.y - 2f, pic.width + 4f, pic.height + 4f), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.DrawTexture(pic, art, ScaleMode.ScaleToFit, false);
            }
            return pressed;
        }

        /// <summary>The label above a run of battle cards; with an era card in Resources/Art (era_ancient, era_medieval, ...) the card is shown beside it, without one it is the plain label.</summary>
        void DrawEraHeader(string era, float width, float btnH)
        {
            var row = GUILayoutUtility.GetRect(width, btnH * 0.8f);
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.color;
                GUI.color = new Color(ArtKit.Ink.r, ArtKit.Ink.g, ArtKit.Ink.b, 0.85f);
                GUI.DrawTexture(row, Texture2D.whiteTexture);
                GUI.color = old;
            }
            var st = new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft };
            st.normal.textColor = new Color(0.96f, 0.90f, 0.72f);
            GUI.Label(new Rect(row.x + 10f * _ui, row.y, row.width - 20f * _ui, row.height), "<b>" + EraCatalog.Header(era) + "</b>", st);
        }
        /// <summary>Which set of unit pictures a side uses: "ottoman" for an Ottoman army, otherwise the battle's era (Units/SET_ID.jpg), so a Habsburg or Polish unit never shows an Ottoman picture.</summary>
        string ArtSet(int side)
        {
            if (_def == null) return null;
            if (side >= 0 && side < _def.Sides.Length && _def.Sides[side].Name != null && _def.Sides[side].Name.IndexOf("Ottoman", System.StringComparison.OrdinalIgnoreCase) >= 0) return "ottoman";
            if (side >= 0 && side < _def.Sides.Length && _def.Sides[side].Name != null && _def.Sides[side].Name.IndexOf("Parthia", System.StringComparison.OrdinalIgnoreCase) >= 0) return "parthian";
            return _def.Era;
        }
        readonly Dictionary<string, Texture2D> _unitArt = new Dictionary<string, Texture2D>();

        /// <summary>Painted unit picture from Resources/Units (by profile id, falling back to the unit class), or null.</summary>
        Texture2D UnitArt(string profileId, UnitType cls, string era = null)
        {
            string id = profileId == "heavy_infantry" ? "heavy" : profileId;
            string key = era + "|" + id + "|" + cls;
            if (!_unitArt.TryGetValue(key, out var t))
            {
                // A picture made for the battle's era (Units/<era>_<id>.jpg) wins over the general one.
                if (era != null) t = Resources.Load<Texture2D>("Units/" + era + "_" + id);
                if (t == null) t = Resources.Load<Texture2D>("Units/" + id);
                if (t == null) t = Resources.Load<Texture2D>("Units/" + (cls == UnitType.HeavyInfantry ? "heavy" : cls == UnitType.Cavalry ? "cavalry" : cls == UnitType.Ranged ? "ranged" : "infantry"));
                _unitArt[key] = t;
            }
            return t;
        }
        readonly Dictionary<string, BattleCard> _battleCards = new Dictionary<string, BattleCard>();
        readonly Dictionary<string, string[]> _sideCardCache = new Dictionary<string, string[]>();
        readonly Dictionary<string, string> _defTitleCache = new Dictionary<string, string>();

        string SideCardText(int s)
        {
            if (!_sideCardCache.TryGetValue(_def.Id, out var cards)) _sideCardCache[_def.Id] = cards = new string[2];
            return cards[s] ?? (cards[s] = BuildSideCardText(s));
        }

        string DefTitle()
        {
            if (!_defTitleCache.TryGetValue(_def.Id, out var t)) _defTitleCache[_def.Id] = t = _def.Name + " (" + _def.Year + ")";
            return t;
        }

        string BuildSideCardText(int s)
        {
            var side = _def.Sides[s];
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>Command ").Append(side.Name).Append("</b>\n");
            sb.Append(side.Commander).Append("  ·  ").Append(side.DifficultyTag).Append("\n");
            foreach (var o in side.Objectives) sb.Append("- ").Append(o.Description ?? o.Type.ToString()).Append("\n");
            sb.Append("Score to beat: ").Append(Scorer.Benchmark(_def, s));
            return sb.ToString();
        }

        void DrawSideSelect(float w, float h, float pad, float btnH)
        {
            var panel = new Rect(w * 0.04f, h * 0.03f, w * 0.92f, h * 0.94f);
            Panel(panel);
            var inner = new Rect(panel.x + pad * 2, panel.y + pad * 1.5f, panel.width - pad * 4, panel.height - pad * 3);
            GUILayout.BeginArea(inner);
            bool portrait = w < h;   // a phone held upright: one column
            GUILayout.Label(DefTitle(), portrait ? SmallTitle() : _title);
            float colW = portrait ? inner.width - 22f * _ui : inner.width * 0.46f;
            _sideColW = portrait ? colW : inner.width * 0.54f - pad - 22f * _ui;

            // Everything scrolls; the buttons at the bottom are pinned and always visible.
            if (portrait)
            {
                _scroll = TouchScroll(_scroll, "briefing", Opt.ExpandH);
                DrawBriefingColumn(colW, pad, portrait);
                GUILayout.Space(pad);
                DrawSideColumn(pad, portrait);
                EndTouchScroll("briefing");
            }
            else
            {
                GUILayout.BeginHorizontal(Opt.ExpandH);
                GUILayout.BeginVertical(Opt.W(colW));
                _scroll = TouchScroll(_scroll, "briefing", Opt.ExpandH);
                DrawBriefingColumn(colW - 22f * _ui, pad, portrait);
                EndTouchScroll("briefing");
                GUILayout.EndVertical();
                GUILayout.Space(pad);
                GUILayout.BeginVertical();
                _sideScroll = TouchScroll(_sideScroll, "sides", Opt.ExpandH);
                DrawSideColumn(pad, portrait);
                EndTouchScroll("sides");
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(pad / 2);
            // Pinned controls. Narrow screen: General and Back on one row, difficulty on its own row, so nothing is cut off at large text.
            if (portrait)
            {
                GUILayout.BeginHorizontal();
                GeneralButton(btnH);
                if (GUILayout.Button(S.T("view.back_2"), _btnSmall, Opt.H(btnH))) BackFromBriefing();
                GUILayout.EndHorizontal();
                bool cp = GUILayout.Toggle(_cadet, _cadet ? S.T("view.cadet_easier") : S.T("view.normal_difficulty"), _btnSmall, Opt.H(btnH));
                if (cp != _cadet) { _cadet = cp; SavePref("cadetDefault", _cadet ? 1 : 0); }
            }
            else
            {
                GUILayout.BeginHorizontal();
                GeneralButton(btnH);
                bool cadetPick = GUILayout.Toggle(_cadet, _cadet ? S.T("view.cadet_easier") : S.T("view.normal_difficulty"), _btnSmall, Opt.H(btnH));
                if (cadetPick != _cadet) { _cadet = cadetPick; SavePref("cadetDefault", _cadet ? 1 : 0); }
                if (GUILayout.Button(S.T("view.back_2"), _btnSmall, Opt.WH(btnH * 2.2f, btnH))) BackFromBriefing();
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        void BackFromBriefing()
        {
            if (_catalog.Count > 1) _mode = Mode.BattleSelect; else { _mode = Mode.Title; _page = MenuPage.Main; }
        }

        Vector2 _sideScroll;
        GUIStyle _smallTitle;
        /// <summary>The title at about three quarters size, for narrow screens where a long battle name would take three lines.</summary>
        GUIStyle SmallTitle()
        {
            int size = Mathf.RoundToInt(_title.fontSize * 0.72f);
            if (_smallTitle == null || _smallTitle.fontSize != size) _smallTitle = new GUIStyle(_title) { fontSize = size };
            return _smallTitle;
        }

        void DrawBriefingColumn(float width, float pad, bool portrait)
        {
            var art = BattleArt(_def.Id);
            if (art != null)
            {
                float artW = portrait ? Mathf.Min(width, width * 0.7f) : width;
                var ar = GUILayoutUtility.GetRect(artW, artW * art.height / art.width, GUILayout.ExpandWidth(false));
                GUI.DrawTexture(ar, art, ScaleMode.ScaleToFit, false);
                GUILayout.Space(pad / 2);
            }
            GUILayout.Label(_def.Briefing, _label);
            if (EraCatalog.ShowScenarioNote) GUILayout.Label("<i>" + S.T("briefing.scenario_note") + "</i>", _small);
        }

        void DrawSideColumn(float pad, bool portrait)
        {
            DrawModeToggle(44f * _ui, portrait); // first, so it stays on screen on a short window
            for (int s = 0; s < 2; s++)
            {
                if (GUILayout.Button(SideCardText(s), _card)) StartBattle(s);
                DrawSideUnits(s);
                GUILayout.Space(pad);
            }
            DrawGeneralRow(0f, pad);
        }

        float _sideColW;
        sealed class SideKind { public string Id; public UnitType Type; public string Name; }
        readonly Dictionary<string, List<SideKind>> _sideKinds = new Dictionary<string, List<SideKind>>();

        /// <summary>The kinds of formation a side fields, in order of first appearance (a side with none shows nothing).</summary>
        List<SideKind> SideKinds(int side)
        {
            string key = _def.Id + "|" + side;
            if (_sideKinds.TryGetValue(key, out var list)) return list;
            list = new List<SideKind>();
            var seen = new HashSet<string>();
            foreach (var u in _def.Units)
            {
                if (u.Side != side) continue;
                string id = u.Profile != null ? u.Profile.Id : (u.Type == UnitType.HeavyInfantry ? "heavy_infantry" : u.Type == UnitType.Cavalry ? "cavalry" : u.Type == UnitType.Ranged ? "ranged" : "infantry");
                if (!seen.Add(id)) continue;
                string name = u.Profile != null ? TypeName(u.Profile) : TypeName(u.Type); if (name.Length > 0) name = char.ToUpperInvariant(name[0]) + name.Substring(1);
                list.Add(new SideKind { Id = id, Type = u.Type, Name = name });
            }
            return _sideKinds[key] = list;
        }

        /// <summary>A wrapped row of painted unit pictures under a side's card: what that army is made of.</summary>
        void DrawSideUnits(int side)
        {
            var kinds = SideKinds(side);
            if (kinds.Count == 0) return;
            float cell = 70f * _ui, pic = 54f * _ui;
            int cols = Mathf.Max(1, Mathf.FloorToInt(_sideColW / cell));
            var cap = new GUIStyle(_small) { alignment = TextAnchor.UpperCenter, wordWrap = true, fontSize = Mathf.Max(9, Mathf.RoundToInt(_small.fontSize * 0.85f)), margin = new RectOffset(0, 0, 0, 0) };
            string set = ArtSet(side);
            GUILayout.Space(4f * _ui);
            for (int i = 0; i < kinds.Count; i += cols)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < cols && i + c < kinds.Count; c++)
                {
                    var k = kinds[i + c];
                    GUILayout.BeginVertical(Opt.W(cell));
                    var tex = UnitArt(k.Id, k.Type, set);
                    var rect = GUILayoutUtility.GetRect(cell, pic);
                    if (tex != null && Event.current.type == EventType.Repaint)
                    {
                        var pr = new Rect(rect.x + (cell - pic) / 2f, rect.y, pic, pic);
                        GUI.DrawTexture(pr, tex, ScaleMode.ScaleAndCrop);
                        var old = GUI.color; GUI.color = new Color(0.17f, 0.11f, 0.07f);
                        float bw = 1.5f * _ui;
                        GUI.DrawTexture(new Rect(pr.x - bw, pr.y - bw, pr.width + 2 * bw, bw), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(pr.x - bw, pr.yMax, pr.width + 2 * bw, bw), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(pr.x - bw, pr.y, bw, pr.height), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(pr.xMax, pr.y, bw, pr.height), Texture2D.whiteTexture);
                        GUI.color = old;
                    }
                    GUILayout.Label(k.Name, cap, Opt.W(cell));
                    GUILayout.EndVertical();
                }
                GUILayout.EndHorizontal();
            }
        }

        static string ObjectivesText(SideDefinition side)
        {
            var parts = new List<string>();
            foreach (var o in side.Objectives) parts.Add(o.Description ?? o.Type.ToString());
            return string.Join("; ", parts);
        }

        Rect L(Box b) => new Rect(b.X - _safe.x, b.Y - _safe.y, b.W, b.H);

        bool Button(Rect r, string text, GUIStyle style)
        {
            _uiRectsNext.Add(new Rect(r.x + _safe.x, r.y + _safe.y, r.width, r.height));
            bool tapped = GUI.Button(r, text, style);
            if (tapped) GameAudio.Play(SoundCue.ButtonTap);
            return tapped;
        }

        /// <summary>
        /// Battle HUD in four bands (top status, bottom info or replay controls, right camera buttons and summary).
        /// The map camera is confined to what remains (ApplyLayout), so a hex is never under a panel and every hex can be tapped.
        /// </summary>
        void DrawBattleHud(float w, float h, float pad, float btnH)
        {
            var state = _session.State;
            bool replay = _mode == Mode.Replay;
            var topFull = L(_bands.Top);
            var top = new Rect(topFull.x, topFull.y, topFull.width, _topRowH);
            var bottom = L(_bands.Bottom);
            var right = L(_bands.Right);
            float zoomW = btnH + pad * 2;

            // ---- top band: turn, phase, army status, menu and the main action, with the turn-order strip underneath
            Panel(topFull);
            UpdateTurnOrder();
            RefreshTokenBadges();
            DrawTurnStrip(new Rect(topFull.x + pad / 2, topFull.y + _topRowH - pad / 2, topFull.width - pad, _stripH), pad);
            int b0 = replay ? _brokenBefore[0] : state.BrokenPermille(0), b1 = replay ? _brokenBefore[1] : state.BrokenPermille(1);
            bool narrowTop = topFull.width < 560f * _ui;
            int statusKey = (((((int)_mode * 64 + state.Turn) * 1024 + b0 / 10) * 1024 + b1 / 10) * 31 + _def.GetHashCode()) * 2 + (narrowTop ? 1 : 0);
            if (UnitTurn) statusKey = (statusKey * 31 + (_actor != null ? _actor.Id.GetHashCode() : 7)) * 31 + _utRound;
            if (statusKey != _statusKey || _statusText == null)
            {
                _statusKey = statusKey;
                string phase = _mode == Mode.Deploy ? S.T("status.deployment") : replay ? S.F("status.resolving", Mathf.Min(state.Turn - 1, _def.MaxTurns))
                             : S.F("status.your_orders", Mathf.Min(state.Turn, _def.MaxTurns), _def.MaxTurns);
                if (UnitTurn && _mode != Mode.Deploy)
                    phase = replay ? S.F("ut.status.playing", _utRound)
                          : _actor != null ? S.F("ut.status.move", Mathf.Min(state.Turn, _def.MaxTurns), _def.MaxTurns, _actor.Name)
                          : S.F("ut.status.ready", Mathf.Min(state.Turn, _def.MaxTurns), _def.MaxTurns);
                _statusText = narrowTop ? S.F("status.line_short", phase, _def.Sides[0].Name, b0 / 10, _def.Sides[1].Name, b1 / 10)
                                        : S.F("status.line", phase, _def.Sides[0].Name, b0 / 10, _def.Sides[1].Name, b1 / 10, _def.BreakThreshold / 10);
            }
            string status = _statusText;
            GUI.Label(new Rect(top.x + pad, top.y + pad / 2, top.width - (replay ? pad * 2 : btnH * ((_mode == Mode.Command && _undo.Count > 0 ? 8.3f : 6.5f) + (_mode == Mode.Command && HasAbility ? 1.7f : 0f))), top.height - pad), status, _info);
            var menuRect = new Rect(top.xMax - btnH * 3.2f - btnH * 1.6f - pad * 2, top.y + pad, btnH * 1.6f, btnH);
            if (!replay && Button(menuRect, S.T("view.menu_2"), _btnSmall)) _confirmLeave = true;
            if (_mode == Mode.Command && _undo.Count > 0 && Button(new Rect(menuRect.x - btnH * 1.6f - pad, menuRect.y, btnH * 1.6f, btnH), S.T("view.undo"), _btnSmall)) Undo();
            if (_mode == Mode.Command && HasAbility)
            {
                // The general's ability: queued shows a mark, used is greyed (never hidden).
                float gx = menuRect.x - (btnH * 1.6f + pad) * (_undo.Count > 0 ? 2f : 1f) - btnH * 1.6f;
                var oldG = GUI.color;
                bool abilityLocked = UnitTurn && _session.RoundStarted; // unit-turn: the ability is chosen before the round starts
                if (_session.AbilityUsed || abilityLocked) GUI.color = new Color(1, 1, 1, 0.55f);
                if (Button(new Rect(gx, menuRect.y, btnH * 1.6f, btnH), _session.PendingAbility != null ? S.T("gen.btn_queued") : S.T("gen.btn"), _btnSmall))
                {
                    if (abilityLocked) _message = S.T("ut.ability_locked");
                    else { _abilityOpen = true; _scroll = Vector2.zero; _scrollPos.Remove("ability"); }
                }
                GUI.color = oldG;
            }
            var endRect = new Rect(top.xMax - btnH * 3.2f - pad, top.y + pad, btnH * 3.2f, btnH);
            if (_mode == Mode.Deploy) { if (Button(endRect, S.T("view.begin_battle"))) BeginCommand(); }
            else if (_mode == Mode.Command && UnitTurn)
            {
                // Before the round: start it. During it: hand the rest of the round to the computer.
                if (_actor == null) { if (Button(endRect, S.T("ut.start_round"))) UtStartRound(); }
                else if (Button(endRect, S.T("ut.auto_rest"), _btnSmall)) UtMainAction();
            }
            else if (_mode == Mode.Command) { if (Button(endRect, S.T("view.end_turn"))) TryEndTurn(); }

            // ---- right band: camera buttons in a column; the turn summary sits left of it, never over the map
            float zx = right.xMax - zoomW + pad, zy = right.y + pad;
            int colCount = (_mode == Mode.Command && _lastReport != null ? 5 : 4) + (UnitTurn ? 1 : 0);
            float bs = Mathf.Clamp((right.height - pad * (colCount + 1)) / colCount, 30f * _ui, btnH);   // smaller buttons when the column is short, so "?" never falls off
            float zs = bs + pad;
            zx += (btnH - bs) / 2f;
            if (Button(new Rect(zx, zy, bs, bs), "+")) _rig.ZoomStep(0.8f);
            if (Button(new Rect(zx, zy + zs, bs, bs), "-")) _rig.ZoomStep(1.25f);
            if (Button(new Rect(zx, zy + zs * 2, bs, bs), S.T("view.fit"), _btnSmall)) _rig.FitAll();
            if (Button(new Rect(zx, zy + zs * 3, bs, bs), "?")) OpenManual();
            if (_mode == Mode.Command && _lastReport != null)
            {
                var oldC = GUI.color;
                if (!_showGhosts) GUI.color = new Color(1, 1, 1, 0.55f);
                if (Button(new Rect(zx, zy + zs * 4, bs, bs), S.T("view.foe"), _btnSmall)) { _showGhosts = !_showGhosts; BuildGhosts(); }
                GUI.color = oldC;
            }
            if (UnitTurn) DrawFastButton(new Rect(zx, zy + zs * (colCount - 1), bs, bs));
            if (_summaryOpen && _summary != null && _mode == Mode.Command)
                DrawSummary(new Rect(right.x, right.y, right.width - zoomW, right.height), pad, btnH);

            // ---- bottom band: unit info and orders, or the replay controls
            Panel(bottom);
            string tip = CoachTip();
            var infoRect = bottom;
            if (tip != null)
            {
                float ch = CoachHeight;
                DrawCoachStrip(new Rect(bottom.x + pad / 2, bottom.y + pad / 2, bottom.width - pad, ch - pad / 2), pad, btnH, tip);
                infoRect = new Rect(bottom.x, bottom.y + ch, bottom.width, bottom.height - ch);
            }
            if (replay) DrawReplayBar(infoRect, pad, btnH); else DrawInfoBar(infoRect, pad, btnH);
        }

        bool ButtonIf(Rect r, string text, bool enabled, GUIStyle style)
        {
            var old = GUI.enabled;
            GUI.enabled = enabled;
            bool hit = Button(r, text, style);
            GUI.enabled = old;
            return hit && enabled;
        }

        void DrawInfoBar(Rect bottom, float pad, float btnH)
        {
            // A previewed order waits for Confirm.
            if (_mode == Mode.Command && _preview != null)
            {
                float pw = Mathf.Min(btnH * 2.6f, bottom.width * 0.2f);
                GUI.Label(new Rect(bottom.x + pad, bottom.y + pad / 2, bottom.width - pw * 2 - pad * 4, bottom.height - pad), _preview.Text, _info);
                float px = bottom.xMax - pw * 2 - pad * 2;
                if (Button(new Rect(px, bottom.y + pad, pw, btnH), S.T("view.confirm"), _btnSmall)) ConfirmPreview();
                if (Button(new Rect(px + pw + pad, bottom.y + pad, pw, btnH), S.T("view.cancel"), _btnSmall)) { ClearPreview(); RefreshHighlights(); }
                return;
            }
            if (UnitTurn && _mode == Mode.Command) { DrawUtBar(bottom, pad, btnH); return; }

            var shown = _selected ?? _inspected;
            bool hasButtons = _mode == Mode.Command && _selected != null;
            int count = hasButtons ? (_selected.Type == UnitType.Ranged ? 5 : 6) : 0;
            float bw = hasButtons ? (bottom.width - pad * (count + 1)) / count : 0f;
            float buttonsW = 0f; // the buttons have their own row, so the information keeps the whole width
            int unordered = _mode == Mode.Command ? UnorderedCount() : 0;
            bool nextButton = _mode == Mode.Command && shown == null && unordered > 0;
            if (nextButton) buttonsW = btnH * 2.6f;

            // Why a button is unavailable, in words, instead of letting it fail. Whether a formation is in contact only changes
            // when a turn resolves or it moves, so it is worked out once per selection and turn (AdjacentEnemies allocates a list).
            bool routing = false, inContact = false;
            if (hasButtons)
            {
                routing = _selected.State == FormationState.Routing;
                if (_contactFor != _selected || _contactTurn != _session.State.Turn || _contactPos != _selected.Position)
                {
                    _contactFor = _selected; _contactTurn = _session.State.Turn; _contactPos = _selected.Position;
                    _inContactCache = _session.State.AdjacentEnemies(_selected).Count > 0;
                }
                inContact = _inContactCache;
            }

            // The info sentence is rebuilt only when something it shows has changed.
            var pending = shown != null ? _session.PendingOrder(shown.Id) : null;
            int key = ((int)_mode + 1) * 7 + unordered * 131 + (_chargeMode ? 1 : 0) + (hasButtons ? 3 : 0) + (routing ? 5 : 0) + (inContact ? 11 : 0);
            if (shown != null)
            {
                key = key * 31 + shown.Id.GetHashCode();
                key = key * 31 + shown.Strength; key = key * 31 + shown.Morale; key = key * 31 + (int)shown.State;
                if (pending != null) key = key * 31 + (int)pending.Type * 977 + (pending.TargetId != null ? pending.TargetId.GetHashCode() : pending.Destination.GetHashCode());
                key = key * 31 + (shown == _selected ? 1 : 2);
                key = key * 31 + (_lastTurnText.TryGetValue(shown.Id, out var ltKey) ? ltKey.GetHashCode() : 0);
            }
            key = key * 31 + (_message != null ? _message.GetHashCode() : 0);
            string info;
            if (key == _infoKey && _infoText != null) info = _infoText;
            else
            {
                string reasonKey = hasButtons ? OrderAdvice.ReasonKey(routing, inContact) : null;
                string reason = reasonKey != null ? S.T(reasonKey) : null;
                if (shown != null)
                    // Two lines at most: who it is, then the one most useful extra (why buttons are off, the last message, or what it did last turn).
                    info = S.F("info.unit", shown.Name, TypeName(shown.Profile), shown.Strength.ToString("N0"), shown.Morale, StateName(shown.State)) +
                           (pending != null ? S.F("info.order", Describe(pending)) : "") +
                           (reason != null ? "\n" + reason
                            : _message.Length > 0 && shown == _selected ? "\n" + _message
                            : _lastTurnText.TryGetValue(shown.Id, out var lt) ? S.F("info.last_turn", lt) : "");
                else if (_chargeMode) info = S.T("view.charge_tap_the_enemy_to");
                else
                {
                    info = _message.Length > 0 ? _message : _mode == Mode.Deploy ? S.T("view.tap_a_formation_then_a")
                                                                                 : "Tap a formation, then a hex to move or an enemy to attack.";
                    if (unordered > 0) info += "\n" + (unordered == 1 ? S.F("info.idle_one", unordered) : S.F("info.idle_many", unordered));
                }
                if (_chargeMode && shown != null) info = S.T("view.charge_tap_the_enemy_to");
                _infoKey = key;
                _infoText = info;
            }
            float infoH = hasButtons ? btnH : bottom.height - pad;
            float textX = bottom.x + pad;
            var plateTex = shown != null ? UnitArt(shown.Profile.Id, shown.Type, ArtSet(shown.Side)) : null;
            if (plateTex != null)
            {
                // Painted unit art beside the unit's details (docs/design/unit-art-plan.md). One picture per unit type, shared by both sides.
                float ps = Mathf.Min(infoH, 64f * _ui);
                var pr = new Rect(bottom.x + pad, bottom.y + pad / 2, ps, ps);
                if (Event.current.type == EventType.Repaint)
                {
                    var oc = GUI.color; GUI.color = ArtKit.Ink;
                    GUI.DrawTexture(new Rect(pr.x - 2f, pr.y - 2f, pr.width + 4f, pr.height + 4f), Texture2D.whiteTexture);
                    GUI.color = oc;
                    GUI.DrawTexture(pr, plateTex, ScaleMode.ScaleAndCrop, false);
                }
                textX = pr.xMax + pad;
            }
            GUI.Label(new Rect(textX, bottom.y + pad / 2, bottom.xMax - buttonsW - pad * 2 - textX, infoH), info, _info);

            if (nextButton)
            {
                if (Button(new Rect(bottom.xMax - buttonsW - pad, bottom.y + pad, buttonsW, btnH), S.T("view.next_unit"), _btnSmall)) SelectNextUnordered();
                return;
            }
            if (!hasButtons) return;
            float x = bottom.x + pad;
            float y = bottom.y + btnH + pad * 1.5f;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("view.hold"), OrderAdvice.CanGiveOtherOrders(routing), _btnSmall)) Issue(Order.Hold(_selected.Id));
            x += bw + pad;
            if (_selected.Type != UnitType.Ranged)
            {
                if (ButtonIf(new Rect(x, y, bw, btnH), _chargeMode ? S.T("view.charge") : S.T("view.charge_2"), OrderAdvice.CanGiveOtherOrders(routing), _btnSmall)) _chargeMode = !_chargeMode;
                x += bw + pad;
            }
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("view.withdraw"), OrderAdvice.CanGiveOtherOrders(routing), _btnSmall)) Issue(Order.Withdraw(_selected.Id));
            x += bw + pad;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("view.rally"), OrderAdvice.CanRally(inContact), _btnSmall)) Issue(Order.Rally(_selected.Id));
            x += bw + pad;
            if (Button(new Rect(x, y, bw, btnH), S.T("view.clear"), _btnSmall)) ClearSelectedOrder();
            x += bw + pad;
            if (Button(new Rect(x, y, bw, btnH), S.T("view.cancel"), _btnSmall)) Deselect();
        }

        void DrawEndConfirm(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            int n = UnorderedCount();
            float pw = Mathf.Min(w * 0.7f, 600 * _ui), ph = btnH * 4f + pad * 5;
            var r = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
            Panel(r);
            GUI.Box(r, GUIContent.none, _box);
            GUI.Label(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, btnH * 1.6f),
                      n + (n == 1 ? " formation has" : " formations have") + " no orders and will hold. End the turn?", _banner2);
            _dontAskAgain = GUI.Toggle(new Rect(r.x + pad, r.y + pad * 2 + btnH * 1.6f, r.width - pad * 2, btnH), _dontAskAgain, _dontAskAgain ? S.T("view.x_don_t_ask_again") : S.T("view.don_t_ask_again"), _button);
            _uiRectsNext.Add(new Rect(r.x + pad + _safe.x, r.y + pad * 2 + btnH * 1.6f + _safe.y, r.width - pad * 2, btnH));
            float bw = (r.width - pad * 3) / 2f;
            if (Button(new Rect(r.x + pad, r.yMax - btnH - pad, bw, btnH), S.T("view.go_back"))) _confirmEnd = false;
            if (Button(new Rect(r.x + pad * 2 + bw, r.yMax - btnH - pad, bw, btnH), S.T("view.end_turn")))
            {
                _confirmEnd = false;
                if (_dontAskAgain)
                {
                    _warnNoOrders = false;
                    try { PlayerPrefs.SetInt("warnNoOrders", 0); } catch (Exception) { }
                }
                EndTurn();
            }
        }

        /// <summary>Video recording: no buttons or panels, only a caption saying what is happening and the final result.</summary>
        void DrawRecordingOverlay(float w, float h, float pad, float btnH)
        {
            if (_mode == Mode.Result && _result != null) { DrawResult(w, h, pad, btnH); return; }
            if (_mode == Mode.Replay && !string.IsNullOrEmpty(_banner))
            {
                var r = new Rect(w * 0.1f, h - btnH * 1.6f - pad, w * 0.8f, btnH * 1.4f);
                var oldCol = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = oldCol;
                var st = new GUIStyle(_banner2) { normal = { textColor = Color.white } };
                GUI.Label(r, _banner, st);
            }
        }

        void DrawReplayBar(Rect bottom, float pad, float btnH)
        {
            float bw = Mathf.Min(btnH * 2.3f, (bottom.width * 0.55f - pad * 4) / 4f);
            float total = bw * 4 + pad * 3;
            GUI.Label(new Rect(bottom.x + pad, bottom.y + pad / 2, bottom.width - total - pad * 3, bottom.height - pad), _banner, _info);
            float x = bottom.xMax - total - pad;
            float y = bottom.y + pad;
            if (Button(new Rect(x, y, bw, btnH), _paused ? S.T("view.play") : S.T("view.pause"), _btnSmall)) ReplayPause();
            x += bw + pad;
            if (Button(new Rect(x, y, bw, btnH), S.T("view.next"), _btnSmall)) ReplayNext();
            x += bw + pad;
            bool tight = bw < 80f * _ui;
            if (Button(new Rect(x, y, bw, btnH), tight ? S.F("replay.speed_short", Speeds[_speedIdx]) : S.F("replay.speed", Speeds[_speedIdx]), _btnSmall)) ReplaySpeed();
            x += bw + pad;
            if (Button(new Rect(x, y, bw, btnH), tight ? S.T("view.skip_short") : S.T("view.skip"), _btnSmall)) ReplaySkip();
        }

        /// <summary>Builds the summary card's sentences once, so drawing the card allocates no strings.</summary>
        void PrepareSummaryText(TurnSummary sum)
        {
            sum.Title = UnitTurn ? S.F("ut.summary_title", sum.Turn) : S.F("summary.title", sum.Turn);
            for (int s = 0; s < 2; s++)
            {
                string lost = S.F("summary.lost", _def.Sides[s].Name, sum.Lost[s].ToString("N0"));
                var bits = new List<string>();
                if (sum.Destroyed[s] > 0) bits.Add(S.F("summary.destroyed", sum.Destroyed[s]));
                if (sum.Routed[s] > 0) bits.Add(S.F("summary.routed", sum.Routed[s]));
                if (sum.Fled[s] > 0) bits.Add(S.F("summary.escaped", sum.Fled[s]));
                if (bits.Count > 0) lost += ", " + string.Join(", ", bits);
                lost += S.F("summary.broken", sum.BrokenBefore[s] / 10, sum.BrokenAfter[s] / 10, _def.BreakThreshold / 10);
                if (s == 0) sum.SideText0 = lost; else sum.SideText1 = lost;
            }
            foreach (var line in sum.Lines) line.Display = "* " + line.Text;
            sum.EnemyText = S.F("summary.enemy_move", sum.EnemyLine);
            sum.LedgerTextAll = S.F("summary.so_far", LedgerText(0), LedgerText(1));
        }

        void DrawSummary(Rect r, float pad, float btnH)
        {
            var sum = _summary;
            Panel(r);
            GUILayout.BeginArea(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2));
            if (sum.Title == null) PrepareSummaryText(sum);
            GUILayout.Label(sum.Title, _banner2);
            _sumScroll = TouchScroll(_sumScroll, "summary", Opt.ExpandH);
            GUILayout.Label(sum.SideText0, _label);
            GUILayout.Label(sum.SideText1, _label);
            GUILayout.Space(pad);
            if (sum.Lines.Count == 0) GUILayout.Label(S.T("view.nothing_decisive_happened_the_lines"), _label);
            foreach (var line in sum.Lines)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(line.Display, _small);
                if (line.HasAt && GUILayout.Button(S.T("view.show"), _btnSmall, Opt.WH(btnH * 1.3f, btnH)))
                {
                    _rig.CenterOn(HexLayout.ToWorld(line.At));
                    _rig.ZoomTo(Mathf.Min(_rig.Size, 9f));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(pad);
            GUILayout.Label(sum.EnemyText, _small);
            GUILayout.Space(pad);
            GUILayout.Label(sum.LedgerTextAll, _small);
            EndTouchScroll("summary");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UnitTurn ? S.T("ut.replay_round") : S.T("view.replay_turn"), _btnSmall, Opt.H(btnH))) ReplayLastTurn();
            if (GUILayout.Button(S.T("view.hide"), _btnSmall, Opt.H(btnH))) _summaryOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>Gunpowder profiles have their own names; the ancient ones use their class name.</summary>
        static string TypeName(UnitProfile p)
        {
            switch (p.Id)
            {
                case "musketeers": return S.T("type.musketeers");
                case "pike_shot": return S.T("type.pike_shot");
                case "artillery": return S.T("type.artillery");
                case "horse_archers": return S.T("type.horse_archers");
                case "elephants": return S.T("type.elephants");
                default: return TypeName(p.Class);
            }
        }

        static string TypeName(UnitType t)
        {
            switch (t)
            {
                case UnitType.HeavyInfantry: return S.T("view.heavy_infantry");
                case UnitType.Cavalry: return S.T("type.cavalry");
                case UnitType.Ranged: return S.T("type.ranged");
                default: return S.T("type.infantry");
            }
        }

    }
}
