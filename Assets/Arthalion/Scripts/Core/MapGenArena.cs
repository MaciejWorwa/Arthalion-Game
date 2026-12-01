// Arthalion RPG - Amfiteatr w Kaldornie (część 79): mapa wnętrza (osobna lokacja amfiteatr_kaldorn) i bryła amfiteatru
// w zachodniej części Kaldornu, na zachodnim brzegu rzeki przy Gościńcu Ligortu (wiki: „W zachodniej części miasta stoi wielki
// Amfiteatr… z jasnego kamienia, zdobiony płaskorzeźbami”).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class MapGenerator
    {
        public const string ArenaLocationId = "amfiteatr_kaldorn";

        static double Ell(int x, int y, P2 c, double a, double b)
        {
            double dx = (x - c.x) / a, dy = (y - c.y) / b;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // ================================================================= Kaldorn: bryła amfiteatru
        static readonly P2 KaldornArenaCenter = new P2(11, 27);
        const double KaldornArenaA = 8.8, KaldornArenaB = 7.8;

        /// <summary>Owalna bryła z jasnego kamienia na zachodnim brzegu: mur z arkadami od strony gościńca, trybuny i piasek w środku,
        /// brama od południa (obiekt dokłada AddKaldornAmphitheaterGate na samym końcu generowania – identyfikatory obiektów
        /// w zapisach się nie zmieniają). Wywoływane po rozrzuceniu drzew, więc zastępuje tylko teren w obrysie.</summary>
        void BuildKaldornAmphitheater()
        {
            var c = KaldornArenaCenter;
            int gateY = -1;
            for (int y = c.y - 10; y <= c.y + 10; y++)
                for (int x = c.x - 11; x <= c.x + 11; x++)
                {
                    if (!m.In(x, y) || m.G(x, y).water) continue;
                    double d = Ell(x, y, c, KaldornArenaA, KaldornArenaB);
                    if (d > 1.13) continue;
                    m.zone[m.I(x, y)] = 1;
                    if (d > 0.99) { m.SetG(x, y, "cobble"); m.SetF(x, y, null); continue; }   // bruk wokół murów
                    if (d > 0.86)
                    {
                        m.SetG(x, y, "stone_floor");
                        // od strony gościńca arkady – co drugie przęsło to otwarte okno w murze
                        bool south = y > c.y + 1;
                        m.SetF(x, y, south && (x % 2 == 0) ? "wall_stone_window" : "wall_stone");
                        if (x == c.x && y > gateY) gateY = y;
                        continue;
                    }
                    if (d > 0.52) { m.SetG(x, y, "rock_steps"); m.SetF(x, y, (int)Math.Floor(d * 14) % 2 == 0 && x != c.x ? "bench" : null); continue; }
                    m.SetG(x, y, "sand");
                    m.SetF(x, y, d > 0.39 ? "fence" : null);
                }
            if (gateY < 0) return;
            m.SetF(c.x, gateY, null);
            lv.marks["arena_gate"] = new P2(c.x, gateY);
            lv.entries["amphitheater"] = new P2(c.x, gateY + 1);
            // brukowany dojazd od bramy do Gościńca Ligortu
            for (int y = gateY + 1; y <= 41; y++)
                for (int x = c.x - 1; x <= c.x + 1; x++)
                    if (m.In(x, y) && m.G(x, y).walk && !m.G(x, y).water) { m.SetG(x, y, "cobble"); m.SetF(x, y, null); m.zone[m.I(x, y)] = 1; }
            m.SetF(c.x - 2, gateY + 1, "banner");
            m.SetF(c.x + 2, gateY + 1, "banner");
            lv.AddLabel("Amfiteatr", c.x, c.y, "landmark", c.x, gateY);
        }

        /// <summary>Brama Amfiteatru – przejście do osobnej lokacji. Dokładana jako ostatni obiekt mapy Kaldornu.</summary>
        void AddKaldornAmphitheaterGate()
        {
            if (!lv.marks.TryGetValue("arena_gate", out var g)) return;
            var o = lv.AddObject("exit", g.x, g.y, "arena_gate", true, true);
            o.name = "Brama Amfiteatru";
            o.data = ArenaLocationId;
            o.data2 = "start";
        }

        // ================================================================= wnętrze Amfiteatru
        public static readonly P2 ArenaCenterPoint = new P2(24, 17);
        const double ArenaOuterA = 22.5, ArenaOuterB = 15.5, ArenaFenceA = 13.5, ArenaFenceB = 8.3;

        /// <summary>Wnętrze Amfiteatru: owalny piasek za drewnianymi szrankami z czterema kamiennymi słupami (osłona przed strzałami),
        /// trybuny z ławami, loża królewska od wschodu, od północy Brama Bestii, od południa tunel Bramy Żywota i przedsionek
        /// z Mistrzem Igrzysk, cyrulikiem i wyjściem do Kaldornu.</summary>
        Level GenerateAmphitheater(long seed)
        {
            const int width = 48, height = 42;
            Init(width, height, seed, "plains");
            lv.settlement = true;
            var c = ArenaCenterPoint;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    m.variant[m.I(x, y)] = (byte)rng.Next(4);
                    m.zone[m.I(x, y)] = 1;
                    double d = Ell(x, y, c, ArenaOuterA, ArenaOuterB), di = Ell(x, y, c, ArenaFenceA, ArenaFenceB);
                    if (d > 0.93) { m.SetG(x, y, "stone_floor"); m.SetF(x, y, "wall_stone"); continue; }
                    if (di > 1.06)
                    {
                        m.SetG(x, y, "rock_steps");
                        bool aisle = x == c.x || y == c.y || Math.Abs(x - c.x) == 12;
                        m.SetF(x, y, !aisle && (int)Math.Floor(d * 16) % 2 == 0 ? "bench" : null);
                        continue;
                    }
                    m.SetG(x, y, "sand");
                    m.SetF(x, y, di > 0.94 ? "fence" : null);
                }
            // kamienne słupy na piasku – osłona przed strzałami i czarami
            foreach (var p in new[] { new P2(16, 14), new P2(32, 14), new P2(16, 20), new P2(32, 20) }) m.SetF(p.x, p.y, "wall_stone");
            // koksowniki przy szrankach (światło wieczorem)
            foreach (var p in new[] { new P2(11, 12), new P2(37, 12), new P2(11, 22), new P2(37, 22) }) { m.SetG(p.x, p.y, "stone_floor"); m.SetF(p.x, p.y, "brazier"); }

            // przedsionek pod trybunami (Mistrz Igrzysk, cyrulik, wyjście do miasta)
            for (int y = 33; y <= 39; y++)
                for (int x = 15; x <= 33; x++) { m.SetG(x, y, "temple_floor"); m.SetF(x, y, null); }
            // tunel Bramy Żywota: z przedsionka do szranków
            for (int y = 26; y <= 32; y++)
            {
                for (int x = 23; x <= 25; x++) { m.SetG(x, y, "stone_floor"); m.SetF(x, y, null); }
                m.SetF(22, y, "wall_stone"); m.SetF(26, y, "wall_stone");
            }
            var gate = lv.AddObject("special", 24, 25, "door_bars", true, false);
            gate.name = "Krata Bramy Żywota"; gate.data = "arena_portcullis";
            m.SetF(24, 25, null); m.SetG(24, 25, "stone_floor");
            // przejścia z przedsionka na trybuny
            foreach (int x in new[] { 17, 18, 30, 31 })
                for (int y = 29; y <= 32; y++) { if (m.GId(x, y) == "sand") continue; m.SetG(x, y, "stone_floor"); m.SetF(x, y, null); }
            // Brama Bestii od północy (za kratą – nieosiągalny korytarz z klatkami)
            for (int y = 2; y <= 8; y++)
            {
                for (int x = 23; x <= 25; x++) { m.SetG(x, y, "stone_floor"); m.SetF(x, y, null); }
                m.SetF(22, y, "wall_stone"); m.SetF(26, y, "wall_stone");
            }
            m.SetF(24, 3, "brazier");
            var beasts = lv.AddObject("special", 24, 9, "door_bars", true, false);
            beasts.name = "Brama Bestii"; beasts.data = "arena_beastgate";
            m.SetF(24, 9, null); m.SetG(24, 9, "stone_floor");
            // loża królewska od wschodu
            for (int y = 14; y <= 20; y++)
                for (int x = 40; x <= 43; x++) { m.SetG(x, y, "carpet"); m.SetF(x, y, null); }
            m.SetF(43, 17, "throne");
            m.SetF(42, 14, "banner"); m.SetF(42, 20, "banner");
            // przedsionek: stojaki z bronią, sztandary, księga zwycięzców
            m.SetF(15, 33, "weapon_rack"); m.SetF(15, 35, "weapon_rack"); m.SetF(33, 33, "weapon_rack");
            m.SetF(20, 33, "banner"); m.SetF(28, 33, "banner");
            m.SetF(16, 39, "bench"); m.SetF(17, 39, "bench"); m.SetF(31, 39, "bench"); m.SetF(32, 39, "bench");
            m.SetF(26, 36, "table");
            var book = lv.AddObject("special", 22, 36, "lectern", true, false);
            book.name = "Księga zwycięzców"; book.data = "arena_book";
            // wyjście do Kaldornu: otwarta brama w południowym murze przedsionka, na skraju mapy
            for (int y = 40; y <= 41; y++) { m.SetF(24, y, null); m.SetG(24, y, "temple_floor"); }
            var exit = lv.AddObject("exit", 24, 41, "door_stone_open", false, false);
            exit.name = "Wyjście do Kaldornu"; exit.data = "kaldorn"; exit.data2 = "amphitheater";

            lv.entries["start"] = new P2(24, 39);
            lv.entries["edge"] = lv.entries["start"];
            lv.marks["arena_player"] = new P2(24, 23);
            lv.marks["arena_contest_player"] = new P2(22, 23);
            lv.marks["arena_rival_1"] = new P2(26, 23);
            lv.marks["arena_rival_2"] = new P2(18, 23);
            lv.marks["arena_rival_3"] = new P2(30, 23);
            lv.marks["arena_foe"] = new P2(24, 11);
            lv.marks["arena_after"] = new P2(24, 36);
            lv.marks["kennel"] = new P2(18, 37);
            lv.marks["boar_row"] = new P2(24, 16);
            lv.marks["magic_row"] = new P2(24, 13);

            lv.AddLabel("Piasek areny", c.x, c.y, "landmark");
            lv.AddLabel("Przedsionek", 24, 37, "landmark");
            lv.AddLabel("Brama Bestii", 24, 6, "landmark", 24, 9);
            lv.AddLabel("Loża królewska", 41, 17, "landmark");
            lv.AddLabel("Trybuny", 9, 17, "landmark");

            AddNpc("trainer", new P2(24, 35), "human", Game.ArenaMasterId);
            AddNpc("herbalist", new P2(29, 36), "human", Game.ArenaMedicId);
            AddNpc("guard", new P2(17, 38), "human");
            AddNpc("guard", new P2(31, 38), "human");
            // widzowie na trybunach
            var seats = new List<P2>();
            for (int y = 1; y < height - 1; y++)
                for (int x = 1; x < width - 1; x++)
                    if (m.GId(x, y) == "rock_steps" && m.feature[m.I(x, y)] != 0 && m.F(x, y).id == "bench") seats.Add(new P2(x, y));
            for (int i = 0; i < 18 && seats.Count > 0; i++)
            {
                var s = seats[rng.Next(seats.Count)];
                seats.Remove(s);
                AddNpc("spectator", s);
            }
            // na Festiwal Łowiecki przychodzi więcej widzów (Game.ApplyArena)
            for (int i = 0; i < 12 && seats.Count > 0; i++)
            {
                var s = seats[rng.Next(seats.Count)];
                seats.Remove(s);
                lv.marks["fest_crowd" + i] = s;
            }
            return lv;
        }
    }
}
