using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Short-lived and persistent map effects: floating loss numbers and labels, and the markers that record where a
    /// formation was destroyed or escaped. Everything is plain meshes and TextMesh, so it costs nothing to add art later.
    /// </summary>
    public sealed class MapFx
    {
        sealed class Floater
        {
            public TextMesh Text;
            public Transform Tf;
            public Vector3 Start;
            public float Age, Life, Rise;
            public Color Color;
        }

        sealed class Marker
        {
            public GameObject Root;
            public int Turn;
        }

        readonly Transform _root;
        readonly Material _mat;
        readonly Font _font;
        readonly List<Floater> _floaters = new List<Floater>();
        readonly List<Marker> _markers = new List<Marker>();

        // Gunpowder smoke: a few pooled discs that swell and shrink away. No particles, no allocation per shot (budget: era-packs-ui.md section 4).
        sealed class Puff { public MeshFilter Mf; public Transform Tf; public Vector3 From, To; public float Age, Life, Size; public bool Live; }
        const int MaxPuffs = 12;
        readonly List<Puff> _puffs = new List<Puff>();
        Mesh _puffMesh, _dustMesh;

        /// <summary>A small smoke puff at the muzzle drifting along dir; guns make a bigger one, plus a flash of fire in front. Does nothing under Reduce motion (callers check).</summary>
        public void Smoke(Vector3 at, Vector3 dir, bool gun)
        {
            if (_puffMesh == null) _puffMesh = MeshFactory.Circle(0.5f, new Color(0.93f, 0.91f, 0.86f));
            int n = gun ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                Puff p = null;
                foreach (var q in _puffs) if (!q.Live) { p = q; break; }
                if (p == null)
                {
                    if (_puffs.Count >= MaxPuffs) return;
                    var go = MeshFactory.Create("Smoke", _root, _puffMesh, _mat, Vector3.zero);
                    p = new Puff { Tf = go.transform, Mf = go.GetComponent<MeshFilter>() };
                    _puffs.Add(p);
                }
                var side = new Vector3(-dir.y, dir.x, 0f) * (i - (n - 1) / 2f) * 0.18f;
                p.From = new Vector3(at.x, at.y, -1.2f) + dir * 0.35f * i * 0.5f + side;
                p.To = p.From + dir * (gun ? 0.9f : 0.6f) + side * 1.5f;
                p.Mf.sharedMesh = _puffMesh;
                p.Age = 0f; p.Life = gun ? 0.9f : 0.65f; p.Size = gun ? 0.75f : 0.45f; p.Live = true;
                p.Tf.gameObject.SetActive(true);
            }
        }

        /// <summary>A low tan dust cloud kicked up behind a moving horseman, drifting back along -dir. Uses the same pool as the smoke (at most 12 live).</summary>
        public void Dust(Vector3 at, Vector3 dir)
        {
            if (_dustMesh == null) _dustMesh = MeshFactory.Circle(0.5f, new Color(0.80f, 0.68f, 0.46f));
            for (int i = 0; i < 2; i++)
            {
                Puff p = null;
                foreach (var q in _puffs) if (!q.Live) { p = q; break; }
                if (p == null)
                {
                    if (_puffs.Count >= MaxPuffs) return;
                    var go = MeshFactory.Create("Smoke", _root, _dustMesh, _mat, Vector3.zero);
                    p = new Puff { Tf = go.transform, Mf = go.GetComponent<MeshFilter>() };
                    _puffs.Add(p);
                }
                var side = new Vector3(-dir.y, dir.x, 0f) * (i == 0 ? -0.12f : 0.12f);
                p.Mf.sharedMesh = _dustMesh;
                p.From = new Vector3(at.x, at.y, -0.9f) - dir * 0.2f + side;
                p.To = p.From - dir * 0.5f + side * 1.5f;
                p.Age = 0f; p.Life = 0.7f; p.Size = 0.38f; p.Live = true;
                p.Tf.gameObject.SetActive(true);
            }
        }

        void TickPuffs(float dt)
        {
            foreach (var p in _puffs)
            {
                if (!p.Live) continue;
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f) { p.Live = false; p.Tf.gameObject.SetActive(false); continue; }
                p.Tf.position = Vector3.Lerp(p.From, p.To, 1f - (1f - t) * (1f - t));
                float s = p.Size * (t < 0.35f ? Mathf.Lerp(0.3f, 1f, t / 0.35f) : Mathf.Lerp(1f, 0f, (t - 0.35f) / 0.65f));
                p.Tf.localScale = new Vector3(s, s, 1f);
            }
        }
        readonly Dictionary<Vector2Int, int> _edgeSlots = new Dictionary<Vector2Int, int>();
        Quaternion _textRotation = Quaternion.identity;

        public MapFx(Material mat, Font font)
        {
            _root = new GameObject("Effects").transform;
            _mat = mat;
            _font = font;
        }

        public void SetTextRotation(Quaternion r) => _textRotation = r;

        public static TextMesh MakeText(Transform parent, Font font, string text, float size, Color color, Vector3 localPos)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return tm;
        }

        /// <summary>A label that rises and fades over the map, e.g. "-600" over a defender or "FLANK" over an attacker.</summary>
        public void Float(Vector3 world, string text, Color color, float size = 0.11f, float life = 1.4f, float rise = 0.9f)
        {
            var tm = MakeText(_root, _font, text, size, color, Vector3.zero);
            var start = new Vector3(world.x, world.y, -1.5f);
            tm.transform.SetPositionAndRotation(start, _textRotation);
            // A dark copy behind the text keeps it readable over any terrain.
            // Four dark copies around the text make an outline that reads on parchment, grass and water alike.
            foreach (var o in new[] { new Vector2(0.04f, 0.04f), new Vector2(-0.04f, 0.04f), new Vector2(0.04f, -0.04f), new Vector2(-0.04f, -0.04f) })
            {
                var shadow = MakeText(tm.transform, _font, text, size, new Color(0.05f, 0.03f, 0.02f, 0.95f), new Vector3(o.x, o.y, 0.01f));
                shadow.name = "Outline";
            }
            _floaters.Add(new Floater { Text = tm, Tf = tm.transform, Start = start, Life = life, Rise = rise, Color = color });
        }

        public void Tick(float dt)
        {
            TickPuffs(dt);
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Age += dt;
                float t = f.Age / f.Life;
                if (t >= 1f)
                {
                    Object.Destroy(f.Tf.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }
                // Pop in, hold, then fade while rising (rise is in screen-up, which flips with the view).
                float ease = 1f - (1f - t) * (1f - t);
                f.Tf.position = f.Start + _textRotation * new Vector3(0, f.Rise * ease, 0);
                float scale = t < 0.12f ? Mathf.Lerp(0.6f, 1.15f, t / 0.12f) : t < 0.2f ? Mathf.Lerp(1.15f, 1f, (t - 0.12f) / 0.08f) : 1f;
                f.Tf.localScale = Vector3.one * scale;
                float alpha = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                var c = f.Color; c.a = alpha;
                f.Text.color = c;
            }
        }

        public void ClearFloaters()
        {
            foreach (var f in _floaters) Object.Destroy(f.Tf.gameObject);
            _floaters.Clear();
        }

        /// <summary>A fallen standard: a grey crossed disc left where a formation was destroyed. Stays for the battle.</summary>
        public void AddFallen(Vector3 world, int turn, string typeLetter)
        {
            var root = new GameObject("Fallen");
            root.transform.SetParent(_root, false);
            root.transform.position = new Vector3(world.x, world.y, -0.05f);
            MeshFactory.Create("Back", root.transform, MeshFactory.Circle(0.42f, new Color(0.15f, 0.15f, 0.15f, 0.75f)), _mat, Vector3.zero);
            MeshFactory.Create("Disc", root.transform, MeshFactory.Circle(0.36f, new Color(0.55f, 0.53f, 0.5f, 0.85f)), _mat, new Vector3(0, 0, -0.005f));
            var label = MakeText(root.transform, _font, "X", 0.11f, new Color(0.2f, 0.18f, 0.16f), new Vector3(0, 0.02f, -0.01f));
            label.transform.rotation = _textRotation;
            var t = MakeText(root.transform, _font, typeLetter, 0.045f, new Color(0.95f, 0.93f, 0.88f), Vector3.zero);
            t.transform.localPosition = _textRotation * new Vector3(0, -0.24f, 0) + new Vector3(0, 0, -0.012f);
            t.transform.rotation = _textRotation;
            _markers.Add(new Marker { Root = root, Turn = turn });
        }

        /// <summary>An "escaped" flag just beyond the map edge, pointing off the map in the direction the formation left.</summary>
        public void AddEscaped(Vector3 edgeWorld, Vector3 exitDir, int turn, string label, Color sideColor)
        {
            var key = new Vector2Int(Mathf.RoundToInt(edgeWorld.x * 2), Mathf.RoundToInt(Mathf.Sign(exitDir.y)));
            _edgeSlots.TryGetValue(key, out int slot);
            _edgeSlots[key] = slot + 1;
            var pos = edgeWorld + exitDir * (0.15f + 0.42f * slot);

            var root = new GameObject("Escaped");
            root.transform.SetParent(_root, false);
            root.transform.position = new Vector3(pos.x, pos.y, -0.05f);
            var pale = Color.Lerp(sideColor, Color.white, 0.55f);
            MeshFactory.Create("Back", root.transform, MeshFactory.Bar(1.3f, 0.36f, new Color(0.1f, 0.1f, 0.1f, 0.8f)), _mat, new Vector3(-0.65f, 0, 0));
            MeshFactory.Create("Stripe", root.transform, MeshFactory.Bar(0.12f, 0.36f, pale), _mat, new Vector3(-0.65f, 0, -0.005f));
            var tm = MakeText(root.transform, _font, label, 0.04f, pale, new Vector3(0.06f, 0, -0.01f));
            tm.transform.rotation = _textRotation;
            _markers.Add(new Marker { Root = root, Turn = turn });
        }

        /// <summary>Removes markers created on or after a turn, so a turn can be replayed without duplicates.</summary>
        public void RemoveMarkersFrom(int turn)
        {
            for (int i = _markers.Count - 1; i >= 0; i--)
                if (_markers[i].Turn >= turn) { Object.Destroy(_markers[i].Root); _markers.RemoveAt(i); }
            _edgeSlots.Clear();
            foreach (var m in _markers)
                if (m.Root.name == "Escaped")
                {
                    var p = m.Root.transform.position;
                    var key = new Vector2Int(Mathf.RoundToInt(p.x * 2), p.y > 0 ? 1 : -1);
                    _edgeSlots.TryGetValue(key, out int n);
                    _edgeSlots[key] = n + 1;
                }
        }

        public void ClearAll()
        {
            ClearFloaters();
            foreach (var m in _markers) Object.Destroy(m.Root);
            _markers.Clear();
            _edgeSlots.Clear();
        }
    }

    /// <summary>A line with an arrowhead, for order previews, enemy orders and last-turn ghost moves.</summary>
    public sealed class OrderArrow
    {
        readonly LineRenderer _line;
        readonly GameObject _head;
        readonly Mesh _headMesh;

        public OrderArrow(Transform parent, Material mat, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            _line = go.AddComponent<LineRenderer>();
            _line.sharedMaterial = mat;
            _line.positionCount = 2;
            _line.useWorldSpace = true;
            _line.numCapVertices = 2;
            _headMesh = MeshFactory.Pip(0.32f, Color.white);
            _head = MeshFactory.Create("Head", go.transform, _headMesh, mat, Vector3.zero);
            Hide();
        }

        /// <summary>Draws from a to b, stopping short of b's centre so the head does not cover the token.</summary>
        public void Show(Vector3 a, Vector3 b, Color color, float width, float z = -0.3f, float shortenEnd = 0.45f)
        {
            var dir = b - a; dir.z = 0;
            float len = dir.magnitude;
            if (len < 0.01f) { Hide(); return; }
            dir /= len;
            var start = a + dir * Mathf.Min(0.35f, len * 0.3f);
            var end = b - dir * Mathf.Min(shortenEnd, len * 0.4f);
            start.z = end.z = z;
            _line.startColor = new Color(color.r, color.g, color.b, color.a * 0.55f);
            _line.endColor = color;
            _line.startWidth = width * 0.7f;
            _line.endWidth = width;
            _line.SetPosition(0, start);
            _line.SetPosition(1, end - dir * 0.12f);
            _line.enabled = true;
            MeshFactory.SetColor(_headMesh, color);
            _head.transform.position = new Vector3(end.x, end.y, z - 0.01f);
            _head.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            _head.transform.localScale = Vector3.one * Mathf.Max(0.7f, width * 6f);
            _head.SetActive(true);
        }

        public void Hide()
        {
            _line.enabled = false;
            _head.SetActive(false);
        }

        public void Destroy() => Object.Destroy(_line.gameObject);
    }
}
