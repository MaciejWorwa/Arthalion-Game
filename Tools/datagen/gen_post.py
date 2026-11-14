# dodatki łączące pliki: miecze Równych Żywiołom, księgi z Literatury, Fałszywe Znamię, nóż do rzucania, księgi w lokacjach
import json
import os
from common import OUT
D=OUT + os.sep
def load(name):
    with open(D + name + ".json", encoding="utf-8") as source:
        return json.load(source)

def save(name, data):
    with open(D + name + ".json", "w", encoding="utf-8") as output:
        json.dump(data, output, ensure_ascii=False, indent=1)
items=load("items"); ids={i["id"] for i in items}
def add(i):
    if i["id"] not in ids: items.append(i); ids.add(i["id"])
# Miecze Równych Żywiołom powstają tu, już po wyliczeniu materiału i wytrzymałości w gen_items.py – stąd liczymy je tak samo jak tam
# (miecz 120 × Czerwona Stal 1,9 × legendarny 2 × 1,3 jak Lodowy Kat i Ostrze Burzy). Bez wytrzymałości gra traktowała je
# jak niezniszczalne artefakty: bez ulepszeń, run i naprawy.
ROWNY_DUR = int(round(120 * 1.9 * 2.0 * 1.3 / 5.0) * 5)
for el,nm,t in [("fire","ognia","fire"),("ice","lodu","ice"),("water","wody","water"),("earth","ziemi","earth"),("air","powietrza","air")]:
    add({"id":"rowny_sword_"+el,"material":"red_steel","durability":ROWNY_DUR,"name":"Miecz "+nm+" Równego Żywiołom","desc":"Miecz paladyna Erwina Żelaznorękiego, w którym zaklęto żywioł. Jeden z pięciu.","type":"weapon","slot":"weapon","value":900,"weight":1.6,"stack":1,"rarity":"legendary","weapon":{"min":9,"max":16,"type":t,"cls":"sword","range":1,"acc":6,"crit":5,"armorPen":0.2},"mods":{"spell_"+el:0.15,"resist_"+t:0.2},"icon":"rowny_sword_"+el,"set":"rowni","wiki":"Równi Żywiołom"})
add({"id":"fake_mark","name":"Fałszywe Znamię","desc":"Tatuaż imitujący znak kapłański.","type":"misc","value":0,"weight":0,"stack":1})
for b in load("books"):
    add({"id":b["id"],"name":"Księga: "+b["title"],"desc":"Opowieść z Arthalionu. Przeczytaj (użyj).","type":"book","value":25,"weight":0.5,"stack":1,"rarity":"uncommon","use":{"consumed":False},"icon":"lore_book","wiki":b["wiki"]})
save("items",items)
ab=load("abilities"); aids={a["id"] for a in ab}
if "throw_knife_item" not in aids:
    ab.append({"id":"throw_knife_item","name":"Rzut nożem","desc":"Ciskasz wyważonym nożem.","kind":"throw","target":"enemy","range":6,"damage":{"min":4,"max":9,"type":"pierce"},"hostileMagic":False,"projectile":"knife","effects":[{"status":"bleed","duration":3,"chance":0.3,"power":1}]})
save("abilities",ab)
locs=load("locations")
books={"kaldorn":["book:lit_wierzba","book:lit_rowni"],"hebanowe_moczary":["book:lit_usmiech"],"szary_jezyk":["book:lit_szary"],"plemiona_murahinow":["book:lit_proba"],"wzgorza_kurhanow":["book:lit_burza"],"zlota_przystan":["book:lit_grzbiet"],"elonhall":["book:lit_grzbiet"]}
for l in locs:
    for b in books.get(l["id"],[]):
        if b not in l["features"]: l["features"].append(b)
save("locations",locs)
shops=load("shops")
for s in shops:
    if s["id"] in ("academy","temple","general"):
        for b in ["lit_rowni","lit_wierzba","lit_szary","lit_grzbiet","lit_proba","lit_usmiech","lit_burza"]:
            if not any(x["item"]==b for x in s["stock"]): s["stock"].append({"item":b,"chance":0.15 if s["id"]!="academy" else 0.5,"min":1,"max":1})
save("shops",shops)
print("post ok", len(items), len(ab))
