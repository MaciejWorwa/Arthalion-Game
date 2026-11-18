"""Kafle topografii, przepraw i urządzeń dla map miast."""
from functools import lru_cache
import numpy as np
from core import Canvas, R, hx, mul

SINGLE_GROUND = {"suspended_edge", "iron_walkway", "bridge_east", "bridge_south"}
ROCK_ATLAS = {"cliff_face": 4, "mesa_top": 4, "spire_face": 4, "spire_crown": 2, "chasm_face": 2, "chasm_slope": 2}


def ground(c, tile, color, rng, variant):
    if tile in ROCK_ATLAS:
        width = ROCK_ATLAS[tile]
        x, y = (variant % width) * 32, (variant // width) * 32
        c.a[:] = rock_atlas(tile, color)[y:y + 32, x:x + 32]
    elif tile in ("chasm", "overhang_shade"):
        stone(c, tile, color, rng)
    elif tile in ("suspended_deck", "suspended_edge", "iron_walkway"):
        metal_deck(c, tile, color, rng)
    elif tile in ("bridge_east", "bridge_south"):
        timber_deck(c, color, rng)
        if tile == "bridge_east":
            c.a = c.a.transpose(1, 0, 2).copy()
    elif tile == "rock_steps":
        for y in range(0, 32, 8):
            joint = rng.randrange(7, 25)
            left, right = (mul(color, rng.uniform(0.93, 1.07)) for _ in range(2))
            c.rect(0, y, joint - 1, y + 7, left)
            c.rect(joint, y, 31, y + 7, right)
            c.hline(0, 31, y, mul(color, 1.15))
            c.hline(0, 31, y + 6, mul(color, 0.86))
            c.hline(0, 31, y + 7, mul(color, 0.70))
            c.line(joint - 1, y + 1, joint, y + 6, mul(color, 0.72))
            for _ in range(19):
                x, yy = rng.randrange(32), y + rng.randrange(1, 6)
                c.px(x, yy, mul(left if x < joint else right, rng.uniform(0.87, 1.12)))
    else:
        return False
    return True


def rock_noise(x, y, size, columns, rows, rng):
    """Szum z okresowymi brzegami. Rozkład przechodzi przez granice kafli."""
    grid = np.array([[rng.random() for _ in range(columns)] for _ in range(rows)])
    u, v = x * columns / size, y * rows / size
    sx, sy = u.astype(int), v.astype(int)
    fx, fy = u - sx, v - sy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    nx, ny = (sx + 1) % columns, (sy + 1) % rows
    top = grid[sy, sx] * (1 - fx) + grid[sy, nx] * fx
    bottom = grid[ny, sx] * (1 - fx) + grid[ny, nx] * fx
    return top * (1 - fy) + bottom * fy


@lru_cache(maxsize=len(ROCK_ATLAS))
def rock_atlas(tile, color):
    size = ROCK_ATLAS[tile] * 32
    rng = R(tile + "_strata")
    y, x = np.indices((size, size))
    broad = rock_noise(x, y, size, 7, 7, rng)
    grain = rock_noise(x, y, size, 39, 35, rng)
    facets = rock_noise(x, y, size, 13, 17, rng)
    if tile in ("mesa_top", "spire_crown", "spire_face"):
        if tile == "spire_face":
            pillars = rock_noise(x, y, size, 22, 3, rng)
            faces = np.floor(pillars * 7) / 7
            shade = 0.83 + faces * 0.32 + (facets - 0.5) * 0.10
            shade -= (np.abs(pillars * 7 - np.round(pillars * 7)) < 0.09) * 0.10
        else:
            plates = rock_noise(x, y, size, 6, 5, rng)
            shade = 0.89 + np.floor(plates * 6) * 0.039 + (facets - 0.5) * 0.13
            plate_edge = (np.abs(plates * 6 - np.round(plates * 6)) < 0.08) & (facets < 0.52)
            shade -= plate_edge * 0.11
        shade += (grain - 0.5) * 0.15 + (broad - 0.5) * 0.14
        rgb = shade[:, :, None] * np.array(color[:3])
        moss = (broad > 0.61) & (facets > 0.62)
        rgb[moss] = rgb[moss] * 0.84 + np.array([93, 101, 71]) * 0.16
        atlas = np.full((size, size, 4), 255, dtype=np.uint8)
        atlas[:, :, :3] = rgb.clip(0, 255).astype(np.uint8)
        return atlas
    phase = 2 * np.pi * x / size
    # Różna grubość warstw, uskoki i płytkie spękania w obrębie pojedynczych płyt.
    depth = (y + 3 * np.sin(phase) + (broad - 0.5) * 17 + (facets - 0.5) * 4) % size
    ratio = size / 128
    bands = (0, 12, 35, 46, 70, 87, 109, 128)
    tones = (0.98, 1.05, 0.88, 1.03, 0.95, 1.08, 0.92)
    shade = np.ones((size, size))
    warm = np.zeros_like(shade)
    for i, tone in enumerate(tones):
        top, bottom = bands[i] * ratio, bands[i + 1] * ratio
        band = (depth >= top) & (depth < bottom)
        height = depth - top
        joint_offset = height * (0.28 if i % 2 == 0 else -0.23) + (facets - 0.5) * 8
        joint_distance = np.full_like(shade, size)
        for joint in rng.sample(range(size), rng.randint(3, 6)):
            offset = (x + joint_offset - joint + size / 2) % size - size / 2
            joint_distance = np.minimum(joint_distance, np.abs(offset))
        thickness = bottom - top
        # Oświetlona górna krawędź i wąski cień pod wystającą warstwą.
        lip = np.clip(1 - np.abs(height - 2) / 3, 0, 1)
        seam = np.clip((height - thickness + 3) / 3, 0, 1)
        fractures = (joint_distance < 1.15) & (facets < 0.67)
        shade[band] = (tone + 0.16 * lip - 0.19 * seam - 0.13 * fractures)[band]
        warm[band] = ((i % 3) - 1) * 2.7
    shade += (broad - 0.5) * 0.21 + (np.floor(facets * 6) / 6 - 0.45) * 0.13 + (grain - 0.5) * 0.07
    rgb = shade[:, :, None] * np.array(color[:3]) + warm[:, :, None] * np.array([1, 0.35, -1])
    if tile == "cliff_face":
        # Nieregularne plamy zwietrzałej skały i porostu, głównie w załomach.
        patina = (broad > 0.61) & (facets > 0.57) & (shade < 1.04)
        rgb[patina] = rgb[patina] * 0.77 + np.array([107, 113, 76]) * 0.23
    atlas = np.full((size, size, 4), 255, dtype=np.uint8)
    atlas[:, :, :3] = rgb.clip(0, 255).astype(np.uint8)
    return atlas


def stone(c, tile, color, rng):
    if tile == "chasm":
        c.rect(0, 0, 31, 31, color)
        for _ in range(16):
            x, y = rng.randrange(32), rng.randrange(32)
            c.hline(x, min(x + rng.randrange(3, 10), 31), y, mul(color, 1.11))
        return
    c.rect(0, 0, 31, 31, color)
    for _ in range(75):
        x, y = rng.randrange(32), rng.randrange(32)
        c.px(x, y, mul(color, rng.uniform(0.86, 1.12)))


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


def rope_rail(tile, color):
    c = Canvas(32, 32)
    rope, shade = hx(color), hx("#533c2c")
    for x in (3, 19):
        c.rect(x, 7, x + 3, 26, shade)
        c.vline(x + 1, 7, 23, hx("#a27a52"))
        for y in (13, 19):
            c.hline(x - 1, x + 4, y, rope)
    for y in (13, 19):
        c.line(0, y + 1, 4, y, shade)
        c.line(4, y, 12, y + 2, rope)
        c.line(12, y + 2, 20, y, rope)
        c.line(20, y, 28, y + 2, rope)
        c.line(28, y + 2, 31, y + 1, rope)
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


def fountain(tile, color, frame=0):
    c = Canvas(92, 86)
    stone, shade = hx("#ced3c1"), hx("#6c7d77")
    water, deep, glint = hx(color), hx("#23667d"), hx("#e3fafa")
    c.ellipse(46, 69, 44, 15, hx("#444f4b"))
    c.ellipse(46, 65, 43, 16, shade)
    c.ellipse(46, 59, 43, 15, stone)
    c.ellipse(46, 59, 37, 11, deep)
    c.ellipse(46, 61, 35, 8, water)
    for x in (12, 24, 36, 48, 60, 72):
        c.line(x, 64 + (x % 5), x + 3, 72 + (x % 4), shade)
    c.ellipse(46, 61, 10, 4, shade)
    c.rect(42, 29, 49, 61, shade)
    c.rect(43, 31, 46, 60, stone)
    c.ellipse(46, 34, 15, 7, shade)
    c.ellipse(46, 30, 15, 5, stone)
    c.ellipse(46, 29, 11, 3, water)
    c.rect(44, 17, 48, 27, shade)
    c.px(45, 17, stone)
    for direction in (-1, 1):
        for i in range(22):
            x = 46 + direction * (i + 1)
            y = int(15 - i * 0.72 + i * i * 0.077)
            c.px(x, y, glint if (i + frame) % 5 < 3 else water)
            c.px(x, y + 1, water)
        for i in range(18):
            x = 46 + direction * (13 + i // 2)
            y = 36 + i
            if (i + frame) % 6 != 0:
                c.px(x, y, glint if (i + frame) % 4 == 0 else water)
        for i in range(4):
            x = 46 + direction * (21 + (i * 7 + frame * 2) % 12)
            c.hline(x, x + 2 + i % 2, 57 + i * 2, glint)
    c.hline(41 + frame % 2, 51, 8, glint)
    return c


def garden_lamp(tile, color):
    c = Canvas(32, 55)
    metal, rim, glass = hx("#384c4b"), hx("#7b9b86"), hx(color)
    c.ellipse(16, 50, 7, 3, hx("#303f37"))
    c.rect(11, 47, 21, 51, metal)
    c.rect(14, 22, 17, 47, metal)
    c.vline(15, 23, 46, rim)
    c.poly([(7, 11), (12, 6), (16, 2), (20, 6), (25, 11), (21, 24), (11, 24)], metal)
    c.poly([(10, 12), (22, 12), (19, 21), (13, 21)], glass)
    c.vline(16, 12, 21, rim)
    c.poly([(8, 11), (16, 5), (23, 11)], rim)
    c.px(13, 15, hx("#f0ffeb"))
    return c


def cistern_head():
    c = Canvas(40, 40)
    dark, stone, highlight = hx("#514338"), hx("#a48662"), hx("#d7b58a")
    c.ellipse(20, 32, 17, 7, dark)
    c.rect(4, 19, 35, 32, stone)
    c.ellipse(20, 20, 17, 8, highlight)
    c.ellipse(20, 19, 12, 5, hx("#605045"))
    c.ellipse(20, 17, 11, 4, hx("#846d51"))
    for x in (12, 17, 22, 27):
        c.line(x, 15, x + 2, 20, dark)
    c.hline(15, 23, 16, hx("#52433c"))
    c.rect(22, 11, 28, 14, hx("#52776e"))
    c.rect(25, 11, 28, 18, hx("#52776e"))
    c.hline(22, 27, 11, hx("#91a892"))
    shade = hx("#7c654d")
    c.hline(6, 33, 30, shade)
    c.vline(13, 25, 32, shade)
    c.vline(28, 25, 32, shade)
    return c


def city_tower(academy):
    w, h = (288, 438) if academy else (224, 372)
    c = Canvas(w, h)
    mid = w // 2
    rng = R("tower_academy" if academy else "tower_night_fire")
    stone = hx("#aeb6bb" if academy else "#c4a781")
    metal = hx("#547c81" if academy else "#4c776b")
    shadow, brass = hx("#383b48"), hx("#e0ba79")
    wall_top = h - (8 if academy else 7) * 32
    # Niższy cokół kryje pełny obrys wnętrza pod zwężającą się wieżą.
    c.rect(0, wall_top, w - 1, h - 2, mul(stone, 0.62))
    c.rect(3, wall_top + 3, w - 4, h - 31, mul(metal, 0.66))
    c.hline(2, w - 3, wall_top + 4, mul(metal, 1.29))
    for y in range(wall_top + 10, h - 31, 8):
        c.hline(3, w - 4, y, mul(metal, 0.51))
        c.hline(3, w - 4, y + 1, mul(metal, 0.79))
        for x in range(7 + y % 13, w - 8, 14):
            c.vline(x, y + 2, y + 7, mul(metal, 0.55))
    c.rect(4, h - 32, w - 5, h - 3, mul(stone, 0.77))
    for y in range(h - 30, h - 4, 9):
        c.hline(4, w - 5, y, mul(stone, 0.55))
    c.hline(1, w - 2, h - 33, brass)

    def arch(x, y, half, height, glass):
        c.rect(x - half, y + half, x + half, y + height, shadow)
        c.ellipse(x, y + half, half, half, shadow)
        c.ellipse(x, y + half + 3, half - 3, half - 3, glass)
        c.rect(x - half + 3, y + half + 3, x + half - 3, y + height - 4, glass)
        c.vline(x, y + 5, y + height - 3, shadow)
        c.hline(x - half - 3, x + half + 3, y + height + 1, mul(stone, 1.12))

    def storey(top, bottom, upper, lower, windows):
        for y in range(top, bottom + 1):
            half = upper + (lower - upper) * (y - top) // (bottom - top)
            c.hline(mid - half, mid + half, y, mul(stone, 0.66))
            c.hline(mid - half + 3, mid - half // 2, y, mul(stone, 1.03))
            c.hline(mid - half // 2 + 1, mid + half // 2, y, stone)
            c.hline(mid + half // 2 + 1, mid + half - 3, y, mul(stone, 0.77))
        for y in range(top + 10, bottom - 5, 9):
            half = upper + (lower - upper) * (y - top) // (bottom - top)
            c.hline(mid - half + 2, mid + half - 2, y, mul(stone, 0.72))
            for x in range(mid - half + 6 + rng.randrange(10), mid + half - 3, 17):
                c.vline(x, y - 8, y - 1, mul(stone, 0.77))
        for _ in range((bottom - top) * upper // 8):
            y = rng.randrange(top, bottom)
            x = mid + rng.randrange(-upper + 3, upper - 3)
            color = c.get(x, y)
            c.px(x, y, mul(color, rng.uniform(0.88, 1.14)))
        for x in windows:
            arch(mid + x, top + 17, 10 if academy else 8, 35, hx("#527f94" if academy else "#9a693f"))
        for y, multiplier in ((top, 0.60), (top + 2, 1.25), (top + 5, 0.87), (bottom - 2, 0.61)):
            half = (upper if y < top + 6 else lower) + 5
            c.hline(mid - half, mid + half, y, mul(stone, multiplier))

    storey(h - 102, h - 2, w // 2 - 24, w // 2 - 6, [-w // 4, w // 4])
    storey(h - 177, h - 103, w // 2 - 39, w // 2 - 29, [-36, 0, 36])
    storey(h - 252, h - 178, w // 2 - 57, w // 2 - 44, [-25, 25])
    top = h - 253
    r = w // 2 - 58
    c.ellipse(mid, top, r + 10, 12, shadow)
    c.ellipse(mid, top - 4, r + 10, 10, mul(metal, 1.26))
    c.hline(mid - r - 7, mid + r + 7, top - 7, brass)
    c.rect(mid - r + 5, top - 54, mid + r - 5, top - 7, shadow)
    for dx in (-r + 9, -r // 3, r // 3, r - 9):
        c.rect(mid + dx - 3, top - 55, mid + dx + 3, top - 9, mul(stone, 1.06))
        c.vline(mid + dx - 3, top - 53, top - 10, mul(stone, 1.36))
    if academy:
        for dx in (-r * 2 // 3, 0, r * 2 // 3):
            c.ellipse(mid + dx, top - 31, 11, 15, hx("#426c80"))
            c.vline(mid + dx, top - 44, top - 16, brass)
            c.hline(mid + dx - 9, mid + dx + 9, top - 31, brass)
    else:
        c.ellipse(mid, top - 19, 18, 6, brass)
        c.poly([(mid - 11, top - 20), (mid - 11, top - 34), (mid - 3, top - 29),
                (mid + 4, top - 49), (mid + 7, top - 35), (mid + 13, top - 29), (mid + 10, top - 20)], hx("#e77940"))
        c.poly([(mid - 6, top - 21), (mid + 2, top - 38), (mid + 8, top - 25), (mid + 4, top - 19)], hx("#ffdc80"))
    roof = [(mid - r - 9, top - 52), (mid - r + 4, top - 67), (mid - r // 2, top - 83),
            (mid, top - 94), (mid + r // 2, top - 83), (mid + r - 4, top - 67), (mid + r + 9, top - 52)]
    c.poly(roof, shadow)
    for dx, light in ((-r + 1, 1.17), (-r // 2, 1.08), (0, 0.99), (r // 2, 0.86)):
        next_dx = dx + r // 2
        c.poly([(mid, top - 92), (mid + dx, top - 66), (mid + dx * 7 // 6, top - 54),
                (mid + next_dx * 7 // 6, top - 54), (mid + next_dx, top - 66)], mul(metal, light))
        c.line(mid, top - 92, mid + dx, top - 66, mul(metal, 1.33))
    c.hline(mid - r - 5, mid + r + 5, top - 54, brass)
    c.vline(mid, top - 112, top - 91, brass)
    c.ellipse(mid, top - 106, 4, 4, brass)
    for x in (mid - w // 3, mid + w // 3):
        c.vline(x, h - 94, h - 58, brass)
        c.poly([(x, h - 93), (x + 15, h - 93), (x + 15, h - 66), (x + 7, h - 59), (x, h - 65)],
               hx("#315e71" if academy else "#744657"))
        c.ellipse(x + 7, h - 79, 3, 4, brass)
    # Łuk obramowuje zwykły sprite drzwi gry w szparze u podstawy wieży.
    arch(mid, h - 62, 24, 56, shadow)
    c.rect(mid - 23, h - 36, mid + 23, h - 1, shadow)
    for y in range(h - 37, h):
        half = min(16, 10 + (y - h + 37) * 2)
        c.a[y, mid - half:mid + half] = 0
    return c


def build_objects():
    cistern_head().save("objects", "cistern_head")
    city_tower(True).save("objects", "tower_academy")
    city_tower(False).save("objects", "tower_night_fire")
    for frame in range(1, 4):
        fountain("garden_fountain", "#72bcc3", frame).save("tiles", f"garden_fountain_f{frame}")


FEATURES = {
    "bridge_rail_east": rail,
    "bridge_rail_south": rail,
    "rope_rail_east": rope_rail,
    "anchor_chain": chain,
    "heliograph": heliograph,
    "storm_beacon": beacon,
    "garden_fountain": fountain,
    "garden_lamp": garden_lamp,
}
