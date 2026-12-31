using System.Collections;
using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The one-formation command screen for unit-turn battles (docs/design/ux-revamp.md section 9, unit-turn-plan.md stage 4). One formation acts at a time:
    /// the active one is ringed and centred, the player picks its order (preview, then Confirm), it happens at once and plays back, then the computer's
    /// formations act up to the next player slot. Undo is only the preview (before Confirm). The initiative strip is the live queue; "Auto the rest" and Fast
    /// shorten long rounds. Classic (simultaneous) battles never reach any of this: every entry point checks <see cref="UnitTurn"/>.
    /// Session call order matters: the general's ability must be chosen before StartRound; GetActor() is not a getter (it plays the AI), so its result is
    /// kept in <see cref="_actor"/> and the draw code never calls it.
    /// </summary>
    public sealed partial class BattleView
    {
        bool UnitTurn => _session != null && _session.State.UnitTurn;

        /// <summary>The player's formation whose slot it is, or null (before the round starts, during playback, in the summary).</summary>
        Formation _actor;
        /// <summary>How many of the session's RoundReports the view has already played back.</summary>
        int _seen;
        /// <summary>Slots before this are done as far as the playback has got (-1: use the session's real position).</summary>
        int _viewPos = -1, _viewCur = -1;
        bool _fastForward, _freezeQueue;
        int _utRound;
        Dictionary<string, Snap> _roundPre;
        readonly int[] _roundBroken = new int[2];
        List<QueueChip> _chips;
        int _chipKey = int.MinValue;
        string _ringId;
        string _utInfo; int _utInfoKey;

        // "One card, two modes": the catalog's unit-turn entries (CatalogEntry.IsUnitTurn, BaseId) are not cards; the briefing offers them as a mode of their base battle.
        List<CatalogEntry> _unitEntries = new List<CatalogEntry>();
        readonly Dictionary<string, string> _variantOf = new Dictionary<string, string>();   // base id -> unit-turn id
        readonly Dictionary<string, string> _baseOf = new Dictionary<string, string>();      // unit-turn id -> base id
        bool _playUnitTurn = true;   // Unit turn is the default (Heroes style); the briefing switch offers Classic

        string BaseIdOf(string id) => _baseOf.TryGetValue(id, out var b) ? b : id;

        /// <summary>A card was tapped on the battle-select screen: make its battle current, in the mode last chosen if the battle has one.</summary>
        void PickBattleCard(string baseId)
        {
            SelectBattle(_playUnitTurn && _variantOf.TryGetValue(baseId, out var v) ? v : baseId);
        }

        /// <summary>The Classic / Unit turn switch on the briefing, shown only for a battle that has a unit-turn variant.</summary>
        void DrawModeToggle(float btnH, bool portrait)
        {
            string baseId = BaseIdOf(_def.Id);
            if (!_variantOf.TryGetValue(baseId, out var variant)) return;
            bool unit = _def.Id == variant;
            bool pick = GUILayout.Toggle(unit, unit ? S.T("ut.mode_unit") : S.T("ut.mode_classic"), portrait ? _btnSmall : _button, Opt.H(btnH));
            if (pick != unit) { _playUnitTurn = pick; SelectBattle(pick ? variant : baseId); }
        }

        Dictionary<string, Snap> UtSnapshot()
        {
            var pre = new Dictionary<string, Snap>();
            foreach (var f in _session.State.Units) pre[f.Id] = Snap.Of(f);
            return pre;
        }

        void UtNoteBroken()
        {
            _brokenBefore[0] = _session.State.BrokenPermille(0);
            _brokenBefore[1] = _session.State.BrokenPermille(1);
        }

        // ------------------------------------------------------------------ the round loop

        /// <summary>Called when the battle begins and after each round summary: nobody is to act yet, the general's ability may still be chosen.</summary>
        void UtEnterRoundReady()
        {
            _actor = null;
            _viewPos = _viewCur = -1;
            _freezeQueue = false;
            _message = S.F("ut.start_hint", Mathf.Min(_session.State.Turn, _def.MaxTurns));
            Deselect(keepMessage: true);
        }

        /// <summary>The "Start round" button: opens the round and plays the computer's activations up to the player's first slot.</summary>
        void UtStartRound()
        {
            if (!UnitTurn || _mode != Mode.Command || _session.RoundStarted || _actor != null || _session.Phase != BattlePhase.Command) return;
            _summaryOpen = false; ClearGhosts();
            _abilityOpen = _abilityTargeting = false;
            _roundPre = UtSnapshot();
            _roundBroken[0] = _session.State.BrokenPermille(0); _roundBroken[1] = _session.State.BrokenPermille(1);
            _seen = 0;
            _session.StartRound();
            UtAdvance(_roundPre, withStart: true, autoRest: false);
        }

        /// <summary>Gives the active formation its order. It happens now; the computer's formations that follow are played too.</summary>
        void UtIssue(Order order)
        {
            if (_actor == null || _mode != Mode.Command) return;
            if (order.UnitId == null) order.UnitId = _actor.Id;
            var pre = UtSnapshot();
            string name = _actor.Name;
            if (!_session.TryIssueActivation(order, out var err)) { _message = err; return; }
            GameAudio.Play(SoundCue.OrderGiven);
            _message = name + ": " + Describe(order);
            ClearPreview();
            UtAdvance(pre, withStart: false, autoRest: false);
        }

        /// <summary>"Auto the rest": the computer orders every remaining player formation, then the round ends. Opens the round first if it has not started.</summary>
        void UtAutoRest()
        {
            if (!UnitTurn || _mode != Mode.Command || _session.Phase != BattlePhase.Command) return;
            bool started = _session.RoundStarted;
            Dictionary<string, Snap> pre;
            if (!started)
            {
                _roundPre = UtSnapshot();
                _roundBroken[0] = _session.State.BrokenPermille(0); _roundBroken[1] = _session.State.BrokenPermille(1);
                _seen = 0;
                pre = _roundPre;
            }
            else pre = UtSnapshot();
            _summaryOpen = false; ClearGhosts(); ClearPreview();
            _abilityOpen = _abilityTargeting = false;
            UtAdvance(pre, withStart: !started, autoRest: true);
        }

        /// <summary>
        /// After the player acted (or the round opened): find the next player slot (this plays the computer's activations), end the round when nobody is
        /// left, save, and play back everything that happened since <paramref name="pre"/> (a snapshot taken before the session was touched).
        /// </summary>
        void UtAdvance(Dictionary<string, Snap> pre, bool withStart, bool autoRest)
        {
            var s = _session;
            int round = s.State.Turn;
            UtNoteBroken();
            TurnReport end = null;
            if (autoRest) { end = s.AutoPlayRound(); _actor = null; }
            else
            {
                _actor = s.GetActor();
                if (_actor == null && s.Phase == BattlePhase.Command) end = s.EndRound();
            }

            var events = new List<BattleEvent>();
            var slots = new List<int>();
            if (withStart) foreach (var e in s.RoundStartEvents) { events.Add(e); slots.Add(-1); }
            for (int i = _seen; i < s.RoundReports.Count; i++)
                foreach (var e in s.RoundReports[i].Events) { events.Add(e); slots.Add(s.RoundReports[i].Index); }
            _seen = s.RoundReports.Count;
            int tail = 0;
            if (end != null)
            {
                tail = s.Phase == BattlePhase.Ended ? 0 : s.TurnStartEvents.Count;
                foreach (var e in end.Events) { events.Add(e); slots.Add(int.MaxValue); }
                _lastReport = UnitTurnUi.MergeRound(round, s.RoundStartEvents, s.RoundReports, end);
                _lastOrders = _lastReport.Orders;
                _lastPre = _roundPre ?? pre; _lastTail = tail; _lastTurnNum = round;
                _summary = null;
                _actor = null;
                if (_chips != null) foreach (var c in _chips) { c.Done = true; c.Current = false; }
                _freezeQueue = true;
            }
            if (s.Phase == BattlePhase.Ended) DeleteSave(); else SaveGame();

            _utRound = round;
            _summaryOpen = false;
            _mode = Mode.Replay;
            Deselect();
            _inspected = null;
            RefreshOrderBadges();
            StopReplay();
            _replay = StartCoroutine(UtPlay(events, slots, pre, tail, round, again: false));
        }

        /// <summary>Plays a list of events (a stretch of the round) from the snapshot taken before them. No orders beat: the orders were given on the spot.</summary>
        IEnumerator UtPlay(List<BattleEvent> events, List<int> slots, Dictionary<string, Snap> pre, int tail, int round, bool again)
        {
            _run = new Dictionary<string, Snap>(pre);
            _moraleShown = false;
            foreach (var kv in pre) ApplySnap(kv.Key, kv.Value);
            _fx.ClearFloaters();
            ClearPick();
            ClearActing();
            _skipAll = _fastForward;

            int mainCount = events.Count - tail;
            for (int i = 0; i < events.Count; i++)
            {
                if (i == mainCount && tail > 0)
                {
                    yield return BeatStart();
                    _banner = S.F("ut.banner.round_begins", round + 1);
                    yield return Tween(0.8f, _ => { });
                    BeatEnd();
                }
                var ev = events[i];
                int slot = slots[i];
                _viewPos = slot < 0 ? 0 : slot; _viewCur = slot < 0 || slot == int.MaxValue ? -1 : slot;
                yield return BeatStart();
                NoteActing(ev);
                yield return HandleEvent(ev, round);
                BeatEnd();
                if (_pendingBreach != null && ev.Kind == BattleEventKind.Attacked)
                {
                    var b = _pendingBreach; _pendingBreach = null;
                    yield return BeatStart();
                    yield return OpenBreach(b);
                    BeatEnd();
                }
            }
            if (_pendingBreach != null) { var b = _pendingBreach; _pendingBreach = null; yield return BeatStart(); yield return OpenBreach(b); BeatEnd(); }
            _viewPos = _viewCur = -1;
            FinishReplay(again);
        }

        /// <summary>The playback of a stretch has finished and the round goes on: ring the next formation and hand over the controls.</summary>
        void UtResumeCommand()
        {
            _mode = Mode.Command;
            _summaryOpen = false;
            _freezeQueue = false;
            GameAudio.Play(SoundCue.TurnBegins);
            RefreshOrderBadges();
            if (_actor != null)
            {
                Select(_actor); // rings it, lights its reach and centres the camera on it
            }
        }

        /// <summary>"Replay round" on the summary card: plays the whole round again from its first snapshot.</summary>
        void UtReplayRound()
        {
            if (_lastReport == null || _lastPre == null || _mode != Mode.Command) return;
            var events = _lastReport.Events;
            var slots = new List<int>(events.Count);
            for (int i = 0; i < events.Count; i++) slots.Add(int.MaxValue);
            _summaryOpen = false;
            ClearGhosts();
            _fx.RemoveMarkersFrom(_lastTurnNum);
            _utRound = _lastTurnNum;
            _mode = Mode.Replay;
            RefreshOrderBadges();
            StopReplay();
            _replay = StartCoroutine(UtPlay(events, slots, _lastPre, _lastTail, _lastTurnNum, again: true));
        }

        /// <summary>A resumed save (mid-round or between rounds): work out whose move it is without replaying anything on screen.</summary>
        void UtOnResume()
        {
            _actor = null; _viewPos = _viewCur = -1; _freezeQueue = false; _chips = null; _chipKey = int.MinValue;
            _roundPre = UtSnapshot();
            _roundBroken[0] = _session.State.BrokenPermille(0); _roundBroken[1] = _session.State.BrokenPermille(1);
            _seen = _session.RoundReports.Count;
            int round = Mathf.Min(_session.State.Turn, _def.MaxTurns);
            if (_session.RoundStarted)
            {
                _actor = _session.GetActor();
                if (_actor == null) { UtAdvance(_roundPre, withStart: false, autoRest: false); return; }
                Select(_actor);
                _message = S.F("ut.resumed", round, S.F("ut.your_move", _actor.Name));
            }
            else _message = S.F("ut.resumed", round, S.F("ut.start_hint", round));
        }

        // ------------------------------------------------------------------ main action, input

        void UtMainAction()
        {
            if (_mode != Mode.Command) return;
            if (!_session.RoundStarted && _actor == null) UtStartRound();
            else if (_actor != null) { _confirmEnd = true; _dontAskAgain = false; }
        }

        /// <summary>A tap on a friendly formation that is not the active one: say when it acts, never select it.</summary>
        void UtTapFriend(Formation unit)
        {
            if (_actor == null) return;
            if (unit == _actor) { ClearPreview(); RefreshHighlights(); return; }
            _message = S.F("ut.acts_later", unit.Name, TypeName(unit.Profile), unit.Strength.ToString("N0"));
            RefreshHighlights();
        }

        /// <summary>The ring on the formation to act pulses (steady with Reduce motion); during playback the acting formation is ringed in its side's colour.</summary>
        void UtTickRing()
        {
            if (!UnitTurn || _session == null) return;
            string want = null;
            Color col = Color.clear;
            if (_mode == Mode.Command && _actor != null)
            {
                want = _actor.Id;
                col = new Color(1f, 0.92f, 0.2f, UnitTurnUi.RingAlpha(Time.unscaledTime, _reduceMotion));
            }
            else if (_mode == Mode.Replay && _actingId != null)
            {
                want = _actingId;
                var sc = UnitToken.SideColors[_session.State.Find(_actingId)?.Side ?? 0];
                col = new Color(sc.r, sc.g, sc.b, UnitTurnUi.RingAlpha(Time.unscaledTime, _reduceMotion));
            }
            if (_ringId != null && _ringId != want && _tokens.TryGetValue(_ringId, out var old)) old.SetRing(Color.clear);
            _ringId = want;
            if (want != null && _tokens.TryGetValue(want, out var tok)) tok.SetRing(col);
        }

        // ------------------------------------------------------------------ the queue (initiative strip)

        void UtUpdateQueue()
        {
            if (_freezeQueue && _chips != null) return;
            var st = _session.State;
            int view = _viewPos >= 0 ? _viewPos : st.RoundPos;
            int cur = _mode == Mode.Replay ? _viewCur : _actor != null ? st.RoundPos : -1; // during a playback _actor is already the next one to act
            int key = UnitTurnUi.QueueKey(st, view, cur) * 8 + (int)_mode;
            if (key == _chipKey && _chips != null) return;
            _chipKey = key;
            _chips = UnitTurnUi.BuildQueue(st, view, cur);
            _orderSlots = new List<TurnSlot>(_chips.Count);
            foreach (var c in _chips) _orderSlots.Add(new TurnSlot { UnitId = c.UnitId, Side = c.Side, InitiativeClass = c.InitiativeClass });
            foreach (var kv in _tokens) kv.Value.SetOrderNumber(0, false);
            int n = 0;
            foreach (var c in _chips)
            {
                if (c.Done || !_tokens.TryGetValue(c.UnitId, out var tok)) continue;
                var f = st.Find(c.UnitId);
                tok.SetOrderNumber(++n, f != null && f.State == FormationState.Routing);
            }
        }

        /// <summary>A tick drawn from two rotated bars (no font glyph needed): done.</summary>
        void DrawTick(Rect r, Color c)
        {
            float s = r.width * 0.36f, th = Mathf.Max(2f, r.width * 0.11f);
            var e = new Vector2(r.xMax - r.width * 0.2f, r.yMax - r.height * 0.14f);
            var old = GUI.color; var m = GUI.matrix;
            for (int pass = 0; pass < 2; pass++)
            {
                GUI.color = pass == 0 ? new Color(0f, 0f, 0f, c.a) : c;
                float t = pass == 0 ? th * 1.8f : th;
                GUIUtility.RotateAroundPivot(-135f, e);
                GUI.DrawTexture(new Rect(e.x, e.y - t / 2f, s * 0.55f, t), Texture2D.whiteTexture);
                GUI.matrix = m;
                GUIUtility.RotateAroundPivot(-45f, e);
                GUI.DrawTexture(new Rect(e.x, e.y - t / 2f, s * 1.2f, t), Texture2D.whiteTexture);
                GUI.matrix = m;
            }
            GUI.color = old;
        }

        /// <summary>Two upright bars (a pause mark): this formation waited and acts later.</summary>
        void DrawWaitMark(Rect r, float a)
        {
            var old = GUI.color;
            float bw = Mathf.Max(2f, r.width * 0.1f), bh = r.height * 0.36f;
            float x = r.xMax - r.width * 0.34f, y = r.yMax - bh - r.height * 0.1f;
            GUI.color = new Color(0f, 0f, 0f, a);
            GUI.DrawTexture(new Rect(x - bw * 0.4f, y - bw * 0.4f, bw * 2.8f, bh + bw * 0.8f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(x, y, bw, bh), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + bw * 1.4f, y, bw, bh), Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ drawing

        string UtPreviewText(Order o, Formation u)
        {
            switch (o.Type)
            {
                case OrderType.Withdraw: return S.F("ut.preview_withdraw", u.Name);
                case OrderType.Rally: return S.F("ut.preview_rally", u.Name);
                default:
                    return o.Stance == OrderStance.Wait ? S.F("ut.preview_wait", u.Name)
                         : o.Stance == OrderStance.Defend ? S.F("ut.preview_defend", u.Name)
                         : S.F("ut.preview_hold", u.Name);
            }
        }

        /// <summary>Bottom band while it is the player's move (or the round has not started): who is to act, and their order buttons.</summary>
        void DrawUtBar(Rect bottom, float pad, float btnH)
        {
            var a = _actor;
            if (a == null)
            {
                GUI.Label(new Rect(bottom.x + pad, bottom.y + pad / 2, bottom.width - pad * 2, bottom.height - pad), _message, _info);
                return;
            }
            var b = UnitTurnUi.ButtonsFor(_session.State, a);
            bool routing = a.State == FormationState.Routing, contact = !b.Rally;
            int key = ((a.Id.GetHashCode() * 31 + a.Strength) * 31 + a.Morale) * 31 + (int)a.State;
            key = key * 31 + (_message != null ? _message.GetHashCode() : 0);
            key = key * 31 + (contact ? 1 : 0) + (_chargeMode ? 2 : 0);
            if (key != _utInfoKey || _utInfo == null)
            {
                _utInfoKey = key;
                string reasonKey = OrderAdvice.ReasonKey(routing, contact);
                string line2 = reasonKey != null ? S.T(reasonKey) : _chargeMode ? S.T("view.charge_tap_the_enemy_to") : _message.Length > 0 ? _message : S.T("ut.hint");
                _utInfo = S.F("info.unit", a.Name, TypeName(a.Profile), a.Strength.ToString("N0"), a.Morale, StateName(a.State)) + "\n" + line2;
            }
            // The buttons sit on the bottom edge and the two-line information takes everything above them (larger text needs more than one button's height).
            GUI.Label(new Rect(bottom.x + pad, bottom.y + pad / 2, bottom.width - pad * 3, bottom.height - btnH - pad * 2.5f), _utInfo, _info);

            int count = 4 + (b.HasCharge ? 1 : 0) + 1;     // Skip, Wait, Defend, [Charge], Withdraw, Rally
            float bw = (bottom.width - pad * (count + 1)) / count;
            float x = bottom.x + pad, y = bottom.yMax - btnH - pad;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("ut.skip"), b.Skip, _btnSmall)) TryOrder(Order.Hold(a.Id));
            x += bw + pad;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("ut.wait"), b.Wait, _btnSmall)) TryOrder(Order.Wait(a.Id));
            x += bw + pad;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("ut.defend"), b.Defend, _btnSmall)) TryOrder(Order.Defend(a.Id));
            x += bw + pad;
            if (b.HasCharge)
            {
                if (ButtonIf(new Rect(x, y, bw, btnH), _chargeMode ? S.T("view.charge") : S.T("view.charge_2"), b.Charge, _btnSmall)) { _chargeMode = !_chargeMode; ClearPreview(); }
                x += bw + pad;
            }
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("view.withdraw"), b.Withdraw, _btnSmall)) TryOrder(Order.Withdraw(a.Id));
            x += bw + pad;
            if (ButtonIf(new Rect(x, y, bw, btnH), S.T("view.rally"), b.Rally, _btnSmall)) TryOrder(Order.Rally(a.Id));
        }

        void DrawUtAutoConfirm(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            int left = 0;
            foreach (var u in _session.State.Units) if (u.Side == _session.PlayerSide && u.OnField) left++;
            float pw = Mathf.Min(w * 0.7f, 600 * _ui), ph = btnH * 3.4f + pad * 4;
            var r = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
            Panel(r);
            GUI.Box(r, GUIContent.none, _box);
            GUI.Label(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, btnH * 1.8f), S.F("ut.auto_confirm", left), _banner2);
            float bw = (r.width - pad * 3) / 2f;
            if (Button(new Rect(r.x + pad, r.yMax - btnH - pad, bw, btnH), S.T("view.go_back"))) _confirmEnd = false;
            if (Button(new Rect(r.x + pad * 2 + bw, r.yMax - btnH - pad, bw, btnH), S.T("ut.auto_rest"))) { _confirmEnd = false; UtAutoRest(); }
        }

        GUIStyle _fastStyle;

        /// <summary>The Fast toggle in the right-hand column. When on it is tinted and carries a drawn tick, so colour is not the only cue.</summary>
        void DrawFastButton(Rect r)
        {
            int size = Mathf.RoundToInt(11 * _ui * Mathf.Min(_textScale, 1.1f));
            if (_fastStyle == null || _fastStyle.fontSize != size)
            {
                _fastStyle = new GUIStyle(_btnSmall) { fontSize = size };
                _fastStyle.padding = new RectOffset(0, 0, 0, 0);
            }
            var old = GUI.color;
            if (_fastForward) GUI.color = new Color(1f, 0.95f, 0.5f);
            if (Button(r, S.T("ut.fast"), _fastStyle))
            {
                _fastForward = !_fastForward;
                if (_fastForward && _mode == Mode.Replay) _skipAll = true;
            }
            GUI.color = old;
            if (_fastForward && Event.current.type == EventType.Repaint) DrawTick(new Rect(r.x, r.y - r.height * 0.1f, r.width, r.height), Color.white);
        }
    }
}
