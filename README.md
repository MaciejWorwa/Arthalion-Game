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
- **Różowe lub niewidoczne obiekty:** użyj menu **Arthalion → Zaimportuj ponownie grafiki**.
- **Brak gry po Play:** sprawdź Console, czy w scenie nie ma obiektu `ArthalionDisableAutoBoot` (ten obiekt wyłącza automatyczny start gry).
- **Rozmyta grafika:** to samo co wyżej – ponowny import grafik.
- Sterowanie działa przy obu systemach wejścia Unity (starym i nowym Input System), bo gra korzysta z IMGUI.

---

## 2. Sterowanie

| Akcja | Klawisze |
|---|---|
| Ruch | WASD, strzałki, klawiatura numeryczna; skosy: Q, Z, Home, PgUp, End, PgDn lub 7/9/1/3 na klawiaturze numerycznej; kliknięcie pola – marsz |
| Atak | wejście na wroga lub kliknięcie go; **Shift + kierunek** – atak na każdego (napaść na mieszkańców to przestępstwo) |
| Strzał | z łukiem/kuszą kliknij wroga lub **F** i wskaż cel; **Tab** – najbliższy wróg |
| Zdolności, przedmioty | **1–0** (pasek na dole; przypisujesz w ekwipunku i oknie zdolności) |
| Interakcja | **E** / Enter – rozmowa, drzwi, skrzynie, rośliny, ołtarze, schody, tablica ogłoszeń |
| Podnieś | **G** |
| Skradanie | **X** |
| Odpoczynek / sen | **R** |
| Czekaj turę | Spacja / 5 na klawiaturze numerycznej |
| Panele | **I** ekwipunek, **C** postać, **K** zdolności i talenty, **J** dziennik, **B** bestiariusz, **H** pomoc, **Esc** menu |
| Zapis | **F5** szybki zapis, **F9** szybki odczyt (autozapis przy każdej zmianie lokacji) |
| Przybliżenie | kółko myszy, +/− |
| Mapa świata | wyjście krawędzią mapy lub bramą (**M** przy krawędzi); kliknij cel, wybierz sposób podróży; przeciąganie myszą przesuwa mapę; Spacja – centrowanie; **E** – wejście do miejsca |

---

## 3. Mechaniki

- **Tworzenie postaci:** 6 ras (człowiek, elf, półelf, krasnolud, gnom, drimhar-olbrzym), 7 profesji (najemnik, łowca, kapłan, dziki mag, alchemik, przemytnik, wędrowiec), ojczyzna (Ligort, Galithia, Antryian, Mardania), bóg-patron, 6 atrybutów, kolory skóry i włosów, tryb hardcore.
- **Rozwój:** 8 umiejętności rozwijanych przez używanie, poziomy z punktami atrybutów i talentów, zaklęcia z ksiąg, świątyń i fragmentów lanarskich grimuarów.
- **Walka turowa na siatce:** energia i szybkość, broń o różnym zasięgu, odporności na żywioły, statusy (krwawienie, trucizna, podpalenie, zamrożenie…), skradanie i ciosy w plecy.
- **Magia żywiołów i Piętno:** każde zaklęcie zostawia Piętno żywiołu. Przy 40 i 70 punktach pojawiają się skutki uboczne, a przy 100 trwała blizna (przemiana ciała). Piętno słabnie z czasem, snem i modlitwą.
- **Herezja:** czarowanie bez kapłańskiego Znamienia przy świadkach ściąga inkwizycję. Kapłan legalnie włada tylko żywiołem swojego boga, a dziki mag wieloma żywiołami, ale nielegalnie.
- **Kalendarz bogów:** 5 pór roku (Vinri, Tigarus, Pansus, Buaan, Orillan) wzmacnia żywioł danego boga i zmienia podróże oraz ceny. Fazy księżyca: przy pełni pojawiają się topielice, a magia powietrza jest silniejsza.
- **Ostatnia Podróż:** po śmierci biegniesz przez Wymiar Umarłych do światła swojego boga, uciekając przed cieniami Kainera. Złapanie oznacza Piętno Kainera, a trzecie kończy grę. W trybie hardcore śmierć jest ostateczna.
- **Mapa świata:** 81 miejsc i sieć tras: drogi, ścieżki, bezdroża, przełęcze, rzeki i morze. Podróż pieszo, konno lub wozem, a po wodzie łodzią lub statkiem. Liczą się dni, koszt, prowiant i pasza dla konia. W drodze trafiają się zdarzenia, spotkania i bitwy. Pora roku zmienia warunki (roztopy, zamknięte przełęcze, sztormy).
- **Lokacje:** miasta, wsie, porty, forty, obozy, ruiny, lasy, góry, bagna i pustynie są generowane deterministycznie z danych, a zmiany są zapamiętywane. Do tego wielopoziomowe lochy, krypty, kopalnie i ruiny lanarskie z bossami.
- **Alchemia, kuźnia, kuchnia:** receptury z wiki oraz eksperymenty, w których nieznane połączenia odkrywa się metodą prób.
- **Handel i kontrakty:** ceny zależą od reputacji, pory roku i świąt. Tablice ogłoszeń oferują zlecenia: polowanie, zbieranie i dostawy.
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

**Grafika:** plik `Sprites/actors/bagienny_upior.png` (32×32 px, większe dozwolone – dół obrazka stoi na polu). Jeśli grafiki brak, gra rysuje kolorowy zastępnik, więc nic się nie psuje.

### Nazewnictwo grafik
- `tiles/<id kafla>[_1.._3].png` – podłoże 32×32, wysokie obiekty (drzewa, ściany) 32×48 i więcej
- `objects/<sprite>.png`, opcjonalnie `_open` / `_used`
- `actors/<id potwora>.png`, `actors/npc_<rasa>_<rola>.png`, `actors/pc_<rasa>_<profesja>_<m|f>.png`. Postać gracza musi używać pierwszego koloru skóry i włosów rasy oraz ich odcieni ×0,78, bo silnik je przemalowuje.
- `items/<id>.png`, `icons/ab_<id zdolności>.png`, `fx/<pocisk>.png`, `ui/…`, `world/node_<rodzaj>.png`, `world/WorldMap.jpg`

### Skrypty w dialogach i zadaniach
Opcje dialogu mają pola `cond` (warunki) i `act` (akcje). Kilka wpisów oddziela się średnikiem `;`, a `!` neguje warunek.

- **Warunki:** `flag:x`, `var:x>=3`, `quest:id` lub `quest:id=etap` (zadanie w toku), `questdone:id`, `queststarted:id`, `item:id` lub `item:id>=3`, `race:elf`, `prof:priest`, `god:vinri`, `nogod`, `licence:fire`, `nolicence`, `npclicence`, `home:ligort`, `rep:ligort>=5`, `season:tigarus`, `night`, `day`, `fullmoon`, `chance:0.3`, `loc:id`, `ability:id`, `recipe:id`, `horse`, `hardcore`, `contract`, `wanted`, `killed:potwór`, `dead:npc`, `marks>=1`, `gold>=100`, `level>=5`, `faith>=20`, `heresy<30`, `day>=40`; atrybuty (`sila`, `zrecznosc`, `kondycja`, `percepcja`, `wola`, `oglada`) i umiejętności (`melee`, `ranged`, `magic`, `herbalism`, `alchemy`, `survival`, `trade`, `stealth`) bez przedrostka, np. `sila>=6`
- **Akcje:** `flag:x`, `unflag:x`, `var:x=3` / `var:x+=1` / `var:x-=1`, `give:item[:ile]`, `take:item[:ile]`, `gold:50` / `gold:-50`, `xp:100`, `quest:id`, `stage:id:etap`, `complete:id`, `fail:id`, `rep:ligort:5`, `faith:5`, `heresy:10`, `shop[:id]`, `inn[:cena]`, `train`, `alchemy`, `contracts`, `initiate` / `initiate:@npc`, `setgod:@npc`, `licence:żywioł`, `heal[:ile]`, `cure`, `teach:zdolność`, `recipe:id`, `msg:tekst`, `lore:tekst`, `journal:tekst`, `payfine`, `despawn:potwór`, `provoke:potwór`, `dialogue:id`, `spawn:potwór[:ile]`, `discover:lokacja`, `horse[:cena]`, `bless`, `teleport:lokacja[:wejście]`, `end`, `endgame:zakończenie`, `sethome`, `kill_npc`, `hostile`, `leave`, `strain:żywioł:ile`, `attr:sila:1`, `skill:nazwa:ile`, `time:minuty`, `dungeon:głębokość`, `screen:nazwa`
- **Wstawki w tekstach:** `{name}`, `{race}`, `{npc}`, `{loc}`, `{god}`, `{season}`, `{date}`, `{rumor}`, `{greeting}`, `{currency}`, `{locdesc}`

### Generatory (opcjonalne)
- `Tools/datagen/build_all.sh` odtwarza wszystkie pliki JSON ze źródeł w Pythonie. **Uwaga:** nadpisuje JSON, więc jeśli edytujesz dane ręcznie, wprowadzaj zmiany tam albo nie uruchamiaj generatora.
- `Tools/artgen/build_all.py` (wymaga `pip install pillow numpy`) odtwarza grafikę proceduralną. Tak samo nadpisuje PNG o tych samych nazwach, więc własne grafiki najlepiej trzymać pod innymi nazwami albo podmieniać je po generacji.

### Testy (opcjonalne, wymagają .NET 8 SDK)
- `Tools/Tests/CoreTest` – `dotnet run` uruchamia testy logiki gry bez Unity: generowanie wszystkich lokacji, tworzenie postaci, walkę, zapis i odczyt, podróże, Ostatnią Podróż oraz przejście głównego wątku.
- `Tools/Tests/UnityCompileCheck/UnityCheck` – `dotnet build` sprawdza, czy warstwa Unity się kompiluje (na zaślepkach API Unity).

### Zapisy gry
`%USERPROFILE%/AppData/LocalLow/<firma>/<projekt>/saves/*.json`, czyli `Application.persistentDataPath/saves`. Sloty: `auto`, `quick`, `slot1–3`.

---

## 5. Co dalej (pomysły)
- Dźwięk i muzyka (gra nie ma jeszcze audio).
- Ręcznie rysowana grafika: wystarczy podmienić PNG o tych samych nazwach.
- Nowy Kontynent jako rozszerzenie: nowe wpisy w `locations`/`routes` i fragment mapy.
- Więcej zadań pobocznych i dialogów (same pliki JSON, bez programowania).
