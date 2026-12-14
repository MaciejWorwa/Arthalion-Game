"""Distinct covers for the books whose item definitions used shared sprites."""
import numpy as np
from PIL import Image

from item_details import BONE, BRASS, palette, trace
from player_ability_icons import ART as ABILITY_ART, Pen

COVERS = {
    'herb': palette('303b34 47614d 739263 bce5a2'),
    'healing': palette('503241 854856 ba716d f6bbb0'),
    'ice': palette('283852 436785 70a9c5 ddfaff'),
    'earth': palette('443732 694d40 9d7958 e4be83'),
    'sun': palette('583b37 85593c bc8450 f7d58d'),
    'fire': palette('512837 8c4040 cd7149 ffbc7b'),
    'arcane': palette('3d3157 594276 9270b5 edc8fa'),
    'dark': palette('2c2947 484363 7978a1 ddd8f8'),
    'water': palette('243555 3b5683 668fbe c5e9f4'),
    'air': palette('344557 4c6a78 79a7ad e1f5dc'),
}

# Seven-pixel cover stamps are drawn at two pixels per cell to read at inventory scale.
STAMPS = {
    'leaf': ('....##.', '...###.', '..##.#.', '.##.#..', '.###...', '.##....', '#......'),
    'cross': ('..###..', '..###..', '#######', '#######', '..###..', '..###..', '.......'),
    'heart': ('.##.##.', '#######', '#######', '.#####.', '..###..', '...#...', '.......'),
    'feather': ('....##.', '...###.', '..####.', '..###..', '.###...', '.##....', '#......'),
    'flame': ('...#...', '...##..', '.#.###.', '.##.##.', '.##..#.', '..###..', '.......'),
    'drop': ('...#...', '..###..', '..###..', '.#####.', '.#.###.', '.#####.', '..###..'),
    'flake': ('...#...', '.#.#.#.', '..###..', '#######', '..###..', '.#.#.#.', '...#...'),
    'clover': ('.#.##..', '####.#.', '.#####.', '..###..', '.###.#.', '#.....#', '.......'),
    'stone': ('...##..', '.#####.', '#######', '##..##.', '#####..', '.###...', '.......'),
    'incense': ('...#...', '..#.#..', '...#...', '#######', '.#####.', '..###..', '..###..'),
    'sun': ('#..#..#', '..###..', '.#####.', '#######', '.#####.', '..###..', '#..#..#'),
    'capsule': ('....##.', '...####', '..#.###', '.##.##.', '###.#..', '####...', '.##....'),
    'snake': ('##...##', '.##.##.', '..###..', '.##....', '.#.....', '.####..', '...###.'),
    'bandage': ('.#####.', '.#.#.#.', '######.', '.#####.', '....##.', '...##..', '.......'),
    'compass': ('...#...', '..#.#..', '.##..#.', '#..#..#', '.#..##.', '..#.#..', '...#...'),
    'shield': ('..###..', '#######', '#..#..#', '##.#.##', '.#...#.', '..###..', '...#...'),
    'moon': ('..###..', '.##....', '##.....', '##.....', '###..##', '.#####.', '..###..'),
    'stars': ('.#.....', '###...#', '.#...##', '......#', '..#....', '.###...', '..#....'),
    'lantern': ('..###..', '..#.#..', '.#####.', '.#.#.#.', '.#.#.#.', '.#####.', '.......'),
    'eye': ('.......', '..###..', '.#.#.#.', '#.###.#', '.#####.', '..###..', '.......'),
    'fangs': ('###.###', '###.###', '.##.##.', '.#...#.', '.#.....', '.......', '.......'),
    'thorn': ('..#...#', '..#..#.', '..#.#..', '..##...', '.##....', '###....', '.#.....'),
    'mushroom': ('..###..', '.#####.', '#######', '.#####.', '..###..', '..#.#..', '.......'),
    'pick': ('.###...', '...###.', '.....#.', '....#..', '...#...', '..#....', '.#.....'),
    'burst': ('...#..#', '#..#.#.', '.#####.', '..###..', '.#####.', '#..#.#.', '...#..#'),
    'mountain': ('....#..', '...###.', '.#.####', '###.###', '#######', '#######', '.......'),
    'rune': ('...#...', '..###..', '.#.#.#.', '#..#..#', '...#.#.', '...##..', '...#...'),
    'dragon': ('#.#....', '.#.#...', '.#####.', '..#####', '..##.#.', '.##....', '###....'),
    'flask': ('..###..', '...#...', '...#...', '..###..', '.##.##.', '.#####.', '..###..'),
    'branch': ('....#..', '..#.#.#', '..#.##.', '...##..', '.###...', '#..#...', '...#...'),
    'mirror': ('..###..', '.#...#.', '#...#.#', '#..#..#', '.#...#.', '..###..', '...#...'),
    'bolt': ('....##.', '...##..', '..##...', '.#####.', '...##..', '..##...', '..#....'),
    'mask': ('.......', '.##.##.', '#######', '##.#.##', '.#####.', '..###..', '.......'),
}

BOOKS = {
    'book_healing': ('herb', 'leaf'),
    'book_greater_healing': ('healing', 'cross'),
    'book_regen': ('healing', 'heart'),
    'book_awareness': ('air', 'feather'),
    'book_fire': ('fire', 'flame'),
    'book_acid': ('herb', 'drop'),
    'book_frost': ('ice', 'flake'),
    'book_luck': ('sun', 'clover'),
    'book_stone': ('earth', 'stone'),
    'book_blessed': ('sun', 'incense'),
    'book_sun': ('sun', 'sun'),
    'book_capsule': ('arcane', 'capsule'),
    'book_hasai': ('herb', 'snake'),
    'book_alchemy_field_medicine': ('herb', 'bandage'),
    'book_alchemy_expedition': ('earth', 'compass'),
    'book_alchemy_antidotes': ('herb', 'shield'),
    'book_alchemy_sedatives': ('dark', 'moon'),
    'book_alchemy_dreams': ('arcane', 'stars'),
    'book_alchemy_night_work': ('dark', 'lantern'),
    'book_alchemy_illusions': ('arcane', 'eye'),
    'book_alchemy_venoms': ('dark', 'fangs'),
    'book_alchemy_plant_poisons': ('herb', 'thorn'),
    'book_alchemy_mykari': ('arcane', 'mushroom'),
    'book_alchemy_mining': ('earth', 'pick'),
    'book_alchemy_combustion': ('fire', 'burst'),
    'book_alchemy_wards': ('sun', 'shield'),
    'book_alchemy_extremes': ('ice', 'mountain'),
    'book_alchemy_elemental_focus': ('arcane', 'rune'),
    'book_alchemy_dragon_brews': ('fire', 'dragon'),
    'book_alchemy_dragon_essences': ('water', 'flask'),
    'book_runes': ('ice', 'rune'),
    'bormfar_journal': ('ice', 'dragon'),
    'lit_rowni': ('arcane', 'compass'),
    'lit_szary': ('dark', 'mask'),
    'lit_wierzba': ('sun', 'branch'),
    'lit_grzbiet': ('earth', 'mountain'),
    'lit_proba': ('healing', 'flame'),
    'lit_usmiech': ('water', 'mirror'),
    'lit_burza': ('air', 'bolt'),
}


def cover(c, colors, lore=False):
    c.poly([(5, 6), (22, 4), (26, 6), (26, 26), (23, 28), (6, 28), (4, 25)], colors[0])
    c.poly([(8, 24), (25, 23), (25, 26), (22, 27), (7, 27)], BONE[2])
    c.line(9, 25, 24, 25, BONE[3])
    c.poly([(6, 7), (22, 5), (24, 6), (24, 23), (7, 25), (5, 23)], colors[1])
    trace(c, [(6, 23), (6, 8), (9, 7), (21, 6)], colors[2])
    c.line(9, 9, 9, 22, colors[0])
    c.px(22, 8, BRASS[2])
    c.px(22, 22, BRASS[2])
    if lore:
        c.poly([(17, 25), (20, 25), (20, 29), (18, 27), (17, 29)], colors[2])
        c.line(17, 25, 17, 28, colors[3])


def book(c, item_id):
    topic, stamp = BOOKS[item_id]
    colors = COVERS[topic]
    cover(c, colors, lore=item_id.startswith('lit_') or item_id == 'bormfar_journal')
    for y, row in enumerate(STAMPS[stamp]):
        for x, bit in enumerate(row):
            if bit == '#':
                c.rect(10+x*2, 8+y*2, 11+x*2, 9+y*2, colors[3])


def tome(c, ability_id):
    element, draw = ABILITY_ART[ability_id]
    cover(c, COVERS.get(element, COVERS["arcane"]))
    layer = Image.new("RGBA", (32, 32))
    draw(Pen(layer))
    emblem = np.asarray(layer.crop((2,2,30,30)).resize((14,14), Image.Resampling.NEAREST))
    target = c.a[8:22, 10:24]
    visible = emblem[:,:,3] > 0
    target[visible] = emblem[visible]


def lanar_fragment(c):
    ink = COVERS['water']
    c.poly([(7, 7), (21, 4), (25, 6), (27, 24), (20, 28), (10, 26)], ink[0])
    c.poly([(8, 8), (21, 5), (24, 7), (25, 22), (21, 24), (20, 27),
            (17, 26), (14, 27), (10, 25)], BONE[2])
    c.poly([(9, 8), (21, 5), (23, 7), (23, 21), (18, 22), (17, 25),
            (13, 23), (11, 24)], BONE[3])
    trace(c, [(10, 9), (15, 8), (20, 7)], ink[2])
    trace(c, [(15, 13), (17, 10), (20, 13), (17, 17), (15, 13)], ink[1])
    c.line(17, 11, 17, 19, ink[1])
    c.line(12, 21, 20, 19, ink[2])
    c.px(21, 10, ink[2])


def sealed_scroll(c):
    violet = COVERS['arcane']
    c.poly([(6, 12), (9, 7), (24, 6), (28, 8), (29, 11), (26, 15),
            (24, 21), (23, 25), (7, 27), (4, 24)], BONE[1])
    c.poly([(7, 12), (9, 8), (24, 7), (27, 8), (26, 11), (23, 15),
            (22, 21), (19, 24), (6, 25), (6, 22)], BONE[2])
    trace(c, [(7, 22), (8, 15), (10, 11)], BONE[3])
    trace(c, [(10, 8), (23, 7), (26, 8)], BONE[3])
    c.line(8, 25, 20, 24, BONE[3])
    c.poly([(7, 16), (22, 15), (24, 17), (22, 20), (5, 21)], violet[1])
    c.line(7, 16, 22, 15, violet[2])
    c.poly([(14, 14), (18, 15), (19, 19), (16, 22), (12, 20), (12, 16)], violet[0])
    c.poly([(14, 15), (17, 15), (18, 18), (16, 20), (13, 19), (13, 16)], violet[2])
    c.px(15, 17, violet[3])
    c.px(26, 10, BONE[3])


def vulture_note(c):
    soot = COVERS['earth']
    c.poly([(5, 8), (10, 6), (15, 8), (23, 5), (27, 8), (26, 14),
            (28, 19), (26, 26), (21, 25), (17, 28), (13, 26), (7, 27),
            (5, 22), (6, 17)], BONE[1])
    c.poly([(6, 9), (10, 7), (15, 9), (23, 6), (26, 8), (24, 14),
            (27, 19), (25, 24), (21, 23), (17, 26), (12, 25), (8, 26),
            (6, 22), (7, 17)], BONE[2])
    trace(c, [(6, 9), (10, 7), (15, 9), (23, 6)], BONE[3])
    trace(c, [(8, 20), (12, 21), (16, 23), (21, 22), (25, 24)], BONE[3])
    c.poly([(9, 12), (14, 14), (17, 11), (19, 14), (24, 10),
            (22, 15), (18, 17), (16, 18), (14, 16), (11, 16)], soot[1])
    c.px(17, 13, soot[0])
    trace(c, [(10, 22), (12, 19), (15, 20), (16, 23), (20, 21), (23, 21)], soot[1])


def powder_plans(c):
    """Skradzione szkice zamka (część 80): arkusze z rysunkiem zamka skałkowego i mosiężną pieczęcią cechu."""
    ink = COVERS['dark']
    c.poly([(4, 10), (21, 5), (26, 21), (9, 27)], BONE[1])
    c.poly([(6, 9), (23, 6), (28, 22), (11, 26)], BONE[2])
    c.poly([(7, 10), (22, 7), (26, 21), (12, 25)], BONE[3])
    trace(c, [(10, 19), (15, 18), (20, 16), (24, 15)], ink[1])
    trace(c, [(14, 16), (12, 12), (15, 10)], ink[1])
    c.line(17, 12, 18, 15, ink[2])
    c.px(16, 17, ink[0]); c.px(13, 11, ink[2])
    c.blob(21, 21, 2.2, 2.2, BRASS)


DOCUMENTS = {
    'powder_lock_plans': powder_plans,
    'lanar_fragment': lanar_fragment,
    'spellbook_random': sealed_scroll,
    'vulture_note': vulture_note,
}

