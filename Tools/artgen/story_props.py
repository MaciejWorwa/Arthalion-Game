# Arthalion – grafiki miejsc i śladów, które gracz może zbadać.
from core import Canvas, R, hx, ramp, mul
from features import bench, iron_lantern, wood_pal


def forge_mug(upside_down=False):
    c = bench('forge_mug_bench', '#73563d')
    wood = wood_pal('#73563d')
    c.hline(5, 10, 18, wood[2])
    c.hline(22, 27, 18, wood[2])
    c.px(10, 17, hx('#c4a475'))
    c.px(22, 19, hx('#b79564'))
    c.ellipse(16, 18, 5, 1, wood[1])

    mug = Canvas(12, 11)
    clay = ramp(hx('#b46e4e'), 5, 0.47)
    mug.line(7, 4, 9, 4, clay[3])
    mug.vline(9, 4, 6, clay[2])
    mug.line(9, 6, 7, 7, clay[1])
    if upside_down:
        mug.poly([(3, 3), (6, 3), (8, 8), (7, 9), (2, 9), (1, 8)], clay[2])
        mug.hline(3, 6, 3, clay[4])
        mug.line(3, 4, 2, 7, clay[3])
        mug.hline(2, 7, 8, clay[3])
    else:
        mug.poly([(1, 4), (8, 4), (7, 8), (6, 9), (3, 9), (2, 8)], clay[2])
        mug.ellipse(4.5, 4, 3.5, 1.4, clay[4])
        mug.hline(3, 6, 4, clay[0])
        mug.vline(3, 6, 7, clay[3])
    mug.line(8, 4, 9, 5, hx('#d1b489'))
    mug.outline(k=0.4)
    c.paste(mug, 11, 9)
    return c


def notched_axe_handle():
    c = Canvas(32, 32)
    cloth = ramp(hx('#544e3c'), 5, 0.4)
    wood = wood_pal('#a36f42')
    c.shadow(16, 25, 13, 3, 65)
    c.poly([(4, 20), (5, 13), (10, 12), (12, 7), (23, 9), (25, 14), (28, 19), (23, 23), (18, 23), (16, 28), (4, 27)], cloth[2])
    c.line(6, 23, 9, 15, cloth[4]); c.line(11, 26, 12, 19, cloth[1]); c.line(17, 10, 21, 13, cloth[3])
    grip = [(5, 25), (7, 23), (13, 21), (18, 17), (22, 11), (25, 6), (27, 5), (29, 7), (27, 12), (24, 17), (20, 22), (13, 26), (7, 29), (5, 28)]
    c.poly(grip, wood[1]); c.line(7, 25, 15, 22, wood[4]); c.line(15, 22, 21, 17, wood[3]); c.line(21, 17, 27, 7, wood[4])
    c.line(8, 27, 16, 24, wood[2]); c.line(18, 22, 24, 15, wood[2]); c.line(25, 9, 28, 8, wood[0])
    for x, y, length in ((13, 23, 2), (16, 21, 3), (19, 18, 4)):
        c.line(x, y, x + 1, y + length - 1, wood[0]); c.px(x + 2, y + length - 1, wood[3])
    c.outline(k=0.42)
    return c


def wiesna_reeds(with_rope=True):
    c = Canvas(32, 32)
    c.ellipse(17, 26, 12, 3, hx('#424635'))
    for x, y, tip in ((7, 9, 4), (11, 5, 10), (15, 10, 17), (21, 4, 22), (25, 8, 28)):
        c.line(x, 26, tip, y, hx('#a39b5d')); c.line(x, 25, x - 4, 18, hx('#727d46'))
        c.vline(tip, y - 2, y + 1, hx('#60503a'))
    if with_rope:
        rope = ramp(hx('#bd8e52'), 5, 0.39)
        c.ellipse(16, 21, 9, 5, rope[0]); c.ellipse(16, 20, 8, 4, rope[3]); c.ellipse(17, 20, 5, 2, hx('#51513a'))
        c.thick(10, 20, 11, 12, rope[2], 2); c.thick(11, 13, 19, 11, rope[3], 2)
        c.thick(19, 11, 22, 15, rope[2], 3); c.line(20, 11, 20, 14, hx('#e7c19a')); c.line(22, 12, 22, 15, hx('#d6b7a4'))
        c.line(22, 15, 23, 23, rope[2]); c.px(24, 23, rope[4]); c.px(23, 24, rope[3])
    c.outline(k=0.38)
    return c


def frosted_sarcophagus():
    c = Canvas(40, 34)
    stone = ramp(hx('#819198'), 5, 0.42)
    c.shadow(20, 27, 17, 3, 90)
    top = [(3, 16), (8, 10), (28, 5), (36, 10), (37, 16), (30, 22), (10, 26), (4, 23)]
    c.poly([(x, y + 5) for x, y in top], stone[0]); c.poly(top, stone[2])
    c.poly([(5, 16), (9, 12), (28, 7), (34, 10), (34, 15), (29, 19), (10, 23), (6, 22)], stone[3])
    c.line(8, 11, 28, 6, stone[4]); c.line(11, 24, 31, 20, stone[1]); c.line(11, 27, 30, 23, stone[3])
    crack = [(23, 11), (21, 15), (24, 17), (22, 20), (23, 24), (21, 27)]
    for (x, y), (xx, yy) in zip(crack, crack[1:]):
        c.line(x + 1, y, xx + 1, yy, hx('#b6cbd1')); c.line(x, y, xx, yy, stone[0])
    for x, y in ((8, 14), (12, 12), (18, 10), (27, 9), (31, 10), (10, 21), (28, 18), (34, 13)):
        c.px(x, y, hx('#d3e3e6'))
    c.outline(k=0.46)
    return c


def poacher_cages(opened=False):
    c = Canvas(48, 36)
    wood = wood_pal('#896645')
    bars = ramp(hx('#7c7d71'), 5, 0.36)
    cloth = ramp(hx('#666946'), 5, 0.37)
    c.shadow(24, 31, 21, 3, 88)
    for x, y in ((4, 12), (23, 15)):
        c.poly([(x, y), (x + 5, y - 5), (x + 19, y - 4), (x + 22, y), (x + 22, y + 11), (x + 17, y + 16), (x, y + 15)], wood[0])
        c.rect(x + 1, y + 1, x + 16, y + 14, bars[0])
        c.poly([(x + 17, y + 1), (x + 21, y - 2), (x + 21, y + 10), (x + 17, y + 14)], wood[2])
        c.hline(x, x + 17, y + 14, wood[3])
        if not opened:
            c.ellipse(x + 9, y + 10, 4, 2, hx('#859a58')); c.ellipse(x + 12, y + 8, 2, 2, hx('#adc37b'))
            c.px(x + 13, y + 8, bars[0]); c.px(x + 14, y + 9, hx('#c5a362'))
            for offset in (2, 6, 10, 14, 17): c.vline(x + offset, y + 2, y + 13, bars[3])
            c.rect(x + 8, y + 6, x + 11, y + 7, wood[4])
        else:
            c.poly([(x, y + 12), (x + 17, y + 13), (x + 14, y + 17), (x - 2, y + 16)], bars[1])
            c.line(x - 1, y + 16, x + 14, y + 17, bars[4]); c.px(x + 12, y + 11, hx('#aec879'))
        c.poly([(x - 1, y + 2), (x + 3, y - 4), (x + 6, y - 6), (x + 19, y - 5), (x + 22, y - 1), (x + 17, y + 3), (x + 14, y + 2), (x + 10, y + 4), (x + 5, y + 2)], cloth[2])
        c.line(x + 5, y - 5, x + 18, y - 4, cloth[4]); c.line(x + 1, y + 1, x + 9, y + 2, cloth[3])
    c.outline(k=0.42)
    return c


def tiara_roots(state='tiara'):
    c = Canvas(40, 35)
    roots = wood_pal('#6c583b')
    stone = ramp(hx('#84847a'), 5, 0.37)
    moss = ramp(hx('#677e45'), 5, 0.38)
    c.shadow(20, 28, 17, 4, 95)
    ground = stone if state in ('taken', 'stone', 'sealed') else moss
    c.ellipse(20, 25, 15, 6, ground[1]); c.ellipse(19, 23, 13, 5, ground[2])
    for x, y, end in ((3, 20, 14), (6, 11, 16), (35, 13, 25), (37, 23, 28), (6, 30, 17), (31, 30, 23)):
        grain = stone if state == 'stone' or (state != 'hidden' and x < 6) else roots
        c.thick(x, y, end, 23, grain[1], 4); c.line(x + 1, y - 1, end, 22, grain[3])
        c.px(x + 1, y + 1, moss[3])
    if state == 'tiara':
        silver = ramp(hx('#9b999a'), 5, 0.43)
        c.ellipse(20, 21, 9, 5, silver[0]); c.ellipse(20, 19, 9, 4, silver[3]); c.ellipse(20, 19, 7, 2, moss[0])
        c.poly([(11, 20), (15, 23), (17, 20), (20, 23), (23, 19), (26, 22), (29, 19), (27, 25), (14, 26)], silver[1])
        c.line(14, 24, 25, 23, silver[3]); c.px(23, 20, silver[4]); c.px(18, 23, hx('#8e7a5b'))
    elif state == 'hidden':
        c.thick(13, 18, 27, 25, roots[1], 5); c.line(14, 17, 27, 23, roots[3])
        c.thick(24, 17, 15, 25, roots[2], 4); c.line(24, 17, 17, 23, moss[4])
    else:
        c.ellipse(20, 22, 8, 4, stone[0]); c.ellipse(20, 21, 7, 2, ground[2])
        if state == 'sealed':
            for x, y in ((12, 20), (17, 17), (23, 17), (28, 20), (25, 25), (18, 26), (12, 24)):
                c.ellipse(x, y, 2, 1.5, stone[3]); c.px(x, y - 1, stone[4])
    c.outline(k=0.42)
    return c


def exile_shield():
    c = Canvas(34, 32)
    wood = wood_pal('#735138')
    c.shadow(17, 25, 14, 3, 84)
    for x, y, end in ((3, 8, 12), (5, 24, 12), (25, 9, 22), (30, 19, 20)):
        c.thick(x, y, end, 19, wood[1], 4); c.line(x, y, end, 18, wood[3])
    c.poly([(7, 13), (17, 6), (27, 10), (26, 20), (18, 27), (9, 24)], wood[0])
    c.poly([(9, 13), (17, 8), (25, 11), (24, 20), (18, 24), (10, 22)], wood[3])
    for x, y, bottom in ((12, 12, 22), (17, 9, 24), (22, 10, 21)):
        c.line(x, y, x + 1, bottom, wood[1]); c.px(x, y - 1, hx('#a19476'))
    for y in (14, 17, 20): c.hline(14, 21, y, wood[0]); c.px(16, y, wood[4])
    c.line(9, 14, 10, 21, hx('#79864c')); c.line(24, 12, 24, 17, hx('#8a8a72'))
    c.outline(k=0.41)
    return c


def exile_helmet():
    c = Canvas(32, 32)
    ice = ramp(hx('#7ca1b3'), 5, 0.38)
    iron = ramp(hx('#797d84'), 5, 0.42)
    c.poly([(2, 25), (7, 18), (15, 19), (19, 16), (28, 20), (30, 26), (23, 29), (8, 29)], ice[1])
    c.line(4, 25, 12, 23, ice[3]); c.line(18, 26, 24, 22, ice[4]); c.line(24, 25, 29, 26, ice[2])
    c.poly([(7, 20), (8, 13), (12, 8), (20, 8), (25, 13), (26, 19), (23, 23), (11, 23)], iron[0])
    c.poly([(9, 18), (10, 13), (14, 9), (19, 9), (23, 13), (24, 18), (20, 20), (11, 21)], iron[2])
    c.line(11, 15, 15, 10, iron[4]); c.line(16, 9, 16, 17, iron[3]); c.hline(15, 23, 18, iron[4])
    c.hline(16, 22, 19, iron[0]); c.vline(19, 17, 22, iron[3]); c.px(13, 20, iron[4])
    c.line(8, 22, 14, 24, ice[4]); c.line(19, 24, 24, 23, ice[3]); c.px(14, 6, ice[4])
    c.outline(k=0.43)
    return c


def exile_inscription(scorched=False):
    c = Canvas(36, 34)
    rock = ramp(hx('#625953' if scorched else '#787b68'), 5, 0.44)
    c.shadow(18, 28, 15, 3, 76)
    if scorched:
        c.poly([(2, 25), (5, 11), (10, 5), (25, 3), (32, 10), (34, 25), (12, 28)], rock[1])
        c.poly([(6, 23), (8, 12), (13, 8), (25, 6), (29, 12), (31, 23)], rock[2])
        c.poly([(14, 25), (15, 19), (13, 13), (18, 8), (22, 15), (24, 21), (24, 25)], rock[0])
        c.ellipse(18, 27, 9, 3, rock[0]); c.line(12, 27, 20, 26, hx('#866749')); c.line(16, 29, 23, 26, hx('#5d4937'))
        start, end, y = 10, 27, 14
    else:
        c.poly([(3, 23), (7, 16), (18, 12), (28, 14), (33, 20), (30, 26), (17, 29), (6, 27)], rock[1])
        c.poly([(5, 22), (9, 16), (19, 13), (27, 15), (31, 20), (25, 23), (13, 25)], rock[3])
        for x, yy in ((4, 24), (9, 26), (22, 26), (30, 23)): c.hline(x, x + 2, yy, hx('#77834e'))
        start, end, y = 10, 26, 17
    for row in range(2):
        for x in range(start + row, end, 4):
            yy = y + 3 * row - (x - start) // 7
            c.line(x, yy, x + 1, yy + 1, rock[0]); c.px(x + 2, yy + 1, rock[4])
    c.outline(k=0.43)
    return c


def exile_pennant():
    c = Canvas(32, 39)
    wood = wood_pal('#635445')
    cloth = ramp(hx('#8c775d'), 5, 0.41)
    c.shadow(12, 34, 9, 2, 79)
    c.thick(9, 35, 12, 5, wood[1], 5); c.line(9, 31, 11, 7, wood[3]); c.line(11, 16, 4, 9, wood[2])
    c.thick(11, 11, 28, 8, wood[1], 3); c.line(14, 10, 28, 7, wood[4])
    c.poly([(15, 10), (25, 9), (27, 23), (24, 22), (23, 27), (19, 24), (18, 29), (15, 25), (14, 16)], cloth[2])
    c.line(15, 11, 25, 10, cloth[4]); c.line(15, 14, 17, 24, cloth[3]); c.line(25, 11, 27, 23, cloth[1])
    for x, y in ((18, 14), (20, 14), (23, 13), (18, 17), (21, 17), (23, 16), (19, 20), (22, 20)):
        c.px(x, y, cloth[0]); c.px(x + 1, y + 1, cloth[1])
    c.outline(k=0.42)
    return c


def marked_camp_trail():
    c = Canvas(32, 36)
    wood = wood_pal('#785840')
    dirt = ramp(hx('#78634a'), 5, 0.41)
    for x in (14, 23):
        c.thick(x - 3, 34, x, 23, dirt[1], 3); c.thick(x, 23, x + 4, 18, dirt[2], 2)
    for x, y in ((18, 29), (20, 25), (21, 21)):
        c.rect(x, y, x + 1, y + 1, dirt[0]); c.px(x + 1, y + 2, dirt[4])
    c.poly([(2, 30), (5, 24), (6, 9), (12, 5), (13, 9), (13, 23), (16, 29), (10, 31)], wood[1])
    c.ellipse(9, 8, 4, 2, wood[4]); c.line(7, 11, 6, 26, wood[3]); c.line(12, 13, 12, 25, wood[0])
    c.line(7, 16, 10, 14, wood[4]); c.line(10, 14, 11, 17, wood[4]); c.line(8, 19, 11, 18, wood[3])
    c.outline(k=0.36)
    return c


def crew_manifest():
    c = Canvas(32, 32)
    wood = wood_pal('#725440')
    paper = ramp(hx('#d7c398'), 5, 0.43)
    c.shadow(16, 25, 14, 3, 80)
    c.poly([(3, 16), (23, 7), (27, 12), (7, 21)], wood[1]); c.line(4, 16, 23, 8, wood[4])
    c.thick(5, 16, 5, 10, wood[2], 3); c.thick(24, 10, 26, 4, wood[2], 3)
    c.poly([(9, 19), (14, 15), (20, 15), (24, 14), (28, 20), (26, 25), (20, 26), (12, 27)], wood[0])
    c.poly([(11, 19), (14, 16), (20, 17), (23, 15), (26, 21), (25, 23), (20, 24), (13, 25)], paper[3])
    c.line(19, 17, 20, 24, paper[1]); c.px(24, 21, hx('#9f503f'))
    c.line(14, 19, 17, 18, paper[1]); c.line(15, 22, 18, 21, paper[1]); c.line(21, 19, 23, 18, paper[1])
    c.outline(k=0.43)
    return c


def blood_vein():
    """Krwawa żyła w Kazallachu: bazaltowa ściana z rudą barwy zaschniętej krwi, kolonia czarnych czerwców
    i kilof porzucony przez górników sztygara Odruna."""
    c = Canvas(32, 34)
    c.shadow(16, 29, 14, 3, 85)
    rock = ramp(hx('#3e3638'), 5, 0.4)
    m = c.ellipse_mask(16, 20, 13, 11) | c.ellipse_mask(9, 23, 7, 7) | c.ellipse_mask(23, 22, 7, 7)
    c.shaded(m, rock, 15, 18, 13, 11)
    blood = ramp(hx('#8e1b22'), 5, 0.45)
    for (x0, y0, x1, y1) in ((6, 22, 12, 16), (12, 16, 18, 19), (18, 19, 26, 13), (14, 24, 21, 21), (21, 21, 27, 24), (10, 27, 14, 24)):
        c.thick(x0, y0, x1, y1, blood[1], 2); c.line(x0, y0 - 1, x1, y1 - 1, blood[3])
    for (x, y) in ((12, 15), (19, 18), (25, 13), (20, 21)):
        c.px(x, y, blood[4])
    for (x, y) in ((9, 20), (15, 18), (23, 16), (17, 23), (25, 22), (11, 25), (20, 14)):   # czerwce
        c.px(x, y, hx('#191215')); c.px(x + 1, y, hx('#191215')); c.px(x, y - 1, hx('#7c2228'))
    wood = ramp(hx('#7b5636'), 4, 0.38)
    c.thick(22, 30, 29, 21, wood[1], 2); c.line(22, 29, 29, 20, wood[3])   # trzonek kilofa
    c.thick(25, 18, 31, 23, hx('#7d8088'), 2); c.line(25, 17, 31, 22, hx('#b6bac2'))   # żeleźce
    c.outline(k=0.42)
    return c


def smuggler_camp():
    c = Canvas(46, 36)
    wood = wood_pal('#8d6745')
    c.shadow(23, 29, 19, 4, 84)
    hull = [(4, 21), (8, 13), (23, 7), (39, 10), (34, 18), (20, 24), (9, 25)]
    c.poly(hull, wood[0]); c.poly([(6, 21), (10, 15), (24, 9), (36, 11), (32, 16), (19, 22), (10, 23)], wood[3])
    c.poly([(11, 18), (24, 11), (33, 12), (29, 16), (16, 21)], wood[1])
    for x, y in ((14, 16), (21, 13), (28, 10)):
        c.line(x, y, x + 2, y + 4, wood[4])
    c.line(7, 22, 19, 23, wood[2]); c.line(20, 23, 33, 17, wood[2])
    c.ellipse(32, 28, 8, 4, hx('#696255')); c.ellipse(32, 28, 5, 2, hx('#443a37'))
    c.poly([(28, 28), (27, 25), (30, 25), (32, 20), (34, 25), (36, 24), (36, 28), (32, 30)], hx('#cf6d39'))
    c.poly([(30, 28), (32, 24), (34, 27), (34, 29), (31, 29)], hx('#f5c161'))
    c.line(33, 19, 35, 16, hx('#a69d87', 150)); c.line(35, 15, 37, 14, hx('#9f9c93', 102))
    c.outline(k=0.42)
    return c


def black_altar():
    c = Canvas(36, 37)
    stone = ramp(hx('#514956'), 5, 0.41)
    c.shadow(18, 31, 15, 3, 95)
    c.poly([(4, 28), (16, 23), (32, 26), (32, 31), (20, 35), (4, 32)], stone[1])
    c.poly([(9, 16), (27, 14), (27, 27), (20, 30), (9, 27)], stone[0])
    c.poly([(3, 15), (16, 7), (33, 11), (33, 16), (21, 23), (3, 20)], stone[1])
    c.poly([(3, 15), (16, 7), (33, 11), (21, 19)], stone[3]); c.line(5, 15, 16, 8, stone[4])
    c.poly([(10, 14), (17, 10), (26, 12), (20, 16)], stone[0]); c.line(12, 14, 17, 11, hx('#89668c'))
    c.line(12, 23, 12, 26, stone[2]); c.line(20, 23, 20, 29, stone[3]); c.outline(k=0.47)
    return c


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


def penitent_stones():
    """Kamienie pokutne wokół Spętanego Pokutnika: krąg płaskich, omszałych płyt, największa z wyrytym wyrokiem,
    i koniec zardzewiałego łańcucha wbity w ziemię."""
    c = Canvas(32, 32)
    stone = ramp(hx('#8a8a80'), 5, 0.42)
    moss = hx('#5f8a46')
    c.shadow(16, 24, 14, 4, 70)
    for x, y, rx, ry in ((5, 22, 3, 2), (11, 27, 3, 2), (21, 27, 3, 2), (27, 22, 3, 2), (8, 15, 2.5, 2)):
        c.ellipse(x, y, rx, ry, stone[1]); c.ellipse(x, y - 1, rx - 0.5, ry - 0.5, stone[3])
        c.px(int(x - 1), int(y - 1), moss)
    c.poly([(16, 8), (23, 9), (25, 20), (21, 23), (14, 22), (13, 12)], stone[2])
    c.poly([(16, 9), (22, 10), (23, 19), (16, 21), (14, 13)], stone[3])
    for y in (12, 15, 18):
        c.hline(16, 21, y, stone[0])
    c.line(15, 9, 13, 20, stone[4])
    c.px(22, 11, moss); c.px(23, 12, moss); c.px(14, 21, moss)
    rust = ramp(hx('#8a4a2a'), 4, 0.4)
    for k, (x, y) in enumerate(((27, 14), (28, 16), (27, 18), (28, 20))):
        c.ellipse(x, y, 1.3, 1, rust[1 + k % 2])
    c.vline(28, 21, 24, rust[0])
    c.outline(k=0.38)
    return c


def menhir_chipped():
    """Wyszczerbiony menhir zewnętrznej linii: przechylony, z pęknięciem przez całą wysokość i rzędem zardzewiałych klinów,
    u podnóża zbutwiałe sanie do wożenia kamienia."""
    c = Canvas(32, 44)
    stone = ramp(hx('#7c8478'), 5, 0.44)
    moss = ramp(hx('#557a3e'), 3, 0.4)
    c.shadow(16, 40, 11, 3, 80)
    c.poly([(9, 40), (8, 18), (11, 7), (16, 3), (21, 6), (24, 17), (23, 40)], stone[1])
    c.poly([(10, 39), (10, 18), (12, 8), (16, 5), (19, 8), (20, 39)], stone[3])
    c.line(16, 5, 13, 38, stone[4])
    crack = [(18, 6), (17, 12), (19, 17), (17, 23), (19, 29), (18, 36)]
    for a, b in zip(crack, crack[1:]):
        c.line(a[0], a[1], b[0], b[1], stone[0])
    rust = ramp(hx('#94502a'), 4, 0.42)
    for x, y in ((17, 12), (19, 17), (17, 23), (19, 29)):
        c.rect(x, y - 1, x + 2, y, rust[1]); c.px(x + 2, y - 1, rust[3])
    for x, y in ((9, 21), (10, 22), (22, 12), (23, 14), (11, 31), (21, 34), (22, 33)):
        c.px(x, y, moss[1])
    wood = wood_pal('#5e4a36')
    c.line(2, 41, 12, 41, wood[1]); c.line(3, 39, 12, 39, wood[2]); c.vline(4, 39, 41, wood[0]); c.vline(10, 39, 41, wood[0])
    c.outline(k=0.36)
    return c


def grove_signpost():
    """Omszały słup z wyciętym liściem dębu – znak ścieżki do Gaju Druidów."""
    c = Canvas(32, 40)
    wood = wood_pal('#6e5440')
    leaf = ramp(hx('#6f9a46'), 4, 0.4)
    c.shadow(16, 37, 7, 2, 80)
    c.rect(14, 8, 18, 37, wood[2]); c.vline(14, 8, 37, wood[3]); c.vline(18, 8, 37, wood[0])
    c.poly([(13, 8), (16, 5), (19, 8)], wood[1])
    c.poly([(16, 11), (19, 14), (18, 16), (20, 18), (17, 22), (16, 25), (15, 22), (12, 18), (14, 16), (13, 14)], leaf[1])
    c.line(16, 12, 16, 24, leaf[3])
    for x, y in ((14, 30), (15, 31), (18, 28), (17, 33), (14, 35)):
        c.px(x, y, hx('#5a7e40'))
    c.outline(k=0.36)
    return c


def mammoth_graveyard():
    """Cmentarzysko mamutów: czaszka z dwoma zakrzywionymi ciosami, żebra jak łuki, rozłupane kości i kostny pył."""
    c = Canvas(40, 36)
    bone = ramp(hx('#ddd4bc'), 5, 0.38)
    old = ramp(hx('#d7b56a'), 5, 0.4)
    c.shadow(20, 31, 17, 4, 70)
    for x0 in (4, 9, 14):   # żebra
        c.line(x0, 31, x0 + 3, 19, bone[2]); c.line(x0 + 3, 19, x0 + 7, 17, bone[3]); c.line(x0 + 1, 31, x0 + 4, 20, bone[1])
    c.blob(27, 23, 7, 6, bone)   # czaszka
    c.ellipse(25, 22, 1.6, 1.4, hx('#4a3e30')); c.ellipse(30, 22, 1.4, 1.2, hx('#4a3e30'))
    c.rect(24, 26, 31, 28, bone[1])
    for k in range(9):   # dwa ciosy – żółte jak bursztyn
        c.thick(24 - k, 27 + int(k * 0.35) - (k * k) // 12, 23 - k, 27 + int(k * 0.35) - (k * k) // 12, old[3 - (k > 5)], 2)
        c.px(33 + k // 2, 27 - k // 2 - (k // 4), old[2]); c.px(34 + k // 2, 27 - k // 2 - (k // 4), old[3])
    for x, y in ((8, 33), (12, 32), (34, 32), (36, 30), (18, 33)):   # odłamki i pył
        c.px(x, y, bone[3]); c.px(x + 1, y, bone[1])
    c.line(31, 31, 36, 33, bone[2])
    c.outline(k=0.36)
    return c


def drakdorn_tablets():
    """Nisza w błękitnym kamieniu z trzema płytami: kręgi glifów wokół wyrytego serca smoka."""
    c = Canvas(32, 40)
    stone = ramp(hx('#5c86a8'), 5, 0.42)
    glow = (150, 225, 255, 255)
    c.shadow(16, 37, 13, 3, 80)
    c.rect(3, 6, 28, 37, stone[1]); c.rect(4, 7, 27, 36, stone[2])
    c.poly([(3, 6), (16, 1), (28, 6)], stone[3])
    c.rect(6, 10, 25, 34, stone[0])
    for i, x in enumerate((7, 13, 19)):   # trzy płyty
        c.rect(x, 12, x + 5, 32, stone[3]); c.vline(x, 12, 32, stone[4])
        c.ellipse(x + 2.5, 19, 1.6, 1.6, (230, 90, 80, 255) if i == 1 else glow)
        for y in (24, 27, 30):
            c.hline(x + 1, x + 4, y, glow)
    c.outline(k=0.36)
    return c


def quest_props():
    return {
        'forge_mug': forge_mug(), 'forge_mug_inverted': forge_mug(True), 'notched_axe_handle': notched_axe_handle(),
        'wiesna_rope': wiesna_reeds(), 'wiesna_reeds': wiesna_reeds(False), 'frosted_sarcophagus': frosted_sarcophagus(),
        'poacher_cages': poacher_cages(), 'poacher_cages_open': poacher_cages(True),
        'tiara_roots': tiara_roots(), 'tiara_roots_hidden': tiara_roots('hidden'), 'tiara_roots_empty': tiara_roots('taken'),
        'tiara_roots_stone': tiara_roots('stone'), 'tiara_roots_sealed': tiara_roots('sealed'),
        'exile_shield': exile_shield(), 'exile_helmet': exile_helmet(), 'exile_water_inscription': exile_inscription(),
        'exile_fire_inscription': exile_inscription(True), 'exile_pennant': exile_pennant(),
        'marked_camp_trail': marked_camp_trail(), 'crew_manifest': crew_manifest(), 'smuggler_camp': smuggler_camp(),
        'black_altar': black_altar(),
    }


def arena_gate():
    """Brama Amfiteatru Kaldornu: łuk z jasnego kamienia z płaskorzeźbami, w środku podniesiona do połowy krata, za nią ciemny tunel."""
    c = Canvas(32, 48)
    stone = ramp(hx('#d6cbb4'), 5, 0.3)
    iron = ramp(hx('#4c4c52'), 4, 0.35)
    c.rect(1, 4, 30, 47, stone[2])
    c.rect(1, 2, 30, 6, stone[3]); c.hline(1, 30, 2, stone[4])
    c.rect(7, 12, 24, 47, (26, 20, 18, 255))
    c.ellipse(15.5, 12, 8.5, 6, (26, 20, 18, 255))
    c.ellipse(15.5, 12, 9.5, 7, stone[1]); c.ellipse(15.5, 12, 8.5, 6, (26, 20, 18, 255))
    for x in range(8, 24, 3):
        c.vline(x, 8, 30, iron[2]); c.vline(x + 1, 8, 30, iron[1])
    for y in (14, 20, 26):
        c.hline(7, 24, y, iron[2])
    for x in range(8, 24, 3):
        c.px(x, 31, iron[3]); c.px(x, 32, iron[0])
    # płaskorzeźby: walczący po obu stronach łuku
    for ox in (3, 26):
        c.vline(ox, 18, 24, stone[0]); c.px(ox, 17, stone[0]); c.line(ox, 20, ox + 2, 18, stone[0]); c.line(ox, 24, ox - 1, 27, stone[0]); c.line(ox, 24, ox + 1, 27, stone[0])
    c.hline(5, 26, 6, stone[1]); c.px(15, 4, hx('#c8a040')); c.px(16, 4, hx('#c8a040'))
    c.outline(k=0.35)
    return c


def build():
    props = quest_props() | {
        'cliff_eagle': cliff_eagle(), 'banner_scorched': scorched_banner(), 'banner_scorched_bare': scorched_banner(False),
        'fort_signal_lamps': signal_lamps(), 'fort_signal_lamps_lit': signal_lamps(True), 'pass_watchtower': pass_watchtower(),
        'shield_cairn': shield_cairn(), 'cliff_hook': cliff_hook(), 'memory_nest': memory_nest(),
        'powder_workshop_door': powder_workshop_door(), 'powder_exhaust_valve': powder_exhaust_valve(),
        'blood_vein': blood_vein(),
        'penitent_stones': penitent_stones(), 'menhir_chipped': menhir_chipped(), 'grove_signpost': grove_signpost(),
        'mammoth_graveyard': mammoth_graveyard(), 'drakdorn_tablets': drakdorn_tablets(),
        'arena_gate': arena_gate(),
    } | powder_props()
    for name, canvas in props.items():
        canvas.save('objects', name)
    return len(props) + trail_props()

# --- część 80: Sztolnia Prochmistrza
def powder_lever(pulled=False):
    """Dźwignia bramy-zamka: żelazna podstawa przy ścianie, mosiężne ramię, łańcuch w górę (przestawiona – ramię opuszczone)."""
    c = Canvas(32, 32)
    iron = ramp(hx('#5f605d'), 5, 0.36)
    brass = ramp(hx('#b48a3c'), 5, 0.38)
    c.shadow(16, 28, 9, 2, 80)
    c.rect(10, 22, 21, 27, iron[1]); c.hline(10, 21, 22, iron[3]); c.hline(10, 21, 27, iron[0])
    c.rect(13, 19, 18, 22, iron[2]); c.px(13, 19, iron[3])
    for y in range(1, 18, 2):
        c.px(24, y, iron[3] if y % 4 == 1 else iron[1]); c.px(25, y + 1, iron[2])
    if pulled:
        c.thick(16, 20, 26, 26, brass[1], 3); c.line(16, 19, 26, 25, brass[3])
        c.blob(27, 26, 2.5, 2.5, brass); c.line(24, 17, 25, 24, iron[2])
    else:
        c.thick(16, 20, 21, 7, brass[1], 3); c.line(15, 19, 20, 7, brass[3])
        c.blob(21, 6, 2.5, 2.5, brass); c.line(22, 6, 24, 17, iron[2])
    c.px(15, 21, brass[4])
    c.outline(k=0.42)
    return c


def guild_agent_remains():
    """Zwłoki gnoma z cechu rusznikarzy: płaszcz z mosiężną naszywką, osmalona głowa, notes obok i smuga krwi."""
    c = Canvas(40, 32)
    cloak = ramp(hx('#4c5a6b'), 5, 0.36)
    skin = ramp(hx('#c79a7a'), 4, 0.32)
    c.line(2, 27, 12, 24, hx('#5a1d1a', 200)); c.line(3, 28, 12, 25, hx('#6e2420', 170))
    c.shadow(21, 27, 14, 3, 80)
    c.blob(21, 22, 10, 5, cloak)
    c.thick(12, 24, 6, 27, cloak[1], 3); c.thick(30, 22, 35, 26, cloak[1], 3)
    c.blob(33, 18, 4, 3.5, skin); c.px(32, 16, hx('#2a201c')); c.px(35, 16, hx('#2a201c'))
    c.ellipse(33, 15, 3.5, 1.5, hx('#2f2723'))
    c.blob(19, 21, 2, 2, ramp(hx('#c8a24c'), 4, 0.35))
    c.ellipse(24, 20, 1.6, 1.2, hx('#7a1f1a'))
    c.rect(4, 15, 10, 20, hx('#2d2a24')); c.rect(5, 16, 9, 19, hx('#d8c9a2')); c.hline(5, 9, 17, hx('#6a5f4c'))
    c.line(11, 19, 14, 17, hx('#e0c070'))
    c.outline(k=0.4)
    return c


def powder_still(strong=False):
    """Miedziany kocioł z wyciągiem nasennym na trójnogu, żar pod spodem i rura znikająca w posadzce."""
    c = Canvas(32, 40)
    copper = ramp(hx('#b06a3e'), 5, 0.4)
    iron = ramp(hx('#4f504e'), 4, 0.35)
    c.shadow(16, 37, 11, 2, 80)
    for x0, x1 in ((9, 7), (23, 25), (16, 16)):
        c.line(x0, 28, x1, 37, iron[1])
    c.rect(11, 31, 21, 34, iron[0]); c.hline(12, 20, 32, hx('#ff7a2a')); c.px(14, 33, hx('#ffd060')); c.px(18, 33, hx('#ffb040'))
    c.blob(16, 23, 9, 7, copper)
    c.ellipse(16, 17, 7, 2, copper[3]); c.hline(10, 22, 18, copper[1])
    c.thick(16, 16, 16, 9, copper[1], 3); c.thick(16, 9, 27, 9, copper[1], 3); c.thick(27, 9, 27, 36, copper[1], 3)
    c.line(15, 15, 15, 9, copper[3]); c.line(16, 8, 27, 8, copper[3]); c.line(28, 9, 28, 36, copper[3])
    c.rect(25, 18, 29, 20, iron[2])
    mist = (220, 225, 210, 120) if strong else (200, 205, 195, 70)
    for x, y, r in ((12, 12, 2), (9, 8, 2.5), (13, 5, 1.8)):
        c.ellipse(x, y, r, r * 0.8, mist)
    c.outline(k=0.4)
    return c


def powder_plaque():
    """Bazaltowa płyta przy wejściu do korytarza rusznic z wyrytym napisem i kreskami liczonych kroków."""
    c = Canvas(32, 32)
    stone = ramp(hx('#4a4542'), 5, 0.36)
    c.shadow(16, 28, 9, 2, 80)
    c.poly([(8, 27), (8, 9), (11, 6), (21, 6), (24, 9), (24, 27)], stone[1])
    c.poly([(10, 26), (10, 10), (12, 8), (20, 8), (22, 10), (22, 26)], stone[2])
    ink = hx('#c9b27a')
    for y in (11, 14, 17):
        c.hline(12, 20, y, ink if y != 14 else mul(ink, 0.8))
    for x in range(12, 21, 2):
        c.vline(x, 20, 23, stone[4])
    c.px(20, 24, stone[0])
    c.outline(k=0.42)
    return c


def powder_props():
    return {
        'powder_lever': powder_lever(), 'powder_lever_pulled': powder_lever(True),
        'guild_agent_remains': guild_agent_remains(), 'powder_still': powder_still(), 'powder_plaque': powder_plaque(),
    }
