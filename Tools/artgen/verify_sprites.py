import json, os
from core import OUT
from core import DATA
D=DATA+os.sep
L=lambda f: json.load(open(D+f, encoding='utf-8'))
need=[]
for t in L('tiles.json'): need.append(('tiles', t.get('sprite') or t['id']))
for m in L('monsters.json'):
    need.append(('actors', m.get('sprite') or m['id']))
    if m.get('projectile'): need.append(('fx', m['projectile']))
for p in L('plants.json'): need.append(('objects', p.get('sprite') or 'plant_'+p['id']))
for location in L('locations.json'):
    for prop in location.get('storyObjects', []):
        need.append(('objects', prop['sprite']))
for i in L('items.json'): need.append(('items', i.get('icon') or i['id']))
for a in L('abilities.json'):
    need.append(('icons', a.get('icon') or 'ab_'+a['id']))
    if a.get('projectile'): need.append(('fx', a['projectile']))
# postacie składane z warstw (Core/Looks.cs): ciała w obu płciach, fryzury, zarost, znaki na twarzy
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from actors import HAIR_STYLES, BEARDS, MARKS, ROLE, OUTFITS
races=['human','elf','halfelf','dwarf','gnome','drimhar']
for n in L('npcs.json'):
    role = n.get('role','villager'); role = role if role in ROLE else 'villager'
    need.append(('actors', 'body_npc_%s_%s_%s'%(n.get('race','human'), role, n.get('gender','m'))))
for r in races:
    for p in [x['id'] for x in L('professions.json')]:
        for g in 'mf':
            need.append(('actors','pc_%s_%s_%s'%(r,p,g))); need.append(('actors','body_pc_%s_%s_%s'%(r,p,g)))
            for of in OUTFITS[1:]: need.append(('actors','body_pc_%s_%s_%s_%s'%(r,p,g,of)))
    for role in ROLE:
        for g in 'mf': need.append(('actors','body_npc_%s_%s_%s'%(r,role,g)))
    for st in HAIR_STYLES: need.append(('actors','hair_%s_%s'%(r,st)))
    for bd in BEARDS: need.append(('actors','beard_%s_%s'%(r,bd)))
    for mk in MARKS: need.append(('actors','mark_%s_%s'%(r,mk)))
for o in ['altar_vinri','altar_tigarus','altar_pansus','altar_buaan','altar_orillan','altar_kainer','lectern','campfire','chest','chest_open','trunk','trunk_open','strongbox','strongbox_open','dresser','dresser_open','wardrobe','wardrobe_open','door_wood','door_wood_open','door_stone','door_stone_open','door_bars','door_bars_open','ore_vein','notice_board','well','bed','anvil','alchemy_table','lanar_sigil','stairs_down','stairs_up','stairs_out','cave_entrance','crypt_entrance','ruin_entrance','trap_hidden']+['trap_'+k for k in ['spikes','darts','gas','fire','lightning','frost','acid','snare','rockfall']]+['statue','soul_light_none','barrow_dug','skull_rack']+['sign_'+k for k in ['inn','smith','alchemist','herbalist','shop','stable','guild','generic']]+['soul_light_'+g for g in ['vinri','tigarus','pansus','buaan','orillan','kainer']]:
    need.append(('objects',o))
for f in ['arrow','bolt','orb','knife']: need.append(('fx',f))
for u in ['cursor','panel','panel_dark','button','button_hover','button_active','button_sel','slot']: need.append(('ui',u))
for k in ['capital','city','town','fort','village','port','ruin','camp','pass','special','dungeon','wild']: need.append(('world','node_'+k))
need += [('world','marker_player'),('world','marker_dest'),('items','gold')]
miss=[(c,n) for c,n in need if not os.path.exists(os.path.join(OUT,c,n+'.png'))]
if not os.path.exists(os.path.join(OUT,'world','WorldMap.jpg')): miss.append(('world','WorldMap'))
print('wymagane:',len(set(need)),'brak:',len(miss)); print(miss[:50])
tot=sum(len(fs) for _,_,fs in os.walk(OUT)); print('plików:',tot)
