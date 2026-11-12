// Arthalion RPG - panele: ekwipunek, postać, zdolności i talenty, dziennik, bestiariusz.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 invScroll, charScroll, abScroll, journalScroll, bestScroll;
        int invSel = -1;
        int journalTab;

        Rect PanelRect(float w, float h) { var r = new Rect((VW - w) / 2, Mathf.Max(8, (VH - h) / 2 - 20), w, h); UIRect(r); GUI.Box(r, "", UIStyle.panel); return r; }

        bool CloseButton(Rect r)
        {
            if (GUI.Button(new Rect(r.xMax - 40, r.y + 8, 30, 28), "×", UIStyle.buttonSmall)) { panel = Panel.None; return true; }
            return false;
        }

        // ------------------------------------------------------------------ ekwipunek
        void DrawInventory()
        {
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(980, VW - 20), Mathf.Min(640, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 400, 28), "Ekwipunek", UIStyle.header);
            if (CloseButton(r)) return;
            // sloty
            float sx = r.x + 16, sy = r.y + 50;
            GUI.Label(new Rect(sx, sy, 300, 22), "Założone", UIStyle.labelBold); sy += 26;
            foreach (var slot in Game.EquipSlots)
            {
                var sr = new Rect(sx, sy, 44, 44);
                GUI.Box(sr, "", UIStyle.slot);
                c.equip.TryGetValue(slot, out var st);
                var d = st != null ? db.Item(st.id) : null;
                if (d != null) UIStyle.Icon(new Rect(sr.x + 4, sr.y + 4, 36, 36), SpriteLib.Get("items", d.icon));
                GUI.Label(new Rect(sx + 50, sy + 2, 230, 20), UIStyle.Col(Game.SlotName(slot), UIStyle.dim), UIStyle.labelSmall);
                GUI.Label(new Rect(sx + 50, sy + 20, 230, 22), d != null ? UIStyle.Col(d.name, UIStyle.RarityColor(d.rarity)) : "—", UIStyle.label);
                var row = new Rect(sx, sy, 280, 44);
                if (d != null && row.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, st.q) + "\n" + UIStyle.Col("Kliknij, aby zdjąć.", UIStyle.dim);
                if (d != null && GUI.Button(row, "", GUIStyle.none)) game.Unequip(slot);
                sy += 50;
            }
            var stt = game.stats;
            var prot = new Rect(sx, sy + 4, 280, 78);
            GUI.Label(prot, "Ochrona na trafienie: cięte −" + Num(stt.ArmorReduction("cut")) + " · kłute −" + Num(stt.ArmorReduction("pierce")) + " · obuch. −" + Num(stt.ArmorReduction("blunt")) +
                "\nUnik: " + stt.Evasion + "%   Blok: " + stt.Block + "%\nUdźwig: " + stt.CarryWeight().ToString("0.0") + " / " + stt.CarryCapacity().ToString("0") + " kg\n" + UIStyle.Col(c.gold + " " + db.config.currency, UIStyle.gold) + (c.horse ? "   Koń: " + c.horseName : ""), UIStyle.wrapSmall);
            if (prot.Contains(Event.current.mousePosition)) tooltipText = "<b>Ochrona</b>\nO tyle zmniejsza się każde trafienie danego typu (pancerz × skuteczność materiału × 0,5). Szczegóły i wszystkie odporności – panel postaci (C).";
            // lista
            float lx = r.x + 310, lw = r.width - 310 - 16;
            var lr = new Rect(lx, r.y + 50, lw, r.height - 66);
            GUI.Box(lr, "", UIStyle.panelDark);
            float rowH = 40;
            var view = new Rect(0, 0, lw - 24, Mathf.Max(lr.height - 8, c.inventory.Count * rowH));
            invScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lw - 8, lr.height - 8), invScroll, view);
            for (int i = 0; i < c.inventory.Count; i++)
            {
                var s = c.inventory[i];
                var d = db.Item(s.id);
                if (d == null) continue;
                var row = new Rect(0, i * rowH, view.width, rowH - 2);
                if (i == invSel) { GUI.color = new Color(1, 0.85f, 0.4f, 0.18f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                UIStyle.Icon(new Rect(row.x + 4, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon));
                GUI.Label(new Rect(row.x + 42, row.y + 2, 330, 20), UIStyle.Col(d.name, UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : "") + (s.q > 0 ? UIStyle.Col(" " + new string('★', s.q), UIStyle.gold) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 42, row.y + 20, Mathf.Max(200, row.width - 300), 18), UIStyle.Col(ItemShortStats(d), UIStyle.dim), UIStyle.labelSmall);
                float bx = row.xMax - 250;
                string useTxt = !string.IsNullOrEmpty(d.slot) ? "Załóż" : d.type == "book" ? "Czytaj" : (d.use != null && (d.use.consumed || !string.IsNullOrEmpty(d.use.throwAbility))) ? (!string.IsNullOrEmpty(d.use?.throwAbility) ? "Rzuć" : "Użyj") : null;
                if (useTxt != null && GUI.Button(new Rect(bx, row.y + 6, 70, 26), useTxt, UIStyle.buttonSmall)) { game.UseInventoryItem(i); AfterPlayerAction(); if (game.dialogue != null) { } GUI.EndScrollView(); return; }
                if ((d.use != null || d.type == "consumable") && GUI.Button(new Rect(bx + 74, row.y + 6, 80, 26), "Na pasek", UIStyle.buttonSmall)) AssignHotbar("i:" + d.id);
                if (GUI.Button(new Rect(bx + 158, row.y + 6, 80, 26), "Upuść", UIStyle.buttonSmall)) { if (game.state.mode == "local") game.DropFromInventory(i, Event.current.shift ? s.count : 1); else game.Msg("Na mapie świata nie można upuszczać przedmiotów.", MsgType.Info); GUI.EndScrollView(); return; }
                if (row.Contains(Event.current.mousePosition)) { tooltipText = ItemTip(d, s.q); if (Event.current.type == EventType.MouseDown) invSel = i; }
            }
            GUI.EndScrollView();
        }

        /// <summary>Podpis pod nazwą przedmiotu w ekwipunku: rodzaj + najważniejsze liczby (obrażenia i ich typ, pancerz wg typu obrażeń).</summary>
        public static string ItemShortStats(ItemDef d)
        {
            if (d.weapon != null) return TypeName(d) + " · " + d.weapon.min + "–" + d.weapon.max + " " + GameDB.DamageTypeName(d.weapon.type) + (d.weapon.armorPen > 0 ? ", przebicie " + Mathf.RoundToInt(d.weapon.armorPen * 100) + "%" : "");
            if (d.armor != null)
            {
                string t = TypeName(d);
                if (d.armor.block > 0) t += " · blok " + d.armor.block + "%";
                if (d.armor.armor > 0) t += " · pancerz " + d.armor.armor + " (cięte " + Mathf.RoundToInt(Stats.ArmorFactor(d.armor, "cut") * 100) + "%, kłute " + Mathf.RoundToInt(Stats.ArmorFactor(d.armor, "pierce") * 100) + "%, obuch. " + Mathf.RoundToInt(Stats.ArmorFactor(d.armor, "blunt") * 100) + "%)";
                return t;
            }
            return TypeName(d);
        }

        public static string TypeName(ItemDef d)
        {
            switch (d.type)
            {
                case "weapon": return "broń" + (d.weapon != null ? " · " + Game.WeaponClassName(d.weapon.cls) : "");
                case "armor": return "pancerz · " + Game.SlotName(d.slot);
                case "shield": return "tarcza";
                case "consumable": return "mikstura / użytkowe";
                case "ingredient": return "składnik alchemiczny";
                case "food": return "jedzenie";
                case "ammo": return "amunicja";
                case "material": return "materiał";
                case "quest": return "przedmiot fabularny";
                case "book": return "księga";
                case "tool": return "narzędzie";
                case "mount": return "wierzchowiec";
            }
            return d.type;
        }

        public void AssignHotbar(string entry)
        {
            var c = game.state.pc;
            int idx = c.hotbar.IndexOf(entry);
            if (idx >= 0) { game.Msg("Już jest na pasku (" + ((idx + 1) % 10) + ").", MsgType.Info); return; }
            int free = c.hotbar.IndexOf("");
            if (free < 0) { free = 9; }
            while (c.hotbar.Count <= free) c.hotbar.Add("");
            c.hotbar[free] = entry;
            game.Msg("Dodano do paska (klawisz " + ((free + 1) % 10) + "). PPM na pasku usuwa.", MsgType.Info);
        }

        // ------------------------------------------------------------------ zdolności i talenty
        void DrawAbilities()
        {
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(980, VW - 20), Mathf.Min(660, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 700, 28), "Zdolności i zaklęcia" + (c.talentPoints > 0 ? UIStyle.Col("   Punkty talentów: " + c.talentPoints, UIStyle.gold) : ""), UIStyle.header);
            if (CloseButton(r)) return;
            float half = (r.width - 48) / 2;
            // znane
            var lr = new Rect(r.x + 16, r.y + 50, half, r.height - 66);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Label(new Rect(lr.x + 8, lr.y + 6, 300, 22), "Znane", UIStyle.labelBold);
            float y = lr.y + 32;
            foreach (var id in c.abilities)
            {
                var ab = db.Ability(id);
                if (ab == null) continue;
                var row = new Rect(lr.x + 6, y, half - 12, 40);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 42, row.y + 2, half - 160, 20), ab.name + (ab.kind == "passive" ? UIStyle.Col(" (pasywna)", UIStyle.dim) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 42, row.y + 20, half - 160, 18), UIStyle.Col(ab.kind == "passive" ? "" : (ab.energy > 0 ? "Energia " + ab.energy : "") + (ab.strain > 0 ? " · Piętno " + ab.strain : ""), UIStyle.dim), UIStyle.labelSmall);
                if (ab.kind != "passive" && GUI.Button(new Rect(row.xMax - 96, row.y + 6, 92, 26), "Na pasek", UIStyle.buttonSmall)) AssignHotbar("a:" + id);
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                y += 42;
                if (y > lr.yMax - 40) break;
            }
            // do nauki
            var rr = new Rect(lr.xMax + 16, r.y + 50, half, r.height - 66);
            GUI.Box(rr, "", UIStyle.panelDark);
            GUI.Label(new Rect(rr.x + 8, rr.y + 6, 400, 22), "Talenty do nauki (1 punkt za poziom)", UIStyle.labelBold);
            var avail = game.AvailableTalents();
            avail.RemoveAll(x => c.abilities.Contains(x));
            float vh = avail.Count * 42 + 10;
            abScroll = GUI.BeginScrollView(new Rect(rr.x + 4, rr.y + 30, half - 8, rr.height - 36), abScroll, new Rect(0, 0, half - 30, vh));
            float yy = 0;
            foreach (var id in avail)
            {
                var ab = db.Ability(id);
                if (ab == null) continue;
                var row = new Rect(2, yy, half - 34, 40);
                string err = game.CanLearnTalent(id);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon), err == null ? Color.white : new Color(0.6f, 0.6f, 0.6f));
                GUI.Label(new Rect(row.x + 42, row.y + 2, row.width - 150, 20), ab.name + (!string.IsNullOrEmpty(ab.element) ? " " + UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 42, row.y + 20, row.width - 150, 18), UIStyle.Col(err ?? "Dostępny", err == null ? UIStyle.good : UIStyle.dim), UIStyle.labelSmall);
                GUI.enabled = err == null;
                if (GUI.Button(new Rect(row.xMax - 96, row.y + 6, 92, 26), "Naucz się", UIStyle.buttonSmall)) game.LearnTalent(id);
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                yy += 42;
            }
            GUI.EndScrollView();
        }

        // ------------------------------------------------------------------ dziennik
        void DrawJournal()
        {
            var r = PanelRect(Mathf.Min(980, VW - 20), Mathf.Min(660, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 300, 28), "Dziennik", UIStyle.header);
            if (CloseButton(r)) return;
            string[] tabs = { "Zadania", "Kontrakty", "Zapiski", "Ukończone" };
            for (int i = 0; i < tabs.Length; i++) if (GUI.Button(new Rect(r.x + 200 + i * 130, r.y + 12, 124, 28), tabs[i], journalTab == i ? UIStyle.buttonSel : UIStyle.buttonSmall)) journalTab = i;
            var cr = new Rect(r.x + 16, r.y + 50, r.width - 32, r.height - 66);
            GUI.Box(cr, "", UIStyle.panelDark);
            var sb = new System.Text.StringBuilder();
            if (journalTab == 0 || journalTab == 3)
            {
                var list = new List<QuestState>(game.state.quests.Values);
                list.Sort((a, b) => (db.Quest(b.id)?.main ?? false).CompareTo(db.Quest(a.id)?.main ?? false));
                foreach (var qs in list)
                {
                    bool done = qs.done || qs.failed;
                    if ((journalTab == 0) == done) continue;
                    var q = db.Quest(qs.id);
                    if (q == null) continue;
                    sb.Append(UIStyle.Col((q.main ? "★ " : "") + q.name, q.main ? UIStyle.gold : new Color(0.5f, 0.85f, 1f))).Append(qs.failed ? UIStyle.Col(" (nieudane)", UIStyle.bad) : qs.done ? UIStyle.Col(" (ukończone)", UIStyle.good) : "").Append("\n");
                    sb.Append(UIStyle.Col(q.desc, UIStyle.dim)).Append("\n");
                    if (!done)
                    {
                        var st = game.CurrentStage(qs);
                        if (st != null)
                        {
                            sb.Append("» ").Append(st.text).Append("\n");
                            for (int i = 0; i < st.objectives.Count; i++) sb.Append("   ◦ ").Append(game.ObjectiveText(qs, st.objectives[i], i)).Append("\n");
                            if (st.marker != null) sb.Append(UIStyle.Col("   (miejsce oznaczone na mapie świata: " + game.LocName(st.marker) + ")", UIStyle.dim)).Append("\n");
                        }
                    }
                    sb.Append("\n");
                }
                if (sb.Length == 0) sb.Append(journalTab == 0 ? "Brak aktywnych zadań." : "Nic jeszcze nie ukończono.");
            }
            else if (journalTab == 1)
            {
                foreach (var c in game.state.contracts)
                {
                    if (!c.accepted) continue;
                    sb.Append(UIStyle.Col(c.title, UIStyle.gold)).Append(c.done ? UIStyle.Col(" (zakończony)", UIStyle.dim) : "").Append("\n").Append(c.text).Append("\n");
                    if (!c.done) sb.Append(c.type == "hunt" ? "Postęp: " + c.progress + "/" + c.count : c.type == "gather" ? "Masz: " + game.CountItem(c.target) + "/" + c.count : "Cel: " + game.LocName(c.destLocation)).Append(" · zlecający: ").Append(game.LocName(c.giverLocation)).Append(" · termin: dzień ").Append(c.deadlineDay - game.state.time.day).Append(" od dziś\n");
                    sb.Append("\n");
                }
                if (sb.Length == 0) sb.Append("Brak kontraktów. Zajrzyj na tablicę ogłoszeń w osadzie.");
            }
            else
            {
                for (int i = game.state.journal.Count - 1; i >= 0; i--) sb.Append(game.state.journal[i]).Append("\n\n");
            }
            string txt = sb.ToString();
            float h = UIStyle.wrap.CalcHeight(new GUIContent(txt), cr.width - 40);
            journalScroll = GUI.BeginScrollView(new Rect(cr.x + 8, cr.y + 8, cr.width - 16, cr.height - 16), journalScroll, new Rect(0, 0, cr.width - 40, h + 20));
            GUI.Label(new Rect(0, 0, cr.width - 40, h + 20), txt, UIStyle.wrap);
            GUI.EndScrollView();
        }

        void DrawBestiary()
        {
            var r = PanelRect(Mathf.Min(980, VW - 20), Mathf.Min(660, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 600, 28), "Bestiariusz – istoty, które pokonałeś", UIStyle.header);
            if (CloseButton(r)) return;
            var list = new List<MonsterDef>();
            foreach (var m in db.monsters.Values) if (U.GetOr(game.state.pc.killsByType, m.id) > 0) list.Add(m);
            var cr = new Rect(r.x + 16, r.y + 50, r.width - 32, r.height - 66);
            GUI.Box(cr, "", UIStyle.panelDark);
            float rowH = 74;
            bestScroll = GUI.BeginScrollView(new Rect(cr.x + 6, cr.y + 6, cr.width - 12, cr.height - 12), bestScroll, new Rect(0, 0, cr.width - 36, Mathf.Max(cr.height - 20, list.Count * rowH)));
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                var row = new Rect(0, i * rowH, cr.width - 40, rowH - 4);
                UIStyle.Icon(new Rect(row.x + 4, row.y + 4, 60, 60), SpriteLib.Get("actors", m.sprite));
                var res = new List<string>();
                foreach (var kv in m.resist) if (Mathf.Abs(kv.Value) >= 0.2f) res.Add(GameDB.DamageTypeName(kv.Key) + (kv.Value > 0 ? " +" : " ") + (int)(kv.Value * 100) + "%");
                GUI.Label(new Rect(row.x + 72, row.y + 2, row.width - 80, 22), "<b>" + m.name + "</b>  poz. " + m.level + " · zabite: " + U.GetOr(game.state.pc.killsByType, m.id) + (res.Count > 0 ? UIStyle.Col("  Odporności: " + string.Join(", ", res), UIStyle.dim) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 72, row.y + 24, row.width - 80, 46), UIStyle.Col(m.desc ?? "", UIStyle.dim), UIStyle.wrapSmall);
            }
            if (list.Count == 0) GUI.Label(new Rect(10, 10, 600, 30), "Jeszcze nikogo nie pokonałeś.", UIStyle.label);
            GUI.EndScrollView();
        }
    }
}
