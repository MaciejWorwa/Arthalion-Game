# Patch artgen (uruchamiać w Tools/artgen)
def patch(path, pairs):
    raw = open(path, 'rb').read().decode('utf-8'); crlf = '\r\n' in raw; t = raw.replace('\r\n', '\n')
    for old, new in pairs:
        assert t.count(old) == 1, (path, old[:60], t.count(old))
        t = t.replace(old, new)
    if crlf: t = t.replace('\n', '\r\n')
    open(path, 'wb').write(t.encode('utf-8')); print('patched', path)

STORY = r'''

# --- część 80: Sztolnia Prochmistrza
def powder_lever(pulled=False):
    """Dźwignia bramy-zamka: żelazna podstawa przy ścianie, mosiężne ramię, łańcuch w górę (przestawiona – ramię opuszczone)."""
    c = Canvas(32, 32)
    iron = ramp(hx('#5f605d'), 5, 0.36)
    brass = ramp(hx('#b48a3c'), 5, 0.38)
    c.shadow(16, 28, 9, 2, 80)
    c.rect(10, 22, 21, 27, iron[1]); c.hline(10, 21, 22, iron[3]); c.hline(10, 21, 27, iron[0])
    c.rect(13, 19, 18, 22, iron[2]); c.px(13, 19, iron[3])
    for y in range(1, 18, 2):
        c.px(24, y, iron[3] if y % 4 == 1 else iron[1]); c.px(25, y + 1, iron[2])
    if pulled:
        c.thick(16, 20, 26, 26, brass[1], 3); c.line(16, 19, 26, 25, brass[3])
        c.blob(27, 26, 2.5, 2.5, brass); c.line(24, 17, 25, 24, iron[2])
    else:
        c.thick(16, 20, 21, 7, brass[1], 3); c.line(15, 19, 20, 7, brass[3])
        c.blob(21, 6, 2.5, 2.5, brass); c.line(22, 6, 24, 17, iron[2])
    c.px(15, 21, brass[4])
    c.outline(k=0.42)
    return c


def guild_agent_remains():
    """Zwłoki gnoma z cechu rusznikarzy: płaszcz z mosiężną naszywką, osmalona głowa, notes obok i smuga krwi."""
    c = Canvas(40, 32)
    cloak = ramp(hx('#4c5a6b'), 5, 0.36)
    skin = ramp(hx('#c79a7a'), 4, 0.32)
    c.line(2, 27, 12, 24, hx('#5a1d1a', 200)); c.line(3, 28, 12, 25, hx('#6e2420', 170))
    c.shadow(21, 27, 14, 3, 80)
    c.blob(21, 22, 10, 5, cloak)
    c.thick(12, 24, 6, 27, cloak[1], 3); c.thick(30, 22, 35, 26, cloak[1], 3)
    c.blob(33, 18, 4, 3.5, skin); c.px(32, 16, hx('#2a201c')); c.px(35, 16, hx('#2a201c'))
    c.ellipse(33, 15, 3.5, 1.5, hx('#2f2723'))
    c.blob(19, 21, 2, 2, ramp(hx('#c8a24c'), 4, 0.35))
    c.ellipse(24, 20, 1.6, 1.2, hx('#7a1f1a'))
    c.rect(4, 15, 10, 20, hx('#2d2a24')); c.rect(5, 16, 9, 19, hx('#d8c9a2')); c.hline(5, 9, 17, hx('#6a5f4c'))
    c.line(11, 19, 14, 17, hx('#e0c070'))
    c.outline(k=0.4)
    return c


def powder_still(strong=False):
    """Miedziany kocioł z wyciągiem nasennym na trójnogu, żar pod spodem i rura znikająca w posadzce."""
    c = Canvas(32, 40)
    copper = ramp(hx('#b06a3e'), 5, 0.4)
    iron = ramp(hx('#4f504e'), 4, 0.35)
    c.shadow(16, 37, 11, 2, 80)
    for x0, x1 in ((9, 7), (23, 25), (16, 16)):
        c.line(x0, 28, x1, 37, iron[1])
    c.rect(11, 31, 21, 34, iron[0]); c.hline(12, 20, 32, hx('#ff7a2a')); c.px(14, 33, hx('#ffd060')); c.px(18, 33, hx('#ffb040'))
    c.blob(16, 23, 9, 7, copper)
    c.ellipse(16, 17, 7, 2, copper[3]); c.hline(10, 22, 18, copper[1])
    c.thick(16, 16, 16, 9, copper[1], 3); c.thick(16, 9, 27, 9, copper[1], 3); c.thick(27, 9, 27, 36, copper[1], 3)
    c.line(15, 15, 15, 9, copper[3]); c.line(16, 8, 27, 8, copper[3]); c.line(28, 9, 28, 36, copper[3])
    c.rect(25, 18, 29, 20, iron[2])
    mist = (220, 225, 210, 120) if strong else (200, 205, 195, 70)
    for x, y, r in ((12, 12, 2), (9, 8, 2.5), (13, 5, 1.8)):
        c.ellipse(x, y, r, r * 0.8, mist)
    c.outline(k=0.4)
    return c


def powder_plaque():
    """Bazaltowa płyta przy wejściu do korytarza rusznic z wyrytym napisem i kreskami liczonych kroków."""
    c = Canvas(32, 32)
    stone = ramp(hx('#4a4542'), 5, 0.36)
    c.shadow(16, 28, 9, 2, 80)
    c.poly([(8, 27), (8, 9), (11, 6), (21, 6), (24, 9), (24, 27)], stone[1])
    c.poly([(10, 26), (10, 10), (12, 8), (20, 8), (22, 10), (22, 26)], stone[2])
    ink = hx('#c9b27a')
    for y in (11, 14, 17):
        c.hline(12, 20, y, ink if y != 14 else mul(ink, 0.8))
    for x in range(12, 21, 2):
        c.vline(x, 20, 23, stone[4])
    c.px(20, 24, stone[0])
    c.outline(k=0.42)
    return c


def powder_props():
    return {
        'powder_lever': powder_lever(), 'powder_lever_pulled': powder_lever(True),
        'guild_agent_remains': guild_agent_remains(), 'powder_still': powder_still(), 'powder_plaque': powder_plaque(),
    }
'''

patch('story_props.py', [
    ("from core import Canvas, R, hx, ramp\n", "from core import Canvas, R, hx, ramp, mul\n"),
    ("        'arena_gate': arena_gate(),\n    }\n", "        'arena_gate': arena_gate(),\n    } | powder_props()\n"),
])
# funkcje dopisane na końcu pliku (przed build nie trzeba – powder_props wołane w chwili budowania)
raw = open('story_props.py', 'rb').read().decode('utf-8'); crlf = '\r\n' in raw
t = raw.replace('\r\n', '\n').rstrip('\n') + STORY
if crlf: t = t.replace('\n', '\r\n')
open('story_props.py', 'wb').write(t.encode('utf-8'))

patch('objects.py', [
    ("TRAP_KINDS = ('spikes', 'darts', 'gas', 'fire', 'lightning', 'frost', 'acid', 'snare', 'rockfall')",
     "TRAP_KINDS = ('spikes', 'darts', 'gas', 'fire', 'lightning', 'frost', 'acid', 'snare', 'rockfall', 'musket')"),
    ("""    elif kind == 'rockfall':""", """    elif kind == 'musket':
        # samopał: płyta z linką i wylot lufy we wnęce ściany (Sztolnia Prochmistrza)
        _plate(c, (88, 84, 82, 255))
        wire = (196, 186, 150, 255)
        c.line(3, 18, 28, 21, wire); c.px(3, 17, wire); c.px(28, 20, wire)
        brass = ramp((176, 138, 62, 255), 4, 0.35)
        c.rect(23, 6, 30, 10, (44, 40, 38, 255)); c.hline(24, 30, 6, brass[2]); c.hline(24, 30, 10, brass[0])
        c.ellipse(23, 8, 1.6, 1.6, (14, 12, 12, 255))
        c.px(20, 7, (214, 206, 190, 170)); c.px(18, 6, (200, 196, 186, 120)); c.px(17, 8, (190, 186, 178, 90))
    elif kind == 'rockfall':"""),
])

patch('tiles.py', [
    ("""    elif tid == 'crypt_floor':""", """    elif tid == 'rivet_plate':
        # część 80: żelazne płyty z mosiężnymi nitami w narożach (bezpieczna ścieżka w korytarzu rusznic)
        slabs(c, col, rng, v, 16, 0.55, cracks=False)
        brass = (196, 156, 72, 255); glint = (236, 206, 128, 255); shade = (96, 72, 40, 255)
        for by in (0, 16):
            for bx in (0, 16):
                for dx, dy in ((3, 3), (12, 3), (3, 12), (12, 12)):
                    x, y = bx + dx, by + dy
                    c.px(x, y, brass); c.px(x + 1, y, shade); c.px(x, y + 1, shade); c.px(x - 1, y - 1, glint)
    elif tid == 'crypt_floor':"""),
])
