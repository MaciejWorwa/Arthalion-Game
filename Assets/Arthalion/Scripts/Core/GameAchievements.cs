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

            public Achievement(string id, string name, string description, Func<Game, (int current, int target)> measure)
            {
                this.id = id;
                this.name = name;
                this.description = description;
                this.measure = measure;
            }
        }

        static readonly Achievement BestiaryAchievement = new Achievement("bestiary", "Bestiolog",
            "Odkryj wpisy o wszystkich dostępnych przeciwnikach w bestiariuszu.", g => g.BestiaryAchievementProgress());
        static readonly Achievement AlchemyAchievement = new Achievement("alchemy", "Mistrz Alchemii",
            "Poznaj wszystkie receptury alchemiczne.", g => g.RecipeAchievementProgress("alchemy"));
        static readonly Achievement ForgeAchievement = new Achievement("forge", "Mistrz Kuźni",
            "Poznaj wszystkie receptury kowalskie.", g => g.RecipeAchievementProgress("forge"));
        static readonly Achievement DragonsAchievement = new Achievement("dragons", "Łowca Smoków",
            "Pokonaj wszystkie smoki Arthalionu.", g => Measure(g.db.monsters.Values
                .Where(m => m.tags.Contains("dragon") && m.id != "blue_dragon"), m => g.DragonDefeated(m.id)));
        static readonly Achievement QuestsAchievement = new Achievement("quests", "Żywa Legenda",
            "Ukończ wątek główny i wszystkie zadania poboczne dostępne na wybranej ścieżce.",
            g => Measure(g.db.quests.Keys.Where(id => g.QuestRequiredForAchievement(id)), g.CompletedQuest));
        static readonly Achievement ContractsAchievement = new Achievement("contracts", "Łowca Nagród",
            "Rozlicz łącznie 100 kontraktów.", g => (g.state.completedContracts, 100));
        static readonly Achievement ExplorationAchievement = new Achievement("exploration", "Odkrywca",
            "Odkryj wszystkie miejsca na mapie świata.", g => Measure(g.db.locations.Keys,
                id => g.state.locations.TryGetValue(id, out var location) && location.discovered));
        static readonly Achievement HousesAchievement = new Achievement("houses", "Magnat",
            "Kup wszystkie domy dostępne na sprzedaż.", g => Measure(g.db.locations.Values.Where(l => l.house != null),
                l => g.HouseOwned(l.id)));

        static readonly Achievement[] achievementList =
        {
            BestiaryAchievement, AlchemyAchievement, ForgeAchievement, DragonsAchievement,
            QuestsAchievement, ContractsAchievement, ExplorationAchievement, HousesAchievement,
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
            foreach (var achievement in achievementList) CheckAchievement(achievement, notify: false);
        }

        void CheckAchievement(Achievement achievement, bool notify = true)
        {
            if (state.unlockedAchievements.Contains(achievement.id)) return;
            var (current, target) = achievement.measure(this);
            if (target <= 0 || current < target) return;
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
            !m.tags.Contains("ally") && m.id != "blue_dragon" && m.id != "shade_of_kainer" &&
            (m.id != "awakened_sleeper" || Var("crypt_ritual_stopped") == 0)),
            m => Kills(m.id) > 0 || (m.id == "wild_blue_dragon" && Kills("blue_dragon") > 0));

        bool CompletedQuest(string id) => state.quests.TryGetValue(id, out var quest) && quest.done && !quest.failed;

        // Po pozostawieniu tiary Las Ostatniej Pieśni ma już pomyślne zakończenie.
        bool QuestRequiredForAchievement(string id) => id != "sq_tiara_seal" || Var("arenda_tiara_left") == 0;

        (int current, int target) RecipeAchievementProgress(string station) =>
            Measure(db.recipes.Values.Where(r => (r.station ?? "alchemy") == station), KnowsRecipe);
    }
}
