// Arthalion RPG - handel (sklepy, ceny, reputacja, święta), alchemia (receptury z wiki i eksperymenty), kuźnia i kuchnia.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    [Flags]
    public enum HorseTraits { None = 0, Enduring = 1, Skittish = 2, Steppe = 4, Mountain = 8 }

    public partial class Game
    {
        // ================================================================= sklepy
        public List<ItemStack> ShopStock(string shopId)
        {
            if (VisitingRoadMerchant(shopId)) return state.travelMerchant.stock;
            if (!db.shops.TryGetValue(shopId ?? "", out var sd)) return new List<ItemStack>();
            string loc = state.location ?? "travel";
            var ls = Loc(loc);
            int day = state.time.day;
            if (!ls.shopStock.TryGetValue(shopId, out var stock) || !ls.shopRestockDay.TryGetValue(shopId, out var rd) || day >= rd)
            {
                stock = new List<ItemStack>();
                var r = new Rng(state.seed + Rng.Hash(loc + shopId) + day);
                bool coastal = sd.stock.Exists(e => e.region != ShopStockRegion.Any)
                    && (db.Location(loc)?.biome == "coast" || db.routes.Exists(route => route.type == "sea" && (route.a == loc || route.b == loc)));
                var region = coastal ? ShopStockRegion.Coastal : ShopStockRegion.Inland;
                bool InRegion(ShopStockEntry entry) => entry.region == ShopStockRegion.Any || entry.region == region;
                foreach (var e in sd.stock)
                {
                    if (!InRegion(e) || !db.items.ContainsKey(e.item)) continue;
                    // warunek (np. „questdone:…”) sprawdzany po losowaniu – reszta towaru losuje się tak samo jak bez niego
                    if (r.Chance(e.chance)) { int n = r.Range(e.min, Math.Max(e.min, e.max)); if (LootAllowed(e)) stock.Add(new ItemStack(e.item, n)); }
                }
                // Drimhar: kupiec ma też pancerze na olbrzyma odpowiadające zwykłym z listy (osobne losowanie – reszta towaru bez zmian)
                if (state.pc.race == "drimhar")
                {
                    var rg = new Rng(state.seed + Rng.Hash(loc + shopId + "giant") + day);
                    foreach (var e in sd.stock)
                    {
                        if (!InRegion(e)) continue;
                        string gid = FitForRace(e.item);
                        if (gid == e.item || !db.items.ContainsKey(gid) || stock.Exists(st => st.id == gid)) continue;
                        if (rg.Chance(Math.Max(e.chance, 0.6f))) stock.Add(new ItemStack(gid, 1));
                    }
                }
                ls.shopStock[shopId] = stock;
                ls.shopRestockDay[shopId] = day + Math.Max(1, sd.restockDays);
                ls.shopGold[shopId] = RestockedShopGold(sd);
            }
            if (shopId == "stable" && db.Item(SaddlebagsItem) != null && stock.RemoveAll(s => s.id == "horse") > 0
                && !stock.Exists(s => s.id == SaddlebagsItem)) stock.Add(new ItemStack(SaddlebagsItem));
            return stock;
        }

        /// <summary>Drimhar nie zmieści się w zwykłej zbroi (tułów, nogi, głowa) – zwraca odpowiednik olbrzyma, jeśli jest.</summary>
        public string FitForRace(string itemId)
        {
            var d = db.Item(itemId);
            if (d == null || state.pc.race != "drimhar" || string.IsNullOrEmpty(d.giantFit)) return itemId;
            if (d.tags.Contains("giant") || d.tags.Contains("fits_all")) return itemId;
            return d.giantFit;
        }

        public int ShopGold(string shopId)
        {
            if (VisitingRoadMerchant(shopId)) return state.travelMerchant.gold;
            var ls = Loc(state.location ?? "travel");
            return ls.shopGold.TryGetValue(shopId, out var g) ? g : (db.shops.TryGetValue(shopId, out var sd) ? RestockedShopGold(sd) : 0);
        }

        void SetShopGold(string shopId, int gold)
        {
            if (VisitingRoadMerchant(shopId)) state.travelMerchant.gold = gold;
            else Loc(state.location ?? "travel").shopGold[shopId] = gold;
        }

        int LocalReputation()
        {
            var ld = db.Location(state.location);
            return ld?.kingdom != null ? U.GetOr(state.reputation, ld.kingdom) : 0;
        }

        float RepFactor() => RepPriceFactor(LocalReputation());

        int RestockedShopGold(ShopDef shop)
        {
            if (!string.IsNullOrEmpty(shop.currency)) return shop.gold;
            int rep = LocalReputation();
            return shop.gold + (rep >= 40 ? shop.gold / 5 : rep >= 20 ? shop.gold / 10 : 0);
        }

        /// <summary>Mnożnik cen u kupców królestwa wg reputacji w nim (progi: 40, 20, −5, −20).</summary>
        public static float RepPriceFactor(int rep)
        {
            if (rep >= 40) return 0.85f;
            if (rep >= 20) return 0.92f;
            if (rep <= -20) return 1.3f;
            if (rep <= -5) return 1.12f;
            return 1f;
        }

        public static string BuyPriceChangeText(float factor)
        {
            double percent = Math.Round((factor - 1f) * 100f, 1);
            if (percent == 0) return "bez zmian";
            string amount = Math.Abs(percent).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            return "o " + amount + (percent < 0 ? "% taniej" : "% drożej");
        }

        public int BuyPrice(string shopId, string itemId) => BuyPrice(shopId, itemId, RepFactor());

        int BuyPrice(string shopId, string itemId, float reputationFactor)
        {
            var d = db.Item(itemId);
            if (d == null) return 0;
            if (ShopCurrency(shopId) != null) return CurrencyPrice(db.shops[shopId], itemId);
            float f = stats.PriceFactor() * reputationFactor;
            if (db.shops.TryGetValue(shopId ?? "", out var sd)) f *= sd.priceMod;
            if (state.pc.heresy >= 30) f *= 1.2f;
            var fest = CurrentFestival();
            if (fest != null && (d.type == "food" || d.type == "ingredient")) f *= fest.priceMod;
            if (Calendar.IsWinter(state.time) && d.type == "food") f *= 1.3f;
            if (Calendar.SeasonGodId(state.time) == "pansus" && d.type == "food") f *= 0.8f;
            return Math.Max(1, (int)Math.Round(d.value * f));
        }

        /// <summary>Cena kupna konkretnego egzemplarza z półki (używany, ulepszony, z runami).</summary>
        public int BuyPriceOf(string shopId, ItemStack s) => BuyPriceOf(shopId, s, RepFactor());

        int BuyPriceOf(string shopId, ItemStack s, float reputationFactor)
        {
            int p = BuyPrice(shopId, s.id, reputationFactor);
            var d = db.Item(s.id);
            if (s.Plain || d == null || d.value <= 0 || ShopCurrency(shopId) != null) return p;
            return Math.Max(1, (int)Math.Round(p * Gear.Value(db, s) / (float)d.value));
        }

        /// <summary>PD za wyrób: pełne, dopóki receptura jest wyzwaniem; słabną, gdy umiejętność przerasta jej trudność o 10–40 pkt
        /// (wcześniej gotowanie mięsa za 2 talory dawało PD bez końca).</summary>
        public static int CraftXp(RecipeDef r, float skill) => (int)Math.Round(r.xp * U.Clamp((r.skill + 40 - skill) / 30f, 0f, 1f));

        public int SellPrice(string shopId, ItemStack s) => SellTotal(shopId, s, 1);

        public int SellTotal(string shopId, ItemStack s, int count)
        {
            int unit = BaseSellPrice(shopId, s);
            var order = ActivePortOrder(shopId);
            int requested = Math.Min(count, order?.RemainingFor(s.id) ?? 0);
            return unit * count + (unit * requested + 1) / 2;
        }

        /// <summary>Limit skupu nie zmienia się z reputacją i uwzględnia najniższą możliwą cenę odkupu.</summary>
        int BaseSellPrice(string shopId, ItemStack s)
        {
            int raw = SellPriceRaw(shopId, s);
            if (raw <= 1) return raw;
            int neutralCap = (int)Math.Floor(BuyPriceOf(shopId, s, 1f) * 0.75f);
            int cheapestBuy = BuyPriceOf(shopId, s, RepPriceFactor(40));
            return Math.Max(1, Math.Min(raw, Math.Min(neutralCap, cheapestBuy - 1)));
        }

        int SellPriceRaw(string shopId, ItemStack s)
        {
            var d = db.Item(s.id);
            if (d == null) return 0;
            float f = 0.4f;
            if (db.shops.TryGetValue(shopId ?? "", out var sd)) f = sd.buyMod;
            f /= stats.PriceFactor();
            f *= 1 + s.q * 0.15f;
            return Math.Max(d.value > 0 ? 1 : 0, (int)Math.Floor(Gear.Value(db, s) * f));
        }

        public bool ShopBuys(string shopId, ItemDef d)
        {
            if (d == null || d.type == "quest") return false;
            if (shopId == "stable" && d.id == SaddlebagsItem) return true;
            if (d.tags.Contains("alchemy_trade")) return shopId == "herbalist" || shopId == "alchemist" || shopId == "alchemist_guild";   // np. suszone czerwce
            if (!db.shops.TryGetValue(shopId ?? "", out var sd)) return true;
            if (!string.IsNullOrEmpty(sd.currency)) return false;   // kupiec za świecidełka niczego nie skupuje
            if (sd.buysTypes.Count == 0) return true;
            return sd.buysTypes.Contains(d.type);
        }

        // ---------------------------------------------------------------- konie: oferta stajni, sprzedaż, imię
        public class HorseOffer
        {
            public string name, coat;
            public HorseTraits traits;
            public int price;
            internal string location;
            internal int week, stall;
        }

        static readonly HorseTraits[] HorseTraitOptions = { HorseTraits.Enduring, HorseTraits.Skittish, HorseTraits.Steppe, HorseTraits.Mountain };
        static readonly string[] HorseCoats = { "gniady", "kary", "siwy", "kasztanowaty", "bułany", "srokaty", "jabłkowity", "izabelowaty" };
        static readonly float[] HorseCoatPrice = { 1f, 1.1f, 1.05f, 1f, 0.95f, 1.15f, 1.2f, 1.25f };
        static readonly string[] HorseNames = { "Wicher", "Tajfun", "Kreska", "Orsza", "Halna", "Smuga", "Siwek", "Kasztan", "Gniady", "Kara", "Iskra", "Płomyk", "Sokół", "Zefir", "Burza", "Kruk" };
        public static string DescribeHorseTraits(HorseTraits traits, bool details = true)
        {
            var names = new List<string>();
            if ((traits & HorseTraits.Enduring) != 0) names.Add(details ? "Wytrzymały · połowa zwykłego zużycia obroku" : "wytrzymały");
            if ((traits & HorseTraits.Skittish) != 0) names.Add(details ? "Płochliwy · −15 pkt proc. szansy ominięcia zasadzki" : "płochliwy");
            if ((traits & HorseTraits.Steppe) != 0) names.Add(details ? "Stepowy · +20% tempa na drogach i szlakach, −10% na przełęczach" : "stepowy");
            if ((traits & HorseTraits.Mountain) != 0) names.Add(details ? "Górski · +20% tempa na przełęczach i bezdrożach, −10% na drogach" : "górski");
            return names.Count == 0 ? "bez cech" : string.Join(details ? "\n" : ", ", names);
        }

        /// <summary>Cena konia przed maścią i reputacją: bez cech 190; wytrzymały ×1,4, stepowy/górski ×1,5 (zalety podnoszą cenę mocniej), płochliwy ×0,7.</summary>
        public static float HorseOfferPrice(HorseTraits traits)
        {
            float price = 190;
            if ((traits & HorseTraits.Enduring) != 0) price *= 1.4f;
            if ((traits & (HorseTraits.Steppe | HorseTraits.Mountain)) != 0) price *= 1.5f;
            if ((traits & HorseTraits.Skittish) != 0) price *= 0.7f;
            return price;
        }

        /// <summary>Konie wystawione na sprzedaż w stajni tej osady (zmieniają się co tydzień).</summary>
        public List<HorseOffer> HorseOffers(string locId)
        {
            var res = new List<HorseOffer>();
            if (locId == "grody_drimharow") return res;
            int week = state.time.day / 7;
            string location = locId ?? "travel";
            var stable = Loc(location);
            var r = new Rng(Rng.Hash(location) + week * 7919L + state.seed);
            for (int i = 0; i < 3; i++)
            {
                int ci = r.Next(HorseCoats.Length);
                string name = HorseNames[r.Next(HorseNames.Length)];
                HorseTraits traits = HorseTraits.None;
                if (r.Chance(0.7))
                {
                    traits = HorseTraitOptions[r.Next(HorseTraitOptions.Length)];
                    if (r.Chance(0.4))
                    {
                        var others = new List<HorseTraits>(HorseTraitOptions);
                        others.Remove(traits);
                        if (traits == HorseTraits.Steppe) others.Remove(HorseTraits.Mountain);
                        if (traits == HorseTraits.Mountain) others.Remove(HorseTraits.Steppe);
                        traits |= others[r.Next(others.Count)];
                    }
                }
                if (stable.horseSalesWeek == week && (stable.horseSalesMask & (1 << i)) != 0) continue;
                float price = HorseOfferPrice(traits) * HorseCoatPrice[ci] * stats.PriceFactor();
                res.Add(new HorseOffer { name = name, coat = HorseCoats[ci], traits = traits, price = (int)price, location = location, week = week, stall = i });
            }
            return res;
        }

        public bool BuyHorseOffer(HorseOffer o, bool exchange = false)
        {
            var pc = state.pc;
            if (pc.race == "drimhar") { Msg("Żaden koń nie uniesie olbrzyma.", MsgType.Bad); return false; }
            if (pc.horse != exchange) { Msg("Twój wierzchowiec się zmienił. Wybierz ofertę ponownie.", MsgType.Info); return false; }
            string location = state.location ?? "travel";
            var offer = o != null && o.location == location && o.week == state.time.day / 7
                ? HorseOffers(location).Find(candidate => candidate.stall == o.stall && candidate.price == o.price) : null;
            if (offer == null) { Msg("Oferta jest już nieaktualna.", MsgType.Info); return false; }
            int balance = offer.price - HorseSellPrice();
            if (pc.gold < balance) { Msg("Nie stać cię.", MsgType.Bad); return false; }

            pc.gold -= balance;
            var stable = Loc(location);
            if (stable.horseSalesWeek != offer.week) { stable.horseSalesWeek = offer.week; stable.horseSalesMask = 0; }
            stable.horseSalesMask |= 1 << offer.stall;
            pc.horse = true; pc.horseName = offer.name; pc.horseCoat = offer.coat; pc.horsePrice = offer.price;
            pc.horseTraits = offer.traits; pc.horseFeedUsed = 0;
            Msg((exchange ? "Wymieniasz konia. Twój nowy wierzchowiec to " : "Kupujesz konia: ") + HorseDesc() + ".", MsgType.Good);
            if (!exchange) AddItem("horse_feed", 2, true);
            return true;
        }

        public int HorseSellPrice() => state.pc.horse ? Math.Max(30, (int)((state.pc.horsePrice > 0 ? state.pc.horsePrice : 150) * 0.55f / Math.Max(0.5f, stats.PriceFactor()))) : 0;

        public void SellHorse()
        {
            var pc = state.pc;
            if (!pc.horse) return;
            int p = HorseSellPrice();
            pc.gold += p;
            Msg("Sprzedajesz konia " + pc.horseName + " za " + Money(p) + ". Stajenny poklepuje go po szyi.", MsgType.Info);
            pc.horse = false; pc.horseName = ""; pc.horseCoat = ""; pc.horsePrice = 0;
            pc.horseTraits = HorseTraits.None; pc.horseFeedUsed = 0;
        }

        public void RenameHorse(string name)
        {
            name = (name ?? "").Trim();
            if (!state.pc.horse || name.Length == 0) return;
            if (name.Length > 20) name = name.Substring(0, 20);
            state.pc.horseName = name;
            Msg("Twój koń wabi się teraz " + name + ".", MsgType.Info);
        }

        public string HorseDesc() => state.pc.horse ? state.pc.horseName + (string.IsNullOrEmpty(state.pc.horseCoat) ? "" : " (" + state.pc.horseCoat + ")") : null;

        static readonly string[] MammothNames = { "Urga", "Brum", "Morna", "Ornak", "Dorna", "Burda", "Rugan", "Horga", "Numa", "Kudra" };

        public bool OwnsMammoth => state.pc.mammoth && state.pc.race == "drimhar";
        public string MammothOfferBlock()
        {
            if (state.location != "grody_drimharow" && state.location != "durvan") return "Mamuty kupisz w Grodach Drimharów lub w królewskiej stajni Durvanu.";
            if (state.pc.race != "drimhar") return "Mamuty wierzchowe są dostępne wyłącznie dla Drimharów.";
            if (state.location == "grody_drimharow" && !CheckCond("questdone:sq_skadra")) return "Stajenny sprzeda ci mamuta, gdy ukończysz zadanie „Burza Północy” u Skadry.";
            if (OwnsMammoth) return "Masz już mamuta. Jego imię i wycenę znajdziesz w zakładce Mój mamut.";
            return null;
        }

        public int MammothPrice() => (int)Math.Round((state.location == "durvan" ? 1200 : 700) * stats.PriceFactor());

        public bool BuyMammoth()
        {
            string blocked = MammothOfferBlock();
            if (blocked != null) { Msg(blocked, MsgType.Info); return false; }
            int price = MammothPrice();
            var pc = state.pc;
            if (pc.gold < price) { Msg("Nie stać cię na mamuta.", MsgType.Bad); return false; }
            pc.gold -= price;
            pc.mammoth = true;
            pc.mammothName = rng.Pick(MammothNames);
            pc.mammothPrice = price;
            pc.mammothFeedUsed = 0;
            Msg("Kupujesz mamuta wierzchowego za " + Money(price) + ".", MsgType.Good);
            return true;
        }

        public int MammothSellPrice() => OwnsMammoth ? Math.Max(30, (int)(state.pc.mammothPrice * 0.55f / Math.Max(0.5f, stats.PriceFactor()))) : 0;

        public void SellMammoth()
        {
            if (!OwnsMammoth || (state.location != "durvan" && state.location != "grody_drimharow")) return;
            int price = MammothSellPrice();
            var pc = state.pc;
            pc.gold += price;
            Msg("Sprzedajesz mamuta za " + Money(price) + ".", MsgType.Info);
            pc.mammoth = false;
            pc.mammothName = "";
            pc.mammothPrice = 0;
            pc.mammothFeedUsed = 0;
        }

        public void RenameMammoth(string name)
        {
            name = (name ?? "").Trim();
            if (!OwnsMammoth || name.Length == 0) return;
            state.pc.mammothName = name.Length <= 20 ? name : name.Substring(0, 20);
        }

        public bool Buy(string shopId, int stockIndex, int count = 1)
        {
            var stock = ShopStock(shopId);
            if (stockIndex < 0 || stockIndex >= stock.Count) return false;
            var s = stock[stockIndex];
            count = Math.Min(count, s.count);
            if (count <= 0) return false;
            var d = db.Item(s.id);
            if (d == null || d.type != "mount")
            {
                var probe = s.Clone(); probe.count = count;
                int fit = FitCount(probe);
                if (fit <= 0) { Msg("Więcej nie uniesiesz (limit " + CarryLimit.ToString("0") + " kg).", MsgType.Bad); return false; }
                if (fit < count) { Msg("Uniesiesz tylko " + fit + " szt.", MsgType.Info); count = fit; }
            }
            int price = BuyPriceOf(shopId, s) * count;
            string currency = ShopCurrency(shopId);
            if (ShopFunds(shopId) < price) { Msg(currency == null ? "Nie stać cię." : "Masz za mało: " + db.ItemName(currency) + " (potrzeba " + PriceText(shopId, price) + ").", MsgType.Bad); return false; }
            if (d != null && d.type == "mount") { if (state.pc.race == "drimhar") { Msg("Żaden koń nie uniesie olbrzyma.", MsgType.Bad); return false; } if (state.pc.horse) { Msg("Masz już wierzchowca.", MsgType.Info); return false; } }
            if (currency == null)
            {
                state.pc.gold -= price;
                SetShopGold(shopId, ShopGold(shopId) + price);
            }
            else RemoveItem(currency, price);
            s.count -= count;
            if (s.count <= 0) stock.RemoveAt(stockIndex);
            if (d != null && d.type == "mount")
            {
                state.pc.horse = true;
                state.pc.horseName = rng.Pick(HorseNames); state.pc.horseCoat = rng.Pick(HorseCoats); state.pc.horsePrice = price;
                Msg("Kupujesz konia – " + state.pc.horseName + ". Podróże konno są szybsze, ale koń potrzebuje obroku zimą i na pustyni.", MsgType.Good);
            }
            else { var bought = s.Clone(); bought.count = count; AddStack(bought, false); }
            TrainTradeForGoods(s.id, count, currency == null ? price : price * Math.Max(1, db.Item(currency)?.value ?? 1), buying: true);
            Msg("Kupujesz: " + db.ItemName(s.id) + (count > 1 ? " ×" + count : "") + " za " + PriceText(shopId, price) + ".", MsgType.Info);
            return true;
        }

        /// <summary>Nauka Handlu z transakcji: liczy się jej wartość – drobiazgi (poniżej 2 + Handel/4 tal.) nie uczą wcale,
        /// a im większa kwota, tym więcej (trudność wg wartości).</summary>
        void TrainTrade(int price)
        {
            if (price < 2 + U.GetOr(state.pc.skills, "trade") / 4f) return;
            TrainSkill("trade", 0.7f, TradeDifficulty(price));
        }

        // Liczy się tylko obrót wykraczający poza dotychczasowe saldo sztuk danego towaru.
        // Wspólna historia dla wszystkich kupców zapobiega trenowaniu przez przenoszenie stosu między sklepami.
        void TrainTradeForGoods(string itemId, int count, int price, bool buying)
        {
            var history = state.pc.tradePractice ??= new Dictionary<string, TradePractice>();
            if (!history.TryGetValue(itemId, out var practice))
                history[itemId] = practice = new TradePractice();
            practice.balance += buying ? count : -count;
            long newUnits = buying ? practice.balance - practice.highest : practice.lowest - practice.balance;
            practice.highest = Math.Max(practice.highest, practice.balance);
            practice.lowest = Math.Min(practice.lowest, practice.balance);
            if (newUnits > 0) TrainTrade((int)((long)price * newUnits / count));
        }

        public bool Sell(string shopId, int invIndex, int count = 1, int? acceptedPartialPayment = null)
        {
            if (shopId == null || !db.shops.ContainsKey(shopId) || invIndex < 0 || invIndex >= state.pc.inventory.Count) return false;
            var s = state.pc.inventory[invIndex];
            var d = db.Item(s.id);
            if (!ShopBuys(shopId, d)) { Msg("Kupiec nie jest tym zainteresowany.", MsgType.Info); return false; }
            count = Math.Min(count, s.count);
            if (count <= 0) return false;
            var stock = ShopStock(shopId);
            int total = SellTotal(shopId, s, count);
            int sg = ShopGold(shopId);
            int price = Math.Min(total, sg);
            if (price < total && (price <= 0 || acceptedPartialPayment != price))
            {
                Msg(price > 0 ? "Kupiec nie ma pełnej kwoty. Może zapłacić " + Money(price) + "." : "Kupiec nie ma pieniędzy na zakup.", MsgType.Bad);
                return false;
            }
            SetShopGold(shopId, sg - price);
            var order = ActivePortOrder(shopId);
            if (order != null && order.RemainingFor(s.id) > 0)
            {
                order.Fulfill(s.id, count);
                if (!order.HasRemaining) Msg("Zamówienie portowe zrealizowane.", MsgType.Quest);
            }
            state.pc.gold += price;
            s.count -= count;
            if (s.count <= 0) state.pc.inventory.RemoveAt(invIndex);
            bool merged = false;
            foreach (var st in stock) if (st.Stacks(s)) { var part = s.Clone(); part.count = count; st.Absorb(part); merged = true; break; }
            if (!merged) { var sold = s.Clone(); sold.count = count; stock.Add(sold); }
            TrainTradeForGoods(s.id, count, price, buying: false);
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
                if (P2.Cheb(o.Pos(), player.Pos) > 2 || PowdermasterGuards(o)) continue;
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
                if ((r.station ?? "alchemy") == station && KnowsRecipe(r)) res.Add(r);
            res.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            return res;
        }

        /// <summary>Receptury kuźni, których postać jeszcze nie zna, a już wie, gdzie je poznać (kowal jej powiedział) – od najłatwiejszej.</summary>
        public List<RecipeDef> UnknownRecipes(string station)
        {
            var res = new List<RecipeDef>();
            if (station != "forge") return res;   // alchemię odkrywa się eksperymentami
            foreach (var r in db.recipes.Values)
                if ((r.station ?? "alchemy") == station && !KnowsRecipe(r) && !string.IsNullOrEmpty(r.learn) && !string.IsNullOrEmpty(r.learnCond) && CheckCond(r.learnCond)) res.Add(r);
            res.Sort((a, b) => a.skill != b.skill ? a.skill.CompareTo(b.skill) : string.Compare(a.name, b.name, StringComparison.Ordinal));
            return res;
        }

        internal bool KnowsRecipe(RecipeDef r) => state.pc.recipes.Contains(r.id) || ((r.station ?? "alchemy") != "alchemy" && r.known);

        bool LearnRecipe(string id)
        {
            if (state.pc.recipes.Contains(id)) return false;
            state.pc.recipes.Add(id);
            if (db.recipes.TryGetValue(id, out var recipe))
            {
                switch (recipe.station ?? "alchemy")
                {
                    case "alchemy": CheckAchievement(AlchemyAchievement); break;
                    case "forge": CheckAchievement(ForgeAchievement); break;
                }
            }
            return true;
        }

        /// <summary>Umiejętność decydująca o wyrobie na danym stanowisku.</summary>
        public float CraftSkill(string station) => station == "alchemy" ? stats.Skill("alchemy") : station == "forge" ? stats.Skill("smithing") : stats.Skill("survival");
        /// <summary>Wartość porównywana z trudnością receptury.</summary>
        public float CraftPower(string station)
        {
            float skill = CraftSkill(station);
            if (station == "forge") return skill + (stats.Attr("sila") - 5);
            return skill;
        }

        public float BrewSuccessChance(RecipeDef r)
        {
            float skill = CraftSkill("alchemy");
            if (skill < r.skill) return 0;
            float chance = 0.5f + (skill - r.skill) * 0.015f + (stats.Attr("percepcja") - 5) * 0.03f + stats.Mod("alchemy_luck");
            return U.Clamp(chance, 0f, MaxRollChance);
        }

        public const int CraftQualityOne = 45, CraftQualityTwo = 70;
        static int CraftQuality(float skill) => skill >= CraftQualityTwo ? 2 : skill >= CraftQualityOne ? 1 : 0;

        /// <summary>Jakość wyrobu, który wyjdzie teraz z tej receptury (★ = 1, ★★ = 2…): kuźnia – broń i pancerze od Kowalstwa,
        /// alchemia – od Alchemii i +1 za dodatek z listy „optional” w plecaku (zużywa się pierwszy dostępny); kuchnia i surowce – zwykłe.
        /// Ta sama reguła co w CraftRecipe – okno Rzemiosło pokazuje z nią podgląd wyrobu.</summary>
        public int ExpectedCraftQuality(RecipeDef r)
        {
            if (r == null) return 0;
            string st = r.station ?? "alchemy";
            if (st == "alchemy") return CraftQuality(CraftSkill("alchemy")) + (CraftOptional(r) != null ? 1 : 0);
            if (st != "forge") return 0;
            var pd = db.Item(r.product);
            return pd != null && (pd.weapon != null || pd.armor != null) ? CraftQuality(stats.Skill("smithing")) : 0;
        }

        /// <summary>Dodatek alchemiczny, który zużyje warzenie (pierwszy z listy „optional”, który masz) – albo null.</summary>
        public string CraftOptional(RecipeDef r) => r?.optional.Find(o => CountItem(o) > 0);

        /// <summary>Ile minut gry trwa praca nad recepturą (norma z danych; w kuźni skraca ją talent „Sprawne ręce”).
        /// Domyślnie: kuchnia 30 min, alchemia 40 min, kuźnia 2 h.</summary>
        public int CraftMinutes(RecipeDef r)
        {
            if (r == null) return 0;
            string st = r.station ?? "alchemy";
            int baseMin = r.minutes > 0 ? r.minutes : st == "cooking" ? 30 : st == "forge" ? 120 : 40;
            return st == "forge" ? WorkMinutes(baseMin) : Math.Max(10, baseMin);
        }
        public const int ExperimentMinutes = 30;

        /// <summary>Wróg w zasięgu wzroku – nie da się spokojnie pracować (warzyć, gotować, kuć).</summary>
        public bool CraftInterrupted(out string why)
        {
            why = null;
            if (level != null && state.mode == "local" && InCombatVisibleEnemy()) why = "Nie teraz – w pobliżu jest wróg.";
            return why != null;
        }

        public List<string> MissingIngredients(RecipeDef r) => SelectIngredients(r, null);

        List<string> SelectIngredients(RecipeDef r, List<string> ingredients)
        {
            var miss = new List<string>();
            var reserved = new Dictionary<string, int>();
            foreach (var grp in r.ingredients)
            {
                string found = null;
                foreach (var alt in grp)
                {
                    if (CountItem(alt) - U.GetOr(reserved, alt) <= 0) continue;
                    if (found == null || db.Item(alt).value < db.Item(found).value) found = alt;
                }
                if (found == null) { miss.Add(string.Join(" / ", grp.ConvertAll(x => db.ItemName(x)))); continue; }
                U.Add(reserved, found, 1);
                ingredients?.Add(found);
            }
            int vials = VialsNeeded(r);
            if (vials > 0 && CountItem(EmptyVial) - U.GetOr(reserved, EmptyVial) < vials) miss.Add(db.ItemName(EmptyVial) + (vials > 1 ? " ×" + vials : ""));
            return miss;
        }

        public bool Craft(string recipeId)
        {
            if (!db.recipes.TryGetValue(recipeId, out var r)) return false;
            string error = CraftRecipe(r);
            if (error == null) return true;
            Msg(error, MsgType.Bad);
            return false;
        }

        string CraftRecipe(RecipeDef r, List<string> ingredients = null)
        {
            string station = r.station ?? "alchemy";
            if (!NearStation(station)) return station == "alchemy" ? "Potrzebujesz stołu alchemicznego lub zestawu alchemika." : station == "forge" ? "Potrzebujesz kowadła i paleniska." : "Potrzebujesz ognia.";
            if (!KnowsRecipe(r)) return "Nie znasz tej receptury.";
            if (CraftPower(station) < r.skill)
                return station == "alchemy" ? "Wymagana Alchemia " + r.skill + "." : station == "cooking" ? "Wymagane Przetrwanie " + r.skill + "." : "Ta receptura przekracza twoje umiejętności (trudność " + r.skill + ").";
            if (ingredients == null)
            {
                ingredients = new List<string>();
                var miss = SelectIngredients(r, ingredients);
                if (miss.Count > 0) return "Brakuje: " + string.Join(", ", miss);
            }
            else if (CountItem(EmptyVial) - ingredients.FindAll(id => id == EmptyVial).Count < VialsNeeded(r))
                return "Brakuje pustych fiolek na gotowy wyrób.";
            if (CraftInterrupted(out var busy)) return busy;
            float skill = CraftSkill(station);
            float successChance = station == "alchemy" ? BrewSuccessChance(r) : 1f;
            // praca trwa (norma czasu receptury); przerwana przez wroga – składniki zostają nietknięte
            int minutes = CraftMinutes(r);
            if (WorkFor(minutes) < 0.999f) return "Praca przerwana – składniki zostają nietknięte.";
            ConsumeCraftIngredients(ingredients);
            int q = 0;
            if (station == "alchemy")
            {
                q = CraftQuality(skill);
                string opt = CraftOptional(r);
                if (opt != null) { RemoveItem(opt, 1); q++; }
                if (rng.Chance(1f - successChance))
                {
                    TrainSkill("alchemy", 0.5f, r.skill + 15);
                    return "Mikstura mętnieje i syczy – coś poszło nie tak. Składniki zmarnowane.";
                }
            }
            if (station == "forge")
            {
                // jakość wyrobów kowalskich zależy od samego Kowalstwa (broń i zbroje; surowce zawsze zwykłe)
                q = ExpectedCraftQuality(r);
                if (q > 0) Msg(q == 2 ? "Mistrzowska robota! Wyrób wychodzi spod młota bez skazy." : "Dobra robota – wyrób jest lepszej jakości.", MsgType.Good);
            }
            int vials = VialsNeeded(r);
            if (vials > 0) { RemoveItem(EmptyVial, vials); Msg("Zlewasz gotowy wyrób do " + (vials == 1 ? "pustej fiolki" : vials + " pustych fiolek") + ".", MsgType.Info); }
            AddItem(r.product, r.count, true, q);
            // przyrost zależy od trudności receptury względem umiejętności – proste wyroby przestają uczyć
            string craftSkill = station == "alchemy" ? "alchemy" : station == "cooking" ? "survival" : "smithing";
            TrainSkill(craftSkill, station == "alchemy" ? 0.75f : station == "forge" ? 1.0f : 0.3f, r.skill + 15);
            int cxp = CraftXp(r, stats.Skill(craftSkill));
            if (cxp > 0) GainXp(cxp);
            Msg("Praca zajęła " + DurEnd(minutes), MsgType.Info);
            return null;
        }

        void ConsumeCraftIngredients(List<string> ingredients)
        {
            foreach (var id in ingredients) RemoveItem(id, 1);
            ReturnIngredientVials(ingredients);
        }

        /// <summary>Eksperyment alchemiczny: łączenie dowolnych składników. Jeśli pasują do nieznanej receptury – odkrycie.</summary>
        public string Experiment(List<string> ingredientIds)
        {
            if (!NearStation("alchemy")) return "Potrzebujesz stołu alchemicznego lub zestawu alchemika.";
            if (ingredientIds.Count < 2) return "Połącz co najmniej dwa składniki.";
            var have = new Dictionary<string, int>();
            foreach (var id in ingredientIds) U.Add(have, id, 1);
            foreach (var kv in have) if (CountItem(kv.Key) < kv.Value) return "Nie masz wystarczająco: " + db.ItemName(kv.Key);
            RecipeDef match = null;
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
                if (state.pc.recipes.Contains(r.id)) return CraftRecipe(r, ingredientIds) ?? "Udało się: " + r.name + ".";
                if (match == null) match = r;
            }

            if (CountItem(EmptyVial) <= 0) return "Potrzebujesz pustej fiolki – udaną mieszaninę trzeba w coś zlać.";
            if (CraftInterrupted(out var busy)) return busy;
            if (WorkFor(ExperimentMinutes) < 0.999f) return "Eksperyment przerwany – składniki zostają nietknięte.";
            ConsumeCraftIngredients(ingredientIds);
            if (match != null)
            {
                if (match.forbidden && rng.Chance(0.5)) { Msg("Pod twoimi palcami zarodniki zaczynają się poruszać... To zakazana sztuka.", MsgType.Bad); state.pc.heresy = Math.Min(100, state.pc.heresy + 10); }
                LearnRecipe(match.id);
                GainXp(25, "odkrycie receptury");
                int q = CraftQuality(CraftSkill("alchemy"));
                int needed = VialsNeeded(match), vials = Math.Min(needed, CountItem(EmptyVial));
                if (vials > 0) RemoveItem(EmptyVial, vials);
                AddItem(match.product, needed > 0 ? vials : match.count, true, q);
                TrainSkill("alchemy", 2f, match.skill + 30);
                return "Odkrywasz nową recepturę: " + match.name + "!";
            }
            // porażka – wskazówka wg kategorii (fiolka zostaje pusta, a składniki w fiolkach oddają swoje)
            TrainSkill("alchemy", 0.3f, 25);   // nieudane próby uczą tylko na początku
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
