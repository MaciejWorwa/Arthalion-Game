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
 "gnome":["Gnom! Tylko niczego tu nie wysadź, proszę.","Ho, ho, mały mędrzec. {g:Zgubiłeś|Zgubiłaś} się w drodze do Kazalfell?"],
 "drimhar":["Na bogów… Jaki wielki. Uważaj na belkę, olbrzymie!","Nie zmieścisz się w drzwiach, olbrzymie. Pogadajmy na dworze."],
 "halfelf":["Półelf, co? Ani wasz, ani nasz. Ale witaj.","Masz elfie uszy i ludzkie oczy. Ciekawe połączenie."],
 "human":["Człowiek. Przynajmniej wiadomo, czego się po tobie spodziewać.","Witaj, człowieku. Was wszędzie pełno."]}.items():
    for i,l in enumerate(lines): T["greet_meet_%s_%d"%(race,i+1)] = l
RUM = {
 "any":["Mówią, że od otwarcia Wrót Wymiarów w osiemdziesiątym dziewiątym umarli nie zaznają spoczynku w całej Galithii.",
        "Kapłani powtarzają: magia ma swoją cenę. Mag ognia pokrywa się bliznami, mag lodu marznie od środka, a mag ziemi sztywnieje jak skała.",
        "Słyszałem, że kto nie ma boga, po śmierci błąka się sam – a Kainer tylko na to czeka.",
        "Cztery Klucze do Twierdzy Arthal noszą królowie. Piąty zaginął z Lanarami. Dziadek mawiał, że ktoś go jeszcze znajdzie.",
        "Gnomy z Kazalfell potrafią zrobić kwas, który przeżre stal w kilka uderzeń serca. Kwas Wszechtrawiący – tak go nazywają.",
        "Liściopióra nie wolno zabijać. Wyznawcy Pansusa karzą kłusowników surowiej niż złodziei.",
        "Podobno w ruinach Lanarów wciąż świecą ich magiczne lampy. Piaskuny krążą tam, gdzie pod piaskiem śpią ich miasta.",
        "Duchy to dusze, które zbłądziły w Ostatniej Podróży. Albo sługi Kainera, co udają zmarłych. Nie ma sposobu, by to rozróżnić.",
        "Dzicy magowie ukrywają się w lasach. Inkwizytorzy palą każdego, kto czaruje bez Znamienia na przedramieniu.",
        "Czerwona Stal z Durvanu nie tępi się i nie kruszy. Ale sekretu jej wytopu krasnoludy strzegą jak oka w głowie."],
 "ligort":["Król Ladrigal lawiruje między rodami, gildiami i kapłanami. Erwin Żelaznoręki na pewno by tak nie robił.",
           "W Hebanowych Moczarach torfuny polują na bagniarzy. Wyglądają jak pnie oblepione mchem – dopóki nie otworzą oczu.",
           "W Kamiennych Ostępach nie wolno przekraczać menhirów. Kto przekroczy, zamienia się w Skamielca.",
           "Mówią, że Równi Żywiołom wciąż błąkają się po Ligorcie. Pięciu upiorów z mieczami żywiołów.",
           "Złota Wierzba rosła tam, gdzie dziś stoi Kaldorn. Jej złoto wciąż krąży w monetach – i podobno ciąży nad nimi klątwa.",
           "Błękitnik z Ankandilu to najlepszy miód pitny na kontynencie. Pszczoły zbierają nektar z modrzenicy na Modrych Wzgórzach.",
           "Bezkresna Puszcza jest tak wielka, że nawet elfy z Zielonej Grani nie znają wszystkich jej ścieżek.",
           "Leśne krasnoludy mają gdzieś w Wilczych Borach ukryte miasto w dwóch skałach. Bliźniacze Skały – ale nikt nie wie, gdzie dokładnie."],
 "galithia":["Słonogród upadł w trzydziestym trzecim. Nikt, kto tam został, nie wrócił.",
             "Durvan nie upadnie, póki król Falham trzyma Klucz Vinriego i stoi przy Młocie Ostilgara.",
             "Na Rubieżach Umarłych licze prowadzą armie szkieletów. Plugawe trolle karmią się tam trupami.",
             "W Lesie Ostatniej Pieśni drzewa śpiewają nocą. Ci, którzy idą słuchać, nie wracają tacy sami.",
             "Na Wiedźmich Torfowiskach przy pełni wychodzi topielica. Kto spojrzy jej w oczy, zapomina, kim jest.",
             "Żelazny Fort trzyma Mglistą Przełęcz. Bez niego umarli zeszliby do Ligortu w tydzień."],
 "antryian":["Armia Ant-Ryianu nie wychodzi za mury. Poza miastami rządzą gobliny i Murahini – bez eskorty nie podróżuj.",
             "Gobliny z Krwawych Piór ujeżdżają kurhańce. Jedyne plemię, które potrafi oswoić te ptaszyska.",
             "Pod Pustynią Barin-Amal ma leżeć pogrzebana Twierdza Arthal. Tak mówią uczeni z Akademii. I szaleńcy.",
             "Pajęczy Jeźdźcy Murahinów potrafią przejechać przez ścianę kanionu. Lepiej ich nie spotkać na stepie.",
             "W Dolinie Kości leżą szczątki setek smoków. Łowcy Smoków wywożą stamtąd kości i łuski.",
             "Rada Złotych Pierścieni rządzi Elonhall. Król Eldric XIX nosi koronę, ale złoto mają oni.",
             "Pod Orlimi Górami mieszka podobno Biała Pani – matka pająków. Morgrasy składają jej ofiary."],
 "mardania":["Król Keldaros to półelf – syn elfickiej królowej i mardańskiego króla. Ani elfy, ani Mardanie nie ufają mu do końca.",
             "Przymierze Świtu skończyło wojny, ale Mardanie pamiętają czasy, gdy elfy Etherlina paliły ich osady.",
             "Bormfar Szalony przeżył spotkanie ze smokiem w Wichrowych Grzbietach. Wszyscy mówią, że zwariował.",
             "W Smoczych Lasach rośnie żmijorośl – kwiat wielki jak wóz, który pożera kozy. Biały, gdy głodny. Czerwony, gdy syty.",
             "Peszak to dobre zwierzątko. Albo złe. Jego spojrzenie wykrzywia los – nigdy nie wiadomo, w którą stronę.",
             "Na Polach Popielnych ziemia jest szara od dawnych bitew elfów z Mardanami. Nocą chodzą tam biesy."],
 "kazalfell":["Vexra Ningal straciła dłoń w eksperymencie i zrobiła sobie mosiężną. Teraz rządzi Gildią Alchemików.",
              "Thorgar Pamiętliwy zna każdy tunel pod Kazalfell. I blokuje każdy nowy wykop alchemików.",
              "Wino z Winnych Stopni zagłusza nawet zapach siarki. Filipus Grono leje je posłom do kielichów."],
 "season_vinri":["Roztopy. Drogi to błoto po kolana – podróż potrwa dłużej.","Rzeki wylewają. Łodzią płynie się szybciej niż kiedykolwiek."],
 "season_tigarus":["Upał. Na pustynię bez wody nawet nie wychodź.","Przełęcze są otwarte – najlepsza pora na wyprawy i wojny."],
 "season_pansus":["Żniwa. Jadło tanieje, a w Darzynie Święto Plonów.","Pansus nagradza tych, co zabezpieczą się na gorsze czasy. Kupuj zapasy na zimę."],
 "season_buaan":["Pora burz. Kapitanowie nie chcą wypływać, a jak już płyną – liczą na łaskę Buaana.","Wichury łamią stare drzewa. Lepiej nie nocować w lesie."],
 "season_orillan":["Mróz. Przełęcze zasypane, handel zamiera. Bez ciepłego płaszcza w góry nie idź.","Pora Orillana – świat zwalnia i zamyka się w sobie."]}
for k, lines in RUM.items():
    for i,l in enumerate(lines): T["rumor_%s_%d"%(k,i+1)] = l

# ---------------- kwestie mieszkańców w przelocie (dymki nad głową)
BARK = {
 "villager":["Znowu podnieśli myto na moście…","Ciekawe, czy zdążę przed deszczem.","Gdzie się podziała ta motyka?","Kury nie niosą. Zła wróżba.","Sąsiad znów pędzi bimber. Czuć na pół wsi.","Byle do żniw…","Ktoś widział mojego kota? Rudy, gruby, wredny.","Dzieci, do domu! Słońce już nisko!","Mówię wam, coś wyje nocą w lesie.","Podatki, podatki… A gdzie ten król, jak go trzeba?"],
 "guard":["Spokojnie, ludzie, rozejść się.","Broń w pochwie, wędrowcze.","Jeszcze trzy godziny warty…","Kto ukradł mi kanapkę? Kto?!","Widzę cię. Nic nie kombinuj.","Zimno jak w grobie na tym murze.","Mówią, że żołd przyjdzie w przyszłym tygodniu. Mówią tak od miesiąca."],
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
 "kainer":["Coś zimnego bije od tej osoby…","Kainer patrzy przez twoje oczy, wędrowcze. Uważaj."],
 "race_dwarf":["Krasnolud! Pewnie {g:przyszedł|przyszła} po nasze piwo.","Ciekawe, czy krasnoludy golą brody na pogrzeb."],
 "race_elf":["Elf. Pewnie patrzy na nas jak na dzieci.","Ładne uszy. Szpiczaste."],
 "race_gnome":["Gnom! Chowajcie słoiki!","{g:Mały|Mała}, a patrzy, jakby wszystko {g:wiedział|wiedziała}."],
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
