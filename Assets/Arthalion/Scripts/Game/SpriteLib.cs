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
        static readonly Dictionary<Sprite, Sprite[]> flightCache = new Dictionary<Sprite, Sprite[]>();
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

        internal static Sprite[] FlightFrames(string name, Sprite still)
        {
            if (flightCache.TryGetValue(still, out var frames)) return frames;
            const int count = 8; // Poziomy arkusz z Tools/artgen/animframes.py.
            var texture = Tex("actors", name + "_flight");
            int width = (int)still.rect.width, height = (int)still.rect.height;
            if (texture == null || texture.width != width * count || texture.height != height) return null;
            var pivot = new Vector2(still.pivot.x / width, still.pivot.y / height);
            frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(texture, new Rect(i * width, 0, width, height), pivot, still.pixelsPerUnit);
                frames[i].name = name + "_flight" + (i + 1);
            }
            flightCache.Add(still, frames);
            return frames;
        }

        /// <summary>Sprite o większej gęstości pikseli (density = ile pikseli tekstury przypada na piksel gry, np. smoki: 2).
        /// Wielkość na ekranie jak grafiki 32 px/pole, a szczegóły dwa razy drobniejsze. Punkt obrotu w środku dolnego kafla.</summary>
        public static Sprite GetDense(string category, string name, int density)
        {
            if (density <= 1) return Get(category, name);
            string key = category + "/" + (name ?? "") + "@" + density;
            if (cache.TryGetValue(key, out var s)) return s;
            var t = Tex(category, name);
            if (t == null) return Get(category, name);
            int ppu = PPU * density;
            float pivotY = t.height <= ppu ? 0.5f : (ppu * 0.5f) / t.height;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), ppu);
            s.name = name;
            cache[key] = s;
            return s;
        }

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

        // ------------------------------------------------------------------ grafiki tworzone w locie (efekty)
        static Sprite pixel, glow, shadow, vignette, softDot;

        /// <summary>Jeden piksel grafiki (1/32 kafla) – cząsteczki.</summary>
        public static Sprite Pixel
        {
            get
            {
                if (pixel == null) { pixel = Sprite.Create(White, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PPU); pixel.name = "pixel"; }
                return pixel;
            }
        }

        static Texture2D MakeTex(int w, int h, FilterMode fm, System.Func<float, float, Color32> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = fm;
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f);
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>Miękka okrągła poświata (rozbłyski zaklęć), 1 jednostka średnicy.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null)
                {
                    var t = MakeTex(32, 32, FilterMode.Bilinear, (u, v) =>
                    {
                        float d = Mathf.Sqrt(u * u + v * v);
                        float a = Mathf.Clamp01(1f - d);
                        return new Color32(255, 255, 255, (byte)(a * a * 255));
                    });
                    glow = Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
                }
                return glow;
            }
        }

        static Texture2D selRing;
        /// <summary>Pierścień zaznaczenia z miękką poświatą (mapa świata): jasna obręcz + wewnętrzna i zewnętrzna mgiełka, biały – barwi się przez GUI.color.</summary>
        public static Texture2D SelectRing
        {
            get
            {
                if (selRing == null)
                {
                    selRing = MakeTex(128, 128, FilterMode.Bilinear, (u, v) =>
                    {
                        float d = Mathf.Sqrt(u * u + v * v);          // 0 środek, 1 brzeg tekstury
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.62f) / 0.07f);     // wąska obręcz
                        float outer = d > 0.62f ? Mathf.Clamp01(1f - (d - 0.62f) / 0.38f) : 0f; outer = outer * outer * 0.35f;   // poświata na zewnątrz
                        float inner = d <= 0.62f ? Mathf.Clamp01(d / 0.62f) : 0f; inner = inner * inner * inner * 0.22f;       // lekkie wypełnienie przy brzegu
                        float a = Mathf.Clamp01(Mathf.Max(ring, outer + inner));
                        return new Color32(255, 255, 255, (byte)(a * 255));
                    });
                }
                return selRing;
            }
        }

        /// <summary>Kropka 3x3 piksele z miękkim brzegiem (świetliki, iskry).</summary>
        public static Sprite SoftDot
        {
            get
            {
                if (softDot == null)
                {
                    var t = MakeTex(3, 3, FilterMode.Point, (u, v) => (Mathf.Abs(u) < 0.4f && Mathf.Abs(v) < 0.4f) ? new Color32(255, 255, 255, 255) : (Mathf.Abs(u) < 0.4f || Mathf.Abs(v) < 0.4f ? new Color32(255, 255, 255, 120) : new Color32(255, 255, 255, 0)));
                    softDot = Sprite.Create(t, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), PPU);
                }
                return softDot;
            }
        }

        /// <summary>Cień pod istotą: pikselowa elipsa 24x8 z jaśniejszym brzegiem.</summary>
        public static Sprite Shadow
        {
            get
            {
                if (shadow == null)
                {
                    var t = MakeTex(24, 8, FilterMode.Point, (u, v) =>
                    {
                        float d = u * u + v * v;
                        if (d > 1f) return new Color32(0, 0, 0, 0);
                        return new Color32(0, 0, 0, (byte)(d > 0.55f ? 50 : 88));
                    });
                    shadow = Sprite.Create(t, new Rect(0, 0, 24, 8), new Vector2(0.5f, 0.5f), PPU);
                }
                return shadow;
            }
        }

        /// <summary>Winieta na całym ekranie (przyciemnione rogi), 1 jednostka.</summary>
        public static Sprite Vignette
        {
            get
            {
                if (vignette == null)
                {
                    var t = MakeTex(64, 64, FilterMode.Bilinear, (u, v) =>
                    {
                        float d = Mathf.Sqrt(u * u * 0.85f + v * v);
                        float a = Mathf.Clamp01((d - 0.62f) / 0.75f);
                        return new Color32(255, 255, 255, (byte)(Mathf.Pow(a, 1.6f) * 255));
                    });
                    vignette = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64);
                }
                return vignette;
            }
        }

        /// <summary>Przezroczysty sprite z tekstury (np. nakładki przejść podłoża).</summary>
        public static Sprite FromPixels(Color32[] px, int w, int h, Vector2 pivot)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), pivot, PPU);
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
