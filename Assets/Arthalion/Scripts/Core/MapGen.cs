// Arthalion RPG - proceduralny generator map lokacji. Ten sam seed = ta sama mapa (stan zapisywany jako różnice).
// Typy: miasto/stolica (mury, ulice, zamek), wieś/osada/port/fort, dzicz (las, bagno, góry, pustynia, step),
// ruiny, obóz, lochy (jaskinia, kopalnia, krypta, ruiny lanarskie, lód, wulkan), pole bitwy w podróży, Wymiar Umarłych.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class RectI
    {
        public int x, y, w, h;
        public RectI(int x, int y, int w, int h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public int cx => x + w / 2; public int cy => y + h / 2;
        public bool Overlaps(RectI o, int margin) => x - margin < o.x + o.w && x + w + margin > o.x && y - margin < o.y + o.h && y + h + margin > o.y;
        public bool Contains(int px, int py) => px >= x && py >= y && px < x + w && py < y + h;
    }

    public class Building
    {
        public string type;          // inn, temple, smith, alchemist, shop, house, stable, castle, barracks, guild, herbalist, warehouse
        public RectI r;
        public P2 door;
        public int doorSide = -1;    // 0 = północ, 1 = wschód, 2 = południe, 3 = zachód
        public string god;
        public string name;          // nazwa na mapie i na szyldzie
        public string wall;
        public string roofMaterial;
        public bool carved;
        public List<P2> npcSpots = new List<P2>();
    }

    public partial class MapGenerator
    {
        internal const string ThrandurId = "kosciarz_thrandur";

        readonly GameDB db;
        Rng rng;
        Level lv;
        MapGrid m;
        BiomeDef biome;
        LocationDef ld;
        bool winter;
        int spawnCounter;
        List<Building> buildings = new List<Building>();
        List<RectI> walledAreas = new List<RectI>();   // obwody murów i palisad bieżącej mapy (dom na sprzedaż wybiera dom w murach)
        long genSeed;
        readonly HashSet<int> questPlantIds = new HashSet<int>();   // rośliny wymagane przez zadania – nie podlegają przerzedzaniu
        readonly HashSet<int> roadCells = new HashSet<int>();      // także drogi z kafla używanego na naturalnym podłożu

        public MapGenerator(GameDB db) { this.db = db; }

        BiomeDef Biome(string id) => db.biomes.TryGetValue(id ?? "plains", out var b) ? b : (db.biomes.TryGetValue("plains", out var p) ? p : new BiomeDef { id = "plains" });

        void Init(int w, int h, long seed, string biomeId, LocationDef climateLocation = null)
        {
            rng = new Rng(seed);
            genSeed = seed;
            questPlantIds.Clear();
            roadCells.Clear();
            lv = new Level();
            m = new MapGrid(db, w, h);
            lv.map = m;
            biome = Biome(biomeId);
            lv.biome = biome.id;
            lv.snowFree = (climateLocation ?? ld)?.SnowFree == true;
            spawnCounter = 0;
            buildings.Clear();
            walledAreas.Clear();
            roofStyle = null;
            roadTile = null;
        }

        // ================================================================= wejście
        public Level Generate(LocationDef def, int depth, long seed, bool isWinter)
            => Generate(def, depth, seed, isWinter, legacySettlement: false);

        internal Level Generate(LocationDef def, int depth, long seed, bool isWinter, bool legacySettlement, bool legacyArgentGuild = false, bool legacyLandmarks = false)
        {
            ld = def; winter = isWinter;
            Level res = null;
            List<RectI> dungeonRooms = null;
            int floor = def.TowerFloor(depth);
            bool jondurCamp = def.id == "jondur" && depth == JondurCampDepth;
            if (def.id == "warsztat_prochmistrza") res = GeneratePowderWorkshop(seed);
            else if (def.id == PowderGalleryId) res = GeneratePowderGallery(seed);
            else if (def.id == "gaj_druidow" && depth == 0) res = GenerateDruidGrove(seed);
            else if (def.id == ArenaLocationId && depth == 0) res = GenerateAmphitheater(seed);
            else if (jondurCamp) res = GenerateJondurCamp(seed);
            else if (floor > 0) res = GenerateTower(def, depth, floor, seed);
            else if (depth > 0 && def.dungeon != null) res = GenerateDungeon(def, depth, seed, out dungeonRooms);
            else if (depth == 0 && !legacySettlement) res = GenerateCustomSettlement(def, seed, legacyArgentGuild, legacyLandmarks);
            if (res == null)
            {
                switch (def.type)
                {
                    case "capital": case "city": res = GenerateCity(def, seed, legacySettlement && def.id == "argent"); break;
                    case "village": case "town": case "port": case "fort": res = GenerateVillage(def, seed); break;
                    case "camp": res = GenerateCamp(def, seed); break;
                    case "ruin": res = GenerateWild(def, seed, true); break;
                    default: res = GenerateWild(def, seed, false); break;
                }
            }
            if (depth == 0 && def.bosses.Count > 0)
            {
                var start = res.entries.TryGetValue("start", out var sp0) ? sp0 : new P2(res.map.w / 2, res.map.h / 2);
                int bi = 0;
                foreach (var b in def.bosses)
                {
                    P2 p = new P2(-1, -1);
                    for (int t = 0; t < 400; t++)
                    {
                        int x = rng.Range(4, res.map.w - 5), y = rng.Range(4, res.map.h - 5);
                        if (!res.map.TileWalkable(x, y) || res.map.zone[res.map.I(x, y)] != 0 || res.ObjectAt(x, y) != null) continue;
                        if (P2.Cheb(new P2(x, y), start) < Math.Min(25, res.map.w / 3)) continue;
                        p = new P2(x, y); break;
                    }
                    if (p.x >= 0) res.spawns.Add(new SpawnPoint { id = 8000 + bi, x = p.x, y = p.y, monster = b });
                    bi++;
                }
            }
            // Zachowaj identyfikatory obiektów zapisywanych po trzech dawnych tabliczkach.
            if (depth == 0 && def.id == "smocze_lasy") res.nextObjectId += 3;
            if (depth == 0 && res.settlement) KeepSettlementStartClear();
            PlaceStoryObjects(def, depth);
            if (depth == 0 && def.house != null) PlaceHouseForSale(def, seed);
            if (floor == 0 && !jondurCamp) PlaceTraps(def, depth, seed);
            if (depth == 0 && def.id == "szary_jezyk") AddGreyTongueShallows(seed);
            if (dungeonRooms != null && def.dungeon.id == "slono_harbor") FloodHarborRooms(dungeonRooms);
            if (dungeonRooms != null && def.dungeon.id is "cistern_drains" or "veymark_tunnels") BuildCisternReservoir(dungeonRooms);
            // Append the new veins after existing objects so their IDs stay stable in saved games.
            if (def.id == "kazallach" && depth > 0) PlaceKazallachVeins();
            // szczątki smoków (Dolina Kości) i juki Łowców Smoków (Smocze Lasy) – też na końcu, osobnym losowaniem
            if (depth == 0 && (def.id == "dolina_kosci" || def.id == "smocze_lasy")) PlaceDragonRemains(def);
            BalanceSpawns(def, depth, seed);
            if (def.id == "jondur" && depth == JondurCookDepth) AddJondurMineExtension();
            PlaceStoryObjects(def, depth, late: true);
            if (depth == 0) PlaceQuestTrails(def.id);
            if (depth == 0 && def.id == "wyspy_przekletych")
            {
                var site = RemoteStorySpot(lv.entries["start"], preferred: new P2(m.w / 2, m.h / 3), fits: IslandBountySiteFits);
                if (site is P2 p) lv.marks["island_bounty"] = p;
            }
            if (def.dungeon?.id == "wrota_halls" && depth == def.UndergroundLevels) BuildDeathGateChamber();
            if (depth == 0 && def.tower != null) PlaceTowerEntrance(def);
            if (depth == 0 && res.settlement && !legacySettlement && !legacyLandmarks) PaveSettlementApproaches();
            foreach (var chest in res.objects)
                if (chest.kind == "chest") AddAlchemyBookToChest(db, chest, new Rng(seed * 997 + chest.id * 104729L + 53), def.id);
            if (depth == 0 && def.id == "kaldorn") AddKaldornAmphitheaterGate();   // ostatni obiekt mapy – identyfikatory dawnych obiektów bez zmian
            res.locationId = def.id;
            res.depth = depth;
            res.floor = floor;
            res.name = floor > 0 ? def.tower.name + " – piętro " + floor
                : depth > 0 ? (def.dungeon?.name ?? def.name) + " – poziom " + depth : def.name;
            if (floor > 0 && floor <= def.tower.floorNames.Count) res.name += " · " + def.tower.floorNames[floor - 1];
            if (jondurCamp) res.name += " · Obóz morgrasów";
            // Przerzedź daktylowce po generacji, aby zachować identyfikatory obiektów w zapisach.
            long palmSeed = seed ^ Rng.Hash("date_palm");
            res.objects.RemoveAll(o => o.kind == "plant" && o.data == "date_palm" && U.Noise(palmSeed, o.x, o.y) < 0.2f);
            ThinIngredientPlants(res, seed);
            ClearCrossingVegetation();
            FixTrapPlacement(depth);
            PlacePlantTrees();
            return res;
        }

        void PlacePlantTrees()
        {
            bool[] reachable = null;
            var start = lv.entries.TryGetValue("start", out var entry) ? entry : new P2(m.w / 2, m.h / 2);

            bool CanPlantTree(MapObject plant, int x, int y)
            {
                var p = new P2(x, y);
                return m.TileWalkable(x, y) && !m.HasF(x, y) && !m.G(x, y).water
                    && reachable[m.I(x, y)] && m.zone[m.I(x, y)] == 0
                    && !roadCells.Contains(m.I(x, y)) && !IsRoadNear(x, y) && !CrossingGround(m.GId(x, y))
                    && m.GId(x, y) != "farmland" && !lv.entries.ContainsValue(p)
                    && !lv.objects.Exists(o => o != plant && o.x == x && o.y == y)
                    && CanWalkAround(p);
            }

            for (int i = lv.objects.Count - 1; i >= 0; i--)
            {
                var plant = lv.objects[i];
                if (plant.kind != "plant" || !db.plants.TryGetValue(plant.data ?? "", out var def) || def.tree == null) continue;

                reachable ??= ReachableFrom(lv, start, respectCorners: true);
                // Zachowaj ID z istniejących zapisów. Przenieś drzewo tylko wtedy, gdy koliduje z otoczeniem.
                if (!CanPlantTree(plant, plant.x, plant.y))
                {
                    var origin = plant.Pos();
                    P2? nearest = null;
                    int bestDistance = int.MaxValue;
                    for (int y = 1; y < m.h - 1; y++)
                        for (int x = 1; x < m.w - 1; x++)
                        {
                            int distance = P2.Cheb(origin, new P2(x, y));
                            if (distance >= bestDistance || !CanPlantTree(plant, x, y)) continue;
                            nearest = new P2(x, y);
                            bestDistance = distance;
                        }
                    if (!(nearest is P2 spot)) { lv.objects.RemoveAt(i); continue; }
                    plant.x = spot.x;
                    plant.y = spot.y;
                }

                string tree = def.tree;
                if (tree == "tree_pine" && winter && !lv.snowFree && db.tiles.ContainsKey("tree_snow")) tree = "tree_snow";
                m.SetF(plant.x, plant.y, tree);
            }
        }

        bool CanWalkAround(P2 tree)
        {
            // Sąsiednie pola muszą pozostać połączone, gdy środek zajmie drzewo.
            var adjacent = new HashSet<P2>();
            var queue = new Queue<P2>();
            var seen = new HashSet<P2> { tree };
            foreach (var dir in P2.Dirs8)
            {
                var p = tree + dir;
                if (lv.Blocked(p.x, p.y) || lv.BlocksDiagonalStep(tree.x, tree.y, p.x, p.y)) continue;
                adjacent.Add(p);
                if (queue.Count == 0) { queue.Enqueue(p); seen.Add(p); }
            }
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                adjacent.Remove(from);
                if (adjacent.Count == 0) return true;
                foreach (var dir in P2.Dirs8)
                {
                    var p = from + dir;
                    if (P2.Cheb(tree, p) > 2 || lv.Blocked(p.x, p.y)
                        || lv.BlocksDiagonalStep(from.x, from.y, p.x, p.y) || !seen.Add(p)) continue;
                    queue.Enqueue(p);
                }
            }
            return false;
        }

        /// <summary>
        /// Przerzedza rośliny (zioła, grzyby, daktylowce) i olbrzymie grzyby – składniki alchemiczne – po wygenerowaniu mapy, więc losowania,
        /// identyfikatory obiektów i dawne zapisy zostają bez zmian. Z każdego gatunku zostaje <c>PlantDef.spawnKeep</c> sztuk
        /// (pospolite ~70%, rzadkie i cenne ~60%), z olbrzymich grzybów – <c>Game.GiantMushroomKeep</c>. Rośliny zadaniowe zostają.
        /// </summary>
        void ThinIngredientPlants(Level res, long seed)
        {
            long plantSeed = seed ^ Rng.Hash("plant_thin");
            res.objects.RemoveAll(o => o.kind == "plant" && !questPlantIds.Contains(o.id)
                && db.plants.TryGetValue(o.data ?? "", out var pd) && pd.spawnKeep < 1f && U.Noise(plantSeed, o.x, o.y) >= pd.spawnKeep);
            long mushroomSeed = seed ^ Rng.Hash("mushroom_thin");
            var map = res.map;
            for (int y = 0; y < map.h; y++)
                for (int x = 0; x < map.w; x++)
                    if (map.HasF(x, y) && map.FId(x, y) == Game.GiantMushroom && U.Noise(mushroomSeed, x, y) >= Game.GiantMushroomKeep)
                        map.SetF(x, y, null);
        }

        static bool CrossingGround(string tile) => tile is "bridge" or "bridge_east" or "bridge_south" or "bridge_stone"
            or "dock" or "iron_walkway" or "suspended_deck" or "suspended_edge";

        bool CrossingOrApproach(int x, int y)
        {
            if (CrossingGround(m.GId(x, y))) return true;
            if (!RoadTile(x, y)) return false;
            foreach (var dir in P2.Dirs4)
                if (m.In(x + dir.x, y + dir.y) && CrossingGround(m.GId(x + dir.x, y + dir.y))) return true;
            return false;
        }

        void ClearCrossingVegetation()
        {
            // Oczyść po generowaniu, aby zachować losowania mapy i ID obiektów w starszych zapisach.
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    if (!m.HasF(x, y)) continue;
                    string feature = m.FId(x, y);
                    if ((feature.StartsWith("tree_", StringComparison.Ordinal) || feature.StartsWith("flowers_", StringComparison.Ordinal)
                        || feature is "bush" or "cactus" or "reeds" or "mushroom_giant") && CrossingOrApproach(x, y))
                        m.SetF(x, y, null);
                }
            lv.objects.RemoveAll(o => o.kind == "plant" && CrossingOrApproach(o.x, o.y));
        }

        // Po wygenerowaniu mapy: ograniczenia nie zmieniają losowań terenu, skrzyń ani identyfikatorów ocalałych punktów.
        void BalanceSpawns(LocationDef def, int depth, long seed)
        {
            var counts = new Dictionary<string, int>();
            lv.spawns.RemoveAll(sp =>
            {
                if (sp.id >= 8000) return false; // spotkania fabularne i strażnicy skarbców
                int limit = SpawnLimit(def.id, depth, sp.monster);
                int count = U.GetOr(counts, sp.monster);
                if (count >= limit) return true;
                counts[sp.monster] = count + 1;
                return false;
            });
            if (depth != 0) return;
            int diurnal = 0, nocturnal = 0;
            lv.spawns.RemoveAll(sp =>
            {
                if (sp.monster != "blyskolot") return false;
                if (diurnal++ == 0) return false;
                sp.night = true;
                return ++nocturnal > 5;
            });

            var roost = lv.spawns.Find(sp => sp.monster == "rogodziob");
            if (roost != null) MarkRogodziobNest(new P2(roost.x, roost.y));
            if (def.moonSpawns.Count == 0) return;
            var anchor = lv.entries["start"];
            var reachable = ReachableFrom(lv, anchor);
            int id = 8100;
            foreach (var entry in def.moonSpawns)
            {
                var r = new Rng(seed + Rng.Hash("moon:" + entry.Key));
                var candidates = new List<P2>();
                for (int y = 2; y < m.h - 2; y++)
                    for (int x = 2; x < m.w - 2; x++)
                    {
                        var p = new P2(x, y);
                        if (P2.Cheb(anchor, p) < 12 || !reachable[m.I(x, y)] || lv.Blocked(x, y) || lv.ObjectAt(x, y) != null) continue;
                        if (m.G(x, y).water == (entry.Key == "topielica")) candidates.Add(p);
                    }
                // Jednostkowa historia biesa z Pól Popielnych rozgrywa się przy spalonym sztandarze.
                if (def.id == "pola_popielne" && entry.Key == "bies")
                {
                    var banner = lv.objects.Find(o => o.script == "dialogue:dlg_names_elf");
                    if (banner != null)
                    {
                        var nearby = candidates.FindAll(p => P2.Cheb(p, new P2(banner.x, banner.y)) <= 8);
                        if (nearby.Count > 0) candidates = nearby;
                    }
                }
                if (candidates.Count > 0)
                {
                    var p = candidates[r.Next(candidates.Count)];
                    lv.spawns.Add(new SpawnPoint { id = id, x = p.x, y = p.y, monster = entry.Key, night = true, chance = entry.Value });
                }
                id++;
            }
        }

        internal static bool UsesMoonSpawns(string id) => id == "topielica" || id == "bies" || id == "pozeracz_dusz" || id == Game.ThoughtThiefId;

        internal static int SpawnLimit(string location, int depth, string id)
        {
            switch (id)
            {
                case "wolf":
                    // część 66: mniej wilków – watahy liczniejsze tylko w Wilczych Borach
                    return location == "wilcze_bory" ? 14 : location == "plaskowyz_cieni" ? 9 : location == "mglista_przelecz" ? 8 : 8;
                case "hasai":
                    return depth > 0 ? 3 : location == "skrzydlata_twierdza" ? 8 : location == "korytarz_bogow" ? 4 : 6;
                case "rogodziob":
                    return depth > 0 && location == "wichrowe_grzbiety" ? 0 : 1;
                case "mountain_troll": case "forest_troll": case "plague_troll":
                    return depth > 0 ? 1 : 2;
                case "piaskun":
                    return location == "barin_amal" ? 3 : int.MaxValue;
                case "bies":
                    return depth > 0 ? 1 : 0;
                case "pozeracz_dusz": case "topielica":
                    return 0; // na powierzchni korzystają z lokalnej obsady zależnej od Księżyca
                case "peszak":
                    return 5;   // za dnia 1–3 w koronach drzew, nocą dochodzą kolejne
                default:
                    return int.MaxValue;
            }
        }

        void MarkRogodziobNest(P2 nest)
        {
            foreach (var dir in SideDir)
            {
                var p = nest + dir;
                if (m.TileWalkable(p.x, p.y) && !m.G(p.x, p.y).water && !m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null)
                    m.SetF(p.x, p.y, "bones");
            }
        }

        /// <summary>Pułapki: w podziemiach wg rodzaju lochu (i jego mieszkańców), w obozach wokół palisady poza drogą do bramy.
        /// Dodawane na samym końcu, osobnym generatorem losowym – identyfikatory i układ pozostałych obiektów (oraz dawne zapisy) się nie zmieniają.</summary>
        void PlaceTraps(LocationDef def, int depth, long seed)
        {
            bool dungeon = depth > 0 && def.dungeon != null;
            if (!dungeon && def.type != "camp") return;
            var table = Game.TrapTable(def, depth);
            var trng = new Rng(seed * 13 + 7717);
            int want = dungeon ? Game.TrapBudget(def.dungeon.theme ?? "cave", depth) : (def.danger >= 4 ? 4 : 3);
            int have = 0;
            // Przerzedzamy dawne pułapki po dodaniu obiektów fabularnych, żeby zachować identyfikatory w zapisach.
            lv.objects.RemoveAll(o => o.kind == "trap" && ++have > want);
            foreach (var o in lv.objects)
                if (o.kind == "trap" && o.data == null) { o.data = trng.Weighted(table); o.sprite = "trap_" + o.data; }
            var start = lv.entries.TryGetValue("start", out var sp) ? sp : new P2(m.w / 2, m.h / 2);
            P2 c = new P2(m.w / 2, m.h / 2);
            foreach (var o in lv.objects) if (o.kind == "campfire") { c = new P2(o.x, o.y); break; }
            for (int t = 0; t < 600 && have < want; t++)
            {
                int x, y;
                if (dungeon) { x = trng.Range(1, m.w - 2); y = trng.Range(1, m.h - 2); }
                else if (trng.Chance(0.5)) { x = trng.Range(4, c.x - 13); y = c.y + trng.Range(-3, 3); }       // teren obok podejścia
                else { x = c.x + trng.Range(-17, 17); y = c.y + trng.Range(-14, 14); if (Math.Abs(x - c.x) < 13 && Math.Abs(y - c.y) < 11) continue; }   // wokół palisady
                if (!TrapSpotOk(x, y, start, dungeon ? 6 : 4)) continue;
                if (!dungeon && IsRoadNear(x, y)) continue;
                if (dungeon && !Corridorish(x, y) && trng.Chance(0.55)) continue;   // chętniej w przejściach i korytarzach
                var tr = lv.AddObject("trap", x, y, "trap_hidden", false, false);
                tr.data = trng.Weighted(table); tr.sprite = "trap_" + tr.data;
                have++;
            }
        }

        bool TrapFloorOk(int x, int y)
        {
            return x >= 1 && y >= 1 && x < m.w - 1 && y < m.h - 1
                && m.TileWalkable(x, y) && !m.HasF(x, y) && !m.G(x, y).water
                && m.MoveCost(x, y) <= 1.3f && m.zone[m.I(x, y)] == 0;
        }

        bool TrapSpotOk(int x, int y, P2 start, int minDist, MapObject movingTrap = null)
        {
            return TrapFloorOk(x, y) && P2.Cheb(new P2(x, y), start) >= minDist
                && !lv.objects.Exists(o => o != movingTrap && Math.Abs(o.x - x) <= 1 && Math.Abs(o.y - y) <= 1);
        }

        void FixTrapPlacement(int depth)
        {
            var start = lv.entries.TryGetValue("start", out var sp) ? sp : new P2(m.w / 2, m.h / 2);
            for (int i = lv.objects.Count - 1; i >= 0; i--)
            {
                var trap = lv.objects[i];
                if (trap.kind != "trap") continue;
                var origin = trap.Pos();
                if (TrapFloorOk(origin.x, origin.y) && !lv.objects.Exists(o => o != trap && o.Pos() == origin)) continue;

                // Przenieś pułapkę po dodaniu wszystkich dekoracji, zachowując ID używane w zapisach.
                P2? nearest = null;
                int bestDist = int.MaxValue;
                for (int y = 1; y < m.h - 1; y++)
                    for (int x = 1; x < m.w - 1; x++)
                    {
                        var p = new P2(x, y);
                        int dist = P2.Cheb(p, origin);
                        if (dist >= bestDist || !TrapSpotOk(x, y, start, depth > 0 ? 6 : 4, trap)) continue;
                        if (depth == 0 && IsRoadNear(x, y)) continue;
                        nearest = p;
                        bestDist = dist;
                    }
                if (nearest is P2 spot) { trap.x = spot.x; trap.y = spot.y; }
                else lv.objects.RemoveAt(i);
            }
        }

        bool Corridorish(int x, int y)
        {
            bool W(int a, int b) => m.In(a, b) && m.TileWalkable(a, b);
            bool h = W(x - 1, y) && W(x + 1, y) && !W(x, y - 1) && !W(x, y + 1);
            bool v = W(x, y - 1) && W(x, y + 1) && !W(x - 1, y) && !W(x + 1, y);
            return h || v;
        }

        /// <summary>Dom na sprzedaż: jeden ze zwykłych domów osady (bez nazwanych mieszkańców i śladów fabularnych) zostaje pusty –
        /// bez lokatorów, schowków i sprzętów; zostaje łóżko. Pod drzwiami tabliczka (dialog dlg_house), na mapie podpis.
        /// Miejsca na wyposażenie (kominek, skrzynia, kowadło, stół alchemiczny) są wyznaczone tak, by po ich zajęciu dało się dojść
        /// do każdego pola wnętrza. Osobne losowanie – układ reszty osady i identyfikatory obiektów bez zmian.</summary>
        void PlaceHouseForSale(LocationDef def, long seed)
        {
            var hr = new Rng(seed * 31 + 4241);
            var cands = new List<Building>();
            foreach (var b in buildings) if (b.type == "house" || b.type == null) cands.Add(b);
            for (int i = cands.Count - 1; i > 0; i--) { int j = hr.Next(i + 1); var t = cands[i]; cands[i] = cands[j]; cands[j] = t; }
            // Opis domu mówi, gdzie stoi (przy rynku, przy przystani, pod murami, na skraju…) – kolejność kandydatów wg tego miejsca.
            // W osadzie z murami dom zawsze stoi w ich obrębie (chyba że opis mówi o skraju osady).
            string place = def.house.place ?? "inside";
            bool edge = place == "edge";
            var walled = walledAreas.Count > 0 && !edge;
            var score = new Dictionary<Building, float>();
            foreach (var b in cands) score[b] = HousePlaceScore(b, place) + (float)hr.NextDouble() * 2f;   // drobny rozrzut przy podobnych domach
            cands.Sort((a, c) =>
            {
                int ia = walled && !InsideWalls(a.r) ? 1 : 0, ic = walled && !InsideWalls(c.r) ? 1 : 0;
                return ia != ic ? ia.CompareTo(ic) : score[a].CompareTo(score[c]);
            });
            foreach (var b in cands)
            {
                var r = b.r;
                if (r.w - 2 < 3 || r.h - 2 < 3) continue;
                bool Interior(int x, int y) => x > r.x && x < r.x + r.w - 1 && y > r.y && y < r.y + r.h - 1;
                if (lv.pendingNpcs.Exists(n => !string.IsNullOrEmpty(n.npc) && r.Contains(n.x, n.y))) continue;
                if (lv.objects.Exists(o => r.Contains(o.x, o.y) && (o.kind == "special" || o.kind == "altar" || o.data2 == "deposit" || o.data2 == "cell"))) continue;
                // wejście: drzwi, pole za nimi w środku i przed nimi na zewnątrz
                P2 door = b.door, inner = door, outer = door;
                foreach (var d in new[] { new P2(0, 1), new P2(0, -1), new P2(1, 0), new P2(-1, 0) })
                {
                    var q = new P2(door.x + d.x, door.y + d.y);
                    if (Interior(q.x, q.y)) inner = q; else if (!r.Contains(q.x, q.y)) outer = q;
                }
                if (inner == door || outer == door || !m.In(outer) || !m.TileWalkable(outer.x, outer.y)) continue;
                var tiles = new List<P2>();
                bool ok = true;
                for (int y = r.y + 1; y < r.y + r.h - 1 && ok; y++)
                    for (int x = r.x + 1; x < r.x + r.w - 1; x++)
                    {
                        var o = lv.ObjectAt(x, y);
                        var gr = m.G(x, y);   // sprzęty (stół, beczka) i tak zostaną usunięte – liczy się podłoga
                        if (!gr.walk || gr.deep || (o != null && (o.kind == "door" || o.kind == "stairs_down"))) { ok = false; break; }
                        tiles.Add(new P2(x, y));
                    }
                if (!ok) continue;
                // miejsca przy ścianach, z dala od wejścia; kolejne zajmowane tylko wtedy, gdy wnętrze zostaje przechodnie
                var wallSide = tiles.FindAll(p => (p.x == r.x + 1 || p.x == r.x + r.w - 2 || p.y == r.y + 1 || p.y == r.y + r.h - 2) && p != inner);
                wallSide.Sort((a, c) => P2.Cheb(c, inner).CompareTo(P2.Cheb(a, inner)));
                var spots = new Dictionary<string, P2>();
                var taken = new HashSet<P2>();
                foreach (var key in new[] { "bed", "fireplace", "chest", "anvil", "alchemy" })
                {
                    foreach (var p in wallSide)
                    {
                        if (taken.Contains(p)) continue;
                        taken.Add(p);
                        if (HouseInteriorOpen(tiles, taken, inner)) { spots[key] = p; break; }
                        taken.Remove(p);
                    }
                    if (!spots.ContainsKey(key)) break;
                }
                if (spots.Count < 5) continue;
                // opróżnij wnętrze: sprzęty, schowki i lokatorzy wyprowadzają się
                foreach (var p in tiles) m.SetF(p.x, p.y, null);
                lv.objects.RemoveAll(o => Interior(o.x, o.y));
                lv.pendingNpcs.RemoveAll(n => r.Contains(n.x, n.y));
                var bed = lv.AddObject("bed", spots["bed"].x, spots["bed"].y, "bed", true, false);
                bed.data2 = "house"; bed.name = "Łóżko";
                var signAt = StoryObjectSpot(outer) ?? outer;
                var sign = lv.AddObject("special", signAt.x, signAt.y, "sign_house");
                sign.name = "Dom na sprzedaż";
                sign.script = "dialogue:dlg_house";
                lv.AddLabel(def.house.name + " (na sprzedaż)", r.cx, r.cy, "landmark", outer.x, outer.y);
                lv.houseLabel = lv.labels[lv.labels.Count - 1];
                lv.houseRect = r;
                lv.houseSpots = spots;
                lv.houseSpots["door"] = inner;
                return;
            }
        }

        bool InsideWalls(RectI r) => walledAreas.Exists(a => r.x > a.x && r.y > a.y && r.x + r.w < a.x + a.w && r.y + r.h < a.y + a.h);

        /// <summary>Im mniej, tym lepiej dom pasuje do opisu: odległość (w polach) od rynku, przystani, murów albo budynku danego rodzaju;
        /// „edge” – im dalej od środka osady, tym lepiej.</summary>
        float HousePlaceScore(Building b, string place)
        {
            var r = b.r;
            float Dist(P2 p)
            {
                float dx = Math.Max(0, Math.Max(r.x - p.x, p.x - (r.x + r.w - 1)));
                float dy = Math.Max(0, Math.Max(r.y - p.y, p.y - (r.y + r.h - 1)));
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
            P2 center = lv.entries.TryGetValue("plaza", out var pl) ? pl : new P2(m.w / 2, m.h / 2);
            if (place == "edge") return -Dist(center);
            if (place == "near:plaza") return Dist(center);
            if (place == "near:dock")
            {
                if (lv.entries.TryGetValue("dock", out var dock)) return Dist(dock);
                float best = 1e9f;   // bez przystani – najbliższa woda
                for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (m.G(x, y).water) best = Math.Min(best, Dist(new P2(x, y)));
                return best;
            }
            if (place == "near:wall")
            {
                float best = 1e9f;
                foreach (var a in walledAreas)
                    if (r.x > a.x && r.y > a.y && r.x + r.w < a.x + a.w && r.y + r.h < a.y + a.h)
                        best = Math.Min(best, Math.Min(Math.Min(r.x - a.x, a.x + a.w - (r.x + r.w)), Math.Min(r.y - a.y, a.y + a.h - (r.y + r.h))));
                return best;
            }
            if (place.StartsWith("near:"))
            {
                string kind = place.Substring(5);
                float best = 1e9f;
                foreach (var o in buildings) if (o.type == kind) best = Math.Min(best, Dist(new P2(o.r.cx, o.r.cy)) - Math.Max(o.r.w, o.r.h) / 2f);
                return best;
            }
            return 0f;
        }

        /// <summary>Czy po zajęciu pól 'taken' z pola przy drzwiach da się dojść do każdego wolnego pola i podejść do każdego zajętego.</summary>
        static bool HouseInteriorOpen(List<P2> tiles, HashSet<P2> taken, P2 start)
        {
            var free = new HashSet<P2>(); foreach (var p in tiles) if (!taken.Contains(p)) free.Add(p);
            if (!free.Contains(start)) return false;
            var seen = new HashSet<P2> { start }; var q = new Queue<P2>(); q.Enqueue(start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in new[] { new P2(0, 1), new P2(0, -1), new P2(1, 0), new P2(-1, 0) })
                {
                    var n = new P2(c.x + d.x, c.y + d.y);
                    if (free.Contains(n) && seen.Add(n)) q.Enqueue(n);
                }
            }
            if (seen.Count != free.Count) return false;
            foreach (var t in taken)
            {
                bool reach = false;
                foreach (var d in new[] { new P2(0, 1), new P2(0, -1), new P2(1, 0), new P2(-1, 0) }) if (seen.Contains(new P2(t.x + d.x, t.y + d.y))) reach = true;
                if (!reach) return false;
            }
            return true;
        }

        void PlaceStoryObjects(LocationDef def, int depth, bool late = false)
        {
            if (def.storyObjects.Count == 0 || !lv.entries.TryGetValue("start", out var anchor)) return;
            bool last = depth > 0 && depth == def.dungeon?.levels;
            if (last)
                foreach (var spawn in lv.spawns)
                    if (spawn.id == 9000 + depth) { anchor = new P2(spawn.x, spawn.y); break; }

            foreach (var story in def.storyObjects)
            {
                if (story.late != late || (story.depth != depth && !(story.depth == -1 && last))) continue;
                // Dodawane po generowaniu, aby istniejące obiekty zachowały identyfikatory w zapisach.
                // „home:Nazwa” – schowek we wnętrzu zwykłego domu (najbliższego przystani albo rynku), dom dostaje etykietę na mapie
                if (depth == 0 && story.landmark != null && story.landmark.StartsWith("home:") && PlaceInHome(story, story.landmark.Substring(5))) continue;
                if (depth == 0 && story.landmark == "cascade" && BuildCascade(story)) continue;
                var target = anchor;
                if (depth == 0 && story.landmark != null)
                {
                    foreach (var label in lv.labels)
                        if (label.kind == story.landmark) { target = new P2(label.tx >= 0 ? label.tx : label.x, label.ty >= 0 ? label.ty : label.y); break; }
                }
                // „open” – na skraju osady, na wolnym, niezabudowanym terenie (np. zastawki nad polami Thadwen)
                if (depth == 0 && story.landmark == "well")
                {
                    var well = lv.objects.Find(o => o.kind == "well");
                    if (well != null) target = new P2(well.x, well.y);
                }
                if (depth == 0 && story.landmark == "open") { var op = OpenGroundSpot(anchor); if (op.HasValue) target = op.Value; }
                // obiekt stoi przy legowisku istoty – przy którymkolwiek jej spawnie (najpierw takim, który jest daleko od wejścia)
                var lairs = new List<P2>();
                if (depth == 0 && story.monster != null)
                    foreach (var spawn in lv.spawns)
                        if (spawn.monster == story.monster) lairs.Add(new P2(spawn.x, spawn.y));
                bool lair = lairs.Count > 0;
                if (lair) target = lairs[0];
                bool watchtower = depth == 0 && story.landmark == "pass_watchtower";
                int setback = lv.settlement ? 6 : 16;
                bool AwayFromEntrance(P2 p) => depth != 0 || AwayFromArrival(p, setback, includeStairs: !story.entrance);
                // Miejsca w dziczy bez punktu odniesienia (dawniej zawsze przy punkcie (szer./4, wys./4), czyli na północny wschód
                // od wejścia) i rodzaje z ScatterLandmarks są rozrzucane po mapie: daleko od wejścia, z dala od siebie,
                // w miejscu zależnym od ziarna gry.
                bool scattered = depth == 0 && (IsScatterLandmark(story.landmark)
                    || (story.landmark == null && !lair && !lv.settlement));
                int edgeSide = -1;
                P2? point;
                if (watchtower) point = PassWatchtowerSpot(anchor);
                else if (scattered) point = ScatterStorySpot(story.name, anchor, story.landmark, setback, !story.entrance, null, out edgeSide);
                else
                {
                    int spacing = StorySpacing();
                    int farLair = Math.Max(setback, Math.Max(m.w, m.h) / 4);
                    point = null;
                    var near = lair ? lairs : new List<P2> { target };
                    // obiekt na pośrednim piętrze lochu leży głęboko w korytarzach, a nie tuż przy zejściu – trzeba poeksplorować
                    if (depth > 0 && !last) point = DeepStorySpot(anchor);
                    for (int relaxed = 0; relaxed < (lair && !lv.settlement ? 2 : 1) && !point.HasValue; relaxed++)
                        foreach (var t in near)
                        {
                            var c = StoryObjectSpot(t, p => AwayFromEntrance(p) && (depth != 0 || lv.settlement || (FarFromStorySpots(p, spacing)
                                && (!lair || lv.settlement || relaxed == 1 || P2.Cheb(p, anchor) >= farLair))));
                            if (c.HasValue && depth == 0 && PathFinder.Find(lv, anchor, c.Value, 7000, true) == null) c = null;
                            if (c.HasValue) { point = c; break; }
                        }
                    if (!point.HasValue && depth == 0 && !lv.settlement)
                        point = ScatterStorySpot(story.name, anchor, null, setback, !story.entrance, null, out edgeSide);
                    if (!point.HasValue) point = depth == 0
                        ? RemoteStorySpot(anchor, preferred: lv.settlement ? target : null, setback: setback)
                        : StoryObjectSpot(anchor);
                }
                if (!point.HasValue) continue;
                if ((story.landmark == "edge_trail" || story.landmark == "edge_wild") && edgeSide >= 0) LayEdgeTrail(point.Value, edgeSide);
                var o = lv.AddObject("special", point.Value.x, point.Value.y, story.sprite, blocks: watchtower, opaque: watchtower);
                o.name = story.name;
                o.script = "dialogue:" + story.dialogue;
                lv.AddLabel(story.name, o.x, o.y, "landmark", o.x, o.y + (watchtower ? 1 : 0));
                StoryLabelCond(story, o);
                if (story.dialogue == "dlg_powder_workshop") lv.entries["powder_workshop"] = point.Value;
                if (!string.IsNullOrEmpty(story.entry)) lv.entries[story.entry] = point.Value;
                if (!string.IsNullOrEmpty(story.spawn)) PlaceStorySpawn(story.spawn, point.Value);
                if (story.entrance)
                    foreach (var dd in P2.Dirs8) { var e = new P2(o.x + dd.x, o.y + dd.y); if (m.In(e) && !lv.Blocked(e.x, e.y) && lv.ObjectAt(e.x, e.y) == null) { lv.entries["stairs_down"] = e; break; } }
                if (story.dialogue == "dlg_arenda_tiara")
                    foreach (var chest in lv.objects)
                        if (chest.kind == "chest") chest.items.RemoveAll(s => s.id == "stone_tiara");
            }
        }

        bool AwayFromArrival(P2 p, int distance, bool includeStairs = false)
        {
            foreach (var entry in lv.entries)
                if ((entry.Key == "start" || entry.Key == "edge" || entry.Key == "gate" || entry.Key == "dock"
                    || (includeStairs && entry.Key == "stairs_down"))
                    && P2.Cheb(p, entry.Value) < distance) return false;
            return true;
        }

        void KeepSettlementStartClear()
        {
            var start = lv.entries["start"];
            bool NearNamedNpc(P2 p) => lv.pendingNpcs.Exists(n => n.npc != null && P2.Cheb(p, new P2(n.x, n.y)) < 6);
            if (!NearNamedNpc(start)) return;
            var away = StoryObjectSpot(start, p => !m.G(p.x, p.y).indoor && !NearNamedNpc(p));
            if (away.HasValue) lv.entries["start"] = away.Value;
        }

        bool IslandBountySiteFits(P2 p)
        {
            int open = 0;
            foreach (var dir in P2.Dirs4)
            {
                var q = p + dir;
                if (!lv.Blocked(q.x, q.y) && !m.G(q.x, q.y).water && lv.ObjectAt(q.x, q.y) == null) open++;
            }
            return open >= 3;
        }

        P2? RemoteStorySpot(P2 start, string feature = null, P2? preferred = null, Predicate<P2> fits = null, int setback = 16)
        {
            var target = preferred ?? new P2(m.w / 4, m.h / 4);
            var reach = ReachableFrom(lv, start);
            var occupied = new HashSet<P2>(lv.entries.Values);
            foreach (var sp in lv.spawns) occupied.Add(new P2(sp.x, sp.y));
            foreach (var o in lv.objects) occupied.Add(o.Pos());
            foreach (var n in lv.pendingNpcs) occupied.Add(new P2(n.x, n.y));
            P2? best = null;
            int distance = int.MaxValue;
            for (int y = 3; y < m.h - 3; y++)
                for (int x = 3; x < m.w - 3; x++)
                {
                    var p = new P2(x, y);
                    int offset = Math.Abs(x - target.x) + Math.Abs(y - target.y);
                    if (offset >= distance || !reach[m.I(x, y)] || !AwayFromArrival(p, setback, includeStairs: true) || lv.Blocked(x, y)
                        || m.G(x, y).water || occupied.Contains(p)) continue;
                    if (feature != null && m.FId(x, y) != feature) continue;
                    if (fits != null && !fits(p)) continue;
                    if (IsRoadNear(x, y)) offset += m.w + m.h;
                    if (offset >= distance) continue;
                    if (PathFinder.Find(lv, start, p, 6000, true) == null) continue;
                    best = p;
                    distance = offset;
                }
            return best;
        }

        /// <summary>Rodzaje miejsc rozrzucanych po mapie (ScatterStorySpot): „remote” – w dalszej połowie mapy, „reeds” – w trzcinach,
        /// „edge” – przy krawędzi innej niż ta, którą się wchodzi, „edge:e” – przy wskazanej krawędzi (n, e, s, w),
        /// „edge_trail” – jak „edge”, ale przy drodze wychodzącej z mapy (gdy żadna nie wychodzi tamtędy, wydeptuje się ścieżkę
        /// do krawędzi), „edge_wild” – przy krawędzi, którą nie wychodzi żadna droga, z dala od traktu i z własną wydeptaną ścieżką
        /// (np. drogowskaz do Gaju Druidów – trzeba go poszukać), „cliff” – pod skalną ścianą, „quarter:nw” – w danej ćwiartce mapy
        /// (nw, ne, sw, se; np. gdy dialog wskazuje kierunek).</summary>
        static readonly HashSet<string> ScatterLandmarks = new HashSet<string> { "remote", "reeds", "edge", "edge_trail", "edge_wild", "cliff" };

        static bool IsScatterLandmark(string landmark) => landmark != null
            && (ScatterLandmarks.Contains(landmark) || landmark.StartsWith("edge:") || landmark.StartsWith("quarter:"));

        static int SideFromLetter(string letter) => letter switch { "n" => 0, "e" => 1, "s" => 2, "w" => 3, _ => -1 };

        /// <summary>Najmniejszy odstęp między miejscami fabularnymi na jednej mapie (ok. 1/4 krótszego boku).</summary>
        int StorySpacing() => Math.Max(10, Math.Min(m.w, m.h) / 4);

        List<P2> StorySpots()
        {
            var list = new List<P2>();
            foreach (var o in lv.objects)
                if (o.kind == "special" && o.script != null && o.script.StartsWith("dialogue:")) list.Add(o.Pos());
            return list;
        }

        bool FarFromStorySpots(P2 p, int spacing)
        {
            foreach (var s in StorySpots()) if (P2.Cheb(s, p) < spacing) return false;
            return true;
        }

        /// <summary>Strona mapy najbliższa punktowi: 0 – północ, 1 – wschód, 2 – południe, 3 – zachód (jak SideDir).</summary>
        int NearestSide(P2 p)
        {
            int best = 0;
            for (int side = 1; side < 4; side++) if (SideDistance(p, side) < SideDistance(p, best)) best = side;
            return best;
        }

        int SideDistance(P2 p, int side) => side switch { 0 => p.y, 1 => m.w - 1 - p.x, 2 => m.h - 1 - p.y, _ => p.x };

        /// <summary>Strony mapy, którymi wychodzi droga (trakt, bruk, most).</summary>
        bool[] RoadExitSides()
        {
            var res = new bool[4];
            for (int x = 0; x < m.w; x++)
            {
                if (IsRoadNear(x, 0) || IsRoadNear(x, 1)) res[0] = true;
                if (IsRoadNear(x, m.h - 1) || IsRoadNear(x, m.h - 2)) res[2] = true;
            }
            for (int y = 0; y < m.h; y++)
            {
                if (IsRoadNear(0, y) || IsRoadNear(1, y)) res[3] = true;
                if (IsRoadNear(m.w - 1, y) || IsRoadNear(m.w - 2, y)) res[1] = true;
            }
            return res;
        }

        bool RoadWithin(P2 p, int r)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (m.In(p.x + dx, p.y + dy) && IsRoadNear(p.x + dx, p.y + dy)) return true;
            return false;
        }

        bool UnderCliff(P2 p)
        {
            string wall = biome.wall ?? "mountain_wall";
            foreach (var d in P2.Dirs4)
            {
                var q = p + d;
                if (!m.In(q) || !m.HasF(q.x, q.y)) continue;
                string f = m.FId(q.x, q.y);
                if (f == wall || f == "mountain_wall" || f == "rock_wall" || f == "basalt_wall") return true;
            }
            return false;
        }

        /// <summary>Miejsce fabularne rozrzucone po mapie. Losowanie z osobnego ziarna (genSeed + nazwa miejsca), więc w jednej grze
        /// miejsce stoi zawsze tam samo, w innej – gdzie indziej, a reszta mapy nie przesuwa się. Zawsze co najmniej „setback” pól
        /// od punktów wejścia; najpierw daleko (≥ 1/4 największej odległości od wejścia, „remote” – ≥ 1/2) i z dala od innych
        /// miejsc fabularnych, z wymaganiami rodzaju (trzciny, ściana, krawędź); kolejne próby łagodzą te warunki.
        /// edgeSide – strona mapy, przy której stanęło miejsce „edge”/„edge_trail” (−1, gdy stoi przy istniejącej drodze).</summary>
        P2? ScatterStorySpot(string key, P2 start, string landmark, int setback, bool awayFromStairs, Predicate<P2> fits, out int edgeSide)
        {
            edgeSide = -1;
            var r = new Rng(genSeed ^ Rng.Hash("story_spot:" + key));
            bool remote = landmark == "remote", cliff = landmark == "cliff";
            bool wildEdge = landmark == "edge_wild";
            bool edge = landmark == "edge" || landmark == "edge_trail" || wildEdge || (landmark?.StartsWith("edge:") ?? false);
            int fixedSide = landmark != null && landmark.StartsWith("edge:") ? SideFromLetter(landmark.Substring(5)) : -1;
            string feature = landmark == "reeds" ? "reeds" : null;
            if (landmark != null && landmark.StartsWith("quarter:") && landmark.Length == 10)
            {
                bool north = landmark[8] == 'n', west = landmark[9] == 'w';
                var inner = fits;
                fits = p => (north ? p.y < m.h / 2 : p.y >= m.h / 2) && (west ? p.x < m.w / 2 : p.x >= m.w / 2) && (inner == null || inner(p));
            }
            var reach = ReachableFrom(lv, start);
            var occupied = new HashSet<P2>(lv.entries.Values);
            foreach (var sp in lv.spawns) occupied.Add(new P2(sp.x, sp.y));
            foreach (var o in lv.objects) occupied.Add(o.Pos());
            foreach (var n in lv.pendingNpcs) occupied.Add(new P2(n.x, n.y));
            var stories = StorySpots();
            var free = new List<P2>();
            int maxD = 0;
            for (int y = 2; y < m.h - 2; y++)
                for (int x = 2; x < m.w - 2; x++)
                {
                    var p = new P2(x, y);
                    if (!reach[m.I(x, y)] || lv.Blocked(x, y)) continue;
                    var g = m.G(x, y);
                    if (g.water || g.indoor || occupied.Contains(p)) continue;
                    maxD = Math.Max(maxD, P2.Cheb(p, start));
                    if (!AwayFromArrival(p, setback, includeStairs: awayFromStairs)) continue;
                    if (fits != null && !fits(p)) continue;
                    free.Add(p);
                }

            // krawędzie: najpierw te, którymi wychodzi droga (miejsce obok traktu), potem pozostałe – nigdy krawędź wejścia
            var sides = new List<(int side, bool road)>();
            if (edge)
            {
                int entrySide = NearestSide(lv.entries.TryGetValue("edge", out var entryEdge) ? entryEdge : start);
                var roads = RoadExitSides();
                var byRoad = new List<int>();
                var other = new List<int>();
                for (int s = 0; s < 4; s++)
                    if (fixedSide >= 0 ? s == fixedSide : s != entrySide) (roads[s] ? byRoad : other).Add(s);
                if (wildEdge) { r.Shuffle(byRoad); other.AddRange(byRoad); byRoad.Clear(); }   // najpierw krawędzie bez drogi, przy trakcie nigdy
                r.Shuffle(byRoad); r.Shuffle(other);
                foreach (int s in byRoad) sides.Add((s, true));
                foreach (int s in byRoad) sides.Add((s, false));
                foreach (int s in other) sides.Add((s, false));
            }

            int far = Math.Max(setback, remote ? maxD / 2 : maxD / 4);
            int spacing = StorySpacing();
            for (int pass = 0; pass < 4; pass++)
            {
                int needFar = pass == 0 ? far : pass == 1 ? (far + setback) / 2 : setback;
                int needSpacing = pass == 0 ? spacing : pass == 1 ? spacing * 2 / 3 : pass == 2 ? spacing / 3 : 0;
                bool strict = pass < 3;   // w ostatniej próbie bez wymagań rodzaju miejsca (trzciny, ściana, krawędź)
                var attempts = edge && strict ? sides : new List<(int side, bool road)> { (-1, false) };
                foreach (var (side, road) in attempts)
                {
                    var cands = new List<P2>();
                    foreach (var p in free)
                    {
                        if (P2.Cheb(p, start) < needFar) continue;
                        bool spaced = true;
                        foreach (var s in stories) if (P2.Cheb(s, p) < needSpacing) { spaced = false; break; }
                        if (!spaced) continue;
                        if (strict && feature != null && m.FId(p.x, p.y) != feature) continue;
                        if (strict && cliff && !UnderCliff(p)) continue;
                        if (side >= 0)
                        {
                            int fromEdge = SideDistance(p, side);
                            if (fromEdge < 2 || fromEdge > (pass == 0 ? 5 : 8)) continue;
                            int along = side % 2 == 0 ? Math.Min(p.x, m.w - 1 - p.x) : Math.Min(p.y, m.h - 1 - p.y);
                            if (along < 6) continue;   // nie w samym narożniku
                            if (road && (IsRoadNear(p.x, p.y) || !RoadWithin(p, 2))) continue;
                            if (wildEdge && RoadWithin(p, 4)) continue;
                        }
                        else
                        {
                            if (p.x < 4 || p.y < 4 || p.x >= m.w - 4 || p.y >= m.h - 4) continue;
                            if (pass < 2 && IsRoadNear(p.x, p.y)) continue;   // nie na samym trakcie
                        }
                        cands.Add(p);
                    }
                    for (int t = 0; t < 40 && cands.Count > 0; t++)
                    {
                        int i = r.Next(cands.Count);
                        var p = cands[i];
                        cands[i] = cands[cands.Count - 1];
                        cands.RemoveAt(cands.Count - 1);
                        if (PathFinder.Find(lv, start, p, 7000, true) == null) continue;
                        edgeSide = road ? -1 : side;
                        return p;
                    }
                }
            }
            return RemoteStorySpot(start, feature, null, fits, setback);
        }

        /// <summary>Wydeptana ścieżka od miejsca do krawędzi mapy i kawałek w głąb – miejsce stoi przy drodze wychodzącej z lokacji.</summary>
        void LayEdgeTrail(P2 p, int side)
        {
            var dir = SideDir[side];
            var border = side switch { 0 => new P2(p.x, 0), 1 => new P2(m.w - 1, p.y), 2 => new P2(p.x, m.h - 1), _ => new P2(0, p.y) };
            // w głąb mapy ścieżka odbija lekko w bok i rozmywa się po kilku polach
            var r = new Rng(genSeed ^ Rng.Hash("edge_trail"));
            int sway = r.Range(-3, 3);
            var inner = new P2(p.x - dir.x * 8 + (dir.x == 0 ? sway : 0), p.y - dir.y * 8 + (dir.y == 0 ? sway : 0));
            PaintPathTile(border, "dirt");
            foreach (var q in U.Line(border, p)) PaintPathTile(q, "dirt");
            foreach (var q in U.Line(p, inner)) PaintPathTile(q, "dirt");
        }

        void PaintPathTile(P2 p, string tile)
        {
            if (!m.In(p) || lv.ObjectAt(p.x, p.y)?.blocks == true) return;
            var g = m.G(p.x, p.y);
            if (g.water || g.deep || g.indoor || IsRoadNear(p.x, p.y)) return;
            if (m.HasF(p.x, p.y) && IsBuildingTile(m.FId(p.x, p.y))) return;
            m.SetG(p.x, p.y, tile);
            m.SetF(p.x, p.y, null);
        }

        /// <summary>Istota fabularna tuż przy obiekcie (np. Spętany Pokutnik przy kamieniach pokutnych). Punkt z puli 8400+, więc
        /// BalanceSpawns go nie rusza; restoreMissing – pojawia się też, gdy lokację odwiedzono niedawno w starszym zapisie.</summary>
        void PlaceStorySpawn(string monster, P2 at)
        {
            var entries = new HashSet<P2>(lv.entries.Values);
            foreach (var d in P2.Dirs8)
            {
                var p = at + d;
                if (!m.In(p) || !m.TileWalkable(p.x, p.y) || lv.Blocked(p.x, p.y) || m.G(p.x, p.y).water || lv.ObjectAt(p.x, p.y) != null
                    || entries.Contains(p) || lv.spawns.Exists(s => s.x == p.x && s.y == p.y)) continue;
                int id = 8400;
                while (lv.spawns.Exists(s => s.id == id)) id++;
                lv.spawns.Add(new SpawnPoint { id = id, x = p.x, y = p.y, monster = monster, restoreMissing = true });
                return;
            }
        }

        /// <summary>Gaj Druidów (zadanie „Pokuta korzenia”): polana w starym lesie z kręgiem menhirów i ołtarzem Pansusa, obozowisko
        /// kręgu. Wchodzi się ścieżką od zachodu – od drogowskazu na skraju Kamiennych Ostępów – i tamtędy się wychodzi.</summary>
        Level GenerateDruidGrove(long seed)
        {
            const int width = 40, height = 30, entryY = 15;
            Init(width, height, seed, "stone_forest");
            FillGround();
            var c = new P2(23, 14);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    double dx = (x - c.x) / 11.0, dy = (y - c.y) / 8.5;
                    double d = Math.Sqrt(dx * dx + dy * dy) + (rng.Next(100) - 50) / 400.0;
                    bool border = x < 2 || y < 2 || x >= width - 2 || y >= height - 2;
                    if (border || d > 1.0)
                    {
                        if (border || rng.Chance(Math.Min(0.85, (d - 1.0) * 1.6 + 0.35)))
                            m.SetF(x, y, rng.Chance(0.7) ? "tree_oak" : rng.Chance(0.5) ? "tree_pine" : "boulder");
                        else if (rng.Chance(0.3)) m.SetF(x, y, "bush");
                    }
                    else if (d < 0.75) m.SetG(x, y, rng.Chance(0.75) ? "moss" : "grass_lush");
                }
            // ścieżka od zachodniej krawędzi do polany (szerokość 3 pól bez drzew)
            foreach (var p in U.Line(new P2(0, entryY), new P2(c.x - 8, c.y + 1)))
                for (int oy = -1; oy <= 1; oy++)
                {
                    var q = new P2(p.x, p.y + oy);
                    if (!m.In(q) || (q.x == 0 && oy != 0)) continue;   // na samej krawędzi tylko wyjście
                    m.SetF(q.x, q.y, null);
                    if (oy == 0) m.SetG(q.x, q.y, "dirt");
                }
            m.SetF(0, entryY, null); m.SetG(0, entryY, "dirt");   // U.Line pomija punkt początkowy
            // krąg menhirów z ołtarzem pośrodku
            for (int i = 0; i < 8; i++)
            {
                double a = i / 8.0 * Math.PI * 2;
                m.SetF(c.x + (int)Math.Round(Math.Cos(a) * 4), c.y + (int)Math.Round(Math.Sin(a) * 4), "menhir");
            }
            var altar = lv.AddObject("altar", c.x, c.y, "altar_pansus", true, false);
            altar.data = "pansus"; altar.name = "Ołtarz kręgu";
            lv.AddLabel("Krąg druidów", c.x, c.y - 5, "landmark");
            // obozowisko kręgu
            lv.AddObject("campfire", c.x - 8, c.y + 2, "campfire", true, false);
            m.SetF(c.x - 9, c.y - 1, "tent");
            m.SetF(c.x - 6, c.y - 2, "tent");
            m.SetF(c.x + 9, c.y + 2, "herbs_hanging");

            var exit = lv.AddObject("exit", 0, entryY, "grove_signpost");
            exit.name = "Ścieżka do Kamiennych Ostępów";
            exit.data = "kamienne_ostepy";
            exit.data2 = "druid_grove";
            lv.entries["start"] = new P2(2, entryY);
            lv.entries["edge"] = lv.entries["start"];

            AddNpc("druid", new P2(c.x, c.y + 2), "human", "druid_dobromira");
            AddNpc("druid", new P2(c.x - 6, c.y + 3), "human", "druid_wiedoslaw", reqVar: "pokutnik_freed");
            AddNpc("druid", new P2(c.x + 6, c.y - 3));
            AddNpc("druid", new P2(c.x + 3, c.y + 6));
            AddNpc("herbalist", new P2(c.x + 8, c.y + 3), shop: "herbalist");
            Plants(0.6f, (x, y) => P2.Cheb(new P2(x, y), c) > 6 && Math.Abs(y - entryY) > 1);
            return lv;
        }

        Level GeneratePowderWorkshop(long seed)
        {
            const int width = 25, height = 17, entryY = 8;
            Init(width, height, seed, "dungeon_volcano");
            lv.dark = true;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    m.SetG(x, y, x < 7 || y < 4 ? "basalt_floor" : "stone_floor");
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                    bool boundary = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                    bool passageWall = x is >= 1 and <= 6 && (y < 6 || y > 10);
                    bool cover = (x == 9 || x == 18) && (y is >= 5 and <= 7 || y is >= 10 and <= 12);
                    if ((boundary || passageWall || cover) && !(x == 0 && y == entryY)) m.SetF(x, y, "basalt_wall");
                }

            // część 80: warsztat leży pod sztolnią – schody prowadzą z powrotem na górę
            var exit = lv.AddObject("exit", 0, entryY, "stairs_up");
            exit.name = "Schody do sztolni";
            exit.data = PowderGalleryId;
            exit.data2 = "workshop";
            lv.entries["start"] = new P2(2, entryY);
            lv.entries["edge"] = lv.entries["start"];
            lv.spawns.Add(new SpawnPoint { id = 8000, x = 16, y = 8, monster = "last_powdermaster" });
            foreach (var p in new[] { new P2(5, 6), new P2(11, 5), new P2(16, 11), new P2(21, 7) })
                m.SetF(p.x, p.y, "brazier");
            m.SetF(23, 7, "forge");
            m.SetF(23, 10, "weapon_rack");

            // Kowadło, stół i skrzynia rusznikarza są czynne (po śmierci Prochmistrza – Game.PowdermasterGuards).
            // Kolejność obiektów bez zmian, żeby zawór zachował identyfikator z dawnych zapisów.
            var anvil = lv.AddObject("station", 22, 8, "anvil", true);
            anvil.name = "Kowadło rusznikarza";
            anvil.data = "forge";
            var table = lv.AddObject("station", 15, 3, "alchemy_table", true);
            table.name = "Stół do mieszania wyciągów";
            table.data = "alchemy";
            var chest = lv.AddObject("chest", 21, 12, "chest", true);
            chest.name = "Skrzynia rusznikarza";
            chest.data = "powder_chest";   // zamknięta, póki Prochmistrz żyje (Game.PowdermasterGuards)
            foreach (var (item, count) in new[] { ("powder_lock_plans", 1), ("powder_shot", 24), ("steel_ingot", 3), ("sulfur", 4), ("coal", 4), ("repair_kit", 1) })
                chest.items.Add(new ItemStack(item, count));
            var vent = lv.AddObject("special", 14, 6, "powder_exhaust_valve", true);
            vent.name = "Zawór wyciągu";
            vent.data = "powder_exhaust";
            return lv;
        }

        // ================================================ Sztolnia Prochmistrza (część 80)
        public const string PowderGalleryId = "sztolnia_prochmistrza";
        /// <summary>Pierwsza kolumna korytarza rusznic (x = 9..24, wiersze 11–13).</summary>
        public const int PowderCorridorX0 = 9;
        /// <summary>Bezpieczna ścieżka gnoma: wiersz płyty z nitami w każdej kolumnie korytarza.</summary>
        public static readonly int[] PowderRivetRows = { 12, 11, 11, 12, 13, 13, 12, 11, 11, 12, 13, 12, 11, 12, 13, 12 };
        /// <summary>Samopały pod zwykłymi płytami korytarza – żaden nie leży na płycie z nitami.</summary>
        public static readonly P2[] PowderMusketCells =
        {
            new P2(10, 12), new P2(11, 13), new P2(12, 11), new P2(13, 12), new P2(14, 11), new P2(16, 13),
            new P2(17, 13), new P2(18, 11), new P2(21, 13), new P2(22, 11), new P2(23, 12),
        };
        /// <summary>Dźwignie bramy-zamka od lewej do prawej. Kolejność wystrzału: Game.PowderLockOrder.</summary>
        public static readonly (string part, int x)[] PowderLevers = { ("kurek", 27), ("spust", 29), ("panewka", 33), ("krzesiwo", 35) };
        public static readonly P2 PowderGate = new P2(31, 5);

        /// <summary>Sztolnia nad warsztatem: przedsionek ze zwłokami agenta cechu, prochownia, korytarz rusznic (samopały pod zwykłymi
        /// płytami, bezpieczne tylko płyty z nitami), komora zamka z kratą otwieraną czterema dźwigniami jak zamek skałkowy,
        /// destylarnia z wyciągiem nasennym i schody do warsztatu.</summary>
        Level GeneratePowderGallery(long seed)
        {
            const int width = 44, height = 18, entryY = 12;
            Init(width, height, seed, "dungeon_volcano");
            lv.dark = true;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    m.SetG(x, y, "basalt_floor");
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                    m.SetF(x, y, "basalt_wall");
                }
            void Carve(int x0, int y0, int x1, int y1, string ground)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) { m.SetF(x, y, null); m.SetG(x, y, ground); }
            }
            Carve(0, entryY, 0, entryY, "basalt_floor");   // wyjście na Trzy Gardła
            Carve(1, 8, 8, 15, "basalt_floor");            // przedsionek
            Carve(4, 7, 4, 7, "basalt_floor");             // przejście do prochowni
            Carve(2, 2, 7, 6, "basalt_floor");             // prochownia
            Carve(PowderCorridorX0, 11, PowderCorridorX0 + PowderRivetRows.Length - 1, 13, "stone_floor");   // korytarz rusznic
            Carve(25, 6, 36, 16, "stone_floor");           // komora zamka
            Carve(PowderGate.x, PowderGate.y, PowderGate.x, PowderGate.y, "stone_floor");
            Carve(28, 1, 34, 4, "stone_floor");            // komora schodów
            Carve(37, 13, 37, 14, "basalt_floor");         // przejście do destylarni
            Carve(38, 11, 42, 16, "basalt_floor");         // destylarnia
            for (int i = 0; i < PowderRivetRows.Length; i++) m.SetG(PowderCorridorX0 + i, PowderRivetRows[i], "rivet_plate");

            foreach (var p in new[] { new P2(1, 9), new P2(1, 15), new P2(25, 6), new P2(36, 6), new P2(25, 16), new P2(36, 16), new P2(28, 1), new P2(34, 1), new P2(38, 11) })
                m.SetF(p.x, p.y, "brazier");
            foreach (var p in new[] { new P2(2, 2), new P2(3, 2), new P2(2, 3) }) m.SetF(p.x, p.y, "barrel");
            foreach (var p in new[] { new P2(7, 3), new P2(7, 4) }) m.SetF(p.x, p.y, "crate");
            m.SetF(42, 16, "barrel");
            foreach (var p in new[] { new P2(28, 9), new P2(34, 9), new P2(28, 14), new P2(34, 14) }) m.SetF(p.x, p.y, "pillar");   // komora zamka
            m.SetF(36, 11, "weapon_rack");
            m.SetF(26, 15, "crate");

            var exit = lv.AddObject("exit", 0, entryY, "powder_workshop_door");
            exit.name = "Wyjście na Trzy Gardła";
            exit.data = "trzy_gardla";
            exit.data2 = "powder_workshop";
            var stairs = lv.AddObject("exit", 31, 2, "stairs_down", true);
            stairs.name = "Schody do warsztatu";
            stairs.data = "warsztat_prochmistrza";
            stairs.data2 = "start";
            var gate = lv.AddObject("special", PowderGate.x, PowderGate.y, "door_rock_bars", true, false);
            gate.name = "Krata bramy-zamka";
            gate.data = "powder_gate";
            gate.script = "dialogue:dlg_powder_gate";
            foreach (var (part, x) in PowderLevers)
            {
                var lever = lv.AddObject("special", x, 6, "powder_lever", true, false);
                lever.name = part switch { "kurek" => "Dźwignia kurka", "spust" => "Dźwignia spustu", "panewka" => "Dźwignia panewki", _ => "Dźwignia krzesiwa" };
                lever.data = "powder_lock";
                lever.data2 = part;
                lever.script = "dialogue:dlg_powder_lever_" + part;
            }
            var agent = lv.AddObject("special", 6, 14, "guild_agent_remains", true, false);
            agent.name = "Zwłoki agenta cechu";
            agent.script = "dialogue:dlg_powder_agent";
            var plaque = lv.AddObject("sign", 8, 10, "powder_plaque", true, false);
            plaque.name = "Napis przy korytarzu";
            plaque.data = "Na płycie przy wejściu do korytarza ktoś wyrył równym, drobnym pismem: „Gościom – ołów, który świszczy, gospodarzowi – mosiądz, co błyszczy”. Wokół wydrapano dziesiątki kresek, jakby ktoś liczył kroki.";
            var still = lv.AddObject("special", 41, 13, "powder_still", true, false);
            still.name = "Kocioł z wyciągiem nasennym";
            still.script = "dialogue:dlg_powder_still";
            var supplies = lv.AddObject("chest", 6, 2, "chest", true, false);
            supplies.name = "Skrzynia z zapasami prochu";
            supplies.items.Add(new ItemStack("powder_shot", 12));
            // jedyny Proszek Nasenny w sztolni: zagęszcza wyciąg w destylarni (dialog kotła)
            var vials = lv.AddObject("chest", 2, 6, "chest", true, false);
            vials.name = "Skrzynka z fiolkami";
            vials.items.Add(new ItemStack("sleep_powder", 1));
            foreach (var cell in PowderMusketCells)
            {
                var trap = lv.AddObject("trap", cell.x, cell.y, "trap_musket", false, false);
                trap.data = "musket";
            }

            lv.spawns.Add(new SpawnPoint { id = 1, x = 3, y = 5, monster = "czerwiec_swarm" });
            lv.spawns.Add(new SpawnPoint { id = 2, x = 6, y = 5, monster = "czerwiec_swarm" });
            lv.AddLabel("Prochownia", 4, 2, "landmark");
            lv.AddLabel("Korytarz rusznic", 16, 10, "landmark");
            lv.AddLabel("Komora zamka", 30, 10, "landmark");
            lv.AddLabel("Destylarnia", 40, 11, "landmark");
            lv.AddLabel("Zejście do warsztatu", 31, 1, "landmark");
            lv.entries["start"] = new P2(2, entryY);
            lv.entries["edge"] = lv.entries["start"];
            lv.entries["workshop"] = new P2(31, 3);
            return lv;
        }

        P2? PassWatchtowerSpot(P2 start)
        {
            // Ścieżka odchodzi od północnej strony traktu w środkowej części przełęczy.
            // Nie zmienia położenia wrogów, roślin ani identyfikatorów pozostałych obiektów.
            var occupied = new HashSet<P2>(lv.entries.Values);
            foreach (var o in lv.objects) occupied.Add(new P2(o.x, o.y));
            foreach (var s in lv.spawns) occupied.Add(new P2(s.x, s.y));
            foreach (var n in lv.pendingNpcs) occupied.Add(new P2(n.x, n.y));

            List<P2> bestTrail = null;
            int bestCuts = int.MaxValue;
            for (int x = m.w / 3; x < m.w * 2 / 3; x++)
            {
                var from = new P2(x - 3, start.y);
                var bend = new P2(from.x, start.y - 5);
                var turn = new P2(x, bend.y);
                var site = new P2(x, start.y - 9 - x % 3);
                if (occupied.Contains(new P2(site.x - 1, site.y)) || occupied.Contains(new P2(site.x + 1, site.y))) continue;
                var trail = new List<P2> { from };
                trail.AddRange(U.Line(from, bend));
                trail.AddRange(U.Line(bend, turn));
                trail.AddRange(U.Line(turn, site));
                if (trail.Exists(p => occupied.Contains(p) || m.G(p.x, p.y).water)) continue;
                int cuts = trail.FindAll(p => lv.Blocked(p.x, p.y)).Count;
                if (cuts >= bestCuts || PathFinder.Find(lv, start, from, 7000, true, allowTargetBlocked: false) == null) continue;
                bestTrail = trail;
                bestCuts = cuts;
                if (bestCuts == 0) break;
            }
            if (bestTrail == null) return null;

            var tower = bestTrail[bestTrail.Count - 1];
            for (int i = 1; i < bestTrail.Count; i++)
            {
                var p = bestTrail[i];
                m.SetF(p.x, p.y, null);
                m.SetG(p.x, p.y, i < bestTrail.Count - 2 ? "dirt_road" : "stone_floor");
            }
            foreach (int dx in new[] { -1, 1 })
                if (!m.HasF(tower.x + dx, tower.y)) m.SetF(tower.x + dx, tower.y, "rubble");
            return tower;
        }

        /// <summary>Ostatnio dodany podpis obiektu fabularnego dostaje warunek widoczności (labelIf) i klucz „zobaczone”.</summary>
        void StoryLabelCond(StoryObjectDef story, MapObject o)
        {
            if (string.IsNullOrEmpty(story.labelIf) || lv.labels.Count == 0) return;
            var lb = lv.labels[lv.labels.Count - 1];
            lb.cond = story.labelIf; lb.seen = "seen_" + (ld?.id ?? "") + "_" + story.dialogue; lb.ox = o.x; lb.oy = o.y;
        }

        /// <summary>Kaskada zastawek (Thadwen): źródło, kamienne koryto z trzema zastawkami jedna nad drugą i tarasy po wschodniej stronie.
        /// Stan wody i zastawek odświeża Game.UpdateCascadeVisuals (zmienne cas_g, cas_s, cas_d).</summary>
        bool BuildCascade(StoryObjectDef story)
        {
            P2 from = lv.entries.TryGetValue("start", out var st) ? st : new P2(m.w / 2, m.h / 2);
            foreach (var label in lv.labels) if (label.kind == "plaza") { from = new P2(label.tx, label.ty); break; }
            for (int pass = 0; pass < 2; pass++)
            for (int r = 9; r <= 32; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = from.x + dx, y = from.y + dy;
                        if (!CascadeFits(x, y, pass == 0)) continue;
                        // pole uprawne (tarasy) po wschodniej stronie koryta: suchy grunt
                        for (int k = -3; k <= 6; k++)
                            for (int t = 1; t <= 5; t++)
                                if (k != 0 && k != 4 && m.In(x + t, y + k) && !m.HasF(x + t, y + k) && !m.G(x + t, y + k).indoor && OpenGround.Contains(m.GId(x + t, y + k)) && lv.ObjectAt(x + t, y + k) == null)
                                    m.SetG(x + t, y + k, "dry_grass");
                        for (int k = -7; k <= 7; k++) for (int t = -1; t <= 1; t++) m.SetF(x + t, y + k, null);   // drzewa i krzaki przy korycie wycięte – da się je obejść
                        string[] parts = { "spring", "seg0", "gate_g", "seg1", "seg1", "seg1", "gate_s", "seg2", "seg2", "seg2", "gate_d", "seg3", "seg3" };
                        for (int k = 0; k < parts.Length; k++)
                        {
                            int yy = y - 6 + k;
                            m.SetF(x, yy, null);
                            bool gate = parts[k].StartsWith("gate");
                            bool onRoad = RoadTile(x, yy);   // koryto pod drogą: kładka – da się przejść
                            var o = lv.AddObject(gate ? "special" : "channel", x, yy, gate ? "sluice_open" : parts[k] == "spring" ? "channel_spring" : "channel_water", gate || !onRoad, false);
                            o.data2 = "cas_" + parts[k];
                            if (gate)
                            {
                                o.name = parts[k] == "gate_g" ? "Górna zastawka" : parts[k] == "gate_s" ? "Środkowa zastawka" : "Dolna zastawka";
                                o.script = parts[k] == "gate_s" ? "dialogue:" + story.dialogue : "dialogue:dlg_cascade_" + (parts[k] == "gate_g" ? "upper" : "lower");
                            }
                            else o.name = parts[k] == "spring" ? "Źródło kaskady" : "Koryto kaskady";
                        }
                        lv.AddLabel(story.name, x, y - 7, "landmark", x - 1, y);
                        return true;
                    }
            return false;
        }

        bool RoadTile(int x, int y) { var g = m.GId(x, y); return g != null && (g.Contains("road") || g == "cobble" || g == "bridge" || g == "dock"); }

        /// <summary>Czy w kolumnie x (y−7..y+7) zmieści się kaskada. Najpierw bez dróg w pobliżu; w drugim przejściu koryto może przeciąć drogę (kładka), ale nie zastawka.</summary>
        bool CascadeFits(int x, int y, bool strict)
        {
            if (!AwayFromArrival(new P2(x, y - 6), 6) || !AwayFromArrival(new P2(x, y), 6)
                || !AwayFromArrival(new P2(x, y + 6), 6)) return false;
            foreach (int k in new[] { -4, 0, 4 }) if (RoadTile(x, y + k)) return false;
            for (int k = -7; k <= 7; k++)
                for (int t = -1; t <= 1; t++)
                {
                    int xx = x + t, yy = y + k;
                    if (strict && RoadTile(xx, yy)) return false;
                    if (!m.In(xx, yy) || xx < 2 || yy < 2 || xx >= m.w - 2 || yy >= m.h - 2) return false;
                    if (m.G(xx, yy).indoor || m.G(xx, yy).water || !m.G(xx, yy).walk || lv.ObjectAt(xx, yy) != null || (m.HasF(xx, yy) && IsBuildingTile(m.FId(xx, yy)))) return false;
                    if (lv.entries.ContainsValue(new P2(xx, yy)) || lv.pendingNpcs.Exists(n => n.x == xx && n.y == yy) || lv.spawns.Exists(s => s.x == xx && s.y == yy)) return false;
                }
            int open = 0, all = 0;
            for (int k = -3; k <= 6; k++) for (int t = 1; t <= 5; t++) { all++; if (m.In(x + t, y + k) && !m.HasF(x + t, y + k) && !m.G(x + t, y + k).indoor && OpenGround.Contains(m.GId(x + t, y + k))) open++; }
            return open * 10 >= all * 7;
        }

        static readonly HashSet<string> OpenGround = new HashSet<string> { "grass", "grass_lush", "sand", "dry_grass", "dirt", "farmland", "tundra", "savanna_grass" };

        /// <summary>Miejsce poza zabudową: od rynku na zewnątrz szuka pola, wokół którego (promień 6) co najmniej 70% to wolna, niezabudowana ziemia.</summary>
        P2? OpenGroundSpot(P2 from)
        {
            foreach (var label in lv.labels) if (label.kind == "plaza") { from = new P2(label.tx, label.ty); break; }
            for (int r = 10; r <= 30; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = from.x + dx, y = from.y + dy;
                        if (!m.In(x, y) || lv.Blocked(x, y) || m.G(x, y).indoor || lv.ObjectAt(x, y) != null) continue;
                        int open = 0, all = 0;
                        for (int yy = y - 6; yy <= y + 6; yy++)
                            for (int xx = x - 6; xx <= x + 6; xx++)
                            {
                                if ((xx - x) * (xx - x) + (yy - y) * (yy - y) > 36) continue;
                                all++;
                                if (m.In(xx, yy) && !m.HasF(xx, yy) && !m.G(xx, yy).indoor && OpenGround.Contains(m.GId(xx, yy))) open++;
                            }
                        if (open * 10 >= all * 7) return new P2(x, y);
                    }
            return null;
        }

        bool PlaceInHome(StoryObjectDef story, string homeName)
        {
            P2 near = lv.entries.TryGetValue("start", out var st) ? st : new P2(m.w / 2, m.h / 2);
            foreach (var label in lv.labels) if (label.kind == "dock" || label.kind == "plaza") { near = new P2(label.tx, label.ty); if (label.kind == "dock") break; }
            var cands = new List<Building>();
            foreach (var b in buildings)
                if ((b.type == "house" || b.type == null) && b.name == null && !(lv.houseRect != null && lv.houseRect.x == b.r.x && lv.houseRect.y == b.r.y)) cands.Add(b);
            cands.Sort((a, c) => P2.Cheb(new P2(a.r.cx, a.r.cy), near).CompareTo(P2.Cheb(new P2(c.r.cx, c.r.cy), near)));
            foreach (var b in cands)
            {
                P2? inner = null;
                for (int y = b.r.y + 1; y < b.r.y + b.r.h - 1 && inner == null; y++)
                    for (int x = b.r.x + 1; x < b.r.x + b.r.w - 1; x++)
                        if (P2.Cheb(new P2(x, y), b.door) <= 1 && !lv.Blocked(x, y)) { inner = new P2(x, y); break; }
                if (inner == null) continue;
                P2? best = null; int bd = -1;
                for (int y = b.r.y + 1; y < b.r.y + b.r.h - 1; y++)
                    for (int x = b.r.x + 1; x < b.r.x + b.r.w - 1; x++)
                    {
                        var p = new P2(x, y);
                        if (lv.Blocked(x, y) || lv.ObjectAt(x, y) != null || p == inner.Value || !AwayFromArrival(p, 6)
                            || lv.pendingNpcs.Exists(n => n.x == x && n.y == y)) continue;
                        if (PathFinder.Find(lv, inner.Value, p, 400, true) == null) continue;
                        int d = P2.Cheb(p, inner.Value);
                        if (d > bd) { bd = d; best = p; }
                    }
                if (best == null) continue;
                var o = lv.AddObject("special", best.Value.x, best.Value.y, story.sprite ?? "trunk");
                o.name = story.name;
                o.script = "dialogue:" + story.dialogue;
                b.name = homeName;
                var fr = b.doorSide >= 0 ? new P2(b.door.x + SideDir[b.doorSide].x, b.door.y + SideDir[b.doorSide].y) : b.door;
                lv.AddLabel(homeName, b.r.cx, b.r.y, "landmark", fr.x, fr.y);
                StoryLabelCond(story, o);
                return true;
            }
            return false;
        }

        // Wolne pole w dalszej części poziomu: wybór spośród ~30% najdalszych (drogą) od wejścia osiągalnych pól,
        // nie przy zejściu na niższe piętro i nie przy wejściu.
        P2? DeepStorySpot(P2 anchor)
        {
            var dist = new Dictionary<P2, int> { [anchor] = 0 };
            var queue = new Queue<P2>(); queue.Enqueue(anchor);
            var order = new List<P2>();
            while (queue.Count > 0)
            {
                var c = queue.Dequeue(); order.Add(c);
                foreach (var d in new[] { new P2(0, 1), new P2(0, -1), new P2(1, 0), new P2(-1, 0) })
                {
                    var n = new P2(c.x + d.x, c.y + d.y);
                    if (!m.In(n) || dist.ContainsKey(n) || lv.Blocked(n.x, n.y) || m.G(n.x, n.y).water) continue;
                    dist[n] = dist[c] + 1; queue.Enqueue(n);
                }
            }
            var pool = new List<P2>();
            int max = order.Count > 0 ? dist[order[order.Count - 1]] : 0;
            for (int i = order.Count - 1; i >= 0 && pool.Count < 400; i--)
            {
                var p = order[i];
                if (dist[p] < max * 0.55f) break;
                if (lv.ObjectAt(p.x, p.y) != null || lv.entries.ContainsValue(p)
                    || lv.pendingNpcs.Exists(n => n.x == p.x && n.y == p.y) || lv.spawns.Exists(s => s.x == p.x && s.y == p.y)) continue;
                if (lv.entries.TryGetValue("stairs_down", out var sd) && P2.Cheb(p, sd) < 5) continue;
                pool.Add(p);
            }
            return pool.Count > 0 ? pool[rng.Next(pool.Count)] : (P2?)null;
        }

        P2? StoryObjectSpot(P2 anchor, Predicate<P2> fits = null)
        {
            for (int radius = 1; radius <= 8; radius++)
                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius) continue;
                    var p = new P2(anchor.x + dx, anchor.y + dy);
                    if (!m.In(p) || lv.Blocked(p.x, p.y) || m.G(p.x, p.y).water || lv.ObjectAt(p.x, p.y) != null) continue;
                    if (lv.entries.ContainsValue(p) || lv.pendingNpcs.Exists(n => n.x == p.x && n.y == p.y)) continue;
                    if (lv.spawns.Exists(s => s.x == p.x && s.y == p.y)) continue;
                    if (fits != null && !fits(p)) continue;
                    if (PathFinder.Find(lv, anchor, p, 600, true) != null) return p;
                }
            return null;
        }

        // ================================================================= podłoże
        void FillGround(float scale = 0.09f)
        {
            long s = rng.Next(100000);
            var keys = new List<string>(biome.ground.Keys);
            float total = 0; foreach (var k in keys) total += biome.ground[k];
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    string g = keys.Count > 0 ? keys[0] : "grass";
                    if (keys.Count > 1)
                    {
                        float n = U.Fbm(s, x * scale, y * scale, 2) * total;
                        float acc = 0;
                        foreach (var k in keys) { acc += biome.ground[k]; if (n <= acc) { g = k; break; } }
                    }
                    if (!string.IsNullOrEmpty(ld?.ground)) g = ld.ground;
                    if (lv.snowFree && g == "snow") g = "rock_floor";
                    if (winter && !lv.snowFree && biome.snowInWinter && db.tiles.ContainsKey("snow") && (g == "grass" || g == "dry_grass" || g == "dirt" || g == "leaf_litter" || g == "moss")) g = "snow";
                    m.SetG(x, y, g);
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                }
        }

        void ScatterFeatures(float density, Func<int, int, bool> allow, float clusterScale = 0.12f)
        {
            if (biome.features.Count == 0) return;
            long s = rng.Next(100000);
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    if (m.HasF(x, y) || !allow(x, y) || m.zone[m.I(x, y)] == 2 || lv.ObjectAt(x, y) != null) continue;
                    var g = m.G(x, y);
                    if (g.water || !g.walk) continue;
                    float n = U.Fbm(s, x * clusterScale, y * clusterScale, 2);
                    float d = density * (0.3f + n * 1.6f);
                    if (rng.Float() < d)
                    {
                        string f = rng.Weighted(biome.features);
                        if (lv.snowFree && f == "tree_snow") f = "tree_pine";
                        if (winter && !lv.snowFree && f == "tree_pine" && db.tiles.ContainsKey("tree_snow")) f = "tree_snow";
                        m.SetF(x, y, f);
                        m.variant[m.I(x, y)] = (byte)rng.Next(4);
                    }
                }
        }

        void Lake(int cx, int cy, int rx, int ry, string shallow, string deep)
        {
            long s = rng.Next(100000);
            for (int y = cy - ry - 2; y <= cy + ry + 2; y++)
                for (int x = cx - rx - 2; x <= cx + rx + 2; x++)
                {
                    if (!m.In(x, y)) continue;
                    float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy) + (U.Noise(s, x * 0.3f, y * 0.3f) - 0.5f) * 0.5f;
                    if (d < 0.65f && deep != null) { m.SetG(x, y, deep); m.SetF(x, y, null); }
                    else if (d < 1f) { m.SetG(x, y, shallow); m.SetF(x, y, null); }
                }
        }

        void Road(P2 a, P2 b, string tile, int width = 1)
        {
            int x = a.x, y = a.y;
            int guard = 0;
            while ((x != b.x || y != b.y) && guard++ < 2000)
            {
                for (int oy = 0; oy < width; oy++)
                    for (int ox = 0; ox < width; ox++)
                    {
                        int px = x + ox - width / 2, py = y + oy - width / 2;
                        if (!m.In(px, py)) continue;
                        roadCells.Add(m.I(px, py));
                        var g = m.G(px, py);
                        if (g.water) m.SetG(px, py, db.tiles.ContainsKey("bridge") ? "bridge" : tile);
                        else m.SetG(px, py, tile);
                        if (m.HasF(px, py) && !IsBuildingTile(m.FId(px, py))) m.SetF(px, py, null);
                    }
                int dx = Math.Sign(b.x - x), dy = Math.Sign(b.y - y);
                if (dx != 0 && dy != 0) { if (rng.Chance(0.5)) x += dx; else y += dy; }
                else { x += dx; y += dy; }
                if (rng.Chance(0.12) && dx == 0) x += rng.Range(-1, 1);
                if (rng.Chance(0.12) && dy == 0) y += rng.Range(-1, 1);
                x = U.Clamp(x, 0, m.w - 1); y = U.Clamp(y, 0, m.h - 1);
            }
        }

        bool IsBuildingTile(string id) => id != null && (id.StartsWith("wall") || id == "fence" || id == "palisade");

        // ================================================================= budynki
        bool BuildingSiteFree(RectI r, List<RectI> taken, int margin)
        {
            if (r.x < 3 || r.y < 3 || r.x + r.w > m.w - 3 || r.y + r.h > m.h - 3) return false;
            foreach (var o in taken) if (r.Overlaps(o, margin)) return false;
            for (int y = r.y; y < r.y + r.h; y++)
                for (int x = r.x; x < r.x + r.w; x++)
                    if (m.G(x, y).water || IsRoadNear(x, y) || m.HasF(x, y) && IsBuildingTile(m.FId(x, y))) return false;
            return true;
        }

        Building PlaceBuilding(string type, int w, int h, P2 near, int radius, string wall, string floor, List<RectI> taken, int margin = 1)
        {
            // Najpierw szukamy działki przy drodze (front budynku do ulicy, drzwi od strony drogi), potem gdziekolwiek.
            RectI fallback = null;
            for (int t = 0; t < 500; t++)
            {
                int rad = radius + t / 45;   // gdy brak miejsca – szukamy coraz dalej od centrum
                int x = near.x + rng.Range(-rad, rad) - w / 2;
                int y = near.y + rng.Range(-rad, rad) - h / 2;
                var r = new RectI(x, y, w, h);
                if (!BuildingSiteFree(r, taken, margin)) continue;
                int side = -1, best = 0, bestW = int.MinValue;
                // drzwi najchętniej od frontu (południe) – widoczne spod dachu; z tyłu tylko gdy droga jest wyłącznie tam
                for (int sd = 0; sd < 4; sd++) { int sc = RoadScore(r, sd); if (sc < 2) continue; int wsc = sc + (sd == 2 ? 3 : sd == 0 ? -2 : 0); if (wsc > bestW) { bestW = wsc; best = sc; side = sd; } }
                if (best < 2) { if (fallback == null && t > 150) fallback = r; if (t < 420) continue; r = fallback ?? r; side = -1; }
                taken.Add(r);
                var b = new Building { type = type, r = r };
                BuildRoom(b, wall, floor, side);
                buildings.Add(b);
                if (side >= 0) PathToRoad(b);
                return b;
            }
            if (fallback != null)
            {
                taken.Add(fallback);
                var b = new Building { type = type, r = fallback };
                BuildRoom(b, wall, floor, -1);
                buildings.Add(b);
                return b;
            }
            return null;
        }

        /// <summary>Ile pól drogi leży tuż przed daną ścianą działki (0 = N, 1 = E, 2 = S, 3 = W).</summary>
        int RoadScore(RectI r, int side)
        {
            int n = 0;
            if (side == 0 || side == 2)
            {
                int y1 = side == 0 ? r.y - 1 : r.y + r.h, y2 = side == 0 ? r.y - 2 : r.y + r.h + 1;
                for (int x = r.x + 1; x < r.x + r.w - 1; x++) if (IsRoadNear(x, y1) || IsRoadNear(x, y2)) n++;
            }
            else
            {
                int x1 = side == 1 ? r.x + r.w : r.x - 1, x2 = side == 1 ? r.x + r.w + 1 : r.x - 2;
                for (int y = r.y + 1; y < r.y + r.h - 1; y++) if (IsRoadNear(x1, y) || IsRoadNear(x2, y)) n++;
            }
            return n;
        }

        static readonly P2[] SideDir = { new P2(0, -1), new P2(1, 0), new P2(0, 1), new P2(-1, 0) };

        /// <summary>Wydeptana ścieżka od drzwi do najbliższej drogi.</summary>
        void PathToRoad(Building b)
        {
            if (b.doorSide < 0) return;
            var d = SideDir[b.doorSide];
            string path = roadTile ?? biome.road ?? "dirt_road";
            for (int k = 1; k <= 3; k++)
            {
                int x = b.door.x + d.x * k, y = b.door.y + d.y * k;
                if (!m.In(x, y) || IsRoadNear(x, y) || m.G(x, y).water) break;
                if (m.HasF(x, y) && IsBuildingTile(m.FId(x, y))) break;
                m.SetG(x, y, path); m.SetF(x, y, null);
            }
        }

        void BuildRoom(Building b, string wall, string floor, int doorSide = -1)
        {
            var r = b.r;
            b.wall = wall;
            for (int y = r.y; y < r.y + r.h; y++)
                for (int x = r.x; x < r.x + r.w; x++)
                {
                    bool edge = x == r.x || y == r.y || x == r.x + r.w - 1 || y == r.y + r.h - 1;
                    m.SetG(x, y, floor);
                    m.SetF(x, y, edge ? wall : null);
                    m.zone[m.I(x, y)] = 2;
                }
            // drzwi – po stronie bliższej środka mapy
            int cx = m.w / 2, cy = m.h / 2;
            P2 door;
            if (doorSide < 0)
            {
                int dxs = Math.Abs(r.cx - cx), dys = Math.Abs(r.cy - cy);
                if (dys >= dxs) doorSide = r.cy < cy ? 2 : 0;
                else doorSide = r.cx < cx ? 1 : 3;
            }
            door = doorSide == 0 ? new P2(r.x + r.w / 2, r.y) : doorSide == 1 ? new P2(r.x + r.w - 1, r.y + r.h / 2) : doorSide == 2 ? new P2(r.x + r.w / 2, r.y + r.h - 1) : new P2(r.x, r.y + r.h / 2);
            b.doorSide = doorSide;
            m.SetF(door.x, door.y, null);
            m.SetG(door.x, door.y, floor);
            string doorSprite = b.carved ? "door_rock" : wall.Contains("stone") || wall.Contains("sand") ? "door_stone" : "door_wood";
            lv.AddObject("door", door.x, door.y, doorSprite, true, true);
            b.door = door;
            // okna
            for (int i = 0; i < 2; i++)
            {
                int wx = r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), wy = rng.Chance(0.5) ? r.y : r.y + r.h - 1;
                if (P2.Cheb(new P2(wx, wy), door) > 1 && db.tiles.ContainsKey(wall + "_window")) m.SetF(wx, wy, wall + "_window");
            }
        }

        /// <summary>Budynki, których drzwi wychodzą w zamknięty zaułek (otoczony innymi domami), dostają drzwi w innej ścianie.</summary>
        void FixUnreachableDoors(P2 from, Building only = null)
        {
            var reach = new bool[m.w * m.h];
            var q = new Queue<P2>();
            if (!m.In(from)) return;
            reach[m.I(from.x, from.y)] = true; q.Enqueue(from);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in P2.Dirs8)
                {
                    var n = c + d;
                    if (!m.In(n) || reach[m.I(n.x, n.y)]) continue;
                    if (m.zone[m.I(n.x, n.y)] == 2 || lv.Blocked(n.x, n.y)) continue;
                    if (d.x != 0 && d.y != 0 && lv.Blocked(c.x + d.x, c.y) && lv.Blocked(c.x, c.y + d.y)) continue;
                    reach[m.I(n.x, n.y)] = true; q.Enqueue(n);
                }
            }
            foreach (var b in buildings)
            {
                if (only != null && b != only) continue;
                if (b.doorSide < 0 || b.type == "castle") continue;
                var f0 = b.door + SideDir[b.doorSide];
                if (m.In(f0) && reach[m.I(f0.x, f0.y)]) continue;
                bool moved = false;
                var r = b.r;
                foreach (int sd in new[] { 2, 1, 3, 0 })
                {
                    if (moved) break;
                    int len = sd == 0 || sd == 2 ? r.w : r.h;
                    for (int k = 0; k < len - 2 && !moved; k++)
                    {
                    int off = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2);   // od środka ściany na boki
                    var nd = sd == 0 ? new P2(r.x + r.w / 2 + off, r.y) : sd == 1 ? new P2(r.x + r.w - 1, r.y + r.h / 2 + off) : sd == 2 ? new P2(r.x + r.w / 2 + off, r.y + r.h - 1) : new P2(r.x, r.y + r.h / 2 + off);
                    if (nd.x <= r.x && (sd == 0 || sd == 2) || nd.x >= r.x + r.w - 1 && (sd == 0 || sd == 2)) continue;
                    if (nd.y <= r.y && (sd == 1 || sd == 3) || nd.y >= r.y + r.h - 1 && (sd == 1 || sd == 3)) continue;
                    if (nd == b.door) continue;
                    var nf = nd + SideDir[sd];
                    var inner = new P2(nd.x - SideDir[sd].x, nd.y - SideDir[sd].y);
                    if (!m.In(nf) || !reach[m.I(nf.x, nf.y)]) continue;
                    if (lv.jailX0 >= 0 && inner.x >= lv.jailX0 && inner.x <= lv.jailX1 && inner.y >= lv.jailY0 && inner.y <= lv.jailY1) continue;   // nie do celi
                    if (m.HasF(inner.x, inner.y) && IsBuildingTile(m.FId(inner.x, inner.y))) continue;
                    if (lv.ObjectAt(inner.x, inner.y) != null) continue;
                    m.SetF(inner.x, inner.y, null);
                    // stare drzwi zamurować, nowe wstawić
                    var od = lv.ObjectAt(b.door.x, b.door.y);
                    string spr = od != null && od.kind == "door" ? od.sprite : "door_wood";
                    if (od != null && od.kind == "door") lv.objects.Remove(od);
                    m.SetF(b.door.x, b.door.y, b.wall);
                    m.SetF(nd.x, nd.y, null);
                    m.SetG(nd.x, nd.y, m.GId(inner.x, inner.y));
                    lv.AddObject("door", nd.x, nd.y, spr, true, true);
                    var oldFront = f0;
                    b.door = nd; b.doorSide = sd;
                    foreach (var lb in lv.labels) if (lb.tx == oldFront.x && lb.ty == oldFront.y) { lb.tx = nf.x; lb.ty = nf.y; }
                    foreach (var rf in lv.roofs) if (rf.x == r.x && rf.y == r.y && rf.w == r.w && rf.h == r.h) { rf.doorSide = sd; rf.doorX = nd.x; rf.doorY = nd.y; }
                    moved = true;
                    }
                }
            }
        }

        /// <summary>
        /// Wnętrza budynków: od drzwi musi dać się dojść do każdego miejsca, ołtarza, stanowiska, łóżka i skrzyni (wystarczy stanąć obok),
        /// a do miejsc NPC – na odległość rozmowy. Meble (ławki, stoły, beczki…) stojące na drodze są usuwane, przedmiot blokujący
        /// samo wejście – przenoszony w głąb budynku. Zabezpiecza np. przed ołtarzem zasłaniającym drzwi świątyni.
        /// </summary>
        void FixBlockedInteriors(Building only = null)
        {
            foreach (var b in buildings)
            {
                if (only != null && b != only) continue;
                if (b.doorSide < 0 || b.type == "castle") continue;
                var r = b.r;
                bool Interior(P2 p) => p.x > r.x && p.x < r.x + r.w - 1 && p.y > r.y && p.y < r.y + r.h - 1
                                       && !(lv.jailX0 >= 0 && p.x >= lv.jailX0 && p.x <= lv.jailX1 && p.y >= lv.jailY0 && p.y <= lv.jailY1);
                bool Furniture(P2 p) => m.HasF(p.x, p.y) && !IsBuildingTile(m.FId(p.x, p.y)) && lv.ObjectAt(p.x, p.y) == null && m.G(p.x, p.y).walk;
                var inner = new P2(b.door.x - SideDir[b.doorSide].x, b.door.y - SideDir[b.doorSide].y);
                if (!Interior(inner)) continue;
                // wejście zastawione przedmiotem – przenieś go jak najdalej od drzwi
                var blocker = lv.ObjectAt(inner.x, inner.y);
                if (blocker != null && blocker.blocks && blocker.kind != "door")
                {
                    P2 best = inner; int bestD = -1;
                    for (int y = r.y + 1; y < r.y + r.h - 1; y++)
                        for (int x = r.x + 1; x < r.x + r.w - 1; x++)
                        {
                            var q = new P2(x, y);
                            if (!Interior(q) || m.HasF(x, y) || lv.ObjectAt(x, y) != null || b.npcSpots.Contains(q) || !m.G(x, y).walk) continue;
                            int dd = P2.Cheb(q, b.door);
                            if (dd > bestD) { bestD = dd; best = q; }
                        }
                    if (bestD >= 0) { blocker.x = best.x; blocker.y = best.y; }
                }
                if (Furniture(inner)) m.SetF(inner.x, inner.y, null);
                // cele: miejsca do których trzeba dojść (0), stanąć obok (1) albo podejść na rozmowę (2)
                var targets = new List<(P2 p, int near)>();
                foreach (var o in lv.objects)
                    if (Interior(new P2(o.x, o.y)) && (o.kind == "altar" || o.kind == "station" || o.kind == "bed" || o.kind == "chest") && o.data2 != "deposit") targets.Add((new P2(o.x, o.y), 1));
                foreach (var sp in b.npcSpots) if (Interior(sp)) targets.Add((sp, 2));
                foreach (var e in lv.entries.Values) if (Interior(e)) targets.Add((e, 0));
                for (int y = r.y + 1; y < r.y + r.h - 1; y++)
                    for (int x = r.x + 1; x < r.x + r.w - 1; x++)
                    { var q = new P2(x, y); if (Interior(q) && !lv.Blocked(x, y) && !Furniture(q)) targets.Add((q, 0)); }
                for (int guard = 0; guard < 12; guard++)
                {
                    // najtańsze dojście: zwykłe pole 0, mebel 1 (do usunięcia); ściany i przedmioty – nieprzechodnie
                    int W = r.w, H = r.h;
                    var cost = new int[W * H]; var prev = new int[W * H];
                    for (int i = 0; i < cost.Length; i++) { cost[i] = int.MaxValue; prev[i] = -1; }
                    int Idx(P2 q) => (q.y - r.y) * W + (q.x - r.x);
                    var dq = new LinkedList<P2>();
                    cost[Idx(inner)] = 0; dq.AddFirst(inner);
                    while (dq.Count > 0)
                    {
                        var c = dq.First.Value; dq.RemoveFirst();
                        foreach (var d in P2.Dirs8)
                        {
                            var n = c + d;
                            if (!Interior(n)) continue;
                            bool furn = Furniture(n);
                            if (!furn && lv.Blocked(n.x, n.y)) continue;
                            if (d.x != 0 && d.y != 0 && lv.Blocked(c.x + d.x, c.y) && lv.Blocked(c.x, c.y + d.y)) continue;
                            int nc = cost[Idx(c)] + (furn ? 1 : 0);
                            if (nc >= cost[Idx(n)]) continue;
                            cost[Idx(n)] = nc; prev[Idx(n)] = Idx(c);
                            if (furn) dq.AddLast(n); else dq.AddFirst(n);
                        }
                    }
                    // pierwszy cel, do którego nie da się dojść bez usuwania mebli
                    int fixAt = -1;
                    foreach (var t in targets)
                    {
                        int bestC = int.MaxValue, bestI = -1;
                        for (int dy = -t.near; dy <= t.near; dy++)
                            for (int dx = -t.near; dx <= t.near; dx++)
                            {
                                var q = new P2(t.p.x + dx, t.p.y + dy);
                                if (!Interior(q) || cost[Idx(q)] == int.MaxValue) continue;
                                if (cost[Idx(q)] < bestC) { bestC = cost[Idx(q)]; bestI = Idx(q); }
                            }
                        if (bestC > 0 && bestI >= 0) { fixAt = bestI; break; }
                    }
                    if (fixAt < 0) break;
                    // usuń meble na najtańszej ścieżce
                    for (int i = fixAt; i >= 0; i = prev[i])
                    {
                        var q = new P2(r.x + i % W, r.y + i / W);
                        if (Furniture(q)) m.SetF(q.x, q.y, null);
                    }
                }
            }
        }

        /// <summary>Cechy osady + areszt w miastach, miasteczkach, portach i fortach bez koszar.</summary>
        static List<string> SettlementFeatures(LocationDef d)
        {
            var res = new List<string>(d.features);
            bool lawful = d.type == "town" || d.type == "port" || d.type == "fort" || d.type == "city" || d.type == "capital";
            if (lawful && !res.Contains("barracks")) res.Add("jail");
            return res;
        }

        /// <summary>Cela z kratą w koszarach / areszcie (koniec budynku dalej od drzwi) i skrzynia depozytu. Zwraca true, gdy cela jest po wschodniej stronie.</summary>
        bool JailCell(Building b)
        {
            var r = b.r;
            int doorX = b.door.x - r.x;
            // kolumna przegrody: cela ma 2–3 pola szerokości; przy drzwiach od północy/południa przegroda nie może stanąć w kolumnie drzwi
            int pw = 4, pe = r.w - 5;
            bool ns = b.doorSide == 0 || b.doorSide == 2;
            if (ns)
            {
                if (pw >= doorX) pw = doorX - 1;          // cela zachodnia kończy się przed kolumną drzwi
                if (pe <= doorX) pe = doorX + 1;          // cela wschodnia zaczyna się za nią
            }
            bool westOk = pw >= 3, eastOk = pe <= r.w - 4;
            bool east = b.doorSide == 3 ? eastOk : b.doorSide == 1 ? !westOk : (eastOk && (!westOk || (r.w - 2 - pe) >= (pw - 1)));
            int px = east ? pe : pw;
            if (px <= 1 || px >= r.w - 2 || (ns && px == doorX)) return east;
            for (int y = 1; y < r.h - 1; y++) m.SetF(r.x + px, r.y + y, b.wall);
            int gy = r.h / 2;
            var gate = new P2(r.x + px, r.y + gy);
            m.SetF(gate.x, gate.y, null);
            var d = lv.AddObject("door", gate.x, gate.y, b.carved ? "door_rock_bars" : "door_bars", true, false);
            d.locked = true; d.lockLevel = 3; d.data2 = "cell"; d.name = "Krata celi";
            int cx0 = east ? px + 1 : 1, cx1 = east ? r.w - 2 : px - 1;
            lv.jailX0 = r.x + cx0; lv.jailX1 = r.x + cx1; lv.jailY0 = r.y + 1; lv.jailY1 = r.y + r.h - 2;
            lv.entries["jail"] = new P2(r.x + (cx0 + cx1) / 2, r.y + gy);
            var bed = lv.AddObject("bed", r.x + (east ? cx1 : cx0), r.y + 1, "bed", true, false);
            // depozyt po drugiej stronie kraty
            int dir = east ? -1 : 1;
            for (int k = 1; k < r.w - 2; k++)
            {
                int dx = px + dir * k;
                if (dx <= 0 || dx >= r.w - 1) break;
                foreach (int dy in new[] { r.h - 2, 1 })
                {
                    var dp = new P2(r.x + dx, r.y + dy);
                    if (lv.ObjectAt(dp.x, dp.y) != null || m.HasF(dp.x, dp.y) || P2.Cheb(dp, b.door) <= 1 || P2.Cheb(dp, gate) <= 1) continue;
                    var ch = lv.AddObject("chest", dp.x, dp.y, "chest", true, false);
                    ch.locked = true; ch.lockLevel = 3; ch.data2 = "deposit"; ch.name = "Skrzynia z depozytem";
                    return east;
                }
            }
            return east;
        }

        P2 Inside(Building b, int dx, int dy) => new P2(b.r.x + U.Clamp(dx < 0 ? b.r.w + dx : dx, 1, b.r.w - 2), b.r.y + U.Clamp(dy < 0 ? b.r.h + dy : dy, 1, b.r.h - 2));

        bool FreeInside(Building b, P2 p) => b.r.Contains(p.x, p.y) && !m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null && P2.Cheb(p, b.door) > 1;

        void Furnish(Building b, bool showOnMap = true)
        {
            var r = b.r;
            void Feat(int x, int y, string t) { var p = Inside(b, x, y); if (FreeInside(b, p)) m.SetF(p.x, p.y, t); }
            void Obj(int x, int y, string kind, string sprite, string data, bool blocks)
            {
                var p = Inside(b, x, y);
                if (!FreeInside(b, p)) return;
                var o = lv.AddObject(kind, p.x, p.y, sprite, blocks, false); o.data = data;
            }
            switch (b.type)
            {
                case "inn":
                    for (int x = 2; x < r.w - 2; x++) Feat(x, 2, "counter");
                    b.npcSpots.Add(Inside(b, r.w / 2, 1));
                    Feat(1, -2, "barrel"); Feat(2, -2, "barrel");
                    for (int i = 0; i < 3; i++) { Feat(2 + i * 3, 4, "table"); }
                    Obj(-2, -2, "bed", "bed", null, true); Obj(-2, -3, "bed", "bed", null, true);
                    Feat(-2, 1, "hearth");
                    b.npcSpots.Add(Inside(b, 3, 5)); b.npcSpots.Add(Inside(b, 6, 5));
                    break;
                case "temple":
                    {
                        // ołtarz zawsze pod ścianą naprzeciw drzwi, ławki w nawie, miejsce przebudzenia przy drzwiach
                        string god = b.god ?? "pansus";
                        int side = b.doorSide < 0 ? 2 : b.doorSide;
                        bool ns = side == 0 || side == 2;
                        int wid = ns ? r.w : r.h, len = ns ? r.h : r.w;
                        // a – w poprzek nawy, d – odległość od ściany z ołtarzem (1 = tuż przy niej)
                        P2 At(int a, int dd)
                        {
                            switch (side)
                            {
                                case 0: return new P2(r.x + a, r.y + r.h - 1 - dd);
                                case 1: return new P2(r.x + dd, r.y + a);
                                case 3: return new P2(r.x + r.w - 1 - dd, r.y + a);
                                default: return new P2(r.x + a, r.y + dd);
                            }
                        }
                        void FeatAt(P2 q, string t) { if (FreeInside(b, q)) m.SetF(q.x, q.y, t); }
                        var p = At(wid / 2, 1);
                        m.SetF(p.x, p.y, null);
                        var a = lv.AddObject("altar", p.x, p.y, "altar_" + god, true, false); a.data = god;
                        a.name = "Ołtarz " + db.GodGen(god);
                        b.npcSpots.Add(At(wid / 2 + 1, 2));
                        for (int dd = 3; dd < len - 2; dd += 2) { FeatAt(At(2, dd), "bench"); FeatAt(At(wid - 3, dd), "bench"); }
                        FeatAt(At(1, 1), "brazier"); FeatAt(At(wid - 2, 1), "brazier");
                        lv.entries["temple"] = At(wid / 2, len - 2);
                        break;
                    }
                case "smith":
                    Obj(2, 2, "station", "anvil", "forge", true);
                    Feat(1, 1, "forge"); Feat(-2, 1, "weapon_rack"); Feat(-2, -2, "crate");
                    b.npcSpots.Add(Inside(b, 3, 2));
                    break;
                case "alchemist":
                case "herbalist":
                    Obj(2, 1, "station", "alchemy_table", "alchemy", true);
                    Feat(-2, 1, "shelf"); Feat(-3, 1, "shelf"); Feat(1, -2, "herbs_hanging");
                    b.npcSpots.Add(Inside(b, 2, 2));
                    break;
                case "shop":
                    for (int x = 1; x < r.w - 2; x++) Feat(x, 2, "counter");
                    Feat(1, 1, "shelf"); Feat(-2, 1, "shelf"); Feat(-2, -2, "crate"); Feat(1, -2, "barrel");
                    b.npcSpots.Add(Inside(b, r.w / 2, 1));
                    break;
                case "stable":
                    for (int x = 1; x < r.w - 1; x += 2) Feat(x, 1, "haystack");
                    b.npcSpots.Add(Inside(b, r.w / 2, r.h / 2));
                    break;
                case "castle":
                    {
                        var t = Inside(b, r.w / 2, 1);
                        m.SetF(t.x, t.y, "throne");
                        b.npcSpots.Add(new P2(t.x, t.y + 1));
                        for (int y = 3; y < r.h - 2; y += 3) { Feat(2, y, "pillar"); Feat(-3, y, "pillar"); }
                        for (int x = 3; x < r.w - 3; x++) { var p = Inside(b, x, r.h / 2); if (FreeInside(b, p) && Math.Abs(x - r.w / 2) <= 1) m.SetG(p.x, p.y, "carpet"); }
                        for (int y = 2; y < r.h - 1; y++) { var p = Inside(b, r.w / 2, y); if (!m.HasF(p.x, p.y)) m.SetG(p.x, p.y, "carpet"); }
                        Feat(1, 1, "banner"); Feat(-2, 1, "banner");
                        b.npcSpots.Add(Inside(b, r.w / 2 - 2, 3)); b.npcSpots.Add(Inside(b, r.w / 2 + 2, 3));
                        break;
                    }
                case "barracks":
                case "jail":
                    {
                        bool east = JailCell(b);
                        if (b.type == "barracks") for (int x = 1; x < r.w - 1; x += 2) Obj(x, 1, "bed", "bed", null, true);
                        else { Feat(east ? 2 : -3, 1, "table"); Feat(east ? 2 : -3, 2, "bench"); }
                        Feat(east ? 1 : -2, -2, "weapon_rack");
                        b.npcSpots.Add(Inside(b, east ? r.w / 2 - 2 : r.w / 2 + 2, r.h / 2));
                        break;
                    }
                case "warehouse":
                    for (int i = 0; i < 6; i++) Feat(1 + rng.Next(r.w - 2), 1 + rng.Next(r.h - 2), rng.Chance(0.5) ? "crate" : "barrel");
                    if (rng.Chance(0.5)) { var p = Inside(b, -2, -2); if (FreeInside(b, p)) AddChest(p, 1, true); }
                    break;
                case "guild":
                    Feat(1, 1, "shelf"); Feat(2, 1, "shelf"); Feat(-2, 1, "shelf");
                    Feat(r.w / 2, r.h / 2, "table");
                    b.npcSpots.Add(Inside(b, r.w / 2, 2));
                    break;
                default: // dom
                    Obj(1, 1, "bed", "bed", null, true);
                    Feat(-2, 1, "table"); Feat(-2, 2, "chair");
                    if (rng.Chance(0.5)) Feat(1, -2, "barrel");
                    if (rng.Chance(0.4)) Feat(r.w / 2, 1, "hearth");
                    if (rng.Chance(0.25)) { var p = Inside(b, -2, -2); if (FreeInside(b, p)) AddChest(p, 0, true); }
                    b.npcSpots.Add(Inside(b, r.w / 2, r.h / 2));
                    break;
            }
            if (showOnMap) NameAndLabel(b);
            Exterior(b);
            AddRoof(b);
        }

        string roofStyle;   // wspólny styl dachów dla całej osady

        void AddRoof(Building b)
        {
            if (b.carved || b.wall == null || b.wall.StartsWith("ruin") || b.wall == "wall_ice") return;
            string mat;
            bool cold = biome.cold || (biome.id ?? "").Contains("tundra");
            if (b.roofMaterial != null) mat = b.roofMaterial;
            else if (biome.hot || b.wall == "wall_sandstone") mat = "flat";
            else if (b.type == "castle") mat = "slate";
            else if (b.type == "temple") mat = lv.settlement && m.w >= 90 ? "copper" : "slate";
            else if (b.wall == "wall_wood")
            {
                if (roofStyle == null) roofStyle = rng.Chance(0.6) ? "thatch" : "shingle";
                mat = b.type == "house" || b.type == "stable" ? (rng.Chance(0.75) ? roofStyle : (roofStyle == "thatch" ? "shingle" : "thatch")) : "shingle";
            }
            else
            {
                if (roofStyle == null) roofStyle = cold ? "slate" : (rng.Chance(0.55) ? "clay" : "slate");
                mat = rng.Chance(0.8) ? roofStyle : (roofStyle == "clay" ? "slate" : "clay");
            }
            bool snow = !lv.snowFree && (winter || (cold && ld?.id != "argent"));
            var rd = new RoofDef { x = b.r.x, y = b.r.y, w = b.r.w, h = b.r.h, mat = mat, snow = snow && mat != "flat", seed = rng.Next(1 << 30), doorSide = b.doorSide, doorX = b.door.x, doorY = b.door.y, name = b.name };
            // komin nad paleniskiem / kuźnią
            for (int y = b.r.y; y < b.r.y + b.r.h && rd.chimney < 0; y++)
                for (int x = b.r.x; x < b.r.x + b.r.w; x++)
                {
                    var f = m.FId(x, y);
                    if (f == "hearth" || f == "forge") { rd.chimney = U.Clamp(x - b.r.x, 0, b.r.w - 1); break; }
                }
            lv.roofs.Add(rd);
        }

        // ================================================================= nazwy, szyldy i otoczenie budynków
        static readonly string[] InnAdj = { "Złotym", "Srebrnym", "Pijanym", "Wesołym", "Starym", "Czarnym", "Rudym", "Zielonym", "Kulawym", "Śpiącym", "Krzywym", "Ślepym", "Siwym", "Tłustym" };
        static readonly string[] InnNoun = { "Kuflem", "Dzikiem", "Smokiem", "Kurhańcem", "Koniem", "Kogutem", "Rycerzem", "Wędrowcem", "Niedźwiedziem", "Toporem", "Dzbanem", "Jeleniem", "Krukiem", "Kotłem", "Wilkiem", "Baranem" };

        public static string BuildingLabel(string type)
        {
            switch (type)
            {
                case "inn": return "Karczma";
                case "temple": return "Świątynia";
                case "smith": return "Kuźnia";
                case "alchemist": return "Pracownia alchemika";
                case "herbalist": return "Zielarnia";
                case "shop": return "Kramy kupca";
                case "stable": return "Stajnia";
                case "castle": return "Zamek";
                case "barracks": return "Koszary i areszt";
                case "jail": return "Areszt";
                case "warehouse": return "Magazyn";
                case "guild": return "Gildia";
                default: return null;
            }
        }

        void NameAndLabel(Building b)
        {
            string label = BuildingLabel(b.type);
            if (label == null) return;
            if (b.name == null) switch (b.type)
            {
                case "inn":
                    {
                        string custom = ld != null ? db.Text("inn_" + ld.id, null) : null;
                        string adjective = rng.Pick(InnAdj), noun = rng.Pick(InnNoun);
                        b.name = !string.IsNullOrEmpty(custom) ? custom : "Karczma „Pod " + adjective + " " + noun + "”";
                        break;
                    }
                case "temple":
                    {
                        string g = b.god ?? "pansus";
                        b.name = "Świątynia " + db.GodGen(g);
                        break;
                    }
                case "warehouse": if (buildings.Count > 0 && CountBuildings("warehouse") > 1) return; b.name = label; break;
                default: b.name = label; break;
            }
            P2 at = new P2(b.r.cx, b.r.y);
            var fr = b.doorSide >= 0 ? new P2(b.door.x + SideDir[b.doorSide].x, b.door.y + SideDir[b.doorSide].y) : b.door;
            lv.AddLabel(b.name, at.x, at.y, b.type, fr.x, fr.y);
        }

        /// <summary>Miejsce na szyld: może stać na skraju ulicy, byle nie przed drzwiami i nie na wodzie.</summary>
        bool FreeForSign(int x, int y)
        {
            if (!m.In(x, y) || x < 1 || y < 1 || x >= m.w - 1 || y >= m.h - 1) return false;
            if (m.zone[m.I(x, y)] == 2 || m.HasF(x, y) || lv.ObjectAt(x, y) != null) return false;
            var g = m.G(x, y);
            return !g.water && g.walk && !DoorFront(x, y);
        }

        bool FreeOutside(int x, int y)
        {
            if (!m.In(x, y) || x < 1 || y < 1 || x >= m.w - 1 || y >= m.h - 1) return false;
            if (m.zone[m.I(x, y)] == 2 || m.HasF(x, y) || lv.ObjectAt(x, y) != null) return false;
            var g = m.G(x, y);
            if (g.water || !g.walk || IsRoadNear(x, y)) return false;
            foreach (var bb in buildings) if (bb.doorSide >= 0) { var dd = SideDir[bb.doorSide]; for (int k = 1; k <= 2; k++) if (bb.door.x + dd.x * k == x && bb.door.y + dd.y * k == y) return false; }
            return true;
        }

        /// <summary>Wystrój wokół budynku: szyld przy drzwiach, beczki, drewno, ogródki, koryta, latarnie.</summary>
        void Exterior(Building b)
        {
            if (b.doorSide < 0 || b.type == "castle") return;
            var r = b.r;
            var d = SideDir[b.doorSide];
            var perp = new P2(d.y == 0 ? 0 : 1, d.x == 0 ? 0 : 1);
            var front = new P2(b.door.x + d.x, b.door.y + d.y);
            // szyld przy wejściu
            string signKind = null;
            switch (b.type) { case "inn": case "smith": case "alchemist": case "herbalist": case "shop": case "stable": case "guild": signKind = b.type; break; }
            if (signKind != null)
            {
                foreach (int sgn in new[] { 1, -1 })
                {
                    int sx = front.x + perp.x * sgn, sy = front.y + perp.y * sgn;
                    if (!FreeForSign(sx, sy)) { sx = front.x + perp.x * sgn * 2; sy = front.y + perp.y * sgn * 2; if (!FreeForSign(sx, sy)) continue; }
                    var o = lv.AddObject("sign", sx, sy, "sign_" + signKind, true, false);
                    o.name = "Szyld: " + (b.name ?? BuildingLabel(b.type));
                    break;
                }
            }
            // pomocnicze: ustaw cechę na pierwszym wolnym polu wzdłuż ściany (po zewnętrznej stronie)
            List<P2> Ring(int side)
            {
                var res = new List<P2>();
                var dd = SideDir[side];
                if (dd.y != 0) { int y = dd.y < 0 ? r.y - 1 : r.y + r.h; for (int x = r.x; x < r.x + r.w; x++) res.Add(new P2(x, y)); }
                else { int x = dd.x < 0 ? r.x - 1 : r.x + r.w; for (int y = r.y; y < r.y + r.h; y++) res.Add(new P2(x, y)); }
                return res;
            }
            int back = (b.doorSide + 2) % 4, left = (b.doorSide + 1) % 4, right = (b.doorSide + 3) % 4;
            void Put(int side, string f, int count, float chance = 1f)
            {
                var cells = Ring(side);
                int start = rng.Next(cells.Count);
                for (int i = 0; i < cells.Count && count > 0; i++)
                {
                    var c = cells[(start + i) % cells.Count];
                    if (!FreeOutside(c.x, c.y) || !rng.Chance(chance)) continue;
                    m.SetF(c.x, c.y, f); m.variant[m.I(c.x, c.y)] = (byte)rng.Next(4); count--;
                }
            }
            // W stałych planach pora roku zmienia grafikę, a rozmieszczenie wyposażenia pozostaje deterministyczne.
            bool hot = biome.hot, cold = (winter && !lv.hasCustomSettlement) || (biome.id != null && (biome.id.Contains("ice") || biome.id.Contains("tundra")));
            switch (b.type)
            {
                case "inn":
                    Put(b.doorSide, "barrel", 2); Put(b.doorSide, "bench", 1); Put(left, "wood_pile", 1); Put(back, "barrel", 1); Put(right, "cart", 1, 0.5f);
                    LampNear(front, perp);
                    break;
                case "smith":
                    Put(b.doorSide, "wood_pile", 1); Put(left, "trough", 1); Put(right, "crate", 1); Put(back, "wood_pile", 1);
                    break;
                case "stable":
                    Put(b.doorSide, "trough", 1); Put(left, "haystack", 2); Put(right, "cart", 1); Put(back, "haystack", 1);
                    break;
                case "shop":
                case "warehouse":
                    Put(b.doorSide, "crate", 2); Put(b.doorSide, "barrel", 1); Put(left, "cart", 1, 0.6f); Put(back, "crate", 1);
                    break;
                case "alchemist":
                case "herbalist":
                    if (!hot && !cold) { Put(left, "garden", 2); Put(b.doorSide, "flowers_yellow", 1); }
                    Put(right, "barrel", 1);
                    break;
                case "temple":
                    Put(b.doorSide, "brazier", 2);
                    if (!hot && !cold) { Put(left, "flowers_red", 2, 0.6f); Put(right, "flowers_yellow", 2, 0.6f); }
                    break;
                case "barracks":
                    Put(b.doorSide, "training_dummy", 2); Put(left, "weapon_rack", 1);
                    break;
                case "jail":
                    Put(b.doorSide, "lamp_post", 1); Put(left, "barrel", 1);
                    break;
                case "guild":
                    Put(b.doorSide, "bench", 1); LampNear(front, perp);
                    break;
                default: // dom
                    if (rng.Chance(0.6)) Put(rng.Chance(0.5) ? left : right, "wood_pile", 1);
                    if (rng.Chance(0.35)) Put(b.doorSide, "barrel", 1);
                    if (rng.Chance(0.3)) Put(b.doorSide, "bench", 1);
                    if (!hot && !cold && rng.Chance(0.55)) Garden(b, back);
                    else if (!cold && rng.Chance(0.35)) Put(rng.Chance(0.5) ? left : b.doorSide, rng.Chance(0.5) ? "flowers_red" : "flowers_yellow", 2, 0.7f);
                    break;
            }
        }

        void LampNear(P2 front, P2 perp)
        {
            foreach (int sgn in new[] { -1, 1 })
            {
                int x = front.x + perp.x * sgn * 2, y = front.y + perp.y * sgn * 2;
                if (FreeOutside(x, y)) { m.SetF(x, y, "lamp_post"); return; }
            }
        }

        /// <summary>Ogródek warzywny za domem, otoczony płotkiem.</summary>
        void Garden(Building b, int side)
        {
            var r = b.r; var d = SideDir[side];
            int gw, gh, gx, gy;
            if (d.y != 0) { gw = Math.Max(3, r.w - 2); gh = 3; gx = r.x + 1; gy = d.y < 0 ? r.y - 1 - gh : r.y + r.h + 1; }
            else { gw = 3; gh = Math.Max(3, r.h - 2); gy = r.y + 1; gx = d.x < 0 ? r.x - 1 - gw : r.x + r.w + 1; }
            for (int y = gy; y < gy + gh; y++) for (int x = gx; x < gx + gw; x++) if (!FreeOutside(x, y)) return;
            for (int y = gy; y < gy + gh; y++) for (int x = gx; x < gx + gw; x++)
                {
                    m.SetG(x, y, "farmland");
                    m.SetF(x, y, rng.Chance(0.8) ? "garden" : null);
                }
        }

        /// <summary>Latarnie wzdłuż dróg (co kilka pól, na poboczu).</summary>
        void StreetLamps(P2 center, int radius, int spacing)
        {
            int placed = 0;
            for (int y = 2; y < m.h - 2; y++)
                for (int x = 2; x < m.w - 2; x++)
                {
                    if (P2.Cheb(new P2(x, y), center) > radius || !IsRoadNear(x, y)) continue;
                    if (((x * 7 + y * 13) % spacing) != 0) continue;
                    // pobocze: sąsiednie wolne pole poza drogą
                    foreach (var dd in SideDir)
                    {
                        int px = x + dd.x, py = y + dd.y;
                        if (!FreeOutside(px, py)) continue;
                        bool near = false;
                        for (int yy = -3; yy <= 3 && !near; yy++) for (int xx = -3; xx <= 3 && !near; xx++) if (m.FId(px + xx, py + yy) == "lamp_post") near = true;
                        if (near) continue;
                        m.SetF(px, py, "lamp_post"); placed++;
                        break;
                    }
                }
        }

        /// <summary>Boczne uliczki odchodzące od głównej drogi (wieś ulicowa z zagrodami).</summary>
        void SideLanes(P2 center, int rad, string road, List<RectI> taken, int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool vertical = rng.Chance(0.5);
                int off = rng.Range(5, Math.Max(6, rad)) * (rng.Chance(0.5) ? 1 : -1);
                int len = rng.Range(rad / 2 + 3, rad + 4) * (rng.Chance(0.5) ? 1 : -1);
                P2 a = vertical ? new P2(center.x + off, center.y) : new P2(center.x, center.y + off);
                P2 bb = vertical ? new P2(a.x, U.Clamp(a.y + len, 3, m.h - 4)) : new P2(U.Clamp(a.x + len, 3, m.w - 4), a.y);
                if (!m.In(a.x, a.y) || !IsRoadNear(a.x, a.y)) continue;
                if (m.G(bb.x, bb.y).water) continue;
                Road(a, bb, road, 1);
                int x0 = Math.Min(a.x, bb.x), y0 = Math.Min(a.y, bb.y);
                taken.Add(vertical ? new RectI(a.x - 1, y0, 3, Math.Abs(bb.y - a.y) + 1) : new RectI(x0, a.y - 1, Math.Abs(bb.x - a.x) + 1, 3));
            }
        }

        void AddChest(P2 p, int tier, bool locked)
        {
            var c = lv.AddObject("chest", p.x, p.y, "chest", true, false);
            c.data = "loot";   // zwykła skrzynia z łupem – po opróżnieniu kiedyś znów coś w niej będzie (Game.RefillChest)
            c.refillLock = c.locked = locked && rng.Chance(0.6);
            c.lockLevel = tier;
            int n = rng.Range(1, 3);
            bool rare = false;
            for (int i = 0; i < n; i++)
            {
                string item = rng.Pick(tier >= 2 ? LootRare : tier == 1 ? LootMid : LootCommon);
                // najwyżej jeden cenny przedmiot w skrzyni – kolejny zamienia się na coś ze średniej półki (bez dodatkowego losowania)
                if (tier >= 2 && item != "gold") { if (rare) item = LootMid[Array.IndexOf(LootRare, item) % LootMid.Length]; else rare = true; }
                if (!db.items.ContainsKey(item)) continue;
                var st = new ItemStack(item, item == "gold" ? rng.Range(10, 40) * (tier + 1) : 1);
                if (db.items[item].durability > 0) Gear.SetCond(db, st, 0.35f + rng.Next(55) / 100f);   // znalezisko bywa sfatygowane
                c.items.Add(st);
            }
            // bardzo rzadkie znaleziska (Złota Wierzba, smocze szczątki) – osobne losowanie z miejsca skrzyni, reszta mapy bez zmian
            c.items.AddRange(SpecialChestLoot(db, new Rng(genSeed * 131 + p.x * 7919L + p.y * 104729L), tier, ld?.id));
        }

        /// <summary>Bardzo rzadkie dodatki do skrzyń: liść i kora Złotej Wierzby (od średniej półki), smocze łuski w Dolinie Kości,
        /// łuska i krew zielonego smoka w Smoczych Lasach oraz pierścienie w cennych skrzyniach.</summary>
        public static List<ItemStack> SpecialChestLoot(GameDB db, Rng r, int tier, string loc)
        {
            var res = new List<ItemStack>();
            if (tier >= 1)
            {
                if (r.Chance(0.006)) res.Add(new ItemStack("willow_leaf"));
                else if (r.Chance(0.012)) res.Add(new ItemStack("willow_bark"));
            }
            if (loc == "dolina_kosci")
            {
                if (r.Chance(0.03)) res.Add(new ItemStack(r.Pick(DragonScales)));
            }
            else if (loc == "smocze_lasy")
            {
                if (r.Chance(0.03)) res.Add(new ItemStack("green_dragon_scale"));
                if (r.Chance(0.01)) res.Add(new ItemStack("green_dragon_blood"));
            }
            if (tier >= 2 && r.Chance(0.04))
                res.Add(new ItemStack(r.Chance(0.5) ? "ring_focus" : "ring_vigor"));
            if (tier >= 2 && r.Chance(0.03))
                res.Add(new ItemStack(r.Chance(0.5) ? "lanar_fragment" : "spellbook_random"));
            res.RemoveAll(s => !db.items.ContainsKey(s.id));
            return res;
        }
        static readonly string[] DragonScales = { "red_dragon_scale", "green_dragon_scale", "blue_dragon_scale", "white_dragon_scale", "sea_dragon_scale" };

        /// <summary>Ponowne napełnienie zwykłej skrzyni (lochy, ruiny, obozy): skromniej niż przy pierwszym otwarciu – zwykle jedna rzecz,
        /// złoto o połowę mniejsze, najwyżej jeden cenny przedmiot.</summary>
        public static List<ItemStack> RefillLoot(GameDB db, Rng r, int tier, string loc)
        {
            var res = new List<ItemStack>();
            int n = r.Chance(0.25) ? 2 : 1;
            bool rare = false;
            for (int i = 0; i < n; i++)
            {
                string item = r.Pick(tier >= 2 ? LootRare : tier == 1 ? LootMid : LootCommon);
                if (tier >= 2 && item != "gold") { if (rare) item = LootMid[Array.IndexOf(LootRare, item) % LootMid.Length]; else rare = true; }
                if (!db.items.ContainsKey(item)) continue;
                var st = new ItemStack(item, item == "gold" ? r.Range(5, 20) * (tier + 1) : 1);
                if (db.items[item].durability > 0) Gear.SetCond(db, st, 0.35f + r.Next(55) / 100f);
                res.Add(st);
            }
            res.AddRange(SpecialChestLoot(db, r, tier, loc));
            return res;
        }

        /// <summary>Szczątki smoka (Dolina Kości) albo porzucone juki Łowców Smoków (Smocze Lasy): kości, trochę złota,
        /// rzadko smocza łuska lub krew (tylko w jukach łowców).</summary>
        public static List<ItemStack> RemainsLoot(GameDB db, Rng r, string loc)
        {
            var res = new List<ItemStack>();
            bool bones = loc == "dolina_kosci";
            if (bones) res.Add(new ItemStack("bone_dust", r.Range(1, 3)));
            if (r.Chance(0.6)) res.Add(new ItemStack("gold", r.Range(5, 25)));
            if (r.Chance(0.10)) res.Add(new ItemStack(bones ? r.Pick(DragonScales) : "green_dragon_scale"));
            if (!bones && r.Chance(0.03)) res.Add(new ItemStack("green_dragon_blood"));
            if (!bones && r.Chance(0.4)) res.Add(new ItemStack(r.Pick(new[] { "torch", "ration", "arrows", "bandage" })));
            res.RemoveAll(s => !db.items.ContainsKey(s.id));
            return res;
        }

        void PlaceDragonRemains(LocationDef def)
        {
            var r = new Rng(genSeed * 977 + 31);
            P2 st = lv.entries.TryGetValue("start", out var s0) ? s0 : lv.entries.TryGetValue("gate", out var g0) ? g0 : new P2(m.w / 2, m.h / 2);
            var reach = ReachableFrom(lv, st);
            var spots = new List<P2>();
            for (int y = 2; y < m.h - 2; y++)
                for (int x = 2; x < m.w - 2; x++)
                    if (reach[m.I(x, y)] && !lv.Blocked(x, y) && lv.ObjectAt(x, y) == null && !m.G(x, y).water && P2.Cheb(st, new P2(x, y)) >= 8) spots.Add(new P2(x, y));
            bool bones = def.id == "dolina_kosci";
            for (int i = 0; i < 3 && spots.Count > 0; i++)
            {
                int k = r.Next(spots.Count);
                var p = spots[k]; spots.RemoveAt(k);
                var o = lv.AddObject("chest", p.x, p.y, bones ? "barrow_dug" : "trunk", true, false);
                o.data = "remains";
                o.name = bones ? "Szczątki smoka" : "Porzucone juki Łowców Smoków";
                o.items = RemainsLoot(db, r, def.id);
            }
        }
        static readonly string[] LootCommon = { "gold", "ration", "bread", "bandage", "torch", "candle", "healing_ointment", "arrows", "leather_scraps", "salt", "honey", "lamp_oil", "timber" };
        static readonly string[] LootMid = { "gold", "healing_potion", "antidote", "iron_dagger", "lockpick", "silver_ring", "elixir_awareness", "alchemical_fire", "bolts", "wax", "sulfur", "repair_kit", "rune_stone", "iron_ingot" };
        static readonly string[] LootRare = { "gold", "regen_potion", "blessed_elixir", "steel_sword", "amber_amulet", "noctus_flower", "luck_elixir", "red_steel_ingot",
            "rune_ember", "rune_frost", "rune_storm", "rune_edge", "rune_guard", "rune_hearth", "rune_life", "rune_endurance", "rune_blood", "book_runes", "rune_stone" };

        internal static void AddAlchemyBookToChest(GameDB db, MapObject chest, Rng rng, string location)
        {
            bool owned = chest.data2 == "owned";
            if (!string.IsNullOrEmpty(chest.script) || (!owned && (chest.data2 != null || chest.data != "loot"))) return;

            (double chance, int maxSkill) = owned ? chest.data switch
            {
                "guild" when location == "kazalfell" => (0.25, 70),
                "alchemist" => (0.25, 70),
                "herbalist" => (0.15, 35),
                "shop" or "guild" => (0.06, 35),
                _ => (0.02, 20)
            } : chest.lockLevel switch
            {
                >= 2 => (0.07, 90),
                1 => (0.04, 40),
                _ => (0.02, 25)
            };
            var book = db.RollAlchemyBook(rng, chance, maxSkill);
            if (book != null) chest.items.Add(book);
        }

        // ================================================================= cudze skrzynie, szafy i kufry (do okradania)
        /// <summary>Wyposażenie budynków w osadach w schowki mieszkańców: szafy, komody, kufry, skrzynie kupieckie.
        /// Zwykle zamknięte na zamek (wytrych), zabranie czegokolwiek to kradzież. Osobne losowanie (genSeed), żeby nie przestawiać
        /// reszty osady (identyfikatory obiektów w starych zapisach zostają te same – nowe schowki dostają kolejne numery).</summary>
        void AddOwnedContainers()
        {
            var crng = new Rng(genSeed * 31 + 4242);
            // skrzynie z wcześniejszego wyposażenia (domy, magazyny) też mają właściciela
            foreach (var o in lv.objects)
            {
                if (o.kind != "chest" || o.data2 != null) continue;
                var home = buildings.Find(b => o.x > b.r.x && o.x < b.r.x + b.r.w - 1 && o.y > b.r.y && o.y < b.r.y + b.r.h - 1);
                if (home == null) continue;
                o.data2 = "owned"; o.data = home.type; o.name = "Skrzynia";
                if (!o.locked && crng.Chance(0.5)) o.locked = true;
            }
            foreach (var b in buildings)
            {
                if (b.wall == null || b.wall.StartsWith("ruin")) continue;
                foreach (var (sprite, name, tier, lockCh) in ContainerPlan(b.type, crng))
                {
                    if (lv.objects.Exists(o => o.kind == "chest" && o.data2 == "owned" && b.r.Contains(o.x, o.y) && o.sprite == sprite && sprite == "chest")) continue;
                    var p = ContainerSpot(b, crng, sprite == "wardrobe");
                    if (p == null) continue;
                    var c = lv.AddObject("chest", p.Value.x, p.Value.y, sprite, true, false);
                    c.data = b.type; c.data2 = "owned"; c.name = name; c.lockLevel = tier; c.locked = crng.Chance(lockCh);
                    c.items = OwnedLoot(db, crng, b.type, tier);
                }
            }
        }

        /// <summary>Jakie schowki stoją w budynku danego rodzaju: (grafika, nazwa, poziom zamka 0–3, szansa, że zamknięty).</summary>
        static List<(string, string, int, float)> ContainerPlan(string type, Rng r)
        {
            var res = new List<(string, string, int, float)>();
            switch (type)
            {
                case "inn":
                    res.Add(("strongbox", "Szkatuła karczmarza", 2, 0.9f));
                    res.Add(("trunk", "Kufer podróżnego", r.Chance(0.5) ? 0 : 1, 0.7f));
                    break;
                case "shop": case "guild":
                    res.Add(("strongbox", "Skrzynia kupiecka", 2, 0.9f));
                    if (r.Chance(0.5)) res.Add(("chest", "Skrzynia z towarem", 1, 0.7f));
                    break;
                case "smith": res.Add(("chest", "Skrzynia kowala", 1, 0.7f)); break;
                case "alchemist": case "herbalist": res.Add(("dresser", "Szafka z ingrediencjami", 1, 0.75f)); break;
                case "castle":
                    res.Add(("strongbox", "Skarbczyk", 3, 0.95f));
                    res.Add(("wardrobe", "Szafa", 1, 0.6f));
                    if (r.Chance(0.5)) res.Add(("trunk", "Kufer", 2, 0.85f));
                    break;
                case "barracks": res.Add(("trunk", "Żołnierski kufer", 1, 0.7f)); break;
                case "warehouse": res.Add(("chest", "Skrzynia", 1, 0.75f)); break;
                case "stable": if (r.Chance(0.4)) res.Add(("trunk", "Kufer z uprzężą", 0, 0.5f)); break;
                case "house": case null: case "":
                    if (r.Chance(0.85))
                    {
                        int k = r.Next(3);
                        res.Add(k == 0 ? ("wardrobe", "Szafa", r.Chance(0.7) ? 0 : 1, 0.6f) : k == 1 ? ("dresser", "Komoda", r.Chance(0.7) ? 0 : 1, 0.6f) : ("trunk", "Kufer", r.Chance(0.6) ? 0 : 1, 0.7f));
                    }
                    break;
            }
            return res;
        }

        /// <summary>Wolne pole przy ścianie w środku budynku: nie przy drzwiach, nie na miejscu mieszkańca i nie odcina żadnej części wnętrza.</summary>
        P2? ContainerSpot(Building b, Rng r, bool northWall)
        {
            var rr = b.r;
            bool In(int x, int y) => x > rr.x && x < rr.x + rr.w - 1 && y > rr.y && y < rr.y + rr.h - 1
                                     && !(lv.jailX0 >= 0 && x >= lv.jailX0 && x <= lv.jailX1 && y >= lv.jailY0 && y <= lv.jailY1);
            var cand = new List<P2>();
            for (int y = rr.y + 1; y < rr.y + rr.h - 1; y++)
                for (int x = rr.x + 1; x < rr.x + rr.w - 1; x++)
                {
                    if (!In(x, y)) continue;
                    bool wallSide = northWall ? y == rr.y + 1 : (x == rr.x + 1 || x == rr.x + rr.w - 2 || y == rr.y + 1 || y == rr.y + rr.h - 2);
                    if (!wallSide) continue;
                    var q = new P2(x, y);
                    if (!FreeInside(b, q) || !m.G(x, y).walk || lv.Blocked(x, y)) continue;
                    if (b.npcSpots.Exists(n => P2.Cheb(n, q) <= 0) || lv.pendingNpcs.Exists(n => n.x == x && n.y == y)) continue;
                    bool entry = false; foreach (var e in lv.entries.Values) if (e == q) entry = true;
                    if (entry) continue;
                    cand.Add(q);
                }
            if (cand.Count == 0 && northWall) return ContainerSpot(b, r, false);
            r.Shuffle(cand);
            // dostępność: z pola przy drzwiach dojdziesz do wszystkich wolnych pól wnętrza także z nowym schowkiem
            P2 inner = b.doorSide >= 0 ? new P2(b.door.x - SideDir[b.doorSide].x, b.door.y - SideDir[b.doorSide].y) : b.door;
            int Reach(P2? skip)
            {
                if (!In(inner.x, inner.y) || lv.Blocked(inner.x, inner.y) || (skip != null && skip.Value == inner)) return -1;
                var seen = new HashSet<P2> { inner }; var q = new Queue<P2>(); q.Enqueue(inner);
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    foreach (var d in SideDir)
                    {
                        var n = c + d;
                        if (!In(n.x, n.y) || seen.Contains(n) || lv.Blocked(n.x, n.y) || (skip != null && n == skip.Value)) continue;
                        seen.Add(n); q.Enqueue(n);
                    }
                }
                return seen.Count;
            }
            int before = Reach(null);
            if (before < 0) return null;
            foreach (var q in cand)
            {
                // schowek przy ścianie nie może też przyklejać się do innego obiektu tak, by zasłonić mu dojście
                if (Reach(q) != before - 1) continue;
                bool crowd = false;
                foreach (var o in lv.objects) if (o.blocks && o.kind != "door" && P2.Cheb(new P2(o.x, o.y), q) <= 1) { crowd = true; break; }
                if (crowd) continue;
                return q;
            }
            return null;
        }

        /// <summary>Zawartość cudzego schowka wg rodzaju budynku (też przy uzupełnianiu po kilkunastu dniach).</summary>
        public static List<ItemStack> OwnedLoot(GameDB db, Rng r, string type, int tier)
        {
            string[] pool; int g0, g1;
            switch (type)
            {
                case "inn": pool = new[] { "ale", "wine", "bread", "cheese", "candle", "dried_meat", "blekitnik", "salt", "honey", "knife" }; g0 = 5; g1 = 30; break;
                case "shop": case "guild": pool = new[] { "lockpick", "candle", "lamp_oil", "silver_ring", "amber_amulet", "cloth", "wax", "salt", "bandage", "repair_kit", "travel_cloak" }; g0 = 20; g1 = 90; break;
                case "smith": pool = new[] { "iron_ingot", "steel_ingot", "coal", "repair_kit", "iron_dagger", "knife", "rune_stone", "leather" }; g0 = 10; g1 = 45; break;
                case "alchemist": case "herbalist": pool = new[] { "healing_potion", "healing_ointment", "antidote", "empty_flask", "alcohol", "milk_root", "zimnica_leaf", "szarzyca_leaf", "honey", "elixir_awareness", "wax" }; g0 = 10; g1 = 40; break;
                case "castle": pool = new[] { "silver_ring", "amber_amulet", "golden_ring_council", "wine", "blessed_elixir", "regen_potion", "steel_dagger", "fur_cloak", "red_steel_ingot", "luck_elixir" }; g0 = 60; g1 = 200; break;
                case "barracks": pool = new[] { "bolts", "arrows", "bandage", "ration", "iron_dagger", "leather_cap", "healing_ointment", "lockpick" }; g0 = 5; g1 = 25; break;
                case "warehouse": pool = new[] { "ration", "salt", "timber", "coal", "cloth", "leather", "lamp_oil", "horse_feed", "iron_ingot" }; g0 = 0; g1 = 15; break;
                case "stable": pool = new[] { "horse_feed", "leather", "leather_scraps", "apple", "bread" }; g0 = 0; g1 = 10; break;
                default: pool = new[] { "bread", "cheese", "apple", "candle", "linen_shirt", "linen_trousers", "knife", "bandage", "ale", "honey", "salt", "silver_ring", "leather_scraps", "dried_meat", "empty_flask" }; g0 = 2; g1 = 20; break;
            }
            var res = new List<ItemStack>();
            float mult = 1 + tier * 0.5f;
            if (g1 > 0 && r.Chance(0.75)) res.Add(new ItemStack("gold", Math.Max(1, (int)(r.Range(g0, g1) * mult))));
            int n = r.Range(1, 2 + (tier >= 2 ? 1 : 0));
            for (int i = 0; i < n; i++)
            {
                string id = r.Pick(pool);
                if ((id == "golden_ring_council" || id == "luck_elixir") && !r.Chance(0.12)) id = "silver_ring";
                if (id == "silver_ring" && type != "castle" && !r.Chance(0.35)) id = "candle";
                if (db == null || !db.items.TryGetValue(id, out var d)) continue;
                int cnt = d.stack > 1 ? (id == "arrows" || id == "bolts" ? r.Range(5, 15) : r.Range(1, Math.Min(3, d.stack))) : 1;
                var st = new ItemStack(id, cnt);
                if (d.durability > 0) Gear.SetCond(db, st, 0.55f + r.Next(45) / 100f);
                var same = res.Find(x => x.id == id && x.Plain);
                if (same != null && d.stack > 1) same.count = Math.Min(d.stack, same.count + cnt); else res.Add(st);
            }
            return res;
        }

        // ================================================================= osoby
        void AddNpc(string role, P2 p, string race = null, string npcId = null, string shop = null, string dialogue = null, string god = null, string reqVar = null)
        {
            if (!m.In(p.x, p.y)) return;
            lv.pendingNpcs.Add(new PendingNpc { npc = npcId, role = role, race = race ?? PickRace(), x = p.x, y = p.y, shop = shop, dialogue = dialogue, god = god, reqVar = reqVar });
        }

        string PickRace()
        {
            if (ld != null && ld.races.Count > 0) return rng.Pick(ld.races);
            return "human";
        }

        string DefaultShop(string role)
        {
            switch (role)
            {
                case "innkeeper": return "inn";
                case "smith": return "smith";
                case "merchant": return "general";
                case "alchemist": return "alchemist";
                case "herbalist": return "herbalist";
                case "priest": return "temple";
                case "stablemaster": return "stable";
                case "captain": return "port";
                default: return null;
            }
        }

        void PlaceNamedNpcs(bool matchTempleGod = false)
        {
            if (ld == null) return;
            foreach (var np in ld.npcs)
            {
                for (int i = 0; i < Math.Max(1, np.count); i++)
                {
                    Building b = null;
                    if (!string.IsNullOrEmpty(np.building))
                        b = buildings.Find(bb => bb.type == np.building && (!matchTempleGod || bb.type != "temple" || np.god == null || bb.god == np.god));
                    P2 p;
                    if (np.npc != null && lv.entries.TryGetValue("npc:" + np.npc, out var site)) p = site;
                    else if (np.building == "dock" && lv.labels.Find(l => l.kind == "dock") is MapLabel dock
                        && (StoryObjectSpot(new P2(dock.tx, dock.ty), p => AwayFromArrival(p, 6))
                            ?? StoryObjectSpot(new P2(dock.tx, dock.ty))) is P2 shore) p = shore;
                    else if (b != null && b.npcSpots.Count > 0) { p = b.npcSpots[0]; b.npcSpots.RemoveAt(0); }
                    else if (b != null) p = new P2(b.r.cx, b.r.cy);
                    else p = RandomOpen(lv.entries.TryGetValue("plaza", out var pl) ? pl : new P2(m.w / 2, m.h / 2), 6);
                    var nd = db.Npc(np.npc);
                    string role = np.role ?? nd?.role ?? "villager";
                    string shop = np.shop ?? nd?.shop ?? DefaultShop(role);
                    AddNpc(role, p, np.race ?? nd?.race, np.npc, shop, np.dialogue, np.god ?? nd?.god);
                }
            }
        }

        bool HasNamedRole(string role)
        {
            if (ld == null) return false;
            foreach (var np in ld.npcs)
            {
                var nd = db.Npc(np.npc);
                if ((np.role ?? nd?.role) == role) return true;
            }
            return false;
        }

        /// <summary>Miejsce na obiekt krajobrazu (pulpit, kapliczka, krąg, obóz…): poza budynkami z marginesem, z dala od drzwi
        /// i punktów wejścia, nie na drodze – żeby nie zastawić przejścia. Gdy brak takiego miejsca – zwykłe wolne pole.</summary>
        P2 RandomSpot(P2 near, int radius, int clear)
        {
            for (int t = 0; t < 300; t++)
            {
                int x = near.x + rng.Range(-radius, radius), y = near.y + rng.Range(-radius, radius);
                if (!m.In(x, y) || !m.TileWalkable(x, y) || lv.ObjectAt(x, y) != null || m.G(x, y).water || m.zone[m.I(x, y)] == 2) continue;
                if (IsRoadNear(x, y)) continue;
                var sq = new RectI(x - clear, y - clear, 2 * clear + 1, 2 * clear + 1);
                bool ok = true;
                foreach (var b in buildings) if (b.r.Overlaps(sq, 1)) { ok = false; break; }
                if (ok) foreach (var e in lv.entries.Values) if (P2.Cheb(e, new P2(x, y)) <= clear + 1) { ok = false; break; }
                if (ok) return new P2(x, y);
            }
            return RandomOpen(near, radius);
        }

        P2 RandomOpen(P2 near, int radius)
        {
            for (int t = 0; t < 200; t++)
            {
                int x = near.x + rng.Range(-radius, radius), y = near.y + rng.Range(-radius, radius);
                if (m.In(x, y) && m.TileWalkable(x, y) && lv.ObjectAt(x, y) == null && !m.G(x, y).water) return new P2(x, y);
            }
            return near;
        }

        // ================================================================= wieś / osada / port / fort
        Level GenerateVillage(LocationDef d, long seed)
        {
            int size = d.size;
            int w = 54 + size * 10, h = 42 + size * 8;
            Init(w, h, seed, d.biome);
            FillGround();
            lv.settlement = true;
            bool isPort = d.port || d.type == "port" || d.features.Contains("port");
            var center = new P2(w / 2, h / 2 - (isPort ? 4 : 0));
            if (isPort) MakeCoast();
            // droga musi odróżniać się od podłoża (w górach biome.road = skała – wtedy osada nie widziała dróg i nie stawiała budynków)
            string road = biome.road ?? "dirt_road";
            if (biome.ground.ContainsKey(road) || road == "rock_floor") road = d.type == "fort" ? "cobble" : "dirt_road";
            roadTile = road;
            // drogi
            Road(new P2(0, center.y), new P2(w - 1, center.y), road, 2);
            if (!isPort) Road(new P2(center.x, 0), new P2(center.x, h - 1), road, 2);
            else Road(new P2(center.x, 0), new P2(center.x, center.y), road, 2);
            // plac
            for (int y = -3; y <= 3; y++) for (int x = -4; x <= 4; x++) if (x * x / 16f + y * y / 9f <= 1.1f) m.SetG(center.x + x, center.y + y, road);
            lv.entries["plaza"] = center;
            var taken = new List<RectI> { new RectI(center.x - 5, center.y - 4, 11, 9) };
            // drogi jako zajęte
            taken.Add(new RectI(0, center.y - 1, w, 3));
            if (!isPort) taken.Add(new RectI(center.x - 1, 0, 3, h));
            var well = lv.AddObject("well", center.x - 2, center.y - 1, "well", true, false);
            if (d.features.Contains("notice") || d.size >= 1) { var nb = lv.AddObject("notice", center.x + 2, center.y - 1, "notice_board", true, false); nb.name = "Tablica ogłoszeń"; }
            string wall = d.type == "fort" ? "wall_stone" : (biome.hot ? "wall_sandstone" : "wall_wood");
            string floor = d.type == "fort" ? "stone_floor" : (biome.hot ? "sandstone_floor" : "wood_floor");
            int rad = 6 + size * 3;
            SideLanes(center, rad + 2, road, taken, 1 + size);
            lv.AddLabel(d.type == "fort" ? "Dziedziniec" : "Plac", center.x, center.y - 4, "plaza", center.x, center.y + 1);
            // budynki z cech lokacji
            foreach (var f in SettlementFeatures(d))
            {
                if (d.id == "grody_drimharow" && f == "stable") continue;
                string type = f, god = null;
                if (f.StartsWith("temple")) { type = "temple"; god = f.Contains(":") ? f.Split(':')[1] : (d.god ?? "pansus"); }
                int bw = 7, bh = 6;
                switch (type)
                {
                    case "inn": bw = 11; bh = 8; break;
                    case "temple": bw = 9; bh = 9; break;
                    case "smith": bw = 7; bh = 6; break;
                    case "alchemist": case "herbalist": bw = 7; bh = 6; break;
                    case "market": case "shop": type = "shop"; bw = 8; bh = 6; break;
                    case "stable": bw = 8; bh = 6; break;
                    case "guild": bw = 9; bh = 7; break;
                    case "barracks": bw = 10; bh = 6; break;
                    case "jail": bw = 9; bh = 6; break;
                    case "warehouse": bw = 8; bh = 6; break;
                    default: continue;
                }
                var b = PlaceBuilding(type, bw, bh, center, rad, type == "temple" ? "wall_stone" : wall, type == "temple" ? "temple_floor" : floor, taken);
                if (b == null) continue;
                b.god = god;
                Furnish(b);
            }
            // domy
            int houses = 4 + size * 4;
            for (int i = 0; i < houses; i++)
            {
                var b = PlaceBuilding("house", rng.Range(5, 7), rng.Range(5, 6), center, rad + 4, wall, floor, taken);
                if (b != null) Furnish(b);
            }
            // fort: palisada / mur
            if (d.type == "fort" || d.features.Contains("walls"))
            {
                int pr = rad + 7;
                var pal = new RectI(Math.Max(2, center.x - pr - 2), Math.Max(2, center.y - pr + 2), Math.Min(w - 4, pr * 2 + 4), Math.Min(h - 4, pr * 2 - 4));
                // palisada obejmuje wszystkie budynki z odstępem 2 pól (domy na obrzeżach bywały przecięte murem i bez wyjścia)
                int px0 = pal.x, py0 = pal.y, px1 = pal.x + pal.w - 1, py1 = pal.y + pal.h - 1;
                foreach (var b in buildings)
                {
                    px0 = Math.Min(px0, b.r.x - 2); py0 = Math.Min(py0, b.r.y - 2);
                    px1 = Math.Max(px1, b.r.x + b.r.w + 1); py1 = Math.Max(py1, b.r.y + b.r.h + 1);
                }
                px0 = Math.Max(1, px0); py0 = Math.Max(1, py0); px1 = Math.Min(w - 2, px1); py1 = Math.Min(h - 2, py1);
                Palisade(new RectI(px0, py0, px1 - px0 + 1, py1 - py0 + 1), d.type == "fort" ? "wall_stone" : "palisade");
            }
            // pola i płoty dla wsi
            if (d.type == "village" && !biome.hot && !winter) Fields(center, rad + 5, taken);
            // strefa osady
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (P2.Cheb(new P2(x, y), center) <= rad + 9 && m.zone[m.I(x, y)] == 0) m.zone[m.I(x, y)] = 1;
            // roślinność na obrzeżach
            ScatterFeatures(biome.featureDensity * 0.8f, (x, y) => P2.Cheb(new P2(x, y), center) > rad + 6 && m.G(x, y).id != road);
            if (isPort) Docks(center);
            StreetLamps(center, rad + 2, size >= 2 ? 9 : 13);
            // ławki i kwiaty przy placu
            foreach (var pp in new[] { new P2(center.x - 5, center.y + 2), new P2(center.x + 5, center.y + 2), new P2(center.x - 5, center.y - 2), new P2(center.x + 5, center.y - 2) })
                if (FreeOutside(pp.x, pp.y) && rng.Chance(0.7)) m.SetF(pp.x, pp.y, rng.Chance(0.6) ? "bench" : (biome.hot ? "barrel" : "flowers_red"));
            FixUnreachableDoors(new P2(center.x + 1, center.y + 2));
            FixBlockedInteriors();
            PlaceNamedNpcs();
            DefaultTownNpcs(d, center, rad);
            // drobna zwierzyna i nocne istoty na obrzeżach
            WildSpawns(Math.Max(0, 1 + d.danger), (x, y) => P2.Cheb(new P2(x, y), center) > rad + 10);
            Plants(0.4f, (x, y) => P2.Cheb(new P2(x, y), center) > rad + 4);
            Landmarks(d, center);
            DungeonEntrance(d, center, rad + 10);
            lv.entries["gate"] = new P2(1, center.y);
            lv.entries["edge"] = new P2(1, center.y);
            lv.AddLabel("Trakt", 2, center.y - 2, "gate", 1, center.y);
            lv.entries["start"] = new P2(center.x + 1, center.y + 2);
            if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = new P2(center.x, center.y + 1);
            FinalizeSettlement(lv.entries["start"]);
            if (d.id == "grody_drimharow")
            {
                // Rozbuduj Grody po wygenerowaniu osady, aby zachować identyfikatory ze starych zapisów.
                foreach (var o in lv.objects) taken.Add(new RectI(o.x, o.y, 1, 1));
                foreach (var n in lv.pendingNpcs) taken.Add(new RectI(n.x, n.y, 1, 1));
                foreach (var s in lv.spawns) taken.Add(new RectI(s.x, s.y, 1, 1));
                if (d.features.Contains("stable") && PlaceMammothStable(center, wall, floor, taken) is Building stable)
                {
                    FixUnreachableDoors(lv.entries["start"], stable);
                    FixBlockedInteriors(stable);
                    AddNpc("stablemaster", stable.npcSpots[0], "drimhar", "grody_stablemaster", "stable");
                    taken.Add(stable.r);
                }
                PlaceThrandurWorkshop(center, taken);
            }
            return lv;
        }

        void PlaceThrandurWorkshop(P2 center, List<RectI> taken)
        {
            var npc = lv.pendingNpcs.Find(n => n.npc == ThrandurId);
            if (npc == null) return;
            const int width = 5, height = 4;
            var reachable = ReachableFrom(lv, lv.entries["gate"], respectCorners: true);
            RectI site = null;
            int best = int.MinValue;
            for (int y = 3; y <= m.h - height - 3; y++)
                for (int x = 3; x <= m.w - width - 3; x++)
                {
                    var plot = new RectI(x, y, width, height);
                    if (!reachable[m.I(plot.cx, y + height)] || !reachable[m.I(plot.cx, plot.cy)]
                        || !BuildingSiteFree(plot, taken, 1)) continue;
                    int score = RoadScore(plot, 2) * 4 - P2.Cheb(center, new P2(plot.cx, plot.cy));
                    if (score <= best) continue;
                    site = plot;
                    best = score;
                }
            if (site == null) return;

            const string name = "Pracownia Thrandura Kościarza";
            SettlementPave(site.x, site.y, site.w, site.h, "wood_floor");
            m.SetF(site.x, site.y, "bones");
            m.SetF(site.x + site.w - 1, site.y, "bones");
            m.SetF(site.cx, site.cy - 1, "bench");
            m.SetF(site.cx + 1, site.cy - 1, "forge");
            lv.AddObject("station", site.cx + 1, site.cy, "anvil", true).data = "forge";
            lv.roofs.Add(new RoofDef
            {
                x = site.x, y = site.y, w = site.w, h = site.h, name = name,
                mat = RoofDef.BoneCanopy, snow = !lv.snowFree, seed = genSeed,
                doorX = site.cx, doorY = site.y + site.h - 1
            });
            npc.x = site.cx;
            npc.y = site.cy;
            lv.entries["npc:" + ThrandurId] = new P2(npc.x, npc.y);
            lv.AddLabel(name, site.cx, site.y, "landmark", site.cx, site.y + site.h - 1);
        }

        Building PlaceMammothStable(P2 center, string wall, string floor, List<RectI> taken)
        {
            const int width = 9, height = 6;
            RectI site = null;
            int best = int.MinValue, door = -1;
            for (int y = 3; y <= m.h - height - 3; y++)
                for (int x = 3; x <= m.w - width - 3; x++)
                {
                    var r = new RectI(x, y, width, height);
                    if (!BuildingSiteFree(r, taken, 1)) continue;
                    int distance = P2.Cheb(center, new P2(r.cx, r.cy));
                    for (int side = 0; side < 4; side++)
                    {
                        int score = RoadScore(r, side) * 4 - distance;
                        if (score <= best) continue;
                        site = r; best = score; door = side;
                    }
                }
            return site == null ? null : SettlementBuilding("stable", site.x, site.y, width, height, "Stajnia mamutów", wall: wall, floor: floor, side: door);
        }

        /// <summary>Ostatnie sprawdzenie osady po postawieniu obiektów krajobrazu: drzwi z dostępem z ulicy, drożne wnętrza,
        /// punkty wejścia (np. miejsce przebudzenia w świątyni) na wolnych polach.</summary>
        void FinalizeSettlement(P2 start)
        {
            AddOwnedContainers();
            FixUnreachableDoors(start);
            FixBlockedInteriors();
            foreach (var key in new List<string>(lv.entries.Keys))
            {
                var e = lv.entries[key];
                if (!m.In(e) || !lv.Blocked(e.x, e.y)) continue;
                // najbliższe wolne pole (w tym samym budynku, jeśli punkt jest w środku)
                var home = buildings.Find(b => b.r.Contains(e.x, e.y));
                P2 best = e; int bestD = int.MaxValue;
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        var q = new P2(e.x + dx, e.y + dy);
                        if (!m.In(q) || lv.Blocked(q.x, q.y)) continue;
                        if (home != null && !(q.x > home.r.x && q.x < home.r.x + home.r.w - 1 && q.y > home.r.y && q.y < home.r.y + home.r.h - 1)) continue;
                        int dd = Math.Abs(dx) + Math.Abs(dy);
                        if (dd < bestD) { bestD = dd; best = q; }
                    }
                lv.entries[key] = best;
            }
        }

        void AddGreyTongueShallows(long seed)
        {
            for (int x = 0; x < m.w; x++)
            {
                int shore = m.h - 6 + (int)((U.Noise(seed, x * 0.08f, 0) - 0.5f) * 6);
                for (int y = shore; y < m.h; y++)
                    FloodTile(x, y);
            }
        }

        void FloodTile(int x, int y)
        {
            if (m.TileWalkable(x, y) && !m.HasF(x, y) && lv.ObjectAt(x, y) == null)
                m.SetG(x, y, "water_shallow");
        }

        void MakeCoast()
        {
            int coast = m.h - 10;
            long s = rng.Next(10000);
            for (int x = 0; x < m.w; x++)
            {
                int cy = coast + (int)((U.Noise(s, x * 0.08f, 0) - 0.5f) * 6);
                for (int y = cy; y < m.h; y++)
                {
                    m.SetG(x, y, y > cy + 3 ? "water_deep" : (y == cy ? "sand" : "water_shallow"));
                    m.SetF(x, y, null);
                }
                if (cy - 1 >= 0) m.SetG(x, cy - 1, "sand");
            }
        }

        void Docks(P2 center)
        {
            int x0 = center.x - 6;
            for (int pier = 0; pier < 2; pier++)
            {
                int px = x0 + pier * 12;
                int y = center.y + 3;
                while (y < m.h - 1 && !m.G(px, y).water) { y++; }
                int startY = y;
                for (int yy = startY - 1; yy < Math.Min(m.h - 1, startY + 7); yy++) { m.SetG(px, yy, "dock"); m.SetG(px + 1, yy, "dock"); m.SetF(px, yy, null); m.SetF(px + 1, yy, null); }
                if (pier == 0)
                {
                    lv.entries["dock"] = new P2(px, startY + 1);
                    lv.AddLabel(ld.id == "amalren" ? "Białe Nabrzeże" : "Przystań", px + 1, startY - 2, "dock", px, startY);
                    if (!HasNamedRole("captain")) AddNpc("captain", new P2(px + 1, startY + 1), null, null, "port");
                    var boat = new P2(px + 2, startY + 4);
                    if (m.In(boat.x, boat.y)) m.SetF(boat.x, boat.y, "boat");
                }
            }
        }

        void Fields(P2 center, int rad, List<RectI> taken)
        {
            for (int i = 0; i < 4; i++)
            {
                int fw = rng.Range(6, 10), fh = rng.Range(4, 6);
                for (int t = 0; t < 40; t++)
                {
                    int x = center.x + rng.Range(-rad - 6, rad + 6), y = center.y + rng.Range(-rad - 4, rad + 4);
                    var r = new RectI(x, y, fw, fh);
                    if (x < 2 || y < 2 || x + fw >= m.w - 2 || y + fh >= m.h - 2) continue;
                    bool bad = false; foreach (var o in taken) if (r.Overlaps(o, 1)) { bad = true; break; }
                    if (bad) continue;
                    taken.Add(r);
                    for (int yy = y; yy < y + fh; yy++) for (int xx = x; xx < x + fw; xx++)
                        {
                            bool edge = xx == x || yy == y || xx == x + fw - 1 || yy == y + fh - 1;
                            if (m.G(xx, yy).water) continue;
                            m.SetG(xx, yy, "farmland");
                            m.SetF(xx, yy, edge && rng.Chance(0.85) ? "fence" : (rng.Chance(0.5) ? "crops" : null));
                        }
                    break;
                }
            }
        }

        void Palisade(RectI r, string wall)
        {
            walledAreas.Add(r);
            for (int x = r.x; x < r.x + r.w; x++) { Wall(x, r.y, wall); Wall(x, r.y + r.h - 1, wall); }
            for (int y = r.y; y < r.y + r.h; y++) { Wall(r.x, y, wall); Wall(r.x + r.w - 1, y, wall); }
            // bramy na drogach
            for (int x = r.x; x < r.x + r.w; x++) foreach (int y in new[] { r.y, r.y + r.h - 1 }) if (IsRoadNear(x, y)) Gate(x, y);
            for (int y = r.y; y < r.y + r.h; y++) foreach (int x in new[] { r.x, r.x + r.w - 1 }) if (IsRoadNear(x, y)) Gate(x, y);
        }
        void Wall(int x, int y, string wall)
        {
            if (!m.In(x, y)) return;
            if (m.G(x, y).water) return;
            foreach (var b in buildings) if (b.r.Contains(x, y)) return;   // mur nie przecina budynków (ich ściany domykają obwód)
            m.SetF(x, y, wall);
        }
        string roadTile;   // kafel drogi w bieżącej osadzie
        bool IsRoadNear(int x, int y) { var g = m.GId(x, y); return g != null && (g.Contains("road") || g == "cobble" || g.StartsWith("bridge") || (roadTile != null && g == roadTile)); }
        void Gate(int x, int y) { m.SetF(x, y, null); }

        void DefaultTownNpcs(LocationDef d, P2 center, int rad)
        {
            foreach (var b in buildings)
            {
                if ((b.type == "jail" || b.type == "barracks") && b.npcSpots.Count > 0) { AddNpc("guard", b.npcSpots[0]); b.npcSpots.RemoveAt(0); continue; }
                string role = null;
                switch (b.type)
                {
                    case "inn": role = "innkeeper"; break;
                    case "temple": role = "priest"; break;
                    case "smith": role = "smith"; break;
                    case "alchemist": role = "alchemist"; break;
                    case "herbalist": role = "herbalist"; break;
                    case "shop": role = "merchant"; break;
                    case "stable": role = "stablemaster"; break;
                    case "guild": role = "trainer"; break;
                }
                if (role == null || HasNamedRole(role) && CountBuildings(b.type) <= 1) continue;
                if (b.npcSpots.Count == 0) continue;
                var p = b.npcSpots[0]; b.npcSpots.RemoveAt(0);
                AddNpc(role, p, null, null, DefaultShop(role), null, b.god);
            }
            int guards = d.type == "village" ? (d.size >= 1 ? 2 : 1) : 3 + d.size;
            if (d.type == "fort") guards += 4;
            for (int i = 0; i < guards; i++) AddNpc("guard", RandomOpen(center, rad), null);
            int villagers = 3 + d.size * 3;
            for (int i = 0; i < villagers; i++) AddNpc(rng.Chance(0.15) ? "refugee" : "villager", RandomOpen(center, rad + 2));
            foreach (var b in buildings) if (b.type == "house" && b.npcSpots.Count > 0 && rng.Chance(0.4)) AddNpc("villager", b.npcSpots[0]);
        }
        int CountBuildings(string type) { int n = 0; foreach (var b in buildings) if (b.type == type) n++; return n; }

        // ================================================================= miasto / stolica
        Level GenerateCity(LocationDef d, long seed, bool legacyArgent)
        {
            bool capital = d.type == "capital";
            int w = capital ? 108 : 94, h = capital ? 84 : 74;
            Init(w, h, seed, d.biome);
            FillGround();
            lv.settlement = true;
            bool isPort = d.port || d.features.Contains("port");
            if (isPort) MakeCoast();
            int mx = 8, my = 7;
            var wallR = new RectI(mx, my, w - mx * 2, h - my * 2 - (isPort ? 8 : 0));
            string wall = biome.hot ? "wall_sandstone" : "wall_stone";
            string floorH = biome.hot ? "sandstone_floor" : "wood_floor";
            string street = "cobble";
            var center = new P2(wallR.cx, wallR.cy);
            // ---- zamek (stolica): na północy, front do głównej ulicy
            RectI castleR = null;
            if (capital || d.features.Contains("castle")) castleR = new RectI(center.x - 9, wallR.y + 4, 18, 13);
            bool InCastle(int x, int y, int pad = 1) => castleR != null && x >= castleR.x - pad && x < castleR.x + castleR.w + pad && y >= castleR.y - pad && y < castleR.y + castleR.h + pad;
            // ---- siatka ulic: arterie przez środek (3 pola), ulice co ~15×12 pól (2 pola), obwodnica pod murami (2 pola)
            int stepX = 15, stepY = 12;
            int ringL = wallR.x + 1, ringR = wallR.x + wallR.w - 3, ringT = wallR.y + 1, ringB = wallR.y + wallR.h - 3;
            var xs = new List<int>(); var ys = new List<int>();
            for (int x = center.x - stepX; x - 1 >= ringL + 2 + 8; x -= stepX) xs.Insert(0, x);
            xs.Add(center.x);
            for (int x = center.x + stepX; x + 2 <= ringR - 9; x += stepX) xs.Add(x);
            for (int y = center.y - stepY; y - 1 >= ringT + 2 + 7; y -= stepY) ys.Insert(0, y);
            ys.Add(center.y);
            for (int y = center.y + stepY; y + 2 <= ringB - 8; y += stepY) ys.Add(y);
            // przedziały zajęte przez ulice (lo..hi włącznie)
            var spanX = new List<(int lo, int hi)> { (ringL, ringL + 1) }; foreach (var x in xs) spanX.Add(x == center.x ? (x - 1, x + 1) : (x, x + 1)); spanX.Add((ringR, ringR + 1));
            var spanY = new List<(int lo, int hi)> { (ringT, ringT + 1) }; foreach (var y in ys) spanY.Add(y == center.y ? (y - 1, y + 1) : (y, y + 1)); spanY.Add((ringB, ringB + 1));
            void Pave(int x0, int y0, int x1, int y1, string tile)
            {
                for (int y = Math.Max(0, y0); y <= Math.Min(m.h - 1, y1); y++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(m.w - 1, x1); x++)
                    {
                        if (InCastle(x, y, 0)) continue;
                        if (m.G(x, y).water) { if (m.G(x, y).deep) continue; m.SetG(x, y, db.tiles.ContainsKey("bridge") ? "bridge" : tile); }
                        else m.SetG(x, y, tile);
                        if (m.HasF(x, y) && !IsBuildingTile(m.FId(x, y))) m.SetF(x, y, null);
                    }
            }
            foreach (var sx in spanX) Pave(sx.lo, ringT, sx.hi, ringB + 1, street);
            foreach (var sy in spanY) Pave(ringL, sy.lo, ringR + 1, sy.hi, street);
            // arterie poza murami: do bram (zachód, wschód, południe; północ – jeśli nie ma zamku)
            Road(new P2(0, center.y), new P2(wallR.x + 1, center.y), street, 3);
            Road(new P2(wallR.x + wallR.w - 2, center.y), new P2(w - 1, center.y), street, 3);
            if (castleR == null) Road(new P2(center.x, 0), new P2(center.x, wallR.y + 1), street, 3);
            if (!isPort) Road(new P2(center.x, wallR.y + wallR.h - 2), new P2(center.x, h - 1), street, 3);
            else Road(new P2(center.x, wallR.y + wallR.h - 2), new P2(center.x, h - 12), street, 3);
            // ---- kwartały między ulicami
            var blocks = new List<RectI>();
            for (int by = 0; by + 1 < spanY.Count; by++)
                for (int bx = 0; bx + 1 < spanX.Count; bx++)
                {
                    int x0 = spanX[bx].hi + 1, x1 = spanX[bx + 1].lo - 1, y0 = spanY[by].hi + 1, y1 = spanY[by + 1].lo - 1;
                    if (x1 - x0 < 2 || y1 - y0 < 2) continue;
                    blocks.Add(new RectI(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
                }
            // ---- rynek: dwa kwartały na północ od skrzyżowania arterii (z odcinkiem arterii między nimi)
            RectI plazaR = null;
            {
                RectI nw = null, ne = null;
                foreach (var b in blocks) if (b.y + b.h == center.y - 1) { if (b.x + b.w == center.x - 1) nw = b; else if (b.x == center.x + 2) ne = b; }
                if (nw != null && ne != null) plazaR = new RectI(nw.x, nw.y, ne.x + ne.w - nw.x, nw.h);
                else plazaR = new RectI(center.x - 8, center.y - 8, 17, 6);
            }
            Pave(plazaR.x, plazaR.y, plazaR.x + plazaR.w - 1, plazaR.y + plazaR.h - 1, street);
            var pc = new P2(center.x, plazaR.y + plazaR.h / 2);
            lv.entries["plaza"] = new P2(center.x, center.y);
            lv.AddObject("special", pc.x, pc.y, "statue", true, false).name = db.Text("statue_" + d.id, "Pomnik dawnego bohatera.");
            lv.AddObject("well", pc.x - 5, pc.y, "well", true, false);
            var nb = lv.AddObject("notice", pc.x + 5, pc.y, "notice_board", true, false); nb.name = "Tablica ogłoszeń";
            lv.AddLabel("Rynek", pc.x, plazaR.y, "plaza", pc.x, pc.y + 1);
            // stragany w dwóch rzędach, między nimi przejście
            for (int x = plazaR.x + 2; x < plazaR.x + plazaR.w - 2; x += 3)
            {
                if (Math.Abs(x - center.x) <= 3) continue;
                if (plazaR.h >= 7) m.SetF(x, plazaR.y + 1, "stall");
                m.SetF(x, plazaR.y + plazaR.h - 2, "stall");
            }
            foreach (var pp in new[] { new P2(plazaR.x, plazaR.y), new P2(plazaR.x + plazaR.w - 1, plazaR.y), new P2(plazaR.x, plazaR.y + plazaR.h - 1), new P2(plazaR.x + plazaR.w - 1, plazaR.y + plazaR.h - 1) }) m.SetF(pp.x, pp.y, "lamp_post");
            for (int k = 0; k < 6; k++) { var p = new P2(plazaR.x + 2 + rng.Next(Math.Max(1, plazaR.w - 4)), plazaR.y + 2 + rng.Next(Math.Max(1, plazaR.h - 4))); if (!m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null && Math.Abs(p.x - center.x) > 2 && P2.Cheb(p, pc) > 2) m.SetF(p.x, p.y, rng.Pick(new[] { "barrel", "crate", "cart", "bench", "bench" })); }
            // ---- zamek
            if (castleR != null)
            {
                // dziedziniec wokół zamku
                for (int y = castleR.y - 2; y <= castleR.y + castleR.h + 1; y++) for (int x = castleR.x - 3; x <= castleR.x + castleR.w + 2; x++) if (wallR.Contains(x, y) && x > wallR.x && x < wallR.x + wallR.w - 1 && y > wallR.y) { m.SetG(x, y, street); m.SetF(x, y, null); }
                var b = new Building { type = "castle", r = castleR };
                BuildRoom(b, wall, "stone_floor", 2);
                buildings.Add(b);
                Furnish(b);
                for (int x = castleR.x + 1; x < castleR.x + castleR.w - 1; x += 4) if (Math.Abs(x - b.door.x) > 1) m.SetF(x, castleR.y + castleR.h, "banner");
                m.SetF(b.door.x - 2, b.door.y + 1, "brazier"); m.SetF(b.door.x + 2, b.door.y + 1, "brazier");
                Pave(center.x - 1, castleR.y + castleR.h, center.x + 1, center.y, street);
                lv.entries["castle"] = new P2(castleR.cx, castleR.y + castleR.h);
            }
            // ---- zabudowa kwartałów: budynki frontem do ulicy, z tyłu podwórka
            var free = new List<RectI>();
            foreach (var b in blocks)
            {
                if (b.Overlaps(plazaR, 0)) continue;
                if (castleR != null && b.Overlaps(castleR, 2)) continue;
                free.Add(b);
            }
            free.Sort((a, b2) => (Math.Abs(a.cx - center.x) + Math.Abs(a.cy - center.y)).CompareTo(Math.Abs(b2.cx - center.x) + Math.Abs(b2.cy - center.y)));
            var usedBottom = new Dictionary<RectI, int>();   // ile pól od lewej zajął dolny rząd
            var depthAt = new Dictionary<RectI, int[]>();    // zajęta głębokość od dołu w każdej kolumnie
            foreach (var b in free) { usedBottom[b] = 0; depthAt[b] = new int[b.w]; }
            Building Lot(RectI blk, string type, int lw, int ld, string bwall, string bfloor)
            {
                int x = blk.x + usedBottom[blk];
                if (x + lw > blk.x + blk.w || ld > blk.h) return null;
                var r = new RectI(x, blk.y + blk.h - ld, lw, ld);
                usedBottom[blk] += lw + (rng.Chance(0.3) ? 1 : 0);
                for (int k = x - blk.x; k < x - blk.x + lw; k++) depthAt[blk][k] = ld;
                var bd = new Building { type = type, r = r };
                BuildRoom(bd, bwall, bfloor, 2);
                buildings.Add(bd);
                return bd;
            }
            // budynki z cech lokacji – w kwartałach najbliżej rynku
            foreach (var f in SettlementFeatures(d))
            {
                if (legacyArgent && f == "alchemist") continue;
                string type = f, god = null;
                if (f.StartsWith("temple")) { type = "temple"; god = f.Contains(":") ? f.Split(':')[1] : (d.god ?? "pansus"); }
                int bw, bh;
                switch (type)
                {
                    case "inn": bw = 12; bh = 8; break;
                    case "temple": bw = 11; bh = 9; break;
                    case "smith": bw = 8; bh = 6; break;
                    case "alchemist": case "herbalist": bw = 8; bh = 6; break;
                    case "market": case "shop": type = "shop"; bw = 8; bh = 6; break;
                    case "stable": bw = 9; bh = 6; break;
                    case "guild": bw = 10; bh = 8; break;
                    case "barracks": bw = 11; bh = 6; break;
                    case "jail": bw = 10; bh = 6; break;
                    case "warehouse": bw = 9; bh = 6; break;
                    default: continue;
                }
                Building nb2 = null;
                foreach (var blk in free)
                {
                    int bw2 = Math.Min(bw, blk.w), bh2 = Math.Min(bh, blk.h);
                    if (bw2 < bw - 2 || bh2 < Math.Min(bh, 6) || blk.x + usedBottom[blk] + bw2 > blk.x + blk.w) continue;
                    nb2 = Lot(blk, type, bw2, bh2, type == "temple" ? "wall_stone" : wall, type == "temple" ? "temple_floor" : floorH);
                    if (nb2 != null) break;
                }
                if (nb2 == null) continue;
                nb2.god = god; Furnish(nb2);
            }
            // domy mieszkalne: dolny rząd każdego kwartału, a w głębokich kwartałach także górny (drzwi na północ)
            foreach (var blk in free)
            {
                for (int guard = 0; guard < 8; guard++)
                {
                    int left = blk.w - usedBottom[blk];
                    if (left < 5) break;
                    int lw = Math.Min(left, rng.Range(5, 8)); if (left - lw < 5 && left <= 10) lw = left;
                    int ld = Math.Min(blk.h, rng.Range(5, 6));
                    if (ld < 5) break;
                    var hb = Lot(blk, rng.Chance(0.12) ? "warehouse" : "house", lw, ld, wall, floorH);
                    if (hb == null) break;
                    Furnish(hb);
                }
                // górny rząd (frontem do ulicy na północy)
                int xx = blk.x;
                while (xx + 5 <= blk.x + blk.w)
                {
                    int lw = Math.Min(blk.x + blk.w - xx, rng.Range(5, 7));
                    if (blk.x + blk.w - (xx + lw) < 5) lw = blk.x + blk.w - xx;
                    if (lw > 9) lw = rng.Range(6, 8);
                    int maxDepth = 0; for (int k = xx - blk.x; k < xx - blk.x + lw; k++) maxDepth = Math.Max(maxDepth, depthAt[blk][k]);
                    int room = blk.h - maxDepth;
                    if (room >= 9 || (room >= 5 && rng.Chance(0.55)))
                    {
                        int ld = Math.Min(room, rng.Range(5, 6));
                        var r = new RectI(xx, blk.y, lw, ld);
                        bool clash = false;
                        for (int y = r.y; y < r.y + r.h && !clash; y++) for (int x = r.x; x < r.x + r.w; x++) if (m.zone[m.I(x, y)] == 2) { clash = true; break; }
                        if (!clash)
                        {
                            var bd = new Building { type = rng.Chance(0.1) ? "warehouse" : "house", r = r };
                            BuildRoom(bd, wall, floorH, 0);
                            buildings.Add(bd);
                            Furnish(bd);
                        }
                    }
                    xx += lw + (rng.Chance(0.3) ? 1 : 0);
                }
                // podwórka: drzewa owocowe, ogródki, drewno, żywopłoty
                for (int y = blk.y; y < blk.y + blk.h; y++)
                    for (int x = blk.x; x < blk.x + blk.w; x++)
                    {
                        if (!FreeOutside(x, y)) continue;
                        double roll = rng.Float();
                        if (roll < 0.06) m.SetF(x, y, biome.hot ? "tree_palm" : "tree_oak");
                        else if (roll < 0.10) m.SetF(x, y, biome.hot ? "barrel" : "garden");
                        else if (roll < 0.12) m.SetF(x, y, "wood_pile");
                        else if (roll < 0.14) m.SetF(x, y, biome.hot ? "crate" : "bush");
                    }
            }
            // latarnie wzdłuż arterii
            for (int x = ringL + 3; x < ringR; x += 7) foreach (int y in new[] { center.y - 2, center.y + 2 }) if (m.In(x, y) && !m.HasF(x, y) && lv.ObjectAt(x, y) == null && Math.Abs(x - center.x) > 2 && m.zone[m.I(x, y)] != 2 && !DoorFront(x, y)) m.SetF(x, y, "lamp_post");
            for (int y = ringT + 3; y < ringB; y += 7) foreach (int x in new[] { center.x - 2, center.x + 2 }) if (m.In(x, y) && !m.HasF(x, y) && lv.ObjectAt(x, y) == null && Math.Abs(y - center.y) > 2 && m.zone[m.I(x, y)] != 2 && !DoorFront(x, y) && !InCastle(x, y, 2)) m.SetF(x, y, "lamp_post");
            // mury
            Palisade(wallR, wall);
            lv.AddLabel("Brama", wallR.x + 1, center.y - 3, "gate", wallR.x, center.y);
            lv.AddLabel("Brama", wallR.x + wallR.w - 2, center.y - 3, "gate", wallR.x + wallR.w - 1, center.y);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (wallR.Contains(x, y) && m.zone[m.I(x, y)] == 0) m.zone[m.I(x, y)] = 1;
            ScatterFeatures(biome.featureDensity * 0.6f, (x, y) => !IsRoadNear(x, y) && (x < wallR.x - 1 || x > wallR.x + wallR.w || y < wallR.y - 1 || y > wallR.y + wallR.h));
            if (isPort) Docks(new P2(center.x, wallR.y + wallR.h - 4));
            FixUnreachableDoors(new P2(center.x + 1, center.y + 3));
            FixBlockedInteriors();
            PlaceNamedNpcs();
            DefaultTownNpcs(d, center, 26);
            for (int i = 0; i < 4; i++) AddNpc("guard", new P2(i < 2 ? wallR.x + 2 : wallR.x + wallR.w - 3, center.y + (i % 2 == 0 ? -1 : 1)));
            if (castleR != null) { AddNpc("guard", new P2(castleR.cx - 2, castleR.y + castleR.h + 1)); AddNpc("guard", new P2(castleR.cx + 2, castleR.y + castleR.h + 1)); }
            Landmarks(d, center);
            DungeonEntrance(d, center, 30);
            lv.entries["gate"] = new P2(1, center.y);
            lv.entries["edge"] = new P2(1, center.y);
            lv.entries["start"] = new P2(center.x + 1, center.y + 3);
            if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = center;
            FinalizeSettlement(lv.entries["start"]);
            return lv;
        }

        bool DoorFront(int x, int y)
        {
            foreach (var bb in buildings) if (bb.doorSide >= 0) { var dd = SideDir[bb.doorSide]; for (int k = 0; k <= 2; k++) if (bb.door.x + dd.x * k == x && bb.door.y + dd.y * k == y) return true; }
            return false;
        }

        // ================================================================= obóz (gobliny, Murahini, bandyci)
        Level GenerateCamp(LocationDef d, long seed)
        {
            Init(60, 46, seed, d.biome);
            FillGround();
            var c = new P2(30, 23);
            ScatterFeatures(biome.featureDensity, (x, y) => P2.Cheb(new P2(x, y), c) > 12);
            var r = new RectI(c.x - 11, c.y - 9, 22, 18);
            for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) { m.SetF(x, y, null); if (rng.Chance(0.4)) m.SetG(x, y, "dirt"); }
            Road(new P2(0, c.y), c, "dirt", 2);
            Palisade(r, "palisade");
            for (int i = 0; i < 7; i++) { var p = RandomOpen(c, 7); m.SetF(p.x, p.y, "tent"); }
            lv.AddObject("campfire", c.x, c.y, "campfire", true, false);
            AddChest(new P2(c.x + 4, c.y - 5), 1, false);
            AddChest(new P2(c.x - 5, c.y + 4), 2, true);
            var mons = d.monsters.Count > 0 ? d.monsters : biome.monsters;
            int n = 6 + d.danger * 2;
            for (int i = 0; i < n; i++) { var p = RandomOpen(c, 8); string mid = rng.Weighted(mons); if (mid != null) lv.spawns.Add(new SpawnPoint { id = spawnCounter++, x = p.x, y = p.y, monster = mid }); }
            PlaceNamedNpcs();
            lv.entries["gate"] = new P2(1, c.y); lv.entries["edge"] = new P2(1, c.y); lv.entries["start"] = new P2(2, c.y);
            // Droga gruntowa i namioty powstają jak wcześniej. Po nich otwieramy stałe dojście przez palisadę.
            for (int x = 0; x < c.x; x++)
                for (int y = c.y - 1; y <= c.y; y++)
                {
                    m.SetG(x, y, "dirt_road");
                    Gate(x, y);
                }
            lv.AddLabel("Brama", r.x + 1, c.y - 3, "gate", r.x, c.y);
            DungeonEntrance(d, c, 14);
            return lv;
        }

        // ================================================================= dzicz
        Level GenerateWild(LocationDef d, long seed, bool ruin)
        {
            int w = 70 + d.size * 10, h = 54 + d.size * 8;
            Init(w, h, seed, d.biome);
            FillGround();
            var c = new P2(w / 2, h / 2);
            string bid = biome.id;
            // ukształtowanie terenu wg biomu
            if (bid.Contains("swamp") || bid.Contains("marsh"))
            {
                long s = rng.Next(10000);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        float n = U.Fbm(s, x * 0.1f, y * 0.1f, 3);
                        if (n < 0.38f) m.SetG(x, y, n < 0.3f ? biome.deepWater ?? "swamp_water" : biome.water ?? "swamp_water");
                    }
            }
            if (bid.Contains("mountain") || bid.Contains("pass") || bid.Contains("volcan") || bid.Contains("ice"))
            {
                long s = rng.Next(10000);
                string wall = biome.wall ?? "mountain_wall";
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        float n = U.Fbm(s, x * 0.07f, y * 0.07f, 3);
                        float edge = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y)) / 10f;
                        if (n > 0.6f - Math.Max(0, 0.4f - edge) * 0.25f) m.SetF(x, y, wall);
                    }
                // przejście przez środek
                Road(new P2(0, c.y), new P2(w - 1, c.y + rng.Range(-8, 8)), biome.road ?? "rock_floor", 3);
            }
            if (bid.Contains("desert"))
            {
                long s = rng.Next(10000);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (U.Fbm(s, x * 0.15f, y * 0.06f, 2) > 0.62f) m.SetF(x, y, "dune");
            }
            if (d.features.Contains("lake")) Lake(c.x + rng.Range(-8, 8), c.y + rng.Range(-6, 6), rng.Range(8, 13), rng.Range(6, 9), biome.water ?? "water_shallow", biome.deepWater ?? "water_deep");
            if (d.features.Contains("river"))
            {
                int x = rng.Range(w / 3, 2 * w / 3);
                for (int y = 0; y < h; y++)
                {
                    x += rng.Range(-1, 1); x = U.Clamp(x, 3, w - 4);
                    for (int k = -1; k <= 2; k++) { m.SetG(x + k, y, k == 0 || k == 1 ? "water_deep" : "water_shallow"); m.SetF(x + k, y, null); }
                }
                Road(new P2(0, c.y), new P2(w - 1, c.y), biome.road ?? "dirt_road", 1);
            }
            ScatterFeatures(biome.featureDensity, (x, y) => true);
            if (d.type == "pass" || d.features.Contains("road")) Road(new P2(0, c.y), new P2(w - 1, c.y), biome.road ?? "dirt_road", 2);
            if (ruin) Ruins(c, d);
            Landmarks(d, c);
            // polana startowa
            Clear(new P2(3, c.y), 3);
            lv.entries["gate"] = new P2(2, c.y); lv.entries["edge"] = new P2(2, c.y); lv.entries["start"] = new P2(3, c.y);
            PlaceNamedNpcs();
            int groups = 4 + d.size * 2 + d.danger * 2;
            WildSpawns(groups, (x, y) => P2.Cheb(new P2(x, y), new P2(3, c.y)) > 12);
            Plants(1f, (x, y) => true);
            DungeonEntrance(d, c, 20);
            // świadkowie herezji tylko w osadach
            return lv;
        }

        void Clear(P2 p, int r)
        {
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                {
                    int px = p.x + x, py = p.y + y;
                    if (!m.In(px, py)) continue;
                    if (m.HasF(px, py) && !IsBuildingTile(m.FId(px, py))) m.SetF(px, py, null);
                    if (m.G(px, py).deep || !m.G(px, py).walk) m.SetG(px, py, biome.ground.Count > 0 ? new List<string>(biome.ground.Keys)[0] : "grass");
                }
        }

        void Ruins(P2 c, LocationDef d)
        {
            string wall = biome.hot ? "ruin_wall_sand" : "ruin_wall";
            if (!db.tiles.ContainsKey(wall)) wall = "ruin_wall";
            for (int i = 0; i < 6; i++)
            {
                int rw = rng.Range(6, 12), rh = rng.Range(5, 9);
                int x = c.x + rng.Range(-18, 12), y = c.y + rng.Range(-14, 8);
                for (int yy = y; yy < y + rh; yy++) for (int xx = x; xx < x + rw; xx++)
                    {
                        if (!m.In(xx, yy)) continue;
                        bool edge = xx == x || yy == y || xx == x + rw - 1 || yy == y + rh - 1;
                        m.SetG(xx, yy, biome.hot ? "sandstone_floor" : "stone_floor");
                        m.SetF(xx, yy, edge && rng.Chance(0.65) ? wall : (rng.Chance(0.05) ? "rubble" : null));
                    }
                if (rng.Chance(0.5)) { var p = RandomOpen(new P2(x + rw / 2, y + rh / 2), 2); AddChest(p, d.danger >= 3 ? 2 : 1, rng.Chance(0.4)); }
            }
            for (int i = 0; i < 10; i++) { var p = RandomOpen(c, 18); m.SetF(p.x, p.y, rng.Chance(0.5) ? "ruin_pillar" : "rubble"); }
        }

        /// <summary>Szczególne miejsca z cech lokacji (menhiry, ołtarze, groby, kości smoków...).</summary>
        void Landmarks(LocationDef d, P2 c)
        {
            foreach (var f in d.features)
            {
                if (f == "menhirs")
                {
                    var mc = RandomSpot(c, 10, 5); Clear(mc, 5);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i / 8.0 * Math.PI * 2;
                        int x = mc.x + (int)Math.Round(Math.Cos(a) * 4), y = mc.y + (int)Math.Round(Math.Sin(a) * 4);
                        m.SetF(x, y, "menhir");
                    }
                    var alt = lv.AddObject("altar", mc.x, mc.y, "altar_pansus", true, false); alt.data = "pansus"; alt.name = "Kamienny krąg druidów"; lv.AddLabel(alt.name, mc.x, mc.y - 5, "landmark");
                }
                else if (f.StartsWith("shrine:"))
                {
                    string god = f.Substring(7);
                    var p = RandomSpot(c, 12, 2); Clear(p, 2);
                    var a = lv.AddObject("altar", p.x, p.y, "altar_" + god, true, false); a.data = god; a.name = "Kapliczka " + db.GodGen(god); lv.AddLabel(a.name, p.x, p.y - 1, "landmark");
                    if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = new P2(p.x, p.y + 1);
                }
                else if (f == "kainer_altar")
                {
                    var p = RandomSpot(c, 14, 2); Clear(p, 2);
                    var a = lv.AddObject("altar", p.x, p.y, "altar_kainer", true, false); a.data = "kainer"; a.name = "Ołtarz Kainera"; lv.AddLabel(a.name, p.x, p.y - 1, "landmark");
                    for (int i = 0; i < 5; i++) { var q = RandomOpen(p, 3); m.SetF(q.x, q.y, "bones"); }
                }
                else if (f == "graves" || f == "cemetery")
                {
                    var p = RandomSpot(c, 12, 5); p = new P2(p.x - 4, p.y - 2);   // środek cmentarza z dala od budynków
                    for (int y = 0; y < 3; y++) for (int x = 0; x < 5; x++) { int gx = p.x + x * 2, gy = p.y + y * 2; if (m.In(gx, gy) && m.TileWalkable(gx, gy)) m.SetF(gx, gy, "gravestone"); }
                    lv.AddLabel("Cmentarz", p.x + 4, p.y - 1, "landmark");
                }
                else if (f == "bones" || f == "battlefield" || f == "dragon_bones")
                {
                    for (int i = 0; i < (f == "dragon_bones" ? 40 : 18); i++) { var p = RandomOpen(c, 25); m.SetF(p.x, p.y, f == "dragon_bones" && rng.Chance(0.4) ? "dragon_skull" : "bones"); }
                }
                else if (f == "willow_stump")
                {
                    var p = RandomSpot(c, 6, 1); m.SetF(p.x, p.y, "golden_stump");
                }
                else if (f == "camp")
                {
                    var p = RandomSpot(c, 10, 3); Clear(p, 3);
                    lv.AddObject("campfire", p.x, p.y, "campfire", true, false);
                    m.SetF(p.x + 2, p.y, "tent");
                }
                else if (f == "mine_ore")
                {
                    for (int i = 0; i < 6; i++) { var p = RandomSpot(c, 20, 1); var o = lv.AddObject("mine", p.x, p.y, "ore_vein", true, false); o.data2 = "iron_ore:0.9:2,coal:0.5:2"; }
                }
                else if (f.StartsWith("book:"))
                {
                    var p = RandomSpot(c, 10, 1);
                    var o = lv.AddObject("book", p.x, p.y, "lectern", true, false); o.data = f.Substring(5); o.name = "Stary pulpit z księgą";
                }
                else if (f.StartsWith("special:"))
                {
                    // special:sprite:script – obiekt fabularny
                    var parts = f.Split(new[] { ':' }, 3);
                    var p = lv.entries.ContainsKey("plaza") ? RandomSpot(lv.entries["plaza"], 8, 1) : RandomSpot(c, 8, 1);
                    var o = lv.AddObject("special", p.x, p.y, parts.Length > 1 ? parts[1] : "statue", true, false);
                    o.script = parts.Length > 2 ? parts[2] : null;
                    o.name = db.Text("special_" + d.id, "");
                }
            }
        }

        /// <summary>Wejście do podziemi stoi na otwartym terenie: co najmniej 2 wolne pola od każdego budynku
        /// (dach z okapem zasłaniał wejście przy północnej ścianie domu, a bywało ono na progu drzwi),
        /// bez murów, palisad, obiektów i głębokiej wody tuż obok.</summary>
        public const int EntranceRoofGap = 3;
        bool OpenEntranceSpot(int x, int y)
        {
            foreach (var r in lv.roofs) if (r.Dist(x, y) < EntranceRoofGap) return false;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int px = x + dx, py = y + dy;
                    if (!m.In(px, py)) return false;
                    if (lv.ObjectAt(px, py) != null) return false;
                    if (m.HasF(px, py) && IsBuildingTile(m.FId(px, py))) return false;
                    var g = m.G(px, py);
                    if (g.deep || g.water) return false;
                }
            foreach (var n in lv.pendingNpcs) if (Math.Abs(n.x - x) <= 1 && Math.Abs(n.y - y) <= 1) return false;
            return true;
        }

        /// <summary>Pola, do których da się dojść z punktu (drzwi przechodnie – także zamknięte na klucz, bo jest wytrych).</summary>
        internal static bool[] ReachableFrom(Level lv, P2 from, bool respectCorners = false)
        {
            var m = lv.map;
            var seen = new bool[m.w * m.h];
            if (!m.In(from)) return seen;
            var q = new Queue<P2>(); q.Enqueue(from); seen[m.I(from.x, from.y)] = true;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                foreach (var dd in P2.Dirs8)
                {
                    var n = p + dd;
                    if (!m.In(n) || seen[m.I(n.x, n.y)]) continue;
                    if (respectCorners && lv.BlocksDiagonalStep(p.x, p.y, n.x, n.y)) continue;
                    var o = lv.ObjectAt(n.x, n.y);
                    if (lv.Blocked(n.x, n.y) && !(o != null && o.kind == "door")) continue;
                    seen[m.I(n.x, n.y)] = true; q.Enqueue(n);
                }
            }
            return seen;
        }

        void DungeonEntrance(LocationDef d, P2 c, int dist)
        {
            var structure = d.dungeon ?? d.tower;
            if (structure == null || structure.entrance == "story") return;   // wejściem może być np. kratka kanału
            bool tower = d.dungeon == null;
            // wejście musi być osiągalne od wejścia na mapę (w gęstej puszczy i w twierdzy bywało odcięte)
            var reach = ReachableFrom(lv, lv.entries.TryGetValue("start", out var from) ? from : c);
            // najpierw miejsce na otwartym terenie, potem byle osiągalne, a w ostateczności – jak dawniej
            for (int t = 0; t < 1200; t++)
            {
                bool open = t < 600, mustReach = t < 900;
                int x = rng.Range(6, m.w - 7), y = rng.Range(6, m.h - 7);
                if (P2.Cheb(new P2(x, y), c) < Math.Min(dist, Math.Min(m.w, m.h) / 3)) continue;
                if (!m.TileWalkable(x, y) || m.zone[m.I(x, y)] == 2) continue;
                if (mustReach && !reach[m.I(x, y)]) continue;
                if (open && !OpenEntranceSpot(x, y)) continue;
                Clear(new P2(x, y), 1);
                if (tower) PlaceTowerStairs(structure, x, y);
                else PlaceDungeonStairs(structure, x, y);
                return;
            }
        }

        void PlaceDungeonStairs(DungeonDef dungeon, int x, int y)
        {
            string sprite = dungeon.theme == "crypt" ? "crypt_entrance" : dungeon.theme == "ruins" || dungeon.theme == "lanar" ? "ruin_entrance" : "cave_entrance";
            lv.AddObject("stairs_down", x, y, sprite).name = dungeon.name;
            lv.entries["stairs_down"] = new P2(x, y + 1);
            lv.AddLabel(dungeon.name, x, y - 1, "dungeon", x, y + 1);
        }

        // ================================================================= potwory i rośliny
        void WildSpawns(int groups, Func<int, int, bool> allow)
        {
            var mons = new Dictionary<string, float>(biome.monsters);
            if (ld != null && ld.monsters.Count > 0) { mons = new Dictionary<string, float>(ld.monsters); }
            if (mons.Count == 0) return;
            for (int g = 0; g < groups; g++)
            {
                string mid = rng.Weighted(mons);
                var md = db.Monster(mid);
                if (md == null) continue;
                P2 p = P2Random(allow);
                if (p.x < 0) continue;
                int n = md.tags.Contains("pack") ? rng.Range(2, 4) : md.tags.Contains("boss") || md.tags.Contains("solitary") ? 1 : rng.Range(1, 2);
                for (int i = 0; i < n; i++)
                {
                    var q = new P2(p.x + rng.Range(-2, 2), p.y + rng.Range(-2, 2));
                    if (!m.In(q.x, q.y) || !m.TileWalkable(q.x, q.y)) q = p;
                    lv.spawns.Add(new SpawnPoint { id = spawnCounter++, x = q.x, y = q.y, monster = mid });
                }
            }
            foreach (var kv in biome.nightMonsters)
            {
                int n = rng.Range(1, 3);
                for (int i = 0; i < n; i++)
                {
                    var p = P2Random(allow);
                    if (p.x < 0) continue;
                    if (kv.Key == "topielica")
                    {
                        // topielice wyłaniają się z wody
                        for (int t = 0; t < 100; t++) { var q = new P2(rng.Next(m.w), rng.Next(m.h)); if (m.G(q.x, q.y).water && !m.G(q.x, q.y).deep) { p = q; break; } }
                    }
                    if (rng.Float() < kv.Value) lv.spawns.Add(new SpawnPoint { id = spawnCounter++, x = p.x, y = p.y, monster = kv.Key, night = true });
                }
            }
        }

        P2 P2Random(Func<int, int, bool> allow)
        {
            for (int t = 0; t < 300; t++)
            {
                int x = rng.Range(2, m.w - 3), y = rng.Range(2, m.h - 3);
                if (!m.TileWalkable(x, y) || m.zone[m.I(x, y)] != 0 || !allow(x, y)) continue;
                if (lv.ObjectAt(x, y) != null) continue;
                return new P2(x, y);
            }
            return new P2(-1, -1);
        }

        void Plants(float mult, Func<int, int, bool> allow, bool underground = false)
        {
            var cands = new Dictionary<string, float>();
            foreach (var p in db.plants.Values)
            {
                if (p.underground != underground) continue;
                bool ok = p.biomes.Contains(biome.id) || (ld != null && (p.locations.Contains(ld.id) || ld.plants.Contains(p.id)));
                if (p.locations.Count > 0 && (ld == null || !p.locations.Contains(ld.id))) ok = ld != null && ld.plants.Contains(p.id);
                if (!ok) continue;
                cands[p.id] = p.rarity;
            }
            if (cands.Count == 0) return;
            int n = (int)(m.w * m.h * biome.plantDensity * mult);
            for (int i = 0; i < n; i++)
            {
                var pos = P2Random(allow);
                if (pos.x < 0) continue;
                if (m.HasF(pos.x, pos.y) || m.G(pos.x, pos.y).water) continue;
                string pid = rng.Weighted(cands);
                var o = lv.AddObject("plant", pos.x, pos.y, db.plants[pid].sprite, false, false);
                o.data = pid;
            }
        }

        // ================================================================= lochy
        void BuildDeathGateChamber()
        {
            var gate = lv.objects.Find(o => o.script == "dialogue:dlg_gates");
            if (gate == null) return;
            int cx = U.Clamp(gate.x, 9, m.w - 10);
            int cy = U.Clamp(gate.y, 11, m.h - 8);
            // Poszerz ostatnią salę wokół starego znaku. Nie zmieniaj ID skarbca, Morvatha ani interakcji finału.
            for (int y = cy - 8; y <= cy + 5; y++)
                for (int x = cx - 7; x <= cx + 7; x++)
                {
                    int dx = Math.Abs(x - cx), dy = Math.Abs(y - cy + 1);
                    if (dx + dy > 12) continue;
                    m.SetF(x, y, null);
                    m.SetG(x, y, dx <= 2 || y == cy + 2 ? "basalt_floor" : "crypt_floor");
                }

            P2 left = new P2(cx - 2, cy - 3);
            P2 right = new P2(cx + 2, cy - 3);
            gate.x = cx;
            gate.y = cy - 3;
            gate.sprite = "death_gate";
            gate.name = "Wrota Śmierci";
            foreach (var p in new[] { left, right })
            {
                var previous = lv.objects.Find(o => o != gate && o.Pos() == p);
                if (previous != null)
                {
                    // Przedmiot lub pułapka z dawnego układu zachowuje identyfikator.
                    for (int y = cy - 2; y <= cy + 4; y++)
                        if (lv.ObjectAt(p.x, y) == null && m.TileWalkable(p.x, y))
                        { previous.y = y; break; }
                }
                lv.AddObject("decoration", p.x, p.y, p == left ? "death_gate_left" : "death_gate_right", true).name = "Monolit Wrót Śmierci";
            }
            var overlappingGate = lv.objects.Find(o => o != gate && o.Pos() == gate.Pos());
            if (overlappingGate != null)
                for (int x = cx + 1; x <= cx + 4; x++)
                    if (lv.ObjectAt(x, cy - 2) == null) { overlappingGate.x = x; overlappingGate.y = cy - 2; break; }
            foreach (var p in new[] { new P2(cx - 5, cy - 6), new P2(cx + 5, cy - 6), new P2(cx - 5, cy - 1), new P2(cx + 5, cy - 1), new P2(cx - 4, cy + 4), new P2(cx + 4, cy + 4) })
                if (lv.ObjectAt(p.x, p.y) == null) m.SetF(p.x, p.y, "brazier");
            lv.AddLabel(gate.name, gate.x, gate.y, "landmark", gate.x, gate.y + 1);
        }

        Level GenerateDungeon(LocationDef d, int depth, long seed, out List<RectI> rooms)
        {
            var dg = d.dungeon;
            string theme = dg.theme ?? "cave";
            // posągi lanarskie tylko w ruinach Lanarów; w zwykłych piwnicach, kanałach i lochach – zwietrzałe posągi
            string ruinStatue = !string.IsNullOrEmpty(dg.statue) ? dg.statue : theme == "lanar" ? "lanar_statue" : "weathered_statue";
            int w = 64, h = 48;
            string biomeId = "dungeon_" + theme;
            Init(w, h, seed, db.biomes.ContainsKey(biomeId) ? biomeId : "dungeon_cave");
            lv.dark = true;
            string floor = theme == "crypt" ? "crypt_floor" : theme == "ruins" || theme == "lanar" ? "sandstone_floor" : theme == "ice" ? "ice_floor" : theme == "mine" ? "cave_floor" : theme == "volcano" ? "basalt_floor" : "cave_floor";
            string wall = theme == "crypt" ? "crypt_wall" : theme == "ruins" || theme == "lanar" ? "wall_sandstone" : theme == "ice" ? "wall_ice" : theme == "volcano" ? "basalt_wall" : "rock_wall";
            if (!db.tiles.ContainsKey(floor)) floor = "cave_floor";
            if (!db.tiles.ContainsKey(wall)) wall = "rock_wall";
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { m.SetG(x, y, floor); m.SetF(x, y, wall); m.variant[m.I(x, y)] = (byte)rng.Next(4); }
            if (theme == "crypt" || theme == "ruins" || theme == "lanar") rooms = RoomsAndCorridors(wall, floor);
            else rooms = Caves(wall);
            if (rooms.Count < 2) rooms = RoomsAndCorridors(wall, floor);
            // start i schody
            var first = rooms[0];
            var start = new P2(first.cx, first.cy);
            var up = lv.AddObject("stairs_up", start.x, start.y, depth == 1 ? "stairs_out" : "stairs_up", false, false);
            lv.entries["stairs_up"] = new P2(start.x + 1, start.y);
            lv.entries["start"] = lv.entries["stairs_up"];
            RectI far = first; int bd = -1;
            foreach (var r in rooms) { int dd = P2.Cheb(new P2(r.cx, r.cy), start); if (dd > bd) { bd = dd; far = r; } }
            bool formerJondurEnd = d.id == "jondur" && depth == JondurCookDepth;
            bool last = depth >= dg.levels || formerJondurEnd;
            if (!last)
            {
                lv.AddObject("stairs_down", far.cx, far.cy, "stairs_down", false, false);
                lv.entries["stairs_down"] = new P2(far.cx - 1, far.cy);
            }
            else
            {
                // skarbiec i strażnik
                AddChest(new P2(far.cx, Math.Max(far.y + 1, far.cy - 1)), 2, false);
                var ch = lv.ObjectAt(far.cx, Math.Max(far.y + 1, far.cy - 1));
                if (ch != null)
                {
                    ch.data = "treasure";   // skarbiec – nie odnawia się
                    foreach (var t in dg.treasure)
                    {
                        if (!rng.Chance(t.chance)) continue;
                        // Gwarantowany fragment zastępuje ewentualny fragment z ogólnego losowania skrzyni.
                        if (t.item == "lanar_fragment" && t.chance >= 1) ch.items.RemoveAll(i => i.id == t.item);
                        ch.items.Add(new ItemStack(t.item, rng.Range(t.min, Math.Max(t.min, t.max))));
                    }
                }
                if (!formerJondurEnd && !string.IsNullOrEmpty(dg.boss)) lv.spawns.Add(new SpawnPoint { id = 9000 + depth, x = far.cx, y = far.cy + 1, monster = dg.boss });
                if (!string.IsNullOrEmpty(dg.bossScript)) { var o = lv.AddObject("special", far.cx + 1, far.cy, "lanar_sigil", false, false); o.script = dg.bossScript; o.name = db.Text("sigil_" + d.id, "Dziwny znak na posadzce."); }
            }
            // dekoracje wg motywu
            foreach (var r in rooms)
            {
                if (r == first) continue;
                int deco = rng.Range(1, 4);
                for (int i = 0; i < deco; i++)
                {
                    int x = r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), y = r.y + 1 + rng.Next(Math.Max(1, r.h - 2));
                    if (!m.In(x, y) || m.HasF(x, y) || lv.ObjectAt(x, y) != null) continue;
                    string f = theme == "crypt" ? rng.Pick(new[] { "coffin", "bones", "pillar", "candles" }) : theme == "mine" ? rng.Pick(new[] { "crate", "rubble", "mine_cart", "support_beam" }) : theme == "lanar" || theme == "ruins" ? rng.Pick(new[] { "ruin_pillar", "rubble", ruinStatue, "bones" }) : theme == "ice" ? rng.Pick(new[] { "ice_spike", "rubble", "bones" }) : theme == "volcano" ? rng.Pick(new[] { "rubble", "bones", "obsidian" }) : rng.Pick(new[] { "stalagmite", "rubble", "bones", "mushroom_giant", "web" });
                    if (db.tiles.ContainsKey(f)) m.SetF(x, y, f);
                }
                if (rng.Chance(0.18)) { var p = new P2(r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), r.y + 1 + rng.Next(Math.Max(1, r.h - 2))); if (!m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null) AddChest(p, Math.Min(2, dg.danger / 2), rng.Chance(0.4)); }
                if (theme == "mine" && rng.Chance(0.35))
                {
                    var p = WallNear(r);
                    if (p.x >= 0) PlaceOreVein(p, "iron_ore:0.8:2,silver_ore:0.25:1,coal:0.5:2");
                }
                if (theme == "lava" || theme == "volcano") { if (rng.Chance(0.3)) Pool(r, "lava"); }
                if (theme == "cave" && rng.Chance(0.15)) Pool(r, "water_shallow");
                if (theme == "crypt" && rng.Chance(0.1)) { var p = new P2(r.cx, r.cy); if (!m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null) { var a = lv.AddObject("altar", p.x, p.y, "altar_kainer", true, false); a.data = "kainer"; a.name = "Ołtarz Kainera"; } }
            }
            // potwory
            var mons = dg.monsters.Count > 0 ? dg.monsters : biome.monsters;
            int count = 6 + dg.danger * 2 + depth * 2;
            for (int i = 0; i < count; i++)
            {
                var r = rooms[1 + rng.Next(rooms.Count - 1)];
                int x = r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), y = r.y + 1 + rng.Next(Math.Max(1, r.h - 2));
                if (!m.TileWalkable(x, y) || P2.Cheb(new P2(x, y), start) < 8) continue;
                string mid = rng.Weighted(mons);
                if (mid != null) lv.spawns.Add(new SpawnPoint { id = spawnCounter++, x = x, y = y, monster = mid });
            }
            Plants(0.4f, (x, y) => P2.Cheb(new P2(x, y), start) > 3, true);   // w lochach rośliny są rzadkie (wcześniej ~55 na poziom)
            // pułapki w kryptach
            if (theme == "crypt" || theme == "lanar") for (int i = 0; i < 4; i++) { var r = rooms[rng.Next(rooms.Count)]; var p = new P2(r.cx + rng.Range(-1, 1), r.cy + rng.Range(-1, 1)); if (m.TileWalkable(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null && P2.Cheb(p, start) > 4) lv.AddObject("trap", p.x, p.y, "trap_hidden", false, false); }
            return lv;
        }

        void FloodHarborRooms(List<RectI> rooms)
        {
            // Środek sali i wejście do lochu pozostają suche.
            for (int i = 1; i < rooms.Count; i++)
            {
                var room = rooms[i];
                for (int y = room.cy + 1; y < Math.Min(room.cy + 3, room.y + room.h); y++)
                    for (int x = room.x + 1; x < room.x + room.w - 1; x++)
                        FloodTile(x, y);
            }
        }

        void BuildCisternReservoir(List<RectI> rooms)
        {
            // Misa w murze kanału zajmuje pola dawnej litej ściany, więc pozostawia suche przejścia i pozycje z zapisów.
            const int width = 5, height = 2;
            foreach (var room in rooms)
                for (int left = room.x + 1; left + width < room.x + room.w; left++)
                {
                    int bottom = room.y - 1;
                    bool fits = true;
                    for (int x = left; x < left + width && fits; x++)
                    {
                        if (lv.Blocked(x, room.y)) fits = false;
                        for (int y = bottom - height + 1; y <= bottom; y++)
                            if (m.FId(x, y) != "wall_sandstone") fits = false;
                    }
                    if (!fits) continue;
                    for (int x = left; x < left + width; x++)
                        for (int y = bottom - height + 1; y <= bottom; y++)
                        {
                            m.SetF(x, y, null);
                            m.SetG(x, y, "water_deep");
                        }
                    foreach (int x in new[] { left, left + width - 1 })
                        if (!m.HasF(x, room.y) && lv.ObjectAt(x, room.y) == null)
                            m.SetF(x, room.y, "candles");
                    lv.AddLabel("Podziemny zbiornik", left + width / 2, bottom, "cistern", left + width / 2, room.y);
                    return;
                }
        }

        void PlaceKazallachVeins()
        {
            var reachable = ReachableFrom(lv, lv.entries["start"]);
            var walls = new List<P2>();
            for (int y = 1; y < m.h - 1; y++)
                for (int x = 1; x < m.w - 1; x++)
                {
                    if (m.FId(x, y) != "basalt_wall" || lv.ObjectAt(x, y) != null) continue;
                    var p = new P2(x, y);
                    foreach (var dir in SideDir)
                    {
                        var approach = p + dir;
                        if (!reachable[m.I(approach.x, approach.y)] || lv.Blocked(approach.x, approach.y)) continue;
                        walls.Add(p);
                        break;
                    }
                }

            for (int i = 0; i < 3 && walls.Count > 0; i++)
            {
                int index = rng.Next(walls.Count);
                PlaceOreVein(walls[index], "red_ore:0.8:2,iron_ore:0.6:2");
                walls.RemoveAt(index);
            }
        }

        void PlaceOreVein(P2 p, string loot)
        {
            m.SetF(p.x, p.y, null);
            var vein = lv.AddObject("mine", p.x, p.y, "ore_vein", true, false);
            vein.data2 = loot;
        }

        P2 WallNear(RectI r)
        {
            for (int t = 0; t < 30; t++)
            {
                int x = r.x - 1 + rng.Next(r.w + 2), y = r.y - 1 + rng.Next(r.h + 2);
                if (!m.In(x, y)) continue;
                if (m.HasF(x, y) && !m.F(x, y).walk)
                    foreach (var d in SideDir) if (m.In(x + d.x, y + d.y) && m.TileWalkable(x + d.x, y + d.y)) return new P2(x, y);
            }
            return new P2(-1, -1);
        }

        void Pool(RectI r, string tile)
        {
            int cx = r.cx, cy = r.cy;
            for (int y = -1; y <= 1; y++) for (int x = -2; x <= 2; x++) if (m.In(cx + x, cy + y) && !m.HasF(cx + x, cy + y) && lv.ObjectAt(cx + x, cy + y) == null && rng.Chance(0.75)) m.SetG(cx + x, cy + y, tile);
        }

        List<RectI> RoomsAndCorridors(string wall, string floor)
        {
            var rooms = new List<RectI>();
            for (int t = 0; t < 200 && rooms.Count < 12; t++)
            {
                int rw = rng.Range(5, 11), rh = rng.Range(4, 8);
                int x = rng.Range(2, m.w - rw - 2), y = rng.Range(2, m.h - rh - 2);
                var r = new RectI(x, y, rw, rh);
                bool bad = false; foreach (var o in rooms) if (r.Overlaps(o, 2)) { bad = true; break; }
                if (bad) continue;
                rooms.Add(r);
                for (int yy = y; yy < y + rh; yy++) for (int xx = x; xx < x + rw; xx++) { m.SetF(xx, yy, null); m.SetG(xx, yy, floor); }
            }
            rooms.Sort((a, b) => a.cx.CompareTo(b.cx));
            for (int i = 1; i < rooms.Count; i++) Corridor(new P2(rooms[i - 1].cx, rooms[i - 1].cy), new P2(rooms[i].cx, rooms[i].cy), floor);
            if (rooms.Count > 3) Corridor(new P2(rooms[0].cx, rooms[0].cy), new P2(rooms[rooms.Count / 2].cx, rooms[rooms.Count / 2].cy), floor);
            return rooms;
        }

        void Corridor(P2 a, P2 b, string floor)
        {
            int x = a.x, y = a.y;
            bool hFirst = rng.Chance(0.5);
            while (x != b.x || y != b.y)
            {
                m.SetF(x, y, null); m.SetG(x, y, floor);
                if (hFirst) { if (x != b.x) x += Math.Sign(b.x - x); else y += Math.Sign(b.y - y); }
                else { if (y != b.y) y += Math.Sign(b.y - y); else x += Math.Sign(b.x - x); }
            }
            m.SetF(x, y, null);
        }

        List<RectI> Caves(string wall)
        {
            var open = new bool[m.w * m.h];
            for (int y = 1; y < m.h - 1; y++) for (int x = 1; x < m.w - 1; x++) open[m.I(x, y)] = rng.Chance(0.55);
            for (int it = 0; it < 5; it++)
            {
                var nx = new bool[open.Length];
                for (int y = 1; y < m.h - 1; y++) for (int x = 1; x < m.w - 1; x++)
                    {
                        int walls = 0;
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (!open[m.I(x + dx, y + dy)]) walls++;
                        nx[m.I(x, y)] = walls < 5;
                    }
                open = nx;
            }
            for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (open[m.I(x, y)]) m.SetF(x, y, null);
            // podział na "pokoje" – próbki obszarów i połączenie największego komponentu
            var comp = new int[open.Length];
            int cid = 0; var sizes = new List<int>(); var reps = new List<P2>();
            for (int i = 0; i < open.Length; i++)
            {
                if (!open[i] || comp[i] != 0) continue;
                cid++; int sz = 0;
                var q = new Queue<int>(); q.Enqueue(i); comp[i] = cid;
                while (q.Count > 0)
                {
                    int c = q.Dequeue(); sz++;
                    int cx = c % m.w, cy = c / m.w;
                    foreach (var d in SideDir)
                    {
                        int nx2 = cx + d.x, ny2 = cy + d.y;
                        if (!m.In(nx2, ny2)) continue;
                        int ni = m.I(nx2, ny2);
                        if (open[ni] && comp[ni] == 0) { comp[ni] = cid; q.Enqueue(ni); }
                    }
                }
                sizes.Add(sz); reps.Add(new P2(i % m.w, i / m.w));
            }
            if (cid == 0) return new List<RectI>();
            int main = 0; for (int i = 1; i < sizes.Count; i++) if (sizes[i] > sizes[main]) main = i;
            for (int i = 0; i < sizes.Count; i++) if (i != main && sizes[i] > 12) Corridor(reps[i], reps[main], m.GId(reps[main].x, reps[main].y));
                else if (i != main) { /* małe jamy zostawiamy jako zamknięte */ }
            // zamknij odcięte małe obszary
            for (int i = 0; i < open.Length; i++) if (open[i] && comp[i] != main + 1 && sizes[comp[i] - 1] <= 12) m.feature[i] = db.Tile(wall);
            // "pokoje" jako losowe prostokąty wokół otwartych pól
            var rooms = new List<RectI>();
            for (int t = 0; t < 400 && rooms.Count < 12; t++)
            {
                int x = rng.Range(3, m.w - 4), y = rng.Range(3, m.h - 4);
                if (!m.TileWalkable(x, y)) continue;
                var r = new RectI(x - 2, y - 2, 5, 5);
                bool bad = false; foreach (var o in rooms) if (r.Overlaps(o, 3)) { bad = true; break; }
                if (bad) continue;
                rooms.Add(r);
            }
            // upewnij się, że pokoje łączą się
            for (int i = 1; i < rooms.Count; i++) if (PathFinderQuick(new P2(rooms[0].cx, rooms[0].cy), new P2(rooms[i].cx, rooms[i].cy)) == false) Corridor(new P2(rooms[0].cx, rooms[0].cy), new P2(rooms[i].cx, rooms[i].cy), m.GId(rooms[0].cx, rooms[0].cy));
            return rooms;
        }

        bool PathFinderQuick(P2 a, P2 b)
        {
            var seen = new bool[m.w * m.h];
            var q = new Queue<P2>(); q.Enqueue(a); seen[m.I(a.x, a.y)] = true;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == b) return true;
                foreach (var d in P2.Dirs8)
                {
                    var n = c + d;
                    if (!m.In(n) || seen[m.I(n.x, n.y)] || !m.TileWalkable(n.x, n.y)) continue;
                    seen[m.I(n.x, n.y)] = true; q.Enqueue(n);
                }
            }
            return false;
        }

        // ================================================================= walka w drodze
        public Level GenerateEncounter(string biomeId, long seed, bool isWinter, LocationDef climateLocation = null)
        {
            ld = null; winter = isWinter;
            Init(44, 32, seed, biomeId, climateLocation);
            FillGround();
            if (biome.id.Contains("mountain")) { for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (U.Fbm(seed, x * 0.12f, y * 0.12f, 2) > 0.66f) m.SetF(x, y, biome.wall ?? "mountain_wall"); }
            ScatterFeatures(biome.featureDensity * 0.7f, (x, y) => true);
            string road = biome.road ?? "dirt_road";
            var exit = new P2(m.w - 1, m.h / 2);
            Road(new P2(0, exit.y), exit, road, 2);
            Clear(new P2(3, exit.y), 2);
            Clear(new P2(m.w / 2 + 6, exit.y), 4);
            for (int x = exit.x - 3; x <= exit.x; x++)
                for (int dy = -Level.RoadExitHalfWidth; dy <= Level.RoadExitHalfWidth; dy++)
                {
                    m.SetG(x, exit.y + dy, road);
                    m.SetF(x, exit.y + dy, null);
                }
            lv.entries["start"] = new P2(3, exit.y);
            lv.entries["road_exit"] = exit;
            lv.AddLabel("Wyjście na szlak", exit.x - 4, exit.y, "gate", exit.x, exit.y);
            lv.entries["enemies"] = new P2(m.w / 2 + 6, m.h / 2);
            lv.isEncounter = true;
            lv.name = "Na szlaku";
            ClearCrossingVegetation();
            return lv;
        }

        /// <summary>Walka na morzu: pokład statku (deski) otoczony głęboką wodą. Na rufie luk pod pokład (wyjście z walki – statek próbuje odpłynąć),
        /// dwa maszty, beczki i skrzynie przy burtach. Wejścia: start (rufa), enemies (dziób – abordaż), water (woda przed dziobem – smok morski).</summary>
        public Level GenerateShipDeck(long seed, bool isWinter, LocationDef climateLocation = null)
        {
            ld = null; winter = isWinter;
            Init(42, 28, seed, "coast", climateLocation);
            for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) { m.SetF(x, y, null); m.SetG(x, y, "water_deep"); }
            int y0 = 9, y1 = 18, x0 = 9, x1 = 28;
            for (int x = x0; x <= x1 + 4; x++)
            {
                int inset = x <= x1 ? 0 : (x - x1);          // dziób zwęża się ku przodowi
                for (int y = y0 + inset; y <= y1 - inset; y++)
                {
                    m.SetG(x, y, "dock");
                    m.variant[m.I(x, y)] = (byte)((x + 2 * y) % 3);
                }
            }
            foreach (var p in new[] { new P2(15, 13), new P2(23, 14) }) m.SetF(p.x, p.y, "support_beam");   // maszty
            foreach (var p in new[] { new P2(x0 + 1, y0), new P2(x0 + 2, y0), new P2(x0 + 1, y1), new P2(19, y0), new P2(26, y1), new P2(27, y0) })
                m.SetF(p.x, p.y, rng.Chance(0.5) ? "barrel" : "crate");
            var hatch = lv.AddObject("exit", x0 + 1, 14, "ship_hatch", false, false);
            hatch.data = "world"; hatch.name = "Luk pod pokład";
            lv.entries["start"] = new P2(x0 + 4, 14);
            lv.entries["enemies"] = new P2(x1 - 2, 14);
            lv.entries["water"] = new P2(x1 + 7, 13);
            lv.isEncounter = true;
            lv.name = "Na pokładzie";
            return lv;
        }

        // ================================================================= starcia z celem
        void BuildConvoyPass(long seed)
        {
            Init(50, 30, seed, "mountains");
            lv.ambient = "#b1becf";
            int RoadY(int x) => 18 - Math.Min(8, Math.Max(0, x - 9)) + Math.Min(6, Math.Max(0, x - 29));
            for (int x = 0; x < m.w; x++)
            {
                int road = RoadY(x);
                int shoulder = x >= 10 && x <= 42 ? 4 + rng.Next(3) : 3;
                for (int y = 0; y < m.h; y++)
                {
                    int offset = y - road;
                    bool refuge = (x >= 16 && x <= 22 && offset >= -7 && offset < 0)
                        || (x >= 32 && x <= 38 && offset > 0 && offset <= 7);
                    m.SetG(x, y, Math.Abs(offset) <= 1 ? "dirt_road" : winter && rng.Chance(0.65) ? "snow" : "rock_floor");
                    if (Math.Abs(offset) > shoulder && !refuge) m.SetF(x, y, "mountain_wall");
                    else if (Math.Abs(offset) >= 3 && !refuge && rng.Chance(0.12)) m.SetF(x, y, "rubble");
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                }
                if (x >= 4 && x <= 46) lv.route.Add(new P2(x, road));
            }
            lv.marks["wagon"] = lv.route[0];
            lv.marks["exit"] = lv.route[lv.route.Count - 1];
            lv.marks["first_ambush"] = new P2(18, RoadY(18) - 6);
            lv.marks["second_ambush"] = new P2(35, RoadY(35) + 5);
            lv.entries["start"] = new P2(4, RoadY(4) + 1);
            var west = lv.AddObject("exit", 1, RoadY(1), "sign_generic");
            west.name = "Droga do Hondfell";
            var east = lv.AddObject("exit", 48, RoadY(48), "sign_generic");
            east.name = "Droga do Żelaznego Fortu";
            lv.AddLabel(west.name, west.x, west.y, "gate");
            lv.AddLabel(east.name, east.x, east.y, "gate");
            lv.name = "Mglista Przełęcz – konwój";
        }

        /// <summary>Mapy scen z celem (Game.StartScenario): bród z wozem, obóz z dzwonem, krypta z rytuałem.
        /// Stały układ – liczy się ustawienie, odrzut i unieruchomienie, a nie losowy teren.</summary>
        public Level GenerateScenario(string id, long seed, bool isWinter, string biomeId)
        {
            ld = null; winter = isWinter;
            switch (id)
            {
                case "convoy":
                    BuildConvoyPass(seed);
                    break;
                case "dune_caravan":
                    {
                        Init(36, 24, seed, "desert", db.Location("barin_amal"));
                        FillGround();
                        int road = m.h / 2;
                        ScatterFeatures(biome.featureDensity, (x, y) => Math.Abs(y - road) > 2);
                        for (int x = 0; x < m.w; x++) m.SetG(x, road, "dirt_road");
                        for (int x = 5; x <= 28; x++) lv.route.Add(new P2(x, road));
                        lv.entries["start"] = new P2(4, road + 1);
                        lv.marks["wagon"] = lv.route[0];
                        lv.marks["exit"] = lv.route[lv.route.Count - 1];
                        lv.marks["dune_guard"] = new P2(6, road - 1);
                        lv.marks["north"] = new P2(13, road - 5);
                        lv.marks["south"] = new P2(21, road + 5);
                        var exit = lv.AddObject("exit", 1, road, "sign_generic");
                        exit.name = "Powrót do Ashdath";
                        lv.AddLabel(exit.name, exit.x, exit.y, "gate");
                        lv.name = "Pustynia Barin-Amal – karawana";
                        break;
                    }
                case "ford":
                    {
                        Init(42, 28, seed, string.IsNullOrEmpty(biomeId) ? "plains" : biomeId);
                        FillGround();
                        ScatterFeatures(biome.featureDensity * 0.6f, (x, y) => x < 15 || x > 27);
                        int y0 = 13;
                        // rzeka z północy na południe; bród – dwa rzędy płycizny, przy brzegach trzciny
                        for (int y = 0; y < m.h; y++)
                            for (int x = 18; x <= 24; x++)
                            {
                                m.SetF(x, y, null);
                                bool ford = y == y0 || y == y0 + 1;
                                m.SetG(x, y, ford ? "water_shallow" : (x == 18 || x == 24) && Math.Abs(y - y0) > 3 ? "water_shallow" : "water_deep");
                            }
                        for (int y = 0; y < m.h; y++) foreach (int x in new[] { 16, 17, 25, 26 })
                                if (Math.Abs(y - y0) > 1 && rng.Chance(0.55)) { m.SetF(x, y, null); m.SetG(x, y, "mud"); if (rng.Chance(0.6)) m.SetF(x, y, "reeds"); }
                        for (int x = 0; x < m.w; x++)
                            for (int y = y0; y <= y0 + 1; y++)
                                if (x < 18 || x > 24) { m.SetF(x, y, null); m.SetG(x, y, "dirt_road"); }
                        for (int x = 1; x < m.w; x++) lv.route.Add(new P2(x, y0));
                        Clear(new P2(4, y0), 3); Clear(new P2(33, y0), 3);
                        lv.entries["start"] = new P2(4, y0 + 2);
                        lv.marks["wagon"] = new P2(5, y0);
                        lv.marks["exit"] = new P2(m.w - 2, y0);
                        lv.marks["east"] = new P2(29, y0 - 4);
                        lv.marks["north"] = new P2(28, 3);
                        lv.marks["south"] = new P2(28, m.h - 4);
                        lv.marks["west"] = new P2(2, y0 - 6);
                        lv.name = "Stary bród";
                        break;
                    }
                case "camp":
                    {
                        Init(52, 36, seed, string.IsNullOrEmpty(biomeId) ? "forest" : biomeId);
                        FillGround();
                        var c = new P2(30, 18);
                        ScatterFeatures(biome.featureDensity, (x, y) => P2.Cheb(new P2(x, y), c) > 13);
                        var r = new RectI(c.x - 12, c.y - 9, 24, 18);
                        for (int y = r.y; y < r.y + r.h; y++) for (int x = r.x; x < r.x + r.w; x++) { m.SetF(x, y, null); if (rng.Chance(0.4)) m.SetG(x, y, "dirt"); }
                        Palisade(r, "palisade");
                        for (int x = 0; x <= r.x + 1; x++) for (int y = c.y - 1; y <= c.y; y++) { m.SetF(x, y, null); m.SetG(x, y, "dirt_road"); Gate(x, y); }
                        var bell = new P2(r.x + r.w - 4, r.y + 3);
                        foreach (var t in new[] { new P2(c.x - 6, c.y - 5), new P2(c.x + 1, c.y - 6), new P2(c.x - 7, c.y + 5), new P2(c.x + 2, c.y + 6), new P2(c.x + 7, c.y + 4) }) m.SetF(t.x, t.y, "tent");
                        lv.AddObject("campfire", c.x, c.y, "campfire", true, false);
                        var b = lv.AddObject("special", bell.x, bell.y, "alarm_bell", true, false); b.name = "Dzwon alarmowy";
                        lv.marks["bell"] = bell;
                        lv.marks["runner"] = new P2(c.x - 8, c.y + 2);
                        lv.marks["leader"] = new P2(c.x + 3, c.y - 2);
                        lv.marks["reinf"] = new P2(r.x + r.w - 3, r.y - 2);
                        lv.marks["center"] = c;
                        for (int x = r.x + r.w - 4; x <= r.x + r.w - 2; x++) Gate(x, r.y);   // furtka za dzwonem – stamtąd nadchodzi odsiecz
                        lv.entries["start"] = new P2(2, c.y);
                        lv.name = "Obóz rozbójników";
                        break;
                    }
                default:   // crypt
                    {
                        Init(36, 30, seed, "corrupted");
                        for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) { m.SetG(x, y, "crypt_floor"); m.SetF(x, y, "crypt_wall"); }
                        void Room(int x0, int y0, int w, int h) { for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) m.SetF(x, y, null); }
                        Room(13, 21, 10, 7);          // przedsionek – tu modli się przewodnik
                        Room(16, 12, 4, 9);           // korytarz na północ
                        Room(9, 2, 18, 10);           // sala rytuału
                        Room(3, 20, 8, 6); Room(10, 22, 3, 2);    // zachodnia nisza z trumnami
                        Room(25, 20, 8, 6); Room(23, 22, 2, 2);   // wschodnia nisza
                        foreach (var p in new[] { new P2(4, 21), new P2(4, 23), new P2(31, 21), new P2(31, 23), new P2(10, 3), new P2(25, 3), new P2(10, 9), new P2(25, 9) }) m.SetF(p.x, p.y, "coffin");
                        var cc = new P2(18, 6);
                        var altar = lv.AddObject("special", cc.x, cc.y, "black_altar", true, false); altar.name = "Czarny ołtarz";
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) lv.circle.Add(new P2(cc.x + dx, cc.y + dy));
                        foreach (var p in new[] { new P2(cc.x - 2, cc.y - 2), new P2(cc.x + 2, cc.y - 2), new P2(cc.x - 2, cc.y + 2), new P2(cc.x + 2, cc.y + 2) }) m.SetF(p.x, p.y, "candles");
                        for (int i = 0; i < 6; i++) { var p = new P2(rng.Range(14, 22), rng.Range(22, 26)); if (!m.HasF(p.x, p.y)) m.SetF(p.x, p.y, "bones"); }
                        lv.marks["circle"] = cc;
                        lv.marks["guide"] = new P2(18, 24);
                        lv.marks["westdoor"] = new P2(5, 22);
                        lv.marks["eastdoor"] = new P2(30, 22);
                        lv.entries["start"] = new P2(18, 26);
                        m.SetF(18, 27, null);
                        var stairs = lv.AddObject("stairs_up", 18, 27, "stairs_out");
                        stairs.name = "Schody do świątyni";
                        lv.AddLabel(stairs.name, stairs.x, stairs.y, "dungeon", 18, 26);
                        lv.dark = true;
                        lv.name = "Starsza krypta";
                        break;
                    }
            }
            lv.scenario = id;
            lv.isEncounter = true;
            ClearCrossingVegetation();
            return lv;
        }

        // ================================================================= Wymiar Umarłych
        /// <summary>Odległość światła boga od startu w Ostatniej Podróży (pola): im większa wiara, tym bliżej; bez patrona – najdalej.</summary>
        public static int SoulLightDistance(float faith, string god) => string.IsNullOrEmpty(god) ? 74 : U.Clamp((int)(72 - faith * 0.45f), 26, 74);
        /// <summary>Liczba cieni Kainera w Ostatniej Podróży: 3, +2 za każde Piętno Kainera, +3 bez patrona, +2 przy wierze poniżej 20.</summary>
        public static int KainerShadeCount(float faith, int marks, string god) => 3 + marks * 2 + (string.IsNullOrEmpty(god) ? 3 : 0) + (faith < 20 ? 2 : 0);

        public Level GenerateDeathRealm(long seed, float faith, int marks, string god)
        {
            ld = null; winter = false;
            Init(80, 36, seed, db.biomes.ContainsKey("death_realm") ? "death_realm" : "plains");
            FillGround();
            ScatterFeatures(biome.featureDensity, (x, y) => true);
            lv.dark = true;
            lv.isDeathRealm = true;
            lv.name = "Granica Wymiaru Umarłych";
            var start = new P2(3, m.h / 2);
            Clear(start, 2);
            lv.entries["start"] = start;
            // im większa wiara, tym bliżej światło
            int dist = SoulLightDistance(faith, god);
            var portal = new P2(Math.Min(m.w - 3, start.x + dist), m.h / 2 + rng.Range(-8, 8));
            Clear(portal, 2);
            var o = lv.AddObject("portal", portal.x, portal.y, "soul_light_" + (god ?? "none"), false, false);
            o.name = "Światło " + (god != null ? db.GodGen(god) : "nieznanego boga");
            int shades = KainerShadeCount(faith, marks, god);
            for (int i = 0; i < shades; i++)
            {
                var p = new P2(start.x + 15 + rng.Next(Math.Max(1, dist - 10)), rng.Range(3, m.h - 4));
                lv.spawns.Add(new SpawnPoint { id = i, x = p.x, y = p.y, monster = "shade_of_kainer" });
            }
            return lv;
        }
    }
}
