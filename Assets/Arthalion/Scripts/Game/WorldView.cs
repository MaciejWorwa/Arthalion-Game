// Arthalion RPG - widok mapy lokalnej: kafle (Tilemap), drzewa i ściany (y-sortowanie), obiekty, istoty,
// mgła wojny ze światłem dnia/nocy i pochodni, efekty (pociski, rozbłyski, liczby obrażeń).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Arthalion.UnityGame
{
    public class FloatingText { public Vector3 pos; public string text; public Color color; public float t, life = 1.1f; public bool big; }

    public class WorldView
    {
        readonly GameRoot root;
        Game game => root.game;
        public GameObject go;
        Grid grid;
        Tilemap groundMap;
        Transform featureRoot, objectRoot, actorRoot, itemRoot, fxRoot;
        readonly List<SpriteRenderer> featurePool = new List<SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> objectViews = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, ActorView> actorViews = new Dictionary<int, ActorView>();
        readonly List<SpriteRenderer> itemPool = new List<SpriteRenderer>();
        readonly Dictionary<string, Tile> tileCache = new Dictionary<string, Tile>();
        SpriteRenderer fogRenderer;
        Texture2D fogTex;
        Color32[] fogPixels;
        SpriteRenderer cursor;
        readonly List<SpriteRenderer> markers = new List<SpriteRenderer>();
        public readonly List<FloatingText> floats = new List<FloatingText>();
        readonly List<FxAnim> anims = new List<FxAnim>();
        Level shownLevel;
        string shownSeason;

        class ActorView
        {
            public GameObject go;
            public SpriteRenderer sr;
            public SpriteRenderer hpBg, hpFg;
            public Vector3 pos;
            public string sprite;
            public float flash;
        }

        class FxAnim
        {
            public SpriteRenderer sr;
            public Vector3 from, to;
            public float t, dur;
            public bool fade;
            public float scaleFrom = 1, scaleTo = 1;
        }

        public WorldView(GameRoot root)
        {
            this.root = root;
            go = new GameObject("LocalView");
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(go.transform, false);
            grid = gridGo.AddComponent<Grid>();
            var tmGo = new GameObject("Ground");
            tmGo.transform.SetParent(gridGo.transform, false);
            groundMap = tmGo.AddComponent<Tilemap>();
            var tr = tmGo.AddComponent<TilemapRenderer>();
            tr.sortingOrder = -1000;
            if (SpriteLib.SpriteMaterial != null) tr.sharedMaterial = SpriteLib.SpriteMaterial;
            gridGo.transform.position = new Vector3(-0.5f, -0.5f, 0);
            featureRoot = Child("Features"); objectRoot = Child("Objects"); actorRoot = Child("Actors"); itemRoot = Child("Items"); fxRoot = Child("Fx");
            var fogGo = new GameObject("Fog");
            fogGo.transform.SetParent(go.transform, false);
            fogRenderer = fogGo.AddComponent<SpriteRenderer>();
            fogRenderer.sortingOrder = 32000;
            Mat(fogRenderer);
            var curGo = new GameObject("Cursor");
            curGo.transform.SetParent(go.transform, false);
            cursor = curGo.AddComponent<SpriteRenderer>();
            cursor.sprite = SpriteLib.Get("ui", "cursor");
            cursor.sortingOrder = 32010;
            Mat(cursor);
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

        // ------------------------------------------------------------------ budowa poziomu
        public void Rebuild()
        {
            var lv = game.level;
            shownLevel = lv;
            groundMap.ClearAllTiles();
            foreach (var sr in featurePool) sr.gameObject.SetActive(false);
            foreach (var kv in objectViews) Object.Destroy(kv.Value.gameObject);
            objectViews.Clear();
            foreach (var kv in actorViews) Object.Destroy(kv.Value.go);
            actorViews.Clear();
            foreach (var a in anims) if (a.sr != null) Object.Destroy(a.sr.gameObject);
            anims.Clear();
            floats.Clear();
            if (lv == null) { go.SetActive(false); return; }
            go.SetActive(true);
            var m = lv.map;
            shownSeason = Calendar.SeasonGodId(game.state.time);
            var pos = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            int fi = 0;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    var g = m.G(x, y);
                    pos.Add(new Vector3Int(x, -y, 0));
                    tiles.Add(TileFor(g, m.variant[m.I(x, y)]));
                    if (m.feature[m.I(x, y)] != 0)
                    {
                        var f = m.F(x, y);
                        var sr = FeatureRenderer(fi++);
                        sr.sprite = SpriteFor("tiles", f.sprite, m.variant[m.I(x, y)]);
                        sr.transform.position = W(x, y);
                        sr.sortingOrder = y * 4 + (f.walk ? 0 : 1);
                        sr.color = f.seasonal ? SeasonTint(shownSeason) : Color.white;
                        sr.gameObject.SetActive(true);
                    }
                }
            groundMap.SetTiles(pos.ToArray(), tiles.ToArray());
            // mgła
            fogTex = new Texture2D(m.w, m.h, TextureFormat.RGBA32, false);
            fogTex.filterMode = FilterMode.Bilinear;
            fogTex.wrapMode = TextureWrapMode.Clamp;
            fogPixels = new Color32[m.w * m.h];
            fogRenderer.sprite = Sprite.Create(fogTex, new Rect(0, 0, m.w, m.h), new Vector2(0, 0), 1);
            // tekstura rośnie w górę, mapa w dół – odwracamy skalą
            fogRenderer.transform.position = new Vector3(-0.5f, 0.5f, 0);
            fogRenderer.transform.localScale = new Vector3(1, -1, 1);
            Refresh(true);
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

        Sprite SpriteFor(string cat, string name, int variant)
        {
            if (variant > 0 && SpriteLib.Has(cat, name + "_" + variant)) return SpriteLib.Get(cat, name + "_" + variant);
            return SpriteLib.Get(cat, name);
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

        TileBase TileFor(TileDef d, int variant)
        {
            string name = d.sprite ?? d.id;
            if (variant > 0 && SpriteLib.Has("tiles", name + "_" + variant)) name = name + "_" + variant;
            string key = name + (d.seasonal ? "@" + shownSeason : "");
            if (tileCache.TryGetValue(key, out var t)) return t;
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = SpriteLib.Get("tiles", name);
            t.color = d.seasonal ? SeasonTint(shownSeason) : Color.white;
            t.flags = TileFlags.None;
            tileCache[key] = t;
            return t;
        }

        // ------------------------------------------------------------------ odświeżanie po turze
        public void Refresh(bool snap = false)
        {
            var lv = game.level;
            if (lv == null) return;
            if (lv != shownLevel) { Rebuild(); return; }
            var m = lv.map;
            // obiekty
            foreach (var o in lv.objects)
            {
                if (!objectViews.TryGetValue(o.id, out var sr))
                {
                    var g = new GameObject("o");
                    g.transform.SetParent(objectRoot, false);
                    sr = g.AddComponent<SpriteRenderer>();
                    Mat(sr);
                    objectViews[o.id] = sr;
                    sr.transform.position = W(o.x, o.y);
                }
                bool explored = m.explored[m.I(o.x, o.y)];
                bool hidden = o.kind == "trap" && !o.used;
                sr.enabled = explored && !hidden;
                string spr = o.sprite;
                if ((o.kind == "door" || o.kind == "chest") && o.open) spr += "_open";
                if ((o.kind == "plant" || o.kind == "mine") && o.used) spr += "_used";
                var s = SpriteLib.Get("objects", spr, false) ?? SpriteLib.Get("objects", o.sprite);
                sr.sprite = s;
                sr.color = (o.kind == "plant" || o.kind == "mine") && o.used && !SpriteLib.Has("objects", o.sprite + "_used") ? new Color(0.5f, 0.45f, 0.4f) : (o.kind == "altar" && o.used ? new Color(0.4f, 0.4f, 0.4f) : Color.white);
                bool flat = o.kind == "plant" || o.kind == "trap" || o.kind == "stairs_down" || o.kind == "stairs_up" || o.kind == "exit" || o.kind == "portal";
                sr.sortingOrder = o.y * 4 + (flat ? 0 : 1);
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
                    av.pos = W(a.x, a.y);
                }
                string spr = ActorSprite(a);
                if (av.sprite != spr) { av.sprite = spr; av.sr.sprite = ActorSpriteObj(a, spr); }
                bool vis = a == game.player || game.CanSee(a);
                av.go.SetActive(vis);
                av.sr.flipX = a.flipX;
                if (snap) av.pos = W(a.x, a.y);
                av.sr.sortingOrder = a.y * 4 + 2;
                av.hpBg.sortingOrder = av.hpFg.sortingOrder = 31000;
                int hp = game.ActorHp(a), max = game.ActorMaxHp(a);
                bool showHp = a != game.player && vis && (hp < max || game.IsHostileToPlayer(a)) && max > 0;
                av.hpBg.gameObject.SetActive(showHp);
                av.hpFg.gameObject.SetActive(showHp);
                if (showHp)
                {
                    float f = Mathf.Clamp01(hp / (float)max);
                    av.hpFg.transform.localScale = new Vector3(0.8f * f, 0.08f, 1);
                    av.hpFg.transform.localPosition = new Vector3(-0.4f + 0.4f * f, 0.55f * TallFactor(av), 0);
                    av.hpFg.color = game.IsHostileToPlayer(a) ? new Color(0.85f, 0.15f, 0.15f) : new Color(0.3f, 0.8f, 0.3f);
                }
                Color tint = Color.white;
                if (a is MonsterActor ma && !string.IsNullOrEmpty(ma.def.color)) tint = SpriteLib.Hex(ma.def.color);
                if (a.Has("stealth")) tint.a = 0.55f;
                if (a.Has("frozen") || a.Has("chill")) tint *= new Color(0.75f, 0.9f, 1.2f, 1);
                if (a.Has("burning")) tint *= new Color(1.2f, 0.85f, 0.7f, 1);
                if (a.Has("stoneskin")) tint *= new Color(0.85f, 0.8f, 0.75f, 1);
                if (av.flash > 0) tint = Color.Lerp(tint, Color.red, av.flash);
                av.sr.color = tint;
                float sc = a is MonsterActor mm ? mm.def.scale : 1f;
                av.go.transform.localScale = new Vector3(sc, sc, 1);
            }
            var dead = new List<int>();
            foreach (var kv in actorViews) if (!alive.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (var id in dead) { Object.Destroy(actorViews[id].go); actorViews.Remove(id); }
            UpdateFog();
        }

        float TallFactor(ActorView av) => av.sr.sprite != null ? Mathf.Max(1f, av.sr.sprite.rect.height / SpriteLib.PPU) : 1f;

        ActorView NewActorView(Actor a)
        {
            var av = new ActorView();
            av.go = new GameObject("a" + a.uid);
            av.go.transform.SetParent(actorRoot, false);
            av.sr = av.go.AddComponent<SpriteRenderer>();
            Mat(av.sr);
            var bg = new GameObject("hpbg"); bg.transform.SetParent(av.go.transform, false);
            av.hpBg = bg.AddComponent<SpriteRenderer>(); av.hpBg.sprite = SpriteLib.Square; av.hpBg.color = new Color(0, 0, 0, 0.7f); Mat(av.hpBg);
            bg.transform.localScale = new Vector3(0.84f, 0.12f, 1); bg.transform.localPosition = new Vector3(0, 0.55f, 0);
            var fg = new GameObject("hpfg"); fg.transform.SetParent(av.go.transform, false);
            av.hpFg = fg.AddComponent<SpriteRenderer>(); av.hpFg.sprite = SpriteLib.Square; Mat(av.hpFg);
            return av;
        }

        string ActorSprite(Actor a)
        {
            if (a == game.player)
            {
                var c = game.state.pc;
                return "pc_" + c.race + "_" + c.profession + "_" + c.gender;
            }
            if (a is NpcActor n)
            {
                string s = n.Sprite;
                if (SpriteLib.Has("actors", s)) return s;
                string r2 = "npc_" + (n.race ?? "human") + "_villager";
                if (SpriteLib.Has("actors", r2)) return r2;
                return "npc_human_villager";
            }
            return a.Sprite;
        }

        Sprite ActorSpriteObj(Actor a, string spr)
        {
            if (a == game.player) return root.PlayerSprite();
            return SpriteLib.Get("actors", spr);
        }

        // ------------------------------------------------------------------ mgła i światło
        void UpdateFog()
        {
            var lv = game.level;
            var m = lv.map;
            float day = lv.dark ? 0f : Calendar.Daylight(game.state.time);
            float moon = Calendar.FullMoon(game.state.time) ? 0.38f : 0.25f;
            float ambient = lv.dark ? 0.06f : Mathf.Max(moon, day);
            float lightR = game.stats.Mod("light");
            float darkv = game.stats.Mod("darkvision");
            if (lightR <= 0) lightR = 2.5f + darkv * 0.6f;
            Color32 fogCol = lv.isDeathRealm ? new Color32(30, 10, 40, 255) : (day < 0.5f || lv.dark ? new Color32(6, 8, 22, 255) : new Color32(0, 0, 0, 255));
            int px = game.player.x, py = game.player.y;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int i = m.I(x, y);
                    float a;
                    if (!m.explored[i]) a = 1f;
                    else if (!m.visible[i]) a = 0.62f;
                    else
                    {
                        float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                        float torch = Mathf.Clamp01(1.15f - d / Mathf.Max(1f, lightR));
                        float light = Mathf.Max(ambient, torch);
                        a = (1f - light) * 0.82f;
                    }
                    fogPixels[i] = new Color32(fogCol.r, fogCol.g, fogCol.b, (byte)(a * 255));
                }
            fogTex.SetPixels32(fogPixels);
            fogTex.Apply();
        }

        // ------------------------------------------------------------------ klatka
        public void Tick(float dt)
        {
            if (game.level == null) return;
            foreach (var a in game.level.actors)
            {
                if (!actorViews.TryGetValue(a.uid, out var av)) continue;
                var target = W(a.x, a.y);
                av.pos = Vector3.MoveTowards(av.pos, target, dt * 14f);
                if ((av.pos - target).sqrMagnitude > 9) av.pos = target;
                av.go.transform.position = av.pos;
                if (av.flash > 0) av.flash = Mathf.Max(0, av.flash - dt * 4);
            }
            ConsumeFx();
            for (int i = anims.Count - 1; i >= 0; i--)
            {
                var f = anims[i];
                f.t += dt;
                float k = Mathf.Clamp01(f.t / f.dur);
                if (f.sr != null)
                {
                    f.sr.transform.position = Vector3.Lerp(f.from, f.to, k);
                    float s = Mathf.Lerp(f.scaleFrom, f.scaleTo, k);
                    f.sr.transform.localScale = new Vector3(s, s, 1);
                    if (f.fade) { var c = f.sr.color; c.a = 1 - k; f.sr.color = c; }
                }
                if (k >= 1) { if (f.sr != null) Object.Destroy(f.sr.gameObject); anims.RemoveAt(i); }
            }
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                floats[i].t += dt;
                floats[i].pos += new Vector3(0, dt * 0.9f, 0);
                if (floats[i].t > floats[i].life) floats.RemoveAt(i);
            }
        }

        void ConsumeFx()
        {
            int n = 0;
            while (game.fx.Count > 0 && n++ < 60)
            {
                var e = game.fx.Dequeue();
                var col = (Color)SpriteLib.Hex(e.color);
                switch (e.kind)
                {
                    case "dmg":
                    case "heal":
                    case "miss":
                    case "text":
                    case "block":
                        if (game.level.map.In(e.to) && game.level.map.visible[game.level.map.I(e.to.x, e.to.y)])
                            floats.Add(new FloatingText { pos = W(e.to) + new Vector3(Random.Range(-0.2f, 0.2f), 0.4f, 0), text = e.text, color = col, big = e.kind == "dmg" });
                        if (e.kind == "dmg") foreach (var a in game.level.actors) if (a.x == e.to.x && a.y == e.to.y && actorViews.TryGetValue(a.uid, out var av)) av.flash = 0.8f;
                        break;
                    case "levelup":
                        floats.Add(new FloatingText { pos = W(e.to) + new Vector3(0, 0.8f, 0), text = e.text, color = col, big = true, life = 2.2f });
                        Flash(e.to, new Color(1f, 0.85f, 0.2f, 0.7f), 2, 0.6f);
                        break;
                    case "projectile":
                        {
                            var sr = NewFx(SpriteLib.Get("fx", e.sprite ?? "orb"), W(e.from));
                            sr.color = e.sprite == "arrow" || e.sprite == "bolt" || e.sprite == "knife" ? Color.white : col;
                            Vector3 dir = W(e.to) - W(e.from);
                            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                            sr.transform.rotation = Quaternion.Euler(0, 0, ang);
                            anims.Add(new FxAnim { sr = sr, from = W(e.from), to = W(e.to), dur = Mathf.Max(0.08f, dir.magnitude * 0.03f) });
                            break;
                        }
                    case "spell":
                        Flash(e.to, new Color(col.r, col.g, col.b, 0.55f), Mathf.Max(1, e.radius), 0.45f);
                        break;
                    case "dash":
                        Flash(e.from, new Color(1, 1, 1, 0.4f), 1, 0.25f);
                        break;
                    case "death":
                        {
                            var sp = SpriteLib.Get("actors", e.sprite ?? "skeleton");
                            var sr = NewFx(sp, W(e.to));
                            sr.color = new Color(1, 0.6f, 0.6f, 1);
                            anims.Add(new FxAnim { sr = sr, from = W(e.to), to = W(e.to) + new Vector3(0, -0.2f, 0), dur = 0.5f, fade = true });
                            break;
                        }
                }
            }
        }

        void Flash(P2 at, Color c, int radius, float dur)
        {
            var sr = NewFx(SpriteLib.Square, W(at));
            sr.color = c;
            float size = radius * 2 + 1;
            anims.Add(new FxAnim { sr = sr, from = W(at), to = W(at), dur = dur, fade = true, scaleFrom = size * 0.5f, scaleTo = size });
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

        // ------------------------------------------------------------------ kursor i znaczniki
        public void SetCursor(P2? tile, Color c)
        {
            if (tile == null || game.level == null || !game.level.map.In(tile.Value)) { cursor.enabled = false; return; }
            cursor.enabled = true;
            cursor.transform.position = W(tile.Value);
            cursor.color = c;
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
