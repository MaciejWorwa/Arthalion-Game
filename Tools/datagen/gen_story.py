from common import write, clean
DL = []
def o(text, next="end", cond=None, act=None, once=False): return clean({"text":text,"next":next,"cond":cond,"act":act,"once":once})
def n(id, text, opts, act=None, speaker=None, alts=None):
    return clean({"id":id,"text":text,"options":opts,"act":act,"speaker":speaker,
                  "alts":[{"cond":c,"text":t} for c,t in alts] if alts else None})
def dlg(id, *nodes, start="start"): DL.append({"id":id,"start":start,"nodes":list(nodes)})

# Składnia tekstów: „A||B||C” – losowany wariant; {g:forma męska|forma żeńska} – zależnie od płci gracza;
# {sir}/{Sir} – panie/pani; {hello} – powitanie zależne od pory dnia; alts – (warunek, tekst) zastępuje tekst, gdy warunek spełniony.

# ---------------------------------------------------------------- wspólne klocki
RUM = o("Co słychać w okolicy?","rumor")
RUMN = n("rumor","{rumor}||„Ludzie mówią coś takiego…” Rozmówca ścisza głos. „{rumor}”||„Ludzie gadają. Ile w tym prawdy, nie wiem, ale…” {rumor}",
         [o("A coś jeszcze?","rumor2"),o("Ciekawe. Wróćmy do rzeczy.","start"),o("Dzięki, bywaj.","end")])
RUMN2 = n("rumor2","„Hm… no dobrze, jeszcze jedno.” {rumor}||Wzrusza ramionami. „Więcej nie wiem. Chociaż… {rumor}”||„Tyle, co wszyscy. No, może jeszcze to: {rumor}”",
          [o("Dzięki.","start"),o("Bywaj.","end")])
ABOUT = n("about","{locdesc}||„Co tu dużo mówić.” Rozgląda się. „{locdesc}”",[o("Rozumiem.","start")])
FINE = o("[Grzywna] Chcę zapłacić grzywnę i oczyścić swoje imię.","fine_paid","wanted","payfine")
FINE_PAID = n("fine_paid","Strażnik chowa monety i coś skrobie w zeszycie. „Dobra. Czysto. Ale następnym razem nie skończy się na pieniądzach.”",[o("Rozumiem.","start")],
              alts=[("wanted","Strażnik kręci głową. „Za mało. Wróć z pełną kwotą, to porozmawiamy.”")])
NIGHT_TIRED = ("night", "Ziewa szeroko. „O tej porze? Mów, tylko szybko – jutro wstaję przed świtem.”||„Ciemno już. Lepiej nie łaź po nocy, wędrowcze – noc należy do umarłych.”||Ktoś zerka na ciebie spod kaptura. „Nie śpisz? Ja też nie mogę. Za dużo myśli.”")
HERETIC = ("heresy>=30", "Rozmówca odsuwa się o krok i zerka, czy nikt nie patrzy. „Ludzie różnie o tobie gadają… Czego chcesz?”")

# ================================================================ role ogólne
dlg("role_villager",
    n("start","{greeting}",[
        RUM,
        o("Jak się tu żyje?","life"),
        o("Opowiedz o tym miejscu.","about"),
        o("[Ogłada] Wyglądasz na kogoś, kto wie więcej, niż mówi.","secret","oglada>=6",None,True),
        o("Bywaj.","end")], alts=[HERETIC, NIGHT_TIRED]),
    n("life","„Jak wszędzie: robota od świtu do zmroku, a podatki rosną szybciej niż zboże.”||„Byle do żniw. Potem byle do wiosny. I tak w kółko.”||„Spokojnie. Za spokojnie. Ludzie mówią, że to cisza przed burzą.”",[
        o("Co was najbardziej martwi?","worry"),o("Rozumiem.","start")],
      alts=[("season:vinri","„Roztopy. Błoto po kolana, ale zasiewy ruszyły. Jak Vinri da deszczu w porę, będzie chleb.”||„Wiosna. Dzieci znów biegają nad rzeką, a my łatamy dachy po zimie.”"),
            ("season:tigarus","„Upał jak w kuźni. Studnie płytsze z każdym dniem, a bydło ledwo stoi.”||„Czas Słońca. Pracujemy przed świtem i po zmroku, bo w południe nie idzie wytrzymać.”"),
            ("season:pansus","„Żniwa! Każde ręce się przydają. Chcesz zarobić? Nie? No tak.”||„Zbiory w tym roku niezłe. Byle poborcy nie zabrali połowy.”"),
            ("season:buaan","„Wichury. Wczoraj zerwało dach stodoły u sąsiada. Buaan się złości, mówią kapłani.”||„Czas Burz. Kto może, siedzi w domu i naprawia sieci albo uprzęże.”"),
            ("season:orillan","„Mróz trzyma, drwa się kończą. Byle do Roztopów.”||„Zima. Wilki podchodzą pod same płoty, a dzieci kaszlą.”")]),
    n("worry","„Umarli z Galithii. Na razie daleko, ale kto wie, ile jeszcze.”||„Ceny. Sól droższa niż w zeszłym roku o połowę, a kupcy mówią, że drogi niebezpieczne.”||„Moja córka chce iść do miasta. A tam same nieszczęścia.”||„Że kapłani przestaną nas słuchać, a bogowie razem z nimi.”",[o("Rozumiem.","start")]),
    n("secret","Rozmówca rozgląda się, po czym nachyla. „Skoro pytasz… {rumor}” Prostuje się. „Ale ode mnie tego nie wiesz.”",[o("Nic nie {g:słyszałem|słyszałam}.","start",None,"xp:5")]),
    RUMN, RUMN2, ABOUT)

dlg("role_refugee",
    n("start","Brudny płaszcz, zapadnięte policzki. „Wędrowcze… masz może coś do jedzenia? Cokolwiek.”||Ktoś siedzi przy drodze z tobołkiem. „Uciekamy ze wschodu. Umarli idą przez Galithię. Masz może kawałek chleba?”",[
        o("Weź rację podróżną.","thanks","item:ration","take:ration:1;faith:1;rep:galithia:1;xp:5"),
        o("Masz tu kilka talorów. (5 talorów)","coins","gold>=5","gold:-5;faith:1;rep:galithia:1"),
        o("Skąd uciekasz?","story"),
        o("Dokąd teraz pójdziesz?","where"),
        o("Przykro mi.","end")]),
    n("thanks","Chwyta rację obiema rękami, jakby bała się, że zniknie. „Niech Vinri ci to wynagrodzi, {g:dobry człowieku|dobra kobieto}. Dzieci dziś zjedzą.”",[o("Trzymajcie się.","end")]),
    n("coins","Patrzy na monety, potem na ciebie. „A już się zdawało, że nikt… Dziękuję. Kupię mąki, jeśli ktoś jeszcze sprzeda uchodźcy.”",[o("Powodzenia.","end")]),
    n("story","„Z okolic Słonogrodu. Port upadł w trzydziestym trzecim i od tamtej pory żyliśmy w Lipowym Gaju. Ale noce robią się coraz dłuższe, a palisada niewiele daje na to, co wychodzi z Rubieży.” Milknie na chwilę. „Najgorsze, że niektórych z nich znaliśmy. Sąsiad. Kowal. Szli w naszą stronę i nie mrugali.”",[
        o("A Wrota Wymiarów?","gates"),o("Rozumiem.","start")]),
    n("gates","„Stoją otworem od osiemdziesiątego dziewiątego – ponad pół wieku. Nikt, kto tam poszedł, nie wrócił. Ojciec mówił, że kiedyś ktoś je zamknie. Umarł, nie doczekawszy.”",[o("Może ktoś jeszcze zdąży.","start")]),
    n("where","„Na zachód. Do Ligortu, mówią, że tam przyjmują. Albo do portu – może jakiś statek zabierze nas dalej.”||„Gdziekolwiek, byle dalej od Rubieży. Pracy szukam. Umiem prząść i kopać rowy.”",[o("Powodzenia.","end"),o("Wróćmy do rozmowy.","start")]))

dlg("role_innkeeper",
    n("start","{greeting} Czego ci trzeba – miski, kufla czy łóżka?||„Siadaj, siadaj! Ogień się pali, piwo się leje.” {greeting}||Wyciera kufel brudną szmatą. „{hello}. Co podać?”",[
        o("Pokój na noc i ciepła strawa. (10 talorów)","room","gold>=10"),
        o("Co dziś w kotle?","menu"),
        o("Postaw kolejkę całej sali. (20 talorów)","round","gold>=20","gold:-20",True),
        o("Słychać coś ciekawego?","rumor"),
        o("Kto tu bywa?","regulars"),
        o("Opowiedz o tej okolicy.","about"),
        o("Bywaj.","end")],
      alts=[("night","Karczmarz przeciera oczy. „Kuchnia już zimna, ale łóżko się znajdzie. Wchodź, nie wpuszczaj chłodu.”"),
            ("fullmoon","„Pełnia… W taką noc lepiej siedzieć przy ogniu niż włóczyć się nad wodą. Co podać?”")]),
    n("room","„Pokój na górze, drugie drzwi. Siennik świeży, kołdra bez pcheł – prawie. Kolacja zaraz będzie.”",[
        o("Dziękuję. (Odpocznij)","end","gold>=10","inn:10"),o("Jednak jeszcze nie teraz.","start")]),
    n("menu","„Kapuśniak z boczkiem, chleb wczorajszy, ser twardy jak kamień – ale smaczny.”||„Gulasz z dziczyzny. Nie pytaj, z jakiej.”||„Kasza ze skwarkami i piwo. W tych czasach to i tak luksus.”",[o("Brzmi dobrze.","start")]),
    n("round","Sala ryczy z radości, kufle stukają o stoły. Ktoś klepie cię po plecach i nachyla się z cuchnącym piwem oddechem: „Wiesz, co mówią? {rumor}”\n\nInny, przekrzykując wszystkich, dorzuca: „E tam! Lepsze to: {rumor}”",[o("Na zdrowie!","start",None,"xp:10")]),
    n("regulars","„Woźnice, bagniarze, czasem jakiś najemnik. Kapłani przychodzą udawać, że nie piją.”||„Kupcy, co czekają na eskortę. Myśliwi. I ten stary w kącie – siedzi tu od trzech dni i nic nie mówi.”||„Wszyscy, co mają dwie miedziaki i suche gardło.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2, ABOUT)

dlg("role_smith",
    n("start","Uderzenia młota cichną. {greeting} Potrzebujesz ostrza czy pancerza?||Kowal ociera pot z czoła. „{hello}. Tylko szybko, żelazo stygnie.”||„Hm? Klient czy gapia?” {greeting}",[
        o("Czy mogę skorzystać z twojej kuźni?","forge"),
        o("Nauczysz mnie fachu? (40 talorów)","teach","gold>=40;smithing<50"),
        o("Jak idzie robota?","work"),
        o("Co powiesz o mojej broni?","weapon"),
        RUM, o("Bywaj.","end")],
      alts=[("night","Kowal gasi palenisko. „Na dziś koniec. Ale mów, skoro już jesteś.”")]),
    n("forge","„Kowadło stoi przy palenisku, węgla nie żałuj. Masz materiały – kuj. Tylko nie spal mi warsztatu.”",[
        o("[Kuźnia] Do roboty.","end",None,"screen:forge"),o("Może później.","start")]),
    n("teach","Kowal mierzy cię wzrokiem, potem podaje młot. „Nie z barku, z biodra. Patrz na kolor żelaza, nie na kowadło. Wiśniowe – kujesz, słomkowe – hartujesz.” Przez dwie godziny poprawia każdy twój ruch.||„Dobra. Najpierw nauczysz się dmuchać miechem, potem trzymać szczypce, a na końcu – może – uderzysz.” Kowal nie żartuje, ale po dwóch godzinach coś zaczyna ci wychodzić.",[
        o("Dziękuję, mistrzu.","start",None,"gold:-40;skill:smithing:8;time:120;msg:Twoje Kowalstwo rośnie.")]),
    n("work","„Roboty jak nigdy. Wojsko kupuje groty i podkowy, a żelaza jak na lekarstwo.”||„Kiepsko. Węgla brak, a ruda z gór idzie dwa razy dłużej przez te przełęcze.”||„Same naprawy. Ludzie łatają stare zamiast kupować nowe – czasy takie.”",[o("Rozumiem.","start")]),
    n("weapon","Kowal bierze broń, waży ją w dłoni i ogląda ostrze pod światło. „Nie najgorsza. Zadbana. Sporo już widziała, co?”||„Hm. Hartowanie byle jakie, ale ostrze trzyma. Dbaj o nie, a ono zadba o ciebie.”",[o("Dzięki.","start")],
      alts=[("prof:mercenary","„Najemnik, co? Widać po tym, jak trzymasz rękojeść. Ostrze stępione na kościach – nieumarli?” Kiwa głową. „Celuj w stawy.”"),
            ("prof:hunter","„Łowca. Grot ci się wyszczerbił. Na grubego zwierza bierz szerokie groty, nie te igły.”"),
            ("race:dwarf","„Krasnoludzka robota.” Kowal gwiżdże z podziwem. „Do takiej to ja się nie dotknę, bo jeszcze zepsuję.”")]),
    RUMN, RUMN2)

dlg("role_merchant",
    n("start","{greeting} Najlepsze towary w okolicy – no, może jedyne!||„Proszę, proszę, oglądaj! Za oglądanie nie biorę.” {greeting}||Kupiec podnosi wzrok znad liczydła. „{hello}. Kupujesz czy sprzedajesz?”",[
        o("Jak idą interesy?","business"),
        o("Skąd bierzesz towar?","goods"),
        o("Co dobrego dziś masz?","special"),
        RUM, o("Bywaj.","end")],
      alts=[("night","Kupiec zamyka okiennice. „Zamknięte, zamknięte… no, dla ciebie mogę uchylić. Tylko szybko.”")]),
    n("business","„Drogi niebezpieczne, karawany chodzą z eskortą, a eskorta kosztuje. Więc i ceny rosną.”||„Kiepsko. Ludzie kupują tylko sól, chleb i groty. Na jedwabie nie ma chętnych.”||„Dobrze! Wojna to dla kupca złoty czas. Nie patrz tak, ktoś musi sprzedawać bandaże.”",[o("Rozumiem.","start")]),
    n("goods","„Część z portu, część od krasnoludów. Resztę… lepiej nie pytaj.”||„Karawana z Cienistej Skały przyszła tydzień temu. Następna za miesiąc, jak bogowie dadzą.”",[o("Rozumiem.","start")]),
    n("special","„Mam bandaże, racje, pochodnie. Ktoś ostatnio pytał o lampy – to też mam.” Mruga. „Zajrzyj w towary.”||„Coś na drogę? Płaszcz, prowiant, sznur. Wędrowiec bez sznura to trup z ambicjami.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("role_alchemist",
    n("start","{greeting} Uważaj, czego dotykasz – połowa tych fiolek wybucha.||Pracownia pachnie siarką i miętą. „Nie dotykaj tego zielonego! …Ani tego. Właściwie niczego.” {greeting}||Alchemik nie odrywa wzroku od kolby. „Mów. Słucham. Mniej więcej.”",[
        o("Mogę skorzystać z twojego stołu alchemicznego?","table"),
        o("Skąd brać składniki?","ingredients"),
        o("Czy da się leczyć Piętno żywiołów?","strain"),
        o("Nad czym teraz pracujesz?","project"),
        RUM, o("Bywaj.","end")]),
    n("table","„Proszę bardzo. Tylko sprzątnij po sobie i nie mieszaj siarki z czymkolwiek, co kocha ogień.”",[o("[Alchemia] Do pracy.","end",None,"alchemy"),o("Później.","start")]),
    n("ingredients","„Zioła rosną w dziczy – mlecznik i zimnica prawie wszędzie, szarzyca w chłodnych dolinach, a złamaniec tylko tam, gdzie ziemia napiła się krwi. Części zwierząt bierz z upolowanych bestii. A jeśli połączysz składniki, których receptury nie znasz…” Uśmiecha się krzywo. „Cóż, czasem coś z tego wychodzi. Czasem wychodzą brwi.”",[o("Dzięki.","start")]),
    n("strain","„Piętno to cena za żywioł. Ogień zostawia blizny, lód ziębi od środka, ziemia sztywni stawy. Mija z czasem – sen, modlitwa, spokój. Kapłan może je zmyć, jeśli zapłacisz. Ale przy setce…” Kręci głową. „Przy setce ciało zapamiętuje na zawsze.”",[o("Będę uważać.","start")]),
    n("project","„Płyn, który świeci w ciemności i nie truje. Na razie świeci i truje.”||„Maść na oparzenia ze śluzu wrzątnika. Działa. Śmierdzi jak zdechły pies, ale działa.”||„Próbuję odtworzyć Kwas Wszechtrawiący gnomów z Kazalfell. Na razie przeżarł mi stół.”",[o("Powodzenia.","start")]),
    RUMN, RUMN2)

dlg("role_herbalist",
    n("start","{greeting} Zioła, maści, napary – czego szukasz?||Zielarka układa pęki suszu. „{hello}. Jeśli boli, mam coś na to. Jeśli nie boli – też coś mam.”||„Pachnie ci jak las po deszczu? To mięta. Albo moje skarpety.” Śmieje się. {greeting}",[
        o("Czego unikać w dziczy?","danger"),
        o("Co dobrze zrobi na rany?","wounds"),
        o("Gdzie szukać rzadkich ziół?","rare"),
        RUM, o("Bywaj.","end")]),
    n("danger","„Złudokwiatu nie wąchaj, bo zobaczysz rzeczy, których nie ma. Zastojnicy nie depcz, bo zarodniki są ciężkie jak ołów i wpychają się w płuca. A liściopióra nie zabijaj – Pansus nie wybacza.”",[o("Zapamiętam.","start")]),
    n("wounds","„Mlecznik na skaleczenia, zimnica na gorączkę. Bandaż zawsze czysty, inaczej zgnije ci noga, a wtedy żadne zioło nie pomoże.”||„Odpoczynek. Serio. Połowa moich klientów zdrowieje, bo w końcu przestaje biegać po bagnach.”",[o("Dzięki.","start")]),
    n("rare","„Noctus kwitnie tylko nocą, w miejscach, gdzie umarło dużo światła. Modrzenica na Modrych Wzgórzach wiosną. A szarzyca lubi zimne doliny i cień.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("role_guard",
    n("start","{greeting} Trzymaj broń w pochwie, a nie będzie kłopotów.||Strażnik mierzy cię wzrokiem od butów po czubek głowy. „Nowa twarz. Czego?”||„{hello}. Masz jakiś interes czy tylko się gapisz?”",[
        FINE,
        o("Jakie są tu prawa?","laws"),
        o("Spokojnie tu?","calm"),
        o("Gdzie znajdę świątynię albo karczmę?","directions"),
        o("[Przemytnik] Może zapomnisz, że mnie widziałeś? (40 talorów)","bribe","prof:smuggler;heresy>=10;gold>=40","gold:-40;heresy:-15",True),
        o("[Ogłada] {g:Słyszałem|Słyszałam}, że plotki o mnie to bzdury. Prawda? (40 talorów)","bribe","oglada>=7;heresy>=10;gold>=40;!prof:smuggler","gold:-40;heresy:-10",True),
        RUM, o("Bywaj.","end")],
      alts=[("wanted","Strażnik kładzie dłoń na rękojeści. „To ty. Słyszałem o tobie. Zapłać grzywnę albo zejdź mi z oczu, póki jestem w dobrym humorze.”"),
            ("heresy>=30","„Stój.” Strażnik przygląda się twojemu przedramieniu. „Gadają o tobie w koszarach. Jeden fałszywy ruch i wołam inkwizytora.”"),
            ("night","„Stój! Kto idzie?” Strażnik podnosi latarnię. „…Aha. Po nocy się nie włóczy, wędrowcze. Mów, czego chcesz.”")]),
    FINE_PAID,
    n("laws","„Magię wolno publicznie rzucać tylko kapłanom ze Znamieniem. Widzę czarownika bez tatuażu – wołam straż świątynną. Kradniesz – idziesz do lochu. Zabijasz – wisisz. Proste.”",[o("Rozumiem.","start")]),
    n("calm","„Spokojnie, póki ludzie trzymają łapy przy sobie.”||„Wilki pod murami w nocy. I ktoś kradnie kury. Wilki albo sąsiad.”||„Ostatnio jakieś podejrzane typy kręcą się przy drodze. Uważaj na siebie za bramą.”||„Ja tu stoję, więc jest spokojnie.” Prostuje się dumnie.",[o("Rozumiem.","start")]),
    n("directions","„Świątynię poznasz po dymie kadzideł. Karczmę – po krzykach. A tablicę ogłoszeń po tym, że nikt jej nie czyta.”",[o("Dzięki.","start")]),
    n("bribe","Strażnik zerka w lewo, w prawo, a monety znikają w jego rękawicy. „Pierwszy raz cię widzę. I ostatni, jasne?”",[o("Jasne.","end")]),
    RUMN, RUMN2)

dlg("role_priest",
    n("start","Niech {npcgod} ma cię w opiece. W czym mogę pomóc, wędrowcze?||Kapłan unosi dłoń w geście błogosławieństwa. „{npcgod} widzi wszystkich, którzy przekraczają ten próg. Mów, dziecko.”",[
        o("Ulecz moje rany. (15 talorów)","healed","gold>=15","gold:-15;heal"),
        o("Oczyść mnie z Piętna żywiołów. (30 talorów)","cleansed","gold>=30","gold:-30;cure"),
        o("Pobłogosław mnie przed drogą. (5 talorów)","blessed","!nogod;gold>=5","gold:-5;bless"),
        o("Chcę obrać {npcgod} za swojego patrona.","patron","nogod"),
        o("Chcę przejść Próbę Żywiołu i przyjąć Znamię.","initiation","nolicence"),
        o("Naucz mnie inkantacji twojego boga.","end","npclicence","train"),
        o("Wyznaję winy – oskarżają mnie o herezję. (Pokuta: 50 talorów)","penance","heresy>=20;gold>=50","gold:-50;heresy:-40"),
        o("Opowiedz o swoim bogu.","lore"),
        o("Czy bogowie nas słyszą?","doubt"),
        RUM, o("Bywaj.","end")],
      alts=[("heresy>=30","Kapłan nie podaje ci ręki. „Wiem, co mówią o tobie w mieście. Bogowie przyjmują skruchę – ale ja nie jestem bogiem. Mów, czego chcesz.”"),
            ("prof:priest","„{g:Brat|Siostra} w służbie! Witaj w domu {npcgod_gen}. Czego potrzebujesz, kapłanie?”")]),
    n("healed","Ciepłe dłonie dotykają ran, a kapłan mruczy modlitwę. „Rany się zasklepiają. Idź w pokoju – i nie wracaj tak szybko.”",[o("Dziękuję.","start")]),
    n("blessed","Kapłan kreśli w powietrzu znak twojego boga. „Niech prowadzi twoje kroki i odwraca od ciebie ostrza.”",[o("Dziękuję.","start")]),
    n("penance","Kapłan kreśli nad tobą znak żywiołu. „Bogowie widzą skruchę. Ludzie zapomną szybciej, niż myślisz – o ile nie dasz im nowego powodu.”",[o("Dziękuję.","start")]),
    n("cleansed","„Pozwól, że zmyję z ciebie żywioł…” Chłód, potem ciepło, potem nic. „Ciało pamięta, ale już nie płonie. Pamiętaj: magia zawsze ma swoją cenę.”",[o("Dziękuję.","start")]),
    n("patron","„Uklęknij.” Kapłan kładzie ci dłoń na głowie. „Od dziś twoja dusza będzie zmierzać ku domenie {npcgod_gen} – o ile wiara będzie silna. Módl się przy ołtarzach, a gdy przyjdzie Ostatnia Podróż, światło twojego boga będzie bliżej.”",[
        o("Przysięgam.","start",None,"setgod:@npc;faith:15"),o("Muszę to przemyśleć.","start")]),
    n("lore","{npcgoddesc}",[o("Rozumiem.","start")]),
    n("doubt","Kapłan milczy chwilę. „Słyszą. Ale bogowie odeszli z tego świata przez Wrota, gdy Kainer zabił Kirgona. Mówimy do nich jak do kogoś w sąsiedniej izbie – nie zawsze odpowiadają, ale zawsze słyszą.”||„Gdyby nie słyszeli, nie byłoby Znamion ani zaklęć. Ale słyszeć to nie to samo, co pomagać. Resztę musimy zrobić sami.”",[o("Rozumiem.","start")]),
    n("initiation","„Próba Żywiołu jest bolesna: ogień, woda, ziemia albo mróz sprawdzą, czy twoje ciało i dusza zniosą dotyk boga. Potem przysięga i Znamię na lewym przedramieniu. Od tej chwili wolno ci czarować – ale tylko mocą {npcgod_gen}. Inne żywioły staną się dla ciebie zakazane. Kult przyjmuje ofiarę w wysokości stu talorów i wymaga doświadczenia (poziom 3).”",[
        o("Jestem {g:gotów|gotowa}. (100 talorów)","initiated","level>=3;gold>=100;heresy<40","gold:-100;initiate:@npc"),
        o("Jeszcze nie teraz.","start")]),
    n("initiated","Ból jest krótki i oślepiający. Gdy wraca ci wzrok, na przedramieniu krwawi świeży znak. „Wstań, kapłanie. Już nikt nie nazwie cię heretykiem – dopóki władasz tylko naszym żywiołem.”",[o("Dziękuję.","start")]),
    RUMN, RUMN2)

dlg("role_stablemaster",
    n("start","{greeting} Konie, obrok, siodła – wszystko u mnie.||Stajenny poklepuje gniadosza po szyi. „Spokojnie, mały… {hello}. Szukasz wierzchowca?”||Pachnie sianem i końskim potem. „Uważaj na tego karego, gryzie. Czego trzeba?”",[
        o("Ile za konia?","price"),
        o("Jak dbać o konia w podróży?","care"),
        RUM, o("Bywaj.","end")],
      alts=[("race:drimhar","Stajenny zadziera głowę, coraz wyżej. „Na Pansusa… Olbrzymie, żaden koń cię nie uniesie. Ale obrok sprzedam, jak masz osła.”"),
            ("horse","„Jak się sprawuje twój wierzchowiec? Daj mu czasem marchew, to ci się odwdzięczy.”")]),
    n("price","„Dobry wierzchowiec to sto pięćdziesiąt talorów, z siodłem. Konno pojedziesz dwa razy szybciej niż na piechotę. Pamiętaj tylko o obroku – zimą i na pustyni koń nie znajdzie trawy.”",[o("Rozumiem.","start")]),
    n("care","„Obrok, woda, odpoczynek. Nie goń go po przełęczach zimą, bo straci kopyta. A na pustyni bierz dwa razy więcej wody – dla siebie i dla niego.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("role_captain",
    n("start","{greeting} Statki płyną do każdego większego portu – Durvan, Atelborn, Amalren, Graven. Rejs opłacasz, wybierając trasę na mapie świata.||Kapitan portu żuje tytoń i patrzy na morze. „{hello}. Płyniesz gdzieś czy {g:przyszedłeś|przyszłaś} popatrzeć na mewy?”",[
        o("Dokąd płyną statki?","routes"),
        o("A pora burz?","storms"),
        o("Bezpiecznie na morzu?","danger"),
        RUM, o("Bywaj.","end")]),
    n("routes","„Durvan, Atelborn, Amalren, Graven – i każda dziura po drodze, jak kto dopłaci. Trasę wybierasz na mapie świata, a ja ci powiem, czy jest statek.”",[o("Rozumiem.","start")]),
    n("storms","„W Czasie Burz lepiej siedzieć w porcie. Sztormy zatapiają co trzeci statek… no, może co dziesiąty. Ale spóźnienia murowane.”",[o("Dzięki.","start")],
      alts=[("season:buaan","„Spójrz na niebo. Właśnie teraz jest pora Buaana – kto wypływa, ten modli się dwa razy. Wypływam tylko za podwójną stawkę.”")]),
    n("danger","„Piraci rzadziej niż kiedyś – wojna wszystkich wyssała. Ale przy wybrzeżach Galithii coś pływa pod wodą. Coś dużego. Rybacy nie wypływają po zmroku.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("role_trainer",
    n("start","{greeting} Uczę tych, którzy płacą. Pięćdziesiąt talorów za lekcję – podstawy, do 50 punktów. Dalej uczy już tylko doświadczenie.||Nauczyciel zakłada ręce na piersi. „Chcesz się czegoś nauczyć, czy tylko pomachać kijem? Pięćdziesiąt talorów za lekcję. Podstawy pokażę, mistrzem zrobi cię dopiero droga.”",[
        o("Trening walki wręcz. (50 talorów)","done","gold>=50;melee<50","gold:-50;skill:melee:4;time:120"),
        o("Trening strzelectwa. (50 talorów)","done","gold>=50;ranged<50","gold:-50;skill:ranged:4;time:120"),
        o("Nauka przetrwania. (50 talorów)","done","gold>=50;survival<50","gold:-50;skill:survival:4;time:120"),
        o("Lekcja handlu i targowania. (50 talorów)","done","gold>=50;trade<50","gold:-50;skill:trade:4;time:120"),
        o("Nauka skradania. (50 talorów)","done","gold>=50;stealth<50","gold:-50;skill:stealth:4;time:120"),
        o("Masz jakąś radę za darmo?","advice"),
        o("Bywaj.","end")]),
    n("done","Dwie godziny potu, siniaków i przekleństw. „Dobrze. Lepiej niż myślałem. Wróć, gdy będziesz chciał więcej.”||„No! Wreszcie coś. Jeszcze kilka lekcji i może przestaniesz się wstydzić.”",[o("Dziękuję.","start")]),
    n("advice","„Nie walcz z trzema naraz. Cofnij się do drzwi, niech podchodzą po jednym.”||„Nieumarłych nie boli – ale nadal muszą widzieć, gdzie idą. Celuj w głowę.”||„Śpij. Zmęczony wojownik to martwy wojownik.”||„Kto atakuje ze skradania, trafia mocniej. Zachodź od tyłu.”",[o("Dzięki.","start")]),
    )

dlg("role_noble",
    n("start","{greeting}||Szlachcic unosi brew, jakby zobaczył plamę na kaftanie. „Tak? Czego?”||„Ach, podróżnik.” Szlachcic wącha chusteczkę nasączoną perfumą. „Mów, byle krótko.”",[
        RUM,
        o("Co sprowadza szlachcica w takie miejsce?","why"),
        o("Jak sprawy w królestwie?","politics"),
        o("[Ogłada] Wasza wysokość raczy… żartować z biednego wędrowca?","flatter","oglada>=7",None,True),
        o("Bywaj.","end")],
      alts=[("level>=8","Szlachcic prostuje się na twój widok. „Wieści o tobie dotarły i tutaj. Ludzie mówią o twoich czynach przy stołach. Czym mogę służyć?”")]),
    n("why","„Interesy. Mój ród ma tu ziemię, którą ktoś musi doglądać.”||„Uciekam od żony, jeśli musisz wiedzieć.”||„Polowanie. A raczej – udawanie, że poluję, podczas gdy służba robi resztę.”",[o("Rozumiem.","start")]),
    n("politics","„Król lawiruje, rody knują, gildie liczą pieniądze. Jak zwykle.”||„Kto ma zboże, ten rządzi. Wojna na wschodzie podniosła ceny – niektórzy się cieszą.”||„Nie rozmawiam o polityce z obcymi. Za dużo uszu.”",[o("Rozumiem.","start")]),
    n("flatter","Szlachcic śmieje się mimo woli. „Masz język, wędrowcze! Lubię takich.” Rzuca ci sakiewkę. „Masz – za poprawę humoru.”",[o("Dziękuję, panie.","start",None,"gold:15")]),
    RUMN, RUMN2)

dlg("role_hunter",
    n("start","{greeting} Tropię zwierzynę, czasem coś gorszego.||Myśliwy czyści łuk i nawet nie podnosi wzroku. „Mów cicho. Zwierzyna słyszy dalej, niż myślisz.”||„{hello}. Wracasz z lasu? {g:Widziałeś|Widziałaś} coś?”",[
        o("Co poluje w okolicy?","beasts"),
        o("Nauczysz mnie czytać tropy?","teach","!flag:hunter_lesson"),
        RUM, o("Bywaj.","end")]),
    n("beasts","„Wilki, dziki, czasem niedźwiedź. A po zmroku… rzeczy, które nie zostawiają tropów.”||„Odkąd umarli chodzą po Galithii, zwierzyna ucieka na zachód. Las jest pełny, ale nerwowy.”||„Mam wrażenie, że coś mnie obserwuje, kiedy sprawdzam sidła. Może to tylko starość.”",[o("Rozumiem.","start")]),
    n("teach","Myśliwy przykuca i rysuje palcem w błocie. „Patrz. Złamana gałązka, ale liście jeszcze zielone – przeszło rano. Odcisk głębszy z przodu, bo biegło. A tu…” Godzinę później wiesz więcej niż rano.",[o("Dziękuję za lekcję.","start",None,"flag:hunter_lesson;skill:survival:2;time:60")]),
    RUMN, RUMN2)

dlg("role_druid",
    n("start","Ziemia słyszy twoje kroki, wędrowcze.||Druid stoi bez ruchu jak drzewo. Dopiero po chwili otwiera oczy. „Długo {g:szedłeś|szłaś}. Las to wie.”||„Cicho. Słuchaj.” Wiatr w gałęziach. „Teraz możesz mówić.”",[
        o("Co mówi ziemia?","earth"),
        o("Kim są druidzi?","druids"),
        RUM, o("Bywaj.","end")]),
    n("earth","„Że jest zmęczona. Krew wsiąka w nią szybciej niż deszcz.”||„Że idzie zima dłuższa niż inne. Korzenie chowają się głębiej.”||„Że coś na wschodzie gnije. Nawet tutaj czuję to w korzeniach.”",[o("Rozumiem.","start")]),
    n("druids","„Czcimy Pansusa nie w świątyniach, lecz żyjąc z ziemią. Nikt nie powinien górować nad przyrodą – tylko w niej współistnieć.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("role_king",
    n("start","„Czego chcesz od korony?”||Władca przygląda ci się zmęczonym wzrokiem. „Mów. Mam jeszcze trzy audiencje przed wieczerzą.”",[RUM,o("Wybacz, {sir}.","end")]),
    RUMN, RUMN2)

dlg("role_bandit", n("start","„Czego?” Zbój bawi się nożem. „Idź swoją drogą, póki możesz.”",[o("Już idę.","end")]))

dlg("role_miner",
    n("start","{greeting}||Górnik wyciera czarne od pyłu ręce. „Na Pansusa, dzień jasny jak cholera. Czego?”||„Uważaj na głowę – tu wszystko jest za nisko.” {greeting}",[
        o("Jak praca w kopalni?","work"),
        o("Co jest pod ziemią?","deep"),
        RUM, o("Bywaj.","end")]),
    n("work","„Ciężko. Stropy trzeszczą, pył w płucach, a płacą jak zawsze za mało.”||„Żyła się kończy. Jeszcze rok, może dwa, i trzeba będzie kopać głębiej.”",[o("Rozumiem.","start")]),
    n("deep","„Rdzawniki wyżerają żelazo z ziemi, czerwce wyżerają rdzawniki. A głębiej?” Zniża głos. „Głębiej coś stuka. Jakby ktoś kopał z drugiej strony.”",[o("Brr.","start")]),
    RUMN, RUMN2)

dlg("role_fisher",
    n("start","{greeting}||Rybak naprawia sieć, nie przerywając pracy. „Bierze dziś słabo. Może ty mi przynosisz szczęście?”||„{hello}. Ryby nie lubią hałasu, więc mów cicho.”",[
        o("Jak połowy?","catch"),
        o("Co pływa w tych wodach?","water"),
        RUM, o("Bywaj.","end")]),
    n("catch","„Marnie. Sieci rwą się na czymś pod wodą.”||„Dobrze! Wczoraj sum długi jak łódka. No, prawie.”||„Woda zimna, ryba głęboko. Trzeba czekać.”",[o("Rozumiem.","start")]),
    n("water","„Ryby, raki, czasem coś, co patrzy na ciebie z dna. Przy pełni nie wypływam – topielice wołają ludzi po imieniu.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

# ================================================================ główny wątek – postacie
dlg("dlg_courier",
    n("start","Krasnolud leży na ławie przy ogniu. Bandaż na jego boku jest czarny od krwi, a skóra wokół rany szara jak popiół. Karczmarz stoi obok z miską wody i bezradną miną.\n„Ty… nie wyglądasz na kogoś z Rady…” Krasnolud łapie cię za rękaw. „Ale nie mam już czasu wybierać.”",[
        o("Kim jesteś? Co ci się stało?","who"),
        o("Spokojnie. Mogę jakoś pomóc?","help"),
        o("[Leczenie] Pokaż ranę.","wound","prof:priest")]),
    n("wound","Odsłaniasz bandaż. Rana nie krwawi – sączy się z niej coś ciemnego i zimnego. Szara skóra pełznie wzdłuż żeber jak szron po szybie. Znasz takie rany tylko z opowieści kapłanów. Twoja modlitwa jej nie zatrzyma.\nHadrik patrzy na twoją twarz i rozumie. „Tak myślałem.”",[o("Kim jesteś?","who")]),
    n("who","„Hadrik. Kurier archiwisty Thorena z Durvanu.” Krzywi się z bólu. „Ostrze nieumarłego… one nie goją się jak zwykłe rany.” Kaszle, na brodzie zostaje czarna plama. „Licze… szukają piątego klucza. Klucza Lanarów. Znaleźliśmy ich zapiski w Gravefell.”",[
        o("Piąty klucz? Do Twierdzy Arthal?","key"),
        o("Licze? Tutaj, w głębi kraju?","liches")]),
    n("liches","„Nie tutaj. Jeszcze nie.” Uśmiecha się krzywo. „Mnie dopadli przy przełęczy. Trzech jeźdźców bez twarzy. Uciekłem… prawie.”",[o("Mów o kluczu.","key")]),
    n("help","„Nie mnie.” Wciska ci w dłoń zakrwawiony pergamin z pieczęcią Durvanu. „Mnie już nikt nie pomoże. Weź list.”",[o("Co mam z nim zrobić?","key")]),
    n("key","„Cztery klucze mają królowie. Piąty zaginął z Lanarami. Jeśli słudzy Kainera go znajdą…” Recytuje słabnącym głosem: „«Gdy bóg śmierci znów postawi stopę na ziemi, serce świata zostanie otwarte». Zanieś list do króla. Któregokolwiek. A potem… do Akademii w Elonhall. Thoren mówił, że tam wiedzą o Lanarach najwięcej.”",[
        o("Zrobię to. Odpoczywaj.","dying",None,"give:courier_letter;flag:got_letter"),
        o("Daję słowo.","dying",None,"give:courier_letter;flag:got_letter")]),
    n("dying","Hadrik puszcza twój rękaw. „Dobrze… Dobrze.” Zamyka oczy. Jego oddech cichnie… i po chwili ustaje. Ktoś w karczmie szepcze modlitwę do Vinriego, ktoś inny zdejmuje czapkę.\n\n(Zadanie: zanieś list do władcy – w Kaldornie, Durvanie, Elonhall albo Kentrahs.)",[
        o("[Zamknij mu oczy]","end",None,"leave;journal:Kurier Hadrik zmarł, przekazując mi list. Licze szukają piątego klucza.")]))

dlg("dlg_ladrigal",
    n("start","Król Ligortu siedzi na tronie ze zmęczoną twarzą. Obok szepcze dwóch doradców w futrach. „Mów krótko. Mam na głowie rody, gildie i kapłanów – a teraz jeszcze ciebie.”",[
        o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("{g:Słyszałem|Słyszałam} legendę o Równych Żywiołom…","rowni","!queststarted:sq_rowni"),
        o("[Równi Żywiołom] Wszyscy pięciu nie żyją.","rowni_done","quest:sq_rowni;var:rowni_slain>=5"),
        o("[Równi Żywiołom] Jeszcze ich szukam.","rowni_wait","quest:sq_rowni;var:rowni_slain<5"),
        o("Jak sobie radzi Ligort?","realm"),
        o("Wybacz, panie.","end")],
      alts=[("flag:capital_done","Ladrigal unosi wzrok znad dokumentów. „Znowu ty. Wieści z Elonhall? Mów – tym razem mam czas.”"),
            ("questdone:sq_rowni","Król wstaje, gdy wchodzisz – zaszczyt, którego nie dostępują nawet hrabiowie. „Pogromca Równych. Czym mogę służyć?”")]),
    n("capital","Ladrigal czyta długo, a doradcy próbują zajrzeć mu przez ramię. Odprawia ich gestem. „Mój przodek, Erwin Żelaznoręki, mówił, że korona to klucz, nie miecz. Teraz rozumiem.” Podaje ci glejt z królewską pieczęcią. „Klucz Pansusa jest bezpieczny w Kaldornie. Ale piąty… Jedź do Elonhall, do Wysokiej Akademii. Magistra Varn zna ruiny Lanarów lepiej niż ktokolwiek. Weź też to – na drogę.”",[
        o("Ruszam natychmiast.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:ligort:10")]),
    n("realm","„Ligort jest wielki, ale nie silny. Lasy, bagna i ambicje możnych. Gdy Galithia płonie, każdy lord liczy, ile zarobi na zbożu dla uchodźców.” Wzdycha. „A ja muszę udawać, że tego nie widzę, bo bez nich nie mam armii.”",[o("Rozumiem.","start")]),
    n("rowni","„Pięciu paladynów Erwina. Ogłosili się Równymi Żywiołom i zostali wygnani. Znaleźli w puszczy jaskinię… i wyszli z niej jako upiory. Do dziś błąkają się po Ligorcie: w Wilczych Borach, Hebanowych Moczarach, Kamiennych Ostępach, Złotej Kniei. Piąty – ten od ognia – podobno nie opuszcza jaskini w sercu Bezkresnej Puszczy.” Król patrzy ci prosto w oczy. „Zakończ tę legendę, a korona ci tego nie zapomni.”",[
        o("Przyjmuję to zadanie.","end",None,"quest:sq_rowni;flag:know_rowni_cave"),o("Może później.","start")]),
    n("rowni_wait","„Nie śpiesz się. Czekali trzysta lat, poczekają jeszcze kilka dni.” Król uśmiecha się blado. „Ale nie umieraj – Ligort potrzebuje kogoś, kto skończy, co zaczął.”",[o("Wrócę.","start")]),
    n("rowni_done","Król wstaje z tronu – pierwszy raz od twojego przybycia. „Pięć mieczy…” Głos mu się łamie. „Długo czekał Ligort na ten dzień. Erwin wygnał ich, ja ich pochowam. Z honorami – bo kiedyś byli bohaterami.”",[o("Dla Ligortu.","end",None,"complete:sq_rowni")]))

dlg("dlg_falham",
    n("start","Król Galithii, krasnolud o siwej brodzie zaplecionej w warkocze, stoi nad mapą pełną czarnych znaków. Każdy znak to utracona osada. „Kolejny ochotnik? Mów. Krótko.”",[
        o("[Główny wątek] Niosę list Thorena. Kurier Hadrik nie żyje.","capital","quest:main=capital;item:courier_letter"),
        o("[Główny wątek] Mam Klucz Tigarusa. Idę do Wrót.","gates","quest:main=gates"),
        o("Jak wygląda wojna?","war"),
        o("Co oznaczają te czarne znaki?","map"),
        o("Wybacz, panie.","end")],
      alts=[("race:dwarf","Falham podnosi wzrok i na moment łagodnieje. „Krew z naszej krwi. Mów, {g:bracie|siostro}.”")]),
    n("capital","Falham czyta i zaciska pięść tak, że trzeszczy pergamin. „Hadrik był dobrym kurierem. Znałem jego ojca.” Przez chwilę milczy. „Przysięgałem przed Młotem Ostilgara, że Durvan nie upadnie. Ale Durvan to nie wszystko. Jedź do Elonhall – Akademia ma zapiski o Lanarach. Weź ten glejt i złoto. I… dziękuję.”",[
        o("Ruszam.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:galithia:10")]),
    n("war","„Wschód i część północnego zachodu – stracone. Słonogród upadł w trzydziestym trzecim. Durvan stoi, Żelazny Fort trzyma przełęcz.” Uderza palcem w mapę. „Ale umarli nie śpią, nie jedzą i nie dezerterują. A moi żołnierze robią wszystkie trzy rzeczy.”",[o("Rozumiem.","start")]),
    n("map","„Wsie. Kopalnie. Porty.” Przesuwa palcem po znakach. „Tu był Lipowy Gaj. Tu Słonogród. Tu moja siostra miała dom.” Odwraca wzrok. „Każdy znak to obietnica, której nie dotrzymałem.”",[o("Przykro mi, panie.","start")]),
    n("gates","Falham patrzy na ciebie długo. „Klucz Vinriego noszę od dnia koronacji i nigdy nie czułem, żeby grzał. Twój… pulsuje.” Kładzie ciężką dłoń na twoim ramieniu. „Galithia da ci ludzi do Lipowego Gaju. Dalej idziesz {g:sam|sama}. Niech Vinri prowadzi twoją duszę.”",[o("Dziękuję, panie.","end",None,"gold:200;give:healing_potion:3;rep:galithia:10")]))

dlg("dlg_eldric",
    n("start","Eldric XIX w ciężkiej koronie siedzi otoczony doradcami z Rady Złotych Pierścieni. Każdy z nich nosi więcej złota niż król. „Witaj w Elonhall. Mów, zanim Rada znów zacznie się kłócić.”",[
        o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("Jak rządzi się Ant-Ryianem?","realm"),
        o("Rada wygląda na… zamożną.","council"),
        o("Wybacz, panie.","end")]),
    n("capital","Król czyta, a doradcy szepczą coraz głośniej. „Rada nie da wojska – nasza armia nie wychodzi za mury. Ale Akademia jest tuż obok. Idź do Magistry Varn.” Ściszonym głosem dodaje: „I weź to, nim Rada zmieni zdanie.”",[
        o("Dziękuję.","end",None,"take:courier_letter;give:kaldorn_seal;gold:100;flag:capital_done;rep:antryian:10")]),
    n("realm","„Formalnie – ja. W praktyce – Rada Złotych Pierścieni i ci, którzy płacą za eskortę karawan. Poza murami rządzą gobliny i Murahini.” Uśmiecha się gorzko. „Nazwano mnie na cześć ostatniego prawowitego króla. Ironia losu.”",[o("Rozumiem.","start")]),
    n("council","Jeden z doradców chrząka znacząco. Eldric udaje, że nie słyszy. „Zamożną. Tak. Ant-Ryian zawsze lepiej liczył złoto niż żołnierzy.”",[o("Rozumiem.","start")]))

dlg("dlg_keldaros",
    n("start","Młodo wyglądający półelf o zimnych, zielonych oczach siedzi na tronie z ciemnego drewna. Ani elfi, ani mardański – jak on sam. „Przybywasz z daleka. Czego chcesz od Mardanii?”",[
        o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("Jak żyje się elfom i Mardanom?","realm"),
        o("Ty też jesteś półelfem. Jak to jest?","halfelf","race:halfelf"),
        o("Wybacz, panie.","end")]),
    n("capital","Keldaros czyta bez wyrazu. „Klucz Tigarusa… Tigarus był bogiem Lanarów i opiekunem tych ziem. Jeśli ktoś ma prawo go szukać, to Mardania.” Uśmiecha się chłodno. „Ale ja jestem królem, nie poszukiwaczem. Jedź do Elonhall, do Akademii. I wróć, gdy będziesz wiedział więcej.”",[
        o("Tak zrobię.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:mardania:10")]),
    n("realm","„Przymierze Świtu trzyma. Ja jestem jego dowodem – i dlatego obie strony patrzą na mnie z nieufnością.” Stuka palcami w poręcz. „Elfy widzą we mnie Mardana, Mardanie – elfa. Tylko matka widzi syna.”",[o("Rozumiem.","start")]),
    n("halfelf","Po raz pierwszy w jego oczach pojawia się coś ciepłego. „Wiesz, jak to jest. Wszędzie gość, nigdzie domownik.” Kiwa głową. „Ale to my widzimy, gdzie obie strony kłamią. To przydatne. Pamiętaj o tym.”",[o("Zapamiętam.","start",None,"rep:mardania:2")]))

dlg("dlg_lenna",
    n("start","Elficka królowa matka, z włosami białymi jak len, przycina róże w ogrodzie pałacu. „Mój syn ma ciężkie serce. Ty też wyglądasz na kogoś, kto niesie za dużo.”",[
        o("Jak wyglądały czasy przed Przymierzem?","past"),
        o("Dlaczego abdykowałaś?","abdication"),
        RUM, o("Bywaj, pani.","end")]),
    n("past","„Paliliśmy ich osady, oni nasze lasy. Każde pokolenie miało swoją wojnę i swoje usprawiedliwienie.” Odkłada nożyce. „Pokochałam mardańskiego króla, bo był pierwszym, który zapytał, ile jeszcze dzieci musi zginąć. Nie znałam odpowiedzi. Nadal jej nie znam.”",[o("Rozumiem.","start")]),
    n("abdication","„Bo elfy żyją za długo, by rządzić ludźmi. Mardanie potrzebowali króla, który zestarzeje się razem z nimi – choć trochę.” Uśmiecha się smutno. „Keldaros zestarzeje się szybciej niż ja. To najcięższa myśl, jaką noszę.”",[o("Przykro mi, pani.","start")]),
    RUMN, RUMN2)

dlg("dlg_magistra_ilse",
    n("start","Gnomka w okularach z grubego szkła, otoczona stosami zwojów i kawałkami kamieni z wyrytymi znakami. „Tylko niczego nie dotykaj! Te fragmenty pamiętają I Erę. I nie oddychaj na ten zwój. W ogóle oddychaj w drugą stronę.”",[
        o("[Główny wątek] Przysłał mnie król. Licze szukają piątego klucza.","brief","quest:main=academy"),
        o("[Główny wątek] Mam gwiezdną mapę Lanarów.","map","quest:main=map_return;item:lanar_star_map"),
        o("[Główny wątek] Biała Pani nie żyje. Na ścianie Twierdzy był napis o smoku.","bormfar_hint","quest:main=bormfar"),
        o("[Główny wątek] Mam Klucz Tigarusa.","key","quest:main=return_key;item:tigarus_key"),
        o("[Główny wątek] Gdzie mam szukać mapy?","map_where","quest:main=star_map"),
        o("Opowiedz o Lanarach.","lanars"),
        o("Opowiedz o Twierdzy Arthal.","arthal"),
        o("Bywaj.","end")],
      alts=[("flag:ilse_key","Ilse nie podnosi wzroku znad lanarskich zapisków o Wrotach. „Jeszcze tu jesteś? Wrota same się nie zamkną. …Albo otworzą. Idź już.”"),
            ("flag:map_read","„Skrzydlata Twierdza! Gdybym tylko miała dwadzieścia lat mniej i dwa łokcie więcej wzrostu…” Ilse wzdycha. „{g:Wróciłeś|Wróciłaś} z czymś?”")]),
    n("brief","Ilse zdejmuje okulary i przeciera je rąbkiem szaty. „Więc to prawda… W Gravefell. Lanarowie dostali klucz od Tigarusa i zaginęli z nim pod koniec I Ery. Ich miasta leżą pod piaskami Barin-Amal. Pod Martwymi Kotlinami jest jedno z nich – piaskuny krążą tam od stuleci, a to znak, że magia wciąż żyje. Lanarowie zapisywali ważne miejsca na gwiezdnych mapach – układach Wymiarów. Przynieś mi taką mapę.”",[
        o("Ruszam do Martwych Kotlin.","end",None,"flag:ilse_briefed;discover:martwe_kotliny;discover:ashdath"),o("Jak przetrwać na pustyni?","desert")]),
    n("map_where","„Pod Martwymi Kotlinami, w zasypanym mieście. Szukaj kamiennych płyt z wyrytymi gwiazdami – Lanarowie trzymali je w najgłębszych salach, z dala od piasku.” Stuka palcem w mapę. „I weź wodę. Dużo wody.”",[o("Dobrze.","start")]),
    n("desert","„Woda. Dużo wody. Pustynne Elfy z Ashdath sprzedają bukłaki i chusty. W porze Tigarusa nawet nie myśl o wyprawie bez nich. A na piaskuny – woda też działa. Rozmiękają jak babka z piasku.”",[o("Dzięki.","brief")]),
    n("map","Ilse rozkłada kamienną płytę na stole. Jej palce drżą. „Słońce – Wymiar Ognia… a obok płonące oko Tigarusa wyryte nad Orlimi Górami. Strzelisty Wierch. Skrzydlata Twierdza! Zakon Tchnienia Orillana… Lanarowie zanieśli klucz do ostatniego bastionu.” Milknie. „Wejście ma być pod zachodnią ścianą Wierchu, przez Korytarz Bogów. Ale uważaj – morgrasy mówią, że pod Orlimi Górami mieszka Biała Pani.”",[
        o("Kim jest Biała Pani?","whitelady")]),
    n("whitelady","„Lanarka, która zdradziła swój lud dla Kainera. Wycięto jej trzecie oko – Kainer dał jej dziesiątki nowych.” Ilse wzdryga się. „Jeśli przetrwała… to ona będzie szukać klucza tak samo jak licze. Albo już go pilnuje.”",[
        o("Wyruszam do Skrzydlatej Twierdzy.","end",None,"take:lanar_star_map;flag:map_read;flag:know_fortress;discover:skrzydlata_twierdza;discover:korytarz_bogow;xp:200")]),
    n("bormfar_hint","„Smok? Ostatni smok?” Ilse siada ciężko na stosie ksiąg, nie zważając na kurz. „W Aethren pije Bormfar Szalony – jedyny człowiek, który przeżył spotkanie ze smokiem. W Wichrowych Grzbietach. Jeśli ktoś wie, gdzie jest leże, to on.” Patrzy na kryształ na twojej szyi. „A to… Oko Lanara. Lanarowie rozmawiali ze smokami przez trzecie oko. Może ty też zdołasz.”",[o("Idę do Aethren.","end",None,"discover:aethren")]),
    n("key","Ilse długo nie może wydobyć głosu. „Piąty Klucz…” Wyciąga rękę, ale nie dotyka. Wreszcie wyjmuje z szuflady zwój. „Lanarskie zapiski o Wrotach Wymiarów. Bogowie zbudowali je, by opuścić świat. Klucz to fragment mocy Kirgona – osadzony w pieczęci Wrót mógłby je zamknąć. Na jakiś czas. Albo…” Urywa. „Albo możesz zatrzymać go dla królów. Z pięcioma kluczami Twierdzę Arthal da się otworzyć. Nie wiem, co jest gorsze.”",[
        o("Ruszam do Wrót Wymiarów.","end",None,"flag:ilse_key;flag:know_gates;discover:wrota_wymiarow;discover:rubieze_umarlych;give:wrota_seal;xp:300")]),
    n("lanars","„Niebieskawa, gadzia skóra i trzecie oko pośrodku czoła – widzieli przepływy energii i rozmawiali ze smokami. Władali wszystkimi pięcioma żywiołami naraz, jako jedyni w dziejach. Ich smoczy jeźdźcy powstrzymali armie Kainera w Wojnie Smoków – i zginęli co do jednego.” Poprawia okulary. „Prawie wszystkie zaklęcia, których uczą dziś świątynie, to ich formuły. Kapłani nie lubią, gdy się o tym mówi.”",[o("Fascynujące.","start")]),
    n("arthal","„Siedziba Kirgona, serce mechanizmu świata. Pogrzebana pod skałami i piaskiem – podobno pod Barin-Amal. Pięć kluczy, po jednym dla każdego boga. Cztery noszą dziś królowie jako insygnia. Piąty… no właśnie.”",[o("Rozumiem.","start")]))

dlg("dlg_bormfar",
    n("start","Brodaty mężczyzna z blizną przez pół twarzy siedzi nad pustym kuflem. Wokół niego wolne ławy – nikt nie chce siedzieć obok szaleńca. „Kolejny, który chce słuchać o smoku? Opowieść kosztuje kufel. Najlepiej Błękitnika.”",[
        o("[Główny wątek] Postawię ci Błękitnik. Gdzie jest leże?","story","quest:main=bormfar;item:blekitnik","take:blekitnik:1"),
        o("[Główny wątek] Nie mam Błękitnika. Weź 60 talorów.","story","quest:main=bormfar;gold>=60","gold:-60"),
        o("[Główny wątek] [Ogłada] Nie {g:przyszedłem|przyszłam} słuchać bajek. Ktoś musi go odnaleźć, zanim zrobią to licze.","story_free","quest:main=bormfar;oglada>=8;!gold>=60;!item:blekitnik"),
        o("Skąd ta blizna?","scar"),
        o("Opowiedz o Łowcach Smoków.","hunters"),
        o("Nie dziś.","end")],
      alts=[("flag:bormfar_told","Bormfar unosi kufel na twój widok. „Żyjesz! {g:Widziałeś|Widziałaś} go? …Nie mów. Lepiej nie mów. Napij się ze mną.”")]),
    n("scar","„Lód. Nie pazur, nie ząb – lód.” Dotyka blizny. „Smok nawet na mnie nie spojrzał, gdy spadałem ze ściany. Szukał czegoś innego. Tylko ja wiem, że nie zginąłem dlatego, że byłem nieważny.”",[o("Rozumiem.","start")]),
    n("story_free","Bormfar mruży oczy, długo ci się przygląda. „Licze, mówisz… No dobrze. Za darmo, bo masz w oczach to samo, co ja kiedyś.”",[o("Mów.","story")]),
    n("story","Bormfar pije i patrzy w ogień. „Wichrowe Grzbiety. Trzy doliny na południe od Aethren, tam gdzie wiatr wyje jak potępieniec. Jaskinia w lodzie. Widziałem go – niebieski jak błyskawica, wielki jak katedra Pansusa. Nie zaatakował mnie. Patrzył. Jakby… szukał czegoś na moim czole.” Śmieje się gorzko. „Wszyscy mówią, że zwariowałem. Ale żyję.”",[
        o("Na czole… trzeciego oka. Dziękuję, Bormfar.","end",None,"flag:bormfar_told;flag:know_lair;discover:wichrowe_grzbiety;give:bormfar_journal")]),
    n("hunters","„To nie zakon z pieśni. Banda szaleńców, którzy zbierają smocze kości i łuski w Dolinie Kości i Smoczych Lasach. Nikt w znanej historii nie zabił smoka. Nikt.” Uderza kuflem w stół. „I dobrze.”",[o("Rozumiem.","start")]))

dlg("dlg_dragon",
    n("start","Smok podnosi łeb. Łuski trzeszczą od wyładowań, a powietrze pachnie burzą. Ogromne oczy skupiają się na tobie – a potem na twoim czole.",[
        o("[Oko Lanara] Dotknij kryształu i przemów myślą.","speak","has:lanar_eye"),
        o("Wyciągnij broń.","fight"),o("Wycofaj się powoli.","end")]),
    n("speak","Kryształ rozgrzewa się. W twojej głowie rozbrzmiewa głos jak grom w oddali:\n„TRZY ERY CZEKAŁEM NA KOGOŚ Z OKIEM. LANAROWIE ODESZLI. SMOKI ODESZŁY. ZOSTAŁEM TYLKO JA – I TO, CO MI POWIERZYLI.”\nSpod jego skrzydła wysuwa się metal rozżarzony do czerwoności.",[
        o("Przysięgam, że klucz nie trafi do Kainera.","gift"),
        o("Dlaczego Lanarowie oddali go tobie?","why")]),
    n("why","„BO SMOKI NIE UMIERAJĄ ZE STAROŚCI. UMIERAJĄ Z SAMOTNOŚCI.” Coś jak westchnienie przechodzi przez jaskinię. „MIAŁEM CZEKAĆ. CZEKAŁEM.”",[o("Przysięgam, że klucz nie trafi do Kainera.","gift")]),
    n("gift","„PRZYSIĘGI ŚMIERTELNYCH SĄ KRÓTKIE JAK ICH ŻYCIE. ALE TWOJE OKO NIE KŁAMIE.” Smok kładzie klucz przed tobą. „ZAMKNIJ WROTA ALBO OTWÓRZ SERCE ŚWIATA. WYBÓR NALEŻY DO ŻYWYCH.”\nPotem rozpościera skrzydła i odlatuje przez szczelinę w lodzie, w burzę.",[
        o("[Weź Klucz Tigarusa]","end",None,"give:tigarus_key;flag:dragon_peace;despawn:blue_dragon;xp:1500;journal:Ostatni smok powierzył mi Klucz Tigarusa i odleciał w burzę.")]),
    n("fight","Smok wydaje grzmiący ryk. Z jego paszczy sypią się iskry – nie odda tego, czego strzeże.",[o("Do walki!","end",None,"provoke:blue_dragon")]))

dlg("dlg_gates",
    n("start","Wrota Wymiarów wznoszą się nad tobą – kamień, którego nie da się objąć wzrokiem. Za nimi pulsuje czarna pustka Wymiaru Umarłych. Klucz Tigarusa w twojej dłoni płonie żarem Słońca.",[
        o("Osadź Klucz w Pieczęci Wrót i zamknij przejście.","seal","item:tigarus_key;item:wrota_seal"),
        o("Zachowaj Klucz. Zaniosę go czterem królom – razem otworzymy Twierdzę Arthal.","keep","item:tigarus_key"),
        o("Usłysz szept zza Wrót…","dark","item:tigarus_key"),o("Jeszcze nie teraz.","end")]),
    n("seal","Wkładasz klucz w pieczęć. Ogień Tigarusa rozlewa się po kamieniu jak złota lawa. Wrota drżą – i z hukiem, który słychać aż w Durvanie, zatrzaskują się.",[o("[Zakończ]","end",None,"take:tigarus_key;flag:ending_chosen;endgame:seal")]),
    n("keep","Odwracasz się od Wrót. Pustka za nimi szepcze twoje imię, ale klucz pozostaje w twojej dłoni. Cztery klucze królów. Piąty u ciebie.",[o("[Zakończ]","end",None,"flag:ending_chosen;endgame:keep")]),
    n("dark","„Oddaj go mnie” – głos jest zimny jak lód Orillana i łagodny jak sen. „Uwolnię cię od starości. Od strachu. Od Ostatniej Podróży. Wiem, kogo {g:straciłeś|straciłaś}. Mogę ci ich oddać.”",[o("[Oddaj klucz Kainerowi]","end",None,"take:tigarus_key;flag:ending_chosen;endgame:dark"),o("Nie!","start")],
      alts=[("var:kainer_debt>=3","„Znam cię” – głos jest zimny jak lód Orillana i czuły jak wspomnienie. „{g:Klękałeś|Klękałaś} przy moich ołtarzach. Twoja krew wciąż pachnie moim kamieniem.” Coś jakby uśmiech przechodzi przez pustkę. „Nie musisz udawać przed nimi, że jesteś ich. Oddaj klucz – i dokończ to, co {g:zacząłeś|zaczęłaś}.”")]))

dlg("dlg_archivist_thoren",
    n("start","Krasnolud w okularach z mosiądzu, z palcami poplamionymi atramentem. „Hadrik… nie dotarł?” Jego głos łamie się, gdy słyszy twoją opowieść. Długo milczy. „Zapiski z Gravefell wskazują, że licze szukają klucza w ruinach Lanarów. Akademia w Elonhall ma resztę wiedzy.”",[
        o("Co dokładnie znaleźliście w Gravefell?","gravefell"),
        o("Hadrik dotrzymał słowa do końca.","hadrik"),
        RUM, o("Bywaj.","end")],
      alts=[("flag:capital_done","Thoren poprawia okulary. „Słyszałem, że list dotarł do króla. Dziękuję. Hadrik… byłby rad.”")]),
    n("gravefell","„Kamienne tablice, przetłumaczone na pół. Licze nie niszczą archiwów – czytają je. To mnie przeraża najbardziej.” Pociera skronie. „Szukają czegoś starszego niż korony. Czegoś, co Lanarowie ukryli przed własnym bogiem.”",[o("Rozumiem.","start")]),
    n("hadrik","Thoren zdejmuje okulary i długo je czyści. „Był uparty jak skała. Zawsze mówiłem, że to go zabije.” Głos mu drży. „Szkoda, że miałem rację.”",[o("Przykro mi.","start",None,"rep:galithia:1")]),
    RUMN, RUMN2)

# ================================================================ zadania poboczne – postacie
dlg("dlg_soltys_przylesie",
    n("start","Wójt Bogumił, brzuchaty i spocony, macha do ciebie zza płotu. „Witaj w Przylesiu! Mam nadzieję, że {g:przyszedłeś|przyszłaś} w pokoju, bo kłopotów mamy aż nadto.”",[
        o("Jakie kłopoty?","torfun","!queststarted:sq_torfun"),
        o("[Torfuny] {g:Zabiłem|Zabiłam} je.","done","quest:sq_torfun=report"),
        o("[Torfuny] Jak je najlepiej znaleźć?","hint","quest:sq_torfun=hunt"),
        o("Jak się żyje w Przylesiu?","village"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_torfun","„O, nasz {g:obrońca|obrończyni}! Bagniarze piją za twoje zdrowie co wieczór – a raczej za darmo, na mój koszt.” Wójt się krzywi. „Czym mogę służyć?”")]),
    n("torfun","„Torfuny. W Hebanowych Moczarach zginęło trzech bagniarzy w tym miesiącu. Stoją w bagnie jak pnie oblepione mchem i czekają, aż ktoś podejdzie.” Ociera czoło. „Ubij trzy, a zapłacę z kasy wsi – sto dwadzieścia talorów.”",[
        o("Zajmę się tym.","end",None,"quest:sq_torfun"),
        o("[Ogłada] Sto dwadzieścia za trzy potwory? Trzech bagniarzy już zginęło.","haggle","oglada>=6;!flag:torfun_haggle"),
        o("Nie teraz.","start")]),
    n("haggle","Wójt wierci się na ławie. „No… no dobrze. Dołożę czterdzieści z własnej kieszeni. Ale ani słowa żonie.”",[o("Umowa stoi.","end",None,"quest:sq_torfun;flag:torfun_haggle")]),
    n("hint","„Olek Torfiarz wie najlepiej – siedzi w moczarach od świtu. Mówi, żeby podchodzić cicho albo palić. Ja tam się nie znam, ja liczę worki.”",[o("Dzięki.","start")]),
    n("done","„Bogowie, dzięki ci! Bagniarze wrócą do pracy, a torf znów pojedzie do miasta.”",[
        o("Proszę bardzo.","end",None,"complete:sq_torfun"),
        o("A obiecane czterdzieści talorów?","bonus","flag:torfun_haggle")]),
    n("bonus","Wójt wzdycha jak człowiek, któremu wyrywają ząb, i odlicza monety. „Słowo to słowo.”",[o("Dziękuję.","end",None,"complete:sq_torfun;gold:40;unflag:torfun_haggle")]),
    n("village","„Torf, drewno, trochę zboża. Kupcy przyjeżdżają po torf aż z Kaldornu.” Wzdycha. „A teraz jeszcze uchodźcy ze wschodu. Ludzie dobrzy, ale gęby trzeba wykarmić.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_bagniarz_olek",
    n("start","Mężczyzna po pas w błocie, z łopatą do torfu. „Uważaj, gdzie stawiasz stopy. Torfun ma kilkanaście oczu i widzi każdy ruch. Najlepiej podejść cicho – albo spalić go ogniem, bo mokre korzenie i tak się palą.”",[
        o("Jak wygląda torfun?","looks"),
        o("Jak się pracuje w moczarach?","work"),
        RUM, o("Dzięki.","end")],
      alts=[("questdone:sq_torfun","Olek uśmiecha się szeroko, pokazując brak dwóch zębów. „To ty je {g:ubiłeś|ubiłaś}! Pierwszy raz od miesiąca kopię bez oglądania się za siebie.”")]),
    n("looks","„Jak stary pień, oblepiony mchem i rzęsą. Tylko oczy ma – małe, czarne, pełno ich. Jak je zobaczysz, to już za późno, bo one widzą ciebie od dawna.”",[o("Brr.","start")]),
    n("work","„Mokro, zimno, plecy bolą. Ale torf się dobrze sprzedaje, a pan wójt płaci uczciwie. Prawie.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_beekeeper_pim",
    n("start","Gnom w pszczelarskim kapeluszu z siatką, opędzający się od roju jak od natrętnych krewnych. „Błękitnik, miód, wosk! A może… {g:przyszedłeś|przyszłaś} pomóc?”",[
        o("W czym pomóc?","q","!queststarted:sq_honey"),
        o("[Miód] Mam płatki modrzenicy.","done","quest:sq_honey;item:modrzenica_petals>=6","take:modrzenica_petals:6"),
        o("[Miód] Gdzie dokładnie rośnie modrzenica?","where","quest:sq_honey;!item:modrzenica_petals>=6"),
        o("Co to jest Błękitnik?","mead"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_honey","„Ule pełne, pszczoły szczęśliwe, ja tłusty!” Pim klepie się po brzuszku. „Dla przyjaciela pszczół zawsze znajdzie się kropelka.”")]),
    n("q","„Pszczoły padają tej wiosny, a bez nektaru modrzenicy nie będzie Błękitnika. Potrzebuję sześciu płatków z Modrych Wzgórz – zrobię z nich pyłek do nowych uli. Kwitnie wiosną i wczesnym latem.”",[o("Przyniosę.","end",None,"quest:sq_honey"),o("Nie teraz.","start")]),
    n("where","„Na Modrych Wzgórzach, na stokach od słońca. Niebieskie kwiatki, małe jak paznokieć. Pszczoły za nimi szaleją – idź za pszczołami!” Zamyśla się. „Tylko nie za tymi, które żądlą.”",[o("Dzięki.","start")]),
    n("mead","„Miód pitny z nektaru modrzenicy! Błękitny jak niebo o świcie i dwa razy mocniejszy. Bormfar Szalony w Aethren pije tylko to – powiada, że przypomina mu smoka.” Chichocze. „Nikt nie wie, co to znaczy.”",[o("Ciekawe.","start")]),
    n("done","„Cudowne! Pszczoły będą zachwycone.” Pim przytula koszyk z płatkami jak niemowlę. „Masz – trzy butelki najlepszego Błękitnika i moja receptura na Esencję Nocy.”",[o("Dziękuję.","end",None,"complete:sq_honey")]),
    RUMN, RUMN2)

dlg("dlg_druid_fenwick",
    n("start","Gnom z brodą zielonkawą od mchu, z kosturem obrośniętym porostami. „Słyszysz? Ziemia tu oddycha. Nie przekraczaj menhirów, jeśli nie chcesz zostać kamieniem.”",[
        o("Co się dzieje za menhirami?","q","!queststarted:sq_menhir"),
        o("[Menhir] Mam odłamek menhiru.","done","quest:sq_menhir;item:menhir_shard","take:menhir_shard:1"),
        o("[Menhir] Jak pokonać Skamielca?","stone","quest:sq_menhir;!item:menhir_shard"),
        o("Opowiedz o druidach.","druids"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_menhir","Fenwick uśmiecha się, a mech w jego brodzie jakby zazielenił się mocniej. „Ziemia cię pamięta. To dobra pamięć.”")]),
    n("q","„Drwal z Grassdren, Wojsław, przekroczył linię menhirów i nie wrócił. Teraz jest Skamielcem – największym, jakiego widziałem. Zabrał ze sobą odłamek świętego kamienia z kręgu. Bez niego magia w Ostępach rozlewa się dalej. Znajdź go w jaskini pod menhirem i odzyskaj odłamek.”",[o("Odzyskam go.","end",None,"quest:sq_menhir"),o("Nie teraz.","start")]),
    n("stone","„Skała nie czuje bólu, ale pęka. Młot i obuch zrobią więcej niż ostrze. I nie stój w miejscu – Skamielec jest wolny, ale jak cię złapie, to już nie puści.”",[o("Dzięki.","start")]),
    n("done","Fenwick przyciska odłamek do piersi i zamyka oczy. Przez chwilę coś drży pod twoimi stopami. „Ziemia już się uspokaja. Wojsław… niech mu Pansus da spokój.” Otwiera oczy. „Nauczę cię czegoś – i weź tę księgę.”",[o("Dziękuję.","end",None,"complete:sq_menhir")]),
    n("druids","„Czcimy Pansusa nie w świątyniach, lecz żyjąc z ziemią. Nikt nie powinien górować nad przyrodą – tylko w niej współistnieć. A tych, którzy zdradzą ziemię, czeka los Pokutnika.”",[o("Kim był Pokutnik?","penitent"),o("Rozumiem.","start")]),
    n("penitent","„Druid, który sprzedał tajemnice kręgu kapłanom w Kaldornie. Ziemia przyjęła go do siebie. Dosłownie.” Fenwick wskazuje na pochylony głaz przy ścieżce. „Kłaniaj mu się, przechodząc. Na wszelki wypadek.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_matron_aelira",
    n("start","Wysoka elfka z łukiem przez plecy przygląda ci się bez mrugnięcia. „Zielona Grań wita gości, którzy szanują las.”",[
        o("Czy las potrzebuje pomocy?","q","!queststarted:sq_lisciopior;!killed:lisciopior"),
        o("Czy las potrzebuje pomocy?","refuse","!queststarted:sq_lisciopior;killed:lisciopior"),
        o("[Kłusownicy] Kłusownicy nie żyją.","done","quest:sq_lisciopior=report"),
        o("Czym są liściopióry?","bird"),
        RUM, o("Bywaj.","end")],
      alts=[("race:elf","„Witaj, siostrzane dziecko lasu.” Matrona kłania się lekko. „Rzadko widuję tu kogoś z naszych, kto przyszedł z miasta.”"),
            ("questdone:sq_lisciopior","„Przyjacielu lasu.” Aelira kładzie dłoń na sercu. „Liściopióry znów śpiewają przy strumieniach.”")]),
    n("q","„Kłusownicy w Bezkresnej Puszczy zabijają liściopióry – święte ptaki Pansusa – dla piór. Alchemicy płacą za nie fortunę. Ich herszt rozbił obóz w głębi puszczy.” Jej głos twardnieje. „Skończ to.”",[o("Zajmę się nimi.","end",None,"quest:sq_lisciopior"),o("Nie teraz.","start")]),
    n("refuse","Elfka mruży oczy, a jej dłoń wędruje do cięciwy. „Czuję na tobie krew liściopióra. Odejdź, zanim zapomnę o gościnności.”",[o("…","end",None,"rep:ligort:-2")]),
    n("bird","„Ptaki o skrzydłach jak liście buku. Zimą zrzucają pióra, a wiosną odrastają im zielone. Pansus zesłał je, by przypominały, że wszystko wraca.” Spogląda w korony drzew. „Kto zabija liściopióra, zabija obietnicę.”",[o("Rozumiem.","start")]),
    n("done","„Las ci dziękuje.” Aelira podaje ci płaszcz w barwach mchu. „Weź go – tkały go nasze matki. W lesie nikt cię w nim nie zobaczy, jeśli nie zechcesz.”",[o("Dziękuję.","end",None,"complete:sq_lisciopior")]),
    RUMN, RUMN2)

dlg("dlg_vexra",
    n("start","Gnomka z mosiężną protezą zamiast lewej dłoni. Proteza cicho tyka. „Szybko, czas to proch. Kupujesz, sprzedajesz, czy masz coś ciekawego?”",[
        o("Szukasz czegoś?","q","!queststarted:sq_vexra"),
        o("[Iskra] Mam gruczoły i pęcherze.","done","quest:sq_vexra;item:wrzatnik_glands>=3;item:migotnik_bladder>=3","take:wrzatnik_glands:3;take:migotnik_bladder:3"),
        o("Co się stało z twoją dłonią?","hand"),
        o("Co sądzisz o Thorgarze?","council"),
        RUM, o("Bywaj.","end")],
      alts=[("prof:alchemist","Vexra mruży oczy na widok twoich poplamionych palców. „Alchemik! Wreszcie ktoś, kto nie pyta, czemu wszystko tu dymi. Mów.”")]),
    n("q","„Owszem. Pracuję nad kapsułką, która wybucha z opóźnieniem. Potrzebuję trzech gruczołów szyjnych wrzątnika i trzech pęcherzy gazowych migotnika. Bagna Ligortu albo Galithii – tam ich pełno.”",[o("Przyniosę.","end",None,"quest:sq_vexra"),o("Nie teraz.","start")]),
    n("hand","Vexra unosi protezę, a mosiężne palce zginają się z brzękiem. „Eksperyment. Udany, tylko trochę za wcześnie.” Uśmiecha się szeroko. „Ta jest lepsza. Nie poci się i nie boi ognia.”",[o("Rozumiem.","start")]),
    n("done","„Doskonałe!” Vexra wącha pęcherz z miną znawcy win. „Masz tu moje notatki i coś na drogę. I… nikomu ani słowa, zwłaszcza Thorgarowi.”",[o("Moje usta milczą.","end",None,"complete:sq_vexra")]),
    n("council","„Thorgar? Stary kret. Blokuje każdy nowy wykop, bo boi się, że coś wybuchnie.” Wzrusza ramionami. „A wybuchnie! Ale taki jest postęp.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_born",
    n("start","Potężny krasnolud w skórzanym fartuchu, z rękami czarnymi od sadzy. Pachnie żelazem i potem. „Interesy czy pogaduszki? Interesy są lepsze.”",[
        o("{g:Słyszałem|Słyszałam}, że masz kłopot.","q","!queststarted:sq_born"),
        o("[Kamień Przodków] {g:Odzyskałem|Odzyskałam} go.","done","quest:sq_born;item:born_stone","take:born_stone:1"),
        o("Jak się robi Czerwoną Stal?","steel"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_born","Born uderza pięścią w pierś na powitanie. „Przyjaciel rodu Żelazobrodych! Kuźnia jest twoja, jeśli zechcesz.”")]),
    n("q","Born pochmurnieje. „Gobliny z Bastionu Sępów napadły na karawanę mojego brata. Zabrały Kamień Przodków naszego rodu.” Zaciska szczęki. „Wiesz, co to znaczy? Jeśli go rozbiją, dusza dziada trafi prosto do Kainera.”",[o("Odzyskam go.","end",None,"quest:sq_born"),o("Nie teraz.","start")]),
    n("done","Krasnolud bierze kamień w obie dłonie i milczy długo. „Dziadku…” Potem chrząka i ociera oczy, udając, że to sadza. „Dług honorowy. Nauczę cię wytopu Czerwonej Stali – a to jest tajemnica Durvanu, więc gęba na kłódkę. I weź ten miecz.”",[o("Dziękuję, mistrzu.","end",None,"complete:sq_born")]),
    n("steel","„Ruda z Kazallachu, węgiel i… sproszkowany pancerz czerwca. Czerwce jedzą rdzawniki na najbogatszych żyłach.” Mruga. „Ale reszty ci nie powiem.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_filipus",
    n("start","Gnom w jedwabiach, pachnący perfumami tak mocno, że zagłusza siarkę. „Wino z Winnych Stopni rozwiąże każdy spór – sprawdzałem. Osobiście. Wielokrotnie.”",[
        o("Jak godzisz alchemików z górnikami?","council"),
        o("Polecisz jakieś wino?","wine"),
        RUM, o("Bywaj.","end")]),
    n("council","„Sadzam ich przy jednym stole i nalewam. Po trzecim kielichu Thorgar przestaje krzyczeć, a Vexra przestaje tykać.” Wzrusza ramionami. „Po piątym oboje śpiewają. To jest polityka, przyjacielu.”",[o("Sprytne.","start")]),
    n("wine","„Czerwone z południowych stoków na mięso. Białe z cienia na rozmowy o pieniądzach. A różowe…” Uśmiecha się. „Różowe na rozmowy, po których nikt nic nie pamięta.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("dlg_thorgar",
    n("start","Stary krasnolud pochylony nad mapą tuneli, na której każda linia ma swoją datę i podpis. „Alchemicy kiedyś wysadzą to miasto w powietrze. Pamiętaj, że cię ostrzegałem.”",[
        o("Dlaczego tak nie lubisz alchemików?","why"),
        o("Co jest w głębinach pod Kazalfell?","deep"),
        RUM, o("Bywaj.","end")]),
    n("why","„Bo strop nie wybacza. Pięćdziesiąt lat kopię i pochowałem więcej braci, niż mam palców. Każdy wybuch to pęknięcie, którego nie widać. Aż widać.”",[o("Rozumiem.","start")]),
    n("deep","„Żyły żelaza, srebra, czasem coś, co świeci samo z siebie. A najgłębiej…” Zwija mapę. „Najgłębiej są tunele, których nie wykopał żaden krasnolud. I tam nie chodzimy.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_bagniarka_wiesna",
    n("start","Kobieta w ubłoconym płaszczu, z koszykiem pełnym ziół. Ma czerwone od płaczu oczy, ale trzyma się prosto. „Zioła, maści, lekarstwa… i rady za darmo.”",[
        o("Potrzebujesz czegoś?","q","!queststarted:sq_topielica"),
        o("[Topielica] Nie żyje.","done","quest:sq_topielica=report"),
        o("[Topielica] Kiedy się pojawia?","when","quest:sq_topielica=hunt"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_topielica","Wiesna kiwa ci głową znad koszyka. „Pierwszą noc od miesięcy przespałam bez jej śmiechu. Dziękuję.”")]),
    n("q","„Przy pełni z rozlewiska wychodzi topielica. Moja siostra poszła za jej śmiechem i już nie wróciła.” Ściska koszyk tak, że trzeszczy wiklina. „Kto spojrzy jej w oczy, zapomina, kim jest. Zabij ją – przyjdź nocą, gdy księżyc będzie pełny.”",[o("Zrobię to.","end",None,"quest:sq_topielica"),o("Nie teraz.","start")]),
    n("when","„Tylko przy pełni i tylko nocą. Gdy usłyszysz śmiech nad wodą – nie patrz jej w oczy. Patrz na ręce. Ręce ma zawsze mokre, nawet w słońcu.”",[o("Zapamiętam.","start")]),
    n("done","Wiesna płacze cicho, nie ocierając łez. „Dziękuję. Siostra… teraz może odejść spokojnie.” Wciska ci w dłonie pęk ciemnych kwiatów. „Weź Noctusa – kwitnie tylko tutaj i w Płaczącym Lesie.”",[o("Przykro mi z powodu siostry.","end",None,"complete:sq_topielica")]),
    RUMN, RUMN2)

dlg("dlg_harbor_master_gunnar",
    n("start","Krasnolud o rękach pokrytych bliznami od harpunów. Patrzy na morze, jakby wypatrywał statku, który nie przypłynie. „Słonogród… byłem tam zarządcą portu. Teraz zarządzam cudzym.”",[
        o("Co się stało w Słonogrodzie?","q","!queststarted:sq_slonogrod"),
        o("[Słonogród] Doki są czyste.","done","quest:sq_slonogrod;flag:slonogrod_cleared"),
        o("Jak wyglądał Słonogród przed upadkiem?","before"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_slonogrod","Gunnar ściska ci dłoń tak, że trzeszczą kości. „Wrócę tam. Może nie jutro, ale wrócę. Dzięki tobie.”")]),
    n("q","„Upadł w trzydziestym trzecim. Umarli przyszli od strony Gravefell. W zatopionych dokach zagnieździł się plugawy troll – największy, jakiego widziałem.” Splunął do wody. „Póki on tam jest, nikt nie odzyska nawet łodzi. Zabij go.”",[o("Zabiję go.","end",None,"quest:sq_slonogrod"),o("Nie teraz.","start")]),
    n("before","„Sól, śledzie i śpiew. W porcie stało czterdzieści statków, a w karczmach nie było gdzie usiąść.” Uśmiecha się do wspomnień. „Moja żona robiła najlepszą zupę rybną na wybrzeżu. Została tam.”",[o("Przykro mi.","start")]),
    n("done","„Na brodę Ostilgara!” Gunnar uderza pięścią w barierkę. „Galithia tego nie zapomni. Ja tego nie zapomnę.”",[o("Dla Galithii.","end",None,"complete:sq_slonogrod")]),
    RUMN, RUMN2)

dlg("dlg_priest_uspienie",
    n("start","Brat Hostomił, kapłan w szarej szacie z lodowym pióropuszem na piersi. Mówi cicho, jakby bał się kogoś obudzić. „Tu, pod świątynią, śpią Uśpieni – arcykapłani zachowani w lodzie Orillana do dnia przebudzenia.”",[
        o("Coś cię trapi.","q","!queststarted:sq_uspieni"),
        o("[Uśpieni] Krypty są czyste.","done","quest:sq_uspieni=report"),
        o("Opowiedz o Kulcie Wstrzymanego Oddechu.","cult"),
        o("Czy Uśpieni naprawdę się obudzą?","wake"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_uspieni","Hostomił kłania się nisko. „Uśpieni śpią spokojnie, a my razem z nimi. Orillan pamięta twoje imię.”")]),
    n("q","„Ktoś schodzi nocą do krypt. Znaleźliśmy ślady czarnych świec i krwi.” Głos mu drży. „Kultyści Kainera chcą przebudzić Uśpionych – po swojemu. Zejdź tam i to zakończ.”",[o("Zejdę do krypt.","end",None,"quest:sq_uspieni;flag:crypt_open"),o("Nie teraz.","start")]),
    n("done","„Orillan widzi twoje czyny. Uśpieni śpią spokojnie.” Kapłan kreśli w powietrzu znak orła. „Niech lód strzeże także ciebie.”",[o("Niech śpią.","end",None,"complete:sq_uspieni")]),
    n("cult","„Wierzymy, że śmierć nie zawsze jest końcem. Ciało można zachować, aż nadejdzie czas przebudzenia. Kainer twierdzi, że śmierć należy do niego – my twierdzimy, że lód ją wstrzymuje.”",[o("Rozumiem.","start")]),
    n("wake","Hostomił długo milczy. „Wierzę, że tak. Gdy świat będzie ich potrzebował.” Spogląda w dół, ku kryptom. „Czasem w nocy słyszę, jak lód trzeszczy. Mówię sobie, że to tylko mróz.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_abbot_milczacy",
    n("start","Elf w lekkich szatach, którymi szarpie wiatr. Mówi tylko wtedy, gdy wiatr na chwilę cichnie. „Klasztor Milczącego Gromu słucha Buaana w ciszy między uderzeniami pioruna.”",[
        o("Czy mogę wam pomóc?","q","!queststarted:sq_monastery"),
        o("[Grom] {g:Przyniosłem|Przyniosłam} piasek z piaskunów.","done","quest:sq_monastery;item:piaskun_sand>=3","take:piaskun_sand:3"),
        o("Ulecz moje rany. (15 talorów)","healed","gold>=15","gold:-15;heal"),
        o("Czego uczy cisza?","silence"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_monastery","Opat słucha wiatru w szczelinach i uśmiecha się. „Słyszysz? To twoja pieśń, wędrowcze. Buaan jej nie zapomni.”")]),
    n("q","„Lanarowie zbudowali ten klasztor dla Buaana. Jego szczeliny zestrojone są z wiatrem – ale piasek z pustyni je zatyka. Piasek z ciała piaskuna jest katalizatorem ziemi i powietrza; z trzech garści oczyścimy kanały. Przynieś je.”",[o("Przyniosę.","end",None,"quest:sq_monastery"),o("Nie teraz.","start")]),
    n("healed","Opat przykłada dłoń do twojej rany i dmucha na nią lekko, jak na świecę. Ból odpływa z wiatrem. „Buaan zabiera to, co zbędne.”",[o("Dziękuję.","start")]),
    n("silence","„Że wszystko się zmienia. Gniew, strach, wiatr. Kto czeka w ciszy, widzi, jak przemijają.” Wiatr wraca, a opat milknie w pół słowa.",[o("Rozumiem.","start")]),
    n("done","„Słuchaj…” Przez klasztor przechodzi czysty, wysoki dźwięk wiatru, jak głos fletu. Mnisi przerywają pracę i zamykają oczy. „Buaan znów śpiewa. Przyjmij jego błogosławieństwo.”",[o("Dziękuję.","end",None,"complete:sq_monastery")]))

dlg("dlg_granndil_headman",
    n("start","Sołtys Tamir, ogorzały mężczyzna z siekierą za pasem. „Granndil – granica i koniec. Witaj na skraju Smoczych Lasów. Dalej są już tylko drzewa i to, co w nich mieszka.”",[
        o("Macie jakieś kłopoty?","q","!queststarted:sq_zmijorosl"),
        o("[Żmijorośl] {g:Zniszczyłem|Zniszczyłam} je.","done","quest:sq_zmijorosl=report"),
        o("Dlaczego Smocze Lasy?","forest"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_zmijorosl","„Dzieci znów chodzą po jagody!” Tamir klepie cię w ramię. „W Granndilu zawsze znajdzie się dla ciebie miska.”")]),
    n("q","„Żmijorośl rozrasta się przy ścieżkach. Wielkie białe kwiaty, kolczaste pnącza – wciągają dzieci i kozy.” Zaciska dłoń na trzonku siekiery. „Gdy kwiat czerwienieje, wiemy, że znowu się najadł. Wytęp trzy.”",[o("Zajmę się tym.","end",None,"quest:sq_zmijorosl"),o("Nie teraz.","start")]),
    n("forest","„Dziadek mówił, że kiedyś latały nad nimi smoki Tigarusa. Dziś latają tylko wrony.” Wzrusza ramionami. „Ale łuski czasem się znajduje. Łowcy Smoków płacą za nie dobrze.”",[o("Ciekawe.","start")]),
    n("done","„Dziękujemy!” Tamir podaje ci słoiki z gęstą maścią. „Weź te maści – z płatków żmijorośli, na ironię.”",[o("Proszę bardzo.","end",None,"complete:sq_zmijorosl")]),
    RUMN, RUMN2)

dlg("dlg_kasztelan_walenhall",
    n("start","Krasnolud w zbroi pokrytej solą morską. Za jego plecami w porcie tłoczą się uchodźcy. „Walenhall trzyma się, póki statki płyną. Czego chcesz?”",[
        o("{g:Słyszałem|Słyszałam} o Lesie Ostatniej Pieśni.","q","!queststarted:sq_tiara"),
        o("[Las] Serce Lasu jest oczyszczone.","done","quest:sq_tiara;flag:arenda_grove_cleansed"),
        o("Jak radzicie sobie z uchodźcami?","refugees"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_tiara","Hrodvar salutuje ci po żołniersku. „Drzewa milczą, ludzie śpią. Walenhall ma u ciebie dług.”")]),
    n("q","„Kiedyś strzegła go druidka, Arenda Szarokora. Po otwarciu Wrót drzewa zaczęły śpiewać po nocach – a ci, którzy poszli słuchać, wracali jako coś innego. W sercu lasu siedzi coś, co kiedyś było strażnikiem.” Kasztelan zaciska szczęki. „Spacz zabił las, zabije i Walenhall.”",[o("Oczyszczę las.","end",None,"quest:sq_tiara"),o("Nie teraz.","start")]),
    n("refugees","„Jak możemy. Spichlerze pustoszeją, a statków za mało. Kto ma rodzinę na zachodzie, płynie. Kto nie ma…” Rozkłada ręce. „Zostaje i kopie rowy. Przynajmniej mamy rowy.”",[o("Rozumiem.","start")]),
    n("done","„Drzewa ucichły.” Kasztelan opiera się o blanki i oddycha głęboko, jakby pierwszy raz od miesięcy. „Dziękuję ci, wędrowcze.”",[o("Dla Galithii.","end",None,"complete:sq_tiara")]),
    RUMN, RUMN2)

dlg("dlg_skadra",
    n("start","Olbrzymka o bladoniebieskiej skórze, w futrze mamuta, z warkoczami spiętymi kośćmi. Musisz zadrzeć głowę, by spojrzeć jej w oczy. „Mały człowiek w moich grodach. Odważny albo głupi.”",[
        o("{g:Przyszedłem|Przyszłam} zdobyć szacunek Drimharów.","q","!queststarted:sq_skadra"),
        o("[Pojedynek] {g:Pokonałem|Pokonałam} twojego czempiona.","done","quest:sq_skadra=report"),
        o("Opowiedz o Hrothmirze.","hrothmir"),
        o("Podobno dosiadasz mamuta.","mammoth"),
        o("Odchodzę.","end")],
      alts=[("race:drimhar","Skadra uderza się pięścią w pierś. „Krew z gór! Co cię sprowadza do grodów, {g:bracie|siostro}? Mów jak równy z równą.”"),
            ("questdone:sq_skadra","„Mały człowiek o wielkim sercu!” Skadra śmieje się tak, że drżą kości w jej warkoczach. „Siadaj przy ogniu, jesteś tu u siebie.”")]),
    n("q","„Szacunek zdobywa się siłą. Mój czempion czeka na ciebie przed grodem. Pokonaj go – albo zgiń z honorem.”",[o("Walczmy!","end",None,"quest:sq_skadra;spawn:drimhar_warrior:1"),o("Nie dziś.","start")]),
    n("mammoth","„Krwawy Kieł. Wychowałam go od małego, gdy wilki zagryzły mu matkę.” Uśmiecha się dziko. „Starszyzna mówiła, że kobieta nie poprowadzi klanu. Krwawy Kieł zdeptał ich namiot. Potem już nic nie mówili.”",[o("Rozumiem.","start")]),
    n("done","Skadra śmieje się tak, że drżą kości w jej warkoczach. „Mały człowiek o wielkim sercu! Weź to – i powiedz w swoich grodach, że Burza Północy cię szanuje.”",[o("To zaszczyt.","end",None,"complete:sq_skadra")]),
    n("hrothmir","„Duch Lodu. Wy, z południa, nazywacie go Orillanem. Bóg gór, mrozu i walki. Śmierć w bitwie zanosi duszę prosto do niego.”",[o("Rozumiem.","start")]))

dlg("dlg_ashdath_elder",
    n("start","Elfka w pustynnej chuście, z zakrzywionym ostrzem u pasa. Jej oczy są wąskie od lat patrzenia w słońce. „Strażnicy Wydm pilnują wody i honoru. Szanuj jedno i drugie, a przejdziesz przez Barin-Amal.”",[
        o("Jak przetrwać na pustyni?","desert"),
        o("Kim są Strażnicy Wydm?","guardians"),
        RUM, o("Bywaj.","end")]),
    n("desert","„W porze Tigarusa piasek zabija szybciej niż skorpion. Woda, chusta, maść na słońce. Na piaskuny – woda.” Zniża głos. „A w Martwych Kotlinach… tam nawet my nie chodzimy.”",[o("Dzięki.","start")]),
    n("guardians","„Potomkowie tych, którzy zostali, gdy Lanarowie odeszli. Pilnujemy studni i grobów. Studnie dają życie, groby – pamięć. Jedno bez drugiego nic nie znaczy.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_smuggler_ren",
    n("start","Półelf o miłym uśmiechu i czujnych oczach. Zanim się odezwie, sprawdza, kto stoi za tobą. „Szukasz czegoś, czego nie sprzedają świątynie? Dobrze {g:trafiłeś|trafiłaś}.”",[
        o("[Fałszywe Znamię] {g:Słyszałem|Słyszałam}, że… pomagasz czarownikom bez tatuażu.","mark","!flag:fake_mark"),
        o("Czym właściwie handlujesz?","goods"),
        RUM, o("Bywaj.","end")],
      alts=[("prof:smuggler","Ren mruga porozumiewawczo. „Ktoś z branży! Ceny dla przyjaciół, ale nie mów nikomu, że mam przyjaciół.”"),
            ("flag:fake_mark","Ren zerka na twoje przedramię i uśmiecha się z dumą. „Trzyma się, co? Moja najlepsza robota.”")]),
    n("goods","„Zioła, których kapłani nie lubią. Księgi, których nie ma w bibliotekach. Czasem informacje.” Wzrusza ramionami. „Wszystko, za co ktoś zapłaci, a nikt nie zapyta.”",[o("Rozumiem.","start")]),
    n("mark","„Pomagam? Ja tylko rysuję. Znak wygląda jak prawdziwy, świadkowie się mylą… o połowę rzadziej. Dwieście talorów.” Pochyla się. „Kapłani mówią, że fałszywy znak sprowadza przekleństwo. Ale kapłani dużo mówią.”",[
        o("Biorę. (200 talorów)","end","gold>=200","gold:-200;flag:fake_mark;msg:Ren tatuuje ci na przedramieniu znak żywiołu. Wygląda jak prawdziwy…;heresy:5"),o("Nie, dziękuję.","start")]),
    RUMN, RUMN2)

dlg("dlg_high_priest_pansus",
    n("start","Arcykapłan Dobromir, w szacie koloru ziemi po deszczu. „Pansus zna każde kłamstwo, bo sam je wymyślił – mówią ci, którzy go nie rozumieją. My mówimy: Pansus zna przetrwanie.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Czy to prawda, że Pansus bywał zdrajcą?","traitor"),
        o("Opowiedz o Złotej Wierzbie.","willow"),
        RUM, o("Bywaj.","end")]),
    n("traitor","„Pansus zrobił to, co musiał, by ziemia przetrwała. Czasem przetrwanie wygląda jak zdrada.” Uśmiecha się łagodnie. „Zapytaj rolnika, co myśli o ziarnie, które zakopuje w ziemi. Zdradza je czy ratuje?”",[o("Rozumiem.","start")]),
    n("willow","„Rosła tu, gdzie dziś stoi Kaldorn. Jej korzenie sięgały do serca ziemi, a liście były ze złota.” Spuszcza wzrok. „Ludzie ją ścięli. Jej złoto wciąż krąży w monetach. I podobno wciąż pamięta.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_high_priest_tigarus",
    n("start","Arcykapłanka Iriel, elfka o włosach w kolorze żaru, stoi przy wiecznym ogniu. „Płomień oczyszcza, wędrowcze. Tigarus był bogiem Lanarów i smoków – i wciąż patrzy na Mardanię.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Co łączyło Tigarusa ze smokami?","dragons"),
        o("Dlaczego ten ogień nigdy nie gaśnie?","fire"),
        RUM, o("Bywaj.","end")],
      alts=[("item:tigarus_key","Iriel zamiera w pół gestu. Ogień za jej plecami unosi się wyżej, choć nikt go nie podsycił. „Ty… niesiesz coś, co płonie jak On. Bądź ostrożny, wędrowcze. Bardzo ostrożny.”")]),
    n("dragons","„Smoki były jego dziećmi, Lanarowie – jego uczniami. Gdy jedni i drudzy zginęli w Wojnie Smoków, Tigarus zapłakał ogniem.” Patrzy w płomienie. „Mówią, że ostatni smok wciąż śpi gdzieś w burzy. Chciałabym w to wierzyć.”",[o("Może to prawda.","start")]),
    n("fire","„Bo pilnujemy go od trzech er. Każda kapłanka dokłada jedno polano o świcie i jedno o zmierzchu. Gdyby zgasł…” Uśmiecha się. „Nie zgaśnie.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_inquisitor_marek",
    n("start","Mężczyzna w szarym płaszczu z symbolami pięciu żywiołów. Ma oczy człowieka, który dawno przestał się dziwić. „Pokaż przedramię.” Patrzy długo. „…Idź.”",[
        FINE,
        o("Kogo ścigasz?","who"),
        o("Czy każdy mag bez Znamienia jest zły?","debate"),
        o("Bywaj.","end")],
      alts=[("heresy>=30","Inkwizytor nie odrywa wzroku od twojej twarzy. „Słyszałem o tobie. Ludzie widzieli rzeczy, których nie powinni widzieć.” Kładzie dłoń na rękojeści. „Daję ci jedną szansę: kapłan, pokuta, Znamię. Drugiej nie będzie.”"),
            ("flag:fake_mark","Inkwizytor patrzy na twoje przedramię dłużej, niż powinien. Bardzo długo. „…Ładny znak. Kto ci go zrobił?” Nie czeka na odpowiedź. „Idź.”"),
            ("!nolicence","Inkwizytor zerka na Znamię i kiwa głową z szacunkiem. „Kapłan. Dobrze. Idź z bogami.”")]),
    FINE_PAID,
    n("who","„Guślarzy. Fałszerzy Znamion. Wyznawców Kainera. Magia bez kultu to świętokradztwo – a magia śmierci to wyrok dla całego królestwa.”",[o("Rozumiem.","start")]),
    n("debate","Marek milczy chwilę. „Nie. Ale każdy jest niebezpieczny. Widziałem chłopca, który spalił wieś, bo nikt go nie nauczył, jak przestać.” Odwraca wzrok. „Znamię to nie kaganiec. To nauczyciel. A ja jestem od tych, którzy nie chcą się uczyć.”",[o("Rozumiem.","start")]))

dlg("dlg_thorgar_dummy", n("start","…",[o("…","end")]))
write("dialogues", DL)

# ===================== ZADANIA
Q = []
def stage(id, text, objs, next=None, onComplete=None, marker=None): return clean({"id":id,"text":text,"objectives":objs,"next":next,"onComplete":onComplete,"marker":marker})
def ob(type, target, count=1, text=None, location=None, tag=None): return clean({"type":type,"target":target,"count":count,"text":text,"location":location,"tag":tag})
def quest(id, name, desc, stages, xp=0, gold=0, rewards=None, main=False, onComplete=None, level=1, region=None):
    Q.append(clean({"id":id,"name":name,"desc":desc,"stages":stages,"xp":xp,"gold":gold,"rewards":[{"item":i,"min":m} for i,m in (rewards or [])],"main":main,"onComplete":onComplete,"level":level,"region":region}))
quest("main","Piąty Klucz","Rok 1046 III Ery. Od otwarcia Wrót Wymiarów słudzy Kainera pustoszą Galithię. Licze szukają zaginionego Klucza Tigarusa – piątego Klucza do Twierdzy Arthal.",[
  stage("courier","W karczmie leży ranny galithijski kurier. Porozmawiaj z nim.",[ob("flag","flag:got_letter",text="Porozmawiaj z rannym kurierem")],"capital"),
  stage("capital","Zanieś list władcy: królowi Ladrigalowi (Kaldorn), Falhamowi (Durvan), Eldricowi XIX (Elonhall) albo Keldarosowi (Kentrahs).",[ob("flag","flag:capital_done",text="Oddaj list jednemu z władców")],"academy"),
  stage("academy","Odszukaj Magistrę Ilse Varn w Wysokiej Akademii w Elonhall.",[ob("flag","flag:ilse_briefed",text="Porozmawiaj z Magistrą Ilse Varn (Elonhall)")],"star_map",marker="elonhall"),
  stage("star_map","Odnajdź gwiezdną mapę Lanarów w podpiaskowym mieście pod Martwymi Kotlinami (Barin-Amal).",[ob("collect","lanar_star_map",text="Zdobądź Gwiezdną mapę Lanarów")],"map_return",marker="martwe_kotliny"),
  stage("map_return","Zanieś mapę Magistrze Ilse do Elonhall.",[ob("flag","flag:map_read",text="Pokaż mapę Magistrze Ilse")],"fortress",marker="elonhall"),
  stage("fortress","Dotrzyj do Skrzydlatej Twierdzy pod Strzelistym Wierchem (przez Korytarz Bogów). Odkryj, co ukryli tam Lanarowie.",[ob("flag","flag:white_lady_dead",text="Przebij się przez lodowe hale Lanarów")],"bormfar",
        onComplete="journal:W najgłębszej hali Twierdzy wyryto: «Klucz Płonącego Oka powierzyliśmy ostatniemu z Burzowych. Niech czeka na tego, kto ma Oko.» Ostatni smok?",marker="skrzydlata_twierdza"),
  stage("bormfar","Odszukaj Bormfara Szalonego w Aethren – jedynego, który widział smoka w Wichrowych Grzbietach. (Magistra Ilse może pomóc.)",[ob("flag","flag:bormfar_told",text="Porozmawiaj z Bormfarem Szalonym (Aethren)")],"dragon",marker="aethren"),
  stage("dragon","Wejdź do leża w Wichrowych Grzbietach. Z Okiem Lanara może uda się przemówić do smoka.",[ob("collect","tigarus_key",text="Zdobądź Klucz Tigarusa")],"return_key",marker="wichrowe_grzbiety"),
  stage("return_key","Masz Klucz Tigarusa! Zanieś wieść Magistrze Ilse do Elonhall.",[ob("flag","flag:ilse_key",text="Porozmawiaj z Magistrą Ilse")],"gates",marker="elonhall"),
  stage("gates","Wyrusz na Rubieże Umarłych, do Wrót Wymiarów. Pokonaj Licza-Wodza Morvatha.",[ob("flag","flag:lich_lord_dead",text="Pokonaj Morvatha u stóp Wrót")],"choice",marker="wrota_wymiarow"),
  stage("choice","Stoisz przed Wrotami Wymiarów. Zdecyduj o losie Klucza Tigarusa (dotknij znaku przed Wrotami).",[ob("flag","flag:ending_chosen",text="Podejmij decyzję")],None,marker="wrota_wymiarow"),
],xp=3000,main=True,level=1)
quest("sq_torfun","Torfuny z Hebanowych Moczarów","Wójt Przylesia prosi o zabicie torfunów, które polują na bagniarzy.",[
  stage("hunt","Zabij 3 torfuny w Hebanowych Moczarach.",[ob("kill","torfun",3,"Zabij torfuny")],"report",marker="hebanowe_moczary"),
  stage("report","Wróć do wójta Przylesia.",[],None,marker="przylesie")],xp=200,gold=120,level=3,region="ligort")
quest("sq_honey","Nektar modrzenicy","Pszczelarz Pim z Ankandilu potrzebuje płatków modrzenicy ligortańskiej.",[
  stage("gather","Zbierz 6 płatków modrzenicy na Modrych Wzgórzach (kwitnie wiosną i latem).",[ob("collect","modrzenica_petals",6,"Płatki modrzenicy")],None,marker="modre_wzgorza")],xp=120,gold=60,rewards=[("blekitnik",3)],onComplete="recipe:night_essence",region="ligort")
quest("sq_menhir","Poza menhirami","Druid Fenwick chce odzyskać odłamek świętego menhiru.",[
  stage("get","Pokonaj Skamieniałego Drwala w jaskini pod menhirem (Kamienne Ostępy) i odzyskaj odłamek.",[ob("collect","menhir_shard",1,"Odłamek menhiru")],None,marker="kamienne_ostepy")],xp=350,gold=100,rewards=[("tome_stone_skin",1),("earth_weight",2)],onComplete="faith:3;flag:druid_friend",level=5,region="ligort")
quest("sq_lisciopior","Pióra liściopióra","Matrona Zielonej Grani chce powstrzymać kłusowników w Bezkresnej Puszczy.",[
  stage("hunt","Zabij herszta kłusowników i jego ludzi w Bezkresnej Puszczy.",[ob("kill","bandit_leader",1,"Herszt kłusowników",location="bezkresna_puszcza"),ob("kill","poacher",2,"Kłusownicy")],"report",marker="bezkresna_puszcza"),
  stage("report","Wróć do Matrony Aeliry w Zielonej Grani.",[],None,marker="zielona_gran")],xp=300,gold=80,rewards=[("elven_cloak",1)],onComplete="rep:ligort:5;faith:2",level=4,region="ligort")
quest("sq_rowni","Równi Żywiołom","Król Ladrigal chce zakończyć legendę pięciu przeklętych paladynów Erwina Żelaznorękiego.",[
  stage("hunt","Zgładź pięciu Równych Żywiołom: w Wilczych Borach, Hebanowych Moczarach, Kamiennych Ostępach, Złotej Kniei i w Jaskini Równych w Bezkresnej Puszczy.",[ob("flag","var:rowni_slain>=5",text="Zgładzeni Równi Żywiołom (5)")],"report",marker="bezkresna_puszcza"),
  stage("report","Wróć do króla Ladrigala w Kaldornie.",[],None,marker="kaldorn")],xp=1500,gold=800,rewards=[("steel_breastplate",1)],onComplete="rep:ligort:20",level=10,region="ligort")
quest("sq_vexra","Iskra i proch","Vexra Ningal z Kazalfell potrzebuje składników do nowej kapsułki.",[
  stage("gather","Zdobądź 3 gruczoły szyjne wrzątnika i 3 pęcherze gazowe migotnika.",[ob("collect","wrzatnik_glands",3,"Gruczoły wrzątnika"),ob("collect","migotnik_bladder",3,"Pęcherze migotnika")],None,marker="kazalfell")],xp=250,gold=200,rewards=[("book_capsule",1),("flash_bomb",3)],onComplete="skill:alchemy:5",level=4,region="antryian")
quest("sq_born","Kamień Przodków","Born Żelazobrody chce odzyskać Kamień Przodków swojego rodu z Bastionu Sępów.",[
  stage("get","Odzyskaj Kamień Przodków z lochów Bastionu Sępów.",[ob("collect","born_stone",1,"Kamień Przodków")],None,marker="bastion_sepow")],xp=500,gold=150,rewards=[("red_steel_sword",1)],onComplete="recipe:f_red_steel;recipe:f_red_sword;recipe:f_red_plate",level=7,region="antryian")
quest("sq_topielica","Śmiech nad rozlewiskiem","Wiesna z Wiedźmich Torfowisk chce pomścić siostrę.",[
  stage("hunt","Zabij topielicę na Wiedźmich Torfowiskach (pojawia się nocą).",[ob("kill","topielica",1,"Topielica",location="wiedzmie_torfowiska")],"report",marker="wiedzmie_torfowiska"),
  stage("report","Wróć do Wiesny.",[],None,marker="wiedzmie_torfowiska")],xp=300,gold=120,rewards=[("noctus_flower",3)],level=6,region="galithia")
quest("sq_slonogrod","Ostatni port","Gunnar, dawny zarządca portu Słonogrodu, chce, by zatopione doki zostały oczyszczone.",[
  stage("kill","Zabij plugawego trolla w zatopionych dokach Słonogrodu.",[ob("flag","flag:slonogrod_cleared",text="Oczyść doki Słonogrodu")],None,marker="slonogrod")],xp=800,gold=300,rewards=[("red_steel_shield",1)],onComplete="rep:galithia:15",level=10,region="galithia")
quest("sq_uspieni","Uśpieni","Kapłan Kultu Wstrzymanego Oddechu prosi o ochronę krypt Elonhall przed kultystami Kainera.",[
  stage("kill","Zejdź do Krypt Uśpionych pod Elonhall i pokonaj arcykapłana kultu śmierci.",[ob("kill","cult_leader",1,"Arcykapłan kultu śmierci")],"report",marker="elonhall"),
  stage("report","Wróć do brata Hostomiła.",[],None,marker="elonhall")],xp=450,gold=250,rewards=[("tome_frost_armor",1)],onComplete="faith:5;rep:antryian:10",level=6,region="antryian")
quest("sq_monastery","Milczący Grom","Opat klasztoru w Cienistej Skale potrzebuje piasku z ciał piaskunów.",[
  stage("gather","Zdobądź 3 garście piasku z ciał piaskunów (pustynia Barin-Amal).",[ob("collect","piaskun_sand",3,"Piasek z piaskuna")],None,marker="barin_amal")],xp=350,gold=120,rewards=[("symbol_buaan",1),("desert_whisper",2)],onComplete="bless;faith:3",level=5,region="antryian")
quest("sq_zmijorosl","Białe kwiaty","Sołtys Granndilu prosi o wytępienie żmijorośli przy ścieżkach.",[
  stage("kill","Zniszcz 3 żmijorośle w Smoczych Lasach.",[ob("kill","zmijorosl",3,"Żmijorośle")],"report",marker="smocze_lasy"),
  stage("report","Wróć do sołtysa Tamira.",[],None,marker="granndil")],xp=250,gold=120,rewards=[("zmijorosl_ointment",3)],level=4,region="mardania")
quest("sq_tiara","Las Ostatniej Pieśni","Kasztelan Walenhall prosi o oczyszczenie serca skażonego lasu.",[
  stage("kill","Oczyść Serce Lasu Ostatniej Pieśni – pokonaj spaczonego strażnika.",[ob("flag","flag:arenda_grove_cleansed",text="Oczyść Serce Lasu")],None,marker="las_ostatniej_piesni")],xp=900,gold=400,onComplete="rep:galithia:10",level=11,region="galithia")
quest("sq_skadra","Burza Północy","Skadra, wodzowa Drimharów, wystawia cię na próbę.",[
  stage("duel","Pokonaj czempiona Drimharów przed grodem.",[ob("kill","drimhar_warrior",1,"Czempion Drimharów",location="grody_drimharow")],"report",marker="grody_drimharow"),
  stage("report","Wróć do Skadry.",[],None,marker="grody_drimharow")],xp=500,gold=50,rewards=[("fur_cloak",1),("mammoth_fur",2),("drimhar_furs",1)],onComplete="rep:galithia:5",level=8,region="galithia")
write("quests", Q)
