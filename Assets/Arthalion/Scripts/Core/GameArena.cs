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
        public float xpMult;         // PD = mnożnik × PD typowej istoty poziomu walki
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
        public const int ArenaArcheryRounds = 15, ArenaMagicRounds = 18, ArenaTourneyRounds = 3;

        public static readonly ArenaTier[] ArenaTiers =
        {
            new ArenaTier { n = 1, name = "Bójka z Podgrodzia", foes = new[] { "arena_brawler" }, baseLevel = 2, offset = -3, stake = 20, xpMult = 2.0f, yieldPct = 30,
                intro = "Z Podgrodzia, postrach trzech karczm – Bartold Kij!",
                blurb = "Na rozgrzewkę: rębajło z karczm Podgrodzia. Wali pałką na odlew – rzadko trafia, ale mocno.",
                hint = "Bartold bierze szeroki zamach i bije z całej siły. Nie daj się trafić, kiedy się zamierza. Gdy osłabnie, sam rzuci pałkę." },
            new ArenaTier { n = 2, name = "Wataha z Wilczych Borów", foes = new[] { "arena_wolf_alpha", "arena_wolf", "arena_wolf" }, baseLevel = 3, offset = -5, stake = 35, xpMult = 2.2f,
                intro = "Prosto z Wilczych Borów – wataha z siwym basiorem!",
                blurb = "Trzy wilki złapane na Festiwal: dwa młode i siwy basior. Wataha otacza i gryzie z boków.",
                hint = "Wilki atakują stadem. Nie daj się otoczyć: stań plecami do szranków albo za kamiennym słupem. Basior prowadzi watahę – kiedy padnie, reszcie odechciewa się walki." },
            new ArenaTier { n = 3, name = "Sieć i tarcza", foes = new[] { "arena_retiarius", "arena_murmillo" }, baseLevel = 5, offset = -1, stake = 55, xpMult = 2.4f, yieldPct = 30,
                intro = "Bracia Wręgowie! Jarost Sieciarz i Dobran Tarczownik!",
                blurb = "Para zawodowych gladiatorów: Jarost z siecią i trójzębem, Dobran z ciężką tarczą.",
                hint = "Jarost zarzuca sieć, a Dobran wtedy podchodzi i bije tarczą. Jarost jest szybki, ale łatwo go zranić – zajmij się nim pierwszy. Zza słupa siecią cię nie trafi." },
            new ArenaTier { n = 4, name = "Stary Grzmot", foes = new[] { "arena_bear" }, baseLevel = 6, offset = -2, stake = 80, xpMult = 2.6f,
                intro = "Postrach Bezkresnej Puszczy, pogromca śmiałków – Stary Grzmot!",
                blurb = "Niedźwiedź, ulubieniec trybun. Szarpie pazurami do krwi, a jego ryk odbiera odwagę.",
                hint = "Z Grzmotem nie wymienia się ciosów – jest silniejszy od ciebie. Uderz i odskocz, spowolnij go albo unieruchom. Kiedy zostanie mu niewiele sił, wpada w szał: wtedy trzymaj go na dystans." },
            new ArenaTier { n = 5, name = "Strzała z Zielonej Grani", foes = new[] { "arena_archer" }, baseLevel = 7, offset = 0, stake = 110, xpMult = 2.8f, yieldPct = 30, rep = 1,
                intro = "Z Zielonej Grani, szybsza od wiatru – Faelith Wiatrogon!",
                blurb = "Elfka z łukiem. Nie pozwala się dogonić: strzela, odskakuje i znów strzela.",
                hint = "Na otwartym piasku Faelith cię wystrzela. Idź od słupa do słupa, żeby nie miała czystego strzału. Gdy już jesteś przy niej, nie odpuszczaj – łuk albo czar też się przydadzą." },
            new ArenaTier { n = 6, name = "Królowa Kokonów", foes = new[] { "arena_spider_queen" }, baseLevel = 8, offset = -2, stake = 150, xpMult = 3.0f,
                intro = "Z jaskiń pod Wilczymi Borami – Królowa Kokonów!",
                blurb = "Olbrzymia pajęczyca, większa niż koń. Pluje jadem, oplata siecią i wypuszcza swoje młode.",
                hint = "Weź odtrutkę – jej jad zbiera się w ranach. Młode padają od jednego, dwóch ciosów, a ciosy obszarowe kładą je gromadą. W sieci nie da się chodzić, ale da się walczyć." },
            new ArenaTier { n = 7, name = "Mchobrody", foes = new[] { "arena_troll" }, baseLevel = 9, offset = -1, stake = 200, xpMult = 3.2f,
                intro = "Złowiony przez nagonkę Festiwalu – troll leśny Mchobrody!",
                blurb = "Troll leśny. Ciska kamieniami i tupie, a rany zarastają mu w oczach.",
                hint = "Troll leczy się bez przerwy – chyba że płonie. Olej ognisty na broń, płomienny czar, ognista bomba: póki ogień go trawi, rany się nie zamkną." },
            new ArenaTier { n = 8, name = "Rycerz z Akademii", foes = new[] { "arena_knight" }, baseLevel = 11, offset = 1, stake = 260, xpMult = 3.4f, yieldPct = 20, rep = 1,
                intro = "Mistrz szermierki Akademii Rycerskiej – Ser Otmar!",
                blurb = "Nauczyciel szermierki w pełnej płycie, z tarczą i szarżą, która zwala z nóg.",
                hint = "Ostrza ześlizgują się po płycie – obuch, przebicie pancerza albo czary gryzą go dużo lepiej. Szarżuje z kilku kroków: nie stój z nim w jednej linii na otwartym piasku." },
            new ArenaTier { n = 9, name = "Płomień Tigarusa", foes = new[] { "arena_fire_priest" }, baseLevel = 12, offset = 1, stake = 330, xpMult = 3.6f, yieldPct = 25,
                intro = "Kapłan Tigarusa, który ogniem sprawdza wiarę – Brat Żarogniew!",
                blurb = "Kapłan Tigarusa. Ciska ogniem, a płomienie spadają tam, gdzie przed chwilą stałeś.",
                hint = "Gdy Żarogniew zbiera moc, pola pod twoimi nogami się żarzą – zejdź z nich od razu. Ogłuszenie przerywa mu modlitwę. Ogień słabo go rani, mróz i woda – dużo lepiej. Odporność na ogień się przyda." },
            new ArenaTier { n = 10, name = "Mistrz Areny", foes = new[] { "arena_champion" }, baseLevel = 13, offset = 2, stake = 420, xpMult = 5.0f, yieldPct = 15, rep = 5,
                intro = "Siedem lat bez porażki! Mistrz Areny – Ulryk Kruk!",
                blurb = "Mistrz Areny od siedmiu lat. Zaczyna jak mur za tarczą; ranny odrzuca tarczę i staje się burzą stali.",
                hint = "Póki Ulryk trzyma tarczę, jest cierpliwy i trudno go zranić – oszczędzaj siły. Gdy ją odrzuci, robi się szybki i groźny: przed Wirem stali obraca biodra – wtedy odejdź. I pamiętaj: raz się podniesie." },
        };

        public static readonly ArenaContest[] ArenaContests =
        {
            new ArenaContest { id = "archery", name = "Zawody łucznicze", fee = 20, prize1 = 150, prize2 = 60, trophy = "festival_golden_arrow", rep = 2,
                blurb = "Strzelanie do słomianych tarcz i drewnianego dzika, ciągniętego na linie przez piasek.",
                rules = "Tylko łuk – kusze i broń palna zostają w przedsionku. Stoisz na stanowisku strzeleckim i nie przekraczasz linii. Na strzelanie jest " + ArenaArcheryRounds + " rund. Każde trafienie to punkt, strącona tarcza – tyle punktów, ile pól dzieli ją od stanowiska, a dzik – 12." },
            new ArenaContest { id = "tourney", name = "Turniej rycerski", fee = 40, prize1 = 250, prize2 = 100, trophy = "festival_tourney_ring", rep = 3,
                blurb = "Pieszy turniej na tępą broń: trzy walki z rycerzami Ligortu, jedna po drugiej.",
                rules = "Bez czarów, łuków, kusz i rzucania – tylko broń do walki wręcz. Rycerz, któremu zostanie mniej niż 30% zdrowia, poddaje się. Między walkami cyrulik opatruje rany (co najmniej do 75% zdrowia). Kto przegra, odpada." },
            new ArenaContest { id = "magic", name = "Próba Żywiołów", fee = 30, prize1 = 200, prize2 = 80, trophy = "festival_flame_crystal", rep = 2,
                blurb = "Pachołkowie ciągną przez piasek słomiane chochoły – trzeba je zniszczyć czarami, zanim dojadą.",
                rules = "Tylko zaklęcia – broń zostaje w przedsionku. Przez " + ArenaMagicRounds + " rund nadjeżdżają grupy chochołów: słomiane (2 pkt) palą się łatwo, nasączone (3 pkt) opierają się ogniowi, okute (4 pkt) – kamieniom, ale piorun przechodzi przez blachę. Chochoł, który dojedzie do linii, to −1 pkt. Próba jest dla tych, którzy noszą Znamię – czary bez niego na oczach trybun to herezja." },
        };

        public static ArenaTier ArenaTierDef(int n) => n >= 1 && n <= ArenaTiers.Length ? ArenaTiers[n - 1] : null;
        public static ArenaContest ArenaContestDef(string id) => Array.Find(ArenaContests, c => c.id == id);

        ArenaState Arena => state.arena ?? (state.arena = new ArenaState());

        // ================================================================= skalowanie
        static float ArenaHpCurve(int l) => 10 + 14f * l;
        static float ArenaDmgCurve(int l) => 2 + 1.6f * l;
        static int R(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        /// <summary>Klon istoty areny na danym poziomie: zdrowie i obrażenia wg krzywych typowej istoty (10 + 14×poz., 2 + 1,6×poz.),
        /// celność +1, unik +0,5 i pancerz +1/4 za każdy poziom ponad bazę (w dół – proporcjonalnie). Bez PD i łupów.</summary>
        public static MonsterDef ArenaScaled(MonsterDef m, int level)
        {
            var c = m.Clone();
            level = Math.Max(1, level);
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
            c.armor = up >= 0 ? m.armor + up / 4 : R(m.armor * (double)level / Math.Max(1, m.level));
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
            return Math.Max(0.3f, dmgK / powK);
        }

        /// <summary>Poziom przeciwników w walce n dla bieżącej postaci.</summary>
        public int ArenaTierLevel(int n)
        {
            var t = ArenaTierDef(n);
            return t == null ? 1 : Math.Min(db.config.maxLevel + 3, Math.Max(t.baseLevel, state.pc.level + t.offset));
        }

        static int RoundTo5(double v) => Math.Max(5, (int)Math.Round(v / 5.0) * 5);

        /// <summary>Wpisowe: bazowe przy poziomie bazowym, +6% za każdy poziom ponad bazę.</summary>
        public int ArenaStake(int n)
        {
            var t = ArenaTierDef(n);
            if (t == null) return 0;
            return RoundTo5(t.stake * (1 + 0.06 * Math.Max(0, ArenaTierLevel(n) - t.baseLevel)));
        }

        /// <summary>PD za pierwszą wygraną w walce n (u Mistrza Igrzysk).</summary>
        public int ArenaXp(int n)
        {
            var t = ArenaTierDef(n);
            return t == null ? 0 : R(t.xpMult * TypicalKillXp(ArenaTierLevel(n)));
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
            if (state.pc.gold < ArenaStake(n)) return "Wpisowe wynosi " + Money(ArenaStake(n)) + ".";
            return null;
        }

        /// <summary>Wychodzi na piasek do walki n (po zapłaceniu wpisowego). Po zdobyciu tytułu Mistrza każdą walkę można powtórzyć –
        /// za wygraną podwójne wpisowe, bez PD.</summary>
        public bool ArenaStartTier(int n)
        {
            string why = ArenaTierBlocker(n);
            if (why != null) { Msg(Substitute(why), MsgType.Bad); return false; }
            var t = ArenaTierDef(n);
            int lvl = ArenaTierLevel(n), stake = ArenaStake(n);
            state.pc.gold -= stake;
            var bout = new ArenaBout { kind = "tier", tier = n, level = lvl, stake = stake, rematch = ArenaTierStatus(n) == 2, startDay = state.time.day };
            BeginArenaBout(bout);
            Msg("Płacisz wpisowe: " + Money(stake) + ". Krata Bramy Żywota podnosi się z jękiem łańcuchów – tunel prowadzi na piasek.", MsgType.Info);
            return true;
        }

        /// <summary>Gracz przeszedł tunel i stanął na piasku: krata opada, a przeciwnicy wychodzą na szranki.</summary>
        void ArenaLaunch(ArenaBout b)
        {
            b.started = true;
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
                    Arena.festivalYear[b.kind] = Calendar.Year(state.time);
                    if (stats.WeaponStats.cls != "bow") SwapWeaponSets();
                    b.roundsMax = ArenaArcheryRounds;
                    for (int i = 0; i < 5; i++) SpawnArcheryTarget(b);
                    SpawnArcheryBoar(b);
                    Msg("Krata opada z hukiem. Herold: „Zawody łucznicze! " + ArenaArcheryRounds + " rund – strzelajcie!”", MsgType.Lore);
                    break;
                case "magic":
                    Arena.festivalYear[b.kind] = Calendar.Year(state.time);
                    b.roundsMax = ArenaMagicRounds;
                    MagicWave(b);
                    Msg("Krata opada z hukiem. Herold: „Próba Żywiołów! Kapłani, do dzieła – chochoły już jadą!”", MsgType.Lore);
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
                ArenaSpawn(id, foe + offs[i % offs.Length], l, t.yieldPct, "fighter");
            }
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
            if (role == "fighter") { m.aware = true; m.provoked = true; m.lastSeen = player.Pos; m.nextTime = now + 50; }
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

        /// <summary>Obrażenia istoty areny: punkty w zawodach, poddanie się ludzi, fazy walki. true – ApplyDamage ma zwrócić wynik bez odejmowania zdrowia.</summary>
        bool ArenaDamageHook(MonsterActor m, ref int final, Actor src)
        {
            var b = ArenaBoutNow;
            if (b == null || b.result != null) { final = 0; return true; }
            if (m.arenaRole == "target" || m.arenaRole == "boar" || m.arenaRole == "chochol")
            {
                if (src != player) { final = 0; return true; }
                b.score += 1;
                if (m.hp - final <= 0)
                {
                    b.score += m.arenaPoints;
                    m.hp = 0;
                    Fx("text", m.Pos, m.Pos, "+" + (m.arenaPoints + 1), "#ffd700");
                    Msg(m.def.name + " pada! +" + (m.arenaPoints + 1) + " pkt (razem " + b.score + ").", MsgType.Good);
                    MarkDead(m, "#d8c080");
                    b.downThisRound++;
                    return true;
                }
                return false;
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
                if (gate != null && player.y < gate.y) ArenaLaunch(b);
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
            b.downThisRound = 0;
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
                Msg("Przegrana. Krata się unosi – Halszka czeka w przedsionku, a Gotfryd wpisuje wynik do księgi. Wpisowe przepadło, ale możesz spróbować jeszcze raz.", MsgType.Bad);
                if (ArenaLosses(b.tier) == 1) Msg("Mistrz Igrzysk ma dla ciebie radę – zajrzyj do zapisów (okno Amfiteatru).", MsgType.Info);
                return;
            }
            a.wins++;
            a.pendingGold += b.stake * 2;
            bool first = !b.rematch && b.tier > a.beaten;
            if (first)
            {
                a.pendingXp += ArenaXp(b.tier);
                a.pendingTier = b.tier;
                a.beaten = b.tier;
            }
            Msg("Zwycięstwo! Herold wykrzykuje twoje imię, a trybuny wstają z ław. Krata się unosi – wygraną odbierzesz u Mistrza Igrzysk w przedsionku.", MsgType.Good);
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
            if (a.pendingXp > 0) GainXp(a.pendingXp, t != null ? "Amfiteatr: " + t.name : "Amfiteatr");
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
                Msg("Wychodzisz z Amfiteatru, zanim zaczęła się walka – Gotfryd zwraca wpisowe (" + Money(b.stake) + ").", MsgType.Info);
                return;
            }
            if (b.kind == "tier") { Arena.defeats++; U.Add(Arena.losses, b.tier.ToString(), 1); }
            Msg("Walka w Amfiteatrze przepada – wpisowe nie wraca.", MsgType.Bad);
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
                case "archery": for (int i = 0; i < 5; i++) SpawnArcheryTarget(b); SpawnArcheryBoar(b); break;
                case "magic": break;   // chochoły nadjadą z następną falą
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
                    if (kind == "ranged") return bow ? null : "Sędzia: w zawodach łuczniczych strzela się tylko z łuku.";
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
            if (b == null || !b.started || !InArenaLevel || (b.kind != "archery" && b.kind != "magic")) return false;
            var s = ArenaMark("arena_player", ArenaCenter);
            if (Math.Abs(to.x - s.x) <= 2 && to.y >= s.y - 1 && to.y <= s.y + 1) return false;
            Msg(b.kind == "archery" ? "Sędzia: nie wychodź ze stanowiska strzeleckiego." : "Sędzia: zostań na linii – chochoły jadą do ciebie.", MsgType.Info);
            return true;
        }

        // ================================================================= zawody festiwalowe
        public bool ArenaFestivalNow => FestivalOngoing(ArenaFestival);

        /// <summary>Wyniki rywali w zawodach (stałe w danym roku).</summary>
        public List<(string name, int score)> ArenaRivals(string contest)
        {
            var res = new List<(string, int)>();
            var rng0 = new Rng(state.seed + Rng.Hash("arena_rivals_" + contest + "_" + Calendar.Year(state.time)));
            (string, int, int)[] list = contest == "archery"
                ? new[] { ("Saelor z Zielonej Grani", 62, 72), ("Kasper Sokół, łucznik królewski", 48, 56), ("Borys z Przylesia", 34, 42) }
                : contest == "magic"
                ? new[] { ("Brat Żarogniew, kapłan Tigarusa", 26, 32), ("Siostra Wiesława, kapłanka Vinriego", 19, 24), ("Adept Akademii z Elonhall", 12, 17) }
                : new (string, int, int)[0];
            foreach (var (n, lo, hi) in list) res.Add((n, rng0.Range(lo, hi)));
            return res;
        }

        public bool ArenaContestDoneThisYear(string id) => state.arena != null && state.arena.festivalYear.TryGetValue(id, out var y) && y == Calendar.Year(state.time);

        public string ArenaContestBlocker(string id)
        {
            var c = ArenaContestDef(id);
            if (c == null) return "Nie ma takich zawodów.";
            if (!ArenaFestivalNow) return "Zawody odbywają się tylko w czasie Festiwalu Łowieckiego (1–7 Wichrznia).";
            if (ArenaContestDoneThisYear(id)) return "W tym roku już {g:startowałeś|startowałaś} w tych zawodach.";
            var b = ArenaStartBlocker();
            if (b != null) return b;
            if (state.pc.gold < c.fee) return "Wpisowe wynosi " + Money(c.fee) + ".";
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
            state.pc.gold -= c.fee;
            var b = new ArenaBout { kind = id, level = state.pc.level, stake = c.fee, startDay = state.time.day };
            BeginArenaBout(b);
            Msg("Płacisz wpisowe: " + Money(c.fee) + ". Krata Bramy Żywota podnosi się z jękiem łańcuchów – tunel prowadzi na piasek.", MsgType.Info);
            return true;
        }

        // ------------------------------------------------------------------ zawody łucznicze
        /// <summary>Zdrowie tarczy rośnie z poziomem postaci (żeby strzelanie było podobnie trudne na każdym etapie gry).</summary>
        public int ArenaTargetHp(int level) => R(5 + 2.2 * Math.Max(1, level));

        List<P2> ArcheryTargetSpots()
        {
            var res = new List<P2>();
            if (level == null) return res;
            var s = ArenaMark("arena_player", ArenaCenter);
            for (int y = 0; y < level.map.h; y++)
                for (int x = 0; x < level.map.w; x++)
                {
                    if (level.map.GId(x, y) != "sand" || level.Blocked(x, y) || level.ObjectAt(x, y) != null) continue;
                    int d = P2.Cheb(new P2(x, y), s);
                    if (y > s.y - 5 || d < 5 || d > 11) continue;
                    res.Add(new P2(x, y));
                }
            return res;
        }

        void SpawnArcheryTarget(ArenaBout b)
        {
            var s = ArenaMark("arena_player", ArenaCenter);
            var spots = ArcheryTargetSpots();
            spots.RemoveAll(p => level.ActorAt(p.x, p.y) != null || ArenaActorsNear(p, 1) || !Fov.LineOfSight(level, s, p) || p.y == ArenaMark("boar_row", new P2(0, -99)).y);
            if (spots.Count == 0) return;
            var rng0 = new Rng(state.seed + Rng.Hash("arena_t") + b.spawnSeq++ * 7919);
            var p0 = rng0.Pick(spots);
            var m = ArenaSpawn("arena_target", p0, 1, 0, "target");
            if (m == null) return;
            m.hp = m.maxHp = ArenaTargetHp(b.level);
            m.arenaPoints = P2.Cheb(p0, s);
        }

        void SpawnArcheryBoar(ArenaBout b)
        {
            var row = ArenaMark("boar_row", ArenaCenter);
            var m = ArenaSpawn("arena_target_boar", row, 1, 0, "boar");
            if (m == null) return;
            m.hp = m.maxHp = ArenaTargetHp(b.level) * 3 / 2;
            m.arenaPoints = 12;
            m.arenaDx = 1;
        }

        bool ArenaActorsNear(P2 p, int r)
        {
            foreach (var m in ArenaActors()) if (P2.Cheb(m.Pos, p) <= r) return true;
            return false;
        }

        void ArcheryTick(ArenaBout b)
        {
            // dzik na linie: krok w bok co rundę, na końcu piasku zawraca
            foreach (var m in new List<MonsterActor>(ArenaActors("boar")))
            {
                var next = new P2(m.x + m.arenaDx, m.y);
                if (level.map.GId(next.x, next.y) != "sand" || level.Blocked(next.x, next.y) || level.ActorAt(next.x, next.y) != null)
                {
                    m.arenaDx = -m.arenaDx;
                    next = new P2(m.x + m.arenaDx, m.y);
                }
                if (level.map.GId(next.x, next.y) == "sand" && !level.Blocked(next.x, next.y) && level.ActorAt(next.x, next.y) == null) { m.x = next.x; m.y = next.y; m.flipX = m.arenaDx < 0; }
            }
            // pachołkowie stawiają nowe tarcze w miejsce strąconych
            int targets = 0, boars = 0;
            foreach (var m in ArenaActors()) { if (m.arenaRole == "target") targets++; if (m.arenaRole == "boar") boars++; }
            if (b.rounds < b.roundsMax - 1)
            {
                for (int i = targets; i < 5; i++) SpawnArcheryTarget(b);
                if (boars == 0 && b.rounds % 4 == 0) SpawnArcheryBoar(b);
            }
        }

        // ------------------------------------------------------------------ Próba Żywiołów
        public int ArenaChocholHp(int level) => R(8 + 1.8 * Math.Max(1, level));

        static readonly string[][] MagicWaves =
        {
            new[] { "arena_chochol", "arena_chochol", "arena_chochol" },
            new[] { "arena_chochol", "arena_chochol_wet", "arena_chochol", "arena_chochol" },
            new[] { "arena_chochol_wet", "arena_chochol_iron", "arena_chochol_wet" },
            new[] { "arena_chochol", "arena_chochol_iron", "arena_chochol", "arena_chochol_wet" },
            new[] { "arena_chochol_iron", "arena_chochol_wet", "arena_chochol_iron", "arena_chochol" },
        };
        public const int MagicWaveEvery = 3;

        void MagicWave(ArenaBout b)
        {
            int wave = b.wave++;
            if (wave >= MagicWaves.Length) return;
            var s = ArenaMark("arena_player", ArenaCenter);
            var row = ArenaMark("magic_row", new P2(s.x, Math.Max(1, s.y - 12)));
            var rng0 = new Rng(state.seed + Rng.Hash("arena_wave") + wave * 104729);
            int cx = row.x + rng0.Range(-5, 5);
            var ids = MagicWaves[wave];
            var offs = new[] { new P2(0, 0), new P2(1, -1), new P2(-1, -1), new P2(2, 0), new P2(-2, 0) };
            for (int i = 0; i < ids.Length; i++)
            {
                var p = new P2(cx + offs[i].x, row.y + offs[i].y);
                if (level.map.GId(p.x, p.y) != "sand" || level.Blocked(p.x, p.y) || level.ActorAt(p.x, p.y) != null)
                {
                    var alt = FindFreeSpotNear(p, q => level.map.GId(q.x, q.y) == "sand" && q.y <= row.y + 1);
                    if (alt == null) continue;
                    p = alt.Value;
                }
                var m = ArenaSpawn(ids[i], p, 1, 0, "chochol");
                if (m == null) continue;
                int hp = ArenaChocholHp(b.level);
                if (ids[i] == "arena_chochol_iron") hp = hp * 8 / 5;
                m.hp = m.maxHp = hp;
                m.arenaPoints = ids[i] == "arena_chochol_iron" ? 3 : ids[i] == "arena_chochol_wet" ? 2 : 1;
            }
        }

        void MagicTick(ArenaBout b)
        {
            var s = ArenaMark("arena_player", ArenaCenter);
            int line = s.y - 2;
            // chochoły jadą na południe – kto dojedzie do linii, traci punkty
            var list = new List<MonsterActor>(ArenaActors("chochol"));
            list.Sort((p, q) => q.y.CompareTo(p.y));
            foreach (var m in list)
            {
                if (b.rounds % 2 == 1 && m.def.id == "arena_chochol_iron") continue;   // okuty jest ciężki – jedzie co drugą rundę
                var next = new P2(m.x, m.y + 1);
                if (level.Blocked(next.x, next.y) || level.ActorAt(next.x, next.y) != null)
                {
                    int side = m.x < s.x ? 1 : -1;
                    var diag = new P2(m.x + side, m.y + 1);
                    if (!level.Blocked(diag.x, diag.y) && level.ActorAt(diag.x, diag.y) == null) next = diag; else continue;
                }
                m.x = next.x; m.y = next.y;
                if (m.y >= line)
                {
                    b.score -= 1;
                    Fx("text", m.Pos, m.Pos, "−1", "#ff7070");
                    Msg(m.def.name + " dojeżdża do linii – tracisz punkt (razem " + b.score + ").", MsgType.Bad);
                    MarkDead(m, null);
                }
            }
            if (b.rounds % MagicWaveEvery == 0) MagicWave(b);
        }

        // ------------------------------------------------------------------ turniej rycerski
        static readonly string[] TourneyFoes = { "arena_tourney_1", "arena_tourney_2", "arena_tourney_3" };
        public int TourneyFoeLevel(int round) => Math.Max(4 + round, state.pc.level - 3 + round);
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
            ContestPrize(c, place, place == 1 ? "Zwyciężasz w turnieju rycerskim Festiwalu Łowieckiego!" : "Turniej rycerski: wygrane walki – " + wins + " z " + ArenaTourneyRounds + ".");
        }

        void FinishScoredContest(ArenaBout b)
        {
            var c = ArenaContestDef(b.kind);
            var rivals = ArenaRivals(b.kind);
            int place = 1;
            foreach (var r in rivals) if (r.score >= b.score) place++;
            var parts = new List<string>();
            foreach (var r in rivals) parts.Add(r.name + " – " + r.score);
            Msg(c.name + ": twój wynik " + b.score + " pkt (" + string.Join(", ", parts) + ").", MsgType.Info);
            ContestPrize(c, place, place == 1 ? c.name + ": pierwsze miejsce!" : c.name + ": miejsce " + place + ".");
        }

        void ContestPrize(ArenaContest c, int place, string headline)
        {
            var a = Arena;
            Msg(headline, place == 1 ? MsgType.Good : MsgType.Info);
            U.Add(a.festivalPlaces, c.id + "_" + place, 1);
            switch (place)
            {
                case 1:
                    a.pendingGold += c.prize1;
                    if (!a.trophies.Contains(c.id)) { a.trophies.Add(c.id); a.pendingPrize = c.trophy; }
                    AddRep("ligort", RepGain(c.rep));
                    Msg("Trybuny wiwatują. Nagrodę odbierzesz u Mistrza Igrzysk.", MsgType.Good);
                    break;
                case 2: a.pendingGold += c.prize2; Msg("Drugie miejsce – sakiewka czeka u Mistrza Igrzysk.", MsgType.Good); break;
                case 3: a.pendingGold += c.fee; Msg("Trzecie miejsce – wpisowe wraca do ciebie (u Mistrza Igrzysk).", MsgType.Info); break;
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
            if (!b.started) return "Zapisan" + (state.pc.gender == "f" ? "a" : "y") + " na walkę – krata stoi otwarta, wejdź na piasek";
            switch (b.kind)
            {
                case "archery":
                case "magic":
                    {
                        var rivals = ArenaRivals(b.kind);
                        string best = rivals.Count > 0 ? " · do pobicia: " + rivals[0].name.Split(',')[0] + " " + rivals[0].score : "";
                        return (b.kind == "archery" ? "Zawody łucznicze" : "Próba Żywiołów") + " · " + b.score + " pkt · runda " + Math.Min(b.rounds + 1, b.roundsMax) + "/" + b.roundsMax + best;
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
