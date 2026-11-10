// Arthalion RPG - podróże po mapie świata: trakty, ścieżki, bezdroża, rzeki i morza; pieszo, konno, wozem, łodzią, statkiem.
// Każdy dzień drogi kosztuje prowiant (i obrok dla konia), pora roku zmienia tempo i niebezpieczeństwa, a w drodze zdarzają się spotkania.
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
        public float days, km;
        public int cost, rations, feed;
        public string error;
        public List<string> warnings = new List<string>();
    }

    public class TravelEventInfo
    {
        public string title, text;
        public List<DialogueOption> options = new List<DialogueOption>();
        public EncounterDef enc;
        public string biome;
    }

    public enum TravelStatus { Continue, Arrived, Event, Stopped }

    public partial class Game
    {
        public TravelEventInfo pendingEvent;
        public string travelPreference = "foot";

        public List<RouteDef> RoutesFrom(string node)
        {
            var res = new List<RouteDef>();
            foreach (var r in db.routes) if (r.a == node || r.b == node) res.Add(r);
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
            foreach (var p in r.path) { px += Dist(lx, ly, p.x, p.y); lx = p.x; ly = p.y; }
            px += Dist(lx, ly, b.x, b.y);
            float wind = r.type == "road" ? 1.15f : r.type == "trail" ? 1.25f : r.type == "wild" ? 1.35f : r.type == "pass" ? 1.45f : r.type == "river" ? 1.1f : 1.15f;
            return (float)Math.Round(px * db.config.kmPerPixel * wind);
        }
        static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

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

        /// <summary>Wybór środka transportu dla odcinka. null = nieprzejezdny.</summary>
        public string ModeForLeg(RouteDef r, string pref, out string why)
        {
            why = null;
            var pc = state.pc;
            if (!string.IsNullOrEmpty(r.reqFlag) && Var(r.reqFlag) == 0) { why = "Droga jest zamknięta."; return null; }
            if (r.type == "sea")
            {
                if (!IsPort(r.a) || !IsPort(r.b)) { why = "Brak portu."; return null; }
                return "ship";
            }
            if (r.type == "river") return "boat";
            if (r.winterClosed && Calendar.IsWinter(state.time)) { why = "Przełęcz zasypana śniegiem (pora Orillana)."; return null; }
            if (pref == "wagon" && r.type == "road" && IsSettlement(r.a) && IsSettlement(r.b)) return "wagon";
            if ((pref == "horse" || pref == "wagon") && pc.horse && pc.race != "drimhar") return "horse";
            return "foot";
        }

        float KmPerDay(string mode, RouteDef r)
        {
            if (!db.travelModes.TryGetValue(mode, out var md)) return 25;
            float v = U.GetOr(md.kmPerDay, r.type, U.GetOr(md.kmPerDay, "default", 25));
            string season = Calendar.SeasonGodId(state.time);
            if (season == "vinri" && (r.type == "road" || r.type == "trail" || r.type == "wild")) v *= 0.8f;   // roztopy, błoto
            if (season == "vinri" && r.type == "river") v *= 1.2f;
            if (season == "orillan" && (r.type == "pass" || r.type == "wild")) v *= 0.7f;
            if (season == "buaan" && r.type == "sea") v *= 0.85f;
            if (season == "tigarus" && r.type == "pass") v *= 1.1f;
            if (mode == "foot" || mode == "horse") v *= 1 + stats.Skill("survival") / 400f + stats.Mod("travel_speed");
            if (mode == "horse" && Calendar.IsWinter(state.time) && CountItem("horse_feed") <= 0) v *= 0.6f;
            if (stats.CarryWeight() > stats.CarryCapacity() && mode == "foot") v *= 0.6f;
            return Math.Max(5, v);
        }

        /// <summary>Planowanie trasy (Dijkstra wg dni podróży).</summary>
        public TravelPlan PlanTravel(string dest, string pref)
        {
            var plan = new TravelPlan();
            string start = state.worldNode;
            if (start == dest) { plan.error = "Już tu jesteś."; return plan; }
            var dist = new Dictionary<string, float> { [start] = 0 };
            var prev = new Dictionary<string, RouteDef>();
            var prevMode = new Dictionary<string, string>();
            var open = new List<string> { start };
            var done = new HashSet<string>();
            string lastWhy = null;
            while (open.Count > 0)
            {
                string cur = open[0]; float cd = dist[cur];
                foreach (var o in open) if (dist[o] < cd) { cur = o; cd = dist[o]; }
                open.Remove(cur);
                if (done.Contains(cur)) continue;
                done.Add(cur);
                if (cur == dest) break;
                // przez lokacje ukryte/nieodkryte nie planujemy (poza celem)
                foreach (var r in RoutesFrom(cur))
                {
                    string nx = Other(r, cur);
                    var nl = db.Location(nx);
                    if (nl == null) continue;
                    if (nx != dest && !Loc(nx).discovered && nl.hidden) continue;
                    string mode = ModeForLeg(r, pref, out var why);
                    if (mode == null) { lastWhy = why; continue; }
                    float days = RouteKm(r) / KmPerDay(mode, r);
                    float nd = cd + days;
                    if (!dist.TryGetValue(nx, out var od) || nd < od) { dist[nx] = nd; prev[nx] = r; prevMode[nx] = mode; open.Add(nx); }
                }
            }
            if (!prev.ContainsKey(dest)) { plan.error = "Nie znasz drogi do tego miejsca" + (lastWhy != null ? " (" + lastWhy + ")" : "") + "."; return plan; }
            var nodes = new List<string>();
            string c = dest;
            while (c != start) { nodes.Add(c); c = Other(prev[c], c); }
            nodes.Reverse();
            string from = start;
            foreach (var n in nodes)
            {
                var r = prev[n];
                string mode = prevMode[n];
                float km = RouteKm(r);
                var leg = new TravelLeg { from = from, to = n, route = r, mode = mode, km = km, days = km / KmPerDay(mode, r) };
                if (db.travelModes.TryGetValue(mode, out var md)) leg.cost = (int)Math.Ceiling(km * md.costPerKm * RepFactor());
                plan.legs.Add(leg);
                plan.days += leg.days; plan.km += km; plan.cost += leg.cost;
                if (!(db.travelModes.TryGetValue(mode, out var md2) && md2.rationsIncluded)) plan.rations += (int)Math.Ceiling(leg.days);
                if (mode == "horse" && (Calendar.IsWinter(state.time) || db.Location(n)?.biome == "desert")) plan.feed += (int)Math.Ceiling(leg.days);
                if (r.type == "sea" && Calendar.SeasonGodId(state.time) == "buaan") { if (!plan.warnings.Contains("sztorm")) plan.warnings.Add("Pora Buaana – na morzu szaleją sztormy."); }
                if (r.danger >= 0.35f && !plan.warnings.Contains("Niebezpieczna droga: " + LocName(n))) plan.warnings.Add("Niebezpieczna droga: " + LocName(r.a) + " – " + LocName(r.b) + ".");
                from = n;
            }
            if (plan.rations > CountItem("ration") + CountFood()) plan.warnings.Add("Masz za mało prowiantu (potrzeba ~" + plan.rations + " racji).");
            if (plan.cost > state.pc.gold) plan.warnings.Add("Nie stać cię na wszystkie przejazdy (" + plan.cost + " " + db.config.currencyShort + ").");
            if (Calendar.IsWinter(state.time) && stats.Resist("ice") < 0.15f) foreach (var l in plan.legs) if (l.route.type == "pass" || db.Location(l.to)?.biome == "mountains" || db.Location(l.to)?.biome == "tundra") { plan.warnings.Add("Mróz w górach – bez ciepłego płaszcza stracisz zdrowie."); break; }
            return plan;
        }

        int CountFood()
        {
            int n = 0;
            foreach (var s in state.pc.inventory) { var d = db.Item(s.id); if (d != null && d.type == "food" && d.use != null && d.use.food >= 20 && s.id != "ration") n += s.count; }
            return n;
        }

        // ---------------------------------------------------------------- wykonanie podróży
        public bool StartTravel(TravelPlan plan)
        {
            if (plan == null || plan.error != null || plan.legs.Count == 0) return false;
            state.travelPath.Clear();
            foreach (var l in plan.legs) state.travelPath.Add(l.to);
            state.travelDest = plan.legs[plan.legs.Count - 1].to;
            state.travelMode = travelPreference;
            state.travelKmLeft = -1;
            Msg("Wyruszasz w drogę do " + LocName(state.travelDest) + " (" + U.F(plan.days, 1) + " dni).", MsgType.System);
            return true;
        }

        public bool Traveling => state != null && state.travelPath.Count > 0;

        public void CancelTravel()
        {
            state.travelPath.Clear();
            state.travelKmLeft = -1;
            Msg("Przerywasz podróż.", MsgType.Info);
        }

        RouteDef CurrentRoute(out string next)
        {
            next = state.travelPath.Count > 0 ? state.travelPath[0] : null;
            if (next == null) return null;
            foreach (var r in RoutesFrom(state.worldNode)) if (Other(r, state.worldNode) == next) return r;
            return null;
        }

        /// <summary>Pozycja znacznika gracza na mapie świata (piksele tekstury).</summary>
        public void TravelPosition(out float x, out float y)
        {
            var a = db.Location(state.worldNode);
            x = a?.x ?? 0; y = a?.y ?? 0;
            var r = CurrentRoute(out var next);
            if (r == null || state.travelKmLeft < 0) return;
            var b = db.Location(next);
            float km = RouteKm(r);
            float t = 1 - U.Clamp(state.travelKmLeft / Math.Max(1, km), 0, 1);
            // interpolacja po punktach pośrednich
            var pts = new List<float[]> { new[] { a.x, a.y } };
            var mid = new List<P2>(r.path);
            if (r.a != state.worldNode) mid.Reverse();
            foreach (var p in mid) pts.Add(new float[] { p.x, p.y });
            pts.Add(new[] { b.x, b.y });
            float total = 0; for (int i = 1; i < pts.Count; i++) total += Dist(pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1]);
            float target = total * t, acc = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Dist(pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1]);
                if (acc + seg >= target) { float k = seg <= 0 ? 0 : (target - acc) / seg; x = U.Lerp(pts[i - 1][0], pts[i][0], k); y = U.Lerp(pts[i - 1][1], pts[i][1], k); return; }
                acc += seg;
            }
            x = b.x; y = b.y;
        }

        /// <summary>Jeden dzień podróży (lub reszta odcinka).</summary>
        public TravelStatus TravelStep()
        {
            if (!Traveling) return TravelStatus.Stopped;
            if (pendingEvent != null) return TravelStatus.Event;
            var r = CurrentRoute(out var next);
            if (r == null) { Msg("Droga się urywa.", MsgType.Bad); state.travelPath.Clear(); return TravelStatus.Stopped; }
            string mode = ModeForLeg(r, state.travelMode ?? "foot", out var why);
            if (mode == null) { Msg("Nie można jechać dalej: " + why, MsgType.Bad); state.travelPath.Clear(); return TravelStatus.Stopped; }
            var pc = state.pc;
            float km = RouteKm(r);
            if (state.travelKmLeft < 0)
            {
                // początek odcinka – opłata
                if (db.travelModes.TryGetValue(mode, out var md) && md.costPerKm > 0)
                {
                    int cost = (int)Math.Ceiling(km * md.costPerKm * RepFactor());
                    if (pc.gold < cost)
                    {
                        if (mode == "wagon") { mode = pc.horse ? "horse" : "foot"; Msg("Nie stać cię na wóz – idziesz dalej " + (mode == "horse" ? "konno" : "pieszo") + ".", MsgType.Info); state.travelMode = mode; }
                        else { Msg("Nie stać cię na przejazd (" + cost + " " + db.config.currencyShort + ").", MsgType.Bad); state.travelPath.Clear(); return TravelStatus.Stopped; }
                    }
                    else
                    {
                        pc.gold -= cost;
                        Msg((mode == "ship" ? "Płacisz za rejs" : mode == "boat" ? "Płacisz przewoźnikowi" : "Płacisz woźnicy") + ": " + cost + " " + db.config.currencyShort + ".", MsgType.Info);
                    }
                }
                state.travelKmLeft = km;
                Msg("Odcinek: " + LocName(state.worldNode) + " → " + LocName(next) + " (" + RouteTypeName(r.type) + ", " + (int)km + " km, " + ModeName(mode) + ").", MsgType.Info);
            }
            float perDay = KmPerDay(mode, r);
            float todayKm = Math.Min(state.travelKmLeft, perDay);
            float frac = todayKm / perDay;
            state.travelKmLeft -= todayKm;
            Calendar.AddMinutes(state.time, (int)(24 * 60 * frac));
            DailyNeeds(mode, r, next, frac);
            if (player.dead || gameOver) return TravelStatus.Stopped;
            // zdarzenia
            if (RollEncounter(r, mode, next, frac)) return TravelStatus.Event;
            DiscoverNearby(r);
            if (state.travelKmLeft <= 0.01f)
            {
                state.worldNode = next;
                state.travelPath.RemoveAt(0);
                state.travelKmLeft = -1;
                Loc(next).discovered = true;
                if (state.travelPath.Count == 0)
                {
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
            switch (mode) { case "foot": return "pieszo"; case "horse": return "konno"; case "wagon": return "wozem"; case "boat": return "łodzią"; case "ship": return "statkiem"; }
            return mode;
        }

        void DailyNeeds(string mode, RouteDef r, string next, float frac)
        {
            var pc = state.pc;
            bool included = db.travelModes.TryGetValue(mode, out var md) && md.rationsIncluded;
            travelFoodAcc += frac;
            if (travelFoodAcc >= 1)
            {
                travelFoodAcc -= 1;
                if (!included)
                {
                    if (RemoveItem("ration", 1)) pc.food = Math.Max(pc.food, 70);
                    else if (!EatAnyFood())
                    {
                        pc.food = Math.Max(0, pc.food - 45);
                        Msg("Brak prowiantu – głodujesz.", MsgType.Bad);
                        if (pc.food <= 0) { pc.hp -= Math.Max(3, stats.MaxHp / 8); Msg("Głód wyniszcza twoje ciało.", MsgType.Bad); }
                    }
                }
                else pc.food = Math.Max(pc.food, 70);
                if (mode == "horse" && (Calendar.IsWinter(state.time) || db.Location(next)?.biome == "desert"))
                {
                    if (!RemoveItem("horse_feed", 1)) Msg("Koń nie ma obroku – słabnie i zwalnia.", MsgType.Bad);
                }
                // mróz
                var nb = db.Location(next)?.biome ?? "";
                if (Calendar.IsWinter(state.time) && (r.type == "pass" || nb == "mountains" || nb == "tundra" || nb == "snow") && stats.Resist("ice") < 0.15f && !included && mode != "wagon")
                { int d = Math.Max(3, stats.MaxHp / 10); pc.hp -= d; Msg("Mróz Orillana kąsa cię w nocy (−" + d + " PŻ). Ciepły płaszcz by pomógł.", MsgType.Bad); }
                // upał i pustynia
                if ((nb == "desert") && Calendar.SeasonGodId(state.time) == "tigarus" && !included)
                {
                    if (!RemoveItem("water", 1)) { int d = Math.Max(3, stats.MaxHp / 10); pc.hp -= d; Msg("Żar Tigarusa i brak wody (−" + d + " PŻ).", MsgType.Bad); }
                }
                // nocleg – regeneracja
                pc.fatigue = 25;
                pc.hp = Math.Min(stats.MaxHp, pc.hp + stats.MaxHp / 5);
                pc.energy = stats.MaxEnergy;
                foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 12);
                player.statuses.RemoveAll(s => s.turns < 9999 && s.id != "weakened");
                if (player.Has("weakened")) RemoveStatus(player, "weakened");
                TrainSkill("survival", mode == "foot" ? 0.8f : 0.3f);
                OnNewDay();
                if (pc.hp <= 0) { pc.hp = 0; deathCause = "trudy podróży"; KillPlayer(null); }
                stats.Recalc();
            }
        }
        float travelFoodAcc;

        bool EatAnyFood()
        {
            foreach (var s in state.pc.inventory.ToArray())
            {
                var d = db.Item(s.id);
                if (d != null && d.type == "food" && d.use != null && d.use.food >= 15)
                {
                    RemoveItem(s.id, 1);
                    state.pc.food = Math.Min(100, Math.Max(state.pc.food, 40) + d.use.food / 2);
                    Msg("Zjadasz: " + d.name + ".", MsgType.Info);
                    return true;
                }
            }
            return false;
        }

        void DiscoverNearby(RouteDef r)
        {
            float sx, sy; TravelPosition(out sx, out sy);
            foreach (var l in db.locations.Values)
            {
                if (!l.hidden || Loc(l.id).discovered) continue;
                if (!string.IsNullOrEmpty(l.reqFlag) && Var(l.reqFlag) == 0) continue;
                float d = Dist(sx, sy, l.x, l.y);
                if (d < 90 && rng.Chance(0.15 + stats.Skill("survival") / 300f + stats.Attr("percepcja") / 60f))
                {
                    Loc(l.id).discovered = true;
                    Msg("Zbaczając ze szlaku, dostrzegasz: " + l.name + ". Miejsce trafia na twoją mapę.", MsgType.Quest);
                    GainXp(15, "odkrycie");
                }
            }
        }

        bool RollEncounter(RouteDef r, string mode, string next, float frac)
        {
            float chance = r.danger * frac;
            if (db.travelModes.TryGetValue(mode, out var md)) chance *= md.encounterMult;
            chance *= 1 - stats.Skill("survival") / 300f - stats.Mod("ambush_avoid");
            if (Calendar.IsWinter(state.time)) chance *= 0.8f;
            if (state.pc.heresy >= 40) chance += 0.1f;
            if (!rng.Chance(chance)) return false;
            var from = db.Location(state.worldNode);
            var to = db.Location(next);
            string biome = rng.Chance(0.5) ? (from?.biome ?? "plains") : (to?.biome ?? "plains");
            string kingdom = to?.kingdom ?? from?.kingdom;
            var weights = new Dictionary<string, float>();
            foreach (var e in db.encounters.Values)
            {
                if (e.biomes.Count > 0 && !e.biomes.Contains(biome)) continue;
                if (e.routeTypes.Count > 0 && !e.routeTypes.Contains(r.type)) continue;
                if (e.kingdoms.Count > 0 && (kingdom == null || !e.kingdoms.Contains(kingdom))) continue;
                if (e.seasonMonths.Count > 0 && !e.seasonMonths.Contains(Calendar.Month(state.time))) continue;
                if (e.minDanger > (int)(r.danger * 10)) continue;
                if (!string.IsNullOrEmpty(e.reqFlag) && !CheckCond(e.reqFlag)) continue;
                float w = e.weight;
                if (e.id == "inquisitors") w = state.pc.heresy >= 40 ? 6 : 0;
                if (w > 0) weights[e.id] = w;
            }
            string id = rng.Weighted(weights);
            if (id == null) return false;
            var enc = db.encounters[id];
            pendingEvent = new TravelEventInfo { title = enc.name, text = Substitute(enc.text), enc = enc, biome = biome };
            if (enc.options.Count > 0) pendingEvent.options.AddRange(enc.options);
            else
            {
                switch (enc.type)
                {
                    case "fight":
                    case "ambush":
                        pendingEvent.options.Add(new DialogueOption { text = "Walcz!", act = "fight" });
                        if (enc.type != "ambush") pendingEvent.options.Add(new DialogueOption { text = "Spróbuj ominąć (Przetrwanie)", act = "evade" });
                        break;
                    case "merchant":
                        pendingEvent.options.Add(new DialogueOption { text = "Pohandluj", act = "shop:travel_merchant" });
                        pendingEvent.options.Add(new DialogueOption { text = "Ruszaj dalej", act = "continue" });
                        break;
                    default:
                        pendingEvent.options.Add(new DialogueOption { text = "Ruszaj dalej", act = "continue" });
                        break;
                }
            }
            // natychmiastowe efekty zdarzeń bez wyboru
            if (enc.type == "find" || enc.type == "weather" || enc.type == "rumor" || enc.type == "event")
            {
                foreach (var l in enc.loot) if (rng.Chance(l.chance)) AddItem(l.item, rng.Range(l.min, Math.Max(l.min, l.max)), true);
                if (!string.IsNullOrEmpty(enc.script)) RunScript(enc.script, null);
            }
            OnTravelEvent?.Invoke(pendingEvent);
            return true;
        }

        /// <summary>Wybór opcji w zdarzeniu podróży.</summary>
        public void ResolveTravelEvent(int i)
        {
            var ev = pendingEvent;
            if (ev == null || i < 0 || i >= ev.options.Count) return;
            var o = ev.options[i];
            pendingEvent = null;
            string act = o.act ?? "continue";
            foreach (var part in act.Split(';'))
            {
                string a = part.Trim();
                if (a == "fight")
                {
                    int n = rng.Range(ev.enc.minCount, ev.enc.maxCount);
                    StartEncounterBattle(ev.biome, ev.enc.monsters, n, ev.enc.name, null);
                    return;
                }
                if (a == "evade")
                {
                    int ch = 30 + (int)stats.Skill("survival") / 2 + stats.Attr("percepcja") * 3 + (int)stats.Skill("stealth") / 3;
                    if (rng.Next(100) < ch) { Msg("Udaje ci się ominąć zagrożenie bocznymi ścieżkami.", MsgType.Good); TrainSkill("survival", 1f); }
                    else { Msg("Nie udało się – zauważyli cię!", MsgType.Bad); int n = rng.Range(ev.enc.minCount, ev.enc.maxCount); StartEncounterBattle(ev.biome, ev.enc.monsters, n, ev.enc.name, null); return; }
                    continue;
                }
                if (a == "continue" || a.Length == 0) continue;
                if (a.StartsWith("shop:")) { OnOpenShop?.Invoke(a.Substring(5), null); continue; }
                if (a.StartsWith("pay:"))
                {
                    int g = int.Parse(a.Substring(4));
                    if (state.pc.gold >= g) { state.pc.gold -= g; Msg("Płacisz " + g + " " + db.config.currencyShort + ".", MsgType.Info); }
                    else { Msg("Nie masz tyle – dochodzi do walki!", MsgType.Bad); int n = rng.Range(ev.enc.minCount, ev.enc.maxCount); StartEncounterBattle(ev.biome, ev.enc.monsters, n, ev.enc.name, null); return; }
                    continue;
                }
                if (a.StartsWith("check:"))
                {
                    // check:atrybut:próg:akcjaSukces|akcjaPorażka
                    var p = a.Split(new[] { ':' }, 4);
                    int val = Array.IndexOf(GameDB.Attributes, p[1]) >= 0 ? stats.Attr(p[1]) * 10 : (int)stats.Skill(p[1]);
                    int need = int.Parse(p[2]);
                    var outcomes = p.Length > 3 ? p[3].Split('|') : new[] { "", "" };
                    bool ok = val + rng.Range(-15, 15) >= need;
                    Msg(ok ? "Udało się!" : "Nie udało się.", ok ? MsgType.Good : MsgType.Bad);
                    string res = ok ? outcomes[0] : (outcomes.Length > 1 ? outcomes[1] : "");
                    if (res == "fight") { int n = rng.Range(ev.enc.minCount, ev.enc.maxCount); StartEncounterBattle(ev.biome, ev.enc.monsters, n, ev.enc.name, null); return; }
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
            Calendar.AddMinutes(state.time, 8 * 60);
            if (!RemoveItem("ration", 1) && !EatAnyFood()) { pc.food = Math.Max(0, pc.food - 25); Msg("Zasypiasz głodny.", MsgType.Bad); }
            else pc.food = Math.Max(pc.food, 70);
            pc.fatigue = 10;
            pc.hp = Math.Min(stats.MaxHp, pc.hp + stats.MaxHp / 3);
            pc.energy = stats.MaxEnergy;
            foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 10);
            Msg("Rozbijasz obóz przy drodze i śpisz do świtu.", MsgType.Info);
            var loc = db.Location(state.worldNode);
            if (loc != null && loc.danger > 0 && rng.Chance(0.1 * loc.danger))
            {
                var b = Biome(loc.biome);
                Msg("W nocy coś napada na twój obóz!", MsgType.Bad);
                var mons = loc.monsters.Count > 0 ? loc.monsters : (b.nightMonsters.Count > 0 ? b.nightMonsters : b.monsters);
                if (mons.Count > 0) StartEncounterBattle(loc.biome, mons, rng.Range(1, 3), "Nocny napad", loc.kingdom);
            }
            stats.Recalc();
        }

        BiomeDef Biome(string id) => db.biomes.TryGetValue(id ?? "plains", out var b) ? b : new BiomeDef();
    }
}
