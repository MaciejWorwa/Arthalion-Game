// Arthalion RPG - menu główne, tworzenie postaci, pauza, zapis/odczyt, opcje, śmierć, zakończenia, pomoc.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        // stan kreatora
        Game.NewGameOptions cc;
        Vector2 ccScroll, descScroll;
        string ccInfo = "";
        Texture2D menuBg;

        void DrawBackground()
        {
            if (menuBg == null) menuBg = Resources.Load<Texture2D>("Arthalion/Sprites/world/" + db.config.worldMapTexture);
            if (menuBg != null)
            {
                float aspect = menuBg.width / (float)menuBg.height;
                float w = Mathf.Max(VW, VH * aspect), h = w / aspect;
                GUI.color = new Color(0.55f, 0.55f, 0.6f, 1);
                GUI.DrawTexture(new Rect((VW - w) / 2, (VH - h) / 2, w, h), menuBg);
                GUI.color = Color.white;
            }
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, VW, VH), SpriteLib.White);
            GUI.color = Color.white;
        }

        void DrawMainMenu()
        {
            DrawBackground();
            GUI.Label(new Rect(0, VH * 0.12f, VW, 60), "ARTHALION", UIStyle.title);
            GUI.Label(new Rect(0, VH * 0.12f + 58, VW, 30), "Piąty Klucz", new GUIStyle(UIStyle.centerBig) { normal = { textColor = UIStyle.parchment } });
            GUI.Label(new Rect(0, VH * 0.12f + 92, VW, 24), "Rok 1046 III Ery. Wrota Wymiarów stoją otworem.", new GUIStyle(UIStyle.center) { normal = { textColor = UIStyle.dim } });
            float w = 320, x = (VW - w) / 2, y = VH * 0.42f;
            if (GUI.Button(new Rect(x, y, w, 44), "Nowa gra", UIStyle.button)) { cc = new Game.NewGameOptions { name = "", race = "human", profession = "mercenary", homeland = "ligort", gender = "m" }; ccInfo = "race"; screen = Screen2.Create; }
            y += 52;
            bool hasAuto = File.Exists(SlotPath("auto"));
            GUI.enabled = hasAuto;
            if (GUI.Button(new Rect(x, y, w, 44), "Kontynuuj", UIStyle.button)) LoadGame("auto");
            GUI.enabled = true;
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Wczytaj grę", UIStyle.button)) { panel = Panel.SaveLoad; saveMode = false; }
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Opcje", UIStyle.button)) panel = Panel.Options;
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Wyjście", UIStyle.button)) Application.Quit();
            if (!string.IsNullOrEmpty(loadError)) GUI.Label(new Rect(20, VH - 60, VW - 40, 40), UIStyle.Col(loadError, UIStyle.bad), UIStyle.wrap);
            GUI.Label(new Rect(20, VH - 28, VW - 40, 24), string.Join("   ·   ", db.config.credits), new GUIStyle(UIStyle.labelSmall) { normal = { textColor = UIStyle.dim } });
            if (panel == Panel.SaveLoad) DrawSaveLoad();
            if (panel == Panel.Options) DrawOptions();
        }

        void DrawGameOver()
        {
            DrawBackground();
            var r = new Rect(VW / 2 - 330, VH / 2 - 180, 660, 360);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x, r.y + 20, r.width, 40), "Koniec wędrówki", UIStyle.header.Clone(TextAnchor.MiddleCenter));
            GUI.Label(new Rect(r.x + 30, r.y + 80, r.width - 60, 180), game.gameOverText ?? "", UIStyle.center);
            if (GUI.Button(new Rect(r.x + r.width / 2 - 110, r.y + r.height - 60, 220, 40), "Menu główne", UIStyle.button)) { screen = Screen2.Menu; panel = Panel.None; }
        }

        // ------------------------------------------------------------------ kreator postaci
        void DrawCreate()
        {
            DrawBackground();
            float W = Mathf.Min(1180, VW - 40), H = Mathf.Min(820, VH - 40);
            var r = new Rect((VW - W) / 2, (VH - H) / 2, W, H);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, 500, 30), "Tworzenie postaci", UIStyle.header);
            float colW = 250, x0 = r.x + 20, y0 = r.y + 52;
            // imię i płeć
            GUI.Label(new Rect(x0, y0, 80, 26), "Imię:", UIStyle.label);
            cc.name = GUI.TextField(new Rect(x0 + 60, y0, colW - 60, 28), cc.name ?? "", 24, UIStyle.textField);
            y0 += 36;
            if (GUI.Button(new Rect(x0, y0, colW / 2 - 4, 28), "Mężczyzna", cc.gender == "m" ? UIStyle.buttonSel : UIStyle.buttonSmall)) cc.gender = "m";
            if (GUI.Button(new Rect(x0 + colW / 2 + 4, y0, colW / 2 - 4, 28), "Kobieta", cc.gender == "f" ? UIStyle.buttonSel : UIStyle.buttonSmall)) cc.gender = "f";
            y0 += 40;
            GUI.Label(new Rect(x0, y0, colW, 24), "Rasa", UIStyle.labelBold); y0 += 26;
            foreach (var race in db.races.Values)
            {
                if (!race.playable) continue;
                if (GUI.Button(new Rect(x0, y0, colW, 28), race.name, cc.race == race.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.race = race.id; cc.skin = 0; cc.hair = 0; ccInfo = "race"; }
                y0 += 31;
            }
            y0 += 8;
            GUI.Label(new Rect(x0, y0, colW, 24), "Ojczyzna (miejsce startu)", UIStyle.labelBold); y0 += 26;
            foreach (var h in db.homelands.Values)
            {
                if (GUI.Button(new Rect(x0, y0, colW, 28), h.name + " – " + db.LocationName(h.startLocation), cc.homeland == h.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.homeland = h.id; ccInfo = "home"; }
                y0 += 31;
            }
            // kolumna 2: profesja, bóg
            float x1 = x0 + colW + 20; float y1 = r.y + 52;
            GUI.Label(new Rect(x1, y1, colW, 24), "Profesja", UIStyle.labelBold); y1 += 26;
            foreach (var p in db.professions.Values)
            {
                if (p.id == "general") continue;
                if (GUI.Button(new Rect(x1, y1, colW, 28), p.name, cc.profession == p.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.profession = p.id; ccInfo = "prof"; if (p.needsGod && string.IsNullOrEmpty(cc.god)) cc.god = "pansus"; }
                y1 += 31;
            }
            var prof = db.professions[cc.profession];
            y1 += 8;
            GUI.Label(new Rect(x1, y1, colW, 24), prof.needsGod ? "Bóg (Znamię kapłańskie)" : "Patron (opcjonalnie)", UIStyle.labelBold); y1 += 26;
            if (!prof.needsGod)
            {
                if (GUI.Button(new Rect(x1, y1, colW, 26), "Brak patrona", string.IsNullOrEmpty(cc.god) ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.god = ""; ccInfo = "god"; }
                y1 += 29;
            }
            foreach (var g in db.gods.Values)
            {
                if (g.forbidden) continue;
                if (GUI.Button(new Rect(x1, y1, colW, 26), g.name + " (" + GameDB.ElementName(g.element).ToLower() + ")", cc.god == g.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.god = g.id; ccInfo = "god"; }
                y1 += 29;
            }
            if (prof.wildMage)
            {
                y1 += 6;
                GUI.Label(new Rect(x1, y1, colW, 24), "Pierwszy żywioł daru", UIStyle.labelBold); y1 += 26;
                if (string.IsNullOrEmpty(cc.startElement)) cc.startElement = "fire";
                for (int i = 0; i < GameDB.Elements.Length; i++)
                {
                    var el = GameDB.Elements[i];
                    if (GUI.Button(new Rect(x1 + (i % 3) * (colW / 3), y1 + (i / 3) * 28, colW / 3 - 3, 26), GameDB.ElementNames[i], cc.startElement == el ? UIStyle.buttonSel : UIStyle.buttonSmall)) cc.startElement = el;
                }
                y1 += 60;
            }
            // kolumna 3: atrybuty i wygląd
            float x2 = x1 + colW + 20; float y2 = r.y + 52;
            int used = 0; foreach (var kv in cc.attrs) used += kv.Value;
            int left = db.config.startAttributePoints - used;
            GUI.Label(new Rect(x2, y2, 300, 24), "Atrybuty (punkty: " + left + ")", UIStyle.labelBold); y2 += 28;
            var race0 = db.races[cc.race];
            for (int i = 0; i < GameDB.Attributes.Length; i++)
            {
                string a = GameDB.Attributes[i];
                int alloc = U.GetOr(cc.attrs, a);
                int val = 5 + alloc + U.GetOr(race0.attrs, a) + U.GetOr(prof.attrs, a);
                GUI.Label(new Rect(x2, y2, 110, 26), GameDB.AttributeNames[i], UIStyle.label);
                if (GUI.Button(new Rect(x2 + 112, y2, 26, 26), "−", UIStyle.buttonSmall) && alloc > 0) cc.attrs[a] = alloc - 1;
                GUI.Label(new Rect(x2 + 142, y2, 34, 26), val.ToString(), UIStyle.labelBold.Clone(TextAnchor.MiddleCenter));
                if (GUI.Button(new Rect(x2 + 178, y2, 26, 26), "+", UIStyle.buttonSmall) && left > 0 && alloc < 4) cc.attrs[a] = alloc + 1;
                if (attrDescStyle == null) attrDescStyle = new GUIStyle(UIStyle.labelSmall) { normal = { textColor = UIStyle.dim }, fontSize = 11, wordWrap = false };
                GUI.Label(new Rect(x2 + 210, y2 + 4, Mathf.Max(200, r.xMax - x2 - 230), 26), GameDB.AttributeDesc[i], attrDescStyle);
                if (new Rect(x2, y2, Mathf.Max(410, r.xMax - x2 - 20), 28).Contains(Event.current.mousePosition)) tooltipText = GameDB.AttributeTips[i];
                y2 += 30;
            }
            y2 += 10;
            GUI.Label(new Rect(x2, y2, 200, 24), "Wygląd", UIStyle.labelBold); y2 += 26;
            Rect pv = new Rect(x2, y2, 96, 96);
            GUI.Box(pv, "", UIStyle.slot);
            UIStyle.Icon(new Rect(pv.x + 8, pv.y + 8, 80, 80), PreviewSprite());
            if (race0.skinColors.Count > 1)
            {
                GUI.Label(new Rect(x2 + 110, y2 + 6, 60, 24), "Skóra", UIStyle.label);
                if (GUI.Button(new Rect(x2 + 170, y2 + 4, 28, 26), "<", UIStyle.buttonSmall)) cc.skin = (cc.skin + race0.skinColors.Count - 1) % race0.skinColors.Count;
                if (GUI.Button(new Rect(x2 + 202, y2 + 4, 28, 26), ">", UIStyle.buttonSmall)) cc.skin = (cc.skin + 1) % race0.skinColors.Count;
            }
            if (race0.hairColors.Count > 1)
            {
                GUI.Label(new Rect(x2 + 110, y2 + 40, 60, 24), "Włosy", UIStyle.label);
                if (GUI.Button(new Rect(x2 + 170, y2 + 38, 28, 26), "<", UIStyle.buttonSmall)) cc.hair = (cc.hair + race0.hairColors.Count - 1) % race0.hairColors.Count;
                if (GUI.Button(new Rect(x2 + 202, y2 + 38, 28, 26), ">", UIStyle.buttonSmall)) cc.hair = (cc.hair + 1) % race0.hairColors.Count;
            }
            y2 += 108;
            cc.hardcore = GUI.Toggle(new Rect(x2, y2, 380, 26), cc.hardcore, " Tryb hardkorowy (śmierć jest ostateczna)", UIStyle.toggle);
            y2 += 34;
            // opis
            var dr = new Rect(x2, y2, r.xMax - x2 - 20, r.yMax - y2 - 70);
            GUI.Box(dr, "", UIStyle.panelDark);
            string desc = CreateDesc();
            float dh = UIStyle.wrap.CalcHeight(new GUIContent(desc), dr.width - 30);
            descScroll = GUI.BeginScrollView(new Rect(dr.x + 6, dr.y + 6, dr.width - 12, dr.height - 12), descScroll, new Rect(0, 0, dr.width - 30, dh + 10));
            GUI.Label(new Rect(0, 0, dr.width - 30, dh + 10), desc, UIStyle.wrap);
            GUI.EndScrollView();
            // przyciski
            if (GUI.Button(new Rect(r.x + 20, r.yMax - 56, 160, 40), "Wróć", UIStyle.button)) screen = Screen2.Menu;
            bool ok = !string.IsNullOrWhiteSpace(cc.name) && left == 0 && (!prof.needsGod || !string.IsNullOrEmpty(cc.god));
            GUI.enabled = ok;
            if (GUI.Button(new Rect(r.xMax - 240, r.yMax - 56, 220, 40), "Rozpocznij wędrówkę", UIStyle.button))
            {
                cc.seed = DateTime.Now.Ticks & 0x7fffffff;
                StartNewGame(cc);
            }
            GUI.enabled = true;
            if (!ok) GUI.Label(new Rect(r.xMax - 640, r.yMax - 50, 390, 30), UIStyle.Col(string.IsNullOrWhiteSpace(cc.name) ? "Podaj imię." : left > 0 ? "Rozdaj wszystkie punkty atrybutów." : "Wybierz boga.", UIStyle.bad), UIStyle.label.Clone(TextAnchor.MiddleRight));
            DrawTooltip();
        }
        GUIStyle attrDescStyle;

        Sprite PreviewSprite()
        {
            string name = "pc_" + cc.race + "_" + cc.profession + "_" + cc.gender;
            var race = db.races[cc.race];
            if ((cc.skin == 0 && cc.hair == 0) || race.skinColors.Count == 0) return SpriteLib.Get("actors", name);
            var map = new Dictionary<Color32, Color32>();
            var s0 = SpriteLib.Hex(race.skinColors[0]); var s1 = SpriteLib.Hex(race.skinColors[Mathf.Clamp(cc.skin, 0, race.skinColors.Count - 1)]);
            map[s0] = s1; map[SpriteLib.Shade(s0, 0.78f)] = SpriteLib.Shade(s1, 0.78f);
            if (race.hairColors.Count > 0)
            {
                var h0 = SpriteLib.Hex(race.hairColors[0]); var h1 = SpriteLib.Hex(race.hairColors[Mathf.Clamp(cc.hair, 0, race.hairColors.Count - 1)]);
                map[h0] = h1; map[SpriteLib.Shade(h0, 0.78f)] = SpriteLib.Shade(h1, 0.78f);
            }
            return SpriteLib.Recolor("actors", name, map, cc.skin + "_" + cc.hair);
        }

        string CreateDesc()
        {
            var sb = new System.Text.StringBuilder();
            var race = db.races[cc.race];
            var prof = db.professions[cc.profession];
            var home = db.homelands[cc.homeland];
            sb.Append(UIStyle.Col(race.name, UIStyle.gold)).Append("\n").Append(race.desc).Append("\n");
            foreach (var t in race.traits) if (db.traits.TryGetValue(t, out var td)) sb.Append("• ").Append(UIStyle.Col(td.name, UIStyle.good)).Append(": ").Append(td.desc).Append("\n");
            sb.Append("\n").Append(UIStyle.Col(prof.name, UIStyle.gold)).Append("\n").Append(prof.desc).Append("\n");
            if (prof.attrs.Count > 0) { var ps = new List<string>(); foreach (var kv in prof.attrs) ps.Add(GameDB.AttrName(kv.Key) + " " + (kv.Value > 0 ? "+" : "") + kv.Value); sb.Append("Atrybuty: ").Append(string.Join(", ", ps)).Append("\n"); }
            if (prof.skills.Count > 0) { var ps = new List<string>(); foreach (var kv in prof.skills) ps.Add(GameDB.SkillName(kv.Key) + " " + (int)kv.Value); sb.Append("Umiejętności na start: ").Append(string.Join(", ", ps)).Append("\n"); }
            if (prof.startAbilities.Count > 0) { sb.Append("Zdolności startowe:\n"); foreach (var a in prof.startAbilities) { var ad = db.Ability(a); if (ad != null) sb.Append("• ").Append(UIStyle.Col(ad.name, UIStyle.good)).Append(": ").Append(ad.desc).Append("\n"); } }
            sb.Append("\n").Append(UIStyle.Col("Ojczyzna: " + home.name, UIStyle.gold)).Append("\n").Append(home.desc).Append("\n");
            if (!string.IsNullOrEmpty(cc.god)) { var g = db.God(cc.god); if (g != null) sb.Append("\n").Append(UIStyle.Col(g.name + " – " + g.title, UIStyle.gold)).Append("\n").Append(g.desc).Append("\n"); }
            else sb.Append("\n").Append(UIStyle.Col("Bez patrona", UIStyle.gold)).Append("\nBez boga twoja dusza w Ostatniej Podróży nie zobaczy żadnego światła, które by ją prowadziło – Kainer tylko na to czeka. Patrona możesz obrać później u kapłana.\n");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ pauza, zapis, opcje
        bool saveMode;
        void DrawPause()
        {
            var r = Center(360, 400);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x, r.y + 14, r.width, 30), "Pauza", UIStyle.header.Clone(TextAnchor.MiddleCenter));
            float y = r.y + 60, x = r.x + 40, w = r.width - 80;
            if (GUI.Button(new Rect(x, y, w, 40), "Wróć do gry", UIStyle.button)) panel = Panel.None; y += 48;
            GUI.enabled = !game.state.hardcore || true;
            if (GUI.Button(new Rect(x, y, w, 40), "Zapisz grę", UIStyle.button)) { panel = Panel.SaveLoad; saveMode = true; }
            y += 48;
            GUI.enabled = true;
            if (GUI.Button(new Rect(x, y, w, 40), "Wczytaj grę", UIStyle.button)) { panel = Panel.SaveLoad; saveMode = false; } y += 48;
            if (GUI.Button(new Rect(x, y, w, 40), "Opcje", UIStyle.button)) panel = Panel.Options; y += 48;
            if (GUI.Button(new Rect(x, y, w, 40), "Sterowanie (pomoc)", UIStyle.button)) panel = Panel.Help; y += 48;
            if (GUI.Button(new Rect(x, y, w, 40), "Zapisz i wyjdź do menu", UIStyle.button)) { SaveGame("auto"); screen = Screen2.Menu; panel = Panel.None; }
        }

        void DrawSaveLoad()
        {
            var r = Center(560, 420);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 14, 400, 30), saveMode ? "Zapisz grę" : "Wczytaj grę", UIStyle.header);
            float y = r.y + 60;
            foreach (var slot in new[] { "auto", "quick", "slot1", "slot2", "slot3" })
            {
                bool exists = File.Exists(SlotPath(slot));
                string meta = PlayerPrefs.GetString("arth_slot_" + slot, exists ? "(zapis)" : "(pusty)");
                string label = (slot == "auto" ? "Autozapis" : slot == "quick" ? "Szybki zapis (F5)" : "Miejsce " + slot.Substring(4)) + ": " + (exists ? meta : "(pusty)");
                GUI.enabled = saveMode ? slot != "auto" : exists;
                if (GUI.Button(new Rect(r.x + 20, y, r.width - 40, 40), label, UIStyle.buttonSmall))
                {
                    if (saveMode) { SaveGame(slot); panel = Panel.None; }
                    else if (LoadGame(slot)) panel = Panel.None;
                }
                GUI.enabled = true;
                y += 48;
            }
            if (GUI.Button(new Rect(r.xMax - 140, r.yMax - 52, 120, 36), "Zamknij", UIStyle.button)) panel = screen == Screen2.Game ? Panel.Pause : Panel.None;
        }

        void DrawOptions()
        {
            var r = Center(520, 330);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 14, 400, 30), "Opcje", UIStyle.header);
            float y = r.y + 64;
            GUI.Label(new Rect(r.x + 20, y, 200, 26), "Skala interfejsu: " + uiScale.ToString("0.0"), UIStyle.label);
            uiScale = GUI.HorizontalSlider(new Rect(r.x + 230, y + 8, 240, 20), uiScale, 0.6f, 1.6f);
            y += 40;
            GUI.Label(new Rect(r.x + 20, y, 200, 26), "Przybliżenie mapy: " + zoom.ToString("0.0"), UIStyle.label);
            zoom = Mathf.Round(GUI.HorizontalSlider(new Rect(r.x + 230, y + 8, 240, 20), zoom, 1f, 4f) * 2) / 2;
            y += 40;
            bool fs = UnityEngine.Screen.fullScreen;
            bool nfs = GUI.Toggle(new Rect(r.x + 20, y, 300, 26), fs, " Pełny ekran", UIStyle.toggle);
            if (nfs != fs) UnityEngine.Screen.fullScreen = nfs;
            y += 40;
            GUI.Label(new Rect(r.x + 20, y, r.width - 40, 60), "Zapisy gry: " + SaveDir, UIStyle.wrapSmall);
            if (GUI.Button(new Rect(r.xMax - 140, r.yMax - 52, 120, 36), "Zamknij", UIStyle.button))
            {
                PlayerPrefs.SetFloat("arth_ui", uiScale); PlayerPrefs.SetFloat("arth_zoom", zoom); PlayerPrefs.Save();
                panel = screen == Screen2.Game ? Panel.Pause : Panel.None;
            }
        }

        public Rect Center(float w, float h)
        {
            var r = new Rect((VW - w) / 2, (VH - h) / 2, w, h);
            UIRect(r);
            return r;
        }

        // ------------------------------------------------------------------ śmierć, zakończenie, pomoc
        void DrawDeath()
        {
            GUI.color = new Color(0.1f, 0, 0.05f, 0.6f);
            GUI.DrawTexture(new Rect(0, 0, VW, VH), SpriteLib.White);
            GUI.color = Color.white;
            var r = Center(620, 330);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x, r.y + 20, r.width, 36), "Twoja dusza opuszcza ciało", UIStyle.header.Clone(TextAnchor.MiddleCenter));
            var g = db.God(game.state.pc.god);
            string txt = "W Arthalionie śmierć nie jest końcem, lecz niebezpiecznym przejściem. Rozpoczyna się Ostatnia Podróż – " +
                (g != null ? "światło " + g.name + " będzie cię prowadzić (im silniejsza wiara, tym bliżej). " : "nie masz boga, który by cię prowadził – światło będzie dalekie i słabe. ") +
                "Uciekaj przed cieniami Kainera. Każde ich dotknięcie zostawia Piętno – trzecie oznacza koniec.\n\nPiętna Kainera: " + game.state.pc.kainerMarks + "/3";
            if (game.state.hardcore) txt = "Tryb hardkorowy: śmierć jest ostateczna.";
            GUI.Label(new Rect(r.x + 30, r.y + 70, r.width - 60, 180), txt, UIStyle.center);
            if (GUI.Button(new Rect(r.x + r.width / 2 - 140, r.yMax - 60, 280, 42), game.state.hardcore ? "Koniec" : "Rozpocznij Ostatnią Podróż", UIStyle.button))
            {
                panel = Panel.None;
                game.BeginLastJourney();
                AfterPlayerAction();
            }
        }

        Vector2 victoryScroll;
        void DrawVictory()
        {
            var r = Center(700, 520);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x, r.y + 16, r.width, 36), "Piąty Klucz", UIStyle.header.Clone(TextAnchor.MiddleCenter));
            string t = game.victoryText ?? "";
            float h = UIStyle.wrap.CalcHeight(new GUIContent(t), r.width - 80);
            victoryScroll = GUI.BeginScrollView(new Rect(r.x + 30, r.y + 64, r.width - 60, r.height - 140), victoryScroll, new Rect(0, 0, r.width - 80, h + 10));
            GUI.Label(new Rect(0, 0, r.width - 80, h + 10), t, UIStyle.wrap);
            GUI.EndScrollView();
            if (GUI.Button(new Rect(r.x + 30, r.yMax - 60, 260, 40), "Kontynuuj wędrówkę", UIStyle.button)) panel = Panel.None;
            if (GUI.Button(new Rect(r.xMax - 290, r.yMax - 60, 260, 40), "Menu główne", UIStyle.button)) { SaveGame("auto"); screen = Screen2.Menu; panel = Panel.None; }
        }

        void DrawHelp()
        {
            var r = Center(800, 660);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, 600, 30), "Jak grać", UIStyle.header);
            string t =
                "<b>Ruch:</b> WASD / strzałki / klawiatura numeryczna (skosy: Q, Z, Home, PgUp, End, PgDn lub 7-9-1-3). Kliknij pole, by tam pójść.\n" +
                "<b>Atak:</b> wejdź na wroga lub kliknij go. Shift+kierunek – atak na każdego (uwaga: atak na mieszkańców to przestępstwo).\n" +
                "<b>Strzał:</b> z łukiem kliknij wroga albo F i wskaż cel. Tab – najbliższy wróg.\n" +
                "<b>Zdolności i zaklęcia:</b> klawisze 1–0 (pasek na dole). Zaklęcia kosztują energię i zostawiają <b>Piętno żywiołu</b> – przy 40 i 70 pojawiają się skutki uboczne, przy 100 ciało przemienia się na zawsze. Piętno słabnie z czasem, snem i modlitwą.\n" +
                "<b>Herezja:</b> czarowanie w osadzie bez Znamienia kapłańskiego przy świadkach budzi podejrzenie. Kapłan może legalnie władać tylko żywiołem swojego boga, guślarz – wieloma żywiołami, ale zawsze nielegalnie.\n" +
                "<b>Statystyki:</b> celność, unik i blok są w procentach – szansa trafienia = celność atakującego − unik celu. Broń zadaje obrażenia cięte, kłute albo obuchowe, a pancerz zatrzymuje je w różnym stopniu (kolczuga – cięcia, płyty – cięcia i pchnięcia, przeszywanica – obuch). Najedź myszą na dowolną wartość w panelu postaci (C), przedmiot lub zdolność, by zobaczyć, z czego wynika.\n" +
                "<b>Interakcja:</b> E – rozmowa, drzwi, skrzynie, rośliny, ołtarze, schody. G – podnieś. X – skradanie. R – odpoczynek. Spacja – czekaj turę.\n" +
                "<b>Panele:</b> I – ekwipunek, C – postać, K – zdolności i talenty, J – dziennik, B – bestiariusz, Esc – menu, F5/F9 – szybki zapis/odczyt, kółko myszy – przybliżenie.\n" +
                "<b>Mapa świata:</b> wyjdź krawędzią mapy lub przez bramę. Kliknij miejsce, wybierz sposób podróży (pieszo, konno, wozem; rzeki i morze automatycznie łodzią/statkiem). Podróż zużywa prowiant, a w drodze zdarzają się spotkania. E – wejdź do miejsca, w którym stoisz.\n" +
                "<b>Pory roku:</b> rok ma 5 pór bogów. W porze danego boga jego żywioł jest silniejszy. Roztopy spowalniają drogi, zimą przełęcze bywają zamknięte, a jesienią na morzu szaleją sztormy. Przy pełni wychodzą topielice, a magia powietrza (Księżyc to Wymiar Buaana) jest silniejsza.\n" +
                "<b>Śmierć:</b> Ostatnia Podróż – biegnij do światła swojego boga przez Wymiar Umarłych, unikając cieni Kainera.\n" +
                "<b>Alchemia:</b> przy stole alchemicznym lub z Zestawem alchemika. Receptury z wiki – znane albo odkrywane eksperymentami.";
            GUI.Label(new Rect(r.x + 24, r.y + 52, r.width - 48, r.height - 110), t, new GUIStyle(UIStyle.wrap) { fontSize = 14 });
            if (GUI.Button(new Rect(r.xMax - 160, r.yMax - 52, 140, 36), "Do dzieła!", UIStyle.button)) panel = Panel.None;
        }
    }

    public static class GUIStyleExt
    {
        public static GUIStyle Clone(this GUIStyle s, TextAnchor a) => new GUIStyle(s) { alignment = a };
    }

    public static class DBExt
    {
        public static string LocationName(this GameDB db, string id) => db.Location(id)?.name ?? id;
    }
}
