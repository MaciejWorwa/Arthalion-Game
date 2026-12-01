using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class MapGenerator
    {
        Level GenerateCustomSettlement(LocationDef d, long seed, bool legacyArgentGuild, bool legacyLandmarks)
        {
            switch (d.id)
            {
                case "argent": BuildArgent(d, seed, legacyArgentGuild); break;
                case "cienista_skala": BuildCienistaSkala(d, seed, legacyLandmarks); break;
                case "elonhall": BuildElonhall(d, seed, legacyLandmarks); break;
                case "graven": BuildGraven(d, seed); break;
                case "czarny_brod": BuildCzarnyBrod(d, seed); break;
                case "kaldorn": BuildKaldorn(d, seed, legacyLandmarks); break;
                case "durvan": BuildDurvan(d, seed, legacyLandmarks); break;
                case "kazalfell": BuildKazalfell(d, seed); break;
                case "tessedorn": BuildTessedorn(d, seed); break;
                case "blizniacze_skaly": BuildBlizniaczeSkaly(d, seed); break;
                case "ashdath": BuildAshdath(d, seed); break;
                case "veymark": BuildVeymark(d, seed, legacyLandmarks); break;
                default: return null;
            }
            var start = lv.entries["start"];
            FixUnreachableDoors(start);
            FixBlockedInteriors();
            PlaceNamedNpcs(matchTempleGod: true);
            DefaultTownNpcs(d, lv.entries["plaza"], d.size >= 2 ? 16 : 12);
            if (d.type == "town")
            {
                WildSpawns(1 + d.danger, (x, y) => P2.Cheb(new P2(x, y), start) > 23);
                Plants(0.4f, (x, y) => P2.Cheb(new P2(x, y), start) > 21);
            }
            Landmarks(d, lv.entries["plaza"]);
            if (!lv.entries.ContainsKey("temple")) lv.entries["temple"] = start;
            FinalizeSettlement(start);
            ArrangeRockStrata();
            return lv;
        }

        void ArrangeRockStrata()
        {
            // Kafle skalne są wycinkami wspólnej tekstury, więc warstwy łączą się między polami.
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int width = m.GId(x, y) switch
                    {
                        "cliff_face" or "mesa_top" or "spire_face" => 4,
                        "chasm_face" or "chasm_slope" or "spire_crown" => 2,
                        _ => 0
                    };
                    if (width > 0) m.variant[m.I(x, y)] = (byte)(x % width + y % width * width);
                }
        }

        void SettlementGround(LocationDef d, long seed, int w, int h)
        {
            Init(w, h, seed, d.biome);
            FillGround();
            lv.settlement = true;
            lv.hasCustomSettlement = true;
        }

        void SettlementPave(int x, int y, int w, int h, string tile = "cobble", bool replaceTerrain = false)
        {
            for (int py = y; py < y + h; py++)
                for (int px = x; px < x + w; px++)
                {
                    if (!m.In(px, py)) continue;
                    var ground = m.G(px, py);
                    if (!replaceTerrain && (!ground.walk || ground.water)) continue;
                    m.SetG(px, py, tile);
                    m.SetF(px, py, null);
                    m.zone[m.I(px, py)] = 1;
                }
        }

        Building SettlementBuilding(string type, int x, int y, int w, int h, string name = null, string god = null,
            string wall = "wall_stone", string floor = "wood_floor", int side = 2, string roof = null, bool showOnMap = true,
            bool carved = false, string facade = null)
        {
            var b = new Building { type = type, r = new RectI(x, y, w, h), name = name, god = god, roofMaterial = roof, carved = carved };
            BuildRoom(b, wall, god == null ? floor : "temple_floor", side);
            buildings.Add(b);
            Furnish(b, showOnMap);
            if (facade != null) lv.roofs[lv.roofs.Count - 1].facade = facade;
            return b;
        }

        void PaveSettlementApproaches()
        {
            bool Paved(int x, int y) => IsRoadNear(x, y)
                || m.GId(x, y) is "rock_steps" or "iron_walkway" or "suspended_edge" or "dock";
            bool Open(P2 p) => m.In(p) && m.zone[m.I(p.x, p.y)] != 2 && !m.G(p.x, p.y).water && !lv.Blocked(p.x, p.y);
            var fronts = new HashSet<P2>();
            foreach (var b in buildings)
                if (b.doorSide >= 0) fronts.Add(b.door + SideDir[b.doorSide]);

            // Usuń krótkie, jednopolowe końcówki dochodzące prosto do ściany bez wejścia.
            var stubs = new Dictionary<P2, string>();
            foreach (var b in buildings)
                for (int side = 0; side < SideDir.Length; side++)
                {
                    var d = SideDir[side];
                    int length = d.x == 0 ? b.r.w : b.r.h;
                    for (int i = 1; i < length - 1; i++)
                    {
                        var p = d.x == 0
                            ? new P2(b.r.x + i, d.y < 0 ? b.r.y - 1 : b.r.y + b.r.h)
                            : new P2(d.x < 0 ? b.r.x - 1 : b.r.x + b.r.w, b.r.y + i);
                        var across = new P2(d.y, d.x);
                        var shoulder = p + across;
                        var other = new P2(p.x - across.x, p.y - across.y);
                        string ground = m.GId(p.x, p.y);
                        if (ground != "dirt_road" && ground != "cobble") continue;
                        if (!Open(p) || fronts.Contains(p) || lv.ObjectAt(p.x, p.y) != null || m.HasF(p.x, p.y)
                            || !Open(p + d) || !Paved(p.x + d.x, p.y + d.y)
                            || !Open(shoulder) || !Open(other) || Paved(shoulder.x, shoulder.y) || Paved(other.x, other.y)) continue;
                        stubs[p] = m.GId(shoulder.x, shoulder.y);
                    }
                }
            foreach (var stub in stubs) m.SetG(stub.Key.x, stub.Key.y, stub.Value);

            // Jedno przeszukanie od wszystkich ulic wyznacza dojścia bez wycinania płotów, roślin i schodów.
            var queue = new Queue<P2>();
            var distance = new short[m.w * m.h];
            var towardStreet = new int[distance.Length];
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                    if (Paved(x, y) && Open(new P2(x, y)))
                    {
                        distance[m.I(x, y)] = 1;
                        queue.Enqueue(new P2(x, y));
                    }
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                int index = m.I(p.x, p.y);
                if (distance[index] >= 25) continue;
                foreach (var d in P2.Dirs4)
                {
                    var q = p + d;
                    if (!Open(q)) continue;
                    int next = m.I(q.x, q.y);
                    if (distance[next] != 0) continue;
                    distance[next] = (short)(distance[index] + 1);
                    towardStreet[next] = index;
                    queue.Enqueue(q);
                }
            }
            foreach (var front in fronts)
            {
                if (!Open(front)) continue;
                int i = m.I(front.x, front.y);
                if (distance[i] <= 1) continue;
                int street = i;
                while (distance[street] > 1) street = towardStreet[street];
                string surface = m.GId(street % m.w, street / m.w) == "dirt_road" ? "dirt_road" : "cobble";
                for (; distance[i] > 1; i = towardStreet[i])
                    m.SetG(i % m.w, i / m.w, surface);
            }
        }

        void HouseRow(int x, int y, int count, int spacing, string wall = "wall_stone", string floor = "wood_floor", int side = 2, string roof = null)
        {
            for (int i = 0; i < count; i++)
                SettlementBuilding("house", x + i * spacing, y, rng.Range(5, Math.Min(8, spacing - 2)), 6, wall: wall, floor: floor, side: side, roof: roof);
        }

        void SettlementSquare(P2 center, string name, string surface = "cobble", bool well = true)
        {
            SettlementPave(center.x - 6, center.y - 3, 13, 7, surface);
            lv.entries["plaza"] = center;
            lv.AddLabel(name, center.x, center.y - 3, "plaza", center.x, center.y);
            var notice = lv.AddObject("notice", center.x + 4, center.y - 2, "notice_board", true);
            notice.name = "Tablica ogłoszeń";
            if (well) lv.AddObject("well", center.x - 4, center.y - 2, "well", true);
            foreach (int dx in new[] { -5, 5 })
            {
                m.SetF(center.x + dx, center.y + 2, "stall");
                m.SetF(center.x + dx, center.y - 3, "lamp_post");
            }
        }

        void SettlementEntries(P2 start, P2 gate, string gateName)
        {
            lv.entries["start"] = start;
            lv.entries["gate"] = lv.entries["edge"] = gate;
            lv.AddLabel(gateName, gate.x, gate.y - 2, "gate", gate.x, gate.y);
        }

        void SettlementWalls(RectI area, string wall)
        {
            Palisade(area, wall);
            MarkSettlement(area);
        }

        void MarkSettlement(RectI area)
        {
            for (int y = area.y; y < area.y + area.h; y++)
                for (int x = area.x; x < area.x + area.w; x++)
                {
                    int i = m.I(x, y);
                    if (m.zone[i] == 0 && m.G(x, y).walk && !m.G(x, y).water) m.zone[i] = 1;
                }
        }

        // Kolejne punkty biegną w dół mapy albo w prawo. Głębszy nurt ma pierwszeństwo w miejscu zbiegu odnóg.
        void SettlementChannel(bool southbound, int halfWidth, params P2[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                int from = southbound ? a.y : a.x, to = southbound ? b.y : b.x;
                int cross0 = southbound ? a.x : a.y, cross1 = southbound ? b.x : b.y;
                for (int p = from; p <= to; p++)
                {
                    int cross = cross0 + (int)Math.Round((cross1 - cross0) * (p - from) / (double)(to - from));
                    for (int offset = -halfWidth; offset <= halfWidth; offset++)
                    {
                        int x = southbound ? cross + offset : p, y = southbound ? p : cross + offset;
                        if (!m.In(x, y) || m.G(x, y).deep) continue;
                        m.SetG(x, y, Math.Abs(offset) == halfWidth ? "water_shallow" : "water_deep");
                        m.SetF(x, y, null);
                    }
                }
            }
        }

        // Rysujemy przyczółki razem z przeprawą. Na odkrytych krawędziach stoją balustrady.
        void SettlementBridge(P2 from, P2 to, int width, bool iron = false)
        {
            bool eastbound = from.y == to.y;
            int begin = eastbound ? from.x : from.y, end = eastbound ? to.x : to.y;
            string deck = iron ? "suspended_deck" : "cobble";
            string span = iron ? "iron_walkway" : eastbound ? "bridge_east" : "bridge_south";
            string rail = eastbound ? "bridge_rail_east" : "bridge_rail_south";
            for (int p = begin; p <= end; p++)
                for (int offset = -width / 2; offset <= width / 2; offset++)
                {
                    int x = eastbound ? p : from.x + offset, y = eastbound ? from.y + offset : p;
                    var g = m.G(x, y);
                    bool suspended = g.water || iron && !g.walk;
                    m.SetG(x, y, suspended ? span : iron ? deck : g.walk ? g.id : deck);
                    m.SetF(x, y, suspended && Math.Abs(offset) == width / 2 ? rail : null);
                    m.zone[m.I(x, y)] = 1;
                }
        }

        void RiverPier(P2 bank, int length, P2 direction, string name, bool arrival)
        {
            var side = new P2(direction.y, direction.x);
            for (int i = 0; i < length; i++)
                for (int offset = -1; offset <= 1; offset++)
                {
                    int x = bank.x + i * direction.x + offset * side.x;
                    int y = bank.y + i * direction.y + offset * side.y;
                    SettlementPave(x, y, 1, 1, "dock", replaceTerrain: true);
                }
            var at = bank + direction;
            lv.AddLabel(name, bank.x, bank.y - 1, "dock", at.x, at.y);
            if (arrival)
            {
                lv.entries["dock"] = at;
                if (!HasNamedRole("captain")) AddNpc("captain", at + side, shop: "port");
            }
            int boatX = bank.x + 3 * direction.x + 2 * side.x, boatY = bank.y + 3 * direction.y + 2 * side.y;
            if (m.In(boatX, boatY) && m.G(boatX, boatY).water) m.SetF(boatX, boatY, "boat");
        }

        void BuildTessedorn(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 76, 58);
            roadTile = "cobble";
            roofStyle = "slate";

            // Estra płynie pod południową palisadą. Myrrena wpada do niej poniżej mostu.
            SettlementChannel(false, 2, new P2(0, 44), new P2(22, 47), new P2(43, 46), new P2(61, 44), new P2(75, 41));
            SettlementChannel(true, 1, new P2(61, 44), new P2(59, 51), new P2(55, 57));
            SettlementPave(35, 0, 5, m.h);
            SettlementPave(11, 23, 54, 4);
            SettlementBridge(new P2(37, 42), new P2(37, 51), 5);
            var square = new P2(37, 25);
            SettlementSquare(square, "Plac nad Estrą");

            SettlementBuilding("inn", 13, 13, 12, 8, "Karczma „Pod Oszronioną Belką”");
            SettlementBuilding("smith", 43, 14, 10, 7);
            SettlementBuilding("shop", 14, 30, 10, 6, side: 0);
            SettlementBuilding("barracks", 42, 30, 11, 7, side: 0);
            SettlementBuilding("house", 27, 14, 6, 6);
            SettlementBuilding("house", 55, 14, 7, 6);
            SettlementBuilding("house", 26, 30, 7, 6, side: 0);
            SettlementBuilding("house", 55, 30, 7, 6, side: 0);

            SettlementWalls(new RectI(9, 8, 58, 31), "palisade");
            foreach (int x in new[] { 34, 40 })
            {
                m.SetF(x, 9, "brazier");
                m.SetF(x, 37, "brazier");
            }
            ScatterFeatures(biome.featureDensity, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            lv.AddLabel("Północna brama", 37, 6, "gate", 37, 8);
            SettlementEntries(square, new P2(37, 55), "Trakt do Żelaznego Fortu");
        }

        void BuildArgent(LocationDef d, long seed, bool legacyArgentGuild)
        {
            SettlementGround(d, seed, 116, 90);
            lv.ambient = "#c9c2d4";
            roofStyle = "slate";
            roadTile = "suspended_deck";
            for (int y = 0; y < m.h; y++)
            {
                int west = 14 + (int)(3 * Math.Sin(y * 0.13) + 2 * Math.Cos(y * 0.31));
                int east = 104 + (int)(3 * Math.Cos(y * 0.16));
                for (int x = 0; x < m.w; x++)
                {
                    int inside = Math.Min(x - west, east - x);
                    if (inside <= 0) m.SetG(x, y, "basalt_floor");
                    else if (inside < 4) m.SetG(x, y, "chasm_face");
                    else if (inside < 9) m.SetG(x, y, "chasm_slope");
                    else m.SetG(x, y, "chasm");
                }
            }
            // Odsłonięte ściany po obu stronach kanionu. Dostęp na mapę prowadzi przez Koronę i Most Pojednania.
            ScatterFeatures(0.19f, (x, y) => m.GId(x, y) == "basalt_floor");
            SettlementPave(0, 38, 24, 10, "cobble", replaceTerrain: true);
            SettlementPave(4, 28, 23, 32, "basalt_floor", replaceTerrain: true);
            SettlementPave(0, 41, 25, 5, "cobble", replaceTerrain: true);
            SettlementPave(104, 40, 12, 7, "cobble", replaceTerrain: true);

            void Platform(int cx, int cy, int rx, int ry)
            {
                for (int y = cy - ry; y <= cy + ry; y++)
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        double dx = (x - cx) / (double)rx, dy = (y - cy) / (double)ry;
                        if (dx * dx + dy * dy <= 1) SettlementPave(x, y, 1, 1, "suspended_deck", replaceTerrain: true);
                    }
            }

            Platform(53, 43, 18, 17);
            Platform(51, 13, 14, 10);
            Platform(87, 42, 12, 13);
            Platform(54, 75, 14, 10);
            foreach (int y in new[] { 12, 15, 19, 32, 38, 47, 54, 66, 72 })
                for (int x = 11; x <= 104; x++)
                    if (!m.G(x, y).walk && ((x < 53 && x >= 15) || (x > 53 && y >= 32 && y <= 54)))
                        m.SetF(x, y, "anchor_chain");

            SettlementBridge(new P2(20, 43), new P2(53, 43), 5, iron: true);
            SettlementBridge(new P2(53, 43), new P2(109, 43), 5, iron: true);
            SettlementBridge(new P2(53, 15), new P2(53, 43), 5, iron: true);
            SettlementBridge(new P2(53, 43), new P2(53, 74), 5, iron: true);

            SettlementSquare(new P2(53, 43), "Wiszące Targi", "suspended_deck", well: false);
            lv.AddObject("well", 58, 47, "well", true).name = "Zbiornik wody";
            SettlementBuilding("temple", 47, 30, 13, 9, "Wielka Świątynia Tigarusa", "tigarus", roof: "copper");
            SettlementBuilding("inn", 40, 47, 11, 7);
            SettlementBuilding("jail", 6, 30, 10, 7, "Wielka Brama Celna");
            SettlementBuilding("guild", 12, 49, 12, 8, side: 0);
            SettlementPave(4, 20, 13, 10, "basalt_floor", replaceTerrain: true);
            SettlementBuilding("temple", 6, 21, 9, 7, "Kaplica Pansusa", "pansus", roof: "slate");
            SettlementBuilding("shop", 81, 34, 11, 7);
            SettlementBuilding("warehouse", 82, 46, 9, 6, side: 0);
            SettlementBuilding("smith", 45, 70, 8, 6, side: 1);
            SettlementBuilding("house", 56, 70, 8, 6, side: 3);
            SettlementBuilding("house", 55, 49, 7, 6);
            SettlementBuilding("house", 58, 77, 6, 5, side: 0);
            SettlementBuilding(legacyArgentGuild ? "guild" : "alchemist", 45, 10, 12, 8, roof: "copper");
            m.SetF(51, 8, "heliograph");
            m.SetF(19, 34, "heliograph");
            m.SetF(62, 44, "heliograph");
            m.SetF(62, 36, "brazier");
            for (int y = 0; y < m.h - 1; y++)
                for (int x = 0; x < m.w; x++)
                    if (m.GId(x, y) == "suspended_deck" && !m.G(x, y + 1).walk) m.SetG(x, y, "suspended_edge");
            lv.AddLabel("Most Pojednania", 102, 41, "landmark", 102, 43);
            SettlementEntries(new P2(53, 44), new P2(2, 43), "Trakt Ligortu");
        }

        void BuildCienistaSkala(LocationDef d, long seed, bool legacy)
        {
            SettlementGround(d, seed, 98, 88);
            roadTile = "rock_steps";
            for (int x = 10; x <= 85; x++)
            {
                int top = 5 + Math.Abs(x - 44) / 8 + (int)(2 * Math.Sin(x * 0.30));
                int bottom = 42 - (x - 24) / 9 + (int)(Math.Sin(x * 0.21) * 2);
                int lip = 6 + (int)Math.Round(Math.Sin(x * 0.16) + 0.7 * Math.Sin(x * 0.39 + 1));
                for (int y = top; y <= bottom + 9; y++)
                {
                    if (y > bottom) m.SetG(x, y, "overhang_shade");
                    else if (y > bottom - lip) m.SetG(x, y, "cliff_face");
                    else m.SetG(x, y, "mesa_top");
                }
            }
            // Taras szczytowy i jedyne zejście z niego, wykute zakosami przy wschodniej ścianie.
            SettlementPave(23, 8, 42, 16, "rock_floor", replaceTerrain: true);
            SettlementPave(27, 18, 42, 5, "rock_floor", replaceTerrain: true);
            SettlementPave(64, 19, 5, 11, "rock_steps", replaceTerrain: true);
            SettlementPave(64, 28, 14, 4, "rock_floor", replaceTerrain: true);
            SettlementPave(74, 29, 4, 19, "rock_steps", replaceTerrain: true);
            SettlementPave(65, 45, 13, 4, "rock_floor", replaceTerrain: true);
            lv.AddLabel("Schody na szczyt", 77, 36, "landmark", 75, 36);
            for (int x = 28; x <= 60; x += 4) m.SetF(x, 22, "ruin_pillar");

            SettlementPave(7, 53, 84, 4, "dirt_road");
            SettlementPave(43, 42, 5, m.h - 42, "dirt_road");
            SettlementPave(12, 65, 63, 3, "dirt_road");
            SettlementPave(64, 47, 3, 22, "dirt_road");
            SettlementPave(21, 42, 24, 3, "rock_floor", replaceTerrain: true);
            SettlementPave(33, 40, 16, 5, "rock_floor", replaceTerrain: true);
            SettlementPave(39, 41, 5, 5, "cobble");
            SettlementPave(51, 50, 13, 10);
            if (legacy) Lake(57, 54, 4, 2, "water_shallow", "water_deep");
            SettlementSquare(new P2(46, 70), "Wielki Targ", well: false);
            const string adobe = "wall_sandstone", floor = "sandstone_floor";
            SettlementBuilding("temple", 34, 29, 15, 12, god: "pansus");
            SettlementBuilding("temple", 31, 10, 14, 9, "Klasztor Milczącego Gromu", "buaan", wall: adobe, roof: "copper");
            SettlementBuilding("house", 48, 10, 7, 7, legacy ? null : "Wieża Nocnego Ognia",
                wall: adobe, floor: floor, roof: "copper", facade: legacy ? null : "tower_night_fire");
            SettlementBuilding("house", 57, 10, 6, 7, wall: adobe, floor: floor);
            if (legacy) m.SetF(49, 18, "storm_beacon");
            else
            {
                SettlementPave(49, 17, 5, 4, "rock_steps");
                m.SetF(49, 17, "brazier");
                m.SetF(53, 17, "brazier");
            }
            m.SetF(29, 19, "lanar_statue");
            m.SetF(46, 19, "lanar_statue");
            lv.AddLabel("Wieża Nocnego Ognia", 51, legacy ? 17 : 10, "landmark", legacy ? 50 : 51, legacy ? 19 : 17);
            SettlementBuilding("smith", 20, 46, 9, 7, wall: adobe, floor: floor);
            SettlementBuilding("inn", 19, 59, 12, 8, wall: adobe, floor: floor, side: 0);
            SettlementBuilding("stable", 13, 69, 11, 7, wall: adobe, floor: floor, side: 0);
            SettlementBuilding("jail", 76, 48, 10, 6, wall: adobe, floor: floor);
            SettlementBuilding("shop", 53, 67, 9, 7, wall: adobe, floor: floor, side: 0);
            HouseRow(11, 46, 1, 8, adobe, floor);
            HouseRow(30, 46, 2, 7, adobe, floor);
            HouseRow(51, 46, 1, 9, adobe, floor);
            HouseRow(51, 59, 2, 7, adobe, floor);
            HouseRow(72, 59, 2, 8, adobe, floor, side: 0);
            HouseRow(29, 69, 1, 9, adobe, floor, side: 0);
            HouseRow(55, 76, 2, 9, adobe, floor, side: 0);

            if (legacy)
            {
                lv.AddObject("well", 62, 57, "well", true).name = "Studnia cysterny";
                lv.AddLabel("Cysterna", 59, 51, "cistern", 61, 58);
            }
            else
            {
                for (int x = 56; x <= 62; x++) m.SetF(x, 51, "wall_sandstone");
                for (int y = 52; y <= 57; y++) m.SetF(55, y, "wall_sandstone");
                m.SetF(62, 52, "barrel");
                m.SetF(62, 53, "crate");
                m.SetF(56, 57, "brazier");
                m.SetF(62, 57, "brazier");
                lv.AddObject("well", 58, 53, "cistern_head", true).name = "Studnia podziemnej cysterny";
                lv.AddLabel("Cysterna", 59, 51, "cistern", 59, 56);
            }
            lv.entries["npc:strazniczka_aldis"] = new P2(65, 56);
            SettlementWalls(new RectI(7, 43, 84, 37), adobe);
            ScatterFeatures(0.12f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y) && (y > 80 || x < 6 || x > 92));
            SettlementEntries(new P2(46, 72), new P2(46, 84), "Trakt karawan");
        }

        void BuildElonhall(LocationDef d, long seed, bool legacy)
        {
            SettlementGround(d, seed, 126, 96);
            SettlementChannel(false, 5, new P2(0, 46), new P2(32, 45), new P2(62, 48), new P2(92, 46), new P2(125, 49));
            SettlementChannel(true, 1, new P2(16, 46), new P2(15, 62), new P2(20, 80), new P2(21, 95));
            for (int x = 8; x <= 115; x++)
            {
                SettlementPave(x, 37, 1, 7);
                SettlementPave(x, 53, 1, 5);
            }
            SettlementPave(0, 35, 120, 3);
            SettlementPave(9, 19, 109, 3);
            SettlementPave(20, 70, 106, 4);
            SettlementPave(0, 82, 119, 3);
            SettlementPave(33, 8, 4, 82);
            SettlementPave(64, 12, 5, 84);
            SettlementPave(95, 8, 4, 83);
            SettlementPave(10, 18, 3, 21);
            SettlementPave(112, 19, 4, 35);
            SettlementPave(83, 82, 3, 6);
            SettlementBridge(new P2(34, 38), new P2(34, 58), 7);
            SettlementBridge(new P2(66, 39), new P2(66, 58), 5);
            SettlementBridge(new P2(97, 38), new P2(97, 58), 5);
            SettlementBridge(new P2(14, 83), new P2(26, 83), 5);
            SettlementSquare(new P2(26, 38), "Targ Nadbrzeżny");
            lv.AddObject("special", 74, 34, "statue", true).name = db.Text("statue_elonhall", "Pomnik Powstania Czarnej Gwiazdy");
            RiverPier(new P2(41, 39), 7, new P2(0, 1), "Stary Port", arrival: true);
            RiverPier(new P2(25, 54), 5, new P2(0, -1), "Przystań rybacka", arrival: false);
            lv.AddLabel("Most Kupców", 31, 46, "landmark", 34, 46);
            lv.AddLabel("Most Pamięci", 100, 47, "landmark", 97, 47);

            var palace = SettlementBuilding("castle", 43, 10, 20, 16, "Pałac Rady Złotych Pierścieni", roof: "copper");
            lv.entries["castle"] = new P2(palace.door.x, palace.door.y + 1);
            SettlementPave(43, 26, 20, 9);
            m.SetF(47, 28, "banner");
            m.SetF(58, 28, "banner");
            SettlementBuilding("temple", 72, 20, 14, 12, god: "orillan");
            SettlementPave(86, 24, 9, 10);
            PlaceDungeonStairs(d.dungeon, 90, 27);
            m.SetF(88, 29, "gravestone");
            m.SetF(92, 29, "gravestone");
            SettlementBuilding("shop", 19, 23, 11, 8);
            SettlementBuilding("barracks", 103, 25, 11, 8);
            SettlementBuilding("smith", 12, 24, 7, 7);
            SettlementBuilding("inn", 31, 60, 12, 8, wall: "wall_wood");
            SettlementBuilding("temple", 45, 58, 12, 10, "Kaplica Vinriego", "vinri", roof: "slate");
            if (legacy) SettlementBuilding("guild", 80, 59, 13, 10, "Wysoka Akademia", roof: "copper");
            else SettlementBuilding("guild", 86, 61, 9, 8, "Wysoka Akademia", roof: "copper", facade: "tower_academy");
            SettlementBuilding("alchemist", 101, 60, 11, 8);
            SettlementBuilding("stable", 104, 75, 11, 7);
            SettlementBuilding("warehouse", 8, 53, 6, 7);
            if (legacy)
            {
                SettlementPave(71, 60, 7, 9);
                Lake(74, 64, 2, 2, "water_shallow", "water_shallow");
                m.SetF(71, 61, "garden");
                m.SetF(77, 61, "lamp_post");
                m.SetF(77, 67, "garden");
                lv.AddLabel("Świetlisty Ogród", 74, 61, "landmark", 74, 61);
            }
            else BuildLuminousGarden();

            HouseRow(11, 12, 3, 8, wall: "wall_wood");
            HouseRow(76, 12, 2, 8);
            HouseRow(101, 12, 2, 9);
            HouseRow(25, 75, 4, 9, wall: "wall_wood");
            HouseRow(70, 75, 3, 8);
            HouseRow(24, 85, 4, 10, wall: "wall_wood", side: 0);
            HouseRow(72, 85, 5, 9, side: 0);
            for (int x = 11; x < 116; x += 7)
            {
                if (FreeForSign(x, 39) && x != 41 && x != 40 && x != 42) m.SetF(x, 39, "lamp_post");
                if (FreeForSign(x, 55)) m.SetF(x, 55, "lamp_post");
            }
            SettlementWalls(new RectI(7, 7, 113, 85), "wall_stone");
            ScatterFeatures(0.12f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(26, 39), new P2(2, 36), "Zachodnia brama");
        }

        void BuildGraven(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 108, 88);
            MakeCoast();
            SettlementChannel(true, 4, new P2(52, 0), new P2(55, 25), new P2(47, 48), new P2(32, 69), new P2(30, 87));
            SettlementChannel(true, 3, new P2(55, 25), new P2(63, 40), new P2(73, 62), new P2(76, 87));
            SettlementPave(0, 34, 108, 5);
            SettlementPave(7, 57, 94, 5);
            SettlementPave(13, 17, 4, 56);
            SettlementPave(54, 42, 5, 36);
            SettlementPave(90, 16, 5, 58);
            SettlementPave(13, 68, 36, 4);
            SettlementPave(44, 70, 52, 4);
            SettlementBridge(new P2(42, 36), new P2(70, 36), 5);
            SettlementBridge(new P2(30, 59), new P2(80, 59), 5);
            SettlementBridge(new P2(61, 71), new P2(84, 71), 5);
            SettlementSquare(new P2(24, 38), "Targ Valoran", well: true);
            RiverPier(new P2(52, 77), 7, new P2(0, 1), "Port morski", arrival: true);
            RiverPier(new P2(57, 55), 12, new P2(1, 0), "Doki rzeczne", arrival: false);
            RiverPier(new P2(36, 49), 8, new P2(1, 0), "Nabrzeże przeładunkowe", arrival: false);

            const string adobe = "wall_sandstone", floor = "sandstone_floor";
            SettlementBuilding("temple", 24, 21, 12, 10, god: "vinri", wall: adobe, roof: "copper");
            SettlementBuilding("inn", 10, 42, 12, 8, wall: adobe, floor: floor);
            SettlementBuilding("shop", 30, 42, 10, 7, wall: adobe, floor: floor, side: 0);
            SettlementBuilding("smith", 83, 44, 9, 8, wall: adobe, floor: floor);
            SettlementBuilding("stable", 94, 22, 10, 8, wall: adobe, floor: floor);
            SettlementBuilding("jail", 74, 23, 10, 8, wall: adobe, floor: floor);
            SettlementBuilding("warehouse", 46, 62, 8, 7, wall: adobe, floor: floor);
            SettlementBuilding("warehouse", 58, 62, 8, 7, wall: adobe, floor: floor);
            HouseRow(9, 22, 2, 8, adobe, floor);
            HouseRow(12, 62, 2, 8, adobe, floor);
            HouseRow(70, 42, 1, 9, adobe, floor);
            HouseRow(84, 62, 2, 9, adobe, floor);
            HouseRow(95, 43, 1, 9, adobe, floor);
            MarkSettlement(new RectI(8, 20, 96, 57));
            ScatterFeatures(0.13f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(24, 39), new P2(2, 36), "Trakt z Elonhall");
        }

        void BuildCzarnyBrod(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 81, 76);
            SettlementChannel(true, 4, new P2(54, 0), new P2(56, 25), new P2(53, 45), new P2(58, 66), new P2(57, 75));
            SettlementPave(0, 33, 81, 5);
            SettlementPave(12, 49, 36, 3);
            SettlementPave(23, 10, 4, 56);
            SettlementPave(43, 34, 4, 33, "dirt_road");
            SettlementPave(66, 35, 3, 33, "dirt_road");
            SettlementPave(43, 64, 27, 5, "dirt_road");
            SettlementBridge(new P2(46, 35), new P2(65, 35), 5);
            for (int y = 65; y <= 68; y++)
                for (int x = 50; x <= 65; x++)
                    if (m.G(x, y).water) m.SetG(x, y, "water_shallow");
            SettlementSquare(new P2(24, 36), "Plac garnizonu");
            RiverPier(new P2(47, 49), 7, new P2(1, 0), "Warowna przystań", arrival: true);
            lv.AddLabel("Most", 55, 33, "landmark", 55, 35);
            lv.AddLabel("Stary bród", 55, 63, "ford", 47, 66);
            SettlementBuilding("barracks", 33, 22, 13, 10, "Wieża Bródna", roof: "slate");
            SettlementBuilding("inn", 12, 23, 11, 8, wall: "wall_wood");
            SettlementBuilding("smith", 15, 42, 9, 7);
            SettlementBuilding("warehouse", 33, 42, 9, 7);
            HouseRow(12, 15, 2, 8, wall: "wall_wood");
            HouseRow(13, 53, 3, 8, wall: "wall_wood", side: 0);
            HouseRow(66, 25, 1, 8, wall: "wall_wood");
            SettlementWalls(new RectI(8, 12, 41, 49), "wall_stone");
            for (int y = 48; y <= 50; y++) Gate(48, y);
            for (int y = 19; y <= 31; y++) m.SetF(48, y, "palisade");
            ScatterFeatures(0.13f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(24, 36), new P2(2, 35), "Droga do Elonhall");
        }

        void BuildKaldorn(LocationDef d, long seed, bool legacy)
        {
            SettlementGround(d, seed, 120, 94);
            SettlementChannel(true, 4, new P2(25, 0), new P2(24, 27), new P2(27, 46), new P2(27, 70));
            SettlementChannel(true, 5, new P2(27, 70), new P2(23, 82), new P2(20, 93));
            SettlementChannel(false, 4, new P2(26, 70), new P2(56, 68), new P2(86, 66), new P2(119, 69));
            SettlementPave(0, 41, 120, 5);
            SettlementPave(39, 52, 69, 4);
            SettlementPave(38, 17, 5, 41);
            SettlementPave(54, 28, 4, 66);
            SettlementPave(78, legacy ? 30 : 40, 5, legacy ? 34 : 24);
            SettlementPave(99, 17, 4, 38);
            SettlementPave(45, 80, 60, 3, "dirt_road");
            SettlementBridge(new P2(15, 43), new P2(36, 43), 5);
            SettlementBridge(new P2(56, 60), new P2(56, 77), 5);
            SettlementBridge(new P2(97, 60), new P2(97, 78), 5);
            // wschodni most: brukowany dojazd od ulicy pod karczmą do muru (tu brama) i dalej na most; po drugiej stronie do drogi przy stajni
            SettlementPave(95, 56, 5, 6);
            SettlementPave(95, 79, 5, 1, "dirt_road");
            RiverPier(new P2(73, 60), 7, new P2(0, 1), "Przystań rzeczna", arrival: true);
            SettlementSquare(new P2(65, 44), "Plac Pamięci");
            lv.AddObject("special", 65, 42, "statue", true).name = db.Text("statue_kaldorn", "Pomnik Erwina Żelaznorękiego.");

            for (int x = 58; x <= 99; x++)
            {
                int edge = 27 + (int)(2 * Math.Sin(x * 0.28));
                SettlementPave(x, 8, 1, edge - 8, "rock_floor");
                for (int y = edge; y <= edge + 2; y++) m.SetG(x, y, "cliff_face");
            }
            SettlementPave(67, 22, 6, 20, "rock_steps", replaceTerrain: true);
            if (!legacy)
            {
                SettlementPave(67, 30, 6, 12);
                SettlementPave(73, 39, 10, 2);
                foreach (int y in new[] { 31, 36, 40 })
                {
                    m.SetF(66, y, "banner");
                    m.SetF(73, y, "lamp_post");
                }
            }
            SettlementPave(81, 24, 17, 6, "cobble", replaceTerrain: true);
            var citadel = SettlementBuilding("castle", 60, 9, 21, 13, "Cytadela Królewska", roof: "slate");
            lv.entries["castle"] = new P2(citadel.door.x, citadel.door.y + 1);
            SettlementBuilding("temple", 83, 13, 14, 11, god: "pansus", roof: "copper");
            m.SetF(91, 26, "tree_gold");
            SettlementBuilding("temple", 43, 12, 12, 11, god: "orillan", roof: "slate");
            SettlementBuilding("barracks", 39, 29, 13, 10);
            SettlementBuilding("smith", 37, 47, 8, 7);
            SettlementBuilding("shop", 64, 51, 12, 8);
            SettlementBuilding("guild", legacy ? 68 : 74, 31, legacy ? 12 : 9, 8);
            SettlementBuilding("alchemist", 100, 24, 10, 7, wall: "wall_wood");
            SettlementBuilding("inn", 85, 49, 12, 8, wall: "wall_wood");
            SettlementBuilding("stable", 59, 78, 11, 8, wall: "wall_wood", side: 3);
            SettlementBuilding("warehouse", 77, 53, 8, 7);
            HouseRow(101, 11, 1, 9, wall: "wall_wood");
            HouseRow(83, 33, 3, 8, wall: "wall_wood");
            HouseRow(102, 47, 1, 9, wall: "wall_wood");
            HouseRow(46, 47, 1, 8);
            HouseRow(40, 74, 2, 8, wall: "wall_wood");
            HouseRow(71, 76, 3, 8, wall: "wall_wood");
            HouseRow(51, 87, 3, 9, wall: "wall_wood", side: 0);
            SettlementWalls(new RectI(32, 7, 81, 54), "wall_stone");
            ScatterFeatures(0.18f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            BuildKaldornAmphitheater();   // część 79: po rozrzuceniu drzew – zastępuje tylko teren w obrysie (losowania bez zmian)
            lv.entries["temple"] = new P2(90, 22);
            SettlementEntries(new P2(65, 45), new P2(2, 43), "Gościniec Ligortu");
        }

        void BuildDurvan(LocationDef d, long seed, bool legacy)
        {
            SettlementGround(d, seed, 124, 98);
            roofStyle = "slate";
            roadTile = "rock_steps";
            MakeCoast();
            SettlementChannel(true, 4, new P2(26, 0), new P2(31, 25), new P2(39, 53), new P2(37, 71), new P2(30, 97));
            SettlementPave(0, 53, 124, 5);
            SettlementPave(10, 44, 4, 44);
            SettlementPave(16, 70, 97, 4);
            SettlementPave(7, 80, 110, 6);
            SettlementPave(64, 29, 5, 59);
            SettlementPave(91, 35, 5, 53);
            SettlementBridge(new P2(26, 55), new P2(52, 55), 5, iron: true);
            SettlementBridge(new P2(26, 73), new P2(46, 73), 3);
            RiverPier(new P2(21, 85), 9, new P2(0, 1), "Port Zachodni", arrival: false);
            RiverPier(new P2(96, 85), 9, new P2(0, 1), "Port Wschodni", arrival: true);
            lv.entries["npc:harbor_master_gunnar"] = new P2(94, 78);
            SettlementPave(60, 86, 10, 9, "cobble", replaceTerrain: true);
            lv.AddObject("special", 65, 92, "statue", true).name = db.Text("statue_durvan", "Pomnik Ostilgara.");
            lv.AddLabel("Molo Ostilgara", 65, 92, "landmark", 65, 90);
            lv.AddLabel("Żelazny Most", 39, 52, "landmark", 39, 55);
            SettlementSquare(new P2(78, 74), "Plac Kupców");

            for (int x = 41; x <= 118; x++)
            {
                int baseY = 26 + (int)(4 * Math.Sin(x * 0.12));
                SettlementPave(x, 7, 1, baseY - 7, "rock_floor");
                for (int y = baseY; y < baseY + 5; y++) m.SetG(x, y, "cliff_face");
            }
            SettlementPave(61, 24, 9, 15, "rock_steps", replaceTerrain: true);
            var castle = SettlementBuilding("castle", 55, 10, 24, 15, "Twierdza Ostilgara", roof: "slate");
            lv.entries["castle"] = new P2(castle.door.x, castle.door.y + 1);
            SettlementBuilding("stable", 81, 12, 13, 9, "Stajnia królewska");
            SettlementBuilding("barracks", 16, 43, 13, 9);
            SettlementBuilding("temple", 47, legacy ? 37 : 35, 12, legacy ? 11 : 10, god: "tigarus", side: legacy ? 2 : 3);
            SettlementBuilding("temple", 72, 38, 13, 11, god: "orillan");
            SettlementBuilding("temple", 46, 59, 13, 10, god: "vinri");
            SettlementBuilding("smith", 51, legacy ? 49 : 46, 10, legacy ? 8 : 7, "Kuźnia Czerwonej Stali", side: 2);
            SettlementBuilding("alchemist", 96, 42, 11, 9);
            SettlementBuilding("inn", 12, 73, 12, 8);
            SettlementBuilding("guild", 77, 53, 12, 10, "Archiwum Galithii");
            SettlementBuilding("shop", 80, 76, 12, 8);
            SettlementBuilding("warehouse", 102, 74, 12, 8, "Dok Królewski", showOnMap: false);
            HouseRow(12, 60, 2, 8, wall: "wall_wood");
            HouseRow(45, 73, 2, 8);
            HouseRow(73, 64, 2, 8);
            HouseRow(97, 57, 2, 8);
            HouseRow(106, 32, 1, 9);
            m.SetF(91, 64, "tree_pine");
            m.SetF(94, 67, "tree_oak");
            m.SetF(90, 67, "bench");
            m.SetF(113, 38, "mine_cart");
            m.SetF(115, 37, "support_beam");
            SettlementWalls(new RectI(7, 34, 112, 52), "wall_stone");
            for (int x = 19; x <= 23; x++) Gate(x, 85);
            for (int x = 59; x <= 70; x++) Gate(x, 85);
            for (int x = 94; x <= 98; x++) Gate(x, 85);
            ScatterFeatures(0.13f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(78, 74), new P2(2, 55), "Trakt górski");
        }

        void BuildKazalfell(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 108, 84);
            roofStyle = "slate";
            SettlementChannel(true, 3, new P2(71, 0), new P2(72, 23), new P2(68, 45), new P2(71, 64), new P2(74, 83));
            SettlementPave(0, 42, 108, 5);
            SettlementPave(15, 23, 52, 4);
            SettlementPave(14, 62, 91, 4);
            SettlementPave(28, 12, 4, 53);
            SettlementPave(51, 20, 4, 62);
            SettlementPave(92, 19, 4, 48);
            SettlementBridge(new P2(60, 44), new P2(79, 44), 5);
            SettlementBridge(new P2(63, 64), new P2(82, 64), 3);
            SettlementSquare(new P2(40, 44), "Popielny Targ");
            SettlementPave(28, 15, 36, 21, "rock_floor");
            SettlementPave(40, 26, 12, 12);
            for (int y = 5; y < 19; y++)
                for (int x = 11; x < 66; x++)
                    if (y < 12 + (int)(4 * Math.Sin(x * 0.22)) && m.GId(x, y) != "cobble")
                        m.SetF(x, y, "basalt_wall");
            SettlementBuilding("temple", 32, 18, 10, 9, god: "buaan", roof: "slate");
            SettlementBuilding("temple", 44, 16, 10, 9, god: "pansus", roof: "slate");
            SettlementBuilding("temple", 55, 20, 10, 9, god: "tigarus", roof: "slate");
            lv.AddLabel("Krąg Trzech Świątyń", 46, 31, "landmark", 46, 31);
            SettlementBuilding("inn", 18, 30, 13, 9, "Karczma „Pod Pękniętym Kowadłem”", roof: "slate");
            SettlementBuilding("shop", 36, 32, 11, 7, roof: "slate");
            SettlementBuilding("jail", 14, 48, 11, 9, roof: "slate");
            SettlementBuilding("smith", 44, 51, 13, 9, "Wielka Kuźnia „Gardziel”", roof: "slate");
            SettlementBuilding("guild", 81, 26, 14, 10, "Gildia Alchemików", roof: "slate");
            SettlementBuilding("alchemist", 80, 47, 10, 8, roof: "slate");
            SettlementBuilding("warehouse", 97, 28, 8, 8, roof: "slate");
            SettlementBuilding("warehouse", 98, 47, 7, 7, roof: "slate");
            HouseRow(16, 17, 1, 8, roof: "slate");
            HouseRow(28, 52, 2, 8, roof: "slate");
            HouseRow(54, 32, 1, 8, roof: "slate");
            HouseRow(59, 53, 1, 8, roof: "slate");
            HouseRow(56, 69, 1, 8, roof: "slate");
            for (int y = 70; y <= 80; y += 4)
            {
                SettlementPave(15, y, 29, 2, "farmland");
                for (int x = 16; x <= 42; x += 2) m.SetF(x, y, "crops");
            }
            SettlementWalls(new RectI(8, 12, 98, 54), "wall_stone");
            ScatterFeatures(0.15f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(40, 45), new P2(2, 44), "Droga z Veymark");
        }

        void BuildLuminousGarden()
        {
            SettlementPave(69, 58, 16, 12);
            SettlementPave(72, 55, 3, 5);
            SettlementPave(77, 68, 15, 3);

            foreach (int x in new[] { 71, 79 })
                foreach (int y in new[] { 59, 66 })
                {
                    SettlementPave(x, y, 5, 3, "grass_lush");
                    m.SetF(x, y + 1, "tree_birch");
                    m.SetF(x + 4, y + 1, "tree_gold");
                    m.SetF(x + 1, y, "hedge");
                    m.SetF(x + 3, y, "hedge");
                    m.SetF(x + 2, y, "flowers_red");
                    m.SetF(x, y + 2, "flowers_yellow");
                    m.SetF(x + 1, y + 2, "flowers_blue");
                    m.SetF(x + 2, y + 1, "flowers_yellow");
                    m.SetF(x + 3, y + 2, "flowers_red");
                    m.SetF(x + 4, y + 2, "flowers_blue");
                }
            foreach (int x in new[] { 70, 84 })
                foreach (int y in new[] { 59, 68 })
                {
                    SettlementPave(x, y, 1, 1, "grass_lush");
                    m.SetF(x, y, "tree_willow");
                }
            foreach (int x in new[] { 73, 81 })
            {
                SettlementPave(x - 1, 63, 3, 2, "fountain_base");
                m.SetF(x, 64, "garden_fountain");
            }
            foreach (int x in new[] { 70, 76, 78, 84 })
            {
                m.SetF(x, 62, "garden_lamp");
                m.SetF(x, 65, "bench");
            }
            lv.AddLabel("Świetlisty Ogród", 77, 60, "landmark", 77, 64);
        }

        void BuildBlizniaczeSkaly(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 88, 68);
            roadTile = "rock_steps";

            void Spire(int cx, int crown, int width, int foot, double phase)
            {
                for (int x = cx - width; x <= cx + width; x++)
                {
                    double dx = (x - cx) / (double)width;
                    int top = crown + (int)(14 * dx * dx + 2.5 * Math.Sin(x * 0.52 + phase));
                    int bottom = foot - (int)(8 * dx * dx + 2 * Math.Sin(x * 0.44 + phase));
                    int shoulder = top + 4 + (int)(2 * Math.Cos(x * 0.33 + phase));
                    for (int y = top; y <= bottom + 2; y++)
                        m.SetG(x, y, y > bottom ? "overhang_shade" : y <= shoulder ? "spire_crown" : "spire_face");
                }
            }
            Spire(25, 10, 16, 50, 0);
            Spire(64, 7, 17, 51, 1.8);
            for (int y = 20; y <= 52; y++)
            {
                double center = 44 + Math.Sin(y * 0.22);
                double radius = 5.8 * Math.Sin(Math.PI * (y - 20) / 32);
                for (int x = 38; x <= 50; x++)
                {
                    double edge = radius - Math.Abs(x - center);
                    if (m.G(x, y).walk && edge > 0.5)
                        m.SetG(x, y, edge > 2.6 ? "chasm" : edge > 1.4 ? "chasm_slope" : "chasm_face");
                }
            }

            SettlementPave(12, 32, 27, 7, "cave_floor", replaceTerrain: true);
            SettlementPave(50, 31, 27, 8, "cave_floor", replaceTerrain: true);
            SettlementPave(14, 34, 24, 3);
            SettlementPave(51, 34, 25, 3);
            SettlementPave(23, 37, 3, 10, "rock_steps", replaceTerrain: true);
            SettlementPave(23, 45, 11, 3, "rock_floor", replaceTerrain: true);
            SettlementPave(31, 46, 3, 9, "rock_steps", replaceTerrain: true);
            SettlementPave(31, 54, 3, 14, "dirt_road");
            SettlementPave(18, 55, 20, 5, "dirt_road");
            for (int y = 34; y <= 36; y++)
                for (int x = 38; x <= 50; x++)
                {
                    SettlementPave(x, y, 1, 1, "bridge_east", replaceTerrain: true);
                    if (y is 34 or 36) m.SetF(x, y, "rope_rail_east");
                }

            const string rock = "mountain_wall";
            SettlementBuilding("inn", 14, 23, 10, 9, BuildingLabel("inn"), wall: rock, floor: "cave_floor", carved: true);
            SettlementBuilding("smith", 27, 24, 10, 8, wall: rock, floor: "stone_floor", carved: true);
            SettlementBuilding("temple", 54, 20, 12, 11, god: "pansus", wall: rock, carved: true);
            SettlementBuilding("shop", 68, 23, 9, 8, wall: rock, floor: "cave_floor", carved: true);
            SettlementBuilding("house", 14, 39, 7, 6, wall: rock, floor: "cave_floor", side: 0, carved: true);
            SettlementBuilding("jail", 28, 39, 10, 6, wall: rock, floor: "cave_floor", side: 0, carved: true);
            SettlementBuilding("house", 53, 39, 7, 7, wall: rock, floor: "cave_floor", side: 0, carved: true);
            SettlementBuilding("warehouse", 64, 39, 10, 8, wall: rock, floor: "cave_floor", side: 0, carved: true);
            SettlementBuilding("stable", 19, 53, 10, 7, wall: "wall_wood", side: 1);
            foreach (int x in new[] { 15, 26, 36, 52, 66, 76 }) m.SetF(x, 36, "brazier");
            lv.AddObject("notice", 63, 35, "notice_board", true).name = "Tablica ogłoszeń";
            lv.AddLabel("Korzenny Most", 44, 32, "landmark", 44, 35);
            lv.entries["plaza"] = new P2(60, 35);
            ScatterFeatures(biome.featureDensity, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(32, 54), new P2(32, 64), "Ścieżka przez Wilcze Bory");
        }

        void BuildAshdath(LocationDef d, long seed)
        {
            SettlementGround(d, seed, 70, 54);
            int cx = 34, cy = 24;
            for (int y = 12; y <= 36; y++)
                for (int x = 16; x <= 52; x++)
                {
                    double dx = (x - cx) / 17.0, dy = (y - cy) / 11.0;
                    double distance = dx * dx + dy * dy + (U.Noise(seed, x * 0.25f, y * 0.25f) - 0.5f) * 0.22f;
                    if (distance > 1) continue;
                    string ground = distance < 0.36 ? "water_deep"
                        : distance < 0.64 ? "water_shallow" : distance < 0.78 ? "mud" : "grass_lush";
                    m.SetG(x, y, ground);
                    if (distance >= 0.79 && (x + 2 * y) % 6 == 0) m.SetF(x, y, "tree_palm");
                    else if (distance is >= 0.62 and < 0.75 && (x + y) % 4 == 0) m.SetF(x, y, "reeds");
                }
            roadTile = "dirt_road";
            SettlementPave(0, 37, 70, 4, roadTile);
            SettlementPave(13, 16, 3, 22, roadTile);
            SettlementPave(52, 15, 3, 24, roadTile);
            SettlementPave(32, 33, 5, 6, roadTile);
            SettlementSquare(new P2(34, 40), "Rynek", well: false);
            RiverPier(new P2(34, 34), 4, new P2(0, -1), "Ujęcie wody", arrival: false);
            const string adobe = "wall_sandstone", floor = "sandstone_floor";
            SettlementBuilding("inn", 8, 26, 11, 8, BuildingLabel("inn"), wall: adobe, floor: floor);
            SettlementBuilding("shop", 44, 42, 9, 7, wall: adobe, floor: floor, side: 0);
            SettlementBuilding("temple", 53, 22, 11, 9, god: "buaan", wall: adobe);
            SettlementBuilding("jail", 59, 41, 8, 7, wall: adobe, floor: floor, side: 0);
            SettlementBuilding("house", 5, 13, 7, 7, wall: adobe, floor: floor, side: 1);
            SettlementBuilding("house", 55, 10, 8, 7, wall: adobe, floor: floor, side: 3);
            SettlementBuilding("house", 16, 43, 7, 7, wall: adobe, floor: floor, side: 0);
            for (int x = 24; x < 43; x += 5) m.SetF(x, 46, "tent");
            foreach (int x in new[] { 23, 27, 31, 37, 42, 46 })
                if (!m.G(x, 33).water && !m.HasF(x, 33)) m.SetF(x, 33, "ruin_pillar");
            ScatterFeatures(0.12f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y) && m.GId(x, y) != "grass_lush");
            SettlementEntries(new P2(34, 39), new P2(2, 38), "Trakt karawan");
        }

        void BuildVeymark(LocationDef d, long seed, bool legacy)
        {
            SettlementGround(d, seed, 76, 60);
            SettlementChannel(true, 5, new P2(41, 0), new P2(38, 19), new P2(39, 32), new P2(42, 48), new P2(45, 59));
            SettlementPave(0, 29, m.w, 7);
            SettlementPave(30, 28, 19, 9, "bridge_stone", replaceTerrain: true);
            for (int x = 30; x < 49; x++)
                foreach (int y in new[] { 28, 36 }) m.SetF(x, y, legacy ? "wall_stone" : "bridge_rail_east");
            foreach (int x in new[] { 30, 48 })
                foreach (int y in new[] { 29, 35 }) m.SetF(x, y, "brazier");
            SettlementPave(12, 16, 4, legacy ? 33 : 23);
            SettlementPave(59, 16, 4, 33);
            SettlementSquare(new P2(20, 33), "Rynek");
            SettlementBuilding("inn", 12, 19, 11, 8, BuildingLabel("inn"));
            SettlementBuilding("smith", 18, 39, 9, 7, side: 0);
            SettlementBuilding("barracks", 50, 19, 11, 8, roof: "slate");
            SettlementBuilding("house", 52, 40, 7, 7, side: 0);
            SettlementBuilding("warehouse", 64, 20, 7, 7, side: 2);
            if (!legacy)
            {
                SettlementBuilding("house", 10, 39, 6, 7, side: 0);
                SettlementBuilding("house", 64, 38, 8, 8, side: 3);
            }
            SettlementWalls(new RectI(8, 14, 22, 37), "wall_stone");
            SettlementWalls(new RectI(49, 14, 24, 37), "wall_stone");
            lv.AddLabel("Szeroki Most", 39, 27, "landmark", 39, 32);
            ScatterFeatures(0.12f, (x, y) => m.zone[m.I(x, y)] == 0 && FreeOutside(x, y));
            SettlementEntries(new P2(20, 32), new P2(2, 32), "Trakt z Graven");
        }
    }
}
