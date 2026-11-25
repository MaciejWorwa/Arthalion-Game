# Gobliński świecidełek jako waluta i świecące grzyby (część 59): dane wspólne dla gen_post.py i ręcznych poprawek JSON.
# Gnyk Błyskotnik (goblin_trader) – wędrowny goblin-zbieracz, sprzedaje tylko za świecidełka i niczego nie skupuje;
# targowanie w rozmowie to test Ogłady (Core/GameGoblins.cs). Świecący nalot spod olbrzymich grzybów – Core/GameMushrooms.cs.

SPEAKER = "Gnyk Błyskotnik"

ITEMS = [
    {"id": "mushroom_glow", "name": "Świecący nalot",
     "desc": "Fioletowo świecący nalot zeskrobany spod kapelusza olbrzymiego grzyba. Składnik świecących farb i atramentów – zastąpi płatki modrzenicy w Świetlistej Farbie albo organ migotnika w Atramencie Świetlnym.",
     "type": "ingredient", "value": 8, "weight": 0.05, "stack": 50, "rarity": "common", "mods": {}, "categories": ["Światło"], "tags": [], "light": 0, "wiki": "Alchemia"},
    {"id": "barrow_ring", "name": "Pierścień z kurhanu",
     "desc": "Valorański pierścień grobowy z poczerniałego srebra, wykopany przez gobliny z samego środka kurhanu. Zimny nawet w słońcu. Kto go nosi, lepiej znosi dotyk śmierci i widzi w mroku jak ci, którzy leżą pod ziemią.",
     "type": "armor", "value": 480, "weight": 0.05, "stack": 1, "slot": "ring", "rarity": "rare",
     "armor": {"armor": 0, "block": 0, "evasionPenalty": 0, "resist": {}}, "mods": {"resist_death": 0.2, "darkvision": 1, "wola": 1},
     "categories": [], "tags": [], "light": 0, "wiki": "Wzgórza Kurhanów"},
]

ITEM_PATCH = {
    "goblin_trinket": {"desc": "Mosiężny guzik, okruch szkła, wygięta blaszka – wszystko, co lśni. Dla goblinów to waluta: płacą nimi między sobą i niosą je w darze Wielkiemu Sępowi."},
}

MONSTERS = [
    {"id": "goblin_trader", "name": SPEAKER,
     "desc": "Goblin-zbieracz z tobołem większym od siebie. Rozkopuje kurhany i smocze kości, obdziera porzucone wozy i handluje tylko za świecidełka – złoto, mówi, nie błyszczy tak ładnie.",
     "level": 4, "hp": 40, "attack": {"min": 3, "max": 7, "type": "cut"}, "acc": 72, "evasion": 14, "armor": 1, "speed": 110, "sight": 8,
     "ai": "neutral", "tags": ["humanoid", "coward", "unique"],
     "loot": [{"item": "goblin_trinket", "chance": 1, "min": 4, "max": 8}, {"item": "lockpick", "chance": 0.6, "min": 1, "max": 3}, {"item": "rune_stone", "chance": 0.4, "min": 1, "max": 1}],
     "xp": 45, "resist": {}, "abilities": [], "abilityChance": 0.25, "onHit": [], "gold": 0, "nightOnly": False, "fullMoonOnly": False,
     "camouflage": False, "ranged": 0, "summons": [], "scale": 1.0, "light": 0, "wiki": "Krwawe Pióra", "dialogue": "dlg_goblin_trader"},
]

# cena w świecidełkach (przed targowaniem); świecidełek u zwykłego kupca jest wart 2 talary, więc u Gnyka wychodzi taniej niż w mieście
_STOCK = [
    ("lockpick", 0.9, 2, 5, 1), ("repair_kit", 0.5, 1, 2, 3), ("greater_healing_potion", 0.6, 1, 2, 6), ("flash_bomb", 0.6, 1, 2, 5),
    ("illusion_smoke", 0.4, 1, 1, 5), ("rune_stone", 0.7, 1, 3, 3), ("silver_ring", 0.5, 1, 1, 6), ("amber_amulet", 0.4, 1, 1, 8),
    ("red_dragon_scale", 0.3, 1, 1, 10), ("prophetic_dream", 0.35, 1, 1, 20), ("echo_past", 0.25, 1, 1, 18),
    ("ring_vigor", 0.2, 1, 1, 18), ("ring_focus", 0.2, 1, 1, 19), ("ring_shadow", 0.2, 1, 1, 18), ("rune_blood", 0.15, 1, 1, 18),
    ("lanar_fragment", 0.2, 1, 1, 25), ("steppe_bow", 0.12, 1, 1, 28), ("wraith_shroud", 0.15, 1, 1, 30), ("night_wanderer_ring", 0.1, 1, 1, 40),
]
SHOPS = [
    {"id": "goblin_trader", "name": "Tobół Gnyka", "stock": [{"item": i, "chance": c, "min": a, "max": b, "price": p} for i, c, a, b, p in _STOCK],
     "buysTypes": [], "priceMod": 1.0, "buyMod": 0.0, "restockDays": 7, "gold": 0, "currency": "goblin_trinket"},
]

BARROW_RING_PRICE = 35


def _o(text, nxt, cond=None, act=None):
    o = {"text": text, "next": nxt}
    if cond: o["cond"] = cond
    if act: o["act"] = act
    o["once"] = False
    return o


def _n(nid, text, options, alts=None, returnText=None):
    n = {"id": nid, "text": text, "options": options, "speaker": SPEAKER}
    if alts: n["alts"] = [{"cond": c, "text": t} for c, t in alts]
    if returnText: n["returnText"] = returnText
    return n


_SHOP = "[Handel] Pokaż, co masz w tobole."
_MORE = "Jeszcze jedno…"
_BYE = "Bywaj."
_BACK = [_o(_SHOP, "end", act="shop:goblin_trader"), _o(_MORE, "start"), _o(_BYE, "end")]
P = "{goblin_price:%d}" % BARROW_RING_PRICE

DIALOGUES = [
    {"id": "dlg_goblin_trader", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Goblin w połatanym kubraku zrzuca z pleców tobół większy od siebie. Coś w nim brzęczy, coś grzechocze. „Stać! Ty nie bić! Gnyk nie walczyć – Gnyk handlować. Gnyk mieć rzeczy z grób, z kość, z wóz. Dobre rzeczy! Ty mieć świecidło?”",
           [_o(_SHOP, "end", act="shop:goblin_trader"),
            _o("[Ogłada – {goblin_haggle}] Za takie rupiecie? Spuść z ceny, to wrócę z całym workiem świecidełek.", "haggle", "!goblin_haggled", "goblin_haggle"),
            _o("Skąd masz te rzeczy?", "origin"),
            _o("Po co goblinom świecidełka?", "why"),
            _o("[Ogłada] A ten drugi worek? Ten, który trzymasz za plecami.", "secret", "oglada>=9;!flag:goblin_barrow_ring"),
            _o(_BYE, "end")],
           alts=[("goblin_haggled;var:goblin_haggle_tier=4", "Gnyk mruży oczy i mocniej ściska tobół. „Ty! Ty mówić, że Gnyk rzeczy to rupieć. Gnyk pamiętać. Teraz drożej – ale handlować można.”"),
                 ("goblin_haggled;var:goblin_haggle_tier<=2", "„Przyjaciel!” Gnyk szczerzy ostre ząbki. „Ty sprytny jak goblin. Gnyk dać tanio, jak obiecać. Ty mieć świecidło?”")],
           returnText="„Co jeszcze? Gnyk nie mieć cały dzień. No… mieć dużo dzień. Ale nie cały!”"),
        _n("haggle",
           "Gnyk mlaska i kręci głową. „Nie, nie, nie. Cena to cena. Gnyk nie głupi – Gnyk liczyć do dwadzieścia!” Pokazuje dziesięć palców, a potem jeszcze raz dziesięć. (Targowanie nieudane – {goblin_deal}.)",
           _BACK,
           alts=[("var:goblin_haggle_tier=1", "Gnyk mruga, drapie się za spiczastym uchem i nagle wybucha piskliwym śmiechem. „Ty sprytny! Ty gadać jak goblin! Dobra, dobra – dla ciebie Gnyk dać tanio. Bardzo tanio. Tylko nie mówić nikt, bo wszyscy chcieć tanio!” (Wielki sukces – {goblin_deal}.)"),
                 ("var:goblin_haggle_tier=2", "„Hmmm.” Gnyk długo żuje coś, czego lepiej nie oglądać. „Ty dużo gadać… ale ty mieć rację. Trochę taniej. Trochę!” (Targowanie udane – {goblin_deal}.)"),
                 ("var:goblin_haggle_tier=4", "Gnyk jeży się jak kot. „Rupieć?! Ty mówić, że Gnyk rzeczy to RUPIEĆ?! Gnyk kopać te rzeczy spod kurhan, spod kość, spod trup! Teraz drożej. Za obraza!” (Obraza – {goblin_deal}.)")]),
        _n("origin",
           "„Gnyk zbierać. Gnyk kopać.” Goblin wylicza na palcach. „Wzgórza Kurhanów – tam stary trup mieć pierścień i nie potrzebować. Dolina Kości – tam smok kość i kamień ze znaczek. Brama Wisielców – tam wóz kupca, a kupiec już… też nie potrzebować.” Wzrusza ramionami. „Krwawe Pióra brać czaszki. Gnyk brać resztę. Gnyk mądry.”",
           [_o(_MORE, "start"), _o(_BYE, "end")]),
        _n("why",
           "„Świecidło to świecidło! Każdy goblin chcieć. Wódz chcieć, szaman chcieć, a Wielki Sęp chcieć najbardziej.” Gnyk ścisza głos, rozgląda się i nagle urywa, jakby powiedział za dużo.",
           [_o("[Ogłada] Wielki Sęp? Mów śmiało, nikt nas tu nie słyszy.", "vulture_tip", "oglada>=7;!killed:great_vulture", "flag:vulture_tip;discover:bastion_sepow;vulture_quest"),
            _o("Wielki Sęp? Co z nim?", "vulture_refuse", "!oglada>=7;!killed:great_vulture", "discover:bastion_sepow;vulture_quest"),
            _o(_MORE, "start"), _o(_BYE, "end")],
           alts=[("killed:great_vulture", "„Świecidło to świecidło! Każdy goblin chcieć. Wódz chcieć, szaman chcieć… Wielki Sęp chcieć najbardziej. Chcieć.” Gnyk milknie i przygląda ci się spod oka. „Ktoś Sęp zabić. Teraz gniazdo puste i nikt nie wiedzieć, komu nosić dar.” Długa pauza. „Gnyk nic nie mówić. Gnyk nic nie widzieć.”")]),
        _n("vulture_tip",
           "Gnyk długo mierzy cię wzrokiem, potem kiwa głową. „Ty gadać jak goblin. Dobra.” Przysuwa się i szepcze: „Sęp siedzieć na najwyższa wieża w Bastion Sępów, tam gdzie dach nie ma. Gnyk nosić Sęp dar – i Sęp nie jeść Gnyk. Ty też tak móc. Trzy świecidło do gniazdo, i Sęp patrzeć, ale nie dziobać. Tylko nie ruszać gniazdo, jak on patrzeć. Skrzek ruszać. Skrzek teraz tylko jeden but.”",
           [_o(_MORE, "start"), _o(_BYE, "end")]),
        _n("vulture_refuse",
           "Gnyk cofa się o krok i szczerzy ząbki. „Gnyk nic nie mówić obcy. Ty gadać jak goblin – to Gnyk gadać. Ty gadać jak człowiek – Gnyk handlować i cicho.” Po chwili jednak mruczy pod nosem: „Sęp siedzieć na wieża w Bastion Sępów. To każdy goblin wiedzieć. Reszta – nie twoja sprawa.”",
           [_o(_MORE, "start"), _o(_BYE, "end")]),
        _n("secret",
           "Gnyk zamiera. Potem powoli, bardzo powoli wyciąga spod łachmanów zawiniątko i rozwija je na dłoni: pierścień z poczerniałego srebra, zimny, choć leżał przy ciele. „Z kurhan. Z sam środek, gdzie leżeć wódz Valoran. Trup trzymać go w zęby.” Goblin się wzdryga. „Gnyk nie lubić. Pierścień patrzeć. Ty chcieć? " + P + ". Mniej nie.”",
           [_o("Biorę. [" + P + "]", "secret_bought", "goblin_afford:%d" % BARROW_RING_PRICE, "goblin_buy:barrow_ring:%d;flag:goblin_barrow_ring" % BARROW_RING_PRICE),
            _o("Nie mam tylu świecidełek. Odłóż go dla mnie.", "secret_wait", "!goblin_afford:%d" % BARROW_RING_PRICE),
            _o("Zostaw go sobie.", "start")]),
        _n("secret_wait",
           "„Gnyk odłożyć. Gnyk nikomu nie pokazać.” Pierścień znika pod łachmanami. „Ty przynieść świecidło – ty dostać.”",
           [_o(_MORE, "start"), _o(_BYE, "end")]),
        _n("secret_bought",
           "Gnyk wpycha ci pierścień do ręki i wyciera dłonie o kubrak, jakby mu ulżyło. „Teraz on twój. On patrzeć na ciebie, nie na Gnyk.”",
           [_o(_MORE, "start"), _o(_BYE, "end")]),
    ]},
]

# Zadanie „Gniazdo Wielkiego Sępa” – rusza z kartki goblina (vulture_note) albo z rozmowy z Gnykiem (akcja DSL vulture_quest);
# kończy je zabranie czegokolwiek z gniazda (flaga vulture_nest_looted). Nagroda to tylko PD – skarb leży w gnieździe.
QUESTS = [{"id": "sq_great_vulture", "name": "Gniazdo Wielkiego Sępa", "desc": "Na szczycie najwyższej wieży Bastionu Sępów gnieździ się Wielki Sęp – olbrzymi rogodziób, któremu gobliny z Krwawych Piór znoszą suszone mięso i wszystko, co błyszczy. Jego gniazdo podobno pęka od skarbów.", "resolution": "Skarby z gniazda Wielkiego Sępa są twoje, a olbrzymi rogodziób niczego nie zauważył. Wciąż siedzi na wieży Bastionu i pilnuje pustego gniazda.", "resolutionVariants": [{"cond": "killed:great_vulture", "text": "Wielki Sęp nie żyje, a skarby z jego gniazda trafiły do twojego plecaka. Krwawe Pióra muszą sobie znaleźć nowego pana, któremu będą nosić dary."}, {"cond": "flag:vulture_caught", "text": "{g:Okradłeś|Okradłaś} gniazdo Wielkiego Sępa na jego oczach. Skarby są twoje – ale olbrzymi rogodziób zapamiętał złodzieja."}], "stages": [{"id": "nest", "text": "Zdobądź skarby z gniazda Wielkiego Sępa na szczycie wieży Bastionu Sępów. Sęp nie odda ich po dobroci – trzeba go pokonać albo okraść gniazdo tak, żeby niczego nie zauważył.", "objectives": [{"type": "flag", "target": "flag:vulture_nest_looted", "count": 1, "text": "Okradnij gniazdo Wielkiego Sępa"}], "marker": "bastion_sepow"}], "xp": 400, "gold": 0, "rewards": [], "main": False, "level": 11, "region": "antryian", "npcs": []}]

# Świecący nalot jako zamiennik w recepturach świetlnych (pierwsza grupa składników)
RECIPE_ALTS = {"glow_paint": "mushroom_glow", "glow_ink": "mushroom_glow"}


def apply(load, save):
    """Dopisuje dane do plików wygenerowanych wcześniej (wywoływane z gen_post.py)."""
    items = load("items")
    ids = {i["id"] for i in items}
    for i in ITEMS:
        if i["id"] not in ids: items.append(i)
    for i in items:
        i.update(ITEM_PATCH.get(i["id"], {}))
    save("items", items)
    for name, rows in (("monsters", MONSTERS), ("shops", SHOPS), ("dialogues", DIALOGUES), ("quests", QUESTS)):
        data = load(name)
        known = {x["id"] for x in data}
        data.extend(x for x in rows if x["id"] not in known)
        save(name, data)
    recipes = load("recipes")
    for r in recipes:
        alt = RECIPE_ALTS.get(r["id"])
        if alt and alt not in r["ingredients"][0]: r["ingredients"][0].append(alt)
    save("recipes", recipes)
