// Audyt napisów interfejsu (IMGUI) poza Unity: rysuje panele gry na funkcjonalnym stubie UnityEngine,
// zapisuje każde wywołanie GUI.Label/Button/Toggle i sprawdza, czy tekst mieści się w prostokącie
// (szerokość znaków Arial z metrics.txt, zawijanie wierszy, przycięcie przez scroll/grupę).
// Uruchomienie: dotnet run -- [szerokość wysokość]...   (domyślnie 1920x1080, 1280x1024, 1024x768)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Arthalion;
using Arthalion.UnityGame;
using UnityEngine;

class Program
{
    static Dictionary<char, int> charIdx = new Dictionary<char, int>();
    static Dictionary<(int, bool), int[]> widths = new Dictionary<(int, bool), int[]>();

    static void LoadMetrics(string path)
    {
        var lines = File.ReadAllLines(path);
        string chars = lines[0];
        for (int i = 0; i < chars.Length; i++) charIdx[chars[i]] = i;
        foreach (var l in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(l)) continue;
            var p = l.Split(' ');
            widths[(int.Parse(p[1]), p[0] == "1")] = p[2].Split(',').Select(int.Parse).ToArray();
        }
    }

    static float Measure(string s, int size, bool bold)
    {
        size = Math.Max(8, Math.Min(44, size));
        var w = widths[(size, bold)];
        float sum = 0;
        foreach (char ch in s) sum += charIdx.TryGetValue(ch, out var i) ? w[i] : size * 0.6f;
        return sum;
    }

    static GameDB LoadDB()
    {
        var db = new GameDB();
        string dir = null;
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var cand = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Data");
            if (Directory.Exists(cand)) { dir = cand; break; }
        }
        var files = Directory.GetFiles(dir, "*.json").Select(f => new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f))).ToList();
        files.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        db.Load(files);
        return db;
    }

    static GUISkin MakeSkin()
    {
        var sk = new GUISkin();
        sk.label = new GUIStyle { fontSize = 13, wordWrap = true, padding = new RectOffset(2, 2, 1, 2), clipping = TextClipping.Clip };
        sk.button = new GUIStyle { fontSize = 13, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(6, 6, 3, 3), clipping = TextClipping.Clip };
        sk.box = new GUIStyle { fontSize = 13, alignment = TextAnchor.UpperCenter, padding = new RectOffset(4, 4, 4, 4) };
        sk.toggle = new GUIStyle { fontSize = 13, padding = new RectOffset(15, 0, 3, 0) };
        sk.textField = new GUIStyle { fontSize = 13, padding = new RectOffset(3, 3, 3, 3) };
        sk.textArea = new GUIStyle(sk.textField);
        sk.window = new GUIStyle(); sk.scrollView = new GUIStyle(); sk.horizontalSlider = new GUIStyle(); sk.horizontalSliderThumb = new GUIStyle();
        sk.verticalScrollbar = new GUIStyle(); sk.horizontalScrollbar = new GUIStyle();
        return sk;
    }

    class Issue { public string where, kind, text, info; public int count; public string scenario; }
    static readonly Dictionary<string, Issue> issues = new Dictionary<string, Issue>();
    static int exceptions;

    static int analyzed; static float worstRatio; static string worstTxt;
    // styl bez przycinania: tekst może wyjść poza pole o tyle pikseli (np. ogonki liter); UIAUDIT_TOL=0 – ściśle
    static readonly float OverflowTol = float.TryParse(Environment.GetEnvironmentVariable("UIAUDIT_TOL"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var tol) ? tol : 0.5f;
    static void Analyze(string scenario)
    {
        if (Environment.GetEnvironmentVariable("UIAUDIT_DUMP") == scenario)
            foreach (var r in GUI.Records) Console.WriteLine($"  {r.kind} {r.rect} clip={r.clip} st={(r.style == null ? "null" : r.style.Size + (r.style.wordWrap ? "w" : ""))} w={(r.style == null ? 0 : r.style.TextW(r.text)):0} «{Trunc(r.text, 60)}» {r.where}");
        foreach (var r in GUI.Records)
        {
            var s = r.style;
            if (s == null || r.kind == "box") continue;
            string plain = GUIStyle.Strip(r.text, s.richText).Trim();
            if (plain.Length == 0) continue;
            if (r.rect.width < 4 || r.rect.height < 4) continue;
            float pad = s.padding.horizontal;
            float avail = r.rect.width - pad;
            float tw = s.TextW(r.text);
            analyzed++; if (!s.wordWrap && tw / Math.Max(1, avail) > worstRatio) { worstRatio = tw / Math.Max(1, avail); worstTxt = plain + " @ " + r.where; }
            string kind = null, info = null;
            int lines = s.wordWrap ? s.Lines(r.text, avail) : Math.Max(1, plain.Split('\n').Length);
            float need = lines * s.lineHeight + s.padding.vertical;
            bool clipStyle = s.clipping == TextClipping.Clip;
            if (!s.wordWrap && tw > avail + 1.5f) { kind = "szerokość"; info = $"tekst {tw:0} > {avail:0} px"; }
            // wysokość: styl przycinający tnie ogonki liter (ę, g, y) już przy 1 px; styl bez przycinania – tekst wychodzi poza pole
            else if (clipStyle ? need > r.rect.height + 0.5f : need > r.rect.height + OverflowTol)
            { kind = "wysokość"; info = $"{lines} wiersz(e) = {need:0} > {r.rect.height:0} px{(clipStyle ? " (przycina)" : "")}" + (s.wordWrap ? $" (szer. {avail:0})" : ""); }
            // przycięcie przez kontener (scroll/grupa) – tylko faktyczny zasięg tekstu
            if (kind == null)
            {
                float textRight = s.alignment == TextAnchor.MiddleCenter || s.alignment == TextAnchor.UpperCenter || s.alignment == TextAnchor.LowerCenter
                    ? r.rect.center.x + Math.Min(tw, avail) / 2 : s.alignment == TextAnchor.MiddleRight || s.alignment == TextAnchor.UpperRight || s.alignment == TextAnchor.LowerRight
                    ? r.rect.xMax - s.padding.right : r.rect.x + s.padding.left + Math.Min(tw, avail);
                var tb = TextBox(r);
                float textBottom = tb.yMax;
                if (textRight > r.clip.xMax + 2 && r.rect.x < r.clip.xMax) { kind = "kontener"; info = $"tekst do x={textRight:0}, obszar kończy się na {r.clip.xMax:0}"; }
                else if (!r.inScroll && textBottom > r.clip.yMax + 1 && tb.y < r.clip.yMax) { kind = "kontener-dół"; info = $"tekst do y={textBottom:0}, grupa kończy się na {r.clip.yMax:0}"; }
                else if (r.inScroll && textBottom > r.content.yMax + 1 && tb.y < r.content.yMax) { kind = "poza przewijaniem"; info = $"tekst do y={textBottom:0}, treść przewijana kończy się na {r.content.yMax:0}"; }
            }
            if (kind == null) continue;
            string key = r.where + "|" + kind;
            if (!issues.TryGetValue(key, out var iss)) issues[key] = iss = new Issue { where = r.where, kind = kind, text = plain, info = info, scenario = scenario };
            iss.count++;
        }
    }

    /// <summary>Prostokąt faktycznie zajęty przez tekst (po wyrównaniu i zawinięciu).</summary>
    static Rect TextBox(GUI.Rec r)
    {
        var s = r.style;
        float avail = r.rect.width - s.padding.horizontal;
        float tw = Math.Min(s.TextW(r.text), avail);
        int lines = s.wordWrap ? s.Lines(r.text, avail) : Math.Max(1, GUIStyle.Strip(r.text, s.richText).Split('\n').Length);
        float th = s.clipping == TextClipping.Clip ? Math.Min(lines * s.lineHeight, r.rect.height - s.padding.vertical) : lines * s.lineHeight;
        var al = s.alignment;
        bool cx = al == TextAnchor.UpperCenter || al == TextAnchor.MiddleCenter || al == TextAnchor.LowerCenter;
        bool rx = al == TextAnchor.UpperRight || al == TextAnchor.MiddleRight || al == TextAnchor.LowerRight;
        bool my = al == TextAnchor.MiddleLeft || al == TextAnchor.MiddleCenter || al == TextAnchor.MiddleRight;
        bool by = al == TextAnchor.LowerLeft || al == TextAnchor.LowerCenter || al == TextAnchor.LowerRight;
        float x = cx ? r.rect.center.x - tw / 2 : rx ? r.rect.xMax - s.padding.right - tw : r.rect.x + s.padding.left;
        float y = my ? r.rect.center.y - th / 2 : by ? r.rect.yMax - s.padding.bottom - th : r.rect.y + s.padding.top;
        return new Rect(x, y, tw, th);
    }

    static void Overlaps(string scenario)
    {
        // tekst zasłonięty przez panel narysowany później (np. HUD pod oknem) – pomijamy
        var all = GUI.Records;
        var hidden = new HashSet<GUI.Rec>();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].kind == "box" || all[i].style == null) continue;
            var tb = TextBox(all[i]);
            for (int k = i + 1; k < all.Count; k++)
                if (all[k].kind == "box" && (all[k].rect.width > 150 && all[k].rect.height > 100 || all[k].where.Contains("DrawInvDragGhost")) && all[k].rect.Overlaps(tb)) { hidden.Add(all[i]); break; }
        }
        var recs = all.Where(r => r.style != null && r.kind != "box" && !hidden.Contains(r) && GUIStyle.Strip(r.text, r.style.richText).Trim().Length > 0).ToList();
        var boxes = recs.Select(TextBox).ToList();
        for (int i = 0; i < recs.Count; i++)
            for (int j = i + 1; j < recs.Count; j++)
            {
                var a = boxes[i]; var b = boxes[j];
                float ox = Math.Min(a.xMax, b.xMax) - Math.Max(a.x, b.x), oy = Math.Min(a.yMax, b.yMax) - Math.Max(a.y, b.y);
                if (ox < 4 || oy < 4) continue;
                if (recs[i].text == recs[j].text) continue;                           // cień / obrys
                if (!recs[i].clip.Overlaps(b) || !recs[j].clip.Overlaps(a)) continue;  // różne przewijane obszary
                string key = recs[i].where + " ⟷ " + recs[j].where + "|nakładanie";
                if (!issues.TryGetValue(key, out var iss)) issues[key] = iss = new Issue { where = recs[i].where + " ⟷ " + recs[j].where, kind = "nakładanie", text = GUIStyle.Strip(recs[i].text, true) + " ⟷ " + GUIStyle.Strip(recs[j].text, true), info = $"{ox:0}x{oy:0} px", scenario = scenario };
                iss.count++;
            }
    }

    static GameRoot root;
    static MethodInfo drawGameUI, drawMainMenu, drawCreate;
    static FieldInfo Fld(string n) => typeof(GameRoot).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    static void Set(string n, object v) { var f = Fld(n); if (f == null) throw new Exception("brak pola " + n); f.SetValue(root, v); }
    static object Get(string n) => Fld(n).GetValue(root);

    static void Frame(string scenario, Action setup, MethodInfo draw = null)
    {
        try { setup?.Invoke(); }
        catch (Exception e) { Console.WriteLine($"[{scenario}] setup: {e.GetType().Name}: {e.Message}"); exceptions++; return; }
        // dwie klatki: pierwsza liczy wysokości (np. panel mapy świata), druga jest audytowana
        for (int pass = 0; pass < 2; pass++)
        {
            GUI.Records.Clear(); GUI.ResetFrame();
            GUI.Capture = pass == 1;
            GUI.enabled = true;
            try { (draw ?? drawGameUI).Invoke(root, null); }
            catch (TargetInvocationException e) { Console.WriteLine($"[{scenario}] WYJĄTEK: {e.InnerException}"); exceptions++; return; }
        }
        Analyze(scenario);
        Overlaps(scenario);
        GUI.Capture = false;
    }

    static int Main(string[] args)
    {
        LoadMetrics(Path.Combine(FindDir("Tools/Tests/UiAudit"), "metrics.txt"));
        GUIStyle.Measure = Measure;
        GUIStyle.LineH = sz => (float)Math.Round(sz * 1.15f);
        GUI.skin = MakeSkin();
        Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2(-5000, -5000) };
        var sizes = new List<(int, int)>();
        for (int i = 0; i + 1 < args.Length; i += 2) sizes.Add((int.Parse(args[i]), int.Parse(args[i + 1])));
        if (sizes.Count == 0) sizes.AddRange(new[] { (1920, 1080), (1280, 1024), (1366, 768) });

        var db = LoadDB();
        drawGameUI = typeof(GameRoot).GetMethod("DrawGameUI", BindingFlags.Instance | BindingFlags.NonPublic);
        drawMainMenu = typeof(GameRoot).GetMethod("DrawMainMenu", BindingFlags.Instance | BindingFlags.NonPublic);
        drawCreate = typeof(GameRoot).GetMethod("DrawCreate", BindingFlags.Instance | BindingFlags.NonPublic);

        // kategorie ekwipunku: przybory (światło, opatrunki, kadzidła) nie mogą trafiać do pancerza ani mikstur
        var invCat = typeof(GameRoot).GetMethod("InvCat", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var (id, cat) in new[] { ("torch", 8), ("lantern", 8), ("candle", 8), ("bandage", 8), ("incense", 8), ("holy_water", 8), ("lamp_oil", 8), ("repair_kit", 8),
                                           ("silver_ring", 3), ("amber_amulet", 3), ("iron_shield", 2), ("chainmail", 2), ("healing_potion", 4), ("rune_ember", 7), ("throwing_knives", 1) })
        {
            var d = db.Item(id);
            if (d == null) { Console.WriteLine("[kategorie] brak przedmiotu " + id); exceptions++; continue; }
            int got = (int)invCat.Invoke(null, new object[] { d });
            if (got != cat) { Console.WriteLine($"[kategorie] {id}: zakładka {got}, oczekiwano {cat}"); exceptions++; }
        }

        foreach (var (sw, sh) in sizes)
        {
            Screen.width = sw; Screen.height = sh;
            var game = new Game(db);
            game.NewGame(new Game.NewGameOptions { name = "Bożydar Wszechmocny", race = "human", profession = "priest", homeland = "ligort", god = "pansus", seed = 7, startElement = "earth" });
            root = new GameRoot();
            root.db = db; root.game = game; root.screen = Screen2.Game;
            root.guiScale = Math.Max(0.5f, sh / 900f);
            Application.persistentDataPath = Path.Combine(Path.GetTempPath(), "arthalion_uiaudit"); Application.dataPath = Application.persistentDataPath;
            Directory.CreateDirectory(Application.persistentDataPath);
            root.cam = new GameObject("cam").AddComponent<Camera>(); root.cam.orthographicSize = 400;
            try { root.view = new WorldView(root); } catch (Exception e) { Console.WriteLine("WorldView: " + e.Message); }
            try { root.mapView = new WorldMapView(root); } catch (Exception e) { Console.WriteLine("WorldMapView: " + e.Message); }
            UIStyle.Init();
            string tag = sw + "x" + sh + " ";
            var apprentice = new Game(db);
            apprentice.NewGame(new Game.NewGameOptions { name = "Uczeń", race = "human", profession = "wildmage", homeland = "ligort", startElement = "fire", seed = 7 });
            apprentice.UseInventoryItem(apprentice.state.pc.inventory.FindIndex(s => s.id == "lanar_fragment"));
            root.game = apprentice;
            var drawLearn = typeof(GameRoot).GetMethod("DrawLearnFragment", BindingFlags.Instance | BindingFlags.NonPublic);
            Frame(tag + "Fragment grimuaru", null, drawLearn);
            var spellRows = GUI.Records.Where(r => r.kind == "button" && (r.text == "Odczytaj" || r.text.StartsWith("Poziom "))).ToList();
            if (spellRows.Count != 14 || spellRows.Any(r => r.rect.yMin < r.clip.yMin || r.rect.yMax > r.clip.yMax))
            {
                Console.WriteLine($"[{tag}Fragment grimuaru] Nie wszystkie 14 formuł Guślarza mieści się w oknie.");
                exceptions++;
            }
            root.game = game;
            var hudClick = Event.current;
            var npcForInput = game.level.actors.OfType<NpcActor>().First(n => !n.hostile);
            game.StartDialogue(npcForInput);
            root.panel = Panel.Dialogue;
            drawGameUI.Invoke(root, null);
            var slot = ((Rect[])Get("hotbarSlotRects"))[0];
            var click = new Event { type = EventType.MouseDown, button = 1, mousePosition = new Vector2(slot.x + 5, slot.y + 5) };
            Event.current = click;
            drawGameUI.Invoke(root, null);
            if (Get("ctx") != null || click.type != EventType.Used || root.panel != Panel.Dialogue)
            {
                Console.WriteLine("[dialog] kliknięcie przechodzi do paska skrótów");
                exceptions++;
            }
            game.EndDialogue();
            root.panel = Panel.None;
            click.type = EventType.MouseDown;
            drawGameUI.Invoke(root, null);
            if (Get("ctx") == null) { Console.WriteLine("[dialog] pasek skrótów nie reaguje po zamknięciu rozmowy"); exceptions++; }
            var switchBar = typeof(GameRoot).GetMethod("HandleGlobalKey", BindingFlags.Instance | BindingFlags.NonPublic);
            var hotbarKey = new Event { type = EventType.KeyDown, keyCode = KeyCode.Y };
            var primarySlots = game.state.pc.hotbar.ToArray();
            switchBar.Invoke(root, new object[] { hotbarKey });
            root.AssignHotbar("i:bread");
            if (game.state.pc.hotbarPage != 1 || game.state.pc.altHotbar[0] != "i:bread" || !game.state.pc.hotbar.SequenceEqual(primarySlots) || Get("ctx") != null)
            {
                Console.WriteLine("[pasek] Y powinno przełączyć na niezależny pasek II i zamknąć menu slotu");
                exceptions++;
            }
            switchBar.Invoke(root, new object[] { hotbarKey });
            if (game.state.pc.hotbarPage != 0) { Console.WriteLine("[pasek] Y powinno przywrócić pasek I"); exceptions++; }
            Set("ctx", null);
            Event.current = hudClick;
            var c = game.state.pc;
            c.gold = 123456;
            // przedmioty o długich nazwach, różne rodzaje
            var longItems = db.items.Values.OrderByDescending(d => d.name.Length).Take(40).ToList();
            foreach (var d in longItems) game.AddItem(d.id, d.stack > 1 ? 12 : 1);
            foreach (var d in db.items.Values.Where(d => d.type == "weapon" || d.type == "armor" || d.type == "shield").OrderByDescending(d => d.name.Length).Take(12)) game.AddItem(d.id, 1);
            foreach (var d in db.items.Values.Where(d => d.slot != null).GroupBy(d => d.slot).Select(g => g.OrderByDescending(x => x.name.Length).First()))
            { int i = c.inventory.FindIndex(s => s.id == d.id); if (i < 0) { game.AddItem(d.id, 1); i = c.inventory.FindIndex(s => s.id == d.id); } try { game.Equip(i); } catch { } }
            foreach (var st in db.statuses.Values.Take(8)) game.AddStatus(game.player, st.id, 300);
            c.scars.AddRange(db.traits.Keys.Where(k => k.StartsWith("scar_")).Take(3));
            c.food = 10; c.fatigue = 90; c.heresy = 45; c.kainerMarks = 2;

            Frame(tag + "HUD", () => root.panel = Panel.None);
            string localName = game.level.name;
            string lairName = db.Location("wichrowe_grzbiety").dungeon.name + " – poziom 3";
            game.level.name = lairName;
            Frame(tag + "HUD / Leże smoka", () => root.panel = Panel.None);
            float originalScale = root.guiScale;
            root.guiScale = sw / 640f;
            Frame(tag + "HUD / Leże smoka z zawinięciem", null);
            var lairTitle = GUI.Records.FirstOrDefault(r => GUIStyle.Strip(r.text, true) == lairName);
            var calendar = GUI.Records.FirstOrDefault(r => r.text.StartsWith(Calendar.ClockString(game.state.time) + " · "));
            if (lairTitle == null || calendar == null || lairTitle.rect.xMax > root.VW - 8
                || lairTitle.style.CalcHeight(new GUIContent(lairTitle.text), lairTitle.rect.width) > lairTitle.rect.height + 0.5f
                || lairTitle.rect.yMax > calendar.rect.yMin)
            {
                Console.WriteLine($"[{tag}Leże smoka] Pełna nazwa poziomu powinna się zmieścić nad datą.");
                exceptions++;
            }
            root.guiScale = originalScale;
            game.level.name = localName;
            Frame(tag + "Ekwipunek", () => { root.panel = Panel.Inventory; Set("invSelStack", c.inventory.OrderByDescending(s => db.Item(s.id).name.Length).First()); });
            // szczegóły przedmiotów, które nakładają lub leczą najwięcej stanów (kafelki stanów pod opisem)
            foreach (var it0 in db.items.Values.Where(i => i.use != null && (i.use.statuses.Count + i.use.cure.Count + i.use.weaken.Count) > 0)
                       .OrderByDescending(i => i.use.statuses.Count + i.use.cure.Count + i.use.weaken.Count + (i.use.statuses.Count > 0 ? 0 : 0)).ThenByDescending(i => (i.desc ?? "").Length).Take(8).ToList())
            {
                game.AddItem(it0.id, 1, false);
                var st0 = c.inventory.First(s => s.id == it0.id);
                Frame(tag + "Ekwipunek/stany " + it0.id, () => { root.panel = Panel.Inventory; Set("invSelStack", st0); });
            }
            c.horse = true; c.horseName = "Złocisty Orkan"; c.horseCoat = "izabelowaty";
            c.horseTraits = HorseTraits.Enduring | HorseTraits.Mountain;
            Frame(tag + "Ekwipunek z koniem", () => root.panel = Panel.Inventory);
            // towarzysz: HUD, ekwipunek z koniem i towarzyszem, menu, okno imienia, oswajanie
            {
                var placeCompanion = typeof(Game).GetMethod("PlaceCompanion", BindingFlags.Instance | BindingFlags.NonPublic);
                game.state.companion = new CompanionState { species = "lisciopior", name = "Szelestowiec Długi", bond = 55, combat = "offensive" };
                placeCompanion.Invoke(game, new object[] { null });
                if (game.CompanionActor == null) { Console.WriteLine("[towarzysz] nie stanął na mapie"); exceptions++; }
                Frame(tag + "HUD z towarzyszem", () => { root.panel = Panel.None; Set("ctx", null); });
                Frame(tag + "HUD z towarzyszem/cel „idź tam”", () => { root.panel = Panel.None; root.targeting = "companion_goto"; });
                root.targeting = null;
                Frame(tag + "Ekwipunek z koniem i towarzyszem", () => root.panel = Panel.Inventory);
                var companionMenu = typeof(GameRoot).GetMethod("CompanionMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                game.AddItem("bandage", 2, false); game.AddItem("raw_meat", 3, false); game.state.companion.lastTreatDay = -1;
                game.CompanionActor.hp = 3;
                foreach (var hs in new[] { "przylesie", "walendorn", "kaldorn" }) game.SetVar("house_" + hs, 1);
                Frame(tag + "Menu towarzysza", () => { root.panel = Panel.None; Set("ctx", Centered(companionMenu.Invoke(root, null))); });
                Set("ctx", null);
                Frame(tag + "Imię towarzysza", () => { root.panel = Panel.None; Set("renameKind", "companion"); Set("renameBuf", "Szelestowiec Długi"); });
                Frame(tag + "Imię konia", () => { root.panel = Panel.Inventory; Set("renameKind", "mount"); Set("renameBuf", "Złocisty Orkan"); });
                Set("renameKind", null);
                game.state.companion.wounded = true; game.state.companion.bond = 12;
                Frame(tag + "HUD z rannym towarzyszem", () => { root.panel = Panel.None; Set("ctx", null); });
                Frame(tag + "Menu rannego towarzysza", () => { root.panel = Panel.None; Set("ctx", Centered(companionMenu.Invoke(root, null))); });
                Set("ctx", null);
                foreach (var hs in new[] { "przylesie", "walendorn", "kaldorn" }) game.SetVar("house_" + hs, 0);
                game.ReleaseCompanion();
                game.level.actors.RemoveAll(a2 => a2.dead);
                // oswajanie: menu PPM na niedźwiedziu (z przysmakami) i na wilku bez przysmaku
                var addTame = typeof(GameRoot).GetMethod("AddTameItems", BindingFlags.Instance | BindingFlags.NonPublic);
                var newMenu = typeof(GameRoot).GetMethod("NewMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                var bear = game.SpawnMonster("bear", game.player.x + 2, game.player.y, true);
                game.AddItem("honey", 2, false); game.AddItem("smoked_fish", 1, false);
                object Centered(object m) { m.GetType().GetField("pos").SetValue(m, new Vector2(root.VW / 2, root.VH / 2)); return m; }
                object TameMenu(MonsterActor mo) { var m = newMenu.Invoke(root, new object[] { mo.def.name + " (poz. " + mo.def.level + ")" }); addTame.Invoke(root, new object[] { m, mo }); return Centered(m); }
                Frame(tag + "Menu PPM: oswój", () => { root.panel = Panel.None; Set("ctx", TameMenu(bear)); });
                var subAct = (Action)((System.Collections.IList)Get("ctx").GetType().GetField("items").GetValue(Get("ctx")))[0].GetType().GetField("act").GetValue(((System.Collections.IList)Get("ctx").GetType().GetField("items").GetValue(Get("ctx")))[0]);
                Frame(tag + "Menu PPM: przysmaki", () => { root.panel = Panel.None; subAct(); });
                var blyskolot = game.SpawnMonster("blyskolot", game.player.x - 2, game.player.y, true);
                Frame(tag + "Menu PPM: oswój bez przysmaku", () => { root.panel = Panel.None; Set("ctx", TameMenu(blyskolot)); });
                Set("ctx", null);
                bear.dead = true; blyskolot.dead = true; game.level.actors.RemoveAll(a2 => a2.dead);
            }
            // Gnyk Błyskotnik: handel za świecidełka (bez listy sprzedaży), wybór ilości i rozmowa z testem Ogłady
            game.AddItem(Game.GoblinCurrency, 23, false);
            Frame(tag + "Tobół Gnyka", () => { root.panel = Panel.Shop; root.shopId = Game.GoblinTraderShop; root.shopNpc = null; });
            var gnykStack = game.ShopStock(Game.GoblinTraderShop).FirstOrDefault(s => s.count > 1);
            if (gnykStack != null) Frame(tag + "Tobół Gnyka/ilość", () => { root.panel = Panel.Shop; root.shopId = Game.GoblinTraderShop; Set("qtyMode", "buy"); Set("qtyStack", gnykStack); Set("qtyMax", gnykStack.count); Set("qtyVal", 1); });
            Set("qtyMode", null);
            foreach (var gnykNode in new[] { "start", "why", "origin", "secret" })
                Frame(tag + "Gnyk/" + gnykNode, () => { game.StartScriptDialogue("dlg_goblin_trader"); game.GotoNode(gnykNode); root.panel = Panel.Dialogue; });
            game.EndDialogue();
            root.panel = Panel.None;
            Frame(tag + "Stajnia/oferta przy posiadaniu konia", () => { root.panel = Panel.Shop; root.shopId = "stable"; Set("stableTab", 0); });
            if (GUI.Records.Count(r => r.kind == "button" && r.text.StartsWith("Wymień ·")) != 3)
            {
                Console.WriteLine("[stajnia] właściciel konia powinien widzieć trzy oferty wymiany");
                exceptions++;
            }
            Frame(tag + "Stajnia/mój koń", () => Set("stableTab", 1));
            Frame(tag + "Stajnia/zaopatrzenie", () => Set("stableTab", 2));
            Set("stableTab", 0);
            c.horse = false; c.horseName = ""; c.horseCoat = ""; c.horseTraits = HorseTraits.None;
            var drimhar = new Game(db);
            drimhar.NewGame(new Game.NewGameOptions { race = "drimhar", profession = "mercenary", homeland = "ligort", seed = 7 });
            drimhar.EnterLocation("durvan", "gate");
            drimhar.state.pc.gold = 3000;
            root.game = drimhar;
            Frame(tag + "Stajnia/królewski mamut", () => { root.panel = Panel.Shop; root.shopId = "stable"; });
            if (!GUI.Records.Any(r => r.kind == "button" && r.text == "Kup mamuta…"))
            {
                Console.WriteLine("[stajnia] Drimhar powinien móc kupić mamuta w Durvanie");
                exceptions++;
            }
            drimhar.BuyMammoth();
            drimhar.AddItem(Game.SaddlebagsItem, 1, false);
            Frame(tag + "Stajnia/mój mamut", () => Set("stableTab", 1));
            Frame(tag + "Ekwipunek z mamutem", () => root.panel = Panel.Inventory);
            root.game = game;
            Set("stableTab", 0);
            for (int t = 0; t < 11; t++) { int tt = t; Frame(tag + "Ekwipunek/zakł." + t, () => { root.panel = Panel.Inventory; Set("invTab", tt); }); }
            // przeciąganie: przedmiot przy kursorze + podpowiedź (środek siatki, prawa krawędź ekranu, sylwetka po lewej)
            foreach (var mp in new[] { (0.5f, 0.5f), (0.985f, 0.5f), (0.22f, 0.3f), (0.5f, 0.97f) })
                Frame(tag + "Ekwipunek/przeciąganie " + mp, () =>
                {
                    root.panel = Panel.Inventory; Set("invTab", 0);
                    Set("dragStack", c.inventory.FirstOrDefault(s => db.Item(s.id).slot == "weapon") ?? c.inventory[0]); Set("dragSlot", null); Set("dragActive", true);
                    Event.current.mousePosition = new Vector2(root.VW * mp.Item1, root.VH * mp.Item2);
                });
            Event.current.mousePosition = new Vector2(-5000, -5000); Set("dragActive", false); Set("dragStack", null);
            Frame(tag + "Postać", () => root.panel = Panel.Character);
            // reputacja z listem gończym we wszystkich królestwach (część 70b – napis nachodził na sąsiednią kolumnę)
            foreach (var kw in new[] { "ligort", "galithia", "antryian", "mardania" }) { game.state.reputation[kw] = -100; game.SetVar("wanted_" + kw, 999); }
            Frame(tag + "Postać/list gończy", () => root.panel = Panel.Character);
            foreach (var kw in new[] { "ligort", "galithia", "antryian", "mardania" }) { game.state.reputation[kw] = 0; game.SetVar("wanted_" + kw, 0); }
            if (!GUI.Records.Any(rec => rec.kind == "button" && rec.text == "Osiągnięcia ›"))
            { Console.WriteLine($"[{tag}Postać] brak wejścia do osiągnięć"); exceptions++; }
            game.state.completedContracts = 100;
            game.state.unlockedAchievements.Add("contracts");
            Frame(tag + "Postać/Osiągnięcia", () => Set("showAchievements", true));
            var achievements = game.Achievements().ToArray();
            if (!GUI.Records.Any(rec => rec.kind == "button" && rec.text == "‹ Postać") ||
                !GUI.Records.Any(rec => rec.text == "Odblokowane osiągnięcia 1 / " + achievements.Length) ||
                !GUI.Records.Any(rec => rec.text.Contains("Odblokowane · 100 / 100")) ||
                achievements.Any(a => !GUI.Records.Any(rec => rec.text == a.name)))
            { Console.WriteLine($"[{tag}Osiągnięcia] brakuje powrotu, wpisu lub postępu"); exceptions++; }
            game.state.completedContracts = 0;
            game.state.unlockedAchievements.Remove("contracts");
            Frame(tag + "Zdolności", () => root.panel = Panel.Abilities);
            Frame(tag + "Zdolności/talenty do nauki", () => { root.panel = Panel.Abilities; c.talentPoints = 3; c.level = 6; });
            var previousAbilities = c.abilities;
            var knownSpells = db.abilities.Values.Where(a => a.kind == "spell").Take(24).ToList();
            c.abilities = knownSpells.Select(a => a.id).ToList();
            Frame(tag + "Zdolności/długa lista znanych", () => root.panel = Panel.Abilities);
            string lastSpell = knownSpells.Last().name;
            var lastRow = GUI.Records.FirstOrDefault(rec => rec.kind == "label" && rec.text == lastSpell);
            if (lastRow == null || !lastRow.inScroll || lastRow.content.height <= lastRow.clip.height || lastRow.clip.Overlaps(lastRow.rect))
            { Console.WriteLine($"[{tag}Znane zdolności] dolny wiersz nie znajduje się w przewijanej części listy"); exceptions++; }
            else
            {
                Set("knownAbilitiesScroll", new Vector2(0, lastRow.content.height - lastRow.clip.height));
                Frame(tag + "Zdolności/koniec znanych", null);
                if (!GUI.Records.Any(rec => rec.text == lastSpell && rec.inScroll && rec.rect.y >= rec.clip.y && rec.rect.yMax <= rec.clip.yMax))
                { Console.WriteLine($"[{tag}Znane zdolności] nie można przewinąć do ostatniego zaklęcia"); exceptions++; }
            }
            c.abilities = previousAbilities;
            Set("knownAbilitiesScroll", Vector2.zero);
            for (int t = 0; t < 5; t++) { int tt = t; Frame(tag + "Dziennik/" + t, () => { root.panel = Panel.Journal; Set("journalTab", tt); }); }
            var honey = db.Quest("sq_honey");
            game.state.quests[honey.id] = new QuestState { id = honey.id, done = true };
            Frame(tag + "Dziennik/rozwiązanie zadania", () => { root.panel = Panel.Journal; Set("journalTab", 3); });
            if (!GUI.Records.Any(r => r.text?.Contains(honey.resolution) == true)
                || GUI.Records.Any(r => r.text?.Contains(honey.desc) == true))
            { Console.WriteLine($"[{tag}Dziennik] nieprawidłowy opis ukończonego zadania"); exceptions++; }
            game.state.quests.Remove(honey.id);
            const string markedQuest = "sq_head_price", markedIsland = "wyspy_przekletych";
            var islandQuest = new QuestState { id = markedQuest, stage = "search" };
            game.state.quests[markedQuest] = islandQuest;
            Frame(tag + "Mapa świata/cel ukryty", () => { root.panel = Panel.Map; Set("mapTab", 1); });
            // Legenda jest w przewijanym panelu. Nazwy metod w stosie zależą od optymalizacji JIT.
            int MapBadges() => GUI.Records.Count(r => r.kind == "label" && r.text == "!" && !r.inScroll && r.clip.Overlaps(r.rect));
            if (MapBadges() != 1 || game.Loc(markedIsland).discovered)
            { Console.WriteLine($"[{tag}Mapa świata] brak znacznika przy nieodkrytym celu lub zmieniony stan odkrycia"); exceptions++; }
            islandQuest.done = true;
            Frame(tag + "Mapa świata/cel ukończony", () => { root.panel = Panel.Map; Set("mapTab", 1); });
            if (MapBadges() != 0)
            { Console.WriteLine($"[{tag}Mapa świata] znacznik ukończonego zadania pozostał na mapie"); exceptions++; }
            game.state.quests.Remove(markedQuest);
            var marsh = db.Location("hebanowe_moczary");
            string oldMarshName = marsh.name, oldWorldNode = game.state.worldNode;
            marsh.name = "Hebanowe Moczary i Zarośnięte Starorzecze";
            game.state.worldNode = "przylesie";
            Frame(tag + "Mapa świata/długa nazwa sąsiada", () => { root.panel = Panel.Map; Set("mapTab", 1); root.selectedNode = null; });
            var neighbourButton = GUI.Records.FirstOrDefault(r => r.kind == "button" && r.text == marsh.name);
            if (neighbourButton == null || !neighbourButton.style.wordWrap || neighbourButton.rect.height <= 27
                || neighbourButton.style.CalcHeight(new GUIContent(marsh.name), neighbourButton.rect.width) > neighbourButton.rect.height)
            { Console.WriteLine($"[{tag}Mapa świata] długa nazwa nie mieści się na przycisku sąsiada"); exceptions++; }
            marsh.name = oldMarshName;
            Frame(tag + "Mapa świata/wariant tylko lądem", () =>
            {
                game.state.worldNode = "grassdren";
                root.panel = Panel.Map;
                Set("mapTab", 1);
                Set("routeVariant", "land");
                root.selectedNode = "zlota_przystan";
                root.RecalcPlan();
            });
            var landButton = GUI.Records.FirstOrDefault(r => r.kind == "button" && r.text.StartsWith("Tylko lądem\n"));
            if (landButton == null || landButton.style.CalcHeight(new GUIContent(landButton.text), landButton.rect.width) > landButton.rect.height
                || root.plan == null || root.plan.variant != "land" || root.plan.legs.Count != 3 || root.plan.legs.Any(l => l.mode != "foot"))
            { Console.WriteLine($"[{tag}Mapa świata] brak czytelnego wyboru trasy tylko lądem"); exceptions++; }
            var provision = GUI.Records.FirstOrDefault(r => r.kind == "label" && r.text.Contains("Prowiant w racjach:"));
            if (provision != null)
            {
                Frame(tag + "Mapa świata/wyżywienie w cenie", () => Event.current.mousePosition = provision.rect.center - provision.content.position);
                Event.current.mousePosition = new Vector2(-5000, -5000);
            }
            if (provision == null || !GUI.Records.Any(r => r.kind == "box" && r.text.Contains("Wyżywienie jest w cenie rejsu statkiem")
                && r.text.Contains("przejazdu wozem i rejsu łodzią") && r.text.Contains("własny prowiant zostaje w ekwipunku")))
            { Console.WriteLine($"[{tag}Mapa świata] brak informacji o wyżywieniu w cenie przejazdu"); exceptions++; }

            Frame(tag + "Mapa świata/identyczna trasa lądowa", () =>
            {
                game.state.worldNode = "grody_drimharow";
                root.selectedNode = "mglista_przelecz";
                root.RecalcPlan();
            });
            bool ShowsLandButton() => GUI.Records.Any(r => r.kind == "button" && r.text.Contains("Tylko lądem"));
            if (ShowsLandButton() || root.plan?.error != null || root.plan?.variant != "fast")
            { Console.WriteLine($"[{tag}Mapa świata] zbędny wariant lądowy przy identycznej trasie"); exceptions++; }

            Frame(tag + "Mapa świata/wyspa bez połączenia lądowego", () =>
            {
                game.state.worldNode = "grassdren";
                Set("routeVariant", "land");
                root.selectedNode = "wyspa_thadwen";
                root.RecalcPlan();
            });
            if (ShowsLandButton() || root.plan?.variant != "fast" || root.plan.error != null)
            { Console.WriteLine($"[{tag}Mapa świata] niedostępny wariant lądowy na trasie do wyspy"); exceptions++; }
            root.selectedNode = null;
            Set("routeVariant", "fast");
            game.state.worldNode = oldWorldNode;
            game.state.treasureVision = new TreasureVision { location = game.level.locationId, depth = game.level.depth, x = 12, y = 12 };
            Frame(tag + "Proroczy Sen", () => root.panel = Panel.Prophecy);
            if (!GUI.Records.Any(rec => rec.text == "Pokaż na mapie")
                || !GUI.Records.Any(rec => rec.text?.Contains(game.LocName(game.level.locationId)) == true))
            { Console.WriteLine($"[{tag}Proroczy Sen] brakuje miejsca lub przejścia na mapę"); exceptions++; }
            Frame(tag + "Mapa lokacji/obszar ze snu", () => { root.panel = Panel.Map; Set("mapTab", 0); });
            Frame(tag + "Mapa świata/obszar ze snu", () => { root.panel = Panel.Map; Set("mapTab", 1); });
            game.state.treasureVision = null;
            Frame(tag + "Bestiariusz (pusty)", () => { root.panel = Panel.Bestiary; c.killsByType.Clear(); });
            // pokonane istoty: najdłuższe nazwy, najwięcej odporności, zdolności i łupów (Piaskun miał ucięte odporności)
            foreach (var md in db.monsters.Values.OrderByDescending(m => m.resist.Count * 3 + m.abilities.Count + m.loot.Count + m.name.Length / 4).Take(24)) c.killsByType[md.id] = 1 + md.level % 6;
            foreach (var md in db.monsters.Values.OrderByDescending(m => m.name.Length).Take(6)) c.killsByType[md.id] = 4;
            if (db.monsters.ContainsKey("piaskun")) c.killsByType["piaskun"] = 3;
            for (int so = 0; so < Game.BestiarySorts.Length; so++) { int s0 = so; Frame(tag + "Bestiariusz/sort " + so, () => { root.panel = Panel.Bestiary; Set("bestSort", s0); Set("bestSel", null); }); }
            foreach (var mid in c.killsByType.Keys.ToList()) { var m0 = mid; Frame(tag + "Bestiariusz/" + mid, () => { root.panel = Panel.Bestiary; Set("bestSel", m0); }); }
            Frame(tag + "Bestiariusz/szukaj", () => { root.panel = Panel.Bestiary; Set("bestSearch", "zzz"); });
            Set("bestSearch", ""); Set("bestSort", 0);
            // kalendarz: każdy miesiąc i każde święto (najdłuższe nazwy i opisy), także przyszły rok
            Frame(tag + "Kalendarz", () => { root.panel = Panel.Calendar; Set("calMonth", -1); Set("calYearOffset", 0); Set("calSel", null); });
            for (int mo = 0; mo < Calendar.Months.Length; mo++) { int m0 = mo; Frame(tag + "Kalendarz/miesiąc " + mo, () => { root.panel = Panel.Calendar; Set("calMonth", m0); Set("calYearOffset", 1); }); }
            foreach (var fe in db.festivals) { var f0 = fe; Frame(tag + "Kalendarz/" + f0.id, () => { root.panel = Panel.Calendar; Set("calSel", f0.id); Set("calMonth", System.Math.Max(0, f0.month)); Set("calYearOffset", 0); }); }
            Set("calMonth", -1);
            // Amfiteatr (część 79): okno zapisów – każda walka, rada po porażce, powtórki po tytule, wygrana do odebrania,
            // zawody festiwalowe w festiwal i poza nim; pasek walki i zawodów u góry ekranu
            {
                string backLoc = game.state.location;
                int backStart = game.state.time.dayOfYearStart;
                game.EnterLocation(Game.ArenaLocation, "start");
                game.state.arena = new ArenaState { beaten = 4, wins = 6, defeats = 3 };
                game.state.arena.losses["5"] = 2; game.state.arena.losses["3"] = 1;
                for (int n = 1; n <= Game.ArenaTiers.Length; n++) { int n0 = n; Frame(tag + "Amfiteatr/walka " + n, () => { root.panel = Panel.Arena; Set("arenaSel", n0); Set("arenaFestivalTab", false); }); }
                game.state.arena.beaten = Game.ArenaTiers.Length; game.state.arena.championDay = 1; game.state.pc.gold = 3;
                for (int n = 1; n <= Game.ArenaTiers.Length; n += 3) { int n0 = n; Frame(tag + "Amfiteatr/mistrz/walka " + n, () => { root.panel = Panel.Arena; Set("arenaSel", n0); }); }
                game.state.arena.pendingGold = 16800; game.state.arena.pendingXp = 51200; game.state.arena.pendingPrize = "festival_flame_crystal";
                Frame(tag + "Amfiteatr/wygrana do odebrania", () => { root.panel = Panel.Arena; Set("arenaSel", 10); });
                Frame(tag + "Amfiteatr/zawody – wygrana do odebrania", () => { root.panel = Panel.Arena; Set("arenaFestivalTab", true); });
                game.state.arena.pendingGold = 0; game.state.arena.pendingXp = 0; game.state.arena.pendingPrize = null;
                Frame(tag + "Amfiteatr/zawody poza festiwalem", () => { root.panel = Panel.Arena; Set("arenaFestivalTab", true); });
                game.state.time.dayOfYearStart = 6 * Calendar.DaysPerMonth + 2 - 1 - game.state.time.day;
                game.state.pc.gold = 5000;
                Frame(tag + "Amfiteatr/zawody na festiwalu", () => { root.panel = Panel.Arena; Set("arenaFestivalTab", true); });
                game.state.arena.festivalYear["tourney"] = Calendar.Year(game.state.time);
                Frame(tag + "Amfiteatr/zawody – po starcie", () => { root.panel = Panel.Arena; Set("arenaFestivalTab", true); });
                game.state.arena.beaten = 9; game.state.arena.championDay = -1;
                game.state.pc.hp = game.stats.MaxHp;
                if (game.ArenaStartTier(10))
                {
                    Frame(tag + "Amfiteatr/walka – pasek", () => root.panel = Panel.None);
                    if (!GUI.Records.Any(r => r.text != null && r.text.Contains("Walka 10/10"))) { Console.WriteLine($"[{tag}Amfiteatr] brak paska walki"); exceptions++; }
                    foreach (var f in game.level.actors.OfType<MonsterActor>().Where(m => m.arena).ToList()) f.dead = true;
                    game.state.arena.bout = null;
                }
                else { Console.WriteLine($"[{tag}Amfiteatr] walka się nie zaczęła"); exceptions++; }
                game.state.pc.hp = game.stats.MaxHp;
                if (game.ArenaStartContest("magic"))
                {
                    Frame(tag + "Amfiteatr/Próba Żywiołów – pasek", () => root.panel = Panel.None);
                    foreach (var f in game.level.actors.OfType<MonsterActor>().Where(m => m.arena).ToList()) f.dead = true;
                    game.state.arena.bout = null;
                }
                else { Console.WriteLine($"[{tag}Amfiteatr] Próba Żywiołów się nie zaczęła"); exceptions++; }
                game.state.arena = null;
                game.state.time.dayOfYearStart = backStart;
                root.panel = Panel.None;
                game.EnterLocation(backLoc, "edge");
            }
            foreach (var st in new[] { "alchemy", "forge", "cooking" }) Frame(tag + "Rzemiosło/" + st, () => { root.panel = Panel.Craft; root.craftStation = st; });
            // nieznane receptury kuźni z podpowiedzią „Gdzie poznać” (na końcu listy)
            Frame(tag + "Rzemiosło/forge – nieznane receptury", () => { root.panel = Panel.Craft; root.craftStation = "forge"; Set("forgeTab", 0); Set("smithService", false); Set("craftScroll", new Vector2(0, 5000)); foreach (var fh in new[] { "forgehint_born", "forgehint_sun", "forgehint_runes" }) game.state.vars[fh] = 1; });
            Set("craftScroll", Vector2.zero);
            // kuźnia: naprawa, ulepszanie, runy (samodzielnie i u kowala), zestaw naprawczy
            c.equip.TryGetValue("cloak", out var oldCloak);
            var shroud = new ItemStack("dreamers_shroud");
            c.equip["cloak"] = shroud;
            var forgeList = typeof(GameRoot).GetMethod("GearList", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!((List<ItemStack>)forgeList.Invoke(root, null)).Contains(shroud))
            {
                Console.WriteLine("[kuźnia] brak założonego Całunu Śniących na liście sprzętu");
                exceptions++;
            }
            if (oldCloak != null) c.equip["cloak"] = oldCloak;
            else c.equip.Remove("cloak");
            game.AddItem("rune_ember", 1, false); game.AddItem("rune_guard", 2, false); game.AddItem("repair_kit", 2, false);
            game.WearSlot("weapon", 60); game.WearSlot("body", 200);
            for (int t = 1; t <= 3; t++) foreach (bool svc in new[] { false, true })
            {
                int tt = t; bool sv = svc;
                Frame(tag + "Kuźnia/" + t + (svc ? "/kowal" : ""), () => { root.panel = Panel.Craft; root.craftStation = "forge"; Set("forgeTab", tt); Set("smithService", sv); Set("smithName", "Born Żelazobrody"); Set("runeSel", tt == 3 ? "rune_ember" : null); });
            }
            Frame(tag + "Kuźnia/zestaw", () => { root.panel = Panel.Craft; root.craftStation = "forge"; Set("forgeTab", 1); Set("smithService", false); Set("repairMode", "kit"); });
            Set("smithService", false); Set("forgeTab", 0);
            Frame(tag + "Odpoczynek", () => root.panel = Panel.Rest);
            // odpoczynek zablokowany przez wroga o najdłuższej nazwie – powód w oknie zawija się w dwa wiersze
            {
                var longest = db.monsters.Values.Where(m => !m.tags.Contains("static")).OrderByDescending(m => m.name.Length).First();
                P2? sp = null; var pp = game.player.Pos;
                for (int dx = -3; dx <= 3 && sp == null; dx++) for (int dy = -3; dy <= 3; dy++) { var q = new P2(pp.x + dx, pp.y + dy); if (P2.Cheb(q, pp) >= 2 && game.level.map.In(q) && !game.level.Blocked(q.x, q.y) && game.level.ActorAt(q.x, q.y) == null && Fov.LineOfSight(game.level, pp, q)) { sp = q; break; } }
                if (sp != null)
                {
                    var foe = game.SpawnMonster(longest.id, sp.Value.x, sp.Value.y, true);
                    game.UpdateVisibility();
                    if (game.CanRest(out var restWhy)) Console.WriteLine("UWAGA: odpoczynek nie jest zablokowany w scenariuszu z wrogiem"); else if (tag.Length < 12) Console.WriteLine("  odpoczynek zablokowany: " + restWhy);
                    Frame(tag + "Odpoczynek/wróg", () => root.panel = Panel.Rest);
                    foe.dead = true; game.level.actors.Remove(foe); game.UpdateVisibility();
                }
                else Console.WriteLine("UWAGA: brak miejsca na wroga w scenariuszu odpoczynku");
            }
            Frame(tag + "Pomoc", () => root.panel = Panel.Help);
            for (int t = 0; t < 3; t++) { int tt = t; Frame(tag + "Pomoc/" + t, () => { root.panel = Panel.Help; Set("helpTab", tt); }); }
            // Pomoc → Stany: każdy wpis (także działający teraz, z wysokim stopniem mocy), filtry, puste wyszukiwanie
            game.AddStatus(game.player, "poison", 30, 7); game.AddStatus(game.player, "focused", 200);
            foreach (var sd0 in game.StatusCodexList(0, "")) { var sid = sd0.id; Frame(tag + "Pomoc/Stany/" + sid, () => { root.panel = Panel.Help; Set("helpTab", GameRoot.HelpTabStatuses); Set("codexSel", sid); Set("codexSearch", ""); Set("codexFilter", 0); }); }
            for (int fl = 1; fl < Game.StatusCodexFilters.Length; fl++) { int f0 = fl; Frame(tag + "Pomoc/Stany/filtr " + fl, () => { root.panel = Panel.Help; Set("helpTab", GameRoot.HelpTabStatuses); Set("codexFilter", f0); }); }
            Frame(tag + "Pomoc/Stany/szukaj", () => { root.panel = Panel.Help; Set("helpTab", GameRoot.HelpTabStatuses); Set("codexFilter", 0); Set("codexSearch", "zzz"); });
            Set("codexSearch", "");
            game.RemoveStatus(game.player, "poison"); game.RemoveStatus(game.player, "focused");
            Frame(tag + "Opcje", () => root.panel = Panel.Options);
            Frame(tag + "Pauza", () => root.panel = Panel.Pause);
            SaveLoadLayoutChecks(tag, sw);
            Frame(tag + "Kontrakty", () => root.panel = Panel.Contracts);
            Frame(tag + "Kontrakty/przyjęty w dzienniku", () => { var cl = game.BoardContracts(game.state.location); var cc = cl.FirstOrDefault(x => x.hint != null && !x.accepted); if (cc != null) game.AcceptContract(cc); root.panel = Panel.Journal; Set("journalTab", 1); });
            int journalDay = game.state.time.day;
            game.state.time.day = Calendar.DaysPerYear + 1;
            var closedContracts = new[] {
                new ContractState { title = "Dostawa po terminie", accepted = true, done = true, endDay = game.state.time.day, outcome = ContractOutcome.Expired },
                new ContractState { title = "Rozliczone polowanie", accepted = true, done = true, endDay = 1, outcome = ContractOutcome.Completed },
                new ContractState { title = "Polowanie sprzed ponad roku", accepted = true, done = true, endDay = 0, outcome = ContractOutcome.Completed }
            };
            Frame(tag + "Kontrakty/zakończone w dzienniku", () => { game.state.contracts.AddRange(closedContracts); root.panel = Panel.Journal; Set("journalTab", 1); Set("showDoneContracts", true); });
            if (!GUI.Records.Any(rec => rec.text.Contains("<b>Dostawa po terminie</b>") && rec.text.Contains(UIStyle.Col("  (wygasł)", UIStyle.bad))) ||
                !GUI.Records.Any(rec => rec.text.Contains("<b>Rozliczone polowanie</b>") && rec.text.Contains(UIStyle.Col("  (zakończony)", UIStyle.good))))
            { Console.WriteLine($"[{tag}Kontrakty] błędne oznaczenia wyniku w dzienniku"); exceptions++; }
            if (GUI.Records.Any(rec => rec.text.Contains("<b>Polowanie sprzed ponad roku</b>")))
            { Console.WriteLine($"[{tag}Kontrakty] dziennik pokazuje kontrakt starszy niż rok"); exceptions++; }
            foreach (var contract in closedContracts) game.state.contracts.Remove(contract);
            game.state.time.day = journalDay;
            Set("showDoneContracts", false);
            Frame(tag + "Trening", () => root.panel = Panel.Train);
            Frame(tag + "Proroctwo", () => root.panel = Panel.Prophecy);
            Frame(tag + "Śmierć", () => root.panel = Panel.Death);

            // stolica: sklepy, ołtarz, dialog, mapa
            foreach (var locId in new[] { "marwen", "ligort", "przylesie", "graven" })
            {
                if (!db.locations.ContainsKey(locId)) continue;
                try { game.EnterLocation(locId, "edge"); } catch (Exception e) { Console.WriteLine("EnterLocation " + locId + ": " + e.Message); continue; }
                foreach (var a in game.level.actors) if (a is MonsterActor) a.dead = true;
                Frame(tag + locId + "/HUD", () => root.panel = Panel.None);
                Frame(tag + locId + "/Mapa lokacji", () => { root.panel = Panel.Map; Set("mapTab", 0); });
                // cała osada odkryta: długie nazwy (karczma „Pod Wesołym Niedźwiedziem”) na liście miejsc
                for (int ei = 0; ei < game.level.map.explored.Length; ei++) game.level.map.explored[ei] = true;
                { int li = game.level.labels.FindIndex(l => l.text.StartsWith("Karczma")); if (li >= 0) { var lb = game.level.labels[li]; lb.text = "Karczma „Pod Wesołym Niedźwiedziem”"; game.level.labels[li] = lb; } }
                Frame(tag + locId + "/Mapa lokacji (odkryta)", () => { root.panel = Panel.Map; Set("mapTab", 0); });
                if (locId == "graven" && new[] { "Karczma „Pod Wesołym Niedźwiedziem”", "Kramy kupca" }
                    .Any(name => !GUI.Records.Any(r => r.kind == "label" && r.text == name)))
                { Console.WriteLine($"[{tag}Mapa Graven] brakuje podpisu karczmy lub kramów na mapie"); exceptions++; }
                // menu pod PPM: studnia, cudzy schowek, budynek z długą nazwą
                var openMenu = typeof(GameRoot).GetMethod("OpenTileMenu", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (openMenu != null)
                {
                    foreach (var o in new[] { game.level.objects.FirstOrDefault(x => x.kind == "well"), game.level.objects.FirstOrDefault(x => game.IsOwnedContainer(x) && x.locked), game.level.objects.FirstOrDefault(x => game.IsOwnedContainer(x) && !x.locked) })
                    {
                        if (o == null) continue;
                        var oo = o;
                        Frame(tag + locId + "/Menu PPM " + (o.name ?? o.kind), () => { root.panel = Panel.None; Set("ctx", null); openMenu.Invoke(root, new object[] { new P2(oo.x, oo.y) }); });
                    }
                    // smaczki otoczenia: manekin, fontanna, woda, koksownik, palenisko, ława, stóg, pomnik
                    {
                        // dla każdego rodzaju – pole najbliżej postaci (środek ekranu, menu nie wpada na HUD)
                        var mm = game.level.map; var bestF = new Dictionary<string, P2>();
                        for (int y = 0; y < mm.h; y++) for (int x = 0; x < mm.w; x++)
                        {
                            string key = mm.HasF(x, y) ? mm.FId(x, y) : mm.G(x, y).water ? "woda:" + mm.G(x, y).id : null;
                            if (key == null || game.level.ObjectAt(x, y) != null || game.FeatureActions(new P2(x, y)).Count == 0) continue;
                            var cand = new P2(x, y);
                            if (!bestF.TryGetValue(key, out var cur) || P2.Cheb(cand, game.player.Pos) < P2.Cheb(cur, game.player.Pos)) bestF[key] = cand;
                        }
                        foreach (var kv in bestF)
                        {
                            var fp = kv.Value;
                            Frame(tag + locId + "/Menu PPM " + kv.Key, () =>
                            {
                                root.panel = Panel.None; Set("ctx", null); openMenu.Invoke(root, new object[] { fp });
                                var cm = Fld("ctx").GetValue(root);   // menu na środku ekranu (kursor w audycie stoi poza ekranem – menu wpadałoby na HUD)
                                cm?.GetType().GetField("pos").SetValue(cm, new Vector2(sw / 2f, sh / 2f));
                            });
                        }
                    }
                    // wykryta pułapka obok gracza (część 25): menu z rozbrojeniem i dymkiem zagrożenia
                    if (locId == "przylesie")
                        foreach (var tk in new[] { "lightning", "gas", "acid" })
                        {
                            var tp = game.FreeSpotNear(new P2(game.player.x + 1, game.player.y));
                            if (game.level.ObjectAt(tp.x, tp.y) != null) continue;
                            var trap = game.level.AddObject("trap", tp.x, tp.y, "trap_" + tk, false, false); trap.data = tk; trap.open = true;
                            Frame(tag + locId + "/Menu PPM pułapka " + tk, () => { root.panel = Panel.None; Set("ctx", null); openMenu.Invoke(root, new object[] { new P2(trap.x, trap.y) }); });
                            game.level.objects.Remove(trap);
                        }
                    Set("ctx", null);
                }
                foreach (var n in game.level.actors.OfType<NpcActor>().Where(n => !string.IsNullOrEmpty(n.shop)).GroupBy(n => n.shop).Select(g => g.First()))
                {
                    var nn = n;
                    Frame(tag + locId + "/Sklep " + n.shop, () => { root.panel = Panel.Shop; root.shopId = nn.shop; root.shopNpc = nn; });
                    Frame(tag + locId + "/Sklep wszystko " + n.shop, () => { root.panel = Panel.Shop; root.shopId = nn.shop; root.shopNpc = nn; Set("shopShowAll", true); });
                    var stk = c.inventory.Where(x => x.count > 1).OrderByDescending(x => db.Item(x.id).name.Length).FirstOrDefault();
                    if (stk != null) Frame(tag + locId + "/Sklep ilość " + n.shop, () => { root.panel = Panel.Shop; root.shopId = nn.shop; root.shopNpc = nn; Set("qtyMode", "sell"); Set("qtyStack", stk); Set("qtyMax", stk.count); Set("qtyVal", 1); });
                    var expensive = c.inventory.FirstOrDefault(x => x.count == 1 && game.ShopBuys(n.shop, db.Item(x.id)) && game.SellPrice(n.shop, x) > 1);
                    if (expensive != null)
                    {
                        var wallet = game.Loc(game.state.location).shopGold;
                        int gold = wallet[n.shop];
                        wallet[n.shop] = 1;
                        Frame(tag + locId + "/Sklep niższa kwota " + n.shop, () => { root.panel = Panel.Shop; root.shopId = nn.shop; root.shopNpc = nn; Set("qtyMode", "sell"); Set("qtyStack", expensive); Set("qtyMax", 1); Set("qtyVal", 1); });
                        wallet[n.shop] = gold;
                    }
                    Set("qtyMode", null); Set("shopShowAll", false);
                }
                var npc = game.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "priest") ?? game.level.actors.OfType<NpcActor>().FirstOrDefault();
                if (npc != null) Frame(tag + locId + "/Dialog " + npc.name, () => { game.StartDialogue(npc); root.panel = Panel.Dialogue; });
                if (game.dialogue != null) game.EndDialogue();
                var victim = game.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "villager");
                if (victim != null)
                {
                    Frame(tag + locId + "/Zatrzymanie", () => { game.Caught(victim, "kradzież kieszonkowa", 37, new List<ItemStack> { new ItemStack("silver_ring") }, victim); root.panel = Panel.Arrest; });
                    Frame(tag + locId + "/Zatrzymanie po wykręcaniu", () => { if (game.arrest != null) game.arrest.talkTried = true; root.panel = Panel.Arrest; });
                    game.arrest = null;
                }
                var guardW = game.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "guard" && !n.dead);
                var kingdomW = root.db.Location(locId)?.kingdom;
                if (guardW != null && kingdomW != null)
                {
                    var posW = game.player.Pos;
                    Frame(tag + locId + "/Zatrzymanie z listu gończego", () => { game.SetVar("wanted_" + kingdomW, 90); var sp = game.FreeSpotNear(guardW.Pos); game.player.x = sp.x; game.player.y = sp.y; game.CheckWantedGuards(); root.panel = Panel.Arrest; });
                    game.arrest = null; game.SetVar("wanted_" + kingdomW, 0); game.player.x = posW.x; game.player.y = posW.y;
                }
                var altar = game.level.objects.FirstOrDefault(o => o.kind == "altar");
                if (altar != null) Frame(tag + locId + "/Ołtarz", () => { game.pendingAltar = altar; root.panel = Panel.Altar; });
                // ołtarz własnego boga w świątyni z pokutą (Dług, Woń grobu, utracone Znamię)
                var own = game.level.objects.FirstOrDefault(o => o.kind == "altar" && o.data == game.state.pc.god);
                if (own != null)
                    Frame(tag + locId + "/Ołtarz – pokuta", () => { if (tag.Length < 12) Console.WriteLine("  pokuta w " + locId + ": " + (game.PenanceBlocker(own) ?? "dostępna")); game.SetVar("kainer_debt", 4); game.SetVar("mark_lost", 1); game.state.pc.faith = 12; game.pendingAltar = own; root.panel = Panel.Altar; });
                game.SetVar("kainer_debt", 0); game.SetVar("mark_lost", 0);
                // ołtarz Kainera: zwykły, z wyborem daru, po przyjęciu daru
                {
                    var ka = new MapObject { id = 99999, kind = "altar", data = "kainer", name = "Ołtarz Kainera", x = game.player.x, y = game.player.y };
                    Frame(tag + locId + "/Ołtarz Kainera", () => { game.SetVar("kainer_debt", 2); game.pendingAltar = ka; Set("kainerGiftPick", false); root.panel = Panel.KainerAltar; });
                    Frame(tag + locId + "/Ołtarz Kainera – dary", () => { game.pendingAltar = ka; Set("kainerGiftPick", true); root.panel = Panel.KainerAltar; });
                    Frame(tag + locId + "/Ołtarz Kainera – po darze", () => { ka.open = true; game.pendingAltar = ka; Set("kainerGiftPick", false); root.panel = Panel.KainerAltar; });
                    game.SetVar("kainer_debt", 0); Set("kainerGiftPick", false);
                }
                // mapa świata z zaplanowaną podróżą (z wnętrza lokacji)
                var dest = db.locations.Values.Where(l => l.id != locId).OrderByDescending(l => l.name.Length).First();
                game.Loc(dest.id).discovered = true;
                foreach (var l in db.locations.Values) game.Loc(l.id).discovered = true;
                Frame(tag + locId + "/Mapa świata", () => { root.panel = Panel.Map; Set("mapTab", 1); root.selectedNode = null; root.plan = null; });
                Frame(tag + locId + "/Mapa świata+plan", () => { root.panel = Panel.Map; Set("mapTab", 1); root.selectedNode = dest.id; root.RecalcPlan(); });
                // przybliżenie: wszystkie nazwy, sieć dróg i trasa przycinane do widoku
                Frame(tag + locId + "/Mapa świata ×4", () => { root.panel = Panel.Map; Set("mapTab", 1); Set("worldZoom", 4f); var l0 = root.db.Location(locId); Set("worldCenter", new Vector2(l0.x, l0.y)); root.selectedNode = dest.id; root.RecalcPlan(); });
                Set("worldZoom", 1f);
            }
            // mapa świata (tryb world)
            game.LeaveToWorld();
            root.selectedNode = null; root.plan = null;
            Frame(tag + "Świat/HUD", () => root.panel = Panel.None);
            var far = db.locations.Values.OrderByDescending(l => l.name.Length).First(l => l.id != game.state.worldNode);
            Frame(tag + "Świat/plan", () => { root.panel = Panel.None; root.selectedNode = far.id; root.RecalcPlan(); });
            Frame(tag + "Świat/zakładka mapy", () => { root.panel = Panel.Map; Set("mapTab", 1); });
            // w trakcie podróży: przyciski przybliżenia przy prawej krawędzi ekranu
            {
                var nb = db.routes.FirstOrDefault(r0 => r0.a == game.state.worldNode || r0.b == game.state.worldNode);
                if (nb != null)
                {
                    root.selectedNode = nb.a == game.state.worldNode ? nb.b : nb.a; root.RecalcPlan();
                    if (root.plan != null && root.plan.error == null && game.StartTravel(root.plan))
                    {
                        Frame(tag + "Świat/podróż", () => root.panel = Panel.None);
                        var plus = GUI.Records.LastOrDefault(r0 => r0.kind == "button" && r0.text == "+" && r0.where.Contains("DrawWorldHud"));
                        if (plus == null || plus.rect.x < root.VW - 60) { Console.WriteLine($"[{tag}Świat/podróż] przyciski przybliżenia nie przy krawędzi (x={(plus == null ? -1 : plus.rect.x)})"); exceptions++; }
                        game.CancelTravel();
                    }
                }
                root.selectedNode = null; root.plan = null;
            }
            // menu główne i tworzenie postaci
            root.screen = Screen2.Menu;
            Frame(tag + "Menu", null, drawMainMenu);
            root.screen = Screen2.Create;
            Frame(tag + "Tworzenie", () => Set("cc", new Game.NewGameOptions { name = "Bożydar", race = "human", profession = "priest", homeland = "ligort", gender = "m", god = "pansus" }), drawCreate);
            // najdłuższe nazwy w wierszach wyglądu (fryzura, zarost, oczy z próbką koloru, znak)
            Frame(tag + "Tworzenie/wygląd", () => Set("cc", new Game.NewGameOptions { name = "Bożydar", race = "dwarf", profession = "priest", homeland = "ligort", gender = "m", god = "pansus", hairStyle = "wild", beard = "braided", eyes = "amber", outfit = "prof" }), drawCreate);
            Frame(tag + "Tworzenie/wygląd kobiety", () => Set("cc", new Game.NewGameOptions { name = "Bożena", race = "drimhar", profession = "wildmage", homeland = "ligort", gender = "f", hairStyle = "bob", eyes = "violet", outfit = "festive" }), drawCreate);
        }

        // ---- powtórzenia: ta sama liczba (ze znakiem, procentem albo dwucyfrowa) dwa razy w jednym dymku
        if (root != null)
        {
            Event.current.mousePosition = new Vector2(-5000, -5000);
            T Call<T>(string m, params object[] a) => (T)typeof(GameRoot).GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(root, a);
            var dump = Environment.GetEnvironmentVariable("TIPS");   // podgląd wybranych dymków: TIPS=torch,iron_skin,dwarf_tough
            if (!string.IsNullOrEmpty(dump))
                foreach (var id in dump.Split(','))
                {
                    if (root.db.items.TryGetValue(id, out var it0)) Console.WriteLine("=== " + id + "\n" + GUIStyle.Strip(Call<string>("ItemTip", it0, 0, null), true));
                    if (root.db.abilities.TryGetValue(id, out var ab0)) Console.WriteLine("=== " + id + "\n" + GUIStyle.Strip(Call<string>("AbilityTip", ab0), true));
                    if (root.db.traits.TryGetValue(id, out var tr0)) Console.WriteLine("=== " + id + "\n" + GUIStyle.Strip(Call<string>("TraitTip", tr0, "cecha", 1), true));
                }
            foreach (var td in root.db.traits.Values) CheckDup("cecha " + td.id, td.desc, Call<string>("TraitTip", td, "cecha", 1));
            foreach (var ab in root.db.abilities.Values) CheckDup("zdolność " + ab.id, ab.desc, Call<string>("AbilityTip", ab));
            foreach (var it in root.db.items.Values.Where(x => x.id != "gold")) CheckDup("przedmiot " + it.id, it.desc ?? "", Call<string>("ItemTip", it, 0, null));
            foreach (var sd in root.db.statuses.Values) CheckDup("status " + sd.id, sd.desc, sd.desc + "\n" + Call<string>("StatusEffectText", sd, 1, 1f));
            if (!Call<string>("ItemTip", root.db.Item("echo_past"), 2, null).Contains("195 PD")
                || !Call<string>("ItemTip", root.db.Item("flash_bomb"), 2, null).Contains("6–12"))
            { Console.WriteLine("[Jakość alchemii] dymek nie pokazuje PD lub obrażeń poprawionych jakością"); exceptions++; }
            foreach (var g in root.db.gods.Values) CheckDup("modlitwa " + g.id, g.desc, Call<string>("PrayTip", g, 0));
            // ekran tworzenia postaci: opis rasy / profesji / ojczyzny vs wyliczone cechy i zdolności
            var cc = new Game.NewGameOptions { name = "Test", homeland = "ligort", god = "pansus", gender = "m" };
            Set("cc", cc);
            foreach (var race in root.db.races.Keys)
                foreach (var prof in root.db.professions.Keys)
                {
                    cc.race = race; cc.profession = prof;
                    string all = Call<string>("CreateDesc");
                    CheckDup("tworzenie " + race + " – rasa", root.db.races[race].desc, all);
                    CheckDup("tworzenie " + race + "/" + prof + " – profesja", root.db.professions[prof].desc, all);
                }
            Console.WriteLine($"powtórzeń w dymkach: {dupCount}");
        }

        // muzyka: pula utworów – zmiana miejsca zmienia utwór, po ok. 2 minutach następny albo chwila ciszy
        {
            var am = new AudioManager(new GameObject("t"));
            Time.unscaledTime = 0;
            string[] pool = { "village_dwarf", "village_dwarf", "village", "village_calm" };
            am.SetMusicPool("settle@durvan", pool, 0, true);
            string first = am.CurrentMusic;
            am.SetMusicPool("settle@durvan", pool, 2, true);
            bool keep = am.CurrentMusic == first;
            am.SetMusicPool("settle@kazalfell", pool, 1, true);
            keep &= am.CurrentMusic != first;   // sąsiednia osada z tym samym utworem w puli – i tak inny utwór
            string before = am.CurrentMusic;
            am.SetMusicPool("settle@hondfell", pool, 2, true);
            bool change = am.CurrentMusic != null && am.CurrentMusic != before;
            string beforeRest = am.CurrentMusic;
            Time.unscaledTime = AudioManager.MinPlay + 1; UnityEngine.Random.value = 0f; am.Tick(0.1f);
            bool rest = am.CurrentMusic == null;
            Time.unscaledTime += 61; am.Tick(0.1f);
            bool next = am.CurrentMusic != null && am.CurrentMusic != beforeRest;   // po ciszy inny utwór niż przed nią
            Time.unscaledTime += AudioManager.MinPlay + 1; UnityEngine.Random.value = 0.9f; am.Tick(0.1f);
            bool noRest = am.CurrentMusic != null;
            am.SetMusicPool("combat", new[] { "combat", "combat_2" }, 0, false);
            Time.unscaledTime += AudioManager.MinPlay + 1; UnityEngine.Random.value = 0f; am.Tick(0.1f);
            bool combatNoRest = am.CurrentMusic == "combat_2";
            Console.WriteLine($"muzyka: ten sam klucz {(keep ? "OK" : "BŁĄD")}, nowe miejsce {(change ? "OK" : "BŁĄD")}, cisza {(rest ? "OK" : "BŁĄD")}, następny {(next ? "OK" : "BŁĄD")}, bez ciszy {(noRest ? "OK" : "BŁĄD")}, walka bez przerw {(combatNoRest ? "OK" : "BŁĄD")}");
            if (!(keep && change && rest && next && noRest && combatNoRest)) exceptions++;
            // każdy utwór z pul ma plik
            var musDir = Path.Combine(FindDir("Assets/Resources/Arthalion/Audio/music"));
            var src = File.ReadAllText(Path.Combine(FindDir("Assets/Arthalion/Scripts/Game"), "UIAudio.cs"));
            var missing = System.Text.RegularExpressions.Regex.Matches(src, "\"((?:village|city|wild|travel|dungeon|combat|menu|death)[a-z_]*)\"").Cast<System.Text.RegularExpressions.Match>()
                .Select(m => m.Groups[1].Value).Distinct().Where(n => !File.Exists(Path.Combine(musDir, n + ".ogg"))).ToList();
            Console.WriteLine("muzyka: brak plików " + (missing.Count == 0 ? "– żadnego" : string.Join(", ", missing)));
            if (missing.Count > 0) exceptions++;
        }

        TravelPlanChecks();

        foreach (var g in issues.Values.OrderBy(i => i.where))
            Console.WriteLine($"{g.where,-48} [{g.kind}] {g.info} ×{g.count}  «{Trunc(g.text, 70)}»  ({g.scenario})");
        Console.WriteLine($"\nsprawdzonych napisów: {analyzed}, najciaśniejszy: {worstRatio:0.00} ({worstTxt})");
        Console.WriteLine($"{issues.Count} miejsc z przyciętym tekstem, {exceptions} wyjątków.");
        return 0;
    }

    static void SaveLoadLayoutChecks(string tag, int screenWidth)
    {
        const string title = "Atrament Świetlny – podziemia Słonogrodu";
        const string details = "Łowca Smoków · poz. 30 · Zatopione doki Słonogrodu · 11 Kłośnia 1046 r. III Ery";
        const string date = "18.11.2026 00:07";
        string auditDataPath = Application.persistentDataPath;
        float originalScale = root.guiScale;
        var temp = Directory.CreateTempSubdirectory("arthalion-saveload-audit-");
        try
        {
            Application.persistentDataPath = temp.FullName;
            Directory.CreateDirectory(GameRoot.SaveDir);
            File.WriteAllText(GameRoot.SlotPath("audit"), "{}");
            File.WriteAllText(GameRoot.MetaPath("audit"),
                $"title={title}\nmeta={details}\nsaved={new DateTime(2026, 11, 18, 0, 7, 0).Ticks}\nkind=manual\n");
            Set("saveCache", null);
            foreach (int width in new[] { 900, 600 })
            {
                root.guiScale = screenWidth / (float)width;
                Frame(tag + "Wczytywanie / " + width, () => root.panel = Panel.SaveLoad);
                var name = GUI.Records.FirstOrDefault(r => r.text.Contains(title));
                var info = GUI.Records.FirstOrDefault(r => r.text.Contains(details));
                var buttons = GUI.Records.Where(r => r.inScroll && r.kind == "button").ToArray();
                if (name == null || info == null || !info.text.Contains(date) || buttons.Length != 3
                    || name.rect.Overlaps(info.rect)
                    || buttons.Any(b => b.rect.Overlaps(name.rect) || b.rect.Overlaps(info.rect))
                    || new[] { name, info }.Any(r => !r.style.wordWrap || r.style.CalcHeight(new GUIContent(r.text), r.rect.width) > r.rect.height))
                    throw new InvalidOperationException($"Długi zapis nie mieści się w oknie wczytywania przy szerokości {width}.");
            }
        }
        finally
        {
            root.guiScale = originalScale;
            Application.persistentDataPath = auditDataPath;
            Set("saveCache", null);
            temp.Delete(recursive: true);
        }
    }

    static void TravelPlanChecks()
    {
        string auditDataPath = Application.persistentDataPath;
        var temp = Directory.CreateTempSubdirectory("arthalion-travel-audit-");
        try
        {
            Application.persistentDataPath = temp.FullName;
            var traveler = new Game.NewGameOptions { name = "Wędrowiec", seed = 42 };
            root.StartNewGame(traveler);
            root.game.LeaveToWorld();
            root.selectedNode = "elonhall";
            root.RecalcPlan();
            var oldPlan = root.plan;
            if (oldPlan == null || oldPlan.error != null) throw new InvalidOperationException("Brak trasy testowej.");
            root.game.DamagePlayerRaw(root.game.state.pc.hp, "próba");
            if (root.panel != Panel.Death || root.selectedNode != null || root.plan != null || root.planVariants.Count != 0)
                throw new InvalidOperationException("Mapa zachowała plan podróży po śmierci.");

            root.selectedNode = "elonhall";
            root.plan = oldPlan;
            root.planVariants["fast"] = oldPlan;
            root.mapView.ShowPlan(oldPlan);
            traveler.name = "Nowy wędrowiec";
            root.StartNewGame(traveler);
            if (root.game.Traveling || root.selectedNode != null || root.plan != null || root.planVariants.Count != 0)
                throw new InvalidOperationException("Nowa postać odziedziczyła plan podróży.");
            Console.WriteLine("podróż: mapa czyści plan po śmierci i przy tworzeniu postaci");
        }
        finally
        {
            Application.persistentDataPath = auditDataPath;
            temp.Delete(recursive: true);
        }
    }

    static int dupCount;
    static readonly System.Text.RegularExpressions.Regex NumRx = new System.Text.RegularExpressions.Regex(@"(?<![\w.,])([+−-]?)(\d+(?:[.,]\d+)?)(\s?%)?");
    // liczba z opisu (obrazu) powtórzona w wyliczonej części dymku – ta sama informacja dwa razy
    static void CheckDup(string what, string desc, string tip)
    {
        if (string.IsNullOrEmpty(tip) || string.IsNullOrEmpty(desc)) return;
        string plain = GUIStyle.Strip(tip, true), pdesc = GUIStyle.Strip(desc, true);
        int at = plain.IndexOf(pdesc, StringComparison.Ordinal);
        string rest = at >= 0 ? plain.Remove(at, pdesc.Length) : plain;
        var a = Nums(pdesc); var b = Nums(rest);
        var d = a.Where(b.Contains).ToList();
        // „u ciebie” takie samo jak bazowe
        var m = System.Text.RegularExpressions.Regex.Match(plain, @"(\d+–\d+)[^\n(]*\(u ciebie (\d+–\d+)");
        if (m.Success && m.Groups[1].Value == m.Groups[2].Value) d.Add("u ciebie = bazowe");
        if (d.Count == 0) return;
        dupCount++;
        Console.WriteLine($"[powtórzenie] {what}: {string.Join(", ", d)}  «{Trunc(plain, 260)}»");
    }
    static HashSet<string> Nums(string s)
    {
        var r = new HashSet<string>();
        foreach (System.Text.RegularExpressions.Match m in NumRx.Matches(s))
        {
            bool signed = m.Groups[1].Value.Length > 0, pct = m.Groups[3].Success;
            if (!signed && !pct && m.Groups[2].Value.Length < 2 && m.Groups[2].Value != "0") { r.Add(m.Groups[2].Value); continue; }
            r.Add(m.Groups[2].Value + (pct ? "%" : ""));
        }
        return r;
    }

    static string Trunc(string s, int n) { s = s.Replace("\n", "⏎"); return s.Length <= n ? s : s.Substring(0, n) + "…"; }

    static string FindDir(string rel)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var cand = Path.Combine(d.FullName, rel);
            if (Directory.Exists(cand)) return cand;
        }
        return ".";
    }
}
