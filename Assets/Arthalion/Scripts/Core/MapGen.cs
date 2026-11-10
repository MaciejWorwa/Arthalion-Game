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
        public string god;
        public List<P2> npcSpots = new List<P2>();
    }

    public class MapGenerator
    {
        readonly GameDB db;
        Rng rng;
        Level lv;
        MapGrid m;
        BiomeDef biome;
        LocationDef ld;
        bool winter;
        int spawnCounter;
        List<Building> buildings = new List<Building>();

        public MapGenerator(GameDB db) { this.db = db; }

        BiomeDef Biome(string id) => db.biomes.TryGetValue(id ?? "plains", out var b) ? b : (db.biomes.TryGetValue("plains", out var p) ? p : new BiomeDef { id = "plains" });

        void Init(int w, int h, long seed, string biomeId)
        {
            rng = new Rng(seed);
            lv = new Level();
            m = new MapGrid(db, w, h);
            lv.map = m;
            biome = Biome(biomeId);
            lv.biome = biome.id;
            spawnCounter = 0;
            buildings.Clear();
        }

        // ================================================================= wejście
        public Level Generate(LocationDef def, int depth, long seed, bool isWinter)
        {
            ld = def; winter = isWinter;
            Level res;
            if (depth > 0 && def.dungeon != null) res = GenerateDungeon(def, depth, seed);
            else
            {
                switch (def.type)
                {
                    case "capital": case "city": res = GenerateCity(def, seed); break;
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
            res.locationId = def.id;
            res.depth = depth;
            res.name = depth > 0 ? (def.dungeon?.name ?? def.name) + " – poziom " + depth : def.name;
            return res;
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
                    if (winter && biome.snowInWinter && db.tiles.ContainsKey("snow") && (g == "grass" || g == "dry_grass" || g == "dirt" || g == "leaf_litter" || g == "moss")) g = "snow";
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
                    if (m.HasF(x, y) || !allow(x, y)) continue;
                    var g = m.G(x, y);
                    if (g.water || !g.walk) continue;
                    float n = U.Fbm(s, x * clusterScale, y * clusterScale, 2);
                    float d = density * (0.3f + n * 1.6f);
                    if (rng.Float() < d)
                    {
                        string f = rng.Weighted(biome.features);
                        if (winter && f == "tree_pine" && db.tiles.ContainsKey("tree_snow")) f = "tree_snow";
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
        Building PlaceBuilding(string type, int w, int h, P2 near, int radius, string wall, string floor, List<RectI> taken, int margin = 1)
        {
            for (int t = 0; t < 250; t++)
            {
                int x = near.x + rng.Range(-radius, radius) - w / 2;
                int y = near.y + rng.Range(-radius, radius) - h / 2;
                var r = new RectI(x, y, w, h);
                if (x < 3 || y < 3 || x + w > m.w - 3 || y + h > m.h - 3) continue;
                bool bad = false;
                foreach (var o in taken) if (r.Overlaps(o, margin)) { bad = true; break; }
                if (bad) continue;
                // nie stawiaj na wodzie
                for (int yy = y; yy < y + h && !bad; yy++) for (int xx = x; xx < x + w && !bad; xx++) if (m.G(xx, yy).water) bad = true;
                if (bad) continue;
                taken.Add(r);
                var b = new Building { type = type, r = r };
                BuildRoom(b, wall, floor);
                buildings.Add(b);
                return b;
            }
            return null;
        }

        void BuildRoom(Building b, string wall, string floor)
        {
            var r = b.r;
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
            int dxs = Math.Abs(r.cx - cx), dys = Math.Abs(r.cy - cy);
            if (dys >= dxs) door = r.cy < cy ? new P2(r.x + r.w / 2, r.y + r.h - 1) : new P2(r.x + r.w / 2, r.y);
            else door = r.cx < cx ? new P2(r.x + r.w - 1, r.y + r.h / 2) : new P2(r.x, r.y + r.h / 2);
            m.SetF(door.x, door.y, null);
            m.SetG(door.x, door.y, floor);
            var d = lv.AddObject("door", door.x, door.y, wall.Contains("stone") || wall.Contains("sand") ? "door_stone" : "door_wood", true, true);
            b.door = door;
            // okna
            for (int i = 0; i < 2; i++)
            {
                int wx = r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), wy = rng.Chance(0.5) ? r.y : r.y + r.h - 1;
                if (P2.Cheb(new P2(wx, wy), door) > 1 && db.tiles.ContainsKey(wall + "_window")) m.SetF(wx, wy, wall + "_window");
            }
        }

        P2 Inside(Building b, int dx, int dy) => new P2(b.r.x + U.Clamp(dx < 0 ? b.r.w + dx : dx, 1, b.r.w - 2), b.r.y + U.Clamp(dy < 0 ? b.r.h + dy : dy, 1, b.r.h - 2));

        bool FreeInside(Building b, P2 p) => b.r.Contains(p.x, p.y) && !m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null && P2.Cheb(p, b.door) > 1;

        void Furnish(Building b)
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
                        string god = b.god ?? "pansus";
                        var p = Inside(b, r.w / 2, 1);
                        var a = lv.AddObject("altar", p.x, p.y, "altar_" + god, true, false); a.data = god;
                        a.name = "Ołtarz " + (db.God(god)?.name ?? god);
                        b.npcSpots.Add(Inside(b, r.w / 2 + 1, 2));
                        for (int y = 3; y < r.h - 2; y += 2) { Feat(2, y, "bench"); Feat(-3, y, "bench"); }
                        Feat(1, 1, "brazier"); Feat(-2, 1, "brazier");
                        lv.entries["temple"] = Inside(b, r.w / 2, -2);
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
                    for (int x = 1; x < r.w - 1; x += 2) Obj(x, 1, "bed", "bed", null, true);
                    Feat(-2, -2, "weapon_rack");
                    b.npcSpots.Add(Inside(b, r.w / 2, r.h / 2));
                    break;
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
                    if (rng.Chance(0.25)) { var p = Inside(b, -2, -2); if (FreeInside(b, p)) AddChest(p, 0, true); }
                    b.npcSpots.Add(Inside(b, r.w / 2, r.h / 2));
                    break;
            }
        }

        void AddChest(P2 p, int tier, bool locked)
        {
            var c = lv.AddObject("chest", p.x, p.y, "chest", true, false);
            c.locked = locked && rng.Chance(0.6);
            c.lockLevel = tier;
            int n = rng.Range(1, 3);
            for (int i = 0; i < n; i++)
            {
                string item = rng.Pick(tier >= 2 ? LootRare : tier == 1 ? LootMid : LootCommon);
                if (db.items.ContainsKey(item)) c.items.Add(new ItemStack(item, item == "gold" ? rng.Range(10, 40) * (tier + 1) : 1));
            }
        }
        static readonly string[] LootCommon = { "gold", "ration", "bread", "bandage", "torch", "candle", "healing_ointment", "arrows", "leather_scraps", "salt", "honey" };
        static readonly string[] LootMid = { "gold", "healing_potion", "antidote", "iron_dagger", "lockpick", "silver_ring", "elixir_awareness", "alchemical_fire", "bolts", "wax", "sulfur" };
        static readonly string[] LootRare = { "gold", "regen_potion", "blessed_elixir", "steel_sword", "amber_amulet", "lanar_fragment", "noctus_flower", "elixir_luck", "red_steel_ingot", "spellbook_random" };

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

        void PlaceNamedNpcs()
        {
            if (ld == null) return;
            foreach (var np in ld.npcs)
            {
                for (int i = 0; i < Math.Max(1, np.count); i++)
                {
                    Building b = null;
                    if (!string.IsNullOrEmpty(np.building)) foreach (var bb in buildings) if (bb.type == np.building) { b = bb; break; }
                    P2 p;
                    if (b != null && b.npcSpots.Count > 0) { p = b.npcSpots[0]; b.npcSpots.RemoveAt(0); }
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
            string road = biome.road ?? "dirt_road";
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
            // budynki z cech lokacji
            foreach (var f in d.features)
            {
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
                Palisade(new RectI(Math.Max(2, center.x - pr - 2), Math.Max(2, center.y - pr + 2), Math.Min(w - 4, pr * 2 + 4), Math.Min(h - 4, pr * 2 - 4)), d.type == "fort" ? "wall_stone" : "palisade");
            }
            // pola i płoty dla wsi
            if (d.type == "village" && !biome.hot && !winter) Fields(center, rad + 5, taken);
            // strefa osady
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (P2.Cheb(new P2(x, y), center) <= rad + 9 && m.zone[m.I(x, y)] == 0) m.zone[m.I(x, y)] = 1;
            // roślinność na obrzeżach
            ScatterFeatures(biome.featureDensity * 0.8f, (x, y) => P2.Cheb(new P2(x, y), center) > rad + 6 && m.G(x, y).id != road);
            if (isPort) Docks(center);
            PlaceNamedNpcs();
            DefaultTownNpcs(d, center, rad);
            // drobna zwierzyna i nocne istoty na obrzeżach
            WildSpawns(Math.Max(0, 1 + d.danger), (x, y) => P2.Cheb(new P2(x, y), center) > rad + 10);
            Plants(0.4f, (x, y) => P2.Cheb(new P2(x, y), center) > rad + 4);
            Landmarks(d, center);
            DungeonEntrance(d, center, rad + 10);
            lv.entries["gate"] = new P2(1, center.y);
            lv.entries["edge"] = new P2(1, center.y);
            lv.entries["start"] = new P2(center.x + 1, center.y + 2);
            if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = new P2(center.x, center.y + 1);
            return lv;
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
            for (int x = r.x; x < r.x + r.w; x++) { Wall(x, r.y, wall); Wall(x, r.y + r.h - 1, wall); }
            for (int y = r.y; y < r.y + r.h; y++) { Wall(r.x, y, wall); Wall(r.x + r.w - 1, y, wall); }
            // bramy na drogach
            for (int x = r.x; x < r.x + r.w; x++) foreach (int y in new[] { r.y, r.y + r.h - 1 }) if (IsRoadNear(x, y)) Gate(x, y);
            for (int y = r.y; y < r.y + r.h; y++) foreach (int x in new[] { r.x, r.x + r.w - 1 }) if (IsRoadNear(x, y)) Gate(x, y);
        }
        void Wall(int x, int y, string wall) { if (!m.In(x, y)) return; if (m.G(x, y).water) return; m.SetF(x, y, wall); }
        bool IsRoadNear(int x, int y) { var g = m.GId(x, y); return g != null && (g.Contains("road") || g == "cobble" || g == "bridge" || (biome != null && g == biome.road)); }
        void Gate(int x, int y) { m.SetF(x, y, null); }

        void DefaultTownNpcs(LocationDef d, P2 center, int rad)
        {
            foreach (var b in buildings)
            {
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
        Level GenerateCity(LocationDef d, long seed)
        {
            bool capital = d.type == "capital";
            int w = capital ? 104 : 90, h = capital ? 80 : 70;
            Init(w, h, seed, d.biome);
            FillGround();
            lv.settlement = true;
            bool isPort = d.port || d.features.Contains("port");
            if (isPort) MakeCoast();
            int mx = 8, my = 7;
            var wallR = new RectI(mx, my, w - mx * 2, h - my * 2 - (isPort ? 8 : 0));
            string wall = biome.hot ? "wall_sandstone" : "wall_stone";
            string street = "cobble";
            var center = new P2(wallR.cx, wallR.cy);
            // ulice: siatka
            var taken = new List<RectI>();
            int step = 13;
            for (int x = wallR.x + 6; x < wallR.x + wallR.w - 3; x += step) { Road(new P2(x, wallR.y), new P2(x, wallR.y + wallR.h - 1), street, 2); taken.Add(new RectI(x - 1, wallR.y, 3, wallR.h)); }
            for (int y = wallR.y + 6; y < wallR.y + wallR.h - 3; y += step - 2) { Road(new P2(wallR.x, y), new P2(wallR.x + wallR.w - 1, y), street, 2); taken.Add(new RectI(wallR.x, y - 1, wallR.w, 3)); }
            // główne arterie do bram
            Road(new P2(0, center.y), new P2(w - 1, center.y), street, 3); taken.Add(new RectI(0, center.y - 2, w, 4));
            Road(new P2(center.x, 0), new P2(center.x, isPort ? h - 12 : h - 1), street, 3); taken.Add(new RectI(center.x - 2, 0, 4, h));
            // rynek
            for (int y = -5; y <= 5; y++) for (int x = -7; x <= 7; x++) m.SetG(center.x + x, center.y + y, street);
            taken.Add(new RectI(center.x - 8, center.y - 6, 17, 13));
            lv.entries["plaza"] = center;
            lv.AddObject("well", center.x - 3, center.y - 2, "well", true, false);
            var nb = lv.AddObject("notice", center.x + 3, center.y - 2, "notice_board", true, false); nb.name = "Tablica ogłoszeń";
            for (int i = 0; i < 6; i++) { var p = new P2(center.x - 6 + i * 2 + (i >= 3 ? 1 : 0), center.y + 3); m.SetF(p.x, p.y, "stall"); }
            lv.AddObject("special", center.x, center.y, "statue", true, false).name = db.Text("statue_" + d.id, "Pomnik dawnego bohatera.");
            // zamek
            if (capital || d.features.Contains("castle"))
            {
                var cr = new RectI(center.x - 9, wallR.y + 2, 18, 13);
                taken.Add(new RectI(cr.x - 1, cr.y - 1, cr.w + 2, cr.h + 2));
                var b = new Building { type = "castle", r = cr };
                BuildRoom(b, wall, "stone_floor");
                buildings.Add(b);
                Furnish(b);
                lv.entries["castle"] = new P2(cr.cx, cr.y + cr.h);
            }
            foreach (var f in d.features)
            {
                string type = f, god = null;
                if (f.StartsWith("temple")) { type = "temple"; god = f.Contains(":") ? f.Split(':')[1] : (d.god ?? "pansus"); }
                int bw, bh;
                switch (type)
                {
                    case "inn": bw = 12; bh = 8; break;
                    case "temple": bw = 11; bh = 10; break;
                    case "smith": bw = 8; bh = 6; break;
                    case "alchemist": case "herbalist": bw = 8; bh = 6; break;
                    case "market": case "shop": type = "shop"; bw = 8; bh = 6; break;
                    case "stable": bw = 9; bh = 6; break;
                    case "guild": bw = 10; bh = 8; break;
                    case "barracks": bw = 11; bh = 6; break;
                    case "warehouse": bw = 9; bh = 6; break;
                    default: continue;
                }
                var b = PlaceBuilding(type, bw, bh, center, 22, type == "temple" ? "wall_stone" : wall, type == "temple" ? "temple_floor" : (biome.hot ? "sandstone_floor" : "wood_floor"), taken);
                if (b == null) continue;
                b.god = god; Furnish(b);
            }
            for (int i = 0; i < 14 + d.size * 3; i++)
            {
                var b = PlaceBuilding(rng.Chance(0.15) ? "warehouse" : "house", rng.Range(6, 9), rng.Range(5, 7), center, 34, wall, biome.hot ? "sandstone_floor" : "wood_floor", taken);
                if (b != null) Furnish(b);
            }
            // drzewa i ogrody w wolnych miejscach w obrębie murów (rzadko)
            for (int i = 0; i < 25; i++) { var p = RandomOpen(center, 30); if (m.G(p.x, p.y).id != street && m.zone[m.I(p.x, p.y)] == 0) m.SetF(p.x, p.y, biome.hot ? "tree_palm" : "tree_oak"); }
            // mury
            Palisade(wallR, wall);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (wallR.Contains(x, y) && m.zone[m.I(x, y)] == 0) m.zone[m.I(x, y)] = 1;
            ScatterFeatures(biome.featureDensity * 0.6f, (x, y) => !wallR.Contains(x, y) && P2.Cheb(new P2(x, y), new P2(wallR.cx, wallR.cy)) > 0 && !IsRoadNear(x, y) && (x < wallR.x - 1 || x > wallR.x + wallR.w || y < wallR.y - 1 || y > wallR.y + wallR.h));
            if (isPort) Docks(new P2(center.x, wallR.y + wallR.h - 4));
            PlaceNamedNpcs();
            DefaultTownNpcs(d, center, 26);
            for (int i = 0; i < 4; i++) AddNpc("guard", new P2(i < 2 ? wallR.x + 2 : wallR.x + wallR.w - 3, center.y + (i % 2 == 0 ? -2 : 2)));
            Landmarks(d, center);
            DungeonEntrance(d, center, 30);
            lv.entries["gate"] = new P2(1, center.y);
            lv.entries["edge"] = new P2(1, center.y);
            lv.entries["start"] = new P2(center.x + 1, center.y + 6);
            if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = center;
            return lv;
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
            Road(new P2(0, c.y), new P2(c.x, c.y), "dirt", 2);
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
                    var mc = RandomOpen(c, 10); Clear(mc, 5);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i / 8.0 * Math.PI * 2;
                        int x = mc.x + (int)Math.Round(Math.Cos(a) * 4), y = mc.y + (int)Math.Round(Math.Sin(a) * 4);
                        m.SetF(x, y, "menhir");
                    }
                    var alt = lv.AddObject("altar", mc.x, mc.y, "altar_pansus", true, false); alt.data = "pansus"; alt.name = "Kamienny krąg druidów";
                }
                else if (f.StartsWith("shrine:"))
                {
                    string god = f.Substring(7);
                    var p = RandomOpen(c, 12); Clear(p, 2);
                    var a = lv.AddObject("altar", p.x, p.y, "altar_" + god, true, false); a.data = god; a.name = "Kapliczka " + (db.God(god)?.name ?? god);
                    if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = new P2(p.x, p.y + 1);
                }
                else if (f == "kainer_altar")
                {
                    var p = RandomOpen(c, 14); Clear(p, 2);
                    var a = lv.AddObject("altar", p.x, p.y, "altar_kainer", true, false); a.data = "kainer"; a.name = "Ołtarz Kainera";
                    for (int i = 0; i < 5; i++) { var q = RandomOpen(p, 3); m.SetF(q.x, q.y, "bones"); }
                }
                else if (f == "graves" || f == "cemetery")
                {
                    var p = RandomOpen(c, 12);
                    for (int y = 0; y < 3; y++) for (int x = 0; x < 5; x++) { int gx = p.x + x * 2, gy = p.y + y * 2; if (m.In(gx, gy) && m.TileWalkable(gx, gy)) m.SetF(gx, gy, "gravestone"); }
                }
                else if (f == "bones" || f == "battlefield" || f == "dragon_bones")
                {
                    for (int i = 0; i < (f == "dragon_bones" ? 40 : 18); i++) { var p = RandomOpen(c, 25); m.SetF(p.x, p.y, f == "dragon_bones" && rng.Chance(0.4) ? "dragon_skull" : "bones"); }
                }
                else if (f == "willow_stump")
                {
                    var p = RandomOpen(c, 6); m.SetF(p.x, p.y, "golden_stump");
                }
                else if (f == "camp")
                {
                    var p = RandomOpen(c, 10); Clear(p, 3);
                    lv.AddObject("campfire", p.x, p.y, "campfire", true, false);
                    m.SetF(p.x + 2, p.y, "tent");
                }
                else if (f == "mine_ore")
                {
                    for (int i = 0; i < 6; i++) { var p = RandomOpen(c, 20); var o = lv.AddObject("mine", p.x, p.y, "ore_vein", true, false); o.data2 = "iron_ore:0.9:2,coal:0.5:2"; }
                }
                else if (f.StartsWith("book:"))
                {
                    var p = RandomOpen(c, 10);
                    var o = lv.AddObject("book", p.x, p.y, "lectern", true, false); o.data = f.Substring(5); o.name = "Stary pulpit z księgą";
                }
                else if (f.StartsWith("special:"))
                {
                    // special:sprite:script – obiekt fabularny
                    var parts = f.Split(new[] { ':' }, 3);
                    var p = lv.entries.ContainsKey("plaza") ? RandomOpen(lv.entries["plaza"], 8) : RandomOpen(c, 8);
                    var o = lv.AddObject("special", p.x, p.y, parts.Length > 1 ? parts[1] : "statue", true, false);
                    o.script = parts.Length > 2 ? parts[2] : null;
                    o.name = db.Text("special_" + d.id, "");
                }
            }
        }

        void DungeonEntrance(LocationDef d, P2 c, int dist)
        {
            if (d.dungeon == null) return;
            for (int t = 0; t < 300; t++)
            {
                int x = rng.Range(6, m.w - 7), y = rng.Range(6, m.h - 7);
                if (P2.Cheb(new P2(x, y), c) < Math.Min(dist, Math.Min(m.w, m.h) / 3)) continue;
                if (!m.TileWalkable(x, y) || m.zone[m.I(x, y)] == 2) continue;
                Clear(new P2(x, y), 1);
                string spr = d.dungeon.theme == "crypt" ? "crypt_entrance" : d.dungeon.theme == "ruins" || d.dungeon.theme == "lanar" ? "ruin_entrance" : "cave_entrance";
                var o = lv.AddObject("stairs_down", x, y, spr, false, false);
                o.name = d.dungeon.name;
                lv.entries["stairs_down"] = new P2(x, y + 1);
                return;
            }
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
        Level GenerateDungeon(LocationDef d, int depth, long seed)
        {
            var dg = d.dungeon;
            string theme = dg.theme ?? "cave";
            int w = 64, h = 48;
            string biomeId = "dungeon_" + theme;
            Init(w, h, seed, db.biomes.ContainsKey(biomeId) ? biomeId : "dungeon_cave");
            lv.dark = true;
            string floor = theme == "crypt" ? "crypt_floor" : theme == "ruins" || theme == "lanar" ? "sandstone_floor" : theme == "ice" ? "ice_floor" : theme == "mine" ? "cave_floor" : theme == "volcano" ? "basalt_floor" : "cave_floor";
            string wall = theme == "crypt" ? "crypt_wall" : theme == "ruins" || theme == "lanar" ? "wall_sandstone" : theme == "ice" ? "wall_ice" : theme == "volcano" ? "basalt_wall" : "rock_wall";
            if (!db.tiles.ContainsKey(floor)) floor = "cave_floor";
            if (!db.tiles.ContainsKey(wall)) wall = "rock_wall";
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { m.SetG(x, y, floor); m.SetF(x, y, wall); m.variant[m.I(x, y)] = (byte)rng.Next(4); }
            List<RectI> rooms;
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
            bool last = depth >= dg.levels;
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
                if (ch != null) foreach (var t in dg.treasure) if (rng.Chance(t.chance)) ch.items.Add(new ItemStack(t.item, rng.Range(t.min, Math.Max(t.min, t.max))));
                if (!string.IsNullOrEmpty(dg.boss)) lv.spawns.Add(new SpawnPoint { id = 9000 + depth, x = far.cx, y = far.cy + 1, monster = dg.boss });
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
                    string f = theme == "crypt" ? rng.Pick(new[] { "coffin", "bones", "pillar", "candles" }) : theme == "mine" ? rng.Pick(new[] { "crate", "rubble", "mine_cart", "support_beam" }) : theme == "lanar" || theme == "ruins" ? rng.Pick(new[] { "ruin_pillar", "rubble", "lanar_statue", "bones" }) : theme == "ice" ? rng.Pick(new[] { "ice_spike", "rubble", "bones" }) : theme == "volcano" ? rng.Pick(new[] { "rubble", "bones", "obsidian" }) : rng.Pick(new[] { "stalagmite", "rubble", "bones", "mushroom_giant", "web" });
                    if (db.tiles.ContainsKey(f)) m.SetF(x, y, f);
                }
                if (rng.Chance(0.18)) { var p = new P2(r.x + 1 + rng.Next(Math.Max(1, r.w - 2)), r.y + 1 + rng.Next(Math.Max(1, r.h - 2))); if (!m.HasF(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null) AddChest(p, Math.Min(2, dg.danger / 2), rng.Chance(0.4)); }
                if (theme == "mine" && rng.Chance(0.35)) { var p = WallNear(r); if (p.x >= 0) { m.SetF(p.x, p.y, null); var o = lv.AddObject("mine", p.x, p.y, "ore_vein", true, false); o.data2 = d.id == "kazallach" ? "red_ore:0.8:2,iron_ore:0.6:2" : "iron_ore:0.8:2,silver_ore:0.25:1,coal:0.5:2"; } }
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
            Plants(1.5f, (x, y) => P2.Cheb(new P2(x, y), start) > 3, true);
            // pułapki w kryptach
            if (theme == "crypt" || theme == "lanar") for (int i = 0; i < 4; i++) { var r = rooms[rng.Next(rooms.Count)]; var p = new P2(r.cx + rng.Range(-1, 1), r.cy + rng.Range(-1, 1)); if (m.TileWalkable(p.x, p.y) && lv.ObjectAt(p.x, p.y) == null && P2.Cheb(p, start) > 4) lv.AddObject("trap", p.x, p.y, "trap_hidden", false, false); }
            return lv;
        }

        P2 WallNear(RectI r)
        {
            for (int t = 0; t < 30; t++)
            {
                int x = r.x - 1 + rng.Next(r.w + 2), y = r.y - 1 + rng.Next(r.h + 2);
                if (!m.In(x, y)) continue;
                if (m.HasF(x, y) && !m.F(x, y).walk)
                    foreach (var d in P2.Dirs4) if (m.In(x + d.x, y + d.y) && m.TileWalkable(x + d.x, y + d.y)) return new P2(x, y);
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
                    foreach (var d in P2.Dirs4)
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
        public Level GenerateEncounter(string biomeId, long seed, bool isWinter)
        {
            ld = null; winter = isWinter;
            Init(44, 32, seed, biomeId);
            FillGround();
            if (biome.id.Contains("mountain")) { for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (U.Fbm(seed, x * 0.12f, y * 0.12f, 2) > 0.66f) m.SetF(x, y, biome.wall ?? "mountain_wall"); }
            ScatterFeatures(biome.featureDensity * 0.7f, (x, y) => true);
            Road(new P2(0, m.h / 2), new P2(m.w - 1, m.h / 2), biome.road ?? "dirt_road", 2);
            Clear(new P2(3, m.h / 2), 2);
            Clear(new P2(m.w / 2 + 6, m.h / 2), 4);
            lv.entries["start"] = new P2(3, m.h / 2);
            lv.entries["enemies"] = new P2(m.w / 2 + 6, m.h / 2);
            lv.isEncounter = true;
            lv.name = "Na szlaku";
            return lv;
        }

        // ================================================================= Wymiar Umarłych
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
            int dist = U.Clamp((int)(72 - faith * 0.45f), 26, 74);
            if (string.IsNullOrEmpty(god)) dist = 74;
            var portal = new P2(Math.Min(m.w - 3, start.x + dist), m.h / 2 + rng.Range(-8, 8));
            Clear(portal, 2);
            var o = lv.AddObject("portal", portal.x, portal.y, "soul_light_" + (god ?? "none"), false, false);
            o.name = "Światło " + (db.God(god)?.name ?? "nieznanego boga");
            int shades = 3 + marks * 2 + (string.IsNullOrEmpty(god) ? 3 : 0) + (faith < 20 ? 2 : 0);
            for (int i = 0; i < shades; i++)
            {
                var p = new P2(start.x + 15 + rng.Next(Math.Max(1, dist - 10)), rng.Range(3, m.h - 4));
                lv.spawns.Add(new SpawnPoint { id = i, x = p.x, y = p.y, monster = "shade_of_kainer" });
            }
            return lv;
        }
    }
}
