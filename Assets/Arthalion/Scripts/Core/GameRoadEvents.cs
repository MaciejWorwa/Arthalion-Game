using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    internal sealed class RoadEventChoice
    {
        public string trait;
        public string detail;
        public int delay;
        public bool opensShop;
        public Action<bool> resolve;
    }

    public partial class Game
    {
        const string RoadMerchantShop = "travel_merchant";
        const string PortMarketShop = "general";
        const int PortOrderSize = 3;
        static readonly string[] RoadHerbs = { "mlecznik", "zimnica", "szarzyca", "modrzenica" };
        static readonly string[] PortGoods =
        {
            "healing_potion", "greater_healing_potion", "regen_potion", "antidote", "szarzyca_balm",
            "flash_bomb", "frost_salve", "steel_ingot", "silver_ring", "amber_amulet"
        };

        static string SeaPassageKey(RouteDef route) => string.CompareOrdinal(route.a, route.b) < 0
            ? route.a + "|" + route.b : route.b + "|" + route.a;

        public bool KnowsSeaPassage(RouteDef route) => route.type == "sea" && state.knownSeaPassages.Contains(SeaPassageKey(route));

        bool RoadEventAvailable(string id, RouteDef route, string biome, string next)
        {
            switch (id)
            {
                case "sea_fog": return !KnowsSeaPassage(route);
                case "passing_sail":
                    return db.Location(next)?.features.Contains("market") == true && PortGoods.Count(PortMarketBuys) >= 2
                        && (!state.portOrders.TryGetValue(next, out var order)
                            || (state.time.day >= order.heardDay + 7 && (!order.HasRemaining || PortOrderExpired(order))));
                case "herbs": return AvailableRoadHerbs(biome).Any();
                case "merchant": return db.shops.ContainsKey(RoadMerchantShop);
                default: return true;
            }
        }

        IEnumerable<PlantDef> AvailableRoadHerbs(string biome)
        {
            int month = Calendar.Month(state.time);
            return RoadHerbs.Select(id => db.plants.TryGetValue(id, out var plant) ? plant : null)
                .Where(p => p != null && p.yields.Count > 0 && p.biomes.Contains(biome)
                    && (p.seasonMonths.Count == 0 || p.seasonMonths.Contains(month)));
        }

        void CollectRoadHerbs(string biome)
        {
            var herbs = AvailableRoadHerbs(biome).ToList();
            if (herbs.Count == 0) return;
            var plant = rng.Pick(herbs);
            var harvest = plant.yields[0];
            int count = rng.Range(harvest.min, harvest.max);
            AddItem(harvest.item, count, true);
            Msg("Zioła przy drodze · " + plant.name + ". Do plecaka trafia: " + db.ItemName(harvest.item) + " ×" + count + ".", MsgType.Good);
        }

        static void RoadChoice(TravelEventInfo ev, string label, int delay, Action<bool> action = null,
            string trait = null, string detail = null, bool opensShop = false)
        {
            var option = new DialogueOption { text = label };
            ev.options.Add(option);
            ev.roadChoices[option] = new RoadEventChoice
            {
                trait = trait, delay = delay, detail = detail, resolve = action, opensShop = opensShop
            };
        }

        int RoadCheckPercent(string trait) => trait == "survival"
            ? U.Clamp(35 + (int)(stats.Skill("survival") / 2), 5, 95)
            : U.Clamp(5 + 5 * stats.Attr(trait), 5, 95);

        public string TravelOptionDetails(TravelEventInfo ev, DialogueOption option)
        {
            if (ev.roadChoices == null || !ev.roadChoices.TryGetValue(option, out var choice))
            {
                if (option.act == "evade" || (option.act ?? "").Split(';').Any(a => a.TrimStart().StartsWith("check:"))) return null;
                string effects = DescribeEffects(option.act);
                return effects == null ? null : "Skutki: " + effects + ".";
            }
            var contract = state.contracts.Find(c => c.type == "deliver" && c.accepted && !c.done
                && state.time.day + (state.time.minute + choice.delay) / 1440 > c.deadlineDay);
            string warning = contract == null ? null : "Ten postój przekroczy termin dostawy: " + contract.title + ".";
            if (choice.detail == null) return warning;
            return warning == null ? choice.detail : choice.detail + "\n" + warning;
        }

        void ResolveRoadChoice(RoadEventChoice choice)
        {
            if (choice.opensShop)
            {
                OnOpenShop?.Invoke(RoadMerchantShop, null);
                return;
            }
            if (pendingEvent.enc.id == "merchant") state.travelMerchant = null;
            pendingEvent = null;
            bool success = choice.trait == null || rng.Next(100) < RoadCheckPercent(choice.trait);
            if (choice.trait != null) TrainTravelSurvival(success, 50);
            choice.resolve?.Invoke(success);
            OnTravelEvent?.Invoke(null);
        }

        void RoadDelay(int minutes, string message, MsgType type = MsgType.Info)
        {
            AdvanceTimeMinutes(minutes);
            Msg(message, type);
        }

        void ApplyPendingWristInjury()
        {
            if (!state.pendingWristInjury) return;
            state.pendingWristInjury = false;
            AddStatus(player, "wrist_injury", 7200 / Math.Max(1, db.config.secondsPerTurn));
        }

        void QueueArrivalFatigue(float fatigue)
            => state.travelArrivalFatigue = Math.Min(100, state.travelArrivalFatigue + fatigue);

        void ApplyArrivalFatigue()
        {
            float before = state.pc.fatigue;
            state.pc.fatigue = Math.Min(100, before + state.travelArrivalFatigue);
            state.travelArrivalFatigue = 0;
            if (before == state.pc.fatigue) return;
            stats.Recalc();
            Msg("Trudy drogi dają o sobie znać (zmęczenie +" + U.F(state.pc.fatigue - before, 1) + ").", MsgType.Bad);
        }

        List<ItemStack> RoadProvisions(int days)
        {
            var items = new List<ItemStack>();
            float fed = ConsumeProvisions(TravelFoodCounts(), days, (item, count) => items.Add(new ItemStack(item.id, count)));
            return fed >= 1 ? items : null;
        }

        string RoadProvisionNames(List<ItemStack> provisions)
            => string.Join(", ", provisions.Select(s => db.ItemName(s.id) + " ×" + s.count));

        void TakeRoadProvisions(List<ItemStack> provisions)
        {
            foreach (var stack in provisions) RemoveItem(stack.id, stack.count);
        }

        bool PrepareRoadEvent(TravelEventInfo ev, RouteDef route, string mode)
        {
            ev.roadChoices = new Dictionary<DialogueOption, RoadEventChoice>();
            switch (ev.enc.id)
            {
                case "sea_storm":
                    RoadChoice(ev, "Przeczekaj w kajucie (12 h)", 720,
                        _ => RoadDelay(720, "Statek przeczekuje sztorm w zatoce. Wypływacie po dwunastu godzinach."));
                    RoadChoice(ev, "Pomóż zabezpieczyć ładunek", 360, ok =>
                    {
                        if (ok) RoadDelay(360, "Ładunek wytrzymuje napór fal. Kapitan wypływa po sześciu godzinach.", MsgType.Good);
                        else
                        {
                            state.pendingWristInjury = true;
                            RoadDelay(720, "Skrzynia przygniata ci dłoń. Statek rusza po dwunastu godzinach, a nadgarstek wciąż boli.", MsgType.Bad);
                        }
                    }, "sila");
                    break;
                case "mud": PrepareMud(ev, mode); break;
                case "storm":
                    bool wagon = mode == "wagon";
                    RoadChoice(ev, "Przeczekaj pod okapem (6 h)", 360,
                        _ => RoadDelay(360, "Czekasz pod skałą, aż wiatr ucichnie."));
                    RoadChoice(ev, wagon ? "Pomóż woźnicy znaleźć objazd" : "Poszukaj przejścia nad szlakiem", 120, ok =>
                    {
                        if (ok) RoadDelay(120, wagon ? "Znajdujecie przejezdny objazd i wracacie na trakt." : "Omijasz powalone drzewa i wracasz na drogę za nimi.", MsgType.Good);
                        else
                        {
                            QueueArrivalFatigue(20);
                            RoadDelay(360, wagon ? "Objazd jest zablokowany. Wracacie pod skałę i czekacie, aż burza ucichnie."
                                : "Przejście kończy się pod zwalonym pniem. Wracasz na szlak w przemoczonym ubraniu.", MsgType.Bad);
                        }
                    }, "survival");
                    break;
                case "snowstorm": PrepareSnowstorm(ev); break;
                case "abandoned_camp":
                    RoadChoice(ev, "Zabierz dwie racje", 0, _ =>
                    {
                        AddItem("ration", 2, true);
                        Msg("Pakujesz dwie racje spod płachty.", MsgType.Good);
                    });
                    RoadChoice(ev, "Sprawdź, dokąd prowadzą ślady", 60, SearchRoadCamp, "percepcja");
                    RoadChoice(ev, "Zostaw obóz i ruszaj dalej", 0);
                    break;
                case "refugees": PrepareRefugees(ev); break;
                case "sea_fog":
                    RoadChoice(ev, "Poczekaj, aż mgła opadnie (3 h)", 180,
                        _ => RoadDelay(180, "Gdy mgła rzednie, kapitan przeprowadza statek znanym torem."));
                    RoadChoice(ev, "Wypatruj znaków na brzegu", 0, ok =>
                    {
                        if (ok)
                        {
                            string passage = SeaPassageKey(route);
                            if (!state.knownSeaPassages.Contains(passage)) state.knownSeaPassages.Add(passage);
                            Msg("Dostrzegasz znak na skale. Kapitan prowadzi statek przez zatokę i zaznacza przejście na twojej mapie.", MsgType.Good);
                            Journal("Znane przejście przez zatokę: " + LocName(route.a) + " – " + LocName(route.b) + ". Rejs krótszy o 2 h.");
                        }
                        else RoadDelay(360, "Z pokładu nie widać oznaczeń toru. Kapitan każe rzucić kotwicę. Mgła ustępuje po sześciu godzinach.", MsgType.Bad);
                    }, "percepcja");
                    break;
                case "passing_sail":
                    string port = Other(route, state.worldNode);
                    ev.text = ev.text.Replace("{port}", LocName(port));
                    RoadChoice(ev, "Zapytaj o handel w porcie (15 min)", 15, ok => ResolvePortTip(port, ok), "oglada");
                    RoadChoice(ev, "Odmachaj załodze i płyń dalej", 0);
                    break;
                case "merchant":
                    if (state.travelMerchant == null) StartRoadMerchant(ev);
                    ev.title = state.travelMerchant.profile;
                    ev.text = state.travelMerchant.text;
                    RoadChoice(ev, "Pohandluj", 0, opensShop: true);
                    RoadChoice(ev, "Ruszaj dalej", 0);
                    break;
                default:
                    ev.roadChoices = null;
                    return false;
            }
            return true;
        }

        void PrepareMud(TravelEventInfo ev, string mode)
        {
            if (mode == "horse" || mode == "mammoth")
            {
                ev.text = "Wierzchowiec zatrzymuje się przed rozmiękłym odcinkiem. Wzdłuż skraju drogi widać wąski pas twardego gruntu.";
                RoadChoice(ev, "Zejdź i poprowadź wierzchowca (3 h)", 180,
                    _ => RoadDelay(180, "Powoli przeprowadzasz wierzchowca skrajem drogi."));
                if (CountItem("horse_feed") > 0)
                    RoadChoice(ev, "Zwab wierzchowca obrokiem (1 obrok, 1 h)", 60, _ =>
                    {
                        if (RemoveItem("horse_feed", 1)) RoadDelay(60, "Wierzchowiec idzie za obrokiem i przechodzi po twardszym gruncie.");
                    });
                return;
            }
            if (mode == "wagon")
            {
                ev.text = "Koło grzęźnie po oś. Woźnica zeskakuje i szuka czegoś, co można podłożyć pod obręcz.";
                RoadChoice(ev, "Poczekaj na pomoc (4 h)", 240, _ => RoadDelay(240, "Przejezdni pomagają wyciągnąć wóz."));
                RoadChoice(ev, "Pomóż wyciągnąć wóz", 60, ok =>
                {
                    if (ok) RoadDelay(60, "Podkładacie gałęzie i wypychacie koło.", MsgType.Good);
                    else RoadDelay(360, "Koło zapada się głębiej. Woźnica sprowadza drugi zaprzęg.", MsgType.Bad);
                }, "sila");
                return;
            }
            RoadChoice(ev, "Obejdź rozlewisko (3 h)", 180, _ => RoadDelay(180, "Obchodzisz rozlewisko po twardym gruncie."));
            RoadChoice(ev, "Poszukaj suchego przejścia", 60, ok =>
            {
                if (ok) RoadDelay(60, "Suche kępy prowadzą na drugą stronę.", MsgType.Good);
                else
                {
                    QueueArrivalFatigue(12);
                    RoadDelay(180, "Grunt ustępuje pod nogami. Wyciągasz się z błota i wracasz na dłuższą drogę.", MsgType.Bad);
                }
            }, "survival");
        }

        void PrepareSnowstorm(TravelEventInfo ev)
        {
            if (state.pc.equip.TryGetValue("cloak", out var cloak) && cloak?.id == "fur_cloak")
                RoadChoice(ev, "Ruszaj dalej w ciepłym płaszczu (2 h)", 120,
                    _ => RoadDelay(120, "Płaszcz osłania cię od wiatru. Przechodzisz przez zasypany odcinek."));
            else if (player.Has("coldproof"))
                RoadChoice(ev, "Ruszaj dalej pod ochroną przed mrozem (2 h)", 120, _ =>
                {
                    RemoveStatus(player, "coldproof");
                    RoadDelay(120, "Ochrona wystarcza na przejście przez zamieć. Jej działanie mija.");
                });

            var food = RoadProvisions(1);
            if (food != null)
                RoadChoice(ev, "Przeczekaj w schronieniu (6 h, 1 dzień prowiantu)", 360, _ =>
                {
                    TakeRoadProvisions(food);
                    RoadDelay(360, "Jesz w osłoniętym miejscu i wracasz na drogę, gdy śnieg słabnie.");
                }, detail: "Zużyjesz: " + RoadProvisionNames(food) + ".");
            else
                RoadChoice(ev, "Przeczekaj bez prowiantu (6 h, +20 zmęczenia u celu)", 360, _ =>
                {
                    QueueArrivalFatigue(20);
                    RoadDelay(360, "Przeczekujesz zamieć w schronieniu. Po kilku godzinach zimno odbiera ci siły.", MsgType.Bad);
                });
        }

        void PrepareRefugees(TravelEventInfo ev)
        {
            var food = RoadProvisions(2);
            if (food != null)
            {
                ev.effects = "jeśli pomożesz, oddasz: " + RoadProvisionNames(food);
                RoadChoice(ev, "Podziel się prowiantem (2 dni zapasów)", 0, _ =>
                {
                    TakeRoadProvisions(food);
                    RunScript("flag:road_refugees_helped;rep:galithia:3;faith:2;xp:20", null);
                    Msg("Dziecko chowa jedzenie do worka obiema rękami. Kobieta dziękuje i powtarza nazwę portu.", MsgType.Good);
                }, detail: "Oddasz: " + RoadProvisionNames(food) + ".");
            }
            else ev.text += "\n\nMasz za mało prowiantu, by dać rodzinie zapas na dwa dni.";
            ev.options.AddRange(ev.enc.options.FindAll(o => (o.act ?? "").StartsWith("reply:")));
            RoadChoice(ev, "Ruszaj dalej", 0);
        }

        void SearchRoadCamp(bool success)
        {
            if (!success)
            {
                RoadDelay(120, "Ślady nikną na kamieniach. Po dwóch godzinach bezowocnych poszukiwań wracasz na szlak.", MsgType.Bad);
                return;
            }
            AdvanceTimeMinutes(60);
            AddItem("ration", 1, true);
            TravelPosition(out float x, out float y);
            var site = db.locations.Values.Where(l => l.hidden && l.worldParent == null && !Loc(l.id).discovered
                && (string.IsNullOrEmpty(l.reqFlag) || Var(l.reqFlag) != 0) && Dist(x, y, l.x, l.y) < 90)
                .OrderBy(l => Dist(x, y, l.x, l.y)).FirstOrDefault();
            if (site != null)
            {
                DiscoverLocation(site.id);
                GainXp(15, "odkrycie");
                Msg("Oznaczasz na mapie: " + site.name + ". Zabierasz też jedną rację.", MsgType.Quest);
                return;
            }
            AddItem("healing_potion", 1, true);
            state.pc.gold += 12;
            Msg("W skrytce pod kamieniem znajdujesz miksturę i 12 tal. Zabierasz też jedną rację.", MsgType.Good);
        }

        int RoadClock => state.time.day * 1440 + state.time.minute;
        bool PortOrderExpired(PortOrder order) => order.expiresAt >= 0 && RoadClock >= order.expiresAt;
        bool PortMarketBuys(string item) => db.shops.ContainsKey(PortMarketShop) && ShopBuys(PortMarketShop, db.Item(item));

        void ResolvePortTip(string port, bool success)
        {
            AdvanceTimeMinutes(15);
            var order = new PortOrder { heardDay = state.time.day };
            state.portOrders[port] = order;
            if (!success)
            {
                var pc = state.pc;
                int lost = Math.Min(pc.gold, TravelCashDemand(pc.level, pc.gold));
                pc.gold -= lost;
                Msg(lost > 0 ? "Marynarz bierze " + Money(lost) + " za wieści z portu. Gdy wychodzi na jaw, że zmyślił nazwisko kupca, jego statek jest już daleko."
                    : "Marynarz plącze się w odpowiedziach. Gdy nie dajesz mu pieniędzy, znika pod pokładem.", MsgType.Bad);
                return;
            }

            var goods = PortGoods.Where(PortMarketBuys).ToList();
            string PickGoods()
            {
                var carried = goods.Where(id => CountItem(id) > 0).ToList();
                string item = rng.Pick(carried.Count > 0 ? carried : goods);
                goods.Remove(item);
                return item;
            }

            order.item = PickGoods();
            order.secondItem = PickGoods();
            order.remaining = order.secondRemaining = PortOrderSize;
            string message = "Kupiec na targu w porcie " + LocName(port) + " szuka dwóch towarów: "
                + db.ItemName(order.item) + " i " + db.ItemName(order.secondItem)
                + ". Gdy dobijesz, masz dwie doby. Za trzy sztuki każdego towaru da ci o połowę więcej.";
            Msg(message, MsgType.Quest);
            Journal(message);
        }

        void ArriveAtPort(string port)
        {
            if (!state.portOrders.TryGetValue(port, out var order) || !order.HasRemaining || order.expiresAt >= 0) return;
            order.expiresAt = RoadClock + 48 * 60;
            Msg("Zamówienie portowe w " + LocName(port) + " jest otwarte przez dwie doby. Kupiec szuka: "
                + PortOrderGoodsLabel(order) + ".", MsgType.Quest);
        }

        PortOrder ActivePortOrder(string shopId)
        {
            if (shopId == PortMarketShop && state.location != null
                && state.portOrders.TryGetValue(state.location, out var order)
                && order.HasRemaining && order.expiresAt >= 0 && !PortOrderExpired(order))
                return order;
            return null;
        }

        string PortOrderGoodsLabel(PortOrder order)
        {
            string first = order.remaining > 0 ? db.ItemName(order.item) + " ×" + order.remaining : null;
            string second = order.secondRemaining > 0 ? db.ItemName(order.secondItem) + " ×" + order.secondRemaining : null;
            return first == null ? second : second == null ? first : first + ", " + second;
        }

        public string PortOrderLabel(string shopId)
        {
            var order = ActivePortOrder(shopId);
            return order == null ? null : "Zamówienie portowe · +50% do ceny skupu\nPozostało: " + PortOrderGoodsLabel(order);
        }

        void StartRoadMerchant(TravelEventInfo ev)
        {
            var shop = db.shops[RoadMerchantShop];
            var visit = new TravelMerchantVisit { gold = shop.gold };
            state.travelMerchant = visit;
            void Stock(string item, int min, int max, float chance = 1)
            {
                if (db.Item(item) == null || !rng.Chance(chance)) return;
                int count = rng.Range(min, max);
                var existing = visit.stock.Find(s => s.id == item);
                if (existing == null) visit.stock.Add(new ItemStack(item, count));
                else existing.count += count;
            }

            bool BasicStock(ShopStockEntry entry) => entry.item is "ration" or "bandage" or "water";
            foreach (var entry in shop.stock.Where(BasicStock))
                Stock(entry.item, entry.min, entry.max, entry.chance);
            string biome = ev.biome;
            if (biome is "mountains" or "eagle_mountains" or "tundra")
            {
                visit.profile = "Handlarz futrami";
                ev.text = "Kupiec odchyla ciężką płachtę. „Na północ? Mam futra, obrok i coś do naprawy sprzętu”.";
                Stock("fur_cloak", 1, 1);
                Stock("horse_feed", 3, 6);
                Stock("repair_kit", 1, 1, 0.5f);
                Stock("frost_salve", 1, 1, 0.3f);
            }
            else if (biome == "desert")
            {
                visit.profile = "Kupiec z karawany";
                ev.text = "Pod płachtą stoją bukłaki. „Jeśli jedziesz w głąb pustyni, uzupełnij wodę teraz. Dalej będzie trudniej”.";
                Stock("water", 4, 8);
                Stock("horse_feed", 2, 4);
                Stock("hydration_gel", 1, 2);
                Stock("sun_salve", 1, 1, 0.4f);
            }
            else if (biome.EndsWith("forest", StringComparison.Ordinal))
            {
                visit.profile = "Wędrowny zielarz";
                ev.text = "Spod płachty wystają pęki suszonych liści. „Zbieram po drodze. Pokażę ci, co rośnie w tej okolicy”.";
                int month = Calendar.Month(state.time);
                var herbs = db.plants.Values.Where(p => !p.underground && p.biomes.Contains(biome)
                        && (p.seasonMonths.Count == 0 || p.seasonMonths.Contains(month)))
                    .SelectMany(p => p.yields).Select(y => y.item).Distinct()
                    .Where(id => db.Item(id) is ItemDef item && item.type == "ingredient" && item.value <= 20).ToList();
                for (int i = 0; i < 2 && herbs.Count > 0; i++)
                {
                    string herb = rng.Pick(herbs);
                    herbs.Remove(herb);
                    Stock(herb, 2, 4);
                }
                Stock("antidote", 1, 1);
                Stock("healing_potion", 1, 1, 0.4f);
                if (rng.Chance(0.15f))
                    Stock(rng.Pick(new List<string> { "book_alchemy_field_medicine", "book_alchemy_expedition", "book_alchemy_sedatives" }), 1, 1);
            }
            else
            {
                visit.profile = ev.title;
                foreach (var entry in shop.stock.Where(entry => !BasicStock(entry)))
                    Stock(entry.item, entry.min, entry.max, entry.chance);
            }
            visit.text = ev.text;
        }

        void RestoreRoadMerchant()
        {
            if (state.travelMerchant == null || !Traveling) return;
            var route = CurrentRoute(out _);
            if (route == null || !db.encounters.TryGetValue("merchant", out var merchant)) return;
            pendingEvent = new TravelEventInfo { enc = merchant };
            PrepareRoadEvent(pendingEvent, route, state.travelLegModes.FirstOrDefault());
            OnTravelEvent?.Invoke(pendingEvent);
        }

        public bool VisitingRoadMerchant(string shopId) => shopId == RoadMerchantShop && state.travelMerchant != null;

        public string RoadMerchantName(string shopId) => VisitingRoadMerchant(shopId) ? state.travelMerchant.profile : null;
    }
}
