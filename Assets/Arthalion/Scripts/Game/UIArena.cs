// Arthalion RPG - okno Amfiteatru (część 79): zapisy na dziesięć walk u Mistrza Igrzysk (po lewej drabinka, po prawej wybrana
// walka: przeciwnicy z poziomem, wpisowe, wygrana, PD i rada Mistrza po pierwszej porażce) oraz zawody Festiwalu Łowieckiego.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        int arenaSel = -1;          // wybrana walka (1–10)
        bool arenaFestivalTab;
        Vector2 arenaScroll;
        readonly Vector2[] arenaFestScroll = new Vector2[3];
        static GUIStyle arenaRowStyle, arenaRowSub, arenaHead, arenaSec;

        void OpenArena(bool festival)
        {
            arenaFestivalTab = festival;
            arenaSel = Mathf.Clamp(game.ArenaBeaten + 1, 1, Game.ArenaTiers.Length);
            arenaScroll = Vector2.zero;
            for (int i = 0; i < arenaFestScroll.Length; i++) arenaFestScroll[i] = Vector2.zero;
            panel = Panel.Arena; targeting = null;
        }

        void DrawArena()
        {
            if (game.level == null || game.level.locationId != Game.ArenaLocation) { panel = Panel.None; return; }
            if (arenaRowStyle == null)
            {
                arenaRowStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 15, wordWrap = false, clipping = TextClipping.Clip };
                arenaRowSub = new GUIStyle(UIStyle.labelSmall) { wordWrap = false, clipping = TextClipping.Clip };
                arenaHead = new GUIStyle(UIStyle.header) { wordWrap = false };
                arenaSec = new GUIStyle(UIStyle.labelBold) { fontSize = 14, normal = { textColor = UIStyle.gold } };
            }
            var r = PanelRect(Mathf.Min(1040, VW - 20), Mathf.Min(660, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 300, 28), "Amfiteatr Kaldornu", UIStyle.header);
            if (CloseButton(r)) return;
            // zakładki
            float tx = r.x + 330, ty = r.y + 12;
            if (GUI.Button(new Rect(tx, ty, 150, 28), "Walki", arenaFestivalTab ? UIStyle.buttonSmall : UIStyle.Sel(UIStyle.buttonSmall))) arenaFestivalTab = false;
            if (GUI.Button(new Rect(tx + 158, ty, 250, 28), "Zawody Festiwalu Łowieckiego", arenaFestivalTab ? UIStyle.Sel(UIStyle.buttonSmall) : UIStyle.buttonSmall)) arenaFestivalTab = true;
            float top = r.y + 50;
            // wygrana do odebrania – pasek nad treścią
            if (game.ArenaRewardPending)
            {
                var pr = new Rect(r.x + 16, top, r.width - 32, 32);
                GUI.Box(pr, "", UIStyle.panelDark);
                var a = game.state.arena;
                string what = (a.pendingGold > 0 ? Game.Money(a.pendingGold) : "") + (a.pendingXp > 0 ? (a.pendingGold > 0 ? " i " : "") + a.pendingXp + " PD" : "")
                    + (!string.IsNullOrEmpty(a.pendingPrize) ? " oraz trofeum: " + (db.Item(a.pendingPrize)?.name ?? a.pendingPrize) : "");
                GUI.Label(new Rect(pr.x + 10, pr.y + 6, pr.width - 200, 22), UIStyle.Col(UIStyle.Fit(UIStyle.label, "Wygrana czeka: " + what, pr.width - 200, 22), UIStyle.gold), UIStyle.label);
                if (GUI.Button(new Rect(pr.xMax - 180, pr.y + 3, 172, 26), "Odbierz wygraną", UIStyle.buttonSmall)) game.ArenaClaimReward();
                top += 38;
            }
            if (arenaFestivalTab) DrawArenaFestival(r, top); else DrawArenaLadder(r, top);
        }

        // ------------------------------------------------------------------ drabinka walk
        void DrawArenaLadder(Rect r, float top)
        {
            float lw = Mathf.Min(360, (r.width - 42) * 0.38f);
            var lr = new Rect(r.x + 16, top, lw, r.yMax - 16 - top);
            var rr = new Rect(lr.xMax + 10, top, r.xMax - 16 - lr.xMax - 10, lr.height);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Box(rr, "", UIStyle.panelDark);
            var a = game.state.arena;
            string record = "Wygrane walki: " + game.ArenaBeaten + "/" + Game.ArenaTiers.Length + (a != null ? " · bilans " + a.wins + ":" + a.defeats : "");
            GUI.Label(new Rect(lr.x + 8, lr.y + 4, lw - 16, 20), UIStyle.Col(UIStyle.Fit(UIStyle.labelSmall, record, lw - 16, 20), UIStyle.dim), UIStyle.labelSmall);
            float rowH = Mathf.Floor(Mathf.Clamp((lr.height - 32) / Game.ArenaTiers.Length, 34, 52));
            for (int i = 0; i < Game.ArenaTiers.Length; i++)
            {
                var t = Game.ArenaTiers[i];
                var row = new Rect(lr.x + 4, lr.y + 28 + i * rowH, lw - 8, rowH - 3);
                int st = game.ArenaTierStatus(t.n);
                bool sel = arenaSel == t.n;
                GUI.color = new Color(1, 1, 1, sel ? 0.16f : row.Contains(Event.current.mousePosition) ? 0.09f : 0.04f);
                GUI.DrawTexture(row, SpriteLib.White);
                GUI.color = st == 2 ? new Color(0.55f, 0.9f, 0.5f, 0.9f) : st == 1 ? new Color(0.95f, 0.82f, 0.45f, 0.9f) : new Color(0.5f, 0.5f, 0.5f, 0.6f);
                GUI.DrawTexture(new Rect(row.x, row.y, 4, row.height), SpriteLib.White);
                GUI.color = Color.white;
                var foe = db.Monster(t.foes[0]);
                if (foe != null && rowH >= 40) UIStyle.Icon(new Rect(row.x + 8, row.y + (row.height - 32) / 2, 32, 32), SpriteLib.Get("actors", foe.sprite ?? foe.id), st == 0 ? new Color(0.45f, 0.45f, 0.45f) : Color.white);
                float nx = row.x + (rowH >= 40 ? 46 : 10), nw = row.xMax - nx - 6;
                string name = t.n + ". " + t.name;
                GUI.Label(new Rect(nx, row.y + 2, nw, 20), UIStyle.Col(UIStyle.Fit(arenaRowStyle, name, nw, 20), st == 0 ? UIStyle.dim : UIStyle.parchment), arenaRowStyle);
                string sub = st == 2 ? UIStyle.Col("wygrana", UIStyle.good) : st == 1 ? UIStyle.Col("następna", UIStyle.gold) : UIStyle.Col("zamknięta", UIStyle.dim);
                sub += UIStyle.Col(" · wpisowe " + Game.Money(game.ArenaStake(t.n)) + " · poz. " + game.ArenaTierLevel(t.n), UIStyle.dim);
                if (row.height >= 36) GUI.Label(new Rect(nx, row.y + 20, nw, 18), sub, arenaRowSub);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { arenaSel = t.n; arenaScroll = Vector2.zero; }
            }
            DrawArenaTierDetails(rr);
        }

        void DrawArenaTierDetails(Rect rr)
        {
            var t = Game.ArenaTierDef(arenaSel);
            if (t == null) return;
            int st = game.ArenaTierStatus(t.n);
            float x = rr.x + 12, w = rr.width - 24;
            float btnH = 34, btnTop = rr.yMax - btnH - 10;
            // treść przewijana nad przyciskiem
            var content = BuildArenaTierText(t, st);
            float textH = Mathf.Ceil(UIStyle.wrap.CalcHeight(new GUIContent(content), w - 16)) + 8;
            var view = new Rect(rr.x + 4, rr.y + 44, rr.width - 8, btnTop - rr.y - 52);
            GUI.Label(new Rect(x, rr.y + 8, w, 30), UIStyle.Fit(arenaHead, "Walka " + t.n + " · " + t.name, w, 30), arenaHead);
            arenaScroll = GUI.BeginScrollView(view, arenaScroll, new Rect(0, 0, view.width - 20, Mathf.Max(view.height - 4, textH + 74)));
            // przeciwnicy z grafiką
            float px = 8;
            var seen = new HashSet<string>();
            foreach (var id in t.foes)
            {
                if (!seen.Add(id)) continue;
                var md = db.Monster(id);
                if (md == null) continue;
                UIStyle.Icon(new Rect(px, 4, 48, 48), SpriteLib.Get("actors", md.sprite ?? md.id), st == 0 && t.n > game.ArenaBeaten + 1 ? new Color(0.6f, 0.6f, 0.6f) : Color.white);
                int cnt = 0; foreach (var f in t.foes) if (f == id) cnt++;
                int lvl = game.ArenaTierLevel(t.n) + (md.level - t.baseLevel);
                string cap = md.name.Split(',')[0] + (cnt > 1 ? " ×" + cnt : "") + "\n" + UIStyle.Col("poz. " + lvl, UIStyle.dim);
                GUI.Label(new Rect(px + 52, 2, 180, 62), cap, UIStyle.wrapSmall);
                px += 240;
                if (px > view.width - 200) break;
            }
            GUI.Label(new Rect(8, 68, view.width - 36, textH), content, UIStyle.wrap);
            GUI.EndScrollView();
            // przycisk zapisu
            string why = game.ArenaTierBlocker(t.n);
            bool rematch = st == 2 && game.ArenaChampion;
            string label = (rematch ? "Walka pokazowa" : "Wyjdź na piasek") + " (wpisowe " + Game.Money(game.ArenaStake(t.n)) + ")";
            var br = new Rect(rr.xMax - 12 - 330, btnTop, 330, btnH);
            GUI.enabled = why == null;
            if (GUI.Button(br, label, UIStyle.button))
            {
                GUI.enabled = true;
                if (game.ArenaStartTier(t.n)) panel = Panel.None;
                return;
            }
            GUI.enabled = true;
            if (why != null)
            {
                GUI.Label(new Rect(x, btnTop, br.x - x - 10, btnH), UIStyle.Col(UIStyle.Fit(UIStyle.wrapSmall, game.Substitute(why), br.x - x - 10, btnH), st == 2 && !game.ArenaChampion ? UIStyle.good : UIStyle.bad), UIStyle.wrapSmall);
                if (br.Contains(Event.current.mousePosition)) tooltipText = game.Substitute(why);
            }
        }

        string BuildArenaTierText(ArenaTier t, int st)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(t.blurb).Append("\n\n");
            int stake = game.ArenaStake(t.n);
            bool rematch = st == 2 && game.ArenaChampion;
            sb.Append(UIStyle.Col("Wpisowe: ", UIStyle.gold)).Append(Game.Money(stake)).Append(UIStyle.Col("  ·  Wygrana: ", UIStyle.gold)).Append(Game.Money(stake * 2));
            if (st != 2) sb.Append(UIStyle.Col("  ·  PD: ", UIStyle.gold)).Append(game.ArenaXp(t.n));
            sb.Append("\n");
            if (rematch) sb.Append(UIStyle.Col("Walka pokazowa: wygrana podwaja wpisowe, ale PD już nie daje.", UIStyle.dim)).Append("\n");
            sb.Append(t.yieldPct > 0 ? "Ludzie się poddają, gdy zostanie im " + t.yieldPct + "% zdrowia." : "Bestie walczą do końca.");
            sb.Append(" Walki nie są śmiertelne – przegrywasz, gdy opadniesz z sił (nikt nie zabija pokonanego).\n");
            if (t.rep > 0 && st != 2) sb.Append(UIStyle.Col("Za pierwszą wygraną: reputacja w Ligorcie +" + t.rep + (t.n == Game.ArenaTiers.Length ? " i Medalion Mistrza Areny" : "") + ".", UIStyle.dim)).Append("\n");
            int losses = game.ArenaLosses(t.n);
            if (losses > 0) sb.Append(UIStyle.Col("Porażki w tej walce: " + losses + ".", UIStyle.dim)).Append("\n");
            sb.Append("\n").Append(UIStyle.Col("Rada Mistrza Igrzysk", UIStyle.gold)).Append("\n");
            sb.Append(game.ArenaHintKnown(t.n) ? "„" + t.hint + "”" : UIStyle.Col("Gotfryd dzieli się radą z tymi, którzy już raz polegli na tym piasku.", UIStyle.dim));
            return sb.ToString();
        }

        // ------------------------------------------------------------------ zawody festiwalowe
        void DrawArenaFestival(Rect r, float top)
        {
            var box = new Rect(r.x + 16, top, r.width - 32, r.yMax - 16 - top);
            GUI.Box(box, "", UIStyle.panelDark);
            bool fest = game.ArenaFestivalNow;
            var fdef = db.festivals.Find(f => f.id == Game.ArenaFestival);
            int days = fdef != null ? game.DaysToFestival(fdef, out int left) : 0;
            string head = fest ? "Festiwal Łowiecki trwa – każde zawody raz na festiwal." : "Zawody odbywają się w czasie Festiwalu Łowieckiego, 1–7 Wichrznia" + (fdef != null ? " (za " + days + " " + U.Plural(days, "dzień", "dni", "dni") + ")." : ".");
            GUI.Label(new Rect(box.x + 10, box.y + 6, box.width - 20, 22), UIStyle.Col(UIStyle.Fit(UIStyle.label, head, box.width - 20, 22), fest ? UIStyle.good : UIStyle.dim), UIStyle.label);
            float colW = (box.width - 20 - 2 * 10) / 3f, colTop = box.y + 34;
            for (int i = 0; i < Game.ArenaContests.Length; i++)
            {
                var c = Game.ArenaContests[i];
                var cr = new Rect(box.x + 10 + i * (colW + 10), colTop, colW, box.yMax - 10 - colTop);
                GUI.color = new Color(1, 1, 1, 0.05f); GUI.DrawTexture(cr, SpriteLib.White); GUI.color = Color.white;
                GUI.Label(new Rect(cr.x + 8, cr.y + 6, cr.width - 16, 24), UIStyle.Fit(arenaSec, c.name, cr.width - 16, 24), arenaSec);
                string text = ArenaContestText(c);
                float btnTop = cr.yMax - 44;
                var view = new Rect(cr.x + 2, cr.y + 32, cr.width - 4, btnTop - cr.y - 38);
                float th = Mathf.Ceil(UIStyle.wrapSmall.CalcHeight(new GUIContent(text), view.width - 28)) + 6;
                arenaFestScroll[i] = GUI.BeginScrollView(view, arenaFestScroll[i], new Rect(0, 0, view.width - 20, Mathf.Max(view.height - 4, th)));
                GUI.Label(new Rect(6, 0, view.width - 28, th), text, UIStyle.wrapSmall);
                GUI.EndScrollView();
                string why = game.ArenaContestBlocker(c.id);
                var br = new Rect(cr.x + 8, btnTop + 4, cr.width - 16, 32);
                GUI.enabled = why == null;
                if (GUI.Button(br, game.ArenaContestDoneThisYear(c.id) ? "Startowano w tym roku" : "Zgłoś się (" + Game.Money(c.fee) + ")", UIStyle.buttonSmall))
                {
                    GUI.enabled = true;
                    if (game.ArenaStartContest(c.id)) panel = Panel.None;
                    return;
                }
                GUI.enabled = true;
                if (why != null && br.Contains(Event.current.mousePosition)) tooltipText = game.Substitute(why);
            }
        }

        string ArenaContestText(ArenaContest c)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(c.blurb).Append("\n\n").Append(c.rules).Append("\n\n");
            var trophy = db.Item(c.trophy);
            bool hasTrophy = game.state.arena != null && game.state.arena.trophies.Contains(c.id);
            sb.Append(UIStyle.Col("Nagrody", UIStyle.gold)).Append("\n");
            sb.Append("1. miejsce: " + Game.Money(c.prize1) + (trophy != null && !hasTrophy ? " i " + trophy.name : "") + ", reputacja w Ligorcie +" + c.rep + "\n");
            sb.Append("2. miejsce: " + Game.Money(c.prize2) + "\n3. miejsce: zwrot wpisowego\n");
            var rivals = game.ArenaRivals(c.id);
            if (rivals.Count > 0)
            {
                sb.Append("\n").Append(UIStyle.Col(game.ArenaFestivalNow ? "Wyniki rywali w tym roku" : "Rywale (wyniki poznasz na festiwalu)", UIStyle.gold)).Append("\n");
                foreach (var rv in rivals) sb.Append(rv.name + (game.ArenaFestivalNow ? " – " + rv.score + " pkt" : "") + "\n");
            }
            if (c.id == "tourney")
            {
                sb.Append("\n").Append(UIStyle.Col("Rycerze turnieju", UIStyle.gold)).Append("\n");
                for (int k = 1; k <= Game.ArenaTourneyRounds; k++) sb.Append(k + ". " + game.TourneyFoeName(k) + " (poz. " + game.TourneyFoeLevel(k) + ")\n");
            }
            return sb.ToString().TrimEnd('\n');
        }
    }
}
