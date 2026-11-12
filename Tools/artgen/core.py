# Arthalion – proceduralny generator pixel-artu: narzędzia podstawowe.
import colorsys, math, os, random, hashlib
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Arthalion', 'Sprites')
DATA = os.path.join(ROOT, 'Assets', 'Resources', 'Arthalion', 'Data')


SHADOWS = [True]   # build_all wyłącza cienie na czas rysowania istot


def seed_of(s):
    return int(hashlib.md5(s.encode('utf-8')).hexdigest()[:8], 16)


def hx(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def clamp(v, a=0, b=255):
    return max(a, min(b, v))


def mul(c, k, a=None):
    return (clamp(int(round(c[0] * k))), clamp(int(round(c[1] * k))), clamp(int(round(c[2] * k))), c[3] if a is None else a)


def mix(c1, c2, t):
    return tuple(clamp(int(round(c1[i] * (1 - t) + c2[i] * t))) for i in range(3)) + (c1[3] if len(c1) > 3 else 255,)


def hsv_shift(c, dh=0.0, ds=0.0, dv=0.0):
    r, g, b = c[0] / 255, c[1] / 255, c[2] / 255
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    h = (h + dh) % 1.0
    s = max(0, min(1, s + ds))
    v = max(0, min(1, v + dv))
    r, g, b = colorsys.hsv_to_rgb(h, s, v)
    return (int(round(r * 255)), int(round(g * 255)), int(round(b * 255)), c[3] if len(c) > 3 else 255)


def ramp(base, n=5, spread=0.42):
    """Paleta od cienia do światła z przesunięciem barwy (cień chłodny, światło ciepłe)."""
    base = base if len(base) == 4 else base + (255,)
    out = []
    for i in range(n):
        t = (i / (n - 1)) * 2 - 1  # -1..1
        if t < 0:
            c = hsv_shift(base, dh=0.02 * t * -1 * -1, ds=0.08 * -t, dv=spread * t)
            c = mix(c, (40, 30, 60, 255), 0.15 * -t)
        else:
            c = hsv_shift(base, dh=-0.015 * t, ds=-0.12 * t, dv=spread * 0.75 * t)
            c = mix(c, (255, 240, 200, 255), 0.12 * t)
        out.append(c)
    return out


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.a = np.zeros((h, w, 4), np.uint8)

    # --- piksele
    def px(self, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < self.w and 0 <= y < self.h:
            if len(c) == 4 and c[3] < 255 and self.a[y, x, 3] > 0:
                al = c[3] / 255.0
                old = self.a[y, x].astype(float)
                self.a[y, x, :3] = (old[:3] * (1 - al) + np.array(c[:3]) * al).astype(np.uint8)
                self.a[y, x, 3] = max(self.a[y, x, 3], c[3])
            else:
                self.a[y, x] = c if len(c) == 4 else c + (255,)

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return tuple(int(v) for v in self.a[y, x])
        return (0, 0, 0, 0)

    def opaque(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h and self.a[y, x, 3] > 0

    def rect(self, x0, y0, x1, y1, c):
        for y in range(int(y0), int(y1) + 1):
            for x in range(int(x0), int(x1) + 1):
                self.px(x, y, c)

    def hline(self, x0, x1, y, c):
        for x in range(int(x0), int(x1) + 1):
            self.px(x, y, c)

    def vline(self, x, y0, y1, c):
        for y in range(int(y0), int(y1) + 1):
            self.px(x, y, c)

    def line(self, x0, y0, x1, y1, c):
        x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.px(x0, y0, c)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy; x0 += sx
            if e2 <= dx:
                err += dx; y0 += sy

    def thick(self, x0, y0, x1, y1, c, w=2):
        for i in range(w):
            for j in range(w):
                self.line(x0 + i - w // 2 + 0.0, y0 + j - w // 2, x1 + i - w // 2, y1 + j - w // 2, c)

    def mask_poly(self, pts):
        im = Image.new('L', (self.w, self.h), 0)
        ImageDraw.Draw(im).polygon([(float(x), float(y)) for x, y in pts], fill=255)
        return np.array(im) > 0

    def poly(self, pts, c):
        m = self.mask_poly(pts)
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            self.px(x, y, c)

    def ellipse_mask(self, cx, cy, rx, ry):
        yy, xx = np.mgrid[0:self.h, 0:self.w]
        return (((xx + 0.5 - cx) / max(rx, 0.5)) ** 2 + ((yy + 0.5 - cy) / max(ry, 0.5)) ** 2) <= 1.0

    def ellipse(self, cx, cy, rx, ry, c):
        m = self.ellipse_mask(cx, cy, rx, ry)
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            self.px(x, y, c)

    def shaded(self, mask, pal, cx=None, cy=None, rx=None, ry=None, light=(-0.6, -0.8), dither=True, bands=None):
        """Wypełnia maskę cieniowaniem kulistym wg palety (od ciemnej do jasnej)."""
        ys, xs = np.nonzero(mask)
        if len(xs) == 0:
            return
        if cx is None:
            cx, cy = xs.mean() + 0.5, ys.mean() + 0.5
            rx, ry = max(1, (xs.max() - xs.min() + 1) / 2), max(1, (ys.max() - ys.min() + 1) / 2)
        n = len(pal)
        lx, ly = light
        ln = math.hypot(lx, ly)
        lx, ly = lx / ln, ly / ln
        for y, x in zip(ys, xs):
            nx = (x + 0.5 - cx) / rx
            ny = (y + 0.5 - cy) / ry
            d = nx * nx + ny * ny
            nz = math.sqrt(max(0.0, 1 - min(1.0, d)))
            v = (nx * lx + ny * ly) * 0.75 + nz * 0.55
            v = (v + 0.55) / 1.4
            v = max(0.0, min(0.999, v))
            f = v * (n - 1)
            i = int(f)
            frac = f - i
            if dither and 0.4 < frac < 0.6 and ((x + y) & 1):
                i = min(n - 1, i + 1)
            elif frac >= 0.6:
                i = min(n - 1, i + 1)
            self.px(x, y, pal[i])

    def blob(self, cx, cy, rx, ry, pal, light=(-0.6, -0.8)):
        self.shaded(self.ellipse_mask(cx, cy, rx, ry), pal, cx, cy, rx, ry, light)

    def outline(self, col=None, k=0.35, inner=False, diag=False):
        """Ciemny kontur wokół nieprzezroczystych pikseli (kolor z sąsiada przyciemniony)."""
        a = self.a
        alpha = a[:, :, 3] > 0
        out = []
        for y in range(self.h):
            for x in range(self.w):
                if alpha[y, x]:
                    continue
                nb = []
                dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)] + ([(1, 1), (-1, -1), (1, -1), (-1, 1)] if diag else [])
                for dx, dy in dirs:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < self.w and 0 <= yy < self.h and alpha[yy, xx]:
                        nb.append(a[yy, xx])
                if nb:
                    if col is not None:
                        out.append((x, y, col))
                    else:
                        c = nb[0]
                        out.append((x, y, (int(c[0] * k + 8), int(c[1] * k + 6), int(c[2] * k + 10), 255)))
        for x, y, c in out:
            self.a[y, x] = c

    def paste(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                c = other.a[y, x]
                if c[3] > 0:
                    self.px(ox + x, oy + y, tuple(int(v) for v in c))

    def flip(self):
        self.a = self.a[:, ::-1].copy()
        return self

    def shadow(self, cx, cy, rx, ry, alpha=70):
        """Miękki cień pod obiektem (rysować przed obiektem). Postacie i potwory nie mają cienia w grafice –
        silnik rysuje go sam (zostaje na ziemi, gdy istota podskakuje w ruchu)."""
        if not SHADOWS[0]:
            return
        m = self.ellipse_mask(cx, cy, rx, ry)
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            if self.a[y, x, 3] == 0:
                self.a[y, x] = (0, 0, 0, alpha)

    def noise_fill(self, pal, rng, x0=0, y0=0, x1=None, y1=None, scale=4, mask=None, weights=None):
        x1 = self.w - 1 if x1 is None else x1
        y1 = self.h - 1 if y1 is None else y1
        n = periodic_noise(self.w, self.h, scale, rng)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if mask is not None and not mask[y, x]:
                    continue
                v = n[y, x]
                i = int(v * len(pal))
                i = max(0, min(len(pal) - 1, i))
                self.px(x, y, pal[i])

    def image(self):
        return Image.fromarray(self.a, 'RGBA')

    def save(self, cat, name):
        d = os.path.join(OUT, cat)
        os.makedirs(d, exist_ok=True)
        self.image().save(os.path.join(d, name + '.png'))


def periodic_noise(w, h, cells, rng, octaves=2):
    """Bezszwowy (zawijany) szum wartości 0..1."""
    res = np.zeros((h, w))
    amp, tot = 1.0, 0.0
    c = cells
    for o in range(octaves):
        g = np.array([[rng.random() for _ in range(c)] for _ in range(c)])
        for y in range(h):
            for x in range(w):
                fx, fy = x / w * c, y / h * c
                ix, iy = int(fx), int(fy)
                tx, ty = fx - ix, fy - iy
                tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
                a = g[iy % c, ix % c]; b = g[iy % c, (ix + 1) % c]
                cc = g[(iy + 1) % c, ix % c]; d = g[(iy + 1) % c, (ix + 1) % c]
                res[y, x] += amp * ((a * (1 - tx) + b * tx) * (1 - ty) + (cc * (1 - tx) + d * tx) * ty)
        tot += amp
        amp *= 0.5
        c *= 2
    res /= tot
    lo, hi = res.min(), res.max()
    return (res - lo) / max(1e-6, hi - lo)


def R(name):
    return random.Random(seed_of(name))
