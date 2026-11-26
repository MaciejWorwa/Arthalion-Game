using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class MapGenerator
    {
        void PlaceTowerEntrance(LocationDef d)
        {
            if (d.tower.entrance == "story" || lv.entries.ContainsKey("stairs_up")) return;
            var start = lv.entries["start"];
            var reach = ReachableFrom(lv, start);
            int cx = m.w / 2, cy = m.h / 2 - 8;
            P2? site = null;
            int best = int.MaxValue;
            for (int y = 3; y < m.h - 3; y++)
                for (int x = 3; x < m.w - 3; x++)
                {
                    int distance = Math.Abs(x - cx) + Math.Abs(y - cy);
                    if (distance >= best || !reach[m.I(x, y)] || !reach[m.I(x, y + 1)]
                        || !m.TileWalkable(x, y + 1) || !OpenEntranceSpot(x, y)
                        || lv.spawns.Exists(sp => P2.Cheb(new P2(x, y), new P2(sp.x, sp.y)) <= 1))
                        continue;
                    site = new P2(x, y);
                    best = distance;
                }
            if (site is P2 p) PlaceTowerStairs(d.tower, p.x, p.y);
        }

        void PlaceTowerStairs(DungeonDef tower, int x, int y)
        {
            string sprite = tower.theme == "crypt" ? "tower_gate_stone" : "tower_gate_sand";
            lv.AddObject("stairs_up", x, y, sprite).name = tower.name;
            lv.entries["stairs_up"] = new P2(x, y + 1);
            lv.AddLabel(tower.name, x, y - 1, "dungeon", x, y + 1);
        }

        Level GenerateTower(LocationDef d, int depth, int floor, long seed)
        {
            var tower = d.tower;
            bool last = floor == tower.levels;
            bool roof = last && tower.openRoof;
            bool sandstone = tower.theme == "ruins" || tower.theme == "lanar";
            Init(30, 25, seed, roof ? d.biome : "dungeon_" + tower.theme);
            lv.dark = !roof;

            string paving = sandstone ? "sandstone_floor" : "stone_floor";
            string wall = sandstone ? "wall_sandstone" : "wall_stone";
            string brokenWall = sandstone ? "ruin_wall_sand" : "ruin_wall";
            // Obrys wieży i szyby schodów pokrywają się na sąsiednich piętrach.
            var footprint = new RectI(6, 4, 18, 17);
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int dx = Math.Min(x - footprint.x, footprint.x + footprint.w - 1 - x);
                    int dy = Math.Min(y - footprint.y, footprint.y + footprint.h - 1 - y);
                    bool edge = dx == 0 || dy == 0 || dx + dy == 1;
                    bool missing = roof && ((x >= 21 && y <= 6) || (x == 23 && y >= 10 && y <= 13));
                    bool inside = dx >= 0 && dy >= 0 && dx + dy > 0 && !missing;
                    m.SetG(x, y, inside ? paving : "tower_drop");
                    if (inside && edge)
                        m.SetF(x, y, roof ? brokenWall : (x % 6 == 3 || y % 6 == 3 ? wall + "_window" : wall));
                    m.variant[m.I(x, y)] = (byte)(sandstone ? 2 * rng.Next(2) : rng.Next(4));
                }

            var south = new P2(10, 17);
            var north = new P2(20, 8);
            P2 down = floor % 2 == 1 ? south : north;
            P2 up = floor % 2 == 1 ? north : south;
            PlaceTowerFlight(down, false, floor == 1 ? "Zejście do podstawy wieży" : "Schody na piętro " + (floor - 1));
            lv.entries["start"] = lv.entries["stairs_down"];
            if (!last) PlaceTowerFlight(up, true, "Schody na piętro " + (floor + 1));

            if (last && tower.treasure.Count > 0)
            {
                // Skarbiec po schodach ma ten sam identyfikator co w dawnym Gravefell.
                var chest = new P2(15, 17);
                AddChest(chest, 2, false);
                var treasure = lv.ObjectAt(chest.x, chest.y);
                treasure.data = "treasure";
                foreach (var t in tower.treasure)
                    if (rng.Chance(t.chance)) treasure.items.Add(new ItemStack(t.item, rng.Range(t.min, Math.Max(t.min, t.max))));
            }

            if (!last)
            {
                // Na pierwszym piętrze boczne przejścia łączą się z główną nawą.
                for (int x = 9; x <= 20; x++)
                    if (x <= 12 || x >= 17) m.SetF(x, 12, floor == 1 ? wall : brokenWall);
                foreach (int x in new[] { 8, 11, 18, 21 })
                {
                    if (sandstone) m.SetF(x, 5, floor == 1 ? "crate" : "weapon_rack");
                    else lv.AddObject("decoration", x, 5, "tower_books", true).name = "Regał z księgami";
                    m.SetF(x, 19, sandstone ? (floor == 1 ? "bench" : "banner") : "coffin");
                }
            }
            if (!roof)
            {
                foreach (var p in new[] { new P2(8, 10), new P2(21, 10), new P2(8, 15), new P2(21, 15) })
                    m.SetF(p.x, p.y, sandstone ? "brazier" : "candles");
            }

            var boss = roof ? new P2(16, 8) : new P2(15, 15);
            if (last && !string.IsNullOrEmpty(tower.boss))
            {
                int id = tower.boss == "great_vulture" ? VultureSpawnId : 9000 + depth;
                lv.spawns.Add(new SpawnPoint { id = id, x = boss.x, y = boss.y, monster = tower.boss });
                if (!string.IsNullOrEmpty(tower.bossScript))
                    lv.AddObject("special", boss.x + 1, boss.y, "lanar_sigil").script = tower.bossScript;
                if (tower.boss == "great_vulture")
                {
                    var nest = new P2(boss.x, boss.y - 1);
                    // Gniazdo da się przeszukać: świecidła i dary goblinów, losowane osobnym generatorem (reszta piętra bez zmian).
                    var nestObject = lv.AddObject("corpse", nest.x, nest.y, "vulture_nest");
                    nestObject.name = "Gniazdo Wielkiego Sępa";
                    nestObject.data = "vulture_nest";
                    nestObject.items.AddRange(VultureNestLoot(db, new Rng(genSeed * 211 + VultureSpawnId)));
                    lv.AddLabel("Gniazdo Wielkiego Sępa", nest.x, nest.y, "landmark");
                    MarkRogodziobNest(nest);
                    foreach (var p in new[] { new P2(10, 6), new P2(11, 6), new P2(20, 7), new P2(21, 7), new P2(22, 10), new P2(21, 11), new P2(22, 13), new P2(20, 16) })
                        m.SetF(p.x, p.y, "rubble");
                }
                else
                {
                    for (int x = 13; x <= 17; x++)
                        for (int y = 14; y <= 18; y++) m.SetG(x, y, "carpet");
                    m.SetF(12, 17, "candles");
                    m.SetF(18, 17, "candles");
                }
            }

            for (int i = 0; tower.monsters.Count > 0 && (!roof || !last) && i < 3 + tower.danger; i++)
            {
                var p = P2Random((x, y) => P2.Cheb(new P2(x, y), down) >= 6
                    && P2.Cheb(new P2(x, y), up) > 1
                    && !lv.spawns.Exists(sp => P2.Cheb(new P2(x, y), new P2(sp.x, sp.y)) < 2));
                if (p.x < 0) break;
                lv.spawns.Add(new SpawnPoint { id = spawnCounter++, x = p.x, y = p.y, monster = rng.Weighted(tower.monsters) });
            }
            return lv;
        }

        internal const int VultureSpawnId = 8200;

        /// <summary>Zawartość gniazda Wielkiego Sępa: jedno–dwa świecidła (pierścień, amulet, kamień runiczny), błyskotki
        /// i talary, które gobliny znoszą ptakowi, oraz ich dary – suszone mięso, pióra kurhańca.</summary>
        internal static List<ItemStack> VultureNestLoot(GameDB db, Rng r)
        {
            var loot = new List<ItemStack>();
            void Add(string id, int count)
            {
                if (count <= 0 || !db.items.ContainsKey(id)) return;
                var same = loot.Find(s => s.id == id);
                if (same != null) same.count += count;
                else loot.Add(new ItemStack(id, count));
            }
            var shinies = new Dictionary<string, float>
            {
                ["silver_ring"] = 4f, ["rune_stone"] = 4f, ["amber_amulet"] = 2.5f,
                ["ring_vigor"] = 1f, ["ring_focus"] = 1f, ["ring_shadow"] = 1f, ["night_wanderer_ring"] = 0.4f,
            };
            string shiny = r.Weighted(shinies);
            Add(shiny, shiny == "rune_stone" ? r.Range(1, 2) : 1);
            if (r.Chance(0.4))
            {
                shinies.Remove(shiny);
                shiny = r.Weighted(shinies);
                Add(shiny, 1);
            }
            Add("goblin_trinket", r.Range(2, 5));
            Add("gold", r.Range(25, 80));
            var gifts = new Dictionary<string, float> { ["dried_meat"] = 3f, ["kurhaniec_feathers"] = 1.5f };
            string gift = r.Weighted(gifts);
            Add(gift, gift == "dried_meat" ? r.Range(2, 5) : r.Range(1, 3));
            if (r.Chance(0.35)) Add("dried_meat", r.Range(1, 3));
            return loot;
        }

        void PlaceTowerFlight(P2 p, bool ascending, string name)
        {
            string kind = ascending ? "stairs_up" : "stairs_down";
            var approach = new P2(p.x + (ascending ? -1 : 1), p.y);
            lv.AddObject(kind, p.x, p.y, kind).name = name;
            lv.entries[kind] = approach;
            lv.AddLabel(name, p.x, p.y, "dungeon", approach.x, approach.y);
        }
    }
}
