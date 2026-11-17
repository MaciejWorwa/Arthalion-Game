"""Kafle naturalnych ścian skalnych. Sąsiedzi współdzielą profil i fakturę przy krawędzi."""
from functools import lru_cache

import numpy as np

from core import Canvas, R, hx, periodic_noise


CLIFFS = ('rock_wall', 'mountain_wall', 'basalt_wall')
NORTH, EAST, SOUTH, WEST = 1, 2, 4, 8


def noise(name, scale):
    return periodic_noise(32, 32, scale, R(name), 1)


@lru_cache(maxsize=9)
def rock_surfaces(name, color, variant):
    y, x = np.indices((32, 32), dtype=float)
    seed = R(name + '_plates')
    relief = noise(name + '_relief', 4)
    grain = noise(name + '_grain', 17)
    border = np.minimum.reduce((x, 31 - x, y, 31 - y))
    interior = np.clip(border / 6, 0, 1)
    detail = (noise(name + '_details' + str(variant), 6) - 0.5) * interior

    # Górna powierzchnia podzielona na szerokie, kanciaste płyty. Zawijanie
    # współrzędnych pozwala szczelinom i cieniom przechodzić przez styk kafli.
    plates = []
    for cx, cy in ((4, 4), (20, 1), (29, 9), (13, 13), (2, 22), (22, 22), (12, 28)):
        px, py = cx + seed.uniform(-2, 2), cy + seed.uniform(-2, 2)
        dx = (x - px + 3 * relief + 16) % 32 - 16
        dy = (y - py - 2 * relief + 16) % 32 - 16
        distance = np.sqrt((0.67 * (dx + 0.4 * dy)) ** 2 + dy ** 2)
        plates.append((distance, dx, dy, seed.uniform(-11, 10)))
    distances = np.stack([p[0] for p in plates])
    ordered = np.argpartition(distances, 1, axis=0)
    nearest, second = ordered[0], ordered[1]
    gap = np.take_along_axis(distances, second[None], axis=0)[0] - np.take_along_axis(distances, nearest[None], axis=0)[0]
    top = np.zeros_like(x)
    for i, (_, dx, dy, tone) in enumerate(plates):
        plane = tone + np.clip(-0.55 * dx - 1.35 * dy, -8, 11)
        top[nearest == i] = plane[nearest == i]
    split = np.clip(1 - gap / 1.35, 0, 1) * np.clip((relief - 0.21) * 3, 0, 1)
    top = 17 + top - split * 12 + (relief - 0.5) * 18 + detail * 16

    # Front skały: grube soczewki i półki o nierównym przebiegu. Szczeliny
    # cieniowane od spodu, z pojedynczymi pionowymi załomami.
    phase = 2 * np.pi * x / 32
    strata = y + 1.8 * np.sin(phase + 0.7) + (relief - 0.5) * 5
    face = np.zeros_like(x)
    for lo, hi, tone in ((-4, 5, 7), (5, 12, -4), (12, 23, 4), (23, 36, -8)):
        area = (strata >= lo) & (strata < hi)
        depth = strata - lo
        ledge = 10 * np.clip(1 - np.abs(depth - 1) / 2.1, 0, 1)
        seam = 13 * np.clip(1 - np.abs(depth - (hi - lo)) / 2.2, 0, 1)
        face[area] = (tone + ledge - seam)[area]
    facets = np.floor(relief * 6) / 6 - 0.42
    fissures = (gap < 1.1) & (relief + detail > 0.51)
    face += -4 + 19 * facets + detail * 24 - fissures * 11 - 13 * (y / 31) ** 2

    base = np.array(hx(color)[:3], dtype=float)
    weathered = {'mountain_wall': (5, 6, 3), 'rock_wall': (4, 2, 1), 'basalt_wall': (2, 2, 5)}[name]
    accents = np.clip((relief - 0.52) * 3, 0, 1)[:, :, None] * weathered
    speckles = (grain - 0.5) * 8
    return tuple(np.clip(base + accents + (shade + speckles)[:, :, None], 0, 255).astype(np.uint8) for shade in (top, face))


def cliff_tile(name, color, mask, variant):
    c = Canvas(32, 48)
    surface, face = rock_surfaces(name, color, variant)
    y, x = np.indices((48, 32))
    local_y = (y - 16) % 32
    phase = 2 * np.pi * x / 32
    side_phase = 2 * np.pi * local_y / 32
    crest = np.rint(16 + 2.2 * np.sin(phase) + 1.2 * np.sin(2 * phase + 1)).astype(int)
    north = np.rint(3 + 2 * np.sin(phase + 1) + np.sin(3 * phase)).astype(int) if not mask & NORTH else 0
    west = np.rint(2 + 1.8 * np.sin(side_phase + 0.9) + np.sin(3 * side_phase)).astype(int) if not mask & WEST else 0
    east = np.rint(2 + 1.7 * np.sin(side_phase + 2.6) + np.sin(2 * side_phase)).astype(int) if not mask & EAST else 0
    west = np.maximum(0, west)
    east = np.maximum(0, east)
    south = bool(mask & SOUTH)
    foot = 47 - np.rint(0.8 + 0.8 * np.sin(2 * phase + 1.9)).astype(int) if not south else 47
    inside = (y >= north) & (x >= west) & (x < 32 - east) & (y <= foot)
    lower = (y >= crest) if not south else np.zeros_like(inside)

    rgb = surface[local_y, x].astype(float)
    wall = face[np.clip(y - crest, 0, 31), x].astype(float)
    # Występ łapie światło punktowo. Cień przy podstawie i na prawej krawędzi
    # nadaje bryle głębię bez jasnej obwódki dookoła każdego kafla.
    rgb[lower] = wall[lower]
    if not south:
        seam = crest - y
        rgb += ((seam == 1) * (5 + 5 * np.sin(phase + 2)) - (seam == 0) * 4)[:, :, None]
        rgb -= (np.clip((y - 42) / 5, 0, 1) * 16)[:, :, None]
    if not mask & EAST:
        rgb -= (np.clip((x + east - 26) / 5, 0, 1) * 12)[:, :, None]
    if not mask & WEST:
        rgb += (np.clip((west + 3 - x) / 3, 0, 1) * 5)[:, :, None]
    if not mask & NORTH:
        rgb -= (np.clip((north + 2 - y) / 2, 0, 1) * 6)[:, :, None]
    c.a[inside, :3] = np.clip(rgb[inside], 0, 255).astype(np.uint8)
    c.a[inside, 3] = 255
    return c
