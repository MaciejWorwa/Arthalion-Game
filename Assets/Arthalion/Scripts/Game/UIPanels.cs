// Arthalion RPG - panele: ekwipunek, postać, zdolności i talenty, dziennik, bestiariusz.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 invScroll, charScroll, abScroll, journalScroll, bestScroll;
        int journalTab;
        bool showDoneContracts;

        Rect PanelRect(float w, float h) { var r = new Rect((VW - w) / 2, Mathf.Max(8, (VH - h) / 2 - 20), w, h); UIRect(r); GUI.Box(r, "", UIStyle.panel); return r; }

        bool CloseButton(Rect r)
        {
            if (GUI.Button(new Rect(r.xMax - 40, r.y + 8, 30, 28), "×", UIStyle.buttonSmall)) { panel = Panel.None; return true; }
            return false;
        }

        // ------------------------------------------------------------------ ekwipunek: założone po lewej, siatka z filtrami i sortowaniem, szczegóły po prawej
        static readonly string[] InvTabs = { "Wszystko", "Broń", "Pancerz", "Mikstury", "Jedzenie", "Składniki", "Materiały", "Księgi", "Inne" };
        static readonly string[] InvSorts = { "rodzaj", "nazwa", "wartość", "waga", "rzadkość", "ostatnio zdobyte" };
        int invTab, invSort;
        string invSearch = "";
        ItemStack invSelStack;
        string invSelSlot;

        static int InvCat(ItemDef d)
        {
            if (d.type == "weapon" || d.type == "ammo") return 1;
            if (d.armor != null || d.type == "shield" || (!string.IsNullOrEmpty(d.slot) && d.slot != "weapon")) return 2;
            switch (d.type)
            {
                case "consumable": return 3;
                case "food": return 4;
                case "ingredient": return 5;
                case "material": case "rune": return 6;
                case "book": return 7;
            }
            return 8;
        }
        static int RarityRank(string r) => r == "legendary" ? 3 : r == "rare" ? 2 : r == "uncommon" ? 1 : 0;

        string UseLabel(ItemDef d)
        {
            if (!string.IsNullOrEmpty(d.slot)) return "Załóż";
            if (d.type == "book") return "Czytaj";
            if (d.tags.Contains("lamp_fuel")) return "Napełnij latarnię";
            if (d.tags.Contains("repair_kit")) return "Napraw sprzęt…";
            if (d.use != null && !string.IsNullOrEmpty(d.use.throwAbility)) return "Rzuć";
            if (d.use != null && (d.use.consumed || d.use.food > 0 || d.use.heal > 0 || d.use.statuses.Count > 0 || !string.IsNullOrEmpty(d.use.script))) return d.type == "food" ? "Zjedz" : "Użyj";
            return null;
        }

        void InvUse(ItemStack s)
        {
            int i = game.state.pc.inventory.IndexOf(s);
            if (i < 0) return;
            UseSound(db.Item(s.id));
            game.UseInventoryItem(i);
            AfterPlayerAction();
        }

        void InvDrop(ItemStack s, bool all)
        {
            if (game.state.mode != "local") { game.Msg("Na mapie świata nie można upuszczać przedmiotów.", MsgType.Info); return; }
            int i = game.state.pc.inventory.IndexOf(s);
            if (i < 0) return;
            game.DropFromInventory(i, all ? s.count : 1);
            AfterPlayerAction();
        }

        void OpenInvMenu(ItemStack s, ItemDef d)
        {
            var menu = NewMenu(d.name + (s.count > 1 ? " ×" + s.count : ""));
            string use = UseLabel(d);
            if (use != null) menu.items.Add(Item(use, () => InvUse(s)));
            if (d.use != null || d.type == "consumable" || d.type == "food")
            {
                menu.items.Add(new CtxItem
                {
                    label = "Na pasek", sub = true,
                    act = () =>
                    {
                        var sm = NewMenu("Na który klawisz?");
                        sm.pos = menu.rect.position + new Vector2(24, 0);
                        var c = game.state.pc;
                        for (int k = 0; k < 10; k++)
                        {
                            int slot = k;
                            string cur = slot < c.hotbar.Count ? c.hotbar[slot] : "";
                            string curName = string.IsNullOrEmpty(cur) ? "pusty" : cur.StartsWith("a:") ? db.Ability(cur.Substring(2))?.name : db.Item(cur.Substring(2))?.name;
                            sm.items.Add(Item(((slot + 1) % 10) + "  " + UIStyle.Col(curName ?? "", UIStyle.dim), () => SetHotbar(slot, "i:" + d.id)));
                        }
                        ShowMenu(sm);
                    }
                });
            }
            bool local = game.state.mode == "local";
            menu.items.Add(Item("Upuść", () => InvDrop(s, false), local, local ? null : "Na mapie świata nie można upuszczać."));
            if (s.count > 1) menu.items.Add(Item("Upuść wszystkie (" + s.count + ")", () => InvDrop(s, true), local));
            menu.items.Add(Item("Obejrzyj", () => { invSelStack = s; invSelSlot = null; }));
            ShowMenu(menu);
        }

        void DrawInventory()
        {
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(1120, VW - 20), Mathf.Min(690, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 400, 28), "Ekwipunek", UIStyle.header);
            if (CloseButton(r)) return;
            var ev = Event.current;
            var mouse = ev.mousePosition;
            if (ev.type == EventType.MouseDown) GUIUtility.keyboardControl = 0;   // klik poza wyszukiwarką oddaje klawiaturę grze
            if (invSelStack != null && !c.inventory.Contains(invSelStack)) invSelStack = null;

            // ---- założone (lewa kolumna, ułożone jak sylwetka)
            float lx = r.x + 16, ly = r.y + 48, lw = 252;
            GUI.Label(new Rect(lx, ly, lw, 22), "Założone", UIStyle.labelBold); ly += 26;
            string[] doll = { "weapon", "offhand", "head", "body", "cloak", "legs", "amulet", "ring" };
            float slotH = Mathf.Clamp((r.yMax - ly - 120) / doll.Length, 40, 50);
            if (slotNameStyle == null) { slotNameStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 11 }; slotItemStyle = new GUIStyle(UIStyle.wrapSmall) { fontSize = 13, clipping = TextClipping.Clip }; }
            for (int row = 0; row < doll.Length; row++)
                {
                    string slot = doll[row];
                    var slotCell = new Rect(lx, ly + row * slotH, lw, slotH - 4);
                    float bs = slotH - 4;
                    var box = new Rect(slotCell.x, slotCell.y, bs, bs);
                    c.equip.TryGetValue(slot, out var st);
                    var d = st != null ? db.Item(st.id) : null;
                    bool sel = invSelSlot == slot && d != null;
                    GUI.Box(box, "", UIStyle.slot);
                    if (sel) { GUI.color = new Color(1, 0.85f, 0.4f, 0.3f); GUI.DrawTexture(box, SpriteLib.White); GUI.color = Color.white; }
                    if (d != null) { RarityFrame(box, d.rarity); UIStyle.Icon(new Rect(box.x + 4, box.y + 4, bs - 8, bs - 8), SpriteLib.Get("items", d.icon)); }
                    if (slotCell.Contains(mouse)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.08f); GUI.DrawTexture(slotCell, SpriteLib.White); GUI.color = Color.white; }
                    float tx = slotCell.x + bs + 8, tw = lw - bs - 10;
                    GUI.Label(new Rect(tx, slotCell.y, tw, 15), UIStyle.Col(Game.SlotName(slot), UIStyle.dim), slotNameStyle);
                    string nm = d != null ? Gear.DisplayName(db, st) + (st.q > 0 ? " " + new string('★', st.q) : "") : "—";
                    if (d != null) GearBar(new Rect(box.x + 3, box.yMax - 5, bs - 6, 3), st);
                    GUI.Label(new Rect(tx, slotCell.y + 14, tw, slotH - 18), UIStyle.Col(nm, d != null ? UIStyle.RarityColor(d.rarity) : UIStyle.dim), slotItemStyle);
                    if (slotCell.Contains(mouse) && d != null)
                    {
                        tooltipText = ItemTip(d, st.q, st) + "\n" + UIStyle.Col("Klik – szczegóły · dwuklik – zdejmij · PPM – opcje", UIStyle.dim);
                        if (ev.type == EventType.MouseDown)
                        {
                            if (ev.button == 1)
                            {
                                var s2 = slot;
                                var menu = NewMenu(d.name);
                                menu.items.Add(Item("Zdejmij", () => { game.Unequip(s2); AfterPlayerAction(); }));
                                menu.items.Add(Item("Obejrzyj", () => { invSelSlot = s2; invSelStack = null; }));
                                ShowMenu(menu);
                            }
                            else if (ev.clickCount >= 2) { game.Unequip(slot); AfterPlayerAction(); }
                            else { invSelSlot = slot; invSelStack = null; }
                            ev.Use();
                        }
                    }
                }
            ly += doll.Length * slotH + 4;
            var stt = game.stats;
            var prot = new Rect(lx, ly, lw, 56);
            GUI.Label(new Rect(lx, ly, lw, 18), "<b>Ochrona</b> (mniej obrażeń na trafienie)", UIStyle.labelSmall);
            GUI.Label(new Rect(lx, ly + 18, lw, 18), "cięte −" + Num(stt.ArmorReduction("cut")) + " · kłute −" + Num(stt.ArmorReduction("pierce")) + " · obuch. −" + Num(stt.ArmorReduction("blunt")), UIStyle.labelSmall);
            GUI.Label(new Rect(lx, ly + 36, lw, 18), "Unik " + stt.Evasion + "% · Blok " + stt.Block + "%", UIStyle.labelSmall);
            if (prot.Contains(mouse)) tooltipText = "<b>Ochrona</b>\nO tyle zmniejsza się każde trafienie danego typu: 1 punkt pancerza = 1 obrażenie mniej, mnożone przez skuteczność materiału (np. kolczuga 125% na cięcia, 60% na grot i obuch). Szczegóły i wszystkie odporności – panel postaci (C).";
            ly += 60;
            float cw = stt.CarryWeight(), cap = stt.CarryCapacity();
            var wb = new Rect(lx, ly, lw, 16);
            UIStyle.Bar(wb, cw / Mathf.Max(1, cap), cw > cap ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.55f, 0.5f, 0.35f), "Udźwig " + cw.ToString("0.0") + " / " + cap.ToString("0") + " kg");
            if (wb.Contains(mouse)) tooltipText = "<b>Udźwig</b>\nPo przekroczeniu: Przeciążenie (−35 szybkości, −10% uniku), wolniejsza podróż pieszo. Założony ekwipunek waży połowę.";
            ly += 22;
            GUI.Label(new Rect(lx, ly, lw, 20), UIStyle.Col(Game.Money(c.gold), UIStyle.gold), UIStyle.labelSmall);
            if (c.horse)
            {
                var hr = new Rect(lx, ly + 18, lw, 20);
                GUI.Label(hr, "Koń: " + game.HorseDesc(), new GUIStyle(UIStyle.labelSmall) { clipping = TextClipping.Clip });
                if (hr.Contains(mouse)) tooltipText = "<b>Koń</b>\n" + game.HorseDesc() + "\nPodróż konno jest szybsza; koń nie walczy w lochach. Sprzedasz go w stajni.";
            }

            // ---- środek: filtry, sortowanie, wyszukiwanie, siatka
            float gx = lx + lw + 16, gw = r.width - lw - 300 - 48, gy = r.y + 48;
            var counts = new int[InvTabs.Length];
            foreach (var s in c.inventory) { var d = db.Item(s.id); if (d == null) continue; counts[0]++; counts[InvCat(d)]++; }
            var tabRects = FlowRects(gx, gy, gw, 26, 3, InvTabs, UIStyle.buttonSmall, 12);
            for (int t = 0; t < InvTabs.Length; t++)
            {
                GUI.enabled = t == 0 || counts[t] > 0;
                var tr = tabRects[t];
                if (GUI.Button(tr, InvTabs[t], invTab == t ? UIStyle.buttonSel : UIStyle.buttonSmall)) invTab = t;
                GUI.enabled = true;
                if (tr.Contains(mouse)) tooltipText = InvTabs[t] + ": " + counts[t] + (counts[t] == 1 ? " przedmiot" : " przedm.");
            }
            gy = tabRects[tabRects.Length - 1].yMax + 6;
            GUI.Label(new Rect(gx, gy + 3, 60, 22), "Sortuj:", UIStyle.labelSmall);
            if (GUI.Button(new Rect(gx + 52, gy, 150, 24), InvSorts[invSort] + "  ▾", UIStyle.buttonSmall)) invSort = (invSort + 1) % InvSorts.Length;
            GUI.Label(new Rect(gx + 214, gy + 3, 60, 22), "Szukaj:", UIStyle.labelSmall);
            invSearch = GUI.TextField(new Rect(gx + 268, gy, Mathf.Max(80, gw - 268), 24), invSearch ?? "", 30, new GUIStyle(UIStyle.textField) { fontSize = 13 });
            gy += 30;
            var list = new List<ItemStack>();
            foreach (var s in c.inventory)
            {
                var d = db.Item(s.id);
                if (d == null) continue;
                if (invTab != 0 && InvCat(d) != invTab) continue;
                if (!string.IsNullOrEmpty(invSearch) && d.name.IndexOf(invSearch, StringComparison.OrdinalIgnoreCase) < 0) continue;
                list.Add(s);
            }
            var order = new Dictionary<ItemStack, int>();
            for (int k = 0; k < c.inventory.Count; k++) order[c.inventory[k]] = k;
            list.Sort((a, b) =>
            {
                var da = db.Item(a.id); var dbb = db.Item(b.id);
                int cmp = 0;
                switch (invSort)
                {
                    case 0: cmp = InvCat(da).CompareTo(InvCat(dbb)); break;
                    case 2: cmp = (dbb.value * b.count).CompareTo(da.value * a.count); break;
                    case 3: cmp = (dbb.weight * b.count).CompareTo(da.weight * a.count); break;
                    case 4: cmp = RarityRank(dbb.rarity).CompareTo(RarityRank(da.rarity)); break;
                    case 5: return order[b].CompareTo(order[a]);
                }
                return cmp != 0 ? cmp : string.Compare(da.name, dbb.name, StringComparison.CurrentCulture);
            });
            var gr = new Rect(gx, gy, gw, r.yMax - 16 - gy);
            GUI.Box(gr, "", UIStyle.panelDark);
            float cell = 56, gap = 4;
            int cols = Mathf.Max(1, Mathf.FloorToInt((gw - 24 + gap) / (cell + gap)));
            int rows = (list.Count + cols - 1) / cols;
            var view = new Rect(0, 0, gw - 24, Mathf.Max(gr.height - 10, rows * (cell + gap) + 4));
            invScroll = GUI.BeginScrollView(new Rect(gr.x + 5, gr.y + 5, gw - 10, gr.height - 10), invScroll, view);
            var lm = Event.current.mousePosition;
            for (int k = 0; k < list.Count; k++)
            {
                var s = list[k]; var d = db.Item(s.id);
                var cr = new Rect((k % cols) * (cell + gap) + 2, (k / cols) * (cell + gap) + 2, cell, cell);
                GUI.Box(cr, "", UIStyle.slot);
                if (s == invSelStack) { GUI.color = new Color(1, 0.85f, 0.4f, 0.32f); GUI.DrawTexture(cr, SpriteLib.White); GUI.color = Color.white; }
                RarityFrame(cr, d.rarity);
                UIStyle.Icon(new Rect(cr.x + 7, cr.y + 7, 42, 42), SpriteLib.Get("items", d.icon));
                if (s.count > 1) GUI.Label(new Rect(cr.x, cr.yMax - 18, cell - 4, 16), "<b>" + s.count + "</b>", new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.LowerRight, fontSize = 12 });
                if (s.q > 0) GUI.Label(new Rect(cr.x + 3, cr.y + 1, cell, 14), UIStyle.Col(new string('★', s.q), UIStyle.gold), new GUIStyle(UIStyle.labelSmall) { fontSize = 10 });
                if (s.up > 0) GUI.Label(new Rect(cr.x, cr.y + 1, cell - 4, 14), UIStyle.Col("<b>+" + s.up + "</b>", UIStyle.gold), new GUIStyle(UIStyle.labelSmall) { fontSize = 11, alignment = TextAnchor.UpperRight });
                GearBar(new Rect(cr.x + 4, cr.yMax - 5, cell - 8, 3), s);
                if (cr.Contains(lm))
                {
                    ItemHover(d, s.q, s);
                    if (ev.type == EventType.MouseDown)
                    {
                        if (ev.button == 1) { invSelStack = s; invSelSlot = null; OpenInvMenu(s, d); }
                        else if (ev.clickCount >= 2 && UseLabel(d) != null) { invSelStack = s; InvUse(s); }
                        else { invSelStack = s; invSelSlot = null; }
                        ev.Use();
                    }
                }
            }
            if (list.Count == 0) GUI.Label(new Rect(8, 8, gw - 40, 40), UIStyle.Col(c.inventory.Count == 0 ? "Plecak jest pusty." : "Nic nie pasuje do filtra.", UIStyle.dim), UIStyle.label);
            GUI.EndScrollView();

            // ---- prawa kolumna: szczegóły zaznaczonego przedmiotu
            var dr = new Rect(r.xMax - 300 - 16, r.y + 48, 300, r.height - 64);
            GUI.Box(dr, "", UIStyle.panelDark);
            ItemDef sd = null; int sq = 0; ItemStack ss = null;
            if (invSelStack != null) { ss = invSelStack; sd = db.Item(ss.id); sq = ss.q; }
            ItemStack inst = ss;
            if (ss == null && invSelSlot != null && c.equip.TryGetValue(invSelSlot, out var est) && est != null) { sd = db.Item(est.id); sq = est.q; inst = est; }
            if (sd == null)
            {
                GUI.Label(new Rect(dr.x + 14, dr.y + 14, dr.width - 28, 160), UIStyle.Col("Kliknij przedmiot, aby zobaczyć szczegóły.\n\nDwuklik – użyj / załóż / zdejmij.\nPPM – więcej opcji (na pasek, upuść).\nNajedź na broń lub pancerz, by porównać z tym, co masz założone.", UIStyle.dim), UIStyle.wrapSmall);
                return;
            }
            float y = dr.y + 10;
            var ib = new Rect(dr.x + 12, y, 64, 64);
            GUI.Box(ib, "", UIStyle.slot); RarityFrame(ib, sd.rarity);
            UIStyle.Icon(new Rect(ib.x + 6, ib.y + 6, 52, 52), SpriteLib.Get("items", sd.icon));
            GUI.Label(new Rect(dr.x + 84, y + 2, dr.width - 96, 44), UIStyle.Col("<b>" + (inst != null ? Gear.DisplayName(db, inst) : sd.name) + "</b>", UIStyle.RarityColor(sd.rarity)) + (ss != null && ss.count > 1 ? " ×" + ss.count : "") + (sq > 0 ? " " + UIStyle.Col(new string('★', sq), UIStyle.gold) : ""), new GUIStyle(UIStyle.wrap) { fontSize = 15 });
            GUI.Label(new Rect(dr.x + 84, y + 44, dr.width - 96, 20), UIStyle.Col(TypeName(sd) + " · " + Num(sd.weight) + " kg · " + (inst != null ? Gear.Value(db, inst) : sd.value) + " " + db.config.currencyShort, UIStyle.dim), UIStyle.labelSmall);
            y += 74;
            string tip = ItemTip(sd, sq, inst);
            float th = Mathf.Min(UIStyle.wrapSmall.CalcHeight(new GUIContent(tip), dr.width - 28), dr.yMax - y - 120);
            GUI.Label(new Rect(dr.x + 14, y, dr.width - 28, th), tip, UIStyle.wrapSmall);
            float by = dr.yMax - 112;
            if (ss != null)
            {
                string use = UseLabel(sd);
                if (use != null && GUI.Button(new Rect(dr.x + 12, by, dr.width - 24, 32), use, UIStyle.button)) { InvUse(ss); return; }
                by += 36;
                bool usable = sd.use != null || sd.type == "consumable" || sd.type == "food";
                GUI.enabled = usable;
                if (GUI.Button(new Rect(dr.x + 12, by, (dr.width - 30) / 2, 28), "Na pasek", UIStyle.buttonSmall)) AssignHotbar("i:" + sd.id);
                GUI.enabled = game.state.mode == "local";
                if (GUI.Button(new Rect(dr.x + 18 + (dr.width - 30) / 2, by, (dr.width - 30) / 2, 28), "Upuść", UIStyle.buttonSmall)) { InvDrop(ss, false); return; }
                by += 32;
                if (ss.count > 1 && GUI.Button(new Rect(dr.x + 12, by, dr.width - 24, 28), "Upuść wszystkie (" + ss.count + ")", UIStyle.buttonSmall)) { InvDrop(ss, true); return; }
                GUI.enabled = true;
            }
            else if (invSelSlot != null)
            {
                if (GUI.Button(new Rect(dr.x + 12, by, dr.width - 24, 32), "Zdejmij", UIStyle.button)) { game.Unequip(invSelSlot); AfterPlayerAction(); invSelSlot = null; }
            }
        }

        GUIStyle slotNameStyle, slotItemStyle;

        /// <summary>Cienki pasek stanu pod ikoną: wytrzymałość (zielony→czerwony) albo paliwo światła (pomarańczowy). Pełne – bez paska.</summary>
        void GearBar(Rect r, ItemStack s)
        {
            float v; Color col;
            if (Gear.MaxDur(db, s) > 0) { v = Gear.Cond(db, s); col = v <= 0.25f ? new Color(0.9f, 0.25f, 0.2f) : v <= 0.5f ? new Color(0.95f, 0.75f, 0.25f) : new Color(0.45f, 0.85f, 0.4f); }
            else if (Gear.MaxFuel(db, s) > 0) { v = Gear.Fuel(db, s) / (float)Gear.MaxFuel(db, s); col = new Color(1f, 0.6f, 0.2f); }
            else return;
            if (v >= 0.995f) return;
            GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(r, SpriteLib.White);
            GUI.color = col; GUI.DrawTexture(new Rect(r.x, r.y, Mathf.Max(1, r.width * v), r.height), SpriteLib.White);
            GUI.color = Color.white;
        }

        /// <summary>Układa przyciski w wierszach o szerokości w (zawijanie), rozciągając każdy wiersz do pełnej szerokości.
        /// Szerokość przycisku = szerokość napisu + pad, więc tekst nigdy się nie przycina.</summary>
        public static Rect[] FlowRects(float x, float y, float w, float h, float gap, string[] labels, GUIStyle style, float pad)
        {
            var res = new Rect[labels.Length];
            var widths = new float[labels.Length];
            for (int i = 0; i < labels.Length; i++) widths[i] = Mathf.Min(w, style.CalcSize(new GUIContent(labels[i])).x + pad);
            int start = 0; float cy = y;
            while (start < labels.Length)
            {
                float sum = 0; int end = start;
                while (end < labels.Length && (end == start || sum + gap + widths[end] <= w)) { sum += (end > start ? gap : 0) + widths[end]; end++; }
                float extra = (w - sum) / (end - start);
                float cx = x;
                for (int i = start; i < end; i++) { res[i] = new Rect(cx, cy, widths[i] + extra, h); cx += widths[i] + extra + gap; }
                start = end; cy += h + gap;
            }
            return res;
        }

        static void RarityFrame(Rect r, string rarity)
        {
            if (string.IsNullOrEmpty(rarity) || rarity == "common") return;
            var col = UIStyle.RarityColor(rarity); col.a = 0.8f;
            GUI.color = col;
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, 2), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.x + 1, r.yMax - 3, r.width - 2, 2), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.xMax - 3, r.y + 1, 2, r.height - 2), SpriteLib.White);
            GUI.color = Color.white;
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
                case "rune": return "runa";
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
                // kontrakty jako wiersze: postęp, termin, rezygnacja; zakończone ukryte, chyba że zaznaczono filtr
                showDoneContracts = GUI.Toggle(new Rect(r.x + 726, r.y + 16, 200, 22), showDoneContracts, " Pokaż zakończone", UIStyle.toggle);
                var list = new List<ContractState>();
                foreach (var c in game.state.contracts) if (c.accepted && (showDoneContracts || !c.done)) list.Add(c);
                float rowH = 92;
                journalScroll = GUI.BeginScrollView(new Rect(cr.x + 8, cr.y + 8, cr.width - 16, cr.height - 16), journalScroll, new Rect(0, 0, cr.width - 40, Mathf.Max(cr.height - 20, list.Count * rowH)));
                for (int i = 0; i < list.Count; i++)
                {
                    var c = list[i];
                    var row = new Rect(0, i * rowH, cr.width - 40, rowH - 6);
                    GUI.Box(row, "", UIStyle.slot);
                    string status = c.abandoned ? UIStyle.Col("  (porzucony)", UIStyle.bad) : c.done ? UIStyle.Col("  (zakończony)", UIStyle.good) : "";
                    GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 180, 22), UIStyle.Col("<b>" + c.title + "</b>", c.done ? UIStyle.dim : UIStyle.gold) + status, UIStyle.label);
                    GUI.Label(new Rect(row.x + 10, row.y + 26, row.width - 180, 36), c.text, UIStyle.wrapSmall);
                    if (!c.done)
                    {
                        string prog = c.type == "hunt" ? "Postęp: " + c.progress + "/" + c.count : c.type == "gather" ? "Masz: " + game.CountItem(c.target) + "/" + c.count : "Cel: " + game.LocName(c.destLocation);
                        int left = c.deadlineDay - game.state.time.day;
                        GUI.Label(new Rect(row.x + 10, row.y + 64, row.width - 180, 18), UIStyle.Col(prog + " · zlecający: " + game.LocName(c.giverLocation) + " · nagroda " + c.reward + " " + db.config.currencyShort + " · " + (left >= 0 ? "zostało " + left + " dni" : "po terminie"), left < 2 ? UIStyle.bad : UIStyle.dim), UIStyle.labelSmall);
                        var br = new Rect(row.xMax - 160, row.y + 28, 150, 28);
                        if (GUI.Button(br, "Zrezygnuj", UIStyle.buttonSmall)) { game.AbandonContract(c); GUI.EndScrollView(); return; }
                        if (br.Contains(Event.current.mousePosition)) tooltipText = "Porzucasz kontrakt – zwalnia miejsce (możesz mieć 5 naraz), ale zleceniodawcy zapamiętają (reputacja −1).";
                    }
                }
                if (list.Count == 0) GUI.Label(new Rect(4, 4, 600, 40), "Brak aktywnych kontraktów. Zajrzyj na tablicę ogłoszeń w osadzie.", UIStyle.label);
                GUI.EndScrollView();
                return;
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
