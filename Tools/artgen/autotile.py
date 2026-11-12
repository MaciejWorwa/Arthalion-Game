# Arthalion – ściany, skały, palisady i płoty dopasowujące się do sąsiadów (autotile 3/4).
#
# Maska sąsiedztwa: N=1, E=2, S=4, W=8 (bit ustawiony = obok stoi ściana tej samej grupy).
#   <nazwa>_a<maska>.png  32x48 – rzędy 0..15 to „dach” ściany wystający nad kafel, 16..47 to sam kafel.
#   Gdy pod spodem jest ściana (bit S), widać tylko wierzch (ciągły pas), inaczej wierzch + lico ściany.
# WorldView wybiera grafikę sam; brak pliku = stara grafika bez dopasowania.
import math
import numpy as np
from core import *

N, E, S, W = 1, 2, 4, 8
WALLS = {'wall_wood': 'wood', 'wall_stone': 'stone', 'wall_sandstone': 'sandstone', 'wall_ice': 'ice',
         'crypt_wall': 'crypt', 'ruin_wall': 'ruin', 'ruin_wall_sand': 'ruin_sand'}
CLIFFS = ('rock_wall', 'mountain_wall', 'basalt_wall')

# stałe profile krawędzi (okresowe co 32 px, by sąsiednie kafle się łączyły)
JAG = [1, 2, 2, 1, 0, 1, 2, 3, 3, 2, 1, 1, 0, 0, 1, 2, 2, 3, 2, 1, 1, 0, 1, 1, 2, 3, 3, 2, 2, 1, 0, 1]


def jag(i, k=1.0):
    return int(round(JAG[i % 32] * k))


def cap_colors(base, kind):
    if kind == 'ice':
        top = hsv_shift(base, 0, -0.08, 0.06)
    elif kind == 'wood':
        top = mul(base, 0.78)
    elif kind in ('sandstone', 'ruin_sand'):
        top = mul(base, 0.86)
    else:
        top = mul(base, 0.8)
    return ramp(top, 5, 0.2)


def draw_cap(c, kind, base, rng, rows, vertical):
    """Wierzch ściany. rows – zakres rzędów płótna; tekstura liczona od pozycji w świecie (bezszwowo)."""
    tp = cap_colors(base, kind)
    for r in rows:
        wy = (r - 16) % 32  # pozycja w kaflu świata
        for x in range(32):
            if kind == 'wood':
                a, b = (x, wy) if vertical else (wy, x)
                k = a % 8
                i = 3 if k == 0 else (2 if k < 5 else (1 if k < 7 else 0))
                if (b * 7 + a * 3) % 23 == 0:
                    i = max(0, i - 1)
                if b % 16 == (a // 8) * 5 % 16 and k != 0:
                    i = 0  # łączenie belek
            else:
                bw, bh = (16, 8) if not vertical else (8, 16)
                off = ((wy // bh) % 2) * (bw // 2) if not vertical else 0
                offy = ((x // bw) % 2) * (bh // 2) if vertical else 0
                lx, ly = (x + off) % bw, (wy + offy) % bh
                if lx == bw - 1 or ly == bh - 1:
                    i = 0
                elif lx == 0 or ly == 0:
                    i = 3
                else:
                    i = 2 if ((x * 5 + wy * 3) % 11) else 1
                if kind == 'ice' and (x + wy) % 13 == 0:
                    i = 4
            c.px(x, r, tp[i])
    if kind in ('ruin', 'ruin_sand'):
        moss = (86, 112, 62, 255)
        for _ in range(9):
            x, r = rng.randrange(32), rng.choice(list(rows))
            if c.opaque(x, r):
                c.px(x, r, moss)
    return tp


def draw_face(c, kind, base, rng, window):
    """Lico ściany w rzędach 16..47 (jak w features.wall)."""
    pal = ramp(base, 5, 0.25)
    if kind in ('stone', 'crypt', 'sandstone', 'ice', 'ruin', 'ruin_sand'):
        bh = 8 if kind != 'sandstone' else 10
        mortar = mul(base, 0.55)
        c.rect(0, 16, 31, 47, mortar)
        row, y = 0, 16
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
                            if rng.random() < 0.06:
                                i = max(0, i - 1)
                            c.px(xx, yy, sp[i])
                x += bw
            y += bh
            row += 1
        if kind == 'ice':
            for _ in range(5):
                x, y = rng.randint(2, 29), rng.randint(20, 44)
                c.line(x, y, x + 3, y - 3, (240, 252, 255, 220))
        if kind in ('ruin', 'ruin_sand'):
            for _ in range(3):
                x, y = rng.randint(4, 27), rng.randint(20, 40)
                for k in range(rng.randint(4, 8)):
                    c.px(x, y, mul(base, 0.45)); x += rng.choice([-1, 0, 1]); y += 1
            moss = (80, 110, 60, 255)
            for _ in range(8):
                x, y = rng.randint(0, 31), rng.randint(17, 47)
                c.px(x, y, moss)
    else:  # drewno: pionowe bale
        lp = ramp(base, 5, 0.25)
        for x in range(32):
            k = x % 6
            i = 3 if k == 0 else (2 if k < 3 else (1 if k < 5 else 0))
            for y in range(16, 48):
                cc = lp[i]
                if rng.random() < 0.05:
                    cc = lp[max(0, i - 1)]
                c.px(x, y, cc)
        for y in (22, 40):
            c.hline(0, 31, y, lp[0]); c.hline(0, 31, y - 1, lp[3])
    if window:
        wx, wy = 10, 23
        frame = (70, 50, 30, 255) if kind == 'wood' else mul(base, 0.5)
        c.rect(wx - 1, wy - 1, wx + 12, wy + 12, frame)
        c.rect(wx, wy, wx + 11, wy + 11, (40, 58, 78, 255))
        glass = [(232, 212, 140, 255), (212, 192, 122, 255), (200, 176, 110, 255), (190, 166, 100, 255)]
        for k, (gx, gy) in enumerate(((1, 1), (7, 1), (1, 7), (7, 7))):
            c.rect(wx + gx, wy + gy, wx + gx + 3, wy + gy + 3, glass[k])
        c.px(wx + 2, wy + 2, (255, 246, 200, 255))
        c.vline(wx + 5, wy, wy + 11, frame); c.vline(wx + 6, wy, wy + 11, frame)
        c.hline(wx, wx + 11, wy + 5, frame); c.hline(wx, wx + 11, wy + 6, frame)
        c.hline(wx - 2, wx + 13, wy + 13, mul(frame, 1.3))
    # cień pod okapem i u podstawy
    for x in range(32):
        c.px(x, 16, mul(c.get(x, 16), 0.62))
        c.px(x, 17, mul(c.get(x, 17), 0.82))
    c.hline(0, 31, 47, mul(base, 0.4))


def wall_auto(name, col, kind, mask, window=False):
    c = Canvas(32, 48)
    base = hx(col)
    rng = R(name + '_a' + str(mask))
    vertical = bool(mask & (N | S)) and not (mask & (E | W))
    has_face = not (mask & S)
    cap_rows = range(0, 16) if has_face else range(0, 48)
    tp = draw_cap(c, kind, base, rng, cap_rows, vertical)
    if has_face:
        draw_face(c, kind, base, rng, window)
    dark = mul(base, 0.3)
    lit = hsv_shift(tp[4], 0, -0.05, 0.06)
    # krawędzie wierzchu
    if not (mask & N):
        c.hline(0, 31, 0, dark); c.hline(0, 31, 1, lit)
        if kind in ('ruin', 'ruin_sand'):
            for x in range(32):
                for y in range(0, jag(x + 7, 1.6)):
                    c.a[y, x] = (0, 0, 0, 0)
    if has_face:
        c.hline(0, 31, 15, lit)  # krawędź wierzchu od strony patrzącego
    capb = 15 if has_face else 47
    if not (mask & W):
        c.vline(0, 0, capb, dark); c.vline(1, 2 if not (mask & N) else 0, capb, lit)
        if has_face:
            c.vline(0, 16, 47, mul(base, 0.42)); c.vline(1, 18, 46, mul(base, 1.08))
    if not (mask & E):
        c.vline(31, 0, capb, dark); c.vline(30, 2 if not (mask & N) else 0, capb, mul(tp[1], 0.9))
        if has_face:
            c.vline(31, 16, 47, mul(base, 0.32)); c.vline(30, 17, 46, mul(base, 0.7))
    if not (mask & N) and not (mask & W):
        c.px(0, 0, (0, 0, 0, 0))
    if not (mask & N) and not (mask & E):
        c.px(31, 0, (0, 0, 0, 0))
    return c


# ------------------------------------------------------------------ skały (jaskinie, góry)
def cliff_auto(name, col, mask, variant):
    c = Canvas(32, 48)
    base = hx(col)
    pal = ramp(base, 6, 0.42)
    rng = R(name + str(variant) + '_a' + str(mask))
    nrng = R(name + '_noise' + str(variant))
    n = periodic_noise(32, 32, 4, nrng, 3)
    has_face = not (mask & S)
    cap_end = 15 if has_face else 47
    for r in range(0, cap_end + 1):
        wy = (r - 16) % 32
        for x in range(32):
            v = n[wy, x]
            i = 1 + int(v * 2.2)
            if (x + wy) % 2 and (v * 2.2) % 1 > 0.8:
                i += 1
            c.px(x, r, mul(pal[max(0, min(3, i))], 0.82))
    # wypukłości na wierzchu: jaśniejsze od lewej-góry, ciemniejsze od prawej-dołu
    for r in range(1, cap_end):
        wy = (r - 16) % 32
        for x in range(1, 31):
            a = n[wy, x]; b = n[(wy + 1) % 32, (x + 1) % 32]
            if a - b > 0.12:
                c.px(x, r, mul(pal[3], 0.9))
            elif b - a > 0.14:
                c.px(x, r, mul(pal[0], 0.8))
    if has_face:
        prof = [jag(x * 3 + variant * 5) for x in range(32)]
        for x in range(32):
            top = 16
            for y in range(top, 48):
                fy = (y - top) / 32.0
                strata = (x * 5 + ((y + variant * 3) // 6) * 3 + jag(y + x)) % 11
                i = 3 if strata < 4 else (2 if strata < 8 else 1)
                if fy > 0.65:
                    i = max(0, i - 1)
                if rng.random() < 0.06:
                    i = max(0, min(5, i + rng.choice([-1, 1])))
                c.px(x, y, pal[i])
            # nierówna krawędź u góry lica
            c.px(x, 15 - (prof[x] > 2), pal[5])
            c.px(x, 16, pal[0]); c.px(x, 17, mul(pal[1], 0.9))
        for _ in range(4):
            x, y = rng.randint(1, 30), rng.randint(20, 42)
            for k in range(rng.randint(3, 7)):
                c.px(x, y, pal[0]); x += rng.choice([-1, 0, 0, 1]); y += 1
        c.hline(0, 31, 47, mul(base, 0.35))
    outline = mul(base, 0.28)
    if not (mask & N):
        for x in range(32):
            d = jag(x + variant * 11)
            for y in range(0, d):
                c.a[y, x] = (0, 0, 0, 0)
            c.px(x, d, outline); c.px(x, d + 1, pal[5])
    if not (mask & W):
        for r in range(48):
            wy = (r - 16) % 32
            d = jag(wy + 3 + variant * 7)
            for x in range(0, d):
                c.a[r, x] = (0, 0, 0, 0)
            if c.a[r, d, 3]:
                c.px(d, r, outline)
                if c.a[r, d + 1, 3]:
                    c.px(d + 1, r, pal[5] if r <= cap_end else pal[4])
    if not (mask & E):
        for r in range(48):
            wy = (r - 16) % 32
            d = jag(wy + 17 + variant * 5)
            for x in range(32 - d, 32):
                c.a[r, x] = (0, 0, 0, 0)
            if c.a[r, 31 - d, 3]:
                c.px(31 - d, r, outline)
                if c.a[r, 30 - d, 3]:
                    c.px(30 - d, r, pal[1] if r <= cap_end else pal[0])
    return c


# ------------------------------------------------------------------ palisada i płot w pionie
def palisade_v(name, col, bottom):
    c = Canvas(32, 48)
    pal = ramp(hx(col), 5, 0.3)
    for cy in (8, 24, 40):
        if bottom and cy == 40:
            continue
        c.ellipse(16, cy, 6.5, 7, pal[1])
        c.ellipse(15.5, cy - 0.5, 5, 5.5, pal[3])
        c.ellipse(15.5, cy - 0.5, 3, 3.2, pal[2])
        c.px(15, cy - 1, pal[4])
    if bottom:
        for x in range(10, 23):
            lx = x - 10
            k = 3 if lx < 3 else (2 if lx < 8 else (1 if lx < 11 else 0))
            for y in range(31, 48):
                c.px(x, y, pal[k])
        c.ellipse(16, 30, 6.5, 4, pal[3]); c.ellipse(15.5, 29.5, 4, 2.5, pal[4])
        c.hline(10, 22, 47, mul(hx(col), 0.4))
    c.outline(k=0.35)
    return c


def fence_v(name, col):
    c = Canvas(32, 32)
    pal = ramp(hx(col), 4, 0.3)
    for x in (13, 18):
        c.vline(x, 0, 31, pal[2]); c.vline(x + 1, 0, 31, pal[0])
        c.vline(x - 1 if x == 13 else x, 0, 31, pal[3]) if x == 13 else None
    for py in (4, 20):
        c.rect(14, py, 17, py + 7, pal[2]); c.vline(17, py, py + 7, pal[0]); c.hline(14, 17, py, pal[3])
    c.outline(k=0.4)
    return c


# ------------------------------------------------------------------ drzwi z nadprożem pasującym do ścian
def door(name, wallcol, kind, open_, side=False):
    c = Canvas(32, 48)
    base = hx(wallcol)
    rng = R(name)
    wood = hx('#7a5230') if kind == 'wood' else hx('#5e4a36')
    wp = ramp(wood, 5, 0.28)
    iron = (58, 56, 60, 255)
    bars = kind == 'bars'
    if bars:
        kind = 'stone'
    if not side:
        tp = draw_cap(c, kind, base, rng, range(0, 16), False)
        dark = mul(base, 0.3)
        c.hline(0, 31, 0, dark); c.hline(0, 31, 1, hsv_shift(tp[4], 0, -0.05, 0.06)); c.hline(0, 31, 15, hsv_shift(tp[4], 0, -0.05, 0.06))
        fr = ramp(mul(base, 0.9) if kind != 'wood' else hx('#5a3d22'), 4, 0.3)
        # ościeżnica
        c.rect(0, 16, 3, 47, fr[2]); c.vline(0, 16, 47, fr[0]); c.vline(3, 16, 47, fr[1])
        c.rect(28, 16, 31, 47, fr[2]); c.vline(31, 16, 47, fr[0]); c.vline(28, 16, 47, fr[3])
        c.rect(0, 16, 31, 19, fr[2]); c.hline(0, 31, 19, fr[0]); c.hline(0, 31, 16, fr[3])
        if open_:
            # ciemne wnętrze, światło na progu, skrzydło uchylone do środka
            for y in range(20, 48):
                t = (y - 20) / 27
                c.hline(4, 27, y, mix((14, 11, 10, 255), (52, 40, 30, 255), t * t))
            for y in range(20, 46):
                if bars:
                    c.px(24, y, iron); c.px(26, y, iron)
                    if y % 4 == 0: c.hline(24, 27, y, (110, 108, 114, 255))
                else:
                    c.px(24, y, wp[1]); c.px(25, y, wp[2]); c.px(26, y, wp[3]); c.px(27, y, wp[2])
            c.hline(4, 27, 47, mul(wood, 0.55))
        elif bars:
            # krata celi: ciemne wnętrze, pionowe pręty i dwie poprzeczki z nitami
            for y in range(20, 48):
                t = (y - 20) / 27
                c.hline(4, 27, y, mix((18, 15, 14, 255), (44, 38, 34, 255), t))
            for x in range(6, 27, 4):
                c.vline(x, 20, 46, iron); c.vline(x + 1, 20, 46, (110, 108, 114, 255))
            for y in (24, 38):
                c.hline(4, 27, y, (80, 78, 84, 255)); c.hline(4, 27, y + 1, mul(iron, 0.7))
            c.rect(23, 30, 25, 33, (90, 86, 80, 255)); c.px(24, 31, (20, 20, 20, 255))
        else:
            for x in range(4, 28):
                k = (x - 4) % 6
                i = 3 if k == 0 else (2 if k < 4 else 1)
                for y in range(20, 48):
                    cc = wp[i]
                    if rng.random() < 0.05:
                        cc = wp[max(0, i - 1)]
                    c.px(x, y, cc)
            for y in (24, 41):
                c.hline(4, 27, y, iron); c.hline(4, 27, y + 1, mul(iron, 0.7))
                for x in (6, 25):
                    c.px(x, y, (120, 116, 110, 255))
            c.rect(22, 32, 23, 34, (212, 170, 60, 255)); c.px(22, 32, (250, 220, 120, 255))
            c.hline(4, 27, 47, mul(wood, 0.45))
    else:
        # drzwi w ścianie bocznej: widać próg i skrzydło z boku
        fr = ramp(mul(base, 0.9) if kind != 'wood' else hx('#5a3d22'), 4, 0.3)
        c.rect(8, 16, 23, 47, mul(fr[0], 0.9))
        c.rect(9, 17, 22, 46, (40, 32, 26, 200))
        if bars:
            # krata w ścianie bocznej – pręty widziane z boku
            x0 = 10 if open_ else 14
            c.vline(x0, 14, 46, iron); c.vline(x0 + 3, 14, 46, iron)
            for y in range(16, 46, 4):
                c.hline(x0, x0 + 3, y, (110, 108, 114, 255))
        elif open_:
            c.rect(10, 18, 13, 46, wp[2]); c.vline(10, 18, 46, wp[3]); c.vline(13, 18, 46, wp[0])
        else:
            c.rect(14, 12, 17, 46, wp[2]); c.vline(14, 12, 46, wp[3]); c.vline(17, 12, 46, wp[0])
            c.hline(14, 17, 12, wp[4])
            for y in (18, 38):
                c.hline(14, 17, y, iron)
            c.px(17, 30, (212, 170, 60, 255))
        c.hline(8, 23, 47, mul(base, 0.4))
    return c


def build(tiles):
    n = 0
    tmap = {t['id']: t for t in tiles}
    for tid, kind in WALLS.items():
        if tid not in tmap:
            continue
        col = tmap[tid]['color']
        for m in range(16):
            wall_auto(tid, col, kind, m).save('tiles', '%s_a%d' % (tid, m)); n += 1
            if (tid + '_window') in tmap and not (m & S):
                wall_auto(tid + '_window', col, kind, m, window=True).save('tiles', '%s_window_a%d' % (tid, m)); n += 1
    for tid in CLIFFS:
        if tid not in tmap:
            continue
        col = tmap[tid]['color']
        for v in range(2):
            for m in range(16):
                cliff_auto(tid, col, m, v).save('tiles', ('%s_a%d' if v == 0 else '%s_1_a%d') % (tid, m)); n += 1
    if 'palisade' in tmap:
        palisade_v('palisade', tmap['palisade']['color'], False).save('tiles', 'palisade_v'); n += 1
        palisade_v('palisade', tmap['palisade']['color'], True).save('tiles', 'palisade_vb'); n += 1
    if 'fence' in tmap:
        fence_v('fence', tmap['fence']['color']).save('tiles', 'fence_v'); n += 1
    for dname, wid, kind in (('door_wood', 'wall_wood', 'wood'), ('door_stone', 'wall_stone', 'stone'), ('door_bars', 'wall_stone', 'bars')):
        col = tmap[wid]['color'] if wid in tmap else '#7a7672'
        for side in (False, True):
            for op in (False, True):
                nm = dname + ('_side' if side else '') + ('_open' if op else '')
                door(nm, col, kind, op, side).save('objects', nm); n += 1
    return n
