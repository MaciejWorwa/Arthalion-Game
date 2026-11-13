// Arthalion RPG - sztuczna inteligencja potworów i mieszkańców.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        int ActorTakeTurn(Actor a)
        {
            if (a.Has("stun") || a.Has("paralyze") || a.Has("sleep")) return 100;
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
                    : (o == player ? ((a is MonsterActor && !KainerSpares(a)) || (a is NpcActor na && na.hostile)) : AreHostile(a, o));
                if (!hostile) continue;
                int d = P2.Cheb(a.Pos, o.Pos);
                // Chłód grobu: nieumarli zauważają cię z połowy odległości
                int sg = o == player && player.Has("grave_chill") && a is MonsterActor um && IsUnholy(um) && um.def.tags.Contains("undead") ? Math.Max(1, sight / 2) : sight;
                if (d < bd && ActorSees(a, o, sg)) { best = o; bd = d; }
            }
            return best;
        }

        int MonsterTurn(MonsterActor m)
        {
            if (ChampionYielded(m)) return 100;
            var def = m.def;
            if (ShadeWaits(m)) return 100;   // dar „Cień Kainera”: cienie chwilę biorą cię za swojego
            if (m.abilityCd > 0) m.abilityCd--;
            // przywołane istoty znikają po czasie
            if (m.summoned && !m.Has("summoned") && m.faction == Faction.Player) { m.dead = true; Fx("death", m.Pos, m.Pos, null, "#ffffff", 0, m.Sprite); return 100; }
            if (def.ai == "critter")
            {
                if (P2.Cheb(m.Pos, player.Pos) <= 3 && ActorSees(m, player, def.sight)) { StepAway(m, player.Pos); return 100; }
                if (rng.Chance(0.4)) RandomStep(m, 6);
                return 100;
            }
            bool reactive = def.ai == "neutral" || def.ai == "passive";
            if (def.ai == "ambush" && !m.aware)
            {
                if (P2.Cheb(m.Pos, player.Pos) <= 2 && !player.Has("stealth")) { m.aware = true; m.lostTurns = 0; if (CanSee(m)) Msg(def.name + " wyłania się z ukrycia!", MsgType.Bad); }
                else return 100;
            }
            Actor target = null;
            if (!reactive) target = FindTarget(m, def.sight);
            else if (m.provoked) target = ActorSees(m, player, def.sight + 3) ? player : null;
            if (m.summoned && m.faction == Faction.Player) target = FindTarget(m, def.sight);
            if (target != null)
            {
                if (!m.aware && target == player && CanSee(m)) Msg(def.name + " zauważa cię!", MsgType.Bad);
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
                // zdolności
                if (def.abilities.Count > 0 && m.abilityCd <= 0 && rng.Chance(def.abilityChance))
                {
                    var ab = db.Ability(rng.Pick(def.abilities));
                    if (ab != null)
                    {
                        int rng2 = ab.target == "self" ? 99 : ab.range;
                        if (dist <= rng2 && (dist <= 1 || Fov.LineOfSight(level, m.Pos, target.Pos)))
                        {
                            m.flipX = target.x < m.x;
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
                        if (!level.Blocked(p.x, p.y) && level.ActorAt(p.x, p.y) == null) { var s = SpawnMonster(rng.Pick(def.summons), p.x, p.y, true); if (s != null) { s.aware = true; count++; } }
                    }
                    if (count > 0 && CanSee(m)) Msg(def.name + " przyzywa sługi!", MsgType.Bad);
                    m.abilityCd = 8;
                    return 100;
                }
                // atak dystansowy
                if (def.ranged > 1 && dist > 1 && dist <= def.ranged && Fov.LineOfSight(level, m.Pos, target.Pos))
                {
                    m.flipX = target.x < m.x;
                    Fx("projectile", m.Pos, target.Pos, null, "#d0d0d0", 0, def.projectile ?? "arrow");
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
            if (m.aware)
            {
                m.lostTurns++;
                if (m.lostTurns < 12 && m.Pos != m.lastSeen && !def.tags.Contains("static")) { MoveToward(m, m.lastSeen); return 100; }
                if (m.lostTurns > 25) { m.aware = false; m.lostTurns = 0; }
            }
            if (def.tags.Contains("static")) return 100;
            if (P2.Cheb(m.Pos, m.home) > 8) MoveToward(m, m.home);
            else if (rng.Chance(0.25)) RandomStep(m, 5);
            return 100;
        }

        int NpcTurn(NpcActor n)
        {
            if (n.hostile)
            {
                var t = player;
                if (ActorSees(n, t, 9))
                {
                    int dist = P2.Cheb(n.Pos, t.Pos);
                    if (dist <= 1) { n.flipX = t.x < n.x; Attack(n, t); return 100; }
                    MoveToward(n, t.Pos); return 100;
                }
                if (rng.Chance(0.3)) RandomStep(n, n.wanderRadius);
                return 100;
            }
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
            }
            else
            {
                // cywile uciekają przed potworami
                foreach (var o in level.actors)
                    if (!o.dead && o is MonsterActor mo && (mo.def.ai == "aggressive" || mo.aware) && !mo.summoned && P2.Cheb(o.Pos, n.Pos) <= 3) { StepAway(n, o.Pos); return 100; }
            }
            if (n.role == "king" || n.role == "priest" || n.role == "innkeeper" || n.role == "smith" || n.role == "merchant" || n.role == "alchemist" || n.role == "captain" || n.role == "stablemaster")
            {
                if (P2.Cheb(n.Pos, n.home) > 1) MoveToward(n, n.home);
                return 100;
            }
            if (rng.Chance(0.2)) RandomStep(n, n.wanderRadius);
            return 100;
        }

        /// <summary>Ranny uciekinier porusza się wolniej: najwyżej 85% zwykłej szybkości postaci (da się go dogonić).</summary>
        int FleeCost(MonsterActor m) => (int)(100 * Math.Max(1f, m.def.speed / 85f));

        void MoveToward(Actor a, P2 target)
        {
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
            var path = PathFinder.Find(level, a.Pos, target, 1500);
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

        bool CanStep(Actor a, P2 p)
        {
            if (!level.map.In(p)) return false;
            if (level.ActorAt(p.x, p.y) != null) return false;
            var o = level.ObjectAt(p.x, p.y);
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
