"""Hand-drawn details for 32×32 inventory sprites."""
from core import hx


def palette(values):
    return tuple(hx(value) for value in values.split())


STEEL = palette('343449 626a80 a9b6c8 e3eaed')
IRON = palette('34303b 575966 8b94a0 c6ccd0')
WOOD = palette('402a2b 73503c a97447 dba364')
BRASS = palette('563435 a47243 d2a45e f5d593')
BONE = palette('59414a 95786c cfb79b f5e4bd')
LEATHER = palette('31242d 563a39 885540 b07855')


def trace(c, points, color):
    for start, end in zip(points, points[1:]):
        c.line(*start, *end, color)


# Each profile gives the inside and outside edges of the upper limb as (y, x, x).
# Mirroring about the center gives both tips a matching nock and a full-height string.
BOWS = {
    'hunting_bow': (
        ((5, 9, 10), (7, 12, 14), (9, 14, 16), (12, 16, 19), (14, 17, 20), (15, 17, 20)),
        palette('4d302a 855238 b97d49 e0ad69'), LEATHER, BONE,
    ),
    'short_bow': (
        ((3, 12, 14), (5, 10, 12), (8, 11, 14), (11, 15, 18), (14, 17, 21), (15, 18, 22)),
        palette('59323c 975142 c78155 f0b77a'), palette('492831 743945 a45350 c58069'), BRASS,
    ),
    'longbow': (
        ((3, 10, 11), (5, 12, 13), (8, 15, 17), (11, 17, 19), (14, 18, 20), (15, 18, 20)),
        palette('4c322b 896344 bb9358 e5c384'), LEATHER, STEEL,
    ),
    'elven_longbow': (
        ((3, 10, 11), (5, 12, 14), (8, 16, 18), (11, 18, 20), (14, 19, 22), (15, 19, 22)),
        palette('433c33 796a45 a68f56 dcc586'), palette('243b34 405a41 65815b aac388'), BRASS,
    ),
    'drimhar_bow': (
        ((3, 9, 11), (5, 12, 15), (8, 16, 20), (11, 18, 22), (14, 19, 23), (15, 19, 23)),
        palette('443035 77503f b47c50 e0a972'), palette('2c252e 4d4245 807063 ac9a83'), IRON,
    ),
}


def bow(c, item_id):
    profile, limb, grip, fitting = BOWS.get(item_id, BOWS['hunting_bow'])
    front = [(left, y) for y, left, _ in profile]
    back = [(right, y) for y, _, right in profile]

    def mirror(edge):
        return edge + [(x, 31 - y) for x, y in reversed(edge)]

    inside, outside = mirror(front), mirror(back)
    tip_x, tip_y = inside[0]
    c.vline(tip_x, tip_y, 31 - tip_y, BONE[2])
    c.vline(tip_x, tip_y + 3, 28 - tip_y, BONE[3])
    c.poly(inside + list(reversed(outside)), limb[1])
    bevel = mirror([(max(left, right - 1), y) for y, left, right in profile])
    c.poly(inside + bevel[::-1], limb[2])
    trace(c, inside, limb[3])
    trace(c, outside, limb[0])

    _, left, right = profile[-1]
    c.poly([(left - 1, 13), (right - 1, 13), (right, 17), (right - 1, 18), (left - 1, 18)], grip[1])
    for y in (14, 16, 18):
        c.line(left - 1, y - 1, right - 1, y, grip[2])
    c.px(left - 1, 13, grip[3])
    for y in (tip_y, 31 - tip_y):
        c.line(tip_x, y, tip_x + 1, y, fitting[3])
    if item_id == 'drimhar_bow':
        c.line(16, 8, 19, 7, fitting[2])
        c.line(16, 23, 19, 24, fitting[2])
        c.px(17, 8, fitting[3])
        c.px(17, 23, fitting[3])
    elif item_id == 'elven_longbow':
        c.line(16, 9, 18, 8, grip[3])
        c.line(17, 21, 20, 22, grip[3])


def haft(c, start, end, grip=True):
    x, y = start
    c.thick(x, y, *end, WOOD[0], 4)
    c.thick(x, y, *end, WOOD[2], 2)
    c.line(x - 1, y - 1, end[0] - 1, end[1] - 1, WOOD[3])
    if grip:
        c.thick(x, y, x + 5, y - 5, LEATHER[1], 3)
        for k in (0, 2, 4):
            c.line(x + k - 1, y - k - 1, x + k + 1, y - k + 1, LEATHER[2])
        c.px(x - 1, y + 1, BRASS[2])


def collar(c, x, y, colors=IRON):
    c.line(x - 2, y - 2, x + 1, y + 1, colors[0])
    c.line(x - 2, y - 3, x + 1, y, colors[2])
    c.px(x - 2, y - 3, colors[3])


def slender_haft(c, tip, wrap=LEATHER):
    c.line(3, 28, *tip, WOOD[3])
    c.line(4, 28, tip[0] + 1, tip[1], WOOD[1])
    c.line(3, 28, 8, 23, wrap[2])
    c.line(4, 28, 8, 24, wrap[1])
    c.px(3, 28, BRASS[2])


def glaive(c):
    slender_haft(c, (23, 8))
    c.poly([(21, 12), (22, 8), (24, 5), (28, 2), (28, 5), (26, 9), (24, 11), (22, 12)], STEEL[1])
    c.poly([(22, 11), (23, 8), (25, 5), (28, 2), (27, 6), (25, 9)], STEEL[2])
    trace(c, [(28, 2), (28, 5), (26, 9), (23, 11)], STEEL[3])
    c.line(20, 12, 22, 14, STEEL[2])
    c.px(20, 12, STEEL[3])


def halberd(c):
    slender_haft(c, (24, 7))
    c.poly([(22, 9), (24, 5), (28, 2), (27, 6), (25, 8)], STEEL[2])
    trace(c, [(28, 2), (27, 5), (25, 8)], STEEL[3])
    c.poly([(24, 7), (26, 8), (29, 8), (28, 12), (26, 14), (23, 15), (24, 11), (22, 10)], STEEL[1])
    c.poly([(27, 9), (29, 8), (28, 12), (26, 14), (23, 15), (25, 13)], STEEL[2])
    trace(c, [(29, 8), (28, 12), (26, 14), (24, 14)], STEEL[3])
    c.poly([(23, 8), (19, 9), (16, 7), (17, 10), (19, 12), (22, 10)], STEEL[1])
    c.line(16, 7, 19, 10, STEEL[2])
    c.line(21, 11, 23, 13, IRON[2])
    c.px(23, 10, BRASS[2])


def great_maul(c):
    haft(c, (6, 27), (19, 12))
    c.poly([(10, 9), (14, 4), (19, 3), (26, 7), (29, 11), (27, 17), (23, 19),
            (17, 15), (11, 12)], IRON[1])
    c.poly([(10, 9), (14, 4), (19, 3), (26, 7), (21, 9), (17, 10)], IRON[2])
    c.poly([(21, 9), (26, 7), (29, 11), (27, 17), (23, 19), (20, 15)], IRON[0])
    c.poly([(23, 10), (26, 9), (28, 11), (26, 16), (23, 17), (22, 15)], IRON[2])
    trace(c, [(11, 9), (15, 5), (19, 4), (25, 7)], IRON[3])
    trace(c, [(22, 11), (21, 15), (23, 18)], IRON[3])
    c.line(12, 11, 17, 13, IRON[0])
    collar(c, 16, 17)


def tool_haft(c, start, end):
    x, y = start
    u, v = end
    c.line(x, y, u, v, WOOD[3])
    c.line(x + 1, y + 1, u + 1, v, WOOD[1])
    c.line(x + 2, y + 1, u + 2, v, WOOD[0])
    c.line(x, y, x + 5, y - 5, LEATHER[3])
    c.line(x + 1, y + 1, x + 6, y - 4, LEATHER[1])
    c.px(x, y, BRASS[2])


def ancestors_hammer(c):
    tool_haft(c, (6, 27), (21, 11))
    c.poly([(14, 8), (17, 4), (21, 6), (22, 9), (26, 10), (28, 13),
            (25, 17), (22, 16), (20, 13), (16, 12)], STEEL[1])
    c.poly([(14, 8), (17, 5), (21, 7), (19, 10), (16, 11)], STEEL[2])
    c.poly([(23, 10), (26, 11), (27, 13), (25, 16), (22, 14)], STEEL[2])
    trace(c, [(14, 8), (17, 5), (20, 6)], STEEL[3])
    c.line(24, 11, 27, 13, STEEL[3])
    trace(c, [(17, 8), (18, 8), (19, 10), (21, 9), (23, 11), (23, 13)], BRASS[2])
    c.px(18, 8, BRASS[3])
    c.px(23, 11, BRASS[3])
    c.line(17, 15, 19, 17, BRASS[2])



def pickaxe(c):
    haft(c, (8, 27), (19, 11), grip=False)
    c.poly([(5, 9), (8, 6), (12, 5), (17, 6), (21, 8), (26, 12), (29, 16), (25, 14),
            (20, 11), (15, 9), (10, 8)], IRON[1])
    c.poly([(5, 9), (8, 6), (12, 5), (17, 6), (21, 8), (26, 12), (29, 16),
            (24, 12), (20, 10), (15, 8), (10, 7)], IRON[2])
    trace(c, [(7, 7), (12, 5), (17, 6), (21, 8), (25, 11)], IRON[3])
    c.poly([(16, 7), (20, 8), (21, 10), (18, 13), (16, 12)], IRON[1])
    c.line(17, 8, 20, 9, IRON[3])
    c.px(18, 10, IRON[0])


def war_pick(c):
    tool_haft(c, (7, 27), (19, 12))
    c.poly([(13, 9), (16, 5), (20, 8), (20, 10), (25, 14), (28, 20),
            (24, 17), (21, 14), (18, 12), (15, 12)], IRON[1])
    c.poly([(13, 9), (16, 6), (19, 8), (16, 11), (14, 10)], STEEL[2])
    c.line(14, 8, 16, 6, STEEL[3])
    trace(c, [(20, 10), (23, 13), (25, 15), (28, 20)], STEEL[2])
    c.line(24, 14, 27, 18, STEEL[3])
    c.line(17, 13, 19, 15, BRASS[2])



def saber(c):
    c.poly([(9, 20), (14, 14), (20, 10), (24, 6), (28, 2), (28, 7), (25, 12),
            (21, 15), (17, 17), (12, 23)], STEEL[1])
    c.poly([(10, 20), (15, 15), (21, 11), (25, 7), (28, 2), (28, 6), (25, 11),
            (21, 14), (16, 17), (12, 22)], STEEL[2])
    trace(c, [(11, 22), (16, 17), (21, 14), (25, 11), (27, 8), (28, 3)], STEEL[3])
    c.thick(5, 27, 10, 22, LEATHER[1], 3)
    c.line(5, 27, 9, 23, LEATHER[3])
    c.poly([(6, 18), (10, 20), (13, 23), (14, 26), (11, 25), (9, 23), (7, 27), (4, 28),
            (4, 25), (6, 26), (9, 22), (7, 21)], BRASS[1])
    trace(c, [(6, 19), (10, 21), (13, 24)], BRASS[3])
    c.px(4, 27, BRASS[3])


def throwing_knives(c):
    for x, y in ((7, 23), (12, 25), (17, 27)):
        c.poly([(x, y - 5), (x + 2, y - 11), (x + 7, y - 16), (x + 7, y - 11),
                (x + 4, y - 5), (x + 2, y - 4)], STEEL[1])
        c.poly([(x + 1, y - 6), (x + 3, y - 11), (x + 7, y - 16), (x + 6, y - 11),
                (x + 3, y - 6)], STEEL[2])
        c.line(x + 2, y - 6, x + 6, y - 14, STEEL[3])
        c.line(x - 1, y, x + 2, y - 5, LEATHER[1])
        c.line(x, y, x + 3, y - 5, LEATHER[2])
        c.line(x, y - 6, x + 4, y - 4, BRASS[2])
        c.px(x - 1, y + 1, IRON[2])


def bone_club(c):
    haft(c, (7, 27), (20, 13))
    c.poly([(13, 15), (12, 11), (14, 7), (18, 5), (22, 5), (25, 6), (21, 7),
            (18, 10), (18, 14), (16, 17)], BONE[2])
    trace(c, [(13, 12), (15, 8), (18, 6), (23, 6)], BONE[3])
    c.poly([(17, 16), (17, 12), (20, 10), (25, 10), (28, 12), (29, 15), (26, 13),
            (22, 13), (21, 17), (19, 19)], BONE[1])
    c.poly([(18, 14), (20, 11), (25, 11), (28, 13), (24, 12), (21, 13), (19, 16)], BONE[2])
    c.line(20, 11, 25, 11, BONE[3])
    trace(c, [(13, 13), (16, 13), (19, 16), (19, 18)], LEATHER[1])
    trace(c, [(14, 12), (17, 13), (20, 16)], LEATHER[3])
    c.line(14, 16, 17, 18, LEATHER[2])


def arquebus(c):
    stock = palette('3d2933 754738 aa6945 d99a5c')
    c.poly([(3, 23), (7, 22), (11, 17), (19, 13), (28, 9), (28, 12), (21, 16),
            (16, 19), (13, 22), (10, 23), (7, 27), (3, 28)], stock[1])
    c.poly([(4, 24), (8, 23), (12, 18), (18, 15), (25, 12), (22, 15),
            (16, 18), (12, 21), (9, 22), (6, 26), (4, 27)], stock[2])
    trace(c, [(4, 24), (7, 23), (11, 19), (15, 17)], stock[3])
    c.poly([(10, 17), (15, 13), (27, 7), (29, 7), (29, 9), (26, 11),
            (16, 16), (12, 19)], IRON[1])
    trace(c, [(11, 17), (15, 14), (26, 8), (28, 7)], STEEL[2])
    c.line(27, 7, 29, 9, STEEL[3])
    c.line(24, 9, 25, 11, BRASS[2])
    c.line(19, 12, 20, 14, BRASS[2])
    trace(c, [(11, 20), (13, 22), (15, 21), (16, 19)], BRASS[2])
    c.poly([(12, 17), (15, 15), (17, 16), (15, 19), (12, 20)], BRASS[1])
    c.px(14, 17, BRASS[3])
    c.line(3, 24, 3, 27, IRON[2])


def tigarus_key(c):
    gold = palette('602932 ab5a37 e79549 ffda80')
    c.poly([(5, 24), (17, 13), (20, 16), (13, 23), (14, 25), (12, 27), (10, 25),
            (8, 28), (5, 28)], gold[1])
    trace(c, [(6, 25), (15, 16), (18, 14)], gold[3])
    trace(c, [(6, 27), (8, 27), (10, 24), (12, 26)], gold[2])
    c.poly([(16, 11), (17, 7), (20, 7), (22, 3), (24, 6), (27, 6), (27, 9),
            (29, 11), (27, 13), (27, 16), (24, 16), (21, 19), (19, 17), (16, 17), (17, 14)], gold[1])
    c.poly([(17, 11), (18, 8), (21, 8), (22, 5), (24, 7), (26, 7), (26, 10),
            (28, 11), (26, 13), (26, 15), (23, 15), (21, 17), (19, 16), (18, 16), (18, 13)], gold[2])
    c.poly([(19, 11), (22, 8), (25, 10), (25, 13), (22, 16), (19, 14)], gold[0])
    c.poly([(20, 12), (22, 9), (24, 11), (23, 14), (21, 15)], hx('ff9051'))
    c.px(21, 11, gold[3])
    trace(c, [(17, 12), (18, 8), (21, 8), (22, 5)], gold[3])
    c.px(26, 12, gold[3])


def raw_meat(c):
    red = palette('73283f a1384e d85560 f17b7a')
    fat = palette('a96160 d88e7e f3b6a0 ffe1c4')
    c.poly([(4, 18), (5, 14), (9, 11), (15, 10), (20, 7), (25, 8), (28, 11), (28, 16),
            (25, 20), (20, 22), (16, 25), (10, 25), (6, 23)], red[0])
    c.poly([(4, 17), (6, 13), (10, 11), (15, 10), (20, 7), (25, 8), (28, 11), (27, 15),
            (23, 19), (19, 20), (15, 23), (10, 23), (6, 21)], fat[1])
    c.poly([(6, 17), (7, 14), (11, 12), (16, 11), (20, 9), (24, 9), (26, 11), (25, 15),
            (22, 17), (18, 18), (15, 21), (10, 22), (7, 20)], red[2])
    c.poly([(7, 16), (12, 13), (16, 13), (21, 11), (24, 11), (23, 13),
            (18, 15), (14, 18), (9, 19)], red[3])
    trace(c, [(6, 14), (10, 11), (15, 10), (20, 7), (24, 8)], fat[3])
    trace(c, [(9, 19), (12, 16), (16, 16), (18, 14), (21, 13)], fat[2])
    c.line(21, 15, 24, 14, red[1])
    c.px(12, 20, fat[3])


def cooked_meat(c):
    roast = palette('582d31 8a4636 bd7043 e6aa65')
    c.poly([(18, 14), (22, 10), (22, 7), (24, 6), (26, 7), (26, 9), (29, 10),
            (29, 12), (27, 14), (24, 13), (21, 17)], BONE[2])
    trace(c, [(20, 14), (23, 11), (23, 8), (24, 7)], BONE[3])
    c.line(25, 11, 28, 11, BONE[3])
    c.poly([(4, 20), (5, 16), (9, 12), (15, 11), (19, 12), (22, 15), (22, 19), (19, 24),
            (14, 26), (9, 25), (6, 24)], roast[0])
    c.poly([(5, 19), (7, 15), (10, 13), (15, 12), (19, 13), (21, 16), (20, 20),
            (17, 23), (13, 24), (8, 23), (6, 22)], roast[1])
    c.poly([(6, 18), (9, 14), (13, 13), (17, 13), (19, 15), (18, 19),
            (14, 21), (10, 21), (7, 20)], roast[2])
    trace(c, [(7, 17), (9, 15), (13, 14), (16, 14)], roast[3])
    for x, y in ((10, 16), (13, 16), (16, 16)):
        c.line(x, y, x + 2, y + 3, roast[0])
    c.px(12, 21, roast[3])


OBSIDIAN = palette('2c243a 493955 766382 b5a3c4')
FROST = palette('273a61 3b6890 80bcd9 ddffff')


def morgras_ripper(c):
    slender_haft(c, (24, 7))
    c.poly([(16, 7), (18, 4), (22, 3), (23, 5), (27, 5), (28, 8), (25, 9),
            (25, 11), (22, 11), (20, 14), (18, 14), (19, 11), (16, 11), (17, 9)], OBSIDIAN[1])
    c.poly([(16, 7), (18, 4), (22, 3), (21, 5), (18, 7), (19, 9), (17, 10)], OBSIDIAN[2])
    trace(c, [(16, 7), (18, 5), (21, 4)], OBSIDIAN[3])
    trace(c, [(17, 11), (19, 11), (18, 14)], OBSIDIAN[3])
    c.poly([(20, 7), (23, 6), (26, 8), (23, 10), (20, 9)], OBSIDIAN[0])
    c.line(22, 6, 26, 9, LEATHER[3])
    c.line(21, 8, 25, 10, LEATHER[2])


def lodowy_kat(c):
    slender_haft(c, (23, 9), FROST)
    c.line(5, 27, 22, 10, FROST[1])
    c.line(6, 26, 22, 10, FROST[2])
    c.poly([(21, 9), (17, 8), (13, 5), (11, 2), (16, 3), (21, 5), (23, 6),
            (26, 5), (29, 6), (28, 9), (26, 11), (29, 15), (29, 19), (25, 16),
            (23, 12), (20, 12)], FROST[1])
    c.poly([(11, 2), (16, 3), (20, 5), (23, 7), (21, 8), (17, 7), (14, 5)], FROST[2])
    c.poly([(24, 8), (26, 9), (26, 12), (29, 15), (29, 18), (26, 15), (24, 12)], FROST[2])
    trace(c, [(11, 2), (15, 3), (20, 5)], FROST[3])
    trace(c, [(27, 6), (29, 6), (28, 8)], FROST[3])
    trace(c, [(27, 13), (29, 16), (29, 18)], FROST[3])
    c.px(26, 7, FROST[0])
    c.px(26, 6, FROST[3])


def morgras_sword(c):
    c.thick(5, 27, 13, 19, LEATHER[1], 3)
    c.line(4, 26, 11, 19, LEATHER[3])
    # The body ends square across the blade; the inset chips form its two teeth rows.
    body = [(9, 18), (23, 4), (29, 10), (15, 24)]
    c.poly(body, WOOD[1])
    c.poly([(10, 18), (23, 5), (27, 9), (14, 22)], WOOD[2])
    c.line(11, 18, 24, 5, WOOD[3])
    c.line(14, 20, 26, 8, WOOD[1])
    for x, y in ((11, 16), (15, 12), (19, 8), (22, 4)):
        c.poly([(x-2, y+1), (x-1, y-2), (x+1, y-2), (x+2, y+1)], OBSIDIAN[1])
        c.line(x-1, y-2, x+1, y-2, OBSIDIAN[3])
        c.poly([(x+3, y+5), (x+5, y+3), (x+7, y+4), (x+6, y+6), (x+5, y+7)], OBSIDIAN[1])
        c.line(x+5, y+3, x+7, y+4, OBSIDIAN[2])
    c.line(9, 19, 14, 24, BRASS[2])


def cudgel(c):
    haft(c, (7, 26), (24, 8))
    c.poly([(14, 16), (20, 7), (24, 4), (27, 6), (28, 9), (25, 13), (18, 19)], WOOD[2])
    trace(c, [(15, 15), (20, 9), (24, 5)], WOOD[3])
    c.poly([(22, 6), (24, 4), (27, 6), (28, 9), (26, 11), (24, 10)], IRON[1])
    c.line(23, 6, 26, 9, IRON[3])
    c.line(19, 11, 23, 15, IRON[2])
    c.line(18, 12, 22, 16, IRON[0])
    c.px(23, 11, BRASS[2])


def giant_club(c):
    c.poly([(3, 27), (10, 19), (19, 6), (23, 3), (28, 5), (29, 9), (25, 14),
            (17, 20), (10, 25), (6, 29)], WOOD[1])
    c.poly([(4, 27), (11, 19), (19, 7), (23, 4), (27, 5), (26, 9), (20, 15),
            (15, 19), (9, 25), (6, 28)], WOOD[2])
    trace(c, [(5, 26), (10, 21), (15, 16), (19, 11), (22, 8)], WOOD[3])
    c.poly([(20, 6), (23, 3), (28, 5), (29, 8), (26, 11), (23, 9)], BRASS[1])
    c.line(22, 6, 26, 7, WOOD[3])
    c.poly([(16, 10), (18, 8), (22, 12), (25, 14), (23, 17), (19, 15)], IRON[1])
    trace(c, [(17, 10), (19, 12), (23, 15)], IRON[3])
    c.poly([(9, 20), (11, 17), (16, 22), (13, 24)], IRON[0])
    c.line(10, 20, 13, 23, IRON[2])
    c.px(20, 13, BRASS[2])
    c.px(23, 15, BRASS[2])


def golden_willow_staff(c):
    gold = palette('543b32 96603c c4914c f5d17b')
    amber = palette('794037 b76736 ef9b45 ffe2a1')
    trace(c, [(5,28), (9,24), (10,21), (15,18), (18,14), (21,13), (24,8)], gold[0])
    for a,b in (((5,28),(10,22)), ((10,22),(15,19)), ((15,19),(20,13)), ((20,13),(24,9))):
        c.thick(*a,*b,gold[1],3)
    trace(c, [(4,27),(9,22),(14,18),(17,14),(21,12),(23,8)], gold[3])
    c.poly([(17,10),(19,6),(22,4),(27,4),(29,7),(27,12),(23,14),(19,13)], gold[1])
    c.poly([(20,9),(22,5),(26,4),(28,7),(26,11),(23,12)], amber[2])
    c.poly([(21,8),(23,5),(26,5),(26,7),(23,9)], amber[3])
    trace(c, [(20,13),(17,11),(17,7),(19,4),(22,2)], gold[2])
    trace(c, [(23,13),(27,12),(29,9)], gold[3])
    c.line(12, 21, 14, 23, LEATHER[2])
    c.line(13, 19, 15, 21, LEATHER[3])


def spear(c):
    slender_haft(c, (23, 8))
    c.poly([(20, 12),(21, 8),(24, 5),(29, 2),(27, 8),(24, 11),(22, 12)], STEEL[1])
    c.poly([(21, 10),(24, 5),(29, 2),(26, 7),(23, 9)], STEEL[2])
    trace(c,[(21,10),(24,6),(28,3)],STEEL[3])
    c.line(20,12,22,14,STEEL[1])
    c.px(21,12,BRASS[3])


def bone_spear(c):
    slender_haft(c, (22, 9))
    c.poly([(19, 13),(20, 8),(22, 5),(27, 3),(29, 2),(28, 7),(25, 10),
            (23, 14),(21, 15)], BONE[1])
    c.poly([(20, 11),(21, 8),(23, 5),(27, 4),(29, 2),(27, 7),(23, 10),(22, 13)], BONE[2])
    trace(c,[(20,10),(22,7),(25,5),(29,2)],BONE[3])
    c.line(21, 10, 23, 8, BRASS[1])
    c.line(19,12,22,14,LEATHER[3])
    c.line(18,14,20,16,LEATHER[2])
    c.px(19,13,BONE[3])


def dawn_mace(c):
    brass = palette('68534e ad885a e6c589 fff0b2')
    glint = hx('fffae0')
    c.line(6, 28, 19, 13, WOOD[0])
    c.line(7, 28, 20, 13, WOOD[1])
    c.line(6, 27, 18, 14, WOOD[3])
    c.line(6, 28, 8, 29, brass[2])
    c.px(7, 28, brass[3])
    c.line(16, 16, 18, 18, brass[1])
    c.px(17, 16, brass[3])

    # The small pearl-brass head and its light retain the original mace's silhouette.
    c.poly([(16, 9), (17, 7), (19, 7), (20, 5), (22, 6), (23, 7), (26, 7),
            (26, 9), (24, 10), (27, 12), (26, 14), (23, 13), (22, 16),
            (20, 16), (20, 13), (17, 15), (15, 13), (18, 11)], brass[1])
    c.poly([(16, 9), (19, 8), (21, 6), (22, 8), (25, 8), (23, 10), (26, 12),
            (24, 12), (22, 11), (22, 15), (21, 15), (20, 12), (17, 14), (18, 11)], brass[3])
    c.line(19, 9, 22, 9, glint)
    c.px(20, 10, glint)
    c.px(23, 10, brass[2])
    for x, y, color in ((14, 8, brass[1]), (16, 5, brass[2]), (20, 3, glint),
                        (24, 4, brass[2]), (28, 6, brass[1]), (29, 10, brass[2]),
                        (28, 15, brass[1]), (25, 17, brass[2]), (22, 19, brass[1])):
        c.px(x, y, color)


def battle_axe(c):
    slender_haft(c, (25, 6))
    c.poly([(11, 9), (15, 5), (21, 3), (22, 4), (20, 6), (19, 8),
            (21, 10), (19, 12), (17, 15), (16, 18), (13, 16), (11, 13)], STEEL[1])
    c.poly([(11, 9), (15, 5), (21, 3), (20, 5), (16, 8), (14, 11),
            (14, 14), (16, 17), (16, 18), (13, 16), (11, 13)], STEEL[2])
    trace(c, [(21, 3), (15, 5), (11, 9), (11, 13), (15, 17)], STEEL[3])
    c.line(17, 9, 20, 10, STEEL[2])
    c.poly([(19, 10), (22, 7), (24, 9), (21, 12)], IRON[0])
    c.line(20, 10, 22, 8, IRON[2])
    c.line(21, 11, 23, 9, IRON[1])
    c.px(21, 10, BRASS[2])


def red_steel_axe(c):
    crimson = palette('512944 973d4b d66f59 ffc28c')
    slender_haft(c, (25, 6))
    c.poly([(11, 9), (15, 5), (20, 3), (22, 4), (21, 6), (25, 9),
            (29, 8), (29, 12), (26, 16), (22, 18), (20, 17), (22, 14),
            (22, 11), (19, 9), (16, 11), (15, 14), (12, 13)], crimson[1])
    c.poly([(11, 9), (15, 5), (20, 3), (20, 5), (16, 7),
            (14, 10), (15, 13), (13, 13)], crimson[2])
    c.poly([(28, 9), (29, 8), (29, 12), (26, 16), (22, 18),
            (21, 17), (25, 15), (27, 12)], crimson[2])
    trace(c, [(20, 3), (15, 5), (11, 9), (12, 12)], crimson[3])
    trace(c, [(29, 8), (29, 11), (26, 15), (22, 17)], crimson[3])
    c.poly([(19, 7), (22, 6), (25, 9), (23, 11), (20, 10)], BRASS[1])
    c.line(20, 7, 22, 7, BRASS[3])
    c.px(23, 9, BRASS[2])


def knife(c):
    c.poly([(11, 19), (15, 14), (21, 9), (26, 7), (25, 11),
            (21, 15), (16, 19), (13, 21)], IRON[1])
    c.poly([(12, 19), (16, 14), (21, 10), (25, 8), (24, 11),
            (20, 14), (15, 19)], STEEL[2])
    trace(c, [(13, 20), (17, 17), (22, 13), (25, 9)], STEEL[3])
    c.poly([(5, 25), (11, 18), (14, 21), (8, 28), (6, 28)], WOOD[1])
    c.line(6, 25, 11, 19, WOOD[2])
    c.px(8, 24, BRASS[3])
    c.px(11, 21, BRASS[2])


def smith_hammer(c):
    tool_haft(c, (6, 27), (20, 11))
    c.poly([(13, 8), (17, 4), (20, 6), (23, 10), (27, 12),
            (24, 16), (21, 14), (18, 12), (15, 11)], IRON[1])
    c.poly([(13, 8), (17, 4), (19, 6), (16, 10)], STEEL[2])
    c.poly([(20, 8), (23, 10), (27, 12), (23, 14), (19, 11)], IRON[2])
    c.line(13, 8, 17, 4, STEEL[3])
    c.line(21, 11, 26, 12, STEEL[2])
    c.px(23, 13, IRON[0])
