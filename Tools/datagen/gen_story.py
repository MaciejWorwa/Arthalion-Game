from common import write, clean
DL = []
def o(text, next="end", cond=None, act=None, once=False): return clean({"text":text,"next":next,"cond":cond,"act":act,"once":once})
def n(id, text, opts, act=None, speaker=None): return clean({"id":id,"text":text,"options":opts,"act":act,"speaker":speaker})
def dlg(id, *nodes, start="start"): DL.append({"id":id,"start":start,"nodes":list(nodes)})

RUM = o("Co słychać w okolicy?","rumor")
RUMN = n("rumor","{rumor}",[o("A coś jeszcze?","rumor"),o("Dzięki.","start")])
ABOUT = n("about","{locdesc}",[o("Rozumiem.","start")])
FINE = o("[Grzywna] Chcę zapłacić grzywnę i oczyścić swoje imię.","end","wanted","payfine")
# ===================== role ogólne
dlg("role_villager", n("start","{greeting}",[RUM,o("Opowiedz o tym miejscu.","about"),o("Bywaj.","end")]), RUMN, ABOUT)
dlg("role_refugee", n("start","Uciekamy ze wschodu… Umarli idą przez Galithię. Masz może coś do jedzenia?",[o("Weź rację podróżną.","thanks","item:ration","take:ration:1;faith:1;rep:galithia:1;xp:5"),o("Skąd uciekasz?","story"),o("Przykro mi.","end")]),
    n("thanks","Niech Vinri ci to wynagrodzi, dobry człowieku.",[o("Trzymaj się.","end")]),
    n("story","Z okolic Słonogrodu. Port upadł w trzydziestym trzecim, od tamtej pory żyliśmy w Lipowym Gaju. Ale noce robią się coraz dłuższe, a palisada niewiele daje na to, co wychodzi z Rubieży.",[o("A Wrota Wymiarów?","gates"),o("Rozumiem.","end")]),
    n("gates","Nikt, kto tam poszedł, nie wrócił. Mówią, że od czterdziestu lat stoją otworem, odkąd w osiemdziesiątym dziewiątym pojawiły się pierwsze stwory.",[o("Dziękuję.","end")]))
dlg("role_innkeeper", n("start","{greeting} Czego ci trzeba?",[o("Pokój na noc i ciepła strawa. (10 koron)","end","gold>=10","inn:10"),RUM,o("Opowiedz o tej okolicy.","about"),o("Bywaj.","end")]),RUMN,ABOUT)
dlg("role_smith", n("start","{greeting} Potrzebujesz ostrza czy pancerza?",[o("Czy mogę skorzystać z twojej kuźni?","forge"),RUM,o("Bywaj.","end")]),
    n("forge","Kowadło stoi przy palenisku. Masz materiały – kuj. Tylko nie spal mi warsztatu.",[o("[Kuźnia] Do roboty.","end",None,"screen:forge"),o("Może później.","start")]),RUMN)
dlg("role_merchant", n("start","{greeting} Najlepsze towary w okolicy!",[RUM,o("Bywaj.","end")]),RUMN)
dlg("role_alchemist", n("start","{greeting} Uważaj, co dotykasz – połowa tych fiolek wybucha.",[o("Mogę skorzystać z twojego stołu alchemicznego?","table"),o("Skąd brać składniki?","ingredients"),RUM,o("Bywaj.","end")]),
    n("table","Proszę bardzo. Tylko sprzątnij po sobie.",[o("[Alchemia] Do pracy.","end",None,"alchemy"),o("Później.","start")]),
    n("ingredients","Zioła rosną w dziczy – mlecznik i zimnica prawie wszędzie, szarzyca w chłodnych dolinach, a złamaniec tylko tam, gdzie ziemia napiła się krwi. Części zwierząt bierz z upolowanych bestii. A jeśli połączysz składniki, których receptury nie znasz… cóż, czasem coś z tego wychodzi.",[o("Dzięki.","start")]),RUMN)
dlg("role_herbalist", n("start","{greeting} Zioła, maści, napary – czego szukasz?",[o("Czego unikać w dziczy?","danger"),RUM,o("Bywaj.","end")]),
    n("danger","Złudokwiatu nie wąchaj, bo zobaczysz rzeczy, których nie ma. Zastojnicy nie depcz, bo zarodniki są ciężkie jak ołów i wpychają się w płuca. A liściopióra nie zabijaj – Pansus nie wybacza.",[o("Zapamiętam.","start")]),RUMN)
dlg("role_guard", n("start","{greeting} Trzymaj broń w pochwie, a nie będzie kłopotów.",[FINE,o("Jakie są tu prawa?","laws"),RUM,o("Bywaj.","end")]),
    n("laws","Magię wolno publicznie rzucać tylko kapłanom ze Znamieniem. Widzę czarownika bez tatuażu – wołam straż świątynną. Kradniesz – idziesz do lochu. Zabijasz – wisisz.",[o("Rozumiem.","start")]),RUMN)
dlg("role_priest", n("start","Niech {npcgod} ma cię w opiece. W czym mogę pomóc, wędrowcze?",[
      o("Ulecz moje rany. (15 koron)","healed","gold>=15","gold:-15;heal"),
      o("Oczyść mnie z Piętna żywiołów. (30 koron)","cleansed","gold>=30","gold:-30;cure"),
      o("Chcę obrać {npcgod} za swojego patrona.","patron","nogod"),
      o("Chcę przejść Próbę Żywiołu i przyjąć Znamię.","initiation","nolicence"),
      o("Naucz mnie inkantacji twojego boga.","end","npclicence","train"),
      o("Wyznaję winy – oskarżają mnie o herezję. (Pokuta: 50 koron)","penance","heresy>=20;gold>=50","gold:-50;heresy:-40"),
      o("Opowiedz o swoim bogu.","lore"),o("Bywaj.","end")]),
    n("healed","Rany się zasklepiają. Idź w pokoju.",[o("Dziękuję.","start")]),
    n("penance","Kapłan kreśli nad tobą znak żywiołu. „Bogowie widzą skruchę. Ludzie zapomną szybciej, niż myślisz – o ile nie dasz im nowego powodu.”",[o("Dziękuję.","start")]),
    n("cleansed","Pozwól, że zmyję z ciebie żywioł… Ciało pamięta, ale już nie płonie. Pamiętaj: magia zawsze ma swoją cenę.",[o("Dziękuję.","start")]),
    n("patron","Uklęknij. Od dziś twoja dusza będzie zmierzać ku domenie {npcgod} – o ile wiara będzie silna. Módl się przy ołtarzach, a gdy przyjdzie Ostatnia Podróż, światło twojego boga będzie bliżej.",[o("Przysięgam.","start",None,"setgod:@npc;faith:15")]),
    n("lore","{npcgoddesc}",[o("Rozumiem.","start")]),
    n("initiation","Próba Żywiołu jest bolesna: ogień, woda, ziemia albo mróz sprawdzą, czy twoje ciało i dusza zniosą dotyk boga. Potem przysięga i Znamię na lewym przedramieniu. Od tej chwili wolno ci czarować – ale tylko mocą {npcgod}. Inne żywioły staną się dla ciebie zakazane. Kult przyjmuje ofiarę w wysokości stu koron i wymaga doświadczenia (poziom 3).",[
      o("Jestem gotów. (100 koron)","initiated","level>=3;gold>=100;heresy<40","gold:-100;initiate:@npc"),
      o("Jeszcze nie teraz.","start")]),
    n("initiated","Wstań, kapłanie. Twoje Znamię jeszcze krwawi, ale już nikt nie nazwie cię heretykiem – dopóki władasz tylko naszym żywiołem.",[o("Dziękuję.","start")]),RUMN)
dlg("role_stablemaster", n("start","{greeting} Konie, obrok, siodła – wszystko u mnie.",[o("Ile za konia?","price"),o("Bywaj.","end")]),
    n("price","Dobry wierzchowiec to sto pięćdziesiąt koron, z siodłem. Konno pojedziesz dwa razy szybciej niż na piechotę. Pamiętaj tylko o obroku – zimą i na pustyni koń nie znajdzie trawy.",[o("Rozumiem.","start")]))
dlg("role_captain", n("start","{greeting} Statki płyną do każdego większego portu – Durvan, Atelborn, Amalren, Graven. Rejs opłacasz, wybierając trasę na mapie świata.",[o("A pora burz?","storms"),RUM,o("Bywaj.","end")]),
    n("storms","W porze Buaana lepiej siedzieć w porcie. Sztormy zatapiają co trzeci statek… no, może co dziesiąty. Ale spóźnienia murowane.",[o("Dzięki.","start")]),RUMN)
dlg("role_trainer", n("start","{greeting} Uczę tych, którzy płacą. Pięćdziesiąt koron za lekcję.",[
      o("Trening walki wręcz. (50 koron)","done","gold>=50","gold:-50;skill:melee:4;time:120"),
      o("Trening strzelectwa. (50 koron)","done","gold>=50","gold:-50;skill:ranged:4;time:120"),
      o("Nauka przetrwania. (50 koron)","done","gold>=50","gold:-50;skill:survival:4;time:120"),
      o("Lekcja handlu i targowania. (50 koron)","done","gold>=50","gold:-50;skill:trade:4;time:120"),
      o("Nauka skradania. (50 koron)","done","gold>=50","gold:-50;skill:stealth:4;time:120"),
      o("Bywaj.","end")]), n("done","Dobrze. Wróć, gdy będziesz chciał więcej.",[o("Dziękuję.","start")]))
dlg("role_noble", n("start","{greeting}",[RUM,o("Bywaj.","end")]),RUMN)
dlg("role_hunter", n("start","{greeting} Tropię zwierzynę, czasem coś gorszego.",[RUM,o("Bywaj.","end")]),RUMN)
dlg("role_druid", n("start","Ziemia słyszy twoje kroki, wędrowcze.",[RUM,o("Bywaj.","end")]),RUMN)
dlg("role_king", n("start","Czego chcesz od korony?",[RUM,o("Wybacz, panie.","end")]),RUMN)
dlg("role_bandit", n("start","Czego?",[o("Niczego.","end")]))
for r in ["miner","fisher"]: dlg("role_"+r, n("start","{greeting}",[RUM,o("Bywaj.","end")]),RUMN)

# ===================== główny wątek – postacie
dlg("dlg_courier",
    n("start","Krasnolud leży na ławie przy ogniu. Bandaż na jego boku jest czarny od krwi, a skóra wokół rany szara jak popiół.\n„Ty… nie wyglądasz na kogoś z Rady… ale nie mam już czasu wybierać.”",[o("Kim jesteś? Co ci się stało?","who"),o("Mogę jakoś pomóc?","help")]),
    n("who","„Hadrik. Kurier archiwisty Thorena z Durvanu. Ostrze nieumarłego… one nie goją się jak zwykłe rany.” Kaszle. „Licze… szukają piątego klucza. Klucza Lanarów. Znaleźliśmy ich zapiski w Gravefell.”",[o("Piąty klucz? Do Twierdzy Arthal?","key")]),
    n("help","„Nie mnie. Weź list.” Wciska ci w dłoń zakrwawiony pergamin z pieczęcią Durvanu.",[o("Co mam z nim zrobić?","key")]),
    n("key","„Cztery klucze mają królowie. Piąty zaginął z Lanarami. Jeśli słudzy Kainera go znajdą… «Gdy bóg śmierci znów postawi stopę na ziemi, serce świata zostanie otwarte». Zanieś list do króla. Któregokolwiek. A potem… do Akademii w Elonhall. Thoren mówił, że tam wiedzą o Lanarach najwięcej.”",[
      o("Zrobię to. Odpoczywaj.","dying",None,"give:courier_letter;flag:got_letter")]),
    n("dying","Hadrik zamyka oczy. Jego oddech cichnie… i po chwili ustaje. Ktoś w karczmie szepcze modlitwę do Vinriego.\n\n(Zadanie: zanieś list do władcy – w Kaldornie, Durvanie, Elonhall albo Kentrahs.)",[o("[Zamknij mu oczy]","end",None,"leave;journal:Kurier Hadrik zmarł, przekazując mi list. Licze szukają piątego klucza.")]))
def king_capital(kid, kname, extra):
    return o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter")
dlg("dlg_ladrigal",
    n("start","Król Ligortu siedzi na tronie ze zmęczoną twarzą. „Mów krótko. Mam na głowie rody, gildie i kapłanów – a teraz jeszcze ciebie.”",[
      o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
      o("Słyszałem legendę o Równych Żywiołom…","rowni","!queststarted:sq_rowni"),
      o("[Równi Żywiołom] Wszyscy pięciu nie żyją.","rowni_done","quest:sq_rowni;var:rowni_slain>=5"),
      o("Jak sobie radzi Ligort?","realm"),o("Wybacz, panie.","end")]),
    n("capital","Ladrigal czyta długo. „Mój przodek, Erwin Żelaznoręki, mówił, że korona to klucz, nie miecz. Teraz rozumiem.” Podaje ci glejt z królewską pieczęcią. „Klucz Pansusa jest bezpieczny w Kaldornie. Ale piąty… Jedź do Elonhall, do Wysokiej Akademii. Magistra Varn zna ruiny Lanarów lepiej niż ktokolwiek. Weź też to – na drogę.”",[
      o("Ruszam natychmiast.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:ligort:10")]),
    n("realm","„Ligort jest wielki, ale nie silny. Lasy, bagna i ambicje możnych. Gdy Galithia płonie, każdy lord liczy, ile zarobi na zbożu dla uchodźców.”",[o("Rozumiem.","start")]),
    n("rowni","„Pięciu paladynów Erwina. Ogłosili się Równymi Żywiołom i zostali wygnani. Znaleźli w puszczy jaskinię… i wyszli z niej jako upiory. Do dziś błąkają się po Ligorcie: w Wilczych Borach, Hebanowych Moczarach, Kamiennych Ostępach, Złotej Kniei. Piąty – ten od ognia – podobno nie opuszcza jaskini w sercu Bezkresnej Puszczy. Zakończ tę legendę, a korona ci tego nie zapomni.”",[
      o("Przyjmuję to zadanie.","end",None,"quest:sq_rowni;flag:know_rowni_cave"),o("Może później.","start")]),
    n("rowni_done","Król wstaje z tronu – pierwszy raz od twojego przybycia. „Pięć mieczy… Długo czekał Ligort na ten dzień.”",[o("Dla Ligortu.","end",None,"complete:sq_rowni")]))
dlg("dlg_falham",
    n("start","Król Galithii, krasnolud o siwej brodzie zaplecionej w warkocze, stoi nad mapą pełną czarnych znaków. „Kolejny ochotnik? Mów.”",[
      o("[Główny wątek] Niosę list Thorena. Kurier Hadrik nie żyje.","capital","quest:main=capital;item:courier_letter"),
      o("[Główny wątek] Mam Klucz Tigarusa. Idę do Wrót.","gates","quest:main=gates"),
      o("Jak wygląda wojna?","war"),o("Wybacz, panie.","end")]),
    n("capital","Falham czyta i zaciska pięść. „Hadrik był dobrym kurierem.” Przez chwilę milczy. „Przysięgałem przed Młotem Ostilgara, że Durvan nie upadnie. Ale Durvan to nie wszystko. Jedź do Elonhall – Akademia ma zapiski o Lanarach. Weź ten glejt i złoto. I… dziękuję.”",[
      o("Ruszam.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:galithia:10")]),
    n("war","„Wschód i część północnego zachodu – stracone. Słonogród upadł w trzydziestym trzecim. Durvan stoi, Żelazny Fort trzyma przełęcz. Ale umarli nie śpią, nie jedzą i nie dezerterują.”",[o("Rozumiem.","start")]),
    n("gates","Falham patrzy na ciebie długo. „Klucz Vinriego noszę od dnia koronacji i nigdy nie czułem, żeby grzał. Twój… pulsuje.” Kładzie dłoń na twoim ramieniu. „Galithia da ci ludzi do Lipowego Gaju. Dalej idziesz sam. Niech Vinri prowadzi twoją duszę.”",[o("Dziękuję, panie.","end",None,"gold:200;give:healing_potion:3;rep:galithia:10")]))
dlg("dlg_eldric",
    n("start","Eldric XIX w ciężkiej koronie siedzi otoczony doradcami z Rady Złotych Pierścieni. „Witaj w Elonhall. Mów, zanim Rada znów zacznie się kłócić.”",[
      o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
      o("Jak rządzi się Ant-Ryianem?","realm"),o("Wybacz, panie.","end")]),
    n("capital","Król czyta, a doradcy szepczą. „Rada nie da wojska – nasza armia nie wychodzi za mury. Ale Akademia jest tuż obok. Idź do Magistry Varn. I weź to, nim Rada zmieni zdanie.”",[
      o("Dziękuję.","end",None,"take:courier_letter;give:kaldorn_seal;gold:100;flag:capital_done;rep:antryian:10")]),
    n("realm","„Formalnie – ja. W praktyce – Rada Złotych Pierścieni i ci, którzy płacą za eskortę karawan. Poza murami rządzą gobliny i Murahini.”",[o("Rozumiem.","start")]))
dlg("dlg_keldaros",
    n("start","Młodo wyglądający półelf o zimnych, zielonych oczach. „Przybywasz z daleka. Czego chcesz od Mardanii?”",[
      o("[Główny wątek] Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
      o("Jak żyje się elfom i Mardanom?","realm"),o("Wybacz, panie.","end")]),
    n("capital","Keldaros czyta bez wyrazu. „Klucz Tigarusa… Tigarus był bogiem Lanarów i opiekunem tych ziem. Jeśli ktoś ma prawo go szukać, to Mardania.” Uśmiecha się chłodno. „Ale ja jestem królem, nie poszukiwaczem. Jedź do Elonhall, do Akademii. I wróć, gdy będziesz wiedział więcej.”",[
      o("Tak zrobię.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:capital_done;rep:mardania:10")]),
    n("realm","„Przymierze Świtu trzyma. Ja jestem jego dowodem – i dlatego obie strony patrzą na mnie z nieufnością.”",[o("Rozumiem.","start")]))
dlg("dlg_lenna", n("start","Elficka królowa matka, z włosami białymi jak len. „Mój syn ma ciężkie serce. Ty też wyglądasz na kogoś, kto niesie za dużo.”",[RUM,o("Bywaj, pani.","end")]),RUMN)
dlg("dlg_magistra_ilse",
    n("start","Gnomka w okularach z grubego szkła, otoczona stosami zwojów. „Tylko niczego nie dotykaj! Te fragmenty pamiętają I Erę.”",[
      o("[Główny wątek] Przysłał mnie król. Licze szukają piątego klucza.","brief","quest:main=academy"),
      o("[Główny wątek] Mam gwiezdną mapę Lanarów.","map","quest:main=map_return;item:lanar_star_map"),
      o("[Główny wątek] Biała Pani nie żyje. Na ścianie Twierdzy był napis o smoku.","bormfar_hint","quest:main=bormfar"),
      o("[Główny wątek] Mam Klucz Tigarusa.","key","quest:main=return_key;item:tigarus_key"),
      o("Opowiedz o Lanarach.","lanars"),o("Opowiedz o Twierdzy Arthal.","arthal"),o("Bywaj.","end")]),
    n("brief","Ilse zdejmuje okulary. „Więc to prawda… W Gravefell. Lanarowie dostali klucz od Tigarusa i zaginęli z nim pod koniec I Ery. Ich miasta leżą pod piaskami Barin-Amal. Pod Martwymi Kotlinami jest jedno z nich – piaskuny krążą tam od stuleci, a to znak, że magia wciąż żyje. Lanarowie zapisywali ważne miejsca na gwiezdnych mapach – układach Wymiarów. Przynieś mi taką mapę.”",[
      o("Ruszam do Martwych Kotlin.","end",None,"flag:ilse_briefed;discover:martwe_kotliny;discover:ashdath"),o("Jak przetrwać na pustyni?","desert")]),
    n("desert","„Woda. Dużo wody. Pustynne Elfy z Ashdath sprzedają bukłaki i chusty. W porze Tigarusa nawet nie myśl o wyprawie bez nich. A na piaskuny – woda też działa.”",[o("Dzięki.","brief")]),
    n("map","Ilse rozkłada kamienną płytę na stole. Jej palce drżą. „Słońce – Wymiar Ognia… a obok płonące oko Tigarusa wyryte nad Orlimi Górami. Strzelisty Wierch. Skrzydlata Twierdza! Zakon Tchnienia Orillana… Lanarowie zanieśli klucz do ostatniego bastionu.” Milknie. „Wejście ma być pod zachodnią ścianą Wierchu, przez Korytarz Bogów. Ale uważaj – morgrasy mówią, że pod Orlimi Górami mieszka Biała Pani.”",[
      o("Kim jest Biała Pani?","whitelady")]),
    n("whitelady","„Lanarka, która zdradziła swój lud dla Kainera. Wycięto jej trzecie oko – Kainer dał jej dziesiątki nowych. Jeśli przetrwała… to ona będzie szukać klucza tak samo jak licze.”",[
      o("Wyruszam do Skrzydlatej Twierdzy.","end",None,"take:lanar_star_map;flag:map_read;flag:know_fortress;discover:skrzydlata_twierdza;discover:korytarz_bogow;xp:200")]),
    n("bormfar_hint","„Smok? Ostatni smok?” Ilse siada ciężko. „W Aethren pije Bormfar Szalony – jedyny człowiek, który przeżył spotkanie ze smokiem. W Wichrowych Grzbietach. Jeśli ktoś wie, gdzie jest leże, to on.” Patrzy na kryształ na twojej szyi. „A to… Oko Lanara. Lanarowie rozmawiali ze smokami przez trzecie oko. Może ty też zdołasz.”",[o("Idę do Aethren.","end",None,"discover:aethren")]),
    n("key","Ilse długo nie może wydobyć głosu. „Piąty Klucz…” Wreszcie wyciąga z szuflady zwój. „Lanarskie zapiski o Wrotach Wymiarów. Bogowie zbudowali je, by opuścić świat. Klucz to fragment mocy Kirgona – osadzony w pieczęci Wrót mógłby je zamknąć. Na jakiś czas. Albo…” Urywa. „Albo możesz zatrzymać go dla królów. Z pięcioma kluczami Twierdzę Arthal da się otworzyć. Nie wiem, co jest gorsze.”",[
      o("Ruszam do Wrót Wymiarów.","end",None,"flag:ilse_key;flag:know_gates;discover:wrota_wymiarow;discover:rubieze_umarlych;give:wrota_seal;xp:300")]),
    n("lanars","„Niebieskawa, gadzia skóra i trzecie oko pośrodku czoła – widzieli przepływy energii i rozmawiali ze smokami. Władali wszystkimi pięcioma żywiołami naraz, jako jedyni w dziejach. Ich smoczy jeźdźcy powstrzymali armie Kainera w Wojnie Smoków – i zginęli co do jednego. Prawie wszystkie zaklęcia, których uczą dziś świątynie, to ich formuły.”",[o("Fascynujące.","start")]),
    n("arthal","„Siedziba Kirgona, serce mechanizmu świata. Pogrzebana pod skałami i piaskiem – podobno pod Barin-Amal. Pięć kluczy, po jednym dla każdego boga. Cztery noszą dziś królowie jako insygnia. Piąty… no właśnie.”",[o("Rozumiem.","start")]))
dlg("dlg_bormfar",
    n("start","Brodaty mężczyzna z blizną przez pół twarzy siedzi nad pustym kuflem. „Kolejny, który chce słuchać o smoku? Opowieść kosztuje kufel. Najlepiej Błękitnika.”",[
      o("[Główny wątek] Postawię ci Błękitnik. Gdzie jest leże?","story","quest:main=bormfar;item:blekitnik","take:blekitnik:1"),
      o("[Główny wątek] Nie mam Błękitnika. Weź 60 koron.","story","quest:main=bormfar;gold>=60","gold:-60"),
      o("Opowiedz o Łowcach Smoków.","hunters"),o("Nie dziś.","end")]),
    n("story","Bormfar pije i patrzy w ogień. „Wichrowe Grzbiety. Trzy doliny na południe od Aethren, tam gdzie wiatr wyje jak potępieniec. Jaskinia w lodzie. Widziałem go – niebieski jak błyskawica, wielki jak katedra Pansusa. Nie zaatakował mnie. Patrzył. Jakby… szukał czegoś na moim czole.” Śmieje się gorzko. „Wszyscy mówią, że zwariowałem. Ale żyję.”",[
      o("Na czole… trzeciego oka. Dziękuję, Bormfar.","end",None,"flag:bormfar_told;flag:know_lair;discover:wichrowe_grzbiety;give:bormfar_journal")]),
    n("hunters","„To nie zakon z pieśni. Banda szaleńców, którzy zbierają smocze kości i łuski w Dolinie Kości i Smoczych Lasach. Nikt w znanej historii nie zabił smoka. Nikt.”",[o("Rozumiem.","start")]))
dlg("dlg_dragon",
    n("start","Smok podnosi łeb. Łuski trzeszczą od wyładowań, a powietrze pachnie burzą. Ogromne oczy skupiają się na tobie – a potem na twoim czole.",[
      o("[Oko Lanara] Dotknij kryształu i przemów myślą.","speak","item:lanar_eye"),
      o("Wyciągnij broń.","fight"),o("Wycofaj się powoli.","end")]),
    n("speak","Kryształ rozgrzewa się. W twojej głowie rozbrzmiewa głos jak grom w oddali:\n„TRZY ERY CZEKAŁEM NA KOGOŚ Z OKIEM. LANAROWIE ODESZLI. SMOKI ODESZŁY. ZOSTAŁEM TYLKO JA – I TO, CO MI POWIERZYLI.”\nSpod jego skrzydła wysuwa się metal rozżarzony do czerwoności.",[
      o("Przysięgam, że klucz nie trafi do Kainera.","gift")]),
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
    n("dark","„Oddaj go mnie” – głos jest zimny jak lód Orillana i łagodny jak sen. „Uwolnię cię od starości. Od strachu. Od Ostatniej Podróży.”",[o("[Oddaj klucz Kainerowi]","end",None,"take:tigarus_key;flag:ending_chosen;endgame:dark"),o("Nie!","start")]))
dlg("dlg_archivist_thoren", n("start","Krasnolud w okularach z mosiądzu. „Hadrik… nie dotarł?” Jego głos łamie się, gdy słyszy twoją opowieść. „Zapiski z Gravefell wskazują, że licze szukają klucza w ruinach Lanarów. Akademia w Elonhall ma resztę wiedzy.”",[RUM,o("Bywaj.","end")]),RUMN)

# ===================== zadania poboczne – postacie
dlg("dlg_soltys_przylesie",
    n("start","„Witaj w Przylesiu. Mam nadzieję, że przyszedłeś w pokoju, bo kłopotów mamy aż nadto.”",[
      o("Jakie kłopoty?","torfun","!queststarted:sq_torfun"),
      o("[Torfuny] Zabiłem je.","done","quest:sq_torfun=report"),RUM,o("Bywaj.","end")]),
    n("torfun","„Torfuny. W Hebanowych Moczarach zginęło trzech bagniarzy w tym miesiącu. Stoją w bagnie jak pnie oblepione mchem i czekają. Ubij trzy, a zapłacę z kasy wsi – sto dwadzieścia koron.”",[o("Zajmę się tym.","end",None,"quest:sq_torfun"),o("Nie teraz.","start")]),
    n("done","„Bogowie, dzięki ci! Bagniarze wrócą do pracy.”",[o("Proszę bardzo.","end",None,"complete:sq_torfun")]),RUMN)
dlg("dlg_bagniarz_olek", n("start","„Uważaj, gdzie stawiasz stopy. Torfun ma kilkanaście oczu i widzi każdy ruch. Najlepiej podejść cicho – albo spalić go ogniem, bo mokre korzenie i tak się palą.”",[RUM,o("Dzięki.","end")]),RUMN)
dlg("dlg_beekeeper_pim",
    n("start","Gnom w pszczelarskim kapeluszu. „Błękitnik, miód, wosk! A może… przyszedłeś pomóc?”",[
      o("W czym pomóc?","q","!queststarted:sq_honey"),o("[Miód] Mam płatki modrzenicy.","done","quest:sq_honey;item:modrzenica_petals>=6","take:modrzenica_petals:6"),RUM,o("Bywaj.","end")]),
    n("q","„Pszczoły padają tej wiosny, a bez nektaru modrzenicy nie będzie Błękitnika. Potrzebuję sześciu płatków z Modrych Wzgórz – zrobię z nich pyłek do nowych uli. Kwitnie wiosną i wczesnym latem.”",[o("Przyniosę.","end",None,"quest:sq_honey"),o("Nie teraz.","start")]),
    n("done","„Cudowne! Pszczoły będą zachwycone. Masz – trzy butelki najlepszego Błękitnika i moja receptura na Esencję Nocy.”",[o("Dziękuję.","end",None,"complete:sq_honey")]),RUMN)
dlg("dlg_druid_fenwick",
    n("start","Gnom z brodą zielonkawą od mchu. „Słyszysz? Ziemia tu oddycha. Nie przekraczaj menhirów, jeśli nie chcesz zostać kamieniem.”",[
      o("Co się dzieje za menhirami?","q","!queststarted:sq_menhir"),o("[Menhir] Mam odłamek menhiru.","done","quest:sq_menhir;item:menhir_shard","take:menhir_shard:1"),
      o("Opowiedz o druidach.","druids"),RUM,o("Bywaj.","end")]),
    n("q","„Drwal z Grassdren, Wojsław, przekroczył linię menhirów i nie wrócił. Teraz jest Skamielcem – największym, jakiego widziałem. Zabrał ze sobą odłamek świętego kamienia z kręgu. Bez niego magia w Ostępach rozlewa się dalej. Znajdź go w jaskini pod menhirem i odzyskaj odłamek.”",[o("Odzyskam go.","end",None,"quest:sq_menhir"),o("Nie teraz.","start")]),
    n("done","Fenwick przyciska odłamek do piersi. „Ziemia już się uspokaja. Nauczę cię czegoś – i weź tę księgę.”",[o("Dziękuję.","end",None,"complete:sq_menhir")]),
    n("druids","„Czcimy Pansusa nie w świątyniach, lecz żyjąc z ziemią. Nikt nie powinien górować nad przyrodą – tylko w niej współistnieć. A tych, którzy zdradzą ziemię, czeka los Pokutnika.”",[o("Rozumiem.","start")]),RUMN)
dlg("dlg_matron_aelira",
    n("start","Wysoka elfka z łukiem przez plecy. „Zielona Grań wita gości, którzy szanują las.”",[
      o("Czy las potrzebuje pomocy?","q","!queststarted:sq_lisciopior;!killed:lisciopior"),
      o("Czy las potrzebuje pomocy?","refuse","!queststarted:sq_lisciopior;killed:lisciopior"),
      o("[Kłusownicy] Kłusownicy nie żyją.","done","quest:sq_lisciopior=report"),RUM,o("Bywaj.","end")]),
    n("q","„Kłusownicy w Bezkresnej Puszczy zabijają liściopióry – święte ptaki Pansusa – dla piór. Alchemicy płacą za nie fortunę. Ich herszt rozbił obóz w głębi puszczy. Skończ to.”",[o("Zajmę się nimi.","end",None,"quest:sq_lisciopior"),o("Nie teraz.","start")]),
    n("refuse","Elfka mruży oczy. „Czuję na tobie krew liściopióra. Odejdź, zanim zapomnę o gościnności.”",[o("…","end",None,"rep:ligort:-2")]),
    n("done","„Las ci dziękuje. Weź ten płaszcz – tkały go nasze matki.”",[o("Dziękuję.","end",None,"complete:sq_lisciopior")]),RUMN)
dlg("dlg_vexra",
    n("start","Gnomka z mosiężną protezą zamiast lewej dłoni. „Szybko, czas to proch. Kupujesz, sprzedajesz, czy masz coś ciekawego?”",[
      o("Szukasz czegoś?","q","!queststarted:sq_vexra"),o("[Iskra] Mam gruczoły i pęcherze.","done","quest:sq_vexra;item:wrzatnik_glands>=3;item:migotnik_bladder>=3","take:wrzatnik_glands:3;take:migotnik_bladder:3"),
      o("Co sądzisz o Thorgarze?","council"),RUM,o("Bywaj.","end")]),
    n("q","„Owszem. Pracuję nad kapsułką, która wybucha z opóźnieniem. Potrzebuję trzech gruczołów szyjnych wrzątnika i trzech pęcherzy gazowych migotnika. Bagna Ligortu albo Galithii – tam ich pełno.”",[o("Przyniosę.","end",None,"quest:sq_vexra"),o("Nie teraz.","start")]),
    n("done","„Doskonałe! Masz tu moje notatki i coś na drogę. I… nikomu ani słowa, zwłaszcza Thorgarowi.”",[o("Moje usta milczą.","end",None,"complete:sq_vexra")]),
    n("council","„Thorgar? Stary kret. Blokuje każdy nowy wykop, bo boi się, że coś wybuchnie. A wybuchnie! Ale taki jest postęp.”",[o("Rozumiem.","start")]),RUMN)
dlg("dlg_born",
    n("start","Potężny krasnolud w skórzanym fartuchu. „Interesy czy pogaduszki? Interesy są lepsze.”",[
      o("Słyszałem, że masz kłopot.","q","!queststarted:sq_born"),o("[Kamień Przodków] Odzyskałem go.","done","quest:sq_born;item:born_stone","take:born_stone:1"),
      o("Jak się robi Czerwoną Stal?","steel"),RUM,o("Bywaj.","end")]),
    n("q","Born pochmurnieje. „Gobliny z Bastionu Sępów napadły na karawanę mojego brata. Zabrały Kamień Przodków naszego rodu. Wiesz, co to znaczy? Jeśli go rozbiją, dusza dziada trafi prosto do Kainera.”",[o("Odzyskam go.","end",None,"quest:sq_born"),o("Nie teraz.","start")]),
    n("done","Krasnolud bierze kamień w obie dłonie i milczy długo. „Dziadku…” Potem chrząka. „Dług honorowy. Nauczę cię wytopu Czerwonej Stali – a to jest tajemnica Durvanu, więc gęba na kłódkę. I weź ten miecz.”",[o("Dziękuję, mistrzu.","end",None,"complete:sq_born")]),
    n("steel","„Ruda z Kazallachu, węgiel i… sproszkowany pancerz czerwca. Czerwce jedzą rdzawniki na najbogatszych żyłach. Ale reszty ci nie powiem.”",[o("Rozumiem.","start")]),RUMN)
dlg("dlg_filipus", n("start","Gnom w jedwabiach, pachnący perfumami tak mocno, że zagłusza siarkę. „Wino z Winnych Stopni rozwiąże każdy spór – sprawdzałem.”",[RUM,o("Bywaj.","end")]),RUMN)
dlg("dlg_thorgar", n("start","Stary krasnolud z mapą tuneli. „Alchemicy kiedyś wysadzą to miasto w powietrze. Pamiętaj, że cię ostrzegałem.”",[RUM,o("Bywaj.","end")]),RUMN)
dlg("dlg_bagniarka_wiesna",
    n("start","Kobieta w ubłoconym płaszczu, z koszykiem pełnym ziół. „Zioła, maści, lekarstwa… i rady za darmo.”",[
      o("Potrzebujesz czegoś?","q","!queststarted:sq_topielica"),o("[Topielica] Nie żyje.","done","quest:sq_topielica=report"),RUM,o("Bywaj.","end")]),
    n("q","„Przy pełni z rozlewiska wychodzi topielica. Moja siostra poszła za jej śmiechem i już nie wróciła. Kto spojrzy jej w oczy, zapomina, kim jest. Zabij ją – przyjdź nocą, gdy księżyc będzie pełny.”",[o("Zrobię to.","end",None,"quest:sq_topielica"),o("Nie teraz.","start")]),
    n("done","Wiesna płacze cicho. „Dziękuję. Weź Noctusa – kwitnie tylko tutaj i w Płaczącym Lesie.”",[o("Przykro mi z powodu siostry.","end",None,"complete:sq_topielica")]),RUMN)
dlg("dlg_harbor_master_gunnar",
    n("start","Krasnolud o rękach pokrytych bliznami od harpunów. „Słonogród… byłem tam zarządcą portu. Teraz zarządzam cudzym.”",[
      o("Co się stało w Słonogrodzie?","q","!queststarted:sq_slonogrod"),o("[Słonogród] Doki są czyste.","done","quest:sq_slonogrod;flag:slonogrod_cleared"),RUM,o("Bywaj.","end")]),
    n("q","„Upadł w trzydziestym trzecim. Umarli przyszli od strony Gravefell. W zatopionych dokach zagnieździł się plugawy troll – największy, jakiego widziałem. Póki on tam jest, nikt nie odzyska nawet łodzi. Zabij go.”",[o("Zabiję go.","end",None,"quest:sq_slonogrod"),o("Nie teraz.","start")]),
    n("done","„Na brodę Ostilgara! Galithia tego nie zapomni.”",[o("Dla Galithii.","end",None,"complete:sq_slonogrod")]),RUMN)
dlg("dlg_priest_uspienie",
    n("start","Kapłan w szarej szacie z lodowym pióropuszem na piersi. „Tu, pod świątynią, śpią Uśpieni – arcykapłani zachowani w lodzie Orillana do dnia przebudzenia.”",[
      o("Coś cię trapi.","q","!queststarted:sq_uspieni"),o("[Uśpieni] Krypty są czyste.","done","quest:sq_uspieni=report"),
      o("Opowiedz o Kulcie Wstrzymanego Oddechu.","cult"),o("[Kapłan] Chcę ulec Uśpieniu… żartuję.","end"),o("Bywaj.","end")]),
    n("q","„Ktoś schodzi nocą do krypt. Znaleźliśmy ślady czarnych świec i krwi. Kultyści Kainera chcą przebudzić Uśpionych – po swojemu. Zejdź tam i to zakończ.”",[o("Zejdę do krypt.","end",None,"quest:sq_uspieni;flag:crypt_open"),o("Nie teraz.","start")]),
    n("done","„Orillan widzi twoje czyny. Uśpieni śpią spokojnie.”",[o("Niech śpią.","end",None,"complete:sq_uspieni")]),
    n("cult","„Wierzymy, że śmierć nie zawsze jest końcem. Ciało można zachować, aż nadejdzie czas przebudzenia. Kainer twierdzi, że śmierć należy do niego – my twierdzimy, że lód ją wstrzymuje.”",[o("Rozumiem.","start")]),RUMN)
dlg("dlg_abbot_milczacy",
    n("start","Elf w lekkich szatach, którymi szarpie wiatr. „Klasztor Milczącego Gromu słucha Buaana w ciszy między uderzeniami pioruna.”",[
      o("Czy mogę wam pomóc?","q","!queststarted:sq_monastery"),o("[Grom] Przyniosłem piasek z piaskunów.","done","quest:sq_monastery;item:piaskun_sand>=3","take:piaskun_sand:3"),
      o("Ulecz moje rany. (15 koron)","end","gold>=15","gold:-15;heal"),o("Bywaj.","end")]),
    n("q","„Lanarowie zbudowali ten klasztor dla Buaana. Jego szczeliny zestrojone są z wiatrem – ale piasek z pustyni je zatyka. Piasek z ciała piaskuna jest katalizatorem ziemi i powietrza; z trzech garści oczyścimy kanały. Przynieś je.”",[o("Przyniosę.","end",None,"quest:sq_monastery"),o("Nie teraz.","start")]),
    n("done","„Słuchaj…” Przez klasztor przechodzi czysty, wysoki dźwięk wiatru. „Buaan znów śpiewa. Przyjmij jego błogosławieństwo.”",[o("Dziękuję.","end",None,"complete:sq_monastery")]))
dlg("dlg_granndil_headman",
    n("start","„Granndil – granica i koniec. Witaj na skraju Smoczych Lasów.”",[
      o("Macie jakieś kłopoty?","q","!queststarted:sq_zmijorosl"),o("[Żmijorośl] Zniszczyłem je.","done","quest:sq_zmijorosl=report"),RUM,o("Bywaj.","end")]),
    n("q","„Żmijorośl rozrasta się przy ścieżkach. Wielkie białe kwiaty, kolczaste pnącza – wciągają dzieci i kozy. Gdy kwiat czerwienieje, wiemy, że znowu się najadł. Wytęp trzy.”",[o("Zajmę się tym.","end",None,"quest:sq_zmijorosl"),o("Nie teraz.","start")]),
    n("done","„Dziękujemy! Weź te maści – z płatków żmijorośli, na ironię.”",[o("Proszę bardzo.","end",None,"complete:sq_zmijorosl")]),RUMN)
dlg("dlg_kasztelan_walenhall",
    n("start","Krasnolud w zbroi pokrytej solą morską. „Walenhall trzyma się, póki statki płyną. Czego chcesz?”",[
      o("Słyszałem o Lesie Ostatniej Pieśni.","q","!queststarted:sq_tiara"),o("[Las] Serce Lasu jest oczyszczone.","done","quest:sq_tiara;flag:arenda_grove_cleansed"),RUM,o("Bywaj.","end")]),
    n("q","„Kiedyś strzegła go druidka, Arenda Szarokora. Po otwarciu Wrót drzewa zaczęły śpiewać po nocach – a ci, którzy poszli słuchać, wracali jako coś innego. W sercu lasu siedzi coś, co kiedyś było strażnikiem. Spacz zabił las, zabije i Walenhall.”",[o("Oczyszczę las.","end",None,"quest:sq_tiara"),o("Nie teraz.","start")]),
    n("done","„Drzewa ucichły. Dziękuję ci, wędrowcze.”",[o("Dla Galithii.","end",None,"complete:sq_tiara")]),RUMN)
dlg("dlg_skadra",
    n("start","Olbrzymka o bladoniebieskiej skórze, w futrze mamuta, z warkoczami spiętymi kośćmi. „Mały człowiek w moich grodach. Odważny albo głupi.”",[
      o("Przyszedłem zdobyć szacunek Drimharów.","q","!queststarted:sq_skadra"),o("[Pojedynek] Pokonałem twojego czempiona.","done","quest:sq_skadra=report"),
      o("Opowiedz o Hrothmirze.","hrothmir"),o("Odchodzę.","end")]),
    n("q","„Szacunek zdobywa się siłą. Mój czempion czeka na ciebie przed grodem. Pokonaj go – albo zgiń z honorem.”",[o("Walczmy!","end",None,"quest:sq_skadra;spawn:drimhar_warrior:1"),o("Nie dziś.","start")]),
    n("done","Skadra śmieje się tak, że drżą kości w jej warkoczach. „Mały człowiek o wielkim sercu! Weź to – i powiedz w swoich grodach, że Burza Północy cię szanuje.”",[o("To zaszczyt.","end",None,"complete:sq_skadra")]),
    n("hrothmir","„Duch Lodu. Wy, z południa, nazywacie go Orillanem. Bóg gór, mrozu i walki. Śmierć w bitwie zanosi duszę prosto do niego.”",[o("Rozumiem.","start")]))
dlg("dlg_ashdath_elder", n("start","Elfka w pustynnej chuście, z zakrzywionym ostrzem u pasa. „Strażnicy Wydm pilnują wody i honoru. Szanuj jedno i drugie, a przejdziesz przez Barin-Amal.”",[o("Jak przetrwać na pustyni?","desert"),RUM,o("Bywaj.","end")]),
    n("desert","„W porze Tigarusa piasek zabija szybciej niż skorpion. Woda, chusta, maść na słońce. Na piaskuny – woda. A w Martwych Kotlinach… tam nawet my nie chodzimy.”",[o("Dzięki.","start")]),RUMN)
dlg("dlg_smuggler_ren",
    n("start","Półelf o miłym uśmiechu i czujnych oczach. „Szukasz czegoś, czego nie sprzedają świątynie? Dobrze trafiłeś.”",[
      o("[Fałszywe Znamię] Słyszałem, że… pomagasz czarownikom bez tatuażu.","mark","!flag:fake_mark"),RUM,o("Bywaj.","end")]),
    n("mark","„Pomagam? Ja tylko rysuję. Znak wygląda jak prawdziwy, świadkowie się mylą… o połowę rzadziej. Dwieście koron.” Pochyla się. „Kapłani mówią, że fałszywy znak sprowadza przekleństwo. Ale kapłani dużo mówią.”",[
      o("Biorę. (200 koron)","end","gold>=200","gold:-200;flag:fake_mark;msg:Ren tatuuje ci na przedramieniu znak żywiołu. Wygląda jak prawdziwy…;heresy:5"),o("Nie, dziękuję.","start")]),RUMN)
dlg("dlg_high_priest_pansus", n("start","„Pansus zna każde kłamstwo, bo sam je wymyślił – mówią ci, którzy go nie rozumieją. My mówimy: Pansus zna przetrwanie.”",[o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),RUM,o("Bywaj.","end")]),RUMN)
dlg("dlg_high_priest_tigarus", n("start","„Płomień oczyszcza, wędrowcze. Tigarus był bogiem Lanarów i smoków – i wciąż patrzy na Mardanię.”",[RUM,o("Bywaj.","end")]),RUMN)
dlg("dlg_inquisitor_marek", n("start","Mężczyzna w szarym płaszczu z symbolami pięciu żywiołów. „Pokaż przedramię.” Patrzy długo. „…Idź.”",[FINE,o("Kogo ścigasz?","who"),o("Bywaj.","end")]),
    n("who","„Dzikich magów. Fałszerzy Znamion. Wyznawców Kainera. Magia bez kultu to świętokradztwo – a magia śmierci to wyrok dla całego królestwa.”",[o("Rozumiem.","start")]))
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
