from common import write, clean
M = []
def mon(id, name, desc, level, hp, atk, acc=70, eva=5, armor=0, speed=100, sight=7, ai="aggressive", tags=None, loot=None, xp=None, resist=None, abilities=None, abch=0.25, onHit=None, gold=0, night=False, fullmoon=False, camo=False, ranged=0, proj=None, summons=None, scale=1.0, color=None, death=None, light=0, wiki=None, hd=1, dialogue=None):
    boss = "boss" in (tags or [])
    if id != "shade_of_kainer":
        k = 1.25 if boss else 1.55
        atk = (max(1,round(atk[0]*k)), max(1,round(atk[1]*k))) + tuple(atk[2:])
        if not boss: hp = int(round(hp*1.3)); acc += 5
    a = {"min":atk[0],"max":atk[1],"type":atk[2] if len(atk)>2 else "cut"}
    armor = int(armor / 2 + 0.5)   # skala pancerza: 1 pkt = 1 obrażenie mniej na trafienie (dawniej 0,5)
    M.append(clean({"id":id,"name":name,"desc":desc,"level":level,"hp":hp,"attack":a,"acc":acc,"evasion":eva,"armor":armor,"speed":speed,"sight":sight,"ai":ai,"tags":tags or [],"loot":loot or [],"xp":xp if xp is not None else int(6+level*level*1.6+hp/6),"resist":resist or {},"abilities":abilities or [],"abilityChance":abch,"onHit":onHit or [],"gold":gold,"nightOnly":night,"fullMoonOnly":fullmoon,"camouflage":camo,"ranged":ranged,"projectile":proj,"summons":summons or [],"scale":scale,"color":color,"deathScript":death,"light":light,"wiki":wiki,"density":hd if hd != 1 else None,"dialogue":dialogue}))
def L(item, ch=1.0, mn=1, mx=1): return {"item":item,"chance":ch,"min":mn,"max":mx}
def H(s, d=3, ch=1.0, p=1): return {"status":s,"duration":d,"chance":ch,"power":p}
# łup jednorazowy: wypada najwyżej raz w grze (Game.LootAllowed), opcjonalnie pod warunkiem DSL
def LO(item, ch, cond=None): return dict(L(item, ch), once=True, **({"cond": cond} if cond else {}))
UNDEAD = {"poison":1.0,"holy":-0.5,"fire":-0.25,"death":0.8,"pierce":0.3}
# --- zwierzęta
mon("wolf","Wilk","Watahy wilków przemierzają bory Ligortu i Gór Północnych.",2,16,(2,5,"cut"),72,12,0,125,8,tags=["beast","pack"],loot=[L("wolf_pelt",0.6),L("raw_meat",0.7)],abilities=["m_howl"],abch=0.1)
mon("wild_dog","Zdziczały pies","",1,11,(2,4,"cut"),68,10,0,120,7,tags=["beast","pack"],loot=[L("raw_meat",0.4)])
mon("boar","Dzik","",2,20,(3,6,"pierce"),68,6,1,110,6,tags=["beast"],loot=[L("raw_meat",0.7,1,2),L("leather_scraps",0.5)],abilities=["m_charge"],abch=0.15)
mon("deer","Jeleń","",1,12,(1,3,"blunt"),60,15,0,140,9,ai="critter",tags=["beast","critter"],loot=[L("raw_meat",0.7,1,2),L("leather_scraps",0.7,1,2)],xp=6)
mon("bear","Niedźwiedź","",5,48,(5,11,"cut"),72,4,2,105,7,tags=["beast","solitary"],loot=[L("bear_pelt",0.8),L("raw_meat",0.7,2,3)],abilities=["m_bleed_claws"],abch=0.2)
mon("cave_bat","Nietoperz jaskiniowy","",1,7,(1,3,"pierce"),70,22,0,150,6,tags=["beast","flying","darkvision","pack"],loot=[L("bat_eye",0.6)])
mon("giant_spider","Olbrzymi pająk","Czai się w pajęczynach – jego jad jest cennym składnikiem alchemicznym.",3,20,(3,6,"pierce"),72,10,1,115,7,tags=["beast","darkvision"],loot=[L("spider_venom_gland",0.6),L("spider_silk_gland",0.5),L("spider_hemolymph",0.4),L("silk",0.4)],abilities=["m_web"],abch=0.25,onHit=[H("poison",4,0.4)],scale=1.12)
mon("giant_scorpion","Olbrzymi skorpion","Jego jad to jedna z najsilniejszych znanych trucizn.",5,34,(4,9,"pierce"),72,6,4,100,6,tags=["beast"],loot=[L("scorpion_gland",0.7)],onHit=[H("poison",4,0.35,2)],resist={"fire":0.2},scale=1.12)
mon("bog_leech","Pijawka bagienna","",1,12,(1,3,"pierce"),70,4,0,80,5,tags=["beast","aquatic"],onHit=[H("bleed",3,0.5)],loot=[L("blood_vial",0.4)])
mon("orox","Orox","Potężny roślinożerca o łukowato wygiętych rogach. Zwykle spokojny, lecz sprowokowany rusza do gwałtownej szarży.",6,70,(7,13,"pierce"),70,4,4,110,7,ai="passive",tags=["beast"],loot=[L("orox_horn",0.8),L("raw_meat",0.7,2,4),L("leather_scraps",0.7,2,3)],abilities=["m_charge"],abch=0.3,scale=1.15,wiki="Orox")
mon("mammoth","Mamut","",10,140,(12,22,"blunt"),70,2,6,95,7,ai="passive",tags=["beast"],loot=[L("mammoth_fur",0.7),L("mammoth_tusk",0.6),L("raw_meat",0.7,3,5)],abilities=["m_stomp"],abch=0.3,scale=1.15,resist={"ice":0.5},wiki="Mamut")
mon("woolly_rhino","Nosorożec włochaty","",8,95,(9,16,"pierce"),70,3,7,105,6,ai="passive",tags=["beast"],loot=[L("rhino_horn",0.7),L("raw_meat",0.7,2,3)],abilities=["m_charge"],abch=0.35,scale=1.3,resist={"ice":0.4},wiki="Nosorożec Włochaty")
# --- bestie z wiki
mon("bies","Bies","Zniekształcona postać o nienaturalnie długich kończynach i zakrzywionych szponach. Jest pozostałością woli człowieka, który umarł owładnięty jednym pragnieniem.",5,34,(5,9,"cut"),76,12,1,120,8,tags=["monster","solitary"],abilities=["m_bleed_claws"],abch=0.3,resist={"holy":-0.3,"poison":0.5},loot=[L("bone_dust",0.5)],night=True,wiki="Bies")
mon("blyskolot","Błyskolot","Nadrzewny płaz szybujący między drzewami i świecący w nocy.",1,5,(1,1,"pierce"),50,25,0,130,6,ai="critter",tags=["critter","flying"],loot=[L("blyskolot_glands",0.8)],xp=4,scale=0.85,light=2,wiki="Błyskolot")
mon("migotnik","Migotnik","Półprzezroczyste stworzenie unoszące się nad bagnami – źródło legend o błędnych ognikach.",1,6,(1,2,"fire"),50,20,0,90,6,ai="critter",tags=["critter","flying"],loot=[L("migotnik_bladder",0.7),L("migotnik_organ",0.6)],xp=4,light=3,wiki="Migotnik")
mon("peszak","Peszak","Rudy, puszysty ssak o wielkich bursztynowych oczach. Za dnia drzemie w koronach drzew, nocą schodzi niżej. Jego spojrzenie wykrzywia los.",1,6,(1,2,"cut"),50,30,0,140,8,ai="critter",tags=["critter"],loot=[L("peszak_whisker",0.7)],xp=8,scale=0.85,wiki="Peszak")
mon("lisciopior","Liściopiór","Drapieżny ptak o piórach jak liście. Święte zwierzę Pansusa – zabicie go to ciężkie tabu.",3,15,(2,5,"cut"),75,25,0,140,10,ai="neutral",tags=["beast","flying","sacred"],loot=[L("lisciopior_feather",0.7,1,2)],camo=True,wiki="Liściopiór")
mon("hasai","Hasai","Dwugłowy wąż o śnieżnobiałej łusce. Porusza się pod śniegiem i paraliżuje ofiary jadem.",8,52,(6,11,"pierce"),78,12,3,115,7,ai="ambush",tags=["beast"],loot=[L("hasai_gland",0.7),L("hasai_saliva",0.6)],abilities=["m_paralyze_bite"],abch=0.3,camo=True,resist={"ice":0.4},wiki="Hasai")
mon("kurhaniec","Kurhaniec","Trzymetrowy ptak nielot o potężnych nogach i głowie przypominającej sępią. Żeruje na padlinie, lecz potrafi też zaatakować żywą zdobycz.",4,30,(4,8,"cut"),72,8,1,135,9,tags=["beast"],loot=[L("kurhaniec_fat",0.7),L("kurhaniec_bile",0.5),L("kurhaniec_feathers",0.8),L("raw_meat",0.8)],abilities=["m_bleed_claws"],abch=0.15,wiki="Kurhaniec")
mon("szronica","Szronica","Ryba podobna do płaszczki o łuskach jak kryształki lodu. Zakopuje się w mule.",3,20,(3,6,"pierce"),72,10,1,100,5,ai="ambush",tags=["beast","aquatic","swimmer","shallow_swimmer"],loot=[L("szronica_heart",0.6),L("szronica_scale",0.8),L("szronica_fin",0.7)],onHit=[H("chill",3,0.5)],camo=True,resist={"ice":0.5},wiki="Szronica")
mon("wargul","Wargul","Ślepy, masywny czworonóg o potężnych pazurach, zdolny drążyć tunele w ziemi. Morgrasi wykorzystują go jako wierzchowca; zagrożony pluje żrącą wydzieliną.",7,62,(7,13,"cut"),72,4,4,100,8,tags=["beast","darkvision"],loot=[L("wargul_acid",0.6),L("wargul_milk",0.5),L("wargul_nose",0.5)],abilities=["m_charge","m_acid_spit"],abch=0.3,wiki="Wargul")
mon("wrzatnik","Wrzątnik","Masywny roślinożerca z bagien. W razie zagrożenia tryska parzącą pianą z gruczołów szyjnych.",6,58,(4,8,"blunt"),65,2,5,85,6,ai="passive",tags=["beast"],loot=[L("wrzatnik_glands",0.8),L("raw_meat",0.7,2,3)],abilities=["m_scald"],abch=0.4,wiki="Wrzątnik")
mon("tarczogrzbiet","Tarczogrzbiet","Krępe zwierzę o silnych tylnych łapach i grzbiecie pokrytym lśniącymi płytami pancerza. W obliczu zagrożenia osłania się twardą skorupą.",5,40,(4,8,"blunt"),70,6,8,115,6,ai="passive",tags=["beast"],loot=[L("tarczogrzbiet_plate",0.6),L("tarczogrzbiet_powder",0.8)],abilities=["m_shell"],abch=0.3,resist={"fire":0.3},wiki="Tarczogrzbiet")
mon("rock_snail","Ślimak skalny","Na stropach jaskiń ślimaki skalne nieruchomieją, do złudzenia przypominając stalaktyty. Gdy zdobycz znajdzie się pod nimi, chwytają ją długimi mackami.",4,32,(3,7,"blunt"),70,2,6,50,5,ai="ambush",tags=["beast","darkvision"],loot=[L("snail_slime",0.75,1,2)],camo=True,onHit=[H("root",2,0.4)],wiki="Ślimak skalny")
mon("czerwiec_swarm","Rój czerwców","Chmara rdzawoczerwonych chrząszczy z Kazallachu. Żywią się rdzawnikami – a przy okazji metalem, który ktoś ma na sobie.",2,12,(2,4,"pierce"),75,18,2,110,5,tags=["beast","pack","darkvision"],loot=[L("czerwiec_powder",0.4),L("dried_czerwiec",0.3)],onHit=[H("corroded",4,0.25)],resist={"fire":0.5},wiki="Czerwiec")
mon("zmijorosl","Żmijorośl","Drapieżna roślina z olbrzymim kwiatem i kolczastymi pnączami, którymi przyciąga zdobycz. Kwiat jest biały, gdy roślina jest głodna, i krwistoczerwony po posiłku.",6,50,(5,10,"pierce"),78,0,3,100,5,ai="ambush",tags=["plant","static"],loot=[L("zmijorosl_petal",0.8,1,2),L("zmijorosl_nectar",0.6),L("zmijorosl_seeds",0.5),L("zmijorosl_fibers",0.7)],abilities=["m_vine_pull"],abch=1.0,onHit=[H("root",2,0.6),H("bleed",3,0.4)],camo=True,resist={"fire":-0.5,"poison":0.5},wiki="Żmijorośl")
mon("torfun","Torfun","Trzymetrowy, przygarbiony stwór spleciony z korzeni, oblepiony mchem, z kilkunastoma oczami. Czeka nieruchomo w bagnie.",6,50,(6,11,"blunt"),75,6,3,95,9,ai="ambush",tags=["monster"],loot=[L("peat",0) if False else L("resin",0.6),L("skalokorzen_fibers",0.4)],abilities=["m_root_grasp"],abch=0.3,camo=True,resist={"fire":-0.3},wiki="Torfun")
mon("topielica","Topielica","Czarnoskóra istota o bladych oczach bez źrenic. Wynurza się nocą, zwykle przy pełni. Kto spojrzy jej w oczy, zapomina, kim jest.",7,46,(6,11,"cut"),78,14,1,100,8,tags=["monster","aquatic"],night=True,abilities=["m_gaze","m_water_burst"],abch=0.4,onHit=[H("drown",3,0.3)],resist={"water":0.8,"fire":-0.3},wiki="Topielica")
mon("forest_troll","Troll leśny","Porośnięty mchem i pnączami – z daleka łatwo pomylić go z pniem.",7,70,(7,13,"blunt"),70,4,3,95,7,ai="ambush",tags=["monster","solitary"],loot=[L("troll_hide",0.7),L("moss",0) if False else L("resin",0.4)],abilities=["m_regrow"],abch=0.2,camo=True,resist={"fire":-0.4},wiki="Troll")
mon("mountain_troll","Troll górski","Szarego trolla trudno odróżnić od głazu.",9,90,(9,16,"blunt"),70,3,6,95,7,ai="ambush",tags=["monster","solitary"],loot=[L("troll_hide",0.8)],abilities=["m_regrow","m_stomp"],abch=0.25,camo=True,resist={"ice":0.3},wiki="Troll")
mon("plague_troll","Plugawy troll","Troll zmutowany mocą Kainera na Rubieżach Umarłych.",11,120,(10,18,"blunt"),72,3,5,100,7,tags=["monster","undead_touched"],loot=[L("troll_hide",0.5),L("cultist_sigil",0.3)],abilities=["m_regrow"],abch=0.25,onHit=[H("poison",5,0.5,2)],resist={"poison":0.8,"holy":-0.3},wiki="Troll")
mon("drenir","Drenir","Ożywiona istota drzewna z kory, drewna i korzeni.",8,80,(7,13,"blunt"),70,2,6,85,7,ai="neutral",tags=["plant"],loot=[L("drenir_heartwood",0.6),L("resin",0.7,1,2)],abilities=["m_root_grasp"],abch=0.3,resist={"fire":-0.5,"earth":0.5,"pierce":0.4},wiki="Drenirowie")
mon("pokutnik","Pokutnik","Drenir powstały z ukaranego przez druidów skazańca – strzeże świętych miejsc.",9,90,(8,14,"blunt"),72,2,7,85,8,ai="neutral",tags=["plant"],loot=[L("pokutnik_resin",0.8,1,2)],abilities=["m_root_grasp"],abch=0.35,resist={"fire":-0.4,"earth":0.6,"pierce":0.4},wiki="Pokutnik")
mon("skamielec","Skamielec","Istota przemieniona przez nieokiełznaną magię ziemi – na wpół kamień, na wpół roślina.",6,55,(6,11,"blunt"),70,2,7,85,7,tags=["plant","elemental"],loot=[L("skamielec_crystal",0.5),L("skalokorzen_powder",0.5)],abilities=["m_earth_burst"],abch=0.15,resist={"earth":0.6,"pierce":0.5,"cut":0.3,"blunt":-0.2},wiki="Skamielec")
mon("piaskun","Piaskun","Żywiołak przybierający kształt wirującej kolumny piasku. Ostrza i groty przenikają przez jego ciało, lecz woda pozbawia go spójności.",8,60,(7,12,"earth"),74,10,0,105,8,tags=["elemental"],loot=[L("piaskun_sand",0.8,1,2),L("elemental_core",0.3)],abilities=["m_sandstorm"],abch=0.3,resist={"cut":0.6,"pierce":0.7,"blunt":0.5,"earth":0.8,"air":0.3,"water":-0.75,"poison":1.0},wiki="Piaskun")
mon("thought_thief","Złodziej Myśli","Purpurowe, skrzydlate stworzenie o kocim pysku. Unika otwartej walki, a jego spojrzenie podobno wykrada wspomnienia.",7,30,(3,6,"cut"),80,25,0,140,9,ai="coward",tags=["magical","flying"],loot=[L("thief_brain",0.6),L("thief_wing",0.8)],abilities=["m_thought_steal"],abch=0.5,wiki="Złodziej Myśli",death="flag:thought_thief_slain")
mon("rogodziob","Rogodziób","Olbrzymi drapieżny ptak o rogowym wyrostku na czaszce. Spada na ofiary z powietrza, rozszarpując je szponami.",10,95,(10,18,"pierce"),76,12,4,125,10,tags=["beast","flying","solitary"],loot=[L("rogodziob_horn",0.7),L("raw_meat",0.7,2,3)],abilities=["m_charge","m_bleed_claws"],abch=0.3,scale=1.05,wiki="Rogodziób")
# Wielki Sęp – boss najwyższej wieży Bastionu Sępów: większy, silniejszy, z własną grafiką (Tools/artgen/creatures.py: great_vulture).
M.append(dict(M[-1], id="great_vulture", name="Wielki Sęp", sprite="great_vulture",
              desc="Najstarszy rogodziób Antryianu – większy od trzech kurhańców. Pióra ma czarne jak sadza, szyję łysą i czerwoną od padliny, a róg spękany od starości. Gnieździ się na szczycie najwyższej wieży Bastionu Sępów; gobliny znoszą mu mięso, jeńców i wszystko, co błyszczy.",
              level=12, hp=230, attack={"min":18,"max":30,"type":"pierce"}, acc=83, evasion=9, armor=4, speed=120, sight=12,
              xp=300, resist={"air":0.3,"poison":0.3},
              abilities=["m_charge","m_bleed_claws","m_wing_buffet","m_vulture_screech"], abilityChance=0.4, scale=1.3,
              tags=M[-1]["tags"] + ["boss", "unique"]))
# --- dzikie smoki (część 53): rzadkie, losowe (rareMonsters w gen_world.py, smok morski – sztorm na morzu)
DRAGON = ["dragon","boss","wild_dragon"]
mon("red_dragon","Czerwony smok","Smok zamieszkujący kratery Kazallachu. Z jego paszczy wybucha ogień powstający z dwóch wydzielin, które zapalają się w kontakcie z powietrzem.",19,520,(13,24,"cut"),85,8,10,105,11,tags=DRAGON,
    resist={"fire":0.9,"ice":-0.3,"cut":0.25,"pierce":0.25,"poison":0.4},abilities=["m_fire_breath","m_wing_buffet","m_tail_sweep","m_dragon_roar","m_charge"],abch=0.45,
    loot=[L("red_dragon_scale",1,2,4),L("red_dragon_blood",1,1,2),L("red_dragon_glands",1),L("ruby_heart",1)],wiki="Smoki")
mon("green_dragon","Zielony smok","Potężny smok zamieszkujący Smocze Lasy. Jego omszałe łuski zlewają się z gęstą roślinnością, a oddech niesie żrący kwas i trujące opary.",18,580,(12,22,"cut"),82,4,12,95,10,tags=DRAGON,
    resist={"earth":0.9,"poison":1.0,"acid":0.5,"air":-0.3,"fire":-0.15,"cut":0.2},abilities=["m_acid_breath","m_poison_mist","m_tail_sweep","m_charge","m_dragon_roar"],abch=0.45,
    loot=[L("green_dragon_scale",1,2,4),L("green_dragon_blood",1,1,2),L("green_dragon_glands",1),L("green_dragon_bile",1),L("emerald_heart",1)],wiki="Smoki")
mon("wild_blue_dragon","Prastary niebieski smok","Ten sam smok, który powierzył ci Klucz Tigarusa. Wraca nad Wichrowe Grzbiety w pełnię; dopóki go nie zaatakujesz, obserwuje cię z daleka.",22,620,(14,26,"pierce"),86,12,10,110,12,ai="neutral",tags=DRAGON,
    resist={"air":0.9,"earth":-0.25,"cut":0.2,"pierce":0.2,"poison":0.4},abilities=["m_storm_breath","m_lightning","m_wing_buffet","m_tail_sweep"],abch=0.45,
    loot=[L("blue_dragon_scale",1,2,4),L("blue_dragon_blood",1,1,2),L("blue_dragon_organ",1),L("sapphire_heart",1)],wiki="Smoki")
M[-1]["sprite"] = "blue_dragon"  # prastary smok, który odleciał z leża
mon("white_dragon","Biały smok","Wśród śniegów Orlich Gór łatwo pomylić go z ośnieżonym głazem. Potrafi pogrążyć swoje ciało w wieloletnim odrętwieniu, by przebudzić się po dziesiątkach lat.",18,520,(12,22,"cut"),84,8,10,105,11,ai="ambush",tags=DRAGON,camo=True,
    resist={"ice":1.0,"water":0.3,"fire":-0.35,"cut":0.2,"poison":0.4},abilities=["m_ice_breath","m_wing_buffet","m_tail_sweep","m_dragon_roar"],abch=0.45,
    loot=[L("white_dragon_scale",1,2,4),L("white_dragon_blood",1,1,2),L("white_dragon_glands",1),L("diamond_heart",1)],wiki="Smoki")
mon("sea_dragon","Smok morski","Bezskrzydły smok wody, długi jak statek. Nie ma oddechu – zmienia ciśnienie w wodzie, a pęcherze zapadają się z siłą, która łamie poszycie. Nie wychodzi na ląd.",19,620,(14,24,"pierce"),84,6,10,110,12,tags=DRAGON+["aquatic","swimmer"],
    resist={"water":1.0,"ice":0.3,"air":-0.35,"cut":0.2,"pierce":0.2,"poison":0.4},abilities=["m_cavitation","m_tide_slam"],abch=0.5,ranged=6,proj="water",
    loot=[L("sea_dragon_scale",1,2,4),L("sea_dragon_blood",1,1,2),L("aquamarine_heart",1)],wiki="Smoki")
# --- humanoidy
mon("bandit","Zbój","Rabuś z leśnych traktów.",2,22,(3,7,"cut"),70,8,2,100,8,tags=["humanoid","bandit"],gold=18,loot=[L("ration",0.3),L("bandage",0.2),L("iron_dagger",0.1),L("lockpick",0.15)])
mon("bandit_archer","Zbój z łukiem","",3,18,(3,6,"pierce"),74,8,1,100,9,tags=["humanoid","bandit"],gold=15,ranged=6,proj="arrow",loot=[L("arrows",0.6,4,10)])
mon("bandit_leader","Herszt zbójców","",6,55,(6,11,"cut"),76,10,4,100,8,tags=["humanoid","bandit","unique"],gold=80,loot=[L("steel_sword",0.4),L("studded_leather",0.3)],abilities=["power_strike"],abch=0.3)
mon("poacher","Kłusownik","",3,24,(3,7,"pierce"),74,10,1,100,9,tags=["humanoid","bandit"],gold=20,ranged=7,proj="arrow",loot=[L("lisciopior_feather",0.5),L("arrows",0.6,4,10)])
mon("goblin","Goblin","Drobny, przebiegły i podły – gobliny potrafią współpracować, gdy czują zysk lub krew.",1,13,(2,5,"cut"),66,10,1,110,7,ai="coward",tags=["humanoid","bandit","pack"],gold=8,loot=[L("goblin_trinket",0.5)])
mon("goblin_archer","Goblin łucznik","",2,11,(2,5,"pierce"),70,12,0,110,8,tags=["humanoid","bandit"],gold=6,ranged=6,proj="arrow",loot=[L("arrows",0.5,3,8)])
mon("goblin_shaman","Goblin szaman","Szaman Krwawych Piór w pióropuszu z kurhańca. Zamiast łuku nosi kij z żarzącym się węglem w czaszce i sakwę piór nasączonych olejem – to on podpala stepy na rozkaz wodzów i to jego wywary stawiają rannych na nogi.",4,24,(3,6,"fire"),72,10,0,105,8,tags=["humanoid","bandit","caster"],gold=14,ranged=5,proj="fire",loot=[L("kurhaniec_feathers",0.6),L("sulfur",0.4,1,2),L("goblin_trinket",0.4)],abilities=["m_ember_feathers","m_tribal_brew"],abch=0.4,resist={"fire":0.3},wiki="Krwawe Pióra")
mon("kurrak","Kurrak Popielne Pióro","Najstarszy szaman Krwawych Piór. Na jego stelażu wiszą czaszki wykopane z valorańskich kurhanów – wierzy, że ich popiół daje władzę nad ogniem stepu. Kto podejdzie zbyt blisko, staje w kręgu żaru.",9,120,(6,10,"fire"),78,12,2,105,9,tags=["humanoid","bandit","caster","boss","unique"],gold=90,ranged=6,proj="fire",loot=[L("kurhaniec_feathers",1,2,3),L("sulfur",1,1,3),L("tome_fire_ring",0.35),L("ash_feather",1)],abilities=["m_ember_feathers","m_flame_ring","m_tribal_brew"],abch=0.5,summons=["goblin"],resist={"fire":0.6},scale=1.1,death="flag:kurrak_dead",wiki="Krwawe Pióra")
mon("goblin_warlord","Gobliński wódz z Bastionu","",8,85,(8,14,"cut"),76,10,5,100,8,tags=["humanoid","bandit","boss","unique"],gold=120,abilities=["m_howl","power_strike"],abch=0.3)
mon("krwawe_piora_rider","Jeździec Krwawych Piór","Goblin dosiadający kurhańca – postrach Spękanych Równin. Strzela z siodła i rozjeżdża tych, którzy podejdą.",5,40,(5,9,"pierce"),74,12,2,140,9,tags=["humanoid","bandit"],gold=20,loot=[L("kurhaniec_feathers",0.8)],abilities=["m_charge"],abch=0.25,ranged=6,proj="arrow",wiki="Krwawe Pióra")
mon("murahin","Murahin","Barbarzyńca z Wielkiego Stepu.",5,38,(5,10,"cut"),74,8,3,105,8,tags=["humanoid","bandit"],gold=15,wiki="Murahini")
mon("murahin_shaman","Szaman Murahinów","Szaman stepowych plemion, który rozmawia z duchami mrozu Orlich Gór. Na szyi nosi flakony z wydzieliną pajęczyc – jedną kroplą wprawia wierzchowce w szał, inną przywołuje pająki z ciemności. W walce ciska lodowe szpony.",7,42,(4,8,"ice"),76,8,1,100,9,tags=["humanoid","bandit","caster"],gold=25,ranged=6,proj="ice",loot=[L("spider_silk_gland",0.4),L("spider_venom_gland",0.4),L("rune_stone",0.15)],abilities=["m_frost_claw","m_pheromone_brew"],abch=0.4,summons=["giant_spider"],resist={"ice":0.4,"poison":0.3},wiki="Murahini")
mon("spider_rider","Pajęczy Jeździec","Elitarny wojownik Murahinów na gigantycznym pająku.",9,80,(8,14,"pierce"),78,10,4,120,8,tags=["humanoid","bandit"],gold=40,abilities=["m_web"],abch=0.3,onHit=[H("poison",4,0.4)],loot=[L("spider_venom_gland",0.6),L("silk",0.6)],wiki="Pajęczy Jeźdźcy")
mon("scorpion_rider","Skorpioni Jeździec","Elitarny wojownik Murahinów na olbrzymim skorpionie.",10,90,(9,15,"pierce"),78,8,6,110,8,tags=["humanoid","bandit"],gold=45,onHit=[H("poison",4,0.4,2)],loot=[L("scorpion_gland",0.7)],wiki="Skorpioni Jeźdźcy",scale=1.12)
mon("morgras","Morgras","Szaroskóry wojownik podziemi z ogonem zakończonym kostną buławą. Nie czci bogów i gardzi magią.",7,62,(7,12,"cut"),75,6,5,100,7,tags=["humanoid","darkvision"],gold=25,loot=[L("obsidian_shard",0.6),L("morgras_sword",0.08)],abilities=["m_tail_sweep"],abch=0.2,resist={"earth":0.2},wiki="Morgrasi")
mon("morgras_chieftain","Wódz Morgrasów","Jego ogon zakończony jest trzema potężnymi buławami.",12,160,(11,19,"cut"),80,6,8,100,8,tags=["humanoid","boss","darkvision"],gold=150,loot=[L("morgras_sword",1),L("obsidian_shard",1,2,4),L("night_wanderer_ring",0.08)],abilities=["m_tail_sweep","m_charge"],abch=0.35,scale=1.3,wiki="Morgrasi")
mon("morgras_cook","Krag, kucharz morgrasów","Szaroskóry kucharz z obszytym skórą fartuchem i miedzianą chochlą u pasa.",6,55,(4,8,"blunt"),70,5,3,100,7,ai="neutral",tags=["humanoid","darkvision","ally","unique"],wiki="Morgrasi",dialogue="dlg_morgras_cook")
mon("mammoth_rider","Mamuci Jeździec","Drimhar na bojowym mamucie. Szarża tej pary rozbija palisady jak chrust, a z siodła olbrzym dobija maczugą wszystko, co zostało na nogach.",13,190,(14,24,"blunt"),74,2,7,100,8,tags=["humanoid","giant"],gold=45,loot=[L("mammoth_fur",0.7),L("mammoth_tusk",0.5),L("raw_meat",0.7,2,4),L("giant_club",0.12),L("drimhar_furs",0.12)],abilities=["m_charge","m_stomp"],abch=0.3,scale=1.15,resist={"ice":0.5},wiki="Drimharowie")
mon("drimhar_warrior","Wojownik Drimharów","Olbrzym w mamucich futrach. Śmierć w bitwie to dla niego zaszczyt.",10,120,(11,20,"blunt"),74,4,5,100,8,tags=["humanoid","giant"],gold=30,loot=[L("mammoth_fur",0.5),L("giant_club",0.15),L("drimhar_furs",0.1),L("drimhar_bow",0.12)],abilities=["m_stomp"],abch=0.2,resist={"ice":0.4},wiki="Drimharowie")
mon("kainer_cultist","Kultysta Kainera","Wyznawca zakazanego kultu śmierci.",6,40,(5,9,"cut"),74,8,2,100,8,tags=["humanoid","cultist"],gold=30,loot=[L("cultist_sigil",0.7),L("blood_vial",0.5)],abilities=["m_death_bolt"],abch=0.3,resist={"death":0.4})
mon("cult_leader","Arcykapłan kultu śmierci","Ukrywał się pod krypty Elonhall, czekając na przebudzenie Uśpionych – po swojemu.",10,110,(8,14,"cut"),78,8,4,100,8,tags=["humanoid","cultist","boss","unique"],gold=120,loot=[L("cultist_sigil",1),L("tome_drown",0.5)],abilities=["m_death_bolt","m_drain_life"],abch=0.4,summons=["skeleton"],resist={"death":0.6})
mon("inquisitor","Inkwizytor","Łowca heretyków i guślarzy.",8,70,(7,12,"cut"),80,8,6,100,9,tags=["humanoid","pursuer"],gold=40,abilities=["exorcism","power_strike"],abch=0.35,resist={"fire":0.2,"ice":0.2,"water":0.2,"earth":0.2,"air":0.2})
# --- ścigający (część 70): statystyki bazowe są dokładne (bez mnożników mon()), rosną z poziomem postaci przez Game.ScaledDef
def exact(hp, lo, hi, acc, eva, armor, xp=None):
    m = M[-1]; m["hp"] = hp; m["attack"]["min"] = lo; m["attack"]["max"] = hi; m["acc"] = acc; m["evasion"] = eva; m["armor"] = armor
    if xp is not None: m["xp"] = xp
ELEM = lambda v: {"fire":v,"ice":v,"water":v,"earth":v,"air":v}
mon("bounty_hunter","Łowca nagród","Płatny tropiciel w skórzni i kapturze, z kuszą na plecach i siecią u pasa. Nie pyta, czy list jest sprawiedliwy – liczy się nagroda.",10,150,(14,24,"pierce"),86,12,4,100,8,tags=["humanoid","pursuer"],gold=60,abilities=["m_web","power_strike","charge"],abch=0.35,resist=ELEM(0.1),loot=[L("bolts",0.6,3,8),L("arrows",0.4,3,8),L("bandage",0.5,1,2),L("healing_potion",0.3),dict(L("steel_sword",0.05),quality=1)])
exact(150,14,24,86,12,4,xp=220)
mon("hunter_archer","Zbój łowcy z łukiem","Najemny łucznik, który ściga list gończy razem z łowcą nagród.",7,100,(9,16,"pierce"),82,10,2,100,9,tags=["humanoid","pursuer"],gold=30,ranged=7,proj="arrow",loot=[L("arrows",0.6,4,10),L("bandage",0.3)])
exact(100,9,16,82,10,2,xp=110)
mon("paladin","Paladyn","Zaprzysiężony obrońca korony i świątyni pięciu bogów. W płycie i tabardzie, z buzdyganem i tarczą – nie ugnie się, nie da się przekupić.",14,230,(16,27,"blunt"),86,4,8,100,8,tags=["humanoid","pursuer"],gold=50,abilities=["power_strike","shield_bash","divine_light","prayer_heal"],abch=0.4,resist=dict(ELEM(0.25),death=0.5),loot=[L("dawn_mace",0.03),L("healing_potion",0.3)])
exact(230,16,27,86,4,8,xp=420)
mon("mykari_host","Nosiciel Mykari","Ciało przejęte przez grzybnię. Zarodniki wylatują z każdej rany.",9,80,(7,13,"blunt"),70,4,3,90,7,tags=["monster"],loot=[L("mykari_spores",0.5),L("mykari_mycelium",0.7)],abilities=["m_spores"],abch=0.35,resist={"fire":-0.6,"poison":0.8},wiki="Mykari")
# --- nieumarli
mon("skeleton","Szkielet","Kości ożywione wolą Kainera.",3,24,(3,7,"cut"),70,6,2,95,8,tags=["undead","darkvision"],resist=UNDEAD,loot=[L("bone_dust",0.6),L("bone_shards",0.6)])
mon("skeleton_archer","Szkielet łucznik","",4,20,(3,7,"pierce"),74,8,1,95,9,tags=["undead","darkvision"],resist=UNDEAD,ranged=7,proj="arrow",loot=[L("arrows",0.5,3,8),L("bone_dust",0.4)])
mon("ghoul","Ghul","Pożeracz trupów z Rubieży.",6,46,(5,10,"cut"),74,8,2,110,8,tags=["undead","darkvision"],resist=UNDEAD,onHit=[H("poison",4,0.4),H("paralyze",1,0.1)],loot=[L("bone_dust",0.6)])
mon("wraith","Upiór","Dusza, która zbłądziła w Ostatniej Podróży – albo sługa Kainera podszywający się pod zmarłego.",8,48,(6,12,"death"),78,16,0,110,9,tags=["undead","flying","darkvision"],resist={"cut":0.5,"pierce":0.6,"blunt":0.4,"poison":1.0,"death":0.9,"holy":-0.6,"fire":-0.2},abilities=["m_drain_life"],abch=0.25,light=1)
mon("ice_wraith","Lodowy upiór","Duch Lanara zamarznięty w chwili katastrofy.",10,60,(7,13,"ice"),78,14,0,105,9,tags=["undead","flying","darkvision"],resist={"cut":0.5,"pierce":0.6,"ice":0.9,"poison":1.0,"fire":-0.5,"holy":-0.4},abilities=["m_frost_breath"],abch=0.25)
mon("lich","Licz","Czarnoksiężnik, który oddał duszę Kainerowi. Prowadzi armie umarłych przez Galithię.",14,160,(8,14,"death"),82,10,5,100,9,tags=["undead","boss","darkvision"],resist={"poison":1.0,"death":0.9,"ice":0.4,"holy":-0.5,"fire":-0.3},abilities=["m_death_bolt","m_drain_life","frost_nova"],abch=0.5,summons=["skeleton","skeleton_archer"],gold=200,loot=[L("lich_phylactery",1),L("tome_blizzard",0.5),L("lich_orders",1)],wiki="Licz")
mon("lich_lord","Morvath, Licz-Wódz","Pierwszy z liczów, którzy przeszli przez Wrota. Strzeże przejścia, przez które wpływ Kainera wraca na świat.",20,420,(12,22,"death"),86,12,8,100,10,tags=["undead","boss","unique","darkvision"],resist={"poison":1.0,"death":0.95,"ice":0.4,"holy":-0.4,"fire":-0.2},abilities=["m_death_bolt","m_drain_life","blizzard","m_frost_breath"],abch=0.55,summons=["skeleton","wraith","ghoul"],gold=600,loot=[L("lich_phylactery",1),L("lanar_staff",0.5)],scale=1.3,death="flag:lich_lord_dead")
mon("plague_troll_boss","Utopiec z doków","Ogromny plugawy troll, który zagnieździł się w zatopionych dokach Słonogrodu.",12,190,(11,19,"blunt"),74,3,6,100,7,tags=["monster","boss","unique"],abilities=["m_regrow","m_stomp"],abch=0.3,onHit=[H("poison",5,0.6,2)],resist={"poison":0.8,"holy":-0.3},gold=150,scale=1.2,death="flag:slonogrod_cleared")
mon("ancient_forest_troll","Prastary troll leśny","Troll, który przeżył kilka ludzkich pokoleń: ma ponad pięć metrów wzrostu, z grzbietu wyrastają mu świerczki, a broda z mchu sięga piersi. Rzuca głazami i wyrwanymi pniami. W Bezkresnej Puszczy wychodzi z gęstwiny tylko wtedy, gdy ktoś na niego zapoluje.",12,260,(12,20,"blunt"),76,2,6,90,9,tags=["monster","boss","unique","solitary"],loot=[L("ancient_troll_beard"),L("troll_hide",1,2,3),L("resin",0.8,1,3)],abilities=["m_hurl_rock","m_hurl_log","m_stomp","m_regrow"],abch=0.4,camo=True,resist={"fire":-0.35},death="flag:great_hunt_troll_dead",wiki="Troll")
mon("shade_of_kainer","Cień Kainera","Sługa Boga Śmierci na granicy Wymiaru Umarłych. Nie da się go zranić – można tylko uciec.",1,999,(1,1,"death"),100,0,99,72,6,tags=["undead","darkvision"],resist={"cut":1,"pierce":1,"blunt":1,"fire":1,"ice":1,"water":1,"earth":1,"air":1,"poison":1,"death":1,"holy":1,"acid":1},xp=0)
# --- konstrukty i bossy
mon("last_powdermaster","Ostatni Prochmistrz","Wygnany rusznikarz z Kazalfell. Przez lata dopracowywał broń opartą na skradzionych projektach. Dziś rozmawia z mosiężnym okiem na lufie.",15,240,(12,18,"pierce"),82,12,8,100,17,ai="neutral",tags=["humanoid","boss","unique"],ranged=10,proj="bullet",abilities=["m_powder_charge"],abch=0.7,resist={"fire":0.3},loot=[L("eye_of_kazalfell"),L("powder_shot",1,10,16)],death="flag:powdermaster_dead",dialogue="dlg_powdermaster")
mon("lanar_guardian","Lanarski strażnik","Błękitny kamienny posąg ożywiony magią Lanarów.",9,85,(8,14,"blunt"),75,4,9,90,8,tags=["construct","darkvision"],resist={"poison":1.0,"pierce":0.5,"cut":0.3,"blunt":-0.2},abilities=["m_earth_burst","m_arc_line"],abch=0.3,loot=[L("lanar_fragment",0.05),L("elemental_core",0.4)])
mon("lanar_colossus","Kolos Lanarów","Strażnik skarbca Lanarów, wykuty z piaskowca i błękitnego kryształu.",13,220,(12,20,"blunt"),78,4,10,90,9,tags=["construct","boss","darkvision"],resist={"poison":1.0,"pierce":0.5,"cut":0.3,"fire":0.4},abilities=["m_stomp","m_earth_burst"],abch=0.4,scale=1.5,loot=[L("elemental_core",1,1,2),L("lanar_fragment",1)],death="flag:colossus_dead")
mon("skamienialy_drwal","Skamieniały Drwal","Drwal z Grassdren, który przekroczył linię menhirów. Dziś to niemal sam kamień – i wciąż pamięta swoją siekierę.",9,130,(9,16,"cut"),76,3,9,85,8,tags=["plant","elemental","boss","unique"],resist={"earth":0.7,"pierce":0.5,"cut":0.3,"blunt":-0.2},abilities=["m_earth_burst","m_stomp"],abch=0.35,loot=[L("skamielec_crystal",1,2,3),L("menhir_shard",1)],scale=1.3,death="flag:drwal_dead")
mon("corrupted_drenir","Spaczony Drenir","Strażnik Lasu Ostatniej Pieśni skażony mocą Kainera.",12,180,(10,17,"blunt"),76,2,8,85,8,tags=["plant","boss","unique"],resist={"fire":-0.4,"earth":0.6,"pierce":0.4,"death":0.4},abilities=["m_root_grasp","m_drain_life"],abch=0.4,summons=["drenir"],scale=1.4,death="flag:arenda_grove_cleansed")
mon("biala_pani","Biała Pani","Lanarka, która oddała się służbie Kainera i przybrała postać olbrzymiego białego pająka. W miejscu jej trzeciego oka pozostała blizna, a dziesiątki nowych oczu pokrywają całe ciało.",17,360,(11,20,"pierce"),84,14,7,110,10,tags=["undead_touched","boss","unique","darkvision"],resist={"poison":0.9,"ice":0.5,"death":0.7,"fire":-0.3,"holy":-0.3},abilities=["m_web","m_paralyze_bite","m_death_bolt","m_thought_steal"],abch=0.5,summons=["giant_spider"],onHit=[H("poison",4,0.5,4)],scale=1.2,gold=300,loot=[L("white_lady_silk",1)],death="flag:white_lady_dead",wiki="Biała Pani")
mon("blue_dragon","Prastary niebieski smok","Ostatni smok Wichrowych Grzbietów, ten sam, którego spotkał Bormfar Szalony. Lanarowie powierzyli mu coś, czego strzegł przez trzy ery.",22,620,(14,26,"pierce"),86,10,12,110,12,ai="neutral",tags=["dragon","boss","unique"],resist={"air":0.9,"pierce":0.3,"cut":0.3,"earth":-0.2,"poison":0.5},abilities=["m_lightning","m_tail_sweep","storm","m_charge"],abch=0.5,loot=[L("blue_dragon_scale",1,2,4),L("blue_dragon_blood",1,1,2),L("blue_dragon_organ",1),L("sapphire_heart",1),L("tigarus_key",1)],scale=1.0,death="flag:dragon_slain",wiki="Smoki",dialogue="dlg_dragon")
for el, nm, dmg, ab in [("fire","ognia",(9,15,"fire"),["fire_bolt","fire_ring"]),("ice","lodu",(8,14,"ice"),["ice_shard","frost_nova"]),("water","wody",(8,14,"water"),["water_whip","drown"]),("earth","ziemi",(9,15,"earth"),["earth_spike","entangle"]),("air","powietrza",(8,15,"air"),["lightning","gust"])]:
    res = {"cut":0.4,"pierce":0.4,"blunt":0.3,"poison":1.0,"death":0.7,"holy":-0.5,el:0.9}
    mon("rowny_"+el,"Równy Żywiołom – miecz "+nm,"Upiór w czarnym, poszarpanym płaszczu. Pod kapturem – pustka. Niegdyś paladyn króla Erwina Żelaznorękiego, dziś przeklęty.",12,150,dmg,82,12,6,105,9,tags=["undead","boss","unique","rowni"],resist=res,abilities=ab,abch=0.4,loot=[L("rowny_sword_"+el,1),L("gold",1,50,120)],death="var:rowni_slain+=1",wiki="Równi Żywiołom")
# --- istoty z podręcznika „Arthalion RPG” i Lore świata (rozszerzenie)
mon("wywerna","Wywerna","Smukły, niemal ślepy drapieżnik o błoniastych skrzydłach i ogonie zakończonym grzechotką. Za pomocą przenikliwych pisków wyczuwa otoczenie, a na zdobycz pluje śmiertelnym jadem.",9,82,(8,14,"pierce"),76,12,3,115,9,tags=["beast","flying","darkvision"],loot=[L("wyvern_venom_gland",0.7),L("wyvern_scale",0.6,1,2),L("raw_meat",0.8,1,2)],abilities=["m_poison_spit","m_tail_sweep"],abch=0.3,onHit=[H("poison",4,0.4,2)],resist={"poison":1.0},scale=1.0,wiki="Wywerna")
mon("pozeracz_dusz","Pożeracz Dusz","Ostatni z pradawnej rasy, której Kainer zamiast starości dał głód. Dopada ofiarę w błysku wyładowania. Każda pożarta dusza zasklepia jego rany.",16,160,(11,19,"cut"),88,20,5,140,10,tags=["undead","darkvision","solitary"],resist={"death":0.8,"air":0.5,"poison":1.0,"holy":-0.3},loot=[L("storm_blade",0.25),L("bone_dust",0.6,1,3),L("dreamers_shroud",0.03)],abilities=["m_soul_devour","m_storm_blade","m_thunder_lunge"],abch=0.5,gold=60,wiki="Pożeracze Dusz")
mon("nienazwany","Nienazwany","Bezimienny cień z macek i szponów – to, co zostaje z duszy, której nikt nie opłakał. Unosi się nad ziemią i szepcze w czarnej mowie.",6,32,(4,9,"cut"),76,18,0,110,8,tags=["undead","flying","darkvision"],resist=dict(UNDEAD,cut=0.3,blunt=0.3),abilities=["m_terror","m_drain_life"],abch=0.3,night=True,loot=[L("bone_dust",0.5)])
mon("pomiot_kainera","Pomiot Kainera","Bezrozumna, żarłoczna masa mięsa i kości, która wypełza tam, gdzie wpływ Kainera jest najsilniejszy.",10,115,(9,16,"cut"),72,2,4,90,6,tags=["monster","demonic"],abilities=["m_bleed_claws","m_stomp"],abch=0.3,resist={"death":0.5,"poison":0.5,"holy":-0.4},loot=[L("bone_shards",0.7,1,3),L("cultist_sigil",0.2)],scale=1.0)
mon("krwiopij","Krwiopij","Drobny, latający krwiopijca z mokradeł. Pojedynczo niegroźny – ale nigdy nie przylatuje sam.",1,6,(1,2,"pierce"),74,26,0,150,6,tags=["beast","flying","pack"],abilities=["m_blood_suck"],abch=0.3,resist={"poison":0.5},loot=[L("blood_vial",0.25)],xp=5)
mon("rat","Szczur","Wielkie, wygłodniałe szczury z ruin i podziemi.",1,5,(1,2,"pierce"),66,14,0,120,6,tags=["beast","pack"],loot=[],xp=3)
mon("bloodhound","Krwiożerczy ogar","Wygłodzony, bezwłosy pies kultystów Kainera – tropi zbiegów po zapachu krwi.",4,26,(4,8,"cut"),76,12,0,130,9,tags=["beast","pack"],abilities=["m_bleed_claws","m_howl"],abch=0.2,loot=[L("raw_meat",0.3)])
mon("magma_golem","Golem magmowy","Bryły zastygłej lawy spojone żarem wulkanicznych głębin. Powolny, ale niemal niezniszczalny.",9,120,(9,16,"blunt"),70,0,8,80,6,tags=["construct","elemental","darkvision"],resist={"fire":1.0,"poison":1.0,"ice":-0.4,"water":-0.4,"cut":0.3,"pierce":0.4},abilities=["m_magma_burst"],abch=0.3,loot=[L("obsidian_shard",0.8,1,3),L("elemental_core",0.25),L("sulfur",0.6,1,3)],light=2,scale=1.0)
mon("zombie","Zombie","Ożywione zwłoki – powolne, bezmyślne i cuchnące. Kultyści Kainera budzą je setkami.",3,26,(3,7,"blunt"),66,2,0,75,6,tags=["undead","darkvision"],resist=UNDEAD,onHit=[H("poison",3,0.2)],loot=[L("bone_shards",0.5)])
mon("morgras_rider","Morgras na wargulu","Wojownik morgrasów dosiadający oswojonego wargula – szybki w tunelach i straszny w szarży.",9,95,(9,15,"blunt"),78,4,6,115,8,tags=["humanoid","darkvision"],gold=40,loot=[L("wargul_milk",0.4),L("coal",0.6,1,3),L("morgras_sword",0.08),L("night_wanderer_ring",0.03)],abilities=["m_charge","m_tail_sweep"],abch=0.3,scale=1.0,wiki="Morgrasi")
# łupy: broń z podręcznika trafia do ekwipunku tych, którzy by ją nosili
EXTRA_LOOT = {"goblin_archer":[L("short_bow",0.1)], "krwawe_piora_rider":[L("short_bow",0.15),L("arrows",0.6,3,8)],
              "bandit":[L("knife",0.12),L("spiked_club",0.06),L("cudgel",0.06)], "murahin":[L("saber",0.1)], "scorpion_rider":[L("saber",0.1)],
              "spider_rider":[L("short_bow",0.12)], "bandit_leader":[L("greatsword",0.2),L("chain_coif",0.15)], "inquisitor":[L("pistol",0.06),L("powder_shot",0.3,3,8)],
              "poacher":[L("catch_pole",0.05),L("longbow",0.04)], "morgras":[L("war_pick",0.06)], "kainer_cultist":[L("knife",0.15)]}
# rzadkie i legendarne łupy (część 29): zwykli przeciwnicy – 1,5–4%, bossowie – 12–40%
RARE_LOOT = {"krwawe_piora_rider":[L("steppe_bow",0.03)], "mammoth_rider":[L("narwhal_lance",0.04)], "spider_rider":[L("steppe_bow",0.03)], "goblin_warlord":[L("steppe_bow",0.3)],
             "scorpion_rider":[L("steppe_bow",0.03),L("scorpion_spear",0.04)], "murahin":[L("scorpion_spear",0.015)],
             "drenir":[L("drenir_bow",0.015)], "corrupted_drenir":[L("drenir_bow",0.4)],
             "inquisitor":[L("dawn_mace",0.02)], "lich":[L("dawn_mace",0.2),L("fire_staff",0.06),L("ice_staff",0.06)],
             "lanar_guardian":[L("lanar_aegis",0.01)], "lanar_colossus":[L("lanar_aegis",0.3)],
             "wraith":[L("wraith_shroud",0.02)], "ice_wraith":[L("wraith_shroud",0.03)], "nienazwany":[L("wraith_shroud",0.03)],
             "thought_thief":[L("thief_ring",0.12)],
             # część 76: sprzęt maga, Pancerz Kolosa, Hełm Rogatych Czaszek, lepsze strzały (część 77: kostury też z licza, rzadsze spodnie kapłana)
             "goblin_shaman":[L("fire_staff",0.04)], "kurrak":[L("fire_staff",0.3)], "murahin_shaman":[L("ice_staff",0.04)],
             "great_vulture":[L("horned_helm",0.25)]}
RARE_LOOT["lanar_guardian"] = RARE_LOOT["lanar_guardian"] + [L("lanar_priest_trousers",0.015)]
RARE_LOOT["lanar_colossus"] = RARE_LOOT["lanar_colossus"] + [L("lanar_priest_trousers",0.15),L("colossus_armor",0.15)]
EXTRA_LOOT["krwawe_piora_rider"] = EXTRA_LOOT["krwawe_piora_rider"] + [L("arrows_kurhaniec",0.2,2,6)]
for k, v in RARE_LOOT.items(): EXTRA_LOOT[k] = EXTRA_LOOT.get(k, []) + v
# Kartka goblina o Wielkim Sępie – jedna na grę, póki Sęp żyje; pisze ją zwykły goblin, więc nie wypada z szamanów ani wodzów.
for k, ch in {"goblin": 0.02, "goblin_archer": 0.02, "krwawe_piora_rider": 0.05}.items():
    EXTRA_LOOT[k] = EXTRA_LOOT.get(k, []) + [LO("vulture_note", ch, "!killed:great_vulture;!flag:vulture_nest_looted")]
for m in M:
    if m["id"] in EXTRA_LOOT:   # nowa lista – Wielki Sęp dzieli listę łupów z rogodziobem (dict(M[-1], …))
        m["loot"] = list(m.get("loot", [])) + EXTRA_LOOT[m["id"]]
# opisy do bestiariusza dla istot, które ich nie miały
DESC = {
 "wild_dog": "Zdziczały pies z porzuconych zagród. Poluje w sforze i rzuca się na słabszych.",
 "boar": "Odyniec o długich szablach. Ranny szarżuje bez opamiętania.",
 "deer": "Płochliwy jeleń – ucieka na widok człowieka. Mięso i skóra warte są pościgu.",
 "bear": "Brunatny niedźwiedź. Zwykle omija ludzi, ale zaciekle broni swojego terenu.",
 "cave_bat": "Nietoperz wielkości kota. Całe stada zrywają się z sufitów jaskiń przy każdym hałasie.",
 "bog_leech": "Pijawka długa jak ramię. Czeka w mętnej wodzie i przysysa się do każdego, kto brodzi.",
 "mammoth": "Kudłaty olbrzym północnych pustkowi. Spokojny, dopóki ktoś go nie zaczepi – wtedy tratuje wszystko.",
 "woolly_rhino": "Kolos tundry w gęstym futrze. Pasie się w spokoju, ale rozdrażniony szarżuje z rogiem na przedzie.",
 "bandit_archer": "Zbój z łukiem. Strzela z ukrycia, zanim zdążysz go dostrzec.",
 "bandit_leader": "Przywódca bandy z traktów – lepiej uzbrojony i bezwzględny. Reszta słucha go ze strachu.",
 "poacher": "Myśliwy, który poluje tam, gdzie nie wolno – także na święte zwierzęta Pansusa.",
 "goblin_archer": "Goblin z krótkim łukiem. Sam tchórzliwy, w gromadzie niebezpieczny.",
 "goblin_warlord": "Największy i najbardziej podstępny z goblinów Bastionu. Nosi trofea z pokonanych wrogów.",
 "skeleton_archer": "Kości dawnego strzelca poruszane plugawą magią. Nie męczy się i nie zna strachu.",
}

# ---- trucizna i krwawienie: zatrucie trwa długo (1 obrażenie na turę za każdy stopień mocy – bez odtrutki
#      potrafi zabrać sporo zdrowia), krwawienie jest gwałtowniejsze (2 na turę za stopień), ale krótsze – do opatrzenia ran
def _dot_turns(e):
    if e.get("status") == "poison": e["duration"] = max(10, e["duration"] * 3)
    elif e.get("status") == "bleed": e["duration"] = max(5, int(round(e["duration"] * 1.6)))
for m in M:
    if not m.get("desc") and m["id"] in DESC: m["desc"] = DESC[m["id"]]
    for e in m.get("onHit", []): _dot_turns(e)
# --- starcia z celem (Game.StartScenario): sprzymierzeńcy sceny i jej przeciwnicy
mon("bandit_runner","Posłaniec bandy","Lekkozbrojny posłaniec bandy. Na widok intruza zamiast walczyć biegnie do dzwonu, by zaalarmować pozostałych zbójów.",2,16,(1,3,"blunt"),60,12,0,85,9,tags=["humanoid","bandit"],gold=5,xp=24)
mon("merchant_wagon","Wóz kupiecki","Kryty wóz zaprzężony w woły. Woły stają dęba, gdy obok jest napastnik.",1,120,(0,1,"blunt"),0,0,8,100,4,ai="passive",tags=["construct","ally"],xp=0)
mon("guide_radosz","Brat Radosz","Młody mnich Kultu Wstrzymanego Oddechu. Zna drogę do starszych krypt i modli się, dopóki ktoś nie zmusi go do walki.",5,60,(2,4,"blunt"),70,6,2,100,7,ai="passive",tags=["humanoid","ally"],xp=0)
mon("dune_guard_nahir","Nahir, Strażnik Wydm","Elf z Ashdath. W walce trzyma się karawany i odciąga od niej napastników.",9,74,(6,10,"pierce"),79,9,5,105,8,ai="passive",tags=["humanoid","ally"],resist={"poison":0.25},xp=0)
mon("ritualist","Kultysta przy ołtarzu","Wyznawca Kainera odprawiający rytuał przebudzenia. Dopóki stoi w kręgu i nikt mu nie przeszkodzi, śpiewa.",6,26,(4,8,"cut"),70,6,1,90,8,tags=["humanoid","cultist"],gold=20,resist={"death":0.4},loot=[L("cultist_sigil",0.6)])
M[-1]["sprite"] = "kainer_cultist"
mon("awakened_sleeper","Przebudzony Uśpiony","Jeden z Uśpionych, wyrwany ze snu rytuałem. Lód jeszcze trzeszczy mu w stawach, a oczy ma otwarte i puste.",9,100,(6,11,"blunt"),76,4,4,85,8,tags=["undead","darkvision","unique"],resist={"poison":1.0,"holy":-0.5,"fire":-0.25,"death":0.8,"ice":0.6},loot=[L("tome_frost_armor",0.35),L("bone_dust",1,1,3)],scale=1.25,color="#a8c8e0")
M[-1]["sprite"] = "zombie"

# część 76: Przebudzony Kolos – po śmierci pierwszego Kolosa Lanarów czasem staje w miejscu lanarskiego strażnika (Game.RisenColossusFor).
#   Te same statystyki co Kolos, ale bez znacznika bossa: odradza się jak zwykła istota i nie ustawia flagi zadania.
_col = next(m for m in M if m["id"] == "lanar_colossus")
M.append(dict(_col, id="lanar_colossus_risen", name="Przebudzony Kolos", sprite="lanar_colossus",
              desc="Drugi strażnik skarbca, którego magia ruin obudziła po upadku pierwszego Kolosa. Kamień jeszcze sypie się z jego barków, ale kryształ w piersi świeci tak samo.",
              tags=["construct","solitary","darkvision"], deathScript=None,
              loot=[L("elemental_core",1,1,1),L("lanar_fragment",0.25),L("lanar_aegis",0.05),L("lanar_priest_trousers",0.06),L("colossus_armor",0.06)]))
M[-1] = {k: v for k, v in M[-1].items() if v is not None}
for species in ("skeleton", "ghoul"):
    base = next(m for m in M if m["id"] == species)
    attacker = "island_" + species
    M.append(dict(base, id=attacker, sprite=species, deathScript="flag:" + attacker + "_slain"))

write("monsters", M)
