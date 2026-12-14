from common import write, clean
from coords import COORDS
L = []
def loc(id, name, type, kingdom, biome, size=1, danger=0, features=None, npcs=None, monsters=None, dungeon=None, desc="", wiki=None, races=None, god=None, hidden=False, reqFlag=None, plants=None, port=False, onEnter=None, ground=None, bosses=None, rare=None, tower=None, warmClimate=None, worldParent=None):
    x, y = COORDS[id]
    L.append(clean({"id":id,"name":name,"type":type,"kingdom":kingdom,"biome":biome,"x":x,"y":y,"size":size,"danger":danger,"features":features or [],"npcs":npcs or [],"monsters":monsters or {},"dungeon":dungeon,"tower":tower,"desc":desc,"wiki":wiki or name,"races":races or [],"god":god,"hidden":hidden,"reqFlag":reqFlag,"plants":plants or [],"port":port,"onEnter":onEnter,"ground":ground,"bosses":bosses or [],"rareMonsters":rare}))
    if warmClimate is not None:
        L[-1]["warmClimate"] = warmClimate
    if worldParent is not None:
        L[-1]["worldParent"] = worldParent
def N(npc=None, role=None, building=None, count=1, race=None, shop=None, dialogue=None, god=None): return clean({"npc":npc,"role":role,"building":building,"count":count,"race":race,"shop":shop,"dialogue":dialogue,"god":god})
def D(id, name, theme, levels, monsters, boss=None, danger=2, treasure=None, reqFlag=None, bossScript=None, entrance=None, floorNames=None, openRoof=None, statue=None): return clean({"id":id,"name":name,"theme":theme,"levels":levels,"monsters":monsters,"boss":boss,"danger":danger,"treasure":treasure or [],"reqFlag":reqFlag,"bossScript":bossScript,"entrance":entrance,"floorNames":floorNames,"openRoof":openRoof,"statue":statue})
def T(item, ch=1.0, mn=1, mx=1): return {"item":item,"chance":ch,"min":mn,"max":mx}
LIG_R = ["human","human","human","dwarf","gnome","elf"]
GAL_R = ["dwarf","dwarf","dwarf","gnome","human"]
ANT_R = ["human","human","elf","gnome","dwarf"]
MAR_R = ["elf","elf","human","human","halfelf","gnome"]

# ============================ LIGORT
loc("kaldorn","Kaldorn","capital","ligort","plains",3,0,["temple:pansus","temple:orillan","inn","smith","alchemist","market","stable","guild","notice","barracks"],
    [N("ladrigal",building="castle"),N("high_priest_pansus",building="temple"),N("inquisitor_marek",role="guard")],
    desc="Stolica Ligortu, w miejscu, gdzie Nawa i Ishana splatają się w jedną arterię. Według legend rosła tu niegdyś Złota Wierzba – boskie drzewo Pansusa.",races=["human","human","elf","gnome"],god="pansus",port=False)
loc("przylesie","Przylesie","village","ligort","forest",1,0,["inn","temple:pansus","smith","notice","herbalist"],[N("courier",building="inn"),N("soltys_przylesie",role="villager")],
    desc="Niewielka, lecz ruchliwa wieś na skraju lasu, na północny wschód od Hebanowych Moczarów. Leśnictwo, węglarstwo i karczma pełna podróżnych.",races=["human","human","elf","gnome"],god="pansus")
loc("marwen","Marwen","village","ligort","plains",1,0,["inn","smith","market","stable","notice"],[],desc="Duża wieś nad Nawą, na jednym z najważniejszych skrzyżowań dróg północnego Ligortu. Żyzne, wilgotne pola i młyny.",races=["human","human","elf"],god="pansus",port=False)
loc("ankandil","Ankandil","village","ligort","blue_hills",1,0,["inn","herbalist","market","notice","temple:pansus"],[N("beekeeper_pim",building="shop")],
    desc="Największa pszczelarska osada północnego Ligortu, u podnóża Modrych Wzgórz – kamienne ule w wapiennych szczelinach i słynny miód pitny Błękitnik.",races=["gnome","gnome","gnome","human"],god="pansus",plants=["modrzenica"])
loc("modre_wzgorza","Modre Wzgórza","wild","ligort","blue_hills",1,1,["camp"],monsters={"deer":2,"wolf":0.7,"boar":1.4},desc="Pas kwiecistych wzgórz, których zbocza wiosną toną w błękicie modrzenicy ligortańskiej.",plants=["modrzenica","szarzyca"])
loc("grassdren","Grassdren","village","ligort","stone_forest",0,1,["inn","smith","notice"],[N("druid_fenwick",role="druid")],desc="Surowa osada drwali głęboko w Kamiennych Ostępach, nad Farną. Ludzie tu wiedzą, gdzie kończą się menhiry.",races=["dwarf","gnome","human"],god="pansus")
loc("kamienne_ostepy","Kamienne Ostępy","wild","ligort","stone_forest",2,3,["menhirs","shrine:pansus"],bosses=["rowny_earth"],monsters={"skamielec":3,"drenir":1.5,"pokutnik":1,"wolf":0.5,"bear":0.4},
    dungeon=D("ostepy_cave","Jaskinia pod Menhirem","cave",2,{"skamielec":3,"drenir":1,"rock_snail":1,"cave_bat":1},boss="skamienialy_drwal",danger=3,treasure=[T("skamielec_crystal",1,2,3),T("tome_stone_skin",0.6),T("stone_tiara",0)]),
    desc="Las, który budzi niepokój i respekt. Poza obszarem wyznaczonym przez święte menhiry magia ziemi przemienia ludzi w Skamielce.",plants=["skalokorzen","zastojnica"])
loc("jondur","Jondur","town","ligort","mountains",1,1,["inn","smith","market","temple:orillan","notice","mine_ore"],[],desc="Górskie miasto krasnoludów przy źródłach Farny – wydobycie złota.",races=GAL_R,god="orillan",
    dungeon=D("jondur_mine","Złote sztolnie Jonduru","mine",3,{"cave_bat":1,"rock_snail":1,"morgras":2,"wargul":1},boss="morgras_chieftain",danger=3,treasure=[T("gold",1,60,140),T("morgras_sword",0.7)]))
loc("czarne_lustro","Czarne Lustro","wild","ligort","pine_forest",1,2,["lake"],monsters={"wolf":1.2,"bear":1.2,"boar":1,"deer":0.6},desc="Ciemne jezioro na granicy Wilczych Borów – jego tafla pochłania niemal całe światło.",plants=["czarna_szelma"])
loc("wilcze_bory","Wilcze Bory","wild","ligort","pine_forest",2,3,["camp"],bosses=["rowny_ice"],monsters={"wolf":3,"bear":1.5,"forest_troll":1,"boar":0.8},desc="Gęste bory u podnóża Gór Północnych. Watahy wilków i ślady leśnych krasnoludów.")
loc("blizniacze_skaly","Bliźniacze Skały","town","ligort","pine_forest",1,1,["inn","smith","market","stable","notice"],[],monsters={"wolf":2,"bear":1.5,"boar":1.2,"forest_troll":0.4,"woolly_rhino":0.4},desc="Ukryte miasto Leśnych Krasnoludów wykute we wnętrzu dwóch strzelistych skał w głębi Wilczych Borów.",races=["dwarf"],god="orillan",hidden=True)
loc("hondfell","Hondfell","village","ligort","hills",0,1,["inn","stable","notice"],[N("quartermaster_irmina",building="stable")],desc="Graniczna osada u wejścia na Mglistą Przełęcz.",races=LIG_R,god="pansus")
loc("hebanowe_moczary","Hebanowe Moczary","wild","ligort","ebony_swamp",2,3,["camp"],bosses=["rowny_water"],monsters={"torfun":3,"migotnik":2,"bog_leech":2,"wrzatnik":1,"krwiopij":1.5},
    desc="Rozległe bagna centralnego Ligortu – gęste mgły, czarna woda i gleba. Bagniarze wydobywają tu torf. I tu polują torfuny.",plants=["zastojnica","czarna_szelma"],npcs=[N("bagniarz_olek",role="hunter")])
loc("szepczace_rozlewisko","Szepczące Rozlewisko","wild","ligort","marsh",2,2,["camp"],monsters={"migotnik":2,"wrzatnik":2,"bog_leech":1,"krwiopij":1.5},desc="Delta Maury i Farny – mozaika jezior, trzcinowisk i okresowo zalewanych wysp.")
loc("zlota_przystan","Złota Przystań","port","ligort","coast",1,0,["inn","market","smith","notice","port","warehouse"],[N("faktor_brannoc",role="noble",race="dwarf"),N("pisarz_lorens",role="villager",race="human")],desc="Port u ujścia Farny – przeładunek złota z Jonduru, drewna i rud.",races=LIG_R,god="vinri",port=True)
loc("bezkresna_puszcza","Bezkresna Puszcza","wild","ligort","deep_forest",3,3,["camp","river"],monsters={"wolf":1.2,"bear":1.6,"forest_troll":1,"giant_spider":1.6,"lisciopior":0.6,"drenir":0.7,"bandit":0.7,"bandit_archer":0.3,"boar":0.6},
    dungeon=D("rowni_cave","Jaskinia Równych Żywiołom","cave",2,{"wraith":2,"skeleton":1.4,"skeleton_archer":0.6,"bies":1,"cave_bat":0.8},boss="rowny_fire",danger=4,treasure=[T("gold",1,80,160),T("lanar_fragment",0.25)],reqFlag="know_rowni_cave"),
    desc="Największy zwarty las Starego Kontynentu. Im dalej od ludzi, tym rzadsze są drogi.",plants=["zludokwiat","zastojnica","szarzyca"],bosses=["poacher","poacher","bandit_leader"])
loc("zielona_gran","Zielona Grań","village","ligort","deep_forest",1,1,["inn","shop","notice","temple:orillan"],[N("matron_aelira",role="noble",race="elf"),N("forester_liriel",building="inn")],desc="Osada leśnych elfów na skraju Bezkresnej Puszczy – łuki, strzały i skóry.",races=["elf"],god="orillan")
loc("walendorn","Walendorn","city","ligort","coast",2,0,["inn","smith","market","notice","port","temple:vinri","warehouse","stable"],[],desc="Jeden z najważniejszych portów Ligortu u ujścia Nawy do Zatoki Cichych Wód.",races=["dwarf","dwarf","human","gnome","elf"],god="vinri",port=True)
loc("vindil","Vindil","village","ligort","coast",0,0,["inn","notice","port"],[],desc="Osada rybacka u ujścia Yulsai – wędzenie i solenie ryb.",races=["elf","elf","human"],god="vinri",port=True)
loc("niltharen","Niltharen","port","ligort","coast",2,0,["inn","market","smith","notice","port","temple:vinri"],[],desc="Elfickie miasto portowe na zachodnim brzegu Zatoki Cichych Wód – nawigacja i handel drewnem.",races=["elf"],god="vinri",port=True)
loc("evankan","Evankan","village","ligort","plains",1,0,["inn","market","stable","notice"],[],desc="Duża wieś rolnicza – zboża i młyny na wschód od Kaldornu.",races=["human","gnome"],god="pansus")
loc("arkwell","Arkwell","village","ligort","plains",0,1,["inn","notice"],[],desc="Dolina Mgły – wieś spowita niemal nieustanną mgłą nad Ishaną.",races=["human"],god="pansus")
loc("jesionowy_dwor","Jesionowy Dwór","village","ligort","golden_forest",0,1,["inn"],[],desc="Podupadła osada przy leśnym trakcie – fundamenty i piwnice dawnego dworu lorda.",races=["human"],god="orillan",
    dungeon=D("jesion_cellar","Piwnice dawnego dworu","crypt",1,{"skeleton":1.4,"skeleton_archer":0.6,"cave_bat":1,"giant_spider":1},boss="bandit_leader",danger=2,treasure=[T("gold",1,30,80),T("steel_sword",0.4)]))
loc("atelborn","Atelborn","city","ligort","coast",2,0,["inn","smith","market","notice","port","temple:vinri","warehouse","guild"],[N("smuggler_ren",role="merchant",shop="smuggler")],desc="Największy port handlowy wschodniego Ligortu.",races=["human","human","elf","dwarf","gnome"],god="vinri",port=True)
loc("wrzosowe_wzgorza","Wrzosowe Wzgórza","wild","ligort","heath",1,2,["graves"],monsters={"wolf":1.2,"deer":1.6,"boar":0.8},desc="Wrzosowiska na zachodnim krańcu Ligortu.",hidden=True,plants=["zlamaniec"])
# ============================ GALITHIA
loc("durvan","Durvan","capital","galithia","mountains",3,0,["temple:vinri","temple:orillan","temple:tigarus","inn","smith","alchemist","market","stable","guild","notice","port","barracks"],
    [N("falham",building="castle"),N("archivist_thoren",building="guild"),N("harbor_master_gunnar",role="captain"),N("durvan_smith_bram",building="smith")],
    desc="Stolica Galithii założona przez Ostilgara – majestatyczne miasto krasnoludów nad Morzem Śródziemnym. Wciąż niezdobyte, główny ośrodek oporu przeciw sługom Kainera.",races=GAL_R,god="vinri",port=True)
loc("walenhall","Walenhall","port","galithia","coast",1,0,["inn","smith","market","notice","port","temple:vinri"],[N("courier",building="inn"),N("kasztelan_walenhall",role="noble",race="dwarf"),N("kucharka_bryn",role="villager",race="dwarf"),N("magazynier_osmund",role="villager",race="human")],
    desc="Port na skrajnym południu Galithii. Obsługa statków, rybołówstwo i coraz więcej uchodźców ze wschodu.",races=["dwarf","elf","human"],god="vinri",port=True)
loc("wiedzmie_torfowiska","Wiedźmie Torfowiska","wild","galithia","swamp",2,2,["camp","shrine:vinri"],monsters={"bog_leech":2,"migotnik":2,"torfun":1,"topielica":0.5,"wrzatnik":1,"krwiopij":1.5},
    npcs=[N("bagniarka_wiesna",role="herbalist",shop="herbalist")],desc="Mokradła, torfowiska i wrzosowiska południowej Galithii. Bagniarze zbierają tu zioła i sprzedają lekarstwa.",plants=["zlamaniec","noctus","zimnica"])
loc("las_ostatniej_piesni","Las Ostatniej Pieśni","wild","galithia","forest",2,4,["menhirs"],monsters={"drenir":2,"bies":1.5,"wraith":1,"skeleton":1,"ghoul":1,"nienazwany":1},
    dungeon=D("arenda_grove","Serce Lasu","cave",2,{"drenir":2,"bies":1,"wraith":1,"cave_bat":0.6},boss="corrupted_drenir",danger=4,treasure=[T("stone_tiara",1),T("pokutnik_resin",1,2,4)]),
    desc="Ponury las na terenach skażonych po otwarciu Wrót Wymiarów. Dawniej strzegła go druidka Arenda Szarokora.",plants=["zastojnica","noctus"])
loc("vanzir","Vanzir","town","galithia","plains",1,1,["inn","smith","notice","port","barracks"],[],desc="Ostatnie większe miasto przed spustoszonym wschodem – pełne żołnierzy i uchodźców.",races=GAL_R,god="vinri",port=True)
loc("lipowy_gaj","Lipowy Gaj","village","galithia","forest",0,2,["inn","notice","walls"],[],desc="Wieś nad Kalveth, otoczona świeżą palisadą. Noce są tu coraz dłuższe.",races=["human","dwarf"],god="orillan")
loc("wzgorza_sierot","Wzgórza Sierot","wild","galithia","heath",1,4,["graves"],monsters={"skeleton":2,"ghoul":1.5,"wraith":1,"bies":1,"pozeracz_dusz":0.25,"nienazwany":1,"zombie":1.5},desc="Wrzosowe wzgórza – ciche pole ofiarne na granicy spaczonych ziem.",plants=["zlamaniec"])
loc("slonogrod","Słonogród","ruin","galithia","corrupted",2,4,["graves","bones"],monsters={"skeleton":3,"ghoul":2,"plague_troll":0.6,"kainer_cultist":1,"rat":1.5,"bloodhound":1,"zombie":2},
    dungeon=D("slono_harbor","Zatopione doki Słonogrodu","crypt",2,{"skeleton":2.1,"skeleton_archer":0.9,"ghoul":2,"szronica":0.5},boss="plague_troll_boss",danger=4,treasure=[T("gold",1,100,200),T("szronica_heart",0.8),T("red_steel_shield",0.5)]),
    desc="Krasnoludzki port u ujścia Corkal – słynny z połowów i polowań na wieloryby. Upadł w 1033 roku III Ery.")
loc("gravefell","Gravefell","ruin","galithia","corrupted",1,5,["kainer_altar","bones"],monsters={"wraith":2,"skeleton":2,"kainer_cultist":2,"nienazwany":1,"pomiot_kainera":0.5,"rat":1,"bloodhound":1,"zombie":1.5},
    tower=D("gravefell_tower","Wieża Duchów","crypt",2,{"wraith":2,"skeleton":1.4,"skeleton_archer":0.6,"kainer_cultist":1},boss="lich",danger=5,treasure=[T("lich_orders",1),T("tome_frost_nova",0.5)],floorNames=["Archiwum", "Komnata licza"]),
    desc="Strażnica nad Rubieżami Umarłych – dziś siedziba sług Kainera.")
loc("rubieze_umarlych","Rubieże Umarłych","wild","galithia","corrupted",3,5,["kainer_altar","bones","graves"],monsters={"skeleton":3,"ghoul":2,"wraith":1.5,"plague_troll":1,"kainer_cultist":1.5,"pozeracz_dusz":0.25,"pomiot_kainera":0.5,"bloodhound":1,"zombie":2},desc="Spustoszony wschód Galithii – martwa ziemia, po której chodzą umarli.")
loc("wrota_wymiarow","Wrota Wymiarów","special","galithia","corrupted",2,6,["kainer_altar","bones"],monsters={"skeleton":3,"wraith":2,"ghoul":2,"plague_troll":1,"pomiot_kainera":1,"zombie":1},
    dungeon=D("wrota_halls","U stóp Wrót","crypt",3,{"skeleton":2.1,"skeleton_archer":0.9,"wraith":2,"ghoul":2,"plague_troll":1,"lich":0.5},boss="lich_lord",danger=6,bossScript="dialogue:dlg_gates"),
    desc="Monumentalne kamienne przejście stworzone przez bogów w czasie Wojny Smoków. W 989 roku III Ery otwarto je ponownie – i wpływ Kainera wrócił na świat.",hidden=True,reqFlag="know_gates")
loc("gory_polnocne","Góry Północne","wild","galithia","mountains",2,3,[],monsters={"woolly_rhino":1.2,"mammoth":1,"drimhar_warrior":1,"mammoth_rider":0.35,"mountain_troll":0.6,"bear":0.8,"wolf":0.5},desc="Rozległe pasmo na granicy Ligortu i Galithii pod Białym Tronem. Niżej ciemne bory świerkowe, wyżej śnieg, nosorożce włochate i obozy klanów Drimharów, które wypasają tu mamuty.",plants=["zimnica","skalokorzen_surface","resin_pine"])
loc("mglista_przelecz","Mglista Przełęcz","pass","galithia","mountains",1,2,["road"],monsters={"wolf":1.2,"mountain_troll":0.6,"rogodziob":0.3,"woolly_rhino":0.5,"bear":0.4},desc="Najważniejsze przejście przez Góry Północne między Ligortem a Galithią. Gęsta mgła niemal nie ustępuje.")
loc("zelazny_fort","Żelazny Fort","fort","galithia","mountains",1,1,["inn","smith","barracks","notice"],[],desc="Potężna twierdza graniczna w środkowej części Mglistej Przełęczy.",races=["dwarf","dwarf","human"],god="orillan")
loc("kazallach","Kazallach","wild","galithia","volcanic",2,3,["mine_ore"],monsters={"czerwiec_swarm":2,"rock_snail":1,"morgras":1.5,"wargul":1,"magma_golem":0.5,"morgras_rider":0.35},rare={"red_dragon":0.12},
    dungeon=D("kazallach_mine","Wnętrze Żelaznego Wulkanu","volcano",3,{"czerwiec_swarm":2,"morgras":2,"wargul":1.5,"cave_bat":0.8},boss="morgras_chieftain",danger=4,treasure=[T("red_ore",1,3,6),T("red_steel_ingot",0.6,1,2)]),
    desc="Żelazny Wulkan na północ od Durvanu – źródło rudy Czerwonej Stali. Czerwce w szczelinach wskazują najbogatsze żyły.")
loc("grody_drimharow","Grody Drimharów","village","galithia","tundra",1,2,["inn","notice","stable"],[N("skadra",role="noble",race="drimhar")],races=["drimhar"],monsters={"mammoth":1,"woolly_rhino":1},desc="Twierdze z lodu, kości i kamienia na północnych krańcach – klany olbrzymów.",hidden=True)
loc("tessedorn","Tessedorn","town","galithia","tundra",1,1,["inn","smith","shop","barracks","notice","walls"],
    [N("watch_captain_dagna",building="barracks"),N("innkeeper_mira",building="inn")],
    monsters={"wolf":0.6,"woolly_rhino":0.35,"mammoth":0.25},races=["dwarf","dwarf","dwarf","human"],god="orillan",
    desc="Małe miasto na mroźnej północy Galithii, na północnym brzegu Estry przy ujściu Myrreny. Wokół kamiennych domów stoi palisada. Mieszkają tu głównie krasnoludy i garstka ludzi, a straż wypatruje najeźdźców z pobliskich Grodów Drimharów.")
# ============================ ANT-RYIAN
loc("elonhall","Elonhall","capital","antryian","plains",3,0,["temple:orillan","temple:vinri","inn","smith","alchemist","market","stable","guild","notice","barracks"],
    [N("eldric",building="castle"),N("magistra_ilse",building="guild"),N("priest_uspienie",building="temple",god="orillan")],
    desc="Stolica Ant-Ryianu nad Valorą, siedziba Rady Złotych Pierścieni i Wysokiej Akademii. Okupowana przez Murahinów aż do Powstania Czarnej Gwiazdy.",races=["human","dwarf","gnome","elf"],god="orillan",
    dungeon=D("elonhall_crypts","Krypty Uśpionych","crypt",2,{"skeleton":1.4,"skeleton_archer":0.6,"kainer_cultist":2,"ghoul":1},boss="cult_leader",danger=3,treasure=[T("gold",1,80,150),T("tome_ice_shard",0.6)],reqFlag="crypt_open"))
loc("graven","Graven","city","antryian","savanna",2,0,["inn","smith","market","notice","port","temple:vinri","stable"],[N("starszy_orvald",role="villager",building="temple")],desc="Miasto Valoran w delcie Valory – handel rzeczny i morski.",races=["human"],god="vinri",port=True)
loc("cienista_skala","Cienista Skała","town","antryian","savanna",1,1,["inn","smith","market","stable","notice","temple:buaan"],[N("courier",building="inn"),N("abbot_milczacy",role="priest",god="buaan",building="temple"),N("strazniczka_aldis",role="villager",race="human")],
    dungeon=D("cistern_drains","Lanaryjskie kanały","ruins",1,{"goblin":3,"rat":2,"goblin_archer":1,"cave_bat":1},danger=1,treasure=[T("water",1,2,4),T("goblin_trinket",0.7,1,2)],entrance="story",statue="lanar_statue"),
    desc="Miasto karawan na Spękanych Równinach. Na szczycie skały stoi lanaryjski Klasztor Milczącego Gromu.",monsters={"kurhaniec":2,"orox":1},races=["human","human","elf"],god="buaan",warmClimate=True)
loc("spekane_rowniny","Spękane Równiny","wild","antryian","savanna",2,2,["camp"],monsters={"kurhaniec":2,"goblin":2,"krwawe_piora_rider":1,"orox":1,"goblin_shaman":0.6},desc="Sawanna ze skalnymi ostrogami na północny zachód od Barin-Amal.",warmClimate=True)
loc("wzgorza_kurhanow","Wzgórza Kurhanów","wild","antryian","savanna",1,3,["graves"],bosses=["mykari_host"],monsters={"wraith":1,"skeleton":1.5,"kurhaniec":1},desc="Święta nekropolia Valoran.",plants=["zlamaniec"],warmClimate=True)
loc("krwawe_piora","Obóz Krwawych Piór","camp","antryian","savanna",1,3,[],monsters={"goblin":3,"krwawe_piora_rider":2,"goblin_archer":1.5,"goblin_shaman":1},bosses=["kurrak"],desc="Goblińskie plemię, jedyne, które ujeżdża kurhańce. Ich szamani palą step i noszą czaszki z cudzych grobów.",hidden=True,warmClimate=True)
loc("brama_wisielcow","Brama Wisielców","wild","antryian","savanna",1,3,["bones","road"],monsters={"goblin":2,"krwawe_piora_rider":1,"kurhaniec":1,"goblin_shaman":0.5},desc="Naturalny kamienny łuk na szlaku z Cienistej Skały do Kazalfell, na pograniczu ziem Krwawych Piór.",warmClimate=True)
loc("martwe_kotliny","Martwe Kotliny","ruin","antryian","desert",2,4,["bones"],monsters={"piaskun":2,"giant_scorpion":2,"kurhaniec":1},
    dungeon=D("kotliny_vault","Podpiaskowe miasto Lanarów","lanar",3,{"lanar_guardian":2,"piaskun":1.5,"giant_scorpion":1,"wraith":0.5},boss="lanar_colossus",danger=4,treasure=[T("lanar_star_map",1),T("lanar_fragment"),T("lanar_staff",0.4)]),
    desc="Miejsce dawnego miasta Lanarów zniszczonego w Wojnie Smoków. Piaskuny zdradzają, że pod wydmami kryją się ruiny.",warmClimate=True)
loc("ashdath","Ashdath","town","antryian","desert",1,1,["inn","market","notice","temple:buaan"],[N("ashdath_elder",role="noble",race="elf")],desc="Miasto-oaza Pustynnych Elfów na wschodzie Barin-Amal – ochrona karawan i handel.",races=["elf"],god="buaan",warmClimate=True)
loc("barin_amal","Pustynia Barin-Amal","wild","antryian","desert",3,4,["bones"],monsters={"piaskun":2,"giant_scorpion":2,"kurhaniec":1.5,"tarczogrzbiet":1,"scorpion_rider":0.2},desc="Gorejące Morze. Według niepewnych źródeł pod jej piaskami pogrzebano Twierdzę Arthal.",warmClimate=True)
loc("dolina_kosci","Dolina Kości","wild","antryian","bone_valley",2,4,["dragon_bones"],monsters={"piaskun":1,"kurhaniec":1.5,"wraith":1,"skeleton":1},
    dungeon=D("drakdorn","Ruiny Drakdornu","lanar",2,{"lanar_guardian":2,"wraith":1.5,"skeleton":0.7,"skeleton_archer":0.3},boss="lanar_colossus",danger=5,treasure=[T("lanar_fragment"),T("lanar_robe",0.3),T("gold",1,100,250)]),
    desc="Nekropolia smoków – miejsce największej bitwy Wojny Smoków. Tu leżał Drakdorn, stolica Lanarów.",warmClimate=True)
loc("veymark","Veymark","town","antryian","savanna",0,1,["inn","smith","notice","barracks"],[],
    dungeon=D("veymark_tunnels","Kanały pod Veymarkiem","ruins",1,{"rat":4,"mykari_host":1.5,"cave_bat":1},danger=1,entrance="story"),
    desc="Miasto-forteca wokół kamiennego mostu na ważnym trakcie.",races=["human","gnome"],god="buaan",warmClimate=True)
loc("winna_przystan","Winna Przystań","port","antryian","savanna",0,0,["inn","market","port","notice"],[],desc="Port Kazalfell – wina z Winnych Stopni płyną stąd w świat.",races=["human","gnome"],god="vinri",port=True,warmClimate=True)
loc("kazalfell","Kazalfell","city","antryian","volcanic",2,0,["inn","smith","alchemist","market","notice","guild","temple:buaan","warehouse"],
    [N("vexra",building="guild"),N("born",building="smith"),N("filipus",building="shop"),N("thorgar",role="noble",race="dwarf")],
    desc="Surowe miasto-twierdza u podnóża Trzech Gardeł – obsydian, bazalt, rudy i proch. Rządzi nim Rada Siedmiu Pieczęci, a Gildia Alchemików budzi postrach.",races=["gnome","gnome","human","dwarf"],god="buaan",warmClimate=True)
loc("wieze_pansusa","Wieże Pansusa","wild","antryian","volcanic",1,2,["shrine:pansus"],monsters={"rock_snail":1,"czerwiec_swarm":1,"giant_scorpion":1,"magma_golem":0.5},desc="Strzeliste powulkaniczne iglice skalne przy Trzech Gardłach.",warmClimate=True)
loc("trzy_gardla","Trzy Gardła","wild","antryian","volcanic",2,4,[],monsters={"czerwiec_swarm":2,"morgras":2,"wargul":1,"magma_golem":0.5,"morgras_rider":0.5},
    dungeon=D("gardla_depths","Głębie Trzech Gardeł","volcano",2,{"morgras":2,"wargul":1.5,"czerwiec_swarm":1,"cave_bat":0.8},boss="morgras_chieftain",danger=4,treasure=[T("obsidian_shard",1,3,6),T("morgras_sword",0.8)]),
    desc="Okresowo aktywny wulkan z trzema kraterami. W głębi – tunele Morgrasów.",warmClimate=True)
loc("warsztat_prochmistrza","Warsztat pod Trzema Gardłami","wild","antryian","volcanic",1,0,
    desc="Między kamiennymi przegrodami pachnie siarką i olejem do broni. Wzdłuż ściany biegną przewody odciągające opary ze stołów.",
    hidden=True,reqFlag="powder_workshop_found",onEnter="quest:sq_last_powdermaster",warmClimate=True,worldParent="trzy_gardla")
# część 80: sztolnia nad warsztatem – korytarz rusznic, brama-zamek i destylarnia (MapGen.GeneratePowderGallery)
loc("sztolnia_prochmistrza","Sztolnia Prochmistrza","wild","antryian","volcanic",1,3,
    desc="Wąska sztolnia wykuta w bazalcie. Z wnęk w ścianach wystają osmolone lufy, a w powietrzu wisi zapach prochu i rozgrzanego mosiądzu.",
    hidden=True,reqFlag="powder_workshop_found",onEnter="quest:sq_last_powdermaster",warmClimate=True,worldParent="trzy_gardla")
loc("bastion_sepow","Bastion Sępów","camp","antryian","desert",2,4,[],monsters={"goblin":3,"goblin_archer":2,"krwawe_piora_rider":1,"goblin_shaman":1},
    dungeon=D("bastion_dungeon","Lochy Bastionu","ruins",1,{"goblin":3,"goblin_archer":1,"goblin_shaman":0.7},boss="goblin_warlord",danger=3,treasure=[T("born_stone",1),T("gold",1,60,140)]),
    tower=D("bastion_tower","Wieża Wielkiego Sępa","ruins",3,{"goblin":3,"goblin_archer":2,"goblin_shaman":0.7},boss="great_vulture",danger=3,floorNames=["Dawne koszary", "Posterunek", "Gniazdo Wielkiego Sępa"],openRoof=True),
    desc="Dawna elficka twierdza, dziś gniazdo goblinów – łupiestwo i niewolnictwo.",warmClimate=True)
loc("szary_jezyk","Szary Język","wild","antryian","coast",1,2,["bones"],monsters={"bandit":1.4,"bandit_archer":0.6,"wild_dog":1,"szronica":1},desc="Półwysep, na którym na początku II Ery wylądował Hrothmir Szary Język na Białej Arce.",port=True,warmClimate=True)
loc("wyspy_przekletych","Wyspy Przeklętych","wild","antryian","coast",1,4,["graves"],monsters={"wraith":1,"skeleton":1.5,"ghoul":1,"nienazwany":0.8,"zombie":1,"rat":1},desc="Najdalej wysunięty na południe archipelag – odludny i zdradliwy.",hidden=True,port=True,warmClimate=True)
loc("czarny_brod","Czarny Bród","town","antryian","plains",1,1,["inn","smith","notice","barracks","port"],[],desc="Ufortyfikowane miasto nad Atherą – handel rzeczny pod nadzorem garnizonu.",races=["human","elf"],god="orillan",port=True)
loc("aethren","Aethren","town","antryian","mountains",2,1,["inn","market","notice","temple:buaan","temple:orillan"],[N("bormfar",building="inn")],desc="Brama Niebios – elfickie miasto wysoko w Wichrowych Grzbietach, nad Atherą.",races=["elf"],god="buaan")
loc("wichrowe_grzbiety","Wichrowe Grzbiety","wild","antryian","mountains",2,5,[],monsters={"rogodziob":1.5,"mountain_troll":1,"wolf":0.6,"wywerna":0.9},rare={"wild_blue_dragon":0.22},
    dungeon=D("dragon_lair","Leże w Wichrowych Grzbietach","ice",3,{"rogodziob":1,"ice_wraith":1,"mountain_troll":1,"cave_bat":0.8},boss="blue_dragon",danger=6,reqFlag="know_lair",bossScript="dialogue:dlg_dragon"),
    desc="Góry nieustających wiatrów i burz. Tutaj Bormfar Szalony spotkał smoka – i przeżył.",hidden=True)
loc("tharwern","Tharwern","town","antryian","jungle",1,1,["inn","smith","market","notice"],[],desc="Elfickie miasto nad Kentrą, na styku Smoczych Lasów i Orlich Gór – żelazo i srebro.",races=["elf","gnome"],god="buaan")
loc("korytarz_bogow","Korytarz Bogów","pass","antryian","eagle_mountains",1,3,["road"],monsters={"hasai":1.5,"rogodziob":0.6,"murahin":1,"murahin_shaman":0.4},desc="Jedyne dogodne przejście przez Orle Góry – naturalny korytarz między stromymi ścianami.")
loc("orle_gory","Orle Góry","wild","antryian","eagle_mountains",2,4,[],bosses=["mountain_troll"],monsters={"hasai":2,"mountain_troll":1,"rogodziob":1},rare={"white_dragon":0.12},desc="Najwyższe pasmo kontynentu. Pod nimi – według morgrasów – mieszka Biała Pani.")
loc("skrzydlata_twierdza","Skrzydlata Twierdza","ruin","antryian","eagle_mountains",1,5,["bones"],monsters={"hasai":2,"ice_wraith":1},
    dungeon=D("winged_fortress","Lodowe hale Lanarów","ice",3,{"ice_wraith":2,"hasai":1.5,"giant_spider":1.5,"lanar_guardian":1,"cave_bat":0.6},boss="biala_pani",danger=5,treasure=[T("lodowy_kat",1),T("lanar_eye",1),T("lanar_fragment")],bossScript="dialogue:dlg_white_lady"),
    desc="Pogrzebana pod lodem twierdza Lanarów pod Strzelistym Wierchem – siedziba Zakonu Tchnienia Orillana.",hidden=True,reqFlag="know_fortress")
loc("plemiona_murahinow","Plemiona Murahinów","camp","antryian","steppe",1,4,[],monsters={"murahin":3,"spider_rider":1.5,"scorpion_rider":1,"murahin_shaman":1,"giant_spider":0.6},desc="Jurty barbarzyńców Wielkiego Stepu u podnóża Orlich Gór. Między nimi stoją klatki z pająkami, które szamani karmią i wprawiają w szał wywarami.",hidden=True)
loc("plaskowyz_cieni","Płaskowyż Cieni","wild","antryian","highlands",2,3,[],monsters={"wolf":1.2,"giant_spider":1.1,"rogodziob":0.6,"murahin":0.4},desc="Chłodna kraina po wschodniej stronie Orlich Gór – góry zasłaniają tu słońce przez większość dnia.")
loc("zlota_knieja","Złota Knieja","wild","ligort","golden_forest",2,2,["willow_stump","camp"],bosses=["rowny_air"],monsters={"deer":2.2,"boar":2.2,"wolf":0.8,"lisciopior":0.8,"bandit":0.7,"bandit_archer":0.3,"poacher":0.3},desc="Las, którego liście nawet poza jesienią mienią się złotem i bursztynem.",plants=["szarzyca","zludokwiat"])
loc("argent","Argent","city","ligort","mountains",2,0,["inn","smith","market","notice","guild","alchemist","temple:pansus"],[],desc="Wiszące miasto Krasnoludów ze Szczeliny w Przełomie Gniewu – Czerwona Stal, solaryt i lustra.",races=["dwarf","dwarf","gnome"],god="pansus")
# ============================ MARDANIA
loc("kentrahs","Kentrahs","capital","mardania","plains",3,0,["temple:tigarus","temple:buaan","inn","smith","alchemist","market","stable","guild","notice","port","barracks"],
    [N("keldaros",building="castle"),N("lenna",building="castle"),N("high_priest_tigarus",building="temple",god="tigarus")],
    desc="Stolica Mardanii nad rzeką Kentrą („nadzieja”) – założona przez Etherlina. Łuk Etherlina łączy Dzielnicę Portową z Rzemieślniczą.",races=["elf","elf","human","halfelf"],god="tigarus",port=True)
loc("granndil","Granndil","village","mardania","jungle",1,1,["inn","smith","notice","herbalist","temple:tigarus"],[N("courier",building="inn"),N("granndil_headman",role="villager")],
    desc="Granica-wieś na skraju Smoczych Lasów, nad dziką Tessel. Rolnictwo i handel.",races=["human","elf"],god="tigarus")
loc("smocze_lasy","Smocze Lasy","wild","mardania","jungle",3,3,["camp"],monsters={"zmijorosl":1.5,"giant_spider":1.5,"peszak":0.4,"blyskolot":1,"forest_troll":0.6,"bandit":0.4,"bandit_archer":0.2,"poacher":0.25,"wywerna":0.6},rare={"green_dragon":0.22},desc="Tropikalne lasy na granicy Ant-Ryianu i Mardanii – ojczyzna elfów Etherlina i terytorium Łowców Smoków.",plants=["zludokwiat"])
loc("amalren","Amalren","port","mardania","coast",2,0,["inn","smith","market","notice","port","temple:vinri","barracks"],[N("bounty_hunter_edren",building="dock")],desc="Największy port Mardanii – flota wojenna i handel morski.",races=MAR_R,god="vinri",port=True)
loc("wzgorza_uciekinierow","Wzgórza Uciekinierów","village","mardania","hills",0,1,["inn","notice","stable"],[],desc="Dawny teren ucieczek Mardanów – dziś rolnicze zaplecze kraju.",races=["human","human","halfelf"],god="tigarus")
loc("xulvan","Xulvan","port","mardania","coast",2,0,["inn","smith","market","notice","port","alchemist"],[N("kamieniarz_hadrek",role="villager",race="human"),N("pilot_ewald",role="villager",race="human")],desc="Port wschodniej Mardanii u ujścia Kentry nad Błękitną Zatoką.",races=["gnome","human","elf"],god="vinri",port=True)
loc("pola_popielne","Pola Popielne","wild","mardania","ashfields",1,3,["battlefield"],monsters={"bies":2,"skeleton":1,"wild_dog":1,"bandit":0.7,"bandit_archer":0.3},desc="Pole dawnych bitew elfów z Mardanami, wypalone magią ognia. Wielu podróżnych wciąż je omija.",plants=["zlamaniec"])
loc("placzacy_las","Płaczący Las","wild","mardania","rainforest",2,2,[],monsters={"peszak":0.6,"giant_spider":1.3,"zmijorosl":1.3,"blyskolot":1.5},bosses=["thought_thief"],desc="Wilgotny las na wschodnim krańcu Mardanii, gdzie deszcz niemal nie ustaje.",plants=["noctus"])
loc("wietrzne_pustkowia","Wietrzne Pustkowia","wild","mardania","steppe",2,2,[],monsters={"kurhaniec":1,"wild_dog":2,"bandit":0.7,"bandit_archer":0.3,"orox":1},desc="Suchy obszar na północnym wschodzie Mardanii.")
loc("gory_wschodnie","Góry Wschodnie","wild","mardania","mountains",1,3,[],monsters={"rogodziob":1.2,"mountain_troll":1,"wolf":0.6,"wywerna":0.5},desc="Niewielkie, skaliste pasmo na końcu Półwyspu Mardańskiego.")
loc("wyspa_thadwen","Wyspa Thadwen","village","mardania","coast",1,1,["inn","market","alchemist","port","notice"],[N("kanalarka_pippa",role="villager",race="gnome")],monsters={"tarczogrzbiet":2},desc="Słoneczna Wyspa – autonomiczna enklawa gnomów. Żyją tu złociste tarczogrzbiety.",races=["gnome"],god="tigarus",port=True)
# Pojedyncze stanowiska, aktywne nocą. Para wartości to szansa zwykłej nocy i w pełnię.
MOON_SPAWNS = {
    "czarne_lustro": {"topielica": (0.35, 0.90)},
    "szepczace_rozlewisko": {"topielica": (0.30, 0.80)},
    "wiedzmie_torfowiska": {"topielica": (0.26, 0.70)},
    "hebanowe_moczary": {"topielica": (0.20, 0.55)},
    "pola_popielne": {"bies": (0.35, 0.85)},
    "wrzosowe_wzgorza": {"bies": (0.15, 0.50)},
    "las_ostatniej_piesni": {"bies": (0.15, 0.50)},
    "wzgorza_sierot": {"bies": (0.15, 0.50), "pozeracz_dusz": (0.08, 0.30)},
    "rubieze_umarlych": {"pozeracz_dusz": (0.08, 0.30)},
}
# Część 66: Pożeracz Dusz także w dzikich, pustych krainach – w zwykłą noc ok. 5%, w pełnię ok. 20%.
for _loc, _chance in (("wichrowe_grzbiety", (0.05, 0.22)), ("smocze_lasy", (0.05, 0.22)), ("bezkresna_puszcza", (0.05, 0.20)), ("las_ostatniej_piesni", (0.06, 0.25))):
    MOON_SPAWNS.setdefault(_loc, {})["pozeracz_dusz"] = _chance
# Złodziej Myśli: po pokonaniu osobnika z zadania jeden wspólny los na noc, bez premii za pełnię.
for _loc, _chance in (("placzacy_las", 0.08), ("bezkresna_puszcza", 0.04), ("las_ostatniej_piesni", 0.04), ("wilcze_bory", 0.04)):
    MOON_SPAWNS.setdefault(_loc, {})["thought_thief"] = (_chance, _chance)
for location in L:
    if location["id"] in MOON_SPAWNS:
        location["moonSpawns"] = {
            monster: {"chance": ordinary, "fullMoonChance": full}
            for monster, (ordinary, full) in MOON_SPAWNS[location["id"]].items()
        }

# Opcjonalne ślady są dokładane po generowaniu mapy.
STORY_OBJECTS = {
    "grassdren": [(0,"Kubek przy kuźni","wojslaw_family")],
    "kamienne_ostepy": [(-1,"Trzonek siekiery","wojslaw_clue"),(0,"Ślad Równego Żywiołom: ziemia","rowny_earth")],
    "bastion_sepow": [(-1,"Rejestr karawany","born_manifest")],
    "wzgorza_kurhanow": [(0,"Rozkopany kurhan","kurrak_barrow")],
    "krwawe_piora": [(0,"Stelaż z czaszkami","kurrak_skulls")],
    "wiedzmie_torfowiska": [(0,"Sznur u brzegu","wiesna_rope")],
    "slonogrod": [(-1,"Księga załóg","slonogrod_manifest")],
    "elonhall": [(-1,"Sarkofag ze śladem pęknięcia","uspieni_sarcophagus")],
    "bezkresna_puszcza": [(0,"Ukryte klatki kłusowników","poacher_camp"),(-1,"Słowa Równego Żywiołom: ogień","rowny_fire")],
    "las_ostatniej_piesni": [(-1,"Obręcz między korzeniami","arenda_tiara")],
    "czarny_brod": [(0,"Drogowskaz: stary bród","ford_tracks")],
    "czarne_lustro": [(0,"Ścieżka do obozu rozbójników","camp_path")],
    "lipowy_gaj": [(0,"Wieści spod palisady","galithia_followup")],
    "walenhall": [(0,"Wieści z nabrzeża","galithia_followup"),(0,"Księga wyładunków","flour_ledger"),(0,"Skrzynia Osmunda","flour_shed")],
    "cienista_skala": [(0,"Kratka starego kanału","cistern_grate")],
    "pola_popielne": [(0,"Kopiec z mardańskimi tarczami","names_mardan"),(0,"Spalony sztandar elfów","names_elf")],
    "placzacy_las": [(0,"Gniazdo Pamięciożercy","names_nest")],
    "wyspa_thadwen": [(0,"Zastawki kaskady","cascade_middle")],
    "szepczace_rozlewisko": [(0,"Skrzynia w trzcinach","seal_crate"),(0,"Ognisko przemytników","seal_camp")],
    "zlota_przystan": [(0,"Rejestr nabrzeża","seal_registry")],
    "amalren": [(0,"Rejestr odpraw","bounty_register")],
    "mglista_przelecz": [(0,"Opuszczona strażnica","pass_watchtower")],
    "trzy_gardla": [(0,"Wejście do warsztatu","powder_workshop")],
    "zelazny_fort": [(0,"Lampy sygnałowe","fort_lamps")],
    "korytarz_bogow": [(0,"Orzeł wykuty w skale","cliff_eagle")],
    "plaskowyz_cieni": [(0,"Żelazny hak nad klifem","cliff_hook")],
    "wilcze_bory": [(0,"Ślad Równego Żywiołom: lód","rowny_ice")],
    "hebanowe_moczary": [(0,"Ślad Równego Żywiołom: woda","rowny_water")],
    "zlota_knieja": [(0,"Ślad Równego Żywiołom: powietrze","rowny_air")],
    # „Krwawa żyła” (Bram Miedzionity): księga sztygara na pierwszym poziomie Wnętrza Żelaznego Wulkanu, żyła przy wodzu Morgrasów na dnie
    "kazallach": [(1,"Księga zmian sztygara","red_vein_log"),(-1,"Krwawa żyła","red_vein")]
}
STORY_LANDMARKS = {"wojslaw_family": "smith", "galithia_followup": "notice", "flour_ledger": "dock", "flour_shed": "home:Dom Osmunda", "cascade_middle": "cascade", "seal_registry": "dock", "pass_watchtower": "pass_watchtower", "fort_lamps": "plaza", "cistern_grate": "cistern", "ford_tracks": "ford"}
STORY_LANDMARKS["bounty_register"] = "dock"
STORY_LANDMARKS["powder_workshop"] = "quarter:nw"   # Iskra: dym między skałami na północnym zachodzie
# miejsca rozrzucane po mapie (MapGen.ScatterStorySpot): przy drodze wychodzącej z lokacji, pod skalną ścianą, przy wschodnim skraju
STORY_LANDMARKS["camp_path"] = "edge_trail"
STORY_LANDMARKS["cliff_eagle"] = "cliff"
STORY_LANDMARKS["cliff_hook"] = "edge:e"   # orzeł: „trzy kopczyki i strzałka na wschód … hak w klifie”
STORY_LANDMARKS["seal_crate"] = "reeds"
# podpis na mapie dopiero po wskazówce (albo gdy postać zobaczy obiekt) – miejsca publiczne podpisane od razu
STORY_LABEL_IF = {
    "flour_shed": "flag:flour_osmund_talked|flag:flour_shed_known",
    "cistern_grate": "queststarted:sq_cistern",
    "names_mardan": "queststarted:sq_names", "names_elf": "queststarted:sq_names", "names_nest": "queststarted:sq_names",
    "seal_crate": "queststarted:sq_seal", "seal_camp": "flag:seal_clue_boat",
    "bounty_register": "quest:sq_head_price=verify|quest:sq_head_price=report_truth",
    "pass_watchtower": "flag:lamp_code",
    "powder_workshop": "flag:powder_workshop_found",
    "cliff_eagle": "flag:cliff_lead|flag:cliff_hint", "cliff_hook": "flag:cliff_hint",
}
# obiekty dodane do istniejących map po fakcie – stawiane na końcu, żeby pułapki, żyły i dawne obiekty zachowały miejsca i identyfikatory
STORY_LATE = {"powder_workshop", "red_vein_log", "red_vein"}
STORY_ENTRANCES = {"cistern_grate"}   # obiekt prowadzi do podziemi lokacji (Lanaryjskie kanały pod Cienistą Skałą)
STORY_MONSTERS = {
    "poacher_camp": "poacher", "wiesna_rope": "topielica", "kurrak_skulls": "kurrak",
    "rowny_earth": "rowny_earth", "rowny_ice": "rowny_ice",
    "rowny_water": "rowny_water", "rowny_air": "rowny_air",
    "names_mardan": "skeleton", "names_elf": "bies", "names_nest": "thought_thief", "seal_camp": "wrzatnik", "cliff_hook": "giant_spider",
}
STORY_SPRITES = {
    "wojslaw_family": "forge_mug", "wojslaw_clue": "notched_axe_handle", "wiesna_rope": "wiesna_rope",
    "poacher_camp": "poacher_cages", "arenda_tiara": "tiara_roots", "uspieni_sarcophagus": "frosted_sarcophagus",
    "rowny_earth": "exile_shield", "rowny_fire": "exile_fire_inscription", "rowny_ice": "exile_helmet",
    "rowny_water": "exile_water_inscription", "rowny_air": "exile_pennant",
    "galithia_followup": "notice_board", "born_manifest": "lectern", "slonogrod_manifest": "crew_manifest",
    "kurrak_barrow": "barrow_dug", "kurrak_skulls": "skull_rack",
    "ford_tracks": "sign_generic", "camp_path": "marked_camp_trail", "cascade_middle": "sluice_jam",
    "flour_ledger": "lectern", "flour_shed": "trunk", "cistern_grate": "drain_grate", "names_mardan": "shield_cairn", "names_elf": "banner_scorched",
    "names_nest": "memory_nest", "seal_crate": "chest", "seal_camp": "smuggler_camp", "seal_registry": "lectern", "bounty_register": "lectern", "pass_watchtower": "pass_watchtower",
    "fort_lamps": "fort_signal_lamps", "cliff_eagle": "cliff_eagle", "cliff_hook": "cliff_hook", "powder_workshop": "powder_workshop_door",
    "red_vein_log": "crew_manifest", "red_vein": "blood_vein",
}
for location in L:
    if location["id"] in STORY_OBJECTS:
        location["storyObjects"] = [
            clean({"depth":depth,"name":name,"dialogue":"dlg_"+dialogue,
                   "landmark":STORY_LANDMARKS.get(dialogue),"monster":STORY_MONSTERS.get(dialogue),
                   "sprite":STORY_SPRITES[dialogue],"labelIf":STORY_LABEL_IF.get(dialogue),"entrance":dialogue in STORY_ENTRANCES or None,
                   "late":dialogue in STORY_LATE or None})
            for depth,name,dialogue in STORY_OBJECTS[location["id"]]]

for location in L:
    if location["id"] == "veymark":
        location["storyObjects"] = [
            {"depth":0, "name":"Kratka starej cysterny", "dialogue":"dlg_veymark_cistern",
             "landmark":"well", "sprite":"drain_grate", "entrance":True, "late":True}
        ]

# ============================ DOMY NA SPRZEDAŻ
# Cena = baza poziomu osady × królestwo (Galithia tanieje przez wojnę, za mury Ant-Ryianu się dopłaca); wyposażenie × poziom osady × lokalne rzemiosło.
# W grze cena maleje lub rośnie jeszcze z reputacją w królestwie (Game.HousePrice, RepPriceFactor).
HOUSE_TIER = {"village": (1800, 10, 0.9), "town": (2800, 15, 1.0), "city": (3600, 15, 1.0), "capital": (6000, 25, 1.25)}
HOUSE_KINGDOM = {"ligort": 1.0, "galithia": 0.75, "antryian": 1.1, "mardania": 1.0}
FURNITURE = {"chest": 120, "chest2": 240, "fireplace": 300, "alchemy": 450, "anvil": 600}
HOUSE_OWNED = {   # opis na tabliczce po kupnie
    "kaldorn": "Wąska kamienica przy Placu Pamięci – teraz twoja. Na parapecie suszą się zioła, a gwar straganów przestał przeszkadzać.",
    "walendorn": "Dom po kupcu zbożowym pachnie już tobą, nie zbożem. Do przystani wciąż masz kilka kroków.",
    "przylesie": "Chata na skraju wsi ma załatany dach i nowy skobel w drzwiach. Myszy wyprowadziły się do sąsiadów.",
    "durvan": "Twój dom pod murami. Mury miasta osłaniają go od wiatru, a w środku jest chłód i cisza, nawet gdy pod bramą trwa walka.",
    "walenhall": "Okiennice zdjęte, w oknach znowu jest światło. Sąsiedzi znad wody przestali mówić o tym domu „opuszczony”.",
    "lipowy_gaj": "Zagroda przy palisadzie ma nowy rygiel i pełną beczkę wody. Strażnicy machają ci z palisady, kiedy przechodzą.",
    "elonhall": "Własny dach nad głową w stolicy Ant-Ryianu. Po długiej wyprawie masz gdzie odpocząć.",
    "kazalfell": "Gnomia kamienica, kilka przecznic od Gildii Alchemików – komin dymi już twoim dymem, choć kolory wciąż zmienia sam.",
    "cienista_skala": "Dom u stóp klasztoru. Wieczorem słychać stąd wiatr w szczelinach na górze.",
    "kentrahs": "Jasny dom niedaleko przystani. Morskie powietrze, za które elfy płacą fortunę, należy teraz do ciebie.",
    "xulvan": "Dom nad Błękitną Zatoką. Z okien liczysz statki płynące na Thadwen.",
    "granndil": "Chata na skraju Granndilu, przy samym lesie. Drewno na zimę leży pod ścianą – tym razem twoje.",
}
# Gdzie w osadzie stoi dom (MapGen.PlaceHouseForSale wybiera taki dom; w osadzie z murami – zawsze w ich obrębie).
# near:plaza – najbliżej rynku, near:dock – najbliżej przystani (bez niej: wody), near:wall – przy murze lub palisadzie od środka,
# near:<rodzaj budynku> – najbliżej np. gildii, edge – najdalej od środka osady, inside (domyślnie) – dowolny dom w murach.
HOUSE_PLACE = {
    "kaldorn": "near:plaza", "walendorn": "near:dock", "przylesie": "edge", "durvan": "near:wall", "walenhall": "near:dock",
    "lipowy_gaj": "near:wall", "elonhall": "inside", "kazalfell": "near:guild", "cienista_skala": "inside", "kentrahs": "near:dock",
    "xulvan": "near:dock", "granndil": "edge",
}
HOUSES = {
    "kaldorn": ("capital", "Kamienica przy Placu Pamięci", "Wąska, piętrowa kamienica w obrębie murów, kilka kroków od Placu Pamięci. Od świtu słychać stragany, a do kuźni i świątyń nie jest daleko.", {}, None),
    "walendorn": ("city", "Dom kupca blisko przystani", "Murowany dom po kupcu zbożowym w dolnej części miasta. Od bramy do nabrzeża, gdzie cumują barki z Kaldornu, jest kilka kroków.", {}, None),
    "przylesie": ("village", "Chata na skraju wsi", "Chata na samym skraju Przylesia, z oknem na las. Wystarczy przepędzić myszy i połatać dach.", {"chest": 0.7, "chest2": 0.7, "fireplace": 0.8}, "Cieśle z Przylesia zbiją skrzynie i obmurują kominek taniej niż gdziekolwiek."),
    "durvan": ("capital", "Dom pod murami", "Krasnoludzki dom wciśnięty pod mury Durvanu. Chłód i cisza – nawet gdy pod bramą walczą z umarłymi.", {"anvil": 0.6}, "Krasnoludzcy kowale Durvanu sprzedają kowadła o 40% taniej."),
    "walenhall": ("town", "Opuszczony dom nad wodą", "Rodzina odpłynęła na zachód i zostawiła dom z zabitymi okiennicami – od przystani dzieli go kilka kroków. Kasztelan sprzeda go tanio, byle ktoś w nim mieszkał.", {}, None),
    "lipowy_gaj": ("village", "Zagroda przy palisadzie", "Chałupa przy samej palisadzie, najbliżej Rubieży, jak się da. Tania, bo mało kto chce mieszkać tak blisko umarłych.", {}, None),
    "elonhall": ("capital", "Dom w Elonhall", "Dom w murach stolicy Ant-Ryianu, z łóżkiem i miejscem na własne wyposażenie.", {"alchemy": 0.8}, "Pracownie Akademii odsprzedają stoły alchemiczne taniej."),
    "kazalfell": ("city", "Gnomia kamienica", "Niskie stropy i komin, który po gnomim poprzedniku dymi wszystkimi kolorami. Do Gildii Alchemików stąd kilka przecznic.", {"alchemy": 0.6}, "Gildia Alchemików sprzedaje stoły alchemiczne o 40% taniej."),
    "cienista_skala": ("town", "Dom pod klasztorem", "Dom w osadzie u stóp klasztoru Milczącego Gromu. Mnisi nie hałasują, karawany przechodzą rzadko.", {}, None),
    "kentrahs": ("capital", "Elfi dom przy przystani", "Jasny dom w dolnej części stolicy Mardanii, kilka kroków od bramy na przystań. Elfy płacą za bliskość morza – ty też zapłacisz.", {}, None),
    "xulvan": ("city", "Dom nad zatoką", "Dom po gnomim kupcu, najbliżej brzegu Błękitnej Zatoki. Z przystani odpływają statki na Wyspę Thadwen.", {"alchemy": 0.8}, "Alchemik z portu sprzedaje stoły alchemiczne taniej."),
    "granndil": ("village", "Chata drwala", "Chata na skraju Granndilu, przy samym lesie. Drewno na zimę leży już pod ścianą.", {"chest": 0.7, "chest2": 0.7}, "Drwale z Granndilu robią mocne skrzynie za pół ceny miasta."),
}
for location in L:
    h = HOUSES.get(location["id"])
    if not h: continue
    tier, name, desc, local, note = h
    base, rep, fmul = HOUSE_TIER[tier]
    price = int(round(base * HOUSE_KINGDOM[location["kingdom"]] / 50.0) * 50)
    furniture = {k: int(round(v * fmul * local.get(k, 1.0) / 5.0) * 5) for k, v in FURNITURE.items()}
    if tier == "capital" and not note: note = "W stolicy rzemieślnicy liczą sobie więcej – wyposażenie jest o jedną czwartą droższe."
    location["house"] = clean({"name": name, "desc": desc, "tier": tier, "price": price, "rep": rep, "furniture": furniture, "note": note, "ownedDesc": HOUSE_OWNED.get(location["id"]), "place": HOUSE_PLACE.get(location["id"])})

write("locations", L)

# ============================ TRASY
ELONHALL_DOCK = [(1609, 1977), (1607, 1988), (1609, 1999)]
GRASSDREN_DOCK = [(391, 809), (381, 810)]
LIPOWY_GAJ_DOCK = [(2387, 1144), (2388, 1137)]
SLONOGROD_ROAD = [(1879, 845), (1810, 847), (1760, 832)]
NORTH_PASS_ROAD = [(1461, 870), (1462, 887)]
BRAMA_ROAD = [(1178, 2236), (1170, 2248)]
CIENISTA_SOUTH_ROAD = [(1356, 2073), (1353, 2105)]
KAZALFELL_NORTH_ROAD = [(975, 2418), (1015, 2405)]
KALDORN_ISHANA = [(1248, 1532), (1258, 1535), (1266, 1543), (1269, 1558)]
VEYMARK_WINNA_BANK = [(1070, 2376), (1069, 2390), (1066, 2400)]
ZIELONA_GRAN_ROAD = [(933, 1661), (933, 1635), (941, 1612)]
DURVAN_EAST_ROAD = [(1733, 1120), (1761, 1080), (1787, 1073)]
VANZIR_NORTH_ROAD = [(2148, 1138), (2148, 1110), (2149, 1080)]

# Szlaki rzeczne: dojścia od osad i zakola koryt odczytane z WorldMap.jpg.
RIVER_PATHS = {
    ("jondur", "grassdren"): [
        (454, 640), (464, 649), (483, 663), (484, 711), (471, 729), (456, 725),
        (448, 731), (433, 730), (422, 735), (406, 736), (397, 743), (386, 756),
        (379, 790), *reversed(GRASSDREN_DOCK),
    ],
    ("grassdren", "kamienne_ostepy"): [
        *GRASSDREN_DOCK, (385, 821), (388, 832), (400, 843), (414, 863), (407, 875), (406, 885),
        (399, 895), (397, 911), (391, 925), (379, 929), (368, 942), (357, 954),
    ],
    ("kamienne_ostepy", "szepczace_rozlewisko"): [
        (350, 966), (352, 985), (363, 997), (369, 1010), (380, 1027), (383, 1043),
        (371, 1054), (351, 1069), (342, 1085), (335, 1096), (332, 1112), (326, 1128),
        (324, 1143), (345, 1144), (365, 1143), (376, 1145),
    ],
    ("szepczace_rozlewisko", "zlota_przystan"): [
        (374, 1156), (359, 1160), (344, 1162), (327, 1173), (309, 1181),
        (289, 1193), (282, 1192), (271, 1206),
    ],
    ("czarne_lustro", "ankandil"): [
        (798, 774), (786, 777), (772, 794), (771, 812), (757, 828), (747, 848),
        (729, 859), (712, 862), (699, 877), (672, 878), (652, 884), (637, 879),
        (609, 880), (615, 862), (607, 845), (606, 829), (610, 815),
    ],
    ("ankandil", "szepczace_rozlewisko"): [
        (610, 815), (606, 829), (607, 845), (615, 862), (606, 875), (584, 886),
        (578, 902), (563, 908), (550, 926), (541, 942), (529, 946), (520, 961),
        (508, 964), (497, 977), (473, 994), (464, 1007), (461, 1023), (446, 1039),
        (442, 1063), (430, 1078), (424, 1094), (416, 1103), (411, 1118), (402, 1129),
    ],
    ("marwen", "kaldorn"): [
        (1179, 1306), (1172, 1318), (1171, 1327), (1161, 1340), (1161, 1345), (1166, 1356),
        (1167, 1369), (1172, 1377), (1172, 1397), (1192, 1432), (1193, 1440), (1190, 1450),
        (1195, 1463), (1196, 1483), (1209, 1501), (1211, 1515), (1215, 1521), (1233, 1530),
        (1248, 1532),
    ],
    ("kaldorn", "walendorn"): [
        *KALDORN_ISHANA, (1256, 1563), (1255, 1575),
        (1247, 1585), (1241, 1599), (1230, 1605), (1221, 1614), (1202, 1647), (1198, 1651),
        (1181, 1658), (1166, 1674), (1153, 1681),
    ],
    ("kaldorn", "arkwell"): [
        *KALDORN_ISHANA, (1284, 1556), (1298, 1549), (1326, 1545), (1344, 1549),
        (1375, 1539), (1396, 1543), (1417, 1550), (1424, 1557), (1438, 1575),
        (1445, 1582), (1459, 1606), (1466, 1613), (1481, 1616), (1494, 1614),
    ],
    ("kazallach", "slonogrod"): [
        (1708, 1014), (1713, 1000), (1719, 983), (1729, 973), (1746, 969), (1758, 970),
        (1775, 961), (1797, 953), (1808, 937), (1815, 929), (1820, 913), (1822, 895),
        (1831, 883), (1844, 877), (1861, 885), (1878, 894), (1908, 897), (1928, 900),
        (1941, 892), (1944, 881), (1953, 870), (1964, 853), (1963, 832),
    ],
    ("wzgorza_sierot", "lipowy_gaj"): [
        (2592, 1131), (2579, 1139), (2564, 1143), (2552, 1139), (2535, 1131),
        (2515, 1125), (2494, 1128), (2480, 1123), (2466, 1134), (2452, 1142),
        (2431, 1127), (2417, 1132), (2403, 1137), *reversed(LIPOWY_GAJ_DOCK),
    ],
    ("lipowy_gaj", "vanzir"): [
        *LIPOWY_GAJ_DOCK, (2368, 1138), (2354, 1129), (2347, 1131), (2333, 1123),
        (2322, 1119), (2312, 1109), (2298, 1109), (2284, 1105), (2270, 1100),
        (2259, 1101), (2249, 1111), (2240, 1112), (2228, 1129), (2221, 1131),
        (2207, 1145), (2195, 1149), (2186, 1165), (2165, 1173), (2154, 1179),
    ],
    ("graven", "elonhall"): [
        (1260, 1946), (1294, 1968), (1294, 1983), (1298, 1989), (1321, 1997), (1357, 1997),
        (1383, 1994), (1392, 2000), (1398, 2000), (1410, 1991), (1425, 1995), (1438, 1985),
        (1456, 1982), (1463, 1985), (1473, 1995), (1482, 1996), (1511, 1982), (1520, 1990),
        (1526, 1992), (1589, 1985), *reversed(ELONHALL_DOCK),
    ],
    ("elonhall", "czarny_brod"): [
        *ELONHALL_DOCK, (1631, 1995), (1639, 1991), (1657, 2003), (1677, 1998), (1677, 2001),
        (1694, 2017), (1697, 2030), (1701, 2036), (1702, 2047), (1707, 2051), (1720, 2052),
        (1731, 2056), (1744, 2051), (1751, 2051), (1759, 2059), (1780, 2062), (1790, 2067),
    ],
    ("czarny_brod", "aethren"): [
        (1790, 2067), (1800, 2076), (1817, 2082), (1829, 2089), (1832, 2100),
        (1843, 2112), (1848, 2122), (1848, 2130), (1842, 2145), (1847, 2165),
        (1835, 2183), (1835, 2197), (1841, 2209), (1845, 2222), (1848, 2231),
    ],
    ("wzgorza_kurhanow", "veymark"): [
        (1058, 2173), (1063, 2182), (1073, 2192), (1068, 2204), (1080, 2212),
        (1085, 2232), (1082, 2240), (1089, 2256), (1090, 2277), (1095, 2289),
        (1100, 2298), (1086, 2310), (1094, 2329), (1087, 2348), (1073, 2359), (1070, 2367),
    ],
    ("veymark", "winna_przystan"): VEYMARK_WINNA_BANK,
    ("tharwern", "kentrahs"): [
        (2081, 1994), (2093, 1995), (2096, 1998), (2108, 2001), (2113, 2006), (2113, 2010),
        (2120, 2016), (2137, 2014), (2177, 2024), (2216, 2023), (2223, 2021), (2235, 2033),
        (2252, 2028), (2280, 2027), (2282, 2029), (2289, 2029), (2298, 2026), (2330, 2026),
        (2332, 2028), (2354, 2030), (2364, 2025), (2420, 2019), (2434, 2032), (2442, 2032),
        (2447, 2029), (2479, 2030), (2487, 2035),
    ],
    ("kentrahs", "xulvan"): [
        (2487, 2035), (2527, 2035), (2539, 2041), (2553, 2042), (2562, 2039), (2575, 2039),
        (2584, 2034), (2606, 2029), (2617, 2037), (2623, 2038), (2633, 2029), (2650, 2025),
        (2656, 2021), (2669, 2020), (2681, 2015), (2704, 2010), (2730, 2010), (2734, 2012),
        (2739, 2028), (2755, 2030), (2767, 2040), (2776, 2043), (2787, 2056), (2811, 2073),
        (2820, 2085), (2824, 2085), (2834, 2096), (2843, 2101), (2853, 2103),
    ],
}

# Dodatkowe punkty dla tras, które mijają zatoki, półwyspy i przesmyki.
LAND_PATHS = {
    ("grassdren", "kamienne_ostepy"): [*GRASSDREN_DOCK, (369, 849), (351, 891), (338, 924)],
    ("marwen", "kaldorn"): [(1203, 1326), (1223, 1367), (1231, 1422), (1246, 1470)],
    ("kaldorn", "walendorn"): [(1296, 1545), (1297, 1604), (1267, 1656), (1221, 1687)],
    ("evankan", "atelborn"): [(1445, 1424), (1510, 1375), (1562, 1349)],
    ("kaldorn", "arkwell"): [(1336, 1514), (1424, 1522), (1474, 1549)],
    ("kaldorn", "jesionowy_dwor"): [(1297, 1513), (1323, 1544), (1338, 1577), (1364, 1613)],
    ("jesionowy_dwor", "argent"): [(1380, 1691), (1378, 1724), (1399, 1749), (1435, 1759)],
    ("arkwell", "atelborn"): [(1526, 1494), (1538, 1430), (1559, 1380)],
    ("durvan", "vanzir"): [*DURVAN_EAST_ROAD, (1823, 1059), (1935, 1080), (2020, 1054),
                           (2090, 1053), *reversed(VANZIR_NORTH_ROAD)],
    ("durvan", "slonogrod"): [*DURVAN_EAST_ROAD, (1785, 1035), (1788, 996), (1798, 963),
                             (1827, 929), (1842, 901), (1880, 877), (1913, 847)],
    ("vanzir", "gravefell"): [*VANZIR_NORTH_ROAD, (2173, 1046), (2200, 1012), (2228, 977)],
    ("slonogrod", "gravefell"): [(1998, 884), (2071, 930), (2155, 948), (2220, 940)],
    ("slonogrod", "tessedorn"): [*SLONOGROD_ROAD, (1680, 792), (1622, 751),
                                (1560, 721), (1508, 694), (1460, 665), (1410, 646), (1391, 623)],
    ("slonogrod", "mglista_przelecz"): [*SLONOGROD_ROAD, (1704, 844), (1635, 853), (1550, 874),
                                      (1495, 871), *NORTH_PASS_ROAD],
    ("tessedorn", "mglista_przelecz"): [(1391, 623), (1401, 668), (1401, 733), (1415, 799),
                                       (1433, 841), *NORTH_PASS_ROAD],
    ("cienista_skala", "brama_wisielcow"): [*CIENISTA_SOUTH_ROAD, (1337, 2136), (1320, 2189),
                                           (1287, 2219), (1224, 2235), *BRAMA_ROAD],
    ("cienista_skala", "martwe_kotliny"): [*CIENISTA_SOUTH_ROAD, (1364, 2144), (1383, 2174)],
    ("krwawe_piora", "brama_wisielcow"): [(1217, 2211), *BRAMA_ROAD],
    ("orle_gory", "korytarz_bogow"): [(1781, 1765), (1804, 1807), (1826, 1839), (1878, 1858),
                                    (1919, 1875), (1961, 1899)],
    ("veymark", "winna_przystan"): VEYMARK_WINNA_BANK,
    ("veymark", "kazalfell"): [(1050, 2376), (1030, 2388), *reversed(KAZALFELL_NORTH_ROAD)],
    ("winna_przystan", "kazalfell"): [(1045, 2401), *reversed(KAZALFELL_NORTH_ROAD)],
    ("dolina_kosci", "wieze_pansusa"): [(876, 2302), (844, 2333), (818, 2363)],
    ("przylesie", "wilcze_bory"): [(975, 1063), (987, 1014), (1008, 971), (1010, 925)],
    ("hebanowe_moczary", "szepczace_rozlewisko"): [(774, 1172), (704, 1150), (624, 1155),
                                                  (533, 1167), (450, 1168), (416, 1155)],
    ("zielona_gran", "walendorn"): [*ZIELONA_GRAN_ROAD, (956, 1599), (981, 1598), (1007, 1615),
                                   (1051, 1654), (1125, 1674)],
    ("bezkresna_puszcza", "zielona_gran"): [(890, 1509), (911, 1545), (928, 1581), *reversed(ZIELONA_GRAN_ROAD)],
    ("vindil", "niltharen"): [(872, 1809), (899, 1837), (955, 1854), (994, 1864)],
    ("kentrahs", "wzgorza_uciekinierow"): [(2538, 2054), (2599, 2060), (2634, 2052)],
    ("wzgorza_uciekinierow", "xulvan"): [(2689, 1988), (2750, 1994), (2797, 2014), (2845, 2049)],
    ("amalren", "wietrzne_pustkowia"): [(2552, 1892), (2630, 1893)],
    ("kentrahs", "wietrzne_pustkowia"): [(2520, 2012), (2545, 1975), (2594, 1944), (2659, 1913)],
    ("wietrzne_pustkowia", "gory_wschodnie"): [(2796, 1855), (2916, 1828), (3032, 1820)],
}
# Drogi brzegiem mają wspólną linię z rzeką w skali mapy świata.
# Dystans podany wprost uwzględnia skróty lądowe między zakolami.
BANK_ROADS = {
    ("kamienne_ostepy", "szepczace_rozlewisko"): ("trail", 0.35, 0),
    ("ankandil", "szepczace_rozlewisko"): ("trail", 0.25, 0),
    ("kazallach", "slonogrod"): ("trail", 0.4, 205),
    ("wzgorza_sierot", "lipowy_gaj"): ("trail", 0.45, 0),
    ("graven", "elonhall"): ("road", 0.2, 180),
    ("wzgorza_kurhanow", "veymark"): ("trail", 0.3, 0),
    ("kentrahs", "xulvan"): ("road", 0.15, 194),
    ("tharwern", "kentrahs"): ("road", 0.2, 209),
}
LAND_PATHS.update({pair: RIVER_PATHS[pair] for pair in BANK_ROADS})

SEA_PATHS = {
    ("atelborn", "durvan"): [(1653, 1393), (1692, 1361), (1702, 1260), (1749, 1197)],
    ("atelborn", "walenhall"): [(1653, 1393), (1725, 1386), (1985, 1390), (2079, 1407)],
    ("atelborn", "amalren"): [(1653, 1393), (1725, 1410), (1795, 1458), (1880, 1478), (2005, 1480),
                             (2180, 1600), (2355, 1778), (2470, 1850)],
    ("walendorn", "niltharen"): [(1179, 1725), (1172, 1755), (1110, 1821), (1067, 1850), (1041, 1863)],
    ("walendorn", "graven"): [(1179, 1725), (1193, 1760), (1214, 1828), (1223, 1880), (1227, 1905)],
    ("niltharen", "graven"): [(1041, 1863), (1084, 1862), (1140, 1854), (1190, 1864), (1214, 1879), (1227, 1905)],
    ("durvan", "walenhall"): [(1749, 1197), (1877, 1296), (2079, 1407)],
    ("durvan", "vanzir"): [(1749, 1197), (1850, 1231), (2019, 1201), (2109, 1167)],
    ("walenhall", "amalren"): [(2079, 1407), (2055, 1465), (2140, 1520), (2248, 1600), (2380, 1760), (2490, 1848)],
    ("amalren", "xulvan"): [(2493, 1863), (2511, 1827), (2601, 1789), (2679, 1725), (2850, 1717),
                           (3009, 1717), (3100, 1677), (3303, 1676), (3420, 1788), (3429, 1869),
                           (3439, 1926), (3437, 1991), (3371, 2011), (3263, 2019), (3001, 2200),
                           (2961, 2194), (2932, 2157), (2925, 2134), (2889, 2085)],
    ("amalren", "wyspa_thadwen"): [(2493, 1863), (2535, 1819), (2680, 1741), (2860, 1730), (3070, 1705),
                                  (3320, 1680), (3417, 1760), (3431, 1830), (3429, 1874), (3429, 1906), (3420, 1932)],
    ("xulvan", "wyspa_thadwen"): [(2889, 2085), (2920, 2133), (2933, 2163), (2974, 2197), (3050, 2180),
                                 (3286, 2027), (3418, 1990), (3420, 1956)],
    ("xulvan", "wyspy_przekletych"): [(2889, 2085), (2920, 2133), (2933, 2163), (2917, 2198), (2814, 2292),
                                     (2615, 2390), (2340, 2487), (2000, 2536), (1760, 2569), (1598, 2600),
                                     (1544, 2617), (1490, 2634), (1463, 2647), (1453, 2664)],
    ("graven", "winna_przystan"): [(1227, 1905), (1191, 1902), (1163, 1915), (1120, 1932), (1078, 1952),
                                  (1020, 2000), (930, 2115), (807, 2115),
                                  (747, 2175), (585, 2235), (573, 2421), (651, 2529), (705, 2547),
                                  (801, 2643), (1053, 2625), (1070, 2524), (1084, 2482), (1077, 2450), (1065, 2427)],
    ("zlota_przystan", "graven"): [(279, 1233), (255, 1287), (303, 1335), (304, 1498), (303, 1623),
                                  (465, 1807), (573, 1917), (639, 1923), (699, 1983), (1011, 1983),
                                  (1089, 1911), (1160, 1891), (1200, 1896), (1227, 1905)],
    ("vindil", "niltharen"): [(891, 1791), (943, 1806), (985, 1821), (1015, 1842), (1041, 1863)],
    ("winna_przystan", "szary_jezyk"): [(1065, 2427), (1167, 2565), (1215, 2703), (1250, 2700), (1305, 2702),
                                       (1341, 2673), (1425, 2673), (1467, 2643), (1437, 2571), (1323, 2589)],
    ("atelborn", "graven"): [(1653, 1393), (1707, 1395), (1782, 1455), (1874, 1490), (2376, 1550),
                             (2607, 1509), (2949, 1167), (2983, 1064), (2956, 972), (2960, 741),
                             (2733, 489), (2630, 437), (2570, 380), (2229, 333), (1941, 316),
                             (1875, 285), (1705, 126), (1491, 153), (813, 158), (621, 308),
                             (315, 326), (142, 464), (19, 481), (11, 503), (15, 628), (141, 789),
                             (150, 1188), (301, 1341), (304, 1498), (303, 1623), (465, 1807),
                             (573, 1917), (639, 1923), (699, 1983), (1011, 1983), (1089, 1911),
                             (1176, 1875), (1227, 1905)],
    ("winna_przystan", "wyspy_przekletych"): [(1065, 2427), (1082, 2442), (1128, 2517), (1169, 2650), (1195, 2695),
                                            (1235, 2700), (1278, 2700), (1313, 2690), (1358, 2674), (1403, 2684)],
    ("szary_jezyk", "wyspy_przekletych"): [(1323, 2589), (1391, 2590), (1440, 2606), (1454, 2630), (1438, 2663)],
}

R = []
# Końce wspólnych odcinków, przy których dalszy przebieg trasy nie wpływa na ich krzywiznę.
MAP_JUNCTIONS = {ELONHALL_DOCK[-1], GRASSDREN_DOCK[-1], LIPOWY_GAJ_DOCK[-1],
                 ZIELONA_GRAN_ROAD[-1], DURVAN_EAST_ROAD[-1], VANZIR_NORTH_ROAD[-1],
                 SLONOGROD_ROAD[-1], NORTH_PASS_ROAD[0], BRAMA_ROAD[0], KALDORN_ISHANA[0], KALDORN_ISHANA[-1],
                 CIENISTA_SOUTH_ROAD[-1], KAZALFELL_NORTH_ROAD[-1], (1391, 623),
                 (1790, 2067), (610, 815), (615, 862),
                 (1653, 1393), (1725, 1402), (1749, 1197), (1179, 1725), (1041, 1863),
                 (1227, 1905), (2079, 1407), (2493, 1863), (2889, 2085), (2933, 2163), (1065, 2427)}

def r(a,b,type="road",danger=0.1,winter=False,km=0,safeFlag=None,safeDanger=None,path=None,reqFlag=None,retired=None,fare=None):
    # safeFlag – flaga, po której odcinek staje się bezpieczniejszy (safeDanger zamiast danger)
    paths = RIVER_PATHS if type == "river" else SEA_PATHS if type == "sea" else LAND_PATHS
    map_path = paths.get((a, b))
    junctions = [p for p in (map_path or []) if p in MAP_JUNCTIONS]
    R.append(clean({"a":a,"b":b,"type":type,"danger":danger,"winterClosed":winter,"km":km,"fare":fare,"safeFlag":safeFlag,"safeDanger":safeDanger,"reqFlag":reqFlag,"retired":retired,
                    "path":[{"x":x,"y":y} for x,y in path] if path else None,
                    "mapPath":[{"x":x,"y":y} for x,y in map_path] if map_path else None,
                    "mapJunctions":[{"x":x,"y":y} for x,y in junctions] if junctions else None}))
# Ligort
r("jondur","grassdren","road",0.15); r("grassdren","ankandil","road",0.12); r("grassdren","kamienne_ostepy","trail",0.35)
r("ankandil","modre_wzgorza","trail",0.12); r("ankandil","przylesie","road",0.15); r("ankandil","czarne_lustro","trail",0.25)
r("czarne_lustro","wilcze_bory","wild",0.4); r("wilcze_bory","blizniacze_skaly","trail",0.3); r("blizniacze_skaly","hondfell","trail",0.25); r("wilcze_bory","hondfell","trail",0.35)
r("hondfell","marwen","road",0.15); r("hondfell","mglista_przelecz","pass",0.25,True); r("mglista_przelecz","zelazny_fort","pass",0.2,True); r("zelazny_fort","durvan","road",0.15)
r("przylesie","hebanowe_moczary","trail",0.3); r("przylesie","marwen","road",0.1); r("marwen","kaldorn","road",0.08); r("marwen","kaldorn","river",0.05)
r("kaldorn","walendorn","road",0.08); r("kaldorn","walendorn","river",0.05); r("kaldorn","bezkresna_puszcza","trail",0.3); r("hebanowe_moczary","bezkresna_puszcza","wild",0.4)
r("bezkresna_puszcza","zielona_gran","trail",0.3); r("zielona_gran","vindil","road",0.12); r("vindil","niltharen","road",0.12); r("zielona_gran","walendorn","trail",0.2)
r("kaldorn","evankan","road",0.08); r("evankan","atelborn","road",0.1); r("kaldorn","arkwell","road",0.1); r("arkwell","jesionowy_dwor","road",0.15)
r("jesionowy_dwor","argent","road",0.15); r("zlota_knieja","elonhall","road",0.12); r("kaldorn","jesionowy_dwor","road",0.15)
r("szepczace_rozlewisko","zlota_przystan","trail",0.2); r("bezkresna_puszcza","wrzosowe_wzgorza","wild",0.35); r("wrzosowe_wzgorza","vindil","trail",0.25)
r("arkwell","atelborn","road",0.12)
r("kaldorn","arkwell","river",0.06)
r("przylesie","wilcze_bory","trail",0.3); r("hebanowe_moczary","szepczace_rozlewisko","trail",0.3)
r("jondur","grassdren","river",0.06); r("grassdren","kamienne_ostepy","river",0.12)
r("kamienne_ostepy","szepczace_rozlewisko","river",0.16); r("szepczace_rozlewisko","zlota_przystan","river",0.08)
r("czarne_lustro","ankandil","river",0.08); r("ankandil","szepczace_rozlewisko","river",0.12)
# Galithia
r("durvan","kazallach","trail",0.3); r("durvan","slonogrod","road",0.45); r("slonogrod","gravefell","wild",0.5); r("durvan","vanzir","road",0.25)
r("vanzir","gravefell","road",0.45); r("vanzir","lipowy_gaj","road",0.3); r("vanzir","las_ostatniej_piesni","trail",0.35); r("las_ostatniej_piesni","walenhall","trail",0.3,safeFlag="arenda_trail_open",safeDanger=0.15)
r("walenhall","wiedzmie_torfowiska","trail",0.25); r("wzgorza_sierot","rubieze_umarlych","wild",0.55); r("gravefell","rubieze_umarlych","wild",0.55)
r("rubieze_umarlych","wrota_wymiarow","wild",0.65); r("lipowy_gaj","las_ostatniej_piesni","trail",0.35); r("wiedzmie_torfowiska","las_ostatniej_piesni","wild",0.35)
r("tessedorn","mglista_przelecz","pass",0.38,True); r("slonogrod","mglista_przelecz","road",0.22,True)
r("tessedorn","grody_drimharow","wild",0.55,True)
r("tessedorn","gory_polnocne","trail",0.45,True); r("grody_drimharow","gory_polnocne","wild",0.5,True)
r("kazallach","slonogrod","river",0.2); r("slonogrod","tessedorn","road",0.4)
r("wzgorza_sierot","lipowy_gaj","river",0.2); r("lipowy_gaj","vanzir","river",0.12)
# Ant-Ryian
r("graven","cienista_skala","road",0.15); r("cienista_skala","elonhall","road",0.12); r("elonhall","czarny_brod","road",0.15); r("czarny_brod","tharwern","road",0.2)
r("czarny_brod","aethren","road",0.25); r("graven","elonhall","river",0.06); r("elonhall","czarny_brod","river",0.06)
r("cienista_skala","spekane_rowniny","trail",0.3); r("spekane_rowniny","wzgorza_kurhanow","trail",0.3); r("spekane_rowniny","krwawe_piora","wild",0.45)
r("cienista_skala","brama_wisielcow","road",0.35); r("brama_wisielcow","veymark","road",0.3); r("veymark","kazalfell","road",0.15); r("veymark","winna_przystan","road",0.1)
r("winna_przystan","kazalfell","road",0.1); r("kazalfell","wieze_pansusa","trail",0.2); r("kazalfell","trzy_gardla","trail",0.35); r("veymark","dolina_kosci","wild",0.45)
r("cienista_skala","martwe_kotliny","wild",0.45); r("martwe_kotliny","ashdath","wild",0.4); r("ashdath","barin_amal","wild",0.45); r("barin_amal","bastion_sepow","wild",0.5)
r("ashdath","aethren","trail",0.35); r("ashdath","cienista_skala","trail",0.35); r("bastion_sepow","szary_jezyk","wild",0.4); r("veymark","bastion_sepow","wild",0.5)
r("aethren","wichrowe_grzbiety","wild",0.55); r("wichrowe_grzbiety","smocze_lasy","wild",0.5)
r("elonhall","plemiona_murahinow","wild",0.5); r("plemiona_murahinow","korytarz_bogow","wild",0.45); r("tharwern","korytarz_bogow","trail",0.35)
r("korytarz_bogow","skrzydlata_twierdza","wild",0.55,True); r("korytarz_bogow","plaskowyz_cieni","trail",0.35); r("elonhall","orle_gory","trail",0.4); r("orle_gory","korytarz_bogow","wild",0.45)
r("argent","zlota_knieja","road",0.1)
r("wzgorza_kurhanow","veymark","river",0.14); r("krwawe_piora","brama_wisielcow","trail",0.45)
r("czarny_brod","aethren","river",0.1)
r("veymark","winna_przystan","river",0.06); r("dolina_kosci","wieze_pansusa","trail",0.35)
# Mardania
r("tharwern","smocze_lasy","trail",0.35); r("smocze_lasy","granndil","trail",0.3); r("tharwern","granndil","road",0.25); r("granndil","kentrahs","road",0.1)
r("kentrahs","amalren","road",0.1); r("kentrahs","wzgorza_uciekinierow","road",0.12); r("wzgorza_uciekinierow","xulvan","road",0.15); r("xulvan","pola_popielne","trail",0.3)
r("pola_popielne","placzacy_las","trail",0.3); r("amalren","wietrzne_pustkowia","trail",0.3); r("wietrzne_pustkowia","gory_wschodnie","wild",0.4); r("placzacy_las","gory_wschodnie","wild",0.35)
r("kentrahs","wietrzne_pustkowia","trail",0.3)
r("kentrahs","xulvan","river",0.05); r("tharwern","kentrahs","river",0.06)
for (a, b), (kind, danger, km) in BANK_ROADS.items():
    r(a,b,kind,danger,km=km)
# Morze
retired_routes = {("atelborn","graven"), ("amalren","xulvan"), ("winna_przystan","szary_jezyk")}
for a,b in [("atelborn","durvan"),("atelborn","walenhall"),("atelborn","amalren"),("walendorn","niltharen"),("walendorn","graven"),("niltharen","graven"),("durvan","walenhall"),("durvan","vanzir"),("walenhall","amalren"),("amalren","xulvan"),("xulvan","wyspa_thadwen"),("graven","winna_przystan"),("zlota_przystan","graven"),("vindil","niltharen"),("winna_przystan","szary_jezyk"),("atelborn","graven")]:
    r(a,b,"sea",0.12,retired=True if (a,b) in retired_routes else None,
      fare=42 if (a,b) == ("xulvan","wyspa_thadwen") else None)
r("szary_jezyk","wyspy_przekletych","sea",0.3)
r("amalren","wyspa_thadwen","sea",0.12)
r("xulvan","wyspy_przekletych","sea",0.24)
r("winna_przystan","wyspy_przekletych","sea",0.24)
write("routes", R)
