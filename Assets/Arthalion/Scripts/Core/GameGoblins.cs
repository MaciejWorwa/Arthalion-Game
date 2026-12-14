// Arthalion RPG - gobliński świecidełek jako waluta: Gnyk Błyskotnik (wędrowny goblin-zbieracz, który sprzedaje tylko za świecidełka
// i niczego nie skupuje, z targowaniem na Ogładę) oraz dar dla Wielkiego Sępa – świecidełka złożone w gnieździe czynią go neutralnym,
// dopóki nie przyłapie gracza na okradaniu gniazda.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public const string GoblinCurrency = "goblin_trinket";

        // ================================================================= Gnyk Błyskotnik
        public const string GoblinTraderId = "goblin_trader";
        public const string GoblinTraderShop = "goblin_trader";
        /// <summary>Miejsca, po których krąży: pogranicze Krwawych Piór i dwie nekropolie, które rozkopuje.</summary>
        public static readonly string[] GoblinTraderLocations = { "brama_wisielcow", "spekane_rowniny", "wzgorza_kurhanow", "dolina_kosci" };
        public const int GoblinTraderWeekDays = 7;
        /// <summary>Szansa, że w danym tygodniu w ogóle jest w drodze (wtedy w jednym, losowym z czterech miejsc – ok. 12,5% na miejsce).</summary>
        public const float GoblinTraderChance = 0.5f;

        public int GoblinTraderWeek => Calendar.AbsDay(state.time) / GoblinTraderWeekDays;

        /// <summary>Gdzie Gnyk handluje w danym tygodniu; null – nie ma go nigdzie (albo zginął).</summary>
        public string GoblinTraderLocation(int week)
        {
            if (state == null || Kills(GoblinTraderId) > 0) return null;
            var r = new Rng(state.seed + Rng.Hash(GoblinTraderId) + week * 7919L);
            if (!r.Chance(GoblinTraderChance)) return null;
            return GoblinTraderLocations[r.Next(GoblinTraderLocations.Length)];
        }

        /// <summary>Przy wejściu do miejsca: Gnyk pojawia się, jeśli to jego tydzień tutaj, a znika, gdy ruszył dalej.</summary>
        void UpdateGoblinTrader(LocationDef ld)
        {
            if (level == null || ld == null || level.depth != 0 || level.isEncounter || level.isDeathRealm
                || Array.IndexOf(GoblinTraderLocations, ld.id) < 0 || db.Monster(GoblinTraderId) == null) return;
            bool here = GoblinTraderLocation(GoblinTraderWeek) == ld.id;
            var present = level.actors.Find(a => a is MonsterActor m && !m.dead && m.def.id == GoblinTraderId) as MonsterActor;
            if (present != null && !here) { level.actors.Remove(present); return; }
            if (present != null || !here) return;
            if (!(GoblinTraderSpot() is P2 spot)) return;
            var t = SpawnMonster(GoblinTraderId, spot.x, spot.y, false);
            if (t == null) return;
            t.home = t.Pos;
            Msg("Gdzieś niedaleko pobrzękują blaszki i skorupy – po okolicy kręci się goblin z tobołem większym od siebie.", MsgType.Lore);
        }

        /// <summary>Wolne, osiągalne pole 5–12 kroków od gracza (nie w wodzie) – handlarz stoi na widoku, ale nie w bramie.</summary>
        P2? GoblinTraderSpot()
        {
            var m = level.map;
            var from = player != null ? player.Pos : level.entries["start"];
            var reach = MapGenerator.ReachableFrom(level, from);
            var cands = new List<P2>();
            for (int y = 2; y < m.h - 2; y++)
                for (int x = 2; x < m.w - 2; x++)
                {
                    int d = P2.Cheb(from, new P2(x, y));
                    if (d < 5 || d > 12 || !reach[m.I(x, y)] || level.Blocked(x, y) || level.ActorAt(x, y) != null || level.ObjectAt(x, y) != null || m.G(x, y).water) continue;
                    cands.Add(new P2(x, y));
                }
            if (cands.Count == 0) return FindFreeSpotNear(from, p => P2.Cheb(p, from) >= 3);
            return cands[rng.Next(cands.Count)];
        }

        // ------------------------------------------------------------------ targowanie (test Ogłady)
        public const string GoblinHaggleVar = "goblin_haggle_week", GoblinHaggleTierVar = "goblin_haggle_tier";
        /// <summary>Wynik targowania: 0 – bez targowania, 1 – wielki sukces, 2 – sukces, 3 – porażka, 4 – obraza.</summary>
        public static readonly float[] GoblinHaggleFactors = { 1f, 0.7f, 0.85f, 1f, 1.25f };
        public static readonly string[] GoblinHaggleNames = { "bez targowania", "wielki sukces", "sukces", "porażka", "obraza" };

        public bool GoblinHaggledNow => state != null && Var(GoblinHaggleVar) == GoblinTraderWeek + 1;
        public int GoblinHaggleTier => GoblinHaggledNow ? Math.Max(0, Math.Min(4, Var(GoblinHaggleTierVar))) : 0;
        public float GoblinHaggleFactor => GoblinHaggleFactors[GoblinHaggleTier];

        /// <summary>Szansa powodzenia targowania (%): 30 + 7 za punkt Ogłady ponad 5 + Handel/4 (+ Gładka mowa), od 5 do 90.</summary>
        public int GoblinHaggleChance()
            => (int)Math.Round(U.Clamp(30f + (stats.Attr("oglada") - 5) * 7f + stats.Skill("trade") * 0.25f + stats.Mod("persuade") * 100f, 5f, 90f));

        /// <summary>Rzut: poniżej 1/3 szansy – wielki sukces (−30%), poniżej szansy – sukces (−15%), w połowie reszty – porażka (bez zmian),
        /// wyżej – obraza (+25%). Jedno targowanie na tydzień; wynik trzyma się do końca tygodnia.</summary>
        public int GoblinHaggle()
        {
            if (GoblinHaggledNow) return GoblinHaggleTier;
            int chance = GoblinHaggleChance(), roll = rng.Next(100);
            int tier = roll < chance / 3 ? 1 : roll < chance ? 2 : roll < chance + (100 - chance) / 2 ? 3 : 4;
            SetVar(GoblinHaggleVar, GoblinTraderWeek + 1);
            SetVar(GoblinHaggleTierVar, tier);
            if (tier <= 2) TrainSkill("trade", 0.8f, 30);
            Msg("Targowanie z Gnykiem (Ogłada, szansa " + chance + "%): " + GoblinHaggleNames[tier] + " – " + GoblinDealText() + ".", tier <= 2 ? MsgType.Good : tier == 3 ? MsgType.Info : MsgType.Bad);
            return tier;
        }

        /// <summary>Wpływ targowania na ceny zakupu do końca tygodnia.</summary>
        public string GoblinDealText()
        {
            float factor = GoblinHaggleFactor;
            return factor == 1f ? "ceny bez zmian" : "kupujesz " + BuyPriceChangeText(factor) + " do końca tygodnia";
        }

        public int GoblinPrice(int basePrice) => Math.Max(1, (int)Math.Round(basePrice * GoblinHaggleFactor));

        public static string TrinketCount(int n) => n + " " + U.Plural(n, "świecidełek", "świecidełki", "świecidełków");

        /// <summary>Zakup spoza tobołu (np. pierścień z ukrytego worka) – za świecidełka, po cenie z targowania.</summary>
        public bool GoblinBuy(string item, int basePrice)
        {
            var d = db.Item(item);
            int price = GoblinPrice(basePrice);
            if (d == null || CountItem(GoblinCurrency) < price) { Msg("Nie masz tylu świecidełek (" + TrinketCount(price) + ").", MsgType.Bad); return false; }
            RemoveItem(GoblinCurrency, price);
            AddItem(item, 1, true);
            TrainTradeForGoods(item, 1, price * Math.Max(1, db.Item(GoblinCurrency)?.value ?? 1), buying: true);
            return true;
        }

        // ------------------------------------------------------------------ sklepy z inną walutą niż talary
        /// <summary>Przedmiot-waluta sklepu; null – talary.</summary>
        public string ShopCurrency(string shopId) => db.shops.TryGetValue(shopId ?? "", out var sd) && !string.IsNullOrEmpty(sd.currency) ? sd.currency : null;

        /// <summary>Ile masz waluty tego sklepu (talary albo np. świecidełka).</summary>
        public int ShopFunds(string shopId) { var c = ShopCurrency(shopId); return c == null ? state.pc.gold : CountItem(c); }

        /// <summary>Cena z walutą: „12 tal.” albo „3 świecidełki”.</summary>
        public string PriceText(string shopId, int amount)
        {
            var c = ShopCurrency(shopId);
            if (c == null) return amount + " " + db.config.currencyShort;
            return c == GoblinCurrency ? TrinketCount(amount) : amount + " × " + db.ItemName(c);
        }

        /// <summary>Cena w walucie sklepu: z cennika (pole price), inaczej wartość/10; u Gnyka z wynikiem targowania.</summary>
        int CurrencyPrice(ShopDef sd, string itemId)
        {
            var e = sd.stock.Find(x => x.item == itemId);
            int basePrice = e != null && e.price > 0 ? e.price : Math.Max(1, (int)Math.Round((db.Item(itemId)?.value ?? 0) / 10f));
            return sd.id == GoblinTraderShop ? GoblinPrice(basePrice) : basePrice;
        }

        // ================================================================= Wielki Sęp: dar ze świecidełek
        public const int VultureOfferingTrinkets = 3;
        public const string VultureOfferingVar = "vulture_offering";

        /// <summary>Opcja daru istnieje tylko dla kogoś, kto wie, że Sęp lubi świecidełka: przeczytał kartkę goblina albo Gnyk (Ogłada 7+) zdradził mu to w rozmowie.</summary>
        public bool VultureTipKnown => state != null && (Var("read_vulture_note") > 0 || Var("vulture_tip") > 0);

        public static bool IsVultureNest(MapObject o) => o != null && o.kind == "corpse" && o.data == "vulture_nest";

        // ================================================================= zadanie „Gniazdo Wielkiego Sępa”
        public const string VultureQuest = "sq_great_vulture";
        /// <summary>Gracz zabrał coś z gniazda (po zabiciu Sępa albo kradzieżą) – to kończy zadanie.</summary>
        public const string VultureLootedVar = "vulture_nest_looted";
        /// <summary>Sęp przyłapał gracza na okradaniu gniazda (inne zakończenie zadania).</summary>
        public const string VultureCaughtVar = "vulture_caught";

        /// <summary>Akcja DSL vulture_quest (kartka goblina, rozmowa z Gnykiem): zadanie rusza tylko, póki gniazda nikt nie okradł.</summary>
        void StartVultureQuest()
        {
            if (Var(VultureLootedVar) > 0 || state.quests.ContainsKey(VultureQuest)) return;
            StartQuest(VultureQuest, true);
        }

        /// <summary>Powód, dla którego gniazda nie da się przeszukać: żywy, nieudobruchany Sęp go broni. null – można.</summary>
        public string VultureNestBlocker() => VultureHere && !VultureCalm ? "Wielki Sęp broni gniazda – nie przeszukasz go, dopóki ptaszysko jest ci wrogie." : null;

        static int StackTotal(List<ItemStack> items) { int n = 0; foreach (var s in items) n += s.count; return n; }

        /// <summary>Przeszukanie gniazda: blokada przy wrogim Sępie, ryzyko przyłapania przy udobruchanym, zabranie łupu kończy zadanie.</summary>
        void SearchVultureNest(MapObject o)
        {
            string why = VultureNestBlocker();
            if (why != null) { Msg(why, MsgType.Info); return; }
            VultureWatchesNest();
            int had = StackTotal(o.items);
            o.items = TakeAllFitting(o.items);
            SaveObjectState(o);
            if (StackTotal(o.items) < had && Var(VultureLootedVar) == 0) { SetVar(VultureLootedVar, 1); OnFlagHook(); }
            EndPlayerAction(100);
        }

        MonsterActor GreatVulture() => level?.actors.Find(a => a is MonsterActor m && !m.dead && m.def.id == "great_vulture") as MonsterActor;
        /// <summary>Wielki Sęp żyje na tym poziomie.</summary>
        public bool VultureHere => GreatVulture() != null;
        /// <summary>Wielki Sęp na tym poziomie przyjął dar i nie atakuje.</summary>
        public bool VultureCalm => VultureAppeased(GreatVulture());

        /// <summary>Sęp przyjął dar i nie atakuje – dopóki nikt go nie zrani ani nie przyłapie na okradaniu gniazda.</summary>
        public bool VultureAppeased(Actor a) => a is MonsterActor m && m.def.id == "great_vulture" && !m.provoked && state != null && Var(VultureOfferingVar) > 0;

        public string VultureOfferingBlocker()
        {
            var v = GreatVulture();
            if (v == null) return "Nie ma komu składać daru – Wielkiego Sępa tu nie ma.";
            if (!VultureTipKnown) return "Nie wiesz, czym zjednać sobie tego ptaka.";
            if (VultureAppeased(v)) return "Sęp już przyjął twój dar. Patrzy, ale nie atakuje.";
            if (v.provoked) return "Sęp nie przyjmie daru od kogoś, kto go zranił albo okradł.";
            int have = CountItem(GoblinCurrency);
            if (have < VultureOfferingTrinkets) return "Potrzebujesz " + TrinketCount(VultureOfferingTrinkets) + " (masz " + have + ").";
            return null;
        }

        /// <summary>Składa świecidełka w gnieździe: Sęp staje się neutralny (gracz stoi przy gnieździe).</summary>
        public bool OfferToVulture(MapObject nest)
        {
            if (!PlayerCanAct || !IsVultureNest(nest) || P2.Cheb(nest.Pos(), player.Pos) > 1) return false;
            string why = VultureOfferingBlocker();
            if (why != null) { Msg(why, MsgType.Info); return false; }
            RemoveItem(GoblinCurrency, VultureOfferingTrinkets);
            var pile = nest.items.Find(s => s.id == GoblinCurrency);
            if (pile != null) pile.count += VultureOfferingTrinkets; else nest.items.Add(new ItemStack(GoblinCurrency, VultureOfferingTrinkets));
            SaveObjectState(nest);
            SetVar(VultureOfferingVar, 1);
            var v = GreatVulture();
            v.aware = false; v.pendingAb = null; v.lastSeen = v.home; v.lostTurns = 0;
            Msg("Kładziesz " + TrinketCount(VultureOfferingTrinkets) + " na brzegu gniazda. Wielki Sęp przekrzywia łeb, długo patrzy żółtym okiem… i odwraca się do swoich skarbów. Nie zaatakuje – dopóki nie sięgniesz do gniazda na jego oczach.", MsgType.Good);
            EndPlayerAction(100);
            return true;
        }

        /// <summary>Najmniejsza szansa (%), że udobruchany Sęp przyłapie cię na okradaniu gniazda – także gdy śpi, jest ogłuszony albo cię nie widzi.</summary>
        public const int VultureMinNoticeChance = 5;

        /// <summary>Szansa (%), że udobruchany Sęp przyłapie cię przy gnieździe: bez skradania – pewne, w skradaniu 90 − 0,7×Skradanie
        /// − 3 za punkt Zręczności ponad 5 (Kamuflaż −15), od 10 do 95. Śpiący, ogłuszony, sparaliżowany, oślepiony albo nie widzący cię
        /// – tylko <see cref="VultureMinNoticeChance"/> (ptak ma czujny sen, a gniazdo to jego skarbiec).</summary>
        public int VultureNoticeChance()
        {
            var v = GreatVulture();
            if (v == null || !VultureAppeased(v)) return 0;
            if (v.Has("sleep") || v.Has("stun") || v.Has("paralyze") || v.Has("blind")) return VultureMinNoticeChance;
            if (!ActorSees(v, player, v.def.sight)) return VultureMinNoticeChance;
            if (!player.Has("stealth")) return 100;
            float c = 90f - stats.Skill("stealth") * 0.7f - (stats.Attr("zrecznosc") - 5) * 3f - (player.Has("camouflaged") ? 15f : 0f);
            return (int)Math.Round(U.Clamp(c, 10f, 95f));
        }

        /// <summary>Przy przeszukaniu gniazda: udobruchany Sęp może przyłapać złodzieja – wtedy dar przepada i Sęp atakuje.</summary>
        void VultureWatchesNest()
        {
            var v = GreatVulture();
            if (v == null || !VultureAppeased(v)) return;
            int chance = VultureNoticeChance();
            if (rng.Next(100) < chance)
            {
                v.provoked = true; v.aware = true; v.lastSeen = player.Pos; v.lostTurns = 0;
                SetVar(VultureOfferingVar, 0);
                SetVar(VultureCaughtVar, 1);
                Msg("Wielki Sęp widzi, jak sięgasz do gniazda! Wściekły skrzek rozdziera powietrze – dar poszedł w niepamięć.", MsgType.Bad);
            }
            else Msg("Sęp niczego nie zauważył – świecidła znikają w twoim plecaku.", MsgType.Good);
        }
    }
}
