from common import write
import re, glob, os
T = {}
# Powitania: {hello} – zależne od pory dnia, {g:…|…} – od płci gracza, „A||B” – losowy wariant.
G = ["Witaj, wędrowcze.", "Niech bogowie mają cię w opiece.", "{hello}. Czego szukasz?", "Hm? Mów, tylko szybko.",
     "Nowa twarz! Rzadko kto tu zagląda.", "{hello}. Z daleka idziesz, co? Po butach widać.",
     "O, gość. Siadaj, jeśli masz chwilę – ja mam ich za dużo.", "{hello}. Ciężkie czasy, ale jeszcze stoimy.",
     "Czego? A, przepraszam – {hello}. Myślami jestem gdzie indziej.", "Witaj. Tylko nie mów, że przynosisz złe wieści.",
     "{hello}, {g:wędrowcze|wędrowczyni}. Dobrze widzieć kogoś, kto nie ucieka ze wschodu.", "Ach, witaj. Uważaj na kałużę – jest głębsza, niż wygląda."]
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
 "human":["Witaj. Ciężkie czasy, co?","Bogowie, kolejny wędrowiec.","{g:Słyszałeś|Słyszałaś} nowiny z Galithii?||{hello}. Jakie nowiny z traktu?","{hello}. Jak droga? Dużo zbójów?"],
 "halfelf":["Witaj. Ty też nigdzie nie pasujesz? Ja też.","{hello}. Elfy patrzą krzywo, ludzie też – a my się uśmiechamy. Co ci trzeba?"],
 "drimhar":["Mały człowiek. Mów głośno, bo nie słyszę z tej wysokości.","Hah! Witaj, maleńki. Nie nadepnę, obiecuję."]}.items():
    for i,l in enumerate(lines): T["greet_%s_%d"%(race,i+1)] = l
# reakcje na rasę gracza (gdy NPC jest innej rasy)
for race, lines in {
 "dwarf":["Krasnolud! Wasze piwo słynie aż tutaj. Wasze humory – też.","Krasnolud w tych stronach? Kopalnie się skończyły?"],
 "elf":["Elf w tych stronach? Rzadki widok. Nie patrz tak na nasze drzewa, rąbiemy tylko suche.","Witaj, {g:panie|pani} lasów. Czy jak tam was zwą."],
 "gnome":["Jesteś z Kazalfell? Mój brat miał tam kiedyś stoisko.","Ho, ho, mały mędrzec. {g:Zgubiłeś|Zgubiłaś} się w drodze do Kazalfell?"],
 "drimhar":["Na bogów… Jaki wielki. Uważaj na belkę, olbrzymie!","Nie zmieścisz się w drzwiach, olbrzymie. Pogadajmy na dworze."],
 "halfelf":["Półelf, co? Ani wasz, ani nasz. Ale witaj.","Masz elfie uszy i ludzkie oczy. Ciekawe połączenie."],
 "human":["Człowiek. Przynajmniej wiadomo, czego się po tobie spodziewać.","Witaj, człowieku. Was wszędzie pełno."]}.items():
    for i,l in enumerate(lines): T["greet_meet_%s_%d"%(race,i+1)] = l
RUM = {
 "any": ["Od kiedy wożą rannych, woźnice nie chcą brać pasażerów po zmroku.", "Wczoraj sąsiad przywiózł sól w woreczku po mące. Mówi, że za worek teraz płaci się prawie tyle co za sól."],
 "ligort": ["W mieście każą wozić drwa do składu. Od tego czasu u nas w piecu lądują nawet mokre gałęzie.", "Kupiec z moczarów kupił u mnie dwie pary butów. Przedtem mówił, że po torf jeździ się boso."],
 "galithia": ["Wuj wyjechał ze Słonogrodu z fartuchem po ojcu. Wciąż trzyma w kieszeni klucz do kuchni.", "Woźnicę z Lipowego Gaju poznasz po tym, że przed ciemnością każe wszystkim zejść z wozu i pchać."],
 "antryian": ["Strażnik pod murem mówi mi, że dalej odpowiadam za siebie. Jak przywożę towar, Rada liczy go aż na drugiej bramie.", "Na stepie zniknął ostatni wóz z eskortą. Wóz wrócił. Od tego czasu eskorty nikt nie widział."],
 "mardania": ["Babcia wciąż odsuwa miskę od elfów przy stole, a wnuk przynosi jej chleb od elfickiej piekarki.", "Za Smoczym Lasem znajomy zbiera łuski. Wrócił z torbą kamieni i mówi, że kupiec i tak nie zauważy."],
 "przylesie_villager": ["Żona Olka kładzie jego miskę bliżej ognia, odkąd ludzie wracają przed zmierzchem.", "Wczoraj skup odwołał wóz. Szkoda. Drewna starczy, ale bez torfu trzeba kupić dwa razy tyle."],
 "przylesie_innkeeper": ["Wójt przysyła ludzi, żebym z rana policzył, ilu bagniarzy wróciło. Wcześniej interesował go tylko rachunek za piwo.", "Kto jedzie na moczary, siada przy drzwiach. Żeby widzieć, kto z drogi jeszcze nie wrócił."],
 "walenhall": ["Po ostatnim statku zostały trzy pary butów do wydania. Za małe dla dorosłych, ale chłopiec z nabrzeża pytał, czy wolno mu wziąć obie lewe."],
 "kazalfell": ["Thorgar kiedyś wstrzymał zmianę o pół dnia. Ludzie klęli. Kwadrans później strop puścił w miejscu, gdzie mieli postawić lampy.", "Filipus posłał po wino, zanim do rady dotarły nowe rachunki za proch."],
 "npc_bagniarz_olek": ["Widziałem, jak coś złapało za czółno od spodu. Odtąd pcham je przed sobą z brzegu.", "Od suchego grzbietu nie schodź za światłem. Migotnik świeci tam, gdzie kończy się ziemia."],
 "npc_magistra_ilse": ["Na marginesie odpisu ktoś zapisał, że lampa pod piaskiem wciąż świeciła. Największe litery zostawił na zdanie o tym, ile zapłacił za wodę."],
 "role_guard": ["Przed zmrokiem spójrz, którą bramę jeszcze trzymają otwartą. Po zamknięciu szukaj światła w oknie wartowni.", "Od rana każą mi sprawdzać wozy bez eskorty. Kierowcom mówię, żeby przynajmniej wracali razem."],
 "role_merchant": ["Za te ceny też bym nie kupował, gdybym nie widział rachunku za straż na przeprawie.", "Przy ostatniej dostawie dostałem beczkę bez dna. List przewozowy za to piękny."],
 "role_innkeeper": ["Dwie ławy dziś puste. Woźnice mówią, że od przeprawy zawrócili przez wodę.", "Jak kupiec dużo pyta o zamki w pokojach, przyjechał z czymś, czego na targu nie zobaczysz."],
 "role_smith": ["Oddają mi od tygodnia same złamane okucia od wozów. Cokolwiek tam kładą na most, za płytko wbili gwoździe.", "Przed zimą wszyscy chcą nowych podków. Każdy chce je mieć przed pozostałymi."],
 "role_herbalist": ["Rybak z drugiego brzegu przychodzi po maść na ten sam bark. Zgadnij, po której stronie niesie sieć.", "Na mokre buty ziół jeszcze nie wyhodowałam. Wysyłam ludzi najpierw do ognia."],
 "role_fisher": ["Gdzie jest dno, wiem po tym, gdzie co roku rwała się sieć. W tym roku rwie się bliżej brzegu.", "Przy pełni zostawiam łódź uwiązaną. Żona mówi, że jestem przesądny, ale za każdym razem przytrzymuje linę."],
 "role_captain": ["Jeśli wiatr obróci się po południu, ruszymy przy następnym przypływie. Na zachód nie lubię płynąć bez marginesu."],
 "role_priest": ["Od wiosny ludzie częściej proszą mnie o modlitwę za żywych niż za zmarłych. Zwykle dopiero przy drzwiach mówią za kogo."],
 "role_hunter": ["Dwie sarny wyszły dziś na drogę i nawet nie spojrzały na wóz. Coś wypłoszyło je od strony lasu."],
 "role_miner": ["W sztolni słychać stukanie za murem. Nasza zmiana nikogo tam nie wysyłała."],
 "role_noble": ["Każdy bierze na wojnę po worku mąki. Żaden nie chce pamiętać, ile wziął, gdy dojdzie do rachunków."],
 "role_druid": ["Za trzecim menhirem ziemia już nie przyjmuje wody. Po ostatnim deszczu widziałem tam ślady, które nie wyschły aż do następnego dnia."],
 "role_alchemist": ["Od tygodnia ktoś skupuje całe worki piór. Ktoś pytał o cenę? Ja pytam, skąd je biorą."],
}
for k, lines in RUM.items():
    for i,l in enumerate(lines): T["rumor_%s_%d"%(k,i+1)] = l

# ---------------- kwestie mieszkańców w przelocie (dymki nad głową)
BARK = {
 "villager":["Znowu podnieśli myto na moście…","Ciekawe, czy zdążę przed deszczem.","Gdzie się podziała ta motyka?","Kury nie niosą. Zła wróżba.","Sąsiad znów pędzi bimber. Czuć na pół wsi.","Byle do żniw…","Ktoś widział mojego kota? Rudy, gruby, wredny.","Dzieci, do domu! Słońce już nisko!","Mówię wam, coś wyje nocą w lesie.","Podatki, podatki… A gdzie ten król, jak go trzeba?"],
 "guard":["Spokojnie, ludzie, rozejść się.","Broń w pochwie, wędrowcze.","Jeszcze trzy godziny warty…","Komu zostawiłem chleb? Cały kawałek za lampą.","Widzę cię. Nic nie kombinuj.","Zimno jak w grobie na tym murze.","Mówią, że żołd przyjdzie w przyszłym tygodniu. Mówią tak od miesiąca."],
 "merchant":["Świeży towar! Prosto z karawany!","Najlepsze ceny w okolicy! No, prawie najlepsze.","Sól, przyprawy, płótno! Kto kupi?","Ech, gdyby nie te zbóje na traktach…","Za oglądanie nie biorę! Jeszcze."],
 "innkeeper":["Gulasz gotowy, kto głodny?","Kto stłukł ten kufel, płaci!","Piwo się kończy, trzeba posłać po beczkę.","Żadnych bójek przed północą! Ile razy można powtarzać?"],
 "smith":["Żelazo trzeba kuć, póki gorące.","Kto znowu ruszał mój młot?","Węgiel drożeje z każdym dniem…","Jeszcze jedna podkowa i fajrant."],
 "priest":["Niech żywioły mają was w opiece.","Módlcie się, póki bogowie słuchają.","Ofiara na świątynię? Każda moneta się liczy.","Pamiętajcie: magia ma swoją cenę.","Cierpliwości. Bogowie widzą wszystko."],
 "refugee":["Głodno… tak głodno.","Wszystko zostało w Lipowym Gaju. Wszystko.","Czy ktoś widział moją siostrę? Wysoka, warkocze…","Umarli nie śpią. My też już nie śpimy.","Byle dalej na zachód…"],
 "hunter":["Świeże tropy przy strumieniu. Duże.","Wilki znowu podeszły pod wieś.","Cicho… Coś przeszło przez krzaki.","Dobry dzień na polowanie."],
 "fisher":["Bierze dziś jak nigdy!||Nie bierze. Znowu.","Sieć porwana. Coś dużego pływa w tej wodzie.","Pachnie deszczem. Ryba będzie brać."],
 "miner":["Strop trzeszczy, mówię wam. Trzeszczy.","Pył w płucach, złoto w kieszeni. Prawie.","Pansusie, daj żyłę bogatą…"],
 "noble":["Co za smród. Czy ktoś tu kiedyś słyszał o kąpieli?","Służba! Gdzie jest moja służba?","Te drogi to skandal. Napiszę do króla."],
 "herbalist":["Mlecznik, zimnica, szarzyca… gdzie ja włożyłam tę szarzycę?","Kto ma kaszel, niech przyjdzie. Mam napar.","Trzeba zebrać, zanim zakwitnie."],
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
 "heretic":["To {g:ten|ta}, o {g:którym|której} mówią w świątyni…","Nie patrz na mnie, heretyku.","Ktoś powinien zawołać inkwizytora…","Odsuń się od {g:niego|niej}, dziecko."],
 "wanted":["To {g:ten poszukiwany|ta poszukiwana}! Straż!","Lepiej się nie zbliżać. Za tę głowę dają nagrodę.","Ta twarz wisi na liście gończym!"],
 "hurt":["Krwawisz! Idź do kapłana, zanim padniesz.","Wyglądasz jak śmierć na chorągwi.","Ktoś ci nieźle przyłożył, co?"],
 "famous":["To {g:ten|ta}, o {g:którym|której} śpiewają w karczmach!","Patrz, to {g:ten bohater|ta bohaterka}!","Podobno {g:sam|sama} {g:pokonał|pokonała} całe stado nieumarłych."],
 "kainer":["Coś zimnego bije od tej osoby…","Ktoś jeszcze poczuł ten chłód?"],
 "race_dwarf":["Krasnolud! Pewnie {g:przyszedł|przyszła} po nasze piwo.","Ciekawe, czy krasnoludy golą brody na pogrzeb."],
 "race_elf":["Elf. Pewnie patrzy na nas jak na dzieci.","Ładne uszy. Szpiczaste."],
 "race_gnome":["Kto robi tak cienkie szkiełka? Zapytam, jak będę miał pieniądze.","{g:Mały|Mała}, a patrzy, jakby wszystko {g:wiedział|wiedziała}."],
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
 "kingdom_antryian":["Bez eskorty za mury nie wychodź.","Rada znowu podniosła cła."],
 "kingdom_mardania":["Przymierze Świtu trzyma. Na razie.","Elfy i Mardanie przy jednym stole. Kto by pomyślał."],
 "story1":["Podobno jakiś posłaniec przyniósł królowi zakrwawiony list…","Mówią, że licze szukają czegoś na zachodzie. Czegoś starego."],
 "story2":["Słyszeliście? Ktoś widział smoka nad Wichrowymi Grzbietami!","Smok odleciał w burzę. Pierwszy raz od trzech er…"],
}
for k, lines in BARK.items():
    for i,l in enumerate(lines): T["bark_%s_%d"%(k,i+1)] = l

T["ending_seal"] = "Wrota Wymiarów zamknęły się z hukiem, który słyszano aż w Durvanie. Ogień Tigarusa stopił Klucz w pieczęci i przez wiele lat umarli na Rubieżach słabli, a licze tracili moc.\n\nPiąty Klucz znów zaginął – tym razem na zawsze, wtopiony w kamień bogów. Twierdza Arthal pozostanie zamknięta, a cztery klucze królów będą jedynie insygniami.\n\nCzy Kainer znajdzie inną drogę? Kapłani mówią, że bogowie nie przegrywają raz na zawsze. Ale dziś w Galithii po raz pierwszy od pół wieku zakwitły lipy.\n\n— KONIEC (Zapieczętowanie Wrót) —\nMożesz kontynuować wędrówkę po świecie."
T["ending_keep"] = "{g:Odszedłeś|Odeszłaś} od Wrót z Kluczem w dłoni. Pustka za tobą szeptała twoje imię jeszcze przez wiele nocy.\n\nCztery klucze królów i piąty – twój. Pierwszy raz od końca I Ery wszystkie znane są żywym. Królowie zwołują radę, uczeni z Akademii wertują lanarskie zwoje, a kapłani spierają się, czy otwarcie Twierdzy Arthal przyniesie powrót bogów, czy zagładę.\n\n«Gdy bóg śmierci znów postawi stopę na ziemi, serce świata zostanie otwarte. A ci, którzy odeszli, powrócą, by dopełnić tego, czego nie zdołali dokończyć.»\n\n— KONIEC AKTU I (Strażnik Klucza) —\nHistoria toczy się dalej…"
T["ending_dark"] = "Klucz Tigarusa przechodzi przez Wrota do zimnej dłoni, której nie widać. Czujesz, jak czas przestaje cię dotykać. Starość, strach, Ostatnia Podróż – wszystko odchodzi.\n\nA potem odchodzi też ciepło. I pamięć imion. I powód, dla którego kiedykolwiek {g:wędrowałeś|wędrowałaś}.\n\nW Galithii mówią dziś o nowym liczu, który prowadzi umarłych na zachód.\n\n— KONIEC (Sługa Kainera) —"
T["locked_wrota_wymiarow"] = "Nikt żywy nie zna drogi do Wrót – musisz najpierw zdobyć to, czego szukają licze."
T["locked_skrzydlata_twierdza"] = "Wejście do Twierdzy jest nieznane. Gwiezdna mapa Lanarów mogłaby je wskazać."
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
    "bark_local_torfun_hunt_1": "W moczarach ktoś znów kopie po zmroku. Słyszałem łopatę aż zza płotu.",
    "bark_local_torfun_bypass_1": "Idź za tyczkami. Jak jednej brakuje, szukaj następnej w trzcinie.",
    "bark_local_granndil_water_1": "Po wodę można znów iść dwiema osobami. Tamir powiedział, że wolno.",
    "bark_local_granndil_safe_1": "Dzieci poszły po jagody starą ścieżką. Tym razem same.",
    "bark_local_seal_1": "Wczoraj zrobiliśmy zmianę warty o własnych siłach. Nie trzeba było nikogo wołać.",
    "bark_local_keep_1": "Mówią, że Klucz jest po naszej stronie. A warta dalej podwójna.",
    "bark_local_dark_1": "Po zmroku trzymaj się palisady. Na zachodnią drogę dziś nie wychodź.",
    "bark_story_dragon_peace_1": "Widzieli błękit nad przełęczą. Bormfar od tej pory nie mówi, że mu się przyśniło.",
    "bark_story_dragon_slain_1": "Od kilku nocy cisza nad Grzbietami. Jeden łowca wrócił z podobną łuską jak ta ze starych szkiców.",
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
