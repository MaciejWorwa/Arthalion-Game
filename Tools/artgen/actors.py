# Arthalion – postacie gracza i NPC.
import json, os
from core import *
from humanoid import Hum, dress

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

RACE_TWEAK = {
    'dwarf': dict(beard='full'),
    'gnome': dict(),
    'drimhar': dict(),
}


def race_info():
    races = {r['id']: r for r in json.load(open(os.path.join(DATA, 'races.json')))}
    return races


def make_humanoid(race, female, outfit, skin, hair, seed, hair_style=None, beard=None):
    hs = hair_style or ('long' if female else 'short')
    if race == 'dwarf':
        if female:
            hs = hair_style or 'braids'
        else:
            beard = beard or 'full'
    if race == 'drimhar' and not female:
        beard = beard or 'braided'
    if race == 'gnome' and not female and beard is None:
        beard = 'short'
    h = Hum(race, female, skin, hair, hs, beard, seed)
    o = dict(outfit)
    if female and o.get('style') in ('tunic', 'leather', 'chain') and race != 'dwarf':
        o.setdefault('skirt', None)
    if race == 'drimhar':
        # olbrzymy w mamucich futrach
        if o.get('style') not in ('robe', 'coat'):
            o['shirt'] = mix(hx(o.get('shirt', '#7a6a50')), hx('#8a6a48'), 0.5)
    return dress(h, o)


def build():
    races = race_info()
    n = 0
    # postać gracza – kolory skóry/włosów = pierwsze z listy rasy (silnik przemalowuje)
    for rid in ('human', 'elf', 'halfelf', 'dwarf', 'gnome', 'drimhar'):
        r = races[rid]
        for prof, o in PROF.items():
            for g in ('m', 'f'):
                c = make_humanoid(rid, g == 'f', o, r['skinColors'][0], r['hairColors'][0], 'pc' + rid + prof + g)
                c.save('actors', 'pc_%s_%s_%s' % (rid, prof, g)); n += 1
    # NPC wg rasy i roli
    for rid in ('human', 'elf', 'halfelf', 'dwarf', 'gnome', 'drimhar'):
        r = races[rid]
        for role, o in ROLE.items():
            rng = R('npc' + rid + role)
            skin = r['skinColors'][rng.randrange(len(r['skinColors']))]
            hair = r['hairColors'][rng.randrange(len(r['hairColors']))]
            female = role in ('herbalist',) or (role in ('villager', 'merchant', 'alchemist', 'innkeeper', 'noble', 'priest') and rng.random() < 0.4)
            if role == 'king' and rid == 'elf':
                female = True
            c = make_humanoid(rid, female, o, skin, hair, 'npc' + rid + role)
            c.save('actors', 'npc_%s_%s' % (rid, role)); n += 1
        # druga wersja wieśniaka (kobieta)
    for rid in ('human', 'elf', 'halfelf', 'dwarf', 'gnome', 'drimhar'):
        r = races[rid]
        c = make_humanoid(rid, True, dict(ROLE['villager'], shirt='#7a5a6a', skirt='#6a4a5a'), r['skinColors'][1], r['hairColors'][1 % len(r['hairColors'])], 'npcf' + rid)
        c.save('actors', 'npc_%s_villager_f' % rid); n += 1
    return n


if __name__ == '__main__':
    print(build())
