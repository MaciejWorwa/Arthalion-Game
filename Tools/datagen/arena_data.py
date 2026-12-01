# Część 79: Amfiteatr w Kaldornie – osobna lokacja (bez węzła na mapie świata), do której prowadzi brama w zachodniej części miasta.
# Drabinka dziesięciu walk u Mistrza Igrzysk (Core/GameArena.cs), a w czasie Festiwalu Łowieckiego trzy zawody: łucznicze,
# turniej rycerski i Próba Żywiołów. Przeciwnicy areny mają znacznik "arena": nie trafiają do bestiariusza, nie zostawiają łupów
# ani PD (nagrodę wypłaca Mistrz Igrzysk). Ich statystyki skaluje gra (GameArena.ArenaScaled), tu jest poziom bazowy.
# Dane wspólne dla gen_post.py i punktowych poprawek JSON (build_all.py bez --check nadpisałby ręczne poprawki).

LOC = "amfiteatr_kaldorn"
MASTER = "arena_master"
MEDIC = "arena_medic"


def _m(mid, name, desc, level, hp, amin, amax, atype, acc, eva, armor, speed=100, ai="aggressive", tags=(), abilities=(), chance=0.3,
       resist=None, onhit=None, ranged=0, projectile=None, summons=(), sprite=None, scale=1.0, color=None, sight=12):
    m = {"id": mid, "name": name, "desc": desc, "level": level, "hp": hp, "attack": {"min": amin, "max": amax, "type": atype},
         "acc": acc, "evasion": eva, "armor": armor, "speed": speed, "sight": sight, "ai": ai, "tags": list(tags) + ["arena"],
         "loot": [], "xp": 0, "resist": dict(resist or {}), "abilities": list(abilities), "abilityChance": chance,
         "onHit": list(onhit or []), "gold": 0, "nightOnly": False, "fullMoonOnly": False, "camouflage": False, "ranged": ranged,
         "summons": list(summons), "scale": scale, "light": 0}
    if projectile: m["projectile"] = projectile
    if color: m["color"] = color
    if sprite: m["sprite"] = sprite
    return m


MONSTERS = [
    # 1. Bójka z Podgrodzia
    _m("arena_brawler", "Bartold Kij", "Rębajło z karczm Podgrodzia. Wali pałką na odlew i rzadko trafia, ale jak trafi, to ziemia się chwieje.",
       2, 44, 3, 8, "blunt", 70, 6, 0, tags=("humanoid",), abilities=("power_strike",), chance=0.25),
    # 2. Wataha z Wilczych Borów
    _m("arena_wolf", "Wilk z klatki", "Wilk złapany w Wilczych Borach na Festiwal. Głodny i rozdrażniony klatką.",
       3, 24, 3, 7, "cut", 77, 12, 0, speed=125, tags=("beast", "pack"), chance=0.1, sprite="wolf"),
    _m("arena_wolf_alpha", "Basior z Wilczych Borów", "Przewodnik watahy, siwy na pysku. Gdy padnie, reszcie odechciewa się walki.",
       4, 36, 4, 9, "cut", 79, 12, 0, speed=125, tags=("beast", "pack"), abilities=("m_howl", "m_bleed_claws"), chance=0.3,
       sprite="wolf", scale=1.15, color="#c9c3bc"),
    # 3. Sieć i tarcza
    _m("arena_retiarius", "Jarost Sieciarz", "Zawodowy gladiator z siecią i trójzębem. Lekki, szybki, unika ciosów – i czeka, aż się zaplączesz.",
       5, 50, 5, 10, "pierce", 80, 16, 0, speed=110, tags=("humanoid",), abilities=("m_web", "hamstring"), chance=0.35),
    _m("arena_murmillo", "Dobran Tarczownik", "Brat Jarosta. Ciężka tarcza, krótki miecz i cierpliwość muru – osłania brata, dopóki ten zarzuca sieć.",
       5, 70, 5, 10, "cut", 76, 4, 4, speed=95, tags=("humanoid",), abilities=("shield_bash", "defensive_stance"), chance=0.3),
    # 4. Stary Grzmot
    _m("arena_bear", "Stary Grzmot", "Niedźwiedź z Bezkresnej Puszczy, ulubieniec trybun. Pół ucha stracił w walce z trollem, drugie pół – z poprzednim śmiałkiem.",
       6, 100, 9, 17, "cut", 77, 3, 2, tags=("beast", "solitary"), abilities=("m_bleed_claws", "m_bear_roar"), chance=0.3,
       sprite="bear", scale=1.25, color="#b49c88"),
    # 5. Łuczniczka
    _m("arena_archer", "Faelith Wiatrogon", "Elfka z Zielonej Grani, która zamiast zawodów strzeleckich wybrała piasek. Nie da się do siebie podejść i nie pozwala złapać tchu.",
       7, 70, 7, 12, "pierce", 84, 18, 1, speed=110, tags=("humanoid",), abilities=("m_crippling_shot", "double_shot", "aimed_shot"),
       chance=0.35, ranged=7, projectile="arrow"),
    # 6. Królowa Kokonów
    _m("arena_spider_queen", "Królowa Kokonów", "Olbrzymia pajęczyca z jaskiń pod Wilczymi Borami, większa niż koń. Pod odwłokiem nosi młode i wypuszcza je, gdy robi się gorąco.",
       8, 120, 8, 15, "pierce", 80, 8, 2, speed=105, tags=("beast", "darkvision"), abilities=("m_web", "m_poison_spit"), chance=0.3,
       resist={"poison": 0.5}, onhit=[{"status": "poison", "duration": 12, "chance": 0.35, "power": 1}], summons=("arena_spiderling",),
       sprite="giant_spider", scale=1.5, color="#e6dccf"),
    _m("arena_spiderling", "Pajęczy pomiot", "Młode Królowej Kokonów – wielkości psa i równie zajadłe.",
       2, 14, 3, 6, "pierce", 76, 12, 0, speed=120, tags=("beast",), chance=0.0,
       onhit=[{"status": "poison", "duration": 8, "chance": 0.3, "power": 1}], sprite="giant_spider", scale=0.7, color="#d8cfc2"),
    # 7. Mchobrody
    _m("arena_troll", "Mchobrody", "Troll leśny złowiony w sieci przez nagonkę z Festiwalu. Rany zarastają mu w oczach – chyba że je przypalić.",
       9, 155, 13, 23, "blunt", 76, 3, 3, speed=95, tags=("monster", "solitary"), abilities=("m_regrow", "m_hurl_rock", "m_stomp"), chance=0.3,
       resist={"fire": -0.4}, sprite="forest_troll", scale=1.15, color="#c8d4b0"),
    # 8. Rycerz
    _m("arena_knight", "Ser Otmar z Akademii Rycerskiej", "Nauczyciel szermierki z Akademii Rycerskiej, w pełnej płycie. Na arenę wychodzi, żeby przypomnieć uczniom, czym jest pokora.",
       11, 200, 13, 22, "cut", 84, 4, 8, speed=95, tags=("humanoid",), abilities=("charge", "shield_bash", "defensive_stance"), chance=0.3),
    # 9. Ognisty kapłan
    _m("arena_fire_priest", "Brat Żarogniew", "Kapłan Tigarusa, który przed każdym turniejem odprawia płomienne rytuały – i sam wychodzi na piasek, żeby sprawdzić, czy bóg go słucha.",
       12, 160, 10, 17, "fire", 82, 8, 2, tags=("humanoid", "caster"), abilities=("fire_bolt", "m_ember_feathers", "m_flame_ring"), chance=0.45,
       resist={"fire": 0.4, "ice": -0.25, "water": -0.2}),
    # 10. Mistrz Areny
    _m("arena_champion", "Ulryk Kruk, Mistrz Areny", "Od siedmiu lat nikt go nie pokonał. Zaczyna jak mur za tarczą; gdy krew poleje się na dobre, odrzuca tarczę i staje się burzą.",
       13, 240, 14, 24, "cut", 88, 10, 6, tags=("humanoid",), abilities=("defensive_stance", "shield_bash", "power_strike"), chance=0.35),
    # Festiwal Łowiecki – turniej rycerski (pieszy, na tępą broń)
    _m("arena_tourney_1", "Ser Dietmar od Jasnej Tarczy", "Rycerz z Kaldornu, który wygrywa cierpliwością: zasłania się i czeka na błąd.",
       8, 120, 9, 15, "blunt", 80, 4, 7, tags=("humanoid",), abilities=("defensive_stance", "shield_bash"), chance=0.3),
    _m("arena_tourney_2", "Ser Hartwin Głóg", "Rycerz z dwuręcznym mieczem turniejowym. Wolny, ale jego zamach przewraca konia.",
       9, 140, 13, 22, "blunt", 78, 3, 5, speed=90, tags=("humanoid",), abilities=("power_strike", "m_steel_whirl"), chance=0.3),
    _m("arena_tourney_3", "Ser Lubomir Orlik", "Ubiegłoroczny zwycięzca turnieju, wychowanek Akademii Rycerskiej. Szybki, szarżuje jak na koniu.",
       10, 150, 11, 19, "blunt", 84, 6, 6, tags=("humanoid",), abilities=("charge", "power_strike", "defensive_stance"), chance=0.3),
    # Festiwal Łowiecki – cele (nie walczą)
    _m("arena_target", "Słomiana tarcza", "Tarcza z plecionej słomy na drewnianym stojaku, z czerwonym kołem pośrodku.",
       1, 20, 1, 1, "blunt", 0, 0, 0, tags=("construct", "static"), chance=0.0),
    _m("arena_target_boar", "Drewniany dzik", "Dzik zbity z desek, przeciągany na linie przez pachołków z jednej strony piasku na drugą.",
       1, 30, 1, 1, "blunt", 0, 0, 0, tags=("construct", "static"), chance=0.0),
    _m("arena_chochol", "Słomiany chochoł", "Kukła ze słomy na saniach, ciągnięta przez piasek na linie. Pali się jak smolna szczapa.",
       1, 20, 1, 1, "blunt", 0, 0, 0, tags=("construct", "static"), chance=0.0, resist={"fire": -0.3}),
    _m("arena_chochol_wet", "Nasączony chochoł", "Chochoł wymoczony w rzece. Ogień ledwie go liże, za to mróz rozsadza go od środka.",
       1, 20, 1, 1, "blunt", 0, 0, 0, tags=("construct", "static"), chance=0.0, resist={"fire": 0.6, "ice": -0.3, "water": 0.4},
       sprite="arena_chochol", color="#9fb6d0"),
    _m("arena_chochol_iron", "Okuty chochoł", "Chochoł obity blachą. Ciosom się nie da, kamienie się od niego odbijają, ale błyskawica przechodzi przez żelazo jak przez wodę.",
       1, 32, 1, 1, "blunt", 0, 0, 0, tags=("construct", "static"), chance=0.0,
       resist={"earth": 0.4, "fire": 0.2, "air": -0.4, "cut": 0.6, "pierce": 0.6, "blunt": 0.4}, sprite="arena_chochol", color="#b4b8c2"),
]


def _ab(aid, name, desc, kind, target, rng, radius=0, cd=5, dmg_mult=1.0, damage=None, effects=(), self_effects=(), windup=0,
        projectile=None, hostile=True):
    a = {"id": aid, "name": name, "desc": desc, "kind": kind, "target": target, "range": rng, "radius": radius, "energy": 0, "strain": 0,
         "cooldown": cd, "reqLevel": 1, "dmgMult": dmg_mult, "heal": 0, "effects": list(effects), "selfEffects": list(self_effects),
         "passive": {}, "knockback": 0, "moveTo": 0, "sneakBonus": False, "price": 0, "hostileMagic": hostile}
    if damage: a["damage"] = damage
    if windup: a["windup"] = windup
    if projectile: a["projectile"] = projectile
    return a


ABILITIES = [
    _ab("m_bear_roar", "Ryk", "Niedźwiedź staje na tylnych łapach i ryczy tak, że drży piasek.", "spell", "self", 1, radius=2, cd=9,
        effects=[{"status": "fear", "duration": 2, "chance": 0.5, "power": 1}], hostile=False),
    _ab("m_steel_whirl", "Wir stali", "Szeroki zamach dookoła – zapowiada go obrót bioder. Kto stoi obok, dostaje.", "melee", "self", 1, radius=1, cd=6,
        damage={"min": 10, "max": 18, "type": "cut"}, windup=1, effects=[{"status": "bleed", "duration": 5, "chance": 0.4, "power": 1}]),
    _ab("m_crippling_shot", "Strzał w kolano", "Strzała w nogę – nie zabija, ale nie pozwala dogonić strzelca.", "ranged", "enemy", 7, cd=6, dmg_mult=0.7,
        effects=[{"status": "slow", "duration": 3, "chance": 0.75, "power": 1}], projectile="arrow"),
]


def _trinket(iid, name, desc, slot, mods, value):
    return {"id": iid, "name": name, "desc": desc, "type": "armor", "value": value, "weight": 0.1, "stack": 1, "slot": slot, "rarity": "rare",
            "armor": {"armor": 0, "block": 0, "evasionPenalty": 0, "resist": {}}, "mods": mods, "categories": [], "tags": ["unique"], "light": 0}


ITEMS = [
    _trinket("arena_champion_medal", "Medalion Mistrza Areny",
             "Złoty medalion z krukiem w wieńcu z dębowych liści – od stu lat zawiesza go na szyi ten, kto pokona Mistrza Areny w Kaldornie. Trybuny poznają go z daleka.",
             "amulet", {"hp": 15, "dmg_melee": 0.08, "stun_resist": 0.25}, 1200),
    _trinket("festival_golden_arrow", "Złota Strzała Festiwalu",
             "Grot ze złota na łańcuszku – nagroda zwycięzcy zawodów łuczniczych Festiwalu Łowieckiego. Elfy z Zielonej Grani mają ich całe pęki.",
             "amulet", {"crit": 3, "acc_ranged": 3, "dmg_ranged_distant": 0.15}, 450),
    _trinket("festival_tourney_ring", "Sygnet Turnieju Kaldornu",
             "Ciężki srebrny sygnet ze skrzyżowanymi mieczami – król wręcza go zwycięzcy pieszego turnieju na Festiwalu Łowieckim.",
             "ring", {"hp": 12, "skill_melee": 10, "dmg_melee": 0.05}, 450),
    _trinket("festival_flame_crystal", "Kryształ Próby Żywiołów",
             "Kryształ, w którym tli się iskra – nagroda kapłanów dla zwycięzcy Próby Żywiołów. Ciepły w dłoni, chłodny w myślach.",
             "ring", {"spell": 0.08, "energy": 10, "dmg_element_switch": 0.15}, 450),
]

NPCS = [
    {"id": MASTER, "name": "Gotfryd Zaręba", "title": "Mistrz Igrzysk", "race": "human", "role": "trainer",
     "desc": "Dawny Mistrz Areny, dziś zarządca Amfiteatru. Zapisuje śmiałków na walki, przyjmuje wpisowe i wypłaca wygrane – ma pamięć do twarzy i do długów.",
     "dialogue": "dlg_arena_master", "gender": "m", "teaches": [], "location": LOC},
    {"id": MEDIC, "name": "Halszka Sowa", "title": "Cyrulik Amfiteatru", "race": "human", "role": "herbalist",
     "desc": "Zszywa śmiałków po walkach od dwudziestu lat. Nie pyta, jak to się stało – widziała z trybun.",
     "dialogue": "dlg_arena_medic", "shop": "herbalist", "gender": "f", "teaches": [], "location": LOC},
]

LOCATION = {
    "id": LOC, "name": "Amfiteatr Kaldornu", "type": "wild", "kingdom": "ligort", "biome": "plains", "x": 1265, "y": 1498, "size": 1, "danger": 0,
    "features": [], "npcs": [], "monsters": {},
    "desc": "Wielki Amfiteatr z jasnego kamienia, zdobiony płaskorzeźbami bitew. Na trybunach mieszczą się tysiące widzów, a na piasku odbywają się turnieje i walki – z ludźmi i z bestiami.",
    "wiki": "Kaldorn", "races": ["human", "human", "elf", "gnome"], "god": "orillan", "hidden": True, "plants": [], "port": False, "bosses": [],
    "worldParent": "kaldorn",
}


def _o(text, nxt="end", cond=None, act=None):
    o = {"text": text, "next": nxt}
    if cond: o["cond"] = cond
    if act: o["act"] = act
    o["once"] = False
    return o


def _n(nid, text, options, act=None, alts=None, returnText=None):
    n = {"id": nid, "text": text, "options": options}
    if act: n["act"] = act
    if returnText: n["returnText"] = returnText
    if alts: n["alts"] = [{"cond": c, "text": t} for c, t in alts]
    return n


FEST = "festival:festiwal_lowiecki"

DIALOGUES = [
    {"id": "dlg_arena_master", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Przy stole pod sztandarami siedzi siwy mężczyzna z blizną przez całą brodę. Przed nim księga zapisów, sakwa i kałamarz. „{hello}. Gotfryd Zaręba, Mistrz Igrzysk. Chcesz popatrzeć z trybun czy stanąć na piasku?”",
           [_o("[Odbierz wygraną]", "paid", "arena_reward", "arena_reward"),
            _o("Chcę stanąć na piasku. (zapisy na walki)", "end", "!arena_reward", "arena"),
            _o("[Festiwal Łowiecki] Zapisz mnie na zawody.", "end", FEST + ";!arena_reward", "arena:festival"),
            _o("Jakie są zasady?", "rules"),
            _o("Kim jest Mistrz Areny?", "champion", "!arena_champion"),
            _o("Opowiedz o Amfiteatrze.", "place"),
            _o("Do zobaczenia.", "end")],
           alts=[("arena_champion", "Gotfryd wstaje, kiedy podchodzisz – a on nie wstaje dla nikogo poza królem. „{g:Mistrzu|Mistrzyni} Areny. Ławy jeszcze pamiętają tamten dzień. Co cię sprowadza?”"),
                 ("arena_reward", "Gotfryd już odlicza monety. „No proszę. Trybuny jeszcze krzyczą twoje imię. Wygrana czeka.”")],
           returnText="Gotfryd macza pióro w kałamarzu. „Coś jeszcze?”"),
        _n("rules",
           "„Proste. Płacisz wpisowe, a ja każę podnieść kratę Bramy Żywota – tunelem wychodzisz sam na piasek. Wygrasz – oddaję ci podwójnie, a do tego to, co należy się za odwagę. Walczy się po kolei: dziesięć walk, każda trudniejsza od poprzedniej. Kto przegra, może wrócić, kiedy rany się zagoją, i spróbować jeszcze raz – wpisowe płaci się od nowa. Kiedy zdobędziesz tytuł, możesz wrócić na piasek na darmowy pokaz bez nagród.”\n\n„Ludzi tu nie zabijamy: kto ma dość, rzuca broń i tyle. Bestie walczą do końca – one nie umieją się poddać. Ty też nie zginiesz. Kiedy opadniesz z sił, pachołkowie z oszczepami wchodzą na piasek, a Halszka cię zszywa. Tylko że wtedy {g:przegrałeś|przegrałaś}. Krata unosi się po walce – wygranej czy przegranej – i wracasz do przedsionka o własnych siłach.”\n\n„Co z bestii zostanie, idzie do rzeźni – na ucztę, nie do twojego worka. I jeszcze jedno: czary bez Znamienia przed całymi trybunami to proszenie się o kłopoty. Inkwizytor Marek lubi turnieje.”",
           [_o("A zawody na Festiwalu?", "festival"), _o("Wróćmy do rozmowy.", "start")]),
        _n("festival",
           "„Raz w roku, w pierwszym tygodniu Wichrznia, Festiwal Łowiecki. Wtedy na piasku są trzy zawody, każde raz na festiwal. Strzelanie do tarcz – tylko z łuku, elfy z Zielonej Grani wygrywają je od lat. Pieszy turniej rycerski na tępą broń – trzy walki pod rząd, bez czarów i bez strzał. I Próba Żywiołów dla tych, którzy noszą Znamię: kukły ciągnięte przez piasek, a ty masz je spalić, zamrozić albo roznieść, zanim dojadą.”\n\n„Wygrani dostają sakiewkę i trofeum, które da się nosić z dumą. I sławę – w Ligorcie pamięta się zwycięzców.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("champion",
           "„Ulryk Kruk. Siedem lat bez porażki.” Gotfryd przesuwa palcem po bliźnie. „To on mi to zrobił, kiedy byłem Mistrzem. Zaczyna jak mur – tarcza, cierpliwość, krótkie cięcia. Kiedy zrobi się gorąco, odrzuca tarczę i robi się z niego wiatr ze stali. Do niego się nie dochodzi od razu, tylko przez dziewięć walk przed nim.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("place",
           "„Amfiteatr stoi od czasów pierwszych królów. Płaskorzeźby na murach to bitwy Ligortu – oblężenie Kaldornu, wojna z krasnoludami, łowy na trolle. Turnieje są przy każdym większym święcie, a po nich uczta w ogrodach, aż do rana.”\n\n„Na Festiwal Łowiecki rycerze łapią w lasach bestie – wilki, niedźwiedzie, czasem trolla – i wypuszczają je tu, na piasek. Młodzi wojownicy dzień wcześniej odprawiają płomienne obrzędy Tigarusowi. Żeby wrócić z piasku na własnych nogach.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("paid",
           "Gotfryd wsuwa ci sakiewkę. „Uczciwie zarobione. Następna walka czeka – jak zechcesz.”",
           [_o("Zapisz mnie na następną.", "end", None, "arena"), _o("Wróćmy do rozmowy.", "start"), _o("Do zobaczenia.", "end")]),
    ]},
    {"id": "dlg_arena_medic", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Kobieta w zakrwawionym fartuchu płucze w misce igły i nici. „{hello}. Halszka. Jak coś krwawi, to do mnie. Jak coś odpadło – też do mnie, tylko szybciej.”",
           [_o("Opatrz mnie. ({arenaheal})", "patched", "arena_heal", "arena_heal"),
            _o("Nic mi nie jest.", "fine", "!arena_heal"),
            _o("Co masz na sprzedaż?", "end", None, "shop"),
            _o("Długo tu pracujesz?", "about"),
            _o("Bywaj.", "end")],
           returnText="Halszka wyciera ręce w fartuch. „Coś jeszcze?”"),
        _n("patched",
           "Halszka przemywa rany czymś, co szczypie jak osa, zszywa, co trzeba, i obwiązuje resztę. „Gotowe. Nie dziękuj – {g:zapłaciłeś|zapłaciłaś}.”",
           [_o("Wróćmy do rozmowy.", "start"), _o("Bywaj.", "end")]),
        _n("fine",
           "Halszka mierzy cię wzrokiem od stóp do głów. „Faktycznie, {g:cały|cała}. Na razie.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("about",
           "„Dwadzieścia lat. Zszywałam samego Gotfryda, kiedy Ulryk rozpłatał mu brodę. Najgorsi są ci, którzy wracają tego samego dnia. Rana się nie zagoi, jak nie dasz jej czasu – albo mojej igły.”",
           [_o("Wróćmy do rozmowy.", "start")]),
    ]},
]

# Saelor w Kaldornie: rozmowa o zawodach strzeleckich (opcja przed pożegnaniem)
SAELOR_OPTION = _o("Startujesz w zawodach w Amfiteatrze?", "arena_contest", FEST + ";loc:kaldorn")
SAELOR_NODE = _n("arena_contest",
                 "Saelor uśmiecha się po raz pierwszy. „Jak co roku. Tarcze ustawiają na piasku Amfiteatru, a pachołkowie ciągną na linie drewnianego dzika. Strzela się tylko z łuku, na czas – kto więcej strąci, ten wygrywa. Kusze zostawia się w przedsionku.”\n\n„Gotfryd Zaręba zapisuje chętnych. Jeśli mnie pokonasz, postawię ci Błękitnik. Nie bój się – jeszcze nikomu nie stawiałem.”",
                 [_o("Wróćmy do rozmowy.", "start")])

TEXTS = {
    # Kaldorn – kwestie mieszkańców
    "bark_loc_kaldorn_1": "W Amfiteatrze znowu ktoś wyszedł na Ulryka. Wynieśli go na tarczy.",
    "bark_loc_kaldorn_2": "Gotfryd Zaręba zapisuje śmiałków na walki. Ja tam wolę patrzeć z trybun.",
    "bark_loc_kaldorn_3": "Na Placu Pamięci nie wolno się śmiać w dzień pochodu milczenia. Pamiętaj.",
    "bark_loc_kaldorn_4": "Smołę z kotlarni czuć aż na zamku. Cały Kaldorn pachnie jak beczka.",
    "bark_loc_kaldorn_5": "Cech Myśliwych znowu się kłóci z Cechem Drwali o tę samą polanę.",
    # Amfiteatr – widzowie i obsługa (bez walki)
    "bark_loc_amfiteatr_kaldorn_1": "Stawiam dwa talory, że następny nie dotrwa do drugiego zamachu.",
    "bark_loc_amfiteatr_kaldorn_2": "Z tych ław widać najlepiej. Mój dziadek siadał tu jeszcze za starego króla.",
    "bark_loc_amfiteatr_kaldorn_3": "Pachołkowie znów grabią piasek. Pewnie krew po porannej walce.",
    "bark_loc_amfiteatr_kaldorn_4": "Ulryk Kruk siedem lat bez porażki. Albo bogowie go kochają, albo przekupił wszystkich.",
    "bark_loc_amfiteatr_kaldorn_5": "Wino z beczki po miedziaku, ale i tak najlepiej smakuje, jak niedźwiedź wychodzi.",
    "bark_loc_amfiteatr_kaldorn_6": "Mówią, że pod Bramą Bestii trzymają trolla. Słychać go w nocy.",
    "bark_loc_amfiteatr_kaldorn_7": "Na Festiwal będzie tu taki ścisk, że szpilki nie wetkniesz.",
    "bark_loc_amfiteatr_kaldorn_8": "Ty też walczysz? To powodzenia. Halszka szyje szybko, ale boli.",
    "bark_spectator_1": "Krwi i chleba!",
    "bark_spectator_2": "Kiedy następna walka?",
    "bark_spectator_3": "Patrz, to ten, co walczył wczoraj!",
    # Festiwal Łowiecki
    "bark_festival_festiwal_lowiecki_4": "W Amfiteatrze strzelają do tarcz, a jutro turniej rycerski. Gotfryd Zaręba jeszcze przyjmuje zapisy.",
    "bark_festival_festiwal_lowiecki_5": "Kapłani urządzają Próbę Żywiołów. Ogień, lód i piorun na jednym piasku – warto zobaczyć.",
    # wieści
    "rumor_kaldorn_1": "Ulryk Kruk jest Mistrzem Areny od siedmiu lat. Kto go pokona, dostaje złoty medalion z krukiem – i cały Ligort zna jego imię.",
    "rumor_kaldorn_1_if": "!arena_champion",
    "rumor_kaldorn_2": "{n:Słyszałem|Słyszałam}, że w Amfiteatrze ludzi się nie zabija – kto ma dość, rzuca broń. Bestie to co innego.",
    "rumor_kaldorn_3": "Nowy Mistrz Areny pokonał Ulryka Kruka. Gotfryd Zaręba podobno pierwszy raz od lat się uśmiechnął.",
    "rumor_kaldorn_3_if": "arena_champion",
    # okrzyki trybun w czasie walki (Core/GameArena.cs)
    "arena_cheer_1": "Bij go! Bij!",
    "arena_cheer_2": "Krwi! Krwi!",
    "arena_cheer_3": "Ruszaj się, nie stój jak słup!",
    "arena_cheer_4": "Postawiłem na ciebie całą wypłatę!",
    "arena_cheer_5": "Z lewej! Z lewej idzie!",
    "arena_cheer_6": "Tak się walczy! Jeszcze raz!",
    "arena_cheer_7": "Do przodu, tchórzu!",
    "arena_cheer_8": "Dobrze! Dobrze!",
    "arena_cheer_low_1": "Już po {g:nim|niej}! Pachołkowie, szykować oszczepy!",
    "arena_cheer_low_2": "Wstawaj! Nie zawiedź mnie teraz!",
    "arena_cheer_low_3": "Krwawi jak zarżnięty prosiak!",
    "arena_cheer_low_4": "Halszka, nici! Będzie szycie!",
    "arena_cheer_foe_low_1": "Jeszcze jeden cios! Dobij!",
    "arena_cheer_foe_low_2": "Pada! Zaraz padnie!",
    "arena_cheer_foe_low_3": "Koniec z nim! Koniec!",
}

# Zawody festiwalowe – rywale (wyniki losowane raz na rok z ziarna gry; GameArena.ArenaRivals)
# Dane w kodzie: imiona i przedziały wyników są częścią zasad zawodów.

STORY_KALDORN = []   # brama Amfiteatru powstaje w MapGen (BuildKaldornAmphitheater), nie jako obiekt fabularny


def apply_dialogues(dialogues):
    known = {d["id"] for d in dialogues}
    dialogues.extend(d for d in DIALOGUES if d["id"] not in known)
    for d in dialogues:
        if d["id"] != "dlg_hunter_saelor":
            continue
        nodes = {n["id"]: n for n in d["nodes"]}
        start = nodes.get("start")
        if start is not None and not any(o.get("next") == "arena_contest" for o in start["options"]):
            opts = start["options"]
            at = len(opts) - 1 if opts else 0
            opts.insert(at, dict(SAELOR_OPTION))
        if "arena_contest" not in nodes:
            d["nodes"].append(dict(SAELOR_NODE))


def apply(load, save):
    """Dopisuje dane areny do plików wygenerowanych wcześniej (wywoływane z gen_post.py)."""
    for name, rows in (("items", ITEMS), ("monsters", MONSTERS), ("npcs", NPCS), ("abilities", ABILITIES)):
        data = load(name)
        known = {x["id"] for x in data}
        data.extend(x for x in rows if x["id"] not in known)
        save(name, data)
    locs = load("locations")
    if not any(l["id"] == LOC for l in locs):
        locs.append(dict(LOCATION))
    save("locations", locs)
    dl = load("dialogues"); apply_dialogues(dl); save("dialogues", dl)
    texts = load("texts")
    for k, v in TEXTS.items():
        texts.setdefault(k, v)
    save("texts", texts)
