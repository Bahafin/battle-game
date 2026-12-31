using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The on-map token for one formation: a coloured disc (player) or hexagon-outlined disc (enemy), a type letter,
    /// a facing pip, a strength bar and a state label. The replay drives it step by step through the Show* methods;
    /// Sync snaps it to the formation's real state.
    /// </summary>
    public sealed class UnitToken
    {
        public readonly string Id;
        public readonly GameObject Root;
        readonly Transform _body;
        readonly Transform _labelGroup;
        readonly Transform _pip;
        readonly Mesh _bodyMesh;
        readonly Mesh _ring;
        TextMesh _orderText, _orderShadow, _badgeText, _badgeShadow;
        readonly Transform _barFill;
        readonly Mesh _barFillMesh;
        readonly TextMesh _label;
        readonly MeshRenderer _iconRenderer;
        readonly MeshRenderer _badge;
        readonly TextMesh _state;
        readonly TextMesh _stateShadow;
        readonly TextMesh _stateShadow2;
        readonly Color _sideColor;

        Vector3 _from, _to;

        public const float BodyRadius = 0.6f;
        const float BarWidth = 0.9f;

        public static readonly Color[] SideColors = { new Color(0.86f, 0.64f, 0.16f), new Color(0.74f, 0.16f, 0.16f) };

        /// <summary>
        /// Switches the two side colours to blue and orange, a pair people with red-green colour blindness can tell apart
        /// (they also differ strongly in lightness). Tokens made after the call use it; shape (round or hexagonal rim) is the
        /// second cue in either palette.
        /// </summary>
        public static void SetColourBlindPalette(bool on)
        {
            SideColors[0] = on ? new Color(0.96f, 0.62f, 0.10f) : new Color(0.86f, 0.64f, 0.16f);
            SideColors[1] = on ? new Color(0.14f, 0.38f, 0.78f) : new Color(0.74f, 0.16f, 0.16f);
        }

        public UnitToken(Formation f, Transform parent, Material mat, Font font, bool enemy)
        {
            Id = f.Id;
            _sideColor = SideColors[f.Side];
            Root = new GameObject("Unit " + f.Id);
            Root.transform.SetParent(parent, false);

            // A soft shadow under the counter gives it weight; it stays on the board while the body lunges.
            MeshFactory.Create("Shadow", Root.transform, ArtKit.TexturedCircle(BodyRadius + 0.06f, new Color(0.08f, 0.05f, 0.02f, 0.38f)), ArtKit.ShadowMaterial(), new Vector3(0.07f, -0.09f, 0.04f));

            _body = new GameObject("Body").transform;
            _body.SetParent(Root.transform, false);

            _ring = MeshFactory.Circle(BodyRadius + 0.16f, Color.clear);
            MeshFactory.Create("Ring", _body, _ring, mat, new Vector3(0, 0, 0.02f));
            // Shape is a second cue next to colour (colour-blind rule): friends are round, enemies have a hexagonal rim.
            var outline = enemy ? MeshFactory.Circle(BodyRadius + 0.09f, new Color(0.08f, 0.06f, 0.06f), 6)
                                : MeshFactory.Circle(BodyRadius + 0.05f, new Color(0.1f, 0.1f, 0.1f));
            MeshFactory.Create("Outline", _body, outline, mat, new Vector3(0, 0, 0.01f));
            // A wooden counter: the shared counter texture tinted by the side colour.
            _bodyMesh = ArtKit.TexturedCircle(BodyRadius, _sideColor);
            MeshFactory.Create("Disc", _body, _bodyMesh, ArtKit.CounterMaterial(), Vector3.zero);

            var pipPivot = new GameObject("Facing").transform;
            pipPivot.SetParent(_body, false);
            MeshFactory.Create("Pip", pipPivot, MeshFactory.Pip(0.16f, Color.white), mat, new Vector3(BodyRadius - 0.12f, 0, -0.01f));
            _pip = pipPivot;

            // Label, bar and state counter-rotate with the camera so they stay upright when the map is flipped.
            _labelGroup = new GameObject("Labels").transform;
            _labelGroup.SetParent(_body, false);

            // Vector unit icon (shield, sword, horseshoe, arrow); the "!" label shows instead while routing.
            // A light painted plate under the icon, rimmed in ink, so the dark icon reads on any side colour and in colour-blind mode.
            MeshFactory.Create("Plate rim", _labelGroup, MeshFactory.Circle(0.455f, new Color(0.17f, 0.11f, 0.07f)), mat, new Vector3(0, 0.06f, -0.005f));
            MeshFactory.Create("Plate", _labelGroup, MeshFactory.Circle(0.425f, new Color(0.93f, 0.88f, 0.75f)), mat, new Vector3(0, 0.06f, -0.01f));
            _iconRenderer = MeshFactory.Create("Icon", _labelGroup, ArtKit.QuadMesh(Rect.MinMaxRect(-0.52f, -0.52f, 0.52f, 0.52f), Color.white), ArtKit.IconMaterial(f.Profile, true), new Vector3(0, 0.06f, -0.02f)).GetComponent<MeshRenderer>();
            // Act-order number, top left (docs/design/turn-order.md); a dark copy behind keeps it readable on any side colour.
            _orderShadow = MapFx.MakeText(_labelGroup, font, "", 0.085f, new Color(0.05f, 0.03f, 0.02f, 0.95f), new Vector3(-0.5f, 0.5f, -0.05f));
            _orderText = MapFx.MakeText(_labelGroup, font, "", 0.085f, Color.white, new Vector3(-0.52f, 0.52f, -0.06f));
            _badgeShadow = MapFx.MakeText(_labelGroup, font, "", 0.065f, new Color(0.05f, 0.03f, 0.02f, 0.95f), new Vector3(0.03f, -0.57f, -0.05f));
            _badgeText = MapFx.MakeText(_labelGroup, font, "", 0.065f, new Color(1f, 0.95f, 0.6f), new Vector3(0f, -0.54f, -0.06f));
            _label = MapFx.MakeText(_labelGroup, font, "!", 0.12f, Color.white, new Vector3(0, 0.05f, -0.03f));
            _label.gameObject.SetActive(false);
            // Pending-order badge, top right of the counter (upright with the labels).
            _badge = MeshFactory.Create("Order badge", _labelGroup, ArtKit.QuadMesh(Rect.MinMaxRect(-0.36f, -0.36f, 0.36f, 0.36f), Color.white), ArtKit.OrderBadgeMaterial(OrderType.Move), new Vector3(0.55f, 0.52f, -0.06f)).GetComponent<MeshRenderer>();
            _badge.enabled = false;

            MeshFactory.Create("BarBack", _labelGroup, MeshFactory.Bar(BarWidth, 0.14f, new Color(0, 0, 0, 0.75f)), mat, new Vector3(-BarWidth / 2, -0.38f, -0.02f));
            _barFillMesh = MeshFactory.Bar(BarWidth, 0.09f, new Color(0.3f, 0.9f, 0.35f));
            _barFill = MeshFactory.Create("BarFill", _labelGroup, _barFillMesh, mat, new Vector3(-BarWidth / 2, -0.38f, -0.03f)).transform;

            _stateShadow = MapFx.MakeText(_labelGroup, font, "", 0.07f, new Color(0.05f, 0.03f, 0.02f, 0.95f), new Vector3(0.05f, 0.77f, -0.03f));
            _stateShadow2 = MapFx.MakeText(_labelGroup, font, "", 0.07f, new Color(0.05f, 0.03f, 0.02f, 0.95f), new Vector3(-0.05f, 0.87f, -0.03f));
            _state = MapFx.MakeText(_labelGroup, font, "", 0.07f, Color.white, new Vector3(0, 0.82f, -0.04f));

            _from = _to = HexLayout.ToWorld(f.Position, -0.1f);
            Root.transform.position = _to;
        }

        public static string Letter(UnitType t)
        {
            switch (t)
            {
                case UnitType.HeavyInfantry: return "H";
                case UnitType.Cavalry: return "C";
                case UnitType.Ranged: return "R";
                default: return "I";
            }
        }

        /// <summary>Fallback letter for a profile without its own icon (null for the ancient profiles, which have icons).</summary>
        public static string ProfileGlyph(UnitProfile p)
        {
            switch (p.Id)
            {
                case "musketeers": return "M";
                case "pike_shot": return "P";
                case "artillery": return "A";
                case "horse_archers": return "K";
                case "elephants": return "E";
                default: return null;
            }
        }

        public Vector3 Position
        {
            get => Root.transform.position;
            set => Root.transform.position = new Vector3(value.x, value.y, -0.1f);
        }

        /// <summary>Snaps colours, bar, facing and position to the formation's real state.</summary>
        public void Sync(Formation f, Quaternion uiRotation, bool snap)
        {
            Root.SetActive(f.OnField);
            _body.localPosition = Vector3.zero;
            _body.localScale = Vector3.one;
            _from = snap ? HexLayout.ToWorld(f.Position, -0.1f) : Root.transform.position;
            _to = HexLayout.ToWorld(f.Position, -0.1f);
            if (snap) Root.transform.position = _to;
            SetFacing(f.Facing);
            _labelGroup.rotation = uiRotation;
            ShowState(f.State);
            ShowStrength(f.Strength, f.StartStrength);
        }

        /// <summary>Shows the badge for a pending order, or hides it when the formation has none.</summary>
        public void SetOrderBadge(OrderType? type)
        {
            if (type == null) { _badge.enabled = false; return; }
            _badge.sharedMaterial = ArtKit.OrderBadgeMaterial(type.Value);
            _badge.enabled = true;
        }

        public void SetUiRotation(Quaternion r) => _labelGroup.rotation = r;

        public void SetFacing(int direction) => _pip.localRotation = Quaternion.Euler(0, 0, HexLayout.DirectionAngle(direction));

        public void FaceTowards(Vector3 worldDir)
        {
            if (worldDir.sqrMagnitude < 0.0001f) return;
            _pip.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(worldDir.y, worldDir.x) * Mathf.Rad2Deg);
        }

        public void ShowStrength(int strength, int start)
        {
            float frac = start > 0 ? Mathf.Clamp01((float)strength / start) : 0f;
            _barFill.localScale = new Vector3(Mathf.Max(0.001f, frac), 1, 1);
            var c = frac > 0.6f ? new Color(0.3f, 0.9f, 0.35f) : frac > 0.3f ? new Color(0.95f, 0.8f, 0.2f) : new Color(0.95f, 0.3f, 0.2f);
            MeshFactory.SetColor(_barFillMesh, c);
        }

        public void ShowState(FormationState s)
        {
            Color body = _sideColor;
            string text = "";
            Color tc = Color.white;
            if (s == FormationState.Shaken) { body = Color.Lerp(_sideColor, Color.gray, 0.45f); text = S.T("token.shaken"); tc = new Color(1f, 0.85f, 0.25f); }
            if (s == FormationState.Routing) { body = Color.Lerp(_sideColor, Color.white, 0.6f); text = S.T("token.routing"); tc = Color.white; }
            if (s == FormationState.Destroyed) body = new Color(0.45f, 0.43f, 0.4f);
            MeshFactory.SetColor(_bodyMesh, body);
            _state.text = text;
            _state.color = tc;
            _stateShadow.text = text;
            _stateShadow2.text = text;
            bool routing = s == FormationState.Routing;
            _label.gameObject.SetActive(routing);
            _iconRenderer.enabled = !routing;
        }


        /// <summary>Offsets the body from the token's hex without moving the token (lunges and shakes).</summary>
        public void SetBodyOffset(Vector3 offset) => _body.localPosition = new Vector3(offset.x, offset.y, 0);

        public void SetBodyScale(float s) => _body.localScale = Vector3.one * s;

        public void Animate(float t) => Root.transform.position = Vector3.Lerp(_from, _to, Mathf.SmoothStep(0, 1, t));

        /// <summary>Selection and target rings: yellow = selected, red = can be attacked, clear = none.</summary>
        public void SetRing(Color c) => MeshFactory.SetColor(_ring, c);

        /// <summary>A short badge under the counter: "SQUARE", or "Held to T3" for a locked unit. Empty hides it.</summary>
        public void SetBadge(string text)
        {
            if (_badgeText.text == text) return;
            _badgeText.text = text; _badgeShadow.text = text;
        }

        /// <summary>The number of this formation in the turn's act order (0 hides it). A routing formation's number is dimmed.</summary>
        public void SetOrderNumber(int n, bool dim)
        {
            string t = n > 0 ? n.ToString() : "";
            _orderText.text = t; _orderShadow.text = t;
            _orderText.color = dim ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        }

        /// <summary>While this formation is acting during the replay, its number turns yellow and pulses.</summary>
        public void SetActing(bool on, float time)
        {
            _orderText.color = on ? new Color(1f, 0.92f, 0.3f) : Color.white;
            float s = on ? 1.5f + 0.35f * Mathf.Sin(time * 8f) : 1f;
            _orderText.transform.localScale = Vector3.one * s;
            _orderShadow.transform.localScale = Vector3.one * s;
        }
    }
}
