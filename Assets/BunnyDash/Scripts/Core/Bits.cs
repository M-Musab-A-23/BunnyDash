using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>Tiny pooled particle bursts made of little cubes: carrot crunches, dust puffs, crash debris.</summary>
    public sealed class Bits
    {
        sealed class Bit
        {
            public Transform t;
            public MeshRenderer r;
            public Vector3 v, spin;
            public float age, life, size;
        }

        const int Max = 220;
        readonly Transform root;
        readonly List<Bit> live = new List<Bit>();
        readonly Stack<Bit> free = new Stack<Bit>();

        public Bits(Transform parent) { root = Shapes.Group(parent, "Bits", Vector3.zero); }

        public void Burst(Vector3 pos, Color color, int count, float speed, float size, float life, float up = 2f, Look look = Look.Matte)
        {
            var mat = MaterialBank.Get(color, look);
            for (int n = 0; n < count; n++)
            {
                Bit b;
                if (free.Count > 0) b = free.Pop();
                else if (live.Count < Max) b = Make();
                else { b = live[0]; live.RemoveAt(0); }
                b.t.gameObject.SetActive(true);
                b.r.sharedMaterial = mat;
                b.t.position = pos + Random.insideUnitSphere * 0.2f;
                b.t.rotation = Random.rotation;
                b.v = Random.insideUnitSphere * speed + Vector3.up * up;
                b.spin = Random.insideUnitSphere * 720f;
                b.age = 0f;
                b.life = life * Random.Range(0.7f, 1.2f);
                b.size = size * Random.Range(0.6f, 1.3f);
                b.t.localScale = Vector3.one * b.size;
                live.Add(b);
            }
        }

        Bit Make()
        {
            var t = Shapes.Part(root, Shape.Cube, Vector3.zero, Vector3.one, Color.white, Look.Matte, default, false);
            return new Bit { t = t, r = t.GetComponent<MeshRenderer>() };
        }

        public void Tick(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.age += dt;
                if (b.age >= b.life) { b.t.gameObject.SetActive(false); free.Push(b); live.RemoveAt(i); continue; }
                b.v.y -= 14f * dt;
                b.v *= 1f - 1.5f * dt;
                b.t.position += b.v * dt;
                b.t.Rotate(b.spin * dt);
                b.t.localScale = Vector3.one * (b.size * (1f - b.age / b.life));
            }
        }

        public void Shift(float dz) { foreach (var b in live) b.t.position += new Vector3(0f, 0f, dz); }

        public void Clear()
        {
            foreach (var b in live) { b.t.gameObject.SetActive(false); free.Push(b); }
            live.Clear();
        }
    }
}
