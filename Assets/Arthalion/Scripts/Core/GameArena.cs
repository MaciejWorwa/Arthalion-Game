// Arthalion RPG - Amfiteatr w Kaldornie (część 79): osobna lokacja bez węzła na mapie świata, do której prowadzi brama w zachodniej
// części miasta. U Mistrza Igrzysk zapisuje się na dziesięć kolejnych walk (wpisowe; wygrana oddaje je podwójnie i daje PD –
// wypłaca je Mistrz). Ludzie poddają się, gdy stracą większość sił, bestie walczą do końca, a gracz przegrywa, gdy zdrowie spadnie
// do 1 PZ – nikt tu nie ginie. Przeciwnicy rosną z poziomem postaci (ArenaScaled), nie trafiają do bestiariusza, nie zostawiają
// łupów ani PD. W czasie Festiwalu Łowieckiego dochodzą trzy zawody (raz na festiwal każde): łucznicze, turniej rycerski
// i Próba Żywiołów.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Jedna walka z drabinki Amfiteatru.</summary>
    public class ArenaTier
    {
        public int n;                // 1–10
        public string name;          // nazwa walki
        public string[] foes;        // przeciwnicy (id istot; powtórzenie = kilka sztuk)
        public int baseLevel;        // najniższy poziom przeciwników
        public int offset;           // poziom = max(bazowy, poziom postaci + przesunięcie)
        public int stake;            // wpisowe przy poziomie bazowym
        public int baseXp;           // PD za pierwszą wygraną przy poziomie bazowym
        public int yieldPct;         // ludzie poddają się przy tylu % zdrowia (0 – walka do końca)
        public int rep;              // reputacja Ligortu za pierwszą wygraną
        public string intro;         // zapowiedź herolda
        public string blurb;         // opis w oknie zapisów
        public string hint;          // rada Mistrza Igrzysk (po pierwszej porażce)
    }

    /// <summary>Zawody Festiwalu Łowieckiego.</summary>
    public class ArenaContest
    {
        public string id, name, blurb, rules, trophy;
        public int fee, prize1, prize2, rep;
    }

    public partial class Game
    {
        public const string ArenaLocation = "amfiteatr_kaldorn", ArenaMasterId = "arena_master", ArenaMedicId = "arena_medic",
            ArenaFestival = "festiwal_lowiecki", ArenaChampionMedal = "arena_champion_medal";
        /// <summary>Na piasek wychodzi się z co najmniej połową zdrowia (inaczej cyrulik nie wypuści).</summary>
        public const float ArenaMinStartFraction = 0.5f;
        /// <summary>Herezja za czary bez Znamienia na oczach trybun: raz na walkę (przy Próbie Żywiołów więcej).</summary>
        public const int ArenaHeresy = 15, ArenaMagicHeresy = 25;
        public const int ArenaArcheryRounds = 36, ArenaMagicRounds = 36, ArenaTourneyRounds = 3;
        const int ArenaXpCap = 1000;

        public static readonly ArenaTier[] ArenaTiers =
        {
            new ArenaTier { n = 1, name = "Bójka z Podgrodzia", foes = new[] { "arena_brawler" }, baseLevel = 2, offset = -3, stake = 20, baseXp = 20, yieldPct = 30,
                intro = "Z Podgrodzia, postrach trzech karczm – Bartold Kij!",
                blurb = "Na rozgrzewkę: rębajło z karczm Podgrodzia. Wali pałką na odlew – rzadko trafia, ale mocno.",
                hint = "Bartold bierze szeroki zamach i bije z całej siły. Nie daj się trafić, kiedy się zamierza. Gdy osłabnie, sam rzuci pałkę." },
            new ArenaTier { n = 2, name = "Wataha z Wilczych Borów", foes = new[] { "arena_wolf_alpha", "arena_wolf", "arena_wolf" }, baseLevel = 3, offset = -5, stake = 35, baseXp = 45,
                intro = "Prosto z Wilczych Borów – wataha z siwym basiorem!",
                blurb = "Trzy wilki złapane na Festiwal: dwa młode i siwy basior. Wataha otacza i gryzie z boków.",
                hint = "Wilki atakują stadem. Nie daj się otoczyć: stań plecami do szranków albo za kamiennym słupem. Basior prowadzi watahę – kiedy padnie, reszcie odechciewa się walki." },
            new ArenaTier { n = 3, name = "Sieć i tarcza", foes = new[] { "arena_retiarius", "arena_murmillo" }, baseLevel = 5, offset = -1, stake = 55, baseXp = 75, yieldPct = 30,
                intro = "Bracia Wręgowie! Jarost Sieciarz i Dobran Tarczownik!",
                blurb = "Para zawodowych gladiatorów: Jarost z siecią i trójzębem, Dobran z ciężką tarczą.",
                hint = "Jarost zarzuca sieć, a Dobran wtedy podchodzi i bije tarczą. Jarost jest szybki, ale łatwo go zranić – zajmij się nim pierwszy. Zza słupa siecią cię nie trafi." },
            new ArenaTier { n = 4, name = "Stary Grzmot", foes = new[] { "arena_bear" }, baseLevel = 6, offset = -2, stake = 80, baseXp = 115,
                intro = "Postrach Bezkresnej Puszczy, pogromca śmiałków – Stary Grzmot!",
                blurb = "Niedźwiedź, ulubieniec trybun. Szarpie pazurami do krwi, a jego ryk odbiera odwagę.",
                hint = "Z Grzmotem nie wymienia się ciosów – jest silniejszy od ciebie. Uderz i odskocz, spowolnij go albo unieruchom. Kiedy zostanie mu niewiele sił, wpada w szał: wtedy trzymaj go na dystans." },
            new ArenaTier { n = 5, name = "Strzała z Zielonej Grani", foes = new[] { "arena_archer" }, baseLevel = 7, offset = 0, stake = 110, baseXp = 155, yieldPct = 30, rep = 1,
                intro = "Z Zielonej Grani, szybsza od wiatru – Faelith Wiatrogon!",
                blurb = "Elfka z łukiem. Nie pozwala się dogonić: strzela, odskakuje i znów strzela.",
                hint = "Na otwartym piasku Faelith cię wystrzela. Idź od słupa do słupa, żeby nie miała czystego strzału. Gdy już jesteś przy niej, nie odpuszczaj – łuk albo czar też się przydadzą." },
            new ArenaTier { n = 6, name = "Królowa Kokonów", foes = new[] { "arena_spider_queen" }, baseLevel = 8, offset = -2, stake = 150, baseXp = 210,
                intro = "Z jaskiń pod Wilczymi Borami – Królowa Kokonów!",
                blurb = "Olbrzymia pajęczyca, większa niż koń. Pluje jadem, oplata siecią i wypuszcza swoje młode.",
                hint = "Weź odtrutkę – jej jad zbiera się w ranach. Młode padają od jednego, dwóch ciosów, a ciosy obszarowe kładą je gromadą. W sieci nie da się chodzić, ale da się walczyć." },
            new ArenaTier { n = 7, name = "Mchobrody", foes = new[] { "arena_troll" }, baseLevel = 9, offset = -1, stake = 200, baseXp = 270,
                intro = "Złowiony przez nagonkę Festiwalu – troll leśny Mchobrody!",
                blurb = "Troll leśny. Ciska kamieniami i tupie, a rany zarastają mu w oczach.",
                hint = "Troll leczy się bez przerwy – chyba że płonie. Olej ognisty na broń, płomienny czar, ognista bomba: póki ogień go trawi, rany się nie zamkną." },
            new ArenaTier { n = 8, name = "Rycerz z Akademii", foes = new[] { "arena_knight" }, baseLevel = 11, offset = 1, stake = 260, baseXp = 340, yieldPct = 20, rep = 1,
                intro = "Mistrz szermierki Akademii Rycerskiej – Ser Otmar!",
                blurb = "Nauczyciel szermierki w pełnej płycie, z tarczą i szarżą, która zwala z nóg.",
                hint = "Ostrza ześlizgują się po płycie – obuch, przebicie pancerza albo czary gryzą go dużo lepiej. Szarżuje z kilku kroków: nie stój z nim w jednej linii na otwartym piasku." },
            new ArenaTier { n = 9, name = "Płomień Tigarusa", foes = new[] { "arena_fire_priest" }, baseLevel = 12, offset = 1, stake = 330, baseXp = 425, yieldPct = 25,
                intro = "Kapłan Tigarusa, który ogniem sprawdza wiarę – Brat Żarogniew!",
                blurb = "Kapłan Tigarusa. Ciska ogniem, a płomienie spadają tam, gdzie przed chwilą stałeś.",
                hint = "Gdy Żarogniew zbiera moc, pola pod twoimi nogami się żarzą – zejdź z nich od razu. Ogłuszenie przerywa mu modlitwę. Ogień słabo go rani, mróz i woda – dużo lepiej. Odporność na ogień się przyda." },
            new ArenaTier { n = 10, name = "Mistrz Areny", foes = new[] { "arena_champion" }, baseLevel = 13, offset = 2, stake = 420, baseXp = 650, yieldPct = 15, rep = 5,
                intro = "Siedem lat bez porażki! Mistrz Areny – Ulryk Kruk!",
                blurb = "Mistrz Areny od siedmiu lat. Zaczyna jak mur za tarczą; ranny odrzuca tarczę i staje się burzą stali.",
                hint = "Póki Ulryk trzyma tarczę, jest cierpliwy i trudno go zranić – oszczędzaj siły. Gdy ją odrzuci, robi się szybki i groźny: przed Wirem stali obraca biodra – wtedy odejdź. I pamiętaj: raz się podniesie." },
        };

        public static readonly ArenaContest[] ArenaContests =
        {
            new ArenaContest { id = "archery", name = "Zawody łucznicze", fee = 20, prize1 = 150, prize2 = 60, trophy = "festival_golden_arrow", rep = 2,
                blurb = "Strzelanie do słomianych tarcz i drewnianego dzika, ciągniętego na linie przez piasek.",
                rules = "Tylko łuk. Przez " + ArenaArcheryRounds + " rund wszyscy strzelają z jednej linii do wspólnych celów. Trafienie daje 1 pkt. Za ostatnie trafienie do tarczy dostajesz dodatkowe 2 pkt, a do drewnianego dzika – " + ArenaBoarBonus + " pkt. Zabierz zapas strzał." },
            new ArenaContest { id = "tourney", name = "Turniej rycerski", fee = 40, prize1 = 250, prize2 = 100, trophy = "festival_tourney_ring", rep = 3,
                blurb = "Pieszy turniej na tępą broń: trzy walki z rycerzami Ligortu, jedna po drugiej.",
                rules = "Bez czarów, łuków, kusz i rzucania – tylko broń do walki wręcz. Rycerz, któremu zostanie mniej niż 30% zdrowia, poddaje się. Między walkami cyrulik opatruje rany (co najmniej do 75% zdrowia). Kto przegra, odpada." },
            new ArenaContest { id = "magic", name = "Próba Żywiołów", fee = 30, prize1 = 200, prize2 = 80, trophy = "festival_flame_crystal", rep = 2,
                blurb = "Pachołkowie ciągną przez piasek słomiane chochoły – trzeba je zniszczyć czarami, zanim dojadą.",
                rules = "Tylko zaklęcia. Przez " + ArenaMagicRounds + " rund możesz razić chochoły na każdym torze. Trafienie daje 1 pkt, zniszczenie dodatkowo 1 za słomiany, 2 za nasączony, 3 za okuty. Nasączone opierają się ogniowi, a okute są wrażliwe na pioruny. Gdy chochoł dojedzie do stanowiska, jego zawodnik traci 1 pkt. Czary bez Znamienia na oczach trybun to herezja." },
        };

        public static ArenaTier ArenaTierDef(int n) => n >= 1 && n <= ArenaTiers.Length ? ArenaTiers[n - 1] : null;
        public static ArenaContest ArenaContestDef(string id) => Array.Find(ArenaContests, c => c.id == id);

        ArenaState Arena => state.arena ?? (state.arena = new ArenaState());

        // ================================================================= skalowanie
        static float ArenaHpCurve(int l) => 10 + 14f * l;
        static float ArenaDmgCurve(int l) => 2 + 1.6f * l;
        static int R(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        /// <summary>Klon istoty areny na danym poziomie: zdrowie i obrażenia wg krzywych typowej istoty (10 + 14×poz., 2 + 1,6×poz.),
        /// celność +1, unik +0,5 i pancerz +1/4 za każdy poziom ponad bazę. Bez PD i łupów.</summary>
        public static MonsterDef ArenaScaled(MonsterDef m, int level)
        {
            var c = m.Clone();
            level = Math.Max(m.level, level);
            int up = level - m.level;
            float hpK = ArenaHpCurve(level) / ArenaHpCurve(m.level), dmgK = ArenaDmgCurve(level) / ArenaDmgCurve(m.level);
            c.level = level;
            c.hp = Math.Max(1, R(m.hp * hpK));
            if (m.attack.max > 1)
            {
                c.attack.min = Math.Max(1, R(m.attack.min * dmgK));
                c.attack.max = Math.Max(c.attack.min, R(m.attack.max * dmgK));
            }
            c.acc = m.acc > 0 ? Math.Max(30, m.acc + up) : 0;
            c.evasion = Math.Max(0, m.evasion + R(up * 0.5));
            c.armor = m.armor + up / 4;
            c.abilities = new List<string>(m.abilities);
            c.xp = 0; c.gold = 0;
            c.loot = new List<LootEntry>();
            return c;
        }

        /// <summary>Zdolności „czarowe” istot rosną z poziomem słabiej (1 + 0,05×poz.) niż ich atak – ten mnożnik wyrównuje je do krzywej obrażeń.</summary>
        static float ArenaAbilityMult(int baseLevel, int level)
        {
            float dmgK = ArenaDmgCurve(level) / ArenaDmgCurve(baseLevel);
            float powK = (1 + 0.05f * level) / (1 + 0.05f * baseLevel);
            return dmgK / powK;
        }

        /// <summary>Poziom przeciwników w walce n dla bieżącej postaci.</summary>
        public int ArenaTierLevel(int n)
        {
            var t = ArenaTierDef(n);
            return t == null ? 1 : Math.Max(t.baseLevel, Math.Min(db.config.maxLevel + 3, state.pc.level + t.offset));
        }

        static int RoundTo5(double v) => Math.Max(5, (int)Math.Round(v / 5.0) * 5);
        static double ArenaPriceScale(int levelsAboveBase) => 1 + 0.06 * Math.Max(0, levelsAboveBase);

        /// <summary>Wpisowe: +6% za każdy poziom ponad bazę. Walki pokazowe są darmowe.</summary>
        public int ArenaStake(int n)
        {
            var t = ArenaTierDef(n);
            if (t == null || ArenaChampion) return 0;
            return RoundTo5(t.stake * ArenaPriceScale(ArenaTierLevel(n) - t.baseLevel));
        }

        /// <summary>PD za pierwszą wygraną w walce n po uwzględnieniu premii postaci.</summary>
        public int ArenaXp(int n)
        {
            var t = ArenaTierDef(n);
            return t == null ? 0 : ArenaXpWithBonuses(ArenaBaseXp(t, ArenaTierLevel(n)));
        }

        static int ArenaBaseXp(ArenaTier tier, int level) => R(tier.baseXp * (1 + 0.02 * Math.Max(0, level - tier.baseLevel)));

        int ArenaXpWithBonuses(int amount) => U.Clamp(XpWithBonuses(amount), 0, ArenaXpCap);

        public int ArenaPendingXp
        {
            get
            {
                var a = state.arena;
                if (a == null || a.pendingXp <= 0) return 0;
                var tier = ArenaTierDef(a.pendingTier);
                // Dawne zapisy mogą mieć nagrodę obliczoną według poziomu do kwadratu.
                int amount = tier == null ? a.pendingXp : Math.Min(a.pendingXp, ArenaBaseXp(tier, ArenaTierLevel(a.pendingTier)));
                return ArenaXpWithBonuses(amount);
            }
        }

        /// <summary>0 – zamknięta, 1 – następna do stoczenia, 2 – wygrana.</summary>
        public int ArenaTierStatus(int n) => n <= Arena.beaten ? 2 : n == Arena.beaten + 1 ? 1 : 0;
        public int ArenaBeaten => state.arena?.beaten ?? 0;
        public bool ArenaChampion => (state.arena?.beaten ?? 0) >= ArenaTiers.Length;
        public int ArenaLosses(int n) => state.arena != null && state.arena.losses.TryGetValue(n.ToString(), out var v) ? v : 0;
        public bool ArenaHintKnown(int n) => ArenaLosses(n) > 0 || ArenaTierStatus(n) == 2;

        // ================================================================= stan bieżącej walki
        public ArenaBout ArenaBoutNow => state.arena?.bout;
        bool InArenaLevel => level != null && level.locationId == ArenaLocation && level.depth == 0 && !level.isEncounter;
        /// <summary>Trybuny patrzą: trwa walka albo zawody na piasku.</summary>
        public bool ArenaCrowdWatching => ArenaBoutNow != null && InArenaLevel;
        bool ArenaResolved => ArenaBoutNow?.result != null;
        /// <summary>Zapisany na walkę, ale jeszcze przed kratą (nie wyszedł na piasek).</summary>
        bool ArenaWaiting => ArenaBoutNow != null && !ArenaBoutNow.started;
        /// <summary>Przegrywa się, gdy zdrowie spada do 1 – ciosy, które by zabiły, zostawiają 1 PZ.</summary>
        const int ArenaLoseHp = 1;
        const int ArenaAntechamberY = 33;   // od tego wiersza w dół: przedsionek (tunel z kratą leży wyżej)

        IEnumerable<MonsterActor> ArenaActors(string role = null)
        {
            if (level == null) yield break;
            foreach (var a in level.actors)
                if (a is MonsterActor m && m.arena && !m.dead && (role == null || m.arenaRole == role)) yield return m;
        }

        int ArenaFightersLeft()
        {
            int n = 0;
            foreach (var m in ArenaActors("fighter")) if (m.summoner == null) n++;
            return n;
        }

        P2 ArenaMark(string key, P2 fallback) => level != null && level.marks.TryGetValue(key, out var p) ? p : fallback;
        P2 ArenaCenter => level == null ? new P2(0, 0) : new P2(level.map.w / 2, level.map.h / 2);

        // ================================================================= zapisy na walki
        /// <summary>Czy można teraz wyjść na piasek (null) albo dlaczego nie.</summary>
        public string ArenaStartBlocker()
        {
            if (!InArenaLevel) return "Zapisy przyjmuje Mistrz Igrzysk w Amfiteatrze Kaldornu.";
            if (ArenaBoutNow != null) return ArenaWaiting ? "Jesteś już zapisan{g:y|a} – krata stoi otwarta." : "Na piasku trwa już walka.";
            if (player.y < ArenaAntechamberY) return "Zapisy przyjmuje Mistrz Igrzysk w przedsionku.";
            if (!level.actors.Exists(a => a is NpcActor n && n.npcId == ArenaMasterId && !n.dead && !n.hostile)) return "Nie ma kto przyjąć zapisu.";
            if (state.pc.hp < stats.MaxHp * ArenaMinStartFraction) return "Ledwo stoisz na nogach – cyrulik nie wypuści cię na piasek. Odpocznij albo daj się opatrzyć (potrzeba co najmniej połowy zdrowia).";
            if (state.arena?.pendingGold > 0 || state.arena?.pendingXp > 0) return "Najpierw odbierz wygraną u Mistrza Igrzysk.";
            return null;
        }

        public string ArenaTierBlocker(int n)
        {
            var t = ArenaTierDef(n);
            if (t == null) return "Nie ma takiej walki.";
            int st = ArenaTierStatus(n);
            if (st == 0) return "Najpierw wygraj poprzednie walki.";
            if (st == 2 && !ArenaChampion) return "Tę walkę już {g:wygrałeś|wygrałaś}.";
            var b = ArenaStartBlocker();
            if (b != null) return b;
            int stake = ArenaStake(n);
            if (stake > 0 && state.pc.gold < stake) return "Wpisowe wynosi " + Money(stake) + ".";
            return null;
        }

        /// <summary>Zapis do walki n. Po zdobyciu tytułu Mistrza można wrócić na piasek w darmowej walce pokazowej.</summary>
        public bool ArenaStartTier(int n)
        {
            string why = ArenaTierBlocker(n);
            if (why != null) { Msg(Substitute(why), MsgType.Bad); return false; }
            int lvl = ArenaTierLevel(n), stake = ArenaStake(n);
            state.pc.gold -= stake;
            var bout = new ArenaBout { kind = "tier", tier = n, level = lvl, stake = stake, rematch = ArenaTierStatus(n) == 2, startDay = state.time.day };
            BeginArenaBout(bout);
            string entry = bout.rematch ? "Zapisujesz się na darmową walkę pokazową." : "Płacisz wpisowe: " + Money(stake) + ".";
            Msg(entry + " Krata Bramy Żywota podnosi się z jękiem łańcuchów – tunel prowadzi na piasek.", MsgType.Info);
            return true;
        }

        /// <summary>Gracz przeszedł tunel i stanął na piasku: krata opada, a przeciwnicy wychodzą na szranki.</summary>
        void ArenaLaunch(ArenaBout b)
        {
            b.started = true;
            state.pc.lastOffensiveSpellElement = null;
            BreakStealth();
            ApplyArenaGate();
            switch (b.kind)
            {
                case "tier":
                    {
                        var t = ArenaTierDef(b.tier);
                        Msg("Krata opada z hukiem. Herold: „" + t.intro + "”", MsgType.Lore);
                        SpawnTierFoes(t, b.level);
                        Msg("Walka " + b.tier + "/" + ArenaTiers.Length + ": " + t.name + ". Nikt tu nie ginie – przegrasz, gdy opadniesz z sił.", MsgType.Combat);
                        break;
                    }
                case "archery":
                case "magic":
                    Arena.festivalYear[b.kind] = Calendar.Year(state.time);
                    bool archery = b.kind == "archery";
                    if (archery && stats.WeaponStats.cls != "bow") SwapWeaponSets();
                    b.roundsMax = archery ? ArenaArcheryRounds : ArenaMagicRounds;
                    b.sharedTargets = true;
                    SpawnArenaRivals(b);
                    if (archery) RestockArcheryTargets(b, true);
                    else MagicWave(b);
                    Msg("Krata opada z hukiem. Herold: „" + ArenaContestDef(b.kind).name + "! " + b.roundsMax + " rund. Do dzieła!”", MsgType.Lore);
                    break;
                case "tourney":
                    Arena.festivalYear[b.kind] = Calendar.Year(state.time);
                    b.round = 1;
                    SpawnTourneyFoe(b);
                    Msg("Krata opada z hukiem. Herold: „Turniej rycerski! Pierwsza walka – " + TourneyFoeName(1) + "!”", MsgType.Lore);
                    break;
            }
        }

        /// <summary>Krata Bramy Żywota: otwarta po zapisie (do wejścia na piasek) i po walce (do powrotu do przedsionka), poza tym opuszczona.</summary>
        void ApplyArenaGate()
        {
            if (!InArenaLevel) return;
            bool open = ArenaWaiting || (ArenaBoutNow == null && Arena.gateOpen);
            foreach (var o in level.objects)
            {
                if (o.data != "arena_portcullis") continue;
                if (!open && level.ActorAt(o.x, o.y) != null) return;   // ktoś stoi w przejściu – zamknie się za chwilę
                o.open = open; o.blocks = !open;
            }
        }

        void SpawnTierFoes(ArenaTier t, int lvl)
        {
            var foe = ArenaMark("arena_foe", ArenaCenter);
            var offs = new[] { new P2(0, 0), new P2(-2, 1), new P2(2, 1), new P2(-3, 0), new P2(3, 0) };
            for (int i = 0; i < t.foes.Length; i++)
            {
                var id = t.foes[i];
                var bd = db.Monster(id);
                int l = bd != null ? lvl + (bd.level - t.baseLevel) : lvl;   // w składzie zachowane różnice poziomów (basior > wilk)
                var fighter = ArenaSpawn(id, foe + offs[i % offs.Length], l, t.yieldPct, "fighter");
                if (fighter != null) ApplyArenaTierStrength(fighter, ArenaTierStrength(t.n, state.pc.level));
            }
        }

        // Wiersz odpowiada poziomowi gracza, kolumna stopniowi drabinki.
        // Korekty uwzględniają skład wrogów i ich zdolności. Poziomy 25–30
        // kalibrowano z wyposażeniem +3 i runami. Stan ekwipunku nie zmienia mnożnika.
        static readonly float[,] ArenaStrength =
        {
            { 1.84f, .81f, .78f, .66f, .93f, .36f, .53f, .44f, .49f, .25f }, // 1
            { 2.11f, .86f, .93f, .77f, .99f, .40f, .55f, .48f, .59f, .27f }, // 2
            { 2.35f, .94f, .99f, .82f, 1.10f, .43f, .51f, .50f, .67f, .33f }, // 3
            { 2.55f, 1.08f, 1.11f, .91f, 1.20f, .54f, .58f, .53f, .80f, .36f }, // 4
            { 3.64f, 1.87f, 1.98f, 1.52f, 1.67f, .97f, .95f, .99f, 1.22f, .67f }, // 5
            { 3.04f, 2.11f, 2.19f, 1.64f, 1.87f, 1.14f, 1.00f, 1.11f, 1.43f, .74f }, // 6
            { 2.59f, 2.35f, 1.94f, 1.79f, 2.05f, 1.27f, 1.13f, 1.31f, 1.48f, .75f }, // 7
            { 2.04f, 2.27f, 1.74f, 1.92f, 1.91f, 1.38f, 1.09f, 1.32f, 1.69f, .83f }, // 8
            { 1.80f, 1.91f, 1.57f, 1.68f, 1.76f, 1.52f, 1.22f, 1.38f, 1.75f, .86f }, // 9
            { 1.56f, 1.67f, 1.40f, 1.51f, 1.60f, 1.56f, 1.25f, 1.51f, 1.93f, .94f }, // 10
            { 1.49f, 1.53f, 1.30f, 1.39f, 1.53f, 1.38f, 1.18f, 1.33f, 2.08f, .98f }, // 11
            { 1.37f, 1.24f, 1.15f, 1.19f, 1.44f, 1.22f, 1.07f, 1.29f, 2.05f, .97f }, // 12
            { 1.29f, 1.14f, 1.18f, 1.15f, 1.33f, 1.12f, 1.01f, 1.29f, 1.94f, .93f }, // 13
            { 1.20f, 1.07f, 1.04f, 1.10f, 1.29f, 1.02f, .94f, 1.17f, 1.83f, .90f }, // 14
            { 1.31f, 1.26f, 1.35f, 1.23f, 1.53f, 1.39f, 1.14f, 1.51f, 1.96f, 1.15f }, // 15
            { 1.32f, 1.23f, 1.33f, 1.21f, 1.48f, 1.39f, 1.08f, 1.48f, 1.98f, 1.09f }, // 16
            { 1.17f, 1.09f, 1.26f, 1.12f, 1.49f, 1.31f, 1.03f, 1.43f, 2.03f, 1.07f }, // 17
            { 1.13f, 1.07f, 1.15f, 1.07f, 1.43f, 1.14f, 1.01f, 1.37f, 1.86f, 1.01f }, // 18
            { 1.08f, .98f, 1.09f, 1.03f, 1.43f, 1.06f, .92f, 1.33f, 1.79f, 1.02f }, // 19
            { 1.04f, .90f, 1.07f, .95f, 1.33f, .96f, .91f, 1.31f, 1.76f, .96f }, // 20
            { 1.03f, .89f, 1.03f, .96f, 1.25f, .88f, .85f, 1.20f, 1.60f, .97f }, // 21
            { .91f, .80f, .97f, .93f, 1.18f, .88f, .82f, 1.27f, 1.77f, .91f }, // 22
            { .91f, .81f, .96f, .90f, 1.20f, .82f, .80f, 1.13f, 1.56f, .88f }, // 23
            { .87f, .73f, .93f, .85f, 1.15f, .65f, .79f, 1.10f, 1.58f, .89f }, // 24
            { 1.11f, 1.08f, 1.41f, 1.13f, 1.49f, 1.28f, 1.14f, 1.54f, 2.12f, 1.31f }, // 25
            { 1.10f, 1.04f, 1.33f, 1.13f, 1.42f, 1.17f, 1.11f, 1.53f, 2.03f, 1.31f }, // 26
            { 1.07f, 1.02f, 1.28f, 1.03f, 1.44f, 1.17f, 1.07f, 1.44f, 2.02f, 1.22f }, // 27
            { 1.03f, .97f, 1.31f, 1.01f, 1.39f, .99f, 1.05f, 1.41f, 1.97f, 1.24f }, // 28
            { .95f, .94f, 1.20f, 1.00f, 1.36f, .93f, 1.00f, 1.38f, 1.97f, 1.18f }, // 29
            { .97f, .91f, 1.20f, .98f, 1.33f, .92f, .95f, 1.34f, 1.84f, 1.11f }, // 30
        };

        static float ArenaTierStrength(int tier, int playerLevel) =>
            ArenaStrength[U.Clamp(playerLevel, 1, ArenaStrength.GetLength(0)) - 1, tier - 1];

        internal static void ApplyArenaTierStrength(MonsterActor fighter, float strength)
        {
            var def = fighter.def;
            def.hp = Math.Max(1, R(def.hp * Math.Sqrt(strength)));
            fighter.hp = fighter.maxHp = def.hp;
            def.attack.min = Math.Max(1, R(def.attack.min * strength));
            def.attack.max = Math.Max(def.attack.min, R(def.attack.max * strength));
            var adjustment = Math.Log(strength, 2);
            def.acc = Math.Max(30, def.acc + R(12 * adjustment));
            def.evasion = Math.Max(0, def.evasion + R(6 * adjustment));
            fighter.abilityMult *= strength;
        }

        void BeginArenaBout(ArenaBout bout)
        {
            Arena.bout = bout;
            arenaLoseMsg = null;
            var c = state.companion;
            var pet = CompanionActor;
            if (c != null && pet != null)
            {
                bout.companionStay = c.stay ? 1 : 0;
                var kennel = ArenaMark("kennel", ArenaMark("arena_after", player.Pos));
                if (FindFreeSpotNear(kennel) is P2 k) { pet.x = k.x; pet.y = k.y; }
                c.stay = true; c.postX = pet.x; c.postY = pet.y;
                Msg(c.name + " zostaje w przedsionku – na piasek wychodzi się samemu.", MsgType.Info);
            }
            else bout.companionStay = -1;
            Arena.gateOpen = false;
            ApplyArenaGate();
        }

        MonsterActor ArenaSpawn(string id, P2 at, int lvl, int yieldPct, string role)
        {
            var bd = db.Monster(id);
            if (bd == null || level == null) return null;
            var m = SpawnMonster(id, at.x, at.y, true);
            if (m == null) return null;
            ArenaAdopt(m, bd, lvl, yieldPct, role);
            return m;
        }

        void ArenaAdopt(MonsterActor m, MonsterDef bd, int lvl, int yieldPct, string role)
        {
            var def = ArenaScaled(bd, lvl);
            m.def = def; m.name = def.name;
            m.maxHp = m.hp = def.hp;
            m.arena = true; m.arenaYield = yieldPct; m.arenaRole = role;
            m.abilityMult = ArenaAbilityMult(bd.level, def.level);
            m.faction = Faction.Neutral;   // nie wróg mieszkańców – walczy tylko z graczem
            m.spawnId = -1;
            m.home = m.Pos;
            if (role == "fighter")
            {
                var b = ArenaBoutNow;
                float pressure = b.kind == "tier" ? 0.12f + (b.tier - 1) * 0.02f : 0.15f + (b.round - 1) * 0.04f;
                m.maxHp = m.hp = def.hp = R(def.hp * (1 + pressure * 0.75f));
                def.attack.min = R(def.attack.min * (1 + pressure));
                def.attack.max = R(def.attack.max * (1 + pressure));
                m.abilityMult *= 1 + pressure;
                m.aware = true; m.provoked = true; m.lastSeen = player.Pos; m.nextTime = now + 50;
            }
        }

        /// <summary>Przyzwania istot areny (młode Królowej Kokonów) też są „z areny”: bez PD, łupów i bestiariusza.</summary>
        void ArenaAdoptSummon(MonsterActor summoner, MonsterActor m)
        {
            if (summoner == null || !summoner.arena || m == null) return;
            var bd = db.Monster(m.def.id);
            if (bd == null) return;
            int lvl = Math.Max(1, summoner.def.level - (db.Monster(summoner.def.id)?.level ?? summoner.def.level) + bd.level);
            ArenaAdopt(m, bd, lvl, 0, "fighter");
        }

        // ================================================================= w trakcie walki
        /// <summary>Gracz po ciosie: przy 1 PZ walka przegrana (zdrowie nie spada poniżej 1). true – walka się rozstrzygnęła.</summary>
        bool ArenaCheckPlayerHp()
        {
            var b = ArenaBoutNow;
            if (b == null || !b.started || b.result != null || !InArenaLevel) return false;
            if (state.pc.hp > ArenaLoseHp) return false;
            state.pc.hp = Math.Max(1, state.pc.hp);
            b.result = "lose";
            arenaLoseMsg = "Padasz na kolano. Pachołkowie z oszczepami wbiegają na piasek, a trybuny ryczą.";   // po komunikacie o ciosie
            return true;
        }

        string arenaLoseMsg;

        /// <summary>Śmierć na arenie się nie zdarza: zamiast niej przegrana walka.</summary>
        bool ArenaSavesPlayer()
        {
            var b = ArenaBoutNow;
            if (b == null || !InArenaLevel) return false;
            state.pc.hp = Math.Max(1, state.pc.hp);
            if (b.result == null) { b.result = "lose"; arenaLoseMsg = "Padasz na piasek. Pachołkowie odciągają cię, zanim stanie się najgorsze."; }
            return true;
        }

        bool ArenaAttackBlocked(Actor src, Actor target)
        {
            if (target is not MonsterActor { arena: true } m) return false;
            if (m.arenaRole == "rival") return true;
            if (!m.ArenaScoringTarget) return false;
            return src != player && src is not MonsterActor { arena: true, arenaRole: "rival" };
        }

        /// <summary>Obrażenia istoty areny: punkty w zawodach, poddanie się ludzi, fazy walki. true – ApplyDamage ma zwrócić wynik bez odejmowania zdrowia.</summary>
        bool ArenaDamageHook(MonsterActor m, ref int final, Actor src)
        {
            var b = ArenaBoutNow;
            if (b == null || b.result != null) { final = 0; return true; }
            if (m.ArenaScoringTarget)
            {
                int shooter = src is MonsterActor rival ? rival.arenaLane : 0;
                int points = 1;
                if (m.hp - final <= 0)
                {
                    points += m.arenaPoints;
                    m.hp = 0;
                    MarkDead(m, "#d8c080");
                }
                AddArenaPoints(b, shooter, points);
                Fx("arena_hit", m.Pos, m.Pos, actorUid: m.uid, scoreLane: shooter, scoreDelta: points);
                if (m.dead && shooter == 0) Msg(m.def.name + " pada! +" + points + " pkt (razem " + b.score + ").", MsgType.Good);
                if (m.dead && shooter != 0 && m.arenaRole == "boar")
                    Msg(src.name + " strąca drewnianego dzika! +" + points + " pkt.", MsgType.Info);
                return m.dead;
            }
            if (m.arenaRole != "fighter") return false;
            int left = m.hp - final;
            // ludzie poddają się, gdy zostanie im mniej niż próg zdrowia
            if (m.arenaYield > 0 && left <= m.maxHp * m.arenaYield / 100)
            {
                m.hp = Math.Max(1, m.maxHp * m.arenaYield / 100);
                ArenaYield(m);
                return true;
            }
            // Mistrz Areny: przy połowie zdrowia odrzuca tarczę
            if (m.def.id == "arena_champion" && !m.arenaPhase2 && left <= m.maxHp / 2) ArenaChampionPhase2(m);
            // Stary Grzmot: ranny wpada w szał
            if (m.def.id == "arena_bear" && !m.arenaPhase2 && left > 0 && left <= m.maxHp * 0.35f)
            {
                m.arenaPhase2 = true;
                AddStatus(m, "battle_fury", 30);
                Msg(m.def.name + " ryczy z bólu i wpada w szał!", MsgType.Bad);
            }
            return false;
        }

        void ArenaYield(MonsterActor m)
        {
            Fx("text", m.Pos, m.Pos, "poddaje się", "#e8e0c0");
            Msg(m.def.name + " rzuca broń i unosi rękę. „Dość! Poddaję się!” Trybuny gwiżdżą i klaszczą naraz.", MsgType.Good);
            MarkDead(m, null);
            ArenaFighterGone(m);
        }

        /// <summary>Istota areny padła (bestie walczą do końca): bez PD, łupów, bestiariusza i zadań.</summary>
        void ArenaFighterDown(MonsterActor m, Actor killer)
        {
            MarkDead(m);
            if (m.arenaRole != "fighter") return;
            if (m.summoner == null) Msg(m.def.name + " pada na piasek. Trybuny wstają z ław.", MsgType.Good);
            ArenaFighterGone(m);
        }

        void ArenaFighterGone(MonsterActor m)
        {
            var b = ArenaBoutNow;
            if (b == null || b.result != null) return;
            if (m.summoner == null && m.def.id == "arena_wolf_alpha")
            {
                bool any = false;
                foreach (var w in ArenaActors("fighter")) if (w.def.id == "arena_wolf") { AddStatus(w, "fear", 4); any = true; }
                if (any) Msg("Basior pada – młode wilki skomlą i podkulają ogony.", MsgType.Good);
            }
            if (ArenaFightersLeft() == 0) b.result = "win";
        }

        void ArenaChampionPhase2(MonsterActor m)
        {
            m.arenaPhase2 = true;
            RemoveStatus(m, "defensive");
            m.def.abilities = new List<string> { "m_steel_whirl", "charge", "power_strike" };
            m.def.abilityChance = 0.45f;
            m.def.armor = Math.Max(0, m.def.armor - 2);
            m.def.evasion += 4;
            AddStatus(m, "battle_fury", 9999);
            AddStatus(m, "haste", 6);
            Fx("text", m.Pos, m.Pos, "odrzuca tarczę!", "#ff9a6a");
            Msg(m.def.name + " ciska tarczę w piasek i rusza do ataku. Trybuny szaleją!", MsgType.Bad);
        }

        /// <summary>Raz na turę gry: zawody (rundy, ruch celów), drugi oddech Mistrza, regeneracja trolla.</summary>
        void ArenaTick()
        {
            var b = ArenaBoutNow;
            if (b == null) { if (Arena.gateOpen && InArenaLevel && player.y >= ArenaAntechamberY) { Arena.gateOpen = false; ApplyArenaGate(); } return; }
            if (b.result != null || !InArenaLevel) return;
            if (!b.started)
            {
                // krata stoi otwarta; walka zaczyna się, gdy gracz stanie na piasku (kilka kroków za kratą)
                var gate = level.objects.Find(o => o.data == "arena_portcullis");
                if (gate != null && player.y < gate.y && (!IsScoredContest(b) || AtArenaPlayerStation(player.Pos))) ArenaLaunch(b);
                return;
            }
            if (b.kind == "tier" || b.kind == "tourney")
            {
                foreach (var m in ArenaActors("fighter"))
                {
                    if (m.def.id == "arena_champion" && m.arenaPhase2 && !m.arenaSecondWind && m.hp <= m.maxHp * 0.3f)
                    {
                        m.arenaSecondWind = true;
                        m.hp = Math.Min(m.maxHp, m.hp + m.maxHp / 5);
                        m.statuses.RemoveAll(s => { var sd = db.Status(s.id); return sd != null && !sd.good; });
                        Fx("text", m.Pos, m.Pos, "drugi oddech", "#9fe0a0");
                        Msg(m.def.name + " ociera krew z oczu, prostuje się i znów unosi miecz. Drugi oddech!", MsgType.Bad);
                    }
                    if (m.def.id == "arena_troll" && m.hp < m.maxHp)
                    {
                        if (m.Has("burning")) { if (!m.arenaNoted) { m.arenaNoted = true; Msg("Ogień trawi trolla – rany przestają mu się zamykać!", MsgType.Good); } }
                        else m.hp = Math.Min(m.maxHp, m.hp + Math.Max(1, m.maxHp / 60));
                    }
                }
                return;
            }
            b.rounds++;
            ArenaRivalsShoot(b);
            if (b.kind == "archery") ArcheryTick(b);
            else if (b.kind == "magic") MagicTick(b);
            if (b.rounds >= b.roundsMax && b.result == null) b.result = "done";
        }

        /// <summary>Wynik walki ustalony w trakcie tury – rozstrzygany, gdy przyjdzie kolej gracza (bez przenoszenia go w pół ciosu).</summary>
        void ArenaResolvePending()
        {
            var b = ArenaBoutNow;
            if (b == null || b.result == null) return;
            if (arenaLoseMsg != null) { Msg(arenaLoseMsg, MsgType.Bad); arenaLoseMsg = null; }
            if (!InArenaLevel) { ArenaAbandon(); return; }
            if (b.kind == "tourney" && b.result == "win" && b.round < ArenaTourneyRounds) { TourneyNextRound(b); return; }
            string result = b.result;
            // sprzątanie piasku: zostali przeciwnicy, cele, przyzwania
            foreach (var m in new List<MonsterActor>(ArenaActors())) MarkDead(m, null);
            // cyrulik i pachołkowie: krwawienie, trucizna i ogień nie idą za tobą do przedsionka
            player.statuses.RemoveAll(s => s.id == "bleed" || s.id == "poison" || s.id == "burning" || s.id == "root" || s.id == "stun" || s.id == "fear" || s.id == "slow");
            stats.Recalc();
            Arena.bout = null;
            Arena.gateOpen = true;   // krata się otwiera: do przedsionka wraca się pieszo
            ApplyArenaGate();
            RestoreArenaCompanion(b);
            switch (b.kind)
            {
                case "tier": FinishTier(b, result == "win"); break;
                case "tourney": FinishTourney(b, result == "win"); break;
                default: FinishScoredContest(b); break;
            }
        }

        void RestoreArenaCompanion(ArenaBout b)
        {
            var c = state.companion;
            if (c != null && b.companionStay >= 0) { c.stay = b.companionStay == 1; if (!c.stay) { c.postX = c.postY = -1; } }
        }

        void FinishTier(ArenaBout b, bool won)
        {
            var t = ArenaTierDef(b.tier);
            var a = Arena;
            if (!won)
            {
                a.defeats++;
                U.Add(a.losses, b.tier.ToString(), 1);
                string retry = b.rematch ? " Możesz zapisać się na kolejny pokaz." : " Wpisowe przepadło, ale możesz spróbować jeszcze raz.";
                Msg("Przegrana. Krata się unosi – Halszka czeka w przedsionku, a Gotfryd wpisuje wynik do księgi." + retry, MsgType.Bad);
                if (ArenaLosses(b.tier) == 1) Msg("Mistrz Igrzysk ma dla ciebie radę – zajrzyj do zapisów (okno Amfiteatru).", MsgType.Info);
                return;
            }
            a.wins++;
            bool first = !b.rematch && b.tier > a.beaten;
            if (first)
            {
                a.pendingGold += b.stake * 2;
                a.pendingXp += ArenaBaseXp(t, b.level);
                a.pendingTier = b.tier;
                a.beaten = b.tier;
            }
            string reward = first ? " Wygraną odbierzesz u Mistrza Igrzysk w przedsionku." : "";
            Msg("Zwycięstwo! Herold wykrzykuje twoje imię, a trybuny wstają z ław. Krata się unosi." + reward, MsgType.Good);
            if (first && b.tier == ArenaTiers.Length) Msg("Pokonujesz Ulryka Kruka. Jesteś Mistrzem Areny!", MsgType.Quest);
        }

        /// <summary>Odbiór wygranej u Mistrza Igrzysk (akcja DSL arena_reward): podwójne wpisowe, PD za pierwszą wygraną, przy tytule medalion i reputacja.</summary>
        public void ArenaClaimReward()
        {
            var a = state.arena;
            if (a == null || (a.pendingGold <= 0 && a.pendingXp <= 0 && a.pendingPrize == null)) { Msg("Nie ma nic do odebrania.", MsgType.Info); return; }
            if (a.pendingGold > 0) { state.pc.gold += a.pendingGold; Msg("Gotfryd odlicza ci " + Money(a.pendingGold) + ".", MsgType.Good); }
            int tier = a.pendingTier;
            var t = ArenaTierDef(tier);
            int xp = ArenaPendingXp;
            if (xp > 0) AwardXp(xp, t != null ? "Amfiteatr: " + t.name : "Amfiteatr");
            if (t != null && t.rep > 0) AddRep("ligort", RepGain(t.rep));
            if (tier == ArenaTiers.Length && a.championDay < 0)
            {
                a.championDay = state.time.day;
                AddItem(ArenaChampionMedal);
                Journal("{g:Pokonałem|Pokonałam} Ulryka Kruka w Amfiteatrze Kaldornu. Gotfryd Zaręba zawiesił mi na szyi Medalion Mistrza Areny – jestem {g:Mistrzem|Mistrzynią} Areny.", false);
                Msg("Gotfryd zawiesza ci na szyi złoty medalion z krukiem. „{g:Mistrzu|Mistrzyni} Areny. Od dziś każda walka na tym piasku to twoja walka.”", MsgType.Quest);
            }
            if (a.pendingPrize != null)
            {
                if (a.pendingPrize != "" && db.Item(a.pendingPrize) != null) AddItem(a.pendingPrize);
                a.pendingPrize = null;
            }
            a.pendingGold = 0; a.pendingXp = 0; a.pendingTier = 0;
        }

        public bool ArenaRewardPending => state.arena != null && (state.arena.pendingGold > 0 || state.arena.pendingXp > 0 || state.arena.pendingPrize != null);

        /// <summary>Wyjście z Amfiteatru w trakcie walki (np. wczytanie innej lokacji) – walka przepada.</summary>
        void ArenaAbandon()
        {
            var b = ArenaBoutNow;
            if (b == null) return;
            Arena.bout = null;
            Arena.gateOpen = false;
            RestoreArenaCompanion(b);
            if (!b.started)
            {
                state.pc.gold += b.stake;   // nie wyszedł na piasek – wpisowe wraca
                string refund = b.stake > 0 ? " Gotfryd zwraca wpisowe (" + Money(b.stake) + ")." : "";
                Msg("Wychodzisz z Amfiteatru, zanim zaczęła się walka." + refund, MsgType.Info);
                return;
            }
            if (b.kind == "tier") { Arena.defeats++; U.Add(Arena.losses, b.tier.ToString(), 1); }
            Msg(b.stake > 0 ? "Walka w Amfiteatrze przepada – wpisowe nie wraca." : "Walka pokazowa przepada.", MsgType.Bad);
        }

        /// <summary>Przy wejściu do innej lokacji niż Amfiteatr trwająca walka przepada.</summary>
        void AbandonArenaIfLeaving(string locId)
        {
            if (ArenaBoutNow != null && locId != ArenaLocation) ArenaAbandon();
        }

        /// <summary>Po wejściu do Amfiteatru (także po wczytaniu zapisu w trakcie walki): przeciwnicy i cele wracają na piasek,
        /// a w czasie Festiwalu Łowieckiego na trybunach jest tłoczniej.</summary>
        void ApplyArena()
        {
            if (!InArenaLevel) return;
            if (FestivalOngoing(ArenaFestival))
            {
                var spots = new List<P2>();
                foreach (var kv in level.marks) if (kv.Key.StartsWith("fest_crowd")) spots.Add(kv.Value);
                int present = 0;
                foreach (var a in level.actors) if (a is NpcActor n && n.role == "spectator" && !n.dead) present++;
                for (int i = 0; i < spots.Count && present < 30; i++, present++) CreateNpc(null, "spectator", null, spots[i].x, spots[i].y, null, null, null, null, true, null);
            }
            // widzowie siedzą na swoich miejscach (po wczytaniu starego zapisu mogli zostać na piasku)
            foreach (var a in level.actors)
                if (a is NpcActor sp && sp.role == "spectator" && !sp.dead && sp.Pos != sp.home && !level.Blocked(sp.home.x, sp.home.y) && level.ActorAt(sp.home.x, sp.home.y) == null) { sp.x = sp.home.x; sp.y = sp.home.y; }
            var b = ArenaBoutNow;
            if (b == null) { if (player.y >= ArenaAntechamberY) Arena.gateOpen = false; ApplyArenaGate(); return; }
            ApplyArenaGate();
            if (!b.started) return;
            if (b.result != null) { ArenaResolvePending(); return; }
            // wczytanie w trakcie walki: przeciwnicy nie są zapisywani – wychodzą na piasek od nowa
            foreach (var m in new List<MonsterActor>(ArenaActors())) MarkDead(m, null);
            level.actors.RemoveAll(x => x.dead && x != player);
            switch (b.kind)
            {
                case "tier": SpawnTierFoes(ArenaTierDef(b.tier), b.level); break;
                case "tourney": SpawnTourneyFoe(b); break;
                case "archery":
                case "magic":
                    RestoreScoredContest(b);
                    break;
            }
        }

        // ================================================================= zasady zawodów
        /// <summary>Zakaz działania w bieżących zawodach (null – wolno). Rodzaje: melee, ranged, spell, throw, ability (kind zdolności).</summary>
        public string ArenaForbids(string action, AbilityDef ab = null)
        {
            var b = ArenaBoutNow;
            if (b == null || !b.started || !InArenaLevel || b.kind == "tier") return null;
            bool bow = stats.WeaponStats.cls == "bow";
            string kind = ab != null ? ab.kind : action;
            bool magic = ab != null && ab.kind == "spell" && (!string.IsNullOrEmpty(ab.element) || ab.holy);   // czar albo modlitwa (nie okrzyk)
            switch (b.kind)
            {
                case "archery":
                    if (kind == "ranged" || ab?.id == "volley") return bow ? null : "Sędzia: w zawodach łuczniczych strzela się tylko z łuku.";
                    if (ab != null && ab.target == "self" && ab.damage == null && !magic) return null;
                    return "Sędzia: w zawodach łuczniczych liczy się tylko łuk.";
                case "magic":
                    if (kind == "spell") return null;
                    return "Sędzia: na Próbie Żywiołów liczą się tylko zaklęcia.";
                case "tourney":
                    if (magic || kind == "throw") return "Herold: w turnieju rycerskim nie wolno czarować ani rzucać.";
                    if (kind == "ranged") return "Herold: w turnieju rycerskim walczy się bronią do walki wręcz.";
                    return null;
            }
            return null;
        }

        /// <summary>Stanowisko strzeleckie / linia czarowników: w zawodach łuczniczych i Próbie Żywiołów nie wychodzi się poza nie.</summary>
        public bool ArenaMoveBlocked(P2 to)
        {
            var b = ArenaBoutNow;
            if (!ArenaStationsVisible || !b.started || AtArenaPlayerStation(to)) return false;
            Msg(ArenaArcheryLineVisible ? "Sędzia: zostań za linią strzelecką." : "Sędzia: zostań na złotym stanowisku.", MsgType.Info);
            return true;
        }

        // ================================================================= zawody festiwalowe
        public bool ArenaFestivalNow => FestivalOngoing(ArenaFestival);

        public const int ArenaRivalCount = 3;
        static readonly (string name, string shortName, string sprite, string element)[] ArcheryRivals =
        {
            ("Saelor z Zielonej Grani", "Saelor", "pc_elf_hunter_m", null),
            ("Kasper Sokół, łucznik królewski", "Kasper", "arena_archer", null),
            ("Borys z Przylesia", "Borys", "pc_human_hunter_m", null),
        };
        static readonly (string name, string shortName, string sprite, string element)[] MagicRivals =
        {
            ("Brat Żarogniew, kapłan Tigarusa", "Żarogniew", "arena_fire_priest", "fire"),
            ("Siostra Wiesława, kapłanka Vinriego", "Wiesława", "pc_human_priest_f", "water"),
            ("Adept Akademii z Elonhall", "Adept", "pc_human_wildmage_m", "air"),
        };

        static bool IsScoredContest(ArenaBout b) => b?.kind == "archery" || b?.kind == "magic";
        public bool ArenaStationsVisible => InArenaLevel && IsScoredContest(ArenaBoutNow);
        public bool ArenaArcheryLineVisible => InArenaLevel && ArenaBoutNow?.kind == "archery";
        public const int ArenaArcheryHalfWidth = 9, ArenaStationHalfWidth = 1, ArenaBoarBonus = 8;
        public P2 ArenaContestCenter => ArenaMark("arena_player", ArenaCenter);
        public P2 ArenaStation(int lane) => ArenaMark(lane == 0 ? "arena_contest_player" : "arena_rival_" + lane, ArenaContestCenter);
        public int ArenaContestLine => ArenaStation(0).y - 2;
        bool AtArenaPlayerStation(P2 p)
        {
            bool archery = ArenaArcheryLineVisible;
            return p.y > ArenaContestLine && p.y <= ArenaStation(0).y + (archery ? 1 : 0)
                && Math.Abs(p.x - (archery ? ArenaContestCenter.x : ArenaStation(0).x)) <= (archery ? ArenaArcheryHalfWidth : ArenaStationHalfWidth);
        }

        public IEnumerable<string> ArenaRivalNames(string contest)
        {
            if (contest != "archery" && contest != "magic") yield break;
            foreach (var rival in contest == "archery" ? ArcheryRivals : MagicRivals) yield return rival.name;
        }

        public IEnumerable<(Actor actor, string name, int score)> ArenaRivalStandings()
        {
            var b = ArenaBoutNow;
            if (!InArenaLevel || !IsScoredContest(b) || !b.started) yield break;
            var rivals = b.kind == "archery" ? ArcheryRivals : MagicRivals;
            foreach (var m in ArenaActors("rival"))
                yield return (m, rivals[m.arenaLane - 1].shortName, b.rivalScores[m.arenaLane - 1]);
        }

        void SpawnArenaRivals(ArenaBout b)
        {
            if (b.rivalScores == null || b.rivalScores.Length != ArenaRivalCount) b.rivalScores = new int[ArenaRivalCount];
            bool archery = b.kind == "archery";
            var rivals = archery ? ArcheryRivals : MagicRivals;
            for (int i = 0; i < rivals.Length; i++)
            {
                var m = ArenaSpawn(archery ? "arena_archer" : "arena_fire_priest", ArenaStation(i + 1), b.level, 0, "rival");
                if (m == null) continue;
                m.arenaLane = i + 1;
                m.name = m.def.name = rivals[i].name;
                m.def.sprite = rivals[i].sprite;
                m.def.ai = "passive";
            }
        }

        static void AddArenaPoints(ArenaBout b, int lane, int points)
        {
            if (lane == 0) b.score += points;
            else b.rivalScores[lane - 1] += points;
        }

        void ArenaRivalsShoot(ArenaBout b)
        {
            bool archery = b.kind == "archery";
            var rivals = new List<MonsterActor>(ArenaActors("rival"));
            int training = Math.Max(0, b.level - 1);
            for (int i = 0; i < rivals.Count; i++)
            {
                var rival = rivals[(i + b.rounds) % rivals.Count];
                int lane = rival.arenaLane;
                int interval = archery ? 7 - lane : 5 - (lane == 3 ? 1 : 0) + training / 10;
                if ((b.rounds + lane) % interval == 0) continue;
                var shot = new Rng(state.seed + Rng.Hash(b.kind) + b.startDay * 1009L + b.rounds * 7919L + lane);
                string type = archery ? "pierce" : MagicRivals[lane - 1].element;
                float trainingPower = archery ? Math.Min(0.12f, training * 0.005f) : Math.Min(0.27f, training * 0.011f);
                float power = shot.Range(0.39f, 0.62f) + (3 - lane) * 0.045f + trainingPower;
                float damage = (archery ? ArenaTargetHp(b.level) : ArenaChocholHp(b.level)) * power;
                int range = (archery ? 7 : 8) + (training >= 14 ? 1 : 0);
                bool areaSpell = !archery && training >= 10 && (b.rounds + lane) % (training >= 20 ? 4 : 6) == 1;
                MonsterActor target = null;
                float best = float.NegativeInfinity;
                foreach (var m in ArenaActors())
                {
                    if (!m.ArenaScoringTarget) continue;
                    int distance = P2.Cheb(rival.Pos, m.Pos);
                    if (distance > range || !Fov.LineOfSight(level, rival.Pos, m.Pos)) continue;
                    int expectedDamage = Math.Max(1, R(damage * (1f - ActorResist(m, type))));
                    bool finish = expectedDamage >= m.hp;
                    if (!archery && m.arenaLane != lane && !finish) continue;
                    float priority = finish ? 2f + m.arenaPoints * 0.35f : expectedDamage / (float)m.hp;
                    if (m.arenaRole == "boar") priority += 0.65f;
                    if (!archery && m.arenaLane == lane)
                        priority += m.y >= ArenaContestLine - 2 ? 3f : 1f;
                    priority -= distance * 0.035f;
                    if (priority <= best) continue;
                    target = m;
                    best = priority;
                }
                if (target == null) continue;
                string color = archery ? "#e8d8a0" : ElementColor(type);
                rival.flipX = target.x < rival.x;
                Fx("projectile", rival.Pos, target.Pos, null, color, 0, archery ? "arrow" : "orb");
                if (!areaSpell && !shot.Chance(Math.Min(0.95f, 0.93f - lane * 0.04f + training * 0.004f)))
                {
                    Fx("miss", rival.Pos, target.Pos, "pudło", "#bbbbbb");
                    continue;
                }
                if (areaSpell)
                {
                    Fx("spell", target.Pos, target.Pos, null, color, 2);
                    foreach (var m in ArenaActors("chochol"))
                        if (P2.Cheb(target.Pos, m.Pos) <= 2 && Fov.LineOfSight(level, target.Pos, m.Pos))
                            ApplyDamage(m, m == target ? damage : damage * 0.65f, type, rival);
                }
                else ApplyDamage(target, damage, type, rival);
            }
        }

        void SaveArenaTargets()
        {
            var b = ArenaBoutNow;
            if (!ArenaStationsVisible || !b.started) return;
            b.targets = new List<ArenaSavedTarget>();
            foreach (var m in ArenaActors())
                if (m.ArenaScoringTarget)
                    b.targets.Add(new ArenaSavedTarget { id = m.def.id, role = m.arenaRole, x = m.x, y = m.y,
                        hp = m.hp, maxHp = m.maxHp, lane = m.arenaLane, points = m.arenaPoints, dx = m.arenaDx, statuses = m.statuses });
        }

        void RestoreScoredContest(ArenaBout b)
        {
            if (!AtArenaPlayerStation(player.Pos))
            {
                var spot = ArenaArcheryLineVisible ? ArenaContestCenter : ArenaStation(0);
                player.x = spot.x; player.y = spot.y;
            }
            SpawnArenaRivals(b);
            if (!b.sharedTargets || b.targets == null)
            {
                b.sharedTargets = true;
                b.targets = null;
                if (b.kind == "archery") RestockArcheryTargets(b, true);
                else MagicWave(b);
                return;
            }
            foreach (var saved in b.targets)
            {
                var m = ArenaSpawn(saved.id, new P2(saved.x, saved.y), 1, 0, saved.role);
                if (m == null) continue;
                m.hp = saved.hp; m.maxHp = saved.maxHp; m.arenaLane = saved.lane;
                m.arenaPoints = saved.points; m.arenaDx = saved.dx;
                m.flipX = saved.dx < 0;
                m.statuses = saved.statuses ?? m.statuses;
            }
            b.targets = null;
        }

        public bool ArenaContestDoneThisYear(string id) => state.arena != null && state.arena.festivalYear.TryGetValue(id, out var y) && y == Calendar.Year(state.time);

        public int ArenaContestFee(ArenaContest c)
        {
            int levels = c.id == "tourney" ? TourneyFoeLevel(1) - db.Monster(TourneyFoes[0]).level : state.pc.level - 1;
            return RoundTo5(c.fee * ArenaPriceScale(levels));
        }

        public int ArenaContestGold(ArenaContest c, int place) => ArenaContestGold(c, place, ArenaContestFee(c));

        static int ArenaContestGold(ArenaContest c, int place, int stake) => place switch
        {
            1 => R(c.prize1 * (double)stake / c.fee),
            2 => R(c.prize2 * (double)stake / c.fee),
            3 => stake,
            _ => 0
        };

        public string ArenaContestBlocker(string id)
        {
            var c = ArenaContestDef(id);
            if (c == null) return "Nie ma takich zawodów.";
            if (!ArenaFestivalNow) return "Zawody odbywają się tylko w czasie Festiwalu Łowieckiego (1–7 Wichrznia).";
            if (ArenaContestDoneThisYear(id)) return "W tym roku już {g:startowałeś|startowałaś} w tych zawodach.";
            var b = ArenaStartBlocker();
            if (b != null) return b;
            int fee = ArenaContestFee(c);
            if (state.pc.gold < fee) return "Wpisowe wynosi " + Money(fee) + ".";
            if (id == "archery")
            {
                var ws = stats.WeaponStats;
                bool bowReady = ws.cls == "bow" || (state.pc.altEquip != null && state.pc.altEquip.TryGetValue("weapon", out var alt) && alt != null && db.Item(alt.id)?.weapon?.cls == "bow");
                if (!bowReady) return "Potrzebny łuk – w rękach albo w drugim zestawie broni.";
                if (CountAmmo("arrows") < 5) return "Weź strzały – co najmniej kilka sztuk.";
            }
            if (id == "magic" && !KnowsDamageSpell()) return "Na Próbę Żywiołów potrzeba zaklęcia, które rani.";
            return null;
        }

        bool KnowsDamageSpell()
        {
            foreach (var aid in state.pc.abilities) { var a = db.Ability(aid); if (a != null && a.kind == "spell" && a.damage != null && a.damage.max > 0) return true; }
            return false;
        }

        public bool ArenaStartContest(string id)
        {
            string why = ArenaContestBlocker(id);
            if (why != null) { Msg(Substitute(why), MsgType.Bad); return false; }
            var c = ArenaContestDef(id);
            int fee = ArenaContestFee(c);
            state.pc.gold -= fee;
            var b = new ArenaBout { kind = id, level = state.pc.level, stake = fee, startDay = state.time.day };
            BeginArenaBout(b);
            Msg("Płacisz wpisowe: " + Money(fee) + ". Krata Bramy Żywota podnosi się z jękiem łańcuchów – tunel prowadzi na piasek.", MsgType.Info);
            return true;
        }

        // ------------------------------------------------------------------ zawody łucznicze
        /// <summary>Zdrowie tarczy rośnie z poziomem postaci (żeby strzelanie było podobnie trudne na każdym etapie gry).</summary>
        public int ArenaTargetHp(int level) => R(10 + 2.45 * level + 0.02 * level * level);

        void SpawnArcheryTarget(ArenaBout b, int side, bool preferNear)
        {
            var center = ArenaContestCenter;
            int boarY = ArenaMark("boar_row", ArenaCenter).y;
            var spots = new List<P2>();
            var near = new List<P2>();
            for (int y = center.y - 8; y <= center.y - 5; y++)
                for (int offset = 1; offset <= ArenaArcheryHalfWidth; offset++)
                {
                    var p = new P2(center.x + side * offset, y);
                    if (y == boarY || !ArenaTargetSpotFree(p)) continue;
                    spots.Add(p);
                    if (offset <= 5 && center.y - y <= 6) near.Add(p);
                }
            if (spots.Count == 0) return;
            var rng0 = new Rng(state.seed + Rng.Hash("arena_t") + b.spawnSeq++ * 7919);
            var p0 = rng0.Pick(preferNear && near.Count > 0 ? near : spots);
            var m = ArenaSpawn("arena_target", p0, 1, 0, "target");
            if (m == null) return;
            m.hp = m.maxHp = ArenaTargetHp(b.level);
            m.arenaPoints = 2;
        }

        bool ArenaTargetSpotFree(P2 p) => level.map.GId(p.x, p.y) == "sand" && !level.Blocked(p.x, p.y) && level.ActorAt(p.x, p.y) == null;

        void SpawnArcheryBoar(ArenaBout b)
        {
            var row = ArenaMark("boar_row", ArenaCenter);
            int direction = b.rounds / 4 % 2 == 0 ? 1 : -1;
            if (b.rounds > 0) row.x -= direction * (ArenaArcheryHalfWidth + 1);
            if (!ArenaTargetSpotFree(row)) return;
            var m = ArenaSpawn("arena_target_boar", row, 1, 0, "boar");
            if (m == null) return;
            m.hp = m.maxHp = ArenaTargetHp(b.level) * 2;
            m.arenaPoints = ArenaBoarBonus;
            m.arenaDx = direction;
            m.flipX = direction < 0;
        }

        void RestockArcheryTargets(ArenaBout b, bool restockBoar)
        {
            var center = ArenaContestCenter;
            int left = 0, right = 0;
            bool nearLeft = false, nearRight = false;
            foreach (var m in ArenaActors("target"))
            {
                bool near = Math.Abs(m.x - center.x) <= 5 && center.y - m.y <= 6;
                if (m.x < center.x) { left++; nearLeft |= near; }
                else { right++; nearRight |= near; }
            }
            for (int i = left; i < 4; i++) SpawnArcheryTarget(b, -1, i == left && !nearLeft);
            for (int i = right; i < 4; i++) SpawnArcheryTarget(b, 1, i == right && !nearRight);
            if (restockBoar)
            {
                foreach (var m in ArenaActors("boar")) return;
                SpawnArcheryBoar(b);
            }
        }

        void ArcheryTick(ArenaBout b)
        {
            // dzik na linie: krok w bok co rundę, na końcu piasku zawraca
            int center = ArenaContestCenter.x;
            foreach (var m in ArenaActors("boar"))
            {
                var next = new P2(m.x + m.arenaDx, m.y);
                if (Math.Abs(next.x - center) > ArenaArcheryHalfWidth + 1 || !ArenaTargetSpotFree(next))
                {
                    m.arenaDx = -m.arenaDx;
                    next = new P2(m.x + m.arenaDx, m.y);
                }
                if (ArenaTargetSpotFree(next)) { m.x = next.x; m.y = next.y; m.flipX = m.arenaDx < 0; }
            }
            if (b.rounds < b.roundsMax) RestockArcheryTargets(b, b.rounds % 4 == 0);
        }

        // ------------------------------------------------------------------ Próba Żywiołów
        public int ArenaChocholHp(int level) => R(11 + 2.2 * level + 0.025 * level * level);

        static readonly string[] MagicWaves =
        {
            "arena_chochol", "arena_chochol", "arena_chochol_wet", "arena_chochol", "arena_chochol_iron",
            "arena_chochol_wet", "arena_chochol_iron", "arena_chochol_wet", "arena_chochol", "arena_chochol_wet"
        };
        public const int MagicWaveEvery = 3;

        void MagicWave(ArenaBout b)
        {
            int wave = b.wave++;
            int row = ArenaMark("magic_row", ArenaContestCenter).y;
            var waveRng = new Rng(state.seed + Rng.Hash("arena_magic_wave") + b.startDay * 1009L + wave * 104729L);
            string id = b.level >= 15 && wave == 5 ? "arena_chochol_iron" : MagicWaves[wave % MagicWaves.Length];
            for (int lane = 0; lane <= ArenaRivalCount; lane++)
            {
                int center = ArenaStation(lane).x;
                var spots = new List<P2>();
                for (int x = center - ArenaStationHalfWidth; x <= center + ArenaStationHalfWidth; x++)
                    for (int y = row - 1; y <= row + 1; y++)
                    {
                        var spot = new P2(x, y);
                        if (ArenaTargetSpotFree(spot)) spots.Add(spot);
                    }
                if (spots.Count > 0) SpawnChochol(b, id, waveRng.Pick(spots), lane);
            }
        }

        void SpawnChochol(ArenaBout b, string id, P2 p, int lane)
        {
            var m = ArenaSpawn(id, p, 1, 0, "chochol");
            if (m == null) return;
            int hp = ArenaChocholHp(b.level);
            m.hp = m.maxHp = id == "arena_chochol_iron" ? hp * 8 / 5 : hp;
            m.arenaLane = lane;
            m.arenaPoints = id == "arena_chochol_iron" ? 3 : id == "arena_chochol_wet" ? 2 : 1;
        }

        void MagicTick(ArenaBout b)
        {
            int line = ArenaContestLine;
            // chochoły jadą na południe – kto dojedzie do linii, traci punkty
            var list = new List<MonsterActor>(ArenaActors("chochol"));
            list.Sort((p, q) => q.y.CompareTo(p.y));
            foreach (var m in list)
            {
                if (b.rounds % 2 == 1 && m.def.id == "arena_chochol_iron") continue;   // okuty jest ciężki – jedzie co drugą rundę
                var next = new P2(m.x, m.y + 1);
                if (!ArenaTargetSpotFree(next)) continue;
                m.x = next.x; m.y = next.y;
                if (m.y >= line)
                {
                    AddArenaPoints(b, m.arenaLane, -1);
                    Fx("arena_penalty", m.Pos, m.Pos, actorUid: m.uid, scoreLane: m.arenaLane, scoreDelta: -1);
                    if (m.arenaLane == 0) Msg(m.def.name + " dojeżdża do linii – tracisz punkt (razem " + b.score + ").", MsgType.Bad);
                    MarkDead(m, null);
                }
            }
            if (b.rounds + 7 < b.roundsMax && b.rounds % MagicWaveEvery == 0) MagicWave(b);
        }

        // ------------------------------------------------------------------ turniej rycerski
        static readonly string[] TourneyFoes = { "arena_tourney_1", "arena_tourney_2", "arena_tourney_3" };
        public int TourneyFoeLevel(int round)
        {
            int r = U.Clamp(round, 1, ArenaTourneyRounds);
            int lateRoundBonus = (r - 1) * Math.Max(0, (state.pc.level - 8) / 7) / 2;
            return Math.Max(db.Monster(TourneyFoes[r - 1]).level, state.pc.level - ArenaTourneyRounds + r + lateRoundBonus);
        }
        public string TourneyFoeName(int round) => db.Monster(TourneyFoes[U.Clamp(round, 1, 3) - 1])?.name ?? "rycerz";

        void SpawnTourneyFoe(ArenaBout b)
        {
            int r = U.Clamp(b.round, 1, 3);
            b.level = TourneyFoeLevel(r);
            var at = ArenaMark("arena_foe", ArenaCenter);
            if (P2.Cheb(at, player.Pos) < 8) at = ArenaMark("arena_player", ArenaCenter);   // rycerz wychodzi z drugiego końca szranków
            if (P2.Cheb(at, player.Pos) < 8) at = new P2(ArenaCenter.x, ArenaCenter.y - 8);
            ArenaSpawn(TourneyFoes[r - 1], at, b.level, 30, "fighter");
        }

        void TourneyNextRound(ArenaBout b)
        {
            b.result = null;
            b.round++;
            foreach (var m in new List<MonsterActor>(ArenaActors())) MarkDead(m, null);
            player.statuses.RemoveAll(s => { var sd = db.Status(s.id); return sd != null && !sd.good && s.id != "grave_scent"; });
            stats.Recalc();
            int floor = (int)Math.Ceiling(stats.MaxHp * 0.75);
            if (state.pc.hp < floor) state.pc.hp = floor;
            SpawnTourneyFoe(b);
            Msg("Halszka przemywa ci rany między walkami. Herold: „Runda " + b.round + "! " + TourneyFoeName(b.round) + "!”", MsgType.Lore);
        }

        void FinishTourney(ArenaBout b, bool won)
        {
            var c = ArenaContestDef("tourney");
            int wins = b.round - 1 + (won ? 1 : 0);
            int place = wins >= ArenaTourneyRounds ? 1 : wins == 2 ? 2 : wins == 1 ? 3 : 4;
            ContestPrize(c, b, place, place == 1 ? "Zwyciężasz w turnieju rycerskim Festiwalu Łowieckiego!" : "Turniej rycerski: wygrane walki – " + wins + " z " + ArenaTourneyRounds + ".");
        }

        static int ArenaScoredPlace(ArenaBout b)
        {
            int place = 1;
            foreach (int score in b.rivalScores) if (score >= b.score) place++;
            return place;
        }

        void FinishScoredContest(ArenaBout b)
        {
            var c = ArenaContestDef(b.kind);
            var rivals = b.kind == "archery" ? ArcheryRivals : MagicRivals;
            b.rivalScores ??= new int[ArenaRivalCount];
            int place = ArenaScoredPlace(b);
            var parts = new List<string>();
            for (int i = 0; i < rivals.Length; i++) parts.Add(rivals[i].shortName + " " + b.rivalScores[i]);
            Msg("Wyniki · Ty " + b.score + " · " + string.Join(" · ", parts) + " pkt.", MsgType.Info);
            ContestPrize(c, b, place, place == 1 ? c.name + ": pierwsze miejsce!" : c.name + ": miejsce " + place + ".");
        }

        void ContestPrize(ArenaContest c, ArenaBout b, int place, string headline)
        {
            var a = Arena;
            Msg(headline, place == 1 ? MsgType.Good : MsgType.Info);
            U.Add(a.festivalPlaces, c.id + "_" + place, 1);
            a.pendingGold += ArenaContestGold(c, place, b.stake);
            switch (place)
            {
                case 1:
                    if (!a.trophies.Contains(c.id)) { a.trophies.Add(c.id); a.pendingPrize = c.trophy; }
                    AddRep("ligort", RepGain(c.rep));
                    Msg("Trybuny wiwatują. Nagrodę odbierzesz u Mistrza Igrzysk.", MsgType.Good);
                    break;
                case 2: Msg("Drugie miejsce – sakiewka czeka u Mistrza Igrzysk.", MsgType.Good); break;
                case 3: Msg("Trzecie miejsce – wpisowe wraca do ciebie (u Mistrza Igrzysk).", MsgType.Info); break;
                default: Msg("Bez nagrody. Za rok pójdzie lepiej.", MsgType.Info); break;
            }
        }

        // ================================================================= trybuny i HUD
        long lastCheerTurn = -100;

        /// <summary>W czasie walki widzowie krzyczą częściej niż zwykle mieszkańcy (z dalszych ław też).</summary>
        bool ArenaCrowdBark()
        {
            if (!ArenaCrowdWatching) return false;
            long turn = now / 100;
            if (turn - lastCheerTurn < 4 || !rng.Chance(0.35)) return true;
            var cands = new List<NpcActor>();
            foreach (var a in level.actors)
                if (a is NpcActor n && !n.dead && !n.hostile && n.role == "spectator" && CanSee(n) && P2.Cheb(n.Pos, player.Pos) <= 14) cands.Add(n);
            if (cands.Count == 0) return true;
            string prefix = "arena_cheer_";
            if (state.pc.hp < stats.MaxHp * 0.45f) prefix = "arena_cheer_low_";
            else foreach (var m in ArenaActors("fighter")) if (m.hp < m.maxHp * 0.45f && rng.Chance(0.5)) { prefix = "arena_cheer_foe_low_"; break; }
            var lines = new List<string>();
            CollectTexts(lines, prefix);
            if (lines.Count == 0) return true;
            var npc = rng.Pick(cands);
            string line = Substitute(PickVariant(rng.Pick(lines)));
            lastCheerTurn = turn;
            Fx("say", npc.Pos, npc.Pos, line, "#ffffff");
            return true;
        }

        /// <summary>Wiersz stanu walki u góry ekranu (jak przy starciach z celem).</summary>
        public string ArenaStatus()
        {
            var b = ArenaBoutNow;
            if (b == null || !InArenaLevel) return null;
            if (!b.started) return IsScoredContest(b) ? ArenaContestDef(b.kind).name + (b.kind == "archery" ? "\nPodejdź do linii strzeleckiej" : "\nWejdź na złote stanowisko")
                : "Zapisan" + (state.pc.gender == "f" ? "a" : "y") + " na walkę – krata stoi otwarta, wejdź na piasek";
            switch (b.kind)
            {
                case "archery":
                case "magic":
                    {
                        var rivals = b.kind == "archery" ? ArcheryRivals : MagicRivals;
                        int leader = 0;
                        for (int i = 1; i < rivals.Length; i++)
                            if (b.rivalScores[i] > b.rivalScores[leader]) leader = i;
                        int best = b.rivalScores[leader];
                        string status = ArenaContestDef(b.kind).name + "\nRunda " + Math.Min(b.rounds + 1, b.roundsMax)
                            + "/" + b.roundsMax + " · Ty " + b.score + " pkt";
                        if (b.score != 0 || best != 0)
                        {
                            status += " · " + ArenaScoredPlace(b) + ". miejsce";
                            if (best >= b.score) status += "\nDo pobicia · " + rivals[leader].shortName + " " + best + " pkt";
                        }
                        return status;
                    }
            }
            string head = b.kind == "tourney" ? "Turniej rycerski · runda " + b.round + "/" + ArenaTourneyRounds : "Walka " + b.tier + "/" + ArenaTiers.Length;
            var foes = new List<MonsterActor>();
            foreach (var m in ArenaActors("fighter")) if (m.summoner == null) foes.Add(m);
            string foe = foes.Count == 1 ? foes[0].def.name.Split(',')[0] + " " + foes[0].hp + "/" + foes[0].maxHp + " PZ" : "przeciwnicy: " + foes.Count;
            return head + " · " + foe;
        }

        /// <summary>Obiekty Amfiteatru: krata Bramy Żywota (wejście na piasek tylko po zapisie), Brama Bestii, księga zwycięzców.</summary>
        void ArenaObject(MapObject o)
        {
            switch (o.data)
            {
                case "arena_portcullis":
                    if (ArenaBoutNow != null) { Msg("Krata jest opuszczona – walka trwa.", MsgType.Info); return; }
                    Msg("Krata Bramy Żywota jest opuszczona. Na piasek wychodzi się tylko po zapisie u Mistrza Igrzysk.", MsgType.Info);
                    return;
                case "arena_beastgate":
                    Msg("Brama Bestii. Zza krat dochodzi pomruk, chrobot pazurów i zapach mokrej sierści.", MsgType.Lore);
                    return;
                case "arena_book":
                    {
                        int won = ArenaBeaten;
                        string champ = ArenaChampion ? Substitute("Na ostatniej stronie, pod imieniem Ulryka Kruka, ktoś dopisał świeżym atramentem twoje imię – {g:Mistrz|Mistrzyni} Areny.") : "Na ostatniej stronie: „Ulryk Kruk, Mistrz Areny” – i siedem lat podkreśleń.";
                        Msg("Księga zwycięzców Amfiteatru. " + (won > 0 ? "Twoje imię stoi przy " + won + " z " + ArenaTiers.Length + " walk. " : "") + champ, MsgType.Lore);
                        return;
                    }
            }
            if (!string.IsNullOrEmpty(o.name)) Msg(o.name, MsgType.Lore);
        }

        // ================================================================= cyrulik
        /// <summary>Opatrunek u cyrulika Amfiteatru: 5 + połowa brakującego zdrowia (zaokrąglone do 5), usuwa krwawienie, truciznę, oparzenia i inne dolegliwości ciała.</summary>
        public int ArenaHealPrice()
        {
            int missing = Math.Max(0, stats.MaxHp - state.pc.hp);
            return RoundTo5(5 + missing / 2.0);
        }

        static readonly HashSet<string> MedicCures = new HashSet<string> { "bleed", "poison", "burning", "chill", "frozen", "slow", "weakened", "stun", "root", "blind", "shocked", "confused", "corroded", "sundered" };
        public bool ArenaHealNeeded => state.pc.hp < stats.MaxHp || player.statuses.Exists(s => MedicCures.Contains(s.id));

        void ArenaMedic()
        {
            int price = ArenaHealPrice();
            if (!ArenaHealNeeded) { Msg("Nie ma czego opatrywać.", MsgType.Info); return; }
            if (state.pc.gold < price) { Msg("Opatrunek kosztuje " + Money(price) + ".", MsgType.Bad); return; }
            state.pc.gold -= price;
            state.pc.hp = stats.MaxHp;
            player.statuses.RemoveAll(s => MedicCures.Contains(s.id));
            stats.Recalc();
            state.pc.hp = stats.MaxHp;
            AdvanceTimeMinutes(20);
            Msg("Halszka opatruje cię za " + Money(price) + ". Rany zszyte, ciało jak nowe.", MsgType.Good);
        }
    }
}
