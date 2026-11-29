// Arthalion RPG - pościg w drodze (część 70): osobny rzut dzienny (łowcy nagród, paladyni korony, inkwizytorzy) przed zwykłym spotkaniem
// oraz skalowanie ścigających z poziomem postaci (ScaledDef – jedno źródło prawdy dla walki i bestiariusza).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        // ================================================================= skalowanie
        readonly Dictionary<(string, int), MonsterDef> scaledDefs = new Dictionary<(string, int), MonsterDef>();

        /// <summary>Istota z tagiem „pursuer” (łowca nagród, paladyn, inkwizytor): jej statystyki rosną z poziomem postaci.</summary>
        public static bool IsPursuer(MonsterDef m) => m != null && m.tags.Contains("pursuer");

        /// <summary>Poziom ścigającego i mnożnik statystyk dla danego poziomu postaci (poziom bazowy = poziom w definicji).
        /// Łowca: poz. postaci + 1 (5–26), mnożnik max(0,6; 1 + 0,08×(poz. − 10)); jego łucznik – poziom łowcy − 3, ten sam mnożnik.
        /// Paladyn: max(14, poz. + 2), 1 + 0,06×(poz. − 14). Inkwizytor: poz. postaci (8–26), 1 + 0,07×(poz. − 8).</summary>
        internal static void PursuerScale(string id, int charLevel, out int level, out double mult)
        {
            switch (id)
            {
                case "bounty_hunter":
                case "hunter_archer":
                    {
                        int hl = U.Clamp(charLevel + 1, 5, 26);
                        level = id == "hunter_archer" ? hl - 3 : hl;
                        mult = Math.Max(0.6, 1 + 0.08 * (hl - 10));
                        return;
                    }
                case "paladin": level = Math.Max(14, charLevel + 2); mult = 1 + 0.06 * (level - 14); return;
                case "inquisitor": level = U.Clamp(charLevel, 8, 26); mult = 1 + 0.07 * (level - 8); return;
            }
            level = 0; mult = 1;
        }

        /// <summary>Granice poziomu ścigającego w całej grze (do dopisku „rośnie z twoim” w bestiariuszu).</summary>
        public (int min, int max) PursuerLevelRange(MonsterDef m)
        {
            PursuerScale(m.id, 1, out int lo, out _);
            PursuerScale(m.id, db.config.maxLevel, out int hi, out _);
            return (lo, hi);
        }

        public MonsterDef ScaledDef(MonsterDef m) => ScaledDef(m, state?.pc?.level ?? 1);

        /// <summary>Klon definicji ze statystykami dla poziomu postaci: PZ, obrażenia (atak; zdolności liczą się z ataku i poziomu), PD i złoto × mnożnik,
        /// celność +1 i unik +0,5 za każdy poziom ponad bazę. Dla istot bez tagu „pursuer” zwraca ten sam obiekt.</summary>
        public MonsterDef ScaledDef(MonsterDef m, int charLevel)
        {
            if (!IsPursuer(m)) return m;
            var key = (m.id, charLevel);
            if (scaledDefs.TryGetValue(key, out var cached)) return cached;
            PursuerScale(m.id, charLevel, out int level, out double mult);
            var c = m.Clone();
            int up = Math.Max(0, level - m.level);
            int R(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
            c.level = level;
            c.hp = Math.Max(1, R(m.hp * mult));
            c.attack.min = Math.Max(1, R(m.attack.min * mult));
            c.attack.max = Math.Max(c.attack.min, R(m.attack.max * mult));
            c.xp = R(m.xp * mult);
            c.gold = R(m.gold * mult);
            c.acc = m.acc + up;
            c.evasion = m.evasion + R(up * 0.5);
            if (m.id == "bounty_hunter" && level >= 18) c.armor = m.armor + 1;
            scaledDefs[key] = c;
            return c;
        }

        // ================================================================= łowcy nagród
        /// <summary>Królestwo z najwyższym listem gończym (królobójstwo = 999 pkt) i jego punkty; false, gdy nigdzie nie ma listu.</summary>
        public bool TopWanted(out string kingdom, out int points)
        {
            kingdom = null; points = 0;
            foreach (var k in KingdomIds)
            {
                int p = Regicide(k) ? WantedMax : WantedPoints(k);
                if (p > points) { points = p; kingdom = k; }
            }
            return kingdom != null;
        }

        /// <summary>Łapówka i perswazja działają na łowców tylko wtedy, gdy nie jesteś królobójcą.</summary>
        public bool HunterBribable => !AnyRegicide;

        public int HunterBounty() => TopWanted(out var k, out _) ? Bounty(k) : 0;

        /// <summary>Łapówka dla łowcy: nagroda × 1,0 (stopień 1) / 1,25 (stopień 2) / 1,5 (stopień 3 z pkt), po zniżce z Gładkiej mowy.</summary>
        public int HunterBribePrice()
        {
            if (!TopWanted(out var k, out _)) return 0;
            int tier = CrimeTier(k);
            double f = tier >= 3 ? 1.5 : tier == 2 ? 1.25 : 1.0;
            return FineCost((int)Math.Round(Bounty(k) * f));
        }

        /// <summary>Próg próby „To pomyłka (Ogłada)”: 160 + pkt/5 (atrybut × 10 ±15).</summary>
        public int HunterCheckThreshold() => 160 + (TopWanted(out _, out int pts) ? pts : 0) / 5;

        void HunterBribe()
        {
            int b = HunterBribePrice();
            if (!HunterBribable || state.pc.gold < b) { Msg("Nie masz tylu pieniędzy.", MsgType.Bad); return; }
            state.pc.gold -= b;
            Msg("Wsuwasz łowcy " + Money(b) + ". „Nie widziałem cię.” List gończy zostaje, ale następni dopiero za jakiś czas.", MsgType.Info);
            SetVar("hunter_next_day", Math.Max(Var("hunter_next_day"), state.time.day + 10));
        }

        /// <summary>Skład oddziału łowców: 100–299 pkt – łowca; 300–499 – łowca i jego łucznik; stopień 3 – dwóch łowców.</summary>
        public Dictionary<string, int> HunterSquad()
        {
            TopWanted(out _, out int pts);
            if (AnyRegicide || pts >= 500) return new Dictionary<string, int> { ["bounty_hunter"] = 2 };
            if (pts >= 300) return new Dictionary<string, int> { ["bounty_hunter"] = 1, ["hunter_archer"] = 1 };
            return new Dictionary<string, int> { ["bounty_hunter"] = 1 };
        }

        /// <summary>Oddział paladynów: 2, +1 od poz. 16, +1 od poz. 22.</summary>
        public int PaladinSquadSize() => 2 + (state.pc.level >= 16 ? 1 : 0) + (state.pc.level >= 22 ? 1 : 0);

        /// <summary>Inkwizytorzy: 1–2, +1 od poz. 16.</summary>
        int InquisitorSquadSize() => rng.Range(1, 2) + (state.pc.level >= 16 ? 1 : 0);

        /// <summary>Skład walki ze ścigającymi (liczba i gwarantowani); inne spotkania zostają bez zmian.</summary>
        void PursuitSquad(string encounterId, ref int count, ref Dictionary<string, int> must)
        {
            switch (encounterId)
            {
                case "inquisitors": count = InquisitorSquadSize(); break;
                case "bounty_hunters":
                    must = HunterSquad();
                    count = 0; foreach (var kv in must) count += kv.Value;
                    break;
                case "paladin_pursuit": count = PaladinSquadSize(); break;
            }
        }

        /// <summary>Ominięcie ścigających: kara do szansy i górna granica (łowcy −35, maks. 50%; inkwizytorzy −25, maks. 55%; paladyni −40, maks. 40%).</summary>
        internal static bool PursuitEvadeLimit(string encounterId, out int penalty, out int cap)
        {
            switch (encounterId)
            {
                case "bounty_hunters": penalty = 35; cap = 50; return true;
                case "inquisitors": penalty = 25; cap = 55; return true;
                case "paladin_pursuit": penalty = 40; cap = 40; return true;
            }
            penalty = 0; cap = 85; return false;
        }

        /// <summary>Udane ominięcie ścigających tylko odkłada pościg: następna próba najwcześniej za 2 dni (zamiast 4/5/3).</summary>
        void PursuitEvaded(string encounterId)
        {
            string v = encounterId == "bounty_hunters" ? "hunter_next_day" : encounterId == "paladin_pursuit" ? "paladin_next_day" : encounterId == "inquisitors" ? "inq_next_day" : null;
            if (v != null) SetVar(v, state.time.day + 2);
        }

        // ================================================================= rzut dzienny pościgu
        /// <summary>Szanse pościgu na odcinku (dzień drogi = standardDays): każde źródło p/dzień × mnożnik środka transportu,
        /// przeliczone na przebyty dystans. Nie na morzu i nie łodzią. Odstępy – zmienne *_next_day (pomija je ignoreSpacing).</summary>
        internal List<(string id, float chance)> PursuitChances(RouteDef r, string mode, string from, string to, float standardDays, bool ignoreSpacing = false)
        {
            var list = new List<(string id, float chance)>();
            if (r == null || mode == "ship" || mode == "boat" || r.type == "sea") return list;
            string eff = EffType(r, mode);
            if (eff == "sea") return list;   // brzegiem rzeki (pieszo, konno) – tylko łowcy; paladyni i inkwizytorzy jeżdżą traktami
            bool trail = eff == "road" || eff == "trail";
            float em = EncMult(mode);
            int day = state.time.day;
            void Add(string id, float p, string nextVar)
            {
                if (!ignoreSpacing && day < Var(nextVar)) return;
                float c = EncounterChanceOverDistance(Math.Min(1f, p * em), standardDays);
                if (c > 0) list.Add((id, c));
            }
            // łowcy nagród: najwyższy list ze wszystkich królestw
            if (TopWanted(out _, out int pts) && pts >= WantedPosterPoints)
                Add("bounty_hunters", AnyRegicide || pts >= 500 ? 0.14f : pts >= 300 ? 0.10f : 0.06f, "hunter_next_day");
            // paladyni korony: królobójstwo w królestwie odcinka (z którejkolwiek strony)
            if (trail && (Regicide(db.Location(from)?.kingdom) || Regicide(db.Location(to)?.kingdom)))
                Add("paladin_pursuit", 0.15f, "paladin_next_day");
            // inkwizytorzy: podejrzenie herezji
            float heresy = state.pc.heresy;
            if (trail && heresy >= InquisitionHeresy)
                Add("inquisitors", heresy >= 70 ? 0.10f : 0.06f, "inq_next_day");
            return list;
        }

        static float CombinedChance(List<(string id, float chance)> sources)
        {
            double none = 1;
            foreach (var s in sources) none *= 1 - s.chance;
            return (float)(1 - none);
        }

        /// <summary>Szansa pościgu na dzień drogi (w procentach) na odcinku – do planera podróży.</summary>
        public int PursuitDailyPercent(RouteDef r, string mode, string from, string to)
            => (int)Math.Round(CombinedChance(PursuitChances(r, mode, from, to, 1f, ignoreSpacing: true)) * 100);

        /// <summary>Rzut pościgu przed zwykłym spotkaniem. Gdy wypadnie, zwykłego spotkania tego dnia nie ma.</summary>
        internal bool RollPursuit(RouteDef r, string mode, string next, float standardDays)
        {
            var sources = PursuitChances(r, mode, state.worldNode, next, standardDays);
            if (sources.Count == 0 || !rng.Chance(CombinedChance(sources))) return false;
            var weights = new Dictionary<string, float>();
            foreach (var s in sources) weights[s.id] = s.chance;
            string id = rng.Weighted(weights);
            if (id == null || !db.encounters.TryGetValue(id, out var enc)) return false;
            int day = state.time.day;
            SetVar(id == "bounty_hunters" ? "hunter_next_day" : id == "paladin_pursuit" ? "paladin_next_day" : "inq_next_day",
                day + (id == "bounty_hunters" ? 4 : id == "paladin_pursuit" ? 5 : 3));
            var from = db.Location(state.worldNode);
            var to = db.Location(next);
            string biome = rng.Chance(0.5) ? (from?.biome ?? "plains") : (to?.biome ?? "plains");
            return StartTravelEvent(enc, r, mode, biome);
        }

        /// <summary>Kwestia ścigających przed walką (2–3 warianty w texts.json: pursuit_hunter_N, pursuit_paladin_N).</summary>
        string PursuitLine(string encounterId)
        {
            string prefix = encounterId == "bounty_hunters" ? "pursuit_hunter_" : encounterId == "paladin_pursuit" ? "pursuit_paladin_" : null;
            if (prefix == null) return null;
            var lines = new List<string>();
            CollectTexts(lines, prefix);
            return lines.Count == 0 ? null : Substitute(PickVariant(rng.Pick(lines)));
        }
    }
}
