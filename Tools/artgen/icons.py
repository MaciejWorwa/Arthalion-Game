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


GLYPH_RULES = [
    ('power_strike', lambda c: (g_sword(c), g_burst(c, (255, 220, 120, 255)))), ('shield_bash', g_shield), ('charge', g_boot), ('battle_cry', lambda c: g_wave(c, W)),
    ('defensive_stance', g_stance), ('whirlwind', lambda c: (g_swirl(c), g_sword(c))), ('second_wind', lambda c: (g_heart(c), g_wind(c))), ('executioner', g_skull),
    ('iron_skin', lambda c: g_shield(c, (180, 185, 195, 255))), ('weapon_master', g_two_swords), ('aimed_shot', lambda c: (g_arrow(c), g_ring(c, (255, 80, 80, 255)))),
    ('double_shot', lambda c: g_arrow(c, 2)), ('pinning_shot', lambda c: (g_arrow(c), c.hline(4, 28, 27, W))), ('poison_arrow', lambda c: g_arrow(c, 1, (150, 240, 100, 255))),
    ('hunters_mark', lambda c: (g_eye(c), g_ring(c, (255, 80, 80, 255)))), ('volley', lambda c: g_arrow(c, 3)), ('camouflage', g_leaf), ('trailblazer', g_boot),
    ('skinner', g_dagger), ('eagle_eye', g_eye), ('prayer_heal', g_plus), ('exorcism', lambda c: (g_sun(c), g_skull(c, (60, 40, 60, 255)))), ('sanctify', g_sun),
    ('divine_light', g_sun), ('devotion', lambda c: g_heart(c, (255, 230, 150, 255))), ('wild_surge', g_burst), ('elemental_ward', lambda c: g_ring(c, (200, 160, 255, 255))),
    ('strain_mastery', g_brain), ('focus_mind', g_eye), ('shadow_caster', g_mask), ('acid_flask', lambda c: g_flask(c, (180, 240, 60, 255))), ('long_throw', g_arrow),
    ('potent_brews', g_flask), ('venom_tolerance', lambda c: g_flask(c, (120, 200, 80, 255))), ('field_medic', g_plus), ('herb_sense', g_leaf), ('backstab', g_dagger),
    ('throw_knife', lambda c: (g_dagger(c), g_wind(c))), ('vanish', g_mask), ('poisoned_blade', lambda c: g_dagger(c, (150, 240, 100, 255))), ('dirty_trick', g_fist),
    ('evasion_master', g_boot), ('haggler', g_coin), ('tough', g_heart), ('quick_learner', g_book), ('survivalist', g_leaf), ('herbal_lore', g_leaf),
    ('iron_will', g_brain), ('mule', lambda c: c.rect(8, 10, 24, 26, (200, 160, 110, 255))), ('keen_eye', g_eye), ('silver_tongue', g_coin), ('mountain_born', g_mountain),
    ('fire_bolt', g_flame), ('searing_blade', lambda c: g_sword(c, (255, 180, 80, 255))), ('fire_ring', lambda c: g_ring(c, (255, 160, 60, 255))), ('conflagration', lambda c: (g_flame(c), g_burst(c, (255, 150, 60, 255)))),
    ('sun_wrath', g_sun), ('ice_shard', lambda c: c.poly([(6, 26), (24, 6), (27, 9), (9, 28)], (225, 248, 255, 255))), ('frost_armor', lambda c: g_shield(c, (210, 240, 255, 255))),
    ('frost_nova', lambda c: (g_flake(c), g_ring(c, (230, 250, 255, 255)))), ('blizzard', g_flake), ('orillan_breath', lambda c: (g_wind(c, (230, 250, 255, 255)), g_flake(c))),
    ('water_whip', g_wave), ('healing_stream', lambda c: (g_drop(c), g_plus(c, (200, 255, 200, 255)))), ('drown', g_drop), ('mist', lambda c: g_wind(c, (220, 230, 240, 255))),
    ('tidal_wave', g_wave), ('earth_spike', lambda c: c.poly([(8, 27), (16, 4), (24, 27)], (230, 210, 170, 255))), ('stone_skin', lambda c: g_shield(c, (200, 180, 150, 255))),
    ('entangle', lambda c: (g_leaf(c), g_web(c, (150, 220, 110, 255)))), ('boulder', g_rock), ('quake', lambda c: (g_rock(c), c.line(4, 28, 28, 28, W))),
    ('lightning', g_bolt), ('gust', g_wind), ('tailwind', lambda c: (g_boot(c), g_wind(c))), ('storm', lambda c: (g_wind(c), g_bolt(c))), ('cyclone', g_swirl),
    ('throw_fire', lambda c: (g_flask(c, (255, 140, 40, 255)), g_flame(c))), ('throw_flash', lambda c: g_burst(c, (255, 255, 200, 255))), ('throw_paralyze', lambda c: g_flask(c, (160, 220, 160, 255))),
    ('throw_capsule', lambda c: g_flask(c, (180, 200, 120, 255))), ('throw_acid', lambda c: g_flask(c, (180, 240, 60, 255))), ('throw_sleep', lambda c: g_flask(c, (140, 140, 240, 255))),
    ('throw_foam', lambda c: g_flask(c, (240, 240, 220, 255))), ('throw_illusion', lambda c: g_flask(c, (210, 140, 240, 255))), ('throw_dragonfire', lambda c: (g_flame(c, (255, 120, 40, 255)),)),
    ('throw_poison_gas', lambda c: g_spore(c, (150, 220, 100, 255))), ('throw_holy', lambda c: g_drop(c, (255, 250, 220, 255))), ('throw_knife_item', g_dagger),
    ('m_howl', g_wave), ('m_charge', g_horn), ('m_web', g_web), ('m_acid_spit', lambda c: g_drop(c, (180, 240, 60, 255))), ('m_scald', lambda c: g_drop(c, (255, 220, 160, 255))),
    ('m_sandstorm', lambda c: g_swirl(c, (240, 210, 150, 255))), ('m_spores', g_spore), ('m_death_bolt', g_skull), ('m_drain_life', lambda c: (g_heart(c, (160, 60, 200, 255)),)),
    ('m_frost_breath', g_flake), ('m_fire_breath', g_flame), ('m_tail_sweep', g_swirl), ('m_stomp', g_boot), ('m_gaze', g_eye), ('m_paralyze_bite', g_claws),
    ('m_thought_steal', g_brain), ('m_shell', g_shield), ('m_regrow', g_leaf), ('m_root_grasp', lambda c: g_web(c, (180, 140, 90, 255))), ('m_bleed_claws', g_claws),
    ('m_lightning', g_bolt), ('m_water_burst', g_wave), ('m_earth_burst', g_rock),
]


def ability_icon(ab):
    c = Canvas(32, 32)
    col = ELEM.get(ab.get('element')) or KIND.get(ab.get('kind'), '#4a4a5a')
    frame(c, col)
    g = Canvas(32, 32)
    fn = dict(GLYPH_RULES).get(ab['id'])
    if fn:
        fn(g)
    else:
        g_burst(g)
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
    mk('knife', lambda c: (c.hline(5, 13, 8, (220, 225, 235, 255)), c.hline(5, 12, 9, (160, 165, 175, 255)), c.rect(1, 7, 4, 9, (110, 80, 50, 255))))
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
    c = Canvas(32, 32)
    stone = (150, 140, 128, 255); roof = (150, 60, 45, 255); wood = (120, 84, 50, 255)
    if kind in ('capital', 'city', 'town', 'fort'):
        sz = {'capital': 12, 'city': 10, 'town': 8, 'fort': 9}[kind]
        p = ramp(stone, 5, 0.35)
        c.rect(16 - sz, 30 - sz, 16 + sz, 29, p[2]); c.hline(16 - sz, 16 + sz, 30 - sz, p[4])
        for x in range(16 - sz, 16 + sz + 1, 3):
            c.px(x, 29 - sz, p[3])
        c.rect(16 - 3, 30 - sz - 8, 16 + 3, 30 - sz, p[3]); c.poly([(12, 22 - sz), (16, 16 - sz), (20, 22 - sz)], roof)
        if kind != 'town':
            for x in (16 - sz, 16 + sz - 3):
                c.rect(x, 26 - sz, x + 3, 29 - sz + 2, p[3]); c.poly([(x - 1, 26 - sz), (x + 1.5, 22 - sz), (x + 4, 26 - sz)], roof)
        c.rect(15, 25, 17, 29, (40, 30, 26, 255))
        if kind == 'capital':
            c.vline(16, 2, 8, (90, 70, 50, 255)); c.rect(17, 2, 21, 5, (200, 40, 40, 255))
    elif kind in ('village', 'port'):
        for (x, y) in ((10, 22), (20, 20), (15, 27)):
            c.rect(x - 4, y - 3, x + 4, y + 3, (190, 170, 130, 255)); c.poly([(x - 5, y - 3), (x, y - 8), (x + 5, y - 3)], roof)
            c.rect(x - 1, y, x, y + 3, (60, 40, 30, 255))
        if kind == 'port':
            c.vline(26, 8, 22, wood); c.poly([(26, 9), (31, 16), (26, 18)], (230, 225, 210, 255)); c.rect(21, 22, 30, 24, wood)
    elif kind == 'ruin':
        p = ramp(stone, 5, 0.35)
        for (x, h) in ((8, 14), (14, 9), (20, 16), (25, 7)):
            c.rect(x, 29 - h, x + 3, 29, p[2 + (x % 2)]); c.px(x, 29 - h, p[4])
        c.hline(5, 29, 29, p[1])
    elif kind == 'camp':
        c.poly([(5, 29), (13, 12), (21, 29)], (170, 150, 110, 255)); c.poly([(13, 12), (21, 29), (13, 29)], (140, 120, 85, 255))
        c.ellipse(25, 27, 3, 2, (255, 160, 40, 255)); c.px(25, 24, (255, 230, 140, 255))
    elif kind == 'pass':
        c.poly([(2, 29), (11, 9), (17, 20), (21, 13), (30, 29)], (130, 125, 120, 255)); c.poly([(11, 9), (14, 14), (8, 14)], (245, 245, 250, 255))
        c.line(10, 29, 19, 22, (200, 180, 130, 255))
    elif kind == 'special':
        c.blob(16, 18, 9, 9, ramp((150, 110, 220, 255), 5, 0.4)); c.ellipse(16, 18, 3, 3, (255, 255, 255, 255))
        for a in range(4):
            ang = a * math.pi / 2
            c.line(16 + math.cos(ang) * 10, 18 + math.sin(ang) * 10, 16 + math.cos(ang) * 14, 18 + math.sin(ang) * 14, (220, 200, 255, 255))
    elif kind == 'dungeon':
        c.blob(16, 22, 13, 9, ramp((110, 100, 92, 255), 5, 0.4)); c.ellipse(16, 25, 6, 5, (14, 10, 10, 255)); c.rect(10, 25, 22, 30, (14, 10, 10, 255))
        g_skull_small(c, 16, 12)
    else:  # wild
        c.blob(12, 20, 7, 7, ramp((60, 110, 50, 255), 5, 0.4)); c.blob(21, 17, 7, 8, ramp((50, 100, 45, 255), 5, 0.4)); c.rect(11, 26, 12, 29, wood); c.rect(20, 25, 21, 29, wood)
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
