// Arthalion RPG - kalendarz (klik w datę w prawym górnym rogu albo na mapie świata): miesiąc w siatce 5 tygodni × 7 dni z porą roku,
// pełniami i nowiami oraz święta doroczne – kiedy i gdzie się odbywają, opis z wiki i to, co czeka na postać.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        int calMonth = -1, calYearOffset;   // oglądany miesiąc i rok (względem bieżącego)
        string calSel;                       // wybrane święto
        Vector2 calScroll;
        static GUIStyle calDayStyle, calTinyStyle, calTitleStyle, calNameStyle, calWeekStyle, calSecStyle;

        static readonly string[] CalWeekShort = { "Kirgona", "Vinriego", "Tigarusa", "Pansusa", "Buaana", "Orillana", "Spoczynku" };

        /// <summary>Pory roku według wiki (Inne/Kalendarz) – krótko, do opisu oglądanego miesiąca.</summary>
        static readonly Dictionary<string, string> CalSeasonLore = new Dictionary<string, string>
        {
            { "vinri", "Lód ustępuje, a rzeki występują z brzegów. Drogi bywają nieprzejezdne, ziemia nasiąka wodą i zaczyna się nowy cykl rolniczy. Vinri patronuje odrodzeniu, ale też powodziom i chorobom." },
            { "tigarus", "Dni są długie i jasne, plony dojrzewają, a wyschnięta ziemia czyni trakty i przełęcze przejezdnymi. Czas pracy, kampanii wojennych i wielkich przedsięwzięć – gniew Tigarusa to susze i pożary." },
            { "pansus", "Ziemia oddaje to, co jej powierzono: żniwa, pełne magazyny, daniny i podatki. Pansus sprzyja tym, którzy zabezpieczą się na gorsze czasy." },
            { "buaan", "Pogoda staje się nieprzewidywalna: burze, ulewy i wichury. Podróże są niebezpieczne, morza i rzeki pochłaniają wielu. Buaan nie jest zły – jest kapryśny." },
            { "orillan", "Mróz skuwa ziemię, handel niemal zamiera, trwa ubój i wędzenie mięsa, a społeczności skupiają się wokół ognia. Orillan przypomina, że przetrwanie to umiejętność wytrwania." },
        };

        /// <summary>Otwiera kalendarz na bieżącym miesiącu albo na miesiącu wskazanego święta.</summary>
        void OpenCalendar(string festival = null)
        {
            var t = game.state.time;
            calMonth = Calendar.Month(t); calYearOffset = 0; calScroll = Vector2.zero;
            calSel = festival ?? (game.CurrentFestival()?.id ?? NextFestivalId());
            if (festival != null) ShowFestivalMonth(festival);
            panel = Panel.Calendar; targeting = null;
        }

        /// <summary>Data, pora roku i napis święta w rogu ekranu otwierają kalendarz (podświetlenie i dymek pod kursorem).</summary>
        void CalendarHotspot(Rect r, string festival)
        {
            if (r.Contains(Event.current.mousePosition))
            {
                GUI.color = new Color(1, 0.9f, 0.6f, 0.08f); GUI.DrawTexture(r, SpriteLib.White); GUI.color = Color.white;
                tooltipText = festival != null ? "<b>" + db.festivals.Find(f => f.id == festival)?.name + "</b>\nKliknij, aby przeczytać o święcie w kalendarzu."
                    : "<b>Kalendarz</b>\nKliknij, aby zobaczyć miesiąc, pory roku, pełnie i święta – kiedy i gdzie się odbywają.";
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ToggleCalendar(festival);
        }

        void ToggleCalendar(string festival = null)
        {
            if (panel == Panel.Calendar && (festival == null || festival == calSel)) panel = Panel.None;
            else OpenCalendar(festival);
        }

        string NextFestivalId()
        {
            string best = null; int bestDays = int.MaxValue;
            foreach (var f in db.festivals) { int d = game.DaysToFestival(f, out _); if (d < bestDays) { bestDays = d; best = f.id; } }
            return best;
        }

        /// <summary>Przewija siatkę do najbliższego wystąpienia święta (w tym roku albo w następnym).</summary>
        void ShowFestivalMonth(string id)
        {
            var f = db.festivals.Find(x => x.id == id);
            if (f == null || f.month < 0) return;
            var t = game.state.time;
            int days = game.DaysToFestival(f, out _);
            calMonth = f.month;
            calYearOffset = (Calendar.DayOfYear(t) + days) / Calendar.DaysPerYear;
        }

        void DrawCalendar()
        {
            var t = game.state.time;
            if (calMonth < 0) calMonth = Calendar.Month(t);
            if (calDayStyle == null)
            {
                calDayStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip };
                calTinyStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 11, alignment = TextAnchor.LowerCenter, clipping = TextClipping.Clip, wordWrap = false };
                calWeekStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 12, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = false };
                calTitleStyle = new GUIStyle(UIStyle.header) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
                calNameStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, clipping = TextClipping.Clip, wordWrap = false };
                calSecStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, normal = { textColor = UIStyle.gold } };
            }
            var r = PanelRect(Mathf.Min(1080, VW - 20), Mathf.Min(680, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 160, 28), "Kalendarz", UIStyle.header);
            if (CloseButton(r)) return;
            string today = "Dziś: " + Calendar.WeekDay(t) + ", " + Calendar.DateString(t);
            GUI.Label(new Rect(r.x + 170, r.y + 16, r.width - 230, 22), UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, today, r.width - 230, 22), UIStyle.dim), UIStyle.labelSmall);

            float top = r.y + 48;
            float lw = Mathf.Min(580, (r.width - 42) * 0.56f);
            var lr = new Rect(r.x + 16, top, lw, r.yMax - 16 - top);
            var rr = new Rect(lr.xMax + 10, top, r.xMax - 16 - lr.xMax - 10, lr.height);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Box(rr, "", UIStyle.panelDark);
            DrawCalendarMonth(lr);
            DrawCalendarFestivals(rr);
        }

        // ------------------------------------------------------------------ siatka miesiąca
        void DrawCalendarMonth(Rect lr)
        {
            var t = game.state.time;
            int curMonth = Calendar.Month(t), curDay = Calendar.DayOfMonth(t);
            int year = Calendar.Year(t) + calYearOffset;
            float x = lr.x + 10, w = lr.width - 20, y = lr.y + 8;

            // nagłówek: ‹ miesiąc rok › i „Dziś”
            if (GUI.Button(new Rect(x, y, 34, 30), "‹", UIStyle.buttonSmall)) { if (--calMonth < 0) { calMonth = 9; calYearOffset--; } }
            if (GUI.Button(new Rect(x + w - 34, y, 34, 30), "›", UIStyle.buttonSmall)) { if (++calMonth > 9) { calMonth = 0; calYearOffset++; } }
            bool showingNow = calMonth == curMonth && calYearOffset == 0;
            var todayBtn = new Rect(x + w - 34 - 8 - 64, y, 64, 30);
            GUI.enabled = !showingNow;
            if (GUI.Button(todayBtn, "Dziś", UIStyle.buttonSmall)) { calMonth = curMonth; calYearOffset = 0; }
            GUI.enabled = true;
            string title = Calendar.Months[calMonth] + " " + year + " r.";
            GUI.Label(new Rect(x + 40, y, w - 80 - 72, 30), UIStyle.Fit(calTitleStyle, title, w - 80 - 72, 30), calTitleStyle);
            y += 34;
            string godId = Calendar.SeasonGod[calMonth];
            var god = db.God(godId);
            string season = UIStyle.Col(Calendar.SeasonName[calMonth] + " – pora " + db.GodGen(godId), SpriteLib.Hex(god?.color ?? "#ffffff"))
                + UIStyle.Col(" · " + Calendar.MonthNote[calMonth] + " · " + (calMonth % 2 == 0 ? "pierwszy" : "drugi") + " miesiąc pory", UIStyle.dim);
            GUI.Label(new Rect(x, y, w, 20), season, new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip });
            y += 24;

            // dni tygodnia
            float cw = w / 7f;
            for (int i = 0; i < 7; i++)
            {
                var hr = new Rect(x + i * cw, y, cw, 18);
                GUI.Label(hr, UIStyle.Col(UIStyle.Fit(calWeekStyle, CalWeekShort[i], cw - 2, 18), UIStyle.dim), calWeekStyle);
                if (hr.Contains(Event.current.mousePosition)) tooltipText = Calendar.WeekDays[i];
            }
            y += 20;

            // opis pory roku i legenda pod siatką – liczone najpierw, by siatka wypełniła resztę
            string lore = CalSeasonLore.TryGetValue(godId, out var sl) ? sl : "";
            float loreH = Mathf.Ceil(UIStyle.wrapSmall.CalcHeight(new GUIContent(lore), w)) + 2;
            const float legendH = 20;
            float gridH = lr.yMax - 8 - legendH - loreH - 8 - y;
            float ch = Mathf.Floor(Mathf.Clamp(gridH / 5f, 36, 76));

            // siatka 5 × 7 – każdy miesiąc zaczyna się Dniem Kirgona
            int baseAbs = Calendar.AbsDay(t) - Calendar.DayOfYear(t) + calYearOffset * Calendar.DaysPerYear + calMonth * Calendar.DaysPerMonth;
            var mouse = Event.current.mousePosition;
            for (int d = 1; d <= Calendar.DaysPerMonth; d++)
            {
                int col = Calendar.WeekDayOfMonthDay(d), row = (d - 1) / 7;
                var cell = new Rect(x + col * cw + 1, y + row * ch + 1, cw - 2, ch - 2);
                var fests = game.FestivalsOn(calMonth, d);
                bool isToday = showingNow && d == curDay;
                bool past = calYearOffset < 0 || (calYearOffset == 0 && (calMonth < curMonth || (calMonth == curMonth && d < curDay)));
                GUI.color = new Color(1, 1, 1, past ? 0.04f : 0.08f);
                GUI.DrawTexture(cell, SpriteLib.White);
                if (fests.Count > 0)
                {
                    var fc = SpriteLib.Hex(fests[0].color ?? "#e8c15a");
                    bool sel = fests.Exists(f => f.id == calSel);
                    GUI.color = new Color(fc.r, fc.g, fc.b, sel ? 0.42f : 0.24f);
                    GUI.DrawTexture(cell, SpriteLib.White);
                    GUI.color = new Color(fc.r, fc.g, fc.b, 0.95f);
                    GUI.DrawTexture(new Rect(cell.x, cell.yMax - 4, cell.width, 4), SpriteLib.White);
                }
                if (cell.Contains(mouse)) { GUI.color = new Color(1, 0.9f, 0.6f, 0.12f); GUI.DrawTexture(cell, SpriteLib.White); }
                GUI.color = Color.white;
                if (isToday) CalFrame(cell, UIStyle.gold, 2);
                GUI.Label(new Rect(cell.x + 4, cell.y + 2, cell.width - 8, 20), UIStyle.Col(d.ToString(), past ? UIStyle.dim : UIStyle.parchment), calDayStyle);
                int abs = baseAbs + d - 1;
                bool full = Calendar.FullMoonAt(abs), nw = Calendar.NewMoonAt(abs);
                if (full || nw)
                {
                    var mr = new Rect(cell.xMax - 13, cell.y + 5, 9, 9);
                    if (nw) { GUI.color = new Color(0.75f, 0.75f, 0.8f, 0.9f); GUI.DrawTexture(mr, SpriteLib.White); GUI.color = new Color(0.12f, 0.12f, 0.16f, 1f); GUI.DrawTexture(new Rect(mr.x + 1, mr.y + 1, 7, 7), SpriteLib.White); }
                    else { GUI.color = new Color(1f, 0.96f, 0.72f, 1f); GUI.DrawTexture(mr, SpriteLib.White); }
                    GUI.color = Color.white;
                }
                if (fests.Count > 0 && ch >= 44)
                    GUI.Label(new Rect(cell.x + 2, cell.y + 18, cell.width - 4, cell.height - 22), UIStyle.Fit(calTinyStyle, fests[0].name, cell.width - 6, cell.height - 22), calTinyStyle);
                if (cell.Contains(mouse))
                {
                    tooltipText = CalDayTip(d, fests, full, nw, isToday, abs - Calendar.AbsDay(t));
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && fests.Count > 0)
                    {
                        int i = fests.FindIndex(f => f.id == calSel);
                        calSel = fests[(i + 1) % fests.Count].id; calScroll = Vector2.zero;
                        Event.current.Use();
                    }
                }
            }
            y += 5 * ch + 6;

            // legenda i opis pory roku
            float lx = x;
            GUI.color = new Color(1f, 0.96f, 0.72f, 1f); GUI.DrawTexture(new Rect(lx, y + 5, 9, 9), SpriteLib.White); GUI.color = Color.white;
            GUI.Label(new Rect(lx + 13, y, 70, 20), UIStyle.Col("pełnia", UIStyle.dim), UIStyle.labelSmall);
            lx += 82;
            GUI.color = new Color(0.75f, 0.75f, 0.8f, 0.9f); GUI.DrawTexture(new Rect(lx, y + 5, 9, 9), SpriteLib.White);
            GUI.color = new Color(0.12f, 0.12f, 0.16f, 1f); GUI.DrawTexture(new Rect(lx + 1, y + 6, 7, 7), SpriteLib.White); GUI.color = Color.white;
            GUI.Label(new Rect(lx + 13, y, 50, 20), UIStyle.Col("nów", UIStyle.dim), UIStyle.labelSmall);
            lx += 62;
            CalFrame(new Rect(lx, y + 4, 11, 11), UIStyle.gold, 2);
            GUI.Label(new Rect(lx + 15, y, 50, 20), UIStyle.Col("dziś", UIStyle.dim), UIStyle.labelSmall);
            lx += 64;
            GUI.color = new Color(UIStyle.gold.r, UIStyle.gold.g, UIStyle.gold.b, 0.95f); GUI.DrawTexture(new Rect(lx, y + 12, 14, 4), SpriteLib.White); GUI.color = Color.white;
            GUI.Label(new Rect(lx + 18, y, x + w - lx - 18, 20), UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, "święto (kliknij, by przeczytać)", x + w - lx - 18, 20), UIStyle.dim), UIStyle.labelSmall);
            y += legendH;
            GUI.Label(new Rect(x, y, w, loreH), UIStyle.Col(lore, UIStyle.parchment), UIStyle.wrapSmall);
        }

        string CalDayTip(int d, List<FestivalDef> fests, bool full, bool nw, bool isToday, int fromToday)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(Calendar.WeekDays[Calendar.WeekDayOfMonthDay(d)]).Append(", ").Append(d).Append(' ').Append(Calendar.MonthsGen[calMonth]).Append("</b>");
            if (isToday) sb.Append("\n").Append(UIStyle.Col("Dziś", UIStyle.gold));
            else if (fromToday > 0) sb.Append("\n").Append(UIStyle.Col("Za " + fromToday + " " + U.Plural(fromToday, "dzień", "dni", "dni"), UIStyle.dim));
            else sb.Append("\n").Append(UIStyle.Col(-fromToday + " " + U.Plural(-fromToday, "dzień", "dni", "dni") + " temu", UIStyle.dim));
            foreach (var f in fests)
                sb.Append("\n").Append(UIStyle.Col(f.name, SpriteLib.Hex(f.color ?? "#e8c15a"))).Append(" – ").Append(game.FestivalPlace(f));
            if (full) sb.Append("\nPełnia: nad wodą pojawiają się topielice, magia powietrza jest silniejsza.");
            if (nw) sb.Append("\nNów: najciemniejsze noce w miesiącu.");
            return sb.ToString();
        }

        static void CalFrame(Rect r, Color c, float th)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, th), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.x, r.yMax - th, r.width, th), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.x, r.y, th, r.height), SpriteLib.White);
            GUI.DrawTexture(new Rect(r.xMax - th, r.y, th, r.height), SpriteLib.White);
            GUI.color = Color.white;
        }

        // ------------------------------------------------------------------ lista świąt i opis wybranego
        void DrawCalendarFestivals(Rect rr)
        {
            float x = rr.x + 10, w = rr.width - 20, y = rr.y + 8;
            GUI.Label(new Rect(x, y, w, 22), "Święta doroczne", calSecStyle);
            y += 26;
            var list = new List<FestivalDef>(db.festivals);
            list.Sort((a, b) => (System.Math.Max(0, a.month) * 100 + a.dayFrom).CompareTo(System.Math.Max(0, b.month) * 100 + b.dayFrom));
            if (calSel == null || !list.Exists(f => f.id == calSel)) calSel = list.Count > 0 ? list[0].id : null;
            const float rowH = 46;
            var mouse = Event.current.mousePosition;
            foreach (var f in list)
            {
                var row = new Rect(x, y, w, rowH - 4);
                bool sel = f.id == calSel;
                var fc = SpriteLib.Hex(f.color ?? "#e8c15a");
                GUI.color = sel ? new Color(1, 0.85f, 0.4f, 0.2f) : row.Contains(mouse) ? new Color(1, 0.85f, 0.4f, 0.08f) : new Color(1, 1, 1, 0.03f);
                GUI.DrawTexture(row, SpriteLib.White);
                GUI.color = fc; GUI.DrawTexture(new Rect(row.x, row.y, 5, row.height), SpriteLib.White); GUI.color = Color.white;
                int days = game.DaysToFestival(f, out int left);
                string status = days == 0 ? UIStyle.Col("trwa – jeszcze " + left + " " + U.Plural(left, "dzień", "dni", "dni"), UIStyle.good)
                    : UIStyle.Col("za " + days + " " + U.Plural(days, "dzień", "dni", "dni"), UIStyle.dim);
                float sw = Mathf.Min(170, w * 0.38f);
                GUI.Label(new Rect(row.x + 12, row.y + 2, w - 16 - sw, 22), UIStyle.Fit(calNameStyle, f.name, w - 20 - sw, 22), calNameStyle);
                GUI.Label(new Rect(row.xMax - sw - 4, row.y + 3, sw, 20), status, UIStyle.labelSmall.Clone(TextAnchor.MiddleRight));
                string sub = Game.FestivalDates(f) + " · " + game.FestivalPlace(f);
                GUI.Label(new Rect(row.x + 12, row.y + 22, w - 16, 20), UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, sub, w - 20, 20), UIStyle.dim), UIStyle.labelSmall);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && row.Contains(mouse))
                {
                    calSel = f.id; calScroll = Vector2.zero; ShowFestivalMonth(f.id);
                    Event.current.Use();
                }
                y += rowH;
            }
            y += 4;
            var fd = db.festivals.Find(f => f.id == calSel);
            if (fd == null) return;
            var dr = new Rect(rr.x + 4, y, rr.width - 8, rr.yMax - 6 - y);
            float cw = dr.width - 26;
            float h = CalendarFestivalDetail(fd, cw, false);
            calScroll = GUI.BeginScrollView(dr, calScroll, new Rect(0, 0, cw, Mathf.Max(dr.height - 4, h)));
            CalendarFestivalDetail(fd, cw, true);
            GUI.EndScrollView();
        }

        /// <summary>Opis święta – ten sam układ liczy wysokość (draw = false) i rysuje.</summary>
        float CalendarFestivalDetail(FestivalDef f, float w, bool draw)
        {
            float x = 6, y = 4, tw = w - 12;
            var fc = SpriteLib.Hex(f.color ?? "#e8c15a");
            y += Para(f.name, UIStyle.wrapBold, fc, x, y, tw, draw) + 2;
            int len = f.dayTo - f.dayFrom + 1;
            string godId = f.month >= 0 ? Calendar.SeasonGod[f.month] : null;
            var god = godId != null ? db.God(godId) : null;
            string when = "<b>Kiedy:</b> " + Game.FestivalDates(f) + " (" + len + " " + U.Plural(len, "dzień", "dni", "dni")
                + (f.month >= 0 ? ", " + Calendar.SeasonName[f.month] + (god != null ? " – pora " + db.GodGen(godId) : "") : "") + ")";
            y += Para(when, UIStyle.wrapSmall, UIStyle.parchment, x, y, tw, draw);
            y += Para("<b>Gdzie:</b> " + game.FestivalPlace(f), UIStyle.wrapSmall, UIStyle.parchment, x, y, tw, draw);
            int days = game.DaysToFestival(f, out int left);
            string status = days == 0 ? "Trwa teraz – jeszcze " + left + " " + U.Plural(left, "dzień", "dni", "dni") + "."
                : "Zaczyna się za " + days + " " + U.Plural(days, "dzień", "dni", "dni") + ".";
            y += Para(status, UIStyle.wrapSmall, days == 0 ? UIStyle.good : UIStyle.dim, x, y, tw, draw) + 6;
            if (!string.IsNullOrEmpty(f.lore ?? f.desc)) y += Para(f.lore ?? f.desc, UIStyle.wrapSmall, UIStyle.parchment, x, y, tw, draw) + 6;
            var effects = new List<string>();
            if (f.priceMod < 0.999f) effects.Add("jedzenie i składniki tanieją o " + Mathf.RoundToInt((1 - f.priceMod) * 100) + "%");
            if (f.kingdom != null) effects.Add("obchodzi je tylko jedno królestwo (" + game.KingdomName(f.kingdom) + ")");
            if (effects.Count > 0) y += Para("W czasie święta: " + string.Join(", ", effects) + ".", UIStyle.wrapSmall, UIStyle.dim, x, y, tw, draw) + 4;
            string note = game.FestivalNote(f);
            if (note != null) y += Para(note, UIStyle.wrapSmall, UIStyle.good, x, y, tw, draw) + 4;
            return y + 4;
        }
    }
}
