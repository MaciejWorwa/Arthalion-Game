# Arthalion – obiekty terenu (drzewa, ściany, skały, meble…) rysowane na kaflach podłoża.
import math, random
import numpy as np
from core import *
from cliffs import CLIFFS, cliff_tile
from settlement_art import FEATURES as SETTLEMENT_FEATURES

OUTL = None


def new(h=32, w=32):
    return Canvas(w, h)


def foliage(c, blobs, base, rng, texture=True, k_out=0.3, light=(-0.7, -0.7)):
    """blobs: lista (cx,cy,rx,ry). Wspólne cieniowanie + faktura liści."""
    m = np.zeros((c.h, c.w), bool)
    for cx, cy, rx, ry in blobs:
        m |= c.ellipse_mask(cx, cy, rx, ry)
    ys, xs = np.nonzero(m)
    gcx, gcy = xs.mean() + 0.5, ys.mean() + 0.5
    grx, gry = (xs.max() - xs.min() + 1) / 2, (ys.max() - ys.min() + 1) / 2
    pal = ramp(base, 6, 0.38)
    # globalne cieniowanie + lokalne podświetlenie każdej kępy
    val = np.full((c.h, c.w), -1.0)
    for cx, cy, rx, ry in blobs:
        bm = c.ellipse_mask(cx, cy, rx, ry)
        yy, xx = np.nonzero(bm)
        for y, x in zip(yy, xx):
            nx, ny = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            local = -(nx * light[0] + ny * light[1]) * -1
            gx, gy = (x + 0.5 - gcx) / grx, (y + 0.5 - gcy) / gry
            glob = (gx * light[0] + gy * light[1])
            v = 0.5 + glob * 0.32 + local * 0.22 - (nx * nx + ny * ny) * 0.12
            val[y, x] = max(val[y, x], v)
    for y, x in zip(ys, xs):
        v = max(0, min(0.999, val[y, x]))
        i = int(v * 6)
        c.px(x, y, pal[i])
    if texture:
        for _ in range(int(len(xs) * 0.18)):
            j = rng.randrange(len(xs))
            x, y = xs[j], ys[j]
            v = val[y, x]
            i = int(max(0, min(0.999, v)) * 6)
            ni = max(0, min(5, i + (1 if rng.random() < 0.5 else -1)))
            c.px(x, y, pal[ni])
            if rng.random() < 0.5 and c.opaque(x + 1, y):
                c.px(x + 1, y, pal[ni])
        # krawędziowe "listki"
        for _ in range(int(len(xs) * 0.05)):
            j = rng.randrange(len(xs)); x, y = xs[j], ys[j]
            for dx, dy in ((1, 0), (-1, 0), (0, -1), (0, 1)):
                if not c.opaque(x + dx, y + dy) and 0 <= x + dx < c.w and 0 <= y + dy < c.h:
                    c.px(x + dx, y + dy, pal[2] if dy >= 0 else pal[4])
                    break
    return pal


def trunk(c, x, y0, y1, w, col, rng, bark=True):
    pal = ramp(col, 4, 0.3)
    for y in range(y0, y1 + 1):
        for i in range(w):
            t = i / max(1, w - 1)
            idx = 2 if t < 0.35 else (1 if t < 0.75 else 0)
            if bark and rng.random() < 0.15:
                idx = max(0, idx - 1)
            c.px(x + i, y, pal[idx])
    # korzenie
    c.px(x - 1, y1, pal[1]); c.px(x + w, y1, pal[0])


def tree(name, kind, base, H=48, W=32):
    rng = R(name)
    c = new(H, W)
    col = hx(base)
    cx = W / 2
    bottom = H - 4
    c.shadow(cx + 1, bottom + 1, 10, 3, 80)
    if kind == 'oak' or kind == 'gold' or kind == 'jungle' or kind == 'ebony':
        tr = hx('#5a3e26') if kind != 'ebony' else hx('#241c1a')
        trunk(c, int(cx) - 2, H - 20, bottom, 4, tr, rng)
        # gałęzie
        c.line(cx - 1, H - 18, cx - 6, H - 23, mul(tr, 0.9)); c.line(cx + 1, H - 18, cx + 6, H - 24, mul(tr, 0.8))
        blobs = [(cx, H - 30, 11, 9), (cx - 7, H - 25, 7, 6), (cx + 7, H - 26, 7, 6), (cx - 4, H - 36, 7, 6), (cx + 5, H - 36, 7, 6), (cx, H - 40, 6, 5)]
        if kind == 'jungle':
            blobs = [(cx, H - 32, 13, 9), (cx - 9, H - 26, 6, 5), (cx + 9, H - 27, 6, 5), (cx, H - 41, 9, 5)]
        foliage(c, [(x + rng.uniform(-1, 1), y + rng.uniform(-1, 1), rx, ry) for x, y, rx, ry in blobs], col, rng)
        if kind == 'jungle':
            vine = hx('#3a7a2a')
            for vx in (cx - 8, cx + 3, cx + 9):
                for y in range(int(H - 26), int(H - 26 + rng.randint(5, 10))):
                    c.px(vx + (y % 3 == 0), y, vine)
        if kind == 'gold':
            for _ in range(14):
                x, y = rng.randint(4, W - 5), rng.randint(H - 44, H - 22)
                if c.opaque(x, y):
                    c.px(x, y, (255, 236, 150, 255))
        if kind == 'ebony':
            for _ in range(8):
                x, y = rng.randint(4, W - 5), rng.randint(H - 44, H - 22)
                if c.opaque(x, y):
                    c.px(x, y, (120, 90, 140, 255))
    elif kind == 'birch':
        tr = hx('#e8e4da')
        x0 = int(cx) - 1
        for y in range(H - 22, bottom + 1):
            c.px(x0, y, tr); c.px(x0 + 1, y, mul(tr, 0.85)); c.px(x0 + 2, y, mul(tr, 0.7))
            if rng.random() < 0.25:
                c.px(x0 + rng.randint(0, 2), y, (40, 36, 34, 255))
        blobs = [(cx, H - 30, 8, 9), (cx - 5, H - 24, 5, 5), (cx + 5, H - 25, 5, 6), (cx, H - 39, 6, 6)]
        foliage(c, blobs, col, rng)
    elif kind in ('pine', 'snow'):
        tr = hx('#4a3020')
        trunk(c, int(cx) - 1, H - 12, bottom, 3, tr, rng)
        pal = ramp(col, 6, 0.36)
        tiers = [(H - 12, 12), (H - 20, 10), (H - 27, 8), (H - 33, 6), (H - 38, 4)]
        for ty, half in tiers:
            for dy in range(9):
                y = ty - dy
                w = int(half * (1 - dy / 10.0)) + 1
                for x in range(int(cx) - w, int(cx) + w):
                    t = (x - (cx - w)) / max(1, 2 * w)
                    i = 4 if t < 0.3 else (3 if t < 0.55 else (2 if t < 0.8 else 1))
                    if dy == 0:
                        i = max(0, i - 2)
                    if rng.random() < 0.12:
                        i = max(0, min(5, i + rng.choice([-1, 1])))
                    c.px(x, y, pal[i])
        c.px(int(cx), H - 47, pal[3]); c.px(int(cx), H - 46, pal[2])
        if kind == 'snow':
            snow = [(250, 252, 255, 255), (215, 228, 240, 255)]
            for ty, half in tiers:
                for dy in range(2, 8):
                    y = ty - dy
                    w = int(half * (1 - dy / 10.0)) + 1
                    for x in range(int(cx) - w + 1, int(cx) + w - 1):
                        if rng.random() < 0.55 and c.opaque(x, y) and not c.opaque(x, y - 1) or (dy in (6, 7) and rng.random() < 0.6):
                            c.px(x, y, snow[0] if x < cx else snow[1])
    elif kind == 'dead':
        tr = hx('#5a4a3a')
        pal = ramp(tr, 4, 0.3)
        trunk(c, int(cx) - 2, H - 24, bottom, 4, tr, rng)
        def branch(x, y, ang, ln, depth):
            if depth == 0 or ln < 2:
                return
            x2 = x + math.cos(ang) * ln; y2 = y - math.sin(ang) * ln
            c.line(x, y, x2, y2, pal[2 if depth > 2 else 1])
            if depth > 2:
                c.line(x + 1, y, x2 + 1, y2, pal[0])
            branch(x2, y2, ang + rng.uniform(0.3, 0.7), ln * 0.7, depth - 1)
            branch(x2, y2, ang - rng.uniform(0.3, 0.7), ln * 0.7, depth - 1)
        branch(cx, H - 24, math.pi / 2, 9, 4)
    elif kind == 'willow':
        tr = hx('#4a3a28')
        trunk(c, int(cx) - 2, H - 22, bottom, 5, tr, rng)
        blobs = [(cx, H - 32, 12, 8), (cx - 6, H - 37, 7, 5), (cx + 6, H - 37, 7, 5)]
        pal = foliage(c, blobs, col, rng)
        for x in range(int(cx) - 12, int(cx) + 12, 2):
            ln = rng.randint(6, 13)
            y0 = H - 30 + abs(x - cx) // 3
            for y in range(int(y0), int(y0 + ln)):
                c.px(x, y, pal[2] if (y + x) % 3 else pal[3])
    elif kind == 'palm':
        tr = hx('#8a6a40')
        pal = ramp(tr, 4, 0.3)
        for y in range(H - 34, bottom + 1):
            off = int(round(math.sin((bottom - y) / 30 * 1.6) * 4))
            for i in range(3):
                c.px(int(cx) - 1 + i + off, y, pal[2 - i] if (y % 4) else pal[0])
        top = (cx + 4 - 1, H - 35)
        lp = ramp(col, 5, 0.35)
        for ang in (0.2, 0.9, 1.6, 2.3, 2.9, 3.5):
            for t in range(13):
                x = top[0] + math.cos(ang) * t * 1.0
                y = top[1] - math.sin(ang) * t * 0.6 + (t * t) * 0.06
                c.px(x, y, lp[3]); c.px(x, y + 1, lp[1])
                if t % 2 == 0:
                    c.px(x, y + 2, lp[2])
        c.ellipse(top[0], top[1] + 2, 2, 2, (110, 80, 40, 255))
    elif kind == 'mushroom':
        st = hx('#e0d4c0')
        pal = ramp(st, 4, 0.25)
        for y in range(H - 22, bottom + 1):
            for i in range(6):
                c.px(int(cx) - 3 + i, y, pal[3 if i < 2 else (2 if i < 4 else 1)])
        cap = ramp(col, 6, 0.4)
        c.shaded(c.ellipse_mask(cx, H - 26, 14, 9) & ~c.ellipse_mask(cx, H - 15, 16, 6), cap, cx, H - 26, 14, 9)
        for _ in range(7):
            x, y = rng.randint(int(cx) - 10, int(cx) + 10), rng.randint(H - 33, H - 22)
            if c.opaque(x, y):
                c.px(x, y, (230, 220, 240, 255)); c.px(x + 1, y, (200, 190, 215, 255))
        for x in range(int(cx) - 11, int(cx) + 11, 2):
            c.px(x, H - 20, mul(cap[1], 0.8))
    c.outline(k=0.3)
    return c


# ------------------------------------------------------------------ ściany
def wall(name, col, kind, window=False):
    H = 48
    c = new(H, 32)
    base = hx(col)
    rng = R(name)
    pal = ramp(base, 5, 0.25)
    top = mul(base, 0.62) if kind not in ('ice',) else hsv_shift(base, 0, -0.1, 0.1)
    # górna powierzchnia (16 px)
    tp = ramp(top, 4, 0.15)
    for y in range(0, 16):
        for x in range(32):
            c.px(x, y, tp[1 + ((x * 7 + y * 3 + rng.randrange(3)) % 3 == 0)])
    c.hline(0, 31, 0, tp[3]); c.hline(0, 31, 15, tp[0])
    # front
    if kind in ('stone', 'crypt', 'sandstone', 'ice', 'ruin', 'ruin_sand'):
        bh = 8 if kind != 'sandstone' else 10
        mortar = mul(base, 0.55)
        c.rect(0, 16, 31, 47, mortar)
        row = 0
        y = 16
        while y < 48:
            off = (row % 2) * (8 if kind != 'sandstone' else 10)
            bw = 16 if kind != 'sandstone' else 20
            x = -off
            while x < 32:
                tone = rng.uniform(-0.06, 0.06)
                sp = [hsv_shift(p, 0, 0, tone) for p in pal]
                for yy in range(y, min(47, y + bh - 1) + 1):
                    for xx in range(x, x + bw - 1):
                        if 0 <= xx < 32:
                            ly, lx = yy - y, xx - x
                            i = 3 if ly == 0 or lx == 0 else (1 if ly >= bh - 2 else 2)
                            if rng.random() < 0.08:
                                i = max(0, i - 1)
                            c.px(xx, yy, sp[i])
                x += bw
            y += bh
            row += 1
        if kind == 'ice':
            for _ in range(6):
                x, y = rng.randint(2, 29), rng.randint(18, 44)
                c.line(x, y, x + 3, y - 3, (240, 252, 255, 220))
        if kind in ('ruin', 'ruin_sand'):
            # wyszczerbiona góra i pęknięcia
            for x in range(32):
                cut = int(3 + 4 * abs(math.sin(x * 0.45 + rng.random())))
                for y in range(0, cut):
                    c.a[y, x] = (0, 0, 0, 0)
            for _ in range(3):
                x, y = rng.randint(4, 27), rng.randint(20, 40)
                for k in range(rng.randint(4, 8)):
                    c.px(x, y, mul(base, 0.45)); x += rng.choice([-1, 0, 1]); y += 1
            moss = (80, 110, 60, 255)
            for _ in range(10):
                x, y = rng.randint(0, 31), rng.randint(14, 47)
                if c.opaque(x, y):
                    c.px(x, y, moss)
    elif kind == 'wood':
        lp = ramp(base, 5, 0.25)
        for x in range(32):
            k = x % 6
            i = 3 if k == 0 else (2 if k < 3 else (1 if k < 5 else 0))
            for y in range(16, 48):
                cc = lp[i]
                if rng.random() < 0.06:
                    cc = lp[max(0, i - 1)]
                c.px(x, y, cc)
        for y in (20, 40):
            c.hline(0, 31, y, lp[0]); c.hline(0, 31, y - 1, lp[3])
    elif kind == 'crypt':
        pass
    # okno
    if window:
        wx, wy = 10, 22
        frame = (70, 50, 30, 255) if kind == 'wood' else mul(base, 0.5)
        c.rect(wx - 1, wy - 1, wx + 12, wy + 12, frame)
        c.rect(wx, wy, wx + 11, wy + 11, (40, 60, 80, 255))
        c.rect(wx + 1, wy + 1, wx + 4, wy + 4, (230, 210, 140, 255))
        c.rect(wx + 7, wy + 1, wx + 10, wy + 4, (210, 190, 120, 255))
        c.rect(wx + 1, wy + 7, wx + 4, wy + 10, (200, 175, 110, 255))
        c.rect(wx + 7, wy + 7, wx + 10, wy + 10, (190, 165, 100, 255))
        c.vline(wx + 5, wy, wy + 11, frame); c.vline(wx + 6, wy, wy + 11, frame)
        c.hline(wx, wx + 11, wy + 5, frame); c.hline(wx, wx + 11, wy + 6, frame)
        c.hline(wx - 2, wx + 13, wy + 13, mul(frame, 1.3))
    # cień u podstawy
    c.hline(0, 31, 47, mul(base, 0.4))
    return c


def palisade(name, col):
    c = new(48, 32)
    rng = R(name)
    base = hx(col)
    pal = ramp(base, 5, 0.3)
    for i in range(4):
        x0 = i * 8
        tip = 4 + rng.randint(0, 3)
        for x in range(x0, x0 + 8):
            lx = x - x0
            tipy = tip + abs(lx - 3.5) * 1.2
            for y in range(int(tipy), 48):
                k = 3 if lx < 2 else (2 if lx < 5 else (1 if lx < 7 else 0))
                if rng.random() < 0.08:
                    k = max(0, k - 1)
                c.px(x, y, pal[k])
        c.hline(x0, x0 + 7, 30, pal[0])
    c.hline(0, 31, 22, mul(base, 0.55)); c.hline(0, 31, 34, mul(base, 0.55))
    return c


def fence(name, col):
    c = new(32, 32)
    pal = ramp(hx(col), 4, 0.3)
    for px_ in (3, 15, 27):
        c.rect(px_, 10, px_ + 2, 28, pal[2]); c.vline(px_ + 2, 10, 28, pal[0]); c.px(px_ + 1, 9, pal[3])
    for y in (13, 21):
        c.hline(0, 31, y, pal[3]); c.hline(0, 31, y + 1, pal[2]); c.hline(0, 31, y + 2, pal[0])
    c.outline(k=0.4)
    return c


# ------------------------------------------------------------------ rośliny / skały
def bush(name, col, berries=None):
    c = new(32, 32)
    rng = R(name)
    c.shadow(16, 27, 11, 3, 70)
    foliage(c, [(16, 19, 10, 7), (10, 21, 6, 5), (22, 21, 6, 5), (15, 14, 6, 5)], hx(col), rng)
    if berries:
        for _ in range(7):
            x, y = rng.randint(7, 25), rng.randint(12, 25)
            if c.opaque(x, y):
                c.px(x, y, hx(berries)); c.px(x + 1, y + 1, mul(hx(berries), 0.6))
    c.outline(k=0.3)
    return c


def reeds(name, col):
    c = new(32, 32)
    rng = R(name)
    pal = ramp(hx(col), 4, 0.3)
    for i in range(11):
        x = rng.randint(3, 28); h = rng.randint(10, 20)
        lean = rng.choice([-1, 0, 1])
        for y in range(h):
            c.px(x + (lean if y > h * 0.6 else 0), 29 - y, pal[1 + (y > h // 2)])
        if rng.random() < 0.5:
            c.rect(x, 29 - h, x + 1, 29 - h + 3, (110, 70, 40, 255))
    return c


def crops(name, col):
    c = new(32, 32)
    rng = R(name)
    pal = ramp(hx(col), 4, 0.3)
    st = hx('#8a9a40')
    for row in range(3):
        for i in range(6):
            x = 3 + i * 5 + rng.randint(-1, 1); y = 12 + row * 8
            c.vline(x, y, y + 7, st)
            c.rect(x - 1, y - 2, x + 1, y + 1, pal[2]); c.px(x, y - 3, pal[3]); c.px(x + 1, y + 1, pal[1])
    return c


def flowers(name, col):
    c = new(32, 32)
    rng = R(name)
    leaf = hx('#3f7a30')
    for i in range(9):
        x, y = rng.randint(4, 27), rng.randint(10, 27)
        c.vline(x, y, y + 4, leaf); c.px(x - 1, y + 3, leaf)
        fc = hx(col) if i % 3 else (240, 240, 240, 255)
        c.px(x, y - 1, fc); c.px(x - 1, y, fc); c.px(x + 1, y, fc); c.px(x, y + 1, mul(fc, 0.7)); c.px(x, y, (240, 220, 80, 255))
    return c


def rock(name, col, big=False):
    H = 32
    c = new(H, 32)
    rng = R(name)
    base = hx(col)
    c.shadow(16, 27, 12 if big else 8, 3, 80)
    if big:
        m = c.ellipse_mask(16, 18, 12, 10) | c.ellipse_mask(10, 22, 7, 6) | c.ellipse_mask(22, 21, 8, 7)
        c.shaded(m, ramp(base, 6, 0.42), 15, 17, 13, 11)
    else:
        m = c.ellipse_mask(15, 22, 8, 6) | c.ellipse_mask(19, 23, 5, 4)
        c.shaded(m, ramp(base, 5, 0.4), 15, 21, 9, 7)
    # pęknięcia i plamy porostu
    ys, xs = np.nonzero(m)
    for _ in range(len(xs) // 25):
        j = rng.randrange(len(xs)); c.px(xs[j], ys[j], mul(base, 0.6))
    if big:
        for _ in range(6):
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (110, 130, 80, 255))
    c.outline(k=0.35)
    return c


def stalagmite(name, col):
    c = new(40, 32)
    pal = ramp(hx(col), 5, 0.4)
    c.shadow(16, 36, 9, 2, 80)
    for y in range(6, 38):
        w = int((y - 6) / 32 * 7) + 1
        for x in range(16 - w, 16 + w):
            t = (x - (16 - w)) / (2 * w)
            c.px(x, y, pal[4 if t < 0.25 else (3 if t < 0.5 else (2 if t < 0.8 else 1))])
    for y in range(22, 38):
        w = int((y - 22) / 16 * 4) + 1
        for x in range(23 - w, 23 + w):
            c.px(x, y, pal[3 if x < 23 else 1])
    c.outline(k=0.35)
    return c


def cactus(name, col):
    c = new(40, 32)
    pal = ramp(hx(col), 5, 0.35)
    c.shadow(16, 36, 8, 2, 70)
    def col_(x0, y0, y1, w):
        for y in range(y0, y1):
            for x in range(x0, x0 + w):
                t = (x - x0) / w
                c.px(x, y, pal[4 if t < 0.3 else (2 if t < 0.7 else 1)])
        c.px(x0 + w // 2, y0 - 1, pal[3])
    col_(13, 8, 37, 6)
    col_(6, 16, 25, 4); c.rect(8, 24, 13, 26, pal[2])
    col_(21, 12, 22, 4); c.rect(19, 21, 21, 23, pal[2])
    for y in range(9, 36, 3):
        c.px(15, y, (240, 230, 190, 255))
    c.px(16, 7, (240, 120, 160, 255)); c.px(15, 7, (250, 160, 190, 255))
    c.outline(k=0.35)
    return c


def dune(name, col):
    c = new(32, 32)
    pal = ramp(hx(col), 5, 0.22)
    m = c.ellipse_mask(16, 26, 15, 8)
    for y in range(32):
        for x in range(32):
            if m[y, x] and y < 28:
                t = (x + (26 - y) * 0.6) / 32
                c.px(x, y, pal[3] if t < 0.5 else pal[1 if t > 0.75 else 2])
    return c


# ------------------------------------------------------------------ meble i przedmioty
def wood_pal(col):
    return ramp(hx(col), 5, 0.28)


def table(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 28, 13, 3, 70)
    c.rect(3, 12, 28, 21, p[3]); c.hline(3, 28, 12, p[4]); c.hline(3, 28, 21, p[1])
    for x in range(4, 28, 6):
        c.vline(x, 13, 20, p[2])
    c.rect(4, 22, 6, 28, p[1]); c.rect(25, 22, 27, 28, p[0])
    c.px(9, 15, (200, 200, 190, 255)); c.px(10, 15, (170, 170, 160, 255))  # kubek
    c.rect(18, 14, 21, 16, (160, 120, 70, 255))
    c.outline(k=0.4)
    return c


def chair(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.rect(11, 8, 20, 18, p[2]); c.hline(11, 20, 8, p[4]); c.vline(11, 8, 18, p[3])
    c.rect(10, 18, 21, 21, p[3]); c.hline(10, 21, 21, p[1])
    c.vline(11, 22, 27, p[1]); c.vline(20, 22, 27, p[0])
    c.outline(k=0.4)
    return c


def bench(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 26, 14, 2, 60)
    c.rect(2, 16, 29, 20, p[3]); c.hline(2, 29, 16, p[4]); c.hline(2, 29, 20, p[1])
    c.rect(4, 21, 5, 26, p[1]); c.rect(26, 21, 27, 26, p[0])
    c.outline(k=0.4)
    return c


def counter(name, col):
    c = new(40, 32)
    p = wood_pal(col)
    c.rect(0, 10, 31, 17, p[3]); c.hline(0, 31, 10, p[4])
    c.rect(0, 18, 31, 38, p[2])
    for x in range(0, 32, 8):
        c.vline(x, 18, 38, p[1])
    c.hline(0, 31, 18, p[0])
    c.rect(4, 6, 8, 9, (150, 110, 60, 255))  # dzban
    c.rect(20, 7, 25, 9, (210, 200, 180, 255))
    return c


def shelf(name, col):
    c = new(48, 32)
    p = wood_pal(col)
    c.rect(2, 4, 29, 44, p[1])
    c.rect(4, 6, 27, 42, mul(p[0], 0.8))
    rng = R(name)
    for sy in (14, 26, 38):
        c.rect(3, sy, 28, sy + 1, p[3])
        x = 5
        while x < 26:
            w = rng.randint(1, 3); h = rng.randint(5, 8)
            colr = rng.choice([(140, 40, 40, 255), (40, 70, 130, 255), (60, 110, 60, 255), (150, 120, 60, 255), (90, 60, 110, 255), (180, 180, 160, 255)])
            if rng.random() < 0.3:
                c.ellipse(x + 1.5, sy - 3, 2, 3, colr); x += 4; continue
            c.rect(x, sy - h, x + w, sy - 1, colr); c.vline(x, sy - h, sy - 1, mul(colr, 1.3))
            x += w + 1
    c.outline(k=0.4)
    return c


def barrel(name, col):
    c = new(32, 32)
    wood = wood_pal(col)
    band = (hx('#38303b'), hx('#57515a'), hx('#817c7c'), hx('#bfb7a8'))
    c.shadow(16, 28, 10, 2, 75)

    c.poly([(7, 9), (10, 5), (21, 5), (24, 9), (26, 15), (25, 22),
            (23, 27), (19, 29), (12, 29), (8, 27), (6, 22), (5, 16)], wood[1])
    c.poly([(8, 10), (11, 8), (17, 9), (19, 14), (19, 23), (17, 28),
            (11, 27), (8, 23), (7, 16)], wood[3])
    c.poly([(18, 9), (22, 9), (24, 12), (25, 18), (24, 23), (22, 27),
            (19, 28), (20, 23), (20, 16)], wood[2])
    for points in (((10, 11), (9, 17), (10, 24), (12, 27)),
                   ((14, 12), (13, 17), (14, 27)),
                   ((19, 11), (20, 17), (19, 27)),
                   ((23, 11), (24, 17), (23, 23))):
        for start, end in zip(points, points[1:]):
            c.line(*start, *end, wood[0])

    for y, left, right in ((12, 6, 25), (22, 6, 25)):
        c.poly([(left, y), (11, y + 1), (20, y + 1), (right, y),
                (right, y + 2), (20, y + 4), (11, y + 4), (left, y + 2)], band[0])
        c.line(left, y + 1, 11, y + 2, band[2])
        c.line(11, y + 2, 20, y + 2, band[1])
        c.line(20, y + 2, right - 1, y + 1, band[1])
        c.px(8, y + 1, band[3])
        c.px(16, y + 2, band[3])
        c.px(22, y + 2, band[2])

    c.poly([(7, 8), (9, 6), (13, 5), (19, 5), (23, 6), (24, 8),
            (22, 11), (18, 12), (12, 12), (8, 10)], wood[4])
    c.poly([(9, 8), (13, 6), (19, 6), (22, 8), (21, 10), (17, 11),
            (12, 11), (9, 10)], wood[2])
    c.line(11, 8, 20, 8, wood[1])
    c.line(12, 10, 20, 10, wood[1])
    c.px(17, 8, band[0])
    c.px(17, 9, wood[4])
    c.outline(k=0.4)
    return c


def crate(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 28, 12, 3, 70)
    c.rect(5, 8, 26, 13, p[4]); c.rect(5, 14, 26, 28, p[2])
    c.line(6, 15, 25, 27, p[3]); c.line(6, 27, 25, 15, p[1])
    c.rect(5, 14, 26, 14, p[1]); c.rect(5, 28, 26, 28, p[0])
    c.vline(5, 14, 28, p[3]); c.vline(26, 14, 28, p[0])
    c.outline(k=0.4)
    return c


def hearth(name, col, forge=False):
    c = new(40, 32)
    stone = ramp((120, 110, 100, 255), 5, 0.3)
    c.rect(2, 10, 29, 36, stone[2])
    for y in range(10, 37, 4):
        for x in range(2 + (y // 4 % 2) * 3, 30, 6):
            c.px(x, y, stone[0])
    c.rect(2, 8, 29, 10, stone[4])
    c.rect(7, 20, 24, 35, (30, 20, 18, 255))
    fire = [(255, 230, 120, 255), (255, 160, 40, 255), (220, 70, 20, 255)]
    rng = R(name)
    for y in range(24, 35):
        for x in range(9, 23):
            d = abs(x - 16) / 7 + (35 - y) / 12
            if d < 1 and rng.random() < 0.9:
                c.px(x, y, fire[0] if d < 0.35 else fire[1] if d < 0.7 else fire[2])
    c.rect(9, 33, 23, 35, (80, 50, 30, 255))
    if forge:
        c.rect(26, 26, 31, 35, (60, 60, 64, 255))
    c.outline(k=0.4)
    return c


def weapon_rack(name, col):
    c = new(40, 32)
    p = wood_pal(col)
    c.rect(4, 30, 27, 33, p[2]); c.rect(4, 12, 27, 14, p[3])
    c.vline(5, 12, 36, p[1]); c.vline(26, 12, 36, p[0])
    steel = [(200, 205, 210, 255), (150, 155, 165, 255)]
    for i, x in enumerate((9, 14, 19, 23)):
        c.vline(x, 4, 31, steel[i % 2]); c.vline(x + 1, 6, 31, steel[1])
        c.rect(x - 1, 22, x + 2, 23, (120, 90, 50, 255))
    c.outline(k=0.4)
    return c


def herbs_hanging(name, col):
    c = new(40, 32)
    p = wood_pal('#5a3a1a')
    c.rect(2, 6, 29, 8, p[3]); c.vline(3, 6, 36, p[2]); c.vline(28, 6, 36, p[1])
    rng = R(name)
    for x in range(6, 27, 4):
        hc = hsv_shift(hx(col), rng.uniform(-0.05, 0.05), 0, rng.uniform(-0.1, 0.1))
        ln = rng.randint(8, 14)
        c.vline(x, 9, 11, (150, 130, 90, 255))
        for y in range(12, 12 + ln):
            w = 1 if y < 14 else 2
            for dx in range(-w + 1, w):
                c.px(x + dx, y, mul(hc, 1.15 if dx < 0 else 0.85))
    c.outline(k=0.4)
    return c


def haystack(name, col):
    c = new(32, 32)
    rng = R(name)
    c.shadow(16, 28, 13, 3, 70)
    m = c.ellipse_mask(16, 20, 13, 10)
    m[29:, :] = False
    c.shaded(m, ramp(hx(col), 5, 0.35), 16, 18, 13, 10)
    for _ in range(40):
        x, y = rng.randint(4, 28), rng.randint(11, 28)
        if c.opaque(x, y):
            c.line(x, y, x + rng.choice([-2, 2]), y + 1, mul(hx(col), rng.choice([0.75, 1.2])))
    c.outline(k=0.4)
    return c


def throne(name, col):
    c = new(48, 32)
    gold = ramp(hx(col), 5, 0.4)
    red = ramp((140, 30, 40, 255), 4, 0.3)
    c.shadow(16, 44, 13, 3, 80)
    c.rect(7, 4, 24, 30, gold[2]); c.rect(9, 7, 22, 28, red[2]); c.vline(9, 7, 28, red[3])
    c.px(15, 2, gold[4]); c.px(16, 2, gold[4]); c.rect(14, 3, 17, 4, gold[3])
    c.rect(5, 28, 26, 34, gold[3]); c.rect(8, 29, 23, 33, red[3])
    c.rect(4, 22, 7, 36, gold[2]); c.rect(24, 22, 27, 36, gold[1])
    c.rect(6, 35, 25, 42, gold[1]); c.hline(6, 25, 35, gold[3])
    c.outline(k=0.35)
    return c


def pillar(name, col, broken=False):
    c = new(56, 32)
    pal = ramp(hx(col), 5, 0.32)
    c.shadow(16, 52, 10, 3, 80)
    top = 18 if broken else 4
    c.rect(8, 48, 23, 53, pal[2]); c.hline(8, 23, 48, pal[4])
    for y in range(top + 4, 48):
        for x in range(10, 22):
            t = (x - 10) / 12
            i = 4 if t < 0.2 else 3 if t < 0.45 else 2 if t < 0.75 else 1
            if (x - 10) % 3 == 2:
                i = max(0, i - 1)
            c.px(x, y, pal[i])
    if broken:
        rng = R(name)
        for x in range(10, 22):
            for y in range(top, top + 4 + rng.randint(0, 4)):
                c.a[y, x] = (0, 0, 0, 0)
        c.rect(3, 50, 6, 53, pal[2]); c.rect(25, 51, 28, 53, pal[1])
    else:
        c.rect(7, top, 24, top + 4, pal[3]); c.hline(7, 24, top, pal[4])
    c.outline(k=0.35)
    return c


def banner(name, col):
    c = new(48, 32)
    pole = ramp((110, 80, 50, 255), 4, 0.3)
    c.shadow(16, 45, 6, 2, 80)
    c.vline(15, 2, 45, pole[2]); c.vline(16, 2, 45, pole[1])
    c.px(15, 1, (220, 190, 90, 255)); c.px(16, 1, (200, 170, 70, 255))
    pal = ramp(hx(col), 5, 0.3)
    c.hline(10, 22, 5, pole[3])
    for y in range(6, 30):
        for x in range(10, 23):
            if y > 25 and abs(x - 16) < (y - 25) * 1.6:
                continue
            c.px(x, y, pal[3] if x < 13 else (pal[2] if x < 20 else pal[1]))
    # godło
    c.ellipse(16.5, 15, 3.5, 3.5, (220, 190, 90, 255)); c.ellipse(16.5, 15, 1.5, 1.5, pal[2])
    c.outline(k=0.4)
    return c


def brazier(name, col):
    c = new(40, 32)
    iron = ramp((80, 75, 75, 255), 4, 0.3)
    c.shadow(16, 37, 7, 2, 80)
    c.line(11, 37, 14, 26, iron[1]); c.line(21, 37, 18, 26, iron[0]); c.vline(16, 26, 37, iron[2])
    c.rect(9, 20, 23, 26, iron[2]); c.hline(9, 23, 20, iron[3])
    rng = R(name)
    fire = [(255, 240, 160, 255), (255, 170, 50, 255), (230, 80, 20, 255)]
    for y in range(6, 20):
        for x in range(10, 23):
            d = abs(x - 16) / 6.5 + (20 - y) / 14 + rng.uniform(-0.1, 0.15)
            if d < 1:
                c.px(x, y, fire[0] if d < 0.4 else fire[1] if d < 0.72 else fire[2])
    c.outline(k=0.4)
    return c


def stall(name, col):
    c = new(48, 32)
    p = wood_pal('#7a5530')
    aw = [hx(col), (230, 220, 200, 255)]
    c.vline(3, 10, 44, p[2]); c.vline(28, 10, 44, p[1])
    for x in range(1, 31):
        cc = aw[(x // 4) % 2]
        for y in range(6, 16):
            c.px(x, y, mul(cc, 1.0 if y < 13 else 0.8))
        if (x // 4) % 2 == 0:
            c.px(x, 16, mul(cc, 0.8))
    c.rect(2, 30, 29, 34, p[3]); c.rect(2, 35, 29, 42, p[1])
    rng = R(name)
    for x in range(4, 27, 4):
        c.ellipse(x + 1.5, 29, 1.7, 1.5, rng.choice([(200, 60, 40, 255), (230, 180, 60, 255), (110, 160, 60, 255), (160, 100, 50, 255)]))
    c.outline(k=0.4)
    return c


def tent(name, col):
    c = new(40, 32)
    pal = ramp(hx(col), 5, 0.3)
    c.shadow(16, 36, 15, 3, 80)
    for y in range(4, 37):
        w = (y - 4) * 0.45
        for x in range(int(16 - w), int(16 + w) + 1):
            c.px(x, y, pal[3] if x < 16 else pal[1])
    for y in range(20, 37):
        w = (y - 20) * 0.3
        for x in range(int(16 - w), int(16 + w) + 1):
            c.px(x, y, (40, 30, 26, 255))
    c.vline(16, 1, 5, (90, 70, 40, 255))
    c.outline(k=0.35)
    return c


def boat(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    m = c.ellipse_mask(16, 14, 15, 9) & ~c.ellipse_mask(16, 4, 17, 7)
    c.shaded(m, p, 16, 18, 15, 9)
    c.ellipse(16, 15, 12, 4, p[1]); c.hline(6, 26, 15, p[3])
    c.line(10, 16, 22, 14, (140, 110, 70, 255))
    c.outline(k=0.4)
    return c


def coffin(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 27, 9, 2, 80)
    pts = [(12, 2), (20, 2), (23, 8), (21, 28), (11, 28), (9, 8)]
    c.poly(pts, p[2])
    c.poly([(12, 3), (16, 3), (16, 27), (11, 27), (10, 8)], p[3])
    c.vline(16, 6, 16, (200, 180, 120, 255)); c.hline(14, 18, 9, (200, 180, 120, 255))
    c.outline(k=0.4)
    return c


def candles(name, col):
    c = new(32, 32)
    rng = R(name)
    wax = ramp((230, 220, 190, 255), 4, 0.25)
    for x, h in ((10, 9), (14, 13), (18, 7), (21, 11)):
        y0 = 26 - h
        c.rect(x, y0, x + 1, 26, wax[2]); c.vline(x, y0, 26, wax[3])
        c.px(x, y0 - 1, (255, 220, 120, 255)); c.px(x, y0 - 2, (255, 250, 200, 255)); c.px(x + 1, y0 - 1, (255, 170, 60, 255))
    c.ellipse(16, 27, 9, 2, (200, 190, 160, 150))
    return c


def mine_cart(name, col):
    c = new(32, 32)
    iron = ramp(hx(col), 5, 0.3)
    c.shadow(16, 28, 12, 2, 80)
    c.poly([(4, 10), (28, 10), (25, 24), (7, 24)], iron[2])
    c.hline(4, 28, 10, iron[4]); c.hline(7, 25, 24, iron[0])
    for _ in range(6):
        rng = R(name)
    c.ellipse(16, 10, 10, 3, (60, 55, 50, 255))
    c.px(12, 9, (150, 110, 80, 255)); c.px(18, 8, (170, 120, 80, 255))
    c.ellipse(9, 26, 2.5, 2.5, (40, 40, 40, 255)); c.ellipse(23, 26, 2.5, 2.5, (40, 40, 40, 255))
    c.outline(k=0.4)
    return c


def support_beam(name, col):
    c = new(48, 32)
    p = wood_pal(col)
    c.rect(4, 2, 27, 7, p[3]); c.hline(4, 27, 2, p[4])
    c.rect(5, 8, 9, 46, p[2]); c.vline(5, 8, 46, p[3])
    c.rect(22, 8, 26, 46, p[1]); c.vline(26, 8, 46, p[0])
    c.line(10, 9, 14, 13, p[2]); c.line(21, 9, 17, 13, p[1])
    c.outline(k=0.4)
    return c


def statue(name, col, lanar=False):
    c = new(56, 32)
    pal = ramp(hx(col), 5, 0.36)
    c.shadow(16, 52, 11, 3, 80)
    ped = ramp((110, 105, 100, 255), 4, 0.3)
    c.rect(6, 42, 25, 53, ped[2]); c.hline(6, 25, 42, ped[3]); c.vline(25, 42, 53, ped[0])
    # postać
    body = c.mask_poly([(11, 41), (21, 41), (20, 22), (12, 22)])
    c.shaded(body, pal, 16, 31, 6, 11)
    c.blob(16, 17, 4, 4.5, pal)
    c.shaded(c.mask_poly([(10, 23), (12, 22), (10, 36), (8, 35)]), pal)
    c.shaded(c.mask_poly([(20, 22), (22, 23), (25, 12), (23, 11)]), pal)  # ręka uniesiona
    if lanar:
        c.vline(24, 4, 41, (200, 220, 240, 255)); c.ellipse(24, 4, 2, 2, (120, 220, 255, 255))
        c.px(16, 15, (140, 230, 255, 255))  # trzecie oko
    else:
        c.vline(24, 2, 13, (190, 190, 195, 255)); c.hline(22, 26, 12, (160, 160, 165, 255))
    c.outline(k=0.35)
    return c


def weathered_statue(name, col):
    """Zwykły, zniszczony posąg (piwnice, kanały, dawne twierdze) – bez lanarskiego trzeciego oka i blasku."""
    c = new(56, 32)
    rng = R(name)
    pal = ramp(hx(col), 5, 0.36)
    c.shadow(16, 52, 11, 3, 80)
    ped = ramp((104, 98, 90, 255), 4, 0.3)
    c.rect(6, 42, 25, 53, ped[2]); c.hline(6, 25, 42, ped[3]); c.vline(25, 42, 53, ped[0])
    for y in range(42, 46):   # odłupany narożnik cokołu
        for x in range(6, 6 + (46 - y)):
            c.a[y, x] = 0
    body = c.mask_poly([(10, 41), (22, 41), (20, 22), (12, 22)])
    c.shaded(body, pal, 16, 31, 6, 11)
    c.blob(15, 18, 3.5, 4, pal)                                          # starta, krzywa głowa
    c.shaded(c.mask_poly([(10, 23), (12, 22), (10, 36), (8, 35)]), pal)  # ręka wzdłuż ciała
    c.shaded(c.mask_poly([(20, 22), (23, 23), (23, 28), (21, 28)]), pal)  # ręka urwana w łokciu
    crack = mul(pal[0], 0.7)
    c.line(14, 24, 17, 30, crack); c.line(17, 30, 15, 35, crack); c.line(19, 26, 21, 29, crack); c.line(16, 15, 14, 19, crack)
    for _ in range(16):                                                  # zacieki i mech
        x, y = rng.randint(8, 24), rng.randint(16, 52)
        if c.opaque(x, y):
            c.px(x, y, (88, 104, 70, 255) if rng.random() < 0.6 else (70, 66, 60, 255))
    c.blob(28, 51, 1.8, 1.3, ped); c.blob(3, 52, 1.5, 1.1, ped)          # odłamki u stóp
    c.outline(k=0.35)
    return c


def menhir(name, col):
    c = new(48, 32)
    rng = R(name)
    pal = ramp(hx(col), 5, 0.36)
    c.shadow(16, 44, 9, 3, 80)
    m = c.mask_poly([(11, 44), (21, 44), (22, 14), (18, 5), (13, 7), (10, 16)])
    c.shaded(m, pal, 15, 22, 7, 20)
    rune = (120, 200, 160, 255)
    for y in (16, 22, 28, 34):
        x = 15 + rng.choice([-1, 0, 1])
        c.px(x, y, rune); c.px(x + 1, y + 1, rune); c.px(x - 1, y + 1, rune); c.px(x, y + 2, mul(rune, 0.7))
    for _ in range(10):
        x, y = rng.randint(10, 21), rng.randint(8, 42)
        if c.opaque(x, y):
            c.px(x, y, (100, 120, 80, 255))
    c.outline(k=0.35)
    return c


def gravestone(name, col):
    c = new(32, 32)
    pal = ramp(hx(col), 5, 0.33)
    c.shadow(16, 28, 8, 2, 80)
    m = c.ellipse_mask(16, 12, 7, 6) | c.mask_poly([(9, 12), (23, 12), (23, 27), (9, 27)])
    c.shaded(m, pal, 15, 15, 8, 12)
    c.hline(12, 19, 11, pal[1]); c.vline(15, 8, 16, pal[1]); c.vline(16, 8, 16, pal[0])
    c.rect(7, 26, 25, 28, (80, 70, 60, 255))
    c.outline(k=0.35)
    return c


def bones(name, col):
    c = new(32, 32)
    rng = R(name)
    b = hx(col); sh = mul(b, 0.7)
    for _ in range(4):
        x, y = rng.randint(6, 22), rng.randint(14, 26)
        ln = rng.randint(5, 8); d = rng.choice([(1, 0), (1, 1), (1, -1)])
        for k in range(ln):
            c.px(x + d[0] * k, y + d[1] * k, b); c.px(x + d[0] * k, y + d[1] * k + 1, sh)
        c.px(x - 1, y - 1, b); c.px(x - 1, y + 1, b)
    c.ellipse(12, 15, 3.5, 3, b); c.px(11, 15, (30, 20, 20, 255)); c.px(13, 15, (30, 20, 20, 255)); c.hline(11, 13, 18, sh)
    c.outline(k=0.4)
    return c


def dragon_skull(name, col):
    c = new(32, 48)
    b = ramp(hx(col), 5, 0.33)
    c.shadow(24, 28, 20, 3, 80)
    m = c.ellipse_mask(15, 16, 11, 9) | c.mask_poly([(20, 12), (44, 17), (43, 24), (20, 24)])
    c.shaded(m, b, 22, 17, 20, 9)
    c.ellipse(14, 15, 3, 3, (30, 20, 20, 255)); c.ellipse(28, 17, 2, 1.5, (40, 30, 30, 255))
    for x in range(24, 43, 3):
        c.vline(x, 24, 27, b[4]); c.px(x, 28, b[2])
    c.line(10, 9, 3, 2, b[3]); c.line(11, 9, 4, 2, b[2]); c.line(15, 8, 13, 0, b[3])
    c.outline(k=0.35)
    return c


def golden_stump(name, col):
    c = new(32, 32)
    rng = R(name)
    pal = ramp(hx(col), 5, 0.35)
    c.shadow(16, 27, 12, 3, 80)
    m = c.mask_poly([(6, 26), (26, 26), (24, 12), (8, 12)])
    c.shaded(m, pal, 16, 18, 10, 9)
    c.ellipse(16, 12, 8, 3, pal[4]); c.ellipse(16, 12, 5, 2, pal[2]); c.ellipse(16, 12, 2, 1, pal[4])
    for x, d in ((5, -1), (27, 1)):
        c.line(x, 26, x + d * 3, 28, pal[1])
    for _ in range(10):
        x, y = rng.randint(7, 25), rng.randint(14, 25)
        c.px(x, y, (255, 240, 170, 255))
    c.outline(k=0.35)
    return c


def rubble(name, col):
    c = new(32, 32)
    rng = R(name)
    for _ in range(9):
        x, y = rng.randint(5, 26), rng.randint(14, 27)
        r = rng.uniform(1.5, 3.5)
        c.blob(x, y, r, r * 0.8, ramp(hsv_shift(hx(col), 0, 0, rng.uniform(-0.1, 0.1)), 4, 0.35))
    c.outline(k=0.4)
    return c


def ice_spike(name, col):
    c = new(40, 32)
    pal = ramp(hx(col), 5, 0.3)
    for (x0, h, w) in ((16, 34, 5), (9, 20, 3), (23, 24, 3)):
        for y in range(38 - h, 38):
            ww = (y - (38 - h)) / h * w
            for x in range(int(x0 - ww), int(x0 + ww) + 1):
                c.px(x, y, pal[4] if x < x0 - ww / 3 else (pal[3] if x < x0 + ww / 3 else pal[1]))
    c.outline(k=0.5)
    return c


def obsidian(name, col):
    c = new(32, 32)
    pal = ramp(hx(col), 5, 0.5)
    c.shadow(16, 28, 10, 2, 90)
    c.poly([(8, 28), (12, 12), (17, 6), (22, 14), (25, 28)], pal[1])
    c.poly([(12, 12), (17, 6), (16, 28), (8, 28)], pal[3])
    c.line(17, 7, 16, 27, (130, 100, 170, 255))
    c.outline(k=0.6)
    return c


def web(name, col):
    c = new(32, 32)
    w = (230, 230, 230, 170)
    cx, cy = 16, 16
    for a in range(8):
        ang = a * math.pi / 4
        c.line(cx, cy, cx + math.cos(ang) * 15, cy + math.sin(ang) * 15, w)
    for r in (4, 8, 12):
        pts = [(cx + math.cos(a * math.pi / 4) * r, cy + math.sin(a * math.pi / 4) * r) for a in range(9)]
        for i in range(8):
            c.line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], w)
    return c


def mushroom_small(name, col):
    return tree(name, 'mushroom', col)


# ------------------------------------------------------------------ życie osad
def iron_lantern(c, x, y, glass=None):
    iron = ramp((70, 66, 64, 255), 4, 0.3)
    if glass is None:
        glass = [(255, 246, 200, 255), (255, 214, 120, 255), (240, 160, 60, 255)]
    c.poly([(x - 5, y + 5), (x + 5, y + 5), (x + 3, y + 2), (x - 3, y + 2)], iron[2])
    c.px(x, y, iron[3]); c.px(x, y + 1, iron[2])
    c.rect(x - 4, y + 6, x + 4, y + 13, iron[1])
    c.rect(x - 3, y + 7, x + 3, y + 12, glass[1])
    c.rect(x - 1, y + 8, x + 1, y + 11, glass[0]); c.hline(x - 3, x + 3, y + 12, glass[2])
    c.vline(x, y + 6, y + 13, iron[1])
    c.hline(x - 5, x + 5, y + 14, iron[2])


def lamp_post(name, col):
    c = new(48, 32)
    iron = ramp((70, 66, 64, 255), 4, 0.3)
    c.shadow(16, 45, 5, 2, 80)
    c.rect(14, 40, 18, 45, iron[1]); c.hline(13, 19, 45, iron[0])
    c.rect(15, 14, 16, 40, iron[2]); c.vline(17, 14, 40, iron[0])
    iron_lantern(c, 16, 3)
    c.outline(k=0.4)
    return c


def wood_pile(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    rng = R(name)
    c.shadow(16, 28, 13, 3, 70)
    rows = [(26, 6), (21, 5), (16, 4)]
    for ri, (y, n) in enumerate(rows):
        x0 = 4 + ri * 3
        for i in range(n):
            cx = x0 + i * 5 + 2
            c.ellipse(cx, y, 2.6, 2.6, p[1]); c.ellipse(cx, y, 1.8, 1.8, mix(p[3], (220, 190, 140, 255), 0.4)); c.px(cx, y, p[2])
            if rng.random() < 0.5: c.px(cx - 1, y - 1, p[4])
    c.outline(k=0.4)
    return c


def cart(name, col):
    c = new(32, 40)
    p = wood_pal(col)
    c.shadow(20, 28, 17, 3, 80)
    c.line(30, 20, 39, 24, p[1]); c.line(30, 21, 39, 25, p[0])
    c.rect(4, 12, 30, 21, p[2]); c.hline(4, 30, 12, p[4]); c.hline(4, 30, 21, p[0])
    for x in (4, 12, 20, 30):
        c.vline(x, 12, 21, p[1])
    c.rect(6, 8, 28, 12, (190, 160, 90, 255)); c.hline(7, 27, 8, (220, 196, 120, 255))
    for wx in (9, 25):
        c.ellipse(wx, 24, 5, 5, p[0]); c.ellipse(wx, 24, 3.6, 3.6, p[2]); c.ellipse(wx, 24, 1.3, 1.3, (60, 60, 60, 255))
        c.line(wx - 3, 24, wx + 3, 24, p[1]); c.line(wx, 21, wx, 27, p[1])
    c.outline(k=0.4)
    return c


def trough(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 27, 13, 3, 70)
    c.poly([(3, 15), (29, 15), (27, 26), (5, 26)], p[2])
    c.hline(3, 29, 15, p[4]); c.hline(5, 27, 26, p[0])
    c.rect(5, 16, 27, 18, (60, 110, 150, 255)); c.hline(7, 15, 16, (150, 200, 230, 255))
    for x in (8, 16, 24):
        c.vline(x, 19, 26, p[1])
    c.outline(k=0.4)
    return c


def hedge(name, col):
    c = new(32, 32)
    rng = R(name)
    c.shadow(16, 28, 15, 3, 70)
    foliage(c, [(8, 18, 8, 8), (16, 17, 8, 9), (24, 18, 8, 8)], hx(col), rng)
    for x in range(1, 31):
        for y in range(10, 28):
            if c.opaque(x, y) and y > 26: c.px(x, y, mul(hx(col), 0.6))
    c.outline(k=0.3)
    return c


def training_dummy(name, col):
    c = new(40, 32)
    p = wood_pal('#6a4a2a')
    straw = ramp(hx(col), 5, 0.35)
    c.shadow(16, 37, 6, 2, 80)
    c.rect(15, 20, 17, 37, p[2])
    c.rect(7, 16, 25, 18, p[1])
    m = c.ellipse_mask(16, 22, 6, 8); c.shaded(m, straw, 16, 21, 6, 8)
    c.ellipse(16, 10, 4, 4, straw[2]); c.ellipse(15, 9, 2, 2, straw[3])
    c.line(13, 18, 19, 26, (150, 40, 30, 255)); c.line(19, 18, 13, 26, (150, 40, 30, 255))
    c.outline(k=0.4)
    return c


def garden(name, col):
    """Grządka warzywna: pulchna ziemia i rzędy roślin (kapusta, marchew, cebula)."""
    c = new(32, 32)
    rng = R(name)
    leaf = ramp(hx(col), 5, 0.4)
    for row in range(3):
        y = 7 + row * 10
        kind = rng.randint(0, 2)
        for i in range(4 if kind == 0 else 5):
            x = 5 + i * (7 if kind == 0 else 6) + rng.randint(-1, 1)
            if kind == 0:   # kapusta: zaokrąglone kępy
                c.ellipse(x + 0.5, y + 4, 3.2, 2.6, leaf[1]); c.ellipse(x, y + 3, 2.4, 2, leaf[2]); c.ellipse(x - 0.5, y + 2.5, 1.3, 1.1, leaf[4])
            elif kind == 1:  # marchew: pierzaste natki
                for dx in (-1, 0, 1):
                    c.line(x, y + 5, x + dx * 2, y + 1, leaf[2 + (dx == 0)])
                c.px(x, y + 6, (220, 120, 40, 255))
            else:            # cebula / sałata: drobne liście
                c.line(x, y + 5, x - 1, y + 1, leaf[3]); c.line(x, y + 5, x + 1, y + 2, leaf[2]); c.px(x, y + 6, (225, 215, 170, 255))
    return c


def well_bucket(name, col):
    c = new(32, 32)
    p = wood_pal(col)
    c.shadow(16, 26, 6, 2, 70)
    c.poly([(11, 17), (21, 17), (20, 26), (12, 26)], p[2]); c.hline(11, 21, 17, p[4])
    c.hline(12, 20, 20, (80, 80, 85, 255)); c.hline(12, 20, 24, (80, 80, 85, 255))
    c.ellipse(16, 17, 5, 1.5, (60, 100, 140, 255))
    c.line(11, 17, 16, 12, (90, 90, 95, 255)); c.line(21, 17, 16, 12, (90, 90, 95, 255))
    c.outline(k=0.4)
    return c


def build(tiles):
    TREES = {'tree_oak': 'oak', 'tree_birch': 'birch', 'tree_pine': 'pine', 'tree_snow': 'snow', 'tree_dead': 'dead', 'tree_willow': 'willow',
             'tree_gold': 'gold', 'tree_jungle': 'jungle', 'tree_palm': 'palm', 'tree_ebony': 'ebony', 'mushroom_giant': 'mushroom'}
    WALLS = {'wall_wood': 'wood', 'wall_stone': 'stone', 'wall_sandstone': 'sandstone', 'wall_ice': 'ice', 'crypt_wall': 'crypt', 'ruin_wall': 'ruin', 'ruin_wall_sand': 'ruin_sand'}
    F = {'bush': bush, 'reeds': reeds, 'crops': crops, 'flowers_blue': flowers, 'stalagmite': stalagmite, 'cactus': cactus, 'dune': dune,
         'palisade': palisade, 'fence': fence, 'table': table, 'chair': chair, 'bench': bench, 'counter': counter, 'shelf': shelf, 'barrel': barrel,
         'crate': crate, 'weapon_rack': weapon_rack, 'herbs_hanging': herbs_hanging, 'haystack': haystack, 'throne': throne, 'banner': banner,
         'brazier': brazier, 'stall': stall, 'tent': tent, 'boat': boat, 'coffin': coffin, 'candles': candles, 'mine_cart': mine_cart,
         'support_beam': support_beam, 'menhir': menhir, 'gravestone': gravestone, 'bones': bones, 'dragon_skull': dragon_skull,
         'golden_stump': golden_stump, 'rubble': rubble, 'ice_spike': ice_spike, 'obsidian': obsidian, 'web': web,
         'lamp_post': lamp_post, 'wood_pile': wood_pile, 'cart': cart, 'trough': trough, 'flowers_red': flowers, 'flowers_yellow': flowers,
         'hedge': hedge, 'training_dummy': training_dummy, 'garden': garden, 'well_bucket': well_bucket}
    n = 0
    for t in tiles:
        if not t['feature']:
            continue
        tid, col = t['id'], t['color']
        if tid in TREES:
            for v in range(3):
                c = tree(tid + str(v), TREES[tid], col)
                c.save('tiles', tid if v == 0 else tid + '_' + str(v)); n += 1
            continue
        if tid in WALLS:
            c = wall(tid, col, WALLS[tid]); c.save('tiles', tid); n += 1
            continue
        if tid.endswith('_window'):
            b = tid[:-7]
            c = wall(tid, col, WALLS.get(b, 'stone'), window=True); c.save('tiles', tid); n += 1
            continue
        if tid in CLIFFS:
            for v in range(3):
                c = cliff_tile(tid, col, 0, v); c.save('tiles', tid if v == 0 else tid + '_' + str(v)); n += 1
            continue
        if tid in ('rock', 'boulder'):
            for v in range(3):
                c = rock(tid + str(v), col, tid == 'boulder'); c.save('tiles', tid if v == 0 else tid + '_' + str(v)); n += 1
            continue
        if tid in ('pillar', 'ruin_pillar'):
            c = pillar(tid, col, tid == 'ruin_pillar'); c.save('tiles', tid); n += 1; continue
        if tid in ('statue', 'lanar_statue'):
            c = statue(tid, col, tid == 'lanar_statue'); c.save('tiles', tid); n += 1; continue
        if tid == 'weathered_statue':
            weathered_statue(tid, col).save('tiles', tid); n += 1; continue
        if tid in ('hearth', 'forge'):
            c = hearth(tid, col, tid == 'forge'); c.save('tiles', tid); n += 1; continue
        if tid in SETTLEMENT_FEATURES:
            SETTLEMENT_FEATURES[tid](tid, col).save('tiles', tid); n += 1; continue
        if tid in F:
            vars_ = 2 if tid in ('bush', 'reeds', 'flowers_blue', 'flowers_red', 'flowers_yellow', 'rubble', 'bones', 'hedge') else 1
            for v in range(vars_):
                c = F[tid](tid + (str(v) if v else ''), col)
                c.save('tiles', tid if v == 0 else tid + '_' + str(v)); n += 1
            continue
        print('BRAK grafiki cechy:', tid)
    return n
