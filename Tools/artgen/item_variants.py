"""Inventory redraws for armor, supplies, ammunition and ingredients."""
from core import hx
from item_details import BONE, BRASS, FROST, IRON, OBSIDIAN, STEEL, WOOD, palette, trace

LINEN = palette('675465 a89894 dcd2bb fff3d8')
BLUE = palette('263659 365c91 659ed3 c8e7f6')
FLAME = palette('5b3040 ab4638 f18743 ffe681')
GREEN = palette('34384a 527164 8ab38b d1f2ba')
RED_STEEL = palette('43243a 85364d c45b58 fba881')
TEAL = palette('2c4655 407d80 76baa6 d6efd8')


def bandage(c):
    c.poly([(7, 18), (14, 14), (22, 16), (21, 21), (26, 22), (28, 26),
            (21, 27), (15, 23), (9, 24), (5, 21)], LINEN[1])
    c.poly([(9, 19), (15, 17), (21, 17), (19, 21), (25, 23), (27, 25),
            (21, 25), (16, 22), (10, 23), (6, 21)], LINEN[2])
    trace(c, [(10, 21), (15, 20), (20, 23), (25, 24)], LINEN[3])
    c.poly([(5, 11), (11, 6), (19, 7), (22, 10), (22, 17), (18, 21), (11, 21),
            (5, 17)], LINEN[2])
    c.poly([(13, 11), (19, 7), (22, 10), (22, 17), (18, 21), (13, 21)], LINEN[1])
    c.poly([(5, 10), (10, 6), (15, 6), (19, 9), (19, 13), (15, 17), (9, 17),
            (5, 14)], LINEN[3])
    trace(c, [(8, 11), (11, 9), (15, 9), (16, 11), (14, 14), (10, 14), (9, 12), (12, 11)], LINEN[1])
    c.line(20, 12, 20, 16, LINEN[2])
    c.px(7, 12, LINEN[2])


def bread(c):
    crust = palette('683440 a95839 d18642 f3bd6c')
    c.poly([(3, 20), (4, 15), (9, 10), (15, 8), (23, 8), (27, 11), (29, 16),
            (26, 21), (20, 24), (12, 25), (6, 24)], crust[1])
    c.poly([(4, 18), (7, 13), (12, 10), (18, 9), (23, 9), (27, 12), (27, 16),
            (22, 20), (15, 22), (8, 22), (5, 21)], crust[2])
    trace(c, [(4, 17), (7, 13), (12, 10), (18, 9), (23, 9)], crust[3])
    for x, y in ((10, 14), (15, 12), (21, 11)):
        trace(c, [(x, y), (x+1, y+1), (x+2, y+4), (x+2, y+5)], crust[0])
        c.line(x+2, y+1, x+3, y+4, crust[3])
    trace(c, [(8, 23), (12, 24), (19, 23), (24, 21)], crust[0])


def bottle(c, liquid, style='round', glass=BLUE):
    profiles = {
        'round': [(19, 9),(23, 12),(25, 16),(25, 22),(22, 26),(17, 28),(11, 27),(7, 24),(6, 19),(7, 14),(12, 10)],
        'tall': [(19, 9),(22, 13),(22, 24),(20, 28),(12, 28),(9, 25),(9, 13),(12, 10)],
        'wide': [(20, 9),(25, 12),(27, 16),(27, 24),(23, 28),(9, 28),(5, 24),(5, 15),(8, 11),(12, 9)],
        'square': [(20, 9),(24, 12),(24, 24),(21, 27),(10, 27),(7, 24),(7, 13),(12, 9)],
    }
    shape = [(12, 5), (19, 5), *profiles[style]]
    c.poly(shape, glass[1])
    c.line(13, 7, 13, 11, glass[3])
    c.line(14, 9, 11, 12, glass[2])
    mask = c.mask_poly(shape)
    mask[:15] = False
    c.shaded(mask, liquid, dither=False)
    trace(c, [(8 if style != 'tall' else 10, 17), (11, 15), (15, 16), (19, 15), (21, 16)], liquid[3])
    c.rect(12, 3, 19, 6, BRASS[1])
    c.hline(12, 18, 3, BRASS[3])
    c.line(13, 4, 13, 5, BRASS[2])
    c.hline(13, 19, 7, glass[2])
    trace(c, [(10, 18), (10, 21), (12, 24)], glass[3])
    c.px(13, 25, glass[2])


def blekitnik(c, cask=False):
    mead = palette('65413d a56837 d29a49 f4cf78')
    bottle(c, mead, 'wide' if cask else 'tall')
    if cask:
        c.poly([(22, 11), (26, 9), (29, 11), (29, 16), (26, 19), (26, 16),
                (27, 14), (27, 12), (25, 12), (24, 13)], BLUE[1])
        c.line(24, 11, 27, 10, BLUE[3])
        c.line(28, 12, 28, 15, BLUE[2])
    trace(c, [(11, 20), (15, 19), (18, 20), (21, 19), (24 if cask else 21, 17)], BLUE[2])
    c.poly([(14, 21), (16, 19), (18, 21), (18, 23), (16, 25), (14, 23)], BLUE[1])
    c.line(14, 21, 17, 21, BLUE[3])
    c.px(16, 23, BLUE[3])


def alchemical_fire(c):
    bottle(c, FLAME, 'square', palette('443145 6e4b54 ae7b70 f3d8bd'))
    c.poly([(13, 23), (11, 20), (13, 16), (15, 19), (17, 13), (21, 18),
            (21, 22), (18, 25), (15, 25)], FLAME[1])
    c.poly([(13, 21), (14, 18), (15, 21), (18, 16), (20, 21), (18, 24), (15, 24)], FLAME[3])
    c.line(19, 4, 23, 6, BRASS[1])
    c.px(23, 6, FLAME[3])
    c.px(24, 4, FLAME[2])


def foam(c):
    bottle(c, TEAL, 'round')
    for x, y, r in ((10, 18, 3), (15, 15, 4), (22, 17, 3), (19, 21, 4), (15, 23, 2)):
        c.ellipse(x, y, r, r, TEAL[1])
        c.ellipse(x-1, y-1, r-1, r-1, TEAL[3])
        c.px(x, y, FROST[2])
    c.px(19, 11, TEAL[3])
    c.px(22, 9, FROST[2])


def ammo(c, item_id):
    family, _, variant = item_id.partition('_')
    arrows = family == 'arrows'
    stone = OBSIDIAN if variant == 'obsidian' else STEEL if variant in ('bodkin', 'steel') else IRON
    feathers = RED_STEEL if variant == 'kurhaniec' else LINEN if arrows else BLUE
    shafts = (((5,25),(19,5)), ((10,27),(25,7))) if arrows else (
        ((5,22),(17,9)), ((10,25),(22,12)), ((15,28),(27,15)))
    if variant == 'obsidian':
        shafts = (((5,25),(19,5)), ((12,27),(26,8))) if arrows else (((7,22),(19,9)), ((13,28),(26,15)))
    elif variant == 'steel':
        shafts = (((5,23),(17,9)), ((14,26),(27,12)))
    for (x,y), (u,v) in shafts:
        c.line(x, y, u-2, v+3, WOOD[3])
        if not arrows:
            c.line(x+1, y+1, u-1, v+3, WOOD[1])
        if variant == 'bodkin':
            c.poly([(u-4, v+4), (u, v), (u-1, v+5), (u-3, v+6)], stone[2])
            c.line(u-3, v+5, u, v, stone[3])
        elif variant == 'obsidian':
            c.poly([(u-4,v+3), (u-1,v+2), (u,v), (u+1,v+2), (u,v+5),
                    (u-2,v+5), (u-4,v+6)], stone[1])
            c.line(u-2, v+3, u, v+1, stone[3])
            c.px(u-1, v+4, stone[2])
        else:
            c.poly([(u-4,v+3), (u,v), (u+1,v+1), (u,v+5), (u-2,v+4), (u-3,v+5)], stone[2])
            c.line(u-4,v+3,u,v,stone[3])
            if variant == 'steel':
                c.line(u-4, v+4, u-2, v+6, FROST[2])
                c.px(u, v+3, stone[3])
        if arrows:
            c.poly([(x-2,y-2), (x,y-6), (x+4,y-8), (x+3,y-4), (x,y)], feathers[1])
            c.line(x-1,y-2,x+3,y-7,feathers[3])
        else:
            c.poly([(x-2,y-1), (x+1,y-5), (x+4,y-6), (x+3,y-2), (x+1,y+1)], feathers[1])
            c.line(x-1,y-1,x+2,y-4,feathers[3])
        c.px(x, y, BRASS[2])


def kurhaniec_feathers(c):
    for x,y in ((4, 26), (10, 27), (15, 28)):
        c.poly([(x,y), (x+2,y-9), (x+6,y-17), (x+11,y-22), (x+13,y-22),
                (x+12,y-17), (x+11,y-12), (x+7,y-7), (x+7,y-10), (x+4,y-6)], RED_STEEL[1])
        c.poly([(x+3,y-10), (x+7,y-17), (x+11,y-21), (x+12,y-22),(x+11,y-17),
                (x+8,y-13), (x+6,y-13)], LINEN[2])
        c.line(x,y,x+10,y-19,LINEN[3])
    c.line(9,24,17,26,LEATHER_COLOR)


LEATHER_COLOR = hx('a66f4c')


def closed_helm(c, alloy, trim):
    c.poly([(8, 8), (11, 5), (20, 5), (23, 8), (24, 11), (24, 24),
            (21, 28), (10, 28), (7, 24), (7, 11)], alloy[1])
    c.poly([(8, 11), (9, 8), (12, 6), (19, 6), (22, 8), (23, 11),
            (22, 24), (20, 26), (11, 26), (9, 24)], alloy[2])
    trace(c, [(9, 10), (11, 7), (20, 7), (22, 10)], alloy[3])
    c.hline(8, 23, 11, trim)
    c.poly([(9, 14), (22, 14), (22, 16), (18, 17), (13, 17), (9, 16)], alloy[0])
    c.hline(10, 21, 15, hx('291d2c'))
    c.px(15, 15, alloy[2])
    c.px(16, 15, alloy[2])
    c.line(15, 18, 15, 23, alloy[3])
    c.line(16, 18, 16, 23, alloy[1])
    for x, y in ((11, 21), (13, 23), (20, 21), (18, 23)):
        c.px(x, y, alloy[0])
    c.hline(11, 20, 26, alloy[3])


def iron_helm(c):
    forged_iron = palette('32343e 525864 818b99 cbd6da')
    closed_helm(c, forged_iron, STEEL[2])


def red_steel_helm(c):
    closed_helm(c, RED_STEEL, BRASS[2])


def horn(c, left=True, high=False):
    points = [(10,16), (7,14), (5,11), (3,6 if high else 9), (3,13 if high else 15),
              (6,18), (9,19)]
    if not left:
        points = [(31-x,y) for x,y in points]
    c.poly(points, BONE[1])
    trace(c, points[:4], BONE[3])
    trace(c, [points[1],points[5],points[6]], BONE[2])


def drimhar_helm(c):
    horn(c, high=True)
    horn(c, left=False, high=True)
    c.poly([(7, 25), (7, 15), (10, 10), (16, 7), (22, 9), (25, 14),
            (25, 25), (20, 27), (11, 27)], IRON[1])
    c.poly([(8, 19), (9, 13), (12, 10), (16, 8), (16, 16), (13, 20)], IRON[2])
    trace(c, [(8, 15), (12, 10), (16, 8), (21, 10)], BRASS[3])
    c.line(17, 9, 17, 23, BRASS[2])
    c.line(9, 18, 14, 18, IRON[0])
    c.line(20, 18, 23, 17, IRON[0])
    c.hline(8, 24, 23, BRASS[1])
    for x in (10,14,20,23):
        c.px(x, 23, BRASS[3])


def horned_helm(c):
    for mirrored in (False, True):
        # The horns flare from the sides and turn back up at the tips.
        outer = [(11, 16), (8, 17), (5, 16), (2, 13), (2, 7), (4, 3), (4, 8),
                 (6, 11), (9, 12), (12, 12)]
        inner = [(4, 5), (3, 10), (4, 13), (7, 15), (10, 15), (11, 12),
                 (8, 13), (5, 11)]
        light = [(4, 4), (3, 8), (4, 11), (6, 13), (9, 14)]
        if mirrored:
            outer, inner, light = ([(31-x, y) for x, y in points]
                                    for points in (outer, inner, light))
        c.poly(outer, BONE[1])
        c.poly(inner, BONE[2])
        trace(c, light, BONE[3])

    c.poly([(7, 23), (7, 16), (9, 11), (13, 8), (18, 8), (23, 11),
            (25, 16), (25, 23), (22, 27), (19, 26), (19, 22),
            (12, 22), (12, 26), (9, 27)], IRON[1])
    c.poly([(8, 19), (9, 14), (12, 10), (16, 9), (16, 18), (12, 21)], IRON[2])
    trace(c, [(9, 15), (12, 11), (16, 9), (21, 11)], STEEL[3])
    c.poly([(10, 21), (13, 19), (18, 19), (22, 21), (20, 23), (17, 22),
            (16, 25), (14, 22), (11, 23)], IRON[0])
    c.line(8, 19, 15, 19, BRASS[2])
    c.line(17, 19, 24, 19, BRASS[2])
    c.poly([(15, 9), (17, 9), (18, 14), (16, 17), (14, 14)], BONE[1])
    c.line(15, 10, 15, 15, BONE[3])
    c.px(10, 17, BRASS[3])
    c.px(22, 17, BRASS[3])


def horn_shield(c):
    c.poly([(5,8),(10,5),(16,4),(22,5),(27,8),(27,16),(24,23),(16,28),
            (8,24),(5,17)], WOOD[1])
    c.poly([(6,9),(10,6),(16,5),(20,6),(16,9),(14,17),(16,25),(11,23),(7,18)], WOOD[2])
    c.poly([(7,10),(11,8),(14,8),(12,13),(11,18),(14,23),(11,22),(8,18)], BONE[2])
    c.poly([(23,8),(26,10),(25,17),(23,21),(18,24),(20,20),(22,16)], BONE[1])
    c.poly([(17,7),(20,8),(18,13),(17,19),(18,23),(16,25),(14,21),(15,14)], BONE[3])
    trace(c,[(8,11),(11,9),(13,9)],BONE[3])
    c.line(24,10,23,16,BONE[3])
    for x,y in ((8,11),(9,18),(17,10),(16,19),(24,11),(23,18)):
        c.px(x,y,BRASS[0])
        c.px(x,y-1,BRASS[3])


def wrota_seal(c):
    c.poly([(4,13),(8,6),(16,3),(23,5),(28,11),(28,21),(22,27),(12,28),(6,23)], IRON[1])
    c.poly([(5,13),(9,7),(16,4),(22,6),(26,11),(26,20),(21,25),(13,27),(7,22)], BLUE[1])
    trace(c,[(5,13),(9,7),(16,4),(22,6),(26,11)],FROST[2])
    c.poly([(10,21),(10,14),(12,10),(16,8),(20,10),(22,14),(22,21)], BLUE[0])
    trace(c,[(10,21),(10,14),(12,10),(16,8),(20,10),(22,14),(22,21)], FROST[3])
    c.line(8,19,24,19,FROST[2])
    c.poly([(13,19),(16,15),(19,19),(16,23)], FROST[2])
    c.px(16,19,FROST[3])
    for x,y in ((7,15),(16,6),(25,15),(16,25)):
        c.px(x,y,BRASS[3])


def migotnik_bladder(c):
    color = palette('423e55 736676 bca58d ead7a8')
    c.poly([(6,20),(5,15),(8,10),(14,8),(20,9),(23,12),(24,17),(22,21),(18,24),
            (12,25),(8,23)], color[1])
    c.poly([(6,16),(8,11),(13,9),(19,10),(22,13),(22,17),(17,19),(12,22),(8,20)], color[2])
    trace(c,[(6,15),(8,11),(13,10),(18,10)],color[3])
    trace(c,[(10,12),(13,14),(14,18),(12,22)],color[1])
    c.line(18,13,20,16,color[3])
    c.poly([(22,11),(25,8),(28,8),(27,10),(24,11),(23,14)],color[1])
    c.line(24,10,28,8,color[3])


def migotnik_organ(c):
    c.poly([(4,16),(8,13),(11,8),(16,6),(21,9),(25,11),(28,17),(25,21),(20,22),
            (16,26),(12,23),(7,22)], BLUE[1])
    c.poly([(7,16),(12,10),(16,8),(20,11),(24,12),(25,16),(22,20),(19,20),
            (16,24),(13,20),(10,20)], TEAL[2])
    trace(c,[(8,17),(12,16),(14,12),(16,10),(18,13),(22,15),(24,15)],TEAL[3])
    c.poly([(13,17),(16,13),(20,16),(17,21),(14,21)],FROST[3])
    c.px(16,16,hx('ffffff'))
    c.line(8,21,5,24,BLUE[2])
    c.px(26,9,FROST[2])


ART = {
    'bandage': bandage,
    'blekitnik': blekitnik,
    'blekitnik_cask': lambda c: blekitnik(c, cask=True),
    'alchemical_fire': alchemical_fire,
    'bread': bread,
    'iron_helm': iron_helm,
    'red_steel_helm': red_steel_helm,
    'horn_shield': horn_shield,
    'kurhaniec_feathers': kurhaniec_feathers,
    'wrota_seal': wrota_seal,
    'wrzatnik_foam': foam,
    'horned_helm': horned_helm,
    'drimhar_helm': drimhar_helm,
    'migotnik_bladder': migotnik_bladder,
    'migotnik_organ': migotnik_organ,
}


def square_sample(c, colors):
    bottle(c, colors, 'square', TEAL)
    c.line(20,18,23,17,TEAL[3])


def candle_wax(c):
    c.poly([(7,14),(11,9),(22,9),(25,13),(25,22),(22,26),(8,25),(6,21)], BRASS[1])
    c.poly([(8,13),(12,10),(22,10),(25,13),(22,16),(15,17),(8,16)], BONE[3])
    c.poly([(8,17),(13,17),(15,19),(17,18),(22,17),(24,15),(24,21),(20,24),(10,24)], BONE[2])
    c.line(15,11,17,14,BRASS[2])


def feathers_fat(c):
    c.poly([(6,18),(11,12),(18,9),(25,11),(28,15),(25,22),(19,25),(10,24)], BRASS[1])
    c.poly([(7,17),(11,13),(18,10),(24,12),(26,16),(24,20),(18,23),(11,22)], BONE[2])
    trace(c,[(9,16),(16,13),(22,14)],BONE[3])
    c.line(10,21,17,20,BRASS[3])


def silk_gland(c):
    c.poly([(7,19),(8,13),(12,10),(15,10),(18,13),(20,13),(23,11),(25,14),(26,19),
            (21,23),(17,22),(14,20),(11,23)], LINEN[1])
    c.line(10,16,14,13,LINEN[3])
    c.line(20,16,24,14,LINEN[3])
    trace(c,[(16,17),(13,19),(11,24),(7,26),(5,24),(7,21)],LINEN[2])


def capsule(c):
    c.poly([(5,21),(7,16),(20,6),(24,6),(27,9),(27,14),(13,25),(9,26)], STEEL[1])
    c.poly([(14,11),(20,7),(24,7),(26,9),(26,14),(19,19)], BLUE[2])
    c.poly([(7,20),(9,16),(14,12),(19,18),(13,24),(9,25)], LINEN[2])
    trace(c,[(8,20),(10,16),(15,12),(21,7),(24,7)],LINEN[3])
    c.line(13,13,19,19,BRASS[2])
    c.px(22,10,BLUE[3])


def mammoth_tusk(c, ivory=BONE):
    c.poly([(4,8),(10,6),(14,8),(17,15),(21,19),(26,19),(29,15),(28,21),
            (25,25),(19,26),(13,21),(10,15),(7,14)], ivory[1])
    c.poly([(5,8),(10,7),(13,9),(16,15),(20,20),(25,22),(28,19),(26,23),
            (20,24),(15,21),(12,15),(9,12),(6,12)], ivory[2])
    trace(c,[(6,8),(10,8),(13,10),(16,16),(20,20),(24,21)],ivory[3])
    c.line(9,8,10,12,ivory[1])


def ancient_tusk(c):
    aged = palette('64474b 9c704c cdaa6e f7d99a')
    mammoth_tusk(c, aged)
    trace(c, [(11, 9), (12, 12), (11, 14), (14, 17)], aged[1])
    c.line(16, 16, 17, 21, aged[0])
    c.line(19, 20, 20, 22, aged[1])
    c.px(24, 23, aged[1])


ART.update({
    'rdzawnik_silver': lambda c: bottle(c, STEEL, 'tall', TEAL),
    'priest_tears': lambda c: bottle(c, palette('375178 6786b6 b4bffa e5f3ff'), 'round'),
    'wargul_milk': lambda c: bottle(c, LINEN, 'wide', TEAL),
    'kurhaniec_fat': feathers_fat,
    'wax': candle_wax,
    'spider_silk_gland': silk_gland,
    'green_dragon_bile': lambda c: bottle(c, palette('404d40 707944 a9bd53 eaf6a3'), 'square', GREEN),
    'zimnica_tea': lambda c: bottle(c, TEAL, 'round', GREEN),
    'zmijorosl_ointment': lambda c: bottle(c, LINEN, 'wide', GREEN),
    'spider_antitoxin': lambda c: bottle(c, palette('432f5b 6c4a8d ae77b6 f1bbdd'), 'square'),
    'prophetic_dream': lambda c: bottle(c, palette('3d3155 574d95 8d94dc d6d5f8'), 'round'),
    'glow_ink': lambda c: bottle(c, palette('344245 406e59 81af4e d3ef94'), 'wide', TEAL),
    'paralyzing_capsule': capsule,
    'hasai_venom': lambda c: bottle(c, BLUE, 'tall', TEAL),
    'scorpion_venom': lambda c: bottle(c, palette('583840 88524e d08f46 f5d383'), 'square', BONE),
    'zmijorosl_venom': lambda c: bottle(c, GREEN, 'round', TEAL),
    'dragon_acid': lambda c: square_sample(c, palette('3d5a4a 679943 b8dc5b eeffa1')),
    'thunder_oil': lambda c: bottle(c, palette('423e63 596497 83a5dd e6e6fa'), 'square', FROST),
    'thadwen_sun_balm': lambda c: bottle(c, FLAME, 'wide', BONE),
    'mammoth_tusk': mammoth_tusk,
})


def giant_armor_details(c, item_id):
    c.poly([(9,7),(13,9),(18,9),(23,6),(23,9),(19,12),(13,12),(9,10)], BONE[1])
    trace(c, [(10,7),(14,9),(18,9),(22,7)], BONE[2])
    if item_id == 'giant_gambeson':
        for y in (16,20,24):
            c.line(13,y,19,y,LINEN[3])
            c.px(17,y,LINEN[1])
    else:
        c.line(11,17,21,21,BRASS[0])
        c.line(11,16,21,20,BRASS[2])
        c.rect(16,18,18,20,BRASS[3])
        c.px(17,19,WOOD[1])


def healing_cross(c, x, y, radius):
    c.rect(x - 1, y - radius, x + 1, y + radius, LINEN[3])
    c.rect(x - radius, y - 1, x + radius, y + 1, LINEN[3])


def greater_healing_potion(c):
    brew = palette('622542 a33456 d85a70 ff9d96')
    bottle(c, brew, 'wide', palette('4a2d4d 79456a b57796 f8bec5'))
    c.poly([(7,16),(12,14),(20,14),(25,16),(25,22),(22,25),(11,25),(7,22)], brew[1])
    trace(c,[(8,20),(9,17),(14,16),(19,16)],brew[3])
    c.ellipse(17, 20, 6, 6, BRASS[1])
    c.ellipse(17, 20, 5, 5, brew[2])
    healing_cross(c, 17, 20, 4)
    c.hline(13,19,4,BRASS[3])
    c.px(23,21,brew[3])


def dragon_fire(c):
    shell = palette('482438 7f3544 c97055 ffb581')
    c.poly([(13,7),(17,6),(20,8),(20,13),(25,14),(28,19),(25,25),
            (20,28),(12,28),(6,24),(5,18),(9,14),(12,13)], shell[1])
    c.poly([(7,18),(10,15),(14,13),(17,13),(21,15),(24,17),(26,21),
            (23,25),(19,27),(13,26),(8,23)], shell[2])
    c.poly([(9,17),(13,16),(15,12),(15,16),(19,15),(20,17),(24,17),
            (25,20),(21,21),(18,20),(17,23),(14,25),(11,23)], FLAME[0])
    c.poly([(10,17),(13,17),(15,14),(15,18),(19,16),(21,18),(24,18),
            (23,20),(19,19),(17,20),(16,23),(13,24),(11,22)], FLAME[2])
    trace(c,[(11,21),(14,18),(15,15)],FLAME[3])
    c.px(20,18,FLAME[3])
    c.poly([(11,7),(14,4),(18,4),(21,7),(18,10),(13,10)], BRASS[1])
    trace(c,[(12,7),(14,5),(18,5)],BRASS[3])
    c.px(24,12,FLAME[2])
    c.px(26,10,FLAME[3])


def ale(c):
    amber = palette('59323a a56a3e d19449 f6c46e')
    trace(c, [(19, 12), (24, 12), (24, 21), (19, 21)], amber[1])
    trace(c, [(21, 13), (23, 13), (23, 20), (20, 20)], amber[2])
    c.hline(21, 23, 13, amber[3])
    c.poly([(8, 9), (20, 9), (20, 25), (18, 27), (10, 27), (8, 25)], amber[1])
    c.rect(9, 12, 19, 23, amber[2])
    c.vline(10, 14, 23, amber[3])
    c.hline(10, 18, 25, amber[3])
    c.poly([(8, 11), (8, 8), (10, 6), (13, 6), (14, 7), (17, 6), (20, 7),
            (21, 9), (20, 12), (17, 12), (16, 14), (14, 14), (14, 12), (10, 12)], LINEN[2])
    trace(c, [(8, 9), (10, 7), (13, 7), (14, 8), (17, 7), (20, 8)], LINEN[3])
    c.px(15, 12, LINEN[3])
    c.px(16, 19, amber[3])


def lantern(c):
    glow = palette('723744 ba6741 f2ad58 fff0a3')
    trace(c, [(12, 8), (12, 5), (14, 3), (17, 3), (19, 5), (19, 8)], IRON[1])
    trace(c, [(12, 6), (14, 3), (17, 3), (19, 5)], STEEL[2])
    c.poly([(9, 11), (12, 8), (19, 8), (22, 11), (22, 25), (24, 27),
            (24, 28), (7, 28), (7, 27), (9, 25)], IRON[1])
    c.rect(11, 12, 20, 24, glow[1])
    c.rect(12, 13, 19, 23, glow[2])
    c.poly([(13, 22), (13, 20), (15, 16), (16, 19), (17, 17), (18, 21),
            (17, 23), (14, 23)], glow[3])
    c.vline(10, 13, 24, STEEL[2])
    c.vline(21, 13, 24, STEEL[2])
    c.hline(10, 21, 11, BRASS[2])
    c.hline(9, 22, 26, BRASS[2])
    c.hline(12, 19, 9, STEEL[2])
    c.px(11, 11, BRASS[3])
    c.px(20, 11, BRASS[3])


def lisciopior_feather(c):
    barb = palette('2c4445 467758 81a964 dce7a4')
    c.poly([(5,27),(8,18),(10,13),(16,7),(22,4),(28,3),(28,8),(25,13),
            (21,14),(24,15),(20,19),(15,21),(13,20),(10,24)], barb[1])
    c.poly([(7,24),(11,14),(16,9),(22,6),(27,4),(26,8),(22,11),(17,12),(18,13),
            (14,16),(12,17)], barb[2])
    trace(c,[(5,27),(10,21),(16,14),(22,9),(27,4)],barb[3])
    for points in (((13,18),(12,14)),((17,14),(17,9)),((21,10),(23,7)),
                   ((15,17),(17,18),(20,17)),((20,13),(24,12))):
        trace(c,points,TEAL[2])
    c.line(6,26,10,23,BONE[2])


def rolan_head(c):
    hair = palette('332838 5b3e40 90614c cb9871')
    skin = palette('613c49 9e635b cb9477 f7c9a1')
    c.poly([(6,23),(9,19),(20,19),(24,21),(27,26),(23,28),(9,28),(5,26)], LINEN[1])
    c.poly([(9,22),(13,20),(21,20),(24,23),(24,26),(16,27),(9,26),(7,25)], LINEN[2])
    trace(c,[(8,24),(12,22),(19,23),(23,25)],LINEN[3])
    c.poly([(9,17),(9,10),(12,6),(17,5),(22,7),(24,10),(24,17),(21,21),(17,24),(13,22)], skin[1])
    c.poly([(11,15),(11,10),(14,7),(18,7),(21,9),(22,14),(21,18),(18,21),(14,20),(12,18)], skin[2])
    c.poly([(9,17),(8,11),(10,7),(14,4),(19,4),(23,6),(25,10),(24,15),
            (22,11),(20,8),(17,10),(14,9),(12,12),(12,17)], hair[1])
    trace(c,[(10,10),(13,6),(17,5),(21,6)],hair[2])
    c.line(14,14,16,14,hair[0])
    c.line(19,14,21,14,hair[0])
    c.line(18,15,17,17,skin[3])
    c.line(16,19,19,19,skin[1])
    c.line(21,11,22,13,skin[3])
    c.px(21,12,skin[0])


def paralyzing_gas(c):
    glass = palette('38344e 624a77 a378a6 efd4db')
    c.poly([(9,12),(13,8),(19,8),(23,11),(25,16),(25,24),(20,28),
            (11,28),(7,25),(6,18)], glass[1])
    c.poly([(8,17),(12,14),(17,13),(22,15),(23,20),(22,24),(19,26),(12,26),(9,23)], glass[2])
    c.line(8,19,9,23,glass[3])
    c.poly([(9,22),(11,18),(14,18),(15,15),(18,15),(19,18),(22,18),
            (23,21),(22,23),(16,24),(12,23)], glass[0])
    trace(c,[(10,21),(12,19),(14,20),(16,17),(19,19),(22,20)],glass[3])
    c.px(18,22,glass[3])
    c.rect(13,6,19,9,IRON[0])
    c.rect(12,5,20,7,BRASS[1])
    c.line(12,5,19,5,BRASS[3])
    trace(c,[(20,10),(22,10),(23,8),(26,7),(28,8)],glass[2])
    trace(c,[(22,6),(24,5),(26,5),(27,4)],glass[3])
    c.px(27,11,glass[2])


def ration(c):
    cloth = palette('534034 876848 c49965 ebd2a0')
    ties = palette('644234 935e3c bb8654 e6bd85')
    c.poly([(6, 12), (9, 9), (22, 9), (25, 12), (26, 21), (23, 26),
            (8, 26), (5, 23)], cloth[1])
    c.poly([(7, 12), (9, 10), (22, 10), (24, 12), (24, 22), (21, 25),
            (9, 25), (7, 22)], cloth[2])
    trace(c, [(7, 14), (9, 11), (13, 11), (16, 12), (21, 11)], cloth[3])
    trace(c, [(7, 22), (10, 23), (15, 22), (20, 23), (24, 21)], cloth[1])
    c.line(22, 13, 23, 17, cloth[3])
    c.line(15, 10, 15, 25, ties[0])
    c.line(16, 10, 16, 25, ties[2])
    c.hline(6, 25, 18, ties[0])
    c.hline(7, 24, 17, ties[3])
    c.poly([(12, 16), (13, 14), (16, 17), (18, 14), (20, 16), (17, 19),
            (19, 22), (17, 22), (15, 19), (12, 21), (11, 20), (14, 18)], ties[1])
    trace(c, [(12, 16), (13, 15), (16, 18), (18, 15), (19, 16)], ties[3])
    c.px(15, 18, cloth[3])


ART.update({
    'greater_healing_potion': greater_healing_potion,
    'dragon_fire': dragon_fire,
    'ale': ale,
    'lantern': lantern,
    'lisciopior_feather': lisciopior_feather,
    'rolan_head': rolan_head,
    'paralyzing_gas': paralyzing_gas,
    'ration': ration,
})


def chain_coif(c):
    c.poly([(7, 26), (6, 21), (8, 17), (8, 11), (11, 7), (15, 5), (21, 6),
            (24, 10), (24, 17), (27, 22), (26, 26), (22, 28), (10, 28)], IRON[1])
    mesh = c.mask_poly([(7, 25), (7, 21), (9, 17), (9, 11), (12, 7), (16, 6), (21, 7),
                        (23, 10), (23, 17), (26, 22), (25, 26), (21, 27), (10, 27)])
    for y in range(7, 27, 2):
        for x in range(7 + (y // 2) % 2, 26, 3):
            if mesh[y, x] and mesh[y, x + 1]:
                c.px(x, y, STEEL[2])
                c.px(x + 1, y + 1, IRON[0])
    c.poly([(12, 12), (15, 9), (19, 9), (21, 12), (21, 17), (18, 21),
            (14, 21), (11, 18), (11, 14)], IRON[0])
    trace(c, [(10, 16), (11, 12), (15, 8), (19, 8), (22, 12)], STEEL[3])
    trace(c, [(11, 19), (14, 22), (18, 22), (21, 19)], STEEL[2])
    c.line(10, 26, 23, 26, STEEL[2])


def horse_feed(c):
    burlap = palette('574232 8a6944 bb925e e4c582')
    c.poly([(9, 10), (10, 7), (21, 7), (23, 10), (22, 14), (25, 20),
            (25, 25), (22, 28), (9, 28), (6, 25), (6, 19), (10, 14)], burlap[1])
    c.poly([(8, 20), (12, 14), (19, 14), (22, 20), (23, 25), (20, 27),
            (9, 26), (8, 24)], burlap[2])
    trace(c, [(8, 20), (10, 17), (12, 15)], burlap[3])
    c.poly([(10, 11), (11, 8), (20, 8), (22, 10), (19, 13), (13, 13)], burlap[0])
    for x, y in ((12, 9), (14, 10), (16, 9), (19, 9), (18, 11), (14, 12)):
        c.px(x, y, burlap[3])
    c.hline(10, 22, 14, burlap[3])
    c.rect(12, 18, 19, 24, burlap[1])
    c.line(14, 23, 17, 19, burlap[3])
    c.px(14, 20, burlap[3])
    c.px(17, 22, burlap[3])


def pilgrim_hood(c):
    wool = palette('39333c 65606b 989292 d0c5b9')
    c.poly([(4, 25), (7, 20), (8, 13), (10, 8), (15, 4), (19, 5), (23, 9),
            (25, 16), (26, 21), (28, 26), (25, 28), (19, 27), (15, 28), (8, 27)], wool[1])
    c.poly([(5, 25), (9, 20), (10, 13), (12, 8), (15, 5), (19, 6), (21, 8),
            (16, 8), (12, 13), (12, 19), (10, 24), (12, 26), (8, 26)], wool[2])
    c.poly([(11, 17), (12, 12), (16, 8), (20, 10), (23, 15), (22, 21),
            (19, 24), (15, 23), (12, 20)], wool[0])
    trace(c, [(9, 19), (10, 13), (13, 8), (16, 6), (19, 7)], wool[3])
    trace(c, [(9, 24), (13, 25), (17, 26), (22, 24), (25, 25)], wool[2])
    c.line(13, 22, 12, 27, BONE[2])
    c.line(20, 22, 21, 27, BONE[2])
    for x, y in ((12, 24), (12, 27), (20, 24), (21, 27)):
        c.px(x, y, BONE[3])


def sun_helm(c):
    plate = palette('5b3739 9f653d d1a051 ffe3a0')
    c.poly([(5, 23), (6, 12), (10, 7), (15, 4), (20, 5), (25, 9), (27, 16),
            (26, 24), (22, 28), (19, 26), (19, 21), (12, 21), (12, 26), (8, 28)], plate[1])
    c.poly([(6, 17), (7, 11), (11, 7), (15, 5), (20, 6), (24, 9),
            (26, 14), (23, 17), (20, 15), (11, 15)], plate[2])
    trace(c, [(7, 12), (11, 8), (15, 6), (20, 7), (24, 10)], plate[3])
    trace(c, [(10, 9), (11, 12), (11, 15)], plate[1])
    trace(c, [(21, 9), (20, 12), (20, 15)], plate[1])
    c.poly([(8, 18), (12, 17), (20, 17), (24, 18), (22, 22),
            (17, 22), (16, 25), (14, 22), (9, 22)], plate[0])
    c.line(8, 23, 9, 26, plate[3])
    c.line(23, 23, 22, 26, plate[3])
    c.poly([(13, 12), (15, 10), (17, 10), (19, 12), (17, 15), (15, 15)], plate[3])
    c.px(16, 12, LINEN[3])


ART.update({
    'ancient_tusk': ancient_tusk,
    'chain_coif': chain_coif,
    'horse_feed': horse_feed,
    'pilgrim_hood': pilgrim_hood,
    'sun_helm': sun_helm,
})

def iron_shield(c):
    c.poly([(4, 9), (9, 6), (16, 4), (22, 5), (27, 8), (25, 16),
            (22, 22), (16, 29), (10, 23), (7, 17)], IRON[1])
    c.poly([(5, 9), (10, 6), (16, 5), (22, 6), (26, 8), (24, 16),
            (21, 22), (16, 27), (11, 22), (8, 17)], STEEL[2])
    c.poly([(7, 10), (16, 7), (24, 9), (22, 16), (18, 22), (16, 25),
            (11, 21), (9, 16)], IRON[1])
    c.poly([(7, 10), (16, 7), (16, 24), (12, 20), (10, 15)], IRON[2])
    trace(c, [(5, 9), (10, 6), (16, 5), (22, 6)], STEEL[3])
    c.line(16, 8, 16, 24, STEEL[2])
    c.ellipse(16.5, 14.5, 3, 3, IRON[0])
    c.ellipse(16, 14, 2, 2, STEEL[2])
    c.px(15, 13, STEEL[3])


def red_steel_shield(c):
    c.poly([(5, 4), (26, 4), (29, 8), (29, 20), (22, 27), (10, 27),
            (3, 20), (3, 8)], RED_STEEL[0])
    c.poly([(6, 5), (25, 5), (28, 8), (28, 19), (21, 26), (11, 26),
            (4, 19), (4, 8)], BRASS[2])
    c.poly([(7, 7), (24, 7), (26, 10), (26, 18), (20, 24), (12, 24),
            (6, 18), (6, 10)], RED_STEEL[1])
    c.poly([(7, 8), (24, 7), (21, 10), (17, 23), (12, 22), (7, 17)], RED_STEEL[2])
    trace(c, [(4, 10), (4, 8), (6, 5), (25, 5)], BRASS[3])
    trace(c, [(10, 18), (10, 13), (16, 10), (22, 13), (22, 18), (16, 21), (10, 18)], RED_STEEL[0])
    c.poly([(12, 15), (16, 12), (20, 15), (16, 19)], BRASS[3])
    c.px(16, 15, RED_STEEL[3])
    for x, y in ((7, 8), (24, 8), (7, 19), (24, 19)):
        c.px(x, y, BRASS[3])


def sun_shield(c):
    gold = palette('633a3a 9f673d dfa453 ffe1a0')
    c.poly([(16, 3), (21, 5), (25, 9), (27, 13), (27, 19), (23, 23),
            (20, 24), (16, 28), (12, 24), (8, 23), (5, 19), (5, 13),
            (7, 9), (11, 5)], gold[1])
    c.poly([(16, 4), (21, 6), (25, 10), (26, 15), (24, 19), (20, 21),
            (16, 26), (12, 22), (8, 20), (6, 17), (6, 13), (8, 9), (12, 6)], gold[2])
    trace(c, [(6, 15), (8, 9), (12, 6), (16, 4), (21, 6)], gold[3])
    c.line(16, 6, 16, 25, gold[1])
    trace(c, [(7, 11), (11, 14), (16, 16), (21, 14), (25, 11)], gold[1])
    trace(c, [(7, 19), (12, 18), (16, 20), (21, 18), (25, 19)], gold[1])
    c.ellipse(16.5, 14.5, 4, 4, gold[1])
    c.ellipse(16.5, 14.5, 3, 3, gold[3])
    c.px(15, 13, LINEN[3])
    c.line(16, 8, 16, 10, gold[3])
    c.line(10, 14, 12, 14, gold[3])
    c.line(20, 14, 22, 14, gold[3])


def pavise(c):
    coat = palette('482937 823c47 b75c54 ec9d77')
    c.poly([(9, 3), (23, 3), (26, 6), (26, 26), (22, 29), (10, 29),
            (6, 26), (6, 6)], coat[0])
    c.poly([(10, 4), (22, 4), (25, 6), (25, 25), (21, 28), (10, 28),
            (7, 25), (7, 6)], coat[2])
    c.poly([(11, 6), (21, 6), (23, 8), (23, 25), (20, 26), (11, 26),
            (9, 24), (9, 8)], coat[1])
    c.poly([(13, 6), (16, 6), (17, 13), (16, 24), (13, 26), (13, 17)], coat[2])
    trace(c, [(7, 20), (7, 6), (10, 4), (22, 4)], BRASS[3])
    c.line(14, 7, 14, 25, coat[3])
    trace(c, [(10, 12), (15, 15), (21, 12)], BRASS[2])
    trace(c, [(10, 15), (15, 18), (21, 15)], BRASS[3])
    for x, y in ((9, 6), (23, 6), (9, 24), (23, 24)):
        c.px(x, y, BRASS[2])


def lanar_aegis(c):
    c.poly([(16, 3), (22, 6), (26, 11), (28, 16), (24, 20), (16, 29),
            (8, 21), (4, 16), (6, 11), (10, 6)], FROST[1])
    c.poly([(16, 4), (22, 7), (26, 12), (27, 16), (22, 20), (16, 27),
            (10, 20), (5, 16), (7, 12), (11, 7)], FROST[2])
    c.poly([(16, 7), (21, 10), (24, 15), (21, 19), (16, 24), (11, 19),
            (8, 15), (11, 10)], BLUE[1])
    trace(c, [(5, 16), (7, 12), (11, 7), (16, 4), (22, 7)], FROST[3])
    c.poly([(16, 10), (20, 15), (16, 21), (12, 15)], FROST[2])
    c.poly([(16, 10), (16, 20), (12, 15)], FROST[3])
    for x, y in ((9, 13), (22, 12), (10, 19), (21, 19)):
        c.line(x - 1, y + 1, x, y, TEAL[3])
    c.px(16, 6, LINEN[3])
    c.px(16, 25, LINEN[3])


def apple(c):
    peel = palette('64253c ab3850 df5b62 ff9a7f')
    c.poly([(6, 15), (8, 11), (12, 10), (16, 12), (20, 10), (25, 12),
            (27, 17), (25, 23), (21, 27), (17, 28), (15, 27), (12, 28),
            (8, 24), (6, 19)], peel[1])
    c.poly([(7, 16), (9, 12), (12, 11), (16, 13), (20, 12), (24, 13),
            (25, 17), (23, 22), (19, 25), (15, 25), (11, 26), (8, 23)], peel[2])
    trace(c, [(8, 17), (9, 14), (12, 13), (14, 14)], peel[3])
    c.px(10, 16, LINEN[3])
    c.line(16, 12, 17, 7, WOOD[1])
    c.px(17, 8, WOOD[3])
    c.poly([(17, 9), (20, 5), (25, 5), (23, 8), (20, 10)], GREEN[1])
    c.line(19, 8, 24, 6, GREEN[3])


def torch(c):
    trace(c, [(6, 28), (12, 21), (17, 15)], WOOD[0])
    trace(c, [(7, 28), (13, 21), (18, 15)], WOOD[2])
    c.line(7, 27, 16, 17, WOOD[3])
    c.poly([(14, 17), (16, 12), (20, 11), (23, 14), (18, 19)], WOOD[1])
    c.line(15, 16, 19, 18, BRASS[2])
    c.line(16, 14, 21, 16, BRASS[1])
    c.poly([(15, 12), (16, 8), (18, 10), (19, 5), (22, 2), (23, 7),
            (26, 9), (25, 13), (22, 16), (18, 16)], FLAME[1])
    c.poly([(17, 12), (18, 10), (19, 12), (21, 7), (22, 5), (23, 9),
            (25, 11), (23, 15), (19, 15)], FLAME[2])
    c.poly([(19, 13), (21, 12), (22, 9), (23, 12), (22, 15), (20, 15)], FLAME[3])
    c.px(26, 5, FLAME[2])


def candle(c):
    wax = palette('74564d ae8567 ddc19d fff1cc')
    c.poly([(13, 12), (15, 10), (18, 11), (20, 10), (21, 13), (21, 25),
            (23, 27), (20, 28), (11, 28), (11, 26), (12, 25)], wax[1])
    c.poly([(13, 13), (15, 12), (17, 13), (20, 12), (20, 24), (19, 27),
            (12, 27), (13, 25)], wax[2])
    c.line(14, 13, 14, 25, wax[3])
    trace(c, [(20, 12), (19, 15), (19, 19)], wax[3])
    c.px(19, 20, wax[1])
    c.line(16, 12, 16, 9, IRON[0])
    c.poly([(15, 9), (14, 7), (16, 3), (17, 2), (17, 5), (19, 7),
            (18, 10), (16, 11)], FLAME[2])
    c.poly([(16, 9), (16, 7), (17, 5), (18, 8), (17, 10)], FLAME[3])


def lockpick(c):
    trace(c, [(7, 23), (20, 10), (24, 9), (26, 11)], IRON[1])
    trace(c, [(7, 22), (20, 9), (24, 8), (26, 10)], STEEL[2])
    c.line(22, 9, 24, 8, STEEL[3])
    trace(c, [(10, 26), (21, 16), (25, 14), (27, 15)], IRON[1])
    trace(c, [(10, 25), (21, 15), (25, 13), (27, 14)], STEEL[2])
    c.px(27, 14, STEEL[3])
    c.poly([(4, 24), (7, 21), (10, 24), (7, 27)], BRASS[1])
    c.line(5, 24, 7, 22, BRASS[3])
    c.poly([(7, 27), (10, 24), (12, 26), (9, 29)], IRON[1])
    c.line(8, 27, 10, 25, BRASS[2])


def alchemy_kit(c):
    c.poly([(5, 18), (7, 15), (24, 15), (27, 18), (27, 25), (24, 28),
            (8, 28), (5, 26)], WOOD[1])
    c.poly([(6, 18), (9, 16), (24, 16), (26, 18), (24, 22), (7, 22)], WOOD[2])
    c.line(8, 22, 24, 22, WOOD[3])
    c.line(25, 23, 25, 26, WOOD[0])
    c.rect(14, 23, 17, 26, BRASS[1])
    c.hline(14, 17, 23, BRASS[3])
    c.poly([(11, 9), (14, 9), (14, 12), (17, 15), (16, 19), (10, 19),
            (9, 16), (11, 12)], TEAL[1])
    c.poly([(10, 15), (12, 14), (15, 15), (16, 17), (13, 18), (10, 17)], TEAL[2])
    c.line(11, 15, 14, 15, TEAL[3])
    c.hline(11, 14, 8, BRASS[2])
    c.rect(6, 8, 9, 18, RED_STEEL[1])
    c.vline(6, 10, 17, RED_STEEL[3])
    c.hline(6, 9, 7, BRASS[3])
    c.poly([(18, 15), (20, 20), (24, 21), (26, 17), (26, 15)], IRON[2])
    c.hline(18, 26, 15, STEEL[3])
    c.line(22, 15, 26, 9, WOOD[3])


def wargul_nose(c):
    skin = palette('67405b a65778 d8839a f8bbc1')
    rays = ((4, 13), (5, 10), (8, 8), (11, 6), (15, 5), (18, 5), (22, 7),
            (25, 9), (27, 13), (26, 17), (25, 20), (22, 23), (19, 25),
            (15, 25), (11, 25), (8, 23), (6, 20), (4, 17))
    for x, y in rays:
        base_x = 16 + (x - 16) // 3
        base_y = 16 + (y - 16) // 3
        c.thick(base_x, base_y, x, y, skin[1], 2)
        c.line(base_x, base_y - 1, x, y, skin[2])
        c.px(x, y - 1, skin[3] if y < 16 else skin[2])
    c.poly([(10, 15), (13, 12), (18, 12), (21, 15), (20, 19), (17, 21),
            (13, 20), (10, 18)], skin[2])
    c.line(13, 13, 17, 13, skin[3])
    c.line(12, 16, 14, 17, skin[0])
    c.line(17, 17, 19, 16, skin[0])
    c.px(16, 18, skin[3])


ART.update({
    'iron_shield': iron_shield,
    'red_steel_shield': red_steel_shield,
    'sun_shield': sun_shield,
    'pavise': pavise,
    'lanar_aegis': lanar_aegis,
    'apple': apple,
    'torch': torch,
    'candle': candle,
    'lockpick': lockpick,
    'alchemy_kit': alchemy_kit,
    'wargul_nose': wargul_nose,
})


def flash_bomb(c):
    shell = palette('35313e 605c65 918995 d0bdac')
    light = palette('8e5c46 d19c56 f3cc72 fff3bd')
    c.poly([(8, 15), (10, 11), (14, 9), (21, 9), (25, 12), (27, 16),
            (27, 22), (24, 26), (19, 28), (13, 27), (9, 24), (7, 20)], shell[1])
    c.poly([(8, 16), (11, 12), (16, 10), (21, 11), (24, 14), (25, 19),
            (23, 24), (18, 26), (12, 24), (9, 21)], shell[2])
    trace(c, [(9, 16), (11, 13), (15, 11)], shell[3])
    c.poly([(17, 12), (19, 17), (24, 19), (19, 21), (17, 26),
            (15, 21), (10, 19), (15, 17)], light[1])
    c.poly([(17, 14), (18, 18), (22, 19), (18, 20), (17, 24),
            (16, 20), (12, 19), (16, 18)], light[3])
    c.rect(14, 7, 20, 10, BRASS[1])
    c.line(14, 7, 19, 7, BRASS[3])
    c.line(20, 8, 23, 6, BRASS[2])
    c.px(24, 5, light[3])
    c.px(26, 7, light[2])


def illusion_smoke(c):
    glass = palette('3d3158 624983 9a6bac ebd0ea')
    c.poly([(7, 19), (9, 14), (13, 12), (15, 9), (21, 9), (22, 13),
            (25, 17), (25, 23), (22, 27), (16, 28), (10, 26), (7, 23)], glass[1])
    c.poly([(8, 20), (10, 16), (15, 14), (21, 14), (24, 18), (23, 23),
            (20, 26), (14, 26), (9, 23)], glass[2])
    trace(c, [(9, 20), (12, 17), (16, 16), (21, 17)], glass[3])
    c.poly([(10, 21), (14, 18), (18, 17), (22, 19), (23, 21),
            (19, 24), (15, 24)], glass[0])
    trace(c, [(11, 21), (15, 19), (19, 19), (22, 21), (18, 23), (14, 23), (11, 21)], glass[3])
    c.rect(16, 20, 18, 22, TEAL[2])
    c.px(16, 20, TEAL[3])
    c.poly([(14, 8), (17, 7), (22, 7), (22, 10), (20, 11), (15, 11)], BRASS[1])
    c.line(15, 8, 21, 7, BRASS[3])
    trace(c, [(22, 8), (25, 8), (27, 6), (27, 4)], glass[2])
    trace(c, [(24, 10), (27, 9), (29, 6)], TEAL[2])
    c.px(28, 12, glass[3])


def sleep_powder(c):
    linen = palette('3a3858 605a7c 9993af dbd4e4')
    c.poly([(9, 9), (13, 6), (20, 7), (21, 10), (19, 12), (24, 16),
            (25, 22), (22, 26), (17, 28), (10, 27), (6, 24), (6, 19), (11, 12)], linen[1])
    c.poly([(8, 19), (12, 14), (16, 13), (21, 16), (23, 20), (22, 24),
            (17, 26), (11, 26), (8, 23)], linen[2])
    trace(c, [(8, 20), (11, 16), (15, 14)], linen[3])
    c.poly([(16, 16), (14, 19), (15, 22), (18, 23), (21, 21), (20, 24),
            (16, 25), (12, 23), (11, 20), (13, 17)], BLUE[1])
    trace(c, [(13, 19), (12, 21), (15, 24), (18, 24)], FROST[3])
    c.line(11, 11, 20, 11, BRASS[1])
    c.line(12, 11, 19, 11, BRASS[3])
    c.line(20, 11, 22, 14, BRASS[2])
    c.px(24, 10, linen[3])
    c.px(26, 7, linen[2])
    c.px(27, 12, linen[2])


ART.update({
    'flash_bomb': flash_bomb,
    'illusion_smoke': illusion_smoke,
    'sleep_powder': sleep_powder,
})

