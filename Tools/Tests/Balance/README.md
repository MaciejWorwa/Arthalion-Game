# Arthalion · laboratorium balansu

[Raport z wykresami](Raport.html) · [Mapa mechanik i źródeł](Mechaniki.md) · [Wyniki 11 serii](results/summary.csv) · [Porównania wariantów](results/contrasts.csv)

Raport dla rewizji `6c0cc33691e3a08e5eab9cf28f0f9dad33f87e94` otwiera się lokalnie w przeglądarce. Wykresy i 3772 wiersze do filtrowania są częścią HTML. Do filtrowania potrzebny jest JavaScript. Odsyłacze do plików działają po zachowaniu układu tego katalogu.

## Sprawdzenie bieżącej drabinki areny

Wyniki walidacji są w [arena-rebalance.csv](results/arena-rebalance.csv). Z katalogu głównego repozytorium uruchom poniższe polecenia.

```powershell
$arenaLevels = (1..30) -join ','
dotnet run -c Release --project Tools/Tests/Balance -- arena-balance 52 $arenaLevels live 885000000 > arena-check.csv
dotnet run -c Release --project Tools/Tests/Balance -- arena-balance 150 '11,22,30' live 950000000 > arena-check-repeat.csv
```

W zestawieniu opublikowano wyniki drugiego przebiegu dla poziomów 11, 22 i 30 oraz pierwszego dla pozostałych. Na każdą walkę składają się próby siedmiu profesji z dwoma profilami cech każda. Postacie do poziomu 4 używają sprzętu startowego, na poziomach 5–24 zestawu profesji, a od poziomu 25 zestawu +3 z runami. Tryb `live` korzysta z parametrów gry. Tryby `sweep` i `refine` dodatkowo zmieniają statystyki w pamięci na potrzeby kalibracji. Wszystkie wypisują osobny CSV i zachowują archiwalne wyniki.

## Odtworzenie badania

Do odtworzenia archiwalnych liczb użyj wskazanej rewizji źródeł i danych.

Potrzebne są .NET SDK 8 i Python 3.10 lub nowszy z biblioteką standardową. Uruchom w katalogu głównym repozytorium. Polecenia od `economy` wzwyż nadpisują odpowiednie wyniki w tym katalogu. Zachowaj kopię wcześniejszych wyników przed porównaniem różnych wersji.

```powershell
Set-Location Tools/Tests/Balance
dotnet run -c Release -- test
dotnet run -c Release -- economy
dotnet run -c Release -- run
python verify.py
python report.py
```

- [Balance.csproj](Balance.csproj) kompiluje rdzeń gry bez Unity. [Program.cs](Program.cs) ładuje 27 zestawów danych, sprawdza poprawność bazy i tworzy osobny obiekt bazy dla wariantu arkebuza. Symulator czyta źródła z tego repozytorium, nie wczytuje ani nie zapisuje stanu gracza.
- `test` wykonuje po dwie próby dla każdego scenariusza do `obj/test`, odtwarza pierwszą ponownie i sprawdza zgodność. `economy` uruchamia [testy gospodarki, krzywe poziomów i próby pojedynczych akcji](Economy.cs). `run` wykonuje pełną serię, najwyżej na sześciu wątkach. Wyniki testów kontrolnych i 8000 prób pojedynczych akcji są wyłączone z liczby walk.
- [verify.py](verify.py) sprawdza hasze wejść C# i JSON z [manifestu](results/inputs.sha256), kolejność i kompletność prób, sumy, wygrane oraz zgodność 7544 prób z `test`. Następnie tworzy zestawienia i indeksy. Uruchamiaj bez optymalizacji `-O`, bo testy używają `assert`. Hasze zależą od bajtów plików, także końców linii. Manifest pochodzi z ostatniego `run`.
- [report.py](report.py) buduje HTML z wyników i napisanej dla tej wersji interpretacji. Zabezpieczenie sprawdza liczbę walk i wygranych. Po zmianie reguł lub planu przeanalizuj nowe pliki CSV i zaktualizuj opis, porównania oraz zabezpieczenie przed publikacją. Samo odtworzenie wykresów nie aktualizuje wniosków.

### Powtórzenie jednej walki

```powershell
dotnet run -c Release -- trace 1851 0
```

Pierwszy argument to `cell` w [scenariuszach](results/cells.csv), drugi to `rep` od 0 do `n−1`. Ziarno walki wynosi `seed + rep`. Przykład odtwarza pierwszą walkę tropiciela poziomu 5 na dziesiątym stopniu areny, ziarno 106580000. Zapis komunikatów zaczyna się po przygotowaniu pola. Tryb działa bez uprzedniego pełnego przebiegu, korzysta z bieżącego planu.

## Plan i założenia

[Design.cs](Design.cs) tworzy 550 konfiguracji. Postać powstaje przez `NewGame` z ziarnem 1046. Poziomy wynikają z przyznania dokładnej ilości PD do awansu. Każdy profil dostaje po cztery punkty w dwóch cechach na starcie. Kolejne punkty trafiają do pierwszej aż do limitu, potem do drugiej. Pary to Siła i Zręczność, Zręczność i Kondycja, Kondycja i Siła oraz Wola i Zręczność. Wybór talentów przebiega według jawnej listy priorytetów. Kolumna `unspent` zawiera liczbę niewykorzystanych punktów.

Praktyka jest założeniem. Na każdy miniony poziom postać wywołuje `TrainSkill` odpowiednio 30 razy po 0,12 dla walki wręcz lub dystansowej, 9 razy po 0,4 dla magii lub 5 razy po 0,75 dla alchemii. Trudność to 10 + 5 × numer minionego poziomu. Pozostałe umiejętności zachowują wartości początkowe do czasu walki.

| Seria | Próby | Zakres |
|---|---:|---|
| field | 179 200 | 7 profesji, 4 profile, 4 starcia na poziom, 1 zestaw na poziomie 1, po 3 na 5, 10, 15, 20, 30 |
| arena | 56 000 | 10 stopni, 5 poziomów, 7 profesji, 2 profile |
| race | 12 600 | 6 ras, 7 profesji, poziom 1, 3 starcia |
| opening | 22 400 | 7 profesji, poziom 10, 4 starcia, dystans 1 lub 7, 4 warianty zachowania |
| weapon | 12 000 | Tropiciel 12, 2 profile, 5 rodzajów broni, 6 wrogów |
| forge | 16 800 | Najemnik 12, 2 profile, 7 stanów miecza, 6 wrogów |
| magic | 9 000 | Kapłan i guślarz 15, 5 żywiołów, 6 wrogów |
| tuning | 44 800 | Arena 20 i 30, stopnie 2, 6, 7, 9 i 10, 2 zestawy, 2 skalowania |
| road | 12 600 | 6 typów spotkań na drodze, 7 profesji, poziomy 1, 3 i 5 |
| patrol | 4 200 | 7 profesji, poziomy 1 i 3, 3–5 lub 2–3 wrogów z zachowaniem łucznika |
| ranged | 3 600 | Tropiciel 12, Zręczność, 6 wrogów, dwa warianty arkebuza |

W `tuning` wariant `soft` obniża poziom wrogów o 3 lub 9 przed wejściem na arenę przy zachowaniu wpisowego. W `ranged` wariant `lower` ustawia obrażenia 11–21 i przebicie 40%. Razem z mniejszym patrolem daje to 26 300 prób przy zmienionych regułach. Pozostałe 346 900 używają bieżących parametrów. Każda seria ma własne ziarna. Porównania wewnątrz serii współdzielą ziarna zgodnie z pętlami w planie. W [różnicach](results/contrasts.csv) kolumny `gained` i `lost` liczą odwrócone rozstrzygnięcia, a przedziały 95% uwzględniają powtórne użycie ziarna w danym bloku. Zależność od taktyki i doboru wrogów pozostaje poza przedziałem.

### Zestawy

`start` zachowuje wyposażenie profesji. `class` i `common` używają do poziomu 14 zestawu `chainmail iron_helm chain_leggings`, od 15 zestawu `red_steel_plate red_steel_helm red_steel_greaves`. Przy broni jednoręcznej dochodzi odpowiednio `iron_shield` albo `red_steel_shield`. `common` daje wszystkim `great_maul`. Wymiana na broń wymagającą amunicji dodaje 50 sztuk standardowego typu. Zestawy są przypisane na potrzeby porównania, bez wymogu sfinansowania zakupów.

| Profesja | Broń w class do 14 | Broń w class od 15 |
|---|---|---|
| Najemnik i alchemik | steel_sword | red_steel_sword |
| Tropiciel | longbow | steppe_bow |
| Kapłan i guślarz | temple_staff | lanar_staff |
| Kowal | warhammer | ancestors_hammer |
| Przemytnik | steel_dagger | red_steel_dagger |

`plus` dodaje +3 do wszystkich elementów, runy Żaru i Krwi na broń oraz Życia na każdą część obronną. Próby `weapon` i `forge` odbywają się bez tarczy. Parametry jakości, stanu, ulepszeń i run ustawia kod przygotowujący scenariusz. [Konfiguracje](results/builds.csv) podają statystyki przy pełnym zdrowiu przed walką.

### Przebieg walki

[Fight.cs](Fight.cs) odtwarza postać z osobnej kopii JSON i inicjuje nowy stan gry. Pole kontrolne ma 27 × 21 pól trawy, start gracza na (9, 10), neutralni przeciwnicy są prowokowani. Odległość mierzy się metryką Czebyszewa. Arenę tworzy generator gry, z odblokowanym wybranym stopniem i zapewnionym wpisowym. W spotkaniach drogowych gra generuje mapę dla pierwszego biomu z definicji, losuje przeciwników i stosuje wymagania składu. Pominięto podróż poprzedzającą spotkanie.

Bot wybiera najbliższy cel, korzysta z ustalonej kolejności zdolności, a następnie próbuje strzelić, podejść lub uderzyć. Zna pozycje wrogów, ale ataki na odległość wymagają widoczności. Wariant podstawowy pomija użycie zdolności i schodzenie z niebezpiecznych pól. Wariant czujny ustawia początkową świadomość wrogów. Wariant mikstur daje dwie mikstury leczenia używane przy najwyżej 45% PZ. Brak planowania długoterminowego, ucieczki, optymalizacji pod konkretnego bossa i kolejnej walki bez odpoczynku ogranicza przenoszenie wyników na kampanię.

## Pliki i jednostki

- [Surowe próby](results/trials.csv.gz) są plikiem CSV skompresowanym gzip, uporządkowanym po `cell,rep`. Wyniki `W`, `L`, `T` oznaczają wygraną, porażkę i limit 150 decyzji. Arena rozstrzyga wynik własnymi regułami.
- W [scenariuszach](results/cells.csv) klucz `build` wskazuje `id` w [konfiguracjach](results/builds.csv). Od `actions` w prawo wartości są **sumami**. Podziel je przez `n`, aby uzyskać średnie ze wszystkich prób, również porażek. Łączny odsetek zwycięstw to suma `wins` podzielona przez sumę `n`.
- `actions` liczy decyzje bota, `ticks` czas symulacji walki, `specials` użycia zdolności. `hp`, `energy` i `strain` dotyczą końca próby. `ammo` i `potions` mierzą zużycie, `wear` łączną utratę trwałości wyposażenia. `loot` wycenia rzeczy leżące na mapie na koniec walki. `xp` to końcowe saldo PD w ramach poziomu, bez późniejszego odbioru nagrody areny.
- [Cenniki](results/market.csv) i [receptury](results/recipes.csv) wykorzystują przemytnika w Atelbornie z pustym plecakiem bez talentu targowania. Dla profili `neutral/expert/renown` przyjęto kolejno Handel 0/100/100 przed premią człowieka, Ogładę 5/15/15, reputację Ligortu 10/10/40 i umiejętności wytwarzania 30/70/70 przy Sile i Percepcji 5. `resale` równe −1 oznacza odmowę skupu. `spread` porównuje zakup z najlepszym skupem spośród sklepów za talory, bez weryfikacji trasy lub dostępności.
- Dla każdej alternatywy receptury wybrano składnik o najniższej wartości bazowej. `netExpected` uwzględnia wartość bazową składników, ilość produktu, jakość, szansę sukcesu i zwrot fiolek również przy porażce. `netVsResale` porównuje wyrób ze sprzedażą składników najlepszym kupcom. `allInputsListed` sprawdza obecność w katalogach sklepów, bez gwarancji jednoczesnej dostawy. Sprawdź również `known` i `eligible`.
- [Trening](results/trade.csv) używa naturalnego stanu początkowego. [Odsprzedaż](results/resale.csv) korzysta z osobnego budżetu 300 talorów po treningu i awansie. [Zamówienie portowe](results/port.csv) wymaga ustawionego zamówienia i jednego pierścienia. Próby pomijają czas dojścia do kupca. Pozostałe pomiary obejmują [arenę](results/arena.csv), [poziomy](results/levels.csv), [ataki](results/probes.csv) i [rzuty](results/throw.txt).
- O pokryciu mechanik informują [indeks metod](results/methods.csv), [katalog danych](results/catalog.csv), [zestawienie modyfikatorów](results/modifiers.csv) oraz [mapa mechanik](Mechaniki.md). Obecność w indeksie nie przesądza o użyciu mechaniki przez bota.
