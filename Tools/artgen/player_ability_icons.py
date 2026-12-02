"""32×32 pixel art for the player ability icons."""
import math

from PIL import Image, ImageColor, ImageDraw


def ramp(colors):
    return tuple(ImageColor.getrgb("#" + color) for color in colors.split())


STEEL = ramp("27314a 51647e 91adc0 dcedec")
GOLD = ramp("522d37 9a543b d79452 ffe2a1")
WOOD = ramp("36202c 6d3e43 a66a4a e1aa71")
BONE = ramp("403448 806173 c5a087 ffe7be")
SKIN = ramp("49283e 925267 d58c79 ffc39a")
RED = ramp("481c3c 8c2f50 e34f61 ffaa84")
FIRE = ramp("542237 a93142 f66c44 ffe79e")
MOSS = ramp("233c37 436747 8ba95e e1e4a0")
VENOM = ramp("253446 477d58 97c755 ecffa0")
ACID = ramp("233540 39736b 68c998 caffb0")
ICE = ramp("233350 345f87 68b6d6 ddfaff")
WATER = ramp("242d58 3957a5 58a6df b7f3ff")
AIR = ramp("333653 586c82 a0c2be edf7d8")
VIOLET = ramp("302346 644376 a889d3 f2c8ef")
SMOKE = ramp("252639 48465c 77748a c2bdc7")
INK = (17, 15, 25)

# Background ramps are deliberately low-contrast. The center artwork carries the colors.
BACKGROUNDS = {
    "combat": ramp("17121c 211722 2c1c26 392129"),
    "hunt": ramp("13191d 192322 212e27 2b3629"),
    "holy": ramp("1b151c 261e26 342830 433331"),
    "craft": ramp("171622 231b27 30242e 3d2c31"),
    "arcane": ramp("171423 20192f 2b213a 382747"),
    "stealth": ramp("141725 1c2032 262943 30334e"),
    "fire": ramp("1c121d 2b1925 3c2029 502a2b"),
    "ice": ramp("111927 162437 203049 263c54"),
    "water": ramp("101827 142137 1a2e47 203956"),
    "earth": ramp("17181a 22221e 2d2b24 3c3528"),
    "air": ramp("171a26 202735 2a3545 34434f"),
    "alchemy": ramp("151824 1e2430 28313a 343b44"),
}


class Pen:
    def __init__(self, layer, origin=(16, 16), scale=1, angle=0, flip=False):
        self.layer = layer
        self.draw = ImageDraw.Draw(layer)
        self.origin = origin
        self.scale = scale
        self.cos = math.cos(math.radians(angle)) * scale
        self.sin = math.sin(math.radians(angle)) * scale
        self.flip = flip

    def at(self, x, y, scale=1, angle=0, flip=False):
        return Pen(self.layer, (x, y), scale, angle, flip)

    def xy(self, point):
        x, y = point
        x = -x if self.flip else x
        ox, oy = self.origin
        return round(ox + x * self.cos - y * self.sin), round(oy + x * self.sin + y * self.cos)

    def poly(self, color, *points):
        self.draw.polygon([self.xy(p) for p in points], fill=color)

    def line(self, color, width, *points):
        self.draw.line([self.xy(p) for p in points], fill=color, width=max(1, round(width * self.scale)), joint="curve")

    def box(self, color, x0, y0, x1, y1):
        self.poly(color, (x0, y0), (x1, y0), (x1, y1), (x0, y1))

    def oval(self, color, x, y, rx, ry):
        # Use stepped ellipses so rotated shapes stay on the same pixel grid.
        self.poly(color, *((x + rx * math.cos(a * math.tau / 20), y + ry * math.sin(a * math.tau / 20))
                           for a in range(20)))

    def dot(self, color, x, y):
        self.draw.point(self.xy((x, y)), fill=color)


def sparkle(p, x, y, radius, colors=GOLD):
    p.poly(colors[2], (x, y-radius), (x+1, y-1), (x+radius, y), (x+1, y+1),
           (x, y+radius), (x-1, y+1), (x-radius, y), (x-1, y-1))
    p.dot(colors[3], x, y)


def flecks(p, colors, points):
    for x, y, size in points:
        if size > 1:
            sparkle(p, x, y, size, colors)
        else:
            p.dot(colors[2], x, y)


def streak(p, colors, width, *points):
    p.line(colors[0], width + 2, *points)
    p.line(colors[1], width, *points)
    p.line(colors[2], max(1, width - 2), *points)


def disk(p, colors, radius):
    p.oval(colors[0], 0, 0, radius, radius)
    p.oval(colors[1], 0, 0, radius-1, radius-1)
    p.oval(colors[2], -1, -1, radius-2, radius-2)
    p.line(colors[3], 1, (-radius+2, 0), (-radius+3, -radius+3), (0, -radius+2))


def blade(p, colors=STEEL, short=False):
    tip = -8 if short else -13
    p.poly(colors[0], (0, tip), (4, tip+5), (3, 5), (0, 7), (-3, 5), (-4, tip+5))
    p.poly(colors[2], (0, tip+1), (0, 5), (-2, 4), (-3, tip+5))
    p.poly(colors[1], (0, tip+1), (3, tip+5), (2, 4), (0, 5))
    p.line(colors[3], 1, (-2, tip+5), (-2, 2))
    p.line(GOLD[0], 4, (0, 6), (0, 12))
    p.line(WOOD[2], 2, (0, 7), (0, 11))
    p.poly(GOLD[1], (-5, 3), (-2, 4), (2, 4), (5, 3), (4, 6), (-4, 6))
    p.line(GOLD[3], 1, (-4, 4), (-2, 5), (2, 5), (4, 4))
    p.box(GOLD[2], -1, 11, 1, 12)


def shield(p, field=STEEL):
    p.poly(GOLD[0], (0,-11), (9,-8), (9,2), (6,7), (0,11), (-6,7), (-9,2), (-9,-8))
    p.poly(GOLD[2], (0,-10), (8,-7), (8,2), (5,6), (0,10), (-5,6), (-8,2), (-8,-7))
    p.poly(field[1], (0,-7), (6,-5), (6,2), (4,5), (0,8), (-4,5), (-6,2), (-6,-5))
    p.poly(field[2], (0,-7), (0,7), (-4,5), (-6,2), (-6,-5))
    p.line(GOLD[3], 1, (-8,-3), (-8,-7), (0,-10), (4,-9))
    sparkle(p, 0, 0, 4, field)


def helmet(p, colors=STEEL):
    p.poly(colors[0], (-8,-6), (-3,-10), (4,-10), (8,-6), (9,3), (6,8), (2,9),
           (2,3), (-2,3), (-2,9), (-7,7), (-9,3))
    p.poly(colors[2], (-7,-5), (-2,-9), (3,-9), (1,-3), (-1,1), (-7,0))
    p.poly(colors[1], (4,-8), (7,-5), (8,0), (2,2), (1,-3))
    p.poly(colors[1], (-7,3), (-3,4), (-3,7), (-6,6))
    p.poly(colors[1], (3,4), (7,2), (6,6), (3,7))
    p.line(colors[3], 1, (-6,-5), (-3,-7), (0,-8))
    p.line(colors[3], 1, (-6,1), (-3,2), (-1,1), (0,-3))


def armor(p, colors=STEEL):
    p.poly(colors[0], (-4,-9), (0,-6), (4,-9), (8,-8), (12,-3), (9,1), (7,0), (6,9),
           (0,11), (-6,9), (-7,0), (-9,1), (-12,-3), (-8,-8))
    p.poly(colors[1], (-6,-6), (0,-4), (6,-6), (6,1), (4,6), (0,9), (-5,7), (-6,1))
    p.poly(colors[2], (-6,-6), (-3,-5), (0,-2), (-1,7), (-5,5), (-6,0))
    p.line(colors[2], 2, (5,-8), (8,-7), (10,-4))
    p.line(colors[3], 2, (-4,-8), (-8,-7), (-10,-4))
    p.line(colors[3], 1, (-5,-3), (-2,-2), (0,0), (3,-2), (5,-3))
    p.line(colors[0], 1, (-5,5), (0,7), (4,5))


def arrow(p, colors=STEEL):
    p.line(WOOD[1], 3, (0,-7), (0,12))
    p.line(WOOD[3], 1, (0,-7), (0,11))
    p.poly(colors[1], (0,-13), (4,-6), (0,-7), (-4,-6))
    p.poly(colors[3], (0,-12), (0,-7), (-3,-7))
    p.poly(RED[1], (0,7), (3,6), (3,10), (0,13), (-3,10), (-3,6))
    p.line(RED[3], 1, (-2,7), (0,9), (2,7))


def axe(p, colors=STEEL, hammer=False):
    p.line(WOOD[0], 4, (0,-9), (0,12))
    p.line(WOOD[2], 2, (0,-8), (0,12))
    p.line(WOOD[3], 1, (-1,-5), (-1,10))
    if hammer:
        p.poly(colors[0], (-9,-9), (6,-9), (9,-6), (9,-1), (5,1), (-9,1))
        p.poly(colors[1], (-8,-7), (7,-7), (8,-5), (8,-2), (4,0), (-8,0))
        p.poly(colors[2], (-8,-8), (5,-8), (8,-6), (4,-4), (-8,-4))
        p.line(colors[3], 1, (-8,-7), (-4,-7), (-4,-1))
    else:
        p.poly(colors[0], (-4,-9), (3,-9), (8,-12), (11,-7), (11,-2), (7,4), (3,-1), (-4,-3))
        p.poly(colors[2], (1,-8), (7,-10), (10,-6), (10,-2), (7,2), (4,-2), (1,-3))
        p.poly(colors[1], (1,-8), (7,-10), (8,-6), (7,-2), (4,-2), (1,-3))
        p.line(colors[3], 1, (8,-10), (10,-6), (10,-2), (8,1))
    p.line(GOLD[3], 1, (-1,-8), (1,-8))


def drop(p, colors=RED):
    p.poly(colors[0], (0,-8), (2,-4), (5,0), (6,3), (4,7), (0,8), (-4,7), (-6,3), (-5,0))
    p.poly(colors[2], (0,-6), (1,-3), (4,1), (5,3), (2,6), (-2,6), (-5,3), (-4,0))
    p.poly(colors[1], (3,0), (5,2), (4,5), (1,7), (-2,6), (2,4))
    p.line(colors[3], 1, (-3,3), (-3,1), (-1,-1))


def heart(p, colors=RED):
    p.poly(colors[0], (-9,-4), (-6,-8), (-2,-8), (0,-6), (3,-8), (7,-8), (10,-4),
           (10,0), (7,4), (0,10), (-7,4), (-9,0))
    p.poly(colors[2], (-8,-4), (-6,-7), (-2,-7), (0,-4), (3,-7), (6,-7), (9,-4),
           (8,0), (5,4), (0,8), (-5,4), (-8,0))
    p.poly(colors[1], (8,-3), (8,0), (5,4), (0,8), (-3,5), (3,3), (6,0))
    p.line(colors[3], 1, (-7,-3), (-5,-5), (-3,-5))


def leaf(p, colors=MOSS):
    p.poly(colors[0], (0,-11), (6,-7), (7,-1), (4,5), (0,10), (-5,6), (-7,0), (-6,-5))
    p.poly(colors[2], (0,-9), (0,6), (-4,5), (-6,0), (-5,-4))
    p.poly(colors[1], (0,-9), (5,-6), (6,-1), (3,5), (0,7))
    p.line(colors[3], 1, (0,-7), (0,9))
    p.line(colors[3], 1, (-4,0), (0,2), (3,0))


def eye(p, colors=GOLD):
    p.poly(BONE[0], (-12,0), (-7,-5), (0,-7), (7,-5), (12,0), (7,5), (0,7), (-7,5))
    p.poly(BONE[2], (-10,0), (-5,-3), (0,-5), (5,-3), (10,0), (5,3), (0,5), (-5,3))
    p.oval(colors[1], 0, 0, 5, 5)
    p.oval(colors[2], -1, 0, 3, 4)
    p.oval(INK, 0, 0, 2, 3)
    p.box(colors[3], -2, -2, -1, -1)


def skull(p, colors=BONE):
    p.poly(colors[0], (-8,-5), (-5,-9), (4,-9), (8,-6), (9,0), (6,4), (5,8), (-5,8), (-6,4), (-9,1))
    p.poly(colors[2], (-7,-5), (-4,-8), (3,-8), (7,-5), (8,0), (5,3), (4,7), (-4,7), (-5,3), (-8,1))
    p.poly(colors[1], (5,-6), (7,-4), (8,0), (5,3), (4,7), (1,7), (1,3), (5,0))
    p.line(colors[3], 1, (-6,-4), (-4,-6), (1,-6))
    p.poly(INK, (-6,-1), (-5,-3), (-2,-2), (-2,1), (-5,2))
    p.poly(INK, (2,-2), (6,-3), (6,1), (3,2))
    p.poly(INK, (0,1), (1,4), (-1,4))
    p.line(colors[0], 1, (-2,5), (-2,7))
    p.line(colors[0], 1, (2,5), (2,7))


def fist(p, colors=STEEL):
    p.poly(colors[0], (-8,-2), (-7,-8), (-4,-10), (5,-9), (8,-6), (9,1), (5,5),
           (4,10), (-4,10), (-4,6), (-8,3))
    p.poly(colors[2], (-7,-5), (-5,-8), (4,-8), (7,-6), (7,-1), (2,2), (-5,1))
    p.poly(colors[1], (-6,0), (-2,-2), (3,0), (3,3), (6,2), (4,6), (3,9), (-3,9), (-3,5), (-7,2))
    for x in (-3, 0, 3):
        p.line(colors[1], 1, (x,-7), (x,-3))
    p.line(colors[3], 1, (-6,-5), (-4,-7), (-2,-7))
    p.line(colors[3], 1, (-6,0), (-3,-1), (-1,1))


def boot(p, colors=WOOD):
    p.poly(colors[0], (-8,-10), (1,-10), (4,-7), (2,1), (5,4), (10,5), (11,9),
           (9,11), (-8,11), (-9,7), (-6,2))
    p.poly(colors[1], (-7,-9), (0,-9), (2,-7), (1,2), (5,5), (9,6), (10,8), (-7,8), (-7,5), (-5,1))
    p.poly(colors[2], (-7,-8), (-1,-8), (0,-5), (-2,1), (-5,5), (-7,6), (-5,1))
    p.line(colors[3], 1, (-6,-7), (-1,-7))
    p.line(colors[3], 1, (1,5), (5,6), (8,6))
    p.line(STEEL[1], 1, (-7,9), (8,9))


def flame(p, colors=FIRE):
    p.poly(colors[0], (1,-13), (7,-6), (10,0), (9,6), (5,11), (-4,12), (-9,7), (-10,2),
           (-6,-5), (-4,0), (-1,-6))
    p.poly(colors[1], (1,-11), (6,-5), (8,0), (8,6), (4,10), (-3,11), (-8,6), (-9,2), (-6,-3), (-4,2), (0,-5))
    p.poly(colors[2], (2,-8), (5,-3), (7,2), (5,8), (1,10), (-4,8), (-6,5), (-6,0), (-3,5), (0,0))
    p.poly(colors[3], (2,-2), (3,3), (5,6), (2,9), (-2,8), (-2,5))


def crystal(p, colors=ICE):
    p.poly(colors[0], (2,-12), (8,-6), (6,4), (-1,11), (-7,7), (-8,0), (-4,-8))
    p.poly(colors[2], (2,-11), (1,-2), (-4,7), (-7,0), (-4,-7))
    p.poly(colors[1], (2,-11), (7,-6), (5,4), (-1,10), (-4,7), (1,-2))
    p.poly(colors[3], (2,-11), (4,-6), (1,-2), (-3,1), (-4,-4))
    p.line(colors[2], 1, (7,-6), (3,2), (-1,9))


def rock(p, colors=BONE):
    p.poly(colors[0], (-10,2), (-8,-5), (-3,-9), (4,-9), (9,-5), (11,2), (6,8), (-3,9), (-9,6))
    p.poly(colors[2], (-9,1), (-7,-5), (-3,-8), (4,-8), (6,-4), (2,0), (-4,1))
    p.poly(colors[1], (-9,2), (-4,1), (2,0), (6,-4), (9,-3), (10,2), (6,7), (-3,8), (-8,5))
    p.poly(colors[0], (-4,2), (2,0), (7,0), (4,4), (1,5), (0,7), (-2,5))
    p.line(colors[3], 1, (-6,-4), (-3,-7), (1,-7))


def flask(p, colors=ACID, shape="round"):
    profiles = {
        "round": ((4,-3), (8,1), (9,5), (7,9), (3,11), (-4,11), (-8,8), (-9,4), (-7,0), (-4,-3)),
        "cone": ((4,-3), (9,6), (9,9), (6,11), (-6,11), (-9,9), (-9,6), (-4,-3)),
        "square": ((4,-3), (8,-2), (8,9), (6,11), (-6,11), (-8,9), (-8,-2), (-4,-3)),
    }
    p.poly(STEEL[0], (-3,-9), (3,-9), *profiles[shape], (-3,-9))
    p.poly(STEEL[1], (-2,-9), (2,-9), (2,-4), (4,-2), (3,1), (-4,1), (-5,-1), (-2,-4))
    p.poly(colors[1], (-5,0), (-2,1), (2,0), (5,0), (7,3), (7,7), (5,9), (-5,9), (-7,7), (-7,3))
    p.poly(colors[2], (-6,2), (-2,3), (3,1), (6,2), (5,6), (2,8), (-4,7), (-6,5))
    p.line(colors[3], 1, (-6,3), (-3,4), (0,3))
    p.line(STEEL[2], 1, (-2,-7), (-2,-4), (-4,-2))
    p.box(WOOD[0], -4,-11, 4,-8)
    p.box(GOLD[2], -3,-11, 3,-9)
    p.line(GOLD[3], 1, (-3,-11), (1,-11))


def cloud(p, colors=SMOKE):
    p.poly(colors[0], (-13,3), (-11,-1), (-8,-2), (-7,-6), (-2,-8), (2,-7),
           (5,-4), (9,-5), (12,-2), (12,1), (14,3), (12,7), (7,8), (1,6), (-5,8), (-9,7))
    p.poly(colors[1], (-12,3), (-9,0), (-7,0), (-6,-4), (-2,-7), (2,-6),
           (5,-3), (9,-4), (11,-2), (10,1), (13,3), (11,6), (7,7), (1,5), (-6,7), (-10,6))
    p.line(colors[2], 2, (-10,3), (-7,2), (-5,-3), (-2,-5), (1,-5), (3,-3))
    p.line(colors[2], 1, (5,1), (7,-2), (10,-2))
    p.line(colors[2], 1, (-2,4), (1,2), (4,3), (6,5))


def cross(p, x, y, radius, colors=GOLD):
    p.line(colors[0], 5, (x-radius,y), (x+radius,y))
    p.line(colors[0], 5, (x,y-radius), (x,y+radius))
    p.line(colors[2], 3, (x-radius,y), (x+radius,y))
    p.line(colors[2], 3, (x,y-radius), (x,y+radius))
    p.line(colors[3], 1, (x-radius,y-1), (x,y-1), (x,y-radius))


def bolt(p, colors=GOLD):
    p.poly(colors[0], (1,-13), (9,-13), (3,-4), (9,-4), (-6,13), (-2,2), (-9,2))
    p.poly(colors[2], (2,-12), (7,-12), (1,-3), (7,-3), (-4,9), (0,0), (-7,0))
    p.line(colors[3], 2, (3,-11), (-4,-1), (2,-1), (-2,5))


def ring(p, colors, rx, ry, y=0):
    p.oval(colors[0], 0, y, rx+1, ry+1)
    p.oval(colors[1], 0, y, rx, ry)
    p.oval(colors[2], 0, y+1, rx, ry-1)
    p.oval((0,0,0,0), 0, y, max(1, rx-2), max(1, ry-2))
    p.line(colors[3], 1, (-rx+3,y+ry-2), (-rx+6,y+ry-1), (0,y+ry), (rx-4,y+ry-1))


def dragon(p, colors):
    p.poly(colors[0], (-11,10), (-10,1), (-7,-4), (-9,-10), (-3,-7), (1,-9), (3,-5),
           (8,-4), (12,0), (11,4), (5,4), (3,6), (8,7), (7,9), (0,8), (-4,5), (-4,11))
    p.poly(colors[1], (-10,9), (-9,1), (-6,-4), (-8,-8), (-3,-6), (0,-8), (2,-4),
           (7,-3), (11,0), (10,3), (4,3), (1,6), (6,7), (1,7), (-4,4), (-5,10))
    p.poly(colors[2], (-8,-7), (-3,-4), (0,-6), (2,-3), (6,-2), (9,0), (5,1),
           (1,0), (-3,3), (-5,6), (-8,8), (-6,1), (-5,-1))
    p.line(colors[3], 1, (-2,-2), (1,-1), (2,-1))
    p.dot(INK, 1, -1)
    p.dot(colors[3], 8, 2)
    p.dot(colors[3], 6, 3)


ART = {}


def icon(background):
    def register(draw):
        ART[draw.__name__] = background, draw
        return draw
    return register


def background(name):
    palette = BACKGROUNDS[name]
    image = Image.new("RGBA", (32, 32), INK)
    for y in range(2, 30):
        for x in range(2, 30):
            distance = (x - 13) ** 2 + (y - 12) ** 2
            index = (distance < 320) + (distance < 195) + (distance < 88)
            image.putpixel((x, y), palette[index])
    d = ImageDraw.Draw(image)
    d.line([(1, 28), (1, 2), (2, 1), (28, 1)], fill="#685044")
    d.line([(3, 30), (29, 30), (30, 29), (30, 3)], fill="#30262b")
    d.line([(2, 6), (2, 2), (6, 2)], fill="#a07856")
    d.line([(26, 29), (29, 29), (29, 25)], fill="#584139")
    return image


def render(ability_id):
    family, draw = ART[ability_id]
    field = background(family)
    art = Image.new("RGBA", field.size)
    draw(Pen(art))
    field.alpha_composite(art.crop((2, 2, 30, 30)), (2, 2))
    return field


# Warrior and ranger

@icon("combat")
def power_strike(p):
    p.poly(FIRE[1], (9,-13), (11,-7), (14,-5), (10,-2), (10,2), (6,0), (1,3), (2,-2), (-3,-5), (5,-7))
    sparkle(p, 8, -6, 7, GOLD)
    blade(p.at(14, 17, .87, 47))
    flecks(p, FIRE, [(8,6,2), (12,1,1), (1,-10,1)])


@icon("combat")
def shield_bash(p):
    streak(p, FIRE, 3, (-12,3), (-5,1), (0,-2))
    streak(p, GOLD, 2, (-13,-4), (-7,-5))
    shield(p.at(15, 16, 1.04, -17), RED)
    sparkle(p, 9, -5, 5)
    flecks(p, GOLD, [(12,1,2), (11,-11,1)])


@icon("combat")
def charge(p):
    streak(p, FIRE, 5, (-13,7), (-6,2), (4,1), (11,-3))
    streak(p, GOLD, 3, (-13,1), (-8,-1), (-5,-1))
    p.poly(GOLD[2], (7,-1), (13,-4), (9,3), (7,3), (9,-1))
    boot(p.at(16, 15, .95, -30))
    flecks(p, GOLD, [(-10,10,1), (-13,5,1), (8,7,2)])


@icon("combat")
def battle_cry(p):
    for x, y in ((6,-8), (9,-10), (12,-12)):
        p.line(GOLD[2], 1, (x-1,y), (x+1,y+2), (x+2,y+5), (x+2,y+8))
    p.poly(GOLD[0], (-13,-2), (-5,-1), (2,-4), (6,-8), (9,3), (5,4), (-5,9), (-11,9), (-13,6))
    p.poly(GOLD[2], (-12,0), (-6,1), (2,-2), (6,-6), (8,2), (5,3), (-5,7), (-10,7), (-12,5))
    p.poly(GOLD[1], (-12,2), (-5,4), (2,1), (7,-1), (8,2), (4,4), (-5,7), (-10,7), (-12,5))
    p.line(GOLD[3], 2, (-11,1), (-7,2), (-2,1), (3,-2))
    p.line(BONE[3], 2, (6,-6), (8,-2), (8,2))


@icon("combat")
def defensive_stance(p):
    p.poly(STEEL[1], (-13,6), (-10,-8), (-7,-12), (-7,8), (-3,12), (-8,11))
    p.poly(STEEL[1], (13,6), (10,-8), (7,-12), (7,8), (3,12), (8,11))
    p.line(ICE[2], 1, (-11,4), (-9,-7), (-7,-10))
    p.line(ICE[2], 1, (11,4), (9,-7), (7,-10))
    shield(p.at(16, 16, .95), STEEL)
    p.line(ICE[3], 1, (-4,0), (-1,3), (4,-3))


@icon("combat")
def whirlwind(p):
    ring(p.at(16, 17, 1, -22), RED, 12, 6)
    blade(p.at(15, 15, .86, 23))
    p.line(GOLD[3], 1, (-11,5), (-7,8), (0,7), (9,3), (12,-1))
    p.line(FIRE[2], 1, (-8,10), (-2,11), (4,9))
    sparkle(p, 9, -6, 3, FIRE)


@icon("combat")
def second_wind(p):
    streak(p, ACID, 4, (-13,6), (-6,2), (3,2), (10,0), (13,-3))
    p.line(ICE[2], 2, (-9,11), (0,8), (8,8), (12,6))
    heart(p.at(15, 14, .87, -12))
    sparkle(p, 9, -7, 4, ACID)


@icon("combat")
def executioner(p):
    p.poly(RED[1], (5,-9), (11,-4), (12,3), (8,10), (2,12), (6,6), (7,0))
    p.line(RED[2], 1, (10,-5), (12,-1), (12,4), (9,9))
    axe(p.at(13, 16, 1.02, 29))
    drop(p.at(22, 23, .52, 18))
    p.dot(RED[3], 9, 0)


@icon("combat")
def iron_skin(p):
    fist(p.at(16, 16, 1.1, -17))
    p.line(STEEL[0], 2, (-2,7), (4,7), (7,4))
    p.line(STEEL[3], 1, (-2,6), (3,6))
    flecks(p, GOLD, [(10,-7,4), (-10,5,2), (-8,10,1)])


@icon("combat")
def weapon_master(p):
    blade(p.at(15, 15, .9, 45))
    axe(p.at(17, 16, .9, -33, flip=True))
    sparkle(p, 1, -10, 4, GOLD)
    flecks(p, GOLD, [(-11,1,1), (10,2,2), (0,10,1)])


@icon("hunt")
def aimed_shot(p):
    ring(p.at(21, 12), GOLD, 7, 7)
    p.line(GOLD[2], 1, (5,-11), (5,-8))
    p.line(GOLD[2], 1, (5,0), (5,5))
    p.line(GOLD[2], 1, (-4,-4), (1,-4))
    p.line(GOLD[2], 1, (9,-4), (13,-4))
    arrow(p.at(15, 17, .89, 49))


@icon("hunt")
def double_shot(p):
    streak(p, MOSS, 2, (-13,5), (-4,0), (4,-5))
    streak(p, MOSS, 2, (-7,12), (1,7), (9,2))
    arrow(p.at(13, 13, .85, 60), AIR)
    arrow(p.at(18, 19, .85, 60))
    p.dot(GOLD[3], 6, -7)
    p.dot(GOLD[3], 11, -1)


@icon("hunt")
def pinning_shot(p):
    p.poly(MOSS[0], (-13,9), (-7,7), (-1,8), (5,6), (11,7), (13,9), (11,12), (-9,12))
    p.line(MOSS[2], 1, (-13,9), (-7,8), (-1,9), (5,7), (10,8), (13,9))
    boot(p.at(15, 16, .82, -4), WOOD)
    p.line(RED[0], 3, (1,5), (4,9), (7,10))
    streak(p, MOSS, 2, (-13,-12), (-8,-8), (-3,-4))
    arrow(p.at(15, 14, .87, 148))
    sparkle(p, 5, 8, 4, GOLD)
    flecks(p, GOLD, [(10,4,2), (9,11,1)])


@icon("hunt")
def poison_arrow(p):
    streak(p, VENOM, 3, (-12,6), (-7,5), (2,-1), (9,-7))
    arrow(p.at(15, 16, .91, 48), VENOM)
    drop(p.at(23, 18, .58, 12), VENOM)
    flecks(p, VENOM, [(10,-10,2), (10,-1,1), (-4,-2,1)])


@icon("hunt")
def hunters_mark(p):
    p.poly(WOOD[0], (-9,-11), (5,-12), (10,-8), (8,11), (-8,12), (-11,8))
    p.poly(WOOD[1], (-8,-10), (4,-11), (8,-8), (6,10), (-7,11), (-9,8))
    p.line(WOOD[2], 1, (-7,-6), (-6,0), (-7,8))
    p.line(RED[1], 3, (-6,0), (0,7), (7,0), (0,-7), (-6,0))
    p.line(RED[3], 1, (-5,0), (0,6), (6,0), (0,-6), (-5,0))
    cross(p, 0, 0, 2, RED)
    flecks(p, GOLD, [(-10,-8,2), (10,8,2)])


@icon("hunt")
def volley(p):
    for x, y, angle in ((7,19,161), (15,14,177), (24,16,197)):
        arrow(p.at(x, y, .73, angle), AIR)
    p.line(MOSS[2], 1, (-12,12), (-7,10), (0,11), (7,9), (13,11))
    sparkle(p, 7, 8, 2, GOLD)


@icon("hunt")
def camouflage(p):
    p.poly(MOSS[0], (-11,9), (-9,-3), (-6,-9), (2,-12), (9,-7), (12,10), (4,9), (0,12))
    p.poly(MOSS[1], (-10,7), (-8,-2), (-5,-8), (2,-11), (8,-6), (10,7), (4,7), (1,10))
    p.poly(INK, (-4,0), (-1,-5), (3,-5), (7,1), (3,7), (-3,7))
    p.line(MOSS[3], 1, (0,1), (2,0), (4,1))
    leaf(p.at(8, 18, .52, -44))
    leaf(p.at(24, 21, .5, 38), VENOM)
    p.line(MOSS[2], 1, (-5,-7), (-1,-10), (2,-10))


@icon("hunt")
def trailblazer(p):
    p.poly(WOOD[1], (-10,12), (-5,5), (0,3), (-2,0), (-1,-3), (7,-8), (8,-12),
           (13,-12), (11,-7), (2,-2), (2,1), (7,3), (2,7), (-1,12))
    p.line(GOLD[2], 1, (-9,10), (-5,6), (2,3), (-1,0), (0,-2), (8,-7), (10,-11))
    for x, y in ((-9,-3), (-12,-8), (9,5)):
        p.poly(MOSS[2], (x-3,y+3), (x,y-3), (x+3,y+3))
        p.dot(WOOD[2], x, y+4)


@icon("hunt")
def beast_friend(p):
    p.poly(WOOD[0], (-8,5), (-4,0), (0,-2), (4,0), (8,5), (7,10), (3,11), (0,9), (-3,11), (-7,10))
    p.poly(GOLD[2], (-7,5), (-3,1), (1,0), (4,2), (7,6), (6,9), (3,9), (0,8), (-3,9), (-6,9))
    for x,y in ((-10,-2), (-5,-7), (4,-7), (10,-2)):
        p.oval(GOLD[1], x, y, 2, 3)
        p.dot(GOLD[3], x-1, y-1)
    heart(p.at(16, 22, .43))


@icon("hunt")
def skinner(p):
    p.poly(WOOD[0], (-11,-9), (-5,-6), (0,-10), (5,-6), (11,-9), (8,-1),
           (8,4), (11,11), (4,8), (0,12), (-4,8), (-11,11), (-7,3), (-7,-2))
    p.poly(WOOD[2], (-9,-7), (-4,-5), (0,-8), (4,-5), (9,-7), (7,-1),
           (6,4), (9,9), (3,7), (0,10), (-4,6), (-9,9), (-6,3), (-6,-2))
    p.line(GOLD[3], 1, (-6,-4), (-3,-3), (0,-5), (4,-3))
    p.line(WOOD[1], 3, (0,-3), (-1,3), (0,6))
    blade(p.at(19, 16, .68, 51), STEEL, short=True)


def eagle(p, feathers=BONE, beak=GOLD):
    p.poly(beak[0], (-12,2), (-9,-7), (-2,-10), (8,-8), (8,-3), (13,-1), (12,5),
           (8,3), (5,5), (0,5), (-3,9), (-8,11))
    p.poly(feathers[2], (-10,2), (-8,-6), (-2,-8), (7,-7), (7,-2), (3,1), (-1,3), (-6,8), (-8,9))
    p.poly(beak[2], (5,-3), (9,-3), (12,0), (12,3), (8,1), (4,2))
    p.line(feathers[3], 2, (-8,-4), (-3,-6), (4,-6), (6,-4))
    p.line(WOOD[1], 1, (-9,2), (-5,0), (-2,-1))
    p.oval(INK, 2, -3, 2, 2)
    p.dot(beak[3], 2, -3)


@icon("hunt")
def eagle_eye(p):
    eagle(p)


# Prayers and innate magic

def hands(p):
    for flip in (False, True):
        s = p.at(16, 17, 1, 0, flip)
        s.poly(SKIN[0], (-11,10), (-11,4), (-13,-3), (-11,-6), (-9,-5), (-7,-1),
               (-4,-2), (-2,0), (-1,4), (-3,7), (-3,10))
        s.poly(SKIN[2], (-10,8), (-10,4), (-12,-3), (-11,-4), (-9,-4), (-6,1),
               (-4,-1), (-2,1), (-2,4), (-4,7), (-4,9))
        s.line(SKIN[3], 1, (-11,-4), (-9,0), (-8,4), (-6,6))


@icon("holy")
def prayer_heal(p):
    hands(p)
    cross(p, 0, -6, 4, ACID)
    flecks(p, GOLD, [(-7,-8,2), (8,-9,2), (0,-13,1)])


@icon("holy")
def exorcism(p):
    skull(p.at(21, 19, .75, 12), VIOLET)
    cross(p, -6, -3, 6, GOLD)
    p.line(GOLD[3], 1, (-1,-6), (3,-8), (8,-7))
    flecks(p, VIOLET, [(11,-6,2), (5,-10,1), (12,9,2)])


@icon("holy")
def sanctify(p):
    blade(p.at(16, 16, .97, 17), GOLD)
    ring(p.at(16, 15, 1, -16), GOLD, 11, 5)
    blade(p.at(16, 16, .79, 17), GOLD)
    flecks(p, GOLD, [(-9,-7,3), (9,8,2), (-6,10,1)])


@icon("holy")
def divine_light(p):
    sparkle(p, 0, 0, 13, GOLD)
    p.poly(GOLD[1], (0,-9), (3,-4), (9,0), (4,3), (0,9), (-3,4), (-9,0), (-4,-3))
    p.poly(GOLD[3], (0,-10), (2,-3), (7,0), (2,2), (0,9), (-2,2), (-7,0), (-2,-2))
    flecks(p, BONE, [(-8,-8,3), (8,7,3), (8,-8,2), (-8,8,2)])


@icon("holy")
def devotion(p):
    p.line(GOLD[1], 2, (-8,10), (-11,3), (-11,-3), (-7,-8))
    p.line(GOLD[1], 2, (8,10), (11,3), (11,-3), (7,-8))
    heart(p.at(16, 18, .83), GOLD)
    flame(p.at(16, 10, .45), FIRE)
    flecks(p, GOLD, [(-10,-5,2), (10,-5,2), (-10,6,1), (10,6,1)])


@icon("arcane")
def wild_surge(p):
    bolt(p.at(16, 16, .92, 12), VIOLET)
    for shape in (((-5,-12),(-7,-6),(-12,-7),(-10,0),(-13,5)),
                  ((10,-11),(8,-5),(13,-1),(8,4),(10,9))):
        streak(p, VIOLET, 2, *shape)
    flecks(p, ACID, [(-9,8,3), (10,-9,2), (6,11,2)])


@icon("arcane")
def elemental_ward(p):
    shield(p.at(16, 16, .96), VIOLET)
    flame(p.at(12, 13, .34), FIRE)
    drop(p.at(20, 13, .5), WATER)
    rock(p.at(13, 19, .33), BONE)
    bolt(p.at(19, 19, .31), AIR)
    flecks(p, VIOLET, [(-10,-8,2), (10,7,2)])


@icon("arcane")
def strain_mastery(p):
    fist(p.at(16, 18, .85, -4), SKIN)
    path = [(-12,3),(-7,1),(-7,-5),(-3,-8),(1,-7),(4,-3),(8,-5),(12,-10)]
    streak(p, VIOLET, 4, *path)
    p.line(VIOLET[3], 1, (4,-3), (8,-5), (12,-10), (9,-10))
    flecks(p, VIOLET, [(-9,-7,2), (7,6,2), (10,9,1)])


@icon("arcane")
def focus_mind(p):
    p.poly(VIOLET[0], (-10,4), (-9,-5), (-5,-10), (1,-11), (6,-8), (7,-2), (11,2),
           (8,4), (7,9), (3,9), (1,12), (-7,12), (-6,7))
    p.poly(VIOLET[1], (-8,5), (-8,-5), (-4,-9), (1,-9), (5,-7), (6,-1), (9,2),
           (7,3), (6,8), (3,8), (1,11), (-6,11), (-5,7))
    p.line(VIOLET[2], 1, (-7,1), (-7,-4), (-4,-8), (1,-9), (4,-7))
    sparkle(p, 0, -3, 5, VIOLET)
    flecks(p, VIOLET, [(-11,-9,2), (10,-8,2), (11,7,1)])


@icon("stealth")
def shadow_caster(p):
    p.poly(SMOKE[0], (-13,10), (-10,-4), (-5,-9), (1,-12), (8,-7), (10,1), (13,9), (6,11), (-2,8), (-8,12))
    p.poly(VIOLET[1], (-11,9), (-9,-3), (-4,-8), (1,-11), (7,-6), (9,2), (11,8), (6,9), (1,6), (-6,10))
    p.poly(INK, (-5,-1), (0,-5), (5,-4), (7,2), (5,6), (0,5))
    p.line(VIOLET[3], 1, (1,0), (4,0))
    streak(p, VIOLET, 2, (-10,10), (-5,5), (-6,1), (-9,-1))
    sparkle(p, -8, 4, 3, VIOLET)


# Alchemy, roguery, and general talents

def straps(p, colors=WOOD):
    p.line(colors[0], 4, (-8,-6), (-9,6), (-6,10), (6,10), (9,6), (8,-6))
    p.line(colors[2], 2, (-8,-5), (-8,6), (-5,9), (5,9), (8,6), (8,-5))


@icon("alchemy")
def acid_flask(p):
    flask(p.at(14, 16, .95, 25), ACID)
    drop(p.at(24, 21, .5, -12), ACID)
    flecks(p, ACID, [(8,-7,3), (10,-2,1), (12,9,1)])


@icon("alchemy")
def long_throw(p):
    streak(p, GOLD, 2, (-13,10), (-11,4), (-6,-4), (0,-8), (6,-9), (12,-7))
    p.poly(GOLD[2], (9,-11), (13,-7), (8,-4), (10,-7))
    flask(p.at(18, 19, .62, 46), FIRE)
    flecks(p, GOLD, [(-9,9,1), (8,4,2)])


@icon("alchemy")
def potent_brews(p):
    flask(p.at(16, 17, .9, 0), VIOLET, "cone")
    p.line(VIOLET[3], 1, (-4,2), (-2,1), (0,1))
    flecks(p, GOLD, [(-9,-5,3), (8,-7,4), (10,2,2), (0,-13,1)])


@icon("alchemy")
def venom_tolerance(p):
    shield(p.at(16, 17, 1.03), VENOM)
    p.line(VENOM[0], 5, (-1,6), (2,3), (-2,0), (-3,-2), (1,-5), (4,-5))
    p.line(VENOM[3], 2, (-1,6), (2,3), (-2,0), (-3,-2), (1,-5), (4,-5))
    p.poly(VENOM[1], (2,-6), (5,-6), (6,-4), (3,-2), (1,-4))
    p.dot(VENOM[3], 4, -5)


@icon("alchemy")
def field_medic(p):
    p.at(15, 17, 1, 36).box(BONE[1], -10,-5, 10,5)
    p.at(15, 16, 1, 36).box(BONE[3], -9,-4, 9,3)
    p.at(15, 16, 1, -37).box(BONE[1], -10,-5, 10,5)
    p.at(15, 15, 1, -37).box(BONE[2], -9,-4, 9,3)
    p.at(15, 15, 1, -37).box(GOLD[3], -4,-3, 4,2)
    cross(p, 0, 0, 3, RED)
    flecks(p, ACID, [(10,-7,3), (11,8,2)])


@icon("alchemy")
def herb_sense(p):
    leaf(p.at(10, 15, .66, -28))
    leaf(p.at(18, 17, .84, 34), VENOM)
    p.line(MOSS[3], 1, (-4,11), (-2,6), (0,3))
    flecks(p, GOLD, [(8,-8,3), (10,-2,2), (11,2,1)])


@icon("stealth")
def backstab(p):
    p.poly(SMOKE[1], (-12,10), (-9,6), (-8,2), (-10,-1), (-9,-7), (-6,-10), (-2,-9), (1,-6),
           (0,-2), (-2,2), (0,7), (1,10))
    p.line(SMOKE[3], 1, (-10,7), (-7,4), (-7,1), (-9,-2), (-8,-7), (-6,-8))
    p.line(RED[2], 2, (-1,-3), (1,2), (0,7))
    blade(p.at(21, 14, .9, -126), STEEL, short=True)
    sparkle(p, -1, 3, 4, RED)


@icon("stealth")
def throw_knife(p):
    streak(p, ICE, 2, (-13,3), (-7,0), (-1,-1))
    streak(p, ICE, 2, (-12,9), (-6,6), (0,4))
    blade(p.at(17, 15, 1.05, 78), STEEL, short=True)
    p.dot(STEEL[3], -9, -2)


@icon("stealth")
def vanish(p):
    p.poly(SMOKE[1], (-12,10), (-10,1), (-7,-3), (-9,-6), (-6,-11), (0,-12), (4,-9), (5,-5),
           (3,-1), (9,4), (11,8), (5,7), (0,10), (-5,9))
    p.line(VIOLET[2], 1, (-12,8), (-9,0), (-7,-3), (-8,-7), (-6,-10), (-2,-11), (1,-10))
    p.poly(INK, (-3,-4), (0,-8), (3,-6), (3,-1), (0,1), (-3,0))
    p.line(VIOLET[2], 2, (-7,8), (0,6), (4,3), (8,2), (11,0))
    flecks(p, VIOLET, [(11,-6,2), (8,-9,1), (10,7,2), (6,10,1)])


@icon("stealth")
def poisoned_blade(p):
    blade(p.at(16, 16, .99, 40), VENOM, short=True)
    drop(p.at(21, 17, .58), VENOM)
    p.line(VENOM[3], 1, (4,-7), (1,-4), (-2,-3))
    flecks(p, VENOM, [(10,-5,2), (9,8,2), (-9,5,1)])


@icon("stealth")
def dirty_trick(p):
    fist(p.at(11, 19, .72, 76), SKIN)
    p.poly(GOLD[1], (-1,1), (7,-8), (13,-9), (12,3), (6,1), (2,3))
    flecks(p, GOLD, [(1,-2,2), (5,-5,2), (8,-6,1), (10,-10,2), (12,-3,2), (12,1,1), (6,4,1)])


@icon("stealth")
def evasion_master(p):
    streak(p, AIR, 3, (-12,-8), (-6,-11), (1,-10), (7,-6), (8,-1), (4,5), (-4,9))
    p.poly(AIR[3], (-8,11), (-3,5), (-3,8), (0,10))
    boot(p.at(17, 16, .71, 27), SMOKE)
    flecks(p, ICE, [(-11,-1,2), (9,8,2)])


@icon("craft")
def haggler(p):
    disk(p.at(11, 13, .85, -12), GOLD, 9)
    disk(p.at(21, 20, .87, 12), GOLD, 9)
    p.line(GOLD[0], 1, (2,2), (6,-1), (9,3), (6,7), (2,2))
    p.line(GOLD[3], 1, (4,2), (6,0), (8,2))
    flecks(p, GOLD, [(9,-9,3), (-8,9,2)])


@icon("combat")
def tough(p):
    heart(p.at(16, 17, 1.08), RED)
    p.line(BONE[3], 2, (-10,1), (-5,1), (-2,-3), (1,5), (4,0), (10,0))
    p.line(RED[1], 1, (-6,6), (0,10), (6,6))


@icon("craft")
def quick_learner(p):
    p.poly(WOOD[0], (-13,-5), (-7,-8), (0,-5), (7,-8), (13,-5), (13,8), (7,7), (0,11), (-7,7), (-13,8))
    p.poly(BONE[2], (0,-3), (-6,-7), (-12,-5), (-12,5), (-7,4), (0,8))
    p.poly(BONE[3], (0,-3), (7,-7), (12,-5), (12,5), (7,4), (0,8))
    p.line(WOOD[1], 1, (-9,-3), (-6,-4), (-2,-1))
    p.line(WOOD[1], 1, (-9,1), (-6,0), (-2,3))
    p.line(WOOD[2], 1, (3,1), (7,-1), (10,0))
    sparkle(p, 4, -6, 5, GOLD)


@icon("hunt")
def survivalist(p):
    disk(p, GOLD, 12)
    p.oval(MOSS[0], 0, 0, 9, 9)
    p.oval(MOSS[1], 0, 0, 8, 8)
    for x,y in ((0,-7), (-7,0), (7,0), (0,7)):
        p.dot(GOLD[3], x, y)
    p.poly(RED[2], (-4,4), (4,-5), (3,3))
    p.poly(BONE[3], (-5,5), (3,3), (-3,-3))
    p.dot(GOLD[3], 0, 0)


@icon("alchemy")
def herbal_lore(p):
    leaf(p.at(13, 12, .63, -32), MOSS)
    p.line(WOOD[0], 5, (2,1), (10,-10))
    p.line(WOOD[2], 3, (2,1), (10,-10))
    p.dot(GOLD[3], 10, -10)
    p.poly(STEEL[0], (-12,0), (-10,7), (-5,11), (6,11), (10,7), (12,0))
    p.poly(STEEL[1], (-11,1), (-9,7), (-5,10), (5,10), (9,6), (11,1))
    p.line(STEEL[3], 2, (-12,0), (-3,2), (5,2), (12,0))
    p.line(STEEL[2], 1, (-8,5), (-5,8), (0,8))


@icon("arcane")
def iron_will(p):
    helmet(p.at(16, 16, 1.06), STEEL)
    p.poly(GOLD[1], (-11,4), (-10,-3), (-6,-8), (0,-10), (7,-7), (11,-2), (11,4),
           (8,-1), (4,-4), (0,-5), (-4,-4), (-8,-1))
    p.line(GOLD[3], 1, (-9,-3), (-6,-7), (0,-9), (6,-7), (9,-3))
    sparkle(p, 0, -6, 3, GOLD)


@icon("hunt")
def mule(p):
    straps(p, GOLD)
    p.poly(WOOD[0], (-9,-5), (-6,-9), (6,-9), (9,-5), (10,6), (7,11), (-7,11), (-10,6))
    p.poly(WOOD[2], (-8,-5), (-5,-8), (5,-8), (8,-5), (8,6), (6,9), (-6,9), (-8,6))
    p.poly(WOOD[1], (-8,-4), (-5,1), (5,1), (8,-4), (8,3), (4,5), (-4,5), (-8,2))
    p.line(GOLD[3], 1, (-7,-5), (-4,-7), (5,-7))
    p.box(GOLD[0], -3,0, 3,5)
    p.box(GOLD[3], -2,1, 2,3)


# Smithing and exploration

def anvil(p, colors=STEEL):
    p.poly(colors[0], (-13,-6), (11,-6), (12,-3), (8,0), (3,1), (2,5),
           (6,7), (7,10), (-8,10), (-8,7), (-5,5), (-5,1), (-10,-1))
    p.poly(colors[1], (-12,-5), (11,-5), (10,-2), (7,-1), (2,0), (1,5),
           (5,7), (6,9), (-7,9), (-7,7), (-4,5), (-4,0), (-10,-2))
    p.line(colors[3], 2, (-12,-5), (10,-5))
    p.line(colors[2], 1, (-4,1), (-4,5), (-7,7), (-1,7))


def rune(p, colors=ICE):
    p.line(colors[1], 3, (-1,-8), (-1,7), (-1,2), (5,-2), (-1,-6), (-5,-3))
    p.line(colors[3], 1, (-1,-8), (-1,7), (-1,2), (5,-2), (-1,-6), (-5,-3))


@icon("craft")
def hammer_blow(p):
    streak(p, GOLD, 3, (4,-12), (9,-10), (12,-6), (13,-2))
    axe(p.at(15, 15, 1.08, 26), hammer=True)
    sparkle(p, 9, 5, 5, GOLD)
    flecks(p, FIRE, [(8,11,2), (-5,10,1)])


@icon("craft")
def sunder(p):
    shield(p.at(16, 16, 1.08), STEEL)
    p.line(INK, 3, (4,-10), (0,-5), (2,-1), (-4,2), (0,6), (-2,11))
    p.line(FIRE[3], 1, (3,-10), (-1,-5), (1,-1), (-5,2), (-1,6), (-3,10))
    p.line(INK, 1, (1,-1), (6,0), (8,3))
    flecks(p, GOLD, [(-9,8,2), (9,-7,2)])


@icon("craft")
def master_smith(p):
    anvil(p.at(16, 18, .99))
    p.line(GOLD[2], 2, (-7,-7), (-3,-8), (4,-8), (7,-7))
    sparkle(p, 0, -8, 5, GOLD)
    flecks(p, FIRE, [(-7,-11,2), (8,-10,2), (5,-12,1)])


@icon("craft")
def quick_hands(p):
    streak(p, GOLD, 2, (-13,-4), (-7,-5), (-3,-4))
    streak(p, GOLD, 2, (-13,1), (-7,1), (0,-1))
    streak(p, GOLD, 2, (-11,7), (-6,7))
    fist(p.at(17, 17, .93, 51), SKIN)
    sparkle(p, 9, -8, 4, GOLD)


@icon("craft")
def tough_gear(p):
    armor(p.at(16, 16, .96), STEEL)
    p.line(GOLD[2], 2, (-8,-5), (-3,0), (0,1), (3,0), (8,-5))
    p.line(GOLD[2], 1, (-6,4), (-2,7), (2,7), (6,4))
    flecks(p, GOLD, [(-11,5,3), (10,-8,2), (11,6,1)])


@icon("craft")
def runesmith(p):
    rock(p.at(14, 17, .98, -19), STEEL)
    rune(p.at(14, 16, .85, -15))
    streak(p, GOLD, 3, (6,7), (9,0), (12,-7))
    sparkle(p, 8, -2, 4, ICE)


@icon("craft")
def forge_born(p):
    p.poly(STEEL[1], (-12,11), (-12,-2), (-9,-8), (-4,-12), (5,-12), (10,-8), (12,-2), (12,11))
    p.poly(FIRE[0], (-8,9), (-8,-2), (-5,-7), (-2,-9), (3,-9), (7,-5), (8,-1), (8,9))
    p.line(GOLD[2], 1, (-11,9), (-11,-3), (-8,-8), (-3,-11), (4,-11))
    flame(p.at(16, 18, .65), FIRE)
    p.line(GOLD[2], 2, (-11,10), (11,10))


@icon("craft")
def field_smith(p):
    p.poly(MOSS[0], (-13,8), (-3,-10), (2,-5), (6,-10), (13,8), (4,9), (0,6), (-4,9))
    p.poly(MOSS[1], (-12,7), (-3,-8), (0,-4), (-1,8))
    p.line(MOSS[2], 1, (-12,7), (-3,-8), (-5,5))
    axe(p.at(21, 16, .86, 34), hammer=True)
    flecks(p, GOLD, [(-8,-9,2), (7,10,1)])


@icon("hunt")
def keen_eye(p):
    eye(p.at(16, 16, .9, -9), ACID)
    p.line(MOSS[2], 1, (-11,-5), (-11,-9), (-5,-9))
    p.line(MOSS[2], 1, (11,5), (11,9), (5,9))
    sparkle(p, 9, -7, 3, ACID)


@icon("craft")
def silver_tongue(p):
    p.poly(STEEL[0], (-12,-2), (-10,-7), (-4,-10), (6,-10), (11,-7), (13,-1), (12,4),
           (8,8), (0,9), (-6,13), (-6,8), (-11,5))
    p.poly(STEEL[2], (-11,-1), (-9,-6), (-4,-8), (6,-8), (10,-5), (11,-1), (10,4),
           (6,7), (-1,7), (-5,11), (-5,7), (-9,5))
    p.line(STEEL[3], 1, (-10,-2), (-8,-5), (-3,-7), (4,-7))
    p.poly(RED[1], (-7,0), (-3,-2), (0,-1), (3,-3), (8,0), (3,4), (-3,4))
    p.line(RED[3], 1, (-5,0), (-1,0), (3,-1), (6,0))
    sparkle(p, 10, -8, 3, GOLD)


@icon("earth")
def mountain_born(p):
    p.poly(STEEL[1], (-13,9), (-5,-5), (-1,1), (5,-11), (13,7), (12,10), (-11,10))
    p.poly(STEEL[2], (-12,8), (-5,-4), (-1,3), (5,-10), (5,3), (1,6), (-3,6))
    p.poly(ICE[3], (5,-10), (8,-4), (5,-5), (3,-2), (2,-3))
    p.poly(ICE[2], (-5,-4), (-2,1), (-5,0), (-7,1))
    sparkle(p, -10, -7, 3, ICE)
    sparkle(p, 10, 9, 3, FIRE)


# Elemental spells

@icon("fire")
def fire_bolt(p):
    p.poly(FIRE[0], (-13,9), (-7,3), (-11,3), (-3,-1), (-6,-4), (5,-11), (11,-10),
           (13,-5), (11,1), (6,4), (-2,7))
    p.poly(FIRE[2], (-12,8), (-4,2), (-7,1), (1,-5), (-1,-5), (6,-9), (10,-8), (12,-5), (9,0), (3,3))
    disk(p.at(23, 12, 1, 25), FIRE, 5)
    p.line(FIRE[3], 1, (-6,4), (2,-1), (5,-1), (8,-4))
    flecks(p, GOLD, [(-9,0,1), (-4,10,2), (10,6,2)])


@icon("fire")
def searing_blade(p):
    flame(p.at(16, 15, .95, 31))
    p.poly(FIRE[2], (-10,7), (-6,-3), (-5,1), (-1,-5), (1,-2), (9,-11), (5,4), (0,10), (-5,11))
    blade(p.at(16, 16, .95, 37), GOLD)
    flecks(p, FIRE, [(8,6,3), (-8,-8,2), (12,-3,1)])


@icon("fire")
def fire_ring(p):
    ring(p.at(16, 19, .98, -8), FIRE, 12, 7)
    for x, y, angle in ((6,15,12), (13,10,-10), (23,12,16), (25,20,24), (10,23,-25)):
        flame(p.at(x, y, .36, angle))
    p.line(FIRE[3], 1, (-8,8), (-5,9), (1,9), (6,7), (10,5))
    flecks(p, GOLD, [(2,-6,2), (-10,-7,1), (9,-10,1)])


@icon("fire")
def conflagration(p):
    p.poly(FIRE[0], (-13,10), (-12,3), (-8,1), (-4,3), (0,1), (6,4), (13,1), (13,9), (7,12), (-6,12))
    flame(p.at(9, 20, .58, -16))
    flame(p.at(18, 15, .94, 10))
    flame(p.at(24, 21, .53, 25))
    p.line(GOLD[2], 1, (-11,10), (-7,11), (4,11), (11,9))
    flecks(p, FIRE, [(-11,-7,2), (-6,-8,1), (9,-7,2)])


@icon("fire")
def sun_wrath(p):
    p.poly(FIRE[1], (-12,13), (-11,7), (3,-8), (11,-9), (11,-1), (-6,13))
    p.poly(FIRE[2], (-10,12), (-9,7), (4,-7), (9,-6), (9,-2), (-7,12))
    p.line(FIRE[3], 2, (-9,11), (5,-4))
    disk(p.at(23, 9), GOLD, 6)
    p.line(FIRE[3], 1, (4,-9), (6,-11), (9,-11), (11,-9))
    flecks(p, GOLD, [(1,-10,2), (11,2,2), (2,7,2), (-12,4,1)])


@icon("ice")
def ice_shard(p):
    streak(p, ICE, 3, (-13,8), (-7,4), (-2,0), (4,-3))
    streak(p, ICE, 2, (-10,12), (-5,9), (-2,6))
    crystal(p.at(19, 13, .86, 39))
    flecks(p, ICE, [(10,4,2), (-8,-2,2), (1,8,2)])


@icon("ice")
def frost_armor(p):
    armor(p.at(16, 17, .99), ICE)
    crystal(p.at(7, 11, .38, -40))
    crystal(p.at(25, 11, .4, 33))
    p.poly(ICE[2], (-5,5), (-2,2), (0,7), (4,0), (5,5), (1,9), (-3,8))
    flecks(p, ICE, [(0,-9,3), (-10,7,2), (10,8,2)])


@icon("ice")
def frost_nova(p):
    ring(p.at(16, 19), ICE, 12, 7)
    for x,y,angle in ((7,19,-64), (12,15,-26), (17,15,6), (22,17,50), (25,20,73)):
        crystal(p.at(x,y,.44,angle))
    sparkle(p, 0, 4, 5, ICE)
    flecks(p, ICE, [(-11,-7,2), (10,-6,3), (-1,-11,2)])


@icon("ice")
def blizzard(p):
    cloud(p.at(16, 11, .9, -6), ICE)
    for x,y,size in ((-9,1,3), (-3,4,2), (4,1,3), (9,5,3), (0,9,3), (-8,10,2), (7,11,1)):
        sparkle(p, x, y, size, ICE)
        p.line(ICE[2], 1, (x+2,y-2), (x+4,y-5))
    p.line(ICE[1], 1, (-12,9), (-10,7))


@icon("ice")
def orillan_breath(p):
    p.poly(ICE[1], (-4,1), (2,-3), (8,-5), (13,-4), (11,0), (13,3), (11,8), (6,7), (0,5))
    p.line(ICE[3], 2, (0,2), (4,0), (8,-3), (13,-3))
    p.line(ICE[2], 2, (0,4), (5,4), (10,7))
    p.line(ICE[3], 1, (4,3), (8,2), (12,3))
    eagle(p.at(9, 14, .74, 20), ICE, STEEL)
    flecks(p, ICE, [(10,-10,2), (11,-7,1), (8,9,2)])


@icon("water")
def water_whip(p):
    shape = ((-11,10), (-6,7), (0,5), (6,1), (9,-4), (7,-9), (3,-10), (-1,-7), (0,-3), (3,-3))
    streak(p, WATER, 5, *shape)
    p.line(WATER[3], 1, (-6,6), (0,4), (5,1), (8,-4), (6,-8), (3,-9))
    drop(p.at(9, 18, .45, -29), WATER)
    flecks(p, WATER, [(11,-7,2), (9,5,2), (4,11,1)])


@icon("water")
def healing_stream(p):
    streak(p, WATER, 5, (-12,10), (-6,8), (-2,5), (-3,2), (-1,-2), (3,-3), (7,-7), (8,-11))
    streak(p, ACID, 3, (-9,12), (-4,10), (1,6), (1,2), (6,-2), (10,-6))
    cross(p, -5, -5, 4, ACID)
    flecks(p, ICE, [(7,5,3), (2,-10,2), (10,0,2)])


@icon("water")
def drown(p):
    p.oval(WATER[1], 0, 0, 12, 12)
    p.line(WATER[2], 2, (-12,0), (-10,-7), (-6,-10), (0,-12), (7,-10), (11,-5))
    skull(p.at(16, 15, .76), WATER)
    p.line(WATER[3], 2, (-11,1), (-8,0), (-5,2), (-2,2), (1,1), (4,3), (8,2), (11,2))
    p.oval(ICE[3], 8, -8, 1, 1)
    p.oval(WATER[2], -7, 7, 1, 1)
    p.dot(WATER[3], 2, 9)


@icon("water")
def mist(p):
    cloud(p.at(15, 13, .96), WATER)
    for shape in (((-13,1),(-7,1),(-2,-1),(3,-1),(8,1),(12,1)),
                  ((-11,6),(-6,6),(-2,4),(2,4),(6,6),(13,6)),
                  ((-8,11),(-3,10),(3,10),(8,11))):
        streak(p, ICE, 2, *shape)
    flecks(p, ICE, [(10,-10,2), (-9,-9,1)])


@icon("water")
def tidal_wave(p):
    p.poly(WATER[0], (-13,11), (-8,9), (-7,4), (-5,-3), (0,-9), (5,-11), (11,-10),
           (13,-5), (10,-2), (6,-5), (3,-3), (4,1), (8,4), (13,4), (12,10), (5,12))
    p.poly(WATER[2], (-12,10), (-7,9), (-6,4), (-4,-3), (1,-8), (5,-10), (10,-9),
           (12,-5), (10,-3), (6,-6), (2,-4), (3,2), (7,6), (12,6), (10,10), (4,11))
    p.poly(WATER[1], (-7,9), (-4,4), (-2,-2), (2,-5), (1,-1), (2,4), (7,8), (11,7), (9,10), (3,11))
    p.line(WATER[3], 2, (-6,3), (-4,-3), (1,-8), (5,-10), (9,-9), (11,-6))
    flecks(p, WATER, [(10,0,2), (-8,-6,2), (12,2,1)])


@icon("earth")
def earth_spike(p):
    for x,y,scale,angle in ((7,22,.55,13), (13,19,.74,12), (21,15,1,10)):
        crystal(p.at(x,y,scale,angle), BONE)
    p.line(WOOD[2], 2, (-12,11), (-7,10), (-2,12), (3,9), (8,10), (13,7))
    flecks(p, GOLD, [(10,-5,2), (-10,-1,2), (-2,-8,1)])


@icon("earth")
def stone_skin(p):
    p.poly(BONE[0], (-13,11), (-12,5), (-8,2), (-4,2), (-6,-4), (-6,-8),
           (-2,-11), (4,-10), (7,-6), (7,-3), (5,1), (9,3), (13,7), (12,11))
    p.poly(BONE[2], (-12,10), (-11,6), (-7,3), (-3,3), (-5,-4), (-5,-7),
           (-2,-10), (3,-9), (1,-5), (1,1), (4,3), (2,9))
    p.poly(BONE[1], (3,-9), (6,-6), (6,-2), (4,2), (8,4), (12,7), (11,10),
           (1,10), (3,6), (1,2), (1,-3))
    p.line(BONE[3], 1, (-5,-6), (-2,-8), (1,-8))
    p.line(BONE[3], 1, (-11,6), (-7,4), (-4,4))
    p.line(BONE[0], 2, (-4,-4), (-1,-5))
    p.line(BONE[0], 1, (1,-1), (4,0), (2,4), (5,6), (4,9))
    flecks(p, GOLD, [(10,-8,3), (-10,-4,2), (10,2,1)])


@icon("earth")
def entangle(p):
    boot(p.at(16, 15, .81, 8), SMOKE)
    for path in (((-12,9),(-9,5),(-8,0),(-5,0),(-2,3),(4,5),(9,2),(11,-3)),
                 ((-9,11),(-5,8),(2,8),(7,5),(8,1),(7,-4),(9,-8)),
                 ((1,12),(3,8),(0,5),(-6,4),(-10,1),(-11,-4))):
        streak(p, MOSS, 3, *path)
    leaf(p.at(7, 10, .36, -21))
    leaf(p.at(26, 10, .4, 20))


@icon("earth")
def boulder(p):
    streak(p, GOLD, 3, (-13,-9), (-7,-5), (-4,-3))
    streak(p, GOLD, 2, (-13,-3), (-7,1))
    rock(p.at(18, 17, 1.03, 30))
    flecks(p, BONE, [(8,8,3), (-6,7,2), (10,-5,2), (-9,5,1)])


@icon("earth")
def quake(p):
    p.poly(BONE[1], (-13,2), (-8,-2), (-4,-1), (-1,-3), (4,-2), (9,-4), (13,0),
           (11,7), (4,10), (-5,9), (-12,7))
    p.poly(BONE[2], (-12,2), (-8,-1), (-4,0), (-1,-2), (4,-1), (9,-3), (12,0),
           (10,5), (4,8), (-4,7), (-10,5))
    p.line(INK, 3, (-10,1), (-4,2), (1,0), (0,4), (7,3), (13,5))
    p.line(INK, 2, (0,4), (-4,8), (-3,11))
    p.line(GOLD[3], 1, (-10,3), (-4,4), (0,2))
    p.line(BONE[3], 1, (-12,-4), (-10,-7), (-8,-7), (-7,-5))
    p.line(BONE[3], 1, (6,-7), (7,-9), (10,-9), (13,-6))
    flecks(p, GOLD, [(-4,-7,2), (2,-8,1), (-10,10,2)])


@icon("air")
def lightning(p):
    bolt(p.at(16, 16, .99, 22), GOLD)
    p.line(ICE[2], 1, (-11,-8), (-8,-6), (-9,-3), (-6,-1))
    p.line(ICE[2], 1, (12,0), (10,3), (11,4), (6,9))
    flecks(p, GOLD, [(-9,8,2), (0,11,3), (9,-10,2)])


@icon("air")
def gust(p):
    streak(p, AIR, 4, (-13,4), (-8,1), (-3,1), (3,2), (9,0), (12,-4), (10,-7), (6,-7))
    p.line(AIR[3], 1, (-11,3), (-6,0), (-2,0), (4,1), (9,-1), (11,-4))
    streak(p, ICE, 2, (-13,9), (-7,7), (1,8), (6,6))
    leaf(p.at(24, 21, .47, 74))
    flecks(p, AIR, [(-6,-6,2), (1,-5,1), (10,11,2)])


@icon("air")
def tailwind(p):
    streak(p, AIR, 3, (-13,6), (-8,5), (-3,5), (1,3), (3,1))
    streak(p, ICE, 2, (-12,0), (-6,-2), (1,-1), (8,-4), (13,-7))
    boot(p.at(19, 17, .87, -10), STEEL)
    p.poly(AIR[3], (2,-8), (12,-10), (10,-4), (10,-7), (4,-6))
    flecks(p, AIR, [(-10,-5,2), (-3,-8,2), (11,7,2)])


@icon("air")
def storm(p):
    cloud(p.at(16, 10, .93), STEEL)
    bolt(p.at(9, 20, .49, 17), GOLD)
    bolt(p.at(18, 20, .62, 18), GOLD)
    bolt(p.at(25, 18, .36, 16), ICE)
    p.line(ICE[2], 1, (9,7), (6,11))
    p.line(ICE[2], 1, (-12,5), (-13,8))


@icon("air")
def cyclone(p):
    path = ((-12,6),(-10,1),(-6,-3),(-1,-5),(5,-4),(9,-1),(9,3),(6,7),(0,9),
            (-6,8),(-11,5),(-12,0),(-9,-5),(-3,-8),(5,-9),(10,-7),(13,-3))
    streak(p.at(16, 16, .99, -13), AIR, 4, *path)
    p.line(AIR[3], 1, (-9,-5), (-4,-8), (3,-10), (9,-8), (12,-5))
    p.oval(INK, 0, 1, 4, 3)
    p.dot(AIR[3], 0, 0)
    flecks(p, ICE, [(-11,10,2), (10,8,2), (0,-12,1)])


# Throwable alchemical items

def bomb(p, colors=SMOKE):
    disk(p.at(16, 19, .98, -8), colors, 9)
    p.line(WOOD[2], 3, (2,-6), (4,-9), (7,-9), (8,-11))
    p.line(GOLD[3], 1, (4,-9), (7,-9), (8,-11))
    sparkle(p, 9, -11, 3, FIRE)


def mushroom(p, colors=VENOM):
    p.poly(BONE[1], (-2,-2), (3,-2), (4,7), (0,10), (-5,8), (-3,5))
    p.line(BONE[3], 2, (-2,7), (0,4), (0,0))
    p.poly(colors[0], (-11,-1), (-10,-5), (-6,-9), (0,-11), (6,-9), (9,-6), (11,-1),
           (7,2), (2,3), (-5,3), (-9,1))
    p.poly(colors[2], (-10,-2), (-9,-5), (-5,-8), (0,-10), (5,-8), (8,-6), (9,-2), (6,-1), (-6,-1))
    p.line(colors[3], 1, (-8,-5), (-4,-8), (0,-9), (4,-8))
    p.line(colors[1], 1, (-6,0), (-1,1), (6,0))
    p.dot(colors[3], -5, -4)
    p.dot(colors[3], 4, -5)


@icon("alchemy")
def throw_fire(p):
    flame(p.at(10, 13, .57, -22))
    flame(p.at(21, 14, .58, 42))
    flask(p.at(16, 17, .87, 38), FIRE, "square")
    p.line(FIRE[3], 1, (1,5), (5,4), (7,1))
    flecks(p, GOLD, [(10,-7,2), (-10,7,1), (12,6,2)])


@icon("alchemy")
def throw_elemental_core(p):
    crystal(p.at(16, 16, .95, 4), VIOLET)
    flame(p.at(6, 12, .39, -25))
    drop(p.at(24, 10, .45, 28), WATER)
    rock(p.at(7, 23, .42, 18))
    bolt(p.at(25, 22, .42, -13), GOLD)
    p.line(VIOLET[3], 1, (-3,3), (0,-4), (3,-6))


@icon("alchemy")
def throw_flash(p):
    sparkle(p, 5, -5, 9, GOLD)
    sparkle(p, 5, -5, 6, BONE)
    disk(p.at(12, 21, .71), SMOKE, 9)
    p.line(GOLD[2], 2, (-1,1), (2,-2))
    flecks(p, GOLD, [(-8,-9,2), (10,6,2), (11,-9,1), (0,-12,1)])


@icon("alchemy")
def throw_paralyze(p):
    cloud(p.at(16, 16, 1, -8), VIOLET)
    bolt(p.at(10, 19, .47, 21), GOLD)
    bolt(p.at(21, 14, .48, 14), GOLD)
    flecks(p, VIOLET, [(-11,-9,2), (10,9,2), (1,10,2), (2,-11,1)])


@icon("alchemy")
def throw_capsule(p):
    s = p.at(15, 17, 1.03, 49)
    s.poly(STEEL[0], (-5,-9), (-2,-12), (3,-12), (5,-9), (5,8), (2,11), (-2,11), (-5,8))
    s.poly(VIOLET[2], (-4,-8), (-2,-11), (2,-11), (4,-8), (4,0), (-4,0))
    s.poly(STEEL[2], (-4,0), (4,0), (4,7), (2,10), (-2,10), (-4,7))
    s.line(STEEL[3], 1, (-3,-8), (-3,7))
    s.box(GOLD[2], -4,-1, 4,1)
    flecks(p, VIOLET, [(10,-8,3), (10,4,2), (-10,-5,2)])


@icon("alchemy")
def throw_acid(p):
    s = p.at(17, 20, .95, -14)
    s.poly(STEEL[0], (-12,-1), (-7,-5), (11,-5), (12,-1), (7,5), (-11,5))
    s.poly(STEEL[2], (-11,-1), (-7,-4), (10,-4), (11,-1), (7,2), (-10,2))
    s.line(STEEL[3], 1, (-10,-1), (9,-1))
    s.poly(INK, (1,-5), (6,-5), (4,-2), (5,1), (0,4), (-3,1), (-1,-2))
    drop(p.at(17, 10, .75, 4), ACID)
    flecks(p, ACID, [(8,-7,3), (-10,-4,2), (9,8,2)])


@icon("alchemy")
def throw_sleep(p):
    cloud(p.at(16, 19, .92, 0), SMOKE)
    p.poly(ICE[2], (0,-12), (-3,-8), (-2,-4), (1,-2), (5,-2), (9,-6), (8,-1),
           (4,3), (-1,4), (-6,1), (-8,-3), (-7,-8), (-4,-11))
    p.line(ICE[3], 1, (-5,-9), (-7,-5), (-6,-1), (-3,2), (2,3))
    flecks(p, GOLD, [(6,-9,3), (11,5,2), (-11,6,2), (-3,10,1)])


@icon("alchemy")
def throw_foam(p):
    for x,y,size in ((-8,5,5), (2,5,6), (8,0,4), (-3,-3,6), (6,-8,4)):
        disk(p.at(x+16, y+16), AIR, size)
    p.poly(WATER[1], (-13,9), (-7,10), (-4,8), (0,9), (6,7), (11,8), (13,11), (-5,12))
    p.line(ICE[3], 1, (-11,9), (-7,10), (-4,8), (0,9), (6,7), (10,8))
    flecks(p, ICE, [(-10,-8,2), (12,-5,2)])


@icon("alchemy")
def throw_illusion(p):
    cloud(p.at(16, 17, .98, -16), VIOLET)
    eye(p.at(15, 16, .8, -9), VIOLET)
    p.line(VIOLET[2], 1, (4,-6), (9,-8), (13,-5))
    p.line(VIOLET[2], 1, (-13,6), (-9,9), (-3,8))
    flecks(p, VIOLET, [(7,6,3), (-8,-8,2), (0,-10,1)])


@icon("fire")
def throw_dragonfire(p):
    dragon(p.at(13, 14, .95, -14), FIRE)
    flame(p.at(23, 21, .6, 63), FIRE)
    flecks(p, GOLD, [(10,4,2), (-10,6,3), (2,11,2)])


@icon("ice")
def throw_dragonfrost(p):
    dragon(p.at(13, 14, .95, -14), ICE)
    crystal(p.at(24, 21, .49, 60), ICE)
    flecks(p, ICE, [(10,4,2), (-10,6,3), (2,11,2)])


@icon("alchemy")
def throw_poison_gas(p):
    cloud(p.at(15, 17, .93, 1), VENOM)
    mushroom(p.at(16, 15, .95), VENOM)
    p.line(VENOM[3], 1, (-11,6), (-7,8), (-3,8), (1,6))
    flecks(p, VENOM, [(9,-8,3), (-10,-8,2), (9,5,2)])


@icon("alchemy")
def throw_rust(p):
    armor(p.at(16, 16, .98), STEEL)
    p.poly(FIRE[1], (-11,-5), (-8,-8), (-4,-7), (-6,-4), (-3,-1), (-5,2), (-9,1))
    p.poly(WOOD[2], (5,-1), (8,-4), (8,1), (6,5), (5,9), (1,9), (1,4), (4,3))
    p.line(FIRE[2], 1, (3,7), (4,3), (6,1))
    flecks(p, FIRE, [(-6,-4,2), (10,5,2), (-7,9,2), (9,-8,1)])


@icon("alchemy")
def throw_corrode(p):
    p.poly(STEEL[0], (-10,-2), (-4,-7), (9,-7), (12,-4), (12,6), (6,10), (-7,10), (-10,7))
    p.poly(STEEL[2], (-9,-1), (-4,-6), (8,-6), (11,-4), (10,3), (5,7), (-8,7))
    p.poly(ACID[1], (-12,-2), (-9,-5), (-5,-10), (-1,-11), (6,-9), (9,-4), (6,-2), (5,5),
           (2,8), (0,5), (0,1), (-4,2), (-6,0), (-10,1))
    p.poly(ACID[2], (-9,-4), (-4,-9), (0,-10), (6,-8), (7,-5), (4,-3), (3,3),
           (1,4), (0,-1), (-4,0), (-6,-1), (-9,-1))
    p.line(ACID[3], 1, (-7,-5), (-4,-8), (0,-9), (4,-8))
    flecks(p, ACID, [(9,7,2), (-6,11,1)])


@icon("alchemy")
def throw_dragon_acid(p):
    dragon(p.at(13, 14, .95, -14), ACID)
    drop(p.at(24, 21, .62, -21), ACID)
    flecks(p, ACID, [(9,3,2), (-10,6,3), (2,11,2)])


@icon("holy")
def throw_holy(p):
    flask(p.at(16, 17, .95), WATER, "square")
    cross(p, 0, 3, 4, GOLD)
    flecks(p, GOLD, [(-10,-6,3), (10,-5,4), (12,4,2), (-10,8,1)])


@icon("alchemy")
def poison_cloud(p):
    cloud(p.at(16, 15, .96, 7), VENOM)
    skull(p.at(15, 15, .65), VENOM)
    p.line(VENOM[2], 1, (-12,7), (-6,8), (-2,7), (5,8), (10,6), (12,6))
    flecks(p, VENOM, [(11,-7,2), (-11,-6,2), (1,11,2)])


@icon("alchemy")
def acid_coating(p):
    blade(p.at(14, 17, .9, 43), STEEL)
    p.line(ACID[2], 3, (5,-9), (7,-5), (4,-2), (0,1), (-1,4))
    p.line(ACID[3], 1, (5,-10), (5,-6), (1,-2), (-1,0))
    drop(p.at(24, 21, .6), ACID)
    flecks(p, ACID, [(12,-5,2), (4,9,1)])


@icon("alchemy")
def master_distiller(p):
    flask(p.at(11, 18, .77, 0), GOLD, "cone")
    flask(p.at(24, 21, .61, 0), WATER, "square")
    p.line(STEEL[0], 5, (-5,-5), (-5,-9), (-1,-12), (4,-12), (8,-9), (8,-3))
    p.line(GOLD[2], 3, (-5,-5), (-5,-9), (-1,-12), (4,-12), (8,-9), (8,-3))
    p.line(GOLD[3], 1, (-5,-9), (-1,-12), (4,-12), (7,-10))
    sparkle(p, 11, -7, 3, GOLD)


# Advanced talents and spells

@icon("stealth")
def hamstring(p):
    boot(p.at(16, 14, .95, -16), WOOD)
    p.poly(RED[1], (-13,10), (-6,2), (0,-1), (11,-2), (3,1), (-3,5))
    p.line(RED[3], 1, (-11,8), (-5,3), (0,1), (7,-1))
    drop(p.at(22, 23, .53, 14))
    flecks(p, RED, [(10,3,2), (-6,10,1)])


@icon("stealth")
def smoke_screen(p):
    bomb(p.at(10, 24, .69), STEEL)
    cloud(p.at(17, 12, .95, -13), SMOKE)
    p.line(SMOKE[2], 3, (12,9), (8,9), (3,6), (-3,6))
    p.line(SMOKE[3], 1, (12,5), (8,4), (4,2))
    p.line(SMOKE[2], 1, (10,11), (6,11), (1,9))
    sparkle(p, -10, -5, 2, SMOKE)


@icon("stealth")
def sticky_fingers(p):
    p.poly(SKIN[0], (-11,10), (-7,4), (-6,-5), (-3,-9), (1,-10), (3,-7), (1,-4), (0,0), (4,-2),
           (7,-3), (9,-1), (7,2), (4,4), (3,8), (-1,11))
    p.poly(SKIN[2], (-10,9), (-6,5), (-5,-5), (-2,-8), (1,-9), (2,-7), (0,-5), (-1,2), (3,0),
           (7,-2), (8,-1), (6,1), (3,3), (1,9), (-2,10))
    p.line(SKIN[3], 1, (-5,3), (-4,-5), (-2,-7), (0,-8))
    disk(p.at(22, 10, .82), GOLD, 6)
    p.line(GOLD[3], 1, (5,-8), (7,-9), (9,-7))
    flecks(p, GOLD, [(10,5,2), (-10,-7,2)])


@icon("holy")
def ward_circle(p):
    ring(p.at(16, 18), GOLD, 12, 8)
    ring(p.at(16, 18), GOLD, 8, 4)
    p.line(GOLD[3], 1, (-5,4), (0,-2), (5,4), (0,7), (-5,4))
    cross(p, 0, -6, 4, GOLD)
    flecks(p, BONE, [(9,-8,2), (-10,-7,2), (11,8,2)])


@icon("craft")
def heated_iron(p):
    p.line(STEEL[0], 6, (-10,11), (9,-9))
    p.line(STEEL[2], 4, (-10,10), (-1,1))
    p.line(FIRE[2], 5, (-1,1), (9,-9))
    p.line(FIRE[3], 2, (0,0), (9,-9))
    p.line(FIRE[1], 2, (2,2), (11,-7))
    p.line(GOLD[2], 2, (-7,2), (0,8))
    flecks(p, FIRE, [(8,-2,3), (-4,-4,2), (10,7,2), (1,-9,2)])


@icon("combat")
def relentless(p):
    fist(p.at(20, 13, .86, 45), RED)
    for n in (0, 5, 10):
        p.line(FIRE[1], 3, (-12+n,6), (-7+n,5), (-7+n,10))
        p.line(GOLD[2], 1, (-12+n,6), (-7+n,5), (-7+n,10))
    flecks(p, GOLD, [(-8,-5,2), (-3,-8,2), (11,3,2)])


@icon("hunt")
def heart_shot(p):
    heart(p.at(16, 16, .92), RED)
    arrow(p.at(16, 16, .96, 60), BONE)
    sparkle(p, 2, -1, 3, GOLD)
    flecks(p, RED, [(-8,-8,2), (10,7,2)])


@icon("combat")
def counterattack(p):
    blade(p.at(15, 17, .94, 30))
    streak(p, FIRE, 3, (9,7), (12,2), (11,-4), (8,-7), (2,-8))
    p.poly(GOLD[3], (1,-8), (4,-12), (4,-9), (8,-8), (4,-7), (4,-5))
    flecks(p, GOLD, [(-9,2,2), (-9,-6,2), (6,9,2)])


@icon("hunt")
def piercing_shot(p):
    for x in (-5,4):
        p.line(STEEL[1], 5, (x+2,-9), (x,8))
        p.line(STEEL[3], 2, (x,-9), (x-2,8))
        p.line(INK, 1, (x+1,-1), (x-3,1), (x-1,4))
    arrow(p.at(16, 16, .97, 88), BONE)
    flecks(p, GOLD, [(8,-4,3), (11,6,2), (-8,-7,2)])


@icon("holy")
def divine_wrath(p):
    cloud(p.at(16, 10, .88), BONE)
    p.poly(GOLD[2], (-4,-7), (4,-7), (7,9), (2,12), (-3,11), (-7,9))
    p.poly(GOLD[3], (-2,-5), (2,-5), (4,10), (1,11), (-3,10))
    p.line(FIRE[2], 2, (-8,8), (-12,5))
    p.line(FIRE[2], 2, (8,8), (12,5))
    sparkle(p, 0, 8, 5, GOLD)
    flecks(p, GOLD, [(8,-3,2), (-10,-2,2)])


@icon("alchemy")
def cluster_bomb(p):
    for x,y,s in ((-8,5,.67), (5,-2,.78), (7,8,.53)):
        disk(p.at(16+x, 16+y, s), STEEL, 8)
        p.line(GOLD[2], 1, (x+1,y-5), (x+4,y-8))
        p.dot(GOLD[3], x+4, y-8)
    sparkle(p, -4, -8, 4, FIRE)
    flecks(p, GOLD, [(11,-8,2), (-10,-6,2), (-2,10,1)])


@icon("arcane")
def rune_infusion(p):
    crystal(p.at(16, 17, .94, 7), VIOLET)
    rune(p.at(16, 16, .8, 10), ICE)
    streak(p, ICE, 2, (-11,8), (-7,9), (-1,7), (4,5), (10,1), (12,-4))
    flecks(p, ICE, [(-10,-5,3), (8,-9,3), (11,8,2)])


@icon("combat")
def blade_dance(p):
    ring(p.at(16, 17, 1, 17), VIOLET, 12, 6)
    blade(p.at(14, 15, .74, 39), STEEL)
    blade(p.at(19, 17, .73, -45), STEEL)
    p.line(VIOLET[3], 1, (0,7), (6,9), (10,8), (12,5))
    flecks(p, GOLD, [(-11,6,2), (-3,-10,2), (11,-8,2)])


@icon("combat")
def veteran(p):
    p.poly(RED[1], (-6,0), (5,0), (9,12), (3,9), (0,11), (-3,9), (-9,12))
    disk(p.at(16, 13), GOLD, 9)
    p.poly(GOLD[0], (-5,-4), (-1,-7), (0,-4), (2,-7), (5,-4), (2,1), (0,3), (-3,0))
    p.line(GOLD[3], 2, (-4,-4), (0,0), (4,-4))
    flecks(p, GOLD, [(-9,-7,2), (10,-8,2), (11,4,2)])


@icon("arcane")
def kainer_drain(p):
    skull(p.at(22, 12, .69, 13), VIOLET)
    heart(p.at(10, 21, .71, -15), RED)
    streak(p, VIOLET, 4, (-4,3), (0,3), (3,0), (2,-3), (5,-7))
    p.line(VIOLET[3], 1, (-3,2), (0,2), (2,-1), (1,-3), (4,-6))
    flecks(p, VIOLET, [(-8,-9,3), (11,7,2), (4,9,1)])


@icon("stealth")
def throw_knife_item(p):
    streak(p, RED, 3, (-13,1), (-8,4), (0,6), (8,5))
    blade(p.at(15, 16, .96, 112), STEEL, short=True)
    drop(p.at(25, 23, .5, -12))
    flecks(p, RED, [(10,-6,2), (-9,8,2), (4,10,1)])

