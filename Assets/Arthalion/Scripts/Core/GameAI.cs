// Arthalion RPG - sztuczna inteligencja potworów i mieszkańców.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        internal int ActorTakeTurnPublic(Actor a) => ActorTakeTurn(a);

        int ActorTakeTurn(Actor a)
        {
            if ((a is NpcActor { npcId: IslandFugitive } || a is MonsterActor { def: { id: IslandSkeleton or IslandGhoul } })
                && UnseenIslandAmbush) return 100;
            if (ConsumeStunTurn(a) || a.Has("paralyze") || a.Has("sleep"))
            {
                // ogłuszenie, paraliż i sen przerywają zbieranie mocy – zapowiedziany atak przepada
                if (a is MonsterActor pm && pm.pendingAb != null) { pm.pendingAb = null; if (CanSee(pm)) Msg(pm.def.name + " traci skupienie – atak przepada.", MsgType.Good); }
                return 100;
            }
            if (a is MonsterActor m) return MonsterTurn(m);
            if (a is NpcActor n) return NpcTurn(n);
            return 100;
        }

        bool ActorSees(Actor a, Actor target, int sight)
        {
            if (target.dead) return false;
            int r = sight;
            if (target == player)
            {
                if (player.Has("stealth")) r = Math.Max(1, (int)(r * 0.4f - stats.Skill("stealth") / 25f));
                if (player.Has("stealth") && player.Has("camouflaged")) r = Math.Max(1, r / 2);   // Kamuflaż: podejście przed walką
                if (player.Has("vanished")) r = 1;                                                 // Zniknięcie: przez chwilę tylko tuż obok
                if (level.dark || Calendar.Daylight(state.time) < 0.3f)
                {
                    bool darkvision = a is MonsterActor mm && (mm.def.tags.Contains("darkvision") || mm.def.tags.Contains("undead") || mm.def.nightOnly);
                    if (!darkvision && stats.Mod("light") <= 0) r = Math.Max(2, r / 2);
                }
            }
            if (P2.Cheb(a.Pos, target.Pos) > r) return false;
            return Fov.LineOfSight(level, a.Pos, target.Pos);
        }

        Actor FindTarget(Actor a, int sight)
        {
            Actor best = null; int bd = int.MaxValue;
            foreach (var o in level.actors)
            {
                if (o.dead || o == a) continue;
                bool hostile = a is MonsterActor ma && ma.summoned ? (o is MonsterActor om && !om.summoned && IsHostileToPlayer(o)) || (o is NpcActor on && on.hostile)
                    : (o == player ? ((a is MonsterActor && !KainerSpares(a) && !VultureAppeased(a)) || (a is NpcActor na && na.hostile)) : AreHostile(a, o));
                if (!hostile) continue;
                if (a is MonsterActor raider && raider.raidAttacker && o is NpcActor sheltered && RaidProtected(sheltered)) continue;   // napastnicy omijają ważnych mieszkańców
                if (state.raid != null && !RaidFightAllowed(a, o)) continue;   // napad: walka z mieszkańcami tylko przy graczu
                int d = P2.Cheb(a.Pos, o.Pos);
                // Chłód grobu: nieumarli zauważają cię z połowy odległości
                int sg = o == player && player.Has("grave_chill") && a is MonsterActor um && IsUnholy(um) && um.def.tags.Contains("undead") ? Math.Max(1, sight / 2) : sight;
                if (d < bd && ActorSees(a, o, sg)) { best = o; bd = d; }
            }
            return best;
        }

        internal int MonsterTurn(MonsterActor m)
        {
            if (m.companion) return CompanionTurn(m);
            if (m.arena && (ArenaResolved || m.arenaRole != "fighter")) return 100;   // arena: cele nie walczą, po rozstrzygnięciu nikt
            if (m.summoner != null && m.summoner != player && (m.summoner.dead || !level.actors.Contains(m.summoner)))
            {
                MarkDead(m);
                return 100;
            }
            if (ChampionYielded(m)) return 100;
            if (IsJondurCampMember(m) && JondurCampTruce)
            {
                m.pendingAb = null;
                const int campWanderRadius = 4;
                if (!m.Has("root"))
                {
                    if (P2.Cheb(m.Pos, m.home) > campWanderRadius) MoveToward(m, m.home);
                    else if (rng.Chance(0.35)) RandomStep(m, campWanderRadius);
                }
                return 100;
            }
            var def = m.def;
            if (m.role != null) { int sr = ScenarioMonsterTurn(m); if (sr >= 0) return sr; }   // starcie z celem: wóz, przewodnik, posłaniec, kultyści
            if (ShadeWaits(m)) return 100;   // dar „Cień Kainera”: cienie chwilę biorą cię za swojego
            if (m.abilityCd > 0) m.abilityCd--;
            // zapowiedziany atak: zbiera moc, potem uderza w zaznaczone pola
            if (m.pendingAb != null)
            {
                var pab = db.Ability(m.pendingAb);
                if (pab == null) { m.pendingAb = null; }
                else if (--m.pendingTurns > 0) return 100;
                else
                {
                    m.pendingAb = null;
                    m.flipX = m.pendingTarget.x < m.x;
                    ExecuteAbility(m, pab, m.pendingTarget);
                    m.abilityCd = Math.Max(2, pab.cooldown);
                    return 100;
                }
            }
            // przywołane istoty znikają po czasie
            if (m.summoned && !m.Has("summoned") && m.faction == Faction.Player) { MarkDead(m); return 100; }
            if (def.ai == "critter")
            {
                if (P2.Cheb(m.Pos, player.Pos) <= 3 && ActorSees(m, player, def.sight)) { StepAway(m, player.Pos); return 100; }
                if (rng.Chance(0.4)) RandomStep(m, 6);
                return 100;
            }
            bool reactive = (def.ai == "neutral" || def.ai == "passive") && !m.raidAttacker;
            if (reactive && !m.provoked && !string.IsNullOrEmpty(def.dialogue)) return 100;
            if (def.ai == "ambush" && !m.aware && !m.roadPatrol.HasValue)
            {
                bool detects;
                if (level.questTrails.Exists(t => t.guardId == m.spawnId))
                    detects = ActorSees(m, player, def.sight);
                else
                    detects = !player.Has("stealth") && (P2.Cheb(m.Pos, player.Pos) <= 2
                        || (def.tags.Contains("static") && ActorSees(m, player, StaticAttackRange(def))));
                if (detects)
                {
                    m.aware = true; m.lostTurns = 0;
                    TrailSpotted(m);
                    if (CanSee(m)) Msg(def.name + " wyłania się z ukrycia!", MsgType.Bad);
                }
                else return 100;
            }
            Actor target = null;
            if (!reactive) target = FindTarget(m, def.sight);
            else if (m.provoked) target = ActorSees(m, player, def.sight + 3) ? player : null;
            if (m.summoned && m.faction == Faction.Player) target = FindTarget(m, def.sight);
            if (m.role != null) target = ScenarioRetarget(m, target);
            if (target != null)
            {
                if (target == player) TrailSpotted(m);
                if (!m.aware && target == player && CanSee(m)) Msg(def.name + " zauważa cię!", MsgType.Bad);
                if (target == player && m.roadPatrol.HasValue && (!m.aware || m.lastSeen != player.Pos))
                    AlertRoadAllies(m);
                m.aware = true; m.lastSeen = target.Pos; m.lostTurns = 0;
                int dist = P2.Cheb(m.Pos, target.Pos);
                // ucieczka rannych tchórzy: raz na starcie, ograniczony czas, wolniej (rana), przyparci do muru walczą
                if ((def.ai == "coward" || def.tags.Contains("coward")) && !m.rallied && m.hp < m.maxHp * 0.35f)
                {
                    if (!m.fleeing) { m.fleeing = true; m.fleeTurns = 7 + rng.Next(4); if (CanSee(m)) Msg(def.name + " rzuca się do ucieczki!", MsgType.Combat); }
                    if (--m.fleeTurns <= 0) { m.fleeing = false; m.rallied = true; if (CanSee(m)) Msg(def.name + " przestaje uciekać i stawia ci czoła.", MsgType.Combat); }
                    else
                    {
                        var before = m.Pos;
                        StepAway(m, target.Pos);
                        if (m.Pos != before) return FleeCost(m);
                        // nie ma dokąd uciec – walczy
                        if (dist <= 1) { m.rallied = true; m.fleeing = false; if (CanSee(m)) Msg(def.name + ", przyparty do muru, rzuca się na ciebie!", MsgType.Combat); m.flipX = target.x < m.x; Attack(m, target); return 100; }
                        return FleeCost(m);
                    }
                }
                // zdolności: losowana tylko spośród tych, które w tej turze mogą zadziałać (zasięg, linia wzroku, sens)
                if (def.abilities.Count > 0 && m.abilityCd <= 0 && rng.Chance(def.abilityChance))
                {
                    var usable = new List<AbilityDef>();
                    foreach (var id in def.abilities) { var a0 = db.Ability(id); if (a0 != null && MonsterCanUse(m, a0, target, dist)) usable.Add(a0); }
                    if (usable.Count > 0)
                    {
                        var ab = rng.Pick(usable);
                        m.flipX = target.x < m.x;
                        // wsparcie sojusznika (wywar szamana, feromony): leczy albo wzmacnia kogoś ze swoich
                        if (ab.target == "ally")
                        {
                            var al = FindAllyFor(m, ab);
                            if (al != null) { ExecuteAbility(m, ab, al.Pos); m.abilityCd = Math.Max(2, ab.cooldown); return 100; }
                        }
                        else if (ab.windup > 0)
                        {
                            m.pendingAb = ab.id; m.pendingTurns = ab.windup;
                            m.pendingTarget = ab.target == "line" ? LineEnd(m.Pos, target.Pos, ab.range) : target.Pos;
                            if (CanSee(m)) Msg(def.name + " zbiera moc: " + ab.name + "! " + (ab.target == "line" ? "Zejdź z linii." : "Odsuń się."), MsgType.Bad);
                            foreach (var p in DangerTilesOf(m)) Fx("warn", p, p, null, ElementColor(ab.element));
                            return 100;
                        }
                        else
                        {
                            ExecuteAbility(m, ab, target.Pos);
                            m.abilityCd = Math.Max(2, ab.cooldown);
                            return 100;
                        }
                    }
                }
                if (def.summons.Count > 0 && m.abilityCd <= 0 && rng.Chance(0.15))
                {
                    int count = 0;
                    foreach (var d in P2.Dirs8)
                    {
                        if (count >= 2) break;
                        var p = m.Pos + d;
                        if (level.Blocked(p.x, p.y) || level.ActorAt(p.x, p.y) != null) continue;
                        var s = SpawnSummon(m, rng.Pick(def.summons), p);
                        if (s != null) { s.aware = true; count++; }
                    }
                    if (count > 0 && CanSee(m)) Msg(def.name + " przyzywa sługi!", MsgType.Bad);
                    m.abilityCd = 8;
                    return 100;
                }
                bool seaDragon = def.id == "sea_dragon";
                if (seaDragon && target == player && dist > 1 && !m.Has("root") && level.map.GId(target.x, target.y) == "dock"
                    && P2.Dirs8.Any(d => SwimTile(def, target.x + d.x, target.y + d.y)) && rng.Chance(0.65))
                {
                    var before = m.Pos;
                    SwimToward(m, target.Pos);
                    if (m.Pos != before) return 100;
                }
                // strzelec przy wrogu: czasem odskakuje, żeby znów mieć pole do strzału (nie gdy unieruchomiony albo przyparty)
                if (!seaDragon && def.ranged > 1 && dist <= 1 && !m.Has("root") && rng.Chance(0.5))
                {
                    var before = m.Pos;
                    StepAway(m, target.Pos);
                    if (m.Pos != before) return 100;
                }
                // atak dystansowy
                if (def.ranged > 1 && dist > 1 && dist <= def.ranged && Fov.LineOfSight(level, m.Pos, target.Pos))
                {
                    m.flipX = target.x < m.x;
                    bool magic = def.projectile != null && def.projectile != "arrow" && def.projectile != "bolt" && def.projectile != "knife" && def.projectile != "bullet";
                    Fx("projectile", m.Pos, target.Pos, null, magic ? ElementColor(def.attack.type) : "#d0d0d0", 0, def.projectile ?? "arrow");
                    Attack(m, target, null, true);
                    return 100;
                }
                if (dist <= 1)
                {
                    m.flipX = target.x < m.x;
                    Attack(m, target);
                    return 100;
                }
                if (m.Has("root") || def.tags.Contains("static")) return 100;
                MoveToward(m, target.Pos);
                return 100;
            }
            // brak celu
            if (m.raidAttacker && RaiderAdvance(m)) return 100;   // napad: idzie na mieszkańców
            if (m.aware)
            {
                m.lostTurns++;
                if (m.lostTurns < 12 && m.Pos != m.lastSeen && !def.tags.Contains("static")) { MoveToward(m, m.lastSeen); return 100; }
                if (m.lostTurns > 25) { m.aware = false; m.lostTurns = 0; }
            }
            if (def.tags.Contains("static")) return 100;
            if (m.roadPatrol is P2 patrol && IsHostileToPlayer(m))
            {
                var destination = m.patrolOutbound ? patrol : m.home;
                var before = m.Pos;
                if (P2.Cheb(before, destination) > 1) MoveToward(m, destination);
                if (m.Pos == before) m.patrolOutbound = !m.patrolOutbound;
                return 100;
            }
            if (P2.Cheb(m.Pos, m.home) > 8) MoveToward(m, m.home);
            else if (rng.Chance(0.25)) RandomStep(m, 5);
            return 100;
        }

        void AlertRoadAllies(MonsterActor spotter)
        {
            if (!spotter.def.tags.Contains("humanoid") && !spotter.def.tags.Contains("pack") && !spotter.def.tags.Contains("undead")) return;
            foreach (var actor in level.actors)
                if (actor is MonsterActor ally && ally != spotter && ally.roadPatrol.HasValue && ally.faction == spotter.faction
                    && P2.Cheb(ally.Pos, spotter.Pos) <= 12 && IsHostileToPlayer(ally))
                {
                    ally.aware = true;
                    ally.lastSeen = player.Pos;
                    ally.lostTurns = 0;
                }
        }

        int NpcTurn(NpcActor n)
        {
            if (n.hostile)
            {
                var t = player;
                if (ActorSees(n, t, 9))
                {
                    TrailSpotted(n);
                    int dist = P2.Cheb(n.Pos, t.Pos);
                    if (dist <= 1) { n.flipX = t.x < n.x; Attack(n, t); return 100; }
                    MoveToward(n, t.Pos); return 100;
                }
                if (rng.Chance(0.3)) RandomStep(n, n.wanderRadius);
                return 100;
            }
            if (n.role == "spectator") return 100;   // widzowie Amfiteatru siedzą na ławach, choćby na piasku ryczały bestie
            // strażnicy bronią osady przed potworami
            if (n.role == "guard" || n.role == "king")
            {
                var t = FindTarget(n, 8);
                if (t != null && t != player)
                {
                    int dist = P2.Cheb(n.Pos, t.Pos);
                    if (dist <= 1) { n.flipX = t.x < n.x; Attack(n, t); return 100; }
                    MoveToward(n, t.Pos); return 100;
                }
                if (t == null && RaidActiveHere && NearestRaider(n.Pos, 40) is MonsterActor raider) { RaidStepToward(n, raider.Pos); return 100; }   // napad: straż biegnie na odsiecz
            }
            else
            {
                // cywile uciekają przed potworami
                foreach (var o in level.actors)
                    if (!o.dead && o is MonsterActor mo && (mo.def.ai == "aggressive" || mo.aware) && !mo.summoned && P2.Cheb(o.Pos, n.Pos) <= 3) { StepAway(n, o.Pos); return 100; }
            }
            if (n.role == "king" || n.paladin || n.role == "priest" || n.role == "innkeeper" || n.role == "smith" || n.role == "merchant" || n.role == "alchemist" || n.role == "captain" || n.role == "stablemaster"
                || n.npcId == ArenaMasterId || n.npcId == ArenaMedicId)
            {
                if (P2.Cheb(n.Pos, n.home) > 1) MoveToward(n, n.home);
                return 100;
            }
            if (rng.Chance(0.2)) RandomStep(n, n.wanderRadius);
            return 100;
        }

        int StaticAttackRange(MonsterDef def)
        {
            int reach = Math.Max(1, def.ranged);
            foreach (var id in def.abilities)
            {
                var ability = db.Ability(id);
                if (ability != null && ability.target == "enemy" && (ability.kind == "ranged" || ability.damage != null))
                    reach = Math.Max(reach, ability.range);
            }
            return reach;
        }

        /// <summary>Czy cel jest w zasięgu i czy użycie zdolności ma sens w tej turze.</summary>
        internal bool MonsterCanUse(MonsterActor m, AbilityDef ab, Actor target, int dist)
        {
            if (ab.target == "ally") return FindAllyFor(m, ab) != null;
            bool los = dist <= 1 || Fov.LineOfSight(level, m.Pos, target.Pos);
            string firstEffect = ab.effects.Count > 0 ? ab.effects[0].status : null;
            bool hasDamage = ab.damage != null || ab.kind == "melee" || ab.kind == "ranged";
            if (ab.target == "self")
            {
                if (ab.radius > 0) return dist <= ab.radius && (hasDamage || firstEffect == null || !target.Has(firstEffect));
                if (ab.heal > 0 && m.arena && m.Has("burning")) return false;   // arena: płonący troll nie zarasta ran
                if (ab.heal > 0) return m.hp < m.maxHp * 0.6f;
                if (ab.selfEffects.Count > 0) return !ab.selfEffects.Exists(e => m.Has(e.status));
                return false;
            }
            if (ab.moveTo > 0)
            {
                if (dist > Math.Min(ab.range, ab.moveTo + 1) || !los || m.Has("root")) return false;
                foreach (var p in U.Line(m.Pos, target.Pos))
                {
                    if (p == target.Pos) break;
                    if (ArmedTrap(level.ObjectAt(p.x, p.y))) return false;
                }
                return true;
            }
            if (ab.kind == "melee") return dist <= Math.Max(1, ab.radius);
            if (dist > ab.range || !los || (ab.pull > 0 && dist <= 1)) return false;
            // sama kontrola (sieć, spojrzenie) – nie na kogoś, kto już ją ma
            if (!hasDamage && firstEffect != null && target.Has(firstEffect)) return false;
            return true;
        }

        /// <summary>Komu pomóc zdolnością „ally”: leczenie – najbardziej rannemu (wódz ma pierwszeństwo), wzmocnienie – najsilniejszemu
        /// walczącemu sojusznikowi, który go jeszcze nie ma. W zasięgu i w polu widzenia; siebie też, jeśli pasuje.</summary>
        internal MonsterActor FindAllyFor(MonsterActor m, AbilityDef ab)
        {
            MonsterActor best = null; float bestScore = float.MinValue;
            foreach (var a in level.actors)
            {
                if (!(a is MonsterActor o) || o.dead || (o.summoned && o.faction == Faction.Player)) continue;
                if (P2.Cheb(o.Pos, m.Pos) > Math.Max(1, ab.range)) continue;
                if (o != m && (!o.aware || !Fov.LineOfSight(level, m.Pos, o.Pos))) continue;
                if (ab.allyTags.Count > 0) { if (!ab.allyTags.Exists(t => o.def.tags.Contains(t) || o.def.id.Contains(t))) continue; }
                else if (o.faction != m.faction) continue;
                float score;
                if (ab.heal > 0)
                {
                    float miss = 1f - o.hp / (float)Math.Max(1, o.maxHp);
                    if (miss < 0.3f) continue;
                    score = miss + (o.def.tags.Contains("boss") ? 0.3f : 0f);
                }
                else
                {
                    if (ab.effects.Count == 0 || o.Has(ab.effects[0].status)) continue;
                    score = o.def.level + (o == m ? -5 : 0);
                }
                if (score > bestScore) { best = o; bestScore = score; }
            }
            return best;
        }

        /// <summary>Koniec linii od a przez b przedłużony do zasięgu (zapowiedziany oddech leci w tym samym kierunku, choćby cel zszedł).</summary>
        static P2 LineEnd(P2 a, P2 b, int range)
        {
            int dx = b.x - a.x, dy = b.y - a.y;
            int len = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (len == 0) return b;
            return new P2(a.x + (int)Math.Round(dx * (double)range / len), a.y + (int)Math.Round(dy * (double)range / len));
        }

        /// <summary>Pola, w które uderzy zapowiedziany atak tej istoty.</summary>
        public List<P2> DangerTilesOf(MonsterActor m)
        {
            var res = new List<P2>();
            var ab = m.pendingAb != null ? db.Ability(m.pendingAb) : null;
            if (ab == null || level == null) return res;
            if (ab.target == "line")
            {
                int n = 0;
                foreach (var p in U.Line(m.Pos, m.pendingTarget))
                {
                    if (p == m.Pos) continue;
                    if (++n > ab.range || !level.map.In(p) || level.Opaque(p.x, p.y)) break;
                    res.Add(p);
                }
            }
            else
            {
                var c = ab.target == "self" ? m.Pos : m.pendingTarget;
                int r = Math.Max(ab.radius, ab.target == "self" ? 1 : 0);
                for (int y = c.y - r; y <= c.y + r; y++)
                    for (int x = c.x - r; x <= c.x + r; x++)
                        if (level.map.In(new P2(x, y)) && !(x == m.x && y == m.y && ab.target == "self")) res.Add(new P2(x, y));
            }
            return res;
        }

        /// <summary>Wszystkie pola zagrożone zapowiedzianymi atakami (rysowane na mapie).</summary>
        public List<P2> DangerTiles()
        {
            var res = new List<P2>();
            if (level == null) return res;
            foreach (var a in level.actors) if (a is MonsterActor m && !m.dead && m.pendingAb != null) res.AddRange(DangerTilesOf(m));
            res.AddRange(ScenarioDangerTiles());
            return res;
        }

        /// <summary>Ranny uciekinier porusza się wolniej: najwyżej 85% zwykłej szybkości postaci (da się go dogonić).</summary>
        int FleeCost(MonsterActor m) => (int)(100 * Math.Max(1f, m.def.speed / 85f));

        void MoveToward(Actor a, P2 target)
        {
            if (a is MonsterActor swimmer && Swimmer(swimmer.def)) { SwimToward(swimmer, target); return; }
            // najpierw prosty krok, potem A*
            P2 best = a.Pos; int bd = P2.Cheb(a.Pos, target); float bdist = P2.Dist(a.Pos, target);
            foreach (var d in P2.Dirs8)
            {
                var p = a.Pos + d;
                if (!CanStep(a, p)) continue;
                int cd = P2.Cheb(p, target); float fd = P2.Dist(p, target);
                if (cd < bd || (cd == bd && fd < bdist - 0.01f)) { best = p; bd = cd; bdist = fd; }
            }
            if (best != a.Pos && bd < P2.Cheb(a.Pos, target)) { StepActor(a, best); return; }
            var path = PathFinder.Find(level, a.Pos, target, 1500, avoid: TrapCells(false), blockAvoided: true);
            if (path != null && path.Count > 0 && CanStep(a, path[0])) { StepActor(a, path[0]); return; }
            if (best != a.Pos) StepActor(a, best);
        }

        void StepAway(Actor a, P2 from)
        {
            // dalej od zagrożenia, ale z premią za otwartą przestrzeń – uciekinier nie wbiega w ślepe zaułki
            P2 best = a.Pos; float bs = P2.Dist(a.Pos, from);
            foreach (var d in P2.Dirs8)
            {
                var p = a.Pos + d;
                if (!CanStep(a, p)) continue;
                float dd = P2.Dist(p, from);
                if (dd <= P2.Dist(a.Pos, from) - 0.01f) continue;
                int free = 0;
                foreach (var d2 in P2.Dirs8) { var q = p + d2; if (level.map.In(q) && !level.Blocked(q.x, q.y)) free++; }
                float score = dd + free * 0.15f;
                if (score > bs) { best = p; bs = score; }
            }
            if (best != a.Pos) StepActor(a, best);
        }

        void RandomStep(Actor a, int radius)
        {
            P2 home = a is MonsterActor m ? m.home : (a is NpcActor n ? n.home : a.Pos);
            var d = P2.Dirs8[rng.Next(8)];
            var p = a.Pos + d;
            if (P2.Cheb(p, home) > radius) return;
            if (CanStep(a, p)) StepActor(a, p);
        }

        static bool Swimmer(MonsterDef def) => def != null && def.tags.Contains("swimmer");

        bool SwimTile(MonsterDef def, int x, int y, bool shallowOnly = false)
        {
            if (level == null || !level.map.In(x, y)) return false;
            var ground = level.map.G(x, y);
            if (!ground.water || ((shallowOnly || def.tags.Contains("shallow_swimmer")) && (!ground.walk || ground.deep))) return false;
            if (level.map.HasF(x, y) && !level.map.F(x, y).walk) return false;
            var o = level.ObjectAt(x, y);
            return o == null || !o.blocks;
        }

        /// <summary>Pływak płynie wodą tam, skąd ma najbliżej do celu (najlepiej tuż przy nim – przy burcie), szukając drogi wszerz po wodzie.</summary>
        void SwimToward(MonsterActor a, P2 target)
        {
            var m = level.map;
            var prev = new Dictionary<int, int>();
            var q = new Queue<P2>();
            int start = m.I(a.x, a.y);
            prev[start] = -1; q.Enqueue(a.Pos);
            int bestI = start, bestD = P2.Cheb(a.Pos, target); float bestF = P2.Dist(a.Pos, target);
            while (q.Count > 0 && prev.Count < 4000)
            {
                var c = q.Dequeue();
                foreach (var d in P2.Dirs8)
                {
                    var n = c + d;
                    int ni = m.In(n) ? m.I(n.x, n.y) : -1;
                    if (ni < 0 || prev.ContainsKey(ni) || !SwimTile(a.def, n.x, n.y)) continue;
                    if (level.ActorAt(n.x, n.y) != null && n != target) continue;
                    prev[ni] = m.I(c.x, c.y);
                    q.Enqueue(n);
                    int cd = P2.Cheb(n, target); float fd = P2.Dist(n, target);
                    if (cd < bestD || (cd == bestD && fd < bestF - 0.01f)) { bestD = cd; bestF = fd; bestI = ni; }
                }
            }
            if (bestI == start) return;
            int step = bestI;
            while (prev[step] != start && prev[step] >= 0) step = prev[step];
            var sp = new P2(step % m.w, step / m.w);
            if (CanStep(a, sp)) StepActor(a, sp);
        }

        bool CanStep(Actor a, P2 p)
        {
            if (a.Has("root") || !level.map.In(p)) return false;
            if (a is MonsterActor swimmer && Swimmer(swimmer.def))
                return level.ActorAt(p.x, p.y) == null && SwimTile(swimmer.def, p.x, p.y);
            if (level.ActorAt(p.x, p.y) != null) return false;
            var o = level.ObjectAt(p.x, p.y);
            if (ArmedTrap(o)) return false;
            if (WardBlocks(a, p)) return false;   // Krąg ochronny kapłana
            if (o != null && o.kind == "door" && !o.open)
            {
                if (o.locked) return false;
                if (a is MonsterActor m && (m.def.tags.Contains("beast") || m.def.tags.Contains("critter"))) return false;
                return level.map.TileWalkable(p.x, p.y);
            }
            if (level.Blocked(p.x, p.y)) return false;
            var g = level.map.G(p.x, p.y);
            if (a is MonsterActor mm)
            {
                if (g.water && !mm.def.tags.Contains("aquatic") && !mm.def.tags.Contains("flying") && g.moveCost > 1.5f && rng.Chance(0.5)) return false;
                if (o != null && o.kind == "exit") return false;
            }
            if (a is NpcActor && o != null && (o.kind == "exit" || o.kind == "stairs_down" || o.kind == "stairs_up")) return false;
            return true;
        }

        void StepActor(Actor a, P2 p)
        {
            var o = level.ObjectAt(p.x, p.y);
            if (o != null && o.kind == "door" && !o.open) { o.open = true; return; }
            if (p.x != a.x) a.flipX = p.x < a.x;
            a.x = p.x; a.y = p.y;
        }
    }
}
