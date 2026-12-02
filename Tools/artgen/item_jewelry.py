"""Distinct silhouettes for the worn pendants and the refugee keepsake."""
from core import hx
from divine_marks import golden_willow, ice_wings
from item_details import BONE, BRASS, FROST, IRON, STEEL, WOOD, palette, trace

AMBER = palette('633840 a85837 e59442 ffe3a1')
LEAF = palette('304b42 4d7450 83a65e d0e2a4')
FIRE = palette('612942 a94345 f37e48 fff0a3')
RIBBON = palette('512640 86344e c04f62 ee9592')


def cord(c, colors=BRASS, knot_y=13):
    trace(c, [(6, 4), (9, 8), (12, 10), (16, knot_y)], colors[1])
    trace(c, [(16, knot_y), (21, 10), (24, 8), (26, 4)], colors[0])
    c.line(7, 5, 12, 10, colors[2])
    c.line(22, 9, 25, 5, colors[2])
    c.px(16, knot_y - 1, colors[3])


def drop(c, x, y, colors):
    c.poly([(x, y-6), (x+2, y-2), (x+4, y+1), (x+4, y+3),
            (x+2, y+5), (x-2, y+5), (x-4, y+3), (x-4, y+1), (x-2, y-2)], colors[1])
    c.poly([(x, y-4), (x, y-1), (x-1, y+1), (x, y+4), (x-2, y+4),
            (x-3, y+2), (x-2, y)], colors[2])
    c.line(x-2, y+1, x-2, y+2, colors[3])


def amber(c):
    cord(c)
    c.poly([(16, 11), (20, 13), (24, 18), (23, 24), (20, 28), (14, 29),
            (10, 26), (8, 21), (10, 15)], BRASS[1])
    c.poly([(16, 13), (19, 15), (22, 19), (21, 23), (18, 27), (14, 27),
            (11, 24), (10, 21), (12, 16)], AMBER[2])
    c.poly([(20, 17), (22, 20), (20, 25), (17, 27), (16, 25),
            (18, 22), (17, 19)], AMBER[1])
    trace(c, [(12, 21), (13, 17), (16, 15)], AMBER[3])
    c.px(14, 23, AMBER[3])
    c.px(18, 20, AMBER[0])
    c.px(19, 21, AMBER[1])


def vinri(c):
    cord(c, FROST)
    outer = [(9, 14), (13, 12), (19, 12), (23, 15), (25, 20), (23, 25),
             (19, 28), (12, 28), (8, 25), (7, 19), (9, 14)]
    c.thick(14, 12, 18, 12, STEEL[2], 2)
    trace(c, outer, FROST[2])
    trace(c, [(8, 19), (10, 15), (14, 13), (19, 13), (23, 16)], FROST[3])
    drop(c, 16, 21, FROST)


def tigarus(c):
    cord(c, BRASS)
    c.poly([(5, 20), (8, 15), (12, 13), (14, 15), (17, 10), (20, 15), (24, 14),
            (27, 18), (28, 20), (25, 24), (20, 27), (12, 27), (7, 24)], FIRE[1])
    c.poly([(6, 20), (10, 16), (14, 15), (17, 12), (19, 16), (24, 16), (27, 20),
            (24, 23), (19, 26), (13, 26), (8, 23)], FIRE[2])
    c.poly([(9, 20), (13, 17), (18, 16), (23, 18), (25, 20), (22, 23),
            (18, 24), (13, 23)], FIRE[0])
    trace(c, [(9, 20), (13, 17), (18, 16), (23, 18), (25, 20)], FIRE[3])
    c.ellipse(17, 20, 3, 3, AMBER[2])
    c.line(17, 18, 17, 22, FIRE[0])
    c.px(16, 19, FIRE[3])


def pansus(c):
    cord(c, WOOD)
    c.poly([(8, 14), (12, 12), (20, 12), (24, 14), (27, 16), (27, 25),
            (24, 28), (8, 28), (5, 25), (5, 17)], WOOD[1])
    c.poly([(9, 15), (13, 13), (20, 13), (25, 16), (25, 24), (23, 26),
            (9, 26), (7, 24), (7, 17)], WOOD[0])
    trace(c, [(6, 22), (6, 17), (9, 14), (14, 13)], WOOD[2])
    golden_willow(c, 16, 20, 0.8, AMBER[3])



def buaan(c):
    air = palette('394853 577c8a 97beb9 e3f5d6')
    cord(c, air)
    path = [(10, 16), (12, 13), (18, 12), (23, 14), (25, 17), (23, 20),
            (17, 22), (12, 21), (9, 19), (9, 16), (14, 15), (18, 16),
            (19, 18), (16, 19)]
    for start, end in zip(path, path[1:]):
        c.thick(*start, *end, air[1], 2)
    trace(c, path, air[3])
    trace(c, [(22, 20), (22, 23), (19, 25), (14, 26), (16, 28)], air[2])
    c.px(16, 28, air[3])


def orillan(c):
    cord(c, STEEL)
    c.line(16, 12, 16, 17, STEEL[2])
    c.px(16, 15, FROST[3])
    ice_wings(c, 16, 19, 1, FROST[2])
    for side in (-1, 1):
        trace(c, [(16 + side * 10, 11), (16 + side * 7, 15), (16 + side * 5, 16)], FROST[3])
        c.line(16 + side * 9, 18, 16 + side * 5, 21, FROST[3])
        c.px(16 + side * 3, 24, FROST[3])



def lanar_eye(c):
    crystal = palette('193552 286c9c 6ccbe9 ddfaff')
    cord(c, STEEL)
    c.poly([(16, 10), (22, 13), (25, 18), (22, 23), (16, 29),
            (10, 25), (7, 20), (10, 14)], crystal[1])
    c.poly([(16, 11), (16, 17), (12, 20), (10, 24), (8, 20),
            (11, 15)], crystal[2])
    trace(c, [(11, 15), (16, 11), (21, 14)], crystal[3])
    c.poly([(9, 20), (14, 17), (19, 17), (23, 19), (19, 22),
            (15, 23)], crystal[0])
    trace(c, [(10, 20), (14, 18), (19, 18), (22, 19)], crystal[3])
    c.line(16, 18, 16, 21, FROST[2])
    c.px(16, 19, FROST[3])


def ash_feather(c):
    cord(c, WOOD)
    c.poly([(13, 15), (19, 12), (23, 12), (25, 15), (25, 20), (20, 25),
            (12, 28), (8, 26), (8, 23)], IRON[0])
    c.poly([(10, 23), (14, 18), (16, 16), (21, 14), (23, 15), (22, 19),
            (18, 20), (19, 22), (16, 24), (11, 26)], BONE[2])
    c.poly([(20, 14), (23, 13), (24, 15), (22, 18), (19, 18)], FIRE[2])
    trace(c, [(10, 26), (15, 21), (21, 15)], BONE[3])
    c.px(22, 14, FIRE[3])


def arenda(c):
    cord(c, LEAF)
    c.poly([(9, 17), (13, 12), (19, 12), (23, 15), (24, 21),
            (22, 26), (17, 29), (11, 27), (8, 23)], WOOD[1])
    c.poly([(10, 18), (14, 14), (19, 13), (22, 16), (22, 21),
            (18, 25), (12, 25), (10, 22)], WOOD[2])
    trace(c, [(9, 18), (12, 14), (17, 13), (21, 15)], LEAF[3])
    trace(c, [(12, 25), (15, 21), (19, 19), (20, 15)], STEEL[3])
    trace(c, [(9, 21), (10, 25), (14, 28), (19, 27), (23, 23), (24, 19)], LEAF[2])
    c.poly([(19, 23), (24, 21), (25, 24), (22, 26)], LEAF[1])
    c.px(23, 23, LEAF[3])


def ancestor_stone(c):
    ruby = palette('4f233b 942344 d3435f ffaa9b')
    cord(c, WOOD)
    c.poly([(10, 15), (13, 11), (19, 11), (23, 15), (24, 22), (20, 27),
            (15, 29), (10, 25), (8, 20)], ruby[0])
    c.poly([(10, 16), (13, 12), (19, 12), (22, 16), (22, 22), (19, 26),
            (15, 27), (10, 24), (9, 20)], ruby[1])
    c.poly([(10, 16), (13, 12), (18, 13), (19, 18), (15, 23), (10, 21)], ruby[2])
    trace(c, [(10, 17), (13, 13), (17, 13)], ruby[3])
    c.line(19, 18, 22, 20, ruby[3])
    c.line(18, 25, 21, 22, ruby[2])
    c.px(13, 17, ruby[0])
    c.px(16, 16, ruby[0])



def refugee(c):
    cord(c, WOOD, knot_y=15)
    outline = [(12, 16), (16, 14), (20, 16), (22, 20), (20, 24),
               (16, 26), (12, 24), (10, 20), (12, 16)]
    trace(c, outline, BRASS[2])
    c.line(11, 19, 12, 16, BRASS[3])
    c.poly([(16, 17), (19, 21), (17, 23), (15, 23), (13, 21)], FROST[1])
    c.line(15, 20, 15, 21, FROST[3])


def arena_medal(c):
    gold = palette('693529 a96a25 f2bb39 fff18d')
    c.poly([(7, 4), (10, 4), (17, 15), (14, 17), (11, 12)], RIBBON[2])
    c.poly([(25, 4), (22, 4), (15, 15), (18, 17), (21, 12)], RIBBON[1])
    c.line(8, 4, 15, 15, RIBBON[3])
    c.ellipse(16, 21, 9, 8, gold[1])
    c.ellipse(16, 20, 8, 7, gold[2])
    trace(c, [(9, 20), (10, 16), (14, 14), (19, 14)], gold[3])
    c.poly([(11, 23), (14, 20), (15, 17), (18, 17), (21, 19),
            (18, 19), (17, 21), (18, 24), (15, 23), (12, 25)], IRON[0])
    c.px(17, 18, gold[3])
    for x, y in ((9, 21), (11, 24), (13, 26), (19, 26), (21, 24), (23, 21)):
        c.px(x, y, gold[0])
        c.px(x, y - 1, gold[3])


def golden_arrow(c):
    cord(c)
    c.poly([(16, 11), (18, 15), (21, 17), (23, 23), (17, 20),
            (17, 28), (15, 28), (15, 21), (9, 23), (11, 17), (14, 15)], BRASS[1])
    c.poly([(16, 12), (16, 27), (15, 27), (15, 20), (11, 21), (12, 17)], AMBER[2])
    trace(c, [(11, 21), (12, 17), (16, 12), (19, 17)], AMBER[3])
    c.line(16, 16, 19, 20, BRASS[2])


ART = {
    'amber_amulet': amber,
    'symbol_vinri': vinri,
    'symbol_tigarus': tigarus,
    'symbol_pansus': pansus,
    'symbol_buaan': buaan,
    'symbol_orillan': orillan,
    'lanar_eye': lanar_eye,
    'ash_feather': ash_feather,
    'arenda_amulet': arenda,
    'ancestor_stone': ancestor_stone,
    'refugee_amulet': refugee,
    'arena_champion_medal': arena_medal,
    'festival_golden_arrow': golden_arrow,
}

