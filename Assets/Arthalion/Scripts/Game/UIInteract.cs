// Arthalion RPG - okna interakcji: dialogi, handel, alchemia/kuźnia/kuchnia, odpoczynek, ołtarze, tablica ogłoszeń,
// księgi, nauka zaklęć, zdarzenia w podróży.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        Vector2 dialogueScroll, shopScrollA, shopScrollB, craftScroll, craftScroll2, bookScroll, trainScroll, contractScroll;
        readonly List<string> experiment = new List<string>();
        string experimentResult;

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
                UIStyle.Icon(new Rect(pr.x + 4, pr.y + 4 - bob, 96, 96), SpriteLib.Get("actors", NpcSpriteName(d.npc)));
                GUI.Label(new Rect(r.x + tx0, r.y + 10, w - tx0 - 20, 24), UIStyle.Col("<b>" + (d.speaker ?? d.npc.name) + "</b>", UIStyle.gold) + "  " + UIStyle.Col(d.npc.Title ?? "", UIStyle.dim), UIStyle.label);
            }
            else if (!string.IsNullOrEmpty(d.speaker)) GUI.Label(new Rect(r.x + 20, r.y + 10, w - 40, 24), UIStyle.Col("<b>" + d.speaker + "</b>", UIStyle.gold), UIStyle.label);
            float tx = r.x + tx0;
            float tw = r.xMax - tx - 20;
            float tvh = Mathf.Min(th, 300);
            float fullH = UIStyle.wrap.CalcHeight(new GUIContent(text), tw - 20) + 4;
            var textRect = new Rect(tx, r.y + 36, tw, tvh + 4);
            if (shown < text.Length && Event.current.type == EventType.MouseDown && textRect.Contains(Event.current.mousePosition)) { dlgStart = -999f; Event.current.Use(); }
            dialogueScroll = GUI.BeginScrollView(textRect, dialogueScroll, new Rect(0, 0, tw - 20, fullH));
            // pełny tekst liczy układ, a niewidoczna reszta jest przezroczysta – wiersze nie „skaczą” w trakcie pisania
            string visible = shown >= text.Length ? text : text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
            GUI.Label(new Rect(0, 0, tw - 20, fullH), visible, UIStyle.wrap);
            GUI.EndScrollView();
            float y = r.y + 44 + Mathf.Max(tvh, hasNpc ? 84 : 0);
            for (int i = 0; i < d.options.Count; i++)
            {
                string ot = (i + 1) + ". " + game.Substitute(d.options[i].text);
                float bh = Mathf.Max(30, UIStyle.wrapSmall.CalcHeight(new GUIContent(ot), w - 80) + 8);
                var br = new Rect(r.x + 30, y, w - 60, bh);
                if (GUI.Button(br, "", UIStyle.buttonSmall)) { game.ChooseOption(i); AfterPlayerAction(); return; }
                GUI.Label(new Rect(br.x + 10, br.y + 4, br.width - 20, bh - 8), ot, UIStyle.wrapSmall);
                y += bh + 4;
            }
        }

        string NpcSpriteName(NpcActor n)
        {
            string s = n.Sprite;
            if (SpriteLib.Has("actors", s)) return s;
            string r2 = "npc_" + (n.race ?? "human") + "_villager";
            return SpriteLib.Has("actors", r2) ? r2 : "npc_human_villager";
        }

        // ------------------------------------------------------------------ handel
        void DrawShop()
        {
            if (shopId == null || !db.shops.TryGetValue(shopId, out var sd)) { panel = Panel.None; return; }
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(640, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 600, 28), sd.name + (shopNpc != null ? UIStyle.Col("  – " + shopNpc.name, UIStyle.dim) : ""), UIStyle.header);
            if (CloseButton(r)) return;
            GUI.Label(new Rect(r.x + 16, r.y + 40, 900, 22), "Twoje złoto: " + UIStyle.Col(c.gold + " " + db.config.currencyShort, UIStyle.gold) + "    Złoto kupca: " + game.ShopGold(shopId) + "    " + UIStyle.Col("Shift+klik – 5 sztuk", UIStyle.dim), UIStyle.labelSmall);
            float half = (r.width - 48) / 2;
            var stock = game.ShopStock(shopId);
            var lr = new Rect(r.x + 16, r.y + 66, half, r.height - 82);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Label(new Rect(lr.x + 8, lr.y + 4, 200, 22), "Kupno", UIStyle.labelBold);
            shopScrollA = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 28, half - 8, lr.height - 32), shopScrollA, new Rect(0, 0, half - 30, Mathf.Max(lr.height - 40, stock.Count * 40)));
            for (int i = 0; i < stock.Count; i++)
            {
                var s = stock[i]; var d = db.Item(s.id); if (d == null) continue;
                var row = new Rect(0, i * 40, half - 32, 38);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon));
                int price = game.BuyPrice(shopId, s.id);
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 150, 20), UIStyle.Col(d.name, UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 150, 18), UIStyle.Col(price + " " + db.config.currencyShort, c.gold >= price ? UIStyle.gold : UIStyle.bad), UIStyle.labelSmall);
                if (GUI.Button(new Rect(row.xMax - 80, row.y + 6, 76, 26), "Kup", UIStyle.buttonSmall)) { game.Buy(shopId, i, Event.current.shift ? 5 : 1); GUI.EndScrollView(); return; }
                if (row.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, s.q);
            }
            GUI.EndScrollView();
            var rr = new Rect(lr.xMax + 16, r.y + 66, half, r.height - 82);
            GUI.Box(rr, "", UIStyle.panelDark);
            GUI.Label(new Rect(rr.x + 8, rr.y + 4, 200, 22), "Sprzedaż", UIStyle.labelBold);
            shopScrollB = GUI.BeginScrollView(new Rect(rr.x + 4, rr.y + 28, half - 8, rr.height - 32), shopScrollB, new Rect(0, 0, half - 30, Mathf.Max(rr.height - 40, c.inventory.Count * 40)));
            for (int i = 0; i < c.inventory.Count; i++)
            {
                var s = c.inventory[i]; var d = db.Item(s.id); if (d == null) continue;
                var row = new Rect(0, i * 40, half - 32, 38);
                bool buys = game.ShopBuys(shopId, d);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 32, 32), SpriteLib.Get("items", d.icon), buys ? Color.white : new Color(0.5f, 0.5f, 0.5f));
                int price = game.SellPrice(shopId, s);
                GUI.Label(new Rect(row.x + 40, row.y + 2, row.width - 150, 20), UIStyle.Col(d.name, UIStyle.RarityColor(d.rarity)) + (s.count > 1 ? " ×" + s.count : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 40, row.y + 19, row.width - 150, 18), buys ? UIStyle.Col(price + " " + db.config.currencyShort, UIStyle.gold) : UIStyle.Col("nie skupuje", UIStyle.dim), UIStyle.labelSmall);
                GUI.enabled = buys;
                if (GUI.Button(new Rect(row.xMax - 80, row.y + 6, 76, 26), "Sprzedaj", UIStyle.buttonSmall)) { game.Sell(shopId, i, Event.current.shift ? 5 : 1); GUI.enabled = true; GUI.EndScrollView(); return; }
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, s.q);
            }
            GUI.EndScrollView();
        }

        // ------------------------------------------------------------------ rzemiosło
        void DrawCraft()
        {
            var c = game.state.pc;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(660, VH - 40));
            string title = craftStation == "alchemy" ? "Alchemia" : craftStation == "forge" ? "Kuźnia" : "Gotowanie";
            GUI.Label(new Rect(r.x + 16, r.y + 10, 300, 28), title, UIStyle.header);
            if (CloseButton(r)) return;
            string[] st = { "alchemy", "forge", "cooking" }; string[] sn = { "Alchemia", "Kuźnia", "Kuchnia" };
            for (int i = 0; i < 3; i++) if (GUI.Button(new Rect(r.x + 220 + i * 120, r.y + 12, 114, 28), sn[i], craftStation == st[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) { craftStation = st[i]; experiment.Clear(); experimentResult = null; }
            bool near = game.NearStation(craftStation);
            GUI.Label(new Rect(r.x + 600, r.y + 14, r.width - 620, 24), near ? UIStyle.Col("Stanowisko dostępne", UIStyle.good) : UIStyle.Col(craftStation == "alchemy" ? "Potrzebny stół alchemiczny lub zestaw alchemika" : craftStation == "forge" ? "Potrzebne kowadło (kuźnia)" : "Potrzebny ogień lub kociołek", UIStyle.bad), UIStyle.labelSmall);
            bool exp = craftStation == "alchemy";
            float lw = exp ? r.width * 0.58f : r.width - 32;
            var lr = new Rect(r.x + 16, r.y + 50, lw, r.height - 66);
            GUI.Box(lr, "", UIStyle.panelDark);
            var recs = game.KnownRecipes(craftStation);
            float rowH = 54;
            craftScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lw - 8, lr.height - 8), craftScroll, new Rect(0, 0, lw - 30, Mathf.Max(lr.height - 10, recs.Count * rowH)));
            for (int i = 0; i < recs.Count; i++)
            {
                var rc = recs[i];
                var pd = db.Item(rc.product);
                var row = new Rect(0, i * rowH, lw - 32, rowH - 4);
                if (pd != null) UIStyle.Icon(new Rect(row.x + 2, row.y + 6, 36, 36), SpriteLib.Get("items", pd.icon));
                var miss = game.MissingIngredients(rc);
                var parts = new List<string>();
                foreach (var grp in rc.ingredients) parts.Add(string.Join(" / ", grp.ConvertAll(db.ItemName)));
                GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 150, 20), "<b>" + rc.name + "</b>" + (rc.count > 1 ? " ×" + rc.count : "") + (rc.skill > 0 ? UIStyle.Col("  (trudność " + rc.skill + ")", UIStyle.dim) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 44, row.y + 20, row.width - 150, 32), UIStyle.Col(string.Join(" + ", parts), miss.Count == 0 ? UIStyle.good : UIStyle.dim), UIStyle.wrapSmall);
                GUI.enabled = near && miss.Count == 0;
                if (GUI.Button(new Rect(row.xMax - 96, row.y + 10, 92, 30), "Wytwórz", UIStyle.buttonSmall)) { game.Craft(rc.id); AfterPlayerAction(); }
                GUI.enabled = true;
                if (pd != null && new Rect(row.x, row.y, 40, 48).Contains(Event.current.mousePosition)) tooltipText = ItemTip(pd, 0);
            }
            if (recs.Count == 0) GUI.Label(new Rect(8, 8, lw - 40, 60), craftStation == "alchemy" ? "Nie znasz żadnych receptur. Kupuj księgi receptur albo eksperymentuj – połącz składniki po prawej." : "Brak receptur.", UIStyle.wrap);
            GUI.EndScrollView();
            if (!exp) return;
            // eksperymenty
            var er = new Rect(lr.xMax + 12, r.y + 50, r.width - lw - 44, r.height - 66);
            GUI.Box(er, "", UIStyle.panelDark);
            GUI.Label(new Rect(er.x + 8, er.y + 4, er.width - 16, 22), "Eksperyment (2–5 składników)", UIStyle.labelBold);
            string sel = experiment.Count == 0 ? UIStyle.Col("Kliknij składniki poniżej.", UIStyle.dim) : string.Join(" + ", experiment.ConvertAll(db.ItemName));
            GUI.Label(new Rect(er.x + 8, er.y + 28, er.width - 16, 44), sel, UIStyle.wrapSmall);
            GUI.enabled = near && experiment.Count >= 2;
            if (GUI.Button(new Rect(er.x + 8, er.y + 74, er.width / 2 - 12, 30), "Połącz", UIStyle.buttonSmall)) { experimentResult = game.Experiment(new List<string>(experiment)); experiment.Clear(); AfterPlayerAction(); }
            GUI.enabled = true;
            if (GUI.Button(new Rect(er.x + er.width / 2 + 4, er.y + 74, er.width / 2 - 12, 30), "Wyczyść", UIStyle.buttonSmall)) { experiment.Clear(); experimentResult = null; }
            if (experimentResult != null) GUI.Label(new Rect(er.x + 8, er.y + 108, er.width - 16, 50), UIStyle.Col(experimentResult, UIStyle.gold), UIStyle.wrapSmall);
            var ings = new List<ItemStack>();
            foreach (var s in c.inventory) { var d = db.Item(s.id); if (d != null && (d.type == "ingredient" || d.categories.Count > 0) && !ings.Exists(x => x.id == s.id)) ings.Add(s); }
            float ly = er.y + 160;
            craftScroll2 = GUI.BeginScrollView(new Rect(er.x + 4, ly, er.width - 8, er.yMax - ly - 6), craftScroll2, new Rect(0, 0, er.width - 30, Mathf.Max(10, ings.Count * 36)));
            for (int i = 0; i < ings.Count; i++)
            {
                var d = db.Item(ings[i].id);
                var row = new Rect(0, i * 36, er.width - 32, 34);
                int have = game.CountItem(d.id), used = 0; foreach (var x in experiment) if (x == d.id) used++;
                UIStyle.Icon(new Rect(row.x + 2, row.y + 2, 30, 30), SpriteLib.Get("items", d.icon));
                GUI.Label(new Rect(row.x + 36, row.y + 2, row.width - 40, 20), d.name + UIStyle.Col(" ×" + (have - used), UIStyle.dim), UIStyle.labelSmall);
                GUI.Label(new Rect(row.x + 36, row.y + 18, row.width - 40, 16), UIStyle.Col(string.Join(" · ", d.categories), UIStyle.magic), new GUIStyle(UIStyle.labelSmall) { fontSize = 11 });
                if (GUI.Button(row, "", GUIStyle.none) && have - used > 0 && experiment.Count < 5) experiment.Add(d.id);
                if (row.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, 0);
            }
            GUI.EndScrollView();
        }

        // ------------------------------------------------------------------ odpoczynek
        void DrawRest()
        {
            var c = game.state.pc;
            var r = PanelRect(440, 330);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 300, 28), "Odpoczynek", UIStyle.header);
            if (CloseButton(r)) return;
            bool bed = false;
            if (game.level != null) foreach (var o in game.level.objects) if ((o.kind == "bed" || o.kind == "campfire") && P2.Cheb(new P2(o.x, o.y), game.player.Pos) <= 1) bed = true;
            GUI.Label(new Rect(r.x + 16, r.y + 44, 400, 44), "Zmęczenie: " + (int)c.fatigue + "/100 · Sytość: " + (int)c.food + "/100\n" + (bed ? UIStyle.Col("Łóżko/ognisko obok – sen będzie lepszy.", UIStyle.good) : UIStyle.Col("Śpiąc na gołej ziemi, odpoczniesz gorzej.", UIStyle.dim)), UIStyle.labelSmall);
            float y = r.y + 96;
            if (GUI.Button(new Rect(r.x + 20, y, 400, 32), "Czekaj 1 godzinę", UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(60, false); AfterPlayerAction(); } y += 38;
            if (GUI.Button(new Rect(r.x + 20, y, 400, 32), "Czekaj do zmierzchu / świtu", UIStyle.buttonSmall))
            {
                panel = Panel.None;
                int h = Calendar.Hour(game.state.time);
                int target = h >= 6 && h < 20 ? 20 : 6;
                int minutes = ((target - h + 24) % 24) * 60 - game.state.time.minute % 60;
                game.Rest(Mathf.Max(30, minutes), false); AfterPlayerAction();
            }
            y += 38;
            GUI.enabled = c.fatigue > 20;
            if (GUI.Button(new Rect(r.x + 20, y, 400, 32), "Śpij 8 godzin", UIStyle.buttonSmall)) { panel = Panel.None; game.Rest(480, true, bed ? 2 : 1); AfterPlayerAction(); }
            GUI.enabled = true;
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

        // ------------------------------------------------------------------ ołtarze
        void DrawAltar(bool kainer)
        {
            var o = game.pendingAltar;
            if (o == null) { panel = Panel.None; return; }
            var g = db.God(o.data);
            var r = PanelRect(560, kainer ? 280 : 360);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 500, 28), o.name ?? ("Ołtarz " + g?.name), UIStyle.header);
            if (CloseButton(r)) return;
            if (kainer)
            {
                GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 120), "Czarny kamień, kości, zaschnięta krew. Od ołtarza bije chłód, który wysysa ciepło z kości. Kapłani wszystkich żywiołów są zgodni: takie miejsca należy niszczyć.", UIStyle.wrap);
                GUI.enabled = !o.used;
                if (GUI.Button(new Rect(r.x + 20, r.yMax - 60, 250, 38), "Zniszcz ołtarz", UIStyle.button)) { panel = Panel.None; game.DesecrateKainerAltar(o); AfterPlayerAction(); }
                GUI.enabled = true;
                if (GUI.Button(new Rect(r.xMax - 270, r.yMax - 60, 250, 38), "Odejdź", UIStyle.button)) panel = Panel.None;
                return;
            }
            var c = game.state.pc;
            string info = g != null ? g.desc : "";
            GUI.Label(new Rect(r.x + 20, r.y + 46, r.width - 40, 110), info, UIStyle.wrapSmall);
            string rel = string.IsNullOrEmpty(c.god) ? "Nie masz patrona. Możesz obrać go u kapłana." : c.god == o.data ? "To ołtarz twojego patrona. Modlitwa (raz na dzień) daje błogosławieństwo, wiarę i zmniejsza Piętno." : "To nie twój patron, ale ofiara może złagodzić Piętno żywiołu tego boga.";
            GUI.Label(new Rect(r.x + 20, r.y + 160, r.width - 40, 44), UIStyle.Col(rel, UIStyle.gold), UIStyle.wrapSmall);
            float y = r.y + 210;
            if (GUI.Button(new Rect(r.x + 20, y, 250, 34), "Pomódl się", UIStyle.buttonSmall)) { panel = Panel.None; game.PrayAt(o, 0); AfterPlayerAction(); }
            if (GUI.Button(new Rect(r.x + 290, y, 250, 34), "Ofiara 10 " + db.config.currencyShort, UIStyle.buttonSmall)) { panel = Panel.None; game.PrayAt(o, 10); AfterPlayerAction(); }
            y += 40;
            if (GUI.Button(new Rect(r.x + 20, y, 250, 34), "Ofiara 50 " + db.config.currencyShort, UIStyle.buttonSmall)) { panel = Panel.None; game.PrayAt(o, 50); AfterPlayerAction(); }
            if (GUI.Button(new Rect(r.x + 290, y, 250, 34), "Ofiara 150 " + db.config.currencyShort, UIStyle.buttonSmall)) { panel = Panel.None; game.PrayAt(o, 150); AfterPlayerAction(); }
            GUI.Label(new Rect(r.x + 20, r.yMax - 30, r.width - 40, 22), UIStyle.Col("Modlitwa tutaj ustala miejsce powrotu po Ostatniej Podróży.", UIStyle.dim), UIStyle.labelSmall);
        }

        // ------------------------------------------------------------------ tablica ogłoszeń
        void DrawContracts()
        {
            var r = PanelRect(Mathf.Min(860, VW - 20), Mathf.Min(560, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 500, 28), "Tablica ogłoszeń – " + game.LocName(game.state.location), UIStyle.header);
            if (CloseButton(r)) return;
            var list = game.BoardContracts(game.state.location);
            var cr = new Rect(r.x + 16, r.y + 50, r.width - 32, r.height - 66);
            GUI.Box(cr, "", UIStyle.panelDark);
            float rowH = 90;
            contractScroll = GUI.BeginScrollView(new Rect(cr.x + 4, cr.y + 4, cr.width - 8, cr.height - 8), contractScroll, new Rect(0, 0, cr.width - 30, Mathf.Max(cr.height - 10, list.Count * rowH)));
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var row = new Rect(4, i * rowH, cr.width - 40, rowH - 6);
                GUI.Box(row, "", UIStyle.slot);
                GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 180, 22), "<b>" + c.title + "</b>" + (c.accepted ? UIStyle.Col("  (przyjęty)", UIStyle.good) : ""), UIStyle.label);
                GUI.Label(new Rect(row.x + 10, row.y + 26, row.width - 180, 40), c.text, UIStyle.wrapSmall);
                string prog = c.type == "hunt" ? "Postęp: " + c.progress + "/" + c.count : c.type == "gather" ? "Masz: " + game.CountItem(c.target) + "/" + c.count : "Dostarcz do: " + game.LocName(c.destLocation);
                GUI.Label(new Rect(row.x + 10, row.y + 64, row.width - 180, 18), UIStyle.Col(prog + " · nagroda " + c.reward + " " + db.config.currencyShort + " · termin: " + Math.Max(0, c.deadlineDay - game.state.time.day) + " dni", UIStyle.dim), UIStyle.labelSmall);
                if (!c.accepted) { if (GUI.Button(new Rect(row.xMax - 160, row.y + 26, 150, 32), "Przyjmij", UIStyle.buttonSmall)) game.AcceptContract(c); }
                else if (game.CanTurnIn(c)) { if (GUI.Button(new Rect(row.xMax - 160, row.y + 26, 150, 32), "Rozlicz", UIStyle.button)) game.TurnInContract(c); }
            }
            if (list.Count == 0) GUI.Label(new Rect(10, 10, 500, 30), "Brak ogłoszeń. Zajrzyj za kilka dni.", UIStyle.label);
            GUI.EndScrollView();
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
            var list = new List<string>();
            var g = npc != null ? db.God(npc.god) : null;
            if (g != null && c.licences.Contains(g.element)) list.AddRange(g.spells);
            if (npc?.def != null) foreach (var t in npc.def.teaches) if (!list.Contains(t)) list.Add(t);
            list.RemoveAll(x => c.abilities.Contains(x));
            GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 22), UIStyle.Col("Nauka kosztuje złoto zamiast punktów talentu. Złoto: " + c.gold + " " + db.config.currencyShort, UIStyle.dim), UIStyle.labelSmall);
            var cr = new Rect(r.x + 16, r.y + 66, r.width - 32, r.height - 82);
            GUI.Box(cr, "", UIStyle.panelDark);
            trainScroll = GUI.BeginScrollView(new Rect(cr.x + 4, cr.y + 4, cr.width - 8, cr.height - 8), trainScroll, new Rect(0, 0, cr.width - 30, Mathf.Max(cr.height - 10, list.Count * 44)));
            for (int i = 0; i < list.Count; i++)
            {
                var ab = db.Ability(list[i]); if (ab == null) continue;
                var row = new Rect(0, i * 44, cr.width - 34, 42);
                int price = Mathf.Max(50, ab.price);
                UIStyle.Icon(new Rect(row.x + 2, row.y + 3, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 44, row.y + 2, row.width - 200, 20), ab.name + UIStyle.Col("  (poz. " + ab.reqLevel + ")", UIStyle.dim), UIStyle.label);
                GUI.Label(new Rect(row.x + 44, row.y + 20, row.width - 200, 20), UIStyle.Col(price + " " + db.config.currencyShort, UIStyle.gold), UIStyle.labelSmall);
                GUI.enabled = c.gold >= price && c.level >= ab.reqLevel;
                if (GUI.Button(new Rect(row.xMax - 120, row.y + 7, 116, 28), "Naucz się", UIStyle.buttonSmall)) { c.gold -= price; game.LearnAbility(ab.id, true); }
                GUI.enabled = true;
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
            }
            if (list.Count == 0) GUI.Label(new Rect(8, 8, 600, 40), "Nie ma tu nic, czego mógłbyś się nauczyć. (Zaklęć świątynnych uczy się tylko kapłan z Znamieniem tego boga.)", UIStyle.wrap);
            GUI.EndScrollView();
        }

        void DrawLearnFragment()
        {
            var r = PanelRect(Mathf.Min(720, VW - 20), Mathf.Min(560, VH - 40));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 600, 28), "Fragment lanarskiego grimuaru", UIStyle.header);
            if (CloseButton(r)) return;
            var list = game.FragmentSpells();
            GUI.Label(new Rect(r.x + 16, r.y + 42, r.width - 32, 40), UIStyle.Col("Lanarskie formuły są podstawą całej magii. Wybierz inkantację, którą spróbujesz pojąć (fragment ulegnie zniszczeniu).", UIStyle.dim), UIStyle.wrapSmall);
            float y = r.y + 88;
            foreach (var id in list)
            {
                var ab = db.Ability(id);
                var row = new Rect(r.x + 20, y, r.width - 40, 40);
                UIStyle.Icon(new Rect(row.x, row.y + 2, 36, 36), SpriteLib.Get("icons", ab.icon));
                GUI.Label(new Rect(row.x + 44, row.y + 8, row.width - 200, 24), ab.name + " " + UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))), UIStyle.label);
                if (GUI.Button(new Rect(row.xMax - 140, row.y + 6, 136, 28), "Odczytaj", UIStyle.buttonSmall)) { if (game.LearnFromFragment(id)) panel = Panel.None; }
                if (row.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                y += 44;
                if (y > r.yMax - 50) break;
            }
            if (list.Count == 0) GUI.Label(new Rect(r.x + 20, y, r.width - 40, 40), "Nie potrafisz już nic więcej odczytać z tego fragmentu.", UIStyle.wrap);
        }

        void DrawProphecy()
        {
            var r = PanelRect(620, 300);
            GUI.Label(new Rect(r.x + 16, r.y + 10, 500, 28), "Proroczy Sen", UIStyle.header);
            if (CloseButton(r)) return;
            string t = "Śnisz o miejscu, w którym nigdy nie byłeś…";
            if (game.state.quests.TryGetValue("main", out var qs) && !qs.done)
            {
                var st = game.CurrentStage(qs);
                if (st != null) t = "We śnie widzisz drogę przed sobą: " + st.text + (st.marker != null ? "\n\nObraz miejsca jest wyraźny: " + game.LocName(st.marker) + "." : "");
                if (st?.marker != null) game.RunScript("discover:" + st.marker, null);
            }
            GUI.Label(new Rect(r.x + 24, r.y + 56, r.width - 48, r.height - 80), t, UIStyle.wrap);
        }

        // ------------------------------------------------------------------ zdarzenia w podróży
        void DrawTravelEvent()
        {
            var ev = game.pendingEvent;
            if (ev == null) { panel = Panel.None; return; }
            float w = Mathf.Min(640, VW - 40);
            float th = UIStyle.wrap.CalcHeight(new GUIContent(ev.text), w - 48);
            float h = 90 + th + ev.options.Count * 40 + 10;
            var r = new Rect((VW - w) / 2, (VH - h) / 2, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 30), ev.title, UIStyle.header);
            GUI.Label(new Rect(r.x + 24, r.y + 50, w - 48, th), ev.text, UIStyle.wrap);
            float y = r.y + 60 + th;
            for (int i = 0; i < ev.options.Count; i++)
            {
                if (GUI.Button(new Rect(r.x + 30, y, w - 60, 34), (i + 1) + ". " + ev.options[i].text, UIStyle.buttonSmall))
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
