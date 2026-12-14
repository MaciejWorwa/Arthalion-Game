# Arthalion – obiekty interaktywne (ołtarze, skrzynie, drzwi, rośliny, schody…).
import math
import numpy as np
from core import *
from divine_marks import golden_willow, ice_wings
import features as F
import story_props

TRAP_KINDS = ('spikes', 'darts', 'gas', 'fire', 'lightning', 'frost', 'acid', 'snare', 'rockfall', 'musket')
GODS = {'vinri': '#4aa3ff', 'tigarus': '#ff7a2a', 'pansus': '#c49a5a', 'buaan': '#e8e8a0', 'orillan': '#bfefff', 'kainer': '#9a5cff'}


def stone_block(c, x0, y0, x1, y1, base, top_h=4):
    pal = ramp(base, 5, 0.3)
    c.rect(x0, y0, x1, y0 + top_h, pal[4]); c.hline(x0, x1, y0, mix(pal[4], (255, 255, 255, 255), 0.2))
    c.rect(x0, y0 + top_h + 1, x1, y1, pal[2])
    c.vline(x1, y0 + top_h + 1, y1, pal[1]); c.vline(x0, y0 + top_h + 1, y1, pal[3])
    c.hline(x0, x1, y1, pal[0])
    return pal


def glyph(c, god, cx, cy, col):
    """Symbole bogów wg wiki: Vinri – krąg z kroplą, Tigarus – płonące oko, Pansus – Złota Wierzba, Buaan – tornado, Orillan – lodowe skrzydła."""
    if god == 'vinri':
        for a in range(16):
            ang = a / 16 * math.tau
            c.px(cx + math.cos(ang) * 4, cy + math.sin(ang) * 4, col)
        c.px(cx, cy - 2, col); c.px(cx - 1, cy, col); c.px(cx, cy, col); c.px(cx + 1, cy, col); c.px(cx, cy + 1, col); c.px(cx, cy - 1, col)
    elif god == 'tigarus':
        c.ellipse(cx, cy + 1, 4, 2, col); c.px(cx, cy + 1, (40, 20, 10, 255))
        for dx in (-2, 0, 2):
            c.px(cx + dx, cy - 2, col); c.px(cx + dx // 2, cy - 3, col)
        c.px(cx, cy - 4, col)
    elif god == 'pansus':
        golden_willow(c, cx, cy, 0.5, col)
    elif god == 'buaan':
        for i, w in enumerate((4, 3, 2, 1)):
            c.hline(cx - w + (i % 2), cx + w + (i % 2), cy - 3 + i * 2, col)
    elif god == 'orillan':
        ice_wings(c, cx, cy, 0.5, col)
    elif god == 'kainer':
        c.ellipse(cx, cy - 1, 3, 3, col); c.px(cx - 1, cy - 1, (20, 10, 20, 255)); c.px(cx + 1, cy - 1, (20, 10, 20, 255)); c.hline(cx - 1, cx + 1, cy + 3, col)


def altar(god):
    col = hx(GODS[god])
    c = Canvas(32, 48)
    c.shadow(16, 44, 13, 3, 80)
    if god == 'kainer':
        base = (40, 34, 40, 255)
        pal = stone_block(c, 4, 26, 27, 44, base, 4)
        # kości i krew
        for x in range(6, 26, 4):
            c.px(x, 26, (220, 210, 190, 255)); c.px(x + 1, 25, (200, 190, 170, 255))
        c.rect(10, 30, 21, 31, (110, 20, 30, 255)); c.vline(14, 31, 36, (110, 20, 30, 255))
        c.poly([(8, 25), (16, 6), (24, 25)], (30, 26, 34, 255))
        c.poly([(11, 25), (16, 12), (17, 25)], (50, 44, 56, 255))
        glyph(c, 'kainer', 16, 20, col)
        c.ellipse(16, 4, 3, 2, (150, 90, 255, 160))
    else:
        base = {'vinri': (150, 160, 175, 255), 'tigarus': (140, 100, 90, 255), 'pansus': (150, 130, 100, 255), 'buaan': (190, 185, 170, 255), 'orillan': (190, 210, 225, 255)}[god]
        pal = stone_block(c, 5, 28, 26, 44, base, 4)
        # stela z symbolem
        sp = stone_block(c, 9, 8, 22, 28, mul(base, 1.08), 2)
        glyph(c, god, 15, 18, col)
        glyph(c, god, 16, 18, mul(col, 0.7))
        glyph(c, god, 15, 18, col)
        # dary
        if god == 'tigarus':
            for (x, y) in ((7, 27), (24, 27)):
                c.px(x, y - 1, (255, 220, 120, 255)); c.px(x, y - 2, (255, 160, 60, 255)); c.vline(x, y, y + 1, (230, 220, 190, 255))
        elif god == 'vinri':
            c.ellipse(16, 30, 5, 1.5, (80, 160, 230, 255)); c.hline(13, 15, 30, (180, 220, 255, 255))
        elif god == 'pansus':
            c.px(8, 27, (90, 140, 60, 255)); c.px(9, 26, (110, 160, 70, 255)); c.px(23, 27, (90, 140, 60, 255))
        elif god == 'buaan':
            c.line(7, 26, 10, 22, (240, 240, 240, 200)); c.line(25, 26, 22, 22, (240, 240, 240, 200))
        elif god == 'orillan':
            for x in (7, 24):
                c.vline(x, 22, 27, (220, 245, 255, 255)); c.vline(x + 1, 24, 27, (170, 210, 235, 255))
    c.outline(k=0.35)
    return c


def lectern():
    c = Canvas(32, 32)
    p = F.wood_pal('#6a4a2a')
    c.shadow(16, 28, 7, 2, 70)
    c.rect(14, 16, 18, 28, p[2]); c.vline(18, 16, 28, p[0]); c.rect(11, 27, 21, 28, p[1])
    c.poly([(7, 15), (25, 12), (26, 17), (8, 20)], p[3])
    c.poly([(9, 14), (16, 13), (16, 17), (9, 18)], (236, 226, 196, 255)); c.poly([(16, 13), (23, 12), (23, 16), (16, 17)], (220, 208, 176, 255))
    for y in (14, 15, 16):
        c.hline(10, 14, y, (120, 100, 80, 255)); c.hline(18, 22, y - 1, (120, 100, 80, 255))
    c.outline(k=0.4)
    return c


def campfire():
    c = Canvas(32, 32)
    rng = R('campfire')
    c.ellipse(16, 25, 9, 3, (60, 50, 45, 255))
    for a in range(8):
        ang = a / 8 * math.tau
        c.blob(16 + math.cos(ang) * 8, 25 + math.sin(ang) * 3, 2, 1.5, ramp((120, 115, 110, 255), 4, 0.35))
    log = ramp((110, 75, 45, 255), 4, 0.3)
    c.thick(10, 26, 22, 22, log[1], 2); c.thick(10, 22, 22, 26, log[2], 2)
    fire = [(255, 245, 190, 255), (255, 190, 60, 255), (240, 100, 20, 255), (170, 40, 10, 255)]
    for y in range(8, 25):
        for x in range(9, 24):
            d = abs(x - 16) / (6.5 - (24 - y) * 0.15) + (24 - y) / 17 + rng.uniform(-0.12, 0.12)
            if d < 1 and (24 - y) < 16:
                c.px(x, y, fire[0] if d < 0.3 else fire[1] if d < 0.6 else fire[2] if d < 0.85 else fire[3])
    c.outline(k=0.5)
    return c


def chest(open_=False):
    c = Canvas(32, 32)
    p = F.wood_pal('#7a4a22')
    iron = (90, 90, 96, 255); gold = (220, 180, 70, 255)
    c.shadow(16, 28, 12, 3, 80)
    c.rect(5, 15, 26, 27, p[2]); c.hline(5, 26, 27, p[0]); c.vline(26, 15, 27, p[1]); c.vline(5, 15, 27, p[3])
    if open_:
        c.rect(6, 13, 25, 16, (30, 20, 15, 255))
        c.rect(5, 4, 26, 12, p[3]); c.hline(5, 26, 4, p[4]); c.rect(7, 6, 24, 11, p[1])
        for x in range(8, 24, 3):
            c.px(x, 15, gold); c.px(x + 1, 14, (255, 230, 130, 255))
    else:
        c.rect(5, 9, 26, 15, p[3]); c.hline(5, 26, 9, p[4])
        c.hline(5, 26, 15, p[0])
        c.rect(14, 14, 17, 18, gold); c.px(15, 16, (60, 40, 20, 255))
    for x in (8, 23):
        c.vline(x, 9 if not open_ else 15, 27, iron)
    c.outline(k=0.4)
    return c


def trunk(open_=False):
    """Kufer podróżny: zaokrąglone wieko, skórzane pasy, mosiężne okucia."""
    c = Canvas(32, 32)
    p = F.wood_pal('#5e3a1e')
    strap = (58, 40, 26, 255); brass = (200, 160, 70, 255)
    c.shadow(16, 28, 12, 3, 80)
    c.rect(5, 16, 26, 27, p[2]); c.hline(5, 26, 27, p[0]); c.vline(26, 16, 27, p[1]); c.vline(5, 16, 27, p[3])
    for y in (20, 24):
        c.hline(6, 25, y, p[1])
    if open_:
        c.rect(6, 14, 25, 17, (28, 18, 12, 255))
        c.rect(6, 15, 25, 16, (110, 40, 40, 255))                    # czerwona podszewka
        for x in range(5, 27):
            c.px(x, 6, p[4]); c.vline(x, 7, 12, p[3] if (x - 5) % 7 else p[1])
        c.hline(5, 26, 13, p[0])
    else:
        for y in range(9, 16):
            k = (y - 9) / 6
            x0 = 5 + (1 if y < 11 else 0); x1 = 26 - (1 if y < 11 else 0)
            c.hline(x0, x1, y, p[4] if y < 11 else p[3] if y < 14 else p[2])
        c.hline(5, 26, 16, p[0])
        c.rect(14, 15, 17, 19, brass); c.px(15, 17, (60, 40, 20, 255)); c.px(16, 17, (60, 40, 20, 255))
    for x in (9, 22):
        c.vline(x, 9 if not open_ else 17, 27, strap); c.vline(x + 1, 9 if not open_ else 17, 27, mul(strap, 1.3))
    for x, y in ((5, 27), (26, 27), (5, 16), (26, 16)):
        c.px(x, y, brass)
    c.outline(k=0.4)
    return c


def strongbox(open_=False):
    """Skrzynia kupiecka / szkatuła: ciężka, okuta żelazem, z dużym zamkiem."""
    c = Canvas(32, 32)
    p = F.wood_pal('#4a2c18')
    iron = ramp((96, 96, 104, 255), 4, 0.3)
    c.shadow(16, 28, 11, 3, 90)
    c.rect(6, 16, 25, 27, p[2]); c.hline(6, 25, 27, p[0]); c.vline(25, 16, 27, p[1]); c.vline(6, 16, 27, p[3])
    for x in range(6, 26):
        c.px(x, 16, iron[3]); c.px(x, 26, iron[1])
    for x in (6, 7, 24, 25):
        c.vline(x, 16, 27, iron[2])
    for y in (19, 23):
        for x in (8, 12, 16, 20, 23):
            c.px(x, y, iron[3])
    if open_:
        c.rect(7, 13, 24, 16, (24, 16, 10, 255))
        for x in range(8, 24, 2):
            c.px(x, 15, (230, 190, 80, 255)); c.px(x + 1, 14, (255, 230, 130, 255))   # monety
        c.rect(6, 5, 25, 12, p[3]); c.hline(6, 25, 5, iron[3]); c.hline(6, 25, 12, iron[1])
        for x in (6, 7, 24, 25):
            c.vline(x, 5, 12, iron[2])
    else:
        c.rect(6, 10, 25, 15, p[3]); c.hline(6, 25, 10, iron[3]); c.hline(6, 25, 15, iron[1])
        for x in (6, 7, 24, 25):
            c.vline(x, 10, 15, iron[2])
        c.rect(13, 13, 18, 20, iron[2]); c.rect(14, 14, 17, 19, iron[1]); c.vline(15, 16, 18, (20, 20, 22, 255)); c.px(15, 15, (20, 20, 22, 255))
    c.outline(k=0.45)
    return c


def dresser(open_=False):
    """Komoda z szufladami (otwarta – wysunięta szuflada)."""
    c = Canvas(32, 32)
    p = F.wood_pal('#8a5a32')
    knob = (215, 185, 110, 255)
    c.shadow(16, 29, 13, 3, 70)
    c.rect(4, 7, 27, 9, p[4]); c.hline(4, 27, 7, mix(p[4], (255, 255, 255, 255), 0.15))
    c.rect(5, 10, 26, 28, p[2]); c.vline(26, 10, 28, p[1]); c.vline(5, 10, 28, p[3]); c.hline(5, 26, 28, p[0])
    for i, y in enumerate((11, 17, 23)):
        c.rect(7, y, 24, y + 4, p[3]); c.hline(7, 24, y + 4, p[1])
        if open_ and i == 1:
            c.rect(7, y, 24, y + 4, (30, 20, 12, 255))
            c.rect(6, y + 2, 25, y + 6, p[3]); c.hline(6, 25, y + 6, p[0]); c.px(15, y + 4, knob); c.px(16, y + 4, knob)
        else:
            c.px(12, y + 2, knob); c.px(19, y + 2, knob)
    c.px(9, 6, (230, 225, 210, 255)); c.px(9, 5, (255, 220, 120, 255))      # świeczka
    c.outline(k=0.4)
    return c


def wardrobe(open_=False):
    """Szafa (32×48 – stoi pod północną ścianą), otwarta: drzwi uchylone, w środku ubrania."""
    c = Canvas(32, 48)
    p = F.wood_pal('#6e4426')
    knob = (215, 185, 110, 255)
    c.shadow(16, 45, 13, 3, 70)
    c.rect(4, 4, 27, 7, p[4]); c.hline(3, 28, 4, mix(p[4], (255, 255, 255, 255), 0.15))
    c.rect(5, 8, 26, 44, p[2]); c.vline(26, 8, 44, p[1]); c.vline(5, 8, 44, p[3]); c.hline(5, 26, 44, p[0])
    if open_:
        c.rect(7, 9, 24, 42, (30, 22, 16, 255))
        c.hline(7, 24, 12, (120, 110, 100, 255))                           # drążek
        for x, col in ((9, (120, 40, 40, 255)), (13, (60, 80, 120, 255)), (17, (90, 110, 60, 255)), (21, (150, 130, 90, 255))):
            c.rect(x, 13, x + 2, 30, col); c.vline(x, 13, 30, mul(col, 1.25))
        c.rect(1, 9, 6, 42, p[3]); c.vline(1, 9, 42, p[1])                 # uchylone skrzydło
        c.rect(25, 9, 30, 42, p[3]); c.vline(30, 9, 42, p[1])
    else:
        c.vline(15, 9, 42, p[0]); c.vline(16, 9, 42, p[1])
        for x0, x1 in ((7, 14), (17, 24)):
            c.rect(x0, 11, x1, 25, p[3]); c.rect(x0 + 1, 12, x1 - 1, 24, p[2])
            c.rect(x0, 28, x1, 41, p[3]); c.rect(x0 + 1, 29, x1 - 1, 40, p[2])
        c.px(14, 26, knob); c.px(17, 26, knob)
    c.rect(5, 43, 7, 45, p[0]); c.rect(24, 43, 26, 45, p[0])
    c.outline(k=0.4)
    return c


def door(stone=False, open_=False):
    c = Canvas(32, 48)
    frame = ramp((120, 115, 110, 255) if stone else (90, 62, 38, 255), 4, 0.3)
    c.rect(4, 6, 27, 47, frame[2]); c.hline(4, 27, 6, frame[3])
    c.rect(4, 2, 27, 6, frame[3])
    if open_:
        c.rect(7, 9, 24, 47, (24, 18, 14, 255))
        c.rect(7, 9, 9, 47, (60, 40, 25, 255))
    else:
        p = F.wood_pal('#7a5230' if not stone else '#5a4a3a')
        for x in range(7, 25):
            k = (x - 7) % 6
            for y in range(9, 48):
                c.px(x, y, p[3] if k == 0 else p[2] if k < 4 else p[1])
        for y in (14, 38):
            c.hline(7, 24, y, (70, 70, 76, 255)); c.hline(7, 24, y + 1, (50, 50, 56, 255))
        c.rect(20, 26, 21, 28, (200, 170, 70, 255))
    return c


def ore_vein(used=False):
    c = Canvas(32, 32)
    rng = R('ore')
    c.shadow(16, 27, 12, 3, 80)
    m = c.ellipse_mask(16, 20, 12, 9) | c.ellipse_mask(10, 22, 6, 5)
    c.shaded(m, ramp((95, 88, 82, 255), 5, 0.4), 15, 19, 12, 9)
    ys, xs = np.nonzero(m)
    if not used:
        for _ in range(9):
            j = rng.randrange(len(xs)); x, y = xs[j], ys[j]
            c.px(x, y, (200, 120, 70, 255)); c.px(x + 1, y, (240, 170, 100, 255)); c.px(x, y + 1, (150, 80, 50, 255))
        for _ in range(3):
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (230, 230, 240, 255))
    else:
        for _ in range(6):
            j = rng.randrange(len(xs)); c.px(xs[j], ys[j], (50, 45, 42, 255))
    c.outline(k=0.4)
    return c


def notice_board():
    c = Canvas(32, 48)
    p = F.wood_pal('#6a4a2a')
    c.shadow(16, 44, 11, 2, 70)
    c.rect(6, 22, 8, 45, p[2]); c.rect(23, 22, 25, 45, p[1])
    c.rect(3, 8, 28, 28, p[2]); c.rect(5, 10, 26, 26, p[1])
    c.poly([(2, 9), (16, 2), (29, 9)], p[3])
    papers = [(7, 12, 6, 7), (15, 11, 5, 6), (21, 13, 4, 8), (9, 20, 7, 5), (18, 20, 6, 5)]
    for x, y, w, h in papers:
        c.rect(x, y, x + w, y + h, (232, 222, 196, 255)); c.hline(x + 1, x + w - 1, y + 2, (140, 120, 100, 255)); c.hline(x + 1, x + w - 2, y + 4, (140, 120, 100, 255))
        c.px(x + w // 2, y, (180, 40, 40, 255))
    c.outline(k=0.4)
    return c


def well():
    c = Canvas(32, 48)
    stone = ramp((130, 125, 118, 255), 5, 0.3)
    c.shadow(16, 44, 13, 3, 80)
    c.ellipse(16, 30, 12, 5, stone[3])
    c.ellipse(16, 30, 9, 3, (30, 50, 70, 255))
    c.rect(4, 30, 27, 42, stone[2])
    for y in range(31, 42, 4):
        for x in range(4 + (y // 4 % 2) * 3, 28, 6):
            c.vline(x, y, y + 3, stone[0])
        c.hline(4, 27, y, stone[1])
    c.ellipse(16, 42, 12, 2, stone[1])
    w = F.wood_pal('#6a4a2a')
    c.vline(5, 6, 30, w[2]); c.vline(26, 6, 30, w[1])
    c.poly([(2, 10), (16, 2), (30, 10), (30, 12), (16, 5), (2, 12)], (140, 60, 40, 255))
    c.hline(5, 26, 14, w[3]); c.vline(16, 14, 22, (180, 170, 140, 255)); c.rect(14, 22, 18, 25, w[2])
    c.outline(k=0.4)
    return c


def bed():
    c = Canvas(32, 32)
    p = F.wood_pal('#6a4a2a')
    c.shadow(16, 29, 12, 2, 60)
    c.rect(6, 4, 25, 28, p[1]); c.rect(6, 4, 25, 7, p[3])
    c.rect(8, 8, 23, 26, (220, 214, 200, 255))
    c.rect(9, 9, 22, 13, (245, 242, 235, 255))
    c.rect(8, 15, 23, 26, (150, 50, 45, 255)); c.hline(8, 23, 15, (190, 80, 70, 255))
    for y in range(17, 26, 3):
        c.hline(8, 23, y, (130, 40, 40, 255))
    c.outline(k=0.4)
    return c


def anvil():
    c = Canvas(32, 32)
    wood = F.wood_pal('#775031')
    shadow, side, face, edge = (hx('#32303c'), hx('#515465'), hx('#89909d'), hx('#d0d5d9'))
    c.shadow(16, 29, 12, 2, 70)

    c.poly([(8, 24), (10, 21), (23, 21), (25, 24), (24, 28), (21, 29),
            (10, 29), (8, 27)], wood[1])
    c.poly([(8, 24), (10, 21), (23, 21), (25, 24), (20, 26), (10, 26)], wood[3])
    c.poly([(10, 26), (14, 26), (20, 26), (19, 28), (10, 28)], wood[2])
    c.line(11, 26, 11, 28, wood[1])
    c.line(22, 25, 22, 28, wood[0])

    c.poly([(10, 22), (13, 20), (14, 17), (11, 15), (7, 14), (3, 11),
            (11, 10), (14, 8), (26, 8), (29, 10), (29, 14), (22, 15),
            (21, 18), (22, 20), (24, 22), (24, 24), (10, 24)], side)
    c.poly([(3, 11), (11, 10), (14, 8), (26, 8), (29, 10), (25, 12),
            (12, 12), (7, 13)], face)
    c.poly([(7, 13), (13, 13), (24, 13), (29, 10), (29, 14), (23, 15),
            (12, 15)], shadow)
    c.line(12, 12, 26, 11, edge)
    c.line(14, 8, 26, 8, edge)
    c.line(5, 11, 10, 11, edge)
    c.line(15, 16, 15, 20, face)
    c.line(12, 22, 22, 22, face)
    c.line(11, 23, 23, 23, shadow)
    c.rect(23, 9, 24, 9, shadow)
    c.outline(k=0.4)
    return c


def fireplace():
    """Kominek we własnym domu: kamienna obudowa, gzyms, palenisko z ogniem."""
    c = Canvas(32, 40)
    rng = R('fireplace')
    stone = ramp((128, 120, 112, 255), 5, 0.38)
    c.shadow(16, 37, 13, 2, 80)
    c.rect(3, 8, 28, 36, stone[2])
    for y in range(9, 36, 4):            # spoiny między kamieniami
        c.hline(3, 28, y, stone[1])
        off = 0 if (y // 4) % 2 else 3
        for x in range(4 + off, 28, 6): c.vline(x, y, min(35, y + 3), stone[1])
    c.rect(1, 5, 30, 8, stone[3]); c.hline(1, 30, 5, stone[4]); c.hline(1, 30, 8, stone[0])   # gzyms
    c.rect(8, 20, 23, 35, (30, 24, 22, 255))                                                     # palenisko
    c.ellipse(15.5, 20, 7.5, 3, (30, 24, 22, 255))
    log = ramp((110, 75, 45, 255), 4, 0.3)
    c.thick(10, 34, 21, 32, log[1], 2); c.thick(10, 32, 21, 34, log[2], 2)
    fire = [(255, 245, 190, 255), (255, 190, 60, 255), (240, 100, 20, 255), (170, 40, 10, 255)]
    for y in range(20, 33):
        for x in range(10, 22):
            d = abs(x - 15.5) / (5.2 - (32 - y) * 0.2) + (32 - y) / 13 + rng.uniform(-0.12, 0.12)
            if d < 1:
                c.px(x, y, fire[0] if d < 0.3 else fire[1] if d < 0.6 else fire[2] if d < 0.85 else fire[3])
    c.rect(12, 2, 15, 4, (150, 110, 70, 255)); c.px(20, 3, (200, 190, 170, 255)); c.px(21, 3, (200, 190, 170, 255))   # drobiazgi na gzymsie
    c.outline(k=0.4)
    return c


def alarm_bell():
    """Dzwon alarmowy obozu: brązowy dzwon pod drewnianą belką na dwóch słupach."""
    c = Canvas(32, 48)
    p = F.wood_pal('#5a3a20')
    c.shadow(16, 45, 11, 2, 80)
    c.rect(5, 12, 7, 45, p[2]); c.vline(7, 12, 45, p[0]); c.rect(25, 12, 27, 45, p[2]); c.vline(27, 12, 45, p[0])
    c.rect(3, 9, 29, 12, p[3]); c.hline(3, 29, 9, p[4])
    bronze = ramp((176, 128, 60, 255), 5, 0.4)
    m = c.mask_poly([(12, 16), (20, 16), (23, 29), (9, 29)])
    c.shaded(m, bronze, 14, 19, 6, 8)
    c.ellipse(16, 15, 4, 2, bronze[3]); c.hline(8, 24, 29, bronze[1]); c.ellipse(16, 31, 1.5, 1.5, bronze[0])
    c.vline(16, 12, 14, (60, 50, 40, 255))
    c.line(17, 31, 21, 41, (150, 120, 80, 255))   # sznur
    c.outline(k=0.4)
    return c


def alchemy_table():
    c = Canvas(32, 32)
    p = F.wood_pal('#5a3a20')
    c.shadow(16, 29, 13, 2, 70)
    c.rect(2, 14, 29, 19, p[3]); c.hline(2, 29, 14, p[4]); c.rect(3, 20, 5, 29, p[1]); c.rect(26, 20, 28, 29, p[0])
    # alembik, fiolki, moździerz
    c.ellipse(9, 10, 4, 4, (150, 220, 160, 200)); c.vline(9, 3, 7, (200, 220, 230, 255)); c.line(10, 4, 15, 2, (200, 220, 230, 255))
    c.ellipse(8, 9, 1, 1, (240, 255, 240, 255))
    for x, col in ((17, (200, 60, 60, 255)), (20, (70, 110, 220, 255)), (23, (220, 190, 60, 255))):
        c.rect(x, 9, x + 1, 13, col); c.px(x, 8, (220, 220, 230, 255)); c.px(x, 9, mix(col, (255, 255, 255, 255), 0.4))
    c.rect(25, 11, 28, 13, (140, 140, 130, 255)); c.px(27, 10, (120, 90, 60, 255))
    c.ellipse(9, 13.5, 4, 1, (80, 70, 60, 255))
    c.outline(k=0.4)
    return c


def soul_light(god):
    col = hx(GODS.get(god, '#fff6d0')) if god != 'none' else (255, 246, 208, 255)
    c = Canvas(32, 48)
    for r in range(14, 0, -1):
        a = int(30 + (14 - r) * 14)
        cc = mix(col, (255, 255, 255, 255), (14 - r) / 18)
        c.ellipse(16, 24, r * 0.75, r, cc[:3] + (min(255, a),))
    c.ellipse(16, 24, 3, 5, (255, 255, 255, 255))
    for k in range(6):
        ang = k / 6 * math.tau
        c.line(16 + math.cos(ang) * 6, 24 + math.sin(ang) * 8, 16 + math.cos(ang) * 13, 24 + math.sin(ang) * 18, col[:3] + (120,))
    return c


def lanar_sigil():
    c = Canvas(32, 32)
    blue = (110, 220, 255, 255)
    for a in range(28):
        ang = a / 28 * math.tau
        c.px(16 + math.cos(ang) * 12, 16 + math.sin(ang) * 7, blue)
        c.px(16 + math.cos(ang) * 8, 16 + math.sin(ang) * 4.5, (70, 160, 220, 255))
    for k in range(3):
        ang = k / 3 * math.tau - math.pi / 2
        c.line(16, 16, 16 + math.cos(ang) * 11, 16 + math.sin(ang) * 6.5, (160, 235, 255, 255))
    c.ellipse(16, 16, 2, 1.5, (230, 250, 255, 255))
    return c


def death_gate_monolith(right):
    c = Canvas(64, 180)
    rng = R('death_gate_stone_' + str(right))
    stone = [hx(s) for s in ('#121219', '#211f2a', '#2e2c3a', '#403c4e', '#555163', '#6b6579')]
    c.ellipse(32, 171, 30, 8, (12, 10, 21, 140))
    c.poly([(5, 159), (13, 149), (52, 147), (59, 155), (58, 169), (46, 174), (6, 173)], stone[1])
    c.poly([(5, 159), (13, 149), (52, 147), (59, 155), (48, 162)], stone[4])
    c.poly([(11, 156), (14, 49), (18, 19), (38, 5), (53, 21), (52, 75), (57, 151), (45, 160)], stone[2])
    c.poly([(11, 156), (17, 57), (18, 19), (38, 5), (37, 29), (30, 44), (29, 156)], stone[3])
    c.poly([(37, 15), (53, 21), (52, 75), (57, 151), (45, 160), (43, 81)], stone[1])
    c.poly([(18, 19), (38, 5), (53, 21), (38, 24), (30, 35)], stone[4])
    for _ in range(430):
        x, y = rng.randrange(12, 56), rng.randrange(16, 158)
        if not c.opaque(x, y):
            continue
        color = c.get(x, y)
        c.px(x, y, mul(color, rng.choice((0.8, 0.9, 1.12, 1.22))))
    for points in ([(15, 70), (24, 77), (22, 89), (27, 97)],
                   [(52, 92), (44, 98), (45, 111), (37, 120)],
                   [(13, 127), (24, 130), (28, 143), (38, 148)]):
        for (x, y), (nx, ny) in zip(points, points[1:]):
            c.line(x, y + 1, nx, ny + 1, stone[4])
            c.line(x, y, nx, ny, stone[0])
    for y in (54, 72, 92, 110, 132):
        x = 32 + rng.randrange(-2, 3)
        c.line(x, y - 5, x, y + 5, hx('#17121e'))
        c.line(x, y, x + 5, y - 3, hx('#574568'))
        c.line(x - 3, y - 2, x, y + 1, hx('#806096'))
        c.px(x, y + 3, hx('#9777b4'))
    c.outline(k=0.48)
    if right:
        c.a = c.a[:, ::-1].copy()
    return c


def death_gate(frame, sealed=False):
    c = Canvas(132, 166)
    phase = frame * math.tau / 4
    yy, xx = np.indices((c.h, c.w), dtype=float)
    x, y = (xx - 65.5) / 56.0, (yy - 77.0) / 69.0
    angle = np.arctan2(y, x)
    radial = np.hypot(x, y)
    edge = 0.96 + 0.036 * np.sin(angle * 5 + phase) + 0.022 * np.cos(angle * 13 - phase)
    if not sealed:
        edge_dist = radial - edge
        corona = np.exp(-np.abs(edge_dist) * 23)
        folds = np.maximum(0, np.sin(radial * 50 - angle * 3 + phase + 1.5 * np.sin(xx * 0.13 + yy * 0.12))) ** 5
        haze = np.maximum(0, np.sin(xx * 0.06 + yy * 0.1 + phase) * np.cos(xx * 0.14 - yy * 0.08))
        glow = corona * (0.7 + 0.28 * folds) + 0.25 * haze * np.clip(radial, 0, 1) + folds * radial ** 3 * 0.2
        glow /= 1 + 7 * np.maximum(edge_dist, 0)
        glow = np.clip(glow, 0, 1)
        inside = radial <= edge
        c.a[:, :, 0] = 11 + 187 * glow
        c.a[:, :, 1] = 8 + 156 * glow
        c.a[:, :, 2] = 22 + 229 * glow
        c.a[:, :, 3] = np.where(inside, 255, np.clip(corona * 230 - 18, 0, 232))
        for i in range(34):
            a = i * 2.39996 + phase * 0.12
            distance = 0.62 + 0.33 * ((i * 27 % 43) / 43)
            px = 65 + math.cos(a) * 56 * distance
            py = 77 + math.sin(a) * 67 * distance
            c.px(px, py, (185, 154, 240, 180))
            if i % 7 == 0:
                c.px(px + 1, py, (227, 211, 250, 205))
        # Horyzont Czarnej Planety za granicą wiru.
        for i in range(17):
            rx = 31 + i * 4
            length = (i * 17 % 24)
            c.line(rx, 108 - length, rx + 1, 123 - abs(i - 8) // 2, (17, 12, 31, 235))
    c.ellipse(65, 155, 63, 9, (15, 12, 24, 170))
    c.poly([(8, 149), (21, 140), (111, 140), (123, 149), (117, 159), (15, 159)], hx('#292637'))
    c.poly([(8, 149), (21, 140), (111, 140), (123, 149), (113, 151), (18, 151)], hx('#55506b'))
    c.hline(16, 116, 156, hx('#373244'))
    for x in (21, 41, 90, 110):
        c.line(x, 149, x + 1, 155, hx('#292638'))
    c.poly([(59, 145), (66, 141), (73, 145), (66, 151)], hx('#24212d'))
    if sealed:
        c.line(60, 148, 66, 142, hx('#dfb582'))
        c.line(66, 142, 71, 148, hx('#9c7460'))
    else:
        c.ellipse(65, 141, 39, 4, (160, 114, 249, 100))
        c.line(23, 141, 108, 141, (203, 166, 250, 138))
    return c


def stairs(kind):
    c = Canvas(32, 32)
    if kind == 'down':
        stone = ramp((100, 96, 92, 255), 5, 0.3)
        c.rect(3, 3, 28, 28, stone[3])
        for i in range(5):
            y = 6 + i * 4
            col = stone[max(0, 3 - i)]
            c.rect(5 + i, y, 26 - i, y + 3, mul(col, 1 - i * 0.1))
            c.hline(5 + i, 26 - i, y, stone[4] if i < 2 else stone[2])
        c.rect(10, 26, 21, 28, (10, 8, 8, 255))
        c.outline(k=0.4)
    elif kind in ('up', 'out'):
        stone = ramp((120, 116, 110, 255), 5, 0.3)
        for i in range(5):
            y = 26 - i * 4
            c.rect(4 + i, y - 3, 27 - i, y, stone[2 + (i % 2)])
            c.hline(4 + i, 27 - i, y - 3, stone[4])
        if kind == 'out':
            for y in range(1, 9):
                c.hline(12, 20, y, (255, 245, 200, int(40 + y * 18)))
        c.outline(k=0.4)
    return c


def tower_gate(sandstone):
    c = Canvas(58, 76)
    stone = ramp(hx('#9e8463' if sandstone else '#726e7b'), 6, 0.38)
    rng = R('tower_gate_' + str(sandstone))
    c.ellipse(30, 71, 26, 5, (24, 18, 21, 92))
    c.poly([(7, 24), (17, 13), (45, 13), (52, 20), (52, 66), (42, 70), (7, 66)], stone[1])
    c.rect(7, 24, 43, 66, stone[3])
    for y in range(24, 66, 6):
        c.hline(7, 43, y, stone[2])
        for x in range(8 + (y // 6 % 2) * 5, 43, 10):
            c.vline(x, y, y + 5, stone[2])
            c.hline(x + 1, min(x + 7, 43), y + 1, rng.choice(stone[3:5]))
        c.line(44, y, 52, y - 3, stone[0])
    c.poly([(6, 23), (17, 13), (46, 13), (52, 20), (42, 24)], stone[4])
    for x, y in [(6, 15), (19, 14), (34, 15), (44, 11)]:
        height = rng.randint(6, 11) if sandstone else 9
        stone_block(c, x, y - height, x + 8, y + 5, stone[3], top_h=3)
    c.rect(21, 30, 26, 42, stone[0])
    c.hline(20, 27, 42, stone[4])
    c.ellipse(25, 53, 10, 10, stone[4])
    c.rect(15, 53, 35, 65, stone[4])
    c.ellipse(25, 54, 7.5, 8, stone[0])
    c.rect(18, 54, 32, 66, stone[0])
    for i in range(4):
        y = 59 + i * 3
        c.hline(18 - i * 2, 32 + i * 2, y, stone[4 - i // 2])
        c.rect(18 - i * 2, y + 1, 32 + i * 2, y + 2, stone[2])
    if sandstone:
        c.line(38, 26, 35, 34, stone[1])
        c.line(35, 34, 38, 39, stone[1])
        c.poly([(42, 61), (45, 58), (50, 60), (53, 68), (44, 70)], stone[3])
    c.outline(k=0.48)
    return c


def tower_books():
    c = Canvas(28, 36)
    wood = ramp(hx('#674537'), 5, 0.35)
    rng = R('tower_books')
    c.rect(2, 3, 25, 33, wood[1])
    c.rect(4, 5, 23, 30, wood[0])
    for top in (6, 19):
        x = 5
        while x < 23:
            width = min(rng.randint(2, 4), 23 - x)
            cover = hx(rng.choice(('#88534e', '#8a795e', '#53656b', '#56706a', '#654b69')))
            y = top + rng.randint(0, 3)
            c.rect(x, y, x + width - 1, top + 9, cover)
            c.hline(x, x + width - 1, y + 1, mul(cover, 1.25))
            x += width + 1
        c.hline(3, 24, top + 10, wood[3])
    c.vline(3, 5, 33, wood[3])
    c.hline(2, 25, 3, wood[4])
    c.outline(k=0.5)
    return c


def vulture_nest():
    c = Canvas(57, 38)
    rng = R('vulture_nest')
    c.ellipse(28, 26, 25, 10, (24, 18, 23, 107))
    c.ellipse(28, 22, 24, 12, hx('#56402d'))
    c.ellipse(28, 19, 13, 6, hx('#30251e'))
    for i in range(140):
        angle = rng.random() * math.tau
        radius = rng.uniform(0.68, 1.05)
        x = 28 + math.cos(angle) * 23 * radius
        y = 21 + math.sin(angle) * 10 * radius
        dx = math.sin(angle) * rng.uniform(2, 7)
        dy = math.cos(angle) * rng.uniform(1, 4)
        pigment = rng.choice(('#463226', '#654831', '#7d5a3c', '#96754a', '#ac885d'))
        c.line(x - dx, y + dy, x + dx, y - dy, hx(pigment))
    for x, y in [(13, 24), (34, 13), (43, 27)]:
        c.line(x, y, x + 4, y - 3, hx('#c1ac8e'))
        c.px(x + 4, y - 2, hx('#dcc6a3'))
    return c


def entrance(kind):
    c = Canvas(32, 48)
    if kind == 'cave':
        rock = ramp(hx('#77736d'), 6, 0.4)
        c.poly([(1, 43), (2, 29), (6, 24), (8, 17), (14, 14), (19, 14), (24, 20), (26, 24),
                (29, 31), (30, 42), (28, 46), (3, 46)], rock[1])
        c.poly([(2, 39), (5, 27), (10, 25), (9, 33), (7, 36), (6, 44), (3, 45)], rock[3])
        c.poly([(5, 26), (8, 18), (14, 14), (19, 14), (21, 17), (17, 22), (12, 23), (9, 27)], rock[4])
        c.poly([(21, 17), (25, 23), (28, 30), (24, 29), (20, 25), (16, 24)], rock[2])
        c.poly([(8, 45), (10, 36), (13, 29), (18, 27), (22, 31), (24, 37), (25, 45)], hx('#191719'))
        c.poly([(11, 36), (14, 30), (18, 29), (20, 32), (15, 33), (13, 41), (10, 44)], rock[0])
        c.poly([(25, 33), (28, 36), (29, 43), (27, 45), (24, 41)], rock[2])
        c.line(8, 24, 12, 20, rock[5]); c.line(12, 20, 16, 19, rock[5])
        c.line(12, 23, 15, 25, rock[1]); c.line(25, 24, 26, 28, rock[3])
        c.hline(12, 21, 45, rock[0]); c.hline(14, 19, 44, hx('#322c29'))
        c.px(5, 38, hx('#666b48')); c.hline(3, 5, 39, hx('#536040'))
        c.poly([(1, 43), (3, 41), (6, 42), (7, 45), (5, 46), (1, 46)], rock[2])
        c.line(2, 43, 4, 42, rock[4])
        c.outline(k=0.4)
    elif kind == 'crypt':
        st = ramp((90, 86, 96, 255), 5, 0.3)
        c.rect(3, 16, 28, 46, st[2]); c.poly([(1, 17), (16, 4), (30, 17)], st[3]); c.hline(1, 30, 17, st[4])
        c.rect(9, 24, 22, 46, (12, 10, 14, 255)); c.ellipse(15.5, 24, 6.5, 4, (12, 10, 14, 255))
        c.vline(3, 16, 46, st[3]); c.vline(28, 16, 46, st[0])
        glyph(c, 'kainer', 16, 11, (60, 56, 70, 255))
        c.outline(k=0.4)
    else:
        st = ramp((160, 150, 128, 255), 5, 0.3)
        c.rect(2, 12, 7, 46, st[3]); c.rect(24, 12, 29, 46, st[1]); c.rect(2, 8, 29, 14, st[2]); c.hline(2, 29, 8, st[4])
        c.rect(8, 15, 23, 46, (16, 14, 14, 255))
        for i in range(4):
            c.hline(9 + i, 22 - i, 40 - i * 4, (60, 56, 52, 255))
        c.px(15, 10, (110, 220, 255, 255)); c.px(16, 10, (110, 220, 255, 255))
        rng = R('ruin_ent')
        for x in range(2, 30):
            if rng.random() < 0.3:
                c.a[8, x] = (0, 0, 0, 0)
        c.outline(k=0.4)
    return c


def trap():
    c = Canvas(32, 32)
    iron = ramp((110, 110, 115, 255), 4, 0.3)
    c.rect(6, 12, 25, 25, (50, 46, 44, 255))
    for x in range(8, 25, 3):
        for y in (15, 21):
            c.px(x, y, iron[3]); c.px(x, y + 1, iron[2]); c.px(x, y + 2, iron[1])
    c.outline(k=0.5)
    return c


def _plate(c, base=(92, 86, 80, 255)):
    """Płyta naciskowa – lekko wystający kamienny kwadrat."""
    pal = ramp(base, 4, 0.3)
    c.rect(8, 13, 23, 24, pal[1]); c.rect(8, 13, 23, 13, pal[3]); c.vline(8, 14, 24, pal[2]); c.hline(8, 23, 24, pal[0]); c.vline(23, 14, 24, pal[0])
    c.hline(10, 21, 18, mul(pal[1], 0.85)); c.vline(15, 14, 23, mul(pal[1], 0.85))
    return pal


def _rune_ring(c, col, glow):
    for a in range(28):
        ang = a / 28 * math.tau
        c.px(16 + math.cos(ang) * 8, 19 + math.sin(ang) * 5, col)
        c.px(16 + math.cos(ang) * 9, 19 + math.sin(ang) * 5.6, glow)


def trap_kind(kind):
    """Wykryte pułapki – każdy rodzaj inaczej, żeby z daleka było wiadomo, czego się spodziewać."""
    c = Canvas(32, 32)
    if kind == 'spikes':
        return trap()
    if kind == 'darts':
        _plate(c)
        for x in (11, 16, 21):
            c.px(x, 16, (30, 26, 24, 255)); c.px(x, 21, (30, 26, 24, 255))
        c.line(4, 27, 9, 25, (150, 120, 80, 255)); c.px(9, 25, (120, 200, 80, 255)); c.px(4, 27, (200, 60, 50, 255)); c.px(3, 28, (200, 60, 50, 255))
    elif kind == 'gas':
        iron = ramp((100, 104, 108, 255), 4, 0.3)
        c.rect(9, 14, 22, 24, (34, 36, 32, 255))
        for x in range(10, 23, 3):
            c.vline(x, 14, 24, iron[2])
        c.hline(9, 22, 14, iron[3]); c.hline(9, 22, 24, iron[0])
        mist = (130, 210, 90, 150)
        for (x, y, r) in ((13, 11, 2.5), (18, 9, 3), (22, 12, 2)):
            c.ellipse(x, y, r, r * 0.8, mist)
    elif kind == 'fire':
        _plate(c, (80, 70, 64, 255))
        c.ellipse(16, 19, 6, 3.5, (40, 30, 26, 200))
        c.ellipse(16, 19, 2, 1.5, (20, 16, 14, 255))
        c.px(16, 15, (255, 200, 80, 255)); c.px(15, 16, (255, 140, 40, 255)); c.px(17, 16, (255, 140, 40, 255)); c.px(16, 14, (255, 230, 150, 255))
    elif kind == 'lightning':
        _rune_ring(c, (250, 240, 120, 255), (250, 240, 120, 110))
        for (x0, y0, x1, y1) in ((17, 14, 14, 19), (14, 19, 18, 19), (18, 19, 15, 24)):
            c.line(x0, y0, x1, y1, (255, 250, 170, 255))
    elif kind == 'frost':
        _rune_ring(c, (190, 240, 255, 255), (190, 240, 255, 110))
        col = (225, 250, 255, 255)
        c.vline(16, 15, 23, col); c.hline(12, 20, 19, col); c.line(13, 16, 19, 22, col); c.line(19, 16, 13, 22, col)
    elif kind == 'acid':
        pal = _plate(c, (96, 92, 70, 255))
        c.line(10, 15, 14, 19, pal[0]); c.line(14, 19, 12, 23, pal[0])
        c.ellipse(20, 22, 5, 2.5, (170, 200, 60, 220)); c.ellipse(19, 21, 2, 1, (220, 240, 120, 255)); c.px(24, 19, (200, 230, 80, 255))
    elif kind == 'snare':
        rope = (150, 120, 70, 255); dark = (90, 70, 40, 255)
        for a in range(30):
            ang = a / 30 * math.tau
            c.px(16 + math.cos(ang) * 6, 20 + math.sin(ang) * 3.5, rope if a % 3 else dark)
        c.line(22, 20, 27, 17, rope)
        for (x, y) in ((27, 15), (8, 17)):
            c.vline(x, y, y + 4, (110, 80, 50, 255)); c.px(x, y - 1, (170, 140, 90, 255))
        c.line(9, 19, 12, 19, rope)
        for (x, y) in ((12, 23), (20, 23), (15, 17)):
            c.px(x, y, (90, 120, 50, 255)); c.px(x, y - 1, (110, 150, 60, 255))
    elif kind == 'musket':
        # samopał: płyta z linką i wylot lufy we wnęce ściany (Sztolnia Prochmistrza)
        _plate(c, (88, 84, 82, 255))
        wire = (196, 186, 150, 255)
        c.line(3, 18, 28, 21, wire); c.px(3, 17, wire); c.px(28, 20, wire)
        brass = ramp((176, 138, 62, 255), 4, 0.35)
        c.rect(23, 6, 30, 10, (44, 40, 38, 255)); c.hline(24, 30, 6, brass[2]); c.hline(24, 30, 10, brass[0])
        c.ellipse(23, 8, 1.6, 1.6, (14, 12, 12, 255))
        c.px(20, 7, (214, 206, 190, 170)); c.px(18, 6, (200, 196, 186, 120)); c.px(17, 8, (190, 186, 178, 90))
    elif kind == 'rockfall':
        c.line(4, 18, 27, 21, (190, 180, 150, 255))
        for x in (4, 27):
            c.vline(x, 16 + (x > 10) * 3, 22, (110, 80, 50, 255))
        stone = ramp((120, 112, 104, 255), 4, 0.35)
        for (x, y, r) in ((11, 24, 2), (18, 25, 2.5), (23, 15, 1.6), (8, 13, 1.4)):
            c.ellipse(x, y, r, r * 0.8, stone[1]); c.px(x - 1, y - 1, stone[3])
    c.outline(k=0.45)
    return c


def barrow_dug(restored=False):
    """Rozkopany kurhan: kopiec ziemi z wyrwą, wokół rozrzucone kości i popiół."""
    c = Canvas(32, 32)
    c.shadow(16, 27, 12, 3, 70)
    earth = ramp((118, 96, 66, 255), 5, 0.35)
    c.shaded(c.ellipse_mask(16, 21, 13, 7), earth)
    grass = (110, 120, 60, 255)
    for x in range(5, 28, 3):
        c.px(x, 15 + abs(16 - x) // 4, grass)
    if restored:
        for x, y in ((9, 19), (12, 16), (17, 16), (21, 17), (23, 20), (19, 22), (14, 23), (10, 22)):
            c.ellipse(x, y, 1.7, 1.1, hx('#8e8b81')); c.px(x, y - 1, hx('#b6b2a1'))
    else:
        c.ellipse(15, 20, 5, 3, hx('#241c16')); c.ellipse(15, 19, 3.5, 1.6, hx('#16100c'))
        bone = hx('#e1d7be')
        c.line(23, 24, 27, 22, bone); c.px(23, 23, bone); c.px(27, 23, bone)
        c.line(5, 25, 8, 26, bone)
        for x, y in ((20, 27), (11, 27), (25, 26)):
            c.px(x, y, hx('#3c3834')); c.px(x + 1, y, hx('#5a5652'))
    c.outline(k=0.4)
    return c


def skull_rack(empty=False):
    """Stelaż Kurraka: drewniana rama z czaszkami i czerwonymi piórami."""
    c = Canvas(32, 48)
    c.shadow(16, 45, 11, 2, 80)
    wood = ramp((110, 78, 48, 255), 4, 0.3)
    for x in (6, 25):
        c.rect(x, 12, x + 1, 45, wood[2]); c.vline(x + 1, 12, 45, wood[1])
    for y in (15, 28):
        c.rect(5, y, 27, y + 1, wood[2]); c.hline(5, 27, y, wood[3])
    if not empty:
        bone = ramp((220, 210, 186, 255), 4, 0.3)
        for x, y in ((7, 20), (13, 20), (19, 20), (25, 20), (10, 33), (16, 33), (22, 33)):
            c.blob(x, y, 2.6, 2.6, bone); c.px(x - 1, y, hx('#1e1814')); c.px(x + 1, y, hx('#1e1814'))
            c.hline(x - 1, x + 1, y + 2, bone[1]); c.px(x, y + 3, hx('#be3228'))
        c.ellipse(16, 43, 5, 2, hx('#544031')); c.hline(14, 19, 43, hx('#b15035')); c.px(16, 42, hx('#ee9651'))
    for (x, y) in ((6, 10), (26, 9), (16, 12)):
        c.line(x, y + 3, x + 1, y - 2, (190, 40, 30, 255)); c.px(x + 1, y - 3, (30, 24, 20, 255))
    c.outline(k=0.4)
    return c


# ------------------------------------------------------------------ rośliny zbieralne
def herb(c, rng, leaf, flower=None, petals=4, h=12, n=5, drooping=False):
    # liściasta kępa + łodygi z kwiatami (dobrze widoczna z daleka)
    F.foliage(c, [(16, 23, 8, 4.5), (11, 22, 4, 3.5), (21, 22, 4, 3.5)], leaf, rng, texture=True)
    st = mul(leaf, 0.75)
    for i in range(n):
        x = 16 + int((i - (n - 1) / 2) * 3) + rng.randint(-1, 1)
        hh = h + rng.randint(-2, 2)
        top = 25 - hh
        for y in range(top, 22):
            c.px(x + (1 if drooping and y < top + 3 else 0), y, st)
        for k in range(2):
            ly = rng.randint(top + 2, 21); d = rng.choice([-1, 1])
            c.px(x + d, ly, mul(leaf, 1.15)); c.px(x + 2 * d, ly - 1, mul(leaf, 1.3))
        if flower:
            fy = top
            c.px(x, fy - 1, mix(flower, (255, 255, 255, 255), 0.3))
            if petals >= 4:
                c.px(x - 1, fy, flower); c.px(x + 1, fy, mul(flower, 0.85)); c.px(x, fy + 1, mul(flower, 0.7))
                c.px(x, fy, mix(flower, (255, 230, 120, 255), 0.6))
            else:
                c.px(x, fy, flower); c.px(x, fy + 1, mul(flower, 0.7))


def mushroom(c, rng, cap, stem=(220, 210, 190, 255), n=4, big=False):
    for i in range(n):
        x = 16 + rng.randint(-8, 8); y = 26 + rng.randint(-4, 2)
        r = rng.uniform(3.5, 5.5) if big else rng.uniform(2.6, 4.2)
        c.rect(x - 1, y - int(r), x, y, stem); c.vline(x, y - int(r), y, mul(stem, 0.8))
        c.blob(x, y - r - 0.5, r, r * 0.65, ramp(cap, 4, 0.35))


def plant(pid, used=False):
    rng = R('plant' + pid)
    c = Canvas(32, 32)
    if pid == 'wild_hive':
        if not used:
            hive(c)
        return c
    if pid == 'resin_pine':
        resin(c, used)
        return c
    if pid == 'date_palm':
        dates(c, ripe=not used)
        c.outline(k=0.4)
        c.shadow(16, 27, 7, 2, 60)
        return c
    c.ellipse(16, 27, 9, 2.5, (0, 0, 0, 60))
    if used:
        # ścięte łodyżki
        leaf = (90, 110, 60, 255)
        for i in range(5):
            x = 16 + rng.randint(-6, 6)
            c.vline(x, 24, 27, leaf); c.px(x, 23, (120, 100, 60, 255))
        c.outline(k=0.4)
        return c
    P = {
        'mlecznik': lambda: herb(c, rng, (110, 160, 80, 255), (250, 250, 240, 255), n=6),
        'zimnica': lambda: herb(c, rng, (90, 150, 140, 255), (190, 230, 255, 255), n=5),
        'szarzyca': lambda: F.foliage(c, [(16, 22, 8, 5), (10, 23, 4, 3), (22, 23, 4, 3), (16, 18, 4, 3)], (175, 185, 175, 255), rng),
        'wilczy_kwiat': lambda: herb(c, rng, (70, 110, 60, 255), (150, 60, 160, 255), n=4, h=14),
        'gadzi_jezyk': lambda: herb(c, rng, (90, 140, 50, 255), (200, 60, 50, 255), petals=1, n=7, h=10),
        'modrzenica': lambda: herb(c, rng, (70, 120, 70, 255), (60, 100, 240, 255), n=6, h=9),
        'zastojnica': lambda: mushroom(c, rng, (120, 120, 130, 255)),
        'zastojnica_cave': lambda: mushroom(c, rng, (110, 110, 125, 255), n=5),
        'czarna_szelma': lambda: herb(c, rng, (40, 50, 40, 255), (30, 20, 30, 255), n=5, h=13),
        'zlamaniec': lambda: zlamaniec(c, rng),
        'rdzawnik': lambda: mushroom(c, rng, (170, 80, 40, 255), n=6),
        'rdzawnik_surface': lambda: mushroom(c, rng, (160, 90, 50, 255), n=5),
        'zludokwiat': lambda: herb(c, rng, (60, 90, 80, 255), (90, 60, 190, 255), n=3, h=15),
        'skalokorzen': lambda: roots(c, rng, (130, 95, 60, 255)),
        'skalokorzen_surface': lambda: roots(c, rng, (140, 105, 70, 255)),
        'noctus': lambda: herb(c, rng, (50, 90, 80, 255), (200, 230, 255, 255), n=3, h=14),
        'sulfur_vent': lambda: sulfur(c, rng),
        'sulfur_vent_cave': lambda: sulfur(c, rng),
        'salt_crust': lambda: [c.blob(16 + rng.randint(-8, 8), 24 + rng.randint(-3, 3), 3, 2, ramp((235, 235, 230, 255), 4, 0.2)) for _ in range(6)],
        'berries': lambda: berries(c, rng),
    }
    P.get(pid, lambda: herb(c, rng, (90, 150, 70, 255), (230, 230, 120, 255)))()
    if pid == 'noctus':
        for _ in range(4):
            x, y = rng.randint(8, 24), rng.randint(8, 20)
            c.px(x, y, (220, 240, 255, 160))
    c.outline(k=0.4)
    return c


def zlamaniec(c, rng):
    for i in range(7):
        x = 10 + i * 2 + rng.randint(-1, 1); y = 27
        for seg in range(3):
            nx = x + rng.choice([-3, -2, 2, 3]); ny = y - rng.randint(3, 5)
            c.thick(x, y, nx, ny, (110, 60, 130, 255) if seg % 2 == 0 else (70, 35, 85, 255), 1)
            x, y = nx, ny
        c.px(x, y, (160, 100, 190, 255))


def roots(c, rng, col):
    c.blob(16, 24, 7, 3, ramp((110, 104, 98, 255), 4, 0.3))
    for i in range(8):
        x0 = 16 + rng.randint(-6, 6)
        x, y = x0, 25
        for k in range(rng.randint(5, 9)):
            c.px(x, y, col); c.px(x + 1, y, mul(col, 0.7))
            x += rng.choice([-1, 0, 1]); y -= 1


def sulfur(c, rng):
    c.ellipse(16, 25, 9, 3, (70, 60, 50, 255)); c.ellipse(16, 25, 3, 1, (30, 20, 20, 255))
    for _ in range(14):
        x, y = 16 + rng.randint(-8, 8), 25 + rng.randint(-3, 2)
        c.px(x, y, (230, 210, 60, 255)); c.px(x + 1, y, (200, 180, 40, 255))
    for k in range(3):
        c.px(16 + k - 1, 20 - k * 2, (220, 220, 200, 120))


def hive(c):
    # Barć zwisa pod koroną dębu. Obie grafiki mają wspólną podstawę kafla.
    c.vline(20, 12, 16, hx('#634622'))
    c.blob(20, 19, 4.5, 5, ramp(hx('#c9953c'), 5, 0.4))
    for y, x0, x1 in ((17, 17, 23), (20, 16, 24), (22, 18, 22)):
        c.hline(x0, x1, y, hx('#996225'))
    c.hline(20, 22, 21, hx('#50311b'))
    c.outline(k=0.4)
    for x, y in ((25, 16), (27, 21), (14, 23)):
        c.px(x, y, hx('#e7b448'))
        c.px(x - 1, y, hx('#473522'))


def resin(c, used):
    if used:
        c.line(15, 22, 17, 23, hx('#593822'))
        c.line(15, 23, 17, 24, hx('#99704a'))
        return
    # Złocisty zaciek zaczyna się przy dolnej gałęzi i spływa po boku pnia.
    c.poly([(15, 19), (17, 18), (20, 19), (21, 21), (19, 23),
            (19, 25), (20, 27), (19, 29), (16, 29), (15, 27),
            (16, 24), (15, 22), (14, 21)], hx('#ad5118'))
    c.poly([(15, 20), (17, 19), (19, 20), (19, 21), (17, 23),
            (17, 25), (18, 27), (17, 28), (16, 27), (16, 23)], hx('#f5aa36'))
    c.hline(16, 18, 20, hx('#ffe498'))
    c.vline(16, 23, 25, hx('#ffd66a'))
    c.px(17, 27, hx('#fff0ad'))
    c.outline(col=hx('#44291c'))


def berries(c, rng):
    c.blob(16, 21, 9, 6, ramp((60, 110, 50, 255), 4, 0.35))
    for _ in range(10):
        x, y = 16 + rng.randint(-7, 7), 21 + rng.randint(-4, 4)
        c.px(x, y, (60, 50, 140, 255)); c.px(x + 1, y, (100, 80, 190, 255))


def dates(c, ripe):
    bark = hx('#8b623e')
    c.poly([(13, 27), (14, 23), (14, 19), (16, 11), (20, 10),
            (19, 16), (18, 19), (17, 24), (18, 27)], bark)
    for y, x, width in ((16, 15, 4), (19, 14, 4), (22, 14, 3), (25, 14, 3)):
        c.hline(x, x + width - 1, y, hx('#5d422e'))
        c.hline(x, x + width - 2, y + 1, hx('#b18956'))
    c.hline(13, 16, 27, hx('#694932'))

    # Górne liście łapią światło, a niższe zwisają po obu stronach pnia.
    fronds = [
        ('#3d6337', [(18, 10), (22, 10), (25, 13), (24, 19), (23, 15), (20, 13)]),
        ('#4e743a', [(17, 10), (13, 11), (10, 13), (9, 18), (12, 15), (15, 14), (18, 13)]),
        ('#59824a', [(17, 11), (20, 7), (25, 7), (28, 9), (29, 13), (25, 10), (21, 10)]),
        ('#628c48', [(17, 11), (12, 7), (8, 7), (4, 10), (3, 15), (7, 12), (10, 11), (14, 12)]),
        ('#729b4c', [(18, 11), (14, 7), (14, 4), (16, 2), (16, 6), (19, 8)]),
        ('#82a954', [(17, 11), (18, 6), (22, 3), (26, 3), (22, 6), (20, 10)]),
    ]
    for color, points in fronds:
        c.poly(points, hx(color))
    for x0, y0, x1, y1 in ((8, 9, 12, 9), (5, 12, 8, 10), (22, 8, 25, 8),
                           (20, 7, 23, 4), (15, 5, 17, 8)):
        c.line(x0, y0, x1, y1, hx('#9bbf65'))
    c.line(15, 12, 19, 11, hx('#a3b965'))

    if ripe:
        for x, y in ((12, 12), (20, 12)):
            c.poly([(x, y + 1), (x + 2, y), (x + 3, y + 2),
                    (x + 2, y + 4), (x + 1, y + 3)], hx('#754126'))
            c.px(x + 1, y + 1, hx('#e4ae59'))
            c.px(x + 2, y + 2, hx('#c58742'))
            c.px(x + 1, y + 3, hx('#a7612e'))


def signpost(kind):
    """Painted shop and house signs at map scale."""
    c = Canvas(32, 48)
    wood = F.wood_pal('#6a4a2a')
    background = hx('#432d27')
    brass, cream, steel = hx('#dfa962'), hx('#ffefc4'), hx('#b5c6cf')
    dark, blue, green, red = hx('#22232f'), hx('#6ba9ad'), hx('#83b078'), hx('#c86754')

    c.shadow(10, 44, 5, 2, 80)
    c.rect(8, 8, 10, 45, wood[2])
    c.vline(8, 9, 44, wood[3])
    c.vline(10, 8, 45, wood[0])
    c.rect(8, 8, 26, 10, wood[1])
    c.hline(8, 26, 8, wood[3])
    c.vline(13, 11, 14, steel)
    c.vline(25, 11, 14, steel)
    c.poly([(11, 13), (27, 13), (29, 15), (29, 28), (27, 30), (11, 30),
            (9, 28), (9, 15)], wood[0])
    c.poly([(11, 14), (27, 14), (28, 16), (28, 27), (26, 29), (12, 29),
            (10, 27), (10, 16)], wood[3])
    c.rect(12, 16, 26, 27, background)
    for x, y in ((11, 16), (27, 16), (11, 27), (27, 27)):
        c.px(x, y, brass)

    if kind == 'inn':
        c.poly([(15, 19), (22, 19), (22, 26), (20, 27), (16, 27), (15, 25)], brass)
        c.line(22, 20, 25, 20, brass)
        c.vline(25, 20, 24, brass)
        c.line(22, 24, 25, 24, brass)
        c.poly([(14, 19), (16, 17), (20, 17), (23, 18), (22, 20), (15, 20)], cream)
        c.vline(16, 21, 25, cream)
    elif kind == 'smith':
        c.poly([(12, 22), (16, 20), (24, 20), (26, 21), (23, 23), (20, 23),
                (20, 25), (22, 26), (22, 27), (16, 27), (16, 26), (18, 24), (17, 23)], steel)
        c.hline(15, 24, 20, cream)
        c.line(18, 18, 21, 16, brass)
        c.px(21, 18, cream)
    elif kind == 'alchemist':
        c.poly([(17, 17), (21, 17), (21, 20), (25, 25), (24, 27),
                (14, 27), (13, 25), (17, 20)], steel)
        c.poly([(14, 25), (16, 23), (22, 23), (24, 25), (23, 26), (15, 26)], green)
        c.hline(17, 21, 17, cream)
        c.line(16, 24, 20, 24, cream)
        c.px(22, 21, green)
    elif kind == 'herbalist':
        c.poly([(13, 26), (15, 21), (19, 18), (25, 17), (24, 22), (21, 25),
                (17, 26)], green)
        c.line(14, 26, 23, 18, cream)
        c.line(17, 23, 17, 21, blue)
        c.line(19, 22, 22, 22, cream)
    elif kind == 'shop':
        c.vline(19, 17, 26, cream)
        c.hline(14, 24, 19, brass)
        c.line(14, 20, 12, 24, brass)
        c.line(14, 20, 16, 24, brass)
        c.line(24, 20, 22, 24, brass)
        c.line(24, 20, 26, 24, brass)
        c.hline(12, 16, 24, cream)
        c.hline(22, 26, 24, cream)
        c.hline(16, 22, 27, brass)
    elif kind == 'stable':
        c.poly([(13, 17), (16, 17), (16, 22), (18, 24), (20, 24), (22, 22), (22, 17),
                (25, 17), (25, 23), (23, 26), (20, 27), (17, 27), (14, 24), (13, 22)], steel)
        c.line(14, 18, 14, 22, cream)
        c.px(14, 20, dark)
        c.px(24, 20, dark)
        c.px(19, 26, dark)
    elif kind == 'guild':
        c.line(14, 26, 24, 17, steel)
        c.line(15, 25, 24, 17, cream)
        c.line(24, 26, 14, 17, steel)
        c.line(23, 25, 14, 17, cream)
        c.line(14, 22, 18, 26, brass)
        c.line(20, 26, 24, 22, brass)
    elif kind == 'house':
        c.rect(14, 21, 24, 27, cream)
        c.poly([(12, 21), (19, 16), (26, 21), (24, 22), (19, 19), (14, 22)], red)
        c.line(13, 21, 19, 17, brass)
        c.rect(18, 23, 20, 27, dark)
        c.px(23, 23, blue)
    else:
        c.poly([(14, 19), (21, 19), (21, 17), (26, 21), (21, 25), (21, 23), (14, 23)], brass)
        c.hline(14, 22, 20, cream)
        c.hline(15, 23, 26, steel)

    c.outline(k=0.4)
    return c


def containers():
    """Cudze schowki w domach: kufer, skrzynia kupiecka, komoda, szafa (z wariantami „_open”)."""
    for name, fn in (('trunk', trunk), ('strongbox', strongbox), ('dresser', dresser), ('wardrobe', wardrobe)):
        fn().save('objects', name); fn(True).save('objects', name + '_open')


def build(db_plants):
    n = story_props.build()
    for g in GODS:
        altar(g).save('objects', 'altar_' + g); n += 1
    lectern().save('objects', 'lectern'); campfire().save('objects', 'campfire')
    chest().save('objects', 'chest'); chest(True).save('objects', 'chest_open')
    containers()
    door().save('objects', 'door_wood'); door(open_=True).save('objects', 'door_wood_open')
    door(True).save('objects', 'door_stone'); door(True, True).save('objects', 'door_stone_open')
    ore_vein().save('objects', 'ore_vein'); ore_vein(True).save('objects', 'ore_vein_used')
    build_cascade()
    notice_board().save('objects', 'notice_board'); well().save('objects', 'well'); bed().save('objects', 'bed')
    anvil().save('objects', 'anvil'); alchemy_table().save('objects', 'alchemy_table'); fireplace().save('objects', 'fireplace'); alarm_bell().save('objects', 'alarm_bell')
    for g in list(GODS) + ['none']:
        soul_light(g).save('objects', 'soul_light_' + g); n += 1
    lanar_sigil().save('objects', 'lanar_sigil')
    death_gate_monolith(False).save('objects', 'death_gate_left')
    death_gate_monolith(True).save('objects', 'death_gate_right')
    death_gate(0, sealed=True).save('objects', 'death_gate_sealed')
    for frame in range(4):
        death_gate(frame).save('objects', 'death_gate' if frame == 0 else f'death_gate_f{frame}')
    stairs('down').save('objects', 'stairs_down'); stairs('up').save('objects', 'stairs_up'); stairs('out').save('objects', 'stairs_out')
    tower_gate(False).save('objects', 'tower_gate_stone'); tower_gate(True).save('objects', 'tower_gate_sand')
    tower_books().save('objects', 'tower_books'); vulture_nest().save('objects', 'vulture_nest')
    entrance('cave').save('objects', 'cave_entrance'); entrance('crypt').save('objects', 'crypt_entrance'); entrance('ruin').save('objects', 'ruin_entrance')
    trap().save('objects', 'trap_hidden')
    barrow_dug().save('objects', 'barrow_dug'); skull_rack().save('objects', 'skull_rack')
    barrow_dug(True).save('objects', 'barrow_restored'); skull_rack(True).save('objects', 'skull_rack_empty'); n += 2
    for k in TRAP_KINDS:
        trap_kind(k).save('objects', 'trap_' + k); n += 1
    F.statue('statue', '#9a9a9a').save('objects', 'statue')
    for k in ('inn', 'smith', 'alchemist', 'herbalist', 'shop', 'stable', 'guild', 'generic', 'house'):
        signpost(k).save('objects', 'sign_' + k); n += 1
    n += 24
    for p in db_plants:
        spr = p.get('sprite') or 'plant_' + p['id']
        plant(p['id']).save('objects', spr); plant(p['id'], True).save('objects', spr + '_used'); n += 2
    return n


# ---------------------------------------------------------------- kaskada Thadwen i krata kanałów (część 50)
def _channel(water, mud=False, spring=False):
    """Pionowy odcinek kamiennego koryta (widok z góry): obmurowanie po bokach, w środku woda albo zaschnięty muł."""
    c = Canvas(32, 32)
    stone = ramp((150, 142, 128, 255), 5, 0.3)
    for x0 in (3, 23):
        c.rect(x0, 0, x0 + 5, 31, stone[2])
        for y in range(0, 32, 8):
            c.hline(x0, x0 + 5, y, stone[0]); c.vline(x0 + 2 + (y // 8 % 2) * 2, y, y + 7, stone[1])
        c.vline(x0 + (5 if x0 == 3 else 0), 0, 31, stone[0])
    if water:
        wp = ramp((60, 130, 190, 255), 4, 0.35)
        c.rect(9, 0, 22, 31, wp[1])
        for y in range(2, 32, 6):
            c.hline(11 + (y % 3), 15 + (y % 3), y, wp[3]); c.hline(16, 19, y + 3, wp[2])
    else:
        mp = ramp((120, 96, 66, 255), 4, 0.3)
        c.rect(9, 0, 22, 31, mp[1])
        for y in range(1, 32, 5):
            c.line(10 + (y * 7) % 10, y, 12 + (y * 7) % 10, y + 2, mp[0])
        if mud:
            c.blob(15, 16, 6, 5, ramp((90, 72, 48, 255), 4, 0.3))
    if spring:
        c.rect(3, 0, 28, 10, stone[2]); c.ellipse(16, 8, 9, 6, (60, 130, 190, 255)); c.ellipse(16, 7, 5, 3, (150, 210, 240, 255))
        for k in range(3): c.px(12 + k * 4, 6 + k % 2, (230, 245, 255, 255))
    c.outline(k=0.25)
    return c


def _sluice(state):
    """Zastawka w poprzek koryta: dwa słupki z kołowrotem i deska – podniesiona (open), opuszczona (closed) albo zablokowana mułem (jam)."""
    c = _channel(state == "open", mud=state == "jam")
    w = F.wood_pal('#7a5430')
    c.rect(4, 4, 8, 27, w[2]); c.rect(23, 4, 27, 27, w[1])          # słupki
    c.thick(6, 6, 25, 6, w[3], 1); c.ellipse(16, 6, 3, 3, w[0]); c.line(16, 6, 20, 2, w[3])   # belka i kołowrót
    if state == "open":
        c.rect(9, 8, 22, 12, w[2]); c.hline(9, 22, 8, w[3])        # deska podniesiona
    else:
        c.rect(9, 15, 22, 21, w[2]); c.hline(9, 22, 15, w[3]); c.hline(9, 22, 21, w[0])   # deska w prowadnicach
        for x in (12, 16, 20): c.vline(x, 16, 20, w[1])
    if state == "jam":
        g = ramp((90, 72, 48, 255), 4, 0.3)
        c.blob(13, 13, 5, 3, g); c.blob(19, 12, 4, 3, g)
        c.line(10, 11, 21, 14, (110, 80, 40, 255)); c.line(12, 14, 18, 9, (90, 64, 34, 255))
    c.outline(k=0.3)
    return c


def drain_grate():
    """Żelazna krata w bruku nad zejściem do kanałów (widok z góry)."""
    c = Canvas(32, 32)
    stone = ramp((150, 140, 120, 255), 5, 0.3)
    c.rect(3, 5, 28, 28, stone[2]); c.rect(3, 5, 28, 6, stone[3]); c.rect(3, 27, 28, 28, stone[0])
    c.rect(7, 9, 24, 24, (24, 22, 26, 255))
    for k in range(3): c.hline(8 + k, 23 - k, 12 + k * 4, (60, 54, 48, 255))   # stopnie w ciemności
    iron = ramp((90, 92, 98, 255), 4, 0.35)
    for x in range(8, 25, 4): c.vline(x, 9, 24, iron[2]); c.px(x, 9, iron[3])
    for y in (12, 18): c.hline(7, 24, y, iron[1])
    c.line(16, 9, 18, 24, iron[1])                                             # wygięty pręt
    c.px(14, 20, (190, 40, 40, 255)); c.px(15, 21, (220, 60, 50, 255))         # czerwone pióro
    c.outline(k=0.3)
    return c


def build_cascade():
    _channel(True).save('objects', 'channel_water'); _channel(False).save('objects', 'channel_dry')
    _channel(True, spring=True).save('objects', 'channel_spring')
    for st in ('open', 'closed', 'jam'): _sluice(st).save('objects', 'sluice_' + st)
    drain_grate().save('objects', 'drain_grate')
