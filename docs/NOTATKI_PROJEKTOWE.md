# Arthalion RPG – notatki projektowe (stan na 12.11.2026, część 4)

## Repozytorium
- GitHub: `MaciejWorwa/Arthalion-Game` (prywatne). Kopia lokalna u Maćka: `C:\Users\macie\Documents\GitHub\Arthalion-Game`.
- Unity przy pierwszym otwarciu wygeneruje pliki `.meta` – trzeba je dodać do repo.

## Decyzje
- Silnik: **Unity 6 (6000.x)**. Zakres: **cały Stary Kontynent** (4 królestwa: Ligort, Galithia, Antryian, Mardania); Nowy Kontynent jako przyszłe rozszerzenie. Walka: **turowa na siatce** (w stylu Stoneshard).
- Widok z góry 3/4, kafle 32×32 px (PPU 32), styl Margonem/Tibia.
- Gra startuje sama w każdej scenie (`[RuntimeInitializeOnLoadMethod]`). Interfejs w IMGUI, więc działa przy starym i nowym Input System.

## Architektura
- `Assets/Arthalion/Scripts/Core` – czysty C# (namespace `Arthalion`), bez zależności od Unity: Json, Defs, GameDB, State, Calendar, Level, Fov, Stats, Game (+ partiale: Combat, AI, Actions, World, Script, Economy, Travel), MapGen.
- `Assets/Arthalion/Scripts/Game` – warstwa Unity (namespace `Arthalion.UnityGame`): GameRoot (pętla, kamera, sterowanie), WorldView (Tilemap + SpriteRenderer, sortowanie y*4, mgła wojny), WorldMapView, SpriteLib, UIStyle, UIMenus, UIHud, UIPanels, UIInteract.
- `Assets/Arthalion/Editor/ArthalionEditor.cs` – import grafik (Point, bez kompresji, odczytywalne) i menu „Arthalion”.
- Dane: `Assets/Resources/Arthalion/Data/*.json` (26 plików). Grafika: `Assets/Resources/Arthalion/Sprites/{tiles,objects,actors,items,icons,fx,ui,world}`.
- Narzędzia: `Tools/datagen` (Python → JSON z wiki), `Tools/artgen` (Python + Pillow → proceduralny pixel-art, `build_all.py`), `Tools/Tests` (CoreTest, UnityCompileCheck na zaślepkach API Unity).

## Kluczowe mechaniki
6 ras, 7 profesji, 5 bogów + zakazany Kainer; Piętno żywiołów (progi 40/70, blizna przy 100); herezja i Znamię kapłańskie; kalendarz 350 dni (10 miesięcy × 35 dni, 5 pór bogów); pełnia (topielice, silniejsza magia powietrza); Ostatnia Podróż po śmierci (3 Piętna Kainera = koniec gry, opcja hardcore); mapa świata z 81 miejscami i trasami (droga, ścieżka, bezdroża, przełęcz, rzeka, morze) oraz środkami podróży (pieszo, konno, wóz, łódź, statek), zużycie prowiantu i zdarzenia w drodze; alchemia z recepturami z wiki i eksperymentami; kuźnia, kuchnia, sklepy, kontrakty; główny wątek z 3 zakończeniami i 14 zadań pobocznych; DSL warunków i akcji w dialogach i zadaniach.

## Konwencje grafik
- `pc_<rasa>_<profesja>_<m|f>` – skóra i włosy w pierwszym kolorze rasy oraz odcieniu ×0,78 (silnik przemalowuje dokładnie te wartości, licząc float32 i zaokrąglając bankierskie).
- `npc_<rasa>_<rola>`; potwory pod swoim `id` (skala z pola `scale` w JSON); kafle `<id>[_1.._3]`; obiekty z wariantami `_open` / `_used`; ikony zdolności `ab_<id>`.
- Wysokie sprite'y (>32 px) mają punkt obrotu na środku dolnego kafla.

## Zmiany 12.11.2026 (gałąź `ulepszenia-grafiki`)
- **Błędy:** wejście w otwarte drzwi je zamykało (nie dało się przejść) – naprawione w `TryMove`; marsz kliknięciem przechodzi przez zamknięte drzwi; klik w otwarte drzwi obok = krok, nie zamknięcie. Zakończenia i dialogi odmieniają się przez płeć gracza. Generator tekstów nie kasuje już `books.json`, gdy brak plików wiki. Mniej alokacji w IMGUI (paski).
- **Grafika (artgen):** `autotile.py` – ściany/skały/palisady/płoty dopasowane do sąsiadów (`_a<maska>`), drzwi z nadprożem i drzwi boczne; `animframes.py` – kołysanie drzew, płomienie; woda i lawa w 4 klatkach; wspólny szum bazowy kafli (brak widocznej siatki); istoty bez cienia w grafice.
- **Unity:** `TerrainBlend` (przejścia podłoża liczone w locie), `AnimTile` (animowane kafle), nowy `WorldView` (światło z `Core/Lighting.cs`, cząsteczki, pogoda, animacje istot, winieta, wstrząs kamery), kamera z całkowitym przybliżeniem i przyciąganiem do pikseli, dialog z efektem pisania i ramką portretu, dymki z kwestiami NPC.
- **Rdzeń:** `Lighting.cs` (źródła światła; oświetlone miejsca widać nocą z daleka), w osadach nocą wzrok min. 5 pól, `GameBarks.cs` (kwestie w przelocie), zdarzenie `attack` (wypad), dialogi: warianty `||`, `alts`, `{g:…|…}`, `{sir}`, `{hello}`.
- **Dialogi:** wszystkie 52 przepisane (295 węzłów zamiast 173) z zachowaniem warunków i akcji zadań; 190 nowych tekstów (powitania, kwestie w przelocie).

## Zmiany 12.11.2026, część 2 (ta sama gałąź)
- **Mapa świata (czarny ekran):** kamera zostawała nad mapą lokalną, a mapa świata leży pod (10000, 10000) – teraz po przejściu na mapę kamera centruje się na graczu. Ikony miejsc i linie tras mają rozmiar liczony w pikselach ekranu (wcześniej były kropkami 2 px na mapie 3456 jednostek). Wyjście krawędzią zaznacza cel w tym kierunku (`Game.lastExitDir` → `GameRoot.SuggestExitDestination`). Panel miejsca ma listę „Dokąd stąd prowadzą drogi” (przyciski sąsiednich miejsc). Błędy i wyjątki zapisują się do `Logs/arthalion_runtime.log`.
- **Grafika istot na podstawie ilustracji z Lore świata:** nowy `Tools/artgen/creatures.py` (części ciała jako maski cieniowane „poduszkowo”, widok z boku). Przerysowane: kurhaniec, jeździec Krwawych Piór (goblin siedzący okrakiem, łuk na plecach, czaszka przy siodle), wargul (czarny, ślepy, gwiaździsty różowy nos), morgras i wódz (szara skóra, tatuaże, hełm z grzebieniem, ogon z buławą), olbrzymi pająk, Biała Pani, olbrzymi skorpion, jeźdźcy na pająku i skorpionie, 4 rodzaje trolli i Utopiec z doków, bies, błyskolot (szybująca żaba), rój czerwców (chrząszcze), Złodziej Myśli (skrzydlaty kot), peszak, rogodziób, liściopiór, wrzątnik, tarczogrzbiet, mamut, żmijorośl, torfun, hasai. Szersze sprite'y (do 46 px) – skalę w JSON zmniejszono tam, gdzie grafika urosła. `UIStyle.Icon` zachowuje proporcje szerokich obrazków.
- **Nowe istoty (podręcznik „Arthalion RPG”, rozdz. 13):** wywerna (plucie jadem, grzechotka), Pożeracz Dusz (pożarcie duszy, Ostrze Burzy), Nienazwany (nocą), Pomiot Kainera, krwiopij, szczur, krwiożerczy ogar, golem magmowy, zombie, morgras na wargulu – z miejscami występowania, spotkaniami w drodze i łupami. 6 nowych zdolności potworów.
- **Nowe przedmioty (rozdz. 10):** 19 broni (nóż, kastet, pałka, pałka z kolcami, nadziak, kiścień, szabla, rapier, miecz dwuręczny, glewia, halabarda, młot dwuręczny, łapacz, Ostrze Burzy, krótki i długi łuk, ciężka kusza, arkebuz, pistolet), amunicja prochowa, puklerz, pawęż, czepiec kolczy, słoneczny hełm i nagolenniki, nogawice z Czerwonej Stali, składniki z wywerny. Cechy broni z podręcznika przełożone na mechanikę gry (ogłuszenie, przebicie pancerza, celność, unieruchomienie). Dodane do sklepów i łupów.

## Zmiany 12.11.2026, część 3 (ta sama gałąź)
- **Nazwy:** Życie → Zdrowie (PŻ → PZ), Wola → Siła Woli, Dziki mag → Guślarz (także w tekstach), Kapłan Żywiołu → Kapłan, umiejętność Magia żywiołów → Magia.
- **Panel postaci** (`Game/UICharacter.cs`, zastępuje dawny `DrawCharacter`): trzy kolumny – atrybuty i walka (celność wręcz/dystans, unik, blok, kryt. w %, modyfikatory obrażeń w zwarciu i dystansowych, obrażenia broni, moc zaklęć, szybkość), umiejętności, pancerz wg typu obrażeń, wszystkie odporności (cięte, kłute, obuchowe, żywioły, trucizna, kwas, śmierć, ogłuszenie, umysł), stan postaci, wiara, Piętno, reputacja. Każdy wiersz ma dymek z rozbiciem na składniki.
- **Pancerz wg typu obrażeń:** `ArmorStats.vs` (cut/pierce/blunt), `Stats.ArmorVs/ArmorReduction`; skuteczność materiałów w `gen_items.py` (`ARMOR_VS`). Domyślnie (istoty, talenty) 100% / 80% / 70% – jak dotąd. 1 pkt pancerza = 0,5 obrażeń mniej na trafienie.
- **Siła Woli:** 5% za punkt powyżej 5 (maks. 40%) szansy na oparcie się strachowi, dezorientacji, halucynacjom i uśpieniu (`Game.MindResist`).
- **Rasy:** elf zamiast widzenia w ciemności ma „Przenikliwe spojrzenie” (+1 pole widzenia, +4% trafień krytycznych, +5 Strzelectwa); półelf zamiast widzenia w ciemności – Piętno narasta o 10% wolniej („unika skrajności”). Opisy cech ras podają konkretne liczby.
- **Czytelność:** dymki atrybutów i umiejętności (`GameDB.AttributeTips/SkillTips`), opis zdolności generowany z danych (cel, obrażenia z twoją mocą, leczenie, nakładane stany z ich działaniem, koszty, Piętno), przedmioty: typ obrażeń broni i skuteczność pancerza wobec każdego typu, podpisy w ekwipunku; w lewym górnym rogu paski Sytości i Zmęczenia oraz dymki pasków.

## Zmiany 12.11.2026, część 4 (ta sama gałąź)
- **Pancerz 1:1:** `Stats.ArmorPerPoint = 1` – punkt pancerza zatrzymuje 1 obrażenie (×skuteczność materiału). Żeby nie podwoić siły pancerzy, wartości w danych zmniejszono o połowę (przedmioty, potwory, statusy, talenty). Jakość wyrobu (★) dodaje pancerz i obrażenia broni.
- **Kowalstwo:** nowa umiejętność (`smithing`) – jakość w kuźni zależy od Kowalstwa i Siły, kowal uczy podstaw; krasnoludy mają premię.
- **Nazwy:** Piorun → Elektryczność, korony → talory (`Game.Money` odmienia: 1 talor, 2–4 talory, 5+ talorów).
- **Mapa (M):** panel z zakładkami „Mapa lokacji” (`Game/UIMap.cs`, tekstura z kolorów kafli, dachy, podpisy `Level.labels`, usługi, zejścia, klik = marsz) i „Mapa świata”; M/Esc/PPM zamyka.
- **Osady:** `MapGen` – budynki frontem do dróg (drzwi od ulicy, ścieżka), boczne uliczki, wystrój wokół domów (szyldy `objects/sign_*`, beczki, drewno, wozy, koryta, ogródki, kwiaty, latarnie `lamp_post` ze światłem), miasta w kwartałach (dolny rząd domów drzwiami na południe, górny – na północ, podwórka), rynek ze straganami, zamek z dziedzińcem, nazwy karczm („Pod Złotym Kuflem”) i świątyń. Dachy: `Core/Roofs.cs` (`RoofDef`, `RoofPainter`), w Unity `WorldView.BuildRoofs` – dach chowa się po wejściu, prześwituje, gdy gracz stoi za budynkiem, zakrywa wnętrze (mgła liczona dla dachu), komin dymi nad paleniskiem. (Od części 5 bez wycięć – dach przy bocznej/tylnej ścianie prześwituje.) Droga w osadzie musi różnić się od podłoża (`roadTile`) – w górach forty nie miały budynków.
- **Menu PPM** (`Game/UIContext.cs`): na postaci, obiektach, terenie, pasku i w ekwipunku; akcje z dojściem (`ApproachThen`, zasięg rozmowy 2 pola).
- **NPC:** klik = rozmowa z 2 pól z linią wzroku (`Game.CanTalkTo`, `SetAutoPathNear`), wejście na przechodnia zamienia miejscami (sprzedawcy i kapłani stoją na posterunku), atak – Shift lub PPM.
- **Ekwipunek:** siatka, filtry wg rodzaju, sortowanie, wyszukiwarka, panel szczegółów, dwuklik, PPM; drugi dymek z założonym przedmiotem do porównania (`ItemHover`).
- **Zapisy bez limitu** (`Game/UISaves.cs`), **pomoc** z klawiszami jak na klawiaturze (Sterowanie / Mysz / Zasady), **dziennik wiadomości** rozwijany (L) z filtrami.
- **Podróże:** prowiant z każdego zwykłego jedzenia (`Game.ProvisionDays`, `EatProvisions`; dzień = 50 pkt sytości), warianty trasy (`PlanTravel(…, variant)`: fast/land/safe; wzdłuż rzeki pieszo/konno jak ścieżką), środek transportu zapisany na każdym odcinku (`state.travelLegModes`), opis skutków zdarzeń (`DescribeEffects`), podróż stoi, gdy otwarte jest okno (handel z kupcem w drodze działa), świat 20% mniejszy (`kmPerPixel` 0,4).
- **Inne:** cofanie punktów atrybutów do zamknięcia panelu; Sytość i Wypoczęcie (=100−zmęczenie) – oba „im więcej, tym lepiej”; rezygnacja z kontraktów i filtr zakończonych; Jad scalony z Zatruciem (moc ×2; Napar z Szarzycy −2 mocy, Odtrutka usuwa; `UseEffect.weaken`); zapieczętowany zwój i fragment grimuaru otwierają wybór zaklęcia (wcześniej „Czytaj” nic nie robiło); konie z maściami i cechami, sprzedaż i zmiana imienia; panel Rzemiosło (O) z wymaganiami; pułapki rosną z głębokością i poziomem; w lochach ~4× mniej roślin; uciekający wrogowie uciekają raz, wolniej i bronią się w narożniku; dymki terenu usunięte (są w PPM → Obejrzyj).
- **Dźwięk:** `Tools/audiogen` (synteza: struny Karplusa-Stronga addytywnie, flet, smyczki, dzwony, bębny, pogłos splotem; pętle bez przeskoku), `Game/AudioManager.cs` (przenikanie muzyki i teł, pula efektów), `Game/UIAudio.cs` (wybór muzyki: menu, wieś, miasto, dzicz, podziemia, walka z podtrzymaniem 6 s, podróż, Wymiar Umarłych; tła wg biomu i pory doby), efekty z `WorldView.ConsumeFx`, drzwi, skrzynie, monety, łupy, komunikaty. Suwaki w Opcjach (PlayerPrefs `arth_vol_*`).

## Zmiany 12.11.2026, część 5 (ta sama gałąź)
- **Dachy:** bez wycięć na drzwi z tyłu/boku – dach przy bocznej lub tylnej ścianie (do 2 pól) staje się półprzezroczysty (30%), wejście do środka chowa go całkiem; przed fasadą zostaje (`WorldView.UpdateRoofTargets`).
- **Handel:** lista „Sprzedaj” pokazuje domyślnie tylko to, co kupiec skupuje (przełącznik „Pokaż wszystkie”); okno ilości przy kupnie i sprzedaży wielu sztuk (suwak, −/+, 1 / Połowa / Wszystko, suma, Esc anuluje).
- **Panel postaci:** cechy, stany, blizny i efekty jako same nazwy (chipy) z podpowiedzią: opis + skutki mechaniczne; wiersze „Regeneracja zdrowia” i „Odnowa energii” na godzinę; podpowiedzi dla paska Wiary (czas błogosławieństwa, odległość światła w Ostatniej Podróży, cienie), Herezji (progi 30/40/50), Piętna Kainera i Zgonów.
- **Podpowiedzi mechaniki:** ołtarz (modlitwa/ofiary: wiara, błogosławieństwo z czasem i efektem, Piętno żywiołu, miejsce powrotu; inny bóg – tylko ulga w Piętnie), odpoczynek (czekanie z tempem regeneracji, sen: wypoczęcie, zdrowie, Piętno, łóżko ×2), wyszarzone „Wytwórz” (brak stanowiska, brakujące składniki, trudność vs. umiejętność + 2×Percepcja + 10, szansa porażki w alchemii).
- **Odmiana imion bogów:** `GameDB.GodGen/GodDat` („Ołtarz Pansusa”, „Świątynia Vinriego”, „oddajesz cześć Tigarusowi”), w danych `{npcgod_gen}`.
- **Mapa świata pod M** ma wbudowany planer (`DrawTravelPlanner`, wspólny z panelem mapy świata): klik w miejsce → sposób po lądzie, warianty trasy, odcinki, prowiant i „Wyrusz w drogę” prosto z lokacji (`BeginPlannedTravel` wychodzi na trakt i rusza; `TravelBlocker` mówi, czemu nie można). Trasa rysowana na mapie (ląd – złota, woda – niebieska).
- **Marsz po kliknięciu** nie staje na mieszkańcu: przechodzień ustępuje, a kupca/kapłana na drodze postać obchodzi (nowa ścieżka) albo chwilę czeka (`StepAutoPath`, `CanSwapWith`).
- **Skradanie** uczy tylko przy realnym ryzyku: nieświadomy wróg do 8 pól z linią wzroku (limit 12 „lekcji” na wroga, `MonsterActor.stealthPractice`), cios z ukrycia, wytrychy. Chodzenie po mieście nic nie daje.
- **Interfejs:** zaznaczony przycisk nie powiększa napisu (`UIStyle.Sel` – wariant o tym samym rozmiarze), napisy na paskach z obrysem (czytelne na jasnym tle, ciemniejszy pasek PD), ekwipunek – sloty jeden pod drugim z pełną nazwą, zakładki zawijane wg szerokości napisów (`FlowRects`), ochrona w osobnych wierszach; pasek szybkiego dostępu mieści się między dziennikiem a przyciskami menu na wąskich ekranach.
- **Audyt napisów** `Tools/Tests/UiAudit` – rysuje wszystkie panele na funkcjonalnym stubie UnityEngine (`make_stub.py` generuje go z kompilacyjnego), mierzy tekst metryką Arial (`metrics.py` → `metrics.txt`) i zgłasza napisy za szerokie, za wysokie, przycięte przez przewijany obszar i nachodzące na siebie (z miejscem w kodzie).

## Weryfikacja
- CoreTest: wszystkie testy przechodzą (116 poziomów, wszystkie kombinacje postaci, zapis i odczyt, podróże, Ostatnia Podróż, cały główny wątek, przechodzenie przez drzwi, podstawienia we wszystkich dialogach dla obu płci, kwestie w przelocie).
- Fuzz: 216 tys. losowych akcji (40 postaci × 18 lokacji) bez żadnego wyjątku.
- Warstwa Unity kompiluje się bez błędów na zaślepkach API (netstandard2.1, C# 9). Nowa oprawa (światło, przejścia, autotile) sprawdzona na podglądach z `Tools/Tests/Preview`; w prawdziwym edytorze Unity – do sprawdzenia przez Maćka.
- 960 wymaganych grafik, brak żadnej (`Tools/artgen/verify_sprites.py`). Po części 2: CoreTest OK, Fuzz 27 tys. akcji bez wyjątku, kompilacja warstwy Unity OK, spójność danych (łupy, zdolności, sklepy, spotkania, miejsca występowania) sprawdzona skryptem.
- Po części 5: CoreTest OK (+ testy: skradanie bez wrogów nie uczy, przy nieświadomym wrogu uczy; marsz z kupcem na drodze 8/8; odmiana imion bogów), Fuzz 27 tys. akcji bez wyjątku, kompilacja warstwy Unity OK, UiAudit: 0 przyciętych i nachodzących napisów w ~40 widokach przy 1920×1080, 1280×1024, 1366×768 i 1024×768.
- Po części 4: CoreTest OK (w tym trzy warianty tras: wariant lądowy bez łodzi i statków), Fuzz 27 tys. akcji bez wyjątku, kompilacja warstwy Unity OK, 978 wymaganych grafik bez braków; wszystkie 31 osad wygenerowane w podglądzie – każda ma budynki usług z cech lokacji, dachy i podpisy (forty w górach poprawione).

## Możliwe następne kroki
Odsłuch i dopracowanie muzyki w Unity (ewentualnie nagrania zamiast syntezy); ręcznie rysowane grafiki w miejsce proceduralnych; Nowy Kontynent; więcej zadań; balans po testach w Unity; przejścia między typami podłoża.
