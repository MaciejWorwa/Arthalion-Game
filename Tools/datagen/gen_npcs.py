from common import write, clean
N = []
def npc(id, name, title, race, role, desc="", dialogue=None, shop=None, gender="m", god=None, teaches=None, location=None, wiki=None, sprite=None, startLocationOnly=False, successor=None, deathDrops=None, deathJournal=None, deathScript=None, combatLevel=None, combatHp=None, combatArmor=None):
    N.append(clean({"id":id,"name":name,"title":title,"race":race,"role":role,"desc":desc,"dialogue":dialogue or ("dlg_"+id),"shop":shop,"gender":gender,"god":god,"teaches":teaches or [],"location":location,"wiki":wiki,"sprite":sprite,"startLocationOnly":startLocationOnly or None,
                    "successor":successor,"deathDrops":[{"item":i,"cond":c} for i,c in (deathDrops or [])] or None,"deathJournal":deathJournal,"deathScript":deathScript,
                    "combatLevel":combatLevel,"combatHp":combatHp,"combatArmor":combatArmor}))
npc("courier","Hadrik z Durvanu","Ranny kurier","dwarf","villager","Kurier z Galithii, raniony ostrzem nieumarłego.",startLocationOnly=True)
npc("quartermaster_irmina","Irmina z Hondfell","Kwatermistrzyni konwoju","human","villager","Pilnuje załadunku żywności i wyposażenia dla wojsk Galithii na Rubieżach Umarłych.",gender="f",location="hondfell")
npc("ladrigal","Król Ladrigal","Król Ligortu","human","king","Potomek Erwina Żelaznorękiego. Lawiruje między możnymi rodami, gildiami i kapłanami.",location="kaldorn",wiki="Ladrigal")
npc("falham","Król Falham","Król Galithii","dwarf","king","Potomek Ostilgara i strażnik Klucza Vinriego. Stara się pogodzić obronę Galithii z interesami kupców.",location="durvan",wiki="Falham")
npc("eldric","Eldric XIX","Monarcha Ant-Ryianu","human","king","Wywodzi się z kupieckiego rodu i nosi imię ostatniego prawowitego króla. Jego władza zależy od Rady Złotych Pierścieni.",location="elonhall",wiki="Eldric XIX")
npc("keldaros","Król Keldaros","Król Mardanii","halfelf","king","Syn elfickiej królowej Lenny i mardańskiego króla Barhena – żywy symbol Przymierza Świtu.",location="kentrahs",wiki="Keldaros")
npc("lenna","Lenna","Królowa matka","elf","noble","Abdykowała na rzecz syna. Pamięta czasy, gdy elfy i Mardanie przelewali krew.",gender="f",location="kentrahs",wiki="Lenna")
npc("high_priest_pansus","Arcykapłan Dobromir","Arcykapłan Pansusa","human","priest","Arcykapłan Pansusa, sprawujący pieczę nad jego świątynią w Kaldorn.",god="pansus",shop="temple",location="kaldorn")
npc("high_priest_tigarus","Arcykapłanka Iriel","Arcykapłanka Tigarusa","elf","priest","Elficka arcykapłanka Tigarusa, stojąca na czele jego świątyni w Kentrahs.",gender="f",god="tigarus",shop="temple",location="kentrahs")
npc("inquisitor_marek","Inkwizytor Marek Zwada","Inkwizytor świątynny","human","guard","Tropi guślarzy i fałszerzy Znamion.",location="kaldorn")
npc("magistra_ilse","Magistra Ilse Varn","Wysoka Akademia w Elonhall","gnome","trainer","Badaczka lanarskich ruin i Skrzydlatej Twierdzy.",gender="f",shop="academy",location="elonhall")
npc("priest_uspienie","Brat Hostomił","Kapłan Kultu Wstrzymanego Oddechu","human","priest","Strażnik Uśpionych w kryptach Elonhall.",god="orillan",shop="temple",location="elonhall",wiki="Kult Wstrzymanego Oddechu")
npc("archivist_thoren","Thoren Głębinowy","Archiwista Durvanu","dwarf","trainer","Archiwista z Durvanu, który powierzył kurierowi list przeznaczony dla władców.",location="durvan")
npc("durvan_smith_bram","Bram Miedzionity","Kowal z Durvanu","dwarf","smith","Płatnerz zbrojowni Durvanu – kuje z Czerwonej Stali hełmy, nogawice i tarcze dla straży murów. Podczas Święta Młota prowadzi próbę kowalską.",dialogue="role_smith",shop="smith_durvan",location="durvan")
npc("harbor_master_gunnar","Gunnar Słonowody","Zarządca portu","dwarf","captain","Dawny mieszkaniec Słonogrodu, z którego uciekł w 1033 roku. Obecnie zarządza portem w Durvanie.",shop="port",location="durvan")
npc("vexra","Vexra „Iskra” Ningal","Arcymistrzyni Gildii Alchemików","gnome","alchemist","Arcymistrzyni alchemików, której lewą dłoń zastępuje mosiężna proteza. Uchodzi za jedną z najgroźniejszych osób w Kazalfell.",gender="f",shop="alchemist_guild",location="kazalfell",wiki="Vexra Ningal")
npc("born","Born Żelazobrody","Cechmistrz Hutników","dwarf","smith","Cechmistrz hutników, który nawet na obrady przychodzi prosto z kuźni.",shop="smith_master",location="kazalfell",wiki="Born Żelazobrody")
npc("filipus","Filipus Grono","Senior Bractwa Winiarzy","gnome","merchant","Senior Bractwa Winiarzy, odziany w jedwabie i pachnący ciężkimi perfumami. Szczególnie ceni wino z Winnych Stopni.",shop="wine",location="kazalfell",wiki="Filipus Grono")
npc("thorgar","Thorgar Pamiętliwy","Nadsztygar Bractwa Głębin","dwarf","noble","Zna każdy tunel pod Kazalfell.",location="kazalfell",wiki="Thorgar Pamiętliwy")
npc("bormfar","Bormfar Szalony","Łowca Smoków","human","hunter","Łowca Smoków, który jako jedyny przeżył spotkanie ze smokiem w Wichrowych Grzbietach.",location="aethren",wiki="Bormfar Szalony")
npc("skadra","Skadra „Burza Północy”","Wodzowa klanu Rogatych Czaszek","drimhar","noble","Wbrew tradycji stanęła na czele klanu. Dosiada mamuta Krwawego Kła.",gender="f",location="grody_drimharow",wiki="Skadra",combatLevel=12,combatHp=205,combatArmor=7)
npc("grody_stablemaster","Hagrun Zaganiacz","Opiekun mamutów","drimhar","stablemaster","Prowadzi stajnię mamutów klanu Rogatych Czaszek.",dialogue="role_stablemaster",shop="stable",location="grody_drimharow")
npc("watch_captain_dagna","Dagna Klin","Dowódczyni straży Tessedornu","dwarf","guard","Dowodzi wartą i pilnuje dostaw z południa.",gender="f",location="tessedorn")
npc("innkeeper_mira","Mira Węgrzyn","Karczmarka spod Oszronionej Belki","human","innkeeper","Prowadzi karczmę, w której chronią się woźnice i mieszkańcy z domów przy palisadzie.",gender="f",location="tessedorn")
npc("soltys_przylesie","Wójt Bogumił","Wójt Przylesia","human","villager","Wójt Przylesia, zajmujący się sprawami mieszkańców wsi.",location="przylesie")
npc("beekeeper_pim","Pim Miodnik","Pszczelarz z Ankandilu","gnome","merchant","Gnomi pszczelarz z Ankandilu, sprzedający miejscowy miód.",shop="honey",location="ankandil")
npc("druid_fenwick","Fenwick Mchobrody","Druid z Kamiennych Ostępów","gnome","druid","Wie, gdzie kończy się bezpieczna ziemia.",location="grassdren",wiki="Druidzi",teaches=["entangle","stone_skin"])
npc("matron_aelira","Matrona Aelira","Matrona Zielonej Grani","elf","noble","Elficka matrona Zielonej Grani, dbająca o interesy tamtejszej społeczności.",gender="f",shop="elven",location="zielona_gran")
npc("forester_liriel","Liriel","Leśniczka Zielonej Grani","elf","hunter","Sprawdza ścieżki na skraju Bezkresnej Puszczy, zanim wyjdą nimi drwale i zbieracze.",gender="f",location="zielona_gran")
npc("bagniarz_olek","Olek Torfiarz","Bagniarz","human","hunter","Wydobywa torf z Hebanowych Moczarów.",location="hebanowe_moczary",wiki="Bagniarze")
npc("starszy_orvald","Orvald","Starszy rodu Valoran","human","villager","Starszy rodu Valoran, który dba, by mieszkańcy Graven pamiętali o kurhanach swoich przodków.",location="graven")
npc("bagniarka_wiesna","Wiesna","Bagniarka-zielarka","human","herbalist","Zielarka z Wiedźmich Torfowisk, znająca rośliny występujące na mokradłach.",gender="f",shop="herbalist",location="wiedzmie_torfowiska")
npc("kasztelan_walenhall","Kasztelan Hrodvar","Kasztelan Walenhall","dwarf","noble","Krasnoludzki kasztelan odpowiedzialny za obronę Walenhall.",location="walenhall")
npc("abbot_milczacy","Opat Aethan","Opat Klasztoru Milczącego Gromu","elf","priest","Elficki opat kierujący Klasztorem Milczącego Gromu na Cienistej Skale.",god="buaan",shop="temple",location="cienista_skala",wiki="Klasztor Milczącego Gromu")
npc("ashdath_elder","Starsza Ishara","Strażniczka Wydm","elf","noble","Starsza z Ashdath i elficka Strażniczka Wydm.",gender="f",shop="desert",location="ashdath",wiki="Strażnicy Wydm")
npc("granndil_headman","Sołtys Tamir","Sołtys Granndilu","human","villager","Sołtys Granndilu, reprezentujący mieszkańców wsi.",location="granndil")
npc("smuggler_ren","Ren Cichy","Handlarz „rzadkościami”","halfelf","merchant","Sprzedaje to, czego nie sprzedają świątynie.",shop="smuggler",location="atelborn")
# goście jarmarku Święta Plonów (Game.ApplyFestival) – pojawiają się przy placu osad z targiem na czas święta
npc("fair_contest","Starościna jarmarku","Starościna jarmarku","human","villager","Organizuje jarmarczne zawody. Podczas Święta Plonów własnoręcznie plecie wieńce dla zwycięzców.",gender="f")
npc("fair_wilhelm","Wilhelm Karawaniarz","Karawaniarz z Marwen","human","merchant","Wozi sukno i beczki między jarmarkami Ligortu. Z jego ostatniej karawany do celu dotarła tylko połowa wozów.")
npc("fair_merchant","Kupiec jarmarczny","Kupiec jarmarczny","gnome","merchant","Handlarz pojawiający się wyłącznie podczas jarmarków. Oferuje towary sprowadzane z czterech królestw.",shop="fair")
npc("fair_tobiasz","Tobiasz z Elonhall","Kupiec jarmarczny","human","merchant","Kupiec z Elonhall. Pamięta, kto przeprowadził jego wóz przez dawną przeprawę w pobliżu Czarnego Brodu.",shop="fair_tobiasz")
# Festiwal Łowiecki: w Kaldornie podczas święta i do końca zadania, poza tym w Zielonej Grani (Game.ApplyFestival)
npc("hunter_saelor","Saelor","Łowca z Zielonej Grani","elf","hunter","Łucznik z Zielonej Grani, kilkakrotny zwycięzca zawodów strzeleckich Festiwalu Łowieckiego w Kaldornie.")
# --- część 46: lokalne zadania
npc("kucharka_bryn","Bryn","Kucharka z kuchni portowej","dwarf","villager","Prowadzi kuchnię dla uchodźców przy nabrzeżu i skrupulatnie rozdziela zapasy.",gender="f",location="walenhall")
npc("magazynier_osmund","Osmund","Magazynier portowy","human","villager","Prowadzi portowy magazyn i księgę wyładunków.",location="walenhall")
npc("strazniczka_aldis","Aldis","Strażniczka cystern","human","villager","Valoranka, która od dwudziestu lat pilnuje cystern pod Cienistą Skałą.",gender="f",location="cienista_skala")
npc("kamieniarz_hadrek","Hadrek","Kamieniarz Rady Xulvanu","human","villager","Kuje nową tablicę na pomnik poległych z Pól Popielnych.",location="xulvan")
npc("pilot_ewald","Ewald Siwy","Dawny pilot portowy","human","villager","Przez czterdzieści lat prowadził statki między łachami Kentry.",location="xulvan")
npc("kanalarka_pippa","Pippa","Kanalarka z Thadwen","gnome","villager","Pilnuje kaskady zastawek, która nawadnia tarasy Słonecznej Wyspy.",gender="f",location="wyspa_thadwen")
npc("faktor_brannoc","Brannoc","Faktor z Jonduru","dwarf","noble","Krasnoludzki faktor, który odpowiada za każdą skrzynię złota spławianą Farną.",location="zlota_przystan")
npc("pisarz_lorens","Lorens","Pisarz portowy","human","villager","Prowadzi rejestr ładunków na nabrzeżu.",location="zlota_przystan")
# --- część 49: śmierć kluczowych postaci – przedmioty z ciała i następcy w wątku głównym
for _n in N:
    if _n["id"] == "courier":
        _n["deathDrops"] = [{"item":"courier_letter","cond":"!flag:got_letter;!item:courier_letter"}]
        _n["deathJournal"] = "Hadrik nie żyje. Przy jego ciele leży list z pieczęcią Durvanu – trzeba go zanieść któremuś z władców."
    if _n["id"] == "magistra_ilse":
        _n["successor"] = "magister_teodor"
        _n["deathJournal"] = "Magistra Ilse Varn nie żyje. Jej pracę w Akademii przejmie ktoś z jej uczniów – ale nie od razu."
    if _n["id"] == "bormfar":
        _n["successor"] = "brenna"
        _n["deathJournal"] = "Bormfar Szalony nie żyje. Jego mapy zostały w Aethren – podobno ma tam córkę."
npc("magister_teodor","Magister Teodor Wrzos","Asystent Magistry Ilse","human","villager","Uczeń Ilse Varn, który przejął jej pracownię i notatki.")
npc("brenna","Brenna","Córka Bormfara","human","hunter","Córka Bormfara Szalonego. Ma bliznę nad brwią i przechowuje mapy pozostawione przez ojca.",gender="f")
npc("bounty_hunter_edren","Edren Vosk","Łowca nagród","human","hunter","Dawny tropiciel królewskiego śledczego. Na Białym Nabrzeżu wypytuje załogi o ludzi z listów gończych.",location="amalren")
npc("fugitive_rolan","Rolan Merth","Zbieg z Amalren","human","guard","Były strażnik nabrzeża, skazany za zabójstwo królewskiego rewidenta i dwóch strażników.",location="wyspy_przekletych",
    deathDrops=[("rolan_head","quest:sq_head_price")],
    deathScript="stage:sq_head_price:recover;journal:Rolan zginął na Wyspach Przeklętych. Edren zapłaci za jego głowę.")
write("npcs", N)

S = []
def stock_entry(item, chance, minimum, maximum, region=None, cond=None):
    return {"item":item,"chance":chance,"min":minimum,"max":maximum,"region":region,"cond":cond}

def shop(id, name, stock, buys=None, priceMod=1.0, buyMod=0.4, restock=5, gold=300):
    S.append(clean({"id":id,"name":name,"stock":[stock_entry(*entry) for entry in stock],"buysTypes":buys or [],"priceMod":priceMod,"buyMod":buyMod,"restockDays":restock,"gold":gold}))
shop("inn","Karczma",[
    ("ration",1,5,12),("bread",1,4,10),("cheese",0.8,2,6),("ale",1,4,10),("dried_meat",0.8,2,6),
    ("smoked_fish",0.5,2,5),("wine",0.3,1,3),("blekitnik",0.25,1,2),("torch",0.8,2,5),
    ("candle",0.6,2,5),("horse_feed",0.6,4,10),("water",1,5,10),
    ("lard_toast",0.45,1,3),("apple_compote",0.35,1,2),
    ("fish_soup",0.40,1,2,"Coastal"),("broth",0.45,1,2,"Inland")
],["food","ingredient"],gold=150)
SMITH_STOCK = [("iron_sword",1,1,2),("iron_axe",0.8,1,1),("mace",0.7,1,1),("spear",0.7,1,1),("iron_dagger",1,1,3),("steel_sword",0.5,1,1),("steel_dagger",0.4,1,1),("battle_axe",0.3,1,1),("warhammer",0.25,1,1),("wooden_shield",1,1,2),("iron_shield",0.6,1,1),("gambeson",0.8,1,1),("leather_jacket",0.8,1,1),("studded_leather",0.5,1,1),("chainmail",0.4,1,1),("scale_armor",0.2,1,1),("leather_cap",0.8,1,1),("iron_helm",0.6,1,1),("leather_trousers",0.8,1,1),("chain_leggings",0.3,1,1),("arrows",1,20,60),("bolts",0.6,15,40),("hunting_bow",0.7,1,1),("short_bow",0.6,1,1),("crossbow",0.3,1,1),("knife",1,1,3),("cudgel",0.7,1,1),("spiked_club",0.4,1,1),("war_pick",0.4,1,1),("flail",0.25,1,1),("saber",0.4,1,1),("greatsword",0.25,1,1),("glaive",0.25,1,1),("halberd",0.2,1,1),("buckler",0.6,1,1),("pavise",0.2,1,1),("chain_coif",0.3,1,1),("pickaxe",0.6,1,1),("lockpick",0.3,2,5),("iron_ingot",0.6,2,5),("coal",0.6,3,8),("repair_kit",1,1,3),("timber",0.8,2,6),("steel_ingot",0.4,1,3),("cloth",0.5,2,5),
               ("throwing_knives",0.5,3,8),("arrows_bodkin",0.3,10,20),("bolts_steel",0.25,8,16)]   # część 76
shop("smith","Kuźnia",SMITH_STOCK,["weapon","armor","shield","material","ammo","tool"],gold=500)
# Bram Miedzionity (Durvan): zwykła kuźnia, a czasem sztaba Czerwonej Stali – po zadaniu „Krwawa żyła” częściej (rudy nie sprzedaje – tę wydobywa się w Kazallachu)
shop("smith_durvan","Kuźnia Brama Miedzionitego",SMITH_STOCK+[("red_steel_ingot",0.2,1,1,None,"!questdone:sq_red_vein"),("red_steel_ingot",0.4,1,2,None,"questdone:sq_red_vein"),
     ("red_steel_helm",0.15,1,1)],["weapon","armor","shield","material","ammo","tool"],gold=700)
# część 76: Ithrael Vaelir (Tharwern) – zwykła kuźnia, łuska wywerny, kamień runiczny, czasem gotowy kaftan z łusek wywerny
shop("smith_tharwern","Kuźnia Ithraela Vaelira",SMITH_STOCK+[("wyvern_scale",0.4,1,2),("rune_stone",0.4,1,2),("wyvern_scale_jacket",0.1,1,1),("arrows_kurhaniec",0.4,10,20)],
     ["weapon","armor","shield","material","ammo","tool","ingredient"],priceMod=1.05,gold=900)
# część 76: Thrandur Kościarz (Grody Drimharów) – rogi, kły i futra; wyroby z kości dopiero dla przyjaciół klanu
shop("smith_drimhar","Pracownia Thrandura Kościarza",[("orox_horn",0.6,1,2),("rhino_horn",0.4,1,1),("mammoth_tusk",0.3,1,1),("mammoth_fur",0.7,1,2),("leather_scraps",1,3,8),("leather",0.8,1,3),
     ("drimhar_furs",0.5,1,1),("giant_leggings",0.5,1,1),("drimhar_helm",0.5,1,1),("giant_club",0.4,1,1),("drimhar_bow",0.3,1,1),("arrows",1,15,40),("repair_kit",0.6,1,2),
     ("bone_club",0.4,1,1,None,"questdone:sq_bone_carver"),("bone_spear",0.4,1,1,None,"questdone:sq_bone_carver"),("bone_dagger",0.3,1,1,None,"questdone:sq_bone_carver"),
     ("horned_helm",0.2,1,1,None,"questdone:sq_bone_carver"),("horn_shield",0.3,1,1,None,"questdone:sq_bone_carver"),("bone_armor",0.2,1,1,None,"questdone:sq_bone_carver")],
     ["weapon","armor","shield","material","ammo"],gold=600)
shop("smith_master","Kuźnia Borna Żelazobrodego",[("red_steel_sword",0.7,1,1),("red_steel_dagger",0.7,1,1),("red_steel_axe",0.5,1,1),("red_steel_shield",0.5,1,1),("red_steel_helm",0.5,1,1),("steel_breastplate",0.5,1,1),("plate_greaves",0.6,1,1),("steel_sword",1,1,2),("chainmail",1,1,1),("warhammer",0.7,1,1),("crossbow",0.6,1,1),("heavy_crossbow",0.4,1,1),("great_maul",0.4,1,1),("halberd",0.5,1,1),("rapier",0.4,1,1),("red_steel_greaves",0.4,1,1),("chain_coif",0.6,1,1),("pavise",0.5,1,1),("bolts",1,20,50),("steel_ingot",1,2,5),("red_steel_ingot",0.4,1,2),("repair_kit",1,2,4),("rune_stone",0.8,1,3),("rune_guard",0.4,1,1),("rune_endurance",0.4,1,1),("rune_ember",0.3,1,1),("rune_edge",0.3,1,1),("book_runes",0.35,1,1),("iron_ingot",1,3,6),("timber",0.8,2,6)],["weapon","armor","shield","material","ammo"],priceMod=1.1,gold=1500)
shop("general","Kupiec",[("ration",1,5,12),("torch",1,3,6),("lantern",0.4,1,1),("bandage",1,4,8),("travel_cloak",0.8,1,1),("fur_cloak",0.5,1,1),("dark_cloak",0.3,1,1),("linen_shirt",0.8,1,2),("linen_trousers",0.8,1,2),("leather_cap",0.5,1,1),("lockpick",0.5,2,5),("pickaxe",0.4,1,1),("cooking_pot",0.6,1,1),("empty_flask",1,3,10),("salt",1,3,8),("wax",1,3,8),("animal_fat",1,3,8),("alcohol",1,2,6),("honey",0.8,2,5),("water",1,4,10),("horse_feed",0.7,4,10),("silver_ring",0.2,1,1),("amber_amulet",0.15,1,1),("throwing_knives",0.5,4,10),("parcel",0,0,0),("lamp_oil",0.9,2,5),("candle",0.8,2,6),("repair_kit",0.4,1,2),("cloth",0.6,2,5),("timber",0.6,2,5)],[],gold=400)
shop("alchemist","Alchemik",[("healing_potion",1,2,5),("healing_ointment",1,2,4),("antidote",1,1,3),("elixir_awareness",0.4,1,2),("night_essence",0.6,1,2),("alchemical_fire",0.7,1,3),("paralyzing_gas",0.5,1,2),("sleep_powder",0.3,1,2),("regen_potion",0.4,1,2),("blessed_elixir",0.3,1,2),("frost_salve",0.4,1,2),("sun_salve",0.4,1,2),("milk_root",1,3,8),("bone_dust",1,3,8),("water",1,3,8),("sulfur",1,3,8),("alcohol",1,3,6),("resin",1,3,6),("wax",1,3,6),("salt",1,3,6),("honey",1,2,5),("animal_fat",1,2,6),("ash_powder",1,2,5),("oak_bark",0.8,2,5),("zimnica_leaf",0.8,2,5),("szarzyca_leaf",0.8,2,5),("viper_tongue_leaf",0.6,1,4),("wolfflower_petals",0.5,1,4),("bat_eye",0.5,1,3),("noctus_flower",0.2,1,2),("alchemy_kit",0.4,1,1),("empty_flask",1,4,10),("book_healing",0.3,1,1),("book_fire",0.15,1,1),("book_acid",0.1,1,1),("book_frost",0.15,1,1),("greater_healing_potion",0.6,1,2)],["ingredient","consumable","book"],gold=600)
shop("alchemist_guild","Gildia Alchemików w Kazalfell",[("acid_all",0.8,1,3),("flash_bomb",1,2,5),("alchemical_fire",1,3,6),("paralyzing_capsule",0.7,1,3),("wrzatnik_foam",0.6,1,3),("healing_potion",1,3,6),("regen_potion",0.7,1,3),("fireproof_salve",0.5,1,2),("mirror_salve",0.6,1,2),("rdzawnik_silver",0.6,1,3),("sulfur",1,5,15),("alcohol",1,4,10),("resin",1,4,10),("wax",1,4,10),("migotnik_bladder",0.6,1,4),("wrzatnik_glands",0.5,1,3),("book_capsule",0.5,1,1),("book_acid",0.6,1,1),("book_fire",0.8,1,1),("alchemy_kit",1,1,1),("arquebus",0.3,1,1),("pistol",0.3,1,1),("powder_shot",1,10,30),("wyvern_venom_gland",0.2,1,1),("greater_healing_potion",1,1,3),("book_greater_healing",1,1,1)],["ingredient","consumable","book"],priceMod=1.15,gold=2000)
shop("herbalist","Zielarka",[("milk_root",1,3,8),("zimnica_leaf",1,3,6),("zimnica_root",0.7,1,4),("szarzyca_leaf",1,3,6),("szarzyca_oil",0.4,1,2),("viper_tongue_leaf",0.8,2,4),("wolfflower_petals",0.7,1,4),("zlamaniec_leaf",0.4,1,3),("noctus_flower",0.3,1,2),("honey",1,2,5),("healing_ointment",1,2,4),("szarzyca_tea",1,2,4),("zimnica_tea",1,2,4),("antidote",0.6,1,2),("sleep_tea",0.6,1,3),("bandage",1,3,6),("empty_flask",1,3,8),("book_regen",0.2,1,1)],["ingredient","consumable"],gold=250)
shop("temple","Świątynia",[("holy_water",1,2,6),("incense",1,3,8),("candle",1,3,8),("priest_tears",0.8,1,4),("bandage",1,3,6),("healing_potion",0.7,1,3),("blessed_elixir",0.4,1,2),("magic_incense",0.3,1,2),("symbol_vinri",0.3,1,1),("symbol_tigarus",0.3,1,1),("symbol_pansus",0.3,1,1),("symbol_buaan",0.3,1,1),("symbol_orillan",0.3,1,1),("priest_robe",0.5,1,1),("priest_circlet",0.15,1,1),("temple_staff",0.2,1,1),("book_blessed",0.2,1,1),("pilgrim_hood",0.1,1,1),("adept_robe",0.2,1,1)],["consumable","book","trinket"],gold=300)
shop("stable","Stajnia",[("saddlebags",1,1,1),("horse_feed",1,10,30),("travel_cloak",0.5,1,1),("leather",0.5,1,3)],["food","material"],gold=300)
shop("port","Kapitanat portu",[("ration",1,5,10),("smoked_fish",1,3,8),("szronica_fin",0.5,1,4),("salt",1,3,8),("lantern",0.5,1,1),("travel_cloak",0.6,1,1),("crossbow",0.2,1,1),("bolts",0.5,10,30),("pistol",0.1,1,1),("powder_shot",0.2,5,15),("knuckles",0.5,1,1),("saber",0.3,1,1),("lamp_oil",0.8,2,5)],[],gold=400)
shop("honey","Pasieka Ankandilu",[("blekitnik",1,3,6),("honey",1,5,10),("wax",1,4,8),("modrzenica_petals",0.6,2,5),("modrzenica_pollen",0.4,1,3),("night_essence",0.4,1,2)],["ingredient","food"],gold=300)
shop("wine","Bractwo Winiarzy",[("wine",1,5,12),("ale",1,4,8),("alcohol",1,4,10),("dates",0.7,3,8),("golden_ring_council",0.05,1,1)],["food"],priceMod=1.1,gold=800)
shop("elven","Zbrojmistrzyni Zielonej Grani",[("elven_longbow",0.8,1,1),("longbow",0.5,1,1),("hunting_bow",1,1,2),("short_bow",0.8,1,1),("rapier",0.3,1,1),("arrows",1,30,80),("arrows_bodkin",0.4,10,30),("elven_cloak",0.4,1,1),("leather_jacket",0.8,1,1),("studded_leather",0.5,1,1),("leather",1,2,5),("book_awareness",0.4,1,1),("rune_life",0.25,1,1),("rune_hearth",0.25,1,1)],["weapon","armor","material","ammo"],gold=600)
shop("desert","Kramy Ashdath",[("water",1,8,20),("dates",1,5,12),("desert_wrap",1,1,2),("sun_salve",0.8,1,3),("hydration_gel",0.6,1,3),("tarczogrzbiet_powder",0.5,1,3),("scorpion_gland",0.5,1,2),("piaskun_sand",0.3,1,2),("book_sun",0.4,1,1),("sun_shield",0.1,1,1),("sun_helm",0.15,1,1),("sun_greaves",0.1,1,1),("saber",0.6,1,1)],[],gold=500)
shop("smuggler","Rzadkości",[("lockpick",1,5,15),("masking_ink",0.6,1,2),("false_memories",0.3,1,1),("tome_fire_bolt",0.5,1,1),("tome_ice_shard",0.5,1,1),("tome_water_whip",0.5,1,1),("tome_earth_spike",0.5,1,1),("tome_lightning",0.5,1,1),("tome_frost_armor",0.3,1,1),("tome_stone_skin",0.3,1,1),("tome_tailwind",0.3,1,1),("tome_mist",0.3,1,1),("tome_searing_blade",0.3,1,1),("lanar_fragment",0.4,1,1),("szelma_extract",0.6,1,3),("mykari_spores",0.15,1,1),("ring_shadow",0.2,1,1),("dark_cloak",0.6,1,1),("wolf_poison",0.8,1,3),("last_breath",0.4,1,2),("pistol",0.3,1,1),("arquebus",0.15,1,1),("powder_shot",0.8,10,30),("knuckles",0.6,1,1),("catch_pole",0.3,1,1),("rune_blood",0.2,1,1),("rune_storm",0.25,1,1),("rune_frost",0.25,1,1),("rune_stone",0.4,1,2)],[],priceMod=1.35,buyMod=0.5,gold=900)
shop("academy","Biblioteka Wysokiej Akademii",[("lanar_fragment",0.6,1,1),("book_healing",0.6,1,1),("book_awareness",0.6,1,1),("book_luck",0.4,1,1),("book_stone",0.4,1,1),("book_hasai",0.4,1,1),("tome_ice_shard",0.5,1,1),("tome_frost_armor",0.4,1,1),("glow_ink",1,2,5),("empty_flask",1,3,8),("book_runes",0.4,1,1),("rune_stone",0.3,1,1)],["book","quest"],gold=800)
FAIR_STOCK = [("willow_leaf",0.06,1,1),("willow_bark",0.1,1,1),("honey",1,3,6),("blekitnik",0.8,1,3),("wine",0.8,2,4),("cheese",1,2,5),("bread",1,4,8),("healing_potion",1,2,4),("antidote",0.7,1,2),
              ("elixir_awareness",0.5,1,1),("amber_amulet",0.5,1,1),("dark_cloak",0.4,1,1),("fur_cloak",0.5,1,1),("elven_cloak",0.15,1,1),
              ("rune_stone",0.6,1,2),("lanar_fragment",0.35,1,1),("spellbook_random",0.25,1,1),("repair_kit",0.6,1,2),("lamp_oil",0.6,1,3)]
shop("fair","Kram jarmarczny",FAIR_STOCK,["food","ingredient"],priceMod=1.0,restock=7,gold=500)
shop("fair_tobiasz","Kram Tobiasza",FAIR_STOCK+[("steel_dagger",0.6,1,1),("studded_leather",0.5,1,1),("short_bow",0.5,1,1)],["food","ingredient","weapon","armor"],priceMod=0.8,restock=7,gold=700)
shop("travel_merchant","Wędrowny kupiec",[("ration",1,4,10),("healing_potion",0.7,1,3),("bandage",1,2,6),("arrows",0.7,10,30),("torch",0.8,1,4),("fur_cloak",0.3,1,1),("antidote",0.5,1,2),("water",1,3,8),("horse_feed",0.5,3,8),("lanar_fragment",0.1,1,1),("lamp_oil",0.5,1,3),("repair_kit",0.3,1,1)],[],priceMod=1.2,gold=250)
# Dopisuj księgi na końcu, żeby nie zmieniać losowań dotychczasowego towaru.
ALCHEMY_BOOK_STOCK = {
    "alchemist": [("field_medicine",0.32),("expedition",0.20),("antidotes",0.18),("sedatives",0.25),
                  ("night_work",0.18),("plant_poisons",0.12),("mining",0.12),("combustion",0.22),("wards",0.12)],
    "alchemist_guild": [("field_medicine",0.45),("antidotes",0.30),("venoms",0.25),("mining",0.45),
                        ("combustion",0.42),("wards",0.35),("dragon_brews",0.25)],
    "herbalist": [("field_medicine",0.55),("sedatives",0.40),("antidotes",0.18)],
    "academy": [("dreams",0.30),("night_work",0.40),("antidotes",0.30),("extremes",0.30),
                ("elemental_focus",0.30),("dragon_essences",0.24)],
    "smuggler": [("illusions",0.52),("mykari",0.30),("plant_poisons",0.22)],
    "desert": [("expedition",0.27),("elemental_focus",0.45),("venoms",0.20)],
    "travel_merchant": [("field_medicine",0.15),("expedition",0.12),("sedatives",0.10)],
    "fair": [("field_medicine",0.20),("expedition",0.16),("night_work",0.12),("sedatives",0.10)],
    "fair_tobiasz": [("field_medicine",0.20),("expedition",0.16),("night_work",0.12),("sedatives",0.10)],
}
for merchant in S:
    for suffix, chance in ALCHEMY_BOOK_STOCK.get(merchant["id"], []):
        merchant["stock"].append({"item":"book_alchemy_" + suffix,"chance":chance,"min":1,"max":1})
write("shops", S)

# ---------------- spotkania w drodze
E = []
# must – skład gwarantowany (np. łucznik w bandzie zbójów): te istoty pojawiają się zawsze, resztę losuje się z monsters
def enc(id, name, text, type="fight", biomes=None, routes=None, kingdoms=None, monsters=None, mn=1, mx=3, weight=1.0, minDanger=0, loot=None, script=None, reqFlag=None, options=None, months=None, must=None, links=None, weather=None):
    E.append(clean({"id":id,"name":name,"text":text,"type":type,"must":must,"biomes":biomes or [],"routeTypes":routes or [],"routeLinks":links,"kingdoms":kingdoms or [],"monsters":monsters or {},"minCount":mn,"maxCount":mx,"weight":weight,"minDanger":minDanger,"loot":[{"item":i,"chance":c,"min":a,"max":b} for i,c,a,b in (loot or [])],"script":script,"reqFlag":reqFlag,"options":options or [],"seasonMonths":months or [],"weather":weather}))
def O(text, act, cond=None): return clean({"text":text,"act":act,"cond":cond})
LAND = ["road","trail","wild","pass"]
enc("wolves","Wataha wilków","Z zarośli wyłaniają się wilki. Pochylone łby, wyszczerzone kły.","fight",["forest","pine_forest","deep_forest","plains","hills","tundra","heath","mountains"],LAND,monsters={"wolf":1},mn=2,mx=4,weight=3)
enc("bandits","Zbóje na trakcie","Kilku obdartych ludzi zagradza drogę. „Widzisz tamten wóz z pękniętą osią? Jego właściciel też nie chciał płacić. Dwadzieścia pięć talorów i jedziesz dalej w jednym kawałku.”","toll",["plains","forest","hills","golden_forest","coast","steppe","savanna","deep_forest"],["road","trail"],monsters={"bandit":2,"bandit_archer":1},mn=2,mx=4,weight=3,must={"bandit_archer":1},options=[O("Zapłać 25 talorów okupu","pay:25"),O("Walcz!","fight"),O("Zastrasz ich (Siła)","check:sila:70:msg:Zbóje rozstępują się przed tobą.|fight"),O("Wymknij się (Przetrwanie)","evade")])
enc("goblins","Goblińska banda","Piskliwe wrzaski i świst strzał. Gobliny!","fight",["steppe","savanna","desert"],LAND,monsters={"goblin":3,"goblin_archer":1},mn=3,mx=5,weight=3,must={"goblin_archer":1})
enc("ember_shaman","Szaman Krwawych Piór","Nad trawą unosi się dym. Goblin w pióropuszu z kurhańca zawodzi nad ogniskiem, a jego banda już sięga po broń.","fight",["savanna","steppe","desert"],LAND,kingdoms=["antryian"],monsters={"goblin":3,"goblin_archer":1,"goblin_shaman":1},mn=3,mx=5,weight=1.5,minDanger=2,must={"goblin_shaman":1})
enc("blood_feathers","Jeźdźcy Krwawych Piór","Tętent szponiastych nóg – gobliny na kurhańcach pędzą prosto na ciebie!","ambush",["savanna","steppe"],LAND,monsters={"krwawe_piora_rider":2,"goblin":1},mn=2,mx=3,weight=2,minDanger=2,must={"krwawe_piora_rider":1})
enc("murahin_shaman","Szaman stepu","Murahini prowadzą na łańcuchu olbrzymiego pająka. Za nimi idzie szaman z lodowym kosturem i rzędem flakonów na szyi.","fight",["steppe","highlands","eagle_mountains"],LAND,kingdoms=["antryian"],monsters={"murahin":2,"murahin_shaman":1,"giant_spider":1},mn=3,mx=4,weight=1.2,minDanger=3,must={"murahin_shaman":1,"giant_spider":1})
enc("murahini","Murahini","Barbarzyńcy z Wielkiego Stepu otaczają cię, uderzając bronią o tarcze.","fight",["steppe","highlands","eagle_mountains","plains"],LAND,kingdoms=["antryian"],monsters={"murahin":3,"spider_rider":0.4},mn=2,mx=4,weight=2,minDanger=2)
enc("undead_patrol","Patrol umarłych","Po trakcie ciągnie kolumna szkieletów. Pustymi oczodołami wpatrują się w ciebie.","fight",["corrupted","heath","forest","plains"],LAND,kingdoms=["galithia"],monsters={"skeleton":3,"ghoul":1,"skeleton_archer":1},mn=3,mx=5,weight=4,must={"skeleton_archer":1})
enc("cultists","Kultyści Kainera","Ludzie w szarych łachmanach odprawiają rytuał przy drodze. Na twój widok wyciągają noże.","fight",[],LAND,monsters={"kainer_cultist":2,"skeleton":1},mn=2,mx=4,weight=1,minDanger=2)
enc("swamp_terror","Coś w bagnie","Mgła gęstnieje. Kępy trzciny poruszają się, choć nie ma wiatru.","ambush",["swamp","ebony_swamp","marsh"],LAND,monsters={"torfun":1,"bog_leech":2},mn=1,mx=3,weight=3)
enc("scorpions","Olbrzymie skorpiony","Piasek się porusza – spod wydmy wychodzą skorpiony.","ambush",["desert","savanna","bone_valley"],LAND,monsters={"giant_scorpion":1},mn=1,mx=3,weight=3)
enc("sandstorm","Burza piaskowa","Horyzont ciemnieje. Burza piaskowa – a w niej coś żywego.","fight",["desert","bone_valley"],LAND,monsters={"piaskun":1},mn=1,mx=2,weight=2.5,minDanger=3,weather={"delay":120,"fatigue":20,"satiety":12,"difficulty":55})
enc("troll","Troll leśny","To, co {g:wziąłeś|wzięłaś} za omszały pień, otwiera oczy.","ambush",["forest","deep_forest","pine_forest"],LAND,monsters={"forest_troll":1},mn=1,mx=1,weight=1,minDanger=2)
enc("mountain_troll","Troll górski","Głaz nad szlakiem porusza się. Gdy osypują się z niego kamyki, widać dłonie.", "ambush",["mountains","eagle_mountains"],LAND,monsters={"mountain_troll":1},mn=1,mx=1,weight=1,minDanger=2)
enc("hasai_attack","Hasai","Śnieg eksploduje – dwugłowy biały wąż rzuca się na ciebie!","ambush",["eagle_mountains"],["wild","pass","trail"],monsters={"hasai":1},mn=1,mx=1,weight=1,minDanger=3)
enc("drimhar_hunters","Łowcy Drimharów","Olbrzymi w mamucich futrach wracają z polowania. Patrzą, czy jesteś zdobyczą, czy gościem.","event",["tundra","mountains"],LAND,links=["tessedorn|mglista_przelecz","tessedorn|grody_drimharow","tessedorn|gory_polnocne","grody_drimharow|gory_polnocne"],monsters={"drimhar_warrior":1},mn=1,mx=2,weight=1,options=[O("Pozdrów ich jak wojownik (Siła)","check:sila:80:xp:30,rep:galithia:1,msg:Olbrzym klepie cię w ramię tak mocno, że ledwo stoisz.|fight"),O("Ustąp im z drogi","msg:Olbrzymi przechodzą obok, śmiejąc się z twojej ostrożności.")])
enc("tessedorn_raiders","Najeźdźcy spod Tessedornu","Obok rozbitego wozu Drimharowie rozcinają worki z zapasami. Jeden z olbrzymów porzuca łup, podnosi okutą maczugę i zastępuje ci drogę.",
    "fight",links=["tessedorn|mglista_przelecz","tessedorn|grody_drimharow","tessedorn|gory_polnocne","grody_drimharow|gory_polnocne"],
    monsters={"drimhar_warrior":1,"mammoth_rider":0.3},mn=1,mx=2,weight=4)
enc("merchant","Wędrowny kupiec","Na poboczu stoi wóz kupiecki. Kupiec podnosi płachtę. „Szukasz racji albo opatrunku? Podejdź i zobacz, co wiozę.”","merchant",[],["road","trail"],weight=3)
enc("pilgrims","Pielgrzymi","Grupa pielgrzymów zmierza do świątyni. Dzielą się z tobą chlebem i nowinami.","rumor",[],["road"],weight=2,loot=[("bread",1,1,2)],script="lore:{rumor};faith:1")
enc("refugees","Rodzina na trakcie","Najmłodsze dziecko niesie pusty worek po mące. Starsza kobieta pyta, którędy do Walenhall. „W Lipowym Gaju dzieci od tygodni zasypiały przy głosach warty. W porcie może znajdziemy pracę i miejsce do spania.”","event",[],["road","trail"],kingdoms=["galithia"],weight=2,
    reqFlag="!flag:road_refugees_helped",
    options=[O("Weźcie dwie racje. W Walenhall pytajcie w porcie o pracę.","take:ration:2;flag:road_refugees_helped;rep:galithia:3;faith:2;xp:20;msg:Dziecko chowa racje do worka obiema rękami.","item:ration>=2"),
             O("Co widzieliście pod Lipowym Gajem?","reply:Kobieta poprawia dziecku chustę. „Zanim wyszliśmy, na palisadzie stali już sami nowi. Starzy nie wytrzymali – po drugiej stronie rozpoznawali sąsiadów.”"),
             O("Ruszaj dalej.","continue")])
enc("herbs","Zioła przy drodze","Zbaczasz na chwilę i znajdujesz kępę przydatnych ziół.","find",[],LAND,weight=2,loot=[("milk_root",0.7,1,3),("zimnica_leaf",0.5,1,2),("szarzyca_leaf",0.5,1,2),("wolfflower_petals",0.3,1,2)])
enc("abandoned_camp","Porzucony obóz","Zgaszone ognisko, rozprute juki. Ktoś uciekał w pośpiechu.","find",[],LAND,weight=1.5,loot=[("gold",0.8,5,25),("ration",0.6,1,3),("arrows",0.4,5,15),("healing_potion",0.2,1,1),("lanar_fragment",0.05,1,1)])
enc("storm","Burza","Niebo czernieje, wicher Buaana przewraca drzewa. Przez kilka godzin szukasz miejsca, w którym można przeczekać burzę, a mokre ubranie szybko odbiera ci siły.","weather",[],LAND,weight=2,months=[6,7],weather={"delay":360,"fatigue":28,"satiety":8,"difficulty":45})
enc("mud","Roztopy","Roztopy zamieniły drogę w błoto. Każdy krok wymaga wysiłku, a wozy grzęzną po osie.","weather",[],["road","trail"],weight=2,months=[0,1],weather={"delay":300,"fatigue":22,"difficulty":30})
enc("snowstorm","Zamieć","Zamieć Orillana zasypuje szlak. Trzeba znaleźć osłonę od wiatru i zachować ciepło do czasu, aż wróci widoczność.","weather",[],LAND,weight=2,months=[8,9],weather={"delay":480,"fatigue":34,"coldDamage":8,"difficulty":65})
enc("sea_storm","Sztorm","Fale przelewają się przez pokład. Pomagasz załodze zabezpieczyć ładunek, zanim kapitan schroni statek w zatoce.","weather",[],["sea"],weight=4,months=[6,7],weather={"delay":720,"fatigue":28,"energy":12,"difficulty":60})
enc("sea_dragon","Smok morski","Sztorm przewala fale przez pokład, a między nimi przesuwa się coś długiego i łuskowatego. Woda przy burcie zaczyna wrzeć. Marynarze krzyczą, że to smok – i że nie odpłynie, dopóki nie dostanie statku.","ambush",[],["sea"],monsters={"sea_dragon":1},mn=1,mx=1,weight=1.5,months=[6,7],links=["atelborn|amalren","szary_jezyk|wyspy_przekletych"])
enc("passing_sail","Żagiel na horyzoncie","Mijający statek podnosi banderę i odpowiada na pozdrowienie. Marynarz przy relingu twierdzi, że po samym kroju żagla poznał port, z którego płyną.","rumor",[],["sea"],weight=2,script="lore:{rumor}")
enc("floating_wreckage","Szczątki na wodzie","Bosman wypatruje desek i rozbitej beczki. Podpływacie na tyle blisko, żeby sięgnąć bosakiem.","find",[],["sea"],weight=1,loot=[("bandage",0.5,1,2),("salt",0.4,1,2)])
enc("sea_fog","Mgła na wodzie","Mgła zakrywa brzegi i horyzont. Kapitan zmniejsza prędkość i każe wsłuchiwać się w dźwięki przed dziobem.","weather",[],["sea"],weight=1,weather={"delay":120})
enc("pirates","Piraci","Na horyzoncie żagiel bez bandery. Abordaż!","fight",[],["sea"],monsters={"bandit":3,"bandit_archer":1},mn=3,mx=5,weight=1,minDanger=1,must={"bandit_archer":1})
enc("river_peace","Spokojny nurt","Łódź płynie spokojnie. Przewoźnik opowiada stare legendy.","rumor",[],["river"],weight=3,script="lore:{rumor}")
enc("inquisitors","Inkwizytorzy","Jeźdźcy w barwach świątynnych zagradzają drogę. „W imię pięciu bogów – stój, {g:heretyku|heretyczko}!”","toll",[],["road","trail"],monsters={"inquisitor":2},mn=1,mx=2,weight=0,options=[O("Zapłać grzywnę ({bribe:60})","fine:60;heresy:-30","bribe:60"),O("Nie mam tylu talorów.","reply:Inkwizytor zerka na twoją sakiewkę i kręci głową. „Bogowie nie targują się o skruchę. Przekonaj nas albo dobądź broni.”","!bribe:60"),O("Walcz!","fight"),O("Przekonaj ich o niewinności (Ogłada)","check:oglada:80:heresy:-15,msg:Inkwizytor odjeżdża, choć nie wygląda na przekonanego.|fight")])
# pościg (część 70): weight 0 – wybierane tylko przez Game.RollPursuit; skład, łapówka i próg próby liczy gra ({hunterbribe}, check:…:hunter, warunki hunter:*)
enc("bounty_hunters","Łowcy nagród","Na trakcie czeka ktoś w kapturze, z kuszą przewieszoną przez ramię. „Znam tę twarz z listu gończego. Mogę cię przyprowadzić żywego… albo wygodniej.”","toll",[],["road","trail","wild","pass"],monsters={"bounty_hunter":2},mn=1,mx=2,weight=0,options=[O("Przekup łowcę ({hunterbribe})","hunterbribe","hunter:afford"),O("Nie stać mnie na łapówkę ({hunterbribe}).","reply:Łowca zerka na twoją sakiewkę i uśmiecha się krzywo. „Za mało. Wolę nagrodę.”","hunter:poor"),O("To pomyłka (Ogłada)","check:oglada:hunter:msg:Łowca mruczy coś o pomyłce i odjeżdża.,defer:hunter_next_day:10|fight","hunter:can"),O("Walcz!","fight"),O("Uciekaj","evade")])
enc("paladin_pursuit","Paladyni korony","Z przeciwka nadjeżdżają jeźdźcy w białych tabardach z koroną na piersi. „W imieniu korony – stój, {g:królobójco|królobójczyni}!”","toll",[],["road","trail"],monsters={"paladin":2},mn=2,mx=2,weight=0,options=[O("Walcz!","fight"),O("Uciekaj","evade")])
enc("dragon_hunters","Łowcy Smoków","Obdarta grupa z sieciami i włóczniami zatrzymuje się na odpoczynek. Pokazują ci odłamek skały z Wichrowych Grzbietów. Twierdzą, że odłupał go smoczy pazur.","rumor",["jungle","mountains"],LAND,kingdoms=["mardania","antryian"],weight=1,reqFlag="!flag:dragon_peace;!flag:dragon_slain",script="lore:Łowcy Smoków mówią o Bormfarze Szalonym – jedynym, który przeżył spotkanie ze smokiem. Podobno pije teraz w Aethren.")
enc("mykari","Opętany wędrowiec","Człowiek idzie chwiejnym krokiem. Z jego ust sypie się szary pył – zarodniki!","fight",["savanna","steppe","desert"],LAND,monsters={"mykari_host":1},mn=1,mx=1,weight=0.5,minDanger=3,links=["veymark|bastion_sepow","veymark|brama_wisielcow","veymark|dolina_kosci","bastion_sepow|szary_jezyk","bastion_sepow|barin_amal"])
enc("wyvern","Cień nad drzewami","Nad koronami drzew przesuwa się skrzydlaty cień. Słychać suchy grzechot – jak tysiąc kości w worku. Wywerna cię usłyszała.","ambush",["jungle","mountains","rainforest"],LAND,monsters={"wywerna":1},mn=1,mx=1,weight=1.2,minDanger=3)
enc("morgras_patrol","Patrol morgrasów","Ziemia drży, a z rozpadliny wyłaniają się ślepe łby warguli. Na ich grzbietach siedzą szarzy wojownicy z buzdyganami.","fight",["volcanic","mountains"],LAND,kingdoms=["galithia","antryian"],monsters={"morgras_rider":1,"morgras":2},mn=2,mx=3,weight=1.5,minDanger=3,must={"morgras_rider":1})
enc("zombie_horde","Zataczający się tłum","Smród dociera do ciebie, zanim ich zobaczysz. Zwłoki w strzępach chłopskich koszul wloką się traktem prosto na ciebie.","fight",["corrupted","heath"],LAND,kingdoms=["galithia"],monsters={"zombie":3,"ghoul":0.5},mn=3,mx=6,weight=2.5)
enc("cult_hunters","Psy kultu","Ujadanie, a potem pochodnie. Kultyści Kainera puścili po twoich śladach wygłodzone ogary.","ambush",["corrupted","heath","plains","forest"],LAND,kingdoms=["galithia"],monsters={"bloodhound":2,"kainer_cultist":1},mn=2,mx=4,weight=1.5,minDanger=2,must={"kainer_cultist":1})
enc("bloodsuckers","Chmara krwiopijców","Nad bagnem unosi się bzycząca chmura. Coś boleśnie wbija się w kark – i nie jest samo.","fight",["marsh","swamp","ebony_swamp"],LAND,monsters={"krwiopij":1},mn=3,mx=6,weight=2)
write("encounters", E)

C = [
 {"id":"hunt_wolves","type":"hunt","title":"Plaga wilków","text":"Wilki porywają owce i psy. Do ubicia: {count}. Płacimy {reward}.","targets":["wolf"],"minCount":3,"maxCount":6,"rewardPer":8,"xp":40,"kingdoms":["ligort","galithia"]},
 {"id":"hunt_bandits","type":"hunt","title":"Zbóje na trakcie","text":"Zbóje napadają kupców. Rozpraw się z {count} z nich. Nagroda: {reward}.","targets":["bandit"],"minCount":3,"maxCount":5,"rewardPer":14,"xp":60},
 {"id":"hunt_torfun","type":"hunt","title":"Torfuny z moczarów","text":"Skup torfu płaci za ubite torfuny – bagniarze chcą kopać bez oglądania się za siebie. Kupcy wypłacą {reward} za sztuk: {count}.","targets":["torfun"],"minCount":1,"maxCount":3,"rewardPer":35,"xp":90,"kingdoms":["ligort"],"minLevel":3},
 {"id":"hunt_undead","type":"hunt","title":"Umarli u bram","text":"Dowódca warty szuka pomocy przy rozbijaniu patroli umarłych. Do zniszczenia: {count}. Zapłata: {reward}.","targets":["skeleton","ghoul"],"minCount":4,"maxCount":8,"rewardPer":12,"xp":70,"kingdoms":["galithia"]},
 {"id":"hunt_goblins","type":"hunt","title":"Gobliny","text":"Gobliny znów napadają karawany. Do ubicia: {count}. Nagroda: {reward}.","targets":["goblin"],"minCount":4,"maxCount":8,"rewardPer":7,"xp":50,"kingdoms":["antryian"]},
 {"id":"hunt_scorpions","type":"hunt","title":"Skorpiony przy studniach","text":"Olbrzymie skorpiony gnieżdżą się przy studniach. Do ubicia: {count}. Nagroda: {reward}.","targets":["giant_scorpion"],"minCount":2,"maxCount":4,"rewardPer":20,"xp":70,"kingdoms":["antryian"],"minLevel":3},
 {"id":"hunt_spiders","type":"hunt","title":"Pająki w lesie","text":"Drwale boją się wchodzić do lasu. Olbrzymie pająki do ubicia: {count}. Nagroda: {reward}.","targets":["giant_spider"],"minCount":3,"maxCount":5,"rewardPer":12,"xp":50,"kingdoms":["ligort","mardania"]},
 {"id":"hunt_bies","type":"hunt","title":"Bies","text":"Nocą coś drapie w drzwi. Kapłan mówi, że to bies. Do zgładzenia: {count}. Nagroda: {reward}.","targets":["bies"],"minCount":1,"maxCount":1,"rewardPer":40,"xp":80,"minLevel":4},
 {"id":"gather_herbs","type":"gather","title":"Zioła dla uzdrowiciela","text":"Uzdrowiciel potrzebuje: {target} ×{count}. Płaci {reward}.","targets":["milk_root","zimnica_leaf","szarzyca_leaf"],"minCount":4,"maxCount":8,"rewardPer":7},
 {"id":"gather_rare","type":"gather","title":"Składniki dla alchemika","text":"Alchemik kupi: {target} ×{count}. Zapłaci {reward}.","targets":["spider_venom_gland","bat_eye","wolf_pelt","kurhaniec_fat","snail_slime","zastojnica_spores"],"minCount":2,"maxCount":4,"rewardPer":18,"xp":40},
 {"id":"gather_coastal_salt","type":"gather","title":"Sól dla rybaków","text":"Rybacy potrzebują soli do następnego połowu. Przynieś z wybrzeża sól: {count}. Zapłata: {reward}.","targets":["salt"],"minCount":2,"maxCount":4,"rewardPer":7,"kingdoms":["mardania"]},
 {"id":"gather_meat","type":"gather","title":"Mięso na zimę","text":"Karczma potrzebuje surowego mięsa na zimę. Sztuk: {count}. Zapłata: {reward}.","targets":["raw_meat"],"minCount":4,"maxCount":8,"rewardPer":5,"xp":20},
 # polowania na istoty z okolicy tablicy – cel, liczba, nagroda i tekst dobierane w grze (Game.GenerateContracts)
 {"id":"hunt_local","type":"hunt","title":"","text":"","targets":[],"minCount":1,"maxCount":1,"rewardPer":0,"xp":0},
 # trudne polowania od 10. poziomu postaci (silniejsze istoty, więcej sztuk, kilka rodzajów; tylko istoty, które się odradzają – bez bossów z zadań) – dobierane w grze (Game.MakeHardContract)
 {"id":"hunt_hard","type":"hunt","title":"","text":"","targets":[],"minCount":1,"maxCount":1,"rewardPer":0,"xp":0},
 {"id":"deliver","type":"deliver","title":"Przesyłka – {dest}","text":"Zapieczętowana paczka do rąk własnych. Adresat: {recipient} ({dest}). Zapłata przy odbiorze: {reward}.","rewardPer":15,"xp":40}
]
write("contracts", C)

# Święta doroczne (kalendarz z wiki: Inne/Kalendarz, Wydarzenia/*, Lokacje/…/Kaldorn). W grze każde trwa tydzień (7 dni),
# żeby postać zdążyła dojechać i wziąć udział – w wiki niektóre trwają 1–3 dni. desc – krótki komunikat na początku święta,
# lore – opis do okna kalendarza, place – gdzie się odbywa, note – co czeka na postać (zadania, jarmark).
F = [
 {"id":"przebudzenie","color":"#8fd3ff","name":"Przebudzenie","desc":"Pierwszy tydzień roku i pory Vinriego – świat ponownie otwiera oczy. Czas zakazany dla przemocy i sądów.",
  "lore":"Pierwszy dzień roku i zarazem pierwszy dzień pory Vinriego. Uznawany za chwilę, w której świat ponownie „otwiera oczy”. W wielu kulturach to czas zakazany dla przemocy i sądów.",
  "place":"Cały Stary Kontynent","month":0,"dayFrom":1,"dayTo":7,"priceMod":0.9},
 {"id":"swieto_plonow","color":"#e8c15a","name":"Święto Plonów","desc":"Dożynki ku czci Pansusa – wielki jarmark w każdym mieście naraz, zawody z większymi nagrodami i tanie jadło.",
  "lore":"Powszechne święto zbiorów i zakończenia prac polowych, ku czci Pansusa. W całym regionie odbywają się dożynki, jarmarki i festyny, gromadzące mieszkańców wsi i przybyłych z miast kupców. Urządza się uczty z tegorocznych zbiorów, targi zboża i bydła, zawody i konkursy, a także zawiera umowy, narzeczeństwa i długoterminowe kontrakty handlowe.",
  "place":"Cały Stary Kontynent","note":"Jarmark w każdej osadzie z targiem naraz. Zawody mają większe nagrody, a zwycięzca dostaje dożynkowy wianuszek.",
  "month":5,"dayFrom":15,"dayTo":21,"priceMod":0.7},
 {"id":"swieto_mlota","color":"#e0773a","name":"Święto Młota","desc":"Krasnoludy Galithii czczą Młot Ostilgara – kuźnie Durvanu są otwarte dla wszystkich.",
  "lore":"Coroczna uroczystość cechów rzemieślniczych z Dzielnicy Dymnej w Durvanie, obchodzona od II Ery na pamiątkę miecza wykutego z rud wulkanu Kazallach. Procesja kowali niesie Młot Ostilgara przy akompaniamencie młotów uderzających o kowadła. Kuźnie otwierają bramy, mistrzowie pokazują swoje wyroby, a w Konkursie Siły śmiałkowie próbują unieść wielkie kowadło. Kapłani Tigarusa i Vinriego składają ofiary z popiołu i soli, a święto kończy uczta na placach Dzielnicy Dymnej.",
  "place":"Durvan i cała Galithia","note":"W Durvanie płatnerz Bram Miedzionity zaprasza chętnych na próbę przy kowadle.","noteCond":"!queststarted:sq_ancestors_hammer",
  "month":2,"dayFrom":10,"dayTo":16,"kingdom":"galithia","priceMod":0.85},
 {"id":"festiwal_zielonej_krwi","color":"#5fcf6a","name":"Festiwal Zielonej Krwi","desc":"Mardanie świętują swoją tożsamość – pieśni, bębny, taniec z ogniem i Chleb Przodków.",
  "lore":"Święto mardańskiej tożsamości, pamięci i wspólnoty, obchodzone w Dolnej Tarczy, dzielnicy Kentrahs. „Zielona Krew” to symbol życia przelanego za wolność. Dzielnica śpiewa pieśni w dawnym języku Mardanów przy bębnach, młodzi tańczą z ogniem wokół płonącego wieńca, a rodziny dzielą się Chlebem Przodków. Zielone wstążki wiąże się na rękach i domach. Ofiary z krwi są zakazane, więc składa się chleb i zioła – „zieloną krew ziemi”. Straż obsadza granice dzielnicy, bo dawniej dochodziło do napięć z elficką społecznością.",
  "place":"Kentrahs i cała Mardania","month":3,"dayFrom":20,"dayTo":26,"kingdom":"mardania","priceMod":0.9},
 {"id":"festiwal_lowiecki","color":"#c08a52","name":"Festiwal Łowiecki","desc":"Ligort zaczyna jesień polowaniem i turniejem – rycerze ruszają w lasy, a Kaldorn szykuje ucztę.",
  "lore":"Zaczyna się pierwszego dnia jesieni, w porze Buaana. To połączenie polowania i rycerskiego turnieju: rycerze i szlachta urządzają wielką pogoń w okolicznych lasach, a zdobycz staje się głównym daniem uczty. Towarzyszą temu pieśni, walki na arenie Amfiteatru w Kaldornie i występy bardów. Ostatniego dnia schwytane bestie – wilki, niedźwiedzie, a czasem nawet trolle leśne – wypuszcza się do walki z najdzielniejszymi rycerzami. Łucznicy z Zielonej Grani co roku przyjeżdżają na zawody strzeleckie i często je wygrywają.",
  "place":"Kaldorn i cały Ligort","note":"W Kaldornie łowca z Zielonej Grani szuka kogoś, kto zapoluje na prastarego trolla w Bezkresnej Puszczy.","noteCond":"!queststarted:sq_great_hunt",
  "month":6,"dayFrom":1,"dayTo":7,"kingdom":"ligort","priceMod":0.85}
]
write("festivals", F)
