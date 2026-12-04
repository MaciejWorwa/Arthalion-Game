// Arthalion RPG - okna interakcji: dialogi, handel, alchemia/kuźnia/kuchnia, odpoczynek, ołtarze, tablica ogłoszeń,
// księgi, nauka zaklęć, zdarzenia w podróży.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 dialogueScroll, dialogueOptionsScroll, shopScrollA, shopScrollB, craftScroll, craftScroll2, bookScroll, trainScroll, contractScroll;
        Vector2 learnFragmentScroll;
        readonly List<string> experiment = new List<string>();
        string experimentResult;
        string ingredientSearch = "";
        enum IngredientOrder { NameAscending, NameDescending, AvailableCount }
        static readonly string[] IngredientSorts = { "nazwa A–Z", "nazwa Z–A", "liczba sztuk ↓" };
        IngredientOrder ingredientSort;

        // ------------------------------------------------------------------ dialog
        // tekst dialogu pojawia się litera po literze (klik w tekst – całość od razu)
        string dlgShownFor;
        float dlgStart;
        const float DlgCharsPerSec = 85f;

        void DrawDialogue()
        {
            var d = game.dialogue;
            if (d == null) { panel = Panel.None; return; }
            float w = Mathf.Min(900, VW - 40);
            string text = d.text ?? "";
            if (dlgShownFor != text) { dlgShownFor = text; dlgStart = Time.unscaledTime; }
            int shown = text.IndexOf('<') >= 0 ? text.Length : Mathf.Min(text.Length, (int)((Time.unscaledTime - dlgStart) * DlgCharsPerSec));
            bool hasNpc = d.npc != null;
            float tx0 = hasNpc ? 136 : 20;
            float th = UIStyle.wrap.CalcHeight(new GUIContent(text), w - tx0 - 40);
            float oh = 0;
            foreach (var o in d.options) oh += Mathf.Max(30, UIStyle.wrapSmall.CalcHeight(new GUIContent(game.Substitute(o.text)), w - 80) + 8) + 4;
            float h = Mathf.Min(VH - 40, 70 + Mathf.Max(Mathf.Min(th, 300), hasNpc ? 84 : 0) + oh + 20);
            var r = new Rect((VW - w) / 2, VH - h - 20, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panel);
            if (hasNpc)
            {
                // portret w ramce, z delikatnym „oddechem”
                var pr = new Rect(r.x + 16, r.y + 16, 104, 104);
                GUI.Box(pr, "", UIStyle.slot);
                float bob = (((int)(Time.unscaledTime * 1.4f)) & 1) == 0 ? 0f : 2f;
                UIStyle.Icon(new Rect(pr.x + 4, pr.y + 4 - bob, 96, 96), LookSprites.ForNpc(d.npc, db));
                GUI.Label(new Rect(r.x + tx0, r.y + 10, w - tx0 - 20, 24), UIStyle.Col("<b>" + (d.speaker ?? d.npc.name) + "</b>", UIStyle.gold) + "  " + UIStyle.Col(d.npc.Title ?? "", UIStyle.dim), UIStyle.label);
            }
            else if (!string.IsNullOrEmpty(d.speaker)) GUI.Label(new Rect(r.x + 20, r.y + 10, w - 40, 24), UIStyle.Col("<b>" + d.speaker + "</b>", UIStyle.gold), UIStyle.label);
            float tx = r.x + tx0;
            float tw = r.xMax - tx - 20;
            float tvh = Mathf.Min(th, 300, Mathf.Max(48, h - 150));
            float fullH = UIStyle.wrap.CalcHeight(new GUIContent(text), tw - 20) + 4;
            var textRect = new Rect(tx, r.y + 36, tw, tvh + 4);
            if (shown < text.Length && Event.current.type == EventType.MouseDown && textRect.Contains(Event.current.mousePosition)) { dlgStart = -999f; Event.current.Use(); }
            dialogueScroll = GUI.BeginScrollView(textRect, dialogueScroll, new Rect(0, 0, tw - 20, fullH));
            // pełny tekst liczy układ, a niewidoczna reszta jest przezroczysta – wiersze nie „skaczą” w trakcie pisania
            string visible = shown >= text.Length ? text : text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
            GUI.Label(new Rect(0, 0, tw - 20, fullH), visible, UIStyle.wrap);
            GUI.EndScrollView();
            float optionY = r.y + 44 + Mathf.Max(tvh, hasNpc ? 84 : 0);
            float visibleHeight = Mathf.Max(24, r.yMax - optionY - 12);
            var labels = new string[d.options.Count];
            var heights = new float[labels.Length];
            float optionWidth = w - 80, total = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = (i + 1) + ". " + game.Substitute(d.options[i].text);
                heights[i] = Mathf.Max(30, UIStyle.wrapSmall.CalcHeight(new GUIContent(labels[i]), optionWidth - 20) + 8);
                total += heights[i] + 4;
            }
            var optionRect = new Rect(r.x + 30, optionY, w - 60, visibleHeight);
            dialogueOptionsScroll = GUI.BeginScrollView(optionRect, dialogueOptionsScroll, new Rect(0, 0, optionWidth, total));
            int choice = -1;
            float y = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                var br = new Rect(0, y, optionWidth, heights[i]);
                if (GUI.Button(br, "", UIStyle.buttonSmall)) choice = i;
                GUI.Label(new Rect(10, y + 4, optionWidth - 20, heights[i] - 8), labels[i], UIStyle.wrapSmall);
                y += heights[i] + 4;
            }
            GUI.EndScrollView();
            if (choice >= 0) { game.ChooseOption(choice); AfterPlayerAction(); }
        }

        // ------------------------------------------------------------------ handel
        // okno wyboru ilości przy kupnie/sprzedaży
        string qtyMode; int qtyVal, qtyMax; ItemStack qtyStack;
        bool shopShowAll;
        int shopSort;

        void OpenQty(string mode, int index, ItemStack st, int max)
        {
            bool buy = mode == "buy";
            if (max <= 1 && (buy || game.SellPrice(shopId, st) <= game.ShopGold(shopId)))
            {
                bool traded = buy ? game.Buy(shopId, index) : game.Sell(shopId, index);
                if (traded) audioManager?.Play("coins", 0.6f);
                return;
            }
            qtyMode = mode; qtyStack = st; qtyMax = max; qtyVal = 1;
        }

        /// <summary>Krótki dopisek o stanie egzemplarza w listach (np. „· 40%”).</summary>
        string CondTag(ItemStack s)
        {
            if (Gear.MaxDur(db, s) <= 0) return "";
            float c = Gear.Cond(db, s);
            if (c >= 0.995f) return "";
            return UIStyle.Col("  · stan " + Mathf.RoundToInt(c * 100) + "%", c <= 0.25f ? UIStyle.bad : UIStyle.dim);
        }

        void DrawQtyDialog()
        {
            var d = db.Item(qtyStack.id);
            if (d == null) { qtyMode = null; return; }
            bool buy = qtyMode == "buy";
            int unit = buy ? game.BuyPriceOf(shopId, qtyStack) : game.SellPrice(shopId, qtyStack);
            const float width = 440, titleWidth = width - 90;
            string title = (buy ? "Kup: " : "Sprzedaj: ") + "<b>" + d.name + "</b>";
            float titleHeight = Mathf.Max(24, UIStyle.wrap.CalcHeight(new GUIContent(title), titleWidth));
            float extraHeight = titleHeight - 24;
            var r = Center(width, (qtyMax > 1 ? 250 : 176) + extraHeight);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width, r.height), SpriteLib.White); GUI.color = Color.white;
            GUI.Box(r, "", UIStyle.panel);
            UIStyle.Icon(new Rect(r.x + 20, r.y + 16, 40, 40), SpriteLib.Get("items", d.icon));
            GUI.Label(new Rect(r.x + 70, r.y + 14, titleWidth, titleHeight), title, UIStyle.wrap);
            GUI.Label(new Rect(r.x + 70, r.y + 38 + extraHeight, titleWidth, 20), UIStyle.Col(game.PriceText(shopId, unit) + " za sztukę · " + (buy ? "w sklepie: " : "masz: ") + qtyStack.count, UIStyle.dim), UIStyle.labelSmall);
            float y = r.y + 72 + extraHeight;
            if (qtyMax > 1)
            {
                if (GUI.Button(new Rect(r.x + 20, y, 34, 28), "−", UIStyle.buttonSmall)) qtyVal = Mathf.Max(1, qtyVal - 1);
                qtyVal = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(r.x + 64, y + 8, r.width - 210, 20), qtyVal, 1, qtyMax));
                if (GUI.Button(new Rect(r.xMax - 140, y, 34, 28), "+", UIStyle.buttonSmall)) qtyVal = Mathf.Min(qtyMax, qtyVal + 1);
                GUI.Label(new Rect(r.xMax - 100, y + 2, 80, 26), "<b>" + qtyVal + "</b> szt.", UIStyle.label);
                y += 38;
                if (GUI.Button(new Rect(r.x + 20, y, 90, 26), "1", UIStyle.buttonSmall)) qtyVal = 1;
                if (GUI.Button(new Rect(r.x + 116, y, 90, 26), "Połowa", UIStyle.buttonSmall)) qtyVal = Mathf.Max(1, qtyMax / 2);
                if (GUI.Button(new Rect(r.x + 212, y, 110, 26), "Wszystko (" + qtyMax + ")", UIStyle.buttonSmall)) qtyVal = qtyMax;
                y += 36;
            }
            int total = buy ? unit * qtyVal : game.SellTotal(shopId, qtyStack, qtyVal);
            int have = buy ? game.ShopFunds(shopId) : game.ShopGold(shopId);
            bool shortfall = total > have;
            bool partialSale = !buy && shortfall && have > 0;
            GUI.Label(new Rect(r.x + 20, y, r.width - 40, 22), "Razem: " + UIStyle.Col(buy ? game.PriceText(shopId, total) : Game.Money(total), shortfall ? UIStyle.bad : UIStyle.gold), UIStyle.label);
            if (shortfall)
            {
                string warning = buy ? (game.ShopCurrency(shopId) == null ? "Nie stać cię." : "Masz za mało: " + db.ItemName(game.ShopCurrency(shopId)) + " (" + have + ").") : partialSale
                    ? "Kupiec nie ma pełnej kwoty. Otrzymasz " + Game.Money(have) + "."
                    : "Kupiec nie ma pieniędzy na zakup.";
                GUI.Label(new Rect(r.x + 20, y + 24, r.width - 40, 22), UIStyle.Col(warning, UIStyle.bad), UIStyle.labelSmall);
            }
            y += 52;
            GUI.enabled = !shortfall || partialSale;
            string confirm = buy ? "Kup" : partialSale ? "Sprzedaj za " + Game.Money(have) : "Sprzedaj";
            if (GUI.Button(new Rect(r.x + 20, y, 190, 32), confirm, UIStyle.button))
            {
                int idx = buy ? game.ShopStock(shopId).IndexOf(qtyStack) : game.state.pc.inventory.IndexOf(qtyStack);
                bool traded = idx >= 0 && (buy ? game.Buy(shopId, idx, qtyVal)
                    : game.Sell(shopId, idx, qtyVal, partialSale ? (int?)have : null));
                if (traded) audioManager?.Play("coins", 0.6f);
                qtyMode = null;
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(r.xMax - 210, y, 190, 32), "Anuluj", UIStyle.buttonSmall)) qtyMode = null;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { qtyMode = null; Event.current.Use(); }
        }

        void DrawShop()
        {
            if (shopId == null || !db.shops.TryGetValue(shopId, out var sd)) { panel = Panel.None; return; }
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(640, VH - 40));
            string shopName = shopId == "stable" && game.state.location == "durvan" ? "Stajnia królewska"
                : shopId == "stable" && game.state.location == "grody_drimharow" ? "Stajnia mamutów" : game.RoadMerchantName(shopId) ?? sd.name;
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 80, 28), shopName + (shopNpc != null ? UIStyle.Col("  – " + shopNpc.name, UIStyle.dim) : ""), UIStyle.header);
            if (CloseButton(r)) { qtyMode = null; return; }
            bool modal = qtyMode != null;
            var stock = game.ShopStock(shopId);
            int shopGold = game.ShopGold(shopId);
            string currency = game.ShopCurrency(shopId);
            int funds = game.ShopFunds(shopId);
            if (currency == null)
                GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 22), "Masz: " + UIStyle.Col(Game.Money(c.gold), UIStyle.gold) + "    Złoto kupca: " + Game.Money(shopGold), UIStyle.labelSmall);
            else
            {
                string deal = shopId == Game.GoblinTraderShop ? "    Targowanie: " + game.GoblinDealText() : "";
                GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 22), "Masz: " + UIStyle.Col(game.PriceText(shopId, funds), UIStyle.gold) + "    Płacisz tylko tym – talory się tu nie liczą." + deal, UIStyle.labelSmall);
            }
            bool smithShop = shopId.StartsWith("smith") || shopNpc?.role == "smith";
            if (smithShop && !modal)
            {
                var sb = new Rect(r.xMax - 330, r.y + 36, 280, 26);
                if (GUI.Button(sb, "Usługi kowala: naprawa, ulepszenia, runy", UIStyle.buttonSmall)) { OpenSmithService(shopNpc?.name); return; }
                if (sb.Contains(Event.current.mousePosition)) tooltipText = "<b>Usługi kowala</b>\nNaprawa do pełna, ulepszenie do +2 i wyrycie runy bez ryzyka – za opłatą i za czas (kowal pracuje, ty czekasz).";
            }
            float half = (r.width - 48) / 2;
            bool stable = shopId == "stable";
            float top = r.y + 66;
            if (game.PortOrderLabel(shopId) is string orderText)
            {
                float orderWidth = r.width - 32;
                float orderHeight = UIStyle.wrapSmall.CalcHeight(new GUIContent(orderText), orderWidth);
                GUI.Label(new Rect(r.x + 16, top - 4, orderWidth, orderHeight), UIStyle.Col(orderText, UIStyle.gold), UIStyle.wrapSmall);
                top += orderHeight + 4;
            }
            GUI.enabled = !modal;
            if (stable)
            {
                var stableArea = new Rect(r.x + 16, top, r.width - 32, r.yMax - top - 16);
                if (DrawStable(stableArea)) { GUI.enabled = true; return; }
                top += 38;
            }
            var lr = new Rect(r.x + 16, top, half, r.yMax - 16 - top);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Label(new Rect(lr.x + 8, lr.y + 4, 200, 22), "Kupno", UIStyle.labelBold);
            var buyList = new List<int>();
            for (int i = 0; i < stock.Count; i++) { var d = db.Item(stock[i].id); if (d == null || (stable && d.type == "mount")) continue; buyList.Add(i); }
            shopScrollA = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 28, half - 8, lr.height - 32), shopScrollA, new Rect(0, 0, half - 30, Mathf.Max(lr.height - 40, buyList.Count * 40)));
            for (int k = 0; k < buyList.Count; k++)
            {
                int i = buyList[k];
                var s = stock[i]; var d = db.Item(s.id);
                var row = new Rect(0, k * 40, half - 32, 38);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon));
                int price = game.BuyPriceOf(shopId, s);
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 130, 20), UIStyle.Col(Gear.DisplayName(db, s), UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 130, 18), UIStyle.Col(game.PriceText(shopId, price), funds >= price ? UIStyle.gold : UIStyle.bad) + CondTag(s), UIStyle.labelSmall);
                if (GUI.Button(new Rect(row.xMax - 84, row.y + 6, 80, 26), s.count > 1 ? "Kup…" : "Kup", UIStyle.buttonSmall)) { OpenQty("buy", i, s, Mathf.Min(s.count, price > 0 ? Mathf.Max(1, funds / price) : s.count)); GUI.EndScrollView(); GUI.enabled = true; return; }
                if (!modal && row.Contains(Event.current.mousePosition)) ItemHover(d, s.q, s);
            }
            GUI.EndScrollView();
            var rr = new Rect(lr.xMax + 16, top, half, r.yMax - 16 - top);
            GUI.Box(rr, "", UIStyle.panelDark);
            if (currency != null)
            {
                // kupiec za świecidełka niczego nie skupuje – zamiast listy sprzedaży krótka informacja
                GUI.Label(new Rect(rr.x + 8, rr.y + 4, half - 16, 22), "Sprzedaż", UIStyle.labelBold);
                string info = shopId == Game.GoblinTraderShop
                    ? "„Gnyk nie kupować! Gnyk sprzedawać. Ty mieć świecidło – ty brać rzecz.”\n\nGnyk niczego nie skupuje. Płacisz goblińskimi świecidełkami (masz " + funds + ")."
                      + "\n\nCeny zależą od targowania w rozmowie (test Ogłady, raz w tygodniu): " + game.GoblinDealText() + "."
                    : "Ten kupiec niczego nie skupuje. Płacisz: " + db.ItemName(currency) + ".";
                GUI.Label(new Rect(rr.x + 10, rr.y + 32, half - 20, rr.height - 40), info, UIStyle.wrap);
                GUI.enabled = true;
                if (modal) DrawQtyDialog();
                return;
            }
            GUI.Label(new Rect(rr.x + 8, rr.y + 4, half - 156, 22), "Sprzedaż", UIStyle.labelBold);
            shopShowAll = GUI.Toggle(new Rect(rr.xMax - 144, rr.y + 4, 136, 22), shopShowAll, " Pokaż wszystkie", UIStyle.toggle);
            float sortWidth = Mathf.Min(190, half - 16);
            DrawItemSortButton(new Rect(rr.xMax - sortWidth - 8, rr.y + 29, sortWidth, 22), shopSort, SortMenu.Shop, "Sortuj: ");
            var sellList = new List<int>();
            for (int i = 0; i < c.inventory.Count; i++) { var d = db.Item(c.inventory[i].id); if (d == null) continue; if (shopShowAll || game.ShopBuys(shopId, d)) sellList.Add(i); }
            if (shopSort != 0)
            {
                var compare = InvComparison(c.inventory, shopSort);
                sellList.Sort((a, b) => compare(c.inventory[a], c.inventory[b]));
            }
            var sellView = new Rect(rr.x + 4, rr.y + 56, half - 8, rr.height - 60);
            shopScrollB = GUI.BeginScrollView(sellView, shopScrollB, new Rect(0, 0, half - 30, Mathf.Max(sellView.height - 8, sellList.Count * 40)));
            for (int k = 0; k < sellList.Count; k++)
            {
                int i = sellList[k];
                var s = c.inventory[i]; var d = db.Item(s.id);
                var row = new Rect(0, k * 40, half - 32, 38);
                bool buys = game.ShopBuys(shopId, d);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon), buys ? Color.white : new Color(0.5f, 0.5f, 0.5f));
                int price = game.SellPrice(shopId, s);
                bool shortfall = price > shopGold;
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 130, 20), UIStyle.Col(Gear.DisplayName(db, s), UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 130, 18), (buys ? UIStyle.Col(price + " " + db.config.currencyShort, shortfall ? UIStyle.bad : UIStyle.gold) : UIStyle.Col("nie skupuje", UIStyle.dim)) + CondTag(s), UIStyle.labelSmall);
                GUI.enabled = buys && !modal;
                if (GUI.Button(new Rect(row.xMax - 84, row.y + 6, 80, 26), s.count > 1 || shortfall ? "Sprzedaj…" : "Sprzedaj", UIStyle.buttonSmall)) { OpenQty("sell", i, s, s.count); GUI.enabled = true; GUI.EndScrollView(); return; }
                GUI.enabled = !modal;
                if (!modal && row.Contains(Event.current.mousePosition)) ItemHover(d, s.q, s);
            }
            if (sellList.Count == 0) GUI.Label(new Rect(6, 4, half - 40, 60), UIStyle.Col("Nie masz nic, co ten kupiec by kupił. Zaznacz „Pokaż wszystkie”, by zobaczyć cały plecak.", UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();
            GUI.enabled = true;
            if (modal) DrawQtyDialog();
        }

        static readonly string[] StableTabs = { "Oferta koni", "Mój koń", "Zaopatrzenie" };
        static readonly string[] MammothTabs = { "Mamuty", "Mój mamut", "Zaopatrzenie" };
        string horseRename, stableLocation;
        int stableTab;
        bool confirmMammoth;
        Game.HorseOffer selectedHorse;

        static Sprite HorseSprite(string coat)
        {
            string asset = coat switch
            {
                "kary" => "black",
                "siwy" => "grey",
                "kasztanowaty" => "chestnut",
                "bułany" => "dun",
                "srokaty" => "pinto",
                "jabłkowity" => "dapple",
                "izabelowaty" => "palomino",
                _ => "bay"
            };
            return SpriteLib.Get("ui", "horse_" + asset);
        }

        // Zwraca true po narysowaniu zakładki koni. Zaopatrzenie używa zwykłego panelu handlu.
        bool DrawStable(Rect area)
        {
            var c = game.state.pc;
            bool drimhar = c.race == "drimhar";
            var tabs = drimhar ? MammothTabs : StableTabs;
            bool ownsMount = drimhar ? game.OwnsMammoth : c.horse;
            bool enabled = GUI.enabled;
            if (stableLocation != game.state.location)
            {
                stableLocation = game.state.location;
                stableTab = 0;
                selectedHorse = null;
                horseRename = null;
                confirmMammoth = false;
            }
            if (stableTab == 1 && !ownsMount) stableTab = 0;
            for (int i = 0; i < tabs.Length; i++)
            {
                GUI.enabled = enabled && (i != 1 || ownsMount);
                string title = i == 0 && game.state.location == "grody_drimharow" ? "Mamuty" : tabs[i];
                if (GUI.Button(new Rect(area.x + i * 132, area.y, 124, 28), title,
                    stableTab == i ? UIStyle.buttonSel : UIStyle.buttonSmall))
                {
                    stableTab = i;
                    selectedHorse = null;
                    horseRename = null;
                    confirmMammoth = false;
                }
            }
            GUI.enabled = enabled;
            if (stableTab == 2) return false;

            var pane = new Rect(area.x, area.y + 38, area.width, area.height - 38);
            GUI.Box(pane, "", UIStyle.panelDark);
            if (stableTab == 1) DrawOwnedMount(pane);
            else if (drimhar || game.state.location == "grody_drimharow") DrawMammothOffer(pane);
            else DrawHorseOffers(pane);
            return true;
        }

        Sprite OwnedMountSprite() => game.OwnsMammoth ? SpriteLib.Get("actors", "mammoth") : HorseSprite(game.state.pc.horseCoat);

        void DrawOwnedMount(Rect pane)
        {
            var c = game.state.pc;
            bool mammoth = game.OwnsMammoth;
            UIStyle.Icon(new Rect(pane.x + 20, pane.y + 16, 144, 144), OwnedMountSprite());
            float x = pane.x + 184, w = pane.width - 204, y = pane.y + 16;
            GUI.Label(new Rect(x, y, w, 24), mammoth ? c.mammothName : game.HorseDesc(), UIStyle.labelBold);
            y += 28;
            Line(x, ref y, w, mammoth ? Game.MammothTravelDescription : Game.DescribeHorseTraits(c.horseTraits));
            Line(x, ref y, w, "Obrok w plecaku · " + game.CountItem("horse_feed"));
            if (game.HasTravelSaddlebags) Line(x, ref y, w, "Juki · +" + Game.SaddlebagsCapacity + " kg udźwigu podczas jazdy");
            y += 8;
            horseRename = GUI.TextField(new Rect(x, y, 180, 28), horseRename ?? (mammoth ? c.mammothName : c.horseName), 20, UIStyle.textField);
            if (GUI.Button(new Rect(x + 188, y, 120, 28), "Zmień imię", UIStyle.buttonSmall))
            {
                if (mammoth) game.RenameMammoth(horseRename);
                else game.RenameHorse(horseRename);
                horseRename = mammoth ? c.mammothName : c.horseName;
                GUIUtility.keyboardControl = 0;
            }
            bool canSell = !mammoth || game.state.location == "grody_drimharow" || game.state.location == "durvan";
            int value = mammoth ? game.MammothSellPrice() : game.HorseSellPrice();
            if (canSell && GUI.Button(new Rect(x, y + 40, 230, 28), "Sprzedaj za " + Game.Money(value), UIStyle.buttonSmall))
            {
                if (mammoth) game.SellMammoth();
                else game.SellHorse();
                stableTab = 0;
            }
        }

        void DrawMammothOffer(Rect pane)
        {
            string blocked = game.MammothOfferBlock();
            float y = pane.y + 14;
            if (blocked != null)
            {
                Line(pane.x + 12, ref y, pane.width - 24, blocked, UIStyle.wrap);
                return;
            }

            UIStyle.Icon(new Rect(pane.x + 20, y, 144, 144), SpriteLib.Get("actors", "mammoth"));
            float x = pane.x + 184, w = pane.width - 204;
            Line(x, ref y, w, "Mamut wierzchowy", UIStyle.labelBold);
            Line(x, ref y, w, Game.MammothTravelDescription);
            int price = game.MammothPrice();
            Line(x, ref y, w, "Cena " + Game.Money(price));
            y += 8;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && game.state.pc.gold >= price;
            if (GUI.Button(new Rect(x, y, 180, 28), confirmMammoth ? "Potwierdź zakup" : "Kup mamuta…", UIStyle.buttonSmall))
            {
                if (!confirmMammoth) confirmMammoth = true;
                else if (game.BuyMammoth())
                {
                    confirmMammoth = false;
                    stableTab = 1;
                    audioManager?.Play("coins", 0.6f);
                }
            }
            GUI.enabled = enabled;
            if (confirmMammoth && GUI.Button(new Rect(x + 188, y, 100, 28), "Anuluj", UIStyle.buttonSmall)) confirmMammoth = false;
        }

        void DrawHorseOffers(Rect pane)
        {
            var c = game.state.pc;
            bool enabled = GUI.enabled;
            int tradeValue = game.HorseSellPrice();
            string current = c.horse ? "Twój koń · " + game.HorseDesc() + " · " + Game.DescribeHorseTraits(c.horseTraits, false)
                + " · wycena " + Game.Money(tradeValue) : "Oferta zmienia się co tydzień.";
            var currentLine = new Rect(pane.x + 12, pane.y + 8, pane.width - 24, 22);
            GUI.Label(currentLine, current, UIStyle.labelSmall);
            if (c.horse && currentLine.Contains(Event.current.mousePosition)) tooltipText = Game.DescribeHorseTraits(c.horseTraits);
            var offers = game.HorseOffers(game.state.location);
            if (offers.Count == 0)
            {
                GUI.Label(new Rect(pane.x + 12, pane.y + 40, pane.width - 24, 24), "Wszystkie konie z tego tygodnia zostały sprzedane.", UIStyle.label);
                return;
            }

            float width = (pane.width - 40) / 3f;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                var card = new Rect(pane.x + 12 + i * (width + 8), pane.y + 36, width, 186);
                GUI.Box(card, "", UIStyle.slot);
                UIStyle.Icon(new Rect(card.center.x - 49, card.y + 4, 98, 98), HorseSprite(offer.coat));
                GUI.Label(new Rect(card.x + 9, card.y + 103, width - 18, 22), offer.name + " · " + offer.coat, UIStyle.labelBold);
                GUI.Label(new Rect(card.x + 9, card.y + 125, width - 18, 20), Game.DescribeHorseTraits(offer.traits, false), UIStyle.labelSmall);
                int balance = offer.price - tradeValue;
                string action = c.horse
                    ? "Wymień · " + (balance < 0 ? "zwrot " : "") + Game.Money(Math.Abs(balance))
                    : "Kup · " + Game.Money(offer.price);
                GUI.enabled = enabled && c.gold >= balance;
                if (GUI.Button(new Rect(card.x + 8, card.yMax - 35, width - 16, 27), action, UIStyle.buttonSmall)) selectedHorse = offer;
                GUI.enabled = enabled;
                if (card.Contains(Event.current.mousePosition))
                    tooltipText = "Cena " + Game.Money(offer.price) + "\n" + Game.DescribeHorseTraits(offer.traits);
            }

            if (selectedHorse == null) return;
            int due = selectedHorse.price - tradeValue;
            float y = pane.y + 234;
            string settlement = due < 0 ? "Otrzymasz " + Game.Money(-due) : "Zapłacisz " + Game.Money(due);
            GUI.Label(new Rect(pane.x + 12, y, pane.width - 24, 22),
                (c.horse ? "Wymiana na " : "Zakup konia ") + selectedHorse.name + " · " + settlement, UIStyle.labelBold);
            GUI.enabled = enabled && c.gold >= due;
            if (GUI.Button(new Rect(pane.x + 12, y + 26, 124, 28), "Potwierdź", UIStyle.button))
            {
                if (game.BuyHorseOffer(selectedHorse, c.horse)) { horseRename = null; audioManager?.Play("coins", 0.6f); }
                selectedHorse = null;
            }
            GUI.enabled = enabled;
            if (GUI.Button(new Rect(pane.x + 144, y + 26, 100, 28), "Anuluj", UIStyle.buttonSmall)) selectedHorse = null;
        }

        // ------------------------------------------------------------------ rzemiosło
        static string CraftRequirementShort(string st) => st == "alchemy" ? "Potrzebny stół alchemiczny albo Zestaw alchemika." : st == "forge" ? "Potrzebne kowadło w kuźni." : "Potrzebny ogień: ognisko, palenisko albo kociołek w plecaku.";

        string CraftButtonTip(RecipeDef rc, bool near, List<string> miss, float power, string interruption)
        {
            string formula = craftStation == "alchemy" ? "Alchemia" : craftStation == "forge" ? "Kowalstwo + (Siła − 5)" : "Przetrwanie";
            var sb = new System.Text.StringBuilder("<b>" + rc.name + "</b>\n");
            bool ok = near && interruption == null && miss.Count == 0 && power >= rc.skill;
            if (!ok) sb.Append(UIStyle.Col("Nie możesz teraz tego wytworzyć:", UIStyle.bad)).Append("\n");
            if (!near) sb.Append(UIStyle.Col("✖ " + CraftRequirementShort(craftStation), UIStyle.bad)).Append("\n");
            if (interruption != null) sb.Append(UIStyle.Col("✖ " + interruption, UIStyle.bad)).Append("\n");
            foreach (var m in miss) sb.Append(UIStyle.Col("✖ Brakuje: " + m, UIStyle.bad)).Append("\n");
            if (rc.skill > 0)
            {
                bool sOk = power >= rc.skill;
                sb.Append(UIStyle.Col((sOk ? "✔ " : "✖ ") + "Trudność " + rc.skill + " – masz " + Mathf.FloorToInt(power), sOk ? UIStyle.good : UIStyle.bad))
                  .Append(UIStyle.Col("\n   (" + formula + ")", UIStyle.dim)).Append("\n");
            }
            int q = game.ExpectedCraftQuality(rc);
            if (q > 0)
            {
                string opt = craftStation == "alchemy" ? game.CraftOptional(rc) : null;
                sb.Append(UIStyle.Col("Jakość wyrobu: " + new string('★', q) + (opt != null ? " (z dodatkiem: " + db.ItemName(opt) + " – zużyje się)" : ""), UIStyle.gold))
                  .Append(UIStyle.Col("\n   (podgląd wyrobu – najedź na ikonę)", UIStyle.dim)).Append("\n");
            }
            sb.Append("Czas pracy: ").Append(Game.Dur(game.CraftMinutes(rc))).Append(craftStation == "forge" && game.stats.Mod("craft_speed") > 0 ? UIStyle.Col(" (szybciej dzięki talentowi)", UIStyle.dim) : "").Append(UIStyle.Col(" – wróg w pobliżu przerywa pracę.", UIStyle.dim)).Append("\n");
            if (ok)
            {
                sb.Append(UIStyle.Col("✔ Wszystko gotowe.", UIStyle.good));
                if (craftStation == "alchemy") sb.Append("\nSzansa powodzenia ").Append(Num(game.BrewSuccessChance(rc) * 100f)).Append("% · porażka zużywa składniki.");
            }
            return sb.ToString().TrimEnd('\n');
        }

        GUIStyle ingStyle;   // składniki receptury: dwa wiersze bez odstępów

        string CraftRequirement(string st)
        {
            switch (st)
            {
                case "cooking": return "Wymagania: ogień w pobliżu – ognisko, palenisko w domu lub karczmie, kuźnia – albo kociołek w plecaku. Na mapie świata gotujesz przy obozowym ognisku.\nGotowane jedzenie syci mocniej niż surowe i lepiej nadaje się na prowiant. Proste dania zajmują 10–20 min, a suszenie mięsa 75 min.";
                case "forge": return "Wymagania: kowadło w kuźni – kuźnie są w większości osad, a kowal może nauczyć podstaw.\nKowalstwo (" + (int)game.stats.Skill("smithing") + ") i Siła decydują, co wykujesz. Broń i zbroje zyskują ★ od Kowalstwa " + Game.CraftQualityOne + " i ★★ od " + Game.CraftQualityTwo + ".\nKucie trwa godzinami: amunicja i sztaby ok. 1 h, broń 1,5–4 h, pancerz 4–8 h.";
                default: return "Potrzebujesz stołu lub zestawu alchemika. Trudność receptury to wymagana Alchemia (masz " + (int)game.stats.Skill("alchemy") + "). Wyższa Alchemia i Percepcja poprawiają szansę warzenia.\nŁącząc 2–5 składników, możesz odkryć recepturę i od razu otrzymać wyrób.";
            }
        }

        enum RecipeOrder { NameAscending, NameDescending, DifficultyAscending, DifficultyDescending, Duration }
        static readonly string[] RecipeSorts = { "nazwa A–Z", "nazwa Z–A", "trudność ↑", "trudność ↓", "czas pracy ↑" };
        static readonly string[] AlchemyRecipeTypes = { "Wszystkie", "Napoje i napary", "Preparaty rzucane", "Powłoki na broń", "Maści i balsamy", "Inne" };
        static readonly string[] ForgeRecipeTypes = { "Wszystkie", "Broń", "Pancerze i tarcze", "Amunicja", "Materiały", "Runy", "Narzędzia i inne" };

        sealed class RecipeListState
        {
            public string search = "";
            public RecipeOrder order;
            public int type;
            public bool onlyAvailable;
        }

        readonly RecipeListState alchemyRecipes = new RecipeListState(), forgeRecipes = new RecipeListState();
        string recipeListStation;
        const string RecipeSearchControl = "RecipeSearch", IngredientSearchControl = "IngredientSearch";
        bool ShowRecipeFilters => craftStation == "alchemy" || (craftStation == "forge" && forgeTab == 0 && !smithService);
        RecipeListState RecipeFilters => craftStation == "forge" ? forgeRecipes : alchemyRecipes;
        string[] RecipeTypes => craftStation == "forge" ? ForgeRecipeTypes : AlchemyRecipeTypes;

        void DrawRecipeFilters(Rect list, RecipeListState filters)
        {
            float x = list.x + 8, y = list.y + 8, width = list.width - 16;
            float sortWidth = Mathf.Min(164, width * 0.44f);
            var search = new Rect(x + 50, y, width - sortWidth - 58, 24);
            GUI.Label(new Rect(x, y, 48, 24), "Szukaj:", UIStyle.labelSmall);
            string query = CraftSearchField(search, RecipeSearchControl, filters.search);
            if (query != filters.search)
            {
                filters.search = query;
                craftScroll = Vector2.zero;
            }
            DrawItemSortButton(new Rect(list.xMax - 8 - sortWidth, y, sortWidth, 24), (int)filters.order, SortMenu.RecipeOrder, "Sortuj: ");
            y += 30;
            float typeWidth = Mathf.Min(182, width * 0.55f);
            DrawItemSortButton(new Rect(x, y, typeWidth, 24), filters.type, SortMenu.RecipeType, "Typ: ");
            var available = new Rect(x + typeWidth + 12, y, Mathf.Min(166, width - typeWidth - 12), 24);
            bool onlyAvailable = GUI.Toggle(available, filters.onlyAvailable, " Tylko dostępne", UIStyle.toggle);
            if (onlyAvailable != filters.onlyAvailable)
            {
                filters.onlyAvailable = onlyAvailable;
                craftScroll = Vector2.zero;
            }
            if (available.Contains(Event.current.mousePosition))
                tooltipText = "Pokaż receptury, które możesz teraz wykonać. Liczy się stanowisko, umiejętność i komplet składników.";
        }

        static string CraftSearchField(Rect area, string control, string query)
        {
            if (Event.current.type == EventType.MouseDown && !area.Contains(Event.current.mousePosition)
                && GUI.GetNameOfFocusedControl() == control) GUIUtility.keyboardControl = 0;
            GUI.SetNextControlName(control);
            return GUI.TextField(area, query, 60, new GUIStyle(UIStyle.textField) { fontSize = 13 });
        }

        static string CraftSearchText(string text)
        {
            var folded = new StringBuilder(text.Length);
            foreach (char c in text.Normalize(NormalizationForm.FormD))
                if (char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    folded.Append(c == 'ł' ? 'l' : c == 'Ł' ? 'L' : c);
            return folded.ToString();
        }

        int RecipeTypeIndex(ItemDef product)
        {
            if (craftStation == "forge")
            {
                return product?.type switch
                {
                    "weapon" => 1,
                    "armor" or "shield" => 2,
                    "ammo" => 3,
                    "material" => 4,
                    "rune" => 5,
                    _ => 6
                };
            }
            if (game.IsDrink(product)) return 1;
            if (!string.IsNullOrEmpty(product?.use?.throwAbility)) return 2;
            if (product?.use?.statuses?.Exists(e => e.status != null && e.status.StartsWith("coat_", StringComparison.Ordinal)) == true) return 3;
            string id = product?.id ?? "";
            if (id.EndsWith("_ointment", StringComparison.Ordinal) || id.EndsWith("_salve", StringComparison.Ordinal) || id.EndsWith("_balm", StringComparison.Ordinal)) return 4;
            return 5;
        }

        void FilterAndSortRecipes(List<RecipeDef> recipes, RecipeListState filters)
        {
            var compare = Game.PolishCompare;
            string query = CraftSearchText(filters.search.Trim());
            recipes.RemoveAll(recipe =>
            {
                var product = db.Item(recipe.product);
                if (filters.type != 0 && RecipeTypeIndex(product) != filters.type) return true;
                return query.Length > 0 && CraftSearchText(recipe.name ?? recipe.id).IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && CraftSearchText(product?.name ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0;
            });
            recipes.Sort((a, b) =>
            {
                int order = filters.order switch
                {
                    RecipeOrder.DifficultyAscending => a.skill.CompareTo(b.skill),
                    RecipeOrder.DifficultyDescending => b.skill.CompareTo(a.skill),
                    RecipeOrder.Duration => game.CraftMinutes(a).CompareTo(game.CraftMinutes(b)),
                    _ => 0
                };
                if (order != 0) return order;
                int byName = compare.Compare(a.name, b.name, CompareOptions.IgnoreCase);
                return filters.order == RecipeOrder.NameDescending ? -byName : byName;
            });
        }

        void DrawCraft()
        {
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(660, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 200, 28), "Rzemiosło", UIStyle.header);
            if (CloseButton(r)) return;
            string[] st = { "cooking", "forge", "alchemy" }; string[] sn = { "Gotowanie", "Kowalstwo", "Alchemia" };
            for (int i = 0; i < 3; i++)
            {
                var tb = new Rect(r.x + 170 + i * 124, r.y + 12, 118, 28);
                if (GUI.Button(tb, sn[i] + (game.NearStation(st[i]) ? " ●" : ""), craftStation == st[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) { craftStation = st[i]; experiment.Clear(); experimentResult = null; smithService = false; if (forgeTab == 0 || st[i] != "forge") forgeTab = 0; }
                if (tb.Contains(Event.current.mousePosition)) tooltipText = "<b>" + sn[i] + "</b>\n" + CraftRequirement(st[i]) + (game.NearStation(st[i]) ? UIStyle.Col("\n● Stanowisko jest w pobliżu.", UIStyle.good) : "");
            }
            bool near = game.NearStation(craftStation);
            var reqR = new Rect(r.x + 550, r.y + 10, r.width - 600, 34);
            bool service = smithService && craftStation == "forge";
            GUI.Label(reqR, service ? UIStyle.Col("Kowal pracuje za ciebie – płacisz za usługę.", UIStyle.gold) : near ? UIStyle.Col("✔ Możesz tu pracować.", UIStyle.good) : UIStyle.Col("✖ " + CraftRequirementShort(craftStation), UIStyle.bad), UIStyle.wrapSmall);
            if (reqR.Contains(Event.current.mousePosition)) tooltipText = CraftRequirement(craftStation);
            if (recipeListStation != craftStation)
            {
                recipeListStation = craftStation;
                craftScroll = Vector2.zero;
                GUIUtility.keyboardControl = 0;
            }
            if (DrawForgeTabs(r, out float top))
            {
                if (GUI.GetNameOfFocusedControl() == RecipeSearchControl) GUIUtility.keyboardControl = 0;
                return;
            }
            bool exp = craftStation == "alchemy";
            float lw = exp ? r.width * 0.58f : r.width - 32;
            var lr = new Rect(r.x + 16, top, lw, r.yMax - 16 - top);
            GUI.Box(lr, "", UIStyle.panelDark);
            var recs = game.KnownRecipes(craftStation);
            var unknown = game.UnknownRecipes(craftStation);
            bool hasRecipes = recs.Count > 0 || unknown.Count > 0;
            var filters = ShowRecipeFilters ? RecipeFilters : null;
            float listY = lr.y + 4;
            string interruption = null;
            if (filters != null)
            {
                DrawRecipeFilters(lr, filters);
                listY = lr.y + 68;
                FilterAndSortRecipes(recs, filters);
                if (filters.onlyAvailable) unknown.Clear();
                else FilterAndSortRecipes(unknown, filters);
                if (near) game.CraftInterrupted(out interruption);
            }

            bool canWork = near && interruption == null;
            float power = game.CraftPower(craftStation);
            bool onlyAvailable = filters?.onlyAvailable == true;
            var rows = new List<(RecipeDef recipe, List<string> missing)>();
            foreach (var recipe in recs)
            {
                if (onlyAvailable && (!canWork || power < recipe.skill)) continue;
                var missing = game.MissingIngredients(recipe);
                if (!onlyAvailable || missing.Count == 0) rows.Add((recipe, missing));
            }

            float rowH = filters != null ? 72 : 54, headH = 30;
            float listH = rows.Count * rowH + (unknown.Count > 0 ? headH + unknown.Count * rowH : 0);
            var listView = new Rect(lr.x + 4, listY, lw - 8, lr.yMax - listY - 4);
            craftScroll = GUI.BeginScrollView(listView, craftScroll, new Rect(0, 0, lw - 30, Mathf.Max(listView.height - 2, listH)));
            for (int i = 0; i < rows.Count; i++)
            {
                var (rc, miss) = rows[i];
                var pd = db.Item(rc.product);
                var row = new Rect(0, i * rowH, lw - 32, rowH - 4);
                if (pd != null) UIStyle.Icon(new Rect(row.x + 2, row.y + 6, 36, 36), SpriteLib.Get("items", pd.icon));
                var parts = IngredientParts(rc);
                int vialsNeed = game.VialsNeeded(rc);
                if (vialsNeed > 0) parts.Add(db.ItemName(Game.EmptyVial) + (vialsNeed > 1 ? " ×" + vialsNeed : ""));
                int cq = game.ExpectedCraftQuality(rc);   // jakość, z jaką wyrób wyjdzie teraz spod twoich rąk
                string title = "<b>" + rc.name + "</b>" + (rc.count > 1 ? " ×" + rc.count : "") + (cq > 0 ? UIStyle.Col(" " + new string('★', cq), UIStyle.gold) : "");
                string duration = Game.Dur(game.CraftMinutes(rc));
                // alchemia może się nie udać – szansa w nawiasie na przycisku (jak w całej grze), szerszy przycisk
                bool brew = craftStation == "alchemy";
                string craftLabel = brew ? "Wytwórz (" + Mathf.RoundToInt(game.BrewSuccessChance(rc) * 100f) + "%)" : "Wytwórz";
                float bw = brew ? 124 : 92;
                if (filters != null)
                {
                    GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 48, 20), title, UIStyle.label);
                    GUI.Label(new Rect(row.x + 44, row.y + 20, row.width - 58 - bw, 18), UIStyle.Col("Trudność " + rc.skill + " · " + duration, UIStyle.dim), UIStyle.labelSmall);
                }
                else
                    GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 58 - bw, 20), title + UIStyle.Col("  (" + (rc.skill > 0 ? "trudność " + rc.skill + " · " : "") + duration + ")", UIStyle.dim), UIStyle.label);
                if (ingStyle == null) ingStyle = new GUIStyle(UIStyle.wrapSmall) { padding = new RectOffset(2, 2, 0, 0) };
                GUI.Label(new Rect(row.x + 44, row.y + (filters != null ? 38 : 19), row.width - 58 - bw, 31), UIStyle.Col(UIStyle.Fit(ingStyle, string.Join(" + ", parts), row.width - 58 - bw, 31), miss.Count == 0 ? UIStyle.good : UIStyle.dim), ingStyle);
                bool skillOk = power >= rc.skill;
                var cb = new Rect(row.xMax - bw - 4, row.y + (filters != null ? 28 : 10), bw, 30);
                GUI.enabled = canWork && miss.Count == 0 && skillOk;
                if (GUI.Button(cb, craftLabel, UIStyle.buttonSmall)) { if (game.Craft(rc.id)) audioManager?.Play(craftStation == "alchemy" ? "brew" : "craft", 0.8f); AfterPlayerAction(); }
                GUI.enabled = true;
                if (cb.Contains(Event.current.mousePosition)) tooltipText = CraftButtonTip(rc, near, miss, power, interruption);
                if (pd != null && new Rect(row.x, row.y, 40, 48).Contains(Event.current.mousePosition)) tooltipText = ItemTip(pd, cq);
            }
            // nieznane receptury kuźni – wyszarzone, z podpowiedzią, gdzie je poznać
            if (unknown.Count > 0)
            {
                float uy = rows.Count * rowH;
                GUI.Label(new Rect(4, uy + 4, lw - 40, 22), UIStyle.Col("Nieznane receptury (" + unknown.Count + ")", UIStyle.gold), UIStyle.labelBold);
                uy += headH;
                for (int i = 0; i < unknown.Count; i++)
                {
                    var rc = unknown[i];
                    var pd = db.Item(rc.product);
                    var row = new Rect(0, uy + i * rowH, lw - 32, rowH - 4);
                    var oc = GUI.color; GUI.color = new Color(1, 1, 1, 0.45f);
                    if (pd != null) UIStyle.Icon(new Rect(row.x + 2, row.y + 6, 36, 36), SpriteLib.Get("items", pd.icon));
                    GUI.color = oc;
                    GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 50, 20), UIStyle.Col("<b>" + rc.name + "</b>" + (rc.count > 1 ? " ×" + rc.count : ""), UIStyle.dim), UIStyle.label);
                    GUI.Label(new Rect(row.x + 44, row.y + 20, row.width - 50, 18), UIStyle.Col("Trudność " + rc.skill + " · " + Game.Dur(game.CraftMinutes(rc)), UIStyle.dim), UIStyle.labelSmall);
                    if (ingStyle == null) ingStyle = new GUIStyle(UIStyle.wrapSmall) { padding = new RectOffset(2, 2, 0, 0) };
                    GUI.Label(new Rect(row.x + 44, row.y + 38, row.width - 50, 31), UIStyle.Col(UIStyle.Fit(ingStyle, "Gdzie poznać: " + rc.learn, row.width - 50, 31), UIStyle.dim), ingStyle);
                    if (pd != null && new Rect(row.x, row.y, 40, 48).Contains(Event.current.mousePosition)) tooltipText = ItemTip(pd, game.ExpectedCraftQuality(rc));
                    else if (row.Contains(Event.current.mousePosition))
                    {
                        var parts = IngredientParts(rc);
                        tooltipText = "<b>" + rc.name + "</b> – receptura nieznana\n" + rc.learn + "\n" + UIStyle.Col("Składniki: " + string.Join(" + ", parts) + " · " + Game.Dur(game.CraftMinutes(rc)), UIStyle.dim);
                    }
                }
            }
            if (rows.Count == 0 && unknown.Count == 0)
            {
                string empty = hasRecipes ? (onlyAvailable ? "Brak pasujących receptur do wykonania w tej chwili." : "Brak receptur pasujących do filtrów.")
                    : exp ? "Nie znasz żadnych receptur. Kup księgę z recepturami lub połącz składniki w eksperymencie." : "Brak receptur.";
                GUI.Label(new Rect(8, 8, lw - 40, 60), empty, UIStyle.wrap);
            }
            GUI.EndScrollView();
            if (!exp) return;
            // eksperymenty
            var er = new Rect(lr.xMax + 12, top, r.width - lw - 44, r.yMax - 16 - top);
            GUI.Box(er, "", UIStyle.panelDark);
            GUI.Label(new Rect(er.x + 8, er.y + 4, er.width - 100, 22), "Eksperyment (2–5 składników)", UIStyle.labelBold);
            int vialsHave = game.CountItem(Game.EmptyVial);
            var vr = new Rect(er.xMax - 90, er.y + 4, 82, 22);
            GUI.Label(vr, UIStyle.Col("fiolki: " + vialsHave, vialsHave > 0 ? UIStyle.dim : UIStyle.bad), new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleRight });
            if (vr.Contains(Event.current.mousePosition)) tooltipText = "<b>Puste fiolki</b>\nDo odkrywania receptur przygotuj pustą fiolkę. Przy znanej recepturze fiolki zużywają tylko napoje, oleje i ciecze do rzucania. Woda, alkohol i krew oddają fiolki po przelaniu.";
            string sel = experiment.Count == 0 ? UIStyle.Col("Kliknij składniki poniżej.", UIStyle.dim) : string.Join(" + ", experiment.ConvertAll(db.ItemName));
            GUI.Label(new Rect(er.x + 8, er.y + 28, er.width - 16, 44), sel, UIStyle.wrapSmall);
            GUI.enabled = near && experiment.Count >= 2;
            var pb = new Rect(er.x + 8, er.y + 74, er.width / 2 - 12, 30);
            if (GUI.Button(pb, "Połącz", UIStyle.buttonSmall)) { experimentResult = game.Experiment(new List<string>(experiment)); experiment.Clear(); audioManager?.Play("brew", 0.8f); AfterPlayerAction(); }
            GUI.enabled = true;
            if (pb.Contains(Event.current.mousePosition)) tooltipText = "<b>Połącz</b>\nNowa mieszanka daje wyrób i odkrywa recepturę. Znana mieszanka podlega wymaganiom i ryzyku zwykłego warzenia. Złe połączenie zużywa składniki.";
            if (GUI.Button(new Rect(er.x + er.width / 2 + 4, er.y + 74, er.width / 2 - 12, 30), "Wyczyść", UIStyle.buttonSmall)) { experiment.Clear(); experimentResult = null; }
            float controlsY = er.y + 110;
            float sortWidth = Mathf.Min(162, er.width * 0.46f);
            var sortButton = new Rect(er.xMax - 8 - sortWidth, controlsY, sortWidth, 24);
            var search = new Rect(er.x + 58, controlsY, sortButton.x - er.x - 64, 24);
            GUI.Label(new Rect(er.x + 8, controlsY, 48, 24), "Szukaj:", UIStyle.labelSmall);
            string query = CraftSearchField(search, IngredientSearchControl, ingredientSearch);
            if (query != ingredientSearch)
            {
                ingredientSearch = query;
                craftScroll2 = Vector2.zero;
            }
            DrawItemSortButton(sortButton, (int)ingredientSort, SortMenu.Ingredients, "Sortuj: ");

            float ly = controlsY + 30;
            if (experimentResult != null)
            {
                float resultWidth = er.width - 16;
                string result = UIStyle.Col(experimentResult, UIStyle.gold);
                float resultHeight = UIStyle.wrapSmall.CalcHeight(new GUIContent(result), resultWidth);
                GUI.Label(new Rect(er.x + 8, ly, resultWidth, resultHeight), result, UIStyle.wrapSmall);
                ly += resultHeight + 4;
            }
            var ings = ExperimentIngredients();
            if (ings.Count == 0)
            {
                GUI.Label(new Rect(er.x + 8, ly, er.width - 16, 36),
                    string.IsNullOrWhiteSpace(ingredientSearch) ? "Nie masz składników." : "Brak składników o tej nazwie.", UIStyle.wrapSmall);
                return;
            }
            craftScroll2 = GUI.BeginScrollView(new Rect(er.x + 4, ly, er.width - 8, er.yMax - ly - 6), craftScroll2, new Rect(0, 0, er.width - 30, Mathf.Max(10, ings.Count * 36)));
            for (int i = 0; i < ings.Count; i++)
            {
                var (d, available) = ings[i];
                var row = new Rect(0, i * 36, er.width - 32, 34);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 2, 30, 30), SpriteLib.Get("items", d.icon));
                GUI.Label(new Rect(row.x + 36, row.y + 2, row.width - 40, 20), d.name + UIStyle.Col(" ×" + available, UIStyle.dim), UIStyle.labelSmall);
                GUI.Label(new Rect(row.x + 36, row.y + 18, row.width - 40, 16), UIStyle.Col(string.Join(" · ", d.categories), UIStyle.magic), new GUIStyle(UIStyle.labelSmall) { fontSize = 11 });
                if (GUI.Button(row, "", GUIStyle.none) && available > 0 && experiment.Count < 5) experiment.Add(d.id);
                if (row.Contains(Event.current.mousePosition)) ItemHover(d, 0);
            }
            GUI.EndScrollView();
        }

        /// <summary>Składniki receptury do wyświetlenia; takie same grupy zwijane do „5× nazwa”.</summary>
        List<string> IngredientParts(RecipeDef rc)
        {
            var names = new List<string>(); var counts = new Dictionary<string, int>();
            foreach (var grp in rc.ingredients)
            {
                string n = string.Join(" / ", grp.ConvertAll(db.ItemName));
                if (counts.TryGetValue(n, out int c)) counts[n] = c + 1; else { counts[n] = 1; names.Add(n); }
            }
            return names.ConvertAll(n => counts[n] > 1 ? counts[n] + "× " + n : n);
        }

        List<(ItemDef item, int available)> ExperimentIngredients()
        {
            var compare = Game.PolishCompare;
            string query = CraftSearchText(ingredientSearch.Trim());
            var counts = new Dictionary<ItemDef, int>();
            foreach (var stack in game.state.pc.inventory)
            {
                var item = db.Item(stack.id);
                if (item == null || (item.type != "ingredient" && item.categories.Count == 0)) continue;
                if (query.Length > 0 && CraftSearchText(item.name ?? item.id).IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                counts.TryGetValue(item, out int count);
                counts[item] = count + stack.count;
            }
            foreach (var id in experiment)
            {
                var item = db.Item(id);
                if (item != null && counts.TryGetValue(item, out int available)) counts[item] = Mathf.Max(0, available - 1);
            }

            var ingredients = new List<(ItemDef item, int available)>(counts.Count);
            foreach (var entry in counts) ingredients.Add((entry.Key, entry.Value));
            ingredients.Sort((a, b) =>
            {
                if (ingredientSort == IngredientOrder.AvailableCount && a.available != b.available)
                    return b.available.CompareTo(a.available);
                int byName = compare.Compare(a.item.name, b.item.name, CompareOptions.IgnoreCase);
                return ingredientSort == IngredientOrder.NameDescending ? -byName : byName;
            });
            return ingredients;
        }

        // ------------------------------------------------------------------ odpoczynek
        void DrawRest()
        {
            var c = game.state.pc;
            var jl = game.state.jail;
            bool jailed = jl != null && !jl.served && !jl.escaped && game.level != null && game.level.locationId == jl.loc;
            // co nie pozwala odpocząć – widać od razu w oknie, a nie dopiero po kliknięciu
            bool canRest = game.CanRest(out var restWhy);
            float extra = canRest ? 0 : 22;
            var r = PanelRect(440, (jailed ? 372 : 330) + extra);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 300, 28), "Odpoczynek", UIStyle.header);
            if (CloseButton(r)) return;
            if (jailed)
            {
                int left = Mathf.Max(0, jl.releaseAt - game.NowMinutes);
                var jb = new Rect(r.x + 20, r.yMax - 46, 400, 32);
                if (GUI.Button(jb, "Odsiedź wyrok (" + left / 60 + " h " + left % 60 + " min)", UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(left + 1, false); AfterPlayerAction(); return; }
                if (jb.Contains(Event.current.mousePosition)) tooltipText = "<b>Odsiedź wyrok</b>\nCzekasz w celi do końca kary. Klucznik karmi cię kaszą (Sytość nie spadnie poniżej 35). Potem krata się otworzy, a rzeczy odbierzesz z depozytu.";
            }
            bool bed = false;
            if (game.level != null) foreach (var o in game.level.objects) if ((o.kind == "bed" || o.kind == "campfire") && P2.Cheb(new P2(o.x, o.y), game.player.Pos) <= 1) bed = true;
            GUI.Label(new Rect(r.x + 16, r.y + 44, 400, 22), "Wypoczęcie " + NeedValue(100 - c.fatigue) + "/100 · Sytość " + NeedValue(c.food) + "/100", UIStyle.labelSmall);
            var restInfo = new Rect(r.x + 16, r.y + 66, 400, 22 + extra);
            GUI.Label(restInfo, !canRest ? UIStyle.Col(restWhy, UIStyle.bad) : bed ? UIStyle.Col("Łóżko/ognisko obok – sen będzie lepszy.", UIStyle.good) : UIStyle.Col("Śpiąc na gołej ziemi, odpoczniesz gorzej.", UIStyle.dim), UIStyle.wrapSmall);
            if (!canRest && restInfo.Contains(Event.current.mousePosition))
                tooltipText = "<b>Nie odpoczniesz</b>\nOddal się od zagrożenia i spróbuj ponownie.";
            float y = r.y + 96 + extra;
            bool restEnabled = canRest || jailed;
            var w1 = new Rect(r.x + 20, y, 400, 32);
            GUI.enabled = restEnabled;
            if (GUI.Button(w1, "Czekaj 1 godzinę", UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(60, false); AfterPlayerAction(); }
            if (w1.Contains(Event.current.mousePosition)) tooltipText = "<b>Czekaj 1 godzinę</b>\n" + (restEnabled ? RestEffects(60, false, 1) : restWhy);
            y += 38;
            var w2 = new Rect(r.x + 20, y, 400, 32);
            int hNow = Calendar.Hour(game.state.time);
            bool toDusk = hNow >= 6 && hNow < 20;
            int waitMin = (((toDusk ? 20 : 6) - hNow + 24) % 24) * 60 - game.state.time.minute % 60;
            string waitLbl = "Czekaj do " + (toDusk ? "zmierzchu" : "świtu") + " (" + Game.Dur(waitMin) + ")";
            if (w2.Contains(Event.current.mousePosition)) tooltipText = "<b>" + waitLbl + "</b>\n" + (restEnabled ? RestEffects(waitMin, false, 1) : restWhy);
            if (GUI.Button(w2, waitLbl, UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(waitMin, false); AfterPlayerAction(); }
            y += 38;
            GUI.enabled = restEnabled && c.fatigue > 20;
            var w3 = new Rect(r.x + 20, y, 400, 32);
            if (GUI.Button(w3, "Śpij 8 godzin", UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(480, true, bed ? 2 : 1); AfterPlayerAction(); }
            GUI.enabled = true;
            if (w3.Contains(Event.current.mousePosition))
                tooltipText = "<b>Sen (8 godzin)</b>\n" + (!restEnabled ? restWhy : c.fatigue <= 20 ? UIStyle.Col(game.Substitute("Nie jesteś {g:zmęczony|zmęczona} (Wypoczęcie co najmniej 80)."), UIStyle.bad) : RestEffects(480, true, bed ? 2 : 1));
            y += 38;
            var food = new List<ItemStack>(); foreach (var s in c.inventory) { var d = db.Item(s.id); if (d != null && d.type == "food" && d.use != null && d.use.food > 0) food.Add(s); }
            GUI.Label(new Rect(r.x + 20, y, 400, 22), food.Count > 0 ? "Zjedz:" : UIStyle.Col("Nie masz jedzenia.", UIStyle.dim), UIStyle.labelSmall); y += 22;
            float fx = r.x + 20;
            foreach (var s in food)
            {
                var d = db.Item(s.id);
                var br = new Rect(fx, y, 40, 40);
                if (GUI.Button(br, "", UIStyle.slot)) { game.UseInventoryItem(c.inventory.IndexOf(s)); AfterPlayerAction(); break; }
                UIStyle.Icon(new Rect(br.x + 4, br.y + 4, 32, 32), SpriteLib.Get("items", d.icon));
                if (br.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, 0);
                fx += 44;
                if (fx > r.xMax - 50) break;
            }
        }

        string RestEffects(int minutes, bool sleep, int q)
        {
            var c = game.state.pc;
            var f = game.ForecastRest(minutes, sleep, q);
            string hunger = Stats.HungerCondition(f.foodAfter), tiredness = Stats.FatigueCondition(f.fatigueAfter);
            string food = NeedChange("Sytość", c.food, f.foodAfter);
            string rest = NeedChange("Wypoczęcie", 100 - c.fatigue, 100 - f.fatigueAfter);
            var lines = new List<string> { (hunger == null ? food : UIStyle.Col(food, UIStyle.bad)) + " · " + (tiredness == null ? rest : UIStyle.Col(rest, UIStyle.bad)) };
            string risk = f.foodAfter <= 0 ? (sleep ? "Wygłodzenie. Ryzyko utraty PZ po przebudzeniu." : "Wygłodzenie. Ryzyko utraty PZ podczas czekania.")
                : hunger != null ? "Głód." : "";
            if (tiredness != null) risk += (risk.Length == 0 ? "" : " ") + TraitName(tiredness) + ".";
            if (risk.Length > 0) lines.Add(UIStyle.Col(risk, UIStyle.bad));
            var gains = new List<string>();
            if (f.hpGain > 0 && (sleep || f.foodAfter > 0)) gains.Add("Zdrowie +" + f.hpGain);
            if (f.energyGain > 0 && !sleep) gains.Add("Energia +" + f.energyGain);
            float strain = 0; foreach (var el in GameDB.Elements) strain = Mathf.Max(strain, U.GetOr(c.strain, el));
            if (strain > 0 && f.strainDrop >= 1) gains.Add(strain <= f.strainDrop ? "Piętno zniknie" : "Piętno −" + Mathf.RoundToInt(f.strainDrop));
            if (gains.Count > 0) lines.Add(UIStyle.Col(string.Join(" · ", gains), UIStyle.dim));
            return string.Join("\n", lines);
        }

        static string NeedChange(string label, float before, float after)
        {
            float delta = after - before;
            string value = after > 0 && after < 1 ? NeedValue(after) : Num(after, 2);
            return label + " " + value + (Math.Abs(delta) >= 0.05f ? " (" + Signed(delta) + ")" : "");
        }

        // ------------------------------------------------------------------ ołtarze
        void DrawAltar(bool kainer)
        {
            var o = game.pendingAltar;
            if (o == null) { panel = Panel.None; return; }
            var g = db.God(o.data);
            var c0 = game.state.pc;
            bool penance = !kainer && !string.IsNullOrEmpty(c0.god) && c0.god == o.data && game.level != null && game.level.settlement && game.PenanceNeeded;
            var r = PanelRect(560, kainer ? (kainerGiftPick ? 470 : 430) : (penance ? 404 : 360));
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 70, 28), o.name ?? ("Ołtarz " + db.GodGen(g?.id)), UIStyle.header);
            if (CloseButton(r)) return;
            if (kainer)
            {
                DrawKainerAltar(o, r);
                return;
            }
            var c = game.state.pc;
            string info = g != null ? g.desc : "";
            GUI.Label(new Rect(r.x + 20, r.y + 46, r.width - 40, 110), info, UIStyle.wrapSmall);
            string rel = string.IsNullOrEmpty(c.god) ? "Nie masz patrona. Możesz obrać go u kapłana." : c.god == o.data ? "To ołtarz twojego patrona. Modlitwa (raz na dzień) daje błogosławieństwo, wiarę i zmniejsza Piętno." : "To nie twój patron, ale ofiara może złagodzić Piętno żywiołu tego boga.";
            GUI.Label(new Rect(r.x + 20, r.y + 160, r.width - 40, 44), UIStyle.Col(rel, UIStyle.gold), UIStyle.wrapSmall);
            float y = r.y + 210;
            int[] offers = { 0, 10, 50, 150 };
            for (int k = 0; k < offers.Length; k++)
            {
                int off = offers[k];
                var br = new Rect(r.x + 20 + (k % 2) * 270, y + (k / 2) * 40, 250, 34);
                GUI.enabled = off <= c.gold;
                if (GUI.Button(br, off == 0 ? "Pomódl się" : "Ofiara " + off + " " + db.config.currencyShort, UIStyle.buttonSmall)) { panel = Panel.None; game.PrayAt(o, off); AfterPlayerAction(); GUI.enabled = true; return; }
                GUI.enabled = true;
                if (br.Contains(Event.current.mousePosition)) tooltipText = PrayTip(g, off);
            }
            if (penance)
            {
                var pb = new Rect(r.x + 20, y + 84, 520, 34);
                string pwhy = game.PenanceBlocker(o);
                GUI.enabled = pwhy == null;
                if (GUI.Button(pb, "Pokuta (" + Game.Money(game.PenanceCost) + ", doba postu i modlitwy)", UIStyle.buttonSmall)) { panel = Panel.None; game.Penance(o); AfterPlayerAction(); GUI.enabled = true; return; }
                GUI.enabled = true;
                if (pb.Contains(Event.current.mousePosition)) tooltipText = PenanceTip(pwhy);
            }
            GUI.Label(new Rect(r.x + 20, r.yMax - 30, r.width - 40, 22), UIStyle.Col("Modlitwa tutaj ustala miejsce powrotu po Ostatniej Podróży.", UIStyle.dim), UIStyle.labelSmall);
        }

        bool kainerGiftPick;

        /// <summary>Ołtarz Kainera: modlitwa, ofiara krwi, Piętno za trwały dar – albo zniszczenie.</summary>
        void DrawKainerAltar(MapObject o, Rect r)
        {
            var c = game.state.pc;
            GUI.Label(new Rect(r.x + 20, r.y + 46, r.width - 40, 76), "Czarny kamień, kości, zaschnięta krew. Od ołtarza bije chłód, który wysysa ciepło z kości. Kapłani wszystkich żywiołów są zgodni: takie miejsca należy niszczyć. A jednak coś w tym chłodzie obiecuje.", UIStyle.wrapSmall);
            string stateTxt = o.used ? "Ołtarz jest rozbity." : o.open ? "Ten ołtarz przyjął już twój dar – możesz go jeszcze zniszczyć." : game.KainerDebt > 0 ? "Kainer o tobie pamięta." : "";
            GUI.Label(new Rect(r.x + 20, r.y + 124, r.width - 40, 22), UIStyle.Col(stateTxt, UIStyle.dim), UIStyle.labelSmall);
            float y = r.y + 152;
            var b1 = new Rect(r.x + 20, y, 250, 34); var b2 = new Rect(r.x + 290, y, 250, 34);
            var b3 = new Rect(r.x + 20, y + 40, 250, 34); var b4 = new Rect(r.x + 290, y + 40, 250, 34);
            string wPray = game.KainerRiteBlocker(o, "pray"), wBlood = game.KainerRiteBlocker(o, "blood"), wMark = game.KainerRiteBlocker(o, "mark");
            GUI.enabled = wPray == null;
            if (GUI.Button(b1, "Pomódl się do Kainera", UIStyle.buttonSmall)) { panel = Panel.None; kainerGiftPick = false; game.KainerPray(o); AfterPlayerAction(); GUI.enabled = true; return; }
            GUI.enabled = wBlood == null;
            if (GUI.Button(b2, "Ofiara krwi (−" + game.BloodCost() + " PZ)", UIStyle.buttonSmall)) { panel = Panel.None; kainerGiftPick = false; game.KainerBlood(o); AfterPlayerAction(); GUI.enabled = true; return; }
            GUI.enabled = wMark == null;
            if (GUI.Button(b3, kainerGiftPick ? "Przyjmij Piętno – wybierz dar:" : "Przyjmij Piętno Kainera…", kainerGiftPick ? UIStyle.buttonSel : UIStyle.buttonSmall)) kainerGiftPick = !kainerGiftPick;
            GUI.enabled = !o.used;
            if (GUI.Button(b4, "Zniszcz ołtarz", UIStyle.buttonSmall)) { panel = Panel.None; kainerGiftPick = false; game.DesecrateKainerAltar(o); AfterPlayerAction(); GUI.enabled = true; return; }
            GUI.enabled = true;
            var mp = Event.current.mousePosition;
            if (b1.Contains(mp)) tooltipText = KainerTip("pray", wPray);
            else if (b2.Contains(mp)) tooltipText = KainerTip("blood", wBlood);
            else if (b3.Contains(mp)) tooltipText = KainerTip("mark", wMark);
            else if (b4.Contains(mp)) tooltipText = "<b>Zniszcz ołtarz</b>\n• Wiara +5, doświadczenie +40" + (o.open && game.KainerDebt > 0 ? "\n• Dług wobec Kainera −1 (" + game.Substitute("{g:modliłeś|modliłaś}") + " się przy nim)" : "") + (o.used ? "\n" + UIStyle.Col("Już rozbity.", UIStyle.bad) : "");
            y += 84;
            if (kainerGiftPick && wMark == null)
            {
                for (int i = 0; i < Game.KainerGifts.Length; i++)
                {
                    string gid = Game.KainerGifts[i];
                    var gb = new Rect(r.x + 20 + i * 176, y, 168, 34);
                    bool taken = c.kainerGifts.Contains(gid);
                    GUI.enabled = !taken;
                    if (GUI.Button(gb, Game.KainerGiftNames[i], UIStyle.buttonSmall)) { panel = Panel.None; kainerGiftPick = false; game.KainerMark(o, gid); AfterPlayerAction(); GUI.enabled = true; return; }
                    GUI.enabled = true;
                    if (gb.Contains(mp)) tooltipText = KainerGiftTip(gid, taken);
                }
            }
            if (GUI.Button(new Rect(r.xMax - 270, r.yMax - 52, 250, 36), "Odejdź", UIStyle.button)) { panel = Panel.None; kainerGiftPick = false; }
        }

        string KainerTip(string rite, string why)
        {
            var c = game.state.pc;
            var sb = new System.Text.StringBuilder();
            bool god = !string.IsNullOrEmpty(c.god);
            string faith(int n) => god ? "• Wiara w " + db.GodGen(c.god) + " −" + n + " (teraz " + (int)c.faith + "/100); łaska patrona gaśnie" + (db.professions.TryGetValue(c.profession, out var pf) && pf.needsGod && c.faith - n <= 0 ? UIStyle.Col(" – przy wierze 0 tracisz Znamię kapłańskie!", UIStyle.bad) : "") + "\n" : "";
            string scent = "• Woń grobu na 2 doby: kapłan, strażnik albo inkwizytor, który cię z nią zobaczy, podnosi herezję o " + Game.ScentHeresy + ", a kapłani odmawiają usług. Zmyje ją woda święcona.\n";
            string debt(int n) => "• Dług wobec Kainera +" + n + " – w Ostatniej Podróży cienie Kainera szybsze o " + Mathf.RoundToInt(n * Game.KainerDebtShadeSpeed * 100) + "%\n";
            switch (rite)
            {
                case "pray":
                    sb.Append("<b>Modlitwa do Kainera</b>\n").Append(faith(Game.KainerPrayerFaith))
                      .Append(UIStyle.Col("• Chłód grobu na dobę: odporność na śmierć +30%, strach nie działa, nieumarli zauważają cię z połowy odległości", UIStyle.good)).Append("\n").Append(scent).Append(debt(1));
                    break;
                case "blood":
                    sb.Append("<b>Ofiara krwi</b>\n• Zdrowie −").Append(game.BloodCost()).Append(" i krwawienie\n").Append(faith(Game.KainerBloodFaith))
                      .Append(UIStyle.Col("• Łaska Kainera na dobę: kradzież życia " + Mathf.RoundToInt(Game.KainerLifesteal * 100) + "%, +" + Mathf.RoundToInt(Game.KainerDmgVsLiving * 100) + "% obrażeń przeciw żywym, raz śmiertelny cios zostawia cię z 1 PZ, kultyści nie atakują pierwsi", UIStyle.good)).Append("\n").Append(scent).Append(debt(2));
                    break;
                default:
                    sb.Append("<b>Piętno Kainera</b>\n").Append(UIStyle.Col("• Piętno Kainera na zawsze (" + c.kainerMarks + " → " + (c.kainerMarks + 1) + "/3): −5 PZ, −10% odporności na śmierć, −1 Ogłada. Trzecie Piętno kończy grę.", UIStyle.bad)).Append("\n")
                      .Append(faith(Game.KainerMarkFaith)).Append(UIStyle.Col("• Trwały dar do wyboru: Wyssanie życia, Nieumarły oddech albo Cień Kainera", UIStyle.good)).Append("\n").Append(scent).Append(debt(2));
                    break;
            }
            sb.Append(UIStyle.Col("Każdy ołtarz przyjmuje jeden dar.", UIStyle.dim));
            if (why != null) sb.Append("\n").Append(UIStyle.Col(why, UIStyle.bad));
            return sb.ToString();
        }

        string KainerGiftTip(string gift, bool taken)
        {
            string t;
            switch (gift)
            {
                case "drain": var ab = db.Ability("kainer_drain"); t = ab != null ? AbilityTip(ab) + "\n" + UIStyle.Col("Magia śmierci: każde użycie to grzech (wiara −10), a przy świadkach w osadzie – herezja.", UIStyle.bad) : "Wyssanie życia"; break;
                case "breath": t = "<b>Nieumarły oddech</b>\nNocą i w podziemiach zdrowie wraca o połowę szybciej.\nOdporność na truciznę +50%."; break;
                default: t = "<b>Cień Kainera</b>\nW Ostatniej Podróży cienie Kainera stoją przez pierwsze " + Game.KainerShadowGiftTurns + " tur – masz czas, by uciec ku światłu."; break;
            }
            return t + (taken ? "\n" + UIStyle.Col("Ten dar już masz.", UIStyle.bad) : "");
        }

        string PenanceTip(string why)
        {
            var c = game.state.pc;
            var sb = new System.Text.StringBuilder("<b>Pokuta</b>\nDoba postu i modlitwy w świątyni, opłata " + Game.Money(game.PenanceCost) + " (50 + 25 za każdy punkt Długu" + (game.Var("mark_lost") > 0 ? ", +100 za Znamię" : "") + ").\n");
            if (game.player.Has("grave_scent")) sb.Append("• Zmywa Woń grobu\n");
            if (c.faith < 50) sb.Append("• Wiara wraca do 50 (teraz ").Append((int)c.faith).Append(")\n");
            if (game.KainerDebt > 0) sb.Append("• Dług wobec Kainera −2 (teraz ").Append(game.KainerDebt).Append(")\n");
            if (game.Var("mark_lost") > 0) sb.Append("• Odzyskujesz Znamię kapłańskie\n");
            sb.Append(UIStyle.Col("Piętno Kainera zostaje na zawsze. Wróg w pobliżu przerwie pokutę (opłata przepada dopiero po jej ukończeniu).", UIStyle.dim));
            if (why != null) sb.Append("\n").Append(UIStyle.Col(why, UIStyle.bad));
            return sb.ToString();
        }

        /// <summary>Mechaniczne skutki modlitwy lub ofiary przy ołtarzu.</summary>
        string PrayTip(GodDef g, int off)
        {
            var c = game.state.pc;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(off == 0 ? "Modlitwa" : "Ofiara " + off + " " + db.config.currencyShort).Append("</b>\n");
            if (g == null) return sb.ToString();
            if (string.IsNullOrEmpty(c.god))
                sb.Append("Nie masz patrona, więc bóg nie odpowie łaską. Ustalasz tu jednak miejsce powrotu po Ostatniej Podróży.");
            else if (c.god == g.id)
            {
                bool prayed = game.Var("prayed_day") == game.state.time.day + 1;
                if (prayed) { sb.Append(UIStyle.Col(game.Substitute("{g:Modliłeś|Modliłaś}") + " się już dziś – wróć jutro (ofiary też raz na dobę).", UIStyle.bad)); return sb.ToString(); }
                float gain = game.PrayerFaithGain(off);
                var bl = db.Status(g.blessing);
                int turns = 600 + (int)Mathf.Min(100, c.faith + gain) * 10;
                sb.Append("• Wiara +").Append(Num(gain)).Append(" (teraz ").Append((int)c.faith).Append("/100)").Append(off > Game.FaithOfferingMax * 10 ? UIStyle.Col(" – ofiara ponad " + Game.FaithOfferingMax * 10 + " " + db.config.currencyShort + " nie dodaje już wiary", UIStyle.dim) : "").Append("\n");
                if (bl != null) sb.Append("• ").Append(bl.name).Append(" na ok. ").Append(Mathf.RoundToInt(turns * db.config.secondsPerTurn / 3600f)).Append(" h: ").Append(StatusEffectText(bl)).Append("\n");
                if (!string.IsNullOrEmpty(g.element)) sb.Append("• Piętno ").Append(GameDB.ElementName(g.element)).Append(" −25\n");
                sb.Append("• Miejsce powrotu po Ostatniej Podróży\n• Trwa 3 tury");
            }
            else
            {
                sb.Append("To nie twój patron (").Append(db.God(c.god)?.name).Append("). ");
                if (off > 0 && !string.IsNullOrEmpty(g.element)) sb.Append("Ofiara łagodzi Piętno ").Append(GameDB.ElementName(g.element)).Append(" o ").Append(off / 2).Append(".");
                else sb.Append("Zwykła modlitwa tylko ustala miejsce powrotu po Ostatniej Podróży.");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ tablica ogłoszeń
        void DrawContracts()
        {
            var r = PanelRect(Mathf.Min(860, VW - 20), Mathf.Min(560, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 500, 28), "Tablica ogłoszeń – " + game.LocName(game.state.location), UIStyle.header);
            if (CloseButton(r)) return;
            var list = game.BoardContracts(game.state.location);
            var cr = new Rect(r.x + 16, r.y + 50, r.width - 32, r.height - 66);
            string poster = game.WantedPosterText();   // list gończy za graczem – w osadach królestwa z ≥ 100 pkt (część 70)
            if (poster != null)
            {
                var pr = new Rect(cr.x, cr.y, cr.width, 96);
                GUI.Box(pr, "", UIStyle.slot);
                GUI.Label(new Rect(pr.x + 12, pr.y + 6, pr.width - 24, pr.height - 12), UIStyle.Col(poster, UIStyle.bad), UIStyle.wrapSmall);
                cr.y += 102; cr.height -= 102;
            }
            GUI.Box(cr, "", UIStyle.panelDark);
            float rowH = 110;
            contractScroll = GUI.BeginScrollView(new Rect(cr.x + 4, cr.y + 4, cr.width - 8, cr.height - 8), contractScroll, new Rect(0, 0, cr.width - 30, Mathf.Max(cr.height - 10, list.Count * rowH)));
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var row = new Rect(4, i * rowH, cr.width - 40, rowH - 6);
                GUI.Box(row, "", UIStyle.slot);
                GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 180, 22), "<b>" + c.title + "</b>" + (c.accepted ? UIStyle.Col("  (przyjęty)", UIStyle.good) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 10, row.y + 26, row.width - 180, 40), c.text, UIStyle.wrapSmall);
                ContractHintLine(c, new Rect(row.x + 10, row.y + 66, row.width - 180, 18));
                string prog = c.type == "deliver" ? "Dostarcz do: " + game.LocName(c.destLocation) : game.ContractProgressText(c);
                int days = c.accepted ? c.deadlineDay - game.state.time.day : Math.Max(7, Math.Max(c.completionDays, c.deadlineDay - game.state.time.day));
                GUI.Label(new Rect(row.x + 10, row.y + 84, row.width - 180, 18), UIStyle.Col(prog + " · nagroda " + c.reward + " " + db.config.currencyShort + " · termin: " + Math.Max(0, days) + " dni", UIStyle.dim), UIStyle.labelSmall);
                if (!c.accepted) { if (GUI.Button(new Rect(row.xMax - 160, row.y + 26, 150, 32), "Przyjmij", UIStyle.buttonSmall)) game.AcceptContract(c); }
                else if (game.CanTurnIn(c)) { if (GUI.Button(new Rect(row.xMax - 160, row.y + 26, 150, 32), "Rozlicz", UIStyle.button)) game.TurnInContract(c); }
                else if (!c.done) { if (GUI.Button(new Rect(row.xMax - 160, row.y + 30, 150, 26), "Zrezygnuj", UIStyle.buttonSmall)) { game.AbandonContract(c); GUI.EndScrollView(); return; } }
            }
            if (list.Count == 0) GUI.Label(new Rect(10, 10, 500, 30), "Brak ogłoszeń. Zajrzyj za kilka dni.", UIStyle.label);
            GUI.EndScrollView();
        }

        /// <summary>Wskazówka kontraktu w jednym wierszu, z pełną treścią w dymku.</summary>
        void ContractHintLine(ContractState c, Rect hr)
        {
            if (string.IsNullOrEmpty(c.hint)) return;
            GUI.Label(hr, UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, c.hint, hr.width, hr.height), UIStyle.gold), UIStyle.labelSmall);
            if (hr.Contains(Event.current.mousePosition)) tooltipText = c.hint + (!c.accepted && c.hintLocs?.Count > 0 ? "\nPo przyjęciu te miejsca pojawią się na mapie świata." : "");
        }

        // ------------------------------------------------------------------ księga
        void DrawBook()
        {
            var b = game.currentBook;
            if (b == null) { panel = Panel.None; return; }
            var r = PanelRect(Mathf.Min(760, VW - 20), Mathf.Min(680, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 80, 28), b.title, UIStyle.header);
            if (CloseButton(r)) return;
            var tr = new Rect(r.x + 20, r.y + 50, r.width - 40, r.height - 70);
            GUI.Box(tr, "", UIStyle.panelDark);
            float h = UIStyle.wrap.CalcHeight(new GUIContent(b.text), tr.width - 40);
            bookScroll = GUI.BeginScrollView(new Rect(tr.x + 10, tr.y + 10, tr.width - 20, tr.height - 20), bookScroll, new Rect(0, 0, tr.width - 40, h + 20));
            GUI.Label(new Rect(0, 0, tr.width - 40, h + 20), b.text, UIStyle.wrap);
            GUI.EndScrollView();
        }

        // ------------------------------------------------------------------ nauka zaklęć (świątynia / nauczyciel)
        void DrawTrain()
        {
            var npc = game.currentNpc;
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(760, VW - 20), Mathf.Min(560, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 600, 28), "Nauka" + (npc != null ? " – " + npc.name : ""), UIStyle.header);
            if (CloseButton(r)) return;
            var list = game.TeacherAbilities(npc);
            bool priest = npc?.role == "priest";
            bool lessonTaken = priest && game.PriestIncantationToday;
            GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 22), UIStyle.Col("Nauka kosztuje talory zamiast punktów talentu. Masz: " + Game.Money(c.gold), UIStyle.dim), UIStyle.labelSmall);
            float top = r.y + 66;
            if (priest)
            {
                string limit = lessonTaken ? "Dzisiejsza lekcja wykorzystana. Po kolejną inkantację wróć jutro." : "U kapłanów nauczysz się jednej inkantacji dziennie.";
                GUI.Label(new Rect(r.x + 16, top, r.width - 32, 22), UIStyle.Col(limit, lessonTaken ? UIStyle.bad : UIStyle.dim), UIStyle.labelSmall);
                top += 24;
            }
            var cr = new Rect(r.x + 16, top, r.width - 32, r.yMax - top - 16);
            GUI.Box(cr, "", UIStyle.panelDark);
            trainScroll = GUI.BeginScrollView(new Rect(cr.x + 4, cr.y + 4, cr.width - 8, cr.height - 8), trainScroll, new Rect(0, 0, cr.width - 30, Mathf.Max(cr.height - 10, list.Count * 44)));
            for (int i = 0; i < list.Count; i++)
            {
                var ab = db.Ability(list[i]); if (ab == null) continue;
                var row = new Rect(0, i * 44, cr.width - 34, 42);
                int price = Game.IncantationPrice(ab, priest);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 200, 20), ab.name + UIStyle.Col("  (poz. " + ab.reqLevel + ")", UIStyle.dim), UIStyle.label);
                GUI.Label(new Rect(row.x + 44, row.y + 20, row.width - 200, 20), UIStyle.Col(price + " " + db.config.currencyShort, UIStyle.gold), UIStyle.labelSmall);
                GUI.enabled = !lessonTaken && c.gold >= price && c.level >= ab.reqLevel;
                if (GUI.Button(new Rect(row.xMax - 120, row.y + 7, 116, 28), "Naucz się", UIStyle.buttonSmall)) game.LearnFromTeacher(npc, ab.id);
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
            }
            if (list.Count == 0) GUI.Label(new Rect(8, 8, 600, 40), "Nie ma tu nic, czego mógłbyś się nauczyć. (Zaklęć świątynnych uczy się tylko kapłan z Znamieniem tego boga.)", UIStyle.wrap);
            GUI.EndScrollView();
        }

        void DrawLearnFragment()
        {
            const float rowHeight = 44;
            var list = game.FragmentSpells();
            string blocker = game.FragmentBlocker();
            float contentHeight = list.Count * rowHeight;
            float panelHeight = blocker != null || list.Count == 0 ? 180 : 104 + contentHeight;
            var r = PanelRect(Mathf.Min(720, VW - 20), Mathf.Min(panelHeight, VH - 40));
            var source = db.Item(game.fragmentItem);
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 60, 28), source?.name ?? "Nauka zaklęcia", UIStyle.header);
            if (CloseButton(r)) return;
            GUI.Label(new Rect(r.x + 16, r.y + 42, r.width - 32, 40), "Wybierz jedną inkantację. Tekst zużyje się po nauce.", UIStyle.wrapSmall);
            var view = new Rect(r.x + 20, r.y + 88, r.width - 40, r.height - 104);
            if (blocker != null) { GUI.Label(view, UIStyle.Col(blocker, UIStyle.bad), UIStyle.wrap); return; }
            if (list.Count == 0) { GUI.Label(view, "Znasz już wszystkie formuły, które możesz odczytać z tego tekstu.", UIStyle.wrap); return; }
            float width = view.width - 20;
            float y = 0;
            learnFragmentScroll = GUI.BeginScrollView(view, learnFragmentScroll, new Rect(0, 0, width, contentHeight), false, contentHeight > view.height);
            foreach (var id in list)
            {
                var ab = db.Ability(id);
                var row = new Rect(0, y, width, 40);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 44, row.y + 8, row.width - 200, 24), ab.name + " " + UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))), UIStyle.label);
                string fwhy = game.SpellLearnBlocker(ab);   // np. wymagany poziom – zwój zostaje na później
                GUI.enabled = fwhy == null;
                if (GUI.Button(new Rect(row.xMax - 140, row.y + 6, 136, 28), fwhy == null ? "Odczytaj" : "Poziom " + ab.reqLevel, UIStyle.buttonSmall)) { if (game.LearnFromFragment(id)) panel = Panel.None; }
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab) + (fwhy != null ? "\n" + UIStyle.Col(fwhy, UIStyle.bad) : "");
                y += rowHeight;
            }
            GUI.EndScrollView();
        }

        void DrawProphecy()
        {
            var r = PanelRect(560, 204);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 500, 28), "Proroczy Sen", UIStyle.header);
            if (CloseButton(r)) return;
            var vision = game.state.treasureVision;
            if (vision == null)
            {
                GUI.Label(new Rect(r.x + 24, r.y + 55, r.width - 48, 70), "Obraz ze snu zbladł.", UIStyle.wrap);
                return;
            }
            var place = db.Location(vision.location);
            int floor = place?.TowerFloor(vision.depth) ?? 0;
            string depth = floor > 0 ? " – piętro " + floor : vision.depth > 0 ? " – poziom podziemi " + vision.depth : "";
            GUI.Label(new Rect(r.x + 24, r.y + 54, r.width - 48, 76),
                "Śnisz o zamkniętej skrzyni. Rozpoznajesz miejsce: " + game.LocName(vision.location) + depth
                + ". Obszar poszukiwań zaznaczasz na mapie.", UIStyle.wrap);
            if (GUI.Button(new Rect(r.x + 24, r.yMax - 52, 156, 32), "Pokaż na mapie", UIStyle.button))
            {
                mapTab = game.VisionMatches(game.level) ? 0 : 1;
                if (mapTab == 1 && place != null) worldCenter = new Vector2(place.x, place.y);
                locMapStamp = -1f;
                panel = Panel.Map;
            }
        }

        // ------------------------------------------------------------------ zdarzenia w podróży
        void DrawTravelEvent()
        {
            var ev = game.pendingEvent;
            if (ev == null) { panel = Panel.None; return; }
            float w = Mathf.Min(640, VW - 40);
            string body = ev.text + (string.IsNullOrEmpty(ev.effects) ? "" : "\n\n" + UIStyle.Col("Skutki: " + ev.effects + ".", UIStyle.gold));
            float th = UIStyle.wrap.CalcHeight(new GUIContent(body), w - 48);
            float h = 90 + th + ev.options.Count * 40 + 10;
            var r = new Rect((VW - w) / 2, (VH - h) / 2, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 30), ev.title, UIStyle.header);
            GUI.Label(new Rect(r.x + 24, r.y + 50, w - 48, th), body, UIStyle.wrap);
            float y = r.y + 60 + th;
            for (int i = 0; i < ev.options.Count; i++)
            {
                var br = new Rect(r.x + 30, y, w - 60, 34);
                if (br.Contains(Event.current.mousePosition)) { var eff = game.TravelOptionDetails(ev, ev.options[i]); if (eff != null) tooltipText = eff; }
                string choice = game.TravelOptionLabel(ev, ev.options[i]);
                if (GUI.Button(br, (i + 1) + ". " + choice, UIStyle.buttonSmall))
                {
                    game.ResolveTravelEvent(i);
                    if (panel == Panel.TravelEvent && game.pendingEvent == null) panel = Panel.None;
                    AfterPlayerAction();
                    return;
                }
                y += 40;
            }
        }
    }
}
