using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        sealed class Achievement
        {
            public readonly string id, name, description;
            public readonly Func<Game, (int current, int target)> measure;
            public readonly bool requiresCurrentCompletion;

            public Achievement(string id, string name, string description, Func<Game, (int current, int target)> measure,
                bool requiresCurrentCompletion = false)
            {
                this.id = id;
                this.name = name;
                this.description = description;
                this.measure = measure;
                this.requiresCurrentCompletion = requiresCurrentCompletion;
            }
        }

        static readonly Achievement BestiaryAchievement = new Achievement("bestiary", "Bestiolog",
            "Odkryj wpisy o wszystkich dostępnych przeciwnikach w bestiariuszu.", g => g.BestiaryAchievementProgress());
        static readonly Achievement AlchemyAchievement = new Achievement("alchemy", "Mistrz Alchemii",
            "Poznaj wszystkie receptury alchemiczne.", g => g.RecipeAchievementProgress("alchemy"), requiresCurrentCompletion: true);
        static readonly Achievement ForgeAchievement = new Achievement("forge", "Mistrz Kuźni",
            "Poznaj wszystkie receptury kowalskie.", g => g.RecipeAchievementProgress("forge"), requiresCurrentCompletion: true);
        static readonly Achievement DragonsAchievement = new Achievement("dragons", "Łowca Smoków",
            "Pokonaj wszystkie smoki Arthalionu.", g => Measure(g.db.monsters.Values
                .Where(m => m.tags.Contains("dragon") && m.id != "blue_dragon"), m => g.DragonDefeated(m.id)));
        static readonly Achievement QuestsAchievement = new Achievement("quests", "Żywa Legenda",
            "Ukończ wątek główny i wszystkie zadania poboczne dostępne na wybranej ścieżce.",
            g => Measure(g.db.quests.Keys.Where(id => g.QuestRequiredForAchievement(id)), g.CompletedQuest));
        static readonly Achievement ContractsAchievement = new Achievement("contracts", "Łowca Nagród",
            "Rozlicz łącznie 100 kontraktów.", g => (g.state.completedContracts, 100));
        static readonly Achievement ExplorationAchievement = new Achievement("exploration", "Odkrywca",
            "Odkryj wszystkie miejsca na mapie świata.", g => Measure(g.db.locations.Values.Where(l => l.worldParent == null),
                l => g.state.locations.TryGetValue(l.id, out var location) && location.discovered));
        static readonly Achievement HousesAchievement = new Achievement("houses", "Magnat",
            "Kup wszystkie domy dostępne na sprzedaż.", g => Measure(g.db.locations.Values.Where(l => l.house != null),
                l => g.HouseOwned(l.id)));
        static readonly Achievement CollectorAchievement = new Achievement("collector", "Kolekcjoner",
            "Zdobądź wszystkie legendarne przedmioty.", g => g.CollectorAchievementProgress());

        static readonly Achievement[] achievementList =
        {
            BestiaryAchievement, AlchemyAchievement, ForgeAchievement, DragonsAchievement,
            QuestsAchievement, ContractsAchievement, ExplorationAchievement, HousesAchievement,
            CollectorAchievement,
        };

        public IEnumerable<(string id, string name, string description, int current, int target, bool unlocked)> Achievements()
        {
            foreach (var achievement in achievementList)
            {
                var (current, target) = achievement.measure(this);
                yield return (achievement.id, achievement.name, achievement.description, U.Clamp(current, 0, target), target,
                    state.unlockedAchievements.Contains(achievement.id));
            }
        }

        void RestoreAchievements()
        {
            BackfillLegendaries();
            foreach (var achievement in achievementList) CheckAchievement(achievement, notify: false);
        }

        void CheckAchievement(Achievement achievement, bool notify = true)
        {
            bool unlocked = state.unlockedAchievements.Contains(achievement.id);
            if (unlocked && !achievement.requiresCurrentCompletion) return;
            var (current, target) = achievement.measure(this);
            if (target <= 0 || current < target)
            {
                if (unlocked) state.unlockedAchievements.Remove(achievement.id);
                return;
            }
            if (unlocked) return;
            state.unlockedAchievements.Add(achievement.id);
            if (notify) Msg("Osiągnięcie odblokowane: " + achievement.name + ".", MsgType.Good);
        }

        static (int current, int target) Measure<T>(IEnumerable<T> entries, Func<T, bool> completed)
        {
            int current = 0, target = 0;
            foreach (var entry in entries)
            {
                target++;
                if (completed(entry)) current++;
            }
            return (current, target);
        }

        public (int current, int target) BestiaryAchievementProgress() => Measure(db.monsters.Values.Where(m =>
            // Niebieski smok ma dwie wersje spotkania. Cień należy do Ostatniej Podróży.
            !m.tags.Contains("ally") && !m.tags.Contains("pursuer") && !m.tags.Contains("arena") && m.id != "blue_dragon" && m.id != "shade_of_kainer" &&
            (m.id != "awakened_sleeper" || Var("crypt_ritual_stopped") == 0)),
            m => Kills(m.id) > 0 || (m.id == "wild_blue_dragon" && Kills("blue_dragon") > 0));

        bool CompletedQuest(string id) => state.quests.TryGetValue(id, out var quest) && quest.done && !quest.failed;

        // Po pozostawieniu tiary Las Ostatniej Pieśni ma już pomyślne zakończenie.
        bool QuestRequiredForAchievement(string id) => id != "sq_tiara_seal" || Var("arenda_tiara_left") == 0;

        // Kolekcjoner: legendarny przedmiot liczy się, gdy choć raz trafi do plecaka – można go potem sprzedać czy zużyć.
        public (int current, int target) CollectorAchievementProgress() =>
            Measure(db.items.Values.Where(d => d.rarity == "legendary" && LegendaryRequired(d.id)),
                d => state.legendaryFound.Contains(d.id));

        // Przedmioty tylko z jednej ścieżki wyboru nie są wymagane, gdy gracz wybrał drugą.
        bool LegendaryRequired(string id)
        {
            if (state.legendaryFound.Contains(id)) return true;
            switch (id)
            {
                case "stone_tiara": return Var("arenda_tiara_left") == 0;
                case "last_witness": return !(state.quests.TryGetValue("sq_head_price", out var q) && q.done) || Var("rolan_cleared") > 0;
                default: return true;
            }
        }

        /// <summary>Zapisuje legendarne przedmioty przy sobie jako zdobyte (wołane przy każdym zdobyciu przedmiotu).</summary>
        void NoteLegendaries()
        {
            if (state?.pc == null) return;
            bool added = false;
            void Note(ItemStack s)
            {
                if (s == null || state.legendaryFound.Contains(s.id) || db.Item(s.id)?.rarity != "legendary") return;
                state.legendaryFound.Add(s.id);
                added = true;
            }
            foreach (var s in state.pc.inventory) Note(s);
            foreach (var s in state.pc.equip.Values) Note(s);
            if (state.pc.altEquip != null) foreach (var s in state.pc.altEquip.Values) Note(s);
            if (added) CheckAchievement(CollectorAchievement);
        }

        // Zapisy sprzed osiągnięcia: to, co gracz ma w domach, i nagrody, których odebranie zostawiło ślad w zmiennych.
        void BackfillLegendaries()
        {
            if (state.legendaryFound == null) state.legendaryFound = new List<string>();
            if (state.houseStorage != null)
                foreach (var box in state.houseStorage.Values)
                    foreach (var s in box)
                        if (s != null && db.Item(s.id)?.rarity == "legendary" && !state.legendaryFound.Contains(s.id)) state.legendaryFound.Add(s.id);
            void Mark(bool had, string id) { if (had && !state.legendaryFound.Contains(id)) state.legendaryFound.Add(id); }
            Mark(Var("willow_staff_given") > 0, "golden_willow_staff");
            Mark(Var("rolan_cleared") > 0, "last_witness");
            Mark(Var("arenda_tiara_taken") > 0, "stone_tiara");
            Mark(CompletedQuest("sq_dune_caravan"), "dune_guardian_spear");
            NoteLegendaries();
        }

        (int current, int target) RecipeAchievementProgress(string station) =>
            Measure(db.recipes.Values.Where(r => (r.station ?? "alchemy") == station), KnowsRecipe);
    }
}
