using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// A tiny 5x7 bitmap font drawn with IMGUI. No font assets or TextMeshPro needed:
    /// the glyphs below are baked into a small texture atlas at startup.
    /// </summary>
    public sealed class PixelFont
    {
        public const int GlyphW = 5, GlyphH = 7;
        const int CellW = 6, CellH = 8;   // 1px padding right and bottom so point sampling never bleeds

        const string Chars = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,!?:-/'()+*=%<>#";

        static readonly string[] Glyphs =
        {
            "...................................", // ' '
            ".###.#...##...#######...##...##...#", // 'A'
            "####.#...##...#####.#...##...#####.", // 'B'
            ".###.#...##....#....#....#...#.###.", // 'C'
            "####.#...##...##...##...##...#####.", // 'D'
            "######....#....####.#....#....#####", // 'E'
            "######....#....####.#....#....#....", // 'F'
            ".###.#...##....#.####...##...#.####", // 'G'
            "#...##...##...#######...##...##...#", // 'H'
            ".###...#....#....#....#....#...###.", // 'I'
            "..###...#....#....#....#.#..#..##..", // 'J'
            "#...##..#.#.#..##...#.#..#..#.#...#", // 'K'
            "#....#....#....#....#....#....#####", // 'L'
            "#...###.###.#.##.#.##...##...##...#", // 'M'
            "#...##...###..##.#.##..###...##...#", // 'N'
            ".###.#...##...##...##...##...#.###.", // 'O'
            "####.#...##...#####.#....#....#....", // 'P'
            ".###.#...##...##...##.#.##..#..##.#", // 'Q'
            "####.#...##...#####.#.#..#..#.#...#", // 'R'
            ".#####....#.....###.....#....#####.", // 'S'
            "#####..#....#....#....#....#....#..", // 'T'
            "#...##...##...##...##...##...#.###.", // 'U'
            "#...##...##...##...##...#.#.#...#..", // 'V'
            "#...##...##...##.#.##.#.##.#.#.#.#.", // 'W'
            "#...##...#.#.#...#...#.#.#...##...#", // 'X'
            "#...##...#.#.#...#....#....#....#..", // 'Y'
            "#####....#...#...#...#...#....#####", // 'Z'
            ".###.#...##..###.#.###..##...#.###.", // '0'
            "..#...##....#....#....#....#...###.", // '1'
            ".###.#...#....#...#...#...#...#####", // '2'
            "#####...#...#.....#.....##...#.###.", // '3'
            "...#...##..#.#.#..#.#####...#....#.", // '4'
            "######....####.....#....##...#.###.", // '5'
            "..##..#...#....####.#...##...#.###.", // '6'
            "#####....#...#...#...#....#....#...", // '7'
            ".###.#...##...#.###.#...##...#.###.", // '8'
            ".###.#...##...#.####....#...#..##..", // '9'
            "..........................##...##..", // '.'
            ".....................##....#...#...", // ','
            "..#....#....#....#....#.........#..", // '!'
            ".###.#...#....#...#...#.........#..", // '?'
            "......##...##........##...##.......", // ':'
            "................###................", // '-'
            "....#....#...#...#...#...#....#....", // '/'
            "..#....#...#.......................", // "'"
            "...#...#...#....#....#.....#.....#.", // '('
            ".#.....#.....#....#....#...#...#...", // ')'
            ".......#....#..#####..#....#.......", // '+'
            "......#.#...#..#####..#...#.#......", // '*'
            "..........#####.....#####..........", // '='
            "##..###..#...#...#...#...#..###..##", // '%'
            "...#...#...#...#.....#.....#.....#.", // '<'
            ".#.....#.....#.....#...#...#...#...", // '>'
            ".#.#..#.#.#####.#.#.#####.#.#..#.#.", // '#'
        };

        readonly Texture2D atlas;
        readonly Dictionary<char, int> index = new Dictionary<char, int>();

        public PixelFont()
        {
            int w = Chars.Length * CellW, h = CellH;
            atlas = new Texture2D(w, h, TextureFormat.RGBA32, false);
            atlas.name = "BunnyDash_Font";
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.hideFlags = HideFlags.DontSave;
            var px = new Color32[w * h];
            var clear = new Color32(255, 255, 255, 0);
            var solid = new Color32(255, 255, 255, 255);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            for (int c = 0; c < Chars.Length; c++)
            {
                index[Chars[c]] = c;
                string g = Glyphs[c];
                for (int row = 0; row < GlyphH; row++)
                    for (int col = 0; col < GlyphW; col++)
                        if (g[row * GlyphW + col] == '#')
                            px[(CellH - 1 - row) * w + c * CellW + col] = solid;   // row 0 is the top of the glyph
            }
            atlas.SetPixels32(px);
            atlas.Apply(false, true);
        }

        /// <summary>Width in screen pixels of <paramref name="text"/> drawn at the given pixel scale.</summary>
        public float Measure(string text, float scale)
        {
            return text.Length == 0 ? 0f : (text.Length * CellW - 1) * scale;
        }

        public float LineHeight(float scale) { return GlyphH * scale; }

        /// <summary>Draws text with its top-left corner at (x, y) in GUI coordinates. Call from OnGUI (Repaint).</summary>
        public void Draw(string text, float x, float y, float scale, Color color, Color? shadow = null)
        {
            if (shadow.HasValue)
            {
                DrawRaw(text, x + scale, y + scale, scale, shadow.Value);
            }
            DrawRaw(text, x, y, scale, color);
        }

        /// <summary>Draws text with a 1-pixel outline all around plus a drop shadow (for big titles).</summary>
        public void DrawOutlined(string text, float x, float y, float scale, Color color, Color outline)
        {
            DrawRaw(text, x - scale, y, scale, outline);
            DrawRaw(text, x + scale, y, scale, outline);
            DrawRaw(text, x, y - scale, scale, outline);
            DrawRaw(text, x, y + scale * 2f, scale, outline);
            DrawRaw(text, x + scale, y + scale * 2f, scale, outline);
            DrawRaw(text, x, y, scale, color);
        }

        /// <summary>Draws text with a 1-pixel drop shadow (2 draw calls per character - cheap enough for the HUD).</summary>
        public void DrawShadowed(string text, float x, float y, float scale, Color color, Color shadow)
        {
            DrawRaw(text, x + scale, y + scale, scale, shadow);
            DrawRaw(text, x, y, scale, color);
        }

        public void DrawCentered(string text, float centerX, float y, float scale, Color color, Color outline, bool fullOutline = false)
        {
            float x = Mathf.Round(centerX - Measure(text, scale) * 0.5f);
            y = Mathf.Round(y);
            if (fullOutline) DrawOutlined(text, x, y, scale, color, outline);
            else DrawShadowed(text, x, y, scale, color, outline);
        }

        void DrawRaw(string text, float x, float y, float scale, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            float aw = atlas.width, ah = atlas.height;
            float cx = x;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = char.ToUpperInvariant(text[i]);
                int gi;
                if (ch != ' ' && index.TryGetValue(ch, out gi))
                {
                    var uv = new Rect(gi * CellW / aw, 1f / ah, GlyphW / aw, GlyphH / ah);
                    GUI.DrawTextureWithTexCoords(new Rect(cx, y, GlyphW * scale, GlyphH * scale), atlas, uv, true);
                }
                cx += CellW * scale;
            }
            GUI.color = old;
        }

        public void Dispose()
        {
            if (atlas != null) Object.Destroy(atlas);
        }
    }
}
