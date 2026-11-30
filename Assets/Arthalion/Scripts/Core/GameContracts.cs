// Arthalion RPG - tablice ogłoszeń: dobór kontraktów do okolicy (potwory i składniki, które naprawdę są w pobliżu),
// bez powtórzeń na jednej tablicy i ze wskazówką, gdzie szukać celu. Kontrakty dopasowane do postaci: od 10. poziomu jedno
// z ogłoszeń jest trudne (silniejsze istoty, więcej sztuk, kilka rodzajów albo nazwany przeciwnik), nagroda i PD rosną
// z liczbą, poziomem i siłą celów, a istoty o 10 i więcej poziomów słabsze od postaci nie trafiają na nowe ogłoszenia.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        /// <summary>Promień „okolicy” tablicy ogłoszeń (km drogą lądową) – stąd biorą się cele polowań i zbieractwa.</summary>
        public const float ContractRadiusKm = 140f;
        /// <summary>Szablon kontraktu dobierany z potworów okolicy (tekst zależny od rodzaju istoty).</summary>
        public const string LocalHuntTemplate = "hunt_local";
        /// <summary>Szablon trudnego polowania (od <see cref="HardContractMinLevel"/>. poziomu) – cele, liczba i tekst dobierane w grze.</summary>
        public const string HardHuntTemplate = "hunt_hard";
        /// <summary>Lista nazwanych przeciwników, za których tablica może wyznaczyć nagrodę (pole targets szablonu).</summary>
        public const string NamedHuntTemplate = "hunt_named";
        /// <summary>Od tego poziomu postaci jedno z trzech nowych ogłoszeń jest trudne (o ile w okolicy są odpowiedni przeciwnicy).</summary>
        public const int HardContractMinLevel = 10;
        /// <summary>Istota o tyle (lub więcej) poziomów słabsza od postaci nie trafia na nowe ogłoszenia.</summary>
        public const int WeakTargetLevelGap = 10;
        /// <summary>Trudny kontrakt: łączna siła celów co najmniej tyle razy większa od siły typowej istoty na poziomie postaci.</summary>
        public const float HardContractStrength = 2.5f;
        /// <summary>Nazwany przeciwnik (boss) liczy się za tyle zwykłych istot jego siły – w nagrodzie, PD i trudności kontraktu.</summary>
        public const float NamedTargetWeight = 4f;
        /// <summary>Cele trudnych kontraktów najwyżej o tyle poziomów silniejsze od postaci.</summary>
        public const int HardTargetLevelAbove = 3;

        /// <summary>Miejsce, gdzie można znaleźć cel kontraktu.</summary>
        public struct ContractSpot
        {
            public string loc;      // id lokacji
            public float km;        // odległość drogą lądową od tablicy
            public float travelDays;
            public bool night;      // pojawia się tylko nocą
            public bool dungeon;    // w podziemiach lokacji
            public bool tower;      // na szczycie wieży lokacji
        }

        readonly Dictionary<string, Dictionary<string, float>> landKmCache = new Dictionary<string, Dictionary<string, float>>();

        /// <summary>Najkrótsze odległości drogą lądową (bez morza) od lokacji do wszystkich innych.</summary>
        public Dictionary<string, float> LandKm(string from)
        {
            if (from == null) return new Dictionary<string, float>();
            if (landKmCache.TryGetValue(from, out var cached)) return cached;
            var dist = new Dictionary<string, float> { [from] = 0 };
            var open = new List<string> { from };
            var closed = new HashSet<string>();
            while (open.Count > 0)
            {
                string cur = open[0];
                foreach (var o in open) if (dist[o] < dist[cur]) cur = o;
                open.Remove(cur);
                if (!closed.Add(cur)) continue;
                foreach (var r in db.routes)
                {
                    if (r.type == "sea" || (r.a != cur && r.b != cur)) continue;
                    string nb = r.a == cur ? r.b : r.a;
                    if (closed.Contains(nb)) continue;
                    float d = dist[cur] + RouteKm(r);
                    if (!dist.TryGetValue(nb, out var old) || d < old) { dist[nb] = d; if (!open.Contains(nb)) open.Add(nb); }
                }
            }
            landKmCache[from] = dist;
            return dist;
        }

        bool LocationKnownForHints(LocationDef l) => l != null && (!l.hidden || Loc(l.id).discovered)
            && (string.IsNullOrEmpty(l.reqFlag) || Var(l.reqFlag) > 0);

        static bool HasWildOutskirts(LocationDef l) => l.type != "city" && l.type != "capital" && l.type != "camp";

        /// <summary>Gdzie spotkasz potwora: powierzchnia lokacji (jej własna lista albo biom), nocą (biom), podziemia.</summary>
        public List<ContractSpot> MonsterSpots(string monster, string from)
        {
            var res = new List<ContractSpot>();
            var km = LandKm(from);
            foreach (var l in db.locations.Values)
            {
                if (!LocationKnownForHints(l) || !km.TryGetValue(l.id, out var d)) continue;
                var b = db.biomes.TryGetValue(l.biome ?? "plains", out var bb) ? bb : null;
                var surface = l.monsters.Count > 0 ? l.monsters : b?.monsters;
                if (l.moonSpawns.ContainsKey(monster) && (monster != ThoughtThiefId || ThoughtThiefHuntsUnlocked))
                    res.Add(new ContractSpot { loc = l.id, km = d, night = true });
                else if (!MapGenerator.UsesMoonSpawns(monster) && l.type != "city" && l.type != "capital" && surface != null && surface.ContainsKey(monster))
                    res.Add(new ContractSpot { loc = l.id, km = d, night = db.Monster(monster)?.nightOnly == true });
                else if (!MapGenerator.UsesMoonSpawns(monster) && HasWildOutskirts(l) && b != null && b.nightMonsters.ContainsKey(monster))
                    res.Add(new ContractSpot { loc = l.id, km = d, night = true });
                if (l.dungeon != null && MapGenerator.SpawnLimit(l.id, 1, monster) > 0 && l.dungeon.monsters.ContainsKey(monster) && (string.IsNullOrEmpty(l.dungeon.reqFlag) || Var(l.dungeon.reqFlag) > 0))
                    res.Add(new ContractSpot { loc = l.id, km = d, dungeon = true });
            }
            res.Sort((x, y) => x.km.CompareTo(y.km));
            return res;
        }

        /// <summary>Gdzie zdobędziesz przedmiot: rośliny, które go dają (lokacja z ich biomem), albo potwory, z których wypada.</summary>
        public List<ContractSpot> ItemSpots(string item, string from, out string via)
        {
            var res = new List<ContractSpot>();
            via = null;
            var km = LandKm(from);
            foreach (var p in db.plants.Values)
            {
                if (!p.yields.Exists(y => y.item == item) || p.underground) continue;
                foreach (var l in db.locations.Values)
                {
                    if (!LocationKnownForHints(l) || !HasWildOutskirts(l) || !km.TryGetValue(l.id, out var d)) continue;
                    bool grows = p.locations.Count > 0 ? p.locations.Contains(l.id) : p.biomes.Contains(l.biome) || l.plants.Contains(p.id);
                    if (grows) res.Add(new ContractSpot { loc = l.id, km = d });
                }
                via = "plant";
            }
            if (res.Count == 0)
            {
                var names = new List<(float km, string name)>();
                foreach (var m in db.monsters.Values)
                {
                    if (!m.loot.Exists(x => x.item == item) || !HuntableForContract(m, 99) || !ContractTargetLevelOk(m)) continue;
                    var ms = MonsterSpots(m.id, from);
                    if (ms.Count == 0) continue;
                    res.AddRange(ms);
                    names.Add((ms[0].km, m.name));
                }
                names.Sort((a, b) => a.km.CompareTo(b.km));
                if (names.Count > 0) via = string.Join(", ", names.Take(3).Select(x => x.name));
            }
            // jedno miejsce raz (najbliższe wystąpienie)
            var best = new Dictionary<string, ContractSpot>();
            foreach (var s in res) if (!best.TryGetValue(s.loc, out var o) || s.km < o.km) best[s.loc] = s;
            var list = best.Values.ToList();
            list.Sort((x, y) => x.km.CompareTo(y.km));
            return list;
        }

        /// <summary>Czy na istotę można dać zlecenie (bez zwierząt płochliwych, świętych, łagodnych olbrzymów i bossów).</summary>
        public static bool HuntableForContract(MonsterDef m, int maxLevel)
        {
            if (m == null || m.level > maxLevel) return false;
            if (m.ai == "critter" || m.ai == "passive" || m.ai == "neutral") return false;
            foreach (var t in new[] { "boss", "unique", "sacred", "dragon", "summon", "critter" }) if (m.tags.Contains(t)) return false;
            return true;
        }

        /// <summary>„Gdzie szukać: Wilcze Bory (ok. 30 km), Kamienne Ostępy – podziemia (ok. 60 km, nocą)”.</summary>
        public string SpotsHint(List<ContractSpot> spots, string from, int max = 3)
        {
            var parts = new List<string>();
            var seen = new HashSet<string>();
            foreach (var s in spots)
            {
                if (parts.Count >= max) break;
                if (!seen.Add(s.loc + (s.dungeon ? "/d" : s.tower ? "/t" : ""))) continue;
                string name = s.loc == from ? (s.dungeon ? "podziemia tutaj" : s.tower ? "wieża tutaj" : "okolice osady")
                    : LocName(s.loc) + (s.dungeon ? " – podziemia" : s.tower ? " – wieża" : "");
                var extra = new List<string>();
                if (s.loc != from) extra.Add("ok. " + (int)(Math.Round(s.km / 5f) * 5) + " km");
                if (s.night) extra.Add("nocą");
                parts.Add(extra.Count > 0 ? name + " (" + string.Join(", ", extra) + ")" : name);
            }
            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        static string ContractKey(ContractState c) => c.type + ":" + (c.type == "deliver" ? c.destLocation : c.target);

        /// <summary>Klucze celów kontraktu (przy kilku rodzajach istot – każdy osobno): żaden cel nie wisi na tablicy dwa razy.</summary>
        static IEnumerable<string> ContractKeys(ContractState c)
        {
            yield return ContractKey(c);
            if (c.goals != null) foreach (var g in c.goals) yield return c.type + ":" + g.target;
        }

        /// <summary>Kontrakt na tablicy: każdy szablon raz (poza polowaniami z okolicy), żaden cel dwa razy.</summary>
        void GenerateContracts(string locId, int n)
        {
            var ld = db.Location(locId);
            if (ld == null) return;
            var r = new Rng(state.seed + Rng.Hash(locId) + state.time.day / 7 * 101);
            var usedKeys = new HashSet<string>();
            var usedTemplates = new HashSet<string>();
            foreach (var c in state.contracts)
                if (c.giverLocation == locId && !c.done && (c.accepted || c.deadlineDay >= state.time.day))
                { foreach (var k in ContractKeys(c)) usedKeys.Add(k); if (c.template != LocalHuntTemplate) usedTemplates.Add(c.template); }

            var landPlans = new Dictionary<string, TravelPlan>();
            TravelPlan LandPlan(string destination)
            {
                if (!landPlans.TryGetValue(destination, out var plan))
                {
                    plan = destination == locId ? new TravelPlan() : PlanTravelFrom(locId, destination, "foot", "land", standardPace: true);
                    landPlans.Add(destination, plan);
                }
                return plan;
            }

            // okolica tablicy; w odludnych miejscach (mało celów) szersza i z trochę mocniejszymi istotami
            var cands = ContractCandidates(ld, ContractRadiusKm, state.pc.level + 2, LandPlan);
            if (cands.Count(cd => cd.t.type != "deliver") < n + 2) cands = ContractCandidates(ld, ContractRadiusKm * 2, state.pc.level + 4, LandPlan);

            // od 10. poziomu jedno z nowych ogłoszeń jest trudne – o ile w okolicy są odpowiednio silni przeciwnicy
            // (osobne losowanie, więc reszta tablicy dobiera się jak dotąd)
            if (n > 0 && state.pc.level >= HardContractMinLevel)
            {
                var hr = new Rng(state.seed + Rng.Hash(locId + "|hard") + state.time.day / 7 * 101);
                var hard = MakeHardContract(ld, hr, usedKeys, LandPlan);
                if (hard != null)
                {
                    foreach (var k in ContractKeys(hard)) usedKeys.Add(k);
                    state.contracts.Add(hard);
                    n--;
                }
            }

            for (int i = 0; i < n; i++)
            {
                var pool = cands.Where(cd => !usedKeys.Contains(cd.t.type + ":" + (cd.target ?? "")) && (cd.t.id == LocalHuntTemplate || !usedTemplates.Contains(cd.t.id))).ToList();
                if (pool.Count == 0) break;
                float total = pool.Sum(cd => cd.w), roll = r.Float() * total;
                var pick = pool[pool.Count - 1];
                foreach (var cd in pool) { roll -= cd.w; if (roll <= 0) { pick = cd; break; } }
                var c = MakeContract(pick.t, pick.target, pick.spots, pick.via, ld, r, usedKeys, LandPlan);
                if (c == null) { cands.Remove(pick); i--; continue; }
                usedKeys.Add(ContractKey(c));
                if (pick.t.id != LocalHuntTemplate) usedTemplates.Add(pick.t.id);
                state.contracts.Add(c);
            }
        }

        /// <summary>Miejsca osiągalne pieszo lądem w promieniu (bez zamkniętych przełęczy), z czasem drogi; najbliższe pierwsze.</summary>
        static List<ContractSpot> ReachableSpots(List<ContractSpot> candidates, float radius, Func<string, TravelPlan> landPlan)
        {
            var list = new List<ContractSpot>();
            foreach (var spot in candidates)
            {
                if (spot.km > radius) continue;
                var plan = landPlan(spot.loc);
                if (plan.error != null || plan.km > radius) continue;
                var reachable = spot;
                reachable.km = plan.km;
                reachable.travelDays = plan.days;
                list.Add(reachable);
            }
            return list.OrderBy(s => s.travelDays).ToList();
        }

        List<(ContractTemplate t, string target, float w, List<ContractSpot> spots, string via)> ContractCandidates(LocationDef ld, float radius, int maxLevel, Func<string, TravelPlan> landPlan)
        {
            List<ContractSpot> ReachableSpots(List<ContractSpot> candidates) => Game.ReachableSpots(candidates, radius, landPlan);

            var cands = new List<(ContractTemplate t, string target, float w, List<ContractSpot> spots, string via)>();
            var handTargets = new HashSet<string>();
            foreach (var t in db.contracts.Values)
            {
                if (t.id == LocalHuntTemplate || t.id == HardHuntTemplate || t.id == NamedHuntTemplate) continue;
                if (t.kingdoms.Count > 0 && !t.kingdoms.Contains(ld.kingdom)) continue;
                if (t.minLevel > state.pc.level + 2) continue;
                if (t.type == "hunt") foreach (var m in t.targets) handTargets.Add(m);
                if (t.type == "deliver") { cands.Add((t, null, 1f, null, null)); continue; }
                var ok = new List<(string, List<ContractSpot>, string)>();
                foreach (var target in t.targets)
                {
                    // istoty o 10 i więcej poziomów słabsze od postaci – już nie na tablicę
                    if (t.type == "hunt" && !ContractTargetLevelOk(db.Monster(target))) continue;
                    string via = null;
                    var spots = t.type == "hunt" ? MonsterSpots(target, ld.id) : ItemSpots(target, ld.id, out via);
                    spots = ReachableSpots(spots);
                    if (spots.Count > 0) ok.Add((target, spots, via));
                }
                foreach (var (target, spots, via) in ok) cands.Add((t, target, 1f / ok.Count, spots, via));
            }
            // polowania na istoty z okolicy – źródło różnorodności (łącznie waga 2)
            if (db.contracts.TryGetValue(LocalHuntTemplate, out var lt))
            {
                var local = new List<(string, List<ContractSpot>)>();
                foreach (var m in db.monsters.Values)
                {
                    if (handTargets.Contains(m.id) || !HuntableForContract(m, maxLevel) || !ContractTargetLevelOk(m)) continue;
                    var spots = ReachableSpots(MonsterSpots(m.id, ld.id));
                    if (spots.Count > 0) local.Add((m.id, spots));
                }
                foreach (var (mid, spots) in local) cands.Add((lt, mid, 2f / local.Count, spots, null));
            }

            return cands;
        }

        ContractState MakeContract(ContractTemplate t, string target, List<ContractSpot> spots, string via, LocationDef ld, Rng r, HashSet<string> usedKeys, Func<string, TravelPlan> landPlan)
        {
            var c = new ContractState { id = "c" + (++state.contractCounter), template = t.id, type = t.type, giverLocation = ld.id, xp = t.xp };
            c.count = r.Range(t.minCount, t.maxCount);
            string title = t.title, text = t.text;
            if (t.type == "deliver")
            {
                var dests = new List<string>();
                foreach (var l in db.locations.Values)
                    if (l.id != ld.id && (l.type == "village" || l.type == "town" || l.type == "city" || l.type == "capital" || l.type == "port") && !l.hidden
                        && Math.Abs(l.x - ld.x) + Math.Abs(l.y - ld.y) < 900 && !usedKeys.Contains("deliver:" + l.id)) dests.Add(l.id);
                TravelPlan plan = null;
                while (dests.Count > 0)
                {
                    string destination = r.Pick(dests);
                    plan = landPlan(destination);
                    var fastest = PlanTravelFrom(ld.id, destination, "foot", "fast", standardPace: true);
                    if (fastest.error == null && (plan.error != null || plan.days > fastest.days + 5)) plan = fastest;
                    if (plan.error == null) { c.destLocation = destination; break; }
                    dests.Remove(destination);
                }
                if (c.destLocation == null) return null;
                c.target = c.destLocation; c.count = 1;
                PickRecipient(c);
                float dist = (Math.Abs(db.locations[c.destLocation].x - ld.x) + Math.Abs(db.locations[c.destLocation].y - ld.y)) * db.config.kmPerPixel;
                c.reward = (int)(t.rewardPer + dist * 0.25f);
                c.completionDays = Math.Max(8 + (int)(dist / 20), (int)Math.Ceiling(plan.days + 3));
                if (plan.legs.Any(leg => leg.mode == "ship" || leg.mode == "boat")) c.hint = "Termin dostawy uwzględnia rejs.";
            }
            else
            {
                c.target = target;
                if (t.id == LocalHuntTemplate)
                {
                    var md = db.Monster(target);
                    bool pack = md.tags.Contains("pack");
                    c.count = md.level >= 7 || md.tags.Contains("solitary") ? r.Range(1, 2) : pack ? r.Range(3, 5) : r.Range(2, 3);
                    ScaleHuntReward(c);
                    LocalHuntText(md, r, out title, out text);
                }
                else
                {
                    c.reward = t.rewardPer * c.count;
                    // PD szablonu dotyczą przeciętnej liczby sztuk – więcej celów, więcej PD
                    if (t.type == "hunt") c.xp = Math.Max(1, (int)Math.Round(t.xp * c.count / ((t.minCount + t.maxCount) / 2f)));
                }
                var hintedSpots = spots.GroupBy(s => (s.loc, s.dungeon)).Select(group => group.First()).Take(3).ToList();
                int workDays = 9;
                if (via == "plant") workDays = c.count <= 5 ? 4 : 6;
                else if (c.type == "hunt" && c.count < 4) workDays = 6;
                float totalDays = hintedSpots.Min(s => 2 * s.travelDays + workDays + (s.night ? 1 : 0) + (s.dungeon ? 2 : 0));
                c.completionDays = Math.Max(14, (int)Math.Ceiling(totalDays));
                c.hintLocs = hintedSpots.Select(s => s.loc).Distinct().ToList();
                string where = SpotsHint(hintedSpots, ld.id);
                c.hint = t.type == "hunt" ? "Gdzie szukać: " + where + "."
                    : via == "plant" || via == null ? "Gdzie rośnie: " + where + "."
                    : "Zdobędziesz z: " + via + ". Gdzie szukać: " + where + ".";
            }
            c.deadlineDay = state.time.day + c.completionDays;
            c.title = Substitute(title.Replace("{target}", TargetName(c)).Replace("{count}", c.count.ToString()).Replace("{dest}", LocName(c.destLocation)));
            c.text = Substitute(text.Replace("{target}", TargetName(c)).Replace("{count}", c.count.ToString()).Replace("{dest}", LocName(c.destLocation)).Replace("{reward}", Money(c.reward))
                .Replace("{recipient}", c.recipientName != null ? RecipientLabel(c) : LocName(c.destLocation)));
            return c;
        }

        /// <summary>Tytuł i treść ogłoszenia o istocie z okolicy – zależnie od jej rodzaju.</summary>
        void LocalHuntText(MonsterDef md, Rng r, out string title, out string text)
        {
            string kind = MonsterKind(md);
            string[][] opts;
            switch (kind)
            {
                case "nieumarły":
                    opts = new[] { new[] { "Umarli w okolicy: {target}", "Straż prosi o pomoc przy umarłych, którzy podchodzą pod osadę. {target} – do zniszczenia: {count}. Zapłata: {reward}." },
                                   new[] { "Spokój zmarłym", "Kapłan płaci za odesłanie umarłych do grobów. {target} – sztuk: {count}. Ofiara świątyni: {reward}." } };
                    break;
                case "rozbójnik": case "istota rozumna": case "kultysta":
                    opts = new[] { new[] { "Napaści w okolicy: {target}", "Kupcy skarżą się na napaści. {target} – do rozbicia: {count}. Nagroda: {reward}." },
                                   new[] { "Nagroda za głowy", "Rada osady wyznaczyła nagrodę. {target} – sztuk: {count}. Wypłata: {reward}." } };
                    break;
                case "zwierzę":
                    opts = new[] { new[] { "Łowy: {target}", "Myśliwi płacą za przetrzebienie okolicy. {target} – do ubicia: {count}. Nagroda: {reward}." },
                                   new[] { "Szkody w okolicy: {target}", "Ludzie skarżą się na szkody w polach i zagrodach. {target} – sztuk: {count}. Płacimy {reward}." } };
                    break;
                default:
                    opts = new[] { new[] { "Bestia w okolicy: {target}", "Ludzie boją się wychodzić za osadę. {target} – do ubicia: {count}. Nagroda: {reward}." },
                                   new[] { "Zlecenie: {target}", "Za ubicie istot, które nękają okolicę, płacimy {reward}. {target} – sztuk: {count}." } };
                    break;
            }
            var o = opts[r.Next(opts.Length)];
            title = o[0]; text = o[1];
        }

        // ================================================================= kontrakty dopasowane do postaci
        /// <summary>Istota nie jest za słaba na nowe ogłoszenie: mniej niż <see cref="WeakTargetLevelGap"/> poziomów poniżej postaci.</summary>
        public bool ContractTargetLevelOk(MonsterDef m) => m != null && state.pc.level - m.level < WeakTargetLevelGap;

        /// <summary>PD za typową istotę danego poziomu (dopasowanie do PD z bestiariusza: poz. 2 ≈ 13, 6 ≈ 69, 10 ≈ 181).</summary>
        public static float TypicalKillXp(int level) => 6 + 1.75f * level * level;

        /// <summary>Siła istoty względem typowej istoty jej poziomu (PD z bestiariusza), w granicach 0,75–1,6.</summary>
        static float MonsterStrength(MonsterDef m) => Math.Max(0.75f, Math.Min(1.6f, m.xp / TypicalKillXp(Math.Max(1, m.level))));

        /// <summary>Zapłata za jedną sztukę: rośnie z poziomem (6 + 5 × poziom) i siłą istoty.</summary>
        public static int KillBounty(MonsterDef m) => Math.Max(1, (int)Math.Round((6 + 5 * m.level) * MonsterStrength(m)));

        /// <summary>Kilka rodzajów przeciwników w jednym kontrakcie: +15% nagrody, PD i trudności za każdy kolejny.</summary>
        static float MixBonus(int kinds) => 1 + 0.15f * Math.Max(0, kinds - 1);

        /// <summary>Nazwany przeciwnik z listy szablonu <c>hunt_named</c>.</summary>
        public bool IsNamedTarget(string monster)
            => db.contracts.TryGetValue(NamedHuntTemplate, out var t) && t.targets.Contains(monster);

        /// <summary>Cele kontraktu łowieckiego: lista celów albo (zwykle) jeden cel z target/count/progress.</summary>
        public List<ContractGoal> HuntGoals(ContractState c)
        {
            if (c.goals != null && c.goals.Count > 0) return c.goals;
            return new List<ContractGoal> { new ContractGoal { target = c.target, count = c.count, progress = c.progress } };
        }

        /// <summary>Łączna siła celów (PD z bestiariusza × liczba, nazwany ×4, premia za kilka rodzajów) – miara trudności kontraktu.</summary>
        public float HuntPower(List<ContractGoal> goals)
        {
            float power = 0;
            foreach (var g in goals)
            {
                var md = db.Monster(g.target);
                if (md != null) power += g.count * md.xp * (IsNamedTarget(g.target) ? NamedTargetWeight : 1);
            }
            return power * MixBonus(goals.Count);
        }

        /// <summary>Czy kontrakt jest trudny dla postaci na tym poziomie (łączna siła celów ≥ 2,5 typowej istoty jej poziomu).</summary>
        public bool IsHardFor(List<ContractGoal> goals, int pcLevel) => HuntPower(goals) >= HardContractStrength * TypicalKillXp(pcLevel);

        /// <summary>Nagroda i PD z liczby, poziomu i siły celów: zapłata za sztukę (<see cref="KillBounty"/>, nazwany ×4)
        /// i PD 10 + 0,6 × siła celów; przy kilku rodzajach obie z premią.</summary>
        void ScaleHuntReward(ContractState c)
        {
            var goals = HuntGoals(c);
            float gold = 0;
            foreach (var g in goals)
            {
                var md = db.Monster(g.target);
                if (md != null) gold += g.count * KillBounty(md) * (IsNamedTarget(g.target) ? NamedTargetWeight : 1);
            }
            c.reward = Math.Max(1, (int)Math.Round(gold * MixBonus(goals.Count)));
            c.xp = (int)Math.Round(10 + 0.6f * HuntPower(goals));
        }

        /// <summary>Zabita istota w przyjętym kontrakcie łowieckim: zwiększa postęp swojego celu (najwyżej do jego liczby).</summary>
        bool CountContractKill(ContractState c, string monster)
        {
            if (c.goals != null && c.goals.Count > 0)
            {
                var g = c.goals.Find(x => x.target == monster && x.progress < x.count);
                if (g == null) return false;
                g.progress++;
                c.progress = c.goals.Sum(x => Math.Min(x.progress, x.count));
                return true;
            }
            if (c.target != monster || c.progress >= c.count) return false;
            c.progress++;
            return true;
        }

        /// <summary>„Postęp: 2/3” albo przy kilku rodzajach „Postęp: Ghul 2/3, Upiór 0/2”; zbieractwo – „Masz: 1/4”.</summary>
        public string ContractProgressText(ContractState c)
        {
            if (c.type == "gather") return "Masz: " + CountItem(c.target) + "/" + c.count;
            if (c.type == "hunt" && c.goals != null && c.goals.Count > 1)
                return "Postęp: " + string.Join(", ", c.goals.Select(g => (db.Monster(g.target)?.name ?? g.target) + " " + Math.Min(g.progress, g.count) + "/" + g.count));
            return "Postęp: " + c.progress + "/" + c.count;
        }

        /// <summary>Czy ogłoszenie nadal da się wykonać: nazwany cel (nieodradzający się) wciąż żyje w którymś ze swoich miejsc.</summary>
        public bool ContractStillPossible(ContractState c)
        {
            if (c.type != "hunt") return true;
            foreach (var g in HuntGoals(c))
                if (g.progress < g.count && IsNamedTarget(g.target) && NamedSpots(g.target, c.giverLocation).Count == 0) return false;
            return true;
        }

        /// <summary>Czy nazwany przeciwnik nadaje się na ogłoszenie: wrogi (nie rozmówca, nie smok), poziom w zasięgu postaci.</summary>
        bool NamedFoeOk(MonsterDef m, int maxLevel)
        {
            if (m == null || m.level > maxLevel || !ContractTargetLevelOk(m) || !string.IsNullOrEmpty(m.dialogue)) return false;
            if (m.ai == "critter" || m.ai == "passive" || m.ai == "neutral") return false;
            return !m.tags.Contains("dragon") && !m.tags.Contains("sacred") && !m.tags.Contains("summon");
        }

        /// <summary>Stałe miejsca nazwanego przeciwnika: powierzchnia (lista bosses), dno podziemi, szczyt wieży – z numerem punktu odrodzenia.</summary>
        IEnumerable<(LocationDef l, int depth, int spawnId, bool dungeon, bool tower)> NamedHomes(string monster)
        {
            foreach (var l in db.locations.Values)
            {
                for (int i = 0; i < l.bosses.Count; i++)
                    if (l.bosses[i] == monster) yield return (l, 0, 8000 + i, false, false);
                // Jondur: wódz w obozie morgrasów (rozejm, zdrada) – poza tablicami ogłoszeń
                if (l.dungeon != null && l.dungeon.boss == monster && l.id != "jondur")
                    yield return (l, l.dungeon.levels, 9000 + l.dungeon.levels, true, false);
                if (l.tower != null && l.tower.boss == monster)
                {
                    int depth = l.UndergroundLevels + l.tower.levels;
                    yield return (l, depth, monster == "great_vulture" ? MapGenerator.VultureSpawnId : 9000 + depth, false, true);
                }
            }
        }

        /// <summary>Punkt odrodzenia już pokonany na stałe (bossowie i istoty unikalne nie wracają).</summary>
        bool SpawnGoneForGood(string loc, int depth, int spawnId)
        {
            if (!state.locations.TryGetValue(loc, out var ls) || !ls.levels.TryGetValue(depth.ToString(), out var lv)) return false;
            if (!lv.deadSpawns.Contains(spawnId)) return false;
            return !lv.respawnDay.TryGetValue(spawnId, out var day) || day == int.MaxValue;
        }

        /// <summary>Gdzie czeka żywy nazwany przeciwnik (miejsca znane postaci i dostępne): bez pokonanych na stałe;
        /// gdy ma w świecie jedno miejsce, a już zginął (zabójstwo, flaga śmierci) – nigdzie.</summary>
        public List<ContractSpot> NamedSpots(string monster, string from)
        {
            var res = new List<ContractSpot>();
            var md = db.Monster(monster);
            if (md == null) return res;
            var homes = NamedHomes(monster).ToList();
            string deathFlag = md.deathScript != null && md.deathScript.StartsWith("flag:") ? md.deathScript.Substring(5).Split(';')[0] : null;
            if (homes.Count == 1 && (U.GetOr(state.pc.killsByType, monster) > 0 || (deathFlag != null && Var(deathFlag) > 0))) return res;
            var km = LandKm(from);
            foreach (var (l, depth, spawnId, dungeon, tower) in homes)
            {
                if (!LocationKnownForHints(l) || !km.TryGetValue(l.id, out var d)) continue;
                var place = dungeon ? l.dungeon : tower ? l.tower : null;
                if (place != null && !string.IsNullOrEmpty(place.reqFlag) && Var(place.reqFlag) == 0) continue;
                if (SpawnGoneForGood(l.id, depth, spawnId)) continue;
                // Wielki Sęp może zginąć także na ziemi pod wieżą
                if (tower && spawnId == MapGenerator.VultureSpawnId && SpawnGoneForGood(l.id, 0, spawnId)) continue;
                res.Add(new ContractSpot { loc = l.id, km = d, night = md.nightOnly, dungeon = dungeon, tower = tower });
            }
            res.Sort((x, y) => x.km.CompareTo(y.km));
            return res;
        }

        /// <summary>Propozycja trudnego kontraktu: cele (pierwszy – główny), miejsca każdego celu, waga losowania.</summary>
        class HuntPlan
        {
            public List<ContractGoal> goals = new List<ContractGoal>();
            public List<List<ContractSpot>> spots = new List<List<ContractSpot>>();
            public string style;   // single, group, named
            public float w = 1;
        }

        /// <summary>Najwięcej sztuk jednego rodzaju w trudnym kontrakcie: istoty nocne z księżycowej obsady 2, samotniki 3, stada 12, reszta 8.</summary>
        static int HardCountCap(MonsterDef m)
        {
            if (MapGenerator.UsesMoonSpawns(m.id) || m.nightOnly || m.fullMoonOnly) return 2;
            if (m.tags.Contains("solitary") || m.tags.Contains("boss")) return 3;
            return m.tags.Contains("pack") ? 12 : 8;
        }

        static int MinCount(MonsterDef m) => HardCountCap(m) <= 3 ? 1 : 2;

        /// <summary>Ile sztuk naraz zastaniesz w miejscach ze wskazówki (limit odrodzeń lokacji, typowa obsada).</summary>
        static int SpotCapacity(MonsterDef m, List<ContractSpot> spots)
        {
            int typical = HardCountCap(m) <= 3 ? 1 : m.tags.Contains("pack") ? 4 : 2, cap = 0;
            foreach (var s in spots.GroupBy(x => (x.loc, x.dungeon || x.tower)).Select(x => x.First()).Take(3))
                cap += Math.Max(0, Math.Min(typical, MapGenerator.SpawnLimit(s.loc, s.dungeon ? 1 : 0, m.id)));
            return Math.Max(1, cap);
        }

        /// <summary>Wszystkie trudne kontrakty możliwe przy tej tablicy (cele żywe, osiągalne i nie za słabe).</summary>
        List<HuntPlan> HardPlans(LocationDef ld, float radius, HashSet<string> usedKeys, Func<string, TravelPlan> landPlan, Rng r)
        {
            int lvl = state.pc.level;
            float need = HardContractStrength * TypicalKillXp(lvl);
            var plans = new List<HuntPlan>();
            var foes = new List<(MonsterDef m, List<ContractSpot> spots)>();
            foreach (var m in db.monsters.Values.OrderBy(x => x.id, StringComparer.Ordinal))
            {
                if (usedKeys.Contains("hunt:" + m.id) || !HuntableForContract(m, lvl + HardTargetLevelAbove) || !ContractTargetLevelOk(m) || m.xp <= 0) continue;
                var spots = ReachableSpots(MonsterSpots(m.id, ld.id), radius, landPlan);
                if (spots.Count > 0) foes.Add((m, spots));
            }

            // 1) jeden rodzaj – silniejsze istoty albo więcej sztuk
            foreach (var (m, spots) in foes)
            {
                int count = Math.Max(MinCount(m), (int)Math.Ceiling(need / m.xp));
                if (count > HardCountCap(m)) continue;
                var p = new HuntPlan { style = "single" };
                p.goals.Add(new ContractGoal { target = m.id, count = count });
                p.spots.Add(spots);
                plans.Add(p);
            }

            // 2) kilka rodzajów jednego pokroju (umarli, rozbójnicy, zwierzęta…) – bez istot, które dla postaci są tylko tłem
            foreach (var group in foes.Where(f => f.m.level >= lvl - 7).GroupBy(f => MonsterKind(f.m)).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var members = group.ToList();
                if (members.Count < 2) continue;
                r.Shuffle(members);
                members = members.Take(Math.Min(members.Count, r.Range(2, 3))).OrderByDescending(f => f.m.xp).ToList();
                var p = new HuntPlan { style = "group" };
                foreach (var (m, spots) in members) { p.goals.Add(new ContractGoal { target = m.id, count = MinCount(m) }); p.spots.Add(spots); }
                if (FillToStrength(p, need, members.Select(f => Math.Max(MinCount(f.m), HardCountCap(f.m) / 2)).ToList())) plans.Add(p);
            }

            // 3) nazwani przeciwnicy, którzy jeszcze żyją – w razie potrzeby z obstawą (istoty tego samego pokroju z tego samego miejsca)
            if (db.contracts.TryGetValue(NamedHuntTemplate, out var nt))
                foreach (var id in nt.targets)
                {
                    var md = db.Monster(id);
                    if (usedKeys.Contains("hunt:" + id) || !NamedFoeOk(md, lvl + HardTargetLevelAbove)) continue;
                    var spots = ReachableSpots(NamedSpots(id, ld.id), radius, landPlan);
                    if (spots.Count == 0) continue;
                    var p = new HuntPlan { style = "named" };
                    p.goals.Add(new ContractGoal { target = id, count = 1 });
                    p.spots.Add(spots);
                    if (HuntPower(p.goals) < need)
                    {
                        var home = spots[0].loc;
                        string kind = MonsterKind(md);
                        var escort = foes.Where(f => f.m.level >= lvl - 7 && MonsterKind(f.m) == kind && f.spots.Any(s => s.loc == home))
                            .OrderByDescending(f => f.m.xp).ThenBy(f => f.m.id, StringComparer.Ordinal).FirstOrDefault();
                        if (escort.m == null) continue;
                        p.goals.Add(new ContractGoal { target = escort.m.id, count = MinCount(escort.m) });
                        p.spots.Add(escort.spots.Where(s => s.loc == home).ToList());
                        if (!FillToStrength(p, need, new List<int> { 1, HardCountCap(escort.m) })) continue;
                    }
                    plans.Add(p);
                }

            // każdy rodzaj kontraktu ma łącznie tę samą szansę (pojedynczych propozycji zwykle jest najwięcej)
            foreach (var style in plans.GroupBy(p => p.style).ToList())
            {
                int k = style.Count();
                foreach (var p in style) p.w = 1f / k;
            }
            return plans;
        }

        /// <summary>Dokłada sztuk po kolei (najpierw najsłabiej obsadzone cele) aż do wymaganej siły; false – limity nie pozwalają.</summary>
        bool FillToStrength(HuntPlan p, float need, List<int> caps)
        {
            while (HuntPower(p.goals) < need)
            {
                int best = -1;
                for (int i = 0; i < p.goals.Count; i++)
                    if (p.goals[i].count < caps[i] && (best < 0 || p.goals[i].count * caps[best] < p.goals[best].count * caps[i])) best = i;
                if (best < 0) return false;
                p.goals[best].count++;
            }
            return true;
        }

        /// <summary>Trudny kontrakt przy tablicy: najpierw okolica (140 km), na odludziu szerzej; null – brak odpowiednich przeciwników.</summary>
        ContractState MakeHardContract(LocationDef ld, Rng r, HashSet<string> usedKeys, Func<string, TravelPlan> landPlan)
        {
            var plans = HardPlans(ld, ContractRadiusKm, usedKeys, landPlan, r);
            if (plans.Count == 0) plans = HardPlans(ld, ContractRadiusKm * 2, usedKeys, landPlan, r);
            if (plans.Count == 0) return null;
            float roll = r.Float() * plans.Sum(p => p.w);
            var pick = plans[plans.Count - 1];
            foreach (var p in plans) { roll -= p.w; if (roll <= 0) { pick = p; break; } }

            var c = new ContractState { id = "c" + (++state.contractCounter), template = HardHuntTemplate, type = "hunt", giverLocation = ld.id, hard = true };
            c.target = pick.goals[0].target;
            c.count = pick.goals.Sum(g => g.count);
            if (pick.goals.Count > 1) c.goals = pick.goals.Select(g => new ContractGoal { target = g.target, count = g.count }).ToList();
            ScaleHuntReward(c);

            // termin: droga do najdalszego celu i z powrotem, po drodze pozostałe cele, czas na łowy i na odrodzenie się istot
            float far = 0, others = 0, work = 4, respawn = 0;
            var hinted = new List<List<ContractSpot>>();
            for (int i = 0; i < pick.goals.Count; i++)
            {
                var md = db.Monster(pick.goals[i].target);
                var spots = pick.spots[i].GroupBy(s => (s.loc, s.dungeon, s.tower)).Select(g => g.First()).Take(pick.goals.Count > 1 ? 2 : 3).ToList();
                hinted.Add(spots);
                float cost = spots.Min(s => 2 * s.travelDays + (s.night ? 1 : 0) + (s.dungeon || s.tower ? 2 : 0));
                if (cost > far) { others += far / 2; far = cost; } else others += cost / 2;
                int count = pick.goals[i].count;
                work += (float)Math.Ceiling(count / 2f);
                respawn = Math.Max(respawn, 8 * ((int)Math.Ceiling(count / (float)SpotCapacity(md, spots)) - 1));
            }
            c.completionDays = Math.Max(14, (int)Math.Ceiling(far + others + work + respawn));
            c.deadlineDay = state.time.day + c.completionDays;
            c.hintLocs = hinted.SelectMany(s => s.Select(x => x.loc)).Distinct().ToList();
            // wszystkie cele w tych samych miejscach – jedna wskazówka, inaczej osobno dla każdego rodzaju
            var placeSets = hinted.Select(h => string.Join("|", h.Select(x => x.loc + (x.dungeon ? "/d" : x.tower ? "/t" : "")).OrderBy(x => x, StringComparer.Ordinal))).Distinct().Count();
            if (pick.goals.Count == 1 || placeSets == 1) c.hint = "Gdzie szukać: " + SpotsHint(hinted[0], ld.id) + ".";
            else c.hint = "Gdzie szukać: " + string.Join("; ", pick.goals.Select((g, i) => db.Monster(g.target).name + ": " + SpotsHint(hinted[i], ld.id, 2))) + ".";

            string title, text;
            var main = db.Monster(c.target);
            string list = string.Join(", ", pick.goals.Select(g => db.Monster(g.target).name + " ×" + g.count));
            if (pick.style == "named") NamedHuntText(main, pick.goals.Count > 1 ? list.Substring(list.IndexOf(", ") + 2) : null, r, out title, out text);
            else if (pick.goals.Count > 1) GroupHuntText(MonsterKind(main), r, out title, out text);
            else LocalHuntText(main, r, out title, out text);
            string Fill(string s) => s.Replace("{target}", main.name).Replace("{count}", c.count.ToString()).Replace("{list}", list).Replace("{reward}", Money(c.reward));
            c.title = Substitute(Fill(title));
            c.text = Substitute(Fill(text));
            return c;
        }

        /// <summary>Ogłoszenie o kilku rodzajach istot jednego pokroju – tekst zależny od pokroju.</summary>
        void GroupHuntText(string kind, Rng r, out string title, out string text)
        {
            string[][] opts;
            switch (kind)
            {
                case "nieumarły":
                    opts = new[] { new[] { "Umarli w okolicy", "Straż prosi o pomoc – umarli podchodzą pod osadę coraz liczniej. Do zniszczenia: {list}. Zapłata: {reward}." },
                                   new[] { "Spokój zmarłym", "Kapłan płaci za odesłanie umarłych do grobów. Do zniszczenia: {list}. Ofiara świątyni: {reward}." } };
                    break;
                case "rozbójnik": case "istota rozumna": case "kultysta":
                    opts = new[] { new[] { "Bandy na traktach", "Kupcy nie wyjeżdżają bez straży. Rada osady płaci za rozbicie band. Do rozbicia: {list}. Nagroda: {reward}." },
                                   new[] { "Nagroda za głowy", "Rada osady wyznaczyła nagrodę. Do rozbicia: {list}. Wypłata: {reward}." } };
                    break;
                case "zwierzę":
                    opts = new[] { new[] { "Wielkie łowy", "Myśliwi płacą za przetrzebienie okolicy. Do ubicia: {list}. Nagroda: {reward}." },
                                   new[] { "Szkody w okolicy", "Bestie niszczą zagrody i porywają bydło. Do ubicia: {list}. Płacimy {reward}." } };
                    break;
                default:
                    opts = new[] { new[] { "Plaga w okolicy", "Ludzie boją się wychodzić za osadę. Do ubicia: {list}. Nagroda: {reward}." },
                                   new[] { "Zlecenie łowieckie", "Za oczyszczenie okolicy płacimy {reward}. Do ubicia: {list}." } };
                    break;
            }
            var o = opts[r.Next(opts.Length)];
            title = o[0]; text = o[1];
        }

        /// <summary>Ogłoszenie o nazwanym przeciwniku (z ewentualną obstawą).</summary>
        void NamedHuntText(MonsterDef md, string escort, Rng r, out string title, out string text)
        {
            string kind = MonsterKind(md);
            string tail = escort != null ? " Do tego: " + escort + "." : "";
            string[][] opts;
            switch (kind)
            {
                case "rozbójnik": case "istota rozumna": case "kultysta":
                    opts = new[] { new[] { "Nagroda za głowę: {target}", "Rada osady wyznaczyła nagrodę za głowę. Cel: {target}." + tail + " Wypłata: {reward}." },
                                   new[] { "Poszukiwany: {target}", "Przez tego człowieka giną ludzie na traktach. Cel: {target}." + tail + " Nagroda: {reward}." } };
                    break;
                case "nieumarły":
                    opts = new[] { new[] { "Źródło plugastwa: {target}", "Kapłani wskazali źródło zła, które nęka okolicę. Cel: {target}." + tail + " Ofiara świątyni: {reward}." } };
                    break;
                default:
                    opts = new[] { new[] { "Polowanie: {target}", "Ludzie wiedzą, co stoi za ich nieszczęściami. Cel: {target}." + tail + " Nagroda: {reward}." },
                                   new[] { "Zlecenie: {target}", "Ktoś musi wreszcie z tym skończyć. Cel: {target}." + tail + " Płacimy {reward}." } };
                    break;
            }
            var o = opts[r.Next(opts.Length)];
            title = o[0]; text = o[1];
        }

        // ================================================================= dostawy do rąk własnych
        static readonly HashSet<string> NoParcelRoles = new HashSet<string> { "king", "bandit", "cultist" };

        /// <summary>Adresat przesyłki (osobne losowanie z id kontraktu – reszta tablicy bez zmian): czasem ktoś znany w osadzie
        /// (postać nazwana), zwykle mieszkaniec przy swoim fachu – karczmarz, kowal, kapłan, kupiec, strażnik.</summary>
        void PickRecipient(ContractState c)
        {
            var ld = db.Location(c.destLocation);
            if (ld == null) return;
            var r = new Rng(state.seed + Rng.Hash(c.id + "|" + c.destLocation));
            var named = new List<NpcPlacement>();
            var namedRoles = new HashSet<string>();
            foreach (var np in ld.npcs)
            {
                var nd = db.Npc(np.npc);
                string role = np.role ?? nd?.role;
                if (role != null) namedRoles.Add(role);
                if (nd == null || np.count > 1 || nd.id == "courier" || NoParcelRoles.Contains(role ?? "") || !CanPlaceNamedNpc(nd.id, ld)) continue;
                named.Add(np);
            }
            if (named.Count > 0 && r.Chance(0.35))
            {
                var np = r.Pick(named);
                var nd = db.Npc(np.npc);
                c.recipientNpc = nd.id;
                c.recipientName = nd.name;
                c.recipientGender = nd.gender == "f" ? "f" : "m";
                c.recipientRole = np.role ?? nd.role ?? "villager";
                c.recipientRace = np.race ?? nd.race;
                c.recipientTitle = !string.IsNullOrEmpty(nd.title) ? nd.title : NpcActor.RoleName(c.recipientRole, c.recipientGender);
                return;
            }
            AssignGenericRecipient(c, ld, r, null, namedRoles);
        }

        /// <summary>Adresat spośród zwykłych mieszkańców: rola z fachów osady (bez tych, które w osadzie pełni postać nazwana), imię wg rasy i płci.</summary>
        void AssignGenericRecipient(ContractState c, LocationDef ld, Rng r, string role, HashSet<string> namedRoles)
        {
            if (role == null)
            {
                var roles = new List<(string role, float w)> { ("villager", 3f), ("guard", 1f) };
                void Add(string ro, float w, params string[] features)
                {
                    if (namedRoles != null && namedRoles.Contains(ro)) return;
                    if (ld.features.Any(f => features.Any(x => f == x || f.StartsWith(x + ":")))) roles.Add((ro, w));
                }
                Add("innkeeper", 2f, "inn");
                Add("smith", 1.5f, "smith");
                Add("merchant", 1.5f, "market", "shop");
                Add("priest", 1f, "temple");
                Add("alchemist", 1f, "alchemist");
                Add("herbalist", 1f, "herbalist");
                Add("stablemaster", 0.7f, "stable");
                float roll = r.Float() * roles.Sum(x => x.w);
                role = roles[roles.Count - 1].role;
                foreach (var x in roles) { roll -= x.w; if (roll <= 0) { role = x.role; break; } }
            }
            string race = ld.races.Count > 0 ? r.Pick(ld.races) : "human";
            string gender = r.Chance(Looks.FemaleChance(role)) ? "f" : "m";
            c.recipientNpc = null;
            c.recipientName = RandomName(r, race, gender, 0.7);
            c.recipientGender = gender;
            c.recipientRole = role;
            c.recipientRace = race;
            c.recipientTitle = NpcActor.RoleName(role, gender);
        }

        static string LowerFirst(string s) => string.IsNullOrEmpty(s) ? s : char.ToLower(s[0]) + s.Substring(1);

        /// <summary>„Bolko Kmita, karczmarz” – adresat w tekście kontraktu i komunikatach.</summary>
        public string RecipientLabel(ContractState c) => c.recipientName + (string.IsNullOrEmpty(c.recipientTitle) ? "" : ", " + LowerFirst(c.recipientTitle));

        /// <summary>Czy ten mieszkaniec (tu i teraz) jest adresatem przesyłki z kontraktu.</summary>
        public bool IsRecipient(ContractState c, NpcActor n)
        {
            if (n == null || c.type != "deliver" || string.IsNullOrEmpty(c.recipientName)) return false;
            if (state.location != c.destLocation || state.depth != 0 || state.mode != "local") return false;
            return !string.IsNullOrEmpty(c.recipientNpc) ? n.npcId == c.recipientNpc : n.npcId == null && n.name == c.recipientName;
        }

        /// <summary>Przyjęty, niedokończony kontrakt, w którym ten mieszkaniec czeka na przesyłkę.</summary>
        public ContractState DeliveryFor(NpcActor n)
        {
            if (n == null || state?.contracts == null) return null;
            foreach (var c in state.contracts) if (c.accepted && !c.done && IsRecipient(c, n)) return c;
            return null;
        }

        /// <summary>Po zaludnieniu osady: adresat staje się konkretnym mieszkańcem (ten sam przy każdej wizycie – imię, płeć i rasa z kontraktu).
        /// Zwykły adresat to pierwszy wolny mieszkaniec tej roli; gdy takiego nie ma – dochodzi do osady. Postać nazwana, której już tu nie ma
        /// (nie żyje albo odeszła), przekazuje przesyłkę domownikowi.</summary>
        void BindDeliveryRecipients()
        {
            if (level == null || level.depth != 0 || state?.contracts == null) return;
            var ld = db.Location(level.locationId);
            if (ld == null) return;
            var active = state.contracts.Where(c => c.accepted && !c.done && c.type == "deliver" && c.destLocation == level.locationId && !string.IsNullOrEmpty(c.recipientName)).ToList();
            if (active.Count == 0) return;
            var npcs = level.actors.OfType<NpcActor>().Where(n => !n.dead).ToList();
            var taken = new HashSet<NpcActor>();
            var unbound = new List<ContractState>();
            foreach (var c in active)
            {
                if (!string.IsNullOrEmpty(c.recipientNpc))
                {
                    var named = npcs.FirstOrDefault(n => n.npcId == c.recipientNpc);
                    if (named != null) { taken.Add(named); continue; }
                    string old = c.recipientName;
                    bool dead = Var("dead_" + c.recipientNpc) > 0;
                    AssignGenericRecipient(c, ld, new Rng(state.seed + Rng.Hash(c.id + "|kin")), "villager", null);
                    Msg(old + (dead ? " nie żyje" : " opuścił{0} osadę").Replace("{0}", db.Npc(c.recipientNpc)?.gender == "f" ? "a" : "")
                        + ". Przesyłkę przyjmie " + RecipientLabel(c) + ".", MsgType.Quest);
                    c.recipientNpc = null;
                }
                // ten sam mieszkaniec co przy poprzedniej wizycie (zapisany z imieniem)
                var same = npcs.FirstOrDefault(n => n.npcId == null && n.name == c.recipientName && !taken.Contains(n));
                if (same != null) { taken.Add(same); continue; }
                unbound.Add(c);
            }
            foreach (var c in unbound)
            {
                var n = npcs.FirstOrDefault(x => x.npcId == null && x.generic && !x.hostile && x.faction == Faction.Town && x.role == c.recipientRole && !taken.Contains(x));
                if (n == null)
                {
                    P2 p;
                    if (!level.entries.TryGetValue("plaza", out p) && !level.entries.TryGetValue("start", out p) && !level.entries.TryGetValue("gate", out p))
                        p = new P2(level.map.w / 2, level.map.h / 2);
                    n = CreateNpc(null, c.recipientRole, c.recipientRace, p.x, p.y, null, null, null, c.recipientName, true, null, c.recipientGender);
                    if (n == null) continue;
                }
                n.name = c.recipientName;
                n.gender = c.recipientGender == "f" ? "f" : "m";
                if (!string.IsNullOrEmpty(c.recipientRace)) n.race = c.recipientRace;
                taken.Add(n);
            }
        }

        /// <summary>Przekazanie przesyłki adresatowi w rozmowie (akcja <c>deliver:id_kontraktu</c>): zapłata, PD i odpowiedź rozmówcy.</summary>
        void DeliverParcel(string contractId, NpcActor npc)
        {
            var c = state.contracts.Find(x => x.id == contractId);
            if (c == null || !c.accepted || c.done || !IsRecipient(c, npc)) return;
            if (CountItem("parcel") <= 0) { Msg("Nie masz przy sobie przesyłki.", MsgType.Bad); return; }
            RemoveItem("parcel", 1);
            CloseContract(c, state.time.day, ContractOutcome.Completed);
            state.pc.gold += c.reward;
            GainXp(c.xp, "dostawa");
            Msg("Przesyłka doręczona do rąk własnych: " + RecipientLabel(c) + ". Zapłata: " + Money(c.reward) + ".", MsgType.Quest);
            if (dialogue != null) dialogue.reply = DeliveryReply(c);
        }

        static readonly string[] DeliveryReplies =
        {
            "{npc} ogląda pieczęć, waży paczkę w dłoni i kiwa głową. „Cała i sucha. {n:Czekałem|Czekałam} na nią dłużej, niż wypada przyznać.” Odlicza ci {reward}.",
            "„Dla mnie? A tak – {n:spodziewałem|spodziewałam} się jej.” {npc} chowa paczkę, zanim ktokolwiek zdąży się przyjrzeć, i wciska ci w dłoń {reward}.",
            "„Nareszcie. Już {n:myślałem|myślałam}, że przepadła gdzieś na trakcie.” {npc} kreśli znak na kwicie dla nadawcy i płaci ci {reward}.",
            "{npc} sprawdza, czy wosk nie był ruszany, i dopiero wtedy się uśmiecha. „Uczciwa robota. Masz, {reward} – tak jak w ogłoszeniu.”",
        };

        string DeliveryReply(ContractState c)
        {
            string t = DeliveryReplies[(int)((ulong)Rng.Hash(c.id) % (ulong)DeliveryReplies.Length)];
            return t.Replace("{reward}", Money(c.reward));
        }

        /// <summary>Śmierć adresata (z czyjejkolwiek ręki) – przesyłka nie ma już do kogo trafić, kontrakt przepada (bez kary reputacji).</summary>
        void OnRecipientKilled(NpcActor n)
        {
            if (state?.contracts == null) return;
            foreach (var c in state.contracts)
                if (c.accepted && !c.done && IsRecipient(c, n))
                {
                    CloseContract(c, state.time.day, ContractOutcome.Expired);
                    RemoveItem("parcel", 1);
                    Msg(n.name + " nie żyje – przesyłka nie ma już adresata. Kontrakt „" + c.title + "” przepada.", MsgType.Bad);
                }
        }
    }
}
