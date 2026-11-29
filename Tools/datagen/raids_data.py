# -*- coding: utf-8 -*-
"""Napady na osady (część 66) – dane dla Core/GameRaids.cs, zapisywane do raids.json z gen_post.py.

monsters – skład na poziomie minLevel; wyżej gra mnoży liczbę napastników (do ×2).
origin – skąd przychodzą: edge (krawędź mapy, z dala od gracza), dock (nabrzeże), residents (zarażeni mieszkańcy).
night – tylko nocą. gold – podstawa nagrody od straży (×skala), rep – reputacja w królestwie osady.
"""

RAIDS = [
    {"id": "raid_spider_riders", "name": "Pajęczy jeźdźcy",
     "locations": ["czarny_brod"], "monsters": {"spider_rider": 2, "murahin": 2}, "minLevel": 9, "weight": 1,
     "announce": "Biją rogi! Pajęczy jeźdźcy Murahinów wpadają między domy.",
     "victory": "Ostatni pająk wierzga w pyle. Murahini, którzy przeżyli, uciekają na step.",
     "retreat": "Murahini zawracają pająki na step, ciągnąc za sobą łupy.",
     "gold": 120, "rep": 4},
    {"id": "raid_scorpion_riders", "name": "Skorpioni jeźdźcy",
     "locations": ["czarny_brod", "ashdath"], "monsters": {"scorpion_rider": 2, "murahin": 2}, "minLevel": 10, "weight": 1,
     "announce": "Piasek wzbija się nad drogą – to skorpioni jeźdźcy Murahinów! Strażnicy krzyczą, żeby zamykać drzwi.",
     "victory": "Ostatni skorpion zwija się w agonii. Napad odparty.",
     "retreat": "Skorpioni jeźdźcy odjeżdżają z workami łupów na grzbietach wierzchowców.",
     "gold": 130, "rep": 4},
    {"id": "raid_drimhar", "name": "Najazd Drimharów",
     "locations": ["tessedorn", "zelazny_fort", "jondur"], "monsters": {"drimhar_warrior": 2}, "minLevel": 10, "weight": 1.2,
     "announce": "Dobiega ryk rogów. Olbrzymi w mamucich futrach idą prosto na osadę!",
     "victory": "Ostatni olbrzym pada z mroźnym okrzykiem na ustach. Najazd odparty.",
     "retreat": "Drimharowie wycofują się na północ, niosąc zrabowane worki i beczki.",
     "gold": 130, "rep": 4},
    {"id": "raid_mammoth_riders", "name": "Mamuci jeźdźcy",
     "locations": ["tessedorn", "jondur"], "monsters": {"mammoth_rider": 1, "drimhar_warrior": 2}, "minLevel": 13, "weight": 1,
     "announce": "Ziemia drży. Na osadę idzie bojowy mamut z olbrzymem w siodle, a za nim piesi Drimharowie!",
     "victory": "Mamut pada z łoskotem, który słychać w całej osadzie. Najazd odparty.",
     "retreat": "Mamuci jeźdźcy zawracają na północ, a za nimi zostaje ślad połamanych płotów.",
     "gold": 200, "rep": 5},
    {"id": "raid_morgras", "name": "Wypad morgrasów",
     "locations": ["kazalfell", "jondur"], "monsters": {"morgras": 3, "morgras_rider": 1}, "minLevel": 9, "weight": 1,
     "announce": "Z ciemnej szczeliny wylewają się morgrasi, a przed nimi pędzi jeździec na wargulu!",
     "victory": "Ostatni morgras pada. Napad odparty, z głębi szczeliny dochodzi już tylko echo.",
     "retreat": "Morgrasi wracają pod ziemię, ciągnąc za sobą wory z węglem i rudą.",
     "gold": 120, "rep": 4},
    {"id": "raid_blood_feathers", "name": "Napad Krwawych Piór",
     "locations": ["cienista_skala"], "monsters": {"krwawe_piora_rider": 3, "goblin": 3, "goblin_archer": 1}, "minLevel": 6, "weight": 1,
     "announce": "Wrzask goblinów i tupot kurhańców – Krwawe Pióra napadają na osadę!",
     "victory": "Ostatni jeździec Krwawych Piór spada z siodła. Gobliny, które przeżyły, uciekają w step.",
     "retreat": "Krwawe Pióra odjeżdżają na Spękane Równiny, wymachując zrabowanymi garnkami i kurami.",
     "gold": 80, "rep": 3},
    {"id": "raid_mykari", "name": "Wybuch Mykari",
     "locations": ["veymark"], "origin": "residents", "monsters": {"mykari_host": 2}, "minLevel": 9, "weight": 1,
     "announce": "Ktoś krzyczy na ulicy. Mieszkańcy padają w drgawkach, a z ich ust sypią się zarodniki – Mykari wyszła z kanałów!",
     "victory": "Ostatni nosiciel pada. Strażnicy palą ciała i polewają bruk octem.",
     "retreat": "Nosiciele Mykari znikają w kanałach. Na ulicach zostają tylko zarodniki.",
     "gold": 120, "rep": 4},
    {"id": "raid_undead", "name": "Nocni goście z Rubieży",
     "locations": ["lipowy_gaj", "vanzir"], "night": True, "monsters": {"skeleton": 3, "skeleton_archer": 1, "ghoul": 1}, "minLevel": 6, "weight": 1,
     "announce": "Psy wyją, a w ciemności słychać stukot kości. Umarli z Rubieży idą na osadę!",
     "victory": "Ostatni z umarłych rozsypuje się na drodze. Ktoś zaczyna się głośno modlić.",
     "retreat": "Przed świtem umarli cofają się w stronę Rubieży, zostawiając zdeptane ogrody.",
     "gold": 80, "rep": 3},
    {"id": "raid_pirates", "name": "Napad piratów",
     "locations": ["winna_przystan", "vindil"], "night": True, "origin": "dock", "monsters": {"bandit": 3, "bandit_archer": 2}, "minLevel": 5, "weight": 1,
     "announce": "Przy nabrzeżu cumuje łódź bez świateł. Piraci wyskakują na brzeg z pochodniami!",
     "victory": "Ostatni pirat pada na pomost. Łódź odpływa pusta.",
     "retreat": "Piraci ładują łupy do łodzi i odpływają w ciemność.",
     "gold": 60, "rep": 3},
    {"id": "raid_wyvern", "name": "Wywerna nad dachami",
     "locations": ["aethren", "tharwern"], "monsters": {"wywerna": 1}, "minLevel": 9, "weight": 0.8,
     "announce": "Cień przesuwa się po dachach. Wywerna spada z nieba na osadę!",
     "victory": "Wywerna wali się na ziemię i już nie wstaje. Mieszkańcy wychodzą z domów.",
     "retreat": "Wywerna wzbija się w powietrze i odlatuje w stronę gór.",
     "gold": 90, "rep": 3},
]


def apply(load, save):
    save("raids", RAIDS)
