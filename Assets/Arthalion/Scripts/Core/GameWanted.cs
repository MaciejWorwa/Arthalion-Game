// Arthalion RPG - list gończy (część 70): punkty i stopnie przestępstw w królestwie, grzywny i odsiadki wg stopnia,
// nagroda za głowę, królobójstwo i jego skutki dla wątku głównego.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public static readonly string[] KingdomIds = { "ligort", "galithia", "antryian", "mardania" };
        /// <summary>Limit punktów listu gończego w jednym królestwie.</summary>
        public const int WantedMax = 999;
        /// <summary>Nagroda za głowę królobójcy (stała).</summary>
        public const int RegicideBounty = 5000;
        /// <summary>Od tylu punktów list wisi na tablicach ogłoszeń i wysyła łowców nagród.</summary>
        public const int WantedPosterPoints = 100;

        /// <summary>Reputacja w królestwie mieści się w przedziale −100…100.</summary>
        public const int RepMin = -100, RepMax = 100;

        /// <summary>Zmiana reputacji w królestwie z ograniczeniem do −100…100.</summary>
        public void AddRep(string kingdom, int delta)
        {
            if (string.IsNullOrEmpty(kingdom)) return;
            state.reputation[kingdom] = U.Clamp(U.GetOr(state.reputation, kingdom) + delta, RepMin, RepMax);
        }

        /// <summary>Dawne zapisy mogły mieć reputację poza przedziałem (np. −151) – przycinamy przy wczytaniu.</summary>
        void ClampReputation()
        {
            foreach (var k in new List<string>(state.reputation.Keys)) state.reputation[k] = U.Clamp(state.reputation[k], RepMin, RepMax);
        }

        public int WantedPoints(string kingdom) => string.IsNullOrEmpty(kingdom) ? 0 : Var("wanted_" + kingdom);
        public bool Regicide(string kingdom) => !string.IsNullOrEmpty(kingdom) && Var("regicide_" + kingdom) > 0;
        public bool AnyRegicide { get { foreach (var k in KingdomIds) if (Regicide(k)) return true; return false; } }

        /// <summary>Stopień przestępstwa w królestwie: 3 – królobójstwo albo ≥ 500 pkt (wróg korony), 2 – nierozliczone zabójstwo,
        /// 1 – drobne wykroczenia (pkt &gt; 0), 0 – czysto.</summary>
        public int CrimeTier(string kingdom)
        {
            if (string.IsNullOrEmpty(kingdom)) return 0;
            int pts = WantedPoints(kingdom);
            if (Regicide(kingdom) || pts >= 500) return 3;
            if (pts <= 0) return 0;
            return Var("murder_" + kingdom) > 0 ? 2 : 1;
        }

        void AddWanted(string kingdom, int points)
        {
            if (string.IsNullOrEmpty(kingdom) || points <= 0) return;
            SetVar("wanted_" + kingdom, Math.Min(WantedMax, WantedPoints(kingdom) + points));
        }

        // ---- kwoty (przed FineCost): grzywna za stopień 1 i 2 z listu gończego
        public int FineTier1(int points) => 3 * points + 10 * state.pc.level;
        public int FineTier2(int points) => 4 * points + 20 * state.pc.level;
        public int HoursTier1(int points, int offences) => Math.Min(72, 12 + points / 5 + 6 * offences);
        public int HoursTier2(int points) => Math.Min(120, 24 + points / 4);

        /// <summary>Nagroda za głowę (bez zniżek): stopień 1–2 = grzywna z tabeli, stopień 3 z pkt = 5×pkt + 30×poz., królobójstwo = 5000.</summary>
        public int Bounty(string kingdom)
        {
            int tier = CrimeTier(kingdom), pts = WantedPoints(kingdom);
            if (tier == 0) return 0;
            if (Regicide(kingdom)) return RegicideBounty;
            if (tier >= 3) return 5 * pts + 30 * state.pc.level;
            return tier == 2 ? FineTier2(pts) : FineTier1(pts);
        }

        /// <summary>Grzywna z listu gończego (u strażnika w rozmowie i w oknie zatrzymania), po zniżce z Gładkiej mowy.</summary>
        public int WantedFine(string kingdom)
        {
            int pts = WantedPoints(kingdom);
            return FineCost(CrimeTier(kingdom) == 2 ? FineTier2(pts) : FineTier1(pts));
        }

        public static string CrimeTierName(int tier) => tier >= 3 ? "wróg korony" : tier == 2 ? "zabójstwo" : "drobne wykroczenia";

        /// <summary>Za ile dni list wygaśnie (−5 pkt na dzień); −1 – nigdy (królobójstwo).</summary>
        public int WantedDaysLeft(string kingdom) => Regicide(kingdom) ? -1 : (WantedPoints(kingdom) + 4) / 5;

        /// <summary>Wiersz do dymku reputacji: punkty, nagroda, rodzaj i czas wygaśnięcia (null, gdy czysto).</summary>
        public string WantedInfoText(string kingdom)
        {
            if (CrimeTier(kingdom) == 0) return null;
            int days = WantedDaysLeft(kingdom);
            return "List gończy: " + WantedPoints(kingdom) + " pkt – nagroda " + Money(Bounty(kingdom)) + " (" + CrimeTierName(CrimeTier(kingdom)) + "). "
                + (days < 0 ? "Wygaśnie: nigdy." : "Wygaśnie za " + days + " dni.");
        }

        /// <summary>Ogłoszenie z tablicy: list gończy z imieniem, rasą, profesją i nagrodą – w osadach królestwa z ≥ 100 pkt (null, gdy brak).</summary>
        public string WantedPosterText()
        {
            string kingdom = db.Location(state.location)?.kingdom;
            if (string.IsNullOrEmpty(kingdom) || (WantedPoints(kingdom) < WantedPosterPoints && !Regicide(kingdom))) return null;
            var c = state.pc;
            string race = db.races.TryGetValue(c.race ?? "", out var rd) ? rd.name : c.race;
            string prof = db.professions.TryGetValue(c.profession ?? "", out var pd) ? pd.name : c.profession;
            int tier = CrimeTier(kingdom);
            return "LIST GOŃCZY – " + KingdomName(kingdom) + "\nPoszukiwany" + (c.gender == "f" ? "a" : "") + ": " + c.name + ", " + (race ?? "").ToLowerInvariant() + ", " + (prof ?? "").ToLowerInvariant()
                + ".\nZarzut: " + (tier >= 3 ? (Regicide(kingdom) ? "królobójstwo" : "zdrada i rozbój") : tier == 2 ? "zabójstwo" : "napaść i rozbój")
                + ".\nNagroda za głowę: " + Money(Bounty(kingdom)) + ".";
        }

        // ---- strażnicy i świadkowie
        bool GuardsFighting()
        {
            foreach (var a in level.actors) if (a is NpcActor g && g.role == "guard" && !g.dead && g.hostile) return true;
            return false;
        }

        void HostileGuards()
        {
            foreach (var a in level.actors) if (a is NpcActor g && g.role == "guard" && !g.dead) g.hostile = true;
        }

        /// <summary>Strażnik (też paladyn przy tronie), który widzi gracza: ≤ 8 pól, linia wzroku, nie śpi.</summary>
        NpcActor GuardWitness(int reach = 8)
        {
            NpcActor best = null; int bd = int.MaxValue;
            foreach (var a in level.actors)
            {
                if (!(a is NpcActor g) || g.dead || g.hostile || g.role != "guard" || g.Has("sleep") || g.Has("stun") || g.Has("paralyze")) continue;
                int d = P2.Cheb(g.Pos, player.Pos);
                if (d > reach || d >= bd || !Fov.LineOfSight(level, g.Pos, player.Pos)) continue;
                best = g; bd = d;
            }
            return best;
        }

        /// <summary>Po rozliczeniu (grzywna, odsiadka, poddanie): zero punktów i znacznika zabójstwa w królestwie; ofiary w tej osadzie nie mają już „naliczonych” pkt.</summary>
        void ResetWanted(string kingdom)
        {
            if (!string.IsNullOrEmpty(kingdom)) { SetVar("wanted_" + kingdom, 0); SetVar("murder_" + kingdom, 0); }
            if (level != null) foreach (var a in level.actors) if (a is NpcActor n) n.crimeCharged = 0;
        }

        // ---- królobójstwo
        /// <summary>Gracz zabił króla: flaga, 999 pkt na stałe, reputacja −100 w królestwie (≤ −100) i −20 w pozostałych, wpis w dzienniku, wieść po świecie.</summary>
        void RegicideDeed(NpcActor king, string kingdom)
        {
            if (string.IsNullOrEmpty(kingdom)) kingdom = db.Npc(king.npcId)?.location is string home ? db.Location(home)?.kingdom : null;
            if (string.IsNullOrEmpty(kingdom)) return;
            SetVar("regicide_" + kingdom, 1);
            SetVar("murder_" + kingdom, 1);
            SetVar("wanted_" + kingdom, WantedMax);
            state.reputation[kingdom] = RepMin;
            foreach (var k in KingdomIds) if (k != kingdom) AddRep(k, -20);
            Msg("Popełniasz królobójstwo! Od tej chwili jesteś wrogiem korony: " + KingdomName(kingdom) + " nigdy ci tego nie wybaczy.", MsgType.Bad);
            Journal("{g:Zabiłem|Zabiłam} " + king.name + ". W królestwie " + KingdomName(kingdom) + " jestem {g:królobójcą|królobójczynią} – straż i paladyni będą mnie ścigać do końca życia, a łowcy nagród wyruszyli już w drogę.");
            Msg("Wieść o śmierci władcy (" + king.name + ") rozchodzi się po całym świecie. Nikt nie podaje ci już ręki.", MsgType.Lore);
            HostileGuards();
            CheckKingsDead();
        }

        /// <summary>Wejście do osady królestwa, w którym jesteś królobójcą: rozpoznają cię, straż i paladyni są od razu wrodzy.</summary>
        void AnnounceRegicide(string kingdom)
        {
            if (level == null || !level.settlement || level.depth != 0 || !Regicide(kingdom)) return;
            Msg("Rozpoznają cię – {g:królobójca|królobójczyni}!", MsgType.Bad);
            HostileGuards();
        }

        /// <summary>Wątek główny: gdy etap „capital” trwa, a wszyscy czterej królowie nie żyją, list nie ma komu trafić do rąk – etap zostaje zaliczony,
        /// a dalej prowadzi do Magistry Ilse w Elonhall (bez martwego zakończenia).</summary>
        void CheckKingsDead()
        {
            if (state?.quests == null || !CheckCond("quest:main=capital") || Var("capital_done") > 0) return;
            foreach (var k in new[] { "ladrigal", "falham", "eldric", "keldaros" }) if (Var("dead_" + k) == 0) return;
            RunScript("flag:capital_done", null);
            Journal("Wszyscy czterej władcy nie żyją – list z Durvanu nie ma już komu trafić do rąk. Skoro nie ma komu go oddać, zaniosę go prosto do Magistry Ilse Varn w Elonhall.");
        }
    }
}
