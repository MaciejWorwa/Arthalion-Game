// Arthalion RPG - Pomoc (H) → zakładka „Stany”: spis stanów (Oślepienie, Zarodniki, Skupienie, Szron, Topiel…) z wyszukiwarką.
// Lista po lewej, po prawej: opis, działanie, zasady, skąd się bierze, co usuwa. Klik w ikonę stanu w HUD, chip w panelu postaci,
// stan w szczegółach przedmiotu albo w bestiariuszu otwiera od razu właściwy wpis (OpenStatusCodex).
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        public const int HelpTabStatuses = 3;
        string codexSel, codexSearch = "";
        int codexFilter;
        Vector2 codexListScroll, codexDetScroll;
        bool codexScrollToSel;
        static GUIStyle codexNameStyle, codexTitleStyle, codexSecStyle;

        /// <summary>Podpowiedź dopisywana do dymków stanów, które da się kliknąć.</summary>
        public const string CodexClickHint = "Kliknij – więcej w Pomocy (H → Stany).";

        /// <summary>Otwiera Pomoc na zakładce „Stany” z zaznaczonym stanem (gdy jest w spisie).</summary>
        public void OpenStatusCodex(string statusId)
        {
            string id = game?.CodexIdFor(statusId);
            if (id == null) return;
            panel = Panel.Help;
            helpTab = HelpTabStatuses;
            codexSel = id;
            codexSearch = "";
            codexFilter = 0;
            codexDetScroll = Vector2.zero;
            codexScrollToSel = true;
            targeting = null;
            GUIUtility.keyboardControl = 0;
        }

        /// <summary>Klik LPM w prostokąt (poza przeciąganiem) – otwiera wpis stanu. Zwraca true, gdy otwarto.</summary>
        bool CodexClick(Rect r, string statusId)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition) || game?.CodexIdFor(statusId) == null) return false;
            OpenStatusCodex(statusId);
            e.Use();
            return true;
        }

        void DrawStatusCodex(Rect cr)
        {
            if (codexNameStyle == null)
            {
                codexNameStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 13, clipping = TextClipping.Clip };
                codexTitleStyle = new GUIStyle(UIStyle.header) { wordWrap = true };
                codexSecStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, normal = { textColor = UIStyle.gold } };
            }
            if (game?.state?.pc == null) { GUI.Label(new Rect(cr.x + 16, cr.y + 16, cr.width - 32, 40), UIStyle.Col("Spis stanów jest dostępny w trakcie gry.", UIStyle.dim), UIStyle.wrap); return; }
            // ---- filtr i wyszukiwarka
            float ty = cr.y + 8;
            for (int i = 0; i < Game.StatusCodexFilters.Length; i++)
                if (GUI.Button(new Rect(cr.x + 10 + i * 104, ty, 100, 26), Game.StatusCodexFilters[i], codexFilter == i ? UIStyle.buttonSel : UIStyle.buttonSmall)) { codexFilter = i; codexListScroll = Vector2.zero; }
            float sx = cr.x + 10 + Game.StatusCodexFilters.Length * 104 + 10;
            GUI.Label(new Rect(sx, ty + 3, 56, 22), "Szukaj:", UIStyle.labelSmall);
            codexSearch = GUI.TextField(new Rect(sx + 56, ty, Mathf.Min(220, cr.xMax - 10 - sx - 56), 26), codexSearch ?? "", 30, new GUIStyle(UIStyle.textField) { fontSize = 13 });

            var list = game.StatusCodexList(codexFilter, codexSearch);
            if (codexSel == null || !game.StatusInCodex(codexSel)) codexSel = list.Count > 0 ? list[0].id : null;
            float top = ty + 36;
            float lw = Mathf.Min(280, cr.width * 0.33f);
            var lr = new Rect(cr.x + 8, top, lw, cr.yMax - 8 - top);
            var dr = new Rect(lr.xMax + 8, top, cr.xMax - 8 - lr.xMax - 8, lr.height);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Box(dr, "", UIStyle.panelDark);

            // ---- lista
            const float rowH = 28;
            int selIdx = list.FindIndex(s => s.id == codexSel);
            if (codexScrollToSel && Event.current.type == EventType.Layout)
            {
                codexScrollToSel = false;
                if (selIdx >= 0) codexListScroll.y = Mathf.Max(0, selIdx * rowH - (lr.height - 8) / 2 + rowH / 2);
            }
            codexListScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lw - 8, lr.height - 8), codexListScroll, new Rect(0, 0, lw - 30, Mathf.Max(lr.height - 10, list.Count * rowH)));
            for (int i = 0; i < list.Count; i++)
            {
                var sd = list[i];
                var row = new Rect(0, i * rowH, lw - 30, rowH - 2);
                bool sel = sd.id == codexSel;
                if (sel) { GUI.color = new Color(1, 0.85f, 0.4f, 0.22f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                else if (row.Contains(Event.current.mousePosition)) { GUI.color = new Color(1, 0.85f, 0.4f, 0.08f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                GUI.color = SpriteLib.Hex(sd.color); GUI.DrawTexture(new Rect(row.x + 6, row.y + 7, 18, 13), SpriteLib.White); GUI.color = Color.white;
                bool has = game.player != null && game.player.Has(sd.id);
                string label = game.CodexLabel(sd) + (has ? " •" : "");
                GUI.Label(new Rect(row.x + 32, row.y + 2, row.width - 36, rowH - 4), UIStyle.Col(UIStyle.Fit(codexNameStyle, label, row.width - 40, rowH - 4), sd.good ? new Color(0.6f, 0.88f, 1f) : new Color(1f, 0.68f, 0.48f)), codexNameStyle);
                if (has && row.Contains(Event.current.mousePosition)) tooltipText = "Ten stan działa teraz na ciebie.";
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && row.Contains(Event.current.mousePosition)) { codexSel = sd.id; codexDetScroll = Vector2.zero; GUIUtility.keyboardControl = 0; Event.current.Use(); }
            }
            if (list.Count == 0) GUI.Label(new Rect(6, 6, lw - 40, 50), UIStyle.Col("Nic nie pasuje do wyszukiwania.", UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();

            // ---- szczegóły
            var def = codexSel != null ? db.Status(codexSel) : null;
            if (def == null) return;
            var entry = game.StatusCodex(def.id);
            float cw = dr.width - 36;
            float contentH = CodexDetail(entry, cw, false);
            var dview = new Rect(dr.x + 6, dr.y + 6, dr.width - 12, dr.height - 12);
            codexDetScroll = GUI.BeginScrollView(dview, codexDetScroll, new Rect(0, 0, cw, Mathf.Max(dr.height - 16, contentH)));
            CodexDetail(entry, cw, true);
            GUI.EndScrollView();
        }

        float CodexSection(string title, float x, float y, float w, bool draw)
        {
            if (draw)
            {
                GUI.Label(new Rect(x, y, w - 16, 22), title, codexSecStyle);
                GUI.color = new Color(UIStyle.gold.r, UIStyle.gold.g, UIStyle.gold.b, 0.3f);
                GUI.DrawTexture(new Rect(x, y + 22, w - 16, 1), SpriteLib.White);
                GUI.color = Color.white;
            }
            return 26;
        }

        /// <summary>Szczegóły stanu – ten sam układ liczy wysokość (draw = false) i rysuje.</summary>
        float CodexDetail(StatusCodexEntry e, float w, bool draw)
        {
            var sd = e.def;
            float x = 8, y = 8, tw = w - 16;
            Color tone = sd.good ? UIStyle.good : UIStyle.bad;
            if (draw) { GUI.color = SpriteLib.Hex(sd.color); GUI.DrawTexture(new Rect(x, y + 6, 22, 16), SpriteLib.White); GUI.color = Color.white; }
            float th = codexTitleStyle.CalcHeight(new GUIContent(sd.name), tw - 32);
            if (draw) GUI.Label(new Rect(x + 32, y, tw - 32, th), sd.name, codexTitleStyle);
            y += th + 2;
            y += Para(sd.good ? "Stan korzystny" : "Stan szkodliwy", UIStyle.wrapSmall, UIStyle.dim, x, y, tw, draw) + 4;
            if (!string.IsNullOrEmpty(sd.desc)) y += Para(sd.desc, UIStyle.wrap, UIStyle.parchment, x, y, tw, draw) + 6;

            // działanie
            y += CodexSection("Działanie", x, y, w, draw);
            string eff = StatusEffectText(sd);
            if (eff != sd.desc) y += Para(U.Cap(eff) + ".", UIStyle.wrapSmall, tone, x, y, tw, draw);
            var mine = game.player?.GetStatus(sd.id);
            if (mine != null)
            {
                string left = mine.turns < 9999 ? "jeszcze ok. " + DurationText(mine.turns) : "do odwołania";
                string now = StatusEffectText(sd, mine.power, mine.strength);
                y += Para("<b>Działa teraz na ciebie</b> (" + left + (mine.power > 1 ? ", stopień mocy " + mine.power : "") + ")" + (now != eff && now != sd.desc ? ": " + now + "." : "."), UIStyle.wrapSmall, UIStyle.gold, x, y + 2, tw, draw) + 2;
            }
            foreach (var rule in e.rules) y += Para("• " + rule, UIStyle.wrapSmall, UIStyle.parchment, x, y + 2, tw, draw) + 1;
            y += 8;

            // skąd się bierze
            y += CodexSection("Skąd się bierze", x, y, w, draw);
            bool any = false;
            foreach (var g in e.sources)
            {
                bool monsters = g.Key == "Istoty";
                if (g.Value.Count == 0 && !(monsters && e.unknownMonsters > 0)) continue;
                any = true;
                string names = CodexList(g.Value, 14);
                if (monsters && e.unknownMonsters > 0)
                {
                    int n = e.unknownMonsters;
                    string unk = n + " " + (names.Length > 0 ? U.Plural(n, "inna istota", "inne istoty", "innych istot") : U.Plural(n, "istota", "istoty", "istot"))
                               + (n == 1 ? ", której" : ", których") + game.Substitute(" jeszcze nie {g:pokonałeś|pokonałaś}");
                    names += (names.Length > 0 ? " oraz " : "") + UIStyle.Col(unk, UIStyle.dim);
                }
                y += Para("<b>" + g.Key + ":</b> " + names + ".", UIStyle.wrapSmall, UIStyle.parchment, x, y, tw, draw) + 2;
            }
            if (!any) y += Para("Nic w świecie gry go nie wywołuje wprost.", UIStyle.wrapSmall, UIStyle.dim, x, y, tw, draw);
            y += 8;

            // co go usuwa
            if (!sd.good || e.cures.Count > 0 || e.weakens.Count > 0)
            {
                y += CodexSection(sd.good ? "Co go kończy" : "Jak się go pozbyć", x, y, w, draw);
                if (e.cures.Count > 0) y += Para("<b>Usuwa:</b> " + CodexList(e.cures, 14) + ".", UIStyle.wrapSmall, UIStyle.good, x, y, tw, draw) + 2;
                if (e.weakens.Count > 0) y += Para("<b>Osłabia:</b> " + CodexList(e.weakens, 14) + ".", UIStyle.wrapSmall, UIStyle.good, x, y, tw, draw) + 2;
                y += Para(e.cures.Count > 0 || e.weakens.Count > 0 ? "Poza tym mija sam, gdy skończy się czas działania." : "Nie ma na niego lekarstwa – mija sam, gdy skończy się czas działania.", UIStyle.wrapSmall, UIStyle.dim, x, y, tw, draw);
                y += 8;
            }
            return y + 6;
        }

        /// <summary>Lista nazw po przecinku, najwyżej max – reszta jako „i N innych”.</summary>
        static string CodexList(List<string> names, int max)
        {
            if (names.Count <= max) return string.Join(", ", names);
            return string.Join(", ", names.GetRange(0, max)) + " i " + (names.Count - max) + " " + U.Plural(names.Count - max, "inny", "inne", "innych");
        }
    }
}
