using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>A generated sprite plus the pixel bounds of its non-transparent area.</summary>
    public sealed class SpriteDef
    {
        public Sprite sprite;
        public Texture2D texture;
        public int width, height;
        /// <summary>Opaque pixel bounds, origin bottom-left, xMax / yMax exclusive.</summary>
        public RectInt opaque;
    }

    /// <summary>
    /// Builds every texture and sprite of the game at startup: the characters come from the pixel grids in
    /// <see cref="BunnySpriteData"/>, the scenery (sky, hills, ground, clouds, sun, moon, stars) is generated
    /// procedurally. All textures are tiny and uncompressed (point filtered), the total is a few hundred KB.
    /// </summary>
    public sealed class BunnyArt
    {
        public const float PPU = 16f;

        public SpriteDef[] BunnyRun, BunnyIdle;
        public SpriteDef BunnyJump, BunnyFall, BunnyDead;
        public SpriteDef Carrot, GoldCarrot, Rock, Boulder, Log, Stump, Mushroom, Bush;
        public SpriteDef[] Crow;
        public SpriteDef GrassTuft, FlowerRed, FlowerYellow, Puff, Sparkle;
        public SpriteDef Sky, Stars, Sun, Moon, FarHills, NearHills, Ground;
        public SpriteDef[] Clouds;

        public const int SkyTexHeight = 64;
        public const int GroundBladeRows = 4;     // rows of grass blades above the ground line in the ground strip

        readonly List<Object> owned = new List<Object>();
        readonly Color32[] skyPixels = new Color32[SkyTexHeight];

        static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public BunnyArt()
        {
            BunnyRun = new[] { FromGrid("BunnyRun1", BunnySpriteData.BunnyRun1), FromGrid("BunnyRun2", BunnySpriteData.BunnyRun2) };
            BunnyIdle = new[] { FromGrid("BunnyIdle", BunnySpriteData.BunnyIdle), FromGrid("BunnyBlink", BunnySpriteData.BunnyBlink) };
            BunnyJump = FromGrid("BunnyJump", BunnySpriteData.BunnyJump);
            BunnyFall = FromGrid("BunnyFall", BunnySpriteData.BunnyFall);
            BunnyDead = FromGrid("BunnyDead", BunnySpriteData.BunnyDead);

            Carrot = FromGrid("Carrot", BunnySpriteData.Carrot);
            GoldCarrot = FromGrid("GoldCarrot", BunnySpriteData.GoldCarrot);
            Rock = FromGrid("Rock", BunnySpriteData.Rock);
            Boulder = FromGrid("Boulder", BunnySpriteData.Boulder);
            Log = FromGrid("Log", BunnySpriteData.Log);
            Stump = FromGrid("Stump", BunnySpriteData.Stump);
            Mushroom = FromGrid("Mushroom", BunnySpriteData.Mushroom);
            Bush = FromGrid("Bush", BunnySpriteData.Bush);
            Crow = new[] { FromGrid("CrowUp", BunnySpriteData.CrowUp), FromGrid("CrowDown", BunnySpriteData.CrowDown) };
            GrassTuft = FromGrid("GrassTuft", BunnySpriteData.GrassTuft);
            FlowerRed = FromGrid("FlowerRed", BunnySpriteData.FlowerRed);
            FlowerYellow = FromGrid("FlowerYellow", BunnySpriteData.FlowerYellow);
            Puff = FromGrid("Puff", BunnySpriteData.Puff, Center);
            Sparkle = FromGrid("Sparkle", BunnySpriteData.Sparkle, Center);

            Sky = MakeSky();
            Stars = MakeStars(160, 72, 91);
            Sun = MakeSun();
            Moon = MakeMoon();
            FarHills = MakeFarHills(256, 64, 11);
            NearHills = MakeNearHills(256, 56, 23);
            Ground = MakeGround(64, 36, 5);
            Clouds = new[] { MakeCloud(40, 48, 22), MakeCloud(41, 36, 16), MakeCloud(42, 60, 24), MakeCloud(43, 44, 18) };
        }

        public void Dispose()
        {
            foreach (var o in owned) if (o != null) Object.Destroy(o);
            owned.Clear();
        }

        // ------------------------------------------------------------------ sprite construction
        public SpriteDef FromGrid(string name, string[] rows) { return FromGrid(name, rows, BottomCenter); }

        public SpriteDef FromGrid(string name, string[] rows, Vector2 pivot)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            var px = new Color32[w * h];
            var pal = BunnySpriteData.Palette;
            for (int row = 0; row < h; row++)
            {
                string line = rows[row];
                for (int x = 0; x < w; x++)
                {
                    Color32 c;
                    char ch = x < line.Length ? line[x] : '.';
                    px[(h - 1 - row) * w + x] = (ch != '.' && pal.TryGetValue(ch, out c)) ? c : new Color32(0, 0, 0, 0);
                }
            }
            return FromPixels(name, px, w, h, pivot, FilterMode.Point, true);
        }

        SpriteDef FromPixels(string name, Color32[] px, int w, int h, Vector2 pivot, FilterMode filter, bool freeCpuCopy)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "BunnyDash_" + name;
            tex.filterMode = filter;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSave;
            tex.SetPixels32(px);
            tex.Apply(false, freeCpuCopy);   // freeing the CPU-side copy halves the memory these textures use

            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxX < 0) { minX = minY = 0; maxX = w - 1; maxY = h - 1; }

            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PPU, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            owned.Add(sprite);
            owned.Add(tex);
            return new SpriteDef
            {
                sprite = sprite, texture = tex, width = w, height = h,
                opaque = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1)
            };
        }

        // ------------------------------------------------------------------ deterministic noise (same as the art prototype)
        static uint Hash(int x, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)seed * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        public static float Rand01(int x, int seed) { return (Hash(x, seed) & 0xFFFFFF) / 16777216f; }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

        /// <summary>Smooth value noise that repeats every <paramref name="period"/> pixels (so strips tile seamlessly).</summary>
        static float PNoise(float x, float period, int cells, int seed)
        {
            float fx = x / period * cells;
            int i0 = Mathf.FloorToInt(fx);
            float t = fx - i0;
            float a = Rand01(Mod(i0, cells), seed), b = Rand01(Mod(i0 + 1, cells), seed);
            t = (1f - Mathf.Cos(t * Mathf.PI)) * 0.5f;
            return a + (b - a) * t;
        }

        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }

        /// <summary>Pixel buffer addressed top-down (row 0 = top) like the art prototype.</summary>
        sealed class Canvas
        {
            public readonly int w, h;
            public readonly Color32[] px;
            public Canvas(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }
            public void Set(int x, int row, Color32 c) { if (x >= 0 && x < w && row >= 0 && row < h) px[(h - 1 - row) * w + x] = c; }
        }

        // ------------------------------------------------------------------ scenery
        SpriteDef MakeSky()
        {
            var px = new Color32[SkyTexHeight];
            for (int i = 0; i < px.Length; i++) px[i] = C(120, 190, 240);
            var def = FromPixels("Sky", px, 1, SkyTexHeight, Center, FilterMode.Bilinear, false);
            return def;
        }

        /// <summary>Re-paints the 1x64 sky gradient (called every frame for the day / night cycle).</summary>
        public void PaintSky(Color top, Color bottom)
        {
            for (int y = 0; y < SkyTexHeight; y++)
            {
                float t = 1f - y / (float)(SkyTexHeight - 1);           // y = 0 is the bottom of the texture
                skyPixels[y] = Color.Lerp(top, bottom, Mathf.Pow(t, 1.2f));
            }
            Sky.texture.SetPixels32(skyPixels);
            Sky.texture.Apply(false, false);
        }

        SpriteDef MakeFarHills(int w, int h, int seed)
        {
            var cv = new Canvas(w, h);
            Color32 body = C(126, 176, 176), rim = C(160, 204, 196), shade = C(110, 158, 164);
            for (int x = 0; x < w; x++)
            {
                float n = 0.6f * PNoise(x, w, 4, seed) + 0.3f * PNoise(x, w, 9, seed + 1) + 0.1f * PNoise(x, w, 23, seed + 2);
                int top = (int)(h - (18 + n * 40));
                for (int y = Mathf.Max(0, top); y < h; y++)
                {
                    Color32 c = (y - top < 2) ? rim : (((y + x) % 2 == 0 && y > h - 10) ? shade : body);
                    cv.Set(x, y, c);
                }
            }
            return FromPixels("FarHills", cv.px, w, h, Vector2.zero, FilterMode.Point, true);
        }

        SpriteDef MakeNearHills(int w, int h, int seed)
        {
            var cv = new Canvas(w, h);
            Color32 body = C(88, 170, 92), rim = C(128, 204, 108), dark = C(66, 146, 80);
            var tops = new int[w];
            for (int x = 0; x < w; x++)
            {
                float n = 0.65f * PNoise(x, w, 5, seed) + 0.35f * PNoise(x, w, 13, seed + 1);
                int top = (int)(h - (10 + n * 22));
                tops[x] = top;
                for (int y = Mathf.Max(0, top); y < h; y++)
                {
                    Color32 c = (y - top < 2) ? rim : body;
                    if (y > h - 12 && (x + y) % 2 == 0) c = dark;
                    cv.Set(x, y, c);
                }
            }
            // little round trees
            Color32 canopy = C(62, 138, 86), canopyLight = C(96, 172, 100), trunk = C(112, 78, 56), outline = C(40, 96, 58);
            for (int i = 0; i < 7; i++)
            {
                int tx = (int)(Rand01(i, seed + 7) * w);
                int r = 3 + (int)(Rand01(i, seed + 8) * 3);
                int th = 2 + (int)(Rand01(i, seed + 9) * 3);
                int baseY = tops[Mod(tx, w)] + 2;
                int cy = baseY - th - r;
                for (int yy = cy - r - 1; yy < cy + r + 2; yy++)
                    for (int xx = tx - r - 1; xx < tx + r + 2; xx++)
                    {
                        float dx = xx - tx + 0.5f, dy = yy - cy + 0.5f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d <= r) cv.Set(Mod(xx, w), yy, (dx + dy) < -r * 0.5f ? canopyLight : canopy);
                        else if (d <= r + 1) cv.Set(Mod(xx, w), yy, outline);
                    }
                for (int yy = cy + r - 1; yy <= baseY; yy++)
                {
                    cv.Set(Mod(tx, w), yy, trunk);
                    cv.Set(Mod(tx + 1, w), yy, trunk);
                }
            }
            return FromPixels("NearHills", cv.px, w, h, Vector2.zero, FilterMode.Point, true);
        }

        SpriteDef MakeGround(int w, int h, int seed)
        {
            var cv = new Canvas(w, h);
            Color32 grass = C(98, 196, 74), grassLight = C(152, 226, 102), grassDark = C(60, 152, 64);
            Color32 dirt = C(176, 116, 70), dirtDark = C(138, 88, 54), dirtLight = C(204, 150, 96), pebble = C(104, 70, 50);
            int gl = GroundBladeRows;
            for (int x = 0; x < w; x++)
            {
                int blade = (int)(Rand01(x, seed) * 5);
                int top = gl - (blade <= 3 ? blade : 0);
                for (int y = top; y < h; y++)
                {
                    Color32 c;
                    if (y < gl) c = (y == top) ? grassLight : grass;
                    else if (y < gl + 3) c = (y > gl) ? grass : grassLight;
                    else if (y == gl + 3) c = ((x / 2) % 3 != 0) ? grassDark : dirtDark;
                    else if (y == gl + 4) c = dirtDark;
                    else
                    {
                        c = dirt;
                        if ((y - gl) % 9 == 0 && Rand01(x + y * 31, seed + 3) < 0.7f) c = dirtDark;
                    }
                    cv.Set(x, y, c);
                }
            }
            for (int i = 0; i < 14; i++)
            {
                int x = (int)(Rand01(i, seed + 11) * w);
                int y = gl + 7 + (int)(Rand01(i, seed + 12) * (h - gl - 9));
                Color32 c = (i % 2 == 1) ? pebble : dirtLight;
                cv.Set(Mod(x, w), y, c);
                cv.Set(Mod(x + 1, w), y, c);
                if (i % 3 == 0)
                {
                    cv.Set(Mod(x, w), Mathf.Min(h - 1, y + 1), c);
                    cv.Set(Mod(x + 1, w), Mathf.Min(h - 1, y + 1), c);
                }
            }
            // pivot sits on the ground line (below the grass blades)
            return FromPixels("Ground", cv.px, w, h, new Vector2(0f, (h - gl) / (float)h), FilterMode.Point, true);
        }

        SpriteDef MakeCloud(int seed, int w, int h)
        {
            var cv = new Canvas(w, h);
            int n = 3 + (int)(Rand01(0, seed) * 3);
            int baseRow = h - 4;
            var cx = new float[n]; var cy = new float[n]; var cr = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                cx[i] = 7 + t * (w - 14);
                float hump = 1f - Mathf.Abs(t - 0.5f) * 1.2f;
                cr[i] = 4f + (h * 0.36f) * hump * (0.6f + 0.4f * Rand01(i, seed + 1));
                cy[i] = baseRow - cr[i] * 0.55f;
            }
            Color32 white = C(255, 255, 255), under = C(224, 234, 246);
            for (int y = 0; y <= baseRow; y++)
                for (int x = 0; x < w; x++)
                    for (int i = 0; i < n; i++)
                    {
                        float dx = x + 0.5f - cx[i], dy = y + 0.5f - cy[i];
                        if (dx * dx + dy * dy <= cr[i] * cr[i])
                        {
                            cv.Set(x, y, y < baseRow - 3 ? white : under);
                            break;
                        }
                    }
            return FromPixels("Cloud" + seed, cv.px, w, h, Center, FilterMode.Point, true);
        }

        SpriteDef MakeSun()
        {
            const int size = 26;
            var cv = new Canvas(size, size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    if (d <= 8.5f) cv.Set(x, y, d < 6f ? C(255, 244, 170) : C(255, 214, 102));
                    else if (d <= 12.5f) cv.Set(x, y, new Color32(255, 236, 150, (byte)(90f * (1f - (d - 8.5f) / 4f))));
                }
            return FromPixels("Sun", cv.px, size, size, Center, FilterMode.Point, true);
        }

        SpriteDef MakeMoon()
        {
            const int size = 20;
            var cv = new Canvas(size, size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    float d2 = Mathf.Sqrt((x + 0.5f - c - 4.5f) * (x + 0.5f - c - 4.5f) + (y + 0.5f - c + 2.5f) * (y + 0.5f - c + 2.5f));
                    if (d <= 8f && d2 > 7f) cv.Set(x, y, d < 6.5f ? C(236, 238, 255) : C(200, 206, 236));
                }
            return FromPixels("Moon", cv.px, size, size, Center, FilterMode.Point, true);
        }

        SpriteDef MakeStars(int w, int h, int seed)
        {
            var cv = new Canvas(w, h);
            for (int i = 0; i < 46; i++)
            {
                int x = (int)(Rand01(i, seed) * w);
                int y = (int)(Rand01(i, seed + 1) * h);
                float b = Rand01(i, seed + 2);
                Color32 col = b < 0.33f ? C(255, 246, 214) : (b < 0.66f ? C(214, 226, 255) : C(255, 255, 255));
                cv.Set(x, y, col);
                if (i % 7 == 0)
                {
                    var dim = new Color32(col.r, col.g, col.b, 150);
                    cv.Set(x - 1, y, dim); cv.Set(x + 1, y, dim); cv.Set(x, y - 1, dim); cv.Set(x, y + 1, dim);
                }
            }
            return FromPixels("Stars", cv.px, w, h, Vector2.zero, FilterMode.Point, true);
        }
    }
}
