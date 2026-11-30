# Arthalion – istoty rysowane „ręcznie” na podstawie grafik z Lore świata (widok z boku, pysk w prawo).
# Każda część ciała to maska (elipsa, kapsuła, wielokąt) cieniowana jak „poduszka” (wysokość z odległości
# od krawędzi → normalne → światło z lewej-góry). Części rysowane od tyłu do przodu; przednia dostaje
# ciemną krawędź tam, gdzie zachodzi na tylną – dzięki temu sylwetka jest czytelna nawet w 32 px.
import math
from contextlib import contextmanager
import numpy as np
from core import *

LIGHT = (-0.55, -0.75, 0.62)
_BAYER = np.array([[0, 2], [3, 1]]) / 4.0


@contextmanager
def rotated_part(canvas, pivot, angle, reach=1):
    """Rysuje ruchomą część na osobnej warstwie i obraca ją wokół stawu."""
    if angle == 0 and reach == 1:
        yield
        return
    body = canvas.a
    canvas.a = np.zeros_like(body)
    yield
    x, y = pivot
    a = math.radians(angle)
    cos, sin = math.cos(a) / reach, math.sin(a) / reach
    layer = Image.fromarray(canvas.a).transform(
        (canvas.w, canvas.h), Image.Transform.AFFINE,
        (cos, sin, x - cos * x - sin * y, -sin, cos, y + sin * x - cos * y),
        Image.Resampling.NEAREST,
    )
    canvas.a = np.array(Image.alpha_composite(Image.fromarray(body), layer))


# --------------------------------------------------------------------------- maski
def m_ellipse(w, h, cx, cy, rx, ry, ang=0.0):
    yy, xx = np.mgrid[0:h, 0:w]
    dx, dy = xx + 0.5 - cx, yy + 0.5 - cy
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    u, v = dx * ca + dy * sa, -dx * sa + dy * ca
    return (u / max(rx, 0.5)) ** 2 + (v / max(ry, 0.5)) ** 2 <= 1.0


def m_capsule(w, h, pts, radii):
    """Łamana z promieniem zmieniającym się wzdłuż (kończyny, szyje, ogony)."""
    yy, xx = np.mgrid[0:h, 0:w]
    px, py = xx + 0.5, yy + 0.5
    out = np.zeros((h, w), bool)
    if not isinstance(radii, (list, tuple)):
        radii = [radii] * len(pts)
    for i in range(len(pts) - 1):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        r0, r1 = radii[i], radii[i + 1]
        dx, dy = x1 - x0, y1 - y0
        L2 = dx * dx + dy * dy or 1e-6
        t = np.clip(((px - x0) * dx + (py - y0) * dy) / L2, 0, 1)
        qx, qy = x0 + t * dx, y0 + t * dy
        r = r0 + (r1 - r0) * t
        out |= (px - qx) ** 2 + (py - qy) ** 2 <= r * r
    return out


def m_poly(w, h, pts):
    im = Image.new('L', (w, h), 0)
    ImageDraw.Draw(im).polygon([(float(x), float(y)) for x, y in pts], fill=255)
    return np.array(im) > 0


def _erode(m):
    e = m.copy()
    e[1:, :] &= m[:-1, :]; e[:-1, :] &= m[1:, :]; e[:, 1:] &= m[:, :-1]; e[:, :-1] &= m[:, 1:]
    e[0, :] = False; e[-1, :] = False; e[:, 0] = False; e[:, -1] = False
    return e


def _dist(m, cap):
    d = np.zeros(m.shape, float)
    cur = m.copy()
    for _ in range(int(cap) + 1):
        if not cur.any():
            break
        d[cur] += 1
        cur = _erode(cur)
    return d


# --------------------------------------------------------------------------- płótno istoty
class Beast:
    def __init__(self, w, h, name):
        self.w, self.h = w, h
        self.c = Canvas(w, h)
        self.rng = R(name)

    # -- kształty
    def E(self, cx, cy, rx, ry, ang=0.0):
        return m_ellipse(self.w, self.h, cx, cy, rx, ry, ang)

    def C(self, pts, radii):
        return m_capsule(self.w, self.h, pts, radii)

    def P(self, pts):
        return m_poly(self.w, self.h, pts)

    # -- cieniowanie
    def shade_idx(self, mask, n, R=4.0, light=LIGHT, amb=0.22, vgrad=0.0, flat=0.0, dith=0.45):
        d = _dist(mask, R + 1)
        hgt = np.clip(d / R, 0, 1)
        hgt = np.sqrt(np.clip(1 - (1 - hgt) ** 2, 0, 1))
        hp = np.pad(hgt, 1)
        gx = (hp[1:-1, 2:] - hp[1:-1, :-2]) * 0.5
        gy = (hp[2:, 1:-1] - hp[:-2, 1:-1]) * 0.5
        k = 2.2
        nx, ny, nz = -gx * k, -gy * k, np.ones_like(gx)
        ln = np.sqrt(nx * nx + ny * ny + nz * nz)
        lx, ly, lz = light
        ll = math.sqrt(lx * lx + ly * ly + lz * lz)
        I = (nx * lx + ny * ly + nz * lz) / (ln * ll)
        I = np.clip(I, 0, 1)
        v = amb + (1 - amb) * I * (1 - flat) + flat * 0.6
        if vgrad:
            ys = np.nonzero(mask)[0]
            if len(ys):
                y0, y1 = ys.min(), ys.max() + 1
                yy = np.mgrid[0:self.h, 0:self.w][0]
                v = v + vgrad * (0.5 - (yy - y0) / max(1, y1 - y0))
        v = np.clip(v, 0, 0.999) * n
        yy, xx = np.mgrid[0:self.h, 0:self.w]
        th = _BAYER[yy % 2, xx % 2]
        idx = np.floor(v + (th - 0.5) * dith).astype(int)
        return np.clip(idx, 0, n - 1)

    def part(self, mask, pal, R=4.0, edge=True, tex=None, light=LIGHT, amb=0.22, vgrad=0.0, flat=0.0, alpha=255, keep=None, dith=0.45):
        """Rysuje część: maska → indeksy palety (+ tekstura) → piksele. edge: ciemna krawędź na zakładce."""
        if isinstance(pal, str):
            pal = ramp(hx(pal), 6, 0.4)
        n = len(pal)
        if keep is not None:
            mask = mask & keep
        if not mask.any():
            return mask
        idx = self.shade_idx(mask, n, R, light, amb, vgrad, flat, dith)
        if tex:
            idx = tex(self, mask, idx, n)
        before = self.c.a[:, :, 3] > 0
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            col = pal[int(idx[y, x])]
            if alpha < 255:
                col = col[:3] + (alpha,)
            self.c.px(x, y, col)
        if edge:
            ed = mask & ~_erode(mask)
            nb = np.zeros_like(mask)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                sh = np.zeros_like(before)
                ys0, ys1 = max(0, dy), self.h + min(0, dy)
                xs0, xs1 = max(0, dx), self.w + min(0, dx)
                sh[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx] = (before & ~mask)[ys0:ys1, xs0:xs1]
                nb |= sh
            ys, xs = np.nonzero(ed & nb)
            for y, x in zip(ys, xs):
                self.c.px(x, y, mix(pal[0], (0, 0, 0, 255), 0.25))
        return mask

    def px(self, x, y, c):
        self.c.px(x, y, hx(c) if isinstance(c, str) else c)

    def line(self, x0, y0, x1, y1, c):
        self.c.line(x0, y0, x1, y1, hx(c) if isinstance(c, str) else c)

    def finish(self, k=0.28, outline=True):
        if outline:
            self.c.outline(k=k)
        return self.c


# --------------------------------------------------------------------------- tekstury (na indeksach palety)
def tex_feathers(step=3, dark=1, seed=0):
    def f(b, mask, idx, n):
        out = idx.copy()
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            r = ((x * 7 + y * 13 + seed) % 11)
            if (x + (y // 2) * 2) % step == 0 and y % 2 == 0:
                out[y, x] = max(0, out[y, x] - dark)
            elif r == 0:
                out[y, x] = min(n - 1, out[y, x] + 1)
        return out
    return f


def tex_fur(density=0.18, seed=0):
    def f(b, mask, idx, n):
        out = idx.copy()
        rng = random.Random(seed)
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            r = rng.random()
            if r < density and y + 1 < b.h and mask[y + 1, x]:
                out[y, x] = max(0, out[y, x] - 1)
                out[y + 1, x] = max(0, out[y + 1, x] - 1)
            elif r > 1 - density * 0.4:
                out[y, x] = min(n - 1, out[y, x] + 1)
        return out
    return f


def tex_scales(seed=0):
    def f(b, mask, idx, n):
        out = idx.copy()
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            if y % 3 == 0 and (x + (y // 3) * 2) % 4 != 0:
                out[y, x] = max(0, out[y, x] - 1)
            elif (x + (y // 3) * 2) % 4 == 0 and y % 3 == 1:
                out[y, x] = max(0, out[y, x] - 1)
        return out
    return f


def tex_plates(seed=0, sx=5, sy=4):
    def f(b, mask, idx, n):
        out = idx.copy()
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            row = y // sy
            if y % sy == 0 or (x + row * (sx // 2)) % sx == 0:
                out[y, x] = max(0, out[y, x] - 2)
            elif y % sy == 1:
                out[y, x] = min(n - 1, out[y, x] + 1)
        return out
    return f


def tex_warts(density=0.07, seed=0):
    def f(b, mask, idx, n):
        out = idx.copy()
        rng = random.Random(seed)
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            r = rng.random()
            if r < density:
                out[y, x] = min(n - 1, out[y, x] + 1)
                if y + 1 < b.h and mask[y + 1, x]:
                    out[y + 1, x] = max(0, out[y + 1, x] - 1)
        return out
    return f


def tex_spots(col_idx_shift=-2, density=0.05, seed=0, size=1):
    def f(b, mask, idx, n):
        out = idx.copy()
        rng = random.Random(seed)
        ys, xs = np.nonzero(mask)
        for y, x in zip(ys, xs):
            if rng.random() < density:
                for dy in range(size):
                    for dx in range(size):
                        if y + dy < b.h and x + dx < b.w and mask[y + dy, x + dx]:
                            out[y + dy, x + dx] = max(0, min(n - 1, out[y + dy, x + dx] + col_idx_shift))
        return out
    return f


def chain(*fs):
    def f(b, mask, idx, n):
        for g in fs:
            idx = g(b, mask, idx, n)
        return idx
    return f


def P(h, n=6, spread=0.4):
    return ramp(hx(h) if isinstance(h, str) else h, n, spread)


# =========================================================================== KURHANIEC
KURH = dict(body='#33261f', neck='#b8928a', head='#a8645a', beak='#d9c9a0', leg='#7a6656', claw='#2a2420')


def kurhaniec_draw(b, ox=0, oy=0, saddle=False):
    """Padlinożerny ptak-nielot (struś + sęp): naga różowawa szyja, hakowaty dziób, krótkie łapy-szpony,
    ciemne postrzępione pióra i potężne nogi. Zajmuje ok. 40×42 px."""
    X = lambda x: x + ox
    Y = lambda y: y + oy
    fe = P(KURH['body'], 6, 0.36)
    lg = P(KURH['leg'], 5, 0.4)
    nk = P(KURH['neck'], 5, 0.35)
    # dalsza noga (krok w tył)
    b.part(b.C([(X(15), Y(27)), (X(12), Y(34)), (X(10), Y(40))], [2.6, 1.4, 1.1]), lg[:4], R=1.5)
    b.part(b.C([(X(10), Y(40)), (X(14), Y(41))], 0.9), lg[:3], R=1)
    b.part(b.C([(X(10), Y(40)), (X(7), Y(41))], 0.8), lg[:3], R=1)
    # ogon – wachlarz postrzępionych piór
    tail = b.P([(X(11), Y(17)), (X(4), Y(19)), (X(0), Y(26)), (X(3), Y(25)), (X(2), Y(30)), (X(6), Y(27)), (X(6), Y(32)),
                (X(9), Y(27)), (X(12), Y(26))])
    b.part(tail, fe[:5], R=2, tex=tex_feathers(2, 1, 3))
    # tułów
    body = b.E(X(17), Y(21), 9.5, 6.8, -12)
    b.part(body, fe, R=5, tex=tex_feathers(3, 1, 1), vgrad=0.12)
    # postrzępiony dół upierzenia
    for x in range(X(10), X(25), 2):
        b.px(x, Y(27) + (x % 3 == 0), fe[1])
    # bliższe udo + skok
    b.part(b.E(X(19), Y(25), 4.2, 5.2, 10), fe[1:], R=3, tex=tex_feathers(2, 1, 5))
    b.part(b.C([(X(20), Y(29)), (X(21), Y(35)), (X(20), Y(40))], [2.0, 1.4, 1.2]), lg, R=1.5)
    b.part(b.C([(X(20), Y(40)), (X(25), Y(41))], 1.0), lg, R=1)
    b.part(b.C([(X(20), Y(40)), (X(17), Y(41))], 0.8), lg[:4], R=1)
    for x in (X(26), X(18), X(16)):
        b.px(x, Y(41), KURH['claw'])
    # łuski na skoku
    for y in range(Y(31), Y(40), 2):
        b.px(X(21) - (y > Y(36)), y, lg[1])
    # szyja (naga) + kryza z piór
    b.part(b.C([(X(23), Y(17)), (X(26), Y(12)), (X(27), Y(8)), (X(29), Y(5))], [3.0, 2.1, 1.8, 1.8]), nk, R=2, tex=tex_warts(0.12, 2))
    b.part(b.E(X(23), Y(17), 4.2, 3.4, -30), fe[1:], R=2, tex=tex_feathers(2, 1, 7))
    for x, y in ((X(25), Y(15)), (X(26), Y(17)), (X(27), Y(16)), (X(21), Y(14))):
        b.px(x, y, fe[2])
    # przednie łapy – krótkie, z długimi zakrzywionymi pazurami
    b.part(b.C([(X(25), Y(20)), (X(28), Y(22)), (X(29), Y(25))], [1.4, 1.0, 0.8]), nk[:4], R=1)
    b.line(X(29), Y(25), X(31), Y(26), KURH['beak'])
    b.line(X(28), Y(26), X(29), Y(27), KURH['beak'])
    b.px(X(31), Y(27), KURH['claw'])
    # głowa – naga, czerwonawa, mała
    hd = P(KURH['head'], 5, 0.35)
    b.part(b.E(X(31), Y(5), 3.4, 2.7, -10), hd, R=2, tex=tex_warts(0.15, 4))
    # hakowaty dziób sępa
    bk = P(KURH['beak'], 4, 0.3)
    b.part(b.P([(X(33), Y(3.5)), (X(35), Y(3.5)), (X(36.6), Y(5)), (X(37), Y(7.2)), (X(36), Y(8.6)), (X(35.6), Y(6.6)), (X(33), Y(6.6))]), bk, R=1.5)
    b.part(b.P([(X(33), Y(6.6)), (X(35.2), Y(6.6)), (X(34.2), Y(8.2)), (X(33), Y(7.8))]), bk[:3], R=1)
    b.px(X(36), Y(8), (70, 58, 44, 255)); b.px(X(36), Y(7), (120, 100, 76, 255))
    b.px(X(33), Y(6), (60, 30, 26, 255))  # szpara pyska
    # oko
    b.px(X(31), Y(4), (24, 14, 12, 255)); b.px(X(32), Y(4), (230, 160, 60, 255))
    # brew – drapieżny wyraz
    b.px(X(30), Y(3), hd[0]); b.px(X(31), Y(3), hd[0]); b.px(X(32), Y(3), hd[1])
    if saddle:
        sd = P('#7a2a1e', 5, 0.35)
        b.part(b.P([(X(12), Y(14)), (X(22), Y(13)), (X(23), Y(17)), (X(20), Y(22)), (X(13), Y(21))]), sd, R=2)
        b.line(X(14), Y(21), X(19), Y(22), (200, 170, 90, 255))  # popręg
        b.line(X(23), Y(16), X(28), Y(9), (90, 50, 30, 255))     # wodze
    return b


def kurhaniec():
    b = Beast(40, 44, 'kurhaniec')
    kurhaniec_draw(b, 0, 1)
    return b.finish()


# =========================================================================== jeźdźcy (widok z boku)
def rider_side(b, x, y, skin, cloth, race='goblin', weapon='bow', hat=None, hat_col=None, trim=None, leg_to=None, skulls=False, beard=None):
    """Postać siedząca okrakiem, twarzą w prawo. (x, y) – siodło (biodro). leg_to – gdzie kończy się stopa."""
    sk = P(skin, 5, 0.4)
    cl = P(cloth, 5, 0.4)
    goblin = race == 'goblin'
    hr = 3.6 if goblin else 3.0
    torso_h = 6 if goblin else 7
    hx_, hy = x + 1, y - torso_h - hr - 0.5
    if skulls:   # czaszka wroga przytroczona do siodła (Krwawe Pióra)
        bone = P('#ddd5bd', 4, 0.3)
        b.line(x - 3, y + 1, x - 4, y + 3, (90, 60, 40, 255))
        b.part(b.E(x - 4.5, y + 4.5, 1.9, 1.7), bone, R=1.5)
        b.px(x - 4, y + 4, (40, 30, 30, 255)); b.px(x - 5, y + 4, (40, 30, 30, 255)); b.px(x - 4, y + 6, (60, 50, 40, 255))
    # dalsza ręka (wodze)
    b.part(b.C([(x + 1, y - torso_h + 1), (x + 4, y - 2), (x + 6, y - 2)], [1.0, 0.9, 0.8]), sk[:3], R=1)
    # noga (udo wzdłuż boku wierzchowca, łydka w dół)
    lx, ly = leg_to or (x + 3, y + 6)
    b.part(b.C([(x, y), (x + 3, y + 2), (lx, ly)], [1.8, 1.4, 1.2]), P(trim or cloth, 5, 0.4) if goblin else cl, R=1.5)
    b.part(b.C([(lx, ly), (lx + 2, ly + 0.5)], 1.0), P('#3a2a1c', 4, 0.3), R=1)
    # tułów – lekko pochylony do przodu
    tor = b.P([(x - 2, y + 1), (x - 2.5, y - torso_h + 2), (x - 1, y - torso_h), (x + 2.5, y - torso_h + 0.5), (x + 3, y - 1), (x + 2, y + 1)])
    b.part(tor, cl, R=2, tex=tex_fur(0.1, 3) if goblin else None)
    if trim:
        b.line(x - 2, y - 1, x + 2, y - 1, hx(trim) if isinstance(trim, str) else trim)
    # głowa
    b.part(b.E(hx_, hy, hr, hr * 0.95), sk, R=2.2)
    if goblin:
        # długi spiczasty nos, ucho w tył, żółte oko, zęby
        b.part(b.P([(hx_ + 2, hy - 0.5), (hx_ + 5.5, hy + 1.2), (hx_ + 2, hy + 1.5)]), sk[1:], R=1)
        b.part(b.P([(hx_ - 2, hy - 1), (hx_ - 6.5, hy - 3.5), (hx_ - 2.5, hy + 1)]), sk, R=1)
        b.px(hx_ - 4, hy - 2, sk[1])
        b.px(hx_ + 1, hy - 1, (250, 220, 60, 255)); b.px(hx_ + 2, hy - 1, (30, 20, 10, 255))
        b.px(hx_ + 2, hy + 2, (230, 225, 200, 255))
    else:
        b.px(hx_ + 3, hy, sk[2]); b.px(hx_ + 4, hy + 0.5, sk[1])
        b.px(hx_ + 1, hy - 0.5, (20, 16, 16, 255))
        if beard:
            bd = P(beard, 4, 0.3)
            b.part(b.P([(hx_ - 1, hy + 1), (hx_ + 3.5, hy + 1), (hx_ + 2, hy + 5), (hx_ - 1, hy + 3)]), bd, R=1)
    if hat == 'feathers':   # pióropusz kurhańca – znak Krwawych Piór
        fc = hx(hat_col) if hat_col else (150, 30, 28, 255)
        for k in range(4):
            b.line(hx_ - 1 + k * 0.4, hy - hr + 0.5, hx_ - 4 + k, hy - hr - 4 - (k % 2), mix(fc, (20, 10, 10, 255), 0.25 * (k % 2)))
        b.line(hx_ - 2, hy - hr + 1, hx_ + 2, hy - hr + 0.5, (210, 180, 90, 255))
    elif hat == 'helm':
        hc = P(hat_col or '#6a6a72', 4, 0.35)
        b.part(b.E(hx_, hy - 1.2, hr + 0.4, hr * 0.75) & b.P([(0, 0), (b.w, 0), (b.w, hy - 0.2), (0, hy - 0.2)]), hc, R=1.5)
        b.line(hx_ - 3, hy - hr - 1, hx_ + 1, hy - hr - 2, (190, 150, 60, 255))
    elif hat == 'hood':
        hc = P(hat_col or '#4a3a2a', 4, 0.35)
        b.part(b.E(hx_ - 0.5, hy - 0.8, hr + 0.8, hr + 0.4) & ~b.E(hx_ + 1.6, hy + 0.6, 2.4, 2.4), hc, R=1.5)
    elif hat == 'bandana':
        hc = hx(hat_col or '#a03a20')
        b.line(hx_ - 3, hy - 2, hx_ + 2, hy - 3, hc); b.line(hx_ - 3, hy - 1, hx_ + 2, hy - 2, mul(hc, 0.8))
        b.px(hx_ - 4, hy - 1, hc); b.px(hx_ - 5, hy, mul(hc, 0.8))
    # bliższa ręka + broń
    if weapon == 'bow':   # łuk na plecach, kołczan ze strzałami o czerwonych lotkach, ręka na wodzach
        b.line(x - 4, y - torso_h - 2, x + 1, y + 1, (120, 80, 40, 255))
        b.line(x - 3, y - torso_h - 3, x - 5, y - torso_h, (150, 100, 50, 255))
        b.part(b.C([(x + 1, y - torso_h + 1.5), (x + 3, y - torso_h + 4), (x + 5, y - torso_h + 4.5)], [1.0, 0.9, 0.8]), sk, R=1)
        b.part(b.P([(x - 3.5, y - torso_h + 1), (x - 2, y - torso_h + 1), (x - 1.5, y - 1), (x - 3, y - 1)]), P('#5a3a22', 3, 0.3), R=1)
        for k in range(3):
            b.px(x - 3.5 + k, y - torso_h - (k % 2), (170, 30, 30, 255))
    elif weapon == 'bow_front':   # łuk napięty przed sobą
        b.part(b.C([(x + 1, y - torso_h + 1.5), (x + 4, y - torso_h + 1.5), (x + 6, y - torso_h + 1)], [1.0, 0.9, 0.8]), sk, R=1)
        wx, wy = x + 7, y - torso_h + 1
        for k in range(-6, 7):
            b.px(wx + int(round(2.4 * math.cos(k / 6 * 1.35))) - 1, wy + k, (110, 70, 36, 255))
        b.line(wx - 2, wy - 6, x + 1, wy, (230, 220, 190, 200)); b.line(x + 1, wy, wx - 2, wy + 6, (230, 220, 190, 200))
        b.line(x + 1, wy, wx + 3, wy, (150, 120, 80, 255))
    elif weapon in ('spear', 'lance'):
        b.part(b.C([(x + 1, y - torso_h + 1.5), (x + 3, y - torso_h + 4), (x + 5, y - torso_h + 4)], [1.0, 0.9, 0.8]), sk, R=1)
        sx, sy = x + 5, y - torso_h + 4
        if weapon == 'lance':
            b.line(sx - 6, sy + 2, sx + 9, sy - 3, (150, 110, 60, 255))
            b.line(sx + 9, sy - 3, sx + 12, sy - 4, (200, 205, 215, 255))
        else:
            b.line(sx - 1, sy + 4, sx + 3, sy - 12, (130, 90, 50, 255))
            b.part(b.P([(sx + 3, sy - 12), (sx + 2.5, sy - 16), (sx + 4.5, sy - 12)]), P('#c0c4cc', 3, 0.3), R=1)
    elif weapon in ('axe', 'mace'):
        b.part(b.C([(x + 1, y - torso_h + 1.5), (x + 4, y - torso_h + 1), (x + 5, y - torso_h - 2)], [1.0, 0.9, 0.9]), sk, R=1)
        hx2, hy2 = x + 5, y - torso_h - 2
        b.line(hx2, hy2 + 3, hx2 + 1, hy2 - 6, (100, 70, 40, 255))
        if weapon == 'axe':
            b.part(b.P([(hx2 + 1, hy2 - 6), (hx2 + 5, hy2 - 7), (hx2 + 5, hy2 - 2), (hx2 + 1, hy2 - 3)]), P('#a8a8b0', 4, 0.35), R=1)
        else:
            b.part(b.E(hx2 + 1, hy2 - 6, 2.0, 2.0), P('#6a6a70', 4, 0.35), R=1.5)
            for dx, dy in ((-2, -6), (3, -6), (1, -9)):
                b.px(hx2 + 1 + dx * 0.8, hy2 + dy, (200, 200, 210, 255))
    return b


def krwawe_piora_rider():
    b = Beast(40, 48, 'krwawe_piora_rider')
    kurhaniec_draw(b, 0, 5, saddle=True)
    rider_side(b, 16, 19, '#6f9a48', '#6a4a30', 'goblin', 'bow', hat='feathers', trim='#8a2420', leg_to=(19, 26), skulls=True)
    return b.finish()


# =========================================================================== WARGUL (+ morgras na wargulu)
def wargul_draw(b, ox=0, oy=0, saddle=False):
    """Ślepy podziemny kopacz wielkości konia: czarne gęste futro, krótkie łapy z ogromnymi pazurami,
    gwiaździsty różowy nos zamiast oczu, długi nagi ogon."""
    X = lambda x: x + ox
    Y = lambda y: y + oy
    fur = P('#2a2628', 6, 0.36)
    pink = P('#c87a86', 5, 0.35)
    tailp = P('#4a4044', 5, 0.35)
    claw = P('#d8ccb0', 4, 0.3)
    # ogon
    b.part(b.C([(X(9), Y(20)), (X(4), Y(22)), (X(1), Y(26)), (X(2), Y(29))], [2.2, 1.6, 1.1, 0.8]), tailp, R=1.5)
    # dalsze łapy
    for lx in (12, 30):
        b.part(b.C([(X(lx), Y(22)), (X(lx + 1), Y(28))], [2.8, 2.2]), fur[:4], R=2)
        for k in range(3):
            b.line(X(lx + 1 + k), Y(29), X(lx + 2 + k), Y(30), claw[1])
    # tułów – masywny, nisko
    body = b.E(X(20), Y(19), 13, 8.5, -4) | b.E(X(27), Y(18), 8, 7.5)
    b.part(body, fur, R=6, tex=tex_fur(0.22, 5), vgrad=0.1)
    # głowa (bez oczu)
    b.part(b.E(X(35), Y(20), 5.2, 4.6, 15), fur, R=3, tex=tex_fur(0.2, 6))
    # bliższe łapy z wielkimi pazurami
    for lx, fwd in ((15, 0), (32, 1)):
        b.part(b.C([(X(lx), Y(21)), (X(lx + 1), Y(27)), (X(lx + 2), Y(28))], [3.2, 2.6, 2.4]), fur[1:], R=2.5, tex=tex_fur(0.2, lx))
        for k in range(3):
            b.part(b.C([(X(lx + k * 1.4), Y(29)), (X(lx + 1.5 + k * 1.4 + fwd), Y(31)), (X(lx + 2.5 + k * 1.4 + fwd), Y(31.5))], [0.8, 0.7, 0.5]), claw, R=1)
    # kły
    b.line(X(37), Y(23), X(39), Y(26), claw[3]); b.line(X(38), Y(23), X(40), Y(25), claw[2])
    # gwiaździsty nos: wachlarz różowych wypustek
    cx, cy = X(41), Y(20)
    for k in range(11):
        a = -math.pi * 0.85 + k * (math.pi * 1.7 / 10)
        ex, ey = cx + math.cos(a) * 3.6, cy + math.sin(a) * 3.6
        b.part(b.C([(cx, cy), (ex, ey)], [0.9, 0.7]), pink, R=1, edge=False)
    b.part(b.E(cx, cy, 1.5, 1.5), pink[1:], R=1)
    b.px(cx, cy, (110, 40, 50, 255))
    if saddle:
        sd = P('#5a4030', 5, 0.35)
        b.part(b.P([(X(16), Y(10)), (X(28), Y(9.5)), (X(29), Y(15)), (X(26), Y(19)), (X(17), Y(19))]), sd, R=2)
        b.line(X(18), Y(19), X(26), Y(19), (120, 110, 100, 255))
        for x in (X(17), X(22), X(27)):
            b.px(x, Y(14), (170, 160, 140, 255))  # nity
    return b


def wargul():
    b = Beast(46, 34, 'wargul')
    wargul_draw(b, 0, 1)
    return b.finish()


MORG = dict(skin='#80848a', dark='#55585e', tattoo='#3e4148')


def morgras_draw(b, x, y, chief=False, weapon='axe'):
    """Morgras (3/4, twarzą w prawo): masywny, szaroskóry, małpia postura, spiralne tatuaże, hełm z grzebieniem,
    ogon zakończony kostną buławą. (x, y) – środek stóp."""
    sk = P(MORG['skin'], 6, 0.46)
    lea = P('#5a4632', 5, 0.35)
    brass = P('#a8823a', 4, 0.35)
    # ogon z buławą (za postacią)
    tail = [(x - 2, y - 10), (x - 6, y - 7), (x - 9, y - 9), (x - 10, y - 14)]
    b.part(b.C(tail, [1.8, 1.4, 1.1, 0.9]), sk[:5], R=1.5)
    knob = P('#6a6c70', 5, 0.35)
    if chief:   # trzy buławy
        for dx, dy in ((-10, -16), (-12.5, -13), (-7.5, -13.5)):
            b.part(b.E(x + dx, y + dy, 2.2, 2.0), knob, R=1.5)
            b.px(x + dx, y + dy - 2, knob[4])
    else:
        b.part(b.E(x - 10, y - 16, 2.6, 2.4), knob, R=2)
        for dx, dy in ((-1, -3), (2, -1), (-3, 0)):
            b.px(x - 10 + dx, y - 16 + dy, knob[4])
    # dalsza noga i ręka
    b.part(b.C([(x - 1, y - 9), (x - 3, y - 4), (x - 2, y)], [2.4, 2.0, 2.0]), sk[:4], R=1.5)
    b.part(b.C([(x - 3, y - 20), (x - 5, y - 13), (x - 3, y - 8)], [2.3, 1.9, 2.0]), sk[:4], R=1.5)
    # tułów – szeroki, pochylony
    tor = b.E(x + 0.5, y - 16, 6.2, 7.0, 12)
    b.part(tor, sk, R=4, vgrad=0.1)
    # przepaska z futra/skóry
    b.part(b.P([(x - 5, y - 11), (x + 5, y - 11), (x + 6, y - 6), (x + 2, y - 5), (x - 1, y - 6), (x - 5, y - 6)]), lea, R=2, tex=tex_fur(0.25, 3))
    b.line(x - 5, y - 11, x + 5, y - 11, brass[1])
    # bliższa noga – krótka, pałąkowata
    b.part(b.C([(x + 2, y - 8), (x + 4, y - 4), (x + 3, y)], [2.6, 2.2, 2.1]), sk, R=1.8)
    b.part(b.E(x + 4, y - 4, 1.5, 1.3), brass, R=1)   # nakolannik
    b.part(b.C([(x + 1.5, y), (x + 6, y)], 1.1), sk[:4], R=1)
    b.part(b.C([(x - 3.5, y), (x + 0.5, y)], 1.0), sk[:3], R=1)
    # napierśnik (okrągły, mosiężny) + pasy
    b.line(x - 4, y - 21, x + 4, y - 12, (70, 50, 30, 255))
    b.part(b.E(x + 1.5, y - 17, 2.4, 2.4), brass, R=2)
    b.px(x + 1.5, y - 17, brass[0])
    # spiralne tatuaże
    for (tx, ty) in ((x - 3, y - 15), (x + 4, y - 20)):
        for k in range(5):
            a = k * 1.4
            b.px(tx + math.cos(a) * (k * 0.35), ty + math.sin(a) * (k * 0.35), hx(MORG['tattoo']))
    # głowa – nisko osadzona, ciężkie łuki brwiowe, wysunięta szczęka z kłami
    hx_, hy = x + 4.5, y - 23.5
    b.part(b.E(hx_, hy, 3.6, 3.4), sk, R=2.2)
    b.part(b.E(hx_ + 2.2, hy + 1.8, 2.3, 1.7), sk[1:], R=1.2)
    b.line(hx_ - 0.5, hy - 0.6, hx_ + 3.4, hy - 0.6, sk[0])
    b.px(hx_ + 2, hy + 0.4, (236, 196, 70, 255)); b.px(hx_ + 3, hy + 0.4, (30, 20, 10, 255))
    b.px(hx_ + 3.4, hy + 2.4, (40, 30, 30, 255)); b.px(hx_ + 3.6, hy + 1.6, (236, 230, 205, 255))
    # hełm z grzebieniem
    hm_ = P('#7a6440' if not chief else '#7a7a82', 4, 0.4)
    b.part(b.E(hx_ - 0.4, hy - 1.8, 3.8, 2.4) & b.P([(0, 0), (b.w, 0), (b.w, hy - 1.0), (0, hy - 1.0)]), hm_, R=1.5)
    crest = P('#8a5a2a' if not chief else '#a82424', 4, 0.4)
    b.part(b.P([(hx_ - 3.5, hy - 3), (hx_ - 2.5, hy - 6), (hx_ + 1.5, hy - 6.5), (hx_ + 2.5, hy - 3.5)]), crest, R=1.2, tex=tex_fur(0.3, 9))
    # bliższa ręka (długa, prawie do kolan) + broń
    b.part(b.C([(x + 3, y - 21), (x + 6, y - 15), (x + 7, y - 11)], [2.5, 2.1, 2.2]), sk, R=1.8)
    b.part(b.E(x + 5.5, y - 15.5, 1.6, 1.4), brass, R=1)
    gx, gy = x + 7, y - 11
    if weapon == 'axe':
        b.line(gx - 3, gy + 1, gx + 4, gy - 9, (96, 66, 40, 255)); b.line(gx - 2, gy + 1, gx + 5, gy - 9, (70, 48, 30, 255))
        b.part(b.P([(gx + 3, gy - 8), (gx + 8, gy - 12), (gx + 9, gy - 6), (gx + 5, gy - 5)]), P('#9aa0a8', 4, 0.35), R=1.5)
    elif weapon == 'hammer':
        b.line(gx - 2, gy + 2, gx + 3, gy - 10, (80, 60, 40, 255)); b.line(gx - 1, gy + 2, gx + 4, gy - 10, (60, 44, 30, 255))
        b.part(b.P([(gx + 0, gy - 13), (gx + 7, gy - 11), (gx + 6, gy - 7), (gx - 1, gy - 9)]), P('#5a5a62', 4, 0.35), R=1.5)
    elif weapon == 'sword':   # morgraski miecz: drewno z obsydianowymi zębami
        b.part(b.C([(gx, gy), (gx + 4, gy - 12)], [1.4, 1.6]), P('#5a3e26', 4, 0.3), R=1)
        for k in range(6):
            b.px(gx + 0.7 * k + 2.2, gy - 2 * k - 1, (40, 36, 48, 255)); b.px(gx + 0.7 * k - 0.2, gy - 2 * k - 2, (60, 56, 70, 255))
    b.part(b.E(gx, gy, 1.5, 1.4), sk, R=1)
    return b


def morgras():
    b = Beast(32, 34, 'morgras')
    morgras_draw(b, 16, 32, weapon='axe')
    return b.finish()


def morgras_chieftain():
    b = Beast(34, 36, 'morgras_chieftain')
    morgras_draw(b, 17, 34, chief=True, weapon='hammer')
    return b.finish()


def morgras_rider():
    b = Beast(46, 46, 'morgras_rider')
    wargul_draw(b, 0, 13, saddle=True)
    # morgras siedzący okrakiem (górna połowa + noga przy boku)
    sk = P(MORG['skin'], 6, 0.46)
    x, y = 22, 24
    b.part(b.C([(x - 3, y - 1), (x - 8, y - 2), (x - 11, y - 5), (x - 11, y - 8)], [1.6, 1.3, 1.1, 0.9]), sk[:5], R=1.5)
    b.part(b.E(x - 11, y - 9.5, 2.3, 2.1), P('#6a6c70', 5, 0.35), R=1.5)
    b.part(b.C([(x - 1, y - 9), (x - 3, y - 4)], [2.0, 1.8]), sk[:4], R=1.5)
    b.part(b.E(x, y - 10, 5.0, 6.0, 15), sk, R=3.5)
    b.part(b.C([(x, y - 1), (x + 4, y + 1), (x + 4, y + 6)], [2.4, 2.1, 2.0]), sk, R=1.8)
    b.part(b.C([(x + 3, y + 6), (x + 7, y + 6.5)], 1.0), sk[:4], R=1)
    b.part(b.E(x + 1.5, y - 11, 2.2, 2.2), P('#a8823a', 4, 0.35), R=1.5)
    hx_, hy = x + 4, y - 17
    b.part(b.E(hx_, hy, 3.1, 3.0), sk, R=2)
    b.part(b.E(hx_ + 2, hy + 1.5, 1.9, 1.5), sk[1:], R=1.2)
    b.line(hx_ - 0.5, hy - 0.8, hx_ + 3, hy - 0.8, sk[0])
    b.px(hx_ + 2, hy, (230, 190, 70, 255))
    b.part(b.E(hx_ - 0.3, hy - 1.5, 3.4, 2.3) & b.P([(0, 0), (b.w, 0), (b.w, hy - 0.8), (0, hy - 0.8)]), P('#7a6440', 4, 0.4), R=1.5)
    b.part(b.P([(hx_ - 3.2, hy - 2.8), (hx_ - 2.3, hy - 5.6), (hx_ + 1.4, hy - 6), (hx_ + 2.3, hy - 3.2)]), P('#8a5a2a', 4, 0.4), R=1.2, tex=tex_fur(0.3, 9))
    # ręka z buzdyganem z kolcami
    b.part(b.C([(x + 2, y - 13), (x + 6, y - 10), (x + 8, y - 12)], [2.2, 1.9, 1.8]), sk, R=1.6)
    b.line(x + 8, y - 10, x + 10, y - 20, (90, 64, 40, 255))
    b.part(b.E(x + 10.5, y - 21, 2.2, 2.2), P('#5a5a62', 4, 0.35), R=1.5)
    for dx, dy in ((0, -3), (3, -1), (-2, -2), (2, 2)):
        b.px(x + 10.5 + dx, y - 21 + dy, (200, 200, 210, 255))
    return b.finish()


# =========================================================================== PAJĄK / SKORPION (+ jeźdźcy)
def spider_draw(b, ox=0, oy=0, col='#2e2628', mark='#8a2020', eyes=(230, 40, 40, 255), many_eyes=False, saddle=False, s=1.0):
    X = lambda x: ox + x * s
    Y = lambda y: oy + y * s
    bodyp = P(col, 6, 0.4)
    legp = P(col, 5, 0.42)
    # nogi dalsze (ciemniejsze) – kolana wysoko nad tułowiem
    far = [((18, 18), (12, 8), (5, 24)), ((20, 18), (17, 6), (13, 25)), ((22, 18), (26, 7), (31, 25)), ((24, 18), (32, 9), (38, 24))]
    near = [((17, 20), (9, 11), (2, 27)), ((20, 20), (14, 9), (9, 28)), ((22, 20), (27, 9), (29, 28)), ((25, 20), (35, 12), (39, 27))]
    for (a, k, f) in far:
        b.part(b.C([(X(a[0]), Y(a[1])), (X(k[0]), Y(k[1])), (X(f[0]), Y(f[1]))], [1.3 * s, 1.1 * s, 0.6 * s]), legp[:3], R=1, edge=False)
    # odwłok
    abd = b.E(X(11), Y(17), 8.5 * s, 7 * s, 10)
    b.part(abd, bodyp, R=5, tex=tex_fur(0.08, 2))
    if mark:   # czerwony wzór na odwłoku
        mk = hx(mark)
        for k in range(4):
            b.px(X(9 + k), Y(12 + k * 0.5), mk); b.px(X(9 + k), Y(13 + k * 0.5), mul(mk, 0.7))
        b.px(X(7), Y(18), mk); b.px(X(8), Y(19), mk); b.px(X(6), Y(19), mul(mk, 0.7))
    # głowotułów
    b.part(b.E(X(22), Y(19), 5.2 * s, 4.2 * s), bodyp, R=3)
    # oczy
    if many_eyes:
        for (ex, ey) in ((24, 16), (26, 17), (22, 17), (25, 19), (27, 19), (20, 16)):
            b.px(X(ex), Y(ey), eyes)
    else:
        for (ex, ey) in ((25, 17), (26, 18), (24, 18)):
            b.px(X(ex), Y(ey), eyes)
        b.px(X(26), Y(17), (255, 200, 200, 255))
    # szczękoczułki
    b.part(b.C([(X(26), Y(21)), (X(28), Y(24)), (X(27.5), Y(25.5))], [1.1 * s, 0.9 * s, 0.6 * s]), legp[1:], R=1)
    b.part(b.C([(X(24), Y(22)), (X(25.5), Y(25)), (X(25), Y(26))], [1.0 * s, 0.8 * s, 0.6 * s]), legp[:4], R=1)
    # nogi bliższe
    for (a, k, f) in near:
        b.part(b.C([(X(a[0]), Y(a[1])), (X(k[0]), Y(k[1])), (X(f[0]), Y(f[1]))], [1.5 * s, 1.2 * s, 0.7 * s]), legp, R=1.2)
        b.px(X(k[0]), Y(k[1]) - 1, legp[4])
    if saddle:
        sd = P('#6a4a2a', 5, 0.35)
        b.part(b.P([(X(7), Y(9)), (X(17), Y(10)), (X(18), Y(14)), (X(8), Y(14))]), sd, R=2)
        b.line(X(9), Y(14), X(16), Y(14), (180, 150, 80, 255))
    return b


def giant_spider():
    b = Beast(40, 32, 'giant_spider')
    spider_draw(b, 0, 2)
    return b.finish()


def biala_pani():
    b = Beast(44, 36, 'biala_pani')
    spider_draw(b, 1, 3, col='#e2dfd8', mark=None, eyes=(210, 30, 40, 255), many_eyes=True, s=1.05)
    # dziesiątki oczu na odwłoku
    for (ex, ey) in ((10, 14), (14, 16), (8, 19), (12, 20), (16, 13), (6, 16)):
        b.px(ex + 1, ey + 3, (200, 30, 40, 255))
    return b.finish()


def scorpion_draw(b, ox=0, oy=0, col='#9a6634', saddle=False):
    X = lambda x: ox + x
    Y = lambda y: oy + y
    sh = P(col, 6, 0.4)
    dk = P(mul(hx(col), 0.55), 4, 0.3)
    # nogi dalsze
    for lx in (11, 15, 19, 23):
        b.part(b.C([(X(lx), Y(26)), (X(lx - 3), Y(22.5)), (X(lx - 5), Y(30))], [1.0, 0.9, 0.5]), dk, R=1, edge=False)
    # ogon – gęsto zachodzące segmenty łukiem nad grzbietem
    path = [(9, 25), (5, 22), (3.5, 17), (4.5, 12), (8, 8), (12.5, 6.5), (16, 8)]
    pts = []
    for i in range(len(path) - 1):
        (x0, y0), (x1, y1) = path[i], path[i + 1]
        L = math.hypot(x1 - x0, y1 - y0)
        n = max(1, int(L / 2.4))
        for k in range(n):
            t = k / n
            pts.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))
    for i, (sx, sy) in enumerate(pts):
        r = 3.1 - 1.2 * i / len(pts)
        b.part(b.E(X(sx), Y(sy), r, r), sh, R=2)
    # bańka jadowa i zakrzywione żądło
    b.part(b.E(X(17), Y(9.5), 2.6, 2.2, 30), sh[1:], R=1.5)
    b.part(b.C([(X(18.5), Y(11)), (X(20), Y(13)), (X(19.5), Y(15))], [1.1, 0.8, 0.4]), P('#2e2016', 4, 0.35), R=1)
    b.px(X(19), Y(15), (240, 225, 170, 255))
    # tułów segmentowany, płaski
    body = b.E(X(19), Y(25), 11, 4.3, -3)
    b.part(body, sh, R=3, tex=tex_plates(1, 4, 9), vgrad=0.08)
    # szczypce: uniesione ramię + „dłoń” + dwa palce z przerwą
    for (bx, by, k, up) in ((28, 23, 0, 0), (29, 26, 1, 3)):
        b.part(b.C([(X(bx), Y(by)), (X(bx + 2.5), Y(by - 5 + up)), (X(bx + 5.5), Y(by - 6.5 + up))], [1.5, 1.3, 1.3]), sh[k:], R=1.2)
        hx0, hy0 = bx + 8, by - 7 + up
        b.part(b.E(X(hx0), Y(hy0), 3.0, 2.5, -10), sh[k:], R=1.8)
        b.part(b.P([(X(hx0 + 1), Y(hy0 - 2.4)), (X(hx0 + 6.5), Y(hy0 - 2.6)), (X(hx0 + 5), Y(hy0 - 1.2)), (X(hx0 + 2), Y(hy0 - 0.6))]), sh[k:], R=1)
        b.part(b.P([(X(hx0 + 1.5), Y(hy0 + 0.8)), (X(hx0 + 5.5), Y(hy0 + 0.6)), (X(hx0 + 2), Y(hy0 + 2.2))]), sh[k:], R=1)
    # oczy
    b.px(X(28), Y(21), (20, 10, 10, 255)); b.px(X(27), Y(21), (200, 60, 40, 255))
    # nogi bliższe
    for lx in (12, 16, 20, 24):
        b.part(b.C([(X(lx), Y(27)), (X(lx - 2), Y(24.5)), (X(lx - 4), Y(32))], [1.1, 1.0, 0.6]), sh, R=1)
    if saddle:
        sd = P('#4a3828', 5, 0.35)
        b.part(b.P([(X(13), Y(19)), (X(24), Y(19.5)), (X(24), Y(23)), (X(13), Y(23))]), sd, R=1.5)
        b.line(X(14), Y(23), X(23), Y(23), (160, 130, 70, 255))
    return b


def giant_scorpion():
    b = Beast(44, 34, 'giant_scorpion')
    scorpion_draw(b, 1, 1)
    return b.finish()


def spider_rider():
    # Ten sam pająk i to samo ułożenie nóg co u zwykłego olbrzymiego pająka.
    mount = Canvas(42, 44)
    mount.paste(giant_spider(), 1, 10)
    rider = Canvas(42, 44)
    leather = ramp(hx('#826044'), 5, 0.45)
    skin = ramp(hx('#bb8a63'), 5, 0.36)
    cloth = ramp(hx('#934e3b'), 5, 0.4)
    iron = ramp(hx('#85817a'), 4, 0.42)
    # Siodło i wodze zachowują skalę wierzchowca.
    tack = Canvas(42, 44)
    tack.poly([(13, 22), (21, 22), (24, 25), (21, 28), (14, 28), (12, 25)], leather[1])
    tack.line(13, 23, 22, 23, leather[4])
    tack.line(26, 20, 30, 27, leather[2])
    tack.line(30, 27, 29, 29, leather[2])
    tack.outline(k=0.31)
    mount.paste(tack, 0, 0)
    # Dalsza noga.
    rider.poly([(19, 24), (23, 24), (26, 26), (24, 30), (22, 30), (23, 27)], leather[0])
    # Pochylony tułów i udo biegnące od siodła ku zgiętemu kolanu.
    rider.poly([(14, 16), (17, 13), (22, 15), (24, 19), (21, 22), (20, 26),
                (15, 26), (13, 23)], leather[2])
    rider.poly([(14, 16), (17, 14), (20, 15), (19, 18), (15, 21)], leather[4])
    rider.line(14, 23, 20, 23, leather[0])
    rider.poly([(16, 24), (20, 23), (24, 26), (23, 29), (20, 33), (17, 33),
                (19, 30), (20, 27), (16, 27)], cloth[1])
    rider.line(17, 25, 21, 26, cloth[3]); rider.px(22, 27, cloth[4])
    rider.line(22, 28, 20, 31, cloth[2]); rider.line(23, 28, 22, 30, leather[0])
    rider.poly([(19, 30), (22, 31), (20, 33), (21, 34), (17, 34), (17, 33)], leather[0])
    rider.line(19, 31, 18, 33, leather[2]); rider.hline(19, 21, 33, iron[2])
    # Wyciągnięte przedramię kończy się na wodzach, a bark przy szyi.
    rider.poly([(19, 16), (22, 16), (24, 19), (27, 18), (28, 19), (27, 21),
                (23, 22), (20, 20)], skin[2])
    rider.line(23, 19, 26, 19, skin[4])
    rider.px(27, 19, leather[0])
    # Głowa w profilu, włosy związane z tyłu i opaska Murahina.
    rider.poly([(16, 8), (19, 6), (22, 7), (23, 9), (23, 11), (25, 12),
                (23, 13), (22, 15), (18, 15), (16, 12)], skin[3])
    rider.poly([(15, 9), (17, 6), (21, 6), (23, 8), (19, 9), (18, 12),
                (16, 14), (15, 12), (13, 14), (12, 12)], leather[0])
    rider.line(16, 9, 22, 8, cloth[4])
    rider.line(21, 13, 23, 13, skin[1])
    # Łuk przy siodle, odsunięty od sylwetki jeźdźca.
    rider.line(12, 11, 10, 14, leather[4])
    rider.line(10, 14, 10, 19, leather[3])
    rider.line(10, 19, 13, 23, leather[3])
    rider.line(12, 11, 13, 23, hx('#b5a17a'))
    # Zmniejsz samą postać o ok. 12%, zachowując położenie bioder w siodle.
    image = rider.image()
    left, top, right, bottom = image.getbbox()
    scale = 0.88
    width, height = round((right - left) * scale), round((bottom - top) * scale)
    smaller = Canvas(width, height)
    smaller.a = np.array(image.crop((left, top, right, bottom)).resize((width, height), Image.Resampling.NEAREST))
    positioned = Canvas(42, 44)
    positioned.paste(smaller, 18 + round((left - 18) * scale), 24 + round((top - 24) * scale))
    positioned.px(22, 12, leather[0])  # Oko w profilu, rysowane po pomniejszeniu postaci.
    positioned.outline(k=0.31)
    mount.paste(positioned, 0, 0)
    return mount


def scorpion_rider():
    b = Beast(46, 46, 'scorpion_rider')
    scorpion_draw(b, 1, 13, saddle=True)
    rider_side(b, 19, 34, '#a87050', '#4a4a52', 'human', 'spear', hat='helm', hat_col='#5a5a64', leg_to=(21, 39), trim='#a03a20')
    return b.finish()


# =========================================================================== TROLLE
TROLLS = {
    'forest_troll': dict(skin='#626848', moss='#646f3f', hair='#45472e', tree=True, tusks=False, belly=False),
    'mountain_troll': dict(skin='#78838a', moss=None, hair=None, tree=False, tusks=True, belly=False, snow=True),
    'cave_troll': dict(skin='#a0998c', moss=None, hair=None, tree=False, tusks=False, belly=True),
    'plague_troll': dict(skin='#5b5957', moss=None, hair=None, tree=False, tusks=False, belly=False, plague=True),
    'plague_troll_boss': dict(skin='#52484d', moss=None, hair=None, tree=False, tusks=False, belly=True, plague=True, big=True),
}


def troll(name):
    t = TROLLS[name]
    W, H = (40, 46) if t.get('big') else (36, 44)
    b = Beast(W, H, name)
    ox = 2 if t.get('big') else 0
    oy = H - 44
    X = lambda x: x + ox
    Y = lambda y: y + oy
    sk = P(t['skin'], 6, 0.42)
    tex = tex_warts(0.035, 3)
    # dalsza noga + ręka
    b.part(b.C([(X(13), Y(30)), (X(10), Y(36)), (X(12), Y(42))], [3.2, 2.6, 2.4]), sk[:4], R=2)
    b.part(b.C([(X(12), Y(42)), (X(16), Y(42.5))], 1.4), sk[:3], R=1)
    b.part(b.C([(X(17), Y(15)), (X(22), Y(23)), (X(26), Y(29)), (X(28), Y(34))], [3.8, 3.0, 2.0, 2.2]), sk[:4], R=2.4)
    # tułów – zgarbiony, pochylony do przodu
    body = b.E(X(15), Y(20), 9.2, 11.5, 32)
    if t.get('belly'):
        body |= b.E(X(16), Y(27), 8, 6.5)
    b.part(body, sk, R=6, tex=tex, vgrad=0.1)
    if t.get('plague'):   # narośla i dodatkowa kończyna
        for gx, gy, r in ((10, 13, 2.8), (7, 20, 1.8), (15, 10, 2.5)):
            b.part(b.E(X(gx), Y(gy), r, r), P('#795444', 5, 0.4), R=1.8)
            b.px(X(gx), Y(gy - 1), '#a47b54')
        b.part(b.C([(X(9), Y(20)), (X(4), Y(24)), (X(3), Y(29))], [1.3, 1.0, 0.8]), sk[:4], R=1)
        if t.get('big'):
            for x, y, ex in ((9, 13, 5), (13, 11, 11), (17, 10, 19)):
                b.part(b.P([(X(x - 2), Y(y)), (X(ex), Y(y - 6)), (X(x + 3), Y(y + 1))]), sk[1:], R=1.8)
            b.part(b.C([(X(11), Y(21)), (X(7), Y(28)), (X(3), Y(35))], [2.2, 1.5, 0.9]), sk[:4], R=1.5)
    if t.get('moss'):
        mp = P(t['moss'], 5, 0.4)
        moss = b.E(X(12), Y(14), 6, 4.5, 20) | b.E(X(8), Y(20), 3, 5) | b.E(X(17), Y(12), 3.5, 2.5)
        b.part(moss & b.E(X(15), Y(22), 9.5, 12, 28), mp, R=3, tex=tex_fur(0.3, 4))
        for k in range(6):   # zwisające pnącza
            sx = X(7 + k * 2); sy = Y(18 + (k % 3) * 2)
            b.line(sx, sy, sx - 0.4, sy + 3 + k % 2, mp[1])
    if t.get('tree'):   # drzewko wyrastające z grzbietu
        b.part(b.C([(X(13), Y(13)), (X(11), Y(9)), (X(9), Y(3))], [1.3, 0.9, 0.5]), P('#584938', 4, 0.38), R=1.1)
        tp = P('#3e6a30', 5, 0.4)
        for cx, cy, rx in ((9, 8, 3.6), (9, 5.5, 3.0), (9, 3, 2.0)):
            b.part(b.P([(X(cx - rx), Y(cy + 1.5)), (X(cx), Y(cy - 2.2)), (X(cx + rx), Y(cy + 1.5))]), tp, R=1.5)
        b.px(X(8), Y(3), tp[4]); b.px(X(7), Y(7), tp[4])
        leaf = P('#708c44', 5, 0.4)
        b.part(b.E(X(16), Y(9), 2.4, 1.8, -25), leaf, R=1.4)
        b.part(b.E(X(8), Y(15), 2.4, 1.8, 20), leaf, R=1.4)
        b.line(X(8), Y(16), X(6), Y(20), leaf[2])
    if t.get('snow'):
        frost = P('#a3b5ba', 5, 0.38)
        for x, y, w in ((8, 15, 5), (12, 10, 5), (17, 8, 6)):
            b.part(b.P([(X(x), Y(y + 4)), (X(x + 1), Y(y + 1)), (X(x + 3), Y(y)),
                        (X(x + w), Y(y + 3)), (X(x + 2), Y(y + 5))]), frost, R=2.4)
    if name == 'cave_troll':
        b.part(b.E(X(19), Y(25), 6.5, 5, -15), P('#beb19c', 5, 0.35), R=3.4)
        for x, y in ((13, 13), (9, 17), (11, 20), (17, 17)):
            b.line(X(x), Y(y), X(x + 2), Y(y + 1), sk[2])
    # bliższa noga – krótka, ugięta
    b.part(b.C([(X(16), Y(31)), (X(20), Y(36)), (X(18), Y(42))], [3.6, 2.8, 2.6]), sk, R=2.2, tex=tex)
    b.part(b.C([(X(17), Y(42.5)), (X(23), Y(42.5))], 1.5), sk[:4], R=1)
    # głowa – nisko, wysunięta do przodu
    hx_, hy = X(25), Y(14 if t.get('belly') else 12)
    b.part(b.E(hx_, hy, 5.0, 4.0, 10), sk, R=2.9)
    # ucho (spiczaste, do tyłu)
    b.part(b.P([(hx_ - 2, hy - 1), (hx_ - 6, hy - 4), (hx_ - 2.5, hy + 1.5)]), sk[1:], R=1)
    # wielki zwisający nos
    b.part(b.C([(hx_ + 2, hy - 0.6), (hx_ + 5, hy + 1.3), (hx_ + 4, hy + 2.4)], [1.5, 1.5, 1.2]), sk[1:], R=1.3)
    # oko, brew, paszcza
    b.line(hx_, hy - 1.5, hx_ + 3, hy - 1, sk[0])
    b.px(hx_ + 2, hy - 0.5, (250, 210, 80, 255) if not t.get('plague') else (200, 240, 90, 255))
    b.line(hx_ + 1, hy + 2.6, hx_ + 3.5, hy + 2.4, (40, 20, 20, 255))
    if t.get('tusks'):
        b.line(hx_ + 3, hy + 4, hx_ + 4, hy + 1, '#e0d3b5')
    if t.get('plague'):   # długi język
        b.part(b.E(hx_ + 2, hy + 3.8, 3.2, 2.3, 20), P('#321f26', 4, 0.35), R=1.5)
        b.part(b.C([(hx_ + 3, hy + 4), (hx_ + 5, hy + 8), (hx_ + 4, hy + 12)], [1.0, 0.9, 0.5]), P('#9c535a', 4, 0.35), R=1)
        for k in range(3):
            b.px(hx_ + 1.5 + k, hy + 3, (230, 220, 190, 255))
    if t.get('hair'):
        hp = P(t['hair'], 4, 0.35)
        b.part(b.C([(hx_ - 2, hy - 3), (hx_ - 5, hy - 1), (hx_ - 6, hy + 3)], [1.4, 1.2, 0.8]), hp, R=1)
        if t.get('moss'):   # broda z mchu
            b.part(b.C([(hx_ + 1, hy + 3), (hx_ + 1, hy + 7)], [1.6, 0.8]), P(t['moss'], 4, 0.35), R=1, tex=tex_fur(0.3, 2))
    # bliższa ręka – długa, do ziemi, wielka dłoń z pazurami
    fist_x = 29 if t.get('snow') else 14 if name == 'cave_troll' else 27
    b.part(b.C([(X(13), Y(15)), (X(10), Y(23)), (X(fist_x - 4), Y(32)), (X(fist_x), Y(39))],
               [4.3, 3.2, 2.4, 2.9]), sk, R=3, tex=tex)
    b.part(b.E(X(fist_x), Y(40), 3.7 if t.get('big') else 3, 2.4), sk[1:], R=2)
    claw = (220, 212, 190, 255) if not t.get('plague') else (150, 150, 110, 255)
    for k in range(3):
        b.line(X(fist_x - 2 + k * 1.5), Y(41), X(fist_x - 1 + k * 1.5), Y(42.5), claw)
    return b.finish()


def ancient_forest_troll():
    """Prastary troll leśny (boss Festiwalu Łowieckiego): ta sama sylwetka co troll leśny, ale ok. 1,35× większa,
    z grzywą mchu, kilkoma świerczkami i suchym konarem na grzbiecie oraz długą, omszałą brodą (wg „stary troll leśny” z wiki)."""
    S = 1.35
    W, H = 54, 64
    b = Beast(W, H, 'ancient_forest_troll')
    ox, oy = 1.0, H - 44 * S
    X = lambda x: ox + x * S
    Y = lambda y: oy + y * S
    r = lambda v: v * S
    sk = P('#56604c', 6, 0.42)
    tex = tex_warts(0.04, 5)
    mp = P('#76863a', 5, 0.45)
    # dalsza noga + ręka
    b.part(b.C([(X(13), Y(30)), (X(10), Y(36)), (X(12), Y(42))], [r(3.2), r(2.6), r(2.4)]), sk[:4], R=2.5)
    b.part(b.C([(X(12), Y(42)), (X(16), Y(42.5))], r(1.4)), sk[:3], R=1.2)
    b.part(b.C([(X(17), Y(15)), (X(22), Y(23)), (X(26), Y(29)), (X(28), Y(34))], [r(3.8), r(3.0), r(2.0), r(2.2)]), sk[:4], R=3)
    # tułów – mocno zgarbiony
    b.part(b.E(X(15), Y(20), r(9.4), r(11.8), 32), sk, R=7.5, tex=tex, vgrad=0.1)
    # suchy konar i świerczki wyrastające z grzbietu (rysowane przed grzywą, żeby mech zakrył ich nasady)
    bark = P('#6a5a46', 4, 0.38)
    b.part(b.C([(X(17), Y(10)), (X(19.5), Y(5)), (X(22), Y(1.5))], [r(0.9), r(0.7), r(0.4)]), bark, R=1)
    b.line(X(19.5), Y(5), X(21.5), Y(4.6), bark[2])
    b.line(X(20.6), Y(3.2), X(19.4), Y(1.0), bark[2])
    tp = P('#36602c', 5, 0.42)
    for bx, by, hgt, wd in ((6.5, 13, 7.5, 2.6), (10.5, 10.5, 11, 3.2), (14.5, 10, 6.5, 2.3)):
        b.part(b.C([(X(bx), Y(by)), (X(bx), Y(by - hgt))], [r(0.6), r(0.35)]), P('#584938', 4, 0.38), R=1)
        for k in range(3):   # trzy piętra gałęzi, od dołu
            cy = by - hgt * (0.3 + 0.27 * k)
            rx = wd * (1 - 0.28 * k)
            b.part(b.P([(X(bx - rx), Y(cy + 1.4)), (X(bx), Y(cy - 2.4)), (X(bx + rx), Y(cy + 1.4))]), tp, R=1.6)
        b.px(X(bx), Y(by - hgt) - 1, tp[4])
    # grzywa z mchu na karku, barkach i grzbiecie
    mane = b.E(X(12), Y(14), r(7), r(5), 20) | b.E(X(8), Y(20), r(3.6), r(6.5)) | b.E(X(17.5), Y(12.5), r(4.2), r(3)) | b.E(X(21), Y(15), r(2.6), r(2.4))
    b.part(mane & (b.E(X(15), Y(21), r(10.4), r(12.8), 28) | b.E(X(21), Y(14), r(3), r(3))), mp, R=3.5, tex=tex_fur(0.35, 7))
    for k in range(9):   # zwisające pasma mchu i pnącza
        sx = X(5.5 + k * 1.6); sy = Y(18 + (k % 3) * 2.2)
        b.line(sx, sy, sx - 0.5, sy + 4 + (k % 3), mp[1 + k % 2])
    fungi = P('#b89a6a', 4, 0.35)
    for fx_, fy_ in ((9, 16), (11, 18.5)):   # huby na boku
        b.part(b.E(X(fx_), Y(fy_), r(1.5), r(0.7)), fungi, R=1)
    # bliższa noga – krótka, ugięta
    b.part(b.C([(X(16), Y(31)), (X(20), Y(36)), (X(18), Y(42))], [r(3.6), r(2.8), r(2.6)]), sk, R=2.8, tex=tex)
    b.part(b.C([(X(17), Y(42.5)), (X(23), Y(42.5))], r(1.5)), sk[:4], R=1.2)
    b.line(X(17), Y(37), X(16.5), Y(40), mp[1])
    # głowa – nisko, wysunięta do przodu
    hx_, hy = X(25), Y(12)
    b.part(b.E(hx_, hy, r(5.0), r(4.0), 10), sk, R=3.6)
    b.part(b.P([(hx_ - r(2), hy - r(1)), (hx_ - r(6.5), hy - r(4.5)), (hx_ - r(2.5), hy + r(1.5))]), sk[1:], R=1.2)
    b.part(b.C([(hx_ + r(2), hy - r(0.6)), (hx_ + r(5.2), hy + r(1.4)), (hx_ + r(4.2), hy + r(2.6))], [r(1.5), r(1.5), r(1.2)]), sk[1:], R=1.6)
    b.line(hx_, hy - r(1.6), hx_ + r(3), hy - r(1.1), sk[0])
    b.px(hx_ + r(2), hy - r(0.5), (232, 214, 120, 255))
    b.line(hx_ + r(1), hy + r(2.6), hx_ + r(3.5), hy + r(2.4), (40, 20, 20, 255))
    hp = P('#4a4a30', 4, 0.35)
    b.part(b.C([(hx_ - r(2), hy - r(3.2)), (hx_ - r(5.5), hy - r(1)), (hx_ - r(6.5), hy + r(3.5))], [r(1.6), r(1.3), r(0.9)]), hp, R=1.2)
    # długa broda z mchu – do połowy piersi
    b.part(b.C([(hx_ + r(1.5), hy + r(2.8)), (hx_ + r(0.8), hy + r(7)), (hx_ + r(0.2), hy + r(12))], [r(2.3), r(1.8), r(0.8)]), mp, R=1.4, tex=tex_fur(0.35, 3))
    for k in range(4):
        bx0 = hx_ - r(1) + k * 1.4
        b.line(bx0, hy + r(6), bx0 - 0.6, hy + r(10.5) + (k % 2) * 2, mp[1 + k % 3])
    # bliższa ręka – długa, do ziemi, wielka dłoń z pazurami, oplątana mchem
    fist_x = 27
    b.part(b.C([(X(13), Y(15)), (X(10), Y(23)), (X(fist_x - 4), Y(32)), (X(fist_x), Y(39))], [r(4.4), r(3.2), r(2.4), r(2.9)]), sk, R=3.6, tex=tex)
    b.part(b.E(X(fist_x), Y(40), r(3.3), r(2.4)), sk[1:], R=2.4)
    for k in range(3):
        b.line(X(fist_x - 2 + k * 1.5), Y(41), X(fist_x - 1 + k * 1.5), Y(42.6), (220, 212, 190, 255))
    b.part(b.E(X(11.5), Y(21), r(2.6), r(1.6), 60), mp, R=1.4, tex=tex_fur(0.3, 11))
    for k in range(3):
        b.line(X(12 + k), Y(22), X(11.6 + k), Y(26 + k), mp[2])
    return b.finish()


def forest_troll(): return troll('forest_troll')
def mountain_troll(): return troll('mountain_troll')
def cave_troll(): return troll('cave_troll')
def plague_troll(): return troll('plague_troll')
def plague_troll_boss(): return troll('plague_troll_boss')


# =========================================================================== BIES
def bies():
    """Zdeformowany humanoid o wydłużonych kończynach i szponach, z kolcami na głowie (widok z boku)."""
    b = Beast(34, 42, 'bies')
    sk = P('#3a3236', 6, 0.42)
    dk = P('#2a2226', 5, 0.35)
    # dalsza noga (wygięta jak u zwierzęcia) i ręka
    b.part(b.C([(13, 25), (9, 31), (13, 35), (11, 41)], [2.2, 1.7, 1.4, 1.2]), dk, R=1.5)
    b.part(b.C([(17, 15), (21, 22), (24, 27)], [1.6, 1.3, 1.1]), dk, R=1)
    for k in range(3):
        b.line(24 + k, 27, 26 + k, 31, (150, 140, 130, 255))
    # tułów – chudy, żebra
    tor = b.E(15, 19, 4.5, 8, 30)
    b.part(tor, sk, R=3, vgrad=0.1)
    for k in range(3):
        b.line(13 + k, 17 + k * 2, 17 + k, 16 + k * 2, sk[1])
    # bliższa noga
    b.part(b.C([(15, 25), (19, 30), (16, 35), (18, 41)], [2.4, 1.9, 1.5, 1.3]), sk, R=1.6)
    b.part(b.C([(17, 41), (22, 41.5)], 0.9), sk[:3], R=1)
    # głowa – wysunięta, z rzędem kolców do tyłu, paszcza
    hx_, hy = 22, 9
    b.part(b.E(hx_, hy, 3.6, 3.2, 15), sk, R=2.2)
    for k, (sx, sy, ex, ey) in enumerate(((20, 7, 15, 2), (21, 6, 18, 0), (19, 9, 13, 6), (23, 6, 22, 1), (19, 11, 14, 10))):
        b.part(b.C([(sx, sy), (ex, ey)], [1.0, 0.3]), sk[1:], R=1, edge=False)
    b.part(b.P([(hx_ + 2, hy), (hx_ + 7, hy + 2), (hx_ + 6, hy + 4), (hx_ + 1.5, hy + 3)]), sk[1:], R=1)
    b.line(hx_ + 2, hy + 2.3, hx_ + 6, hy + 2.8, (90, 20, 24, 255))
    for k in range(3):
        b.px(hx_ + 3 + k, hy + 2, (230, 220, 200, 255))
    b.px(hx_ + 1, hy - 0.5, (255, 60, 40, 255)); b.px(hx_ + 2, hy - 0.5, (255, 150, 90, 255))
    # bliższa ręka – bardzo długa, szpony
    b.part(b.C([(17, 14), (23, 20), (27, 26), (29, 30)], [1.9, 1.6, 1.4, 1.2]), sk, R=1.3)
    claw = P('#c8bca8', 3, 0.3)
    for k in range(4):
        b.line(28 + k, 31, 30 + k * 1.2, 35 + (k % 2), claw[1 + (k % 2)])
    return b.finish()


# =========================================================================== małe stworzenia
def blyskolot():
    """Nadrzewny płaz szybujący na błonach między kończynami; świecące plamki."""
    b = Beast(32, 26, 'blyskolot')
    gp = P('#3e8a4a', 6, 0.42)
    mem = P('#5ab060', 4, 0.35)
    # błony (półprzezroczyste) między łapami
    b.part(b.P([(9, 12), (1, 6), (3, 13), (1, 19), (10, 16)]), mem, R=2, alpha=200)
    b.part(b.P([(22, 12), (31, 6), (29, 13), (31, 19), (21, 16)]), mem, R=2, alpha=200)
    for (x0, y0, x1, y1) in ((9, 12, 1, 6), (10, 16, 1, 19), (22, 12, 31, 6), (21, 16, 31, 19)):
        b.part(b.C([(x0, y0), (x1, y1)], [1.1, 0.7]), gp[1:], R=1)
    # ciało i głowa
    b.part(b.E(16, 14, 6, 5.5), gp, R=3.5)
    b.part(b.E(16, 9, 4.6, 3.6), gp, R=2.5)
    for (ex, ey) in ((13, 7), (19, 7)):
        b.part(b.E(ex, ey, 1.8, 1.8), P('#c8b040', 4, 0.35), R=1)
        b.px(ex, ey, (20, 20, 10, 255))
    b.line(14, 11, 18, 11, gp[1])
    # świecące plamki
    for (sx, sy) in ((13, 14), (18, 15), (16, 17), (5, 11), (26, 11), (6, 16), (25, 16), (15, 12), (19, 13)):
        b.px(sx, sy, (210, 255, 150, 255))
    return b.finish()


def czerwiec_swarm():
    """Rój czerwców – czerwone chrząszcze z ciemnymi plamkami."""
    b = Beast(32, 28, 'czerwiec_swarm')
    rp = P('#a8301e', 6, 0.42)
    for (cx, cy, s) in ((10, 20, 1.0), (23, 22, 0.85), (18, 11, 0.7)):
        for k in range(3):   # nóżki
            b.line(cx - 3 * s + k * 3 * s, cy + 2 * s, cx - 4 * s + k * 3 * s, cy + 4 * s, (40, 20, 16, 255))
        b.part(b.E(cx, cy, 5.5 * s, 3.6 * s, -5), rp, R=2.5)
        b.line(cx - 4 * s, cy - 0.5, cx + 4 * s, cy - 1, rp[1])
        for (dx, dy) in ((-2, 0.5), (1, -1.5), (2.5, 1)):
            b.px(cx + dx * s, cy + dy * s, (50, 20, 16, 255))
        hx_ = cx + 5.6 * s
        b.part(b.E(hx_, cy + 0.5, 1.8 * s, 1.6 * s), P('#2a1814', 4, 0.35), R=1)
        b.line(hx_ + 1, cy - 0.5, hx_ + 3 * s, cy - 3 * s, (40, 20, 16, 255))
    return b.finish()


def thought_thief(pose=None):
    """Złodziej Myśli – fioletowy kot o skrzydłach nietoperza, wielkich uszach i świecących oczach."""
    b = Beast(34, 32, 'thought_thief')
    fur = P('#524071', 5, 0.48)
    wing = P('#74527f', 5, 0.46)
    lift, spread, trail = pose or (0, 1, 0)
    with rotated_part(b.c, (11, 24), 10 * trail):
        b.part(b.C([(11, 24), (6, 22), (4, 17), (6, 12)], [2.1, 1.6, 1.3, 0.9]), fur, R=1.7)
        b.part(b.P([(4, 15), (2, 10), (4, 5), (6, 10), (8, 7), (9, 10), (7, 14)]), fur, R=1.6)
    with rotated_part(b.c, (19, 17), 48 * lift - 5 * trail - (22 if pose else 0), spread):
        b.part(b.P([(14, 19), (11, 8), (10, 4), (16, 8), (18, 13), (22, 17)]), wing[:4], R=1.6)
    b.part(b.E(15, 23, 7.1, 5.2, -24), fur, R=3.5)
    b.part(b.C([(12, 25), (15, 28), (17, 28)], [2.3, 1.4, 0.8]), fur, R=1.5)
    with rotated_part(b.c, (21, 19), 49 * lift + (8 if pose else 0), spread):
        b.part(b.P([(22, 18), (19, 15), (9, 17), (5, 21), (10, 20), (9, 25), (15, 23),
                    (15, 28), (20, 25), (23, 22)]), wing, R=2.2)
        b.line(20, 18, 7, 20, wing[2]); b.line(20, 18, 11, 24, wing[1]); b.line(21, 19, 16, 26, wing[1])
    b.part(b.P([(20, 13), (19, 6), (23, 8), (25, 12), (27, 5), (29, 8), (28, 13),
                (30, 16), (28, 19), (23, 19), (20, 17)]), fur, R=2.8)
    b.line(22, 11, 20, 8, wing[2]); b.line(27, 11, 28, 7, wing[3])
    b.line(26, 17, 29, 17, wing[3]); b.px(30, 16, '#211c31')
    b.px(23, 14, '#d6a9dd'); b.px(27, 14, '#efd0ef'); b.px(27, 15, fur[0])
    return b.finish()


def peszak():
    """Mały rudy futrzak o ogromnych uszach i oczach i puszystym, zakręconym ogonie (przynosi pecha)."""
    b = Beast(30, 28, 'peszak')
    fur = P('#b85a26', 6, 0.42)
    # ogon
    b.part(b.C([(9, 22), (3, 20), (2, 14), (6, 12), (8, 15)], [2.2, 2.8, 2.8, 2.2, 1.4]), fur, R=2.5, tex=tex_fur(0.25, 7))
    # tułów
    b.part(b.E(14, 20, 5.5, 5.5), fur, R=3.5, tex=tex_fur(0.15, 3))
    b.part(b.E(16, 22, 2.8, 3.2), P('#e8b880', 4, 0.35), R=2)
    b.part(b.C([(15, 24), (18, 26), (20, 26)], [1.4, 1.2, 1.0]), fur[1:], R=1)
    b.part(b.C([(12, 24), (12, 26.5), (14, 26.5)], [1.6, 1.3, 1.0]), fur[:5], R=1)
    # głowa z ogromnymi uszami i oczami
    hx_, hy = 19, 12
    b.part(b.P([(hx_ - 3, hy - 2), (hx_ - 8, hy - 9), (hx_ - 1, hy - 4)]), fur[1:], R=1.5)
    b.part(b.P([(hx_ + 1, hy - 3), (hx_ + 6, hy - 10), (hx_ + 4, hy - 1)]), fur, R=1.5)
    b.px(hx_ + 4, hy - 6, (240, 170, 150, 255)); b.px(hx_ - 5, hy - 5, (220, 150, 130, 255))
    b.part(b.E(hx_, hy, 4.6, 4.0), fur, R=2.8, tex=tex_fur(0.1, 4))
    for ex in (hx_ - 1.5, hx_ + 2.2):
        b.part(b.E(ex, hy, 1.9, 1.9), P('#f0a020', 4, 0.35), R=1, edge=False)
        b.px(ex, hy, (20, 10, 6, 255)); b.px(ex - 0.6, hy - 0.8, (255, 255, 230, 255))
    b.px(hx_ + 1, hy + 2.5, (60, 30, 20, 255))
    return b.finish()


# =========================================================================== PTAKI
def rogodziob(pose=None, great=False):
    c = Canvas(46, 42)
    feather = tuple(map(hx, ('#201d2a', '#2c3044', '#3e465d', '#536079', '#687e96', '#93a5b0')))
    rust = tuple(map(hx, ('#30212b', '#4d2832', '#6f3434', '#9e4f3f', '#c37550')))
    horn = tuple(map(hx, ('#362a28', '#60453a', '#826144', '#a98456', '#ccb286', '#e8cfa0')))
    if great:
        # Wielki Sęp: pióra czarne jak sadza, popielate pokrywy skrzydeł, stary, ciemniejszy róg.
        feather = tuple(map(hx, ('#120f10', '#1c1718', '#2a2324', '#3a3230', '#4c4340', '#6a605a')))
        rust = tuple(map(hx, ('#3a3430', '#5a524a', '#7d7468', '#a59b8a', '#c9bfae')))
        horn = tuple(map(hx, ('#2b2220', '#4f3c36', '#6e5440', '#8f714f', '#ae9572', '#c9b48f')))
    lift, spread, trail = pose or (0, 1, 0)
    # Dalsza noga i długi, łuskowaty ogon.
    if pose:
        c.poly([(24, 25), (28, 25), (27, 30), (24, 33), (21, 32), (23, 31)], horn[0])
        c.line(22, 32, 25, 31, horn[2])
    else:
        c.poly([(24, 24), (28, 25), (27, 31), (29, 36), (32, 37), (31, 39),
                (27, 39), (25, 37), (25, 33), (23, 30)], horn[0])
        c.hline(28, 31, 38, horn[2])
    with rotated_part(c, (19, 26), 9 * trail):
        c.poly([(19, 24), (22, 28), (16, 30), (10, 34), (4, 37), (2, 37),
                (7, 33), (10, 29), (14, 26)], feather[2])
        c.line(6, 34, 14, 29, feather[4])
    # W oddali widoczny tylko węższy, uniesiony zarys skrzydła.
    with rotated_part(c, (24, 18), 53 * lift - 5 * trail - (37 if pose else 0), spread):
        c.poly([(24, 20), (21, 17), (17, 10), (17, 4), (20, 6), (23, 11),
                (23, 7), (26, 11), (28, 16)], feather[1])
        c.line(18, 6, 22, 13, feather[3])
    c.poly([(13, 25), (16, 19), (21, 16), (25, 16), (29, 13), (30, 10),
            (34, 9), (36, 13), (33, 17), (32, 21), (29, 26), (26, 29),
            (20, 30), (15, 28)], feather[3])
    c.poly([(15, 25), (18, 24), (22, 25), (25, 24), (28, 22), (29, 25),
            (26, 28), (20, 29), (16, 27)], feather[1])
    c.poly([(26, 25), (29, 20), (30, 16), (33, 13), (35, 14), (32, 19),
            (32, 23), (29, 26)], horn[2])
    c.poly([(30, 18), (32, 15), (34, 14), (32, 18), (31, 22), (29, 23)], horn[3])
    c.line(30, 19, 31, 17, horn[4]); c.line(28, 23, 29, 22, horn[1])
    c.line(28, 16, 30, 13, feather[4]); c.px(30, 12, feather[5])
    if pose:
        c.poly([(19, 27), (24, 26), (24, 30), (21, 32), (21, 34),
                (17, 35), (16, 33), (19, 32), (18, 30)], feather[2])
        c.line(21, 31, 19, 33, horn[3]); c.hline(16, 19, 34, horn[2])
        c.px(16, 35, horn[4])
    else:
        c.poly([(20, 27), (25, 26), (25, 30), (22, 33), (22, 37), (24, 39),
                (23, 40), (18, 40), (19, 37), (19, 34), (18, 31)], feather[2])
        c.line(22, 32, 20, 35, horn[3]); c.hline(18, 22, 39, horn[2]); c.px(24, 39, horn[4])
    # Duże skrzydło o rozdzielonych, ciemnych lotkach i rdzawych pokrywach.
    with rotated_part(c, (24, 20), 55 * lift - (10 if pose else 0), spread):
        c.poly([(25, 19), (19, 15), (12, 13), (7, 12), (2, 13), (7, 14), (10, 16),
                (3, 17), (8, 18), (13, 18), (6, 21), (10, 22), (16, 20), (10, 25),
                (14, 25), (20, 22), (17, 26), (22, 25), (26, 22)], feather[1])
        c.poly([(23, 20), (19, 17), (14, 15), (8, 14), (13, 16), (10, 17),
                (15, 17), (12, 20), (18, 19), (16, 23), (20, 21), (22, 22)], feather[4])
        c.line(19, 17, 13, 15, feather[2]); c.line(18, 19, 12, 19, feather[2])
        c.poly([(24, 19), (22, 17), (17, 15), (13, 15), (16, 17), (15, 18),
                (19, 18), (18, 20), (22, 21)], rust[3])
        c.line(17, 16, 21, 18, rust[4]); c.px(20, 20, rust[2])
        c.line(9, 21, 14, 19, feather[2]); c.line(13, 24, 19, 21, feather[3])
    if great:
        # Kryza jasnych piór u nasady łysej szyi.
        c.poly([(28, 17), (29, 13), (31, 11), (33, 13), (34, 16), (32, 19), (29, 20)], rust[4])
        c.line(29, 16, 32, 14, rust[2]); c.line(30, 19, 33, 16, rust[3])
    # Wysoki róg wyrasta z czoła, nad okiem i hakowatym dziobem.
    c.poly([(32, 11), (32, 7), (35, 6), (36, 9), (40, 9), (41, 12),
            (38, 15), (34, 15), (31, 14)], hx('#9c4639') if great else feather[4])
    if great:
        c.line(33, 13, 37, 14, hx('#7a3029')); c.line(34, 8, 36, 10, hx('#c06655'))
    c.poly([(33, 9), (32, 4), (33, 1), (36, 3), (38, 5), (39, 9), (36, 10)], horn[2])
    c.poly([(33, 5), (33, 2), (35, 3), (37, 6), (37, 8), (35, 7)], horn[4])
    c.poly([(38, 10), (41, 9), (44, 11), (44, 14), (42, 16), (42, 13),
            (38, 13), (37, 12)], horn[3])
    c.line(38, 10, 41, 10, horn[4]); c.line(38, 13, 42, 13, horn[1]); c.px(43, 14, horn[2])
    c.hline(35, 37, 11, feather[0]); c.px(36, 11, hx('#ff7a2e' if great else '#f4bc61'))
    if great:
        # Złota obrączka na rogu – dar goblinów – i wykruszony czubek.
        c.line(32, 6, 38, 6, hx('#c8962e')); c.px(34, 6, hx('#f6d870')); c.px(37, 6, hx('#8a6420'))
        c.px(33, 1, (0, 0, 0, 0)); c.px(34, 2, horn[1])
    c.outline(k=0.34)
    return c


def great_vulture(pose=None):
    return rogodziob(pose, great=True)


def lisciopior(pose=None):
    c = Canvas(36, 34)
    leaf = ramp(hx('#66814c'), 6, 0.48)
    gold = ramp(hx('#a89349'), 5, 0.44)
    wood = ramp(hx('#8d7651'), 5, 0.42)
    lift, spread, trail = pose or (0, 1, 0)
    # Dalsze skrzydło jest wzniesione. Pomiędzy lotkami widać osobne wcięcia.
    with rotated_part(c, (20, 18), 55 * lift - 4 * trail - (34 if pose else 0), spread):
        c.poly([(20, 20), (15, 15), (13, 10), (14, 5), (17, 2), (18, 7),
                (20, 4), (21, 9), (23, 8), (23, 14)], leaf[1])
        c.poly([(16, 11), (16, 6), (17, 3), (18, 8), (20, 7), (20, 11), (18, 14)], leaf[3])
    # Ogon ze zwężających się liści, nogi widoczne poniżej piersi.
    with rotated_part(c, (16, 23), 10 * trail + (5 if pose else 0)):
        c.poly([(17, 21), (18, 24), (14, 27), (9, 29), (5, 32), (6, 29),
                (11, 25), (6, 26), (3, 28), (4, 25), (10, 23)], leaf[2])
        c.line(5, 26, 14, 23, leaf[4]); c.line(8, 29, 14, 25, gold[3])
    c.line(21, 23, 20, 28, wood[1]); c.line(20, 28, 22, 29, wood[2])
    c.line(24, 23, 24, 27, wood[3]); c.line(24, 27, 27, 27, wood[3])
    c.px(27, 28, wood[4]); c.px(22, 30, wood[2])
    c.poly([(12, 22), (15, 17), (19, 16), (23, 13), (26, 14), (27, 19),
            (25, 23), (21, 25), (17, 25)], leaf[3])
    c.poly([(23, 15), (26, 15), (26, 19), (24, 22), (21, 23), (22, 19)], gold[3])
    c.line(24, 18, 23, 21, gold[4]); c.px(21, 23, gold[2])
    # Bliższe skrzydło, z długimi i krótkimi lotkami w kształcie liści.
    with rotated_part(c, (20, 18), 47 * lift - (33 if pose else 0), spread):
        c.poly([(21, 19), (16, 16), (9, 11), (3, 4), (3, 8), (7, 14), (2, 12),
                (5, 17), (10, 19), (5, 19), (8, 22), (13, 23), (17, 22)], leaf[1])
        c.poly([(18, 19), (13, 16), (8, 12), (4, 6), (9, 9), (13, 13), (18, 15), (21, 18)], leaf[4])
        c.poly([(15, 21), (10, 19), (6, 15), (10, 16), (14, 17), (18, 20)], leaf[3])
        c.poly([(12, 22), (8, 20), (13, 20), (17, 21)], leaf[4])
        c.line(8, 11, 16, 16, leaf[5]); c.line(8, 16, 14, 19, leaf[4])
    # Gałązkowy czub, wyraźny profil i haczykowaty dziób.
    c.line(25, 11, 23, 4, wood[2]); c.line(23, 4, 21, 3, gold[4])
    c.line(24, 8, 26, 5, gold[4]); c.line(26, 5, 26, 3, gold[3])
    c.poly([(22, 13), (24, 9), (27, 8), (30, 10), (30, 13), (28, 16),
            (25, 17), (22, 15)], gold[3])
    c.poly([(24, 11), (26, 9), (28, 9), (29, 11), (26, 13)], gold[4])
    c.poly([(29, 10), (32, 11), (34, 13), (33, 15), (32, 14), (31, 13), (28, 13)], wood[3])
    c.line(30, 11, 32, 12, wood[4]); c.px(28, 11, leaf[0])
    c.outline(k=0.33)
    return c


# =========================================================================== duże zwierzęta
def bear():
    """Niedźwiedź brunatny z wysokim kłębem, ciężkimi łapami i jasnym pyskiem."""
    c = Canvas(32, 32)
    ink, deep, shadow, brown, warm, light, tip = map(hx, (
        '#211815', '#30201b', '#493024', '#65432e', '#875939', '#a9784d', '#c29361',
    ))
    # Dalsze łapy pod brzuchem i mały, schowany ogon.
    c.poly([(9, 21), (15, 22), (14, 25), (16, 27), (16, 28), (11, 28), (10, 26)], deep)
    c.poly([(22, 20), (25, 20), (25, 25), (28, 27), (27, 28), (23, 28), (21, 26)], deep)
    c.hline(12, 15, 27, shadow); c.hline(24, 27, 27, shadow)
    c.poly([(4, 15), (2, 16), (2, 19), (5, 19), (6, 16)], shadow)
    # Szeroka pierś, zaokrąglony zad i wypukły kłąb.
    c.poly([(3, 16), (5, 13), (8, 11), (12, 11), (15, 9), (19, 9),
            (22, 11), (24, 14), (24, 20), (22, 23), (17, 25), (11, 24),
            (7, 25), (4, 22), (3, 19)], brown)
    c.poly([(4, 17), (6, 14), (9, 12), (13, 12), (16, 10), (19, 10),
            (22, 12), (20, 15), (18, 14), (16, 16), (13, 15), (12, 17),
            (10, 16), (8, 18), (6, 18), (5, 20)], warm)
    c.poly([(6, 15), (9, 13), (13, 13), (16, 11), (19, 11), (21, 12),
            (18, 12), (17, 13), (14, 13), (13, 14), (10, 14), (8, 16)], light)
    c.poly([(5, 20), (8, 21), (11, 21), (13, 20), (15, 21), (17, 20),
            (19, 19), (23, 19), (22, 23), (17, 24), (11, 24), (7, 24)], shadow)
    # Bliższe łapy zachodzą na brzuch i mają szerokie pazury.
    c.poly([(6, 19), (9, 18), (12, 19), (12, 22), (9, 26), (10, 27),
            (12, 28), (12, 29), (6, 29), (5, 27), (6, 24)], brown)
    c.poly([(6, 24), (8, 23), (9, 22), (9, 26), (8, 27), (11, 28), (11, 29),
            (6, 29), (5, 27)], shadow)
    c.px(7, 28, brown); c.hline(9, 11, 28, warm)
    c.poly([(17, 15), (19, 13), (23, 14), (25, 17), (24, 20), (22, 23),
            (21, 27), (24, 28), (24, 29), (18, 29), (17, 27), (18, 23),
            (16, 20)], brown)
    c.poly([(17, 17), (19, 14), (22, 15), (21, 18), (19, 18), (19, 20),
            (17, 19)], warm)
    c.poly([(21, 21), (23, 19), (24, 20), (22, 23), (21, 27), (24, 28),
            (24, 29), (18, 29), (17, 27), (19, 26)], shadow)
    c.hline(20, 23, 28, warm); c.px(23, 29, light); c.px(11, 29, light)
    # Zaokrąglone uszy, brew, jasna kufa i ciemny nos.
    c.poly([(25, 14), (25, 11), (27, 11), (28, 12), (27, 15)], shadow)
    c.poly([(19, 15), (21, 12), (25, 12), (27, 14), (28, 16), (30, 17),
            (30, 20), (28, 21), (25, 21), (22, 19), (20, 20)], brown)
    c.poly([(20, 15), (22, 13), (25, 13), (27, 15), (26, 16), (23, 16),
            (22, 18), (21, 17)], warm)
    c.poly([(25, 17), (27, 16), (29, 17), (30, 18), (30, 19), (28, 20),
            (25, 20), (24, 19)], light)
    c.hline(26, 28, 17, tip); c.line(26, 20, 29, 19, shadow)
    c.px(30, 17, deep); c.px(30, 18, ink); c.px(29, 17, brown)
    c.px(26, 15, ink); c.px(25, 14, light)
    c.poly([(20, 14), (19, 12), (19, 11), (20, 10), (22, 10), (23, 11),
            (22, 14)], shadow)
    c.px(20, 11, light); c.px(21, 11, warm); c.px(21, 12, deep)
    c.px(15, 14, light); c.px(14, 17, warm); c.px(9, 18, warm); c.px(7, 20, warm)
    c.outline(ink)
    return c


def wrzatnik():
    """Wrzątnik – masywny, guzowaty roślinożerca z bagien; z gruczołów na karku bucha para."""
    b = Beast(42, 34, 'wrzatnik')
    sk = P('#6a6050', 6, 0.42)
    glow = P('#d08a30', 4, 0.4)
    for lx in (12, 29):
        b.part(b.C([(lx, 22), (lx, 30)], [3.0, 2.6]), sk[:4], R=2)
    b.part(b.C([(7, 18), (3, 21), (2, 24)], [1.8, 1.2, 0.8]), sk[:5], R=1)
    body = b.E(19, 18, 13, 9, -3)
    b.part(body, sk, R=7, tex=chain(tex_warts(0.22, 2), tex_spots(-1, 0.06, 5, 2)), vgrad=0.12)
    # pomarańczowy, rozżarzony wór na piersi
    b.part(b.E(30, 23, 4.0, 4.0), glow, R=2.5)
    b.px(30, 22, (255, 220, 140, 255))
    for lx in (15, 27):
        b.part(b.C([(lx, 23), (lx + 0.5, 31)], [3.2, 2.8]), sk, R=2.2, tex=tex_warts(0.15, lx))
        b.line(lx - 2, 32, lx + 2.5, 32, sk[0])
    # głowa – tępa, jak u tapira
    b.part(b.E(35, 17, 5.5, 4.6, 12), sk, R=3, tex=tex_warts(0.18, 6))
    b.part(b.C([(38, 18), (41, 20), (41, 22)], [2.2, 1.8, 1.2]), sk[1:], R=1.5)
    b.px(35, 15, (30, 20, 10, 255)); b.px(34, 15, (200, 120, 40, 255))
    # gruczoły i para
    for (gx, gy) in ((24, 10), (28, 10), (20, 10)):
        b.part(b.E(gx, gy, 1.6, 1.3), glow[1:], R=1)
    for k, (sx, sy) in enumerate(((24, 6), (28, 4), (20, 5), (26, 1))):
        b.part(b.E(sx, sy, 2.2 - k * 0.2, 1.6), [(230, 230, 225, 120), (245, 245, 240, 140), (255, 255, 255, 150)], R=1.5, edge=False, alpha=140)
    return b.finish()


def tarczogrzbiet():
    """Tarczogrzbiet – chodzi na tylnych łapach jak kangur, grzbiet pokrywa złocisty pancerz z płyt."""
    b = Beast(34, 34, 'tarczogrzbiet')
    skin = P('#c89a7a', 6, 0.4)
    shell = P('#c07a3a', 6, 0.42)
    b.part(b.C([(9, 22), (4, 26), (2, 31)], [2.4, 1.6, 0.8]), skin, R=1.5, tex=tex_plates(2, 3, 2))
    b.part(b.C([(13, 24), (11, 29), (13, 32)], [2.6, 2.0, 1.4]), skin[:4], R=1.5)
    b.part(b.E(15, 20, 7, 6.5, -25), skin, R=4)
    # pancerz z zachodzących płyt
    sh = b.E(14, 17, 8.2, 7.5, -25) & ~b.E(19, 22, 5, 5)
    b.part(sh, shell, R=4, tex=tex_plates(4, 4, 3))
    b.part(b.C([(18, 25), (20, 30), (18, 33)], [2.8, 2.0, 1.5]), skin, R=1.8)
    b.part(b.C([(18, 33), (23, 33.5)], 1.0), skin[:4], R=1)
    # przednie łapki
    b.part(b.C([(21, 20), (24, 23), (24, 25)], [1.2, 1.0, 0.8]), skin, R=1)
    # głowa – wydłużony pysk jak u pancernika
    b.part(b.E(23, 13, 3.4, 3.0, -15), skin, R=2)
    b.part(b.P([(24, 10), (29, 12), (30, 14), (25, 15)]), skin[1:], R=1.5)
    b.part(b.P([(20, 10), (21, 6), (23, 10)]), skin[1:], R=1)
    b.px(24, 12, (30, 20, 10, 255))
    b.part(b.E(21, 11, 3.2, 2.0, -20), shell[1:], R=1.5)
    return b.finish()


def mammoth():
    b = Beast(46, 42, 'mammoth')
    fur = P('#6a5444', 6, 0.42)
    tusk = P('#e8e0cc', 4, 0.3)
    for lx in (12, 29):
        b.part(b.C([(lx, 28), (lx, 38)], [3.4, 3.0]), fur[:4], R=2, tex=tex_fur(0.3, lx))
    b.part(b.C([(7, 22), (4, 27)], [1.2, 0.8]), fur[:4], R=1)
    body = b.E(20, 21, 14, 11, -4) | b.E(28, 14, 8, 7)
    b.part(body, fur, R=8, tex=tex_fur(0.3, 2), vgrad=0.12)
    # zwisające futro
    for x in range(8, 34, 2):
        b.line(x, 29 + (x % 4 == 0), x - 1, 32 + (x % 3), fur[1])
    for lx in (16, 26):
        b.part(b.C([(lx, 28), (lx, 39)], [3.8, 3.4]), fur, R=2.5, tex=tex_fur(0.3, lx + 1))
        b.line(lx - 3, 40, lx + 3, 40, fur[0])
    # głowa z kopułą i trąbą
    b.part(b.E(35, 15, 6.2, 7.5), fur, R=4, tex=tex_fur(0.25, 5))
    b.part(b.C([(38, 19), (40, 26), (39, 32), (41, 35)], [2.6, 2.2, 1.7, 1.3]), fur[1:], R=1.5, tex=tex_fur(0.2, 6))
    # potężne, zakrzywione ciosy
    b.part(b.C([(37, 22), (40, 29), (44, 30), (45, 26)], [1.4, 1.5, 1.2, 0.8]), tusk, R=1.2)
    b.px(34, 13, (30, 20, 10, 255))
    b.part(b.E(31, 15, 2.5, 3.5), fur[:4], R=1.5)
    return b.finish()


def mammoth_rider():
    """Mamuci Jeździec – Drimhar w siodle bojowego mamuta (widok z boku, przodem w prawo).
    Mamut ten sam co dziki (ta sama skala 1,15 w grze). Olbrzym narysowany ręcznie, płaskimi kolorami
    w 1/1,15 rozmiaru, więc w grze jest wielkości Wojownika Drimharów (od siodła do czubka rogów ok. 28 px)."""
    W, H = 48, 56
    mount = Canvas(W, H)
    mount.paste(mammoth(), 1, 14)
    skin = ramp(hx('#a8c0d8'), 5, 0.36)
    coat = ramp(hx('#9c7650'), 5, 0.4)
    sleeve = ramp(hx('#6a4c32'), 5, 0.4)
    fur = ramp(hx('#e2d8c4'), 5, 0.3)
    iron = ramp(hx('#9a9aa4'), 5, 0.42)
    bone = ramp(hx('#ece2cc'), 4, 0.3)
    beard = ramp(hx('#dccfa8'), 4, 0.32)
    red = ramp(hx('#a23c26'), 5, 0.4)
    leather = ramp(hx('#5a3c24'), 5, 0.4)
    wood = ramp(hx('#8c6038'), 4, 0.35)
    gold = (214, 178, 86, 255)
    # derka i siodło (pod jeźdźcem, na grzbiecie mamuta)
    tack = Canvas(W, H)
    tack.poly([(11, 25), (29, 24), (30, 29), (27, 33), (14, 33), (11, 30)], red[2])
    tack.line(12, 26, 28, 25, red[4]); tack.line(14, 32, 27, 32, red[1])
    for x in range(14, 28, 2): tack.px(x, 33, gold)
    tack.vline(21, 34, 41, leather[1])                      # popręg
    tack.poly([(12, 21), (15, 20), (16, 25), (13, 26)], leather[2])   # tylny łęk siodła
    tack.line(13, 21, 15, 21, leather[4])
    tack.outline(k=0.33)
    mount.paste(tack, 0, 0)
    r = Canvas(W, H)
    # dalsza ręka trzyma wodze
    r.poly([(25, 18), (28, 20), (31, 22), (30, 24), (26, 22)], sleeve[1])
    r.rect(30, 22, 31, 23, skin[1])
    # noga wzdłuż boku mamuta, but
    r.poly([(17, 26), (22, 25), (25, 28), (25, 34), (22, 34), (22, 29), (17, 29)], sleeve[2])
    r.line(22, 26, 24, 28, sleeve[4])
    r.poly([(21, 34), (25, 34), (28, 36), (28, 37), (21, 37)], leather[0])
    r.line(22, 35, 26, 35, leather[2])
    # tułów: kaftan Drimhara z rzędem guzów, pas ze sprzączką
    r.poly([(15, 17), (26, 16), (28, 21), (27, 27), (15, 27), (14, 21)], coat[2])
    r.poly([(15, 17), (19, 17), (18, 26), (15, 26)], coat[1])        # cień na plecach
    r.line(26, 17, 27, 22, coat[4])
    for y in (19, 21, 23): r.px(25, y, leather[0])
    r.hline(15, 27, 25, leather[1]); r.px(24, 25, gold)
    # jasny kołnierz z mamuciego futra
    r.poly([(13, 16), (16, 14), (26, 14), (28, 16), (26, 18), (15, 18)], fur[2])
    r.hline(16, 25, 14, fur[4]); r.px(18, 17, fur[0]); r.px(22, 17, fur[0]); r.px(25, 17, fur[1])
    # głowa w profilu: niebieskoszara twarz, nos, oko, krótka broda zaplatana w warkocz
    r.rect(19, 8, 25, 14, skin[2])
    r.vline(19, 9, 14, skin[1]); r.hline(20, 25, 9, skin[3])
    r.rect(26, 11, 26, 12, skin[2]); r.px(26, 13, skin[1])            # nos
    r.px(24, 11, (20, 22, 36, 255)); r.px(23, 11, (60, 70, 96, 255)); r.hline(22, 25, 10, (70, 84, 110, 255))    # oko, brew
    r.rect(21, 13, 25, 15, beard[2]); r.hline(21, 25, 13, beard[3])
    r.rect(22, 16, 24, 18, beard[1]); r.rect(23, 19, 23, 20, beard[1]); r.px(23, 18, (120, 88, 48, 255))
    r.px(20, 12, skin[1])                                             # ucho
    # hełm z rogami
    r.poly([(18, 9), (19, 6), (22, 5), (25, 6), (26, 9)], iron[2])
    r.hline(19, 25, 6, iron[4]); r.hline(18, 26, 9, iron[0]); r.px(23, 7, iron[4])
    r.line(18, 8, 16, 6, bone[2]); r.line(16, 6, 15, 3, bone[2]); r.px(15, 2, bone[3]); r.px(17, 7, bone[1])
    r.line(25, 7, 27, 5, bone[2]); r.line(27, 5, 27, 2, bone[2]); r.px(28, 1, bone[3]); r.px(26, 6, bone[1])
    # topór oparty na barku: trzonek od dłoni ukośnie w tył, ostrze za plecami
    r.line(22, 21, 11, 11, wood[2]); r.line(22, 20, 12, 10, wood[1])
    r.poly([(9, 7), (13, 9), (12, 13), (8, 14), (7, 10)], iron[2])
    r.line(8, 9, 8, 13, iron[4]); r.px(12, 10, iron[1])
    # bliższa ręka: bark, łokieć, dłoń na trzonku
    r.poly([(15, 17), (19, 17), (19, 20), (21, 19), (22, 21), (18, 23), (15, 21)], sleeve[2])
    r.line(16, 18, 16, 21, sleeve[4])
    r.rect(21, 19, 23, 21, skin[2]); r.px(23, 19, skin[3])
    r.outline(k=0.4)
    mount.paste(r, 0, 0)
    return mount


# =========================================================================== rośliny i bagna
def zmijorosl():
    """Żmijorośl – drapieżny pąk czerwono-biały na gnieździe kolczastych pnączy."""
    b = Beast(34, 32, 'zmijorosl')
    vine = P('#4a6a2a', 5, 0.4)
    petal = P('#e8e0d8', 5, 0.35)
    red = P('#a81e22', 5, 0.42)
    for (pts, r) in (([(16, 26), (8, 24), (3, 27), (1, 22)], 1.1), ([(17, 26), (26, 23), (31, 26), (32, 20)], 1.1),
                     ([(15, 27), (9, 30), (3, 31)], 1.0), ([(18, 27), (25, 30), (31, 31)], 1.0), ([(16, 22), (10, 16), (6, 17)], 0.9)):
        b.part(b.C(pts, r), vine, R=1)
        for (x, y) in pts[1:]:
            b.px(x, y - 1, (200, 200, 150, 255))
    b.part(b.P([(9, 27), (4, 24), (10, 22), (14, 26)]), P('#4e7a34', 4, 0.4), R=1.5)
    b.part(b.P([(23, 27), (29, 24), (23, 22), (19, 26)]), P('#4e7a34', 4, 0.4), R=1.5)
    # pąk – płatki białe z czerwonym wnętrzem i żyłkami
    b.part(b.E(16, 16, 7, 9), petal, R=4)
    b.part(b.P([(16, 6), (13, 12), (12, 22), (16, 25), (20, 22), (19, 12)]), red, R=3)
    for (x0, y0, x1, y1) in ((11, 14, 13, 22), (21, 14, 19, 22), (16, 8, 16, 22)):
        b.line(x0, y0, x1, y1, red[1])
    b.part(b.P([(9, 18), (5, 22), (11, 24)]), petal[1:], R=1)
    b.part(b.P([(23, 18), (27, 22), (21, 24)]), petal[1:], R=1)
    for k in range(4):
        b.px(14 + k, 9 + k * 3, (250, 230, 230, 255))
    return b.finish()


def torfun():
    """Torfun – bagienna istota z mchu, torfu i korzeni; garbata, długoręka, z zielonymi ślepiami."""
    b = Beast(34, 42, 'torfun')
    moss = P('#646a39', 5, 0.43)
    root = P('#594a32', 5, 0.45)
    b.part(b.C([(15, 25), (12, 33), (12, 39), (8, 40)], [3.0, 2.0, 1.6, 0.9]), root[:4], R=2)
    b.part(b.C([(21, 14), (26, 23), (28, 31), (29, 35)], [2.7, 2.1, 1.5, 1.4]), root[:4], R=1.8)
    b.part(b.P([(8, 13), (13, 8), (19, 7), (24, 11), (23, 17), (20, 23), (17, 28),
                (13, 26), (10, 24), (7, 20)]), root, R=4)
    b.part(b.P([(8, 14), (11, 9), (15, 8), (18, 5), (23, 7), (27, 11), (25, 15),
                (21, 14), (19, 17), (17, 13), (13, 16), (12, 14)]), moss, R=3)
    b.part(b.C([(17, 25), (22, 32), (19, 38), (23, 40)], [3.1, 2.3, 1.7, 0.8]), root, R=2.0)
    b.part(b.C([(12, 13), (10, 19), (7, 27), (9, 34)], [3.2, 2.6, 1.7, 1.8]), root, R=2.5)
    for x, y, ex, ey in ((9, 32, 6, 38), (10, 34, 10, 38), (28, 33, 32, 38), (27, 31, 28, 37),
                         (12, 19, 13, 25), (19, 16, 17, 23), (15, 9, 15, 5)):
        b.line(x, y, ex, ey, root[2])
    b.line(10, 15, 8, 21, moss[3]); b.line(8, 21, 7, 27, moss[2])
    b.part(b.P([(19, 11), (22, 9), (26, 10), (29, 13), (28, 18), (24, 21), (20, 18), (18, 15)]), root, R=2.2)
    # Rozrzucone po całej głowie oczy, z ciemną oprawą oddzielającą je od kory.
    for x, y in ((21, 12), (24, 11), (27, 13), (19, 14), (23, 14), (26, 16), (21, 17), (24, 18)):
        b.line(x, y, x + 1, y, '#27281d')
        b.px(x, y, '#d5dc95' if (x, y) in ((23, 14), (27, 13)) else '#a3b460')
    b.line(22, 18, 23, 22, moss[2]); b.line(24, 18, 26, 21, moss[1])
    return b.finish()


def hasai():
    """Hasai – biały dwugłowy wąż górski; łuski jak szron."""
    b = Beast(34, 30, 'hasai')
    sc = P('#e4ecee', 6, 0.38)
    # zwoje
    b.part(b.E(16, 24, 12, 4.5), sc, R=3, tex=tex_scales(1))
    b.part(b.E(12, 20, 8, 3.5), sc, R=2.5, tex=tex_scales(2))
    # dwie szyje i głowy
    for (pts, hxy, flip) in (([(12, 19), (10, 13), (13, 8)], (15, 6), 1), ([(18, 20), (21, 14), (24, 10)], (26, 8), 1)):
        b.part(b.C(pts, [2.6, 2.2, 2.0]), sc, R=2, tex=tex_scales(3))
        hx_, hy = hxy
        b.part(b.E(hx_, hy, 3.2, 2.3, 10), sc, R=2)
        b.px(hx_, hy - 0.5, (60, 200, 200, 255)); b.px(hx_ + 1, hy - 0.5, (20, 40, 40, 255))
        b.line(hx_ + 2, hy + 1, hx_ + 4, hy + 2, (180, 40, 60, 255))
        b.px(hx_ + 5, hy + 1.5, (180, 40, 60, 255)); b.px(hx_ + 5, hy + 2.5, (180, 40, 60, 255))
    b.part(b.C([(27, 25), (31, 23), (33, 25)], [1.6, 1.0, 0.5]), sc, R=1)
    return b.finish()


# =========================================================================== nowe istoty z podręcznika / lore
def wywerna(pose=None):
    c = Canvas(46, 40)
    scale = tuple(map(hx, ('#222925', '#303f30', '#485841', '#637650', '#839762', '#a8b783')))
    belly = tuple(map(hx, ('#3b3428', '#655234', '#917744', '#b69a5d', '#d1b87c')))
    membrane = tuple(map(hx, ('#332525', '#493327', '#634631', '#855a37', '#ac7749', '#c39764')))
    lift, spread, trail = pose or (0, 1, 0)
    # Dalszy płat skrzydła i jego twardsza krawędź.
    with rotated_part(c, (25, 19), -46 * lift + 5 * trail + (28 if pose else 0), spread):
        c.poly([(24, 21), (24, 15), (27, 9), (30, 6), (35, 5), (39, 6), (35, 8),
                (33, 11), (32, 10), (29, 13), (29, 16), (26, 15)], membrane[1])
        c.line(25, 18, 30, 7, scale[2]); c.line(30, 7, 36, 6, membrane[3])
    # Ogon zakręca w lewo. Grzechotka jest oddzielona od łap pustą przestrzenią.
    with rotated_part(c, (18, 24), 16 * trail + (8 if pose else 0)):
        c.poly([(19, 22), (21, 26), (14, 28), (9, 29), (6, 31), (6, 34), (10, 36),
                (14, 35), (16, 33), (17, 34), (15, 37), (10, 38), (5, 37), (3, 34),
                (4, 30), (8, 27), (13, 25)], scale[2])
        c.line(6, 30, 13, 26, scale[4]); c.line(4, 34, 7, 36, scale[4])
        for x, y in ((15, 34), (16, 32), (17, 30)):
            c.ellipse(x, y, 1.5, 1.5, belly[2])
            c.px(x, y-1, belly[4])
    # Dwie tylne łapy, zgięte w stawach i rozdzielone w sylwetce.
    c.poly([(26, 23), (29, 22), (30, 25), (29, 28), (33, 30), (33, 33),
            (31, 34), (30, 32), (27, 30), (26, 27)], scale[1])
    c.line(32, 32, 34, 33, belly[2]); c.px(35, 33, belly[3])
    c.poly([(17, 23), (22, 22), (24, 26), (22, 28), (22, 30), (26, 33),
            (25, 36), (27, 37), (25, 38), (22, 37), (23, 34), (20, 32),
            (18, 29), (17, 27)], scale[3])
    c.poly([(21, 25), (24, 26), (22, 28), (22, 30), (26, 33), (25, 36),
            (23, 35), (24, 33), (20, 31), (20, 29)], scale[2])
    c.line(19, 27, 20, 30, scale[4]); c.line(23, 35, 22, 37, scale[2])
    c.hline(25, 28, 37, belly[3])
    # Tułów i szyja układają się w jedną linię pod skrzydłami.
    c.poly([(14, 24), (15, 19), (20, 17), (25, 18), (29, 16), (29, 13),
            (31, 10), (35, 10), (38, 13), (37, 17), (34, 15), (33, 15),
            (32, 19), (28, 24), (23, 27), (19, 27)], scale[2])
    c.poly([(18, 21), (23, 21), (28, 20), (31, 17), (31, 14), (33, 12), (35, 12),
            (34, 14), (32, 19), (28, 24), (23, 26), (20, 24)], belly[2])
    c.line(26, 23, 30, 20, belly[3])
    c.line(30, 17, 32, 18, belly[1]); c.line(28, 19, 29, 21, belly[1])
    # Bliższe skrzydło dzielą trzy duże płaty między palcami.
    with rotated_part(c, (23, 19), 47 * lift - (32 if pose else 0), spread):
        c.poly([(22, 23), (19, 20), (15, 17), (11, 16), (7, 19), (8, 14), (5, 12),
                (2, 14), (3, 9), (1, 6), (5, 4), (11, 3), (15, 1), (19, 6),
                (22, 12), (24, 17), (24, 20)], membrane[1])
        c.poly([(15, 3), (11, 4), (5, 6), (3, 6), (6, 8), (11, 9), (16, 13), (20, 18)], membrane[4])
        c.poly([(15, 6), (12, 9), (7, 11), (8, 14), (10, 13), (15, 14), (19, 18),
                (22, 20)], membrane[3])
        c.poly([(17, 12), (19, 16), (20, 18), (15, 15), (11, 14), (8, 14), (12, 12)], membrane[2])
        c.poly([(20, 9), (17, 6), (19, 13), (20, 16), (23, 20), (23, 16)], membrane[3])
        c.line(3, 6, 14, 2, scale[4]); c.line(14, 2, 21, 12, scale[3])
        c.line(6, 6, 12, 4, membrane[5]); c.px(15, 2, scale[5])
        c.line(21, 12, 23, 19, scale[3]); c.line(15, 5, 8, 13, membrane[2])
    # Wąski pysk i duże ucho; paszcza podkreślona ciemną linią.
    c.poly([(33, 12), (33, 8), (36, 10), (39, 11), (41, 13), (44, 14), (44, 16),
            (41, 17), (38, 17), (36, 15), (33, 15)], scale[3])
    c.line(34, 9, 35, 11, membrane[3]); c.line(36, 11, 40, 13, scale[4])
    c.line(39, 16, 43, 15, scale[0]); c.px(41, 16, belly[4])
    c.px(39, 13, hx('#d5bc78')); c.px(43, 14, scale[1]); c.px(44, 17, hx('#adc16b'))
    c.outline(k=0.33)
    return c


def pozeracz_dusz():
    """Pożeracz Dusz – smukły, blady, w kapturze; płonące oczy i dłoń z błękitnym ostrzem burzy."""
    b = Beast(32, 40, 'pozeracz_dusz')
    cloak = P('#2a2c34', 6, 0.42)
    skin = P('#b8bcc4', 5, 0.4)
    glow = P('#5ab8ff', 4, 0.4)
    # płaszcz z postrzępionym dołem
    b.part(b.P([(13, 9), (9, 18), (6, 30), (8, 33), (10, 31), (11, 35), (14, 33), (15, 37), (17, 31), (19, 34), (19, 20), (18, 10)]), cloak, R=3)
    # nogi
    b.part(b.C([(14, 28), (13, 34), (14, 39)], [1.6, 1.3, 1.2]), skin[:4], R=1)
    b.part(b.C([(17, 28), (19, 34), (18, 39)], [1.7, 1.4, 1.3]), skin, R=1)
    # tułów chudy
    b.part(b.E(16, 20, 3.8, 7.5, 8), P('#3a3c44', 5, 0.4), R=2.5)
    b.line(14, 16, 17, 25, (80, 80, 90, 255))
    # kaptur i twarz
    b.part(b.E(17, 10, 4.2, 4.5), cloak, R=2.5)
    b.part(b.E(18.5, 11, 2.4, 2.6), P('#141418', 3, 0.3), R=1.5, edge=False)
    b.px(18, 10.5, (140, 220, 255, 255)); b.px(20, 10.5, (140, 220, 255, 255))
    # dalsza ręka – szpony
    b.part(b.C([(14, 15), (11, 21), (10, 26)], [1.3, 1.1, 0.9]), skin[:4], R=1)
    for k in range(3):
        b.line(9 + k, 26, 8 + k, 29, (210, 210, 220, 255))
    # bliższa ręka z ostrzem burzy (błękitny łuk elektryczny)
    b.part(b.C([(18, 15), (22, 20), (25, 22)], [1.4, 1.2, 1.0]), skin, R=1)
    b.part(b.P([(25, 21), (31, 10), (29, 18), (32, 16), (27, 24)]), glow, R=1.5, edge=False)
    for (x, y) in ((30, 8), (27, 14), (31, 19), (24, 18)):
        b.px(x, y, (220, 245, 255, 255))
    return b.finish()


def nienazwany():
    """Nienazwany – nieumarły cień: ciemna sylwetka z wijących się macek, unosi się nad ziemią."""
    b = Beast(32, 40, 'nienazwany')
    dk = P('#262228', 6, 0.42)
    for k, (ex, ey) in enumerate(((6, 36), (10, 39), (15, 38), (20, 39), (25, 35), (28, 30))):
        b.part(b.C([(15, 20), ((15 + ex) / 2 + (k % 2) * 2 - 1, (20 + ey) / 2), (ex, ey)], [2.2, 1.4, 0.4]), dk[:5], R=1.2, alpha=230)
    b.part(b.E(15, 16, 6, 9, 10), dk, R=4, alpha=240, tex=tex_fur(0.2, 3))
    b.part(b.E(18, 8, 4, 4.5, 20), dk, R=2.5)
    b.part(b.C([(19, 12), (24, 16), (28, 14)], [1.2, 1.0, 0.6]), dk, R=1)
    for k in range(3):
        b.line(28, 14, 30 + k, 12 + k * 2, (180, 180, 190, 255))
    b.px(19, 7, (200, 40, 40, 255)); b.px(21, 7, (200, 40, 40, 255))
    b.line(18, 10, 21, 10.5, (90, 30, 30, 255))
    return b.finish()


def pomiot_kainera():
    """Pomiot Kainera – bezrozumna, żarłoczna masa mięsa i kości na czterech wykrzywionych łapach."""
    b = Beast(42, 38, 'pomiot_kainera')
    flesh = P('#6a3a48', 6, 0.42)
    bone = P('#d8ccb4', 4, 0.3)
    for (pts) in ([(12, 24), (8, 30), (10, 36)], [(28, 24), (31, 30), (29, 36)]):
        b.part(b.C(pts, [2.6, 2.0, 1.6]), flesh[:4], R=1.5)
    body = b.E(19, 19, 13, 10, -5) | b.E(28, 15, 7, 7)
    b.part(body, flesh, R=7, tex=chain(tex_warts(0.15, 2), tex_spots(-2, 0.05, 5, 2)), vgrad=0.1)
    # wystające żebra/kolce
    for (x0, y0, x1, y1) in ((12, 11, 9, 5), (17, 10, 16, 3), (22, 9, 23, 3), (8, 15, 3, 12)):
        b.part(b.C([(x0, y0), (x1, y1)], [1.2, 0.4]), bone, R=1, edge=False)
    for (pts) in ([(15, 25), (14, 31), (16, 37)], [(31, 22), (35, 29), (34, 36)]):
        b.part(b.C(pts, [3.0, 2.2, 1.8]), flesh, R=2)
    # paszcza pełna zębów
    b.part(b.E(35, 17, 5.5, 5.0), flesh, R=3)
    b.part(b.P([(35, 17), (41, 14), (41, 22)]), P('#2a0e14', 3, 0.3), R=1, edge=False)
    for k in range(4):
        b.px(37 + k, 15 + k * 0.3, bone[3]); b.px(37 + k, 21 - k * 0.3, bone[3])
    for (ex, ey) in ((33, 13), (36, 12), (31, 15)):
        b.px(ex, ey, (240, 200, 60, 255))
    return b.finish()


def krwiopij(pose=None):
    """Krwiopij – drobny, latający krwiopijca: owadzie ciało, przezroczyste skrzydła, długi kłujący ryjek."""
    b = Beast(24, 20, 'krwiopij')
    body = P('#5a2a2e', 5, 0.42)
    wing = [(200, 220, 230, 140), (220, 235, 240, 150), (240, 248, 252, 160)]
    lift, spread, trail = pose or (0, 1, 0)
    with rotated_part(b.c, (11, 10), 56 * lift - (42 if pose else 0), spread):
        b.part(b.E(9, 6, 5, 2.4, -30), wing, R=1.5, edge=False, alpha=150)
    with rotated_part(b.c, (12, 9), -48 * lift + (30 if pose else 0) - 10 * trail, spread):
        b.part(b.E(13, 5, 4.5, 2.2, 20), wing, R=1.5, edge=False, alpha=150)
    b.part(b.E(8, 11, 4.5, 2.6, 15), body, R=2)
    b.part(b.E(14, 10, 2.4, 2.0), body, R=1.5)
    b.line(16, 10, 22, 12, (60, 30, 30, 255))
    b.px(15, 9, (255, 60, 60, 255))
    for k in range(3):
        b.line(8 + k * 2, 13, 6 + k * 2, 17, (60, 30, 30, 255))
    return b.finish()


def rat():
    b = Beast(24, 16, 'rat')
    fur = P('#5a4c44', 5, 0.42)
    b.part(b.C([(5, 11), (2, 12), (0, 9)], [0.8, 0.6, 0.4]), P('#b08a80', 3, 0.3), R=1, edge=False)
    b.part(b.E(10, 10, 5.5, 3.6), fur, R=2.5, tex=tex_fur(0.2, 2))
    b.part(b.P([(14, 8), (20, 10.5), (14, 12.5)]), fur, R=1.5)
    b.part(b.E(13, 7.5, 1.5, 1.5), P('#c89890', 3, 0.3), R=1)
    b.px(17, 9, (10, 10, 10, 255)); b.px(20, 10, (200, 140, 140, 255))
    for lx in (8, 13):
        b.line(lx, 13, lx + 1, 14, P('#b08a80', 3, 0.3)[1])
    return b.finish()


def hound():
    """Krwiożerczy ogar – chudy, bezwłosy pies kultystów, czerwone ślepia, kolczasta obroża."""
    b = Beast(34, 28, 'hound')
    sk = P('#4a3a3a', 6, 0.42)
    for lx in (10, 22):
        b.part(b.C([(lx, 16), (lx - 1, 21), (lx, 26)], [1.6, 1.2, 1.0]), sk[:4], R=1)
    b.part(b.C([(7, 13), (3, 10), (1, 12)], [1.2, 0.8, 0.5]), sk, R=1)
    b.part(b.E(15, 14, 9, 4.5, -5), sk, R=3, vgrad=0.1)
    for k in range(4):
        b.line(13 + k * 2, 12, 13 + k * 2, 16, sk[1])
    for lx in (12, 24):
        b.part(b.C([(lx, 16), (lx + 1, 21), (lx, 26)], [1.8, 1.3, 1.1]), sk, R=1.2)
        b.line(lx - 1, 26, lx + 2, 26, sk[0])
    b.part(b.E(26, 10, 3.6, 3.2), sk, R=2)
    b.part(b.P([(27, 9), (33, 11), (32, 13), (27, 13)]), sk[1:], R=1)
    b.part(b.P([(24, 8), (23, 3), (26, 7)]), sk, R=1)
    b.line(28, 12.5, 32, 12.5, (230, 220, 200, 255))
    b.px(27, 9, (255, 40, 30, 255))
    b.line(22, 12, 24, 14, (120, 120, 130, 255))
    for k in range(3):
        b.px(22 + k, 11 + k, (200, 200, 210, 255))
    return b.finish()


def magma_golem():
    """Golem magmowy – bryły zastygłej lawy spojone żarem."""
    b = Beast(36, 42, 'magma_golem')
    rock = P('#3a3230', 6, 0.42)
    lava = (255, 140, 40, 255)
    for (pts, r) in (([(13, 28), (11, 35), (12, 41)], 3.2), ([(21, 28), (23, 35), (22, 41)], 3.4)):
        b.part(b.C(pts, r), rock, R=2.5, tex=tex_plates(2, 5, 4))
    b.part(b.C([(9, 14), (5, 22), (5, 29)], [3.2, 2.8, 3.0]), rock[:4], R=2)
    b.part(b.E(17, 20, 9.5, 9, 0), rock, R=6, tex=tex_plates(1, 6, 5), vgrad=0.1)
    b.part(b.E(19, 9, 4.5, 4), rock, R=3, tex=tex_plates(3, 4, 3))
    b.part(b.C([(25, 14), (29, 22), (29, 30)], [3.6, 3.0, 3.4]), rock, R=2.5, tex=tex_plates(4, 5, 4))
    # pęknięcia z żarem
    for (x0, y0, x1, y1) in ((12, 15, 16, 22), (16, 22, 14, 27), (20, 14, 23, 20), (23, 20, 21, 26), (27, 20, 29, 25), (11, 31, 12, 36), (22, 31, 23, 37)):
        b.line(x0, y0, x1, y1, lava)
    b.px(17, 18, (255, 220, 120, 255)); b.px(21, 22, (255, 220, 120, 255))
    b.px(20, 8, (255, 200, 60, 255)); b.px(22, 8, (255, 200, 60, 255))
    return b.finish()


def zombie():
    b = Beast(32, 34, 'zombie')
    sk = P('#7a8a68', 6, 0.42)
    rag = P('#4a4438', 5, 0.38)
    b.part(b.C([(14, 22), (13, 27), (14, 32)], [2.0, 1.7, 1.6]), sk[:4], R=1.5)
    b.part(b.C([(15, 12), (20, 15), (25, 15)], [1.6, 1.4, 1.2]), sk[:4], R=1)
    b.part(b.E(15, 17, 5, 7, 12), rag, R=3, tex=tex_spots(-2, 0.06, 3, 2))
    b.part(b.P([(10, 20), (20, 20), (19, 26), (16, 24), (13, 27), (11, 24)]), rag[:4], R=2)
    b.part(b.C([(17, 22), (19, 27), (18, 32)], [2.0, 1.8, 1.6]), sk, R=1.5)
    b.line(16, 32.5, 21, 32.5, sk[0])
    b.part(b.E(19, 8, 3.6, 3.6, 10), sk, R=2.2, tex=tex_spots(-2, 0.1, 5, 1))
    b.px(20, 7, (220, 220, 120, 255)); b.px(22, 7.5, (40, 30, 20, 255))
    b.line(19, 10.5, 22, 10.5, (60, 20, 20, 255))
    b.part(b.C([(17, 13), (23, 16), (28, 16)], [1.8, 1.5, 1.3]), sk, R=1.2)
    for k in range(3):
        b.px(28 + k * 0.7, 15 + k, sk[1])
    return b.finish()


def wolf():
    b = Beast(32, 32, 'wolf')
    fur = P('#6e7276', 5, 0.4)
    pale = P('#aba7a0', 4, 0.35)
    b.part(b.C([(12, 22), (11, 25), (13, 28)], [1.6, 0.9, 0.8]), fur[:3], R=1.3)
    b.part(b.C([(22, 22), (23, 28), (25, 28)], [1.5, 0.8, 0.7]), fur[:3], R=1.3)
    b.part(b.P([(10, 18), (7, 17), (4, 20), (3, 24), (2, 25), (5, 25), (8, 23), (11, 20)]), fur, R=1.9)
    b.part(b.P([(7, 19), (10, 16), (15, 16), (20, 14), (23, 15), (25, 20), (22, 23),
                (17, 23), (14, 22), (10, 23), (8, 22)]), fur, R=3.1)
    b.part(b.P([(19, 19), (23, 17), (25, 19), (23, 23), (19, 24), (17, 22)]), pale[:3], R=1.8)
    b.part(b.C([(10, 21), (12, 23), (9, 26), (10, 29), (12, 29)], [2.1, 1.5, 0.8, 0.9, 0.8]), fur, R=1.3)
    b.part(b.C([(21, 22), (20, 26), (21, 29), (23, 29)], [1.8, 1.1, 0.8, 0.8]), fur, R=1.3)
    b.part(b.P([(21, 14), (21, 10), (24, 13), (26, 12), (27, 15), (29, 16), (28, 18),
                (25, 19), (23, 21), (20, 19), (19, 17)]), fur, R=2.1)
    b.line(24, 18, 28, 17, pale[2]); b.px(29, 16, '#2a272b')
    b.px(25, 14, '#d0a46e'); b.px(22, 12, fur[0])
    return b.finish()


def woolly_rhino():
    b = Beast(32, 32, 'woolly_rhino')
    fur = P('#765642', 5, 0.44)
    face = P('#62534d', 5, 0.4)
    ivory = P('#d0b78e', 5, 0.38)
    for x in (9, 20):
        b.part(b.C([(x, 22), (x, 28), (x + 2, 28)], [2.2, 1.7, 1.2]), fur[:3], R=1.8)
    b.part(b.C([(5, 19), (2, 22)], [1.3, 0.7]), fur[:4], R=1.1)
    b.part(b.P([(4, 17), (8, 13), (12, 13), (15, 10), (19, 10), (23, 13), (25, 20),
                (23, 24), (20, 23), (16, 25), (14, 24), (11, 25), (9, 23), (6, 24), (3, 21)]), fur, R=4)
    b.part(b.P([(5, 19), (8, 17), (12, 16), (14, 14), (19, 14), (21, 18), (19, 19),
                (18, 22), (15, 20), (14, 22), (11, 21), (10, 23), (8, 20)]), fur[1:4], R=2.6, edge=False)
    for x in (7, 18):
        b.part(b.C([(x, 22), (x, 27), (x + 2, 28)], [2.5, 1.8, 1.2]), fur, R=1.6)
        b.line(x - 1, 29, x + 2, 29, face[0])
    b.part(b.P([(20, 15), (20, 12), (23, 14), (24, 17), (28, 20), (29, 23),
                (26, 25), (23, 24), (21, 22), (19, 20)]), face, R=2.7)
    b.part(b.P([(24, 19), (25, 15), (26, 18), (26, 20)]), ivory[:4], R=1.3)
    b.part(b.P([(26, 22), (28, 17), (29, 13), (30, 15), (30, 19), (29, 22)]), ivory, R=1.7)
    b.line(28, 20, 29, 15, ivory[4]); b.px(23, 18, '#bc9c71')
    b.px(27, 23, face[0]); b.line(25, 24, 27, 24, face[0])
    return b.finish()


def lanar_colossus():
    b = Beast(32, 40, 'lanar_colossus')
    stone = P('#aa8d65', 6, 0.42)
    crystal = P('#50a9cb', 5, 0.46)
    b.part(b.P([(10, 24), (16, 24), (15, 31), (14, 36), (10, 37), (7, 36), (8, 32)]), stone[:5], R=3)
    b.part(b.P([(18, 24), (24, 25), (25, 30), (24, 33), (26, 36), (23, 37), (18, 37), (17, 32)]), stone, R=3)
    b.part(b.P([(6, 11), (11, 10), (12, 17), (9, 23), (8, 30), (3, 31), (2, 28), (3, 20)]), stone, R=3)
    b.part(b.P([(10, 11), (15, 9), (22, 11), (25, 16), (22, 21), (22, 26), (16, 29),
                (11, 26), (11, 22), (8, 17)]), stone, R=5)
    b.part(b.P([(22, 12), (26, 11), (28, 15), (27, 20), (29, 23), (30, 29), (27, 32),
                (23, 31), (22, 27), (23, 22), (21, 19)]), stone, R=3.5)
    b.part(b.P([(12, 4), (16, 2), (21, 4), (21, 8), (19, 12), (15, 13), (12, 10), (11, 7)]), stone, R=2.6)
    b.part(b.P([(14, 16), (17, 12), (21, 15), (21, 19), (17, 23), (14, 21)]), crystal, R=2.1)
    b.line(16, 16, 17, 13, crystal[4]); b.line(16, 16, 17, 21, crystal[1])
    b.part(b.P([(23, 13), (25, 7), (28, 10), (27, 14)]), crystal[:4], R=1.4)
    b.line(12, 23, 15, 25, stone[0]); b.line(15, 25, 19, 25, stone[1])
    b.line(24, 23, 28, 25, stone[0]); b.line(8, 32, 13, 32, stone[1])
    b.px(14, 7, crystal[4]); b.px(19, 7, crystal[3]); b.px(17, 5, '#bbf3fa')
    return b.finish()


def skamienialy_drwal():
    c = Canvas(32, 40)
    bark = ramp(hx('#72675a'), 6, 0.48)
    stone = ramp(hx('#a09d8e'), 5, 0.42)
    moss = ramp(hx('#777550'), 4, 0.35)
    # Korzenie, rozgałęzienia i pień wyrastający w miejscu ramion.
    c.poly([(13, 26), (18, 26), (17, 33), (13, 35), (11, 37), (3, 37),
            (5, 35), (10, 34), (10, 30)], bark[1])
    c.poly([(16, 27), (22, 26), (22, 32), (24, 34), (28, 36), (26, 37),
            (21, 36), (19, 34), (16, 38), (13, 38), (15, 34)], bark[2])
    c.line(7, 35, 11, 34, stone[2]); c.line(21, 34, 25, 36, stone[2])
    c.poly([(11, 30), (10, 24), (11, 18), (9, 15), (6, 13), (4, 8),
            (5, 6), (7, 10), (11, 11), (11, 7), (8, 3), (10, 2), (13, 5),
            (15, 8), (16, 5), (16, 2), (19, 4), (18, 10), (21, 10), (23, 15),
            (20, 20), (21, 26), (20, 32), (17, 34), (13, 33)], bark[2])
    c.poly([(10, 7), (11, 5), (14, 9), (15, 12), (18, 11), (20, 14), (17, 17),
            (14, 19), (14, 24), (13, 28), (14, 31), (12, 30), (11, 25), (12, 21),
            (12, 17), (9, 13), (7, 12), (5, 8), (8, 11), (12, 12)], bark[4])
    # Szare, odłupane płaszczyzny tworzą twarz wrośniętą w pień.
    c.poly([(16, 12), (20, 11), (21, 14), (20, 17), (17, 19), (15, 17), (15, 14)], stone[2])
    c.line(16, 14, 20, 13, stone[4])
    c.px(16, 15, bark[0]); c.px(19, 14, bark[0])
    c.line(17, 17, 19, 16, bark[1]); c.line(16, 21, 16, 25, stone[0])
    c.line(18, 24, 17, 29, bark[0]); c.line(13, 32, 11, 35, bark[0])
    c.line(8, 12, 10, 13, moss[3]); c.line(12, 24, 12, 27, moss[2])
    # Gałąź w kształcie ręki zaciska się na drewnianym trzonku.
    c.poly([(19, 19), (22, 17), (23, 20), (24, 22), (27, 21), (28, 23),
            (25, 26), (22, 25), (19, 22)], bark[3])
    c.line(28, 12, 24, 29, bark[0]); c.line(29, 12, 25, 29, hx('#a28258'))
    c.poly([(26, 9), (30, 10), (30, 14), (28, 16), (24, 14), (25, 11)], stone[3])
    c.line(26, 9, 24, 14, stone[4]); c.px(29, 13, stone[1])
    c.poly([(25, 20), (27, 21), (27, 23), (25, 24), (23, 23)], bark[4])
    c.outline(k=0.33)
    return c


# =========================================================================== rejestr (nadpisuje grafiki z monsters.py)
OVERRIDES = {
    'bear': bear,
    'kurhaniec': kurhaniec, 'krwawe_piora_rider': krwawe_piora_rider,
    'wargul': wargul, 'morgras': morgras, 'morgras_chieftain': morgras_chieftain, 'morgras_rider': morgras_rider,
    'giant_spider': giant_spider, 'biala_pani': biala_pani, 'spider_rider': spider_rider,
    'giant_scorpion': giant_scorpion, 'scorpion_rider': scorpion_rider,
    'forest_troll': forest_troll, 'mountain_troll': mountain_troll, 'cave_troll': cave_troll,
    'plague_troll': plague_troll, 'plague_troll_boss': plague_troll_boss, 'ancient_forest_troll': ancient_forest_troll,
    'bies': bies, 'blyskolot': blyskolot, 'czerwiec_swarm': czerwiec_swarm, 'thought_thief': thought_thief, 'peszak': peszak,
    'rogodziob': rogodziob, 'great_vulture': great_vulture, 'lisciopior': lisciopior, 'wrzatnik': wrzatnik, 'tarczogrzbiet': tarczogrzbiet, 'mammoth': mammoth, 'mammoth_rider': mammoth_rider,
    'zmijorosl': zmijorosl, 'torfun': torfun, 'hasai': hasai,
    'wywerna': wywerna, 'pozeracz_dusz': pozeracz_dusz, 'nienazwany': nienazwany, 'pomiot_kainera': pomiot_kainera,
    'krwiopij': krwiopij, 'rat': rat, 'bloodhound': hound, 'magma_golem': magma_golem, 'zombie': zombie,
    'wolf': wolf, 'woolly_rhino': woolly_rhino, 'lanar_colossus': lanar_colossus, 'skamienialy_drwal': skamienialy_drwal,
}
