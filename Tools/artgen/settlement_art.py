"""Kafle topografii, przepraw i urządzeń dla map miast."""
from functools import lru_cache
import numpy as np
from core import Canvas, R, hx, mul

SINGLE_GROUND = {"suspended_edge", "iron_walkway", "bridge_east", "bridge_south"}
ROCK_ATLAS = {"cliff_face": 4, "chasm_face": 2, "chasm_slope": 2}


def ground(c, tile, color, rng, variant):
    if tile in ROCK_ATLAS:
        width = ROCK_ATLAS[tile]
        x, y = (variant % width) * 32, (variant // width) * 32
        c.a[:] = rock_atlas(tile, color)[y:y + 32, x:x + 32]
    elif tile in ("chasm", "mesa_top", "overhang_shade"):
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
    if tile == "mesa_top":
        for y in (5, 19):
            x = rng.randrange(4, 14)
            c.line(x - 4, y + 4, x + 1, y, mul(color, 0.80))
            c.hline(x + 1, x + 12, y, mul(color, 0.88))
            c.hline(x, x + 11, y + 1, mul(color, 1.14))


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
