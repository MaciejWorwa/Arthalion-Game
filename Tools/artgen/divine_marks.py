"""Pixel geometry for divine marks shared by the pendants and altars."""


def golden_willow(c, x, y, scale, color):
    paths = (
        ((-9, 4), (-9, 0), (-8, -2), (-6, -4), (-4, -4), (-2, -3), (0, 0), (0, 8)),
        ((9, 4), (9, 0), (8, -2), (6, -4), (4, -4), (2, -3), (0, 0)),
        ((-4, 4), (-4, -4), (-3, -6), (-1, -7), (1, -7), (3, -6), (4, -4), (4, 4)),
    )
    for path in paths:
        pixels = [(x + round(dx * scale), y + round(dy * scale)) for dx, dy in path]
        for start, end in zip(pixels, pixels[1:]):
            c.line(*start, *end, color)


def ice_wings(c, x, y, scale, color):
    wing = (
        (1, 5), (1, 3), (3, 1), (6, 0), (5, -3), (10, -8),
        (9, -4), (7, -2), (11, -4), (9, 0), (7, 1), (10, 0),
        (8, 3), (6, 3), (8, 4), (5, 5), (5, 7), (3, 6), (2, 9),
    )
    for side in (-1, 1):
        c.poly([(x + side * round(dx * scale), y + round(dy * scale))
                for dx, dy in wing], color)

