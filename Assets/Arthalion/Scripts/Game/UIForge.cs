// Arthalion RPG - kuźnia: zakładki Naprawa / Ulepszanie / Runy w panelu Rzemiosła (O) oraz usługi kowala za opłatą.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        int forgeTab;                 // 0 wyroby, 1 naprawa, 2 ulepszanie, 3 runy
        ItemStack gearSel;
        string repairMode = "forge";  // forge, kit (zestaw naprawczy) albo id spoiwa (Górniczy Klej, Żmijowy Splot)
        string runeSel;
        bool smithService;            // panel otwarty u kowala – usługi za opłatą
        string smithName;
        Vector2 gearScroll, runeScroll;
        static readonly string[] ForgeTabs = { "Wyroby", "Naprawa", "Ulepszanie", "Runy" };

        void OpenSmithService(string npcName)
        {
            smithService = true; smithName = npcName;
            craftStation = "forge"; forgeTab = 1; gearSel = null; runeSel = null;
            panel = Panel.Craft;
        }

        void OpenRepairKit(string mode = "kit")
        {
            smithService = false; craftStation = "forge"; forgeTab = 1; repairMode = mode; gearSel = null;
            panel = Panel.Craft;
        }

        /// <summary>Pasek zakładek kuźni; zwraca true, jeśli narysowano zakładkę sprzętu (wtedy lista wyrobów się nie rysuje).</summary>
        bool DrawForgeTabs(Rect r, out float top)
        {
            top = r.y + 50;
            if (craftStation != "forge") { smithService = false; return false; }
            var rects = FlowRects(r.x + 16, r.y + 50, 480, 28, 6, ForgeTabs, UIStyle.buttonSmall, 24);
            for (int i = 0; i < ForgeTabs.Length; i++)
            {
                if (smithService && i == 0) continue;
                if (GUI.Button(rects[i], ForgeTabs[i], forgeTab == i ? UIStyle.buttonSel : UIStyle.buttonSmall)) { forgeTab = i; gearSel = null; runeSel = null; }
                if (rects[i].Contains(Event.current.mousePosition))
                    // krótko – szczegóły (stan po naprawie, materiał, czas, szansa, cena) pokazuje panel wybranego przedmiotu
                    tooltipText = i == 0 ? "Wykuwanie przedmiotów, sztab i run z receptur." : i == 1 ? "<b>Naprawa</b>\nPrzywraca wytrzymałość broni i pancerza zużytych w walce."
                        : i == 2 ? "<b>Ulepszanie</b>\nWzmacnia broń lub pancerz o poziom, do +3. Poziom +3 daje drugie gniazdo na runę."
                        : "<b>Runy</b>\nRuna wyryta w broni lub pancerzu daje stały efekt.";
            }
            if (smithService)
            {
                var sr = new Rect(r.x + 520, r.y + 50, r.width - 540, 28);
                GUI.Label(sr, UIStyle.Col("Usługi kowala" + (smithName != null ? ": " + smithName : "") + " · twoje złoto: " + game.state.pc.gold + " " + db.config.currencyShort, UIStyle.gold), UIStyle.labelSmall);
                if (forgeTab == 0) forgeTab = 1;
            }
            top = r.y + 84;
            if (forgeTab == 0) return false;
            DrawGearTab(new Rect(r.x + 16, top, r.width - 32, r.yMax - 16 - top));
            return true;
        }

        List<ItemStack> GearList()
        {
            var c = game.state.pc;
            var res = new List<ItemStack>();
            foreach (var sl in new[] { "weapon", "offhand", "head", "body", "legs" })
                if (c.equip.TryGetValue(sl, out var s) && s != null && Gear.MaxDur(db, s) > 0) res.Add(s);
            foreach (var s in c.inventory) if (Gear.MaxDur(db, s) > 0) res.Add(s);
            return res;
        }

        bool IsEquipped(ItemStack s) { foreach (var kv in game.state.pc.equip) if (kv.Value == s) return true; return false; }

        void DrawGearTab(Rect area)
        {
            var list = GearList();
            if (gearSel != null && !list.Contains(gearSel)) gearSel = null;
            if (gearSel == null && list.Count > 0)
            {
                // domyślnie najbardziej zużyty (naprawa) albo trzymana broń
                gearSel = list[0];
                if (forgeTab == 1) foreach (var s in list) if (Gear.Cond(db, s) < Gear.Cond(db, gearSel)) gearSel = s;
            }
            float lw = Mathf.Min(430, area.width * 0.48f);
            var lr = new Rect(area.x, area.y, lw, area.height);
            GUI.Box(lr, "", UIStyle.panelDark);
            float rowH = 46;
            gearScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lw - 8, lr.height - 8), gearScroll, new Rect(0, 0, lw - 30, Mathf.Max(lr.height - 10, list.Count * rowH)));
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i]; var d = db.Item(s.id);
                var row = new Rect(0, i * rowH, lw - 30, rowH - 4);
                bool sel = s == gearSel;
                if (sel || row.Contains(mouse)) { GUI.color = new Color(1f, 0.85f, 0.45f, sel ? 0.22f : 0.08f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                UIStyle.Icon(new Rect(row.x + 4, row.y + 4, 34, 34), SpriteLib.Get("items", d.icon));
                float cond = Gear.Cond(db, s);
                string tag = IsEquipped(s) ? UIStyle.Col("  (założone)", UIStyle.dim) : "";
                GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 48, 20), UIStyle.Col(Gear.DisplayName(db, s), UIStyle.RarityColor(d.rarity)) + tag, UIStyle.labelSmall);
                var bar = new Rect(row.x + 44, row.y + 24, row.width - 150, 12);
                Color col = cond <= 0.25f ? new Color(0.85f, 0.25f, 0.2f) : cond <= 0.5f ? new Color(0.85f, 0.65f, 0.2f) : new Color(0.35f, 0.7f, 0.35f);
                UIStyle.Bar(bar, cond, col, Gear.Dur(db, s) + "/" + Gear.MaxDur(db, s));
                int slots = Gear.RuneSlots(db, s), used = s.runes?.Count ?? 0;
                GUI.Label(new Rect(row.xMax - 100, row.y + 22, 96, 18), UIStyle.Col("runy " + used + "/" + slots, used > 0 ? UIStyle.magic : UIStyle.dim), UIStyle.labelSmall.Clone(TextAnchor.MiddleRight));
                if (row.Contains(mouse))
                {
                    ItemHover(d, s.q, s);
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0) { gearSel = s; Event.current.Use(); }
                }
            }
            if (list.Count == 0) GUI.Label(new Rect(8, 8, lw - 40, 60), UIStyle.Col("Nie masz broni ani pancerza, które się zużywają.", UIStyle.dim), UIStyle.wrap);
            GUI.EndScrollView();

            var dr = new Rect(lr.xMax + 12, area.y, area.width - lw - 12, area.height);
            GUI.Box(dr, "", UIStyle.panelDark);
            if (gearSel == null) return;
            var gd = db.Item(gearSel.id);
            float x = dr.x + 14, w = dr.width - 28, y = dr.y + 10;
            UIStyle.Icon(new Rect(x, y, 48, 48), SpriteLib.Get("items", gd.icon));
            GUI.Label(new Rect(x + 56, y, w - 56, 24), "<b>" + UIStyle.Col(Gear.DisplayName(db, gearSel), UIStyle.RarityColor(gd.rarity)) + "</b>", UIStyle.label);
            float c0 = Gear.Cond(db, gearSel);
            GUI.Label(new Rect(x + 56, y + 24, w - 56, 20), UIStyle.Col("stan " + Mathf.RoundToInt(c0 * 100) + "% (" + Gear.CondName(c0) + ") · " + Gear.MaterialName(gd.material) + (gearSel.up > 0 ? " · ulepszenie +" + gearSel.up : ""), UIStyle.dim), UIStyle.labelSmall);
            y += 62;
            if (forgeTab == 1) DrawRepairPane(x, y, w, dr);
            else if (forgeTab == 2) DrawUpgradePane(x, y, w, dr);
            else DrawRunePane(x, y, w, dr);
        }

        void Line(float x, ref float y, float w, string text, GUIStyle st = null)
        {
            st = st ?? UIStyle.wrapSmall;
            float h = st.CalcHeight(new GUIContent(text), w);
            GUI.Label(new Rect(x, y, w, h), text, st);
            y += h + 2;
        }

        string Hours(int minutes) => minutes >= 60 ? (minutes / 60) + " h" + (minutes % 60 >= 5 ? " " + (minutes % 60) + " min" : "") : minutes + " min";

        void ActionButton(Rect br, string label, bool can, string why, System.Action act)
        {
            GUI.enabled = can;
            if (GUI.Button(br, label, UIStyle.button)) { act(); AfterPlayerAction(); }
            GUI.enabled = true;
            if (!can && why != null && br.Contains(Event.current.mousePosition)) tooltipText = UIStyle.Col(why, UIStyle.bad);
        }

        void DrawRepairPane(float x, float y, float w, Rect dr)
        {
            string mode = smithService ? "npc" : repairMode;
            if (!smithService)
            {
                // kowadło, zestaw naprawczy i spoiwa alchemiczne (te – gdy je masz albo są wybrane)
                var modes = new List<string> { "forge", "kit" };
                var names = new List<string> { "Przy kowadle", "Zestawem naprawczym (" + game.CountItem("repair_kit") + ")" };
                foreach (var gl in game.RepairGlues())
                    if (game.CountItem(gl.id) > 0 || repairMode == gl.id) { modes.Add(gl.id); names.Add(gl.name + " (" + game.CountItem(gl.id) + ")"); }
                for (int i = 0; i < modes.Count; i++)
                {
                    var br = new Rect(x + (i % 2) * (w / 2 + 2), y + (i / 2) * 30, w / 2 - 2, 26);
                    if (GUI.Button(br, names[i], repairMode == modes[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) repairMode = modes[i];
                    if (br.Contains(Event.current.mousePosition))
                    {
                        var gd2 = db.Item(modes[i]);
                        tooltipText = i == 0 ? "Pełniejsza naprawa przy kowadle: potrzebny materiał (" + db.ItemName(Gear.RepairMaterial(db.Item(gearSel.id), out _)) + ") i czas. Granica: " + Mathf.RoundToInt(game.ForgeRepairCap * 100) + "% (Kowalstwo)."
                            : i == 1 ? "Naprawa w drodze, bez kowadła: +35% wytrzymałości, najwyżej do " + Mathf.RoundToInt(game.KitRepairCap * 100) + "%. Zużywa jeden zestaw, trwa pół godziny."
                            : "Klejenie bez kowadła i bez Kowalstwa: +" + Mathf.RoundToInt(gd2.use.repair * 100) + "% wytrzymałości (do pełna). Zużywa jedną porcję, trwa " + Game.GlueRepairMinutes + " minut.";
                    }
                }
                y += ((modes.Count + 1) / 2) * 30 + 4;
            }
            var p = game.PlanRepair(gearSel, mode);
            Line(x, ref y, w, "Stan: <b>" + Mathf.RoundToInt(p.from * 100) + "%</b> → <b>" + UIStyle.Col(Mathf.RoundToInt(p.to * 100) + "%", p.to > p.from ? UIStyle.good : UIStyle.dim) + "</b>", UIStyle.label);
            if (mode == "npc") Line(x, ref y, w, "Cena: " + UIStyle.Col(p.price + " " + db.config.currencyShort, game.state.pc.gold >= p.price ? UIStyle.gold : UIStyle.bad) + " · czas: 1 h (czekasz w kuźni)");
            else
            {
                if (p.material != null) Line(x, ref y, w, "Zużyjesz: " + db.ItemName(p.material) + " ×" + p.units + UIStyle.Col("  (masz " + game.CountItem(p.material) + ")", game.CountItem(p.material) >= p.units ? UIStyle.good : UIStyle.bad));
                Line(x, ref y, w, "Czas pracy: " + Hours(p.minutes) + UIStyle.Col("  (przerwie ją wróg – wtedy naprawa częściowa)", UIStyle.dim));
                if (mode == "kit" || mode == "forge")
                    Line(x, ref y, w, UIStyle.Col("Granica naprawy " + (mode == "kit" ? "zestawem: " + Mathf.RoundToInt(game.KitRepairCap * 100) : "przy kowadle: " + Mathf.RoundToInt(game.ForgeRepairCap * 100)) + "% – rośnie z Kowalstwem (masz " + (int)game.stats.Skill("smithing") + ").", UIStyle.dim));
                else Line(x, ref y, w, UIStyle.Col("Spoiwo nie wymaga Kowalstwa ani kowadła – i niczego cię nie uczy.", UIStyle.dim));
            }
            if (!p.can && p.why != null) Line(x, ref y, w, UIStyle.Col(p.why, p.from >= 0.995f ? UIStyle.good : UIStyle.bad));
            ActionButton(new Rect(x, dr.yMax - 50, w, 36), mode == "npc" ? "Zleć naprawę (" + p.price + " " + db.config.currencyShort + ")" : mode == "forge" || mode == "kit" ? "Napraw" : "Sklej", p.can, p.why, () => { if (game.Repair(gearSel, mode)) audioManager?.Play("craft", 0.8f); });
        }

        void DrawUpgradePane(float x, float y, float w, Rect dr)
        {
            var d = db.Item(gearSel.id);
            var p = game.PlanUpgrade(gearSel, smithService);
            if (gearSel.up >= Gear.MaxUpgrade) { Line(x, ref y, w, UIStyle.Col("Najwyższy poziom ulepszenia (+" + Gear.MaxUpgrade + ").", UIStyle.good), UIStyle.label); return; }
            Line(x, ref y, w, "Ulepszenie: <b>+" + gearSel.up + " → +" + p.toLevel + "</b>", UIStyle.label);
            Line(x, ref y, w, "Efekt: " + UIStyle.Col(d.weapon != null ? "+7% obrażeń i +1 celności" : (d.armor != null && d.armor.armor > 0 ? "+1 pancerza" : "") + (d.armor != null && d.armor.block > 0 ? (d.armor.armor > 0 ? ", " : "") + "+3% bloku" : ""), UIStyle.good) + ", +10% wytrzymałości" + (p.toLevel == Gear.MaxUpgrade ? UIStyle.Col(", drugie gniazdo na runę", UIStyle.magic) : ""));
            if (smithService)
            {
                Line(x, ref y, w, "Cena: " + UIStyle.Col(p.price + " " + db.config.currencyShort, game.state.pc.gold >= p.price ? UIStyle.gold : UIStyle.bad) + (p.minutes > 0 ? " · czas: " + Hours(p.minutes) : ""));
                Line(x, ref y, w, UIStyle.Col("Kowal ma własne materiały. Zwykły kowal ulepsza do +2.", UIStyle.dim));
            }
            else
            {
                bool skillOk = game.stats.Skill("smithing") >= p.skillReq;
                Line(x, ref y, w, UIStyle.Col((skillOk ? "✔ " : "✖ ") + "Kowalstwo " + p.skillReq + " (masz " + (int)game.stats.Skill("smithing") + ")", skillOk ? UIStyle.good : UIStyle.bad));
                foreach (var kv in p.mats)
                {
                    int have = game.CountItem(kv.Key);
                    Line(x, ref y, w, UIStyle.Col((have >= kv.Value ? "✔ " : "✖ ") + db.ItemName(kv.Key) + " ×" + kv.Value + " (masz " + have + ")", have >= kv.Value ? UIStyle.good : UIStyle.bad));
                }
                Line(x, ref y, w, "Czas pracy: " + Hours(p.minutes) + UIStyle.Col("  (przerwana praca nie zużywa materiałów)", UIStyle.dim));
            }
            if (!p.can && p.why != null) Line(x, ref y, w, UIStyle.Col(p.why, UIStyle.bad));
            ActionButton(new Rect(x, dr.yMax - 50, w, 36), smithService ? "Zleć ulepszenie (" + p.price + " " + db.config.currencyShort + ")" : "Ulepsz", p.can, p.why, () => { if (game.Upgrade(gearSel, smithService)) audioManager?.Play("craft", 0.8f); });
        }

        void DrawRunePane(float x, float y, float w, Rect dr)
        {
            var c = game.state.pc;
            int slots = Gear.RuneSlots(db, gearSel), used = gearSel.runes?.Count ?? 0;
            Line(x, ref y, w, "Gniazda run: <b>" + used + "/" + slots + "</b>" + (slots < 2 ? UIStyle.Col("  (drugie po ulepszeniu do +3)", UIStyle.dim) : ""), UIStyle.label);
            if (gearSel.runes != null) foreach (var rid in gearSel.runes) { var rd = db.Item(rid); if (rd?.rune != null) Line(x, ref y, w, UIStyle.Col("◆ " + rd.name + ": " + RuneEffect(rd.rune), UIStyle.magic)); }
            y += 4;
            var runes = new List<ItemStack>();
            foreach (var s in c.inventory) { var d = db.Item(s.id); if (d?.rune != null && !runes.Exists(r => r.id == s.id)) runes.Add(s); }
            if (runeSel != null && !runes.Exists(r => r.id == runeSel)) runeSel = null;
            GUI.Label(new Rect(x, y, w, 20), "Twoje runy:", UIStyle.labelBold); y += 22;
            float listH = Mathf.Max(60, dr.yMax - 150 - y);
            runeScroll = GUI.BeginScrollView(new Rect(x - 4, y, w + 8, listH), runeScroll, new Rect(0, 0, w - 16, Mathf.Max(listH - 4, runes.Count * 32)));
            for (int i = 0; i < runes.Count; i++)
            {
                var rs = runes[i]; var rd = db.Item(rs.id);
                bool fits = Gear.RuneFits(db.Item(gearSel.id), rd.rune);
                var br = new Rect(4, i * 32, w - 20, 30);
                GUI.enabled = fits;
                if (GUI.Button(br, rd.name + " ×" + game.CountItem(rs.id) + (fits ? "" : " – nie pasuje"), runeSel == rs.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) runeSel = rs.id;
                GUI.enabled = true;
                if (br.Contains(Event.current.mousePosition)) tooltipText = ItemTip(rd, 0);
            }
            if (runes.Count == 0) GUI.Label(new Rect(4, 0, w - 16, 60), UIStyle.Col("Nie masz żadnej runy. Wykujesz je z kamienia runicznego (zakładka Wyroby, gdy znasz recepturę), znajdziesz w ruinach albo kupisz u mistrzów kowalstwa.", UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();
            y = dr.yMax - 100;
            if (runeSel == null) { Line(x, ref y, w, UIStyle.Col("Wybierz runę z listy.", UIStyle.dim)); return; }
            var p = game.PlanRune(gearSel, runeSel, smithService);
            string info = smithService ? "Cena: " + UIStyle.Col(p.price + " " + db.config.currencyShort, c.gold >= p.price ? UIStyle.gold : UIStyle.bad) + " · zawsze się udaje · 1 h"
                : "Szansa powodzenia: " + UIStyle.Col(p.chance + "%", p.chance >= 75 ? UIStyle.good : p.chance >= 50 ? UIStyle.gold : UIStyle.bad) + " · czas: " + Hours(p.minutes) + UIStyle.Col(" (nieudana runa pęka)", UIStyle.dim);
            float infoY = y;
            Line(x, ref y, w, info);
            if (!smithService && new Rect(x, infoY, w, y - infoY).Contains(Event.current.mousePosition))
                tooltipText = "Kowalstwo i Siła Woli zwiększają szansę. Przy porażce pęka runa.";
            ActionButton(new Rect(x, dr.yMax - 50, w, 36), smithService ? "Zleć wyrycie (" + p.price + " " + db.config.currencyShort + ")" : "Wyryj runę", p.can, p.why, () => { if (game.InscribeRune(gearSel, runeSel, smithService)) audioManager?.Play("craft", 0.8f); });
        }
    }
}
