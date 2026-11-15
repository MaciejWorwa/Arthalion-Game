// Arthalion RPG - skrzynia we własnym domu: przekładanie przedmiotów między plecakiem a skrzynią.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 storageScrollA, storageScrollB;
        int storageSortA, storageSortB;
        // okno wyboru liczby sztuk (część stosu)
        ItemStack stQtyStack; bool stQtyTake; int stQtyVal, stQtyMax;

        void DrawStorage()
        {
            string loc = game.storageLoc;
            if (loc == null || !game.HouseOwned(loc) || game.state.location != loc) { panel = Panel.None; stQtyStack = null; return; }
            var c = game.state.pc;
            var box = game.HouseStorage(loc);
            int cap = game.HouseStorageCapacity(loc);
            bool modal = stQtyStack != null;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(620, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 80, 28), (game.HasFurniture(loc, "chest2") ? "Okuta skrzynia" : "Skrzynia") + UIStyle.Col("  – twój dom w osadzie " + game.LocName(loc), UIStyle.dim), UIStyle.header);
            if (!modal && CloseButton(r)) return;
            GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 22), "W skrzyni: " + UIStyle.Col(box.Count + " / " + cap, box.Count >= cap ? UIStyle.bad : UIStyle.gold) + " miejsc" + UIStyle.Col("    Stos liczy się jako jedno miejsce. Rzeczy w skrzyni nie obciążają postaci. Shift+klik – cały stos.", UIStyle.dim), UIStyle.labelSmall);
            float half = (r.width - 48) / 2, top = r.y + 66;
            if (modal) GUI.enabled = false;
            // skrzynia
            var lr = new Rect(r.x + 16, top, half, r.yMax - 16 - top);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Label(new Rect(lr.x + 8, lr.y + 4, 200, 22), "Skrzynia", UIStyle.labelBold);
            StorageSortButton(new Rect(lr.xMax - 196, lr.y + 3, 190, 22), ref storageSortA);
            var boxList = new List<ItemStack>(box);
            boxList.Sort(InvComparison(box, storageSortA));
            storageScrollA = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 28, half - 8, lr.height - 32), storageScrollA, new Rect(0, 0, half - 30, Mathf.Max(lr.height - 40, boxList.Count * 40)));
            for (int i = 0; i < boxList.Count; i++)
            {
                var s = boxList[i]; var d = db.Item(s.id);
                if (d == null) continue;
                var row = new Rect(0, i * 40, half - 32, 38);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon));
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 130, 20), UIStyle.Col(Gear.DisplayName(db, s), UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 130, 18), UIStyle.Col(Num(d.weight * s.count) + " kg", UIStyle.dim) + CondTag(s), UIStyle.labelSmall);
                if (GUI.Button(new Rect(row.xMax - 84, row.y + 6, 80, 26), s.count > 1 ? "Weź…" : "Weź", UIStyle.buttonSmall))
                {
                    if (s.count > 1 && !Event.current.shift) OpenStorageQty(s, true);
                    else game.TakeFromStorage(box.IndexOf(s));
                    GUI.EndScrollView(); GUI.enabled = true; return;
                }
                if (!modal && row.Contains(Event.current.mousePosition)) ItemHover(d, s.q, s);
            }
            if (box.Count == 0) GUI.Label(new Rect(6, 4, half - 40, 40), UIStyle.Col("Skrzynia jest pusta.", UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();
            // plecak
            var rr = new Rect(lr.xMax + 16, top, half, r.yMax - 16 - top);
            GUI.Box(rr, "", UIStyle.panelDark);
            GUI.Label(new Rect(rr.x + 8, rr.y + 4, rr.width - 210, 22), "Plecak" + UIStyle.Col("  " + Num(game.stats.CarryWeight()) + " / " + Num(game.stats.CarryCapacity()) + " kg", UIStyle.dim), UIStyle.labelBold);
            StorageSortButton(new Rect(rr.xMax - 196, rr.y + 3, 190, 22), ref storageSortB);
            var invList = new List<ItemStack>(c.inventory);
            invList.Sort(InvComparison(c.inventory, storageSortB));
            storageScrollB = GUI.BeginScrollView(new Rect(rr.x + 4, rr.y + 30, half - 8, rr.height - 34), storageScrollB, new Rect(0, 0, half - 30, Mathf.Max(rr.height - 40, invList.Count * 40)));
            for (int i = 0; i < invList.Count; i++)
            {
                var s = invList[i]; var d = db.Item(s.id);
                if (d == null) continue;
                var row = new Rect(0, i * 40, half - 32, 38);
                bool quest = d.type == "quest";
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon), quest ? new Color(0.5f, 0.5f, 0.5f) : Color.white);
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 130, 20), UIStyle.Col(Gear.DisplayName(db, s), UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 130, 18), quest ? UIStyle.Col("do zadania – zostaje przy tobie", UIStyle.dim) : UIStyle.Col(Num(d.weight * s.count) + " kg", UIStyle.dim) + CondTag(s), UIStyle.labelSmall);
                GUI.enabled = !quest && !modal;
                if (GUI.Button(new Rect(row.xMax - 84, row.y + 6, 80, 26), s.count > 1 ? "Odłóż…" : "Odłóż", UIStyle.buttonSmall))
                {
                    GUI.enabled = true;
                    if (s.count > 1 && !Event.current.shift) OpenStorageQty(s, false);
                    else game.StoreItem(c.inventory.IndexOf(s));
                    GUI.EndScrollView(); return;
                }
                GUI.enabled = !modal;
                if (!modal && row.Contains(Event.current.mousePosition)) ItemHover(d, s.q, s);
            }
            GUI.EndScrollView();
            GUI.enabled = true;
            if (modal) DrawStorageQty(box);
        }

        void StorageSortButton(Rect r, ref int sort)
        {
            if (GUI.Button(r, "Sortuj: " + InvSorts[sort] + "  ▾", UIStyle.buttonSmall)) sort = (sort + 1) % InvSorts.Length;
        }

        void OpenStorageQty(ItemStack s, bool take)
        {
            stQtyStack = s; stQtyTake = take; stQtyMax = s.count; stQtyVal = Mathf.Max(1, s.count / 2);
        }

        /// <summary>Ile sztuk ze stosu przełożyć: suwak, 1 / Połowa / Wszystko.</summary>
        void DrawStorageQty(List<ItemStack> box)
        {
            var c = game.state.pc;
            var s = stQtyStack;
            var d = db.Item(s.id);
            bool present = stQtyTake ? box.Contains(s) : c.inventory.Contains(s);
            if (d == null || !present) { stQtyStack = null; return; }
            stQtyMax = s.count;
            stQtyVal = Mathf.Clamp(stQtyVal, 1, stQtyMax);
            var r = Center(440, 210);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width, r.height), SpriteLib.White); GUI.color = Color.white;
            GUI.Box(r, "", UIStyle.panel);
            UIStyle.Icon(new Rect(r.x + 20, r.y + 16, 40, 40), SpriteLib.Get("items", d.icon));
            GUI.Label(new Rect(r.x + 70, r.y + 14, r.width - 90, 24), (stQtyTake ? "Weź ze skrzyni: " : "Odłóż do skrzyni: ") + "<b>" + Gear.DisplayName(db, s) + "</b>", UIStyle.label);
            GUI.Label(new Rect(r.x + 70, r.y + 38, r.width - 90, 20), UIStyle.Col((stQtyTake ? "w skrzyni: " : "w plecaku: ") + s.count + " · " + Num(d.weight * stQtyVal) + " kg", UIStyle.dim), UIStyle.labelSmall);
            float y = r.y + 72;
            if (GUI.Button(new Rect(r.x + 20, y, 34, 28), "−", UIStyle.buttonSmall)) stQtyVal = Mathf.Max(1, stQtyVal - 1);
            stQtyVal = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(r.x + 64, y + 8, r.width - 210, 20), stQtyVal, 1, stQtyMax));
            if (GUI.Button(new Rect(r.xMax - 140, y, 34, 28), "+", UIStyle.buttonSmall)) stQtyVal = Mathf.Min(stQtyMax, stQtyVal + 1);
            GUI.Label(new Rect(r.xMax - 100, y + 2, 80, 26), "<b>" + stQtyVal + "</b> szt.", UIStyle.label);
            y += 38;
            if (GUI.Button(new Rect(r.x + 20, y, 90, 26), "1", UIStyle.buttonSmall)) stQtyVal = 1;
            if (GUI.Button(new Rect(r.x + 116, y, 90, 26), "Połowa", UIStyle.buttonSmall)) stQtyVal = Mathf.Max(1, stQtyMax / 2);
            if (GUI.Button(new Rect(r.x + 212, y, 120, 26), "Wszystko (" + stQtyMax + ")", UIStyle.buttonSmall)) stQtyVal = stQtyMax;
            y += 40;
            if (GUI.Button(new Rect(r.x + 20, y, 190, 32), stQtyTake ? "Weź" : "Odłóż", UIStyle.button))
            {
                if (stQtyTake) game.TakeFromStorage(box.IndexOf(s), stQtyVal);
                else game.StoreItem(c.inventory.IndexOf(s), stQtyVal);
                stQtyStack = null;
                return;
            }
            if (GUI.Button(new Rect(r.xMax - 210, y, 190, 32), "Anuluj", UIStyle.buttonSmall)) stQtyStack = null;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { stQtyStack = null; Event.current.Use(); }
        }
    }
}
