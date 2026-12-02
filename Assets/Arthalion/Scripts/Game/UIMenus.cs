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
            bool menuEnabled = panel != Panel.SaveLoad;
            GUI.enabled = menuEnabled;
            if (GUI.Button(new Rect(x, y, w, 44), "Nowa gra", UIStyle.button)) { cc = new Game.NewGameOptions { name = "", race = "human", profession = "mercenary", homeland = "ligort", gender = "m" }; screen = Screen2.Create; }
            y += 52;
            var latest = LatestSave();
            GUI.enabled = menuEnabled && latest != null;
            if (GUI.Button(new Rect(x, y, w, 44), "Kontynuuj", UIStyle.button)) LoadGame(latest.id);
            GUI.enabled = menuEnabled;
            if (latest != null && latest.kind != "auto") GUI.Label(new Rect(x, y + 44, w, 18), UIStyle.Col(latest.title + " · " + latest.When, UIStyle.dim), new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Wczytaj grę", UIStyle.button)) { panel = Panel.SaveLoad; saveMode = false; }
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Opcje", UIStyle.button)) panel = Panel.Options;
            y += 52;
            if (GUI.Button(new Rect(x, y, w, 44), "Wyjście", UIStyle.button)) Application.Quit();
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(loadError)) GUI.Label(new Rect(20, VH - 60, VW - 40, 40), UIStyle.Col(loadError, UIStyle.bad), UIStyle.wrap);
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
            // zmiana płci przywraca fryzurę i zarost domyślne dla nowej płci
            if (GUI.Button(new Rect(x0, y0, colW / 2 - 4, 28), "Mężczyzna", cc.gender == "m" ? UIStyle.buttonSel : UIStyle.buttonSmall) && cc.gender != "m") { cc.gender = "m"; cc.hairStyle = null; cc.beard = null; }
            if (GUI.Button(new Rect(x0 + colW / 2 + 4, y0, colW / 2 - 4, 28), "Kobieta", cc.gender == "f" ? UIStyle.buttonSel : UIStyle.buttonSmall) && cc.gender != "f") { cc.gender = "f"; cc.hairStyle = null; cc.beard = null; }
            y0 += 40;
            GUI.Label(new Rect(x0, y0, colW, 24), "Rasa", UIStyle.labelBold); y0 += 26;
            foreach (var race in db.races.Values)
            {
                if (!race.playable) continue;
                if (GUI.Button(new Rect(x0, y0, colW, 28), race.name, cc.race == race.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { if (cc.race != race.id) { cc.skin = 0; cc.hair = 0; cc.beard = null; } cc.race = race.id; }
                y0 += 31;
            }
            y0 += 8;
            GUI.Label(new Rect(x0, y0, colW, 24), "Ojczyzna (miejsce startu)", UIStyle.labelBold); y0 += 26;
            foreach (var h in db.homelands.Values)
            {
                if (GUI.Button(new Rect(x0, y0, colW, 28), h.name + " – " + db.LocationName(h.startLocation), cc.homeland == h.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.homeland = h.id; }
                y0 += 31;
            }
            // kolumna 2: profesja, bóg
            float x1 = x0 + colW + 20; float y1 = r.y + 52;
            GUI.Label(new Rect(x1, y1, colW, 24), "Profesja", UIStyle.labelBold); y1 += 26;
            foreach (var p in db.professions.Values)
            {
                if (p.id == "general") continue;
                if (GUI.Button(new Rect(x1, y1, colW, 28), p.name, cc.profession == p.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.profession = p.id; if (p.needsGod && string.IsNullOrEmpty(cc.god)) cc.god = "pansus"; }
                y1 += 31;
            }
            var prof = db.professions[cc.profession];
            y1 += 8;
            GUI.Label(new Rect(x1, y1, colW, 24), prof.needsGod ? "Bóg (Znamię kapłańskie)" : "Patron (opcjonalnie)", UIStyle.labelBold); y1 += 26;
            if (!prof.needsGod)
            {
                if (GUI.Button(new Rect(x1, y1, colW, 26), "Brak patrona", string.IsNullOrEmpty(cc.god) ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.god = ""; }
                y1 += 29;
            }
            foreach (var g in db.gods.Values)
            {
                if (g.forbidden) continue;
                if (GUI.Button(new Rect(x1, y1, colW, 26), g.name + " (" + GameDB.ElementName(g.element).ToLower() + ")", cc.god == g.id ? UIStyle.buttonSel : UIStyle.buttonSmall)) { cc.god = g.id; }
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
            // wygląd: kolory rasy, fryzura, zarost (mężczyźni), oczy, ubiór
            if (GUI.Button(new Rect(pv.x, pv.y + pv.height + 6, pv.width, 26), "Losowo", UIStyle.buttonSmall)) RandomLook(race0);
            float lx = x2 + 110, ly = y2;
            int nSkin = Mathf.Max(1, race0.skinColors.Count), nHair = Mathf.Max(1, race0.hairColors.Count);
            LookRow(lx, ly, "Skóra", (cc.skin % nSkin + 1) + "/" + nSkin, d => cc.skin = (cc.skin + d + nSkin) % nSkin, nSkin > 1, race0.skinColors.Count > 0 ? race0.skinColors[cc.skin % nSkin] : null); ly += 28;
            LookRow(lx, ly, "Włosy", (cc.hair % nHair + 1) + "/" + nHair, d => cc.hair = (cc.hair + d + nHair) % nHair, nHair > 1, race0.hairColors.Count > 0 ? race0.hairColors[cc.hair % nHair] : null); ly += 28;
            string hs = Looks.Valid(cc.hairStyle, Looks.HairStyles, Looks.DefaultHair(cc.race, cc.gender));
            LookRow(lx, ly, "Fryzura", Looks.Name(hs, Looks.HairStyles, Looks.HairNames), d => cc.hairStyle = Step(Looks.HairStyles, hs, d)); ly += 28;
            string bd = cc.gender == "f" ? "none" : Looks.Valid(cc.beard, Looks.Beards, Looks.DefaultBeard(cc.race, cc.gender));
            LookRow(lx, ly, "Zarost", cc.gender == "f" ? "—" : Looks.Name(bd, Looks.Beards, Looks.BeardNames), d => cc.beard = Step(Looks.Beards, bd, d), cc.gender != "f"); ly += 28;
            string ey = Looks.Valid(cc.eyes, Looks.Eyes, "brown");
            LookRow(lx, ly, "Oczy", Looks.Name(ey, Looks.Eyes, Looks.EyeNames), d => cc.eyes = Step(Looks.Eyes, ey, d), true, Looks.EyeColors[System.Array.IndexOf(Looks.Eyes, ey)]); ly += 28;
            string of = Looks.Valid(cc.outfit, Looks.Outfits, "prof");
            LookRow(lx, ly, "Ubiór", Looks.Name(of, Looks.Outfits, Looks.OutfitNames), d => cc.outfit = Step(Looks.Outfits, of, d));
            if (new Rect(lx, ly, 254, 26).Contains(Event.current.mousePosition)) tooltipText = "<b>Ubiór: " + Looks.Name(of, Looks.Outfits, Looks.OutfitNames) + "</b>\n" + Looks.OutfitTips[System.Array.IndexOf(Looks.Outfits, of)] + "\nTylko wygląd – nie zmienia ochrony ani statystyk.";
            ly += 28;
            y2 += 172;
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
        GUIStyle attrDescStyle, lookValueStyle;

        /// <summary>Wiersz wyglądu w kreatorze: nazwa, „<”, wartość (z próbką koloru), „>”.</summary>
        void LookRow(float x, float y, string label, string value, System.Action<int> step, bool enabled = true, string swatch = null)
        {
            if (lookValueStyle == null) lookValueStyle = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(x, y + 1, 70, 24), label, UIStyle.label);
            GUI.enabled = enabled;
            if (GUI.Button(new Rect(x + 72, y, 26, 26), "<", UIStyle.buttonSmall)) step(-1);
            var vr = new Rect(x + 100, y + 1, 126, 24);
            if (swatch != null)
            {
                GUI.color = SpriteLib.Hex(swatch); GUI.DrawTexture(new Rect(vr.x + 4, vr.y + 5, 14, 14), SpriteLib.White); GUI.color = Color.white;
                vr = new Rect(vr.x + 20, vr.y, vr.width - 20, vr.height);
            }
            GUI.Label(vr, value, lookValueStyle);
            if (GUI.Button(new Rect(x + 228, y, 26, 26), ">", UIStyle.buttonSmall)) step(1);
            GUI.enabled = true;
        }

        static string Step(string[] list, string cur, int d)
        {
            int i = System.Array.IndexOf(list, cur);
            return list[((i < 0 ? 0 : i) + d + list.Length) % list.Length];
        }

        void RandomLook(RaceDef race)
        {
            cc.skin = UnityEngine.Random.Range(0, Mathf.Max(1, race.skinColors.Count));
            cc.hair = UnityEngine.Random.Range(0, Mathf.Max(1, race.hairColors.Count));
            var lk = Looks.ForNpc(null, "los" + UnityEngine.Random.Range(0, 1000000), cc.race, "villager", cc.gender, race);
            cc.hairStyle = lk.hairStyle; cc.beard = cc.gender == "f" ? null : lk.beard; cc.eyes = lk.eyes;
            cc.mark = null;
            cc.outfit = Looks.Outfits[UnityEngine.Random.Range(0, Looks.Outfits.Length)];
        }

        Sprite PreviewSprite()
        {
            var lsp = LookSprites.Get(Looks.ForCharacter(cc.race, cc.profession, cc.gender, cc.skin, cc.hair, cc.hairStyle, cc.beard, cc.eyes, null, cc.outfit), db);
            if (lsp != null) return lsp;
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
            foreach (var t in race.traits)
                if (db.traits.TryGetValue(t, out var td))
                    sb.Append("• ").Append(UIStyle.Col(td.name, UIStyle.good)).Append(": ").Append(td.desc)
                      .Append(td.mods.Count > 0 ? " " + UIStyle.Col("(" + ModsText(td.mods) + ")", UIStyle.gold) : "").Append("\n");
            sb.Append("\n").Append(UIStyle.Col(prof.name, UIStyle.gold)).Append("\n").Append(prof.desc).Append("\n");
            if (prof.attrs.Count > 0) { var ps = new List<string>(); foreach (var kv in prof.attrs) ps.Add(GameDB.AttrName(kv.Key) + " " + (kv.Value > 0 ? "+" : "") + kv.Value); sb.Append("Atrybuty: ").Append(string.Join(", ", ps)).Append("\n"); }
            if (prof.skills.Count > 0) { var ps = new List<string>(); foreach (var kv in prof.skills) ps.Add(GameDB.SkillName(kv.Key) + " " + (int)kv.Value); sb.Append("Umiejętności na start: ").Append(string.Join(", ", ps)).Append("\n"); }
            if (prof.startAbilities.Count > 0) { sb.Append("Zdolności startowe:\n"); foreach (var a in prof.startAbilities) { var ad = db.Ability(a); if (ad != null) sb.Append("• ").Append(UIStyle.Col(ad.name, UIStyle.good)).Append(": ").Append(ad.desc).Append(ad.kind == "passive" && ad.passive.Count > 0 ? " " + UIStyle.Col("(" + ModsText(ad.passive) + ")", UIStyle.gold) : "").Append("\n"); } }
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

        void DrawOptions()
        {
            var r = Center(600, 560);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 14, 400, 30), "Opcje", UIStyle.header);
            float y = r.y + 60;
            GUI.Label(new Rect(r.x + 20, y, 300, 22), "Dźwięk", new GUIStyle(UIStyle.labelBold) { normal = { textColor = UIStyle.gold } }); y += 28;
            if (audioManager != null)
            {
                float Vol(string label, float v, ref float yy, string tip)
                {
                    var lr = new Rect(r.x + 20, yy, 220, 26);
                    GUI.Label(lr, label + ": " + Mathf.RoundToInt(v * 100) + "%", UIStyle.label);
                    if (lr.Contains(Event.current.mousePosition)) tooltipText = tip;
                    float nv = GUI.HorizontalSlider(new Rect(r.x + 250, yy + 8, 300, 20), v, 0f, 1f);
                    yy += 36;
                    return nv;
                }
                float m0 = audioManager.master, m1 = audioManager.music, m2 = audioManager.effects, m3 = audioManager.ambience;
                audioManager.master = Vol("Głośność ogólna", audioManager.master, ref y, "Mnoży wszystkie pozostałe głośności.");
                audioManager.music = Vol("Muzyka", audioManager.music, ref y, "Muzyka zmienia się z miejscem i sytuacją: osady, dzicz, podziemia, walka, podróż.");
                audioManager.effects = Vol("Efekty", audioManager.effects, ref y, "Ciosy, zaklęcia, drzwi, monety, sygnały interfejsu.");
                audioManager.ambience = Vol("Otoczenie", audioManager.ambience, ref y, "Tła: ptaki za dnia, świerszcze nocą, wiatr w górach, kapanie wody w lochach, gwar osady, morze.");
                if (Mathf.Abs(m2 - audioManager.effects) > 0.001f) audioManager.Play("hit", 0.8f, 0.05f, 0.25f);   // próbka głośności efektów
                if (m0 != audioManager.master || m1 != audioManager.music || m2 != audioManager.effects || m3 != audioManager.ambience) audioDirty = true;
            }
            y += 8;
            GUI.Label(new Rect(r.x + 20, y, 300, 22), "Obraz", new GUIStyle(UIStyle.labelBold) { normal = { textColor = UIStyle.gold } }); y += 28;
            GUI.Label(new Rect(r.x + 20, y, 220, 26), "Skala interfejsu: " + uiScale.ToString("0.0"), UIStyle.label);
            uiScale = GUI.HorizontalSlider(new Rect(r.x + 250, y + 8, 300, 20), uiScale, 0.6f, 1.6f);
            y += 36;
            GUI.Label(new Rect(r.x + 20, y, 220, 26), "Przybliżenie mapy: " + zoom.ToString("0"), UIStyle.label);
            zoom = Mathf.Round(GUI.HorizontalSlider(new Rect(r.x + 250, y + 8, 300, 20), zoom, 1f, 4f));
            y += 36;
            bool fs = UnityEngine.Screen.fullScreen;
            bool nfs = GUI.Toggle(new Rect(r.x + 20, y, 300, 26), fs, " Pełny ekran", UIStyle.toggle);
            if (nfs != fs)
            {
                PlayerPrefs.SetInt("arth_fullscreen", nfs ? 1 : 0);
                if (nfs) UnityEngine.Screen.SetResolution(UnityEngine.Screen.currentResolution.width, UnityEngine.Screen.currentResolution.height, UnityEngine.FullScreenMode.FullScreenWindow);
                else UnityEngine.Screen.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
            }
            y += 40;
            GUI.Label(new Rect(r.x + 20, y, r.width - 40, 60), UIStyle.Col("Zapisy gry: " + SaveDir, UIStyle.dim), UIStyle.wrapSmall);
            if (GUI.Button(new Rect(r.xMax - 140, r.yMax - 52, 120, 36), "Zamknij", UIStyle.button))
            {
                PlayerPrefs.SetFloat("arth_ui", uiScale); PlayerPrefs.SetFloat("arth_zoom", zoom);
                audioManager?.Save();
                PlayerPrefs.Save();
                audioDirty = false;
                panel = screen == Screen2.Game ? Panel.Pause : Panel.None;
            }
            if (audioDirty && Event.current.type == EventType.MouseUp) { audioManager?.Save(); audioDirty = false; }
        }
        bool audioDirty;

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
                (g != null ? "światło " + db.GodGen(g.id) + " będzie cię prowadzić (im silniejsza wiara, tym bliżej). " : "nie masz boga, który by cię prowadził – światło będzie dalekie i słabe. ") +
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

        int helpTab;
        Vector2 helpScroll;
        static GUIStyle keyCap;

        /// <summary>Klawisz narysowany jak klawisz klawiatury.</summary>
        float KeyCap(float x, float y, string k)
        {
            if (keyCap == null) keyCap = new GUIStyle(UIStyle.labelBold) { alignment = TextAnchor.MiddleCenter, fontSize = 12, normal = { textColor = new Color(0.98f, 0.94f, 0.85f) } };
            float w = Mathf.Max(26, keyCap.CalcSize(new GUIContent(k)).x + 12);
            var r = new Rect(x, y, w, 24);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 1, r.y + 2, r.width, r.height), SpriteLib.White);
            GUI.color = new Color(0.36f, 0.3f, 0.22f); GUI.DrawTexture(r, SpriteLib.White);
            GUI.color = new Color(0.5f, 0.42f, 0.3f); GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 6), SpriteLib.White);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y - 1, r.width, r.height - 2), k, keyCap);
            return w;
        }

        /// <summary>Wiersz: klawisze (oddzielone „/”) + opis.</summary>
        void KeyRow(float x, ref float y, float w, string keys, string desc)
        {
            float cx = x;
            var parts = keys.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) { GUI.Label(new Rect(cx + 1, y + 2, 14, 20), UIStyle.Col("/", UIStyle.dim), UIStyle.labelSmall); cx += 13; }
                cx += KeyCap(cx, y, parts[i].Trim()) + 3;
            }
            float dx = Mathf.Max(x + 150, cx + 8);
            GUI.Label(new Rect(dx, y + 2, x + w - dx, 22), desc, UIStyle.labelSmall);
            y += 29;
        }

        void HelpSection(float x, ref float y, float w, string title)
        {
            y += 4;
            GUI.Label(new Rect(x, y, w, 22), title, new GUIStyle(UIStyle.labelBold) { normal = { textColor = UIStyle.gold } });
            GUI.color = new Color(0.95f, 0.82f, 0.45f, 0.35f); GUI.DrawTexture(new Rect(x, y + 22, w, 1), SpriteLib.White); GUI.color = Color.white;
            y += 28;
        }

        void DrawHelp()
        {
            var r = Center(Mathf.Min(1000, VW - 20), Mathf.Min(700, VH - 20));
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, 300, 30), "Pomoc", UIStyle.header);
            string[] tabs = { "Sterowanie", "Mysz", "Zasady gry", "Stany" };
            for (int i = 0; i < tabs.Length; i++) if (GUI.Button(new Rect(r.x + 140 + i * 140, r.y + 14, 134, 28), tabs[i], helpTab == i ? UIStyle.buttonSel : UIStyle.buttonSmall)) helpTab = i;
            if (GUI.Button(new Rect(r.xMax - 40, r.y + 10, 30, 28), "×", UIStyle.buttonSmall)) { panel = Panel.None; return; }
            var cr = new Rect(r.x + 16, r.y + 54, r.width - 32, r.height - 110);
            GUI.Box(cr, "", UIStyle.panelDark);
            float colW = (cr.width - 48) / 2;
            float x1 = cr.x + 16, x2 = cr.x + 32 + colW, y1 = cr.y + 8, y2 = cr.y + 8;
            if (helpTab == HelpTabStatuses) DrawStatusCodex(cr);
            else if (helpTab == 0)
            {
                HelpSection(x1, ref y1, colW, "Ruch i walka");
                KeyRow(x1, ref y1, colW, "W|A|S|D", "ruch (także strzałki i klaw. numeryczna)");
                KeyRow(x1, ref y1, colW, "Q|Z|Home|End", "ruch po skosie (też PgUp, PgDn, 7·9·1·3)");
                KeyRow(x1, ref y1, colW, "Shift + kierunek", "atak w tę stronę (także na mieszkańca!)");
                KeyRow(x1, ref y1, colW, "F", "strzał – potem wskaż cel");
                KeyRow(x1, ref y1, colW, "Tab", "najbliższy wróg (strzał lub cel)");
                KeyRow(x1, ref y1, colW, "T", "zamiana broni: zestaw I ⇄ II (pół tury)");
                KeyRow(x1, ref y1, colW, "Y", "przełącz pasek szybkiego dostępu I ⇄ II");
                KeyRow(x1, ref y1, colW, "1|2|…|0", "użyj slotu aktywnego paska");
                KeyRow(x1, ref y1, colW, "Spacja|.", "czekaj turę");
                KeyRow(x1, ref y1, colW, "X", "skradanie – włącz/wyłącz");
                HelpSection(x1, ref y1, colW, "Działania");
                KeyRow(x1, ref y1, colW, "E|Enter", "rozmawiaj, otwórz, zbierz, schody…");
                KeyRow(x1, ref y1, colW, "G", "podnieś przedmioty");
                KeyRow(x1, ref y1, colW, "Alt (trzymaj)", "pokaż nazwy; klik w nazwę – podejdź, podnieś / użyj");
                KeyRow(x1, ref y1, colW, "R", "odpoczynek i sen");
                KeyRow(x1, ref y1, colW, "V", "towarzysz: zostań / chodź za mną");
                KeyRow(x1, ref y1, colW, "Ctrl + klik", "towarzysz: idź na wskazane pole");
                HelpSection(x2, ref y2, colW, "Okna");
                KeyRow(x2, ref y2, colW, "I", "ekwipunek");
                KeyRow(x2, ref y2, colW, "C", "postać i statystyki");
                KeyRow(x2, ref y2, colW, "K", "zdolności, zaklęcia i talenty");
                KeyRow(x2, ref y2, colW, "J", "dziennik: zadania i kontrakty");
                KeyRow(x2, ref y2, colW, "B", "bestiariusz – pokonane istoty");
                KeyRow(x2, ref y2, colW, "M", "mapa lokacji i świata (M – zamknij)");
                KeyRow(x2, ref y2, colW, "L", "rozwiń / zwiń wiadomości");
                KeyRow(x2, ref y2, colW, "H|F1", "ta pomoc");
                KeyRow(x2, ref y2, colW, "Esc", "zamknij okno / menu gry");
                HelpSection(x2, ref y2, colW, "Gra");
                KeyRow(x2, ref y2, colW, "F5", "szybki zapis");
                KeyRow(x2, ref y2, colW, "F9", "szybkie wczytanie");
                KeyRow(x2, ref y2, colW, "+|−", "przybliżenie (też kółko myszy)");
            }
            else if (helpTab == 1)
            {
                HelpSection(x1, ref y1, colW, "Lewy przycisk (LPM)");
                KeyRow(x1, ref y1, colW, "LPM na polu", "idź tam (marsz staje, gdy widać wroga)");
                KeyRow(x1, ref y1, colW, "LPM na wrogu", "atak / strzał, gdy masz łuk");
                KeyRow(x1, ref y1, colW, "LPM na mieszkańcu", "rozmowa – z odległości 2 pól, np. przez ladę");
                KeyRow(x1, ref y1, colW, "LPM na obiekcie", "podejdź i użyj: drzwi, skrzynie, zioła, ołtarze");
                KeyRow(x1, ref y1, colW, "Shift + LPM", "atak na kogokolwiek");
                KeyRow(x1, ref y1, colW, "Dwuklik", "w ekwipunku: użyj / załóż / zdejmij");
                KeyRow(x1, ref y1, colW, "I / II nad paskiem", "wybierz pasek szybkiego dostępu");
                KeyRow(x1, ref y1, colW, "LPM na dacie", "kalendarz: pory roku, pełnie, święta");
                HelpSection(x2, ref y2, colW, "Prawy przycisk (PPM)");
                KeyRow(x2, ref y2, colW, "PPM na postaci", "menu: rozmawiaj, handluj, obejrzyj, atakuj, zdolności");
                KeyRow(x2, ref y2, colW, "PPM na obiekcie", "menu: działania i „Obejrzyj”");
                KeyRow(x2, ref y2, colW, "PPM na terenie", "idź tutaj, obejrzyj teren");
                KeyRow(x2, ref y2, colW, "PPM na pasku", "przypisz zdolność lub przedmiot, wyczyść");
                KeyRow(x2, ref y2, colW, "PPM w ekwipunku", "użyj, na pasek, upuść");
                KeyRow(x2, ref y2, colW, "PPM", "anuluj celowanie / zamknij mapę");
                GUI.Label(new Rect(x1, Mathf.Max(y1, y2) + 10, cr.width - 32, 84), UIStyle.Col("Najedź myszą na wartość w panelu postaci, przedmiot, zdolność, budynek lub wroga, by zobaczyć dymek z wyjaśnieniem. Nad bronią i pancerzem pojawia się też dymek z tym, co masz założone – do porównania. Kliknięcie stanu (ikonka pod paskami w lewym górnym rogu, panel postaci, szczegóły przedmiotu) otwiera jego opis w zakładce „Stany”.", UIStyle.dim), UIStyle.wrapSmall);
            }
            else
            {
                string t =
                "<b>Statystyki.</b> Celność, unik i blok są w procentach – szansa trafienia = celność atakującego − unik celu. Broń zadaje obrażenia cięte, kłute albo obuchowe; 1 punkt pancerza zatrzymuje 1 obrażenie, mnożone przez skuteczność materiału (kolczuga – cięcia, płyty – cięcia i pchnięcia, przeszywanica – obuch).\n\n" +
                $"<b>Zaklęcia i Piętno.</b> Zaklęcia kosztują energię i zostawiają Piętno żywiołu – przy 40 i 70 pojawiają się skutki uboczne, przy {Game.StrainOverflowThreshold} otrzymujesz trwałą bliznę danego żywiołu. Jeśli już ją masz, każdy czar, który dobija Piętno żywiołu do {Game.StrainOverflowThreshold}, kosztuje dodatkowo {Game.StrainOverflowDamage} PZ. Kapłan znosi Piętno najlepiej, guślarz zbiera go o 25% więcej, inni ze Znamieniem o 50%; Wola, Kondycja i talenty zmniejszają je najwyżej o połowę. Guślarz przy sumie Piętna 120+ wpada w Rozchwianie: zaklęcia +25% energii i Piętna. Piętno słabnie z czasem, snem i modlitwą.\n\n" +
                "<b>Modlitwy i wiara.</b> Modlitwy kapłana (Modlitwa o zdrowie, Egzorcyzm, Uświęcenie, Boskie światło) zależą przede wszystkim od wiary: przy wierze 50 bez zmian, przy 100 o 25% silniejsze, przy 0 o 25% słabsze; Siła Woli dodaje niewiele (2% za punkt powyżej 5), a Magia i kostury nie mają wpływu. Nie zostawiają Piętna. Święte obrażenia w pełni ranią nieumarłych i sługi Kainera, żywych – w połowie; woda święcona żywym w ogóle nie szkodzi. Wiarę daje modlitwa przy ołtarzu twojego boga raz na dobę (ofiara dodaje do +5); powyżej 50 słabnie, gdy nie modlisz się dłużej niż 5 dni, a grzechy (zabicie mieszkańca, magia śmierci) ją obniżają.\n\n" +
                "<b>Ołtarze Kainera.</b> Można je zniszczyć (wiara +5) albo ulec pokusie – każdy przyjmuje jeden dar. Modlitwa (wiara −10) daje na dobę Chłód grobu: strach nie działa, nieumarli widzą cię z bliska. Ofiara krwi (30% zdrowia, wiara −20) daje Łaskę Kainera: kradzież życia, mocniejsze ciosy przeciw żywym, jedno odroczenie śmierci, kultyści cię nie atakują. Piętno (wiara −30, na zawsze) daje trwały dar. Każdy rytuał zostawia Woń grobu – kapłan, strażnik czy inkwizytor, który ją wyczuje, podnosi herezję, a kapłani odmawiają usług (zmywa ją woda święcona) – i Dług wobec Kainera: w Ostatniej Podróży jego cienie są szybsze. Dług zmniejsza rozbicie ołtarza, który przyjął twój dar, i pokuta przy ołtarzu twojego boga w świątyni. Kapłan, którego wiara spadnie do zera, traci Znamię – odzyska je pokutą.\n\n" +
                "<b>Herezja.</b> Czarowanie w osadzie bez Znamienia kapłańskiego przy świadkach budzi podejrzenia. Kapłan może legalnie władać tylko żywiołem swojego boga, guślarz – wieloma, ale zawsze nielegalnie.\n\n" +
                "<b>Sytość i Wypoczęcie.</b> Jedz (I → Zjedz) i śpij (R). Poniżej 25 Sytości głód osłabia celność i regenerację. Poniżej 25 Wypoczęcia zmęczenie spowalnia akcje i regenerację energii. Przy 0 pojawia się wygłodzenie lub wyczerpanie. Najedz się przed długim snem. Nie odpoczniesz, gdy widzisz wroga albo gdy wróg może do ciebie dojść (ten, który cię szuka – w 16 krokach, nieświadomy – w 6); liczy się droga, nie odległość przez ściany. Pułapki nie przeszkadzają.\n\n" +
                "<b>Podróże.</b> Na mapie świata wybierz cel, sposób poruszania się po lądzie i wariant trasy. Planer może uwzględnić płatne przewozy wozem, łodzią i statkiem. Posiłki są w cenie rejsu statkiem. Na pozostałe odcinki zabierz prowiant. W drodze zdarzają się spotkania.\n\n" +
                "<b>Rzemiosło.</b> Przycisk „Rzemiosło” (prawy dolny róg): gotowanie przy ogniu, kowalstwo przy kowadle, alchemia przy stole alchemicznym lub z Zestawem alchemika. Praca zajmuje czas: napar 15 min, mikstura 40–90 min, pieczeń 20 min, broń 1,5–4 h, pancerz 4–8 h. Wróg w pobliżu przerywa ją, ale składniki zostają.\n\n" +
                "<b>Trucizna i krwawienie.</b> Zatrucie długo sączy się w żyłach (1 obrażenie na turę za stopień, zwykle kilkanaście tur) – Odtrutka je usuwa, Napar z Szarzycy osłabia. Krwawienie rani mocniej, ale krócej – bandaż albo maść je tamuje. Kolejne dawki się sumują.\n\n" +
                "<b>Zużycie i naprawa.</b> Broń tępi się przy trafieniach, a pancerz i tarcza przy otrzymanych ciosach. Uszkodzony sprzęt (≤25%) działa słabiej, zniszczony (0%) prawie wcale. Naprawisz go przy kowadle (sztaba, drewno, skóra lub płótno – zależnie od materiału; granica zależy od Kowalstwa), zestawem naprawczym w drodze albo u kowala za opłatą (przycisk „Usługi kowala” w kuźni).\n\n" +
                "<b>Ulepszenia i runy.</b> W kuźni (Rzemiosło → Kowalstwo) ulepszysz broń i pancerz do +3 i wyryjesz runy: ogień, lód, grom, kradzież życia, ochronę, odporności, trwałość. Runy znajdziesz w ruinach, kupisz u mistrzów albo wykujesz z kamienia runicznego.\n\n" +
                "<b>Strzelanie.</b> Łuk, kusza i broń prochowa zużywają przy każdym strzale amunicję (strzały, bełty, kule). Gdy wróg stoi tuż obok, trudno porządnie wymierzyć: łuk −25% celności, kusza i arkebuz −15%, pistolet −5% – także gdy strzelasz do kogoś dalej. Bez amunicji łuk czy kusza to tylko kij (cios kolbą, 1–3 obrażeń). Dlatego warto mieć drugi zestaw broni do walki wręcz – klawisz T zamienia zestawy.\n\n" +
                "<b>Kradzież.</b> Skradając się (X), stań obok mieszkańca i wybierz PPM → „Okradnij”. W domach, sklepach, karczmach i zamkach stoją cudze szafy, komody, kufry i skrzynie kupieckie – zwykle zamknięte na zamek, który otworzysz wytrychem. Kto cię zobaczy przy cudzym zamku albo rzeczach, wzywa straż: grzywna, areszt, wykręcenie się albo walka. Skradanie, noc i brak świadków pomagają; opróżnione schowki mieszkańcy po kilkunastu dniach znów zapełniają. W areszcie odsiedzisz wyrok (R) albo uciekniesz – wtedy czeka cię list gończy, a rzeczy trzeba wykraść z depozytu.\n\n" +
                "<b>Pułapki.</b> Pomagają je dostrzec Percepcja, umiejętność Skradanie i poruszanie się w ukryciu. Gra ostrzega przed krokiem na wykrytą pułapkę, a marsz po kliknięciu szuka obejścia. Wejście na uzbrojone pole zawsze uruchamia pułapkę. Rozbrajasz z PPM albo klikając pułapkę. Liczy się Zręczność. Po nieudanej próbie pułapka uruchamia się z szansą 50%. Udane rozbrojenie daje PD i ćwiczy Skradanie.\n\n" +
                "<b>Jarmarki.</b> Każde miasto i każda wieś z targiem ma jarmark co dwa miesiące, zawsze przez 10 dni – w królestwie jarmarki idą po kolei szlakiem z zachodu na wschód, a w Święto Plonów (Darzyn, 15–21) jest wielki jarmark wszędzie naraz. Termin najbliższego widać w panelu miejsca na mapie świata (M), a mieszkańcy chętnie powiedzą, gdzie jarmark trwa. Na jarmarku: zawody (raz na jarmark), kupiec jarmarczny z rzadkim towarem i goście, którzy przyjeżdżają tylko na jarmark – czasem z zadaniem.\n\n" +
                "<b>Amfiteatr.</b> W zachodniej części Kaldornu, przy Gościńcu Ligortu, stoi Amfiteatr. Mistrz Igrzysk zapisuje na dziesięć walk – po kolei, od bójki z rębajłą po Mistrza Areny. Wygrana oddaje podwójne wpisowe, a za pierwsze zwycięstwo w każdej walce Mistrz dokłada PD. Ludzie poddają się, gdy opadną z sił, bestie walczą do końca, a ty przegrywasz, gdy zostanie ci 1 PZ. Każdy przeciwnik walczy przynajmniej na swoim poziomie bazowym. Wraz z poziomem twojej postaci mogą rosnąć poziom walki, wpisowe i wygrana. Po porażce Mistrz Igrzysk podpowie, jak pokonać rywala. Przeciwnicy z areny nie zostawiają łupów, PD ani wpisów w bestiariuszu, a czary bez Znamienia na oczach trybun to herezja. W czasie Festiwalu Łowieckiego (1–7 Wichrznia) odbywają się też turniej rycerski, zawody łucznicze i Próba Żywiołów. Łucznicy strzelają ze wspólnej linii, a magowie rzucają czary z osobnych stanowisk. Oba konkursy trwają po 36 rund.\n\n" +
                "<b>Własny dom.</b> W kilku osadach (Kaldorn, Walendorn, Przylesie, Durvan, Walenhall, Lipowy Gaj, Elonhall, Kazalfell, Cienista Skała, Kentrahs, Xulvan, Granndil) jeden dom stoi na sprzedaż – tabliczka przy drzwiach, podpis na mapie (M). Kupisz go przy dość wysokiej reputacji w królestwie; najtaniej na wsi, najdrożej w stolicy, a reputacja obniża cenę. Łóżko jest w cenie (noc za darmo, pełne siły), resztę zamawiasz przy tabliczce: skrzynię (rzeczy nie obciążają postaci), kominek (gotowanie i światło), stół alchemiczny i kowadło.\n\n" +
                "<b>Towarzysze.</b> Psa (zdziczałego), wilka, niedźwiedzia, peszaka, liściopióra i błyskolota da się oswoić: PPM na zwierzęciu → „Oswój” i wybór przysmaku z plecaka (każde zwierzę ma swoje, ★ – ulubiony; przy każdym widać szansę). Przysmak rzucasz z najwyżej 3 pól. Szansa zależy przede wszystkim od Ogłady i przysmaku, rośnie, gdy zwierzę cię nie zauważyło (skradanie), a talent tropiciela Przyjaciel zwierząt dodaje 10 punktów procentowych. Każde zwierzę daje jedną próbę; zaatakowanego nie oswoisz, a agresywnego – gdy w pobliżu są inne agresywne zwierzęta. Masz jednego towarzysza naraz. Towarzysz idzie za tobą (także przez schody i w podróży), a polecenia wydajesz PPM na nim albo klikając jego portret pod panelem postaci: tryb walki (ofensywny – pomaga w walce, defensywny – trzyma się z dala od wrogów), zostań / chodź za mną (V), idź tam (Alt + klik). Zostawionego w innym miejscu przywołasz gwizdem. Więź (0–100) rośnie o 2 za przysmak raz dziennie (ulubiony +3): od 30 towarzysz jest zaufany, od 70 wierny – i daje więcej (pies wyczuwa pułapki, wilk wyje, niedźwiedź ryczy, peszak zwiększa unik i krytyki, liściopiór – wzrok i skradanie, błyskolot świeci). Gdy padnie w walce, traci 15 więzi i czeka ranny w twoim domu (ostatnio kupionym albo wybranym w jego menu) albo w świątyni – opatrz go bandażem i nakarm przysmakiem. Gdy więź spadnie do 0, odchodzi na zawsze. Imię towarzysza i konia zmienisz w ekwipunku (I).\n\n" +
                "<b>Fiolki i studnie.</b> Mikstury, woda i alkohol są w fiolkach – po wypiciu zostaje pusta fiolka, a warzenie napoju wymaga pustej fiolki. Ze studni napijesz się raz na 2 godziny, a wodę do pustych fiolek nabierzesz (PPM → „Nabierz wody”) z tej samej studni raz na godzinę. Napijesz się i nabierzesz wody także z fontanny, rzeki czy jeziora (PPM na wodzie) – morska woda jest słona, a bagienna cuchnie. Alkohol rozgrzewa i dodaje odwagi, ale mąci celność; pity po pijanemu może zamroczyć.\n\n" +
                "<b>Światło.</b> Pochodnie, świece i latarnie palą się tylko po zmroku i w podziemiach. Pochodnia starcza na ok. 2 h (potem zapalasz następną z plecaka), świeca na 4 h, latarnia na 8 h na jednym flakonie oleju.\n\n" +
                "<b>Pory roku.</b> Rok ma 5 pór bogów; w porze danego boga jego żywioł jest silniejszy. Roztopy spowalniają drogi, zimą przełęcze bywają zamknięte, jesienią na morzu szaleją sztormy. Przy pełni wychodzą topielice.\n\n" +
                "<b>Śmierć.</b> Ostatnia Podróż – biegnij do światła swojego boga przez Wymiar Umarłych, unikając cieni Kainera.";
                float h = UIStyle.wrap.CalcHeight(new GUIContent(t), cr.width - 50);
                helpScroll = GUI.BeginScrollView(new Rect(cr.x + 10, cr.y + 10, cr.width - 20, cr.height - 20), helpScroll, new Rect(0, 0, cr.width - 46, h + 10));
                GUI.Label(new Rect(0, 0, cr.width - 46, h + 10), t, new GUIStyle(UIStyle.wrap) { fontSize = 14 });
                GUI.EndScrollView();
            }
            if (GUI.Button(new Rect(r.xMax - 180, r.yMax - 48, 160, 36), "Do dzieła!", UIStyle.button)) panel = Panel.None;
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
