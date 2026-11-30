// Arthalion RPG - panele: ekwipunek, postać, zdolności i talenty, dziennik, bestiariusz.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 invScroll, charScroll, knownAbilitiesScroll, abScroll, journalScroll, bestScroll;
        int journalTab;
        bool showDoneContracts;

        Rect PanelRect(float w, float h) { var r = new Rect((VW - w) / 2, Mathf.Max(8, (VH - h) / 2 - 20), w, h); UIRect(r); GUI.Box(r, "", UIStyle.panel); return r; }

        bool CloseButton(Rect r)
        {
            if (GUI.Button(new Rect(r.xMax - 40, r.y + 8, 30, 28), "×", UIStyle.buttonSmall)) { panel = Panel.None; return true; }
            return false;
        }

        // ------------------------------------------------------------------ ekwipunek: założone po lewej, siatka z filtrami i sortowaniem, szczegóły po prawej
        static readonly string[] InvTabs = { "Wszystko", "Broń", "Pancerz", "Biżuteria", "Mikstury", "Jedzenie", "Składniki", "Materiały", "Przybory", "Księgi", "Inne" };
        static readonly string[] InvSorts = { "własna kolejność", "rodzaj", "nazwa", "wartość", "waga", "rzadkość", "ostatnio zdobyte" };
        enum SortMenu { None, Inventory, Chest, StorageBackpack, Shop, Ingredients, RecipeOrder, RecipeType }
        SortMenu sortMenu;
        Rect sortMenuRect;
        const int SortRowHeight = 25;

        string[] ItemSortOptions(SortMenu menu) => menu switch
        {
            SortMenu.Ingredients => IngredientSorts,
            SortMenu.RecipeOrder => RecipeSorts,
            SortMenu.RecipeType => RecipeTypes,
            _ => InvSorts
        };

        void DrawItemSortButton(Rect button, int sort, SortMenu menu, string prefix = "")
        {
            var options = ItemSortOptions(menu);
            if (GUI.Button(button, prefix + options[sort] + "  ▾", sortMenu == menu ? UIStyle.buttonSel : UIStyle.buttonSmall))
            {
                GUIUtility.keyboardControl = 0;
                sortMenu = menu;
            }
            if (sortMenu == menu)
            {
                int height = options.Length * SortRowHeight;
                float top = button.yMax + 2 + height <= VH ? button.yMax + 2 : button.y - height - 2;
                sortMenuRect = new Rect(button.x, top, button.width, height);
            }
        }

        void HandleItemSortMenu()
        {
            if (sortMenu == SortMenu.None) return;
            var owner = sortMenu switch
            {
                SortMenu.Inventory => Panel.Inventory,
                SortMenu.Shop => Panel.Shop,
                SortMenu.Ingredients or SortMenu.RecipeOrder or SortMenu.RecipeType => Panel.Craft,
                _ => Panel.Storage
            };
            bool recipeMenu = sortMenu == SortMenu.RecipeOrder || sortMenu == SortMenu.RecipeType;
            if (panel != owner || (sortMenu == SortMenu.Shop && qtyMode != null) || (sortMenu == SortMenu.Ingredients && craftStation != "alchemy")
                || (recipeMenu && (!ShowRecipeFilters || recipeListStation != craftStation)))
            {
                sortMenu = SortMenu.None;
                return;
            }

            var e = Event.current;
            if (e.type == EventType.ScrollWheel && sortMenuRect.Contains(e.mousePosition))
            {
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown && !(e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)) return;
            if (e.type == EventType.MouseDown && e.button == 0 && sortMenuRect.Contains(e.mousePosition))
            {
                int choice = (int)(e.mousePosition.y - sortMenuRect.y) / SortRowHeight;
                switch (sortMenu)
                {
                    case SortMenu.Inventory: invSort = choice; break;
                    case SortMenu.Chest: storageSortA = choice; break;
                    case SortMenu.StorageBackpack: storageSortB = choice; break;
                    case SortMenu.Shop:
                        shopSort = choice;
                        shopScrollB = Vector2.zero;
                        break;
                    case SortMenu.Ingredients:
                        ingredientSort = (IngredientOrder)choice;
                        craftScroll2 = Vector2.zero;
                        break;
                    case SortMenu.RecipeOrder:
                        RecipeFilters.order = (RecipeOrder)choice;
                        craftScroll = Vector2.zero;
                        break;
                    case SortMenu.RecipeType:
                        RecipeFilters.type = choice;
                        craftScroll = Vector2.zero;
                        break;
                }
            }
            sortMenu = SortMenu.None;
            e.Use();
        }

        void DrawItemSortMenu()
        {
            if (sortMenu == SortMenu.None || Event.current.type != EventType.Repaint) return;
            int current = sortMenu switch
            {
                SortMenu.Inventory => invSort,
                SortMenu.Chest => storageSortA,
                SortMenu.Shop => shopSort,
                SortMenu.Ingredients => (int)ingredientSort,
                SortMenu.RecipeOrder => (int)RecipeFilters.order,
                SortMenu.RecipeType => RecipeFilters.type,
                _ => storageSortB
            };
            var options = ItemSortOptions(sortMenu);
            GUI.Box(sortMenuRect, "", UIStyle.panel);
            for (int i = 0; i < options.Length; i++)
            {
                var row = new Rect(sortMenuRect.x, sortMenuRect.y + i * SortRowHeight, sortMenuRect.width, SortRowHeight);
                bool highlight = i == current || row.Contains(Event.current.mousePosition);
                GUI.Box(row, options[i], highlight ? UIStyle.buttonSel : UIStyle.buttonSmall);
            }
        }

        int invTab, invSort;
        string invSearch = "";
        ItemStack invSelStack;
        string invSelSlot;
        // przeciąganie w ekwipunku: stos z plecaka albo założone miejsce; aktywne po przesunięciu myszy o kilka pikseli
        ItemStack dragStack;
        string dragSlot, dragHint;
        Vector2 dragStart, dragMouse;
        bool dragActive;
        bool hotbarShown;
        readonly Rect[] hotbarSlotRects = new Rect[CharacterData.HotbarSlots];

        // przybory: narzędzia, źródła światła, opatrunki i przedmioty obrzędowe (nie mikstury i nie pancerz)
        static readonly string[] SupplyIds = { "bandage", "holy_water", "incense", "magic_incense" };

        /// <summary>Kategoria w ekwipunku (indeks zakładki InvTabs).</summary>
        static int InvCat(ItemDef d)
        {
            if (d.type == "weapon" || d.type == "ammo" || d.id == "throwing_knives") return 1;
            if (d.type == "tool" || System.Array.IndexOf(SupplyIds, d.id) >= 0 || d.tags.Contains("repair_kit") || d.tags.Contains("lamp_fuel") || (d.use != null && d.use.repair > 0)) return 8;
            if (d.slot == "amulet" || d.slot == "ring") return 3;
            if (d.type == "armor" || d.type == "shield") return 2;
            switch (d.type)
            {
                case "consumable": return 4;
                case "food": return 5;
                case "ingredient": return 6;
                case "material": case "rune": return 7;
                case "book": return 9;
            }
            return 10;
        }
        static int RarityRank(string r) => r == "legendary" ? 3 : r == "rare" ? 2 : r == "uncommon" ? 1 : 0;

        string UseLabel(ItemDef d)
        {
            if (!string.IsNullOrEmpty(d.slot)) return "Załóż";
            if (d.type == "ammo") return game.CountAmmo(Game.AmmoFamily(d)) > game.CountItem(d.id) && game.AmmoInUse(Game.AmmoFamily(d)) != d.id ? "Strzelaj tą amunicją" : null;
            if (d.type == "book") return "Czytaj";
            if (d.id == "lich_phylactery") return game.CheckCond("recipe:r_rune_end") ? null : "Odczytaj znaki";
            if (d.tags.Contains("lamp_fuel")) return "Napełnij latarnię";
            if (d.tags.Contains("repair_kit") || (d.use != null && d.use.repair > 0)) return "Napraw sprzęt…";
            if (d.id == "holy_water" && game.player != null && game.player.Has("grave_scent")) return "Obmyj się";
            if (d.use != null && !string.IsNullOrEmpty(d.use.throwAbility)) return "Rzuć";
            if (d.use != null && d.tags.Contains("drink")) return "Wypij";
            if (d.use != null && d.use.statuses.Exists(e => e.status.StartsWith("coat_"))) return "Nałóż na broń";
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
                    label = "Na pasek " + HotbarPageLabel, sub = true,
                    act = () =>
                    {
                        var sm = NewMenu("Pasek " + HotbarPageLabel + " – wybierz klawisz");
                        sm.pos = menu.rect.position + new Vector2(24, 0);
                        var slots = game.state.pc.ActiveHotbar;
                        for (int k = 0; k < slots.Count; k++)
                        {
                            int slot = k;
                            string cur = slots[slot];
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

        // ------------------------------------------------------------------ przeciąganie przedmiotów
        void BeginInvDrag(ItemStack s, string slot, Vector2 at) { dragStack = s; dragSlot = slot; dragStart = at; dragActive = false; dragHint = null; }
        void CancelInvDrag() { dragStack = null; dragSlot = null; dragActive = false; dragHint = null; }

        bool InvCanMerge(ItemStack s, ItemStack t) => s != null && t != null && s != t && t.Stacks(s) && t.count < (db.Item(t.id)?.stack ?? 1);

        int HotbarSlotAt(Vector2 m)
        {
            if (!hotbarShown) return -1;
            for (int i = 0; i < hotbarSlotRects.Length; i++) if (hotbarSlotRects[i].Contains(m)) return i;
            return -1;
        }

        /// <summary>Porządek wyświetlania plecaka wg wybranego sortowania (0 = własna kolejność, czyli kolejność listy).</summary>
        Comparison<ItemStack> InvComparison(List<ItemStack> inv) => InvComparison(inv, invSort);

        /// <summary>Porządek listy przedmiotów wg sortowania z <see cref="InvSorts"/>.</summary>
        Comparison<ItemStack> InvComparison(List<ItemStack> inv, int sort)
        {
            var order = new Dictionary<ItemStack, int>();
            for (int k = 0; k < inv.Count; k++) order[inv[k]] = k;
            return (a, b) =>
            {
                var da = db.Item(a.id); var dbb = db.Item(b.id);
                if (sort == 0 || da == null || dbb == null) return order[a].CompareTo(order[b]);
                if (sort == 6) return order[b].CompareTo(order[a]);
                int cmp = 0;
                switch (sort)
                {
                    case 1: cmp = InvCat(da).CompareTo(InvCat(dbb)); break;
                    case 3: cmp = (dbb.value * b.count).CompareTo(da.value * a.count); break;
                    case 4: cmp = (dbb.weight * b.count).CompareTo(da.weight * a.count); break;
                    case 5: cmp = RarityRank(dbb.rarity).CompareTo(RarityRank(da.rarity)); break;
                }
                if (cmp == 0) cmp = string.Compare(da.name, dbb.name, StringComparison.CurrentCulture);
                return cmp != 0 ? cmp : order[a].CompareTo(order[b]);
            };
        }

        /// <summary>Przed ręcznym przestawianiem utrwala to, co gracz widzi: plecak dostaje bieżące sortowanie jako własną kolejność.</summary>
        void MaterializeInvOrder()
        {
            if (invSort == 0) return;
            var inv = game.state.pc.inventory;
            var all = new List<ItemStack>(inv);
            all.Sort(InvComparison(inv));
            inv.Clear(); inv.AddRange(all);
            invSort = 0;
        }

        void HandleInvDrag(Rect panelR, Rect gridR, string dollHover, ItemStack cellHover, bool cellAfter, Vector2 mouse)
        {
            if (dragStack == null && dragSlot == null) return;
            var ev = Event.current;
            var c = game.state.pc;
            if (ev.type == EventType.MouseDrag)
            {
                if (!dragActive && (mouse - dragStart).sqrMagnitude > 36) dragActive = true;
                if (dragActive) ev.Use();
            }
            if (!dragActive) { if (ev.rawType == EventType.MouseUp) CancelInvDrag(); return; }
            var d = db.Item(dragStack != null ? dragStack.id : c.equip[dragSlot].id);
            if (d == null) { CancelInvDrag(); return; }
            // co się stanie po upuszczeniu: podpowiedź przy kursorze i właściwe działanie
            string hint = null, fail = null; Action act = null;
            int hb = panelR.Contains(mouse) ? -1 : HotbarSlotAt(mouse);
            if (dollHover != null)
            {
                if (dragStack == null) { }
                else if (string.IsNullOrEmpty(d.slot)) fail = "Tego nie da się założyć";
                else if (d.slot != dollHover) fail = "To się zakłada w miejscu: " + Game.SlotName(d.slot);
                else
                {
                    hint = c.equip.TryGetValue(dollHover, out var cur) && cur != null ? "Załóż zamiast: " + db.ItemName(cur.id) : "Załóż";
                    var st = dragStack; string slot = d.slot;
                    act = () => { UseSound(d); game.Equip(c.inventory.IndexOf(st)); invSelStack = null; invSelSlot = c.equip.ContainsKey(slot) ? slot : null; AfterPlayerAction(); };
                }
            }
            else if (gridR.Contains(mouse))
            {
                var tgt = cellHover; bool after = cellAfter;
                if (dragSlot != null)
                {
                    hint = "Zdejmij";
                    string slot = dragSlot;
                    act = () =>
                    {
                        if (tgt != null) MaterializeInvOrder();
                        int at = tgt != null ? c.inventory.IndexOf(tgt) + (after ? 1 : 0) : -1;
                        game.Unequip(slot, true, at); invSelSlot = null; AfterPlayerAction();
                    };
                }
                else if (tgt != dragStack)
                {
                    hint = InvCanMerge(dragStack, tgt) ? "Połącz w stos" : tgt != null ? "Przestaw tutaj" : "Przestaw na koniec";
                    var st = dragStack;
                    act = () => { MaterializeInvOrder(); game.MoveInventoryItem(st, tgt, after); invSelStack = c.inventory.Contains(st) ? st : tgt; invSelSlot = null; };
                }
            }
            else if (hb >= 0 && dragStack != null)
            {
                if (d.use != null || d.type == "consumable" || d.type == "food")
                {
                    hint = "Na pasek " + HotbarPageLabel + " – klawisz " + ((hb + 1) % 10);
                    string id = d.id; int slot = hb;
                    act = () => SetHotbar(slot, "i:" + id);
                }
                else fail = "Tego nie użyjesz z paska";
            }
            dragHint = fail != null ? UIStyle.Col(fail, UIStyle.bad) : hint;
            if (ev.rawType == EventType.MouseUp)
            {
                CancelInvDrag();
                if (act != null) act();
                else if (fail != null) game.Msg(fail + ".", MsgType.Info);
                ev.Use();
            }
            else if (ev.type == EventType.MouseDown) { CancelInvDrag(); ev.Use(); }   // PPM albo zgubione puszczenie przycisku – anuluj
        }

        /// <summary>Przeciągany przedmiot przy kursorze (rysowany nad panelem, pod menu kontekstowym).</summary>
        void DrawInvDragGhost()
        {
            if (panel != Panel.Inventory) { if (dragStack != null || dragSlot != null) CancelInvDrag(); return; }
            if (!dragActive) return;
            tooltipText = null; tooltipCompare = null;
            var c = game.state.pc;
            ItemStack st = dragStack;
            if (st == null && dragSlot != null) c.equip.TryGetValue(dragSlot, out st);
            var d = st != null ? db.Item(st.id) : null;
            if (d == null) return;
            var m = Event.current.mousePosition;
            var ir = new Rect(m.x - 24, m.y - 24, 48, 48);
            GUI.color = new Color(1, 1, 1, 0.85f);
            GUI.Box(ir, "", UIStyle.slot);
            UIStyle.Icon(new Rect(ir.x + 4, ir.y + 4, 40, 40), SpriteLib.Get("items", d.icon));
            GUI.color = Color.white;
            if (st.count > 1) GUI.Label(new Rect(ir.x, ir.yMax - 18, ir.width - 4, 16), "<b>" + st.count + "</b>", new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.LowerRight, fontSize = 12 });
            if (string.IsNullOrEmpty(dragHint)) return;
            var size = UIStyle.labelSmall.CalcSize(new GUIContent(dragHint));
            var hr = new Rect(m.x + 30, m.y - 11, size.x + 16, 22);
            if (hr.xMax > VW - 4) hr.x = m.x - 30 - hr.width;
            GUI.Box(hr, "", UIStyle.panelDark);
            GUI.Label(new Rect(hr.x + 8, hr.y + 2, size.x + 4, 18), dragHint, UIStyle.labelSmall);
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
            if (dragStack != null && !c.inventory.Contains(dragStack)) CancelInvDrag();
            if (dragSlot != null && !(c.equip.TryGetValue(dragSlot, out var dragEq) && dragEq != null)) CancelInvDrag();
            var dragDef = dragActive ? db.Item(dragStack != null ? dragStack.id : c.equip[dragSlot].id) : null;
            string dollHover = null;

            // ---- założone (lewa kolumna, ułożone jak sylwetka)
            float lx = r.x + 16, ly = r.y + 48, lw = 252;
            GUI.Label(new Rect(lx, ly, 96, 22), "Założone", UIStyle.labelBold);
            // dwa zestawy broni (jak w Titan Quest): przycisk drugiego zestawu zamienia broń w rękach; zakładasz zawsze do zestawu w rękach
            for (int k = 0; k < 2; k++)
            {
                var sb = new Rect(lx + lw - 152 + k * 76, ly - 1, 74, 24);
                bool act = c.weaponSet == k;
                if (GUI.Button(sb, "Zestaw " + (k == 0 ? "I" : "II"), act ? UIStyle.buttonSel : UIStyle.buttonSmall) && !act) SwapWeaponSetsUI();
                if (sb.Contains(mouse)) tooltipText = "<b>Zestaw broni " + (k == 0 ? "I" : "II") + "</b>" + (act ? " – w rękach: " + game.ActiveSetDesc() : " – na plecach: " + game.OtherSetDesc())
                    + UIStyle.Col("\nDwa zestawy broni i drugiej ręki – np. kusza oraz miecz z tarczą. Klawisz T (albo ten przycisk) zamienia je w pół tury.\nŻeby ustawić drugi zestaw: przełącz się na niego i załóż broń jak zwykle.", UIStyle.dim);
            }
            ly += 26;
            string[] doll = { "weapon", "offhand", "head", "body", "cloak", "legs", "amulet", "ring" };
            bool showMount = c.horse || game.OwnsMammoth || game.Companion != null;   // zwierzęta: koń/mamut i towarzysz
            float slotH = Mathf.Clamp((r.yMax - ly - (showMount ? 226 : 120)) / doll.Length, showMount ? 36 : 40, 50);
            if (slotNameStyle == null)
            {
                slotNameStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 11, padding = new RectOffset(2, 2, 0, 0) };
                slotItemStyle = new GUIStyle(UIStyle.wrapSmall) { fontSize = 13, padding = new RectOffset(2, 2, 0, 0), clipping = TextClipping.Clip };
                slotItemSmall = new GUIStyle(slotItemStyle) { fontSize = 12 };
            }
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
                    if (slotCell.Contains(mouse)) { dollHover = slot; GUI.color = new Color(1f, 0.85f, 0.45f, 0.08f); GUI.DrawTexture(slotCell, SpriteLib.White); GUI.color = Color.white; }
                    if (dragDef != null && dragStack != null && (dragDef.slot == slot || dollHover == slot))
                    {
                        // podczas przeciągania: pasujące miejsce świeci na zielono, niepasujące pod kursorem – na czerwono
                        bool fits = dragDef.slot == slot;
                        GUI.color = fits ? new Color(0.45f, 0.9f, 0.4f, dollHover == slot ? 0.3f : 0.12f) : new Color(0.9f, 0.3f, 0.25f, 0.22f);
                        GUI.DrawTexture(slotCell, SpriteLib.White); GUI.color = Color.white;
                    }
                    float tx = slotCell.x + bs + 8, tw = lw - bs - 10;
                    GUI.Label(new Rect(tx, slotCell.y + 1, tw, 14), UIStyle.Col(Game.SlotName(slot), UIStyle.dim), slotNameStyle);
                    string nm = d != null ? Gear.DisplayName(db, st) + (st.q > 0 ? " " + new string('★', st.q) : "") : "—";
                    if (d != null) GearBar(new Rect(box.x + 3, box.yMax - 5, bs - 6, 3), st);
                    // nazwa w dwóch wierszach; gdy się nie mieści – mniejsza czcionka, a w ostateczności skrót „…” (pełna nazwa w dymku)
                    var nr = new Rect(tx, slotCell.y + 15, tw, slotCell.yMax - slotCell.y - 15);
                    var ns = slotItemStyle;
                    if (ns.CalcHeight(new GUIContent(nm), nr.width) > nr.height + 0.5f) { ns = slotItemSmall; nm = UIStyle.Fit(ns, nm, nr.width, nr.height); }
                    GUI.Label(nr, UIStyle.Col(nm, d != null ? UIStyle.RarityColor(d.rarity) : UIStyle.dim), ns);
                    if (slotCell.Contains(mouse) && d != null && !dragActive)
                    {
                        tooltipText = ItemTipShort(d, st.q, st) + "\n" + UIStyle.Col("Klik – szczegóły · dwuklik – zdejmij", UIStyle.dim);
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
                            else { invSelSlot = slot; invSelStack = null; BeginInvDrag(null, slot, mouse); }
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
            if (prot.Contains(mouse)) tooltipText = "<b>Ochrona</b>\n1 punkt pancerza zmniejsza obrażenia o 1, z uwzględnieniem skuteczności materiału (np. kolczuga 125% na cięcia, 60% na grot i obuch). Pancerz i tarcza zostawiają co najmniej 1 punkt obrażeń z trafienia. Szczegóły i wszystkie odporności – panel postaci (C).";
            ly += 60;
            float cw = stt.CarryWeight(), cap = stt.CarryCapacity();
            var wb = new Rect(lx, ly, lw, 16);
            UIStyle.Bar(wb, cw / Mathf.Max(1, cap), cw > cap ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.55f, 0.5f, 0.35f), "Udźwig " + cw.ToString("0.0") + " / " + cap.ToString("0") + " kg");
            if (wb.Contains(mouse)) tooltipText = "<b>Udźwig</b>\nPo przekroczeniu: Przeciążenie (−35 szybkości, −10% uniku), wolniejsza podróż pieszo. Najwięcej " + game.CarryLimit.ToString("0") + " kg (125%) – ponad to nic nie podniesiesz i nie ruszysz się z miejsca. Założony ekwipunek waży połowę.";
            ly += 22;
            GUI.Label(new Rect(lx, ly, lw, 20), UIStyle.Col(Game.Money(c.gold), UIStyle.gold), UIStyle.labelSmall);
            if (showMount) DrawAnimals(lx, ly + 18, lw, r.yMax - 6, mouse);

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
            DrawItemSortButton(new Rect(gx + 52, gy, 150, 24), invSort, SortMenu.Inventory);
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
            list.Sort(InvComparison(c.inventory));
            var gr = new Rect(gx, gy, gw, r.yMax - 16 - gy);
            GUI.Box(gr, "", UIStyle.panelDark);
            var scrollR = new Rect(gr.x + 5, gr.y + 5, gw - 10, gr.height - 10);
            var scrollbar = GUI.skin.verticalScrollbar;
            // Rezerwuj miejsce na pionowy pasek, żeby siatka mieściła się również w pełnym plecaku.
            float viewWidth = Mathf.Max(0, scrollR.width - scrollbar.fixedWidth - scrollbar.margin.left);
            float cell = 56, gap = 4;
            int cols = Mathf.Max(1, Mathf.FloorToInt(viewWidth / (cell + gap)));
            int rows = (list.Count + cols - 1) / cols;
            var view = new Rect(0, 0, viewWidth, Mathf.Max(scrollR.height, rows * (cell + gap) + 4));
            bool inGrid = scrollR.Contains(mouse);
            ItemStack cellHover = null; bool cellAfter = false;
            if (dragActive && ev.type == EventType.MouseDrag && inGrid)   // przeciąganie przy krawędzi przewija siatkę
            {
                if (mouse.y > scrollR.yMax - 26) invScroll.y += 12;
                else if (mouse.y < scrollR.y + 26) invScroll.y = Mathf.Max(0, invScroll.y - 12);
            }
            invScroll = GUI.BeginScrollView(scrollR, invScroll, view);
            var lm = Event.current.mousePosition;
            for (int k = 0; k < list.Count; k++)
            {
                var s = list[k]; var d = db.Item(s.id);
                var cr = new Rect((k % cols) * (cell + gap) + 2, (k / cols) * (cell + gap) + 2, cell, cell);
                bool hover = inGrid && new Rect(cr.x - gap / 2, cr.y - gap / 2, cell + gap, cell + gap).Contains(lm);
                if (hover) { cellHover = s; cellAfter = lm.x > cr.center.x; }
                GUI.Box(cr, "", UIStyle.slot);
                if (s == invSelStack) { GUI.color = new Color(1, 0.85f, 0.4f, 0.32f); GUI.DrawTexture(cr, SpriteLib.White); GUI.color = Color.white; }
                RarityFrame(cr, d.rarity);
                UIStyle.Icon(new Rect(cr.x + 7, cr.y + 7, 42, 42), SpriteLib.Get("items", d.icon));
                if (s.count > 1) GUI.Label(new Rect(cr.x, cr.yMax - 19, cell - 4, 17), "<b>" + s.count + "</b>", new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.LowerRight, fontSize = 12 });
                if (s.q > 0) GUI.Label(new Rect(cr.x + 3, cr.y + 1, cell, 14), UIStyle.Col(new string('★', s.q), UIStyle.gold), new GUIStyle(UIStyle.labelSmall) { fontSize = 10 });
                if (s.up > 0) GUI.Label(new Rect(cr.x, cr.y + 1, cell - 4, 14), UIStyle.Col("<b>+" + s.up + "</b>", UIStyle.gold), new GUIStyle(UIStyle.labelSmall) { fontSize = 11, alignment = TextAnchor.UpperRight });
                GearBar(new Rect(cr.x + 4, cr.yMax - 5, cell - 8, 3), s);
                if (dragActive)
                {
                    if (s == dragStack) { GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(cr, SpriteLib.White); GUI.color = Color.white; }
                    else if (hover)
                    {
                        if (dragStack != null && InvCanMerge(dragStack, s)) { GUI.color = new Color(1f, 0.85f, 0.35f, 0.35f); GUI.DrawTexture(cr, SpriteLib.White); }
                        else { GUI.color = new Color(1f, 0.85f, 0.35f, 0.95f); GUI.DrawTexture(new Rect(cellAfter ? cr.xMax + gap / 2 - 2 : cr.x - gap / 2 - 1, cr.y - 2, 3, cell + 4), SpriteLib.White); }
                        GUI.color = Color.white;
                    }
                }
                else if (hover && cr.Contains(lm))
                {
                    ItemHover(d, s.q, s);
                    if (ev.type == EventType.MouseDown)
                    {
                        if (ev.button == 1) { invSelStack = s; invSelSlot = null; OpenInvMenu(s, d); }
                        else if (ev.clickCount >= 2 && UseLabel(d) != null) { invSelStack = s; InvUse(s); }
                        else { invSelStack = s; invSelSlot = null; BeginInvDrag(s, null, mouse); }
                        ev.Use();
                    }
                }
            }
            if (list.Count == 0) GUI.Label(new Rect(8, 8, gw - 40, 40), UIStyle.Col(c.inventory.Count == 0 ? "Plecak jest pusty." : "Nic nie pasuje do filtra.", UIStyle.dim), UIStyle.label);
            GUI.EndScrollView();
            HandleInvDrag(r, scrollR, dollHover, cellHover, cellAfter, mouse);

            // ---- prawa kolumna: szczegóły zaznaczonego przedmiotu
            var dr = new Rect(r.xMax - 300 - 16, r.y + 48, 300, r.height - 64);
            GUI.Box(dr, "", UIStyle.panelDark);
            ItemDef sd = null; int sq = 0; ItemStack ss = null;
            if (invSelStack != null) { ss = invSelStack; sd = db.Item(ss.id); sq = ss.q; }
            ItemStack inst = ss;
            if (ss == null && invSelSlot != null && c.equip.TryGetValue(invSelSlot, out var est) && est != null) { sd = db.Item(est.id); sq = est.q; inst = est; }
            if (sd == null)
            {
                GUI.Label(new Rect(dr.x + 14, dr.y + 14, dr.width - 28, 240), UIStyle.Col("Kliknij przedmiot, aby zobaczyć szczegóły.\n\nDwuklik – użyj / załóż / zdejmij.\nPPM – więcej opcji (na pasek, upuść).\nPrzeciągnij – zmień kolejność, połącz stosy, załóż (na miejsce po lewej), zdejmij (do plecaka) albo przypisz do paska szybkiego dostępu.\nNajedź na broń lub pancerz, by porównać z tym, co masz założone.", UIStyle.dim), UIStyle.wrapSmall);
                return;
            }
            float y = dr.y + 10;
            var ib = new Rect(dr.x + 12, y, 64, 64);
            GUI.Box(ib, "", UIStyle.slot); RarityFrame(ib, sd.rarity);
            UIStyle.Icon(new Rect(ib.x + 6, ib.y + 6, 52, 52), SpriteLib.Get("items", sd.icon));
            GUI.Label(new Rect(dr.x + 84, y + 2, dr.width - 96, 44), UIStyle.Col("<b>" + (inst != null ? Gear.DisplayName(db, inst) : sd.name) + "</b>", UIStyle.RarityColor(sd.rarity)) + (ss != null && ss.count > 1 ? " ×" + ss.count : "") + (sq > 0 ? " " + UIStyle.Col(new string('★', sq), UIStyle.gold) : ""), new GUIStyle(UIStyle.wrap) { fontSize = 15 });
            string wv = " · " + Num(sd.weight) + " kg · " + (inst != null ? Gear.Value(db, inst) : sd.value) + " " + db.config.currencyShort;   // waga i cena zawsze w całości, skraca się najwyżej rodzaj
            GUI.Label(new Rect(dr.x + 84, y + 44, dr.width - 96, 20), UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, TypeName(sd), dr.width - 96 - UIStyle.labelSmall.CalcSize(new GUIContent(wv)).x, 20) + wv, UIStyle.dim), UIStyle.labelSmall);
            y += 74;
            string tip = ItemTip(sd, sq, inst);
            // stany, które przedmiot nakłada lub leczy – kafelki prowadzą do opisu w Pomocy (H → Stany)
            var stIds = ItemStatusIds(sd);
            Rect[] stR = null; float stH = 0;
            if (stIds.Count > 0)
            {
                var stLabels = new string[stIds.Count];
                for (int i = 0; i < stIds.Count; i++) stLabels[i] = db.Status(stIds[i]).name;
                stR = FlowRects(dr.x + 14, 0, dr.width - 28, 22, 4, stLabels, UIStyle.labelSmall, 16);
                stH = 20 + stR[stR.Length - 1].yMax + 4;
            }
            float th = Mathf.Min(UIStyle.wrapSmall.CalcHeight(new GUIContent(tip), dr.width - 28), dr.yMax - y - 120 - stH);
            GUI.Label(new Rect(dr.x + 14, y, dr.width - 28, th), tip, UIStyle.wrapSmall);
            if (stR != null)
            {
                float sy = y + th + 4;
                GUI.Label(new Rect(dr.x + 14, sy, dr.width - 28, 18), UIStyle.Col("Stany – kliknij, by przeczytać, co robią:", UIStyle.dim), UIStyle.labelSmall);
                sy += 20;
                for (int i = 0; i < stIds.Count; i++)
                {
                    var st = db.Status(stIds[i]);
                    var cr = new Rect(stR[i].x, sy + stR[i].y, stR[i].width, stR[i].height);
                    Color col = st.good ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.62f, 0.4f);
                    bool hov = cr.Contains(Event.current.mousePosition);
                    GUI.color = new Color(col.r, col.g, col.b, hov ? 0.32f : 0.16f); GUI.DrawTexture(cr, SpriteLib.White);
                    GUI.color = new Color(col.r, col.g, col.b, 0.6f); GUI.DrawTexture(new Rect(cr.x, cr.y, 2, cr.height), SpriteLib.White); GUI.color = Color.white;
                    GUI.Label(new Rect(cr.x + 7, cr.y, cr.width - 8, cr.height), UIStyle.Col(st.name, col), UIStyle.labelSmall);
                    if (hov) tooltipText = "<b>" + st.name + "</b>\n" + UIStyle.Col(CodexClickHint, UIStyle.dim);
                    CodexClick(cr, stIds[i]);
                }
            }
            float by = dr.yMax - 112;
            if (ss != null)
            {
                string use = UseLabel(sd);
                if (use != null && GUI.Button(new Rect(dr.x + 12, by, dr.width - 24, 32), use, UIStyle.button)) { InvUse(ss); return; }
                by += 36;
                bool usable = sd.use != null || sd.type == "consumable" || sd.type == "food";
                GUI.enabled = usable;
                if (GUI.Button(new Rect(dr.x + 12, by, (dr.width - 30) / 2, 28), "Na pasek " + HotbarPageLabel, UIStyle.buttonSmall)) AssignHotbar("i:" + sd.id);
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

        /// <summary>Stany ze spisu, które przedmiot nakłada (użycie, trafienie, rzut, runa), usuwa albo osłabia – bez powtórzeń.</summary>
        List<string> ItemStatusIds(ItemDef d)
        {
            var res = new List<string>();
            void Add(string id) { id = game.CodexIdFor(id); if (id != null && !res.Contains(id)) res.Add(id); }
            if (d.use != null)
            {
                foreach (var e in d.use.statuses) { Add(e.status); if (e.status != null && e.status.StartsWith("coat_")) Add(e.status.Substring(5)); }
                var ta = string.IsNullOrEmpty(d.use.throwAbility) ? null : db.Ability(d.use.throwAbility);
                if (ta != null) foreach (var e in ta.effects) Add(e.status);
                foreach (var c in d.use.cure) Add(c);
                foreach (var kv in d.use.weaken) Add(kv.Key);
            }
            if (d.rune != null) foreach (var e in d.rune.onHit) Add(e.status);
            return res;
        }

        GUIStyle slotNameStyle, slotItemStyle, slotItemSmall;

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
            if (d.id == "bandage") return "opatrunek";
            if (d.id == "incense" || d.id == "magic_incense") return "kadzidło";
            if (d.id == "holy_water") return "woda święcona (rzucana)";
            if (d.id == "throwing_knives") return "broń rzucana";
            switch (d.type)
            {
                case "weapon": return "broń" + (d.weapon != null ? " · " + Game.WeaponClassName(d.weapon.cls) : "");
                case "armor": return d.slot == "amulet" ? "amulet" : d.slot == "ring" ? "pierścień" : "pancerz · " + Game.SlotName(d.slot);
                case "shield": return "tarcza";
                case "consumable":
                    if (d.use != null && !string.IsNullOrEmpty(d.use.throwAbility)) return "preparat rzucany (bomba, gaz)";
                    if (d.use != null && d.use.repair > 0) return "spoiwo do naprawy sprzętu";
                    if (d.use != null && d.use.script == "glow_trail") return "atrament";
                    if (d.use != null && d.use.statuses.Exists(x => x.status != null && x.status.StartsWith("coat_"))) return "olej / trucizna na broń";
                    if (d.name.StartsWith("Maść") || d.name.StartsWith("Balsam") || d.name.StartsWith("Pasta")) return "maść";
                    return "mikstura";
                case "ingredient": return "składnik alchemiczny";
                case "food": return "jedzenie";
                case "ammo": return "amunicja";
                case "material": return "materiał";
                case "quest": return "przedmiot fabularny";
                case "book": return "księga";
                case "tool": return d.light > 0 ? "źródło światła" : d.tags.Contains("lamp_fuel") ? "paliwo do latarni" : d.tags.Contains("repair_kit") ? "zestaw naprawczy" : "narzędzie";
                case "mount": return "wierzchowiec";
                case "rune": return "runa";
            }
            return d.type;
        }

        public void AssignHotbar(string entry)
        {
            var slots = game.state.pc.ActiveHotbar;
            int idx = slots.IndexOf(entry);
            if (idx >= 0) { game.Msg("Już jest na pasku " + HotbarPageLabel + " (klawisz " + ((idx + 1) % 10) + ").", MsgType.Info); return; }
            int free = slots.IndexOf("");
            if (free < 0)
            {
                game.Msg("Pasek " + HotbarPageLabel + " jest pełny. Przełącz go klawiszem Y lub wybierz slot prawym przyciskiem.", MsgType.Info);
                return;
            }
            slots[free] = entry;
            game.Msg("Dodano do paska " + HotbarPageLabel + " (klawisz " + ((free + 1) % 10) + ").", MsgType.Info);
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
            const float rowHeight = 42;
            var knownView = new Rect(lr.x + 4, lr.y + 30, half - 8, lr.height - 36);
            float knownHeight = 0;
            foreach (var id in c.abilities)
                if (db.Ability(id) != null) knownHeight += rowHeight;
            bool needsScroll = knownHeight > knownView.height;
            float knownWidth = knownView.width - (needsScroll ? 22 : 0);
            bool mouseInKnownList = new Rect(knownView.x, knownView.y, knownWidth, knownView.height).Contains(Event.current.mousePosition);
            knownAbilitiesScroll.y = Mathf.Clamp(knownAbilitiesScroll.y, 0, Mathf.Max(0, knownHeight - knownView.height));
            knownAbilitiesScroll = GUI.BeginScrollView(knownView, knownAbilitiesScroll, new Rect(0, 0, knownWidth, knownHeight), false, needsScroll);
            float y = 0;
            foreach (var id in c.abilities)
            {
                var ab = db.Ability(id);
                if (ab == null) continue;
                var row = new Rect(2, y, knownWidth - 4, 40);
                bool passive = ab.kind == "passive";
                float textWidth = row.width - (passive ? 46 : 148);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 42, row.y + 2, textWidth, 20), ab.name + (passive ? UIStyle.Col(" (pasywna)", UIStyle.dim) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 42, row.y + 20, textWidth, 18), UIStyle.Col(passive ? "" : (ab.energy > 0 ? "Energia " + game.SpellEnergy(ab) : "") + (ab.strain > 0 ? " · Piętno " + ab.strain : ""), UIStyle.dim), UIStyle.labelSmall);
                if (!passive && GUI.Button(new Rect(row.xMax - 96, row.y + 6, 92, 26), "Na pasek " + HotbarPageLabel, UIStyle.buttonSmall)) AssignHotbar("a:" + id);
                if (mouseInKnownList && row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                y += rowHeight;
            }
            GUI.EndScrollView();
            // do nauki
            var rr = new Rect(lr.xMax + 16, r.y + 50, half, r.height - 66);
            GUI.Box(rr, "", UIStyle.panelDark);
            GUI.Label(new Rect(rr.x + 8, rr.y + 6, 400, 22), "Talenty do nauki (1 punkt za poziom)", UIStyle.labelBold);
            // podział: talenty profesji, zaklęcia, talenty ogólne – w każdej grupie od najniższego poziomu
            var groups = game.TalentGroups();
            float vh = 10; foreach (var gr in groups) vh += 28 + gr.Value.Count * 42;
            abScroll = GUI.BeginScrollView(new Rect(rr.x + 4, rr.y + 30, half - 8, rr.height - 36), abScroll, new Rect(0, 0, half - 30, vh));
            float yy = 0;
            foreach (var gr in groups)
            {
            GUI.Label(new Rect(4, yy + 4, half - 40, 22), UIStyle.Col(gr.Key, UIStyle.gold), UIStyle.labelBold);
            GUI.DrawTexture(new Rect(4, yy + 25, half - 42, 1), SpriteLib.White);
            yy += 28;
            foreach (var id in gr.Value)
            {
                var ab = db.Ability(id);
                if (ab == null) continue;
                var row = new Rect(2, yy, half - 34, 40);
                string err = game.CanLearnTalent(id);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon), err == null ? Color.white : new Color(0.6f, 0.6f, 0.6f));
                GUI.Label(new Rect(row.x + 42, row.y + 2, row.width - 150, 20), ab.name + (!string.IsNullOrEmpty(ab.element) ? " " + UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 42, row.y + 20, row.width - 150, 18), (c.level < ab.reqLevel ? UIStyle.Col("Od poziomu " + ab.reqLevel, UIStyle.dim) : UIStyle.Col("poz. " + ab.reqLevel + " · ", UIStyle.dim) + UIStyle.Col(err ?? "Dostępny", err == null ? UIStyle.good : UIStyle.dim)), UIStyle.labelSmall);
                GUI.enabled = err == null;
                if (GUI.Button(new Rect(row.xMax - 96, row.y + 6, 92, 26), "Naucz się", UIStyle.buttonSmall)) game.LearnTalent(id);
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                yy += 42;
            }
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
            // bestiariusz to osobne okno (B) – przejście z dziennika i z powrotem
            var bb = new Rect(r.x + 200 + tabs.Length * 130 + 16, r.y + 12, 150, 28);
            if (GUI.Button(bb, "Bestiariusz (B) ›", UIStyle.buttonSmall)) { panel = Panel.Bestiary; return; }
            if (bb.Contains(Event.current.mousePosition)) tooltipText = "<b>Bestiariusz</b>\nIstoty, które " + game.Substitute("{g:pokonałeś|pokonałaś}") + ": opisy, odporności i podatności, zdolności, łupy i miejsca występowania.";
            var cr = new Rect(r.x + 16, r.y + 50, r.width - 32, r.height - (journalTab == 1 ? 96 : 66));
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
                    sb.Append(UIStyle.Col((q.main ? "★ " : "") + q.name, q.main ? UIStyle.gold : new Color(0.5f, 0.85f, 1f))).Append(qs.failed ? UIStyle.Col(" (nieudane)", UIStyle.bad) : qs.done ? UIStyle.Col(" (ukończone)", UIStyle.good) : "");
                    if (!done) { int sl = game.QuestSuggestedLevel(qs); sb.Append(UIStyle.Col("  · sugerowany poziom " + sl, game.state.pc.level + 2 < sl ? UIStyle.bad : UIStyle.dim)); }
                    sb.Append("\n");
                    if (done)
                    {
                        string resolution = game.QuestResolution(qs);
                        if (!string.IsNullOrEmpty(resolution)) sb.Append(resolution).Append("\n");
                    }
                    else
                    {
                        sb.Append(UIStyle.Col(q.desc, UIStyle.dim)).Append("\n");
                        var st = game.CurrentStage(qs);
                        if (st != null)
                        {
                            sb.Append("» ").Append(st.text).Append("\n");
                            for (int i = 0; i < st.objectives.Count; i++) sb.Append("   ◦ ").Append(game.ObjectiveText(qs, st.objectives[i], i)).Append("\n");
                            var marker = game.QuestMapLocation(qs);
                            if (marker != null) sb.Append(UIStyle.Col("   (! na mapie świata: " + marker.name + ")", UIStyle.dim)).Append("\n");
                        }
                    }
                    sb.Append("\n");
                }
                if (sb.Length == 0) sb.Append(journalTab == 0 ? "Brak aktywnych zadań." : "Nic jeszcze nie ukończono.");
            }
            else if (journalTab == 1)
            {
                // kontrakty jako wiersze: postęp, termin, rezygnacja; zakończone ukryte, chyba że zaznaczono filtr
                showDoneContracts = GUI.Toggle(new Rect(cr.x + 4, cr.yMax + 6, 300, 22), showDoneContracts, " Pokaż zakończone (ostatni rok)", UIStyle.toggle);
                var list = new List<ContractState>();
                foreach (var c in game.state.contracts)
                    if (c.accepted && (!c.done || (showDoneContracts && c.IsInHistory(game.state.time.day)))) list.Add(c);
                float rowH = 112;
                journalScroll = GUI.BeginScrollView(new Rect(cr.x + 8, cr.y + 8, cr.width - 16, cr.height - 16), journalScroll, new Rect(0, 0, cr.width - 40, Mathf.Max(cr.height - 20, list.Count * rowH)));
                for (int i = 0; i < list.Count; i++)
                {
                    var c = list[i];
                    var row = new Rect(0, i * rowH, cr.width - 40, rowH - 6);
                    GUI.Box(row, "", UIStyle.slot);
                    string status = "";
                    if (c.abandoned) status = UIStyle.Col("  (porzucony)", UIStyle.bad);
                    else if (c.outcome == ContractOutcome.Expired) status = UIStyle.Col("  (wygasł)", UIStyle.bad);
                    else if (c.done) status = UIStyle.Col("  (zakończony)", c.outcome == ContractOutcome.Completed ? UIStyle.good : UIStyle.dim);
                    GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 180, 22), UIStyle.Col("<b>" + c.title + "</b>", c.done ? UIStyle.dim : UIStyle.gold) + status, UIStyle.label);
                    GUI.Label(new Rect(row.x + 10, row.y + 26, row.width - 180, 36), c.text, UIStyle.wrapSmall);
                    if (!c.done) ContractHintLine(c, new Rect(row.x + 10, row.y + 64, row.width - 180, 18));
                    if (!c.done)
                    {
                        string prog = c.type == "deliver" ? "Cel: " + game.LocName(c.destLocation) : game.ContractProgressText(c);
                        int left = c.deadlineDay - game.state.time.day;
                        GUI.Label(new Rect(row.x + 10, row.y + 84, row.width - 180, 18), UIStyle.Col(prog + " · zlecający: " + game.LocName(c.giverLocation) + " · nagroda " + c.reward + " " + db.config.currencyShort + " · " + (left >= 0 ? "zostało " + left + " dni" : "po terminie"), left < 2 ? UIStyle.bad : UIStyle.dim), UIStyle.labelSmall);
                        var br = new Rect(row.xMax - 160, row.y + 28, 150, 28);
                        if (GUI.Button(br, "Zrezygnuj", UIStyle.buttonSmall)) { game.AbandonContract(c); GUI.EndScrollView(); return; }
                        if (br.Contains(Event.current.mousePosition)) tooltipText = "Rezygnacja zwalnia miejsce na kolejny kontrakt.";
                    }
                }
                if (list.Count == 0)
                    GUI.Label(new Rect(4, 4, 600, 40), showDoneContracts ? "Brak aktywnych kontraktów i historii z ostatniego roku." : "Brak aktywnych kontraktów. Zajrzyj na tablicę ogłoszeń w osadzie.", UIStyle.label);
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
    }
}
