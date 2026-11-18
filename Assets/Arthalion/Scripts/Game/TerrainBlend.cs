// Arthalion RPG - miękkie przejścia między rodzajami podłoża (trawa nachodzi na ziemię, piasek na wodę…).
// Teren o wyższym priorytecie „wylewa się” nieregularnym brzegiem na sąsiednie pola. Nakładki są liczone
// w locie z grafik kafli (działa też z podmienionymi, ręcznie rysowanymi PNG) i trzymane w pamięci podręcznej.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class TerrainBlend
    {
        // profil brzegu (okresowy co 32 px – sąsiednie pola łączą się bez szwów)
        static readonly int[] EDGE = { 7, 7, 8, 8, 9, 9, 9, 8, 8, 7, 7, 6, 6, 6, 7, 8, 9, 10, 10, 10, 9, 8, 7, 7, 6, 6, 5, 5, 6, 6, 7, 7 };

        /// <summary>Priorytet nakładania: wyższy przykrywa niższy. Brak wpisu = bez przejść (podłogi, mosty).</summary>
        public static readonly Dictionary<string, int> Priority = new Dictionary<string, int>
        {
            { "water_deep", 1 }, { "black_water", 1 }, { "lava", 2 }, { "water_shallow", 4 }, { "swamp_water", 4 },
            { "cliff_face", 5 }, { "mud", 6 }, { "peat", 7 }, { "overhang_shade", 7 }, { "ash_dark", 8 }, { "ash", 9 }, { "cobble", 10 }, { "farmland", 11 },
            { "sand", 12 }, { "red_sand", 12 }, { "desert_sand", 12 }, { "cracked_earth", 13 }, { "bone_field", 13 },
            { "dirt_road", 14 }, { "dirt", 15 }, { "rock_floor", 17 }, { "cave_floor", 17 }, { "basalt_floor", 17 },
            { "crypt_floor", 17 }, { "mesa_top", 18 }, { "ice_floor", 18 }, { "ice", 19 }, { "tundra", 21 }, { "dry_grass", 22 },
            { "leaf_litter", 23 }, { "gold_leaves", 23 }, { "moss", 24 }, { "grass", 26 }, { "grass_lush", 27 }, { "snow", 30 },
            { "spire_face", 31 }, { "spire_crown", 32 },
        };

        public static int Prio(TileDef t) => t != null && Priority.TryGetValue(t.id, out var p) ? p : -1;

        // bity sąsiedztwa: N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64 NW=128
        public static readonly int[] DX = { 0, 1, 1, 1, 0, -1, -1, -1 };
        public static readonly int[] DY = { -1, -1, 0, 1, 1, 1, 0, -1 };

        static readonly Dictionary<int, byte[]> maskCache = new Dictionary<int, byte[]>();
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        /// <summary>Maska 32x32 (wiersz 0 = góra): 0 – brak, 2 – pełne pokrycie, 1 – postrzępiony brzeg.</summary>
        static byte[] Mask(int bits)
        {
            if (maskCache.TryGetValue(bits, out var a)) return a;
            a = new byte[32 * 32];
            void Put(int x, int y, bool inside, bool fringe)
            {
                int i = y * 32 + x;
                if (inside) a[i] = 2;
                else if (fringe && a[i] == 0 && (x * 7 + y * 3) % 4 == 0) a[i] = 1;
            }
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    if ((bits & 1) != 0) { int d = EDGE[x]; Put(x, y, y < d, y == d); }
                    if ((bits & 16) != 0) { int d = EDGE[(x + 11) % 32]; Put(x, y, 31 - y < d, 31 - y == d); }
                    if ((bits & 64) != 0) { int d = EDGE[(y + 5) % 32]; Put(x, y, x < d, x == d); }
                    if ((bits & 4) != 0) { int d = EDGE[(y + 19) % 32]; Put(x, y, 31 - x < d, 31 - x == d); }
                    Corner(bits, 128, 1 | 64, 0, 0, EDGE[4], EDGE[31], x, y, Put);
                    Corner(bits, 2, 1 | 4, 32, 0, EDGE[18], EDGE[0], x, y, Put);
                    Corner(bits, 32, 16 | 64, 0, 32, EDGE[5], EDGE[10], x, y, Put);
                    Corner(bits, 8, 16 | 4, 32, 32, EDGE[19], EDGE[11], x, y, Put);
                }
            maskCache[bits] = a;
            return a;
        }

        static void Corner(int bits, int bit, int need, float cx, float cy, float rx, float ry, int x, int y, System.Action<int, int, bool, bool> put)
        {
            if ((bits & bit) == 0 || (bits & need) != 0) return;
            float u = (x + 0.5f - cx) / rx, v = (y + 0.5f - cy) / ry;
            float d = u * u + v * v;
            put(x, y, d < 1f, d < 1.3f);
        }

        /// <summary>Nakładka terenu <paramref name="top"/> na pole z innym podłożem.</summary>
        public static Sprite Overlay(string topSprite, int bits, bool baseIsWater, bool topIsWater)
        {
            string key = topSprite + "|" + bits + (baseIsWater ? "w" : "") + (topIsWater ? "t" : "");
            if (spriteCache.TryGetValue(key, out var s)) return s;
            var tex = SpriteLib.Tex("tiles", topSprite);
            Color32[] src = null;
            if (tex != null && tex.width == 32 && tex.height == 32)
            {
                try { src = tex.GetPixels32(); } catch (System.Exception) { src = null; }
            }
            if (src == null) { spriteCache[key] = null; return null; }
            var m = Mask(bits);
            var px = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    int i = y * 32 + x;
                    int ti = (31 - y) * 32 + x;   // tekstury Unity: wiersz 0 = dół
                    if (m[i] == 0)
                    {
                        if (baseIsWater && !topIsWater && Near(m, x, y)) px[ti] = new Color32(235, 245, 250, 150);   // piana przy brzegu
                        continue;
                    }
                    var c = src[ti];
                    bool edge = m[i] == 1 || Edge(m, x, y);
                    if (edge && !topIsWater) c = new Color32((byte)(c.r * 0.8f), (byte)(c.g * 0.8f), (byte)(c.b * 0.8f), 255);
                    c.a = (byte)(topIsWater && m[i] != 2 ? 160 : 255);
                    px[ti] = c;
                }
            s = SpriteLib.FromPixels(px, 32, 32, new Vector2(0.5f, 0.5f));
            spriteCache[key] = s;
            return s;
        }

        static bool Edge(byte[] m, int x, int y)
        {
            if (x > 0 && m[y * 32 + x - 1] == 0) return true;
            if (x < 31 && m[y * 32 + x + 1] == 0) return true;
            if (y > 0 && m[(y - 1) * 32 + x] == 0) return true;
            if (y < 31 && m[(y + 1) * 32 + x] == 0) return true;
            return false;
        }

        static bool Near(byte[] m, int x, int y)
        {
            if (x > 0 && m[y * 32 + x - 1] != 0) return true;
            if (x < 31 && m[y * 32 + x + 1] != 0) return true;
            if (y > 0 && m[(y - 1) * 32 + x] != 0) return true;
            if (y < 31 && m[(y + 1) * 32 + x] != 0) return true;
            return false;
        }

        /// <summary>Lista nakładek dla pola: (teren, bity), rosnąco wg priorytetu. Zwraca liczbę wpisów.</summary>
        public static int CellOverlays(MapGrid m, int x, int y, TileDef[] outT, int[] outBits)
        {
            int pm = Prio(m.G(x, y));
            if (pm < 0) return 0;
            int n = 0;
            for (int k = 0; k < 8; k++)
            {
                int nx = x + DX[k], ny = y + DY[k];
                if (!m.In(nx, ny)) continue;
                var t = m.G(nx, ny);
                int pt = Prio(t);
                if (pt <= pm) continue;
                int j = 0;
                while (j < n && outT[j] != t) j++;
                if (j == n)
                {
                    if (n >= outT.Length) continue;
                    outT[n] = t; outBits[n] = 0; n++;
                }
                outBits[j] |= 1 << k;
            }
            // sortowanie rosnąco wg priorytetu (najwyżej 8 wpisów)
            for (int a = 1; a < n; a++)
                for (int b = a; b > 0 && Prio(outT[b]) < Prio(outT[b - 1]); b--)
                {
                    var tt = outT[b]; outT[b] = outT[b - 1]; outT[b - 1] = tt;
                    int tb = outBits[b]; outBits[b] = outBits[b - 1]; outBits[b - 1] = tb;
                }
            return n;
        }
    }
}
