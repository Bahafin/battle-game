using System.Collections.Generic;
using BattleGame.Core.Scoring;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The result screen: a clear verdict, the score as bars (each category against its weight, the total against the real
    /// commander's score), and the story of the real battle. Landscape layout: scores on the left, history and ledger on the right.
    /// </summary>
    public sealed partial class BattleView
    {
        bool _newBest;
        readonly Dictionary<string, Texture2D> _art = new Dictionary<string, Texture2D>();

        /// <summary>A painted illustration from Resources/Art (title and one per battle), or null if there is none.</summary>
        Texture2D BattleArt(string id)
        {
            if (!_art.TryGetValue(id, out var t)) _art[id] = t = Resources.Load<Texture2D>("Art/" + id);
            return t;
        }

        /// <summary>The title picture fills the screen behind the menu, under a dark veil so the parchment panel stands out.</summary>
        void DrawBackdrop(float w, float h)
        {
            var t = BattleArt("title");
            if (t == null) return;
            GUI.DrawTexture(new Rect(0, 0, w, h), t, ScaleMode.ScaleAndCrop, false);
            var old = GUI.color;
            GUI.color = new Color(0.07f, 0.04f, 0.02f, 0.38f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }
        string _shareNote = "";
        float _reviewAt = -1f;

        static string AppVersion => Application.version ?? "";

        /// <summary>Counts a normal-difficulty win and, when the policy allows, schedules the store's review prompt for a moment after the result appears.</summary>
        void NoteResultForReview()
        {
            _shareNote = "";
            _reviewAt = -1f;
            if (_result == null || RecordingOptions.Active || ShotOptions.Active || PerfActive || _cadet) return;
            bool won = _result.Winner == _result.PlayerSide;
            int wins = 0;
            string asked = "";
            try
            {
                wins = PlayerPrefs.GetInt("wins", 0) + (won ? 1 : 0);
                PlayerPrefs.SetInt("wins", wins);
                asked = PlayerPrefs.GetString("reviewAskedVersion", "");
            }
            catch (System.Exception) { }
            if (ReviewPolicy.ShouldAsk(won, wins, asked, AppVersion, false)) _reviewAt = Time.unscaledTime + 2.5f;
        }

        void UpdateReviewPrompt()
        {
            if (_reviewAt < 0f || _mode != Mode.Result || Time.unscaledTime < _reviewAt) return;
            _reviewAt = -1f;
            try { PlayerPrefs.SetString("reviewAskedVersion", AppVersion); } catch (System.Exception) { }
            Platform.Current.RequestReview();
        }

        void ShareResult()
        {
            var r = _result;
            string text = ReviewPolicy.ShareMessage(r.Score.Total, _def.Name, _def.Sides[r.PlayerSide].Name, _def.Sides[r.PlayerSide].Commander, r.Benchmark);
            Platform.Current.ShareText(text);
            _shareNote = Platform.Current.HasShareSheet ? "" : S.T("result.copied_to_the_clipboard");
        }

        void DrawBar(Rect r, float fill01, Color fill)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(0.22f, 0.15f, 0.10f, 0.35f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill01), r.height), Texture2D.whiteTexture);
            GUI.color = new Color(ArtKit.Ink.r, ArtKit.Ink.g, ArtKit.Ink.b, 0.8f);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1, r.width, 1), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawResult(float w, float h, float pad, float btnH)
        {
            var r = _result;
            var side = _def.Sides[r.PlayerSide];
            bool won = r.Winner == r.PlayerSide;
            var panel = new Rect(w * 0.04f, h * 0.03f, w * 0.92f, h * 0.94f);
            Panel(panel);
            var inner = new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4);
            GUILayout.BeginArea(inner);
            GUILayout.Label(won ? S.T("result.victory") : S.T("result.defeat"), _title);
            GUILayout.Label(S.F("result.verdict", Scorer.VerdictText(r.Verdict), r.Score.Total, side.Commander, r.Benchmark), _banner2);
            if (_session != null && _session.PlayerGeneral != null) GUILayout.Label("<b>" + S.F("gen.result_line", _session.PlayerGeneral.Name) + "</b>", _small);

            GUILayout.BeginHorizontal(Opt.ExpandH);

            // ---- left: the score
            GUILayout.BeginVertical(Opt.W(inner.width * 0.47f));
            GUILayout.Label(S.F("result.score_line", Mathf.RoundToInt(30 * _ui), r.Score.Total, r.TurnsPlayed) + (_newBest ? S.T("result.new_personal_best") : ""), _label);
            var scale = GUILayoutUtility.GetRect(1, btnH * 0.42f, GUILayout.ExpandWidth(true));
            DrawBar(scale, r.Score.Total / 100f, new Color(0.80f, 0.58f, 0.14f));
            if (Event.current.type == EventType.Repaint)
            {
                // The real commander's score as a tick on the same scale.
                float bx = scale.x + scale.width * Mathf.Clamp01(r.Benchmark / 100f);
                var old = GUI.color;
                GUI.color = ArtKit.Ink;
                GUI.DrawTexture(new Rect(bx - 2, scale.y - 4, 4, scale.height + 8), Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUILayout.Space(pad);
            foreach (var c in r.Score.Categories)
            {
                float score = c.Tenths / 10f;
                GUILayout.Label(c.Category + "  <b>" + score.ToString("0.0") + "</b> of " + c.Weight, _small);
                var bar = GUILayoutUtility.GetRect(1, btnH * 0.22f, GUILayout.ExpandWidth(true));
                DrawBar(bar, c.Weight > 0 ? score / c.Weight : 0f, new Color(0.45f, 0.58f, 0.30f));
            }
            GUILayout.EndVertical();

            GUILayout.Space(pad);

            // ---- right: what happened
            GUILayout.BeginVertical();
            _scroll = TouchScroll(_scroll, "result", Opt.ExpandH);
            GUILayout.Label(S.T("result.casualties"), _label);
            GUILayout.Label(LedgerText(0) + "\n" + LedgerText(1), _small);
            GUILayout.Space(pad);
            GUILayout.Label(S.T("result.what_actually_happened"), _label);
            GUILayout.Label(_def.HistorySummary, _small);
            EndTouchScroll("result");
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (!RecordingOptions.Active && GUILayout.Button(S.T("result.play_again"), _button, Opt.H(btnH))) { _mode = Mode.SideSelect; _scroll = Vector2.zero; }
            if (!RecordingOptions.Active && GUILayout.Button(S.T("result.share"), _button, Opt.H(btnH))) ShareResult();
            if (!RecordingOptions.Active && GUILayout.Button(S.T("result.leaderboard"), _button, Opt.H(btnH))) OpenLeaderboard(_def.Id, r.PlayerSide, Mode.Result);
            if (!RecordingOptions.Active && GUILayout.Button(S.T("result.main_menu"), _button, Opt.H(btnH))) { _mode = Mode.Title; _page = MenuPage.Main; }
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(_shareNote)) GUILayout.Label("<i>" + _shareNote + "</i>", _small);
            GUILayout.EndArea();
        }
    }
}
