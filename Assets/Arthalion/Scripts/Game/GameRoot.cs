// Arthalion RPG - główny komponent Unity: start gry, kamera, pętla, sterowanie, przełączanie ekranów.
// Gra uruchamia się automatycznie w każdej scenie (ArthalionBoot). Interfejs rysowany jest w OnGUI (pliki UI*.cs).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class ArthalionBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (GameObject.Find("ArthalionDisableAutoBoot") != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<GameRoot>() != null) return;
            var go = new GameObject("Arthalion");
            go.AddComponent<GameRoot>();
        }
    }

    public enum Screen2 { Menu, Create, Game, GameOver }
    public enum Panel { None, Inventory, Character, Abilities, Journal, Dialogue, Shop, Craft, Rest, Altar, KainerAltar, Contracts, Book, Train, LearnFragment, TravelEvent, Death, Victory, Pause, SaveLoad, Options, Help, Prophecy, Bestiary, Map, Arrest, Storage, Calendar, Arena }

    public partial class GameRoot : MonoBehaviour
    {
        public GameDB db;
        public Game game;
        public Camera cam;
        public AudioManager audioManager;
        public WorldView view;
        public WorldMapView mapView;
        public Screen2 screen = Screen2.Menu;
        public Panel panel = Panel.None;
        public string craftStation = "alchemy";
        public string shopId;
        public NpcActor shopNpc;
        public string targeting;          // id zdolności, "throw:ID" albo "shoot"
        public float zoom = 2f;
        public float mapZoom = 1f;
        public float uiScale = 1f;
        public float mapIconScale = 1f;
        public float mapUnitsPerPixel = 1f;
        public string loadError;
        public string selectedNode;
        public TravelPlan plan;
        public string travelPref = "foot";
        public string routeVariant = "fast";
        public readonly Dictionary<string, TravelPlan> planVariants = new Dictionary<string, TravelPlan>();
        float travelTimer;
        float moveRepeat;
        KeyCode heldKey = KeyCode.None;
        bool heldShift;
        float stepTimer;
        P2? pendingInteract;
        public P2? hoverTile;
        Vector2 mouseScreen;
        public float guiScale = 1;
        public bool showHelp;
        Sprite playerSprite;
        string playerSpriteKey;
        Vector3 camFollow;
        bool camInit;
        bool worldCamInit;          // po wejściu na mapę świata kamera musi przeskoczyć na mapę (leży w 10000,10000)

        static string logPath;
        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            try { File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + type + "] " + msg + "\n" + stack + "\n"); } catch (Exception) { }
        }

        void Awake()
        {
            // błędy i wyjątki trafiają też do pliku: <projekt>/Logs/arthalion_runtime.log (edytor) albo saves/../arthalion_runtime.log (gra)
            try
            {
                logPath = Application.isEditor ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "arthalion_runtime.log") : Path.Combine(Application.persistentDataPath, "arthalion_runtime.log");
                Directory.CreateDirectory(Path.GetDirectoryName(logPath));
                Application.logMessageReceived -= OnLog;
                Application.logMessageReceived += OnLog;
            }
            catch (Exception) { }
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            ApplyFullscreenPreference();
            LoadDB();
            SetupCamera();
            audioManager = new AudioManager(gameObject);
            game = new Game(db);
            view = new WorldView(this);
            mapView = new WorldMapView(this);
            view.go.SetActive(false);
            mapView.go.SetActive(false);
            uiScale = PlayerPrefs.GetFloat("arth_ui", 1f);
            zoom = Mathf.Clamp(Mathf.Round(PlayerPrefs.GetFloat("arth_zoom", 2f)), 1f, 4f);
            HookGame();
        }

        // Unity zapamiętuje tryb okna w rejestrze (kopie testowe uruchamiane w oknie nadpisywały go).
        // Domyślnie startujemy na pełnym ekranie, chyba że gracz sam go wyłączył w Ustawieniach.
        // Unity potrafi zignorować SetResolution wywołane w pierwszej klatce, więc sprawdzamy to jeszcze przez kilka klatek.
        int fsFramesLeft = 180;
        static bool WantFullscreen() { return PlayerPrefs.GetInt("arth_fullscreen", 1) == 1; }
        static void ApplyFullscreenPreference()
        {
#if !UNITY_EDITOR
            try
            {
                if (!WantFullscreen()) return;
                var r = UnityEngine.Screen.currentResolution;
                UnityEngine.Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                UnityEngine.Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            catch (Exception) { }
#endif
        }

        void EnsureFullscreen()
        {
#if !UNITY_EDITOR
            if (fsFramesLeft <= 0) return;
            fsFramesLeft--;
            if (fsFramesLeft % 20 == 0 && WantFullscreen() && UnityEngine.Screen.fullScreenMode == FullScreenMode.Windowed) ApplyFullscreenPreference();
#endif
        }

        void LoadDB()
        {
            db = new GameDB();
            var assets = Resources.LoadAll<TextAsset>("Arthalion/Data");
            var files = new List<KeyValuePair<string, string>>();
            foreach (var a in assets) files.Add(new KeyValuePair<string, string>(a.name, a.text));
            files.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key));
            db.Load(files);
            if (files.Count == 0) loadError = "Nie znaleziono plików danych w Resources/Arthalion/Data.";
            var warn = db.Validate();
            foreach (var w in warn) Debug.LogWarning("[Arthalion] " + w);
            if (warn.Count > 0) Debug.Log("[Arthalion] Walidacja danych: " + warn.Count + " uwag (szczegóły powyżej).");
        }

        void SetupCamera()
        {
            foreach (var c in Camera.allCameras) if (c.gameObject.name != "ArthalionCamera") c.gameObject.SetActive(false);
            var cg = new GameObject("ArthalionCamera");
            cg.transform.SetParent(transform, false);
            cam = cg.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.05f);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cg.tag = "MainCamera";
            if (cg.GetComponent<AudioListener>() == null) cg.AddComponent<AudioListener>();
        }

        void HookGame()
        {
            game.OnLevelChanged += () =>
            {
                CloseTransient();
                camInit = false;
                worldCamInit = false;
                if (game.state.mode == "local") { view.Rebuild(); }
                else { view.Rebuild(); mapView.Refresh(); }
                if (game.level != null && !game.level.isEncounter && !game.level.isDeathRealm && !game.gameOver) AutoSave();
            };
            game.OnDialogue += s => { panel = s == null ? (panel == Panel.Dialogue ? Panel.None : panel) : Panel.Dialogue; dialogueScroll = dialogueOptionsScroll = Vector2.zero; };
            game.OnOpenShop += (id, npc) => { if (id == null || !db.shops.ContainsKey(id)) return; shopId = id; shopNpc = npc; panel = Panel.Shop; };
            game.OnOpenScreen += OpenScreen;
            game.OnPlayerDied += () => { ClearTravelPlan(); panel = Panel.Death; targeting = null; };
            game.OnTravelEvent += ev => { if (ev != null) panel = Panel.TravelEvent; else if (panel == Panel.TravelEvent) panel = Panel.None; };
            game.OnGameOver += txt => { screen = Screen2.GameOver; panel = Panel.None; };
        }

        void OpenScreen(string s)
        {
            if (s != null && s.StartsWith("repair:")) { OpenRepairKit(s.Substring(7)); return; }   // spoiwo alchemiczne
            switch (s)
            {
                case "alchemy": craftStation = "alchemy"; panel = Panel.Craft; break;
                case "forge": craftStation = "forge"; smithService = false; forgeTab = 0; panel = Panel.Craft; break;
                case "repair_kit": OpenRepairKit(); break;
                case "arrest": panel = Panel.Arrest; targeting = null; ctx = null; break;
                case "arrest_end": if (panel == Panel.Arrest) panel = Panel.None; break;
                case "cooking": craftStation = "cooking"; panel = Panel.Craft; break;
                case "rest": panel = Panel.Rest; break;
                case "altar": panel = Panel.Altar; break;
                case "kainer_altar": panel = Panel.KainerAltar; break;
                case "contracts": panel = Panel.Contracts; break;
                case "book": panel = Panel.Book; bookScroll = Vector2.zero; break;
                case "train": panel = Panel.Train; break;
                case "learn_fragment": learnFragmentScroll = Vector2.zero; panel = Panel.LearnFragment; break;
                case "victory": panel = Panel.Victory; break;
                case "prophecy": panel = Panel.Prophecy; break;
                case "levelup": levelUpFlash = 4f; break;
                case "target": targeting = "throw:" + game.pendingThrow; if (panel == Panel.Inventory) panel = Panel.None; break;
                case "inn": break;
                case "storage": panel = Panel.Storage; storageScrollA = storageScrollB = Vector2.zero; stQtyStack = null; break;
                case "arena": OpenArena(false); break;
                case "arena_festival": OpenArena(true); break;
            }
        }
        public float levelUpFlash;

        void CloseTransient()
        {
            if (panel == Panel.Shop || panel == Panel.Craft || panel == Panel.Rest || panel == Panel.Altar || panel == Panel.Contracts || panel == Panel.Dialogue || panel == Panel.KainerAltar || panel == Panel.Storage || panel == Panel.Arena) panel = Panel.None;
            targeting = null;
            game.CancelItemThrow();
            pendingInteract = null;
        }

        // ------------------------------------------------------------------ nowa gra / zapis
        public void StartNewGame(Game.NewGameOptions o)
        {
            ClearTravelPlan();
            game = new Game(db);
            HookGame();
            view = view ?? new WorldView(this);
            screen = Screen2.Game;
            panel = Panel.None;
            game.NewGame(o);
            playerSpriteKey = null;
            panel = Panel.Help;
        }

        public static string SaveDir => Path.Combine(Application.persistentDataPath, "saves");
        public static string SlotPath(string slot) => Path.Combine(SaveDir, slot + ".json");

        public void SaveGame(string slot, string title = null)
        {
            try
            {
                Directory.CreateDirectory(SaveDir);
                File.WriteAllText(SlotPath(slot), game.SaveToJson());
                var meta = game.state.pc.name + " · poz. " + game.state.pc.level + " · " + game.LocName(game.state.mode == "world" ? game.state.worldNode : game.state.location) + " · " + Calendar.DateString(game.state.time);
                string kind = slot == "auto" ? "auto" : slot == "quick" ? "quick" : "manual";
                if (string.IsNullOrEmpty(title)) title = ReadSaveMeta(slot)?.title;
                if (string.IsNullOrEmpty(title)) title = kind == "auto" ? "Autozapis" : kind == "quick" ? "Szybki zapis" : game.state.pc.name + " – " + game.LocName(game.state.mode == "world" ? game.state.worldNode : game.state.location);
                File.WriteAllText(MetaPath(slot), SaveMetaText(title, meta, DateTime.Now, kind));
                PlayerPrefs.SetString("arth_slot_" + slot, meta);
                PlayerPrefs.Save();
                if (slot != "auto") game.Msg("Gra zapisana: " + title + ".", MsgType.System);
            }
            catch (Exception e) { game.Msg("Błąd zapisu: " + e.Message, MsgType.System); }
        }

        public bool LoadGame(string slot)
        {
            try
            {
                string p = SlotPath(slot);
                if (!File.Exists(p)) return false;
                ClearTravelPlan();
                game = new Game(db);
                HookGame();
                game.LoadFromJson(File.ReadAllText(p));
                screen = Screen2.Game;
                panel = Panel.None;
                playerSpriteKey = null;
                camInit = false;
                worldCamInit = false;
                view.Rebuild();
                if (game.state.mode == "world") mapView.Refresh();
                return true;
            }
            catch (Exception e) { loadError = "Nie udało się wczytać: " + e.Message; Debug.LogException(e); return false; }
        }

        void AutoSave() { if (!game.state.hardcore || true) SaveGame("auto"); }

        // ------------------------------------------------------------------ sprite gracza z kolorami skóry i włosów
        public Sprite PlayerSprite()
        {
            var c = game.state.pc;
            string name = "pc_" + c.race + "_" + c.profession + "_" + c.gender;
            var look = Looks.ForPlayer(c);
            string key = look.Key;
            if (playerSpriteKey == key && playerSprite != null) return playerSprite;
            playerSpriteKey = key;
            // wygląd z kreatora (fryzura, zarost, oczy, znak) składany z warstw; gdyby ich zabrakło – dawny gotowy obrazek
            playerSprite = LookSprites.Get(look, db);
            if (playerSprite != null) return playerSprite;
            var race = db.races.TryGetValue(c.race, out var r) ? r : null;
            if (race == null || race.skinColors.Count == 0) { playerSprite = SpriteLib.Get("actors", name); return playerSprite; }
            var map = new Dictionary<Color32, Color32>();
            var s0 = SpriteLib.Hex(race.skinColors[0]); var s1 = SpriteLib.Hex(race.skinColors[Mathf.Clamp(c.skin, 0, race.skinColors.Count - 1)]);
            map[s0] = s1; map[SpriteLib.Shade(s0, 0.78f)] = SpriteLib.Shade(s1, 0.78f);
            if (race.hairColors.Count > 0)
            {
                var h0 = SpriteLib.Hex(race.hairColors[0]); var h1 = SpriteLib.Hex(race.hairColors[Mathf.Clamp(c.hair, 0, race.hairColors.Count - 1)]);
                map[h0] = h1; map[SpriteLib.Shade(h0, 0.78f)] = SpriteLib.Shade(h1, 0.78f);
            }
            playerSprite = (c.skin == 0 && c.hair == 0) ? SpriteLib.Get("actors", name) : SpriteLib.Recolor("actors", name, map, c.skin + "_" + c.hair);
            return playerSprite;
        }

        // ------------------------------------------------------------------ pętla
        void Update()
        {
            EnsureFullscreen();
            float dt = Time.deltaTime;
            if (audioManager != null) { UpdateAudioContext(dt); audioManager.Tick(Time.unscaledDeltaTime); }
            if (levelUpFlash > 0) levelUpFlash -= dt;
            if (screen != Screen2.Game || game.state == null) { if (view != null && view.go.activeSelf) view.go.SetActive(false); if (mapView.go.activeSelf) mapView.go.SetActive(false); return; }
            bool world = game.state.mode == "world";
            view.go.SetActive(!world && game.level != null);
            mapView.go.SetActive(world);
            if (world) UpdateWorld(dt);
            else UpdateLocal(dt);
        }

        void LateUpdate()
        {
            if (screen == Screen2.Game && view != null && view.go.activeSelf && game.level != null) view.LateTick();
        }

        void UpdateLocal(float dt)
        {
            if (game.level == null) return;
            view.Tick(dt);
            // kamera: całkowite przybliżenie (ostry pixel-art), płynne podążanie, wstrząs przy trafieniu, przyciąganie do pikseli ekranu
            float z = Mathf.Clamp(Mathf.Round(zoom), 1f, 4f);
            var target = view.PlayerVisualPos();
            if (game.ArenaStationsVisible && game.ArenaBoutNow.started)
            {
                float tiles = Mathf.Min(UnityEngine.Screen.width, UnityEngine.Screen.height) / (18f * SpriteLib.PPU);
                z = Mathf.Min(z, Mathf.Max(1f, Mathf.Floor(tiles)));
                target = WorldView.W(game.ArenaContestCenter) + Vector3.up * 3f;
            }
            cam.orthographicSize = UnityEngine.Screen.height / (2f * SpriteLib.PPU * z);
            if (!camInit || (camFollow - target).sqrMagnitude > 36f) { camFollow = target; camInit = true; }
            else camFollow = Vector3.Lerp(camFollow, target, 1f - Mathf.Exp(-dt * 12f));
            var p = camFollow + view.ShakeOffset;
            float unit = 1f / (SpriteLib.PPU * z);
            cam.transform.position = new Vector3(Mathf.Round(p.x / unit) * unit, Mathf.Round(p.y / unit) * unit, -10);
            // przytrzymany klawisz ruchu
            if (heldKey != KeyCode.None && BlockingPanel() == false)
            {
                moveRepeat -= dt;
                if (moveRepeat <= 0) { DoMoveKey(heldKey, heldShift); moveRepeat = 0.13f; }
            }
            // automatyczna ścieżka
            if (game.autoPath != null && BlockingPanel() == false)
            {
                stepTimer -= dt;
                if (stepTimer <= 0)
                {
                    stepTimer = 0.09f;
                    bool ok = game.StepAutoPath();
                    AfterPlayerAction();
                    TryPendingAction();
                    if ((!ok || game.autoPath == null || game.autoPath.Count == 0) && pendingInteract != null)
                    {
                        if (P2.Cheb(pendingInteract.Value, game.player.Pos) <= 1) { var t = pendingInteract.Value; pendingInteract = null; game.InteractAt(t); AfterPlayerAction(); }
                        else pendingInteract = null;
                    }
                }
            }
            // marsz mógł wyprowadzić z lokacji (krawędź mapy, schody) – wtedy poziomu już nie ma
            if (game.level == null || game.state.mode != "local") { hoverTile = null; return; }
            // podświetlenie pola pod kursorem
            var wp = cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, 10));
            var tile = new P2(Mathf.RoundToInt(wp.x), Mathf.RoundToInt(-wp.y));
            hoverTile = game.level.map.In(tile) && !MouseOverUI() ? tile : (P2?)null;
            if (targeting != null)
            {
                view.SetCursor(hoverTile, new Color(1f, 0.4f, 0.2f, 0.9f));
                view.SetMarkers(TargetRange(), new Color(1f, 0.6f, 0.2f, 0.12f));
            }
            else
            {
                view.SetCursor(hoverTile, new Color(1f, 1f, 1f, 0.6f));
                view.SetMarkers(null, Color.clear);
            }
        }

        List<P2> TargetRange()
        {
            var res = new List<P2>();
            int r = 1;
            if (targeting == CompanionGotoTarget) return res;
            if (targeting == "shoot") r = game.stats.WeaponStats.range;
            else if (targeting.StartsWith("throw:")) { var d = db.Item(targeting.Substring(6)); var ab = d?.use != null ? db.Ability(d.use.throwAbility) : null; r = (ab?.range ?? 5) + (int)game.stats.Mod("throw_range"); }
            else { var ab = db.Ability(targeting); if (ab != null) r = ab.kind == "ranged" ? Math.Max(ab.range, game.stats.WeaponStats.range) : (ab.moveTo > 0 ? ab.moveTo + 1 : ab.range + ab.sneakStep); }
            var m = game.level.map;
            for (int y = game.player.y - r; y <= game.player.y + r; y++)
                for (int x = game.player.x - r; x <= game.player.x + r; x++)
                    if (m.In(x, y) && m.visible[m.I(x, y)] && !game.level.Blocked(x, y)) res.Add(new P2(x, y));
            return res;
        }

        void UpdateWorld(float dt)
        {
            mapView.Refresh();
            if (!worldCamInit)
            {
                // Błąd „czarnego ekranu”: kamera zostawała nad mapą lokalną, a mapa świata leży gdzie indziej.
                worldCamInit = true;
                CenterOnPlayer();
                SuggestExitDestination();
            }
            float baseSize = 420f / Mathf.Max(0.25f, mapZoom);
            cam.orthographicSize = baseSize;
            // mapa ma 3456 jednostek szerokości: ikony i linie liczone w pikselach interfejsu (z guiScale), tak jak na mapie
            // pod M przy wytyczaniu trasy – wcześniej były w surowych pikselach ekranu i przy wysokiej rozdzielczości wychodziły drobne
            mapUnitsPerPixel = 2f * baseSize / Mathf.Max(1, UnityEngine.Screen.height) * guiScale;
            mapIconScale = 22f * mapUnitsPerPixel * Mathf.Lerp(1f, 1.3f, Mathf.Clamp01((mapZoom - 1f) / 3f));
            // podróż stoi, gdy otwarte jest jakiekolwiek okno (np. handel z kupcem spotkanym w drodze)
            if (panel == Panel.None && game.pendingEvent != null) panel = Panel.TravelEvent;
            if (game.Traveling && !BlockingPanel() && game.pendingEvent == null)
            {
                travelTimer -= dt;
                game.TravelPosition(out float tx, out float ty);
                var target = mapView.W(tx, ty);
                cam.transform.position = Vector3.Lerp(cam.transform.position, new Vector3(target.x, target.y, -10), dt * 3f);
                if (travelTimer <= 0)
                {
                    travelTimer = 0.35f;
                    var st = game.TravelStep();
                    if (st == TravelStatus.Arrived || st == TravelStatus.Stopped) ClearTravelPlan();
                }
            }
        }

        bool BlockingPanel()
        {
            return (panel != Panel.None && panel != Panel.Help) || renameKind != null;
        }

        public void AfterPlayerAction()
        {
            SoundsFromState();
            if (game.level != null) view.Refresh();
            if (game.player != null && game.player.dead && panel != Panel.Death) panel = Panel.Death;
        }

        // ------------------------------------------------------------------ wejście (wywoływane z OnGUI)
        readonly List<Rect> uiRects = new List<Rect>();
        /// <summary>Podpisy pól widoczne przy trzymanym Alt (z ostatniego rysowania) – klik w podpis idzie do pola.</summary>
        readonly List<(Rect rect, P2 tile)> altLabelHits = new List<(Rect rect, P2 tile)>();
        public void UIRect(Rect r) { uiRects.Add(r); }
        bool MouseOverUI()
        {
            var gp = new Vector2(mouseScreen.x / guiScale, (UnityEngine.Screen.height - mouseScreen.y) / guiScale);
            foreach (var r in uiRects) if (r.Contains(gp)) return true;
            return false;
        }

        void HandleInput(Event e)
        {
            if (e.type == EventType.Repaint || e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.Layout)
            {
                var gm = e.mousePosition;
                mouseScreen = new Vector2(gm.x * guiScale, UnityEngine.Screen.height - gm.y * guiScale);
            }
            if (e.type == EventType.KeyUp)
            {
                if (e.keyCode == heldKey) heldKey = KeyCode.None;
                return;
            }
            if (screen != Screen2.Game || game.state == null) return;
            // pisanie w polu tekstowym (wyszukiwarka, nazwa zapisu) nie może uruchamiać skrótów gry
            if (e.type == EventType.KeyDown && GUIUtility.keyboardControl != 0)
            {
                if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { GUIUtility.keyboardControl = 0; e.Use(); }
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                if (HandleGlobalKey(e)) { e.Use(); return; }
            }
            bool world = game.state.mode == "world";
            if (world) HandleWorldInput(e);
            else HandleLocalInput(e);
        }

        bool HandleGlobalKey(Event e)
        {
            var k = e.keyCode;
            if (k == KeyCode.Escape)
            {
                if (dragActive) { CancelInvDrag(); return true; }
                if (renameKind != null) { renameKind = null; GUIUtility.keyboardControl = 0; return true; }
                if (targeting != null) { targeting = null; game.CancelItemThrow(); return true; }
                if (panel == Panel.Dialogue) return true;
                if (panel == Panel.Storage && stQtyStack != null) { stQtyStack = null; return true; }   // Esc zamyka najpierw okno liczby sztuk
                if (panel == Panel.Shop && qtyMode != null) { qtyMode = null; return true; }
                if (panel == Panel.Death || panel == Panel.TravelEvent || panel == Panel.Victory || panel == Panel.Arrest) return true;
                if (panel != Panel.None) { panel = Panel.None; return true; }
                // zaraz po wyjściu krawędzią: Esc zawraca – postać znów stoi przy krawędzi lokacji
                if (game.CanReturnFromEdge) { selectedNode = null; plan = null; mapView?.ShowPlan(null); game.ReturnFromEdge(); return true; }
                panel = Panel.Pause; return true;
            }
            if (panel == Panel.Dialogue && game.dialogue != null)
            {
                int n = DigitOf(k);
                if (n >= 1 && n <= game.dialogue.options.Count) { game.ChooseOption(n - 1); AfterPlayerAction(); return true; }
                return false;
            }
            if (panel == Panel.TravelEvent && game.pendingEvent != null)
            {
                int n = DigitOf(k);
                if (n >= 1 && n <= game.pendingEvent.options.Count) { game.ResolveTravelEvent(n - 1); if (panel == Panel.TravelEvent && game.pendingEvent == null) panel = Panel.None; return true; }
                return false;
            }
            if (panel == Panel.Arrest && game.arrest != null)
            {
                int n = DigitOf(k);
                if (n >= 1 && n <= 4) { ArrestChoice(n - 1); return true; }
                return false;
            }
            if (panel == Panel.Death || panel == Panel.Victory) return false;
            switch (k)
            {
                case KeyCode.I: Toggle(Panel.Inventory); return true;
                case KeyCode.C: Toggle(Panel.Character); return true;
                case KeyCode.K: Toggle(Panel.Abilities); return true;
                case KeyCode.J: Toggle(Panel.Journal); return true;
                case KeyCode.B: Toggle(Panel.Bestiary); return true;
                case KeyCode.M: ToggleMap(); return true;
                case KeyCode.O: ToggleCraft(); return true;
                case KeyCode.L: logExpanded = !logExpanded; logStick = true; return true;
                case KeyCode.T: SwapWeaponSetsUI(); return true;
                case KeyCode.Y: SelectHotbarPage(1 - game.state.pc.hotbarPage); return true;
                case KeyCode.H: case KeyCode.F1: Toggle(Panel.Help); return true;
                case KeyCode.F5: SaveGame("quick"); return true;
                case KeyCode.F9: LoadGame("quick"); return true;
                case KeyCode.Equals: case KeyCode.KeypadPlus: if (game.state.mode == "world") mapZoom = Mathf.Min(4f, mapZoom * 1.25f); else { zoom = Mathf.Min(4f, Mathf.Round(zoom) + 1f); PlayerPrefs.SetFloat("arth_zoom", zoom); } return true;
                case KeyCode.Minus: case KeyCode.KeypadMinus: if (game.state.mode == "world") mapZoom = Mathf.Max(0.35f, mapZoom / 1.25f); else { zoom = Mathf.Max(1f, Mathf.Round(zoom) - 1f); PlayerPrefs.SetFloat("arth_zoom", zoom); } return true;
            }
            return false;
        }

        void Toggle(Panel p) { panel = panel == p ? Panel.None : p; targeting = null; }

        /// <summary>Panel rzemiosła z dowolnego miejsca: najpierw zakładka stanowiska, przy którym stoisz.</summary>
        void ToggleCraft()
        {
            if (panel == Panel.Craft) { panel = Panel.None; return; }
            foreach (var st in new[] { "forge", "alchemy", "cooking" }) if (game.NearStation(st) && !(st == "cooking" && game.state.mode == "world")) { craftStation = st; break; }
            smithService = false;
            panel = Panel.Craft; targeting = null;
        }

        static int DigitOf(KeyCode k)
        {
            if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha9) return k - KeyCode.Alpha1 + 1;
            if (k >= KeyCode.Keypad1 && k <= KeyCode.Keypad9) return k - KeyCode.Keypad1 + 1;
            if (k == KeyCode.Alpha0 || k == KeyCode.Keypad0) return 10;
            return -1;
        }

        static bool MoveKey(KeyCode k, out int dx, out int dy)
        {
            dx = 0; dy = 0;
            switch (k)
            {
                case KeyCode.UpArrow: case KeyCode.W: case KeyCode.Keypad8: dy = -1; return true;
                case KeyCode.DownArrow: case KeyCode.S: case KeyCode.Keypad2: dy = 1; return true;
                case KeyCode.LeftArrow: case KeyCode.A: case KeyCode.Keypad4: dx = -1; return true;
                case KeyCode.RightArrow: case KeyCode.D: case KeyCode.Keypad6: dx = 1; return true;
                case KeyCode.Keypad7: case KeyCode.Home: case KeyCode.Q: dx = -1; dy = -1; return true;
                case KeyCode.Keypad9: case KeyCode.PageUp: dx = 1; dy = -1; return true;
                case KeyCode.Keypad1: case KeyCode.End: case KeyCode.Z: dx = -1; dy = 1; return true;
                case KeyCode.Keypad3: case KeyCode.PageDown: dx = 1; dy = 1; return true;
            }
            return false;
        }

        void DoMoveKey(KeyCode k, bool shift)
        {
            if (!MoveKey(k, out int dx, out int dy)) return;
            if (!game.PlayerCanAct) return;
            game.autoPath = null;
            pendingAction = null;
            if (shift) game.AttackDirection(dx, dy);
            else game.TryMove(dx, dy);
            AfterPlayerAction();
        }

        void HandleLocalInput(Event e)
        {
            if (e.type == EventType.ScrollWheel && !MouseOverUI())
            {
                zoom = Mathf.Clamp(Mathf.Round(zoom) - Mathf.Sign(e.delta.y), 1f, 4f);
                PlayerPrefs.SetFloat("arth_zoom", zoom);
                e.Use(); return;
            }
            if (BlockingPanel()) return;
            if (e.type == EventType.KeyDown)
            {
                var k = e.keyCode;
                if (MoveKey(k, out _, out _))
                {
                    if (heldKey != k) { heldKey = k; heldShift = e.shift; DoMoveKey(k, e.shift); moveRepeat = 0.28f; }
                    e.Use(); return;
                }
                int digit = DigitOf(k);
                if (digit >= 1 && (k < KeyCode.Keypad0 || k > KeyCode.Keypad9)) { UseHotbar(digit - 1); e.Use(); return; }
                switch (k)
                {
                    case KeyCode.Space: case KeyCode.Keypad5: case KeyCode.Period: game.Wait(); AfterPlayerAction(); e.Use(); return;
                    case KeyCode.G: game.PickUp(); AfterPlayerAction(); e.Use(); return;
                    case KeyCode.E: case KeyCode.Return: case KeyCode.KeypadEnter:
                        if (targeting != null && k != KeyCode.E) { TargetNearest(); e.Use(); return; }
                        game.InteractHere(); AfterPlayerAction(); e.Use(); return;
                    case KeyCode.F:
                        if (game.stats.RangedWeapon) { targeting = "shoot"; } else game.Msg("Nie masz broni dystansowej.", MsgType.Info);
                        e.Use(); return;
                    case KeyCode.X: game.ToggleStealth(); AfterPlayerAction(); e.Use(); return;
                    case KeyCode.R: panel = Panel.Rest; e.Use(); return;
                    case KeyCode.Tab: TargetNearest(); e.Use(); return;
                    case KeyCode.V: game.ToggleCompanionStay(); e.Use(); return;
                }
            }
            // Alt (podpisy na mapie): klik w podpis podchodzi i podnosi łup albo używa elementu; klik w sam teren po prostu prowadzi postać
            if (e.type == EventType.MouseDown && e.button == 0 && e.alt && targeting == null && !MouseOverUI())
            {
                int hit = altLabelHits.FindIndex(h => h.rect.Contains(e.mousePosition));
                if (hit >= 0) { pendingAction = null; ClickAltLabel(altLabelHits[hit].tile); e.Use(); return; }
            }
            if (e.type == EventType.MouseDown && !MouseOverUI() && hoverTile != null)
            {
                var t = hoverTile.Value;
                if (e.button == 1)
                {
                    if (targeting != null) { targeting = null; game.CancelItemThrow(); }
                    else { game.autoPath = null; pendingAction = null; OpenTileMenu(t); }
                    e.Use(); return;
                }
                pendingAction = null;
                if (targeting != null) { FireTarget(t); e.Use(); return; }
                if (e.control && game.CompanionActor != null) { game.CompanionGoTo(t); e.Use(); return; }   // Ctrl + klik – towarzysz idzie na pole
                ClickTile(t, e.shift);
                e.Use();
            }
        }

        /// <summary>Klik w podpis pola (Alt): łup leżący na polu – podejdź i podnieś; reszta jak zwykły klik na polu.</summary>
        void ClickAltLabel(P2 t)
        {
            var lv = game.level;
            if (lv == null || !lv.map.In(t)) return;
            var o = lv.ObjectAt(t.x, t.y);
            bool loot = lv.items.Exists(i => i.x == t.x && i.y == t.y && i.stack != null && i.stack.count > 0);
            if (loot && (o == null || !o.blocks)) { ApproachThen(t, () => game.PickUp(), true); return; }
            ClickTile(t, false);
        }

        void ClickTile(P2 t, bool shift)
        {
            var lv = game.level;
            if (lv == null || !lv.map.In(t)) return;
            int d = P2.Cheb(t, game.player.Pos);
            bool combat = game.EnemyInView || game.InCombat;
            bool explored = lv.map.explored[lv.map.I(t.x, t.y)];
            if (!explored && !(combat && d > 1)) return;
            var a = explored ? lv.ActorAt(t.x, t.y) : null;
            bool visibleActor = a != null && game.CanSee(a);
            bool hostile = visibleActor && game.IsPotentiallyHostileToPlayer(a);
            if (combat && d > 1 && !(visibleActor && (hostile || shift) && game.stats.RangedWeapon))
            {
                MoveByCombatClick(t);
                return;
            }
            if (a == game.player) { game.InteractHere(); AfterPlayerAction(); return; }
            if (visibleActor && a is MonsterActor petClick && petClick.companion && !shift) { OpenCompanionMenu(); return; }
            if (visibleActor)
            {
                // mieszkaniec: klik = rozmowa (także przez ladę, do 2 pól); atak – Shift+klik albo PPM → „Atakuj”
                if (a is NpcActor npc && !hostile && !shift) { TalkOrApproach(npc); return; }
                if (a is MonsterActor mon && !shift && game.CanAddress(mon)) { TalkOrApproach(mon); return; }
                if ((hostile || shift) && game.stats.RangedWeapon && d > 1) { game.ShootAt(t); AfterPlayerAction(); return; }
                if (d <= 1)
                {
                    if (hostile || shift) game.AttackDirection(t.x - game.player.x, t.y - game.player.y);
                    else game.InteractAt(t);
                    AfterPlayerAction(); return;
                }
                if (game.SetAutoPath(t)) { if (!hostile) pendingInteract = t; if (game.autoPath.Count > 0) game.autoPath.RemoveAt(game.autoPath.Count - 1); }
                return;
            }
            var o = lv.ObjectAt(t.x, t.y);
            // drzwi: zamknięte – otwórz (z bliska) albo podejdź i otwórz; otwarte – po prostu przez nie przejdź
            if (o != null && o.kind == "door")
            {
                if (d == 1 && !o.open) { game.Interact(o); AfterPlayerAction(); return; }
                if (d == 1 && o.open) { game.autoPath = null; game.TryMove(t.x - game.player.x, t.y - game.player.y); AfterPlayerAction(); return; }
                if (d == 0) return;
                if (game.SetAutoPath(t)) pendingInteract = null;
                return;
            }
            // wykryta, uzbrojona pułapka: z bliska – rozbrój, z daleka – podejdź do niej (nie wchodząc na nią) i rozbrój
            if (Game.TrapKnown(o))
            {
                if (d <= 1) { game.DisarmTrap(o); AfterPlayerAction(); return; }
                if (game.SetAutoPath(t)) { if (game.autoPath.Count > 0) game.autoPath.RemoveAt(game.autoPath.Count - 1); pendingInteract = t; }
                return;
            }
            if (o != null && o.kind != "trap")
            {
                if (d <= 1 && o.kind != "exit" && o.kind != "stairs_down" && o.kind != "stairs_up" && o.kind != "portal") { game.Interact(o); AfterPlayerAction(); return; }
                if (d == 0) { game.Interact(o); AfterPlayerAction(); return; }
                if (game.SetAutoPath(t))
                {
                    if (o.blocks || (o.kind == "plant" && lv.Blocked(t.x, t.y)))
                    {
                        if (game.autoPath.Count > 0) game.autoPath.RemoveAt(game.autoPath.Count - 1);
                        pendingInteract = t;
                    }
                    else if (o.kind == "exit" || o.kind == "stairs_down" || o.kind == "stairs_up") pendingInteract = t;
                }
                return;
            }
            // element otoczenia, na który nie da się wejść: manekin – cios, fontanna – łyk, palenisko, koksownik, pomnik…
            string fa = o == null ? game.FeatureClickAction(t) : null;
            if (fa != null)
            {
                if (d <= 1) { game.DoFeatureAction(t, fa); AfterPlayerAction(); }
                else ApproachThen(t, () => game.DoFeatureAction(t, fa));
                return;
            }
            if (d == 0) { game.PickUp(); AfterPlayerAction(); return; }
            // lawa obok: krok w nią (z ostrzeżeniem przy pierwszym kliknięciu); marsz po kliknięciu nigdy przez nią nie prowadzi
            if (d == 1 && game.HazardAt(t.x, t.y)) { game.autoPath = null; pendingInteract = null; game.TryMove(t.x - game.player.x, t.y - game.player.y); AfterPlayerAction(); return; }
            if (combat)
            {
                MoveByCombatClick(t);
                return;
            }
            if (game.SetAutoPath(t)) pendingInteract = null;
        }
        void MoveByCombatClick(P2 target)
        {
            game.autoPath = null;
            pendingInteract = null;
            var delta = target - game.player.Pos;
            const float diagonalThreshold = 0.41421356f; // tan(22,5°), granica między krokiem prostym i ukośnym
            int dx = Math.Abs(delta.x) < Math.Abs(delta.y) * diagonalThreshold ? 0 : Math.Sign(delta.x);
            int dy = Math.Abs(delta.y) < Math.Abs(delta.x) * diagonalThreshold ? 0 : Math.Sign(delta.y);
            game.TryMove(dx, dy);
            AfterPlayerAction();
        }

        void FireTarget(P2 t)
        {
            string tg = targeting;
            targeting = null;
            if (tg == CompanionGotoTarget) { game.CompanionGoTo(t); return; }
            if (tg == "shoot") game.ShootAt(t);
            else if (tg.StartsWith("throw:")) { game.ThrowItem(tg.Substring(6), t); game.CancelItemThrow(); }
            else game.UseAbility(tg, t);
            AfterPlayerAction();
        }

        void TargetNearest()
        {
            Actor best = null; int bd = 99;
            foreach (var a in game.level.actors)
                if (a != game.player && !a.dead && game.IsHostileToPlayer(a) && game.CanSee(a)) { int d = P2.Cheb(a.Pos, game.player.Pos); if (d < bd) { bd = d; best = a; } }
            if (best == null) { game.Msg("Brak celu w zasięgu wzroku.", MsgType.Info); return; }
            if (targeting != null) FireTarget(best.Pos);
            else if (game.stats.RangedWeapon) { game.ShootAt(best.Pos); AfterPlayerAction(); }
            else hoverTile = best.Pos;
        }

        public void UseHotbar(int slot)
        {
            var slots = game.state.pc.ActiveHotbar;
            if (slot < 0 || slot >= slots.Count) return;
            string h = slots[slot];
            if (string.IsNullOrEmpty(h)) return;
            if (h.StartsWith("a:"))
            {
                string id = h.Substring(2);
                var ab = db.Ability(id);
                if (ab == null) return;
                if (ab.target == "self") { game.UseAbility(id, game.player.Pos); AfterPlayerAction(); }
                else
                {
                    string err = game.CanUseAbility(id, game.player.Pos, out _);
                    if (err != null && (err.Contains("energii") || err.Contains("odnawia") || err.Contains("Wymaga") || err.Contains("amunicji") || err.Contains("dystansowej") || err.Contains("Nie znasz"))) { game.Msg(err, MsgType.Bad); return; }
                    targeting = id;
                    game.Msg("Wybierz cel: " + ab.name + " (klik, Tab – najbliższy wróg, PPM/Esc – anuluj).", MsgType.Info);
                }
            }
            else if (h.StartsWith("i:"))
            {
                if (game.CountItem(h.Substring(2)) > 0) UseSound(db.Item(h.Substring(2)));
                game.UseHotbar(slot, null);
                AfterPlayerAction();
            }
        }

        void HandleWorldInput(Event e)
        {
            if (e.type == EventType.ScrollWheel && !MouseOverUI())
            {
                mapZoom = Mathf.Clamp(mapZoom * (e.delta.y > 0 ? 0.85f : 1.18f), 0.35f, 4f);
                e.Use(); return;
            }
            if (e.type == EventType.MouseDrag && (e.button == 1 || e.button == 2 || (e.button == 0 && !MouseOverUI())))
            {
                float k = cam.orthographicSize * 2f / UnityEngine.Screen.height * guiScale;
                cam.transform.position += new Vector3(-e.delta.x * k, e.delta.y * k, 0);
                dragged = true;
                e.Use(); return;
            }
            if (BlockingPanel()) return;
            if (e.type == EventType.KeyDown)
            {
                if (MoveKey(e.keyCode, out int dx, out int dy)) { cam.transform.position += new Vector3(dx, -dy, 0) * cam.orthographicSize * 0.15f; e.Use(); return; }
                if (e.keyCode == KeyCode.E || e.keyCode == KeyCode.Return) { if (!game.Traveling) { game.EnterLocation(game.state.worldNode, "edge"); } e.Use(); return; }
                if (e.keyCode == KeyCode.Space) { CenterOnPlayer(); e.Use(); return; }
            }
            if (e.type == EventType.MouseDown && e.button == 0) { dragged = false; }
            if (e.type == EventType.MouseUp && e.button == 0 && !dragged && !MouseOverUI())
            {
                var wp = cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, 10));
                string node = MapLabelAt(e.mousePosition) ?? mapView.NodeAt(wp, cam.orthographicSize * 0.06f);   // nazwa miejsca też jest klikalna
                if (node != null) { selectedNode = node; RecalcPlan(); }
                else { selectedNode = null; plan = null; mapView.ShowPlan(null); }
                e.Use();
            }
        }
        bool dragged;

        /// <summary>Po wyjściu krawędzią mapy zaznacza miejsce, do którego prowadzi droga w tym kierunku, i liczy trasę.</summary>
        void SuggestExitDestination()
        {
            var dir = game.lastExitDir;
            game.lastExitDir = null;
            if (dir == null || game.Traveling) return;
            var here = db.Location(game.state.worldNode);
            if (here == null) return;
            float dx = dir.Value.x, dy = dir.Value.y, dl = Mathf.Sqrt(dx * dx + dy * dy);
            if (dl < 0.01f) return;
            dx /= dl; dy /= dl;
            string best = null; float bestScore = 0.35f;
            foreach (var r in db.routes)
            {
                string other = r.a == here.id ? r.b : r.b == here.id ? r.a : null;
                if (other == null) continue;
                var l = db.Location(other);
                if (l == null || (l.hidden && !game.Loc(other).discovered)) continue;
                // kierunek pierwszego odcinka trasy (zakręty liczą się bardziej niż prosta linia do celu)
                float tx = l.x, ty = l.y;
                if (r.path != null && r.path.Count > 0) { var p0 = r.a == here.id ? r.path[0] : r.path[r.path.Count - 1]; tx = p0.x; ty = p0.y; }
                float vx = tx - here.x, vy = ty - here.y, vl = Mathf.Sqrt(vx * vx + vy * vy);
                if (vl < 0.01f) continue;
                float score = (vx * dx + vy * dy) / vl;
                if (score > bestScore) { bestScore = score; best = other; }
            }
            if (best == null) { game.Msg("W tę stronę nie prowadzi żadna droga. Wybierz cel na mapie.", MsgType.Info); return; }
            selectedNode = best;
            RecalcPlan();
            game.Msg("Droga w tę stronę prowadzi do: " + game.LocName(best) + ". Wybierz sposób podróży i „Wyrusz w drogę” – albo kliknij inne miejsce.", MsgType.Info);
        }

        public void CenterOnPlayer()
        {
            game.TravelPosition(out float x, out float y);
            var p = mapView.W(x, y);
            cam.transform.position = new Vector3(p.x, p.y, -10);
        }

        /// <summary>Przesuwa kamerę mapy świata tak, by widać było i gracza, i wskazane miejsce.</summary>
        public void FocusMapOn(string node)
        {
            var l = db.Location(node);
            if (l == null) return;
            game.TravelPosition(out float x, out float y);
            var a = mapView.W(x, y); var b = mapView.W(l.x, l.y);
            var mid = (a + b) * 0.5f;
            cam.transform.position = new Vector3(mid.x, mid.y, -10);
        }

        void ClearTravelPlan()
        {
            selectedNode = null;
            plan = null;
            planVariants.Clear();
            travelTimer = 0;
            mapView?.ShowPlan(null);
        }

        /// <summary>„Zatrzymaj się w: …” – kończy podróż na najbliższym przystanku i przycina rysowany plan.</summary>
        public void StopTravelAtNextStop()
        {
            int before = game.state.travelPath.Count;
            if (!game.StopAtNextStop()) return;
            if (plan == null) return;
            int keep = plan.legs.Count - before + 1;
            if (keep > 0 && keep < plan.legs.Count) plan.legs.RemoveRange(keep, plan.legs.Count - keep);
            mapView.ShowPlan(plan);
        }

        public void RecalcPlan()
        {
            planVariants.Clear();
            if (selectedNode == null || selectedNode == game.state.worldNode) { plan = null; mapView.ShowPlan(null); return; }
            game.travelPreference = travelPref;
            foreach (var v in Game.RouteVariants) planVariants[v] = game.PlanTravel(selectedNode, travelPref, v);
            var land = planVariants["land"];
            if (land.error != null) planVariants.Remove("land");
            else
            {
                string signature = land.Signature();
                foreach (var v in Game.RouteVariants)
                {
                    var candidate = planVariants[v];
                    if (v == "land" || candidate.error != null || candidate.Signature() != signature) continue;
                    if (routeVariant == "land") routeVariant = v;
                    planVariants.Remove("land");
                    break;
                }
            }
            if (!planVariants.TryGetValue(routeVariant, out plan) || plan.error != null)
                foreach (var v in Game.RouteVariants)
                    if (planVariants.TryGetValue(v, out var candidate) && candidate.error == null)
                    { routeVariant = v; plan = candidate; break; }
            if (plan == null) plan = planVariants["fast"];
            mapView.ShowPlan(plan.error == null ? plan : null);
        }

        // ------------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            guiScale = Mathf.Max(0.5f, UnityEngine.Screen.height / 900f * uiScale);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(guiScale, guiScale, 1));
            UIStyle.Init();
            var e = Event.current;
            if (e.type == EventType.Layout || e.type == EventType.Repaint) { }
            uiRects.Clear();
            if (screen == Screen2.Game && game.state != null && panel != Panel.Dialogue && panel != Panel.LearnFragment) HandleMenuInput(e);
            else ctx = null;
            try
            {
                switch (screen)
                {
                    case Screen2.Menu: DrawMainMenu(); break;
                    case Screen2.Create: DrawCreate(); break;
                    case Screen2.GameOver: DrawGameOver(); break;
                    case Screen2.Game: DrawGameUI(); break;
                }
            }
            catch (Exception ex)
            {
                if (e.type == EventType.Repaint) Debug.LogException(ex);
            }
            HandleInput(e);
        }

        public float VW => UnityEngine.Screen.width / guiScale;
        public float VH => UnityEngine.Screen.height / guiScale;
    }
}
