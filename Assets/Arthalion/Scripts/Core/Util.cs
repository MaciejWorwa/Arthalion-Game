// Arthalion RPG - narzędzia: deterministyczny generator losowy, wektor siatki, pomocnicze funkcje.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arthalion
{
    /// <summary>Deterministyczny generator (xorshift64*). Ten sam seed = ta sama mapa.</summary>
    public class Rng
    {
        ulong s;
        public Rng(long seed) { s = (ulong)seed ^ 0x9E3779B97F4A7C15UL; if (s == 0) s = 0xDEADBEEF; for (int i = 0; i < 4; i++) NextULong(); }
        public static long Hash(string str)
        {
            unchecked
            {
                long h = 1469598103934665603L;
                foreach (char c in str ?? "") { h ^= c; h *= 1099511628211L; }
                return h;
            }
        }
        public ulong NextULong()
        {
            s ^= s >> 12; s ^= s << 25; s ^= s >> 27;
            return s * 2685821657736338717UL;
        }
        public double NextDouble() { return (NextULong() >> 11) * (1.0 / 9007199254740992.0); }
        public float Float() { return (float)NextDouble(); }
        /// <summary>Liczba z przedziału [0, max).</summary>
        public int Next(int max) { if (max <= 0) return 0; return (int)(NextULong() % (ulong)max); }
        /// <summary>Liczba z przedziału [min, max] (włącznie).</summary>
        public int Range(int min, int max) { if (max < min) return min; return min + Next(max - min + 1); }
        public float Range(float min, float max) { return min + (max - min) * Float(); }
        public bool Chance(double p) { return NextDouble() < p; }
        public T Pick<T>(IList<T> list) { return list == null || list.Count == 0 ? default(T) : list[Next(list.Count)]; }
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Next(i + 1); var t = list[i]; list[i] = list[j]; list[j] = t; }
        }
        /// <summary>Losuje klucz wg wag.</summary>
        public string Weighted(Dictionary<string, float> weights)
        {
            float sum = 0; foreach (var kv in weights) sum += Math.Max(0, kv.Value);
            if (sum <= 0) return null;
            float r = Float() * sum;
            foreach (var kv in weights) { r -= Math.Max(0, kv.Value); if (r <= 0) return kv.Key; }
            foreach (var kv in weights) return kv.Key;
            return null;
        }
    }

    [Serializable]
    public struct P2 : IEquatable<P2>
    {
        public int x, y;
        public P2(int x, int y) { this.x = x; this.y = y; }
        public static P2 operator +(P2 a, P2 b) => new P2(a.x + b.x, a.y + b.y);
        public static P2 operator -(P2 a, P2 b) => new P2(a.x - b.x, a.y - b.y);
        public static bool operator ==(P2 a, P2 b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(P2 a, P2 b) => !(a == b);
        public bool Equals(P2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is P2 p && Equals(p);
        public override int GetHashCode() => x * 73856093 ^ y * 19349663;
        public override string ToString() => "(" + x + "," + y + ")";
        /// <summary>Odległość szachowa (ruch w 8 kierunkach).</summary>
        public static int Cheb(P2 a, P2 b) => Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
        public static float Dist(P2 a, P2 b) { float dx = a.x - b.x, dy = a.y - b.y; return (float)Math.Sqrt(dx * dx + dy * dy); }
        public static readonly P2[] Dirs8 = {
            new P2(0,1), new P2(1,0), new P2(0,-1), new P2(-1,0),
            new P2(1,1), new P2(1,-1), new P2(-1,1), new P2(-1,-1) };
        public static readonly P2[] Dirs4 = { new P2(0, 1), new P2(1, 0), new P2(0, -1), new P2(-1, 0) };
    }

    public static class U
    {
        public static int Clamp(int v, int a, int b) => v < a ? a : (v > b ? b : v);
        public static float Clamp(float v, float a, float b) => v < a ? a : (v > b ? b : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static string F(float v, int dec = 0) => v.ToString("F" + dec, CultureInfo.InvariantCulture);

        public static int GetOr(Dictionary<string, int> d, string k, int def = 0)
        { if (d != null && k != null && d.TryGetValue(k, out var v)) return v; return def; }
        public static float GetOr(Dictionary<string, float> d, string k, float def = 0)
        { if (d != null && k != null && d.TryGetValue(k, out var v)) return v; return def; }
        public static void Add(Dictionary<string, int> d, string k, int v) { d[k] = GetOr(d, k) + v; }
        public static void Add(Dictionary<string, float> d, string k, float v) { d[k] = GetOr(d, k) + v; }

        /// <summary>Linia Bresenhama (bez punktu startowego).</summary>
        public static List<P2> Line(P2 a, P2 b)
        {
            var res = new List<P2>();
            int x0 = a.x, y0 = a.y, x1 = b.x, y1 = b.y;
            int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
                res.Add(new P2(x0, y0));
                if (res.Count > 500) break;
            }
            return res;
        }

        /// <summary>Wartość szumu wartości 2D (0..1) – do generowania terenu.</summary>
        public static float Noise(long seed, float x, float y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            float a = H(seed, xi, yi), b = H(seed, xi + 1, yi), c = H(seed, xi, yi + 1), d = H(seed, xi + 1, yi + 1);
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            return Lerp(Lerp(a, b, u), Lerp(c, d, u), v);
        }
        public static float Fbm(long seed, float x, float y, int oct = 3)
        {
            float sum = 0, amp = 1, norm = 0, fr = 1;
            for (int i = 0; i < oct; i++) { sum += Noise(seed + i * 977, x * fr, y * fr) * amp; norm += amp; amp *= 0.5f; fr *= 2; }
            return sum / norm;
        }
        static float H(long seed, int x, int y)
        {
            unchecked
            {
                long h = seed * 374761393L + x * 668265263L + y * 2147483647L;
                h = (h ^ (h >> 13)) * 1274126177L;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Polska odmiana po liczebniku: 1 krok, 2–4 kroki, 5+ kroków (12–14 – kroków, 22–24 – kroki).</summary>
        public static string Plural(int n, string one, string few, string many)
        {
            int x = Math.Abs(n);
            if (x == 1) return one;
            return x % 10 >= 2 && x % 10 <= 4 && (x % 100 < 10 || x % 100 >= 20) ? few : many;
        }
        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    }
}
