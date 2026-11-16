// Arthalion RPG - tablice ogłoszeń: dobór kontraktów do okolicy (potwory i składniki, które naprawdę są w pobliżu),
// bez powtórzeń na jednej tablicy i ze wskazówką, gdzie szukać celu.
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

        /// <summary>Miejsce, gdzie można znaleźć cel kontraktu.</summary>
        public struct ContractSpot
        {
            public string loc;      // id lokacji
            public float km;        // odległość drogą lądową od tablicy
            public float travelDays;
            public bool night;      // pojawia się tylko nocą
            public bool dungeon;    // w podziemiach lokacji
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
                if (l.moonSpawns.ContainsKey(monster))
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
                    if (!m.loot.Exists(x => x.item == item) || !HuntableForContract(m, 99)) continue;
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
                if (!seen.Add(s.loc + (s.dungeon ? "/d" : ""))) continue;
                string name = s.loc == from ? (s.dungeon ? "podziemia tutaj" : "okolice osady") : LocName(s.loc) + (s.dungeon ? " – podziemia" : "");
                var extra = new List<string>();
                if (s.loc != from) extra.Add("ok. " + (int)(Math.Round(s.km / 5f) * 5) + " km");
                if (s.night) extra.Add("nocą");
                parts.Add(extra.Count > 0 ? name + " (" + string.Join(", ", extra) + ")" : name);
            }
            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        static string ContractKey(ContractState c) => c.type + ":" + (c.type == "deliver" ? c.destLocation : c.target);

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
                { usedKeys.Add(ContractKey(c)); if (c.template != LocalHuntTemplate) usedTemplates.Add(c.template); }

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

        List<(ContractTemplate t, string target, float w, List<ContractSpot> spots, string via)> ContractCandidates(LocationDef ld, float radius, int maxLevel, Func<string, TravelPlan> landPlan)
        {
            List<ContractSpot> ReachableSpots(List<ContractSpot> candidates)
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

            var cands = new List<(ContractTemplate t, string target, float w, List<ContractSpot> spots, string via)>();
            var handTargets = new HashSet<string>();
            foreach (var t in db.contracts.Values)
            {
                if (t.id == LocalHuntTemplate) continue;
                if (t.kingdoms.Count > 0 && !t.kingdoms.Contains(ld.kingdom)) continue;
                if (t.minLevel > state.pc.level + 2) continue;
                if (t.type == "hunt") foreach (var m in t.targets) handTargets.Add(m);
                if (t.type == "deliver") { cands.Add((t, null, 1f, null, null)); continue; }
                var ok = new List<(string, List<ContractSpot>, string)>();
                foreach (var target in t.targets)
                {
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
                    if (handTargets.Contains(m.id) || !HuntableForContract(m, maxLevel)) continue;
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
                    c.reward = (6 + 5 * md.level) * c.count;
                    c.xp = 20 + 12 * md.level;
                    LocalHuntText(md, r, out title, out text);
                }
                else c.reward = t.rewardPer * c.count;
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
            db.races.TryGetValue(race, out var rd);
            var names = rd == null ? null : gender == "f" ? rd.femaleNames : rd.maleNames;
            string name = names != null && names.Count > 0 ? r.Pick(names) : "Nieznajomy";
            if (rd != null && rd.surnames.Count > 0 && r.Chance(0.7)) name += " " + r.Pick(rd.surnames);
            c.recipientNpc = null;
            c.recipientName = name;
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
                    p = FreeSpotNear(p);
                    n = CreateNpc(null, c.recipientRole, c.recipientRace, p.x, p.y, null, null, null, c.recipientName, true, null, c.recipientGender);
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
            c.done = true;
            c.outcome = ContractOutcome.Completed;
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
                    c.done = true;
                    c.outcome = ContractOutcome.Expired;
                    RemoveItem("parcel", 1);
                    Msg(n.name + " nie żyje – przesyłka nie ma już adresata. Kontrakt „" + c.title + "” przepada.", MsgType.Bad);
                }
        }
    }
}
