// Arthalion RPG - składanie sprite'ów postaci z warstw (ciało w wariancie ubioru, fryzura, zarost, znak na twarzy) wg Looks.
// Warstwy: actors/body_<ciało> (spód | wierzch obok siebie), hair_<rasa>_<fryzura>, beard_<rasa>_<zarost>, mark_<rasa>_<znak>.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class LookSprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, byte[]> layers = new Dictionary<string, byte[]>();

        /// <summary>Piksele tekstury jako RGBA wierszami od góry (Unity trzyma je od dołu); null, gdy brak pliku lub nieczytelna.</summary>
        static byte[] TopDown(string name, out int w, out int h)
        {
            w = h = 0;
            var t = SpriteLib.Tex("actors", name);
            if (t == null) return null;
            w = t.width; h = t.height;
            if (layers.TryGetValue(name, out var cached)) return cached;
            byte[] res;
            try
            {
                var px = t.GetPixels32();
                res = new byte[w * h * 4];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = px[(h - 1 - y) * w + x];
                        int i = (y * w + x) * 4;
                        res[i] = c.r; res[i + 1] = c.g; res[i + 2] = c.b; res[i + 3] = c.a;
                    }
            }
            catch (System.Exception) { res = null; }
            layers[name] = res;
            return res;
        }

        /// <summary>Złożony sprite postaci; null, gdy brak warstw (wtedy zostaje dawny gotowy obrazek).</summary>
        public static Sprite Get(Look lk, GameDB db)
        {
            if (lk == null || string.IsNullOrEmpty(lk.body)) return null;
            if (cache.TryGetValue(lk.Key, out var s)) return s;
            db.races.TryGetValue(lk.race, out var rd);
            var res = Looks.Build(lk, rd, n => { var p = TopDown(n, out int lw, out int lh); return p == null ? null : new Looks.Layer { px = p, w = lw, h = lh }; });
            if (res == null) { cache[lk.Key] = null; return null; }
            int w = res.w, h = res.h;
            var px = res.px;
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    cols[(h - 1 - y) * w + x] = new Color32(px[i], px[i + 1], px[i + 2], px[i + 3]);
                }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(cols);
            t.Apply();
            float pivotY = h <= SpriteLib.PPU ? 0.5f : (SpriteLib.PPU * 0.5f) / h;
            s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, pivotY), SpriteLib.PPU);
            s.name = lk.body;
            cache[lk.Key] = s;
            return s;
        }

        /// <summary>Wygląd mieszkańca (złożony); gdyby zabrakło warstw – szary zastępnik z SpriteLib.</summary>
        public static Sprite ForNpc(NpcActor n, GameDB db)
        {
            if (n.paladin) return SpriteLib.Get("actors", "paladin");   // paladyn przy tronie (część 70)
            db.races.TryGetValue(n.race ?? "human", out var rd);
            var lk = Looks.ForNpc(n.npcId, n.name, n.race, n.role, n.gender, rd);
            return Get(lk, db) ?? Get(Looks.ForNpc(n.npcId, n.name, "human", "villager", n.gender, db.races.TryGetValue("human", out var hr) ? hr : null), db) ?? SpriteLib.Get("actors", "npc_" + lk.race + "_villager");
        }

        public static string NpcKey(NpcActor n, GameDB db)
        {
            db.races.TryGetValue(n.race ?? "human", out var rd);
            return "look:" + Looks.ForNpc(n.npcId, n.name, n.race, n.role, n.gender, rd).Key;
        }
    }
}
