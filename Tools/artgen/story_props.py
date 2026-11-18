# Arthalion – grafiki miejsc i śladów, które gracz może zbadać.
from core import Canvas, R, hx, ramp
from features import iron_lantern, wood_pal


def cliff_eagle():
    c = Canvas(54, 52)
    rock = ramp(hx('#686a67'), 5, 0.32)
    slab = [(3, 43), (5, 18), (12, 8), (33, 4), (45, 11), (50, 29), (49, 45), (38, 49), (12, 49)]
    c.poly(slab, rock[1])
    c.poly([(5, 41), (7, 18), (13, 10), (33, 6), (40, 12), (45, 38), (36, 45), (12, 47)], rock[2])
    c.poly([(7, 17), (13, 10), (33, 6), (39, 12), (22, 14)], rock[3])
    c.poly([(43, 14), (50, 29), (49, 45), (38, 49), (43, 37)], rock[0])
    for x1, y1, x2, y2 in [(7, 24, 13, 20), (8, 36, 18, 37), (8, 39, 13, 40), (31, 42, 42, 38), (37, 13, 41, 18), (16, 13, 21, 12)]:
        c.line(x1, y1, x2, y2, rock[1])

    relief = ramp(hx('#a39e87'), 5, 0.34)
    wing = [(25, 26), (19, 21), (15, 17), (8, 14), (10, 22), (13, 27), (18, 31), (23, 30)]
    for points in (wing, [(53 - x, y) for x, y in wing]):
        c.poly([(x + 1, y + 2) for x, y in points], rock[0])
        c.poly(points, relief[2])
        for i in range(4):
            x1, y1 = points[3 + i]
            c.line(x1, y1, points[0][0] - 1, points[0][1] + i, relief[1])
        c.line(*points[3], *points[0], relief[4])
    body = [(25, 20), (30, 19), (33, 22), (30, 24), (29, 30), (32, 37), (27, 35), (22, 37), (24, 31), (23, 26)]
    c.poly([(x + 1, y + 1) for x, y in body], rock[0])
    c.poly(body, relief[3]); c.poly([(30, 19), (34, 20), (34, 23), (32, 22), (30, 22)], relief[4])
    c.px(30, 20, rock[0]); c.line(27, 26, 27, 34, relief[1])
    for x in (11, 14, 17):
        c.line(x, 39, x + 1, 37, rock[0]); c.px(x + 1, 39, relief[2])
    c.hline(18, 22, 40, rock[0]); c.line(21, 39, 22, 40, rock[0]); c.px(21, 41, rock[0])
    c.outline(k=0.48)
    return c


def scorched_banner(ribbon=True):
    c = Canvas(30, 47)
    wood = wood_pal('#503a28')
    cloth = ramp(hx('#4c7549'), 5, 0.36)
    ash = ramp(hx('#625345'), 5, 0.34)
    c.poly([(2, 44), (6, 40), (12, 39), (18, 40), (26, 44), (19, 45), (8, 45)], ash[1])
    c.line(12, 43, 14, 7, wood[0]); c.line(13, 43, 15, 5, wood[2]); c.line(14, 41, 16, 10, wood[3])
    c.line(15, 12, 24, 15, wood[0]); c.line(15, 11, 23, 13, wood[2])
    c.poly([(16, 12), (23, 14), (24, 21), (21, 20), (19, 23), (17, 21), (15, 24)], ash[0])
    c.poly([(16, 13), (21, 14), (21, 17), (19, 16), (17, 20), (16, 20)], cloth[1])
    if ribbon:
        silk = [(12, 17), (18, 18), (19, 22), (17, 26), (20, 31), (17, 30), (15, 27), (16, 22), (12, 21)]
        c.poly(silk, cloth[2]); c.line(12, 17, 18, 18, cloth[4]); c.line(18, 20, 16, 25, cloth[3])
        for x, y in [(17, 23), (16, 26), (18, 29)]:
            c.px(x, y, hx('#ced2aa'))
    for x, y in [(5, 43), (10, 42), (19, 43), (22, 44)]:
        c.hline(x, x + 1, y, ash[3])
    c.outline(k=0.43)
    return c


def signal_lamps(lit=False):
    c = Canvas(48, 43)
    iron = ramp(hx('#62666b'), 4, 0.34)
    slate = ramp(hx('#77716a'), 5, 0.32)
    c.poly([(3, 36), (9, 32), (37, 32), (45, 37), (40, 40), (7, 40)], slate[1])
    c.poly([(3, 36), (9, 32), (37, 32), (45, 37), (9, 37)], slate[3]); c.hline(9, 39, 39, slate[0])
    muted = [('#a64d50', '#6e3a36', '#452427'), ('#8aa789', '#577757', '#324e39'), ('#b8b9ab', '#828c8d', '#525d68')]
    white = ('#fffef0', '#eeefe0', '#b5c6c3')
    for (x, y), pane in zip(((11, 10), (24, 4), (37, 10)), muted):
        c.rect(x - 2, 32, x + 2, 35, iron[1]); c.vline(x, y + 14, 34, iron[2]); c.vline(x + 1, y + 14, 34, iron[0])
        iron_lantern(c, x, y, [hx(hex_color) for hex_color in (white if lit else pane)])
    c.outline(k=0.42)
    return c


def pass_watchtower():
    c = Canvas(46, 69)
    stone = ramp(hx('#77756e'), 5, 0.37)
    c.poly([(3, 62), (9, 56), (36, 57), (43, 62), (38, 66), (8, 66)], stone[0])
    # Złamany mur od strony traktu odsłania wnętrze pozbawione dachu.
    c.poly([(8, 49), (8, 20), (13, 20), (13, 13), (22, 8), (28, 8), (28, 12), (33, 10), (39, 15), (39, 54), (20, 60)], stone[1])
    c.poly([(10, 21), (15, 18), (15, 14), (22, 10), (27, 10), (27, 15), (33, 13), (38, 17), (31, 25), (20, 28)], stone[0])
    c.line(15, 14, 22, 10, stone[4]); c.hline(22, 27, 10, stone[3]); c.line(33, 13, 38, 17, stone[3])
    c.poly([(30, 25), (34, 22), (38, 17), (39, 54), (33, 62), (30, 62)], stone[1])
    for i, y in enumerate(range(29, 60, 6)):
        c.line(31, y, 38, y - 5, stone[0]); c.line(31, y + 1, 38, y - 4, stone[2])
        if i % 2 == 0:
            c.vline(34, y - 1, y + 2, stone[0])

    front = [(8, 20), (13, 20), (13, 25), (18, 25), (18, 29), (24, 29), (24, 25), (28, 23), (32, 25), (32, 60), (30, 64), (9, 63), (7, 59)]
    c.poly(front, stone[2])
    rng = R('pass_watchtower')
    for y in range(32, 63, 6):
        c.hline(8, 31, y, stone[1])
        for x in range(9 + y // 6 % 2 * 3, 31, 7):
            c.rect(x, y + 1, min(x + 5, 31), min(y + 4, 63), stone[rng.choice((2, 2, 3))])
            c.vline(x, y + 1, min(y + 5, 62), stone[1])
    c.line(8, 20, 12, 20, stone[4]); c.line(12, 24, 17, 25, stone[4]); c.hline(18, 23, 29, stone[4]); c.line(24, 25, 28, 23, stone[4]); c.line(28, 23, 32, 25, stone[3])
    # Szczelina strzelnicza, stary portal i pęknięcie muru.
    c.rect(26, 35, 28, 43, stone[0]); c.vline(29, 35, 44, stone[3]); c.hline(25, 29, 44, stone[3])
    c.poly([(13, 62), (13, 49), (17, 45), (22, 45), (26, 49), (26, 63)], stone[3])
    c.poly([(15, 62), (15, 50), (18, 47), (21, 47), (24, 50), (24, 63)], hx('#25252a'))
    c.hline(14, 25, 63, stone[1]); c.hline(13, 26, 64, stone[3])
    c.line(11, 28, 13, 37, stone[0]); c.line(13, 37, 12, 42, stone[0]); c.line(12, 42, 15, 46, stone[0])
    for x, y, w in [(5, 60, 5), (8, 64, 5), (33, 61, 5), (39, 63, 4), (37, 65, 3)]:
        c.poly([(x - 1, y), (x + 1, y - 2), (x + w - 1, y - 2), (x + w, y + 1), (x, y + 1)], stone[1])
        c.hline(x + 1, x + w - 1, y - 2, stone[3])
    c.outline(k=0.45)
    return c


def shield_cairn():
    c = Canvas(39, 36)
    stones = ramp(hx('#7b7060'), 5, 0.36)
    c.poly([(2, 30), (9, 24), (24, 23), (34, 27), (37, 32), (29, 34), (9, 34)], stones[1])
    for x, y, width in [(8, 29, 6), (13, 31, 6), (25, 30, 7), (31, 28, 4), (21, 32, 6)]:
        c.poly([(x - 2, y), (x, y - 3), (x + width - 3, y - 3), (x + width, y), (x + 2, y + 1)], stones[3])
        c.hline(x + 1, x + width, y, stones[2])
    for x, y, paint in [(10, 12, '#89564d'), (20, 8, '#ac8252'), (29, 14, '#734c40')]:
        p = ramp(hx(paint), 5, 0.34)
        c.poly([(x - 5, y), (x + 4, y - 1), (x + 5, y + 9), (x + 1, y + 16), (x - 4, y + 11)], stones[0])
        c.poly([(x - 4, y + 1), (x + 3, y), (x + 4, y + 8), (x + 1, y + 14), (x - 3, y + 10)], p[2])
        c.line(x - 3, y + 1, x + 3, y, p[4]); c.vline(x, y + 2, y + 8, p[3]); c.hline(x - 3, x + 2, y + 5, p[3]); c.px(x, y + 5, stones[4])
    c.rect(18, 19, 21, 21, hx('#a88858')); c.hline(18, 21, 19, hx('#d1b079'))
    c.outline(k=0.46)
    return c


def cliff_hook():
    c = Canvas(34, 39)
    stone = ramp(hx('#696a62'), 5, 0.36)
    c.poly([(2, 35), (6, 23), (15, 19), (25, 20), (31, 28), (31, 34), (24, 37), (7, 37)], stone[1])
    c.poly([(4, 31), (7, 24), (15, 20), (25, 21), (29, 27), (21, 31), (10, 33)], stone[3])
    c.line(8, 26, 14, 28, stone[1]); c.line(19, 21, 20, 25, stone[2]); c.hline(19, 28, 34, stone[0])
    rust = ramp(hx('#92624a'), 5, 0.34)
    c.thick(15, 28, 15, 11, rust[0], 4); c.thick(15, 12, 18, 7, rust[0], 4)
    c.thick(18, 7, 23, 8, rust[0], 4); c.thick(23, 8, 24, 14, rust[0], 4)
    c.line(14, 27, 14, 12, rust[2]); c.line(14, 12, 18, 6, rust[3]); c.line(18, 6, 23, 7, rust[3]); c.line(23, 7, 24, 13, rust[2]); c.px(24, 14, rust[4])
    c.outline(k=0.41)
    return c


def memory_nest():
    c = Canvas(44, 44)
    roots = wood_pal('#654d39')
    vine = ramp(hx('#665d38'), 5, 0.33)
    c.thick(4, 5, 10, 26, roots[1], 4); c.thick(38, 5, 34, 29, roots[1], 4)
    c.line(4, 5, 10, 26, roots[3]); c.line(37, 5, 33, 27, roots[3])
    c.thick(8, 15, 16, 28, roots[2], 3); c.line(36, 14, 29, 27, roots[3]); c.line(11, 25, 9, 35, roots[1]); c.line(34, 25, 39, 35, roots[1])
    c.ellipse(22, 31, 17, 10, roots[0]); c.ellipse(22, 28, 16, 7, vine[2]); c.ellipse(22, 27, 12, 4, roots[0])
    for x1, y1, x2, y2 in [(6, 29, 29, 36), (8, 33, 34, 34), (12, 36, 37, 28), (8, 29, 31, 38), (15, 39, 36, 33), (10, 31, 29, 33)]:
        c.line(x1, y1, x2, y2, vine[3]); c.line(x1, y1 + 1, x2, y2 + 1, vine[1])
    c.rect(15, 25, 17, 28, hx('#87634b')); c.hline(15, 18, 28, hx('#c2a081'))
    c.ellipse(27, 27, 2.5, 1.5, hx('#caaa62')); c.px(27, 27, roots[0]); c.px(22, 26, hx('#b4b8a5'))
    c.outline(k=0.44)
    return c


def powder_workshop_door():
    c = Canvas(44, 42)
    stone = ramp(hx('#615b58'), 5, 0.34)
    wood = wood_pal('#715238')
    metal = ramp(hx('#8b775a'), 5, 0.32)
    c.poly([(2, 36), (5, 20), (10, 11), (18, 7), (30, 9), (36, 17), (42, 35), (33, 39), (7, 39)], stone[1])
    c.poly([(5, 33), (8, 20), (12, 12), (21, 9), (29, 11), (37, 24), (39, 33)], stone[3])
    c.poly([(11, 36), (11, 21), (16, 15), (27, 15), (32, 21), (32, 36)], stone[0])
    c.poly([(13, 35), (13, 22), (17, 17), (26, 17), (30, 22), (30, 35)], wood[2])
    for x in (16, 20, 24, 28):
        c.vline(x, 22, 34, wood[1]); c.vline(x + 1, 22, 34, wood[3])
    for y in (24, 30):
        c.hline(13, 30, y, metal[1]); c.hline(14, 29, y - 1, metal[3]); c.px(27, y, metal[4])
    c.px(24, 27, metal[4]); c.px(25, 27, metal[2])
    c.thick(30, 16, 32, 7, metal[0], 3); c.thick(32, 7, 36, 7, metal[1], 2)
    c.line(30, 15, 32, 7, metal[3]); c.px(38, 5, hx('#918681', 175)); c.px(39, 2, hx('#9b948c', 135))
    c.outline(k=0.38)
    return c


def powder_exhaust_valve():
    c = Canvas(32, 32)
    copper = ramp(hx('#a66e42'), 5, 0.37)
    iron = ramp(hx('#676a65'), 5, 0.36)
    c.shadow(15, 28, 10, 2, 76)
    c.thick(6, 26, 15, 24, iron[1], 5)
    c.thick(16, 25, 16, 11, copper[1], 7); c.thick(16, 11, 24, 8, copper[1], 6)
    c.line(13, 24, 13, 13, copper[3]); c.line(14, 11, 24, 6, copper[4])
    c.rect(23, 5, 27, 12, iron[2]); c.line(27, 5, 27, 11, iron[0]); c.px(24, 6, iron[4])
    c.ellipse(14, 18, 7, 5, copper[0]); c.ellipse(14, 17, 6, 4, copper[3]); c.ellipse(14, 17, 4, 2, iron[0])
    c.hline(9, 19, 17, copper[2]); c.vline(14, 14, 20, copper[3]); c.px(14, 17, copper[4])
    c.outline(k=0.43)
    return c


def trail_props():
    bucket = Canvas(32, 32)
    wood = wood_pal('#9c7952')
    bucket.poly([(10, 18), (22, 18), (20, 28), (12, 28)], wood[1])
    bucket.rect(13, 20, 19, 26, wood[3])
    bucket.ellipse(16, 18, 6, 2, wood[4])
    bucket.ellipse(16, 18, 4, 1, hx('#57839a'))
    bucket.line(10, 18, 15, 13, hx('#786b53')); bucket.line(15, 13, 22, 18, hx('#aa9880'))

    bundle = Canvas(32, 32)
    for x, y in ((9, 25), (12, 22), (16, 26), (19, 23)):
        bundle.thick(x, y, x + 7, y - 6, wood[1], 3)
        bundle.line(x + 1, y - 1, x + 7, y - 6, wood[3])
        bundle.px(x, y, wood[4])
    bundle.line(12, 19, 21, 25, hx('#c6aa76'))

    basket = Canvas(32, 32)
    basket.poly([(9, 18), (23, 18), (21, 26), (11, 27)], wood[2])
    basket.ellipse(16, 18, 7, 2, wood[4])
    basket.ellipse(16, 18, 5, 1, wood[0])
    for y in (21, 24): basket.hline(11, 21, y, wood[3])
    basket.line(9, 17, 15, 12, wood[3]); basket.line(15, 12, 23, 17, wood[3])
    for x, y in ((12, 17), (16, 18), (19, 17), (23, 26), (25, 27), (27, 25)):
        basket.px(x, y, hx('#754263'))

    peat = Canvas(32, 32)
    for x, y in ((6, 24), (14, 25), (20, 24), (10, 18), (17, 18)):
        peat.poly([(x, y), (x + 2, y - 4), (x + 8, y - 4), (x + 9, y), (x + 6, y + 3), (x, y + 2)], hx('#49382f'))
        peat.hline(x + 2, x + 7, y - 3, hx('#82644d'))
        peat.px(x + 3, y - 1, hx('#685038'))
    props = {'trail_bucket': bucket, 'trail_wood': bundle, 'trail_basket': basket, 'trail_peat': peat}
    for name, canvas in props.items():
        canvas.outline(k=0.35)
        canvas.save('objects', name)
    return len(props)


def build():
    props = {
        'cliff_eagle': cliff_eagle(), 'banner_scorched': scorched_banner(), 'banner_scorched_bare': scorched_banner(False),
        'fort_signal_lamps': signal_lamps(), 'fort_signal_lamps_lit': signal_lamps(True), 'pass_watchtower': pass_watchtower(),
        'shield_cairn': shield_cairn(), 'cliff_hook': cliff_hook(), 'memory_nest': memory_nest(),
        'powder_workshop_door': powder_workshop_door(), 'powder_exhaust_valve': powder_exhaust_valve(),
    }
    for name, canvas in props.items():
        canvas.save('objects', name)
    return len(props) + trail_props()
