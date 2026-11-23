using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>The on-map token for one formation: a colored disc, a type letter, a facing pip and a strength bar.</summary>
    public sealed class UnitToken
    {
        public readonly string Id;
        public readonly GameObject Root;
        readonly Transform _labelGroup;
        readonly Transform _pip;
        readonly Mesh _body;
        readonly Mesh _ring;
        readonly Transform _barFill;
        readonly TextMesh _label;
        readonly Color _sideColor;

        Vector3 _from, _to;

        const float BodyRadius = 0.6f;
        const float BarWidth = 0.9f;

        public static readonly Color[] SideColors = { new Color(0.86f, 0.64f, 0.16f), new Color(0.74f, 0.16f, 0.16f) };

        public UnitToken(Formation f, Transform parent, Material mat, Font font)
        {
            Id = f.Id;
            _sideColor = SideColors[f.Side];
            Root = new GameObject("Unit " + f.Id);
            Root.transform.SetParent(parent, false);

            _ring = MeshFactory.Circle(BodyRadius + 0.14f, Color.clear);
            MeshFactory.Create("Ring", Root.transform, _ring, mat, new Vector3(0, 0, 0.02f));
            MeshFactory.Create("Outline", Root.transform, MeshFactory.Circle(BodyRadius + 0.05f, new Color(0.1f, 0.1f, 0.1f)), mat, new Vector3(0, 0, 0.01f));
            _body = MeshFactory.Circle(BodyRadius, _sideColor);
            MeshFactory.Create("Body", Root.transform, _body, mat, Vector3.zero);

            var pipPivot = new GameObject("Facing").transform;
            pipPivot.SetParent(Root.transform, false);
            MeshFactory.Create("Pip", pipPivot, MeshFactory.Pip(0.16f, Color.white), mat, new Vector3(BodyRadius - 0.12f, 0, -0.01f));
            _pip = pipPivot;

            // Label and bar counter-rotate with the camera so they stay upright when the map is flipped.
            _labelGroup = new GameObject("Labels").transform;
            _labelGroup.SetParent(Root.transform, false);

            var labelGo = new GameObject("Type");
            labelGo.transform.SetParent(_labelGroup, false);
            labelGo.transform.localPosition = new Vector3(0, 0.05f, -0.02f);
            _label = labelGo.AddComponent<TextMesh>();
            _label.font = font;
            _label.fontSize = 64;
            _label.characterSize = 0.09f;
            _label.anchor = TextAnchor.MiddleCenter;
            _label.alignment = TextAlignment.Center;
            _label.color = Color.white;
            _label.text = Letter(f.Type);
            labelGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;

            MeshFactory.Create("BarBack", _labelGroup, MeshFactory.Bar(BarWidth, 0.12f, new Color(0, 0, 0, 0.7f)), mat, new Vector3(-BarWidth / 2, -0.38f, -0.02f));
            _barFill = MeshFactory.Create("BarFill", _labelGroup, MeshFactory.Bar(BarWidth, 0.08f, new Color(0.3f, 0.9f, 0.35f)), mat, new Vector3(-BarWidth / 2, -0.38f, -0.03f)).transform;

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

        /// <summary>Updates colors, bar and facing from the formation, and sets where to animate to.</summary>
        public void Sync(Formation f, Quaternion uiRotation, bool snap)
        {
            Root.SetActive(f.OnField);
            _from = snap ? HexLayout.ToWorld(f.Position, -0.1f) : Root.transform.position;
            _to = HexLayout.ToWorld(f.Position, -0.1f);
            if (snap) Root.transform.position = _to;

            _pip.localRotation = Quaternion.Euler(0, 0, HexLayout.DirectionAngle(f.Facing));
            _labelGroup.rotation = uiRotation;

            Color body = _sideColor;
            if (f.State == FormationState.Shaken) body = Color.Lerp(_sideColor, Color.gray, 0.45f);
            if (f.State == FormationState.Routing) body = Color.Lerp(_sideColor, Color.white, 0.6f);
            MeshFactory.SetColor(_body, body);
            _label.text = f.State == FormationState.Routing ? "!" : Letter(f.Type);

            float frac = f.StartStrength > 0 ? Mathf.Clamp01((float)f.Strength / f.StartStrength) : 0f;
            _barFill.localScale = new Vector3(Mathf.Max(0.001f, frac), 1, 1);
        }

        public void Animate(float t) => Root.transform.position = Vector3.Lerp(_from, _to, Mathf.SmoothStep(0, 1, t));

        /// <summary>Selection and target rings: yellow = selected, red = can be attacked, clear = none.</summary>
        public void SetRing(Color c) => MeshFactory.SetColor(_ring, c);
    }
}
