using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        const string IslandBountyQuest = "sq_head_price";
        const string IslandFugitive = "fugitive_rolan";
        const string IslandSkeleton = "island_skeleton";
        const string IslandGhoul = "island_ghoul";
        const string IslandAmbushSeen = "rolan_ambush_seen";
        const int IslandAmbushRange = 6;

        bool UnseenIslandAmbush => level?.marks.ContainsKey("island_bounty") == true && Var(IslandAmbushSeen) == 0
            && CheckSavedQuestStage(IslandBountyQuest, "rescue");

        void DiscoverIslandBounty()
        {
            if (player.dead || !level.marks.TryGetValue("island_bounty", out var site)) return;

            if (UnseenIslandAmbush)
            {
                // W starszych zapisach walka mogła być rozpoczęta już przy lądowaniu.
                var rolan = level.actors.OfType<NpcActor>().FirstOrDefault(n => !n.dead && n.npcId == IslandFugitive);
                if (rolan == null || P2.Cheb(player.Pos, rolan.Pos) > IslandAmbushRange || !CanSee(rolan)) return;
            }
            else
            {
                if (!CheckSavedQuestStage(IslandBountyQuest, "search") || !IslandAmbushTileVisible(site)
                    || !TryStartIslandRescue(site)) return;
            }

            SetVar(IslandAmbushSeen, 1);
            autoPath = null;
            Msg("Ghul i szkielet osaczają człowieka z listu gończego. Rolan broni się przy resztkach rozbitej łodzi.", MsgType.Quest);
        }

        bool IslandAmbushTileVisible(P2 p) => P2.Cheb(player.Pos, p) <= IslandAmbushRange
            && level.map.visible[level.map.I(p.x, p.y)];

        bool TryStartIslandRescue(P2 site)
        {
            if (!CanPlaceNamedNpc(IslandFugitive, db.Location(level.locationId))) return false;
            var positions = P2.Dirs8.Select(d => site + d).Prepend(site).Where(p => !level.Blocked(p.x, p.y)
                && !level.map.G(p.x, p.y).water && level.ActorAt(p.x, p.y) == null && IslandAmbushTileVisible(p)).ToList();
            foreach (var rolan in positions)
            {
                var attackers = positions.Where(p => P2.Cheb(rolan, p) == 1).Take(2).ToArray();
                if (attackers.Length < 2) continue;

                var fugitive = CreateNpc(IslandFugitive, null, null, rolan.x, rolan.y, null, null, null, null, false, null);
                fugitive.hp = fugitive.maxHp * 3 / 4;
                SpawnMonster(IslandSkeleton, attackers[0].x, attackers[0].y, false);
                SpawnMonster(IslandGhoul, attackers[1].x, attackers[1].y, false);
                SetQuestStage(IslandBountyQuest, "rescue");
                return true;
            }
            return false;
        }

        void PlaceIslandBounty()
        {
            if (!level.marks.TryGetValue("island_bounty", out var site)) return;
            if (!state.quests.TryGetValue(IslandBountyQuest, out var run) || run.done || run.failed) return;

            var landing = level.entries["start"];
            if (run.stage == "rescue" || run.stage == "listen" || run.stage == "duel")
            {
                var fugitive = level.actors.OfType<NpcActor>().FirstOrDefault(n => !n.dead && n.npcId == IslandFugitive);
                if (fugitive == null && CanPlaceNamedNpc(IslandFugitive, db.Location(level.locationId)))
                {
                    fugitive = CreateNpc(IslandFugitive, null, null, site.x, site.y, null, null, null, null, false, null);
                    if (fugitive != null && run.stage == "rescue") fugitive.hp = fugitive.maxHp * 3 / 4;
                }
                if (fugitive != null)
                {
                    // Starsze zapisy miały obóz obok lądowiska.
                    if (P2.Cheb(fugitive.home, landing) < 8 && FindFreeSpotNear(site) is P2 p)
                    {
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
            PlaceBountyAttacker(IslandSkeleton, site, landing);
            PlaceBountyAttacker(IslandGhoul, site, landing);
        }

        void PlaceBountyAttacker(string id, P2 site, P2 landing)
        {
            if (Var(id + "_slain") > 0) return;
            var attacker = level.actors.OfType<MonsterActor>().FirstOrDefault(m => !m.dead && m.def.id == id);
            if (attacker != null && P2.Cheb(attacker.home, landing) >= 8) return;
            if (!(FindFreeSpotNear(site) is P2 position)) return;
            if (attacker == null) SpawnMonster(id, position.x, position.y, false);
            else { attacker.x = position.x; attacker.y = position.y; attacker.home = position; }
        }
    }
}
