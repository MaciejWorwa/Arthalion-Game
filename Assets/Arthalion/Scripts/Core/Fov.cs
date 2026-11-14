// Arthalion RPG - pole widzenia (rekurencyjny shadowcasting) i wyszukiwanie ścieżek (A*).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public static class Fov
    {
        static readonly int[,] Mult = {
            {1, 0, 0, -1, -1, 0, 0, 1},
            {0, 1, -1, 0, 0, -1, 1, 0},
            {0, 1, 1, 0, 0, -1, -1, 0},
            {1, 0, 0, 1, -1, 0, 0, -1}};

        public static void Compute(Level lv, int ox, int oy, int radius, bool[] visible)
        {
            Array.Clear(visible, 0, visible.Length);
            var m = lv.map;
            if (m.In(ox, oy)) visible[m.I(ox, oy)] = true;
            for (int oct = 0; oct < 8; oct++)
                Cast(lv, ox, oy, 1, 1.0, 0.0, radius, Mult[0, oct], Mult[1, oct], Mult[2, oct], Mult[3, oct], visible);
        }

        static void Cast(Level lv, int cx, int cy, int row, double start, double end, int radius, int xx, int xy, int yx, int yy, bool[] vis)
        {
            if (start < end) return;
            var m = lv.map;
            int r2 = radius * radius;
            double newStart = 0;
            for (int j = row; j <= radius; j++)
            {
                int dx = -j - 1, dy = -j;
                bool blocked = false;
                while (dx <= 0)
                {
                    dx++;
                    int X = cx + dx * xx + dy * xy, Y = cy + dx * yx + dy * yy;
                    double lSlope = (dx - 0.5) / (dy + 0.5), rSlope = (dx + 0.5) / (dy - 0.5);
                    if (start < rSlope) continue;
                    if (end > lSlope) break;
                    if (dx * dx + dy * dy < r2 && m.In(X, Y)) vis[m.I(X, Y)] = true;
                    bool op = !m.In(X, Y) || lv.Opaque(X, Y);
                    if (blocked)
                    {
                        if (op) { newStart = rSlope; continue; }
                        blocked = false; start = newStart;
                    }
                    else if (op && j < radius)
                    {
                        blocked = true;
                        Cast(lv, cx, cy, j + 1, start, lSlope, radius, xx, xy, yx, yy, vis);
                        newStart = rSlope;
                    }
                }
                if (blocked) break;
            }
        }

        /// <summary>Czy istnieje linia strzału między punktami (bez przeszkód nieprzezroczystych).</summary>
        public static bool LineOfSight(Level lv, P2 a, P2 b)
        {
            foreach (var p in U.Line(a, b))
            {
                if (p == b) return true;
                if (lv.Opaque(p.x, p.y)) return false;
            }
            return true;
        }
    }

    public static class PathFinder
    {
        class Node : IComparable<Node>
        {
            public int idx; public float f;
            public int CompareTo(Node o) { int c = f.CompareTo(o.f); return c != 0 ? c : idx.CompareTo(o.idx); }
        }

        /// <summary>A* w 8 kierunkach. Zwraca listę kroków (bez startu) lub null.</summary>
        public static List<P2> Find(Level lv, P2 from, P2 to, int maxNodes = 4000, bool ignoreActors = false, bool allowTargetBlocked = true, HashSet<int> avoid = null, bool blockAvoided = false)
        {
            var m = lv.map;
            if (!m.In(to)) return null;
            int W = m.w;
            var g = new Dictionary<int, float>();
            var came = new Dictionary<int, int>();
            var open = new SortedSet<Node>();
            int s = m.I(from.x, from.y), t = m.I(to.x, to.y);
            g[s] = 0;
            open.Add(new Node { idx = s, f = H(from, to) });
            int expanded = 0;
            while (open.Count > 0)
            {
                var cur = open.Min; open.Remove(cur);
                if (cur.idx == t) break;
                if (++expanded > maxNodes) return null;
                int cx = cur.idx % W, cy = cur.idx / W;
                float cg = g[cur.idx];
                foreach (var d in P2.Dirs8)
                {
                    int nx = cx + d.x, ny = cy + d.y;
                    if (!m.In(nx, ny)) continue;
                    int ni = m.I(nx, ny);
                    bool isTarget = ni == t;
                    bool avoided = avoid != null && avoid.Contains(ni);
                    if (blockAvoided && avoided) continue;
                    if (lv.Blocked(nx, ny))
                    {
                        // drzwi zamknięte są przechodnie dla ścieżki (otwiera się je wchodząc)
                        var o = lv.ObjectAt(nx, ny);
                        bool door = o != null && o.kind == "door" && !o.locked && m.TileWalkable(nx, ny);
                        if (!door && !(isTarget && allowTargetBlocked)) continue;
                    }
                    if (d.x != 0 && d.y != 0)
                    {
                        // nie przecinaj narożników ścian
                        if (lv.Blocked(cx + d.x, cy) && lv.Blocked(cx, cy + d.y)) continue;
                    }
                    if (!ignoreActors && !isTarget)
                    {
                        var a = lv.ActorAt(nx, ny);
                        if (a != null && P2.Cheb(new P2(nx, ny), from) <= 2) continue;
                    }
                    float step = (d.x != 0 && d.y != 0 ? 1.01f : 1f) * m.MoveCost(nx, ny);
                    if (avoided && !isTarget) step += 40;   // znane pułapki – obejdź, jeśli się da
                    float ng = cg + step;
                    if (!g.TryGetValue(ni, out var old) || ng < old)
                    {
                        if (g.ContainsKey(ni)) open.Remove(new Node { idx = ni, f = old + H(new P2(nx, ny), to) });
                        g[ni] = ng; came[ni] = cur.idx;
                        open.Add(new Node { idx = ni, f = ng + H(new P2(nx, ny), to) });
                    }
                }
            }
            if (!came.ContainsKey(t)) return null;
            var path = new List<P2>();
            int c = t;
            while (c != s) { path.Add(new P2(c % W, c / W)); c = came[c]; }
            path.Reverse();
            return path;
        }

        static float H(P2 a, P2 b) => P2.Cheb(a, b);
    }
}
