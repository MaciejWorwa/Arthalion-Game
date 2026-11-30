# Część 76: mistrzowskie rzemiosło – Ithrael Vaelir z Tharwernu (łuska wywerny, smocza łuska, runy mistrzowskie),
# Thrandur Kościarz z Grodów Drimharów (róg i kość) oraz dwa zadania: „Kły Prastarych” (Góry Północne, po zadaniu Skadry)
# i „Tablice Drakdornu” (Ruiny Drakdornu pod Doliną Kości, od 16. poziomu).
# Dane wspólne dla gen_post.py i punktowych poprawek JSON (build_all.py bez --check nadpisałby ręczne poprawki).

ITHRAEL = "smith_ithrael"
THRANDUR = "kosciarz_thrandur"
Q_BONES = "sq_bone_carver"
Q_RUNES = "sq_master_runes"
TROLL = "gnatozerca"
FORGE_HINT_MSG = "Nowe receptury do poznania widać w oknie kuźni (Rzemiosło → Kowalstwo)."
DRAGONS = ("red", "green", "blue", "white", "sea")
DRAGON_RECIPES = ";".join("recipe:f_" + c + "_dragon_armor" for c in DRAGONS)
ANY_DRAGON_SCALE = "|".join("item:" + c + "_dragon_scale" for c in DRAGONS)
DRAGONS_AWAKE = "flag:dragon_peace|flag:dragon_slain"
DRAGONS_JOURNAL = ("journal:Ithrael Vaelir o smokach (z lanarskich zapisów): czerwony – Kazallach, w Czasie Słońca. Zielony – Smocze Lasy, w nów. "
                   "Biały – Orle Góry, w Czasie Mrozu. Błękitny – Wichrowe Grzbiety, w pełnię, i tylko dla tych, z którymi zawarł pokój. "
                   "Morski – na morzu w Czasie Burz, na szlakach Atelborn–Amalren i Szary Język–Wyspy Przeklęte. "
                   "Smoki śpią, dopóki nie obudzi się jeden z nich. Nawet o właściwej porze trzeba mieć szczęście, a każdy jest ostatni ze swojego rodu.")
MASTER_RECIPES = ";".join("recipe:r_rune_master_" + e for e in ("fire", "ice", "air", "water", "earth"))
BONE_RECIPES = ";".join("recipe:" + r for r in ("f_bone_club", "f_bone_dagger", "f_bone_spear", "f_bone_axe", "f_horn_shield",
                                                 "f_horned_helm", "f_bone_armor"))

ITEMS = [
    {"id": "ancient_tusk", "name": "Prastary cios",
     "desc": "Cios mamuta tak stary, że kość pożółkła jak bursztyn i dzwoni pod palcem. Drimharowie biorą takie tylko z Cmentarzyska – od mamutów, które umarły same.",
     "type": "quest", "value": 0, "weight": 6.0, "stack": 1, "rarity": "rare", "mods": {}, "categories": [], "tags": [], "light": 0},
    {"id": "drakdorn_tablets", "name": "Tablice Smoczych Jeźdźców",
     "desc": "Trzy płyty z błękitnego kamienia, ciężkie jak kowadło. Glify układają się w kręgi wokół wyrytego serca smoka – Lanarowie zapisali tu, jak zamknąć w kamieniu moc smoczego serca.",
     "type": "quest", "value": 0, "weight": 8.0, "stack": 1, "rarity": "rare", "mods": {}, "categories": [], "tags": [], "light": 0},
]

MONSTERS = [
    {"id": TROLL, "name": "Gnatożerca",
     "desc": "Stary troll górski, szary jak lodowiec i porośnięty porostem. Rozłupuje mamucie kości dla szpiku. W intruzów, którzy trzymają się z daleka, ciska głazami spomiędzy szkieletów.",
     "level": 14, "hp": 290, "attack": {"min": 17, "max": 29, "type": "blunt"}, "acc": 80, "evasion": 3, "armor": 6, "speed": 95, "sight": 8,
     "ai": "aggressive", "tags": ["monster", "boss", "unique"],
     "loot": [{"item": "troll_hide", "chance": 1, "min": 1, "max": 2}, {"item": "mammoth_tusk", "chance": 1, "min": 1, "max": 2},
              {"item": "bone_shards", "chance": 1, "min": 3, "max": 6}],
     "xp": 650, "resist": {"ice": 0.4, "blunt": 0.1}, "abilities": ["m_regrow", "m_stomp", "m_hurl_rock"], "abilityChance": 0.35,
     "onHit": [], "gold": 0, "nightOnly": False, "fullMoonOnly": False, "camouflage": False, "ranged": 0, "summons": [],
     "scale": 1.3, "color": "#d8d0c0", "sprite": "mountain_troll", "deathScript": "flag:gnatozerca_dead", "light": 0, "wiki": "Troll"},
]

NPCS = [
    {"id": ITHRAEL, "name": "Ithrael Vaelir", "title": "Kowal z Tharwernu", "race": "elf", "role": "smith",
     "desc": "Elficki płatnerz z Tharwernu. Od trzydziestu lat kupuje od Łowców Smoków łuski i od trzydziestu lat mówi im, że to szkło.",
     "dialogue": "role_smith", "shop": "smith_tharwern", "gender": "m", "teaches": [], "location": "tharwern"},
    {"id": THRANDUR, "name": "Thrandur Kościarz", "title": "Rzeźbiarz kości klanu Rogatych Czaszek", "race": "drimhar", "role": "smith",
     "desc": "Drimhar o dłoniach białych od kostnego pyłu. Rzeźbi w rogu i kości broń, tarcze i zbroje klanu – i uczy tego tylko swoich.",
     "dialogue": "dlg_kosciarz_thrandur", "shop": "smith_drimhar", "gender": "m", "teaches": [], "location": "grody_drimharow"},
]


def _o(text, nxt="end", cond=None, act=None):
    o = {"text": text, "next": nxt}
    if cond: o["cond"] = cond
    if act: o["act"] = act
    o["once"] = False
    return o


def _n(nid, text, options, act=None, speaker=None, alts=None, returnText=None):
    n = {"id": nid, "text": text, "options": options}
    if act: n["act"] = act
    if speaker: n["speaker"] = speaker
    if returnText: n["returnText"] = returnText
    if alts: n["alts"] = [{"cond": c, "text": t} for c, t in alts]
    return n


RUMOR = [_n("rumor", "„{rumor}”", [_o("A coś jeszcze?", "rumor2"), _o("Wróćmy do rozmowy.", "start"), _o("Dzięki za wieści.", "end")]),
         _n("rumor2", "„{rumor}”", [_o("Wróćmy do rozmowy.", "start"), _o("Bywaj.", "end")])]

BONES_JOURNAL = "journal:Thrandur Kościarz z Grodów Drimharów nauczy mnie obrabiać róg i kość, jeśli przyniosę mu prastary cios z Cmentarzyska mamutów w Górach Północnych. W kościach zamieszkał troll – Gnatożerca."

DIALOGUES = [
    {"id": "dlg_kosciarz_thrandur", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Pod zadaszeniem z mamucich żeber siedzi olbrzym z nożem w dłoni i ciosem mamuta na kolanach. Biały pył osiada mu na brodzie. Nie podnosi wzroku. „Mów. Ręce mam zajęte, uszy nie.”",
           [_o("Co rzeźbisz?", "about"),
            _o("Nauczysz mnie obrabiać róg i kość?", "refuse", "!questdone:sq_skadra;!queststarted:" + Q_BONES),
            _o("Nauczysz mnie obrabiać róg i kość?", "offer", "questdone:sq_skadra;!queststarted:" + Q_BONES),
            _o("[Kły Prastarych] Mam prastary cios.", "reward", "quest:" + Q_BONES + ";item:ancient_tusk"),
            _o("Gdzie jest Cmentarzysko mamutów?", "where", "quest:" + Q_BONES + ";!item:ancient_tusk"),
            _o("Pokaż swoje wyroby.", "end", None, "shop:smith_drimhar"),
            _o("Czy mogę skorzystać z twojego warsztatu?", "forge", "questdone:" + Q_BONES),
            _o("Co słychać w grodach?", "rumor"),
            _o("Bywaj.", "end")],
           alts=[("questdone:" + Q_BONES, "Thrandur unosi nóż na powitanie, nie przerywając pracy. „Uczniu. Kość ci nie pękła? To dobrze. Mów.”"),
                 ("race:drimhar", "Olbrzym z nożem w dłoni podnosi oczy znad ciosu mamuta. „{g:Bracie|Siostro}. Siadaj, tylko nie na kościach – te są policzone.”")],
           returnText="Thrandur zdmuchuje pył z ciosu. „Jeszcze coś?”"),
        _n("about",
           "„Rękojeść dla syna Harka.” Obraca cios w palcach. „My nie zabijamy mamutów dla kości. Mamut, który odchodzi, idzie sam do Cmentarzyska w Górach Północnych i kładzie się obok przodków. Stamtąd bierzemy róg i kieł – po śmierci, nie przed. Kość, którą wziąłeś z żywego, pęka w pierwszej zimie.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("refuse",
           "Thrandur odkłada nóż. „Kości klanu nie są dla obcych. Skadra decyduje, kto siada przy naszym ogniu. Jak da słowo, przyjdź – wtedy porozmawiamy.”",
           [_o("Rozumiem.", "start")], act="flag:forgehint_bones"),
        _n("offer",
           "„Skadra ręczy za ciebie, więc pokażę.” Thrandur ociera ostrze o skórzany fartuch. „Ale z czego? Od pół roku nikt nie przyniósł mi kości z Cmentarzyska. W mamucich szkieletach zamieszkał troll – stary, szary jak lodowiec. Łupie prastare ciosy dla szpiku. Nazywamy go Gnatożercą.”\n\n„Przynieś mi jeden prastary cios – żółty jak bursztyn, nie biały. Wtedy nauczę cię wszystkiego: maczug, sztyletów, włóczni, toporów, tarcz, hełmów z rogów i zbroi z kłów. A troll… Jak go położysz, cały klan będzie pamiętał twoje imię.”",
           [_o("Przyniosę ci cios.", "end", None, "quest:" + Q_BONES + ";flag:forgehint_bones;discover:gory_polnocne;" + BONES_JOURNAL),
            _o("Nie teraz.", "start")]),
        _n("where",
           "„Góry Północne, na zachód od grodów. Szukaj miejsca z dala od ścieżek, gdzie ziemia jest biała od kości. Jak poczujesz zgniliznę i kredę, to legowisko Gnatożercy jest blisko.”",
           [_o("Rozumiem.", "start")]),
        _n("reward",
           "Thrandur bierze cios w obie dłonie, jakby trzymał dziecko. Długo przesuwa kciukiem po żółtej kości. „Prastary. Taki, jakich już nie ma.”",
           [_o("Gnatożerca nie żyje.", "reward_troll", "item:ancient_tusk;flag:gnatozerca_dead",
               "take:ancient_tusk;" + BONE_RECIPES + ";rep:galithia:4;xp:200;msg:" + FORGE_HINT_MSG),
            _o("Troll wciąż tam jest. Zabrałem cios, kiedy nie patrzył.", "reward_sneak", "item:ancient_tusk;!flag:gnatozerca_dead",
               "take:ancient_tusk;" + BONE_RECIPES + ";msg:" + FORGE_HINT_MSG)]),
        _n("reward_troll",
           "Thrandur wstaje i woła coś przez ramię w mowie olbrzymów. Spod zadaszeń wychodzą ludzie klanu i biją pięściami w piersi. „Cmentarzysko znów jest nasze.” Rozwija na ziemi skórę z wyrytymi wzorami. „Patrz uważnie. Róg prowadzisz wzdłuż włókna, kość w poprzek. Potem wybierz, co mam ci wyrzeźbić z tego, co już mam.”",
           [_o("Sztylet z kła mamuta.", "reward_done", None, "give:bone_dagger;complete:" + Q_BONES),
            _o("Hełm Rogatych Czaszek.", "reward_done", None, "give:horned_helm;complete:" + Q_BONES),
            _o("Maczugę z rogu oroxa.", "reward_done", None, "give:bone_club;complete:" + Q_BONES)]),
        _n("reward_sneak",
           "„Sprytnie. Ale kości wciąż leżą pod trollem.” Thrandur rozwija na ziemi skórę z wyrytymi wzorami. „Słowo to słowo. Patrz uważnie. Róg prowadzisz wzdłuż włókna, kość w poprzek. A jak będziesz kiedyś w górach z mocniejszą bronią – pamiętaj o Gnatożercy.”",
           [_o("Zapamiętam.", "start", None, "complete:" + Q_BONES)]),
        _n("reward_done",
           "Do zmierzchu Thrandur nie odkłada noża. Kiedy kończy, kładzie przed tobą gotowy wyrób, jeszcze ciepły od jego dłoni. „Nosi się dobrze. Kość pamięta zwierzę, z którego jest – szanuj ją, to ci się odwdzięczy.”",
           [_o("Dziękuję, mistrzu.", "start")]),
        _n("forge",
           "„Kowadło jest za skórami. Dla kości bardziej przyda ci się nóż i cierpliwość, ale kowadło też.”",
           [_o("[Kuźnia] Do roboty.", "end", None, "screen:forge"), _o("Może później.", "start")]),
    ] + RUMOR},
    {"id": "dlg_mammoth_graveyard", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Między głazami bieleją kości: żebra wielkie jak łuki bramy, czaszki z ciosami wbitymi w ziemię. Niektóre są białe, inne żółte jak bursztyn i tak stare, że porósł je porost. Pośrodku ktoś rozłupał kilka czaszek – na krawędziach widać ślady zębów.",
           [_o("[Kły Prastarych] Wyjmij z ziemi prastary cios.", "take", "quest:" + Q_BONES + ";!item:ancient_tusk"),
            _o("Odejdź.", "end")],
           alts=[("!flag:gnatozerca_dead", "Między głazami bieleją kości: żebra wielkie jak łuki bramy, czaszki z ciosami wbitymi w ziemię. Powietrze cuchnie zgnilizną i kredą. Gdzieś za szkieletami coś ciężkiego chrupie kość."),
                 ("flag:gnatozerca_dead", "Na Cmentarzysku mamutów jest cicho. Wiatr przesypuje kostny pył między żebrami wielkimi jak łuki bramy.")]),
        _n("take",
           "Kopiesz wokół najstarszego ciosu, aż zmarznięta ziemia puszcza. Kość jest ciężka jak belka i żółta jak bursztyn. Gdy ją unosisz, wydaje cichy dźwięk, jakby ktoś uderzył w dzwon pod wodą.",
           [_o("[Zabierz cios]", "end", None, "give:ancient_tusk;time:30;journal:Mam prastary cios z Cmentarzyska mamutów. Thrandur Kościarz czeka w Grodach Drimharów.")]),
    ]},
    {"id": "dlg_drakdorn_tablets", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "W ścianie z błękitnego kamienia wycięto niszę, a w niej trzy płyty pokryte glifami. Kręgi znaków otaczają wyryte serce smoka. Na posadzce przed niszą leżą łuski – tak stare, że rozsypują się pod butem.",
           [_o("[Tablice Drakdornu] Wyjmij płyty z niszy.", "take", "quest:" + Q_RUNES + ";!item:drakdorn_tablets;!flag:drakdorn_tablets_taken"),
            _o("Odejdź.", "end")],
           alts=[("flag:drakdorn_tablets_taken", "Nisza w błękitnej ścianie jest pusta. Na kamieniu zostały jaśniejsze ślady po trzech płytach.")]),
        _n("take",
           "Płyty są ciężkie jak kowadło. Gdy wyjmujesz ostatnią, glify na ścianie gasną jeden po drugim, jakby ktoś zdmuchiwał świece. Gdzieś w głębi ruin kamień ociera się o kamień.",
           [_o("[Zabierz tablice]", "end", None, "give:drakdorn_tablets;flag:drakdorn_tablets_taken;time:20;journal:Mam Tablice Smoczych Jeźdźców z Ruin Drakdornu. Ithrael Vaelir w Tharwernie umie je odczytać.")]),
    ]},
]

# Ithrael korzysta z dialogu kowala, a własne tematy ma pod jednym wejściem.
IS = "npc:" + ITHRAEL
SMITH_ALT = (IS, "Elf o dłoniach poznaczonych bliznami po oparzeniach podnosi wzrok znad kowadła. Na ścianie za nim wiszą łuski – szare, kruche, popękane. „Łowca smoków? Wszyscy są łowcami smoków. Mów, czego ci trzeba.”")
SMITH_NODES = [
    _n("ith_specialty", "Ithrael zdejmuje z haka rzemienny fartuch. „O co chcesz zapytać?”",
       [_o("Obrabiasz łuskę wywerny?", "ith_wyvern", "!recipe:f_wyvern_jacket"),
        _o("Bormfar mówi, że umiesz kuć smoczą łuskę.", "ith_dragon", "flag:forgehint_dragon;!recipe:f_red_dragon_armor"),
        _o("Kułeś kiedyś smoczą łuskę?", "ith_dragon", "!flag:forgehint_dragon;!recipe:f_red_dragon_armor"),
        _o("Gdzie szukać żywego smoka?", "ith_where", "flag:forgehint_dragon"),
        _o("Czy da się wyryć runę mocniejszą od lanarskich?", "ith_runes", "!queststarted:" + Q_RUNES + ";level>=16"),
        _o("Czy da się wyryć runę mocniejszą od lanarskich?", "ith_runes_young", "!queststarted:" + Q_RUNES + ";!level>=16"),
        _o("[Tablice Drakdornu] Mam tablice.", "ith_runes_done", "quest:" + Q_RUNES + ";item:drakdorn_tablets"),
        _o("Co z tablicami z Drakdornu?", "ith_runes_wait", "quest:" + Q_RUNES + ";!item:drakdorn_tablets"),
        _o("Wróćmy do rozmowy.", "start")]),
    _n("ith_wyvern",
       "Ithrael zdejmuje ze ściany łuskę wielkości dłoni. „Wywerna to nie smok, ale jej łuska jest prawdziwa i świeża – nie rozsypuje się jak te stare skorupy z gór. Naszyta jak dachówka na skórę daje kaftan lekki jak koszula. Przynieś mi jedną łuskę, a pokażę ci, jak ją nawiercić, żeby nie pękła.”",
       [_o("Mam łuskę. Pokaż mi wzór.", "ith_specialty", "item:wyvern_scale", "recipe:f_wyvern_jacket;msg:" + FORGE_HINT_MSG),
        _o("Poszukam łusek.", "ith_specialty")]),
    _n("ith_dragon",
       "Ithrael wskazuje ścianę pełną szarych, popękanych łusek. „Trzydzieści lat Łowcy Smoków przynoszą mi łuski z kości wygrzebanych w górach. Wszystkie wyglądają tak: wyschnięte, kruche jak łupek. Taka łuska nie zatrzyma nawet noża.”\n\n„Ale łuska zdjęta ze smoka, który jeszcze tydzień temu oddychał, jest żywa. Wiąże się z krwią tego samego smoka i ze skórą tak, że pracuje jak pancerz na bestii. Lanarowie kuli z niej zbroje dla swoich jeźdźców. Wzór znam – z ich rysunków. Nigdy nie miałem świeżej łuski, żeby go sprawdzić.”",
       [_o("Pokaż mi ten wzór. (600 talorów)", "ith_dragon_done", "gold>=600", "gold:-600;flag:forgehint_dragon;" + DRAGON_RECIPES + ";msg:" + FORGE_HINT_MSG),
        _o("Mam świeżą łuskę smoka. Zobacz sam.", "ith_dragon_scale", ANY_DRAGON_SCALE),
        _o("Jeszcze się zastanowię.", "ith_specialty")],
       alts=[("flag:forgehint_dragon", "Ithrael parska. „Bormfar. Ten szaleniec przynosi mi łuski od trzydziestu lat i za każdym razem mówię mu, że to szkło.” Wskazuje ścianę pełną szarych, popękanych łusek. „Bo to prawda: łuska z kości wygrzebanych w górach wysycha i kruszy się jak łupek.”\n\n„Ale łuska zdjęta ze smoka, który jeszcze tydzień temu oddychał, jest żywa. Wiąże się z krwią tego samego smoka i ze skórą tak, że pracuje jak pancerz na bestii. Lanarowie kuli z niej zbroje dla swoich jeźdźców. Wzór znam – z ich rysunków. Nigdy nie miałem świeżej łuski, żeby go sprawdzić.”")]),
    _n("ith_dragon_scale",
       "Ithrael bierze łuskę w dłonie i milknie. Długo obraca ją pod światło, stuka w nią paznokciem, przykłada do policzka. „Ciepła. Trzydzieści lat…” Oddaje ci ją ostrożnie, jakby była ze szkła. „Za to, że ją zobaczyłem, pokażę ci wzór za darmo. Tylko przynieś mi kiedyś gotową zbroję do obejrzenia.”",
       [_o("Umowa.", "ith_dragon_done", None, "flag:forgehint_dragon;" + DRAGON_RECIPES + ";msg:" + FORGE_HINT_MSG)]),
    _n("ith_dragon_done",
       "Ithrael rozkłada na stole kartę pokrytą lanarskimi znakami i własnymi notatkami. „Trzy łuski z jednego smoka, jego krew do zahartowania nitów i dwie dobre skóry. Krew i łuski muszą być z tej samej bestii – inaczej łuski się odkleją. I nie przegrzej ich: smocza łuska znosi żar, ale nie znosi pośpiechu. Mało kto da radę tak wykuć – musisz naprawdę znać się na rzeczy.”",
       [_o("Gdzie szukać żywego smoka?", "ith_where"),
        _o("Dziękuję, mistrzu.", "ith_specialty")]),
    # część 77: gdzie i kiedy pojawiają się smoki (warunki z Game.LandDragonWindow i spotkania „sea_dragon”)
    _n("ith_where",
       "„Żywego?” Ithrael śmieje się bez wesołości. „Od trzech er nikt nie widział żywego smoka – poza Bormfarem, a jemu nikt nie wierzy. Lanarowie pisali, że smoki zapadają w sen, kiedy nie mają czego strzec, i że budzą się wszystkie, kiedy obudzi się jeden. Ale zapisali też, gdzie ich jeźdźcy szukali smoków. I kiedy.”",
       [_o("Gdzie?", "ith_where_list", "!flag:ith_dragons_told", "flag:ith_dragons_told;" + DRAGONS_JOURNAL),
        _o("Przypomnij mi, gdzie.", "ith_where_list", "flag:ith_dragons_told"),
        _o("Innym razem.", "ith_specialty")],
       alts=[(DRAGONS_AWAKE, "„Żywego?” Ithrael odkłada młot. „W Tharwernie mówią, że nad Wichrowymi Grzbietami znów przelatuje błękitny cień. Lanarowie pisali, że smoki budzą się wszystkie, kiedy obudzi się jeden. Jeśli to prawda, reszta już nie śpi. A Lanarowie zapisali, gdzie ich jeźdźcy szukali smoków. I kiedy.”")]),
    _n("ith_where_list",
       "Ithrael rozwija na stole starą kartę z pięcioma lanarskimi znakami i wodzi po nich palcem.\n\n„Czerwony śpi w Kazallachu i budzi się razem z Tigarusem. Szukaj go w Czasie Słońca, kiedy kamień parzy w dłonie. Zielony żyje w Smoczych Lasach, ale wychodzi z gęstwiny tylko w noce bez księżyca, w nów. Biały schodzi z Orlich Gór, kiedy zamarznie ziemia, w Czasie Mrozu. Burzowy, błękitny, wraca do leża w Wichrowych Grzbietach, kiedy księżyc jest pełny. Ale Lanarowie pisali, że pokazuje się tylko tym, z którymi zawarł pokój.”\n\n„A morski nie ma leża. Płynie za sztormem, w Czasie Burz, szlakami z Atelbornu do Amalrenu i z Szarego Języka na Wyspy Przeklęte. Marynarze mówią, że zabiera cały statek.”",
       [_o("Wystarczy przyjść we właściwą porę?", "ith_where_rare")]),
    _n("ith_where_rare",
       "Ithrael zwija kartę. „Smok to nie jeleń, który co świt przychodzi do tego samego wodopoju. Lanarscy jeźdźcy czekali na swoje smoki latami, a to były ich smoki. Możesz chodzić po Orlich Górach każdej zimy i widzieć tylko śnieg. A potem pewnego ranka cień przesunie się po zboczu i zrozumiesz, że to nie chmura.”\n\n„Wracaj w tę porę tyle razy, ile trzeba. I pamiętaj: każdy z nich jest ostatni ze swojego rodu. Kiedy go zabijesz, drugiego nie będzie. Nigdy.”",
       [_o("Zapamiętam.", "ith_specialty")]),
    _n("ith_runes_young",
       "Ithrael przygląda ci się chwilę. „Da się. Ale to nie jest wiedza dla kogoś, kto jeszcze nie widział prawdziwej walki. Wróć, kiedy będziesz {g:gotowy|gotowa} zejść tam, gdzie Lanarowie chowali swoje sekrety.”",
       [_o("Wrócę.", "ith_specialty")]),
    _n("ith_runes",
       "Ithrael odkłada młot. „Lanarskie runy, te z księgi, to drobiazg – Lanarowie uczyli ich czeladników. Ich mistrzowie wiązali w kamieniu coś więcej: serce smoka. Rubin, szmaragd, szafir, diament, akwamaryn – smocze serce to kryształ, a kryształ pamięta moc bestii.”\n\n„Znaki takich run spisano na tablicach w kuźni Smoczych Jeźdźców w Drakdornie – w ruinach pod Doliną Kości, na samym dnie. Kuźni pilnuje Kolos, ale nie wiem, czy po tylu wiekach jeszcze stoi. Przynieś mi tablice, a nauczę cię wszystkiego, co z nich odczytam. Smocze serca będziesz musiał zdobyć sam.”",
       [_o("Przyniosę tablice.", "ith_specialty", None, "quest:" + Q_RUNES + ";flag:forgehint_master_runes;discover:dolina_kosci;journal:Ithrael Vaelir z Tharwernu nauczy mnie run mistrzowskich, jeśli przyniosę mu tablice z kuźni Smoczych Jeźdźców – z samego dna Ruin Drakdornu pod Doliną Kości."),
        _o("Nie teraz.", "ith_specialty")]),
    _n("ith_runes_wait",
       "„Tablice leżą na samym dnie Ruin Drakdornu, pod Doliną Kości. Szukaj ściany z błękitnego kamienia i niszy z sercem smoka. Weź coś na Kolosa.”",
       [_o("Rozumiem.", "ith_specialty")]),
    _n("ith_runes_done",
       "Ithrael zmiata ze stołu wszystko jednym ruchem ręki i kładzie na nim płyty. Przez dwa dni prawie nie śpi – czyta, rysuje, przeklina i znowu czyta. Trzeciego ranka woła cię do kuźni.\n\n„Pięć znaków. Dla każdego serca jeden.” Pokazuje ci kartę. „Kamień runiczny, serce smoka i coś z tego samego żywiołu, co prowadzi moc: obsydian dla ognia, serce szronicy dla mrozu, pajęczy jedwab dla burzy, woda święcona dla źródła, rdzeń drenira dla ziemi. Lanarowie pisali, że jedno serce – jedna runa. Nie zmarnuj żadnego.”",
       [_o("Dziękuję, mistrzu.", "ith_specialty", None, "take:drakdorn_tablets;" + MASTER_RECIPES + ";time:2880;complete:" + Q_RUNES + ";msg:" + FORGE_HINT_MSG)]),
]

BORMFAR_OPTIONS = [
    _o("Czy ktoś umie zrobić pancerz ze smoczych łusek?", "scales", "!flag:forgehint_dragon"),
    _o("Przypomnij mi, kto kuje smoczą łuskę.", "scales", "flag:forgehint_dragon"),
]
BORMFAR_NODE = _n("scales",
                  "Bormfar śmieje się krótko. „Wszyscy, którym sprzedajesz łuskę, mówią, że umieją. Ale jeden naprawdę wie, o czym mówi: Ithrael Vaelir, elf z Tharwernu. Od trzydziestu lat kupuje ode mnie łuski i od trzydziestu lat mówi, że to szkło.” Pociera bliznę. „Twierdzi, że stara łuska jest martwa. Że potrzeba świeżej – ze smoka, który jeszcze oddychał. Jak taką zdobędziesz, idź do niego. Ja już nie mam siły.”",
                  [_o("Dziękuję.", "start")], act="flag:forgehint_dragon;discover:tharwern;msg:" + FORGE_HINT_MSG)

QUESTS = [
    {"id": Q_BONES, "name": "Kły Prastarych",
     "desc": "Thrandur Kościarz z Grodów Drimharów nauczy cię obrabiać róg i kość, jeśli przyniesiesz mu prastary cios z Cmentarzyska mamutów w Górach Północnych.",
     "resolution": "Thrandur Kościarz dostał prastary cios i nauczył cię rzeźbić w rogu i kości: broń, tarcze, hełmy i zbroje Drimharów.",
     "resolutionVariants": [{"cond": "flag:gnatozerca_dead", "text": "Gnatożerca nie żyje, a Cmentarzysko mamutów znów należy do klanu. Thrandur Kościarz nauczył cię rzeźbić w rogu i kości – broń, tarcze, hełmy i zbroje Drimharów."}],
     "stages": [
         {"id": "graveyard", "text": "W Górach Północnych, na zachód od Grodów Drimharów, z dala od ścieżek leży Cmentarzysko mamutów. Wyjmij z ziemi prastary cios. W kościach mieszka troll – Gnatożerca.",
          "objectives": [{"type": "collect", "target": "ancient_tusk", "count": 1, "text": "Prastary cios z Cmentarzyska mamutów"}], "next": "report", "marker": "gory_polnocne"},
         {"id": "report", "text": "Zanieś prastary cios Thrandurowi Kościarzowi do Grodów Drimharów.", "objectives": [], "marker": "grody_drimharow"}],
     "xp": 700, "gold": 0, "rewards": [], "main": False, "level": 12, "region": "galithia", "npcs": [THRANDUR]},
    {"id": Q_RUNES, "name": "Tablice Drakdornu",
     "desc": "Ithrael Vaelir, kowal z Tharwernu, nauczy cię run mistrzowskich, jeśli przyniesiesz mu tablice z kuźni Smoczych Jeźdźców z Ruin Drakdornu.",
     "resolution": "Ithrael Vaelir odczytał Tablice Smoczych Jeźdźców i nauczył cię pięciu run mistrzowskich – każda wiąże w kamieniu serce smoka.",
     "stages": [
         {"id": "tablets", "text": "Zejdź na samo dno Ruin Drakdornu pod Doliną Kości i odszukaj niszę w ścianie z błękitnego kamienia. Kuźni Smoczych Jeźdźców może wciąż pilnować Kolos.",
          "objectives": [{"type": "collect", "target": "drakdorn_tablets", "count": 1, "text": "Tablice Smoczych Jeźdźców"}], "next": "report", "marker": "dolina_kosci"},
         {"id": "report", "text": "Zanieś tablice Ithraelowi Vaelirowi do Tharwernu.", "objectives": [], "marker": "tharwern"}],
     "xp": 1200, "gold": 0, "rewards": [], "main": False, "level": 18, "region": "antryian", "npcs": [ITHRAEL]},
]

STORY = {
    "gory_polnocne": [{"depth": 0, "name": "Cmentarzysko mamutów", "dialogue": "dlg_mammoth_graveyard", "landmark": "remote", "sprite": "mammoth_graveyard",
                       "labelIf": "queststarted:" + Q_BONES, "late": True, "spawn": TROLL}],
    "dolina_kosci": [{"depth": -1, "name": "Tablice Smoczych Jeźdźców", "dialogue": "dlg_drakdorn_tablets", "sprite": "drakdorn_tablets",
                      "labelIf": "queststarted:" + Q_RUNES, "late": True}],
}
LOC_NPCS = {"tharwern": {"npc": ITHRAEL, "building": "smith", "count": 1},
            "grody_drimharow": {"npc": THRANDUR, "role": "smith", "count": 1, "race": "drimhar"}}


def _insert_options(options, new, before_next):
    texts = {(o["text"], o.get("cond")) for o in options}
    at = next((i for i, o in enumerate(options) if o.get("next") == before_next), len(options))
    for o in new:
        if (o["text"], o.get("cond")) not in texts:
            options.insert(at, dict(o)); at += 1


def _apply_ithrael_menu(dialogue, start):
    options = start["options"]
    for node_id, label, prompt, topics in (
        ("ith_training", "Nauka kowalstwa", "„Czego chcesz się nauczyć?”", ("teach", "tomorrow", "masters")),
        ("ith_talk", "Porozmawiajmy", "Ithrael odstawia młot. „Słucham.”", ("work", "weapon", "rumor")),
    ):
        submenu = []
        for option in options:
            if option["next"] in topics:
                submenu.append(dict(option))
                option["cond"] = ";".join(filter(None, (option.get("cond"), "!" + IS)))
        submenu.append(_o("Wróćmy do rozmowy.", "start"))
        dialogue["nodes"].append(_n(node_id, prompt, submenu))
        _insert_options(options, [_o(label, node_id, IS)], "end")
    _insert_options(options, [_o("Smocze łuski i runy", "ith_specialty", IS)], "ith_training")
    dialogue["nodes"].extend(SMITH_NODES)


def apply_dialogues(dialogues):
    """Nowe dialogi i dopiski do dialogu kowala (Ithrael) i Bormfara."""
    known = {d["id"] for d in dialogues}
    dialogues.extend(d for d in DIALOGUES if d["id"] not in known)
    for d in dialogues:
        nodes = {n["id"]: n for n in d["nodes"]}
        if d["id"] == "role_smith":
            start = nodes["start"]
            if "ith_specialty" not in nodes:
                _apply_ithrael_menu(d, start)
            alts = start.setdefault("alts", [])
            if not any(a["cond"] == SMITH_ALT[0] for a in alts):
                alts.append({"cond": SMITH_ALT[0], "text": SMITH_ALT[1]})
        if d["id"] == "dlg_bormfar":
            _insert_options(nodes["start"]["options"], BORMFAR_OPTIONS, "scar")
            if BORMFAR_NODE["id"] not in nodes: d["nodes"].append(BORMFAR_NODE)


def apply_locations(locs):
    for l in locs:
        if l["id"] in STORY:
            objs = l.setdefault("storyObjects", [])
            names = {s["name"] for s in objs}
            objs.extend(dict(s) for s in STORY[l["id"]] if s["name"] not in names)
        if l["id"] in LOC_NPCS:
            if not any(n.get("npc") == LOC_NPCS[l["id"]]["npc"] for n in l["npcs"]):
                l["npcs"].append(dict(LOC_NPCS[l["id"]]))


def apply(load, save):
    """Dopisuje dane do plików wygenerowanych wcześniej (wywoływane z gen_post.py)."""
    for name, rows in (("items", ITEMS), ("monsters", MONSTERS), ("npcs", NPCS), ("quests", QUESTS)):
        data = load(name)
        known = {x["id"] for x in data}
        data.extend(x for x in rows if x["id"] not in known)
        save(name, data)
    dl = load("dialogues"); apply_dialogues(dl); save("dialogues", dl)
    locs = load("locations"); apply_locations(locs); save("locations", locs)
