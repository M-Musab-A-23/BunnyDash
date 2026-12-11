using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunnyDash
{
    /// <summary>Basic meshes. Cube, Sphere, Capsule and Cylinder are Unity's built-ins; Cone and Gem are faceted low-poly meshes.</summary>
    public enum Shape { Cube, Sphere, Cylinder, Capsule, Cone, Gem }

    /// <summary>
    /// Builds everything in the game out of simple shapes: one call adds a coloured part to a parent.
    /// Sizes follow Unity's primitives: cube 1x1x1, sphere diameter 1, cylinder/capsule 1 wide and 2 tall.
    /// The cone sits on its base (y 0 to 1, radius 0.5); the gem is a faceted sphere of diameter 1.
    /// </summary>
    public static class Shapes
    {
        static readonly Dictionary<Shape, Mesh> meshes = new Dictionary<Shape, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { meshes.Clear(); }

        public static Mesh Get(Shape s)
        {
            if (meshes.TryGetValue(s, out var m) && m != null) return m;
            switch (s)
            {
                case Shape.Cube: m = Builtin(PrimitiveType.Cube); break;
                case Shape.Sphere: m = Builtin(PrimitiveType.Sphere); break;
                case Shape.Cylinder: m = Builtin(PrimitiveType.Cylinder); break;
                case Shape.Capsule: m = Builtin(PrimitiveType.Capsule); break;
                case Shape.Cone: m = MakeCone(9); break;
                default: m = MakeGem(8, 5); break;
            }
            meshes[s] = m;
            return m;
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
            go.AddComponent<MeshFilter>().sharedMesh = Get(shape);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialBank.Get(color, look);
            r.shadowCastingMode = shadows && look != Look.Glass ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = look != Look.Glass;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return t;
        }

        static Mesh Builtin(PrimitiveType type)
        {
            var g = GameObject.CreatePrimitive(type);
            g.SetActive(false);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(g); else Object.DestroyImmediate(g);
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
            var m = new Mesh { name = "Bunny_" + name };
            m.vertices = verts;
            m.normals = normals;
            m.triangles = idx;
            m.RecalculateBounds();
            return m;
        }
    }
}
