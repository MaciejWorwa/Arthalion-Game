// Arthalion RPG - jarmarki: każda osada z targiem ma jarmark co 2 miesiące (70 dni), zawsze przez 10 dni. W każdym królestwie
// jarmarki idą po kolei szlakiem z zachodu na wschód – kupcy jadą z jednego na drugi – a w Święto Plonów jarmark jest wszędzie naraz. Na jarmarku: zawody, kupiec jarmarczny
// i goście, którzy przyjeżdżają tylko na jarmark. Do tego wieści-tropy: podsłuchana plotka może dać wskazówkę i rozpocząć zadanie.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public const string HarvestFestival = "swieto_plonow";
        static readonly string[] FairNpcs = { "fair_contest", "fair_wilhelm", "fair_merchant", "fair_tobiasz", SaelorId };
        public const int ContestFee = 10;
        public const int FairLength = 10;                 // dni jarmarku – czas, by przyjąć zadanie, wykonać je i wrócić
        public const int FairCycle = 70;                  // co 2 miesiące w każdej osadzie z targiem

        public static bool HasFair(LocationDef l) => l != null && l.features.Contains("market");

        /// <summary>Przesunięcie jarmarku w cyklu: osady z targiem w królestwie po kolei z zachodu na wschód, równo rozłożone w 70 dniach
        /// (Ligort i Ant-Ryian mają jarmark prawie zawsze gdzieś blisko, Galithia w czasie wojny – raz w miesiącu).</summary>
        int FairPhase(LocationDef l)
        {
            var circuit = new List<LocationDef>();
            foreach (var o in db.locations.Values) if (HasFair(o) && o.kingdom == l.kingdom) circuit.Add(o);
            circuit.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : string.CompareOrdinal(a.id, b.id));
            int i = Math.Max(0, circuit.FindIndex(o => o.id == l.id));
            int offset = (int)(((Rng.Hash("fair_" + (l.kingdom ?? "none")) % FairCycle) + FairCycle) % FairCycle);
            return (offset + i * FairCycle / Math.Max(1, circuit.Count)) % FairCycle;
        }

        bool HarvestFairNow => CurrentFestival()?.id == HarvestFestival;

        /// <summary>Dzień jarmarku w osadzie (0 = pierwszy) albo −1, gdy jarmarku nie ma; nextIn – za ile dni zacznie się następny,
        /// daysLeft – ile dni jeszcze potrwa (z dzisiejszym). Święto Plonów: jarmark w każdej osadzie z targiem.</summary>
        public int FairDay(string loc, out int daysLeft, out int nextIn)
        {
            daysLeft = 0; nextIn = -1;
            var l = db.Location(loc);
            if (!HasFair(l)) return -1;
            int abs = Calendar.AbsDay(state.time);
            int cyc = FairCycle, k = ((abs - FairPhase(l)) % cyc + cyc) % cyc;
            if (HarvestFairNow)
            {
                var f = CurrentFestival();
                int left = f.dayTo - Calendar.DayOfMonth(state.time) + 1;
                daysLeft = k < FairLength ? Math.Max(left, FairLength - k) : left;
                return Calendar.DayOfMonth(state.time) - f.dayFrom;
            }
            if (k < FairLength) { daysLeft = FairLength - k; return k; }
            nextIn = cyc - k;
            return -1;
        }

        public bool FairActive(string loc) => FairDay(loc, out _, out _) >= 0;

        /// <summary>Jarmark trwa w tej osadzie (na powierzchni, nie w scenie).</summary>
        public bool FairHere => level != null && level.depth == 0 && !level.isEncounter && FairActive(level.locationId);

        /// <summary>Wiersz do panelu miejsca na mapie świata.</summary>
        public string FairInfo(string loc)
        {
            int d = FairDay(loc, out int left, out int next);
            if (d < 0 && next < 0) return null;
            if (d >= 0) return (HarvestFairNow ? "Wielki jarmark dożynkowy" : "Jarmark") + " – jeszcze " + left + " " + U.Plural(left, "dzień", "dni", "dni") + ".";
            return "Najbliższy jarmark za " + next + " " + U.Plural(next, "dzień", "dni", "dni") + ".";
        }

        /// <summary>{fairnews}: najbliższe jarmarki w królestwie (trwające i te, które zaczną się w ciągu 30 dni), bez bieżącej osady.</summary>
        string FairNews()
        {
            var here = db.Location(state.location);
            var list = new List<(int, string)>();
            foreach (var l in db.locations.Values)
            {
                if (!HasFair(l) || l.id == state.location || (here?.kingdom != null && l.kingdom != here.kingdom)) continue;
                int d = FairDay(l.id, out int left, out int next);
                if (d >= 0) list.Add((-left, l.name + " ma jarmark jeszcze przez " + left + " " + U.Plural(left, "dzień", "dni", "dni")));
                else if (next <= 30) list.Add((next, l.name + " zaczyna jarmark za " + next + " " + U.Plural(next, "dzień", "dni", "dni")));
            }
            if (list.Count == 0) return "w okolicy długo nie będzie żadnego jarmarku";
            list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return list.Count == 1 ? list[0].Item2 : list[0].Item2 + ", a " + list[1].Item2;
        }

        /// <summary>Goście jarmarku przy placu: starościna z zawodami, kupiec jarmarczny (w Ant-Ryianie Tobiasz, gdy jego wóz przetrwał bród),
        /// w Ligorcie Wilhelm Karawaniarz. Wilhelm z przyjętym zadaniem czeka w Marwen, także po jarmarku – aż wrócisz z wieściami.</summary>
        void ApplyFestival()
        {
            if (level == null || level.depth != 0 || level.isEncounter) return;
            var ld = db.Location(level.locationId);
            bool fair = FairHere;
            string merchant = Var("ford_wagon_saved") > 0 && ld?.kingdom == "antryian" ? "fair_tobiasz" : "fair_merchant";
            bool bellQuest = state.quests.TryGetValue("sq_bell_camp", out var bq) && !bq.done;
            bool wilhelm = bellQuest ? level.locationId == "marwen" : fair && ld?.kingdom == "ligort";
            var want = new HashSet<string>();
            if (fair) { want.Add("fair_contest"); want.Add(merchant); }
            if (wilhelm) want.Add("fair_wilhelm");
            if (ld?.id == SaelorLocation) want.Add(SaelorId);
            foreach (var a in level.actors)
                if (a is NpcActor n && !n.dead && Array.IndexOf(FairNpcs, n.npcId) >= 0 && !want.Contains(n.npcId)) n.dead = true;
            level.actors.RemoveAll(a => a.dead && a != player);
            if (want.Count == 0) return;
            var plaza = level.entries.TryGetValue("plaza", out var pl) ? pl : (level.entries.TryGetValue("start", out var st) ? st : new P2(level.map.w / 2, level.map.h / 2));
            var offs = new Dictionary<string, P2> { { "fair_contest", new P2(-3, 2) }, { "fair_wilhelm", new P2(3, 2) }, { "fair_merchant", new P2(0, 3) }, { "fair_tobiasz", new P2(0, 3) }, { SaelorId, new P2(4, -2) } };
            foreach (var id in want)
            {
                if (level.actors.Exists(a => a is NpcActor n && !n.dead && n.npcId == id)) continue;
                var p = plaza + offs[id];
                CreateNpc(id, null, null, p.x, p.y, null, null, null, id == "fair_contest" ? ContestHostName(ld) : null, false, null);
            }
        }

        /// <summary>Starościna jarmarku – w każdej osadzie inna, ale zawsze ta sama w danej osadzie.</summary>
        string ContestHostName(LocationDef ld)
        {
            string race = ld != null && ld.races.Count > 0 ? ld.races[0] : "human";
            if (!db.races.TryGetValue(race, out var rd) || rd.femaleNames.Count == 0) return null;
            return "Starościna " + rd.femaleNames[(int)(((Rng.Hash("host_" + ld.id) % rd.femaleNames.Count) + rd.femaleNames.Count) % rd.femaleNames.Count)];
        }

        internal static int FairContestPlace(int scoredPlace, int techniqueRoll)
            => Math.Max(scoredPlace, techniqueRoll <= 90 ? 1 : techniqueRoll <= 95 ? 2 : 3);

        /// <summary>Jarmarczne zawody (raz na jarmark w danej osadzie): atrybuty konkurencji, umiejętność i rzut k20 przeciw trzem rywalom.
        /// W Święto Plonów nagrody są większe, a zwycięzca dostaje dożynkowy wianuszek.</summary>
        public bool FairContest(string discipline)
        {
            string loc = state.location;
            if (!FairHere) { Msg("Zawody odbywają się tylko w czasie jarmarku.", MsgType.Info); return false; }
            int fd = FairDay(loc, out _, out _);
            string key = "contest_" + loc + "_" + (HarvestFairNow ? "h" + Calendar.Year(state.time) : (Calendar.AbsDay(state.time) - fd).ToString());
            if (Var(key) > 0) { Msg("Na tym jarmarku już {g:startowałeś|startowałaś}. Następna okazja – na kolejnym.", MsgType.Info); return false; }
            if (state.pc.gold < ContestFee) { Msg("Wpisowe wynosi " + Money(ContestFee) + ".", MsgType.Bad); return false; }
            state.pc.gold -= ContestFee;
            SetVar(key, 1);
            string name; int score;
            switch (discipline)
            {
                case "sila": name = "Rzut snopem"; score = stats.Attr("sila") * 4 + stats.Attr("kondycja") * 2; break;
                case "zrecznosc": name = "Strzelanie do wieńca"; score = stats.Attr("zrecznosc") * 3 + stats.Attr("percepcja") * 2 + (int)(stats.Skill("ranged") / 4); break;
                default: name = "Przyśpiewki"; discipline = "oglada"; score = stats.Attr("oglada") * 4 + stats.Attr("wola") * 2 + (int)(stats.Skill("trade") / 5); break;
            }
            score += rng.Range(1, 20);
            var rivals = new List<(string, int)>();
            var names = new[] { "Bartosz Kowalczyk", "Jagna z Młyna", "Wielki Mieszko", "Hanka Snopkówna", "Dobromir Łucznik", "Stary Wit" };
            var pick = new List<string>(names);
            for (int i = 0; i < 3; i++) { var n = rng.Pick(pick); pick.Remove(n); rivals.Add((n, rng.Range(38, 73))); }
            int scoredPlace = 1; foreach (var r in rivals) if (r.Item2 >= score) scoredPlace++;
            int place = FairContestPlace(scoredPlace, rng.Range(1, 100));
            // Lokata jest już rozstrzygnięta. Pokazujemy wyniki rywali zgodne z końcową kolejnością.
            rivals.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            string FormatScore(int result) => discipline == "sila" ? U.F(result / 10f, 1) + " m" : result + " pkt";
            var parts = new List<string>();
            for (int i = 0; i < rivals.Count; i++)
            {
                var rival = rivals[i];
                int shown = i < place - 1 ? Math.Max(rival.Item2, score + place - 1 - i) : rival.Item2;
                parts.Add(rival.Item1 + " " + FormatScore(shown));
            }
            Msg(name + ": twój wynik " + FormatScore(score) + " (" + string.Join(", ", parts) + ").", MsgType.Info);
            var ld = db.Location(loc);
            bool harvest = HarvestFairNow;
            string rep = ld?.kingdom != null ? ";rep:" + ld.kingdom + ":" + (harvest ? 3 : 2) : "";
            switch (place)
            {
                case 1:
                    RunScript((harvest ? "gold:100;give:harvest_wreath" : "gold:60") + rep, null);
                    Msg(harvest ? "Pierwsze miejsce! Starościna wkłada ci na głowę dożynkowy wianuszek, a tłum wiwatuje." : "Pierwsze miejsce! Tłum wiwatuje, a starościna wręcza ci sakiewkę.", MsgType.Good); break;
                case 2: RunScript(harvest ? "gold:40" : "gold:25", null); Msg("Drugie miejsce – sakiewka i oklaski.", MsgType.Good); break;
                case 3: RunScript("gold:10", null); Msg("Trzecie miejsce. Wpisowe wraca do sakiewki.", MsgType.Info); break;
                default: Msg("Czwarte miejsce. Na następnym jarmarku pójdzie lepiej.", MsgType.Info); break;
            }
            AdvanceTimeMinutes(60);
            return true;
        }

        // ------------------------------------------------------------------ kalendarz świąt
        /// <summary>Czy święto trwa dziś (niezależnie od tego, gdzie jest postać – dla kalendarza i postaci, które przyjeżdżają na święto).</summary>
        public bool FestivalOngoing(FestivalDef f) => f != null && (f.month < 0 || Calendar.Month(state.time) == f.month)
            && Calendar.DayOfMonth(state.time) >= f.dayFrom && Calendar.DayOfMonth(state.time) <= f.dayTo;

        public bool FestivalOngoing(string id) => FestivalOngoing(db.festivals.Find(f => f.id == id));

        /// <summary>Święta przypadające na dany dzień miesiąca (dzień 1–35).</summary>
        public List<FestivalDef> FestivalsOn(int month, int day)
        {
            var res = new List<FestivalDef>();
            foreach (var f in db.festivals) if ((f.month < 0 || f.month == month) && day >= f.dayFrom && day <= f.dayTo) res.Add(f);
            return res;
        }

        /// <summary>Za ile dni zacznie się święto (0 = trwa) i ile dni jeszcze potrwa (z dzisiejszym).</summary>
        public int DaysToFestival(FestivalDef f, out int daysLeft)
        {
            daysLeft = 0;
            if (FestivalOngoing(f)) { daysLeft = f.dayTo - Calendar.DayOfMonth(state.time) + 1; return 0; }
            int today = Calendar.DayOfYear(state.time);
            int start = Math.Max(0, f.month) * Calendar.DaysPerMonth + f.dayFrom - 1;
            return ((start - today) % Calendar.DaysPerYear + Calendar.DaysPerYear) % Calendar.DaysPerYear;
        }

        public static string FestivalDates(FestivalDef f)
        {
            string m = f.month >= 0 ? " " + Calendar.MonthsGen[f.month] : "";
            return (f.dayFrom == f.dayTo ? f.dayFrom.ToString() : f.dayFrom + "–" + f.dayTo) + m;
        }

        public string FestivalPlace(FestivalDef f) => !string.IsNullOrEmpty(f.place) ? f.place : f.kingdom != null ? KingdomName(f.kingdom) : "Cały Stary Kontynent";

        /// <summary>Wskazówka dla postaci (zadanie, jarmark) – gdy jej warunek jest spełniony.</summary>
        public string FestivalNote(FestivalDef f) => string.IsNullOrEmpty(f.note) || (!string.IsNullOrEmpty(f.noteCond) && !CheckCond(f.noteCond)) ? null : f.note;

        // ------------------------------------------------------------------ Festiwal Łowiecki: Saelor i prastary troll leśny
        public const string GreatHuntFestival = "festiwal_lowiecki", GreatHuntQuest = "sq_great_hunt", GreatHuntTroll = "ancient_forest_troll",
            GreatHuntForest = "bezkresna_puszcza", GreatHuntTrophy = "ancient_troll_beard", SaelorId = "hunter_saelor";

        bool GreatHuntInProgress => state.quests.TryGetValue(GreatHuntQuest, out var q) && !q.done && !q.failed;

        /// <summary>Saelor przyjeżdża do Kaldornu na Festiwal Łowiecki i czeka tam, aż zadanie się skończy; poza tym jest w Zielonej Grani.</summary>
        public string SaelorLocation => FestivalOngoing(GreatHuntFestival) || GreatHuntInProgress ? "kaldorn" : "zielona_gran";

        /// <summary>Prastary troll leśny wychodzi z gęstwiny Bezkresnej Puszczy tylko wtedy, gdy ktoś na niego poluje (etap „hunt”),
        /// daleko od wejść na mapę. Ubity nie wraca; broda (przedmiot fabularny) nie znika z ziemi.</summary>
        void ApplyGreatHunt(LocationDef ld)
        {
            if (ld?.id != GreatHuntForest || level == null || level.depth != 0 || level.isEncounter) return;
            if (!state.quests.TryGetValue(GreatHuntQuest, out var q) || q.done || q.failed || q.stage != "hunt") return;
            if (Var("great_hunt_troll_dead") > 0 || CountItem(GreatHuntTrophy) > 0) return;
            foreach (var a in level.actors) if (a is MonsterActor m && m.def.id == GreatHuntTroll && !m.dead) return;
            SpawnRareMonster(GreatHuntTroll, new Rng(state.seed + Rng.Hash("great_hunt")));
        }

        // ------------------------------------------------------------------ wieści-tropy
        /// <summary>Niepodsłuchany jeszcze trop dla tej osady i rozmówcy: klucze lead_&lt;lokacja&gt;_N, lead_&lt;królestwo&gt;_N, lead_any_N
        /// (warunek _if, akcja _act wykonywana przy pierwszym usłyszeniu).</summary>
        string PickLead(out string key)
        {
            key = null;
            var ld = db.Location(state.location);
            var cands = new List<string>();
            foreach (var prefix in new[] { ld != null ? "lead_" + ld.id + "_" : null, ld?.kingdom != null ? "lead_" + ld.kingdom + "_" : null, "lead_any_" })
            {
                if (prefix == null) continue;
                for (int i = 1; i <= 16; i++)
                {
                    string k = prefix + i;
                    if (!db.texts.ContainsKey(k) || Var("heard_" + k) > 0) continue;
                    if (db.texts.TryGetValue(k + "_if", out var cond) && !CheckCond(cond)) continue;
                    cands.Add(k);
                }
            }
            if (cands.Count == 0) return null;
            key = cands[0];
            return db.texts[key];
        }

        /// <summary>Trop usłyszany (w rozmowie albo podsłuchany w przelocie): zapisuje go i wykonuje jego akcję – wskazówka, zadanie, odkryte miejsce.</summary>
        void HearLead(string key, NpcActor npc)
        {
            SetVar("heard_" + key, 1);
            if (db.texts.TryGetValue(key + "_act", out var act) && !string.IsNullOrEmpty(act)) RunScript(act, npc);
        }
    }
}
