from common import write
import re, glob, os
T = {}
# Powitania: {hello} – zależne od pory dnia, {g:…|…} – od płci gracza, „A||B” – losowy wariant.
G = ["Witaj, {g:wędrowcze|wędrowczyni}.", "Niech bogowie mają cię w opiece.", "{hello}. Czego szukasz?", "Hm? Mów, tylko szybko.",
     "Nowa twarz! Rzadko kto tu zagląda.", "{hello}. Z daleka idziesz, co? Po butach widać.",
     "O, gość. Siadaj, jeśli masz chwilę – ja mam ich za dużo.", "{hello}. Ciężkie czasy, ale jeszcze stoimy.",
     "Czego? A, przepraszam – {hello}. Myślami jestem gdzie indziej.", "Witaj. Tylko nie mów, że przynosisz złe wieści.",
     "{hello}, {g:wędrowcze|wędrowczyni}. Masz chwilę czy już ruszasz dalej?", "Ach, witaj. Uważaj na kałużę – jest głębsza, niż wygląda."]
for i,g in enumerate(G): T["greet_%d"%(i+1)] = g
T["greet_night"] = "O tej porze? Uważaj na drogach po zmroku – noc należy do umarłych."
for i,g in enumerate(["Nie śpisz? Ja też nie mogę. Za dużo myśli.", "Kto tam?! …Ach, to tylko ty. Strasznie mnie {g:wystraszyłeś|wystraszyłaś}.",
                      "Ciemno jak w grobie. Mów cicho, dzieci śpią.", "Późno już. Masz jakiś interes, czy tylko szukasz noclegu?"]):
    T["greet_night_%d"%(i+1)] = g
for i,g in enumerate(["Ludzie różnie o tobie gadają… Czego chcesz? Tylko szybko.", "Hm. To ty jesteś tym, o kim mówią w świątyni? Lepiej, żeby nikt nas razem nie widział."]):
    T["greet_heretic_%d"%(i+1)] = g
for race, lines in {
 "dwarf":["Na brodę Ostilgara, kolejny przybysz.","Krasnoludzka gościnność ma swoją cenę. Ale piwo jest dobre.","Hrm. Czego?","Witaj. Krótko i do rzeczy – kowadło stygnie."],
 "elf":["Niech wiatr niesie twoje kroki.","Witaj pod naszymi drzewami.","Rzadko widuję tu kogoś z twojego ludu.","Mów spokojnie. Las nie lubi pośpiechu."],
 "gnome":["Oho! Klient? Gość? Szpieg? Żartuję!","Witaj, witaj! Uważaj na ten słoik – wybucha.","Wiesz, że miód z modrzenicy świeci w ciemności? No, prawie.","Szybko, szybko, mam zupę na ogniu. Albo eksperyment. Jedno z dwóch."],
 "human":["Witaj. Ciężkie czasy, co?","Bogowie, {g:kolejny wędrowiec|kolejna wędrowczyni}.","{g:Słyszałeś|Słyszałaś} nowiny z Galithii?||{hello}. Jakie nowiny z traktu?","{hello}. Jak droga? Dużo zbójów?"],
 "halfelf":["Witaj. Ty też nigdzie nie pasujesz? Ja też.","{hello}. Elfy patrzą krzywo, ludzie też – a my się uśmiechamy. Co ci trzeba?"],
 "drimhar":["Mały człowiek. Mów głośno, bo nie słyszę z tej wysokości.","Hah! Witaj, {g:maleńki|maleńka}. Nie nadepnę, obiecuję."]}.items():
    for i,l in enumerate(lines): T["greet_%s_%d"%(race,i+1)] = l
# reakcje na rasę gracza (gdy NPC jest innej rasy)
for race, lines in {
 "dwarf":["Krasnolud! Wasze piwo słynie aż tutaj. Wasze humory – też.","Krasnolud w tych stronach? Kopalnie się skończyły?"],
 "elf":["Elf w tych stronach? Rzadki widok. Nie patrz tak na nasze drzewa, rąbiemy tylko suche.","Witaj, {g:panie|pani} lasów. Czy jak tam was zwą."],
 "gnome":["Jesteś z Kazalfell? Mój brat miał tam kiedyś stoisko.","Ho, ho, {g:mały mędrzec|mała mędrczyni}. {g:Zgubiłeś|Zgubiłaś} się w drodze do Kazalfell?"],
 "drimhar":["Na bogów… {g:Jaki wielki|Jaka wielka}. Uważaj na belkę, {g:olbrzymie|olbrzymko}!","Nie zmieścisz się w drzwiach, {g:olbrzymie|olbrzymko}. Pogadajmy na dworze."],
 "halfelf":["Półelf, co? Ani wasz, ani nasz. Ale witaj.","Masz elfie uszy i ludzkie oczy. Ciekawe połączenie."],
 "human":["Człowiek. Przynajmniej wiadomo, czego się po tobie spodziewać.","Witaj, człowieku. Was wszędzie pełno."]}.items():
    for i,l in enumerate(lines): T["greet_meet_%s_%d"%(race,i+1)] = l
RUM = {
 "any": ["Od kiedy wożą rannych, woźnice nie chcą brać pasażerów po zmroku.", "Wczoraj sąsiad przywiózł sól w woreczku po mące. Mówi, że za worek teraz płaci się prawie tyle co za sól."],
 "ligort": ["W mieście każą wozić drwa do składu. Od tego czasu u nas w piecu lądują nawet mokre gałęzie.", "Kupiec z moczarów kupił u mnie dwie pary butów. Przedtem mówił, że po torf jeździ się boso."],
 "galithia": ["Wuj wyjechał ze Słonogrodu z fartuchem po ojcu. Wciąż trzyma w kieszeni klucz do kuchni.", "Woźnicę z Lipowego Gaju poznasz po tym, że przed zmrokiem każe wszystkim zejść z wozu i pchać."],
 "antryian": ["Strażnik mówi, że za murem odpowiadam {n:sam|sama} za siebie. A jak wracam z towarem, Rada liczy go dwa razy – na pierwszej i na drugiej bramie.", "Ostatni wóz z eskortą wrócił ze stepu sam – konie znały drogę. Eskorty od tamtej pory nikt nie widział."],
 "mardania": ["Babcia wciąż odsuwa miskę od elfów przy stole, a wnuk przynosi jej chleb od elfickiej piekarki.", "Za Smoczymi Lasami znajomy zbiera łuski. Wrócił z torbą kamieni i mówi, że kupiec i tak nie zauważy."],
 "przylesie_villager": ["Żona Olka kładzie jego miskę bliżej ognia, odkąd ludzie wracają przed zmierzchem.", ("Wczoraj skup odwołał wóz. Szkoda. Drewna starczy, ale bez torfu trzeba kupić dwa razy tyle.","!questdone:sq_torfun")],
 "przylesie_innkeeper": [("Wójt przysyła ludzi, żebym z rana {n:policzył|policzyła}, ilu bagniarzy wróciło. Wcześniej interesował go tylko rachunek za piwo.","!questdone:sq_torfun"), "Kto jedzie na moczary, siada przy drzwiach. Żeby widzieć, kto z drogi jeszcze nie wrócił."],
 "walenhall": ["Po ostatnim statku zostało w skrzyni kilka butów bez pary. Chłopak z nabrzeża pytał, czy może wziąć dwa lewe – i tak chodzi boso."],
 "kazalfell": ["Thorgar wstrzymał kiedyś zmianę o pół dnia. Ludzie klęli. Tego samego popołudnia strop puścił w miejscu, gdzie mieli stawiać lampy.", "Filipus posłał po wino, zanim do rady dotarły nowe rachunki za proch."],
 "npc_bagniarz_olek": ["Widziałem, jak coś złapało za czółno od spodu. Odtąd pcham je przed sobą z brzegu.", "Od suchego grzbietu nie schodź za światłem. Migotnik świeci tam, gdzie kończy się ziemia."],
 "npc_bagniarka_wiesna": ["Rybak z drugiego brzegu przychodzi po maść na ten sam bark. Zgadnij, po której stronie niesie sieć."],
 "npc_magistra_ilse": ["Na marginesie odpisu ktoś zapisał, że lampa pod piaskiem wciąż świeciła. Największe litery zostawił na zdanie o tym, ile zapłacił za wodę."],
 "role_guard": ["Przed zmrokiem spójrz, którą bramę jeszcze trzymają otwartą. Po zamknięciu szukaj światła w oknie wartowni.", "Od rana każą mi sprawdzać wozy bez eskorty. Woźnicom mówię, żeby przynajmniej wracali razem."],
 "role_merchant": ["Za te ceny też bym nie {n:kupował|kupowała}, gdybym nie {n:widział|widziała} rachunku za straż na przeprawie.", "Przy ostatniej dostawie {n:dostałem|dostałam} beczkę bez dna. List przewozowy za to piękny."],
 "role_innkeeper": ["Dwie ławy dziś puste. Woźnice zawrócili spod przeprawy – mówią, że woda wezbrała.", "Jak kupiec dużo pyta o zamki w pokojach, przyjechał z czymś, czego na targu nie zobaczysz."],
 "role_smith": ["Od tygodnia przynoszą mi same połamane okucia od wozów. Ktoś przy naprawie mostu za płytko wbił gwoździe.", "Przed zimą wszyscy chcą nowych podków. Każdy chce je mieć przed pozostałymi."],
 "role_herbalist": ["Na mokre buty ziół jeszcze nie {n:wyhodowałem|wyhodowałam}. Wysyłam ludzi najpierw do ognia."],
 "role_fisher": ["Gdzie jest dno, wiem po tym, gdzie co roku rwała się sieć. W tym roku rwie się bliżej brzegu.", "Przy pełni zostawiam łódź uwiązaną. {n:Żona mówi, że jestem przesądny|Mąż mówi, że jestem przesądna}, ale za każdym razem przytrzymuje linę."],
 "role_captain": ["Przed wypłynięciem zawsze liczę beczki jeszcze raz. Kiedyś jedną zgubili przy załadunku i trzeba było tłumaczyć się po obu stronach szlaku."],
 "czarny_brod_captain": ["Wiosną nurt zrywa tyczki. Zanim puszczę łódź z ładunkiem, wysyłam człowieka sprawdzić mielizny."],
 "role_priest": ["Od wiosny ludzie częściej proszą mnie o modlitwę za żywych niż za zmarłych. Zwykle dopiero przy drzwiach mówią za kogo."],
 "role_hunter": ["Dwie sarny wyszły dziś na drogę i nawet nie spojrzały na wóz. Coś wypłoszyło je od strony lasu."],
 "role_miner": ["W sztolni słychać stukanie za murem. Nasza zmiana nikogo tam nie wysyłała."],
 "role_noble": ["Każdy bierze na wojnę po worku mąki. Żaden nie chce pamiętać, ile wziął, gdy dojdzie do rachunków."],
 "role_druid": ["Za trzecim menhirem ziemia już nie przyjmuje wody. Po ostatnim deszczu {n:widziałem|widziałam} tam ślady, które nie wyschły aż do następnego dnia."],
 "role_alchemist": [("Od tygodnia ktoś skupuje całe worki piór. Ktoś pytał o cenę? Ja pytam, skąd je biorą.","!questdone:sq_lisciopior")],
}
# Wieści o świecie (dopisywane za scenkami z życia): podpowiadają miejsca, zadania i historię, mówione głosem zwykłych ludzi.
# (tekst, warunek) – wieść krąży tylko, gdy warunek jest spełniony (Game.Rumor czyta klucz_if); stan świata po zadaniach
# zastępuje stare plotki nowymi, żeby nikt nie opowiadał o upiorach, które już nie chodzą.
DRAGON_GONE = "flag:dragon_peace|flag:dragon_slain"
RUM_WORLD = {
 "any": [("Od otwarcia Wrót Wymiarów w osiemdziesiątym dziewiątym umarli nie zaznają w Galithii spoczynku. Prawie sześćdziesiąt lat, a ludzie wciąż mówią „od niedawna”.","!var:story_ending=1"),
         ("Mówią, że Wrota Wymiarów zamknięto. Kto ma krewnych na Rubieżach, czeka na wieści i boi się w nie uwierzyć.","var:story_ending=1"),
         ("Mówią, że ktoś zatrzymał piąty Klucz. W karczmach piją za jego zdrowie, a w świątyniach ryglują drzwi.","var:story_ending=2"),
         ("Na Rubieżach pojawił się nowy licz. Podobno szedł od Wrót z czymś, co żarzyło mu się w dłoni.","var:story_ending=3"),
         "Kapłani powtarzają, że magia ma swoją cenę. Mag ognia pokrywa się bliznami, mag lodu marznie od środka, a mag ziemi sztywnieje jak skała.",
         "{n:Słyszałem|Słyszałam}, że kto nie ma boga, po śmierci błąka się sam. A Kainer tylko na takich czeka.",
         ("Cztery Klucze do Twierdzy Arthal noszą królowie. Piąty zaginął z Lanarami. Dziadek mawiał, że ktoś go jeszcze znajdzie.","!flag:dragon_peace;!flag:dragon_slain"),
         ("Mówią, że piąty Klucz się odnalazł. Ostatni smok trzymał go w leżu w Wichrowych Grzbietach.",DRAGON_GONE),
         "Gnomy z Kazalfell robią kwas, który przeżera stal w kilka uderzeń serca. Kwas Wszechtrawiący, tak go nazywają.",
         "Liściopióra nie wolno zabijać. Wyznawcy Pansusa karzą kłusowników surowiej niż złodziei.",
         "Podobno w ruinach Lanarów wciąż świecą ich lampy. A piaskuny krążą tam, gdzie pod piaskiem śpią ich miasta.",
         "Duchy to dusze, które zbłądziły w Ostatniej Podróży. Albo sługi Kainera, co udają zmarłych. Nie da się tego rozróżnić.",
         "Guślarze ukrywają się w lasach. Inkwizytorzy ścigają każdego, kto czaruje bez Znamienia na przedramieniu.",
         "Czerwona Stal z Durvanu nie tępi się i nie kruszy. Sekretu wytopu krasnoludy pilnują jak oka w głowie."],
 "ligort": ["Król Ladrigal lawiruje między rodami, gildiami i kapłanami. Erwin Żelaznoręki by się z nikim nie targował.",
            ("W Hebanowych Moczarach torfuny polują na bagniarzy. Wyglądają jak pnie oblepione mchem – dopóki nie otworzą oczu.","!questdone:sq_torfun"),
            ("Bagniarze z Przylesia chodzą teraz za tyczkami, suchym grzbietem. Dłużej, ale wszyscy wracają.","questdone:sq_torfun;flag:torfun_bypass"),
            ("Ktoś ubił torfuny pod Przylesiem. Bagniarze znów kopią od świtu.","questdone:sq_torfun;!flag:torfun_bypass"),
            "W Kamiennych Ostępach nie wolno przekraczać menhirów. Kto przekroczy, zamienia się w Skamielca.",
            ("Mówią, że Równi Żywiołom wciąż błąkają się po Ligorcie. Pięciu upiorów z mieczami żywiołów.","!questdone:sq_rowni"),
            ("Król ogłosił imiona Równych Żywiołom i wyrok. W Kaldornie ludzie stawiają świece – jedni za nich, inni za tych, których okradli.","questdone:sq_rowni;flag:rowni_public"),
            ("Podobno Równi Żywiołom nie żyją. Rodziny pochowały ich przed świtem, bez dzwonów.","questdone:sq_rowni;!flag:rowni_public"),
            "Złota Wierzba rosła tam, gdzie dziś stoi Kaldorn. Jej złoto wciąż krąży w monetach – i podobno ciąży na nich klątwa.",
            "Błękitnik z Ankandilu to najlepszy miód pitny na kontynencie. Pszczoły zbierają nektar z modrzenicy na Modrych Wzgórzach.",
            "Bezkresna Puszcza jest tak wielka, że nawet elfy z Zielonej Grani nie znają wszystkich jej ścieżek.",
            "Leśne krasnoludy mają gdzieś w Wilczych Borach miasto ukryte w dwóch skałach. Bliźniacze Skały – tylko nikt nie wie, gdzie dokładnie.",
            ("Pisarz portowy ze Złotej Przystani siedzi w lochu. Krasnoludzki faktor sam liczy teraz skrzynie z Jonduru.","questdone:sq_seal")],
 "galithia": ["Słonogród upadł w trzydziestym trzecim. Nikt, kto tam został, nie wrócił.",
              "Durvan nie upadnie, póki król Falham trzyma Klucz Vinriego i stoi przy Młocie Ostilgara.",
              "Na Rubieżach Umarłych licze prowadzą armie szkieletów. Plugawe trolle karmią się tam trupami.",
              ("W Lesie Ostatniej Pieśni drzewa śpiewają nocą. Ci, którzy idą słuchać, nie wracają tacy sami.","!flag:arenda_grove_cleansed"),
              ("Las Ostatniej Pieśni ucichł. Ludzie z Walenhall i tak omijają go po zmroku – z przyzwyczajenia.","flag:arenda_grove_cleansed;!flag:arenda_trail_open;!flag:arenda_roots_stone"),
              ("Druidzi z kręgu Arendy znowu chodzą przez Las Ostatniej Pieśni. Wozy z Walenhall jeżdżą traktem nawet o zmierzchu.","flag:arenda_trail_open"),
              ("W Walenhall gadają, że korzenie w Sercu Lasu kamienieją, a dreniry rzucają się na każdego, kto podejdzie.","flag:arenda_roots_stone;!flag:arenda_seal_done"),
              ("Krąg Arendy zatrzymał kamień w Sercu Lasu. Trakt przez las dalej jest zły, ale drzewa przestały szarzeć.","flag:arenda_seal_done"),
              ("Na Wiedźmich Torfowiskach przy pełni wychodzi topielica. Kto spojrzy jej w oczy, zapomina, kim jest.","!questdone:sq_topielica"),
              ("Na Wiedźmich Torfowiskach przy pełni znowu jest cicho. Wiesna sama postawiła łódź na wodę.","questdone:sq_topielica"),
              ("Gunnar mówi, że troll z doków Słonogrodu nie żyje. Szuka załogi, która pomoże obejrzeć zatopione nabrzeże.","questdone:sq_slonogrod"),
              "Żelazny Fort trzyma Mglistą Przełęcz. Bez niego umarli zeszliby do Ligortu w tydzień."],
 "walenhall": ["W Walenhall wszystko zależy od statków. Kiedy wiatr nie sprzyja, kuchnia portowa gotuje z tego, co jest.",
               ("Kuchnia portowa znowu piecze chleb dla uchodźców. Bryn mówi, że mąka wróciła.","questdone:sq_flour")],
 "zelazny_fort": ["Mgła na przełęczy potrafi stać tydzień. Wartownicy liczą kroki, nie widzą nawet własnych butów.",
               ("Znowu palimy lampy sygnałowe. Stary sierżant uczy młodych kodu przełęczy.","flag:fort_signal_done")],
 "tessedorn": ["Po ostatnim najeździe kowal od rana kuje klamry do nowych pali. Jak staniesz pod północną bramą, usłyszysz go z drugiego końca placu.",
               "Woźnice z Żelaznego Fortu jadą teraz po dwa wozy. Jedna para oczu to za mało na tym trakcie."],
 "antryian": ["Armia Ant-Ryianu nie wychodzi za mury. Poza miastami rządzą gobliny i Murahini – bez eskorty nie podróżuj.",
              "Gobliny z Krwawych Piór ujeżdżają kurhańce. Jedyne plemię, które potrafi oswoić te ptaszyska.",
              "Pod Pustynią Barin-Amal ma leżeć pogrzebana Twierdza Arthal. Tak mówią uczeni z Akademii. I szaleńcy.",
              "Pajęczy Jeźdźcy Murahinów potrafią przejechać po ścianie kanionu. Lepiej ich nie spotkać na stepie.",
              "W Dolinie Kości leżą szczątki setek smoków. Łowcy Smoków wywożą stamtąd kości i łuski.",
              "Rada Złotych Pierścieni rządzi Elonhall. Król Eldric XIX nosi koronę, ale złoto mają oni.",
              ("Pod Orlimi Górami mieszka podobno Biała Pani – matka pająków. Morgrasi składają jej ofiary.","!flag:white_lady_dead"),
              ("Morgrasi przestali nosić ofiary pod Orle Góry. Mówią, że Biała Pani umilkła.","flag:white_lady_dead"),
              ("Na Wzgórzach Kurhanów ktoś rozkopuje groby Valoran. Starszy Orvald z Graven szuka kogoś, kto tam pójdzie.","!queststarted:sq_kurrak;!flag:kurrak_dead"),
              ("Krwawe Pióra mają szamana, Kurraka. Podpala step i każe goblinom nosić czaszki ze starych kurhanów.","!flag:kurrak_dead"),
              ("Kurrak Popielne Pióro nie żyje. Gobliny z Krwawych Piór palą po nim ogniska, ale na kurhany już nie wychodzą.","flag:kurrak_dead"),
              "Szamani Murahinów karmią pająki z ręki. Jedna kropla z ich flakonów i pająk rzuca się na wszystko, co się rusza."],
 "cienista_skala": ["Pod skałą jest chłodno nawet w południe. Karawany płacą za ten cień tak samo jak za wodę.",
               ("Zakratowali stary lanaryjski kanał przy cysternie. Aldis pierwszy raz od lat weszła na górę, do klasztoru.","questdone:sq_cistern;flag:cistern_abbot"),
               ("Zakratowali stary lanaryjski kanał przy cysternie. Gobliny nie piją już naszej wody.","questdone:sq_cistern;!flag:cistern_abbot")],
 "mardania": ["Król Keldaros to półelf – syn elfickiej królowej i mardańskiego króla. Ani elfy, ani Mardanie nie ufają mu do końca.",
              "Przymierze Świtu skończyło wojny, ale Mardanie pamiętają czasy, gdy elfy paliły ich osady.",
              ("Bormfar Szalony przeżył spotkanie ze smokiem w Wichrowych Grzbietach. Wszyscy mówią, że zwariował.","!flag:dragon_peace;!flag:dragon_slain"),
              ("Nad Wichrowymi Grzbietami widziano błękitnego smoka. Bormfar przestał się tłumaczyć.","flag:dragon_peace;!flag:dragon_defeated_wild_blue_dragon"),
              ("Mówią, że smok z Wichrowych Grzbietów nie żyje. Łowcy Smoków ciągną tam po łuski.","flag:dragon_slain|flag:dragon_defeated_wild_blue_dragon"),
              "W Smoczych Lasach rośnie żmijorośl – kwiat wielki jak wóz, który pożera kozy. Biały, gdy głodny. Czerwony, gdy syty.",
              "Peszak to dobre zwierzątko. Albo złe. Jego spojrzenie wykrzywia los – nigdy nie wiadomo, w którą stronę.",
              "Na Polach Popielnych ziemia jest szara od dawnych bitew elfów z Mardanami. Nocą chodzą tam biesy.",
              ("Na pomniku w Xulvanie wyryto imiona Mardanów i elfów z Zielonego Hufca, w jednym rzędzie. Stary Ewald czyta je na głos każdemu, kto przystanie.","questdone:sq_names;flag:names_all"),
              ("Na pomniku w Xulvanie wyryto imiona mardańskich poległych. Elfy kładą wieczorem liście pod tablicą.","questdone:sq_names;flag:names_mardan"),
              ("Na Thadwen woda znowu spływa po tarasach. Gnomy mówią, że plony będą jak przed sztormem.","questdone:sq_cascade")],
 "kazalfell": ["Vexra Ningal straciła dłoń w eksperymencie i zrobiła sobie mosiężną. Teraz trzęsie Gildią Alchemików.",
               "Thorgar Pamiętliwy zna każdy tunel pod Kazalfell. I blokuje każdy nowy wykop alchemików.",
               "Wino z Winnych Stopni zagłusza nawet zapach siarki. Filipus Grono leje je posłom do kielichów."],
 "season_vinri": ["Roztopy. Drogi to błoto po kolana – podróż potrwa dłużej.", "Rzeki wylewają. Łodzią płynie się teraz szybciej niż kiedykolwiek."],
 "season_tigarus": ["Upał. Na pustynię bez wody nawet nie wychodź.", "Przełęcze są otwarte. Najlepsza pora na wyprawy – i na wojny."],
 "season_pansus": ["Żniwa. Jadło tanieje, a w Darzynie świętują plony.", "Pansus nagradza tych, co zabezpieczą się na gorsze czasy. Kupuj zapasy na zimę."],
 "season_buaan": ["Pora burz. Kapitanowie nie chcą wypływać, a jak już płyną, liczą na łaskę Buaana.", "Wichury łamią stare drzewa. Lepiej nie nocować w lesie."],
 "season_orillan": ["Mróz. Przełęcze zasypane, handel zamiera. Bez ciepłego płaszcza w góry nie idź.", "Pora Orillana. Świat zwalnia i zamyka się w sobie."],
}
# kalendarz jarmarków – wieść podaje, gdzie i kiedy w tym królestwie (Game.FairNews)
for k in ("ligort", "galithia", "antryian", "mardania"):
    RUM_WORLD[k].append(("{n:Słyszałem|Słyszałam}, że {fairnews}.", "!fair"))
for k, lines in RUM_WORLD.items(): RUM.setdefault(k, []).extend(lines)

# Rady na drogę ({advice}) – praktyczne, bez plotek; zwierzenia ({secret}) – to, czego nie mówi się przy ludziach.
ADVICE = {
 "any": ["Śpij przy ogniu, ale nie przy samej drodze. Kto jedzie traktem po zmroku, zwykle nie szuka towarzystwa.",
         "Bierz więcej wody, niż ci się wydaje. Studnie są zawsze tam, gdzie ich nie szukasz.",
         "Jak spotkasz na drodze rodzinę z wozem, zapytaj, skąd jadą. Lepiej usłyszeć o kłopotach od nich niż o nich od kogoś innego.",
         "Przed przeprawą spytaj przewoźnika, kiedy ostatnio płynął. Jak dawno, to wie coś, czego ty nie wiesz.",
         "W kryptach i ruinach patrz pod nogi. Płyta, która wystaje o palec, nie wystaje bez powodu. A runę na posadzce omijaj, choćby była ładna."],
 "ligort": ["W moczarach stawiaj nogi tam, gdzie rośnie trawa. Gdzie jej nie ma, tam nie ma gruntu.",
            "W puszczy idź wzdłuż strumieni. Ścieżki zarastają w tydzień, a woda płynie tak samo od stu lat.",
            "Za menhirami w Kamiennych Ostępach nie rozbijaj obozu. Rano możesz nie wstać."],
 "galithia": ["Na wschód od Durvanu nie nocuj pod gołym niebem. Umarli nie śpią i nie męczą się.",
              "Pochodnię trzymaj pod ręką. Szkielet nie boi się miecza, ale ogień widzi.",
              "Przy pełni omijaj rozlewiska. Kto usłyszy śmiech nad wodą, niech patrzy na dłonie, nie w oczy."],
 "antryian": ["Za murami bez eskorty nie podróżuj. Armia Ant-Ryianu nie wychodzi poza bramy.",
              "Na pustynię wychodź przed świtem. W południe piasek parzy przez podeszwy.",
              "Kurhańce słychać, zanim się je zobaczy. Jak usłyszysz tętent szponów, zejdź z otwartego terenu.",
              "Gdy goblin w pióropuszu zacznie zawodzić, patrz pod nogi. Jak ziemia się żarzy – zejdź z niej, zaraz spadną płonące pióra.",
              "Z Murahinami najpierw bij szamana. Póki żyje, jego pająki nie czują ran.",
              "Przed obozem goblinów nie idź środkiem drogi. Sidła kładą tam, gdzie trawa jest najniższa."],
 "mardania": ["W Smoczych Lasach nie podchodź do białych kwiatów. Czerwone są syte, białe głodne.",
              "Na Polach Popielnych trzymaj się kamieni granicznych. Biesy wychodzą tam, gdzie trawa nie odrosła."],
 "przylesie": [("Na moczary idź za tyczkami. Jak jednej brakuje, szukaj następnej w trzcinie.","flag:torfun_bypass"),
               ("Na moczarach nie podchodź do pni oblepionych mchem. Pień nie ma oczu, torfun ma.","!questdone:sq_torfun")],
 "biome_desert": ["Na pustyni oszczędzaj wodę, ale nie oszczędzaj na niej. Bukłaki kupisz w Ashdath."],
 "season_vinri": ["Roztopy zamieniają trakty w błoto. Licz, że droga potrwa dłużej."],
 "season_tigarus": ["W porze Tigarusa wędruj rano i wieczorem. W południe szukaj cienia."],
 "season_pansus": ["W żniwa kupuj prowiant na zimę – taniej już nie będzie."],
 "season_buaan": ["W porze Buaana nie nocuj pod starymi drzewami. Wichura łamie je jak suche patyki.", "Kto płynie w porze Buaana, niech liczy dzień zapasu."],
 "season_orillan": ["Zimą w góry tylko w futrze. Przełęcze zasypuje w jedną noc."],
}
SECRET = {
 "any": ["Szwagier wozi sól bez cła. Mówi, że strażnik przy moście bierze mniej niż poborca.",
         "Kapłan z sąsiedniej wsi bierze od ludzi za pokutę, a potem pije za to w karczmie. Wszyscy wiedzą, nikt nie mówi.",
         "Jak ktoś czaruje bez Znamienia, a sąsiedzi go lubią, to nikt nie woła inkwizytora. Do czasu.",
         "{n:Widziałem|Widziałam}, jak ktoś w nocy niósł czarne świece za stodołę. Rano nie było śladu. Tylko wosk na trawie."],
 "ligort": ["Rody po cichu skupują zboże. Jak przyjdzie głód, sprzedadzą je królowi po trzykroć.",
            "W Kaldornie mówią, że Ladrigal pisze listy do Falhama sam, bez doradców. Doradcy nie wiedzą, co w nich jest."],
 "galithia": ["Część żołnierzy z Żelaznego Fortu odsyła żołd rodzinom na zachód. Nikt z nich nie liczy, że wróci.",
              "Kupcy z Walenhall biorą za miejsce na statku więcej, niż rodzina zarobi przez rok. Kasztelan udaje, że nie wie."],
 "antryian": ["Woźnice mówią, że Rada Złotych Pierścieni płaci Murahinom, żeby napadali na karawany konkurencji.",
              "W Elonhall są kapłani, którzy za odpowiednią opłatą uczą zaklęć bez Znamienia."],
 "mardania": ["Na dworze w Kentrahs połowa doradców pisze do elfów, druga połowa do mardańskich rodów. Król czyta jedne i drugie listy.",
              "Łowcy Smoków sprzedają łuski, które sami malują. Prawdziwą poznasz po tym, że nie bierze jej ogień."],
}
for prefix, table in (("rumor", RUM), ("advice", ADVICE), ("secret", SECRET)):
    for k, lines in table.items():
        assert len(lines) <= 16, k  # Game.Rumor czyta do 16 wpisów na klucz
        for i,l in enumerate(lines):
            key = "%s_%s_%d"%(prefix,k,i+1)
            if isinstance(l, tuple): T[key], T[key+"_if"] = l
            else: T[key] = l

# ---------------- wieści-tropy: podsłuchane w przelocie albo opowiedziane w rozmowie – dają wskazówkę i uruchamiają zadanie
# (tekst, warunek, akcja przy pierwszym usłyszeniu); Game.PickLead/HearLead, klucze lead_<miejsce|królestwo|any>_N
LEAD = {
 "walenhall": [("…Bryn z kuchni portowej przelicza worki trzeci raz. Z dostawy z Atelborn zostały dwa z sześciu, a uchodźcy stoją w kolejce od świtu.","!queststarted:sq_flour",
               "journal:W Walenhall kucharka Bryn szuka zaginionej mąki z dostawy dla uchodźców. Jej kuchnia stoi przy nabrzeżu.")],
 "cienista_skala": [("…Aldis od cystern przysięga, że ktoś podbiera wodę nocą. Pół miasta patrzy przy tym w górę, na klasztor.","!queststarted:sq_cistern",
               "journal:W Cienistej Skale strażniczka cystern Aldis twierdzi, że ktoś nocą podbiera wodę.")],
 "mardania": [("…w Xulvanie kamieniarz Hadrek od miesiąca kuje tę samą tablicę. Rada nie może się zgodzić, czyje imiona wyryć na pomniku z Pól Popielnych.","!queststarted:sq_names",
               "discover:xulvan;journal:W Xulvanie trwa spór o imiona na pomniku poległych z Pól Popielnych. Kamieniarz Hadrek nie może skończyć tablicy.")],
 "xulvan": [("…sztorm zamulił kaskadę na Thadwen. Kanalarka Pippa szuka kogoś, kto się nie boi błota po pas.","!queststarted:sq_cascade",
               "discover:wyspa_thadwen;journal:Na Wyspie Thadwen kanalarka Pippa szuka pomocy przy zastawkach kaskady po sztormie.")],
 "galithia": [("…stara załoga z przełęczy nadawała lampami do Żelaznego Fortu. Wypatruj wąskiej ścieżki po północnej stronie traktu, już w głębi przełęczy. Strażnica stoi tam pusta od lat.","!flag:lamp_code",
               "flag:lamp_lead;journal:W głębi Mglistej Przełęczy wąska ścieżka odchodzi na północ od traktu. Prowadzi do opuszczonej strażnicy, skąd nadawano sygnały do Żelaznego Fortu.")],
 "antryian": [("…a Tobiasz z Elonhall? Trzy dni temu miał być w Czarnym Brodzie i nie dojechał. Woźnice widzieli jego wóz przy starym brodzie za miastem – i tyle.","!queststarted:sq_lost_wagon",
               "quest:sq_lost_wagon;discover:czarny_brod;journal:Podsłuchana wieść: wóz kupca Tobiasza zaginął przy starym brodzie pod Czarnym Brodem."),
              ("…na Płaskowyżu Cieni podobno biegł kiedyś szlak po samym klifie. Wskazówkę wyryto ponoć w Korytarzu Bogów, pod skrzydłem kamiennego orła.","!flag:cliff_shelf_found",
               "flag:cliff_lead;journal:Mówią, że dawny szlak po klifie Płaskowyżu Cieni zaczyna się od wskazówki pod skrzydłem kamiennego orła w Korytarzu Bogów.")],
 "elonhall": [("…brat Radosz od trzech dni nie odzywa się do nikogo. Podobno zszedł do krypt niżej, niż wolno, i coś tam zobaczył.","questdone:sq_uspieni;!queststarted:sq_ritual",
               "journal:W Elonhall mówią, że brat Radosz zobaczył coś w starszych kryptach. Brat Hostomił może wiedzieć więcej.")],
 "ligort": [("…na jarmarku stoi Wilhelm Karawaniarz i każdemu opowiada, jak banda znad Czarnego Lustra zabrała mu wozy. Szuka kogoś, kto się nie boi.","fair;!queststarted:sq_bell_camp",
             "journal:Na jarmarku Wilhelm Karawaniarz szuka pomocy przeciw bandzie znad Czarnego Lustra. Jeździ po jarmarkach Ligortu."),
            ("…w Złotej Przystani znaleźli w trzcinach skrzynię z Jonduru – z całą pieczęcią. Faktor Brannoc chodzi po nabrzeżu czerwony jak burak.","!queststarted:sq_seal",
             "discover:zlota_przystan;journal:W Złotej Przystani faktor Brannoc z Jonduru głowi się nad skrzynią złota znalezioną w trzcinach Szepczącego Rozlewiska.")],
 "any": [
         ("…starościna zapisuje chętnych do zawodów. Rzut snopem, strzelanie do wieńca i przyśpiewki – zwycięzca bierze sakiewkę!","fair",
          "journal:Na jarmarkach odbywają się zawody – starościna zapisuje chętnych na placu.")],
}
for k, lines in LEAD.items():
    for i, (t, cond, act) in enumerate(lines):
        key = "lead_%s_%d" % (k, i + 1)
        T[key], T[key + "_if"], T[key + "_act"] = t, cond, act

# ---------------- kwestie mieszkańców w przelocie (dymki nad głową)
BARK = {
 "villager":["Znowu podnieśli myto na moście…","Ciekawe, czy zdążę przed deszczem.","Gdzie się podziała ta motyka?","Kury nie niosą. Zła wróżba.","Sąsiad znów pędzi bimber. Czuć na pół wsi.","Byle do żniw…","Ktoś widział mojego kota? Rudy, gruby, wredny.","Dzieci, do domu! Słońce już nisko!","Mówię wam, coś wyje nocą w lesie.","Podatki, podatki… A gdzie ten król, jak go trzeba?"],
 "guard":["Spokojnie, ludzie, rozejść się.","Broń w pochwie, {g:wędrowcze|wędrowczyni}.","Jeszcze trzy godziny warty…","Kto ruszał mój chleb? {n:Zostawiłem|Zostawiłam} cały kawałek za lampą.","Widzę cię. Nic nie kombinuj.","Zimno jak w grobie na tym murze.","Mówią, że żołd przyjdzie w przyszłym tygodniu. Mówią tak od miesiąca."],
 "merchant":["Podejdź, pokażę ci, co dziś mam!","Najlepsze ceny w okolicy! No, prawie najlepsze.","Towary na drogę! Kto kupi?","Ech, ile dziś kosztuje dostawa…","Za oglądanie nie biorę! Jeszcze."],
 "innkeeper":["Gulasz gotowy, kto głodny?","Kto stłukł ten kufel, płaci!","Piwo się kończy, trzeba posłać po beczkę.","Żadnych bójek przed północą! Ile razy można powtarzać?"],
 "smith":["Żelazo trzeba kuć, póki gorące.","Kto znowu ruszał mój młot?","Węgiel drożeje z każdym dniem…","Jeszcze jedna podkowa i koniec na dziś."],
 "priest":["Niech żywioły mają was w opiece.","Módlcie się, póki bogowie słuchają.","Ofiara na świątynię? Każda moneta się liczy.","Pamiętajcie: magia ma swoją cenę.","Cierpliwości. Bogowie widzą wszystko."],
 "refugee":["Pachnie chlebem. Chyba z tamtej strony.","Gdzie tu nabrać wody bez płacenia?","Pytali, co umiem. Dobrze, że w ogóle pytali.","Wystarczy, że ktoś szarpnie za klamkę, i już jestem na nogach.","Kawałek podłogi na noc. Tyle mi trzeba."],
 "hunter":["Świeże tropy przy strumieniu. Duże.","Wilki znowu podeszły pod wieś.","Cicho… Coś przeszło przez krzaki.","Dobry dzień na polowanie."],
 "fisher":["Bierze dziś jak nigdy!||Nie bierze. Znowu.","Sieć porwana. Coś dużego pływa w tej wodzie.","Pachnie deszczem. Ryba będzie brać."],
 "miner":["Strop trzeszczy, mówię wam. Trzeszczy.","Pył w płucach, złoto w kieszeni. Prawie.","Pansusie, daj żyłę bogatą…"],
 "noble":["Co za smród. Czy ktoś tu kiedyś słyszał o kąpieli?","Służba! Gdzie jest moja służba?","Te drogi to skandal. Napiszę do króla."],
 "herbalist":["Mlecznik, zimnica, szarzyca… gdzie ja {n:włożyłem|włożyłam} tę szarzycę?","Kto ma kaszel, niech przyjdzie. Mam napar.","Trzeba zebrać, zanim zakwitnie."],
 "alchemist":["Jeszcze tylko szczypta siarki…","Nie zbliżać się! Eksperyment!","Gdzie mój destylator?!"],
 "stablemaster":["Spokojnie, mały, spokojnie…","Komuś trzeba podkuć konia?","Obrok drożeje. Konie jedzą jak smoki."],
 "captain":["Wiatr się zmienia. Trzeba będzie wypłynąć przed zmierzchem.","Każdy statek to modlitwa do Buaana.","Załoga pijana, a ładunek nie załadowany. Jak zwykle."],
 "trainer":["Gardę wyżej! Wyżej, mówię!","Nikt nie rodzi się mistrzem.","Pot w ćwiczeniach oszczędza krwi w walce."],
 "druid":["Słyszysz? Drzewa szepczą.","Ziemia pamięta każdy krok.","Pansus śpi niespokojnie…"],
 "any":["Ech, co za dzień.","Kto by pomyślał…","Słyszeliście, co mówią o Galithii?","Żeby tylko nie padało.","Ciekawe, co na obiad.","Bogowie, ależ zmęczenie dokucza.","Ładna pogoda. Za ładna. Coś się szykuje."],
 "night":["Noc… Lepiej siedzieć w domu.","Słyszysz? Wyje coś za palisadą.","Kto po nocy się włóczy, ten szuka kłopotów.","Ciemno choć oko wykol.","Zamykać okiennice, idzie noc."],
 "morning":["Dzień dobry, dzień dobry!","Kogut drze się od świtu.","Mgła nad polami. Pod wieczór będzie ładnie.","Do roboty, póki chłodno."],
 "evening":["Jeszcze tylko ten jeden kufelek…","Słońce zachodzi. Do domu, ludzie.","Kolacja stygnie!","Ciekawe, co dziś w karczmie."],
 "season_vinri":["Błoto po kolana. Wiosna, psiakość.","Rzeka znowu wylała.","Zasiewy ruszyły, dzięki Vinriemu."],
 "season_tigarus":["Upał jak w kuźni…","Wody! Kto ma wodę?","Słońce pali bez litości."],
 "season_pansus":["Żniwa! Każde ręce się przydadzą!","Ładny plon w tym roku.","Spichlerze pełne – Pansus łaskawy."],
 "season_buaan":["Wiatr zrywa dachy…","Burza idzie od morza.","Buaan się złości. Lepiej siedzieć w domu."],
 "season_orillan":["Zimno… Drwa się kończą.","Śnieg po kolana.","Byle do Roztopów."],
 "fullmoon":["Pełnia. Topielice wołają nad wodą.","Przy pełni nie chodź nad rzekę. Słyszysz?"],
 "festival":["Święto! Dziś nikt nie pracuje!","Muzykanci przyjechali! Tańczymy!"],
 "festival_przebudzenie":["Pierwszy tydzień roku. Kto dziś podniesie rękę na drugiego, ten cały rok będzie miał pod górkę.","Sędziowie w Przebudzenie nie sądzą. Złodzieje to wiedzą."],
 "festival_swieto_mlota":["Słyszysz? Kuźnie biją w rytm procesji!","Podobno w tym roku ktoś znowu podniósł wielkie kowadło nad głowę."],
 "festival_festiwal_zielonej_krwi":["Zielona wstążka na nadgarstku – żebyś pamiętał, skąd jesteś.","W Dolnej Tarczy bębny grają do świtu."],
 "festival_festiwal_lowiecki":["Rycerze wyjechali na łowy jeszcze przed świtem. Psy było słychać aż za rzeką.","Na Amfiteatrze ostatniego dnia wypuszczą niedźwiedzia. Byle nie trolla, jak trzy lata temu.","Elfy z Zielonej Grani znowu wygrają strzelanie. Jak co roku."],
 "fair":["Jarmark! Na placu zawody – rzut snopem, strzelanie, przyśpiewki!","Kupcy jarmarczni przywieźli towar, jakiego tu na co dzień nie ma.","Kto by pomyślał, że na jarmark zjedzie tylu ludzi.","Tylko dziesięć dni jarmarku – potem znów cisza do następnego."],
 "heretic":["To {g:ten|ta}, o {g:którym|której} mówią w świątyni…","Nie patrz na mnie, {g:heretyku|heretyczko}.","Ktoś powinien zawołać inkwizytora…","Odsuń się od {g:niego|niej}, dziecko."],
 "wanted":["To {g:ten poszukiwany|ta poszukiwana}! Straż!","Lepiej się nie zbliżać. Za tę głowę dają nagrodę.","Ta twarz wisi na liście gończym!"],
 "hurt":["Krwawisz! Idź do kapłana, zanim padniesz.","Wyglądasz jak śmierć na chorągwi.","Ktoś ci nieźle przyłożył, co?"],
 "regicide":["To {g:ten|ta}, co {g:zabił|zabiła} króla! Straż!","Królobójca! Bogowie, w naszym mieście!","Krew króla na jego rękach… Uciekajcie!","Paladyni już na ciebie czekają, {g:królobójco|królobójczyni}."],
 "famous":["To {g:ten|ta}, o {g:którym|której} śpiewają w karczmach!","Patrz, to {g:ten bohater|ta bohaterka}!","Podobno {g:sam|sama} {g:pokonał|pokonała} całe stado nieumarłych."],
 "kainer":["Zimno od {g:niego|niej} bije, czujesz?","Ktoś jeszcze poczuł ten chłód?"],
 "race_dwarf":["Krasnolud! Pewnie {g:przyszedł|przyszła} po nasze piwo.","Ciekawe, czy krasnoludy golą brody na pogrzeb."],
 "race_elf":["Elf. Pewnie patrzy na nas jak na dzieci.","Ładne uszy. Szpiczaste."],
 "race_gnome":["Kto robi tak cienkie szkiełka? Zapytam, jak będę {n:miał|miała} pieniądze.","{g:Mały|Mała}, a patrzy, jakby wszystko {g:wiedział|wiedziała}."],
 "race_drimhar":["Na bogów, ale olbrzym!","Uważaj, bo strop zawalisz!","Ciekawe, ile {g:taki|taka} je."],
 "race_halfelf":["Półelf. Ani to, ani tamto.","Elfie oczy, ludzki chód. Dziwne."],
 "race_human":["{g:Kolejny wędrowiec|Kolejna wędrowczyni}. Ciekawe, czego tu szuka."],
 "prof_priest":["{g:Kapłan! Pobłogosław, ojcze!|Kapłanka! Pobłogosław, matko!}","Znamię na przedramieniu… {g:prawdziwy kapłan|prawdziwa kapłanka}."],
 "prof_wildmage":["Coś mi się nie podobają te oczy…","Pachnie jak po burzy. Dziwne."],
 "prof_mercenary":["{g:Najemnik|Najemniczka}. Ciekawe, kto {g:mu|jej} płaci.","Z takim mieczem to można i smoka."],
 "prof_hunter":["{g:Łowca|Łowczyni}. Pewnie po wilki {g:przyszedł|przyszła}.","Ładny łuk. Cisowy?"],
 "prof_alchemist":["Pachnie siarką. {g:Alchemik|Alchemiczka}.","Uważajcie, {g:alchemik|alchemiczka} idzie. Zaraz coś wybuchnie."],
 "prof_smuggler":["Pilnujcie sakiewek…","{g:Ten|Ta} ma oczy złodzieja. Albo kupca. Jedno i to samo."],
 "kingdom_ligort":["Za króla Ladrigala! No, czasem.","W Ligorcie lasy, bagna i podatki."],
 "kingdom_galithia":["Durvan stoi. Durvan zawsze stał.","Za Galithię i Młot Ostilgara!"],
 "loc_tessedorn":["Patrz, znowu przywieźli pale pod północną bramę.","Jak róg zabrzmi dwa razy, dzieci do karczmy!"],
 "kingdom_antryian":["Bez eskorty za mury nie wychodź.","Rada znowu podniosła cła."],
 "kingdom_mardania":["Przymierze Świtu trzyma. Na razie.","Elfy i Mardanie przy jednym stole. Kto by pomyślał."],
 "story1":["Podobno jakiś posłaniec przyniósł królowi zakrwawiony list…","Mówią, że licze szukają czegoś na zachodzie. Czegoś starego."],
 "story2":["Słyszeliście? Ktoś widział smoka nad Wichrowymi Grzbietami!","Smok odleciał w burzę. Pierwszy raz od trzech er…"],
}
# kwestie ścigających przed walką (część 70): Game.PursuitLine
for i, l in enumerate(["Kapturnik unosi kuszę. „Za twoją głowę dają {bounty}. Dobry dzień na robotę.”", "„List gończy nie kłamie. Pójdziesz po dobroci czy po złości?”", "„Nic osobistego. Taka praca.”"]): T["pursuit_hunter_%d"%(i+1)] = l
for i, l in enumerate(["„Zaprzysięgliśmy bronić korony. Ty ją {g:zhańbiłeś|zhańbiłaś}.”", "„Bogowie widzieli, co {g:zrobiłeś|zrobiłaś}. Teraz zobaczy to nasz buzdygan.”", "„Stój w imię króla, którego nie zdołałeś już obronić!”"]): T["pursuit_paladin_%d"%(i+1)] = l
for k, lines in BARK.items():
    for i,l in enumerate(lines): T["bark_%s_%d"%(k,i+1)] = l

T["ending_seal"] = "Wrota Wymiarów zamknęły się z hukiem, który słyszano aż w Durvanie. Ogień Tigarusa stopił Klucz w pieczęci i przez wiele lat umarli na Rubieżach słabli, a licze tracili moc.\n\nPiąty Klucz znów zaginął – tym razem na zawsze, wtopiony w kamień bogów. Twierdza Arthal pozostanie zamknięta, a cztery klucze królów będą jedynie insygniami.\n\nCzy Kainer znajdzie inną drogę? Kapłani mówią, że bogowie nie przegrywają raz na zawsze. Ale dziś w Galithii po raz pierwszy od pół wieku zakwitły lipy.\n\n— KONIEC (Zapieczętowanie Wrót) —\nMożesz kontynuować wędrówkę po świecie."
T["ending_keep"] = "{g:Odszedłeś|Odeszłaś} od Wrót z Kluczem w dłoni. Pustka za tobą szeptała twoje imię jeszcze przez wiele nocy.\n\nCztery klucze królów i piąty – twój. Pierwszy raz od końca I Ery wszystkie znane są żywym. Królowie zwołują radę, uczeni z Akademii wertują lanarskie zwoje, a kapłani spierają się, czy otwarcie Twierdzy Arthal przyniesie powrót bogów, czy zagładę.\n\n«Gdy bóg śmierci znów postawi stopę na ziemi, serce świata zostanie otwarte. A ci, którzy odeszli, powrócą, by dopełnić tego, czego nie zdołali dokończyć.»\n\n— KONIEC AKTU I (Strażnik Klucza) —\nHistoria toczy się dalej…"
T["ending_dark"] = "Klucz Tigarusa przechodzi przez Wrota do zimnej dłoni, której nie widać. Czujesz, jak czas przestaje cię dotykać. Starość, strach, Ostatnia Podróż – wszystko odchodzi.\n\nA potem odchodzi też ciepło. I pamięć imion. I powód, dla którego kiedykolwiek {g:wędrowałeś|wędrowałaś}.\n\nW Galithii mówią dziś o nowym liczu, który prowadzi umarłych na zachód.\n\n— KONIEC (Sługa Kainera) —"
T["locked_wrota_wymiarow"] = "Nikt żywy nie zna drogi do Wrót – musisz najpierw zdobyć to, czego szukają licze."
T["locked_skrzydlata_twierdza"] = "Wejście do Twierdzy jest nieznane. Gwiezdna mapa Lanarów mogłaby je wskazać."
T["winter_route_grody_drimharow"] = "Drogi do Grodów są zasypane do Czasu Roztopów."
T["locked_dungeon_wichrowe_grzbiety"] = "Zawieje zasypują każde przejście. Bez wskazówek Bormfara nie znajdziesz leża."
T["locked_dungeon_bezkresna_puszcza"] = "Gąszcz jest nieprzebyty. Może ktoś w Kaldornie wie, gdzie szukać jaskini."
T["locked_dungeon_elonhall"] = "Kapłani Kultu Wstrzymanego Oddechu strzegą wejścia do krypt."
T["statue_kaldorn"] = "Pomnik Erwina Żelaznorękiego – surowego króla, który wygnał Równych Żywiołom."
T["statue_durvan"] = "Pomnik Ostilgara z młotem wzniesionym nad kowadłem."
T["statue_elonhall"] = "Posąg bohaterów Powstania Czarnej Gwiazdy, którzy w 613 roku wygnali Murahinów z Elonhall."
T["statue_kentrahs"] = "Pomnik Etherlina, założyciela Kentrahs."
T.update({
    "inn_durvan": "Karczma „Pod Krzywym Trybikiem”",
    "inn_elonhall": "Karczma „Pod Złamanym Wiosłem”",
    "inn_kazalfell": "Karczma „Pod Pękniętym Kowadłem”",
    "inn_zlota_przystan": "Karczma „U Białej Wdowy”",
    "inn_przylesie": "Karczma „Pod Torfową Łopatą”",
    "bark_loc_przylesie_1": "Odłóż worek pod daszkiem. Z moczarów przyjdą go zważyć.",
    "bark_loc_przylesie_2": "Kto idzie obok karczmy, niech spyta, czy Olek wrócił.",
    "bark_loc_hebanowe_moczary_1": "Tędy stawiaj nogi. Gdzie nie ma trawy, tam nie ma gruntu.",
    "bark_loc_walenhall_1": "Tę linę oddaj tragarzom. Na ostatni statek za krótka.",
    "bark_loc_kazalfell_1": "Od rana trzeci wózek. Kto następnym razem sprawdza strop?",
    "bark_loc_granndil_1": "Wiadra przynieś pod płot. Dzieci dalej dziś nie chodzą.",
    "bark_npc_bagniarz_olek_1": "Jak kłoda odpływa pod prąd, idź na brzeg.",
    "bark_npc_beekeeper_pim_1": "Te trzy ule zostawcie w cieniu. Od słońca robią się niespokojne.",
    "bark_npc_vexra_1": "Zostaw szkło przy ścianie. Ręką go nie chwytaj, jeszcze ciepłe.",
    "bark_npc_born_1": "Ostudź w wodzie. Od piwa tylko złapiesz zapach.",
    "bark_local_torfun_hunt_1": "W moczarach ktoś znów kopie po zmroku. {n:Słyszałem|Słyszałam} łopatę aż zza płotu.",
    "bark_local_torfun_bypass_1": "Idź za tyczkami. Jak jednej brakuje, szukaj następnej w trzcinie.",
    "bark_local_granndil_water_1": "Po wodę można już chodzić we dwoje. Tamir powiedział, że wolno.",
    "bark_local_granndil_safe_1": "Dzieci poszły po jagody starą ścieżką. Tym razem same.",
    "bark_local_granndil_bypass_1": "Dzieci chodzą po jagody objazdem przy kamieniach. Starą ścieżką już nikt.",
    "bark_local_granndil_prep_1": "Jutro Tamir sam przejdzie ścieżki. Dopiero potem puści dzieci.",
    "bark_local_torfun_prep_1": "Olek ostrzy tyczki od rana. Jutro pierwszy wóz pójdzie grzbietem.",
    "bark_local_seal_1": "Wczoraj zrobiliśmy zmianę warty o własnych siłach. Nie trzeba było nikogo wołać.",
    "bark_local_keep_1": "Mówią, że Klucz jest po naszej stronie. A warta dalej podwójna.",
    "bark_local_dark_1": "Po zmroku trzymaj się palisady. Na zachodnią drogę dziś nie wychodź.",
    "bark_story_dragon_peace_1": "Widzieli błękit nad przełęczą. Bormfar od tej pory nie mówi, że mu się przyśniło.",
    "bark_story_dragon_slain_1": "Od kilku nocy cisza nad Grzbietami. Jeden łowca wrócił z łuską taką jak na starych szkicach.",
})

write("texts", T)

# ---------------- księgi (Literatura z wiki)
B = []
def clean_md(t):
    t=re.sub(r'<[^>]+>','',t); t=re.sub(r'!\[\[[^\]]*\]\]','',t); t=re.sub(r'\[\[([^\]|]*\|)?([^\]]*)\]\]',r'\2',t)
    t=re.sub(r'^---.*?---','',t,flags=re.S); t=re.sub(r'\*\*|__','',t)
    return "\n\n".join(l.strip() for l in t.splitlines() if l.strip() and not l.strip().startswith('#'))
ids = {"Legenda o Równych Żywiołom":"lit_rowni","Legenda o Szarym Języku":"lit_szary","Legenda o Złotej Wierzbie":"lit_wierzba","Mit o Rozdarciu Kamiennego Grzbietu":"lit_grzbiet","Próba":"lit_proba","Uśmiech w lustrze wody":"lit_usmiech","Za Kurtyną Burzy":"lit_burza"}
WIKI = os.environ.get("ARTHALION_WIKI", "/mnt/user-data/uploads/Arthalion wiki Claude")
for p in sorted(glob.glob(os.path.join(WIKI, "Literatura", "*.md"))):
    title = os.path.basename(p)[:-3]
    B.append({"id":ids[title],"title":title,"text":clean_md(open(p,encoding="utf-8").read()),"wiki":title})
if B: write("books", B)
else: print("books: brak plików wiki (ARTHALION_WIKI) – books.json bez zmian")
