# Arthalion – klatki animacji tworzone z gotowych grafik:
#   drzewa, trzciny, zboże – korona kołysze się na wietrze (<nazwa>_f1, _f2),
#   paleniska, ogniska, świece – płomienie tańczą (<nazwa>_f1, _f2).
# WorldView odtwarza je automatycznie, jeśli pliki istnieją.
import glob, os
from math import pi, sin
import numpy as np
from PIL import Image
from core import OUT, SHADOWS
import creatures
from monsters import cave_bat

SWAY = ('tree_oak', 'tree_birch', 'tree_pine', 'tree_snow', 'tree_willow', 'tree_gold', 'tree_jungle', 'tree_palm', 'tree_ebony', 'tree_dead', 'reeds', 'crops')
FIRE = (('tiles', 'brazier'), ('tiles', 'hearth'), ('tiles', 'forge'), ('tiles', 'candles'), ('objects', 'campfire'))

# (lewa, prawa, kolano, koniec łapy), od zadu do głowy.
DRAGON_LEGS = {
    'blue_dragon': ((20, 28, 39, 50), (28, 35, 41, 50), (36, 44, 39, 50), (44, 53, 40, 50)),
    'green_dragon': ((19, 27, 39, 49), (29, 37, 41, 49), (37, 46, 39, 49), (46, 55, 41, 49)),
    'red_dragon': ((17, 22, 40, 51), (22, 30, 41, 51), (34, 40, 40, 51), (40, 47, 41, 51)),
    'white_dragon': ((20, 28, 38, 47), (28, 36, 40, 46), (36, 43, 38, 47), (43, 51, 39, 46)),
}

# Naprzemienne przeniesienie ciężaru i postawienie łap.
DRAGON_STEPS = (
    ((2, 2), (-2, 0), (2, 0), (-2, 2)),
    ((4, 0), (-3, 0), (3, 0), (-4, 0)),
    ((-2, 0), (2, 2), (-2, 2), (2, 0)),
    ((-3, 0), (4, 0), (-4, 0), (3, 0)),
)

# Uniesienie skrzydeł, rozpiętość i opóźnione wychylenie ogona.
# Mocne uderzenie rozwija lotki, powrót do góry odbywa się ze złożonym skrzydłem.
FLIGHT_POSES = (
    (0.96, 0.85, 0.45),
    (0.88, 0.98, 0.82),
    (0.44, 1.00, 0.96),
    (-0.30, 0.99, 0.60),
    (-0.85, 0.94, -0.12),
    (-0.92, 0.80, -0.74),
    (-0.38, 0.73, -0.93),
    (0.39, 0.76, -0.42),
)
FLYERS = {
    'rogodziob': creatures.rogodziob, 'great_vulture': creatures.great_vulture, 'lisciopior': creatures.lisciopior,
    'wywerna': creatures.wywerna, 'thought_thief': creatures.thought_thief,
    'cave_bat': cave_bat, 'krwiopij': creatures.krwiopij,
}


def _load(p):
    return np.array(Image.open(p).convert('RGBA'))


def _save(a, p):
    Image.fromarray(a, 'RGBA').save(p)


def dragon_stride(sprite, legs, pose):
    frame = sprite.copy()
    moving = []
    for (left, right, knee, foot), (stride, lift) in zip(legs, pose):
        for y in range(knee + 1, foot + 1):
            t = (y - knee) / (foot - knee)
            dx, dy = round(stride * t), -round(lift * t)
            for x in range(left, right):
                pixel = sprite[y, x]
                if pixel[3]:
                    frame[y, x] = 0
                    moving.append((y + dy, x + dx, pixel))
    for y, x, pixel in moving:
        frame[y, x] = pixel
    return frame


def sea_dragon_stroke(sprite, pose):
    frame = np.zeros_like(sprite)
    height, width = sprite.shape[:2]
    for x in range(width):
        tail = max(0, 1 - x / (width * 0.86))
        dy = round(4 * tail * sin(pose * pi / 2 + x / 7))
        # Spójny obrys wzdłuż ciała, ze stopniowo wygaszonym ruchem przy głowie.
        for y in range(max(0, -dy), min(height, height - dy)):
            if sprite[y, x, 3]:
                frame[y + dy, x] = sprite[y, x]
    return frame


def build_dragons():
    count = 0
    actors = os.path.join(OUT, 'actors')
    for name in (*DRAGON_LEGS, 'sea_dragon'):
        sprite = _load(os.path.join(actors, name + '.png'))
        for index, pose in enumerate(DRAGON_STEPS):
            frame = dragon_stride(sprite, DRAGON_LEGS[name], pose) if name in DRAGON_LEGS else sea_dragon_stroke(sprite, index)
            _save(frame, os.path.join(actors, f'{name}_move{index + 1}.png'))
            count += 1
    return count


def build_flights():
    """Zapisuje poziome arkusze ośmiu klatek, z takim samym kadrem jak sprite bazowy."""
    actors = os.path.join(OUT, 'actors')
    shadows = SHADOWS[0]
    SHADOWS[0] = False
    try:
        for name, draw in FLYERS.items():
            frames = [draw(pose).a for pose in FLIGHT_POSES]
            _save(np.concatenate(frames, axis=1), os.path.join(actors, f'{name}_flight.png'))
    finally:
        SHADOWS[0] = shadows
    return len(FLYERS)


def sway(a, d, frac):
    """Przesuwa górną część sylwetki o d pikseli (im wyżej, tym więcej)."""
    h, w = a.shape[:2]
    rows = np.nonzero(a[:, :, 3].max(axis=1) > 0)[0]
    if len(rows) == 0:
        return a.copy()
    top, bot = rows.min(), rows.max()
    lim = top + int((bot - top) * frac)
    out = a.copy()
    for y in range(top, lim):
        k = d if y < top + (lim - top) * 0.55 else (d if abs(d) > 1 and y < lim else d // 2 if abs(d) > 1 else (d if (y - top) % 2 == 0 else 0))
        if k == 0:
            continue
        out[y] = np.roll(a[y], k, axis=0)
        if k > 0:
            out[y, :k] = 0
        else:
            out[y, k:] = 0
    return out


def is_flame(px):
    r, g, b, al = int(px[0]), int(px[1]), int(px[2]), int(px[3])
    return al > 0 and r > 190 and g > 60 and b < 140 and r > b + 90


def flames(a, k):
    h, w = a.shape[:2]
    out = a.copy()
    mask = np.zeros((h, w), bool)
    for y in range(h):
        for x in range(w):
            mask[y, x] = is_flame(a[y, x])
    cols = np.nonzero(mask.any(axis=0))[0]
    for x in cols:
        ys = np.nonzero(mask[:, x])[0]
        top = ys.min()
        shift = [0, 1, -1][(x * 7 + k * 5) % 3] if k else 0
        if shift == 1 and top > 0 and out[top - 1, x, 3] == 0:
            out[top - 1, x] = a[top, x]           # język ognia wyżej
        elif shift == -1:
            out[top, x] = a[min(h - 1, top + 1), x] if mask[min(h - 1, top + 1), x] else 0
    # zamiana jasności płomieni (żółty <-> pomarańczowy) w szachownicę zależną od klatki
    for y in range(h):
        for x in range(w):
            if mask[y, x] and (x + y + k) % 3 == 0:
                r, g, b, al = out[y, x]
                if g > 170:
                    out[y, x] = (r, max(0, int(g) - 70), b, al)
                else:
                    out[y, x] = (r, min(255, int(g) + 60), min(255, int(b) + 30), al)
    return out


def build():
    n = 0
    for base in SWAY:
        for p in sorted(glob.glob(os.path.join(OUT, 'tiles', base + '*.png'))):
            name = os.path.basename(p)[:-4]
            if '_f' in name.replace(base, '') or '_a' in name.replace(base, ''):
                continue
            a = _load(p)
            big = a.shape[0] > 32
            frac = 0.62 if big else 0.45
            _save(sway(a, 1, frac), p[:-4] + '_f1.png')
            _save(sway(a, -1, frac), p[:-4] + '_f2.png')
            n += 2
    for cat, name in FIRE:
        p = os.path.join(OUT, cat, name + '.png')
        if not os.path.exists(p):
            continue
        a = _load(p)
        _save(flames(a, 1), os.path.join(OUT, cat, name + '_f1.png'))
        _save(flames(a, 2), os.path.join(OUT, cat, name + '_f2.png'))
        n += 2
    return n
