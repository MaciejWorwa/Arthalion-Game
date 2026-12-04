// Arthalion RPG - podróże po mapie świata: trakty, ścieżki, bezdroża, rzeki i morza; pieszo, konno, wozem, łodzią, statkiem.
// Prowiant na szlaku, wyżywienie na statku, obrok dla wierzchowców oraz wpływ pory roku na tempo i niebezpieczeństwa.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class TravelLeg
    {
        public string from, to, mode;
        public RouteDef route;
        public float km, days;
        public int cost;
    }

    public class TravelPlan
    {
        public List<TravelLeg> legs = new List<TravelLeg>();
        public float days, km, risk;
        public int pursuitPct;   // największa szansa pościgu na dzień drogi na odcinkach trasy (%)
        public int cost, rations, feed;
        public string error, variant, provisionWarning;
        public List<string> warnings = new List<string>();
        public string Signature()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var leg in legs) sb.Append(leg.to).Append(':').Append(leg.mode).Append(':').Append(leg.route.type).Append('|');
            return sb.ToString();
        }
    }

    public class TravelEventInfo
    {
        public string title, text, effects;
        public List<DialogueOption> options = new List<DialogueOption>();
        public EncounterDef enc;
        public string biome;
        public bool sea;                   // odcinek morski – walka na pokładzie statku
        public bool mounted;
        internal Dictionary<DialogueOption, RoadEventChoice> roadChoices;
    }

    public enum TravelStatus { Continue, Arrived, Event, Stopped }

    public partial class Game
    {
        public TravelEventInfo pendingEvent;
        public string travelPreference = "foot";

        public List<RouteDef> RoutesFrom(string node, bool includeRetired = false)
        {
            var res = new List<RouteDef>();
            foreach (var r in db.routes)
                if ((!r.retired || includeRetired) && (r.a == node || r.b == node)) res.Add(r);
            return res;
        }

        public static string Other(RouteDef r, string node) => r.a == node ? r.b : r.a;

        public float RouteKm(RouteDef r)
        {
            if (r.km > 0) return r.km;
            var a = db.Location(r.a); var b = db.Location(r.b);
            if (a == null || b == null) return 50;
            float px = 0;
            float lx = a.x, ly = a.y;
            var path = r.retired ? r.path : AuthoredRoutePath(r);
            if (path != null)
                foreach (var p in path) { px += Dist(lx, ly, p.x, p.y); lx = p.x; ly = p.y; }
            px += Dist(lx, ly, b.x, b.y);
            float wind = r.type == "road" ? 1.15f : r.type == "trail" ? 1.25f : r.type == "wild" ? 1.35f : r.type == "pass" ? 1.45f : r.type == "river" ? 1.1f : 1.15f;
            return (float)Math.Round(px * db.config.kmPerPixel * wind);
        }
        static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        static List<P2> AuthoredRoutePath(RouteDef route) => route.mapPath?.Count > 0 ? route.mapPath : route.path;

        readonly Dictionary<RouteDef, IReadOnlyList<(float x, float y)>> routeMapPaths =
            new Dictionary<RouteDef, IReadOnlyList<(float x, float y)>>();

        /// <summary>Próbki krzywej od a do b, wspólne dla obu map i znacznika podróży.</summary>
        public IReadOnlyList<(float x, float y)> RouteMapPath(RouteDef route)
        {
            if (routeMapPaths.TryGetValue(route, out var cached)) return cached;
            var a = db.Location(route.a);
            var b = db.Location(route.b);
            if (a == null || b == null) return Array.Empty<(float, float)>();

            var anchors = new List<(float x, float y)> { (a.x, a.y) };
            var authored = AuthoredRoutePath(route);
            if (authored != null && authored.Count > 0)
            {
                foreach (var p in authored) anchors.Add((p.x, p.y));
            }
            else if (route.type != "river")
            {
                float dx = b.x - a.x, dy = b.y - a.y;
                var curveRng = new Rng(Rng.Hash(route.a + "|" + route.b));
                float bend = route.type == "sea" ? 0.07f : route.type == "road" ? 0.12f : 0.16f;
                if (curveRng.Chance(0.5)) bend = -bend;
                AddBend(curveRng.Range(0.23f, 0.37f), bend * curveRng.Range(0.55f, 1f));
                AddBend(curveRng.Range(0.62f, 0.79f), bend * curveRng.Range(-0.8f, 0.65f));

                void AddBend(float along, float across) =>
                    anchors.Add((a.x + dx * along - dy * across, a.y + dy * along + dx * across));
            }
            anchors.Add((b.x, b.y));

            var points = new List<(float x, float y)> { anchors[0] };
            for (int i = 1; i < anchors.Count; i++)
            {
                var start = anchors[i - 1];
                var end = anchors[i];
                float length = Dist(start.x, start.y, end.x, end.y);
                if (length == 0) continue;
                var before = anchors[Math.Max(0, i - 2)];
                var after = anchors[Math.Min(anchors.Count - 1, i + 1)];
                // Wspólny fragment ma tę samą krzywą niezależnie od rozgałęzienia i kierunku trasy.
                if (IsJunction(start)) before = start;
                if (IsJunction(end)) after = end;
                bool forward = start.CompareTo(end) < 0;
                if (!forward)
                {
                    (start, end) = (end, start);
                    (before, after) = (after, before);
                }
                float h1 = length / (3 * Math.Max(1, Dist(before.x, before.y, end.x, end.y)));
                float h2 = length / (3 * Math.Max(1, Dist(start.x, start.y, after.x, after.y)));
                float x1 = start.x + (end.x - before.x) * h1, y1 = start.y + (end.y - before.y) * h1;
                float x2 = end.x - (after.x - start.x) * h2, y2 = end.y - (after.y - start.y) * h2;
                int steps = Math.Max(2, (int)Math.Ceiling(length / 12));
                for (int step = 1; step < steps; step++)
                {
                    float t = (forward ? step : steps - step) / (float)steps, u = 1 - t;
                    float w0 = u * u * u, w1 = 3 * u * u * t, w2 = 3 * u * t * t, w3 = t * t * t;
                    points.Add((w0 * start.x + w1 * x1 + w2 * x2 + w3 * end.x,
                                w0 * start.y + w1 * y1 + w2 * y2 + w3 * end.y));
                }
                points.Add(anchors[i]);
            }
            return routeMapPaths[route] = points;

            bool IsJunction((float x, float y) p) => route.mapJunctions.Exists(q => q.x == p.x && q.y == p.y);
        }

        public static string RouteTypeName(string t)
        {
            switch (t) { case "road": return "trakt"; case "trail": return "ścieżka"; case "wild": return "bezdroża"; case "river": return "rzeka"; case "sea": return "morze"; case "pass": return "przełęcz"; }
            return t;
        }

        bool IsSettlement(string id)
        {
            var l = db.Location(id);
            return l != null && (l.type == "capital" || l.type == "city" || l.type == "town" || l.type == "village" || l.type == "port" || l.type == "fort");
        }
        bool IsPort(string id) { var l = db.Location(id); return l != null && (l.port || l.type == "port" || l.features.Contains("port")); }

        /// <summary>Warianty trasy do wyboru w oknie podróży.</summary>
        public static readonly string[] RouteVariants = { "fast", "safe", "cheap", "land" };
        public static string VariantName(string v) => v == "land" ? "Tylko lądem" : v == "safe" ? "Najbezpieczniejsza" : v == "cheap" ? "Najtańsza" : "Najszybsza";
        public static string VariantShort(string v) => v == "safe" ? "Bezpieczna" : VariantName(v);
        public static string VariantDesc(string v) => v == "land" ? "Podróż bez łodzi i statków. Wzdłuż rzek biegnie brzegiem." :
            v == "safe" ? "Ogranicza ryzyko spotkań (wóz, łódź i statek są spokojniejsze), biorąc pod uwagę także czas podróży." :
            v == "cheap" ? "Szacowany łączny koszt opłat, prowiantu i obroku. Posiadane bilety pokrywają opłatę za rejs. Przy tej samej cenie wybiera szybszą trasę." :
            "Najkrótszy przewidywany czas podróży.";

        /// <summary>Rodzaj drogi z punktu widzenia podróżnego: wzdłuż rzeki pieszo/konno idzie się jak ścieżką.</summary>
        public static string EffType(RouteDef r, string mode) => r.type == "river" && mode != "boat" ? "trail" : r.type;

        /// <summary>Wóz kupiecki to przewóz, nie sposób podróży: planer sam wstawia go na traktach między osadami.</summary>
        bool WagonFits(RouteDef r) => r.type == "road" && IsSettlement(r.a) && IsSettlement(r.b)
            && (string.IsNullOrEmpty(r.reqFlag) || Var(r.reqFlag) != 0);

        /// <summary>Cena dnia wyżywienia z własnego prowiantu (racja) – do porównania wariantu „najtańsza” z przewozami z wyżywieniem w cenie.</summary>
        const float TravelFoodPrice = 3f;

        /// <summary>Wybór środka transportu dla odcinka. null = nieprzejezdny.</summary>
        public string ModeForLeg(RouteDef r, string pref, out string why, bool water = true)
        {
            why = null;
            var pc = state.pc;
            if (!string.IsNullOrEmpty(r.reqFlag) && Var(r.reqFlag) == 0) { why = "Droga jest zamknięta."; return null; }
            if (r.type == "sea")
            {
                if (!water) { why = "Przez morze tylko statkiem."; return null; }
                if (!IsPort(r.a) || !IsPort(r.b)) { why = "Brak portu."; return null; }
                return "ship";
            }
            if (r.type == "river" && water) return "boat";
            if (r.winterClosed && Calendar.IsWinter(state.time)) { why = "Przełęcz zasypana śniegiem (pora Orillana)."; return null; }
            if (pref == "mammoth" && CanRideMammoth(r)) return "mammoth";
            if (pref == "horse")
            {
                if (pc.horse && pc.race != "drimhar") return "horse";
                why = "Do jazdy konnej potrzebujesz konia.";
                return null;
            }
            return "foot";
        }

        public const string SaddlebagsItem = "saddlebags";
        public const int SaddlebagsCapacity = 20;
        public bool HasTravelSaddlebags => (OwnsMammoth || state.pc.horse && state.pc.race != "drimhar") && CountItem(SaddlebagsItem) > 0;
        public const string MammothTravelDescription = "Szybszy od marszu, wolniejszy od konia. Zimą zużywa pół porcji obroku dziennie. W ciepłym klimacie i na pustyni idziesz pieszo.";

        bool TooWarmForMammoth(string locationId)
        {
            var location = db.Location(locationId);
            return location != null && (location.SnowFree || Biome(location.biome).hot);
        }

        bool CanRideMammoth(RouteDef route) => OwnsMammoth && !TooWarmForMammoth(route.a) && !TooWarmForMammoth(route.b);

        float MountFeedPerDay(string mode, string destination)
        {
            bool winter = Calendar.IsWinter(state.time);
            if (mode == "mammoth") return winter ? 0.5f : 0;
            if (mode == "horse" && (winter || db.Location(destination)?.biome == "desert"))
                return (state.pc.horseTraits & HorseTraits.Enduring) != 0 ? 0.5f : 1f;
            return 0;
        }

        float KmPerDay(string mode, RouteDef r, bool standardPace = false, string destination = null)
        {
            if (!db.travelModes.TryGetValue(mode, out var md)) return 25;
            string rt = EffType(r, mode);
            float v = U.GetOr(md.kmPerDay, rt, U.GetOr(md.kmPerDay, "default", 25));
            string season = Calendar.SeasonGodId(state.time);
            if (season == "vinri" && (r.type == "road" || r.type == "trail" || r.type == "wild")) v *= 0.8f;   // roztopy, błoto
            if (season == "vinri" && r.type == "river") v *= 1.2f;
            if (season == "orillan" && (r.type == "pass" || r.type == "wild")) v *= 0.7f;
            if (season == "buaan" && r.type == "sea") v *= 0.85f;
            if (season == "tigarus" && r.type == "pass") v *= 1.1f;
            if (standardPace) return Math.Max(5, v);
            if (mode == "ship" && KnowsSeaPassage(r))
            {
                float km = RouteKm(r);
                v = km / Math.Max(1f / 24, km / v - 2f / 24);
            }
            if (mode == "foot" || mode == "horse" || mode == "mammoth")
                v *= 1 + stats.Skill("survival") / 400f + stats.Mod("travel_speed");
            if (mode == "horse")
            {
                var traits = state.pc.horseTraits;
                if ((traits & HorseTraits.Steppe) != 0) v *= rt == "road" || rt == "trail" ? 1.2f : rt == "pass" ? 0.9f : 1f;
                if ((traits & HorseTraits.Mountain) != 0) v *= rt == "pass" || rt == "wild" ? 1.2f : rt == "road" ? 0.9f : 1f;
            }
            if (MountFeedPerDay(mode, destination) > 0 && CountItem("horse_feed") <= 0) v *= mode == "mammoth" ? 0.8f : 0.6f;
            if (mode == "horse" || mode == "mammoth")
            {
                float capacity = stats.CarryCapacity() + (HasTravelSaddlebags ? SaddlebagsCapacity : 0);
                if (stats.CarryWeight() > capacity) v *= 0.8f;
            }
            if (mode == "foot" && stats.CarryWeight() > stats.CarryCapacity()) v *= 0.6f;
            return Math.Max(5, v);
        }

        float EncMult(string mode) => db.travelModes.TryGetValue(mode, out var md) ? md.encounterMult : 1f;

        int TravelFare(RouteDef route, string mode, float km)
        {
            if (!db.travelModes.TryGetValue(mode, out var transport) || transport.costPerKm <= 0) return 0;
            float fare = route.fare > 0 ? route.fare : km * transport.costPerKm;
            return (int)Math.Ceiling(fare * RepFactor());
        }

        /// <summary>Wybiera środek transportu według ceny, czasu lub ryzyka.</summary>
        string BestLegMode(RouteDef r, string destination, string pref, string variant, bool standardPace, bool hasLandAlternative,
            int passes, out (int cost, float time) weight, out bool usesPass, out string why)
        {
            weight = (int.MaxValue, float.MaxValue);
            usesPass = false;
            bool cheapest = variant == "cheap";
            bool water = variant != "land";
            string landMode = ModeForLeg(r, pref, out why, false);
            string mode = ModeForLeg(r, pref, out var why2, water);
            if (hasLandAlternative)
            {
                landMode = null;
                if (!water) mode = null;
            }
            if (mode == null && landMode == null) { why = why ?? why2; return null; }
            string best = null;
            float km = RouteKm(r);
            string wagon = variant != "land" && WagonFits(r) ? "wagon" : null;
            foreach (var m in new[] { mode, landMode, wagon })
            {
                if (m == null) continue;
                float days = km / KmPerDay(m, r, standardPace, destination: destination);
                int fare = cheapest ? TravelFare(r, m, km) : 0;
                bool usePass = m == "ship" && fare > 0 && passes > 0;
                int cost = usePass ? 0 : fare;
                if (cheapest)
                {
                    float suppliesPerDay = (IncludesRations(m) ? 0 : TravelFoodPrice)
                        + MountFeedPerDay(m, destination) * (db.Item("horse_feed")?.value ?? 0);
                    cost += (int)Math.Ceiling(days * suppliesPerDay);
                }
                if (variant == "safe") days += LegRisk(r, m, km) * 5f + (EffType(r, m) == "wild" ? days * 0.5f : 0f);
                var candidate = (cost, days);
                if (candidate.CompareTo(weight) < 0) { weight = candidate; best = m; usesPass = usePass; }
            }
            return best;
        }

        /// <summary>Planowanie trasy według wybranego wariantu (Dijkstra).</summary>
        public TravelPlan PlanTravel(string dest, string pref, string variant = "fast") =>
            PlanTravelFrom(state.worldNode, dest, pref, variant);

        string WinterDestinationBlock(string dest)
        {
            if (!Calendar.IsWinter(state.time)) return null;
            var arrivals = RoutesFrom(dest);
            if (arrivals.Count == 0 || !arrivals.TrueForAll(r => r.winterClosed && r.type != "sea" && r.type != "river")) return null;
            return db.Text("winter_route_" + dest, "Wszystkie drogi do tego miejsca są zasypane do Czasu Roztopów.");
        }

        TravelPlan PlanTravelFrom(string start, string dest, string pref, string variant, bool standardPace = false)
        {
            var plan = new TravelPlan { variant = variant };
            if (start == dest) { plan.error = "Już tu jesteś."; return plan; }
            int passes = CountItem(ShipPassItem);
            // Przy szukaniu najtańszej trasy liczba pozostałych biletów wpływa na koszt kolejnych odcinków.
            var origin = (node: start, passes: variant == "cheap" ? Math.Min(passes, db.locations.Count) : 0);
            var dist = new Dictionary<(string node, int passes), (int cost, float time)> { [origin] = (0, 0) };
            var prev = new Dictionary<(string node, int passes), ((string node, int passes) from, RouteDef route, string mode)>();
            var open = new List<(string node, int passes)> { origin };
            var done = new HashSet<(string node, int passes)>();
            var goal = origin;
            string arrivalBlock = null;
            while (open.Count > 0)
            {
                var cur = open[0]; var cd = dist[cur];
                foreach (var o in open) if (dist[o].CompareTo(cd) < 0) { cur = o; cd = dist[o]; }
                open.Remove(cur);
                if (done.Contains(cur)) continue;
                done.Add(cur);
                if (cur.node == dest) { goal = cur; break; }
                // przez lokacje ukryte/nieodkryte nie planujemy (poza celem)
                var routes = RoutesFrom(cur.node);
                foreach (var r in routes)
                {
                    string nx = Other(r, cur.node);
                    var nl = db.Location(nx);
                    if (nl == null) continue;
                    if (nx != dest && nl.hidden && !Loc(nx).discovered) continue;
                    // Marsz brzegiem jako część odcinka rzecznego obsługuje też starsze dane bez osobnej ścieżki.
                    bool hasLandAlternative = r.type == "river" && routes.Exists(other => other.type != "river" && other.type != "sea"
                        && Other(other, cur.node) == nx && ModeForLeg(other, pref, out _, false) != null);
                    string mode = BestLegMode(r, nx, pref, variant, standardPace, hasLandAlternative, cur.passes,
                        out var weight, out bool usesPass, out var why);
                    if (mode == null)
                    {
                        if (nx == dest && arrivalBlock == null) arrivalBlock = why;
                        continue;
                    }
                    var next = (node: nx, passes: cur.passes - (usesPass ? 1 : 0));
                    var nd = (cd.cost + weight.cost, cd.time + weight.time);
                    if (!dist.TryGetValue(next, out var od) || nd.CompareTo(od) < 0)
                    {
                        dist[next] = nd;
                        prev[next] = (cur, r, mode);
                        open.Add(next);
                    }
                }
            }
            if (goal == origin)
            {
                plan.error = WinterDestinationBlock(dest) ?? arrivalBlock ?? "Nie znasz drogi do tego miejsca.";
                return plan;
            }
            var nodes = new List<(string node, int passes)>();
            for (var step = goal; step != origin; step = prev[step].from) nodes.Add(step);
            nodes.Reverse();
            string from = start;
            float feedUsed = 0;
            float dayProgress = state.travelFoodAcc;
            foreach (var step in nodes)
            {
                string n = step.node;
                var (_, r, mode) = prev[step];
                float km = RouteKm(r);
                var leg = new TravelLeg { from = from, to = n, route = r, mode = mode, km = km, days = km / KmPerDay(mode, r, standardPace, destination: n) };
                leg.cost = TravelFare(r, mode, km);
                if (mode == "ship" && passes > 0 && leg.cost > 0) { leg.cost = 0; passes--; }
                plan.legs.Add(leg);
                plan.days += leg.days; plan.km += km; plan.cost += leg.cost; plan.risk += LegRisk(r, mode, km);
                plan.pursuitPct = Math.Max(plan.pursuitPct, PursuitDailyPercent(r, mode, from, n));
                int completedDays = AdvanceTravelDays(ref dayProgress, leg.days);
                if (!IncludesRations(mode)) plan.rations += completedDays;
                feedUsed += leg.days * MountFeedPerDay(mode, n);
                if (mode == "ship" && KnowsSeaPassage(r))
                    plan.warnings.Add("Znane przejście przez zatokę · rejs krótszy o 2 h (" + LocName(from) + " – " + LocName(n) + ").");
                if (r.type == "sea" && Calendar.SeasonGodId(state.time) == "buaan") { if (!plan.warnings.Contains("sztorm")) plan.warnings.Add("Pora Buaana – na morzu szaleją sztormy."); }
                if (RouteDanger(r) >= 0.35f && !plan.warnings.Contains("Niebezpieczna droga: " + LocName(n))) plan.warnings.Add("Niebezpieczna droga: " + LocName(r.a) + " – " + LocName(r.b) + ".");
                from = n;
            }
            if (feedUsed > 0) plan.feed = (int)Math.Ceiling((OwnsMammoth ? state.pc.mammothFeedUsed : state.pc.horseFeedUsed) + feedUsed);
            if (plan.feed > CountItem("horse_feed")) plan.warnings.Add("Dokup obroku. Wierzchowiec zwalnia, gdy go zabraknie.");
            if (pref == "mammoth" && OwnsMammoth && plan.legs.Exists(l => l.mode == "foot" && !CanRideMammoth(l.route)))
                plan.warnings.Add("Mamut źle znosi ciepły klimat. Te odcinki pokonasz pieszo.");
            if (plan.rations > 0 && player.Has("hibernation"))
            {
                plan.rations--;
                plan.warnings.Add("Hibernacja zastąpi prowiant na jedną dobę.");
            }
            float prov = ProvisionDays();
            if (plan.rations > prov + 0.01f) plan.provisionWarning = "Prowiantu starczy na ~" + U.F(prov, 1) + " dnia, a w drodze zjesz ~" + plan.rations + ". Dokup jedzenia (racje, chleb, ser, mięso…).";
            if (plan.cost > state.pc.gold) plan.warnings.Add("Nie stać cię na wszystkie przejazdy (" + plan.cost + " " + db.config.currencyShort + ").");
            if (state.travelArrivalFatigue > 0)
                plan.warnings.Add("Zmęczenie po dotarciu +" + U.F(state.travelArrivalFatigue, 1) + ".");
            if (Calendar.IsWinter(state.time) && stats.Resist("ice") < 0.15f
                && plan.legs.Exists(leg => !ProtectedFromTravelWeather(leg.mode) && ColdTravelLeg(leg.route, leg.to)))
                plan.warnings.Add("Mróz na szlaku – bez ciepłego płaszcza stracisz zdrowie.");
            return plan;
        }

        // ---------------------------------------------------------------- prowiant: każde zwykłe jedzenie się liczy
        /// <summary>Tyle sytości trzeba na jeden dzień drogi (racja podróżna = dokładnie dzień).</summary>
        public const int DailyRation = 50;

        /// <summary>Jedzenie zabierane w drogę: racje, chleb, ser, owoce, mięso pieczone i suszone… – bez surowego mięsa i drogich przysmaków.</summary>
        public bool IsTravelFood(ItemDef d) => d != null && d.type == "food" && d.use != null && d.use.food >= 8 && d.id != "raw_meat"
            && (d.tags.Contains("soup") || d.value <= Math.Max(3f, d.use.food * 0.6f));

        /// <summary>Na ile dni drogi wystarczy jedzenie w plecaku.</summary>
        public float ProvisionDays()
        {
            float pts = 0;
            foreach (var s in state.pc.inventory) { var d = db.Item(s.id); if (IsTravelFood(d)) pts += d.use.food * s.count; }
            return pts / DailyRation;
        }

        Dictionary<ItemDef, int> TravelFoodCounts()
        {
            var food = new Dictionary<ItemDef, int>();
            foreach (var stack in state.pc.inventory)
            {
                var item = db.Item(stack.id);
                if (IsTravelFood(item)) food[item] = food.TryGetValue(item, out int count) ? count + stack.count : stack.count;
            }
            return food;
        }

        /// <summary>Zjada w drodze jedzenie warte podany ułamek dnia; zwraca, jaką część potrzeby udało się zaspokoić (0–1).</summary>
        public float EatProvisions(float dayFraction, bool announce = true)
        {
            var names = new List<string>();
            float fed = ConsumeProvisions(TravelFoodCounts(), dayFraction, (item, count) =>
            {
                RemoveItem(item.id, count);
                if (announce) names.Add(item.name.ToLowerInvariant() + (count > 1 ? " ×" + count : ""));
            });
            if (names.Count > 0) Msg("Jesz w drodze: " + string.Join(", ", names) + ".", MsgType.Info);
            return fed;
        }

        static int TravelFoodPriority(ItemDef item)
        {
            if (item.id == "ration") return 0;
            if (item.use.statuses.Exists(effect => effect.status == "warmth")) return 3;
            return item.use.energy > 0 ? 2 : 1;
        }

        static float ConsumeProvisions(Dictionary<ItemDef, int> food, float dayFraction, Action<ItemDef, int> consume = null)
        {
            float need = DailyRation * dayFraction, eaten = 0;
            var items = new List<ItemDef>(food.Keys);
            items.Sort((a, b) =>
            {
                int order = TravelFoodPriority(a).CompareTo(TravelFoodPriority(b));
                return order != 0 ? order : (a.value / (float)a.use.food).CompareTo(b.value / (float)b.use.food);
            });
            foreach (var item in items)
            {
                if (eaten >= need - 0.01f) break;
                int count = Math.Min(food[item], (int)Math.Ceiling((need - 0.01f - eaten) / item.use.food));
                if (count <= 0) continue;
                food[item] -= count;
                eaten += item.use.food * count;
                consume?.Invoke(item, count);
            }
            return need <= 0 ? 1f : Math.Min(1f, eaten / need);
        }

        const float TravelRestFloor = 25f;

        void MigrateTravelWeatherFatigue()
        {
            if (state.travelWeatherFatigue <= 0) return;
            if (Traveling)
            {
                float remaining = U.Clamp(state.travelWeatherFatigue, 0, Math.Max(0, state.pc.fatigue - TravelRestFloor));
                state.pc.fatigue -= remaining;
                QueueArrivalFatigue(remaining);
            }
            state.travelWeatherFatigue = 0;
        }

        bool IncludesRations(string mode) => db.travelModes.TryGetValue(mode, out var md) && md.rationsIncluded;
        bool ProtectedFromTravelWeather(string mode) => db.travelModes.TryGetValue(mode, out var md) && md.protectsFromWeather;
        bool ColdTravelLeg(RouteDef route, string destination) =>
            route.type == "pass" || db.Location(destination)?.biome is "mountains" or "tundra" or "snow";
        static int AdvanceTravelDays(ref float dayProgress, float elapsed)
        {
            dayProgress += elapsed;
            int completed = (int)dayProgress;
            dayProgress -= completed;
            return completed;
        }
        static float FoodAfterTravelMeal(float food, float fed) => fed >= 0.99f ? Math.Max(food, 70) : Math.Max(0, food - 45 * (1 - fed));
        static float FoodAfterCamp(float food, float fed) => fed >= 0.99f ? Math.Max(food, 70) : Math.Max(0, food - 25);

        /// <summary>Sytość i wypoczęcie u celu, przy obecnym prowiancie i bez spotkań na szlaku.</summary>
        public (float foodAfter, float restedAfter, bool starvationDamage) ForecastTravelNeeds(TravelPlan plan)
        {
            float food = state.pc.food, rested = 100 - state.pc.fatigue, day = state.travelFoodAcc;
            bool hibernating = player.Has("hibernation");
            bool starvationDamage = false;
            var provisions = TravelFoodCounts();
            foreach (var leg in plan.legs)
            {
                float kmLeft = leg.km;
                bool included = IncludesRations(leg.mode);
                do
                {
                    float kmPerDay = KmPerDay(leg.mode, leg.route, destination: leg.to);
                    float km = Math.Min(kmLeft, kmPerDay);
                    kmLeft -= km;
                    if (AdvanceTravelDays(ref day, km / kmPerDay) == 0) continue;
                    food = FoodAfterTravelMeal(food, included || hibernating ? 1 : ConsumeProvisions(provisions, 1));
                    if (!included) hibernating = false;
                    starvationDamage |= food <= 0;
                    rested = 100 - TravelRestFloor;
                } while (kmLeft > 0.01f);
            }
            return (food, Math.Max(0, rested - state.travelArrivalFatigue), starvationDamage);
        }

        public float ForecastCampSatiety() => FoodAfterCamp(state.pc.food, ConsumeProvisions(TravelFoodCounts(), 0.5f));

        // ---------------------------------------------------------------- wykonanie podróży
        public bool StartTravel(TravelPlan plan)
        {
            if (gameOver || player?.dead == true || plan == null || plan.error != null || plan.legs.Count == 0) return false;
            if (plan.legs[0].from != state.worldNode || db.Location(state.location)?.worldParent != null) return false;
            string dest = plan.legs[plan.legs.Count - 1].to;
            var destination = db.Location(dest);
            if (destination == null || (destination.hidden && !Loc(dest).discovered)) return false;
            if (stats.CarryWeight() > CarryLimit) { Msg("Z takim ciężarem nie wyruszysz w drogę (" + stats.CarryWeight().ToString("0") + " / " + CarryLimit.ToString("0") + " kg) – zostaw część rzeczy.", MsgType.Bad); return false; }
            edgeReturn = null;
            state.travelPath.Clear();
            state.travelLegModes.Clear();
            state.travelLegTypes.Clear();
            foreach (var leg in plan.legs)
            {
                state.travelPath.Add(leg.to);
                state.travelLegModes.Add(leg.mode);
                state.travelLegTypes.Add(leg.route.type);
            }
            state.travelDest = dest;
            state.travelMode = travelPreference;
            state.travelKmLeft = -1;
            Msg("Wyruszasz w drogę do " + LocName(state.travelDest) + " (" + U.F(plan.days, 1) + " dni).", MsgType.System);
            return true;
        }

        public bool Traveling => state != null && state.travelPath.Count > 0;

        /// <summary>Można zakończyć podróż na najbliższym przystanku (zostają jeszcze co najmniej dwa odcinki).</summary>
        public bool CanStopAtNextStop => Traveling && state.travelPath.Count >= 2;

        /// <summary>Skraca trasę do najbliższego przystanku: podróż dojeżdża tam i się kończy – bez cofania i utraty postępu.</summary>
        public bool StopAtNextStop()
        {
            if (!CanStopAtNextStop) return false;
            string stop = state.travelPath[0];
            state.travelPath.RemoveRange(1, state.travelPath.Count - 1);
            if (state.travelLegModes.Count > 1) state.travelLegModes.RemoveRange(1, state.travelLegModes.Count - 1);
            if (state.travelLegTypes.Count > 1) state.travelLegTypes.RemoveRange(1, state.travelLegTypes.Count - 1);
            state.travelDest = stop;
            Msg("Zatrzymasz się w: " + LocName(stop) + ".", MsgType.Info);
            return true;
        }

        public void CancelTravel()
        {
            ApplyArrivalFatigue();
            ClearTravelRoute();
            Msg("Przerywasz podróż.", MsgType.Info);
        }

        void ClearTravelRoute()
        {
            state.travelPath.Clear();
            state.travelLegModes.Clear();
            state.travelLegTypes.Clear();
            state.travelDest = null;
            state.travelMode = null;
            state.travelKmLeft = -1;
            state.travelCalmDays = 0;
            state.travelArrivalFatigue = 0;
            state.travelMerchant = null;
            state.pendingTravelRoute = null;
            if (pendingEvent != null)
            {
                pendingEvent = null;
                OnTravelEvent?.Invoke(null);
            }
        }

        RouteDef CurrentRoute(out string next)
        {
            next = state.travelPath.Count > 0 ? state.travelPath[0] : null;
            if (next == null) return null;
            string type = state.travelLegTypes.Count > 0 ? state.travelLegTypes[0] : null;
            string mode = state.travelLegModes.Count > 0 ? state.travelLegModes[0] : null;
            RouteDef first = null;
            foreach (var r in RoutesFrom(state.worldNode, includeRetired: true))
            {
                if (Other(r, state.worldNode) != next) continue;
                if (type != null)
                {
                    if (r.type == type) return r;
                    continue;
                }
                // W starszych zapisach zapisano tylko środek transportu.
                first = first ?? r;
                if (mode == "boat" && r.type == "river" || mode == "ship" && r.type == "sea") return r;
            }
            return first;
        }

        LocationDef TravelClimateLocation()
        {
            var route = CurrentRoute(out var next);
            bool nearDestination = route != null && state.travelKmLeft >= 0 && state.travelKmLeft <= RouteKm(route) / 2;
            return db.Location(nearDestination ? next : state.worldNode);
        }

        /// <summary>Pozycja znacznika gracza na mapie świata (piksele tekstury).</summary>
        public void TravelPosition(out float x, out float y)
        {
            var a = db.Location(state.worldNode);
            x = a?.x ?? 0; y = a?.y ?? 0;
            var r = CurrentRoute(out _);
            if (r == null || state.travelKmLeft < 0) return;
            float km = RouteKm(r);
            float t = 1 - U.Clamp(state.travelKmLeft / Math.Max(1, km), 0, 1);
            var pts = RouteMapPath(r);
            if (r.a != state.worldNode) t = 1 - t;
            float total = 0;
            for (int i = 1; i < pts.Count; i++) total += Dist(pts[i - 1].x, pts[i - 1].y, pts[i].x, pts[i].y);
            float target = total * t, acc = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                var start = pts[i - 1];
                var end = pts[i];
                float seg = Dist(start.x, start.y, end.x, end.y);
                if (acc + seg >= target)
                {
                    float k = seg > 0 ? (target - acc) / seg : 0;
                    x = U.Lerp(start.x, end.x, k);
                    y = U.Lerp(start.y, end.y, k);
                    return;
                }
                acc += seg;
            }
            if (pts.Count > 0) (x, y) = pts[pts.Count - 1];
        }

        /// <summary>Jeden dzień podróży (lub reszta odcinka).</summary>
        public TravelStatus TravelStep()
        {
            if (!Traveling) return TravelStatus.Stopped;
            if (pendingEvent != null) return TravelStatus.Event;
            var r = CurrentRoute(out var next);
            if (r == null) { Msg("Droga się urywa.", MsgType.Bad); ApplyArrivalFatigue(); ClearTravelRoute(); return TravelStatus.Stopped; }
            string mode = state.travelLegModes.Count > 0 ? state.travelLegModes[0] : ModeForLeg(r, state.travelMode ?? "foot", out _);
            if (mode == "mammoth" && !CanRideMammoth(r))
            {
                mode = "foot";
                if (state.travelLegModes.Count > 0) state.travelLegModes[0] = mode;
            }
            bool snowedIn = mode != "ship" && mode != "boat" && r.winterClosed && Calendar.IsWinter(state.time);
            if (snowedIn || mode == null)
            {
                string blocker = snowedIn ? WinterDestinationBlock(next) ?? "Droga jest zasypana do Czasu Roztopów." : "Nie można jechać dalej: droga jest nieprzejezdna.";
                Msg(blocker, MsgType.Bad);
                ApplyArrivalFatigue();
                ClearTravelRoute();
                return TravelStatus.Stopped;
            }
            var pc = state.pc;
            float km = RouteKm(r);
            if (state.travelKmLeft < 0)
            {
                // początek odcinka – opłata
                int cost = TravelFare(r, mode, km);
                if (mode == "ship" && cost > 0 && RemoveItem(ShipPassItem, 1))
                    Msg("Oddajesz kapitanowi bilet na rejs – tym razem płynie się za darmo.", MsgType.Info);
                else if (pc.gold < cost)
                {
                    Msg("Nie stać cię na przejazd (" + cost + " " + db.config.currencyShort + ").", MsgType.Bad);
                    ApplyArrivalFatigue();
                    ClearTravelRoute();
                    return TravelStatus.Stopped;
                }
                else if (cost > 0)
                {
                    pc.gold -= cost;
                    Msg((mode == "ship" ? "Płacisz za rejs" : mode == "boat" ? "Płacisz przewoźnikowi" : "Płacisz woźnicy") + ": " + cost + " " + db.config.currencyShort + ".", MsgType.Info);
                }
                state.travelKmLeft = km;
                Msg("Odcinek: " + LocName(state.worldNode) + " → " + LocName(next) + " (" + RouteTypeName(r.type) + (r.type == "river" && mode != "boat" ? " – brzegiem" : "") + ", " + (int)km + " km, " + ModeName(mode) + ").", MsgType.Info);
            }
            float perDay = KmPerDay(mode, r, destination: next);
            float routeRisk = RouteEncounterChance(r, mode);
            float standardKmPerDay = KmPerDay(mode, r, standardPace: true);
            float todayKm = Math.Min(state.travelKmLeft, perDay);
            float frac = todayKm / perDay;
            float feedPerDay = MountFeedPerDay(mode, next);
            if (feedPerDay > 0)
            {
                ref float feedUsed = ref (mode == "mammoth" ? ref pc.mammothFeedUsed : ref pc.horseFeedUsed);
                feedUsed += frac * feedPerDay;
                if (feedUsed >= 1f)
                {
                    feedUsed -= 1f;
                    if (!RemoveItem("horse_feed", 1)) Msg((mode == "mammoth" ? "Mamut" : "Koń") + " nie ma obroku – słabnie i zwalnia.", MsgType.Bad);
                }
            }
            state.travelKmLeft -= todayKm;
            AdvanceTimeMinutes((int)(24 * 60 * frac));
            DailyNeeds(mode, r, next, frac);
            if (player.dead || gameOver) return TravelStatus.Stopped;
            // zdarzenia
            float standardDays = todayKm / standardKmPerDay;
            if (RollPursuit(r, mode, next, standardDays)) return TravelStatus.Event;   // pościg (łowcy, paladyni, inkwizytorzy) zastępuje zwykłe spotkanie tego dnia
            // po zdarzeniu jest przerwa: przez następny dzień drogi nie wypada żadne losowe spotkanie
            bool calm = state.travelCalmDays > 0;
            if (calm) state.travelCalmDays = Math.Max(0, state.travelCalmDays - standardDays);
            if (!calm && RollEncounter(r, mode, next, EncounterChanceOverDistance(routeRisk, standardDays))) return TravelStatus.Event;
            if (player.dead || gameOver || level?.isDeathRealm == true) return TravelStatus.Stopped;
            DiscoverNearby(r);
            if (state.travelKmLeft <= 0.01f)
            {
                state.worldNode = next;
                if (mode == "ship") ArriveAtPort(next);
                state.travelPath.RemoveAt(0);
                if (state.travelLegModes.Count > 0) state.travelLegModes.RemoveAt(0);
                if (state.travelLegTypes.Count > 0) state.travelLegTypes.RemoveAt(0);
                state.travelKmLeft = -1;
                DiscoverLocation(next);
                if (state.travelPath.Count == 0)
                {
                    ApplyArrivalFatigue();
                    ClearTravelRoute();
                    Msg("Docierasz do celu: " + LocName(next) + ".", MsgType.Good);
                    EnterLocation(next, r.type == "sea" || r.type == "river" ? "dock" : "edge");
                    return TravelStatus.Arrived;
                }
                Msg("Mijasz: " + LocName(next) + ".", MsgType.Info);
            }
            return TravelStatus.Continue;
        }

        public static string ModeName(string mode)
        {
            switch (mode) { case "foot": return "pieszo"; case "horse": return "konno"; case "mammoth": return "na mamucie"; case "wagon": return "wozem"; case "boat": return "łodzią"; case "ship": return "statkiem"; }
            return mode;
        }

        void DailyNeeds(string mode, RouteDef r, string next, float frac)
        {
            var pc = state.pc;
            bool included = IncludesRations(mode);
            if (AdvanceTravelDays(ref state.travelFoodAcc, frac) > 0)
            {
                bool hibernating = player.Has("hibernation");
                float fed = included || hibernating ? 1 : EatProvisions(1f);
                if (hibernating && !included) Msg("Hibernacja pozwala przebyć ten dzień bez zużywania prowiantu.", MsgType.Good);
                pc.food = FoodAfterTravelMeal(pc.food, fed);
                if (fed < 0.99f)
                {
                    Msg(fed > 0 ? "Prowiant się kończy – jesz za mało." : "Brak prowiantu – głodujesz.", MsgType.Bad);
                    if (pc.food <= 0) { pc.hp -= Math.Max(3, stats.MaxHp / 8); Msg("Głód wyniszcza twoje ciało.", MsgType.Bad); }
                }
                // mróz
                var nb = db.Location(next)?.biome ?? "";
                bool protectedFromWeather = ProtectedFromTravelWeather(mode);
                if (Calendar.IsWinter(state.time) && ColdTravelLeg(r, next)
                    && TravelClimateLocation()?.SnowFree != true && !protectedFromWeather)
                {
                    if (stats.Resist("ice") < 0.15f)
                    { int d = Math.Max(3, stats.MaxHp / 10); pc.hp -= d; Msg("Mróz Orillana kąsa cię w nocy (−" + d + " PZ). Ciepły płaszcz by pomógł.", MsgType.Bad); }
                    if (player.Has("coldproof")) RemoveStatus(player, "coldproof");
                }
                // upał i pustynia
                if (nb == "desert" && Calendar.SeasonGodId(state.time) == "tigarus" && !protectedFromWeather)
                {
                    if (player.Has("hydrated"))
                    {
                        RemoveStatus(player, "hydrated");
                        Msg("Żel Nawadniający zastępuje wodę potrzebną dziś na pustyni.", MsgType.Good);
                    }
                    else if (!RemoveItem("water", 1))
                    {
                        if (player.Has("sun_ward"))
                        {
                            RemoveStatus(player, "sun_ward");
                            Msg("Ochrona przed słońcem pozwala przetrwać dzisiejszy żar bez wody.", MsgType.Good);
                        }
                        else
                        { int d = Math.Max(3, stats.MaxHp / 10); pc.hp -= d; Msg("Żar Tigarusa i brak wody (−" + d + " PZ).", MsgType.Bad); }
                    }
                }
                if (hibernating && !included) RemoveStatus(player, "hibernation");
                // nocleg – regeneracja
                pc.fatigue = TravelRestFloor;
                stats.Recalc();
                if (pc.food > 0) pc.hp = Math.Min(stats.MaxHp, pc.hp + stats.MaxHp / 5);
                pc.energy = stats.MaxEnergy;
                foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 12);
                player.statuses.RemoveAll(s => s.turns < 9999 && !s.elapseOnTravel && !KeepsThroughTravel(s.id));
                OnNewDay();
                if (pc.hp <= 0) { pc.hp = 0; deathCause = "trudy podróży"; KillPlayer(null); }
                stats.Recalc();
            }
        }
        bool KeepsThroughTravel(string id)
        {
            string policy = db.Status(id)?.travel;
            return policy == "keep" || policy == "elapse" || IsBlessing(id);
        }

        void ElapseTravelStatuses(int minutes)
        {
            int turns = (int)Math.Min(int.MaxValue, (long)minutes * 60 / Math.Max(1, db.config.secondsPerTurn));
            foreach (var s in player.statuses.ToArray())
            {
                var def = db.Status(s.id);
                if ((!s.elapseOnTravel && def?.travel != "elapse") || s.turns >= 9999) continue;
                s.turns -= turns;
                if (s.turns > 0) continue;
                RemoveStatus(player, s.id);
                Msg("Mija: " + def.name + ".", MsgType.Info);
            }
        }

        /// <summary>Status łaski któregoś z bogów (modlitwa, błogosławieństwo kapłana) – podróż po mapie świata go nie skraca.</summary>
        bool IsBlessing(string id) { foreach (var g in db.gods.Values) if (g.blessing == id) return true; return false; }
        /// <summary>Bilet na rejs (nagroda z Walenhall): jeden odcinek morski bez opłaty.</summary>
        public const string ShipPassItem = "ship_pass";

        void DiscoverNearby(RouteDef r)
        {
            float sx, sy; TravelPosition(out sx, out sy);
            foreach (var l in db.locations.Values)
            {
                if (l.worldParent != null || !l.hidden || Loc(l.id).discovered) continue;
                if (!string.IsNullOrEmpty(l.reqFlag) && Var(l.reqFlag) == 0) continue;
                float d = Dist(sx, sy, l.x, l.y);
                if (d >= 90) continue;
                float chance = 0.15f + stats.Skill("survival") / 300f + stats.Attr("percepcja") / 60f;
                if (rng.Chance(Math.Min(MaxRollChance, chance)))
                {
                    DiscoverLocation(l.id);
                    Msg("Zbaczając ze szlaku, dostrzegasz: " + l.name + ". Miejsce trafia na twoją mapę.", MsgType.Quest);
                    GainXp(15, "odkrycie");
                }
            }
        }

        /// <summary>Ryzyko spotkań na odcinku. Po fladze <c>safeFlag</c> (np. pieczęć druidów w Lesie Ostatniej Pieśni) spada do <c>safeDanger</c>.</summary>
        public float RouteDanger(RouteDef r) => !string.IsNullOrEmpty(r.safeFlag) && Var(r.safeFlag) > 0 ? r.safeDanger : r.danger;
        const float InquisitionHeresy = 40f;

        internal float RouteEncounterChance(RouteDef r, string mode)
        {
            float chance = RouteDanger(r) * EncMult(mode);
            if (Calendar.IsWinter(state.time)) chance *= 0.8f;
            return U.Clamp(chance, 0, 1);
        }

        float LegRisk(RouteDef r, string mode, float km) =>
            km / KmPerDay(mode, r, standardPace: true) * RouteEncounterChance(r, mode);

        // Ten sam dystans oznacza to samo ryzyko, niezależnie od tempa postaci.
        internal static float EncounterChanceOverDistance(float baseChance, float standardDays)
            => standardDays <= 0 ? 0 : (float)(1 - Math.Pow(1 - baseChance, standardDays));

        bool RollEncounter(RouteDef r, string mode, string next, float chance)
        {
            if (!rng.Chance(chance)) return false;
            var from = db.Location(state.worldNode);
            var to = db.Location(next);
            string biome = rng.Chance(0.5) ? (from?.biome ?? "plains") : (to?.biome ?? "plains");
            string kingdom = to?.kingdom ?? from?.kingdom;
            bool snowFree = TravelClimateLocation()?.SnowFree == true;
            var weights = new Dictionary<string, float>();
            foreach (var e in db.encounters.Values)
            {
                if (snowFree && e.id == "snowstorm") continue;
                if (e.biomes.Count > 0 && !e.biomes.Contains(biome)) continue;
                if (e.routeTypes.Count > 0 && !e.routeTypes.Contains(EffType(r, mode))) continue;
                if (e.routeLinks.Count > 0 && !e.routeLinks.Contains(r.a + "|" + r.b) && !e.routeLinks.Contains(r.b + "|" + r.a)) continue;
                if (e.id == "sea_dragon" && !SeaDragonAvailable) continue;
                if (e.night && !Calendar.IsNight(state.time)) continue;
                if (e.kingdoms.Count > 0 && (kingdom == null || !e.kingdoms.Contains(kingdom))) continue;
                if (e.seasonMonths.Count > 0 && !e.seasonMonths.Contains(Calendar.Month(state.time))) continue;
                if (e.minDanger > (int)(RouteDanger(r) * 10)) continue;
                if (!string.IsNullOrEmpty(e.reqFlag) && !CheckCond(e.reqFlag)) continue;
                if (e.weight > 0 && RoadEventAvailable(e.id, r, biome, next)) weights[e.id] = e.weight;   // ścigający (waga 0) przychodzą z RollPursuit
            }
            string id = rng.Weighted(weights);
            if (id == null) return false;
            return StartTravelEvent(db.encounters[id], r, mode, biome);
        }

        /// <summary>Okno zdarzenia w drodze dla wylosowanego spotkania (zwykłego albo pościgu): tekst, opcje, pogoda i natychmiastowe skutki.</summary>
        bool StartTravelEvent(EncounterDef enc, RouteDef r, string mode, string biome)
        {
            if (enc.id == "herbs")
            {
                CollectRoadHerbs(biome);
                return false;
            }
            state.travelCalmDays = db.config.travelCalmDays;
            pendingEvent = new TravelEventInfo { title = enc.name, text = Substitute(enc.text), enc = enc, biome = biome, sea = EffType(r, mode) == "sea", mounted = mode == "horse" };
            if (PrepareRoadEvent(pendingEvent, r, mode))
            {
                OnTravelEvent?.Invoke(pendingEvent);
                return true;
            }
            if (PursuitLine(enc.id) is string line) pendingEvent.text += "\n\n" + line;
            if (enc.options.Count > 0) pendingEvent.options.AddRange(enc.options.FindAll(o => CheckCond(o.cond)));
            else
            {
                switch (enc.type)
                {
                    case "fight":
                    case "ambush":
                        pendingEvent.options.Add(new DialogueOption { text = "Walcz!", act = "fight" });
                        pendingEvent.options.Add(new DialogueOption { text = pendingEvent.sea ? "Spróbuj odpłynąć" : "Spróbuj ominąć", act = "evade" });
                        break;
                    default:
                        pendingEvent.options.Add(new DialogueOption { text = "Ruszaj dalej", act = "continue" });
                        break;
                }
            }
            var travelEvent = pendingEvent;
            if (enc.id == "bandits") SetBanditToll(travelEvent);
            travelEvent.effects = ApplyTravelWeather(enc.weather, travelEvent.sea);
            if (pendingEvent != travelEvent) return false;
            // natychmiastowe efekty zdarzeń bez wyboru
            if (enc.type == "find" || enc.type == "weather" || enc.type == "rumor" || enc.type == "event")
            {
                var got = new List<string>();
                foreach (var l in enc.loot) if (rng.Chance(l.chance)) { int n = rng.Range(l.min, Math.Max(l.min, l.max)); AddItem(l.item, n, true); got.Add(db.ItemName(l.item) + (n > 1 ? " ×" + n : "")); }
                if (!string.IsNullOrEmpty(enc.script)) RunScript(enc.script, null);
                if (pendingEvent != travelEvent) return false;
                var eff = DescribeEffects(enc.script);
                if (got.Count > 0) eff = (eff != null ? eff + ", " : "") + "znajdujesz: " + string.Join(", ", got);
                if (!string.IsNullOrEmpty(eff))
                    pendingEvent.effects = string.IsNullOrEmpty(pendingEvent.effects) ? eff : pendingEvent.effects + ", " + eff;
            }
            OnTravelEvent?.Invoke(pendingEvent);
            return true;
        }

        // Wspólna stawka za wymuszenia i oszustwa na szlaku.
        static int TravelCashDemand(int level, int gold)
        {
            int demand = 15 + 3 * (level - 1) + gold / 20;
            return Math.Max(25, Math.Min(demand, gold / 3));
        }

        void SetBanditToll(TravelEventInfo ev)
        {
            var pc = state.pc;
            int toll = TravelCashDemand(pc.level, pc.gold);
            string amount = Money(toll);
            ev.text = ev.text.Replace("{bandit_toll}", amount);

            int index = ev.options.FindIndex(option => option.act == "pay:bandit_toll");
            if (index < 0) return;
            if (pc.gold < toll)
            {
                ev.options.RemoveAt(index);
                ev.text += "\n\nMasz przy sobie " + Money(pc.gold) + ". Brakuje ci na okup.";
                return;
            }
            var payment = ev.options[index];
            ev.options[index] = new DialogueOption
            {
                text = payment.text.Replace("{bandit_toll}", amount),
                act = "pay:" + toll,
                cond = (string.IsNullOrEmpty(payment.cond) ? "" : payment.cond + ";") + "gold>=" + toll
            };
        }

        internal string ApplyTravelWeather(TravelWeatherDef weather, bool sea)
        {
            if (weather == null) return null;
            var pc = state.pc;
            float scale = 1 - 0.6f * U.Clamp(stats.Skill("survival") / 100f, 0, 1);
            int delay = (int)Math.Round(weather.delay * (sea ? 1 : scale) / 5f) * 5;
            int fatigue = (int)Math.Round(weather.fatigue * scale);
            int satiety = (int)Math.Round(weather.satiety * scale);
            int energy = (int)Math.Round(weather.energy * scale);
            int damage = (int)Math.Round(weather.coldDamage * scale * (1 - U.Clamp(stats.Resist("ice"), -0.5f, 1)));
            var effects = new List<string>();
            if (delay > 0)
            {
                AdvanceTimeMinutes(delay);
                effects.Add(DescribeEffects("time:" + delay));
            }
            if (fatigue > 0)
            {
                QueueArrivalFatigue(fatigue);
                effects.Add("zmęczenie po dotarciu +" + fatigue);
            }
            if (satiety > 0)
            {
                float loss = Math.Min(pc.food, satiety);
                pc.food -= loss;
                if (loss > 0) effects.Add("sytość −" + U.F(loss, 1));
            }
            stats.Recalc();
            if (energy > 0)
            {
                int loss = Math.Min(pc.energy, energy);
                pc.energy -= loss;
                if (loss > 0) effects.Add("energia −" + loss);
            }
            if (damage > 0)
            {
                effects.Add("−" + Math.Min(pc.hp, damage) + " PZ");
                DamagePlayerRaw(damage, "zamieć na szlaku");
            }
            return string.Join(", ", effects);
        }

        void TrainTravelSurvival(bool success, float difficulty)
            => TrainSkill("survival", success ? 1f : 0.3f, difficulty);

        // ---- próby w zdarzeniach drogi (check:atrybut:próg:…): wartość = atrybut × 10 albo umiejętność, rzut ±15
        int CheckValue(string what) => Array.IndexOf(GameDB.Attributes, what) >= 0 ? stats.Attr(what) * 10 : (int)stats.Skill(what);
        int CheckNeed(string need) => need == "hunter" ? HunterCheckThreshold() : int.Parse(need);   // „hunter” – próg z listu gończego (160 + pkt/5)
        static string CheckName(string what) => Array.IndexOf(GameDB.Attributes, what) >= 0 ? GameDB.AttrName(what) : GameDB.SkillName(what);

        // 31 równych wyników rzutu −15…15, z limitem dla najbardziej sprzyjających prób.
        static double CheckChance(int value, int need) => Math.Min(MaxRollPercent / 100.0, U.Clamp(value + 16 - need, 0, 31) / 31.0);

        public static int CheckPercent(int value, int need) => (int)Math.Round(CheckChance(value, need) * 100);

        /// <summary>Napis opcji zdarzenia w drodze. Zasada w całej grze: szansa powodzenia w nawiasie na przycisku – „Uciekaj (40%)”,
        /// „To pomyłka (Ogłada, 25%)”; dymek opisuje skutki.</summary>
        public string TravelOptionLabel(TravelEventInfo ev, DialogueOption o)
        {
            string text = Substitute(o.text);
            if (ev.roadChoices != null && ev.roadChoices.TryGetValue(o, out var choice) && choice.trait != null)
                return text + " (" + CheckName(choice.trait) + ", " + RoadCheckPercent(choice.trait) + "%)";
            string act = o.act ?? "";
            if (act == "evade") return text + " (" + TravelEvadeChance(ev) + "%)";
            foreach (var part in act.Split(';'))
            {
                string a = part.Trim();
                if (!a.StartsWith("check:")) continue;
                var p = a.Split(new[] { ':' }, 4);
                if (p.Length < 3) break;
                string name = CheckName(p[1]);
                if (text.EndsWith(" (" + name + ")")) text = text.Substring(0, text.Length - name.Length - 3);
                return text + " (" + name + ", " + CheckPercent(CheckValue(p[1]), CheckNeed(p[2])) + "%)";
            }
            return text;
        }

        public int TravelEvadeChance(TravelEventInfo ev)
        {
            float chance = 20 + stats.Skill("survival") * 0.5f + stats.Attr("percepcja") * 1.5f
                + stats.Skill("stealth") * 0.2f + stats.Mod("ambush_avoid") * 100;
            if (ev.enc.type == "ambush")
            {
                chance -= 25;
                if (ev.mounted && (state.pc.horseTraits & HorseTraits.Skittish) != 0) chance -= 15;
            }
            if (ev.sea) chance -= 10;
            // ścigający szukają właśnie ciebie: łowcy znają okolicę i tropią, inkwizytorzy i paladyni jadą konno traktem
            if (PursuitEvadeLimit(ev.enc.id, out int penalty, out int cap)) return U.Clamp((int)Math.Round(chance - penalty), 5, cap);
            return U.Clamp((int)Math.Round(chance), 5, 85);
        }

        /// <summary>Czytelny opis mechanicznych skutków skryptu zdarzenia (np. „tracisz 5 h drogi, −5 PZ”).</summary>
        public string DescribeEffects(string script)
        {
            if (string.IsNullOrEmpty(script)) return null;
            var res = new List<string>();
            foreach (var part0 in script.Split(';'))
            {
                string part = part0.Trim(); if (part.Length == 0) continue;
                int ci = part.IndexOf(':');
                string key = ci < 0 ? part : part.Substring(0, ci), arg = ci < 0 ? "" : part.Substring(ci + 1);
                var args = arg.Split(':');
                switch (key)
                {
                    case "time": { int m = ParseInt(arg); res.Add("tracisz " + (m >= 60 ? U.F(m / 60f, 1) + " h" : m + " min") + " drogi"); break; }
                    case "heal": if (arg == "") res.Add("pełne wyleczenie"); else { int v = ParseInt(arg); res.Add(v >= 0 ? "+" + v + " PZ" : "−" + (-v) + " PZ"); } break;
                    case "faith": { float v = ParseFloat(arg); res.Add("wiara " + (v >= 0 ? "+" : "−") + U.F(Math.Abs(v), 1)); break; }
                    case "xp": res.Add("+" + ParseInt(arg) + " PD"); break;
                    case "gold": { int g = ParseInt(arg); res.Add(g >= 0 ? "+" + Money(g) : "−" + Money(-g)); break; }
                    case "pay": res.Add("płacisz " + Money(ParseInt(arg))); break;
                    case "fine": res.Add("płacisz grzywnę " + Money(FineCost(ParseInt(arg)))); break;
                    case "take": case "removeitem": res.Add("oddajesz: " + db.ItemName(args[0]) + (args.Length > 1 && args[1] != "1" ? " ×" + args[1] : "")); break;
                    case "give": res.Add("dostajesz: " + db.ItemName(args[0]) + (args.Length > 1 && args[1] != "1" ? " ×" + args[1] : "")); break;
                    case "rep": res.Add("reputacja: " + KingdomName(args[0]) + " " + (args.Length > 1 ? (args[1].StartsWith("-") ? args[1] : "+" + args[1]) : "+1")); break;
                    case "heresy": res.Add("podejrzenie herezji " + (ParseFloat(arg) >= 0 ? "+" : "") + arg); break;
                    case "attr": if (args.Length > 1) res.Add(GameDB.AttrName(args[0]) + " +" + args[1]); break;
                    case "skill": if (args.Length > 1) res.Add("trening: " + GameDB.SkillName(args[0])); break;
                    case "fight": res.Add("walka"); break;
                    case "evade": res.Add("Przetrwanie, Percepcja i Skradanie pomagają ominąć walkę. Porażka alarmuje wrogów"); break;
                    case "check":
                        if (args.Length > 1)
                        {
                            // check:atrybut:próg:sukces|porażka – szansa jest w nawiasie na przycisku, tu skutki obu wyników
                            var outcomes = args.Length > 2 ? string.Join(":", args, 2, args.Length - 2).Split('|') : new string[0];
                            string Outcome(int i, string none) => i >= outcomes.Length || outcomes[i].Length == 0 ? none
                                : outcomes[i] == "fight" ? "walka" : DescribeEffects(outcomes[i].Replace(',', ';')) ?? none;
                            res.Add("próba: " + CheckName(args[0]) + " – powodzenie: " + Outcome(0, "bez walki") + "; porażka: " + Outcome(1, "nic"));
                        }
                        break;
                    case "shop": res.Add("otwiera handel"); break;
                    case "spawn": res.Add("pojawiają się wrogowie"); break;
                    case "status": res.Add("stan: " + (db.Status(args[0])?.name ?? args[0])); break;
                    case "discover": res.Add("odkrywasz nowe miejsce"); break;
                }
            }
            return res.Count > 0 ? string.Join(", ", res) : null;
        }

        /// <summary>Wybór opcji w zdarzeniu podróży.</summary>
        public void ResolveTravelEvent(int i)
        {
            var ev = pendingEvent;
            if (ev == null || i < 0 || i >= ev.options.Count) return;
            var o = ev.options[i];
            if (!CheckCond(o.cond))
            {
                ev.options.RemoveAt(i);
                OnTravelEvent?.Invoke(ev);
                return;
            }
            // reply:tekst – rozmówca odpowiada, okno zostaje otwarte, a pytanie znika z listy (można dalej pomóc albo odejść)
            if (o.act != null && o.act.StartsWith("reply:"))
            {
                ev.text += "\n\n" + Substitute(PickVariant(o.act.Substring(6)));
                ev.options.RemoveAt(i);
                OnTravelEvent?.Invoke(ev);
                return;
            }
            if (ev.roadChoices != null && ev.roadChoices.TryGetValue(o, out var roadChoice))
            {
                ResolveRoadChoice(roadChoice);
                return;
            }
            pendingEvent = null;
            void Fight(bool alerted)
            {
                int count = rng.Range(ev.enc.minCount, ev.enc.maxCount);
                var must = ev.enc.must;
                PursuitSquad(ev.enc.id, ref count, ref must);   // ścigający: skład wg listu gończego, poziomu postaci i herezji
                StartEncounterBattle(ev.biome, ev.enc.monsters, count, ev.enc.name, null, must, ev.sea, alerted);
            }

            string act = o.act ?? "continue";
            foreach (var part in act.Split(';'))
            {
                string a = part.Trim();
                if (a == "fight")
                {
                    Fight(ev.enc.type == "ambush" || ev.enc.type == "toll");
                    return;
                }
                if (a == "evade")
                {
                    bool success = rng.Next(100) < TravelEvadeChance(ev);
                    float difficulty = ev.enc.type == "ambush" ? 40 : 20;
                    foreach (var mid in ev.enc.monsters.Keys)
                    {
                        var def = db.Monster(mid);
                        if (def != null) difficulty = Math.Max(difficulty, 10 + 5 * def.level);
                    }
                    TrainTravelSurvival(success, difficulty);
                    if (!success)
                    {
                        Msg("Wrogowie przejrzeli twój manewr i są gotowi do walki!", MsgType.Bad);
                        Fight(true);
                        return;
                    }
                    Msg(ev.sea ? "Załoga zwiększa dystans. Udaje się odpłynąć." : "Udaje ci się ominąć zagrożenie bocznymi ścieżkami.", MsgType.Good);
                    PursuitEvaded(ev.enc.id);   // ścigający nie rezygnują – wrócą szybciej
                    continue;
                }
                if (a == "continue" || a.Length == 0) continue;
                if (a.StartsWith("shop:")) { OnOpenShop?.Invoke(a.Substring(5), null); continue; }
                if (a.StartsWith("fine:"))
                {
                    // grzywna na trakcie (inkwizytorzy) – tańsza z Gładką mową
                    int fg = FineCost(int.Parse(a.Substring(5)));
                    if (state.pc.gold >= fg) { state.pc.gold -= fg; Msg("Płacisz grzywnę: " + Money(fg) + ".", MsgType.Info); }
                    else { Msg("Nie masz tyle – dochodzi do walki!", MsgType.Bad); Fight(alerted: true); return; }
                    continue;
                }
                if (a.StartsWith("pay:"))
                {
                    int g = int.Parse(a.Substring(4));
                    if (state.pc.gold >= g) { state.pc.gold -= g; Msg("Płacisz " + Money(g) + ".", MsgType.Info); }
                    else { Msg("Nie masz tyle – dochodzi do walki!", MsgType.Bad); Fight(alerted: true); return; }
                    continue;
                }
                if (a.StartsWith("check:"))
                {
                    // check:atrybut:próg:akcjaSukces|akcjaPorażka
                    var p = a.Split(new[] { ':' }, 4);
                    int val = CheckValue(p[1]);
                    int need = CheckNeed(p[2]);
                    var outcomes = p.Length > 3 ? p[3].Split('|') : new[] { "", "" };
                    bool ok = rng.Chance(CheckChance(val, need));
                    TrainTravelSurvival(ok, need);
                    Msg(ok ? "Udało się!" : "Nie udało się.", ok ? MsgType.Good : MsgType.Bad);
                    string res = ok ? outcomes[0] : (outcomes.Length > 1 ? outcomes[1] : "");
                    if (res == "fight") { Fight(alerted: true); return; }
                    RunScript(res.Replace(',', ';'), null);
                    continue;
                }
                RunScript(a, null);
            }
            OnTravelEvent?.Invoke(null);
        }

        /// <summary>Obozowisko na mapie świata – 8 godzin odpoczynku z ryzykiem nocnego ataku.</summary>
        public void CampInWild()
        {
            if (state.mode != "world") return;
            var pc = state.pc;
            AdvanceTimeMinutes(8 * 60);
            float fed = EatProvisions(0.5f);
            pc.food = FoodAfterCamp(pc.food, fed);
            if (fed < 0.99f) Msg("Zasypiasz {g:głodny|głodna}.", MsgType.Bad);
            pc.fatigue = 10;
            stats.Recalc();
            if (pc.food > 0) pc.hp = Math.Min(stats.MaxHp, pc.hp + stats.MaxHp / 3);
            pc.energy = stats.MaxEnergy;
            foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 10);
            Msg("Rozbijasz obóz przy drodze i śpisz do świtu.", MsgType.Info);
            var loc = db.Location(state.worldNode);
            if (loc != null && loc.danger > 0 && rng.Chance(0.1 * loc.danger))
            {
                var b = Biome(loc.biome);
                var pool = loc.monsters.Count > 0 ? loc.monsters : (b.nightMonsters.Count > 0 ? b.nightMonsters : b.monsters);
                var mons = new Dictionary<string, float>();
                foreach (var entry in pool)
                    if (!MapGenerator.UsesMoonSpawns(entry.Key)) mons.Add(entry.Key, entry.Value);
                if (mons.Count > 0)
                {
                    Msg("W nocy coś napada na twój obóz!", MsgType.Bad);
                    StartEncounterBattle(loc.biome, mons, rng.Range(1, 3), "Nocny napad", loc.kingdom, alerted: true);
                }
            }
            stats.Recalc();
        }

        BiomeDef Biome(string id) => db.biomes.TryGetValue(id ?? "plains", out var b) ? b : new BiomeDef();
    }
}
