// Arthalion RPG - kalendarz Starego Kontynentu: 350 dni, 10 miesięcy po 35 dni, 5 pór roku bogów.
using System;

namespace Arthalion
{
    public static class Calendar
    {
        public const int DaysPerYear = 350;
        public const int DaysPerMonth = 35;
        public const int MoonCycle = 28;

        public static readonly string[] Months = { "Roztopy", "Wodzień", "Widnik", "Skwarzec", "Kłosień", "Darzyn", "Wichrzeń", "Zawiej", "Dymnik", "Mroziec" };
        public static readonly string[] MonthsGen = { "Roztopów", "Wodnia", "Widnika", "Skwarca", "Kłośnia", "Darzyna", "Wichrznia", "Zawieja", "Dymnika", "Mroźca" };
        public static readonly string[] SeasonGod = { "vinri", "vinri", "tigarus", "tigarus", "pansus", "pansus", "buaan", "buaan", "orillan", "orillan" };
        public static readonly string[] SeasonName = { "Czas Roztopów", "Czas Roztopów", "Czas Słońca", "Czas Słońca", "Czas Zbiorów", "Czas Zbiorów", "Czas Burz", "Czas Burz", "Czas Mrozu", "Czas Mrozu" };
        public static readonly string[] WeekDays = { "Dzień Kirgona", "Dzień Vinriego", "Dzień Tigarusa", "Dzień Pansusa", "Dzień Buaana", "Dzień Orillana", "Dzień Spoczynku" };

        public static int AbsDay(TimeState t) => t.dayOfYearStart + t.day;
        public static int Year(TimeState t) => t.year + AbsDay(t) / DaysPerYear;
        public static int DayOfYear(TimeState t) => AbsDay(t) % DaysPerYear;
        public static int Month(TimeState t) => DayOfYear(t) / DaysPerMonth;
        public static int DayOfMonth(TimeState t) => DayOfYear(t) % DaysPerMonth + 1;
        public static string SeasonGodId(TimeState t) => SeasonGod[Month(t)];
        public static string Season(TimeState t) => SeasonName[Month(t)];
        public static bool IsWinter(TimeState t) => SeasonGodId(t) == "orillan";

        /// <summary>Faza księżyca 0..1 (0 = nów, 0.5 = pełnia).</summary>
        public static float MoonPhase(TimeState t) => MoonPhaseAt(AbsDay(t));
        public static bool NewMoon(TimeState t) => NewMoonAt(AbsDay(t));
        public static bool FullMoon(TimeState t) => FullMoonAt(AbsDay(t));
        /// <summary>Faza księżyca dla dowolnego dnia liczonego jak AbsDay (kalendarz pokazuje pełnie i nowie na przyszłe dni).</summary>
        public static float MoonPhaseAt(int absDay) => (((absDay % MoonCycle) + MoonCycle) % MoonCycle) / (float)MoonCycle;
        public static bool NewMoonAt(int absDay) { float p = MoonPhaseAt(absDay); return p < 0.07f || p > 0.93f; }
        public static bool FullMoonAt(int absDay) { float p = MoonPhaseAt(absDay); return p > 0.43f && p < 0.57f; }
        /// <summary>Opis miesiąca z wiki (Inne/Kalendarz): Roztopy – początek wiosny itd.</summary>
        public static readonly string[] MonthNote = { "początek wiosny", "pełnia wiosny", "początek lata", "szczyt lata", "czas żniw", "koniec zbiorów", "burzliwa jesień", "późna jesień", "początek zimy", "głęboka zima" };
        /// <summary>Dzień tygodnia dla dnia miesiąca: rok ma 50 pełnych tygodni, a miesiąc 5, więc każdy miesiąc zaczyna się Dniem Kirgona.</summary>
        public static int WeekDayOfMonthDay(int dayOfMonth) => (dayOfMonth - 1) % 7;
        public static string MoonName(TimeState t)
        {
            float p = MoonPhase(t);
            if (NewMoon(t)) return "nów";
            if (p < 0.43f) return "przybywający";
            if (p < 0.57f) return "pełnia";
            return "ubywający";
        }

        public static int Hour(TimeState t) => t.minute / 60;
        public static bool IsNight(TimeState t) { int h = Hour(t); return h < 5 || h >= 21; }

        /// <summary>Jasność otoczenia 0..1 (zależna od godziny i pory roku).</summary>
        public static float Daylight(TimeState t)
        {
            float h = t.minute / 60f;
            int m = Month(t);
            // dłuższe dni latem (Tigarus), krótsze zimą (Orillan)
            float dayLen = 14f + 3f * (float)Math.Cos((m - 3) / 10f * Math.PI * 2);
            float sunrise = 12 - dayLen / 2, sunset = 12 + dayLen / 2;
            if (h >= sunrise + 1 && h <= sunset - 1) return 1f;
            if (h < sunrise - 1 || h > sunset + 1) return 0f;
            if (h < sunrise + 1) return (h - (sunrise - 1)) / 2f;
            return ((sunset + 1) - h) / 2f;
        }

        public static string TimeOfDayName(TimeState t)
        {
            int h = Hour(t);
            if (h < 5) return "głęboka noc";
            if (h < 8) return "świt";
            if (h < 12) return "przedpołudnie";
            if (h < 14) return "południe";
            if (h < 18) return "popołudnie";
            if (h < 21) return "zmierzch";
            return "noc";
        }

        public static string DateString(TimeState t)
        {
            return DayOfMonth(t) + " " + MonthsGen[Month(t)] + " " + Year(t) + " r. III Ery";
        }

        public static string ClockString(TimeState t) => (t.minute / 60).ToString("00") + ":" + (t.minute % 60).ToString("00");

        public static void AddSeconds(TimeState t, int seconds)
        {
            t.second += seconds;
            if (t.second >= 60) { AddMinutes(t, t.second / 60); t.second %= 60; }
        }

        public static void AddMinutes(TimeState t, int minutes)
        {
            t.minute += minutes;
            while (t.minute >= 1440) { t.minute -= 1440; t.day++; }
        }

        public static string WeekDay(TimeState t) => WeekDays[AbsDay(t) % 7];
    }
}
