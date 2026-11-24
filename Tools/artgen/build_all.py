# Arthalion – generuje całą grafikę do Assets/Resources/Arthalion/Sprites.
# Użycie:  python build_all.py   (wymaga: pip install pillow numpy)
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from core import DATA, OUT
import core, tiles, features, objects, actors, monsters, items, icons, autotile, animframes, ship, settlement_art

def L(n):
    return json.load(open(os.path.join(DATA, n), encoding='utf-8'))

if __name__ == '__main__':
    T = L('tiles.json')
    print('kafle', tiles.build(T))
    print('cechy terenu', features.build(T))
    print('obiekty', objects.build(L('plants.json')))
    settlement_art.build_objects()
    print('pokład statku', ship.build())
    core.SHADOWS[0] = False   # cień pod istotami rysuje silnik
    print('postacie', actors.build())
    print('potwory', monsters.build(L('monsters.json')))
    core.SHADOWS[0] = True
    print('przedmioty', items.build(L('items.json')))
    print('ikony/ui/fx/mapa', icons.build(L('abilities.json')))
    print('autokafle (ściany, skały, drzwi)', autotile.build(T))
    print('klatki animacji (wiatr, płomienie)', animframes.build())
    print('klatki animacji smoków', animframes.build_dragons())
    print('arkusze animacji lotu', animframes.build_flights())
    src = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'WorldMap_source.jpg')
    if os.path.exists(src):
        print('mapa świata', icons.world_map(src, os.path.join(OUT, 'world'), 3456))
