# Arthalion – ikony umiejętności/zaklęć, efekty (fx), interfejs, mapa świata.
import math, os
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance, ImageDraw
from core import *

ELEM = {'fire': '#e0602a', 'ice': '#7ac8e8', 'water': '#3a7ad0', 'earth': '#a07a40', 'air': '#c8c070', 'death': '#7a3ac0'}
KIND = {'melee': '#8a3a2a', 'ranged': '#4a6a2a', 'throw': '#6a5a2a', 'self': '#3a5a7a', 'passive': '#4a4a4a', 'spell': '#5a3a7a'}


def frame(c, col):
    p = ramp(hx(col), 6, 0.45)
    for y in range(32):
        for x in range(32):
            d = math.hypot(x - 10, y - 9) / 32
            i = max(0, min(5, int((1 - d) * 5.5)))
            c.px(x, y, p[i])
    gold = (190, 160, 90, 255)
    c.rect(0, 0, 31, 0, gold); c.rect(0, 31, 31, 31, (90, 70, 40, 255)); c.vline(0, 0, 31, gold); c.vline(31, 0, 31, (90, 70, 40, 255))
    c.rect(1, 1, 30, 1, (230, 210, 150, 255)); c.vline(1, 1, 30, (230, 210, 150, 255))


W = (250, 246, 230, 255)
S = (40, 30, 30, 255)


def g_sword(c, col=W):
    c.thick(8, 24, 23, 9, col, 2); c.px(24, 8, col); c.line(6, 20, 12, 26, (230, 190, 90, 255)); c.thick(5, 27, 8, 24, (140, 100, 60, 255), 2)


def g_two_swords(c):
    g_sword(c); c.thick(24, 24, 9, 9, (220, 220, 230, 255), 2); c.line(20, 26, 26, 20, (230, 190, 90, 255))


def g_shield(c, col=W):
    c.poly([(9, 7), (23, 7), (23, 17), (16, 26), (9, 17)], col); c.poly([(16, 7), (23, 7), (23, 17), (16, 26)], mul(col, 0.8)); c.vline(16, 9, 22, (200, 60, 50, 255))


def g_arrow(c, n=1, col=W):
    for k in range(n):
        o = (k - (n - 1) / 2) * 5
        c.line(6 + o, 26, 24 + o, 8, col); c.poly([(24 + o, 8), (19 + o, 9), (23 + o, 13)], col)
        c.line(6 + o, 26, 4 + o, 22, (200, 80, 60, 255)); c.line(6 + o, 26, 10 + o, 28, (200, 80, 60, 255))


def g_flame(c, col=(255, 200, 80, 255)):
    c.poly([(16, 4), (24, 16), (22, 26), (10, 26), (8, 16), (12, 12), (13, 17)], col)
    c.poly([(16, 12), (20, 20), (18, 26), (13, 26), (12, 20)], (255, 250, 200, 255))


def g_flake(c, col=(235, 250, 255, 255)):
    for a in range(3):
        ang = a * math.pi / 3
        c.thick(16 - math.cos(ang) * 11, 16 - math.sin(ang) * 11, 16 + math.cos(ang) * 11, 16 + math.sin(ang) * 11, col, 2)
    for a in range(6):
        ang = a * math.pi / 3
        x, y = 16 + math.cos(ang) * 7, 16 + math.sin(ang) * 7
        c.line(x, y, x + math.cos(ang + 0.8) * 3, y + math.sin(ang + 0.8) * 3, col); c.line(x, y, x + math.cos(ang - 0.8) * 3, y + math.sin(ang - 0.8) * 3, col)


def g_drop(c, col=(200, 235, 255, 255)):
    c.poly([(16, 4), (23, 17), (9, 17)], col); c.ellipse(16, 19, 7, 7, col); c.ellipse(13, 18, 1.5, 2.5, (255, 255, 255, 255))


def g_rock(c, col=(220, 200, 160, 255)):
    c.poly([(6, 25), (9, 13), (16, 7), (24, 11), (27, 25)], col); c.poly([(16, 7), (24, 11), (27, 25), (17, 25)], mul(col, 0.75)); c.line(11, 18, 17, 14, mul(col, 0.6))


def g_bolt(c, col=(255, 250, 170, 255)):
    c.poly([(18, 3), (9, 17), (15, 17), (12, 29), (23, 13), (17, 13), (21, 3)], col)


def g_wind(c, col=W):
    for k, (y, r) in enumerate(((10, 9), (16, 11), (22, 8))):
        for t in range(int(r * 2)):
            x = 6 + t
            c.px(x, y + math.sin(t / 3) * 1.2, col)
        c.px(6 + r * 2, y - 1, col); c.px(5 + r * 2, y - 2, col)


def g_heart(c, col=(250, 90, 90, 255)):
    c.ellipse(12, 13, 5, 5, col); c.ellipse(20, 13, 5, 5, col); c.poly([(7, 15), (25, 15), (16, 26)], col); c.px(11, 11, (255, 220, 220, 255))


def g_plus(c, col=(150, 255, 150, 255)):
    c.rect(14, 6, 18, 26, col); c.rect(6, 14, 26, 18, col)


def g_eye(c, col=W):
    c.ellipse(16, 16, 11, 6, col); c.ellipse(16, 16, 4, 4, (60, 120, 180, 255)); c.ellipse(16, 16, 2, 2, S)


def g_skull(c, col=W):
    c.ellipse(16, 14, 8, 8, col); c.rect(12, 20, 20, 25, col); c.ellipse(13, 14, 2, 2.5, S); c.ellipse(19, 14, 2, 2.5, S)
    for x in (13, 16, 19):
        c.vline(x, 22, 25, S)


def g_sun(c, col=(255, 230, 120, 255)):
    c.ellipse(16, 16, 6, 6, col)
    for a in range(8):
        ang = a * math.pi / 4
        c.thick(16 + math.cos(ang) * 8, 16 + math.sin(ang) * 8, 16 + math.cos(ang) * 12, 16 + math.sin(ang) * 12, col, 2)


def g_ring(c, col):
    for a in range(48):
        ang = a / 48 * math.tau
        c.thick(16 + math.cos(ang) * 10, 16 + math.sin(ang) * 10, 16 + math.cos(ang) * 10, 16 + math.sin(ang) * 10, col, 2)


def g_fist(c, col=(240, 200, 160, 255)):
    c.rect(9, 10, 22, 22, col); c.rect(9, 22, 18, 27, mul(col, 0.85))
    for x in (12, 15, 18):
        c.vline(x, 10, 15, mul(col, 0.7))


def g_boot(c, col=(200, 160, 110, 255)):
    c.rect(11, 5, 18, 20, col); c.rect(11, 20, 25, 25, col); c.hline(11, 25, 25, mul(col, 0.6))
    for k in range(3):
        c.line(3 + k, 10 + k * 5, 8 + k, 10 + k * 5, W)


def g_dagger(c, col=W):
    c.thick(10, 22, 22, 10, col, 2); c.line(8, 18, 14, 24, (230, 190, 90, 255)); c.thick(6, 26, 9, 23, (120, 80, 50, 255), 2)


def g_flask(c, col=(130, 220, 120, 255)):
    c.ellipse(16, 20, 8, 7, col); c.rect(14, 7, 18, 13, (220, 230, 240, 255)); c.rect(13, 5, 19, 7, (160, 120, 80, 255)); c.px(12, 17, W)


def g_leaf(c, col=(150, 220, 110, 255)):
    c.poly([(6, 26), (10, 12), (22, 5), (26, 9), (20, 20)], col); c.line(7, 25, 22, 8, mul(col, 0.6))


def g_mask(c, col=(200, 200, 210, 255)):
    c.ellipse(16, 15, 10, 8, col); c.ellipse(12, 14, 2.5, 1.5, S); c.ellipse(20, 14, 2.5, 1.5, S)


def g_coin(c, col=(240, 200, 80, 255)):
    c.ellipse(16, 16, 9, 9, col); c.ellipse(16, 16, 6, 6, mul(col, 0.8)); c.vline(16, 12, 20, W)


def g_book(c, col=(240, 230, 200, 255)):
    c.rect(7, 8, 25, 25, col); c.vline(16, 8, 25, mul(col, 0.6))
    for y in (12, 15, 18, 21):
        c.hline(9, 14, y, mul(col, 0.5)); c.hline(18, 23, y, mul(col, 0.5))


def g_mountain(c, col=W):
    c.poly([(3, 26), (13, 9), (19, 18), (22, 14), (29, 26)], col); c.poly([(13, 9), (16, 14), (11, 14)], (255, 255, 255, 255))


def g_web(c, col=W):
    for a in range(8):
        ang = a * math.pi / 4
        c.line(16, 16, 16 + math.cos(ang) * 12, 16 + math.sin(ang) * 12, col)
    for r in (4, 8, 12):
        for a in range(32):
            ang = a / 32 * math.tau
            c.px(16 + math.cos(ang) * r, 16 + math.sin(ang) * r, col)


def g_claws(c, col=W):
    for k in range(3):
        c.thick(9 + k * 6, 6, 5 + k * 6, 26, col, 2)


def g_wave(c, col=(200, 235, 255, 255)):
    for k in range(3):
        y = 10 + k * 6
        for x in range(4, 28):
            c.px(x, y + math.sin(x / 3) * 2, col); c.px(x, y + 1 + math.sin(x / 3) * 2, mul(col, 0.8))


def g_swirl(c, col=W):
    for t in range(60):
        r = t * 0.2
        ang = t * 0.35
        c.px(16 + math.cos(ang) * r, 16 + math.sin(ang) * r, col); c.px(16 + math.cos(ang) * r + 1, 16 + math.sin(ang) * r, col)


def g_burst(c, col=W):
    for a in range(12):
        ang = a / 12 * math.tau
        c.line(16 + math.cos(ang) * 4, 16 + math.sin(ang) * 4, 16 + math.cos(ang) * (13 if a % 2 else 9), 16 + math.sin(ang) * (13 if a % 2 else 9), col)


def g_spore(c, col=(200, 220, 150, 255)):
    for (x, y, r) in ((10, 12, 3), (20, 9, 2.5), (16, 18, 4), (22, 22, 2.5), (9, 23, 2)):
        c.ellipse(x, y, r, r, col)


def g_brain(c, col=(230, 170, 200, 255)):
    c.ellipse(16, 16, 10, 8, col)
    for k in range(4):
        c.line(10 + k * 4, 10, 11 + k * 4, 22, mul(col, 0.7))


def g_horn(c, col=W):
    c.thick(6, 26, 24, 8, col, 3); c.thick(8, 25, 24, 8, mul(col, 0.8), 1)


def g_stance(c):
    g_shield(c)
    g_sword(c, (200, 200, 210, 255))


# ---- dodatkowe znaki (część 20): każda zdolność ma własną grafikę
def mini(fn, ox=16, oy=0):
    """Znak w połowie wielkości (16×16) wklejony w róg – drugi motyw ikony."""
    def f(c):
        t = Canvas(32, 32); fn(t)
        for y in range(16):
            for x in range(16):
                best = None
                for dy in (0, 1):
                    for dx in (0, 1):
                        p = t.get(2 * x + dx, 2 * y + dy)
                        if p[3] > 0 and (best is None or sum(p[:3]) > sum(best[:3])): best = p
                if best is not None: c.px(ox + x, oy + y, best)
    return f


def g_speedlines(c, col=W):
    for y, x0 in ((9, 2), (15, 0), (21, 3)):
        c.hline(x0, x0 + 7, y, col)


def g_axe(c, col=(225, 225, 235, 255)):
    c.thick(7, 27, 21, 9, (140, 100, 60, 255), 2)
    c.poly([(16, 6), (25, 3), (29, 12), (24, 18), (19, 12)], col); c.line(25, 4, 28, 12, mul(col, 0.7))


def g_hammer(c, col=(200, 200, 210, 255)):
    c.thick(8, 27, 19, 12, (140, 100, 60, 255), 2)
    c.poly([(14, 5), (22, 3), (28, 11), (20, 14)], col); c.line(22, 4, 27, 11, mul(col, 0.7))


def g_anvil(c, col=(170, 175, 185, 255)):
    c.poly([(4, 9), (26, 9), (26, 14), (20, 15), (20, 20), (12, 20), (12, 15), (7, 14)], col)
    c.rect(9, 21, 23, 25, mul(col, 0.8)); c.hline(4, 26, 9, (230, 230, 240, 255))


def g_cog(c, col=(200, 190, 160, 255)):
    for a in range(8):
        ang = a * math.pi / 4
        c.rect(16 + math.cos(ang) * 10 - 2, 16 + math.sin(ang) * 10 - 2, 16 + math.cos(ang) * 10 + 1, 16 + math.sin(ang) * 10 + 1, col)
    c.ellipse(16, 16, 9, 9, col); c.ellipse(16, 16, 4, 4, (60, 50, 40, 255))


def g_rune(c, col=(170, 160, 150, 255)):
    c.poly([(9, 4), (23, 4), (26, 26), (6, 26)], col)
    glow = (140, 220, 255, 255)
    c.thick(16, 8, 16, 22, glow, 1); c.line(16, 11, 21, 7, glow); c.line(16, 15, 11, 11, glow); c.line(16, 18, 21, 22, glow)


def g_hand(c, col=(240, 205, 165, 255)):
    c.rect(10, 13, 22, 25, col)
    for i, x in enumerate((10, 13, 16, 19)):
        c.rect(x, 5 + (1 if i in (0, 3) else 0), x + 2, 13, col)
    c.thick(22, 18, 26, 12, col, 2); c.hline(10, 22, 25, mul(col, 0.75))


def g_footprints(c, col=(210, 180, 140, 255)):
    for (x, y) in ((9, 25), (17, 19), (11, 13), (19, 7)):
        c.ellipse(x, y, 2.5, 3.5, col); c.px(x - 1, y - 5, col); c.px(x + 1, y - 5, col)


def g_pack(c, col=(180, 130, 80, 255)):
    c.rect(8, 9, 24, 27, col); c.rect(8, 9, 24, 14, mul(col, 0.8)); c.rect(14, 16, 18, 20, (230, 200, 120, 255))
    c.thick(12, 9, 14, 4, mul(col, 0.7), 2); c.thick(20, 9, 18, 4, mul(col, 0.7), 2)


def g_pelt(c, col=(190, 150, 100, 255)):
    c.poly([(6, 8), (12, 10), (16, 6), (20, 10), (26, 8), (24, 16), (27, 26), (19, 23), (16, 28), (13, 23), (5, 26), (8, 16)], col)
    c.line(16, 9, 16, 24, mul(col, 0.7))


def g_bird(c, col=(230, 220, 200, 255)):
    c.poly([(2, 10), (12, 14), (16, 12), (20, 14), (30, 10), (22, 18), (16, 17), (10, 18)], col)
    c.poly([(14, 16), (18, 16), (16, 24)], col); c.px(17, 12, (255, 200, 60, 255)); c.px(18, 12, (255, 200, 60, 255))


def g_lips(c, col=(230, 110, 120, 255)):
    c.poly([(5, 16), (11, 11), (16, 13), (21, 11), (27, 16), (21, 21), (11, 21)], col); c.hline(7, 25, 16, mul(col, 0.55))


def g_scales(c, col=(230, 200, 110, 255)):
    c.vline(16, 5, 26, col); c.hline(6, 26, 8, col); c.hline(11, 21, 26, col)
    for x in (8, 24):
        c.line(x, 8, x - 4, 17, col); c.line(x, 8, x + 4, 17, col); c.hline(x - 5, x + 5, 18, col)


def g_mail(c, col=(175, 180, 190, 255)):
    c.poly([(9, 6), (23, 6), (27, 12), (24, 13), (24, 27), (8, 27), (8, 13), (5, 12)], col)
    for y in range(9, 27, 3):
        for x in range(9 + (y % 2), 24, 3):
            c.px(x, y, mul(col, 0.6))


def g_leaves(c, col=(110, 180, 80, 255)):
    for (ox, oy, k) in ((0, 4, 0.8), (6, -2, 1.0), (-4, -4, 0.9)):
        cc = mul(col, k)
        c.poly([(8 + ox, 26 + oy), (11 + ox, 15 + oy), (19 + ox, 9 + oy), (22 + ox, 12 + oy), (17 + ox, 21 + oy)], cc)


def g_moon(c, col=(235, 235, 200, 255)):
    c.ellipse(16, 16, 10, 10, col); c.ellipse(21, 13, 9, 9, (0, 0, 0, 0))
    m = c.ellipse_mask(21, 13, 9, 9)
    c.a[m] = 0


def g_star(c, col=(255, 230, 120, 255)):
    pts = []
    for k in range(10):
        ang = -math.pi / 2 + k * math.pi / 5
        r = 12 if k % 2 == 0 else 5
        pts.append((16 + math.cos(ang) * r, 16 + math.sin(ang) * r))
    c.poly(pts, col)


def g_tongs(c, col=(160, 160, 170, 255)):
    c.thick(7, 27, 20, 8, col, 2); c.thick(13, 27, 22, 10, col, 2); c.rect(19, 4, 25, 9, (255, 140, 60, 255))


def g_compass(c, col=(230, 220, 190, 255)):
    c.ellipse(16, 16, 11, 11, col); c.ellipse(16, 16, 9, 9, (70, 60, 50, 255))
    c.poly([(16, 8), (19, 16), (13, 16)], (220, 60, 50, 255)); c.poly([(16, 24), (19, 16), (13, 16)], W)


def g_mortar(c, col=(190, 180, 170, 255)):
    c.poly([(5, 16), (27, 16), (23, 26), (9, 26)], col); c.hline(5, 27, 16, mul(col, 1.2))
    c.thick(20, 15, 26, 4, (150, 120, 90, 255), 2); g_leaf_small(c)


def g_leaf_small(c, col=(140, 210, 100, 255)):
    c.poly([(9, 15), (11, 9), (16, 7), (17, 10), (13, 14)], col)


def g_feather(c, col=(235, 235, 245, 255)):
    c.poly([(7, 27), (12, 15), (20, 6), (26, 4), (24, 11), (16, 21)], col); c.line(7, 27, 24, 6, mul(col, 0.6))


def g_crack(c, col=(40, 30, 30, 255)):
    for (a, b) in (((16, 6), (13, 11)), ((13, 11), (18, 15)), ((18, 15), (14, 20)), ((14, 20), (17, 25))):
        c.thick(a[0], a[1], b[0], b[1], col, 2)


GOLD = (255, 220, 120, 255)
GLYPH_RULES = [
    # Najemnik
    ('power_strike', lambda c: (g_sword(c), g_burst(c, (255, 220, 120, 255)))), ('shield_bash', lambda c: (g_shield(c), mini(g_burst)(c))),
    ('charge', lambda c: (g_sword(c), g_speedlines(c))), ('battle_cry', lambda c: (g_horn(c), mini(lambda t: g_wave(t, W))(c))), ('defensive_stance', g_stance),
    ('whirlwind', lambda c: (g_swirl(c), g_sword(c))), ('second_wind', lambda c: (g_heart(c), g_wind(c))), ('executioner', lambda c: (g_axe(c), mini(g_skull, 0, 0)(c))),
    ('iron_skin', g_mail), ('weapon_master', g_two_swords),
    # Tropiciel
    ('aimed_shot', lambda c: (g_arrow(c), g_ring(c, (255, 80, 80, 255)))), ('double_shot', lambda c: g_arrow(c, 2)), ('pinning_shot', lambda c: (g_arrow(c), c.hline(4, 28, 27, W))),
    ('poison_arrow', lambda c: g_arrow(c, 1, (150, 240, 100, 255))), ('hunters_mark', lambda c: (g_eye(c), g_ring(c, (255, 80, 80, 255)))), ('volley', lambda c: g_arrow(c, 3)),
    ('camouflage', g_leaves), ('trailblazer', g_footprints), ('beast_friend', lambda c: (g_footprints(c), mini(g_heart)(c))), ('skinner', lambda c: (g_pelt(c), mini(g_dagger)(c))), ('eagle_eye', g_bird),
    # Kapłan
    ('prayer_heal', lambda c: (g_hand(c, (245, 225, 170, 255)), mini(lambda t: g_plus(t, (150, 255, 150, 255)))(c))), ('exorcism', lambda c: (g_sun(c), g_skull(c, (60, 40, 60, 255)))),
    ('sanctify', lambda c: (g_shield(c, GOLD), mini(g_sun)(c))), ('divine_light', g_sun), ('devotion', lambda c: (g_heart(c, (255, 230, 150, 255)), mini(g_star)(c))),
    # Guślarz
    ('wild_surge', g_burst), ('elemental_ward', lambda c: g_ring(c, (200, 160, 255, 255))), ('strain_mastery', lambda c: (g_hand(c, (210, 180, 255, 255)), mini(g_swirl)(c))),
    ('focus_mind', lambda c: (g_brain(c), mini(g_eye)(c))), ('shadow_caster', lambda c: (g_mask(c, (110, 100, 140, 255)), mini(g_bolt)(c))),
    # Alchemik
    ('acid_flask', lambda c: g_flask(c, (180, 240, 60, 255))), ('long_throw', lambda c: (g_speedlines(c), mini(g_flask, 12, 8)(c))),
    ('potent_brews', lambda c: (g_flask(c, (190, 120, 240, 255)), mini(g_star)(c))), ('venom_tolerance', lambda c: (g_shield(c, (120, 200, 90, 255)), mini(lambda t: g_drop(t, (120, 220, 80, 255)))(c))),
    ('field_medic', lambda c: g_plus(c, (230, 70, 60, 255))), ('herb_sense', g_mortar),
    # Przemytnik
    ('backstab', g_dagger), ('throw_knife', lambda c: (g_dagger(c), g_wind(c))), ('vanish', g_mask), ('poisoned_blade', lambda c: g_dagger(c, (150, 240, 100, 255))),
    ('dirty_trick', lambda c: (g_fist(c), mini(g_spore)(c))), ('evasion_master', g_feather), ('haggler', g_scales),
    # ogólne
    ('tough', g_heart), ('quick_learner', g_book), ('survivalist', g_compass), ('herbal_lore', lambda c: (g_leaf(c, (120, 190, 90, 255)), mini(lambda t: g_plus(t, (230, 70, 60, 255)))(c))),
    ('iron_will', lambda c: (g_brain(c, (190, 195, 210, 255)), g_ring(c, (150, 155, 170, 255)))), ('mule', g_pack), ('keen_eye', g_eye), ('silver_tongue', g_lips), ('mountain_born', lambda c: (g_shield(c, (175, 160, 140, 255)), mini(g_flame)(c), mini(g_flake, 0, 0)(c))),
    # Kowal
    ('hammer_blow', g_hammer), ('sunder', lambda c: (g_shield(c, (175, 175, 185, 255)), g_crack(c))), ('master_smith', g_anvil), ('quick_hands', lambda c: (g_hand(c), g_speedlines(c))),
    ('tough_gear', g_cog), ('runesmith', g_rune), ('forge_born', lambda c: (g_flame(c, (255, 150, 60, 255)), mini(g_hammer)(c))), ('field_smith', g_tongs),
    # magia żywiołów
    ('fire_bolt', g_flame), ('searing_blade', lambda c: g_sword(c, (255, 180, 80, 255))), ('fire_ring', lambda c: g_ring(c, (255, 160, 60, 255))), ('conflagration', lambda c: (g_flame(c), g_burst(c, (255, 150, 60, 255)))),
    ('sun_wrath', lambda c: (g_burst(c, (255, 120, 50, 255)), g_sun(c, (255, 200, 90, 255)))), ('ice_shard', lambda c: c.poly([(6, 26), (24, 6), (27, 9), (9, 28)], (225, 248, 255, 255))),
    ('frost_armor', lambda c: g_shield(c, (210, 240, 255, 255))), ('frost_nova', lambda c: (g_flake(c), g_ring(c, (230, 250, 255, 255)))), ('blizzard', g_flake),
    ('orillan_breath', lambda c: (g_wind(c, (230, 250, 255, 255)), g_flake(c))), ('water_whip', g_wave), ('healing_stream', lambda c: (g_drop(c), g_plus(c, (200, 255, 200, 255)))),
    ('drown', g_drop), ('mist', lambda c: g_wind(c, (220, 230, 240, 255))), ('tidal_wave', lambda c: (g_wave(c), mini(g_drop)(c))),
    ('earth_spike', lambda c: c.poly([(8, 27), (16, 4), (24, 27)], (230, 210, 170, 255))), ('stone_skin', lambda c: g_shield(c, (200, 180, 150, 255))),
    ('entangle', lambda c: (g_leaf(c), g_web(c, (150, 220, 110, 255)))), ('boulder', g_rock), ('quake', lambda c: (g_rock(c), c.line(4, 28, 28, 28, W))),
    ('lightning', g_bolt), ('gust', g_wind), ('tailwind', lambda c: (g_boot(c), g_wind(c))), ('storm', lambda c: (g_wind(c), g_bolt(c))), ('cyclone', g_swirl),
    # preparaty rzucane
    ('throw_fire', lambda c: (g_flask(c, (255, 140, 40, 255)), g_flame(c))), ('throw_flash', lambda c: g_burst(c, (255, 255, 200, 255))), ('throw_paralyze', lambda c: g_flask(c, (160, 220, 160, 255))),
    ('throw_elemental_core', lambda c: (g_burst(c, hx('#d8954c')),
        c.poly([(10, 16), (14, 9), (20, 10), (23, 16), (17, 23), (13, 21)], hx('#4daebc')),
        c.poly([(14, 9), (20, 10), (16, 16), (10, 16)], hx('#b4e6da')),
        c.line(16, 16, 20, 13, hx('#294b66')), c.line(16, 16, 17, 23, hx('#294b66')))),
    ('throw_capsule', lambda c: (g_flask(c, (180, 200, 120, 255)), mini(g_bolt)(c))), ('throw_acid', lambda c: (g_flask(c, (210, 230, 70, 255)), mini(lambda t: g_burst(t, (200, 250, 90, 255)))(c))), ('throw_sleep', lambda c: g_flask(c, (140, 140, 240, 255))),
    ('throw_foam', lambda c: g_flask(c, (240, 240, 220, 255))), ('throw_illusion', lambda c: g_flask(c, (210, 140, 240, 255))), ('throw_dragonfire', lambda c: (g_flame(c, (255, 120, 40, 255)),)),
    ('throw_poison_gas', lambda c: g_spore(c, (150, 220, 100, 255))), ('throw_holy', lambda c: g_drop(c, (255, 250, 220, 255))), ('throw_knife_item', lambda c: (g_dagger(c), mini(g_dagger)(c))),
    ('throw_rust', lambda c: g_flask(c, (190, 100, 50, 255))), ('throw_corrode', lambda c: (g_flask(c, (150, 200, 40, 255)), mini(lambda t: g_drop(t, (180, 240, 60, 255)))(c))),
    ('throw_dragon_acid', lambda c: (g_flask(c, (200, 250, 80, 255)), mini(lambda t: g_flame(t, (180, 240, 60, 255)))(c))),
    # istoty
    ('m_howl', lambda c: (g_moon(c), mini(g_wave, 14, 14)(c))), ('m_charge', lambda c: (g_horn(c), g_speedlines(c))), ('m_web', g_web),
    ('m_acid_spit', lambda c: g_drop(c, (180, 240, 60, 255))), ('m_scald', lambda c: g_drop(c, (255, 220, 160, 255))), ('m_sandstorm', lambda c: g_swirl(c, (240, 210, 150, 255))),
    ('m_spores', g_spore), ('m_death_bolt', g_skull), ('m_drain_life', lambda c: (g_heart(c, (160, 60, 200, 255)),)),
    ('kainer_drain', lambda c: (g_heart(c, (160, 60, 200, 255)), g_ring(c, (110, 40, 150, 255)))),
    ('m_frost_breath', lambda c: (g_flake(c), g_speedlines(c, (230, 250, 255, 255)))), ('m_fire_breath', lambda c: (g_flame(c), g_speedlines(c, (255, 200, 120, 255)))),
    ('m_acid_breath', lambda c: (g_drop(c, (190, 250, 75, 255)), g_speedlines(c, (150, 220, 70, 255)))),
    ('m_poison_mist', lambda c: (g_wind(c, (154, 188, 70, 255)), mini(lambda t: g_spore(t, (225, 240, 105, 255)), 14, 12)(c))),
    ('m_storm_breath', lambda c: (g_wind(c, (180, 135, 245, 255)), g_bolt(c, (235, 209, 255, 255)))),
    ('m_ice_breath', lambda c: (g_wind(c, (145, 195, 235, 255)), mini(g_flake, 10, 2)(c), mini(g_flake, 16, 15)(c))),
    ('m_wing_buffet', lambda c: (g_bird(c, (197, 167, 143, 255)), mini(g_wind, 7, 14)(c))),
    ('m_vulture_screech', lambda c: (g_bird(c, (96, 84, 80, 255)), mini(lambda t: g_wave(t, (255, 150, 90, 255)), 14, 14)(c))),
    ('m_dragon_roar', lambda c: (g_horn(c, (215, 160, 100, 255)), mini(lambda t: g_wave(t, (255, 196, 115, 255)), 14, 7)(c))),
    ('m_cavitation', lambda c: (g_burst(c, (145, 211, 235, 255)), mini(g_swirl, 7, 7)(c))),
    ('m_tide_slam', lambda c: (g_wave(c, (123, 206, 247, 255)), mini(lambda t: g_burst(t, (228, 255, 250, 255)), 15, 14)(c))),
    ('m_tail_sweep', lambda c: (g_swirl(c, (200, 160, 110, 255)), g_speedlines(c))), ('m_stomp', g_boot), ('m_gaze', lambda c: (g_eye(c, (160, 230, 210, 255)), mini(g_drop)(c))),
    ('m_paralyze_bite', lambda c: (g_claws(c, (200, 240, 160, 255)), mini(g_bolt)(c))), ('m_thought_steal', lambda c: (g_brain(c), mini(g_hand)(c))),
    ('m_shell', lambda c: (g_rock(c, (170, 150, 120, 255)), mini(g_shield)(c))), ('m_regrow', lambda c: (g_leaf(c), mini(g_plus)(c))),
    ('m_root_grasp', lambda c: g_web(c, (180, 140, 90, 255))), ('m_bleed_claws', lambda c: (g_claws(c), mini(lambda t: g_drop(t, (220, 50, 50, 255)))(c))),
    ('m_vine_pull', lambda c: (g_leaf(c), g_claws(c, hx('#bdd276')))),
    ('m_lightning', lambda c: (g_bolt(c), g_burst(c, (255, 250, 170, 255)))), ('m_water_burst', lambda c: (g_burst(c, (150, 200, 255, 255)), mini(g_drop)(c))),
    ('m_earth_burst', lambda c: (g_rock(c), g_speedlines(c))), ('m_poison_spit', lambda c: (g_drop(c, (120, 200, 80, 255)), mini(g_skull)(c))),
    ('m_soul_devour', lambda c: (g_skull(c, (200, 180, 240, 255)), g_swirl(c, (160, 120, 220, 255)))), ('m_storm_blade', lambda c: (g_sword(c, (200, 220, 255, 255)), mini(g_bolt)(c))),
    ('m_thunder_lunge', lambda c: (g_speedlines(c, (85, 155, 225, 255)), g_bolt(c, (175, 230, 255, 255)), mini(g_claws, 13, 14)(c))),
    ('m_blood_suck', lambda c: (g_drop(c, (200, 40, 40, 255)), mini(g_heart)(c))), ('m_terror', lambda c: (g_mask(c, (130, 40, 40, 255)), g_burst(c, (255, 90, 90, 255)))),
    ('m_magma_burst', lambda c: (g_rock(c, (200, 80, 40, 255)), mini(g_flame)(c))),
    ('m_powder_charge', lambda c: (c.ellipse(14, 19, 8, 8, hx('#575159')), c.ellipse(12, 17, 4, 4, hx('#88808b')), c.line(18, 13, 22, 7, hx('#c6a575')), c.line(20, 7, 25, 7, hx('#eac05e')), c.line(23, 4, 23, 10, hx('#ffc873')))),
    ('m_arc_line', lambda c: (g_rune(c, (140, 200, 255, 255)), mini(g_bolt)(c))),
    ('m_hurl_rock', lambda c: (g_rock(c, (165, 170, 120, 255)), mini(g_fist)(c), g_speedlines(c, (220, 220, 200, 255)))),
    ('m_hurl_log', lambda c: (c.thick(7, 23, 24, 10, hx('#6b4f34'), 5), c.line(8, 21, 23, 9, hx('#8c6a46')), c.ellipse(25, 9, 2.5, 3, hx('#c9a36f')),
                              c.line(7, 23, 4, 19, hx('#4a3626')), c.line(7, 23, 3, 26, hx('#4a3626')), c.line(8, 24, 6, 28, hx('#4a3626')),
                              c.ellipse(15, 13, 2.5, 2, hx('#5f8a3a')), g_speedlines(c, (230, 220, 200, 255)))),
    # część 28: nowe zdolności profesji
    ('poison_cloud', lambda c: (g_spore(c, (130, 210, 90, 255)), mini(g_skull, 0, 0)(c))), ('acid_coating', lambda c: (g_sword(c, (200, 230, 80, 255)), mini(lambda t: g_drop(t, (200, 240, 60, 255)))(c))),
    ('master_distiller', lambda c: (g_flask(c, (240, 140, 200, 255)), mini(g_star)(c))),
    ('hamstring', lambda c: (g_dagger(c), mini(g_boot)(c))), ('smoke_screen', lambda c: (g_swirl(c, (170, 170, 180, 255)), mini(g_mask, 0, 0)(c))),
    ('sticky_fingers', lambda c: (g_hand(c), mini(g_coin)(c))),
    ('ward_circle', lambda c: (g_ring(c, (255, 220, 120, 255)), mini(g_sun, 0, 0)(c), mini(g_skull)(c))),
    ('heated_iron', lambda c: (g_hammer(c, (255, 150, 90, 255)), mini(g_flame)(c))),
    ('relentless', lambda c: (g_heart(c, (200, 40, 40, 255)), mini(g_sword)(c))), ('heart_shot', lambda c: (g_arrow(c, 1, (255, 120, 120, 255)), mini(g_heart, 0, 0)(c))),
    ('veteran', lambda c: (g_shield(c, (190, 175, 150, 255)), mini(g_star)(c))),
    # część 73: talenty z poziomów 13–16
    ('counterattack', lambda c: (g_shield(c, (175, 180, 195, 255)), mini(g_sword, 14, 10)(c), mini(g_speedlines, 0, 12)(c))),
    ('piercing_shot', lambda c: (g_arrow(c, 1, (235, 235, 245, 255)), mini(lambda t: g_ring(t, (255, 90, 80, 255)), 0, 0)(c), mini(lambda t: g_ring(t, (255, 90, 80, 255)), 14, 14)(c))),
    ('divine_wrath', lambda c: (g_burst(c, (255, 225, 140, 255)), g_sun(c, (255, 245, 200, 255)), mini(g_skull, 0, 16)(c))),
    ('cluster_bomb', lambda c: (g_burst(c, (255, 170, 70, 255)), c.ellipse(16, 17, 6, 6, hx('#575159')), c.ellipse(15, 15, 2, 2, hx('#88808b')), c.line(18, 12, 21, 7, hx('#c6a575')), c.px(22, 6, hx('#ffc873')),
        c.ellipse(6, 8, 3, 3, hx('#575159')), c.ellipse(26, 9, 3, 3, hx('#575159')), c.ellipse(24, 26, 3, 3, hx('#575159')), c.ellipse(7, 25, 3, 3, hx('#575159')))),
    ('rune_infusion', lambda c: (g_rune(c, (150, 190, 255, 255)), mini(g_star)(c), mini(g_hammer, 0, 16)(c))),
    ('blade_dance', lambda c: (g_swirl(c, (200, 215, 255, 255)), g_dagger(c))),
    ('m_ember_feathers', lambda c: (g_feather(c, (255, 120, 60, 255)), mini(g_flame)(c))), ('m_flame_ring', lambda c: (g_ring(c, (255, 110, 40, 255)), mini(g_feather, 0, 0)(c))),
    ('m_tribal_brew', lambda c: (g_flask(c, (190, 60, 50, 255)), mini(g_plus)(c))), ('m_frost_claw', lambda c: (g_claws(c, (210, 245, 255, 255)), mini(g_flake)(c))),
    ('m_pheromone_brew', lambda c: (g_flask(c, (200, 160, 230, 255)), mini(g_web, 0, 0)(c))),
    # część 79: przeciwnicy Amfiteatru
    ('m_bear_roar', lambda c: (g_lips(c, (175, 105, 85, 255)), g_burst(c, (235, 190, 130, 255)), mini(g_claws, 0, 16)(c))),
    ('m_steel_whirl', lambda c: (g_swirl(c, (215, 222, 235, 255)), mini(g_sword, 8, 8)(c), mini(g_drop, 0, 16)(c))),
    ('m_crippling_shot', lambda c: (g_arrow(c, 1, (235, 225, 200, 255)), mini(g_boot, 0, 16)(c))),
]


def ability_icon(ab):
    c = Canvas(32, 32)
    col = ELEM.get(ab.get('element')) or KIND.get(ab.get('kind'), '#4a4a5a')
    frame(c, col)
    g = Canvas(32, 32)
    fn = dict(GLYPH_RULES).get(ab['id'])
    if fn is None:
        raise KeyError('Brak znaku ikony dla zdolności ' + ab['id'] + ' – dopisz go do GLYPH_RULES (każda zdolność ma własną grafikę).')
    fn(g)
    g.outline(col=(20, 14, 12, 255))
    c.paste(g, 0, 0)
    if ab.get('passive'):
        c.rect(24, 24, 29, 29, (40, 40, 40, 255)); c.rect(25, 25, 28, 28, (200, 190, 150, 255))
    return c


# ------------------------------------------------------------------ fx
def fx_all():
    out = {}
    def mk(name, fn, w=16, h=16):
        c = Canvas(w, h); fn(c); out[name] = c
    mk('arrow', lambda c: (c.hline(1, 12, 8, (200, 170, 120, 255)), c.poly([(12, 6), (15, 8), (12, 10)], (210, 215, 225, 255)), c.line(1, 6, 3, 8, (230, 230, 220, 255)), c.line(1, 10, 3, 8, (230, 230, 220, 255))))
    mk('bolt', lambda c: (c.thick(2, 8, 12, 8, (150, 110, 70, 255), 2), c.poly([(12, 6), (15, 8), (12, 10)], (210, 215, 225, 255))))
    mk('bullet', lambda c: (c.hline(2, 10, 8, hx('#dca853', 180)), c.rect(10, 7, 12, 9, hx('#a69d8f')), c.px(13, 8, hx('#f3dca9'))))
    mk('knife', lambda c: (c.hline(5, 13, 8, (220, 225, 235, 255)), c.hline(5, 12, 9, (160, 165, 175, 255)), c.rect(1, 7, 4, 9, (110, 80, 50, 255))))
    def vine(c):
        c.thick(1, 11, 6, 7, hx('#496637'), 3)
        c.thick(6, 7, 13, 8, hx('#83a251'), 3)
        c.line(4, 8, 3, 5, hx('#bdc777'))
        c.line(8, 8, 8, 12, hx('#a1b757'))
        c.line(11, 7, 12, 4, hx('#c1ca79'))
    mk('vine', vine)
    def log(c):   # wyrwany pień z korzeniami (Rzut pniem prastarego trolla)
        c.thick(3, 9, 12, 7, hx('#5f4630'), 4)
        c.line(4, 8, 11, 6, hx('#7d6043'))
        c.line(5, 10, 12, 8, hx('#3f2e20'))
        c.ellipse(13, 7, 1.6, 2.2, hx('#b89466'))
        c.px(13, 7, hx('#7d6043'))
        for x0, y0, x1, y1 in ((3, 9, 1, 6), (3, 9, 0, 11), (4, 10, 2, 13)):
            c.line(x0, y0, x1, y1, hx('#4a3626'))
        c.ellipse(8, 5, 1.6, 1.2, hx('#5f7a38')); c.px(10, 5, hx('#7d9a48'))
    mk('log', log)
    for nm, colr in (('orb', (255, 255, 255, 255)), ('fire', (255, 140, 40, 255)), ('ice', (200, 240, 255, 255)), ('water', (80, 160, 255, 255)), ('rock', (160, 130, 90, 255)),
                     ('air', (240, 240, 200, 255)), ('lightning', (255, 250, 160, 255)), ('death', (160, 80, 255, 255)), ('holy', (255, 240, 170, 255)), ('acid', (170, 240, 60, 255)),
                     ('foam', (240, 240, 230, 255)), ('web', (230, 230, 230, 255)), ('flask', (200, 120, 60, 255))):
        def f(c, colr=colr, nm=nm):
            if nm == 'flask':
                c.ellipse(8, 9, 4, 4, colr); c.rect(7, 2, 9, 5, (220, 230, 240, 255)); return
            if nm == 'rock':
                c.blob(8, 8, 5, 4.5, ramp(colr, 4, 0.35)); return
            if nm == 'web':
                g_web_small(c); return
            for r in range(7, 0, -1):
                c.ellipse(8, 8, r, r, mix(colr, (255, 255, 255, 255), (7 - r) / 8)[:3] + (int(60 + (7 - r) * 28),))
        mk(nm, f)
    return out


def g_web_small(c):
    for a in range(8):
        ang = a * math.pi / 4
        c.line(8, 8, 8 + math.cos(ang) * 7, 8 + math.sin(ang) * 7, (230, 230, 230, 220))
    for a in range(24):
        ang = a / 24 * math.tau
        c.px(8 + math.cos(ang) * 4, 8 + math.sin(ang) * 4, (230, 230, 230, 220))


# ------------------------------------------------------------------ UI
def ui_all():
    out = {}
    def panel(name, base, border, size=48, alpha=240):
        c = Canvas(size, size)
        b = hx(base); bd = hx(border)
        n = periodic_noise(size, size, 6, R(name), 2)
        for y in range(size):
            for x in range(size):
                v = n[y, x] * 0.08 - 0.04
                c.px(x, y, hsv_shift(b, 0, 0, v)[:3] + (alpha,))
        for i, k in enumerate((0.45, 1.0, 1.25, 0.8)):
            col = mul(bd, k)
            c.hline(i, size - 1 - i, i, col); c.hline(i, size - 1 - i, size - 1 - i, mul(col, 0.8))
            c.vline(i, i, size - 1 - i, col); c.vline(size - 1 - i, i, size - 1 - i, mul(col, 0.8))
        # narożniki-nity
        for (x, y) in ((5, 5), (size - 6, 5), (5, size - 6), (size - 6, size - 6)):
            c.rect(x - 1, y - 1, x + 1, y + 1, mul(bd, 1.4)); c.px(x - 1, y - 1, (255, 240, 200, 255))
        out[name] = c
    panel('panel', '#211c17', '#7a6240')
    panel('panel_dark', '#110e0c', '#5a4a34', alpha=235)
    def button(name, base, border):
        c = Canvas(32, 32)
        b = hx(base)
        for y in range(32):
            t = y / 31
            for x in range(32):
                c.px(x, y, hsv_shift(b, 0, 0, 0.08 - t * 0.16))
        bd = hx(border)
        c.hline(0, 31, 0, mul(bd, 1.3)); c.hline(0, 31, 31, mul(bd, 0.5)); c.vline(0, 0, 31, mul(bd, 1.1)); c.vline(31, 0, 31, mul(bd, 0.6))
        c.hline(1, 30, 1, mul(b, 1.35)); c.hline(1, 30, 30, mul(b, 0.7))
        out[name] = c
    button('button', '#4a3820', '#a08050')
    button('button_hover', '#6a5028', '#d0a860')
    button('button_active', '#2e2214', '#806040')
    button('button_sel', '#7a5418', '#f0c060')
    s = Canvas(16, 16)
    for y in range(16):
        for x in range(16):
            s.px(x, y, (34, 28, 23, 255))
    s.hline(0, 15, 0, (14, 11, 9, 255)); s.vline(0, 0, 15, (14, 11, 9, 255)); s.hline(0, 15, 15, (80, 66, 48, 255)); s.vline(15, 0, 15, (80, 66, 48, 255))
    out['slot'] = s
    cur = Canvas(32, 32)
    for i in range(32):
        a = 255
        if (i // 4) % 2 == 0:
            for (x, y) in ((i, 0), (i, 31), (0, i), (31, i)):
                cur.px(x, y, (255, 230, 140, 220))
    for (x, y) in ((0, 0), (31, 0), (0, 31), (31, 31)):
        cur.rect(min(x, 28), min(y, 28), min(x, 28) + 3, min(y, 28) + 3, (255, 240, 170, 255))
    out['cursor'] = cur
    return out


# ------------------------------------------------------------------ mapa świata
def node_icon(kind):
    """Znaczek miejsca na mapie świata: okrągła plakietka w barwie rodzaju z ciemnym, czytelnym symbolem."""
    c = Canvas(32, 32)
    ink = (44, 30, 22, 255); light = (244, 236, 218, 255)
    fills = {'capital': (236, 190, 72), 'city': (230, 212, 172), 'town': (230, 212, 172), 'fort': (196, 192, 186),
             'village': (222, 200, 150), 'port': (140, 190, 225), 'ruin': (178, 172, 160), 'camp': (228, 168, 92),
             'pass': (206, 216, 228), 'special': (186, 150, 236), 'dungeon': (112, 100, 96), 'wild': (142, 186, 112)}
    fill = fills[kind] + (255,)
    dark = tuple(int(v * 0.62) for v in fills[kind]) + (255,)
    r = {'capital': 14, 'city': 13}.get(kind, 12)
    c.ellipse(16, 16, r, r, dark); c.ellipse(16, 16, r - 1.6, r - 1.6, fill)
    c.ellipse(14, 13.5, r - 6, r - 7, tuple(min(255, v + 14) for v in fills[kind]) + (255,))   # delikatny blask
    if kind == 'capital':      # korona
        c.poly([(9, 21), (9, 10), (12.5, 15), (16, 8), (19.5, 15), (23, 10), (23, 21)], ink)
        c.rect(9, 20, 23, 23, ink)
        for x in (12, 16, 20): c.px(x, 21, (236, 190, 72, 255))
    elif kind == 'city':       # zamek z trzema wieżami
        c.rect(8, 12, 11, 23, ink); c.rect(21, 12, 24, 23, ink); c.rect(12, 15, 20, 23, ink)
        for x in (8, 10, 21, 23): c.rect(x, 10, x, 11, ink)
        for x in (13, 15, 17, 19): c.rect(x, 13, x, 14, ink)
        c.rect(15, 18, 17, 23, fill); c.px(9, 15, fill); c.px(22, 15, fill)
    elif kind == 'town':       # dom z wieżą
        c.rect(9, 17, 18, 23, ink); c.poly([(8, 17), (13.5, 11), (19, 17)], ink)
        c.rect(19, 13, 23, 23, ink); c.poly([(18.5, 13), (21, 8), (23.5, 13)], ink)
        c.rect(12, 20, 14, 23, fill); c.px(21, 16, fill)
    elif kind == 'fort':       # wieża obronna
        c.rect(10, 13, 22, 23, ink)
        for x in (10, 13, 16, 19, 22): c.rect(x, 10, x, 12, ink)
        c.rect(15, 19, 17, 23, fill); c.rect(15, 15, 16, 16, fill)
    elif kind == 'village':    # chata
        c.rect(10, 17, 22, 23, ink); c.poly([(8, 17), (16, 9), (24, 17)], ink)
        c.rect(15, 19, 17, 23, fill); c.rect(19, 19, 20, 20, fill)
    elif kind == 'port':       # kotwica
        c.ellipse(16, 9.5, 2.4, 2.4, ink); c.ellipse(16, 9.5, 1, 1, fill)
        c.vline(16, 12, 22, ink); c.vline(15, 12, 22, ink); c.hline(12, 19, 14, ink); c.hline(12, 19, 15, ink)
        c.thick(9, 17, 15, 23, ink, 2); c.thick(23, 17, 16, 23, ink, 2); c.rect(8, 15, 9, 18, ink); c.rect(23, 15, 24, 18, ink)
    elif kind == 'ruin':       # łuk z odłamaną kolumną
        c.rect(8, 23, 24, 24, ink)
        c.rect(8, 13, 11, 22, ink); c.rect(8, 11, 9, 12, ink)                      # wysoka kolumna ze szczerbą
        c.rect(13, 18, 16, 22, ink); c.poly([(13, 18), (16, 18), (14.5, 16)], ink)  # niska
        c.rect(19, 15, 22, 22, ink); c.rect(21, 12, 22, 14, ink); c.px(10, 16, fill); c.px(20, 19, fill)
    elif kind == 'camp':       # namiot
        c.poly([(7, 23), (16, 9), (25, 23)], ink); c.poly([(16, 14), (12.5, 23), (19.5, 23)], fill)
        c.hline(6, 26, 23, ink)
    elif kind == 'pass':       # góry z przełomem
        c.poly([(6, 23), (12, 11), (16, 18), (20, 12), (26, 23)], ink)
        c.poly([(12, 11), (14.5, 15.5), (9.5, 15.5)], light); c.poly([(20, 12), (22.5, 16), (17.5, 16)], light)
    elif kind == 'special':    # gwiazda mocy
        c.poly([(16, 6), (18.2, 13.8), (26, 16), (18.2, 18.2), (16, 26), (13.8, 18.2), (6, 16), (13.8, 13.8)], ink)
        c.ellipse(16, 16, 2, 2, light)
    elif kind == 'dungeon':    # wejście do podziemi
        c.ellipse(16, 15, 7, 7, light); c.rect(9, 15, 23, 24, light)
        c.ellipse(16, 16.5, 3.8, 4.6, ink); c.rect(12, 16, 20, 24, ink)
    else:                      # dzicz – drzewo
        g = (52, 98, 44, 255)
        c.ellipse(16, 12, 7, 6, g); c.ellipse(11.5, 16, 4.5, 4, g); c.ellipse(20.5, 16, 4.5, 4, g)
        c.rect(15, 19, 17, 24, (92, 62, 36, 255))
    c.outline(col=(20, 14, 10, 255))
    return c


def g_skull_small(c, x, y):
    c.ellipse(x, y, 4, 4, (230, 225, 210, 255)); c.px(x - 2, y, (20, 14, 14, 255)); c.px(x + 1, y, (20, 14, 14, 255)); c.rect(x - 2, y + 3, x + 1, y + 5, (230, 225, 210, 255))


def marker(dest=False):
    c = Canvas(32, 32)
    if dest:
        c.poly([(16, 30), (8, 14), (24, 14)], (220, 50, 40, 255)); c.ellipse(16, 12, 8, 8, (220, 50, 40, 255)); c.ellipse(16, 12, 3, 3, (255, 240, 220, 255))
    else:
        c.shadow(16, 28, 7, 2, 90)
        c.blob(16, 16, 8, 8, ramp((240, 200, 80, 255), 5, 0.4))
        c.poly([(16, 8), (19, 16), (16, 14), (13, 16)], (120, 30, 20, 255))
    c.outline(col=(20, 14, 10, 255))
    return c


def world_map(src, out_dir, width=2880):
    im = Image.open(src).convert('RGB')
    w = width
    h = int(round(im.height * w / im.width))
    im = im.resize((w, h), Image.LANCZOS)
    # lekko pergaminowy, wysycony
    im = ImageEnhance.Color(im).enhance(1.05)
    os.makedirs(out_dir, exist_ok=True)
    im.save(os.path.join(out_dir, 'WorldMap.jpg'), quality=90)
    return im.size


def build(abilities):
    n = 0
    for ab in abilities:
        ability_icon(ab).save('icons', ab.get('icon') or 'ab_' + ab['id']); n += 1
    for k, c in fx_all().items():
        c.save('fx', k); n += 1
    for k, c in ui_all().items():
        c.save('ui', k); n += 1
    for k in ('capital', 'city', 'town', 'fort', 'village', 'port', 'ruin', 'camp', 'pass', 'special', 'dungeon', 'wild'):
        node_icon(k).save('world', 'node_' + k); n += 1
    marker().save('world', 'marker_player'); marker(True).save('world', 'marker_dest'); n += 2
    return n
