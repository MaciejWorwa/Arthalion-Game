// Arthalion RPG - widok mapy lokalnej:
//  * podłoże (Tilemap) z animowaną wodą i miękkimi przejściami między rodzajami terenu,
//  * ściany, skały, palisady i płoty dopasowane do sąsiadów (autotile), drzewa kołyszące się na wietrze, płonące paleniska,
//  * obiekty, istoty z cieniem, płynnym ruchem (podskok), oddechem, wypadem przy ataku, drżeniem po trafieniu i upadkiem przy śmierci,
//  * światło: pora dnia, pochodnia gracza, ogniska/paleniska/okna/lawa z migotaniem, rozbłyski zaklęć, winieta,
//  * cząsteczki: iskry, krew, kurz, śnieg, liście, świetliki, pyłki; pływające liczby obrażeń i dymki z kwestiami NPC.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Arthalion.UnityGame
{
    public class FloatingText
    {
        public Vector3 pos, vel;
        public string text;
        public Color color;
        public float t, life = 1.1f;
        public bool big;
        public int scoreTargetUid, scoreLane, score;
    }
    public class SpeechBubble { public int uid; public Vector3 pos; public string text; public float t, life = 4.5f; }

    public class WorldView
    {
        readonly GameRoot root;
        Game game => root.game;
        public GameObject go;
        Grid grid;
        Tilemap groundMap;
        readonly Tilemap[] blendMaps = new Tilemap[3];
        Transform featureRoot, objectRoot, actorRoot, itemRoot, fxRoot, partRoot, roofRoot;
        readonly List<SpriteRenderer> featurePool = new List<SpriteRenderer>();
        readonly Dictionary<int, ObjView> objectViews = new Dictionary<int, ObjView>();
        readonly HashSet<int> liveObjIds = new HashSet<int>();
        readonly List<int> goneObjIds = new List<int>();
        readonly Dictionary<int, ActorView> actorViews = new Dictionary<int, ActorView>();
        readonly List<SpriteRenderer> itemPool = new List<SpriteRenderer>();
        readonly Dictionary<string, TileBase> tileCache = new Dictionary<string, TileBase>();
        readonly Dictionary<Sprite, Tile> overlayTiles = new Dictionary<Sprite, Tile>();
        SpriteRenderer fogRenderer;
        Texture2D fogTex;
        Color32[] fogPixels;
        SpriteRenderer vignette;
        SpriteRenderer cursor;
        readonly List<SpriteRenderer> markers = new List<SpriteRenderer>();
        public readonly List<FloatingText> floats = new List<FloatingText>();
        public readonly List<SpeechBubble> bubbles = new List<SpeechBubble>();
        readonly List<FxAnim> anims = new List<FxAnim>();
        readonly List<FrameAnim> frameAnims = new List<FrameAnim>();
        readonly List<Particle> particles = new List<Particle>();
        readonly List<LightRt> lights = new List<LightRt>();
        List<LightSource> lightSources;
        readonly List<DynLight> dynLights = new List<DynLight>();
        readonly List<Dying> dying = new List<Dying>();
        readonly HashSet<int> doorCells = new HashSet<int>();
        const float DragonFeetY = -14f / SpriteLib.PPU;
        Level shownLevel;
        string shownSeason;
        string weather;                 // snow, leaves, fireflies, dust, souls, pollen lub null
        float weatherAcc, emberAcc, lightTimer;
        float shake;
        public Vector3 ShakeOffset { get; private set; }
        float[] lightAcc, lightR, lightG, lightB;
        bool[] tmpVis;

        class ActorView
        {
            public GameObject go;
            public SpriteRenderer sr, hpBg, hpFg, shadow;
            public Sprite still;
            public Sprite[] strides, flightFrames, walkFrames;
            public Vector3 pos, from, to;
            public float moveT = 1f, moveDur = 0.12f;
            public P2 grid;
            public string sprite;
            public float flash, lungeT = 1f, shakeT, phase, scale = 1f;
            public Vector3 lungeDir;
            public bool flying, visible, dragon, seaDragon, walks;
            public int stride, walkStart, nextFoot, walkSteps;
            public float groundOffset;
            public float wingbeats;
            public Color tint = Color.white;
            public Actor actor;
        }

        class ObjView { public SpriteRenderer sr; public string spr; public FrameAnim anim; }

        /// <summary>Dach budynku: obraz malowany proceduralnie, chowany gdy gracz jest w środku.</summary>
        class RoofView
        {
            public RoofDef def; public SpriteRenderer sr; public float alpha = 1f, target = 1f;
            public int[] cells, walls; public int refCell = -1;
            public bool hasChimney, painted; public Vector3 chimney;
            public bool Shown => target > 0.5f;
        }
        readonly List<RoofView> roofViews = new List<RoofView>();
        float smokeAcc;

        class FrameAnim { public SpriteRenderer sr; public Sprite[] frames; public int[] order; public float fps, phase; }

        class FxAnim
        {
            public SpriteRenderer sr;
            public Vector3 from, to;
            public float t, dur;
            public bool fade, trail, impact;
            public float scaleFrom = 1, scaleTo = 1;
            public Color color;
        }

        class Particle
        {
            public SpriteRenderer sr;
            public Vector3 pos, vel;
            public float t, life, size0 = 1, size1 = 1, grav, drag, wobble, phase;
            public Color c0, c1;
            public bool active, flicker;
        }

        class LightRt { public int[] idx; public float[] w; public Color col; public bool flicker, fire; public float phase; public Vector3 pos; public float radius; }
        class DynLight { public Vector3 pos; public float radius, t, life, power; public Color col; }
        class Dying { public ActorView av; public float t, dur, dir; public bool fall; }

        public WorldView(GameRoot root)
        {
            this.root = root;
            go = new GameObject("LocalView");
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(go.transform, false);
            grid = gridGo.AddComponent<Grid>();
            groundMap = NewTilemap(gridGo.transform, "Ground", -1000);
            for (int i = 0; i < blendMaps.Length; i++) blendMaps[i] = NewTilemap(gridGo.transform, "Blend" + i, -999 + i);
            gridGo.transform.position = new Vector3(-0.5f, -0.5f, 0);
            featureRoot = Child("Features"); objectRoot = Child("Objects"); actorRoot = Child("Actors"); itemRoot = Child("Items"); fxRoot = Child("Fx"); partRoot = Child("Particles"); roofRoot = Child("Roofs");
            var fogGo = new GameObject("Fog");
            fogGo.transform.SetParent(go.transform, false);
            fogRenderer = fogGo.AddComponent<SpriteRenderer>();
            fogRenderer.sortingOrder = 32000;
            Mat(fogRenderer);
            var vg = new GameObject("Vignette");
            vg.transform.SetParent(go.transform, false);
            vignette = vg.AddComponent<SpriteRenderer>();
            vignette.sprite = SpriteLib.Vignette;
            vignette.sortingOrder = 32005;
            Mat(vignette);
            var curGo = new GameObject("Cursor");
            curGo.transform.SetParent(go.transform, false);
            cursor = curGo.AddComponent<SpriteRenderer>();
            cursor.sprite = SpriteLib.Get("ui", "cursor");
            cursor.sortingOrder = 32010;
            Mat(cursor);
        }

        Tilemap NewTilemap(Transform parent, string name, int order)
        {
            var tmGo = new GameObject(name);
            tmGo.transform.SetParent(parent, false);
            var tm = tmGo.AddComponent<Tilemap>();
            var tr = tmGo.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            if (SpriteLib.SpriteMaterial != null) tr.sharedMaterial = SpriteLib.SpriteMaterial;
            return tm;
        }

        Transform Child(string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(go.transform, false);
            return g.transform;
        }

        static void Mat(SpriteRenderer sr)
        {
            if (SpriteLib.SpriteMaterial != null) sr.sharedMaterial = SpriteLib.SpriteMaterial;
        }

        public static Vector3 W(int x, int y) => new Vector3(x, -y, 0);
        public static Vector3 W(P2 p) => new Vector3(p.x, -p.y, 0);
        static Vector3 Snap(Vector3 v) => new Vector3(Mathf.Round(v.x * SpriteLib.PPU) / SpriteLib.PPU, Mathf.Round(v.y * SpriteLib.PPU) / SpriteLib.PPU, v.z);

        // ================================================================== budowa poziomu
        public void Rebuild()
        {
            var lv = game.level;
            shownLevel = lv;
            groundMap.ClearAllTiles();
            foreach (var bm in blendMaps) bm.ClearAllTiles();
            foreach (var sr in featurePool) sr.gameObject.SetActive(false);
            foreach (var kv in objectViews) Object.Destroy(kv.Value.sr.gameObject);
            objectViews.Clear();
            if (arenaMarkings != null) Object.Destroy(arenaMarkings.gameObject);
            arenaMarkings = null;
            foreach (var kv in actorViews) { Object.Destroy(kv.Value.go); if (kv.Value.shadow != null) Object.Destroy(kv.Value.shadow.gameObject); }
            actorViews.Clear();
            foreach (var d in dying) { if (d.av.go != null) Object.Destroy(d.av.go); if (d.av.shadow != null) Object.Destroy(d.av.shadow.gameObject); }
            dying.Clear();
            foreach (var a in anims) if (a.sr != null) Object.Destroy(a.sr.gameObject);
            anims.Clear();
            foreach (var p in particles) { p.active = false; p.sr.gameObject.SetActive(false); }
            frameAnims.Clear();
            floats.Clear();
            bubbles.Clear();
            dynLights.Clear();
            lights.Clear();
            foreach (var rv in roofViews) if (rv.sr != null) { if (rv.painted && rv.sr.sprite != null) { Object.Destroy(rv.sr.sprite.texture); Object.Destroy(rv.sr.sprite); } Object.Destroy(rv.sr.gameObject); }
            roofViews.Clear();
            if (lv == null) { go.SetActive(false); return; }
            go.SetActive(true);
            var m = lv.map;
            shownSeason = Calendar.SeasonGodId(game.state.time);
            doorCells.Clear();
            foreach (var o in lv.objects) if (o.kind == "door") doorCells.Add(m.I(o.x, o.y));
            var pos = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            var bpos = new List<Vector3Int>[blendMaps.Length];
            var btiles = new List<TileBase>[blendMaps.Length];
            for (int i = 0; i < blendMaps.Length; i++) { bpos[i] = new List<Vector3Int>(); btiles[i] = new List<TileBase>(); }
            var ovT = new TileDef[8];
            var ovB = new int[8];
            bool ship = lv.isEncounter && game.state.encounter?.sea == true;
            int fi = 0;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    var g = m.G(x, y);
                    var cell = new Vector3Int(x, -y, 0);
                    bool deck = ship && g.id == "dock";
                    pos.Add(cell);
                    tiles.Add(TileFor(g, m.variant[m.I(x, y)], deck ? "ship_deck" : null));
                    // przejścia podłoża
                    int n = ship ? 0 : TerrainBlend.CellOverlays(m, x, y, ovT, ovB);
                    int layer = 0;
                    for (int k = Mathf.Max(0, n - blendMaps.Length); k < n; k++)
                    {
                        var ov = OverlayTile(ovT[k], ovB[k], g.water);
                        if (ov == null) continue;
                        bpos[layer].Add(cell); btiles[layer].Add(ov);
                        layer++;
                    }
                    if (deck) AddShipRails(m, x, y, ref fi);
                    if (m.feature[m.I(x, y)] != 0)
                    {
                        var f = m.F(x, y);
                        var sr = FeatureRenderer(fi++);
                        string name = ship && f.id == "support_beam" ? "ship_mast"
                            : FeatureSpriteName(x, y, f, m.variant[m.I(x, y)]);
                        sr.sprite = SpriteLib.Get("tiles", name);
                        sr.transform.position = W(x, y);
                        sr.sortingOrder = y * 4 + (f.walk ? 0 : 1);
                        sr.color = f.seasonal ? SeasonTint(shownSeason) : Color.white;
                        sr.gameObject.SetActive(true);
                        RegisterFrames(sr, "tiles", name, x * 7 + y * 13);
                    }
                }
            groundMap.SetTiles(pos.ToArray(), tiles.ToArray());
            for (int i = 0; i < blendMaps.Length; i++) if (bpos[i].Count > 0) blendMaps[i].SetTiles(bpos[i].ToArray(), btiles[i].ToArray());
            // mgła i światło
            fogTex = new Texture2D(m.w, m.h, TextureFormat.RGBA32, false);
            fogTex.filterMode = FilterMode.Bilinear;
            fogTex.wrapMode = TextureWrapMode.Clamp;
            fogPixels = new Color32[m.w * m.h];
            fogRenderer.sprite = Sprite.Create(fogTex, new Rect(0, 0, m.w, m.h), new Vector2(0, 0), 1);
            // tekstura rośnie w górę, mapa w dół – odwracamy skalą
            fogRenderer.transform.position = new Vector3(-0.5f, 0.5f, 0);
            fogRenderer.transform.localScale = new Vector3(1, -1, 1);
            lightAcc = new float[m.w * m.h]; lightR = new float[m.w * m.h]; lightG = new float[m.w * m.h]; lightB = new float[m.w * m.h];
            tmpVis = new bool[m.w * m.h];
            BuildLights();
            BuildRoofs(lv);
            weather = PickWeather(lv);
            Refresh(true);
        }

        // ================================================================== dachy
        void BuildRoofs(Level lv)
        {
            var m = lv.map;
            foreach (var rd in lv.roofs)
            {
                var g = new GameObject("roof");
                g.transform.SetParent(roofRoot, false);
                var sr = g.AddComponent<SpriteRenderer>();
                Mat(sr);
                sr.sprite = rd.facade == null ? null : SpriteLib.Get("objects", rd.facade, false);
                var rv = new RoofView { def = rd, sr = sr, painted = sr.sprite == null };
                if (rv.painted)
                {
                    var bytes = RoofPainter.Paint(rd, out int pw, out int ph, out int chx, out int chy);
                    var px = new Color32[pw * ph];
                    for (int y = 0; y < ph; y++)
                        for (int x = 0; x < pw; x++)
                        {
                            int si = (y * pw + x) * 4;
                            px[(ph - 1 - y) * pw + x] = new Color32(bytes[si], bytes[si + 1], bytes[si + 2], bytes[si + 3]);
                        }
                    sr.sprite = SpriteLib.FromPixels(px, pw, ph, new Vector2(0, 1));
                    float left = rd.x - 0.5f - RoofPainter.Overhang / (float)SpriteLib.PPU, top = 1f - rd.y;
                    sr.transform.position = new Vector3(left, top, 0);
                    if (chx >= 0) { rv.hasChimney = true; rv.chimney = new Vector3(left + chx / (float)SpriteLib.PPU, top - chy / (float)SpriteLib.PPU, 0); }
                }
                else sr.transform.position = new Vector3(rd.x + (rd.w - 1) / 2f, -(rd.y + rd.h - 1), 0);
                sr.sortingOrder = (rd.y + rd.h - 1) * 4 + 3;
                var cells = new List<int>(); var walls = new List<int>();
                for (int y = rd.y - 1; y <= rd.y + rd.h - 2; y++) for (int x = rd.x; x < rd.x + rd.w; x++) if (m.In(x, y)) cells.Add(m.I(x, y));
                if (!rv.painted) AddFacadeFogCells(rd, sr.sprite.texture, m, cells);
                for (int y = rd.y; y < rd.y + rd.h; y++) for (int x = rd.x; x < rd.x + rd.w; x++) if (x == rd.x || y == rd.y || x == rd.x + rd.w - 1 || y == rd.y + rd.h - 1) walls.Add(m.I(x, y));
                rv.cells = cells.ToArray(); rv.walls = walls.ToArray();
                var front = rd.doorSide == 0 ? new P2(rd.doorX, rd.doorY - 1) : rd.doorSide == 1 ? new P2(rd.doorX + 1, rd.doorY) : rd.doorSide == 3 ? new P2(rd.doorX - 1, rd.doorY) : new P2(rd.doorX, rd.doorY + 1);
                rv.refCell = m.In(front.x, front.y) ? m.I(front.x, front.y) : -1;
                roofViews.Add(rv);
            }
            UpdateRoofTargets(true);
        }

        // Wyższa część wieży zachowuje widoczność przedniej ściany także ponad rzutem budynku.
        static void AddFacadeFogCells(RoofDef roof, Texture2D texture, MapGrid map, List<int> cells)
        {
            int ppu = SpriteLib.PPU;
            if (!texture.isReadable || texture.width != roof.w * ppu) return;
            var pixels = texture.GetPixels32();
            int front = roof.y + roof.h - 1;
            for (int y = roof.y - 2; y >= 0; y--)
            {
                int bottom = (front - y) * ppu;
                if (bottom >= texture.height) break;
                int top = Mathf.Min(texture.height, bottom + ppu);
                for (int col = 0; col < roof.w; col++)
                {
                    bool covers = false;
                    for (int py = bottom; py < top && !covers; py++)
                        for (int px = col * ppu; px < (col + 1) * ppu; px++)
                            if (pixels[py * texture.width + px].a != 0) { covers = true; break; }
                    if (covers) cells.Add(map.I(roof.x + col, y));
                }
            }
        }

        /// <summary>Dach znika, gdy gracz jest w budynku; prześwituje, gdy gracz stoi przy boku lub tyle budynku.</summary>
        void UpdateRoofTargets(bool snap)
        {
            if (game.player == null) return;
            var p = game.player.Pos;
            foreach (var rv in roofViews)
            {
                var d = rv.def;
                int dist = d.Dist(p.x, p.y);
                // w środku – dach znika; tuż przy bocznej lub tylnej ścianie – blednie (widać mury i drzwi), jak w grach z widokiem 3/4;
                // przed frontem (od południa) dach zostaje, bo fasadę i drzwi widać i tak
                bool atFront = d.mat != RoofDef.BoneCanopy && p.y >= d.y + d.h - 1;
                bool behindFacade = !rv.painted && p.y < d.y && p.x >= d.x && p.x < d.x + d.w
                    && (d.y + d.h - 1 - p.y) * SpriteLib.PPU < rv.sr.sprite.texture.height;
                rv.target = dist == 0 ? 0f : (behindFacade || dist <= 2 && !atFront) ? 0.3f : 1f;
                if (snap) rv.alpha = rv.target;
            }
        }

        /// <summary>Czy pole jest teraz przykryte widocznym dachem (np. dla dymków i ukrywania postaci w domach).</summary>
        public bool RoofCovers(int x, int y)
        {
            foreach (var rv in roofViews) if (rv.Shown && rv.def.Covers(x, y)) return true;
            return false;
        }

        /// <summary>Nazwa budynku pod kursorem, gdy widać jego dach.</summary>
        public string RoofName(int x, int y)
        {
            foreach (var rv in roofViews) if (rv.Shown && rv.sr.enabled && (rv.def.Covers(x, y) || (y == rv.def.y - 1 && x >= rv.def.x && x < rv.def.x + rv.def.w))) return rv.def.name;
            return null;
        }

        bool RoofVisible(RoofView rv, Level lv, out bool explored)
        {
            var m = lv.map; bool vis = false; explored = false;
            foreach (var i in rv.walls) { if (m.visible[i]) { vis = true; explored = true; break; } if (m.explored[i]) explored = true; }
            return vis;
        }

        SpriteRenderer FeatureRenderer(int i)
        {
            while (featurePool.Count <= i)
            {
                var g = new GameObject("f");
                g.transform.SetParent(featureRoot, false);
                var sr = g.AddComponent<SpriteRenderer>();
                Mat(sr);
                featurePool.Add(sr);
            }
            return featurePool[i];
        }

        static readonly string[] RailSprites = { "ship_rail_south", "ship_rail_east", "ship_rail_north", "ship_rail_west" };

        void AddShipRails(MapGrid map, int x, int y, ref int nextRenderer)
        {
            for (int i = 0; i < P2.Dirs4.Length; i++)
            {
                var direction = P2.Dirs4[i];
                int nx = x + direction.x, ny = y + direction.y;
                if (!map.In(nx, ny) || !map.G(nx, ny).water) continue;
                var rail = FeatureRenderer(nextRenderer++);
                rail.sprite = SpriteLib.Get("tiles", RailSprites[i]);
                rail.transform.position = W(x, y);
                rail.sortingOrder = y * 4;
                rail.color = Color.white;
                rail.gameObject.SetActive(true);
            }
        }

        string SpriteNameFor(string cat, string name, int variant)
        {
            if (variant > 0 && SpriteLib.Has(cat, name + "_" + variant)) return name + "_" + variant;
            return name;
        }

        static Color SeasonTint(string god)
        {
            switch (god)
            {
                case "vinri": return new Color(0.92f, 1.0f, 0.9f);
                case "tigarus": return new Color(1.0f, 1.0f, 0.82f);
                case "pansus": return new Color(1.0f, 0.92f, 0.7f);
                case "buaan": return new Color(1.0f, 0.82f, 0.62f);
                case "orillan": return new Color(0.88f, 0.94f, 1.0f);
            }
            return Color.white;
        }

        TileBase TileFor(TileDef d, int variant, string spriteOverride = null)
        {
            string baseName = spriteOverride ?? d.sprite ?? d.id;
            bool animated = SpriteLib.Has("tiles", baseName + "_f1");
            string name = animated ? baseName : SpriteNameFor("tiles", baseName, variant);
            string key = name + (d.seasonal ? "@" + shownSeason : "");
            if (tileCache.TryGetValue(key, out var t)) return t;
            var col = d.seasonal ? SeasonTint(shownSeason) : Color.white;
            if (animated)
            {
                var fr = new List<Sprite> { SpriteLib.Get("tiles", baseName) };
                for (int i = 1; i <= 7 && SpriteLib.Has("tiles", baseName + "_f" + i); i++) fr.Add(SpriteLib.Get("tiles", baseName + "_f" + i));
                var at = ScriptableObject.CreateInstance<AnimTile>();
                at.frames = fr.ToArray();
                at.speed = d.id == "lava" ? 2f : (d.deep ? 2.2f : 3f);
                at.color = col;
                t = at;
            }
            else
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = SpriteLib.Get("tiles", name);
                tile.color = col;
                tile.flags = TileFlags.None;
                t = tile;
            }
            tileCache[key] = t;
            return t;
        }

        TileBase OverlayTile(TileDef top, int bits, bool baseIsWater)
        {
            var spr = TerrainBlend.Overlay(top.sprite ?? top.id, bits, baseIsWater, top.water);
            if (spr == null) return null;
            if (overlayTiles.TryGetValue(spr, out var t) && t != null)
            {
                if (top.seasonal) t.color = SeasonTint(shownSeason);
                return t;
            }
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = spr;
            t.color = top.seasonal ? SeasonTint(shownSeason) : Color.white;
            t.flags = TileFlags.None;
            overlayTiles[spr] = t;
            return t;
        }

        // ------------------------------------------------------------------ autotile ścian, skał, palisad i płotów
        static readonly HashSet<string> WallIds = new HashSet<string> { "wall_wood", "wall_stone", "wall_sandstone", "wall_ice", "crypt_wall", "ruin_wall", "ruin_wall_sand" };

        static string Group(TileDef f)
        {
            if (f == null) return null;
            string id = f.id;
            if (id.EndsWith("_window")) id = id.Substring(0, id.Length - 7);
            if (WallIds.Contains(id)) return "wall";
            if (id == "rock_wall" || id == "mountain_wall" || id == "basalt_wall") return "rock";
            if (id == "palisade" || id == "fence") return id;
            return null;
        }

        bool Connected(MapGrid m, int x, int y, string g, bool horizontal)
        {
            if (!m.In(x, y)) return true;
            if (m.feature[m.I(x, y)] != 0 && Group(m.F(x, y)) == g) return true;
            if ((g == "wall" || g == "rock") && horizontal && doorCells.Contains(m.I(x, y))) return true;
            return false;
        }

        string FeatureSpriteName(int x, int y, TileDef f, int variant)
        {
            string name = f.sprite ?? f.id;
            string g = Group(f);
            var m = game.level.map;
            if (g == null) return SpriteNameFor("tiles", name, variant);
            int mask = (Connected(m, x, y - 1, g, false) ? 1 : 0) | (Connected(m, x + 1, y, g, true) ? 2 : 0)
                     | (Connected(m, x, y + 1, g, false) ? 4 : 0) | (Connected(m, x - 1, y, g, true) ? 8 : 0);
            if (g == "wall" || g == "rock")
            {
                if (variant > 0 && SpriteLib.Has("tiles", name + "_" + variant + "_a" + mask)) return name + "_" + variant + "_a" + mask;
                if (SpriteLib.Has("tiles", name + "_a" + mask)) return name + "_a" + mask;
                if (name.EndsWith("_window"))
                {
                    string b = name.Substring(0, name.Length - 7) + "_a" + mask;
                    if (SpriteLib.Has("tiles", b)) return b;
                }
                return SpriteNameFor("tiles", name, variant);
            }
            bool vertical = (mask & 5) != 0 && (mask & 10) == 0;
            if (g == "palisade" && vertical)
            {
                string v = (mask & 4) != 0 ? "palisade_v" : "palisade_vb";
                if (SpriteLib.Has("tiles", v)) return v;
            }
            if (g == "fence" && vertical && SpriteLib.Has("tiles", "fence_v")) return "fence_v";
            return SpriteNameFor("tiles", name, variant);
        }

        // ------------------------------------------------------------------ animacje klatkowe (płomienie, wiatr)
        void RegisterFrames(SpriteRenderer sr, string cat, string name, int seed)
        {
            if (!SpriteLib.Has(cat, name + "_f1")) return;
            var fr = new List<Sprite> { SpriteLib.Get(cat, name) };
            for (int i = 1; i <= 7 && SpriteLib.Has(cat, name + "_f" + i); i++) fr.Add(SpriteLib.Get(cat, name + "_f" + i));
            bool sway = name.StartsWith("tree") || name.StartsWith("reeds") || name.StartsWith("crops") || name.StartsWith("bush") || name.StartsWith("banner");
            var fa = new FrameAnim { sr = sr, frames = fr.ToArray(), phase = (seed * 0.6180339f) % 1f * 10f };
            if (sway && fr.Count >= 3) { fa.order = new[] { 0, 1, 0, 2 }; fa.fps = name.StartsWith("tree") ? 1.3f : 2f; }
            else { fa.order = new int[fr.Count]; for (int i = 0; i < fr.Count; i++) fa.order[i] = i; fa.fps = 7f; }
            frameAnims.Add(fa);
        }

        // ================================================================== odświeżanie po turze
        public void Refresh(bool snap = false)
        {
            var lv = game.level;
            if (lv == null) return;
            if (lv != shownLevel) { Rebuild(); return; }
            var m = lv.map;
            UpdateRoofTargets(snap);
            // obiekty
            foreach (var o in lv.objects)
            {
                if (!objectViews.TryGetValue(o.id, out var ov))
                {
                    var g = new GameObject("o");
                    g.transform.SetParent(objectRoot, false);
                    ov = new ObjView { sr = g.AddComponent<SpriteRenderer>() };
                    Mat(ov.sr);
                    objectViews[o.id] = ov;
                    ov.sr.transform.position = W(o.x, o.y);
                }
                var sr = ov.sr;
                bool explored = m.explored[m.I(o.x, o.y)];
                bool hidden = o.kind == "trap" && !Game.TrapVisible(o);
                sr.enabled = explored && !hidden;
                string spr = o.sprite;
                if (o.kind == "door" && SideDoor(m, o.x, o.y) && SpriteLib.Has("objects", o.sprite + "_side")) spr += "_side";
                if ((o.kind == "door" || o.kind == "chest" || o.data == "arena_portcullis") && o.open) spr += "_open";
                if ((o.kind == "plant" || o.kind == "mine") && o.used) spr += "_used";
                if (!SpriteLib.Has("objects", spr)) spr = o.sprite;
                if (ov.spr != spr)
                {
                    bool wasDoor = ov.spr != null && (o.kind == "door" || o.data == "arena_portcullis");
                    bool hadSpr = ov.spr != null;
                    ov.spr = spr;
                    sr.sprite = SpriteLib.Get("objects", spr);
                    if (ov.anim != null) { frameAnims.Remove(ov.anim); ov.anim = null; }
                    int before = frameAnims.Count;
                    RegisterFrames(sr, "objects", spr, o.id * 31);
                    if (frameAnims.Count > before) ov.anim = frameAnims[frameAnims.Count - 1];
                    if (wasDoor && m.visible[m.I(o.x, o.y)]) { Puff(W(o.x, o.y) + new Vector3(0, -0.3f, 0), new Color(0.75f, 0.68f, 0.55f, 0.8f), 5); root.audioManager?.Play(o.open ? "door_open" : "door_close", Near(o.Pos(), true) * 0.8f); }
                    else if (hadSpr && o.kind == "chest" && o.open && m.visible[m.I(o.x, o.y)]) root.audioManager?.Play("chest", Near(o.Pos(), true) * 0.8f);
                }
                sr.color = (o.kind == "plant" || o.kind == "mine") && o.used && !SpriteLib.Has("objects", o.sprite + "_used") ? new Color(0.5f, 0.45f, 0.4f) : (o.kind == "altar" && o.used ? new Color(0.4f, 0.4f, 0.4f) : o.kind == "trap" && o.used ? new Color(0.5f, 0.48f, 0.46f, 0.75f) : Color.white);
                bool flat = o.kind == "plant" || o.kind == "channel" || o.kind == "stairs_down" || o.kind == "stairs_up" || o.kind == "exit" || o.kind == "portal";
                bool onTree = o.kind == "plant" && m.FId(o.x, o.y)?.StartsWith("tree_", System.StringComparison.Ordinal) == true;
                // Środek Wrót zachodzi na monolity. Przy tym samym sortowaniu zmienne granice klatek zamieniały ich kolejność.
                bool gateCenter = o.sprite == "death_gate" || o.sprite == "death_gate_sealed";
                // Pułapki leżą nad podłożem, poniżej cieni, dekoracji i przedmiotów.
                sr.sortingOrder = o.kind == "trap" ? -901 : o.y * 4 + (onTree ? 2 : flat || gateCenter ? 0 : 1);
            }
            // obiekty usunięte z poziomu (np. rozbrojone lub uruchomione pułapki) – sprzątamy ich widoki
            {
                liveObjIds.Clear(); goneObjIds.Clear();
                foreach (var o in lv.objects) liveObjIds.Add(o.id);
                foreach (var kv in objectViews) if (!liveObjIds.Contains(kv.Key)) goneObjIds.Add(kv.Key);
                foreach (int id in goneObjIds)
                {
                    var ov = objectViews[id];
                    if (ov.anim != null) frameAnims.Remove(ov.anim);
                    Object.Destroy(ov.sr.gameObject);
                    objectViews.Remove(id);
                }
            }
            // przedmioty na ziemi
            int ii = 0;
            foreach (var gi in lv.items)
            {
                if (!m.visible[m.I(gi.x, gi.y)] && !m.explored[m.I(gi.x, gi.y)]) continue;
                while (itemPool.Count <= ii)
                {
                    var g = new GameObject("i"); g.transform.SetParent(itemRoot, false);
                    var nsr = g.AddComponent<SpriteRenderer>(); Mat(nsr); itemPool.Add(nsr);
                }
                var sr = itemPool[ii++];
                var d = game.db.Item(gi.stack.id);
                sr.sprite = SpriteLib.Get("items", gi.stack.id == "gold" ? "gold" : d?.icon ?? gi.stack.id);
                sr.transform.position = W(gi.x, gi.y) + new Vector3(0, -0.1f, 0);
                sr.transform.localScale = new Vector3(0.6f, 0.6f, 1);
                sr.sortingOrder = gi.y * 4;
                sr.gameObject.SetActive(true);
            }
            for (int k = ii; k < itemPool.Count; k++) itemPool[k].gameObject.SetActive(false);
            // istoty
            var alive = new HashSet<int>();
            foreach (var a in lv.actors)
            {
                if (a.dead) continue;
                alive.Add(a.uid);
                if (!actorViews.TryGetValue(a.uid, out var av))
                {
                    av = NewActorView(a);
                    actorViews[a.uid] = av;
                    av.pos = av.from = av.to = W(a.x, a.y);
                    av.grid = a.Pos;
                }
                if (av.grid != a.Pos)
                {
                    int dist = P2.Cheb(av.grid, a.Pos);
                    bool charge = false;
                    if (!snap)
                        foreach (var e in game.fx)
                            if (e.kind == "dash" && e.actorUid == a.uid && e.to == a.Pos) { charge = true; break; }
                    if (snap || (dist > 2 && !charge)) { av.pos = av.from = av.to = W(a.x, a.y); av.moveT = 1f; }
                    else
                    {
                        av.from = av.pos; av.to = W(a.x, a.y); av.moveT = 0f;
                        if (av.dragon) av.stride = 1 - av.stride;
                        if (av.walks)
                        {
                            av.walkStart = av.nextFoot;
                            av.nextFoot ^= dist & 1;
                            av.walkSteps = dist;
                        }
                        av.moveDur = charge ? 0.12f + 0.035f * dist : av.seaDragon ? 0.25f : av.dragon ? 0.19f : a == game.player ? 0.11f : 0.14f;
                    }
                    av.grid = a.Pos;
                }
                if (snap) { av.pos = av.from = av.to = W(a.x, a.y); av.moveT = 1f; }
                if (av.moveT >= 1f && av.walkFrames != null) av.sr.sprite = av.still;
                av.actor = a;
                string spr = ActorSprite(a);
                if (av.sprite != spr)
                {
                    av.sprite = spr;
                    av.still = av.sr.sprite = ActorSpriteObj(a, spr);
                    av.walkFrames = null;
                    av.flightFrames = av.flying ? SpriteLib.FlightFrames(spr, av.still) : null;
                    if (av.flightFrames != null)
                        av.wingbeats = spr switch
                        {
                            "rogodziob" => 1.55f,
                            "wywerna" => 1.35f,
                            "lisciopior" => 2.05f,
                            "thought_thief" => 2.35f,
                            "cave_bat" => 2.7f,
                            "krwiopij" => 3.2f,
                            _ => 2f,
                        };
                    if (av.dragon && !av.seaDragon)
                        av.groundOffset = DragonFeetY - (spr == "white_dragon" ? 3f / SpriteLib.PPU : 0f);
                    if (av.dragon)
                    {
                        av.strides = new Sprite[4];
                        for (int i = 0; i < av.strides.Length; i++)
                            av.strides[i] = SpriteLib.Get("actors", spr + "_move" + (i + 1), false) ?? av.still;
                    }
                }
                bool vis = a == game.player || (game.CanSee(a) && !RoofCovers(a.x, a.y));
                av.visible = vis;
                if (vis && av.walks && av.moveT < 1f)
                    av.walkFrames ??= WalkSprites.Get(av.still);
                av.go.SetActive(vis);
                av.shadow.gameObject.SetActive(vis && !av.seaDragon);
                av.sr.flipX = a.flipX;
                av.sr.sortingOrder = a.y * 4 + 2;
                av.hpBg.sortingOrder = 31000; av.hpFg.sortingOrder = 31001;
                int hp = game.ActorHp(a), max = game.ActorMaxHp(a);
                bool showHp = a != game.player && vis && (hp < max || game.IsHostileToPlayer(a)) && max > 0;
                av.hpBg.gameObject.SetActive(showHp);
                av.hpFg.gameObject.SetActive(showHp);
                if (showHp)
                {
                    float f = Mathf.Clamp01(hp / (float)max);
                    float top = 0.55f * TallFactor(av);
                    av.hpBg.transform.localPosition = new Vector3(0, top, 0);
                    av.hpFg.transform.localScale = new Vector3(0.8f * f, 0.08f, 1);
                    av.hpFg.transform.localPosition = new Vector3(-0.4f + 0.4f * f, top, 0);
                    av.hpFg.color = game.IsHostileToPlayer(a) ? Color.Lerp(new Color(0.95f, 0.55f, 0.1f), new Color(0.85f, 0.15f, 0.15f), f) : new Color(0.3f, 0.8f, 0.3f);
                }
                Color tint = Color.white;
                if (a is MonsterActor ma && !string.IsNullOrEmpty(ma.def.color)) tint = SpriteLib.Hex(ma.def.color);
                if (a.Has("stealth")) tint.a = 0.55f;
                if (a.Has("frozen") || a.Has("chill")) tint *= new Color(0.75f, 0.9f, 1.2f, 1);
                if (a.Has("burning")) tint *= new Color(1.2f, 0.85f, 0.7f, 1);
                if (a.Has("stoneskin")) tint *= new Color(0.85f, 0.8f, 0.75f, 1);
                if (a.Has("poison")) tint *= new Color(0.85f, 1.1f, 0.8f, 1);
                av.tint = tint;
                float sc = a is MonsterActor mm ? mm.def.scale : 1f;
                av.scale = sc;
                av.go.transform.localScale = new Vector3(sc, sc, 1);
            }
            var gone = new List<int>();
            foreach (var kv in actorViews) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                var av = actorViews[id];
                actorViews.Remove(id);
                if (av.visible && av.go != null)
                {
                    // martwe istoty rdzeń usuwa z listy od razu – o śmierci mówi zdarzenie „death” w kolejce efektów
                    bool killed = (av.actor != null && av.actor.dead) || DeathFxAt(av.grid);
                    StartDying(av, killed, av.actor);
                }
                else { Object.Destroy(av.go); if (av.shadow != null) Object.Destroy(av.shadow.gameObject); }
            }
            UpdateLighting();
        }

        bool DeathFxAt(P2 p)
        {
            foreach (var e in game.fx) if (e.kind == "death" && e.to == p) return true;
            return false;
        }

        bool SideDoor(MapGrid m, int x, int y)
        {
            bool WallAt(int wy) => m.In(x, wy) && Group(m.F(x, wy)) is "wall" or "rock";
            return WallAt(y - 1) && WallAt(y + 1);
        }

        float TallFactor(ActorView av) => av.still != null ? Mathf.Max(1f, av.still.bounds.size.y) : 1f;   // w polach – także dla grafik o większej gęstości

        ActorView NewActorView(Actor a)
        {
            var av = new ActorView { walks = true };
            if (a is MonsterActor monster)
            {
                av.flying = monster.def.tags.Contains("flying");
                av.dragon = monster.def.tags.Contains("dragon");
                av.seaDragon = monster.def.id == "sea_dragon";
                av.walks = !av.flying && !av.dragon && !monster.def.tags.Contains("static");
            }
            av.go = new GameObject("a" + a.uid);
            av.go.transform.SetParent(actorRoot, false);
            av.sr = av.go.AddComponent<SpriteRenderer>();
            Mat(av.sr);
            var bg = new GameObject("hpbg"); bg.transform.SetParent(av.go.transform, false);
            av.hpBg = bg.AddComponent<SpriteRenderer>(); av.hpBg.sprite = SpriteLib.Square; av.hpBg.color = new Color(0, 0, 0, 0.7f); Mat(av.hpBg);
            bg.transform.localScale = new Vector3(0.84f, 0.12f, 1); bg.transform.localPosition = new Vector3(0, 0.55f, 0);
            var fg = new GameObject("hpfg"); fg.transform.SetParent(av.go.transform, false);
            av.hpFg = fg.AddComponent<SpriteRenderer>(); av.hpFg.sprite = SpriteLib.Square; Mat(av.hpFg);
            var sh = new GameObject("shadow"); sh.transform.SetParent(actorRoot, false);
            av.shadow = sh.AddComponent<SpriteRenderer>(); av.shadow.sprite = SpriteLib.Shadow; av.shadow.sortingOrder = -900; Mat(av.shadow);
            av.phase = (a.uid * 0.37f) % 1f;
            return av;
        }

        string ActorSprite(Actor a)
        {
            if (a == game.player)
            {
                var c = game.state.pc;
                return "pc_" + c.race + "_" + c.profession + "_" + c.gender;
            }
            if (a is NpcActor n) return n.paladin ? "paladin" : LookSprites.NpcKey(n, game.db);   // paladyn przy tronie ma własną grafikę
            return a.Sprite;
        }

        Sprite ActorSpriteObj(Actor a, string spr)
        {
            if (a == game.player) return root.PlayerSprite();
            if (a is NpcActor n) return n.paladin ? SpriteLib.Get("actors", "paladin") : LookSprites.ForNpc(n, game.db);
            if (a is MonsterActor md && md.def.density > 1) return SpriteLib.GetDense("actors", spr, md.def.density);
            return SpriteLib.Get("actors", spr);
        }

        void StartDying(ActorView av, bool killed, Actor a)
        {
            if (av.hpBg != null) av.hpBg.gameObject.SetActive(false);
            if (av.hpFg != null) av.hpFg.gameObject.SetActive(false);
            var d = new Dying { av = av, t = 0, dur = killed ? 0.75f : 0.4f, fall = killed, dir = av.sr.flipX ? 1f : -1f };
            dying.Add(d);
            if (killed)
            {
                Color c = new Color(0.55f, 0.06f, 0.06f, 1f);
                if (a is MonsterActor m)
                {
                    if (m.def.tags.Contains("undead")) c = new Color(0.85f, 0.83f, 0.75f, 1f);
                    else if (m.def.tags.Contains("elemental") || m.def.tags.Contains("spirit")) c = new Color(0.6f, 0.8f, 1f, 1f);
                    else if (m.def.tags.Contains("plant")) c = new Color(0.35f, 0.55f, 0.2f, 1f);
                }
                Burst(av.pos + new Vector3(0, 0.1f, 0), c, 14, 2.2f, 0.7f, 6f);
            }
        }

        // ================================================================== światło
        void BuildLights()
        {
            lights.Clear();
            var lv = game.level;
            lightSources = lv?.Lights();
            if (lv == null) return;
            var m = lv.map;
            foreach (var l in lightSources)
            {
                int r = Mathf.CeilToInt(l.radius);
                Fov.Compute(lv, l.x, l.y, r, tmpVis);
                var idx = new List<int>(); var w = new List<float>();
                for (int y = Mathf.Max(0, l.y - r); y <= Mathf.Min(m.h - 1, l.y + r); y++)
                    for (int x = Mathf.Max(0, l.x - r); x <= Mathf.Min(m.w - 1, l.x + r); x++)
                    {
                        int i = m.I(x, y);
                        if (!tmpVis[i]) continue;
                        float d = Mathf.Sqrt((x - l.x) * (x - l.x) + (y - l.y) * (y - l.y));
                        float k = Mathf.Clamp01(1f - d / l.radius);
                        if (k <= 0) continue;
                        k = k * k * (3f - 2f * k);
                        idx.Add(i); w.Add(k * l.intensity);
                    }
                lights.Add(new LightRt { idx = idx.ToArray(), w = w.ToArray(), col = SpriteLib.Hex(l.color), flicker = l.flicker, fire = l.fire, phase = (l.x * 1.7f + l.y * 3.1f) % 6.28f, pos = W(l.x, l.y), radius = l.radius });
            }
        }

        public void AddDynamicLight(Vector3 pos, Color col, float radius, float life, float power = 1f)
        {
            dynLights.Add(new DynLight { pos = pos, col = col, radius = radius, life = life, power = power });
        }

        void UpdateLighting()
        {
            var lv = game.level;
            if (lv == null || fogTex == null || lightAcc == null) return;
            if (!ReferenceEquals(lightSources, lv.Lights())) BuildLights();
            var m = lv.map;
            float t = Time.time;
            float day = lv.dark ? 0f : Calendar.Daylight(game.state.time);
            float moon = Calendar.FullMoon(game.state.time) ? 0.36f : 0.22f;
            float ambient = lv.dark ? 0.07f : Mathf.Max(moon, day);
            float lightRad = game.stats.Mod("light");
            float darkv = game.stats.Mod("darkvision");
            if (lightRad <= 0) lightRad = 2.5f + darkv * 0.6f;
            if (darkv > 0) ambient = Mathf.Max(ambient, Mathf.Min(0.45f, darkv * 0.12f));
            if (lv.settlement && !lv.dark) ambient = Mathf.Max(ambient, 0.3f);   // latarnie i okna w osadach
            float dusk = lv.dark ? 0f : Mathf.Clamp01(1f - Mathf.Abs(day * 2f - 1f)) * (day > 0.02f && day < 0.98f ? 1f : 0f);
            // kolory: noc – granat, zmierzch – ciepły fiolet, loch – czerń, kraina umarłych – fiolet
            Color nightCol = lv.isDeathRealm ? new Color(0.14f, 0.05f, 0.2f) : (lv.dark ? new Color(0.02f, 0.02f, 0.035f) : new Color(0.03f, 0.05f, 0.14f));
            Color duskCol = new Color(0.32f, 0.12f, 0.16f);
            Color darkCol = Color.Lerp(nightCol, duskCol, dusk * 0.6f);
            Color biomeTint = Color.white;
            if (!string.IsNullOrEmpty(lv.ambient)) biomeTint = SpriteLib.Hex(lv.ambient);
            float hazeA = Mathf.Clamp01(1f - (biomeTint.r + biomeTint.g + biomeTint.b) / 3f) * 0.9f;
            System.Array.Clear(lightAcc, 0, lightAcc.Length);
            System.Array.Clear(lightR, 0, lightR.Length); System.Array.Clear(lightG, 0, lightG.Length); System.Array.Clear(lightB, 0, lightB.Length);
            foreach (var l in lights)
            {
                float f = l.flicker ? 0.86f + 0.08f * Mathf.Sin(t * 7.3f + l.phase) + 0.05f * Mathf.Sin(t * 13.7f + l.phase * 2.3f) + 0.03f * Mathf.Sin(t * 23.1f + l.phase * 0.7f) : 0.97f + 0.03f * Mathf.Sin(t * 1.3f + l.phase);
                for (int k = 0; k < l.idx.Length; k++)
                {
                    int i = l.idx[k];
                    float v = l.w[k] * f;
                    lightAcc[i] += v; lightR[i] += v * l.col.r; lightG[i] += v * l.col.g; lightB[i] += v * l.col.b;
                }
            }
            // pochodnia gracza (płynnie podąża za postacią)
            var pv = PlayerVisualPos();
            float tpx = pv.x, tpy = -pv.y;
            float torchFl = 0.92f + 0.05f * Mathf.Sin(t * 9.1f) + 0.03f * Mathf.Sin(t * 17.3f);
            int pr = Mathf.CeilToInt(lightRad + 1);
            int pxi = Mathf.RoundToInt(tpx), pyi = Mathf.RoundToInt(tpy);
            for (int y = Mathf.Max(0, pyi - pr); y <= Mathf.Min(m.h - 1, pyi + pr); y++)
                for (int x = Mathf.Max(0, pxi - pr); x <= Mathf.Min(m.w - 1, pxi + pr); x++)
                {
                    int i = m.I(x, y);
                    if (!m.visible[i]) continue;
                    float d = Mathf.Sqrt((x - tpx) * (x - tpx) + (y - tpy) * (y - tpy));
                    float v = Mathf.Clamp01(1.15f - d / Mathf.Max(1f, lightRad)) * torchFl;
                    if (v <= 0) continue;
                    float warm = lv.dark || day < 0.5f ? 0.55f : 0.2f;
                    lightAcc[i] += v; lightR[i] += v * 1f * warm; lightG[i] += v * 0.72f * warm; lightB[i] += v * 0.42f * warm;
                }
            // błyskolot-towarzysz: chodzące, zielonkawe światło z jego pola
            var petLight = game.stats.companionLight > 0 ? game.CompanionActor : null;
            if (petLight != null)
            {
                float lr = game.stats.companionLight;
                float pulse = 0.9f + 0.1f * Mathf.Sin(t * 2.3f);
                int cr = Mathf.CeilToInt(lr + 1);
                for (int y = Mathf.Max(0, petLight.y - cr); y <= Mathf.Min(m.h - 1, petLight.y + cr); y++)
                    for (int x = Mathf.Max(0, petLight.x - cr); x <= Mathf.Min(m.w - 1, petLight.x + cr); x++)
                    {
                        int i = m.I(x, y);
                        if (!m.visible[i]) continue;
                        float d = Mathf.Sqrt((x - petLight.x) * (x - petLight.x) + (y - petLight.y) * (y - petLight.y));
                        float v = Mathf.Clamp01(1.1f - d / Mathf.Max(1f, lr)) * pulse;
                        if (v <= 0) continue;
                        lightAcc[i] += v; lightR[i] += v * 0.35f; lightG[i] += v * 0.75f; lightB[i] += v * 0.55f;
                    }
            }
            // rozbłyski zaklęć
            foreach (var dl in dynLights)
            {
                float k0 = Mathf.Clamp01(1f - dl.t / dl.life) * dl.power;
                int r = Mathf.CeilToInt(dl.radius);
                int cx = Mathf.RoundToInt(dl.pos.x), cy = Mathf.RoundToInt(-dl.pos.y);
                for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(m.h - 1, cy + r); y++)
                    for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(m.w - 1, cx + r); x++)
                    {
                        int i = m.I(x, y);
                        float d = Mathf.Sqrt((x - dl.pos.x) * (x - dl.pos.x) + (y + dl.pos.y) * (y + dl.pos.y));
                        float v = Mathf.Clamp01(1f - d / dl.radius) * k0;
                        if (v <= 0) continue;
                        lightAcc[i] += v; lightR[i] += v * dl.col.r; lightG[i] += v * dl.col.g; lightB[i] += v * dl.col.b;
                    }
            }
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int i = m.I(x, y);
                    if (!m.explored[i]) { fogPixels[i] = new Color32(0, 0, 0, 255); continue; }
                    if (!m.visible[i])
                    {
                        // zapamiętany teren: przygaszony, chłodny
                        fogPixels[i] = new Color32(6, 8, 16, (byte)(lv.dark ? 205 : 175));
                        continue;
                    }
                    float la = Mathf.Min(1.4f, lightAcc[i]);
                    float bright = 1f - (1f - ambient) * (1f - Mathf.Min(1f, la));
                    float darkA = (1f - bright) * (lv.dark ? 0.86f : 0.86f);
                    float glowA = Mathf.Min(1f, la) * 0.24f * (1f - ambient * 0.85f);
                    Color glowCol = la > 0.001f ? new Color(lightR[i] / lightAcc[i], lightG[i] / lightAcc[i], lightB[i] / lightAcc[i]) : Color.black;
                    float hA = hazeA * (1f - darkA);
                    float A = darkA + glowA * (1f - darkA) + hA * (1f - darkA) * 0.5f;
                    if (A <= 0.003f) { fogPixels[i] = new Color32(0, 0, 0, 0); continue; }
                    float r = (darkCol.r * darkA + glowCol.r * glowA * (1f - darkA) + biomeTint.r * 0.35f * hA * 0.5f) / A;
                    float g = (darkCol.g * darkA + glowCol.g * glowA * (1f - darkA) + biomeTint.g * 0.35f * hA * 0.5f) / A;
                    float b = (darkCol.b * darkA + glowCol.b * glowA * (1f - darkA) + biomeTint.b * 0.35f * hA * 0.5f) / A;
                    fogPixels[i] = new Color32((byte)(Mathf.Clamp01(r) * 255), (byte)(Mathf.Clamp01(g) * 255), (byte)(Mathf.Clamp01(b) * 255), (byte)(Mathf.Clamp01(A) * 255));
                }
            // dachy: przykryte pola mają jasność dachu (widocznego z zewnątrz), a nie ukrytego wnętrza
            foreach (var rv in roofViews)
            {
                if (rv.alpha < 0.5f) continue;
                bool vis = RoofVisible(rv, lv, out bool expl);
                Color32 c;
                if (!expl) c = new Color32(0, 0, 0, 255);
                else if (!vis) c = new Color32(6, 8, 16, (byte)(lv.dark ? 205 : 175));
                else
                {
                    int ri = rv.refCell;
                    float la = ri >= 0 && m.visible[ri] ? Mathf.Min(1.2f, lightAcc[ri]) * 0.8f : 0f;
                    float bright = 1f - (1f - ambient) * (1f - Mathf.Min(1f, la));
                    float darkA = (1f - bright) * 0.86f;
                    float glowA = Mathf.Min(1f, la) * 0.2f * (1f - ambient * 0.85f);
                    Color glowCol = la > 0.001f ? new Color(lightR[ri] / lightAcc[ri], lightG[ri] / lightAcc[ri], lightB[ri] / lightAcc[ri]) : Color.black;
                    float hA = hazeA * (1f - darkA);
                    float A = darkA + glowA * (1f - darkA) + hA * (1f - darkA) * 0.5f;
                    if (A <= 0.003f) c = new Color32(0, 0, 0, 0);
                    else
                    {
                        float r = (darkCol.r * darkA + glowCol.r * glowA * (1f - darkA) + biomeTint.r * 0.35f * hA * 0.5f) / A;
                        float g = (darkCol.g * darkA + glowCol.g * glowA * (1f - darkA) + biomeTint.g * 0.35f * hA * 0.5f) / A;
                        float b = (darkCol.b * darkA + glowCol.b * glowA * (1f - darkA) + biomeTint.b * 0.35f * hA * 0.5f) / A;
                        c = new Color32((byte)(Mathf.Clamp01(r) * 255), (byte)(Mathf.Clamp01(g) * 255), (byte)(Mathf.Clamp01(b) * 255), (byte)(Mathf.Clamp01(A) * 255));
                    }
                }
                foreach (var i in rv.cells) fogPixels[i] = c;
            }
            fogTex.SetPixels32(fogPixels);
            fogTex.Apply();
        }

        /// <summary>Jasność pola 0..1 (światło dzienne + źródła) – np. do świetlików.</summary>
        float AmbientNow()
        {
            var lv = game.level;
            if (lv == null || lv.dark) return 0.05f;
            return Calendar.Daylight(game.state.time);
        }

        // ================================================================== klatka
        Transform arenaMarkings;
        bool archeryMarkings;

        void DrawArenaMarkings()
        {
            bool show = game.ArenaStationsVisible;
            if (arenaMarkings != null)
            {
                if (!show || archeryMarkings == game.ArenaArcheryLineVisible)
                {
                    if (arenaMarkings.gameObject.activeSelf != show) arenaMarkings.gameObject.SetActive(show);
                    return;
                }
                Object.Destroy(arenaMarkings.gameObject);
            }
            if (!show) return;
            archeryMarkings = game.ArenaArcheryLineVisible;
            arenaMarkings = Child(archeryMarkings ? "Linia strzelecka" : "Stanowiska zawodników");
            float front = game.ArenaContestLine + 0.5f;
            if (archeryMarkings)
            {
                Mark(game.ArenaContestCenter.x, front, Game.ArenaArcheryHalfWidth * 2 + 0.9f, 0.09f, new Color(0.56f, 0.40f, 0.26f));
                return;
            }
            for (int lane = 0; lane <= Game.ArenaRivalCount; lane++)
            {
                var p = game.ArenaStation(lane);
                float w = Game.ArenaStationHalfWidth * 2 + 0.9f;
                float back = p.y + 0.44f;
                Color chalk = lane == 0 ? new Color(1f, 0.79f, 0.35f) : new Color(0.71f, 0.85f, 0.89f);
                Color edge = new Color(chalk.r, chalk.g, chalk.b, 0.66f);
                float depth = back - front;
                float middle = (front + back) / 2;
                Mark(p.x, middle, w, depth, new Color(chalk.r, chalk.g, chalk.b, 0.09f));
                Mark(p.x - w / 2, middle, 0.09f, depth, edge);
                Mark(p.x + w / 2, middle, 0.09f, depth, edge);
                Mark(p.x, back, w, 0.09f, edge);
                Mark(p.x, front, w, 0.09f, edge);
            }

            void Mark(float x, float y, float w, float h, Color color)
            {
                var piece = new GameObject("Znak");
                piece.transform.SetParent(arenaMarkings, false);
                piece.transform.localPosition = new Vector3(x, -y, 0);
                piece.transform.localScale = new Vector3(w, h, 1);
                var sr = piece.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteLib.Square;
                sr.sortingOrder = -800;
                sr.color = color;
                Mat(sr);
            }
        }

        // pola zapowiedzianych ataków (oddech, wyładowanie, wybuch magmy) – pulsujące czerwone kafle
        readonly List<SpriteRenderer> dangerPool = new List<SpriteRenderer>();
        void DrawDangerTiles(float time)
        {
            var tiles = game.DangerTiles();
            var m = game.level.map;
            int used = 0;
            float a = 0.22f + 0.14f * Mathf.Sin(time * 9f);
            foreach (var p in tiles)
            {
                if (!m.In(p) || !m.visible[m.I(p.x, p.y)]) continue;
                if (used >= dangerPool.Count)
                {
                    var sr = NewFx(SpriteLib.Square, W(p));
                    sr.sortingOrder = 31400;
                    dangerPool.Add(sr);
                }
                var d = dangerPool[used++];
                d.gameObject.SetActive(true);
                d.transform.position = W(p);
                d.color = new Color(1f, 0.15f, 0.1f, a);
            }
            // Krąg ochronny kapłana – złote pola (pod czerwienią zapowiedzianych ataków)
            if (game.wards.Count > 0)
            {
                float wa = 0.16f + 0.06f * Mathf.Sin(time * 3f);
                foreach (var p in game.WardTiles())
                {
                    if (!m.In(p) || !m.visible[m.I(p.x, p.y)]) continue;
                    if (used >= dangerPool.Count)
                    {
                        var sr = NewFx(SpriteLib.Square, W(p));
                        sr.sortingOrder = 31400;
                        dangerPool.Add(sr);
                    }
                    var d = dangerPool[used++];
                    d.gameObject.SetActive(true);
                    d.transform.position = W(p);
                    d.color = new Color(1f, 0.85f, 0.35f, wa);
                }
            }
            for (int i = used; i < dangerPool.Count; i++) if (dangerPool[i] != null) dangerPool[i].gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (game.level == null) return;
            float time = Time.time;
            DrawArenaMarkings();
            DrawDangerTiles(time);
            // istoty: chód, lot, oddech, wypad i drżenie
            foreach (var a in game.level.actors)
            {
                if (!actorViews.TryGetValue(a.uid, out var av)) continue;
                bool rat = av.sprite == "rat";
                float hop = 0;
                if (av.moveT < 1f)
                {
                    av.moveT = Mathf.Min(1f, av.moveT + dt / av.moveDur);
                    float k = av.moveT * av.moveT * (3f - 2f * av.moveT);
                    av.pos = Vector3.Lerp(av.from, av.to, k);
                    if (!av.dragon && av.flightFrames == null && av.walkFrames == null)
                    {
                        float hopHeight = rat ? 1f / SpriteLib.PPU : av.flying ? 0.04f : 0.12f;
                        hop = Mathf.Sin(Mathf.PI * av.moveT) * hopHeight;
                    }
                }
                else av.pos = av.to;
                float flightPhase = 0f;
                if (av.flightFrames != null)
                {
                    flightPhase = Mathf.Repeat(time * av.wingbeats + av.phase, 1f);
                    av.sr.sprite = av.flightFrames[(int)(flightPhase * av.flightFrames.Length)];
                }
                else if (av.strides != null)
                    av.sr.sprite = av.moveT < 1f ? av.strides[av.stride * 2 + (av.moveT < 0.52f ? 0 : 1)] : av.still;
                else if (av.walkFrames != null)
                {
                    if (av.moveT >= 1f) av.sr.sprite = av.still;
                    else
                    {
                        float step = av.moveT * av.walkSteps;
                        int completed = (int)step;
                        int foot = (av.walkStart + completed) & 1;
                        int frame = (int)((step - completed) * WalkSprites.FramesPerStep);
                        av.sr.sprite = av.walkFrames[foot * WalkSprites.FramesPerStep + frame];
                    }
                }
                Vector3 off = Vector3.zero;
                var charging = a as MonsterActor;
                bool dragonWindingUp = av.dragon && charging?.pendingAb != null;
                if (dragonWindingUp)
                    off -= (W(charging.pendingTarget) - W(a.Pos)).normalized * 0.12f;
                if (av.lungeT < 1f)
                {
                    av.lungeT = Mathf.Min(1f, av.lungeT + dt / (av.dragon ? 0.29f : 0.17f));
                    off += av.lungeDir * (av.dragon ? 0.43f : 0.32f) * Mathf.Sin(Mathf.PI * av.lungeT);
                }
                if (av.shakeT > 0)
                {
                    av.shakeT = Mathf.Max(0, av.shakeT - dt);
                    off.x += Mathf.Sin(time * 75f) * 0.07f * (av.shakeT / 0.25f);
                }
                // oddech: 1 piksel w górę co ~0,7 s (latające istoty unoszą się płynnie)
                float bob = 0;
                if (av.flightFrames != null)
                {
                    // Tułów unosi się po uderzeniu skrzydeł w dół, także między polami.
                    bob = (3f + Mathf.Cos((flightPhase - 0.7f) * 2f * Mathf.PI)) / SpriteLib.PPU;
                }
                else if (av.moveT >= 1f && (!av.dragon || (av.lungeT >= 1f && !dragonWindingUp)))
                {
                    if (av.flying) bob = 0.06f + Mathf.Sin(time * 3.2f + av.phase * 6.28f) * 0.05f;
                    else bob = (((int)(time * 1.45f + av.phase * 2f)) & 1) == 0 ? 0f : 1f / SpriteLib.PPU;
                }
                else if (!av.dragon && av.flying) bob = 0.06f;
                av.go.transform.position = Snap(av.pos + off + new Vector3(0, hop + bob + av.groundOffset * av.scale, 0));
                // cień zostaje na ziemi i maleje w podskoku
                float s = av.scale * (av.flying ? 0.75f : 1f) * (1f - hop * 1.6f - (av.flying ? bob * 1.5f : 0f));
                if (av.dragon && !av.seaDragon)
                {
                    // Pysk jest wysunięty na bok, a łapy stoją bliżej niego niż środka tekstury.
                    float stance = (av.sr.flipX ? -6f : 6f) / SpriteLib.PPU;
                    av.shadow.transform.position = Snap(av.pos + off + new Vector3(stance * av.scale, DragonFeetY * av.scale, 0));
                    av.shadow.transform.localScale = new Vector3(s * 1.65f, s, 1);
                }
                else if (rat)
                {
                    // Łapy są przy dolnej krawędzi 16-pikselowej grafiki, niemal 8 pikseli pod jej środkiem.
                    av.shadow.transform.position = Snap(av.pos + off + new Vector3(0, -7.5f / SpriteLib.PPU * av.scale, 0));
                    av.shadow.transform.localScale = new Vector3(s * 0.65f, s * 0.6f, 1);
                }
                else
                {
                    av.shadow.transform.position = Snap(av.pos + new Vector3(off.x + 0.03f, -0.44f * Mathf.Max(1f, av.scale) - (av.flying ? 0.08f : 0f), 0));
                    av.shadow.transform.localScale = new Vector3(s, s, 1);
                }
                av.shadow.color = new Color(1, 1, 1, av.flying ? 0.6f : 1f);
                if (av.flash > 0) av.flash = Mathf.Max(0, av.flash - dt * 4);
                var c = av.tint;
                if (av.flash > 0) c = Color.Lerp(c, new Color(1f, 0.25f, 0.2f, c.a), av.flash);
                av.sr.color = c;
            }
            // umierające istoty: przewracają się i znikają
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var d = dying[i];
                d.t += dt;
                float k = Mathf.Clamp01(d.t / d.dur);
                if (d.av.go != null)
                {
                    if (d.fall)
                    {
                        float rot = Mathf.Min(1f, k * 1.8f);
                        rot = 1f - (1f - rot) * (1f - rot);
                        d.av.go.transform.rotation = Quaternion.Euler(0, 0, 90f * d.dir * rot);
                        d.av.go.transform.position = Snap(d.av.pos + new Vector3(0, d.av.groundOffset * d.av.scale - 0.12f * rot, 0));
                    }
                    var c = d.av.sr.color;
                    c.a = k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
                    d.av.sr.color = d.fall && k < 0.15f ? new Color(1f, 0.3f, 0.25f, c.a) : c;
                    d.av.shadow.color = new Color(1, 1, 1, c.a);
                }
                if (k >= 1f) { if (d.av.go != null) Object.Destroy(d.av.go); if (d.av.shadow != null) Object.Destroy(d.av.shadow.gameObject); dying.RemoveAt(i); }
            }
            ConsumeFx();
            // pociski i rozbłyski
            for (int i = anims.Count - 1; i >= 0; i--)
            {
                var f = anims[i];
                f.t += dt;
                float k = Mathf.Clamp01(f.t / f.dur);
                if (f.sr != null)
                {
                    var p = Vector3.Lerp(f.from, f.to, k);
                    f.sr.transform.position = p;
                    float s = Mathf.Lerp(f.scaleFrom, f.scaleTo, k);
                    f.sr.transform.localScale = new Vector3(s, s, 1);
                    if (f.fade) { var c = f.sr.color; c.a = f.color.a * (1 - k) * (1 - k); f.sr.color = c; }
                    if (f.trail && Random.value < 0.75f) Emit(p + (Vector3)(Random.insideUnitCircle * 0.08f), Vector3.zero, f.color, new Color(f.color.r, f.color.g, f.color.b, 0f), 0.35f, 2f, 1f, 0, 2f, true);
                }
                if (k >= 1)
                {
                    if (f.impact) { Burst(f.to, f.color, 8, 1.6f, 0.35f, 0f, true); AddDynamicLight(f.to, f.color, 2.5f, 0.35f, 0.8f); }
                    if (f.sr != null) Object.Destroy(f.sr.gameObject);
                    anims.RemoveAt(i);
                }
            }
            // klatki animacji
            foreach (var fa in frameAnims)
            {
                if (fa.sr == null || !fa.sr.gameObject.activeSelf) continue;
                int idx = ((int)(time * fa.fps + fa.phase)) % fa.order.Length;
                if (idx < 0) idx += fa.order.Length;
                fa.sr.sprite = fa.frames[fa.order[idx]];
            }
            foreach (var rv in roofViews)
            {
                if (Mathf.Abs(rv.alpha - rv.target) > 0.001f) { rv.alpha = Mathf.MoveTowards(rv.alpha, rv.target, dt * 4.5f); lightTimer = 0; }
                bool expl = false; foreach (var i in rv.walls) if (game.level.map.explored[i]) { expl = true; break; }
                rv.sr.enabled = expl && rv.alpha > 0.01f;
                rv.sr.color = new Color(1, 1, 1, rv.alpha);
            }
            UpdateParticles(dt, time);
            SpawnAmbient(dt);
            ChimneySmoke(dt);
            for (int i = dynLights.Count - 1; i >= 0; i--) { dynLights[i].t += dt; if (dynLights[i].t >= dynLights[i].life) dynLights.RemoveAt(i); }
            // pływające liczby: wyskakują, zwalniają i gasną
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.t += dt;
                f.pos += f.vel * dt;
                f.vel *= Mathf.Pow(0.06f, dt);
                if (f.t > f.life) floats.RemoveAt(i);
            }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                b.t += dt;
                if (actorViews.TryGetValue(b.uid, out var av) && av.visible) b.pos = av.pos + new Vector3(0, 0.55f * TallFactor(av) * av.scale + 0.25f, 0);
                else if (b.t < b.life - 0.4f) b.t = b.life - 0.4f;
                if (b.t > b.life) bubbles.RemoveAt(i);
            }
            lightTimer -= dt;
            if (lightTimer <= 0 || dynLights.Count > 0) { lightTimer = 0.05f; UpdateLighting(); }
            // wstrząs kamery
            if (shake > 0)
            {
                shake = Mathf.Max(0, shake - dt * 1.8f);
                ShakeOffset = new Vector3(Mathf.Sin(time * 61f) * shake * 0.35f, Mathf.Cos(time * 47f) * shake * 0.25f, 0);
            }
            else ShakeOffset = Vector3.zero;
        }

        /// <summary>Po ustawieniu kamery (LateUpdate) – winieta podąża za kamerą bez opóźnienia.</summary>
        public void LateTick() => UpdateVignette(Time.time);

        void UpdateVignette(float time)
        {
            var cam = root.cam;
            if (cam == null || vignette == null) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            vignette.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0);
            vignette.transform.localScale = new Vector3(w * 1.02f, h * 1.02f, 1);
            var lv = game.level;
            float hpf = game.state != null ? game.state.pc.hp / (float)Mathf.Max(1, game.stats.MaxHp) : 1f;
            Color c = new Color(0, 0, 0, lv != null && lv.dark ? 0.7f : 0.45f);
            if (lv != null && lv.isDeathRealm) c = new Color(0.12f, 0.02f, 0.16f, 0.85f);
            if (hpf < 0.3f && game.player != null && !game.player.dead)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * (3f + (0.3f - hpf) * 12f));
                c = Color.Lerp(c, new Color(0.45f, 0.02f, 0.02f, 0.75f), (0.3f - hpf) / 0.3f * (0.55f + 0.45f * pulse));
            }
            vignette.color = c;
        }

        // ================================================================== efekty z rdzenia gry
        /// <summary>Głośność efektu zależna od odległości od gracza (i od tego, czy go widać).</summary>
        float Near(P2 at, bool seen)
        {
            float d = P2.Cheb(at, game.player.Pos);
            float v = Mathf.Clamp01(1.15f - d / 13f);
            return seen ? v : v * 0.45f;
        }

        string SpellSound(string col)
        {
            string best = "spell_fire";
            foreach (var el in GameDB.Elements)
                if (string.Equals(Game.ElementColor(el), col, System.StringComparison.OrdinalIgnoreCase))
                    return el == "fire" ? "spell_fire" : el == "ice" ? "spell_ice" : el == "water" ? "spell_water" : el == "earth" ? "spell_earth" : el == "air" ? "spell_air" : "spell_death";
            return best;
        }

        void AddArenaScoreFloat(VisualEvent e)
        {
            var f = floats.Find(label => label.scoreTargetUid == e.actorUid && label.scoreLane == e.scoreLane);
            if (f == null)
            {
                f = new FloatingText { scoreTargetUid = e.actorUid, scoreLane = e.scoreLane, vel = Vector3.up * 1.6f, life = 1.3f };
                floats.Add(f);
            }
            f.score += e.scoreDelta;
            f.pos = W(e.to) + Vector3.up * 0.8f;
            f.t = 0;
            string sign = f.score > 0 ? "+" : f.score < 0 ? "−" : "";
            f.text = sign + Mathf.Abs(f.score) + " pkt";
            f.color = SpriteLib.Hex(f.score < 0 ? "#ff7070" : f.scoreLane == 0 ? "#ffd700" : "#b1d5e5");
        }

        void ConsumeFx()
        {
            int n = 0;
            var m = game.level.map;
            var au = root.audioManager;
            while (game.fx.Count > 0 && n++ < 80)
            {
                var e = game.fx.Dequeue();
                var col = (Color)SpriteLib.Hex(e.color);
                bool seen = m.In(e.to) && m.visible[m.I(e.to.x, e.to.y)];
                if (au != null)
                {
                    float vol = Near(e.to, seen);
                    switch (e.kind)
                    {
                        case "dmg":
                            {
                                bool onPlayer = e.to == game.player.Pos;
                                int dmgv; int.TryParse(e.text, out dmgv);
                                var tgt = game.level.ActorAt(e.to.x, e.to.y);
                                bool bones = tgt is MonsterActor tm && (tm.def.tags.Contains("undead") || tm.def.tags.Contains("construct"));
                                au.Play(bones ? "hit_armor" : dmgv >= 12 ? "hit_heavy" : "hit", vol * 0.85f);
                                if (onPlayer) au.Play("hurt", 0.6f, 0.08f, 0.3f);
                                break;
                            }
                        case "heal": au.Play("heal", vol * 0.7f, 0.03f, 0.3f); break;
                        case "arena_hit": au.Play("hit", vol * 0.65f); break;
                        case "miss": au.Play("miss", vol * 0.7f); break;
                        case "block": au.Play("block", vol * 0.85f); break;
                        case "levelup": au.Play("levelup", 0.85f, 0f, 1f); break;
                        case "projectile":
                            if (e.sprite == "arrow" || e.sprite == "bolt" || e.sprite == "knife" || e.sprite == "vine") au.Play("arrow", Near(e.from, true) * 0.8f);
                            else au.Play(SpellSound(e.color), Near(e.from, true) * 0.75f, 0.06f, 0.1f);
                            break;
                        case "spell": au.Play(SpellSound(e.color), vol * 0.85f, 0.06f, 0.1f); break;
                        case "death": au.Play("death", vol * 0.8f); break;
                    }
                }
                switch (e.kind)
                {
                    case "dmg":
                    case "heal":
                    case "miss":
                    case "text":
                    case "block":
                        if (seen)
                            floats.Add(new FloatingText { pos = W(e.to) + new Vector3(Random.Range(-0.15f, 0.15f), 0.45f, 0), vel = new Vector3(Random.Range(-0.4f, 0.4f), e.kind == "dmg" ? 2.6f : 1.6f, 0), text = e.text, color = col, big = e.kind == "dmg", life = e.kind == "dmg" ? 1.0f : 1.3f });
                        if (e.kind == "dmg" && seen && game.IsDummyAt(e.to))   // manekin: zamiast krwi – sypiąca się słoma
                            Burst(W(e.to) + new Vector3(0, 0.3f, 0), new Color(0.86f, 0.74f, 0.42f, 1f), 8, 1.8f, 0.5f, 6f);
                        if (e.kind == "dmg")
                        {
                            foreach (var a in game.level.actors)
                                if (a.x == e.to.x && a.y == e.to.y && actorViews.TryGetValue(a.uid, out var av))
                                {
                                    av.flash = 1f; av.shakeT = 0.25f;
                                    if (seen) Burst(av.pos + new Vector3(0, 0.15f, 0), BloodOf(a), 6, 1.8f, 0.45f, 6f);
                                    if (a == game.player) shake = Mathf.Min(0.6f, shake + 0.35f);
                                }
                        }
                        else if (e.kind == "heal" && seen) Rise(W(e.to), new Color(0.5f, 1f, 0.5f, 1f), 10);
                        else if (e.kind == "block" && seen) Burst(W(e.to) + new Vector3(0, 0.15f, 0), new Color(0.75f, 0.85f, 1f, 1f), 7, 2.4f, 0.25f, 0f, true);
                        break;
                    case "arena_hit":
                    case "arena_penalty":
                        if (!seen) break;
                        AddArenaScoreFloat(e);
                        if (e.kind == "arena_hit")
                            Burst(W(e.to) + new Vector3(0, 0.2f, 0), new Color(0.86f, 0.74f, 0.42f, 1f), 5, 1.8f, 0.5f, 6f);
                        break;
                    case "attack":
                        foreach (var a in game.level.actors)
                            if (a.x == e.from.x && a.y == e.from.y && actorViews.TryGetValue(a.uid, out var av))
                            {
                                var dir = new Vector3(e.to.x - e.from.x, -(e.to.y - e.from.y), 0);
                                av.lungeDir = dir.sqrMagnitude > 0 ? dir.normalized : Vector3.zero;
                                av.lungeT = 0f;
                            }
                        break;
                    case "levelup":
                        floats.Add(new FloatingText { pos = W(e.to) + new Vector3(0, 0.8f, 0), vel = new Vector3(0, 1.2f, 0), text = e.text, color = col, big = true, life = 2.2f });
                        Flash(e.to, new Color(1f, 0.85f, 0.2f, 0.8f), 2, 0.8f);
                        Rise(W(e.to), new Color(1f, 0.85f, 0.3f, 1f), 26);
                        AddDynamicLight(W(e.to), new Color(1f, 0.85f, 0.4f), 4f, 1f, 1f);
                        break;
                    case "projectile":
                        {
                            bool physical = e.sprite == "arrow" || e.sprite == "bolt" || e.sprite == "knife" || e.sprite == "vine" || e.sprite == "bullet";
                            var sr = NewFx(SpriteLib.Get("fx", e.sprite ?? "orb"), W(e.from));
                            sr.color = physical ? Color.white : col;
                            Vector3 dir = W(e.to) - W(e.from);
                            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                            sr.transform.rotation = Quaternion.Euler(0, 0, ang);
                            anims.Add(new FxAnim { sr = sr, from = W(e.from), to = W(e.to), dur = Mathf.Max(0.08f, dir.magnitude * (physical ? 0.025f : 0.04f)), trail = !physical, impact = !physical, color = col });
                            break;
                        }
                    case "spell":
                        Flash(e.to, new Color(col.r, col.g, col.b, 0.75f), Mathf.Max(1, e.radius), 0.5f);
                        Burst(W(e.to), col, 10 + e.radius * 8, 1.4f + e.radius * 1.1f, 0.5f, 0f, true);
                        AddDynamicLight(W(e.to), col, 2.5f + e.radius * 1.5f, 0.6f, 1.2f);
                        break;
                    case "warn":
                        if (seen) Flash(e.to, new Color(1f, 0.25f, 0.15f, 0.6f), 0, 0.5f);
                        break;
                    case "dash":
                        Puff(W(e.from) + new Vector3(0, -0.3f, 0), new Color(0.8f, 0.75f, 0.65f, 0.8f), 8);
                        break;
                    case "death":
                        // obsługiwane w Refresh (upadek widoku istoty)
                        break;
                    case "say":
                        foreach (var a in game.level.actors)
                            if (a.x == e.to.x && a.y == e.to.y && !a.dead)
                            {
                                bubbles.RemoveAll(b => b.uid == a.uid);
                                bubbles.Add(new SpeechBubble { uid = a.uid, pos = W(a.Pos) + new Vector3(0, 0.8f, 0), text = e.text, life = Mathf.Clamp(2.2f + (e.text?.Length ?? 0) * 0.045f, 3f, 7f) });
                                break;
                            }
                        break;
                }
            }
        }

        static Color BloodOf(Actor a)
        {
            if (a is MonsterActor m)
            {
                if (m.def.tags.Contains("undead")) return new Color(0.8f, 0.78f, 0.7f, 1f);
                if (m.def.tags.Contains("elemental") || m.def.tags.Contains("spirit")) return new Color(0.6f, 0.85f, 1f, 1f);
                if (m.def.tags.Contains("plant")) return new Color(0.35f, 0.6f, 0.2f, 1f);
                if (m.def.tags.Contains("insect") || m.def.tags.Contains("spider")) return new Color(0.4f, 0.55f, 0.15f, 1f);
            }
            return new Color(0.6f, 0.05f, 0.05f, 1f);
        }

        void Flash(P2 at, Color c, int radius, float dur)
        {
            var sr = NewFx(SpriteLib.Glow, W(at));
            sr.color = c;
            float size = radius * 2 + 1.5f;
            anims.Add(new FxAnim { sr = sr, from = W(at), to = W(at), dur = dur, fade = true, scaleFrom = size * 0.4f, scaleTo = size * 1.1f, color = c });
        }

        SpriteRenderer NewFx(Sprite s, Vector3 pos)
        {
            var g = new GameObject("fx");
            g.transform.SetParent(fxRoot, false);
            g.transform.position = pos;
            var sr = g.AddComponent<SpriteRenderer>();
            Mat(sr);
            sr.sprite = s;
            sr.sortingOrder = 31500;
            return sr;
        }

        // ================================================================== cząsteczki
        Particle Emit(Vector3 pos, Vector3 vel, Color c0, Color c1, float life, float size0, float size1, float grav, float drag, bool glow, int order = 31550)
        {
            Particle p = null;
            foreach (var q in particles) if (!q.active) { p = q; break; }
            if (p == null)
            {
                if (particles.Count >= 400) return null;
                var g = new GameObject("p");
                g.transform.SetParent(partRoot, false);
                p = new Particle { sr = g.AddComponent<SpriteRenderer>() };
                Mat(p.sr);
                particles.Add(p);
            }
            p.active = true;
            p.pos = pos; p.vel = vel; p.t = 0; p.life = life; p.size0 = size0; p.size1 = size1; p.grav = grav; p.drag = drag;
            p.c0 = c0; p.c1 = c1; p.wobble = 0; p.phase = Random.value * 6.28f; p.flicker = false;
            p.sr.sprite = glow ? SpriteLib.SoftDot : SpriteLib.Pixel;
            p.sr.sortingOrder = order;
            p.sr.gameObject.SetActive(true);
            p.sr.transform.position = pos;
            return p;
        }

        void Burst(Vector3 at, Color c, int n, float speed, float life, float grav, bool glow = false)
        {
            for (int i = 0; i < n; i++)
            {
                var v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f) * speed);
                v.y += grav > 0 ? speed * 0.5f : 0;
                var c1 = new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 0f);
                Emit(at, v, c, c1, life * Random.Range(0.6f, 1.2f), glow ? 1f : Random.Range(1f, 2f), glow ? 0.6f : 1f, grav, 2.5f, glow);
            }
        }

        void Rise(Vector3 at, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Emit(at + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.2f), 0), new Vector3(0, Random.Range(0.6f, 1.4f), 0), c, new Color(c.r, c.g, c.b, 0), Random.Range(0.6f, 1.1f), 1f, 0.6f, 0, 0.5f, true);
                if (p != null) p.wobble = 0.4f;
            }
        }

        void Puff(Vector3 at, Color c, int n)
        {
            for (int i = 0; i < n; i++)
                Emit(at + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.05f, 0.05f), 0), new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.1f, 0.5f), 0), c, new Color(c.r, c.g, c.b, 0), Random.Range(0.35f, 0.6f), 2f, 3f, 0, 3f, false);
        }

        void UpdateParticles(float dt, float time)
        {
            foreach (var p in particles)
            {
                if (!p.active) continue;
                p.t += dt;
                if (p.t >= p.life) { p.active = false; p.sr.gameObject.SetActive(false); continue; }
                float k = p.t / p.life;
                p.vel.y -= p.grav * dt;
                p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                p.pos += p.vel * dt;
                var pos = p.pos;
                if (p.wobble > 0) pos.x += Mathf.Sin(time * 3f + p.phase) * p.wobble * 0.2f;
                p.sr.transform.position = pos;
                float s = Mathf.Lerp(p.size0, p.size1, k);
                p.sr.transform.localScale = new Vector3(s, s, 1);
                var c = Color.Lerp(p.c0, p.c1, k);
                if (p.flicker) c.a *= 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(time * 2.2f + p.phase));
                p.sr.color = c;
            }
        }

        string PickWeather(Level lv)
        {
            if (lv.isDeathRealm) return "souls";
            if (lv.dark) return "dust";
            string season = Calendar.SeasonGodId(game.state.time);
            string b = lv.biome ?? "";
            bool cold = lv.locationId != "argent" && (b.Contains("mountain") || b == "tundra" || b == "highlands");
            bool hot = b == "desert" || b == "savanna" || b == "steppe" || b == "bone_valley" || b == "volcanic";
            if (b == "volcanic" || b == "ashfields" || b == "corrupted") return "ash";
            if (!lv.snowFree && (cold || (season == "orillan" && !hot))) return "snow";
            if ((season == "buaan" || season == "pansus") && (b.Contains("forest") || b == "plains" || b == "hills" || b == "heath" || b == "blue_hills")) return "leaves";
            if (b.Contains("swamp") || b == "marsh" || b == "jungle" || b == "rainforest" || b.Contains("forest") || b == "plains" || b == "heath") return "fireflies";
            if (hot) return "dust_hot";
            return "pollen";
        }

        void SpawnAmbient(float dt)
        {
            var cam = root.cam;
            if (cam == null || weather == null) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            var c = cam.transform.position;
            float amb = AmbientNow();
            float rate = 0; // cząsteczek na sekundę na ekran
            switch (weather)
            {
                case "snow": rate = 26; break;
                case "leaves": rate = 3.5f; break;
                case "fireflies": rate = amb < 0.45f ? 4f : 0f; break;
                case "dust": rate = 3f; break;
                case "souls": rate = 6f; break;
                case "ash": rate = 9f; break;
                case "pollen": rate = amb > 0.6f ? 1.5f : 0f; break;
                case "dust_hot": rate = amb > 0.6f ? 2f : 0f; break;
            }
            weatherAcc += rate * dt * Mathf.Clamp(w * h / 300f, 0.3f, 2.5f);
            while (weatherAcc >= 1f)
            {
                weatherAcc -= 1f;
                var pos = new Vector3(c.x + Random.Range(-w / 2 - 1, w / 2 + 1), c.y + Random.Range(-h / 2 - 1, h / 2 + 1), 0);
                Particle p = null;
                switch (weather)
                {
                    case "snow":
                        pos.y = c.y + h / 2 + Random.Range(0f, 1f);
                        p = Emit(pos, new Vector3(Random.Range(-0.4f, 0.1f), -Random.Range(0.7f, 1.4f), 0), new Color(1, 1, 1, 0.9f), new Color(1, 1, 1, 0.6f), h / 0.9f, Random.value < 0.3f ? 2f : 1f, 1f, 0, 0, false, 31600);
                        if (p != null) p.wobble = 0.8f;
                        break;
                    case "leaves":
                        pos.y = c.y + h / 2 + Random.Range(0f, 1f);
                        {
                            var lc = Random.value < 0.5f ? new Color(0.85f, 0.45f, 0.15f, 1f) : (Random.value < 0.5f ? new Color(0.75f, 0.25f, 0.1f, 1f) : new Color(0.85f, 0.7f, 0.2f, 1f));
                            p = Emit(pos, new Vector3(Random.Range(-1.1f, -0.4f), -Random.Range(0.5f, 0.9f), 0), lc, new Color(lc.r, lc.g, lc.b, 0.7f), h / 0.6f, 2f, 2f, 0, 0, false, 31600);
                            if (p != null) p.wobble = 2.2f;
                        }
                        break;
                    case "fireflies":
                        p = Emit(pos, new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.3f), 0), new Color(0.85f, 1f, 0.45f, 0.95f), new Color(0.85f, 1f, 0.45f, 0f), Random.Range(4f, 7f), 1f, 1f, 0, 0, true, 32001);
                        if (p != null) { p.wobble = 1.5f; p.flicker = true; }
                        break;
                    case "dust":
                        p = Emit(pos, new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.05f, 0.1f), 0), new Color(0.75f, 0.72f, 0.65f, 0.0f), new Color(0.75f, 0.72f, 0.65f, 0.45f), Random.Range(3f, 6f), 1f, 1f, 0, 0, false, 31600);
                        if (p != null) p.wobble = 0.5f;
                        break;
                    case "souls":
                        p = Emit(pos, new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.2f, 0.5f), 0), new Color(0.75f, 0.85f, 1f, 0.9f), new Color(0.6f, 0.5f, 1f, 0f), Random.Range(3f, 5f), 1f, 0.5f, 0, 0, true, 32001);
                        if (p != null) { p.wobble = 1f; p.flicker = true; }
                        break;
                    case "ash":
                        pos.y = c.y + h / 2 + Random.Range(0f, 1f);
                        p = Emit(pos, new Vector3(Random.Range(-0.3f, 0.3f), -Random.Range(0.3f, 0.6f), 0), new Color(0.4f, 0.38f, 0.38f, 0.85f), new Color(0.3f, 0.28f, 0.28f, 0.5f), h / 0.4f, 1f, 1f, 0, 0, false, 31600);
                        if (p != null) p.wobble = 1f;
                        break;
                    case "pollen":
                    case "dust_hot":
                        {
                            var pc = weather == "pollen" ? new Color(1f, 0.97f, 0.75f, 0.0f) : new Color(0.95f, 0.85f, 0.6f, 0.0f);
                            p = Emit(pos, new Vector3(Random.Range(0.1f, 0.4f), Random.Range(-0.05f, 0.1f), 0), pc, new Color(pc.r, pc.g, pc.b, 0.6f), Random.Range(3f, 5f), 1f, 1f, 0, 0, false, 31600);
                            if (p != null) p.wobble = 0.7f;
                        }
                        break;
                }
            }
            // iskry nad ogniskami i paleniskami
            emberAcc += dt * 5f;
            while (emberAcc >= 1f)
            {
                emberAcc -= 1f;
                foreach (var l in lights)
                {
                    if (!l.fire || Random.value > 0.5f) continue;
                    if (Mathf.Abs(l.pos.x - c.x) > w / 2 + 1 || Mathf.Abs(l.pos.y - c.y) > h / 2 + 1) continue;
                    var m = game.level.map;
                    int lx = Mathf.RoundToInt(l.pos.x), ly = Mathf.RoundToInt(-l.pos.y);
                    if (!m.In(lx, ly) || !m.visible[m.I(lx, ly)] || RoofCovers(lx, ly)) continue;
                    var p = Emit(l.pos + new Vector3(Random.Range(-0.2f, 0.2f), 0.1f, 0), new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.8f, 1.5f), 0), new Color(1f, 0.75f, 0.3f, 1f), new Color(1f, 0.3f, 0.05f, 0f), Random.Range(0.6f, 1.2f), 1f, 1f, 0, 0.8f, false, 32001);
                    if (p != null) p.wobble = 0.6f;
                }
            }
        }

        /// <summary>Dym z kominów domów, w których pali się ogień.</summary>
        void ChimneySmoke(float dt)
        {
            var cam = root.cam;
            if (cam == null || roofViews.Count == 0) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            var c = cam.transform.position;
            smokeAcc += dt * 2.2f;
            while (smokeAcc >= 1f)
            {
                smokeAcc -= 1f;
                foreach (var rv in roofViews)
                {
                    if (!rv.hasChimney || !rv.sr.enabled || rv.alpha < 0.5f || Random.value > 0.6f) continue;
                    if (Mathf.Abs(rv.chimney.x - c.x) > w / 2 + 2 || Mathf.Abs(rv.chimney.y - c.y) > h / 2 + 2) continue;
                    float g0 = Random.Range(0.55f, 0.75f);
                    var p = Emit(rv.chimney + new Vector3(Random.Range(-0.08f, 0.08f), 0.05f, 0), new Vector3(Random.Range(0.05f, 0.25f), Random.Range(0.35f, 0.6f), 0),
                        new Color(g0, g0, g0 * 1.02f, 0.55f), new Color(g0 + 0.15f, g0 + 0.15f, g0 + 0.17f, 0f), Random.Range(2.2f, 3.4f), 2f, 4.5f, 0, 0.1f, true, 31600);
                    if (p != null) p.wobble = 0.5f;
                }
            }
        }

        // ================================================================== kursor i znaczniki
        public void SetCursor(P2? tile, Color c)
        {
            if (tile == null || game.level == null || !game.level.map.In(tile.Value)) { cursor.enabled = false; return; }
            cursor.enabled = true;
            cursor.transform.position = W(tile.Value);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            cursor.color = new Color(c.r, c.g, c.b, c.a * pulse);
        }

        public void SetMarkers(List<P2> tiles, Color c)
        {
            int i = 0;
            if (tiles != null)
                foreach (var t in tiles)
                {
                    while (markers.Count <= i)
                    {
                        var g = new GameObject("mk"); g.transform.SetParent(go.transform, false);
                        var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = SpriteLib.Square; sr.sortingOrder = 31900; Mat(sr);
                        markers.Add(sr);
                    }
                    markers[i].gameObject.SetActive(true);
                    markers[i].transform.position = W(t);
                    markers[i].transform.localScale = new Vector3(0.9f, 0.9f, 1);
                    markers[i].color = c;
                    i++;
                }
            for (int k = i; k < markers.Count; k++) markers[k].gameObject.SetActive(false);
        }

        public Vector3 PlayerVisualPos()
        {
            if (game.player != null && actorViews.TryGetValue(game.player.uid, out var av)) return av.pos;
            return game.player != null ? W(game.player.x, game.player.y) : Vector3.zero;
        }

        public void RefreshPlayerSprite()
        {
            if (game.player != null && actorViews.TryGetValue(game.player.uid, out var av)) { av.sprite = null; }
        }
    }
}
