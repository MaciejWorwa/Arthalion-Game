namespace Arthalion
{
    public partial class MapGenerator
    {
        internal const int JondurCookDepth = 2, JondurCampDepth = 3;
        internal const int JondurCookSpawn = 9299;
        internal const int JondurCampFirstSpawn = 9300, JondurCampLastSpawn = 9303;

        void AddJondurMineExtension()
        {
            // Zachowaj dawny skarbiec drugiego poziomu i dołóż zejście dopiero po jego wygenerowaniu.
            var treasure = lv.objects.Find(o => o.data == "treasure");
            var start = lv.entries["start"];
            var reachable = ReachableFrom(lv, start, respectCorners: true);
            var anchor = treasure == null ? start : new P2(treasure.x, treasure.y);
            P2? stairs = null;
            int nearest = int.MaxValue;
            for (int y = 1; y < m.h - 1; y++)
                for (int x = 1; x < m.w - 1; x++)
                {
                    var p = new P2(x, y);
                    int distance = P2.Cheb(p, anchor);
                    if (distance >= nearest || !reachable[m.I(x, y)] || lv.Blocked(x, y)
                        || lv.ObjectAt(x, y) != null || lv.entries.ContainsValue(p)
                        || lv.spawns.Exists(sp => sp.x == x && sp.y == y)) continue;
                    stairs = p;
                    nearest = distance;
                }
            if (!(stairs is P2 descent)) return;
            lv.AddObject("stairs_down", descent.x, descent.y, "stairs_down", false, false);
            lv.entries["stairs_down"] = descent;
            var campLabel = lv.AddLabel("Zejście do obozu morgrasów", descent.x, descent.y, "landmark");
            campLabel.cond = "flag:morgras_camp_known|queststarted:sq_morgras_cook";
            campLabel.showUnexplored = true;

            if (JondurCookSpot(start, descent) is P2 cook)
            {
                lv.spawns.Add(new SpawnPoint { id = JondurCookSpawn, x = cook.x, y = cook.y, monster = "morgras_cook", restoreMissing = true });
                for (int i = 0; i < 2; i++)
                {
                    if (!(StoryObjectSpot(cook) is P2 root)) break;
                    var rootPlant = lv.AddObject("plant", root.x, root.y, db.plants["skalokorzen"].sprite, false, false);
                    rootPlant.data = "skalokorzen";
                    questPlantIds.Add(rootPlant.id);   // korzenie dla kucharza morgrasów – zadanie, bez przerzedzania
                }
            }
        }

        P2? JondurCookSpot(P2 start, P2 descent)
        {
            var route = PathFinder.Find(lv, start, descent, ignoreActors: true, allowTargetBlocked: false);
            if (route == null) return StoryObjectSpot(start);
            var midpoint = route[(route.Count - 1) / 2];
            foreach (var dir in P2.Dirs8)
            {
                var p = midpoint + dir;
                if (!m.In(p) || lv.Blocked(p.x, p.y) || lv.BlocksDiagonalStep(midpoint.x, midpoint.y, p.x, p.y)
                    || route.Contains(p) || lv.entries.ContainsValue(p) || lv.ObjectAt(p.x, p.y) != null
                    || lv.spawns.Exists(sp => sp.x == p.x && sp.y == p.y)) continue;
                return p;
            }

            // W wąskim chodniku zrób wnękę przy trasie, żeby Krag nie blokował przejścia.
            foreach (var dir in P2.Dirs4)
            {
                var p = midpoint + dir;
                if (p.x <= 0 || p.y <= 0 || p.x >= m.w - 1 || p.y >= m.h - 1
                    || m.F(p.x, p.y).id != "rock_wall" || lv.ObjectAt(p.x, p.y) != null) continue;
                m.SetF(p.x, p.y, null);
                return p;
            }
            return StoryObjectSpot(midpoint);
        }

        Level GenerateJondurCamp(long seed)
        {
            Init(34, 26, seed, "dungeon_mine");
            lv.dark = true;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    bool chamber = x >= 8 && x <= 29 && y >= 5 && y <= 21;
                    bool gallery = x >= 3 && x <= 9 && y >= 11 && y <= 15;
                    m.SetG(x, y, "cave_floor");
                    m.SetF(x, y, chamber || gallery ? null : "rock_wall");
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                }

            lv.AddObject("stairs_up", 4, 13, "stairs_up", false, false);
            lv.entries["start"] = lv.entries["stairs_up"] = new P2(5, 13);
            lv.AddObject("campfire", 16, 13, "campfire", true, false).name = "Ognisko morgrasów";
            m.SetF(11, 8, "tent");
            m.SetF(14, 19, "tent");
            m.SetF(25, 17, "tent");
            m.SetF(22, 10, "tent");
            lv.AddLabel("Skórzany namiot wodza", 22, 10, "landmark", 23, 11);
            m.SetF(10, 16, "crate");
            m.SetF(19, 17, "support_beam");
            m.SetF(24, 13, "brazier");
            for (int y = 6; y <= 9; y++) m.SetF(20, y, "rock_wall");

            var chest = lv.AddObject("chest", 21, 10, "chest", true, false);
            chest.name = "Kufer wodza";
            chest.data = "treasure";
            chest.data2 = "jondur_camp";
            chest.items.Add(new ItemStack("morgras_ripper"));

            lv.spawns.Add(new SpawnPoint { id = JondurCampFirstSpawn, x = 16, y = 10, monster = ld.dungeon.boss });
            lv.spawns.Add(new SpawnPoint { id = JondurCampFirstSpawn + 1, x = 12, y = 7, monster = "morgras" });
            lv.spawns.Add(new SpawnPoint { id = JondurCampFirstSpawn + 2, x = 13, y = 17, monster = "morgras" });
            lv.spawns.Add(new SpawnPoint { id = JondurCampLastSpawn, x = 16, y = 16, monster = "morgras" });
            return lv;
        }
    }
}
