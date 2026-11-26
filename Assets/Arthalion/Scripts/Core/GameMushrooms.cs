// Arthalion RPG - olbrzymie świecące grzyby: zeskrobywanie świecącego nalotu (składnik kategorii Światło),
// ryzyko halucynacji i zarodników Mykari zależne od Zielarstwa oraz rzadki Nosiciel Mykari w pobliżu skupisk grzybów.
// Grzyb dalej świeci; nalot odrasta po kilku dniach (stan pola w LevelState.featureRegrow).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public const string GiantMushroom = "mushroom_giant";
        /// <summary>Ułamek olbrzymich grzybów, który zostaje po wygenerowaniu mapy (przerzedzanie jak u roślin – MapGen.ThinIngredientPlants).</summary>
        public const float GiantMushroomKeep = 0.62f;
        public const string MushroomGlowItem = "mushroom_glow";
        public const int MushroomRegrowDays = 4;
        public const int MushroomScrapeCost = 150;
        public const int MushroomHallucinationTurns = 20, MushroomSporeTurns = 8;
        /// <summary>Nosiciel Mykari: szansa na poziom (lokację lub piętro lochu) raz na tydzień, gdy rosną tam co najmniej 3 olbrzymie grzyby.</summary>
        public const float MykariHostChance = 0.04f;
        public const int MykariHostMinMushrooms = 3, MykariHostWeekDays = 7;
        const string MykariHostVar = "mykari_mush_";

        public bool IsGiantMushroomAt(P2 p) => HasFeature(p, out var f) && f == GiantMushroom;

        /// <summary>Dzień, w którym nalot odrośnie; -1 – można zeskrobać.</summary>
        public int MushroomRegrowDay(P2 p)
        {
            if (level == null || !level.map.In(p) || state == null) return -1;
            return CurrentLevelState().featureRegrow.TryGetValue(level.map.I(p.x, p.y), out int day) && state.time.day < day ? day : -1;
        }

        public bool MushroomScraped(P2 p) => MushroomRegrowDay(p) >= 0;

        /// <summary>Szansa na Halucynacje przy zbiorze (%): 30 bez Zielarstwa, 3 od Zielarstwa 77.</summary>
        public int MushroomHallucinationChance() => (int)Math.Round(U.Clamp(30f - stats.Skill("herbalism") * 0.35f, 3f, 30f));
        /// <summary>Szansa na Zarodniki Mykari przy zbiorze (%): 8 bez Zielarstwa, 1 od Zielarstwa 88.</summary>
        public int MushroomSporeChance() => (int)Math.Round(U.Clamp(8f - stats.Skill("herbalism") * 0.08f, 1f, 8f));

        FeatureAction MushroomScrapeAction(P2 p)
        {
            int regrow = MushroomRegrowDay(p);
            if (regrow >= 0)
            {
                int days = Math.Max(1, regrow - state.time.day);
                string why = "Nalot już zeskrobano – odrośnie za " + days + " " + U.Plural(days, "dzień", "dni", "dni") + ".";
                return new FeatureAction { id = "scrape", label = "Zeskrob świecący nalot", blocker = why, tip = why, exhausted = true };
            }
            string name = db.ItemName(MushroomGlowItem);
            return new FeatureAction
            {
                id = "scrape", label = "Zeskrob świecący nalot",
                tip = "<b>Zeskrob świecący nalot</b>\nJedna porcja: " + name + " (składnik Światła – Świetlista Farba, Atrament Świetlny). Grzyb świeci dalej, nalot odrasta po " + MushroomRegrowDays + " dniach."
                    + "\nRyzyko przy Zielarstwie " + (int)stats.Skill("herbalism") + ": Halucynacje " + MushroomHallucinationChance() + "%, Zarodniki Mykari " + MushroomSporeChance() + "%."
            };
        }

        /// <summary>Zeskrobuje świecący nalot spod kapelusza olbrzymiego grzyba (gracz stoi obok). false – nic się nie stało.</summary>
        public bool ScrapeMushroom(P2 p)
        {
            if (!PlayerCanAct || !IsGiantMushroomAt(p) || P2.Cheb(p, player.Pos) > 1) return false;
            int regrow = MushroomRegrowDay(p);
            if (regrow >= 0)
            {
                int days = Math.Max(1, regrow - state.time.day);
                Msg("Spod tego kapelusza zeskrobano już nalot – odrośnie za " + days + " " + U.Plural(days, "dzień", "dni", "dni") + ".", MsgType.Info);
                return false;
            }
            if (p.x != player.x) player.flipX = p.x < player.x;
            int halluChance = MushroomHallucinationChance(), sporeChance = MushroomSporeChance();
            Msg("Zeskrobujesz spod kapelusza garść fioletowo świecącego nalotu. Grzyb świeci dalej.", MsgType.Info);
            AddItem(MushroomGlowItem, 1, true);
            if (rng.Next(100) < halluChance)
            {
                Msg("Słodkawy pył spod blaszek wdziera się w nozdrza – świat zaczyna falować.", MsgType.Bad);
                AddStatus(player, "hallucination", MushroomHallucinationTurns);
            }
            if (rng.Next(100) < sporeChance)
            {
                Msg("Z blaszek osypuje się szary, perłowy pył i oblepia dłonie. Zarodniki Mykari!", MsgType.Bad);
                AddStatus(player, "spores", MushroomSporeTurns);
            }
            CurrentLevelState().featureRegrow[level.map.I(p.x, p.y)] = state.time.day + MushroomRegrowDays;
            TrainSkill("herbalism", 0.5f, 25);
            GainXp(1);
            OnCollectHook();
            EndPlayerAction(MushroomScrapeCost);
            return true;
        }

        /// <summary>Usuwa wpisy o nalocie, który już odrósł (stan poziomu nie rośnie bez końca).</summary>
        void ExpireFeatureRegrow(LevelState ls)
        {
            if (ls.featureRegrow.Count == 0) return;
            var done = new List<int>();
            foreach (var kv in ls.featureRegrow) if (state.time.day >= kv.Value) done.Add(kv.Key);
            foreach (int k in done) ls.featureRegrow.Remove(k);
        }

        /// <summary>Rzadki Nosiciel Mykari przy skupisku olbrzymich grzybów (dzicz i groźniejsze lochy; raz na tydzień na poziom).</summary>
        void SpawnMykariNearMushrooms(LocationDef ld)
        {
            if (level == null || ld == null || level.isEncounter || level.isDeathRealm || db.Monster("mykari_host") == null) return;
            int danger = level.depth > 0 ? (ld.dungeon?.danger ?? 0) : ld.danger;
            if (level.depth == 0 && ld.type != "wild" || danger < 2) return;
            var map = level.map;
            var mushrooms = new List<P2>();
            for (int y = 1; y < map.h - 1; y++)
                for (int x = 1; x < map.w - 1; x++)
                    if (map.HasF(x, y) && map.FId(x, y) == GiantMushroom) mushrooms.Add(new P2(x, y));
            if (mushrooms.Count < MykariHostMinMushrooms) return;
            int week = Calendar.AbsDay(state.time) / MykariHostWeekDays;
            string key = MykariHostVar + level.locationId + "_" + level.depth;
            if (Var(key) == week + 1) return;   // w tym tygodniu już się pojawił (także gdy zginął)
            var r = new Rng(state.seed + Rng.Hash(key) + week * 7919L);
            if (!r.Chance(MykariHostChance)) return;
            var start = player != null ? player.Pos : level.entries["start"];
            var far = mushrooms.FindAll(p => P2.Cheb(p, start) >= 10);
            if (far.Count == 0) return;
            var at = far[r.Next(far.Count)];
            if (!(FindFreeSpotNear(at, q => P2.Cheb(q, at) <= 2 && !level.map.G(q.x, q.y).water) is P2 spot)) return;
            var host = SpawnMonster("mykari_host", spot.x, spot.y, false);
            if (host == null) return;
            host.home = host.Pos;
            SetVar(key, week + 1);
            Msg("Wśród olbrzymich grzybów unosi się słodkawy, piwniczny zapach. Coś tu jest nie tak.", MsgType.Lore);
        }
    }
}
