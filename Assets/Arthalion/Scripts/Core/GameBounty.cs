using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        void DiscoverIslandBounty()
        {
            if (player.dead || !level.marks.TryGetValue("island_bounty", out var site) || P2.Cheb(player.Pos, site) > 6
                || !level.map.visible[level.map.I(site.x, site.y)] || !CheckSavedQuestStage("sq_head_price", "search")) return;

            SetQuestStage("sq_head_price", "rescue");
            PlaceIslandBounty();
            autoPath = null;
            Msg("Ghul i szkielet osaczają człowieka z listu gończego. Rolan broni się przy resztkach rozbitej łodzi.", MsgType.Quest);
        }

        void PlaceIslandBounty()
        {
            if (!level.marks.TryGetValue("island_bounty", out var site)) return;
            const string quest = "sq_head_price";
            const string fugitiveId = "fugitive_rolan";
            if (!state.quests.TryGetValue(quest, out var run) || run.done || run.failed) return;

            var landing = level.entries["start"];
            if (run.stage == "rescue" || run.stage == "listen" || run.stage == "duel")
            {
                var fugitive = level.actors.OfType<NpcActor>().FirstOrDefault(n => !n.dead && n.npcId == fugitiveId);
                if (fugitive == null && CanPlaceNamedNpc(fugitiveId, db.Location(level.locationId)))
                {
                    var p = FreeSpotNear(site);
                    fugitive = CreateNpc(fugitiveId, null, null, p.x, p.y, null, null, null, null, false, null);
                    if (run.stage == "rescue") fugitive.hp = fugitive.maxHp * 3 / 4;
                }
                if (fugitive != null)
                {
                    // Starsze zapisy miały obóz obok lądowiska.
                    if (P2.Cheb(fugitive.home, landing) < 8)
                    {
                        var p = FreeSpotNear(site);
                        fugitive.x = p.x; fugitive.y = p.y; fugitive.home = p;
                    }
                    if (run.stage == "duel")
                    {
                        fugitive.hostile = true;
                        fugitive.faction = Faction.Bandit;
                    }
                    site = fugitive.home;
                }
            }
            if (run.stage != "rescue" && run.stage != "recover" && run.stage != "report_head") return;

            // Pokonani napastnicy nie wracają, nawet gdy po kilku dniach gra zaludni poziom od nowa.
            PlaceBountyAttacker("island_skeleton", site, landing);
            PlaceBountyAttacker("island_ghoul", site, landing);
        }

        void PlaceBountyAttacker(string id, P2 site, P2 landing)
        {
            if (Var(id + "_slain") > 0) return;
            var attacker = level.actors.OfType<MonsterActor>().FirstOrDefault(m => !m.dead && m.def.id == id);
            if (attacker != null && P2.Cheb(attacker.home, landing) >= 8) return;
            var position = FreeSpotNear(site);
            if (attacker == null) SpawnMonster(id, position.x, position.y, false);
            else { attacker.x = position.x; attacker.y = position.y; attacker.home = position; }
        }
    }
}
