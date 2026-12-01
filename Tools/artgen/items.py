# Arthalion – ikony przedmiotów 32x32.
import math, re
import numpy as np
from core import *

STEEL = {'iron': '#a0a4ac', 'steel': '#c8ccd4', 'red_steel': '#c0503a', 'morgras': '#7a7c80', 'lanar': '#8ad0e8', 'gold': '#e0b84a', 'ice': '#bfefff'}
ELEM = {'fire': '#ff7a2a', 'ice': '#bfefff', 'water': '#4aa3ff', 'earth': '#c49a5a', 'air': '#e8e8a0', 'death': '#9a5cff'}
WOOD = (120, 84, 50, 255)


def metal_of(iid):
    if iid.startswith('bone_'):
        return hx('#e6dcc0')
    if iid in ('silver_dagger', 'silver_sword'):
        return hx('#d9e4ee')
    for k in ('red_steel', 'steel', 'iron', 'morgras', 'lanar', 'gold'):
        if k in iid:
            return hx(STEEL[k])
    if 'rowny' in iid:
        for e, c in ELEM.items():
            if e in iid:
                return hx(c)
    if 'lodowy' in iid:
        return hx(STEEL['ice'])
    return hx('#b8bcc4')


def blade(c, x0, y0, x1, y1, col, w=2):
    p = ramp(col, 5, 0.4)
    c.thick(x0, y0, x1, y1, p[2], w)
    c.line(x0 - 1, y0, x1 - 1, y1, p[4])
    c.line(x0 + (w - 1), y0 + 1, x1 + (w - 1), y1 + 1, p[1])


def axe_icon(c, col, iid):
    wood = ramp(WOOD, 5, 0.35)
    metal = ramp(col, 5, 0.45)
    edge = hx('#cbd0d8')
    if iid == 'lodowy_kat':
        wood = ramp(hx('#42677c'), 5, 0.42)
        edge = hx('#e5faff')
    elif iid == 'red_steel_axe':
        edge = hx('#ffad86')

    # Trzonek zwęża się pod głowicą, z oddzielnym chwytem i grzbietem drewna.
    c.poly([(3, 27), (16, 12), (22, 6), (24, 8), (11, 25), (6, 30), (4, 30)], wood[1])
    c.line(4, 27, 22, 7, wood[3])
    c.line(5, 28, 22, 8, wood[2])
    for x, y in ((5, 26), (7, 24), (9, 22)):
        c.line(x, y, x + 2, y + 1, wood[0])
        c.px(x, y, wood[4])

    if iid == 'lodowy_kat':
        # Dwa lodowe skrzydła, po bokach głowy orła.
        outline = [(4, 4), (11, 4), (15, 6), (19, 8), (22, 5), (27, 5), (29, 8),
                   (26, 9), (24, 12), (28, 18), (29, 25), (26, 24), (24, 20),
                   (24, 24), (20, 21), (18, 16), (15, 13), (9, 12), (6, 9)]
        c.shaded(c.mask_poly(outline), metal)
        c.poly([(4, 4), (10, 5), (15, 8), (19, 11), (14, 10), (10, 8)], metal[3])
        c.poly([(20, 12), (24, 13), (27, 18), (29, 25), (26, 23), (23, 17)], metal[1])
        c.line(5, 4, 12, 5, edge)
        c.line(6, 8, 11, 11, edge)
        c.line(25, 16, 28, 23, edge)
        c.line(21, 16, 23, 21, metal[4])
        c.line(20, 9, 25, 6, edge)
        c.px(25, 7, hx('#294a6d'))
    elif iid == 'red_steel_axe':
        # Dwa ostrza i nitowane, mosiężne osadzenie.
        left = [(3, 8), (7, 4), (12, 3), (13, 7), (18, 10), (18, 13), (12, 14), (8, 19), (5, 16), (3, 12)]
        right = [(18, 11), (22, 13), (27, 12), (29, 16), (29, 20), (26, 24), (22, 23), (22, 19), (17, 15)]
        c.shaded(c.mask_poly(left), metal)
        c.shaded(c.mask_poly(right), metal)
        c.poly([(3, 8), (7, 4), (12, 3), (12, 5), (8, 6), (5, 10), (5, 13), (8, 17), (8, 19), (4, 15), (3, 12)], edge)
        c.poly([(27, 12), (29, 16), (29, 20), (26, 24), (22, 23), (23, 21), (26, 21), (27, 18), (26, 14)], edge)
        c.poly([(14, 10), (20, 9), (23, 12), (20, 16), (17, 16), (14, 13)], hx('#63312c'))
        c.line(15, 10, 20, 9, hx('#c58c54'))
        c.px(17, 12, hx('#f1c788'))
        c.px(20, 13, hx('#d49859'))
    else:
        if iid == 'battle_axe':
            head = [(4, 7), (9, 3), (15, 3), (15, 6), (21, 8), (25, 11), (22, 15),
                    (16, 13), (12, 15), (10, 21), (6, 20), (3, 16), (2, 12)]
            bevel = [(4, 7), (9, 3), (15, 3), (14, 5), (9, 5), (6, 8), (4, 12),
                     (5, 16), (7, 18), (10, 19), (10, 21), (6, 20), (3, 16), (2, 12)]
        else:
            head = [(6, 7), (10, 4), (15, 5), (16, 8), (22, 9), (23, 12), (20, 14),
                    (16, 12), (11, 15), (9, 17), (6, 14), (5, 10)]
            bevel = [(6, 7), (10, 4), (12, 4), (10, 6), (8, 8), (7, 11), (8, 14),
                     (10, 15), (9, 17), (6, 14), (5, 10)]
        c.shaded(c.mask_poly(head), metal)
        c.poly(bevel, edge)
        c.line(11, 9, 16, 10, metal[3])
        c.line(15, 12, 20, 13, metal[1])
        c.px(19, 10, metal[4])


def diag_weapon(c, kind, col, iid):
    p = ramp(col, 5, 0.4)
    w = ramp(WOOD, 4, 0.3)
    gold = (220, 180, 70, 255)
    if kind in ('sword', 'dagger'):
        L = 18 if kind == 'sword' else 10
        # klinga po przekątnej od lewego-dolnego do prawego-górnego
        sx, sy = 9, 23
        ex, ey = sx + L, sy - L
        for k in range(L):
            x, y = sx + k, sy - k
            c.px(x, y, p[4]); c.px(x + 1, y, p[2]); c.px(x + 1, y + 1, p[1])
        c.px(ex + 1, ey - 1, p[4])
        c.line(5, 21, 11, 27, gold); c.line(6, 21, 12, 27, mul(gold, 0.7))
        c.line(4, 28, 7, 25, w[2]); c.line(5, 28, 8, 25, w[1])
        c.px(3, 29, gold)
        if 'rowny' in iid:
            for k in range(0, L, 3):
                c.px(sx + k + 2, sy - k - 1, mix(col, (255, 255, 255, 255), 0.5)[:3] + (180,))
    elif kind == 'axe':
        axe_icon(c, col, iid)
    elif kind == 'mace':
        c.thick(7, 27, 19, 13, w[2], 2)
        if 'hammer' in iid:
            m = c.mask_poly([(16, 6), (26, 14), (22, 18), (12, 10)])
            c.shaded(m, p)
        elif 'club' in iid:
            c.thick(7, 27, 22, 9, (110, 80, 50, 255), 4); c.blob(22, 9, 5, 5, ramp((120, 86, 54, 255) if 'bone' not in iid else (214, 196, 160, 255), 4, 0.3))
            for k in range(4):
                c.px(19 + k * 2, 6 + (k % 2) * 5, (200, 200, 200, 255))
        else:
            c.blob(21, 10, 5, 5, p)
            for a in range(6):
                ang = a / 6 * math.tau
                c.px(21 + math.cos(ang) * 6, 10 + math.sin(ang) * 6, p[3])
    elif kind == 'spear':
        c.thick(4, 29, 23, 10, w[2], 2)
        m = c.mask_poly([(22, 11), (28, 3), (25, 12)] if 'narwhal' not in iid else [(18, 15), (29, 2), (21, 16)])
        c.shaded(m, p if 'narwhal' not in iid else ramp((235, 230, 215, 255), 5, 0.3))
        if 'narwhal' in iid:
            for k in range(0, 12, 2):
                c.px(19 + k, 14 - k, (200, 190, 170, 255))
    elif kind == 'staff':
        sc = {'fire_staff': (60, 44, 36, 255), 'ice_staff': (226, 236, 240, 255), 'oak_staff': (110, 76, 44, 255), 'ash_staff': (160, 130, 90, 255), 'temple_staff': (200, 180, 140, 255), 'lanar_staff': (90, 140, 170, 255), 'golden_willow_staff': (210, 170, 60, 255), 'wiedoslaw_staff': (104, 80, 54, 255)}.get(iid, WOOD)
        sp = ramp(sc, 4, 0.3)
        c.thick(6, 28, 23, 7, sp[2], 2); c.line(5, 28, 22, 7, sp[3])
        if iid == 'temple_staff':
            c.ellipse(24, 6, 3, 3, (255, 220, 120, 255)); c.px(23, 5, (255, 255, 230, 255))
        elif iid == 'lanar_staff':
            c.ellipse(24, 6, 3, 3, (120, 220, 255, 255)); c.px(23, 5, (230, 250, 255, 255))
        elif iid == 'fire_staff':
            c.blob(24, 6, 3, 3, ramp((40, 36, 40, 255), 4, 0.3)); c.px(25, 4, (255, 120, 40, 255)); c.px(24, 3, (255, 200, 90, 255)); c.px(23, 5, (255, 150, 60, 255))
        elif iid == 'ice_staff':
            c.ellipse(24, 6, 3, 3, (190, 240, 255, 255)); c.px(23, 5, (255, 255, 255, 255))
            for x, y in ((10, 23), (14, 18), (19, 12)):
                c.px(x, y, (200, 240, 255, 255))
        elif iid == 'golden_willow_staff':
            for k in range(4):
                c.line(22, 8, 22 + k * 2 - 3, 2 + k, (230, 200, 90, 255))
        elif iid == 'wiedoslaw_staff':
            for x, y in ((12, 21), (17, 14)):
                c.px(x, y, sp[0]); c.px(x + 1, y - 1, sp[0])
            c.poly([(23, 7), (27, 3), (28, 6), (25, 9)], (110, 160, 70, 255)); c.line(23, 7, 27, 4, (160, 200, 100, 255))
            c.poly([(21, 6), (19, 2), (22, 3)], (90, 140, 60, 255))
            c.ellipse(22, 9, 1.5, 1.5, (240, 170, 60, 255)); c.px(22, 8, (255, 230, 150, 255))
        else:
            c.blob(23, 7, 2.5, 2.5, sp)
    elif kind in ('bow', 'crossbow'):
        if kind == 'bow':
            big = 'longbow' in iid or 'drimhar' in iid
            r = 13 if big else 11
            for k in range(-r, r + 1):
                ang = k / r * 1.1
                x = 9 + int(round(math.cos(ang) * 8)) - 4
                y = 16 + k
                c.px(x + 8, y, w[2]); c.px(x + 9, y, w[1])
            c.vline(9, 16 - r, 16 + r, (235, 235, 225, 255))
            c.px(13, 15, w[3]); c.px(13, 16, (180, 140, 90, 255))
        else:
            c.thick(16, 6, 16, 27, w[2], 3)
            for k in range(-10, 11):
                c.px(16 + k, 10 + int(abs(k) * 0.35), p[2]); c.px(16 + k, 11 + int(abs(k) * 0.35), p[1])
            c.hline(6, 26, 13, (235, 235, 225, 255))
            c.rect(14, 20, 18, 23, (90, 90, 96, 255))


def potion(c, col, shape='round', cork=True):
    p = ramp(col, 5, 0.38)
    glass = (210, 230, 240, 255)
    if shape == 'round':
        m = c.ellipse_mask(16, 20, 7, 7)
        c.shaded(m, p, 16, 20, 7, 7)
        c.rect(14, 9, 18, 13, (190, 215, 230, 200))
        c.px(13, 17, (255, 255, 255, 255)); c.px(13, 18, (240, 250, 255, 255)); c.px(14, 16, (255, 255, 255, 220))
    elif shape == 'tall':
        c.shaded(c.mask_poly([(11, 13), (21, 13), (21, 27), (11, 27)]), p)
        c.rect(14, 8, 18, 12, (190, 215, 230, 200))
        c.vline(12, 15, 25, (255, 255, 255, 200))
    elif shape == 'flat':
        c.shaded(c.mask_poly([(9, 14), (23, 14), (25, 26), (7, 26)]), p)
        c.rect(14, 9, 18, 13, (190, 215, 230, 200))
        c.hline(9, 14, 16, (255, 255, 255, 200))
    elif shape == 'jar':
        c.shaded(c.mask_poly([(9, 12), (23, 12), (23, 27), (9, 27)]), p)
        c.rect(8, 9, 24, 12, (150, 110, 70, 255)); c.hline(8, 24, 9, (180, 140, 90, 255))
        cork = False
    elif shape == 'vial':
        c.shaded(c.mask_poly([(13, 10), (19, 10), (19, 27), (13, 27)]), p)
        c.vline(14, 12, 25, (255, 255, 255, 180))
        c.rect(13, 6, 19, 9, (190, 215, 230, 200))
    if cork:
        top = 6 if shape != 'vial' else 3
        c.rect(14, top, 18, top + 3, (150, 110, 70, 255)); c.hline(14, 18, top, (180, 140, 90, 255))


def herb_icon(c, col, kind, rng):
    p = ramp(col, 5, 0.38)
    if kind == 'leaf':
        m = c.mask_poly([(6, 26), (12, 12), (22, 6), (26, 10), (20, 20)])
        c.shaded(m, p)
        c.line(7, 25, 23, 8, p[1])
        for k in range(4):
            c.line(10 + k * 3, 22 - k * 3, 13 + k * 3, 22 - k * 3 + 3, p[1])
    elif kind == 'root':
        for k in range(4):
            x0 = 10 + k * 3
            pts = [(x0, 6), (x0 + 2, 12), (x0 - 1, 18), (x0 + 1, 24), (x0 - 2, 28)]
            for i in range(len(pts) - 1):
                c.thick(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], p[2 + (k % 2)], 2)
        c.rect(9, 4, 22, 7, (90, 140, 60, 255))
    elif kind == 'petals':
        for a in range(5):
            ang = a / 5 * math.tau
            c.blob(16 + math.cos(ang) * 6, 16 + math.sin(ang) * 6, 4.5, 3.5, p)
        c.ellipse(16, 16, 2.5, 2.5, (240, 210, 80, 255))
    elif kind == 'flower':
        c.thick(16, 28, 16, 14, (80, 130, 60, 255), 2)
        c.blob(12, 22, 3, 1.6, ramp((80, 140, 60, 255), 4, 0.3))
        for a in range(6):
            ang = a / 6 * math.tau
            c.blob(16 + math.cos(ang) * 5, 11 + math.sin(ang) * 5, 3.5, 3, p)
        c.ellipse(16, 11, 2, 2, (250, 230, 120, 255))
    elif kind == 'powder':
        c.shaded(c.ellipse_mask(16, 21, 11, 6), ramp((150, 120, 90, 255), 4, 0.3))
        c.shaded(c.ellipse_mask(16, 18, 8, 5), p)
        for _ in range(10):
            c.px(rng.randint(9, 23), rng.randint(14, 22), p[4])
    elif kind == 'spores':
        for _ in range(16):
            x, y = rng.randint(6, 25), rng.randint(6, 25)
            c.blob(x, y, 1.6, 1.6, p)
    elif kind == 'mushroom':
        c.rect(14, 16, 18, 27, (220, 210, 190, 255)); c.vline(18, 16, 27, (180, 170, 150, 255))
        c.shaded(c.ellipse_mask(16, 14, 10, 7) & ~c.ellipse_mask(16, 22, 12, 6), p, 16, 13, 10, 7)
    elif kind == 'bark':
        c.shaded(c.mask_poly([(6, 10), (24, 6), (27, 22), (9, 26)]), p)
        for k in range(5):
            c.line(8 + k * 4, 9 - k // 2, 10 + k * 4, 25 - k // 2, p[1])
    elif kind == 'seeds':
        for _ in range(9):
            x, y = rng.randint(7, 24), rng.randint(10, 25)
            c.blob(x, y, 2.2, 1.6, p)
    elif kind == 'fibers':
        for k in range(7):
            c.line(6 + k * 2, 26, 12 + k * 2, 6, p[1 + k % 4])
        c.hline(9, 22, 16, (180, 150, 100, 255))


def part_icon(c, kind, col, rng):
    p = ramp(col, 5, 0.38)
    if kind == 'gland':
        c.shaded(c.ellipse_mask(16, 17, 8, 7), p, 15, 16, 8, 7)
        c.line(16, 10, 20, 5, mul(col, 0.7)); c.line(17, 10, 21, 5, mul(col, 0.6))
        c.px(13, 14, (255, 255, 255, 220))
    elif kind == 'heart':
        m = c.ellipse_mask(12, 13, 5.5, 5) | c.ellipse_mask(20, 13, 5.5, 5) | c.mask_poly([(7, 15), (25, 15), (16, 27)])
        c.shaded(m, p, 15, 15, 10, 10)
        c.px(11, 11, (255, 255, 255, 230)); c.px(12, 10, (255, 255, 255, 200))
    elif kind == 'scale':
        for (x, y) in ((11, 13), (20, 13), (15, 20), (11, 22), (20, 22)):
            m = c.ellipse_mask(x, y, 5, 5) & ~c.ellipse_mask(x, y + 5, 5, 3)
            c.shaded(m, p, x, y, 5, 5)
    elif kind == 'feather':
        c.line(8, 27, 24, 5, (220, 210, 190, 255))
        for k in range(14):
            x, y = 9 + k * 1.1, 25 - k * 1.5
            c.line(x, y, x - 4, y - 2, p[3]); c.line(x + 1, y, x + 5, y + 1, p[1])
    elif kind == 'eye':
        c.shaded(c.ellipse_mask(16, 16, 8, 8), ramp((240, 235, 225, 255), 4, 0.25))
        c.ellipse(17, 16, 4, 4, col); c.ellipse(17, 16, 2, 2, (10, 10, 10, 255)); c.px(15, 14, (255, 255, 255, 255))
    elif kind == 'vial':
        potion(c, col, 'vial')
    elif kind == 'horn':
        for k in range(14):
            r = 4 - k * 0.25
            c.blob(8 + k * 1.2, 26 - k * 1.3 + (k * k) * 0.02, max(1, r), max(1, r), p)
    elif kind == 'pelt':
        m = c.mask_poly([(5, 9), (12, 6), (20, 6), (27, 9), (25, 17), (28, 25), (20, 24), (16, 28), (12, 24), (4, 25), (7, 17)])
        c.shaded(m, p)
        ys, xs = np.nonzero(m)
        for _ in range(40):
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], p[rng.randint(1, 4)])
    elif kind == 'bone':
        c.thick(9, 23, 23, 9, (225, 218, 198, 255), 3)
        for (x, y) in ((8, 24), (10, 25), (24, 8), (22, 7)):
            c.blob(x, y, 2.2, 2.2, ramp((225, 218, 198, 255), 4, 0.3))
    elif kind == 'shards':
        for _ in range(5):
            x, y = rng.randint(8, 22), rng.randint(8, 22)
            c.poly([(x, y), (x + rng.randint(3, 6), y + 2), (x + 2, y + rng.randint(4, 7))], p[rng.randint(1, 4)])
    elif kind == 'crystal':
        c.poly([(16, 4), (23, 12), (20, 28), (12, 28), (9, 12)], p[2])
        c.poly([(16, 4), (16, 28), (12, 28), (9, 12)], p[3])
        c.line(16, 5, 16, 27, p[4]); c.px(13, 12, (255, 255, 255, 255))
    elif kind == 'wing':
        c.poly([(5, 8), (27, 6), (24, 14), (26, 20), (18, 18), (16, 25), (10, 18)], p[2])
        for k in range(4):
            c.line(6, 9, 26 - k * 3, 7 + k * 5, p[0])
    elif kind == 'brain':
        c.shaded(c.ellipse_mask(16, 17, 10, 8), p)
        for k in range(5):
            c.line(9 + k * 3, 12, 10 + k * 3, 22, p[1])
    elif kind == 'organ':
        c.shaded(c.ellipse_mask(16, 17, 9, 7), p)
        c.ellipse(16, 17, 3, 2, mix(col, (255, 255, 200, 255), 0.6))
    elif kind == 'slime':
        potion(c, col, 'jar')
    elif kind == 'whisker':
        for k in range(4):
            c.line(6, 20 + k * 2, 26, 10 + k * 4, (230, 220, 200, 255))
    elif kind == 'nose':
        c.shaded(c.ellipse_mask(16, 17, 8, 6), p)
        c.ellipse(13, 17, 1.5, 1.5, (40, 20, 20, 255)); c.ellipse(19, 17, 1.5, 1.5, (40, 20, 20, 255))
    elif kind == 'fat':
        c.shaded(c.mask_poly([(8, 12), (24, 10), (26, 24), (8, 25)]), ramp((235, 225, 190, 255), 4, 0.25))
    elif kind == 'tusk':
        for k in range(16):
            c.blob(7 + k * 1.2, 26 - k * 1.0 + (k * k) * 0.03, max(1, 2.8 - k * 0.12), max(1, 2.8 - k * 0.12), ramp((240, 232, 210, 255), 4, 0.3))


def armor_icon(c, slot, col, iid):
    if iid == 'harvest_wreath':
        band = c.ellipse_mask(16, 17, 12, 8) & ~c.ellipse_mask(16, 16, 8, 5)
        c.shaded(band, ramp(hx('#618446'), 5, 0.38), dither=False)
        for x, y, dx in ((4,16,-2),(8,12,-2),(12,10,-1),(20,10,1),(24,12,2),(27,16,2),(23,23,2),(9,23,-2)):
            c.line(x, y, x + dx, y - 3, hx('#a1b16a'))
            c.px(x + dx, y - 2, hx('#718b50'))
        for x, y, petals in ((8,13,'#668acb'),(16,10,'#d45554'),(24,14,'#718fce'),(21,23,'#cd4c51'),(11,23,'#d36256')):
            c.ellipse(x, y, 2, 2, hx(petals))
            c.px(x, y, hx('#efca82'))
        return
    p = ramp(col, 5, 0.38)
    if slot == 'body':
        m = c.mask_poly([(9, 6), (13, 6), (16, 9), (19, 6), (23, 6), (28, 11), (25, 15), (23, 13), (23, 27), (9, 27), (9, 13), (7, 15), (4, 11)])
        c.shaded(m, p, 16, 14, 12, 12)
        if 'chain' in iid or 'mail' in iid:
            ys, xs = np.nonzero(m)
            for y, x in zip(ys, xs):
                if (x + y) % 2 == 0:
                    c.px(x, y, mul(c.get(x, y), 0.8))
        if 'plate' in iid or 'breastplate' in iid or 'sun' in iid or 'colossus' in iid:
            c.line(16, 10, 16, 26, p[4]); c.hline(10, 22, 15, p[1])
        if 'colossus' in iid:   # błękitny kryształ w piersi
            c.blob(16, 14, 3, 3, ramp((110, 200, 240, 255), 4, 0.3)); c.px(15, 13, (230, 250, 255, 255))
        if 'bone_armor' in iid:   # płytki z ciosu na futrze
            for y in range(11, 25, 4):
                for x in range(11, 22, 4):
                    c.rect(x, y, x + 2, y + 2, (240, 232, 210, 255)); c.px(x + 2, y + 2, (170, 160, 140, 255))
        if 'scale' in iid or 'dragon' in iid:
            for y in range(10, 27, 3):
                for x in range(10 + (y % 2) * 2, 23, 4):
                    c.px(x, y, p[1]); c.px(x + 1, y + 1, p[3])
        if 'robe' in iid:
            c.rect(9, 20, 23, 29, p[2]); c.vline(16, 9, 29, (220, 190, 80, 255) if 'priest' in iid or 'lanar' in iid else p[1])
        if 'studded' in iid:
            for y in range(12, 26, 4):
                for x in range(11, 22, 4):
                    c.px(x, y, (220, 220, 220, 255))
        if 'sun' in iid:
            c.ellipse(16, 15, 3, 3, (255, 220, 90, 255))
        c.hline(9, 23, 22, mul(col, 0.6))
    elif slot == 'head':
        if 'circlet' in iid or 'tiara' in iid:
            c.ellipse(16, 18, 10, 5, p[3]); c.ellipse(16, 18, 8, 3.5, (0, 0, 0, 0))
            c.a[c.ellipse_mask(16, 18, 8, 3.5)] = 0
            c.blob(16, 13, 2.5, 2.5, ramp((120, 200, 255, 255) if 'circlet' in iid else (140, 220, 240, 255), 4, 0.3))
        elif 'cap' in iid:
            c.shaded(c.ellipse_mask(16, 18, 10, 9) & ~c.ellipse_mask(16, 28, 14, 6), p, 16, 16, 10, 9)
        elif 'hood' in iid:   # kaptur z supłami
            m = c.mask_poly([(16, 3), (25, 10), (27, 27), (21, 27), (16, 14), (11, 27), (5, 27), (7, 10)])
            c.shaded(m, p)
            c.poly([(16, 9), (20, 15), (16, 22), (12, 15)], (30, 26, 24, 255))
            for k in range(5):
                c.px(9 + k, 22 + (k % 2), mul(col, 0.6)); c.px(19 + k, 23 - (k % 2), mul(col, 0.6))
        else:
            m = c.ellipse_mask(16, 17, 10, 10)
            m[22:, :] = False
            c.shaded(m, p, 16, 15, 10, 10)
            c.rect(6, 22, 26, 24, p[2]); c.vline(16, 15, 26, p[1])
            if 'drimhar' in iid or 'horned' in iid:
                c.line(6, 14, 2, 6, (230, 220, 200, 255)); c.line(26, 14, 30, 6, (200, 190, 170, 255))
                if 'horned' in iid:
                    c.line(7, 14, 3, 7, (200, 190, 170, 255)); c.line(25, 14, 29, 7, (230, 220, 200, 255)); c.hline(6, 26, 20, (150, 154, 162, 255))
            if 'rogodziob' in iid:   # rogowy grzebień
                c.poly([(12, 9), (16, 2), (20, 9)], (60, 52, 46, 255)); c.line(16, 3, 16, 9, (120, 110, 100, 255))
    elif slot == 'legs':
        m = c.mask_poly([(9, 5), (23, 5), (24, 28), (18, 28), (16, 12), (14, 28), (8, 28)])
        c.shaded(m, p)
        c.hline(9, 23, 6, mul(col, 0.6))
        if 'chain' in iid:
            ys, xs = np.nonzero(m)
            for y, x in zip(ys, xs):
                if (x + y) % 2 == 0:
                    c.px(x, y, mul(c.get(x, y), 0.8))
        if 'greaves' in iid:
            c.hline(8, 14, 18, p[4]); c.hline(18, 24, 18, p[4])
    elif slot == 'cloak':
        if iid == 'dreamers_shroud':
            dusk = ramp(hx('#405071'), 5, 0.42)
            cloth = c.mask_poly([(12, 5), (19, 5), (23, 9), (26, 20), (29, 27), (22, 26), (18, 29), (13, 27), (4, 29), (8, 17), (9, 9)])
            c.shaded(cloth, dusk)
            c.poly([(11, 8), (12, 4), (17, 3), (21, 6), (20, 10), (17, 12), (12, 11)], dusk[4])
            c.poly([(13, 7), (17, 5), (19, 7), (17, 11), (14, 10)], dusk[0])
            c.line(12, 13, 9, 25, dusk[3]); c.line(17, 13, 17, 26, dusk[1]); c.line(20, 14, 24, 24, dusk[2])
            c.line(7, 27, 13, 25, hx('#9daec8')); c.line(18, 27, 22, 24, hx('#9daec8'))
            for x, y in ((11, 21), (19, 17), (14, 24), (23, 25), (22, 21)):
                c.px(x, y, hx('#c4d2de'))
            c.px(16, 12, hx('#dce8eb'))
            return
        m = c.mask_poly([(11, 5), (21, 5), (27, 28), (5, 28)])
        c.shaded(m, p)
        c.ellipse(16, 6, 6, 2.5, mul(col, 1.15))
        c.px(16, 7, (220, 190, 80, 255))
        for x in range(7, 26, 3):
            c.vline(x, 18, 27, mul(col, 0.8))
        if 'fur' in iid:
            c.hline(9, 23, 6, (200, 190, 170, 255)); c.hline(10, 22, 7, (180, 170, 150, 255))
        if 'wraith' in iid:   # postrzępiony, półprzejrzysty dół całunu
            for x in range(5, 28):
                d = 1 + (x * 7) % 4
                for y in range(29 - d, 30):
                    c.a[y, x] = 0
            for y in range(18, 27):
                for x in range(6, 27):
                    if c.a[y, x, 3] > 0 and (x + y) % 3 == 0: c.a[y, x, 3] = 170
    elif slot == 'amulet':
        c.line(9, 4, 14, 16, (210, 190, 120, 255)); c.line(23, 4, 18, 16, (190, 170, 100, 255))
        c.blob(16, 21, 6, 6, p)
        c.px(14, 18, (255, 255, 255, 230))
        if iid == 'arenda_amulet':   # krążek kory zalanej srebrem, oplecony zielonym korzeniem
            c.blob(16, 21, 6, 6, ramp((112, 84, 58, 255), 4, 0.35))
            c.line(12, 18, 20, 24, (205, 212, 220, 255)); c.line(13, 24, 19, 17, (180, 188, 198, 255)); c.px(16, 21, (235, 240, 245, 255))
            for (x, y) in ((10, 20), (11, 23), (13, 26), (16, 27), (19, 26), (21, 23), (22, 20)):
                c.px(x, y, (96, 150, 70, 255))
            c.px(22, 19, (130, 190, 90, 255))
        if iid == 'arena_champion_medal':   # złoty medalion z krukiem w dębowym wieńcu
            c.line(9, 4, 14, 16, (200, 40, 40, 255)); c.line(23, 4, 18, 16, (170, 30, 30, 255))
            c.blob(16, 21, 7, 7, ramp((228, 186, 70, 255), 4, 0.35))
            for (x, y) in ((10, 20), (11, 24), (13, 27), (19, 27), (21, 24), (22, 20)):
                c.px(x, y, (96, 130, 60, 255))
            c.poly([(13, 22), (16, 18), (19, 20), (20, 23), (17, 22), (14, 24)], (30, 26, 34, 255)); c.px(18, 19, (230, 220, 200, 255))
        if iid == 'festival_golden_arrow':   # złoty grot na łańcuszku
            c.blob(16, 21, 6, 6, ramp((90, 70, 50, 255), 4, 0.35))
            c.poly([(16, 14), (20, 21), (17, 20), (17, 27), (15, 27), (15, 20), (12, 21)], (238, 196, 74, 255)); c.vline(16, 15, 26, (255, 230, 140, 255))
        if iid == 'ash_feather':   # pióro kurhańca w popiele, czerwona końcówka
            c.blob(16, 21, 6, 6, ramp((96, 90, 86, 255), 4, 0.35))
            c.line(12, 26, 21, 15, (225, 215, 195, 255)); c.line(13, 26, 22, 16, (180, 170, 150, 255))
            c.px(21, 14, (200, 50, 40, 255)); c.px(22, 15, (200, 50, 40, 255)); c.px(22, 14, (230, 90, 50, 255))
            c.px(15, 22, (255, 150, 60, 255)); c.px(18, 24, (255, 120, 40, 255))
    elif slot == 'ring':
        c.ellipse(16, 18, 7, 7, p[3]); c.ellipse(16, 18, 4.5, 4.5, (0, 0, 0, 0))
        c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
        c.blob(16, 10, 3, 3, ramp(col, 4, 0.3) if 'silver' not in iid else ramp((120, 200, 255, 255), 4, 0.3))
        if iid == 'night_wanderer_ring':
            c.ellipse(16, 18, 7, 7, hx('#515369'))
            c.ellipse(16, 17, 6, 5.5, hx('#85899e'))
            c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
            c.blob(16, 10, 4, 4, ramp(hx('#363553'), 5, 0.48))
            c.poly([(16, 7), (14, 9), (14, 11), (16, 13), (19, 11), (16, 11), (15, 9)], hx('#d1def2'))
        if iid == 'festival_tourney_ring':   # srebrny sygnet ze skrzyżowanymi mieczami
            c.ellipse(16, 18, 7, 7, (196, 200, 210, 255)); c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
            c.blob(16, 10, 4, 3.5, ramp((170, 176, 188, 255), 4, 0.3)); c.line(13, 8, 19, 12, (60, 60, 70, 255)); c.line(19, 8, 13, 12, (60, 60, 70, 255))
        if iid == 'festival_flame_crystal':   # kryształ z iskrą w złotej oprawie
            c.ellipse(16, 18, 7, 7, (220, 180, 70, 255)); c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
            c.poly([(16, 4), (20, 9), (16, 15), (12, 9)], (150, 210, 255, 255)); c.px(16, 9, (255, 170, 60, 255)); c.px(16, 8, (255, 230, 150, 255)); c.px(15, 10, (255, 120, 40, 255))
        if 'thief' in iid:   # złota obrączka, fioletowe oczko jak źrenica
            c.ellipse(16, 18, 7, 7, (220, 180, 70, 255)); c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
            c.blob(16, 10, 3.5, 3, ramp((150, 100, 220, 255), 4, 0.3)); c.vline(16, 8, 12, (30, 20, 40, 255))
        if iid == 'barrow_ring':   # valorański pierścień grobowy: poczerniałe srebro, ziemia w rowkach, oczko jak zaschnięta krew
            c.ellipse(16, 18, 7, 7, hx('#4a4c52')); c.ellipse(16, 17, 6, 5.5, hx('#7c7f88'))
            c.a[c.ellipse_mask(16, 18, 4.5, 4.5)] = 0
            for (x, y) in ((10, 20), (12, 24), (20, 24), (22, 19)):
                c.px(x, y, hx('#5a4632'))
            c.blob(16, 10, 3.5, 3.5, ramp(hx('#5a1a22'), 4, 0.35)); c.px(15, 9, hx('#c8a0a8'))


def book_icon(c, iid, col):
    p = ramp(col, 5, 0.35)
    if iid.startswith('lit_') or iid in ('lanar_fragment',):
        if iid == 'lanar_fragment':
            c.poly([(6, 8), (24, 5), (27, 24), (9, 28)], (210, 200, 170, 255))
            for y in range(10, 26, 3):
                c.line(9, y, 24, y - 2, (80, 140, 180, 255))
            c.poly([(20, 22), (27, 24), (24, 28)], (0, 0, 0, 0))
            return
        # zwój
        c.rect(8, 7, 24, 25, (230, 220, 190, 255))
        for y in range(10, 23, 3):
            c.hline(10, 22, y, (130, 110, 90, 255))
        c.shaded(c.ellipse_mask(16, 6, 10, 2.5), ramp((200, 185, 150, 255), 4, 0.3))
        c.shaded(c.ellipse_mask(16, 26, 10, 2.5), ramp((200, 185, 150, 255), 4, 0.3))
        c.rect(14, 15, 18, 17, p[2])
        return
    c.rect(7, 6, 24, 27, p[2]); c.vline(7, 6, 27, p[4]); c.vline(8, 6, 27, p[3])
    c.rect(22, 7, 25, 27, (235, 228, 205, 255)); c.vline(25, 7, 27, (200, 190, 170, 255))
    c.hline(7, 25, 27, p[0])
    c.rect(12, 11, 19, 16, mul(col, 0.7))
    sym = (230, 200, 90, 255)
    c.px(15, 13, sym); c.px(16, 13, sym); c.px(15, 14, sym); c.px(16, 12, sym)


def generic_icon(c, iid, name, t, rng):
    """Dobiera kształt ikony na podstawie id/nazwy przedmiotu."""
    pass


def special_weapon(c, iid):
    """Osobne ikony broni z podręcznika (żeby kiścień nie wyglądał jak buzdygan, a pistolet jak kusza)."""
    w = ramp(WOOD, 4, 0.3)
    st = ramp(hx('#b8bcc4'), 5, 0.4)
    dk = ramp(hx('#6a6c74'), 5, 0.4)
    gold = (220, 180, 70, 255)
    if iid == 'smith_hammer':
        c.thick(8, 27, 20, 12, w[2], 3); c.line(8, 26, 19, 12, w[3])
        hd = c.mask_poly([(15, 8), (18, 4), (27, 12), (24, 16)])
        c.shaded(hd, dk)
        c.line(15, 8, 18, 4, st[4]); c.line(24, 16, 27, 12, st[1])
        return True
    if iid == 'morgras_ripper':
        obsidian = ramp(hx('#4d425b'), 5, 0.48)
        c.thick(7, 27, 21, 10, w[2], 3)
        c.line(7, 26, 20, 10, w[3])
        c.shaded(c.mask_poly([(5, 8), (9, 5), (13, 6), (16, 4), (23, 9),
                              (21, 13), (25, 16), (19, 17), (15, 21), (12, 17),
                              (8, 17), (10, 14), (6, 13), (8, 11)]), obsidian)
        c.line(5, 8, 9, 5, hx('#9586a9'))
        c.line(6, 13, 10, 14, obsidian[4])
        c.line(9, 8, 15, 9, obsidian[3])
        c.line(17, 9, 22, 14, hx('#a5794f'))
        c.line(19, 8, 23, 12, hx('#805638'))
        for x, y in ((8, 25), (10, 23), (12, 20)):
            c.line(x, y, x + 2, y + 1, hx('#483039'))
    elif iid == 'knife':
        for k in range(9):
            c.px(12 + k, 20 - k, st[4]); c.px(13 + k, 20 - k, st[2]); c.px(13 + k, 21 - k, st[1])
        c.thick(7, 25, 12, 20, w[2], 2)
    elif iid == 'last_witness':
        c.thick(6, 26, 13, 19, hx('#33282d'), 3)
        for x, y in ((7, 24), (9, 22), (11, 20)):
            c.line(x, y, x + 1, y + 1, hx('#937374'))
        c.poly([(12, 18), (18, 10), (29, 3), (22, 15), (15, 21)], hx('#a34643'))
        c.line(13, 18, 28, 4, hx('#f4ac92'))
        c.line(16, 20, 22, 14, hx('#632833'))
        for x, y in ((17, 16), (20, 13), (23, 10)):
            c.px(x, y, hx('#f6cfab'))
        c.thick(10, 17, 16, 23, hx('#8f6944'), 2)
        c.line(10, 17, 15, 22, hx('#e9c185'))
        c.blob(6, 26, 2, 2, ramp(hx('#b08a59'), 3, 0.3))
    elif iid == 'knuckles':
        for k in range(4):
            c.blob(10 + k * 4, 14, 2.2, 2.6, dk)
            c.px(10 + k * 4, 14, (0, 0, 0, 0))
        c.rect(8, 18, 24, 20, dk[2]); c.hline(8, 24, 18, dk[4])
        for k in range(4):
            c.px(10 + k * 4, 11, st[4])
    elif iid == 'cudgel':
        c.thick(7, 27, 22, 9, w[2], 3); c.blob(22, 9, 3.5, 3.5, w)
        c.line(9, 25, 12, 22, (70, 70, 74, 255))
    elif iid == 'spiked_club':
        c.thick(7, 27, 21, 10, w[2], 3); c.blob(21, 10, 4.5, 4.5, w)
        for a in range(8):
            ang = a / 8 * math.tau
            c.px(21 + math.cos(ang) * 5.5, 10 + math.sin(ang) * 5.5, st[4])
    elif iid == 'war_pick':
        c.thick(7, 27, 19, 12, w[2], 2)
        c.poly([(15, 9), (21, 13), (28, 22), (22, 15), (17, 13)], st[2]); c.line(21, 13, 28, 22, st[4])
        c.poly([(18, 10), (16, 5), (21, 9)], st[3])
    elif iid == 'flail':
        c.thick(5, 28, 12, 19, w[2], 2)
        for k in range(5):
            c.px(13 + k, 17 - k, dk[3]); c.px(14 + k, 17 - k, dk[1])
        c.blob(22, 10, 4.5, 4.5, dk)
        for a in range(6):
            ang = a / 6 * math.tau
            c.px(22 + math.cos(ang) * 5.5, 10 + math.sin(ang) * 5.5, st[4])
    elif iid in ('saber', 'rapier', 'greatsword', 'storm_blade'):
        col = {'storm_blade': hx('#7ac8ff'), 'greatsword': hx('#c0c4cc')}.get(iid, hx('#c8ccd4'))
        p = ramp(col, 5, 0.4)
        L = {'saber': 17, 'rapier': 20, 'greatsword': 22, 'storm_blade': 18}[iid]
        sx, sy = 9, 23
        for k in range(L):
            bend = int(round((k / L) ** 2 * 3)) if iid == 'saber' else 0
            x, y = sx + k + bend, sy - k + bend
            c.px(x, y, p[4])
            if iid != 'rapier':
                c.px(x + 1, y, p[2]); c.px(x + 1, y + 1, p[1])
                if iid == 'greatsword':
                    c.px(x + 2, y + 1, p[1])
        if iid == 'rapier':   # kosz osłaniający dłoń
            for a in range(10):
                ang = a / 10 * math.tau
                c.px(8 + math.cos(ang) * 3, 24 + math.sin(ang) * 3, gold)
        else:
            c.line(5, 21, 11, 27, gold); c.line(6, 21, 12, 27, mul(gold, 0.7))
        hl = 5 if iid == 'greatsword' else 3
        c.line(7 - hl, 26 + hl, 7, 26, w[2]); c.line(8 - hl, 26 + hl, 8, 26, w[1])
        if iid == 'storm_blade':
            for (x, y) in ((14, 15), (18, 12), (22, 7), (25, 4), (16, 11)):
                c.px(x, y, (230, 250, 255, 255)); c.px(x + 1, y - 1, (150, 220, 255, 200))
    elif iid in ('glaive', 'halberd', 'catch_pole'):
        c.thick(4, 29, 22, 11, w[2], 2)
        if iid == 'glaive':
            c.poly([(20, 13), (25, 3), (28, 6), (23, 15)], st[3]); c.line(25, 3, 28, 6, st[4])
        elif iid == 'halberd':
            c.poly([(22, 11), (28, 3), (25, 12)], st[3])
            c.poly([(17, 11), (22, 6), (26, 15), (21, 17)], st[2]); c.line(22, 6, 26, 15, st[4])
            c.poly([(17, 15), (13, 13), (16, 17)], st[1])
        else:
            for a in range(14):
                ang = a / 14 * math.tau
                c.px(25 + math.cos(ang) * 4, 7 + math.sin(ang) * 4, dk[3])
            for a in range(0, 14, 2):
                ang = a / 14 * math.tau
                c.px(25 + math.cos(ang) * 3, 7 + math.sin(ang) * 3, st[4])
    elif iid == 'dune_guardian_spear':
        c.thick(4, 28, 22, 10, w[2], 3); c.line(4, 27, 21, 10, w[3])
        c.thick(10, 23, 16, 17, hx('#3b6983'), 3)
        c.line(10, 22, 16, 16, hx('#83acb9'))
        c.poly([(18, 14), (19, 8), (23, 7), (29, 2), (28, 9), (25, 13), (22, 14)], hx('#a98548'))
        c.poly([(20, 12), (22, 7), (29, 2), (26, 10), (23, 12)], hx('#e5c67a'))
        c.line(20, 12, 28, 3, hx('#ffe3aa')); c.line(18, 14, 22, 14, hx('#8e713f'))
    elif iid == 'ancestors_hammer':
        c.thick(7, 28, 20, 13, w[2], 3); c.line(7, 27, 19, 13, w[3])
        c.thick(7, 29, 11, 24, hx('#4b3833'), 3)
        c.poly([(11, 10), (16, 5), (22, 8), (27, 9), (29, 14), (26, 19), (20, 18), (17, 14)], dk[2])
        c.poly([(11, 10), (16, 5), (21, 8), (17, 12)], st[3]); c.line(12, 10, 16, 6, st[4])
        c.poly([(23, 10), (27, 10), (29, 14), (26, 19), (21, 17)], st[1]); c.line(27, 10, 29, 14, st[3])
        for x,y in ((18, 10), (20, 12), (22, 14)):
            c.line(x, y, x - 2, y + 2, hx('#cf925e'))
    elif iid == 'warhammer':   # jednoręczny: krótki trzonek, kwadratowy obuch i dziób z tyłu
        c.thick(8, 28, 18, 14, w[2], 2); c.line(8, 27, 17, 14, w[3])
        c.rect(7, 26, 9, 28, dk[2])
        c.poly([(19, 10), (27, 18), (17, 13)], dk[2]); c.line(20, 10, 27, 18, st[3])
        hd = c.mask_poly([(11, 11), (15, 5), (21, 9), (17, 15)])
        c.shaded(hd, dk)
        c.line(11, 11, 15, 5, st[4]); c.line(12, 11, 16, 5, st[3]); c.line(17, 15, 21, 9, dk[0])
        c.px(16, 10, st[2]); c.px(17, 9, st[2])
    elif iid == 'dawn_mace':   # Jutrzenka: biały mosiądz, piórowa głowica, poświata
        gl = ramp((246, 232, 180, 255), 5, 0.35)
        for a in range(16):
            ang = a / 16 * math.tau
            c.px(21 + math.cos(ang) * 9, 10 + math.sin(ang) * 9, (255, 240, 170, 70))
            c.px(21 + math.cos(ang) * 7.5, 10 + math.sin(ang) * 7.5, (255, 245, 200, 120))
        c.thick(7, 28, 18, 14, (90, 70, 50, 255), 2); c.line(7, 27, 17, 14, (150, 120, 80, 255))
        c.rect(6, 26, 9, 29, gold)
        c.blob(21, 10, 4.5, 4.5, gl)
        for a in range(6):
            ang = a / 6 * math.tau + 0.3
            c.line(21 + math.cos(ang) * 3, 10 + math.sin(ang) * 3, 21 + math.cos(ang) * 6.5, 10 + math.sin(ang) * 6.5, gl[3])
        c.px(21, 4, (255, 255, 230, 255)); c.px(20, 9, (255, 255, 255, 255))
    elif iid == 'scorpion_spear':   # drzewce z żądłem skorpiona zamiast grotu
        c.thick(4, 29, 21, 12, w[2], 2)
        c.rect(19, 12, 22, 15, (60, 50, 40, 255))
        sp = ramp((150, 96, 40, 255), 5, 0.4)
        c.shaded(c.mask_poly([(20, 12), (24, 6), (28, 3), (27, 8), (23, 13)]), sp)
        c.poly([(27, 3), (29, 1), (29, 5)], (40, 30, 24, 255))
        c.px(29, 6, (130, 230, 70, 255)); c.px(29, 7, (90, 190, 50, 255))
        for k in range(3):
            c.px(21 + k * 2, 10 - k * 2, sp[0])
    elif iid in ('steppe_bow', 'drenir_bow', 'saelor_bow'):
        if iid == 'steppe_bow':   # łuk refleksyjny: rogowe ramiona z odgiętymi końcami, ciemny majdan
            lim = ramp((200, 170, 120, 255), 4, 0.3); grip = (70, 40, 30, 255); strg = (235, 235, 225, 255)
        elif iid == 'saelor_bow':  # Szept Jesionu: jasny jesion, zielony oplot majdanu, srebrzysta cięciwa
            lim = ramp((228, 210, 168, 255), 4, 0.3); grip = (58, 104, 64, 255); strg = (225, 235, 240, 255)
        else:                      # Cierń Puszczy: żywe drewno, liście i pnącze zamiast cięciwy
            lim = ramp((96, 80, 48, 255), 4, 0.3); grip = (70, 110, 50, 255); strg = (120, 200, 90, 255)
        if iid == 'steppe_bow':   # ramiona cofają się ku cięciwie, końce odginają się do przodu
            half = [(21, 16), (21, 15), (21, 14), (20, 13), (20, 12), (19, 11), (19, 10), (18, 9), (17, 8), (16, 7), (15, 6), (14, 5), (14, 4), (15, 3), (16, 2), (17, 2)]
        else:
            half = [(15 + int(round((1 - (k / 12) ** 2) * 6)), 16 - k) for k in range(0, 13)]
        pts = [(x, 32 - y) for (x, y) in reversed(half)] + half
        for (x, y) in pts:
            c.px(x, y, lim[2]); c.px(x + 1, y, lim[1])
        st_top = (14, 5) if iid == 'steppe_bow' else half[-1]
        c.vline(st_top[0], st_top[1], 32 - st_top[1], strg)
        c.rect(20, 14, 22, 18, grip)
        if iid == 'saelor_bow':   # wąskie żłobienia z liśćmi jesionu i pióro przy majdanie
            for (x, y) in ((18, 8), (19, 24)):
                c.px(x, y, (120, 170, 90, 255)); c.px(x + 1, y + 1, (90, 140, 70, 255))
            c.line(23, 16, 26, 19, (235, 235, 240, 255)); c.px(26, 20, (120, 160, 120, 255))
            c.px(pts[0][0], pts[0][1], (90, 140, 70, 255)); c.px(pts[-1][0], pts[-1][1], (90, 140, 70, 255))
        elif iid == 'drenir_bow':
            for (x, y) in ((17, 7), (20, 10), (17, 25), (20, 22), (22, 15)):
                c.px(x, y, (90, 170, 60, 255)); c.px(x + 1, y - 1, (140, 210, 90, 255))
            c.px(13, 4, (200, 60, 50, 255)); c.px(13, 28, (200, 60, 50, 255))
        else:
            c.px(pts[0][0], pts[0][1], (240, 230, 210, 255)); c.px(pts[-1][0], pts[-1][1], (240, 230, 210, 255))
    elif iid == 'great_maul':
        c.thick(6, 28, 19, 13, w[2], 3)
        c.poly([(13, 6), (24, 4), (27, 13), (17, 16)], dk[2]); c.line(24, 4, 27, 13, dk[4]); c.line(13, 6, 24, 4, dk[3])
    elif iid == 'heavy_crossbow':
        c.thick(16, 4, 16, 29, w[2], 4)
        for k in range(-12, 13):
            c.px(16 + k, 9 + int(abs(k) * 0.4), dk[3]); c.px(16 + k, 10 + int(abs(k) * 0.4), dk[1])
        c.hline(4, 28, 12, (235, 235, 225, 255))
        c.rect(13, 22, 19, 25, (80, 80, 86, 255)); c.blob(16, 28, 2.5, 1.5, dk)
    elif iid == 'eye_of_kazalfell':
        steel = ramp(hx('#85878b'), 5, 0.38)
        brass = ramp(hx('#c39048'), 5, 0.36)
        stock = ramp(hx('#764237'), 5, 0.33)
        c.thick(7, 23, 28, 7, steel[0], 4)
        c.thick(8, 22, 28, 7, steel[2], 2)
        c.line(9, 20, 27, 7, steel[4])
        c.thick(28, 5, 29, 8, steel[1], 2)
        c.px(29, 6, steel[4])
        c.poly([(2, 23), (11, 17), (15, 20), (7, 27), (4, 29), (2, 27)], stock[2])
        c.line(3, 24, 10, 19, stock[4]); c.line(3, 27, 6, 27, stock[0])
        c.ellipse(13, 21, 2.5, 1.5, brass[0]); c.px(13, 21, stock[2])
        c.line(20, 12, 22, 14, brass[2]); c.line(24, 9, 26, 11, brass[3])
        c.line(16, 16, 16, 12, brass[2])
        c.poly([(12, 11), (16, 8), (20, 10), (16, 13)], brass[1]); c.line(12, 10, 16, 8, brass[4]); c.px(16, 10, hx('#afdbcf'))
    elif iid in ('arquebus', 'pistol'):
        if iid == 'arquebus':
            c.thick(3, 22, 29, 9, dk[2], 2); c.line(3, 21, 29, 8, dk[4])
            c.poly([(2, 22), (10, 18), (12, 23), (4, 27)], w[2]); c.poly([(4, 27), (12, 23), (11, 25)], w[1])
            c.px(14, 18, gold); c.px(15, 19, gold)
        else:
            c.thick(10, 13, 26, 10, dk[2], 3); c.line(10, 12, 26, 9, dk[4])
            c.poly([(9, 13), (14, 14), (12, 25), (6, 24)], w[2]); c.blob(9, 25, 2.5, 2, w)
            c.px(15, 15, gold); c.px(16, 16, gold)
    else:
        return False
    return True


def make(item):
    iid, t = item['id'], item['type']
    name = item['name'].lower()
    rng = R('it' + iid)
    c = Canvas(32, 32)
    col = None
    # ---------------------------------------------------------- bronie / pancerze
    if t == 'weapon':
        cls = (item.get('weapon') or {}).get('cls', 'sword')
        if iid in ('throwing_knives',):
            cls = 'dagger'
        if not special_weapon(c, iid):
            diag_weapon(c, cls, metal_of(iid), iid)
    elif t == 'shield':
        colr = {'wooden_shield': (130, 90, 50, 255), 'iron_shield': (150, 154, 162, 255), 'red_steel_shield': (180, 70, 50, 255), 'sun_shield': (230, 190, 80, 255),
                'buckler': (160, 164, 172, 255), 'pavise': (120, 40, 36, 255), 'horn_shield': (196, 178, 140, 255)}.get(iid, (140, 110, 70, 255))
        if iid == 'lanar_aegis':   # błękitny kamień, pierścień glifów, kryształ w środku
            c.blob(16, 16, 11, 12, ramp((80, 130, 170, 255), 5, 0.4))
            for a in range(32):
                ang = a / 32 * math.tau
                c.px(16 + math.cos(ang) * 11, 16 + math.sin(ang) * 12, (200, 230, 245, 255))
            for a in range(0, 24, 2):
                ang = a / 24 * math.tau
                c.px(16 + math.cos(ang) * 8, 16 + math.sin(ang) * 8.5, (150, 230, 255, 255))
            c.blob(16, 16, 3.5, 3.5, ramp((140, 225, 255, 255), 4, 0.3)); c.px(15, 15, (240, 252, 255, 255))
            c.outline(k=0.3)
            return c
        if iid == 'pavise':   # wysoka prostokątna tarcza piechoty
            m = c.mask_poly([(7, 3), (25, 3), (26, 22), (16, 30), (6, 22)])
            c.shaded(m, ramp(colr, 5, 0.38))
            c.line(7, 3, 25, 3, (200, 190, 150, 255)); c.vline(16, 5, 27, (220, 200, 120, 255)); c.hline(9, 23, 12, (220, 200, 120, 255))
            c.outline(k=0.3)
            return c
        r = 7 if iid == 'buckler' else 11
        c.blob(16, 16, r, r + (0 if iid == 'buckler' else 1), ramp(colr, 5, 0.38))
        for a in range(32):
            ang = a / 32 * math.tau
            c.px(16 + math.cos(ang) * r, 16 + math.sin(ang) * (r + (0 if iid == 'buckler' else 1)), (90, 90, 96, 255))
        c.blob(16, 16, 3, 3, ramp((200, 200, 210, 255), 4, 0.3))
        if iid == 'sun_shield':
            for a in range(8):
                ang = a / 8 * math.tau
                c.line(16 + math.cos(ang) * 4, 16 + math.sin(ang) * 4, 16 + math.cos(ang) * 8, 16 + math.sin(ang) * 8, (255, 230, 120, 255))
        if iid == 'wooden_shield':
            for x in range(8, 25, 4):
                c.vline(x, 6, 26, (100, 70, 40, 255))
    elif t == 'armor':
        slot = item.get('slot', 'body')
        cmap = {'linen': '#d8d0b8', 'gambeson': '#c0b090', 'leather': '#8a5a34', 'troll_hide': '#69734e', 'studded': '#7a5030', 'zmijorosl': '#5a7a3a', 'chain': '#a0a4ac',
                'scale': '#9a9890', 'steel': '#c8ccd4', 'red_steel': '#c0503a', 'sun': '#e0b84a', 'priest': '#ece6d4', 'hooded': '#5a4a6a', 'lanar': '#5a8ab0',
                'drimhar': '#8a6a48', 'giant': '#9a9ca4', 'iron': '#a0a4ac', 'stone': '#9a9a90', 'travel': '#6a5a40', 'fur': '#8a6a48', 'dark': '#2e2a2a',
                'elven': '#4a7a4a', 'desert': '#d0b080', 'amber': '#e09030', 'symbol_vinri': ELEM['water'], 'symbol_tigarus': ELEM['fire'], 'symbol_pansus': ELEM['earth'],
                'symbol_buaan': ELEM['air'], 'symbol_orillan': ELEM['ice'], 'lanar_eye': '#80d8ff', 'ancestor': '#8a8478', 'silver': '#d0d4dc', 'vigor': '#c04030',
                'focus': '#4060c0', 'shadow': '#3a3040', 'golden': '#e0b84a', 'plate': '#c0c4cc', 'smith_apron': '#6a4a30', 'wraith': '#7c8494', 'thief': '#9a6ad8',
                'adept': '#34407a', 'lanar_priest': '#5a8ab0', 'pilgrim': '#7a766c', 'wyvern': '#5a8a6a', 'rogodziob': '#5a524a', 'red_dragon': '#b03a2a',
                'green_dragon': '#4a8a3a', 'blue_dragon': '#3a6ac0', 'white_dragon': '#dfe8ee', 'sea_dragon': '#2a9aa0', 'colossus': '#c9b27e',
                'bone_armor': '#e0d6bc', 'horned': '#8a5a34'}
        col = None
        for k, v in sorted(cmap.items(), key=lambda kv: -len(kv[0])):   # najdłuższe dopasowanie (red_steel przed steel)
            if k in iid:
                col = hx(v)
                break
        armor_icon(c, slot, col or hx('#8a7a60'), iid)
    # ---------------------------------------------------------- mikstury i preparaty
    elif t == 'consumable':
        pcol = '#c04040'
        shape = 'round'
        for kw, cc in (('heal', '#d03a3a'), ('regen', '#e05a8a'), ('antidote', '#60c060'), ('antitoxin', '#70d070'), ('sleep', '#7a7ad0'), ('calm', '#80b0d0'),
                       ('dream', '#9a7ad8'), ('echo', '#b0a0d0'), ('prophetic', '#c0b0f0'), ('awareness', '#e0d070'), ('night', '#3a3a6a'), ('vigilance', '#d0c060'),
                       ('tracker', '#b08040'), ('glow', '#b0ff90'), ('szelma', '#2a2a2a'), ('illusion', '#c080e0'), ('masking', '#404050'), ('false', '#a090c0'),
                       ('paraly', '#a0d0a0'), ('venom', '#80c030'), ('poison', '#80b030'), ('breath', '#506050'), ('blood', '#901a1a'), ('mycelium', '#c0b090'),
                       ('second_life', '#f0e090'), ('acid', '#a0e040'), ('rust', '#b06030'), ('corroding', '#90a040'), ('rock_eater', '#9a8a70'), ('fire', '#ff7a2a'),
                       ('flash', '#fff0a0'), ('foam', '#e0e0d0'), ('oil', '#d0a040'), ('glue', '#c0b080'), ('viper', '#60a050'), ('wax', '#e0d0a0'), ('sun', '#ffd060'),
                       ('mirror', '#d0e0f0'), ('fireproof', '#e08040'), ('acidproof', '#a0c060'), ('insulating', '#a0a0b0'), ('frost', '#a0e0ff'), ('hibernation', '#80a0c0'),
                       ('depth', '#2060a0'), ('ice_seal', '#c0f0ff'), ('thunder', '#e0e080'), ('storm', '#8080e0'), ('blessed', '#fff0c0'), ('incense', '#a08060'),
                       ('desert', '#e0c080'), ('earth_weight', '#8a6a40'), ('stoneskin', '#9a9a90'), ('luck', '#60d080'), ('essence_fire', ELEM['fire']),
                       ('essence_earth', ELEM['earth']), ('essence_storm', ELEM['air']), ('essence_frost', ELEM['ice']), ('essence_water', ELEM['water']), ('holy', '#e0f0ff'),
                       ('innkeeper', '#d0a060'), ('last_chance', '#ff4040'), ('tea', '#a08040'), ('balm', '#c0d080'), ('miners', '#7a6a8a'), ('hydration', '#80c0e0')):
            if kw in iid:
                pcol = cc
                break
        if 'ointment' in iid or 'salve' in iid or 'balm' in iid or 'paste' in iid or 'wax' in iid or 'glue' in iid:
            shape = 'jar'
        elif 'tea' in iid or 'draught' in iid:
            shape = 'flat'
        elif 'venom' in iid or 'poison' in iid or 'essence' in iid or 'ink' in iid or 'paint' in iid or 'tears' in iid:
            shape = 'vial'
        elif 'elixir' in iid or 'blood' in iid or 'oil' in iid:
            shape = 'tall'
        if iid == 'bandage':
            c.shaded(c.ellipse_mask(16, 17, 9, 9), ramp((236, 230, 216, 255), 4, 0.25))
            c.ellipse(16, 17, 3, 3, (200, 190, 170, 255)); c.line(16, 26, 25, 28, (236, 230, 216, 255))
        elif iid == 'greater_healing_potion':
            potion(c, hx('#ae253f'), 'flat')
            c.hline(10, 22, 21, hx('#dbac64'))
        elif iid == 'incense' or iid == 'magic_incense':
            c.rect(14, 8, 17, 27, (140, 100, 70, 255)); c.vline(14, 8, 27, (170, 130, 90, 255))
            for k in range(5):
                c.px(15 + int(math.sin(k) * 2), 6 - k, (220, 220, 230, 150))
            if 'magic' in iid:
                c.px(15, 8, (180, 120, 255, 255))
        elif iid == 'throwing_knives':
            for k in range(3):
                c.line(8 + k * 4, 26, 18 + k * 4, 6, (200, 205, 215, 255)); c.line(9 + k * 4, 26, 19 + k * 4, 6, (150, 155, 165, 255))
                c.line(8 + k * 4, 26, 10 + k * 4, 22, (90, 60, 40, 255))
        elif 'capsule' in iid or 'bomb' in iid or 'powder' in iid or 'smoke' in iid or 'gas' in iid or iid in ('alchemical_fire', 'dragon_fire', 'wrzatnik_foam'):
            c.blob(16, 18, 8, 8, ramp(hx(pcol), 5, 0.38))
            c.rect(15, 7, 17, 10, (120, 90, 60, 255)); c.line(17, 7, 21, 3, (200, 180, 140, 255))
            if 'fire' in iid or 'bomb' in iid:
                c.px(21, 2, (255, 200, 60, 255)); c.px(22, 2, (255, 240, 160, 255))
        else:
            potion(c, hx(pcol), shape)
    elif t == 'food':
        f = {
            'ration': lambda: [c.rect(7, 12, 24, 25, (160, 120, 70, 255)), c.hline(7, 24, 12, (190, 150, 90, 255)), c.vline(16, 12, 25, (110, 80, 50, 255)), c.hline(7, 24, 18, (110, 80, 50, 255))],
            'bread': lambda: [c.blob(16, 18, 11, 7, ramp((200, 140, 70, 255), 5, 0.38)), [c.line(10 + k * 4, 15, 12 + k * 4, 19, (240, 200, 140, 255)) for k in range(3)]],
            'cheese': lambda: [c.shaded(c.mask_poly([(5, 22), (26, 12), (27, 22), (6, 27)]), ramp((240, 200, 80, 255), 5, 0.3)), c.ellipse(15, 22, 1.5, 1.5, (200, 150, 50, 255)), c.ellipse(21, 19, 1.2, 1.2, (200, 150, 50, 255))],
            'apple': lambda: [c.blob(16, 18, 8, 8, ramp((200, 40, 40, 255), 5, 0.38)), c.line(16, 10, 17, 6, (90, 60, 30, 255)), c.blob(19, 7, 2.5, 1.5, ramp((80, 150, 50, 255), 3, 0.3))],
            'dried_meat': lambda: dried_meat_icon(c),
            'smoked_fish': lambda: fish(c, (170, 120, 60, 255)),
            'date_sweets': lambda: date_sweets_icon(c),
            'apple_compote': lambda: compote_icon(c),
            'lard_toast': lambda: toast_icon(c),
            'broth': lambda: soup_icon(c, iid),
            'morgras_soup': lambda: soup_icon(c, iid),
            'fish_soup': lambda: soup_icon(c, iid),
            'smoked_szronica': lambda: smoked_szronica_icon(c),
            'raw_meat': lambda: [c.blob(16, 18, 10, 7, ramp((200, 70, 70, 255), 5, 0.35)), c.ellipse(19, 17, 2.5, 2, (240, 220, 210, 255))],
            'cooked_meat': lambda: [c.blob(14, 18, 9, 7, ramp((150, 80, 40, 255), 5, 0.38)), c.thick(20, 14, 27, 7, (230, 220, 200, 255), 2)],
            'szronica_fin': lambda: [c.shaded(c.mask_poly([(5, 25), (16, 6), (27, 25)]), ramp((150, 190, 210, 255), 5, 0.3))],
            'blekitnik': lambda: potion(c, (70, 110, 220, 255), 'tall'),
            'ale': lambda: [c.rect(9, 10, 22, 27, (150, 110, 60, 255)), c.rect(10, 12, 21, 26, (210, 160, 60, 255)), c.rect(9, 7, 22, 11, (250, 245, 230, 255)), c.rect(22, 13, 25, 22, (150, 110, 60, 255))],
            'wine': lambda: potion(c, (120, 30, 60, 255), 'tall'),
            'dried_czerwiec': lambda: dried_czerwiec_icon(c),
            'dates': lambda: [c.blob(10 + k * 4, 16 + (k % 2) * 4, 3, 4, ramp((150, 80, 40, 255), 4, 0.35)) for k in range(4)],
            'horse_feed': lambda: [c.shaded(c.mask_poly([(8, 10), (24, 10), (26, 27), (6, 27)]), ramp((170, 140, 90, 255), 4, 0.3)), [c.px(rng.randint(10, 22), rng.randint(6, 10), (220, 200, 100, 255)) for _ in range(10)]],
        }
        f.get(iid, lambda: c.blob(16, 18, 8, 8, ramp((180, 120, 60, 255), 5, 0.35)))()
    elif t == 'book':
        cols = {'tome_': None}
        if iid.startswith('tome_'):
            el = 'fire' if any(k in iid for k in ('fire', 'searing', 'conflag', 'sun')) else 'ice' if any(k in iid for k in ('ice', 'frost', 'blizzard', 'orillan')) else \
                'water' if any(k in iid for k in ('water', 'healing_stream', 'drown', 'mist', 'tidal')) else 'earth' if any(k in iid for k in ('earth', 'stone', 'entangle', 'boulder', 'quake')) else 'air'
            book_icon(c, iid, hx(ELEM[el]))
        elif iid.startswith('book_'):
            book_icon(c, iid, (90, 70, 50, 255))
        elif iid == 'spellbook_random':
            book_icon(c, iid, (80, 50, 110, 255))
        elif iid == 'vulture_note':
            goblin_note(c)
        else:
            book_icon(c, iid, (140, 60, 40, 255))
    elif t == 'tool':
        T = {
            'torch': lambda: [c.thick(10, 28, 20, 10, (120, 84, 50, 255), 3), c.blob(21, 8, 4, 5, ramp((255, 160, 40, 255), 4, 0.4)), c.blob(21, 7, 2, 3, ramp((255, 240, 160, 255), 3, 0.2))],
            'lantern': lambda: [c.rect(10, 10, 22, 26, (70, 70, 74, 255)), c.rect(12, 12, 20, 24, (255, 220, 120, 255)), c.ellipse(16, 18, 2, 3, (255, 250, 220, 255)), c.rect(13, 5, 19, 9, (70, 70, 74, 255)), c.hline(9, 23, 26, (50, 50, 54, 255))],
            'candle': lambda: [c.rect(13, 12, 19, 27, (235, 225, 195, 255)), c.vline(13, 12, 27, (250, 245, 225, 255)), c.px(16, 10, (255, 200, 60, 255)), c.px(16, 9, (255, 250, 200, 255)), c.px(16, 11, (50, 40, 30, 255))],
            'alchemy_kit': lambda: [c.rect(5, 14, 27, 27, (120, 80, 50, 255)), c.hline(5, 27, 14, (160, 110, 70, 255)), potion_small(c, 9, 13, (200, 60, 60, 255)), potion_small(c, 15, 12, (70, 120, 220, 255)), potion_small(c, 21, 13, (100, 190, 90, 255))],
            'cooking_pot': lambda: [c.blob(16, 19, 11, 8, ramp((70, 70, 74, 255), 5, 0.38)), c.ellipse(16, 13, 10, 3, (40, 40, 44, 255)), c.ellipse(16, 13, 8, 2, (160, 110, 60, 255)), c.hline(4, 6, 15, (70, 70, 74, 255)), c.hline(26, 28, 15, (70, 70, 74, 255))],
            'lockpick': lambda: [c.line(6, 26, 22, 10, (190, 195, 205, 255)), c.line(22, 10, 25, 11, (190, 195, 205, 255)), c.line(9, 27, 25, 15, (150, 155, 165, 255)), c.rect(4, 25, 8, 29, (120, 84, 50, 255))],
            'pickaxe': lambda: [c.thick(8, 28, 20, 10, (120, 84, 50, 255), 2), c.thick(9, 8, 27, 14, (150, 155, 165, 255), 2), c.line(9, 7, 27, 13, (200, 205, 215, 255))],
            'empty_flask': lambda: potion(c, (200, 225, 240, 120), 'round'),
            'repair_kit': lambda: repair_kit_icon(c),
            'saddlebags': lambda: saddlebags_icon(c),
            'lamp_oil': lambda: [potion(c, (230, 190, 60, 255), 'round'), c.rect(13, 4, 19, 7, (110, 80, 50, 255))],
        }
        T.get(iid, lambda: c.blob(16, 16, 8, 8, ramp((150, 150, 150, 255), 4, 0.3)))()
    elif t == 'ammo' and iid == 'powder_shot':   # sakiewka prochu i ołowiane kule
        c.blob(12, 18, 7, 8, ramp((110, 80, 50, 255), 5, 0.38)); c.line(8, 11, 16, 11, (70, 50, 30, 255)); c.line(12, 10, 12, 7, (70, 50, 30, 255))
        for (x, y) in ((21, 22), (25, 20), (24, 25)):
            c.blob(x, y, 2.4, 2.4, ramp((120, 124, 132, 255), 4, 0.35))
        c.px(12, 20, (40, 36, 34, 255)); c.px(11, 21, (40, 36, 34, 255))
    elif t == 'ammo':
        head = (40, 34, 44, 255) if 'obsidian' in iid else (225, 230, 240, 255) if ('steel' in iid or 'bodkin' in iid) else (190, 195, 205, 255)
        arrow = iid.startswith('arrows')
        for k in range(3):
            c.line(6 + k * 4, 27, 20 + k * 4, 6, (140, 100, 60, 255))
            c.poly([(20 + k * 4, 6), (23 + k * 4, 3), (21 + k * 4, 8)], head)
            if 'obsidian' in iid: c.px(22 + k * 4, 5, (150, 140, 170, 255))
            if 'kurhaniec' in iid:   # czerwono-szare lotki z kurhańca
                c.line(6 + k * 4, 27, 3 + k * 4, 23, (190, 60, 50, 255)); c.line(7 + k * 4, 27, 6 + k * 4, 23, (200, 196, 186, 255))
            elif arrow:
                c.line(6 + k * 4, 27, 4 + k * 4, 24, (230, 230, 220, 255))
            else:
                c.px(6 + k * 4, 27, (90, 90, 90, 255))
    elif t == 'mount':
        return horse_icon('bay')
    elif t == 'misc':
        if iid == 'ship_pass':
            c.shaded(c.mask_poly([(5, 10), (27, 8), (28, 22), (6, 24)]), ramp((226, 214, 180, 255), 4, 0.3))
            for x in (11, 21): c.vline(x, 10, 22, (170, 150, 110, 255))
            c.thick(13, 15, 19, 15, (60, 90, 150, 255), 1); c.poly([(13, 17), (19, 17), (17, 20), (14, 20)], (90, 70, 50, 255))
            c.blob(24, 18, 2.5, 2.5, ramp((180, 40, 40, 255), 3, 0.3))
        elif iid == 'gold':
            for k in range(5):
                c.blob(11 + k * 2.5, 22 - (k % 2) * 4, 4, 3, ramp((230, 190, 70, 255), 4, 0.35))
        else:
            c.blob(16, 16, 8, 8, ramp((160, 150, 140, 255), 4, 0.3)); c.ellipse(16, 16, 3, 3, (120, 200, 255, 255))
    elif t == 'quest':
        Q = {'parcel': lambda: [c.shaded(c.mask_poly([(6, 10), (26, 10), (26, 26), (6, 26)]), ramp((170, 130, 80, 255), 4, 0.3)), c.vline(16, 10, 26, (100, 70, 40, 255)), c.hline(6, 26, 18, (100, 70, 40, 255))],
             'courier_letter': lambda: letter(c, (170, 40, 40, 255)), 'kaldorn_seal': lambda: letter(c, (210, 170, 60, 255)),
             'lich_orders': lambda: quest_document(c, rolled=True), 'smuggler_note': lambda: quest_document(c),
             'wrota_seal': lambda: [c.blob(16, 16, 9, 9, ramp((90, 140, 190, 255), 5, 0.38)), c.ellipse(16, 16, 3, 3, (200, 240, 255, 255))],
             'lanar_star_map': lambda: [c.rect(5, 7, 26, 25, (40, 50, 90, 255)), [c.px(rng.randint(7, 24), rng.randint(9, 23), (240, 240, 200, 255)) for _ in range(14)], c.line(8, 20, 23, 10, (120, 220, 255, 255))],
             'tigarus_key_shard': lambda: part_icon(c, 'crystal', (255, 120, 40, 255), rng),
             'tigarus_key': lambda: [c.thick(8, 24, 20, 12, (230, 180, 60, 255), 2), c.blob(22, 10, 5, 5, ramp((255, 120, 40, 255), 4, 0.4)), c.rect(8, 22, 10, 27, (230, 180, 60, 255))],
             'born_stone': lambda: [c.blob(16, 17, 9, 8, ramp((130, 120, 110, 255), 5, 0.38)), c.line(12, 14, 20, 20, (220, 180, 80, 255))],
             'bormfar_journal': lambda: book_icon(c, 'b', (90, 60, 40, 255)), 'vexra_sample': lambda: potion(c, (160, 220, 120, 255), 'vial'),
             'blekitnik_cask': lambda: [c.blob(16, 17, 9, 10, ramp((120, 84, 50, 255), 5, 0.35)), c.hline(7, 25, 12, (70, 70, 74, 255)), c.hline(7, 25, 22, (70, 70, 74, 255)), c.ellipse(16, 17, 2, 2, (70, 110, 220, 255))],
             'arenda_seal_stones': lambda: seal_stones(c),
             'refugee_amulet': lambda: armor_icon(c, 'amulet', (200, 160, 80, 255), 'x'), 'menhir_shard': lambda: menhir_shard(c),
             'grassdren_wedge': lambda: [c.shaded(c.mask_poly([(7, 24), (20, 8), (26, 13), (12, 27)]), ramp(hx('#8e5532'), 5, 0.42)),
                                         c.line(20, 8, 26, 13, hx('#c58a5a')), c.ellipse(21, 13, 2.5, 2.5, hx('#5a321e')),
                                         c.px(21, 13, hx('#d9a46e')), c.px(10, 23, hx('#5f8a46')), c.px(11, 24, hx('#5f8a46'))],
             'white_lady_silk': lambda: white_silk(c), 'valoran_skulls': lambda: bundled_skulls(c),
             'ancient_tusk': lambda: [c.thick(5 + k, 26 - k + (k * k) // 18, 6 + k, 26 - k + (k * k) // 18, ramp((215, 180, 100, 255), 5, 0.35)[2 + (k % 2)], 3) for k in range(22)],
             'drakdorn_tablets': lambda: [[c.rect(5 + i * 8, 8 + i, 11 + i * 8, 27 + i, (92, 134, 168, 255)), c.vline(5 + i * 8, 8 + i, 27 + i, (140, 180, 210, 255)),
                                           c.ellipse(8 + i * 8, 13 + i, 1.5, 1.5, (230, 90, 80, 255) if i == 1 else (150, 225, 255, 255)),
                                           [c.hline(6 + i * 8, 10 + i * 8, y + i, (150, 225, 255, 255)) for y in (18, 21, 24)]] for i in range(3)]}
        Q.update({
            'rolan_head': lambda: [c.shaded(c.mask_poly([(6, 20), (10, 10), (19, 9), (24, 13), (27, 25), (21, 28), (9, 27)]), ramp(hx('#aeaca1'), 5, 0.35)),
                                    c.poly([(12, 15), (14, 8), (20, 7), (23, 10), (21, 16), (17, 18)], hx('#b48b74')),
                                    c.poly([(13, 12), (13, 8), (17, 6), (21, 7), (23, 10), (18, 10)], hx('#473338')),
                                    c.line(7, 21, 19, 25, hx('#8b5450')), c.line(10, 20, 22, 24, hx('#dad1bf'))],
            'venn_order': lambda: letter(c, hx('#456d78')),
            'red_vein_ore': lambda: red_vein_ore(c, rng),
            'ancient_troll_beard': lambda: troll_beard(c),
            'flour_sack': lambda: [c.shaded(c.mask_poly([(8, 9), (24, 9), (27, 27), (5, 27)]), ramp((222, 212, 190, 255), 4, 0.3)),
                                   c.hline(9, 23, 9, (150, 120, 80, 255)), c.thick(13, 7, 19, 7, (150, 120, 80, 255), 1),
                                   c.blob(16, 19, 3, 3, ramp((180, 60, 50, 255), 3, 0.3))],
            'mardan_tag': lambda: [c.shaded(c.mask_poly([(7, 9), (25, 9), (25, 22), (16, 27), (7, 22)]), ramp((176, 120, 60, 255), 5, 0.36)),
                                   [c.hline(10, 22, y, (110, 72, 36, 255)) for y in (13, 16, 19)], c.px(16, 23, (230, 200, 120, 255))],
            'elven_ribbon': lambda: [c.thick(6, 10, 26, 14, (70, 150, 80, 255), 3), c.thick(18, 13, 12, 27, (60, 130, 70, 255), 3),
                                     c.thick(14, 12, 22, 26, (80, 165, 90, 255), 3), [c.px(9 + k * 4, 11 + k, (220, 225, 235, 255)) for k in range(4)],
                                     c.px(25, 13, (40, 30, 26, 255)), c.px(26, 14, (40, 30, 26, 255))],
            'pilot_whistle': lambda: [c.thick(8, 21, 22, 13, (232, 224, 200, 255), 3), c.thick(8, 22, 21, 15, (190, 180, 160, 255), 1),
                                      c.ellipse(23, 12, 2.6, 2.6, (210, 200, 176, 255)), c.px(15, 17, (60, 50, 40, 255)),
                                      c.line(23, 10, 27, 5, (120, 80, 50, 255)), c.line(27, 5, 29, 8, (120, 80, 50, 255))],
        })
        Q.get(iid, lambda: letter(c, (150, 60, 40, 255)))()
    elif t == 'rune':
        rune_icon(c, iid)
    elif iid == 'timber':
        for k, (x0, y0) in enumerate(((6, 21), (9, 15), (12, 9))):
            p = ramp((140, 98, 58, 255), 5, 0.35)
            c.thick(x0, y0, x0 + 14, y0 - 6, p[2], 4); c.line(x0, y0 - 2, x0 + 14, y0 - 8, p[4])
            c.ellipse(x0 + 15, y0 - 6, 2.4, 2.4, (200, 160, 100, 255)); c.px(x0 + 15, y0 - 6, (150, 110, 60, 255))
    elif iid == 'cloth':
        p = ramp((210, 200, 170, 255), 5, 0.3)
        c.shaded(c.mask_poly([(5, 12), (24, 9), (27, 20), (8, 24)]), p)
        for k in range(3):
            c.line(6, 15 + k * 3, 25, 12 + k * 3, p[1])
        c.ellipse(26, 15, 2.5, 5, p[3])
    elif iid == 'rune_stone':
        c.blob(16, 17, 10, 9, ramp((120, 122, 130, 255), 5, 0.4))
        c.line(9, 12, 15, 17, (110, 200, 255, 255)); c.line(15, 17, 13, 23, (110, 200, 255, 255)); c.line(15, 17, 22, 15, (160, 230, 255, 255))
    elif t in ('ingredient', 'material'):
        ing_icon(c, iid, name, rng)
    c.outline(k=0.3)
    return c


def potion_small(c, x, y, col):
    c.rect(x - 1, y - 6, x + 1, y, col); c.px(x, y - 7, (200, 200, 210, 255)); c.px(x - 1, y - 5, mix(col, (255, 255, 255, 255), 0.5))


def letter(c, seal):
    c.rect(5, 9, 26, 24, (236, 228, 205, 255)); c.line(5, 9, 16, 17, (190, 180, 160, 255)); c.line(26, 9, 16, 17, (190, 180, 160, 255))
    c.blob(16, 17, 3, 3, ramp(seal, 4, 0.35))


def goblin_note(c):
    """Pognieciona, brudna kartka goblina: węglem rysunek ptaka z rogiem i karby."""
    paper = ramp(hx('#a89a78'), 5, 0.4)
    c.poly([(5, 9), (14, 6), (26, 8), (27, 17), (25, 26), (13, 27), (6, 25), (7, 17)], paper[2])
    c.poly([(14, 6), (26, 8), (24, 13), (15, 11)], paper[3])
    c.poly([(6, 25), (13, 27), (12, 21), (7, 20)], paper[1])
    c.line(15, 11, 12, 21, paper[1]); c.line(24, 13, 27, 17, paper[4])
    c.blob(21, 22, 3, 2, ramp(hx('#6e5a44'), 3, 0.3))
    ink = hx('#2a2220')
    c.line(9, 14, 13, 12, ink); c.line(13, 12, 15, 14, ink); c.line(15, 14, 19, 12, ink)
    c.line(19, 12, 23, 14, ink); c.line(19, 12, 20, 9, ink); c.px(21, 10, ink)
    for x in (10, 12, 14, 16):
        c.line(x, 19, x, 22, ink)
    c.line(9, 22, 17, 19, ink)


def quest_document(c, rolled=False):
    paper = ramp(hx('#b6a784' if rolled else '#d3c098'), 5, 0.38)
    if rolled:
        c.poly([(9, 6), (27, 5), (24, 25), (6, 27)], paper[2])
        c.thick(9, 6, 27, 5, paper[4], 3)
        c.thick(6, 26, 24, 24, paper[1], 4)
        c.px(7, 25, paper[0]); c.px(26, 6, paper[1])
        ink = hx('#653d65')
        for x, y in ((13, 10), (11, 14), (11, 18), (9, 22)):
            c.line(x, y, x + 3, y - 1, ink)
            c.line(x + 5, y - 1, x + 7, y, ink)
            c.px(x + 9, y - 1, ink)
    else:
        c.poly([(6, 7), (19, 5), (25, 11), (26, 25), (8, 27)], paper[3])
        c.poly([(19, 5), (19, 12), (25, 11)], paper[1])
        c.line(7, 8, 9, 26, paper[4])
        ink = hx('#55575b')
        for x, y in ((10, 10), (10, 14), (11, 17), (11, 20)):
            c.px(x, y, ink)
            c.line(x + 3, y, x + 8, y - 1, ink)
        c.line(19, 20, 19, 23, hx('#463e5d')); c.px(20, 23, hx('#463e5d'))


def seal_stones(c):
    stone = ramp(hx('#86837c'), 5, 0.42)
    for x, y in ((12, 8), (21, 8), (8, 16), (16, 16), (24, 16), (12, 24), (21, 24)):
        c.ellipse(x, y, 3.6, 2.8, stone[1])
        c.ellipse(x, y - 1, 3, 2.1, stone[3])
        c.line(x - 2, y - 1, x + 1, y + 1, hx('#b7a06d'))
        c.px(x + 1, y - 1, hx('#7da185'))


def menhir_shard(c):
    stone = ramp(hx('#788577'), 5, 0.44)
    c.poly([(5, 24), (11, 9), (17, 4), (25, 8), (27, 17), (22, 26), (13, 29)], stone[1])
    c.poly([(7, 23), (17, 5), (24, 9), (21, 20), (13, 27)], stone[3])
    c.line(17, 6, 12, 12, stone[4]); c.line(23, 10, 19, 22, stone[0])
    c.line(14, 13, 17, 16, hx('#94c18b')); c.line(17, 16, 13, 21, hx('#c2d6a1'))
    c.px(16, 16, hx('#deedbf'))


def white_silk(c):
    silk = ramp(hx('#d1dade'), 5, 0.39)
    c.ellipse(15, 16, 9, 8, silk[1]); c.ellipse(15, 15, 8, 7, silk[3]); c.ellipse(15, 15, 4, 4, silk[0])
    c.line(9, 12, 16, 8, silk[4]); c.line(8, 17, 17, 22, silk[2]); c.line(11, 20, 20, 20, silk[4])
    for x, y, xx, yy in ((20, 20, 24, 24), (24, 24, 27, 22), (27, 22, 29, 25)):
        c.line(x, y, xx, yy, silk[4])


def bundled_skulls(c):
    bone = ramp(hx('#ded4bc'), 4, 0.32)
    leather = hx('#77523e')
    c.ellipse(16, 16, 11, 12, leather)
    for x, y in ((12, 7), (20, 7), (8, 15), (16, 15), (24, 15), (12, 23), (20, 23)):
        c.blob(x, y, 3.3, 3, bone)
        c.px(x - 1, y, hx('#281e1a')); c.px(x + 1, y, hx('#281e1a'))
        c.hline(x - 1, x + 1, y + 2, bone[1])
    c.line(10, 27, 22, 27, hx('#aa7a55'))
    c.line(24, 24, 28, 20, hx('#be3228')); c.px(29, 19, hx('#442c2b'))


def date_sweets_icon(c):
    plate = ramp(hx('#8b6e54'), 5, 0.34)
    dates = ramp(hx('#a9502f'), 5, 0.5)
    c.blob(16, 21, 12, 7, plate)
    c.ellipse(16, 20, 10, 5, plate[1])
    for x, y in ((11, 14), (21, 15), (15, 22), (23, 22)):
        c.blob(x, y, 4.4, 4.3, dates)
        c.line(x - 2, y - 2, x, y - 3, hx('#f2ac56'))
        c.px(x + 1, y + 1, hx('#753521'))
    for x, y in ((8, 20), (18, 16), (20, 25), (25, 19)):
        c.px(x, y, hx('#e2a35b'))


def compote_icon(c):
    glass = ramp(hx('#97b5b0'), 5, 0.36)
    juice = ramp(hx('#b35637'), 5, 0.49)
    jar = [(10, 7), (21, 7), (21, 11), (24, 15), (24, 25), (21, 28),
           (10, 28), (7, 25), (7, 15), (10, 11)]
    c.shaded(c.mask_poly(jar), glass)
    c.poly([(9, 15), (12, 13), (19, 13), (22, 15), (22, 24), (20, 26),
            (11, 26), (9, 24)], juice[2])
    c.ellipse(15.5, 15, 6.5, 2, juice[4])
    for x, y in ((13, 18), (18, 21), (14, 24)):
        c.poly([(x - 2, y), (x + 1, y - 2), (x + 2, y), (x, y + 1)], hx('#f0b666'))
        c.line(x - 2, y, x, y + 1, hx('#8e3931'))
    c.line(9, 16, 9, 23, glass[4])
    c.line(22, 16, 22, 24, glass[3])
    c.shaded(c.mask_poly([(9, 9), (10, 5), (21, 5), (22, 9)]), ramp(hx('#b48b57'), 5, 0.37))
    c.hline(9, 22, 9, hx('#66482d'))


def toast_icon(c):
    crust = ramp(hx('#ab612b'), 5, 0.42)
    crumb = ramp(hx('#e6b974'), 5, 0.34)
    c.shaded(c.mask_poly([(4, 15), (10, 10), (16, 11), (22, 19), (22, 23),
                          (12, 28), (8, 26), (4, 19)]), crust)
    c.poly([(6, 16), (11, 12), (15, 13), (20, 20), (12, 25), (9, 24)], crumb[2])
    c.shaded(c.mask_poly([(13, 10), (19, 6), (25, 7), (28, 11), (28, 22),
                          (24, 26), (15, 25), (12, 20)]), crust)
    c.shaded(c.mask_poly([(15, 11), (20, 8), (24, 9), (26, 12), (26, 21),
                          (23, 23), (16, 22), (14, 19)]), crumb)
    c.poly([(18, 13), (22, 11), (25, 13), (23, 17), (19, 19), (16, 17)], hx('#f1d69b'))
    c.line(18, 14, 22, 12, hx('#fff0bd'))
    for x, y in ((8, 18), (11, 21), (14, 23), (18, 20), (24, 19), (25, 15)):
        c.px(x, y, crust[2])


def soup_icon(c, iid):
    bowl_color, liquid_color = {
        'broth': ('#a36a46', '#d69442'),
        'morgras_soup': ('#656c68', '#b08d65'),
        'fish_soup': ('#4d7898', '#cfaa62'),
    }[iid]
    bowl = ramp(hx(bowl_color), 5, 0.45)
    liquid = ramp(hx(liquid_color), 5, 0.39)
    c.shaded(c.mask_poly([(4, 15), (28, 15), (27, 21), (24, 25), (20, 28),
                          (12, 28), (8, 25), (5, 21)]), bowl)
    c.hline(13, 19, 28, bowl[0])
    c.blob(16, 15, 13, 6, bowl)
    c.ellipse(16, 15, 11, 4.5, liquid[1])
    c.ellipse(16, 14.5, 10, 3.5, liquid[3])
    c.line(8, 17, 12, 18, liquid[4])
    if iid == 'broth':
        c.line(19, 14, 24, 6, hx('#9a9a98'))
        c.line(20, 14, 25, 6, hx('#e2ddc8'))
        c.ellipse(18.5, 15.5, 2.4, 1.6, hx('#c4bba5'))
        c.line(11, 14, 14, 15, hx('#e9c074'))
        for x, y in ((10, 15), (13, 13), (14, 16)):
            c.px(x, y, hx('#70904c'))
    elif iid == 'morgras_soup':
        for x, y in ((10, 14), (17, 13), (20, 16), (14, 17)):
            c.thick(x, y, x + 2, y - 1, hx('#674937'), 2)
            c.line(x, y - 1, x + 2, y - 2, hx('#dfb989'))
        c.line(8, 22, 12, 24, bowl[1])
        c.hline(14, 20, 25, bowl[3])
    else:
        c.poly([(12, 16), (15, 12), (20, 11), (23, 14), (21, 16), (16, 17)], hx('#e8d7a7'))
        c.line(15, 12, 20, 11, hx('#87a6aa'))
        c.line(16, 16, 19, 14, hx('#aa7750'))
        c.poly([(8, 13), (11, 12), (13, 14), (10, 16), (8, 15)], hx('#b46b3d'))
        c.line(8, 13, 11, 13, hx('#f0c78c'))
        c.hline(11, 20, 24, bowl[4])
    for x, y in ((11, 6), (16, 4)):
        c.px(x, y, (197, 197, 181, 155))
        c.line(x - 1, y + 1, x - 1, y + 2, (225, 221, 198, 195))


def smoked_szronica_icon(c):
    flesh = ramp(hx('#ac7049'), 5, 0.46)
    skin = ramp(hx('#798f99'), 5, 0.42)
    fin = [(4, 23), (9, 18), (15, 8), (19, 5), (20, 12), (24, 18),
           (29, 22), (25, 25), (19, 27), (11, 27)]
    c.shaded(c.mask_poly(fin), skin)
    c.shaded(c.mask_poly([(6, 22), (11, 17), (17, 8), (18, 13), (23, 20),
                          (27, 22), (22, 24), (15, 25), (9, 24)]), flesh)
    for x0, y0, x1, y1 in ((17, 12, 10, 22), (18, 15, 15, 23), (21, 18, 22, 22)):
        c.line(x0, y0, x1, y1, flesh[1])
    c.line(11, 26, 20, 26, skin[3])
    c.px(24, 24, skin[4])


def dried_meat_icon(c):
    meat = ramp(hx('#9f523e'), 5, 0.43)
    for x, y in ((5, 17), (8, 21), (12, 25)):
        c.shaded(c.mask_poly([(x, y), (x + 3, y - 4), (x + 13, y - 9),
                              (x + 16, y - 8), (x + 14, y - 4), (x + 3, y + 2)]), meat)
        c.line(x + 3, y, x + 13, y - 6, meat[4])
        c.line(x + 6, y, x + 12, y - 3, meat[1])


def dried_czerwiec_icon(c):
    # garść suszonych czerwców: rdzawoczerwone pancerzyki z ciemną główką i szwem pokryw
    for x, y in ((11, 19), (19, 21), (15, 13), (22, 14), (9, 25), (17, 26)):
        c.blob(x, y, 3.2, 2.4, ramp((176, 64, 32, 255), 4, 0.35))
        c.line(x - 2, y, x + 2, y, (110, 34, 18, 255))
        c.px(x + 3, y, (40, 22, 14, 255)); c.px(x + 4, y - 1, (40, 22, 14, 255))


def fish(c, col):
    p = ramp(col, 5, 0.35)
    c.shaded(c.ellipse_mask(15, 16, 9, 5), p)
    c.poly([(23, 16), (28, 11), (28, 21)], p[2])
    c.px(9, 15, (20, 20, 20, 255))


def ing_icon(c, iid, name, rng):
    # kolor bazowy z nazwy rośliny/potwora
    base = {
        'milk_root': '#e8e0c8', 'zimnica': '#80c0b8', 'szarzyca': '#b8c0b8', 'wolfflower': '#a050b0', 'viper_tongue': '#80b040', 'modrzenica': '#4a70e0',
        'zastojnica': '#8a8a9a', 'szelma': '#2a2a2a', 'zlamaniec': '#7a4a9a', 'rdzawnik': '#b06030', 'zmijorosl': '#e8e4e0', 'zludokwiat': '#6a4ac0',
        'skalokorzen': '#9a7a5a', 'noctus': '#c0e0ff', 'willow': '#d8b040', 'lisciopior': '#8ab040', 'snail': '#a0b090', 'hasai': '#d8e8f0',
        'szronica': '#a0d0e8', 'wargul': '#b09a90', 'wrzatnik': '#d0b050', 'migotnik': '#a0e0ff', 'blyskolot': '#b0ff90', 'kurhaniec': '#d8c8a0',
        'tarczogrzbiet': '#d0b880', 'czerwiec': '#b04020', 'bat': '#d03030', 'spider': '#6a8a30', 'scorpion': '#c09040', 'pokutnik': '#d09030',
        'skamielec': '#90c8a0', 'mykari': '#c8c0a0', 'piaskun': '#d8c080', 'peszak': '#f0e0c0', 'thief': '#9a5ab0', 'red_dragon': '#c03020',
        'ruby': '#e02040', 'green_dragon': '#40a040', 'emerald': '#30d070', 'blue_dragon': '#3060c0', 'sapphire': '#3060ff', 'white_dragon': '#e8f0f8',
        'diamond': '#f0ffff', 'sea_dragon': '#30a0a0', 'aquamarine': '#60e0e0', 'sulfur': '#e0d040', 'animal_fat': '#e8dcb0', 'alcohol': '#d0e8f0',
        'resin': '#e0a030', 'honey': '#e8b030', 'ash': '#808080', 'bone': '#e0d8c0', 'oak': '#8a6040', 'priest': '#c0e0ff', 'blood': '#a01a1a',
        'wax': '#e8dca0', 'salt': '#f0f0ee', 'milk': '#f4f2ea', 'yeast': '#d8c890', 'water': '#4a90d0',
        'iron_ore': '#8a7060', 'red_ore': '#a04030', 'silver_ore': '#c0c8d0', 'coal': '#2a2a2e', 'iron_ingot': '#a0a4ac',
        'red_steel_ingot': '#c6333d', 'steel_ingot': '#c8ccd4', 'leather': '#8a5a34', 'plate': '#c8b880', 'mammoth_fur': '#7a5236', 'wolf_pelt': '#7a7470', 'bear_pelt': '#5a3e2a',
        'troll_hide': '#6a7a5a', 'obsidian': '#2a2030', 'narwhal': '#ece6d8', 'orox': '#c8b890', 'rogodziob': '#5a4a40', 'drenir': '#8a6a30',
        'mushroom_glow': '#b48cff', 'goblin': '#d0b040', 'cultist': '#7a3aa0', 'lich': '#7a40c0', 'mammoth_tusk': '#ece6d8', 'rhino': '#b0a090', 'silk': '#f0f0ec', 'elemental': '#c0a0ff',
    }
    col = None
    for k, v in base.items():
        if k in iid:
            col = hx(v)
            break
    col = col or hx('#a08060')
    # rodzaj kształtu
    kinds = [('mushroom_glow', 'spores'), ('_leaf', 'leaf'), ('_root', 'root'), ('petal', 'petals'), ('_flower', 'flower'), ('powder', 'powder'), ('_bark', 'bark'), ('spores', 'spores'),
             ('mycelium', 'fibers'), ('seeds', 'seeds'), ('fibers', 'fibers'), ('pollen', 'spores'), ('stamens', 'seeds'), ('_skin', 'leaf'),
             ('gland', 'gland'), ('heart', 'heart'), ('scale', 'scale'), ('feather', 'feather'), ('eye', 'eye'), ('blood', 'vial'), ('saliva', 'vial'),
             ('nectar', 'vial'), ('sap', 'vial'), ('oil', 'vial'), ('extract', 'vial'), ('silver', 'vial'), ('acid', 'vial'), ('milk', 'vial'), ('bile', 'vial'),
             ('hemolymph', 'vial'), ('venom', 'vial'), ('tears', 'vial'), ('alcohol', 'vial'), ('water', 'vial'), ('yeast', 'slime'), ('slime', 'slime'),
             ('honey', 'slime'), ('resin', 'slime'), ('_fat', 'fat'), ('wax', 'fat'), ('horn', 'horn'), ('pelt', 'pelt'), ('fur', 'pelt'), ('hide', 'pelt'),
             ('leather_scraps', 'shards'), ('leather', 'pelt'), ('bone_shards', 'shards'), ('bone', 'bone'), ('shard', 'shards'), ('crystal', 'crystal'),
             ('wing', 'wing'), ('brain', 'brain'), ('organ', 'organ'), ('bladder', 'organ'), ('whisker', 'whisker'), ('nose', 'nose'), ('tusk', 'tusk'),
             ('sand', 'powder'), ('dust', 'powder'), ('ash', 'powder'), ('salt', 'powder'), ('sulfur', 'powder'), ('core', 'crystal'), ('phylactery', 'crystal'),
             ('sigil', 'crystal'), ('trinket', 'shards'), ('heartwood', 'bark'), ('plate', 'scale'), ('silk', 'fibers'), ('fin', 'scale'), ('_ore', 'ore'),
             ('coal', 'ore'), ('ingot', 'ingot')]
    kind = 'leaf'
    for k, v in kinds:
        if k in iid:
            kind = v
            break
    if kind in ('leaf', 'root', 'petals', 'flower', 'powder', 'spores', 'mushroom', 'bark', 'seeds', 'fibers'):
        herb_icon(c, col, kind, rng)
    elif kind == 'ore':
        c.blob(16, 18, 10, 8, ramp((90, 86, 80, 255), 5, 0.38))
        for _ in range(9):
            x, y = rng.randint(9, 23), rng.randint(13, 23)
            c.px(x, y, col); c.px(x + 1, y, mix(col, (255, 255, 255, 255), 0.3))
    elif kind == 'ingot':
        p = ramp(col, 5, 0.38)
        c.poly([(5, 20), (10, 13), (27, 13), (24, 20)], p[4]); c.rect(5, 20, 24, 25, p[2]); c.poly([(24, 20), (27, 13), (27, 18), (24, 25)], p[1])
    else:
        part_icon(c, kind, col, rng)


RUNE_COL = {'rune_ember': (255, 120, 40), 'rune_frost': (150, 220, 255), 'rune_storm': (255, 240, 110), 'rune_edge': (220, 225, 235), 'rune_blood': (220, 40, 50), 'rune_end': (190, 111, 237),
            'rune_guard': (230, 190, 90), 'rune_hearth': (255, 170, 80), 'rune_life': (120, 230, 120), 'rune_endurance': (150, 170, 210),
            'rune_master_fire': (255, 90, 50), 'rune_master_ice': (200, 245, 255), 'rune_master_air': (120, 170, 255), 'rune_master_water': (60, 220, 200), 'rune_master_earth': (90, 210, 110)}
RUNE_GLYPH = {'rune_ember': [(16, 8, 16, 24), (16, 8, 21, 13), (16, 14, 21, 19)], 'rune_frost': [(16, 8, 16, 24), (10, 12, 22, 20), (22, 12, 10, 20)],
              'rune_storm': [(19, 7, 12, 16), (12, 16, 20, 16), (20, 16, 13, 25)], 'rune_edge': [(11, 24, 21, 8), (21, 8, 21, 16)],
              'rune_blood': [(11, 8, 11, 24), (21, 8, 21, 24), (11, 16, 21, 12)], 'rune_guard': [(16, 8, 16, 24), (10, 12, 16, 8), (22, 12, 16, 8)],
              'rune_hearth': [(10, 24, 16, 9), (16, 9, 22, 24), (12, 18, 20, 18)], 'rune_life': [(16, 8, 16, 24), (16, 13, 11, 8), (16, 13, 21, 8)],
              'rune_endurance': [(11, 9, 11, 24), (21, 9, 21, 24), (11, 9, 21, 9), (11, 24, 21, 24)],
              'rune_end': [(10, 8, 22, 8), (10, 8, 16, 16), (22, 8, 16, 16), (16, 16, 10, 24), (16, 16, 22, 24), (10, 24, 22, 24)],
              # runy mistrzowskie: romb smoczego serca + znak żywiołu
              'rune_master_fire': [(16, 7, 21, 16), (21, 16, 16, 25), (16, 25, 11, 16), (11, 16, 16, 7), (16, 11, 16, 21)],
              'rune_master_ice': [(16, 7, 21, 16), (21, 16, 16, 25), (16, 25, 11, 16), (11, 16, 16, 7), (12, 16, 20, 16), (16, 12, 16, 20)],
              'rune_master_air': [(16, 7, 21, 16), (21, 16, 16, 25), (16, 25, 11, 16), (11, 16, 16, 7), (18, 11, 14, 16), (14, 16, 18, 21)],
              'rune_master_water': [(16, 7, 21, 16), (21, 16, 16, 25), (16, 25, 11, 16), (11, 16, 16, 7), (13, 14, 19, 14), (13, 18, 19, 18)],
              'rune_master_earth': [(16, 7, 21, 16), (21, 16, 16, 25), (16, 25, 11, 16), (11, 16, 16, 7), (13, 19, 19, 19), (16, 13, 16, 19)]}


def rune_icon(c, iid):
    """Płaski kamień z wyrytym, świecącym znakiem w kolorze żywiołu."""
    c.blob(16, 16, 11, 12, ramp((96, 98, 108, 255), 5, 0.42))
    if iid.startswith('rune_master_'):   # złota obwódka run mistrzowskich
        for a in range(40):
            ang = a / 40 * math.tau
            c.px(16 + math.cos(ang) * 10.5, 16 + math.sin(ang) * 11.5, (225, 185, 80, 255))
    col = RUNE_COL.get(iid, (200, 200, 255))
    glow = (col[0], col[1], col[2], 90)
    for (x0, y0, x1, y1) in RUNE_GLYPH.get(iid, [(16, 8, 16, 24)]):
        c.thick(x0, y0, x1, y1, glow, 3)
    for (x0, y0, x1, y1) in RUNE_GLYPH.get(iid, [(16, 8, 16, 24)]):
        c.line(x0, y0, x1, y1, (col[0], col[1], col[2], 255))


def repair_kit_icon(c):
    """Skórzane zawiniątko z młotkiem, nitami i osełką."""
    p = ramp((130, 88, 52, 255), 5, 0.35)
    c.shaded(c.mask_poly([(4, 14), (26, 12), (28, 26), (6, 28)]), p)
    c.hline(5, 26, 18, p[1])
    c.thick(9, 24, 20, 11, (120, 84, 50, 255), 2)           # trzonek młotka
    c.thick(17, 8, 24, 13, (150, 154, 162, 255), 3)         # obuch
    c.rect(22, 21, 26, 23, (180, 184, 190, 255))            # osełka
    for (x, y) in ((8, 21), (11, 25), (14, 23)):
        c.px(x, y, (200, 200, 210, 255))


HORSE_PALETTES = {
    'bay': ('#995a36', '#352725'), 'black': ('#45424a', '#28252c'),
    'grey': ('#b9b8b5', '#777b85'), 'chestnut': ('#ac5937', '#784034'),
    'dun': ('#b6955d', '#514032'), 'pinto': ('#d3bda1', '#513632'),
    'dapple': ('#8c9098', '#555762'), 'palomino': ('#c59753', '#e3ca9c'),
}


def horse_icon(coat):
    c = Canvas(32, 32)
    hide_color, hair_color = HORSE_PALETTES[coat]
    hide, hair = ramp(hx(hide_color), 5, 0.37), ramp(hx(hair_color), 5, 0.29)
    hoof = hx('#343038')
    c.poly([(24, 13), (27, 14), (29, 18), (28, 22), (29, 26), (26, 24), (25, 19)], hair[1])
    c.line(26, 15, 28, 20, hair[3])

    # Nogi po dalszej stronie są zacienione i lekko przesunięte względem przednich.
    c.poly([(12, 17), (16, 18), (15, 22), (15, 27), (12, 27), (13, 25), (13, 21)], hide[1])
    c.poly([(22, 16), (25, 17), (23, 22), (24, 25), (24, 27), (21, 27), (22, 25), (21, 21)], hide[0])
    c.hline(12, 14, 27, hoof)
    c.hline(21, 23, 27, hoof)

    torso = [(9, 13), (13, 11), (17, 13), (22, 12), (25, 13), (26, 17), (24, 20), (19, 21), (12, 20), (9, 18)]
    neck = [(6, 7), (10, 6), (14, 11), (14, 15), (12, 19), (9, 18), (8, 14), (6, 12)]
    head = [(4, 8), (7, 6), (10, 7), (10, 10), (8, 12), (5, 14), (2, 13), (2, 11)]
    front_leg = [(9, 17), (13, 18), (12, 22), (12, 26), (11, 29), (8, 29), (9, 27), (9, 23)]
    back_leg = [(21, 16), (25, 16), (25, 19), (23, 23), (25, 26), (25, 29), (22, 29), (23, 27), (21, 24), (20, 21)]
    for part in (torso, back_leg, neck, front_leg, head):
        c.shaded(c.mask_poly(part), hide, dither=False)

    if coat == 'pinto':
        for spot in ([(10, 10), (12, 12), (11, 15), (9, 16), (8, 13)],
                     [(17, 14), (20, 13), (23, 14), (24, 16), (22, 18), (19, 18), (18, 20), (16, 18)]):
            c.shaded(c.mask_poly(spot), ramp(hx('#8a563b'), 4, 0.36), dither=False)
    elif coat == 'dapple':
        for x, y in ((15, 15), (18, 16), (20, 14), (22, 15), (23, 17), (20, 18), (17, 18), (22, 20)):
            c.px(x, y, hide[3]); c.px(x + 1, y, hide[4])
    c.poly([(6, 8), (6, 4), (8, 5), (9, 7), (9, 3), (11, 5), (11, 8)], hide[3])
    c.poly([(5, 8), (8, 6), (11, 7), (14, 10), (17, 13), (13, 13), (12, 12), (11, 13), (10, 10), (8, 8)], hair[2])
    c.line(10, 7, 14, 11, hair[3]); c.px(7, 9, hx('#211e23'))
    c.px(3, 12, hide[0]); c.hline(8, 11, 29, hoof); c.hline(22, 25, 29, hoof)
    c.outline(k=0.48)
    return c


def saddlebags_icon(c):
    leather = ramp(hx('#925d36'), 5, 0.39)
    c.thick(9, 15, 13, 7, leather[1], 3)
    c.thick(13, 7, 20, 7, leather[3], 3)
    c.thick(20, 7, 24, 15, leather[1], 3)
    for x, y in ((4, 14), (17, 12)):
        bag = [(x, y), (x + 9, y - 1), (x + 12, y + 2), (x + 11, y + 12), (x + 2, y + 13), (x, y + 11)]
        c.shaded(c.mask_poly(bag), leather)
        c.hline(x + 1, x + 10, y + 4, leather[1])
        c.vline(x + 5, y + 2, y + 9, leather[0])
        c.rect(x + 4, y + 6, x + 6, y + 8, hx('#c4a267'))
        c.px(x + 5, y + 7, leather[0])


def troll_beard(c):
    """Omszała broda prastarego trolla: kępa mchu z pasmami porostów i korzonkami młodego świerka."""
    moss = ramp(hx('#62722f'), 5, 0.5)
    c.shaded(c.mask_poly([(7, 8), (25, 8), (27, 13), (23, 22), (19, 28), (16, 30), (13, 27), (9, 21), (5, 13)]), moss)
    for x0, y0, x1, y1 in ((9, 14, 8, 22), (12, 17, 12, 27), (16, 18, 16, 29), (20, 17, 21, 26), (23, 14, 24, 20)):
        c.line(x0, y0, x1, y1, moss[1])
    for x, y in ((11, 11), (18, 12), (22, 10), (14, 21)):
        c.px(x, y, moss[4])
    c.hline(8, 24, 8, hx('#4a4a30'))
    tree = ramp(hx('#36602c'), 4, 0.4)   # świerczek wplątany w brodę
    c.vline(20, 2, 9, hx('#584938'))
    for k, (cy, rx) in enumerate(((7, 3), (5, 2.2), (3, 1.4))):
        c.poly([(20 - rx, cy + 1), (20, cy - 2), (20 + rx, cy + 1)], tree[1 + k])


def red_vein_ore(c, rng):
    """Bryła z krwawej żyły Kazallachu: ciemny bazalt przecięty żyłami barwy zaschniętej krwi, w szczelinach czarne czerwce."""
    c.blob(16, 18, 11, 9, ramp((70, 58, 60, 255), 5, 0.36))
    blood = ramp((150, 28, 34, 255), 4, 0.4)
    for (x0, y0, x1, y1) in ((8, 15, 15, 21), (15, 21, 24, 17), (12, 12, 19, 18), (19, 18, 22, 24)):
        c.line(x0, y0, x1, y1, blood[1]); c.line(x0, y0 - 1, x1, y1 - 1, blood[3])
    for (x, y) in ((11, 13), (21, 14), (17, 23)):
        c.px(x, y, (230, 90, 80, 255))
    for (x, y) in ((13, 18), (23, 20), (18, 13)):   # czerwce o czarnych pancerzach
        c.px(x, y, (22, 16, 20, 255)); c.px(x + 1, y, (22, 16, 20, 255)); c.px(x, y - 1, (120, 30, 30, 255))


def build(items):
    n = 0
    for it in items:
        c = make(it)
        c.save('items', it.get('icon') or it['id'])
        n += 1
    for coat in HORSE_PALETTES:
        horse_icon(coat).save('ui', 'horse_' + coat)
    return n
