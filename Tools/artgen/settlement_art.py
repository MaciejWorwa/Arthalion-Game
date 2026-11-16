"""Kafle topografii, przepraw i urządzeń dla map miast."""
from core import Canvas, hx, mix, mul

SINGLE_GROUND = {"rock_steps", "suspended_edge", "iron_walkway", "bridge_east", "bridge_south"}


def ground(c, tile, color, rng):
    if tile in ("chasm", "chasm_face", "chasm_slope", "cliff_face", "mesa_top", "overhang_shade"):
        stone(c, tile, color, rng)
    elif tile in ("suspended_deck", "suspended_edge", "iron_walkway"):
        metal_deck(c, tile, color, rng)
    elif tile in ("bridge_east", "bridge_south"):
        timber_deck(c, color, rng)
        if tile == "bridge_east":
            c.a = c.a.transpose(1, 0, 2).copy()
    elif tile == "rock_steps":
        for y in range(0, 32, 8):
            c.rect(0, y, 31, y + 7, mul(color, rng.uniform(0.94, 1.06)))
            c.hline(0, 31, y, mul(color, 1.26))
            c.hline(0, 31, y + 6, mul(color, 0.82))
            c.hline(0, 31, y + 7, mul(color, 0.67))
            for _ in range(12):
                c.px(rng.randrange(32), y + rng.randrange(1, 6), mul(color, rng.uniform(0.87, 1.16)))
    else:
        return False
    return True


def stone(c, tile, color, rng):
    if tile == "chasm":
        c.rect(0, 0, 31, 31, color)
        for _ in range(16):
            x, y = rng.randrange(32), rng.randrange(32)
            c.hline(x, min(x + rng.randrange(3, 10), 31), y, mul(color, 1.11))
        return
    if tile in ("mesa_top", "overhang_shade"):
        c.rect(0, 0, 31, 31, color)
        for _ in range(75):
            x, y = rng.randrange(32), rng.randrange(32)
            c.px(x, y, mul(color, rng.uniform(0.86, 1.12)))
        if tile == "mesa_top":
            for y in (5, 19):
                x = rng.randrange(4, 14)
                c.line(x - 4, y + 4, x + 1, y, mul(color, 0.80))
                c.hline(x + 1, x + 12, y, mul(color, 0.88))
                c.hline(x, x + 11, y + 1, mul(color, 1.14))
        return
    edges = [-4, 3, 10, 17, 25, 31, 37]
    warm = tile == "cliff_face"
    for i, (left, right) in enumerate(zip(edges, edges[1:])):
        bend = 3 if i % 2 == 0 else -2
        shade = mul(color, rng.uniform(0.7, 1.24))
        for y in range(32):
            offset = bend * min(y, 32 - y) // 12
            c.hline(left + offset, right + offset, y, shade)
            c.px(left + offset, y, mul(shade, 0.64))
            c.px(left + offset + 1, y, mul(shade, 1.19))
        for _ in range(7):
            x = rng.randrange(left, right)
            y = rng.randrange(1, 29)
            c.line(x, y, x + rng.randrange(1, 4), y + 2, mix(shade, hx("#c19a65" if warm else "#8f7b8b"), 0.18))


def metal_deck(c, tile, color, rng):
    walkway = tile == "iron_walkway"
    edge = tile == "suspended_edge"
    seam = mul(color, 0.53)
    shine = mul(color, 1.23)
    for x in (0, 16):
        for y in (0, 16):
            c.rect(x, y, x + 15, y + 15, seam)
            c.rect(x + 1, y + 1, x + 14, y + 14, mul(color, rng.uniform(0.91, 1.08)))
            c.hline(x + 1, x + 14, y + 1, shine)
            for dx, dy in ((3, 3), (12, 3), (3, 12), (12, 12)):
                c.px(x + dx, y + dy, shine)
                c.px(x + dx, y + dy + 1, seam)
            if walkway:
                for dx in (4, 8, 12):
                    c.vline(x + dx, y + 5, y + 10, seam)
    if edge:
        c.rect(0, 23, 31, 31, seam)
        c.hline(0, 31, 23, shine)
        c.hline(0, 31, 25, color)
        for x in (3, 19):
            c.line(x, 30, x + 8, 26, color)


def timber_deck(c, color, rng):
    for y in range(0, 32, 8):
        plank = mul(color, rng.uniform(0.89, 1.10))
        c.rect(0, y, 31, y + 7, plank)
        c.hline(0, 31, y, mul(plank, 1.21))
        c.hline(0, 31, y + 7, mul(plank, 0.54))
        for _ in range(12):
            x = rng.randrange(32)
            c.hline(x, min(x + rng.randrange(1, 8), 31), y + rng.randrange(1, 7), mul(plank, rng.uniform(0.87, 1.1)))


def rail(tile, color):
    c = Canvas(32, 32)
    color = hx(color)
    for y in (11, 18):
        c.hline(0, 31, y + 1, hx("#292329"))
        c.hline(0, 31, y, color)
    for x in (4, 20):
        c.rect(x, 8, x + 2, 22, hx("#3c3334"))
        c.vline(x, 8, 21, mul(color, 1.50))
        c.px(x + 1, 8, mul(color, 1.35))
    if tile.endswith("_south"):
        c.a = c.a.transpose(1, 0, 2).copy()
    return c


def chain(tile, color):
    c = Canvas(32, 32)
    color = hx(color)
    for x in (0, 8, 16, 24):
        c.rect(x, 14, x + 7, 20, hx("#201923"))
        c.hline(x + 1, x + 6, 14, mul(color, 1.3))
        c.hline(x + 1, x + 6, 19, color)
        c.vline(x + 1, 15, 18, color)
        c.vline(x + 6, 15, 18, mul(color, 0.8))
        c.hline(x + 5, x + 7, 16, mul(color, 1.12))
    return c


def heliograph(tile, color):
    c = Canvas(32, 40)
    brass = hx(color)
    shade = hx("#51443f")
    c.ellipse(16, 34, 11, 4, shade)
    c.rect(9, 30, 23, 33, hx("#776a61"))
    c.rect(14, 20, 17, 31, shade)
    c.line(8, 32, 15, 23, brass)
    c.line(23, 32, 17, 23, brass)
    c.poly([(3, 12), (16, 4), (28, 7), (27, 18), (16, 27), (5, 24)], shade)
    c.poly([(5, 13), (16, 6), (26, 8), (25, 17), (16, 24), (7, 22)], brass)
    c.poly([(6, 14), (26, 8), (24, 17), (9, 21)], hx("#b4c4c4"))
    c.line(8, 16, 22, 9, hx("#f6ecd4"))
    c.line(14, 20, 24, 13, hx("#dce4db"))
    return c


def beacon(tile, color):
    c = Canvas(32, 60)
    ivory = hx(color)
    shade = hx("#655567")
    copper = hx("#67948c")
    c.rect(5, 52, 27, 57, shade)
    c.rect(8, 29, 24, 52, ivory)
    c.rect(8, 29, 11, 52, mul(ivory, 0.74))
    c.rect(21, 29, 24, 52, mul(ivory, 0.82))
    c.rect(14, 38, 18, 50, shade)
    c.poly([(6, 29), (11, 17), (13, 17), (16, 9), (19, 17), (22, 17), (26, 29)], copper)
    c.vline(16, 2, 14, hx("#e0cc93"))
    c.poly([(13, 21), (20, 21), (18, 28), (14, 28)], hx("#544856"))
    c.poly([(15, 26), (15, 22), (17, 19), (17, 22), (19, 24), (18, 27)], hx("#fca54f"))
    c.px(17, 25, hx("#ffeabd"))
    c.hline(8, 24, 31, mul(ivory, 1.22))
    return c


FEATURES = {
    "bridge_rail_east": rail,
    "bridge_rail_south": rail,
    "anchor_chain": chain,
    "heliograph": heliograph,
    "storm_beacon": beacon,
}
