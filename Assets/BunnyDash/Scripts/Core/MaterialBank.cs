using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>How a surface is shaded.</summary>
    public enum Look { Matte, Shiny, Glow, Glass }

    /// <summary>
    /// Hands out one shared material per colour and look, cloned from the template materials in
    /// Resources/Mats (created by the Bunny Dash menu). Sharing keeps the SRP batcher happy.
    /// </summary>
    public static class MaterialBank
    {
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static Material lit, glow, glass;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); lit = glow = glass = null; }

        public static Material Get(Color color, Look look = Look.Matte)
        {
            Color32 c = color;
            long key = ((long)look << 32) | ((long)c.r << 24) | ((long)c.g << 16) | ((long)c.b << 8) | c.a;
            if (cache.TryGetValue(key, out var m) && m != null) return m;

            m = new Material(Template(look)) { name = "Bunny_" + look + "_" + ColorUtility.ToHtmlStringRGBA(color) };
            m.SetColor(BaseColor, color);
            switch (look)
            {
                case Look.Matte: m.SetFloat(Smoothness, 0.18f); m.SetFloat(Metallic, 0f); break;
                case Look.Shiny: m.SetFloat(Smoothness, 0.72f); m.SetFloat(Metallic, 0.35f); break;
                case Look.Glow:
                    m.SetFloat(Smoothness, 0.3f);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor(Emission, new Color(color.r, color.g, color.b) * 2.4f);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    break;
                case Look.Glass: m.SetFloat(Smoothness, 0.9f); break;
            }
            m.enableInstancing = true;
            cache[key] = m;
            return m;
        }

        static Material Template(Look look)
        {
            switch (look)
            {
                case Look.Glow:
                    if (glow == null) glow = Load("Mats/LitGlow");
                    return glow;
                case Look.Glass:
                    if (glass == null) glass = Load("Mats/Glass");
                    return glass;
                default:
                    if (lit == null) lit = Load("Mats/Lit");
                    return lit;
            }
        }

        static Material Load(string path)
        {
            var t = Resources.Load<Material>(path);
            if (t != null) return t;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            return new Material(sh);
        }
    }
}
