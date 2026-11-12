# Arthalion RPG – notatki projektowe (stan na 12.11.2026)

## Repozytorium
- GitHub: `MaciejWorwa/Arthalion-Game` (prywatne). Kopia lokalna u Maćka: `C:\Users\Maciej Worwa\Documents\GitHub\Arthalion-Game`.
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

## Weryfikacja
- CoreTest: wszystkie testy przechodzą (116 poziomów, wszystkie kombinacje postaci, zapis i odczyt, podróże, Ostatnia Podróż, cały główny wątek, przechodzenie przez drzwi, podstawienia we wszystkich dialogach dla obu płci, kwestie w przelocie).
- Fuzz: 216 tys. losowych akcji (40 postaci × 18 lokacji) bez żadnego wyjątku.
- Warstwa Unity kompiluje się bez błędów na zaślepkach API (netstandard2.1, C# 9). Nowa oprawa (światło, przejścia, autotile) sprawdzona na podglądach z `Tools/Tests/Preview`; w prawdziwym edytorze Unity – do sprawdzenia przez Maćka.
- 916 wymaganych grafik, brak żadnej (`Tools/artgen/verify_sprites.py`).

## Możliwe następne kroki
Dźwięk i muzyka; ręcznie rysowane grafiki w miejsce proceduralnych; Nowy Kontynent; więcej zadań; balans po testach w Unity; przejścia między typami podłoża.
