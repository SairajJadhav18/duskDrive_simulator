using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Immediate-mode drawing for the chunky pixel UI (UiArt): nine-sliced buttons, bars, panels and insets,
    /// icon buttons and embossed text. k is the size of one art pixel on screen (about 4 at 1080p).
    /// </summary>
    public static class UiKit
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Tex(string key, System.Func<PixelCanvas> paint, bool smooth = false, bool repeat = false)
        {
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = paint().ToTexture(repeat, smooth);
            t.name = "DuskDrift UI " + key;
            cache[key] = t;
            return t;
        }

        public static Texture2D ButtonTex(ButtonSkin skin) => Tex("button" + skin, () => UiArt.Button(skin));
        public static Texture2D GlyphTex(Glyph g) => Tex("glyph" + g, () => UiArt.Icon(g));

        /// <summary>Draws a square canvas of n pixels with a b-pixel border, stretched to fill r.</summary>
        public static void Nine(Rect r, Texture2D t, int n, int b, float k, Color tint)
        {
            float B = Mathf.Min(b * k, Mathf.Min(r.width, r.height) * 0.5f);
            float ub = b / (float)n;
            float[] xs = { r.x, r.x + B, r.xMax - B, r.xMax };
            float[] ys = { r.y, r.y + B, r.yMax - B, r.yMax };
            float[] us = { 0f, ub, 1f - ub, 1f };
            float[] vs = { 1f, 1f - ub, ub, 0f };   // screen top is texture top
            var old = GUI.color;
            GUI.color = tint;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    var dst = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (dst.width <= 0f || dst.height <= 0f) continue;
                    GUI.DrawTextureWithTexCoords(dst, t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
                }
            GUI.color = old;
        }

        public static void Panel(Rect r, float k) => Nine(r, Tex("panel", UiArt.Panel), UiArt.PanelSize, UiArt.PanelBorder, k, Color.white);
        public static void Inset(Rect r, float k) => Nine(r, Tex("inset", UiArt.Inset), UiArt.InsetSize, UiArt.InsetBorder, k, Color.white);

        /// <summary>A rounded bar with a metal rim, filled to t (0..1) in colour c.</summary>
        public static void Bar(Rect r, float t, Color c, float k)
        {
            Nine(r, Tex("barFrame", UiArt.BarFrame), UiArt.BarW, UiArt.BarBorder, k, Color.white);
            t = Mathf.Clamp01(t);
            if (t <= 0.001f) return;
            float inner = r.width - 0f;
            var fill = new Rect(r.x, r.y, Mathf.Max(r.height, inner * t), r.height);
            Nine(fill, Tex("barFill", UiArt.BarFill), UiArt.BarW, UiArt.BarBorder, k, c);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(fill.x + 6f * k, r.y + 4f * k, Mathf.Max(0f, fill.width - 12f * k), k), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static bool Hit(Rect r, out bool hover, out bool down)
        {
            var e = Event.current;
            hover = r.Contains(e.mousePosition);
            down = hover && GUIUtility.hotControl == 0 && Input_MouseHeld();
            if (e.type == EventType.MouseDown && e.button == 0 && hover) { e.Use(); return true; }
            return false;
        }

        static bool Input_MouseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null && m.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0);
#else
            return false;
#endif
        }

        /// <summary>A bevelled button with embossed text. Returns true on the frame it is clicked.</summary>
        public static bool Button(Rect r, string text, GUIStyle st, ButtonSkin skin, float k, Color textCol, bool selected = false)
        {
            bool clicked = Hit(r, out bool hover, out bool down);
            if (down) r.y += k;
            Color tint = hover || selected ? new Color(1.12f, 1.12f, 1.12f) : Color.white;
            Nine(r, ButtonTex(skin), UiArt.ButtonSize, UiArt.ButtonBorder, k, tint);
            if (!string.IsNullOrEmpty(text)) Embossed(new Rect(r.x, r.y - k * 0.5f, r.width, r.height), text, st, textCol, k);
            return clicked;
        }

        /// <summary>A square button with a pixel glyph on it.</summary>
        public static bool IconButton(Rect r, Glyph g, ButtonSkin skin, float k)
        {
            bool clicked = Hit(r, out bool hover, out bool down);
            if (down) r.y += k;
            Nine(r, ButtonTex(skin), UiArt.ButtonSize, UiArt.ButtonBorder, k, hover ? new Color(1.12f, 1.12f, 1.12f) : Color.white);
            var tex = GlyphTex(g);
            float gs = Mathf.Round(Mathf.Min(r.width, r.height) * 0.62f / tex.width) * tex.width;
            if (gs < tex.width) gs = Mathf.Min(r.width, r.height) * 0.62f;
            GUI.DrawTexture(new Rect(r.center.x - gs / 2f, r.center.y - gs / 2f - k * 0.5f, gs, gs), tex);
            return clicked;
        }

        /// <summary>Text with a dark drop below and a faint light edge above, like it is pressed into metal.</summary>
        public static void Embossed(Rect r, string text, GUIStyle st, Color c, float k)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.7f * c.a);
            GUI.Label(new Rect(r.x, r.y + k, r.width, r.height), text, st);
            st.normal.textColor = new Color(1f, 1f, 1f, 0.25f * c.a);
            GUI.Label(new Rect(r.x, r.y - k * 0.5f, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        /// <summary>Text with a thick dark outline (8 directions), for banners.</summary>
        public static void Outlined(Rect r, string text, GUIStyle st, Color c, Color outline, float w)
        {
            var old = st.normal.textColor;
            st.normal.textColor = outline;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx * w, r.y + dy * w, r.width, r.height), text, st);
            GUI.Label(new Rect(r.x, r.y + w * 2f, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        public static void Image(Rect r, Texture2D t, bool flipX = false, float alpha = 1f)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (flipX) GUI.DrawTextureWithTexCoords(r, t, new Rect(1f, 0f, -1f, 1f));
            else GUI.DrawTexture(r, t);
            GUI.color = old;
        }
    }
}
