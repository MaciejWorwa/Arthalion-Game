using System;

namespace Arthalion
{
    public partial class Game
    {
        bool InJondurCamp => level?.locationId == "jondur" && level.depth == MapGenerator.JondurCampDepth;
        bool JondurCampTruce => Var("morgras_camp_truce") > 0 && Var("morgras_camp_betrayed") == 0;

        bool IsJondurCampMember(MonsterActor m) => InJondurCamp
            && m.spawnId >= MapGenerator.JondurCampFirstSpawn && m.spawnId <= MapGenerator.JondurCampLastSpawn;

        internal bool IsJondurCampChest(MapObject o) => InJondurCamp && o.data2 == "jondur_camp";

        double JondurCampNoticeChance(MonsterActor m)
        {
            if (!IsJondurCampMember(m) || m.dead || m.Has("sleep") || m.Has("stun") || m.Has("paralyze")) return 0;
            if (!m.Has("blind") && ActorSees(m, player, m.def.sight)) return 1;

            int distance = P2.Cheb(m.Pos, player.Pos);
            if (distance > 4) return 0;
            // Bliscy wartownicy mogą usłyszeć przeszukiwanie kufra także za załomem.
            double chance = 0.55 - Math.Max(0, distance - 1) * 0.08;
            if (player.Has("stealth")) chance -= 0.15 + stats.Skill("stealth") / 400.0;
            return Math.Max(0.08, chance);
        }

        int JondurCampContainerRisk()
        {
            if (!JondurCampTruce) return 0;
            double safe = 1;
            foreach (var actor in level.actors)
                if (actor is MonsterActor m) safe *= 1 - JondurCampNoticeChance(m);
            return (int)Math.Round((1 - safe) * 100);
        }

        MonsterActor JondurCampWitness()
        {
            if (!JondurCampTruce) return null;
            foreach (var actor in level.actors)
                if (actor is MonsterActor m)
                {
                    double chance = JondurCampNoticeChance(m);
                    if (chance >= 1 || (chance > 0 && rng.Chance(chance))) return m;
                }
            return null;
        }

        void BreakJondurCampTruce(string reason)
        {
            if (!JondurCampTruce) return;
            SetVar("morgras_camp_betrayed", 1);
            BreakStealth();
            autoPath = null;
            foreach (var actor in level.actors)
                if (actor is MonsterActor m && IsJondurCampMember(m) && !m.dead)
                {
                    m.aware = true;
                    m.lastSeen = player.Pos;
                    m.lostTurns = 0;
                }
            Msg(reason, MsgType.Bad);
        }
    }
}
