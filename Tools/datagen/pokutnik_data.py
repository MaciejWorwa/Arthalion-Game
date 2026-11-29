# Zadanie „Pokuta korzenia” (część 71): Spętany Pokutnik z Kamiennych Ostępów (Wiedosław, dawny strażnik menhirów),
# Radomił z Grassdren, który chce jego śmierci, i Gaj Druidów – ukryta lokacja, do której prowadzi drogowskaz na skraju Ostępów.
# Dane wspólne dla gen_post.py i punktowych poprawek JSON (build_all.py bez --check nadpisałby ręczne poprawki).
#
# Prawda o menhirach: dwanaście zim temu drwale Bogdana (ojca Radomiła) rozłupywali północny menhir zewnętrznej linii na
# kamień młyński. Kamień pękł, linia przestała trzymać magię ziemi i drwale skamienieli we śnie. Krąg uznał, że strażnik
# Wiedosław nie obudził menhirów na czas, i skazał go na pokutę korzenia. Kliny tkwią w menhirze od strony lasu, pod mchem.

QUEST = "sq_pokutnik"
MONSTER = "pokutnik_wiedoslaw"
GROVE = "gaj_druidow"
SPEAKER = "Spętany Pokutnik"
ALIVE = "!flag:pokutnik_dead;!flag:pokutnik_freed"

ITEMS = [
    {"id": "grassdren_wedge", "name": "Zardzewiały klin",
     "desc": "Żelazny klin kamieniarski, przeżarty rdzą i oblepiony mchem. Na łbie wybito znak – młot w kole. Takim znakiem kuźnia z Grassdren znaczy swoje wyroby.",
     "type": "quest", "value": 0, "weight": 0.3, "stack": 1, "rarity": "uncommon", "mods": {}, "categories": [], "tags": [], "light": 0},
    {"id": "wiedoslaw_staff", "name": "Korzeń Odkupienia",
     "desc": "Kostur z gałęzi, która przez dwanaście zim wyrastała z ramienia Pokutnika. Pod korą wciąż krąży żywica, a sęki same układają się pod dłoń. Wzmacnia zaklęcia każdego żywiołu i modlitwy, przyspiesza gojenie ran, a trafiony nim wróg czasem grzęźnie w korzeniach.",
     "type": "weapon", "value": 1600, "weight": 1.7, "stack": 1, "slot": "weapon", "rarity": "legendary",
     "weapon": {"min": 5, "max": 10, "type": "blunt", "cls": "staff", "range": 1, "twoHanded": True, "acc": 4, "crit": 0, "armorPen": 0},
     "use": {"statuses": [{"status": "root", "duration": 2, "chance": 0.15, "power": 1}]},
     "mods": {"spell": 0.2, "prayer": 0.1, "energy": 10, "regen_pct": 0.3, "wola": 1, "strain_resist": 0.1},
     "categories": [], "tags": [], "light": 0, "wiki": "Pokutnik", "material": "wood", "durability": 135},
]

MONSTERS = [
    {"id": MONSTER, "name": SPEAKER,
     "desc": "Drzewo, które było człowiekiem: palce wrosły w korzenie, z ramion wyrastają gałęzie oplecione zardzewiałym łańcuchem. Nie rusza się z miejsca, ale patrzy – bursztynowymi, całkiem ludzkimi oczami.",
     "level": 10, "hp": 165, "attack": {"min": 12, "max": 22, "type": "blunt"}, "acc": 78, "evasion": 0, "armor": 5, "speed": 85, "sight": 8,
     "ai": "neutral", "tags": ["plant", "static", "unique"],
     "loot": [{"item": "pokutnik_resin", "chance": 1, "min": 2, "max": 3}],
     "xp": 230, "resist": {"fire": -0.4, "earth": 0.6, "pierce": 0.4}, "abilities": ["m_root_grasp"], "abilityChance": 0.45,
     "onHit": [], "gold": 0, "nightOnly": False, "fullMoonOnly": False, "camouflage": False, "ranged": 0, "summons": [],
     "scale": 1.15, "deathScript": "flag:pokutnik_dead;stageif:" + QUEST + ":report_kill", "light": 0, "wiki": "Pokutnik",
     "dialogue": "dlg_pokutnik_wiedoslaw"},
]

NPCS = [
    {"id": "drwal_radomil", "name": "Radomił", "title": "Drwal z Grassdren", "race": "human", "role": "villager",
     "desc": "Syn Bogdana, przodownika drwali, który dwanaście zim temu skamieniał za linią menhirów.",
     "dialogue": "dlg_drwal_radomil", "gender": "m", "teaches": [], "location": "grassdren"},
    {"id": "druid_dobromira", "name": "Dobromira", "title": "Starsza Kręgu", "race": "human", "role": "druid",
     "desc": "Najstarsza z druidów Kamiennych Ostępów. To ona wydała wyrok na strażnika menhirów.",
     "dialogue": "dlg_druid_dobromira", "gender": "f", "teaches": [], "location": GROVE, "wiki": "Druidzi"},
    {"id": "druid_wiedoslaw", "name": "Wiedosław", "title": "Strażnik menhirów", "race": "human", "role": "druid",
     "desc": "Dawny Pokutnik. Po dwunastu zimach w korzeniach znów chodzi – powoli, jakby każdy krok był nowy.",
     "dialogue": "dlg_druid_wiedoslaw", "gender": "m", "teaches": [], "location": GROVE, "wiki": "Pokutnik"},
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

HINT_MENHIR = "flag:pokutnik_menhir_hint;journal:Wiedosław mówi, że linia menhirów pękła na północnym skraju Kamiennych Ostępów. Menhir, któremu ktoś rozłupywał bok, stoi tam do dziś – od strony lasu, pod mchem."
HINT_GROVE = "flag:grove_path_known;journal:Do Gaju Druidów prowadzi ścieżka ze skraju Kamiennych Ostępów, oznaczona liściem dębu wyciętym w słupie. Nie przy trakcie."

DIALOGUES = [
    # ---------------- Spętany Pokutnik (istota z rozmową; po prowokacji walczy z miejsca)
    {"id": "dlg_pokutnik_wiedoslaw", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Drzewo, które było człowiekiem. Palce wrosły w korzenie, z ramion wyrastają gałęzie oplecione zardzewiałym łańcuchem. Gdy podchodzisz, kora na twarzy pęka i otwierają się oczy – bursztynowe, całkiem ludzkie. „Możesz podejść z mieczem, możesz bez. I tak nie ucieknę.”",
           [_o("Kim jesteś?", "who"),
            _o("Za co cię tu przykuto?", "crime", "flag:pokutnik_name"),
            _o("[Pokutnik] W Grassdren mówią, że zabijasz ludzi. Ostatnio Mirka.", "mirek", "queststarted:" + QUEST),
            _o("Gdzie znajdę krąg, który cię skazał?", "grove", "flag:pokutnik_story;!flag:druid_grove_found"),
            _o("[Rytuał] Krąg przyszedł zdjąć z ciebie wyrok.", "ritual", "flag:circle_convinced;" + ALIVE),
            _o("[Dobądź broni] Radomił płaci za twoją głowę.", "attack", "queststarted:" + QUEST),
            _o("[Dobądź broni]", "attack", "!queststarted:" + QUEST),
            _o("Odejdź.", "end")],
           act="flag:pokutnik_met", speaker=SPEAKER,
           alts=[("flag:circle_convinced", "Wokół drzewa w łańcuchach stoją druidzi z gaju. Dobromira kładzie dłoń na korze i czeka. Bursztynowe oczy Pokutnika przenoszą się z niej na ciebie. „{g:Przyprowadziłeś|Przyprowadziłaś} ich. Nie myślałem, że jeszcze kiedyś zobaczę krąg z tej strony wyroku.”"),
                 ("flag:pokutnik_name", "Kora na twarzy Pokutnika pęka z suchym trzaskiem. Bursztynowe oczy odnajdują cię od razu. „{g:Wróciłeś|Wróciłaś}. Łańcuch też jeszcze jest, gdybyś się {g:zastanawiał|zastanawiała}.”")],
           returnText="Pokutnik czeka. Gdzieś w jego gałęziach skrzypi łańcuch."),
        _n("who",
           "„Wiedosław. Byłem strażnikiem menhirów, zanim zostałem tym.” Gałąź unosi się na tyle, na ile pozwala łańcuch. „Co jesień budziłem kamienie zewnętrznej linii. Dopóki stoją i śpiewają, magia ziemi trzyma się z dala od ludzi. Dwanaście zim temu krąg uznał, że tamtej jesieni zaspałem.”",
           [_o("Za co dokładnie cię skazano?", "crime"), _o("Wróćmy do początku.", "start")],
           act="flag:pokutnik_name", speaker=SPEAKER),
        _n("crime",
           "„Pięciu drwali z Grassdren rozbiło obóz pod północnym menhirem. Rano stało tam pięć skamielców. Przodownik Bogdan jeszcze z siekierą w ręku.” Oczy Pokutnika gasną na chwilę. „Krąg orzekł, że linia nie trzymała, bo jej nie obudziłem. Dobromira wydała wyrok, a ziemia go wykonała. Palce wrosły mi w korzenie, zanim krąg skończył śpiewać.”",
           [_o("A obudziłeś je?", "truth"), _o("Wróćmy do początku.", "start")],
           act="flag:pokutnik_story", speaker=SPEAKER),
        _n("truth",
           "„Obudziłem. Wszystkie dziewięć, jak co roku.” Łańcuch dzwoni. „Linia pękła, bo pękł kamień. Ktoś rozłupywał północny menhir – słyszałem to przez sen ziemi przez całą tamtą noc. Krąg oglądał kamień od strony kręgu. Nikt nie obszedł go od strony lasu, pod mchem. Mnie już nie pozwolono.” Pokutnik długo milczy. „Idź na północny skraj Ostępów. Jeśli zobaczysz to, co ja słyszałem, zanieś to Dobromirze.”",
           [_o("Sprawdzę ten menhir.", "end", "!queststarted:" + QUEST, "quest:" + QUEST + ";" + HINT_MENHIR),
            _o("Sprawdzę ten menhir.", "end", "queststarted:" + QUEST, HINT_MENHIR),
            _o("Wróćmy do początku.", "start", None, HINT_MENHIR)],
           speaker=SPEAKER),
        _n("mirek",
           "Długa cisza. „Chłopak z siekierą. Przyczołgał się do mnie nocą z rozszarpanym udem – wilki szły za nim od wyrębu.” Korzenie przy twoich stopach drgają. „Owinąłem go, na ile mogłem. Wilki nie dosięgły. Krew tak. Rano już nie oddychał, a w południe przyszli z Grassdren i znaleźli go w moich korzeniach.”",
           [_o("Wróćmy do początku.", "start")], act="flag:pokutnik_mirek", speaker=SPEAKER),
        _n("grove",
           "„Na skraju Ostępów, z dala od traktu, stoi słup z liściem dębu wyciętym w drewnie. Ścieżka za nim prowadzi do gaju.” Pokutnik mruga powoli, jakby powieki ważyły tyle co kora. „Krąg nie lubi gości. Ale ciebie wysłucha – ty możesz odejść, kiedy zechcesz.”",
           [_o("Wróćmy do początku.", "start")], act=HINT_GROVE, speaker=SPEAKER),
        _n("ritual",
           "Dobromira wbija kostur w ziemię u stóp Pokutnika. Druidzi zaczynają śpiewać – nisko, prawie bez słów – a menhiry gdzieś w głębi Ostępów odpowiadają im brzęczeniem, które czujesz w zębach. Łańcuch rdzewieje na twoich oczach, kruszy się i spada w mech. Korzenie puszczają palce jeden po drugim.",
           [_o("[Pomóż mu wstać]", "freed", None, "flag:pokutnik_freed;despawn:" + MONSTER + ";time:60;xp:200;faith:2")],
           speaker="Dobromira"),
        _n("freed",
           "Na mchu klęczy wychudzony mężczyzna o skórze szarej jak kora. Wstaje, chwiejąc się, i dotyka własnej twarzy, jakby sprawdzał, czy wciąż jest jego. „Ziemia mi wybaczyła. Albo wy.” Opiera się na twoim ramieniu. „Odprowadzą mnie do gaju. Przyjdź tam, kiedy zechcesz – mam dla ciebie coś, co dwanaście zim rosło razem ze mną.”",
           [_o("Do zobaczenia w gaju.", "end")], speaker="Wiedosław"),
        _n("attack",
           "Bursztynowe oczy zwężają się. „Więc tak.” Korzenie wokół ciebie unoszą się z mchu jak węże. „Nie będę cię winił. Mnie też kiedyś nikt nie wysłuchał do końca.”",
           [_o("[Walcz]", "end", None, "provoke:" + MONSTER + ";msg:Spętany Pokutnik wyrywa korzenie z ziemi!")], speaker=SPEAKER),
    ]},
    # ---------------- Kamienie pokutne (obiekt przy Pokutniku)
    {"id": "dlg_penitent_stones", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Krąg płaskich kamieni wokół drzewa w łańcuchach. Na największym wyryto runy druidów, a niżej, dla tych, którzy ich nie znają, zwykłe litery: „WIEDOSŁAW, STRAŻNIK MENHIRÓW. ZA SEN, KTÓRY KOSZTOWAŁ PIĘCIU LUDZI. NIECH ZIEMIA GO TRZYMA, DOPÓKI MU NIE WYBACZY”.",
           [_o("Odejdź.", "end")], act="flag:pokutnik_name",
           alts=[("flag:pokutnik_freed", "Kamienie pokutne stoją wokół pustego dołu po korzeniach. Zardzewiały łańcuch leży w mchu. Ktoś zatarł na największym kamieniu ostatnie słowa wyroku i wyrył obok świeży liść dębu."),
                 ("flag:pokutnik_dead", "Kamienie pokutne otaczają martwy pień w łańcuchach. Na największym wciąż widać wyrok: „WIEDOSŁAW, STRAŻNIK MENHIRÓW. NIECH ZIEMIA GO TRZYMA, DOPÓKI MU NIE WYBACZY”. Ziemia nie zdążyła.")]),
    ]},
    # ---------------- Wyszczerbiony menhir (dowód)
    {"id": "dlg_chipped_menhir", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Samotny menhir zewnętrznej linii, przechylony i porośnięty mchem. Od strony kręgu wygląda na cały. Od strony lasu mech zwisa płatami – pod nim biegnie pęknięcie przez całą wysokość kamienia, a w pęknięciu tkwi rząd zardzewiałych żelaznych klinów. U podnóża, w paprociach, leżą zbutwiałe sanie do wożenia kamienia.",
           [_o("[Wyciągnij jeden klin]", "wedge", "!item:grassdren_wedge", "give:grassdren_wedge;flag:wedge_taken"),
            _o("Odejdź.", "end")],
           act="flag:chipped_menhir_seen",
           alts=[("flag:wedge_taken", "Menhir stoi przechylony nad paprociami. W pęknięciu od strony lasu brakuje jednego klina – reszta wciąż tkwi w kamieniu, rdzawa jak zaschnięta krew.")]),
        _n("wedge",
           "Klin wychodzi z kamienia z jękiem, który czujesz bardziej w kościach niż w uszach. Na łbie, pod rdzą, widać wybity znak: młot w kole. Ktoś chciał rozłupać menhir na kamień młyński – i prawie mu się udało.",
           [_o("Odejdź.", "end")]),
    ]},
    # ---------------- Drogowskaz do Gaju Druidów
    {"id": "dlg_grove_signpost", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Omszały słup z wyciętym w drewnie liściem dębu. Za nim między głazami biegnie wąska ścieżka – nikt jej nie wydeptał butami, raczej bosymi stopami i racicami saren.",
           [_o("[Idź ścieżką do Gaju Druidów]", "end", None, "flag:druid_grove_found;discover:" + GROVE + ";teleport:" + GROVE + ":start"),
            _o("Odejdź.", "end")],
           alts=[("flag:druid_grove_found", "Słup z liściem dębu. Ścieżka do Gaju Druidów biegnie dalej między omszałymi głazami.")]),
    ]},
    # ---------------- Radomił z Grassdren
    {"id": "dlg_drwal_radomil", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Barczysty drwal ostrzy siekierę na osełce. Nie podnosi wzroku. „Jak po drewno, to źle {g:trafiłeś|trafiłaś}. Nikt teraz nie chodzi na wyręb.”",
           [_o("Dlaczego nikt nie chodzi na wyręb?", "q", "!queststarted:" + QUEST + ";!flag:pokutnik_dead"),
            _o("[Pokutnik] Gdzie go szukać?", "where", "quest:" + QUEST + "=find"),
            _o("[Pokutnik] Pokutnik nie żyje.", "paid", "quest:" + QUEST + "=report_kill"),
            _o("[Pokutnik] Pokutnik z Ostępów nie żyje.", "paid_unasked", "flag:pokutnik_dead;!queststarted:" + QUEST),
            _o("[Klin] Pokutnik nikogo nie zabił. Twój ojciec rozłupywał menhir.", "truth", "item:grassdren_wedge;!flag:radomil_told;!flag:pokutnik_dead"),
            _o("Co ostatnio mówią ludzie?", "rumor"),
            _o("Bywaj.", "end")],
           alts=[("flag:radomil_told;flag:pokutnik_freed", "Radomił odkłada siekierę. „Byłem w gaju. Stałem pod drzewami pół dnia i nie wiedziałem, co mu powiedzieć. On też nie wiedział.” Wzrusza ramionami. „Może następnym razem.”"),
                 ("flag:radomil_told", "Radomił obraca w palcach zardzewiały gwóźdź. „Myślę o tym kamieniu. O ojcu. Nie wiem, co gorsze.”"),
                 ("questdone:" + QUEST + ";flag:pokutnik_dead", "Radomił kiwa ci głową znad osełki. „Chłopaki wróciły na wyręb. Ojciec może wreszcie spać.”")],
           returnText="Radomił wraca do ostrzenia. „Coś jeszcze?”"),
        _n("q",
           "„Przez Pokutnika.” Siekiera zgrzyta o osełkę. „Dwanaście zim temu druidzi zaspali i nie obudzili swoich kamieni. Mój ojciec, Bogdan, i czterech jego ludzi skamienieli w jedną noc. Druida, przez którego to się stało, krąg zamienił w drzewo – mówią, że to kara. Kara!” Spluwa. „Stoi tam do dziś i patrzy. Dwa tygodnie temu znaleźliśmy pod nim Mirka. Owiniętego korzeniami, jak muchę w pajęczynie.” Wreszcie podnosi wzrok. „Zetnij to drzewo. Druidzi nie kiwną palcem, to ich człowiek. Dam sto osiemdziesiąt talorów.”",
           [_o("Zajmę się tym.", "end", None, "quest:" + QUEST + ";journal:Radomił, drwal z Grassdren, płaci 180 talorów za śmierć Pokutnika z Kamiennych Ostępów. Obwinia go o śmierć ojca i drwala Mirka."),
            _o("Skąd pewność, że to on zabił Mirka?", "sure"),
            _o("Nie teraz.", "start")]),
        _n("sure",
           "„A kto? Mirek leżał w jego korzeniach. Oplątany od stóp do szyi.” Radomił zaciska szczękę. „Ludzie mówią, że Pokutnik nie rusza się z miejsca. To czemu Mirek do niego poszedł, co? Sam?”",
           [_o("Zajmę się tym.", "end", None, "quest:" + QUEST + ";journal:Radomił, drwal z Grassdren, płaci 180 talorów za śmierć Pokutnika z Kamiennych Ostępów. Obwinia go o śmierć ojca i drwala Mirka."),
            _o("Nie teraz.", "start")]),
        _n("where",
           "„W głębi Ostępów, daleko od traktu. Nie szukaj przy menhirach z kręgu – tam druidzi by go widzieli codziennie, a oni woleliby zapomnieć.” Radomił stuka palcem w ostrze. „Drzewo w łańcuchach i kamienie wokół. Jak raz zobaczysz, nie pomylisz.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("paid",
           "Radomił długo milczy. Potem wstaje, wyciąga spod ławy sakiewkę i wysypuje ci ją na dłoń. „Sto osiemdziesiąt. Liczyłem co do talora przez dwa lata.” Patrzy w stronę lasu. „Ojciec może wreszcie spać.”",
           [_o("Bywaj, Radomile.", "end", None, "gold:180;rep:ligort:3;complete:" + QUEST)],
           alts=[("flag:pokutnik_mirek", "Radomił długo milczy. Potem wyciąga spod ławy sakiewkę i wysypuje ci ją na dłoń. „Sto osiemdziesiąt. Liczyłem co do talora przez dwa lata.” Kiedy wspominasz o wilkach i o tym, co Pokutnik mówił o Mirku, tylko wzrusza ramionami. „Drzewo powie wszystko, żeby żyć. Ojciec może wreszcie spać.”")]),
        _n("paid_unasked",
           "Radomił odkłada siekierę i patrzy na ciebie, jakby zobaczył ducha. „Drzewo w łańcuchach? Nie żyje?” Siada ciężko. „Zbierałem na to od dwóch lat. Nikt nie chciał iść.” Podaje ci sakiewkę. „Nie wszystko. Ale weź.”",
           [_o("Bywaj, Radomile.", "end", None, "quest:" + QUEST + ";gold:100;rep:ligort:3;complete:" + QUEST)]),
        _n("truth",
           "Radomił bierze klin, obraca go w palcach i zamiera, gdy kciuk trafia na znak. „Młot w kole. Kuźnia Lubosza.” Mówi bardzo cicho. „Ojciec zamówił u niego dwadzieścia takich tamtej jesieni. Mówił, że z jednego kamienia będzie żarno dla całej wsi i nikt już nie będzie woził mąki z Jonduru.” Oddaje ci klin, jakby parzył. „Z menhiru. Rozłupywał menhir.”",
           [_o("A Mirka zabiły wilki. Pokutnik go osłaniał.", "truth_mirek", "flag:pokutnik_mirek"),
            _o("Druid zapłacił za cudzy błąd dwanaście zim.", "truth_end")]),
        _n("truth_mirek",
           "Radomił zaciska powieki. „Rozszarpane udo. Myśleliśmy, że to korzenie…” Długo milczy. „Wilki szły za nim od wyrębu. Tak?”",
           [_o("Tak.", "truth_end")]),
        _n("truth_end",
           "„Nie dam ci za to ani talora. Nie za to, że mi {g:odebrałeś|odebrałaś} ojca drugi raz.” Radomił wstaje i wbija siekierę w pieniek. „Ale nikt w Grassdren już nie pójdzie z ogniem do tego drzewa. Dopilnuję.”",
           [_o("To wystarczy.", "end", None, "flag:radomil_told;rep:ligort:2;xp:120")],
           alts=[("flag:pokutnik_freed", "„Nie dam ci za to ani talora. Nie za to, że mi {g:odebrałeś|odebrałaś} ojca drugi raz.” Radomił wstaje i wbija siekierę w pieniek. „Ten druid… chodzi już? Pójdę do niego. Kiedyś. Jak będę umiał coś powiedzieć.”")]),
    ] + RUMOR},
    # ---------------- Dobromira, Starsza Kręgu
    {"id": "dlg_druid_dobromira", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Siwa kobieta w płaszczu z mchu siedzi na kamieniu pośrodku kręgu. Nie wstaje. „Ścieżkę z liściem znajdują tylko ci, których las przepuści. Mów, po co {g:przyszedłeś|przyszłaś}, i nie depcz paproci.”",
           [_o("Kim jesteście?", "circle"),
            _o("[Pokutnik] Chcę mówić o Wiedosławie.", "case", "flag:pokutnik_met;!flag:circle_convinced;" + ALIVE),
            _o("[Rytuał] Krąg jest gotowy?", "go", "flag:circle_convinced;" + ALIVE),
            _o("Co ostatnio mówią ludzie?", "rumor"),
            _o("Bywaj.", "end")],
           alts=[("flag:pokutnik_freed", "Dobromira podnosi wzrok znad ognia. „Wiedosław co rano obchodzi linię. Jeszcze się potyka. Ja też, kiedy na niego patrzę.” Kiwa ci głową. „Krąg pamięta, co {g:zrobiłeś|zrobiłaś}.”"),
                 ("flag:pokutnik_dead;flag:pokutnik_name", "Dobromira nie podnosi wzroku. „Słyszeliśmy, jak umilkł. Ziemia też słyszała.” Długa cisza. „Mów, po co {g:przyszedłeś|przyszłaś}.”")],
           returnText="Dobromira czeka, z rękami na kosturze."),
        _n("circle",
           "„Krąg Kamiennych Ostępów. Pilnujemy, żeby magia ziemi została za menhirami, a ludzie przed nimi.” Wskazuje dłonią dęby wokół polany. „Czcimy Pansusa tak, jak on chce – nie w świątyniach. Kto przysięga ziemi, a potem ją zdradzi, oddaje jej to, co obiecał. Czasem wszystko.”",
           [_o("Wróćmy do początku.", "start")]),
        _n("case",
           "Dobromira przez chwilę nic nie mówi. „Wyrok zapadł dwanaście zim temu. Linia pękła tej jesieni, kiedy Wiedosław miał ją obudzić. Pięciu ludzi z Grassdren stoi dziś w lesie jako kamień. Ktoś musiał za to odpowiedzieć przed ziemią.” Jej palce zaciskają się na kosturze. „Ja też go słuchałam. Mówił, że obudził wszystkie. Każdy skazany tak mówi.”",
           [_o("[Klin] Linia pękła, bo ktoś rozłupywał menhir. To tkwiło w kamieniu.", "evidence", "item:grassdren_wedge"),
            _o("Wierzę mu.", "no_proof", "!item:grassdren_wedge"),
            _o("Wróćmy do początku.", "start")]),
        _n("no_proof",
           "„Wiara to dobra rzecz przy ogniu. Przy wyroku – za mało.” Dobromira wraca wzrokiem do ognia. „Przynieś mi coś, co ziemia może potwierdzić. Wtedy porozmawiamy.”",
           [_o("Wróćmy do początku.", "start")]),
        _n("evidence",
           "Dobromira obraca klin w dłoniach. Zdrapuje paznokciem rdzę z łba i widzi młot w kole. „Kuźnia z Grassdren.” Wstaje – pierwszy raz, odkąd tu jesteś. „Od strony lasu. Pod mchem.” Mówi to tak, jakby powtarzała cudze słowa. „Oglądaliśmy kamień od strony kręgu. Był cały. Nie obeszliśmy go. Pięciu zabitych, płacz w Grassdren, a ja chciałam mieć winnego przed zimą.”",
           [_o("[Menhir] Tak samo było z Wojsławem. Zabrał odłamek i magia rozlała się dalej.", "wojslaw", "questdone:sq_menhir"),
            _o("Zdejmijcie z niego wyrok.", "agree")]),
        _n("wojslaw",
           "„Fenwick mi mówił.” Dobromira kiwa głową. „Kamień rozbity, odłamek zabrany – i linia puszcza. Wiedzieliśmy o tym od dawna. Nie chcieliśmy wiedzieć, że ktoś mógł zrobić to przed nami.”",
           [_o("Zdejmijcie z niego wyrok.", "agree")]),
        _n("agree",
           "Dobromira uderza kosturem o kamień. Z cienia pod dębami wychodzą druidzi – nikt ich nie wołał. „Wyrok wydał krąg. Krąg go zdejmie. Przy nim, nie tutaj – ziemia musi widzieć, kto przyszedł.” Oddaje ci klin. „Zachowaj go. Ktoś w Grassdren też powinien to zobaczyć.” Patrzy na ciebie wyczekująco. „Prowadź.”",
           [_o("[Zaprowadź krąg do Pokutnika]", "end", None,
               "quest:" + QUEST + ";flag:circle_convinced;time:90;teleport:kamienne_ostepy:pokutnik_site;msg:Druidzi z gaju stają kręgiem wokół drzewa w łańcuchach. Dobromira czeka, aż porozmawiasz z Pokutnikiem.")],
           act="flag:circle_convinced"),
        _n("go",
           "„Krąg czeka na ciebie przy nim. My chodzimy ścieżkami, których ty nie widzisz.” Dobromira wstaje. „Prowadź.”",
           [_o("[Zaprowadź krąg do Pokutnika]", "end", None, "time:90;teleport:kamienne_ostepy:pokutnik_site"),
            _o("Jeszcze chwila.", "start")]),
    ] + RUMOR},
    # ---------------- Wiedosław po uwolnieniu
    {"id": "dlg_druid_wiedoslaw", "start": "start", "profiles": [], "nodes": [
        _n("start",
           "Mężczyzna o skórze szarej jak kora chodzi ostrożnie, jakby każdy krok był nowy. Na nadgarstkach wciąż widać ślady łańcucha. „To ty. Ziemia mi o tobie szeptała, kiedy jeszcze nie miałem uszu.”",
           [_o("[Pokutnik] Jak się czujesz?", "reward", "flag:pokutnik_freed;!questdone:" + QUEST),
            _o("Co teraz zrobisz?", "future"),
            _o("[Radomił] Syn Bogdana wie, co się stało.", "radomil", "flag:radomil_told"),
            _o("Bywaj.", "end")],
           alts=[("questdone:" + QUEST, "Wiedosław opiera się o dąb i patrzy, jak druidzi rozpalają ogień. „Dobrze się trzyma? Kostur. Pod korą dalej coś płynie – czuję to, kiedy przechodzisz obok.”")],
           returnText="Wiedosław przygląda się własnym dłoniom. „Mów.”"),
        _n("reward",
           "„Jakbym był za lekki.” Wiedosław śmieje się cicho, ochryple. Podnosi z mchu kostur – sękaty, ciemny, z żywicą, która wciąż spływa po korze. „Z mojego ramienia wyrosła gałąź pierwszej wiosny. Rosła ze mną dwanaście zim, karmiła się tym samym gniewem i tą samą cierpliwością. Kiedy krąg śpiewał, odpadła razem z łańcuchem.” Kładzie ci kostur w dłonie. „Weź go. Słucha każdej magii i każdej modlitwy – ja w środku słuchałem wszystkiego.”",
           [_o("Dziękuję, Wiedosławie.", "end", None, "quest:" + QUEST + ";give:wiedoslaw_staff;xp:450;rep:ligort:5;complete:" + QUEST)]),
        _n("future",
           "„Obejdę linię. Każdy kamień, od strony kręgu i od strony lasu.” Uśmiecha się krzywo. „Potem wyciągnę z północnego menhiru resztę klinów i poproszę go o wybaczenie. Kamienie są cierpliwe. Dłużej niż ludzie.”",
           [_o("Wróćmy do rozmowy.", "start")]),
        _n("radomil",
           "Wiedosław długo milczy. „Bogdan był dobrym drwalem. Uparty jak dąb.” Wzdycha. „Jeśli jego syn przyjdzie, zaprowadzę go pod ten kamień. Niech zobaczy, że ojciec chciał chleba dla wsi, nie krzywdy. Ziemia nie pyta o powody. My możemy.”",
           [_o("Wróćmy do rozmowy.", "start")]),
    ]},
]

FENWICK_OPTION = {"text": "[Pokutnik] Znałeś Wiedosława?", "next": "wiedoslaw_penitent", "cond": "flag:pokutnik_name;" + ALIVE, "once": False}
FENWICK_NODE = _n("wiedoslaw_penitent",
                  "Fenwick przestaje skubać mech z kostura. „Nosiłem za nim kosz z ziołami, kiedy budził menhiry. Trzydzieści jesieni i ani razu nie zaspał.” Patrzy gdzieś ponad twoim ramieniem. „Dobromira wydała wyrok, krąg go przyjął, a ja byłem wtedy za młody, żeby krzyczeć. Jeśli chcesz z nią mówić, szukaj na skraju Ostępów słupa z dębowym liściem. Z dala od traktu.”",
                  [_o("Wróćmy do rozmowy.", "start")], act=HINT_GROVE)
PENITENT_SUFFIX = " Od tamtej pory krąg skazał tak jeszcze kilku. Ostatniego – dwanaście zim temu, za drwali spod północnego menhiru."

QUESTS = [{
    "id": QUEST, "name": "Pokuta korzenia",
    "desc": "Radomił z Grassdren chce śmierci Pokutnika, który stoi w łańcuchach w głębi Kamiennych Ostępów. Obwinia go o śmierć ojca i drwala Mirka.",
    "resolution": "Spętany Pokutnik z Kamiennych Ostępów nie żyje. Radomił z Grassdren zapłacił za jego głowę i mówi, że ojciec może wreszcie spać spokojnie.",
    "resolutionVariants": [
        {"cond": "flag:pokutnik_freed;flag:radomil_told", "text": "Krąg zdjął wyrok z Wiedosława, a Radomił wie już, kto naprawdę rozłupał północny menhir. Strażnik menhirów znów obchodzi linię – powoli, ale o własnych siłach."},
        {"cond": "flag:pokutnik_freed", "text": "Krąg druidów zdjął wyrok z Wiedosława. Dawny Pokutnik znów obchodzi linię menhirów, a w Grassdren nikt jeszcze nie wie, kto naprawdę rozłupał północny kamień."},
        {"cond": "flag:pokutnik_dead;flag:pokutnik_story", "text": "{g:Poznałeś|Poznałaś} historię Wiedosława, a mimo to Pokutnik zginął z twojej ręki. Radomił zapłacił za jego głowę i mówi, że ojciec może wreszcie spać spokojnie."}],
    "stages": [
        {"id": "find", "text": "Radomił z Grassdren płaci za śmierć Pokutnika z Kamiennych Ostępów. Pokutnik stoi w łańcuchach gdzieś w głębi lasu, z dala od traktu.",
         "objectives": [{"type": "flag", "target": "flag:pokutnik_met", "count": 1, "text": "Odszukaj Pokutnika w Kamiennych Ostępach"}], "next": "decide", "marker": "kamienne_ostepy"},
        {"id": "decide", "text": "Pokutnik nazywa się Wiedosław i twierdzi, że krąg druidów skazał go niesłusznie: linia menhirów pękła, bo ktoś rozłupywał północny menhir. Sprawdź kamień od strony lasu – albo zrób to, za co płaci Radomił.",
         "objectives": [{"type": "collect", "target": "grassdren_wedge", "count": 1, "text": "Zbadaj wyszczerbiony menhir na północy Ostępów"}], "next": "grove", "marker": "kamienne_ostepy"},
        {"id": "grove", "text": "W pęknięciu menhiru tkwią kliny z kuźni w Grassdren. Zanieś jeden Starszej Kręgu w Gaju Druidów. Ścieżka do gaju zaczyna się przy słupie z liściem dębu na skraju Kamiennych Ostępów.",
         "objectives": [{"type": "flag", "target": "flag:circle_convinced", "count": 1, "text": "Przekonaj krąg druidów"}], "next": "ritual", "marker": "kamienne_ostepy"},
        {"id": "ritual", "text": "Krąg zgodził się zdjąć wyrok – przy Pokutniku, nie w gaju. Bądź przy rytuale.",
         "objectives": [{"type": "flag", "target": "flag:pokutnik_freed", "count": 1, "text": "Porozmawiaj z Pokutnikiem przy kręgu druidów"}], "next": "thanks", "marker": "kamienne_ostepy"},
        {"id": "thanks", "text": "Wiedosław jest wolny. Czeka na ciebie w Gaju Druidów.", "objectives": [], "marker": "kamienne_ostepy"},
        {"id": "report_kill", "text": "Pokutnik nie żyje. Wróć do Radomiła w Grassdren po zapłatę.", "objectives": [], "marker": "grassdren"}],
    "xp": 300, "gold": 0, "rewards": [], "main": False, "level": 9, "region": "ligort", "npcs": []}]

GROVE_LOCATION = {
    "id": GROVE, "name": "Gaj Druidów", "type": "wild", "kingdom": "ligort", "biome": "stone_forest",
    "size": 1, "danger": 0, "features": [], "npcs": [], "monsters": {},
    "desc": "Polana otoczona starymi dębami, z kręgiem omszałych menhirów pośrodku. Tu zbiera się krąg druidów z Kamiennych Ostępów.",
    "wiki": "Druidzi", "races": ["human", "human", "elf", "gnome", "dwarf"], "god": "pansus", "hidden": True, "reqFlag": "druid_grove_found",
    "plants": ["skalokorzen", "zastojnica"], "port": False, "bosses": [], "worldParent": "kamienne_ostepy"}

# Kamienne Ostępy: miejsca dokładane po fakcie (late), rozrzucane z osobnego ziarna (MapGen.ScatterStorySpot), każde z dala od wejścia.
OSTEPY_STORY = [
    {"depth": 0, "name": "Kamienie pokutne", "dialogue": "dlg_penitent_stones", "landmark": "remote", "sprite": "penitent_stones",
     "labelIf": "flag:pokutnik_met", "late": True, "spawn": MONSTER, "entry": "pokutnik_site"},
    {"depth": 0, "name": "Wyszczerbiony menhir", "dialogue": "dlg_chipped_menhir", "landmark": "edge:n", "sprite": "menhir_chipped",
     "labelIf": "flag:pokutnik_menhir_hint", "late": True},
    {"depth": 0, "name": "Ścieżka do Gaju Druidów", "dialogue": "dlg_grove_signpost", "landmark": "edge_wild", "sprite": "grove_signpost",
     "labelIf": "flag:grove_path_known|flag:druid_grove_found", "late": True, "entry": "druid_grove"},
]


def apply(load, save):
    """Dopisuje dane do plików wygenerowanych wcześniej (wywoływane z gen_post.py)."""
    for name, rows in (("items", ITEMS), ("monsters", MONSTERS), ("npcs", NPCS), ("dialogues", DIALOGUES), ("quests", QUESTS)):
        data = load(name)
        known = {x["id"] for x in data}
        data.extend(x for x in rows if x["id"] not in known)
        if name == "dialogues":
            for d in data:
                if d["id"] != "dlg_druid_fenwick":
                    continue
                nodes = {n["id"]: n for n in d["nodes"]}
                start = nodes["start"]
                if not any(o.get("next") == FENWICK_NODE["id"] for o in start["options"]):
                    at = next((i for i, o in enumerate(start["options"]) if o.get("next") == "rumor"), len(start["options"]))
                    start["options"].insert(at, dict(FENWICK_OPTION))
                if FENWICK_NODE["id"] not in nodes:
                    d["nodes"].insert(d["nodes"].index(nodes["penitent"]) + 1, FENWICK_NODE)
                if not nodes["penitent"]["text"].endswith(PENITENT_SUFFIX):
                    nodes["penitent"]["text"] += PENITENT_SUFFIX
        save(name, data)
    locs = load("locations")
    by_id = {l["id"]: l for l in locs}
    if GROVE not in by_id:
        parent = by_id["kamienne_ostepy"]
        grove = dict(GROVE_LOCATION)
        grove["x"], grove["y"] = parent["x"], parent["y"]
        at = locs.index(parent) + 1
        locs.insert(at, {k: grove[k] for k in ("id", "name", "type", "kingdom", "biome", "x", "y", "size", "danger", "features", "npcs", "monsters",
                                                 "desc", "wiki", "races", "god", "hidden", "reqFlag", "plants", "port", "bosses", "worldParent")})
    ostepy = by_id["kamienne_ostepy"]
    names = {s["name"] for s in ostepy["storyObjects"]}
    ostepy["storyObjects"].extend(dict(s) for s in OSTEPY_STORY if s["name"] not in names)
    grassdren = by_id["grassdren"]
    if not any(n.get("npc") == "drwal_radomil" for n in grassdren["npcs"]):
        grassdren["npcs"].append({"npc": "drwal_radomil", "role": "villager", "count": 1})
    save("locations", locs)
