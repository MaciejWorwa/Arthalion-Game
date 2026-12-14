from common import write, clean
DL = []
def o(text, next="end", cond=None, act=None, once=False): return clean({"text":text,"next":next,"cond":cond,"act":act,"once":once})
def n(id, text, opts, act=None, speaker=None, alts=None, returnText=None):
    return clean({"id":id,"text":text,"options":opts,"act":act,"speaker":speaker,"returnText":returnText,
                  "alts":[{"cond":c,"text":t} for c,t in alts] if alts else None})
def dlg(id, *nodes, start="start", profiles=None):
    DL.append(clean({"id":id,"start":start,"nodes":list(nodes),"profiles":profiles}))

# Składnia tekstów: „A||B||C” – wariant (stały dla mieszkańca w dialogach ról); {profile:klucz} – kwestia z profilu rozmówcy;
# {g:forma męska|forma żeńska} – zależnie od płci gracza;
# {n:forma męska|forma żeńska} – zależnie od płci rozmówcy (mieszkańca); {sir}/{Sir} – panie/pani; {hello} – powitanie zależne od pory dnia; alts – (warunek, tekst) zastępuje tekst, gdy warunek spełniony.

# ---------------------------------------------------------------- wspólne klocki
RUM = o("Co ostatnio mówią ludzie?","rumor")
RUMN = n("rumor","„{rumor}”",[o("A coś jeszcze?","rumor2"),o("Wróćmy do rozmowy.","start"),o("Dzięki za wieści.","end")])
RUMN2 = n("rumor2","„{rumor}”",[o("Wróćmy do rozmowy.","start"),o("Bywaj.","end")])
FINE = o("[Grzywna] Chcę zapłacić grzywnę ({fine}) i oczyścić swoje imię.","fine_paid","wanted;crimetier<2","payfine")
FINE_PAID = n("fine_paid","{n:Strażnik|Strażniczka} chowa monety i coś skrobie w zeszycie. „Dobra. Czysto. Ale następnym razem nie skończy się na pieniądzach.”",[o("Rozumiem.","start")],
              alts=[("wanted","{n:Strażnik|Strażniczka} kręci głową. „Za mało. Wróć z pełną kwotą, to porozmawiamy.”")])
NIGHT_TIRED = ("night", "Ziewa szeroko. „O tej porze? Mów, tylko szybko – jutro wstaję przed świtem.”||„Ciemno już. Lepiej nie łaź po nocy, {g:wędrowcze|wędrowczyni} – noc należy do umarłych.”||Ktoś zerka na ciebie spod kaptura. „Nie śpisz? Ja też nie mogę. Za dużo myśli.”")
HERETIC = ("heresy>=30", "Rozmówca odsuwa się o krok i zerka, czy nikt nie patrzy. „Ludzie różnie o tobie gadają… Czego chcesz?”")
FARMING_VILLAGES = "loc:marwen|loc:evankan|loc:wzgorza_uciekinierow"

FORGE_HINT_MSG = "Nowe receptury do poznania widać w oknie kuźni (Rzemiosło → Kowalstwo)."
FORGE_HINT_BORN_DURVAN = "flag:forgehint_born;flag:forgehint_durvan;msg:" + FORGE_HINT_MSG
# źródła receptur kuźni (Game.ForgeHintSources): każdy kowal mówi o jednym, najczęściej bliskim osadzie (warunek forgehint:źródło)
FORGE_HINT_SOURCES = ("born", "sun", "runes", "durvan", "silver", "zmij")

def lesson_preview(skill):
    return f"{{lessonprice:{skill}:50}}, {{lessongain:{skill}:4}}"

VILLAGER_PROFILES = [
    {"id":"villager_carpenter", "lines":{
        "life":"Robię ławy i stołki. Ostatnio najczęściej wymieniam nogi w tych, które mój ojciec zrobił jeszcze za młodu.",
        "worry":"Drewno podrożało, a za naprawę stołka nikt nie da więcej niż dawniej. Już drugi raz w tym tygodniu rozbieram własną skrzynię na deski."}},
    {"id":"villager_baker", "lines":{
        "life":"Wypiekam chleb razem z sąsiadką. Ona nastawia ciasto, ja rozpalam piec. Kto się obudzi od zapachu, dostaje skórkę, o ile przyniesie drewna.",
        "worry":"Nasz zakwas starszy od połowy sąsiadów. Ale choćby przeżył następną zimę, bez mąki i tak nic z niego nie będzie. Kupiec ostatnio przywiózł tylko pół zamówienia."}},
    {"id":"villager_cartwright", "lines":{
        "life":"Naprawiam wozy. Wystarczy, że po skrzypieniu rozpoznam, kto jedzie, i już wiem, jakie narzędzia wyjąć.",
        "worry":"Pękniętą szprychę naprawię w jeden dzień. Jak komuś pęknie oś na drodze, zostaje z ładunkiem pośrodku pustkowia. Od tygodnia czekam na człowieka, który pojechał moim wozem."}},
    {"id":"villager_launderer", "lines":{
        "life":"Piorę ludziom bieliznę. Zawsze obiecują opróżnić kieszenie, a wczoraj z balii {n:wyłowiłem|wyłowiłam} trzy guziki i rachunek od karczmarza.",
        "worry":"Matka ma chore ręce. Kiedyś dzieliliśmy się pracą przy balii. Teraz wydaje mi polecenia z progu, żeby nikt nie pomyślał, że odeszła na spoczynek."}},
    {"id":"villager_mender", "lines":{
        "life":"Ceruję płaszcze. Jak klient prosi o łatę w tym samym kolorze, mówię mu, żeby pokazał, gdzie na jego płaszczu ten kolor jeszcze został.",
        "worry":"Dwie rodziny płacą mi ostatnio obietnicą. Znam ich od dziecka, więc nie umiem im odmówić. Kupiec, od którego biorę nici, takich skrupułów nie ma."}},
    {"id":"villager_carer", "lines":{
        "life":"Pilnuję dzieci, kiedy ich rodzice są w pracy. Dziś zbudowały twierdzę z trzech wiader, a mnie wyznaczyły na strażnika.",
        "worry":"Jeden z malców cały dzień pyta, kiedy wróci ojciec. Poniosło go za pracą i nawet listu nie napisał. Już mi się kończą odpowiedzi."}},
    {"id":"villager_potter", "lines":{
        "life":"Lepię garnki i miski. Dzieci z sąsiedztwa robią z resztek gliny psy. Każdy wychodzi jak szczur, ale żadnemu tego nie mówię.",
        "worry":"W piecu pękło sklepienie. Niczego nie wypalę, dopóki go nie załatam, a zamówione dzbany już stoją na półce i schną."}},
    {"id":"villager_basketmaker", "lines":{
        "life":"Plotę kosze. W tym przy drzwiach jest podwójne dno, bo ktoś chciał nosić jajka razem z cebulą i twierdził, że wystarczy uważać.",
        "worry":"Syn chce się uczyć wyplatania, ale {n:wolałbym|wolałabym}, żeby poszedł do kogoś, kto zna inny fach. Z dwóch par rąk przy tym samym koszu posiłku nam nie przybędzie."}},
    {"id":"villager_chandler", "lines":{
        "life":"Robię świece. Ludzie proszą o najtańsze, a potem winią mnie, że łój tak czuć przy stole.",
        "worry":"Zostało mi mało knotów. A potem przyjdzie ktoś z gorączką w domu, będzie chciał świecę na całą noc i co mu powiem?"}},
    {"id":"villager_apprentice", "lines":{
        "life":"Na razie noszę pakunki i sprzątam po innych. Wieczorami przepisuję litery ze starych worków, żeby kiedyś móc prowadzić własny rachunek.",
        "worry":"Brat obiecał, że przywiezie mi elementarz. Nie chcę go poganiać, tylko od miesięcy czekam i znam już na pamięć wszystkie worki."}},
    {"id":"villager_herbs", "lines":{
        "life":"Sąsiadka płaci mi za pomoc przy suszeniu ziół. Przynajmniej wiem teraz, co się nadaje na napar, a co ma wisieć tylko dla zapachu.",
        "worry":"Pleśń weszła nam w cały pęk suszu. Sąsiadka chce wyrzucić wszystko, a mnie szkoda roboty. Jeszcze nie znam się na tym na tyle, żeby jej się sprzeciwić."}},
    {"id":"villager_cobbler", "lines":{
        "life":"Szyję buty. Najlepszą reklamą są dzieci, bo i tak przybiegają po drugą parę, zanim zdążę schować kopyto po pierwszej.",
        "worry":"Mam klientów, którzy przychodzą z butami owiniętymi sznurkiem. Następna dostawa skóry może się opóźnić. Sznurek na niektórych już się przeciera."}},
    {"id":"villager_kitchen", "lines":{
        "life":"Gotuję dla ludzi, którzy nie mają kiedy rozpalić własnego pieca. Jak ktoś przynosi miskę za małą na porcję, pożyczam mu większą. Na razie tylko dwóch mi nie oddano.",
        "worry":"Podliczam, ile idzie na sól. Jeszcze jedna podwyżka i będę musieć dawać do kotła mniej. Będą się krzywić przy każdej łyżce."}},
    {"id":"villager_soap", "lines":{
        "life":"Warzę mydło. U mnie nic się nie marnuje, nawet popiół po gotowaniu. Tylko zapach trudno z czegokolwiek wyprać.",
        "worry":"Syn chce przejąć robotę przy kotle, a bez rękawic pcha się wszędzie. Jedno porządne oparzenie nauczy go więcej od moich kazań. {n:Wolałbym|Wolałabym} do tego nie dopuścić."}},
]

REFUGEE_PROFILES = [
    {"id":"refugee_netmaker", "lines":{
        "start":"Przepraszam, masz może kawałek chleba? Od rana tylko zaciskam pas.",
        "story":"Z osady rybackiej pod Słonogrodem. Syn zarzucał sieci, ja je {n:łatałem|łatałam}. Kiedy przy brzegu zaczęli się zbierać umarli, spuściliśmy łódź po ciemku. Zabraliśmy więcej sąsiadów niż wioseł.",
        "where":"Chcę znaleźć ludzi, którym przyda się ktoś do łatania sieci. Syn umie pływać po ciemku, ale {n:obiecałem|obiecałam} mu, że nie będzie musiał znowu wypływać nocą.",
        "gates":"Jeśli Wrota da się zamknąć, może wreszcie przestaniemy uciekać po ciemku. Niczego więcej od tych, co do nich idą, nie chcę.",
        "gates_closed":"Słyszę, że Wrota zamknięte. Syn już pyta, jak się dostać do naszej łodzi. Pytam rybaków, czy ktokolwiek zawijał ostatnio do tamtego brzegu.",
        "where_closed":"Najpierw chcę zarobić na drogę, łatając sieci. Syn chce wracać zaraz, ale nie zabiorę go na tamten brzeg bez wieści od rybaków."}},
    {"id":"refugee_midwife", "lines":{
        "start":"Jeśli masz coś do jedzenia, odkupić nie mogę. Mogę się odwdzięczyć przy opatrunku.",
        "story":"Z rozrzuconych gospodarstw nad Kalvethem. {n:Chodziłem|Chodziłam} od domu do domu przy porodach. Pewnej nocy gospodyni kazała mi wziąć niemowlę i iść do sąsiadów. Do dziś nie wiem, co zobaczyła w drzwiach.",
        "where":"Szukam miejsca z ciepłą izbą dla dziecka, które {n:wyniosłem|wyniosłam} znad Kalvethu. Jak ktoś potrzebuje pomocy przy chorych, chętnie odpracuję nocleg.",
        "gates":"Zamknięcie Wrót dałoby mi odwagę posłać kogoś po matkę tego dziecka. Teraz nawet nie mam kogo poprosić, żeby poszedł nad rzekę.",
        "gates_closed":"Skoro Wrota zamknięte, może ktoś zdecyduje się wyruszyć nad Kalveth. Chcę posłać wiadomość do matki dziecka, które stamtąd {n:wyniosłem|wyniosłam}.",
        "where_closed":"Na razie zostanę z dzieckiem znad Kalvethu. Jak znajdę wóz jadący w tamtą stronę, wyślę list do jego matki."}},
    {"id":"refugee_miller", "lines":{
        "start":"Masz może coś, czego nie trzeba gotować? Nie mam gdzie rozpalić ognia.",
        "story":"Z młyna pod Lipowym Gajem. Gdy ludzie zaczęli schodzić się za palisadą, {n:woziłem|woziłam} im zapasy. Któregoś dnia {n:wróciłem|wróciłam} po ostatni worek i {n:zobaczyłem|zobaczyłam}, że ktoś chodzi po młynie. Mój brat nie żył od zimy, a to był jego krok.",
        "where":"Umiem obsłużyć żarna. Jeśli ktoś mnie przyjmie do pracy, zostanę gdziekolwiek. Byle drzwi dało się zamknąć od środka.",
        "gates":"Kiedyś się {n:modliłem|modliłam} o ich zamknięcie. Dzisiaj wystarczy mi noc, podczas której nie będę słyszeć, jak brat chodzi pod oknem.",
        "gates_closed":"Podobno Wrota zamknięte. {n:Chciałbym|Chciałabym} wierzyć, że brat wreszcie odpoczywa. Do młyna i tak nie mam siły zajrzeć.",
        "where_closed":"Szukam pracy przy żarnach. Ludzie mówią, że teraz można myśleć o powrocie, ale ja {n:wolałbym|wolałabym} pracować w cudzym młynie."}},
    {"id":"refugee_carrier", "lines":{
        "start":"Od dwóch dni idę pieszo. Gdyby znalazł się choć kęs na drogę, wystarczy.",
        "story":"Spod Gravefell. {n:Przewoziłem|Przewoziłam} ludzi na zachód, dopóki most trzymał. Ostatnim razem zwalił się pod pustym wozem. Od tamtej pory liczę przebytą drogę po dziurach w podeszwach.",
        "where":"Szukam karawany, która przyjmie mnie do pracy. Umiem obchodzić się z końmi. Pojadę, dokąd jedzie pierwsza, która mnie zechce.",
        "gates":"Samo zamknięcie Wrót nie postawi mostów. Ale może ludzie odważą się znów po nich chodzić, kiedy ktoś je odbuduje.",
        "gates_closed":"Pytam woźniców, czy po zamknięciu Wrót jest już jakiś objazd pod Gravefell. Z tego, co mówią, najpierw trzeba będzie naprawić drogi.",
        "where_closed":"Pojadę z karawaną, która dowozi drewno i żelazo do zniszczonych osad. Po zamknięciu Wrót przyda się ktoś do wożenia materiałów."}},
    {"id":"refugee_dyer", "lines":{
        "start":"Przepraszam, że zaczepiam. Pieniądze, które {n:miałem|miałam} na drogę, skończyły się przed jedzeniem.",
        "story":"Z Vanziru. Mieliśmy farbiarnię niedaleko nabrzeża. Kiedy po kolejnej nocy przy bramie zaczęto zbijać nosze z desek, siostra powiedziała, że albo jedziemy razem, albo zabiera mnie siłą.",
        "where":"Siostra znalazła kogoś, kto pożyczy nam kocioł. Może zaczniemy znowu farbować płótno. Tyle że najpierw musimy mieć co włożyć do środka.",
        "gates":"Siostra obiecuje, że w dzień ich zamknięcia ufarbuje pierwszą partię za darmo. Nie wiem, czy pamięta, ile kosztuje porządny błękit.",
        "gates_closed":"Wrota zamknięte, więc siostra chce dotrzymać słowa. Pierwsze płótno ufarbujemy komuś za darmo. Nawet jeśli na błękit nas nie stać.",
        "where_closed":"Myśleliśmy, że wrócimy do farbiarni w Vanzirze. Ale ktoś już nam tu pożyczył kocioł. Zostaniemy chociaż do pierwszej wypłaty."}},
    {"id":"refugee_beekeeper", "lines":{
        "start":"Masz coś do zjedzenia? Z całego tobołka został mi kawałek wosku. Nawet nie ma na czym zapalić knota.",
        "story":"Ze wschodnich rubieży Galithii. {n:Miałem|Miałam} ule za sadem. Kiedy pszczoły przestały wracać, winą {n:obarczyłem|obarczyłam} dym z palonych gospodarstw. Następnego dnia trzeba było uciekać i z naszego.",
        "where":"Poszukam pracy tam, gdzie są sady i ktoś potrzebuje opieki nad ulami. Nawet jeden rój wystarczy, żeby zacząć od nowa.",
        "gates":"Nie wiem, co się stanie z sadami, kiedy Wrota się zamkną. Ale {n:chciałbym|chciałabym} kiedyś wrócić i zobaczyć, czy znów zawiążą owoce.",
        "gates_closed":"Wrota zamknięte, a mnie wciąż się śni tamten sad. Spytam ludzi wracających ze wschodu, czy po drodze widzieli kwitnące drzewa.",
        "where_closed":"Jednej nocy nie odbuduje się pasieki. Jeśli dostanę rój, postawię ul tu, gdzie ludzie pozwolili mi zostać."}},
    {"id":"refugee_mason", "lines":{
        "start":"Od rana szukam pracy. Jeśli masz jedzenia na zbyciu, dziś już nie będę wybrzydzać.",
        "story":"Z Walenhall. {n:Naprawiałem|Naprawiałam} kamienne schody przy porcie. Gdy ulice zapełniły się ludźmi uciekającymi ze wschodu, właściciel naszego domu zamienił izby w magazyn. Nie {n:miałem|miałam} za co zapłacić za inny dach.",
        "where":"Kiedy mnie ktoś weźmie do układania kamienia, odłożę na własną izbę. Nawet z krzywą podłogą, jeśli nikt mnie z niej nie wyrzuci przed zimą.",
        "gates":"Jeśli je zamkną, ludzie może będą mogli wrócić do domów. A ci, którzy domów już nie mają, będą potrzebować murarzy.",
        "gates_closed":"Cieszę się, że je zamknęli. Mam tylko nadzieję, że ktoś pomyśli o tych, którzy wracają, a w domu zastaną cudzy zamek.",
        "where_closed":"Będę pytać o robotę przy odbudowie. Mogę mieszkać z innymi kamieniarzami, póki nie uzbieram na własny kąt."}},
    {"id":"refugee_scribe", "lines":{
        "start":"Mogę napisać za ciebie list. Za kawałek chleba. Papier mam własny.",
        "story":"Z małej osady przy trakcie ze Słonogrodu. {n:Prowadziłem|Prowadziłam} księgę u przewoźnika. Zimą poznikały wozy, później przestali przychodzić ludzie. Została mi księga pełna nazwisk i skrzynia paczek, po które nikt nie wrócił.",
        "where":"Chcę zarobić na papier, pisząc ludziom listy. A przy okazji wypytam, kto też szedł traktem ze Słonogrodu. Może komuś oddam jeszcze jego paczkę.",
        "gates":"Wiem, jak zapisać czyjeś imię i gdzie go szukać. Jak zamknąć Wrota, nie mam pojęcia. Mogę za to spisać tych, którzy czekają na powrót.",
        "gates_closed":"Teraz kiedy je zamknęli, może ktoś wreszcie pójdzie traktem na wschód. Dopiszę mu do listu, gdzie chowaliśmy nieodebrane paczki.",
        "where_closed":"Chcę spisywać ludzi szukających bliskich. Teraz, po zamknięciu Wrót, będzie komu podać list na wschód. Wreszcie nie zostanie na dnie skrzyni."}},
]

# ================================================================ role ogólne
dlg("role_villager",
    n("start","{greeting}",[
        RUM,
        o("Jak się tu żyje?","life"),
        o("Na co uważać w okolicy?","about"),
        o("[Ogłada] Możemy pogadać z dala od drogi?","secret","oglada>=6",None,True),
        o("Bywaj.","end")], alts=[HERETIC, NIGHT_TIRED], returnText="Rozmówca odkłada to, co trzyma w rękach. „Co jeszcze?”"),
    n("life","„{profile:life}”",[
        o("Co cię teraz najbardziej martwi?","worry"),o("Rozumiem.","start")],
      alts=[("loc:ashdath","„{profile:life} A jeśli masz sprawy przy studni, idź rano. W południe kolejka sięga aż kramów.”"),
            ("loc:granndil","„{profile:life} Wodę bierze się ze strumienia, najlepiej rano, zanim zrobi się gorąco.”"),
            ("loc:walenhall","„{profile:life} W porcie też da się dorobić. Przy rozładunku czasem płacą zbożem.”"),
            ("season:vinri;" + FARMING_VILLAGES,"„{profile:life} Zasiewy już ruszyły. Oby Vinri dała deszcz w porę.”"),
            ("season:pansus;" + FARMING_VILLAGES,"„{profile:life} Teraz jeszcze żniwa. Wszędzie dodatkowe ręce by się przydały.”")]),
    n("worry","„{profile:worry}”",[o("Rozumiem.","start")]),
    n("secret","Rozmówca rozgląda się, po czym nachyla. „Skoro pytasz… {secret}” Prostuje się. „Ale ode mnie tego nie wiesz.”",[o("Nic nie {g:słyszałem|słyszałam}.","start",None,"xp:5")]),
    RUMN, RUMN2, n("about","„{advice}”",[o("Dzięki za radę.","start")]), profiles=VILLAGER_PROFILES)

dlg("role_refugee",
    n("start","„{profile:start}”",[
        o("Weź rację podróżną.","thanks","item:ration;!npcmark:gift","take:ration:1;faith:1;rep:galithia:1;xp:5;npcmark:gift"),
        o("Masz tu kilka talorów. (5 talorów)","coins","gold>=5;!npcmark:gift","gold:-5;faith:1;rep:galithia:1;npcmark:gift"),
        o("Skąd przybywasz?","story"),
        o("Co teraz zamierzasz?","where"),
        o("Trzymaj się.","end")],
      alts=[("npcmark:gift","Poznaje cię i kiwa głową. „Pamiętam, jak mi {g:pomogłeś|pomogłaś}. Dziękuję.”")],
      returnText="„O co jeszcze chcesz zapytać?”"),
    n("thanks","„Dziękuję. Starczy mi na dziś, może i na jutro.”||Chowa rację do tobołka. „Dobrze raz wiedzieć, skąd się weźmie następny posiłek. Dziękuję.”",[o("Trzymaj się.","end")]),
    n("coins","„Dziękuję. Zaraz pójdę spytać, ile chcą za chleb.”||Zamyka dłoń na monetach. „To więcej, niż {n:śmiałem|śmiałam} prosić. Dziękuję.”",[o("Powodzenia.","end")]),
    n("story","„{profile:story}”",[
        o("Co by dla ciebie znaczyło zamknięcie Wrót?","gates","!var:story_ending=1"),
        o("Co dla ciebie znaczy zamknięcie Wrót?","gates","var:story_ending=1"),
        o("Rozumiem.","start")]),
    n("gates","„{profile:gates}”",[o("Rozumiem.","start")],
      alts=[("var:story_ending=1","„{profile:gates_closed}”")]),
    n("where","„{profile:where}”",[o("Powodzenia.","end"),o("Wróćmy do rozmowy.","start")],
      alts=[("var:story_ending=1","„{profile:where_closed}”")]), profiles=REFUGEE_PROFILES)

dlg("role_innkeeper",
    n("start","{greeting} Czego ci trzeba – miski, kufla czy łóżka?||„Siadaj, siadaj! Ogień się pali, piwo się leje.” {greeting}||Wyciera kufel brudną szmatą. „{hello}. Co podać?”",[
        o("Pokój na noc i coś do zjedzenia. (10 talorów)","room","gold>=10"),
        o("Co dziś w kotle?","menu"),
        o("Postaw kolejkę całej sali. (20 talorów)","round","gold>=20","gold:-20",True),
        o("Słychać coś ciekawego?","rumor"),
        o("Co z Olkiem z moczarów?","olek","loc:przylesie"),
        o("Kto tu bywa?","regulars"),
        o("Czego wypatrywać po drodze?","about"),
        o("Bywaj.","end")],
      alts=[("night;fullmoon","{n:Karczmarz|Karczmarka} zasuwa rygiel za twoimi plecami. „Pełnia… W taką noc lepiej siedzieć przy ogniu niż włóczyć się nad wodą. Kuchnia zimna, ale łóżko się znajdzie.”"),
            ("night","{n:Karczmarz|Karczmarka} przeciera oczy. „Kuchnia już zimna, ale łóżko się znajdzie. Wchodź, nie wpuszczaj chłodu.”"),
            ("fullmoon","„Dziś pełnia. Wieczorem lepiej będzie siedzieć przy ogniu niż włóczyć się nad wodą. Co podać?”")], returnText="„Co jeszcze podać?”"),
    n("room","„Pokój na górze, drugie drzwi. Siennik świeży, kołdra bez pcheł – prawie. Kolacja zaraz będzie.”",[
        o("Dziękuję. (Odpocznij)","end","gold>=10","inn:10"),o("Jednak jeszcze nie teraz.","start")],
        alts=[
            ("night", "„Pokój na górze, drugie drzwi. Siennik świeży, kołdra bez pcheł – prawie. Kuchnia już zamknięta, ale dam ci chleb i kawał sera.”"),
        ]),
    n("menu","„Kapuśniak z boczkiem, chleb wczorajszy, ser twardy jak kamień – ale smaczny.”||„Gulasz z dziczyzny. Nie pytaj, z jakiej.”||„Kasza ze skwarkami i piwo. W tych czasach to i tak luksus.”",[o("Brzmi dobrze.","start")]),
    n("round","Sala ryczy z radości, kufle stukają o stoły. Ktoś klepie cię po plecach i nachyla się z cuchnącym piwem oddechem: „Wiesz, co mówią? {rumor}”\n\nInny, przekrzykując wszystkich, dorzuca: „E tam! Lepsze to: {rumor}”",[o("Na zdrowie!","start",None,"xp:10")]),
    n("olek","„Od tygodnia Olek wraca, zanim wystygnie mu zupa. Mówi, że po zmroku z kładki widać same oczy.”",[o("Zajrzę do niego.","start")],
      alts=[("questdone:sq_torfun;flag:torfun_bypass;since:torfun_done<1","„Olek siedzi przy tyczkach do zmroku. Jutro rano ma prowadzić pierwszy wóz.”"),
            ("questdone:sq_torfun;flag:torfun_bypass","„Olek wrócił od strony trzcin. Stamtąd idzie się dłużej. Pierwszy raz od tygodnia muszę odgrzać mu zupę.”"),
            ("questdone:sq_torfun","„Olek znowu wraca po ciemku. {n:Zostawiłem|Zostawiłam} garnek pod pokrywą, niech sobie sam odgrzeje.”")]),
    n("regulars","„Miejscowi przed wieczerzą, wędrowcy po zmroku. Po tych drugich najczęściej trzeba wycierać podłogę.”||„Ci, którzy czekają na przewóz. Z początku pytają tylko o drogę, a po godzinie już się kłócą, którędy bliżej.”||„Po wypłacie przychodzą tu ludzie, którzy cały tydzień pracowali razem. Siadają przy osobnych stołach. Wcale im się nie dziwię.”||„Najdłużej siedzą ci, co czekają na wiadomości. Kufel dawno pusty, a oni wciąż patrzą na drzwi.”",[o("Rozumiem.","start")],
      alts=[("loc:przylesie","„Woźnice, bagniarze, czasem jakiś najemnik. Kapłani przychodzą udawać, że nie piją.”"),
            ("loc:walenhall","„Załogi, tragarze i ludzie, którzy czekają na miejsce na statku. Jak w porcie opóźni się odprawa, brakuje ławek.”"),
            ("loc:ashdath","„Przewodnicy i kupcy. Najdłużej siedzą ci, którzy jeszcze się targują, ile zapłacić za eskortę przez pustynię.”")]),
    RUMN, RUMN2, n("about","„{advice}”",[o("Dzięki za radę.","start")]))

dlg("role_smith",
    n("start","Uderzenia młota cichną. {greeting} Potrzebujesz ostrza czy pancerza?||{n:Kowal|Kowalka} ociera pot z czoła. „{hello}. Tylko szybko, żelazo stygnie.”||„Hm? Klient czy {g:ciekawski|ciekawska}?” {greeting}",[
        o("Czy mogę skorzystać z twojej kuźni?","forge"),
        o(f"Nauczysz mnie fachu? ({lesson_preview('smithing')}, jedna lekcja dziennie)","teach","lesson:smithing:50"),
        o("Nauczysz mnie fachu? (dziś już była lekcja)","tomorrow","lessondone:smithing"),
        o("Gdzie nauczę się kuć coś lepszego?","masters","!npc:durvan_smith_bram"),
        o("Gdzie nauczę się kuć coś lepszego?","bram_masters","npc:durvan_smith_bram"),
        o("Pokażesz mi, jak pokrywać ostrza srebrem?","silver","loc:jondur;!recipe:f_silver_sword|!recipe:f_silver_dagger"),
        # Bram Miedzionity (Durvan) – płatnerz zbrojowni; zadanie „Krwawa żyła” i wzory z Czerwonej Stali
        o("Kujesz z Czerwonej Stali?","bram_red","npc:durvan_smith_bram;!queststarted:sq_red_vein"),
        o("[Krwawa żyła] Mam bryłę z krwawej żyły.","bram_vein","npc:durvan_smith_bram;quest:sq_red_vein;item:red_vein_ore"),
        o("Co z rudą z Kazallachu?","bram_wait","npc:durvan_smith_bram;quest:sq_red_vein;!item:red_vein_ore"),
        o("Co można wykuć podczas Święta Młota?","hammer_offer","npc:durvan_smith_bram;festival:swieto_mlota;!queststarted:sq_ancestors_hammer"),
        o("Chcę dokończyć próbę kowalską.","hammer_materials","npc:durvan_smith_bram;quest:sq_ancestors_hammer=work;!flag:ancestors_stock"),
        o("Wróćmy do kowadła.","hammer_heat","npc:durvan_smith_bram;quest:sq_ancestors_hammer=work;flag:ancestors_stock"),
        o("Czy mój wyrób przeszedł próbę?","hammer_reward","npc:durvan_smith_bram;quest:sq_ancestors_hammer=report"),
        o("Jak idzie robota?","work"),
        o("Co powiesz o mojej broni?","weapon"),
        RUM, o("Bywaj.","end")],
      alts=[("night","{n:Kowal|Kowalka} gasi palenisko. „Na dziś koniec. Ale mów, skoro już jesteś.”"),
            ("npc:durvan_smith_bram;questdone:sq_red_vein","Bram unosi młot na powitanie. „Wozy z Kazallachu znów zjeżdżają do Durvanu. Zbrojownia pracuje, a ja mam czym handlować. Czego ci trzeba?”")], returnText="{n:Kowal|Kowalka} przestawia szczypce. „Jeszcze coś?”"),
    n("forge","„Kowadło stoi przy palenisku, węgla nie żałuj. Masz materiały – kuj. Tylko nie spal mi warsztatu.”",[
        o("[Kuźnia] Do roboty.","end",None,"screen:forge"),o("Może później.","start")]),
    n("silver","{n:Kowal|Kowalka} wskazuje skrzynkę z rudą. „W tutejszych sztolniach obok złota trafia się i srebro. Na klingę jest za miękkie, ale można nim pokryć stal. Przydaje się, gdy z kurhanu wyjdzie coś, co powinno w nim zostać.”",[
        o("Mam rudę. Pokaż mi oba wzory.","start","item:silver_ore","recipe:f_silver_sword;recipe:f_silver_dagger"),
        o("Poszukam rudy w sztolniach.","start")]),
    n("teach","{n:Kowal|Kowalka} mierzy cię wzrokiem, potem wskazuje młot. „Młot prowadzi nadgarstek, nie bark. Pokażę ci, jak poznać po kolorze, kiedy wyjmować stal.”||„Dobra. Najpierw nauczysz się dmuchać miechem, potem trzymać szczypce, a na końcu – może – uderzysz.”",[
        o(f"Zaczynajmy. ({lesson_preview('smithing')}, 2 godziny)","start","lesson:smithing:50","lesson:smithing:4:50"),
        o("Innym razem.","start")]),
    n("tomorrow","„Na dziś dość. Ręka musi zapamiętać, czego się nauczyła. Wróć jutro.”||{n:Kowal|Kowalka} kręci głową. „Jedna lekcja dziennie. Więcej i tak byś nie {g:spamiętał|spamiętała}.”",[o("Dobrze.","start")]),
    # każdy kowal (losowo, ale zawsze ten sam – npcpick) zna jedno źródło receptur; rozmowa odsłania je w oknie kuźni
    n("masters","{n:Kowal|Kowalka} odkłada szczypce. „Na płyty idź do Borna Żelazobrodego w Kazalfell. Rysuje wykroje napierśników i nagolenników, a jak przyniesiesz obsydian, pokaże, jak go osadzić w drenirze. Czerwonej Stali nie zdradzi byle komu – tylko przyjacielowi rodu.”",
        [o("Zapamiętam.","start","forgehint:"+s+";!flag:forgehint_"+s,"flag:forgehint_"+s+";msg:"+FORGE_HINT_MSG) for s in FORGE_HINT_SOURCES]
        + [o("Dzięki.","start","forgehint:"+s+";flag:forgehint_"+s) for s in FORGE_HINT_SOURCES],
      alts=[("forgehint:sun","{n:Kowal|Kowalka} odkłada szczypce. „Słoneczne tarcze i pancerze robią Strażnicy Wydm w Ashdath, z płyt tarczogrzbietów. Starsza Ishara pokaże ci, gdzie je wiercić, jeśli przyniesiesz jej płytę. Tarczogrzbiety żyją na Pustyni Barin-Amal i na Wyspie Thadwen.”"),
            ("forgehint:runes","{n:Kowal|Kowalka} odkłada szczypce. „Runy? Ich znaki spisano w lanarskiej księdze. Szukaj jej u Borna Żelazobrodego w Kazalfell albo w bibliotece Wysokiej Akademii w Elonhall.”"),
            ("forgehint:durvan","{n:Kowal|Kowalka} odkłada szczypce. „Czerwoną Stal kują w Durvanie. Bram Miedzionity ze zbrojowni robi z niej hełmy, nogawice, tarcze, sztylety i topory dla straży murów. Obcym wzorów nie pokazuje, ale słyszałem, że brakuje mu rudy z Kazallachu.”"),
            ("forgehint:silver","{n:Kowal|Kowalka} odkłada szczypce. „W sztolniach Jonduru obok złota trafia się srebro. Tamtejszy kowal pokaże ci, jak pokryć nim stal, jeśli przyniesiesz mu rudę. Przydaje się na to, co wychodzi z kurhanów.”"),
            ("forgehint:zmij","{n:Kowal|Kowalka} odkłada szczypce. „Pancerze z płatków żmijorośli robią w Granndilu. Sołtys Tamir wie, jak je utwardzać, ale powie tylko temu, kto pomoże wsi oczyścić ścieżki z tego zielska.”")]),
    n("bram_masters","Bram odkłada szczypce. „Wytopu Czerwonej Stali uczy dziś Born Żelazobrody w Kazalfell. Durvan długo pilnował tej tajemnicy, ale Żelazobrodzi znają ją od pokoleń, a Born lubi pieniądze. Leje sztaby i kuje z nich miecze i zbroje. My w zbrojowni kujemy resztę: hełmy, nogawice, tarcze, sztylety i topory dla straży murów. Reszty dowiesz się od innych kowali.”",[
        o("Zapamiętam.","start","!flag:forgehint_born|!flag:forgehint_durvan",FORGE_HINT_BORN_DURVAN),
        o("A mnie pokażesz wzory zbrojowni?","bram_red","!queststarted:sq_red_vein"),
        o("Dzięki.","start","flag:forgehint_born;flag:forgehint_durvan")]),
    n("bram_red","Bram stuka szczypcami w hełm na kowadle. Blacha ma barwę zaschniętej krwi. „Wzorów zbrojowni nie pokazuje się obcym. Ale mam kłopot, a kłopot nie wybiera. Od miesiąca z Kazallachu nie przyszedł ani jeden wóz rudy. Sztygar Odrun napisał, że czerwce przy zachodnim szybie poczerniały i że schodzą za nimi niżej. Potem już nic.”\n\n„Zejdź do Wnętrza Żelaznego Wulkanu. Dowiedz się, co się stało z Odrunem, i przynieś mi bryłę z żyły, którą znaleźli. Weź kilof. Jak się sprawisz, pokażę ci wzory i wykuję ci coś z tej rudy.”",[
        o("Zejdę do Kazallachu.","end",None,"quest:sq_red_vein;flag:forgehint_durvan;discover:kazallach;msg:"+FORGE_HINT_MSG),
        o("Czerwce poczerniały? Co to znaczy?","bram_czerwce"),
        o("Nie teraz.","start")],
      alts=[("questdone:sq_ancestors_hammer","Bram stuka szczypcami w hełm na kowadle. Blacha ma barwę zaschniętej krwi. „Pamiętam twoją klamrę. Wzorów zbrojowni nie pokazuje się obcym, ale ty już nie jesteś {g:obcy|obca}. Mam kłopot. Od miesiąca z Kazallachu nie przyszedł ani jeden wóz rudy. Sztygar Odrun napisał, że czerwce przy zachodnim szybie poczerniały i że schodzą za nimi niżej. Potem już nic.”\n\n„Zejdź do Wnętrza Żelaznego Wulkanu. Dowiedz się, co się stało z Odrunem, i przynieś mi bryłę z żyły, którą znaleźli. Weź kilof. Jak się sprawisz, pokażę ci wzory i wykuję ci coś z tej rudy.”")]),
    n("bram_czerwce","„Czerwce jedzą rdzawniki, a rdzawniki rosną tam, gdzie z żyły sączy się żelazo. Im bogatsza żyła, tym ciemniejszy pancerz. Czarne czerwce znaczą krwawą żyłę. Taka trafia się raz na pokolenie.”",[o("Rozumiem.","bram_red")]),
    n("bram_wait","„Bez bryły nie mam z czego lać. Wnętrze Żelaznego Wulkanu jest na północ stąd. Wracaj, kiedy wykujesz bryłę.”",[o("Wrócę z bryłą.","start")],
      alts=[("quest:sq_red_vein=log","„Wnętrze Żelaznego Wulkanu jest na północ stąd. Odrun pisze wszystko w księdze zmian i nie rusza się bez niej. Jeśli coś po nim zostało, to właśnie ta księga.”"),
            ("quest:sq_red_vein=vein","„Odrun wyprowadził ludzi, a wódz Morgrasów siedzi przy żyle?” Bram spluwa w palenisko. „Krew góry, też coś. To ruda. Zejdź na samo dno, weź kilof i przynieś mi bryłę.”")]),
    n("bram_vein","Bram obraca bryłę w dłoniach i długo milczy. Czerwce w szczelinach ruszają się leniwie. „Krwawa żyła… Dziadek mówił, że raz taką widział. Z tego wyjdą dwie sztaby. Jedna pójdzie do zbrojowni, na hełmy dla straży murów. Z drugiej zrobię coś dla ciebie. Co ci wykuć?”",[
        o("Hełm.","bram_done","item:red_vein_ore","take:red_vein_ore:1;give:red_steel_helm:1;complete:sq_red_vein"),
        o("Tarczę.","bram_done","item:red_vein_ore","take:red_vein_ore:1;give:red_steel_shield:1;complete:sq_red_vein"),
        o("Sztylet.","bram_done","item:red_vein_ore","take:red_vein_ore:1;give:red_steel_dagger:1;complete:sq_red_vein"),
        o("Wolę same sztaby. Wykuję coś sam.","bram_done","item:red_vein_ore","take:red_vein_ore:1;give:red_steel_ingot:2;complete:sq_red_vein"),
        o("Jeszcze się zastanowię.","start")],
      alts=[("killed:morgras_chieftain","Bram obraca bryłę w dłoniach. Czerwce w szczelinach ruszają się leniwie. „Krwawa żyła… a wódz Morgrasów leży w ziemi? To Odrun wróci z ludźmi jeszcze przed zimą. Z tego wyjdą dwie sztaby. Jedna pójdzie do zbrojowni, na hełmy dla straży murów. Z drugiej zrobię coś dla ciebie. Co ci wykuć?”")]),
    n("bram_done","Do wieczora Bram nie odchodzi od kowadła. W końcu kładzie przed tobą gotową robotę i rozwija na stole skórę z wykrojami. „Wzory zbrojowni: hełm, nogawice, tarcza, sztylet i topór. Sztab za darmo ode mnie nie dostaniesz, ale kiedy wozy wrócą, będę ich miał więcej na sprzedaż.”",[o("Dziękuję, mistrzu.","start")]),
    n("hammer_offer","„Na Święto Młota kuję z chętnymi klamry do wozów. Wóz ma jeździć, więc każdą najpierw sprawdzamy. Kto przygotuje porządną klamrę, może zabrać Młot Przodków. Przynieś sztabę stali i węgiel.”",[
        o("Podejmę próbę.","hammer_materials",None,"quest:sq_ancestors_hammer"),o("Pomyślę o tym.","start")]),
    n("hammer_materials","„Na klamrę potrzeba jednej sztaby stali i jednego kawałka węgla. Dam ci formę, resztę zrobisz przy kowadle.”",[
        o("[Przygotuj stal i węgiel]","hammer_heat","item:steel_ingot;item:coal;!flag:ancestors_stock","take:steel_ingot:1;take:coal:1;flag:ancestors_stock"),o("Wrócę później.","start")]),
    n("hammer_heat","Miech pomrukuje. „Rozgrzej sztabę do wiśniowej czerwieni. Wtedy wyjmij i uformuj klamrę. Gdy już ją wykujesz, hartuj w oleju. Woda za szybko odbierze żar.”",[
        o("[Kuj, gdy stal zrobi się wiśniowoczerwona]","hammer_quench"),
        o("[Kuj, gdy stal ledwie się zarumieni]","hammer_cold"),o("Odejdź od paleniska.","start")]),
    n("hammer_cold","Młot odbija się od sztaby. „Jeszcze za chłodna. Podaj miech i rozgrzej ją porządnie.”",[o("Rozgrzej stal ponownie.","hammer_heat")]),
    n("hammer_quench","Klamra pasuje do formy. Przy kowadle stoją dwa wiadra. Z wody wystaje kij z nacięciem, a na oleju unosi się ciemny kożuch.",[
        o("[Zahartuj klamrę w oleju]","hammer_reward",None,"flag:ancestors_clasp_forged"),
        o("[Zanurz klamrę w wodzie]","hammer_water")]),
    n("hammer_water","Stal syczy, a krawędzie klamry odginają się od formy. „Tę jeszcze da się naprostować. Rozgrzej ją i spróbujmy znów.”",[o("Wróć do paleniska.","hammer_heat")]),
    n("hammer_reward","Kowal osadza klamrę na próbnej belce i uderza w nią dwa razy. Trzyma. „Taką założę do własnego wozu. A to Młot Przodków. Służył nam przez lata. Niech teraz służy tobie.”",[
        o("[Weź Młot Przodków]","end","quest:sq_ancestors_hammer=report","give:ancestors_hammer:1;complete:sq_ancestors_hammer")]),
    n("work","„Same naprawy. Ludzie łatają stare zamiast kupować nowe – czasy takie.”||„Rano noże, po południu klamry. Wczoraj ktoś przez pół dnia czekał na zwykły zawias.”||„Od trzech dni poprawiam okucia do wozu. Woźnica przysięga, że niczego nie przeładował. Jak zwykle.”||„Najpierw ostrza do pracy, potem ostrza do bitki. Z siekierą ktoś musi jutro zarobić na chleb. Miecz może poczekać.”",[o("Rozumiem.","start")],
      alts=[("loc:zelazny_fort;season:orillan","„Mglistą Przełęcz zasypało. Dobrze, że od Durvanu jeszcze można dowieźć węgiel. Wojsko zamawia groty bez przerwy.”"),
            ("loc:walenhall","„Ostatni statek przywiózł żelazo z Durvanu. Ledwo wystarczy na bosaki, skoble i okucia, które zamówili w porcie.”"),
            ("loc:kazalfell","„Roboty tyle, że co tydzień trzeba dokupić węgla. Jak brakuje żelaza, pytam hutników, kiedy spuszczą następny wytop.”"),
            ("feature:barracks","„Wojsko kupuje groty i podkowy. Za ostatnią partię zapłacili, jak już schodziła z kowadła następna.”||„Z koszar przysłali worek pogiętych klamer. Żadna nie jest taka sama, ale na kwicie wszystkie zapisali jako jedną robotę.”||„Dziś wojsko będzie odbierać zamówienie. Mam nadzieję, że tym razem razem z wozem przyślą też kogoś z sakiewką.”")]),
    n("weapon","{n:Kowal|Kowalka} bierze broń, waży ją w dłoni i ogląda ostrze pod światło. „Nie najgorsza. Zadbana. Sporo już widziała, co?”||„Hm. Hartowanie byle jakie, ale ostrze trzyma. Dbaj o nie, a ono zadba o ciebie.”",[o("Dzięki.","start")],
      alts=[("wield:none","{n:Kowal|Kowalka} patrzy na twoje puste dłonie. „Pokaż mi, czego używasz. Z pustych rąk odczytam tylko odciski.”"),
            ("wieldmat:red_steel","„Czerwona Stal z Durvanu.” {n:Kowal|Kowalka} gwiżdże z podziwem. „Do takiej to ja się nie dotknę, bo jeszcze zepsuję.”"),
            ("wield:bow","{n:Kowal|Kowalka} przesuwa palcem po cięciwie. „Łuku ci nie poprawię, ale groty mogę. Na grubego zwierza bierz szerokie, nie te igły.”"),
            ("wield:crossbow","„Zamek chodzi ciężko.” {n:Kowal|Kowalka} naciska spust i nasłuchuje. „Nasmaruj go, zanim zatnie się w deszczu.”"),
            ("wield:staff","„Kij to kij.” {n:Kowal|Kowalka} stuka paznokciem w drewno. „Okuj go na końcach, to przeżyje jeszcze jedną zimę.”"),
            ("wield:mace,axe","{n:Kowal|Kowalka} ogląda miejsce, gdzie głowica styka się z trzonkiem. „Głowica trzyma się trzonka, ale tu jest rysa. Sprawdzaj ją po każdej walce.”"),
            ("prof:mercenary","„Najemnik, co? Widać po tym, jak trzymasz rękojeść. Ostrze stępione na kościach – nieumarli?” Kiwa głową. „Celuj w stawy.”")]),
    RUMN, RUMN2)

dlg("role_merchant",
    n("start","{greeting} Najlepsze towary w okolicy – no, może jedyne!||„Proszę, proszę, oglądaj! Za oglądanie nie biorę.” {greeting}||{n:Kupiec|Kupcowa} podnosi wzrok znad liczydła. „{hello}. Kupujesz czy sprzedajesz?”",[
        o("Jak idą interesy?","business"),
        o("Skąd bierzesz towar?","goods"),
        o("Co dobrego dziś masz?","special"),
        RUM, o("Bywaj.","end")],
      alts=[("night","{n:Kupiec|Kupcowa} zamyka okiennice. „Zamknięte, zamknięte… no, dla ciebie mogę uchylić. Tylko szybko.”")], returnText="{n:Kupiec|Kupcowa} nie zamyka księgi. „Co jeszcze?”"),
    n("business","„Kiedy karawana wynajmuje eskortę, płacę więcej za dostawę. Klient widzi tylko, że znowu zmieniła się cena.”||„Mam coraz więcej kresek w księdze długów. Niby każda jest coś warta, ale spróbuj taką kreską zapłacić za dostawę.”||„Nieźle. Ludzie w drodze kupują po trochu, za to płacą od razu. Z miejscowymi widuję się częściej, niż widuję ich talory.”||„Szybko schodzi to, co przydaje się w drodze. Resztę trzymam dłużej. Niektóre pakunki znam już po imieniu.”||„Niewiele sprzedaję naraz. Wolę zamówić następną małą partię niż patrzeć, jak wielka moknie mi pod płachtą.”",[o("Rozumiem.","start")]),
    n("goods","„Pytam najpierw u ludzi z okolicy. Jak trzeba czekać na posłańca z zamówieniem, połowa klientów zdąży zmienić zdanie.”||„Jak komuś zostanie płótna albo wosku po robocie, odkupię. Po większy towar trzeba słać zamówienie.”||„Mam paru zaufanych dostawców. Każdą paczkę i tak otwieram przy dostawcy. Raz {n:płaciłem|płaciłam} za towar, a na dnie były dwa kamienie.”||„Czasem ktoś spłaca dług towarem. Gdyby się tak dało płacić posłańcom, rzadziej trzeba by otwierać kasę.”",[o("Rozumiem.","start")],
      alts=[("loc:walenhall;flag:arenda_trail_open","„Sól i płótno dalej biorę ze statków z Atelbornu. Ale od strony Lipowego Gaju znów przyjeżdżają wozy. Łatwiej dostać drewno, odkąd można przejechać przez las.”"),
            ("loc:walenhall","„Sól i płótno biorę ze statków z Atelbornu. Z Durvanu przychodzą zapasy. Jak któryś statek się spóźni, najpierw schodzi prowiant. W porcie ciągle przybywa ludzi.”"),
            ("loc:cienista_skala","„Sól i płótno wożą mi z Graven. Woźnice wracają tam z tym, co kupią u nas albo od ludzi jadących gościńcem z Kazalfell.”"),
            ("loc:marwen","„Prowiant mam od ludzi z okolicznych gospodarstw. Płótno i sól zamawiam w Kaldornie. Czasem idą wozem, czasem łodzią po Nawie.”"),
            ("loc:wyspa_thadwen","„Większe zamówienia biorę z Xulvanu. Jak statek rzuci cumy, noszę skrzynie z nabrzeża, póki jeszcze jest jasno.”"),
            ("loc:graven","„Jedne skrzynie płyną z Elonhall rzeką, drugie przypływają z Winnej Przystani. Po płótno i sól idę na nabrzeże do ludzi, których znam.”"),
            ("loc:atelborn","„Prowiant biorę z Evankanu. Sól i płótno kupuję przy nabrzeżu, kiedy wchodzą statki.”"),
            ("loc:ashdath","„Część kupuję na miejscu. Sól i płótno biorę od karawan z Cienistej Skały. W drodze powrotnej zabierają daktyle i uzupełniają u nas wodę.”"),
            ("feature:port","„Drobiazgi kupuję na miejscu. Po cięższe skrzynie chodzę na nabrzeże, gdy załogi skończą rozładunek.”")]),
    n("special","„Pokażę ci, co zostało. Szukasz czegoś na drogę?”",[o("Rozumiem.","start")],
      alts=[("shopstock:lantern;shopstock:lamp_oil","„Mam latarnię i olej. Jeśli masz jeszcze kawał drogi przed sobą, przydadzą się po zmroku.”"),
            ("shopstock:lantern","„Mam latarnię. Zajrzyj na ladę, pokażę ci ją.”"),
            ("shopstock:ration;shopstock:bandage;shopstock:torch","„Mam racje, bandaże i pochodnie. Weź tyle, żeby ci starczyło do następnej osady.”"),
            ("shopstock:torch","„Pochodnie jeszcze są. Wziąć ci jedną z półki?”"),
            ("shopstock:ration","„Mam racje na drogę. Powiedz, na ile dni ci potrzeba.”")]),
    RUMN, RUMN2)

dlg("role_alchemist",
    n("start","{greeting} Uważaj, czego dotykasz – połowa tych fiolek wybucha.||Pracownia pachnie siarką i miętą. „Nie dotykaj tego zielonego! …Ani tego. Właściwie niczego.” {greeting}||{n:Alchemik|Alchemiczka} nie odrywa wzroku od kolby. „Mów. Słucham. Mniej więcej.”",[
        o("Mogę skorzystać z twojego stołu alchemicznego?","table"),
        o(f"Poproszę o lekcję alchemii. ({lesson_preview('alchemy')})","teach","lesson:alchemy:50"),
        o("Lekcja alchemii – następna jutro.","tomorrow","lessondone:alchemy"),
        o("Skąd brać składniki?","ingredients"),
        o("Czy da się leczyć Piętno żywiołów?","strain"),
        o("Nad czym teraz pracujesz?","project"),
        RUM, o("Bywaj.","end")], returnText="Z kąta słychać, jak woda dochodzi do wrzenia. „Jeszcze coś?”"),
    n("table","„Proszę bardzo. Tylko posprzątaj po sobie i trzymaj siarkę z dala od otwartego ognia.”",[o("[Alchemia] Do pracy.","end",None,"alchemy"),o("Później.","start")]),
    n("teach","„Zacznij od odmierzenia składników. Jeśli wywar zmieni kolor przed dodaniem ostatniej porcji, zdejmij go z ognia. Pokażę ci, jak rozpoznać ten moment.”",[
        o(f"Zaczynajmy. ({lesson_preview('alchemy')}, 2 godziny)","start","lesson:alchemy:50","lesson:alchemy:4:50"),
        o("Innym razem.","start")]),
    n("tomorrow","„Na dziś wystarczy. Wróć jutro, zaczniemy od tego samego wywaru.”",[o("Dobrze.","start")]),
    n("ingredients","„Zioła rosną w dziczy. Mlecznik i zimnicę znajdziesz prawie wszędzie, szarzycę w chłodnych dolinach, a złamaniec tam, gdzie ziemia napiła się krwi.”||„O części bestii pytaj myśliwych. Za zwykłe zioła szkoda mi talorów, skoro mlecznik rośnie tuż za ostatnią zagrodą.”||„Po rzadkie zioła idź do zielarza. Powie ci, gdzie rosną, a przy okazji pokaże, jak je odróżnić od tego, co rosło obok.”",[o("Dzięki.","start")]),
    n("strain","„Jeden od lodu wkładał dłonie do wrzątku i nic nie czuł. Kapłan mu w końcu pomógł. Wcześniej kazał odłożyć czary i porządnie się przespać. Jak już zostanie blizna, zostanie na dobre.”||„Daj sobie kilka dni spokoju od czarów. Jeśli odpoczynek nie wystarcza, zapytaj w świątyni. O stare blizny pytaj, zanim uwierzysz komuś, kto chce ci sprzedać cudowną maść.”",[o("Będę uważać.","start")]),
    n("project","„Płyn, który świeci w ciemności. Chcę, żeby znaki na mapie dało się odczytać przy zgaszonej lampie.”||„Maść na oparzenia ze śluzu wrzątnika. Działa. Śmierdzi jak zdechły pies, ale działa.”||„Suszę mlecznik na trzy sposoby. Chcę wiedzieć, czemu wywar z jednego pęku działa, a z drugiego smakuje jak wilgotne siano.”",[o("Powodzenia.","start")],
      alts=[("npc:vexra","„Udoskonalam proch. Chcę, żeby rusznica odpalała za pierwszym razem, nawet po całym dniu w deszczu. Na razie więcej moknę, niż strzelam.”"),
            ("loc:kaldorn","„Próbuję zrobić opatrunek, który schodzi z rany w jednym kawałku. Straż przynosi mi dość przykładów, jak łatwo zrobić to źle.”"),
            ("loc:durvan","„Robię farbę do znakowania chodników. Ma być widoczna w świetle lampy, nawet kiedy ściany ociekają wodą.”"),
            ("loc:elonhall","„Pracuję nad atramentem do ksiąg. Na razie po latach zostaje po nim plama w kształcie słowa. To jeszcze nie to, czego chce bibliotekarz.”"),
            ("loc:kazalfell","„Szukam fiolek, które przeżyją drogę na wozie. Zeszłej jesieni partia mikstur skończyła się na pierwszym wyboju.”"),
            ("loc:argent","„Sprawdzam, która maść zostaje miękka na mrozie. Trzy słoiki stoją od nocy na parapecie. Jeden już trzeba wydłubywać nożem.”"),
            ("loc:kentrahs","„Próbuję zrobić napar na drogę, który po tygodniu w bukłaku wciąż smakuje jak napar. Przewoźnicy mówią, że dużo wymagam.”"),
            ("loc:xulvan","„Szukam barwnika do boi. Słona woda zmywa mój błękit w trzy dni, a sternicy chcieliby widzieć, gdzie kończy się tor wodny.”"),
            ("loc:wyspa_thadwen","„Pracuję nad olejem do lamp na przystani. Po sztormie trudno odróżnić światła nabrzeża od lamp łodzi, które kołyszą się na fali.”")]),
    RUMN, RUMN2)

dlg("role_herbalist",
    n("start","{greeting} Zioła, maści, napary – czego szukasz?||{n:Zielarz|Zielarka} układa pęki suszu. „{hello}. Jeśli boli, mam coś na to. Jeśli nie boli – też coś mam.”||„Pachnie ci jak las po deszczu? To mięta. Albo moje onuce.” Śmieje się. {greeting}",[
        o("Czego unikać w dziczy?","danger"),
        o("Co dobrze zrobi na rany?","wounds"),
        o("Gdzie szukać rzadkich ziół?","rare"),
        RUM, o("Bywaj.","end")], returnText="Rozmówca odsuwa susz od łokcia. „O co jeszcze chcesz zapytać?”"),
    n("danger","„Pierwszy raz idziesz po zioła? To trzymaj nos z dala od złudokwiatu – jeden mój klient kłócił się potem z własną czapką. I omijaj zastojnicę. Jak zaczniesz kaszleć, będzie za późno.”",[o("Zapamiętam.","start")]),
    n("wounds","„Mlecznik na skaleczenia, zimnica na gorączkę. Bandaż zawsze czysty, inaczej zgnije ci noga, a wtedy żadne zioło nie pomoże.”||„Odpoczynek. Serio. Połowa moich klientów zdrowieje, bo w końcu przestaje biegać po bagnach.”",[o("Dzięki.","start")]),
    n("rare","„Noctusa szukaj na mokradłach. Rośnie choćby na Wiedźmich Torfowiskach, a w Mardanii znajdziesz go w Płaczącym Lesie. Modrzenica kwitnie na Modrych Wzgórzach od Wodnia do Skwarca.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("role_guard",
    n("start","{greeting} Trzymaj broń w pochwie, a nie będzie kłopotów.||{n:Strażnik|Strażniczka} mierzy cię wzrokiem od butów po czubek głowy. „Nowa twarz. Czego?”||„{hello}. Masz jakiś interes czy tylko się gapisz?”",[
        FINE,
        o("Jakie są tu prawa?","laws"),
        o("Spokojnie tu?","calm"),
        o("Gdzie znajdę świątynię albo karczmę?","directions"),
        o("Na co uważać na drodze?","about"),
        o("Kto zna szlak do Grodów Drimharów?","drimhar_trail","loc:zelazny_fort;!discovered:grody_drimharow",once=True),
        o("[Przemytnik] Może zapomnisz, że mnie {n:widziałeś|widziałaś}? ({bribe:40})","bribe","prof:smuggler;heresy>=10;bribe:40","bribe:40;heresy:-15",True),
        o("[Ogłada] {g:Słyszałem|Słyszałam}, że plotki o mnie to bzdury. Prawda? ({bribe:40})","bribe","oglada>=7;heresy>=10;bribe:40;!prof:smuggler","bribe:40;heresy:-10",True),
        RUM, o("Bywaj.","end")],
      alts=[("wanted","{n:Strażnik|Strażniczka} kładzie dłoń na rękojeści. „To ty. {n:Słyszałem|Słyszałam} o tobie. Zapłać grzywnę albo zejdź mi z oczu, póki jestem w dobrym humorze.”"),
            ("heresy>=30","„Stój.” {n:Strażnik|Strażniczka} przygląda się twojemu przedramieniu. „Gadają o tobie w koszarach. Jeden fałszywy ruch i wołam inkwizytora.”"),
            ("night","„Stój! Kto idzie?” {n:Strażnik|Strażniczka} podnosi latarnię. „…Aha. Po nocy się nie włóczy, {g:wędrowcze|wędrowczyni}. Mów, czego chcesz.”")], returnText="{n:Strażnik|Strażniczka} zerka wzdłuż traktu. „Co jeszcze?”"),
    FINE_PAID,
    n("laws","„Magię wolno publicznie rzucać tylko kapłanom ze Znamieniem. Widzę czarownika bez tatuażu – wołam straż świątynną. Kradniesz – idziesz do lochu. Zabijasz – wisisz. Proste.”",[o("Rozumiem.","start")]),
    n("calm","„Od rana skargi na hałas z warsztatu. Niech sobie hałasują. Wolę kowadło od tego, co mnie tu zwykle wołają rozdzielać.”||„Ostatnio po nocy znikają kury. Ślady prowadzą przez płot, a każdy sąsiad ma już własnego podejrzanego.”||„Tutaj tak. Poza osadą idź traktem. Ludzie, którzy prowadzą skrótem za drobną opłatą, czasem wracają sami.”||„Dwie kłótnie o dług i jedna o ławkę na słońcu. Wszystkie pod kontrolą.”||„Na mojej zmianie tak. Jak się ściemni, trzymaj się miejsc, gdzie widać ludzi z daleka.”",[o("Rozumiem.","start")]),
    n("directions","„Świątyni ani karczmy tu nie ma. Kapłana i łóżko znajdziesz w najbliższym mieście.”",[o("Dzięki.","start")],
      alts=[("feature:temple;feature:inn","„Świątynia stoi przy placu – za dnia chodzą tam z koszykami. Karczmę poznasz po dymie z komina i wozach pod ścianą.”"),
            ("feature:temple","„Świątynia stoi przy placu. Karczmy u nas nie ma – nocleg znajdziesz u ludzi, jak zapłacisz.”"),
            ("feature:inn","„Świątyni u nas nie ma, po kapłana trzeba jechać do miasta. Karczmę poznasz po dymie z komina i wozach pod ścianą.”")]),
    n("bribe","{n:Strażnik|Strażniczka} zerka w lewo, w prawo, a monety znikają w {n:jego|jej} rękawicy. „Idź. W raporcie cię nie będzie.”",[o("Jasne.","end")]),
    n("about","„{advice}”",[o("Dzięki.","start")]),
    n("drimhar_trail","„Jedź do Tessedornu i zajdź do koszar nad Estrą. Dagna Klin wyprawia stamtąd patrole na północ i wie, którędy dojść pod grody. Spytaj jej też, kiedy otwierają się szlaki. Zimą nawet nasi tamtędy nie chodzą.”",[o("Spytam Dagny.","start")],
      act="journal:Straż Żelaznego Fortu skierowała mnie do Dagny Klin. W koszarach nad Estrą w Tessedornie mogę ją zapytać o drogę do Grodów Drimharów."),
    RUMN, RUMN2)

dlg("role_priest",
    n("start","Niech {npcgod} ma cię w opiece. W czym mogę pomóc, {g:wędrowcze|wędrowczyni}?||{n:Kapłan|Kapłanka} unosi dłoń w geście błogosławieństwa. „{npcgod} widzi wszystkich, którzy przekraczają ten próg. Mów, dziecko.”",[
        o("Ulecz moje rany. (15 talorów)","healed","gold>=15;!status:grave_scent","gold:-15;heal"),
        o("Oczyść mnie z Piętna żywiołów. (30 talorów)","cleansed","gold>=30;!status:grave_scent","gold:-30;cure"),
        o("Pobłogosław mnie łaską {npcgod_gen}. (15 talorów)","blessed","npcblessing;npcgod;gold>=15;!status:grave_scent","gold:-15;bless"),
        o("Pobłogosław mnie łaską {npcgod_gen}. (40 talorów)","blessed","npcblessing;!npcgod;gold>=40;!status:grave_scent","gold:-40;bless"),
        o("Potrzebuję uzdrowienia i błogosławieństwa.","scent","status:grave_scent"),
        o("Chcę obrać {npcgod} za swojego patrona.","patron","nogod"),
        o("Chcę przejść Próbę Żywiołu i przyjąć Znamię.","initiation","nolicence"),
        o("Naucz mnie inkantacji twojego boga.","end","npclicence","train"),
        o("Proszę o publiczne rozgrzeszenie z oskarżeń o herezję. (50 talorów)","penance","heresy>=20;gold>=50","gold:-50;heresy:-40"),
        o("Opowiedz o swoim bogu.","lore"),
        o("Czy bogowie nas słyszą?","doubt"),
        RUM, o("Bywaj.","end")],
      alts=[("heresy>=30","{n:Kapłan|Kapłanka} nie podaje ci ręki. „Wiem, co mówią o tobie w mieście. Bogowie przyjmują skruchę – ale ja nie jestem bogiem. Mów, czego chcesz.”"),
            ("prof:priest","„{g:Brat|Siostra} w służbie! Witaj w domu {npcgod_gen}. Czego potrzebujesz, {g:kapłanie|kapłanko}?”")], returnText="„Pytaj. Mamy chwilę.”"),
    n("healed","Ciepłe dłonie dotykają ran, a {n:kapłan|kapłanka} mruczy modlitwę. „Rany się zasklepiają. Idź w pokoju – i nie wracaj tak szybko.”",[o("Dziękuję.","start")]),
    n("blessed","{n:Kapłan|Kapłanka} kreśli w powietrzu znak {npcgod_gen}. „Niech prowadzi twoje kroki i odwraca od ciebie ostrza.”",[o("Dziękuję.","start")]),
    n("penance","{n:Kapłan|Kapłanka} kreśli nad tobą znak żywiołu przy wszystkich w świątyni. „Ludzie widzieli, że się {g:ukorzyłeś|ukorzyłaś}. Zapomną szybciej, niż myślisz – o ile nie dasz im nowego powodu.”",[o("Dziękuję.","start")],
      alts=[("var:kainer_debt>=1|status:grave_scent","{n:Kapłan|Kapłanka} kreśli nad tobą znak żywiołu przy wszystkich w świątyni. „Ludzie przestaną szeptać. Ale to, co ciągnie się za tobą od czarnego kamienia, odpokutujesz tylko przy ołtarzu swojego boga – dobą postu i modlitwy.”")]),
    n("scent","{n:Kapłan|Kapłanka} cofa się o krok. „Czuć od ciebie grób. Nie położę na tobie rąk, póki się nie oczyścisz – woda święcona albo pokuta przy ołtarzu twojego boga.”",[o("Rozumiem.","start")]),
    n("cleansed","„Pozwól, że zmyję z ciebie żywioł…” Chłód, potem ciepło, potem nic. „Ciało pamięta, ale już nie płonie. Pamiętaj: magia zawsze ma swoją cenę.”",[o("Dziękuję.","start")]),
    n("patron","„Uklęknij.” {n:Kapłan|Kapłanka} kładzie ci dłoń na głowie. „Od dziś twoja dusza będzie zmierzać ku domenie {npcgod_gen} – o ile wiara będzie silna. Módl się przy ołtarzach, a gdy przyjdzie Ostatnia Podróż, światło twojego boga będzie bliżej.”",[
        o("Przysięgam.","start",None,"setgod:@npc;faith:15"),o("Muszę to przemyśleć.","start")]),
    n("lore","{npcgoddesc}",[o("Rozumiem.","start")]),
    n("doubt","{n:Kapłan|Kapłanka} milczy chwilę. „Słyszą. Ale bogowie odeszli z tego świata przez Wrota pod koniec Pierwszej Ery, po Wojnie Smoków. Mówimy do nich jak do kogoś w sąsiedniej izbie – nie zawsze odpowiadają, ale zawsze słyszą.”||„Gdyby nie słyszeli, nie byłoby Znamion ani zaklęć. Ale słyszeć to nie to samo, co pomagać. Resztę musimy zrobić sami.”",[o("Rozumiem.","start")]),
    n("initiation","„Najpierw próba, potem przysięga. Znamię dostaniesz na lewym przedramieniu, jeśli wytrzymasz dotyk {npcgod_gen}. Od tej chwili odpowiadasz za to, co robisz tą mocą. Po inne żywioły nie sięgaj. Ofiara wynosi dwieście talorów.”\nDo próby możesz przystąpić od 5. poziomu.",[
        o("Jestem {g:gotów|gotowa}. (200 talorów, poziom 5)","initiated","level>=5;gold>=200;heresy<40","gold:-200;initiate:@npc"),
        o("Jeszcze nie teraz.","start")]),
    n("initiated","Ból jest krótki i oślepiający. Gdy wraca ci wzrok, na przedramieniu krwawi świeży znak. „Wstań, {g:kapłanie|kapłanko}. Już nikt nie nazwie cię heretykiem – dopóki władasz tylko naszym żywiołem.”",[o("Dziękuję.","start")]),
    RUMN, RUMN2)

dlg("role_stablemaster",
    n("start","{greeting} Konie, obrok, juki – wszystko u mnie.||{n:Stajenny|Stajenna} poklepuje gniadosza po szyi. „Spokojnie, mały… {hello}. Szukasz wierzchowca?”||Pachnie sianem i końskim potem. „Uważaj na tego karego, gryzie. Czego trzeba?”",[
        o("Ile za konia?","price","!race:drimhar;!loc:grody_drimharow"),
        o("Jak dbać o konia w podróży?","care","!race:drimhar;!loc:grody_drimharow"),
        RUM, o("Bywaj.","end")],
      alts=[("loc:grody_drimharow;race:drimhar;questdone:sq_skadra","„Skadra ręczy za ciebie. Chodź, pokażę ci mamuta gotowego do drogi.”"),
            ("loc:grody_drimharow;race:drimhar","„O mamucie porozmawiamy, kiedy Skadra da słowo. Obrok mogę ci sprzedać od ręki.”"),
            ("loc:grody_drimharow","„Trzymamy tu mamuty wierzchowe dla Drimharów. Mogę ci sprzedać obrok.”"),
            ("loc:durvan;race:drimhar","„Mamy mamuta z królewskiej hodowli. Pokażę ci go, jeśli masz dość złota.”"),
            ("race:drimhar","{n:Stajenny|Stajenna} zadziera głowę. „{g:Olbrzymie|Olbrzymko}, żaden koń cię nie uniesie. Popytaj o mamuta w Grodach albo w Durvanie.”"),
            ("horse","„Jak się sprawuje twój wierzchowiec? Daj mu czasem marchew, to ci się odwdzięczy.”")], returnText="{n:Stajenny|Stajenna} prowadzi konia za uzdę. „Mów dalej.”"),
    n("price","„Cena zależy od konia. Pokażę ci, co dziś mam. Konno pojedziesz dwa razy szybciej niż na piechotę. Pamiętaj tylko o obroku – zimą i na pustyni koń nie znajdzie trawy.”",[o("Rozumiem.","start")]),
    n("care","„Obrok, woda, odpoczynek. Zimą nie forsuj go na oblodzonych przełęczach. Łatwo wtedy o poślizg i uraz kopyta. A na pustyni bierz dwa razy więcej wody – dla siebie i dla niego.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("role_captain",
    n("start","Kapitan przyciska do skrzyni zawilgły spis ładunku. „Uważaj na linę pod nogami. Nie odbijemy, dopóki nie wyciągną beczki spod pokładu.”||Kapitan portu żuje tytoń i patrzy na morze. „{hello}. Płyniesz gdzieś czy {g:przyszedłeś|przyszłaś} popatrzeć na mewy?”",[
        o("Dokąd można stąd popłynąć?","routes"),
        o("Co leży za Szarym Językiem?","cursed_islands","loc:winna_przystan;!discovered:wyspy_przekletych"),
        o("A pora burz?","storms"),
        o("Bezpiecznie na morzu?","danger","!loc:czarny_brod"),
        o("Bezpiecznie na rzece?","danger","loc:czarny_brod"),
        RUM, o("Bywaj.","end")],
      alts=[("loc:czarny_brod","Kapitan sprawdza zanurzenie łodzi przy nabrzeżu. „Jeśli płyniesz do Elonhall, poczekaj chwilę. Garnizon musi jeszcze zajrzeć do beczek.”")],
      returnText="Kapitan trzyma dłoń na mokrej liście. „Co jeszcze chcesz wiedzieć?”"),
    n("routes","„Spytaj o połączenia przy nabrzeżu. Jeśli jest wolne miejsce, pomogę ci znaleźć załogę, która zabiera pasażerów. Kupcy mają pierwszeństwo, chyba że któryś woli zabrać pasażera niż kolejną beczkę.”",[o("Rozumiem.","start")],
      alts=[
            ("loc:czarny_brod", "„Do Elonhall płyniemy Atherą. Stamtąd można płynąć dalej do Graven. Tylko nie stawiaj pakunków na końcu pomostu. Zabieramy je na pokład dopiero po odprawie.”"),
            ("loc:walenhall", "„Do Durvanu, Atelbornu i Amalren. Jeśli zależy ci na czasie, pytaj, który statek skończył już ładować.”"),
            ("loc:graven", "„W górę rzeki płyniemy do Elonhall. Do Winnej Przystani i Walendornu wyjdziesz morzem. Przed zapłatą upewnij się, dokąd płynie statek.”"),
            ("loc:wyspa_thadwen", "„Stąd pływamy do Xulvanu i do Amalren. Jeśli chcesz się dostać do portów na południowym wybrzeżu, przesiądź się w Xulvanie.”"),
        ]),
    n("cursed_islands","Kapitan rozwija mapę wybrzeża. „Za Szarym Językiem leżą Wyspy Przeklętych. Nawet stąd znajdziesz załogę, która zna przesmyk między skałami i wie, gdzie przybić. Patrz, tu zaznaczę, dokąd płynąć.”",[o("Dzięki za wskazówkę.","start")],
      act="discover:wyspy_przekletych;journal:Kapitan w Winnej Przystani zaznaczył Wyspy Przeklętych na mapie. Z portu można popłynąć prosto na archipelag."),
    n("storms","„W porze Buaana zawsze licz dzień zapasu. Jak wiatr obróci, załoga przeczeka w zatoce.”",[o("Dzięki.","start")],
      alts=[("loc:czarny_brod","„Na Atherze najgorsze są wezbrania. Po ulewie nurt potrafi nieść pnie i gałęzie. Wtedy szukamy miejsca, gdzie można bezpiecznie przybić.”"),
            ("season:buaan","Kapitan pokazuje brodą na chmury. „Właśnie trwa pora Buaana. Licz dzień zapasu. Jak wiatr obróci, załoga przeczeka w zatoce.”")]),
    n("danger","„Na otwartej wodzie pogoda potrafi się zmienić, zanim ląd zniknie z oczu. Jak załoga każe zejść pod pokład, zejdź od razu.”",[o("Rozumiem.","start")],
      alts=[("loc:czarny_brod","„Trzymaj się łodzi i słuchaj przewoźnika. Z brzegu widać wodę, a z dziobu widać jeszcze, gdzie nurt wypchnął mielizny.”"),
            ("loc:walenhall|loc:vanzir","„Przy galithijskim brzegu coś pływa pod wodą. Coś dużego. Rybacy, których znam, nie wypływają po zmroku.”")]),
    RUMN, RUMN2)

dlg("role_trainer",
    n("start","{greeting} Uczę tych, którzy płacą – jedna lekcja dziennie, a im więcej umiesz, tym drożej. Pokażę ci, od czego {n:zaczynałem|zaczynałam}. Dalej trzeba ćwiczyć w drodze.||{n:Nauczyciel|Nauczycielka} zakłada ręce na piersi. „Chcesz się czegoś nauczyć, czy tylko pomachać kijem? Jedna lekcja dziennie, cena rośnie z tym, co już umiesz. Podstawy pokażę, mistrzem zrobi cię dopiero droga.”",[
        *[x for sk,nm in [("melee","Trening walki wręcz"),("ranged","Trening strzelectwa"),("survival","Nauka przetrwania"),("trade","Lekcja handlu i targowania"),("stealth","Nauka skradania")]
           for x in (o(f"{nm}. ({lesson_preview(sk)})","done_"+sk,"lesson:"+sk+":50","lesson:"+sk+":4:50"),
                     o(nm+" – następna lekcja jutro.","tomorrow","lessondone:"+sk))],
        o("Masz jakąś radę za darmo?","advice"),
        o("Bywaj.","end")]),
    n("done_melee","Dwie godziny potu, siniaków i przekleństw. „Dobrze. Lepiej, niż {n:myślałem|myślałam}. Wróć, gdy {g:będziesz chciał|będziesz chciała} więcej.”||„No! Wreszcie coś. Jeszcze kilka lekcji i może przestaniesz się wstydzić.”",[o("Dziękuję.","start")]),
    n("done_ranged","Dwie godziny przy tarczy na sianie. Palce masz otarte od cięciwy, ale ostatnie strzały siedzą blisko środka. „Oddychaj przed strzałem, nie po.”",[o("Dziękuję.","start")]),
    n("done_survival","Dwie godziny za palisadą: ogień z mokrego drewna, węzły, chmury przed deszczem. „Jak zgubisz drogę, najpierw usiądź. Panika chodzi w kółko.”",[o("Dziękuję.","start")]),
    n("done_trade","Dwie godziny przy straganie. {n:Nauczyciel|Nauczycielka} gra kupca, który nie chce zejść z ceny ani o miedziaka. W końcu schodzi o trzy. „Kto pierwszy poda cenę, ten zwykle przegrywa.”",[o("Dziękuję.","start")]),
    n("done_stealth","Dwie godziny skradania się po skrzypiącej podłodze. Za każdym razem, gdy deska trzeszczy, dostajesz kijem w łydkę. Pod koniec kij odzywa się rzadziej.",[o("Dziękuję.","start")]),
    n("tomorrow","„Na dziś wystarczy. Mięśnie muszą zapamiętać, czego się nauczyły – wróć jutro.”",[o("Dobrze.","start")]),
    n("advice","„Nie walcz z trzema naraz. Cofnij się do drzwi, niech podchodzą po jednym.”||„Nieumarłych nie boli – ale nadal muszą widzieć, gdzie idą. Celuj w głowę.”||„Śpij. Zmęczony wojownik to martwy wojownik.”||„Kto atakuje ze skradania, trafia mocniej. Zachodź od tyłu.”",[o("Dzięki.","start")]),
    )

dlg("role_noble",
    n("start","{greeting}||{n:Szlachcic|Szlachcianka} unosi brew, jakby {n:zobaczył|zobaczyła} plamę na kaftanie. „Tak? Czego?”||„Ach, podróżnik.” {n:Szlachcic|Szlachcianka} wącha chusteczkę nasączoną perfumą. „Mów, byle krótko.”",[
            RUM,
            o("Co sprowadza cię w te strony?", "why"),
            o("Jak sprawy w królestwie?","politics"),
            o("[Ogłada] Nawet na tym odludziu od razu można poznać osobę z klasą.", "flatter", cond="oglada>=7", once=True),
            o("Bywaj.","end"),
        ],
      alts=[("level>=8","{n:Szlachcic|Szlachcianka} prostuje się na twój widok. „Wieści o tobie dotarły i tutaj. Ludzie mówią o twoich czynach przy stołach. Czym mogę służyć?”")]),
    n("why","„Interesy. Mój ród ma tu ziemię, którą ktoś musi doglądać.”||„Uciekam od {n:żony|męża}, jeśli musisz wiedzieć.”||„Polowanie. A raczej – udawanie, że poluję, podczas gdy służba robi resztę.”",[o("Rozumiem.","start")]),
    n("politics","„Król lawiruje, rody knują, gildie liczą pieniądze. Jak zwykle.”||„Kto ma zboże, ten rządzi. Wojna na wschodzie podniosła ceny – niektórzy się cieszą.”||„Nie rozmawiam o polityce z obcymi. Za dużo uszu.”",[o("Rozumiem.","start")]),
    n("flatter","{n:Szlachcic|Szlachcianka} śmieje się mimo woli. „Masz język, {g:wędrowcze|wędrowczyni}! Lubię takich ludzi.” Rzuca ci sakiewkę. „Masz – za poprawę humoru.”",[o("Dziękuję, {n:panie|pani}.","start",None,"gold:15")]),
    RUMN, RUMN2)

dlg("role_hunter",
    n("start","{greeting} Tropię zwierzynę, czasem coś gorszego.||{n:Myśliwy|Myśliwa} czyści łuk i nawet nie podnosi wzroku. „Mów cicho. Zwierzyna słyszy dalej, niż myślisz.”||„{hello}. Wracasz z lasu? {g:Widziałeś|Widziałaś} coś?”",[
        o("Co poluje w okolicy?","beasts"),
        o("Nauczysz mnie czytać tropy?","teach","!flag:hunter_lesson"),
        RUM, o("Bywaj.","end")], returnText="{n:Myśliwy|Myśliwa} sprawdza cięciwę. „Słucham.”"),
    n("beasts","„Tutejsza zwierzyna chętnie schodzi z drogi. Najgorzej, jak zaskoczysz coś przy młodych. Wtedy to ty masz zejść z drogi.”||„Coś dwa razy wyczyściło mi sidła, a przynęty nawet nie tknęło. Może konkurencja. Następnym razem poszukam śladów butów.”||„Po ostatniej nocy nie mam już połowy sideł. Jak znajdziesz jedno z zerwaną linką, nie idź za śladem bez broni.”||„Nie stać mnie na zgadywanie po odgłosach. Patrzę, czy ślady drapieżnika przecinają ślady zwierzyny. Jak biegną razem, schodzę im z drogi.”",[o("Rozumiem.","start")],
      alts=[("kingdom:galithia;!var:story_ending=1","„Zwierzyna odeszła daleko od traktu. Kiedy tropy nagle znikają, sprawdzam, czy w ślad za nimi nie idą bose stopy.”||„Przy sidłach zdarza się znaleźć odciski stóp. Nigdy nie zdarzyło mi się przyłapać kogoś, kto grabiłby sidła. Za to jeden taki ślad wyszedł prosto z rozkopanego grobu.”")]),
    n("teach","{n:Myśliwy|Myśliwa} przykuca i rysuje palcem w błocie. „Patrz. Złamana gałązka, ale liście jeszcze zielone – przeszło rano. Odcisk głębszy z przodu, bo biegło. A tu…” Godzinę później wiesz więcej niż rano.",[o("Dziękuję za lekcję.","start",None,"flag:hunter_lesson;skill:survival:2;time:60")]),
    RUMN, RUMN2)

dlg("role_druid",
    n("start","Ziemia słyszy twoje kroki, {g:wędrowcze|wędrowczyni}.||{n:Druid|Druidka} stoi bez ruchu jak drzewo. Dopiero po chwili otwiera oczy. „Długo {g:szedłeś|szłaś}. Las to wie.”||„Cicho. Słuchaj.” Wiatr w gałęziach. „Teraz możesz mówić.”",[
        o("Co mówi ziemia?","earth"),
        o("Kim są druidzi?","druids"),
        RUM, o("Bywaj.","end")], returnText="{n:Druid|Druidka} przymyka oczy. „Mów.”"),
    n("earth","„Że jest zmęczona. Krew wsiąka w nią szybciej niż deszcz.”||„Że idzie zima dłuższa niż inne. Korzenie chowają się głębiej.”||„Że coś na wschodzie gnije. Nawet tutaj czuję to w korzeniach.”",[o("Rozumiem.","start")]),
    n("druids","„Czcimy Pansusa nie w świątyniach, lecz żyjąc z ziemią. Nie jesteśmy panami przyrody. Jesteśmy jej częścią i powinniśmy żyć z nią w zgodzie.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("role_king",
    n("start","„Czego chcesz od korony?”||{n:Władca|Władczyni} przygląda ci się zmęczonym wzrokiem. „Mów. Mam jeszcze trzy audiencje przed wieczerzą.”",[RUM,o("Wybacz, {n:panie|pani}.","end")]),
    RUMN, RUMN2)

dlg("role_bandit", n("start","„Czego?” {n:Zbój|Zbójniczka} bawi się nożem. „Idź swoją drogą, póki możesz.”",[o("Już idę.","end")]))

dlg("role_miner",
    n("start","{greeting}||{n:Górnik|Górniczka} wyciera czarne od pyłu ręce. „Na Pansusa, dzień jasny jak cholera. Czego?”||„Uważaj na głowę – tu wszystko jest za nisko.” {greeting}",[
        o("Jak praca w kopalni?","work"),
        o("Co jest pod ziemią?","deep"),
        RUM, o("Bywaj.","end")], returnText="{n:Górnik|Górniczka} wyciąga z kieszeni knot. „Co jeszcze?”"),
    n("work","„Ciężko. Stropy trzeszczą, pył w płucach, a płacą jak zawsze za mało.”||„Żyła się kończy. Jeszcze rok, może dwa, i trzeba będzie kopać głębiej.”",[o("Rozumiem.","start")]),
    n("deep","„Rdzawniki wyżerają żelazo z ziemi, czerwce wyżerają rdzawniki. A głębiej?” Zniża głos. „Głębiej coś stuka. Jakby ktoś kopał z drugiej strony.”",[o("Brr.","start")]),
    RUMN, RUMN2)

dlg("role_fisher",
    n("start","{greeting}||{n:Rybak|Rybaczka} naprawia sieć, nie przerywając pracy. „Bierze dziś słabo. Może ty mi przynosisz szczęście?”||„{hello}. Ryby nie lubią hałasu, więc mów cicho.”",[
        o("Jak połowy?","catch"),
        o("Co pływa w tych wodach?","water"),
        RUM, o("Bywaj.","end")], returnText="{n:Rybak|Rybaczka} przeciąga sznur przez pętelkę. „Pytaj dalej.”"),
    n("catch","„Marnie. Sieci rwą się na czymś pod wodą.”||„Dobrze! Wczoraj sum długi jak łódka. No, prawie.”||„Woda zimna, ryba głęboko. Trzeba czekać.”",[o("Rozumiem.","start")]),
    n("water","„Przy brzegu drobnica. Jak nagle wyskakuje całą ławicą, poczekaj z wejściem do wody. Coś ją goni.”||„Od tygodnia coś obgryza mi linkę. Złapię, to powiem. Na razie wolę wkładać do wody wiosło niż rękę.”||„Po zmroku nie zaglądam pod łódź. Niejeden twierdził, że słyszał stamtąd swoje imię. Nie muszę wiedzieć, czy kłamali.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

# ================================================================ główny wątek – postacie
accept_letter = "give:courier_letter;flag:got_letter"
COURIER_OPEN = "Parobek z karczmy przyciska szmatę do boku krasnoluda. Woda w misce pod ławą dawno zrobiła się czerwona. Ranny trzyma zapieczętowany list pod koszulą. "
dlg("dlg_courier",
    n("start",COURIER_OPEN + "„Zamknij drzwi. Dopadli mnie na Mglistej Przełęczy. Woźnica z Hondfell wywiózł mnie na południe. Nie wiem, czy dotarli za nami aż tutaj.”",[
            o("Kto cię napadł?", "who", cond="!flag:got_letter"),
            o("[Przytrzymaj opatrunek] Oddychaj. Jestem tu.", "help", cond="!prof:priest;!flag:got_letter"),
            o("[Kapłan] Odsłoń ranę.", "wound", cond="prof:priest;!flag:got_letter"),
            o("Nie mogę teraz zostać.", "end", cond="!flag:got_letter"),
            o("Odejdź.", "end", cond="flag:got_letter"),
        ],
      alts=[("flag:got_letter","Na ławie leży zwinięty bandaż Hadrika."),
            ("loc:walenhall",COURIER_OPEN + "„Dostałem pod Gravefell. W Durvanie wnieśli mnie na statek. Gdyby ktoś w porcie pytał o list, niczego nie {g:widziałeś|widziałaś}.”"),
            ("loc:cienista_skala",COURIER_OPEN + "„Dopłynąłem do Graven. Dopadli mnie dopiero na trakcie stamtąd. Do miasta dowieźli mnie ludzie z wozu. Zamknij drzwi.”"),
            ("loc:granndil",COURIER_OPEN + "„Zajechali mi drogę między Kentrahs a wsią. Uciekłem w las. Ktoś z tutejszych znalazł mnie o świcie. Zamknij drzwi.”")]),
    n("who","„Gdy jeden spadł z konia, drugi przejechał po nim, nawet się nie obejrzał. Tak jeżdżą tylko umarli.” Krasnolud poprawia chwyt na liście. „Hadrik. W Durvanie zapytaj o Thorena. Będzie wiedział, co przekazujesz.”",[
        o("Komu mam oddać list?","letter")]),
    n("help","Pod twoją dłonią przestaje sączyć się krew. Hadrik odzyskuje oddech. „Jeszcze jedno. Widziałem na odpisie z Gravefell oko z trzema kreskami. Thoren je pozna. Zapamiętasz?”",[
        o("Oko z trzema kreskami. Zapamiętam.","letter",None,"flag:hadrik_glyph"),
        o("Podaj mi list.","letter")]),
    n("wound","Spod bandaża ciągnie zimno. Widzisz, że skóra już szarzeje powyżej rany. Zmieniasz opatrunek i Hadrik wreszcie nabiera powietrza. „Oko z trzema kreskami. Tak wyglądał znak na odpisie. Powiedz Thorenowi, zanim reszta się zatrze.”",[
        o("Powiem mu. Kto ma dostać list?","letter",None,"flag:hadrik_glyph")]),
    n("letter","„Król. Falham, jeśli dasz radę dojechać do Durvanu. Inny też się nada, byle otworzył list przy tobie.” Hadrik przyciska pieczęć kciukiem. „Licze szukają klucza, którego nie ma w żadnym skarbcu. Thoren wie dlaczego.”",[
        o("Wezmę list. Nie musisz już go pilnować.","dying","!flag:got_letter",accept_letter)]),
    n("dying","Hadrik rozluźnia palce. Parobek odstawia miskę, czeka chwilę i dopiero wtedy zdejmuje czapkę.",[
        o("[Zamknij Hadrikowi oczy]","end")],
      act="leave;journal:Hadrik z Durvanu zmarł, przekazując mi list o poszukiwaniach piątego klucza."))

dlg("dlg_ladrigal",
    n("start","Król Ligortu siedzi na tronie ze zmęczoną twarzą. Obok szepcze dwóch doradców w futrach. „Mów krótko. Mam na głowie rody, gildie i kapłanów – a teraz jeszcze ciebie.”",[
        o("Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("{g:Słyszałem|Słyszałam} legendę o Równych Żywiołom…","rowni","!queststarted:sq_rowni"),
        o("[Równi Żywiołom] Wszyscy pięciu nie żyją.","rowni_done","quest:sq_rowni;var:rowni_slain>=5"),
        o("[Równi Żywiołom] Jeszcze ich szukam.","rowni_wait","quest:sq_rowni;var:rowni_slain<5"),
        o("Jak sobie radzi Ligort?","realm"),
        o("Wybacz, panie.","end")],
      alts=[("questdone:sq_rowni;flag:rowni_public","Ladrigal odsuwa od siebie kartkę. „Ogłosiliśmy nazwiska i wyrok. Jedni przychodzą stawiać świece, inni do mnie z pytaniem o swoich dziadków.”"),
            ("questdone:sq_rowni;flag:rowni_quiet","„Rodziny przyszły przed świtem. Nikt nie bił w dzwony.”"),
            ("flag:sponsor_ligort","Ladrigal unosi wzrok znad dokumentów. „Znowu ty. Wieści z Elonhall? Mów – tym razem mam czas.”"),
            ("questdone:sq_rowni","Król wstaje, gdy wchodzisz – zaszczyt, którego nie dostępują nawet hrabiowie. „{g:Pogromca|Pogromczyni} Równych Żywiołom. Czym mogę służyć?”")], returnText="Ladrigal zostawia dłoń na poręczy. „Masz jeszcze sprawę do korony?”"),
    n("capital","Ladrigal czyta długo, a doradcy próbują zajrzeć mu przez ramię. Odprawia ich gestem. „Doradcy przekażą rodom to, co sami wymyślą. List zostanie u mnie. Z glejtem trafisz do Akademii, a Ilse będzie wiedziała, kogo wpuścić.” Podaje ci glejt z królewską pieczęcią. „Klucz Pansusa jest bezpieczny w Kaldornie. Ale piąty… Jedź do Elonhall, do Wysokiej Akademii. Magistra Varn zna ruiny Lanarów lepiej niż ktokolwiek. Weź też to – na drogę.”",[
        o("Ruszam natychmiast.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:sponsor_ligort;flag:capital_done;rep:ligort:10")]),
    n("realm","„Ligort jest wielki, ale nie silny. Lasy, bagna i ambicje możnych. Gdy Galithia płonie, każdy lord liczy, ile zarobi na zbożu dla uchodźców.” Wzdycha. „A ja muszę udawać, że tego nie widzę, bo bez nich nie mam armii.”",[o("Rozumiem.","start")]),
    n("rowni","„Pięciu paladynów Erwina. Ogłosili się Równymi Żywiołom i zostali wygnani. Znaleźli w puszczy jaskinię… i wyszli z niej jako upiory. Do dziś błąkają się po Ligorcie: w Wilczych Borach, Hebanowych Moczarach, Kamiennych Ostępach, Złotej Kniei. Piąty – ten od ognia – podobno nie opuszcza jaskini w sercu Bezkresnej Puszczy.” Król patrzy ci prosto w oczy. „Zakończ tę legendę, a korona ci tego nie zapomni.”",[
        o("Przyjmuję to zadanie.","end",None,"quest:sq_rowni;flag:know_rowni_cave"),o("Może później.","start")]),
    n("rowni_wait","„Nie śpiesz się. Czekali trzysta lat, poczekają jeszcze kilka dni.” Król uśmiecha się blado. „Ale nie umieraj – Ligort potrzebuje kogoś, kto skończy, co zaczął.”",[o("Wrócę.","start")]),
    n("rowni_done","Ladrigal słucha twojej relacji do końca. Przy piątym imieniu odkłada pióro i wstaje. „Rodziny proszą o pochówek. Ci, którym Równi Żywiołom zabrali dobytek, proszą, żeby nie bić w dzwony. Pochowam ich tak czy inaczej. Powiedz mi, co mam przy tym powiedzieć.”",[o("Pochowaj ich jawnie. Powiedz ludziom także, za co musieli odejść.","end",None,"flag:rowni_public;complete:sq_rowni"),
        o("Pochowaj ich po cichu. Rodziny dość już przeszły.","end",None,"flag:rowni_quiet;complete:sq_rowni")],
      alts=[
            ("flag:rowny_testimony_fire", "Ladrigal słucha tego, co zapisano w jaskini. „Tamten głos znał imiona ludzi, których zostawili po drodze? Imiona paladynów zna w Ligorcie każde dziecko. Tamtych nikt nie spisał. Mam powiedzieć ludziom także o winach paladynów, czy oszczędzić tego rodzinom?”"),
        ]))

dlg("dlg_falham",
    n("start","Król Galithii, krasnolud o siwej brodzie zaplecionej w warkocze, stoi nad mapą pełną czarnych znaków. Przy kilku szpilkach leżą złożone meldunki. „Kolejny ochotnik? Mów. Krótko.”",[
        o("Niosę list Hadrika. Kurier nie żyje.","capital","quest:main=capital;item:courier_letter"),
        o("Mam Klucz Tigarusa. Idę do Wrót.","gates","quest:main=gates;!flag:falham_aid;has:tigarus_key"),
        o("Co z Lipowym Gajem?","aftermath","flag:ending_chosen;var:story_ending<3"),
        o("Co z naradą królów?","council","var:story_ending=2"),
        o("Jak wygląda wojna?","war"),
        o("Co oznaczają te czarne znaki?","map"),
        o("Wybacz, panie.","end")],
      alts=[("race:dwarf","Falham podnosi wzrok i na moment łagodnieje. „Krew z naszej krwi. Mów, {g:bracie|siostro}.”")], returnText="Falham odsuwa dłonią krawędź mapy. „Mów dalej.”"),
    n("capital","Falham czyta i zaciska pięść tak, że trzeszczy pergamin. „Hadrik był dobrym kurierem. Znałem jego ojca.” Przez chwilę milczy. „Przysięgałem przed Młotem Ostilgara, że Durvan nie upadnie. Ale Durvan to nie wszystko. Jedź do Elonhall – Akademia ma zapiski o Lanarach. Weź ten glejt i złoto. I… dziękuję.”",[
        o("Ruszam.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:sponsor_galithia;flag:capital_done;rep:galithia:10")]),
    n("war","„Wschód i część północnego zachodu – stracone. Słonogród upadł w trzydziestym trzecim. Durvan stoi, Żelazny Fort trzyma przełęcz.” Uderza palcem w mapę. „Ale umarli nie śpią, nie jedzą i nie dezerterują. A moi żołnierze robią wszystkie trzy rzeczy.”",[o("Rozumiem.","start")]),
    n("aftermath","Falham odwraca leżący na mapie meldunek. „Z Lipowego Gaju. Tej nocy po raz pierwszy zdjęli pół warty z palisady. Pierwszy raz od lat nikt ich do tego nie zmuszał.”",
      [o("Oby jutro też mogli.","start")],
      alts=[("var:story_ending=2","Falham odwraca leżący na mapie meldunek. „Z Lipowego Gaju. Warty na palisadzie wciąż podwójne. Ludzie pytają, czy Klucz coś zmienił. Odpowiadam, że jeszcze nie.”")]),
    n("council","Falham stawia łokcie na mapie. „Przywiozę Klucz Vinriego na naradę osobiście. Dopóki się nie zgodzimy, nikt z moich ludzi nie odjedzie z twoim.”",[o("Rozumiem, panie.","start")]),
    n("map","„Czarne krzyże oznaczają osady, które padły. Tu był Słonogród. Tu moja siostra miała dom.” Przesuwa palcem do szpilki z meldunkiem. „A tu Lipowy Gaj. Jeszcze stoi. Co noc proszą o ludzi na wartę.”",[o("Rozumiem, panie.","start")],
      alts=[("var:story_ending=1","„Tu był Słonogród. Każdy czarny krzyż to osada, która padła.” Przesuwa palcem do szpilki. „A tu Lipowy Gaj. Przysłali meldunek, że wreszcie mogą wysłać ludzi do naprawy kładki.”")]),
    n("gates","Falham patrzy na ciebie długo. „Klucz Vinriego noszę od dnia koronacji i nigdy nie czułem, żeby grzał. Twój… pulsuje.” Kładzie ciężką dłoń na twoim ramieniu. „Moi ludzie pilnują palisady Lipowego Gaju. Im pierwszym powiedz, czy Wrota nadal stoją.”",[o("Dziękuję, panie.","end",None,"flag:falham_aid;gold:200;give:healing_potion:3;rep:galithia:10")]))

dlg("dlg_eldric",
    n("start","Eldric XIX w ciężkiej koronie siedzi otoczony doradcami z Rady Złotych Pierścieni. Każdy z nich nosi więcej złota niż król. „Witaj w Elonhall. Mów, zanim Rada znów zacznie się kłócić.”",[
        o("Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("Jak rządzi się Ant-Ryianem?","realm"),
        o("Rada wygląda na… zamożną.","council"),
        o("Wybacz, panie.","end")], returnText="Eldric patrzy na doradców. „Co jeszcze?”"),
    n("capital","Król czyta, a doradcy szepczą coraz głośniej. „Rada nie da wojska – nasza armia nie wychodzi za mury. Ale Akademia jest tuż obok. Idź do Magistry Varn.” Ściszonym głosem dodaje: „I weź to, nim Rada zmieni zdanie.”",[
        o("Dziękuję.","end",None,"take:courier_letter;give:kaldorn_seal;gold:100;flag:sponsor_antryian;flag:capital_done;rep:antryian:10")]),
    n("realm","„Formalnie – ja. W praktyce – Rada Złotych Pierścieni i ci, którzy płacą za eskortę karawan. Poza murami rządzą gobliny i Murahini.” Uśmiecha się gorzko. „Nazwano mnie na cześć ostatniego prawowitego króla. Ironia losu.”",[o("Rozumiem.","start")]),
    n("council","Jeden z doradców chrząka znacząco. Eldric udaje, że nie słyszy. „Zamożną. Tak. Ant-Ryian zawsze lepiej liczył złoto niż żołnierzy.”",[o("Rozumiem.","start")]))

dlg("dlg_keldaros",
    n("start","Młodo wyglądający półelf o zimnych, zielonych oczach siedzi na tronie z ciemnego drewna. Jego strój łączy elfickie i mardańskie zdobienia. „Przybywasz z daleka. Czego chcesz od Mardanii?”",[
        o("Niosę list z Durvanu. Licze szukają piątego klucza.","capital","quest:main=capital;item:courier_letter"),
        o("Jak żyje się elfom i Mardanom?","realm"),
        o("Ty też jesteś półelfem. Jak to jest?","halfelf","race:halfelf;!flag:keldaros_halfelf"),
        o("Wszędzie gość, nigdzie domownik?","halfelf_again","race:halfelf;flag:keldaros_halfelf"),
        o("Wybacz, panie.","end")], returnText="Keldaros odchyla się na krześle. „Słucham.”"),
    n("capital","Keldaros czyta bez wyrazu. „Klucz Tigarusa… Tigarus był bogiem Lanarów i opiekunem tych ziem. Jeśli ktoś ma prawo go szukać, to Mardania.” Uśmiecha się chłodno. „Ale ja jestem królem, nie poszukiwaczem. Jedź do Elonhall, do Akademii. I wróć, gdy {g:będziesz wiedział|będziesz wiedziała} więcej.”",[
        o("Tak zrobię.","end",None,"take:courier_letter;give:kaldorn_seal;gold:120;flag:sponsor_mardania;flag:capital_done;rep:mardania:10")]),
    n("realm","„Przymierze Świtu trzyma. Ja jestem jego dowodem – i dlatego obie strony patrzą na mnie z nieufnością.” Stuka palcami w poręcz. „Elfy widzą we mnie Mardana, Mardanie – elfa. Tylko matka widzi syna.”",[o("Rozumiem.","start")]),
    n("halfelf","Po raz pierwszy w jego oczach pojawia się coś ciepłego. „Wiesz, jak to jest. Wszędzie gość, nigdzie domownik.” Kiwa głową. „Ale to my widzimy, gdzie obie strony kłamią. To przydatne. Pamiętaj o tym.”",[o("Zapamiętam.","start",None,"flag:keldaros_halfelf;rep:mardania:2")]),
    n("halfelf_again","Keldaros unosi kącik ust. „Ale za to widzimy, gdzie obie strony kłamią. Mówiłem ci.”",[o("Pamiętam.","start")]))

dlg("dlg_lenna",
    n("start","Elficka królowa matka, z włosami białymi jak len, przycina róże w ogrodzie pałacu. „Mój syn ma ciężkie serce. Ty też wyglądasz na kogoś, kto niesie za dużo.”",[
        o("Jak wyglądały czasy przed Przymierzem?","past"),
        o("Dlaczego zrzekłaś się korony, pani?","abdication"),
        RUM, o("Bywaj, pani.","end")]),
    n("past","„Paliliśmy ich osady, oni nasze lasy. Każde pokolenie miało swoją wojnę i swoje usprawiedliwienie.” Odkłada nożyce. „Pokochałam mardańskiego króla, bo był pierwszym, który zapytał, ile jeszcze dzieci musi zginąć. Nie znałam odpowiedzi. Nadal jej nie znam.”",[o("Rozumiem.","start")]),
    n("abdication","„Bo elfy żyją za długo, by rządzić ludźmi. Mardanie potrzebowali króla, który zestarzeje się razem z nimi – choć trochę.” Uśmiecha się smutno. „Keldaros zestarzeje się szybciej niż ja. To najcięższa myśl, jaką noszę.”",[o("Przykro mi, pani.","start")]),
    RUMN, RUMN2)

ILSE_BRIEF = "Ilse zdejmuje okulary i przeciera je rąbkiem szaty. „Więc to prawda, co wyczytali w Gravefell… Lanarowie dostali klucz od Tigarusa i zaginęli z nim pod koniec I Ery. Ich miasta leżą pod piaskami Barin-Amal. Pod Martwymi Kotlinami jest jedno z nich – piaskuny krążą tam od stuleci, a to znak, że magia wciąż żyje. Lanarowie zapisywali ważne miejsca na gwiezdnych mapach – układach Wymiarów. Przynieś mi taką mapę.”"
ILSE_KEY = "Ilse długo nie może wydobyć głosu. „Piąty Klucz…” Wyciąga rękę, ale nie dotyka. Wreszcie wyjmuje z szuflady zwój. „Lanarskie zapiski o Wrotach Wymiarów. Ludzie mówią na nie Wrota Śmierci – te otwarte na Rubieżach. Bogowie połączyli nimi swoje domeny ze światem – i przez nie odeszli. Klucz to fragment mocy Tigarusa – osadzony w pieczęci Wrót mógłby je zamknąć. Na jakiś czas. Albo…” Urywa. „Albo możesz zatrzymać go dla królów. Z pięcioma kluczami Twierdzę Arthal da się otworzyć. Nie wiem, co jest gorsze.” Podsuwa ci kamienną oprawę. „Pieczęć Wrót. Jeśli osadzisz w niej Klucz, żar go stopi i przejście się zamknie. Klucza już nie odzyskasz.”"
dlg("dlg_magistra_ilse",
    n("start","Gnomka w okularach z grubego szkła, otoczona stosami zwojów i kawałkami kamieni z wyrytymi znakami. „Tylko niczego nie dotykaj! Te fragmenty pamiętają I Erę. I nie oddychaj na ten zwój. W ogóle oddychaj w drugą stronę.”",[
        o("Przysłał mnie król. Licze szukają piątego klucza.","brief","quest:main=academy"),
        o("Mam gwiezdną mapę Lanarów.","map","quest:main=map_return;item:lanar_star_map"),
        o("Glify w Twierdzy mówią o ostatnim z Burzowych i o Oku. Kto może pomóc?","bormfar_hint","quest:main=bormfar;flag:read_glyphs"),
        o("Biała Pani nie żyje. Ale nie wiem, czego dalej szukać.","bormfar_unread","quest:main=bormfar;!flag:read_glyphs"),
        o("Mam Klucz Tigarusa.","key","quest:main=return_key;item:tigarus_key"),
        o("Gdzie mam szukać mapy?","map_where","quest:main=star_map"),
        o("Biała Pani kazała mi zapytać, kto spisał jej wyrok.","white_answer","flag:white_lady_heard;!flag:ilse_white_record"),
        o("Czy Biała Pani zawarła pakt z Kainerem?","white_pact","flag:ilse_white_record"),
        o("Co z Kluczem po decyzji przy Wrotach?","after","flag:ending_chosen;var:story_ending<3"),
        o("Opowiedz o Lanarach.","lanars"),
        o("Opowiedz o Twierdzy Arthal.","arthal"),
        o("Bywaj.","end")],
      alts=[("var:story_ending=1","Ilse przypina do ściany meldunek z Rubieży. „Wrota zamknięte. Piszę to trzeci raz i trzeci raz nie wierzę. Siadaj. Chcę zapisać, jak to wyglądało.”"),
            ("var:story_ending=2","Ilse układa na stole cztery puste kartki – po jednej dla każdej korony. „Klucz po stronie żywych. Teraz najtrudniejsze: żeby żywi się dogadali.”"),
            ("var:story_ending=3","Ilse nie wstaje zza stołu. „Na Rubieżach nowy licz prowadzi kolumny na zachód. Mówią, że szedł od Wrót.” Patrzy na ciebie długo. „Czego chcesz?”"),
            ("flag:ilse_key","Ilse nie podnosi wzroku znad lanarskich zapisków o Wrotach. „Jeszcze tu jesteś? Wrota same się nie zamkną. …Albo otworzą. Idź już.”"),
            ("flag:map_read","„Skrzydlata Twierdza! Gdybym tylko miała dwadzieścia lat mniej i dwa łokcie więcej wzrostu…” Ilse wzdycha. „{g:Wróciłeś|Wróciłaś} z czymś?”")], returnText="Ilse odsuwa zwój, żeby zrobić miejsce na stole. „Co jeszcze mamy na nim położyć?”"),
    n("brief",ILSE_BRIEF,[
        o("Ruszam do Martwych Kotlin.","end",None,"flag:ilse_briefed;discover:martwe_kotliny;discover:ashdath"),o("Jak przetrwać na pustyni?","desert")],
      alts=[("flag:sponsor_galithia",ILSE_BRIEF+" Zerka na dopisek Falhama. „Na froncie czekają na odpowiedź. Nie każ im czekać dłużej, niż trzeba.”"),
            ("flag:sponsor_antryian",ILSE_BRIEF+" Zatrzaskuje drzwi archiwum. „Eldric kazał wpuścić cię bokiem. Oficjalnie niczego tu nie znaleźliśmy – i niech tak zostanie.”"),
            ("flag:sponsor_mardania",ILSE_BRIEF+" Stuka palcem w pieczęć Keldarosa. „Keldaros chce miejsca przy stole, jeśli znajdziesz Klucz. Zapamiętaj to.”"),
            ("flag:sponsor_ligort",ILSE_BRIEF+" Zakrywa dłonią pieczęć Ladrigala. „Król prosi, żeby rody nie dostały odpisu. Rozumiem go lepiej, niż bym chciała.”")]),
    n("map_where","„Pod Martwymi Kotlinami, w zasypanym mieście. Szukaj kamiennych płyt z wyrytymi gwiazdami – Lanarowie trzymali je w najgłębszych salach, z dala od piasku.” Stuka palcem w mapę. „I weź wodę. Dużo wody.”",[o("Dobrze.","start")]),
    n("desert","„Woda. Dużo wody. Pustynne Elfy z Ashdath sprzedają bukłaki i chusty. W porze Tigarusa nawet nie myśl o wyprawie bez nich. A na piaskuny – woda też działa. Rozmiękają jak babka z piasku.”",[o("Dzięki.","brief")]),
    n("map","Ilse obraca płytę. Wyryte słońce trafia nad samotny ząb skały. „Przytrzymaj ją. Widzisz poprzeczną rysę pod górą? Na moim odpisie jej nie było.”",[
        o("Pokaż mi, gdzie jest to wejście.","whitelady"),o("Porównaj znak ze szkicem Thorena.","whitelady","flag:thoren_glyph","flag:matched_lanar_eye")]),
    n("whitelady","„Strzelisty Wierch. Rysa wypada przy zachodniej ścianie, przy Korytarzu Bogów. Tam szukaj Skrzydlatej Twierdzy.” Ilse przygniata odpis kubkiem. „Morgrasi mówią, że w lodzie wciąż mieszka Biała Pani. Jeśli ją usłyszysz, patrz przede wszystkim pod nogi.”",[
        o("Wyruszam do Skrzydlatej Twierdzy.","end","item:lanar_star_map","take:lanar_star_map;flag:map_read;flag:know_fortress;discover:skrzydlata_twierdza;discover:korytarz_bogow;xp:200")]),
    n("bormfar_hint","„Burzowymi Lanarowie nazywali smoki związane z Buaanem. Ostatni z Burzowych… A więc smok?” Ilse siada ciężko na stosie ksiąg, nie zważając na kurz. „W Aethren pije Bormfar Szalony – jedyny ocalały z wyprawy w Wichrowe Grzbiety. Jeśli ktoś wie, gdzie jest leże, to on. A Oko… jeśli w skarbcu Twierdzy leżał kryształ z wyrytym okiem, to było Oko Lanara. Lanarowie rozmawiali ze smokami przez trzecie oko.”",[o("Idę do Aethren.","end",None,"discover:aethren")],
      alts=[("has:lanar_eye","„Burzowymi Lanarowie nazywali smoki związane z Buaanem. Ostatni z Burzowych… A więc smok?” Ilse siada ciężko na stosie ksiąg, nie zważając na kurz. „W Aethren pije Bormfar Szalony – jedyny ocalały z wyprawy w Wichrowe Grzbiety. Jeśli ktoś wie, gdzie jest leże, to on.” Spogląda na kryształ, który {g:przyniosłeś|przyniosłaś} z Twierdzy. „A to… Oko Lanara. Lanarowie rozmawiali ze smokami przez trzecie oko. Może ty też zdołasz.”")]),
    n("bormfar_unread","Ilse marszczy brwi. „Lanarowie nie budowali hal bez napisów. Przy leżu Białej Pani na pewno coś wyryli – wróć i przepisz glify.” Zastanawia się. „Najstarsze odpisy łączą Twierdzę z Burzowymi, smokami związanymi z Buaanem. Jeśli to prawda, w Aethren pije Bormfar Szalony. Tylko on wrócił z wyprawy w Wichrowe Grzbiety.”",[o("Przepiszę glify i pójdę do Aethren.","end",None,"discover:aethren")]),
    n("key",ILSE_KEY,[
        o("Ruszam do Wrót Wymiarów.","end",None,"flag:ilse_key;flag:know_gates;discover:wrota_wymiarow;discover:rubieze_umarlych;give:wrota_seal;xp:300")],
      alts=[("flag:sponsor_ligort",ILSE_KEY+" Odkłada liścik z Kaldornu pod pusty kałamarz. „Ladrigal prosi, żeby w razie zachowania Klucza zawiadomić go przed rodami. Ja proszę tylko, żebyś przed decyzją {g:pamiętał|pamiętała} o Rubieżach.”"),
            ("flag:sponsor_galithia",ILSE_KEY+" Pokazuje ślad marszu na mapie. „Posłaniec Falhama przywiózł świeży meldunek z Rubieży. Idź od strony palisady Lipowego Gaju – tam cię przepuszczą.”"),
            ("flag:sponsor_antryian",ILSE_KEY+" „Ludzie Eldrica zrobili odpis zwoju, zanim zdążyłam go schować. Rada będzie pytać o Klucz. Niech pyta.”"),
            ("flag:sponsor_mardania",ILSE_KEY+" Podsuwa list spod szkatuły. „Keldaros dalej chce narady. Tylko nie umie powiedzieć, kto będzie trzymał warty na Rubieżach, póki królowie się naradzają.”")]),
    n("white_answer","Ilse odkłada pióro i wyciąga z szuflady pożółkły odpis. „To kopia kopii. Oryginał spisał Lanar, który wykonał wyrok – jej kat. Nasz egzemplarz przywieźli z Ashdath trzysta lat temu. I tylko tę wersję powtarzam studentom od dwudziestu lat.”",[o("Zapisz obie wersje.","start",None,"flag:ilse_white_record")]),
    n("white_pact","Ilse przewraca kartkę odpisu. „Tak stoi w wyroku. Kat tak napisał.” Zamyka teczkę. „Zapytaj mnie jeszcze raz, kiedy znajdziesz coś, czego nie spisał kat.”",[o("Zapamiętam.","start")]),
    n("after","Ilse odsuwa pustą szkatułę. „Miałam tu miejsce na Klucz. Chodź. Zróbmy w niej miejsce na listy od tych, którzy przeżyli.”",[o("Bywaj, Ilse.","end")],
      alts=[("var:story_ending=2","Ilse przysuwa krzesło. „Korony będą cztery. Krzesło przy krótszym boku jest dla ciebie.”")]),
    n("lanars","„Niebieskawa, gadzia skóra i trzecie oko pośrodku czoła – widzieli przepływy energii i rozmawiali ze smokami. Władali wszystkimi pięcioma żywiołami naraz, jako jedyni w dziejach. Ich smoczy jeźdźcy powstrzymali armie Kainera w Wojnie Smoków – i zginęli co do jednego.” Poprawia okulary. „Prawie wszystkie zaklęcia, których uczą dziś świątynie, to ich formuły. Kapłani nie lubią, gdy się o tym mówi.”",[o("Fascynujące.","start")]),
    n("arthal","„Siedziba Kirgona, serce mechanizmu świata. Pogrzebana pod skałami i piaskiem – podobno pod Barin-Amal. Pięć kluczy, po jednym dla każdego z pięciu bogów żywiołów. Cztery noszą dziś królowie jako insygnia. Piąty… no właśnie.”",[o("Rozumiem.","start")]))

dlg("dlg_bormfar",
    n("start","Bormfar rozplata na stole dwa końce przetartej liny. „Jeśli chodzi ci o tamtą wyprawę, siadaj po tej stronie. Stąd widać drzwi.”",[
        o("Postawię ci Błękitnik za szkic drogi do leża.","story","quest:main=bormfar;item:blekitnik;!flag:bormfar_paid","take:blekitnik;flag:bormfar_paid"),
        o("Zapłacę za szkic drogi do leża. (60 talorów)","story","quest:main=bormfar;gold>=60;!flag:bormfar_paid","gold:-60;flag:bormfar_paid"),
        o("Wróćmy do twojego szkicu.","story","quest:main=bormfar;flag:bormfar_paid"),
        o("W Twierdzy wyryli oko z trzema kreskami. Znasz ten znak?","glyph","quest:main=bormfar;flag:read_glyphs"),
        o("[Łowca] Gdzie znaleźliście pierwszy świeży trop?","first_trail","quest:main=bormfar;prof:hunter"),
        o("[Ogłada] Licze szukają tej samej drogi. Pokaż mi, którędy iść.","story","quest:main=bormfar;oglada>=10"),
        o("Co się stało z ludźmi z wyprawy?","scar"),
        o("Innym razem.","end")],
      alts=[("flag:dragon_slain|flag:dragon_defeated_wild_blue_dragon","Bormfar odkłada nóż. „Umarł? Czy przy nim ktoś jeszcze zginął?”"),
            ("flag:dragon_peace","Bormfar składa mapę. „Odleciał? Więc można wrócić z tych gór bez pogrzebu.”"),
            ("flag:pim_delivery;item:blekitnik","Bormfar zerka na butelkę. „Wosk Pima. Po drodze przez Ankandil jeszcze był w porządku?”")],
      returnText="Bormfar przytrzymuje palcem róg mapy. „No więc?”"),
    n("scar","„Zielony Cień zabił moją wyprawę. Błękitnego widziałem, kiedy wracałem sam. Dwa smoki? Czy oczy mnie oszukały? Spytałbym człowieka, który trzymał drugi koniec liny. Gdyby żył.”",[
        o("Pokaż, gdzie go widziałeś. Szukam leża błękitnego.","story","quest:main=bormfar;flag:bormfar_paid"),
        o("Pokaż, gdzie go widziałeś. Szukam leża błękitnego.","price","quest:main=bormfar;!flag:bormfar_paid"),
        o("Zostawię cię w spokoju.","end")]),
    n("price","Bormfar zwija mapę. „O tym, kto zginął, opowiadam za darmo. Drogę rysuję za butelkę Błękitnika albo sześćdziesiąt talorów. Tyle kosztowała mnie lina.”",[o("Rozumiem.","start")]),
    n("first_trail","Bormfar mruży oczy i pierwszy raz patrzy na ciebie uważnie. „Pierwsze świeże bruzdy znaleźliśmy na skalnym progu. Wtedy wszyscy patrzyliśmy pod nogi. Trzeba było spojrzeć w górę.”",[o("Pokaż mi ten próg na szkicu.","story")]),
    n("glyph","Bormfar odwraca mapę. Na odwrocie są trzy węglowe kreski. „To było w lodzie nad wejściem. Myślałem, że to pęknięcie.”",[o("Pokaż gdzie.","story")]),
    n("story","„Trzy doliny na południe od Aethren. Szukasz półki, na której nagle przestaje wiać. Za nią jest lód i rozpadlina.” Przesuwa szkic. „Patrzył mi na czoło. Do dziś nie wiem, czego szukał.”",[
        o("[Weź szkic leża]","end","quest:main=bormfar","flag:bormfar_told;flag:know_lair;discover:wichrowe_grzbiety;give:bormfar_journal")]))

dragon_ready = "quest:main=dragon;!flag:dragon_peace;!flag:dragon_slain;near:blue_dragon"

dlg("dlg_dragon",
    n("start","Smok podnosi łeb. Łuski trzeszczą od wyładowań, a powietrze pachnie burzą. Między jego szponami, na lodzie, żarzy się kawałek metalu. Ogromne oczy skupiają się na tobie – a potem na twoim czole.",[
        o("[Oko Lanara] Dotknij kryształu i przemów myślą.","speak",dragon_ready+";has:lanar_eye"),
        o("Wyciągnij broń.","fight",dragon_ready),o("Wycofaj się powoli.","end")],
      alts=[("flag:dragon_peace","Został tylko wiatr w szczelinie."),("flag:dragon_slain","Na lodzie zastygła smocza krew."),("!near:blue_dragon","Smok jest poza zasięgiem głosu.")]),
    n("speak","Kryształ rozgrzewa się. W twojej głowie rozbrzmiewa głos jak grom w oddali:\n„Słowa Lanarów w twojej głowie. Dawno ich nie słyszałem. Czy wiesz, o co prosisz?”\nSmok przysuwa łapę bliżej rozżarzonego metalu.",[
        o("Przysięgam, że klucz nie trafi do Kainera.","gift_oath"),
        o("W Twierdzy wyryli, że czekasz na tego, kto nosi Oko.","gift_glyph","flag:read_glyphs"),
        o("Bormfar mówił, że patrzyłeś mu na czoło. Szukałeś Oka?","why"),o("Wycofaj się.","end")]),
    n("why","„Każda ich twarz z czasem znika mi z pamięci. Ich ostatnie słowa jeszcze słyszę.” Coś jak westchnienie przechodzi przez jaskinię. „Miałem czekać. Czekałem.”",[o("Przysięgam, że klucz nie trafi do Kainera.","gift_oath")]),
    n("gift_oath","„Przysięga żywego. Lanarowie też przysięgali.” Smok długo patrzy ci w oczy. „Dowiem się, ile była warta, gdy użyjesz Klucza. Oni też prosili, żebym im uwierzył.” Szpon przesuwa Klucz po lodzie w twoją stronę.",[
        o("[Weź Klucz Tigarusa]","flown",dragon_ready+";!item:tigarus_key","flag:dragon_peace;give:tigarus_key;despawn:blue_dragon;xp:1500;journal:Ostatni smok powierzył mi Klucz Tigarusa i odleciał w burzę.")]),
    n("gift_glyph","„Sami to wyryli. Sami kazali mi czekać.” W głosie słychać coś jak śmiech, suchy jak trzask lodu. „Nosisz ich Oko i znasz ich słowa. Tyle mi wystarczy.” Szpon przesuwa Klucz po lodzie w twoją stronę.",[
        o("[Weź Klucz Tigarusa]","flown",dragon_ready+";!item:tigarus_key","flag:dragon_peace;give:tigarus_key;despawn:blue_dragon;xp:1500;journal:Ostatni smok oddał mi Klucz Tigarusa, gdy {g:powtórzyłem|powtórzyłam} słowa z Twierdzy, i odleciał w burzę.")]),
    n("flown","Gdy podnosisz Klucz, smok rozpościera skrzydła. Podmuch rzuca cię na kolana. Przez szczelinę w lodzie widzisz jeszcze błękit w chmurach, potem już tylko burzę.",[o("[Odejdź]","end")]),
    n("fight","Smok wydaje grzmiący ryk. Z jego paszczy sypią się iskry – nie odda tego, czego strzeże.",[o("Do walki!","end",dragon_ready,"provoke:blue_dragon"),o("Odstąp.","end")]))

gate_ready = "quest:main=choice;flag:lich_lord_dead;!flag:ending_chosen;item:tigarus_key"
dlg("dlg_gates",
    n("start","Między bazaltowymi monolitami drga przejście. W progu jest wgłębienie na pieczęć Ilse. Po drugiej stronie ktoś oddycha, choć od Wrót nie czuć powiewu.",[
        o("[Zapieczętuj Wrota] Zużyję Klucz.","seal",gate_ready+";item:wrota_seal"),
        o("[Zachowaj Klucz] O Twierdzy Arthal muszą zdecydować żywi.","keep",gate_ready),
        o("Posłuchaj głosu zza Wrót.","dark",gate_ready),o("Odstąp.","end")],
      alts=[("flag:ending_chosen","Decyzja przy Wrotach już zapadła."),("!flag:lich_lord_dead","Wrota drżą. Morvath wciąż strzeże przejścia.")]),
    n("seal","Żar zaczyna spajać Klucz z pieczęcią. Jeśli puścisz, Klucz przepadnie, a Twierdza Arthal pozostanie zamknięta.",[
        o("[Zamknij Wrota]","end",gate_ready+";item:wrota_seal","take:tigarus_key;flag:ending_chosen;endgame:seal"),
        o("Cofnij rękę.","start")]),
    n("keep","Chowasz Klucz. Przejście pozostanie otwarte. Na zachodzie są cztery korony i każda zechce rozmawiać o tym, co trzymasz.",[
        o("[Odejdź z Kluczem]","end",gate_ready,"flag:ending_chosen;endgame:keep"),o("Zostań przy Wrotach.","start")]),
    n("dark","„W Durvanie mówią, że kiedyś spotkacie się ze swoimi zmarłymi w świetle. Ja mogę otworzyć im drogę dzisiaj. Podaj Klucz.”",[
        o("[Oddaj Klucz Kainerowi]","end",gate_ready,"take:tigarus_key;flag:ending_chosen;endgame:dark"),o("Zostaw mnie.","start")],
      alts=[("var:kainer_blood>=1","„Znam cię. Twoja krew wciąż jest na ołtarzu. Kiedy {g:klękałeś|klękałaś} przed moim kamieniem, {g:prosiłeś|prosiłaś} o coś, czego twoi bogowie nie dali. Teraz możesz dokończyć to, co {g:zacząłeś|zaczęłaś}. Podaj Klucz.”"),
            ("marks>=1","„Pamiętasz zimno w Ostatniej Podróży? To był mój dotyk. Podaj Klucz. Następnym razem nie będziesz szukać powrotu po omacku.”"),
            ("var:kainer_debt>=3","„Tyle razy wracało do mnie twoje wołanie. Teraz ja proszę. Podaj Klucz.”")]))

dlg("dlg_archivist_thoren",
    n("start","Krasnolud w okularach z mosiądzu, z palcami poplamionymi atramentem, nie odrywa pióra od kartki. „Czekam na wieści od kuriera. Jeśli masz dla mnie wiadomość, mów.”",[
        o("Hadrik nie dotarł. Zmarł w karczmie, kiedy oddał mi list.","news","flag:got_letter;!flag:thoren_told"),
        o("Hadrik żył, kiedy go {g:spotkałem|spotkałam}. Leży ranny w karczmie.","alive","!flag:got_letter;flag:hadrik_glyph"),
        o("Hadrik prosił, żebym ci {g:przekazał|przekazała}: oko z trzema kreskami.","glyph","flag:thoren_told;flag:hadrik_glyph;!flag:thoren_glyph"),
        o("Co dokładnie znaleźliście w Gravefell?","gravefell","flag:thoren_told"),
        o("Hadrik dotrzymał słowa do końca.","hadrik","flag:thoren_told;!flag:thoren_condolences"),
        o("[Rozkazy licza] {g:Przyniosłem|Przyniosłam} pergaminy zabrane liczom.","lich_orders","item:lich_orders","lich_orders"),
        RUM, o("Bywaj.","end")],
      alts=[("flag:thoren_told;flag:capital_done","Thoren poprawia okulary. „Dotarł do króla ten list. Dziękuję. Hadrik… byłby rad.”"),
            ("flag:thoren_told","Thoren przesuwa na brzeg stołu odpisy z Gravefell. „Mów. Słucham.”")], returnText="Thoren odkłada pióro na brzeg kałamarza. „Słucham cię.”"),
    n("lich_orders","Thoren układa pergaminy obok poprzednich i wodzi palcem po wijących się literach. „Znowu Rubieże. Znowu Gravefell i drogi na Vanzir.” Przepisuje trasy na czystą kartę. „Odpis pójdzie do Żelaznego Fortu i do króla. Każdy taki rozkaz to jedna zasadzka, w którą nasi już nie wejdą. Archiwum płaci za każdy.”",[o("Przyniosę więcej, jeśli znajdę.","start")],
      alts=[("var:lich_orders_first=1","Thoren rozwija pergamin pod lampą i nagle przestaje oddychać. „Szyfr kapłanów Kainera. Litery wiją się, bo pisano je krwią na zimno.” Pióro zaczyna biec po kartce. „Rozkazy przemarszu: ile szkieletów, którą drogą, kiedy. Podpisane imieniem Morvatha.” Podnosi na ciebie wzrok znad okularów. „Każdy taki pergamin to jedna zasadzka mniej. Przynoś mi wszystkie, jakie znajdziesz – archiwum zapłaci.”"),
            ("var:lich_orders_read>=6","Thoren rozkłada na stole mapę Galithii, poznaczoną już dziesiątkami kresek – każda z innego rozkazu. „Widzisz? Wszystkie drogi prowadzą od Wrót, przez Gravefell, na Vanzir i Lipowy Gaj. Morvath nie rozprasza sił. Zbiera je.” Dopisuje nowe trasy. „Archiwum płaci za każdy rozkaz. Król dostanie tę mapę jeszcze dziś.”")]),
    n("news","Pióro zostawia na kartce kleks. Thoren długo milczy. „Zapiski z Gravefell wskazują, że licze szukają klucza w ruinach Lanarów. Hadrik wiózł to, co zdążyliśmy przepisać. Akademia w Elonhall ma resztę wiedzy.”",[
            o("Zaniosę list królowi.", "start", cond="!flag:capital_done", act="flag:thoren_told"),
            o("Król otrzymał list. Teraz udam się do Akademii.", "start", cond="flag:capital_done", act="flag:thoren_told"),
        ],
      alts=[("flag:capital_done","Pióro zostawia na kartce kleks. Thoren długo milczy. „Zapiski z Gravefell wskazują, że licze szukają klucza w ruinach Lanarów. Hadrik wiózł to, co zdążyliśmy przepisać.” Kiwa głową, gdy mówisz o królu. „Dobrze. Akademia w Elonhall ma resztę wiedzy.”")]),
    n("alive","„Żyje?” Thoren zrywa się od stołu i zaraz siada z powrotem. „Ma przy sobie list z pieczęcią archiwum. Niech oddaje go tylko królowi albo komuś, komu sam zaufa. Wróć do niego, zanim napastnicy znów go znajdą.”",[o("Wracam do niego.","end")]),
    n("glyph","Thoren zatrzymuje rękę nad kałamarzem. „Trzy kreski? Hadrik sam robił ten odpis.” Odtwarza znak na skrawku papieru. „Myślałem, że ten znak przepadł razem z nim.”",[o("Schowaj szkic.","start",None,"flag:thoren_glyph;journal:Thoren rozpoznał znak oka z odpisu Hadrika.")]),
    n("gravefell","„Kamienne tablice, przetłumaczone na pół. Licze nie niszczą archiwów – czytają je. To mnie przeraża najbardziej.” Pociera skronie. „Szukają czegoś starszego niż korony. Czegoś, co Lanarowie ukryli przed własnym bogiem.”",[o("Rozumiem.","start")]),
    n("hadrik","Thoren zdejmuje okulary i długo je czyści. „Był uparty jak skała. Zawsze mówiłem, że to go zabije.” Głos mu drży. „Szkoda, że miałem rację.”",[o("Przykro mi.","end",None,"flag:thoren_condolences;rep:galithia:1",True)]),
    RUMN, RUMN2)

# ================================================================ zadania poboczne – postacie
dlg("dlg_soltys_przylesie",
    n("start","Wójt Bogumił, brzuchaty i spocony, macha do ciebie zza płotu. „Witaj w Przylesiu! Mam nadzieję, że {g:przyszedłeś|przyszłaś} w pokoju, bo kłopotów mamy aż nadto.”",[
        o("Jakie kłopoty?","torfun","!queststarted:sq_torfun"),
        o("Grzbiet jest gotów na pierwszy wóz.","done","quest:sq_torfun=report;flag:torfun_bypass"),
        o("{g:Zabiłem|Zabiłam} torfuny.","done","quest:sq_torfun=report;!flag:torfun_bypass"),
        o("[Torfuny] Jak je najlepiej znaleźć?","hint","quest:sq_torfun=hunt"),
        o("Jak się żyje w Przylesiu?","village"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_torfun;flag:torfun_bypass;since:torfun_done<1","Bogumił liczy tyczki na wozie. „Olek wbija je od rana. Jutro puścimy grzbietem pierwszy wóz.”"),
            ("questdone:sq_torfun;flag:torfun_bypass","Bogumił wykreśla z rachunku trzy tyczki. „Pierwszy wóz wrócił. Olek kazał zamówić jeszcze dwie.”"),
            ("questdone:sq_torfun;since:torfun_done<1","Bogumił liczy na palcach. „Jutro wszyscy bagniarze wracają do kopania. Dziś jeszcze nikt nie chce iść pierwszy.”"),
            ("questdone:sq_torfun","„O, nasz {g:obrońca|obrończyni}! Bagniarze piją za twoje zdrowie co wieczór – a raczej za darmo, na mój koszt.” Wójt się krzywi. „Czym mogę służyć?”")], returnText="Bogumił nadal trzyma rachunek w dłoni. „To co jeszcze ustalamy?”"),
    n("torfun","„Torfuny. W Hebanowych Moczarach zginęło trzech bagniarzy w tym miesiącu. Stoją w bagnie jak pnie oblepione mchem i czekają, aż ktoś podejdzie.” Ociera czoło. „Ubij trzy, a zapłacę z kasy wsi – sto dwadzieścia talorów.”",[
        o("Zajmę się tym.","end",None,"quest:sq_torfun"),
        o("[Ogłada] Sto dwadzieścia za trzy potwory? Trzech bagniarzy już zginęło.","haggle","oglada>=8;!flag:torfun_haggle"),
        o("Zapytam Olka, czy da się obejść legowiska.","hint",None,"quest:sq_torfun"),o("Nie teraz.","start")]),
    n("haggle","Wójt wierci się na ławie. „No… no dobrze. Dołożę czterdzieści z własnej kieszeni. Ale ani słowa żonie.”",[o("Umowa stoi.","end",None,"quest:sq_torfun;flag:torfun_haggle")]),
    n("hint","„Olek Torfiarz wie najlepiej – siedzi w moczarach od świtu. Mówi, żeby podchodzić cicho albo palić. Ja tam się nie znam, ja liczę worki.”",[o("Dzięki.","start")]),
    n("done","„Bogom niech będą dzięki – i tobie! Bagniarze wrócą do pracy, a torf znów pojedzie do miasta.”",[
        o("Proszę bardzo.","end",None,"complete:sq_torfun;stamp:torfun_done"),
        o("A obiecane czterdzieści talorów?","bonus","flag:torfun_haggle")],
      alts=[("flag:torfun_bypass","„Postawimy tyczki przed świtem. Olek sprawdzi, czy wozy zmieszczą się na zakręcie.”")]),
    n("bonus","Wójt wzdycha jak człowiek, któremu wyrywają ząb, i odlicza monety. „Słowo to słowo.”",[o("Dziękuję.","end",None,"complete:sq_torfun;stamp:torfun_done;gold:40;unflag:torfun_haggle")]),
    n("village","„Torf, drewno, trochę zboża. Kupcy przyjeżdżają po torf aż z Kaldornu.” Wzdycha. „A teraz jeszcze uchodźcy ze wschodu. Ludzie dobrzy, ale gęby trzeba wykarmić.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_bagniarz_olek",
    n("start","Mężczyzna po pas w błocie, z łopatą do torfu. „Uważaj, gdzie stawiasz stopy. Torfun ma kilkanaście oczu i widzi każdy ruch. Najlepiej podejść cicho – albo przypalić go ogniem. Choć mokry, pali się jak torf.”",[
        o("Którędy prowadzi suchy grzbiet?","route","quest:sq_torfun=hunt"),
        o("Jak wygląda torfun?","looks"),
        o("Jak się pracuje w moczarach?","work"),
        RUM, o("Dzięki.","end")],
      alts=[("questdone:sq_torfun;flag:torfun_bypass;since:torfun_done<1","Olek ostrzy tyczki siekierą. „Do wieczora wbiję wszystkie. Jutro pierwszy wóz pójdzie grzbietem.”"),
            ("questdone:sq_torfun;flag:torfun_bypass","Olek obiera korę z tyczki. „Pierwszą ktoś ukradł na opał. Druga stoi. Dziś wszyscy wrócili.”"),("questdone:sq_torfun","Olek uśmiecha się szeroko, pokazując brak dwóch zębów. „To ty je {g:ubiłeś|ubiłaś}! Pierwszy raz od miesiąca kopię bez oglądania się za siebie.”")], returnText="Olek opiera łopatę o udo. „Jeszcze coś?”"),
    n("route","Olek kreśli trzonkiem łopaty linię na błocie. „Od wejścia trzymaj się twardej ziemi i odbij na północ do martwej olchy. Od niej idź cicho za drzewami aż do składu torfu. Obejrzyj pryzmę na końcu. Jak któryś torfun cię dostrzeże, wróć do olchy i zacznij od nowa. Muszę wiedzieć, czy bagniarze przejdą tamtędy spokojnie.”",[
        o("Sprawdzę grzbiet.","end","!flag:torfun_route","flag:torfun_route;journal:Od martwej olchy na północ od wejścia przejdź niezauważenie do składu torfu i obejrzyj pryzmę."),
        o("Pamiętam drogę.","end","flag:torfun_route")]),
    n("looks","„Jak stary pień, oblepiony mchem i rzęsą. Tylko oczy ma – małe, czarne, pełno ich. Jak je zobaczysz, to już za późno, bo one widzą ciebie od dawna.”",[o("Brr.","start")]),
    n("work","„Mokro, zimno, plecy bolą. Ale torf się dobrze sprzedaje, a pan wójt płaci uczciwie. Prawie.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_beekeeper_pim",
    n("start","Gnom w pszczelarskim kapeluszu z siatką, opędzający się od roju jak od natrętnych krewnych. „Błękitnik, miód, wosk! A może… {g:przyszedłeś|przyszłaś} pomóc?”",[
        o("Mam płatki z Modrych Wzgórz. Potrzebujesz ich?","q","!queststarted:sq_honey;item:modrzenica_petals>=6"),
        o("W czym pomóc?","q","!queststarted:sq_honey;!item:modrzenica_petals>=6"),
        o("[Miód] Mam płatki modrzenicy.","done","quest:sq_honey;item:modrzenica_petals>=6"),
        o("[Miód] Gdzie dokładnie rośnie modrzenica?","where","quest:sq_honey;!item:modrzenica_petals>=6"),
        o("Co to jest Błękitnik?","mead"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_honey","„Ule pełne, pszczoły szczęśliwe, ja tłusty!” Pim klepie się po brzuszku. „Dla przyjaciela pszczół zawsze znajdzie się kropelka.”")], returnText="Pim odchyla głowę od roju. „Mów, dopóki tu stoję.”"),
    n("q","„Pszczoły padają tej wiosny, a bez nektaru modrzenicy nie będzie Błękitnika. Potrzebuję sześciu płatków z Modrych Wzgórz – wyłożę je w nowych ulach, żeby młode roje poznały zapach. Modrzenica kwitnie od Wodnia do Skwarca. Poza tym zostają same liście.”",[o("Pokaż Pimowi sześć płatków.","done","item:modrzenica_petals>=6","quest:sq_honey"),o("Przyniosę.","end","!item:modrzenica_petals>=6","quest:sq_honey"),o("Nie teraz.","start")]),
    n("where","„Na Modrych Wzgórzach, na stokach od słońca, od Wodnia do Skwarca. Niebieskie kwiatki, małe jak paznokieć. Pszczoły za nimi szaleją – idź za pszczołami!” Zamyśla się. „Tylko nie za tymi, które żądlą.”",[o("Dzięki.","start")]),
    n("mead","Pim podaje ci butelkę. „Podnieś pod światło. Widzisz ten błękit po brzegu? To nektar modrzenicy. Dwa razy mocniejszy od zwykłego miodu. Bormfar Szalony w Aethren pije tylko to – powiada, że przypomina mu smoka.” Chichocze. „Nikt nie wie, co to znaczy.”",[o("Ciekawe.","start")]),
    n("done","Pim ogląda płatki pod światło. „Brzeg jeszcze nie wysechł. Zostaw mi sześć. W zamian dostaniesz trzy butelki i przepis mojej babki na Esencję Nocy.”",[o("[Oddaj sześć płatków]","end","item:modrzenica_petals>=6","take:modrzenica_petals:6;flag:pim_delivery;complete:sq_honey")]),
    RUMN, RUMN2)

dlg("dlg_druid_fenwick",
    n("start","Gnom z brodą zielonkawą od mchu, z kosturem obrośniętym porostami. „Słyszysz? Ziemia tu oddycha. Nie przekraczaj menhirów, jeśli nie chcesz zostać kamieniem.”",[
        o("Co się dzieje za menhirami?","q","!queststarted:sq_menhir"),
        o("[Menhir] Mam odłamek menhiru.","done","quest:sq_menhir;item:menhir_shard"),
        o("[Menhir] Jak pokonać Skamielca?","stone","quest:sq_menhir;!item:menhir_shard"),
        o("Mam ślad po Wojsławie.","wojslaw","flag:wojslaw_clue"),
        o("Opowiedz o druidach.","druids"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_menhir","Fenwick uśmiecha się, a mech w jego brodzie jakby zazielenił się mocniej. „Ziemia cię pamięta. To dobra pamięć.”")], returnText="Fenwick zbiera mech z kostura. „Masz jeszcze pytanie?”"),
    n("q","„Drwal z Grassdren, Wojsław, przekroczył linię menhirów i nie wrócił. Teraz jest Skamielcem – największym, jakiego widziałem. Zabrał ze sobą odłamek świętego kamienia z kręgu. Bez niego magia w Ostępach rozlewa się dalej. Znajdź go w jaskini pod menhirem i odzyskaj odłamek.”",[o("Odzyskam go.","end",None,"quest:sq_menhir"),o("Nie teraz.","start")]),
    n("stone","„Skała nie czuje bólu, ale pęka. Młot i obuch zrobią więcej niż ostrze. I nie stój w miejscu – Skamielec jest wolny, ale jak cię złapie, to już nie puści.”",[o("Dzięki.","start")]),
    n("done","Fenwick wyciąga obie dłonie po odłamek. Przez chwilę coś drży pod twoimi stopami. „Ziemia już się uspokaja. Wojsław… niech mu Pansus da spokój.” Otwiera oczy. „Jest tu księga, którą obiecałem komuś, kto przyniesie odłamek.”",[o("Dziękuję.","end","item:menhir_shard","take:menhir_shard:1;complete:sq_menhir")]),
    n("wojslaw","Fenwick obraca trzonek. „Jego siostra rozpozna nacięcia. Co wiosnę zaznaczał tu, ile urosły jej dzieci. W Grassdren znajdziesz ją przy kuźni.”",[o("Powiem jej, co się stało.","end"),o("Zostawmy to na razie.","end")]),
    n("druids","„Czcimy Pansusa nie w świątyniach, lecz żyjąc z ziemią. Nie jesteśmy panami przyrody. Jesteśmy jej częścią i powinniśmy żyć z nią w zgodzie. A tych, którzy zdradzą ziemię, czeka los Pokutnika.”",[o("Kim był Pokutnik?","penitent"),o("Rozumiem.","start")]),
    n("penitent","„Sprzedał przysięgę kręgu za glejt z Kaldornu. Krąg wydał wyrok, a ziemia go wykonała – palce wrosły mu w korzenie, zanim zdążył uciec. Glejt znaleźliśmy pod głazem. Ręka wystawała jeszcze przez tydzień.” Fenwick wskazuje na pochylony głaz przy ścieżce. „Kłaniaj mu się, przechodząc. Na wszelki wypadek.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

CHIEF_DEAD = "var:slain_bezkresna_puszcza_bandit_leader>=1"
dlg("dlg_forester_liriel",
    n("start","Liriel ściera żywicę z rękawic. „Właśnie wracam z obchodu. Jeśli wybierasz się do lasu, pójdź przed zmrokiem. Na mokrych ścieżkach łatwo zgubić ślad.”",[
        o("Znasz jakieś ścieżki, których nie ma na mapie?","heath","!discovered:wrzosowe_wzgorza"),
        RUM, o("Bywaj.")]),
    n("heath","„Za skrajem puszczy są Wrzosowe Wzgórza. Leśnicy chodzą tamtędy, kiedy chcą zejść do Vindil. Od puszczy czeka cię kawałek bezdroży, ale od strony Vindil jest wydeptana ścieżka. Pokaż mapę, zaznaczę ci oba dojścia.”",[o("Dziękuję.","start")],
      act="discover:wrzosowe_wzgorza;journal:Liriel, leśniczka z Zielonej Grani, zaznaczyła Wrzosowe Wzgórza na mapie. Można tam dotrzeć od strony Bezkresnej Puszczy lub ścieżką z Vindil."),
    RUMN, RUMN2)

dlg("dlg_matron_aelira",
    n("start","Wysoka elfka z łukiem przez plecy przygląda ci się bez mrugnięcia. „Zielona Grań wita gości, którzy szanują las.”",[
        o("Czy las potrzebuje pomocy?","q","!queststarted:sq_lisciopior;!killed:lisciopior;!"+CHIEF_DEAD),
        o("Herszt kłusowników z Bezkresnej Puszczy już nie żyje.","chief_dead","!queststarted:sq_lisciopior;!killed:lisciopior;"+CHIEF_DEAD),
        o("Czy las potrzebuje pomocy?","refuse","!queststarted:sq_lisciopior;killed:lisciopior"),
        o("Ptaki są wolne. Mam też rachunek za pióra.","done","quest:sq_lisciopior=report;flag:poachers_released"),
        o("Kłusownicy nie żyją.","done","quest:sq_lisciopior=report;!flag:poachers_released"),
        o("Muszę ci powiedzieć, że {g:zabiłem|zabiłam} liściopióra.","confessed","quest:sq_lisciopior;killed:lisciopior;!flag:aelira_admitted","flag:aelira_admitted;rep:ligort:-2"),
        o("Czym są liściopióry?","bird"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_lisciopior;killed:lisciopior","Aelira kiwa ci głową, ale nie podchodzi bliżej. „Las pamięta, co dla niego {g:zrobiłeś|zrobiłaś}. Pamięta też resztę.”"),
            ("questdone:sq_lisciopior;flag:poachers_released;race:elf","„Siostrzane dziecko lasu.” Aelira kładzie dłoń na sercu. „Ptaki z twoich klatek śpiewają przy strumieniach. Pierwszy raz od dawna ktoś z miasta przyniósł nam dobrą wieść.”"),
            ("questdone:sq_lisciopior;flag:poachers_released","„{g:Przyjacielu|Przyjaciółko} lasu.” Aelira kładzie dłoń na sercu. „Liściopióry znów śpiewają przy strumieniach.”"),
            ("questdone:sq_lisciopior;race:elf","„Siostrzane dziecko lasu.” Aelira kładzie dłoń na sercu. „Obóz w puszczy zarasta. Ptaki jeszcze go omijają, ale wracają do strumieni.”"),
            ("questdone:sq_lisciopior","„{g:Przyjacielu|Przyjaciółko} lasu.” Aelira kładzie dłoń na sercu. „Obóz w puszczy zarasta. Ptaki jeszcze go omijają, ale wracają do strumieni.”"),
            ("race:elf","„Witaj, siostrzane dziecko lasu.” Matrona kłania się lekko. „Rzadko widuję tu kogoś z naszych, kto przyszedł z miasta.”")], returnText="Aelira czeka, aż odezwiesz się ponownie."),
    n("q","„Kłusownicy w Bezkresnej Puszczy zabijają liściopióry – święte ptaki Pansusa – dla piór. Alchemicy płacą za nie fortunę. Ich herszt rozbił obóz w głębi puszczy.” Jej głos twardnieje. „Skończ to.”",[o("Zajmę się nimi.","end",None,"quest:sq_lisciopior"),o("Nie teraz.","start")]),
    n("chief_dead","Aelira unosi brwi. „Ty? Słyszałyśmy, że w obozie ktoś narobił hałasu.” Przez chwilę milczy. „Herszt to nie wszystko. Jego ludzie i klatki zostali w puszczy. Dokończ, co {g:zacząłeś|zaczęłaś}.”",[
        o("Dokończę to.","end",None,"quest:sq_lisciopior"),o("Jeszcze nie teraz.","start")]),
    n("refuse","Elfka mruży oczy, a jej dłoń wędruje do cięciwy. „Czuję na tobie krew liściopióra. Odejdź, zanim zapomnę o gościnności.”",[o("Odejdź.","end")]),
    n("confessed","Aelira długo milczy. „Wolę to usłyszeć od ciebie niż od kłusowników.” Jej dłoń zostaje na cięciwie. „Pióra z tego ptaka nie trafią do żadnego alchemika. Dopilnuj tego – i dokończ, co {g:obiecałeś|obiecałaś}.”",[o("Dopilnuję.","end")]),
    n("bird","„Ptaki o skrzydłach jak liście buku. Latem wypatruj ruchu między zielonymi liśćmi. Zimą popatrz na suche gałęzie. Liściopiór umie zniknąć w obu.” Spogląda w korony drzew. „Pansus zesłał je, by przypominały, że wszystko wraca. Kto zabija liściopióra, zabija obietnicę.”",[o("Rozumiem.","start")]),
    n("done","„Las ci dziękuje.” Aelira podaje ci płaszcz w barwach mchu. „Weź go – tkały go nasze matki. W lesie nikt cię w nim nie zobaczy, jeśli nie zechcesz.”",[o("Dziękuję.","end",None,"complete:sq_lisciopior")],
      alts=[("flag:poachers_released;killed:lisciopior","Aelira rozpoznaje pieczęć na rachunku. „Ptaki wrócą same. Do człowieka, który za nie płacił, pójdę osobiście.” Podaje ci płaszcz w barwach mchu, nie patrząc ci w oczy. „Umowę wypełniono. Następnym razem spójrz, co siedzi na gałęzi, zanim puścisz cięciwę.”"),
            ("flag:poachers_released","Aelira rozpoznaje pieczęć na rachunku. „Ptaki wrócą same. Do człowieka, który za nie płacił, pójdę osobiście.” Podaje ci płaszcz w barwach mchu. „Weź go. Tkały go nasze matki.”"),
            ("killed:lisciopior","„Umowę wypełniono. Płaszcz ci się należy. Następnym razem spójrz, co siedzi na gałęzi, zanim puścisz cięciwę.”")]),
    RUMN, RUMN2)

dlg("dlg_vexra",
    n("start","Gnomka z mosiężną protezą zamiast lewej dłoni. Proteza cicho tyka. „Szybko, czas to proch. Kupujesz, sprzedajesz, czy masz coś ciekawego?”",[
        o("[Alchemia] Chcę porozmawiać o nauce.","@role_alchemist"),
        o("Szukasz czegoś?","q","!queststarted:sq_vexra"),
        o("Mam składniki. Gdzie zrobisz próbę?","test","quest:sq_vexra;item:wrzatnik_glands>=3;item:migotnik_bladder>=3"),
        o("Jak poszła próba?","after","questdone:sq_vexra"),
        o("Co się stało z twoją dłonią?","hand"),
        o("Co sądzisz o Thorgarze?","council"),
        o("Co tak huczy pod Trzema Gardłami?","powdermaster_rumor","!flag:powder_workshop_found;!flag:powder_workshop_hint"),
        o("Bywaj.","end")],
      alts=[("prof:alchemist","Vexra mruży oczy na widok twoich poplamionych palców. „Alchemik! Wreszcie ktoś, kto nie pyta, czemu wszystko tu dymi. Mów.”")], returnText="Vexra przytrzymuje butelkę mosiężną dłonią. „Jeszcze jedna rzecz?”"),
    n("q","„Owszem. Pracuję nad kapsułką, która wybucha z opóźnieniem. Potrzebuję trzech gruczołów szyjnych wrzątnika i trzech pęcherzy gazowych migotnika. Bagna Ligortu albo Galithii – tam ich pełno.”",[o("Przyniosę.","end",None,"quest:sq_vexra"),o("Nie teraz.","start")]),
    n("hand","Vexra unosi protezę, a mosiężne palce zginają się z brzękiem. „Eksperyment. Udany, tylko trochę za wcześnie.” Uśmiecha się szeroko. „Ta jest lepsza. Nie poci się i nie boi ognia.”",[o("Rozumiem.","start")]),
    n("powdermaster_rumor","Iskra przestaje obracać fiolkę. „Za równy huk jak na osuwisko. Dawnego mistrza rusznikarskiego wygnali stąd za kradzież szkiców zamka. Pasterze mówili, że po strzałach widzieli dym między skałami na północnym zachodzie. Jeśli wciąż tam pracuje, to pewnie strzela z tej swojej rusznicy.”",[
        o("Zapamiętam.","start",None,"flag:powder_workshop_hint;journal:Iskra słyszała o strzałach i dymie w północno-zachodniej części Trzech Gardeł.")]),
    n("test","Vexra dzwoni mosiężnym palcem o fiolkę. „Przy starej sztolni echo da mi znać, czy pękła zatyczka. Pójdę tam sama i nikt nie musi o niczym wiedzieć. Chyba że wolisz tłumaczyć się Thorgarowi.”",[
        o("Zrób próbę po cichu, przy starej sztolni. (Oddaj składniki)","after","quest:sq_vexra=report;item:wrzatnik_glands>=3;item:migotnik_bladder>=3","take:wrzatnik_glands:3;take:migotnik_bladder:3;flag:vexra_private;time:60;complete:sq_vexra"),
        o("Filipus załatwi pusty plac. Thorgar pójdzie z nami. (Oddaj składniki)","after","quest:sq_vexra=report;flag:thorgar_warning;flag:filipus_mediation;item:wrzatnik_glands>=3;item:migotnik_bladder>=3","take:wrzatnik_glands:3;take:migotnik_bladder:3;flag:vexra_supervised;time:60;complete:sq_vexra"),
        o("Wcześniej porozmawiam z Thorgarem i Filipusem.","end")]),
    n("after","Po próbie Vexra kładzie na stole pękniętą kapsułkę. „Zadziałała. Thorgar poczuł drganie pod nogami. Chce przejść z lampą wzdłuż stropu.”",[o("Bywaj, Vexro.","end")],
      alts=[("flag:vexra_supervised","Po próbie Vexra kładzie na stole pękniętą kapsułkę. „Dziewięć uderzeń serca. Thorgar policzył osiem, Filipus pogubił się po trzech. Plac nadal w jednym kawałku.”")]),
    n("council","„Thorgar? Stary kret. Blokuje każdy nowy wykop, bo boi się, że coś wybuchnie.” Wzrusza ramionami. „A wybuchnie! Ale taki jest postęp.”",[o("Rozumiem.","start")]))

dlg("dlg_powder_workshop",
    n("start","W bazalcie wycięto wnękę na okute drzwi. Nad nimi drży osmolona rura, a w pyle leżą ołowiane kule i świeże opiłki mosiądzu. Za drzwiami w głąb skały schodzi wąska sztolnia.",[
        o("[Wejdź do sztolni]","end",None,"flag:powder_workshop_found;teleport:sztolnia_prochmistrza:start"),
        o("Odejdź.","end")]))

# --- część 80: Sztolnia Prochmistrza – zwłoki agenta cechu, brama-zamek (cztery dźwignie), destylarnia z wyciągiem nasennym
dlg("dlg_powder_agent",
    n("start","Pod ścianą leży gnom w podróżnym płaszczu z naszywką cechu rusznikarzy z Kazalfell. Kula przeszła mu przez bark, a brwi i grzywkę ma spalone do skóry. Od korytarza ciągnie się za nim smuga zaschniętej krwi. W dłoni wciąż ściska ołówek, a obok leży notes w ceratowej okładce.",[
        o("Przeczytaj notes.","notes","!flag:pw_agent_read","flag:pw_agent_read;journal:Agent cechu z Kazalfell zapisał, że Prochmistrz chodzi po korytarzu, jakby znał każdą płytę, a wierszyk przy kracie trzeba brać dosłownie. Sam wziął go za żart i oberwał ogniem."),
        o("Przeczytaj notes jeszcze raz.","notes","flag:pw_agent_read"),
        o("[Przeszukaj ciało]","loot","!flag:pw_agent_looted","flag:pw_agent_looted;flag:pw_guild_seal;give:lockpick:3;give:healing_potion:1;gold:45;journal:{g:Zabrałem|Zabrałam} z ciała agenta pieczęć cechu rusznikarzy z Kazalfell."),
        o("Odejdź.","end")]),
    n("notes","Ostatnie strony zapisano coraz bardziej drżącą ręką.\n\n„Dzień trzeci. Obserwuję Starego z korytarza. Idzie jak po sznurku i w ogóle nie patrzy pod nogi. Dwa razy otarł podeszwę o coś, co zabrzęczało. Ja ruszyłem po swojemu. Pierwsza kula rozdarła mi płaszcz, druga przeszła przez bark.”\n\n„Dzień czwarty. Dowlokłem się do kraty. Wierszyk na tabliczce wziąłem za żart rusznikarzy i pociągnąłem tak, jak podpowiadała mi głowa, a nie tak, jak mówił. Buchnęło mi w twarz. To nie jest zagadka, kolego. To przepis.”\n\n„Dzień piąty. Wracam do Kazalfell po maść. Ręce mi się trzęsą…”\n\nDalej jest już tylko rozmazana plama.",[
        o("Zamknij notes.","start")]),
    n("loot","W kieszeniach płaszcza są wytrychy, fiolka mikstury leczniczej i sakiewka. Za podszewką wyczuwasz jeszcze twardy, płaski krążek: mosiężną pieczęć cechu rusznikarzy z Kazalfell.",[
        o("Wróć.","start")]))

dlg("dlg_powder_gate",
    n("start","Krata z kutego żelaza tkwi w bazaltowym łuku. Zamiast zamka jest mechanizm wielkości wozu: szeroka misa, stalowa pokrywa z ząbkowaną płytą, wygięty kurek ze skałką i dźwignia zakończona palcem. Każdą część porusza osobna dźwignia pod ścianą.\n\nNa mosiężnej tabliczce nad kratą wybito wierszyk:\n„Dasz jeść bestii, nim pysk jej zamkniesz,\na pysk zamkniesz, nim kark jej wygniesz.\nPalec niech milczy, aż wszystko gotowe –\nkto krzyknie za wcześnie, ten straci głowę.”",[
        o("[Strzelectwo] Przyjrzyj się mechanizmowi","hint_shot","ranged>=45;!flag:pw_gate_open"),
        o("[Gnom] Przecież to zwykły zamek skałkowy","hint_gnome","race:gnome;!flag:pw_gate_open"),
        o("[Wytrych] Spróbuj podważyć rygiel","pick","item:lockpick;!flag:pw_gate_open"),
        o("Odejdź.","end")],
      alts=[("flag:pw_gate_open","Krata wisi pod sklepieniem na łańcuchach, a osmalony rygiel leży w pyle. Przejście do schodów stoi otworem.")]),
    n("hint_shot","Znasz ten mechanizm z każdej rusznicy, tylko tu wszystko jest dziesięć razy większe. Wierszyk mówi o misie na proch, o pokrywie z krzesiwem, o kurku i o spuście, ale każe ruszać je w swojej kolejności, a nie w takiej, w jakiej stoją przed tobą.",[
        o("Wróć.","start")]),
    n("hint_gnome","Każde gnomie dziecko z Dzielnicy Prochowej zna wyliczankę, którą matki szepczą przy pierwszej rusznicy:\n„Misę nakarm, paszczę zatrzaśnij,\nkark odchyl, a palec naciśnij.”\nWierszyk nad kratą mówi to samo, tylko złośliwiej.",[
        o("Wróć.","start")]),
    n("pick","Rygiel jest gruby jak pięść i siedzi w gnieździe wykutym w bazalcie. Wytrych nic tu nie zdziała. Ten zamek otwiera się tylko wystrzałem.",[
        o("Wróć.","start")]))

POWDER_LEVERS = [
    ("panewka", "Dźwignia z mosiężną gałką. Łańcuch biegnie od niej do leja pod sklepieniem, z którego proch może się zsypać do szerokiej misy. Misa jest pusta i wylizana do czysta, jakby czekała na posiłek.",
     "Misa jest pełna czarnego prochu. Dźwignia stoi przestawiona."),
    ("krzesiwo", "Dźwignia porusza stalową pokrywę z ząbkowaną płytą. Opuszczona zamyka misę jak pysk bestii.",
     "Pokrywa leży zatrzaśnięta na misie. Dźwignia stoi przestawiona."),
    ("kurek", "Dźwignia odciąga do tyłu wielki kurek – wygiętą stalową szyję ze skałką na czubku. Odciągnięta, przypomina kark ptaka gotowego do dziobnięcia.",
     "Kurek jest odciągnięty i drży na zaczepie. Dźwignia stoi przestawiona."),
    ("spust", "Ostatnia dźwignia kończy się mosiężnym palcem. Obok wyryto drobnym pismem: „Palec decyduje”.", None),
]
for _i, (_part, _text, _set) in enumerate(POWDER_LEVERS):
    _alts = [("flag:pw_gate_open", "Mechanizm już wystrzelił. Dźwignia zwisa luźno na łańcuchu.")]
    if _set: _alts.append(("var:pw_lock_step>=%d" % (_i + 1), _set))
    dlg("dlg_powder_lever_" + _part,
        n("start", _text, [
            o("[Pociągnij dźwignię]","end","!flag:pw_gate_open","powder_lock:" + _part),
            o("Odejdź.","end")], alts=_alts))

dlg("dlg_powder_still",
    n("start","Miedziany kocioł stoi na trójnogu, a pod nim tli się żar w żelaznym koszu. Z pokrywy wychodzi rura, która znika w posadzce, a po drodze rozgałęzia się na cieńsze przewody. Pachnie słodko i ciężko, jak makowe pole w upale. Tu Prochmistrz warzy swój wyciąg nasenny.",[
        o("Powąchaj opary.","sniff","!flag:pw_fumes_strong"),
        o("[Percepcja] Prześledź przewody","pipes","percepcja>=8"),
        o("[Proszek Nasenny] Wsyp do kotła","strong","item:sleep_powder;!flag:pw_fumes_strong","take:sleep_powder:1;flag:pw_fumes_strong;xp:80;journal:{g:Wsypałem|Wsypałam} Proszek Nasenny do kotła w destylarni sztolni. Zawór przy stole Prochmistrza uśpi go teraz niemal na pewno – byle otworzyć go, gdy rusznikarz stoi blisko."),
        o("[Eliksir Nasenny] Wlej do kotła","strong","item:sleep_elixir;!flag:pw_fumes_strong","take:sleep_elixir:1;flag:pw_fumes_strong;xp:80;journal:{g:Wlałem|Wlałam} Eliksir Nasenny do kotła w destylarni sztolni. Zawór przy stole Prochmistrza uśpi go teraz niemal na pewno – byle otworzyć go, gdy rusznikarz stoi blisko."),
        o("Odejdź.","end")],
      alts=[("flag:pw_fumes_strong","Kocioł bulgocze gęstą, mleczną cieczą. Słodkie opary wsiąkają w przewody i płyną w dół, do warsztatu.")]),
    n("sniff","Opary są słodkie i ciężkie, ale rzadkie. Rusznikarz warzy tu wyciąg ledwie tak, żeby własne oczy nie pozwoliły mu spać zbyt długo. Wyczuwasz mak i coś z wilczego kwiatu. Gdyby wlać do kotła coś naprawdę usypiającego, wyciąg pewnie zgęstniałby jak mleko.",[
        o("Wróć.","start")]),
    n("pipes","Główna rura schodzi pod posadzkę w stronę schodów. Na dole kończy się zaworem przy stole Prochmistrza – tym, którym rusznikarz odwraca ciąg, kiedy miesza wyciąg. Gdyby otworzyć zawór, gdy stoi obok, opary trafiłyby prosto w niego. Na razie są jednak rzadkie. Kogoś, kto wie, czego się spodziewać, raczej nie powalą.",[
        o("Wróć.","start")],
      alts=[("flag:pw_fumes_strong","Główna rura schodzi pod posadzkę w stronę schodów. Na dole kończy się zaworem przy stole Prochmistrza. Teraz, gdy wyciąg zgęstniał, wystarczy otworzyć zawór, kiedy rusznikarz stoi obok.")]),
    n("strong","Podsycasz żar i dolewasz, aż ciecz zgęstnieje i zmętnieje jak mleko. Słodki opar wypełnia przewody. Kiedy na dole ktoś otworzy zawór, Prochmistrz zaśnie głęboko i na długo.",[
        o("Odejdź.","end")]))

dlg("dlg_powdermaster",
    n("start","Stary gnom odrywa oko od celownika. Trzyma palec poza spustem, ale co chwilę zerka na wylot lufy. „Połóż pieczęć na stole, jeśli przysyła cię cech. Oko obejrzy ją z bliska.”",[
        o("Cech cię wygnał. Co ukradłeś?","plans",None,"flag:pm_heard_plans"),
        o("Dlaczego mówisz do rusznicy?","voices",None,"flag:pm_heard_voices"),
        o("Odłóż broń. Nikt ci tu nie grozi.","threat"),
        o("[Pieczęć cechu] Mam to, o co prosisz. Opuść lufę, to ci ją pokażę.","peace_seal","flag:pw_guild_seal;flag:pm_heard_plans;flag:pm_heard_voices"),
        o("[Strzelectwo 60] Pokaż mi ten celownik. Dobrego strzelca poznaje się po oku, nie po lufie.","peace_scope","ranged>=60;flag:pm_heard_voices"),
        o("[Odsuń się od stołu]","end")],speaker="Ostatni Prochmistrz"),
    n("plans","„Plany zamka. W szufladzie trzymali je sześć lat, choć robiłem za nich całą robotę.” Pokazuje spiłowaną pieczęć na kolbie. „Po wygnaniu dorobiłem własny celownik. Nie myli go dym. Ani kłamstwa.”",[
        o("Co widzisz przez ten celownik?","voices",None,"flag:pm_heard_voices"),o("Wróćmy do początku.","start")],speaker="Ostatni Prochmistrz"),
    n("voices","Pochyla się do lufy, jakby czekał na odpowiedź. „Słyszę mistrzów. Przechodzą rurą od wyciągu i włazem pod podłogą. Odwracam ciąg, kiedy mieszam usypiający wyciąg. Wtedy na chwilę milkną.” Odciąga kurek. „Oko mówi, że twoja kolej.”",[
        o("Odłóż rusznicę.","threat"),o("Wróćmy do początku.","start"),o("[Wycofaj się, póki jeszcze mierzy w podłogę]","end")],speaker="Ostatni Prochmistrz"),
    n("threat","„Broń na stół” – powtarza z udawaną uprzejmością. „Tak samo mówili, kiedy wyprowadzali mnie za bramę.” Podnosi lufę na wysokość twojej piersi.",[
        o("[Szukaj osłony]","end",None,"provoke:last_powdermaster;msg:Prochmistrz bierze cię na cel!")],speaker="Ostatni Prochmistrz"),
    # droga bez walki 1: pieczęć agenta (łup przy zwłokach w sztolni) + Ogłada
    n("peace_seal","Prochmistrz kładzie palec na pieczęci i obraca ją pod światło. „Mosiądz z Kazalfell, bez rysy.” Kącik ust mu drży. „Agent niósł mi list, prawda? Zawsze piszą to samo: wróć, a wybaczymy. Mnie nie wybaczą. Mów, co jeszcze przyniosłeś, poza mosiądzem.”",[
        o("[Ogłada 10] Cech cię nie wybacza, tylko potrzebuje. Szkice bez ciebie to papier. Wróć do Kazalfell jako mistrz, nie jako złodziej.","peace_done_seal","oglada>=10"),
        o("Nic więcej.","start")],speaker="Ostatni Prochmistrz"),
    n("peace_done_seal","Prochmistrz długo milczy. Potem opuszcza lufę i po raz pierwszy od dawna nie mówi do niej ani słowa. „Mistrz, nie złodziej…” Chowa notes i list do futerału. „Szkice zostają w skrzyni. Zabierz je, mnie już ich nie trzeba. Oko idzie ze mną, z nim się nie rozstaję.” Mija cię, nie patrząc na lufę, i schodzi do sztolni.",[
        o("Dobrej drogi.","end",None,"flag:powdermaster_peace;despawn:last_powdermaster;complete:sq_last_powdermaster;journal:Prochmistrz uwierzył w pieczęć cechu i odszedł do Kazalfell z Okiem. W skrzyni {g:zostawił|zostawiła} mi skradzione szkice zamka.")],speaker="Ostatni Prochmistrz"),
    # droga bez walki 2: wprawny strzelec dostrzega rysę w soczewce celownika
    n("peace_scope","Prochmistrz waha się tak długo, że w sztolni słychać kapanie. W końcu obraca rusznicę lufą w dół i podaje ci ją, nie puszczając kolby. „Patrz. Tylko szybko.” Przez mosiężne oko świat wygląda jak na dnie butelki. Tuż przy brzegu szkła biegnie włosowata rysa i rozszczepia światło w migotliwe smugi.",[
        o("To nie mistrzowie. To rysa w soczewce.","peace_done_scope"),
        o("Oddaj mu rusznicę.","start")],speaker="Ostatni Prochmistrz"),
    n("peace_done_scope","Prochmistrz zabiera rusznicę i długo patrzy w soczewkę pod światło. „Rysa…” Siada na stołku, jakby uszło z niego powietrze. „Sześć lat słuchałem szkła.” Wyciera twarz dłonią. „Idę do Kazalfell. Niech mi je wymienią albo niech mnie zamkną. Szkice zostają. Zabierz je.” Zawija rusznicę w płótno, zabiera notes i schodzi do sztolni.",[
        o("Dobrej drogi.","end",None,"flag:powdermaster_peace;despawn:last_powdermaster;complete:sq_last_powdermaster;journal:Dostrzegłem rysę w soczewce celownika i Prochmistrz uwierzył, że to ona szeptała mu głosy. Odszedł do Kazalfell z Okiem, a w skrzyni zostały skradzione szkice zamka.")],speaker="Ostatni Prochmistrz"))

dlg("dlg_starszy_orvald",
    n("start","Siwy Valoranin w płaszczu barwy rzecznego mułu. Na rzemieniu na szyi nosi kościane paciorki – po jednym za każde pokolenie przodków. „Valora pamięta wszystkich, którzy z niej pili. My pamiętamy tych, których pochowaliśmy.”",[
        o("Wyglądasz na zatroskanego.","q","!queststarted:sq_kurrak;!item:valoran_skulls"),
        o("[Czaszki] Mam czaszki z kurhanów na Wzgórzach.","done","!queststarted:sq_kurrak;item:valoran_skulls","quest:sq_kurrak"),
        o("[Czaszki] {g:Odzyskałem|Odzyskałam} je.","done","quest:sq_kurrak;item:valoran_skulls"),
        o("Gdzie szukać Krwawych Piór?","feathers","quest:sq_kurrak;!item:valoran_skulls"),
        o("Kim są Valoranie?","valoran"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_kurrak;flag:kurrak_dead","Orvald unosi dłoń na powitanie. Na jego rzemieniu przybył nowy paciorek – szary od popiołu. „Na Wzgórzach znowu cicho. Gobliny omijają kurhany szerokim łukiem.”"),
            ("questdone:sq_kurrak","Orvald unosi dłoń na powitanie. „Czaszki leżą tam, gdzie ich miejsce. Strażnik grobów śpi z włócznią przy posłaniu – Kurrak pewnie jeszcze wróci.”")], returnText="Orvald przesuwa paciorki na rzemieniu. „Słucham.”"),
    n("q","„Ktoś rozkopuje kurhany na Wzgórzach. Strażnik grobów przyniósł mi garść popiołu i pióro – czerwone na końcu.” Orvald obraca pióro w palcach. „Kurhańca. Gobliny z Krwawych Piór. Z grobów zniknęły czaszki – tylko czaszki. Odzyskaj je, zanim pójdą do ognia.”",[
        o("Odzyskam je.","end",None,"quest:sq_kurrak;journal:Orvald z Graven prosi o odzyskanie czaszek wykopanych z kurhanów Valoran. Najpierw trzeba obejrzeć rozkopany kurhan na Wzgórzach."),
        o("Po co goblinom czaszki?","why"),
        o("Nie teraz.","start")]),
    n("why","„Gobliny wierzą, że w kości zostaje ogień tego, kto żył. Ich szamani palą czaszki i wcierają popiół w pióra – mówią, że wtedy płomień ich słucha.” Spluwa w bok. „A my wierzymy, że kto nie leży w kurhanie, nie trafi do Vinriego. Wybierz, w co wolisz wierzyć – ale przynieś je.”",[
        o("Odzyskam je.","end",None,"quest:sq_kurrak;journal:Orvald z Graven prosi o odzyskanie czaszek wykopanych z kurhanów Valoran. Najpierw trzeba obejrzeć rozkopany kurhan na Wzgórzach."),
        o("Muszę się zastanowić.","start")]),
    n("feathers","„Obóz Krwawych Piór leży na południe od Spękanych Równin, za skalnymi ostrogami. Rządzi tam szaman – Kurrak, którego nazywają Popielnym Piórem. Strażnik mówi, że zbiera czaszki na stelaż przy swoim ognisku.” Orvald zniża głos. „Jego gobliny zastawiają sidła na podejściu, a szamani rzucają ogniem tak, że ziemia się żarzy, zanim zapłonie. Gdy zobaczysz żar pod nogami – zejdź z niego.”",[
        o("Zapamiętam.","start",None,"discover:krwawe_piora")]),
    n("valoran","„Lud znad Valory. Byliśmy tu przed Radą, przed Akademią i przed królami.” Uśmiecha się krzywo. „Dziś jesteśmy przewoźnikami, rybakami i tymi, którzy pamiętają, gdzie kto leży. Na Wzgórzach Kurhanów śpi dwadzieścia pokoleń. Gobliny wiedzą o tym od zawsze. Dotąd się bały.”",[
        o("Rozumiem.","start")]),
    n("done","Orvald bierze zawiniątko obiema rękami i rozwiązuje rzemień tak ostrożnie, jakby czaszki mogły się obudzić. Liczy je szeptem. „Siedem. Wszystkie.” Popiół zostaje mu na palcach, ale go nie ściera.",[
        o("[Oddaj czaszki] Kurrak nie żyje.","returned","flag:kurrak_dead;item:valoran_skulls","take:valoran_skulls:1;complete:sq_kurrak;rep:antryian:5;journal:Czaszki wróciły do Orvalda, a Kurrak Popielne Pióro nie żyje."),
        o("[Oddaj czaszki]","returned","!flag:kurrak_dead;item:valoran_skulls","take:valoran_skulls:1;complete:sq_kurrak;journal:Czaszki wróciły do Orvalda. Kurrak Popielne Pióro wciąż żyje.")]),
    n("returned","„Złożymy je z powrotem przy pełni, kiedy woda w Valorze stoi najwyżej.” Orvald odwiązuje z rzemienia jeden kościany paciorek i wkłada ci go w dłoń razem z sakiewką. „Paciorek jest za pamięć. Srebro – za drogę. Valora zapamięta i ciebie.”",[o("Dziękuję, Orvaldzie.","end")],
      alts=[("flag:kurrak_dead","„Kurrak… Mój dziadek mówił, że szaman, który pali cudze kości, sam kiedyś spłonie.” Orvald odwiązuje z rzemienia jeden kościany paciorek i wkłada ci go w dłoń razem z sakiewką. „Paciorek jest za pamięć. Srebro – za drogę. Valora zapamięta i ciebie.”")]),
    RUMN, RUMN2)

dlg("dlg_born",
    n("start","Potężny krasnolud w skórzanym fartuchu, z rękami czarnymi od sadzy. Pachnie żelazem i potem. „Interesy czy pogaduszki? Interesy są lepsze.”",[
        o("{g:Słyszałem|Słyszałam}, że masz kłopot.","q","!queststarted:sq_born"),
        o("[Kamień Przodków] {g:Odzyskałem|Odzyskałam} go.","done","quest:sq_born;item:born_stone"),
        o("Mam wieści o karawanie twojego brata.","brother","flag:born_manifest;!flag:born_brother_told"),
        o("Jak się robi Czerwoną Stal?","steel","!recipe:f_red_steel"),
        o("Przypomnisz mi, jak wytapiać Czerwoną Stal?","steel","recipe:f_red_steel"),
        o("Pokażesz mi szkice stalowego pancerza?","platework","!flag:born_platework"),
        o("Jak Morgrasi osadzają obsydian na drzewcu?","morgras","!recipe:f_morgras_sword"),
        o("Kto kuje hełmy i tarcze z Czerwonej Stali?","bram"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_born","Born uderza pięścią w pierś na powitanie. „{g:Przyjaciel|Przyjaciółka} rodu Żelazobrodych! Kuźnia jest twoja, jeśli zechcesz.”")], returnText="Born ociera dłonie o fartuch. „Powiedz, co ci jeszcze trzeba.”"),
    n("q","Born pochmurnieje. „Gobliny z Bastionu Sępów napadły na karawanę mojego brata. Zabrały Kamień Przodków naszego rodu.” Zaciska szczęki. „Wiesz, co to znaczy? Podobno trzymają go w skrzyni, bo ciężki. Jeśli się przemkniesz bokiem, możesz go zabrać bez rozgłosu. Byle go nie rozbili.”",[o("Odzyskam go.","end",None,"quest:sq_born"),o("Nie teraz.","start")]),
    n("done","Krasnolud wyciąga obie dłonie i przez chwilę patrzy na kamień. „Mam dług wobec ciebie. Nauczę cię wytopu Czerwonej Stali – a to jest tajemnica Durvanu, więc gęba na kłódkę. I weź ten miecz.”",[
        o("[Oddaj kamień]","returned","item:born_stone","take:born_stone:1;complete:sq_born"),
        o("[Zatrzymaj kamień jako amulet]","keep_stone","item:born_stone"),
        o("Muszę się jeszcze zastanowić.","start")]),
    n("returned","Born przyciska kamień obiema dłońmi do fartucha. „Dziadku…” Odwraca głowę i ociera oczy, jakby weszła mu w nie sadza.",[o("Zostawię cię na chwilę.","end")]),
    n("keep_stone","Born zaciska dłonie. „W tym kamieniu jest dusza mojego dziadka. Jeśli go zatrzymasz, między nami nie ma umowy.”",[
        o("Zatrzymam kamień.","end","quest:sq_born;item:born_stone","take:born_stone:1;fail:sq_born:Kamień Przodków pozostał przy tobie jako amulet. Born odmówił zapłaty i nauki wytopu Czerwonej Stali.;give:ancestor_stone;journal:Zatrzymuję Kamień Przodków rodu Żelazobrodych i noszę go jako amulet. Born nie zapłaci ani nie nauczy mnie wytopu Czerwonej Stali."),
        o("Jednak oddam ci kamień.","done")]),
    n("brother","Born rozpoznaje rękę magazyniera. „Ostatni wóz zdążył zawrócić. Mój brat zawsze jeździł na ostatnim.” Wsuwa zapis pod kowadło, żeby nie porwał go przeciąg.",[o("Oby wrócił.","end",None,"flag:born_brother_told")]),
    n("steel","„Ruda z Kazallachu, węgiel i… sproszkowany pancerz czerwca. Czerwce jedzą rdzawniki na najbogatszych żyłach.” Mruga. „Ale reszty ci nie powiem.”",[o("Rozumiem.","start")],
      alts=[("recipe:f_red_steel","„Ruda z Kazallachu, węgiel i sproszkowany pancerz czerwca. Zajrzyj do wzoru, który ci dałem, zanim rozgrzejesz piec.”")]),
    n("bram","Born parska. „Bram Miedzionity z Durvanu. Ja leję sztaby i kuję to, co ma ciąć albo wytrzymać szarżę: miecze i zbroje. Bram dopasowuje blachę do głowy i kolana. Hełmy, nogawice i tarcze dla straży murów to jego robota. Dobry płatnerz, choć skąpi rudy jak każdy w Durvanie.”",[
        o("Zapamiętam.","start","!flag:forgehint_durvan","flag:forgehint_durvan;msg:"+FORGE_HINT_MSG),
        o("Rozumiem.","start","flag:forgehint_durvan")]),
    n("platework","Born rozwija na kowadle dwa arkusze. „Tu dopasujesz blachę do piersi, a tu odegniesz brzeg nad kolanem. Zostaw miejsce na skórę, inaczej pierwszy marsz obedrze ci nogi.”",[
        o("Przerysuję oba wykroje.","start",None,"recipe:f_plate_greaves;recipe:f_steel_breastplate;flag:born_platework")]),
    n("morgras","„Przynieś odłamek obsydianu, pokażę ci, jak go zaklinować w drenirie.” Born stuka w szczelinę na starym ostrzu. „Na miecz idą płytki, na strzały i bełty odłupiesz groty. Dociśniesz za mocno i kamień pęknie.”",[
        o("Pokaż mi na tym odłamku.","start","item:obsidian_shard","recipe:f_morgras_sword;recipe:f_arrows_obsidian;recipe:f_bolts_obsidian"),
        o("Wrócę z obsydianem.","start")]))

dlg("dlg_filipus",
    n("start","Gnom w jedwabiach, pachnący perfumami tak mocno, że zagłusza siarkę. „Wino z Winnych Stopni rozwiąże każdy spór – sprawdzałem. Osobiście. Wielokrotnie.”",[
        o("Jak godzisz alchemików z górnikami?","council"),
        o("Polecisz jakieś wino?","wine"),
        RUM, o("Bywaj.","end")]),
    n("council","„Sadzam ich przy jednym stole i nalewam. Po trzecim kielichu Thorgar przestaje krzyczeć, a Vexra przestaje tykać.” Wzrusza ramionami. „Po piątym oboje śpiewają. To jest polityka, {g:przyjacielu|przyjaciółko}.”",[o("Pogodzisz ich przed próbą Vexry?","mediation","quest:sq_vexra=report;!flag:filipus_mediation"),o("Sprytne.","start")]),
    n("mediation","„Pogodzić? Nie. Posadzić przy jednym stole – owszem.” Filipus już pisze dwa liściki. „Thorgar wskaże plac, Vexra przyniesie swoje szkło, a ja wino. Przyprowadzę oboje. Jak zaczną się kłócić, przynajmniej będą to robić w jednym miejscu.”",[
        o("Dziękuję.","start",None,"flag:filipus_mediation;journal:Filipus zgodził się przyprowadzić Thorgara i Vexrę na próbę.")]),
    n("wine","„Czerwone z południowych stoków na mięso. Białe z cienia na rozmowy o pieniądzach. A różowe…” Uśmiecha się. „Różowe na rozmowy, po których nikt nic nie pamięta.”",[o("Zapamiętam.","start")]),
    RUMN, RUMN2)

dlg("dlg_thorgar",
    n("start","Stary krasnolud pochylony nad mapą tuneli, na której każda linia ma swoją datę i podpis. „Alchemicy kiedyś wysadzą to miasto w powietrze. Pamiętaj, że cię ostrzegałem.”",[
        o("Dlaczego tak nie lubisz alchemików?","why"),
        o("Co jest w głębinach pod Kazalfell?","deep"),
        RUM, o("Bywaj.","end")]),
    n("why","„Bo strop nie wybacza. Pięćdziesiąt lat kopię i pochowałem więcej braci, niż mam palców. Każdy wybuch to pęknięcie, którego nie widać. Aż widać.”",[o("Gdzie można bezpiecznie przeprowadzić próbę Vexry?","test_site","quest:sq_vexra=report;!flag:thorgar_warning"),o("Rozumiem.","start")]),
    n("test_site","Thorgar rozwija mapę i stuka w puste pole za starą hałdą. „Tu. Plac poza czynnymi szybami, pod spodem lita skała, żadnych chodników. Jeśli już musi wybuchać, niech wybucha tam.” Zwija mapę. „I niech przyjdzie z kimś, kto umie liczyć.”",[
        o("Przekażę jej.","start",None,"flag:thorgar_warning;journal:Thorgar wskazał plac z dala od czynnych szybów.")]),
    n("deep","„Żyły żelaza, srebra, czasem coś, co świeci samo z siebie. A najgłębiej…” Zwija mapę. „Najgłębiej są tunele, których nie wykopał żaden krasnolud. I tam nie chodzimy.”",[o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_bagniarka_wiesna",
    n("start","Kobieta w ubłoconym płaszczu, z koszykiem pełnym ziół. Ma czerwone od płaczu oczy, ale trzyma się prosto. „Zioła, maści, lekarstwa… i rady za darmo.”",[
        o("Potrzebujesz czegoś?","q","!queststarted:sq_topielica"),
        o("Znalazł się sznur twojej siostry.","sister","flag:wiesna_rope;!flag:wiesna_truth"),
        o("[Topielica] Nie żyje.","done","quest:sq_topielica=report"),
        o("[Topielica] Kiedy się pojawia?","when","quest:sq_topielica=hunt"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_topielica;flag:wiesna_truth;since:wiesna_shore>=1","Wiesna wiąże na koszyku ten sam podwójny węzeł. „Byłam za dnia przy starym zejściu. Teraz już wiem, gdzie stawiać łódź.”"),
            ("questdone:sq_topielica","Wiesna kiwa ci głową znad koszyka. „Pierwszą noc od miesięcy przespałam bez jej śmiechu. Dziękuję.”")], returnText="Wiesna poprawia uchwyt koszyka. „Słucham.”"),
    n("q","„Była pełnia, kiedy usłyszałam śmiech. Siostra wyszła po sznur do łodzi i już nie wróciła.” Ściska koszyk tak, że trzeszczy wiklina. „Stary przewoźnik mówił, żeby patrzeć jej na dłonie, nie w oczy. Znajdź ją – przyjdź po zmroku.”",[o("Zrobię to.","end",None,"quest:sq_topielica"),o("Nie teraz.","start")]),
    n("when","„Za dnia nic nie usłyszysz. Przyjdź po zmroku, a gdy usłyszysz śmiech – nie patrz jej w oczy. Po ciemku wypatruj dłoni. Woda kapie z nich, choćby stała daleko od brzegu.”",[o("Zapamiętam.","start")]),
    n("sister","Wiesna obraca sznur krótszym końcem ku sobie. „Ten węzeł wiązałam ja. To ja ją posłałam po łódź. Wolałam myśleć, że usłyszała śmiech i sama za nim poszła.”",[
        o("Sznur wisiał w trzcinach przy starym zejściu. Za dnia łatwo je poznać.","end",None,"flag:wiesna_truth;stamp:wiesna_shore;journal:{g:Powiedziałem|Powiedziałam} Wiesnie, gdzie wisiał sznur jej siostry.")]),
    n("done","Wiesna płacze cicho, nie ocierając łez. „Dziękuję. Siostra… teraz może odejść spokojnie.” Wciska ci w dłonie pęk ciemnych kwiatów. „Weź Noctusa. Te kwiaty zbierałam tu, w mokrej ziemi między kępami trzciny.”",[o("Przykro mi z powodu siostry.","end",None,"complete:sq_topielica")],
      alts=[("flag:wiesna_truth","Wiesna płacze cicho, nie ocierając łez. Sznur siostry trzyma owinięty wokół nadgarstka. „Stare zejście… Pójdę tam za dnia. O takiej porze zwykle stawiałyśmy łódź na wodę.” Wciska ci w dłonie pęk ciemnych kwiatów. „Weź Noctusa. Zbierałyśmy go przy starym zejściu.”")]),
    RUMN, RUMN2)

dlg("dlg_harbor_master_gunnar",
    n("start","Krasnolud o rękach pokrytych bliznami od harpunów. Patrzy na morze, jakby wypatrywał statku, który nie przypłynie. „Słonogród… byłem tam zarządcą portu. Teraz zarządzam cudzym.”",[
        o("Co się stało w Słonogrodzie?","q","!queststarted:sq_slonogrod"),
        o("[Słonogród] Plugawy troll nie żyje.","done","quest:sq_slonogrod;flag:slonogrod_cleared"),
        o("Mam księgę z zatopionych doków.","manifest","flag:slonogrod_manifest;!flag:gunnar_manifest"),
        o("Jak wyglądał Słonogród przed upadkiem?","before"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_slonogrod","Gunnar ściska ci dłoń tak, że trzeszczą kości. „Wrócę tam. Może nie jutro, ale wrócę. Dzięki tobie.”")]),
    n("q","„Upadł w trzydziestym trzecim. Umarli przyszli od strony Gravefell. W zatopionych dokach zagnieździł się plugawy troll – największy, jakiego widziałem.” Spluwa do wody. „Póki on tam jest, nikt nie odzyska nawet łodzi. Zabij go.”",[o("Zabiję go.","end",None,"quest:sq_slonogrod"),o("Nie teraz.","start")]),
    n("before","„Sól, śledzie i śpiew. W porcie stało czterdzieści statków, a w karczmach nie było gdzie usiąść.” Uśmiecha się do wspomnień. „Moja żona robiła najlepszą zupę rybną na wybrzeżu. Została tam.”",[o("Przykro mi.","start")]),
    n("manifest","Gunnar czyta nazwiska załóg, jak przy odprawie. Przy jednym się zatrzymuje. „Rodzina mieszka dziś w Walenhall. Od lat pytają, czy chłopak był wtedy na statku. Mogę wreszcie odpowiedzieć.”",[
        o("Zatrzymaj księgę.","end",None,"flag:gunnar_manifest")]),
    n("done","„Na brodę Ostilgara!” Gunnar uderza pięścią w belkę nabrzeża. „Galithia tego nie zapomni. Ja tego nie zapomnę.”",[o("Dla Galithii.","end",None,"complete:sq_slonogrod")]),
    RUMN, RUMN2)

dlg("dlg_priest_uspienie",
    n("start","Brat Hostomił, kapłan w szarej szacie z lodowym orłem Orillana wyszytym na piersi. Mówi cicho, jakby bał się kogoś obudzić. „Tu, pod świątynią, śpią Uśpieni – arcykapłani zachowani w lodzie Orillana do dnia przebudzenia.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Coś cię trapi.","q","!queststarted:sq_uspieni"),
        o("Co słychać w krypcie?","crypt","questdone:sq_uspieni"),
        o("Kultyści już nie wrócą. Co z sarkofagami?","crypt_choice","quest:sq_uspieni=report"),
        o("Podobno brat Radosz coś widział w kryptach.","ritual_q","questdone:sq_uspieni;!queststarted:sq_ritual"),
        o("[Zejdź z bratem Radoszem do starszej krypty]","end","quest:sq_ritual=descend","scenario:crypt"),
        o("Wróciliśmy ze starszej krypty.","ritual_done","quest:sq_ritual=report"),
        o("Opowiedz o Kulcie Wstrzymanego Oddechu.","cult"),
        o("Czy Uśpieni naprawdę się obudzą?","wake"),
        o("Bywaj.","end")],
      alts=[
            ("questdone:sq_ritual;flag:crypt_ritual_done", "Hostomił patrzy ku schodom do krypt. „Jeden z Uśpionych się przebudził. Pozostali jeszcze śpią, ale nie wiem, na jak długo starczy lodu.”"),
            ("questdone:sq_ritual;flag:crypt_ritual_stopped", "Hostomił kłania się lekko. „Krąg przerwano, a pozostali Uśpieni śpią spokojnie. Teraz jednak czuwamy u wejścia dzień i noc.”"),
            ("questdone:sq_uspieni", "Hostomił kłania się nisko. „Uśpieni śpią spokojnie, a my razem z nimi. Orillan pamięta twoje imię.”"),
        ]),
    n("ritual_q","Hostomił blednie. „Radosz zszedł niżej, niż wolno – do starszej krypty, zamurowanej jeszcze za mojego mistrza. Ktoś ją otworzył. Są tam czarne świece i śpiew.” Zniża głos. „Kultyści wrócili i tym razem chcą przebudzić Uśpionego. Radosz zna drogę, ale walczyć nie umie. Musisz wybrać, czego pilnujesz – jego czy kręgu.”",[
        o("Zejdę z nim.","end",None,"quest:sq_ritual"),o("Nie teraz.","start")]),
    n("ritual_done","„Mów.” Hostomił słucha w milczeniu.",[
        o("Krąg przerwany, Radosz żyje.","end","flag:crypt_ritual_stopped;flag:crypt_guide_alive","complete:sq_ritual;gold:300;faith:5;rep:antryian:10"),
        o("Krąg przerwany, ale Radosz zginął.","end","flag:crypt_ritual_stopped;flag:crypt_guide_dead","complete:sq_ritual;gold:200;rep:antryian:5"),
        o("Uśpiony się przebudził. Radosz żyje.","end","flag:crypt_ritual_done;flag:crypt_guide_alive","complete:sq_ritual;gold:150;rep:antryian:3"),
        o("Uśpiony się przebudził, a Radosz zginął.","end","flag:crypt_ritual_done;flag:crypt_guide_dead","complete:sq_ritual;gold:100")],
      alts=[("flag:crypt_ritual_stopped;flag:crypt_guide_alive","Radosz stoi obok, blady, ale cały. Hostomił obejmuje go i długo nie puszcza. „Krąg rozbity, a mój uczeń żyje. Orillan cię prowadzi.” Wręcza ci sakiewkę ze skarbca świątyni."),
            ("flag:crypt_ritual_stopped;flag:crypt_guide_dead","Hostomił zamyka oczy. „Uśpieni śpią dalej. Radosz zapłacił za to najwyższą cenę.” Długo milczy. „Wezmę go na górę sam.”"),
            ("flag:crypt_ritual_done;flag:crypt_guide_alive","„Przebudzony…” Hostomił chwyta się pulpitu. „Lód nie trzyma już wszystkich. Dobrze, że Radosz wrócił – będzie wiedział, który sarkofag pilnować.”"),
            ("flag:crypt_ritual_done;flag:crypt_guide_dead","Hostomił długo nie mówi nic. „Straciłem ucznia i jednego z Uśpionych tej samej nocy.” Kładzie przed tobą kilka monet, nie patrząc ci w oczy.")]),
    n("q","„Ktoś schodzi nocą do krypt. Znaleźliśmy ślady czarnych świec i krwi.” Głos mu drży. „Kultyści Kainera chcą przebudzić Uśpionych – po swojemu. Zejdź tam i to zakończ.”",[o("Zejdę do krypt.","end",None,"quest:sq_uspieni;flag:crypt_open"),o("Nie teraz.","start")]),
    n("crypt_choice","Hostomił obraca klucz w dłoniach. „Zamknąć i zaufać Orillanowi? Można. Tylko skąd wiedzieć, kiedy po drugiej stronie ktoś spróbuje otworzyć?”",[
        o("{g:Widziałem|Widziałam} rysę w sarkofagu. Biegła od wewnątrz.","examine","flag:uspieni_observed"),
        o("Zabezpiecz wejście. Pozwól im spać.","secure"),
        o("Wrócę, kiedy obejrzę sarkofag.","end","!flag:uspieni_observed")]),
    n("examine","Hostomił wkłada klucz z powrotem do szuflady. „Zejdę jutro z dwiema lampami. Wezmę brata Radosza, młodszego ode mnie. Jeśli lód trzaśnie, chcę wiedzieć, czy on też to usłyszy.”",[
        o("Niech zejdą we dwóch.","end","quest:sq_uspieni=report","flag:uspieni_examined;stamp:uspieni_done;complete:sq_uspieni"),
        o("Zastanówmy się jeszcze.","crypt_choice")]),
    n("secure","Hostomił kiwa głową. „Postawię człowieka przy wejściu. Jeśli zechcesz zejść, zgłoś się najpierw do mnie.” Kreśli w powietrzu znak orła. „Niech lód strzeże także ciebie.”",[
        o("Niech śpią.","end","quest:sq_uspieni=report","flag:uspieni_closed;stamp:uspieni_done;complete:sq_uspieni"),
        o("Zastanówmy się jeszcze.","crypt_choice")]),
    n("crypt","„Od tamtej pory przy wejściu nie znaleźliśmy nowych śladów.” Hostomił spogląda w dół, ku kryptom.",[o("Dobrze to słyszeć.","start")],
      alts=[
            ("questdone:sq_ritual;flag:crypt_ritual_done", "„Jeden z Uśpionych opuścił swój sarkofag. Przy pozostałych postawiliśmy straż. Nie wolno nam dopuścić do kolejnego przebudzenia.”"),
            ("questdone:sq_ritual;flag:crypt_ritual_stopped", "„Po przerwaniu rytuału lód znów jest spokojny. Mimo to wzmocniliśmy straże przy kryptach.”"),
            ("flag:uspieni_examined;since:uspieni_done<1", "„Zejdziemy jutro, ja i brat Radosz. Lampy już napełnione.”"),
            ("flag:uspieni_examined", "„Zeszliśmy we dwóch. Rysa nadal jest, ale tej nocy lód milczał.” Hostomił odkłada lampę. „Radosz chce schodzić co tydzień. Nie zabraniam mu.”"),
            ("flag:uspieni_closed", "„Przy wejściu czuwa brat Radosz. O zmierzchu zmienia go drugi. Nikt nie schodzi bez mojej wiedzy – a od tamtej pory nikt nie próbował.”"),
        ]),
    n("cult","„Wierzymy, że śmierć nie zawsze jest końcem. Ciało można zachować, aż nadejdzie czas przebudzenia. Kainer twierdzi, że śmierć należy do niego – my twierdzimy, że lód ją wstrzymuje.”",[o("Rozumiem.","start")]),
    n("wake","Hostomił długo milczy. „Wierzę, że tak. Gdy świat będzie ich potrzebował.” Spogląda w dół, ku kryptom. „Czasem w nocy słyszę, jak lód trzeszczy. Mówię sobie, że to tylko mróz.”",[o("Rozumiem.","start")]))

dlg("dlg_abbot_milczacy",
    n("start","Elf w lekkich szatach, którymi szarpie wiatr. Mówi tylko wtedy, gdy wiatr na chwilę cichnie. „Klasztor Milczącego Gromu słucha Buaana w ciszy między uderzeniami pioruna.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Czy mogę wam pomóc?","q","!queststarted:sq_monastery"),
        o("[Grom] {g:Przyniosłem|Przyniosłam} piasek z piaskunów.","done","quest:sq_monastery;item:piaskun_sand>=3","take:piaskun_sand:3;complete:sq_monastery"),
        o("Ulecz moje rany. (15 talorów)","healed","gold>=15;!status:grave_scent","gold:-15;heal"),
        o("Ulecz moje rany.","scent","status:grave_scent"),
        o("Czego uczy cisza?","silence"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_monastery","Opat słucha wiatru w szczelinach i uśmiecha się. „Słyszysz? To twoja pieśń, {g:wędrowcze|wędrowczyni}. Buaan jej nie zapomni.”"),
            ("flag:cistern_abbot","Opat trzyma w dłoniach gliniany kubek z wodą z dolnej cysterny. „Aldis przyszła tu wczoraj. Pierwszy raz od dwudziestu lat. Wiatr nie zagłuszył ani jednego jej słowa.”")]),
    n("q","„Lanarowie zbudowali ten klasztor dla Buaana. Jego szczeliny zestrojone są z wiatrem – ale piasek z pustyni je zatyka. Piasek z ciała piaskuna jest katalizatorem ziemi i powietrza; z trzech garści oczyścimy kanały. Przynieś je.”",[o("Przyniosę.","end",None,"quest:sq_monastery"),o("Nie teraz.","start")]),
    n("healed","Opat przykłada dłoń do twojej rany i dmucha na nią lekko, jak na świecę. Ból odpływa z wiatrem. „Buaan zabiera to, co zbędne.”",[o("Dziękuję.","start")]),
    n("scent","Opat cofa dłoń, zanim dotknie twojej rany. Wiatr w szczelinach milknie. „Niesiesz zapach grobu. Buaan go nie zabierze. Najpierw woda święcona albo pokuta przy ołtarzu twojego boga.”",[o("Rozumiem.","start")]),
    n("silence","„Że wszystko się zmienia. Gniew, strach, wiatr. Kto czeka w ciszy, widzi, jak przemijają.” Wiatr wraca, a opat milknie w pół słowa.",[o("Rozumiem.","start")]),
    n("done","Opat rozsypuje piasek przy kratkach. Słychać skrobanie, potem pojedynczy czysty ton. Ktoś przestaje zamiatać, a po nim milknie drugi koniec korytarza. Opat czeka, aż wiatr ucichnie. „Od tej szczeliny zaczynali budowę.”",[o("Posłuchaj, aż ton ucichnie.","end")]))

dlg("dlg_granndil_headman",
    n("start","Sołtys Tamir, ogorzały mężczyzna z siekierą za pasem. „Granndil – granica i koniec. Witaj na skraju Smoczych Lasów. Dalej są już tylko drzewa i to, co w nich mieszka.”",[
        o("Macie jakieś kłopoty?","q","!queststarted:sq_zmijorosl"),
        o("Przejście do strumienia jest gotowe.","first","quest:sq_zmijorosl=kill;flag:zmij_trail_creek;!flag:tamir_first"),
        o("W lesie znowu można przejść.","done","quest:sq_zmijorosl=report"),
        o("Jak utwardzacie płatki żmijorośli na pancerz?","petal_armor","questdone:sq_zmijorosl;!recipe:f_zmijorosl_armor"),
        o("Dlaczego Smocze Lasy?","forest"),
        RUM, o("Bywaj.","end")],
      alts=[("questdone:sq_zmijorosl;since:zmij_done<1","Tamir rozdaje dzieciom koszyki na jutro. „Rano sam przejdę ścieżkę, potem je puszczę. W Granndilu zawsze znajdzie się dla ciebie miska.”"),
            ("questdone:sq_zmijorosl;flag:zmij_trail_berries","„Dzieci chodzą po jagody objazdem przy kamieniach!” Tamir klepie cię w ramię. „Starą ścieżką już nikt. W Granndilu zawsze znajdzie się dla ciebie miska.”"),
            ("questdone:sq_zmijorosl","„Dzieci znów chodzą po jagody starą ścieżką!” Tamir klepie cię w ramię. „W Granndilu zawsze znajdzie się dla ciebie miska.”")]),
    n("q","„Żmijorośl rozrasta się przy ścieżkach. Wielkie białe kwiaty, kolczaste pnącza – wciągają dzieci i kozy.” Tamir zaciska dłoń na trzonku siekiery. „Od wejścia w las ścieżka rozchodzi się w trzy strony. Na północy od rozdwojonego pnia dojdziesz do wiadra przy strumieniu. Na wprost, od głazu, szukaj wiązki drewna na grzbiecie. Na południu od połamanego pnia dojdziesz do koszyka przy jagodniku. Możesz wytępić rośliny albo dojść do tych miejsc po cichu i oznaczyć obejścia. Jeśli pnącza cię wypatrzą, wróć do początku ścieżki albo oczyść ją mieczem.”",[o("Zajmę się tym.","end",None,"quest:sq_zmijorosl"),o("Nie teraz.","start")]),
    n("forest","„Dziadek mówił, że kiedyś latały nad nimi smoki Tigarusa. Dziś latają tylko wrony.” Wzrusza ramionami. „Ale łuski czasem się znajduje. Łowcy Smoków płacą za nie dobrze.”",[o("Ciekawe.","start")]),
    n("first","Tamir chowa siekierę za pas. „Po wodę wyślę dorosłych. Dzieci zaczekają, aż jutro sprawdzę, czy pnącza znowu nie zeszły do strumienia.”",[
        o("Sprawdzę pozostałe przejścia.","end",None,"flag:tamir_first;journal:Tamir otworzył dojście do strumienia dla dorosłych.")]),
    n("done","„Dziękujemy!” Tamir podaje ci gliniane garnuszki z gęstą maścią. „Weź te maści – z płatków żmijorośli, na ironię. Jutro rano sam przejdę wszystkie ścieżki, a potem puszczę dzieci.”",[o("Proszę bardzo.","end",None,"complete:sq_zmijorosl;stamp:zmij_done")]),
    n("petal_armor","Tamir pokazuje ci stary napierśnik. „Najpierw prasujesz płatki, potem przyklejasz je żywicą do skórzni. Układaj od dołu, żeby deszcz spływał po zakładkach.”",[
        o("Zapiszę to sobie.","start",None,"recipe:f_zmijorosl_armor")]),
    RUMN, RUMN2)

dlg("dlg_kasztelan_walenhall",
    n("start","Kasztelan Hrodvar, krasnolud w zbroi pokrytej solą morską. Za jego plecami w porcie tłoczą się uchodźcy. „Walenhall trzyma się, póki statki płyną. Czego chcesz?”",[
        o("{g:Słyszałem|Słyszałam} o Lesie Ostatniej Pieśni.","q","!queststarted:sq_tiara"),
        o("Serce Lasu ucichło. Tiarę Arendy {g:zostawiłem|zostawiłam} pod korzeniami.","done","quest:sq_tiara=report;flag:arenda_tiara_left"),
        o("Serce Lasu ucichło. {g:Zabrałem|Zabrałam} tiarę Arendy.","done","quest:sq_tiara=report;flag:arenda_tiara_taken"),
        o("Strażnik padł. Między korzeniami została obręcz. Co mam z nią zrobić?","circlet","quest:sq_tiara=decide|quest:sq_tiara=report;!flag:arenda_tiara_decided"),
        o("Kamienie pieczętne leżą wokół pustego miejsca po tiarze.","sealed","quest:sq_tiara_seal=report"),
        o("Chcę dokończyć pieczęć w lesie bez tiary.","seal_offer","flag:arenda_tiara_taken;questdone:sq_tiara;!queststarted:sq_tiara_seal"),
        o("Co z pieczęcią druidów w lesie?","late_seal","flag:arenda_tiara_left;questdone:sq_tiara;!flag:arenda_trail_open"),
        o("Co się stało z Arendą?","arenda"),
        o("Jak radzicie sobie z uchodźcami?","refugees"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_tiara;flag:arenda_trail_open","Hrodvar salutuje ci po żołniersku. „Wozy znowu jeżdżą traktem przez las. Walenhall ma u ciebie dług.”"),
            ("questdone:sq_tiara_seal","Hrodvar salutuje ci po żołniersku. „Krąg mówi, że kamień w Sercu Lasu stanął. Drzewa milczą, ludzie śpią.”"),
            ("questdone:sq_tiara","Hrodvar salutuje ci po żołniersku. „Drzewa milczą, ludzie śpią. Walenhall ma u ciebie dług.”")]),
    n("q","„Kiedyś strzegła go druidka, Arenda Szarokora. Po otwarciu Wrót drzewa zaczęły śpiewać po nocach – a ci, którzy poszli słuchać, wracali jako coś innego. W sercu lasu siedzi coś, co kiedyś było strażnikiem.” Kasztelan zaciska szczęki. „Spaczenie zabiło las. Zabije i Walenhall.”",[o("Oczyszczę las.","end",None,"quest:sq_tiara"),o("Nie teraz.","start")],
      alts=[("level<9","„Kiedyś strzegła go druidka, Arenda Szarokora. Po otwarciu Wrót drzewa zaczęły śpiewać po nocach – a ci, którzy poszli słuchać, wracali jako coś innego. W sercu lasu siedzi coś, co kiedyś było strażnikiem.” Kasztelan zaciska szczęki. „Spaczenie zabiło las. Zabije i Walenhall.” Hrodvar mierzy cię wzrokiem. „Tylko nie idź tam za wcześnie. Strażnik połamał już ludzi lepiej uzbrojonych niż ty. Wróć, kiedy będziesz {g:gotowy|gotowa}.”")]),
    n("refugees","„Jak możemy. Spichlerze pustoszeją, a statków za mało. Kto ma rodzinę na zachodzie, płynie. Kto nie ma…” Rozkłada ręce. „Zostaje i kopie rowy. Przynajmniej mamy rowy.”",[o("Rozumiem.","start")]),
    n("circlet","„Obręcz? To tiara Arendy.” Hrodvar długo milczy. „Jej krąg mówi, że tiara pije nadmiar mocy ziemi. Póki leży pod korzeniami, las nie kamienieje, a druidzi mogą oprzeć na niej pieczęć i oczyścić trakt. Ale to też oręż dla kogoś, kto włada ziemią – starzy przy spichlerzu pamiętają, co Arenda nią robiła. Ty ją {g:znalazłeś|znalazłaś}, ty zdecyduj. Potem wróć i powiedz mi, co {g:zrobiłeś|zrobiłaś}.”",[o("Zdecyduję na miejscu.","start")]),
    n("arenda","Hrodvar ścisza głos. „Jedni mówią, że sama zdjęła tiarę w środku lasu. Inni, że napadli na nią miejscowi. Żadnego z tych miejscowych nie ma tu, żeby o tym mówić.”",[o("Poszukam śladów.","start")]),
    n("done","„Drzewa ucichły.” Kasztelan opiera się o blanki i oddycha głęboko, jakby pierwszy raz od miesięcy. „Dziękuję ci, {g:wędrowcze|wędrowczyni}.”",[
        o("Dla Galithii.","end","flag:arenda_tiara_left","complete:sq_tiara;give:arenda_amulet;flag:arenda_trail_open;journal:Hrodvar przekazał amulet kręgu Arendy. Druidzi oprą pieczęć na tiarze, a trakt z Walenhall przez Las Ostatniej Pieśni znów jest otwarty."),
        o("Dla Galithii. Zaniosę kamienie do Serca Lasu.","end","flag:arenda_tiara_taken","complete:sq_tiara;quest:sq_tiara_seal;give:arenda_seal_stones"),
        o("Dla Galithii. Na kamienie przyjdzie czas.","end","flag:arenda_tiara_taken","complete:sq_tiara;journal:Hrodvar przechowa kamienie pieczętne kręgu Arendy. Bez nich korzenie w Sercu Lasu będą dalej kamienieć."),
        o("Dla Galithii.","end","!flag:arenda_tiara_left;!flag:arenda_tiara_taken","complete:sq_tiara")],
      alts=[("flag:arenda_tiara_left","Hrodvar słucha do końca, potem sięga do skrzyni pod blankami. „Krąg Arendy zostawił to u mnie na taki dzień – dla tego, kto odda lasowi to, co do niego należy.” Kładzie ci na dłoni amulet z kory zalanej srebrem. „Druidzi oprą pieczęć na tiarze. Każę ogłosić w porcie, że trakt przez las jest znowu otwarty.”"),
            ("flag:arenda_tiara_taken","Hrodvar cofa ręce. „Schowaj ją. Starzy przy spichlerzu pamiętają ją na głowie Arendy.” Milknie na chwilę. „Krąg mówi, że bez tiary korzenie zaczną kamienieć, a dreniry poczują to pierwsze. Zostawili mi kamienie pieczętne. Taka pieczęć jest słabsza – trakt dalej będzie zły – ale las przestanie się zmieniać. Zapłatę dostaniesz tak czy inaczej.”")]),
    n("seal_offer","„Dobrze.” Hrodvar wyjmuje z sakwy siedem płaskich kamieni owiniętych łykiem. „Krąg mówi: ułóż je wokół pustego miejsca po tiarze. Póki tego nie zrobisz, dreniry będą się na ciebie rzucać.”",[
        o("Zajmę się tym.","end",None,"quest:sq_tiara_seal;give:arenda_seal_stones"),o("Jeszcze nie teraz.","start")]),
    n("sealed","Hrodvar słucha i kiwa głową. „Druidzi wyczuli to wczoraj w nocy – kamień w Sercu Lasu stanął. Trakt dalej będzie zły, bo bez tiary las nie ma gdzie oddać nadmiaru mocy. Ale przynajmniej kamień nie przyjdzie do nas.” Kładzie przed tobą sakiewkę.",[
        o("Dziękuję.","end",None,"complete:sq_tiara_seal")]),
    n("late_seal","„Krąg Arendy oparł już pieczęć na tiarze.” Hrodvar sięga do skrzyni pod blankami i kładzie ci na dłoni amulet z kory zalanej srebrem. „Zostawili to u mnie dla ciebie. Trakt przez las jest otwarty – każę to ogłosić w porcie.”",[
        o("Dziękuję.","end",None,"give:arenda_amulet;flag:arenda_trail_open;journal:Hrodvar przekazał amulet kręgu Arendy. Trakt z Walenhall przez Las Ostatniej Pieśni znów jest otwarty.")]))

dlg("dlg_watch_captain_dagna",
    n("start","Dagna unosi rękę na powitanie. „Jeśli od północy słychać róg, idź prosto do miasta. Dwa krótkie sygnały oznaczają najazd.”",[
        FINE,
        o("Czego chcą Drimharowie?","raids"),
        o("Jak dotrzeć do ich grodów?","grody"),
        RUM,
        o("Trzymajcie się.")],
      alts=[("race:drimhar","Dagna odkłada listę wartowników i przygląda ci się uważnie. „Od rana patrzymy na północ. Jeśli znasz ludzi, którzy spalili nasz wóz, powiedz im, że następny pojedzie z eskortą.”")]),
    n("raids","„Idą po wozy z solą, zbożem i żelazem. Kiedy zima skuje Estrę, próbują też podejść po lodzie. Po ostatnim najeździe połowę pali na północy trzeba było wymienić.”",[
        o("Rozumiem.","start")]),
    n("grody","Dagna kreśli palcem linię na mapie. „Za północną bramą trzymaj się niskich wzgórz. Jak zobaczysz na grzbietach grody z kamienia i kości, jesteś na miejscu. W Czasie Mrozu szlak zasypuje. Otwiera się w Czasie Roztopów.”",[
        o("Dziękuję za wskazówki.","start")], act="discover:grody_drimharow"),
    FINE_PAID, RUMN, RUMN2)

dlg("dlg_innkeeper_mira",
    n("start","Mira dorzuca do paleniska szczapę. „Miskę gulaszu mam dla każdego. Jeśli chcesz zostać do rana, jest wolne łóżko.”",[
        o("Poproszę nocleg z posiłkiem. (10 talorów)","end","gold>=10","inn:10"),
        o("Co robicie, kiedy straż da sygnał?","horn"),
        RUM,
        o("Bywaj.")]),
    n("horn","„Dzieci z domów pod palisadą przychodzą tu się grzać. Przy ostatnim alarmie stary Borik siedział z nimi do świtu i uczył je grać w kości. Teraz, jak tylko słychać róg, maluchy wybiegają z domów z kubkami i kośćmi.”",[
        o("Rozumiem.","start")]),
    RUMN, RUMN2)

dlg("dlg_skadra",
    n("start","Olbrzymka o bladoniebieskiej skórze, w futrze mamuta, z warkoczami spiętymi kośćmi. Musisz zadrzeć głowę, by spojrzeć jej w oczy. „Mały człowiek w moich grodach. Odważny albo głupi.”",[
        o("{g:Przyszedłem|Przyszłam} zdobyć szacunek Drimharów.","q","!queststarted:sq_skadra"),
        o("Gdzie znajdę Harka?","champion","quest:sq_skadra=duel"),
        o("Harek się poddał.","done","quest:sq_skadra=report;!flag:duel_killed"),
        o("Harek nie żyje.","done","quest:sq_skadra=report;flag:duel_killed"),
        o("Opowiedz o Hrothmirze.","hrothmir"),
        o("Podobno dosiadasz mamuta.","mammoth"),
        o("Odchodzę.","end")],
      alts=[("questdone:sq_skadra;race:drimhar","Skadra uderza się pięścią w pierś. „{g:Bracie|Siostro}. Harek zrobił ci miejsce przy ogniu.”"),
            ("questdone:sq_skadra","„Mały człowiek o wielkim sercu!” Skadra śmieje się tak, że drżą kości w jej warkoczach. „Siadaj przy ogniu, jesteś tu u siebie.”"),
            ("race:drimhar","Skadra uderza się pięścią w pierś. „Krew z gór! Co cię sprowadza do grodów, {g:bracie|siostro}? Mów jak {g:równy|równa} z równą.”")]),
    n("q","„Harek czeka przy bramie. W zeszłym roku wyniósł dwóch ludzi spod lawiny. Stań z nim do walki. Jeśli wytrzymasz, przyjmą cię przy naszym ogniu. Kto pierwszy opuści broń, przegrywa.”",[o("Walczmy!","end",None,"quest:sq_skadra;flag:duel_started;duel"),o("Nie dziś.","start")]),
    n("champion","„Harek czeka przy bramie grodu. Podejdź i stań z nim do próby. Gdy opuści broń, wróć do mnie.”",[o("Rozumiem.","start")]),
    n("mammoth","„Krwawy Kieł. Wychowałam go od małego, gdy wilki zagryzły mu matkę.” Uśmiecha się dziko. „Starszyzna mówiła, że kobieta nie poprowadzi klanu. Krwawy Kieł zdeptał ich namiot. Potem już nic nie mówili.”",[o("Rozumiem.","start")]),
    n("done","Skadra śmieje się tak, że drżą kości w jej warkoczach. „Masz w sobie odwagę! Weź to – i powiedz w swoich grodach, że Burza Północy cię szanuje.”",[
        o("[Przyjmij lancę z kła narwala]","end","quest:sq_skadra=report;!flag:duel_killed;race:drimhar","flag:duel_honored;complete:sq_skadra;give:narwhal_lance"),
        o("Przyjmuję twoje słowo.","end","quest:sq_skadra=report;!flag:duel_killed;!race:drimhar","flag:duel_honored;complete:sq_skadra;give:drimhar_furs"),
        o("Odejdę.","end","flag:duel_killed","fail:sq_skadra:Harek zginął po kapitulacji. Skadra uznała, że złamano warunki pojedynku.;rep:galithia:-5")],
      alts=[("flag:duel_killed","Skadra zdejmuje z haka pas Harka. „Powiem jego dzieciom, że stanął przed tobą i odłożył broń. Resztę powiedz im {g:sam|sama}.”"),("flag:duel_yielded","Skadra odwraca się do ludzi przy bramie. „Harek wróci do ognia o własnych siłach. Zróbcie mu miejsce. Nasz gość siada obok.”")]),
    n("hrothmir","„Duch Lodu. Na południu mówią na niego Orillan. U nas śpiewa się o wodzu, który przeprowadził pierwszą arkę przez lód, a po śmierci został bogiem gór, mrozu i walki. Kto ginie w bitwie, idzie prosto do niego.”",[o("Rozumiem.","start")]))

dlg("dlg_ashdath_elder",
    n("start","Elfka w pustynnej chuście, z zakrzywionym ostrzem u pasa. Jej oczy są wąskie od lat patrzenia w słońce. „Strażnicy Wydm pilnują wody i honoru. Szanuj jedno i drugie, a przejdziesz przez Barin-Amal.”",[
        o("Jak przetrwać na pustyni?","desert"),
        o("Kim są Strażnicy Wydm?","guardians"),
        o("Czy potrzebujecie pomocy na szlaku?","caravan_offer","!queststarted:sq_dune_caravan"),
        o("Jestem {g:gotów|gotowa} osłonić karawanę.","caravan_depart","quest:sq_dune_caravan=prepare|quest:sq_dune_caravan=escort"),
        o("Wóz ocalał. Nahir poległ.","caravan_report","quest:sq_dune_caravan=report"),
        o("Pokażesz mi, jak robicie tarcze i pancerze z płyt tarczogrzbietów?","sun_gear","!recipe:f_sun_helm"),
        o("Bywaj.","end")]),
    n("desert","„W porze Tigarusa piasek zabija szybciej niż skorpion. Woda, chusta, maść na słońce. Na piaskuny – woda.” Zniża głos. „A w Martwych Kotlinach… tam nawet my nie chodzimy.”",[o("Dzięki.","start")]),
    n("guardians","„Potomkowie tych, którzy zostali, gdy Lanarowie odeszli. Pilnujemy studni i grobów. Studnie dają życie, groby – pamięć. Jedno bez drugiego nic nie znaczy.”",[o("Rozumiem.","start")]),
    n("caravan_offer","„Na skraju Barin-Amal czekają ludzie, którym kończy się woda. Poślę wóz z beczkami. Nahir zna drogę, ale skorpionich jeźdźców widziano po obu stronach szlaku. Przyda się druga osoba przy wozie.”",[
        o("Pomogę Nahirowi.","caravan_depart",None,"quest:sq_dune_caravan"),o("Jeszcze nie teraz.","start")]),
    n("caravan_depart","„Nahir czeka przy wozie. Trzymaj się blisko, kiedy jeźdźcy zejdą z wydm. Woźnica stanie, jeśli któryś podejdzie do kół.”",[
        o("[Wyrusz z karawaną]","end","quest:sq_dune_caravan=prepare|quest:sq_dune_caravan=escort","flag:dune_caravan_departed;scenario:dune_caravan"),o("Potrzebuję chwili.","start")]),
    n("caravan_report","Ishara przez chwilę trzyma obie dłonie na brzegu stołu. „Ludzie dostali wodę. Nahir wykuwał groty przy tej samej studni, której dziś bronił. Woźnica przywiózł jego włócznię. Chcę, żeby dalej służyła komuś, kto osłania wędrowców.”",[
        o("[Przyjmij włócznię Nahira]","end","quest:sq_dune_caravan=report","give:dune_guardian_spear:1;complete:sq_dune_caravan")]),
    n("sun_gear","„Pokaż mi płytę tarczogrzbieta.” Ishara wskazuje klamry pod brzegiem tarczy. „Wierć przy krawędzi, tam skorupa jest cieńsza. W pancerzu zostaw luz między płytami, inaczej w upale będą się o siebie opierać. Na hełm i nagolenniki płytę wyginasz nad żarem, póki jest miękka.”",[
        o("Mam płytę. Zapiszę, gdzie wiercić.","start","item:tarczogrzbiet_plate","recipe:f_sun_shield;recipe:f_sun_armor;recipe:f_sun_helm;recipe:f_sun_greaves;flag:ashdath_sun_gear"),
        o("Przyniosę płytę.","start")]))

dlg("dlg_smuggler_ren",
    n("start","Półelf o miłym uśmiechu i czujnych oczach. Zanim się odezwie, sprawdza, kto stoi za tobą. „Szukasz czegoś, czego nie sprzedają świątynie? Dobrze {g:trafiłeś|trafiłaś}.”",[
        o("[Fałszywe Znamię] {g:Słyszałem|Słyszałam}, że… pomagasz czarownikom bez tatuażu.","mark","!flag:fake_mark"),
        o("Czym właściwie handlujesz?","goods"),
        RUM, o("Bywaj.","end")],
      alts=[("prof:smuggler","Ren mruga porozumiewawczo. „Ktoś z branży! Ceny dla przyjaciół, ale nie mów nikomu, że mam przyjaciół.”"),
            ("flag:fake_mark","Ren zerka na twoje przedramię i uśmiecha się z dumą. „Trzyma się, co? Moja najlepsza robota.”")]),
    n("goods","„Zioła, których kapłani nie lubią. Księgi, których nie ma w bibliotekach. Czasem informacje.” Wzrusza ramionami. „Wszystko, za co ktoś zapłaci, a nikt nie zapyta.”",[o("Rozumiem.","start")]),
    n("mark","„Pomagam? Ja tylko rysuję. Znak wygląda jak prawdziwy, z daleka strażnik może się pomylić. Kto zna te znaki, będzie ci patrzeć na ręce. Dwieście talorów.” Pochyla się. „Kapłani mówią, że fałszywy znak sprowadza przekleństwo. Ale kapłani dużo mówią.”",[
        o("Biorę. (200 talorów)","end","gold>=200","gold:-200;flag:fake_mark;msg:Ren tatuuje ci na przedramieniu znak żywiołu. Wygląda jak prawdziwy…;heresy:5"),o("Nie, dziękuję.","start")]),
    RUMN, RUMN2)

dlg("dlg_high_priest_pansus",
    n("start","Arcykapłan Dobromir, w szacie koloru ziemi po deszczu. „Pansus zna każde kłamstwo, bo sam je wymyślił – mówią ci, którzy go nie rozumieją. My mówimy: Pansus zna przetrwanie.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Czy to prawda, że Pansus bywał zdrajcą?","traitor"),
        o("Opowiedz o Złotej Wierzbie.","willow"),
        o("[Korzeń Złotej Wierzby] Podobno świątynia przechowuje kostur.","willow_staff","questdone:sq_rowni;!flag:willow_staff_given"),
        o("Bywaj.","end")]),
    n("traitor","„Pansus zrobił to, co musiał, by ziemia przetrwała. Czasem przetrwanie wygląda jak zdrada.” Uśmiecha się łagodnie. „Zapytaj rolnika, co myśli o ziarnie, które zakopuje w ziemi. Zdradza je czy ratuje?”",[o("Rozumiem.","start")]),
    n("willow","„Rosła tu, gdzie dziś stoi Kaldorn. Jej korzenie sięgały do serca ziemi, a liście były ze złota.” Spuszcza wzrok. „Najpierw zbierali liście z ziemi. Potem zabrakło im cierpliwości. Jej złoto wciąż krąży w monetach. I podobno wciąż pamięta.”",[o("Rozumiem.","start")]),
    n("willow_staff","Dobromir rozwija płótno, spod którego przebija ciepły blask bursztynu. „Poprzedni właściciel oddał go świątyni po tym, jak stracił majątek. Ty {g:stawiłeś|stawiłaś} czoło Równym Żywiołom. Jeśli zechcesz wziąć kostur, pamiętaj o jego cenie. Wzmacnia magię ziemi, ale przy targowaniu szczęście odwraca się od tego, kto go nosi.”",[
        o("[Weź kostur]","end","questdone:sq_rowni;!flag:willow_staff_given","flag:willow_staff_given;give:golden_willow_staff"),
        o("Zostawmy go w świątyni.","start")]))

dlg("dlg_high_priest_tigarus",
    n("start","Arcykapłanka Iriel, elfka o włosach w kolorze żaru, stoi przy wiecznym ogniu. „Płomień oczyszcza, {g:wędrowcze|wędrowczyni}. Tigarus opiekował się Lanarami i smokami. I wciąż patrzy na Mardanię.”",[
        o("[Kapłan] Chcę rozmawiać o wierze.","@role_priest"),
        o("Co łączyło Tigarusa ze smokami?","dragons"),
        o("Dlaczego ten ogień nigdy nie gaśnie?","fire"),
        o("Bywaj.","end")],
      alts=[("item:tigarus_key","Iriel zamiera w pół gestu. Ogień za jej plecami unosi się wyżej, choć nikt go nie podsycił. „Ty… niesiesz coś, co płonie jak On. Bądź {g:ostrożny|ostrożna}, {g:wędrowcze|wędrowczyni}. Bardzo {g:ostrożny|ostrożna}.”")]),
    n("dragons","„Ogniste smoki były jego dziećmi, Lanarowie – jego uczniami. Gdy Wojna Smoków niemal zgładziła jednych i drugich, Tigarus zapłakał ogniem.” Patrzy w płomienie. „Mówią, że ostatni z Burzowych wciąż śpi gdzieś w burzy. Chciałabym w to wierzyć.”",[
            o("Może to prawda.", "start", cond="!flag:dragon_slain;!flag:dragon_defeated_wild_blue_dragon;!flag:dragon_peace"),
            o("Dobrze wiedzieć, że przeżył.", "start", cond="flag:dragon_peace"),
            o("Przykro mi, że tak się skończyło.", "start", cond="flag:dragon_slain|flag:dragon_defeated_wild_blue_dragon"),
        ],
      alts=[("flag:dragon_slain|flag:dragon_defeated_wild_blue_dragon","„Ogniste smoki były jego dziećmi, Lanarowie – jego uczniami. Gdy Wojna Smoków niemal zgładziła jednych i drugich, Tigarus zapłakał ogniem.” Długo patrzy w płomienie. „Smok z Wichrowych Grzbietów nie żyje. Dziś o zmierzchu dołożę do ognia dwa polana zamiast jednego.”"),
            ("flag:dragon_peace","„Ogniste smoki były jego dziećmi, Lanarowie – jego uczniami. Gdy Wojna Smoków niemal zgładziła jednych i drugich, Tigarus zapłakał ogniem.” Patrzy w płomienie. „Nad Wichrowymi Grzbietami znów widziano błękit w burzy. Smok wrócił. Tego wieczoru płomień palił się wyżej.”")]),
    n("fire","„Bo pilnujemy go od trzech er. Każda kapłanka dokłada jedno polano o świcie i jedno o zmierzchu. Gdyby zgasł…” Uśmiecha się. „Nie zgaśnie.”",[o("Rozumiem.","start")]))

dlg("dlg_inquisitor_marek",
    n("start","Mężczyzna w szarym płaszczu z symbolami pięciu żywiołów. Ma oczy człowieka, który dawno przestał się dziwić. „Pokaż przedramię.” Patrzy długo. „…Idź.”",[
        FINE,
        o("Kogo ścigasz?","who"),
        o("Czy każdy mag bez Znamienia jest zły?","debate"),
        o("Bywaj.","end")],
      alts=[("heresy>=30","Inkwizytor nie odrywa wzroku od twojej twarzy. „Słyszałem o tobie. Ludzie widzieli rzeczy, których nie powinni widzieć.” Kładzie dłoń na rękojeści. „Daję ci jedną szansę: kapłan, pokuta, Znamię. Drugiej nie będzie.”"),
            ("flag:fake_mark","Inkwizytor patrzy na twoje przedramię dłużej, niż powinien. Bardzo długo. „…Ładny znak. Kto ci go zrobił?” Nie czeka na odpowiedź. „Idź.”"),
            ("!nolicence","Inkwizytor zerka na Znamię i kiwa głową z szacunkiem. „{g:Kapłan|Kapłanka}. Dobrze. Idź z bogami.”")]),
    n("fine_paid","Inkwizytor chowa monety do sakwy i coś zapisuje w księdze. „Twoje imię jest czyste. Następnym razem nie skończy się na pieniądzach.”",[o("Rozumiem.","start")],
      alts=[("wanted","Inkwizytor kręci głową. „Za mało. Wróć z pełną kwotą.”")]),
    n("who","„Guślarzy. Fałszerzy Znamion. Wyznawców Kainera. Magia bez kultu to świętokradztwo – a magia śmierci to wyrok dla całego królestwa.”",[o("Rozumiem.","start")]),
    n("debate","Marek milczy chwilę. „Nie. Ale każdy jest niebezpieczny. Widziałem chłopca, który spalił wieś, bo nikt go nie nauczył, jak przestać.” Odwraca wzrok. „Znamię to nie kaganiec. To nauczyciel. A ja jestem od tych, którzy nie chcą się uczyć.”",[o("Rozumiem.","start")]))

dlg("dlg_thorgar_dummy", n("start","Thorgar wodzi palcem po mapie podziemnych korytarzy. „Nie teraz. Mam jeszcze szyby do sprawdzenia.”",[o("Bywaj.", "end")]))
# Ślady i sceny dostępne na mapie.
dlg("dlg_white_lady",
    n("start","Biały jedwab porusza się na lodzie. „Akademia mówi, że zdradziłam. Spytaj ich kiedyś, ilu Lanarów by przeżyło, gdyby słuchali mnie, a nie swojej dumy.”",[
        o("Co naprawdę zrobiłaś?","answer","near:biala_pani;!flag:white_lady_dead"),
        o("[Przeczytaj glify]","glyph"),
        o("Odejdź.","end")],
      alts=[("flag:white_lady_dead","Spod opadłych nici wyłania się napis."),("!near:biala_pani","Za przegrodą widać ślady glifów i biały jedwab.")]),
    n("answer","„Policzyłam, ilu nas zostało. Oni woleli umierać pięknie.” W jedwabiu rozwierają się oczy – dziesiątki oczu. „Za to wycięli mi trzecie. Jak wrócisz do uczonych, spytaj, kto spisał ich wyrok.”",[
        o("[Zapamiętaj jej słowa]","glyph",None,"flag:white_lady_heard")]),
    n("glyph","Pod trzema kreskami wyryto oko. Napis głosi, że Klucz Płonącego Oka – tak Lanarowie nazywali Klucz Tigarusa – powierzono ostatniemu z Burzowych. Ma go oddać temu, kto umie przemówić przez Oko.",[
        o("[Zapisz glify]","end","!flag:read_glyphs","flag:read_glyphs;journal:Glify z Twierdzy łączą ostatniego z Burzowych z Okiem Lanara."),
        o("Odejdź.","end")],
      alts=[("flag:matched_lanar_eye","Trzy kreski, tak jak na szkicu Thorena. Pod nimi napis: Klucz Płonącego Oka – Klucz Tigarusa – powierzono ostatniemu z Burzowych. Ma czekać na kogoś, kto umie przemówić przez Oko.")]))

LEAVE = o("Odejdź.","end")
def clue(id, text, action, cond, choice="[Zapisz w dzienniku]"):
    dlg(id,n("start",text,[o(choice,"end",cond,action),LEAVE]))

clue("dlg_wojslaw_clue","Pod przegniłym płaszczem leży trzonek siekiery. Z jednej strony są różnej długości kreski, obok nich imiona napisane ręką dziecka.",
     "flag:wojslaw_clue;journal:W jaskini leży trzonek siekiery Wojsława z imionami dzieci i kreskami ich wzrostu.","!flag:wojslaw_clue")
dlg("dlg_wojslaw_family",
    n("start","Na niskiej ławie przy ścianie kuźni stoi kubek z uchem przewiązanym sznurkiem. Kobieta odgarnia z niego trociny. „Wojsław zawsze pił z tego. Mówił, że ucho naprawi po robocie.”",[
        o("W jaskini został trzonek z imionami dzieci.","told","flag:wojslaw_clue;!flag:wojslaw_family_told"),
        o("Czy ktoś poszedł go szukać?","search","!flag:wojslaw_family_told"),o("Zostawię cię na chwilę.","end")],
      alts=[("flag:wojslaw_family_told","Kubek wciąż stoi na ławie, teraz odwrócony dnem do góry.")]),
    n("search","„Fenwick poszedł. Wrócił sam. Za każdym razem, kiedy słyszę kroki przy kuźni, jeszcze wyglądam.”",[LEAVE]),
    n("told","„Tę najkrótszą kreskę wyciął dla najmłodszej. Powiem im dziś po kolacji.”",[
        o("Niech ktoś z tobą posiedzi.","end",None,"flag:wojslaw_family_told;journal:{g:Powiedziałem|Powiedziałam} siostrze Wojsława, co się z nim stało.")]))
clue("dlg_born_manifest","Na liście ładunków ostatni wóz dopisano węglem. Obok ktoś zaznaczył, że zawrócił przed napaścią.",
     "flag:born_manifest;journal:Rejestr z Bastionu potwierdza, że ostatni wóz karawany Borna zawrócił.","!flag:born_manifest")
dlg("dlg_wiesna_rope",
    n("start","Sznur tkwi w trzcinie, wysoko nad wodą. Jeden koniec spuchł od wilgoci, w drugim węzeł obwiązano dwiema nitkami.",[
        o("[Zabierz sznur do Wiesny]","end","!flag:wiesna_rope","flag:wiesna_rope;journal:Na brzegu rozlewiska został sznur z węzłem przewiązanym dwiema nitkami."), LEAVE],
      alts=[("flag:wiesna_rope","W miejscu, gdzie wisiał sznur, łodygi trzciny są przygięte i odbarwione.")]))
clue("dlg_slonogrod_manifest","Spod przewróconej ławy wychyla się oprawiona w skórę księga. Spis załóg da się odczytać tam, gdzie kartki ocalił przyschnięty wosk.",
     "flag:slonogrod_manifest;journal:Z doków udało się wydobyć księgę załóg Słonogrodu.","!flag:slonogrod_manifest","[Zabierz księgę]")
clue("dlg_uspieni_sarcophagus","Spod oszronionego wieku ciągnie się pęknięcie. Zaczyna się od wewnątrz, na wysokości dłoni.",
     "flag:uspieni_observed;journal:W sarkofagu Uśpionego jest rysa biegnąca od wewnątrz.","!flag:uspieni_observed")

dlg("dlg_kurrak_barrow",
    n("start","Kopiec rozkopano od zachodu – tam, gdzie Valoranie kładą głowy zmarłych. W wyrwie leżą piszczele i żebra, ale ani jednej czaszki. Na ziemi zastygł popiół, a w nim tkwi pióro kurhańca, którego końcówkę zabarwiono na czerwono.",[
        o("[Weź pióro i zapisz w dzienniku]","end","!flag:kurrak_barrow","flag:kurrak_barrow;discover:krwawe_piora;journal:Na Wzgórzach Kurhanów ktoś wykopał czaszki z grobów Valoran. Popiół i czerwone pióro kurhańca prowadzą do obozu Krwawych Piór."),
        LEAVE],
      alts=[("questdone:sq_kurrak","Ktoś zasypał wyrwę i ułożył na kopcu krąg z rzecznych kamieni."),
            ("flag:kurrak_barrow","Wyrwa w kopcu zdążyła się już obsypać. Popiół rozwiał wiatr.")]))
dlg("dlg_kurrak_skulls",
    n("start","Na stelażu z wierzbowych gałęzi wisi siedem czaszek. Każdą pomalowano popiołem w znak ognia, a spod oczodołów zwisają czerwone pióra. Pod stelażem tli się żar.",[
        o("[Zdejmij czaszki]","taken","flag:kurrak_dead;!flag:valoran_skulls_taken","flag:valoran_skulls_taken;give:valoran_skulls:1;journal:Czaszki z kurhanów są u mnie. Trzeba je oddać Orvaldowi w Graven."),
        o("[Po cichu zdejmij czaszki]","taken","!flag:kurrak_dead;status:stealth;!flag:valoran_skulls_taken","flag:valoran_skulls_taken;give:valoran_skulls:1;journal:{g:Zdjąłem|Zdjęłam} czaszki ze stelaża, zanim Kurrak się zorientował. Trzeba je oddać Orvaldowi w Graven."),
        o("[Sięgnij po czaszki]","guarded","!flag:kurrak_dead;!status:stealth;!flag:valoran_skulls_taken"),
        LEAVE],
      alts=[("flag:valoran_skulls_taken","Stelaż stoi pusty. Żar pod nim zgasł, zostały tylko czerwone pióra.")]),
    n("guarded","Ledwie wyciągasz rękę, gobliny przy ognisku podnoszą głowy, a szaman zaczyna zawodzić. Na stelaż patrzy cały obóz. Nie zdejmiesz czaszek, dopóki nie pokonasz Kurraka albo nie podejdziesz niezauważenie.",[LEAVE]),
    n("taken","Owijasz czaszki rzemieniem. Są lżejsze, niż się {g:spodziewałeś|spodziewałaś} – i ciepłe od żaru.",[LEAVE]))

dlg("dlg_poacher_camp",
    n("start","Pod płótnem trzepoczą ptaki. Zasuwę można podnieść od strony lasu. Na skrzyni leży rachunek z odciskiem kupieckiej pieczęci.",[
        o("[Uwolnij liściopióry i zabierz rachunek]","freed","!flag:poachers_released;!questdone:sq_lisciopior","release_birds;journal:Liściopióry wróciły do puszczy. Rachunek wskaże Aelirze nabywcę piór."),
        LEAVE],
      alts=[("flag:poachers_released","Klatki stoją otwarte. Na jednej zasuwie zostało pióro.")]),
    n("freed","Pierwszy ptak przysiada na zasuwie. Dopiero kiedy pozostałe trzepoczą w krzakach, sam podrywa się do lotu.",[LEAVE]))

dlg("dlg_arenda_tiara",
    n("start","Między korzeniami tkwi ciemna obręcz. Srebro prześwituje tylko na krawędzi. Korzenie, które jej dotykają, są żywe i wilgotne, ale krok dalej przechodzą w szary kamień. Granica biegnie równo wokół obręczy, jakby to ona trzymała kamień z dala od lasu.",[
        o("[Przyjrzyj się granicy korzeni]","roots","!flag:arenda_tiara_decided"),
        o("[Zapieczętuj tiarę pod korzeniami]","end","flag:arenda_grove_cleansed;!flag:arenda_tiara_taken;!flag:arenda_tiara_left;!has:stone_tiara","leave_tiara;journal:Kamienna Tiara została zapieczętowana pod korzeniami w Sercu Lasu. Trzeba powiedzieć o tym Hrodvarowi."),
        o("[Zabierz tiarę]","end","flag:arenda_grove_cleansed;!flag:arenda_tiara_taken;!flag:arenda_tiara_left;!has:stone_tiara","take_tiara;journal:Kamienna Tiara zabrana z korzeni w Sercu Lasu. Granica kamienia nie ma się już czego trzymać."),
        o("[Masz już tiarę] Obejrzyj miejsce, w którym leżała.","end","flag:arenda_grove_cleansed;has:stone_tiara;!flag:arenda_tiara_decided","take_tiara"),
        o("[Ułóż kamienie pieczętne wokół pustego miejsca]","end","flag:arenda_tiara_taken;quest:sq_tiara_seal=seal;item:arenda_seal_stones","seal_grove;journal:Kamienie pieczętne kręgu leżą wokół pustego miejsca po tiarze. Kamienienie Serca Lasu stanęło."),
        LEAVE],
      alts=[("flag:arenda_seal_done","W miejscu po obręczy leżą kamienie kręgu, wciśnięte w mech. Szara granica stanęła – dalej nie pełznie, ale też się nie cofa."),
            ("flag:arenda_roots_stone","Pusty ślad po obręczy otacza szary pierścień. Kamień wspiął się po korzeniach na wysokość kolan i trzeszczy cicho, jakby rósł."),
            ("flag:arenda_tiara_taken","Na kamieniu został ślad w kształcie obręczy. Szara granica drgnęła i przesunęła się o palec w stronę żywych korzeni."),
            ("flag:arenda_tiara_left","Korzenie zamknęły się nad obręczą. Szara granica cofnęła się o krok, a pod korą znowu płynie sok.")]),
    n("roots","Klękasz przy granicy. Po jednej stronie kora pęka pod paznokciem, po drugiej zgrzyta jak łupek. Od obręczy bije chłód – nie zimno metalu, tylko ciężar, jakby wciągała w siebie moc ziemi, która inaczej zamieniłaby las w skałę. Gdyby ją zabrać, granica nie miałaby się czego trzymać.",[
        o("Wróć do obręczy.","start")]))
FURN_OPTS = [("chest", "Zamów skrzynię", "!housefurn:chest"), ("chest2", "Okuj skrzynię", "housefurn:chest;!housefurn:chest2"),
             ("fireplace", "Postaw kominek", "!housefurn:fireplace"), ("alchemy", "Zamów stół alchemiczny", "!housefurn:alchemy"), ("anvil", "Zamów kowadło", "!housefurn:anvil")]
dlg("dlg_house",
    n("start","Przy drzwiach przybito tabliczkę: „Na sprzedaż. Pytać w radzie osady.” {housename}. {housedesc}\n\nCena: {houseprice}. Rada sprzeda dom komuś, kto ma w królestwie reputację co najmniej {houserep}. {housenote}\n\n{houseblock}",
      [o("[Kup dom – {houseprice}]","start","!house","buy_house"),
       o("Co dostanę razem z domem?","about","!house")] +
      [o("[" + label + " – {furnprice:" + fid + "}] {furndesc:" + fid + "}","start","house;" + cond,"buy_furn:" + fid) for fid, label, cond in FURN_OPTS] +
      [LEAVE],
      alts=[("house","Na tabliczce przy drzwiach wypisano: „{name} – własność”. {houseowneddesc}\n\nWyposażenie zamawiasz tutaj – rzemieślnicy przyniosą je od razu. {housenote}")]),
    n("about","Dom kupujesz raz i na zawsze. Łóżko jest w cenie: śpisz w nim za darmo i wstajesz w pełni sił, a nikt nie zakłóci ci snu.\n\nPotem możesz go urządzić: skrzynia trzyma rzeczy, które nie obciążają postaci, kominek daje ciepłe światło i pozwala gotować, a stół alchemiczny i kowadło zastąpią wizytę u alchemika czy w kuźni. W stolicach wszystko jest droższe, na wsi – najtaniej.",[o("Rozumiem.","start")]))
dlg("dlg_home_bed",
    n("start","Twoje łóżko. We własnym domu nikt nie zakłóci ci snu.",[
        o("[Prześpij się do rana (8 h)]","end",None,"home_sleep"),
        o("[Odpocznij krótko]","end",None,"screen:rest"),
        LEAVE],
      alts=[("housefurn:fireplace","Twoje łóżko. W kominku żarzą się węgle, a nikt nie zakłóci ci snu.")]))
# ---------------- starcia z celem i jarmark
dlg("dlg_ford_tracks",
    n("start","Koleiny skręcają z traktu ku staremu brodowi. W błocie odcisk podkowy, plama smaru z osi i świeże ślady butów – kilka par.",[
        o("[Idź śladem do brodu]","end","quest:sq_lost_wagon=search","scenario:ford"),
        LEAVE],
      alts=[("flag:ford_wagon_saved","Koleiny prowadzą już prosto do miasta. Ktoś zasypał dziurę w trakcie i postawił znak: „Tędy bezpiecznie – Tobiasz”."),
            ("flag:ford_wagon_lost","Przy brodzie leży rozbita beczka. Nurt zabrał resztę."),
            ("!queststarted:sq_lost_wagon","Stary drogowskaz pokazuje bród na Atherze. Nikt tędy ostatnio nie jeździ – woźnice wolą most.")]))
dlg("dlg_camp_path",
    n("start","Ścieżka między świerkami. Ślady wielu butów i kół wozu, na korze wycięte znaki. Zza wzgórza ciągnie dym z obozu.",[
        o("[Podkradnij się do obozu rozbójników]","end","quest:sq_bell_camp=camp","scenario:camp"),
        LEAVE],
      alts=[("flag:camp_done","Obóz za wzgórzem stoi pusty. Dzwon ktoś zdjął i zakopał w błocie."),
            ("!queststarted:sq_bell_camp","Ścieżka znika między świerkami. Ktoś wyciął na korze znaki – nie wyglądają przyjaźnie.")]))
dlg("dlg_fair_contest",
    n("start","{npc} stoi przy tablicy z kredą, za nią snopy, tarcza z wieńcem i ławka dla śpiewaków. „Jarmarczne zawody! Wpisowe dziesięć talorów, w nagrodę sakiewka i chwała. Każdy startuje raz na jarmark.”",[
        o("[Rzut snopem – Siła i Kondycja]","start","fair","contest:sila"),
        o("[Strzelanie do wieńca – Zręczność, Percepcja i Strzelectwo]","start","fair","contest:zrecznosc"),
        o("[Przyśpiewki – Ogłada, Siła Woli i Handel]","start","fair","contest:oglada"),
        o("Jak się wygrywa?","rules"),
        LEAVE],
      alts=[("festival:swieto_plonow","{npc} stoi przy tablicy z kredą, za nią snopy, tarcza z wieńcem i ławka dla śpiewaków. „Wielkie zawody dożynkowe! Wpisowe dziesięć talorów, dla zwycięzcy sto talorów i dożynkowy wianuszek. Każdy startuje raz na jarmark.”")]),
    n("rules","„Trzech rywali, jeden rzut, jedna strzała, jedna przyśpiewka – zależnie, co wybierzesz. Pierwsze miejsce: sześćdziesiąt talorów, drugie: dwadzieścia pięć, trzecie: zwrot wpisowego. W Święto Plonów płacimy więcej, a zwycięzca otrzymuje wieniec dożynkowy.”",[o("Rozumiem.","start")]))
dlg("dlg_fair_wilhelm",
    n("start","Wilhelm siedzi na beczce i liczy straty na palcach. „Połowa moich wozów nie dojechała na jarmark. Banda znad Czarnego Lustra.”",[
        o("Opowiedz o bandzie.","q","!queststarted:sq_bell_camp"),
        o("Obóz nad Czarnym Lustrem rozbity.","report","quest:sq_bell_camp=report"),
        o("Obóz rozbity.","thanks","questdone:sq_bell_camp"),
        LEAVE],
      alts=[
            ("questdone:sq_bell_camp;flag:camp_silent", "Wilhelm podnosi kufel. „Wszystkie beczki całe! Przy moim stole zawsze znajdzie się dla ciebie miejsce.”"),
            ("questdone:sq_bell_camp", "Wilhelm kiwa głową. „Część towaru spłonęła, ale wozy znów jeżdżą. Dziękuję.”"),
            ("quest:sq_bell_camp=report", "Wilhelm zrywa się z ławy. „No i co? Mów!”"),
            ("quest:sq_bell_camp=camp", "Wilhelm siedzi w Marwen nad stygnącym piwem. „Czekam na wieści znad Czarnego Lustra. Nie spiesz się – ale też się nie ociągaj.”"),
        ]),
    n("report","Wilhelm słucha, nie mrugając.",[
        o("Dzwon nawet nie drgnął. Twoje beczki są całe.","end","flag:camp_silent","complete:sq_bell_camp;gold:250;rep:ligort:5;give:fur_cloak"),
        o("Zadzwonili. Zanim ich dobiłem, podpalili namiot z łupem.","end","!flag:camp_silent","complete:sq_bell_camp;gold:100;rep:ligort:3")],
      alts=[("flag:camp_silent","Wilhelm łapie cię za ramiona. „Bez alarmu? Wszystko całe?” Śmieje się na całe gardło i odlicza monety. „Weź też ten płaszcz – szyty na zamówienie dla kogoś, kto już go nie odbierze.”"),
            ("!flag:camp_silent","Wilhelm wzdycha ciężko. „Lepiej połowa niż nic. Banda rozbita – to najważniejsze.” Odlicza monety.")]),
    n("q","„Mają obóz za palisadą nad Czarnym Lustrem, w Ligorcie. I dzwon – jak zadzwoni, z lasu zleci się reszta bandy. Trzymają przy ognisku chłopaka na posyłki, szybkiego jak zając. Złap go, zanim dobiegnie do dzwonu, a herszta weźmiesz bez odsieczy.” Zaciska pięści. „Co znajdziesz w namiocie herszta poza moimi beczkami – twoje. Ja wracam do Marwen i tam poczekam na wieści, choćby jarmark dawno się skończył. Zapłacę, jak wrócisz.”",[
        o("Zajmę się tym.","end",None,"quest:sq_bell_camp;discover:czarne_lustro;discover:marwen;journal:Wilhelm wraca do Marwen i tam czeka na wieści – także po jarmarku."),o("Nie teraz.","start")]),
    n("thanks","„Ludzie mówią, że ktoś rozbił bandę znad Czarnego Lustra. Wiem, kto.” Wilhelm uśmiecha się szeroko.",[o("Bywaj.","end")]))
dlg("dlg_fair_merchant",
    n("start","Kupiec jarmarczny zachwala towar z czterech królestw: miody z Ankandilu, futra z północy, kamienie runiczne z gnomich warsztatów. „Tylko na jarmarku, tylko w tym tygodniu!”",[LEAVE]))
dlg("dlg_fair_tobiasz",
    n("start","Tobiasz rozkłada towar na kramie. „{name}! Bez ciebie leżałbym na dnie brodu razem z beczkami. Dla ciebie wszystko taniej – i zawsze coś ekstra.”",[LEAVE]))
# Festiwal Łowiecki (Kaldorn, 1–7 Wichrznia): Saelor z Zielonej Grani i zadanie „Wielkie łowy” (Game.ApplyFestival, ApplyGreatHunt)
dlg("dlg_hunter_saelor",
    n("start","Wysoki elf w zielonym płaszczu napina i luzuje cięciwę, nie spuszczając oczu z tarcz ustawianych na placu. „{hello}. Saelor, z Zielonej Grani. Przyjeżdżam na każdy Festiwal Łowiecki. Rycerze polują z psami i nagonką, my – z łukiem.”",[
        o("Co to za festiwal?","fest"),
        o("Szukasz kogoś na łowy?","offer","festival:festiwal_lowiecki;loc:kaldorn;!queststarted:sq_great_hunt"),
        o("[Wielkie łowy] Mam brodę prastarego trolla.","report","quest:sq_great_hunt;item:ancient_troll_beard"),
        o("Gdzie mam szukać trolla?","where","quest:sq_great_hunt;!item:ancient_troll_beard"),
        o("Kiedy znów będzie Festiwal Łowiecki?","when","!festival:festiwal_lowiecki"),
        LEAVE],
      alts=[("questdone:sq_great_hunt;loc:zielona_gran","Saelor wygładza lotki przy Długim Placu. „{name}! Broda wisi w Domu Łowców, nad samymi drzwiami. Dzieci przychodzą ją oglądać, a starzy łowcy udają, że wcale ich to nie obchodzi.”"),
            ("questdone:sq_great_hunt","Saelor unosi łuk na powitanie. „{name}! W Kaldornie wciąż mówią o twoim trollu. Rycerze z Akademii udają, że to nic takiego, ale każdy chciał dotknąć tej brody.”"),
            ("quest:sq_great_hunt;item:ancient_troll_beard","Saelor zrywa się z ławy, zanim zdążysz coś powiedzieć. „Czuć od ciebie żywicę i mech. Mów – {g:znalazłeś|znalazłaś} go?”"),
            ("quest:sq_great_hunt","Saelor siedzi na ławie pod karczmą i struga drzewca strzał. „Jeszcze tu jestem. Bez tej brody nie wracam do Grani.”"),
            ("loc:zielona_gran","Saelor wygładza lotki przy Długim Placu. „{hello}. Jeśli lubisz łowy, przyjedź do Kaldornu na Festiwal Łowiecki. Zaczyna się pierwszego dnia Wichrznia, z pierwszym dniem jesieni – tam wszyscy się spotykamy.”")],
      returnText="Saelor sprawdza palcem cięciwę. „Coś jeszcze?”"),
    n("fest","„Rycerze i szlachta przez tydzień polują w lasach wokół Kaldornu, a zdobycz idzie na ucztę. Wieczorami pieśni, bardowie i walki na Amfiteatrze. Ostatniego dnia wypuszczają na arenę to, co złapali żywcem: wilki, niedźwiedzie, czasem trolla.” Uśmiecha się krzywo. „A zawody strzeleckie zwykle wygrywa ktoś z Zielonej Grani.”",[
        o("Rozumiem.","start")]),
    n("when","„Pierwszego dnia Wichrznia, kiedy zaczyna się pora Buaana. Trwa tydzień. Zajrzyj do kalendarza – nie pomylisz się.”",[o("Zapamiętam.","start")]),
    n("offer","Saelor odkłada łuk na kolana. „Rycerze łapią na arenę wilki i niedźwiedzie. Ale nasi tropiciele widzieli w Bezkresnej Puszczy coś większego. Prastarego trolla leśnego – wyższego niż dwóch ludzi, ze świerczkami na grzbiecie. Takiego nikt nie zaciągnie na arenę. Takiego trzeba ubić w lesie.”\n\n„Przynieś mi jego brodę – zawiśnie w Domu Łowców w Zielonej Grani. W zamian dostaniesz łuk, który mój ojciec zrobił na turniej. Nikomu dotąd nie umiałem go oddać.”",[
        o("Zapoluję na niego.","end",None,"quest:sq_great_hunt;discover:bezkresna_puszcza;journal:Saelor z Zielonej Grani czeka w Kaldornie na brodę prastarego trolla leśnego z Bezkresnej Puszczy."),
        o("Prastary? To znaczy jak stary?","age"),
        o("Nie teraz.","start")]),
    n("age","„Trolle rosną przez całe życie. Zwykły ma trzy metry, ten – ponad pięć. Świerk na jego grzbiecie ma pień grubości mojego przedramienia, a takie drzewo rośnie dziesiątki lat. Może być starszy niż mury Kaldornu.”",[
        o("Zapoluję na niego.","end",None,"quest:sq_great_hunt;discover:bezkresna_puszcza;journal:Saelor z Zielonej Grani czeka w Kaldornie na brodę prastarego trolla leśnego z Bezkresnej Puszczy."),
        o("Nie teraz.","start")]),
    n("where","„Bezkresna Puszcza, na zachód stąd. Szukaj w głębi lasu, z dala od miejsca, gdzie wchodzisz między drzewa. Stoi bez ruchu jak zarośnięty pień i zobaczysz go dopiero z bliska.”",[o("Dzięki.","start")]),
    n("report","Saelor bierze omszałą brodę w obie dłonie. Między porostami tkwią korzonki młodego świerka. Długo milczy, potem odwija z płótna łuk z jasnego jesionu.",[
        o("[Przyjmij łuk]","end","festival:festiwal_lowiecki;item:ancient_troll_beard","take:ancient_troll_beard:1;give:saelor_bow:1;gold:150;rep:ligort:3;complete:sq_great_hunt;msg:Saelor unosi brodę nad głowę. Plac milknie, a potem wybucha wiwatami. Łowczy królewski wręcza ci sakiewkę – nagrodę za najlepsze trofeum festiwalu."),
        o("[Przyjmij łuk]","end","!festival:festiwal_lowiecki;item:ancient_troll_beard","take:ancient_troll_beard:1;give:saelor_bow:1;complete:sq_great_hunt")],
      alts=[("festival:festiwal_lowiecki","Saelor bierze omszałą brodę w obie dłonie. Wokół zbiera się tłum – giermkowie, rycerze, łucznicy z Grani. „Tego festiwal jeszcze nie widział.” Odwija z płótna łuk z jasnego jesionu. „Szept Jesionu. Ojciec mówił, że kiedyś trafi do kogoś, kto na niego zasłuży.”"),
            ("!festival:festiwal_lowiecki","Saelor bierze omszałą brodę w obie dłonie. „Festiwal się skończył, ale w Grani i tak będą o tym śpiewać.” Odwija z płótna łuk z jasnego jesionu. „Szept Jesionu. Ojciec mówił, że kiedyś trafi do kogoś, kto na niego zasłuży.”")]))
dlg("dlg_galithia_followup",
    n("start","Na desce wiszą stare ogłoszenia. Papier zdążył zżółknąć.",[
        o("Przeczytaj meldunek spod palisady.","gates","flag:ending_chosen;var:story_ending>0"),
        o("Przeczytaj ogłoszenie o Słonogrodzie.","port","flag:gunnar_manifest;questdone:sq_slonogrod"),
        o("Spytaj o ludzi z traktu.","refugees","flag:road_refugees_helped;loc:walenhall"),
        o("Przeczytaj ogłoszenie o trakcie przez Las Ostatniej Pieśni.","forest_trail","flag:arenda_trail_open"),LEAVE],
      alts=[(c,"Na desce przybito nowe wieści spod Lipowego Gaju i z Walenhall.") for c in ("flag:ending_chosen;var:story_ending>0","flag:gunnar_manifest;questdone:sq_slonogrod","flag:road_refugees_helped;loc:walenhall","flag:arenda_trail_open")]),
    n("gates","Pierwsza warta od dawna wróciła bez meldunku o umarłych. Kto może, ma pomóc przy odbudowie kładki.",[LEAVE],
      alts=[("var:story_ending=2","Warty pozostają podwojone. Falham wysłał ludzi z wiadomością, że piąty Klucz jest w rękach żywych."),
            ("var:story_ending=3","Straż ostrzega: po zmroku na zachodnią drogę wychodzi się na własną odpowiedzialność. Z Rubieży idą kolumny. Kto może, niech nocuje wewnątrz palisady.")]),
    n("port","Gunnar szuka ludzi, którzy poznają stare nabrzeże po znakach pod wodą. Przy ogłoszeniu przypięto odpis listy załóg.",[LEAVE]),
    n("forest_trail","„Z rozkazu kasztelana Hrodvara: trakt z Walenhall przez Las Ostatniej Pieśni znów jest otwarty dla wozów i pieszych. Druidzi z kręgu Arendy oparli pieczęć na tym, co zostało w Sercu Lasu. Kto zobaczy kamieniejące korzenie, niech zgłosi to straży.” Pod spodem ktoś dopisał węglem: „Nareszcie”.",[LEAVE]),
    n("refugees","Ktoś woła cię zza wozu. Poznajesz tę samą rodzinę. Dziecko ściska pod pachą worek mąki. „Dzięki twoim zapasom dotarliśmy do portu. Teraz pomagam przy noszeniu, patrz.”",[LEAVE]))

for id,source,text in [
    ("ice","Pod lodem przy porzuconym hełmie słychać głos, jakby ktoś mówił przez zamarzniętą wodę:","„Na wygnanie wziąłem ciepły płaszcz. Handlarz, któremu zabrałem konia, został bez niczego. Nadal pamiętam, na którą nogę kulał.”"),
    ("water","Na płaskim kamieniu nad wodą wyryto rząd słów. Litery wypełnił muł:","„Gdy ludzie Erwina zapytali o przysięgę, jeden z nas umiał ją jeszcze powtórzyć bez wahania. To od niego nauczyłem się, jak brzmi kłamstwo na głos.”"),
    ("earth","W korzeniach przewróconego dębu tkwi zbutwiała tarcza. Na jej wewnętrznej stronie ktoś wyciął nożem:","„Wyrok odczytano publicznie. Potem kazano nam przejść przez miasto w milczeniu, jakby nikt nie znał powodu wygnania.”"),
    ("air","Na suchej gałęzi wisi strzęp chorągwi. Na płótnie wypisano węglem:","„Na dworze układali o nas pieśni. Moi ludzie śpiewali je, zanim otworzyli cudzy spichlerz.”"),
    ("fire","Na okopconej ścianie jaskini, nad dawnym paleniskiem, wydrapano słowa:","„Pierwszy raz w tej jaskini wołaliśmy o ogień. Odezwało się coś, co znało imiona ludzi, których zostawiliśmy po drodze.”")]:
    clue("dlg_rowny_"+id,source+" "+text,"flag:rowny_testimony_"+id+";journal:"+text,"!flag:rowny_testimony_"+id)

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
    n("q","„Statek z Atelborn wyładował sześć worków mąki – dar tamtejszej świątyni dla uchodźców. Do mojej kuchni doszły dwa.” Stuka chochlą o kocioł. „Osmund z magazynu mówi, że tyle było w kwicie. A ja mówię, że w porcie kłamie się szybciej, niż łowi ryby. Znajdź resztę, a kapitanat da ci bilet na rejs.”",[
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
    n("store","„Sól, smołę, liny. I to, co kapitanat każe przechować.” Wzrusza ramionami. „Mąka z Atelborn? Dwa worki. Jak w kwicie.”",[o("Rozumiem.","start")],
        alts=[
            ("flag:flour_osmund_spared", "„Sól, smołę, liny. A o mące powiedziałem ci już wszystko. Słowa dotrzymam i odpracuję to u Bryn.”"),
            ("flag:flour_osmund_reported", "„Sól, smołę, liny. O mąkę pytaj straż. Nie mam już nic do ukrycia.”"),
            ("flag:flour_osmund_talked", "„Powiedziałem ci już, gdzie schowałem worki. Nie każ mi powtarzać.”"),
        ]),
    n("confront","Osmund blednie i zerka na drzwi, jakby liczył, ile do nich kroków. „Żona i dwie córki siedzą w Lipowym Gaju, pod samą palisadą. Kapitan Mewy weźmie je na pokład za cztery worki mąki – u niego na statku głodują gorzej niż tutaj.” Przełyka ślinę. „Schowałem je u siebie w domu, w skrzyni pod sieciami. Jeszcze nie zdążyłem oddać.”",[
        o("Powiem o tym Hrodvarowi.","report",None,"flag:flour_osmund_talked;flag:flour_osmund_reported;flag:flour_shed_known;rep:galithia:3;journal:Osmund schował cztery worki w skrzyni u siebie w domu. {g:Zgłosiłem|Zgłosiłam} to kasztelanowi Hrodvarowi."),
        o("Oddaj mąkę uchodźcom, a ja nic nie {g:widziałem|widziałam}.","spare",None,"flag:flour_osmund_talked;flag:flour_osmund_spared;flag:flour_shed_known;journal:Osmund schował cztery worki w skrzyni u siebie w domu. Obiecał, że odpracuje to w kuchni Bryn.")]),
    n("report","„Rozumiem.” Osmund siada na beczce i zakrywa twarz dłońmi. „Dom nie jest zamknięty. Zabierz worki, zanim przyjdzie straż.”",[LEAVE]),
    n("spare","Osmund kiwa głową tak szybko, że trzęsie mu się broda. „Odpracuję. Będę nosił Bryn wodę, aż odrobię każdy worek. Dom nie jest zamknięty – zabierz je.”",[LEAVE]))
dlg("dlg_flour_ledger",
    n("start","Na pulpicie przy przystani leży księga w skórzanej oprawie, przyciśnięta kamieniem przed wiatrem. Ostatni wpis: „Transport kupiecki z Atelborn – dar świątyni dla kuchni portowej, worków 6”. Ktoś przekreślił szóstkę i wpisał dwójkę – innym atramentem.",[
        o("[Zapamiętaj wpis]","end","quest:sq_flour;!flag:flour_ledger","flag:flour_ledger;journal:W księdze wyładunków ktoś przerobił sześć worków mąki na dwa, innym atramentem. Osmund ma coś do wyjaśnienia."),
        o("[Obejrzyj deski pomostu]","trail","quest:sq_flour;flag:flour_ledger;!flag:flour_found"),
        LEAVE]),
    n("trail","Między deskami pomostu bieli się mąka. Ciągnie się wąską smugą wzdłuż nabrzeża, aż pod drzwi domu magazyniera Osmunda – jakby ktoś niósł na plecach przetarty worek.",[
        o("[Idź śladem]","end",None,"flag:flour_shed_known;journal:Smuga mąki prowadzi z przystani pod drzwi domu magazyniera Osmunda."),LEAVE]))
dlg("dlg_flour_shed",
    n("start","W kącie izby, przykryta stertą starych sieci, stoi skrzynia z okutym wiekiem. Na deskach podłogi wokół niej bieleje mąka.",[
        o("[Odsuń sieci i otwórz skrzynię]","sacks","quest:sq_flour=find;!flag:flour_found"),
        LEAVE],
      alts=[("flag:flour_found","Pusta skrzynia pod stertą sieci. Na dnie został tylko biały pył po workach.")]),
    n("sacks","W skrzyni leżą cztery worki z pieczęcią kuchni portowej. Jeden jest przegryziony w rogu, a spod podłogi dochodzi szelest – szczury też znalazły mąkę i nie zamierzają się nią dzielić.",[
        o("[Zabierz worki]","end",None,"give:flour_sack:4;flag:flour_found;spawnclose:rat:3;journal:Cztery worki mąki były w skrzyni w domu Osmunda. Trzeba je zanieść Bryn.")]))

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
    n("hint","„Przy cembrowinie jest stara krata, jeszcze z czasów Lanarów. Pod skałą biegną ich kanały – nikt tam nie schodzi od lat.” Wzrusza ramionami. „Złodziej przychodzi nocą. Możesz go przy niej przyłapać albo zejść na dół i poszukać, skąd przychodzi.”",[o("Rozumiem.","end")]),
    n("done","Aldis słucha o goblinach i lanaryjskim kanale bez słowa. Potem długo patrzy w górę, na klasztor. „Dwadzieścia lat podejrzewałam nie tych, co trzeba.” Odlicza ci monety i dorzuca pełne bukłaki. „Kowal zakratuje wylot jeszcze dziś.”",[
        o("Opat powinien to usłyszeć od ciebie.","end",None,"flag:cistern_abbot;complete:sq_cistern;rep:antryian:2;journal:Aldis obiecała, że sama pójdzie do opata Aethana."),
        o("Dobrze, że już po wszystkim.","end",None,"complete:sq_cistern")]))
dlg("dlg_cistern_grate",
    n("start","Pod cembrowiną cysterny, w cieniu skały, w bruku tkwi żelazna krata. Pod nią schody z piaskowca znikają w ciemności, a z dołu ciągnie chłodem i szumem wody. Na prętach wyryto lanaryjski znak wiatru.",[
        o("[Obejrzyj kratę]","tracks","quest:sq_cistern=hunt;!flag:cistern_tracks"),
        o("[Zaczaj się przy kracie]","ambush","quest:sq_cistern=hunt;night;!near:goblin"),
        o("[Podnieś kratę i zejdź do kanałów]","end",None,"dungeon:1"),
        LEAVE]),
    n("tracks","Jeden pręt jest wygięty na tyle, że przecisnąłby się tędy ktoś drobny. Na rdzy zostały ślady małych, szponiastych dłoni, a na stopniach w dole – mokre ślady bosych stóp i czerwone pióro, takie noszą gobliny z Krwawych Piór. Złodzieje mają legowisko w kanałach albo przychodzą nimi nocą.",[
        o("[Zapamiętaj]","end",None,"flag:cistern_tracks;journal:Pod żelazną kratą przy cysternie zaczynają się stare lanaryjskie kanały. Na stopniach są ślady goblinów z Krwawych Piór – można zejść na dół albo zaczaić się przy kracie nocą.")]),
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
    n("feel","„Dobrze. Chyba. Wiesz, że pół życia prowadziłem statki przez łachy? Tak mówią. Wierzę im.”",[o("Trzymaj się.","start")],
        alts=[
            ("flag:names_memory", "„Lepiej. Pamiętam brata, dawne rejsy i twarze ludzi, których znałem. Jeszcze niedawno nie wierzyłem, że to możliwe.”"),
            ("flag:thought_thief_slain", "„Wróciły imiona, ale nie twarze. Nawet twarzy brata nie potrafię sobie przypomnieć. Nie wiem, czy reszta kiedyś wróci.”"),
        ]))
dlg("dlg_names_mardan",
    n("start","Niski kopiec z kamieni, zarośnięty szarą trawą. W ziemię wbito rzędem tarcze, tak przerdzewiałe, że kruszą się pod palcami. Na jednej wciąż trzyma się brązowa tabliczka.",[
        o("[Zdejmij tabliczkę]","tag","quest:sq_names;!item:mardan_tag;!flag:names_tag_taken"),LEAVE]),
    n("tag","Z przodu tabliczki – godło mardańskiego rodu. Na odwrocie ktoś wydrapał nożem siedem imion. Pod nimi, krzywo, jakby w pośpiechu, ósme: „Aelith, z Hufca. Osłoniła nas przy brodzie.”",[
        o("[Zabierz tabliczkę]","end",None,"give:mardan_tag:1;flag:names_tag_taken;journal:Na tabliczce z mardańskiego kopca wydrapano siedem mardańskich imion – i jedno elfie, z Zielonego Hufca.")]))
dlg("dlg_names_elf",
    n("start","Z popiołu sterczy złamane drzewce. Sztandar spłonął niemal do końca, ale przy drzewcu ocalał pas zielonego płótna, przewiązany jak wstęga.",[
        o("[Rozwiąż wstęgę]","ribbon","quest:sq_names;!item:elven_ribbon;!flag:names_ribbon_taken"),
        o("[Obejrzyj wypalone drzewce]","vow"),LEAVE],
      alts=[("flag:names_ribbon_taken","Z popiołu sterczy złamane drzewce. Po zabranej wstędze został jaśniejszy ślad na zwęglonym drewnie.")]),
    n("vow","Na osłoniętym przed ogniem drewnie są wydrapane słowa: «Zostanę, póki ostatni nie przejdzie brodu». Popiół obok nosi głębokie ślady pazurów. Wszystkie zbiegają się przy sztandarze.",[LEAVE]),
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

dlg("dlg_veymark_cistern",
    n("start","Żelazna krata nad starym odpływem jest mokra, choć od kilku dni nie padało. Pod nią widać jasne nitki rozpięte nad wodą i kamienne stopnie ginące w mroku. Ktoś niedawno odsunął osad na krawędzi.",[
        o("[Obejrzyj ślady]","trace","!flag:veymark_mykari_exposed"),
        o("[Podnieś kratę i zejdź do kanałów]","end",None,"dungeon:1"),LEAVE],
      alts=[("flag:veymark_mykari_exposed","Jasne nitki ciągną się w dół po mokrych stopniach. Wiesz już, którędy grzybnia dociera do miejskiej wody.")]),
    n("trace","Człowiek z wiadrem mówi, że kanał zasypano przed laty. Po chwili, zapytany o mokre sznury przy kracie, bez wahania opisuje ich drogę aż do cysterny. Ma świeżo przycięte włosy. Na pytanie, skąd zna przejście, odruchowo chwyta cię za nadgarstek.",[
        o("[Odsuń się i zażądaj wyjaśnień]","exposed","!flag:veymark_mykari_exposed",
          "flag:veymark_mykari_exposed;journal:Przy cysternie Veymarku został zdemaskowany nosiciel Mykari. Jasna grzybnia porasta odpływ prowadzący do miejskiej wody.;spawnclose:mykari_host:1"),LEAVE]),
    n("exposed","Odstawia wiadro. Spod mokrego kołnierza wysuwają się jasne włókna. Usta otwiera dopiero wtedy, gdy rusza w twoją stronę.",[LEAVE]))

# --- Wyspa Thadwen: Kaskada (poziom 3)
dlg("dlg_kanalarka_pippa",
    n("start","Gnomka w słomkowym kapeluszu, umazana błotem po łokcie, stoi nad pustym korytem. Wyżej, na zboczu, schną tarasy z krzewami owocowymi. „Sztorm. Trzy dni deszczu i kaskada zamulona. A teraz susza, bo woda nie ma którędy płynąć. Ładnie, co?”",[
        o("Mogę pomóc?","q","!queststarted:sq_cascade"),
        o("[Kaskada] Woda doszła do wszystkich tarasów.","done","quest:sq_cascade=report"),
        o("[Kaskada] Jak działają zastawki?","rules","quest:sq_cascade=fix"),
        o("Bywaj.","end")],
      alts=[("questdone:sq_cascade;since:cascade_done<1","Pippa siedzi na brzegu koryta i macha nogami nad płynącą wodą. „Woda musi przejść przez wszystkie tarasy. Wróć jutro, zobaczysz, jak się zazieleni.”"),
            ("questdone:sq_cascade","Pippa pokazuje ci zielone tarasy. „Widzisz? Tak to ma wyglądać. Jak będziesz {g:głodny|głodna}, zerwij sobie coś. Ale tylko z dolnego tarasu!”")]),
    n("q","„Trzy zastawki. Górna przy źródle, środkowa między tarasami, dolna nad wioską. Środkowa jest zatkana mułem, a ja mam metr wzrostu i raz już mnie porwało.” Patrzy na ciebie z dołu, z nadzieją. „Pomożesz mi wybrać muł i odetkać zastawkę?”",[
        o("Odetkam.","rules",None,"quest:sq_cascade;journal:Pippa z Thadwen poprosiła o odetkanie zamulonej kaskady zastawek nad tarasami."),
        o("Nie teraz.","start")]),
    n("rules","„Słuchaj uważnie, bo drugi raz nie wyciągnę cię z koryta.” Pippa liczy na palcach. „Muł da się wybrać tylko wtedy, gdy kanał jest pusty. Woda płynie od źródła w dół: górna zastawka puszcza ją na górny taras, a dalej przez środkową na środkowy. Dolna zastawka jest nad wioską – jeśli będzie otwarta, kiedy ruszy cała woda, zaleje chaty, zanim tarasy się napiją. Dolny taras pije na końcu, przez dolną zastawkę.” Uśmiecha się szeroko. „Proste, nie?”",[o("Spróbuję.","end")]),
    n("done","Pippa biegnie wzdłuż koryta, chlapiąc błotem, i krzyczy coś do gnomów na tarasach. Wraca zdyszana. „Wszystkie trzy tarasy! I ani jednej zalanej chaty!” Wciska ci w ręce słoiki i zwitek papieru. „Słoneczny balsam. A to przepis mojej babki – nikomu z lądu go nie dałyśmy. Do jutra zobaczysz, jak tarasy się zazielenią.”",[
        o("Dziękuję.","end",None,"complete:sq_cascade;stamp:cascade_done")]))
dlg("dlg_cascade_upper",
    n("start","Górna zastawka stoi tuż pod źródłem: gruba deska w kamiennych prowadnicach, z kołowrotem do podnoszenia. Od niej woda spływa korytem w dół, do środkowej zastawki.",[
        o("[Opuść zastawkę]","closed","quest:sq_cascade=fix;!var:cas_g=1","var:cas_g=1"),
        o("[Podnieś zastawkę]","g_jam","quest:sq_cascade=fix;var:cas_g=1;!var:cas_s=1","var:cas_g=0"),
        o("[Podnieś zastawkę]","flood","quest:sq_cascade=fix;var:cas_g=1;var:cas_s=1;!var:cas_d=1"),
        o("[Podnieś zastawkę]","terraces","quest:sq_cascade=fix;var:cas_g=1;var:cas_s=1;var:cas_d=1","var:cas_g=0;flag:cas_upper_ok"),
        LEAVE],
      alts=[("flag:thadwen_irrigated","Górna zastawka jest podniesiona. Woda ze źródła płynie równo w dół koryta."),
            ("var:cas_g=1","Górna zastawka jest opuszczona – deska siedzi w prowadnicach, a koryto poniżej schnie.")]),
    n("closed","Kręcisz kołowrotem. Deska opada w prowadnice, a woda w korycie poniżej szybko opada. Po chwili zostaje samo błoto.",[LEAVE]),
    n("g_jam","Deska idzie w górę i woda wraca do koryta – ale staje na zamulonej środkowej zastawce. Górny taras ma jej po brzegi, reszta dalej schnie.",[LEAVE]),
    n("flood","Woda rusza korytem, przelewa się przez oczyszczoną środkową zastawkę i przez otwartą dolną spada prosto na wioskę. Z dołu słychać krzyk, a potem przekleństwa po gnomiemu. Ktoś przybiega i w pośpiechu z powrotem opuszcza górną zastawkę.",[LEAVE]),
    n("terraces","Woda spływa na górny taras, przelewa się przez oczyszczoną środkową zastawkę i napełnia środkowy taras. Dolna zastawka trzyma – wioska jest sucha. Został już tylko dolny taras.",[LEAVE]))
dlg("dlg_cascade_middle",
    n("start","Środkowa zastawka, między górnym a środkowym tarasem. Koryto przed nią zapchały muł i połamane gałęzie – deska ani drgnie.",[
        o("[Wybierz muł]","mud_wet","quest:sq_cascade=fix;!var:cas_s=1;!var:cas_g=1"),
        o("[Wybierz muł]","mud_dry","quest:sq_cascade=fix;!var:cas_s=1;var:cas_g=1","var:cas_s=1;time:60"),
        LEAVE],
      alts=[("flag:thadwen_irrigated","Środkowa zastawka jest czysta i podniesiona. Woda przelewa się przez nią na środkowy taras."),
            ("var:cas_s=1","Środkowa zastawka jest czysta. Deska chodzi lekko w prowadnicach.")]),
    n("mud_wet","Wchodzisz do koryta. Nurt od razu podcina ci nogi, wyrywa z rąk łopatę i niesie ją aż do wioski. Wygrzebujesz się na brzeg {g:mokry|mokra} po pas. Z wodą w korycie nic tu nie zrobisz.",[LEAVE]),
    n("mud_dry","W pustym korycie muł sięga ci do kolan. Wybierasz go łopatą i garściami, wyrzucasz połamane gałęzie. Po godzinie środkowa zastawka chodzi lekko jak drzwi w karczmie.",[LEAVE]))
dlg("dlg_cascade_lower",
    n("start","Dolna zastawka, tuż nad dachami wioski. Poniżej koryto skręca wąskim kanałem między chaty.",[
        o("[Opuść zastawkę]","lclosed","quest:sq_cascade=fix;!var:cas_d=1","var:cas_d=1"),
        o("[Podnieś zastawkę]","lopen","quest:sq_cascade=fix;var:cas_d=1;!flag:cas_upper_ok","var:cas_d=0"),
        o("[Podnieś zastawkę]","success","quest:sq_cascade=fix;var:cas_d=1;flag:cas_upper_ok","var:cas_d=0"),
        LEAVE],
      alts=[("flag:thadwen_irrigated","Dolna zastawka jest podniesiona. Nadmiar wody schodzi wąskim kanałem obok chat."),
            ("var:cas_d=1","Dolna zastawka jest opuszczona. Nawet cała woda z kaskady nie dotrze teraz do chat.")]),
    n("lclosed","Opuszczasz dolną zastawkę. Teraz nawet cała woda z kaskady nie dotrze do chat.",[LEAVE]),
    n("lopen","Podnosisz dolną zastawkę. Kanał pod nią jest pusty – woda nie dotarła jeszcze tak nisko.",[LEAVE]),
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
      alts=[
            ("questdone:sq_seal", "Brannoc liczy skrzynie sam, z rejestrem pod pachą. „Odkąd straż pilnuje Lorensa przy rejestrach, nie zginął ani jeden worek gwoździ. Jondur pamięta przysługi.”"),
            ("flag:seal_bribed", "Brannoc patrzy na ciebie spode łba. „Podobno Lorens kupił sobie nowe buty. Ciekawe, za co.”"),
        ]),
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
        o("[Ogłada] Pomyłka? To powiesz straży. Albo powiesz prawdę mnie.","confess","oglada>=11","flag:seal_proof"),
        o("Rejestr wyskrobano, a skrzynię zdjęto na łódź przemytników. Dość kłamstw.","confess","flag:seal_clue_boat;flag:seal_clue_registry","flag:seal_proof"),
        o("[Weź 120 talorów]","bribe",None,"flag:seal_bribed;gold:120;fail:sq_seal:Lorens zapłacił 120 talorów za milczenie. Brannoc nie otrzymał dowodów na jego udział w kradzieży."),
        o("Jeszcze wrócę.","end")]),
    n("confess","Lorens zdejmuje okulary i długo je przeciera. „Przemytnicy z rozlewiska płacili mi za numery. Wymazywałem jedną skrzynię z rejestru, a oni zdejmowali ją z barki nocą, przy trzcinach. Tym razem łódź się wywróciła i musieli ją porzucić.” Wkłada okulary z powrotem. „Powiedz faktorowi. I tak już wie, prawda?”",[
        o("[Odejdź]","end",None,"journal:Pisarz Lorens przyznał, że wymazywał skrzynie z rejestru dla przemytników z rozlewiska. Trzeba to powiedzieć faktorowi Brannocowi.")]),
    n("bribe","Lorens odlicza monety pod pulpitem, szybko i bez patrzenia. „Faktor dostanie skrzynię. Ty {g:dostałeś|dostałaś} swoje. Zapomnijmy o tym.”",[LEAVE]))
dlg("dlg_seal_crate",
    n("start","W trzcinach, na wpół zanurzona w mule, leży okuta skrzynia. Pieczęć Jonduru na wieku jest cała – głęboki odcisk młota i góry. Obok wymalowano numer: XLII.",[
        o("[Percepcja] Przyjrzyj się skrzyni","look","quest:sq_seal;!flag:seal_clue_boat;percepcja>=10"),
        o("[Przetrwanie] Odczytaj ślady w mule","look","quest:sq_seal;!flag:seal_clue_boat;survival>=40"),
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
        o("[Percepcja] Przyjrzyj się stronie pod światło","scraped","quest:sq_seal;!flag:seal_clue_registry;percepcja>=9"),
        o("[Policz skrzynie]","count","quest:sq_seal;!flag:seal_clue_registry"),
        LEAVE]),
    n("scraped","Pod światło widać, że pergamin w jednym miejscu jest cieńszy – ktoś go wyskrobał nożem i zapisał na nowo. Pismo jest to samo co na całej stronie, a rejestr prowadzi tylko jeden człowiek.",[
        o("[Zapamiętaj]","end",None,"flag:seal_clue_registry;journal:W rejestrze nabrzeża wyskrobano jeden wpis i zapisano go na nowo, tym samym pismem. Rejestr prowadzi pisarz Lorens.")]),
    n("count","Od trzydziestej drugiej do czterdziestej trzeciej to dwanaście numerów. Wpisów jest jedenaście – czterdziestej drugiej brakuje, jakby nigdy nie istniała. Trzeba by przyjrzeć się samej stronie.",[LEAVE]))

# --- Mglista Przełęcz i Żelazny Fort
dlg("dlg_quartermaster_irmina",
    n("start","Irmina sprawdza sznury na krytym wozie. Na skrzyniach widać pieczęć Galithii. „Szukasz pracy? Zostało mi jedno miejsce w eskorcie.”",[
        o("Dokąd jedzie wóz?","offer","!queststarted:sq_front_convoy"),
        o("[Ruszaj z konwojem]","end","quest:sq_front_convoy=prepare","stage:sq_front_convoy:escort;discover:mglista_przelecz;scenario:convoy"),
        o("[Ruszaj z konwojem]","end","quest:sq_front_convoy=escort","scenario:convoy"),
        o("Bywaj.","end")],
      alts=[("flag:convoy_delivered","„Przyszła wieść z Żelaznego Fortu. Mąka już w piekarni polowej, a groty wyjechały na Rubieże.”"),
            ("flag:convoy_lost","Irmina odwraca pustą kartę przewozową. „Poproszę o drugi transport. Oby starczyło im zapasów, zanim dotrze.”"),
            ("quest:sq_front_convoy","„Wóz gotowy. Daj znać, gdy ruszamy.”")]),
    n("offer","„Mąka, solone mięso, groty i buty dla żołnierzy na Rubieżach Umarłych. Żelazny Fort przejmie wóz na przełęczy i wyśle go dalej pod strażą. We mgle dezerterzy podchodzą aż pod koła. Osłonisz woźnicę?”",[
        o("Osłonię wóz.","start",None,"quest:sq_front_convoy"),
        o("Muszę się przygotować.","end")]))

# --- Dawny kod lamp
dlg("dlg_pass_watchtower",
    n("start","Z mgły wyłania się kamienna strażnica bez dachu. W palenisku leżą zwęglone polana, a nad nim, na żelaznym haku, wisi lampa z trzema szybkami: czerwoną, zieloną i białą. Na ścianie ktoś wyrył kreski.",[
        o("[Odczytaj kreski na ścianie]","code","!flag:lamp_code"),LEAVE],
      alts=[("flag:lamp_code","Pusta strażnica. Lampa wciąż wisi nad paleniskiem, a mgła wciska się przez szczeliny okien.")]),
    n("code","Kreski układają się w tabelę. Czerwone światło – wróg na przełęczy. Dwa zielone i białe – droga wolna, karawana idzie. Trzy białe – „swoi, otwórzcie bramę”. Pod spodem dopisek: „Fort odpowiada tym samym. Nie zapomnij, Gerd, bo znowu będziesz spał pod murem.”",[
        o("[Zapamiętaj kod]","end",None,"flag:lamp_code;xp:40;journal:W opuszczonej strażnicy na Mglistej Przełęczy zapisano dawny kod lamp Żelaznego Fortu. Trzy białe światła znaczyły „swoi, otwórzcie bramę”.")]))
dlg("dlg_fort_lamps",
    n("start","Pod murem dziedzińca stoją trzy żelazne lampy z kolorowymi szybkami, okopcone, ale całe. Strażnik obok ziewa i patrzy w mgłę. „Lampy? Nikt ich nie pali od lat. Stara załoga znała kod, nowa zna tylko gwizdek.”",[
        o("[Zapal trzy białe światła]","signal","flag:lamp_code;!flag:fort_signal_lit;!flag:fort_signal_done"),
        o("[Wróć po zapasy]","signal","flag:fort_signal_lit;!flag:fort_signal_done"),LEAVE],
      alts=[("flag:fort_signal_done","Pod murem płoną trzy białe światła. Ktoś ze starej załogi uczy młodych, jak ustawiać szybki, żeby nadać pozostałe sygnały."),
            ("flag:fort_signal_lit","Trzy białe światła wciąż płoną. Siwy sierżant macha do ciebie od strony magazynu.")]),
    n("signal","Zapalasz trzy białe światła. Przez chwilę nic się nie dzieje. Potem z wieży naprzeciwko błyska odpowiedź – trzy białe – i na mur wychodzi siwy sierżant. „Gerd?” Przygląda ci się i kręci głową. „Nie, nie Gerd. Ale kod znasz.” Uśmiecha się pierwszy raz od dawna. „Myśleliśmy, że ten kod umarł razem ze strażnicą. Kwatermistrz! Zapasy dla przyjaciela przełęczy!”",[
        o("[Weź zapasy]","end","!flag:fort_signal_done","flag:fort_signal_done;give:ration:4;give:bandage:3;give:healing_potion:2;rep:galithia:5;xp:120;journal:Żelazny Fort odpowiedział na dawny kod lamp. Załoga znów chce go używać, a mnie uważa za przyjaciela przełęczy.")],
      act="flag:fort_signal_lit", alts=[("flag:fort_signal_lit","„Zapasy już gotowe”, mówi sierżant, wskazując pakunek przy drzwiach magazynu.")]))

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
# --- część 49: następcy kluczowych postaci wątku głównego
dlg("dlg_magister_teodor",
    n("start","Szczupły mężczyzna w poplamionej atramentem todze układa zwoje Magistry Ilse dokładnie tak, jak leżały. Nie podaje ci ręki. „Magistra Ilse nie żyje. Jej praca nie umarła razem z nią – choć ktoś bardzo się o to starał.”",[
        o("Przysłał mnie król. Licze szukają piątego klucza.","brief","quest:main=academy"),
        o("Gdzie mam szukać gwiezdnej mapy?","map_where","quest:main=star_map"),
        o("Mam gwiezdną mapę Lanarów.","map","quest:main=map_return;item:lanar_star_map"),
        o("W Twierdzy wyryto znak ostatniego z Burzowych. Kto może pomóc?","bormfar","quest:main=bormfar"),
        o("Mam Klucz Tigarusa.","key","quest:main=return_key;item:tigarus_key"),
        o("Bywaj.","end")]),
    n("brief","Teodor przegląda królewski glejt i notatki Magistry, nie siadając. „Notatki Magistry wskazują podpiaskowe miasto Lanarów pod Martwymi Kotlinami. Tam trzymali gwiezdne mapy – kamienne płyty z wyrytymi gwiazdami.” Odkłada notatki na brzeg stołu. „Ilse wiedziałaby więcej. Ja wiem tyle, ile zdążyła zapisać. Weź wodę. Dużo wody.”",[
        o("Ruszam do Martwych Kotlin.","end",None,"flag:ilse_briefed;discover:martwe_kotliny;discover:ashdath")]),
    n("map_where","„Pod Martwymi Kotlinami, w najgłębszych salach zasypanego miasta. Tak zapisała Magistra.” Teodor nie podnosi wzroku znad notatek. „Szukaj płyt z gwiazdami.”",[o("Dobrze.","start")]),
    n("map","Teodor kładzie płytę obok odpisu Ilse i długo porównuje rysy. „Strzelisty Wierch. Zachodnia ściana, przy Korytarzu Bogów. Tam szukaj Skrzydlatej Twierdzy.” Zabiera płytę do szafy z kluczem. „Magistra marzyła, żeby ją zobaczyć.”",[
        o("Wyruszam do Skrzydlatej Twierdzy.","end","item:lanar_star_map","take:lanar_star_map;flag:map_read;flag:know_fortress;discover:skrzydlata_twierdza;discover:korytarz_bogow;xp:100")]),
    n("bormfar","„Ostatni z Burzowych… To smoki związane z Buaanem. Magistra pisała o człowieku z Aethren, Bormfarze Szalonym. Przeżył spotkanie ze smokiem w Wichrowych Grzbietach.”",[o("Pójdę do Aethren.","start")],
      alts=[("dead:bormfar","„Ostatni z Burzowych… To smoki związane z Buaanem. Magistra pisała o Bormfarze Szalonym z Aethren, ale Bormfar nie żyje.” Teodor patrzy na ciebie dłużej, niż wypada. „Jego mapy przejęła córka, Brenna. Może z tobą porozmawia. Ja bym nie rozmawiał.”")]),
    n("key","Teodor patrzy na Klucz i nie wyciąga po niego ręki. „Wrota Wymiarów, na Rubieżach Umarłych. Tę pieczęć Magistra przygotowała na dzień, w którym ktoś przyniesie Klucz.” Podaje ci ją przez stół, jakby parzyła. „Zrób z nią to, co trzeba. I nie wracaj tu bez potrzeby.”",[
        o("Ruszam do Wrót Wymiarów.","end",None,"flag:ilse_key;flag:know_gates;discover:wrota_wymiarow;discover:rubieze_umarlych;give:wrota_seal;xp:150")]))
dlg("dlg_brenna",
    n("start","Uderzająco podobna do Bormfara kobieta z blizną nad brwią rozkłada na stole mapy ojca. Na twój widok kładzie dłoń na nożu. „Wiem, kim jesteś. Mów, czego chcesz, i wyjdź.”",[
        o("Kupię szkic drogi do leża w Wichrowych Grzbietach. (150 talorów)","story","quest:main=bormfar;gold>=150","gold:-150"),
        o("[Ogłada] Licze szukają tej samej drogi. Twój ojciec chciałby, żeby ktoś ich wyprzedził.","story","quest:main=bormfar;oglada>=10"),
        o("Odejdę.","end")]),
    n("story","Brenna rzuca na stół pomięty szkic, nie patrząc ci w oczy. „Trzy doliny na południe od Aethren. Półka, na której nagle przestaje wiać. Za nią lód i rozpadlina.” Odwraca się do okna. „Weź to i nie wracaj.”",[
        o("[Weź szkic leża]","end","quest:main=bormfar","flag:bormfar_told;flag:know_lair;discover:wichrowe_grzbiety;give:bormfar_journal")]))
dlg("dlg_bounty_hunter_edren",
    n("start","Edren Vosk prostuje list gończy na beczce, przyciskając jego rogi dwiema ołowianymi plombami. „Jeśli szukasz zarobku, mam sprawę, której straż nie umiała doprowadzić do końca.”",[
        o("Kogo szukasz?","offer","!queststarted:sq_head_price"),
        o("Gdzie zacząć poszukiwania Rolana?","route","quest:sq_head_price=search"),
        o("[Głowa Rolana] Oto dowód jego śmierci.","head","quest:sq_head_price=report_head;item:rolan_head"),
        o("[Rozkaz i rejestr] Mam dowody w sprawie śmierci rewidenta.","truth","quest:sq_head_price=report_truth;item:venn_order"),
        LEAVE],
      alts=[("questdone:sq_head_price;flag:rolan_cleared","Edren zdziera ze słupa list gończy. „Rolan może wrócić do Amalren. Venn siedzi w areszcie i czeka na proces.”"),
            ("questdone:sq_head_price","Edren zdejmuje plomby z listu gończego i zwija papier. „Sprawa Mertha zamknięta.”")]),
    n("offer","„Rolan Merth. Skazany za zabójstwo królewskiego rewidenta i dwóch strażników. Wyrwał się konwojentom, nim dowieźli go na Ławy. Rybak przysięga, że widział go na kutrze płynącym na południe. Nie wiem, czy dotarł na Wyspy Przeklętych, ale banici często tam szukają schronienia. Sądzę, że warto sprawdzić. Za jego głowę dostaniesz 450 talorów.”",[
        o("Podejmuję się pościgu.","route","!queststarted:sq_head_price",
          "quest:sq_head_price;discover:wyspy_przekletych;journal:Edren Vosk zaznaczył Wyspy Przeklętych na mapie. Na archipelag można popłynąć z Xulvanu, Winnej Przystani albo Szarego Języka."),
        o("Jeszcze się zastanowię.","start")]),
    n("route","Edren przesuwa palcem po mapie. „Z Amalren jedź przez Kentrahs do Xulvanu. Tam znajdziesz statek na Wyspy Przeklętych. Od zachodu pływają na nie załogi z Winnej Przystani i Szarego Języka. Rybak wspomniał o wraku w głębi wyspy.”",[o("Ruszam.","end")]),
    n("head","Edren rozsuwa płótno i sprawdza bliznę nad uchem. „Zgadza się. Za tę głowę płacę tyle, ile obiecałem.”",[
        o("[Oddaj głowę i odbierz nagrodę]","end","quest:sq_head_price=report_head;item:rolan_head",
          "take:rolan_head;complete:sq_head_price;journal:Edren potwierdził śmierć Rolana i wypłacił nagrodę za list gończy.")]),
    n("truth","Edren długo patrzy na pieczęć. „Pod sądem Venn przysięgał, że tej nocy w ogóle nie odprawiał łodzi. A tu mamy jego rozkaz i numer odprawy. Jeśli warta na ostrodze potwierdzi wpis, Rolan wróci do domu. Zanieśmy to do sędziego.”",[
        o("[Złóż dowody u sędziego portowego]","cleared","quest:sq_head_price=report_truth;item:venn_order",
          "take:venn_order;flag:rolan_cleared;give:last_witness;rep:mardania:8;complete:sq_head_price;journal:Sędzia oczyścił Rolana Mertha z zarzutów. Silara Venna aresztowano za zabójstwo królewskiego rewidenta i jego eskorty.")]),
    n("cleared","Wartownicy potwierdzili wpis z rejestru pod przysięgą. Sędzia skreślił wyrok Rolana i kazał zatrzymać Venna. Na schodach Edren podaje ci sztylet w wytartej pochwie. „Nosił go śledczy, u którego zaczynałem. Gdy świadek ryzykował dla prawdy, mistrz wyrywał na głowni jego imię. Dziś chciałby, żeby ten sztylet trafił do ciebie.”",[LEAVE]))

dlg("dlg_fugitive_rolan",
    n("start","Mężczyzna podtrzymuje zranione ramię. Co chwilę ogląda się w stronę kości rozsypanych na piasku. „Pomóż mi ich odeprzeć!”",[
        o("Edren Vosk ma twój list gończy. Co wydarzyło się w Amalren?","story","quest:sq_head_price=listen"),
        LEAVE],
      alts=[("quest:sq_head_price=listen","Rolan osuwa się na burtę rozbitej łodzi i zaciska dłoń na ranie. „Dziękuję. Teraz widzę, że masz mój rysopis. Dasz mi powiedzieć, jak było?”")]),
    n("story","„Rewident sprawdzał wykazy z Ław. Zarządca Silar Venn przez miesiące pobierał pieniądze na utrzymanie wioślarzy, którzy dawno nie żyli. Gdy rewident zażądał ksiąg, Venn wysłał jego i dwóch strażników po nie łodzią. Rozkazał wcześniej usunąć sworzeń steru.” Rolan wyciąga zawinięty w płótno pergamin. „Kiedy uciekłem z konwoju, bosman pomógł mi dostać się na kuter. Wcisnął mi ten rozkaz do ręki. W sądzie Venn zeznał, że to ja odprawiłem łódź. Tej nocy pełniłem wartę na ostrodze. Oba wpisy powinny być w rejestrze na Białym Nabrzeżu.”",[
        o("Sprawdzę rejestr. Daj mi rozkaz.","end","quest:sq_head_price=listen",
          "give:venn_order;stage:sq_head_price:verify;journal:Rolan ukryje się na wyspach do czasu ogłoszenia decyzji sędziego.;leave"),
        o("Nie wierzę ci. Chwytaj za broń.","end","quest:sq_head_price=listen",
          "stage:sq_head_price:duel;hostile"),
        o("Muszę się zastanowić.","end")]))

dlg("dlg_bounty_register",
    n("start","Na pulpicie przy Białym Nabrzeżu leży rejestr odpraw i wacht. Wzdłuż grzbietu ciągną się odciski palców w atramencie.",[
        o("[Porównaj rozkaz Venna z rejestrem]","match","quest:sq_head_price=verify;item:venn_order"),LEAVE]),
    n("match","Numer i odcisk wyszczerbionej pieczęci na rozkazie zgadzają się z odprawą łodzi rewidenta. W rejestrze pod zgodą na wypłynięcie widnieje podpis Venna. Na sąsiedniej stronie dowódca wachty potwierdza, że Rolan od zmierzchu do świtu stał z nim na ostrodze.",[
        o("[Przepisz oba wpisy dla Edrena]","end","quest:sq_head_price=verify;item:venn_order",
          "stage:sq_head_price:report_truth;journal:Rejestr odpraw potwierdza autentyczność rozkazu Venna i zawiera podpisane alibi Rolana.")]))
dlg("dlg_morgras_cook",
    n("start","Przy ścianie szaroskóry morgras podważa włókna skałokorzenia. Gdy cię dostrzega, odkłada nóż. „Krag. Gotuję dla wodza pod następnymi schodami. Na dole wartownicy nie znają cię po głosie, więc trzymaj się od nich z daleka.”",[
        o("Czego szukasz?","offer","!queststarted:sq_morgras_cook"),
        o("[Oddaj składniki]","done","quest:sq_morgras_cook;item:skalokorzen_fibers>=2;item:raw_meat;item:salt",
          "take:skalokorzen_fibers:2;take:raw_meat:1;take:salt:1;complete:sq_morgras_cook"),
        o("A jeśli zajrzę do waszego obozu?","camp","questdone:sq_morgras_cook"),
        LEAVE],act="flag:morgras_camp_known",speaker="Krag, kucharz morgrasów",
      alts=[("questdone:sq_morgras_cook","Krag otrzepuje ręce o fartuch. „Zupa wyszła gęsta. Wódz jeszcze przy ogniu?”"),
            ("quest:sq_morgras_cook","„Dwa włókna skałokorzenia, mięso i sól. W mleku wargula to wszystko zmięknie, tylko trzeba cierpliwości.”")]),
    n("offer","„Wódz czeka na swoją miskę. Mleko mam, ale skończyła się sól, a korzenie z tej ściany są suche jak kości. Przynieś dwa dobre włókna skałokorzenia, kawałek surowego mięsa i sól. Pokażę ci, jak gotujemy, i dam wartownikom znać, że jesteś gościem.”",[
        o("Przyniosę składniki.","end",None,"quest:sq_morgras_cook"),LEAVE],speaker="Krag, kucharz morgrasów"),
    n("done","Krag nacina włókna w poprzek. „Rozgotuj je do miękkości. Potem powoli dolewaj mleka, bo przy gwałtownym ogniu przywrze. A na dole możesz podejść do ognia. Powiem wodzowi, kto dostarczył składniki.”",[LEAVE],speaker="Krag, kucharz morgrasów"),
    n("camp","„Możesz wejść i ogrzać ręce. Kufer przy skórzanym namiocie należy do wodza. Rozpruwacza trzyma dla siebie.”",[LEAVE],
      speaker="Krag, kucharz morgrasów",
      alts=[("flag:morgras_camp_betrayed","„Wódz cofnął swoje słowo. Jeśli wrócisz na dół, wartownicy przywitają cię bronią.”")]))

# ======================================================================= „Krwawa żyła” (Bram Miedzionity, Kazallach)
RED_VEIN_LOG = ("Na przewróconej ławie leży księga zmian przyciśnięta kilofem. Ostatnie wpisy są coraz bardziej krzywe.\n\n"
    "„Dzień 9. Czerwce przy zachodnim szybie poczerniały. Schodzimy za nimi.\n"
    "Dzień 14. Na samym dnie żyła ciemna jak zaschnięta krew. Ludzie nie chcą jej dotykać, mówią, że krwawi.\n"
    "Dzień 15. Z dołu przyszli Morgrasi. Ich wódz stanął przy żyle i warczał, że to krew góry. Straciliśmy trzech.\n"
    "Dzień 16. Zamykam chodnik. Wyprowadzam ludzi starym szybem na północ, wóz zostaje. Bramie, wybacz. – Odrun”")
clue("dlg_red_vein_log", RED_VEIN_LOG,
     "flag:red_vein_log;journal:Sztygar Odrun wyprowadził górników z Kazallachu starym szybem. Na dnie Wnętrza Żelaznego Wulkanu jest krwawa żyła, a pilnuje jej wódz Morgrasów.",
     "!flag:red_vein_log")
dlg("dlg_red_vein",
    n("start","Bazaltowa ściana pęka tu wzdłuż żyły ciemnej jak zaschnięta krew. W szczelinach roi się od czerwców o czarnych pancerzach. Pod ścianą leżą porzucone kilofy i kosz na urobek.",[
        o("[Wykuj bryłę z żyły]","taken","quest:sq_red_vein;!item:red_vein_ore;item:pickaxe","give:red_vein_ore:1;flag:red_vein_log;flag:red_vein_taken"),
        o("[Wykuj bryłę z żyły] – potrzebny kilof","nopick","quest:sq_red_vein;!item:red_vein_ore;!item:pickaxe"),
        LEAVE],
      alts=[("flag:red_vein_taken","Krwawa żyła wciąż lśni ciemną czerwienią. W miejscu, z którego wykuto bryłę, ziejąca jama. Czerwce o czarnych pancerzach już ją zasiedlają.")]),
    n("taken","Kilof odbija się od bazaltu, aż drętwieją ci ręce. W końcu bryła odpada. Jest ciężka i ciepła, a czerwce nie chcą jej puścić.",[o("[Schowaj bryłę]","end")]),
    n("nopick","Bazalt jest twardy jak żelazo. Bez kilofa nie odkujesz ani okruchu.",[LEAVE]))
write("dialogues", DL)



# ===================== ZADANIA
Q = []
def stage(id, text, objs, next=None, onComplete=None, marker=None, level=None, alternative=None): return clean({"id":id,"text":text,"objectives":objs,"next":next,"onComplete":onComplete,"marker":marker,"level":level,"alternative":alternative})
def ob(type, target, count=1, text=None, location=None, tag=None, prior=False): return clean({"type":type,"target":target,"count":count,"text":text,"location":location,"tag":tag,"prior":prior or None})
QUEST_NPCS = {'sq_torfun': ['soltys_przylesie'], 'sq_honey': ['beekeeper_pim'], 'sq_menhir': ['druid_fenwick'], 'sq_lisciopior': ['matron_aelira'], 'sq_rowni': ['ladrigal'], 'sq_vexra': ['vexra'], 'sq_born': ['born'], 'sq_topielica': ['bagniarka_wiesna'], 'sq_slonogrod': ['harbor_master_gunnar'], 'sq_uspieni': ['priest_uspienie'], 'sq_ritual': ['priest_uspienie'], 'sq_monastery': ['abbot_milczacy'], 'sq_zmijorosl': ['granndil_headman'], 'sq_tiara': ['kasztelan_walenhall'], 'sq_tiara_seal': ['kasztelan_walenhall'], 'sq_bell_camp': ['fair_wilhelm'], 'sq_skadra': ['skadra'], 'sq_kurrak': ['starszy_orvald'], 'sq_flour': ['kucharka_bryn'], 'sq_cistern': ['strazniczka_aldis'], 'sq_cascade': ['kanalarka_pippa'], 'sq_seal': ['faktor_brannoc'], 'sq_names': ['kamieniarz_hadrek']}
QUEST_NPCS["sq_front_convoy"] = ["quartermaster_irmina"]
QUEST_NPCS["sq_dune_caravan"] = ["ashdath_elder"]
QUEST_NPCS["sq_head_price"] = ["bounty_hunter_edren"]
QUEST_NPCS["sq_ancestors_hammer"] = ["durvan_smith_bram"]
QUEST_NPCS["sq_morgras_cook"] = ["morgras_cook"]
QUEST_NPCS["sq_red_vein"] = ["durvan_smith_bram"]
QUEST_NPCS["sq_great_hunt"] = ["hunter_saelor"]
QUEST_RESOLUTIONS = {
    "sq_great_hunt": "Prastary troll leśny nie żyje, a jego omszała broda wisi w Domu Łowców w Zielonej Grani. Saelor oddał ci Szept Jesionu – łuk, który jego ojciec zrobił na Festiwal Łowiecki.",
    "sq_red_vein": "Bryła z krwawej żyły trafiła do zbrojowni Durvanu. Bram Miedzionity pokazał ci wzory hełmów, nogawic, tarcz, sztyletów i toporów z Czerwonej Stali.",
    "sq_morgras_cook": "Krag dostał składniki na posiłek dla wodza. W zamian zdradził przepis na zupę morgrasów i uzyskał zgodę na wejście do obozu w sztolniach Jonduru.",
    "main": "Morvath został pokonany, a los Klucza Tigarusa rozstrzygnął się przy Wrotach Śmierci.",
    "sq_torfun": "Torfuny przestały napadać na bagniarzy przy składzie torfu. Wójt Przylesia może posłać ludzi z powrotem do pracy.",
    "sq_honey": "Pim dostał płatki modrzenicy dla swoich pszczół. W podzięce podzielił się przepisem na Esencję Nocy.",
    "sq_menhir": "Odłamek menhiru wrócił do Fenwicka, a ziemia wokół świętego miejsca zaczęła się uspokajać. Druidzi uznali cię za sprzymierzeńca.",
    "sq_lisciopior": "Obóz kłusowników został rozbity. Liściopióry wracają nad strumienie Bezkresnej Puszczy.",
    "sq_rowni": "Pięciu przeklętych paladynów zostało pokonanych. Król Ladrigal zgodził się oddać ich ciała rodzinom do pochówku.",
    "sq_vexra": "Vexra dostała składniki i pomyślnie wypróbowała nową kapsułkę. Jej receptura trafiła w twoje ręce.",
    "sq_born": "Kamień Przodków wrócił do rodu Żelazobrodych. Born podzielił się recepturami Czerwonej Stali i otworzył przed tobą swoją kuźnię.",
    "sq_front_convoy": "Wóz z żywnością i wyposażeniem dotarł do Żelaznego Fortu. Straż przejęła zapasy dla wojsk broniących Rubieży Umarłych.",
    "sq_topielica": "Topielica zginęła, a jej śmiech ucichł nad rozlewiskiem. Wiesna może wreszcie spokojnie pożegnać siostrę.",
    "sq_slonogrod": "Plugawy troll został pokonany. Gunnar dowiedział się, że zatopione doki Słonogrodu są oczyszczone i może zacząć planować powrót.",
    "sq_uspieni": "Arcykapłan kultu śmierci został pokonany. Uśpieni spoczywają dalej w kryptach pod opieką brata Hostomiła.",
    "sq_monastery": "Piasek z piaskunów dotarł do opata w Cienistej Skale. Klasztor przyjął dar, a Aethan udzielił błogosławieństwa Buaana.",
    "sq_zmijorosl": "Przejścia w Smoczych Lasach zostały sprawdzone i zabezpieczone. Tamir może znów wypuszczać dzieci z Granndilu po jagody.",
    "sq_tiara": "Spaczony strażnik Serca Lasu został pokonany. Hrodvar otrzymał wieści o losie tiary Arendy.",
    "sq_tiara_seal": "Kamienie kręgu Arendy zatrzymały kamienienie Serca Lasu. Dreniry się uspokoiły, a tiara pozostała przy tobie.",
    "sq_lost_wagon": "Tobiasz został odnaleziony przy starym brodzie. Sprawa zaginionego wozu została rozstrzygnięta.",
    "sq_bell_camp": "Herszt padł, a obóz nad Czarnym Lustrem został rozbity. Wozy Wilhelma znów mogą jeździć traktem.",
    "sq_ritual": "Wyprawa do starszej krypty zakończyła się. Brat Hostomił otrzymał relację o losie rytuału przebudzenia.",
    "sq_skadra": "Harek opuścił broń, a Skadra uznała wynik pojedynku. W Grodach Drimharów znalazło się dla ciebie miejsce przy ogniu.",
    "sq_dune_caravan": "Wóz z wodą dotarł do ludzi na skraju Barin-Amal. Włócznia Nahira trafiła w twoje ręce.",
    "sq_ancestors_hammer": "Klamra do wozu została wykuta i zahartowana. Bram uznał próbę przy kowadle i wręczył ci Młot Przodków.",
    "sq_last_powdermaster": "Ostatni Prochmistrz zginął w warsztacie pod Trzema Gardłami. Jego rusznica, Oko Kazalfell, trafiła w twoje ręce.",
    "sq_kurrak": "Czaszki wykopane z valorańskich kurhanów wróciły do Orvalda i zostały ponownie złożone w grobach.",
    "sq_flour": "Cztery zaginione worki mąki wróciły do Bryn. Kuchnia portowa w Walenhall znów ma z czego piec chleb dla uchodźców.",
    "sq_cistern": "Gobliny kradły wodę lanaryjskim kanałem. Aldis zleciła zakratowanie wylotu i zbiorniki w Cienistej Skale są bezpieczniejsze.",
    "sq_cascade": "Kaskada zastawek znów nawadnia wszystkie tarasy Thadwen. Wieś poniżej pozostała sucha, a uprawy mają wodę.",
    "sq_seal": "Brannoc dowiedział się, że Lorens fałszował rejestr dla przemytników. Straż odzyskała skrzynię XLII, a Lorens odpowiedział za kradzież.",
    "sq_names": "Hadrek otrzymał świadectwa z Pól Popielnych i ukończył tablicę na pomniku w Xulvanie.",
    "sq_head_price": "Edren zamknął sprawę listu gończego za Rolanem Merthem w Amalren.",
}
QUEST_RESOLUTION_VARIANTS = {
    "sq_red_vein": [("killed:morgras_chieftain", "Wódz Morgrasów zginął, a górnicy Odruna wracają do Kazallachu. Bram dostał bryłę z krwawej żyły i pokazał ci wzory zbrojowni Durvanu: hełmy, nogawice, tarcze, sztylety i topory z Czerwonej Stali.")],
    "main": [
        ("var:story_ending=1", "Klucz Tigarusa stopił się w pieczęci i zamknął Wrota Śmierci. Umarli na Rubieżach osłabli, a Twierdza Arthal pozostała zamknięta."),
        ("var:story_ending=2", "Klucz Tigarusa pozostał przy tobie, a Wrota Śmierci są nadal otwarte. Władcy zwołują radę w sprawie pięciu odnalezionych kluczy i losu Twierdzy Arthal."),
        ("var:story_ending=3", "Klucz Tigarusa trafił do Kainera. W zamian dał ci nieśmiertelność. W Galithii mówi się o nowym liczu, który prowadzi umarłych na zachód."),
    ],
    "sq_torfun": [("flag:torfun_bypass", "Oznaczone obejście prowadzi suchym grzbietem do składu torfu. Bagniarze mogą wrócić do pracy, a wozy mają drogę omijającą żerowisko torfunów.")],
    "sq_lisciopior": [("flag:poachers_released", "Liściopióry zostały wypuszczone z klatek i wróciły do puszczy. Rachunek przekazany Aelirze pozwala ustalić, kto kupował pióra.")],
    "sq_rowni": [
        ("flag:rowni_public", "Pięciu Równych Żywiołom zostało pokonanych. Ladrigal urządził jawny pochówek i ogłosił nazwiska paladynów oraz wyrok wydany za ich czyny."),
        ("flag:rowni_quiet", "Pięciu Równych Żywiołom zostało pokonanych. Ich rodziny pochowały ich w ciszy, bez dzwonów i publicznej ceremonii."),
    ],
    "sq_vexra": [
        ("flag:vexra_supervised", "Vexra pomyślnie wypróbowała kapsułkę na pustym placu, który udostępnił Filipus. Thorgar nadzorował próbę i plac pozostał cały."),
        ("flag:vexra_private", "Vexra wypróbowała kapsułkę przy starej sztolni. Ładunek zadziałał, a Thorgar postanowił sprawdzić strop po wstrząsie."),
    ],
    "sq_topielica": [("flag:wiesna_truth", "Topielica zginęła. Wiesna odzyskała sznur siostry i dowiedziała się, gdzie go znaleziono. Może wrócić za dnia do starego zejścia nad wodę.")],
    "sq_uspieni": [
        ("flag:uspieni_examined", "Arcykapłan kultu śmierci został pokonany. Hostomił i Radosz ustalili, że sami zejdą do krypt sprawdzić stan Uśpionych."),
        ("flag:uspieni_closed", "Arcykapłan kultu śmierci został pokonany. Hostomił zostawił Uśpionych w spokoju i pozostawił straż przy wejściu do krypt."),
    ],
    "sq_zmijorosl": [
        ("flag:zmij_trail_berries", "Oznaczone obejścia prowadzą z dala od żmijorośli. Dzieci z Granndilu mogą znów zbierać jagody, idąc objazdem przy kamieniach."),
        ("flag:zmij_trail_creek|flag:zmij_trail_ridge", "Część przejść oczyszczono, a pozostałe oznaczono tak, by ominąć żmijorośle. Tamir może znów wypuszczać dzieci po jagody."),
        ("flag:zmij_cleared_berries", "Żmijorośl przy drodze na jagody została pokonana. Tamir może znów wypuszczać dzieci z Granndilu starą ścieżką."),
    ],
    "sq_tiara": [
        ("flag:arenda_tiara_left", "Tiara została zapieczętowana pod korzeniami. Krąg Arendy zabezpieczył las, a trakt między Walenhall a Lasem Ostatniej Pieśni jest bezpieczniejszy dla wozów."),
        ("flag:arenda_tiara_taken", "Spaczony strażnik został pokonany, a tiara trafiła w twoje ręce. Serce Lasu bez tiary jest zagrożone kamienieniem, więc krąg Arendy przygotował kamienie do osobnej pieczęci."),
    ],
    "sq_lost_wagon": [
        ("flag:ford_wagon_saved", "Wóz Tobiasza bezpiecznie przejechał przez bród. Kupiec ocalił swój towar i zaoferował ci lepsze ceny na swoim kramie."),
        ("flag:ford_wagon_lost", "Wóz przewrócił się w brodzie i nurt porwał towar. Tobiasz przeżył i wypłacił niewielką nagrodę za pomoc."),
    ],
    "sq_bell_camp": [
        ("flag:camp_silent", "Posłaniec nie dotarł do dzwonu. Herszt padł, a beczki i bele sukna Wilhelma udało się odzyskać w całości."),
        ("flag:camp_done", "Herszt padł, a wozy Wilhelma znów mogą jeździć traktem. Po alarmie zbóje podpalili namiot i część towaru spłonęła."),
    ],
    "sq_ritual": [
        ("flag:crypt_ritual_stopped;flag:crypt_guide_alive", "Rytuał przebudzenia został przerwany. Uśpiony pozostał w spoczynku, a brat Radosz wrócił żywy do Hostomiła."),
        ("flag:crypt_ritual_stopped;flag:crypt_guide_dead", "Rytuał przebudzenia został przerwany, ale brat Radosz poległ w krypcie. Hostomił dowiedział się, jak zginął."),
        ("flag:crypt_ritual_done;flag:crypt_guide_alive", "Kultyści zdołali obudzić Uśpionego. Brat Radosz przeżył i wrócił do świątyni."),
        ("flag:crypt_ritual_done;flag:crypt_guide_dead", "Kultyści zdołali obudzić Uśpionego, a brat Radosz zginął. Hostomił otrzymał wieści o obu stratach."),
    ],
    "sq_dune_caravan": [("flag:dune_guide_dead", "Wóz dostarczył wodę ludziom na skraju Barin-Amal. Nahir poległ podczas obrony karawany, a Ishara przekazała ci jego włócznię.")],
    "sq_last_powdermaster": [("flag:powdermaster_peace", "Ostatni Prochmistrz odłożył rusznicę i opuścił warsztat, zabierając Oko Kazalfell do Kazalfell. W skrzyni zostały skradzione szkice zamka.")],
    "sq_kurrak": [
        ("flag:kurrak_dead", "Czaszki wróciły do valorańskich kurhanów. Kurrak zginął, a gobliny Krwawych Piór omijają wzgórza."),
        ("flag:kurrak_barrow", "Czaszki wróciły do valorańskich kurhanów. Kurrak przeżył, więc Orvald nadal ma powód, by trzymać straż przy grobach."),
    ],
    "sq_flour": [
        ("flag:flour_osmund_spared", "Mąka wróciła do kuchni portowej i Bryn znów piecze chleb dla uchodźców. Osmund odpracowuje kradzież, pomagając bez zapłaty w kuchni."),
        ("flag:flour_osmund_reported", "Mąka wróciła do kuchni portowej w Walenhall. Bryn znów piecze chleb dla uchodźców, a Osmund trafił w dyby."),
    ],
    "sq_cistern": [("flag:cistern_abbot", "Gobliny kradły wodę lanaryjskim kanałem, więc Aldis poleciła zakratować wylot. Zgodziła się też pójść do opata Aethana, żeby wyjaśnić dawne podejrzenia wobec mnichów.")],
    "sq_names": [
        ("flag:names_all", "Hadrek wyrył na jednej tablicy imiona Mardanów i elfów z Zielonego Hufca. Rodziny obu stron mogą przyjść pod ten sam pomnik."),
        ("flag:names_mardan", "Na tablicy znalazły się imiona Mardanów. Elfy składają liście pod pomnikiem, a ich polegli mogą zostać upamiętnieni osobno."),
    ],
    "sq_head_price": [
        ("flag:rolan_cleared", "Dowody oczyściły Rolana Mertha z zarzutów i może on wrócić do Amalren. Silar Venn został aresztowany za zabójstwo rewidenta i eskorty."),
        ("flag:dead_fugitive_rolan", "Rolan Merth zginął. Edren potwierdził jego śmierć i wypłacił nagrodę za list gończy."),
    ],
}
def quest(id, name, desc, stages, xp=0, gold=0, rewards=None, main=False, onComplete=None, level=1, region=None):
    variants = [{"cond": cond, "text": text} for cond, text in QUEST_RESOLUTION_VARIANTS.get(id, [])]
    Q.append(clean({"id":id,"name":name,"desc":desc,"resolution":QUEST_RESOLUTIONS[id],"resolutionVariants":variants or None,"stages":stages,"xp":xp,"gold":gold,"rewards":[{"item":i,"min":m} for i,m in (rewards or [])],"main":main,"onComplete":onComplete,"level":level,"region":region,"npcs":QUEST_NPCS.get(id)}))
quest("main","Piąty Klucz","Rok 1046 III Ery. Od otwarcia Wrót Wymiarów słudzy Kainera pustoszą Galithię. Licze szukają zaginionego Klucza Tigarusa – piątego Klucza do Twierdzy Arthal.",[
  stage("courier","W karczmie leży ranny galithijski kurier. Porozmawiaj z nim.",[ob("flag","flag:got_letter|item:courier_letter",text="Porozmawiaj z rannym kurierem")],"capital"),
  stage("capital","Zanieś list władcy: królowi Ladrigalowi (Kaldorn), Falhamowi (Durvan), Eldricowi XIX (Elonhall) albo Keldarosowi (Kentrahs).",[ob("flag","flag:capital_done",text="Oddaj list jednemu z władców")],"academy"),
  stage("academy","Odszukaj Magistrę Ilse Varn w Wysokiej Akademii w Elonhall.",[ob("flag","flag:ilse_briefed",text="Porozmawiaj z Magistrą Ilse Varn (Elonhall)")],"star_map",marker="elonhall"),
  stage("star_map","Odnajdź gwiezdną mapę Lanarów w podpiaskowym mieście pod Martwymi Kotlinami (Barin-Amal).",[ob("collect","lanar_star_map",text="Zdobądź Gwiezdną mapę Lanarów")],"map_return",marker="martwe_kotliny",level=9),
  stage("map_return","Zanieś mapę Magistrze Ilse do Elonhall.",[ob("flag","flag:map_read",text="Pokaż mapę Magistrze Ilse")],"fortress",marker="elonhall"),
  stage("fortress","Dotrzyj do Skrzydlatej Twierdzy pod Strzelistym Wierchem (przez Korytarz Bogów). Odkryj, co ukryli tam Lanarowie.",[ob("flag","flag:white_lady_dead",text="Przebij się przez lodowe hale Lanarów")],"bormfar",
        onComplete="journal:Biała Pani nie żyje. Za lodowymi halami Twierdzy zostały glify Lanarów.",marker="skrzydlata_twierdza",level=15),
  stage("bormfar","Odszukaj Bormfara Szalonego w Aethren – jedynego, który widział smoka w Wichrowych Grzbietach. (Magistra Ilse może pomóc.)",[ob("flag","flag:bormfar_told",text="Porozmawiaj z Bormfarem Szalonym (Aethren)")],"dragon",marker="aethren"),
  stage("dragon","Wejdź do leża w Wichrowych Grzbietach. Z Okiem Lanara może uda się przemówić do smoka.",[ob("collect","tigarus_key",text="Zdobądź Klucz Tigarusa")],"return_key",marker="wichrowe_grzbiety"),
  stage("return_key","Masz Klucz Tigarusa! Zanieś wieść Magistrze Ilse do Elonhall.",[ob("flag","flag:ilse_key",text="Porozmawiaj z Magistrą Ilse")],"gates",marker="elonhall"),
  stage("gates","Wyrusz na Rubieże Umarłych, do Wrót Wymiarów. Pokonaj Licza-Wodza Morvatha.",[ob("flag","flag:lich_lord_dead",text="Pokonaj Morvatha u stóp Wrót")],"choice",marker="wrota_wymiarow",level=18),
  stage("choice","Podejdź do Wrót Śmierci między monolitami. Zdecyduj o losie Klucza Tigarusa.",[ob("flag","flag:ending_chosen",text="Podejmij decyzję")],None,marker="wrota_wymiarow"),
],xp=3000,main=True,level=1)
quest("sq_torfun","Torfuny z Hebanowych Moczarów","Wójt Przylesia prosi o zabicie torfunów, które polują na bagniarzy.",[
  stage("hunt","Upoluj trzy torfuny albo zapytaj Olka o suchy grzbiet. Od martwej olchy dotrzyj niezauważenie do składu torfu i oznacz obejście. Przy wrogach pomoże skradanie (X).",[ob("kill","torfun",3,"Walka — zabij torfuny",location="hebanowe_moczary")],"report",marker="hebanowe_moczary",alternative="flag:torfun_track_checked"),
  stage("report","Wróć do wójta Przylesia.",[],None,marker="przylesie")],xp=200,gold=120,level=5,region="ligort")
quest("sq_honey","Nektar modrzenicy","Pszczelarz Pim z Ankandilu potrzebuje płatków modrzenicy ligortańskiej.",[
  stage("gather","Zbierz 6 płatków modrzenicy na Modrych Wzgórzach (kwitnie od Wodnia do Skwarca).",[ob("collect","modrzenica_petals",6,"Płatki modrzenicy")],"report",marker="modre_wzgorza"),
   stage("report","Zanieś płatki Pimowi.",[],None,marker="ankandil")],xp=120,gold=60,rewards=[("blekitnik",3)],onComplete="recipe:night_essence",region="ligort")
quest("sq_menhir","Poza menhirami","Druid Fenwick chce odzyskać odłamek świętego menhiru.",[
  stage("get","Odzyskaj odłamek z jaskini pod menhirem (Kamienne Ostępy).",[ob("collect","menhir_shard",1,"Odłamek menhiru")],"report",marker="kamienne_ostepy"),
   stage("report","Oddaj odłamek Fenwickowi.",[],None,marker="grassdren")],xp=350,gold=100,rewards=[("tome_stone_skin",1),("earth_weight",2)],onComplete="faith:3;flag:druid_friend",level=5,region="ligort")
quest("sq_lisciopior","Pióra liściopióra","Matrona Zielonej Grani chce powstrzymać kłusowników w Bezkresnej Puszczy.",[
  stage("hunt","Rozbij obóz kłusowników albo uwolnij ptaki i zabezpiecz dowód skupu piór.",[ob("kill","bandit_leader",1,"Herszt kłusowników",location="bezkresna_puszcza",prior=True),ob("kill","poacher",2,"Kłusownicy",location="bezkresna_puszcza",prior=True)],"report",marker="bezkresna_puszcza"),
  stage("report","Wróć do Matrony Aeliry w Zielonej Grani.",[],None,marker="zielona_gran")],xp=300,gold=80,rewards=[("elven_cloak",1)],onComplete="rep:ligort:5;faith:2",level=4,region="ligort")
quest("sq_rowni","Równi Żywiołom","Król Ladrigal chce zakończyć legendę pięciu przeklętych paladynów Erwina Żelaznorękiego.",[
  stage("hunt","Zgładź pięciu Równych Żywiołom: w Wilczych Borach, Hebanowych Moczarach, Kamiennych Ostępach, Złotej Kniei i w Jaskini Równych Żywiołom w Bezkresnej Puszczy.",[ob("flag","var:rowni_slain>=5",text="Zgładzeni Równi Żywiołom (5)")],"report",marker="bezkresna_puszcza"),
  stage("report","Wróć do króla Ladrigala w Kaldornie.",[],None,marker="kaldorn")],xp=1500,gold=800,rewards=[("steel_breastplate",1)],onComplete="rep:ligort:20",level=10,region="ligort")
quest("sq_vexra","Iskra i proch","Vexra Ningal z Kazalfell potrzebuje składników do nowej kapsułki.",[
  stage("gather","Zdobądź 3 gruczoły szyjne wrzątnika i 3 pęcherze gazowe migotnika.",[ob("collect","wrzatnik_glands",3,"Gruczoły wrzątnika"),ob("collect","migotnik_bladder",3,"Pęcherze migotnika")],"report",marker="kazalfell"),
   stage("report","Wróć ze składnikami do Vexry.",[],None,marker="kazalfell")],xp=250,gold=200,rewards=[("book_capsule",1),("flash_bomb",3)],onComplete="skill:alchemy:5",level=4,region="antryian")
quest("sq_born","Kamień Przodków","Born Żelazobrody chce odzyskać Kamień Przodków swojego rodu z Bastionu Sępów.",[
  stage("get","Odzyskaj Kamień Przodków z lochów Bastionu Sępów.",[ob("collect","born_stone",1,"Kamień Przodków")],"report",marker="bastion_sepow"),
   stage("report","Porozmawiaj z Bornem. Zdecyduj, czy zwrócisz kamień, czy zatrzymasz go jako amulet.",[],None,marker="kazalfell")],xp=500,gold=150,rewards=[("red_steel_sword",1)],onComplete="recipe:f_red_steel;recipe:f_red_sword;recipe:f_red_plate",level=7,region="antryian")
quest("sq_front_convoy","Zaopatrzenie na Rubieże","Irmina z Hondfell potrzebuje eskorty dla wozu z żywnością i wyposażeniem dla wojsk Galithii na Rubieżach Umarłych.",[
  stage("prepare","Gdy będziesz gotów do drogi, daj znać Irminie przy stajni w Hondfell.",[],None,marker="hondfell"),
  stage("escort","Osłoń wóz na Mglistej Przełęczy aż do Żelaznego Fortu.",[ob("flag","flag:convoy_delivered",text="Doprowadź wóz do Żelaznego Fortu")],None,marker="mglista_przelecz")],xp=350,gold=200,onComplete="rep:galithia:6",level=5,region="galithia")
quest("sq_topielica","Śmiech nad rozlewiskiem","Wiesna z Wiedźmich Torfowisk chce pomścić siostrę.",[
  stage("hunt","Poszukaj topielicy na Wiedźmich Torfowiskach po zmroku.",[ob("kill","topielica",1,"Topielica",location="wiedzmie_torfowiska")],"report",marker="wiedzmie_torfowiska"),
  stage("report","Wróć do Wiesny.",[],None,marker="wiedzmie_torfowiska")],xp=300,gold=120,rewards=[("noctus_flower",3)],level=6,region="galithia")
quest("sq_slonogrod","Ostatni port","Gunnar, dawny zarządca portu Słonogrodu, chce, by zatopione doki zostały oczyszczone.",[
  stage("kill","Zabij plugawego trolla w zatopionych dokach Słonogrodu.",[ob("flag","flag:slonogrod_cleared",text="Oczyść doki Słonogrodu")],"report",marker="slonogrod"),
   stage("report","Przynieś Gunnarowi wieści z doków.",[],None,marker="durvan")],xp=800,gold=300,rewards=[("red_steel_shield",1)],onComplete="rep:galithia:15",level=10,region="galithia")
quest("sq_uspieni","Uśpieni","Kapłan Kultu Wstrzymanego Oddechu prosi o ochronę krypt Elonhall przed kultystami Kainera.",[
  stage("kill","Zejdź do Krypt Uśpionych pod Elonhall i pokonaj arcykapłana kultu śmierci.",[ob("kill","cult_leader",1,"Arcykapłan kultu śmierci",location="elonhall")],"report",marker="elonhall"),
  stage("report","Wróć do brata Hostomiła.",[],None,marker="elonhall")],xp=450,gold=250,rewards=[("tome_frost_armor",1)],onComplete="faith:5;rep:antryian:10",level=8,region="antryian")
quest("sq_monastery","Milczący Grom","Opat klasztoru w Cienistej Skale potrzebuje piasku z ciał piaskunów.",[
  stage("gather","Zdobądź 3 garście piasku z ciał piaskunów (pustynia Barin-Amal).",[ob("collect","piaskun_sand",3,"Piasek z piaskuna")],"report",marker="barin_amal"),
   stage("report","Zanieś piasek do klasztoru.",[],None,marker="cienista_skala")],xp=350,gold=120,rewards=[("symbol_buaan",1),("desert_whisper",2)],onComplete="bless;faith:3",level=7,region="antryian")
quest("sq_zmijorosl","Białe kwiaty","Sołtys Granndilu prosi o wytępienie żmijorośli przy ścieżkach.",[
  stage("kill","Sprawdź trzy przejścia w Smoczych Lasach. Na północy idź od rozdwojonego pnia do wiadra, na wprost od głazu do wiązki drewna, na południu od połamanego pnia do koszyka. Pokonaj żmijorośle albo przejdź niezauważenie, używając osłon i skradania (X), i oznacz obejścia u celu.",[ob("kill","zmijorosl",3,"Walka — żmijorośle",location="smocze_lasy")],"report",marker="smocze_lasy",
    alternative=";".join("flag:zmij_trail_"+trail+"|flag:zmij_cleared_"+trail for trail in ("creek","ridge","berries"))),
  stage("report","Wróć do sołtysa Tamira.",[],None,marker="granndil")],xp=250,gold=120,rewards=[("zmijorosl_ointment",3)],level=4,region="mardania")
quest("sq_tiara","Las Ostatniej Pieśni","Kasztelan Walenhall prosi o oczyszczenie serca skażonego lasu.",[
  stage("kill","Oczyść Serce Lasu Ostatniej Pieśni – pokonaj spaczonego strażnika.",[ob("flag","flag:arenda_grove_cleansed",text="Oczyść Serce Lasu")],"decide",marker="las_ostatniej_piesni"),
   stage("decide","W Sercu Lasu zdecyduj, co zrobić z tiarą Arendy.",[ob("flag","flag:arenda_tiara_decided",text="Zdecyduj o tiarze między korzeniami")],"report",marker="las_ostatniej_piesni"),
   stage("report","Wróć do Hrodvara do Walenhall.",[],None,marker="walenhall")],xp=900,gold=400,onComplete="rep:galithia:10",level=11,region="galithia")
quest("sq_tiara_seal","Pieczęć bez tiary","Krąg Arendy przygotował kamienie pieczętne. Mają zatrzymać kamienienie Serca Lasu, choć tiara nie wróciła pod korzenie.",[
  stage("seal","Ułóż kamienie pieczętne wokół pustego miejsca po tiarze w Sercu Lasu. Dreniry atakują bez ostrzeżenia.",[ob("flag","flag:arenda_seal_done",text="Ułóż kamienie pieczętne")],"report",marker="las_ostatniej_piesni"),
   stage("report","Wróć do Hrodvara do Walenhall.",[],None,marker="walenhall")],xp=350,gold=100,level=9,region="galithia")
quest("sq_lost_wagon","Zaginiony wóz","Podsłuchana wieść: wóz kupca Tobiasza z Elonhall zaginął w drodze do Czarnego Brodu.",[
  stage("search","Woźnice widzieli wóz Tobiasza przy starym brodzie pod Czarnym Brodem. Idź śladem kolein i przeprowadź wóz przez bród – woły nie ruszą, gdy obok jest napastnik.",[ob("flag","flag:ford_done",text="Przeprowadź wóz przez bród")],None,marker="czarny_brod")],xp=400,level=5,region="antryian")
quest("sq_bell_camp","Dzwon w obozie","Wilhelm Karawaniarz stracił na jarmarcznym trakcie połowę wozów – zabrała je banda znad Czarnego Lustra.",[
  stage("camp","Rozbij obóz rozbójników nad Czarnym Lustrem. Zatrzymaj posłańca, zanim dobiegnie do dzwonu – inaczej zleci się reszta bandy.",[ob("flag","flag:camp_done",text="Zabij herszta bandy")],"report",marker="czarne_lustro"),
  stage("report","Wróć do Wilhelma Karawaniarza – czeka w Marwen.",[],None,marker="marwen")],xp=600,level=7,region="ligort")
quest("sq_ritual","Drugi krąg","Kultyści Kainera wrócili do krypt pod Elonhall – w starszej krypcie trwa rytuał przebudzenia.",[
  stage("descend","Zejdź z bratem Radoszem do starszej krypty. Przerwij rytuał albo chroń przewodnika – najlepiej jedno i drugie.",[ob("flag","flag:crypt_done",text="Rozstrzygnij los rytuału")],"report",marker="elonhall"),
  stage("report","Wróć do brata Hostomiła.",[],None,marker="elonhall")],xp=700,level=8,region="antryian")
quest("sq_skadra","Burza Północy","Skadra, przywódczyni Drimharów, wystawia cię na próbę.",[
  stage("duel","Pokonaj czempiona Drimharów przed grodem.",[ob("flag","flag:duel_yielded",text="Walcz z Harekiem, aż się podda")],"report",marker="grody_drimharow"),
  stage("report","Wróć do Skadry.",[],None,marker="grody_drimharow")],xp=500,gold=50,rewards=[("fur_cloak",1),("mammoth_fur",2)],onComplete="rep:galithia:5",level=8,region="galithia")
quest("sq_dune_caravan","Woda dla Barin-Amal","Ishara potrzebuje pomocy przy osłonie wozu z wodą na pustynnym szlaku.",[
  stage("prepare","Daj Isharze znać, kiedy zechcesz ruszyć z karawaną.",[ob("flag","flag:dune_caravan_departed",text="Wyrusz z karawaną")],"escort",marker="ashdath"),
  stage("escort","Przeprowadź wóz przez szlak i odeprzyj skorpionich jeźdźców.",[ob("flag","flag:dune_caravan_saved",text="Doprowadź wóz z wodą do celu")],"report",marker="barin_amal"),
  stage("report","Odbierz nagrodę za ocalenie karawany.",[],None,marker="ashdath")],xp=650,onComplete="rep:antryian:5",level=10,region="antryian")
quest("sq_ancestors_hammer","Próba przy kowadle","Bram Miedzionity zaprasza na próbę podczas Święta Młota.",[
  stage("work","Zanieś sztabę stali i węgiel Bramowi Miedzionitemu w Durvanie. Wykonaj i zahartuj klamrę do wozu.",[ob("flag","flag:ancestors_clasp_forged",text="Wykuj i zahartuj klamrę")],"report",marker="durvan"),
  stage("report","Pokaż Bramowi gotową klamrę.",[],None,marker="durvan")],xp=120,level=2,region="galithia")
quest("sq_great_hunt","Wielkie łowy","Saelor z Zielonej Grani szuka kogoś, kto podczas Festiwalu Łowieckiego zapoluje na prastarego trolla leśnego.",[
  stage("hunt","Wytrop prastarego trolla leśnego w Bezkresnej Puszczy – szukaj w głębi lasu, z dala od wejścia. Zdobądź jego brodę.",[ob("collect","ancient_troll_beard",1,"Omszała broda prastarego trolla")],"report",marker="bezkresna_puszcza"),
  stage("report","Zanieś brodę Saelorowi do Kaldornu.",[],None,marker="kaldorn")],xp=900,onComplete="rep:ligort:5",level=11,region="ligort")
quest("sq_last_powdermaster","Ostatni Prochmistrz","Pod Trzema Gardłami kryje się warsztat wygnanego rusznikarza z Kazalfell.",[
  stage("gallery","Przejdź sztolnię nad warsztatem: korytarz rusznic i kratę zamkniętą mechanizmem skałkowym.",[ob("flag","flag:pw_gate_open",text="Otwórz bramę-zamek")],"meet",marker="sztolnia_prochmistrza"),
  stage("meet","Odszukaj rusznikarza w warsztacie. Uważaj na rusznicę i ładunki prochowe.",[ob("flag","flag:powdermaster_dead",text="Pokonaj Ostatniego Prochmistrza")],"recover",marker="warsztat_prochmistrza"),
  stage("recover","Podnieś rusznicę pozostawioną przez Prochmistrza.",[ob("collect","eye_of_kazalfell",1,"Zdobądź Oko Kazalfell")],None,marker="warsztat_prochmistrza")],xp=1050,level=15,region="antryian")
quest("sq_kurrak","Czaszki z kurhanów","Starszy Orvald z Graven chce odzyskać czaszki wykopane z valorańskich kurhanów.",[
  stage("barrow","Obejrzyj rozkopany kurhan na Wzgórzach Kurhanów.",[ob("flag","flag:kurrak_barrow",text="Zbadaj rozkopany kurhan")],"skulls",marker="wzgorza_kurhanow"),
  stage("skulls","Ślady prowadzą do obozu Krwawych Piór. Zdejmij czaszki ze stelaża szamana Kurraka – pokonaj go albo zakradnij się do ogniska.",[ob("collect","valoran_skulls",1,"Czaszki z kurhanów")],"report",marker="krwawe_piora"),
  stage("report","Zanieś czaszki Orvaldowi do Graven.",[],None,marker="graven")],xp=650,gold=200,onComplete="rep:antryian:8",level=10,region="antryian")
# ======================================================================= część 46: zadania
quest("sq_flour","Mąka dla nabrzeża","Bryn z kuchni portowej w Walenhall dostała tylko dwa worki mąki z sześciu.",[
  stage("find","Dowiedz się, gdzie podziały się cztery worki mąki z dostawy z Atelborn. Księga wyładunków leży przy przystani.",[ob("collect","flour_sack",4,"Worki mąki")],"report",marker="walenhall"),
  stage("report","Zanieś mąkę Bryn do kuchni portowej.",[],None,marker="walenhall")],xp=80,gold=15,rewards=[("ship_pass",1)],level=1,region="galithia")
quest("sq_cistern","Woda pod skałą","Aldis, strażniczka cystern w Cienistej Skale, mówi, że co noc ubywa wody.",[
  stage("hunt","Złap złodziei wody: zaczaj się nocą przy starej lanaryjskiej kracie przy cysternie albo zejdź do kanałów pod skałą.",[ob("kill","goblin",3,"Złodzieje wody",location="cienista_skala")],"report",marker="cienista_skala"),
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
quest("sq_head_price","Cena głowy","Edren Vosk, łowca nagród z Białego Nabrzeża w Amalren, szuka Rolana Mertha. Skazany za zabójstwo królewskiego rewidenta i dwóch strażników zbiegł na południe.",[
  stage("search","Popłyń na Wyspy Przeklętych z Xulvanu, Winnej Przystani lub Szarego Języka. Odszukaj Rolana Mertha.",[],marker="wyspy_przekletych"),
  stage("rescue","Rolan odpiera atak przy wraku w głębi wyspy. Pokonaj napastników, zanim go zabiją.",[
      ob("flag","flag:island_skeleton_slain",text="Pokonaj szkielet"),
      ob("flag","flag:island_ghoul_slain",text="Pokonaj ghula")],"listen",marker="wyspy_przekletych"),
  stage("listen","Rolan przeżył atak. Możesz wysłuchać jego wersji wydarzeń.",[],marker="wyspy_przekletych"),
  stage("duel","Rolan stanął do walki. Pokonaj go i zabierz głowę.",[],marker="wyspy_przekletych"),
  stage("recover","Zabierz głowę Rolana. Leży tam, gdzie zginął.",[ob("collect","rolan_head",text="Zabierz głowę Rolana")],"report_head",marker="wyspy_przekletych"),
  stage("report_head","Zanieś głowę Rolana Edrenowi na Białe Nabrzeże w Amalren.",[],marker="amalren"),
  stage("verify","Porównaj rozkaz Venna z rejestrem odpraw i wacht na Białym Nabrzeżu w Amalren.",[],marker="amalren"),
  stage("report_truth","Pokaż Edrenowi rozkaz Venna i odpisy z rejestru. Razem przedstawicie dowody sędziemu portowemu.",[],marker="amalren"),
],xp=850,gold=450,level=8,region="mardania")
quest("sq_morgras_cook","Miska dla wodza","Krag, kucharz z drugiego poziomu sztolni Jonduru, potrzebuje świeżych składników. Obiecał nauczyć cię gotować zupę morgrasów i zapewnić gościnę w obozie piętro niżej.",[
  stage("collect","Zdobądź dwa włókna skałokorzenia, surowe mięso i sól.",[
      ob("collect","skalokorzen_fibers",2),ob("collect","raw_meat"),ob("collect","salt")],"report",marker="jondur"),
  stage("report","Zanieś składniki Kragowi na drugi poziom kopalni. Po oddaniu możesz zejść do obozu morgrasów.",[],None,marker="jondur")
],xp=180,onComplete="recipe:c_morgras_soup;flag:morgras_camp_truce",level=5,region="ligort")
quest("sq_red_vein","Krwawa żyła","Bram Miedzionity, płatnerz zbrojowni Durvanu, od miesiąca nie dostał rudy z Kazallachu. Górnicy sztygara Odruna zeszli za czarnymi czerwcami i ślad po nich zaginął.",[
  stage("log","Zejdź do Wnętrza Żelaznego Wulkanu w Kazallachu, na północ od Durvanu, i dowiedz się, co się stało z górnikami sztygara Odruna.",[ob("flag","flag:red_vein_log",text="Odszukaj ślad górników Odruna")],"vein",marker="kazallach"),
  stage("vein","Na dnie Wnętrza Żelaznego Wulkanu odszukaj krwawą żyłę i wykuj z niej bryłę rudy. Potrzebny kilof. Żyły pilnuje wódz Morgrasów.",[ob("collect","red_vein_ore",1,"Bryła z krwawej żyły")],"report",marker="kazallach"),
  stage("report","Zanieś bryłę Bramowi Miedzionitemu do Durvanu.",[],None,marker="durvan")
],xp=700,gold=150,onComplete="recipe:f_red_dagger;recipe:f_red_helm;recipe:f_red_shield;recipe:f_red_axe;recipe:f_red_greaves;rep:galithia:8",level=10,region="galithia")
write("quests", Q)
