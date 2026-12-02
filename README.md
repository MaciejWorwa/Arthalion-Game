# Arthalion RPG

**Niektóre legendy zaczynają się od kogoś, kto znalazł się w niewłaściwym miejscu o niewłaściwej porze.**

Od czasu otwarcia Wrót Wymiarów umarli pustoszą pogranicze, a pradawne istoty budzą się do życia. W przydrożnej karczmie spotykasz rannego kuriera z Galithii, który powierza ci list do jednego z władców Starego Kontynentu. Z pozoru proste zlecenie prowadzi na trop Piątego Klucza i zaginionych Lanarów.

**Arthalion** to niezależne, jednoosobowe RPG po polsku, osadzone w autorskim świecie dark fantasy. Łączy taktyczną walkę turową, rozwój postaci przez praktykę i swobodną eksplorację z elementami przetrwania. Świat oglądasz z góry, w oprawie pixel art.

**[Pobierz najnowszą wersję na Windowsa, macOS lub Linuksa](https://github.com/MaciejWorwa/Arthalion-Game/releases/latest)**

![Drewniane domy, pola i mieszkańcy Przylesia w oprawie pixel art](docs/przylesie.png)

*Przylesie w podglądzie wygenerowanym z aktualnych zasobów gry.*

## Stwórz własną postać

Wybierz rasę, profesję, pochodzenie i wygląd. Możesz też obrać boskiego patrona. Zacznij jako najemnik, tropiciel, kapłan, guślarz, alchemik, przemytnik lub kowal. Strzelanie, skradanie i alchemię rozwijasz przez praktykę, a w trakcie podróży uczysz się nowych zdolności.

## Odkryj Stary Kontynent

Wędruj przez Ligort, Galithię, Ant-Ryian i Mardanię. Odwiedzaj miasta i wioski, szukaj przejść przez niebezpieczne mokradła lub zejdź do ruin dawnych cywilizacji. Historię świata poznasz z ksiąg, opowieści mieszkańców i śladów pozostawionych przez tych, którzy byli tu przed tobą.

Wybieraj własną drogę przez zadania. Na Hebanowych Moczarach możesz zapolować na torfuny albo znaleźć ścieżkę omijającą ich żerowisko. Główny wątek Piątego Klucza ma trzy zakończenia.

## Wykorzystaj teren w walce

Walcz turowo na siatce. Skradaj się, zastawiaj pułapki, szukaj czystej linii strzału i dobieraj uzbrojenie do przeciwnika. Poluj na niebezpieczne bestie, staw czoła nieumarłym albo omiń starcie, jeśli wolisz zachować siły na dalszą drogę. Napotkane stworzenia poznasz bliżej w bestiariuszu. W Amfiteatrze Kaldornu zmierzysz się z dziesięcioma coraz groźniejszymi przeciwnikami – od karczemnego rębajły po Mistrza Areny – a w czasie Festiwalu Łowieckiego staniesz do zawodów łuczniczych, turnieju rycerskiego i Próby Żywiołów.

## Magia ma swoją cenę

Korzystanie z żywiołów zostawia Piętno. Publiczne rzucenie czaru bez odpowiedniego Znamienia kapłańskiego może sprowadzić na ciebie inkwizycję. Składaj bogom ofiary, zyskuj błogosławieństwa lub sięgnij po zakazane moce.

## Przygotuj się do wyprawy

Zabierz prowiant, odpocznij i napraw ekwipunek. Rusz pieszo, konno, wozem lub statkiem. Pogoda i pory roku wpływają na podróż, a w kalendarzu sprawdzisz, kiedy zaczyna się zima i zamykają się górskie przełęcze. W kuźni wykujesz broń i wzmocnisz wyposażenie runami. Możesz też warzyć mikstury, gotować i odkrywać nowe receptury.

Oswajaj dzikie zwierzęta, wykonuj kontrakty, handluj lub kup własny dom. Pies wyczuje pułapki, a błyskolot rozświetli drogę. Za przestępstwa możesz zapłacić grzywnę, trafić do aresztu albo skończyć na liście gończym.

## Ostatnia Podróż

Po śmierci trafisz do Wymiaru Umarłych. Jeśli wymkniesz się cieniom Kainera, masz szansę wrócić do świata żywych. W trybie hardcore śmierć jest ostateczna.

## Arthalion w liczbach

- **4 królestwa** i **ponad 80 lokacji** do odkrycia.
- **6 grywalnych ras** i **7 profesji**.
- **Ponad 100 typów stworzeń**, w tym nieumarli, smoki i rzadkie bestie.
- **Ponad 500 przedmiotów** i **ponad 150 receptur**.
- **Kilkadziesiąt zadań** i dodatkowe kontrakty.

## Jak zagrać

W najnowszym wydaniu wybierz paczkę dla swojego systemu z listy **Assets**.

| System | Paczka | Uruchomienie |
| --- | --- | --- |
| Windows 64-bit | `Arthalion-Windows-x64.zip` | Rozpakuj archiwum i otwórz `Arthalion.exe`. |
| macOS (Apple silicon i Intel) | `Arthalion-macOS-universal.zip` | Rozpakuj archiwum i otwórz `Arthalion.app`. |
| Linux 64-bit | `Arthalion-Linux-x64.tar.gz` | Rozpakuj archiwum i uruchom `Arthalion.x86_64`. |

Jeśli macOS zablokuje aplikację przy pierwszym uruchomieniu, otwórz **Ustawienia systemowe → Prywatność i ochrona → Otwórz mimo to**.

Poruszasz się klawiszami **WASD** lub strzałkami. **H** otwiera pomoc, **M** mapę, a **J** dziennik. **F5** robi szybki zapis, a **F9** go wczytuje.

## Publikowanie nowej wersji

Dodaj `[RELEASE]` do wiadomości commita i wypchnij go na `main`.

```bash
git commit -m "[RELEASE] Aktualizacja gry"
git push origin main
```

Jeśli jeden push zawiera kilka oznaczonych commitów, workflow buduje ostatni z nich. Wydanie pojawia się po ukończeniu wszystkich trzech buildów, a poprzednie wydania desktopowe są wtedy usuwane z GitHub Releases. Możesz też uruchomić **Desktop release** ręcznie w zakładce **Actions** dla gałęzi `main`.

Przed pierwszym buildem skonfiguruj sekrety repozytorium w **Settings → Secrets and variables → Actions**. GameCI wymaga `UNITY_EMAIL` i `UNITY_PASSWORD` oraz `UNITY_LICENSE` (treść pliku `.ulf` dla Unity Personal) albo `UNITY_SERIAL` (numer seryjny płatnej licencji). [Instrukcja aktywacji Unity w GameCI](https://game.ci/docs/github/activation/)
