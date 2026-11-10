// Arthalion RPG - biblioteka grafik. Wczytuje PNG z Resources/Arthalion/Sprites/<kategoria>/<nazwa>.
// Brakująca grafika = kolorowy zastępnik (gra działa nawet bez części obrazków). Podmień PNG, by zmienić wygląd.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class SpriteLib
    {
        public const int PPU = 32;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly HashSet<string> missing = new HashSet<string>();

        public static Texture2D Tex(string category, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string key = category + "/" + name;
            if (texCache.TryGetValue(key, out var t)) return t;
            if (missing.Contains(key)) return null;
            t = Resources.Load<Texture2D>("Arthalion/Sprites/" + key);
            if (t == null) { missing.Add(key); return null; }
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            texCache[key] = t;
            return t;
        }

        public static bool Has(string category, string name) => Tex(category, name) != null;

        /// <summary>Sprite z punktem obrotu w środku dolnego kafla (wysokie drzewa, duże potwory).</summary>
        public static Sprite Get(string category, string name, bool fallback = true)
        {
            string key = category + "/" + (name ?? "");
            if (cache.TryGetValue(key, out var s)) return s;
            var t = Tex(category, name);
            if (t == null)
            {
                if (!fallback) return null;
                s = Placeholder(name ?? "?", category);
            }
            else
            {
                float pivotY = t.height <= PPU ? 0.5f : (PPU * 0.5f) / t.height;
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), PPU);
                s.name = name;
            }
            cache[key] = s;
            return s;
        }

        static Sprite Placeholder(string name, string category)
        {
            int h = name.GetHashCode();
            var col = new Color(((h >> 0) & 255) / 255f * 0.6f + 0.2f, ((h >> 8) & 255) / 255f * 0.6f + 0.2f, ((h >> 16) & 255) / 255f * 0.6f + 0.2f, 1);
            var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            var px = new Color32[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool border = x == 0 || y == 0 || x == 15 || y == 15;
                    bool inner = category == "tiles" || (x > 2 && x < 13 && y > 1 && y < 14);
                    px[y * 16 + x] = border ? new Color32(20, 20, 20, 255) : inner ? (Color32)col : new Color32(0, 0, 0, 0);
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
        }

        /// <summary>Przemalowanie kolorów (np. skóra i włosy postaci). Wymaga odczytywalnej tekstury – w razie błędu zwraca oryginał.</summary>
        public static Sprite Recolor(string category, string name, Dictionary<Color32, Color32> map, string cacheKey)
        {
            string key = category + "/" + name + "#" + cacheKey;
            if (cache.TryGetValue(key, out var s)) return s;
            var src = Tex(category, name);
            if (src == null) return Get(category, name);
            try
            {
                var px = src.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    if (c.a == 0) continue;
                    var k = new Color32(c.r, c.g, c.b, 255);
                    if (map.TryGetValue(k, out var r)) px[i] = new Color32(r.r, r.g, r.b, c.a);
                }
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Point;
                t.wrapMode = TextureWrapMode.Clamp;
                t.SetPixels32(px);
                t.Apply();
                float pivotY = t.height <= PPU ? 0.5f : (PPU * 0.5f) / t.height;
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), PPU);
            }
            catch (System.Exception)
            {
                s = Get(category, name);
            }
            cache[key] = s;
            return s;
        }

        public static Color32 Hex(string hex, byte alpha = 255)
        {
            if (string.IsNullOrEmpty(hex)) return new Color32(255, 255, 255, alpha);
            if (hex[0] == '#') hex = hex.Substring(1);
            if (hex.Length < 6) return new Color32(255, 255, 255, alpha);
            byte r = System.Convert.ToByte(hex.Substring(0, 2), 16);
            byte g = System.Convert.ToByte(hex.Substring(2, 2), 16);
            byte b = System.Convert.ToByte(hex.Substring(4, 2), 16);
            return new Color32(r, g, b, alpha);
        }

        public static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(c.r * k), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * k), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * k), 0, 255), c.a);

        static Texture2D white;
        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        static Sprite square;
        public static Sprite Square
        {
            get
            {
                if (square == null) square = Sprite.Create(White, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
                return square;
            }
        }

        static Material spriteMat;
        /// <summary>Niezależny od potoku renderowania materiał dla sprite'ów (działa w Built-in i URP).</summary>
        public static Material SpriteMaterial
        {
            get
            {
                if (spriteMat == null)
                {
                    var sh = Shader.Find("Sprites/Default");
                    if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Unlit/Transparent");
                    spriteMat = sh != null ? new Material(sh) : null;
                }
                return spriteMat;
            }
        }
    }
}
