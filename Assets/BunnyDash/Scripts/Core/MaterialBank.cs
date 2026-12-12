using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>How a surface is shaded.</summary>
    public enum Look { Matte, Shiny, Glow, Glass }

    /// <summary>
    /// Hands out one shared material per colour and look, using the game's own shaders in Resources/Shaders.
    /// Sharing keeps the SRP batcher happy.
    /// </summary>
    public static class MaterialBank
    {
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static Shader toon, glass;

        /// <summary>Set while building ground and far scenery: no ink outline and no fading.</summary>
        public static bool Flat;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_Emission");
        static readonly int Rim = Shader.PropertyToID("_Rim");
        static readonly int Gloss = Shader.PropertyToID("_Gloss");
        static readonly int Outline = Shader.PropertyToID("_Outline");
        static readonly int Fade = Shader.PropertyToID("_Fade");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); toon = glass = null; Flat = false; }

        /// <param name="outline">False for tiny details, where an ink line would swallow the part.</param>
        public static Material Get(Color color, Look look = Look.Matte, bool outline = true)
        {
            bool flat = Flat;
            if (flat) outline = false;
            Color32 c = color;
            long key = (flat ? 1L << 41 : 0L) | (outline ? 1L << 40 : 0L) | ((long)look << 32)
                     | ((long)c.r << 24) | ((long)c.g << 16) | ((long)c.b << 8) | c.a;
            if (cache.TryGetValue(key, out var m) && m != null) return m;

            if (toon == null) toon = Resources.Load<Shader>("Shaders/Toon");
            if (glass == null) glass = Resources.Load<Shader>("Shaders/Glass");
            m = new Material(look == Look.Glass ? glass : toon) { name = "Bunny_" + look + "_" + ColorUtility.ToHtmlStringRGBA(color) };
            m.SetColor(BaseColor, color);
            if (look != Look.Glass)
            {
                m.SetFloat(Rim, flat ? 0.08f : look == Look.Shiny ? 0.7f : 0.35f);
                m.SetFloat(Gloss, look == Look.Shiny ? 0.7f : 0f);
                m.SetFloat(Outline, outline ? 0.022f : 0f);
                m.SetFloat(Fade, flat ? 0f : 1f);
                m.SetShaderPassEnabled("SRPDefaultUnlit", outline);
                if (look == Look.Glow)
                {
                    m.SetColor(BaseColor, color * 0.55f);
                    var glow = color.linear * 1.25f;
                    m.SetVector(Emission, new Vector4(glow.r, glow.g, glow.b, 1f));
                }
            }
            cache[key] = m;
            return m;
        }
    }
}
