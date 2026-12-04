// Arthalion RPG - mapa pod klawiszem M: zakładka „Mapa lokacji” (plan miejsca z podpisanymi budynkami, usługami,
// zejściami i ołtarzami; klik prowadzi postać w wybrane miejsce) i „Mapa świata” (odkryte miejsca, wyruszenie w drogę).
// Ponowne M, Esc albo PPM zamyka mapę – postać zostaje tam, gdzie była.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        int mapTab;                       // 0 = lokacja, 1 = świat
        Texture2D locMapTex, worldMapTex;
        float locMapStamp = -1f;
        Level locMapLevel;
        const int MapTilePx = 4;          // piksele tekstury na jedno pole

        void ToggleMap()
        {
            if (panel == Panel.Map) { panel = Panel.None; return; }
            if (BlockingPanel() && panel != Panel.Help) return;
            targeting = null;
            mapTab = game.state.mode == "world" || game.level == null ? 1 : 0;
            locMapStamp = -1f;
            panel = Panel.Map;
        }

        // ------------------------------------------------------------------ tekstura planu lokacji
        static Color32 Shade32(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        static Color32 RoofColor(string mat)
        {
            switch (mat)
            {
                case "thatch": return new Color32(179, 139, 74, 255);
                case "shingle": return new Color32(125, 82, 54, 255);
                case "slate": return new Color32(93, 101, 115, 255);
                case "clay": return new Color32(169, 80, 47, 255);
                case "copper": return new Color32(95, 154, 134, 255);
                case RoofDef.BoneCanopy: return new Color32(128, 96, 75, 255);
                default: return new Color32(200, 168, 120, 255);
            }
        }

        void BuildLocationMap()
        {
            var lv = game.level; var m = lv.map;
            int W = m.w * MapTilePx, H = m.h * MapTilePx;
            if (locMapTex == null || locMapTex.width != W || locMapTex.height != H)
            {
                if (locMapTex != null) Destroy(locMapTex);
                locMapTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            }
            var px = new Color32[W * H];
            var colCache = new Dictionary<string, Color32>();
            Color32 Col(TileDef d) { if (!colCache.TryGetValue(d.id, out var c)) { c = string.IsNullOrEmpty(d.color) ? new Color32(90, 90, 90, 255) : SpriteLib.Hex(d.color); colCache[d.id] = c; } return c; }
            void Put(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[(H - 1 - y) * W + x] = c; }
            // budynek, w którym stoi gracz, pokazujemy od środka; pozostałe – jako dachy
            var pp = game.player.Pos;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int i = m.I(x, y);
                    if (!m.explored[i]) continue;
                    var g = m.G(x, y);
                    var gc = Col(g);
                    float dimK = m.visible[i] ? 1f : 0.72f;
                    for (int sy = 0; sy < MapTilePx; sy++)
                        for (int sx = 0; sx < MapTilePx; sx++)
                        {
                            float n = 0.94f + 0.12f * (((x * 7 + y * 13 + sx * 3 + sy * 5) * 2654435761u >> 28) & 7) / 7f;
                            Put(x * MapTilePx + sx, y * MapTilePx + sy, Shade32(gc, n * dimK));
                        }
                    if (m.feature[i] != 0)
                    {
                        var f = m.F(x, y);
                        var fc = Shade32(Col(f), dimK);
                        bool wallLike = f.opaque || f.id.StartsWith("wall") || f.id == "palisade" || f.id.Contains("rock_wall") || f.id.Contains("mountain");
                        bool tree = f.id.StartsWith("tree") || f.id == "mushroom_giant" || f.id == "hedge";
                        if (wallLike && !tree)
                        {
                            for (int sy = 0; sy < MapTilePx; sy++) for (int sx = 0; sx < MapTilePx; sx++) Put(x * MapTilePx + sx, y * MapTilePx + sy, Shade32(fc, sy == 0 || sx == 0 ? 1.15f : 0.85f));
                        }
                        else if (tree)
                        {
                            for (int sy = 0; sy < MapTilePx; sy++) for (int sx = 0; sx < MapTilePx; sx++) if (!((sx == 0 || sx == MapTilePx - 1) && (sy == 0 || sy == MapTilePx - 1))) Put(x * MapTilePx + sx, y * MapTilePx + sy, Shade32(fc, sy < 2 ? 1.1f : 0.8f));
                        }
                        else if (!f.walk || f.id == "fence")
                        {
                            for (int sy = 1; sy < MapTilePx - 1; sy++) for (int sx = 1; sx < MapTilePx - 1; sx++) Put(x * MapTilePx + sx, y * MapTilePx + sy, fc);
                        }
                    }
                }
            // dachy
            foreach (var rd in lv.roofs)
            {
                if (rd.Covers(pp.x, pp.y)) continue;
                bool seen = false;
                for (int y = rd.y; y < rd.y + rd.h && !seen; y++) for (int x = rd.x; x < rd.x + rd.w; x++) if ((x == rd.x || y == rd.y || x == rd.x + rd.w - 1 || y == rd.y + rd.h - 1) && m.explored[m.I(x, y)]) { seen = true; break; }
                if (!seen) continue;
                var rc = RoofColor(rd.mat);
                int x0 = rd.x * MapTilePx, y0 = rd.y * MapTilePx, x1 = (rd.x + rd.w) * MapTilePx - 1, y1 = (rd.y + rd.h) * MapTilePx - 1;
                int ridge = (y0 + y1) / 2;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float k = rd.mat == "flat" ? 1f : (y < ridge ? 0.82f : 1.04f);
                        if (x == x0 || y == y0 || x == x1 || y == y1) k = 0.55f;
                        else if (rd.mat != "flat" && y == ridge) k = 1.25f;
                        else if (((x + y * 3) & 7) == 0) k *= 0.93f;
                        Put(x, y, Shade32(rc, k));
                    }
                // drzwi zaznaczone jasną kreską
                int dx = rd.doorX * MapTilePx, dy = rd.doorY * MapTilePx;
                for (int k = 1; k < MapTilePx - 1; k++)
                {
                    if (rd.doorSide == 0) Put(dx + k, dy, new Color32(240, 220, 160, 255));
                    else if (rd.doorSide == 2) Put(dx + k, dy + MapTilePx - 1, new Color32(240, 220, 160, 255));
                    else if (rd.doorSide == 1) Put(dx + MapTilePx - 1, dy + k, new Color32(240, 220, 160, 255));
                    else Put(dx, dy + k, new Color32(240, 220, 160, 255));
                }
            }
            locMapTex.SetPixels32(px);
            locMapTex.Apply();
            locMapLevel = lv;
            locMapStamp = Time.unscaledTime;
        }

        // ------------------------------------------------------------------ rysowanie
        void DrawMap()
        {
            var r = PanelRect(Mathf.Min(1200, VW - 20), Mathf.Min(760, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 200, 28), "Mapa", UIStyle.header);
            if (CloseButton(r)) return;
            bool local = game.state.mode == "local" && game.level != null;
            string[] tabs = { "Mapa lokacji", "Mapa świata" };
            for (int i = 0; i < 2; i++)
            {
                bool on = mapTab == i;
                GUI.enabled = i == 1 || local;
                if (GUI.Button(new Rect(r.x + 110 + i * 150, r.y + 12, 144, 28), tabs[i], on ? UIStyle.buttonSel : UIStyle.buttonSmall)) mapTab = i;
                GUI.enabled = true;
            }
            GUI.Label(new Rect(r.x + 420, r.y + 15, r.width - 470, 24), UIStyle.Col("M / Esc / PPM – zamknij mapę", UIStyle.dim), UIStyle.labelSmall);
            if (!local) mapTab = 1;
            var content = new Rect(r.x + 14, r.y + 50, r.width - 28, r.height - 64);
            if (mapTab == 0) DrawLocationMap(content); else DrawWorldOverview(content);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 1 && r.Contains(ev.mousePosition)) { panel = Panel.None; ev.Use(); }
        }

        struct MapMark { public Vector2 pos; public Rect label; public string tip; public P2 target; public bool hasTarget; }

        static void DrawTreasureArea(Rect area)
        {
            GUI.color = new Color(0.65f, 0.45f, 0.95f, 0.24f);
            GUI.DrawTexture(area, SpriteLib.White);
            GUI.color = new Color(0.78f, 0.62f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2), SpriteLib.White);
            GUI.DrawTexture(new Rect(area.x, area.yMax - 2, area.width, 2), SpriteLib.White);
            GUI.DrawTexture(new Rect(area.x, area.y, 2, area.height), SpriteLib.White);
            GUI.DrawTexture(new Rect(area.xMax - 2, area.y, 2, area.height), SpriteLib.White);
            GUI.color = Color.white;
        }

        void DrawLocationMap(Rect area)
        {
            var lv = game.level; var m = lv.map;
            if (locMapTex == null || locMapLevel != lv || Time.unscaledTime - locMapStamp > 0.5f) BuildLocationMap();
            float side = 250;
            var mapArea = new Rect(area.x, area.y, area.width - side - 10, area.height);
            GUI.Box(mapArea, "", UIStyle.panelDark);
            float sc = Mathf.Min((mapArea.width - 12) / m.w, (mapArea.height - 12) / m.h);
            var mr = new Rect(mapArea.x + (mapArea.width - m.w * sc) / 2, mapArea.y + (mapArea.height - m.h * sc) / 2, m.w * sc, m.h * sc);
            GUI.DrawTexture(mr, locMapTex);
            Rect treasureArea = default;
            if (game.VisionMatches(lv))
            {
                var vision = game.state.treasureVision;
                treasureArea = new Rect(mr.x + vision.x * sc, mr.y + vision.y * sc,
                    Mathf.Min(m.w - vision.x, TreasureVision.AreaSize) * sc, Mathf.Min(m.h - vision.y, TreasureVision.AreaSize) * sc);
                DrawTreasureArea(treasureArea);
            }
            Vector2 S(float x, float y) => new Vector2(mr.x + (x + 0.5f) * sc, mr.y + (y + 0.5f) * sc);
            var marks = new List<MapMark>();
            var mouse = Event.current.mousePosition;
            bool Explored(int x, int y) => m.In(x, y) && m.explored[m.I(x, y)];
            // obiekty: zejścia, wyjścia, ołtarze, tablice, studnie, stanowiska
            foreach (var o in lv.objects)
            {
                if (!Explored(o.x, o.y)) continue;
                string tip = null;
                switch (o.kind)
                {
                    case "stairs_down": case "stairs_up": tip = lv.StairLabel(o); break;
                    case "exit":
                        tip = string.IsNullOrEmpty(o.name) ? "Wyjście" : o.name;
                        if (IsShipHatch(o)) tip += "\n" + ShipHatchHint;
                        break;
                    case "altar": tip = string.IsNullOrEmpty(o.name) ? "Ołtarz" : o.name; break;
                    case "notice": tip = "Tablica ogłoszeń – kontrakty"; break;
                    case "well": tip = "Studnia"; break;
                    case "station": tip = o.data == "forge" ? "Kowadło (kowalstwo)" : o.data == "alchemy" ? "Stół alchemiczny" : "Stanowisko"; break;
                    case "portal": tip = "Światło"; break;
                }
                if (tip == null) continue;
                if (view != null && view.RoofCovers(o.x, o.y) && !(lv.RoofAt(o.x, o.y)?.Covers(game.player.x, game.player.y) ?? false)) continue;
                var c = S(o.x, o.y);
                float isz = Mathf.Clamp(sc * 2.4f, 14, 24);
                var spr = SpriteLib.Get("objects", o.sprite);
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(c.x - isz * 0.45f, c.y - isz * 0.1f, isz * 0.9f, isz * 0.4f), SpriteLib.White); GUI.color = Color.white;
                UIStyle.Icon(new Rect(c.x - isz / 2, c.y - isz * 0.8f, isz, isz), spr);
                marks.Add(new MapMark { pos = c, tip = tip, target = new P2(o.x, o.y), hasTarget = true });
            }
            // podpisy miejsc
            var placeList = new List<MapLabel>();
            var labelRects = new List<Rect>();
            foreach (var lb in lv.labels)
            {
                if (!lb.showUnexplored && !Explored(lb.x, lb.y) && !Explored(lb.tx, lb.ty)) continue;
                if (!game.LabelShown(lb)) continue;
                placeList.Add(lb);
                var c = S(lb.x, lb.y);
                Color col = lb.kind == "plaza" || lb.kind == "gate" ? new Color(0.95f, 0.95f, 0.9f) : lb.kind == "dungeon" ? new Color(1f, 0.6f, 0.5f) : lb.kind == "dock" ? new Color(0.6f, 0.85f, 1f) : lb.kind == "landmark" ? new Color(0.85f, 0.8f, 1f) : UIStyle.gold;
                var mark = new MapMark { pos = c, tip = lb.text, target = new P2(lb.tx, lb.ty), hasTarget = true };
                if (TryPlaceMapText(MapTextRect(c, lb.text, mr), mr, labelRects, out var label))
                {
                    float endY = Mathf.Clamp(c.y, label.yMin, label.yMax);
                    if (endY != c.y && c.x >= label.xMin && c.x <= label.xMax)
                    {
                        GUI.color = col;
                        GUI.DrawTexture(new Rect(c.x - 0.5f, Mathf.Min(endY, c.y), 1, Mathf.Abs(endY - c.y)), SpriteLib.White);
                        GUI.color = Color.white;
                    }
                    DrawMapText(label, lb.text, col);
                    labelRects.Add(label);
                    mark.label = label;
                }
                marks.Add(mark);
            }
            // postacie z usługami (karczmarz, kowal, kupiec…) i widoczni wrogowie
            foreach (var a in lv.actors)
            {
                if (a.dead || a == game.player) continue;
                if (a is NpcActor n && !n.hostile)
                {
                    bool parcel = game.DeliveryFor(n) != null;
                    bool service = parcel || !string.IsNullOrEmpty(n.shop) || n.role == "trainer" || n.role == "priest" || n.role == "king" || n.def != null;
                    if (!service || !Explored(n.x, n.y)) continue;
                    var c = S(n.x, n.y);
                    float isz = Mathf.Clamp(sc * 2.6f, 16, 26);
                    GUI.color = new Color(0.95f, 0.8f, 0.35f, 0.85f); GUI.DrawTexture(new Rect(c.x - isz * 0.42f, c.y + isz * 0.02f, isz * 0.84f, 3), SpriteLib.White); GUI.color = Color.white;
                    UIStyle.Icon(new Rect(c.x - isz / 2, c.y - isz * 0.85f, isz, isz), LookSprites.ForNpc(n, db));
                    marks.Add(new MapMark { pos = c, tip = n.name + " – " + n.Title + (parcel ? " (adresat przesyłki)" : ""), target = n.Pos, hasTarget = true });
                }
                else if (a is MonsterActor pet && pet.companion && Explored(pet.x, pet.y))
                {
                    var c = S(pet.x, pet.y);
                    float isz = Mathf.Clamp(sc * 2.6f, 16, 26);
                    GUI.color = new Color(0.45f, 0.85f, 0.45f, 0.85f); GUI.DrawTexture(new Rect(c.x - isz * 0.42f, c.y + isz * 0.02f, isz * 0.84f, 3), SpriteLib.White); GUI.color = Color.white;
                    UIStyle.Icon(new Rect(c.x - isz / 2, c.y - isz * 0.85f, isz, isz), SpriteLib.Get("actors", pet.def.sprite));
                    marks.Add(new MapMark { pos = c, tip = game.CompanionLabel + " – twój towarzysz" });
                }
                else if (game.CanSee(a) && game.IsHostileToPlayer(a))
                {
                    var c = S(a.x, a.y);
                    float d = Mathf.Max(5, sc * 1.2f);
                    GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - d / 2 - 1, c.y - d / 2 - 1, d + 2, d + 2), SpriteLib.White);
                    GUI.color = new Color(0.95f, 0.25f, 0.2f); GUI.DrawTexture(new Rect(c.x - d / 2, c.y - d / 2, d, d), SpriteLib.White); GUI.color = Color.white;
                    marks.Add(new MapMark { pos = c, tip = a is MonsterActor ma ? ma.def.name + " (wróg)" : (a as NpcActor)?.name + " (wrogi)" });
                }
            }
            // gracz – pulsujący znacznik
            {
                var c = S(game.player.x, game.player.y);
                float pulse = 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                float d = Mathf.Max(10, sc * 2.2f) * pulse;
                GUI.color = new Color(1f, 0.92f, 0.4f, 0.45f); GUI.DrawTexture(new Rect(c.x - d / 2, c.y - d / 2, d, d), SpriteLib.White); GUI.color = Color.white;
                float isz = Mathf.Clamp(sc * 2.8f, 18, 28);
                UIStyle.Icon(new Rect(c.x - isz / 2, c.y - isz * 0.85f, isz, isz), PlayerSprite());
                marks.Add(new MapMark { pos = c, tip = "Tu jesteś" });
            }
            // podpowiedź i klik
            MapMark? best = null; float bd = 14f * 14f;
            foreach (var mk in marks)
            {
                if (mk.label.Contains(mouse)) { best = mk; break; }
                float dd = (mk.pos - mouse).sqrMagnitude;
                if (dd < bd) { bd = dd; best = mk; }
            }
            if (mr.Contains(mouse))
            {
                var t = new P2(Mathf.FloorToInt((mouse.x - mr.x) / sc), Mathf.FloorToInt((mouse.y - mr.y) / sc));
                if (best != null) tooltipText = best.Value.tip + (best.Value.hasTarget ? UIStyle.Col("\nKliknij, aby tam pójść.", UIStyle.dim) : "");
                else if (treasureArea.width > 0 && treasureArea.Contains(mouse)) tooltipText = "Proroczy Sen – obszar poszukiwań";
                else if (m.In(t) && m.explored[m.I(t.x, t.y)])
                {
                    var rd = lv.RoofAt(t.x, t.y);
                    if (rd != null && !string.IsNullOrEmpty(rd.name)) tooltipText = rd.name + UIStyle.Col("\nKliknij, aby tam pójść.", UIStyle.dim);
                }
                var ev = Event.current;
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    P2 dest = best != null && best.Value.hasTarget ? best.Value.target : t;
                    var rd = best == null ? lv.RoofAt(t.x, t.y) : null;
                    if (rd != null && !rd.Covers(game.player.x, game.player.y)) dest = DoorFront(rd);
                    GoTo(dest);
                    ev.Use();
                }
            }
            // panel boczny: miejsca i legenda
            var sr = new Rect(mapArea.xMax + 10, area.y, side, area.height);
            GUI.Box(sr, "", UIStyle.panelDark);
            float y = sr.y + 8;
            string title = game.LocName(game.state.location);
            if (lv.floor > 0) title = lv.name;
            else if (lv.depth > 0) title += " – poziom " + lv.depth;
            if (lv.isDeathRealm) title = "Kraina Umarłych";
            GUI.Label(new Rect(sr.x + 10, y, side - 20, 44), title, new GUIStyle(UIStyle.labelBold) { wordWrap = true }); y += 44;
            GUI.Label(new Rect(sr.x + 10, y, side - 20, 20), UIStyle.Col("Miejsca (kliknij, by pójść):", UIStyle.dim), UIStyle.labelSmall); y += 22;
            float listH = sr.height - 250;
            var lr = new Rect(sr.x + 6, y, side - 12, listH);
            // długie nazwy (karczma „Pod Wesołym Niedźwiedziem”) zawijają się w dwa wiersze zamiast wychodzić poza przycisk
            float bw = side - 32, total = 0;
            var rowHs = new float[placeList.Count];
            for (int i = 0; i < placeList.Count; i++) { rowHs[i] = Mathf.Max(24, Mathf.Ceil(UIStyle.buttonWrap.CalcHeight(new GUIContent(placeList[i].text), bw)) + 2); total += rowHs[i]; }
            total = Mathf.Max(listH, total);
            mapPlacesScroll = GUI.BeginScrollView(lr, mapPlacesScroll, new Rect(0, 0, side - 30, total));
            float ry = 0;
            for (int i = 0; i < placeList.Count; i++)
            {
                var lb = placeList[i];
                if (GUI.Button(new Rect(0, ry, bw, rowHs[i] - 2), lb.text, UIStyle.buttonWrap)) { GoTo(new P2(lb.tx, lb.ty)); }
                ry += rowHs[i];
            }
            if (placeList.Count == 0) GUI.Label(new Rect(4, 0, side - 36, 60), UIStyle.Col(game.Substitute("Nic tu jeszcze nie {g:odkryłeś|odkryłaś}."), UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();
            y = sr.yMax - 214;
            GUI.Label(new Rect(sr.x + 10, y, side - 20, 20), "Legenda", UIStyle.labelBold); y += 24;
            LegendRow(sr.x + 10, ref y, PlayerSprite(), null, "ty");
            LegendRow(sr.x + 10, ref y, SpriteLib.Get("actors", "npc_human_merchant"), null, "kupcy, karczmarze, kapłani…");
            LegendRow(sr.x + 10, ref y, SpriteLib.Get("objects", "stairs_down"), null, "wejścia i zejścia");
            LegendRow(sr.x + 10, ref y, SpriteLib.Get("objects", "altar_pansus"), null, "ołtarze i kapliczki");
            LegendRow(sr.x + 10, ref y, null, new Color(0.95f, 0.25f, 0.2f), "widoczni wrogowie");
            GUI.Label(new Rect(sr.x + 10, y + 2, side - 20, 40), UIStyle.Col("Dachy chowają się, gdy wejdziesz do budynku.", UIStyle.dim), UIStyle.wrapSmall);
        }
        Vector2 mapPlacesScroll;

        void LegendRow(float x, ref float y, Sprite s, Color? c, string text)
        {
            if (s != null) UIStyle.Icon(new Rect(x, y - 2, 22, 22), s);
            else if (c.HasValue) { GUI.color = c.Value; GUI.DrawTexture(new Rect(x + 6, y + 5, 10, 10), SpriteLib.White); GUI.color = Color.white; }
            GUI.Label(new Rect(x + 28, y, 200, 20), text, UIStyle.labelSmall);
            y += 26;
        }

        static GUIStyle mapTextStyle, mapTextShadow;
        Rect MapText(Vector2 c, string text, Color col, Rect bounds = default)
        {
            var rect = MapTextRect(c, text, bounds);
            DrawMapText(rect, text, col);
            return rect;
        }

        static Rect MapTextRect(Vector2 c, string text, Rect bounds)
        {
            if (mapTextStyle == null)
            {
                mapTextStyle = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 12, richText = false };
                mapTextShadow = new GUIStyle(mapTextStyle) { normal = { textColor = new Color(0, 0, 0, 0.9f) } };
            }
            var size = mapTextStyle.CalcSize(new GUIContent(text));
            var rr = new Rect(c.x - size.x / 2, c.y - size.y / 2, size.x, size.y);
            if (bounds.width > 0)   // podpis przy krawędzi widoku przesuwa się do środka zamiast się urywać
            {
                rr.x = Mathf.Clamp(rr.x, bounds.x + 4, Mathf.Max(bounds.x + 4, bounds.xMax - rr.width - 4));
                rr.y = Mathf.Clamp(rr.y, bounds.y + 2, Mathf.Max(bounds.y + 2, bounds.yMax - rr.height - 2));
            }
            return rr;
        }

        static bool TryPlaceMapText(Rect preferred, Rect bounds, List<Rect> occupied, out Rect rect)
        {
            const float verticalGap = 4, horizontalGap = 7;
            rect = preferred;
            if (preferred.width + 8 > bounds.width) return false;
            bool Find(bool above, out Rect candidate)
            {
                candidate = preferred;
                while (candidate.yMin >= bounds.yMin + 2 && candidate.yMax <= bounds.yMax - 2)
                {
                    var spaced = new Rect(candidate.x - horizontalGap, candidate.y - verticalGap,
                        candidate.width + 2 * horizontalGap, candidate.height + 2 * verticalGap);
                    int collision = occupied.FindIndex(other => spaced.Overlaps(other));
                    if (collision < 0) return true;
                    var other = occupied[collision];
                    candidate.y = above ? other.yMin - candidate.height - verticalGap - 1 : other.yMax + verticalGap + 1;
                }
                return false;
            }
            bool roomAbove = Find(true, out var top);
            bool roomBelow = Find(false, out var bottom);
            rect = roomAbove && (!roomBelow || preferred.y - top.y <= bottom.y - preferred.y) ? top : bottom;
            return roomAbove || roomBelow;
        }

        static void DrawMapText(Rect rr, string text, Color col)
        {
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(rr.x - 3, rr.y + 1, rr.width + 6, rr.height - 2), SpriteLib.White); GUI.color = Color.white;
            foreach (var o in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) }) GUI.Label(new Rect(rr.x + o.x, rr.y + o.y, rr.width, rr.height), text, mapTextShadow);
            mapTextStyle.normal.textColor = col;
            GUI.Label(rr, text, mapTextStyle);
        }

        static P2 DoorFront(RoofDef rd)
        {
            switch (rd.doorSide)
            {
                case 0: return new P2(rd.doorX, rd.doorY - 1);
                case 1: return new P2(rd.doorX + 1, rd.doorY);
                case 3: return new P2(rd.doorX - 1, rd.doorY);
                default: return new P2(rd.doorX, rd.doorY + 1);
            }
        }

        /// <summary>Zamyka mapę i prowadzi postać do wskazanego pola (albo najbliższego osiągalnego obok).</summary>
        void GoTo(P2 dest)
        {
            var lv = game.level;
            if (lv == null || !lv.map.In(dest)) return;
            panel = Panel.None;
            if (dest == game.player.Pos) return;
            var o = lv.ObjectAt(dest.x, dest.y);
            if (game.SetAutoPath(dest))
            {
                if (o != null && (o.blocks || o.kind == "stairs_down" || o.kind == "stairs_up" || o.kind == "exit"))
                {
                    if (o.blocks && game.autoPath.Count > 0) game.autoPath.RemoveAt(game.autoPath.Count - 1);
                    pendingInteract = null;
                }
                game.Msg("Idziesz we wskazane miejsce. (Dowolny klawisz ruchu przerywa marsz.)", MsgType.Info);
                return;
            }
            // cel zablokowany – spróbuj sąsiednich pól
            foreach (var d in new[] { new P2(0, 1), new P2(0, -1), new P2(1, 0), new P2(-1, 0), new P2(1, 1), new P2(-1, 1), new P2(1, -1), new P2(-1, -1) })
                if (game.SetAutoPath(new P2(dest.x + d.x, dest.y + d.y))) return;
            game.Msg("Nie znasz drogi w to miejsce.", MsgType.Info);
        }

        // ------------------------------------------------------------------ mapa świata (z planerem podróży)
        Vector2 worldSideScroll;
        float worldSideH = 600;
        float worldZoom = 1f;
        Vector2 worldCenter = new Vector2(-1, -1);   // środek widoku w pikselach mapy świata
        bool worldDragging, worldDragMoved;
        Vector2 worldDragFrom;

        /// <summary>Przybliża/oddala podgląd mapy świata, utrzymując w miejscu punkt pod kursorem.</summary>
        void ZoomWorldOverview(float k, Vector2 local, Vector2 size, float fit)
        {
            float sc0 = fit * worldZoom;
            var mapPt = worldCenter + (local - size / 2) / sc0;
            worldZoom = Mathf.Clamp(worldZoom * k, 1f, 8f);
            float sc1 = fit * worldZoom;
            worldCenter = mapPt - (local - size / 2) / sc1;
            ClampWorldCenter(size, sc1);
        }

        void ClampWorldCenter(Vector2 size, float sc)
        {
            float mw = db.config.worldMapWidth, mh = db.config.worldMapHeight;
            float hx = size.x / 2 / sc, hy = size.y / 2 / sc;
            worldCenter.x = mw <= hx * 2 ? mw / 2 : Mathf.Clamp(worldCenter.x, hx, mw - hx);
            worldCenter.y = mh <= hy * 2 ? mh / 2 : Mathf.Clamp(worldCenter.y, hy, mh - hy);
        }

        /// <summary>Przycina odcinek do prostokąta (Liang–Barsky). Fałsz, gdy odcinek leży całkiem poza nim.</summary>
        static bool ClipSegment(ref Vector2 a, ref Vector2 b, Rect r)
        {
            float t0 = 0, t1 = 1; var d = b - a;
            bool Edge(float p, float q)
            {
                if (Mathf.Abs(p) < 1e-6f) return q >= 0;
                float t = q / p;
                if (p < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
                return true;
            }
            if (!Edge(-d.x, a.x - r.xMin) || !Edge(d.x, r.xMax - a.x) || !Edge(-d.y, a.y - r.yMin) || !Edge(d.y, r.yMax - a.y)) return false;
            var a0 = a; a = a0 + d * t0; b = a0 + d * t1;
            return true;
        }

        // ---- linie mapy świata rysowane przez GL: IMGUI przycina obrócony pasek PRZED obrotem (do prostokąta grupy),
        // więc długie połączenia urywały się w połowie przy przybliżeniu. GL rysuje dokładnie odcinek przycięty do widoku.
        struct MapLine { public Vector2 a, b; public Color c; public float w; }
        readonly List<MapLine> mapLines = new List<MapLine>();
        static Material lineMat; static bool lineMatTried;
        static Material LineMat()
        {
            if (lineMatTried) return lineMat;
            lineMatTried = true;
            var sh = Shader.Find("Hidden/Internal-Colored");
            if (sh == null) return null;
            lineMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            lineMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            lineMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            lineMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            lineMat.SetInt("_ZWrite", 0);
            lineMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            return lineMat;
        }

        /// <summary>Dodaje odcinek (współrzędne lokalne grupy) przycięty do widoku; rysuje go FlushMapLines.</summary>
        void MapLineAdd(Vector2 a, Vector2 b, Color col, float width, Rect view)
        {
            if (!ClipSegment(ref a, ref b, view)) return;
            mapLines.Add(new MapLine { a = a, b = b, c = col, w = width });
        }

        void FlushMapLines(Vector2 groupOffset, Rect view)
        {
            if (mapLines.Count == 0) return;
            if (Event.current.type == EventType.Repaint)
            {
                var mat = LineMat();
                if (mat != null && mat.SetPass(0))
                {
                    var gm = GUI.matrix; float sh = UnityEngine.Screen.height;
                    GL.PushMatrix(); GL.LoadPixelMatrix();
                    GL.Begin(GL.QUADS);
                    foreach (var l in mapLines)
                    {
                        // GUI (lewy górny róg, przed skalowaniem) → piksele ekranu (lewy dolny róg)
                        var pa = gm.MultiplyPoint3x4(new Vector3(l.a.x + groupOffset.x, l.a.y + groupOffset.y, 0));
                        var pb = gm.MultiplyPoint3x4(new Vector3(l.b.x + groupOffset.x, l.b.y + groupOffset.y, 0));
                        var A = new Vector2(pa.x, sh - pa.y); var B = new Vector2(pb.x, sh - pb.y);
                        var d = B - A; float len = d.magnitude;
                        if (len < 0.01f) continue;
                        float hw = l.w * 0.5f * guiScale;
                        var n = new Vector2(-d.y, d.x) / len * hw;
                        GL.Color(l.c);
                        GL.Vertex3(A.x + n.x, A.y + n.y, 0); GL.Vertex3(B.x + n.x, B.y + n.y, 0);
                        GL.Vertex3(B.x - n.x, B.y - n.y, 0); GL.Vertex3(A.x - n.x, A.y - n.y, 0);
                    }
                    GL.End(); GL.PopMatrix();
                }
                else
                    // awaryjnie (brak shadera): krótkie kawałki obróconych pasków – błąd przycinania najwyżej kilka pikseli przy krawędzi
                    foreach (var l in mapLines)
                    {
                        var d = l.b - l.a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 10f));
                        for (int i = 0; i < n; i++) LineGUI(l.a + d * (i / (float)n), l.a + d * ((i + 1) / (float)n), l.c, l.w, groupOffset);
                    }
            }
            mapLines.Clear();
        }

        static void LineGUI(Vector2 a, Vector2 b, Color col, float width, Vector2 groupOffset = default)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 0.5f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            // obrót wokół punktu w (niezgrupowanych) współrzędnych GUI, przed skalowaniem interfejsu
            var pv = a + groupOffset;
            GUI.matrix = m * Matrix4x4.TRS(pv, Quaternion.Euler(0, 0, ang), Vector3.one) * Matrix4x4.TRS(-pv, Quaternion.identity, Vector3.one);
            GUI.color = col;
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2, len, width), SpriteLib.White);
            GUI.matrix = m; GUI.color = Color.white;
        }

        static GUIStyle questBadgeStyle;

        void DrawQuestMapBadge(Rect rect)
        {
            if (questBadgeStyle == null)
                questBadgeStyle = new GUIStyle(UIStyle.center)
                {
                    fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false,
                    padding = new RectOffset(0, 0, 0, 0), normal = { textColor = Color.black }
                };
            GUI.color = Color.black;
            GUI.DrawTexture(rect, SpriteLib.White);
            GUI.color = new Color(0.43f, 0.94f, 0.87f);
            GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), SpriteLib.White);
            GUI.color = Color.white;
            GUI.Label(rect, "!", questBadgeStyle);
        }

        void DrawWorldOverview(Rect area)
        {
            if (worldMapTex == null) worldMapTex = Resources.Load<Texture2D>("Arthalion/Sprites/world/" + db.config.worldMapTexture);
            float side = 350;
            var mapArea = new Rect(area.x, area.y, area.width - side - 10, area.height);
            GUI.Box(mapArea, "", UIStyle.panelDark);
            float mw = db.config.worldMapWidth, mh = db.config.worldMapHeight;
            var ev = Event.current;
            var inner = new Rect(mapArea.x + 4, mapArea.y + 4, mapArea.width - 8, mapArea.height - 8);
            float fit = Mathf.Min(inner.width / mw, inner.height / mh);
            if (worldCenter.x < 0) worldCenter = new Vector2(mw / 2, mh / 2);
            // przybliżanie kółkiem (wokół kursora) i klawiszami +/−
            if (ev.type == EventType.ScrollWheel && inner.Contains(ev.mousePosition))
            {
                ZoomWorldOverview(ev.delta.y > 0 ? 1 / 1.25f : 1.25f, ev.mousePosition - inner.position, inner.size, fit);
                ev.Use();
            }
            if (ev.type == EventType.KeyDown)
            {
                if (ev.keyCode == KeyCode.Equals || ev.keyCode == KeyCode.KeypadPlus || ev.keyCode == KeyCode.Plus) { ZoomWorldOverview(1.25f, inner.size / 2, inner.size, fit); ev.Use(); }
                else if (ev.keyCode == KeyCode.Minus || ev.keyCode == KeyCode.KeypadMinus) { ZoomWorldOverview(1 / 1.25f, inner.size / 2, inner.size, fit); ev.Use(); }
            }
            float sc = fit * worldZoom;
            ClampWorldCenter(inner.size, sc);
            GUI.BeginGroup(inner);
            var mouse = ev.mousePosition;   // w grupie – współrzędne lokalne
            var mr = new Rect(inner.width / 2 - worldCenter.x * sc, inner.height / 2 - worldCenter.y * sc, mw * sc, mh * sc);
            if (worldMapTex != null) GUI.DrawTexture(mr, worldMapTex);
            if (game.state.treasureVision is TreasureVision vision && db.Location(vision.location) is LocationDef treasureLocation)
            {
                Vector2 mark = MapPoint((treasureLocation.x, treasureLocation.y));
                float half = Mathf.Clamp(80f * sc, 18f, 75f);
                DrawTreasureArea(new Rect(mark.x - half, mark.y - half, half * 2, half * 2));
            }
            var clipOff = inner.position;
            var localView = new Rect(0, 0, inner.width, inner.height);
            string hereId = game.state.worldNode;
            if (selectedNode == hereId) selectedNode = null;
            // sieć dróg, ścieżek i szlaków wodnych (jak na mapie podróży) – widoczna przy każdym przybliżeniu
            if (ev.type == EventType.Repaint)
            {
                float rw = worldZoom >= 2f ? 3f : 2f;
                foreach (var rt in db.routes)
                {
                    if (rt.retired) continue;
                    var la = db.Location(rt.a); var lb = db.Location(rt.b);
                    if (la == null || lb == null) continue;
                    if (la.hidden && !game.Loc(la.id).discovered || lb.hidden && !game.Loc(lb.id).discovered) continue;
                    Color rc = MapStyle.RouteColor(rt.type);
                    var path = game.RouteMapPath(rt);
                    for (int i = 1; i < path.Count; i++)
                        MapLineAdd(MapPoint(path[i - 1]), MapPoint(path[i]), rc, rw, localView);
                }
            }
            // zaplanowana trasa
            var shownPlan = plan != null && plan.error == null && plan.legs.Count > 0 && (game.Traveling || plan.legs[plan.legs.Count - 1].to == selectedNode) ? plan : null;
            var planCol = new List<MapLine>();   // kolor trasy rysowany nad czarnym obrysem
            if (shownPlan != null && ev.type == EventType.Repaint)
            {
                int legsDone = game.Traveling ? shownPlan.legs.Count - game.state.travelPath.Count : 0;   // przebyte odcinki są przygaszone
                for (int li = 0; li < shownPlan.legs.Count; li++)
                {
                    var leg = shownPlan.legs[li];
                    var path = game.RouteMapPath(leg.route);
                    bool forward = leg.route.a == leg.from;
                    Color lc = MapStyle.PlanColor(leg.mode);
                    if (li < legsDone) lc = MapStyle.Done(lc);
                    for (int i = 1; i < path.Count; i++)
                    {
                        int to = forward ? i : path.Count - 1 - i;
                        var a = MapPoint(path[to + (forward ? -1 : 1)]);
                        var b = MapPoint(path[to]);
                        MapLineAdd(a, b, MapStyle.PlanOutline, 5f, localView);
                        planCol.Add(new MapLine { a = a, b = b, c = lc, w = 2.5f });
                    }
                }
            }
            foreach (var pl in planCol) MapLineAdd(pl.a, pl.b, pl.c, pl.w, localView);
            FlushMapLines(clipOff, localView);
            Vector2 MapPoint((float x, float y) p) => new Vector2(mr.x + p.x * sc, mr.y + p.y * sc);
            foreach (var route in db.routes)
            {
                if (!game.KnowsSeaPassage(route)) continue;
                var path = game.RouteMapPath(route);
                if (path.Count < 2) continue;
                int middle = path.Count / 2;
                var point = (MapPoint(path[middle - 1]) + MapPoint(path[middle])) * 0.5f;
                if (!localView.Contains(point)) continue;
                var badge = new Rect(point.x - 7, point.y - 7, 14, 14);
                UIStyle.Icon(badge, SpriteLib.Get("world", "node_port"), UIStyle.gold);
                if (badge.Contains(mouse)) tooltipText = "Znane przejście przez zatokę · rejs krótszy o 2 h.";
            }
            var questsByLocation = new Dictionary<string, List<string>>();
            foreach (var quest in game.state.quests.Values)
            {
                var location = game.QuestMapLocation(quest);
                if (location == null) continue;
                if (!questsByLocation.TryGetValue(location.id, out var names))
                    questsByLocation[location.id] = names = new List<string>();
                names.Add(db.Quest(quest.id).name);
            }
            var questBadges = new List<Rect>();
            string hoverTip = null, hoverId = null, labelHoverId = null, labelTip = null;
            string badgeHoverId = null, badgeTip = null;
            float bd = 12f * 12f;
            int known = 0, visited = 0;
            bool allNames = worldZoom >= 2.4f;
            foreach (var l in db.locations.Values)
            {
                if (l.worldParent != null) continue;
                var ls = game.Loc(l.id);
                bool questTarget = questsByLocation.TryGetValue(l.id, out var quests);
                if (l.hidden && !ls.discovered && !questTarget) continue;
                if (ls.discovered) known++;
                if (ls.visited) visited++;
                var c = new Vector2(mr.x + l.x * sc, mr.y + l.y * sc);
                if (c.x < -20 || c.y < -20 || c.x > inner.width + 20 || c.y > inner.height + 20) continue;
                bool big = l.type == "capital" || l.type == "city";
                // te same ikony miejsc co na mapie podróży (WorldMapView)
                float d = 22f * (l.type == "capital" ? 1.25f : l.type == "city" ? 1.12f : 1f) * Mathf.Lerp(1f, 1.3f, Mathf.Clamp01((worldZoom - 1) / 4));
                bool selHere = l.id == selectedNode || (shownPlan != null && l.id == shownPlan.legs[shownPlan.legs.Count - 1].to);   // wybrany albo cel trwającej podróży
                if (selHere)
                {
                    // pierścień z miękką poświatą, lekko „oddychający” (zamiast pełnego żółtego kwadratu)
                    float rs = d * 2.1f + 1.5f * Mathf.Sin(Time.unscaledTime * 3f);
                    float al = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 3f);
                    GUI.color = new Color(1f, 0.82f, 0.35f, al);
                    GUI.DrawTexture(new Rect(c.x - rs / 2, c.y - rs / 2, rs, rs), SpriteLib.SelectRing);
                    GUI.color = Color.white;
                }
                var nodeIcon = SpriteLib.Get("world", "node_" + WorldMapView.NodeKind(l));
                if (nodeIcon != null) UIStyle.Icon(new Rect(c.x - d / 2, c.y - d / 2, d, d), nodeIcon, ls.visited ? Color.white : ls.discovered ? new Color(0.95f, 0.9f, 0.8f) : new Color(0.8f, 0.8f, 0.8f, 0.75f));
                else { GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 4, c.y - 4, 8, 8), SpriteLib.White); GUI.color = Color.white; }
                bool onBadge = false;
                if (questTarget)
                {
                    float badgeX = c.x + d / 2 + 3;
                    if (badgeX + 14 > inner.width) badgeX = c.x - d / 2 - 17;
                    var badge = new Rect(badgeX, c.y - 8, 14, 16);
                    questBadges.Add(badge);
                    onBadge = badge.Contains(mouse);
                }
                bool onLabel = false;
                // nazwy poza paskiem podpowiedzi u dołu (ten zostaje czytelny)
                if ((big || allNames || l.id == hereId || selHere) && (c.y < inner.height - 34 || l.id == hereId || selHere))
                {
                    var lr = MapText(c + new Vector2(0, -12), l.name, l.id == hereId ? new Color(1f, 0.95f, 0.5f) : selHere ? UIStyle.gold : ls.discovered ? new Color(0.95f, 0.92f, 0.85f) : new Color(0.8f, 0.78f, 0.72f), new Rect(0, 0, inner.width, inner.height - 24));
                    onLabel = new Rect(lr.x - 3, lr.y - 1, lr.width + 6, lr.height + 2).Contains(mouse);   // nazwa też jest klikalna
                    if (onLabel) labelHoverId = l.id;
                }
                float dd = (c - mouse).sqrMagnitude;
                if (dd < bd || onLabel || onBadge)
                {
                    string tip = "<b>" + l.name + "</b>\n" + KindName(l) + (ls.visited ? UIStyle.Col("  · odwiedzone", UIStyle.good) : ls.discovered ? UIStyle.Col("  · jeszcze nie odwiedzone", UIStyle.dim) : UIStyle.Col("  · znane tylko ze słyszenia", UIStyle.dim)) +
                                 (questTarget ? "\n" + U.Plural(quests.Count, "Zadanie", "Zadania", "Zadania") + ": " + string.Join(", ", quests) : "") +
                                 (l.id == hereId ? UIStyle.Col("\nJesteś tutaj.", UIStyle.gold) : UIStyle.Col("\nKliknij, aby zaplanować podróż.", UIStyle.dim));
                    if (onBadge) { badgeHoverId = l.id; badgeTip = tip; }
                    if (onLabel) labelTip = tip;
                    else if (dd < bd) { bd = dd; hoverId = l.id; hoverTip = tip; }
                }
            }
            // gracz
            game.TravelPosition(out float px, out float py);
            {
                var c = new Vector2(mr.x + px * sc, mr.y + py * sc);
                float pulse = 14f + 4f * Mathf.Sin(Time.unscaledTime * 5f);
                GUI.color = new Color(1f, 0.92f, 0.4f, 0.5f); GUI.DrawTexture(new Rect(c.x - pulse / 2, c.y - pulse / 2, pulse, pulse), SpriteLib.White); GUI.color = Color.white;
                UIStyle.Icon(new Rect(c.x - 12, c.y - 22, 24, 24), PlayerSprite());   // portret postaci tam, gdzie jesteś
            }
            foreach (var badge in questBadges) DrawQuestMapBadge(badge);
            if (badgeHoverId != null) { hoverId = badgeHoverId; hoverTip = badgeTip; }
            else if (labelHoverId != null) { hoverId = labelHoverId; hoverTip = labelTip; }
            var localArea = new Rect(0, 0, inner.width, inner.height);
            if (localArea.Contains(mouse) && !worldDragging && hoverTip != null) tooltipText = hoverTip;
            // przeciąganie mapy (LPM) albo klik w miejsce
            var zoomBtns = new Rect(4, 4, 40, 136);   // obszar przycisków +/− (rysowanych niżej)
            if (ev.type == EventType.MouseDown && ev.button == 0 && localArea.Contains(mouse) && !zoomBtns.Contains(mouse)) { worldDragging = true; worldDragMoved = false; worldDragFrom = mouse; ev.Use(); }
            else if (ev.type == EventType.MouseDrag && worldDragging)
            {
                if ((mouse - worldDragFrom).magnitude > 4) worldDragMoved = true;
                if (worldDragMoved) worldCenter -= ev.delta / sc;
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0 && worldDragging)
            {
                worldDragging = false;
                if (!worldDragMoved && !game.Traveling)
                {
                    if (hoverId != null && hoverId != hereId) { selectedNode = hoverId; RecalcPlan(); worldSideScroll = Vector2.zero; }
                    else { selectedNode = null; plan = null; }
                }
                ev.Use();
            }
            GUI.EndGroup();
            // przyciski przybliżenia
            var zb = new Rect(inner.x + 8, inner.y + 8, 30, 28);
            if (GUI.Button(zb, "+", UIStyle.buttonSmall)) ZoomWorldOverview(1.4f, inner.size / 2, inner.size, fit);
            if (zb.Contains(ev.mousePosition)) tooltipText = "Przybliż (kółko myszy, +)";
            zb.y += 32;
            if (GUI.Button(zb, "−", UIStyle.buttonSmall)) ZoomWorldOverview(1 / 1.4f, inner.size / 2, inner.size, fit);
            if (zb.Contains(ev.mousePosition)) tooltipText = "Oddal (kółko myszy, −)";
            zb.y += 32;
            if (GUI.Button(zb, "◎", UIStyle.buttonSmall)) { game.TravelPosition(out float cx, out float cy); worldCenter = new Vector2(cx, cy); if (worldZoom < 2f) worldZoom = 2f; }
            if (zb.Contains(ev.mousePosition)) tooltipText = "Pokaż, gdzie jesteś";
            zb.y += 32;
            if (GUI.Button(zb, "▣", UIStyle.buttonSmall)) { worldZoom = 1f; worldCenter = new Vector2(mw / 2, mh / 2); }
            if (zb.Contains(ev.mousePosition)) tooltipText = "Cały świat";
            GUI.Label(new Rect(inner.x + 44, inner.yMax - 22, inner.width - 50, 20), UIStyle.Col("Kółko myszy – przybliżenie · przeciągnij, by przesunąć · ×" + worldZoom.ToString("0.0"), UIStyle.dim), UIStyle.labelSmall);

            // ---- panel boczny: gdzie jestem + planer podróży
            var sr = new Rect(mapArea.xMax + 10, area.y, side, area.height);
            GUI.Box(sr, "", UIStyle.panelDark);
            float iw = side - 34;
            worldSideScroll = GUI.BeginScrollView(new Rect(sr.x + 6, sr.y + 6, side - 12, sr.height - 12), worldSideScroll, new Rect(0, 0, iw + 8, Mathf.Max(sr.height - 14, worldSideH)));
            float x = 6, y = 4;
            string where = game.state.mode == "world" ? (game.Traveling ? "W drodze do: " + game.LocName(game.state.travelDest) : "Na szlaku przy: " + game.LocName(game.state.worldNode)) : "Jesteś w: " + game.LocName(game.state.location);
            float wh0 = UIStyle.wrap.CalcHeight(new GUIContent(where), iw);
            GUI.Label(new Rect(x, y, iw, wh0), where, UIStyle.wrap); y += wh0 + 2;
            GUI.Label(new Rect(x, y, iw, 18), UIStyle.Col("Znane miejsca: " + known + " · odwiedzone: " + visited, UIStyle.dim), UIStyle.labelSmall); y += 24;
            if (game.Traveling)
            {
                GUI.Label(new Rect(x, y, iw, 36), "Przystanki: " + string.Join(", ", game.state.travelPath.ConvertAll(n => game.LocName(n))), UIStyle.wrapSmall); y += 40;
                if (game.CanStopAtNextStop)
                {
                    var stopR = new Rect(x, y, iw, 32);
                    if (GUI.Button(stopR, "Zatrzymaj się w: " + game.LocName(game.state.travelPath[0]), UIStyle.buttonSmall)) StopTravelAtNextStop();
                    if (stopR.Contains(Event.current.mousePosition)) tooltipText = "<b>Zatrzymaj się na przystanku</b>\nPodróż dojedzie do najbliższego miejsca na trasie i tam się skończy.";
                    y += 38;
                }
                GUI.Label(new Rect(x, y, iw, 40), UIStyle.Col("Zamknij mapę (M), by podróż toczyła się dalej. Nagłe zdarzenia na szlaku mogą ją przerwać.", UIStyle.dim), UIStyle.wrapSmall); y += 44;
            }
            else if (selectedNode != null && db.Location(selectedNode) != null)
            {
                var l = db.Location(selectedNode);
                var ls = game.Loc(selectedNode);
                GUI.Label(new Rect(x, y, iw - 30, 24), "<b>Cel: " + l.name + "</b>", UIStyle.label);
                if (GUI.Button(new Rect(x + iw - 26, y, 26, 22), "×", UIStyle.buttonSmall)) { selectedNode = null; plan = null; GUI.EndScrollView(); return; }
                y += 24;
                string danger = l.danger <= 0 ? UIStyle.Col("bezpiecznie", UIStyle.good) : l.danger <= 2 ? UIStyle.Col("umiarkowanie groźnie", UIStyle.gold) : l.danger <= 4 ? UIStyle.Col("niebezpiecznie", UIStyle.bad) : UIStyle.Col("śmiertelnie groźnie", new Color(1, 0.2f, 0.2f));
                string info = UIStyle.Col(KindName(l) + (l.kingdom != null ? " · " + game.KingdomName(l.kingdom) : ""), UIStyle.dim) + "\nZagrożenie: " + danger + (ls.visited ? "" : UIStyle.Col(" (nieodwiedzone)", UIStyle.dim));
                string fairInfo = game.FairInfo(l.id);
                if (fairInfo != null) info += "\n" + UIStyle.Col(fairInfo, game.FairActive(l.id) ? UIStyle.gold : UIStyle.dim);
                float ih = UIStyle.wrapSmall.CalcHeight(new GUIContent(info), iw);
                GUI.Label(new Rect(x, y, iw, ih), info, UIStyle.wrapSmall); y += ih + 6;
                y = DrawTravelPlanner(x, y, iw);
            }
            else
            {
                string hint = TravelBlocker() ?? "Kliknij miejsce na mapie, aby zaplanować podróż – trasa, czas, koszt i prowiant pojawią się tutaj.";
                float hh = UIStyle.wrapSmall.CalcHeight(new GUIContent(hint), iw);
                GUI.Label(new Rect(x, y, iw, hh), UIStyle.Col(hint, TravelBlocker() != null ? UIStyle.bad : UIStyle.dim), UIStyle.wrapSmall); y += hh + 8;
                var nbrs = Neighbours(hereId);
                if (nbrs.Count > 0)
                {
                    GUI.Label(new Rect(x, y, iw, 22), "Drogi stąd prowadzą do:", UIStyle.labelBold); y += 24;
                    y = DrawNeighbourButtons(nbrs, NeighbourRowHeights(nbrs, iw), x, y, iw, focusMap: false);
                }
            }
            // legenda
            y += 8;
            GUI.Label(new Rect(x, y, iw, 20), "Legenda", UIStyle.labelBold); y += 24;
            DrawQuestMapBadge(new Rect(x + 4, y + 2, 14, 16));
            GUI.Label(new Rect(x + 28, y, iw - 28, 20), "cel aktywnego zadania", UIStyle.labelSmall); y += 26;
            // wszystkie rodzaje miejsc w dwóch kolumnach (te same ikony co na mapie)
            var legendKinds = new[] { ("capital", "stolica"), ("city", "miasto"), ("town", "miasteczko"), ("fort", "twierdza"), ("village", "wieś"), ("port", "port"),
                ("ruin", "ruiny"), ("camp", "obóz"), ("pass", "przełęcz"), ("special", "miejsce mocy"), ("dungeon", "podziemia"), ("wild", "dzicz") };
            float colW = (iw - 4) / 2;
            for (int li = 0; li < legendKinds.Length; li++)
            {
                float lx = x + (li % 2) * colW, ly = y + (li / 2) * 28;
                UIStyle.Icon(new Rect(lx, ly - 2, 24, 24), SpriteLib.Get("world", "node_" + legendKinds[li].Item1));
                GUI.Label(new Rect(lx + 28, ly, colW - 28, 20), legendKinds[li].Item2, UIStyle.labelSmall);
            }
            y += (legendKinds.Length / 2) * 28 + 4;
            UIStyle.Icon(new Rect(x, y - 2, 24, 24), PlayerSprite());
            GUI.Label(new Rect(x + 28, y, colW - 28, 20), "ty", UIStyle.labelSmall);
            GUI.color = new Color(1f, 0.82f, 0.35f, 1f); GUI.DrawTexture(new Rect(x + colW - 2, y - 4, 28, 28), SpriteLib.SelectRing); GUI.color = Color.white;
            GUI.Label(new Rect(x + colW + 28, y, colW - 28, 20), "cel podróży", UIStyle.labelSmall);
            y += 30;
            LegendRow(x, ref y, null, MapStyle.PlanColor("foot"), "trasa pieszo i konno");
            LegendRow(x, ref y, null, MapStyle.PlanColor("wagon"), "przejazd wozem");
            LegendRow(x, ref y, null, MapStyle.PlanColor("boat"), "przeprawa wodą");
            worldSideH = y + 6;
            GUI.EndScrollView();
        }
    }
}
