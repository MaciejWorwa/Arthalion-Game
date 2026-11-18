# Arthalion – generator postaci humanoidalnych (gracz, NPC, humanoidalne potwory).
import math
import numpy as np
from core import *


def unity_shade(c, k=0.78):
    """Dokładnie jak SpriteLib.Shade w Unity (float32 + zaokrąglanie bankierskie)."""
    out = []
    for v in c[:3]:
        f = float(np.float32(v) * np.float32(k))
        out.append(max(0, min(255, int(round(f)))))
    return tuple(out) + (255,)


LIPS = (176, 92, 96, 255)
LIPS_D = (150, 74, 80, 255)
SCAR = (226, 176, 164, 255)
PAINT = (170, 40, 40, 255)
INK = (52, 74, 140, 255)
FRECKLE = (150, 92, 62, 255)
EYE = (40, 30, 30, 255)

# --------------------------------------------------------------------------- budowa ciała
BODY = {
    'human':   dict(H=32, cx=16, head_cy=8.5, head_r=4.6, top=13, waist=21, sh=6, wa=5, foot=29, leg_w=3, gap=2, arm_w=2, arm_len=9),
    'halfelf': dict(H=32, cx=16, head_cy=8.5, head_r=4.6, top=13, waist=21, sh=5.5, wa=4.5, foot=29, leg_w=3, gap=2, arm_w=2, arm_len=9, ears=1),
    'elf':     dict(H=32, cx=16, head_cy=7.8, head_r=4.4, top=12, waist=21, sh=5, wa=4, foot=29, leg_w=3, gap=2, arm_w=2, arm_len=9, ears=2),
    'dwarf':   dict(H=32, cx=16, head_cy=11, head_r=5.0, top=16, waist=23, sh=7, wa=7, foot=29, leg_w=4, gap=1, arm_w=3, arm_len=7),
    'gnome':   dict(H=32, cx=16, head_cy=13.5, head_r=4.6, top=18, waist=24, sh=4.5, wa=4.5, foot=29, leg_w=3, gap=1, arm_w=2, arm_len=6, nose=1),
    'drimhar': dict(H=42, cx=16, head_cy=8.5, head_r=5.2, top=14, waist=28, sh=8.5, wa=7.5, foot=39, leg_w=5, gap=2, arm_w=3, arm_len=14),
    'goblin':  dict(H=32, cx=16, head_cy=14, head_r=4.4, top=18, waist=24, sh=4.5, wa=4, foot=29, leg_w=3, gap=1, arm_w=2, arm_len=7, ears=3),
    'troll':   dict(H=42, cx=16, head_cy=11, head_r=4.6, top=14, waist=29, sh=10, wa=8, foot=39, leg_w=5, gap=2, arm_w=4, arm_len=17, hunch=1),
    'skeleton': dict(H=32, cx=16, head_cy=8.5, head_r=4.2, top=13, waist=21, sh=5, wa=3, foot=29, leg_w=2, gap=3, arm_w=1, arm_len=9),
}


class Hum:
    def __init__(self, race='human', female=False, skin='#f1c7a5', hair='#2a1d14', hair_style='short', beard=None, seed='x', mark=None):
        self.b = dict(BODY.get(race, BODY['human']))
        self.race = race
        self.female = female
        if female and race in ('human', 'halfelf', 'elf'):
            self.b['wa'] -= 1
            self.b['sh'] -= 0.5
        elif female and race in ('dwarf', 'gnome', 'drimhar'):
            # kobiety pozostałych ras też węższe w barkach – sylwetka czytelna z daleka
            self.b['sh'] -= 0.5
            self.b['wa'] -= 0.5
        self.mark = mark
        self.c = Canvas(32, self.b['H'])
        self.skin = hx(skin) if isinstance(skin, str) else skin
        self.skin_d = unity_shade(self.skin)
        self.hair = hx(hair) if isinstance(hair, str) else hair
        self.hair_d = unity_shade(self.hair)
        self.hair_style = hair_style
        self.beard = beard
        self.rng = R(seed)

    # ------------------------------------------------------------- pomocnicze
    def shaded_rect(self, x0, y0, x1, y1, pal, vert=False):
        c = self.c
        for y in range(int(y0), int(y1) + 1):
            for x in range(int(x0), int(x1) + 1):
                t = (x - x0) / max(1, x1 - x0)
                i = 3 if t < 0.25 else (2 if t < 0.7 else 1)
                if y == int(y1):
                    i = max(0, i - 1)
                c.px(x, y, pal[i])

    def torso_mask(self, top=None, bot=None, sh=None, wa=None):
        b = self.b
        top = b['top'] if top is None else top
        bot = b['waist'] if bot is None else bot
        sh = b['sh'] if sh is None else sh
        wa = b['wa'] if wa is None else wa
        cx = b['cx']
        pts = [(cx - sh, top + 1), (cx - sh + 1, top), (cx + sh - 1, top), (cx + sh, top + 1), (cx + wa, bot + 1), (cx - wa, bot + 1)]
        return self.c.mask_poly(pts)

    def fill_mask(self, m, pal, light_frac=0.3, dark_frac=0.72):
        ys, xs = np.nonzero(m)
        if len(xs) == 0:
            return
        x0, x1 = xs.min(), xs.max()
        y1 = ys.max()
        for y, x in zip(ys, xs):
            t = (x - x0) / max(1, x1 - x0)
            i = 3 if t < light_frac else (2 if t < dark_frac else 1)
            if y >= y1:
                i = max(0, i - 1)
            self.c.px(x, y, pal[i])

    # ------------------------------------------------------------- części
    def shadow(self):
        b = self.b
        self.c.shadow(b['cx'], b['foot'] + 0.5, b['sh'] + 1.5, 2.2, 75)

    def legs(self, pants, boots=None, skirt=None):
        b = self.b
        cx, gap, lw = b['cx'], b['gap'], b['leg_w']
        pp = ramp(hx(pants) if isinstance(pants, str) else pants, 4, 0.3)
        bp = ramp(hx(boots) if isinstance(boots, str) else boots, 4, 0.3) if boots else pp
        top = b['waist'] + 1
        for side in (-1, 1):
            if side < 0:
                x1 = cx - (gap // 2) - (1 if gap % 2 == 0 else 0)
                x0 = x1 - lw + 1
            else:
                x0 = cx + (gap + 1) // 2
                x1 = x0 + lw - 1
            for y in range(top, b['foot'] + 1):
                for x in range(x0, x1 + 1):
                    boot = y >= b['foot'] - 2
                    pal = bp if boot else pp
                    i = 2 if x == x0 else 1
                    if side < 0 and x == x0:
                        i = 3 if not boot else 2
                    if y == b['foot']:
                        i = 0
                    self.c.px(x, y, pal[i])
            if boots:
                self.c.px(x0 - (1 if side < 0 else 0), b['foot'], bp[0]) if side < 0 else self.c.px(x1 + 1, b['foot'], bp[0])
        if skirt:
            sp = ramp(hx(skirt) if isinstance(skirt, str) else skirt, 4, 0.3)
            m = self.c.mask_poly([(cx - b['wa'], top - 1), (cx + b['wa'], top - 1), (cx + b['wa'] + 2, b['foot'] - 2), (cx - b['wa'] - 2, b['foot'] - 2)])
            self.fill_mask(m, sp)

    def torso(self, col, style='tunic', trim=None, belt=None):
        b = self.b
        pal = ramp(hx(col) if isinstance(col, str) else col, 5, 0.3)
        m = self.torso_mask()
        self.fill_mask(m, pal[0:1] + pal[1:5])
        cx = b['cx']
        if style == 'chain':
            for y in range(b['top'] + 1, b['waist'] + 1):
                for x in range(int(cx - b['sh']), int(cx + b['sh']) + 1):
                    if m[y, x] and (x + y) % 2 == 0:
                        self.c.px(x, y, mul(self.c.get(x, y), 0.82))
        elif style == 'plate':
            self.c.hline(cx - b['sh'] + 1, cx + b['sh'] - 1, b['top'] + 3, pal[4])
            self.c.vline(cx, b['top'] + 2, b['waist'] - 1, pal[4])
        elif style == 'leather':
            for y in range(b['top'] + 2, b['waist'], 3):
                self.c.px(cx - 2, y, pal[0]); self.c.px(cx + 2, y, pal[0])
        elif style == 'apron':
            ap = ramp(hx(trim or '#d8d0c0'), 4, 0.25)
            am = self.c.mask_poly([(cx - b['wa'] + 1, b['top'] + 3), (cx + b['wa'] - 1, b['top'] + 3), (cx + b['wa'], b['waist'] + 6), (cx - b['wa'], b['waist'] + 6)])
            self.fill_mask(am, ap)
            trim = None
        elif style == 'robe':
            rm = self.c.mask_poly([(cx - b['wa'], b['waist']), (cx + b['wa'], b['waist']), (cx + b['wa'] + 2, b['foot'] - 1), (cx - b['wa'] - 2, b['foot'] - 1)])
            self.fill_mask(rm, pal)
            self.c.hline(cx - b['wa'] - 2, cx + b['wa'] + 2, b['foot'] - 1, pal[0])
        elif style == 'coat':
            rm = self.c.mask_poly([(cx - b['wa'], b['waist']), (cx + b['wa'], b['waist']), (cx + b['wa'] + 1, b['foot'] - 4), (cx - b['wa'] - 1, b['foot'] - 4)])
            self.fill_mask(rm, pal)
            self.c.vline(cx, b['top'] + 1, b['foot'] - 4, pal[0])
            for y in range(b['top'] + 2, b['waist'], 2):
                self.c.px(cx - 1, y, hx(trim or '#d8b040'))
            trim = None
        elif style == 'rags':
            for x in range(int(cx - b['wa']) - 1, int(cx + b['wa']) + 2):
                ln = self.rng.randint(1, 4)
                for y in range(b['waist'] + 1, b['waist'] + 1 + ln):
                    self.c.px(x, y, pal[1 + (x % 2)])
            for _ in range(4):
                x = self.rng.randint(int(cx - b['sh'] + 1), int(cx + b['sh'] - 1)); y = self.rng.randint(b['top'] + 2, b['waist'] - 1)
                self.c.px(x, y, mul(pal[2], 0.7))
        if trim:
            tc = hx(trim) if isinstance(trim, str) else trim
            self.c.vline(cx, b['top'] + 1, b['waist'], tc)
            self.c.hline(cx - 2, cx + 2, b['top'] + 1, tc)
        if belt:
            bc = hx(belt) if isinstance(belt, str) else belt
            self.c.hline(cx - b['wa'], cx + b['wa'], b['waist'] - 1, bc)
            self.c.hline(cx - b['wa'], cx + b['wa'], b['waist'], mul(bc, 0.75))
            self.c.px(cx, b['waist'] - 1, (210, 180, 90, 255))

    def arms(self, sleeve, bare=False, raise_right=False, gloves=None):
        b = self.b
        cx, aw = b['cx'], b['arm_w']
        sp = ramp(hx(sleeve) if isinstance(sleeve, str) else sleeve, 4, 0.3)
        y0 = b['top'] + 1
        y1 = y0 + b['arm_len'] - 1
        for side in (-1, 1):
            if side < 0:
                x0 = int(round(cx - b['sh'])) - aw
            else:
                x0 = int(round(cx + b['sh'])) + 1
            for y in range(y0, y1 + 1):
                hand = y >= y1 - 1
                for i in range(aw):
                    x = x0 + i
                    if hand or bare:
                        col = (gloves if (hand and gloves) else (self.skin if (i == 0 and side < 0) or (aw > 1 and i < aw - 1) else self.skin_d))
                        if not hand and bare and side > 0:
                            col = self.skin_d if i == aw - 1 else self.skin
                    else:
                        col = sp[2 if side < 0 and i == 0 else 1]
                    self.c.px(x, y, col)
        self.hand_l = (int(round(cx - b['sh'])) - aw + (aw // 2), y1)
        self.hand_r = (int(round(cx + b['sh'])) + 1 + (aw // 2), y1)

    def head(self, helmet_hides_hair=False):
        b = self.b
        c = self.c
        cx, cy, r = b['cx'], b['head_cy'], b['head_r']
        m = c.ellipse_mask(cx, cy, r, r)
        if self.race == 'drimhar':
            # Szeroka żuchwa i kark łączą się z barkami. Punkty nakładek twarzy zostają na miejscu.
            c.poly([(12, 11), (19, 11), (20, 13), (23, 15), (8, 15), (11, 13)], self.skin_d)
            c.poly([(12, 12), (16, 12), (16, 14), (10, 14)], self.skin)
            m |= c.mask_poly([(11, 9), (20, 9), (19, 12), (17, 13), (13, 13), (11, 11)])
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            nx, ny = (x + 0.5 - cx) / r, (y + 0.5 - cy) / r
            c.px(x, y, self.skin_d if (nx > 0.45 or ny > 0.62) else self.skin)
        # szyja
        if self.race != 'drimhar':
            c.rect(cx - 1, int(cy + r) - 1, cx, b['top'], self.skin_d)
        # uszy
        ears = b.get('ears', 0)
        if ears:
            ln = {1: 1, 2: 3, 3: 4}[ears]
            for k in range(ln):
                c.px(int(cx - r) - k, int(cy) - k + (1 if ears == 3 else 0), self.skin)
                c.px(int(cx + r) + k - (0 if ears else 1), int(cy) - k + (1 if ears == 3 else 0), self.skin_d)
        # oczy
        ey = int(cy + 1)
        eye = EYE if self.race not in ('goblin',) else (240, 200, 40, 255)
        c.px(cx - 2, ey, eye); c.px(cx + 1, ey, eye)
        if self.race in ('elf', 'halfelf'):
            c.px(cx - 2, ey - 1, (255, 255, 255, 255)) if False else None
        if b.get('nose'):
            c.px(cx - 1, ey + 1, self.skin_d); c.px(cx, ey + 1, self.skin_d); c.px(cx - 1, ey + 2, self.skin_d)
        if self.female and self.race not in ('goblin', 'troll', 'skeleton'):
            # usta – drobny, ale z daleka czytelny znak kobiecej twarzy
            my = ey + (3 if b.get('nose') else 2)
            c.px(cx - 1, my, LIPS); c.px(cx, my, LIPS_D)
        if self.mark:
            self.face_mark(self.mark)
        if not helmet_hides_hair:
            self.hair_draw()

    def face_mark(self, kind):
        """Znak na twarzy: blizna, malunek wojenny, tatuaż, piegi (stałe kolory – nie przemalowywane)."""
        b = self.b
        c = self.c
        cx, cy = b['cx'], b['head_cy']
        ey = int(cy + 1)
        if kind == 'scar':
            for (x, y) in ((cx - 3, ey - 1), (cx - 2, ey), (cx - 2, ey + 1), (cx - 3, ey + 2)):
                c.px(x, y, SCAR)
        elif kind == 'warpaint':
            for x in (cx - 3, cx - 2, cx + 1, cx + 2):
                c.px(x, ey + 1, PAINT)
        elif kind == 'tattoo':
            for (x, y) in ((cx + 2, ey + 1), (cx + 3, ey), (cx + 3, ey + 2)):
                c.px(x, y, INK)
        elif kind == 'freckles':
            for (x, y) in ((cx - 3, ey + 1), (cx - 1, ey + 2), (cx + 2, ey + 1), (cx + 1, ey + 2)):
                c.px(x, y, FRECKLE)

    def hair_draw(self):
        b = self.b
        c = self.c
        cx, cy, r = b['cx'], b['head_cy'], b['head_r']
        hs = self.hair_style
        H, D = self.hair, self.hair_d
        if hs in ('short', 'long', 'braids', 'ponytail', 'mohawk', 'wild'):
            top = int(cy - r)
            for y in range(top, int(cy) + 0):
                for x in range(int(cx - r), int(cx + r) + 1):
                    if c.ellipse_mask(cx, cy - 0.5, r + 0.5, r + 0.5)[y, x]:
                        c.px(x, y, H if x < cx + r * 0.35 else D)
            # grzywka
            for x in range(int(cx - r), int(cx + r) + 1):
                if (x + int(cy)) % 3 != 0:
                    c.px(x, int(cy), H if x < cx + 1 else D)
            # boki
            for y in range(int(cy), int(cy + 2)):
                c.px(int(cx - r), y, H); c.px(int(cx + r), y, D)
        if hs in ('long', 'braids', 'wild'):
            ln = int(r + (6 if hs == 'long' else 7))
            for y in range(int(cy), int(cy) + ln):
                c.px(int(cx - r) - 1, y, H); c.px(int(cx - r), y, H)
                c.px(int(cx + r) + 1, y, D); c.px(int(cx + r), y, D)
            if hs == 'braids':
                for y in range(int(cy) + 2, int(cy) + ln, 2):
                    c.px(int(cx - r) - 1, y, D); c.px(int(cx + r) + 1, y, H)
        if hs in ('bun', 'bob'):
            top = int(cy - r)
            for y in range(top, int(cy) + 0):
                for x in range(int(cx - r), int(cx + r) + 1):
                    if c.ellipse_mask(cx, cy - 0.5, r + 0.5, r + 0.5)[y, x]:
                        c.px(x, y, H if x < cx + r * 0.35 else D)
            for x in range(int(cx - r), int(cx + r) + 1):
                c.px(x, int(cy), H if x < cx + 1 else D)
            if hs == 'bun':
                # kok na czubku głowy
                for (x, y) in ((cx - 1, top - 1), (cx, top - 1), (cx - 1, top - 2), (cx, top - 2)):
                    c.px(x, y, H if x < cx else D)
                c.px(cx - 2, top - 1, H); c.px(cx + 1, top - 1, D)
                for y in range(int(cy), int(cy + 2)):
                    c.px(int(cx - r), y, H); c.px(int(cx + r), y, D)
            else:
                # do ramion – boki do linii brody
                for y in range(int(cy), int(cy + r) + 1):
                    c.px(int(cx - r), y, H); c.px(int(cx - r) - 1, y, H)
                    c.px(int(cx + r), y, D); c.px(int(cx + r) + 1, y, D)
        if hs == 'ponytail':
            for y in range(int(cy) - 1, int(cy) + 6):
                c.px(int(cx + r) + 1, y, D)
        if hs == 'mohawk':
            for y in range(int(cy - r) - 2, int(cy - r) + 1):
                c.px(cx, y, H); c.px(cx - 1, y, H)
        if hs == 'wild':
            for k in range(5):
                c.px(int(cx - r) + k * 2, int(cy - r) - 1, H)
        # broda
        if self.beard == 'stubble':
            by = int(cy + 2)
            for y in range(by, by + 3):
                w = r - (y - by) * 0.6
                for x in range(int(cx - w), int(cx + w) + 1):
                    if (x + y) % 2 == 0 and not (y == by and abs(x - cx + 0.5) < 1.5):
                        c.px(x, y, D)
        elif self.beard == 'mustache':
            by = int(cy + 2)
            for x in range(cx - 2, cx + 2):
                c.px(x, by, H if x < cx else D)
            c.px(cx - 3, by + 1, H); c.px(cx + 2, by + 1, D)
        elif self.beard:
            by = int(cy + 2)
            ln = {'full': 8, 'long': 11, 'short': 3, 'braided': 9}[self.beard]
            for y in range(by, by + ln):
                w = r - (y - by) * (0.25 if self.beard != 'short' else 0.1)
                w = max(1.5, w)
                for x in range(int(cx - w), int(cx + w) + 1):
                    if y == by and abs(x - cx + 0.5) < 1.5:
                        continue  # usta
                    c.px(x, y, H if x < cx + w * 0.3 else D)
            if self.beard == 'braided':
                c.px(cx - 1, by + ln, D); c.px(cx, by + ln + 1, D)

    def headgear(self, kind, col=None, trim=None):
        if not kind:
            return
        b = self.b
        c = self.c
        cx, cy, r = b['cx'], b['head_cy'], b['head_r']
        pal = ramp(hx(col) if isinstance(col, str) else (col or (150, 150, 160, 255)), 5, 0.35)
        top = int(cy - r)
        if kind in ('helm', 'kettle', 'horned'):
            for y in range(top - 1, int(cy) + 1):
                for x in range(int(cx - r) - 1, int(cx + r) + 2):
                    if c.ellipse_mask(cx, cy, r + 1, r + 1.2)[y, x]:
                        t = (x - (cx - r)) / (2 * r)
                        c.px(x, y, pal[4] if t < 0.3 else pal[3] if t < 0.65 else pal[1])
            if kind == 'kettle':
                c.hline(int(cx - r) - 2, int(cx + r) + 2, int(cy), pal[2]); c.hline(int(cx - r) - 2, int(cx + r) + 2, int(cy) + 1, pal[0])
            else:
                c.vline(cx, int(cy) - 1, int(cy) + 2, pal[2])  # nosal
            if kind == 'horned':
                hp = (225, 215, 190, 255)
                for k in range(4):
                    c.px(int(cx - r) - 1 - k // 2, int(cy) - 2 - k, hp); c.px(int(cx + r) + 1 + k // 2, int(cy) - 2 - k, mul(hp, 0.8))
        elif kind == 'hood':
            m = c.ellipse_mask(cx, cy - 0.5, r + 1.5, r + 1.5)
            inner = c.ellipse_mask(cx, cy + 1.5, r - 1, r - 1.2)
            ys, xs = np.nonzero(m & ~inner)
            for y, x in zip(ys, xs):
                if y <= cy + r + 1:
                    t = (x - (cx - r)) / (2 * r)
                    c.px(x, y, pal[3] if t < 0.35 else pal[2] if t < 0.7 else pal[1])
            ys, xs = np.nonzero(inner)
            for y, x in zip(ys, xs):
                if y < cy:
                    c.px(x, y, pal[0])
        elif kind == 'hood_dark':
            m = c.ellipse_mask(cx, cy - 0.5, r + 1.5, r + 1.5)
            ys, xs = np.nonzero(m)
            for y, x in zip(ys, xs):
                t = (x - (cx - r)) / (2 * r)
                c.px(x, y, pal[2] if t < 0.4 else pal[1])
            inner = c.ellipse_mask(cx, cy + 1.2, r - 1.3, r - 1.5)
            ys, xs = np.nonzero(inner)
            for y, x in zip(ys, xs):
                c.px(x, y, (8, 6, 10, 255))
        elif kind == 'crown':
            g = ramp((220, 180, 60, 255), 4, 0.3)
            y = top
            c.hline(int(cx - r), int(cx + r), y + 1, g[2]); c.hline(int(cx - r), int(cx + r), y + 2, g[1])
            for x in range(int(cx - r), int(cx + r) + 1, 2):
                c.px(x, y, g[3])
            c.px(cx, y + 1, (200, 40, 50, 255))
        elif kind == 'circlet':
            c.hline(int(cx - r), int(cx + r), int(cy) - 2, (220, 190, 80, 255)); c.px(cx, int(cy) - 2, hx(trim) if trim else (120, 200, 255, 255))
        elif kind == 'wizard':
            for k in range(9):
                w = max(0, int((r + 2) * (1 - k / 9)))
                y = top + 1 - k
                for x in range(int(cx) - w, int(cx) + w + 1):
                    c.px(x + (1 if k > 5 else 0), y, pal[3] if x < cx else pal[1])
            c.hline(int(cx - r) - 2, int(cx + r) + 2, top + 1, pal[2])
        elif kind == 'cap':
            for y in range(top - 1, top + 3):
                for x in range(int(cx - r), int(cx + r) + 1):
                    if c.ellipse_mask(cx, cy, r + 0.8, r + 1)[y, x]:
                        c.px(x, y, pal[3] if x < cx + 1 else pal[1])
        elif kind == 'tricorn':
            c.hline(int(cx - r) - 2, int(cx + r) + 2, top + 2, pal[2])
            c.rect(int(cx - r) + 1, top - 1, int(cx + r) - 1, top + 1, pal[3])
            c.px(int(cx - r) - 2, top + 1, pal[3]); c.px(int(cx + r) + 2, top + 1, pal[1])
            c.hline(int(cx - r) + 1, int(cx + r) - 1, top + 1, hx(trim or '#d8b040'))
        elif kind == 'bandana':
            c.hline(int(cx - r), int(cx + r), top + 2, pal[2]); c.hline(int(cx - r), int(cx + r), top + 3, pal[1])
            for y in range(top, top + 2):
                for x in range(int(cx - r) + 1, int(cx + r)):
                    c.px(x, y, pal[3])
            c.px(int(cx + r) + 1, top + 3, pal[1]); c.px(int(cx + r) + 2, top + 4, pal[1])
        elif kind == 'feather_cap':
            self.headgear('cap', col)
            c.line(int(cx + r) - 1, top, int(cx + r) + 3, top - 4, (200, 60, 50, 255))
        elif kind == 'goggles':
            ey = int(cy)
            c.hline(int(cx - r), int(cx + r), ey, (90, 60, 40, 255))
            c.rect(cx - 3, ey, cx - 2, ey + 1, (180, 220, 200, 255)); c.rect(cx + 1, ey, cx + 2, ey + 1, (180, 220, 200, 255))
        elif kind == 'feather_crest':
            # pióropusz szamana Krwawych Piór: pióra kurhańca sterczące wachlarzem, czerwone końcówki
            self.headgear('bandana', col)
            for k, dx in enumerate((-3, -1, 1, 3)):
                x0 = cx + dx
                tip = (190, 40, 30, 255) if k % 2 == 0 else (30, 24, 20, 255)
                c.line(x0, top + 1, x0 + dx // 2, top - 5 + abs(dx) // 2, (215, 200, 180, 255)); c.px(x0 + dx // 2, top - 5 + abs(dx) // 2, tip); c.px(x0 + dx // 2, top - 4 + abs(dx) // 2, tip)
        elif kind == 'antlers':
            ap = (200, 180, 140, 255)
            for s in (-1, 1):
                x0 = cx + s * int(r - 1)
                c.line(x0, top + 1, x0 + s * 3, top - 4, ap); c.px(x0 + s * 1, top - 2, ap); c.px(x0 + s * 2, top - 3, ap)
                c.px(x0 + s * 4, top - 3, ap)

    def cloak(self, col, hood=False):
        b = self.b
        pal = ramp(hx(col) if isinstance(col, str) else col, 4, 0.3)
        cx = b['cx']
        m = self.c.mask_poly([(cx - b['sh'] - 1, b['top']), (cx + b['sh'] + 1, b['top']), (cx + b['sh'] + 3, b['foot'] - 1), (cx - b['sh'] - 3, b['foot'] - 1)])
        self.fill_mask(m, pal)
        self.c.hline(cx - b['sh'] - 3, cx + b['sh'] + 3, b['foot'] - 1, pal[0])

    def cape_front(self, col, trim=None):
        """Peleryna widoczna po bokach (szlachta, królowie)."""
        b = self.b
        pal = ramp(hx(col) if isinstance(col, str) else col, 4, 0.3)
        cx = b['cx']
        for side in (-1, 1):
            xs = cx + side * (b['sh'] + b['arm_w'])
            for y in range(b['top'], b['foot'] - 1):
                for k in range(2):
                    self.c.px(xs + side * k, y, pal[2 if side < 0 else 1])
        if trim:
            tc = hx(trim)
            self.c.hline(cx - b['sh'] - 1, cx + b['sh'] + 1, b['top'], tc)
            for x in range(int(cx - b['sh']) - 1, int(cx + b['sh']) + 2, 2):
                self.c.px(x, b['top'] + 1, (40, 30, 30, 255))

    # ------------------------------------------------------------- broń / przedmioty w rękach
    def weapon(self, kind, col=None):
        if not kind:
            return
        c = self.c
        x, y = self.hand_r
        steel = ramp(hx(col) if isinstance(col, str) else (col or (190, 195, 205, 255)), 4, 0.35)
        wood = ramp((120, 85, 50, 255), 4, 0.3)
        gold = (220, 180, 70, 255)
        if kind == 'sword':
            c.vline(x, y - 11, y - 2, steel[3]); c.vline(x + 1, y - 10, y - 2, steel[1]); c.px(x, y - 12, steel[3])
            c.hline(x - 1, x + 2, y - 1, gold); c.vline(x, y, y + 1, wood[1])
        elif kind == 'greatsword':
            c.vline(x, y - 15, y - 2, steel[3]); c.vline(x + 1, y - 14, y - 2, steel[1])
            c.hline(x - 2, x + 3, y - 1, gold); c.vline(x, y, y + 2, wood[1])
        elif kind == 'dagger':
            c.vline(x, y - 5, y - 1, steel[3]); c.px(x + 1, y - 4, steel[1]); c.hline(x - 1, x + 1, y, gold)
        elif kind == 'axe':
            c.vline(x, y - 10, y + 2, wood[2])
            c.rect(x + 1, y - 10, x + 4, y - 6, steel[2]); c.vline(x + 4, y - 11, y - 5, steel[3]); c.px(x + 1, y - 8, steel[0])
        elif kind == 'mace':
            c.vline(x, y - 8, y + 2, wood[2])
            c.blob(x + 0.5, y - 9, 2.5, 2.5, steel)
        elif kind == 'hammer':
            c.vline(x, y - 7, y + 2, wood[2]); c.rect(x - 2, y - 9, x + 2, y - 7, steel[2]); c.hline(x - 2, x + 2, y - 9, steel[3])
        elif kind == 'spear':
            c.vline(x, y - 16, y + 4, wood[2]); c.vline(x, y - 19, y - 17, steel[3]); c.px(x - 1, y - 17, steel[2]); c.px(x + 1, y - 17, steel[1])
        elif kind == 'pitchfork':
            c.vline(x, y - 14, y + 3, wood[2]); c.hline(x - 2, x + 2, y - 14, steel[2])
            for dx in (-2, 0, 2):
                c.vline(x + dx, y - 17, y - 15, steel[3])
        elif kind == 'staff':
            c.vline(x, y - 15, y + 4, wood[2]); c.px(x - 1, y - 15, wood[3]); c.px(x + 1, y - 14, wood[1])
        elif kind in ('staff_orb', 'staff_lanar', 'staff_holy', 'staff_dark'):
            c.vline(x, y - 13, y + 4, wood[2] if kind != 'staff_dark' else (50, 40, 50, 255))
            oc = {'staff_orb': (150, 120, 255, 255), 'staff_lanar': (110, 220, 255, 255), 'staff_holy': (255, 230, 140, 255), 'staff_dark': (160, 80, 255, 255)}[kind]
            if col:
                oc = hx(col) if isinstance(col, str) else col
            c.ellipse(x + 0.5, y - 15, 2.2, 2.2, oc); c.px(x, y - 16, (255, 255, 255, 255))
        elif kind == 'antler_staff':
            c.vline(x, y - 13, y + 4, wood[2])
            for s in (-1, 1):
                c.line(x, y - 13, x + s * 3, y - 17, (210, 190, 150, 255))
        elif kind == 'bow':
            for k in range(-7, 8):
                bx = x + 2 - int(round(2.5 * math.cos(k / 7 * math.pi / 2)))
                c.px(bx, y - 5 + k, wood[2])
            c.vline(x + 2, y - 12, y + 2, (230, 230, 220, 200))
        elif kind == 'crossbow':
            c.hline(x - 3, x + 3, y - 3, wood[2]); c.vline(x, y - 4, y + 2, wood[1])
            c.line(x - 3, y - 3, x - 4, y - 1, steel[2]); c.line(x + 3, y - 3, x + 4, y - 1, steel[2])
        elif kind == 'arquebus':
            c.thick(x - 5, y + 3, x + 4, y - 7, wood[1], 2)
            c.thick(x - 2, y, x + 6, y - 10, steel[1], 2)
            c.line(x - 2, y - 1, x + 5, y - 10, steel[3]); c.px(x + 2, y - 6, gold)
        elif kind == 'flask':
            c.rect(x - 1, y - 3, x + 1, y, (120, 220, 140, 255)); c.px(x, y - 4, (210, 210, 220, 255)); c.px(x - 1, y - 2, (200, 255, 210, 255))
        elif kind == 'horn':   # róg sygnałowy posłańca
            c.line(x, y, x + 3, y - 3, (230, 215, 180, 255)); c.line(x + 3, y - 3, x + 4, y - 6, (230, 215, 180, 255)); c.px(x + 4, y - 7, (160, 120, 60, 255)); c.px(x, y + 1, (120, 90, 50, 255))
        elif kind == 'mug':
            c.rect(x - 1, y - 2, x + 1, y, (150, 110, 60, 255)); c.px(x + 2, y - 1, (150, 110, 60, 255)); c.hline(x - 1, x + 1, y - 3, (250, 245, 230, 255))
        elif kind == 'basket':
            c.rect(x - 2, y - 1, x + 2, y + 2, (170, 130, 70, 255)); c.hline(x - 2, x + 2, y - 2, (100, 160, 70, 255))
        elif kind == 'book':
            c.rect(x - 2, y - 3, x + 1, y, (120, 40, 40, 255)); c.vline(x + 1, y - 3, y, (230, 220, 190, 255))
        elif kind == 'torch':
            c.vline(x, y - 5, y + 1, wood[2]); c.px(x, y - 6, (255, 200, 60, 255)); c.px(x, y - 7, (255, 240, 160, 255)); c.px(x - 1, y - 6, (240, 120, 30, 255))
        elif kind == 'scythe':
            c.vline(x, y - 14, y + 3, wood[2]); c.line(x, y - 14, x - 6, y - 12, steel[3]); c.line(x - 1, y - 13, x - 5, y - 11, steel[1])
        elif kind == 'whip':
            c.line(x, y, x + 3, y + 3, (90, 60, 40, 255)); c.line(x + 3, y + 3, x + 1, y + 6, (90, 60, 40, 255))
        elif kind == 'coins':
            c.ellipse(x, y, 1.5, 1.5, (220, 190, 70, 255))
        elif kind == 'claws':
            for k in range(3):
                c.px(x - 1 + k, y + 2, (230, 225, 210, 255))

    def offhand(self, kind, col=None):
        if not kind:
            return
        c = self.c
        x, y = self.hand_l
        if kind == 'shield_round':
            pal = ramp(hx(col) if isinstance(col, str) else (col or (130, 90, 50, 255)), 4, 0.35)
            c.blob(x, y - 3, 4, 4.5, pal); c.px(x, y - 3, (200, 200, 210, 255))
            for a in range(12):
                ang = a / 12 * math.tau
                c.px(x + math.cos(ang) * 4, y - 3 + math.sin(ang) * 4.5, (90, 90, 96, 255))
        elif kind == 'shield_kite':
            pal = ramp(hx(col) if isinstance(col, str) else (col or (150, 40, 40, 255)), 4, 0.35)
            m = c.mask_poly([(x - 4, y - 8), (x + 3, y - 8), (x + 3, y - 2), (x - 0.5, y + 3), (x - 4, y - 2)])
            ys, xs = np.nonzero(m)
            for yy, xx in zip(ys, xs):
                c.px(xx, yy, pal[3] if xx < x - 1 else pal[2])
            c.vline(x - 1, y - 7, y + 1, (220, 190, 80, 255)); c.hline(x - 3, x + 2, y - 5, (220, 190, 80, 255))
        elif kind == 'torch':
            c.vline(x, y - 5, y + 1, (110, 80, 50, 255)); c.px(x, y - 6, (255, 200, 60, 255)); c.px(x, y - 7, (255, 240, 160, 255)); c.px(x + 1, y - 6, (240, 120, 30, 255))
        elif kind == 'lantern':
            c.vline(x, y, y + 1, (60, 60, 60, 255)); c.rect(x - 1, y + 2, x + 1, y + 4, (255, 220, 120, 255)); c.hline(x - 1, x + 1, y + 2, (60, 60, 60, 255))
        elif kind == 'quiver':
            pass
        elif kind == 'book':
            c.rect(x - 2, y - 3, x + 1, y, (60, 40, 120, 255)); c.vline(x - 2, y - 3, y, (230, 220, 190, 255))
        elif kind == 'flask':
            c.rect(x - 1, y - 3, x + 1, y, (220, 120, 60, 255)); c.px(x, y - 4, (210, 210, 220, 255))
        elif kind == 'dagger':
            c.vline(x, y - 5, y - 1, (200, 205, 215, 255)); c.hline(x - 1, x + 1, y, (220, 180, 70, 255))

    def back_item(self, kind, col=None):
        """Rzeczy za plecami – rysować przed tułowiem."""
        b = self.b
        c = self.c
        cx = b['cx']
        if kind == 'quiver':
            c.line(cx + b['sh'] - 2, b['top'] - 2, cx + b['sh'] + 1, b['top'] + 8, (110, 70, 40, 255))
            c.line(cx + b['sh'] - 1, b['top'] - 2, cx + b['sh'] + 2, b['top'] + 8, (90, 55, 30, 255))
            for k in range(3):
                c.px(cx + b['sh'] - 2 + k, b['top'] - 3 - (k % 2), (230, 230, 220, 255))
        elif kind == 'backpack':
            c.rect(cx - b['sh'] + 1, b['top'] - 1, cx + b['sh'] - 1, b['top'] + 6, (110, 80, 50, 255))
        elif kind == 'sword_back':
            c.line(cx - b['sh'] - 1, b['top'] - 4, cx + b['sh'], b['waist'], (180, 185, 195, 255))

    def tail_mace(self, col):
        b = self.b
        c = self.c
        pal = ramp(hx(col) if isinstance(col, str) else col, 4, 0.3)
        x0, y0 = b['cx'] + b['wa'], b['waist']
        pts = [(x0 + k, y0 + int(2 * math.sin(k / 3))) for k in range(8)]
        for (x, y) in pts:
            c.px(x, y, pal[2]); c.px(x, y + 1, pal[1])
        c.blob(pts[-1][0] + 1, pts[-1][1] - 1, 2.5, 2.5, ramp((220, 210, 190, 255), 4, 0.3))

    def finish(self, outline=True):
        if outline:
            self.c.outline(k=0.28)
        return self.c


# --------------------------------------------------------------------------- stroje
def dress(h, o, layers=False):
    """o: słownik stroju. Kolejność warstw zgodna z widokiem z przodu.
    layers=True: zamiast gotowej postaci zwraca (spód, wierzch, czy nakrycie chowa włosy) bez konturu –
    gra wkłada między nie fryzurę, zarost i znak na twarzy, a kontur dorysowuje sama (Looks.Compose)."""
    h.shadow()
    if o.get('cloak'):
        h.cloak(o['cloak'])
    if o.get('back'):
        h.back_item(o['back'])
    if o.get('tail'):
        h.tail_mace(o['tail'])
    h.legs(o.get('pants', '#5a4a3a'), o.get('boots', '#4a3424'), o.get('skirt'))
    h.torso(o.get('shirt', '#7a6a50'), o.get('style', 'tunic'), o.get('trim'), o.get('belt'))
    h.arms(o.get('sleeve', o.get('shirt', '#7a6a50')), o.get('bare_arms', False), gloves=hx(o['gloves']) if o.get('gloves') else None)
    hides = o.get('hat') in ('helm', 'hood_dark', 'horned')
    if layers:
        mk, h.mark = h.mark, None
        h.head(helmet_hides_hair=True)
        h.mark = mk
        under = h.c.a.copy()
        h.c.a[:] = 0
    else:
        h.head(helmet_hides_hair=hides)
    if o.get('cape'):
        h.cape_front(o['cape'], o.get('cape_trim'))
    h.headgear(o.get('hat'), o.get('hat_col'), o.get('hat_trim'))
    h.weapon(o.get('weapon'), o.get('weapon_col'))
    h.offhand(o.get('offhand'), o.get('offhand_col'))
    if layers:
        return under, h.c.a.copy(), hides
    return h.finish()


def overlay(race, hair='#2a1d14', hair_style='none', beard=None, mark=None, skin='#f1c7a5'):
    """Sama fryzura / sam zarost / sam znak na pustym płótnie o rozmiarze postaci danej rasy."""
    h = Hum(race, False, skin, hair, hair_style, beard, 'ov', mark)
    if mark:
        h.face_mark(mark)
    else:
        h.hair_draw()
    return h.c.a.copy()


def compose(under, over, overlays, k=0.28):
    """Python-owy odpowiednik Looks.Compose: spód → nakładki → wierzch → kontur (jak Canvas.outline)."""
    import numpy as np
    out = under.copy()
    def put(src):
        ys, xs = np.nonzero(src[:, :, 3] > 0)
        for y, x in zip(ys, xs):
            c = src[y, x]
            if c[3] < 255 and out[y, x, 3] > 0:
                al = c[3] / 255.0
                old = out[y, x].astype(float)
                out[y, x, :3] = (old[:3] * (1 - al) + c[:3].astype(float) * al).astype(np.uint8)
                out[y, x, 3] = max(out[y, x, 3], c[3])
            else:
                out[y, x] = c
    for ov in overlays:
        if ov is not None:
            put(ov)
    put(over)
    cv = Canvas(out.shape[1], out.shape[0])
    cv.a = out
    cv.outline(k=k)
    return cv.a
