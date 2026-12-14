# Arthalion – kafle podłoża (32x32, bezszwowe, 4 warianty).
import random, math
import numpy as np
from core import *
import settlement_art

S = 32
_BASE = [None]   # wspólne ziarno szumu bazowego dla wszystkich wariantów kafla (brak widocznej siatki)


def base_rng(rng):
    return R(_BASE[0] + '_base') if _BASE[0] else rng


def base_noise(c, col, rng, cells=4, contrast=0.16, tones=5):
    contrast *= 0.5
    pal = ramp(col, tones, contrast)
    n = periodic_noise(S, S, max(cells, 4) * 2, base_rng(rng), 2)
    n = (n - 0.5) * 0.8 + 0.5
    for y in range(S):
        for x in range(S):
            v = n[y, x]
            i = int(v * tones)
            if (x + y) & 1 and (v * tones) % 1 > 0.7:
                i += 1
            c.px(x, y, pal[max(0, min(tones - 1, i))])
    return pal


def speckle(c, rng, cols, count, size=1):
    for _ in range(count):
        x, y = rng.randrange(S), rng.randrange(S)
        col = rng.choice(cols)
        for i in range(size):
            c.px((x + i) % S, y, col)


def grass(c, col, rng, v, blade=True, flowers=None, dense=60):
    pal = base_noise(c, col, rng, 4, 0.13)
    hi = hsv_shift(col, -0.01, -0.05, 0.12)
    lo = hsv_shift(col, 0.02, 0.05, -0.14)
    for _ in range(dense):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, lo)
        c.px(x, (y - 1) % S, hi if rng.random() < 0.6 else pal[3])
        if rng.random() < 0.3:
            c.px((x + 1) % S, (y - 1) % S, hi)
    if flowers and v in (1, 3):
        for _ in range(rng.randint(1, 3)):
            x, y = rng.randrange(1, S - 1), rng.randrange(1, S - 1)
            fc = hx(rng.choice(flowers))
            c.px(x, y, fc); c.px(x + 1, y, mul(fc, 0.8)); c.px(x, y + 1, mul(fc, 0.7))


def dirt(c, col, rng, v, pebbles=12, ruts=False):
    pal = base_noise(c, col, rng, 5, 0.16)
    for _ in range(pebbles):
        x, y = rng.randrange(S), rng.randrange(S)
        p = hsv_shift(col, 0, -0.15, rng.choice([0.12, -0.1, 0.18]))
        c.px(x, y, p)
        if rng.random() < 0.5:
            c.px((x + 1) % S, y, mul(p, 0.8))
            c.px(x, (y + 1) % S, mul(p, 0.6))
    if ruts:
        for yy in (11, 21):
            for x in range(S):
                if rng.random() < 0.85:
                    c.px(x, yy + (1 if (x // 7) % 2 else 0), pal[0])


def cobble(c, col, rng, v):
    mortar = mul(col, 0.55)
    c.rect(0, 0, S - 1, S - 1, mortar)
    pal = ramp(col, 5, 0.25)
    # nieregularne kamienie w siatce z przesunięciem
    rows = 4
    for r in range(rows):
        y0 = r * 8
        off = (r % 2) * 5 + v
        x = -off
        while x < S:
            w = rng.randint(6, 9)
            tone = rng.random() * 0.25 - 0.12
            sp = [hsv_shift(p, 0, 0, tone) for p in pal]
            m = np.zeros((S, S), bool)
            for yy in range(y0 + 1, y0 + 7):
                for xx in range(x + 1, x + w - 1):
                    corner = (yy in (y0 + 1, y0 + 6)) and (xx in (x + 1, x + w - 2))
                    if not corner:
                        m[yy % S, xx % S] = True
            ys, xs = np.nonzero(m)
            for yy, xx in zip(ys, xs):
                ly = (yy - y0) % S
                lx = (xx - x) % S
                i = 3 if ly <= 2 and lx <= w // 2 else (1 if ly >= 5 else 2)
                c.px(xx, yy, sp[i])
            x += w


def planks(c, col, rng, v, horizontal=True, gap=True, nails=True):
    pal = ramp(col, 5, 0.22)
    h = 8
    for r in range(S // h):
        tone = rng.random() * 0.12 - 0.06
        sp = [hsv_shift(p, 0, 0, tone) for p in pal]
        for yy in range(h):
            for x in range(S):
                y = r * h + yy
                if yy == h - 1 and gap:
                    col2 = sp[0]
                elif yy == 0:
                    col2 = sp[3]
                else:
                    col2 = sp[2]
                    if rng.random() < 0.12:
                        col2 = sp[1]
                cx, cy = (x, y) if horizontal else (y, x)
                c.px(cx, cy, col2)
        # łączenia desek
        jx = (r * 13 + v * 7) % S
        for yy in range(h - 1):
            cx, cy = (jx, r * h + yy) if horizontal else (r * h + yy, jx)
            c.px(cx, cy, sp[0])
        if nails:
            for nx in ((jx + 2) % S, (jx - 3) % S):
                cx, cy = (nx, r * h + 3) if horizontal else (r * h + 3, nx)
                c.px(cx, cy, mul(sp[0], 0.7))
        # słoje
        for _ in range(2):
            gx = rng.randrange(S); gy = r * h + rng.randint(2, 5); ln = rng.randint(4, 10)
            for k in range(ln):
                cx, cy = ((gx + k) % S, gy) if horizontal else (gy, (gx + k) % S)
                c.px(cx, cy, sp[1])


def slabs(c, col, rng, v, size=16, mortar_k=0.6, cracks=True, vein=None):
    pal = ramp(col, 5, 0.16)
    mortar = mul(col, mortar_k)
    for by in range(0, S, size):
        for bx in range(0, S, size):
            tone = rng.random() * 0.1 - 0.05
            sp = [hsv_shift(p, 0, 0, tone) for p in pal]
            n = periodic_noise(size, size, 2, rng, 2)
            for y in range(size):
                for x in range(size):
                    if x == size - 1 or y == size - 1:
                        c.px(bx + x, by + y, mortar)
                    elif x == 0 or y == 0:
                        c.px(bx + x, by + y, sp[3])
                    else:
                        c.px(bx + x, by + y, sp[1 + int(n[y, x] * 2.2)])
            if cracks and rng.random() < 0.35:
                x, y = bx + rng.randint(3, size - 4), by + rng.randint(3, size - 4)
                for k in range(rng.randint(3, 6)):
                    c.px(x, y, mul(col, 0.6))
                    x += rng.choice([-1, 0, 1]); y += rng.choice([0, 1])
            if vein and rng.random() < 0.6:
                x, y = bx + 2, by + rng.randint(2, size - 3)
                for k in range(size - 4):
                    c.px(x + k, y, vein)
                    if rng.random() < 0.3:
                        y += rng.choice([-1, 1])
                        y = max(by + 1, min(by + size - 2, y))


def water(c, col, rng, v, deep=False, murky=False, frame=0):
    """Woda: wspólny szum bazowy + refleksy fal. frame 0..3 – klatki animacji (bezszwowe, okres 32 px)."""
    pal = ramp(col, 5, 0.09)
    n = periodic_noise(S, S, 4, base_rng(rng), 2)
    hi = hsv_shift(col, -0.02, -0.25, 0.28 if not murky else 0.12)
    ph = frame * math.pi / 2
    amp = 0.75 if deep else 1.0
    for y in range(S):
        for x in range(S):
            i = 1 + int(n[y, x] * 2.5)
            u, w_ = x / S * math.tau, y / S * math.tau
            wv = (math.sin(u + 2 * w_ + ph) + 0.8 * math.sin(2 * u - w_ - ph) + 0.5 * math.sin(3 * w_ + u + 2 * ph)) * amp
            col_ = pal[i]
            if wv > 1.55:
                col_ = hi
            elif wv > 1.2:
                col_ = pal[min(4, i + 1)]
            elif wv < -1.6:
                col_ = pal[max(0, i - 1)]
            c.px(x, y, col_)
    if murky:
        brng = R('murky' + str(v) + str(frame))
        for _ in range(5):
            x, y = brng.randrange(S), brng.randrange(S)
            c.px(x, y, mul(col, 1.4)); c.px((x + 1) % S, y, mul(col, 1.25))


def lava(c, col, rng, v, frame=0):
    crust = (58, 30, 24, 255)
    pal = [(90, 20, 10, 255), (200, 60, 10, 255), (255, 120, 20, 255), (255, 200, 80, 255), (255, 240, 170, 255)]
    n = periodic_noise(S, S, 3, base_rng(rng), 3)
    ph = frame * math.pi / 2
    for y in range(S):
        for x in range(S):
            t = n[y, x] + 0.07 * math.sin(x / S * math.tau * 2 + y / S * math.tau + ph)
            if t < 0.38:
                c.px(x, y, mix(crust, (30, 20, 20, 255), max(0, (0.38 - t) * 2)))
            else:
                c.px(x, y, pal[min(4, int((t - 0.38) / 0.62 * 5))])


def snow(c, col, rng, v):
    base_noise(c, col, rng, 3, 0.07)
    for _ in range(10):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, (255, 255, 255, 255))
    for _ in range(6):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, hsv_shift(col, 0.02, 0.08, -0.12))


def ice(c, col, rng, v):
    base_noise(c, col, rng, 3, 0.1)
    hi = (240, 252, 255, 255)
    for _ in range(3):
        x, y = rng.randrange(S), rng.randrange(S)
        for k in range(rng.randint(4, 9)):
            c.px((x + k) % S, (y - k // 2) % S, hi)
    for _ in range(2):
        x, y = rng.randrange(S), rng.randrange(S)
        for k in range(rng.randint(4, 8)):
            c.px(x % S, y % S, hsv_shift(col, 0, 0.1, -0.2))
            x += rng.choice([-1, 1]); y += 1


def sand(c, col, rng, v, ripples=True, dunes=False):
    pal = base_noise(c, col, rng, 4, 0.1)
    if ripples:
        for r in range(4):
            y0 = r * 8 + rng.randint(0, 3)
            for x in range(S):
                y = y0 + int(round(math.sin((x + v * 5) / 32 * math.tau * 2) * 1.2))
                c.px(x, y % S, pal[1])
                c.px(x, (y - 1) % S, pal[4])
    for _ in range(8):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, hsv_shift(col, 0, -0.1, rng.choice([-0.18, 0.12])))


def cracked(c, col, rng, v):
    pal = base_noise(c, col, rng, 4, 0.12)
    dark = mul(col, 0.55)
    for _ in range(4):
        x, y = rng.randrange(S), rng.randrange(S)
        for k in range(rng.randint(8, 16)):
            c.px(x % S, y % S, dark)
            if rng.random() < 0.5:
                x += rng.choice([-1, 1])
            else:
                y += rng.choice([-1, 1])


def farmland(c, col, rng, v):
    pal = ramp(col, 5, 0.2)
    for y in range(S):
        for x in range(S):
            k = y % 6
            i = 3 if k == 1 else 2 if k in (0, 2) else 1 if k in (3, 5) else 0
            if rng.random() < 0.12:
                i = max(0, min(4, i + rng.choice([-1, 1])))
            c.px(x, y, pal[i])
    if v in (1, 2):
        for _ in range(6):
            x = rng.randrange(S); y = rng.randrange(5) * 6 + 1
            c.px(x, y, (90, 130, 50, 255))


def carpet(c, col, rng, v):
    pal = ramp(col, 5, 0.18)
    c.rect(0, 0, S - 1, S - 1, pal[2])
    gold = (200, 160, 70, 255)
    for i in range(S):
        if (i // 2) % 2 == 0:
            c.px(i, 2, gold); c.px(i, S - 3, gold)
    for y in range(4, S - 4):
        for x in range(S):
            if (abs(x - 16) + abs(y - 16)) % 8 == 0:
                c.px(x, y, pal[4])
            elif (abs(x - 16) + abs(y - 16)) % 8 == 4:
                c.px(x, y, pal[1])


def bone_field(c, col, rng, v):
    dirt(c, (110, 96, 76, 255), rng, v, pebbles=6)
    bone = hx('#ddd5bd'); sh = mul(bone, 0.7)
    for _ in range(3):
        x, y = rng.randrange(3, S - 6), rng.randrange(3, S - 3)
        ln = rng.randint(4, 7)
        horiz = rng.random() < 0.6
        for k in range(ln):
            xx, yy = (x + k, y) if horiz else (x, y + k)
            c.px(xx, yy, bone); c.px(xx + (0 if horiz else 1), yy + (1 if horiz else 0), sh)
        c.px(x - 1, y, bone); c.px(x + ln if horiz else x, y if horiz else y + ln, bone)
    if v == 2:
        # czaszka
        x, y = rng.randrange(6, 24), rng.randrange(6, 24)
        c.ellipse(x + 2, y + 2, 3, 2.5, bone)
        c.px(x + 1, y + 2, (40, 30, 30, 255)); c.px(x + 3, y + 2, (40, 30, 30, 255))


def ash(c, col, rng, v):
    base_noise(c, col, rng, 5, 0.1)
    for _ in range(5):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, (255, 120, 40, 255) if rng.random() < 0.3 else mul(col, 1.3))


def generic_floor(c, col, rng, v):
    base_noise(c, col, rng, 5, 0.12)
    for _ in range(10):
        x, y = rng.randrange(S), rng.randrange(S)
        c.px(x, y, hsv_shift(col, 0, 0, rng.choice([-0.1, 0.08])))


FLOWERS = ['#e8e070', '#f0f0f0', '#d06aa0', '#a080e0']


ANIMATED = ('water_shallow', 'water_deep', 'swamp_water', 'black_water', 'lava')


def make_ground(t, v, frame=0):
    tid = t['id']
    col = hx(t['color'])
    rng = R(tid + str(v))
    _BASE[0] = tid
    c = Canvas(S, S)
    if settlement_art.ground(c, tid, col, rng, v):
        return c
    if tid in ('grass',):
        grass(c, col, rng, v, flowers=FLOWERS)
    elif tid == 'grass_lush':
        grass(c, col, rng, v, flowers=['#f0f0f0', '#e8e070'], dense=90)
    elif tid == 'dry_grass':
        grass(c, col, rng, v, dense=70)
    elif tid == 'moss':
        grass(c, col, rng, v, dense=30)
    elif tid == 'tundra':
        grass(c, col, rng, v, dense=40)
        speckle(c, rng, [(200, 200, 190, 255), (120, 90, 80, 255)], 6)
    elif tid in ('leaf_litter', 'gold_leaves'):
        base_noise(c, col, rng, 4, 0.15)
        cols = [hsv_shift(col, d, 0.05, dv) for d, dv in ((0.03, 0.1), (-0.04, 0.05), (0.0, -0.15), (0.06, 0.12))]
        for _ in range(26):
            x, y = rng.randrange(S), rng.randrange(S)
            cc = rng.choice(cols)
            c.px(x, y, cc); c.px((x + 1) % S, y, cc); c.px(x, (y + 1) % S, mul(cc, 0.8))
    elif tid in ('dirt', 'mud', 'peat'):
        dirt(c, col, rng, v, pebbles=10 if tid == 'dirt' else 4)
        if tid == 'mud':
            for _ in range(3):
                x, y = rng.randrange(S), rng.randrange(S)
                c.px(x, y, hsv_shift(col, 0, -0.2, 0.2)); c.px((x + 1) % S, y, hsv_shift(col, 0, -0.2, 0.12))
    elif tid == 'dirt_road':
        dirt(c, col, rng, v, pebbles=16)
    elif tid == 'cobble':
        cobble(c, col, rng, v)
    elif tid == 'farmland':
        farmland(c, col, rng, v)
    elif tid in ('sand', 'desert_sand', 'red_sand'):
        sand(c, col, rng, v, ripples=tid != 'sand' or v % 2 == 0)
    elif tid == 'cracked_earth':
        cracked(c, col, rng, v)
    elif tid == 'snow':
        snow(c, col, rng, v)
    elif tid in ('ice', 'ice_floor'):
        ice(c, col, rng, v)
    elif tid == 'water_shallow':
        water(c, col, rng, v, frame=frame)
    elif tid == 'swamp_water':
        water(c, col, rng, v, murky=True, frame=frame)
    elif tid == 'water_deep':
        water(c, col, rng, v, deep=True, frame=frame)
    elif tid == 'black_water':
        water(c, col, rng, v, deep=True, murky=True, frame=frame)
    elif tid in ('rock_floor', 'cave_floor', 'basalt_floor'):
        dirt(c, col, rng, v, pebbles=14)
        cracked(c, col, rng, v) if v == 3 else None
    elif tid == 'stone_floor':
        slabs(c, col, rng, v, 16)
    elif tid == 'rivet_plate':
        # część 80: żelazne płyty z mosiężnymi nitami w narożach (bezpieczna ścieżka w korytarzu rusznic)
        slabs(c, col, rng, v, 16, 0.55, cracks=False)
        brass = (196, 156, 72, 255); glint = (236, 206, 128, 255); shade = (96, 72, 40, 255)
        for by in (0, 16):
            for bx in (0, 16):
                for dx, dy in ((3, 3), (12, 3), (3, 12), (12, 12)):
                    x, y = bx + dx, by + dy
                    c.px(x, y, brass); c.px(x + 1, y, shade); c.px(x, y + 1, shade); c.px(x - 1, y - 1, glint)
    elif tid == 'crypt_floor':
        slabs(c, col, rng, v, 16, 0.5)
    elif tid == 'temple_floor':
        slabs(c, col, rng, v, 16, 0.7, cracks=False, vein=hsv_shift(col, 0, 0, 0.14))
    elif tid == 'sandstone_floor':
        slabs(c, col, rng, v, 8 if v % 2 else 16, 0.72)
    elif tid == 'wood_floor':
        planks(c, col, rng, v)
    elif tid in ('bridge', 'dock'):
        planks(c, col, rng, v, horizontal=tid == 'dock')
    elif tid == 'carpet':
        carpet(c, col, rng, v)
    elif tid == 'lava':
        lava(c, col, rng, v, frame)
    elif tid in ('ash', 'ash_dark'):
        ash(c, col, rng, v)
    elif tid == 'bone_field':
        bone_field(c, col, rng, v)
    else:
        generic_floor(c, col, rng, v)
    return c


def build(tiles):
    n = 0
    for t in tiles:
        if t['feature']:
            continue
        variants = 1 if t['id'] in settlement_art.SINGLE_GROUND else settlement_art.ROCK_ATLAS.get(t['id'], 2) ** 2
        for v in range(variants):
            c = make_ground(t, v)
            c.save('tiles', t['id'] if v == 0 else t['id'] + '_' + str(v))
            n += 1
        if t['id'] in ANIMATED:
            # klatki animacji (WorldView: <id>_f1.._f3, kafel animowany)
            for f in range(1, 4):
                make_ground(t, 0, f).save('tiles', t['id'] + '_f' + str(f)); n += 1
    _BASE[0] = None
    return n
