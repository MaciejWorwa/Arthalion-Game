# Arthalion RPG

**Turowe RPG dla jednego gracza w autorskim świecie fantasy.** Wędruj po Starym Kontynencie, rozwijaj postać przez działanie i podejmuj decyzje, które zapiszą się w twojej historii. Świat oglądasz z góry, w oprawie pixel art.

**[Pobierz grę na Windowsa, macOS lub Linuksa](https://github.com/MaciejWorwa/Arthalion-Game/releases)**

![Pixelartowa wioska z drewnianymi domami i polami, złożona z grafik gry](docs/makieta_wioski.png)

## List z Galithii

Od otwarcia Wrót Wymiarów umarli pustoszą pogranicze. W przydrożnej karczmie spotykasz rannego kuriera z Galithii. Wiezie list do jednego z władców Starego Kontynentu i potrzebuje kogoś, kto dokończy podróż. Od tej przesyłki zaczyna się historia Piątego Klucza.

## Co znajdziesz w grze

- **Bohater, którego kształtujesz w grze.** Wybierz rasę, pochodzenie, wygląd i ewentualnego boskiego patrona. Zacznij jako najemnik, tropiciel, kapłan, guślarz, alchemik, przemytnik lub kowal. Strzelanie, skradanie się i warzenie mikstur rozwijasz, korzystając z nich w praktyce.
- **Turowa walka na siatce.** Zadbaj o linię strzału, przygotuj zasadzkę i zejdź z pola, w które zaraz uderzy przeciwnik. Zużyty sprzęt możesz naprawić, a w kuźni ulepszyć go i wyryć na nim runy.
- **Magia, która zostawia Piętno.** Nadużywanie żywiołów osłabia postać i może zostawić trwałe ślady. Znamię kapłańskie pozwala legalnie władać żywiołem patrona. Publiczny czar bez odpowiedniego Znamienia może ściągnąć inkwizycję.
- **Wyprawy przez Stary Kontynent.** Planuj trasy piesze, konne, wozem lub statkiem. Spakuj prowiant na drogę i licz się z pogodą, zasadzkami oraz przełęczami zamykanymi na zimę.
- **Najazdy i pościgi.** Dołącz do obrony osady, gdy napastnicy pojawią się pod bramą. Za własne przestępstwa możesz zapłacić grzywną albo trafić do celi, a za najcięższe ruszą za tobą paladyni i łowcy nagród.
- **Towarzysze z dziczy.** Oswój zwierzę i dbaj o więź z nim. Pies wyczuwa pułapki, wilk wyje na wrogów, a błyskolot oświetla drogę w ciemności.
- **Trzy zakończenia głównego wątku.** Wykonuj zlecenia, zaglądaj do lanarskich ruin i szukaj własnych rozwiązań. Możesz upolować torfuny nękające bagniarzy albo znaleźć drogę omijającą ich żerowisko.

Po śmierci czeka cię **Ostatnia Podróż**. Spróbuj wymknąć się cieniom Kainera w Wymiarze Umarłych i wrócić do żywych. W trybie hardcore śmierć jest ostateczna.

[Tworzenie postaci](Screenshots/Tworzenie%20postaci%20v1.jpg) · [Animacje postaci](Screenshots/Animacje-chodzenia.gif) · [Bestie](docs/potwory.png) · [Ekwipunek](docs/przedmioty.png)

## Jak zagrać

Wejdź do sekcji [Releases](https://github.com/MaciejWorwa/Arthalion-Game/releases) i pobierz paczkę z listy **Assets**.

| System | Paczka | Uruchomienie |
| --- | --- | --- |
| Windows 64-bit | `Arthalion-Windows-x64.zip` | Rozpakuj cały folder i otwórz `Arthalion.exe`. |
| macOS (Apple silicon i Intel) | `Arthalion-macOS-universal.zip` | Rozpakuj archiwum i otwórz `Arthalion.app`. |
| Linux 64-bit | `Arthalion-Linux-x64.tar.gz` | Rozpakuj archiwum i uruchom `Arthalion.x86_64` z rozpakowanego folderu. |

Jeśli macOS zablokuje aplikację z powodu braku notaryzacji, po próbie uruchomienia sprawdź **Ustawienia systemowe → Prywatność i ochrona → Otwórz mimo to**.

Poruszasz się klawiszami **WASD** lub strzałkami. **H** otwiera pomoc, **M** mapę, a **J** dziennik. **F5** robi szybki zapis, a **F9** go wczytuje.

## Dla deweloperów

Dodaj folder repozytorium w Unity Hub, otwórz go w **Unity 6000.4.4f1**, wczytaj scenę [MainScene](Assets/MainScene.unity) i kliknij **Play**. [Notatki projektowe](docs/NOTATKI_PROJEKTOWE.md) opisują mechaniki, dane i strukturę kodu.

GitHub Actions buduje wszystkie trzy paczki po wysłaniu tagu wersji, np. `v1.0.0`. Gdy kompilacje i pakowanie się powiodą, workflow publikuje pliki razem w **Releases**. Istniejący tag możesz też wskazać w **Actions → Desktop release → Run workflow**.

Przy pierwszej konfiguracji dodaj w **Settings → Secrets and variables → Actions** sekrety wymagane do aktywacji Unity. Dla Unity Personal są to `UNITY_LICENSE`, `UNITY_EMAIL` i `UNITY_PASSWORD`. Dla licencji z numerem seryjnym użyj `UNITY_SERIAL` wraz z `UNITY_EMAIL` i `UNITY_PASSWORD`. [Instrukcja aktywacji GameCI](https://game.ci/docs/github/activation/)
