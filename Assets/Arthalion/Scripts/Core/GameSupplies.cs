// Arthalion RPG - fiolki (po wypiciu zostaje pusta, warzenie jej wymaga), studnie (picie i nabieranie wody z odnowieniem)
// oraz alkohol (kolejny łyk po pijanemu grozi zamroczeniem).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public const string EmptyVial = "empty_flask";
        /// <summary>Picie ze studni – raz na 2 godziny (gracz nie jest spragniony); nabieranie wody – z tej samej studni raz na godzinę.</summary>
        public const int WellDrinkCooldown = 120, WellFillCooldown = 60, WellFillMax = 3;
        public const int WellDrinkRest = 4, WellDrinkFood = 2;

        public bool IsVialItem(ItemDef d) => d != null && d.tags.Contains("vial");
        public bool IsDrink(ItemDef d) => d != null && d.tags.Contains("drink");

        /// <summary>„1 godz. 20 min”, „40 min”.</summary>
        public static string Dur(int minutes)
        {
            minutes = Math.Max(1, minutes);
            int h = minutes / 60, m = minutes % 60;
            if (h == 0) return m + " min";
            return h + " godz." + (m > 0 ? " " + m + " min" : "");
        }

        /// <summary>Czas na końcu zdania – bez podwójnej kropki po „godz.”.</summary>
        public static string DurEnd(int minutes) { var d = Dur(minutes); return d.EndsWith(".") ? d : d + "."; }

        int WaitLeft(string key) => state.waits.TryGetValue(key, out var at) ? Math.Max(0, at - NowMinutes) : 0;
        void SetWait(string key, int minutes) { state.waits[key] = NowMinutes + minutes; }

        // ================================================================= studnia
        string WellKey(MapObject o) => "well_fill@" + (level?.locationId ?? "?") + ":" + (level?.depth ?? 0) + ":" + o.id;

        /// <summary>Dlaczego nie można teraz napić się ze studni (null = można).</summary>
        public string WellDrinkBlocker()
        {
            int left = WaitLeft("well_drink");
            return left > 0 ? "Nie chce ci się jeszcze pić – spróbuj za " + DurEnd(left) : null;
        }

        /// <summary>Dlaczego nie można teraz nabrać wody z tej studni (null = można).</summary>
        public string WellFillBlocker(MapObject o)
        {
            if (CountItem(EmptyVial) <= 0) return "Potrzebujesz pustej fiolki (kupisz ją u alchemika lub kupca, zostaje też po wypitej miksturze).";
            int left = WaitLeft(WellKey(o));
            return left > 0 ? "Wiadro dopiero co wróciło na górę – woda w studni musi się nazbierać. Spróbuj za " + DurEnd(left) : null;
        }

        public void DrinkFromWell(MapObject o)
        {
            if (!PlayerCanAct) return;
            string why = WellDrinkBlocker();
            if (why != null)
            {
                string hint = WellFillBlocker(o) == null ? " Wodę do pustych fiolek nabierzesz z menu pod PPM (Nabierz wody)." : "";
                Msg(why + hint, MsgType.Info);
                return;
            }
            DrinkFresh("Pijesz zimną wodę ze studni – orzeźwia");
        }

        /// <summary>Łyk świeżej wody (studnia, fontanna, rzeka): Wypoczęcie i odrobina sytości, potem 2 godziny bez pragnienia.</summary>
        void DrinkFresh(string text)
        {
            var c = state.pc;
            c.fatigue = Math.Max(0, c.fatigue - WellDrinkRest);
            c.food = Math.Min(100, c.food + WellDrinkFood);
            stats.Recalc();
            SetWait("well_drink", WellDrinkCooldown);
            Msg(text + " (Wypoczęcie +" + WellDrinkRest + ").", MsgType.Info);
            EndPlayerAction(100);
        }

        public void FillAtWell(MapObject o)
        {
            if (!PlayerCanAct) return;
            string why = WellFillBlocker(o);
            if (why != null) { Msg(why, MsgType.Info); return; }
            int n = Math.Min(WellFillMax, CountItem(EmptyVial));
            RemoveItem(EmptyVial, n);
            AddItem("water", n, false);
            SetWait(WellKey(o), WellFillCooldown);
            Msg("Spuszczasz wiadro i napełniasz " + (n == 1 ? "pustą fiolkę" : n + " puste fiolki") + " wodą (Woda ×" + n + ").", MsgType.Loot);
            EndPlayerAction(150);
        }

        // ================================================================= fiolki po użyciu
        /// <summary>Po wypiciu mikstury, wody czy alkoholu albo nałożeniu oleju/trucizny na broń zostaje pusta fiolka.</summary>
        void ReturnVialAfterUse(ItemDef d)
        {
            if (!IsVialItem(d) || d.use == null || !d.use.consumed || !string.IsNullOrEmpty(d.use.throwAbility)) return;
            AddItem(EmptyVial, 1, false);
        }

        /// <summary>Alkohol na alkohol: kto pije, będąc już pod wpływem, może się zamroczyć (Kondycja chroni).</summary>
        void AfterAlcohol(ItemDef d, bool wasDrunk)
        {
            if (d == null || !d.tags.Contains("alcohol") || !wasDrunk) return;
            float ch = 0.3f - (stats.Attr("kondycja") - 5) * 0.04f;
            if (!rng.Chance(Math.Max(0.05f, ch))) return;
            AddStatus(player, "confused", 4);
            Msg("Kolejny łyk był o jeden za dużo – świat zaczyna wirować.", MsgType.Bad);
        }

        // ================================================================= fiolki przy warzeniu
        /// <summary>Ile pustych fiolek potrzeba na wyrób (napoje, oleje i ciecze do rzucania zlewa się do fiolek).</summary>
        public int VialsNeeded(RecipeDef r) => r != null && IsVialItem(db.Item(r.product)) ? Math.Max(1, r.count) : 0;

        /// <summary>Składniki w fiolkach (woda, alkohol, krew) zostawiają po przelaniu pustą fiolkę.</summary>
        int VialsFromIngredients(IEnumerable<string> used)
        {
            int n = 0;
            foreach (var id in used) if (IsVialItem(db.Item(id))) n++;
            return n;
        }

        void ReturnIngredientVials(IEnumerable<string> used)
        {
            int n = VialsFromIngredients(used);
            if (n > 0) AddItem(EmptyVial, n, false);
        }
    }
}
