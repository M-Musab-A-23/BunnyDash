using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunnyDash
{
    /// <summary>Basic meshes: smooth spheres, capsules and bevelled cylinders, rounded boxes, and faceted cones and gems.</summary>
    public enum Shape { Cube, Sphere, Cylinder, Capsule, Cone, Gem }

    /// <summary>
    /// Builds everything in the game out of simple shapes: one call adds a coloured part to a parent.
    /// Sizes follow Unity's primitives: cube 1x1x1, sphere diameter 1, cylinder/capsule 1 wide and 2 tall.
    /// The cone sits on its base (y 0 to 1, radius 0.5); the gem is a faceted sphere of diameter 1.
    /// </summary>
    public static class Shapes
    {
        static readonly Dictionary<Shape, Mesh> meshes = new Dictionary<Shape, Mesh>();
        static readonly Dictionary<Vector3Int, Mesh> boxes = new Dictionary<Vector3Int, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { meshes.Clear(); boxes.Clear(); }

        public static Mesh Get(Shape s)
        {
            if (meshes.TryGetValue(s, out var m) && m != null) return m;
            switch (s)
            {
                case Shape.Cube: m = MakeBox(Vector3.one, 0f); break;
                case Shape.Sphere: m = MakeSphere(20, 14, 0f); break;
                case Shape.Capsule: m = MakeSphere(16, 14, 0.5f); break;
                case Shape.Cylinder: m = MakeCylinder(18); break;
                case Shape.Cone: m = MakeCone(9); break;
                default: m = MakeGem(8, 5); break;
            }
            meshes[s] = m;
            return m;
        }

        /// <summary>A box of the given size with soft edges (built at full size, so the bevel is never stretched).</summary>
        static Mesh RoundedBox(Vector3 size)
        {
            var key = Vector3Int.RoundToInt(size * 1000f);
            if (boxes.TryGetValue(key, out var m) && m != null) return m;
            float radius = Mathf.Min(0.11f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.3f);
            return boxes[key] = MakeBox(size, radius);
        }

        public static Transform Group(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        public static Transform Part(Transform parent, Shape shape, Vector3 pos, Vector3 scale, Color color,
                                     Look look = Look.Matte, Vector3 euler = default, bool shadows = true)
        {
            var go = new GameObject(shape.ToString());
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = euler;
            t.localScale = scale;
            var size = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            // small and medium boxes get rounded edges; the long ground strips stay plain
            if (shape == Shape.Cube && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= 8f)
            {
                go.AddComponent<MeshFilter>().sharedMesh = RoundedBox(size);
                t.localScale = Vector3.one;
            }
            else go.AddComponent<MeshFilter>().sharedMesh = Get(shape);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialBank.Get(color, look, Mathf.Max(size.x, Mathf.Max(size.y, size.z)) >= 0.2f);
            r.shadowCastingMode = shadows && look != Look.Glass ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = look != Look.Glass;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return t;
        }

        static Mesh MakeBox(Vector3 size, float radius)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            Vector3 half = size * 0.5f, core = half - Vector3.one * radius;
            float[] Steps(float h)
            {
                if (radius <= 0f) return new[] { -h, h };
                return new[] { -h, -h + radius * 0.3f, -h + radius, h - radius, h - radius * 0.3f, h };
            }
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int u = (axis + 1) % 3, w = (axis + 2) % 3;
                    float[] us = Steps(half[u]), ws = Steps(half[w]);
                    int start = verts.Count;
                    foreach (var b in ws)
                        foreach (var c in us)
                        {
                            Vector3 p = Vector3.zero;
                            p[axis] = side * half[axis]; p[u] = c; p[w] = b;
                            var inner = new Vector3(Mathf.Clamp(p.x, -core.x, core.x), Mathf.Clamp(p.y, -core.y, core.y), Mathf.Clamp(p.z, -core.z, core.z));
                            Vector3 face = Vector3.zero; face[axis] = side;
                            Vector3 n = radius > 0f ? (p - inner).normalized : face;
                            verts.Add(radius > 0f ? inner + n * radius : p);
                            normals.Add(n);
                        }
                    for (int y = 0; y < ws.Length - 1; y++)
                        for (int x = 0; x < us.Length - 1; x++)
                        {
                            int i0 = start + y * us.Length + x, i1 = i0 + 1, i2 = i0 + us.Length, i3 = i2 + 1;
                            if (side > 0) { tris.Add(i0); tris.Add(i1); tris.Add(i3); tris.Add(i0); tris.Add(i3); tris.Add(i2); }
                            else { tris.Add(i0); tris.Add(i3); tris.Add(i1); tris.Add(i0); tris.Add(i2); tris.Add(i3); }
                        }
                }
            return Build("Box", verts, normals, tris);
        }

        /// <summary>A unit sphere (diameter 1), or a capsule when the two halves are pushed apart by <paramref name="stretch"/>.</summary>
        static Mesh MakeSphere(int lon, int lat, float stretch)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j <= lat; j++)
            {
                float th = j * Mathf.PI / lat;
                for (int i = 0; i <= lon; i++)
                {
                    float ph = i * Mathf.PI * 2f / lon;
                    var n = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    verts.Add(n * 0.5f + Vector3.up * (j * 2 < lat ? stretch : j * 2 > lat ? -stretch : 0f));
                    normals.Add(n);
                }
            }
            Stitch(tris, lon, lat);
            return Build(stretch > 0f ? "Capsule" : "Sphere", verts, normals, tris);
        }

        /// <summary>Radius 0.5, height 2 (like Unity's), with a small bevel on both rims.</summary>
        static Mesh MakeCylinder(int lon)
        {
            // radius, height, normal radius part, normal up part
            var profile = new[]
            {
                new Vector4(0f, 1f, 0f, 1f), new Vector4(0.45f, 1f, 0f, 1f), new Vector4(0.5f, 0.9f, 1f, 0f),
                new Vector4(0.5f, -0.9f, 1f, 0f), new Vector4(0.45f, -1f, 0f, -1f), new Vector4(0f, -1f, 0f, -1f),
            };
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            foreach (var p in profile)
                for (int i = 0; i <= lon; i++)
                {
                    float ph = i * Mathf.PI * 2f / lon, c = Mathf.Cos(ph), s = Mathf.Sin(ph);
                    verts.Add(new Vector3(c * p.x, p.y, s * p.x));
                    normals.Add(new Vector3(c * p.z, p.w, s * p.z));
                }
            Stitch(tris, lon, profile.Length - 1);
            return Build("Cylinder", verts, normals, tris);
        }

        /// <summary>Joins rings of lon+1 vertices, listed from the top down, into outward-facing triangles.</summary>
        static void Stitch(List<int> tris, int lon, int rings)
        {
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i, b = a + 1, c = a + lon + 1, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
        }

        /// <summary>Creates the mesh and stores, in UV set 2, the normal averaged over all vertices sharing a position.</summary>
        static Mesh Build(string name, List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < verts.Count; i++)
            {
                var k = Vector3Int.RoundToInt(verts[i] * 2000f);
                sum.TryGetValue(k, out var n);
                sum[k] = n + normals[i];
            }
            var smooth = new List<Vector3>(verts.Count);
            foreach (var v in verts) smooth.Add(sum[Vector3Int.RoundToInt(v * 2000f)].normalized);
            var m = new Mesh { name = "Bunny_" + name };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(2, smooth);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh MakeCone(int sides)
        {
            var tris = new List<Vector3>();
            Vector3 apex = new Vector3(0f, 1f, 0f), centre = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                tris.Add(p0); tris.Add(apex); tris.Add(p1);
                tris.Add(p0); tris.Add(p1); tris.Add(centre);
            }
            return Flat("Cone", tris);
        }

        static Mesh MakeGem(int lon, int lat)
        {
            var tris = new List<Vector3>();
            Vector3 P(int i, int j)
            {
                float th = j * Mathf.PI / lat, ph = i * Mathf.PI * 2f / lon + (j % 2) * Mathf.PI / lon;
                return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * 0.5f;
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), c = P(i, j + 1), d = P(i + 1, j + 1);
                    if (j > 0) { tris.Add(a); tris.Add(b); tris.Add(c); }
                    if (j < lat - 1) { tris.Add(b); tris.Add(d); tris.Add(c); }
                }
            return Flat("Gem", tris);
        }

        /// <summary>Turns a triangle soup into a mesh with one normal per face (the faceted low-poly look).</summary>
        static Mesh Flat(string name, List<Vector3> tris)
        {
            var verts = new Vector3[tris.Count];
            var normals = new Vector3[tris.Count];
            var idx = new int[tris.Count];
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                // make every face point outwards from the centre
                if (Vector3.Dot(n, (a + b + c) / 3f - new Vector3(0f, 0.25f, 0f) * (name == "Cone" ? 1f : 0f)) < 0f) { var t = b; b = c; c = t; n = -n; }
                verts[i] = a; verts[i + 1] = b; verts[i + 2] = c;
                normals[i] = normals[i + 1] = normals[i + 2] = n;
                idx[i] = i; idx[i + 1] = i + 1; idx[i + 2] = i + 2;
            }
            return Build(name, new List<Vector3>(verts), new List<Vector3>(normals), new List<int>(idx));
        }
    }
}
