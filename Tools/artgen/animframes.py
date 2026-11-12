# Arthalion – klatki animacji tworzone z gotowych grafik:
#   drzewa, trzciny, zboże – korona kołysze się na wietrze (<nazwa>_f1, _f2),
#   paleniska, ogniska, świece – płomienie tańczą (<nazwa>_f1, _f2).
# WorldView odtwarza je automatycznie, jeśli pliki istnieją.
import glob, os
import numpy as np
from PIL import Image
from core import OUT

SWAY = ('tree_oak', 'tree_birch', 'tree_pine', 'tree_snow', 'tree_willow', 'tree_gold', 'tree_jungle', 'tree_palm', 'tree_ebony', 'tree_dead', 'reeds', 'crops')
FIRE = (('tiles', 'brazier'), ('tiles', 'hearth'), ('tiles', 'forge'), ('tiles', 'candles'), ('objects', 'campfire'))


def _load(p):
    return np.array(Image.open(p).convert('RGBA'))


def _save(a, p):
    Image.fromarray(a, 'RGBA').save(p)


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
