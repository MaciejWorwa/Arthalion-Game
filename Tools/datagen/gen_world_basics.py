from common import write, clean

config = {
 "currency": "talorów", "currencyShort": "tal.", "startYear": 1046, "startDayOfYear": 36, "startMinute": 480,
 "kmPerPixel": 0.4, "secondsPerTurn": 30, "maxLevel": 30, "startAttributePoints": 8, "maxStartAttribute": 10,
 "worldMapTexture": "WorldMap", "worldMapWidth": 3456, "worldMapHeight": 2784
}
write("config", config)

# ---------------- kafle ----------------
T = []
def g(id, name, color, walk=True, opaque=False, water=False, deep=False, cost=1.0, seasonal=False, indoor=False, hazard=None, sprite=None):
    T.append(clean({"id": id, "name": name, "color": color, "walk": walk, "opaque": opaque, "water": water, "deep": deep, "hazard": hazard, "moveCost": cost, "seasonal": seasonal, "indoor": indoor, "feature": False, "sprite": sprite}))
def f(id, name, color, walk=False, opaque=False, cost=1.0, allow_diagonal_past=None):
    T.append(clean({"id": id, "name": name, "color": color, "walk": walk, "opaque": opaque,
                    "moveCost": cost, "feature": True, "allowDiagonalPast": allow_diagonal_past}))
# podłoża
g("grass","trawa","#4f8a3a",seasonal=True); g("grass_lush","bujna trawa","#3f7d2e",seasonal=True); g("dry_grass","sucha trawa","#a59a4f")
g("leaf_litter","ściółka","#6b5a32",seasonal=True); g("gold_leaves","złote liście","#c9a43a"); g("moss","mech","#4a6b3a")
g("dirt","ziemia","#7a5c3a"); g("dirt_road","polna droga","#8f7048"); g("cobble","bruk","#7c7c80"); g("farmland","pole uprawne","#6e5030")
g("sand","piasek","#d9c58a"); g("desert_sand","piasek pustyni","#e3c27a"); g("red_sand","czerwony piasek","#c08050"); g("cracked_earth","spękana ziemia","#a07a50")
g("snow","śnieg","#e8eef4", cost=1.3); g("ice","lód","#bfe3f0", cost=1.2); g("tundra","tundra","#8c9a84")
g("mud","błoto","#4d3e2a", cost=1.6); g("peat","torf","#3a2e22", cost=1.3)
g("water_shallow","płytka woda","#3f7fb5", water=True, cost=2.0); g("swamp_water","bagienna woda","#3b5a3a", water=True, cost=2.2)
g("water_deep","głęboka woda","#24527d", water=True, deep=True, walk=False); g("black_water","czarna woda","#151a20", water=True, deep=True, walk=False)
g("rock_floor","skała","#6f6a66"); g("stone_floor","kamienna posadzka","#8a8580", indoor=True); g("wood_floor","deski","#8c6239", indoor=True)
g("temple_floor","posadzka świątyni","#a9a39a", indoor=True); g("sandstone_floor","posadzka z piaskowca","#c9ad7a", indoor=True)
g("carpet","dywan","#7a2a2a", indoor=True); g("cave_floor","dno jaskini","#4e4842"); g("crypt_floor","posadzka krypty","#555058")
g("ice_floor","lodowe dno","#a8cfe0", cost=1.2); g("basalt_floor","bazalt","#3a3434"); g("lava","lawa","#ff6a1a", walk=False, hazard="fire")
g("ash","popiół","#6b6662"); g("ash_dark","martwy popiół","#2c2a2e"); g("bridge","most","#7d5a36"); g("dock","pomost","#76552f")
g("bone_field","pole kości","#bdb5a0")
# obiekty/warstwa cech
f("tree_oak","dąb","#2f5a22", opaque=True, allow_diagonal_past=True)
f("tree_birch","brzoza","#5b7d3a", opaque=True, allow_diagonal_past=True)
f("tree_pine","sosna","#24452a", opaque=True, allow_diagonal_past=True)
f("tree_snow","ośnieżona jodła","#c8d8d0", opaque=True, allow_diagonal_past=True)
f("tree_dead","martwe drzewo","#5a4a3a", allow_diagonal_past=True)
f("tree_willow","wierzba","#4a6a3a", opaque=True, allow_diagonal_past=True)
f("tree_gold","złote drzewo","#d0a030", opaque=True, allow_diagonal_past=True)
f("tree_jungle","drzewo tropikalne","#1f5a2a", opaque=True, allow_diagonal_past=True)
f("tree_palm","palma","#5a8a3a", allow_diagonal_past=True)
f("tree_ebony","hebanowe drzewo","#2a2620", opaque=True, allow_diagonal_past=True)
f("mushroom_giant","olbrzymi grzyb","#8a6a9a", opaque=True, allow_diagonal_past=True)
f("bush","krzak","#3f6a2f", walk=True, cost=1.6); f("reeds","trzcina","#7a8a4a", walk=True, cost=1.5); f("crops","zboże","#c8b04a", walk=True, cost=1.3)
f("flowers_blue","modrzenica","#4a6ad0", walk=True)
f("rock","skała","#7a7470", allow_diagonal_past=True)
f("boulder","głaz","#6a6460", opaque=True, allow_diagonal_past=True)
f("dune","wydma","#d8b670", walk=True, cost=1.8)
f("cactus","kaktus","#5a8a4a", allow_diagonal_past=True)
f("stalagmite","stalagmit","#6a625a", allow_diagonal_past=True)
f("rock_wall","ściana skalna","#3a3532", opaque=True); f("mountain_wall","zbocze","#5a5550", opaque=True); f("basalt_wall","bazaltowa ściana","#262222", opaque=True)
f("wall_wood","drewniana ściana","#6a4a2a", opaque=True); f("wall_wood_window","okno","#6a4a2a", opaque=False)
f("wall_stone","kamienny mur","#7a7672", opaque=True); f("wall_stone_window","okno","#7a7672", opaque=False)
f("wall_sandstone","mur z piaskowca","#b8995e", opaque=True); f("wall_sandstone_window","okno","#b8995e", opaque=False)
f("wall_ice","lodowa ściana","#9fd0e8", opaque=True); f("crypt_wall","ściana krypty","#3a3640", opaque=True)
f("palisade","palisada","#5a3f22", opaque=True); f("fence","płot","#7a5a32"); f("ruin_wall","ruiny muru","#7a746a", opaque=True); f("ruin_wall_sand","ruiny z piaskowca","#b8a070", opaque=True)
f("ruin_pillar","kolumna","#9a948a"); f("rubble","gruz","#6a645a", walk=True, cost=1.7); f("menhir","menhir","#7a7a70"); f("gravestone","nagrobek","#8a8a88")
f("bones","kości","#d8d0b8", walk=True); f("dragon_skull","czaszka smoka","#e0d8c0"); f("golden_stump","pień Złotej Wierzby","#b08a30")
f("table","stół","#7a5530"); f("chair","krzesło","#7a5530", walk=True); f("bench","ława","#7a5530", walk=True); f("counter","lada","#6a4a2a")
f("shelf","regał","#5a3a1a"); f("barrel","beczka","#7a5530"); f("crate","skrzynia","#8a6a3a"); f("hearth","palenisko","#a04a2a")
f("forge","kuźnia","#8a3a1a"); f("weapon_rack","stojak na broń","#5a4a3a"); f("herbs_hanging","suszone zioła","#5a7a3a")
f("haystack","stóg siana","#d0b050"); f("throne","tron","#c0a030"); f("pillar","filar","#a09a90"); f("banner","sztandar","#8a2020")
f("brazier","koksownik","#d07020"); f("stall","stragan","#a0703a"); f("tent","namiot","#a08a60"); f("boat","łódź","#6a4a2a")
f("coffin","trumna","#4a3a2a"); f("candles","świece","#e0c070", walk=True); f("mine_cart","wózek górniczy","#5a5a5a"); f("support_beam","stempel","#6a4a2a")
f("lanar_statue","posąg lanarski","#5a8aa0"); f("weathered_statue","zwietrzały posąg","#8a8478"); f("ice_spike","lodowy kolec","#bfe8ff"); f("obsidian","obsydian","#1a1418"); f("web","pajęczyna","#d8d8d8", walk=True, cost=3.0)
f("statue","pomnik","#9a9a9a")
# zabudowa i życie osad
f("lamp_post","latarnia","#e0b860"); f("wood_pile","stos drewna","#8a6238"); f("cart","wóz","#7a5530"); f("trough","koryto","#6a5a40")
f("flowers_red","maki","#c83a30", walk=True); f("flowers_yellow","nagietki","#e0b030", walk=True); f("hedge","żywopłot","#2f5a26")
f("training_dummy","manekin treningowy","#a08a50"); f("garden","grządki","#5a7a30", walk=True, cost=1.3); f("well_bucket","wiadro","#7a6a50", walk=True)
# Topografia miast i konstrukcje przepraw.
g("chasm","otchłań Przełomu Gniewu","#1b1929", walk=False)
g("tower_drop","przepaść za murami wieży","#1b1929", walk=False, sprite="chasm")
g("chasm_face","ściana Przełomu Gniewu","#61544e", walk=False)
g("chasm_slope","niższa ściana kanionu","#38303c", walk=False)
g("cliff_face","przewieszenie skalne","#847868", walk=False)
g("mesa_top","skalny masyw","#9a8368", walk=False)
g("spire_crown","szczyt turni","#777e71", walk=False, opaque=True)
g("spire_face","ściana turni","#62685f", walk=False, opaque=True)
g("fountain_base","kamienna misa fontanny","#a5a398", walk=False, sprite="cobble")
g("overhang_shade","ziemia w cieniu skały","#6d6253")
g("rock_steps","schody wykute w skale","#948d81")
g("suspended_deck","podwieszana platforma","#635d60")
g("suspended_edge","stalowy skraj platformy","#48434b")
g("iron_walkway","stalowa kładka nad przepaścią","#8c7771")
g("bridge_east","most z zachodu na wschód","#947553")
g("bridge_south","most z północy na południe","#947553")
g("bridge_stone","kamienny pomost","#8a8580", sprite="stone_floor")
f("bridge_rail_east","balustrada mostu","#796965")
f("bridge_rail_south","balustrada mostu","#796965")
f("rope_rail_east","poręcz linowa","#c1a47a")
f("anchor_chain","łańcuch nośny","#75636b")
f("heliograph","zwierciadło heliurgów","#cab88b")
f("storm_beacon","Wieża Nocnego Ognia","#d4be97")
f("garden_fountain","fontanna","#72bcc3")
f("garden_lamp","szklana latarnia","#b8dfd4")
# część 80: korytarz rusznic w Sztolni Prochmistrza – bezpieczne płyty, po których chodzi gnom
g("rivet_plate","płyta z mosiężnymi nitami","#77706a", indoor=True)
write("tiles", T)

# ---------------- biomy ----------------
B = []
def biome(id, name, ground, features, density, monsters, night=None, water="water_shallow", deep="water_deep", road="dirt_road", wall="rock_wall", plants=0.012, snow=True, hot=False, cold=False, danger=1, ambient="#ffffff"):
    B.append(clean({"id": id, "name": name, "ground": ground, "features": features, "featureDensity": density, "monsters": monsters, "nightMonsters": night or {}, "water": water, "deepWater": deep, "road": road, "wall": wall, "plantDensity": plants, "snowInWinter": snow, "hot": hot, "cold": cold, "danger": danger, "ambient": ambient}))
biome("plains","Równiny",{"grass":5,"grass_lush":2,"dirt":0.5},{"tree_oak":3,"bush":3,"tree_birch":1,"rock":0.5},0.05,{"wolf":1,"boar":2.3,"deer":2.3,"bandit":0.7,"bandit_archer":0.3,"orox":0.4},{"wolf":0.3})
biome("forest","Las liściasty",{"grass":3,"leaf_litter":4,"moss":1},{"tree_oak":5,"tree_birch":2,"bush":3,"tree_pine":1,"rock":0.3},0.32,{"wolf":1.5,"boar":2.5,"deer":2.5,"bear":1.2,"forest_troll":0.4,"lisciopior":0.3,"giant_spider":0.6},{"wolf":0.7,"bies":0.2})
biome("deep_forest","Puszcza",{"leaf_litter":4,"moss":3,"grass":1},{"tree_oak":5,"tree_pine":3,"bush":3,"mushroom_giant":0.2},0.42,{"wolf":1.2,"bear":1.6,"forest_troll":1,"giant_spider":1.6,"lisciopior":0.5,"drenir":0.7,"boar":0.6},{"wolf":0.4,"bies":0.3},danger=2)
biome("pine_forest","Bór",{"leaf_litter":3,"grass":2,"moss":2},{"tree_pine":6,"bush":2,"rock":1,"tree_birch":1},0.36,{"wolf":2.5,"bear":1.6,"boar":1.4,"forest_troll":0.5,"deer":0.5},{"wolf":0.5,"bies":0.2},danger=2)
biome("stone_forest","Kamienne Ostępy",{"moss":3,"leaf_litter":3,"rock_floor":1},{"tree_oak":4,"tree_pine":2,"boulder":2,"rock":2},0.38,{"skamielec":3,"drenir":1,"wolf":0.5,"bear":0.8},{"skamielec":0.6},danger=3)
biome("golden_forest","Złota Knieja",{"gold_leaves":5,"grass":1},{"tree_gold":6,"bush":2,"tree_oak":1},0.34,{"deer":2.2,"boar":2.2,"wolf":0.8,"lisciopior":0.6,"bandit":0.55,"bandit_archer":0.25},{"wolf":0.25})
biome("swamp","Bagna",{"mud":4,"grass_lush":2,"peat":2},{"reeds":5,"tree_willow":3,"tree_dead":2,"bush":1},0.22,{"torfun":1.5,"migotnik":2,"wrzatnik":1,"giant_spider":0.4,"bog_leech":2,"krwiopij":1.5},{"topielica":0.9,"migotnik":1},water="swamp_water",deep="black_water",snow=False,danger=2)
biome("ebony_swamp","Hebanowe Moczary",{"peat":4,"mud":3},{"tree_ebony":4,"reeds":4,"tree_dead":3},0.26,{"torfun":2.5,"migotnik":2,"bog_leech":2,"wrzatnik":0.8,"krwiopij":1.2},{"topielica":1.0,"migotnik":1},water="swamp_water",deep="black_water",snow=False,danger=3,ambient="#c8c8b8")
biome("marsh","Rozlewiska",{"grass_lush":3,"mud":2,"sand":1},{"reeds":6,"tree_willow":2,"bush":1},0.2,{"migotnik":2,"wrzatnik":1.5,"bog_leech":1.5,"krwiopij":1.5},{"topielica":0.8},snow=False,danger=1)
biome("hills","Wzgórza",{"grass":4,"dry_grass":1,"rock_floor":0.5},{"rock":3,"bush":2,"tree_oak":1,"boulder":1},0.12,{"wolf":1,"boar":1.4,"deer":1.4,"bandit":0.7,"bandit_archer":0.3},{"wolf":0.3})
biome("blue_hills","Modre Wzgórza",{"grass":5,"grass_lush":2},{"flowers_blue":6,"rock":1,"bush":1,"tree_birch":1},0.18,{"deer":2,"wolf":0.6,"boar":1.3},{"wolf":0.2})
biome("mountains","Góry",{"rock_floor":4,"tundra":1,"snow":1},{"boulder":3,"rock":3,"tree_pine":1},0.12,{"mountain_troll":0.8,"wolf":1.2,"rogodziob":0.5,"rock_snail":0.7,"bear":1},{"wolf":0.4},road="rock_floor",wall="mountain_wall",danger=3,cold=True)
biome("eagle_mountains","Orle Góry",{"snow":3,"rock_floor":3,"ice":0.5},{"boulder":3,"rock":2,"tree_snow":1},0.1,{"hasai":2,"mountain_troll":1,"rogodziob":1,"wolf":0.6},{"hasai":0.5},road="rock_floor",wall="mountain_wall",danger=4,cold=True)
biome("tundra","Północne pustkowia",{"snow":4,"tundra":3,"rock_floor":1},{"rock":2,"tree_snow":2,"boulder":1},0.08,{"mammoth":1.3,"woolly_rhino":1.3,"wolf":1,"drimhar_warrior":1},{"wolf":0.4},road="tundra",wall="mountain_wall",danger=3,cold=True)
biome("steppe","Step",{"dry_grass":5,"grass":1,"cracked_earth":1},{"bush":2,"rock":2,"cactus":0.3},0.05,{"orox":1.5,"goblin":2,"kurhaniec":1,"murahin":1,"giant_scorpion":0.5,"bandit":0.7,"bandit_archer":0.3},{"goblin":0.6},snow=False,hot=True,danger=2)
biome("savanna","Spękane Równiny",{"dry_grass":4,"cracked_earth":2,"red_sand":1},{"rock":3,"boulder":2,"bush":1,"tree_palm":0.3},0.08,{"kurhaniec":2,"goblin":2,"krwawe_piora_rider":1,"orox":0.8},{"goblin":0.6},snow=False,hot=True,danger=2)
biome("desert","Pustynia",{"desert_sand":6,"red_sand":1},{"dune":4,"rock":1,"cactus":0.5,"bones":0.5},0.08,{"piaskun":1.5,"kurhaniec":2,"giant_scorpion":2,"tarczogrzbiet":1},{"giant_scorpion":0.8},snow=False,hot=True,danger=3,ambient="#fff4e0")
biome("jungle","Smocze Lasy",{"moss":3,"grass_lush":3,"leaf_litter":1},{"tree_jungle":6,"bush":3,"reeds":1,"tree_palm":1},0.42,{"zmijorosl":1,"giant_spider":1.5,"peszak":0.4,"blyskolot":1,"bandit":0.35,"bandit_archer":0.15,"forest_troll":0.5,"wywerna":0.2},{"peszak":0.4,"blyskolot":1,"giant_spider":0.5},snow=False,hot=True,danger=3)
biome("rainforest","Płaczący Las",{"moss":4,"mud":2,"grass_lush":2},{"tree_jungle":5,"bush":3,"reeds":1},0.4,{"peszak":0.6,"giant_spider":1.3,"zmijorosl":1.3,"blyskolot":1},{"peszak":0.5,"blyskolot":1},snow=False,hot=True,danger=2)
biome("coast","Wybrzeże",{"sand":4,"grass":2},{"rock":2,"bush":1,"tree_palm":0.5},0.06,{"szronica":1,"bandit":0.7,"bandit_archer":0.3,"wild_dog":1},{"topielica":0.3},danger=1)
biome("volcanic","Ziemia wulkaniczna",{"basalt_floor":3,"ash":3,"rock_floor":1},{"rock":3,"boulder":2,"obsidian":1},0.1,{"czerwiec_swarm":1,"rock_snail":1,"morgras":0.5,"magma_golem":0.3},water="lava",deep="lava",road="ash",wall="basalt_wall",snow=False,hot=True,danger=3)
biome("ashfields","Pola Popielne",{"ash":4,"cracked_earth":2,"dry_grass":1},{"tree_dead":3,"rock":2,"bones":1},0.08,{"wild_dog":1,"bandit":0.7,"bandit_archer":0.3,"bies":0.6,"skeleton":0.5},{"bies":0.6},snow=False,danger=2,ambient="#d8d0c8")
biome("corrupted","Rubieże Umarłych",{"ash_dark":4,"ash":2,"cracked_earth":1},{"tree_dead":4,"bones":2,"gravestone":0.5,"rock":1},0.1,{"skeleton":3,"ghoul":2,"plague_troll":0.8,"kainer_cultist":1,"wraith":0.8,"zombie":1.2,"bloodhound":0.5},{"skeleton":1,"wraith":0.8},water="black_water",deep="black_water",road="ash",snow=False,danger=5,ambient="#b0a8c0")
biome("bone_valley","Dolina Kości",{"cracked_earth":3,"bone_field":2,"desert_sand":1},{"bones":4,"dragon_skull":0.5,"rock":2},0.1,{"piaskun":1,"kurhaniec":1.5,"skeleton":1,"wraith":0.4},{"wraith":0.6},snow=False,hot=True,danger=4)
biome("highlands","Płaskowyż",{"tundra":3,"dry_grass":2,"rock_floor":2},{"rock":3,"boulder":2,"bush":1},0.08,{"wolf":1.2,"murahin":1.2,"rogodziob":0.6,"giant_spider":0.7},{"wolf":0.3},danger=2,cold=True)
biome("heath","Wrzosowiska",{"grass":3,"dry_grass":2,"moss":1},{"bush":4,"rock":2,"tree_birch":0.5},0.1,{"wolf":1,"bies":0.5,"deer":1.6,"boar":0.6},{"bies":0.6},danger=2)
biome("dungeon_cave","Jaskinia",{"cave_floor":5},{},0,{"cave_bat":2,"rock_snail":1.5,"giant_spider":1.5,"mountain_troll":0.5,"wargul":0.5},danger=2)
biome("dungeon_mine","Kopalnia",{"cave_floor":5},{},0,{"cave_bat":1,"rock_snail":1,"czerwiec_swarm":1.5,"morgras":1,"wargul":0.6},danger=2)
biome("dungeon_crypt","Krypta",{"crypt_floor":5},{},0,{"skeleton":2.1,"skeleton_archer":0.9,"ghoul":1.5,"wraith":0.8,"bies":0.5},danger=3)
biome("dungeon_ruins","Ruiny",{"sandstone_floor":5},{},0,{"skeleton":0.7,"skeleton_archer":0.3,"piaskun":1,"giant_scorpion":1.5,"cave_bat":1},danger=3)
biome("dungeon_lanar","Ruiny Lanarów",{"sandstone_floor":5},{},0,{"lanar_guardian":1.5,"piaskun":1,"giant_scorpion":1,"wraith":0.5},danger=4)
biome("dungeon_ice","Lodowe groty",{"ice_floor":5},{},0,{"hasai":1.5,"ice_wraith":1,"cave_bat":1},danger=4)
biome("dungeon_volcano","Wnętrze wulkanu",{"basalt_floor":5},{},0,{"czerwiec_swarm":2,"wargul":1,"morgras":1.5},danger=4)
biome("death_realm","Wymiar Umarłych",{"ash_dark":6,"ash":1},{"tree_dead":3,"bones":2,"gravestone":1},0.08,{},snow=False,danger=0,ambient="#7a7090")
write("biomes", B)

travel = [
 {"id":"foot","name":"Pieszo","desc":"Najtaniej, ale powoli. Potrzebny prowiant.","kmPerDay":{"road":30,"trail":24,"wild":15,"pass":14,"default":20},"costPerKm":0,"encounterMult":1.0},
 {"id":"horse","name":"Konno","desc":"Dwa razy szybciej. Koń zimą i na pustyni potrzebuje obroku.","kmPerDay":{"road":60,"trail":42,"wild":22,"pass":20,"default":35},"costPerKm":0,"encounterMult":0.8,"needsMount":True},
 {"id":"mammoth","name":"Na mamucie","desc":"Szybciej niż pieszo w chłodnym klimacie. Zimą pół porcji obroku dziennie.","kmPerDay":{"road":44,"trail":32,"wild":19,"pass":18,"default":28},"costPerKm":0,"needsMount":True},
 {"id":"wagon","name":"Wozem kupieckim","desc":"Płatny przewóz traktami między osadami. Potrzebny własny prowiant.","kmPerDay":{"road":40,"default":30},"costPerKm":0.12,"encounterMult":0.45,"needsSettlements":True,"protectsFromWeather":True},
 {"id":"boat","name":"Łodzią","desc":"Szybki, spokojny przewóz rzekami. Potrzebny własny prowiant.","kmPerDay":{"river":55,"default":50},"costPerKm":0.08,"encounterMult":0.4,"protectsFromWeather":True},
 {"id":"ship","name":"Statkiem","desc":"Morzem między portami. Drogo, ale bardzo szybko. Wyżywienie w cenie.","kmPerDay":{"sea":130,"default":120},"costPerKm":0.15,"encounterMult":0.5,"rationsIncluded":True,"protectsFromWeather":True}
]
write("travel", travel)
