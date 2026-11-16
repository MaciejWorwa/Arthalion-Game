# Arthalion RPG

Turowa gra RPG z widokiem z góry (styl Margonem / Tibia / Stoneshard), osadzona na **Starym Kontynencie** świata Arthalion. Wszystko w grze (rasy, profesje, bogowie, potwory, rośliny, receptury alchemiczne, lokacje, trasy, postacie i fabuła) pochodzi z Twojej wiki.

- **Silnik:** Unity 6 (6000.x), bez dodatkowych pakietów. Grafika 2D: Tilemap + SpriteRenderer, interfejs IMGUI.
- **Kod:** ~10 700 linii C#. Logika gry (`Scripts/Core`) to czysty C#, bez Unity – testowana osobno.
- **Treść:** 26 plików JSON (`Assets/Resources/Arthalion/Data`), ok. 1100 grafik PNG (`Assets/Resources/Arthalion/Sprites`).

![Makieta wioski](docs/makieta_wioski.png)
*Makieta złożona z grafik gry (nie zrzut ekranu z Unity).*

Więcej podglądów: [postacie gracza](docs/postacie_gracza.png), [potwory](docs/potwory.png), [przedmioty](docs/przedmioty.png). Notatki techniczne: [docs/NOTATKI_PROJEKTOWE.md](docs/NOTATKI_PROJEKTOWE.md).

---

## 1. Uruchomienie w Unity

### Sposób A – zalecany (nowy projekt + skopiowanie plików)
1. W Unity Hub utwórz nowy projekt z szablonu **Universal 2D** albo **2D (Built-In Render Pipeline)**, Unity **6000.x**.
2. Zamknij Unity.
3. Skopiuj z tego folderu do folderu `Assets` nowego projektu:
   - `Assets/Arthalion`
   - `Assets/Resources`
4. Otwórz projekt i poczekaj, aż Unity zaimportuje pliki (pierwszy import trwa ok. 1–2 minut).
5. Naciśnij **Play**. Gra uruchamia się sama w dowolnej scenie – nie trzeba nic podpinać.

### Sposób B – otwarcie folderu jako projektu
Unity Hub → **Add → Add project from disk** → wskaż ten folder (`Arthalion RPG`) → wybierz edytor 6000.x. Unity utworzy brakujące ustawienia projektu. Potem otwórz dowolną scenę albo użyj menu **Arthalion → Utwórz scenę gry i dodaj do buildu** i naciśnij Play.

### Menu „Arthalion” w edytorze
- **Utwórz scenę gry i dodaj do buildu** – tworzy `Assets/Arthalion/Arthalion.unity` i dodaje ją do listy scen do zbudowania gry.
- **Zaimportuj ponownie grafiki** – przydatne po podmianie PNG.
- **Sprawdź dane gry (JSON)** – sprawdza odwołania między plikami danych i wypisuje błędy w konsoli.
- **Otwórz folder zapisów**.

Grafiki z `Resources/Arthalion/Sprites` dostają automatycznie właściwe ustawienia importu: bez wygładzania, bez kompresji, z możliwością odczytu. Odpowiada za to `Assets/Arthalion/Editor/ArthalionEditor.cs`.

### Budowanie gry (.exe)
Menu **Arthalion → Utwórz scenę gry…**, potem **File → Build Profiles → Build**.

### Gdy coś nie działa
- **Błędy w czasie gry:** wyjątki i błędy trafiają też do pliku `Logs/arthalion_runtime.log` w folderze projektu (w zbudowanej grze – do `arthalion_runtime.log` w `Application.persistentDataPath`). Ten plik najłatwiej przesłać przy zgłaszaniu problemu.
- **Różowe lub niewidoczne obiekty:** użyj menu **Arthalion → Zaimportuj ponownie grafiki**.
- **Brak gry po Play:** sprawdź Console, czy w scenie nie ma obiektu `ArthalionDisableAutoBoot` (ten obiekt wyłącza automatyczny start gry).
- **Rozmyta grafika:** to samo co wyżej – ponowny import grafik.
- Sterowanie działa przy obu systemach wejścia Unity (starym i nowym Input System), bo gra korzysta z IMGUI.

---

## 2. Sterowanie

| Akcja | Klawisze |
|---|---|
| Ruch | WASD, strzałki, klawiatura numeryczna; skosy: Q, Z, Home, PgUp, End, PgDn lub 7/9/1/3 na klawiaturze numerycznej; kliknięcie pola – marsz (także przez drzwi). Wejście na przechodnia zamienia was miejscami |
| Atak | wejście na wroga lub kliknięcie go; **Shift + kierunek** / **Shift + klik** albo PPM → „Atakuj” – atak na każdego (napaść na mieszkańców to przestępstwo) |
| Rozmowa | **kliknięcie mieszkańca** – z odległości do 2 pól (np. przez ladę); E – najbliższy rozmówca |
| Kradzież | kieszonkowa: skradając się (**X**), stań obok mieszkańca: PPM → „Okradnij (szansa%)”; schowki: PPM na cudzej szafie, komodzie, kufrze czy skrzyni kupieckiej → „Otwórz wytrychem (szansa%)” / „Przeszukaj” |
| Menu pod PPM | na postaci: rozmawiaj, handluj, obejrzyj, atakuj, zdolności; na obiekcie: działania i „Obejrzyj”; na terenie: idź tutaj, obejrzyj; na pasku: przypisz zdolność lub przedmiot; w ekwipunku: użyj, na pasek, upuść |
| Przeciąganie w ekwipunku | LPM na przedmiocie i przeciągnij: zmiana kolejności, łączenie stosów, zakładanie (na miejsce sylwetki), zdejmowanie (do plecaka), przypisanie do paska; Esc lub PPM anuluje |
| Strzał | z łukiem/kuszą kliknij wroga lub **F** i wskaż cel; **Tab** – najbliższy wróg; wróg tuż obok – strzał z bliska z karą do celności (bez amunicji: cios kolbą) |
| Zamiana broni | **T** (albo przycisk nad paskiem, „Zestaw I / II” w ekwipunku) – dwa zestawy broni i drugiej ręki, np. kusza oraz miecz z tarczą; w walce pół tury |
| Zdolności, przedmioty | **1–0** (pasek na dole; przypisujesz w ekwipunku i oknie zdolności) |
| Interakcja | **E** / Enter – rozmowa, skrzynie, rośliny, ołtarze, schody, tablica ogłoszeń, picie ze studni (nabieranie wody – PPM); drzwi otwiera wejście w nie, a kolejny krok przez nie przechodzi; cudze schowki E przeszukuje tylko przy skradaniu |
| Podnieś | **G** |
| Skradanie | **X** – tylko gdy żaden wróg cię nie widzi; w walce ukrywa tylko Zniknięcie (Przemytnik), a Kamuflaż (Tropiciel) wzmacnia skradanie przed walką (umiejętność rośnie przy nieświadomych wrogach w pobliżu, ciosach z ukrycia, otwieraniu zamków i kradzieży kieszonkowej) |
| Odpoczynek / sen | **R** |
| Czekaj turę | Spacja / 5 na klawiaturze numerycznej |
| Panele | **I** ekwipunek (siatka, 11 zakładek rodzajów, sortowanie – także własna kolejność – wyszukiwarka, przeciąganie), **C** postać, **K** zdolności i talenty, **J** dziennik (z przyciskiem do bestiariusza), **O** rzemiosło (gotowanie, kowalstwo, alchemia), **B** bestiariusz (sortowanie, wyszukiwarka, szczegóły po kliknięciu), **L** rozwinięcie wiadomości, **H** pomoc, **Esc** menu |
| Zapis | dowolna liczba zapisów (nowy, nadpisz, wczytaj, usuń) w menu; **F5** szybki zapis, **F9** szybki odczyt; autozapis przy każdej zmianie lokacji |
| Przybliżenie | kółko myszy, +/− (skok o pełną wielokrotność, by pixel-art był ostry) |
| Wyjście krawędzią | otwiera mapę świata z podpowiedzią drogi; **Esc** zaraz potem zawraca – postać stoi znów przy krawędzi |
| Mapa | **M** otwiera mapę, kolejne **M** (albo Esc, PPM) zamyka ją bez zmiany położenia. Zakładka „Mapa lokacji” – plan miejsca z dachami, podpisanymi budynkami (karczma, kuźnia, świątynia…), kupcami, zejściami i ołtarzami; klik prowadzi postać w wybrane miejsce. Zakładka „Mapa świata” – wszystkie miejsca (nieodkryte przyciemnione) i sieć dróg, przybliżanie kółkiem myszy lub przyciskami +/−, przesuwanie przeciąganiem, i planer podróży: kliknij cel (znacznik albo nazwę), a po prawej pojawią się sposób podróży, warianty trasy, czas, koszt i prowiant; **Wyrusz w drogę** rusza od razu, także ze środka lokacji |
| Podróż | na mapie świata wybierz cel (klik lub „Dokąd stąd prowadzą drogi”), sposób podróży po lądzie (pieszo, konno, wozem) i wariant trasy: najszybsza (także łodzią i statkiem), tylko lądem (wzdłuż rzek brzegiem), najbezpieczniejsza. Przeciąganie przesuwa mapę, kółko przybliża, Spacja – centrowanie, **E** – wejście do miejsca |

---

## 3. Mechaniki

- **Oprawa:** ściany, skały, palisady i płoty dopasowują się do sąsiadów; podłoże ma nieregularne przejścia (trawa nachodzi na drogę, piasek na wodę, z pianą przy brzegu); woda i lawa falują, płomienie tańczą, drzewa kołyszą się na wietrze. Światło dnia i nocy (zmierzch, pełnia), pochodnia gracza, ogniska, paleniska, świece, lawa i oświetlone okna z migotaniem – nocą widać je z daleka. Postacie mają cień, podskakują w marszu, „oddychają”, robią wypad przy ataku, drżą i czerwienieją po trafieniu, a przy śmierci przewracają się. Cząsteczki: krew, kurz, iskry, śnieg zimą i w górach, spadające liście jesienią, świetliki nocą, popiół na pustkowiach. Winieta, wstrząs kamery przy trafieniu i pulsujące czerwone krawędzie ekranu przy niskim zdrowiu.
- **Mieszkańcy:** w przelocie rzucają krótkie kwestie (dymki nad głową) zależne od roli, pory dnia, pory roku i tego, kim jesteś (rasa, profesja, herezja, list gończy, rany, sława). Teksty dialogów pojawiają się litera po literze (klik w tekst pokazuje całość).

- **Tworzenie postaci:** 6 ras (człowiek, elf, półelf, krasnolud, gnom, drimhar-olbrzym), 7 profesji (najemnik, tropiciel, kapłan, guślarz, alchemik, przemytnik, kowal), ojczyzna (Ligort, Galithia, Antryian, Mardania), bóg-patron, 6 atrybutów, wygląd (kolor skóry i włosów, fryzura, zarost, kolor oczu, ubiór: strój profesji, podróżny, ciemny, odświętny albo futra – barwy i dodatki, krój i broń profesji zostają; przycisk „Losowo”), tryb hardcore. Mieszkańcy mają płeć zgodną z imieniem i tytułem (Karczmarka, Strażniczka…), a każdy wygląda trochę inaczej – fryzura, zarost, kolory i znaki dobierane są do osoby.
- **Rozwój:** 9 umiejętności rozwijanych przez używanie (im wyższa, tym wolniej rośnie; najwięcej uczą wyzwania na miarę umiejętności – słabi przeciwnicy, proste receptury i drobne transakcje prawie nie uczą; nauczyciele uczą podstaw do 50 – jedna lekcja dziennie, coraz drożej), poziomy z punktami atrybutów (z awansów najwyżej 30 w atrybucie; przedmioty i stany mogą dodać więcej) i talentów (punkt talentu tylko, dopóki zostały talenty do wybrania; okno K: talenty profesji, zaklęcia i talenty ogólne, w każdej grupie od najniższego poziomu), zaklęcia za punkt talentu albo z ksiąg, świątyń i fragmentów lanarskich grimuarów.
- **Walka turowa na siatce:** energia i szybkość, broń o różnym zasięgu, odporności na żywioły, statusy (krwawienie, trucizna, podpalenie, zamrożenie…; zatrucie trwa długo – do odtrutki, krwawienie – do opatrzenia), skradanie i ciosy w plecy. Istoty używają tylko zdolności, które w danej chwili mogą zadziałać; część ataków jest zapowiadana (`windup` w `gen_abilities.py`: Mroźny oddech, Lanarskie wyładowanie, Wybuch magmy, Płonące pióra i Krąg popiołu szamanów) – pola trafienia świecą na czerwono, ogłuszenie przerywa. Szamani wspierają swoich (cel `ally` + `allyTags`: wywar leczy rannego, feromony wprawiają pająki w szał). Spotkania w drodze mogą mieć skład gwarantowany (`must` w `gen_npcs.py`, np. łucznik w bandzie), strzelcy stają z tyłu i odskakują od walczącego wręcz.
- **Statystyki i obrażenia:** celność, unik, blok i trafienia krytyczne są w procentach (szansa trafienia = celność atakującego − unik celu). Łuk, kusza i broń prochowa zużywają amunicję przy każdym strzale; gdy wróg stoi tuż obok strzelca, celność spada (łuk −25%, kusza i arkebuz −15%, pistolet −5%), a bez amunicji zostaje cios kolbą. Dwa zestawy broni przełącza klawisz T. Broń zadaje obrażenia cięte, kłute lub obuchowe; każdy pancerz ma skuteczność zależną od materiału (kolczuga 125% na cięcia, ale 60% na grot i obuch; płyty dobre na cięcia i pchnięcia, słabsze na obuch; przeszywanica i futra najlepiej tłumią obuch). Panel postaci (C) pokazuje modyfikatory obrażeń w zwarciu i dystansowych, moc zaklęć, pancerz wg typu obrażeń i wszystkie odporności – każda wartość ma dymek z wyjaśnieniem, skąd się bierze. Siła Woli daje szansę na oparcie się strachowi, dezorientacji, halucynacjom i uśpieniu. Preparaty rzucane (ogień alchemiczny, kwasy, woda święcona, gazy) mają w dymku zasięg, obszar, obrażenia i nakładane stany – obszarowe ranią też rzucającego, jeśli stoi za blisko.
- **Magia i Piętno:** każde zaklęcie zostawia Piętno żywiołu. Zaklęcia żywiołów zna tylko postać z darem – kapłan, guślarz albo ktoś, kto w świątyni przyjął Znamię (poziom 3, 100 talorów); pozostałym paski Piętna się nie wyświetlają, dopóki go nie mają. Przy 40 i 70 punktach pojawiają się skutki uboczne, a przy 100 trwała blizna (przemiana ciała). Piętno słabnie z czasem, snem i modlitwą.
- **Modlitwy i wiara:** modlitwy kapłana (Modlitwa o zdrowie, Egzorcyzm, Uświęcenie, Boskie światło) zależą przede wszystkim od wiary (50 – bez zmian, 100 – +25%, 0 – −25%), Siła Woli dodaje 2% za punkt powyżej 5, Magia i kostury nie mają wpływu, nie zostawiają Piętna; święte obrażenia w pełni ranią nieumarłych i sługi Kainera, żywych – w połowie (woda święcona żywym w ogóle nie szkodzi). Wiarę daje modlitwa przy ołtarzu raz na dobę (ofiara do +5); powyżej 50 słabnie po 5 dniach bez modlitwy, grzechy ją obniżają.
- **Ołtarze Kainera:** zniszcz albo ulegnij pokusie (każdy ołtarz przyjmuje jeden dar). Modlitwa: Chłód grobu na dobę (strach nie działa, nieumarli widzą cię z bliska), wiara −10. Ofiara krwi: Łaska Kainera na dobę (kradzież życia 15%, +15% obrażeń przeciw żywym, jedno odroczenie śmierci, kultyści nie atakują pierwsi), 30% zdrowia, wiara −20. Piętno Kainera (na zawsze; trzecie kończy grę – ołtarz nie da więcej niż dwóch): trwały dar do wyboru – zaklęcie Wyssanie życia, Nieumarły oddech (szybsze leczenie w ciemności, odporność na truciznę) albo Cień Kainera (cienie w Ostatniej Podróży stoją przez pierwsze 15 tur), wiara −30. Po każdym rytuale: Woń grobu (herezja +10, gdy wyczuje ją kapłan, strażnik lub inkwizytor; kapłani odmawiają usług; zmywa ją woda święcona) i Dług wobec Kainera (cienie szybsze o 5% za punkt; przy wysokim Długu Kainer inaczej przemawia przy Wrotach). Pokuta przy ołtarzu własnego boga w świątyni (opłata i doba postu) zmywa Woń, przywraca wiarę do 50, zmniejsza Dług i oddaje Znamię kapłanowi, który je stracił przy wierze 0.
- **Herezja:** czarowanie bez kapłańskiego Znamienia przy świadkach ściąga inkwizycję. Kapłan legalnie włada tylko żywiołem swojego boga, a guślarz wieloma żywiołami, ale nielegalnie.
- **Kalendarz bogów:** 5 pór roku (Vinri, Tigarus, Pansus, Buaan, Orillan) wzmacnia żywioł danego boga i zmienia podróże oraz ceny. Fazy księżyca: przy pełni pojawiają się topielice, a magia powietrza jest silniejsza.
- **Ostatnia Podróż:** po śmierci biegniesz przez Wymiar Umarłych do światła swojego boga, uciekając przed cieniami Kainera. Złapanie oznacza Piętno Kainera, a trzecie kończy grę. W trybie hardcore śmierć jest ostateczna.
- **Mapa świata:** 81 miejsc i sieć tras: drogi, ścieżki, bezdroża, przełęcze, rzeki i morze. Podróż pieszo, konno lub wozem, a po wodzie łodzią lub statkiem – w trzech wariantach trasy. Liczą się dni, koszt, prowiant (każde zwykłe jedzenie: racja = 1 dzień, chleb i ser = pół dnia…) i obrok dla konia. W drodze trafiają się zdarzenia, spotkania i bitwy; okno zdarzenia podaje jego skutki (np. „tracisz 5 h drogi, −5 PZ”). Pora roku zmienia warunki (roztopy, zamknięte przełęcze, sztormy).
- **Lokacje:** miasta, wsie, porty, forty, obozy, ruiny, lasy, góry, bagna i pustynie są generowane deterministycznie z danych, a zmiany są zapamiętywane. Miasta mają kwartały zabudowane frontem do ulic, z podwórkami, rynkiem ze straganami, latarniami i zamkiem; wsie – zagrody przy drogach z ogródkami, stosami drewna i szyldami. Budynki mają dachy (strzecha, gont, dachówka, łupek, miedź, płaskie z piaskowca; zimą ze śniegiem, z dymiącymi kominami), które znikają po wejściu do środka i prześwitują, gdy stoisz przy bocznej lub tylnej ścianie (widać wtedy drzwi od północy). Do tego wielopoziomowe lochy, krypty, kopalnie i ruiny lanarskie z bossami; wejście do nich stoi na otwartym terenie, z dala od budynków.
- **Rzemiosło (O):** gotowanie przy ogniu lub z kociołkiem, kowalstwo przy kowadle (Kowalstwo + 2 × (Siła − 5) ≥ trudność), alchemia przy stole lub z zestawem alchemika. Znana receptura wymaga Alchemii co najmniej równej trudności. Szansa warzenia zależy od Alchemii, Percepcji i premii. Trafiony eksperyment z nową recepturą od razu daje wyrób. Znane połączenia podlegają zwykłym zasadom warzenia. Progi jakości w kuźni i alchemii to 45 i 70. Napoje, oleje i ciecze do rzucania zlewa się do pustych fiolek. Wróg w pobliżu przerywa pracę bez utraty składników. Kowal zapytany „Gdzie nauczę się kuć coś lepszego?” zdradza jedno źródło receptur (każdy kowal zawsze to samo: płyty i Czerwona Stal u Borna w Kazalfell, słoneczny komplet u Strażników Wydm w Ashdath albo księga run) – od tej chwili w kuźni pod znanymi recepturami widać te nieznane, wyszarzone, ze wskazówką „Gdzie poznać”.
- **Fiolki, studnie, alkohol:** po wypitej miksturze, wodzie czy alkoholu zostaje pusta fiolka (rzucona pęka); warzenie napoju jej wymaga, a woda, alkohol i krew przy warzeniu oddają swoją. Ze studni napijesz się raz na 2 godziny, a wodę do pustych fiolek (do 3 naraz) nabierzesz z tej samej studni raz na godzinę. Alkohol rozgrzewa, dodaje odwagi i Ogłady, ale obniża celność; pity po pijanemu może zamroczyć.
- **Handel i kontrakty:** ceny zależą od reputacji, pory roku i świąt. Lista sprzedaży pokazuje domyślnie tylko to, co kupiec skupuje; wiele sztuk kupuje się i sprzedaje suwakiem ilości. Tablice ogłoszeń oferują zlecenia: polowanie, zbieranie i dostawy (do rąk konkretnej osoby w miejscu doręczenia – przesyłkę oddaje się w rozmowie z adresatem) – cele są z okolicy (do ok. 140 km drogą lądową, na odludziu dalej), na jednej tablicy nic się nie powtarza, a każde zlecenie podaje, gdzie szukać (miejsca odkrywają się na mapie po przyjęciu). Szablony w `gen_npcs.py` (`C`); `hunt_local` to polowania na istoty z okolicy dobierane w grze (`Core/GameContracts.cs`). Z kontraktu można zrezygnować (reputacja −1). W stajni konie o różnych maściach; własnego konia można sprzedać i przemianować.
- **Pułapki:** 9 rodzajów (`Core/GameTraps.cs`: kolce, zatrute strzałki, gaz, ogień, runy piorunów i mrozu, kwas, sidła, obryw). Percepcja i Skradanie ułatwiają wykrywanie, a trudność rośnie z poziomem postaci. Wejście na uzbrojone pole zawsze ją uruchamia. Gra ostrzega przed wykrytą pułapką, a przeciwnicy omijają uzbrojone pola. Rozbrajasz z PPM dzięki Zręczności. Po nieudanej próbie jest 50% szansy na uruchomienie. Udane rozbrojenie daje PD i ćwiczy Skradanie.
- **Odpoczynek (R):** nie odpoczniesz, gdy widzisz wroga albo gdy niewidoczny wróg może do ciebie dojść – ten, który cię szuka, w 16 krokach, nieświadomy (śpi, krąży po swoim kącie) w 6, przyczajony w zasadzce – tylko tuż obok. Liczy się droga, a nie odległość przez ściany; pułapki i nieruchome istoty poza zasięgiem nie przeszkadzają. Okno odpoczynku od razu mówi, co przeszkadza; wróg, który się pojawi, przerywa sen.
- **Pancerz:** 1 punkt pancerza = 1 obrażenie mniej na trafienie, mnożone przez skuteczność materiału wobec typu obrażeń.
- **Zużycie i naprawa:** broń i pancerz mają wytrzymałość (zależną od rodzaju, materiału, jakości ★ i ulepszeń). Zużywają się w walce; uszkodzone (≤25%) działają słabiej, zniszczone (0%) – prawie wcale. Naprawa: przy kowadle (materiał wg przedmiotu: sztaby, drewno, skóra, płótno; trwa godzinami; granica zależy od Kowalstwa), zestawem naprawczym w drodze, alchemicznym spoiwem (Górniczy Klej +25%, Żmijowy Splot +35% – bez kowadła i bez Kowalstwa) albo u kowala za opłatą. Znaleziony i zdobyty sprzęt bywa sfatygowany. Nie zużywają się tylko nieliczne lanarskie artefakty (kostury, szata, kamienna tiara, Egida Lanarów) – za to żaden kowal ich nie przekuje.
- **Ulepszenia i runy:** w kuźni broń i pancerz ulepszysz do +3 (obrażenia/pancerz, wytrzymałość, przy +3 drugie gniazdo), a na sprzęcie wyryjesz runy (Żaru, Szronu, Gromu, Ostrza, Krwi, Tarczy, Ogniska, Życia, Trwałości). Kowal-NPC zrobi to za opłatą i bez ryzyka; samodzielne rycie może się nie udać (runa pęka). Nowa profesja **Kowal** zaczyna z Kowalstwem 30, młotem, zestawami naprawczymi i trzema recepturami run.
- **Kradzież i areszt:** kradzież kieszonkowa wymaga skradania; szansa zależy od Zręczności, Skradania, pory i czujności ofiary (strażnik, szlachcic, kupiec…). W domach, sklepach, karczmach, kuźniach, koszarach i zamkach stoją cudze szafy, komody, kufry i skrzynie kupieckie – zwykle zamknięte na zamek (wytrych); świadek przy zamku albo przy rzeczach wzywa straż. Opróżnione schowki mieszkańcy po kilkunastu dniach znów zapełniają. Przyłapany wybierasz jak w Baldur's Gate 3: grzywna, areszt (cela z kratą w koszarach lub areszcie miast, miasteczek, portów i fortów; rzeczy trafiają do depozytu; w celi można spać, a wyrok mija także we śnie), wykręcenie się (Ogłada) albo walka. Z aresztu można uciec wytrychem – wtedy list gończy, a depozyt trzeba wykraść. We wsiach zamiast aresztu są dyby.
- **Światło:** pochodnie (ok. 2 h), świece (4 h) i latarnie (8 h na flakonie oleju) palą się tylko po zmroku i w podziemiach; wypalona pochodnia ustępuje kolejnej z plecaka, latarnia sama dolewa oleju.
- **Dźwięk:** muzyka zależna od miejsca i sytuacji – 26 utworów w pulach (osady z motywem królestwa: krasnoludzki w Galithii, pustynny w Ant-Ryianie, elficki w Mardanii, ludowy w Ligorcie; miasta; dzicz wg krainy: łąki i lasy, mróz i góry, pustynia i step, bagna i zgnilizna; podróż; podziemia i krypty; walka i walka z bossem; menu; Wymiar Umarłych). Każde miejsce ma „swój” pierwszy utwór, przy zmianie miejsca muzyka się zmienia, a po ok. 2 minutach gra następny utwór z puli albo chwilę słychać samo tło (poza walką), tła otoczenia (ptaki, świerszcze, wiatr, kapanie wody, gwar osady, morze) i efekty (ciosy, zaklęcia, drzwi, monety, awans…). Głośność ogólna, muzyki, efektów i otoczenia – w Opcjach.
- **Bestiariusz (B):** pokonane istoty z opisem, statystykami walki, odpornościami i podatnościami, zdolnościami i miejscami występowania; łupy poznajesz po 3 pokonanych.
- **Fabuła:** główny wątek (od kuriera przez Akademię, mapę Lanarów, Bormfara i smoka po Wrota Kainera, z trzema zakończeniami) oraz 14 zadań pobocznych.

---

## 4. Rozbudowa gry

### Struktura
```
Assets/
  Arthalion/
    Scripts/Core/    logika gry (czysty C#): Game*.cs, MapGen, Stats, Calendar, Json…
    Scripts/Game/    warstwa Unity: GameRoot (pętla, sterowanie), WorldView, WorldMapView, UI*.cs
    Editor/          import grafik i menu „Arthalion”
  Resources/Arthalion/
    Data/            dane gry – JSON
    Sprites/         grafika PNG: tiles, objects, actors, items, icons, fx, ui, world
Tools/
  datagen/           skrypty Python, które wygenerowały JSON z wiki
  artgen/            proceduralny generator pixel-artu (Python + Pillow)
  audiogen/          proceduralna muzyka, efekty i tła (Python + numpy + scipy, OGG przez ffmpeg)
```

### Dane (JSON)
Każdy plik to lista obiektów z polem `id`. Najważniejsze pliki:

| Plik | Zawartość |
|---|---|
| `races`, `professions`, `traits`, `homelands`, `gods` | tworzenie postaci, bogowie i ich zaklęcia |
| `abilities`, `statuses` | zdolności, zaklęcia, statusy |
| `items`, `recipes`, `plants`, `shops` | przedmioty, receptury, rośliny do zbierania, sklepy |
| `monsters`, `encounters` | przeciwnicy (statystyki, łupy, AI), zdarzenia w podróży |
| `locations`, `routes`, `biomes`, `tiles`, `travel` | miejsca na mapie, trasy, biomy, kafle, sposoby podróży |
| `npcs`, `dialogues`, `quests`, `contracts`, `books`, `texts`, `festivals` | postacie, rozmowy, zadania, zlecenia, księgi, teksty, święta |
| `config` | ustawienia ogólne (mapa świata, waluta, start) |

**Przykład – nowy potwór** (`monsters.json`):
```json
{ "id": "bagienny_upior", "name": "Bagienny upiór", "desc": "…", "level": 5, "hp": 40,
  "attack": {"min": 4, "max": 9, "type": "ice"}, "acc": 75, "evasion": 10, "armor": 1,
  "speed": 100, "sight": 7, "ai": "aggressive", "tags": ["undead"],
  "loot": [{"item": "bone_dust", "chance": 0.5, "min": 1, "max": 2}], "xp": 40 }
```
Żeby pojawiał się w świecie, dopisz go do `monsters` (lub `nightMonsters`) w wybranym biomie w `biomes.json`, np. `"bagienny_upior": 1.5` (waga losowania). Typy obrażeń: `cut`, `pierce`, `blunt`, `fire`, `ice`, `water`, `earth`, `air`, `death`. Zachowania AI: `aggressive`, `ambush`, `neutral`, `passive`, `coward`, `critter`.

**Grafika:** plik `Sprites/actors/bagienny_upior.png` (32×32 px, większe i szersze dozwolone – dół obrazka stoi na polu, środek w poziomie). Jeśli grafiki brak, gra rysuje kolorowy zastępnik, więc nic się nie psuje. Istoty z ilustracji w Lore świata (kurhaniec, wargul, morgrasi, trolle, jeźdźcy itd.) rysuje `Tools/artgen/creatures.py` – widok z boku, pysk w prawo (silnik odbija grafikę, gdy istota idzie w lewo).

### Nazewnictwo grafik
- `tiles/<id kafla>[_1.._3].png` – podłoże 32×32, wysokie obiekty (drzewa, ściany) 32×48 i więcej
- `objects/<sprite>.png`, opcjonalnie `_open` / `_used`
- `actors/<id potwora>.png`, `actors/npc_<rasa>_<rola>.png`, `actors/pc_<rasa>_<profesja>_<m|f>.png`. Postać gracza musi używać pierwszego koloru skóry i włosów rasy oraz ich odcieni ×0,78, bo silnik je przemalowuje.
- `items/<id>.png`, `icons/ab_<id zdolności>.png`, `fx/<pocisk>.png`, `ui/…`, `world/node_<rodzaj>.png`, `world/WorldMap.jpg`
- **Ściany i skały dopasowane do sąsiadów:** `tiles/<ściana>_a<maska>.png` (32×48), maska N=1, E=2, S=4, W=8 – bit ustawiony, gdy obok stoi ściana tej samej grupy. Rzędy 0–15 to wierzch wystający nad kafel, 16–47 – sam kafel; gdy pod spodem jest ściana (bit S), rysuje się sam wierzch. Skały mogą mieć warianty `<id>_1_a<maska>`. Palisada w pionie: `palisade_v` / `palisade_vb` (dolny koniec), płot: `fence_v`. Drzwi w ścianie bocznej: `objects/door_*_side[_open]`. Brak pliku = zwykła grafika.
- **Animacje klatkowe:** `<nazwa>_f1`, `_f2`… obok grafiki bazowej (kafle, cechy terenu, obiekty). Drzewa, trzciny i zboże kołyszą się (kolejność 0-1-0-2), paleniska i ogniska migoczą, woda i lawa (`water_shallow_f1…`) falują jako kafle animowane.
- Postacie i potwory nie mają cienia w grafice – silnik rysuje go sam (zostaje na ziemi, gdy istota podskakuje).

### Skrypty w dialogach i zadaniach
Opcje dialogu mają pola `cond` (warunki) i `act` (akcje). Kilka wpisów oddziela się średnikiem `;`, a `!` neguje warunek.

- **Warunki:** `flag:x`, `var:x>=3`, `quest:id` lub `quest:id=etap` (zadanie w toku), `questdone:id`, `lesson:umiejętność:cena` (lekcja dostępna: dziś jeszcze nie było, poniżej 50, stać cię), `lessondone:umiejętność`, `queststarted:id`, `item:id` lub `item:id>=3` (w plecaku), `has:id` (w plecaku, na sobie albo w drugim zestawie broni), `race:elf`, `prof:priest`, `god:vinri`, `nogod`, `licence:fire`, `nolicence`, `npclicence`, `home:ligort`, `rep:ligort>=5`, `season:tigarus`, `night`, `day`, `fullmoon`, `chance:0.3`, `loc:id`, `ability:id`, `recipe:id`, `horse`, `hardcore`, `contract`, `wanted`, `killed:potwór`, `dead:npc`, `marks>=1`, `gold>=100`, `level>=5`, `faith>=20`, `heresy<30`, `day>=40`, `since:x>=1` (pełne dni od akcji `stamp:x`; bez stempla zawsze fałsz), `status:id` (gracz ma stan, np. `status:grave_scent`), `wield:bow,crossbow` / `wield:none` (klasa broni w ręku), `wieldmat:red_steel`, `feature:temple` (budynek w osadzie); `a|b` w jednym członie – wystarczy jeden wariant (`flag:dragon_peace|flag:dragon_slain`); atrybuty (`sila`, `zrecznosc`, `kondycja`, `percepcja`, `wola`, `oglada`) i umiejętności (`melee`, `ranged`, `magic`, `herbalism`, `alchemy`, `smithing`, `survival`, `trade`, `stealth`) bez przedrostka, np. `sila>=6`
- **Akcje:** `flag:x`, `unflag:x`, `var:x=3` / `var:x+=1` / `var:x-=1`, `give:item[:ile]`, `take:item[:ile]`, `gold:50` / `gold:-50`, `xp:100`, `quest:id`, `stage:id:etap`, `complete:id`, `fail:id`, `rep:ligort:5`, `faith:5`, `heresy:10`, `shop[:id]`, `inn[:cena]`, `train`, `alchemy`, `contracts`, `initiate` / `initiate:@npc`, `setgod:@npc`, `licence:żywioł`, `heal[:ile]`, `cure`, `teach:zdolność`, `recipe:id`, `msg:tekst`, `lore:tekst`, `journal:tekst`, `payfine`, `despawn:potwór`, `provoke:potwór`, `dialogue:id`, `spawn:potwór[:ile]`, `discover:lokacja`, `horse[:cena]`, `bless`, `teleport:lokacja[:wejście]`, `end`, `endgame:zakończenie`, `sethome`, `kill_npc`, `hostile`, `leave`, `strain:żywioł:ile`, `attr:sila:1`, `skill:nazwa:ile`, `lesson:umiejętność:przyrost:cena` (lekcja: cena rośnie z umiejętnością, raz dziennie, do 50), `time:minuty`, `stamp:x` (zapamiętuje dzień – do `since:`), `dungeon:głębokość`, `screen:nazwa`
- **Wstawki w tekstach:** `{name}`, `{race}`, `{npc}`, `{loc}`, `{god}`, `{season}`, `{date}`, `{rumor}` (wieści), `{advice}` (rada na drogę), `{secret}` (zwierzenie), `{fine}` (grzywna z listu gończego w tym królestwie), `{greeting}`, `{currency}`, `{locdesc}`, `{hello}` (powitanie zależne od pory dnia), `{lessonprice:umiejętność:cena}` (aktualna cena lekcji), `{timeofday}`, `{kingdom}`, `{sir}` / `{Sir}` (panie/pani)
- **Odmiana przez płeć gracza:** `{g:forma męska|forma żeńska}`, np. `{g:Zabiłem|Zabiłam} je.` – działa w tekstach, opcjach, kwestiach i zakończeniach.
- **Odmiana przez płeć rozmówcy:** `{n:forma męska|forma żeńska}` – według płci mieszkańca, z którym trwa rozmowa albo który mówi kwestię w przelocie, np. `{n:Kowal|Kowalka} ociera pot z czoła.` Teksty ról (`role_*`, plotki `rumor_role_*`, kwestie `bark_*`) muszą jej używać, bo każda rola może być kobietą albo mężczyzną.
- **Warianty i teksty zależne od sytuacji:** tekst węzła `"A||B||C"` – losowany jeden wariant. Pole węzła `"alts": [{"cond": "night", "text": "…"}]` – pierwszy pasujący warunek zastępuje tekst (np. nocą, po wykonaniu zadania, dla innej rasy). W generatorze: `n(id, tekst, opcje, alts=[("night", "…")])`.
- **Plotki, rady i zwierzenia (texts.json):** `rumor_…`, `advice_…`, `secret_…` z przyrostkami `npc_<id>_N`, `<lokacja>_<rola>_N`, `<lokacja>_N`, `role_<rola>_N`, `<królestwo>_N`, `season_<bóg>_N`, `any_N` (rady także `biome_<biom>_N`). Klucz z dopiskiem `_if` (np. `rumor_ligort_5_if`) to warunek – wieść krąży tylko wtedy, gdy jest spełniony. W `gen_texts.py` wpis `("tekst", "warunek")`. Dzięki temu po zadaniu stare plotki znikają, a ich miejsce zajmują nowe.
- **Kwestie w przelocie (texts.json):** `bark_<rola>_N`, `bark_any_N`, `bark_night_N`, `bark_morning_N`, `bark_evening_N`, `bark_season_<bóg>_N`, `bark_loc_<lokacja>_N`, `bark_kingdom_<królestwo>_N`, `bark_fullmoon_N`, `bark_festival_N`, reakcje na gracza: `bark_race_<rasa>_N`, `bark_prof_<profesja>_N`, `bark_heretic_N`, `bark_wanted_N`, `bark_hurt_N`, `bark_famous_N`, `bark_kainer_N`, postacie nazwane: `bark_npc_<id>_N`. Powitania: `greet_N`, `greet_<rasa NPC>_N`, `greet_meet_<rasa gracza>_N`, `greet_role_<rola>_N`, `greet_night_N`, `greet_heretic_N`.

### Generatory (opcjonalne)
- Źródłem dialogów i zadań jest `Tools/datagen/gen_story.py`. Powitania, kwestie w przelocie i szyldy karczm są w `gen_texts.py`, a spotkania na trakcie w `gen_npcs.py`. Po edycji uruchom `python Tools/datagen/build_all.py` i zapisz w tym samym commicie zmiany źródeł oraz wygenerowanych plików z `Assets/Resources/Arthalion/Data`.
- `python Tools/datagen/build_all.py --check` sprawdza zgodność JSON-ów z generatorami w katalogu tymczasowym. GitHub uruchamia tę kontrolę i testy rdzenia przy pushu i pull requeście. `Tools/datagen/build_all.sh` wywołuje ten sam generator. Aby odtworzyć `books.json` z wiki, ustaw `ARTHALION_WIKI` na jej katalog.
- `Tools/artgen/build_all.py` (wymaga `pip install pillow numpy`) odtwarza grafikę proceduralną. Tak samo nadpisuje PNG o tych samych nazwach, więc własne grafiki najlepiej trzymać pod innymi nazwami albo podmieniać je po generacji.
- `Tools/audiogen/build_all.py` (wymaga `pip install numpy scipy`, a do OGG – programu `ffmpeg`; bez niego zapisze WAV) odtwarza `Resources/Arthalion/Audio/{music,ambient,sfx}`. Utwory to pętle; ich tempo, tonacje, instrumenty i sekcje ze zmienną obsadą (`arrange`) ustawia słownik `TRACKS` w `music.py` (`python music.py nazwa …` – tylko wybrane utwory). Które utwory grają gdzie – `Game/UIAudio.cs`, zmianę i przerwy ciszy – `AudioManager.SetMusicPool`. Własne nagrania wystarczy wgrać pod tymi samymi nazwami. Edytor importuje muzykę strumieniowo (`ArthalionAudioImporter`).
- Dachy budynków maluje w locie `Core/Roofs.cs` (bez plików graficznych) – rodzaj pokrycia wybiera `MapGen.AddRoof`.

### Testy (opcjonalne, wymagają .NET 8 SDK)
- `Tools/Tests/CoreTest` – `dotnet run` uruchamia testy logiki gry bez Unity: generowanie wszystkich lokacji, tworzenie postaci, walkę, zapis i odczyt, podróże, Ostatnią Podróż oraz przejście głównego wątku.
- `Tools/Tests/UnityCompileCheck/UnityCheck` – `dotnet build` sprawdza, czy warstwa Unity się kompiluje (na zaślepkach API Unity).
- `Tools/Tests/Fuzz` – `dotnet run -- 20 300` rozgrywa tysiące losowych akcji (ruch, walka, dialogi, handel, zapis) w wielu lokacjach i wypisuje każdy wyjątek.
- `Tools/Tests/UiAudit` – `python3 make_stub.py && dotnet run` rysuje panele gry poza Unity i wypisuje napisy, które się nie mieszczą albo na siebie nachodzą (plik i linia), dla kilku rozdzielczości (`dotnet run -- 1920 1080 1280 1024`).
- `Tools/Tests/Preview` – podgląd lokacji bez Unity: `dotnet run -- przylesie 720 level.json` zapisuje mapę (720 = minuta doby, 1350 = noc), a `python render.py level.json obraz.png` rysuje ją z grafikami, przejściami podłoża, ścianami i światłem.

### Zapisy gry
`%USERPROFILE%/AppData/LocalLow/<firma>/<projekt>/saves/*.json`, czyli `Application.persistentDataPath/saves`. Każdy zapis to `<id>.json` + `<id>.meta` (nazwa, opis, data). Stałe: `auto` (autozapis) i `quick` (F5); zapisy z menu mają nazwy `s_<data>_<godzina>`.

---

## 5. Co dalej (pomysły)
- Ręcznie rysowana grafika: wystarczy podmienić PNG o tych samych nazwach.
- Nowy Kontynent jako rozszerzenie: nowe wpisy w `locations`/`routes` i fragment mapy.
- Więcej zadań pobocznych i dialogów (same pliki JSON, bez programowania).
