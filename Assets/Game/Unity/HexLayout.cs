using BattleGame.Core.Hexes;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>Converts between core hexes and world positions. Flat-top hexes, north is +y, one unit = hex radius.</summary>
    public static class HexLayout
    {
        public const float Size = 1f;
        static readonly float Sqrt3 = Mathf.Sqrt(3f);

        public static Vector3 ToWorld(Hex h, float z = 0f) =>
            new Vector3(Size * 1.5f * h.Q, -Size * Sqrt3 * (h.R + h.Q * 0.5f), z);

        public static Hex FromWorld(Vector3 p)
        {
            float q = (2f / 3f * p.x) / Size;
            float r = (-1f / 3f * p.x + Sqrt3 / 3f * -p.y) / Size;
            return Round(q, r);
        }

        static Hex Round(float q, float r)
        {
            float s = -q - r;
            int rq = Mathf.RoundToInt(q), rr = Mathf.RoundToInt(r), rs = Mathf.RoundToInt(s);
            float dq = Mathf.Abs(rq - q), dr = Mathf.Abs(rr - r), ds = Mathf.Abs(rs - s);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            return new Hex(rq, rr);
        }

        /// <summary>World-space angle in degrees of a hex direction (0 = N = 90 degrees, then clockwise).</summary>
        public static float DirectionAngle(int direction) => 90f - 60f * direction;
    }

    /// <summary>Builds the few flat meshes the prototype needs. Colors are vertex colors, so one material serves all.</summary>
    public static class MeshFactory
    {
        public static Mesh Hexagon(float radius, Color color)
        {
            var v = new Vector3[7];
            v[0] = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * 60f * i;
                v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
            }
            var t = new int[18];
            for (int i = 0; i < 6; i++) { t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % 6 + 1; t[i * 3 + 2] = i + 1; }
            return Build(v, t, color);
        }

        public static Mesh Circle(float radius, Color color, int segments = 28)
        {
            var v = new Vector3[segments + 1];
            v[0] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
            }
            var t = new int[segments * 3];
            for (int i = 0; i < segments; i++) { t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % segments + 1; t[i * 3 + 2] = i + 1; }
            return Build(v, t, color);
        }

        /// <summary>A triangle pointing along +x, used to show facing.</summary>
        public static Mesh Pip(float size, Color color) =>
            Build(new[] { new Vector3(size, 0, 0), new Vector3(-size * 0.6f, size * 0.7f, 0), new Vector3(-size * 0.6f, -size * 0.7f, 0) },
                  new[] { 0, 2, 1 }, color);

        /// <summary>A rectangle anchored at its left edge.</summary>
        public static Mesh Bar(float width, float height, Color color) =>
            Build(new[] { new Vector3(0, -height / 2, 0), new Vector3(width, -height / 2, 0), new Vector3(width, height / 2, 0), new Vector3(0, height / 2, 0) },
                  new[] { 0, 2, 1, 0, 3, 2 }, color);

        static Mesh Build(Vector3[] v, int[] t, Color color)
        {
            var m = new Mesh { vertices = v, triangles = t };
            SetColor(m, color);
            m.RecalculateBounds();
            return m;
        }

        static Color[] _colorBuffer = new Color[8];

        /// <summary>Sets every vertex of a mesh to one colour. Uses one shared buffer (the mesh copies it), so tinting 150 hexes allocates nothing.</summary>
        public static void SetColor(Mesh m, Color color)
        {
            int n = m.vertexCount;
            if (_colorBuffer.Length < n) _colorBuffer = new Color[n];
            for (int i = 0; i < n; i++) _colorBuffer[i] = color;
            m.SetColors(_colorBuffer, 0, n);
        }

        public static GameObject Create(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
