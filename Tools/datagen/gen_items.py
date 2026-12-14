from common import write, clean, OUT
import os
I = []
def item(id, name, desc, type, value, weight=0.2, stack=1, slot=None, rarity="common", weapon=None, armor=None, use=None, mods=None, cats=None, tags=None, light=0, wiki=None, icon=None):
    I.append(clean({"id":id,"name":name,"desc":desc,"type":type,"value":value,"weight":weight,"stack":stack,"slot":slot,"rarity":rarity,"weapon":weapon,"armor":armor,"use":use,"mods":mods or {},"categories":cats or [],"tags":tags or [],"light":light,"wiki":wiki,"icon":icon}))
def W(mn,mx,t="cut",cls="sword",rng=1,two=False,acc=0,crit=0,ammo=None,pen=0): return {"min":mn,"max":mx,"type":t,"cls":cls,"range":rng,"twoHanded":two,"acc":acc,"crit":crit,"ammo":ammo,"armorPen":pen}
# A(pancerz, blok%, kara do uniku, odporności) – 1 punkt pancerza = 1 obrażenie mniej na trafienie (×skuteczność materiału wobec typu obrażeń)
def A(arm,block=0,pen=0,res=None): return {"armor":arm,"block":block,"evasionPenalty":pen,"resist":res or {}}
def U(**k):
    u = {}
    for key,v in k.items():
        if key=="st": u["statuses"]=[{"status":s,"duration":d,"chance":1,"power":p} for s,d,p in v]
        else: u[key]=v
    return u
def weapon(id,name,desc,value,w,ws,rarity="common",mods=None,tags=None,use=None,wiki=None): item(id,name,desc,"weapon",value,w,1,"weapon",rarity,weapon=ws,mods=mods,tags=tags,use=use,wiki=wiki)
def arm(id,name,desc,slot,value,w,a,rarity="common",mods=None,tags=None,wiki=None): item(id,name,desc,"shield" if slot=="offhand" else "armor",value,w,1,slot,rarity,armor=a,mods=mods,tags=tags,wiki=wiki)

# ===================== BROŃ
weapon("iron_dagger","Żelazny sztylet","Prosty sztylet – przydatny do skórowania i cięcia ziół, w zręcznej ręce zabójczy.",15,0.6,W(2,5,"pierce","dagger",acc=5,crit=8))
weapon("steel_dagger","Stalowy sztylet","Dobrze wyważony, ostry jak brzytwa.",50,0.6,W(3,7,"pierce","dagger",acc=6,crit=10),"uncommon")
weapon("silver_dagger","Srebrny sztylet","Smukłe stalowe ostrze pokryte cienką warstwą srebra. Szczególnie cenione przez łowców nieumarłych. Zadaje nieumarłym o 25% więcej obrażeń w walce wręcz.",120,0.6,W(3,7,"pierce","dagger",acc=6,crit=10),"uncommon",tags=["silvered"])
weapon("red_steel_dagger","Sztylet z Czerwonej Stali","Wykuty w Durvanu z rudy Kazallachu. Nie tępi się.",240,0.6,W(5,9,"pierce","dagger",acc=8,crit=12,pen=0.2),"rare",wiki="Czerwona Stal")
weapon("iron_sword","Żelazny miecz","Typowy miecz najemnika.",35,1.4,W(4,8,"cut","sword"))
weapon("steel_sword","Stalowy miecz","Miecz z dobrej stali, popularny wśród straży Kaldornu.",95,1.4,W(5,10,"cut","sword",acc=3,crit=2),"uncommon")
weapon("silver_sword","Srebrny miecz","Stalowe ostrze pokryte srebrem. Broń wykorzystywana przez tych, którzy stawiają czoła istotom powracającym zza grobu. Zadaje nieumarłym o 25% więcej obrażeń w walce wręcz.",200,1.4,W(5,10,"cut","sword",acc=3,crit=2),"uncommon",tags=["silvered"])
weapon("red_steel_sword","Miecz z Czerwonej Stali","Rdzawoczerwone ostrze z Durvanu – wytrzymalsze i twardsze niż zwykła stal.",420,1.5,W(8,14,"cut","sword",acc=5,crit=4,pen=0.25),"rare",wiki="Czerwona Stal")
weapon("iron_axe","Topór","Topór drwala, który awansował na broń.",30,1.8,W(4,9,"cut","axe",crit=4))
weapon("battle_axe","Topór bojowy","Dwuręczny topór o szerokim ostrzu.",115,3.5,W(7,14,"cut","axe",two=True,crit=6),"uncommon")
weapon("red_steel_axe","Topór z Czerwonej Stali","Dwuręczny topór krasnoludzkich mistrzów.",460,3.6,W(11,19,"cut","axe",two=True,crit=8,pen=0.25),"rare")
weapon("morgras_ripper","Rozpruwacz","Jednoręczny topór wodza morgrasów. Obsydianowe ostrze jest wyszczerbione tak, by szarpać rany.",190,1.9,W(7,13,"cut","axe",acc=2,crit=14,pen=0.10),"rare",
       use={"statuses":[{"status":"bleed","duration":3,"chance":0.20,"power":1}]})
weapon("mace","Buzdygan","Obuch skuteczny przeciw pancerzom i kościom nieumarłych.",40,2.0,W(4,8,"blunt","mace"))
# Młot bojowy – jednoręczny (część 29; wcześniej dwuręczny i prawie taki sam jak „Młot dwuręczny”)
weapon("warhammer","Młot bojowy","Jednoręczny młot o kwadratowym obuchu z krótkim dziobem z tyłu. Wgniata hełmy, a w drugiej ręce zostaje miejsce na tarczę.",110,2.4,W(5,10,"blunt","mace",crit=2,pen=0.1),"uncommon",use={"statuses":[{"status":"stun","duration":1,"chance":0.1,"power":1}]})
weapon("spear","Włócznia","Długie drzewce z grotem – trzyma wroga na dystans.",30,2.2,W(4,9,"pierce","spear",two=True,acc=6))
weapon("morgras_sword","Morgraski miecz","Drewniany rdzeń z rzędami obsydianowych płytek – zadaje głębokie rany cięte. Kruchy, ale bezlitosny.",170,2.0,W(6,12,"cut","sword",crit=6),"uncommon",use=U(st=[("bleed",6,2)]),wiki="Morgraski miecz")
weapon("narwhal_lance","Lanca z kła narwala","Spiralny kieł narwala na drzewcu – broń mamucich jeźdźców Drimharów. Tylko dla olbrzymów.",720,9.0,W(12,22,"pierce","spear",two=True,acc=4,crit=6),"rare",tags=["giant"],wiki="Lanca z kła narwala")
weapon("dune_guardian_spear","Włócznia Strażnika Wydm","Szeroki, złocony grot na drzewcu owiniętym błękitną skórą. Jej boczne żebra chronią drzewce przy uderzeniu w pancerz skorpiona.",1850,2.8,W(14,23,"pierce","spear",two=True,acc=7,crit=5,pen=0.30),"legendary")
weapon("ancestors_hammer","Młot Przodków","Stalowy obuch nosi miedziane znaki dawnych mistrzów Durvanu. Wyważenie pomaga prowadzić młot zarówno przy kowadle, jak i w walce.",760,2.8,W(8,15,"blunt","mace",crit=3,pen=0.15),"rare",mods={"skill_smithing":12})
weapon("giant_club","Maczuga olbrzyma","Pień drzewa okuty żelazem. Dla Drimhara – w sam raz.",60,10.0,W(9,16,"blunt","mace",two=True),tags=["giant"])
weapon("lodowy_kat","Lodowy Kat","Lanarski topór z lodu zahartowanego oddechem śnieżnego smoka. Ostrze w kształcie orła z rozłożonymi skrzydłami.",2200,3.0,W(14,24,"ice","axe",two=True,acc=5,crit=8,pen=0.3),"legendary",mods={"resist_ice":0.3,"spell_ice":0.15},use=U(st=[("frozen",2,1)]),wiki="Lodowy Kat")
weapon("oak_staff","Dębowy kostur","Kostur wędrownego kapłana.",15,1.6,W(2,5,"blunt","staff",two=True),mods={"spell":0.05})
weapon("ash_staff","Jesionowy kij","Lekki kij, w którym drzemie echo żywiołów.",22,1.4,W(2,5,"blunt","staff",two=True),mods={"spell":0.08})
weapon("temple_staff","Kostur świątynny","Kostur ozdobiony symbolem boga – wzmacnia zaklęcia.",190,1.8,W(3,7,"blunt","staff",two=True),"uncommon",mods={"spell":0.15,"energy":5})
weapon("lanar_staff","Kostur lanarski","Kostur z błękitnego kamienia, pokryty lanarskimi glifami.",900,1.5,W(4,8,"blunt","staff",two=True),"rare",mods={"spell":0.25,"energy":15,"strain_resist":0.1})
weapon("golden_willow_staff","Korzeń Złotej Wierzby","Kostur z korzenia Złotej Wierzby z bursztynem na szczycie. Wzmacnia magię ziemi, ale niesie echo złota wyrwanego, nie zebranego.",1500,1.6,W(4,8,"blunt","staff",two=True),"legendary",mods={"spell_earth":0.35,"spell":0.1,"trade":-0.1},wiki="Korzeń Złotej Wierzby")
weapon("hunting_bow","Łuk myśliwski","Prosty łuk z cisu.",30,1.0,W(3,7,"pierce","bow",rng=7,two=True,ammo="arrows"))
weapon("elven_longbow","Długi łuk elfów","Łuk z Zielonej Grani – elfy z Bezkresnej Puszczy słyną z łuków i strzał.",180,1.1,W(5,10,"pierce","bow",rng=9,two=True,acc=6,crit=5,ammo="arrows"),"uncommon")
weapon("crossbow","Kusza","Ciężka kusza – przebija pancerze.",125,3.0,W(7,12,"pierce","crossbow",rng=7,two=True,acc=4,ammo="bolts",pen=0.3),"uncommon")
weapon("drimhar_bow","Łuk olbrzyma","Łuk wielki jak człowiek.",160,4.0,W(8,14,"pierce","bow",rng=8,two=True,ammo="arrows"),tags=["giant"])
# --- broń z podręcznika „Arthalion RPG” (rozdz. 10.4): cechy przełożone na mechanikę gry
#     Ogłuszająca → szansa na ogłuszenie, Przebijająca → przebicie pancerza, Szybka → celność/kryt., Powolna → kara do celności,
#     Unieruchamiająca → szansa na unieruchomienie, Przeładowanie → kusze/broń prochowa.
def ST(*l): return {"statuses":[{"status":s,"duration":d,"chance":c,"power":p} for s,d,c,p in l]}
weapon("last_witness","Ostatni Świadek","Smukły sztylet z Czerwonej Stali, noszony niegdyś przez królewskiego śledczego. Na głowni wyryto imiona ludzi, których zeznania doprowadziły do skazania potężnych możnowładców. Ostatnie miejsce pozostawiono puste.",1650,0.6,W(7,12,"pierce","dagger",acc=10,crit=16,pen=0.25),"legendary",use=ST(("bleed",3,0.2,1)),wiki="Czerwona Stal")
weapon("knife","Nóż","Zwykły nóż – do chleba, do lin, do wszystkiego. W walce lepszy niż nic.",8,0.3,W(1,4,"cut","dagger",acc=6,crit=6))
weapon("knuckles","Kastet","Żelazne kółka na palce. Ulubiony argument portowych oprychów.",18,0.3,W(2,4,"blunt","dagger",acc=6),use=ST(("stun",1,0.08,1)))
weapon("cudgel","Pałka","Okuta pałka strażnika – nie zabija, ale skutecznie kładzie spać.",14,1.2,W(3,6,"blunt","mace"),use=ST(("stun",1,0.12,1)))
weapon("spiked_club","Pałka z kolcami","Pałka nabita gwoździami. Broń chłopskich buntów i zbójów.",60,1.6,W(4,9,"pierce","mace",pen=0.15))
weapon("war_pick","Nadziak","Młot z dziobem – przebija kolczugi i hełmy.",70,1.8,W(4,9,"pierce","mace",crit=3,pen=0.35))
weapon("flail","Kiścień","Kula na łańcuchu – omija tarczę, ale trudno nad nią panować.",120,2.2,W(5,11,"blunt","mace",acc=-4,crit=6),"uncommon",use=ST(("stun",1,0.15,1)))
weapon("saber","Szabla","Zakrzywiona, lekka głownia – broń jeźdźców ze stepów Antryianu.",70,1.2,W(4,9,"cut","sword",acc=5,crit=4))
weapon("rapier","Rapier","Smukła, długa klinga mistrzów szermierki z Elonhall. Szybka i zdradliwa.",140,1.0,W(4,9,"pierce","sword",acc=8,crit=8),"uncommon")
weapon("greatsword","Miecz dwuręczny","Długi miecz na dwie ręce – powolny, ale tnie jak kosa.",110,3.2,W(8,15,"cut","sword",two=True,acc=-2,crit=5),"uncommon")
weapon("glaive","Glewia","Szerokie ostrze na długim drzewcu – trzyma wroga na dystans.",140,3.0,W(6,12,"cut","spear",two=True,acc=4,pen=0.15),"uncommon")
weapon("halberd","Halabarda","Topór, kolec i hak na jednym drzewcu. Broń straży miejskiej Kaldornu.",210,3.6,W(8,15,"cut","spear",two=True,acc=2,crit=4,pen=0.2),"uncommon")
weapon("great_maul","Młot dwuręczny","Kowadło na kiju. Kto oberwie, ten nie wstaje.",210,5.5,W(10,18,"blunt","mace",two=True,acc=-4,crit=4),"uncommon",use=ST(("stun",1,0.2,1)))
weapon("catch_pole","Łapacz","Drzewce z kolczastą pętlą – łowcy niewolników i nagród chwytają nim zbiegów.",35,2.4,W(1,3,"pierce","spear",two=True,acc=4),use=ST(("root",2,0.45,1)))
weapon("storm_blade","Ostrze Burzy","Broń Pożeraczy Dusz, czcicieli Buaana. Po klindze pełzają błękitne wyładowania – najgroźniejsze dla tych, którzy noszą metal.",1600,1.3,W(8,14,"air","sword",acc=6,crit=6,pen=0.2),"legendary",mods={"spell_air":0.1},use=ST(("shocked",2,0.3,1)),wiki="Pożeracze Dusz")
weapon("short_bow","Krótki łuk","Lekki łuk jeźdźców – Krwawe Pióra strzelają z niego w pełnym galopie.",35,0.8,W(2,6,"pierce","bow",rng=6,two=True,acc=4,crit=3,ammo="arrows"))
weapon("longbow","Długi łuk","Łuk wysoki jak człowiek. Wymaga siły, ale strzała przebija kolczugę.",245,1.3,W(5,11,"pierce","bow",rng=9,two=True,acc=2,crit=4,ammo="arrows",pen=0.15),"uncommon")
weapon("heavy_crossbow","Ciężka kusza","Naciągana korbą. Powolna, ale bełt przebija płytę.",420,4.5,W(11,19,"pierce","crossbow",rng=8,two=True,acc=2,crit=4,ammo="bolts",pen=0.4),"rare")
weapon("arquebus","Arkebuz","Rura, proch i ołów z warsztatów Dzielnicy Prochowej w Kazalfell. Huk słychać w trzech wsiach.",755,4.0,W(13,24,"pierce","crossbow",rng=8,two=True,acc=-4,crit=6,ammo="powder_shot",pen=0.5),"rare")
# część 80: skradzione plany zamka – w skrzyni Prochmistrza; uczą broni prochowej (kuźnia)
item("powder_lock_plans","Skradzione szkice zamka","Sześć arkuszy z pieczęcią cechu rusznikarzy z Kazalfell: zamek skałkowy, lufa, łoże i miarka prochu. Na marginesach Prochmistrz dopisał własne poprawki. Uczy wykuwania pistoletu, arkebuza i pocisków z prochem (Kuźnia).","book",420,0.3,1,rarity="rare",use={"script":"recipe:f_powder_shot;recipe:f_pistol;recipe:f_arquebus"})
weapon("eye_of_kazalfell","Oko Kazalfell","Dwuręczna rusznica Ostatniego Prochmistrza. Na długiej lufie osadził mosiężny celownik w kształcie oka. Na kolbie wciąż widać spiłowany znak cechu.",2400,4.6,W(20,33,"pierce","crossbow",rng=10,two=True,acc=5,crit=10,ammo="powder_shot",pen=0.55),"legendary",tags=["unique"])
weapon("pistol","Pistolet","Krótka broń prochowa – jeden strzał, potem długie ładowanie.",360,1.4,W(9,16,"pierce","crossbow",rng=5,acc=-2,crit=6,ammo="powder_shot",pen=0.4),"rare")
item("powder_shot","Pocisk i proch","Ołowiana kula z odmierzoną porcją prochu.","ammo",3,0.05,99)
item("arrows","Strzały","Wiązka strzał.","ammo",1,0.02,99)
item("bolts","Bełty","Bełty do kuszy.","ammo",2,0.04,99)
item("throwing_knives","Noże do rzucania","Wyważone noże. Rzuć w cel (U).","consumable",4,0.1,20,use=U(throwAbility="throw_knife_item"))

# ===================== TARCZE / DRUGA RĘKA
arm("wooden_shield","Drewniana tarcza","Okrągła tarcza z desek.","offhand",15,3.0,A(0,15,1))
arm("iron_shield","Żelazna tarcza","Ciężka, solidna tarcza.","offhand",65,5.0,A(1,22,2),"uncommon")
arm("red_steel_shield","Tarcza z Czerwonej Stali","Krasnoludzka tarcza z Durvanu.","offhand",380,4.5,A(2,28,2),"rare")
arm("sun_shield","Słoneczna Tarcza","Tarcza z pancerza tarczogrzbieta złocistego – odbija światło i żar.","offhand",520,3.0,A(2,30,1,{"fire":0.2}),"rare",wiki="Słoneczna Tarcza")
item("torch","Pochodnia","Smolna pochodnia do drugiej ręki. Wypalona się rozpada, a z plecaka zapalasz następną.","tool",2,0.5,10,"offhand",light=6)
item("lantern","Latarnia","Lepsza od pochodni – jaśniejsza i nie gaśnie na wietrze. Pustą napełnisz olejem do latarni.","tool",45,1.0,1,"offhand",light=8)

# ===================== PANCERZE
arm("buckler","Puklerz","Mała, okrągła tarcza do parowania – nie zawadza przy szybkiej walce.","offhand",35,1.2,A(0,12,0))
arm("pavise","Pawęż","Wysoka tarcza piechoty. Za nią można przeczekać deszcz strzał.","offhand",175,7.5,A(2,34,4),"uncommon")
arm("linen_shirt","Lniana koszula","Zwykła koszula.","body",3,0.5,A(0))
arm("gambeson","Przeszywanica","Pikowany kaftan – tani, ale chroni.","body",30,3.0,A(2,0,1))
arm("leather_jacket","Skórzana kurtka","Utwardzana skóra.","body",28,2.5,A(2,0,0))
arm("troll_hide_jacket","Kaftan ze skóry trolla","Kaftan uszyty z grubej, niezwykle żywotnej skóry trolla. Podobno zachowuje ona część niezwykłych właściwości dawnego właściciela.","body",180,3.5,A(3),"uncommon",mods={"regen_pct":0.25})
arm("studded_leather","Kurtka nabijana ćwiekami","Skóra wzmocniona metalem.","body",70,4.0,A(3,0,1),"uncommon")
arm("zmijorosl_armor","Pancerz ze żmijorośli","Skórznia wzmocniona utwardzonymi płatkami żmijorośli – niezwykle lekka i wytrzymała.","body",320,2.5,A(4,0,0,{"poison":0.15}),"rare",wiki="Żmijorośl")
arm("chainmail","Kolczuga","Plecionka z żelaznych kółek.","body",140,8.0,A(4,0,3),"uncommon")
arm("scale_armor","Zbroja łuskowa","Stalowe łuski na skórzanym kaftanie.","body",220,10.0,A(5,0,5),"uncommon")
arm("steel_breastplate","Stalowy napierśnik","Zbroja płytowa straży królewskiej.","body",380,12.0,A(6,0,7),"rare")
arm("red_steel_plate","Zbroja z Czerwonej Stali","Arcydzieło płatnerzy z Durvanu.","body",950,11.0,A(7,0,6),"rare")
arm("sun_armor","Słoneczny Pancerz","Zbroja z pancerza tarczogrzbieta – odbija światło i żar.","body",780,7.0,A(5,0,3,{"fire":0.3}),"rare",wiki="Słoneczny Pancerz")
arm("priest_robe","Szaty kapłańskie","Szaty w barwach żywiołu – społecznie oczekiwany strój kapłana.","body",25,1.5,A(0),mods={"spell":0.05,"oglada":1})
arm("hooded_robe","Szata z kapturem","Ukrywa twarz – i to, czego nie powinno być widać.","body",20,1.5,A(0),mods={"skill_stealth":5,"spell":0.03})
arm("lanar_robe","Szata lanarska","Błękitna tkanina, która nie płowieje od tysiącleci.","body",1100,1.0,A(2),"legendary",mods={"spell":0.2,"energy":15,"strain_resist":0.15})
arm("drimhar_furs","Futra mamucie","Strój olbrzyma z futer mamutów i trofeów z polowań.","body",90,9.0,A(3,0,0,{"ice":0.3}),tags=["giant"])
arm("giant_mail","Kolczuga olbrzyma","Kolczuga wykuta dla Drimhara.","body",260,20.0,A(5,0,3),"uncommon",tags=["giant"])
arm("leather_cap","Skórzany czepiec","","head",10,0.5,A(1),tags=["fits_all"])
arm("iron_helm","Żelazny hełm","","head",45,2.0,A(1,0,1))
arm("red_steel_helm","Hełm z Czerwonej Stali","","head",320,2.0,A(2,0,1),"rare")
arm("priest_circlet","Diadem kapłański","Srebrny diadem z symbolem żywiołu.","head",120,0.3,A(0),"uncommon",mods={"spell":0.07,"wola":1})
arm("stone_tiara","Kamienna Tiara","Druidyczny artefakt Arendy Szarokorej. Srebro przebija spod kamiennej skorupy jak korzenie uwięzione w skale.","head",1400,2.0,A(1),"legendary",mods={"spell_earth":0.25,"wola":1,"resist_earth":0.2},wiki="Kamienna Tiara")
arm("drimhar_helm","Rogaty hełm olbrzyma","","head",70,4.0,A(2),tags=["giant"])
arm("chain_coif","Czepiec kolczy","Kolcza kaptur-kapuza osłaniająca głowę i kark.","head",140,1.5,A(1,0,1),"uncommon")
arm("sun_helm","Słoneczny hełm","Hełm z płyt pancerza tarczogrzbieta złocistego – lekki i chłodny w pustynnym żarze.","head",420,1.2,A(2,0,0,{"fire":0.1}),"rare",wiki="Słoneczny Pancerz")
arm("sun_greaves","Słoneczne nagolenniki","Płyty tarczogrzbieta na skórzanej podstawie.","legs",520,2.5,A(2,0,1,{"fire":0.1}),"rare",wiki="Słoneczny Pancerz")
arm("red_steel_greaves","Nogawice z Czerwonej Stali","Płatnerska robota z Durvanu. Nie rdzewieją.","legs",700,5.0,A(3,0,2),"rare",wiki="Czerwona Stal")
arm("linen_trousers","Lniane spodnie","","legs",3,0.5,A(0),tags=["fits_all"])
arm("leather_trousers","Skórzane spodnie","","legs",18,1.5,A(1))
arm("chain_leggings","Kolcze nogawice","","legs",90,4.0,A(2,0,1),"uncommon")
arm("plate_greaves","Nagolenniki płytowe","","legs",160,5.0,A(2,0,2),"rare")
arm("giant_gambeson","Przeszywanica olbrzyma","Pikowany kaftan uszyty na drimharską miarę – z płótna starczyłoby na trzy zwykłe.","body",45,6.0,A(2,0,1),tags=["giant"])
arm("giant_leather_jacket","Skórzany kaftan olbrzyma","Utwardzana skóra mamuta, zszyta grubym rzemieniem.","body",42,5.0,A(2,0,0),tags=["giant"])
arm("giant_leggings","Spodnie z mamuciej skóry","","legs",40,4.0,A(1),tags=["giant"])
arm("travel_cloak","Płaszcz podróżny","Chroni przed deszczem i chłodem.","cloak",15,1.0,A(0,0,0,{"ice":0.1}),tags=["fits_all"])
arm("fur_cloak","Futrzany płaszcz","Ciepły płaszcz – niezbędny zimą w górach.","cloak",60,2.0,A(0,0,0,{"ice":0.3}),tags=["fits_all"])
arm("dreamers_shroud","Całun Śniących","Cienki, granatowy płaszcz przetykany bladą nicią. Tkanina nie szeleści w ruchu, a pod kapturem najciemniejsze ścieżki rysują się wyraźniej.","cloak",2100,0.7,A(1),"legendary",mods={"speed_pct":0.08,"skill_stealth":12,"darkvision":3},tags=["fits_all"])
arm("dark_cloak","Ciemny płaszcz","Pomaga wtopić się w cień.","cloak",35,1.0,A(0),mods={"skill_stealth":5},tags=["fits_all"])
arm("elven_cloak","Elfi płaszcz","Tkanina mieni się barwami lasu.","cloak",210,0.6,A(0),"rare",mods={"skill_stealth":10,"evasion":3},tags=["fits_all"])
arm("desert_wrap","Pustynna chusta","Strój Pustynnych Elfów – chroni przed żarem.","cloak",50,0.8,A(0,0,0,{"fire":0.15}),tags=["fits_all"])
# biżuteria
arm("amber_amulet","Bursztynowy amulet","Ciepły bursztyn zatrzymujący światło.","amulet",80,0.1,A(0),"uncommon",mods={"hp":8})
for god, name, desc, mods in (
    ("vinri", "Symbol Vinriego", "Święty amulet Vinriego przedstawiający krąg z kroplą wody.", {"resist_water":0.1,"energy":5}),
    ("tigarus", "Symbol Tigarusa", "Święty amulet Tigarusa w kształcie płonącego oka.", {"resist_fire":0.1,"dmg":0.05}),
    ("pansus", "Symbol Pansusa", "Święty amulet Pansusa z runą Złotej Wierzby.", {"armor":1,"resist_poison":0.1}),
    ("buaan", "Symbol Buaana", "Święty amulet Buaana w kształcie wiru tornada.", {"evasion":3,"resist_air":0.1}),
    ("orillan", "Symbol Orillana", "Święty amulet Orillana w kształcie pary lodowych skrzydeł.", {"resist_ice":0.15,"hp":5}),
):
    arm("symbol_" + god, name, desc, "amulet", 40, 0.1, A(0), mods=mods)
arm("lanar_eye","Oko Lanara","Błękitny kryształ z trzecim okiem wyrzeźbionym w środku. Pozwala dostrzec przepływy energii.","amulet",950,0.1,A(0),"legendary",mods={"sight":2,"spell":0.12,"darkvision":3})
arm("ash_feather","Popielne Pióro","Amulet Kurraka: pióro kurhańca zatopione w zastygłym popiele z kości. Ciepłe w dotyku – płomienie ustępują przed tym, kto je nosi, i chętniej go słuchają.","amulet",340,0.1,A(0),"rare",mods={"resist_fire":0.25,"spell_fire":0.1,"wola":1})
arm("harvest_wreath","Dożynkowy wianuszek","Wieniec z maków, chabrów i kłosów, noszony na głowie. Starościna dożynek uplotła go dla zwycięzcy zawodów.","head",60,0.1,A(0),"uncommon",mods={"oglada":1,"trade":0.05},tags=["fits_all"])
arm("arenda_amulet","Amulet kręgu Arendy","Krążek z kory zalanej srebrem, przewiązany korzeniem, który nie usycha. Druidzi z kręgu Arendy dają go tym, którzy oddali lasowi to, co do niego należy.","amulet",420,0.1,A(0),"rare",mods={"kondycja":1,"resist_death":0.15})
arm("ancestor_stone","Kamień Przodków","Krasnoludzki kamień o rubinowej barwie, w którym ukryto duszę przodka. Szepcze, gdy grozi niebezpieczeństwo.","amulet",300,0.5,A(0),"rare",mods={"resist_death":0.3,"wola":1})
arm("silver_ring","Srebrny pierścień","","ring",60,0.05,A(0),mods={"oglada":1})
arm("ring_vigor","Pierścień krzepy","","ring",220,0.05,A(0),"uncommon",mods={"hp":10,"kondycja":1})
arm("ring_focus","Pierścień skupienia","","ring",240,0.05,A(0),"uncommon",mods={"spell":0.1,"energy":8})
arm("ring_shadow","Pierścień cienia","","ring",230,0.05,A(0),"uncommon",mods={"skill_stealth":10,"evasion":3})
arm("night_wanderer_ring","Pierścień Nocnego Wędrowca","W ciemnym oczku obsydianowej obrączki widać cienki, srebrny sierp.","ring",550,0.05,A(0),"rare",mods={"darkvision":2,"kondycja":1,"speed_pct":0.05})
arm("golden_ring_council","Złoty Pierścień Rady","Pierścień członka Rady Złotych Pierścieni w Elonhall.","ring",600,0.05,A(0),"rare",mods={"trade":0.1,"oglada":1})

# ===================== JEDZENIE
def food(id,name,desc,value,food,w=0.3,st=None,extra=None,tags=None):
    u = {"food":food}
    if st: u["statuses"]=[{"status":s,"duration":d,"chance":1,"power":1} for s,d in st]
    if extra: u.update(extra)
    item(id,name,desc,"food",value,w,20,use=u,tags=tags)
food("ration","Racja podróżna","Suchary, ser i suszone mięso na jeden dzień drogi.",3,50,0.5)
food("bread","Chleb","Bochenek chleba.",2,25)
food("cheese","Ser","Krąg sera.",4,25)
food("apple","Jabłko","",1,10,0.1)
food("dried_meat","Suszone mięso","",5,35)
food("smoked_fish","Wędzona ryba","Specjalność Vindilu.",4,50)
food("raw_meat","Surowe mięso","Lepiej upiec przy ogniu.",2,10,0.5)
food("cooked_meat","Pieczone mięso","",6,40,0.5)
food("szronica_fin","Płetwa szronicy","Lokalny przysmak Galithii.",12,25)
food("blekitnik","Błękitnik","Miód pitny z Ankandilu – ciemnozłoty z błękitnym połyskiem, z nektaru modrzenicy. Rozgrzewa i uspokaja.",40,10,0.8,[("warmth",300),("calm",200),("drunk",100)])
food("ale","Piwo","",2,8,0.6,[("drunk",60)])
food("wine","Wino z Winnych Stopni","Słynne wino z Kazalfell.",25,8,0.8,[("drunk",80)])
food("dates","Daktyle","Z oaz Barin-Amal.",4,20,0.2)
food("date_sweets","Słodycze","Kulki z daktyli zlepionych miodem.",6,25,0.16,extra={"energy":5})
food("apple_compote","Kompot","Jabłka gotowane w wodzie z miodem.",4,18,0.30,extra={"energy":4})
food("lard_toast","Grzanki na smalcu","Chleb zrumieniony na wytopionym tłuszczu.",4,32,0.25)
food("broth","Rosół","Tłusty, rozgrzewający wywar mięsny.",4,26,0.40,[("warmth",60)],extra={"energy":7},tags=["soup"])
food("morgras_soup","Zupa morgrasów","Gęsta zupa z mleka wargula i długo gotowanego skałokorzenia.",18,36,0.30,[("warmth",80)],extra={"energy":10},tags=["soup"])
food("smoked_szronica","Wędzona szronica","Płetwa szronicy uwędzona w soli.",15,50,0.30,extra={"energy":4})
food("fish_soup","Zupa rybna","Rozgrzewająca zupa z płetwy szronicy, zagęszczona chlebem.",9,35,0.45,[("warmth",70)],extra={"energy":6},tags=["soup"])
item("dried_czerwiec","Suszone czerwce","Garść wysuszonych chrząszczy z roju czerwców. Człowiek się nimi nie naje, ale błyskoloty i peszaki przepadają za nimi.","food",1,0.05,50,use={"food":3},tags=["alchemy_trade"])   # przysmak do oswajania; skupują tylko zielarka i alchemik
item("horse_feed","Obrok","Pasza dla wierzchowca. Konie potrzebują jej zimą i na pustyni, mamuty tylko zimą.","food",3,1.0,30)
item("water","Woda","Fiolka czystej wody – podstawowy rozpuszczalnik alchemików i ratunek na pustyni.","ingredient",1,0.5,20,cats=["Woda"],use={"food":2,"fatigue":-2})

# ===================== SKŁADNIKI (Alchemia z wiki)
def ing(id,name,desc,value,cats,w=0.05,rarity="common",use=None,tags=None):
    item(id,name,desc,"ingredient",value,w,50,rarity=rarity,cats=cats,use=use,tags=tags,wiki="Alchemia")
ing("milk_root","Korzeń mlecznika","Podstawowy składnik leczniczy. Surowy powoduje nudności.",4,["Leczenie","Regeneracja"])
ing("zimnica_leaf","Liść zimnicy","Obniża gorączkę, wzmacnia odporność.",4,["Choroby","Odtruwanie","Ochrona"])
ing("zimnica_root","Korzeń zimnicy","Stabilizator mikstur przeciw jadom i chorobom.",6,["Odtruwanie","Choroby"])
ing("szarzyca_leaf","Liść szarzycy","Łagodzi ból i stan zapalny.",4,["Leczenie","Choroby"])
ing("szarzyca_oil","Olejek z szarzycy","Koncentrat przeciwbólowy.",12,["Leczenie","Regeneracja"])
ing("szarzyca_root","Korzeń szarzycy","Łagodzi gorączkę i wyczerpanie.",6,["Choroby","Uspokojenie","Wytrzymałość"])
ing("wolfflower_petals","Płatki wilczego kwiatu","Trujące.",5,["Trucizna"])
ing("wolfflower_pollen","Pyłek wilczego kwiatu","Składnik środków nasennych.",7,["Sen","Trucizna"])
ing("wolfflower_sap","Sok wilczego kwiatu","Skoncentrowana toksyna.",9,["Sen","Trucizna"])
ing("viper_tongue_leaf","Liść gadziego języka","Silnie uspokajający i nasenny.",5,["Sen","Uspokojenie"])
ing("viper_tongue_root","Korzeń gadziego języka","",7,["Sen","Uspokojenie"])
ing("viper_tongue_sap","Sok gadziego języka","Środek zwiotczający używany do Proszku Nasennego i Kapsułki Paraliżującej.",10,["Sen","Uspokojenie","Paraliż"])
ing("modrzenica_pollen","Pyłek modrzenicy ligortańskiej","Magazynuje światło dzienne i oddaje je po zmroku.",14,["Światło","Magia"])
ing("modrzenica_petals","Płatki modrzenicy ligortańskiej","Składnik świecących maści i atramentów.",10,["Światło"])
ing("zastojnica_spores","Zarodniki zastojnicy","Ciężkie zarodniki spowalniające reakcje.",12,["Paraliż","Percepcja","Trucizna"])
ing("zastojnica_skin","Skórka zastojnicy","Spowalnia uwalnianie substancji.",10,["Paraliż","Trucizna"])
ing("szelma_extract","Wyciąg z Czarnej Szelmy","Silny narkotyk z brzegów Maury.",25,["Halucynacje","Uspokojenie","Trucizna"])
ing("szelma_root","Korzeń Czarnej Szelmy","Wzmacniacz środków nasennych.",15,["Sen","Halucynacje","Uspokojenie"])
ing("zlamaniec_leaf","Liść złamańca","Zaburza krzepnięcie krwi. Rośnie tam, gdzie ziemię przesiąkła krew.",14,["Krwawienie","Trucizna"])
ing("zlamaniec_powder","Sproszkowana łodyga złamańca","Nanoszona na broń utrudnia krzepnięcie ran.",18,["Krwawienie","Trucizna"])
ing("rdzawnik_sap","Sok z rdzawnika","Powoduje szybką korozję metalu.",12,["Korozja","Kwas"])
ing("rdzawnik_spores","Zarodniki rdzawnika","Infekują metal.",9,["Korozja"])
ing("rdzawnik_silver","Srebrny ekstrakt z rdzawnika","Baza Kwasu Wszechtrawiącego.",45,["Korozja","Kwas","Trucizna"],rarity="uncommon")
ing("zmijorosl_petal","Płatek żmijorośli","Po utwardzeniu lekki i wytrzymały.",20,["Ochrona","Krwawienie"])
ing("zmijorosl_nectar","Nektar żmijorośli","Kwas trawienny rozpuszczający tkanki i metal.",25,["Kwas","Korozja"])
ing("zmijorosl_seeds","Nasiona żmijorośli","Toksyna podobna do jadu węża.",15,["Trucizna"])
ing("zmijorosl_fibers","Włókna pnączy żmijorośli","Mocne i elastyczne.",12,["Przyczepność","Ochrona"])
ing("zludokwiat_nectar","Nektar złudokwiatu","Baza mikstur percepcji i iluzji.",40,["Halucynacje","Percepcja","Magia"],rarity="uncommon")
ing("zludokwiat_petals","Płatki złudokwiatu","Zacierają magiczną aurę przedmiotów.",30,["Kamuflaż","Magia"],rarity="uncommon")
ing("zludokwiat_stamens","Pręciki złudokwiatu","Najsilniej halucynogenna część.",35,["Halucynacje","Percepcja"],rarity="uncommon")
ing("skalokorzen_fibers","Włókna skałokorzenia","Zatrzymują dużo wilgoci.",8,["Woda","Wytrzymałość"])
ing("skalokorzen_powder","Sproszkowany skałokorzeń","Bogaty w minerały.",10,["Wytrzymałość","Ziemia"])
ing("noctus_flower","Kwiat Noctusa","Katalizator magii zależny od fazy księżyca.",30,["Magia"],rarity="uncommon")
ing("noctus_nectar","Nektar Noctusa","Wzmacnia magię.",35,["Magia"],rarity="uncommon")
ing("willow_leaf","Liść Złotej Wierzby","Legendarny reagent ziemi i szczęścia – zachowane liście warte są fortunę.",600,["Ziemia","Magia","Szczęście"],rarity="legendary")
ing("willow_bark","Sproszkowana kora Złotej Wierzby","Katalizator magii ziemi.",350,["Ziemia","Magia"],rarity="rare")
ing("lisciopior_feather","Pióro liściopióra","Rzadki składnik Eliksiru Uważności. Zabicie liściopióra to tabu.",60,["Percepcja","Kamuflaż"],rarity="uncommon")
ing("snail_slime","Śluz ślimaka skalnego","Niezwykle przyczepny.",8,["Przyczepność"])
ing("hasai_gland","Gruczoł jadowy Hasai","Źródło trucizny paraliżującej.",55,["Trucizna","Paraliż"],rarity="uncommon")
ing("hasai_saliva","Ślina Hasai","Neutralizuje jad.",40,["Odtruwanie","Ochrona"],rarity="uncommon")
ing("szronica_heart","Serce szronicy","Pozostaje zimne nawet sto dni po śmierci.",35,["Lód","Ochrona"])
ing("szronica_scale","Łuska szronicy","Reagent chłodzący.",12,["Lód","Ochrona"])
ing("wargul_acid","Sok żołądkowy wargula","Niezwykle silny środek trawiący.",30,["Kwas","Korozja"])
ing("wargul_milk","Mleko wargula","Bardzo kaloryczne.",15,["Wytrzymałość","Regeneracja"])
ing("wargul_nose","Nos wargula","Gwiaździste wypustki węchowe. Składnik Eliksiru Uważności i Eliksiru Czujności.",20,["Percepcja"])
ing("wrzatnik_glands","Gruczoły szyjne wrzątnika","Dwie wydzieliny reagujące w gorącą pianę.",25,["Ogień"])
ing("migotnik_bladder","Pęcherz gazowy migotnika","Lekki, łatwopalny gaz.",14,["Ogień","Powietrze"])
ing("migotnik_organ","Organ świetlny migotnika","Emituje blade światło.",12,["Światło"])
ing("blyskolot_glands","Gruczoły świetlne błyskolota","Barwa zależy od pobudzenia zwierzęcia.",14,["Światło"])
ing("wyvern_venom_gland","Gruczoł jadowy wywerny","W recepturze Gazu Paraliżującego jad wywerny zastępuje zarodniki zastojnicy.",45,["Trucizna","Paraliż"],rarity="uncommon")
ing("wyvern_scale","Łuska wywerny","Drobna, twarda łuska – składnik maści ochronnych.",18,["Ochrona","Odtruwanie"])
ing("kurhaniec_fat","Tłuszcz kurhańca","Ogranicza utratę wilgoci.",10,["Ochrona","Wytrzymałość"])
ing("kurhaniec_bile","Żółć kurhańca","Leczy zatrucia pokarmowe.",12,["Odtruwanie","Choroby"])
ing("tarczogrzbiet_powder","Proszek z pancerza tarczogrzbieta","Odbija światło i chroni przed gorącem.",18,["Ochrona","Ogień"])
ing("czerwiec_powder","Sproszkowany pancerz czerwca","Silny środek pobudzający – uzależnia. Także czerwony barwnik.",22,["Pobudzenie","Percepcja","Wytrzymałość"])
ing("bat_eye","Oko nietoperza","Składnik Esencji Nocy.",6,["Widzenie w ciemności","Percepcja"])
ing("spider_venom_gland","Gruczoł jadowy olbrzymiego pająka","Źródło silnej trucizny.",20,["Trucizna"])
ing("spider_silk_gland","Gruczoł przędny olbrzymiego pająka","Reagent do mocnych klejów.",18,["Przyczepność","Ochrona"])
ing("spider_hemolymph","Hemolimfa olbrzymiego pająka","Neutralizuje pajęczy jad.",15,["Odtruwanie"])
ing("scorpion_gland","Gruczoł jadowy olbrzymiego skorpiona","Jedna z najsilniejszych trucizn.",35,["Trucizna"])
ing("pokutnik_resin","Żywica pokutnika","Przyspiesza zrastanie drewna i tkanek.",40,["Leczenie","Regeneracja"],rarity="uncommon")
ing("skamielec_crystal","Kryształ ze skamielca","Magazynuje śladową energię ziemi.",45,["Ziemia","Magia","Ochrona"],rarity="uncommon")
ing("mykari_spores","Zarodniki Mykari","Ekstremalnie niebezpieczne – zakazany reagent.",80,["Trucizna","Regeneracja","Magia"],rarity="rare",tags=["forbidden"])
ing("mykari_mycelium","Wysuszona grzybnia Mykari","Oddziałuje na układ nerwowy.",50,["Trucizna","Paraliż","Percepcja"],rarity="uncommon")
ing("piaskun_sand","Piasek z ciała piaskuna","Katalizator magii ziemi i powietrza.",40,["Ziemia","Powietrze","Magia"],rarity="uncommon")
ing("peszak_whisker","Wibrys peszaka","Składnik mikstur szczęścia.",20,["Szczęście"],rarity="uncommon")
ing("thief_brain","Mózg Złodzieja Myśli","Poprawia pamięć, przywraca wspomnienia.",150,["Pamięć","Percepcja"],rarity="rare")
ing("thief_wing","Skrzydło Złodzieja Myśli","Składnik preparatów snu i wizji.",110,["Sen","Pamięć","Halucynacje"],rarity="rare")
for col, cname, el, heart, hname in [("red","czerwonego","Ogień","ruby_heart","Rubinowe serce"),("green","zielonego","Ziemia","emerald_heart","Szmaragdowe serce"),("blue","niebieskiego","Elektryczność","sapphire_heart","Szafirowe serce"),("white","białego","Lód","diamond_heart","Diamentowe serce"),("sea","morskiego","Woda","aquamarine_heart","Akwamarynowe serce")]:
    nm = cname + " smoka"
    ing(col+"_dragon_scale","Łuska "+nm,"Smocza łuska – trofeum Łowców Smoków.",120,[el,"Ochrona"],rarity="rare")
    ing(col+"_dragon_blood","Krew "+nm,"Katalizator smoczej magii.",180,[el,"Magia"],rarity="rare")
    ing(heart,hname+" "+nm,"Kryształowy rdzeń smoczego serca – najcenniejszy kamień świata i potężny katalizator magii.",2000,[el,"Magia"],rarity="legendary")
ing("red_dragon_glands","Gruczoły ogniowe czerwonego smoka","Dwie wydzieliny zapalające się po zmieszaniu.",230,["Ogień"],rarity="rare")
ing("green_dragon_glands","Gruczoły kwasowe zielonego smoka","",230,["Kwas","Trucizna","Korozja"],rarity="rare")
ing("green_dragon_bile","Żółć zielonego smoka","Odtrutka lub trucizna, zależnie od obróbki.",150,["Odtruwanie","Trucizna"],rarity="rare")
ing("blue_dragon_organ","Organ elektryczny niebieskiego smoka","Magazynuje potężne ładunki.",300,["Elektryczność"],rarity="rare")
ing("white_dragon_glands","Gruczoły białego smoka","Gwałtownie pochłaniają ciepło. Główny składnik Smoczego Mrozu.",230,["Lód"],rarity="rare")
ing("sulfur","Siarka","",3,["Ogień"])
ing("animal_fat","Tłuszcz zwierzęcy","Baza maści i substancji palnych.",2,["Ogień","Ochrona"])
ing("alcohol","Alkohol","Mocny spirytus w fiolce – rozpuszczalnik i konserwant alchemików. Wypity pali w gardle, rozgrzewa i dodaje animuszu, ale mąci wzrok.",3,["Ogień","Uspokojenie","Trucizna"],use={"statuses":[{"status":"warmth","duration":200,"chance":1,"power":1},{"status":"drunk","duration":150,"chance":1,"power":1}],"cure":["fear"],"fatigue":-5})
ing("resin","Żywica","Zagęszczacz i stabilizator.",3,["Przyczepność","Ochrona"])
ing("honey","Miód","Stabilizuje wywary, maskuje smak.",4,["Leczenie","Uspokojenie"],use={"food":8})
ing("ash_powder","Popiół","Mineralny nośnik.",1,["Ogień","Ziemia"])
ing("bone_dust","Pył ze zmielonych kości","Mineralna baza mikstur leczniczych.",2,["Leczenie","Ziemia"])
ing("oak_bark","Sproszkowana kora dębu","Stabilizuje toksyny.",2,["Krwawienie","Ochrona"])
ing("priest_tears","Łzy kapłana","Rytualny nośnik więzi z bóstwem. Kapłani sprzedają je w świątyniach.",30,["Magia"],rarity="uncommon")
ing("blood_vial","Krew (fiolka)","Biologiczny „łącznik” między miksturą a organizmem.",3,["Regeneracja","Magia"])
ing("wax","Wosk","Stabilizator i uszczelniacz.",2,["Ochrona","Przyczepność"])
ing("salt","Sól","Konserwant i reagent mineralny.",2,["Ochrona","Choroby"])
ing("milk","Krowie mleko","",2,["Wytrzymałość"])
ing("yeast","Gęstwa drożdżowa","Z piwnej piany.",3,["Regeneracja"])

# ===================== WYTWORY ALCHEMICZNE (z katalogu wytworów)
def pot(id,name,desc,value,use,rarity="common",tags=None,type="consumable"):
    item(id,name,desc,type,value,0.3,10,rarity=rarity,use=use,tags=tags,wiki="Alchemia")
def S(*l): return [{"status":s,"duration":d,"chance":1,"power":p} for s,d,p in l]
pot("healing_potion","Mikstura Lecząca","Natychmiastowa regeneracja ran.",30,{"heal":35})
pot("greater_healing_potion","Większa Mikstura Lecząca","Zagęszczona mikstura z olejkiem z szarzycy na ciężkie rany.",65,{"heal":55},"uncommon")
pot("healing_ointment","Maść Lecząca","Leczy mniejsze obrażenia.",15,{"heal":14,"statuses":S(("healing_slow",20,1))})
pot("szarzyca_tea","Napar z Szarzycy","Gorzki napar, który koi ból i skraca choroby. Zatrucie tylko łagodzi – odtrutka usuwa je całkiem.",10,{"heal":8,"weaken":{"poison":2},"cure":["spores"]})
pot("szarzyca_ointment","Maść z Szarzycy","Łagodzi ból i krwawienie.",14,{"heal":10,"cure":["bleed"]})
pot("zimnica_tea","Napar z Zimnicy","Zwiększa odporność na choroby.",10,{"cure":["spores"],"statuses":S(("healing_slow",20,1))})
pot("szarzyca_balm","Balsam z Szarzycy","Silniejsze działanie przeciwbólowe.",35,{"heal":24,"cure":["bleed","burning"]})
pot("regen_potion","Mikstura Regeneracji","Przyspiesza zrastanie ran. Najwięcej daje na początku długiej walki.",65,{"heal":10,"statuses":S(("regeneration",24,2))},"uncommon")
pot("miners_sleep","Sen Górnika","Odnawia energię, przywraca wypoczęcie i wzmacnia ciało.",45,{"energy":18,"fatigue":-40,"statuses":S(("strength",120,1),("regeneration",20,1))})
pot("hydration_gel","Żel Nawadniający","Zastępuje wodę na jedną dobę drogi przez pustynię w porze Tigarusa. Zaspokaja też część głodu i koi Piętno wody.",25,{"food":10,"strain":{"water":-20},"statuses":S(("hydrated",600,1))})
pot("zmijorosl_ointment","Maść ze Żmijorośli","Tamuje krwawienie, leczy ranę od razu i wspomaga gojenie.",25,{"cure":["bleed"],"heal":18,"statuses":S(("healing_slow",8,1))})
pot("antidote","Odtrutka","Uniwersalne przeciwdziałanie zatruciu.",30,{"cure":["poison","spores"]})
pot("hasai_antitoxin","Antytoksyna z Hasai","Szczególnie skuteczna przeciw jadowi Hasai.",60,{"cure":["poison","paralyze"],"statuses":S(("acidproof",60,1))},"uncommon")
pot("spider_antitoxin","Antytoksyna z Ogromnego Pająka","Neutralizuje jad olbrzymich pająków, a hemolimfa jeszcze długo krąży we krwi i nie pozwala truciźnie się zagnieździć.",35,{"cure":["poison"],"statuses":S(("venom_ward",200,1))})
pot("innkeeper_grace","Łaska Karczmarza","Usuwa zatrucie, syci i przywraca trochę wypoczęcia.",25,{"cure":["poison"],"food":25,"fatigue":-10})
pot("last_chance","Ostatnia Szansa","Leczy ciężkie rany i usuwa zatrucie, zarodniki, paraliż i klątwę. Na krótko uodparnia na truciznę.",230,{"cure":["poison","spores","paralyze","cursed"],"heal":65,"statuses":S(("venom_ward",100,1))},"rare")
pot("sleep_elixir","Eliksir Nasenny","Wypity przywraca wypoczęcie i część energii w jednej dawce.",25,{"fatigue":-60,"energy":12})
pot("sleep_tea","Wywar Nasenny","Regenerujący sen.",12,{"fatigue":-35,"heal":5})
pot("sleep_powder","Proszek Nasenny","Wziewny środek usypiający – rzuć w cel.",35,{"throwAbility":"throw_sleep"})
pot("calm_elixir","Eliksir Spokojnej Głowy","Tłumi strach, napięcie i pobudzenie.",30,{"cure":["fear","confused"],"statuses":S(("calm",200,1))})
pot("dream_gate","Brama Snów","Sen przywraca wypoczęcie, koi Piętno wszystkich żywiołów i dodaje wiary. Uspokaja rozbity umysł.",180,{"faith":8,"fatigue":-55,"strain":{el:-15 for el in ("fire","ice","water","earth","air")},"cure":["fear","confused","hallucination"],"script":"lore:Śnisz o świecie sprzed Piętna Śmierci – nikt się nie starzał, a bogowie chodzili wśród śmiertelników."},"rare")
pot("echo_past","Echo Przeszłości","Odzyskane wspomnienia dają punkty doświadczenia. Lepsza jakość wzmacnia wspomnienie.",220,{"xp":150},"rare")
pot("prophetic_dream","Proroczy Sen","Wskazuje na mapie obszar, gdzie czeka nieodkryta skrzynia z wartościowym łupem.",260,{"script":"screen:prophecy"},"rare")
pot("elixir_awareness","Eliksir Uważności","Wyostrza percepcję, wzrok i celność.",75,{"statuses":S(("awareness",300,1))},"uncommon")
pot("night_essence","Esencja Nocy","Widzenie w niemal całkowitych ciemnościach.",45,{"statuses":S(("night_vision",600,1))})
pot("vigilance_elixir","Eliksir Czujności","Przywraca wypoczęcie, wyostrza zmysły i przyspiesza reakcje.",105,{"fatigue":-55,"statuses":S(("awareness",300,1),("stimulant",250,1))},"uncommon")
pot("glow_paint","Świetlista Farba","Myśliwi i grabieżcy krypt smarują nią powieki i skronie – oczy chwytają wtedy najsłabszy blask, a mrok nabiera konturów.",30,{"statuses":S(("night_vision",200,1))})
pot("glow_ink","Atrament Świetlny","Świeci tylko w ciemności i jest lżejszy od powietrza. Kropla puszczona w podziemiach dryfuje z przeciągiem ku wyjściu i zostawia za sobą świetlistą smugę.",35,{"script":"glow_trail"})
pot("szelma_draught","Napój z Czarnej Szelmy","Przywraca wypoczęcie i uodparnia na ogłuszenie. Przez chwilę otępia zmysły.",60,{"statuses":S(("hallucination",45,1),("calm",200,1)),"fatigue":-35})
pot("illusion_smoke","Dym Złudzeń","Halucynogenny dym – rzuć w cel.",45,{"throwAbility":"throw_illusion"})
pot("illusion_elixir","Eliksir Iluzji","Na krótko skrywa w mgle i zwiększa unik. Halucynacje mogą jeszcze chwilę potrwać.",90,{"statuses":S(("hallucination",80,1),("mist_veil",60,1))},"uncommon")
pot("masking_ink","Atrament Maskujący","Gasi magiczne ślady. Przemytnicy kryją nim towar przed różdżkami celników, a guślarze smarują dłonie, żeby nikt z daleka nie dostrzegł iskier zaklęcia.",80,{"statuses":S(("masked_magic",600,1))},"uncommon")
pot("false_memories","Eliksir Fałszywych Wspomnień","Miesza wspomnienia z halucynacjami. Obniża podejrzenie herezji – świadkowie zapominają.",200,{"script":"heresy:-30"},"rare")
pot("paralyzing_gas","Gaz Paraliżujący","Spowalnia i obezwładnia – rzuć w cel.",35,{"throwAbility":"throw_paralyze"})
pot("paralyzing_capsule","Kapsułka Paraliżująca","Cienka skorupka pęka przy uderzeniu i od razu uwalnia obłok paraliżującego gazu.",60,{"throwAbility":"throw_capsule"},"uncommon")
pot("spider_venom","Jad Olbrzymiego Pająka","Jad z gruczołów olbrzymiego pająka – do nanoszenia na broń.",30,{"statuses":S(("coat_poison",40,2))})
pot("hasai_venom","Jad Hasai","Nałóż na broń. Trafienie wręcz może sparaliżować cel na 3 tury. Odporność na truciznę zmniejsza tę szansę.",90,{"statuses":S(("coat_paralyze",30,1))},"uncommon")
pot("scorpion_venom","Jad Olbrzymiego Skorpiona","Bardzo silna trucizna do nanoszenia na broń.",60,{"statuses":S(("coat_poison",40,4))})
pot("zmijorosl_venom","Jad Żmijorośli","Silna trucizna z nasion żmijorośli – do nanoszenia na broń.",45,{"statuses":S(("coat_poison",40,3))})
pot("wolf_poison","Wilcza Trucizna","Osłabienie, senność i zatrucie – na broń.",25,{"statuses":S(("coat_poison",40,1))})
pot("last_breath","Ostatni Oddech","Ciężkie krwawienie wewnętrzne – na broń.",70,{"statuses":S(("coat_bleed",40,3))},"uncommon")
pot("blood_salve","Krwawa Maść","Broń powoduje dodatkowe krwawienie.",35,{"statuses":S(("coat_bleed",40,2))})
pot("mycelium_touch","Dotyk Grzybni","Zaburza pracę układu nerwowego – rzuć w cel.",80,{"throwAbility":"throw_poison_gas"},"uncommon")
pot("second_life_salve","Maść Drugiego Życia","ZAKAZANA. Zasklepia ciężkie rany, ale zakaża zarodnikami Mykari i podnosi podejrzenie herezji.",300,{"heal":90,"statuses":S(("spores",16,2)),"script":"heresy:15"},"rare",tags=["forbidden"])
pot("acid_all","Kwas Wszechtrawiący","Najsilniejszy znany rozpuszczalnik – szczytowe osiągnięcie gnomiej alchemii. Rzuć w cel.",120,{"throwAbility":"throw_acid"},"uncommon")
pot("rust_ointment","Maść z Rdzawnika","Powolna korozja metalu.",20,{"throwAbility":"throw_rust"})
pot("corroding_paste","Pasta Korodująca","Przykleja się do metalu i niszczy go.",30,{"throwAbility":"throw_corrode"})
pot("dragon_acid","Smoczy Kwas","Ekstremalnie silny kwas.",300,{"throwAbility":"throw_dragon_acid"},"rare")
pot("rock_eater","Skałożer","Trawi skały – górnicy wiele by za niego dali. Rozprowadzony na ostrzu wżera się w pancerz i parzy kwasem.",60,{"statuses":S(("coat_corroded",40,2))})
pot("alchemical_fire","Ogień Alchemiczny","Łatwopalna ciecz – rzuć w cel.",25,{"throwAbility":"throw_fire"})
pot("flash_bomb","Bomba Błyskowa","Eksplozja i oślepiający błysk.",45,{"throwAbility":"throw_flash"})
pot("wrzatnik_foam","Piana Wrzątnika","Rozlewa się szeroko, parzy i spowalnia cele w obszarze.",40,{"throwAbility":"throw_foam"})
pot("dragon_fire","Smoczy Ogień","Wielokrotnie silniejszy od ognia alchemicznego.",280,{"throwAbility":"throw_dragonfire"},"rare")
item("dragon_frost","Smoczy Mróz","Rozbita fiolka wyrzuca obłok mrozu. Rani i może silnie wychłodzić wszystkich w obszarze.","consumable",290,0.3,10,
     rarity="rare",use={"throwAbility":"throw_dragonfrost"},wiki="Alchemia",icon="ice_seal")
pot("dragon_oil","Smoczy Olej","Pokrywa broń długo palącą się warstwą.",280,{"statuses":S(("coat_burning",200,2))},"rare")
pot("miners_glue","Górniczy Klej","Bardzo silny klej. Górnicy sklejają nim pęknięte trzonki, rzemienie i blachy – bez kowadła i bez kowalskiej wprawy.",40,{"consumed":False,"repair":0.25})
pot("viper_bond","Żmijowy Splot","Elastyczne, mocne spoiwo z włókien żmijorośli. Wiąże pęknięcia tak, że naprawione miejsce pracuje razem z resztą sprzętu.",45,{"consumed":False,"repair":0.35})
pot("sun_salve","Maść Przeciwsłoneczna","Zwiększa odporność na ogień. Chroni przed skutkami jednej doby upału w podróży, jeśli zabraknie wody.",25,{"statuses":S(("sun_ward",600,1))})
pot("mirror_salve","Maść Lustrzana","Odbija światło i daje silną, krótką ochronę przed ogniem. W podróży osłania przed jedną dobą żaru, gdy zabraknie wody.",40,{"statuses":S(("sun_ward",600,1),("fireproof",100,1))})
pot("fireproof_salve","Maść Ognioodporna","Zwiększa odporność na wysoką temperaturę.",60,{"statuses":S(("fireproof",300,1))},"uncommon")
pot("acidproof_salve","Maść Kwasoodporna","Długotrwała ochrona przed kwasem i trucizną.",95,{"statuses":S(("acidproof",300,1))},"rare")
pot("insulating_salve","Maść Izolacyjna","Chroni przed porażeniem.",160,{"statuses":S(("insulated",300,1))},"rare")
pot("frost_salve","Maść Przeciwodmrożeniowa","Zwiększa odporność na lód i chroni przez jedną mroźną dobę na szlaku.",50,{"statuses":S(("coldproof",1500,1))})
pot("hibernation_elixir","Eliksir Hibernacji","Spowalnia postać i chroni przed zimnem. Zmniejsza utratę sytości w lokacjach i zastępuje prowiant na jedną dobę drogi.",85,{"food":60,"statuses":S(("hibernation",1500,1))},"rare")
pot("depth_potion","Mikstura Głębin","Zdejmuje Topiel, uodparnia na jej nałożenie i zwiększa odporność na wodę.",360,{"statuses":S(("deep_lungs",240,1)),"cure":["drown"]},"rare")
pot("thunder_oil","Olej Gromowy","Nasyca ostrze wyładowaniami, od których drżą mięśnie trafionego.",550,{"statuses":S(("coat_shocked",120,2))},"rare")
pot("storm_blood","Krew Burzy","Przywraca energię i przyspiesza jej regenerację. Wzmacnia zaklęcia, szczególnie te z żywiołu powietrza.",200,{"energy":50,"statuses":S(("focused",160,1),("storm_focus",160,1))},"rare")
pot("blessed_elixir","Błogosławiony Eliksir","Zwiększa skuteczność rzucania zaklęć.",80,{"energy":20,"statuses":S(("focused",120,1))},"uncommon")
pot("magic_incense","Magiczne Kadzidło","Wzmacnia rytuały – modlitwa w jego dymie oczyszcza Piętno.",70,{"strain":{"fire":-20,"ice":-20,"water":-20,"earth":-20,"air":-20},"faith":2},"uncommon")
pot("desert_whisper","Szept Pustyni","Wzmacnia zaklęcia wszystkich żywiołów i koi Piętno ziemi i powietrza.",120,{"statuses":S(("focused",100,1)),"strain":{"earth":-10,"air":-10}},"uncommon")
pot("earth_weight","Ciężar Ziemi","Zwiększa odporność i więź z ziemią.",120,{"statuses":S(("stone_skin_salve",150,1),("blessing_pansus",150,1))},"uncommon")
pot("stoneskin_salve","Maść Kamiennej Skóry","Tymczasowo zwiększa twardość skóry.",90,{"statuses":S(("stone_skin_salve",200,1))},"uncommon")
pot("luck_elixir","Eliksir Szczęścia","Zwiększa szansę udanego warzenia, trafienia krytycznego oraz celność i unik przez dłuższy czas.",625,{"statuses":S(("luck",900,1))},"rare")
for eid, nm, el in [("essence_fire","Esencja Ognia","fire"),("essence_earth","Esencja Ziemi","earth"),("essence_storm","Esencja Burzy","air"),("essence_frost","Esencja Mrozu","ice"),("essence_water","Esencja Wody","water")]:
    pot(eid, nm, "Najrzadszy i najdroższy wytwór alchemiczny świata. Trwale wzmacnia więź z żywiołem.", 5000,
        {"script":"bond:"+el,"strain":{el:-100},"statuses":S(("focused",600,1),("essence_ward_"+el,600,1))},
        "legendary",tags=["fixed_status_duration"])
pot("holy_water","Woda święcona","Poświęcona w świątyni. Rani nieumarłych – rzuć w cel.",15,{"throwAbility":"throw_holy"})
pot("bandage","Bandaż","Tamuje krwawienie, leczy drobne rany i łagodzi uraz nadgarstka.",4,{"heal":8,"cure":["bleed","wrist_injury"]})
pot("incense","Kadzidło","Pomaga w modlitwie (+wiara).",10,{"faith":1})
item("candle","Świeca","Odrobina światła do drugiej ręki – pali się długo, ale słabo.","tool",1,0.1,10,"offhand",light=4)

# ===================== NARZĘDZIA, MATERIAŁY, FABULARNE
item("alchemy_kit","Zestaw alchemika","Przenośne naczynia, moździerz i palnik – pozwala warzyć wszędzie.","tool",120,3.0)
item("cooking_pot","Kociołek","Z kociołkiem ugotujesz strawę wszędzie – wystarczy rozpalić pod nim małe ognisko (panel Rzemiosło, O).","tool",15,2.0)
item("lockpick","Wytrych","Do zamków w drzwiach i skrzyniach. Może pęknąć.","tool",6,0.05,20)
item("pickaxe","Kilof","Do wydobywania rudy.","tool",30,3.0)
item("empty_flask","Pusta fiolka","Szklana fiolka z korkiem. Nabierzesz do niej wody ze studni, a przy warzeniu zlejesz do niej miksturę – bez pustej fiolki nie uwarzysz napoju. Zostaje po wypitej miksturze.","tool",1,0.1,20)
item("parcel","Przesyłka","Zapieczętowana paczka do dostarczenia (kontrakt).","quest",0,1.0,5)
item("horse","Koń wierzchowy","Wierzchowiec – podróże konno są dwa razy szybsze.","mount",150,0)
item("saddlebags","Juki","Skórzane torby na grzbiet wierzchowca. W plecaku dają 20 kg dodatkowego udźwigu podczas jazdy, zanim ciężar zacznie spowalniać wierzchowca.","tool",42,1.2)
item("gold","Talory","Srebrne monety – najczęstszy pieniądz kontynentu (1 smok = 10 talorów = 100 łusek).","misc",1,0,99999)
for oid,nm,v in [("iron_ore","Ruda żelaza",6),("red_ore","Ruda z Kazallachu",40),("silver_ore","Ruda srebra",25),("coal","Węgiel",3),("iron_ingot","Sztaba żelaza",15),("steel_ingot","Sztaba stali",35),("red_steel_ingot","Sztaba Czerwonej Stali",140),("leather","Wyprawiona skóra",10),("leather_scraps","Skrawki skóry",2),("tarczogrzbiet_plate","Płyta pancerza tarczogrzbieta",60),("mammoth_fur","Futro mamuta",45),("wolf_pelt","Wilcza skóra",8),("bear_pelt","Niedźwiedzia skóra",25),("troll_hide","Skóra trolla",30),("obsidian_shard","Odłamek obsydianu",12),("narwhal_tusk","Kieł narwala",300),("orox_horn","Róg oroxa",35),("rogodziob_horn","Róg rogodzioba",120),("kurhaniec_feathers","Pióra kurhańca",15),("drenir_heartwood","Rdzeń drenira",90),("bone_shards","Odłamki kości",1),("goblin_trinket","Gobliński świecidełek",5),("cultist_sigil","Znak kultysty",20),("lich_phylactery","Filakterium licza",500),("mammoth_tusk","Cios mamuta",150),("rhino_horn","Róg nosorożca włochatego",90),("silk","Pajęczy jedwab",20),("elemental_core","Rdzeń żywiołaka",80)]:
    desc = {
        "silver_ore": "Pokaż rudę w kuźni w Jondurze, by poznać sposób pokrywania stalowych ostrzy srebrem.",
        "troll_hide": "Z dwóch skór uszyjesz w kuźni kaftan przyspieszający regenerację zdrowia. Wzór znasz od początku. Trudność wyrobu to 20.",
        "lich_phylactery": "Naczynie, w którym licz więził duszę. Odczytaj znaki w plecaku, by poznać Runę Kresu. Filakterium zużyjesz dopiero przy jej wykonaniu.",
        "elemental_core": "Rzuć rdzeniem, by rozbić go o podłoże. Eksplozja razi wszystkich w promieniu jednego pola jednym z pięciu losowych żywiołów.",
    }.get(oid, "Materiał – do sprzedaży lub rzemiosła.")
    use = {"elemental_core":{"throwAbility":"throw_elemental_core"}, "lich_phylactery":{"consumed":False,"script":"recipe:r_rune_end"}}.get(oid)
    weight = {"kurhaniec_feathers": 0.05, "goblin_trinket": 0.2, "silk": 0.1}.get(oid, 1.0 if v > 20 else 0.5)
    item(oid,nm,desc,"material",v,weight,50,use=use)
# księgi i fragmenty
item("lanar_fragment","Fragment lanarskiego grimuaru","Ocalałe notatki Lanarów zawierają pełne objaśnienia formuł. Pozwalają wybrać jedną z trzech pierwszych formuł wybranego żywiołu. Nauka wymaga daru magii i odpowiedniego poziomu, a fragment rozpada się po odczytaniu.","book",300,0.2,5,rarity="rare",use={"script":"screen:learn_fragment"},wiki="Lanarowie")
item("spellbook_random","Zapieczętowany zwój","Skrótowy zapis lanarskich formuł. Pozwala wybrać jedną z trzech pierwszych formuł wybranego żywiołu. Nauka wymaga daru magii, odpowiedniego poziomu i wprawy w magii. Zwój rozpada się po odczytaniu.","book",240,0.2,5,rarity="rare",use={"script":"screen:learn_fragment","learnMagicMin":25})
spells = {"fire":["fire_bolt","searing_blade","fire_ring","conflagration","sun_wrath"],"ice":["ice_shard","frost_armor","frost_nova","blizzard","orillan_breath"],"water":["water_whip","healing_stream","drown","mist","tidal_wave"],"earth":["earth_spike","stone_skin","entangle","boulder","quake"],"air":["lightning","gust","tailwind","storm","cyclone"]}
import json
abil = {a["id"]:a for a in json.load(open(os.path.join(OUT, "abilities.json"), encoding="utf-8"))}
rare_spell_tomes = {
    "conflagration", "sun_wrath", "blizzard", "orillan_breath", "tidal_wave",
    "boulder", "quake", "storm", "cyclone",
}
spell_tome_descriptions = {
    "fire_bolt": "Kula ognia Tigarusa. Może podpalić.",
    "fire_ring": "Pierścień płomieni rani wszystkich wokół.",
    "conflagration": "Wybuch płomieni w obszarze.",
    "sun_wrath": "Promień żaru Wymiaru Ognia przebija wszystko na linii.",
    "ice_shard": "Odłamek lodu spowalnia cel.",
    "frost_nova": "Fala mrozu zamraża wszystkich wokół.",
    "blizzard": "Burza śnieżna w obszarze.",
    "orillan_breath": "Oddech lodowego orła mrozi wszystko na linii.",
    "water_whip": "Smagnięcie wody odpycha wroga.",
    "tidal_wave": "Ściana wody miażdży wszystko na linii i odrzuca.",
    "earth_spike": "Ziemia rozstępuje się pod wrogami w linii.",
    "entangle": "Korzenie oplatają wroga.",
    "gust": "Gwałtowny wiatr odrzuca wroga.",
    "tailwind": "Wiatr niesie twoje kroki.",
    "cyclone": "Wirujący wiatr rani i odrzuca wszystkich wokół.",
}
for lst in spells.values():
    for sid in lst:
        a = abil[sid]
        desc = spell_tome_descriptions.get(sid, a["desc"])
        item("tome_"+sid,"Inkantacja: "+a["name"],"Zapis lanarskiej formuły. "+desc+" (Kapłan może nauczyć się tylko zaklęć swojego żywiołu.)","book",max(40,a.get("price",100)),0.3,1,rarity="rare" if sid in rare_spell_tomes else "uncommon",use={"teachAbility":sid})
recipes_books = [("book_healing","Zielnik ligortański","healing_potion"),("book_regen","Notatki uzdrowicielki","regen_potion"),("book_awareness","O piórach liściopióra","elixir_awareness"),("book_fire","Receptury Dzielnicy Prochowej","flash_bomb"),("book_acid","Traktat o rdzawniku","acid_all"),("book_frost","Zapiski z Gór Północnych","frost_salve"),("book_luck","Mardańskie przesądy","luck_elixir"),("book_stone","Księga druidów","stoneskin_salve"),("book_blessed","Brewiarz świątynny","magic_incense"),("book_sun","Sekrety Pustynnych Elfów","sun_salve"),("book_capsule","Notatnik Vexry Ningal","paralyzing_capsule"),("book_hasai","O dwugłowych wężach","hasai_antitoxin")]
recipes_books.append(("book_greater_healing","Notatki o leczeniu ciężkich ran","greater_healing_potion"))
for bid, bn, rid in recipes_books:
    use = {"teachRecipes":[rid,"blessed_elixir"]} if bid == "book_blessed" else {"teachRecipe":rid}
    desc = "Receptury na kadzidło i eliksir używane w świątyniach." if bid == "book_blessed" else "Uczy receptury alchemicznej."
    item(bid,"Receptura: "+bn,desc,"book",80,0.3,1,rarity="uncommon",use=use)

alchemy_books = [
    ("field_medicine", "Zielnik polowego medyka", "Napary i maści do opatrywania ran oraz łagodzenia chorób.", 100,
     ["healing_ointment", "szarzyca_tea", "szarzyca_ointment", "zimnica_tea", "szarzyca_balm", "zmijorosl_ointment"]),
    ("expedition", "Podręczny poradnik wyprawowy", "Zapasy alchemiczne na wyczerpanie i odwodnienie.", 90,
     ["miners_sleep", "hydration_gel"]),
    ("antidotes", "Podręcznik odtrutek", "Od kuracji po niestrawności po odtrutki na najgroźniejsze jady.", 145,
     ["antidote", "spider_antitoxin", "innkeeper_grace", "last_chance"]),
    ("sedatives", "Napar i spokojny sen", "Przepisy na środki nasenne i uspokajające.", 95,
     ["sleep_elixir", "sleep_tea", "sleep_powder", "calm_elixir"]),
    ("dreams", "O właściwościach snów", "Zapiski o miksturach przywołujących sny, wspomnienia i wizje.", 160,
     ["dream_gate", "echo_past", "prophetic_dream"]),
    ("night_work", "Notatki nocnego strażnika", "Środki na czujność oraz przygotowanie światła do pracy po zmroku.", 110,
     ["vigilance_elixir", "glow_paint", "glow_ink"]),
    ("illusions", "Sztuka omamów", "Przepisy na preparaty zmieniające postrzeganie, pamięć lub widoczność.", 180,
     ["szelma_draught", "illusion_smoke", "illusion_elixir", "masking_ink", "false_memories"]),
    ("venoms", "Jady bestii", "Preparowanie jadów z gruczołów pająka, Hasai i skorpiona.", 110,
     ["spider_venom", "hasai_venom", "scorpion_venom"]),
    ("plant_poisons", "Trujące odczynniki", "Przepisy na trucizny, powłoki na ostrza i gaz obezwładniający.", 120,
     ["paralyzing_gas", "zmijorosl_venom", "wolf_poison", "last_breath", "blood_salve"]),
    ("mykari", "Zapiski o grzybni Mykari", "Przepisy wykorzystujące grzybnię i zarodniki, w tym zakazana maść.", 190,
     ["mycelium_touch", "second_life_salve"]),
    ("mining", "Odczynniki górnicze", "Spajanie materiałów i rozpuszczanie skały oraz metalu.", 130,
     ["rust_ointment", "corroding_paste", "rock_eater", "miners_glue", "viper_bond"]),
    ("combustion", "Mieszaniny zapalne", "Przepisy na ogień i pianę do oblewania wrogów.", 105,
     ["alchemical_fire", "wrzatnik_foam"]),
    ("wards", "Maści ochronne", "Powłoki przeciw ogniowi, kwasom i skutkom magii żywiołów.", 155,
     ["mirror_salve", "fireproof_salve", "acidproof_salve", "insulating_salve"]),
    ("extremes", "Kuracje na mróz i głębiny", "Preparaty pozwalające przetrwać skrajne warunki.", 165,
     ["hibernation_elixir", "depth_potion"]),
    ("elemental_focus", "O skupieniu żywiołów", "Dwa środki wspomagające więź z żywiołami.", 120,
     ["desert_whisper", "earth_weight"]),
    ("dragon_brews", "Odczynniki ze smoczych szczątków", "Praktyczne zastosowania smoczej krwi, gruczołów i organów.", 220,
     ["dragon_acid", "dragon_fire", "dragon_frost", "dragon_oil", "thunder_oil", "storm_blood"]),
    ("dragon_essences", "Traktat o esencjach żywiołów", "Warzenie pięciu esencji ze smoczych serc i krwi.", 280,
     ["essence_fire", "essence_earth", "essence_storm", "essence_frost", "essence_water"]),
]
for suffix, name, desc, value, recipes in alchemy_books:
    item("book_alchemy_" + suffix, name, desc, "book", value, 0.3, 1, rarity="rare" if value >= 160 else "uncommon",
         use={"teachRecipes": recipes}, tags=["forbidden"] if suffix == "mykari" else None)
# fabularne
item("ancient_troll_beard","Omszała broda prastarego trolla","Splątana broda z mchu i porostów, a w niej korzonki młodego świerka. Saelor z Zielonej Grani czeka na nią w Kaldornie – zawiśnie w Domu Łowców.","quest",0,3.0,1,rarity="rare")
item("rolan_head","Głowa Rolana Mertha","Nad lewym uchem widać bliznę opisaną w liście gończym. Edren Vosk z Amalren wypłaci za nią nagrodę.","quest",0,2.0)
item("venn_order","Rozkaz Silara Venna","Oryginał rozkazu z pieczęcią odprawy. Zarządca poleca wyciągnąć sworzeń steru z łodzi przewożącej królewskiego rewidenta i jego eskortę przed nocnym wyjściem na Zachodnią Mieliznę.","quest",0,0.1)
for qid,nm,desc in [("courier_letter","List z pieczęcią Durvanu","Zakrwawiony list Hadrika z Durvanu. Na pieczęci archiwum odcisnęły się ślady palców."),("kaldorn_seal","Glejt do Wysokiej Akademii","Zapieczętowany dokument. Noszący go może prosić Magistrę Ilse Varn o wgląd w zbiory."),("lanar_star_map","Gwiezdna mapa Lanarów","Kamienna płyta z układem ciał niebieskich – Wymiarów. Jedno miejsce zaznaczono płonącym okiem."),("tigarus_key_shard","Odłamek Klucza Tigarusa","Rozgrzany do czerwoności fragment metalu, który nigdy nie stygnie."),("tigarus_key","Klucz Tigarusa","Piąty Klucz do Twierdzy Arthal – zaginiony wraz z Lanarami. Pulsuje żarem Słońca."),("lich_orders","Rozkazy licza","Pergamin z rozkazami dla armii Kainera. Pismo wije się jak robaki – to szyfr kapłanów Kainera. Archiwista Thoren w Durvanie umie go odczytać i zapłaci za każdy taki pergamin."),("born_stone","Kamień Przodków rodu Żelazobrodych","Kamień, w którym ukryto duszę przodka Borna."),("bormfar_journal","Dziennik Bormfara","Notatki Łowcy Smoków o leżu w Wichrowych Grzbietach."),("vexra_sample","Próbka dla Vexry","Szczelnie zamknięta fiolka."),("blekitnik_cask","Beczułka Błękitnika","Beczułka miodu dla karczmy."),("refugee_amulet","Amulet uchodźczyni","Mały symbol Vinriego na rzemyku."),("menhir_shard","Odłamek menhiru","Kamień z kręgu druidów, pulsujący magią ziemi."),("arenda_seal_stones","Kamienie pieczętne kręgu","Siedem płaskich kamieni z wyrytymi znakami kręgu Arendy, każdy owinięty łykiem lipowym. Ciężkie jak na swój rozmiar."),("white_lady_silk","Biały jedwab","Nić Białej Pani – zimna jak lód."),("wrota_seal","Pieczęć Wrót","Kamień, który – według Lanarów – może zamknąć przejście między wymiarami."),("valoran_skulls","Czaszki z kurhanów","Siedem valorańskich czaszek owiniętych w rzemień z czerwonymi piórami. Na każdej ktoś wymalował popiołem znak ognia."),("red_vein_ore","Bryła z krwawej żyły","Bryła rudy ciemnej jak zaschnięta krew, wykuta z najbogatszej żyły pod Kazallachem. W szczelinach wciąż siedzą czerwce o czarnych pancerzach. Bram Miedzionity w Durvanie czeka na nią w zbrojowni.")]:
    weight = {"lanar_star_map": 1, "valoran_skulls": 5, "red_vein_ore": 1.5}.get(qid, 0.2)
    item(qid,nm,desc,"quest",0,weight,1,rarity="rare")
# ===================== CZĘŚĆ 76: SPRZĘT MAGA, LEKKIE I CIĘŻKIE PANCERZE, KOŚCIANY SPRZĘT DRIMHARÓW
# mag – Akademia w Elonhall, świątynie, szamani i ruiny Lanarów (sklepy i łupy: gen_npcs.py, gen_monsters.py)
arm("adept_robe","Szata adepta","Granatowa szata adeptów kapłańskich, z rękawami ściągniętymi rzemieniem, żeby nie zahaczały o płomień świecy. Szwy przeszyto srebrną nicią, która prowadzi moc tam, gdzie trzeba.","body",150,1.4,A(0),"uncommon",mods={"cast_cost":-0.15})
arm("lanar_priest_trousers","Spodnie lanarskiego kapłana","Szerokie spodnie z błękitnej tkaniny, która nie płowieje od tysiącleci. Na mankietach wyszyto glify, które łagodzą Piętno.","legs",520,0.8,A(1),"rare",mods={"spell":0.05,"strain_resist":0.05})
arm("pilgrim_hood","Kaptur pielgrzyma","Szary kaptur z grubej wełny, wytarty od drogi i od modlitwy. Pielgrzymi wiążą na nim supeł za każdą świątynię, do której doszli – ten ma ich kilkadziesiąt.","head",380,0.4,A(0),"rare",mods={"prayer":0.15,"wola":1},tags=["fits_all"])
weapon("fire_staff","Kostur Żaru","Kostur z poczerniałego cisu z bryłką obsydianu w rozwidleniu. Drewno jest ciepłe w dotyku nawet w mróz.",260,1.5,W(3,7,"blunt","staff",two=True),"uncommon",mods={"spell":0.05,"spell_fire":0.15})
weapon("ice_staff","Kostur Szronu","Biały jesion oszroniony od głowicy po okucie. Szron nie topnieje przy ognisku i nie zostawia mokrych śladów.",260,1.5,W(3,7,"blunt","staff",two=True),"uncommon",mods={"spell":0.05,"spell_ice":0.15})
# lekkie pancerze
arm("wyvern_scale_jacket","Kaftan z łusek wywerny","Kaftan z łusek wywerny naszytych na wyprawioną skórę jak dachówki. Lekki, nie krępuje ruchów, a łuski nie przepuszczają jadu.","body",480,3.2,A(4,0,0,{"poison":0.15}),"rare")
DRAGON_ARMOR = [("red","czerwonego","fire","Łuski lśnią jak żar pod popiołem i są ciepłe w dotyku."),
                ("green","zielonego","earth","Łuski mają barwę mchu na kamieniu i pachną wilgotną ziemią."),
                ("blue","niebieskiego","air","Gdy nadciąga burza, po krawędziach łusek przebiegają drobne iskry."),
                ("white","białego","ice","Łuski są chłodne nawet w środku lata i lekko szronieją o świcie."),
                ("sea","morskiego","water","Łuski mienią się jak woda w płytkiej zatoce i nie nasiąkają wilgocią.")]
for col, gen, el, look in DRAGON_ARMOR:
    arm(col+"_dragon_armor","Zbroja z łusek "+gen+" smoka","Zbroja z łusek świeżo zabitego smoka, nitowanych na skórze tak, by pracowały jak żywe. Lekka jak kurtka, a twarda jak płyta. "+look,"body",3600,4.5,A(6,0,0,{el:0.25}),"legendary",tags=["dragon_armor"])
# ciężki legendarny pancerz – łup z Kolosa Lanarów (gen_monsters.py), tylko dla Drimhara
arm("colossus_armor","Pancerz Kolosa","Płyty piaskowca i błękitnego kryształu zdjęte z piersi Kolosa Lanarów i spięte drimharskimi rzemieniami. Na kimś mniejszym od olbrzyma wisiałyby jak drzwi od stodoły. Kryształ pije wyładowania i drży przy każdym trafieniu.","body",2800,22.0,A(9,0,5,{"air":0.25,"earth":0.15}),"legendary",mods={"hp":15},tags=["giant"])
# kościany i rogowy sprzęt Drimharów – uczy kościarz z Grodów Drimharów (forge_data.py)
weapon("bone_club","Maczuga z rogu oroxa","Dwa rogi oroxa spięte rzemieniem na dębowym trzonku. Prosta i ciężka – Drimharowie mówią, że uczy pokory każdego, kto jej nie miał.",130,2.4,W(5,10,"blunt","mace",crit=3),"uncommon",use=ST(("stun",1,0.12,1)))
weapon("bone_dagger","Sztylet z kła mamuta","Wąskie ostrze wyszlifowane z cienkiego końca ciosu. Kość nie dzwoni o pochwę i nie błyszczy w świetle.",140,0.5,W(3,8,"pierce","dagger",acc=6,crit=12),"uncommon",mods={"skill_stealth":3},use=ST(("bleed",4,0.15,1)))
weapon("bone_spear","Włócznia z kła mamuta","Grot z ciosu mamuta osadzony na jesionowym drzewcu. Lżejszy od żelaznego i ostrzejszy, niż się wydaje.",170,2.0,W(6,12,"pierce","spear",two=True,acc=6,pen=0.15),"uncommon")
weapon("bone_axe","Topór z rogu nosorożca","Róg nosorożca włochatego rozpłatany i wyostrzony na kształt brody topora. Ciężki na końcu – cięcie idzie samo.",180,2.0,W(6,12,"cut","axe",crit=8),"uncommon")
arm("horn_shield","Rogowa tarcza","Płyty rogu nosorożca i oroxa nabite na dębową tarczę. Strzały wbijają się w nią jak w pień.","offhand",160,3.5,A(1,24,1),"uncommon")
arm("horned_helm","Hełm Rogatych Czaszek","Hełm klanu Rogatych Czaszek z rogowego grzebienia rogodzioba, wydrążonego i wyłożonego skórą, z dwoma rogami oroxa po bokach. Lekki, a cios, który rozbiłby żelazny hełm, ześlizguje się po nim. Drimharowie dają go tylko tym, którym ufają – rzemienie da się popuścić nawet na głowę olbrzyma.","head",300,1.5,A(2),"rare",mods={"stun_resist":0.2},tags=["fits_all"])
arm("bone_armor","Zbroja z kłów mamuta","Płytki ciętego ciosu mamuta naszyte na kaftan z mamuciego futra. Ciepła i twarda; Drimharowie noszą ją na polowania w śniegu. Rzemienie da się popuścić na każdą miarę.","body",440,6.5,A(4,0,2,{"ice":0.15}),"uncommon",tags=["fits_all"])

# --- skuteczność pancerzy wobec obrażeń cięte / kłute / obuchowe (1.0 = 100%; domyślnie 100% / 80% / 70%)
#     Kolczuga świetnie zatrzymuje cięcia, ale grot i obuch przechodzą; przeszywanica i futra tłumią uderzenia;
#     płyty chronią przed cięciem i pchnięciem, gorzej przed obuchem; skóra jest uniwersalna, ale słabo chroni przed grotem.
ARMOR_VS = [
    (("dragon_armor",), (1.1, 1.0, 0.85)),
    (("colossus_armor",), (1.1, 1.1, 0.7)),
    (("wyvern_scale",), (1.05, 0.9, 0.8)),
    (("bone_armor", "horned_helm"), (1.0, 0.9, 0.8)),
    (("horn_shield",), (1.0, 1.1, 0.8)),
    (("lanar_priest",), (0.8, 0.6, 0.8)),
    (("chain", "giant_mail"), (1.25, 0.6, 0.6)),
    (("gambeson",), (0.8, 0.7, 1.2)),
    (("drimhar_furs", "giant_leggings", "fur_cloak"), (0.8, 0.6, 1.1)),
    (("studded",), (1.0, 0.75, 0.85)),
    (("leather",), (0.9, 0.6, 0.9)),
    (("zmijorosl",), (1.0, 0.85, 0.8)),
    (("scale_armor",), (1.1, 0.9, 0.75)),
    (("sun_",), (1.0, 1.0, 0.8)),
    (("steel_breastplate", "plate_greaves", "red_steel", "iron_helm", "drimhar_helm"), (1.1, 1.0, 0.6)),
    (("robe", "elven_cloak", "desert_wrap", "travel_cloak", "dark_cloak"), (0.8, 0.6, 0.8)),
    (("wooden_shield",), (1.0, 0.9, 0.8)),
    (("buckler", "iron_shield", "pavise"), (1.1, 1.0, 0.75)),
]
for it in I:
    a = it.get("armor")
    if not a or a.get("armor", 0) <= 0: continue
    for keys, (c_, p_, b_) in ARMOR_VS:
        if any(k in it["id"] for k in keys):
            a["vs"] = {"cut": c_, "pierce": p_, "blunt": b_}
            break
# ===================== KOWALSTWO: naprawa, ulepszenia, runy (część 7)
item("repair_kit","Zestaw naprawczy","Młotek, nity, igła z dratwą, smar i osełka. Naprawa w polu (bez kowadła): przywraca ok. 35% wytrzymałości, ale tylko do pewnej granicy zależnej od Kowalstwa. Trwa pół godziny.","tool",25,1.0,5,tags=["repair_kit"])
item("timber","Drewno","Suche, sezonowane drewno – do naprawy drzewców, łuków, kosturów i tarcz.","material",2,1.0,50)
item("cloth","Płótno","Bela mocnego płótna – do naprawy przeszywanic i szat.","material",3,0.3,50)
item("lamp_oil","Olej do latarni","Flakon oleju – napełnia latarnię na ok. 8 godzin światła.","tool",4,0.3,10,tags=["lamp_fuel"])
item("rune_stone","Kamień runiczny","Gładki kamień przecięty żyłką lanarskiego kryształu. Kowal, który zna znak, wyryje na nim runę (panel Rzemiosło → Kuźnia).","material",30,0.5,20,rarity="uncommon")
def rune(id,name,desc,value,target,rarity="uncommon",**kw):
    r={"target":target}; r.update(kw)
    I.append(clean({"id":id,"name":name,"desc":desc,"type":"rune","value":value,"weight":0.1,"stack":5,"rarity":rarity,"mods":{},"categories":[],"tags":["rune"],"light":0,"rune":r,"icon":id}))
rune("rune_ember","Runa Żaru","Znak Tigarusa – ostrze z nim parzy jak głownia.",160,"weapon",dmg={"min":2,"max":5,"type":"fire"})
rune("rune_frost","Runa Szronu","Znak Orillana – ostrze z nim pokrywa się szronem.",160,"weapon",dmg={"min":1,"max":3,"type":"ice"},onHit=[{"status":"chill","duration":3,"chance":0.3,"power":1}])
rune("rune_storm","Runa Gromu","Znak Buaana – po ostrzu z nim pełzają iskry.",180,"weapon",dmg={"min":1,"max":6,"type":"air"},onHit=[{"status":"shocked","duration":2,"chance":0.12,"power":1}])
rune("rune_edge","Runa Ostrza","Znak kowali z Durvanu – ostrze z nim szuka szczelin w zbroi.",140,"weapon",mods={"crit":6},pen=0.1)
rune("rune_blood","Runa Krwi","Zakazany niegdyś znak – broń z nim karmi właściciela krwią wroga.",220,"weapon","rare",lifesteal=0.15)
rune("rune_end","Runa Kresu","Zakazany znak liczy, który wysysa życie z rannych i przekazuje je właścicielowi broni. Każde użycie pozostawia jednak ślad, który może przyciągnąć uwagę inkwizycji.",720,"weapon","rare",dmg={"min": 9, "max": 15, "type": "death"},lifesteal=0.2,heresyOnHit=3)
rune("rune_guard","Runa Tarczy","Znak Pansusa – twardy jak skała.",150,"armor",mods={"armor":1})
rune("rune_hearth","Runa Ogniska","Znak domowego ogniska – chroni przed żarem i przed mrozem.",140,"armor",mods={"resist_fire":0.12,"resist_ice":0.12})
rune("rune_life","Runa Życia","Znak Vinriego – życiodajny jak woda.",180,"armor",mods={"hp":8,"regen":0.1})
rune("rune_endurance","Runa Trwałości","Znak krasnoludzkich mistrzów – przedmiot z nim służy latami.",120,"any",wear=0.4,durMult=1.5)
item("book_runes","Księga run lanarskich","Szkice znaków wyrytych na lanarskich ruinach z komentarzem krasnoludzkiego runmistrza. Uczy wykuwania wszystkich run (Kuźnia).","book",260,0.6,1,rarity="rare",use={"script":"recipe:r_rune_ember;recipe:r_rune_frost;recipe:r_rune_storm;recipe:r_rune_edge;recipe:r_rune_blood;recipe:r_rune_guard;recipe:r_rune_hearth;recipe:r_rune_life;recipe:r_rune_endurance"})
weapon("smith_hammer","Młot kowalski","Ciężki młot z kuźni – narzędzie i broń. Uderzenie potrafi ogłuszyć.",25,1.6,W(3,7,"blunt","mace"),use=ST(("stun",1,0.1,1)))
arm("smith_apron","Skórzany fartuch kowalski","Gruba, przypalona skóra – chroni przed iskrami i żarem.","body",30,2.5,A(2,0,0,{"fire":0.15}))

# --- część 76: runy mistrzowskie – smocze serce + kamień runiczny + składnik żywiołu; nie uczy ich „Księga run lanarskich”,
#     tylko Ithrael Vaelir z Tharwernu po zadaniu „Tablice Drakdornu” (forge_data.py)
rune("rune_master_fire","Runa Smoczego Płomienia","Runa mistrzowska. W kamieniu bije żar rubinowego serca – ostrze z nią rozcina jak rozgrzane żelazo i podpala.",3200,"weapon","legendary",
     dmg={"min":5,"max":11,"type":"fire"},onHit=[{"status":"burning","duration":3,"chance":0.25,"power":1}],mods={"spell_fire":0.1})
rune("rune_master_ice","Runa Smoczego Szronu","Runa mistrzowska. Diamentowe serce zamknięte w kamieniu – ostrze z nią zostawia na ranach szron, a cięcie potrafi zamrozić na chwilę.",3200,"weapon","legendary",
     dmg={"min":4,"max":9,"type":"ice"},onHit=[{"status":"chill","duration":3,"chance":0.35,"power":1},{"status":"frozen","duration":1,"chance":0.1,"power":1}],mods={"spell_ice":0.1})
rune("rune_master_air","Runa Burzy Niebios","Runa mistrzowska. Szafirowe serce trzaska w kamieniu jak burza za górami – ostrze z nią rani błyskawicą.",3200,"weapon","legendary",
     dmg={"min":3,"max":13,"type":"air"},onHit=[{"status":"shocked","duration":2,"chance":0.2,"power":1}],mods={"crit":4,"spell_air":0.1})
rune("rune_master_water","Runa Źródła","Runa mistrzowska. Akwamarynowe serce w kamieniu pulsuje jak źródło – pancerz z nią goi rany noszącego i odbiera wodzie siłę.",3200,"armor","legendary",
     mods={"hp":12,"regen_pct":0.25,"resist_water":0.2,"spell_water":0.1})
rune("rune_master_earth","Runa Kamiennego Serca","Runa mistrzowska. Szmaragdowe serce wrosło w kamień jak korzeń – pancerz z nią twardnieje jak skała i nie poddaje się zużyciu.",3200,"armor","legendary",
     mods={"armor":2,"resist_earth":0.2,"resist_poison":0.1,"spell_earth":0.1},durMult=1.3)
# --- część 76: lepsza amunicja (Game.AmmoInUse – strzelec używa wybranej, inaczej zwykłej, a gdy jej brak – innej pasującej)
def ammo(id,name,desc,value,family,dmg=0,acc=0,crit=0,pen=0.0,onHit=None,rarity="common"):
    a={"family":family}
    if dmg: a["dmg"]=dmg
    if acc: a["acc"]=acc
    if crit: a["crit"]=crit
    if pen: a["pen"]=pen
    if onHit: a["onHit"]=onHit
    item(id,name,desc,"ammo",value,0.02 if family=="arrows" else 0.04,99,rarity=rarity)
    I[-1]["ammoDef"]=a
ammo("arrows_kurhaniec","Strzały z lotkami z kurhańca","Lotki z twardych piór kurhańca trzymają strzałę w locie jak po sznurku – nawet przy bocznym wietrze.",3,"arrows",acc=8,crit=2)
ammo("arrows_obsidian","Strzały z obsydianowym grotem","Grot z odłupanego obsydianu – ostrzejszy od stali, ale kruchy. Łamie się w ranie i zostawia odłamki.",4,"arrows",dmg=2,crit=5,onHit=[{"status":"bleed","duration":5,"chance":0.15,"power":1}],rarity="uncommon")
ammo("arrows_bodkin","Strzały przebijające","Wąski, czworograniasty grot ze stali – szuka szpar w kolczudze i przebija skórznię.",3,"arrows",dmg=1,pen=0.2)
ammo("bolts_kurhaniec","Bełty z lotkami z kurhańca","Krótkie lotki z piór kurhańca. Bełt leci prosto nawet na dalekim strzale.",4,"bolts",acc=6,crit=2)
ammo("bolts_obsidian","Bełty z obsydianowym grotem","Obsydianowy grot osadzony w żywicy. W ranie pęka na drzazgi.",5,"bolts",dmg=2,crit=5,onHit=[{"status":"bleed","duration":5,"chance":0.15,"power":1}],rarity="uncommon")
ammo("bolts_steel","Bełty ze stalowym grotem","Hartowany grot z dobrej stali – przebija kolczugę i blachę.",4,"bolts",dmg=1,pen=0.2)

# ===================== RZADKIE I LEGENDARNE ŁUPY (część 29) – luki: łuki, obuchy, włócznie dla nie-olbrzymów, tarcze, płaszcze, pierścienie
#     Wypadają rzadko z określonych przeciwników (gen_monsters.py), częściej z bossów.
weapon("steppe_bow","Rogowy łuk stepowy","Łuk refleksyjny z rogu, ścięgien i klonu – jeźdźcy stepów strzelają z niego w pełnym galopie. Krótki, a bije dalej niż niejeden długi łuk.",380,0.9,W(6,11,"pierce","bow",rng=8,two=True,acc=5,crit=6,ammo="arrows",pen=0.1),"rare")
weapon("saelor_bow","Szept Jesionu","Łuk, który ojciec Saelora z Zielonej Grani wykonał na Festiwal Łowiecki i którego nikt nie dostał – aż do teraz. Jesionowe łęczysko suszyło się siedem lat, zanim łuczarz wziął je do ręki. Strzała leci z niego niemal bezgłośnie.",1600,1.0,W(7,13,"pierce","bow",rng=10,two=True,acc=8,crit=7,ammo="arrows",pen=0.15),"legendary",mods={"skill_ranged":8,"sight":1},tags=["unique"],wiki="Zielona Grań")
weapon("drenir_bow","Cierń Puszczy","Łuk, który wyrósł sam – z gałęzi drenira, nie z ręki łuczarza. Cięciwą jest żywe pnącze, a trafiony czuje, jak ziemia chwyta go za nogi.",1700,1.0,W(8,14,"pierce","bow",rng=10,two=True,acc=6,crit=8,ammo="arrows",pen=0.2),"legendary",mods={"sight":1,"skill_stealth":5},use=ST(("root",1,0.15,1)))
weapon("dawn_mace","Jutrzenka","Buzdygan inkwizytorów z Kaldornu. Głowica z białego mosiądzu jaśnieje jak niebo przed świtem, a nieumarli boją się jej bardziej niż ognia. Ten blask widać jednak nocą z daleka.",1800,2.0,W(7,13,"blunt","mace",acc=4,crit=4,pen=0.15),"legendary",mods={"dmg_unholy":0.4,"prayer":0.1,"resist_death":0.15},use=ST(("stun",1,0.12,1)))
I[-1]["light"] = 3
weapon("scorpion_spear","Żądło Pustyni","Włócznia Skorpionich Jeźdźców. Zamiast grotu ma żądło olbrzymiego skorpiona, na którym wciąż zbiera się kropla jadu.",420,2.6,W(7,13,"pierce","spear",two=True,acc=5,crit=4,pen=0.15),"rare",use=ST(("poison",10,0.3,2)))
arm("lanar_aegis","Egida Lanarów","Tarcza z błękitnego kamienia, lżejsza niż drewno. Lanarscy strażnicy zasłaniali się nią przed wyładowaniami. Glify na brzegu tłumią też Piętno żywiołów.","offhand",1600,3.5,A(2,30,1,{"air":0.25,"death":0.1}),"legendary",mods={"strain_resist":0.1,"energy":5})
arm("wraith_shroud","Całun Upiora","Szary całun, który został po upiorze. Jest zimny w dotyku, nie szeleści i wtapia się w cień.","cloak",380,0.4,A(0,0,0,{"death":0.2,"ice":0.15}),"rare",mods={"skill_stealth":6,"evasion":2},tags=["fits_all"])
arm("thief_ring","Pierścień Złodzieja Myśli","Pierścień z oczkiem z łuski Złodzieja Myśli. Cudze myśli odbijają się od niego, a własne układają szybciej.","ring",520,0.05,A(0),"rare",mods={"mind_resist":0.2,"spell":0.06,"learn":0.1})

# --- materiał i wytrzymałość broni i pancerzy (0 = nie zużywa się)
MATERIAL = [
    (("red_steel",), "red_steel"),
    (("sun_",), "plate"),
    (("morgras",), "obsidian"),
    (("lanar_staff","lanar_aegis","stone_tiara"), "stone"),
    (("narwhal","bone_","horn_shield","horned_helm"), "bone"),
    (("colossus_armor",), "stone"),
    (("dragon_armor","wyvern_scale"), "leather"),
    (("lanar_priest",), "cloth"),
    (("lodowy_kat","storm_blade","rowny_sword","last_witness"), "red_steel"),
    (("steel_","silver_sword","silver_dagger","rapier","greatsword","halberd","glaive","flail","plate_greaves","pistol","arquebus","eye_of_kazalfell","heavy_crossbow","warhammer","dawn_mace","ancestors_hammer","dune_guardian_spear"), "steel"),
    (("iron_","mace","battle_axe","saber","knuckles","knife","spear","chainmail","chain_","giant_mail","scale_armor","great_maul","war_pick","drimhar_helm","smith_hammer","buckler"), "iron"),
    (("fire_staff","ice_staff"), "wood"),
    (("staff","cudgel","giant_club","bow","wooden_shield","pavise","spiked_club","catch_pole","crossbow"), "wood"),
    (("leather","studded","drimhar_furs","giant_leggings","zmijorosl","smith_apron"), "leather"),
    (("gambeson","robe"), "cloth"),
]
BASE_W = {"dagger":90,"sword":120,"axe":110,"mace":150,"spear":100,"staff":90,"bow":80,"crossbow":100}
BASE_A = {"body":160,"head":110,"legs":130,"offhand":140}
MAT_MULT = {"wood":0.75,"leather":0.85,"cloth":0.7,"bone":0.9,"iron":1.0,"steel":1.3,"red_steel":1.9,"plate":1.5,"obsidian":0.8,"stone":0.8}
for it in I:
    if it["type"] not in ("weapon","armor","shield"): continue
    a = it.get("armor") or {}
    if it["type"] == "armor" and a.get("armor",0) <= 0 and a.get("block",0) <= 0: continue
    mat = None
    for keys, mname in MATERIAL:
        if any(k in it["id"] for k in keys): mat = mname; break
    if mat is None: mat = "iron" if it["type"] == "weapon" else "leather"
    base = BASE_W.get(it["weapon"]["cls"], 100) if it["type"] == "weapon" else BASE_A.get(it.get("slot"), 120)
    mult = MAT_MULT[mat] * {"legendary":2.0,"rare":1.15}.get(it.get("rarity"), 1.0)
    if it["id"].startswith(("lodowy_kat","storm_blade","rowny_sword")): mult *= 1.3
    it["material"] = mat
    it["durability"] = int(round(base * mult / 5.0) * 5)
# ---- naczynia: co jest w fiolce (po wypiciu / nałożeniu na broń zostaje pusta fiolka, a warzenie wymaga pustej fiolki),
#      co się pije (w ekwipunku „Wypij”) i co jest alkoholem (kolejny łyk po pijanemu grozi zamroczeniem)
VIAL_DRINKS = ("water","alcohol","healing_potion","greater_healing_potion","szarzyca_tea","zimnica_tea","regen_potion","miners_sleep","antidote","hasai_antitoxin",
    "spider_antitoxin","innkeeper_grace","last_chance","sleep_elixir","sleep_tea","calm_elixir","dream_gate","echo_past","prophetic_dream",
    "elixir_awareness","night_essence","vigilance_elixir","szelma_draught","illusion_elixir","false_memories","hibernation_elixir",
    "depth_potion","storm_blood","blessed_elixir","desert_whisper","earth_weight","luck_elixir",
    "essence_fire","essence_earth","essence_storm","essence_frost","essence_water")
VIAL_COATS = ("spider_venom","hasai_venom","scorpion_venom","zmijorosl_venom","wolf_poison","last_breath","dragon_oil","thunder_oil","rock_eater")
VIAL_THROWN = ("alchemical_fire","acid_all","dragon_acid","dragon_fire","dragon_frost","holy_water","paralyzing_gas")   # fiolka pęka przy rzucie
VIAL_INGREDIENTS = ("blood_vial",)                                                                      # przy warzeniu oddaje fiolkę
ALCOHOL = ("alcohol","ale","wine","blekitnik")
for it in I:
    tags = it.setdefault("tags", [])
    def tag(t):
        if t not in tags: tags.append(t)
    if it["id"] in VIAL_DRINKS + VIAL_COATS + VIAL_THROWN + VIAL_INGREDIENTS: tag("vial")
    if it["id"] in VIAL_DRINKS or it["id"] in ("ale","wine","blekitnik"): tag("drink")
    if it["id"] in ALCOHOL: tag("alcohol")
    # opatrunki: bandaż i lecznicze maści/balsamy (talent Znachor leczy nimi mocniej)
    if (it.get("use") or {}).get("heal") and (it["id"] == "bandage" or it["id"].endswith(("_ointment", "_salve", "_balm"))): tag("dressing")
for it in I:
    if it["id"] == "torch": it["burn"] = 240
    if it["id"] == "candle": it["burn"] = 480
    if it["id"] == "lantern": it["burn"] = 960; it["fuelItem"] = "lamp_oil"

# Drimhar nie zmieści się w zbroi dla zwykłych ludzi (body/legs/head): giantFit wskazuje odpowiednik olbrzyma –
# start postaci dostaje odpowiednik, a kupcy mają go na stanie, gdy grasz Drimharem (Game.FitForRace, ShopStock).
GIANT_FIT = {"gambeson":"giant_gambeson","leather_jacket":"giant_leather_jacket","studded_leather":"drimhar_furs",
             "chainmail":"giant_mail","scale_armor":"giant_mail","leather_trousers":"giant_leggings","chain_leggings":"giant_leggings",
             "iron_helm":"drimhar_helm","chain_coif":"drimhar_helm"}
# luźne szaty i fartuch wiąże się rzemieniem – pasują każdemu
LOOSE_FIT = ("priest_robe","hooded_robe","smith_apron","adept_robe")
for it in I:
    if it["id"] in GIANT_FIT: it["giantFit"] = GIANT_FIT[it["id"]]
    if it["id"] in LOOSE_FIT and "fits_all" not in it["tags"]: it["tags"].append("fits_all")

# --- część 46: przedmioty zadań i nagrody
item("flour_sack","Worek mąki z kuchni portowej","Worek z pieczęcią kuchni dla uchodźców w Walenhall. Ciężki i trochę zawilgły.","quest",0,2.0,4,rarity="rare")
item("mardan_tag","Tabliczka z mardańskiego kopca","Brązowa tabliczka zdjęta z tarczy poległego. Na odwrocie wydrapano siedem mardańskich imion – i jedno elfie.","quest",0,0.3,1,rarity="rare")
item("elven_ribbon","Wstążka Zielonego Hufca","Nadpalona zielona wstęga ze sztandaru elfów, którzy odeszli od wojsk Etherlina. Wyszyto na niej imiona.","quest",0,0.1,1,rarity="rare")
item("pilot_whistle","Gwizdek pilota","Kościany gwizdek Ewalda. Dwa krótkie, jeden długi – znak, że łódź może iść przez łachę.","quest",0,0.1,1,rarity="rare")
item("smuggler_note","Notatka przemytników","Kartka z rozkładem nocnych przeładunków. Na dole ktoś dopisał: „Numer XLII wymazany. L.”","quest",0,0.1,1,rarity="rare")
item("ship_pass","Bilet na rejs","Kwit z pieczęcią kapitanatu Walenhall. Uprawnia do jednego rejsu statkiem – oddajesz go przy wejściu na pokład.","misc",30,0.0,5,rarity="uncommon")
pot("thadwen_sun_balm","Słoneczny balsam z Thadwen","Gnomi balsam z miodu i proszku z pancerza tarczogrzbieta. Leczy, przyspiesza gojenie i chroni przed żarem.",45,{"heal":20,"statuses":S(("regeneration",40,1),("sun_ward",300,1))},"uncommon")
write("items", I)
