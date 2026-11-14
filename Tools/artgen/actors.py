# Arthalion – postacie gracza i NPC.
import json, os
from core import *
from humanoid import Hum, dress, overlay, compose

from core import DATA

PROF = {
    'mercenary': dict(shirt='#8a8e96', style='chain', sleeve='#6a5a48', pants='#5a4632', boots='#3a2a1c', belt='#5a3a1e', weapon='sword', offhand='shield_round', offhand_col='#8a5a30'),
    'hunter':    dict(shirt='#5a6a38', style='leather', sleeve='#6a5a38', pants='#5a4632', boots='#4a3424', belt='#3a2a18', weapon='bow', back='quiver', cloak='#3e4a2a'),
    'priest':    dict(shirt='#e8e2d0', style='robe', sleeve='#e0d8c4', pants='#d8d0bc', boots='#8a6a48', trim='#d8b040', weapon='staff_holy', belt='#c8a040'),
    'wildmage':  dict(shirt='#3a3a6a', style='robe', sleeve='#34345e', pants='#2a2a48', boots='#2a2020', weapon='staff_orb', cloak='#2a2448', belt='#5a3a2a'),
    'alchemist': dict(shirt='#6a5a8a', style='apron', trim='#b8a888', sleeve='#5a4a78', pants='#4a3a2a', boots='#3a2a1c', weapon='flask', offhand='flask', belt='#5a3a1e'),
    'smuggler':  dict(shirt='#3a3634', style='leather', sleeve='#2e2a28', pants='#2a2624', boots='#1e1a18', weapon='dagger', offhand='dagger', cloak='#24201e', belt='#5a3a1e'),
    'blacksmith': dict(shirt='#6a4a30', style='apron', trim='#5a3a22', bare_arms=True, pants='#4a3a2a', boots='#2e2218', belt='#3a2a18', weapon='hammer'),
    'general':   dict(shirt='#4a6080', style='tunic', sleeve='#425674', pants='#5a4a3a', boots='#3e2c1e', belt='#5a3a1e', weapon='sword', back='backpack'),
}

ROLE = {
    'villager':     dict(shirt='#8a7650', pants='#5a4a38', boots='#4a3424', belt='#5a3a1e'),
    'refugee':      dict(shirt='#6a6258', style='rags', pants='#4a4440', boots='#3a3028'),
    'guard':        dict(shirt='#90949c', style='chain', sleeve='#7a7e86', trim='#a03030', pants='#4a3a2c', boots='#2e2218', hat='kettle', hat_col='#8a8e96', weapon='spear', offhand='shield_kite', offhand_col='#9a2a2a'),
    'captain':      dict(shirt='#2a3e6a', style='coat', trim='#d8b040', sleeve='#2a3a60', pants='#3a3028', boots='#2a1e14', hat='tricorn', hat_col='#2a2a30', weapon='sword'),
    'innkeeper':    dict(shirt='#d8d0c0', style='apron', trim='#f0ece0', sleeve='#d0c8b4', pants='#5a4632', boots='#3e2c1e', weapon='mug'),
    'smith':        dict(shirt='#6a4a30', style='apron', trim='#5a3a22', bare_arms=True, pants='#4a3a2a', boots='#2e2218', weapon='hammer'),
    'merchant':     dict(shirt='#3a6a4a', style='coat', trim='#d8b040', sleeve='#346044', pants='#4a3a2a', boots='#3e2c1e', hat='cap', hat_col='#6a2a3a', weapon='coins'),
    'alchemist':    dict(shirt='#5a4a7a', style='apron', trim='#b8a888', pants='#3a2e24', boots='#2e2218', hat='goggles', weapon='flask'),
    'herbalist':    dict(shirt='#5a7a40', style='robe', sleeve='#52703a', pants='#4a5a30', boots='#4a3424', belt='#6a4a2a', weapon='basket'),
    'priest':       dict(shirt='#ece6d4', style='robe', sleeve='#e2dac6', pants='#d8d0bc', boots='#8a6a48', trim='#d8b040', belt='#c8a040', weapon='staff_holy'),
    'stablemaster': dict(shirt='#7a5a3a', style='leather', sleeve='#d8d0c0', pants='#4a3a2a', boots='#2e2218', hat='cap', hat_col='#5a4a30', weapon='pitchfork'),
    'trainer':      dict(shirt='#9a7a50', style='leather', sleeve='#8a6a44', pants='#4a3a2a', boots='#2e2218', belt='#3a2a18', weapon='sword', back='sword_back'),
    'noble':        dict(shirt='#6a1e2a', style='coat', trim='#e0c060', sleeve='#5e1a26', pants='#2a2230', boots='#1e1a18', cape='#2a3a7a', cape_trim='#e8e0d0'),
    'king':         dict(shirt='#7a1e22', style='coat', trim='#e0c060', sleeve='#701a20', pants='#2a2230', boots='#1e1a18', cape='#a01e28', cape_trim='#f0ece0', hat='crown'),
    'hunter':       dict(shirt='#5a6a38', style='leather', sleeve='#6a5a38', pants='#5a4632', boots='#4a3424', belt='#3a2a18', weapon='bow', back='quiver', hat='feather_cap', hat_col='#4a5a30'),
    'druid':        dict(shirt='#5a4a30', style='robe', sleeve='#52442c', pants='#4a3e28', boots='#3a2a1c', hat='hood', hat_col='#4a6a3a', weapon='antler_staff', belt='#6a8a4a'),
    'bandit':       dict(shirt='#5a4a3a', style='leather', pants='#3e342a', boots='#2a2018', hat='bandana', hat_col='#7a2a2a', weapon='axe'),
    'cultist':      dict(shirt='#2a2030', style='robe', pants='#1e1a22', boots='#1a1418', hat='hood_dark', hat_col='#2a2232', weapon='dagger', trim='#6a2a8a'),
}

# --------------------------------------------------------------------------- ubiór postaci gracza (kreator: „Ubiór”)
# Każdy wariant zmienia barwy i dodatki stroju profesji, ale zostawia jej krój (kolczuga, szata, fartuch) i broń –
# postać nadal widać, kim jest. Grafiki: body_pc_<rasa>_<profesja>_<płeć>[_<ubiór>] (domyślny – bez dopisku).
# Core/Looks.cs ma tę samą listę (Outfits).
OUTFITS = ['prof', 'travel', 'dark', 'festive', 'fur']
GARMENTS = ('shirt', 'sleeve', 'pants', 'boots', 'cloak', 'skirt')


def _hex(c):
    return '#%02x%02x%02x' % tuple(int(v) for v in c[:3])


def _blend(o, key, target, t):
    if o.get(key):
        o[key] = _hex(mix(hx(o[key]), hx(target), t))


def outfit_variant(o, kind):
    """Strój profesji o w wariancie kind (słownik dla dress)."""
    o = dict(o)
    metal = o.get('style') in ('chain', 'plate')
    if kind == 'travel':      # podróżny: barwy ziemi, płaszcz z wełny
        for k, tgt, t in (('shirt', '#6a5a3a', 0.55), ('sleeve', '#5e5034', 0.6), ('pants', '#4e4030', 0.7), ('boots', '#3a2a1c', 0.6), ('skirt', '#5a4a34', 0.6)):
            if not (metal and k == 'shirt'):
                _blend(o, k, tgt, t)
        o['cloak'] = '#5a4a32' if not o.get('cloak') else _hex(mix(hx(o['cloak']), hx('#5a4a32'), 0.6))
        o['belt'] = '#4a3420'
    elif kind == 'dark':      # ciemny: czerń i grafit, ciemny płaszcz
        for k in GARMENTS:
            if o.get(k):
                o[k] = _hex(mix(mul(hx(o[k]), 0.5), hx('#22202a'), 0.45))
        if metal:
            o['shirt'] = '#4a4c54'
        o['cloak'] = '#1c1a22'
        o['belt'] = '#2a2220'
        if o.get('style') == 'apron':      # fartuch: obszycie to sam fartuch – ciemna skóra zamiast szarego płótna
            o['trim'] = _hex(mix(mul(hx(o['trim']), 0.55), hx('#2a2220'), 0.35))
        elif o.get('trim'):
            o['trim'] = '#8a8a96'
    elif kind == 'festive':   # odświętny: głęboki kolor, złote obszycia
        main = '#2a3a6a' if o.get('style') == 'robe' else '#6a1e2a'
        if not metal:
            o['shirt'] = main
        o['sleeve'] = _hex(mul(hx(main), 0.9))
        o['pants'] = '#2a2230'; o['boots'] = '#1e1a18'
        if o.get('skirt'):
            o['skirt'] = _hex(mul(hx(main), 0.85))
        o['trim'] = '#ece4d0' if o.get('style') == 'apron' else '#e0c060'   # fartuch odświętny – bielony len
        o['belt'] = '#c8a040'
        if o.get('cloak'):
            o['cloak'] = '#24203a' if main == '#2a3a6a' else '#3a1018'
    elif kind == 'fur':       # futra: ciepłe skóry, futrzany płaszcz
        for k, tgt, t in (('shirt', '#7a5a3a', 0.4), ('sleeve', '#8a6a48', 0.55), ('pants', '#4a3a2a', 0.6), ('boots', '#6a5038', 0.7), ('skirt', '#6a5038', 0.5)):
            if not (metal and k == 'shirt'):
                _blend(o, k, tgt, t)
        o['cloak'] = '#8a6a48'
        o['trim'] = o.get('trim') or '#d8ccb0'
        o['belt'] = '#3a2a18'
    return o


RACE_TWEAK = {
    'dwarf': dict(beard='full'),
    'gnome': dict(),
    'drimhar': dict(),
}


def race_info():
    races = {r['id']: r for r in json.load(open(os.path.join(DATA, 'races.json')))}
    return races


# wygląd składany w grze (Core/Looks.cs ma te same listy)
HAIR_STYLES = ['short', 'bald', 'long', 'braids', 'ponytail', 'bun', 'bob', 'mohawk', 'wild']
BEARDS = ['stubble', 'mustache', 'short', 'full', 'long', 'braided']
MARKS = ['scar', 'warpaint', 'tattoo', 'freckles']
RACES = ('human', 'elf', 'halfelf', 'dwarf', 'gnome', 'drimhar')
# kobiety w rolach cywilnych noszą spódnice – sylwetka od razu czytelna
FEMALE_DRESS = {
    'villager': dict(shirt='#7a5a6a', skirt='#6a4a5a'),
    'innkeeper': dict(skirt='#6a4a3a'),
    'merchant': dict(skirt='#2e5a3e'),
    'noble': dict(skirt='#4e1620'),
    'king': dict(skirt='#5a1418'),
    'refugee': dict(skirt='#5a544c'),
    'stablemaster': dict(skirt='#5a4632'),
}


def default_hair(race, female):
    if female:
        return 'braids' if race == 'dwarf' else 'long'
    return 'short'


def default_beard(race, female):
    if female:
        return None
    return {'dwarf': 'full', 'drimhar': 'braided', 'gnome': 'short'}.get(race)


def make_humanoid(race, female, outfit, skin, hair, seed, hair_style=None, beard=None, layers=False, role=None):
    hs = hair_style or default_hair(race, female)
    if beard is None:
        beard = default_beard(race, female)
    h = Hum(race, female, skin, hair, hs, beard, seed)
    o = dict(outfit)
    if female and role in FEMALE_DRESS:
        o.update(FEMALE_DRESS[role])
    if race == 'drimhar':
        # olbrzymy w mamucich futrach
        if o.get('style') not in ('robe', 'coat'):
            o['shirt'] = mix(hx(o.get('shirt', '#7a6a50')), hx('#8a6a48'), 0.5)
    return dress(h, o, layers)


def save_strip(under, over, name):
    """Spód i wierzch obok siebie w jednym pliku (szerokość 64) – mniej plików w Unity."""
    from PIL import Image
    hgt, w = under.shape[0], under.shape[1]
    im = Image.new('RGBA', (w * 2, hgt), (0, 0, 0, 0))
    im.paste(Image.fromarray(under, 'RGBA'), (0, 0))
    im.paste(Image.fromarray(over, 'RGBA'), (w, 0))
    d = os.path.join(OUT, 'actors')
    os.makedirs(d, exist_ok=True)
    im.save(os.path.join(d, name + '.png'))


def save_arr(a, name):
    from PIL import Image
    d = os.path.join(OUT, 'actors')
    Image.fromarray(a, 'RGBA').save(os.path.join(d, name + '.png'))


def build():
    races = race_info()
    n = 0
    d = os.path.join(OUT, 'actors')
    # dawne gotowe sprite'y mieszkańców (jedna płeć na rolę) – zastąpione składanym wyglądem
    for f in os.listdir(d):
        if f.startswith('npc_') and f.endswith('.png'):
            os.remove(os.path.join(d, f))
    for rid in RACES:
        r = races[rid]
        skin, hair = r['skinColors'][0], r['hairColors'][0]
        # postać gracza: gotowy wygląd domyślny (zapas) + warstwy do składania
        for prof, o in PROF.items():
            for g in ('m', 'f'):
                c = make_humanoid(rid, g == 'f', o, skin, hair, 'pc' + rid + prof + g)
                c.save('actors', 'pc_%s_%s_%s' % (rid, prof, g)); n += 1
                u, ov, _ = make_humanoid(rid, g == 'f', o, skin, hair, 'pc' + rid + prof + g, layers=True)
                save_strip(u, ov, 'body_pc_%s_%s_%s' % (rid, prof, g)); n += 1
                for kind in OUTFITS[1:]:
                    u, ov, _ = make_humanoid(rid, g == 'f', outfit_variant(o, kind), skin, hair, 'pc' + rid + prof + g, layers=True)
                    save_strip(u, ov, 'body_pc_%s_%s_%s_%s' % (rid, prof, g, kind)); n += 1
        # mieszkańcy: każda rola w obu płciach
        for role, o in ROLE.items():
            for g in ('m', 'f'):
                u, ov, _ = make_humanoid(rid, g == 'f', o, skin, hair, 'npc' + rid + role + g, layers=True, role=role)
                save_strip(u, ov, 'body_npc_%s_%s_%s' % (rid, role, g)); n += 1
        # nakładki: fryzury, zarost, znaki na twarzy
        for st in HAIR_STYLES:
            save_arr(overlay(rid, hair, st), 'hair_%s_%s' % (rid, st)); n += 1
        for bd in BEARDS:
            save_arr(overlay(rid, hair, 'none', bd), 'beard_%s_%s' % (rid, bd)); n += 1
        for mk in MARKS:
            save_arr(overlay(rid, hair, 'none', None, mk), 'mark_%s_%s' % (rid, mk)); n += 1
    return n


if __name__ == '__main__':
    print(build())


# --------------------------------------------------------------------------- podgląd złożonego wyglądu (jak LookSprites w grze)
EYE_COLORS = {'brown': '#281e1e', 'blue': '#3a64b4', 'green': '#2e8040', 'grey': '#7a828c', 'amber': '#b47a1e', 'violet': '#7a3aa0'}


def _load(name):
    import numpy as np
    from PIL import Image
    p = os.path.join(OUT, 'actors', name + '.png')
    return np.array(Image.open(p).convert('RGBA')) if os.path.exists(p) else None


def _recolor(a, mp):
    if not mp:
        return a
    a = a.copy()
    for (src, dst) in mp.items():
        m = (a[:, :, 3] > 0) & (a[:, :, 0] == src[0]) & (a[:, :, 1] == src[1]) & (a[:, :, 2] == src[2])
        a[m, 0], a[m, 1], a[m, 2] = dst[0], dst[1], dst[2]
    return a


def _cmap(colors, idx):
    from humanoid import unity_shade
    if not colors or idx <= 0:
        return {}
    a, b = hx(colors[0]), hx(colors[min(idx, len(colors) - 1)])
    return {a[:3]: b[:3], unity_shade(a)[:3]: unity_shade(b)[:3]}


def compose_look(lk, races=None):
    """lk: słownik jak Look w grze (race, body, skin, hair, style, beard, eyes, mark, hide) → tablica RGBA."""
    races = races or race_info()
    rd = races[lk['race']]
    strip = _load('body_' + lk['body'])
    if strip is None:
        return None
    w = strip.shape[1] // 2
    under, over = strip[:, :w], strip[:, w:]
    under = _recolor(under, _cmap(rd['skinColors'], lk.get('skin', 0)))
    if lk.get('eyes', 'brown') != 'brown':
        under = _recolor(under, {(40, 30, 30): hx(EYE_COLORS[lk['eyes']])[:3]})
    hm = _cmap(rd['hairColors'], lk.get('hair', 0))
    ovs = []
    if lk.get('mark', 'none') != 'none':
        ovs.append(_load('mark_%s_%s' % (lk['race'], lk['mark'])))
    if not lk.get('hide'):
        if lk.get('style', 'short') != 'bald':
            ovs.append(_recolor(_load('hair_%s_%s' % (lk['race'], lk.get('style', 'short'))), hm))
        if lk.get('beard', 'none') != 'none':
            ovs.append(_recolor(_load('beard_%s_%s' % (lk['race'], lk['beard'])), hm))
    return compose(under, over, ovs)


def write_fixture(path):
    """Zestaw do CoreTest: warstwy kilku postaci i oczekiwany wynik złożenia (Looks.Build w C# ma dać to samo co tu)."""
    import base64
    races = race_info()
    looks = [
        dict(race='human', body='pc_human_mercenary_m', skin=2, hair=3, style='mohawk', beard='full', eyes='blue', mark='scar', hide=False),
        dict(race='elf', body='npc_elf_priest_f', skin=1, hair=2, style='bun', beard='none', eyes='violet', mark='none', hide=False),
        dict(race='drimhar', body='npc_drimhar_guard_m', skin=1, hair=1, style='bald', beard='braided', eyes='grey', mark='warpaint', hide=False),
        dict(race='dwarf', body='npc_dwarf_cultist_f', skin=3, hair=4, style='braids', beard='none', eyes='amber', mark='tattoo', hide=True),
        dict(race='gnome', body='pc_gnome_alchemist_f', skin=0, hair=0, style='long', beard='none', eyes='brown', mark='freckles', hide=False),
    ]
    layers = {}
    def add(name):
        a = _load(name)
        if a is not None and name not in layers:
            layers[name] = dict(w=int(a.shape[1]), h=int(a.shape[0]), px=base64.b64encode(a.tobytes()).decode())
    out = []
    for lk in looks:
        add('body_' + lk['body'])
        for nm in ('hair_%s_%s' % (lk['race'], lk['style']), 'beard_%s_%s' % (lk['race'], lk['beard']), 'mark_%s_%s' % (lk['race'], lk['mark'])):
            add(nm)
        res = compose_look(lk, races)
        out.append(dict(look=lk, w=int(res.shape[1]), h=int(res.shape[0]), expected=base64.b64encode(res.tobytes()).decode()))
    json.dump(dict(layers=layers, cases=out), open(path, 'w'))
    return len(out)
