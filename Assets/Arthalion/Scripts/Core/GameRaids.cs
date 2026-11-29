using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    /// <summary>
    /// Napady na osady (część 66, dane w raids.json). Rzadki dodatek: losowanie przy wejściu do osady (7%) i co godzinę pobytu (0,5%),
    /// najwyżej jeden napad na 20 dni w całym świecie i jeden na 45 dni w tej samej osadzie, dopiero od poziomu postaci <c>minLevel</c>.
    /// Liczba napastników rośnie z poziomem postaci (+15% za poziom ponad minLevel, najwyżej ×2).
    /// Napastnicy nie atakują postaci nazwanych, handlarzy i usług ani adresatów przesyłek – giną tylko zwykli mieszkańcy i strażnicy,
    /// a ci wracają, gdy gracz zjawi się w osadzie po co najmniej 3 dniach (osada generuje się wtedy od nowa).
    /// </summary>
    public partial class Game
    {
        public const float RaidArrivalChance = 0.07f, RaidHourlyChance = 0.005f;
        public const int RaidGlobalCooldownDays = 20, RaidLocationCooldownDays = 45;
        public const int RaidMaxMinutes = 6 * 60;           // po tylu godzinach napastnicy wycofują się z łupem
        public const float RaidScalePerLevel = 0.15f, RaidMaxScale = 2f;
        public const int RaidEngageRange = 12;            // walka napastników z mieszkańcami tylko tak blisko gracza (albo w jego polu widzenia)
        static readonly HashSet<string> RaidVictimRoles = new HashSet<string> { "guard", "villager", "refugee", "hunter", "miner", "fisher" };

        public bool RaidActiveHere => state.raid != null && level != null && level.depth == 0 && !level.isEncounter && level.locationId == state.raid.location;

        int RaidClock => state.time.day * 1440 + state.time.minute;

        /// <summary>Mieszkańcy, których napastnicy nie atakują i nie mogą zabić: postacie nazwane, handlarze i usługi, adresaci przesyłek.</summary>
        internal bool RaidProtected(NpcActor n)
        {
            if (n == null) return false;
            if (!n.generic || !string.IsNullOrEmpty(n.npcId) || !string.IsNullOrEmpty(n.shop)) return true;
            if (!RaidVictimRoles.Contains(string.IsNullOrEmpty(n.role) ? "villager" : n.role)) return true;
            foreach (var c in state.contracts) if (IsRecipient(c, n)) return true;
            return false;
        }

        public float RaidScale(RaidDef r) => Math.Min(RaidMaxScale, 1f + RaidScalePerLevel * Math.Max(0, state.pc.level - r.minLevel));

        /// <summary>Ile napastników danego rodzaju przy obecnym poziomie postaci.</summary>
        public int RaidCount(RaidDef r, string monster) => r.monsters.TryGetValue(monster, out int n) ? Math.Max(1, (int)Math.Floor(n * RaidScale(r) + 0.5f)) : 0;

        public List<RaidDef> EligibleRaids(string loc)
        {
            var list = new List<RaidDef>();
            bool night = Calendar.IsNight(state.time);
            int month = Calendar.Month(state.time);
            foreach (var r in db.raids.Values)
            {
                if (!r.locations.Contains(loc) || state.pc.level < r.minLevel) continue;
                if (r.night && !night) continue;
                if (r.months.Count > 0 && !r.months.Contains(month)) continue;
                list.Add(r);
            }
            return list;
        }

        public bool RaidCooldownOver(string loc) => state.time.day - state.lastRaidDay >= RaidGlobalCooldownDays
            && (!state.raidDays.TryGetValue(loc, out int d) || state.time.day - d >= RaidLocationCooldownDays);

        /// <summary>Losowanie napadu przy wejściu do osady (<paramref name="arrival"/>) albo co godzinę pobytu.</summary>
        internal bool TryStartRaid(bool arrival)
        {
            if (state.raid != null || state.mode != "local" || level == null || player == null || player.dead) return false;
            if (level.depth != 0 || !level.settlement || level.isEncounter || level.isDeathRealm || level.scenario != null) return false;
            if (state.jail != null && !state.jail.served && !state.jail.escaped && state.jail.loc == level.locationId) return false;
            if (!RaidCooldownOver(level.locationId)) return false;
            var list = EligibleRaids(level.locationId);
            if (list.Count == 0) return false;
            if (!rng.Chance(arrival ? RaidArrivalChance : RaidHourlyChance)) return false;
            var weights = new Dictionary<string, float>();
            foreach (var r in list) weights[r.id] = r.weight;
            return StartRaid(rng.Weighted(weights));
        }

        /// <summary>Rozpoczyna napad w osadzie, w której stoi gracz (także do testów).</summary>
        public bool StartRaid(string id)
        {
            if (string.IsNullOrEmpty(id) || !db.raids.TryGetValue(id, out var def) || level == null || state.raid != null) return false;
            var raid = new RaidState { id = def.id, location = level.locationId, startMinute = RaidClock, scale = RaidScale(def) };
            var center = RaidCenter();
            var anchor = RaidAnchor(def);
            var hosts = new List<NpcActor>();
            if (def.origin == "residents")
                hosts = level.actors.OfType<NpcActor>()
                    .Where(n => !n.dead && !n.hostile && n.faction == Faction.Town && n.role != "guard" && !RaidProtected(n) && P2.Cheb(n.Pos, player.Pos) > 4)
                    .OrderBy(n => P2.Cheb(n.Pos, player.Pos) <= RaidEngageRange ? 0 : 1).ThenBy(n => rng.Next(100000)).ToList();   // najpierw ci w zasięgu wzroku gracza
            var spawned = new List<MonsterActor>();
            foreach (var kv in def.monsters)
            {
                int count = RaidCount(def, kv.Key);
                for (int i = 0; i < count; i++)
                {
                    P2 at = anchor;
                    bool fromResident = false;
                    if (hosts.Count > 0)
                    {
                        var host = hosts[0];
                        hosts.RemoveAt(0);
                        at = host.Pos;
                        level.actors.Remove(host);
                        fromResident = true;
                    }
                    var m = SpawnMonster(kv.Key, at.x, at.y, true);
                    if (m == null) continue;
                    m.raidAttacker = true;
                    m.aware = true;
                    m.provoked = true;
                    m.lastSeen = center;
                    m.home = center;
                    if (m.faction == Faction.Beast || m.faction == Faction.Neutral || m.faction == Faction.Critter) m.faction = Faction.Monster;
                    if (fromResident) raid.residentsLost++;
                    raid.xp += m.def.xp / 4;
                    spawned.Add(m);
                }
            }
            if (spawned.Count == 0) return false;
            raid.raiders = spawned.Count;
            state.raid = raid;
            state.lastRaidDay = state.time.day;
            state.raidDays[raid.location] = state.time.day;
            Msg(def.name + (def.origin == "residents" ? "" : " " + RaidDirection(anchor)) + "! " + Substitute(def.announce ?? ""), MsgType.Bad);
            Journal(def.name + " – " + (db.Location(raid.location)?.name ?? raid.location) + ".", announce: false);
            Fx("shake", player.Pos, player.Pos, null, null);
            return true;
        }

        string RaidDirection(P2 from)
        {
            int dx = from.x - player.x, dy = from.y - player.y;
            if (Math.Abs(dx) > Math.Abs(dy) * 2) return dx > 0 ? "od wschodu" : "od zachodu";
            if (Math.Abs(dy) > Math.Abs(dx) * 2) return dy > 0 ? "od południa" : "od północy";
            return (dy > 0 ? "od południowego " : "od północnego ") + (dx > 0 ? "wschodu" : "zachodu");
        }

        /// <summary>Czy istota jest tam, gdzie gracz może brać udział w walce: blisko albo w jego polu widzenia.</summary>
        internal bool RaidNearPlayer(Actor a)
            => a != null && player != null && (P2.Cheb(a.Pos, player.Pos) <= RaidEngageRange || (level.map.In(a.x, a.y) && level.map.visible[level.map.I(a.x, a.y)]));

        /// <summary>W czasie napadu istoty i mieszkańcy walczą ze sobą tylko przy graczu – nic nie dzieje się za jego plecami na drugim końcu osady.</summary>
        internal bool RaidFightAllowed(Actor a, Actor b)
        {
            if (state.raid == null || a == null || b == null) return true;
            // w czasie napadu dotyczy każdej wrogiej istoty (także zwykłego zbója z okolicy), nie tylko napastników
            bool aBeast = a is MonsterActor ma && !ma.summoned && !ma.companion, bBeast = b is MonsterActor mb && !mb.summoned && !mb.companion;
            if (!(aBeast && b is NpcActor) && !(bBeast && a is NpcActor)) return true;
            return RaidNearPlayer(a) && RaidNearPlayer(b);
        }

        /// <summary>Środek osady: średnie miejsce mieszkańców (napastnicy tam zmierzają).</summary>
        P2 RaidCenter()
        {
            long sx = 0, sy = 0; int n = 0;
            foreach (var a in level.actors)
                if (a is NpcActor t && !t.dead && t.faction == Faction.Town) { sx += t.home.x; sy += t.home.y; n++; }
            var c = n > 0 ? new P2((int)(sx / n), (int)(sy / n)) : new P2(level.map.w / 2, level.map.h / 2);
            return FindFreeSpotNear(c) ?? c;
        }

        /// <summary>Skąd nadchodzą: nabrzeże albo osiągalne miejsce przy krawędzi mapy, z dala od gracza.</summary>
        P2 RaidAnchor(RaidDef def)
        {
            if (def.origin == "dock" && level.entries.TryGetValue("dock", out var dock)) return dock;
            var map = level.map;
            var reach = MapGenerator.ReachableFrom(level, player.Pos);
            var edge = new List<P2>();
            P2 far = player.Pos; int farDist = -1;
            for (int y = 1; y < map.h - 1; y++)
                for (int x = 1; x < map.w - 1; x++)
                {
                    if (!reach[map.I(x, y)] || level.Blocked(x, y) || level.ActorAt(x, y) != null) continue;
                    int d = P2.Cheb(new P2(x, y), player.Pos);
                    if (d > farDist) { farDist = d; far = new P2(x, y); }
                    int border = Math.Min(Math.Min(x, map.w - 1 - x), Math.Min(y, map.h - 1 - y));
                    if (border <= 3 && d >= 18) edge.Add(new P2(x, y));
                }
            return edge.Count > 0 ? edge[rng.Next(edge.Count)] : far;
        }

        /// <summary>Co turę: koniec napadu, gdy nie ma już napastników; po <see cref="RaidMaxMinutes"/> wycofują się ci, których nie widzisz.</summary>
        void TickRaid()
        {
            if (!RaidActiveHere) return;
            bool any = false;
            foreach (var a in level.actors) if (a is MonsterActor m && m.raidAttacker && !m.dead) { any = true; break; }
            if (!any) { FinishRaid(true); return; }
            if (RaidClock - state.raid.startMinute < RaidMaxMinutes) return;
            level.actors.RemoveAll(a => a is MonsterActor m && m.raidAttacker && !m.dead && !CanSee(m));
            if (!level.actors.Any(a => a is MonsterActor m && m.raidAttacker && !m.dead)) FinishRaid(false);
        }

        void FinishRaid(bool repelled)
        {
            var raid = state.raid;
            if (raid == null) return;
            state.raid = null;
            db.raids.TryGetValue(raid.id, out var def);
            var ld = db.Location(raid.location);
            string losses = RaidLossText(raid);
            if (!repelled)
            {
                Msg((def?.retreat ?? "Napastnicy wycofują się z łupem.") + losses, MsgType.Bad);
                return;
            }
            Msg((def?.victory ?? "Napad odparty.") + losses, MsgType.Good);
            U.Add(state.vars, "raids_repelled", 1);
            if (raid.killedByPlayer <= 0) { Msg("Strażnicy odparli napad bez twojej pomocy.", MsgType.System); return; }
            float share = Math.Min(1f, raid.killedByPlayer / (float)Math.Max(1, raid.raiders));
            int gold = (int)Math.Round((def?.gold ?? 60) * raid.scale * (0.5f + 0.5f * share));
            int rep = ld?.kingdom != null ? RepGain(def?.rep ?? 3) : 0;
            state.pc.gold += gold;
            if (rep > 0) AddRep(ld.kingdom, rep);
            Msg("Mieszkańcy dziękują ci za obronę: " + Money(gold) + (rep > 0 ? ", reputacja +" + rep : "") + ".", MsgType.Good);
            if (raid.xp > 0) GainXp(raid.xp, "obrona osady");
            Journal("{g:Pomogłem|Pomogłam} odeprzeć napad na " + (ld?.name ?? raid.location) + ".", announce: false);
        }

        static string RaidLossText(RaidState raid)
        {
            var parts = new List<string>();
            if (raid.residentsLost > 0) parts.Add("mieszkańcy: " + raid.residentsLost);
            if (raid.guardsLost > 0) parts.Add("strażnicy: " + raid.guardsLost);
            return parts.Count > 0 ? " Polegli – " + string.Join(", ", parts) + "." : "";
        }

        /// <summary>Gracz opuszcza osadę w trakcie napadu: napastnicy plądrują ją i odchodzą, ginie jeszcze jeden–dwóch zwykłych mieszkańców.</summary>
        internal void AbandonRaid()
        {
            var raid = state.raid;
            if (raid == null) return;
            state.raid = null;
            db.raids.TryGetValue(raid.id, out var def);
            if (level != null && level.locationId == raid.location && level.depth == 0)
            {
                level.actors.RemoveAll(a => a is MonsterActor m && m.raidAttacker);
                int victims = 1 + rng.Next(2);
                foreach (var n in level.actors.OfType<NpcActor>().Where(n => !n.dead && n.faction == Faction.Town && !RaidProtected(n)).Take(victims).ToList())
                    level.actors.Remove(n);
            }
            Msg("Zostawiasz osadę w czasie napadu. " + (def?.retreat ?? "Napastnicy plądrują ją i odchodzą."), MsgType.Bad);
        }

        /// <summary>Wyjście z poziomu, na którym trwa napad (do świata, pod ziemię, gdzie indziej) – napad się kończy.</summary>
        internal void AbandonRaidIfLeaving(string locId, int depth)
        {
            if (state.raid == null || level == null || level.locationId != state.raid.location || level.depth != 0) return;
            if (locId == state.raid.location && depth == 0) return;
            AbandonRaid();
        }

        void OnRaidActorKilled(Actor victim, Actor killer)
        {
            var raid = state.raid;
            if (raid == null || !RaidActiveHere) return;
            if (victim is MonsterActor m && m.raidAttacker)
            {
                if (killer == player || killer is MonsterActor ally && (ally.companion || (ally.summoned && ally.faction == Faction.Player))) raid.killedByPlayer++;
            }
            else if (victim is NpcActor n && killer is MonsterActor rk && rk.raidAttacker)
            {
                if (n.role == "guard") raid.guardsLost++; else raid.residentsLost++;
            }
        }

        /// <summary>Napastnik bez celu w zasięgu wzroku idzie do najbliższego mieszkańca, którego może zaatakować, albo do gracza.</summary>
        bool RaiderAdvance(MonsterActor m)
        {
            if (m.Has("root") || m.def.tags.Contains("static")) return false;
            // najpierw do gracza – mieszkańcy padają ofiarą dopiero tam, gdzie gracz może zareagować
            if (P2.Cheb(m.Pos, player.Pos) > RaidEngageRange - 2) { RaidStepToward(m, player.Pos); return true; }
            Actor best = null; int bd = int.MaxValue;
            foreach (var a in level.actors)
            {
                if (a.dead || a == m) continue;
                bool target = a == player || (a is NpcActor n && n.faction == Faction.Town && !n.hostile && !RaidProtected(n) && RaidNearPlayer(n));
                if (!target) continue;
                int d = P2.Cheb(m.Pos, a.Pos);
                if (d < bd) { bd = d; best = a; }
            }
            if (best == null) return false;
            RaidStepToward(m, best.Pos);
            return true;
        }

        /// <summary>Krok napastnika: długa droga przez bramy i ulice (A* do 6000 pól, bez blokowania przez innych), awaryjnie zwykły krok.</summary>
        void RaidStepToward(Actor a, P2 target)
        {
            var path = PathFinder.Find(level, a.Pos, target, 6000, ignoreActors: true);
            if (path != null && path.Count > 0 && CanStep(a, path[0])) { StepActor(a, path[0]); return; }
            MoveToward(a, target);
        }

        /// <summary>Strażnik w czasie napadu idzie do najbliższego napastnika, nawet spoza zasięgu wzroku.</summary>
        MonsterActor NearestRaider(P2 from, int range)
        {
            MonsterActor best = null; int bd = range + 1;
            foreach (var a in level.actors)
                if (a is MonsterActor m && m.raidAttacker && !m.dead && RaidNearPlayer(m))
                {
                    int d = P2.Cheb(from, m.Pos);
                    if (d < bd) { bd = d; best = m; }
                }
            return best;
        }
    }
}
