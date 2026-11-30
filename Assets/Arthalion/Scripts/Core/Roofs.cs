// Arthalion RPG - dachy budynków w osadach: opis (generowany razem z mapą) i proceduralne malowanie pikseli.
// Dach przykrywa wnętrze i ściany budynku; widok Unity chowa go, gdy gracz wejdzie do środka lub stanie tuż przy ścianie.
// Kod jest czystym C# (bez Unity), więc ten sam obraz dachu rysuje też podgląd w Tools/Tests/Preview.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class RoofDef
    {
        public const string BoneCanopy = "bone_canopy";

        public int x, y, w, h;          // prostokąt budynku (ze ścianami)
        public string mat;              // thatch, shingle, slate, clay, copper, flat, bone_canopy
        public string facade;           // opcjonalna grafika całej bryły, kotwiczona przy przedniej ścianie
        public bool snow;
        public int chimney = -1;        // kolumna komina (względem x) albo -1
        public int doorSide = 2, doorX, doorY;   // drzwi (do mapy i dojścia); od tyłu/boku widać je, gdy dach blednie przy zbliżeniu
        public long seed;
        public string name;             // nazwa budynku (dymek nad dachem), np. karczma
        public bool Covers(int px, int py) => px >= x && px < x + w && py >= y && py < y + h;
        /// <summary>Odległość Czebyszewa od prostokąta (0 = w środku).</summary>
        public int Dist(int px, int py)
        {
            int dx = px < x ? x - px : px >= x + w ? px - (x + w - 1) : 0;
            int dy = py < y ? y - py : py >= y + h ? py - (y + h - 1) : 0;
            return Math.Max(dx, dy);
        }
    }

    public static class RoofPainter
    {
        public const int Overhang = 4;      // piksele wystające z boków
        public const int EaveDrop = 6;      // okap zachodzi na górę frontowej ściany

        /// <summary>Wymiary obrazu dachu w pikselach.</summary>
        public static void Size(RoofDef r, out int pw, out int ph)
        {
            pw = r.w * 32 + Overhang * 2;
            ph = r.h * 32 - 16 + EaveDrop;     // od szczytu górnej ściany do górnej krawędzi frontu dolnej ściany + okap
        }

        struct C { public int r, g, b; public C(int r, int g, int b) { this.r = r; this.g = g; this.b = b; } }
        static C Hex(string h) => new C(Convert.ToInt32(h.Substring(1, 2), 16), Convert.ToInt32(h.Substring(3, 2), 16), Convert.ToInt32(h.Substring(5, 2), 16));
        static C Mul(C c, float k) => new C(Cl((int)(c.r * k)), Cl((int)(c.g * k)), Cl((int)(c.b * k)));
        static C Mix(C a, C b, float t) => new C(Cl((int)(a.r + (b.r - a.r) * t)), Cl((int)(a.g + (b.g - a.g) * t)), Cl((int)(a.b + (b.b - a.b) * t)));
        static int Cl(int v) => v < 0 ? 0 : v > 255 ? 255 : v;

        static C Base(string mat)
        {
            switch (mat)
            {
                case "thatch": return Hex("#b38b4a");
                case "shingle": return Hex("#7d5236");
                case "slate": return Hex("#5d6573");
                case "clay": return Hex("#a9502f");
                case "copper": return Hex("#5f9a86");
                case "flat": return Hex("#c8a878");
                default: return Hex("#7d5236");
            }
        }

        static uint Hash(long seed, int x, int y)
        {
            unchecked
            {
                ulong h = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)(x * 73856093) ^ (ulong)(y * 19349663);
                h ^= h >> 33; h *= 0xff51afd7ed558ccdUL; h ^= h >> 33; h *= 0xc4ceb9fe1a85ec53UL; h ^= h >> 33;
                return (uint)h;
            }
        }
        static float H01(long seed, int x, int y) => (Hash(seed, x, y) & 0xffff) / 65535f;

        /// <summary>
        /// Maluje dach: zwraca piksele RGBA (wiersze od góry), wymiary w pw/ph.
        /// chimneyTop – pozycja wylotu komina w pikselach obrazu (x, y od góry) albo (-1, -1).
        /// </summary>
        public static byte[] Paint(RoofDef r, out int pw, out int ph, out int chimX, out int chimY)
        {
            Size(r, out pw, out ph);
            int W = pw, H = ph;
            var px = new byte[W * H * 4];
            chimX = -1; chimY = -1;
            long sd = r.seed;
            var baseC = Base(r.mat);
            bool flat = r.mat == "flat";
            int ridge = flat ? -1 : (int)(H * 0.40f);
            int eave = H - 4;

            void Set(int x, int y, C c, int a = 255)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int i = (y * W + x) * 4;
                if (a < 255 && px[i + 3] > 0)
                {
                    float t = a / 255f;
                    px[i] = (byte)(px[i] * (1 - t) + c.r * t); px[i + 1] = (byte)(px[i + 1] * (1 - t) + c.g * t); px[i + 2] = (byte)(px[i + 2] * (1 - t) + c.b * t);
                    return;
                }
                px[i] = (byte)c.r; px[i + 1] = (byte)c.g; px[i + 2] = (byte)c.b; px[i + 3] = (byte)a;
            }

            if (r.mat == RoofDef.BoneCanopy)
            {
                PaintBoneCanopy(r, W, H, Set);
                return px;
            }
            if (flat) PaintFlat(r, W, H, baseC, Set);
            else
            {
                for (int y = 0; y < H; y++)
                {
                    bool back = y < ridge;
                    // wiersze pokrycia: na tylnej połaci gęstsze (skrót perspektywiczny)
                    int rowH = back ? (r.mat == "thatch" ? 5 : 4) : (r.mat == "thatch" ? 8 : r.mat == "clay" ? 7 : 6);
                    int ry = back ? (ridge - 1 - y) : (y - ridge - 2);
                    int row = ry < 0 ? 0 : ry / rowH, inRow = ry < 0 ? 0 : ry % rowH;
                    if (!back) inRow = rowH - 1 - inRow;   // dolna krawędź dachówki jest ciemniejsza
                    float shade = back ? 0.72f + 0.12f * (y / (float)Math.Max(1, ridge)) : 1.04f - 0.10f * ((y - ridge) / (float)Math.Max(1, eave - ridge));
                    for (int x = 0; x < W; x++)
                    {
                        C c = baseC;
                        float n = H01(sd, x, y) - 0.5f;
                        switch (r.mat)
                        {
                            case "thatch":
                                {
                                    // źdźbła: pionowe smugi, ciemniejsze dolne krawędzie warstw
                                    float streak = (H01(sd, x, row * 7) - 0.5f) * 0.22f + (H01(sd + 3, x / 2, y / 3) - 0.5f) * 0.12f;
                                    float edge = inRow == 0 ? -0.22f : inRow == 1 ? -0.08f : (inRow == rowH - 1 ? 0.08f : 0f);
                                    c = Mul(baseC, shade * (1f + streak + edge + n * 0.08f));
                                    if (H01(sd + 11, x, y) < 0.012f) c = Mix(c, Hex("#5a7038"), 0.6f);   // mech
                                    break;
                                }
                            case "clay":
                                {
                                    // dachówki karpiówki/mnichówki: kolumny o walcowym cieniowaniu
                                    int colW = 6; int off = (row % 2) * 3;
                                    int cx = ((x + off) % colW + colW) % colW;
                                    float cyl = cx == 0 ? -0.3f : cx == 1 ? 0.12f : cx == 2 ? 0.08f : cx == colW - 1 ? -0.16f : 0f;
                                    float edge = inRow == 0 ? -0.28f : inRow == 1 ? -0.1f : 0f;
                                    float tone = (H01(sd, (x + off) / colW, row) - 0.5f) * 0.12f;
                                    c = Mul(baseC, shade * (1f + cyl + edge + tone + n * 0.05f));
                                    break;
                                }
                            default:
                                {
                                    // gonty / łupek / miedź: prostokątne płytki z przesunięciem co rząd
                                    int sw = r.mat == "slate" ? 8 : r.mat == "copper" ? 10 : 7;
                                    int off = (int)(H01(sd, row, 999) * sw);
                                    int k = x + off;
                                    int idx = k / sw, inX = k % sw;
                                    float tone = (H01(sd, idx, row) - 0.5f) * (r.mat == "copper" ? 0.10f : 0.18f);
                                    float edge = inRow == 0 ? -0.3f : inRow == 1 ? -0.08f : (inRow == rowH - 1 ? 0.07f : 0f);
                                    float gap = inX == 0 ? -0.22f : 0f;
                                    c = Mul(baseC, shade * (1f + tone + edge + gap + n * 0.05f));
                                    if (r.mat == "copper" && H01(sd + 5, x / 3, y / 3) < 0.15f) c = Mix(c, Hex("#8fc6b0"), 0.35f);
                                    break;
                                }
                        }
                        Set(x, y, c);
                    }
                }
                // kalenica
                C rc = r.mat == "thatch" ? Mul(baseC, 0.95f) : r.mat == "clay" ? Mul(baseC, 0.9f) : Mul(baseC, 0.85f);
                for (int x = 0; x < W; x++)
                {
                    float n = H01(sd + 7, x, 0) * 0.08f;
                    Set(x, ridge - 2, Mul(rc, 1.18f + n)); Set(x, ridge - 1, Mul(rc, 1.28f + n)); Set(x, ridge, Mul(rc, 1.08f + n));
                    Set(x, ridge + 1, Mul(rc, 0.78f)); Set(x, ridge + 2, Mul(rc, 0.62f));
                    if (r.mat == "thatch" && (x % 9 == 4)) { Set(x, ridge - 1, Mul(rc, 0.7f)); Set(x, ridge, Mul(rc, 0.7f)); }
                }
                // śnieg zimą: cała tylna połać i górna część przedniej
                if (r.snow)
                {
                    C sn = Hex("#eef3f8"), snS = Hex("#c9d6e6");
                    for (int x = 0; x < W; x++)
                    {
                        // gładka linia śniegu (szum wartości z interpolacją) + drobne nierówności
                        float u = x / 9f; int ui = (int)u; float uf = u - ui; uf = uf * uf * (3 - 2 * uf);
                        float sm = H01(sd + 21, ui, 0) * (1 - uf) + H01(sd + 21, ui + 1, 0) * uf;
                        int lim = ridge + 4 + (int)((eave - ridge) * (0.3f + 0.3f * sm)) + (H01(sd + 23, x, 0) < 0.25f ? 1 : 0);
                        for (int y = 0; y < lim; y++)
                        {
                            float n = H01(sd + 22, x, y);
                            Set(x, y, y >= lim - 2 ? snS : (n < 0.08f ? snS : sn));
                        }
                    }
                }
            }
            // boki (deski szczytowe) i okap
            C trim = r.mat == "slate" || r.mat == "copper" ? Hex("#4a4440") : Hex("#5a3a24");
            if (flat) trim = Mul(baseC, 0.8f);
            for (int y = 0; y < eave; y++)
            {
                Set(0, y, Mul(trim, 0.55f)); Set(1, y, Mul(trim, 1.15f)); Set(2, y, trim);
                Set(W - 1, y, Mul(trim, 0.45f)); Set(W - 2, y, Mul(trim, 0.75f)); Set(W - 3, y, trim);
            }
            for (int x = 0; x < W; x++)
            {
                Set(x, eave, Mul(trim, 1.2f)); Set(x, eave + 1, trim); Set(x, eave + 2, Mul(trim, 0.6f));
                Set(x, eave + 3, new C(10, 8, 12), 120);   // cień okapu na ścianie
            }
            for (int x = 0; x < W; x++) Set(x, 0, Mul(r.snow ? Hex("#c9d6e6") : baseC, 0.45f));
            // komin
            if (r.chimney >= 0 && !flat)
            {
                int cx = Overhang + r.chimney * 32 + 10, cw = 11, top = Math.Max(1, ridge - 14), bot = ridge + 3;
                C st = Hex("#837a70");
                for (int y = top; y <= bot; y++)
                    for (int x = cx; x < cx + cw; x++)
                    {
                        bool mortar = (y - top) % 5 == 0 || ((x - cx + ((y - top) / 5 % 2) * 3) % 6 == 0);
                        float n = H01(sd + 31, x, y) * 0.12f;
                        C c = mortar ? Mul(st, 0.62f) : Mul(st, 0.95f + n - (x == cx + cw - 1 ? 0.25f : 0) + (x == cx ? 0.1f : 0));
                        Set(x, y, c);
                    }
                for (int x = cx - 1; x <= cx + cw; x++) { Set(x, top - 1, Mul(st, 1.15f)); Set(x, top, Mul(st, 1.1f)); }
                for (int x = cx + 2; x < cx + cw - 2; x++) Set(x, top + 1, new C(25, 20, 18));
                for (int x = cx; x < cx + cw; x++) Set(x, bot + 1, new C(20, 15, 15), 110);
                chimX = cx + cw / 2; chimY = top;
            }
            return px;
        }

        static void PaintBoneCanopy(RoofDef r, int width, int height, Action<int, int, C, int> set)
        {
            var hide = Hex("#80604b");
            var ivory = Hex("#dfcdae");
            var snow = Hex("#d9e2e7");
            for (int y = 0; y < height; y++)
            {
                float slope = y / (float)(height - 1);
                float arch = 4 * slope * (1 - slope);
                int inset = 2 + (int)(5 * arch);
                int bow = (int)(4 * arch);
                for (int x = inset; x < width - inset; x++)
                {
                    int rib = (x - 18 - bow + 32) % 32;
                    int distance = Math.Min(rib, 32 - rib);
                    bool exposedBone = distance <= 2;
                    int top = 3 + (int)(3 * H01(r.seed, x / 8, 0));
                    int hem = height - 6 + (int)(3 * H01(r.seed, x / 7, 1));
                    if ((y < top || y > hem) && !exposedBone) continue;

                    float grain = H01(r.seed, x, y) * 0.14f;
                    C color = exposedBone
                        ? Mul(ivory, (distance == 2 ? 0.69f : 0.89f) + grain)
                        : Mul(hide, 0.70f + 0.24f * arch + grain - (distance == 3 ? 0.17f : 0f));
                    if (!exposedBone && r.snow && slope < 0.35f && y <= top + 12 + H01(r.seed, x / 9, 2) * 12)
                        color = Mix(color, snow, 0.65f + grain);
                    if (!exposedBone && (y == top || y == hem)) color = Mul(color, 0.74f);
                    set(x, y, color, 255);
                }
            }
        }

        static void PaintFlat(RoofDef r, int W, int H, C baseC, Action<int, int, C, int> set)
        {
            long sd = r.seed;
            int par = 7, bottom = H - 4;   // attyka (murek) wokół płaskiego dachu
            C hi = Mul(baseC, 1.18f), mid = Mul(baseC, 1.04f), lo = Mul(baseC, 0.62f), inner = Mul(baseC, 0.84f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = H01(sd, x, y) - 0.5f;
                    bool edge = x < par || x >= W - par || y < par || y >= bottom - par;
                    C c;
                    if (edge)
                    {
                        c = Mul(mid, 1f + n * 0.08f + ((x / 6 + y / 4) % 2 == 0 ? 0.02f : -0.02f));
                        if (y <= 1 || x <= 1) c = hi;
                        if (x >= W - 2) c = lo;
                        if (y >= bottom - par) c = Mul(mid, 0.9f + n * 0.06f);       // przednia attyka – lico w słońcu
                        if (y == bottom - par) c = hi;
                        if (y >= bottom - 2) c = lo;
                    }
                    else
                    {
                        // ubita glina / tynk z siatką płyt
                        bool seam = (x - par) % 16 == 0 || (y - par) % 12 == 0;
                        c = Mul(inner, 0.97f + n * 0.08f + (H01(sd + 1, x / 5, y / 5) - 0.5f) * 0.1f - (seam ? 0.07f : 0f));
                        int dx = x - par, dy = y - par;
                        if (dx < 3 || dy < 4) c = Mul(c, 0.72f + 0.07f * Math.Min(dx, dy));      // cień murka
                    }
                    set(x, y, c, 255);
                }
            // zęby attyki
            for (int x = 3; x < W - 3; x += 12) for (int y = 0; y < 3; y++) for (int k = 0; k < 6; k++) set(x + k, y, y == 0 ? hi : mid, 255);
            int ix0 = par + 6, iy0 = par + 6, iw = W - par * 2 - 12, ih = bottom - par * 2 - 12;
            if (iw < 16 || ih < 16) return;
            var occ = new List<(int x, int y, int w, int h)>();
            bool Free(int x, int y, int w, int h) { foreach (var o in occ) if (x < o.x + o.w + 3 && x + w + 3 > o.x && y < o.y + o.h + 3 && y + h + 3 > o.y) return false; return x >= ix0 && y >= iy0 && x + w <= ix0 + iw && y + h <= iy0 + ih; }
            bool Spot(int salt, int w, int h, out int ox, out int oy)
            {
                for (int t = 0; t < 12; t++) { ox = ix0 + (int)(H01(sd, salt, t) * Math.Max(1, iw - w)); oy = iy0 + (int)(H01(sd, salt + 100, t) * Math.Max(1, ih - h)); if (Free(ox, oy, w, h)) { occ.Add((ox, oy, w, h)); return true; } }
                ox = oy = 0; return false;
            }
            // klapa wejścia na dach
            if (Spot(1, 16, 14, out int hx, out int hy))
            {
                C wd = new C(112, 78, 46);
                for (int y = hy; y < hy + 14; y++) for (int x = hx; x < hx + 16; x++)
                        set(x, y, (x == hx || y == hy) ? Mul(wd, 1.25f) : (x == hx + 15 || y == hy + 13) ? Mul(wd, 0.55f) : ((x - hx) % 4 == 0 ? Mul(wd, 0.78f) : wd), 255);
                for (int x = hx + 1; x < hx + 17; x++) set(x, hy + 14, new C(20, 14, 10), 90);
            }
            // suszący się dywan
            if (H01(sd, 9, 9) < 0.7f && Spot(2, 34, 22, out int rx, out int ry))
            {
                C[] rugCols = { new C(150, 40, 40), new C(40, 70, 130), new C(170, 125, 40), new C(60, 110, 70) };
                C rug = rugCols[(int)(H01(sd, 10, 10) * 4) % 4], rug2 = rugCols[((int)(H01(sd, 10, 10) * 4) + 2) % 4];
                for (int y = 0; y < 22; y++) for (int x = 0; x < 34; x++)
                    {
                        bool border = x < 2 || y < 2 || x > 31 || y > 19;
                        int cx = Math.Abs(x - 17), cy = Math.Abs(y - 11);
                        bool diamond = cx / 2 + cy == 6 || cx / 2 + cy == 3;
                        set(rx + x, ry + y, border ? Mul(rug2, 0.85f) : diamond ? Mul(rug2, 1.2f) : ((x + y) % 5 == 0 ? Mul(rug, 1.2f) : rug), 255);
                    }
                for (int x = rx + 1; x < rx + 35; x++) set(x, ry + 22, new C(20, 14, 10), 80);
            }
            // dzbany i donice z ziołami
            int jars = 2 + (int)(H01(sd, 5, 5) * 3);
            for (int k = 0; k < jars; k++)
            {
                if (!Spot(10 + k, 12, 13, out int jx, out int jy)) continue;
                jx += 6; jy += 6;
                bool plant = H01(sd, k, 33) < 0.45f;
                C cl = plant ? new C(160, 88, 52) : new C(176, 104, 60);
                for (int y = -5; y <= 5; y++) for (int x = -5; x <= 5; x++) if (x * x + y * y <= 26) set(jx + x, jy + y, x * x + y * y <= 6 ? (plant ? new C(70, 120, 50) : new C(55, 38, 28)) : (x + y < -1 ? Mul(cl, 1.18f) : x + y > 3 ? Mul(cl, 0.8f) : cl), 255);
                if (plant) for (int q = 0; q < 6; q++) set(jx - 2 + (int)(H01(sd, k, 40 + q) * 5), jy - 3 + (int)(H01(sd, k, 50 + q) * 5), new C(110, 170, 70), 255);
                for (int x = -4; x <= 5; x++) set(jx + x, jy + 6, new C(20, 15, 10), 90);
            }
            // rynny na froncie
            for (int k = 1; k <= 2; k++) { int x = W * k / 3; for (int y = bottom - 2; y < H; y++) set(x, y, new C(95, 72, 50), 255); set(x + 1, H - 2, new C(60, 45, 35), 255); }
        }
    }
}
