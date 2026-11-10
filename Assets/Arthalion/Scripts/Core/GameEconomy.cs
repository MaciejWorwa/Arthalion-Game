// Arthalion RPG - handel (sklepy, ceny, reputacja, święta), alchemia (receptury z wiki i eksperymenty), kuźnia i kuchnia.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        // ================================================================= sklepy
        public List<ItemStack> ShopStock(string shopId)
        {
            if (!db.shops.TryGetValue(shopId ?? "", out var sd)) return new List<ItemStack>();
            string loc = state.location ?? "travel";
            var ls = Loc(loc);
            int day = state.time.day;
            if (!ls.shopStock.TryGetValue(shopId, out var stock) || !ls.shopRestockDay.TryGetValue(shopId, out var rd) || day >= rd)
            {
                stock = new List<ItemStack>();
                var r = new Rng(state.seed + Rng.Hash(loc + shopId) + day);
                foreach (var e in sd.stock)
                {
                    if (!db.items.ContainsKey(e.item)) continue;
                    if (r.Chance(e.chance)) stock.Add(new ItemStack(e.item, r.Range(e.min, Math.Max(e.min, e.max))));
                }
                ls.shopStock[shopId] = stock;
                ls.shopRestockDay[shopId] = day + Math.Max(1, sd.restockDays);
                ls.shopGold[shopId] = sd.gold;
            }
            return stock;
        }

        public int ShopGold(string shopId)
        {
            var ls = Loc(state.location ?? "travel");
            return ls.shopGold.TryGetValue(shopId, out var g) ? g : (db.shops.TryGetValue(shopId, out var sd) ? sd.gold : 0);
        }

        float RepFactor()
        {
            var ld = db.Location(state.location);
            if (ld == null || ld.kingdom == null) return 1f;
            int rep = U.GetOr(state.reputation, ld.kingdom);
            if (rep >= 40) return 0.85f;
            if (rep >= 20) return 0.92f;
            if (rep <= -20) return 1.3f;
            if (rep <= -5) return 1.12f;
            return 1f;
        }

        public int BuyPrice(string shopId, string itemId)
        {
            var d = db.Item(itemId);
            if (d == null) return 0;
            float f = stats.PriceFactor() * RepFactor();
            if (db.shops.TryGetValue(shopId ?? "", out var sd)) f *= sd.priceMod;
            if (state.pc.heresy >= 30) f *= 1.2f;
            var fest = CurrentFestival();
            if (fest != null && (d.type == "food" || d.type == "ingredient")) f *= fest.priceMod;
            if (Calendar.IsWinter(state.time) && d.type == "food") f *= 1.3f;
            if (Calendar.SeasonGodId(state.time) == "pansus" && d.type == "food") f *= 0.8f;
            return Math.Max(1, (int)Math.Round(d.value * f));
        }

        public int SellPrice(string shopId, ItemStack s)
        {
            var d = db.Item(s.id);
            if (d == null) return 0;
            float f = 0.4f;
            if (db.shops.TryGetValue(shopId ?? "", out var sd)) f = sd.buyMod;
            f /= stats.PriceFactor();
            f *= 1 + s.q * 0.15f;
            return Math.Max(d.value > 0 ? 1 : 0, (int)Math.Floor(d.value * f));
        }

        public bool ShopBuys(string shopId, ItemDef d)
        {
            if (d == null || d.type == "quest") return false;
            if (!db.shops.TryGetValue(shopId ?? "", out var sd)) return true;
            if (sd.buysTypes.Count == 0) return true;
            return sd.buysTypes.Contains(d.type);
        }

        public bool Buy(string shopId, int stockIndex, int count = 1)
        {
            var stock = ShopStock(shopId);
            if (stockIndex < 0 || stockIndex >= stock.Count) return false;
            var s = stock[stockIndex];
            count = Math.Min(count, s.count);
            int price = BuyPrice(shopId, s.id) * count;
            if (state.pc.gold < price) { Msg("Nie stać cię.", MsgType.Bad); return false; }
            var d = db.Item(s.id);
            if (d != null && d.type == "mount") { if (state.pc.race == "drimhar") { Msg("Żaden koń nie uniesie olbrzyma.", MsgType.Bad); return false; } if (state.pc.horse) { Msg("Masz już wierzchowca.", MsgType.Info); return false; } }
            state.pc.gold -= price;
            var ls = Loc(state.location ?? "travel");
            ls.shopGold[shopId] = ShopGold(shopId) + price;
            s.count -= count;
            if (s.count <= 0) stock.RemoveAt(stockIndex);
            if (d != null && d.type == "mount")
            {
                state.pc.horse = true;
                state.pc.horseName = rng.Pick(new[] { "Siwek", "Kasztan", "Wicher", "Bury", "Gniady", "Kara", "Iskra" });
                Msg("Kupujesz konia – " + state.pc.horseName + ". Podróże konno są szybsze, ale koń potrzebuje obroku zimą i na pustyni.", MsgType.Good);
            }
            else AddItem(s.id, count, false, s.q);
            TrainSkill("trade", 0.3f);
            Msg("Kupujesz: " + db.ItemName(s.id) + (count > 1 ? " ×" + count : "") + " za " + price + " " + db.config.currencyShort + ".", MsgType.Info);
            return true;
        }

        public bool Sell(string shopId, int invIndex, int count = 1)
        {
            if (invIndex < 0 || invIndex >= state.pc.inventory.Count) return false;
            var s = state.pc.inventory[invIndex];
            var d = db.Item(s.id);
            if (!ShopBuys(shopId, d)) { Msg("Kupiec nie jest tym zainteresowany.", MsgType.Info); return false; }
            count = Math.Min(count, s.count);
            int price = SellPrice(shopId, s) * count;
            int sg = ShopGold(shopId);
            if (sg < price) { Msg("Kupca nie stać na to (ma " + sg + " " + db.config.currencyShort + ").", MsgType.Bad); return false; }
            var ls = Loc(state.location ?? "travel");
            ls.shopGold[shopId] = sg - price;
            state.pc.gold += price;
            s.count -= count;
            if (s.count <= 0) state.pc.inventory.RemoveAt(invIndex);
            var stock = ShopStock(shopId);
            bool merged = false;
            foreach (var st in stock) if (st.id == s.id && st.q == s.q) { st.count += count; merged = true; break; }
            if (!merged) stock.Add(new ItemStack(s.id, count, s.q));
            TrainSkill("trade", 0.3f);
            Msg("Sprzedajesz: " + (d?.name ?? s.id) + (count > 1 ? " ×" + count : "") + " za " + price + " " + db.config.currencyShort + ".", MsgType.Info);
            stats.Recalc();
            return true;
        }

        // ================================================================= alchemia i rzemiosło
        public bool NearStation(string station)
        {
            if (station == "alchemy" && CountItem("alchemy_kit") > 0) return true;
            if (station == "cooking" && CountItem("cooking_pot") > 0) return true;
            if (level == null) return station == "cooking" && state.mode == "world";
            foreach (var o in level.objects)
            {
                if (P2.Cheb(o.Pos(), player.Pos) > 2) continue;
                if (o.kind == "station" && o.data == station) return true;
                if (station == "cooking" && (o.kind == "campfire" || (o.kind == "station" && o.data == "forge"))) return true;
            }
            if (station == "cooking")
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { var f = level.map.FId(player.x + dx, player.y + dy); if (f == "hearth" || f == "forge") return true; }
            return false;
        }

        public List<RecipeDef> KnownRecipes(string station)
        {
            var res = new List<RecipeDef>();
            foreach (var r in db.recipes.Values)
                if ((r.station ?? "alchemy") == station && (state.pc.recipes.Contains(r.id) || (station != "alchemy" && r.known))) res.Add(r);
            res.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            return res;
        }

        /// <summary>Zwraca brakujące składniki (pusta lista = można wytworzyć).</summary>
        public List<string> MissingIngredients(RecipeDef r)
        {
            var miss = new List<string>();
            var reserved = new Dictionary<string, int>();
            foreach (var grp in r.ingredients)
            {
                string found = null;
                foreach (var alt in grp) if (CountItem(alt) - U.GetOr(reserved, alt) > 0) { found = alt; break; }
                if (found == null) { miss.Add(string.Join(" / ", grp.ConvertAll(x => db.ItemName(x)))); continue; }
                U.Add(reserved, found, 1);
            }
            return miss;
        }

        public bool Craft(string recipeId)
        {
            if (!db.recipes.TryGetValue(recipeId, out var r)) return false;
            string station = r.station ?? "alchemy";
            if (!NearStation(station)) { Msg(station == "alchemy" ? "Potrzebujesz stołu alchemicznego lub zestawu alchemika." : station == "forge" ? "Potrzebujesz kowadła i paleniska." : "Potrzebujesz ognia.", MsgType.Bad); return false; }
            if (station == "alchemy" && !state.pc.recipes.Contains(recipeId)) { Msg("Nie znasz tej receptury.", MsgType.Bad); return false; }
            var miss = MissingIngredients(r);
            if (miss.Count > 0) { Msg("Brakuje: " + string.Join(", ", miss), MsgType.Bad); return false; }
            float skill = station == "alchemy" ? stats.Skill("alchemy") : station == "forge" ? stats.Skill("melee") * 0.5f + stats.Attr("sila") * 3 : stats.Skill("survival");
            if (skill + stats.Attr("percepcja") * 2 + 10 < r.skill) { Msg("Ta receptura przekracza twoje umiejętności (wymagane ok. " + r.skill + ").", MsgType.Bad); return false; }
            foreach (var grp in r.ingredients) foreach (var alt in grp) if (CountItem(alt) > 0) { RemoveItem(alt, 1); break; }
            int q = 0;
            if (station == "alchemy")
            {
                if (skill >= 35) q++;
                if (skill >= 70) q++;
                foreach (var opt in r.optional) if (CountItem(opt) > 0) { RemoveItem(opt, 1); q++; break; }
                float failChance = Math.Max(0, (r.skill - skill) / 100f) + 0.03f - stats.Mod("alchemy_luck");
                if (rng.Chance(failChance))
                {
                    Msg("Mikstura mętnieje i syczy – coś poszło nie tak. Składniki zmarnowane.", MsgType.Bad);
                    TrainSkill("alchemy", 0.6f);
                    if (level != null) EndPlayerAction(200);
                    return false;
                }
            }
            AddItem(r.product, r.count, true, q);
            TrainSkill(station == "alchemy" ? "alchemy" : station == "cooking" ? "survival" : "melee", station == "alchemy" ? 1.2f : 0.4f);
            GainXp(r.xp);
            if (level != null && state.mode == "local") EndPlayerAction(station == "forge" ? 600 : 300);
            return true;
        }

        /// <summary>Eksperyment alchemiczny: łączenie dowolnych składników. Jeśli pasują do nieznanej receptury – odkrycie.</summary>
        public string Experiment(List<string> ingredientIds)
        {
            if (!NearStation("alchemy")) return "Potrzebujesz stołu alchemicznego lub zestawu alchemika.";
            if (ingredientIds.Count < 2) return "Połącz co najmniej dwa składniki.";
            var have = new Dictionary<string, int>();
            foreach (var id in ingredientIds) U.Add(have, id, 1);
            foreach (var kv in have) if (CountItem(kv.Key) < kv.Value) return "Nie masz wystarczająco: " + db.ItemName(kv.Key);
            foreach (var r in db.recipes.Values)
            {
                if ((r.station ?? "alchemy") != "alchemy") continue;
                if (r.ingredients.Count != ingredientIds.Count) continue;
                // dopasowanie: każda grupa musi dostać jeden unikalny składnik
                var pool = new List<string>(ingredientIds);
                bool ok = true;
                foreach (var grp in r.ingredients)
                {
                    int idx = -1;
                    for (int i = 0; i < pool.Count; i++) if (grp.Contains(pool[i])) { idx = i; break; }
                    if (idx < 0) { ok = false; break; }
                    pool.RemoveAt(idx);
                }
                if (!ok) continue;
                if (r.forbidden && rng.Chance(0.5)) { Msg("Pod twoimi palcami zarodniki zaczynają się poruszać... To zakazana sztuka.", MsgType.Bad); state.pc.heresy = Math.Min(100, state.pc.heresy + 10); }
                bool newR = !state.pc.recipes.Contains(r.id);
                if (newR) { state.pc.recipes.Add(r.id); GainXp(25, "odkrycie receptury"); }
                foreach (var id in ingredientIds) RemoveItem(id, 1);
                int q = stats.Skill("alchemy") >= 35 ? 1 : 0;
                AddItem(r.product, r.count, true, q);
                TrainSkill("alchemy", 2f);
                if (level != null && state.mode == "local") EndPlayerAction(300);
                return newR ? "Odkrywasz nową recepturę: " + r.name + "!" : "Udało się: " + r.name + ".";
            }
            // porażka – wskazówka wg kategorii
            foreach (var id in ingredientIds) RemoveItem(id, 1);
            TrainSkill("alchemy", 0.8f);
            if (level != null && state.mode == "local") EndPlayerAction(200);
            var cats = new Dictionary<string, int>();
            foreach (var id in ingredientIds) { var d = db.Item(id); if (d != null) foreach (var c in d.categories) U.Add(cats, c, 1); }
            string best = null; int bv = 1;
            foreach (var kv in cats) if (kv.Value > bv) { best = kv.Key; bv = kv.Value; }
            return best != null ? "Mieszanina bulgocze bezużytecznie, ale wyraźnie czuć w niej działanie: " + best + ". Może brakuje odpowiedniej bazy?" : "Składniki nie chcą się połączyć. Zmarnowane.";
        }
    }

    static class ObjExt
    {
        public static P2 Pos(this MapObject o) => new P2(o.x, o.y);
    }
}
