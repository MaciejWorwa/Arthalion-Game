// Arthalion RPG - wygląd interfejsu (IMGUI): panele, przyciski, czcionki, kolory, paski.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class UIStyle
    {
        public static GUIStyle panel, panelDark, button, buttonSmall, buttonSel, label, labelSmall, labelBold, title, header, wrap, wrapSmall, wrapBold, slot, tooltip, center, centerBig, textField, log, toggle;
        public static GUIStyle buttonWrap;
        public static Color gold = new Color(0.95f, 0.82f, 0.45f);
        public static Color parchment = new Color(0.93f, 0.88f, 0.76f);
        public static Color dim = new Color(0.65f, 0.62f, 0.56f);
        public static Color good = new Color(0.55f, 0.9f, 0.5f);
        public static Color bad = new Color(1f, 0.45f, 0.4f);
        public static Color magic = new Color(0.7f, 0.65f, 1f);
        static bool ready;
        static GUISkin builtFor;

        static Texture2D T(string name, Color fallback)
        {
            var t = SpriteLib.Tex("ui", name);
            if (t != null) return t;
            var nt = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = fallback;
            // ramka
            for (int i = 0; i < 4; i++) { px[i] = px[12 + i] = px[i * 4] = px[i * 4 + 3] = new Color(fallback.r * 0.5f, fallback.g * 0.5f, fallback.b * 0.5f, fallback.a); }
            nt.SetPixels(px); nt.Apply();
            nt.filterMode = FilterMode.Point;
            return nt;
        }

        public static void Init()
        {
            var skin = GUI.skin;
            if (ready && builtFor == skin) return;
            ready = true;
            barStyles.Clear();
            builtFor = skin;
            panel = new GUIStyle(skin.box) { normal = { background = T("panel", new Color(0.13f, 0.11f, 0.09f, 0.94f)), textColor = parchment }, border = new RectOffset(10, 10, 10, 10), padding = new RectOffset(12, 12, 10, 10) };
            panelDark = new GUIStyle(panel) { normal = { background = T("panel_dark", new Color(0.07f, 0.06f, 0.05f, 0.92f)), textColor = parchment } };
            // napisy nigdy nie są obcinane przez własne pole (TextClipping.Overflow) – przycięte ogonki „ę”, „g”, „y” przy ciasnych polach;
            // szerokość i wysokość pól pilnuje audyt Tools/Tests/UiAudit
            button = new GUIStyle(skin.button) { fontSize = 15, alignment = TextAnchor.MiddleCenter, border = new RectOffset(6, 6, 6, 6), padding = new RectOffset(8, 8, 4, 4), clipping = TextClipping.Overflow };
            button.normal.background = T("button", new Color(0.32f, 0.24f, 0.15f, 1)); button.normal.textColor = parchment;
            button.hover.background = T("button_hover", new Color(0.45f, 0.34f, 0.2f, 1)); button.hover.textColor = Color.white;
            button.active.background = T("button_active", new Color(0.22f, 0.17f, 0.1f, 1)); button.active.textColor = gold;
            button.focused.background = button.normal.background; button.focused.textColor = parchment;
            buttonSmall = new GUIStyle(button) { fontSize = 13, padding = new RectOffset(4, 4, 2, 2) };
            buttonWrap = new GUIStyle(buttonSmall) { wordWrap = true, fixedHeight = 0 };
            // zaznaczony przycisk: ta sama czcionka co zwykły mały (bez „powiększania” napisu) – inny kolor tła i ramka
            selCache.Clear();
            buttonSel = Sel(buttonSmall);
            label = new GUIStyle(skin.label) { fontSize = 15, normal = { textColor = parchment }, wordWrap = false, richText = true, clipping = TextClipping.Overflow };
            labelSmall = new GUIStyle(label) { fontSize = 13 };
            labelBold = new GUIStyle(label) { fontStyle = FontStyle.Bold };
            title = new GUIStyle(label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = gold } };
            header = new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = gold } };
            wrap = new GUIStyle(label) { wordWrap = true };
            wrapSmall = new GUIStyle(labelSmall) { wordWrap = true };
            wrapBold = new GUIStyle(labelBold) { wordWrap = true };
            slot = new GUIStyle(skin.box) { normal = { background = T("slot", new Color(0.18f, 0.15f, 0.12f, 1)) }, border = new RectOffset(4, 4, 4, 4), padding = new RectOffset(2, 2, 2, 2) };
            // dymki wyrównane do lewej (panel dziedziczy wyśrodkowanie po GUI.skin.box – trudno było przebiegać wzrokiem wiersze)
            tooltip = new GUIStyle(panelDark) { fontSize = 13, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(8, 8, 6, 6), normal = { background = T("panel_dark", new Color(0.05f, 0.05f, 0.04f, 0.95f)), textColor = parchment } };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            centerBig = new GUIStyle(center) { fontSize = 22 };
            textField = new GUIStyle(skin.textField) { fontSize = 18, normal = { textColor = Color.white }, focused = { textColor = Color.white } };
            log = new GUIStyle(labelSmall) { wordWrap = true, richText = true };
            toggle = new GUIStyle(skin.toggle) { fontSize = 15, normal = { textColor = parchment }, onNormal = { textColor = gold }, clipping = TextClipping.Overflow };
        }

        /// <summary>Skraca tekst (po słowach, w ostateczności po znakach) i dodaje „…”, aż zmieści się w polu w danym stylu.</summary>
        public static string Fit(GUIStyle st, string text, float w, float h)
        {
            // styl bez zawijania to zawsze jeden wiersz – liczy się tylko szerokość (skracanie i tak nie zmieni wysokości;
            // wcześniej czcionka z większym odstępem wierszy w Unity 6 zamieniała każdą nazwę w „…”)
            bool Ok(string t) => st.wordWrap ? st.CalcHeight(new GUIContent(t), w) <= h + 0.5f : st.CalcSize(new GUIContent(t)).x <= w + 0.5f;
            if (string.IsNullOrEmpty(text) || Ok(text)) return text;
            var words = text.Split(' ');
            for (int n = words.Length - 1; n >= 1; n--) { var t = string.Join(" ", words, 0, n).TrimEnd(',', '(', ' ') + "…"; if (Ok(t)) return t; }
            for (int k = text.Length - 1; k >= 1; k--) { var t = text.Substring(0, k).TrimEnd() + "…"; if (Ok(t)) return t; }
            return "…";
        }

        /// <summary>Usuwa znaczniki rich text (&lt;b&gt;, &lt;color=…&gt;).</summary>
        public static string StripTags(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length);
            bool tag = false;
            foreach (char ch in s) { if (ch == '<') tag = true; else if (ch == '>' && tag) tag = false; else if (!tag) sb.Append(ch); }
            return sb.ToString();
        }

        static readonly Dictionary<GUIStyle, GUIStyle> selCache = new Dictionary<GUIStyle, GUIStyle>();
        /// <summary>Wariant „zaznaczony” podanego stylu przycisku – identyczny rozmiar czcionki i marginesy.</summary>
        public static GUIStyle Sel(GUIStyle b)
        {
            if (b == null) return buttonSel;
            if (selCache.TryGetValue(b, out var s)) return s;
            s = new GUIStyle(b);
            s.normal.background = T("button_sel", new Color(0.55f, 0.4f, 0.15f, 1)); s.normal.textColor = Color.white;
            s.hover.background = s.normal.background; s.hover.textColor = Color.white;
            s.focused.background = s.normal.background; s.focused.textColor = Color.white;
            selCache[b] = s;
            return s;
        }

        static readonly Dictionary<int, GUIStyle> barStyles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<int, GUIStyle> barShadow = new Dictionary<int, GUIStyle>();
        public static void Bar(Rect r, float v, Color c, string text = null)
        {
            GUI.color = new Color(0, 0, 0, 0.75f);
            GUI.DrawTexture(r, SpriteLib.White);
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, Mathf.Max(0, (r.width - 2) * Mathf.Clamp01(v)), r.height - 2), SpriteLib.White);
            GUI.color = Color.white;
            if (text != null)
            {
                int fs = Mathf.Min(13, (int)r.height - 2);
                if (!barStyles.TryGetValue(fs, out var bs)) { bs = new GUIStyle(labelSmall) { alignment = TextAnchor.MiddleCenter, fontSize = fs, padding = new RectOffset(2, 2, 0, 0), normal = { textColor = Color.white } }; barStyles[fs] = bs; }
                if (!barShadow.TryGetValue(fs, out var sh)) { sh = new GUIStyle(bs) { richText = false, normal = { textColor = new Color(0, 0, 0, 0.9f) } }; barShadow[fs] = sh; }
                // obrys: czytelny napis na jasnym i ciemnym wypełnieniu
                string plain = StripTags(text);
                GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), plain, sh);
                GUI.Label(new Rect(r.x - 1, r.y + 1, r.width, r.height), plain, sh);
                GUI.Label(new Rect(r.x + 1, r.y - 1, r.width, r.height), plain, sh);
                GUI.Label(new Rect(r.x - 1, r.y - 1, r.width, r.height), plain, sh);
                GUI.Label(r, text, bs);
            }
        }

        public static void Icon(Rect r, Sprite s, Color? tint = null)
        {
            if (s == null || s.texture == null) return;
            var tr = s.textureRect;
            var tex = s.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            // zachowaj proporcje (wysokie sprite'y)
            float aspect = tr.width / tr.height;
            Rect dr = r;
            if (aspect < 1) { float w = r.height * aspect; dr = new Rect(r.x + (r.width - w) / 2, r.y, w, r.height); }
            else if (aspect > 1) { float h = r.width / aspect; dr = new Rect(r.x, r.y + (r.height - h), r.width, h); }
            if (tint.HasValue) GUI.color = tint.Value;
            GUI.DrawTextureWithTexCoords(dr, tex, uv);
            GUI.color = Color.white;
        }

        public static string Col(string text, Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + text + "</color>";

        public static Color MsgColor(MsgType t)
        {
            switch (t)
            {
                case MsgType.Good: return good;
                case MsgType.Bad: return bad;
                case MsgType.Damage: return new Color(1f, 0.55f, 0.45f);
                case MsgType.Combat: return new Color(0.95f, 0.85f, 0.7f);
                case MsgType.Loot: return new Color(0.95f, 0.85f, 0.4f);
                case MsgType.Quest: return new Color(0.5f, 0.85f, 1f);
                case MsgType.Lore: return new Color(0.85f, 0.75f, 1f);
                case MsgType.Magic: return magic;
                case MsgType.System: return new Color(0.7f, 0.7f, 0.7f);
            }
            return parchment;
        }

        public static Color RarityColor(string r)
        {
            switch (r) { case "uncommon": return new Color(0.5f, 0.9f, 0.5f); case "rare": return new Color(0.45f, 0.65f, 1f); case "legendary": return new Color(1f, 0.6f, 0.2f); }
            return parchment;
        }
    }
}
