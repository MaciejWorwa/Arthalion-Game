# Arthalion – potwory i zwierzęta (zgodnie z opisami z wiki).
import math
import os
import numpy as np
from core import *
from humanoid import Hum, dress, unity_shade
import features as F
import creatures


# =========================================================================== czworonogi (widok z boku, pysk w prawo)
def quad(name, fur, belly=None, s=1.0, leg=7, snout=4, ears='pointy', tail='bushy', horns=None, mane=None, H=32, bulk=1.0,
         head_size=1.0, spots=None, eye=(30, 20, 20, 255), back=None, tusks=False, trunk=False, hump=False, legw=2, outline=True):
    rng = R(name)
    c = Canvas(32, H)
    fp = ramp(hx(fur) if isinstance(fur, str) else fur, 6, 0.38)
    bp = ramp(hx(belly), 4, 0.3) if belly else None
    base = H - 3
    def S(x, y):
        return 16 + (x - 16) * s, base - (base - y) * s
    c.shadow(16, base + 0.5, 11 * s, 2.2, 75)
    by = base - leg - 4 * bulk
    bcx, bcy = S(14, base - leg - 4)
    brx, bry = 9 * s * bulk, 5 * s * bulk
    # nogi dalsze (ciemniejsze)
    for lx in (10, 21):
        x, y0 = S(lx + 1, base - leg - 1)
        for y in range(int(y0), base + 1):
            for k in range(legw):
                c.px(x + k, y, fp[1])
        c.px(x + legw - 1 + 1, base, fp[0])
    # ogon
    tx, ty = S(5.5, base - leg - 6)
    if tail == 'bushy':
        for k in range(6):
            c.blob(tx - k * 0.9 * s, ty - 1 + k * 0.9 * s, 2.0 * s, 1.6 * s, fp[1:5])
    elif tail == 'thin':
        c.line(tx, ty, tx - 4 * s, ty + 5 * s, fp[2])
    elif tail == 'short':
        c.blob(tx, ty, 1.5 * s, 1.5 * s, fp[1:5])
    elif tail == 'tuft':
        c.line(tx, ty, tx - 3 * s, ty + 5 * s, fp[2]); c.blob(tx - 3 * s, ty + 6 * s, 1.5 * s, 1.5 * s, fp[0:4])
    # tułów
    m = c.ellipse_mask(bcx, bcy, brx, bry)
    if hump:
        hx_, hy_ = S(17, base - leg - 9)
        m |= c.ellipse_mask(hx_, hy_, 5 * s, 4 * s)
    c.shaded(m, fp, bcx, bcy - 1, brx, bry + 1)
    if bp:
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            if y > bcy + bry * 0.45:
                c.px(x, y, bp[1])
    if spots:
        ys, xs = np.nonzero(m)
        for _ in range(len(xs) // 10):
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], hx(spots))
    if mane:
        mp = ramp(hx(mane), 4, 0.3)
        mx, my = S(20, base - leg - 7)
        c.shaded(c.ellipse_mask(mx, my, 4 * s, 5 * s), mp, mx, my, 4 * s, 5 * s)
    # nogi bliższe
    for lx in (9, 20):
        x, y0 = S(lx, base - leg - 1)
        for y in range(int(y0), base + 1):
            for k in range(legw):
                c.px(x + k, y, fp[3] if k == 0 else fp[2])
        c.hline(x, x + legw, base, fp[0])
    # głowa
    hcx, hcy = S(23.5, base - leg - 6.5)
    hr = 3.6 * s * head_size
    c.blob(hcx, hcy, hr, hr * 0.92, fp)
    sx0 = hcx + hr * 0.4
    snout_pts = [(sx0, hcy - hr * 0.35), (sx0 + snout * s, hcy + hr * 0.05), (sx0 + snout * s, hcy + hr * 0.55), (sx0, hcy + hr * 0.7)]
    sm = c.mask_poly(snout_pts)
    c.shaded(sm, fp[1:], hcx + snout * s / 2, hcy, snout * s, hr)
    c.px(sx0 + snout * s, hcy + hr * 0.1, (30, 24, 24, 255))  # nos
    c.px(hcx + 0.5, hcy - 0.5, eye)
    if ears == 'pointy':
        ex, ey = hcx - hr * 0.3, hcy - hr * 0.8
        c.poly([(ex - 1.5 * s, ey + 1), (ex - 0.5 * s, ey - 3 * s), (ex + 1.2 * s, ey + 1)], fp[3])
        c.px(ex - 0.3 * s, ey - 1 * s, fp[1])
    elif ears == 'round':
        c.blob(hcx - hr * 0.4, hcy - hr * 0.85, 1.4 * s, 1.4 * s, fp)
    elif ears == 'long':
        c.poly([(hcx - hr * 0.6, hcy - hr * 0.6), (hcx - hr * 1.6, hcy - hr * 2.4), (hcx - hr * 0.1, hcy - hr * 0.7)], fp[3])
    if horns == 'antlers':
        ap = (210, 190, 150, 255)
        x0, y0 = hcx - 1, hcy - hr
        c.line(x0, y0, x0 - 3 * s, y0 - 6 * s, ap); c.line(x0 - 1.5 * s, y0 - 3 * s, x0 + 1 * s, y0 - 6 * s, ap)
        c.line(x0 - 2.5 * s, y0 - 5 * s, x0 - 5 * s, y0 - 7 * s, ap); c.line(x0 + 1, y0, x0 + 3 * s, y0 - 5 * s, mul(ap, 0.8))
    elif horns == 'curled':
        hp = ramp((200, 190, 160, 255), 4, 0.3)
        x0, y0 = hcx - hr * 0.3, hcy - hr * 0.7
        for k in range(8):
            ang = k / 8 * math.pi * 1.4
            c.px(x0 - math.sin(ang) * 2.5 * s, y0 - math.cos(ang) * 2.5 * s + 1, hp[3 if k < 4 else 2])
            c.px(x0 - math.sin(ang) * 2.5 * s + 1, y0 - math.cos(ang) * 2.5 * s + 1, hp[1])
    elif horns == 'ox':
        hp = ramp((225, 215, 190, 255), 4, 0.3)
        x0, y0 = hcx - hr * 0.2, hcy - hr * 0.8
        # krótkie rogi wołu: najpierw na boki/do przodu, końce lekko w górę
        c.line(x0, y0, x0 + 2.5 * s, y0 - 1, hp[2]); c.px(x0 + 3 * s, y0 - 2, hp[3])
        c.line(x0 - 1, y0, x0 - 2.5 * s, y0 - 1, hp[1]); c.px(x0 - 3 * s, y0 - 2, hp[2])
    elif horns == 'nose':
        x0, y0 = sx0 + snout * s * 0.6, hcy - hr * 0.3
        c.poly([(x0 - 1, y0 + 1), (x0 + 1 * s, y0 - 5 * s), (x0 + 2, y0 + 1)], (210, 200, 180, 255))
    elif horns == 'horn':
        x0, y0 = hcx, hcy - hr
        c.poly([(x0 - 1, y0 + 1), (x0 + 3 * s, y0 - 5 * s), (x0 + 2, y0 + 1)], (60, 50, 50, 255))
    if tusks:
        tx0, ty0 = sx0 + snout * s * 0.5, hcy + hr * 0.6
        c.line(tx0, ty0, tx0 + 2 * s, ty0 - (3 if tusks == 'up' else -3) * s, (240, 235, 220, 255))
        c.line(tx0 - 1, ty0, tx0 + 1 * s, ty0 - (3 if tusks == 'up' else -3) * s, (200, 195, 180, 255))
    if trunk:
        x0, y0 = sx0 + snout * s, hcy + hr * 0.3
        for k in range(int(8 * s)):
            c.px(x0 - k * 0.15, y0 + k, fp[2]); c.px(x0 + 1 - k * 0.15, y0 + k, fp[1])
    if back:
        back(c, rng)
    if outline:
        c.outline(k=0.3)
    return c


# =========================================================================== stwory latające (widok z przodu)
def flyer(name, body, wing, s=1.0, head=None, eye=(240, 60, 40, 255), ears=True, wingtype='bat', glow=None, H=32, feathers=None, beak=None, tail=None, pose=None):
    rng = R(name)
    c = Canvas(32, H)
    base = H - 3
    c.shadow(16, base, 6 * s, 1.6, 60)
    cy = base - 12
    wp = ramp(hx(wing), 5, 0.35)
    bp = ramp(hx(body), 5, 0.35)
    span = 13 * s
    lift, spread, _ = pose or (0, 1, 0)
    for side in (-1, 1):
        if wingtype == 'bat':
            angle = side * ((14 if pose else 0) - 60 * lift)
            with creatures.rotated_part(c, (16 + side * 2, cy), angle, spread):
                pts = [(16, cy - 2), (16 + side * span * 0.5, cy - 7 * s), (16 + side * span, cy - 4 * s), (16 + side * span * 0.85, cy + 2 * s),
                       (16 + side * span * 0.6, cy + 1 * s), (16 + side * span * 0.4, cy + 4 * s), (16 + side * 2, cy + 2)]
                c.poly(pts, wp[2] if side < 0 else wp[1])
                c.line(16, cy - 2, 16 + side * span * 0.5, cy - 7 * s, wp[4]); c.line(16 + side * span * 0.5, cy - 7 * s, 16 + side * span * 0.6, cy + 1 * s, wp[0])
        else:
            for k in range(5):
                y = cy - 5 * s + k * 2 * s
                ln = span * (1 - k * 0.12)
                col = wp[3 - min(3, k // 2)] if side < 0 else wp[2 - min(2, k // 2)]
                c.line(16 + side * 2, y + 3, 16 + side * ln, y, col); c.line(16 + side * 2, y + 4, 16 + side * ln * 0.9, y + 1, col)
                if feathers:
                    c.px(16 + side * ln, y, hx(feathers))
    c.blob(16, cy + 1, 4 * s, 5 * s, bp)
    if tail:
        c.poly([(14, cy + 5 * s), (18, cy + 5 * s), (16 + 3, cy + 10 * s), (16 - 3, cy + 10 * s)], bp[1])
    hy = cy - 5 * s
    c.blob(16, hy, 3.4 * s, 3 * s, bp if head is None else ramp(hx(head), 5, 0.35))
    if ears:
        c.poly([(13, hy - 1), (12.5, hy - 5 * s), (15, hy - 2)], bp[3]); c.poly([(17, hy - 2), (19.5, hy - 5 * s), (19, hy - 1)], bp[2])
    if beak:
        c.poly([(15, hy + 1), (17, hy + 1), (16, hy + 4 * s)], hx(beak))
    c.px(14.5, hy, eye); c.px(17.5, hy, eye)
    if glow:
        for r in range(6, 0, -1):
            pass
        ys, xs = np.nonzero(c.ellipse_mask(16, cy + 2, 3 * s, 3 * s))
        for y, x in zip(ys, xs):
            c.px(x, y, hx(glow))
    c.outline(k=0.3)
    return c


def cave_bat(pose=None):
    return flyer('cave_bat', '#4a3a3a', '#3a2e30', s=0.85, pose=pose)


# =========================================================================== pajęczaki, robactwo
def spider(name, col, s=1.0, eyes=(230, 40, 40, 255), many_eyes=False, H=32, marking=None):
    rng = R(name)
    c = Canvas(32, H)
    base = H - 3
    p = ramp(hx(col), 6, 0.4)
    c.shadow(16, base - 1, 13 * s, 3, 80)
    cy = base - 8 * s
    # nogi
    for side in (-1, 1):
        for k in range(4):
            ax, ay = 16 + side * (2 + k * 0.5) * s, cy - 1 + k * 1.2 * s
            kx, ky = 16 + side * (8 + k * 1.5) * s, cy - 6 * s + k * 2.3 * s
            fx, fy = 16 + side * (11 + k * 1.2) * s, base - 1 - (3 - k) * 0.6
            col1 = p[2] if side < 0 else p[1]
            c.thick(ax, ay, kx, ky, col1, 2 if s > 1.1 else 1); c.line(kx, ky, fx, fy, col1)
            c.px(kx, ky - 1, p[4])
    # odwłok
    c.blob(16, cy - 3 * s, 6.5 * s, 5.5 * s, p)
    if marking:
        c.ellipse(16, cy - 4 * s, 2 * s, 2.5 * s, hx(marking))
    c.blob(16, cy + 3 * s, 4 * s, 3.2 * s, p)
    ey = cy + 3 * s
    for dx in (-1.5, 1.5):
        c.px(16 + dx, ey, eyes)
    c.px(15, ey - 1, eyes); c.px(17, ey - 1, eyes)
    if many_eyes:
        for _ in range(16):
            ys, xs = np.nonzero(c.ellipse_mask(16, cy - 3 * s, 6 * s, 5 * s))
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], eyes)
    # szczękoczułki
    c.px(15, ey + 2, p[0]); c.px(17, ey + 2, p[0])
    c.outline(k=0.3)
    return c


def scorpion(name, col, s=1.0, H=32):
    c = Canvas(32, H)
    base = H - 3
    p = ramp(hx(col), 6, 0.4)
    c.shadow(16, base - 1, 12 * s, 2.6, 80)
    cy = base - 6
    for side in (-1, 1):
        for k in range(4):
            c.line(16 + side * 3, cy - 2 + k * 2, 16 + side * (9 + k), cy + k * 1.5 + 1, p[1]); c.line(16 + side * (9 + k), cy + k * 1.5 + 1, 16 + side * (10 + k), base - 1, p[1])
    c.blob(16, cy, 5.5 * s, 4 * s, p)
    # szczypce
    for side in (-1, 1):
        c.thick(16 + side * 3, cy + 2, 16 + side * 8, cy + 6, p[2], 2)
        c.blob(16 + side * 9, cy + 7, 2.6, 2, p)
        c.px(16 + side * 10, cy + 9, p[0])
    # ogon nad grzbietem
    pts = [(16, cy - 3), (17, cy - 7), (17, cy - 11), (15, cy - 14), (12, cy - 15), (10, cy - 13)]
    for i, (x, y) in enumerate(pts):
        c.blob(x, y, 2.2 - i * 0.15, 1.9 - i * 0.12, p)
    c.poly([(10, cy - 13), (8, cy - 10), (10, cy - 11)], (60, 30, 30, 255))
    c.px(14, cy + 2, (30, 20, 20, 255)); c.px(18, cy + 2, (30, 20, 20, 255))
    c.outline(k=0.3)
    return c


def snake(name, col, heads=1, s=1.0):
    c = Canvas(32, 32)
    p = ramp(hx(col), 6, 0.35)
    c.shadow(16, 27, 11, 2.5, 70)
    for k in range(18):
        ang = k / 18 * math.tau * 1.1
        x = 16 + math.cos(ang) * (8 - k * 0.2); y = 23 + math.sin(ang) * (3.2 - k * 0.05)
        c.blob(x, y, 2.6, 2.2, p)
    for h in range(heads):
        hx_ = 16 + (h - (heads - 1) / 2) * 7
        for k in range(8):
            c.blob(hx_ + math.sin(k * 0.5) * 1.2, 21 - k * 1.3, 2.1, 2.1, p)
        c.blob(hx_ + 1, 10, 3, 2.4, p)
        c.px(hx_ - 0.5, 9.5, (230, 40, 40, 255)); c.px(hx_ + 2.5, 9.5, (230, 40, 40, 255))
        c.line(hx_ + 1, 12, hx_ + 1, 14, (200, 40, 60, 255))
    c.outline(k=0.3)
    return c


def worm(name, col, s=1.0):
    c = Canvas(32, 32)
    p = ramp(hx(col), 5, 0.35)
    c.shadow(16, 26, 11, 2, 70)
    for k in range(9):
        x = 7 + k * 2.2; y = 22 + math.sin(k * 0.8) * 2
        c.blob(x, y, 3.2 - abs(k - 4) * 0.15, 2.8 - abs(k - 4) * 0.12, p)
    c.ellipse(26, 21, 1.6, 1.6, (90, 20, 30, 255))
    for k in range(9):
        c.px(7 + k * 2.2, 22 + math.sin(k * 0.8) * 2 + 2, p[0])
    c.outline(k=0.3)
    return c


def snail(name, shell, body):
    c = Canvas(32, 40)
    c.shadow(16, 36, 11, 2, 70)
    bp = ramp(hx(body), 5, 0.3)
    c.shaded(c.mask_poly([(4, 37), (28, 37), (27, 32), (6, 32)]), bp)
    c.line(26, 32, 29, 26, bp[3]); c.line(24, 32, 26, 27, bp[2]); c.px(29, 25, (20, 20, 20, 255)); c.px(26, 26, (20, 20, 20, 255))
    sp = ramp(hx(shell), 6, 0.4)
    for y in range(2, 34):
        w = (y - 2) / 32 * 8 + 1
        for x in range(int(14 - w), int(14 + w) + 1):
            t = (x - (14 - w)) / (2 * w)
            i = 4 if t < 0.3 else 3 if t < 0.55 else 2 if t < 0.8 else 1
            if (y + x // 3) % 6 == 0:
                i = max(0, i - 1)
            c.px(x, y, sp[i])
    c.outline(k=0.3)
    return c


def swarm(name, col):
    rng = R(name)
    c = Canvas(32, 32)
    p = ramp(hx(col), 4, 0.35)
    for _ in range(26):
        x, y = rng.randint(4, 27), rng.randint(6, 27)
        c.px(x, y, p[2]); c.px(x + 1, y, p[1]); c.px(x, y - 1, p[3]); c.px(x + 1, y + 1, (30, 20, 20, 255))
    return c


def ray(name, col):
    rng = R(name)
    c = Canvas(32, 32)
    p = ramp(hx(col), 6, 0.35)
    c.shadow(16, 25, 12, 2.5, 60)
    m = c.mask_poly([(3, 19), (16, 11), (29, 19), (16, 26)])
    c.shaded(m, p, 16, 18, 13, 7)
    c.line(16, 26, 16, 31, p[2]); c.line(17, 26, 18, 30, p[1])
    c.px(13, 16, (20, 30, 40, 255)); c.px(19, 16, (20, 30, 40, 255))
    ys, xs = np.nonzero(m)
    for _ in range(14):
        j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (235, 250, 255, 255))
    c.outline(k=0.35)
    return c


# =========================================================================== upiory, duchy, żywiołaki
def wraith(name, robe, face=(10, 8, 12, 255), eyes=(120, 220, 255, 255), H=32, sword=None, s=1.0, crown=False, alpha=230, aura=None):
    rng = R(name)
    c = Canvas(32, H)
    base = H - 3
    rp = ramp(hx(robe), 5, 0.32)
    c.shadow(16, base, 7, 1.8, 60)
    top = base - 25 * s
    m = c.mask_poly([(16 - 4 * s, top + 4 * s), (16 + 4 * s, top + 4 * s), (16 + 8 * s, base - 3), (16 - 8 * s, base - 3)])
    ys, xs = np.nonzero(m)
    for y, x in zip(ys, xs):
        t = (x - xs.min()) / max(1, xs.max() - xs.min())
        c.px(x, y, rp[3] if t < 0.3 else rp[2] if t < 0.7 else rp[1])
    # strzępy
    for x in range(int(16 - 8 * s), int(16 + 8 * s) + 1):
        ln = rng.randint(0, 3)
        for y in range(base - 3, base - 3 + ln):
            c.px(x, y, rp[1] if x % 2 else rp[0])
    # rękawy
    for side in (-1, 1):
        c.poly([(16 + side * 4 * s, top + 5 * s), (16 + side * 9 * s, top + 13 * s), (16 + side * 7 * s, top + 15 * s), (16 + side * 3 * s, top + 9 * s)], rp[2 if side < 0 else 1])
    # kaptur
    c.blob(16, top + 2 * s, 5 * s, 5.5 * s, rp)
    c.ellipse(16, top + 3.5 * s, 3 * s, 3.4 * s, face)
    c.px(15, top + 3 * s, eyes); c.px(17, top + 3 * s, eyes)
    if crown:
        g = (220, 180, 70, 255)
        for x in range(int(16 - 4 * s), int(16 + 4 * s) + 1, 2):
            c.px(x, top - 3 * s, g)
        c.hline(16 - 4 * s, 16 + 4 * s, top - 2 * s, g)
    if sword:
        sc = hx(sword)
        x = int(16 + 8 * s); y = int(top + 15 * s)
        c.vline(x, y - 12, y - 1, mix(sc, (255, 255, 255, 255), 0.4)); c.vline(x + 1, y - 11, y - 1, sc); c.hline(x - 1, x + 2, y, (90, 90, 100, 255))
        for k in range(8):
            c.px(x + rng.choice([-1, 2]), y - rng.randint(2, 12), sc[:3] + (150,))
    if aura:
        c.outline(col=hx(aura)[:3] + (140,))
    c.outline(k=0.25)
    if alpha < 255:
        a = c.a
        msk = a[:, :, 3] == 255
        a[:, :, 3][msk] = alpha
    return c


def orb_creature(name, col, tendrils=True, alpha=215):
    c = Canvas(32, 32)
    col = hx(col)
    for r in range(7, 0, -1):
        c.ellipse(16, 13, r, r * 1.1, mix(col, (255, 255, 255, 255), (7 - r) / 9)[:3] + (int(alpha * (0.4 + 0.6 * (7 - r) / 7)),))
    if tendrils:
        for k in range(4):
            x0 = 13 + k * 2
            for y in range(19, 27):
                c.px(x0 + int(math.sin(y * 0.7 + k) * 1.2), y, col[:3] + (120,))
    c.px(14, 12, (40, 40, 60, 255)); c.px(18, 12, (40, 40, 60, 255))
    c.shadow(16, 29, 4, 1, 40)
    return c


def sand_elemental(name):
    rng = R(name)
    c = Canvas(32, 40)
    p = ramp((210, 180, 120, 255), 5, 0.35)
    c.shadow(16, 37, 9, 2, 60)
    for y in range(4, 37):
        w = 3 + (37 - y) * 0.05 + math.sin(y * 0.5) * 1.5 + (5 if 8 < y < 20 else 0) * math.sin((y - 8) / 12 * math.pi)
        off = math.sin(y * 0.35) * 2
        for x in range(int(16 - w + off), int(16 + w + off) + 1):
            t = (x - (16 - w + off)) / (2 * w)
            i = 3 if t < 0.35 else 2 if t < 0.7 else 1
            if rng.random() < 0.25:
                i = rng.randint(0, 4)
            c.px(x, y, p[i])
    for _ in range(30):
        c.px(rng.randint(2, 29), rng.randint(2, 36), p[rng.randint(1, 4)][:3] + (180,))
    c.px(14, 11, (40, 20, 10, 255)); c.px(18, 11, (40, 20, 10, 255))
    return c


# =========================================================================== istoty roślinne
def tree_being(name, bark, leaves, eyes=(255, 220, 90, 255), H=40, corrupted=False, chains=False, stone=False):
    rng = R(name)
    c = Canvas(32, H)
    base = H - 3
    bp = ramp(hx(bark), 5, 0.35)
    c.shadow(16, base, 10, 2.2, 80)
    # korzenie-nogi
    for side in (-1, 1):
        c.thick(16 + side * 2, base - 9, 16 + side * 5, base, bp[2 if side < 0 else 1], 3)
        c.line(16 + side * 5, base, 16 + side * 8, base, bp[1])
    # pień
    for y in range(base - 24, base - 8):
        w = 5 + (y - (base - 24)) * 0.08
        for x in range(int(16 - w), int(16 + w) + 1):
            t = (x - (16 - w)) / (2 * w)
            i = 3 if t < 0.3 else 2 if t < 0.65 else 1
            if (x * 3 + y) % 7 == 0:
                i = max(0, i - 1)
            c.px(x, y, bp[i])
    # ramiona-gałęzie
    for side in (-1, 1):
        c.thick(16 + side * 5, base - 22, 16 + side * 11, base - 14, bp[2], 2)
        c.line(16 + side * 11, base - 14, 16 + side * 13, base - 10, bp[1]); c.line(16 + side * 11, base - 14, 16 + side * 10, base - 9, bp[1])
    # korona
    if leaves:
        F.foliage(c, [(16, base - 28, 9, 6), (9, base - 25, 5, 4), (23, base - 25, 5, 4)], hx(leaves), rng)
    # twarz
    ey = base - 19
    c.rect(12, ey - 1, 20, ey + 1, bp[0])
    c.px(13, ey, eyes); c.px(14, ey, eyes); c.px(18, ey, eyes); c.px(19, ey, eyes)
    c.hline(13, 19, ey + 4, bp[0])
    if corrupted:
        for _ in range(16):
            x, y = rng.randint(8, 24), rng.randint(base - 30, base - 4)
            if c.opaque(x, y):
                c.px(x, y, (150, 70, 220, 255))
    if chains:
        for y in range(base - 20, base - 9, 2):
            c.px(16 - 5 + (y % 4), y, (150, 150, 160, 255))
        c.line(10, base - 16, 22, base - 12, (130, 130, 140, 255))
    if stone:
        for _ in range(40):
            x, y = rng.randint(8, 24), rng.randint(base - 26, base - 2)
            if c.opaque(x, y):
                c.px(x, y, (130, 125, 120, 255) if rng.random() < 0.7 else (100, 96, 92, 255))
    c.outline(k=0.3)
    return c


def torfun(name):
    rng = R(name)
    c = Canvas(32, 40)
    c.shadow(16, 37, 12, 2.5, 80)
    m = c.ellipse_mask(16, 24, 12, 13)
    m[37:, :] = False
    root = ramp((90, 70, 45, 255), 5, 0.35)
    c.shaded(m, root, 16, 22, 12, 13)
    ys, xs = np.nonzero(m)
    for _ in range(len(xs) // 4):
        j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (90, 120, 60, 255) if rng.random() < 0.6 else (60, 90, 45, 255))
    for _ in range(10):
        j = rng.randrange(len(xs))
        if ys[j] < 26:
            c.px(xs[j], ys[j], (230, 220, 120, 255)); c.px(xs[j] + 1, ys[j], (40, 30, 20, 255))
    for side in (-1, 1):
        for k in range(3):
            c.line(16 + side * 9, 22 + k * 3, 16 + side * 14, 30 + k * 2, root[1])
    c.outline(k=0.3)
    return c


def zmijorosl(name):
    c = Canvas(32, 40)
    c.shadow(16, 37, 10, 2.5, 80)
    st = ramp((70, 110, 50, 255), 5, 0.35)
    for k in range(4):
        c.thick(16, 37, 6 + k * 7, 30 - (k % 2) * 3, st[2], 2)
        c.blob(6 + k * 7, 31 - (k % 2) * 3, 3, 1.6, st)
    c.thick(16, 36, 15, 16, st[2], 3)
    pet = ramp((240, 236, 230, 255), 5, 0.25)
    for a in range(7):
        ang = a / 7 * math.tau
        c.blob(15 + math.cos(ang) * 6, 12 + math.sin(ang) * 5, 4, 3, pet)
    c.ellipse(15, 12, 4, 3.5, (140, 30, 40, 255))
    for x in range(12, 19):
        c.px(x, 10 + (x % 2), (250, 250, 240, 255)); c.px(x, 14 - (x % 2), (250, 250, 240, 255))
    c.outline(k=0.3)
    return c


def stone_humanoid(name, stone, crystal=None, H=40, axe=False, third_eye=None):
    rng = R(name)
    c = Canvas(32, H)
    base = H - 3
    p = ramp(hx(stone), 6, 0.4)
    c.shadow(16, base, 10, 2.2, 80)
    def block(x0, y0, x1, y1):
        c.shaded(c.mask_poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)]), p)
    block(10, base - 8, 14, base); block(18, base - 8, 22, base)
    block(8, base - 22, 24, base - 8)
    block(4, base - 21, 8, base - 9); block(24, base - 21, 28, base - 9)
    block(11, base - 30, 21, base - 22)
    c.px(13, base - 26, (110, 220, 255, 255) if crystal else (255, 200, 80, 255)); c.px(19, base - 26, (110, 220, 255, 255) if crystal else (255, 200, 80, 255))
    if third_eye:
        c.px(16, base - 28, hx(third_eye)); c.px(16, base - 29, mix(hx(third_eye), (255, 255, 255, 255), 0.5))
    if crystal:
        cp = ramp(hx(crystal), 4, 0.35)
        for (x, y) in ((12, base - 18), (20, base - 14), (6, base - 16), (25, base - 18), (16, base - 32)):
            c.poly([(x - 1.5, y + 2), (x, y - 3), (x + 1.5, y + 2)], cp[3]); c.px(x, y - 1, cp[2])
    for _ in range(10):
        x, y = rng.randint(8, 24), rng.randint(base - 30, base - 2)
        if c.opaque(x, y):
            c.px(x, y, p[1])
    if axe:
        c.vline(27, base - 26, base - 7, (90, 80, 70, 255)); c.rect(28, base - 26, 30, base - 21, (150, 150, 145, 255))
    c.outline(k=0.3)
    return c


def bird_ground(name, body, neck='#c8a8a0', head='#b08070', s=1.0, H=40, beak='#d0c080'):
    c = Canvas(32, H)
    base = H - 3
    bp = ramp(hx(body), 5, 0.35)
    c.shadow(16, base, 8, 2, 80)
    for x in (13, 17):
        c.vline(x, base - 12, base, (150, 120, 90, 255)); c.hline(x - 1, x + 2, base, (120, 90, 70, 255))
    c.blob(14, base - 16, 8 * s, 6 * s, bp)
    for k in range(5):
        c.px(6 + k, base - 18 + k, bp[1]); c.px(5 + k, base - 17 + k, bp[0])  # ogon
    npal = ramp(hx(neck), 4, 0.3)
    for k in range(9):
        c.px(19 + k * 0.4, base - 20 - k * 1.5, npal[2]); c.px(20 + k * 0.4, base - 20 - k * 1.5, npal[1])
    c.blob(23, base - 34, 2.8, 2.5, ramp(hx(head), 4, 0.3))
    c.poly([(25, base - 35), (29, base - 33), (25, base - 32)], hx(beak))
    c.px(23, base - 35, (20, 20, 20, 255))
    # kryza sępa
    c.blob(20, base - 21, 3, 2, ramp((80, 60, 50, 255), 4, 0.3))
    c.outline(k=0.3)
    return c


# =========================================================================== humanoidy-potwory
def hm(name, race, skin, hair, o, hs='short', beard=None, female=False):
    h = Hum(race, female, skin, hair, hs, beard, name)
    return dress(h, o)


def morgras_cook():
    c = hm('morgras_cook', 'human', '#93989b', '#34323b',
           dict(shirt='#dbc49b', style='apron', bare_arms=True, pants='#4c403b',
                boots='#302b2c', hat='bandana', hat_col='#844535', tail='#777980'), hs='bald')
    copper = ramp(hx('#b8734a'), 5, 0.4)
    c.thick(21, 22, 26, 12, copper[1], 2)
    c.ellipse(26, 11.5, 2.6, 3.3, copper[0])
    c.blob(25.5, 11, 2, 2.8, copper)
    c.px(24, 11, copper[4])
    for x, y in ((13, 17), (17, 17), (14, 22)):
        c.px(x, y, hx('#a87959'))
    c.outline(k=0.3)
    return c


def skeleton(name, weapon='sword', bow=False, robe=None, crown=False, H=32, big=False):
    b = 'drimhar' if big else 'skeleton'
    h = Hum(b, False, '#ddd6c0', '#ddd6c0', 'bald', None, name)
    c = h.c
    bone = ramp((221, 214, 192, 255), 4, 0.3)
    bb = h.b
    h.shadow()
    if robe:
        h.cloak(robe)
    cx = bb['cx']
    # nogi
    for side in (-1, 1):
        x = cx + side * 2 - (1 if side < 0 else 0)
        c.vline(x, bb['waist'] + 1, bb['foot'], bone[2]); c.px(x - side, bb['foot'], bone[1])
        c.px(x, bb['waist'] + 5, bone[3])
    # miednica i żebra
    c.hline(cx - 3, cx + 2, bb['waist'], bone[2]); c.hline(cx - 2, cx + 1, bb['waist'] + 1, bone[1])
    c.vline(cx, bb['top'], bb['waist'], bone[3]); c.vline(cx - 1, bb['top'], bb['waist'], bone[1])
    for y in range(bb['top'] + 1, bb['waist'] - 1, 2):
        c.hline(cx - 4, cx + 3, y, bone[2]); c.px(cx - 4, y + 1, bone[1]); c.px(cx + 3, y + 1, bone[0])
    if robe:
        h.torso(robe, 'robe')
    # ręce
    for side in (-1, 1):
        x = cx + side * 5 - (1 if side < 0 else 0)
        c.vline(x, bb['top'] + 1, bb['top'] + bb['arm_len'], bone[2])
    h.hand_r = (cx + 5, bb['top'] + bb['arm_len'])
    h.hand_l = (cx - 6, bb['top'] + bb['arm_len'])
    # czaszka
    hc, hr = bb['head_cy'], bb['head_r']
    c.blob(cx, hc, hr, hr, bone)
    c.rect(cx - 3, hc, cx - 2, hc + 1, (20, 14, 18, 255)); c.rect(cx + 1, hc, cx + 2, hc + 1, (20, 14, 18, 255))
    c.hline(cx - 2, cx + 1, hc + 3, bone[0])
    if crown:
        h.headgear('crown')
    if bow:
        h.weapon('bow')
    else:
        h.weapon(weapon)
    return h.finish()


def rider(name, mount, rider_skin, rider_o, race='human'):
    """Jeździec: wierzchowiec + górna połowa postaci."""
    rc = hm(name + 'r', race, rider_skin, '#2a1d14', rider_o)
    c = Canvas(32, 44)
    c.paste(mount, 0, 44 - mount.h)
    # wytnij górną część jeźdźca (do pasa)
    b = Hum(race).b
    top = Canvas(32, b['waist'] + 1)
    top.a = rc.a[:b['waist'] + 1].copy()
    top.h = b['waist'] + 1
    c.paste(top, 0, 44 - mount.h - b['waist'] + 6)
    return c


def build(db_monsters):
    M = {}
    # --- zwierzęta
    M['wolf'] = lambda: quad('wolf', '#6a6460', '#a8a098', leg=6, snout=4, ears='pointy', tail='bushy')
    M['wild_dog'] = lambda: quad('wild_dog', '#8a6a44', '#b8a080', leg=6, snout=4, ears='pointy', tail='thin', s=0.9)
    M['boar'] = lambda: quad('boar', '#4a3a30', None, leg=4, snout=4, ears='pointy', tail='thin', bulk=1.15, tusks='up', mane='#2e2420')
    M['deer'] = lambda: quad('deer', '#9a6a3a', '#d8c0a0', leg=9, snout=3, ears='long', tail='short', horns='antlers', s=0.95, bulk=0.85, spots='#c8a070')
    M['mammoth'] = lambda: quad('mammoth', '#7a5236', None, leg=7, snout=1, ears='round', tail='short', bulk=1.4, hump=True, tusks='up', trunk=True, mane='#5a3a24', legw=3, head_size=1.2)
    M['woolly_rhino'] = lambda: quad('woolly_rhino', '#6a5a48', None, leg=5, snout=4, ears='pointy', tail='short', bulk=1.35, horns='nose', mane='#4a3e30', legw=3)
    M['peszak'] = lambda: quad('peszak', '#c86a30', '#f0d0a0', leg=3, snout=2, ears='pointy', tail='bushy', s=0.75, head_size=1.3, eye=(255, 190, 40, 255))
    M['wargul'] = lambda: quad('wargul', '#8a7a78', '#a89a96', leg=6, snout=5, ears=None, tail='thin', bulk=1.25, s=1.05, eye=(80, 70, 70, 255), legw=3)
    M['wrzatnik'] = lambda: quad('wrzatnik', '#5a6a4a', '#8a9a6a', leg=4, snout=4, ears='round', tail='short', bulk=1.45, head_size=1.2, legw=3,
                                 back=lambda c, r: [c.blob(24 + k, 17 + k, 1.5, 1.5, ramp((230, 200, 90, 255), 3, 0.3)) for k in range(2)])
    M['tarczogrzbiet'] = lambda: tarczogrzbiet()
    M['kurhaniec'] = lambda: bird_ground('kurhaniec', '#4a3a30', '#c8a090', '#b07060')
    M['cave_bat'] = cave_bat
    M['blyskolot'] = lambda: flyer('blyskolot', '#4a8a5a', '#6aa070', s=0.8, ears=False, eye=(30, 30, 30, 255), glow='#c0ffb0')
    M['migotnik'] = lambda: orb_creature('migotnik', '#a0e0ff')
    M['lisciopior'] = lambda: flyer('lisciopior', '#6a7a3a', '#5a8a3a', wingtype='bird', s=0.9, ears=False, eye=(250, 200, 40, 255), beak='#d0b040', feathers='#a0c050', tail=True)
    M['rogodziob'] = lambda: flyer('rogodziob', '#7a3a2a', '#6a3020', wingtype='bird', s=1.0, ears=False, eye=(250, 200, 40, 255), beak='#e0d0b0', tail=True)
    M['thought_thief'] = lambda: flyer('thought_thief', '#7a3a8a', '#5a2a6a', s=0.85, eye=(255, 240, 120, 255))
    M['giant_spider'] = lambda: spider('giant_spider', '#3a3030', marking='#8a2020')
    M['biala_pani'] = lambda: spider('biala_pani', '#e8e6e0', many_eyes=True, eyes=(200, 30, 40, 255))
    M['giant_scorpion'] = lambda: scorpion('giant_scorpion', '#8a5a2a')
    M['bog_leech'] = lambda: worm('bog_leech', '#3a3a2a')
    M['hasai'] = lambda: snake('hasai', '#e8eef0', heads=2)
    M['rock_snail'] = lambda: snail('rock_snail', '#7a7068', '#8a7a70')
    M['czerwiec_swarm'] = lambda: swarm('czerwiec_swarm', '#a83a20')
    M['szronica'] = lambda: ray('szronica', '#7aa8c0')
    # --- rośliny / istoty
    M['zmijorosl'] = lambda: zmijorosl('zmijorosl')
    M['torfun'] = lambda: torfun('torfun')
    M['drenir'] = lambda: tree_being('drenir', '#6a4a30', '#4a7a3a')
    M['pokutnik'] = lambda: tree_being('pokutnik', '#4a3a2e', '#3a5a2e', chains=True, eyes=(240, 120, 60, 255))
    # Spętany Pokutnik z zadania „Pokuta korzenia” (Wiedosław): jaśniejsza kora, mech, bursztynowe, ludzkie oczy
    M['pokutnik_wiedoslaw'] = lambda: mossify(tree_being('pokutnik_wiedoslaw', '#5e4a3a', '#46683a', chains=True, eyes=(255, 196, 84, 255)), 'pokutnik_wiedoslaw')
    M['corrupted_drenir'] = lambda: tree_being('corrupted_drenir', '#3a2a36', '#4a2a5a', corrupted=True, eyes=(200, 120, 255, 255))
    M['skamielec'] = lambda: tree_being('skamielec', '#7a746a', '#5a7a4a', stone=True)
    M['skamienialy_drwal'] = lambda: stone_humanoid('skamienialy_drwal', '#8a847a', axe=True)
    M['piaskun'] = lambda: sand_elemental('piaskun')
    M['lanar_guardian'] = lambda: stone_humanoid('lanar_guardian', '#5a8aa0', crystal='#a0e8ff', third_eye='#c0f0ff')
    M['lanar_colossus'] = lambda: stone_humanoid('lanar_colossus', '#c8a870', crystal='#70d0ff', third_eye='#c0f0ff')
    # --- trolle
    troll = lambda n, skin, extra=None: hm(n, 'troll', skin, mul(hx(skin), 0.6), dict(shirt=mul(hx(skin), 0.85), style='rags', bare_arms=True, pants='#5a4a30', boots=skin, weapon='mace', weapon_col='#8a7a60', **(extra or {})), hs='mohawk')
    M['forest_troll'] = lambda: mossify(troll('forest_troll', '#5a7a4a'), 'forest_troll')
    M['mountain_troll'] = lambda: troll('mountain_troll', '#8a8a86')
    M['cave_troll'] = lambda: troll('cave_troll', '#b8aca0')
    M['plague_troll'] = lambda: troll('plague_troll', '#7a8a5a', dict(trim='#6a3a7a'))
    M['plague_troll_boss'] = lambda: troll('plague_troll_boss', '#6a7a4a', dict(trim='#7a2a8a'))
    # --- ludzie i inne humanoidy
    M['bandit'] = lambda: hm('bandit', 'human', '#d9a37c', '#3a2a1a', dict(shirt='#5a4a3a', style='leather', pants='#3e342a', boots='#2a2018', hat='bandana', hat_col='#7a2a2a', weapon='axe'), beard='short')
    M['bandit_archer'] = lambda: hm('bandit_archer', 'human', '#f1c7a5', '#5a3a22', dict(shirt='#4a5a3a', style='leather', pants='#3e342a', boots='#2a2018', hat='hood', hat_col='#3a3a2a', weapon='bow', back='quiver'))
    M['bandit_leader'] = lambda: hm('bandit_leader', 'human', '#a87150', '#1a1410', dict(shirt='#3a3a40', style='chain', sleeve='#4a3a2a', pants='#2a2420', boots='#1e1814', cloak='#5a1a1a', weapon='greatsword', belt='#3a2a18'), beard='full')
    M['poacher'] = lambda: hm('poacher', 'human', '#d9a37c', '#5a3a22', dict(shirt='#5a5030', style='leather', pants='#4a3a2a', boots='#3a2a1c', hat='feather_cap', hat_col='#4a4030', weapon='crossbow', back='quiver'), beard='short')
    gob = lambda n, o: hm(n, 'goblin', '#6a9a4a', '#2a2a1a', o, hs='bald')
    M['goblin'] = lambda: gob('goblin', dict(shirt='#6a4a2a', style='rags', pants='#4a3a2a', boots='#3a2a1a', weapon='dagger'))
    M['goblin_archer'] = lambda: gob('goblin_archer', dict(shirt='#5a5a3a', style='rags', pants='#4a3a2a', boots='#3a2a1a', weapon='bow'))
    M['goblin_shaman'] = lambda: gob('goblin_shaman', dict(shirt='#5a2a1a', style='rags', pants='#3a2a1a', boots='#2a1a10', weapon='staff_orb', weapon_col='#ff8a30', hat='feather_crest', hat_col='#7a1a1a', belt='#c0a060'))
    M['kurrak'] = lambda: gob('kurrak', dict(shirt='#3a1a14', style='rags', pants='#2a1a10', boots='#2a1a10', weapon='staff_orb', weapon_col='#ffb040', hat='feather_crest', hat_col='#4a4440', cloak='#5a1a10', belt='#d0b070'))
    M['goblin_trader'] = lambda: trinket_glints(gob('goblin_trader', dict(shirt='#7a5a32', style='rags', pants='#4a3a2a', boots='#3a2a1a', weapon='dagger', back='backpack', hat='bandana', hat_col='#b89a40', belt='#c0a060')), 'goblin_trader')
    M['goblin_warlord'] = lambda: gob('goblin_warlord', dict(shirt='#6a6a70', style='chain', pants='#4a3a2a', boots='#2a2018', hat='horned', hat_col='#5a5a60', weapon='axe', cloak='#7a1a1a'))
    M['krwawe_piora_rider'] = lambda: rider('krwawe_piora_rider', bird_ground('kurh_m', '#4a3a30', '#c8a090', '#b07060', H=36), '#6a9a4a',
                                            dict(shirt='#7a2020', style='rags', pants='#4a3a2a', weapon='spear', hat='feather_cap', hat_col='#8a1a1a'), race='goblin')
    M['murahin_shaman'] = lambda: hm('murahin_shaman', 'human', '#a87150', '#d8d8e0', dict(shirt='#c8d8e0', style='robe', pants='#6a4a2a', boots='#3a2a1a', weapon='staff_orb', weapon_col='#bfefff', hat='hood', hat_col='#9ab8c8', belt='#7a2a1a', bare_arms=True), hs='mohawk', beard='braided')
    M['murahin'] = lambda: hm('murahin', 'human', '#a87150', '#1a1410', dict(shirt='#8a6a40', style='leather', bare_arms=True, pants='#6a4a2a', boots='#3a2a1a', weapon='axe', hat='bandana', hat_col='#c0a050', belt='#7a2a1a'), hs='mohawk')
    M['spider_rider'] = lambda: rider('spider_rider', spider('sp_m', '#3a3030', s=0.95), '#a87150', dict(shirt='#8a6a40', style='leather', weapon='spear', hat='bandana', hat_col='#c0a050'))
    M['scorpion_rider'] = lambda: rider('scorpion_rider', scorpion('sc_m', '#8a5a2a'), '#a87150', dict(shirt='#8a6a40', style='leather', weapon='spear', hat='bandana', hat_col='#a03a20'))
    M['morgras'] = lambda: hm('morgras', 'human', '#8a8c90', '#3a3a40', dict(shirt='#4a4440', style='leather', bare_arms=True, pants='#3a3430', boots='#2a2420', weapon='mace', tail='#7a7c80'), hs='bald')
    M['morgras_chieftain'] = lambda: hm('morgras_chieftain', 'human', '#7a7c80', '#2a2a30', dict(shirt='#5a5a60', style='plate', bare_arms=True, pants='#3a3430', boots='#2a2420', weapon='hammer', tail='#6a6c70', hat='horned', hat_col='#4a4a50'), hs='bald')
    M['morgras_cook'] = morgras_cook
    M['drimhar_warrior'] = lambda: hm('drimhar_warrior', 'drimhar', '#a8c0d8', '#f0e8c8', dict(shirt='#8a6a48', style='leather', sleeve='#7a5a3a', pants='#6a4a30', boots='#4a3424', weapon='axe', hat='horned', hat_col='#8a8a90', belt='#4a3020'), beard='braided')
    M['kainer_cultist'] = lambda: hm('kainer_cultist', 'human', '#d9a37c', '#1a1410', dict(ROLE_CULT))
    M['cult_leader'] = lambda: hm('cult_leader', 'human', '#f1c7a5', '#cccccc', dict(ROLE_CULT, shirt='#1e1424', trim='#9a5cff', weapon='staff_dark', cloak='#2a1a30'))
    M['inquisitor'] = lambda: hm('inquisitor', 'human', '#f1c7a5', '#2a1d14', dict(shirt='#2a2a30', style='coat', trim='#c0c0c8', pants='#1e1e24', boots='#141418', hat='tricorn', hat_col='#1a1a1e', weapon='crossbow', cloak='#3a1a1a'))
    # ścigający (część 70): łowca nagród – skórznia, kaptur, kusza, sieć u pasa; paladyn – płyta, tabard korony, buzdygan i tarcza
    M['bounty_hunter'] = lambda: hm('bounty_hunter', 'human', '#c99673', '#2a1d14', dict(shirt='#5a4a36', style='leather', sleeve='#4a3c2c', trim='#8a6a3a', pants='#3a3026', boots='#2a2018', hat='hood', hat_col='#3a3228', weapon='crossbow', back='quiver', belt='#9a8a5a', cloak='#2e2820'), beard='short')
    M['hunter_archer'] = lambda: hm('hunter_archer', 'human', '#d9a37c', '#3a2a1a', dict(shirt='#4a4a38', style='leather', pants='#3a3026', boots='#2a2018', hat='hood', hat_col='#3a3228', weapon='bow', back='quiver', belt='#9a8a5a'))
    M['paladin'] = lambda: hm('paladin', 'human', '#f1c7a5', '#c8b070', dict(shirt='#b8bcc6', style='plate', sleeve='#a4a8b2', trim='#e0c060', pants='#8a8e98', boots='#5a5a64', hat='helm', hat_col='#c4c8d2', weapon='mace', weapon_col='#d8c060', offhand='shield_kite', offhand_col='#f0ece0', cape='#f0ece0', cape_trim='#c0902a', belt='#c8a040'))
    M['mykari_host'] = lambda: fungal(hm('mykari_host', 'human', '#b8b0a0', '#5a5040', dict(shirt='#6a6258', style='rags', pants='#4a4440', boots='#3a3028', bare_arms=True)), 'mykari_host')
    M['bies'] = lambda: hm('bies', 'troll', '#7a6a6a', '#2a1a1a', dict(shirt='#5a4a4a', style='rags', bare_arms=True, pants='#4a3a3a', boots='#7a6a6a', weapon='claws'), hs='bald')
    M['ghoul'] = lambda: hm('ghoul', 'human', '#8a9a7a', '#3a3a2a', dict(shirt='#4a4a3a', style='rags', bare_arms=True, pants='#3a3a2a', boots='#8a9a7a', weapon='claws'), hs='bald')
    M['topielica'] = lambda: hm('topielica', 'human', '#2a2a30', '#101014', dict(shirt='#3a4a4a', style='rags', bare_arms=True, pants='#2a3a3a', boots='#2a2a30', skirt='#3a4a4a'), hs='long', female=True)
    # --- nieumarli
    M['skeleton'] = lambda: skeleton('skeleton', 'sword')
    M['skeleton_archer'] = lambda: skeleton('skeleton_archer', bow=True)
    M['lich'] = lambda: skeleton('lich', 'staff_dark', robe='#2a1e3a', crown=True)
    M['lich_lord'] = lambda: skeleton('lich_lord', 'staff_dark', robe='#1a1424', crown=True, big=True)
    M['wraith'] = lambda: wraith('wraith', '#4a4a5a', eyes=(140, 230, 255, 255), alpha=215)
    M['ice_wraith'] = lambda: wraith('ice_wraith', '#9ad0e8', face=(20, 40, 60, 255), eyes=(220, 250, 255, 255), alpha=215)
    M['shade_of_kainer'] = lambda: wraith('shade_of_kainer', '#151218', eyes=(180, 100, 255, 255), alpha=235, aura='#6a3aa0')
    for el, col in (('fire', '#ff7a2a'), ('ice', '#bfefff'), ('water', '#4aa3ff'), ('earth', '#c49a5a'), ('air', '#e8e8a0')):
        M['rowny_' + el] = (lambda col=col, el=el: wraith('rowny_' + el, '#1e1a1e', eyes=(10, 8, 10, 255), sword=col, alpha=255))
    # --- starcia z celem: posłaniec bandy, przewodnik z krypt, wóz kupiecki
    M['bandit_runner'] = lambda: hm('bandit_runner', 'human', '#f1c7a5', '#7a4a22', dict(shirt='#8a6a3a', style='leather', pants='#5a4a30', boots='#3a2a18', hat='bandana', hat_col='#a03a2a', weapon='horn', belt='#3a2a18'))
    M['guide_radosz'] = lambda: hm('guide_radosz', 'human', '#f1c7a5', '#6a4a2a', dict(shirt='#9aa4ae', style='robe', sleeve='#8e98a2', pants='#7a8490', boots='#4a3a2a', trim='#cfe6f5', weapon='staff_holy', belt='#5a6a7a'))
    M['dune_guard_nahir'] = lambda: hm('dune_guard_nahir', 'elf', '#c88e62', '#382d29', dict(shirt='#b39867', style='leather', pants='#887453', boots='#614d35', hat='hood', hat_col='#e0c38f', weapon='spear', belt='#43748b'))
    M['last_powdermaster'] = lambda: hm('last_powdermaster', 'gnome', '#b49b7d', '#a8a195', dict(shirt='#665e48', style='apron', pants='#4e4d51', boots='#403430', hat='bandana', hat_col='#835245', weapon='arquebus', belt='#b27a46'), hs='bald', beard='short')
    M['merchant_wagon'] = lambda: wagon()
    # --- Amfiteatr w Kaldornie (część 79): gladiatorzy, rycerze turnieju, cele zawodów
    M['arena_brawler'] = lambda: hm('arena_brawler', 'human', '#d9a37c', '#5a3a22', dict(shirt='#8a6a44', style='rags', bare_arms=True, pants='#5a4632', boots='#3a2a1c', weapon='mace', weapon_col='#7a5a3a', belt='#3a2a18'), hs='bald', beard='full')
    M['arena_retiarius'] = lambda: arena_net(hm('arena_retiarius', 'human', '#c99673', '#2a1d14', dict(shirt='#a08060', style='leather', bare_arms=True, pants='#6a4a30', boots='#4a3424', weapon='spear', weapon_col='#c0c4cc', belt='#8a6a3a'), beard='short'))
    M['arena_murmillo'] = lambda: hm('arena_murmillo', 'human', '#d9a37c', '#3a2a1a', dict(shirt='#8a8e98', style='chain', bare_arms=True, pants='#6a4a30', boots='#4a3424', hat='helm', hat_col='#a0a4ae', weapon='sword', offhand='shield_round', offhand_col='#8a2a20', belt='#5a3a1e'))
    M['arena_archer'] = lambda: hm('arena_archer', 'elf', '#f1d2b8', '#e0c070', dict(shirt='#4a6a3a', style='leather', sleeve='#3e5a30', pants='#5a4a30', boots='#3a2a1c', hat='feather_cap', hat_col='#3a5a2a', weapon='bow', back='quiver', belt='#6a4a2a'), hs='long', female=True)
    M['arena_knight'] = lambda: hm('arena_knight', 'human', '#f1c7a5', '#6a4a2a', dict(shirt='#b8bcc6', style='plate', sleeve='#a4a8b2', trim='#d8b040', pants='#8a8e98', boots='#5a5a64', hat='helm', hat_col='#c4c8d2', weapon='sword', offhand='shield_kite', offhand_col='#2a5a2a', cape='#2a5a2a', cape_trim='#d8b040', belt='#c8a040'))
    M['arena_fire_priest'] = lambda: hm('arena_fire_priest', 'human', '#c99673', '#1a1410', dict(shirt='#a0301a', style='robe', sleeve='#8a2a18', pants='#5a1a10', boots='#3a1a10', trim='#ffb040', weapon='staff_orb', weapon_col='#ff8a30', belt='#e0a040'), hs='bald', beard='short')
    M['arena_champion'] = lambda: hm('arena_champion', 'human', '#d9a37c', '#1a1410', dict(shirt='#3a3a40', style='chain', sleeve='#4a4a50', trim='#c03030', pants='#2a2420', boots='#1e1814', hat='helm', hat_col='#2a2a30', weapon='sword', weapon_col='#d8dce4', offhand='shield_round', offhand_col='#1a1a1e', cape='#8a1a1a', cape_trim='#1a1a1e', belt='#c8a040'), beard='full')
    M['arena_tourney_1'] = lambda: hm('arena_tourney_1', 'human', '#f1c7a5', '#c8b070', dict(shirt='#c4c8d2', style='plate', sleeve='#b0b4be', trim='#3a6ab0', pants='#9498a2', boots='#5a5a64', hat='helm', hat_col='#d0d4de', weapon='mace', weapon_col='#a0a4ae', offhand='shield_kite', offhand_col='#f0ece0', cape='#3a6ab0', cape_trim='#f0ece0', belt='#c8a040'))
    M['arena_tourney_2'] = lambda: hm('arena_tourney_2', 'human', '#d9a37c', '#7a4a22', dict(shirt='#a8acb6', style='plate', sleeve='#9498a2', trim='#a02828', pants='#7a7e88', boots='#4a4a54', hat='helm', hat_col='#9ca0aa', weapon='greatsword', weapon_col='#b8bcc6', cape='#8a1e1e', cape_trim='#e0c060', belt='#6a4a2a'))
    M['arena_tourney_3'] = lambda: hm('arena_tourney_3', 'human', '#f1c7a5', '#2a1d14', dict(shirt='#b8bcc6', style='plate', sleeve='#a4a8b2', trim='#e0c060', pants='#8a8e98', boots='#5a5a64', hat='helm', hat_col='#c4c8d2', weapon='spear', weapon_col='#d8c060', offhand='shield_kite', offhand_col='#d8b040', cape='#3a6a3a', cape_trim='#e0c060', belt='#c8a040'))
    M['arena_target'] = arena_target
    M['arena_target_boar'] = lambda: quad('arena_target_boar', '#a07a4a', None, leg=4, snout=4, ears='pointy', tail='thin', bulk=1.1, tusks='up', mane='#6a4a2a', eye=(40, 30, 20, 255))
    M['arena_chochol'] = arena_chochol
    M.update(creatures.OVERRIDES)
    n = 0
    for m in db_monsters:
        mid = m['id']
        spr = m.get('sprite') or mid
        if mid in M:
            c = M[mid]()
        elif spr in M or os.path.isfile(os.path.join(OUT, "actors", spr + ".png")):
            continue   # wariant lub samodzielnie przygotowana grafika (np. smoki)
        else:
            print('BRAK grafiki potwora', mid)
            continue
        c.save('actors', spr)
        n += 1
    return n


def arena_net(c):
    """Sieć retiariusa zwinięta w lewej dłoni (od strony widza – lewa krawędź postaci)."""
    rope = (210, 196, 160, 255)
    for k in range(5):
        c.line(3 + k, 16, 1 + k * 2, 24, rope)
    for y in (18, 21, 24):
        c.hline(1, 10, y, (180, 166, 130, 255))
    c.outline(k=0.28)
    return c


def arena_target():
    """Słomiana tarcza na drewnianym stojaku, z czerwonym kołem (zawody łucznicze w Amfiteatrze)."""
    c = Canvas(32, 32)
    wood = ramp((118, 84, 50, 255), 4, 0.35)
    straw = ramp((214, 184, 104, 255), 5, 0.32)
    c.shadow(16, 29.5, 9, 2, 70)
    c.thick(11, 29, 14, 12, wood[1], 2); c.thick(21, 29, 18, 12, wood[2], 2)
    c.blob(16, 15, 9, 9, straw)
    for r, col in ((7, (240, 232, 214, 255)), (5, (196, 40, 34, 255)), (3, (240, 232, 214, 255)), (1.5, (196, 40, 34, 255))):
        c.ellipse(16, 15, r, r, col)
    for k in range(6):
        c.px(9 + k * 3, 7 + (k % 2), straw[4])
    c.outline(k=0.35)
    return c


def arena_chochol():
    """Słomiany chochoł na drewnianych saniach – cel Próby Żywiołów (warianty nasączony/okuty to odcień w danych)."""
    c = Canvas(32, 32)
    wood = ramp((112, 80, 48, 255), 4, 0.35)
    straw = ramp((206, 176, 96, 255), 5, 0.34)
    c.shadow(16, 29.5, 10, 2, 70)
    c.rect(7, 27, 25, 28, wood[1]); c.line(6, 26, 8, 28, wood[2]); c.line(24, 28, 26, 26, wood[2])
    c.vline(16, 10, 27, wood[2])
    body = c.mask_poly([(11, 12), (21, 12), (24, 26), (8, 26)])
    c.shaded(body, straw)
    c.blob(16, 8, 4.5, 4.5, straw)
    c.thick(8, 15, 24, 15, straw[1], 2)
    for x in range(9, 24, 3):
        c.line(x, 18, x + 1, 25, straw[0])
    c.hline(12, 20, 13, (150, 110, 60, 255))
    c.px(14, 8, (60, 40, 30, 255)); c.px(18, 8, (60, 40, 30, 255))
    for k in range(5):
        c.px(12 + k * 2, 3 + (k % 2), straw[4])
    c.outline(k=0.35)
    return c


def wagon():
    """Kryty wóz kupiecki zaprzężony w parę wołów: z tyłu płócienna buda na łukach, skrzynia i koła, z przodu dyszel i jarzmo."""
    c = Canvas(64, 32)
    wood = ramp((122, 84, 50, 255), 5, 0.35)
    canvas_col = ramp((222, 210, 180, 255), 5, 0.3)
    c.rect(2, 17, 29, 23, wood[2]); c.hline(2, 29, 17, wood[4]); c.hline(2, 29, 23, wood[0])          # skrzynia
    for x in range(6, 29, 6): c.vline(x, 18, 22, wood[1])
    m = c.ellipse_mask(15.5, 17, 12.5, 11)
    m[17:, :] = False
    c.shaded(m, canvas_col, 13, 9, 12, 10)                                                         # buda
    for x in (7, 15, 23): c.vline(x, 7, 16, canvas_col[1])
    for cx in (8, 24):                                                                             # koła
        c.ellipse(cx, 25, 4.5, 4.5, wood[0]); c.ellipse(cx, 25, 3.2, 3.2, wood[3]); c.ellipse(cx, 25, 1.2, 1.2, wood[0])
        c.line(cx - 3, 25, cx + 3, 25, wood[1]); c.line(cx, 22, cx, 28, wood[1])
    c.thick(29, 21, 52, 20, wood[1], 1)                                                            # dyszel do jarzma
    # para wołów: dalszy (ciemniejszy, wyżej) i bliższy
    far = quad('wagon_ox_far', '#4e3a2c', '#6e5644', leg=5, snout=3, ears='round', tail='tuft', bulk=1.15, horns='ox', s=0.95)
    near = quad('wagon_ox', '#8c6a48', '#b8987a', leg=5, snout=3, ears='round', tail='tuft', bulk=1.15, horns='ox', s=0.95)
    c.paste(far, 33, -4)
    c.paste(near, 29, 0)
    # jarzmo: belka na karkach obu wołów
    yk = ramp((96, 64, 36, 255), 4, 0.3)
    c.thick(49, 9, 53, 15, yk[1], 1); c.px(50, 9, yk[3]); c.px(52, 14, yk[0])
    c.outline(k=0.4)
    return c


ROLE_CULT = dict(shirt='#2a2030', style='robe', pants='#1e1a22', boots='#1a1418', hat='hood_dark', hat_col='#2a2232', weapon='dagger', trim='#6a2a8a')


def tarczogrzbiet():
    c = Canvas(32, 32)
    base = 29
    c.shadow(16, base, 9, 2, 70)
    skin = ramp((150, 120, 90, 255), 5, 0.3)
    shell = ramp((190, 170, 120, 255), 6, 0.45)
    # mocne tylne nogi (kangur)
    c.thick(11, 20, 9, base, skin[2], 3); c.hline(7, 13, base, skin[1])
    c.line(6, 22, 2, 27, skin[2]); c.line(6, 23, 3, 28, skin[1])  # ogon
    m = c.ellipse_mask(13, 17, 8, 7)
    c.shaded(m, shell, 12, 15, 8, 7)
    for x in range(6, 21, 3):
        for y in range(11, 24):
            if m[y, x]:
                c.px(x, y, shell[1])
    c.blob(22, 11, 3.5, 3, skin)
    c.poly([(24, 10), (28, 12), (24, 13)], skin[3])
    c.px(22, 10, (20, 20, 20, 255))
    c.line(20, 17, 23, 20, skin[2])
    for _ in range(4):
        c.px(R('tg').randint(8, 18), R('tg2').randint(12, 16), (255, 255, 240, 255))
    c.outline(k=0.3)
    return c


def mossify(c, name):
    rng = R(name)
    ys, xs = np.nonzero(c.a[:, :, 3] > 0)
    for _ in range(len(xs) // 9):
        j = rng.randrange(len(xs))
        cc = c.get(xs[j], ys[j])
        if sum(cc[:3]) > 60:
            c.px(xs[j], ys[j], (70, 110, 50, 255) if rng.random() < 0.6 else (100, 140, 60, 255))
    return c


def trinket_glints(c, name):
    """Gnyk Błyskotnik: tobół większy od niego i świecidełka przy pasie (mosiądz, szkło)."""
    sack = ramp((128, 98, 62, 255), 4, 0.35)
    body = c.a.copy()
    c.ellipse(8, 15, 6, 7.5, (40, 28, 18, 255))   # obrys tobołu (reszta postaci ma już obrys)
    c.blob(8, 15, 5, 6.5, sack)
    c.line(5, 10, 11, 21, sack[0])
    c.px(8, 8, (90, 70, 46, 255)); c.px(9, 9, (90, 70, 46, 255))
    front = body[:, :, 3] > 0
    c.a[front] = body[front]                      # tobół za plecami – postać zostaje na wierzchu
    rng = R(name)
    for (x, y) in ((6, 13), (9, 17), (7, 19), (14, 24), (17, 24), (19, 23)):
        c.px(x, y, (250, 220, 110, 255) if rng.random() < 0.6 else (180, 230, 255, 255))
    return c


def fungal(c, name):
    rng = R(name)
    ys, xs = np.nonzero(c.a[:, :, 3] > 0)
    for _ in range(9):
        j = rng.randrange(len(xs))
        x, y = xs[j], ys[j]
        c.px(x, y, (200, 190, 170, 255)); c.px(x + 1, y, (170, 160, 140, 255)); c.px(x, y - 1, (220, 210, 190, 255))
    for _ in range(14):
        j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (180, 200, 160, 200))
    return c
