# -*- coding: utf-8 -*-
# Część 46: nowe zadania i odkrycia (Walenhall, Cienista Skała, Xulvan/Pola Popielne/Płaczący Las, Thadwen, Złota Przystań,
# Mglista Przełęcz/Żelazny Fort, Korytarz Bogów/Płaskowyż Cieni). Uruchamiać z katalogu Tools/datagen.
import io

def rd(p):
    return io.open(p, encoding="utf-8", newline="").read()

def wr(p, s):
    io.open(p, "w", encoding="utf-8", newline="").write(s)

def ed(p, pairs):
    s = rd(p)
    nl = "\r\n" if "\r\n" in s else "\n"
    for a, b in pairs:
        a2 = a.replace("\r\n", "\n").replace("\n", nl)
        b2 = b.replace("\r\n", "\n").replace("\n", nl)
        assert s.count(a2) == 1, (p, a[:80], s.count(a2))
        s = s.replace(a2, b2)
    wr(p, s)

# ------------------------------------------------------------------ NPC
ed("gen_npcs.py", [('\nwrite("npcs", N)', '''
# --- część 46: lokalne zadania
npc("kucharka_bryn","Bryn","Kucharka z kuchni portowej","dwarf","villager","Gotuje dla uchodźców pod daszkiem przy nabrzeżu. Liczy każdy worek.",gender="f",location="walenhall")
npc("magazynier_osmund","Osmund","Magazynier portowy","human","villager","Prowadzi portowy magazyn i księgę wyładunków.",location="walenhall")
npc("strazniczka_aldis","Aldis","Strażniczka cystern","human","villager","Valoranka, która od dwudziestu lat pilnuje cystern pod Cienistą Skałą.",gender="f",location="cienista_skala")
npc("kamieniarz_hadrek","Hadrek","Kamieniarz Rady Xulvanu","human","villager","Kuje nową tablicę na pomnik poległych z Pól Popielnych.",location="xulvan")
npc("pilot_ewald","Ewald Siwy","Dawny pilot portowy","human","villager","Przez czterdzieści lat prowadził statki między łachami Kentry.",location="xulvan")
npc("kanalarka_pippa","Pippa","Kanalarka z Thadwen","gnome","villager","Pilnuje kaskady zastawek, która nawadnia tarasy Słonecznej Wyspy.",gender="f",location="wyspa_thadwen")
npc("faktor_brannoc","Brannoc","Faktor z Jonduru","dwarf","noble","Krasnoludzki faktor, który odpowiada za każdą skrzynię złota spławianą Farną.",location="zlota_przystan")
npc("pisarz_lorens","Lorens","Pisarz portowy","human","villager","Prowadzi rejestr ładunków na nabrzeżu.",location="zlota_przystan")
write("npcs", N)''')])

# ------------------------------------------------------------------ lokacje: NPC i obiekty fabularne
ed("gen_world.py", [
    ('[N("courier",building="inn"),N("kasztelan_walenhall",role="noble",race="dwarf")]',
     '[N("courier",building="inn"),N("kasztelan_walenhall",role="noble",race="dwarf"),N("kucharka_bryn",role="villager",race="dwarf"),N("magazynier_osmund",role="villager",race="human")]'),
    ('[N("courier",building="inn"),N("abbot_milczacy",role="priest",god="buaan",building="temple")]',
     '[N("courier",building="inn"),N("abbot_milczacy",role="priest",god="buaan",building="temple"),N("strazniczka_aldis",role="villager",race="human")]'),
    ('loc("xulvan","Xulvan","port","mardania","coast",2,0,["inn","smith","market","notice","port","alchemist"],[],',
     'loc("xulvan","Xulvan","port","mardania","coast",2,0,["inn","smith","market","notice","port","alchemist"],[N("kamieniarz_hadrek",role="villager",race="human"),N("pilot_ewald",role="villager",race="human")],'),
    ('loc("wyspa_thadwen","Wyspa Thadwen","village","mardania","coast",1,1,["inn","market","alchemist","port","notice"],[],',
     'loc("wyspa_thadwen","Wyspa Thadwen","village","mardania","coast",1,1,["inn","market","alchemist","port","notice"],[N("kanalarka_pippa",role="villager",race="gnome")],'),
    ('loc("zlota_przystan","Złota Przystań","port","ligort","coast",1,0,["inn","market","smith","notice","port","warehouse"],[],',
     'loc("zlota_przystan","Złota Przystań","port","ligort","coast",1,0,["inn","market","smith","notice","port","warehouse"],[N("faktor_brannoc",role="noble",race="dwarf"),N("pisarz_lorens",role="villager",race="human")],'),
    ('    "walenhall": [(0,"Wieści z nabrzeża","galithia_followup")],',
     '''    "walenhall": [(0,"Wieści z nabrzeża","galithia_followup"),(0,"Księga wyładunków","flour_ledger"),(0,"Szopa za falochronem","flour_shed")],
    "cienista_skala": [(0,"Kratka starego kanału","cistern_grate")],
    "pola_popielne": [(0,"Kopiec z mardańskimi tarczami","names_mardan"),(0,"Spalony sztandar elfów","names_elf")],
    "placzacy_las": [(0,"Gniazdo Pamięciożercy","names_nest")],
    "wyspa_thadwen": [(0,"Zastawki kaskady","cascade_sluice")],
    "szepczace_rozlewisko": [(0,"Skrzynia w trzcinach","seal_crate"),(0,"Ognisko przemytników","seal_camp")],
    "zlota_przystan": [(0,"Rejestr nabrzeża","seal_registry")],
    "mglista_przelecz": [(0,"Opuszczona strażnica","pass_watchtower")],
    "zelazny_fort": [(0,"Lampy sygnałowe","fort_lamps")],
    "korytarz_bogow": [(0,"Orzeł wykuty w skale","cliff_eagle")],
    "plaskowyz_cieni": [(0,"Żelazny hak nad klifem","cliff_hook")],'''),
    ('STORY_LANDMARKS = {"wojslaw_family": "smith", "galithia_followup": "notice"}',
     'STORY_LANDMARKS = {"wojslaw_family": "smith", "galithia_followup": "notice", "flour_ledger": "dock", "seal_registry": "dock", "fort_lamps": "plaza", "cistern_grate": "plaza"}'),
    ('    "rowny_water": "rowny_water", "rowny_air": "rowny_air",\n}',
     '    "rowny_water": "rowny_water", "rowny_air": "rowny_air",\n    "names_mardan": "skeleton", "names_elf": "bies", "names_nest": "thought_thief", "seal_camp": "wrzatnik", "cliff_hook": "giant_spider",\n}'),
    ('    "ford_tracks": "sign_generic", "camp_path": "sign_generic",\n}',
     '''    "ford_tracks": "sign_generic", "camp_path": "sign_generic",
    "flour_ledger": "lectern", "flour_shed": "trunk", "cistern_grate": "well", "names_mardan": "barrow_dug", "names_elf": "sign_generic",
    "cascade_sluice": "well", "seal_crate": "chest", "seal_camp": "campfire", "seal_registry": "lectern", "pass_watchtower": "campfire",
    "fort_lamps": "sign_generic", "cliff_eagle": "statue", "cliff_hook": "sign_generic",
}'''),
])

# ------------------------------------------------------------------ przedmioty i receptura
ed("gen_items.py", [('\nwrite("items", I)', '''
# --- część 46: przedmioty zadań i nagrody
item("flour_sack","Worek mąki z kuchni portowej","Worek z pieczęcią kuchni dla uchodźców w Walenhall. Ciężki i trochę zawilgły.","quest",0,2.0,4,rarity="rare")
item("mardan_tag","Tabliczka z mardańskiego kopca","Brązowa tabliczka zdjęta z tarczy poległego. Na odwrocie wydrapano siedem mardańskich imion – i jedno elfie.","quest",0,0.3,1,rarity="rare")
item("elven_ribbon","Wstążka Zielonego Hufca","Nadpalona zielona wstęga ze sztandaru elfów, którzy odeszli od wojsk Etherlina. Wyszyto na niej imiona.","quest",0,0.1,1,rarity="rare")
item("pilot_whistle","Gwizdek pilota","Kościany gwizdek Ewalda. Dwa krótkie, jeden długi – znak, że łódź może iść przez łachę.","quest",0,0.1,1,rarity="rare")
item("smuggler_note","Notatka przemytników","Kartka z rozkładem nocnych przeładunków. Na dole ktoś dopisał: „Numer XLII wymazany. L.”","quest",0,0.1,1,rarity="rare")
item("ship_pass","Bilet na rejs","Kwit z pieczęcią kapitanatu Walenhall. Uprawnia do jednego rejsu statkiem – oddajesz go przy wejściu na pokład.","misc",30,0.0,5,rarity="uncommon")
pot("thadwen_sun_balm","Słoneczny balsam z Thadwen","Gnomi balsam z miodu i proszku z pancerza tarczogrzbieta. Leczy, przyspiesza gojenie i chroni przed żarem.",45,{"heal":20,"statuses":S(("regeneration",40,1),("sun_ward",300,1))},"uncommon")
write("items", I)''')])
ed("gen_crafting.py", [('\nwrite("recipes", R)', '''
# część 46: przepis babki Pippy z Thadwen (nagroda za kaskadę)
rec("thadwen_sun_balm","Słoneczny balsam z Thadwen","thadwen_sun_balm",["honey","tarczogrzbiet_powder","water"],15)
write("recipes", R)''')])

# ------------------------------------------------------------------ Złodziej Myśli: śmierć uwalnia wspomnienia
s = rd("gen_monsters.py")
i = s.index('mon("thought_thief"')
j = s.index("\n", i)
line = s[i:j]
assert "death=" not in line
line2 = line[:line.rindex(")")] + ',death="flag:thought_thief_slain")'
s = s[:i] + line2 + s[j:]
wr("gen_monsters.py", s)

# ------------------------------------------------------------------ wieści-tropy i plotki
ed("gen_texts.py", [
    ('''LEAD = {
 "antryian": [''', '''LEAD = {
 "walenhall": [("…Bryn z kuchni portowej przelicza worki trzeci raz. Z dostawy z Atelborn zostały dwa z sześciu, a uchodźcy stoją w kolejce od świtu.","!queststarted:sq_flour",
               "journal:W Walenhall kucharka Bryn szuka zaginionej mąki z dostawy dla uchodźców. Jej kuchnia stoi przy nabrzeżu.")],
 "cienista_skala": [("…Aldis od cystern przysięga, że ktoś podbiera wodę nocą. Pół miasta patrzy przy tym w górę, na klasztor.","!queststarted:sq_cistern",
               "journal:W Cienistej Skale strażniczka cystern Aldis twierdzi, że ktoś nocą podbiera wodę.")],
 "mardania": [("…w Xulvanie kamieniarz Hadrek od miesiąca kuje tę samą tablicę. Rada nie może się zgodzić, czyje imiona wyryć na pomniku z Pól Popielnych.","!queststarted:sq_names",
               "discover:xulvan;journal:W Xulvanie trwa spór o imiona na pomniku poległych z Pól Popielnych. Kamieniarz Hadrek nie może skończyć tablicy.")],
 "xulvan": [("…sztorm zamulił kaskadę na Thadwen. Kanalarka Pippa szuka kogoś, kto się nie boi błota po pas.","!queststarted:sq_cascade",
               "discover:wyspa_thadwen;journal:Na Wyspie Thadwen kanalarka Pippa szuka pomocy przy zastawkach kaskady po sztormie.")],
 "galithia": [("…stara załoga z przełęczy nadawała lampami wiadomości do Żelaznego Fortu. Strażnica stoi pusta od lat, a kodu nikt już nie pamięta.","!flag:lamp_code",
               "journal:Na Mglistej Przełęczy stoi opuszczona strażnica, z której kiedyś nadawano lampami sygnały do Żelaznego Fortu.")],
 "antryian": ['''),
    ('''             "journal:Na jarmarku Wilhelm Karawaniarz szuka pomocy przeciw bandzie znad Czarnego Lustra. Jeździ po jarmarkach Ligortu.")],''',
     '''             "journal:Na jarmarku Wilhelm Karawaniarz szuka pomocy przeciw bandzie znad Czarnego Lustra. Jeździ po jarmarkach Ligortu."),
            ("…w Złotej Przystani znaleźli w trzcinach skrzynię z Jonduru – z całą pieczęcią. Faktor Brannoc chodzi po nabrzeżu czerwony jak burak.","!queststarted:sq_seal",
             "discover:zlota_przystan;journal:W Złotej Przystani faktor Brannoc z Jonduru głowi się nad skrzynią złota znalezioną w trzcinach Szepczącego Rozlewiska.")],'''),
])
# lead dla Ant-Ryianu (klif) – dopisany do istniejącej listy
s = rd("gen_texts.py")
key = '"quest:sq_lost_wagon;discover:czarny_brod;journal:Podsłuchana wieść: wóz kupca Tobiasza zaginął przy starym brodzie pod Czarnym Brodem.")'
assert s.count(key) == 1
s = s.replace(key, key + ''',
              ("…na Płaskowyżu Cieni podobno biegł kiedyś szlak po samym klifie. Wskazówkę wyryto ponoć w Korytarzu Bogów, pod skrzydłem kamiennego orła.","!flag:cliff_shelf_found",
               "journal:Mówią, że dawny szlak po klifie Płaskowyżu Cieni zaczyna się od wskazówki pod skrzydłem kamiennego orła w Korytarzu Bogów.")''')
# plotki po wykonaniu zadań
rum = {
 '              "Żelazny Fort trzyma Mglistą Przełęcz. Bez niego umarli zeszliby do Ligortu w tydzień."],':
 '''              "Żelazny Fort trzyma Mglistą Przełęcz. Bez niego umarli zeszliby do Ligortu w tydzień.",
              ("Kuchnia portowa w Walenhall znowu piecze chleb dla uchodźców. Bryn mówi, że mąka wróciła.","questdone:sq_flour"),
              ("W Żelaznym Forcie znowu palą lampy sygnałowe. Młodzi uczą się starego kodu przełęczy.","flag:fort_signal_done")],''',
 '              "Szamani Murahinów karmią pająki z ręki. Jedna kropla z ich flakonów i pająk rzuca się na wszystko, co się rusza."],':
 '''              "Szamani Murahinów karmią pająki z ręki. Jedna kropla z ich flakonów i pająk rzuca się na wszystko, co się rusza.",
              ("W Cienistej Skale zakratowali stary lanaryjski kanał. Aldis od cystern pierwszy raz od lat weszła na górę, do klasztoru.","questdone:sq_cistern;flag:cistern_abbot"),
              ("W Cienistej Skale zakratowali stary lanaryjski kanał. Gobliny nie piją już wody z cystern.","questdone:sq_cistern;!flag:cistern_abbot")],''',
 '              "Na Polach Popielnych ziemia jest szara od dawnych bitew elfów z Mardanami. Nocą chodzą tam biesy."],':
 '''              "Na Polach Popielnych ziemia jest szara od dawnych bitew elfów z Mardanami. Nocą chodzą tam biesy.",
              ("Na pomniku w Xulvanie wyryto imiona Mardanów i elfów z Zielonego Hufca, w jednym rzędzie. Stary Ewald czyta je na głos każdemu, kto przystanie.","questdone:sq_names;flag:names_all"),
              ("Na pomniku w Xulvanie wyryto imiona mardańskich poległych. Elfy kładą wieczorem liście pod tablicą.","questdone:sq_names;flag:names_mardan"),
              ("Na Thadwen woda znowu spływa po tarasach. Gnomy mówią, że plony będą jak przed sztormem.","questdone:sq_cascade")],''',
}
for a, b in rum.items():
    nl = "\r\n" if "\r\n" in s else "\n"
    a2 = a.replace("\n", nl); b2 = b.replace("\n", nl)
    assert s.count(a2) == 1, a[:60]
    s = s.replace(a2, b2)
wr("gen_texts.py", s)
s = rd("gen_texts.py")
k = '"Leśne krasnoludy mają gdzieś w Wilczych Borach miasto ukryte w dwóch skałach. Bliźniacze Skały – tylko nikt nie wie, gdzie dokładnie."]'
assert s.count(k) == 1
s = s.replace(k, k[:-1] + ''',
            ("Pisarz portowy ze Złotej Przystani siedzi w lochu. Krasnoludzki faktor sam liczy teraz skrzynie z Jonduru.","questdone:sq_seal")]''')
wr("gen_texts.py", s)

# ------------------------------------------------------------------ opat: Aldis na górze
ed("gen_story.py", [('''      alts=[("questdone:sq_monastery","Opat słucha wiatru w szczelinach i uśmiecha się. „Słyszysz? To twoja pieśń, {g:wędrowcze|wędrowczyni}. Buaan jej nie zapomni.”")]),''',
'''      alts=[("questdone:sq_monastery","Opat słucha wiatru w szczelinach i uśmiecha się. „Słyszysz? To twoja pieśń, {g:wędrowcze|wędrowczyni}. Buaan jej nie zapomni.”"),
            ("flag:cistern_abbot","Opat trzyma w dłoniach gliniany kubek z wodą z dolnej cysterny. „Aldis przyszła tu wczoraj. Pierwszy raz od dwudziestu lat. Wiatr nie zagłuszył ani jednego jej słowa.”")]),''')])

# ------------------------------------------------------------------ rozmowy
DLG = r'''
# ======================================================================= część 46: lokalne otwarcia i obrzeża mapy
# --- Walenhall: Mąka dla nabrzeża (poziom 1)
dlg("dlg_kucharka_bryn",
    n("start","Krasnoludka w fartuchu białym od mąki miesza w kotle wielkim jak beczka. Za nią, pod daszkiem, czeka kolejka uchodźców z miskami. „Jak nie {g:przyniosłeś|przyniosłaś} mąki, to chociaż nie stój w przejściu.”",[
        o("Czego brakuje?","q","!queststarted:sq_flour"),
        o("[Mąka] Mam twoje worki.","done","quest:sq_flour=report;item:flour_sack>=4"),
        o("[Mąka] Gdzie mam szukać?","hint","quest:sq_flour=find"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_flour;flag:flour_osmund_spared","Bryn wyjmuje z pieca bochny, a Osmund nosi wodę od studni, nie podnosząc oczu. „Pracuje za darmo, póki nie odrobi. Siadaj, zjesz z nami.”"),
            ("questdone:sq_flour","Bryn wyjmuje z pieca bochny i rzuca ci jeden przez ladę. „Dla ciebie zawsze znajdzie się kromka. Kolejka sama się nie nakarmi.”")]),
    n("q","„Statek z Atelborn wyładował sześć worków mąki – dar tamtejszej świątyni dla uchodźców. Do mojej kuchni doszły dwa.” Stuka chochlą o kocioł. „Osmund z magazynu mówi, że tyle było w kwicie. A ja mówię, że w porcie kłamie się szybciej, niż łowi ryby. Znajdź resztę, a kapitanat da ci bilet na rejs – mają u mnie dług za zupę.”",[
        o("Znajdę tę mąkę.","end",None,"quest:sq_flour;journal:Bryn z kuchni portowej w Walenhall dostała dwa worki mąki z sześciu. Magazynier Osmund twierdzi, że tyle było w kwicie."),
        o("Nie teraz.","start")]),
    n("hint","„Księga wyładunków leży przy przystani. Osmund wpisuje do niej każdy worek, tylko pisze tak, że sam Vinri by się nie doczytał. Zacznij od niej.”",[o("Rozumiem.","end")]),
    n("done","Bryn rozcina worek nożem i zanurza rękę w mące aż po łokieć. „Sucha. Dzięki Vinriemu, sucha.” Odwraca się do kolejki. „Jutro będzie chleb!” Potem wciska ci do ręki zmięty kwit z pieczęcią kapitanatu. „Bilet na rejs. Durvan, Atelborn, dokąd chcesz – jeden raz.”",[
        o("Smacznego.","end",None,"take:flour_sack:4;complete:sq_flour")],
      alts=[("flag:flour_osmund_reported","Bryn rozcina worek nożem i zanurza rękę w mące aż po łokieć. „Sucha. Dzięki Vinriemu, sucha.” Spogląda w stronę nabrzeża, gdzie Osmund siedzi w dybach. „Niech posiedzi. Ludzie w kolejce mają na co patrzeć.” Potem wciska ci do ręki zmięty kwit z pieczęcią kapitanatu. „Bilet na rejs. Durvan, Atelborn, dokąd chcesz – jeden raz.”")]))
dlg("dlg_magazynier_osmund",
    n("start","Chudy mężczyzna w poplamionym kaftanie liczy beczki, poruszając bezgłośnie ustami. Na twój widok zatrzaskuje księgę. „Magazyn zamknięty. To znaczy otwarty, ale nie dla każdego.”",[
        o("W księdze ktoś przerobił sześć worków na dwa.","confront","quest:sq_flour;flag:flour_ledger;!flag:flour_osmund_talked"),
        o("Co trzymasz w magazynie?","store"),
        o("Bywaj.","end")],
      alts=[("flag:flour_osmund_spared","Osmund dźwiga wiadra od studni do kuchni Bryn. Kiwa ci głową i nic nie mówi."),
            ("flag:flour_osmund_reported","Osmund ma na nadgarstkach czerwone pręgi po dybach. Liczy beczki i nie patrzy w twoją stronę.")]),
    n("store","„Sól, smołę, liny. I to, co kapitanat każe przechować.” Wzrusza ramionami. „Mąka z Atelborn? Dwa worki. Jak w kwicie.”",[o("Rozumiem.","start")]),
    n("confront","Osmund blednie i zerka na drzwi, jakby liczył, ile do nich kroków. „Żona i dwie córki siedzą w Lipowym Gaju, pod samą palisadą. Kapitan Mewy weźmie je na pokład za cztery worki mąki – u niego na statku głodują gorzej niż tutaj.” Przełyka ślinę. „Schowałem je w szopie za falochronem. Jeszcze nie zdążyłem oddać.”",[
        o("Powiem o tym Hrodvarowi.","report",None,"flag:flour_osmund_talked;flag:flour_osmund_reported;flag:flour_shed_known;rep:galithia:3;journal:Osmund schował cztery worki w szopie za falochronem. {g:Zgłosiłem|Zgłosiłam} to kasztelanowi Hrodvarowi."),
        o("Oddaj mąkę uchodźcom, a ja nic nie {g:widziałem|widziałam}.","spare",None,"flag:flour_osmund_talked;flag:flour_osmund_spared;flag:flour_shed_known;journal:Osmund schował cztery worki w szopie za falochronem. Obiecał, że odpracuje to w kuchni Bryn.")]),
    n("report","„Rozumiem.” Osmund siada na beczce i zakrywa twarz dłońmi. „Szopa jest otwarta. Zabierz worki, zanim przyjdzie straż.”",[LEAVE]),
    n("spare","Osmund kiwa głową tak szybko, że trzęsie mu się broda. „Odpracuję. Będę nosił Bryn wodę, aż odrobię każdy worek. Szopa jest otwarta – zabierz je.”",[LEAVE]))
dlg("dlg_flour_ledger",
    n("start","Na pulpicie przy przystani leży księga w skórzanej oprawie, przyciśnięta kamieniem przed wiatrem. Ostatni wpis: „Kupiec z Atelborn – mąka dla kuchni portowej, worków 6”. Ktoś przekreślił szóstkę i wpisał dwójkę – innym atramentem.",[
        o("[Zapamiętaj wpis]","end","quest:sq_flour;!flag:flour_ledger","flag:flour_ledger;journal:W księdze wyładunków ktoś przerobił sześć worków mąki na dwa, innym atramentem. Osmund ma coś do wyjaśnienia."),
        o("[Obejrzyj deski pomostu]","trail","quest:sq_flour;flag:flour_ledger;!flag:flour_found"),
        LEAVE]),
    n("trail","Między deskami pomostu bieli się mąka. Ciągnie się wąską smugą wzdłuż nabrzeża, aż do falochronu – jakby ktoś niósł na plecach przetarty worek.",[
        o("[Idź śladem]","end",None,"flag:flour_shed_known;journal:Smuga mąki prowadzi z przystani do szopy za falochronem."),LEAVE]))
dlg("dlg_flour_shed",
    n("start","Rybacka szopa z desek, które dawno straciły kolor. Drzwi trzymają się na jednym zawiasie. W środku pachnie smołą i mokrymi sieciami.",[
        o("[Przeszukaj szopę]","sacks","quest:sq_flour=find;!flag:flour_found"),
        LEAVE],
      alts=[("flag:flour_found","Pusta szopa. Na klepisku został tylko biały ślad po workach.")]),
    n("sacks","Za stertą sieci stoją cztery worki z pieczęcią kuchni portowej. Pod podłogą coś szeleści – szczury też znalazły mąkę i nie zamierzają się nią dzielić.",[
        o("[Zabierz worki]","end",None,"give:flour_sack:4;flag:flour_found;spawn:rat:3;journal:Cztery worki mąki były w szopie za falochronem. Trzeba je zanieść Bryn.")]))

# --- Cienista Skała: Woda pod skałą (poziom 2)
dlg("dlg_strazniczka_aldis",
    n("start","Valoranka o dłoniach spękanych od wapna stoi przy kamiennej cembrowinie. Nad nią przewisa skała, więc nawet w południe jest tu chłodno. „Woda z cystern jest dla karawan i dla miasta. Nie dla złodziei.”",[
        o("Ktoś kradnie wodę?","q","!queststarted:sq_cistern"),
        o("[Cysterny] Złodzieje nie przyjdą już kanałem.","done","quest:sq_cistern=report"),
        o("[Cysterny] Gdzie mam szukać?","hint","quest:sq_cistern=hunt"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_cistern;flag:cistern_abbot","„Byłam na górze, u opata.” Aldis wyciera ręce w fartuch, jakby sama w to nie wierzyła. „Pierwszy raz od dwudziestu lat. Napiliśmy się wody. Z jednej cysterny.”"),
            ("questdone:sq_cistern","Aldis stuka knykciem w nową kratę na wylocie kanału. „Żelazo od kowala, kłódka ode mnie. Niech teraz który spróbuje.”")]),
    n("q","„Co noc ubywa na dwie dłonie. W suchą porę to tyle, ile wypija cała karawana.” Spogląda w górę, na tarasy klasztoru. „Elfy z góry mówią, że to nie one. Ale mnisi potrzebują wody do swoich szczelin, a schodzą tu tylko nocą.” Zaciska usta. „Popilnuj cystern po zmroku. Jeśli to oni, chcę to wiedzieć. Jeśli nie – też.”",[
        o("Popilnuję.","end",None,"quest:sq_cistern;journal:Aldis, strażniczka cystern w Cienistej Skale, mówi, że co noc ubywa wody. Podejrzewa mnichów z klasztoru."),
        o("Nie teraz.","start")]),
    n("hint","„Przy cembrowinie jest stara kratka, jeszcze z czasów Lanarów. Mówią, że pod skałą biegną ich kanały, ale nikt tam nie schodzi.” Wzrusza ramionami. „Złodziej przychodzi nocą. Ty też przyjdź nocą.”",[o("Rozumiem.","end")]),
    n("done","Aldis słucha o goblinach i lanaryjskim kanale bez słowa. Potem długo patrzy w górę, na klasztor. „Dwadzieścia lat podejrzewałam nie tych, co trzeba.” Odlicza ci monety i dorzuca pełne bukłaki. „Kowal zakratuje wylot jeszcze dziś.”",[
        o("Opat powinien to usłyszeć od ciebie.","end",None,"complete:sq_cistern;flag:cistern_abbot;rep:antryian:2;journal:Aldis obiecała, że sama pójdzie do opata Aethana."),
        o("Dobrze, że już po wszystkim.","end",None,"complete:sq_cistern")]))
dlg("dlg_cistern_grate",
    n("start","Pod cembrowiną cysterny, w cieniu skały, ziemię przecina zardzewiała kratka. Pod nią ciemność, chłód i szum wody gdzieś głęboko. Na prętach wyryto lanaryjski znak wiatru.",[
        o("[Obejrzyj kratkę]","tracks","quest:sq_cistern=hunt;!night"),
        o("[Zaczaj się przy kratce]","ambush","quest:sq_cistern=hunt;night;!near:goblin"),
        LEAVE]),
    n("tracks","Jeden pręt jest wygięty na tyle, że przecisnąłby się tędy ktoś drobny. Na rdzy zostały ślady małych, szponiastych dłoni, a w szczelinie tkwi czerwone pióro – takie noszą gobliny z Krwawych Piór. Złodziej przychodzi nocą.",[
        o("[Wróć po zmroku]","end",None,"flag:cistern_tracks;journal:Pod lanaryjską kratką przy cysternie są ślady goblinów i czerwone pióro Krwawych Piór. Złodzieje przychodzą nocą.")]),
    n("ambush","Czekasz w cieniu cembrowiny. Długo po północy kratka zgrzyta. Z ciemności wysuwają się drobne sylwetki z pustymi bukłakami – gobliny. Pierwszy zamiera, kiedy cię widzi.",[
        o("[Zaatakuj]","end",None,"flag:cistern_ambush;spawn:goblin:3;journal:Nocą lanaryjskim kanałem wchodzą do miasta gobliny z Krwawych Piór i kradną wodę z cysterny.")]))

# --- Xulvan, Pola Popielne, Płaczący Las: Imiona na pomniku (poziom 6)
dlg("dlg_kamieniarz_hadrek",
    n("start","Mężczyzna z zarostem siwym od kamiennego pyłu stoi nad płytą. Połowa jest gładka, na drugiej wykuto kilkanaście imion. „Rada Xulvanu zamówiła tablicę na pomnik poległych z Pól Popielnych. Dłuto mam ostre. Gorzej z imionami.”",[
        o("Czemu tablica stoi niedokończona?","q","!queststarted:sq_names"),
        o("[Pomnik] Mam świadectwa z Pól Popielnych i wspomnienia Ewalda.","done","quest:sq_names=report"),
        o("[Pomnik] Od czego zacząć?","hint","quest:sq_names"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_names;flag:names_all","Hadrek przeciera szmatką świeżo wykute litery. Mardańskie i elfie imiona stoją na tablicy w jednym rzędzie. „Pół Rady się obraziło, druga połowa przyszła z kwiatami. Znaczy, dobrze wyszło.”"),
            ("questdone:sq_names","Hadrek przeciera szmatką świeżo wykute litery. „Mardańskie rodziny mają swoje imiona. Elfy przychodzą wieczorem i kładą liście pod tablicą. Nikt im nie broni.”")]),
    n("q","„Lista spłonęła razem ze starym ratuszem. Mardańskie rodziny chcą swoich synów na tablicy – i słusznie. Ale elfy z dolnego portu mówią, że na Polach Popielnych zginęli też ich przodkowie. Ci z Zielonego Hufca, którzy odeszli od wojsk Etherlina i osłaniali uciekinierów w drodze do Płaczącego Lasu.” Odkłada dłuto. „Mardanie mówią, że to bajka. Jedyny, kto pamiętał wszystkich, to stary Ewald – jako chłopak nosił walczącym wodę. Ale wiosną poszedł do Płaczącego Lasu na grób brata i wrócił pusty. Pamięciożerca.”",[
        o("Sprawdzę, co zostało na Polach Popielnych.","end",None,"quest:sq_names;journal:Hadrek z Xulvanu nie może skończyć tablicy na pomniku poległych z Pól Popielnych. Mardańskie rodziny i elfy spierają się o imiona. Jedyny świadek, stary Ewald, stracił wspomnienia w Płaczącym Lesie."),
        o("Nie teraz.","start")]),
    n("hint","„Na Polach Popielnych zostały kopce, które usypali Mardanie, i resztki elfich obozów. Przynieś, co da się przeczytać.” Hadrek zniża głos. „A Ewald… Mówią, że Pamięciożerca oddaje to, co zabrał, jeśli coś przypomni mu właściciela. Albo jeśli zginie. Ewald zawsze nosił przy sobie gwizdek pilota.”",[o("Rozumiem.","end")]),
    n("done","Hadrek kładzie na płycie tabliczkę z kopca i elfią wstęgę. Obok siada Ewald i zaczyna mówić – imię po imieniu, powoli, jakby czytał je z wody. Mardańskie. Elfie. Znowu mardańskie. Kamieniarz zapisuje kredą wszystko, co słyszy. „No to wiemy. Teraz trzeba zdecydować, co wyryję.”",[
        o("Wyryj wszystkich, którzy tam zginęli.","end",None,"take:mardan_tag:1;take:elven_ribbon:1;take:pilot_whistle:1;flag:names_all;rep:mardania:5;complete:sq_names;journal:Na pomniku w Xulvanie stanęły imiona Mardanów i elfów z Zielonego Hufca, w jednym rzędzie."),
        o("Wyryj imiona Mardanów. Elfy niech mają własną tablicę.","end",None,"take:mardan_tag:1;take:elven_ribbon:1;take:pilot_whistle:1;flag:names_mardan;rep:mardania:2;gold:60;complete:sq_names;journal:Na pomniku w Xulvanie stanęły imiona Mardanów. Mardańskie rodziny dorzuciły się do zapłaty.")],
      alts=[("flag:thought_thief_slain;!flag:names_memory","Hadrek kładzie na płycie tabliczkę z kopca i elfią wstęgę. Ewald siada obok i mówi – imię po imieniu, z długimi przerwami. Wspomnienia wróciły do niego połamane: pamięta imiona, ale nie twarze. Nawet twarzy brata. Kamieniarz zapisuje kredą wszystko, co słyszy. „No to wiemy. Teraz trzeba zdecydować, co wyryję.”")]))
dlg("dlg_pilot_ewald",
    n("start","Starzec siedzi na pachołku przy nabrzeżu i patrzy na łachy u ujścia Kentry. Na szyi ma rzemień, a na nim kościany gwizdek. „Czy my się znamy? Przepraszam. Ostatnio wszyscy są dla mnie nowi.”",[
        o("Co to za gwizdek?","whistle","quest:sq_names;!item:pilot_whistle;!flag:names_memory;!flag:thought_thief_slain"),
        o("Jak się czujesz?","feel"),
        o("Bywaj.","end")],
      alts=[("flag:names_memory","Ewald stuka palcem w pachołek w rytmie, który coś znaczy. „Dwa krótkie, jeden długi – łódź może iść przez łachę. Pamiętam. Pamiętam brata, pamiętam wszystkich.” Uśmiecha się. „Siadaj. Opowiem ci o Polach Popielnych.”"),
            ("flag:thought_thief_slain","Ewald patrzy na wodę. „Wróciły do mnie imiona. Wszystkie. Tylko twarzy nie widzę – jakby ktoś starł je mokrą dłonią. Nawet twarzy brata.” Milknie. „Lepsze to niż nic.”")]),
    n("whistle","Ewald obraca gwizdek w palcach. „Nie wiem. Ale kiedy na niego patrzę, robi mi się ciepło. Jakbym coś komuś obiecał.” Zdejmuje rzemień przez głowę i podaje ci go. „Weź. Może tobie przypomni więcej niż mnie.”",[
        o("[Weź gwizdek]","end",None,"give:pilot_whistle:1;journal:Ewald dał mi swój kościany gwizdek pilota. Może Pamięciożerca rozpozna po nim jego wspomnienia.")]),
    n("feel","„Dobrze. Chyba. Wiesz, że pół życia prowadziłem statki przez łachy? Tak mówią. Wierzę im.”",[o("Trzymaj się.","start")]))
dlg("dlg_names_mardan",
    n("start","Niski kopiec z kamieni, zarośnięty szarą trawą. W ziemię wbito rzędem tarcze, tak przerdzewiałe, że kruszą się pod palcami. Na jednej wciąż trzyma się brązowa tabliczka.",[
        o("[Zdejmij tabliczkę]","tag","quest:sq_names;!item:mardan_tag;!flag:names_tag_taken"),LEAVE]),
    n("tag","Z przodu tabliczki – godło mardańskiego rodu. Na odwrocie ktoś wydrapał nożem siedem imion. Pod nimi, krzywo, jakby w pośpiechu, ósme: „Aelith, z Hufca. Osłoniła nas przy brodzie.”",[
        o("[Zabierz tabliczkę]","end",None,"give:mardan_tag:1;flag:names_tag_taken;journal:Na tabliczce z mardańskiego kopca wydrapano siedem mardańskich imion – i jedno elfie, z Zielonego Hufca.")]))
dlg("dlg_names_elf",
    n("start","Z popiołu sterczy złamane drzewce. Sztandar spłonął niemal do końca, ale przy drzewcu ocalał pas zielonego płótna, przewiązany jak wstęga.",[
        o("[Rozwiąż wstęgę]","ribbon","quest:sq_names;!item:elven_ribbon;!flag:names_ribbon_taken"),LEAVE]),
    n("ribbon","Na zielonej wstędze wyszyto srebrną nicią imiona – elfie, po kilka w rzędzie. Na samym końcu, innym ściegiem, ktoś dodał jedno mardańskie: „Doran, syn kowala. Pokazał nam drogę przez las.”",[
        o("[Zabierz wstęgę]","end",None,"give:elven_ribbon:1;flag:names_ribbon_taken;journal:Na wstędze ze spalonego sztandaru wyszyto imiona elfów z Zielonego Hufca – i jedno mardańskie.")]))
dlg("dlg_names_nest",
    n("start","Między korzeniami powietrznymi wisi gniazdo uplecione z lian, szmat i pasm włosów. W środku leżą drobiazgi: guzik, dziecięcy bucik, pierścień. Wokół panuje dziwna cisza – nawet deszcz zdaje się tu padać ciszej.",[
        o("[Zagwiżdż: dwa krótkie, jeden długi]","peace","quest:sq_names=memory;item:pilot_whistle"),
        o("[Czekaj na Pamięciożercę]","wait","quest:sq_names=memory;!item:pilot_whistle"),
        LEAVE],
      alts=[("flag:names_memory|flag:thought_thief_slain","Gniazdo jest puste. Ktoś – albo coś – zabrało z niego wszystkie drobiazgi.")]),
    n("peace","Gwizd przeszywa wilgotną ciszę. Z korony drzewa sfruwa purpurowa istota o nietoperzych uszach i siada na krawędzi gniazda. Patrzy na gwizdek, potem na ciebie. Przez chwilę widzisz łachy u ujścia Kentry, łódź, chłopca z wiadrem wody i długi szereg twarzy. Potem obraz gaśnie, a Pamięciożerca odlatuje w głąb lasu.",[
        o("[Zapamiętaj wszystko]","end",None,"flag:names_memory;despawn:thought_thief;journal:Pamięciożerca rozpoznał gwizdek Ewalda i oddał jego wspomnienia. Trzeba wracać do Xulvanu.")]),
    n("wait","Czekasz. Coś obserwuje cię z koron drzew – czujesz to na karku. Pamięciożerca nie zejdzie do obcego. Trzeba go zmusić do walki albo przynieść coś, co rozpozna.",[LEAVE]))

# --- Wyspa Thadwen: Kaskada (poziom 3)
dlg("dlg_kanalarka_pippa",
    n("start","Gnomka w słomkowym kapeluszu, umazana błotem po łokcie, stoi nad pustym korytem. Wyżej, na zboczu, schną tarasy z krzewami owocowymi. „Sztorm. Trzy dni deszczu i kaskada zamulona. A teraz susza, bo woda nie ma którędy płynąć. Ładnie, co?”",[
        o("Mogę pomóc?","q","!queststarted:sq_cascade"),
        o("[Kaskada] Woda doszła do wszystkich tarasów.","done","quest:sq_cascade=report"),
        o("[Kaskada] Jak działają zastawki?","rules","quest:sq_cascade=fix"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_cascade;since:cascade_done<1","Pippa siedzi na brzegu koryta i macha nogami nad płynącą wodą. „Woda musi przejść przez wszystkie tarasy. Wróć jutro, zobaczysz, jak się zazieleni.”"),
            ("questdone:sq_cascade","Pippa pokazuje ci zielone tarasy. „Widzisz? Tak to ma wyglądać. Jak będziesz {g:głodny|głodna}, zerwij sobie coś. Ale tylko z dolnego tarasu!”")]),
    n("q","„Trzy zastawki. Górna przy źródle, środkowa między tarasami, dolna nad wioską. Środkowa jest zatkana mułem, a ja mam metr wzrostu i raz już mnie porwało.” Patrzy na ciebie z dołu, z nadzieją. „Ty jesteś {g:wyższy|wyższa}. Odetkasz?”",[
        o("Odetkam.","rules",None,"quest:sq_cascade;journal:Pippa z Thadwen poprosiła o odetkanie zamulonej kaskady zastawek nad tarasami."),
        o("Nie teraz.","start")]),
    n("rules","„Słuchaj uważnie, bo drugi raz nie wyciągnę cię z koryta.” Pippa liczy na palcach. „Muł da się wybrać tylko wtedy, gdy kanał jest pusty. Woda płynie od źródła w dół: górna zastawka puszcza ją na górny taras, a dalej przez środkową na środkowy. Dolna zastawka jest nad wioską – jeśli będzie otwarta, kiedy ruszy cała woda, zaleje chaty, zanim tarasy się napiją. Dolny taras pije na końcu, przez dolną zastawkę.” Uśmiecha się szeroko. „Proste, nie?”",[o("Spróbuję.","end")]),
    n("done","Pippa biegnie wzdłuż koryta, chlapiąc błotem, i krzyczy coś do gnomów na tarasach. Wraca zdyszana. „Wszystkie trzy tarasy! I ani jednej zalanej chaty!” Wciska ci w ręce słoiki i zwitek papieru. „Słoneczny balsam. A to przepis mojej babki – nikomu z lądu go nie dałyśmy. Do jutra zobaczysz, jak tarasy się zazielenią.”",[
        o("Dziękuję.","end",None,"complete:sq_cascade;stamp:cascade_done")]))
dlg("dlg_cascade_sluice",
    n("start","Trzy drewniane zastawki na kamiennym korycie, jedna nad drugą. Górna stoi przy źródle, środkowa między tarasami, dolna tuż nad dachami wioski. Koryto pod środkową zapchały muł i połamane gałęzie.",[
        o("Górna zastawka jest otwarta. [Zamknij ją]","start","quest:sq_cascade=fix;!var:cas_g=1","var:cas_g=1;msg:Opuszczasz górną zastawkę. Woda w korycie opada i po chwili zostaje samo błoto."),
        o("Górna zastawka jest zamknięta. [Otwórz ją]","g_jam","quest:sq_cascade=fix;var:cas_g=1;!var:cas_s=1","var:cas_g=0"),
        o("Górna zastawka jest zamknięta. [Otwórz ją]","flood","quest:sq_cascade=fix;var:cas_g=1;var:cas_s=1;!var:cas_d=1"),
        o("Górna zastawka jest zamknięta. [Otwórz ją]","terraces","quest:sq_cascade=fix;var:cas_g=1;var:cas_s=1;var:cas_d=1","var:cas_g=0;flag:cas_upper_ok"),
        o("Środkowa zastawka jest zamulona. [Wybierz muł]","mud_wet","quest:sq_cascade=fix;!var:cas_s=1;!var:cas_g=1"),
        o("Środkowa zastawka jest zamulona. [Wybierz muł]","mud_dry","quest:sq_cascade=fix;!var:cas_s=1;var:cas_g=1","var:cas_s=1;time:60"),
        o("Dolna zastawka jest otwarta. [Zamknij ją]","start","quest:sq_cascade=fix;!var:cas_d=1","var:cas_d=1;msg:Opuszczasz dolną zastawkę. Wioska pod nią jest bezpieczna."),
        o("Dolna zastawka jest zamknięta. [Otwórz ją]","start","quest:sq_cascade=fix;var:cas_d=1;!flag:cas_upper_ok","var:cas_d=0;msg:Podnosisz dolną zastawkę. Kanał pod nią jest pusty – woda nie dotarła jeszcze tak nisko."),
        o("Dolna zastawka jest zamknięta. [Otwórz ją]","success","quest:sq_cascade=fix;var:cas_d=1;flag:cas_upper_ok","var:cas_d=0"),
        LEAVE],
      alts=[("flag:thadwen_irrigated","Woda płynie równo przez wszystkie trzy zastawki i rozlewa się po tarasach. W kanałach cicho pluska.")]),
    n("g_jam","Woda wraca do koryta i staje na zamulonej środkowej zastawce. Górny taras ma jej po brzegi, reszta dalej schnie.",[o("[Wróć do zastawek]","start")]),
    n("flood","Woda rusza wszystkimi kanałami naraz i przez otwartą dolną zastawkę spada prosto na wioskę. Z dołu słychać krzyk, a potem przekleństwa po gnomiemu. Ktoś na górze w pośpiechu z powrotem zamyka górną zastawkę.",[o("[Wróć do zastawek]","start")]),
    n("terraces","Woda spływa na górny taras, przelewa się przez oczyszczoną środkową zastawkę i napełnia środkowy taras. Dolna zastawka trzyma – wioska jest sucha. Został już tylko dolny taras.",[o("[Wróć do zastawek]","start")]),
    n("mud_wet","Wchodzisz do koryta. Nurt od razu podcina ci nogi, wyrywa z rąk łopatę i niesie ją aż do wioski. Wygrzebujesz się na brzeg {g:mokry|mokra} po pas. Z wodą w kanale nic tu nie zrobisz.",[o("[Wróć do zastawek]","start")]),
    n("mud_dry","W pustym korycie muł sięga ci do kolan. Wybierasz go łopatą i garściami, wyrzucasz połamane gałęzie. Po godzinie środkowa zastawka chodzi lekko jak drzwi w karczmie.",[o("[Wróć do zastawek]","start")]),
    n("success","Podnosisz dolną zastawkę. Woda z pełnego środkowego tarasu spływa łagodnie na dolny, rozlewa się między rzędami krzewów i dopiero nadmiar schodzi do wioski wąskim kanałem obok chat. Na dole ktoś klaszcze, a gnomy na tarasach podnoszą motyki.",[
        o("[Wróć do Pippy]","end",None,"flag:thadwen_irrigated;stamp:thadwen_irrigated;journal:Woda z kaskady doszła do wszystkich tarasów Thadwen, a wioska została sucha. Pippa czeka na wieści.")]))

# --- Złota Przystań i Szepczące Rozlewisko: Pieczęć bez rysy (poziom 4)
dlg("dlg_faktor_brannoc",
    n("start","Krasnolud w kaftanie z mosiężnymi guzami stoi nad okutą skrzynią i mruczy pod nosem liczby. „Jondur płaci Farnie złotem, a Farna oddaje błoto. Czego?”",[
        o("Co się stało?","q","!queststarted:sq_seal"),
        o("[Pieczęć] Wiem, kto za tym stoi.","proof","quest:sq_seal=report"),
        o("[Pieczęć] Mam dwa ślady: rejestr i skrzynię w trzcinach.","twoclues","quest:sq_seal=proof;flag:seal_clue_boat;flag:seal_clue_registry"),
        o("[Pieczęć] Od czego zacząć?","hint","quest:sq_seal=proof"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_seal","Brannoc liczy skrzynie sam, z rejestrem pod pachą. „Odkąd Lorens siedzi, nie zginął ani jeden worek gwoździ. Jondur pamięta przysługi.”"),
            ("flag:seal_bribed","Brannoc patrzy na ciebie spode łba. „Podobno Lorens kupił sobie nowe buty. Ciekawe, za co.”")]),
    n("q","„Barka z Jonduru przypłynęła z dwunastoma skrzyniami. W rejestrze na nabrzeżu jest jedenaście, a numeru czterdzieści dwa w ogóle tam nie ma.” Uderza pięścią w wieko. „Wczoraj rybak znalazł w trzcinach na Szepczącym Rozlewisku skrzynię z naszą pieczęcią – nienaruszoną. Numer czterdzieści dwa. Ktoś tu kręci, a ja chcę wiedzieć kto, zanim Jondur każe zapłacić mnie.”",[
        o("Dowiem się.","end",None,"quest:sq_seal;discover:szepczace_rozlewisko;journal:Faktor Brannoc ze Złotej Przystani: z barki z Jonduru zniknęła skrzynia złota XLII. Rejestr na nabrzeżu jej nie zna, a rybak znalazł ją w trzcinach Szepczącego Rozlewiska – z całą pieczęcią."),
        o("Nie teraz.","start")]),
    n("hint","„Obejrzyj tę skrzynię w trzcinach – tylko uważaj, rozlewisko lubi połykać ludzi. Zajrzyj do rejestru na nabrzeżu. A jak ktoś się zacznie pocić w rozmowie, to też jest jakiś ślad.”",[o("Rozumiem.","end")]),
    n("twoclues","Brannoc słucha o łodzi przemytników i o wyskrobanej stronie rejestru. Powoli czerwienieje. „Rejestr prowadzi Lorens. Tylko on ma klucz do szafy z księgami.” Prostuje się. „To wystarczy. Resztę wyciągnie z niego straż.”",[
        o("Zrób z tym porządek.","proof",None,"flag:seal_proof")]),
    n("proof","„Lorens.” Brannoc wypowiada to imię tak, jakby splunął. „Zawołam straż. Skrzynię z trzcin przywiozą jeszcze dziś – pieczęć cała, więc złoto jest w środku.” Odlicza ci monety z ciężkiej sakiewki. „Jondur pamięta przysługi. I długi.”",[
        o("Bywaj.","end",None,"complete:sq_seal")]))
dlg("dlg_pisarz_lorens",
    n("start","Szczupły pisarz w okularach na sznurku przewraca kartki rejestru i nie podnosi wzroku. „Ładunki zgłasza się przed południem. Po południu piszę.”",[
        o("Skrzynia czterdzieści dwa leży w trzcinach. Twój rejestr jej nie zna.","press","quest:sq_seal=proof;flag:seal_clue_boat|flag:seal_clue_registry"),
        o("Co tak piszesz?","write"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_seal","Lorens ma na nadgarstkach ślady po kajdanach. Straż kazała mu przepisać cały rejestr od nowa – za darmo, pod okiem faktora."),
            ("flag:seal_bribed","Lorens uśmiecha się do ciebie znad rejestru. „Wszystko się zgadza. Co do skrzyni.”")]),
    n("write","„Wszystko. Każdą skrzynię, każdy worek, każdą beczkę. Gdyby nie ja, w tym porcie nikt by nie wiedział, co ma.”",[o("Rozumiem.","start")]),
    n("press","Lorens przestaje pisać. Pióro drży mu w palcach, atrament kapie na kartkę. „To pomyłka. Barka przypłynęła późno, numery się zamazały.” Zniża głos. „Słuchaj. Sto dwadzieścia talorów. Skrzynia i tak wróci do faktora, nikt nie straci złota, a ja nie stracę głowy.”",[
        o("[Ogłada] Pomyłka? To powiesz straży. Albo powiesz prawdę mnie.","confess","oglada>=6","flag:seal_proof"),
        o("Rejestr wyskrobano, a skrzynię zdjęto na łódź przemytników. Dość kłamstw.","confess","flag:seal_clue_boat;flag:seal_clue_registry","flag:seal_proof"),
        o("[Weź 120 talorów]","bribe",None,"flag:seal_bribed;gold:120;fail:sq_seal"),
        o("Jeszcze wrócę.","end")]),
    n("confess","Lorens zdejmuje okulary i długo je przeciera. „Przemytnicy z rozlewiska płacili mi za numery. Wymazywałem jedną skrzynię z rejestru, a oni zdejmowali ją z barki nocą, przy trzcinach. Tym razem łódź się wywróciła i musieli ją porzucić.” Wkłada okulary z powrotem. „Powiedz faktorowi. I tak już wie, prawda?”",[
        o("[Odejdź]","end",None,"journal:Pisarz Lorens przyznał, że wymazywał skrzynie z rejestru dla przemytników z rozlewiska. Trzeba to powiedzieć faktorowi Brannocowi.")]),
    n("bribe","Lorens odlicza monety pod pulpitem, szybko i bez patrzenia. „Faktor dostanie skrzynię. Ty dostałeś swoje. Zapomnijmy o tym.”",[LEAVE]))
dlg("dlg_seal_crate",
    n("start","W trzcinach, na wpół zanurzona w mule, leży okuta skrzynia. Pieczęć Jonduru na wieku jest cała – głęboki odcisk młota i góry. Obok wymalowano numer: XLII.",[
        o("[Percepcja] Przyjrzyj się skrzyni","look","quest:sq_seal;!flag:seal_clue_boat;percepcja>=6"),
        o("[Przetrwanie] Odczytaj ślady w mule","look","quest:sq_seal;!flag:seal_clue_boat;survival>=15"),
        o("[Obejrzyj skrzynię]","plain","quest:sq_seal;!flag:seal_clue_boat"),
        LEAVE]),
    n("look","Na boku skrzyni są świeże otarcia od liny i smoła – taką smaruje się łodzie, nie barki. W mule odcisnął się kil płaskodennej łodzi i ślady butów, które prowadzą w głąb rozlewiska, ku dymowi nad trzcinami.",[
        o("[Zapamiętaj]","end",None,"flag:seal_clue_boat;journal:Skrzynię XLII zdjęto z barki na płaskodenną łódź – na boku są ślady liny i smoły. Ślady w mule prowadzą do obozu w głębi rozlewiska.")]),
    n("plain","Skrzynia jest ciężka – złoto wciąż jest w środku. Pieczęć wygląda na nietkniętą. Jeśli coś tu jest nie tak, to nie przy pieczęci.",[LEAVE]))
dlg("dlg_seal_camp",
    n("start","Przy dymiącym ognisku leży płaskodenna łódź wyciągnięta na brzeg. Na kołkach suszą się sieci, choć nikt tu nie łowi ryb.",[
        o("[Podejdź do ogniska]","fight","quest:sq_seal=proof;!flag:seal_camp_fought"),
        o("[Przeszukaj obóz]","search","quest:sq_seal=proof;flag:seal_camp_fought;!flag:seal_note_found;!near:bandit;!near:bandit_archer"),
        o("[Przeszukaj obóz]","busy","flag:seal_camp_fought;!flag:seal_note_found;near:bandit|near:bandit_archer"),
        LEAVE]),
    n("fight","Zza łodzi wstaje trzech ludzi z nożami i łukiem. „{g:Zgubiłeś|Zgubiłaś} się?” Najwyższy spluwa w ognisko. „To się już nie znajdziesz.”",[
        o("[Walcz]","end",None,"flag:seal_camp_fought;spawn:bandit:2;spawn:bandit_archer:1")]),
    n("search","Pod deską w łodzi leży kartka zawinięta w ceratę: rozkład nocnych przeładunków z numerami skrzyń. Na dole dopisek innym pismem: „Numer XLII wymazany. L.”",[
        o("[Zabierz kartkę]","end",None,"give:smuggler_note:1;flag:seal_note_found;flag:seal_proof;journal:W obozie przemytników na rozlewisku była kartka z numerami skrzyń, podpisana „L.”. To dowód dla faktora Brannoca.")]),
    n("busy","Najpierw trzeba się pozbyć przemytników.",[LEAVE]))
dlg("dlg_seal_registry",
    n("start","Gruba księga przykuta łańcuchem do pulpitu. Strona z barką z Jonduru: skrzynie od XXXII do XLIII – bez XLII. Wpis jest czysty i równy.",[
        o("[Percepcja] Przyjrzyj się stronie pod światło","scraped","quest:sq_seal;!flag:seal_clue_registry;percepcja>=5"),
        o("[Policz skrzynie]","count","quest:sq_seal;!flag:seal_clue_registry"),
        LEAVE]),
    n("scraped","Pod światło widać, że pergamin w jednym miejscu jest cieńszy – ktoś go wyskrobał nożem i zapisał na nowo. Pismo jest to samo co na całej stronie, a rejestr prowadzi tylko jeden człowiek.",[
        o("[Zapamiętaj]","end",None,"flag:seal_clue_registry;journal:W rejestrze nabrzeża wyskrobano jeden wpis i zapisano go na nowo, tym samym pismem. Rejestr prowadzi pisarz Lorens.")]),
    n("count","Od trzydziestej drugiej do czterdziestej trzeciej to dwanaście numerów. Wpisów jest jedenaście – czterdziestej drugiej brakuje, jakby nigdy nie istniała. Trzeba by przyjrzeć się samej stronie.",[LEAVE]))

# --- Mglista Przełęcz i Żelazny Fort: kod lamp
dlg("dlg_pass_watchtower",
    n("start","Z mgły wyłania się kamienna strażnica bez dachu. W palenisku leżą zwęglone polana, a nad nim, na żelaznym haku, wisi lampa z trzema szybkami: czerwoną, zieloną i białą. Na ścianie ktoś wyrył kreski.",[
        o("[Odczytaj kreski na ścianie]","code","!flag:lamp_code"),LEAVE],
      alts=[("flag:lamp_code","Pusta strażnica. Lampa wciąż wisi nad paleniskiem, a mgła wciska się przez szczeliny okien.")]),
    n("code","Kreski układają się w tabelę. Czerwone światło – wróg na przełęczy. Dwa zielone i białe – droga wolna, karawana idzie. Trzy białe – „swoi, otwórzcie bramę”. Pod spodem dopisek: „Fort odpowiada tym samym. Nie zapomnij, Gerd, bo znowu będziesz spał pod murem.”",[
        o("[Zapamiętaj kod]","end",None,"flag:lamp_code;xp:40;journal:W opuszczonej strażnicy na Mglistej Przełęczy zapisano dawny kod lamp Żelaznego Fortu. Trzy białe światła znaczyły „swoi, otwórzcie bramę”.")]))
dlg("dlg_fort_lamps",
    n("start","Na murze stoją trzy żelazne lampy z kolorowymi szybkami, okopcone, ale całe. Strażnik obok ziewa i patrzy w mgłę. „Lampy? Nikt ich nie pali od lat. Stara załoga znała kod, nowa zna tylko gwizdek.”",[
        o("[Zapal trzy białe światła]","signal","flag:lamp_code;!flag:fort_signal_done"),LEAVE],
      alts=[("flag:fort_signal_done","Lampy stoją na murze, wyczyszczone do połysku. Ktoś ze starej załogi uczy młodych kodu, pokazując kolejne szybki.")]),
    n("signal","Zapalasz trzy białe światła. Przez chwilę nic się nie dzieje. Potem z wieży naprzeciwko błyska odpowiedź – trzy białe – i na mur wychodzi siwy sierżant. „Gerd?” Przygląda ci się i kręci głową. „Nie, nie Gerd. Ale kod znasz.” Uśmiecha się pierwszy raz od dawna. „Myśleliśmy, że ten kod umarł razem ze strażnicą. Kwatermistrz! Zapasy dla przyjaciela przełęczy!”",[
        o("[Weź zapasy]","end",None,"flag:fort_signal_done;give:ration:4;give:bandage:3;give:healing_potion:2;rep:galithia:5;xp:120;journal:Żelazny Fort odpowiedział na dawny kod lamp. Załoga znów chce go używać, a mnie uważa za przyjaciela przełęczy.")]))

# --- Korytarz Bogów i Płaskowyż Cieni: półka w klifie
dlg("dlg_cliff_eagle",
    n("start","W ścianie wąwozu wykuto orła z rozpostartymi skrzydłami, tak starego, że wiatr zatarł mu dziób. Pod lewym skrzydłem ktoś wydrapał drobne znaki.",[
        o("[Odczytaj znaki pod skrzydłem]","read","!flag:cliff_hint"),LEAVE],
      alts=[("flag:cliff_hint","Kamienny orzeł patrzy na wschód, w stronę Płaskowyżu Cieni. Znaki pod skrzydłem masz już przerysowane.")]),
    n("read","Trzy kopczyki i strzałka na wschód. Dalej falista linia klifu, mały hak, a obok niego gniazdo. Na dole jedno słowo w starym valorańskim: „Półka”. Ktoś zaznaczył drogę na Płaskowyżu Cieni – aż do miejsca w samym klifie.",[
        o("[Przerysuj znaki]","end",None,"flag:cliff_hint;journal:Pod skrzydłem kamiennego orła w Korytarzu Bogów zaznaczono drogę na Płaskowyżu Cieni: trzy kopczyki, potem żelazny hak w klifie i półkę z gniazdami.")]))
dlg("dlg_cliff_hook",
    n("start","Na skraju płaskowyżu, tuż nad urwiskiem, w skałę wbito zardzewiały hak. W dole huczy morze, a nad klifem krążą ptaki. Nie widać, dokąd miałaby prowadzić lina.",[
        o("[Odszukaj trzy kopczyki i zejdź na półkę]","shelf","flag:cliff_hint;!flag:cliff_shelf_found"),LEAVE],
      alts=[("flag:cliff_shelf_found","Hak wciąż tkwi w skale. Wiesz już, gdzie zaczyna się półka – i że nic więcej na niej nie czeka.")]),
    n("shelf","Kopczyki stoją tam, gdzie wskazywał orzeł. Od trzeciego w dół prowadzi wąska, osłonięta od wiatru półka. Ptaki zrywają się z gniazd z krzykiem. W starym gnieździe rogodzioba leży zrzucona rogowa narośl, a na końcu półki, pod nawisem, ktoś dawno temu zostawił skórzaną torbę: kilka monet ze starym valorańskim znakiem, krzesiwo i zwiniętą mapę szlaku po klifie z dopiskiem „dla tych, co przyjdą po nas”.",[
        o("[Zabierz torbę]","end",None,"flag:cliff_shelf_found;gold:90;give:rogodziob_horn:1;xp:150;journal:Na półce w klifie Płaskowyżu Cieni była stara torba z valorańskimi monetami. Ktoś zostawił ją dla tych, którzy odczytają znaki orła.")]))
'''
QST = r'''
# ======================================================================= część 46: zadania
quest("sq_flour","Mąka dla nabrzeża","Bryn z kuchni portowej w Walenhall dostała tylko dwa worki mąki z sześciu.",[
  stage("find","Dowiedz się, gdzie podziały się cztery worki mąki z dostawy z Atelborn. Księga wyładunków leży przy przystani.",[ob("collect","flour_sack",4,"Worki mąki")],"report",marker="walenhall"),
  stage("report","Zanieś mąkę Bryn do kuchni portowej.",[],None,marker="walenhall")],xp=80,gold=15,rewards=[("ship_pass",1)],level=1,region="galithia")
quest("sq_cistern","Woda pod skałą","Aldis, strażniczka cystern w Cienistej Skale, mówi, że co noc ubywa wody.",[
  stage("hunt","Popilnuj cystern po zmroku i złap złodziei wody. Przy cembrowinie jest stara lanaryjska kratka.",[ob("kill","goblin",3,"Złodzieje wody",location="cienista_skala")],"report",marker="cienista_skala"),
  stage("report","Wróć do Aldis.",[],None,marker="cienista_skala")],xp=110,gold=60,rewards=[("water",4)],onComplete="rep:antryian:3",level=2,region="antryian")
quest("sq_cascade","Kaskada Thadwen","Sztorm zamulił kaskadę zastawek, która nawadnia tarasy Słonecznej Wyspy.",[
  stage("fix","Odetkaj kaskadę tak, by woda doszła do wszystkich tarasów, a wioska pod nimi została sucha.",[ob("flag","flag:thadwen_irrigated",text="Puść wodę na wszystkie tarasy")],"report",marker="wyspa_thadwen"),
  stage("report","Wróć do Pippy.",[],None,marker="wyspa_thadwen")],xp=220,gold=100,rewards=[("thadwen_sun_balm",3)],onComplete="recipe:thadwen_sun_balm",level=3,region="mardania")
quest("sq_seal","Pieczęć bez rysy","Z barki z Jonduru zniknęła skrzynia złota, a rejestr na nabrzeżu w Złotej Przystani nie zna jej numeru.",[
  stage("proof","Ustal, kto stoi za zniknięciem skrzyni XLII: obejrzyj skrzynię w trzcinach Szepczącego Rozlewiska, zajrzyj do rejestru na nabrzeżu albo wypytaj ludzi.",[ob("flag","flag:seal_proof",text="Zdobądź dowód")],"report",marker="szepczace_rozlewisko"),
  stage("report","Wróć do faktora Brannoca.",[],None,marker="zlota_przystan")],xp=350,gold=220,onComplete="rep:ligort:5;take:smuggler_note:1",level=4,region="ligort")
quest("sq_names","Imiona na pomniku","Hadrek z Xulvanu nie może skończyć tablicy na pomniku poległych z Pól Popielnych.",[
  stage("witness","Znajdź na Polach Popielnych świadectwa obu stron: coś z mardańskiego kopca i coś z elfiego obozu.",[ob("collect","mardan_tag",1,"Tabliczka z mardańskiego kopca"),ob("collect","elven_ribbon",1,"Wstęga Zielonego Hufca")],"memory",marker="pola_popielne"),
  stage("memory","Odzyskaj wspomnienia Ewalda w Płaczącym Lesie. Pamięciożerca odda je, jeśli rozpozna coś, co należało do Ewalda – albo gdy zginie.",[ob("flag","flag:names_memory|flag:thought_thief_slain",text="Odzyskaj wspomnienia Ewalda")],"report",marker="placzacy_las"),
  stage("report","Wróć do Hadreka do Xulvanu.",[],None,marker="xulvan")],xp=450,gold=200,level=6,region="mardania")
'''
ed("gen_story.py", [('\nwrite("dialogues", DL)', DLG + 'write("dialogues", DL)'), ('\nwrite("quests", Q)', QST + 'write("quests", Q)')])
print("ok")
