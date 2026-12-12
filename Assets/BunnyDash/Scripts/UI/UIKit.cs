using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BunnyDash
{
    /// <summary>Small helpers for building the uGUI interface in code: rounded panels, labels, buttons and icons.</summary>
    public static class UIKit
    {
        static Font font;
        static Sprite rounded, circle, carrot;

        public static readonly Color Ink = new Color(0.16f, 0.1f, 0.22f);
        public static readonly Color Cream = new Color(1f, 0.97f, 0.9f);
        public static readonly Color CarrotOrange = new Color(1f, 0.58f, 0.16f);
        public static readonly Color Panel = new Color(0.16f, 0.1f, 0.24f, 0.82f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { font = null; rounded = circle = carrot = null; }

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Rounded { get { if (rounded == null) rounded = MakeRounded(64, 20); return rounded; } }
        public static Sprite Circle { get { if (circle == null) circle = MakeRounded(64, 32); return circle; } }
        public static Sprite CarrotIcon { get { if (carrot == null) carrot = MakeCarrot(); return carrot; } }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            return rt;
        }

        public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : Rounded;
            img.type = img.sprite == Rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align,
                                 Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, bool outline = true, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect(parent, "Text", anchor, pivot, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
                o.effectDistance = new Vector2(Mathf.Max(2f, size / 22f), -Mathf.Max(2f, size / 22f));
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.35f);
                s.effectDistance = new Vector2(0f, -Mathf.Max(3f, size / 14f));
            }
            return t;
        }

        public static Button Button(Transform parent, string text, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                                    UnityAction onClick, int fontSize = 34)
        {
            var img = Box(parent, "Button", anchor, pivot, pos, size, color);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.selectedColor = new Color(1.05f, 1.05f, 1.05f);
            cb.colorMultiplier = 1.2f;
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(() =>
            {
                // do not leave the button selected, or a later Space would press it again
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (es != null) es.SetSelectedGameObject(null);
                onClick();
            });
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -5f);
            Label(img.transform, text, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), size);
            return b;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Rounded" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                                 new Vector4(radius, radius, radius, radius));
        }

        /// <summary>A little carrot drawn into a texture: the HUD and shop currency icon.</summary>
        static Sprite MakeCarrot()
        {
            const int w = 48, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Carrot" };
            var px = new Color32[w * h];
            Color32 orange = new Color32(255, 140, 30, 255), dark = new Color32(220, 100, 20, 255), green = new Color32(80, 190, 70, 255), clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = clear;
                    float fx = x + 0.5f - w * 0.5f;
                    // body: a triangle from y=2 (tip) to y=46 (top), 18 px half-width at the top
                    if (y >= 2 && y <= 46)
                    {
                        float half = 18f * (y - 2) / 44f;
                        if (Mathf.Abs(fx) <= half)
                        {
                            c = orange;
                            if ((y % 9 == 0) && fx < half * 0.4f && fx > -half * 0.9f) c = dark;
                        }
                    }
                    // leaves
                    if (y > 44)
                    {
                        float u = (y - 44) / 18f;
                        for (int k = -1; k <= 1; k++)
                        {
                            float lx = k * 8f * u;
                            if (Mathf.Abs(fx - lx) < 3.6f * (1f - u * 0.6f) && u < 1f) c = green;
                        }
                    }
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
