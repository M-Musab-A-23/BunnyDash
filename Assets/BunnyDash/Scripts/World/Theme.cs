using UnityEngine;

namespace BunnyDash
{
    public enum Scenery { Meadow, Autumn, Snow, Cavern }

    /// <summary>
    /// One themed section of the run: colours, lighting and the obstacle mix. The run cycles through
    /// all four sections, every <see cref="SectionLength"/> metres.
    /// </summary>
    public sealed class Theme
    {
        public const float SectionLength = 600f;

        public string name, tagline;
        public Scenery scenery;
        public Color skyTop, skyHorizon, fog, ground, groundDark, track, trackStripe, curb, laneLine;
        public Color sun, ambient;
        public float sunIntensity, sunPitch, sunYaw, fogStart, fogEnd, skyExposure;
        public Color[] foliage;
        public Color trunk, accent, accent2, rock, prop, propDark;
        public bool glowLines;
        // obstacle mix for lanes that are not on the guaranteed path
        public float wEmpty, wLow, wHigh, wCart, wBlock;

        public static readonly Theme[] All = { Meadow(), Autumn(), Snow(), Cavern() };

        public static int IndexFor(float distance)
        {
            if (distance < 0f) return 0;
            return Mathf.FloorToInt(distance / SectionLength) % All.Length;
        }

        public static Theme For(float distance) { return All[IndexFor(distance)]; }

        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static Theme Meadow()
        {
            return new Theme
            {
                name = "Clover Meadow", tagline = "Garden fences and hay bales", scenery = Scenery.Meadow,
                skyTop = C("#5fb6f2"), skyHorizon = C("#cfeeff"), fog = C("#c9e9fb"),
                ground = C("#6cc15a"), groundDark = C("#5aae4b"), track = C("#e2c48c"), trackStripe = C("#d3b277"), curb = C("#9c7448"), laneLine = C("#f6e7c2"),
                sun = C("#fff1d6"), ambient = C("#b9cde0"), sunIntensity = 1.35f, sunPitch = 48f, sunYaw = -35f,
                fogStart = 45f, fogEnd = 165f, skyExposure = 1.25f,
                foliage = new[] { C("#4fae4a"), C("#3f9a45"), C("#7cc95a"), C("#5cbb63") },
                trunk = C("#8a5a33"), accent = C("#ff7eb6"), accent2 = C("#ffd84a"), rock = C("#a7a39b"),
                prop = C("#f4f1e6"), propDark = C("#c9965c"),
                wEmpty = 0.36f, wLow = 0.24f, wHigh = 0.14f, wCart = 0.1f, wBlock = 0.16f,
            };
        }

        static Theme Autumn()
        {
            return new Theme
            {
                name = "Maple Hollow", tagline = "Fallen logs and rolling barrels", scenery = Scenery.Autumn,
                skyTop = C("#6f9fd8"), skyHorizon = C("#ffd9b0"), fog = C("#f3cfa6"),
                ground = C("#b8783f"), groundDark = C("#a3683a"), track = C("#7d5c3e"), trackStripe = C("#6e5036"), curb = C("#523a28"), laneLine = C("#a58262"),
                sun = C("#ffd1a1"), ambient = C("#d6a989"), sunIntensity = 1.25f, sunPitch = 16f, sunYaw = -20f,
                fogStart = 40f, fogEnd = 150f, skyExposure = 1.1f,
                foliage = new[] { C("#e0662a"), C("#f0a020"), C("#c8401f"), C("#e8852e") },
                trunk = C("#5e3b22"), accent = C("#e84a3a"), accent2 = C("#fff3e0"), rock = C("#8d8478"),
                prop = C("#8b5a2b"), propDark = C("#4a3020"),
                wEmpty = 0.3f, wLow = 0.25f, wHigh = 0.19f, wCart = 0.12f, wBlock = 0.14f,
            };
        }

        static Theme Snow()
        {
            return new Theme
            {
                name = "Frostfall Peaks", tagline = "Icicles, sleds and snow drifts", scenery = Scenery.Snow,
                skyTop = C("#7fb2e0"), skyHorizon = C("#e8f3fc"), fog = C("#e3eff9"),
                ground = C("#f2f7fc"), groundDark = C("#e1ecf6"), track = C("#c7dbec"), trackStripe = C("#b7cee3"), curb = C("#8fb0cf"), laneLine = C("#ffffff"),
                sun = C("#ffffff"), ambient = C("#b9cbe3"), sunIntensity = 1.15f, sunPitch = 38f, sunYaw = 20f,
                fogStart = 35f, fogEnd = 140f, skyExposure = 1.3f,
                foliage = new[] { C("#2f6b4f"), C("#3d7f5c"), C("#285c45") },
                trunk = C("#5b4030"), accent = C("#ff5050"), accent2 = C("#ffb347"), rock = C("#a9c0d6"),
                prop = C("#a8dcf7"), propDark = C("#6fa9d6"),
                wEmpty = 0.26f, wLow = 0.22f, wHigh = 0.2f, wCart = 0.15f, wBlock = 0.17f,
            };
        }

        static Theme Cavern()
        {
            return new Theme
            {
                name = "Glowcap Caverns", tagline = "Crystals and runaway mine carts", scenery = Scenery.Cavern,
                skyTop = C("#0d0820"), skyHorizon = C("#2c1f55"), fog = C("#24193f"),
                ground = C("#2d2645"), groundDark = C("#262039"), track = C("#40365f"), trackStripe = C("#372e54"), curb = C("#5a4a8a"), laneLine = C("#8a7bff"),
                sun = C("#a9b0ff"), ambient = C("#54488a"), sunIntensity = 0.65f, sunPitch = 60f, sunYaw = 10f,
                fogStart = 25f, fogEnd = 120f, skyExposure = 0.35f,
                foliage = new[] { C("#ff5ad1"), C("#4de3ff"), C("#b6ff5a") },
                trunk = C("#e8e0ff"), accent = C("#ffd36b"), accent2 = C("#4de3ff"), rock = C("#4a3f66"),
                prop = C("#7a5cff"), propDark = C("#3b3257"),
                glowLines = true,
                wEmpty = 0.22f, wLow = 0.22f, wHigh = 0.2f, wCart = 0.17f, wBlock = 0.19f,
            };
        }
    }
}
