# Przejścia podłoża – ta sama matematyka co TerrainBlend.cs (zmieniając jedno, zmień drugie).
import numpy as np
from PIL import Image
EDGE = [7, 7, 8, 8, 9, 9, 9, 8, 8, 7, 7, 6, 6, 6, 7, 8, 9, 10, 10, 10, 9, 8, 7, 7, 6, 6, 5, 5, 6, 6, 7, 7]
PRIO = {'water_deep': 1, 'black_water': 1, 'lava': 2, 'water_shallow': 4, 'swamp_water': 4,
        'cliff_face': 5, 'mud': 6, 'peat': 7, 'overhang_shade': 7, 'ash_dark': 8, 'ash': 9, 'cobble': 10, 'farmland': 11, 'sand': 12, 'red_sand': 12, 'desert_sand': 12,
        'cracked_earth': 13, 'bone_field': 13, 'dirt_road': 14, 'dirt': 15, 'rock_floor': 17,
        'cave_floor': 17, 'basalt_floor': 17, 'crypt_floor': 17, 'mesa_top': 18, 'ice_floor': 18, 'ice': 19, 'tundra': 21, 'dry_grass': 22,
        'leaf_litter': 23, 'gold_leaves': 23, 'moss': 24, 'grass': 26, 'grass_lush': 27, 'snow': 30,
        'spire_face': 31, 'spire_crown': 32}
WATER = {'water_deep', 'black_water', 'water_shallow', 'swamp_water'}
# bity: N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64 NW=128
def mask(bits):
    a = np.zeros((32, 32), np.uint8)  # 0 brak, 2 pełny, 1 frędzel (szachownica)
    def put(x, y, inside, fringe):
        if inside: a[y, x] = 2
        elif fringe and a[y, x] == 0 and (x * 7 + y * 3) % 4 == 0: a[y, x] = 1
    for y in range(32):
        for x in range(32):
            if bits & 1:
                d = EDGE[x]; put(x, y, y < d, y == d)
            if bits & 16:
                d = EDGE[(x + 11) % 32]; put(x, y, 31 - y < d, 31 - y == d)
            if bits & 64:
                d = EDGE[(y + 5) % 32]; put(x, y, x < d, x == d)
            if bits & 4:
                d = EDGE[(y + 19) % 32]; put(x, y, 31 - x < d, 31 - x == d)
            for bit, cx, cy, rx, ry, need in ((128, 0, 0, EDGE[4], EDGE[31], 1 | 64), (2, 32, 0, EDGE[18], EDGE[0], 1 | 4),
                                             (32, 0, 32, EDGE[5], EDGE[10], 16 | 64), (8, 32, 32, EDGE[19], EDGE[11], 16 | 4)):
                if bits & bit and not (bits & need):
                    v = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
                    put(x, y, v < 1.0, v < 1.3)
    return a
_mcache = {}
def overlay(tex, bits, base_is_water, top_is_water):
    """tex – obraz RGBA 32x32 terenu nakładanego; zwraca RGBA 32x32."""
    m = _mcache.get(bits)
    if m is None: m = _mcache[bits] = mask(bits)
    src = np.array(tex.convert('RGBA')).astype(np.float32)
    out = np.zeros((32, 32, 4), np.float32)
    for y in range(32):
        for x in range(32):
            if m[y, x] == 0: continue
            c = src[y, x].copy()
            edge = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < 32 and 0 <= ny < 32 and m[ny, nx] == 0: edge = True
            if (edge or m[y, x] == 1) and not top_is_water: c[:3] *= 0.8
            c[3] = 255 if not top_is_water else (255 if m[y, x] == 2 else 160)
            out[y, x] = c
    if base_is_water and not top_is_water:
        for y in range(32):
            for x in range(32):
                if m[y, x] != 0: continue
                near = any(0 <= x+dx < 32 and 0 <= y+dy < 32 and m[y+dy, x+dx] != 0 for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)))
                if near: out[y, x] = (235, 245, 250, 150)
    return Image.fromarray(out.clip(0, 255).astype(np.uint8), 'RGBA')
DIRS = [(0, -1, 1), (1, -1, 2), (1, 0, 4), (1, 1, 8), (0, 1, 16), (-1, 1, 32), (-1, 0, 64), (-1, -1, 128)]
def cell_overlays(L, x, y):
    """lista (teren, bity) dla kafla, posortowana rosnąco wg priorytetu"""
    w, h = L['w'], L['h']
    me = L['ground'][y*w+x]; pm = PRIO.get(me, -1)
    if pm < 0: return []
    found = {}
    for dx, dy, bit in DIRS:
        nx, ny = x+dx, y+dy
        if not (0 <= nx < w and 0 <= ny < h): continue
        t = L['ground'][ny*w+nx]; pt = PRIO.get(t, -1)
        if pt > pm: found[t] = found.get(t, 0) | bit
    return sorted(found.items(), key=lambda kv: PRIO[kv[0]])
