# Pokład, obwód burty i wyposażenie statku w siatce 32 px/pole.
from PIL import Image
from core import Canvas, R, hx


def deck(variant):
    canvas = Canvas(32, 32)
    rng = R('ship_deck' + str(variant))
    grains = [hx('#9b714c'), hx('#a07854'), hx('#966b47'), hx('#a67d58')]
    for row in range(4):
        y = row * 8
        canvas.rect(0, y, 31, y + 7, grains[(row + variant) % len(grains)])
        canvas.hline(0, 31, y, hx('#674a35'))
        canvas.hline(0, 31, y + 1, hx('#b58a62'))
        seam = (6 + row * 13 + variant * 9) % 27 + 2
        canvas.vline(seam, y + 1, y + 7, hx('#71523c'))
        for x in (seam - 2, seam + 2):
            canvas.px(x, y + 3, hx('#55443b'))
            canvas.px(x, y + 5, hx('#735644'))
        for _ in range(3):
            x = rng.randint(0, 27)
            canvas.hline(x, x + rng.randint(1, 4), y + rng.randint(2, 7), hx('#926b4d'))
    return canvas


def rail():
    canvas = Canvas(32, 32)
    canvas.rect(0, 0, 31, 3, hx('#44302a'))
    canvas.hline(0, 31, 4, hx('#ae8055'))
    canvas.rect(0, 5, 31, 6, hx('#805839'))
    for x in (5, 21):
        canvas.rect(x, 1, x + 4, 9, hx('#543729'))
        canvas.rect(x, 1, x + 3, 7, hx('#956746'))
        canvas.hline(x, x + 3, 1, hx('#c4986b'))
        canvas.px(x + 2, 5, hx('#c7b18e'))
    return canvas


def mast():
    canvas = Canvas(32, 50)
    canvas.poly([(8, 32), (24, 32), (27, 42), (4, 42)], hx('#624631'))
    canvas.rect(12, 3, 20, 39, hx('#513728'))
    canvas.rect(13, 3, 18, 37, hx('#986a43'))
    canvas.vline(13, 5, 36, hx('#c29860'))
    canvas.rect(10, 2, 21, 5, hx('#725035'))
    for y in (16, 29, 33):
        canvas.rect(11, y, 21, y + 2, hx('#604530'))
        canvas.hline(11, 20, y, hx('#c5a777'))
    return canvas


def hatch():
    canvas = Canvas(32, 32)
    canvas.rect(3, 7, 28, 25, hx('#483329'))
    canvas.rect(4, 8, 27, 23, hx('#795338'))
    canvas.rect(6, 10, 25, 22, hx('#352925'))
    for y in range(11, 22, 3):
        canvas.hline(8, 24, y, hx('#9d7149'))
        canvas.hline(8, 24, y + 1, hx('#694833'))
    for x in (6, 24):
        canvas.vline(x, 10, 22, hx('#bd8d60'))
    canvas.hline(12, 19, 16, hx('#4a4746'))
    canvas.hline(13, 18, 15, hx('#d0b890'))
    return canvas


def build():
    for variant in range(3):
        name = 'ship_deck' if variant == 0 else f'ship_deck_{variant}'
        deck(variant).save('tiles', name)
    edge = Image.fromarray(rail().a, 'RGBA')
    for name, angle in (('north', 0), ('west', 90), ('south', 180), ('east', 270)):
        sprite = Canvas(32, 32)
        sprite.a[:] = edge.rotate(angle)
        sprite.save('tiles', 'ship_rail_' + name)
    mast().save('tiles', 'ship_mast')
    hatch().save('objects', 'ship_hatch')
    return 9
