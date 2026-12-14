from common import write, clean, OUT
import os
P = []
def plant(id, name, desc, biomes, yields, rarity=1.0, skill=0, regrow=7, months=None, locations=None, danger=None, underground=False, wiki=None, tree=None):
    P.append(clean({"id":id,"name":name,"desc":desc,"biomes":biomes,"yields":[{"item":i,"chance":c,"min":a,"max":b} for i,c,a,b in yields],"rarity":rarity,"skill":skill,"regrowDays":regrow,"seasonMonths":months or [],"locations":locations or [],"dangerStatus":danger,"underground":underground,"wiki":wiki,"tree":tree}))
plant("mlecznik","Mlecznik","Podstawowe zioło lecznicze.",["plains","forest","hills","blue_hills","golden_forest","heath"],[("milk_root",1,1,2)],3)
plant("zimnica","Zimnica","Obniża gorączkę i wzmacnia odporność.",["forest","pine_forest","mountains","tundra","highlands","swamp"],[("zimnica_leaf",1,1,2),("zimnica_root",0.4,1,1)],2.5)
plant("szarzyca","Szarzyca","Miękka, omszała roślina o srebrzystoszarych liściach – rośnie w chłodnych dolinach i u podnóża gór.",["mountains","hills","pine_forest","stone_forest","highlands","eagle_mountains"],[("szarzyca_leaf",1,1,2),("szarzyca_root",0.4,1,1),("szarzyca_oil",0.15,1,1)],2.5,wiki="Szarzyca")
plant("wilczy_kwiat","Wilczy Kwiat","Trujący kwiat.",["forest","deep_forest","heath","pine_forest"],[("wolfflower_petals",1,1,2),("wolfflower_pollen",0.5,1,1),("wolfflower_sap",0.3,1,1)],1.5,danger="poison")
plant("gadzi_jezyk","Gadzi Język","Uspokajające ziele bagien.",["swamp","marsh","jungle","ebony_swamp","rainforest"],[("viper_tongue_leaf",1,1,2),("viper_tongue_root",0.4,1,1),("viper_tongue_sap",0.25,1,1)],2)
plant("modrzenica","Modrzenica ligortańska","Niska bylina o intensywnie niebieskich płatkach. Jej nektar pochłania i zatrzymuje światło.",["blue_hills"],[("modrzenica_petals",1,1,3),("modrzenica_pollen",0.6,1,1)],4,months=[1,2,3],wiki="Modrzenica ligortańska")
plant("zastojnica","Zastojnica","Ołowiany grzyb o ciężkich zarodnikach – cieniste lasy, jaskinie i ruiny.",["deep_forest","stone_forest"],[("zastojnica_spores",1,1,2),("zastojnica_skin",0.6,1,1)],1,skill=10,danger="slow",wiki="Zastojnica")
plant("zastojnica_cave","Zastojnica","Grzyb jaskiniowy o ciężkich, ołowianych zarodnikach.",["dungeon_cave","dungeon_ruins","dungeon_crypt"],[("zastojnica_spores",1,1,1),("zastojnica_skin",0.35,1,1)],0.6,skill=10,danger="slow",underground=True)
plant("czarna_szelma","Czarna Szelma","Silny narkotyk – rośnie tylko nad brzegami Maury.",[],[("szelma_extract",0.8,1,1),("szelma_root",0.5,1,1)],2,skill=15,locations=["czarne_lustro","hebanowe_moczary","szepczace_rozlewisko","ankandil"],danger="hallucination",wiki="Czarna Szelma")
plant("zlamaniec","Złamaniec","Fioletowoczarne łodygi połamane pod dziwnymi kątami – rośnie tylko tam, gdzie ziemia przesiąkła krwią.",["corrupted","ashfields","heath","bone_valley"],[("zlamaniec_leaf",1,1,2),("zlamaniec_powder",0.5,1,1)],1.5,skill=15,danger="bleed",wiki="Złamaniec")
plant("rdzawnik","Rdzawnik","Pasożytniczy grzyb rozkładający żelazo – wygląda jak narośl z utlenionego metalu.",["dungeon_mine","dungeon_crypt"],[("rdzawnik_sap",0.6,1,1),("rdzawnik_spores",1,1,1),("rdzawnik_silver",0.12,1,1)],0.7,skill=15,underground=True,wiki="Rdzawnik")
plant("rdzawnik_surface","Rdzawnik","Grzyb rosnący na dawnych polach bitew i w opuszczonych zbrojowniach.",["ashfields","corrupted","volcanic"],[("rdzawnik_sap",0.8,1,1),("rdzawnik_spores",1,1,2)],1,skill=15)
plant("zludokwiat","Złudokwiat","Rzadki pasożyt najstarszych borów – jego fioletowo-granatowy kielich zagina percepcję.",["deep_forest","golden_forest","rainforest"],[("zludokwiat_nectar",0.7,1,1),("zludokwiat_petals",0.8,1,2),("zludokwiat_stamens",0.5,1,1)],0.4,skill=25,danger="hallucination",regrow=14,wiki="Złudokwiat")
plant("skalokorzen","Skałokorzeń","Poskręcane korzenie wrastające w skałę jaskiń i kopalń.",["dungeon_cave","dungeon_mine","dungeon_volcano","dungeon_ice"],[("skalokorzen_fibers",1,1,2),("skalokorzen_powder",0.6,1,1)],2,underground=True,wiki="Skałokorzeń")
plant("skalokorzen_surface","Skałokorzeń","Korzenie w szczelinach skalnych.",["stone_forest","mountains","volcanic"],[("skalokorzen_fibers",1,1,2),("skalokorzen_powder",0.6,1,1)],1)
plant("noctus","Noctus","Kwiat-katalizator magii, którego moc zależy od fazy księżyca.",["swamp","rainforest","ebony_swamp","marsh"],[("noctus_flower",0.8,1,1),("noctus_nectar",0.5,1,1)],0.5,skill=20,regrow=14,wiki="Noctus")
plant("sulfur_vent","Złoże siarki","Żółty osad przy szczelinie wulkanicznej.",["volcanic","dungeon_volcano","ashfields"],[("sulfur",1,1,3)],2,underground=False)
plant("sulfur_vent_cave","Złoże siarki","Osad siarki.",["dungeon_volcano","dungeon_mine"],[("sulfur",1,1,3)],1.5,underground=True)
plant("wild_hive","Dziki ul","Barć dzikich pszczół.",["forest","deep_forest","blue_hills","golden_forest","hills"],[("honey",1,1,2),("wax",0.8,1,1)],0.8,danger="poison",tree="tree_oak")
plant("resin_pine","Żywiczna sosna","Spływająca żywica.",["pine_forest","forest","mountains","stone_forest"],[("resin",1,1,2)],1.2,tree="tree_pine")
plant("salt_crust","Solna skorupa","",["desert","coast","bone_valley"],[("salt",1,1,3)],1.5)
plant("berries","Krzew owocowy","Dzikie owoce.",["forest","plains","hills","golden_forest","jungle"],[("apple",1,1,3)],1.5,months=[3,4,5,6])
plant("date_palm","Daktylowiec","",["desert","savanna"],[("dates",1,1,3)],0.8)
plant("mushrooms","Grzyby jaskiniowe","",["dungeon_cave","dungeon_mine"],[("raw_meat",0) ,("bread",0)],0) if False else None
# Przerzedzanie roślin po wygenerowaniu mapy (PlantDef.spawnKeep): pospolite ~70%, rzadkie i cenne ~60% sztuk. Siarka i sól – 70%; ul, żywica i krzew owocowy bez zmian.
SPAWN_KEEP = {"mlecznik": 0.7, "zimnica": 0.7, "szarzyca": 0.7, "modrzenica": 0.7, "gadzi_jezyk": 0.68, "skalokorzen": 0.68, "skalokorzen_surface": 0.66, "wilczy_kwiat": 0.66, "czarna_szelma": 0.64, "zlamaniec": 0.65, "date_palm": 0.65, "zastojnica": 0.64, "rdzawnik_surface": 0.64, "zastojnica_cave": 0.62, "rdzawnik": 0.61, "noctus": 0.6, "zludokwiat": 0.6, "sulfur_vent": 0.7, "sulfur_vent_cave": 0.7, "salt_crust": 0.7}
for p in P:
    if p and p["id"] in SPAWN_KEEP: p["spawnKeep"] = SPAWN_KEEP[p["id"]]
write("plants", [p for p in P])

R = []
def rec(id, name, product, ings, skill=0, known=False, station="alchemy", count=1, optional=None, xp=None, forbidden=False, desc=None, learn=None, learnCond=None):
    R.append(clean({"id":id,"name":name,"product":product,"ingredients":[g if isinstance(g,list) else [g] for g in ings],"skill":skill,"known":known,"station":station,"count":count,"optional":optional or [],"xp":xp if xp is not None else 8+skill//3,"forbidden":forbidden,"desc":desc,"learn":learn,"learnCond":learnCond}))
# 1. Leczenie
rec("healing_potion","Mikstura Lecząca","healing_potion",["milk_root","bone_dust","water"],0,True)
rec("greater_healing_potion","Większa Mikstura Lecząca","greater_healing_potion",["milk_root","bone_dust","water","szarzyca_oil"],20)
rec("healing_ointment","Maść Lecząca","healing_ointment",["milk_root","animal_fat"],0,True)
rec("szarzyca_tea","Napar z Szarzycy","szarzyca_tea",["szarzyca_leaf","water"],0,True)
rec("szarzyca_ointment","Maść z Szarzycy","szarzyca_ointment",[["szarzyca_leaf","szarzyca_oil"],"animal_fat"],0,True)
rec("zimnica_tea","Napar z Zimnicy","zimnica_tea",["zimnica_leaf","water"],0,True)
rec("szarzyca_balm","Balsam z Szarzycy","szarzyca_balm",["szarzyca_oil","animal_fat","wax"],20)
rec("regen_potion","Mikstura Regeneracji","regen_potion",["pokutnik_resin","milk_root","honey","water"],30)
rec("miners_sleep","Sen Górnika","miners_sleep",["wargul_milk","skalokorzen_powder","honey","salt"],25)
rec("hydration_gel","Żel Nawadniający","hydration_gel",["skalokorzen_fibers","honey","salt","water"],15)
rec("zmijorosl_ointment","Maść ze Żmijorośli","zmijorosl_ointment",["zmijorosl_petal","animal_fat"],5,True)
# 2. Odtrutki
rec("antidote","Odtrutka","antidote",[["zimnica_leaf","zimnica_root"],"milk_root","alcohol","blood_vial"],5,True)
rec("hasai_antitoxin","Antytoksyna z Hasai","hasai_antitoxin",["hasai_saliva","zimnica_root",["water","alcohol"]],30)
rec("spider_antitoxin","Antytoksyna z Ogromnego Pająka","spider_antitoxin",["spider_hemolymph","zimnica_leaf","water","honey"],15)
rec("innkeeper_grace","Łaska Karczmarza","innkeeper_grace",["kurhaniec_bile","zimnica_leaf","honey","water"],15)
rec("last_chance","Ostatnia Szansa","last_chance",["green_dragon_bile",["hasai_saliva","spider_hemolymph"],"zimnica_root","alcohol","blood_vial"],60)
# 3. Sen i umysł
rec("sleep_elixir","Eliksir Nasenny","sleep_elixir",["wolfflower_petals",["viper_tongue_leaf","viper_tongue_root"],"honey","water"],5,True)
rec("sleep_tea","Wywar Nasenny","sleep_tea",[["viper_tongue_leaf","viper_tongue_root"],"water"],0,True)
rec("sleep_powder","Proszek Nasenny","sleep_powder",["wolfflower_pollen",["viper_tongue_root","viper_tongue_sap"],"ash_powder"],20)
rec("calm_elixir","Eliksir Spokojnej Głowy","calm_elixir",["viper_tongue_leaf","szarzyca_root","honey","water"],15)
rec("dream_gate","Brama Snów","dream_gate",["thief_wing","viper_tongue_leaf","honey","water"],45)
rec("echo_past","Echo Przeszłości","echo_past",["thief_brain","noctus_nectar","honey","water"],50)
rec("prophetic_dream","Proroczy Sen","prophetic_dream",[["thief_brain","thief_wing"],"zludokwiat_nectar","noctus_nectar","honey"],60)
# 4. Percepcja
rec("elixir_awareness","Eliksir Uważności","elixir_awareness",[["lisciopior_feather","wargul_nose"],"resin","alcohol"],15,True)
rec("night_essence","Esencja Nocy","night_essence",["modrzenica_pollen","bat_eye","honey"],10,True)
rec("vigilance_elixir","Eliksir Czujności","vigilance_elixir",["czerwiec_powder",["lisciopior_feather","wargul_nose"],"honey",["water","alcohol"]],30)
# 5. Światło
rec("glow_paint","Świetlista Farba","glow_paint",[["modrzenica_petals","blyskolot_glands"],"alcohol","resin"],10)
rec("glow_ink","Atrament Świetlny","glow_ink",[["migotnik_organ","modrzenica_pollen"],"alcohol","water"],10)
# 6. Halucynacje
rec("szelma_draught","Napój z Czarnej Szelmy","szelma_draught",["szelma_extract","honey","water"],10,True)
rec("illusion_smoke","Dym Złudzeń","illusion_smoke",["zludokwiat_stamens","ash_powder","resin"],25)
rec("illusion_elixir","Eliksir Iluzji","illusion_elixir",["zludokwiat_nectar","szelma_extract","honey","alcohol"],35)
rec("masking_ink","Atrament Maskujący","masking_ink",["zludokwiat_petals","alcohol","resin"],25)
rec("false_memories","Eliksir Fałszywych Wspomnień","false_memories",["thief_wing","zludokwiat_stamens","szelma_extract","honey"],55)
# 7. Trucizny
rec("paralyzing_gas","Gaz Paraliżujący","paralyzing_gas",[["zastojnica_spores","wyvern_venom_gland"],"ash_powder","bone_dust"],10,True)
rec("paralyzing_capsule","Kapsułka Paraliżująca","paralyzing_capsule",["zastojnica_spores",["zastojnica_skin","viper_tongue_sap"],"wax","resin"],30)
rec("spider_venom","Jad Olbrzymiego Pająka","spider_venom",["spider_venom_gland","resin","water"],10,True)
rec("hasai_venom","Jad Hasai","hasai_venom",["hasai_gland","resin","water"],25,True)
rec("scorpion_venom","Jad Olbrzymiego Skorpiona","scorpion_venom",["scorpion_gland","resin","water"],20,True)
rec("zmijorosl_venom","Jad Żmijorośli","zmijorosl_venom",["zmijorosl_seeds","resin","water"],15)
rec("wolf_poison","Wilcza Trucizna","wolf_poison",[["wolfflower_sap","wolfflower_petals"],"resin","water"],5)
rec("last_breath","Ostatni Oddech","last_breath",[["zlamaniec_leaf","zlamaniec_powder"],"oak_bark","water"],20,True)
rec("blood_salve","Krwawa Maść","blood_salve",[["zlamaniec_leaf","zlamaniec_powder"],"animal_fat"],15,True)
rec("mycelium_touch","Dotyk Grzybni","mycelium_touch",["mykari_mycelium","szelma_root","alcohol","resin"],40)
rec("second_life_salve","Maść Drugiego Życia","second_life_salve",["mykari_spores","mykari_mycelium","blood_vial","wax"],50,forbidden=True)
# 8. Kwasy
rec("acid_all","Kwas Wszechtrawiący","acid_all",[["rdzawnik_silver","wargul_acid"],"zmijorosl_nectar","resin"],35,True)
rec("rust_ointment","Maść z Rdzawnika","rust_ointment",[["rdzawnik_sap","rdzawnik_spores"],"animal_fat"],10,True)
rec("corroding_paste","Pasta Korodująca","corroding_paste",["rdzawnik_sap","wax","resin"],20)
rec("dragon_acid","Smoczy Kwas","dragon_acid",["green_dragon_glands","zmijorosl_nectar","resin"],70)
rec("rock_eater","Skałożer","rock_eater",[["wargul_acid","rdzawnik_silver"],"water","resin"],30)
# 9. Ogień i mróz
rec("alchemical_fire","Ogień Alchemiczny","alchemical_fire",["sulfur","animal_fat","alcohol"],5,True)
rec("flash_bomb","Bomba Błyskowa","flash_bomb",["migotnik_bladder","sulfur","wax"],20)
rec("wrzatnik_foam","Piana Wrzątnika","wrzatnik_foam",["wrzatnik_glands","resin","water"],20)
rec("dragon_fire","Smoczy Ogień","dragon_fire",["red_dragon_glands","sulfur","alcohol"],70)
rec("dragon_frost","Smoczy Mróz","dragon_frost",["white_dragon_glands","salt","water"],70)
rec("dragon_oil","Smoczy Olej","dragon_oil",["red_dragon_glands","animal_fat","resin"],70)
# 10. Kleje
rec("miners_glue","Górniczy Klej","miners_glue",["snail_slime","spider_silk_gland","resin"],15)
rec("viper_bond","Żmijowy Splot","viper_bond",["zmijorosl_fibers",["snail_slime","spider_silk_gland"],"resin"],20)
# 11. Środowisko
rec("sun_salve","Maść Przeciwsłoneczna","sun_salve",["kurhaniec_fat","wax","salt"],10)
rec("mirror_salve","Maść Lustrzana","mirror_salve",["tarczogrzbiet_powder","animal_fat","wax"],20)
rec("fireproof_salve","Maść Ognioodporna","fireproof_salve",[["red_dragon_scale","tarczogrzbiet_powder"],"animal_fat","wax"],25)
rec("acidproof_salve","Maść Kwasoodporna","acidproof_salve",[["green_dragon_scale","wargul_acid"],"wax","animal_fat"],50)
rec("insulating_salve","Maść Izolacyjna","insulating_salve",["blue_dragon_scale","wax",["animal_fat","resin"]],50)
rec("frost_salve","Maść Przeciwodmrożeniowa","frost_salve",[["white_dragon_scale","szronica_scale"],"animal_fat","wax"],15)
rec("hibernation_elixir","Eliksir Hibernacji","hibernation_elixir",[["white_dragon_blood","szronica_scale"],"szronica_heart","honey","salt"],60)
rec("depth_potion","Mikstura Głębin","depth_potion",["sea_dragon_scale","sea_dragon_blood","salt","water"],60)
# 12. Elektryczność
rec("thunder_oil","Olej Gromowy","thunder_oil",["blue_dragon_organ","blue_dragon_blood","resin"],65)
rec("storm_blood","Krew Burzy","storm_blood",["blue_dragon_blood","alcohol","salt"],60)
# 13. Magia
rec("blessed_elixir","Błogosławiony Eliksir","blessed_elixir",[["noctus_flower","noctus_nectar"],"ash_powder","priest_tears","water"],20,True)
rec("magic_incense","Magiczne Kadzidło","magic_incense",["noctus_flower","resin","priest_tears","ash_powder"],25)
rec("desert_whisper","Szept Pustyni","desert_whisper",["piaskun_sand","noctus_nectar","alcohol"],35)
rec("earth_weight","Ciężar Ziemi","earth_weight",[["skamielec_crystal","willow_bark"],"skalokorzen_powder","honey","water"],35)
rec("stoneskin_salve","Maść Kamiennej Skóry","stoneskin_salve",["skamielec_crystal","skalokorzen_powder","animal_fat","wax"],30)
rec("luck_elixir","Eliksir Szczęścia","luck_elixir",["peszak_whisker","willow_leaf","noctus_nectar","honey"],50)
rec("essence_fire","Esencja Ognia","essence_fire",["ruby_heart","red_dragon_blood","noctus_flower","alcohol"],70,xp=38)
rec("essence_earth","Esencja Ziemi","essence_earth",["emerald_heart","green_dragon_blood","water"],70,xp=38)
rec("essence_storm","Esencja Burzy","essence_storm",["sapphire_heart","blue_dragon_blood","noctus_nectar","alcohol"],70,xp=38)
rec("essence_frost","Esencja Mrozu","essence_frost",["diamond_heart","white_dragon_blood","salt","water"],70,xp=38)
rec("essence_water","Esencja Wody","essence_water",["aquamarine_heart","sea_dragon_blood","salt","water"],70,xp=38)
# ---- kuźnia
rec("f_iron_ingot","Wytop żelaza","iron_ingot",["iron_ore","coal"],0,True,"forge")
rec("f_steel_ingot","Wytop stali","steel_ingot",["iron_ingot","iron_ingot","coal"],10,True,"forge")
rec("f_red_steel","Czerwona Stal (sekret Durvanu)","red_steel_ingot",["red_ore","red_ore","coal","czerwiec_powder"],40,False,"forge")
rec("f_steel_sword","Stalowy miecz","steel_sword",["steel_ingot","steel_ingot","leather"],15,True,"forge")
rec("f_warhammer","Młot bojowy","warhammer",["steel_ingot","steel_ingot","timber","leather_scraps"],20,True,"forge")
rec("f_steel_dagger","Stalowy sztylet","steel_dagger",["steel_ingot","leather_scraps"],10,True,"forge")
rec("f_silver_sword","Srebrny miecz","silver_sword",["steel_ingot","steel_ingot","silver_ore","coal","leather"],20,False,"forge")
rec("f_silver_dagger","Srebrny sztylet","silver_dagger",["steel_ingot","silver_ore","coal","leather_scraps"],15,False,"forge")
rec("f_troll_hide_jacket","Kaftan ze skóry trolla","troll_hide_jacket",["troll_hide","troll_hide","leather","resin"],20,True,"forge")
rec("f_iron_shield","Żelazna tarcza","iron_shield",["iron_ingot","iron_ingot","leather"],10,True,"forge")
rec("f_spear","Włócznia","spear",["iron_ingot","timber"],5,True,"forge")
rec("f_iron_helm","Żelazny hełm","iron_helm",["iron_ingot","leather"],10,True,"forge")
rec("f_gambeson","Przeszywanica","gambeson",["cloth","cloth","cloth","leather_scraps"],5,True,"forge")
rec("f_chainmail","Kolczuga","chainmail",["iron_ingot","iron_ingot","iron_ingot","leather"],20,True,"forge")
rec("f_plate_greaves","Nagolenniki płytowe","plate_greaves",["steel_ingot","steel_ingot","leather"],30,False,"forge")
rec("f_steel_breastplate","Stalowy napierśnik","steel_breastplate",["steel_ingot","steel_ingot","steel_ingot","leather"],40,False,"forge")
rec("f_red_sword","Miecz z Czerwonej Stali","red_steel_sword",["red_steel_ingot","red_steel_ingot","leather"],45,False,"forge")
rec("f_red_plate","Zbroja z Czerwonej Stali","red_steel_plate",["red_steel_ingot","red_steel_ingot","red_steel_ingot","red_steel_ingot","leather"],55,False,"forge")
# wzory zbrojowni Durvanu (Bram Miedzionity, zadanie „Krwawa żyła”) – reszta rynsztunku z Czerwonej Stali
rec("f_red_dagger","Sztylet z Czerwonej Stali","red_steel_dagger",["red_steel_ingot","leather_scraps"],40,False,"forge")
rec("f_red_helm","Hełm z Czerwonej Stali","red_steel_helm",["red_steel_ingot","red_steel_ingot","leather"],45,False,"forge")
rec("f_red_shield","Tarcza z Czerwonej Stali","red_steel_shield",["red_steel_ingot","red_steel_ingot","timber","leather"],45,False,"forge")
rec("f_red_axe","Topór z Czerwonej Stali","red_steel_axe",["red_steel_ingot","red_steel_ingot","timber","leather_scraps"],50,False,"forge")
rec("f_red_greaves","Nogawice z Czerwonej Stali","red_steel_greaves",["red_steel_ingot","red_steel_ingot","red_steel_ingot","leather"],50,False,"forge")
rec("f_sun_shield","Słoneczna Tarcza","sun_shield",["tarczogrzbiet_plate","tarczogrzbiet_plate","tarczogrzbiet_plate","leather"],35,False,"forge")
rec("f_sun_armor","Słoneczny Pancerz","sun_armor",["tarczogrzbiet_plate","tarczogrzbiet_plate","tarczogrzbiet_plate","tarczogrzbiet_plate","tarczogrzbiet_plate","leather"],45,False,"forge")
rec("f_sun_helm","Słoneczny hełm","sun_helm",["tarczogrzbiet_plate","tarczogrzbiet_plate","leather"],35,False,"forge")
rec("f_sun_greaves","Słoneczne nagolenniki","sun_greaves",["tarczogrzbiet_plate","tarczogrzbiet_plate","leather"],35,False,"forge")
rec("f_zmijorosl_armor","Pancerz ze żmijorośli","zmijorosl_armor",["zmijorosl_petal","zmijorosl_petal","zmijorosl_petal","leather_jacket","resin"],35,False,"forge")
rec("f_leather","Wyprawianie skóry","leather",["leather_scraps","leather_scraps","salt"],0,True,"forge")
rec("f_fur_cloak","Futrzany płaszcz","fur_cloak",[["wolf_pelt","bear_pelt","mammoth_fur"],["wolf_pelt","bear_pelt","mammoth_fur"],"leather"],5,True,"forge")
rec("f_arrows","Strzały (20)","arrows",["resin","leather_scraps",["iron_ingot","bone_shards"]],0,True,"forge",count=20)
rec("f_bolts","Bełty (15)","bolts",["resin","iron_ingot"],5,True,"forge",count=15)
rec("f_morgras_sword","Morgraski miecz","morgras_sword",["obsidian_shard","obsidian_shard","obsidian_shard","drenir_heartwood"],30,False,"forge")
rec("f_lockpick","Wytrychy (3)","lockpick",["iron_ingot"],5,True,"forge",count=3)
rec("f_crossbow","Kusza","crossbow",["timber","steel_ingot","leather"],30,True,"forge")
# część 80: broń prochowa ze skradzionych szkiców zamka (warsztat Prochmistrza)
rec("f_powder_shot","Pocisk i proch (12)","powder_shot",["sulfur","coal","iron_ingot"],20,False,"forge",count=12)
rec("f_pistol","Pistolet","pistol",["steel_ingot","steel_ingot","timber","leather_scraps"],45,False,"forge")
rec("f_arquebus","Arkebuz","arquebus",["steel_ingot","steel_ingot","steel_ingot","timber","leather"],55,False,"forge")
rec("f_repair_kit","Zestaw naprawczy","repair_kit",["iron_ingot",["leather_scraps","cloth"],["resin","animal_fat","wax"]],10,True,"forge",desc="Nity, dratwa i smar do naprawy sprzętu w drodze.")
# ---- część 76: lepsza amunicja, noże do rzucania, skrawki skóry z futer (znane od początku – ogranicza je tylko Kowalstwo)
rec("f_arrows_kurhaniec","Strzały z lotkami z kurhańca (15)","arrows_kurhaniec",["kurhaniec_feathers","timber","iron_ingot"],15,True,"forge",count=15)
rec("f_arrows_bodkin","Strzały przebijające (15)","arrows_bodkin",["steel_ingot","resin","leather_scraps"],20,True,"forge",count=15)
rec("f_arrows_obsidian","Strzały z obsydianowym grotem (15)","arrows_obsidian",["obsidian_shard","resin",["kurhaniec_feathers","leather_scraps"]],25,False,"forge",count=15)
rec("f_bolts_kurhaniec","Bełty z lotkami z kurhańca (12)","bolts_kurhaniec",["kurhaniec_feathers","timber","iron_ingot"],15,True,"forge",count=12)
rec("f_bolts_steel","Bełty ze stalowym grotem (12)","bolts_steel",["steel_ingot","resin"],20,True,"forge",count=12)
rec("f_bolts_obsidian","Bełty z obsydianowym grotem (12)","bolts_obsidian",["obsidian_shard","resin",["kurhaniec_feathers","timber"]],25,False,"forge",count=12)
rec("f_throwing_knives","Noże do rzucania (5)","throwing_knives",["iron_ingot","leather_scraps"],5,True,"forge",count=5)
rec("f_scraps_pelt","Skrawki skóry","leather_scraps",[["wolf_pelt","bear_pelt","troll_hide","mammoth_fur"]],0,True,"forge",count=3,desc="Z jednej oskrobanej i pociętej skóry lub futra powstają trzy skrawki.")
# ---- część 76: kaftan z łusek wywerny (Ithrael Vaelir, Tharwern), zbroje ze smoczych łusek, kościany sprzęt Drimharów, runy mistrzowskie
rec("f_wyvern_jacket","Kaftan z łusek wywerny","wyvern_scale_jacket",["wyvern_scale","wyvern_scale","wyvern_scale","wyvern_scale","leather","leather","leather_scraps"],45,False,"forge")
for _c, _n in (("red","czerwonego"),("green","zielonego"),("blue","niebieskiego"),("white","białego"),("sea","morskiego")):
    rec("f_"+_c+"_dragon_armor","Zbroja z łusek "+_n+" smoka",_c+"_dragon_armor",[_c+"_dragon_scale",_c+"_dragon_scale",_c+"_dragon_scale",_c+"_dragon_blood","leather","leather"],80,False,"forge")
rec("f_bone_club","Maczuga z rogu oroxa","bone_club",["orox_horn","orox_horn","timber","leather_scraps"],20,False,"forge")
rec("f_bone_dagger","Sztylet z kła mamuta","bone_dagger",["mammoth_tusk","leather_scraps"],25,False,"forge")
rec("f_bone_spear","Włócznia z kła mamuta","bone_spear",["mammoth_tusk","timber","timber","leather_scraps"],30,False,"forge")
rec("f_bone_axe","Topór z rogu nosorożca","bone_axe",["rhino_horn","rhino_horn","timber","leather_scraps"],30,False,"forge")
rec("f_horn_shield","Rogowa tarcza","horn_shield",["rhino_horn","orox_horn","timber","leather"],30,False,"forge")
rec("f_horned_helm","Hełm Rogatych Czaszek","horned_helm",["rogodziob_horn","orox_horn","orox_horn","leather"],35,False,"forge")
rec("f_bone_armor","Zbroja z kłów mamuta","bone_armor",["mammoth_tusk","mammoth_tusk","mammoth_fur","leather","leather"],40,False,"forge")
rec("r_rune_master_fire","Runa Smoczego Płomienia","rune_master_fire",["rune_stone","ruby_heart","obsidian_shard"],70,False,"forge")
rec("r_rune_master_ice","Runa Smoczego Szronu","rune_master_ice",["rune_stone","diamond_heart","szronica_heart"],70,False,"forge")
rec("r_rune_master_air","Runa Burzy Niebios","rune_master_air",["rune_stone","sapphire_heart","silk"],70,False,"forge")
rec("r_rune_master_water","Runa Źródła","rune_master_water",["rune_stone","aquamarine_heart","holy_water"],70,False,"forge")
rec("r_rune_master_earth","Runa Kamiennego Serca","rune_master_earth",["rune_stone","emerald_heart","drenir_heartwood"],70,False,"forge")
# runy – wymagają kamienia runicznego i składnika żywiołu; poznaje się je z „Księgi run lanarskich” (Kowal zna trzy od początku)
rec("r_rune_ember","Runa Żaru","rune_ember",["rune_stone",["wrzatnik_glands","migotnik_bladder","red_dragon_scale"],"sulfur"],30,False,"forge")
rec("r_rune_frost","Runa Szronu","rune_frost",["rune_stone",["szronica_scale","szronica_heart","white_dragon_scale"],"salt"],30,False,"forge")
rec("r_rune_storm","Runa Gromu","rune_storm",["rune_stone",["migotnik_bladder","blue_dragon_scale"],"iron_ingot"],40,False,"forge")
rec("r_rune_edge","Runa Ostrza","rune_edge",["rune_stone","steel_ingot","obsidian_shard"],35,False,"forge")
rec("r_rune_blood","Runa Krwi","rune_blood",["rune_stone","blood_vial",["zlamaniec_leaf","zlamaniec_powder"]],50,False,"forge")
rec("r_rune_end","Runa Kresu","rune_end",["rune_stone","lich_phylactery"],40,False,"forge",forbidden=True)
rec("r_rune_guard","Runa Tarczy","rune_guard",["rune_stone","iron_ingot",["tarczogrzbiet_powder","szronica_scale","wyvern_scale","oak_bark"]],25,False,"forge")
rec("r_rune_hearth","Runa Ogniska","rune_hearth",["rune_stone","ash_powder",["szronica_scale","tarczogrzbiet_powder","animal_fat"]],30,False,"forge")
rec("r_rune_life","Runa Życia","rune_life",["rune_stone","milk_root",["pokutnik_resin","wargul_milk","szarzyca_oil"]],40,False,"forge")
rec("r_rune_endurance","Runa Trwałości","rune_endurance",["rune_stone","iron_ingot",["skalokorzen_powder","skalokorzen_fibers","resin"]],20,False,"forge")
# ---- kuchnia
rec("c_meat","Pieczone mięso","cooked_meat",["raw_meat"],0,True,"cooking")
rec("c_ration","Racje podróżne (3)","ration",["raw_meat","bread","salt"],0,True,"cooking",count=3)
rec("c_fish","Wędzona szronica","smoked_szronica",["szronica_fin","salt"],35,True,"cooking")
rec("c_fish_soup","Zupa rybna","fish_soup",["szronica_fin","water","bread","salt"],40,True,"cooking",count=2)
rec("c_date_sweets","Słodycze","date_sweets",["dates","dates","honey"],30,True,"cooking",count=2)
rec("c_apple_compote","Kompot","apple_compote",["apple","apple","water","honey"],15,True,"cooking",count=2)
rec("c_lard_toast","Grzanki na smalcu","lard_toast",["bread","animal_fat"],0,True,"cooking")
rec("c_dried_meat","Suszone mięso","dried_meat",["raw_meat","salt"],35,True,"cooking",count=2)
rec("c_broth","Rosół","broth",["raw_meat","water","salt","animal_fat"],25,True,"cooking",count=2)
rec("c_morgras_soup","Zupa morgrasów","morgras_soup",["wargul_milk","water","skalokorzen_fibers","skalokorzen_fibers"],50,False,"cooking",count=2)

# ---- normy czasu pracy (minuty gry; talent „Sprawne ręce” i podobne skracają je w grze)
#   kuchnia: pieczeń 20 min, wędzona szronica 35 min, racje (suszenie, 3 szt.) 1 h
#   alchemia: napar/wywar 15 min, maść/pasta/spoiwo 30 min, mikstura/eliksir 40 min, trucizna/olej na broń 45 min,
#             ciecz/proszek do rzucania 60 min (+0,75 min za każdy punkt trudności), esencja żywiołu 8 h
#   kuźnia: wytop sztaby 1–3 h, wyprawianie skóry 2 h, amunicja 1 h, zestaw naprawczy 45 min, sztylet 1,5 h, miecz 3 h,
#           tarcza 2,5 h, płaszcz 2 h, pancerz 4–8 h (wg materiału), runa w kamieniu 1,5 h
import json as _json
_items = {i["id"]: i for i in _json.load(open(os.path.join(OUT, "items.json"), encoding="utf-8"))}
FORGE_MIN = {"f_iron_ingot": 60, "f_steel_ingot": 90, "f_red_steel": 180, "f_leather": 120, "f_arrows": 60, "f_bolts": 60, "f_repair_kit": 45,
             "f_steel_dagger": 90, "f_steel_sword": 180, "f_warhammer": 180, "f_sun_helm": 150, "f_sun_greaves": 180, "f_red_sword": 240, "f_morgras_sword": 180, "f_iron_shield": 150, "f_sun_shield": 180,
             "f_spear": 90, "f_iron_helm": 120, "f_gambeson": 120, "f_plate_greaves": 240, "f_steel_breastplate": 360, "f_lockpick": 45, "f_crossbow": 180,
             "f_fur_cloak": 120, "f_chainmail": 360, "f_zmijorosl_armor": 240, "f_sun_armor": 300, "f_red_plate": 480,
             "f_red_dagger": 120, "f_red_helm": 210, "f_red_shield": 240, "f_red_axe": 240, "f_red_greaves": 300,
             "f_arrows_kurhaniec": 60, "f_arrows_bodkin": 60, "f_arrows_obsidian": 75, "f_bolts_kurhaniec": 60, "f_bolts_steel": 60, "f_bolts_obsidian": 75,
             "f_throwing_knives": 60, "f_scraps_pelt": 30, "f_wyvern_jacket": 300, "f_powder_shot": 60, "f_pistol": 240, "f_arquebus": 300,
             "f_red_dragon_armor": 600, "f_green_dragon_armor": 600, "f_blue_dragon_armor": 600, "f_white_dragon_armor": 600, "f_sea_dragon_armor": 600,
             "f_bone_club": 150, "f_bone_dagger": 120, "f_bone_spear": 150, "f_bone_axe": 180, "f_horn_shield": 180, "f_horned_helm": 180, "f_bone_armor": 300,
             "r_rune_master_fire": 240, "r_rune_master_ice": 240, "r_rune_master_air": 240, "r_rune_master_water": 240, "r_rune_master_earth": 240}
COOK_MIN = {"c_meat": 20, "c_fish": 35, "c_fish_soup": 35, "c_ration": 60, "c_date_sweets": 20, "c_apple_compote": 20,
            "c_lard_toast": 10, "c_dried_meat": 75, "c_broth": 60, "c_morgras_soup": 70}
def _r5(v): return int(round(v / 5.0) * 5)
for r in R:
    st = r.get("station", "alchemy")
    if st == "cooking": r["minutes"] = COOK_MIN.get(r["id"], 30); continue
    if st == "forge":
        r["minutes"] = FORGE_MIN.get(r["id"], 90 if r["id"].startswith("r_rune") else 120); continue
    it = _items.get(r["product"], {}); u = it.get("use") or {}; nm = it.get("name", "")
    if r["product"].startswith("essence_"): m = 480
    elif nm.startswith(("Napar", "Wywar")): m = 15
    elif u.get("throwAbility"): m = 60 + r["skill"] * 0.75
    elif any(sx.get("status", "").startswith("coat_") for sx in u.get("statuses", [])): m = 45 + r["skill"] * 0.75
    elif nm.startswith(("Maść", "Balsam", "Pasta", "Wosk", "Klej", "Górniczy", "Żmijowy", "Atrament", "Świetlista", "Lodowa")) or u.get("consumed") is False: m = 30 + r["skill"] * 0.5
    else: m = 40 + r["skill"] * 0.75
    r["minutes"] = max(15, _r5(m))
# ---- gdzie poznać nieznane receptury kuźni (okno Rzemiosło → Kowalstwo pokazuje je wyszarzone z tą wskazówką)
LEARN_BORN_STEEL = "Tajemnica Durvanu. Born Żelazobrody z Kazalfell zdradzi ją tylko przyjacielowi rodu – pomóż mu odzyskać Kamień Przodków."
LEARN_BORN_OBSIDIAN = "Pokaż odłamek obsydianu Bornowi Żelazobrodemu w Kazalfell. Nauczy cię robić morgraski miecz, strzały i bełty z obsydianowym grotem. Odłamki zostawiają Morgrasi."
OBSIDIAN_RECIPES = ("f_morgras_sword", "f_arrows_obsidian", "f_bolts_obsidian")
LEARN_JONDUR_SILVER = "Pokaż rudę srebra w kuźni w Jondurze. Bywa w żyłach żelaza."
LEARN_SUN = "Ishara, starsza Strażników Wydm w Ashdath, pokaże, jak wiercić płyty tarczogrzbieta. Przynieś jej jedną płytę (tarczogrzbiety: Pustynia Barin-Amal, Wyspa Thadwen)."
LEARN_RUNES = "„Księga run lanarskich” – kuźnia Borna Żelazobrodego w Kazalfell albo Biblioteka Wysokiej Akademii w Elonhall."
LEARN_BRAM = "Wzory zbrojowni Durvanu. Bram Miedzionity, kowal z Durvanu, pokaże je temu, kto pomoże mu sprowadzić rudę z Kazallachu."
LEARN = {"f_red_steel": LEARN_BORN_STEEL, "f_red_sword": LEARN_BORN_STEEL, "f_red_plate": LEARN_BORN_STEEL,
         "f_silver_sword": LEARN_JONDUR_SILVER, "f_silver_dagger": LEARN_JONDUR_SILVER,
         "r_rune_end": "Odczytaj znaki na filakterium licza w plecaku.",
         "f_plate_greaves": "Wykroje płatnerskie pokaże Born Żelazobrody w swojej kuźni w Kazalfell.",
         "f_steel_breastplate": "Wykroje płatnerskie pokaże Born Żelazobrody w swojej kuźni w Kazalfell.",
         "f_sun_shield": LEARN_SUN, "f_sun_armor": LEARN_SUN, "f_sun_helm": LEARN_SUN, "f_sun_greaves": LEARN_SUN,
         "f_zmijorosl_armor": "Sołtys Tamir z Granndilu wie, jak utwardzać płatki żmijorośli. Powie ci, gdy pomożesz wsi oczyścić ścieżki.",
         **{rid: LEARN_BORN_OBSIDIAN for rid in OBSIDIAN_RECIPES},
         "f_red_dagger": LEARN_BRAM, "f_red_helm": LEARN_BRAM, "f_red_shield": LEARN_BRAM, "f_red_axe": LEARN_BRAM, "f_red_greaves": LEARN_BRAM}
# kiedy receptura pojawia się na liście nieznanych: po rozmowie z kowalem, który zna dane źródło (każdy kowal zna jedno),
# pancerz ze żmijorośli – gdy Tamir z Granndilu da zadanie
LEARN_COND = {"f_red_steel": "flag:forgehint_born", "f_red_sword": "flag:forgehint_born", "f_red_plate": "flag:forgehint_born",
              "f_silver_sword": "loc:jondur|item:silver_ore|flag:forgehint_silver", "f_silver_dagger": "loc:jondur|item:silver_ore|flag:forgehint_silver",
              "r_rune_end": "item:lich_phylactery",
              "f_plate_greaves": "flag:forgehint_born", "f_steel_breastplate": "flag:forgehint_born",
              **{rid: "flag:forgehint_born" for rid in OBSIDIAN_RECIPES},
              "f_sun_shield": "flag:forgehint_sun", "f_sun_armor": "flag:forgehint_sun", "f_sun_helm": "flag:forgehint_sun", "f_sun_greaves": "flag:forgehint_sun",
              "f_zmijorosl_armor": "queststarted:sq_zmijorosl|flag:forgehint_zmij",
              # wzory zbrojowni Durvanu – po wzmiance kowala, Borna albo od Brama
              **{rid: "flag:forgehint_durvan|queststarted:sq_red_vein" for rid in ("f_red_dagger", "f_red_helm", "f_red_shield", "f_red_axe", "f_red_greaves")}}
LEARN_WYVERN = "Ithrael Vaelir, kowal z Tharwernu, pokaże wzór temu, kto przyniesie mu łuskę wywerny (wywerny: Smocze Lasy, Wichrowe Grzbiety)."
LEARN_DRAGON = "Bormfar Szalony z Aethren zna jedynego płatnerza, który umie kuć świeżą smoczą łuskę – Ithraela Vaelira z Tharwernu. Wzór kosztuje, a łuski musisz zdobyć sam."
LEARN_BONES = "Thrandur Kościarz z Grodów Drimharów uczy obróbki rogu i kości tylko przyjaciół klanu – najpierw zdobądź szacunek Skadry."
LEARN_MASTER = "Runy mistrzowskie wiążą w kamieniu smocze serce. Ich znaki spisali Lanarowie na tablicach w Drakdornie – Ithrael Vaelir z Tharwernu umie je odczytać."
LEARN.update({"f_wyvern_jacket": LEARN_WYVERN, **{"f_"+c+"_dragon_armor": LEARN_DRAGON for c in ("red","green","blue","white","sea")},
              **{r: LEARN_BONES for r in ("f_bone_club","f_bone_dagger","f_bone_spear","f_bone_axe","f_horn_shield","f_horned_helm","f_bone_armor")},
              **{"r_rune_master_"+e: LEARN_MASTER for e in ("fire","ice","air","water","earth")}})
LEARN_POWDER = "Skradzione szkice zamka – plany cechu rusznikarzy z Kazalfell, które Ostatni Prochmistrz trzyma w swoim warsztacie pod Trzema Gardłami."
LEARN.update({r: LEARN_POWDER for r in ("f_powder_shot", "f_pistol", "f_arquebus")})
LEARN_COND.update({r: "flag:powder_workshop_hint|flag:powder_workshop_found|item:powder_lock_plans" for r in ("f_powder_shot", "f_pistol", "f_arquebus")})
LEARN_COND.update({"f_wyvern_jacket": "loc:tharwern|item:wyvern_scale|flag:forgehint_dragon",
                   **{"f_"+c+"_dragon_armor": "flag:forgehint_dragon|item:"+c+"_dragon_scale" for c in ("red","green","blue","white","sea")},
                   **{r: "questdone:sq_skadra|loc:grody_drimharow|flag:forgehint_bones" for r in ("f_bone_club","f_bone_dagger","f_bone_spear","f_bone_axe","f_horn_shield","f_horned_helm","f_bone_armor")},
                   **{"r_rune_master_"+e: "flag:forgehint_master_runes|queststarted:sq_master_runes" for e in ("fire","ice","air","water","earth")}})
for r in R:
    if r.get("station") == "forge" and not r.get("known"):
        rune = r["id"].startswith("r_rune")
        r["learn"] = LEARN.get(r["id"]) or (LEARN_RUNES if rune else None)
        r["learnCond"] = LEARN_COND.get(r["id"]) or ("flag:forgehint_runes" if rune else None)
# część 46: przepis babki Pippy z Thadwen (nagroda za kaskadę)
rec("thadwen_sun_balm","Słoneczny balsam z Thadwen","thadwen_sun_balm",["honey","tarczogrzbiet_powder","water"],15)
write("recipes", R)
