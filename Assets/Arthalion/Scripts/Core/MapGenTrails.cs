using System;

namespace Arthalion
{
    public partial class MapGenerator
    {
        void PlaceQuestTrails(string location)
        {
            if (location != "smocze_lasy" && location != "hebanowe_moczary") return;
            int centerY = lv.entries["start"].y;
            if (location == "smocze_lasy")
            {
                AddQuestTrail("creek", centerY - 17, 8600, "Strumień", "Rozdwojony pień", "Wiadro przy strumieniu", "trail_bucket", "tree_dead");
                AddQuestTrail("ridge", centerY, 8601, "Grzbiet drwali", "Głaz u podnóża grzbietu", "Wiązka drewna", "trail_wood", "boulder");
                AddQuestTrail("berries", centerY + 17, 8602, "Jagodnik", "Połamany pień przy jagodniku", "Koszyk przy jagodniku", "trail_basket", "tree_dead");
                LayQuestTrail(new P2(8, centerY - 17), new P2(8, centerY + 17), "leaf_litter");
            }
            else
            {
                AddQuestTrail("peat", centerY - 9, 8600, "Suchy grzbiet", "Martwa olcha", "Skład torfu", "trail_peat", "tree_dead");
                LayQuestTrail(new P2(8, centerY), new P2(8, centerY - 9), "peat");
            }

            LayQuestTrail(lv.entries["start"], new P2(8, centerY), location == "smocze_lasy" ? "leaf_litter" : "peat");
            if (location == "hebanowe_moczary") EnsureTorfunHunt();
        }

        void AddQuestTrail(string id, int y, int guardId, string name, string startName, string destination, string sprite, string startFeature)
        {
            bool swamp = id == "peat";
            bool creek = id == "creek";
            string main = swamp ? "peat" : id == "ridge" ? "rock_floor" : "leaf_litter";
            string bypass = swamp ? "dry_grass" : creek ? "sand" : id == "berries" ? "rock_floor" : "moss";
            string cover = swamp ? "tree_ebony" : id == "berries" ? "boulder" : "tree_jungle";
            var start = new P2(13, y);
            var end = new P2(34, y);
            var area = new RectI(11, y - 6, 26, 14);
            lv.spawns.RemoveAll(s => s.id < 8000 && area.Contains(s.x, s.y));

            if (creek)
                for (int dy = -7; dy <= 8; dy++)
                    for (int x = 29; x <= 30; x++)
                        PaintTrailTile(new P2(x, y + dy), "water_shallow");

            LayQuestTrail(new P2(8, y), end, main);
            for (int x = 18; x <= 27; x++)
            {
                var p = new P2(x, y + 2 + x % 2);
                if (lv.ObjectAt(p.x, p.y) != null) continue;
                m.SetG(p.x, p.y, main);
                m.SetF(p.x, p.y, cover);
            }
            LayQuestTrail(start, new P2(17, y + 5), bypass);
            LayQuestTrail(new P2(17, y + 5), new P2(30, y + 5), bypass);
            LayQuestTrail(new P2(30, y + 5), end, bypass);
            // Wąskie przejścia pozostają chodliwe także przy zwykłym ruchu po skosie.
            PaintTrailTile(start, main);
            if (lv.ObjectAt(start.x, start.y - 1) == null) m.SetF(start.x, start.y - 1, startFeature);
            if (creek)
            {
                for (int x = 29; x <= 30; x++)
                {
                    PaintTrailTile(new P2(x, y), "bridge");
                    PaintTrailTile(new P2(x, y + 5), "sand");
                }
            }

            var guard = new P2(23, y);
            while (lv.ObjectAt(guard.x, guard.y)?.blocks == true) guard.x++;
            PaintTrailTile(guard, main);
            lv.spawns.Add(new SpawnPoint { id = guardId, monster = swamp ? "torfun" : "zmijorosl", x = guard.x, y = guard.y, restoreMissing = true });

            // Punkt docelowy zawsze stoi na dojściu, obok ewentualnej rośliny lub innego starszego obiektu.
            while (lv.ObjectAt(end.x, end.y) != null) end.x++;
            area.w = Math.Max(area.w, end.x + 2 - area.x);
            LayQuestTrail(new P2(34, y), end, main);
            var target = lv.AddObject("trail_end", end.x, end.y, sprite);
            target.name = destination;
            var trail = new QuestTrail
            {
                id = id, name = name, startName = startName, start = start, end = target, area = area, guardId = guardId,
                quest = swamp ? "sq_torfun" : "sq_zmijorosl", stage = swamp ? "hunt" : "kill",
                hintFlag = swamp ? "torfun_route" : null,
                flag = swamp ? "torfun_track_checked" : "zmij_trail_" + id,
                clearedFlag = swamp ? null : "zmij_cleared_" + id
            };
            lv.questTrails.Add(trail);
            lv.AddLabel(startName, start.x, start.y - 1, "landmark", start.x, start.y);
            lv.AddLabel(destination, end.x, end.y, "landmark", end.x, end.y);
            lv.labels[lv.labels.Count - 1].cond = "queststarted:" + trail.quest;
            lv.labels[lv.labels.Count - 2].cond = "queststarted:" + trail.quest;
        }

        void EnsureTorfunHunt()
        {
            int count = lv.spawns.FindAll(s => s.monster == "torfun").Count;
            if (count >= 3) return;
            var start = lv.entries["start"];
            var reachable = ReachableFrom(lv, start);
            for (int y = start.y + 2; y < m.h - 2 && count < 3; y++)
                for (int x = 15; x < m.w - 2 && count < 3; x++)
                {
                    if (!reachable[m.I(x, y)] || !m.TileWalkable(x, y) || m.G(x, y).water || lv.ObjectAt(x, y) != null
                        || lv.spawns.Exists(s => P2.Cheb(new P2(s.x, s.y), new P2(x, y)) < 5)) continue;
                    lv.spawns.Add(new SpawnPoint { id = 8610 + count, monster = "torfun", x = x, y = y, restoreMissing = true });
                    count++;
                }
        }

        void LayQuestTrail(P2 from, P2 to, string tile)
        {
            PaintTrailTile(from, tile);
            foreach (var p in U.Line(from, to))
            {
                PaintTrailTile(p, tile);
                PaintTrailTile(new P2(p.x, p.y + 1), tile);
            }
        }

        void PaintTrailTile(P2 p, string tile)
        {
            if (!m.In(p) || lv.ObjectAt(p.x, p.y)?.blocks == true) return;
            m.SetG(p.x, p.y, tile);
            m.SetF(p.x, p.y, null);
        }
    }
}
