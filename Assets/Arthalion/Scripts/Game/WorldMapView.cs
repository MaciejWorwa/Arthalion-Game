// Arthalion RPG - widok mapy świata: mapa z wiki jako tło, węzły lokacji, trasy (trakty, ścieżki, rzeki, morze), znacznik gracza.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public class WorldMapView
    {
        readonly GameRoot root;
        Game game => root.game;
        public GameObject go;
        SpriteRenderer mapSr;
        readonly Dictionary<string, SpriteRenderer> nodes = new Dictionary<string, SpriteRenderer>();
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        SpriteRenderer marker, destMarker;
        LineRenderer planLine;                                      // czarny obrys całej trasy
        readonly List<LineRenderer> planLegLines = new List<LineRenderer>();   // kolorowe odcinki wg sposobu podróży
        TravelPlan shownPlan;
        public float mapW, mapH;
        bool built;

        public WorldMapView(GameRoot root)
        {
            this.root = root;
            go = new GameObject("WorldMapView");
            go.transform.position = new Vector3(10000, 10000, 0);   // z dala od mapy lokalnej
        }

        public Vector3 W(float x, float y) => go.transform.position + new Vector3(x, -y, 0);

        void Build()
        {
            built = true;
            var cfg = game.db.config;
            mapW = cfg.worldMapWidth; mapH = cfg.worldMapHeight;
            var tex = Resources.Load<Texture2D>("Arthalion/Sprites/world/" + cfg.worldMapTexture);
            var mg = new GameObject("Map");
            mg.transform.SetParent(go.transform, false);
            mapSr = mg.AddComponent<SpriteRenderer>();
            if (SpriteLib.SpriteMaterial != null) mapSr.sharedMaterial = SpriteLib.SpriteMaterial;
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                float ppu = tex.width / mapW;
                mapSr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 1), ppu);
            }
            else
            {
                mapSr.sprite = SpriteLib.Square;
                mapSr.color = new Color(0.2f, 0.35f, 0.45f);
                mg.transform.localScale = new Vector3(mapW, mapH, 1);
                mg.transform.localPosition = new Vector3(mapW / 2, -mapH / 2, 0);
            }
            mapSr.sortingOrder = -100;
            // trasy
            foreach (var r in game.db.routes)
            {
                if (r.retired) continue;
                var a = game.db.Location(r.a); var b = game.db.Location(r.b);
                if (a == null || b == null) continue;
                var lg = new GameObject("route");
                lg.transform.SetParent(go.transform, false);
                var lr = lg.AddComponent<LineRenderer>();
                if (SpriteLib.SpriteMaterial != null) lr.sharedMaterial = SpriteLib.SpriteMaterial;
                lr.useWorldSpace = true;
                var path = game.RouteMapPath(r);
                var pts = new Vector3[path.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = W(path[i].x, path[i].y);
                lr.positionCount = pts.Length;
                lr.SetPositions(pts);
                Color c = MapStyle.RouteColor(r.type);
                lr.startColor = lr.endColor = c;
                // szerokość w pikselach ekranu; mnożnik (jednostki na piksel) ustawia Refresh
                lr.startWidth = lr.endWidth = r.type == "road" ? 3f : r.type == "sea" ? 2f : 2.5f;
                lr.sortingOrder = r.type == "river" ? -49 : -50;
                lr.numCapVertices = 2;
                lines.Add(lr);
                lg.name = r.a + "|" + r.b;
            }
            // węzły
            foreach (var l in game.db.locations.Values)
            {
                if (l.worldParent != null) continue;
                var ng = new GameObject("node_" + l.id);
                ng.transform.SetParent(go.transform, false);
                ng.transform.position = W(l.x, l.y);
                var sr = ng.AddComponent<SpriteRenderer>();
                if (SpriteLib.SpriteMaterial != null) sr.sharedMaterial = SpriteLib.SpriteMaterial;
                sr.sprite = SpriteLib.Get("world", "node_" + NodeKind(l));
                sr.sortingOrder = 10;
                nodes[l.id] = sr;
            }
            var mk = new GameObject("marker"); mk.transform.SetParent(go.transform, false);
            marker = mk.AddComponent<SpriteRenderer>(); marker.sprite = SpriteLib.Get("world", "marker_player"); marker.sortingOrder = 20;
            if (SpriteLib.SpriteMaterial != null) marker.sharedMaterial = SpriteLib.SpriteMaterial;
            var dm = new GameObject("dest"); dm.transform.SetParent(go.transform, false);
            destMarker = dm.AddComponent<SpriteRenderer>(); destMarker.sprite = SpriteLib.Get("world", "marker_dest"); destMarker.sortingOrder = 19;
            if (SpriteLib.SpriteMaterial != null) destMarker.sharedMaterial = SpriteLib.SpriteMaterial;
            var pl = new GameObject("plan"); pl.transform.SetParent(go.transform, false);
            planLine = pl.AddComponent<LineRenderer>();
            if (SpriteLib.SpriteMaterial != null) planLine.sharedMaterial = SpriteLib.SpriteMaterial;
            planLine.startColor = planLine.endColor = MapStyle.PlanOutline;
            planLine.startWidth = planLine.endWidth = 5f;
            planLine.sortingOrder = -41;
            planLine.positionCount = 0;
        }

        public static string NodeKind(LocationDef l)
        {
            switch (l.type)
            {
                case "capital": return "capital";
                case "city": return "city";
                case "town": case "fort": return l.type == "fort" ? "fort" : "town";
                case "village": return "village";
                case "port": return "port";
                case "ruin": return "ruin";
                case "camp": return "camp";
                case "pass": return "pass";
                case "special": return "special";
                default: return l.dungeon != null ? "dungeon" : "wild";
            }
        }

        public void Refresh()
        {
            if (!built) Build();
            foreach (var kv in nodes)
            {
                var ls = game.Loc(kv.Key);
                var l = game.db.locations[kv.Key];
                bool show = ls.discovered || !l.hidden;
                kv.Value.enabled = show;
                float s = l.type == "capital" ? 1.25f : l.type == "city" ? 1.12f : 1f;   // jak na mapie pod M
                s *= root.mapIconScale;   // ikona ok. 22 px interfejsu (z guiScale), rośnie lekko przy przybliżeniu
                kv.Value.transform.localScale = new Vector3(s, s, 1);
                kv.Value.color = ls.visited ? Color.white : ls.discovered ? new Color(0.95f, 0.9f, 0.8f) : new Color(0.8f, 0.8f, 0.8f, 0.75f);
            }
            foreach (var lr in lines)
            {
                var parts = lr.gameObject.name.Split('|');
                bool show = game.Loc(parts[0]).discovered || !game.db.locations[parts[0]].hidden;
                show &= game.Loc(parts[1]).discovered || !game.db.locations[parts[1]].hidden;
                lr.enabled = show;
                lr.widthMultiplier = root.mapUnitsPerPixel;
            }
            game.TravelPosition(out float px, out float py);
            // portret postaci (jak na mapie pod M); stopy stoją w punkcie na trasie
            var portrait = root.PlayerSprite();
            if (portrait != null && marker.sprite != portrait) marker.sprite = portrait;
            float markerScale = root.mapIconScale * 24f / 22f;
            var pb = marker.sprite != null ? marker.sprite.bounds : new Bounds();
            marker.transform.position = W(px, py) + new Vector3(0, (pb.extents.y - pb.center.y) * markerScale, -1);
            marker.transform.localScale = Vector3.one * markerScale;
            planLine.widthMultiplier = root.mapUnitsPerPixel;
            // kolorowe odcinki planu; przebyte (podczas podróży) są przygaszone
            int done = shownPlan != null && game.Traveling ? shownPlan.legs.Count - game.state.travelPath.Count : 0;
            for (int i = 0; i < planLegLines.Count; i++)
            {
                var col = MapStyle.PlanColor(shownPlan.legs[i].mode);
                if (i < done) col = MapStyle.Done(col);
                planLegLines[i].startColor = planLegLines[i].endColor = col;
                planLegLines[i].widthMultiplier = root.mapUnitsPerPixel;
            }
            destMarker.transform.localScale = Vector3.one * root.mapIconScale * 1.3f;
        }

        public void ShowPlan(TravelPlan plan)
        {
            if (!built) return;
            foreach (var ll in planLegLines) if (ll != null) Object.Destroy(ll.gameObject);
            planLegLines.Clear();
            shownPlan = null;
            if (plan == null || plan.legs.Count == 0) { planLine.positionCount = 0; destMarker.enabled = false; return; }
            shownPlan = plan;
            var pts = new List<Vector3>();
            var start = game.db.Location(plan.legs[0].from);
            pts.Add(W(start.x, start.y));
            foreach (var leg in plan.legs)
            {
                var path = game.RouteMapPath(leg.route);
                bool forward = leg.route.a == leg.from;
                var legPts = new List<Vector3>();
                for (int i = 0; i < path.Count; i++)
                {
                    var p = path[forward ? i : path.Count - 1 - i];
                    var w = W(p.x, p.y);
                    legPts.Add(w);
                    if (i > 0) pts.Add(w);
                }
                var lg = new GameObject("planLeg");
                lg.transform.SetParent(go.transform, false);
                var lr = lg.AddComponent<LineRenderer>();
                if (SpriteLib.SpriteMaterial != null) lr.sharedMaterial = SpriteLib.SpriteMaterial;
                lr.useWorldSpace = true;
                lr.positionCount = legPts.Count;
                lr.SetPositions(legPts.ToArray());
                lr.startColor = lr.endColor = MapStyle.PlanColor(leg.mode);
                lr.startWidth = lr.endWidth = 2.5f;
                lr.sortingOrder = -40;
                lr.numCapVertices = 2;
                planLegLines.Add(lr);
            }
            planLine.positionCount = pts.Count;
            planLine.SetPositions(pts.ToArray());
            var d = game.db.Location(plan.legs[plan.legs.Count - 1].to);
            destMarker.enabled = true;
            destMarker.transform.position = W(d.x, d.y);
            destMarker.transform.localScale = Vector3.one * root.mapIconScale * 1.3f;
        }

        /// <summary>Najbliższy widoczny węzeł pod kursorem (w pikselach mapy).</summary>
        public string NodeAt(Vector3 world, float radius)
        {
            string best = null; float bd = radius * radius;
            foreach (var l in game.db.locations.Values)
            {
                if (l.worldParent != null) continue;
                if (l.hidden && !game.Loc(l.id).discovered) continue;
                var p = W(l.x, l.y);
                float d = (p - world).sqrMagnitude;
                if (d < bd) { bd = d; best = l.id; }
            }
            return best;
        }

        public Vector3 NodePos(string id) { var l = game.db.Location(id); return l == null ? go.transform.position : W(l.x, l.y); }
    }
}
