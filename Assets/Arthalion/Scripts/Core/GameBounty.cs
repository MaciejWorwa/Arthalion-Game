using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        void PlaceIslandBounty()
        {
            if (level.locationId != "wyspy_przekletych" || level.depth != 0) return;
            const string quest = "sq_head_price";
            const string fugitiveId = "fugitive_rolan";
            if (!state.quests.TryGetValue(quest, out var run) || run.done || run.failed) return;

            var landing = level.entries["start"];
            var fugitive = level.actors.OfType<NpcActor>().FirstOrDefault(n => !n.dead && n.npcId == fugitiveId);
            if ((run.stage == "search" || run.stage == "rescue" || run.stage == "listen" || run.stage == "duel")
                && fugitive == null && CanPlaceNamedNpc(fugitiveId, db.Location(level.locationId)))
            {
                var p = FreeSpotNear(landing + new P2(2, 0));
                fugitive = CreateNpc(fugitiveId, null, null, p.x, p.y, null, null, null, null, false, null);
                if (run.stage == "search" || run.stage == "rescue") fugitive.hp = fugitive.maxHp * 3 / 4;
            }
            if (run.stage == "duel" && fugitive != null)
            {
                fugitive.hostile = true;
                fugitive.faction = Faction.Bandit;
            }
            if (run.stage == "search")
            {
                SetQuestStage(quest, "rescue");
                Msg("Tuż przy miejscu lądowania ghul i szkielet osaczają człowieka z listu gończego. Rolan broni się przy resztkach rozbitej łodzi.", MsgType.Quest);
            }
            if (run.stage != "rescue" && run.stage != "recover" && run.stage != "report_head") return;

            // Pokonani napastnicy nie wracają, nawet gdy po kilku dniach gra zaludni poziom od nowa.
            PlaceBountyAttacker("island_skeleton", landing + new P2(3, -1));
            PlaceBountyAttacker("island_ghoul", landing + new P2(3, 1));
        }

        void PlaceBountyAttacker(string id, P2 position)
        {
            if (Var(id + "_slain") > 0 || level.actors.OfType<MonsterActor>().Any(m => !m.dead && m.def.id == id)) return;
            SpawnMonster(id, position.x, position.y, true);
        }
    }
}
