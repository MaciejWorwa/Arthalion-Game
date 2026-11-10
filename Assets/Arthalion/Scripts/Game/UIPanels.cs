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
            GUI.Label(new Rect(sx, sy + 4, 280, 60), "Pancerz: " + stt.Armor + "   Unik: " + stt.Evasion + "   Blok: " + stt.Block + "%\nUdźwig: " + stt.CarryWeight().ToString("0.0") + " / " + stt.CarryCapacity().ToString("0") + " kg\n" + UIStyle.Col(c.gold + " " + db.config.currency, UIStyle.gold) + (c.horse ? "   Koń: " + c.horseName : ""), UIStyle.labelSmall);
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
                GUI.Label(new Rect(row.x + 42, row.y + 20, 330, 18), UIStyle.Col(TypeName(d), UIStyle.dim), UIStyle.labelSmall);
                float bx = row.xMax - 250;
                string useTxt = !string.IsNullOrEmpty(d.slot) ? "Załóż" : d.type == "book" ? "Czytaj" : (d.use != null && (d.use.consumed || !string.IsNullOrEmpty(d.use.throwAbility))) ? (!string.IsNullOrEmpty(d.use?.throwAbility) ? "Rzuć" : "Użyj") : null;
                if (useTxt != null && GUI.Button(new Rect(bx, row.y + 6, 70, 26), useTxt, UIStyle.buttonSmall)) { game.UseInventoryItem(i); AfterPlayerAction(); if (game.dialogue != null) { } GUI.EndScrollView(); return; }
                if ((d.use != null || d.type == "consumable") && GUI.Button(new Rect(bx + 74, row.y + 6, 80, 26), "Na pasek", UIStyle.buttonSmall)) AssignHotbar("i:" + d.id);
                if (GUI.Button(new Rect(bx + 158, row.y + 6, 80, 26), "Upuść", UIStyle.buttonSmall)) { if (game.state.mode == "local") game.DropFromInventory(i, Event.current.shift ? s.count : 1); else game.Msg("Na mapie świata nie można upuszczać przedmiotów.", MsgType.Info); GUI.EndScrollView(); return; }
                if (row.Contains(Event.current.mousePosition)) { tooltipText = ItemTip(d, s.q); if (Event.current.type == EventType.MouseDown) invSel = i; }
            }
            GUI.EndScrollView();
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

        // ------------------------------------------------------------------ postać
        void DrawCharacter()
        {
            var c = game.state.pc;
            var stt = game.stats;
            var r = PanelRect(Mathf.Min(980, VW - 20), Mathf.Min(660, VH - 40));
            var race = db.races[c.race]; var prof = db.professions[c.profession];
            GUI.Label(new Rect(r.x + 16, r.y + 10, 700, 28), c.name + " – " + race.name + ", " + prof.name + ", poziom " + c.level, UIStyle.header);
            if (CloseButton(r)) return;
            float x = r.x + 16, y = r.y + 50;
            GUI.Label(new Rect(x, y, 300, 22), "Atrybuty" + (c.attrPoints > 0 ? UIStyle.Col("  (do rozdania: " + c.attrPoints + ")", UIStyle.gold) : ""), UIStyle.labelBold); y += 26;
            for (int i = 0; i < GameDB.Attributes.Length; i++)
            {
                string a = GameDB.Attributes[i];
                int baseV = U.GetOr(c.attrs, a), v = stt.Attr(a);
                GUI.Label(new Rect(x, y, 120, 24), GameDB.AttributeNames[i], UIStyle.label);
                GUI.Label(new Rect(x + 120, y, 60, 24), "<b>" + v + "</b>" + (v != baseV ? UIStyle.Col(" (" + baseV + ")", UIStyle.dim) : ""), UIStyle.label);
                if (c.attrPoints > 0 && GUI.Button(new Rect(x + 186, y, 26, 24), "+", UIStyle.buttonSmall)) game.RaiseAttribute(a);
                if (new Rect(x, y, 220, 24).Contains(Event.current.mousePosition)) tooltipText = GameDB.AttributeDesc[i];
                y += 27;
            }
            y += 8;
            GUI.Label(new Rect(x, y, 300, 22), "Statystyki", UIStyle.labelBold); y += 24;
            string stats =
                "Życie: " + c.hp + "/" + stt.MaxHp + "   Energia: " + c.energy + "/" + stt.MaxEnergy + "\n" +
                "Celność: " + stt.Accuracy(false) + " (wręcz) / " + stt.Accuracy(true) + " (dystans)\n" +
                "Unik: " + stt.Evasion + "   Pancerz: " + stt.Armor + "   Blok: " + stt.Block + "%\n" +
                "Kryt.: " + stt.Crit + "%   Obrażenia wręcz ×" + stt.MeleeMult.ToString("0.00") + "\n" +
                "Szybkość: " + stt.Speed + "   Pole widzenia: " + stt.Sight(1, false) + "\n" +
                "Ceny u kupców: ×" + stt.PriceFactor().ToString("0.00") + "\n" +
                "PD: " + c.xp + "/" + game.XpForLevel(c.level) + "   Zabite istoty: " + c.kills + "\n" +
                "Sytość: " + (int)c.food + "/100   Zmęczenie: " + (int)c.fatigue + "/100";
            GUI.Label(new Rect(x, y, 300, 170), stats, UIStyle.labelSmall);
            // kolumna 2
            float x2 = r.x + 340; float y2 = r.y + 50;
            GUI.Label(new Rect(x2, y2, 300, 22), "Umiejętności (rosną z praktyką)", UIStyle.labelBold); y2 += 26;
            for (int i = 0; i < GameDB.Skills.Length; i++)
            {
                float v = stt.Skill(GameDB.Skills[i]);
                GUI.Label(new Rect(x2, y2, 140, 22), GameDB.SkillNames[i], UIStyle.labelSmall);
                UIStyle.Bar(new Rect(x2 + 140, y2 + 4, 150, 12), v / 100f, new Color(0.6f, 0.5f, 0.3f), ((int)v).ToString());
                y2 += 22;
            }
            y2 += 10;
            GUI.Label(new Rect(x2, y2, 300, 22), "Piętno żywiołów", UIStyle.labelBold); y2 += 24;
            for (int i = 0; i < GameDB.Elements.Length; i++)
            {
                string el = GameDB.Elements[i];
                float v = U.GetOr(c.strain, el);
                GUI.Label(new Rect(x2, y2, 100, 22), GameDB.ElementNames[i], UIStyle.labelSmall);
                UIStyle.Bar(new Rect(x2 + 100, y2 + 4, 190, 12), v / 100f, SpriteLib.Hex(Game.ElementColor(el)), ((int)v) + "/100");
                y2 += 22;
            }
            y2 += 6;
            string conds = "";
            foreach (var t in stt.activeConditions) if (db.traits.TryGetValue(t, out var td)) conds += "• " + UIStyle.Col(td.name, UIStyle.bad) + ": " + td.desc + "\n";
            foreach (var s in c.scars) if (db.traits.TryGetValue(s, out var td)) conds += "• " + UIStyle.Col(td.name, UIStyle.magic) + " (trwałe): " + td.desc + "\n";
            foreach (var t in race.traits) if (db.traits.TryGetValue(t, out var td)) conds += "• " + UIStyle.Col(td.name, UIStyle.good) + ": " + td.desc + "\n";
            GUI.Label(new Rect(x2, y2, 300, r.yMax - y2 - 10), conds, UIStyle.wrapSmall);
            // kolumna 3: wiara, reputacja
            float x3 = r.x + 660; float y3 = r.y + 50;
            var god = db.God(c.god);
            GUI.Label(new Rect(x3, y3, 300, 22), "Wiara", UIStyle.labelBold); y3 += 24;
            GUI.Label(new Rect(x3, y3, 300, 22), god != null ? "Patron: " + UIStyle.Col(god.name, SpriteLib.Hex(god.color)) : UIStyle.Col("Brak patrona", UIStyle.dim), UIStyle.label); y3 += 24;
            if (god != null) { UIStyle.Bar(new Rect(x3, y3 + 2, 280, 14), c.faith / 100f, SpriteLib.Hex(god.color), "Wiara " + (int)c.faith); y3 += 22; }
            string lic = c.licences.Count > 0 ? "Znamię kapłańskie: " + string.Join(", ", c.licences.ConvertAll(GameDB.ElementName)) : "Brak Znamienia (magia publicznie = herezja)";
            GUI.Label(new Rect(x3, y3, 300, 40), lic, UIStyle.wrapSmall); y3 += 40;
            GUI.Label(new Rect(x3, y3, 300, 22), "Podejrzenie herezji: " + (int)c.heresy + "/100", UIStyle.labelSmall); y3 += 22;
            GUI.Label(new Rect(x3, y3, 300, 22), "Piętno Kainera: " + c.kainerMarks + "/3   Zgony: " + game.state.deaths, UIStyle.labelSmall); y3 += 30;
            GUI.Label(new Rect(x3, y3, 300, 22), "Reputacja", UIStyle.labelBold); y3 += 24;
            foreach (var k in new[] { "ligort", "galithia", "antryian", "mardania" })
            {
                int rep = U.GetOr(game.state.reputation, k);
                string wanted = game.Var("wanted_" + k) > 0 ? UIStyle.Col(" (poszukiwany!)", UIStyle.bad) : "";
                GUI.Label(new Rect(x3, y3, 300, 22), game.KingdomName(k) + ": " + UIStyle.Col(rep.ToString(), rep >= 0 ? UIStyle.good : UIStyle.bad) + wanted, UIStyle.labelSmall);
                y3 += 22;
            }
            y3 += 8;
            GUI.Label(new Rect(x3, y3, 300, 22), "Ojczyzna: " + db.homelands[c.homeland].name, UIStyle.labelSmall);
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
