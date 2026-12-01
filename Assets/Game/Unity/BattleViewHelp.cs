using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The "How to play" page, reachable from the title screen. The words match what the rules do (checked against the core:
    /// initiative order, flank and rear attacks, rally, routing and escape, the break line). Keep it in step with the tips in
    /// BattleViewCoach.cs, which tell the same story one step at a time during the first battle.
    /// </summary>
    public sealed partial class BattleView
    {
        Vector2 _helpScroll;

        void DrawHowToPlay(float pad, float btnH)
        {
            GUILayout.Label("How to play", _title);
            _helpScroll = GUILayout.BeginScrollView(_helpScroll, GUILayout.ExpandHeight(true));

            Section("The goal",
                "Refight a real battle and be graded against the real commander. You are scored out of 100 on five things: " +
                "Objective, Casualties, Tempo, Survival and Tactical flair. The briefing for each side says what its objectives are " +
                "and what score the real commander earned.");

            Section("Each turn",
                "You give orders, then press End turn. Both armies then act, one formation at a time: cavalry first, then ranged units, " +
                "infantry and heavy infantry, with the sides taking turns. The game replays the turn step by step, and a card tells you what happened.");

            Section("Giving orders",
                "Tap one of your formations (gold, or blue if you chose the colour-blind colours), then tap a highlighted hex to move there, " +
                "or an enemy with a red ring to attack it. Charge hits harder but must be chosen first. Hold keeps a formation where it is, " +
                "and a formation with no order holds. Withdraw pulls back. Rally lets a shaken or routing formation recover, but only when no enemy is next to it.\n" +
                "With confirmation on, tap Confirm (or the same spot again) to give the order. Undo and Clear take orders back before you end the turn.");

            Section("Flanks and rear",
                "A small white triangle shows which way a formation faces. Hitting a formation from the side (flank) or from behind (rear) does more damage, " +
                "and a formation hit from behind cannot hit back. Getting round the enemy is how battles are won.");

            Section("Morale and breaking",
                "Losses and surprises wear morale down. A formation turns shaken, then routing: it runs for its own side's edge of the map, can be cut down " +
                "on the way, and escapes if it gets off the map. Enemies on three sides, or in front and behind, surround a formation and shake it further. " +
                "An army breaks when about 70% of its men are lost, routed or fled (the top bar shows both armies' share). Break theirs before yours breaks.");

            Section("Seeing the battle",
                "Drag the map to move it. Pinch, scroll the mouse wheel or use + and - to zoom; Fit shows the whole field. During the replay use Pause, Next, " +
                "Speed and Skip. Foe shows where the enemy moved last turn. Tap an enemy to see what it did.");

            GUILayout.Space(pad);
            GUILayout.EndScrollView();
            GUILayout.Space(pad / 2);
            if (GUILayout.Button("Back", _button, GUILayout.Height(btnH))) _page = MenuPage.Main;
        }

        void Section(string heading, string body)
        {
            GUILayout.Label("<b>" + heading + "</b>", _label);
            GUILayout.Label(body, _small);
            GUILayout.Space(8f * _ui);
        }
    }
}
