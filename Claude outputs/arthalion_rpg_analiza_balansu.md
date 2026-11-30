# Arthalion RPG – analiza balansu, mechaniki i grywalności

Stan gry: repozytorium z 30.11.2026 (notatki projektowe do części 73). Analiza nic w grze nie zmienia – to diagnoza i plan.

## Jak to sprawdziłem

- **Dane i kod.** Przeczytałem wszystkie pliki z `Data/*.json` potrzebne do balansu (istoty, przedmioty, zdolności, profesje, rasy, receptury, zadania, kontrakty, sklepy) i formuły z rdzenia: `Stats.cs` (statystyki pochodne), `GameCombat.cs` (trafienia, obrażenia, zaklęcia, Piętno), `Game.cs` (PD i nauka umiejętności), `GameEconomy.cs`, `GameContracts.cs`, `GameGear.cs`.
- **Symulator walk na prawdziwym rdzeniu.** Skompilowałem `Scripts/Core` w .NET 8 i napisałem bota, który rozgrywa starcia w drodze (`StartEncounterBattle`) prawdziwym kodem gry: AI wrogów, zdolności istot, pancerz, blok, krytyki, odporności. Bot używa zdolności postaci, strzela, rzuca czary i podchodzi do wroga. Nie pije mikstur, nie skrada się i nie wykorzystuje terenu, a wrogowie są zaalarmowani. 40 prób na komórkę. Wynik zapisuję jako **% wygranych / % zdrowia, które zostało po wygranej**.
- **Spis istot.** Generator map przeszedł wszystkie 121 poziomów lokacji (powierzchnia i podziemia). Policzyłem punkty pojawiania się istot według poziomu i ich PD.
- **Ograniczenia.** Bot gra słabiej niż dobry gracz, więc trudność wychodzi raczej zawyżona. Przemytnika i alchemika bot krzywdzi najbardziej, bo ich siła to skradanie się i fiolki (alchemika sprawdziłem też z bombami). Buildy to rozsądne „typowe” rozdanie punktów, nie optymalne.

## Najważniejsze wnioski

1. **Do ok. 10 poziomu gra jest spójna, później treść się kończy.** 97,7% istot w świecie (1384 z 1416 punktów pojawiania się) ma poziom 1–10. Powyżej 10 poziomu są tylko 32 istoty, głównie unikatowe bossy. Ostatnie zadanie poboczne ma poziom 15, a finał głównego wątku 18.
2. **Poziom 25 to post-game bez wyzwań.** Postać na 25 poziomie z dostępnym sprzętem wygrywa prawie każdą walkę (95–100%). Wyjątkiem jest mag, który nie skrzywdzi istoty odpornej na jego jedyny żywioł. Dojście do 25 poziomu wymaga 109 tys. PD, a wszystkie zadania dają razem 18 tys., więc trzeba wybić prawie cały świat.
3. **Magowie na starcie są wyraźnie za silni.** Kapłan i guślarz na 1 poziomie wygrywają 100% walk z niedźwiedziem, trollem leśnym i wargulem (istoty 5–7 poziomu). Najemnik wygrywa je w 5–50%. Powód: zaklęcia **zawsze trafiają** (w kodzie jest komentarz o unikach, ale nie ma ich implementacji), omijają pancerz, a Płomienny pocisk nie ma odnowienia.
4. **Walka dystansowa opłaca się aż za bardzo.** Od 5 poziomu tropiciel jest najsilniejszym archetypem fizycznym. Kusze i arkebuz bez przeładowania wypierają łuki, a Zręczność daje jednocześnie celność, unik, obrażenia dystansowe i umiejętności złodziejskie.
5. **Obrona skaluje się bez hamulca.** Pancerz to stała redukcja każdego trafienia, a każde ★ i każde ulepszenie dodaje +1 do *każdej* części. Kowal z kompletem ★★ +3 ma 39 pancerza, więc zwykłe ciosy smoka zadają mu po 1 punkcie (poza rzadkimi krytykami), a realne obrażenia zadają już tylko jego zdolności, np. zionięcie. Unik rośnie liniowo: zręczna postać ma na 25 poziomie 71 uniku, a wrogowie 75–91 celności, więc trafiają ją w ok. 15% przypadków.
6. **Po 8 poziomie nie ma nowych zdolności.** Wszystkie talenty profesji mają wymagany poziom 1–8 (wyjątek: Weteran, 15). Od 9 poziomu awans to +1 atrybut, +5 PZ i kolejny talent z puli, a talenty kończą się ok. 16–21 poziomu.
7. **Kontrakty nie przegrywają z łupem, ale przestają się liczyć.** Za zabicie istoty w kontrakcie płacą 2–4× więcej niż jej łup, więc tu proporcja jest dobra. Problem w tym, że nagrody nie rosną z poziomem postaci. Na 20 poziomie kontrakt daje ok. 1–2% PD potrzebnych do awansu, a złota nie ma już na co wydać.
8. **Pula przedmiotów sprzyja wojownikowi w ciężkiej zbroi.** Jest 35 broni do walki wręcz (9 legendarnych), 7 sztyletów i 6 kosturów. Mag ma 3 szaty, 2 nakrycia głowy i ani jednych spodni, a lekki pancerz poza Pancerzem ze żmijorośli kończy się na zwykłej i niepospolitej jakości.

---

## 1. Krzywa trudności na etapach gry

### Etap wczesny (1–5 poziom)

Bot na 1 poziomie, sprzęt startowy, 8 punktów atrybutów rozdanych pod profesję:

| Postać (poz. 1) | wilk | zbój | 3 wilki | 2 zbójów + łucznik | niedźwiedź (poz. 5) |
|---|---|---|---|---|---|
| Najemnik, człowiek | 100% / 88% | 100% / 80% | 100% / 70% | 43% / 17% | 50% / 38% |
| Kowal, krasnolud | 100% / 90% | 100% / 80% | 100% / 62% | 50% / 22% | 38% / 33% |
| Najemnik, Drimhar | 100% / 90% | 100% / 83% | 100% / 75% | 85% / 24% | 75% / 40% |
| Tropiciel, elf (łuk) | 100% / 100% | 100% / 99% | 100% / 96% | 100% / 80% | 80% / 65% |
| Przemytnik, półelf | 100% / 87% | 100% / 63% | 100% / 53% | 3% / 11% | 15% / 24% |
| Kapłan Tigarusa | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 94% | 100% / 99% |
| Guślarz (ogień) | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 94% | 100% / 100% |
| Alchemik, gnom (bez bomb) | 100% / 92% | 100% / 78% | 100% / 69% | 20% / 16% | 10% / 24% |
| Alchemik, gnom (z zestawem startowym) | 100% / 100% | 100% / 100% | 100% / 90% | 55% / 45% | 95% / 70% |

Ta sama postać z 1 poziomu kontra istoty 6–7 poziomu: najemnik wygrywa z wargulem w 5%, a z trollem leśnym w 10%. Kapłan i guślarz wygrywają z nimi w 100% przypadków i zostaje im 74–100% zdrowia.

Na 5 poziomie (+4 punkty, sprzęt startowy, dwa talenty) kontra zadania z poziomów 4–6:

| Postać (poz. 5) | niedźwiedź | 2 Murahinów | torfun | topielica | 2 kultystów Kainera | herszt + 2 zbójów | troll leśny |
|---|---|---|---|---|---|---|---|
| Najemnik | 93% / 60% | 95% / 43% | 100% / 63% | 90% / 41% | 45% / 21% | 58% / 37% | 85% / 37% |
| Kowal | 95% / 52% | 88% / 37% | 98% / 45% | 83% / 32% | 33% / 17% | 45% / 26% | 65% / 25% |
| Tropiciel, elf | 100% / 96% | 100% / 95% | 100% / 90% | 100% / 84% | 100% / 64% | 100% / 84% | 95% / 77% |
| Przemytnik | 90% / 56% | 93% / 30% | 95% / 44% | 78% / 38% | 28% / 19% | 60% / 30% | 83% / 40% |
| Kapłan Tigarusa | 100% / 100% | 100% / 99% | 100% / 99% | 100% / 91% | 100% / 80% | 100% / 99% | 100% / 100% |
| Alchemik (z bombami) | 85% / 77% | 100% / 76% | 95% / 90% | 100% / 85% | 90% / 47% | 68% / 69% | 78% / 80% |

**Ocena.** Dla wojowników wczesna gra jest wymagająca, ale uczciwa: grupy zbójów i kultyści to prawdziwe zagrożenia. Problemem jest rozjazd między profesjami. Mag i tropiciel przechodzą ten etap prawie bez strat, a przemytnik i alchemik bez fiolek mają dużo trudniej niż reszta.

### Etap środkowy (ok. 10 poziom)

Bot na 10 poziomie: +9 punktów, umiejętność główna 45, sprzęt średni (stal, kolczuga, +1), talenty do 8 poziomu:

| Postać (poz. 10) | 2 ghule | troll leśny | 2 Morgrasów | wywerna | wojownik Drimharów | herszt + 3 zbójów | lanarski strażnik |
|---|---|---|---|---|---|---|---|
| Najemnik 1H + tarcza | 100% / 84% | 100% / 86% | 100% / 90% | 85% / 40% | 100% / 42% | 100% / 94% | 90% / 42% |
| Najemnik 2H | 100% / 87% | 100% / 87% | 100% / 89% | 95% / 57% | 93% / 44% | 100% / 94% | 100% / 53% |
| Kowal (★, +2) | 100% / 88% | 100% / 96% | 100% / 95% | 100% / 69% | 100% / 64% | 100% / 96% | 100% / 80% |
| Tropiciel, elf (długi łuk) | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 96% | 100% / 100% | 100% / 100% | 100% / 63% |
| Tropiciel, człowiek (kusza) | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 94% | 100% / 94% | 100% / 100% | 100% / 70% |
| Przemytnik | 95% / 44% | 100% / 72% | 95% / 44% | 35% / 33% | 58% / 28% | 100% / 66% | 65% / 34% |
| Kapłan / guślarz | 100% / 99% | 100% / 100% | 100% / 99% | 100% / 94% | 100% / 61% | 100% / 99% | 100% / 93% |

**Ocena.** To najlepiej zbalansowany etap. Istoty 6–10 poziomu stanowią zagrożenie dla wojowników i przemytnika, a zadania z poziomów 6–10 (16 zadań pobocznych) pasują poziomem do istot, które w nich występują. Odstaje strzelec, który wygrywa wszystko i prawie nie traci zdrowia, oraz kowal, któremu ★ i +2 na czterech częściach (korpus, głowa, nogi, tarcza) dają 22 pancerza wobec 13 u najemnika.

Postać z 10 poziomu kontra bossy końcowe: dobrze wyposażony kowal wygrywa ze smokami w 20–47%, a tropiciel z kuszą w 100% pokonuje paladyna (poz. 14). Granica między „za wcześnie” a „w sam raz” przesuwa się więc o kilka poziomów zależnie od sprzętu.

### Koniec głównego wątku (ok. 18 poziom)

+17 punktów, umiejętność główna 70, Czerwona Stal i sprzęt rzadki +2 z jedną runą:

| Postać (poz. 18) | biały smok | zielony smok | czerwony smok | Licz-Wódz Morvath | Biała Pani | Kolos Lanarów | paladyn |
|---|---|---|---|---|---|---|---|
| Najemnik 1H | 100% / 74% | 98% / 58% | 100% / 56% | 68% / 29% | 100% / 44% | 100% / 78% | 100% / 66% |
| Drimhar (lanca) | 100% / 79% | 100% / 69% | 100% / 53% | 98% / 42% | 100% / 57% | 100% / 76% | 100% / 65% |
| Tropiciel, elf (łuk stepowy) | 100% / 64% | 100% / 69% | 80% / 41% | 100% / 71% | 100% / 82% | 100% / 79% | 100% / 95% |
| Tropiciel (ciężka kusza) | 100% / 70% | 100% / 78% | 100% / 51% | 100% / 83% | 100% / 90% | 100% / 85% | 100% / 100% |
| Przemytnik | 95% / 50% | 80% / 40% | 23% / 31% | 45% / 27% | 78% / 46% | 100% / 60% | 98% / 46% |
| Guślarz (ogień) | 98% / 47% | 88% / 48% | **0%** | 98% / 70% | 100% / 76% | 100% / 65% | 95% / 35% |

**Ocena.** Bossy końcowe są za słabe względem poziomu, na którym gracz do nich dochodzi. Większość postaci (bot bez mikstur) zabija smoki w 80–100% prób i zachowuje zwykle ponad połowę zdrowia. Jedyną prawdziwą przeszkodą jest Licz-Wódz dla walczących wręcz. Mag ognia nie ma odpowiedzi na czerwonego smoka (90% odporności), bo jego jedyny żywioł nie działa.

### Koniec gry (ok. 25 poziom)

+24 punkty, umiejętność główna 80. Sprzęt najlepszy dostępny bez Kowalstwa (+2, jedna runa), a dla kowala ★★ +3 i dwie runy:

| Postać (poz. 25) | Mamuci Jeździec | paladyn | Pożeracz Dusz | licz | 3 wojowników Drimharów | czerwony smok | Licz-Wódz |
|---|---|---|---|---|---|---|---|
| Najemnik 1H | 100% / 86% | 100% / 53% | 100% / 99% | 100% / 86% | 100% / 88% | 100% / 68% | 95% / 50% |
| Kowal ★★ +3 | 100% / 89% | 100% / 57% | 100% / 98% | 100% / 82% | 100% / 93% | 100% / 80% | 85% / 42% |
| Tropiciel, elf (Cierń Puszczy) | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 68% | 100% / 94% |
| Tropiciel (arkebuz) | 100% / 100% | 100% / 100% | 100% / 100% | 100% / 98% | 100% / 100% | 100% / 70% | 100% / 93% |
| Przemytnik | 100% / 93% | 98% / 56% | 100% / 98% | 100% / 87% | 100% / 93% | 100% / 64% | 100% / 59% |
| Kapłan / guślarz (ogień) | 100% / 94% | 63–78% / 24–28% | 100% / 100% | 100% / 99% | 100% / 98% | **0%** | 100% / 84% |

**Ocena.** Na 25 poziomie nie ma już wyzwania. Najsilniejsze zwykłe istoty mają 13 poziom, smoki 18–22, a bossy dają się przejść bez mikstur. Statystyki pokazują, skąd to się bierze: zręczny strzelec ma 71 uniku i 172 celności, czyli zawsze trafia i rzadko obrywa, a kowal ma 39 pancerza.

---

## 2. Zadania – czy trudność pasuje do etapu?

| Poziom zadania | Zadania poboczne | Uwagi |
|---|---|---|
| 1–5 | 14 | Dużo treści, różnorodne (dostawy, zioła, pierwsze potwory). |
| 6–10 | 16 | Najgęstszy i najlepiej dopasowany etap, w tym Równi, Kurrak, Krwawa żyła i Cena głowy. |
| 11–15 | 3 | Las Ostatniej Pieśni (11), Gniazdo Wielkiego Sępa (11), Ostatni Prochmistrz (15). |
| 16–30 | 0 | Tylko etap główny „Wrota” (18) i opcjonalne smoki. |

- Etapy głównego wątku mają poziomy 1 → 9 (gwiezdna mapa) → 15 (Skrzydlata Twierdza) → 18 (Wrota, Licz-Wódz 20).
- Wszystkie zadania dają razem **18 180 PD**, co wystarcza na ok. 12 poziom. Jednorazowe wybicie wszystkich istot daje ok. **94 600 PD**. Próg 25 poziomu to **109 332 PD łącznie** (sam awans z 25 na 26 kosztuje 11 746 PD).
- Poziom istot w zadaniach zgadza się z poziomem zadania (zwykle o 1–2 wyżej), więc zadania są dobrze ustawione dla wojownika. Mag i strzelec przechodzą je jednak z dużym zapasem (rozdział 1), dlatego ten sam poziom zadania wypada bardzo różnie zależnie od profesji.
- **Luka 11–25:** brakuje treści, która by te poziomy wypełniła. Zostają kontrakty z niskimi celami, powtarzalne istoty 1–10 poziomu i kilka bossów, przez co rozgrywka po zakończeniu wątku głównego się spłaszcza.

## 3. Kontrakty kontra łup

Średni łup ze zwykłej istoty (sprzedaż za ok. 35% wartości i złoto) w porównaniu z nagrodą za tę samą istotę w kontrakcie na polowanie w okolicy (`6 + 5 × poziom` za sztukę):

| Poziom istoty | Łup + złoto / zabicie | Kontrakt / zabicie | Kontrakt ÷ łup | PD za zabicie | PD premii z kontraktu |
|---|---|---|---|---|---|
| 2 | ~5 | 16 | 3,0× | ~17 | 44 |
| 4 | ~6 | 26 | 4,5× | ~37 | 68 |
| 6 | ~10 | 36 | 3,5× | ~72 | 92 |
| 8 | ~23 | 46 | 2,0× | ~120 | 116 |
| 10 | ~30 | 56 | 1,9× | ~192 | 140 |
| 12–13 | 80–145 | 66–71 | 0,5–0,9× | 260–320 | 164–176 |

**Odpowiedź na pytanie.** Na losowym łupie nie da się zarobić więcej niż na kontraktach, bo po części 67 łup jest skromny. Do 10 poziomu kontrakt płaci 2–4× więcej niż łup z tej samej istoty, a łup i tak zostaje u gracza. Kontrakty tracą sens z innych powodów:

- Nagroda zależy od poziomu istoty, a nie postaci. Najwyższy cel ma ok. 13 poziom, więc kontrakt nigdy nie przekroczy ok. 140 talarów.
- Szablony ręczne (wilki, zbóje, pająki) mają `minLevel` najwyżej 4 i stałe PD 40–90. Na 20 poziomie (8311 PD na awans) to ok. 0,5–1% awansu.
- Na późnym etapie złoto pochodzi głównie ze smoków (~1000 za każdego), licza, bossów i zadań (razem 4565 talarów), a pod koniec gry brakuje na nie wydatków (rozdział 4).
- Odstaje Złodziej Myśli (poz. 7): łup ~84 talary na zabicie przy niewielkim zagrożeniu, więc nadaje się do farmienia.

## 4. Ekonomia i rzemiosło

### Kuźnia

- Receptury mają trudność **0–55** (najtrudniejsza: Zbroja z Czerwonej Stali), a Kowalstwo sięga 100. Jakość ★ wymaga 45, ★★ 70, ulepszenie +3 – 65. Powyżej ok. 70 Kowalstwo daje już tylko szansę na runę.
- Kowal szybko dochodzi do szczytu. Krasnolud zaczyna z 40, Mistrz kuźni daje +10, a Młot Przodków +12, więc ★★ przychodzi po kilkudziesięciu wyrobach. Według krzywej nauki od 30 do 70 wystarczy ok. 70 wyrobów, z premiami dużo mniej.
- `CraftPower` w kuźni dodaje `(Siła − 5) × 2`, więc silna postać omija progi trudności receptur. To pasuje do świata, ale dodatkowo przyspiesza dostęp do Czerwonej Stali.
- **Największy problem:** ★ i ulepszenia dodają **+1 pancerza do każdej części**. Hełm z bazowym pancerzem 2 i ★★ +3 ma 7, czyli 3,5× więcej niż bazowy. Na czterech częściach (korpus, głowa, nogi, tarcza) daje to +20 pancerza i to jest główne źródło nietykalności późnej postaci.
- Nikt nie zarobi fortuny na sprzedaży wyrobów kowalskich. Koszt składników jest zbliżony do 35% wartości i to jest w porządku.

### Alchemia

- 79 receptur z trudnością od 0 do 80, równo rozłożonych, a esencje (80) są wyraźnym celem końcowym. Ta część jest dobrze zrobiona.
- Szansa powodzenia wynosi 50% przy umiejętności równej trudności i rośnie o 1,5 pkt za każdy punkt nadwyżki. Przy drogich wywarach (esencja: składniki za ok. 2200 talarów) porażka boli – warto rozważyć częściowy zwrot składników.
- Alchemik walczy fiolkami, czyli tak naprawdę złotem i ziołami. Bez nich bot wygrywa z niedźwiedziem w 10% (poz. 1), a z zestawem startowym w 95%.

### Na co wydawać złoto

Złoto można wydać na ulepszenia u kowala (np. Zbroja z Czerwonej Stali przy Ogładzie 5: +1 za ok. 575, +2 za ok. 1160), runy (40 + 25% wartości), dom (1800 + wyposażenie), konie (190–400) i lekcje (do 50). Po skompletowaniu sprzętu (ok. 8–12 tys. talarów) złoto nie ma już zastosowania. Kupcy mają też limity gotówki (kowal 500, mistrz 1500), więc łupu ze smoka nie da się sensownie sprzedać w jednym miejscu.

## 5. Profesje i rasy

### Profesje (siła w walce według symulacji)

| Profesja | Wczesna (1–5) | Środek (10) | Późna (18–25) | Uwagi |
|---|---|---|---|---|
| Kapłan | **za silny** | bardzo silny | silny, ale zależny od żywiołu | Zaklęcia zawsze trafiają i omijają pancerz; Piętno 8–30 za walkę |
| Guślarz | **za silny** | bardzo silny | silny, ale zależny od żywiołu | Jak kapłan; po pierwszej bliźnie Piętno kosztuje tylko 10 PZ |
| Tropiciel | silny | **najsilniejszy** | **najsilniejszy** | Darmowe strzały na podejściu i ogromny unik |
| Najemnik | przeciętny | przeciętny | dobry | Rozsądny punkt odniesienia; najwięcej obrywa |
| Kowal | słaby | silny | najtwardszy (39 pancerza) | Siła płynie z rzemiosła; skalowanie pancerza zbyt mocne |
| Przemytnik | **słaby** | słaby | średni | Bot nie skrada się, więc wynik zaniżony; bez skradania sztylet jest za słaby |
| Alchemik | **słaby** bez fiolek / dobry z nimi | zależy od zapasów | zależy od zapasów | Moc = złoto i zioła |

Talentów jest nierówno: najemnik 10, tropiciel 10, kowal 9, alchemik 8, przemytnik 8, kapłan 6 i guślarz 6 (u magów resztę rozwoju dają zaklęcia bóstw z ksiąg). Wszystkie talenty mają wymagany poziom ≤ 8.

### Rasy

Suma modyfikatorów atrybutów to u wszystkich +1 lub +2, więc różnice robią cechy rasowe.

| Rasa | Mocne strony | Słabe strony | Ocena |
|---|---|---|---|
| Człowiek | +10% PD (ok. 1 poziom przewagi przy 18), Handel +5 | brak | solidny, niewidocznie mocny |
| Elf | Zr +2, Per +1, trafienia krytyczne +4, Strzelectwo +5, unik +3, wzrok +1 | Siła −1, Kondycja −1 | **najlepszy strzelec**; premie działają do każdej broni dystansowej |
| Półelf | +5% PD, handel +5%, Piętno −10% | brak wyraźnej specjalizacji | **najsłabsza tożsamość** |
| Krasnolud | Kondycja +2, Siła +1, widzenie w ciemności, trucizna −25%, ogłuszenie −20%, Kowalstwo +10 | Zręczność −1 | solidny |
| Gnom | Percepcja +2, Wola +1, Alchemia +10, unik +4 | Siła −2, udźwig −8 | dobra nisza (alchemik, mag) |
| Drimhar | Siła +4, Kondycja +3, +20 PZ, udźwig +40, lód −35% | Ogłada −3, ceny ×1,25, bez konia, skradanie −25, pancerz tylko olbrzymi | najlepszy wojownik na start (bandyci 85% wobec 43% u człowieka), mocno opodatkowany ekonomicznie |

Drimhar ma niższy sufit pancerza: najlepszy pancerz olbrzymi to korpus 5, głowa 2, nogi 1, czyli 8 wobec 12 w Czerwonej Stali. Lanca z kła narwala to rekompensuje i symulacja na 18 i 25 poziomie wypada dobrze, ale w kuźni Drimhar trafia na ślepą uliczkę. Łączny mnożnik cen z Ogładą 2 i `priceMod` wynosi ok. ×1,55 przy kupnie.

## 6. Czy opłaca się walka dystansowa?

**Tak – za bardzo.** Strzelec ma przewagę na każdym etapie od 5 poziomu, bo:

- wrogowie podchodzą przez 3–6 tur, a on strzela bez strat, a kara za strzał z bliska (łuk −25%, kusza −15%, pistolet −5%) przy celności 120–170 nic nie znaczy;
- kara za dystans (−3 pkt za pole powyżej 4) przestaje działać, bo celność przekracza limit 97%;
- Zręczność daje w jednym atrybucie celność, unik i +5% obrażeń dystansowych na punkt (Siła dla walki wręcz daje tylko +6% obrażeń);
- **kusze i arkebuz nie mają przeładowania** i przy tej samej szybkości strzału biją łuki: ciężka kusza 9–16 z przebiciem 40% przeciw długiemu łukowi 5–11 z przebiciem 15%. Łuk nie ma niczego, co by go wyróżniało, poza premiami elfa, które i tak działają też z kuszą;
- **pistolet z tarczą**: broń jednoręczna z karą −5% w zwarciu i blokiem tarczy. Na 18 poziomie wygrywa ze smokami w 98–100%;
- amunicja kosztuje 1–3 talary za strzał i nie da się jej odzyskać. To wyczuwalny koszt na starcie, później żaden.

## 7. Przedmioty – czy każdy archetyp ma swoją pulę?

| Archetyp | zwykłe | niepospolite | rzadkie | legendarne | Luki |
|---|---|---|---|---|---|
| Broń do walki wręcz (miecze, topory, obuchy, drzewcowe) | 10 | 11 | 5 | 9 | brak |
| Sztylety (łotr) | 3 | 2 | 1 | 1 | mało broni rzadkiej |
| Broń dystansowa | 2 | 3 | 4 | 2 | łuki bez własnej roli (rozdział 6) |
| Kostury | 2 | 1 | 1 | 2 | brak kosturu niepospolitego dla żywiołów innych niż ziemia |
| Pancerz ciężki | 1 | 4 | 8 | **0** | brak legendarnego pancerza |
| Pancerz lekki | 6 | 2 | 1 | **0** | lekka zbroja kończy się na Pancerzu ze żmijorośli; brak lekkiego hełmu i nóg powyżej zwykłej jakości |
| Strój maga | 2 | 1 | 0 | 2 (Szata lanarska, Kamienna Tiara) | **brak spodni maga**; brak szaty niepospolitej i rzadkiej |
| Tarcze | 2 | 2 | 2 | 1 | brak |
| Pierścienie i amulety | 6 | 4 | 7 | 1 | dobrze |

- Surowce z łupu bez żadnego zastosowania (tylko na sprzedaż): rdzeń żywiołu (80), kieł mamuta (150), róg nosorożca (90), róg oroxa (35), jedwab, pióra kurhańca, symbol kultu. To gotowy materiał na nowe receptury i runy.
- Mag za mało korzysta z łupu: brakuje przedmiotów, które rosłyby razem z nim od 5 do 15 poziomu.

## 8. Przeciwnicy

- **Spis według poziomu:** poziom 1–5 – 807 punktów pojawiania się, 6–10 – 577, 11–22 – 32. Istoty powyżej 10 poziomu dają ok. 10% wszystkich PD w świecie.
- **Wewnątrz zakresu 1–10 tabela istot jest spójna.** Mediana „zagrożenia” (√(PZ efektywne × obrażenia na turę)) rośnie równo od 6,6 na 1 poziomie do 55 na 10. Odstają nieznacznie: goblin (1, ×1,45 mediany), zbój (2, ×1,42), kurhaniec (4, ×1,45), orox (6, ×1,34), piaskun (8, odporny fizycznie – to zamierzone), a w drugą stronę kultysta przy ołtarzu (6, ×0,57) i Złodziej Myśli (7, ×0,58, ale z najlepszym łupem).
- **Zaklęcia istot zawsze trafiają** (moc = 1 + 5% za poziom). To jedyne, co jeszcze zagraża zręcznej postaci, ale tylko przy istotach rzucających czary.
- Istoty nie skalują się z poziomem gracza. Na późnym etapie przeciwnicy to istoty 1–10 poziomu, które nic graczowi nie robią.

## 9. Runy – czy warto dodać nowe?

**Tak.** Obecnie jest 10 run: na broń Żaru, Szronu, Gromu, Ostrza, Krwi i Kresu, na pancerz Tarczy, Ogniska i Życia, uniwersalna Trwałości. Brakuje:

- run **wody i ziemi** (Vinri i Pansus nie mają run na broń),
- run dla **broni dystansowej** i **kosturów**,
- świętej runy przeciw nieumarłym – jedyna mocna runa na nich, Kres, jest heretycka,
- odporności na śmierć i truciznę z run, choć wątek główny prowadzi przez krainę umarłych,
- **drugiego poziomu run**, który zapełniłby pusty przedział Kowalstwa 60–90.

Propozycje (materiały to w większości dotychczasowe surowce „tylko na sprzedaż”):

| Runa | Cel | Efekt | Materiały | Kowalstwo |
|---|---|---|---|---|
| Runa Fali (Vinri) | broń | +2–4 woda, 20% szansy na „przemoczenie” (−15% odporności na lód i powietrze, gasi płonięcie) | płetwa szronicy, rdzeń żywiołu | 30 |
| Runa Głazu (Pansus) | broń | +2–4 ziemia, 10% ogłuszenia na 1 turę (synergia z obuchami) | kryształ skamielca, rdzeń żywiołu | 35 |
| Runa Jutrzenki | broń | +3–6 święte, tylko przeciw nieumarłym i sługom Kainera; bez herezji | woda święcona, oczyszczony symbol kultu | 35 |
| Runa Lotu | broń dystansowa | +1 zasięg, kara za dystans o połowę mniejsza | pióra kurhańca, jedwab | 30 |
| Runa Skupienia | kostur | +8% mocy zaklęć, +5 energii | rdzeń żywiołu, fragment lanarski | 40 |
| Runa Wiatru | lekki pancerz (kara do uniku ≤ 1) | +3 unik | łuska wywerny, rdzeń żywiołu | 40 |
| Runa Strażnika Grobów | pancerz | +15% odporności na śmierć, +10% na truciznę | pył kostny, symbol kultu | 35 |
| Runa Ciszy | dowolny | +10 skradania; zabicie z ukrycia nie budzi sąsiadów | jedwab, esencja nocy | 30 |
| Runa Mamuta | pancerz | +6% maks. PZ, +15% odporności na ogłuszenie | kieł mamuta | 45 |
| **Większe runy** (Żaru, Szronu, Gromu, Fali, Głazu, Tarczy, Życia) | jak runa zwykła | ok. 2× efekt runy zwykłej | runa zwykła, smocze łuski lub krew, sztaba Czerwonej Stali | 70–85 |

Uwaga balansowa: Runa Tarczy daje dziś płaskie +1 pancerza na część i dokłada się do problemu z rozdziału 4. Po przejściu na pancerz procentowy powinna dawać „+8% pancerza tej części”.

## 10. Umiejętności i tempo nauki

| Umiejętność | Przyrost za czynność | Do 50 | Od 50 do 75 | Realny sufit |
|---|---|---|---|---|
| Walka wręcz / Strzelectwo | 0,12 za trafienie | ok. 250–360 trafień (od 20) | ok. 570–830 trafień | **~80** (najsilniejsze zwykłe istoty mają 13 poziom, więc trudność 75) |
| Magia | 0,40 za czar | ok. 75–110 czarów (od 20) | ok. 210–250 czarów | ~85 |
| Kowalstwo | 1,0 za wyrób | ok. 22 wyroby (od 30) | ok. 76 wyrobów | ~90 przez ulepszenia +3 |
| Alchemia | 0,6 za warkę | ok. 63 warki (od 25) | ok. 140 warek | ~90 |

- **Umiejętności bojowe mało znaczą.** Walka wręcz 100 daje +25 celności i +30% obrażeń, czyli tyle obrażeń co 5 punktów Siły. Nauka przez działanie, wokół której gra jest zbudowana, prawie nie przekłada się na moc postaci.
- Magia rośnie 3,3× szybciej na akcję niż broń i mocniej podbija obrażenia (0,4% za punkt wobec 0,3%).
- Kowalstwo doprowadza do pełnej mocy sprzętu (★★, +3) zbyt szybko w stosunku do tego, ile daje.
- Lekcje do 50 są w porządku.

## 11. Atrybuty – co się opłaca

| Atrybut | Za punkt | W walce | Poza walką | Ocena |
|---|---|---|---|---|
| **Zręczność** | +3 celności (wręcz i dystans), +2 uniku, +5% obrażeń dystansowych | ogromny wpływ, liniowy, bez limitu | wytrychy, kieszonkowstwo, rozbrajanie pułapek, skradanie u goblinów, zawody | **za silna** |
| Siła | +6% obrażeń wręcz, +4 udźwigu, +2 do mocy w kuźni | tylko walka wręcz | ucieczka z celi (od 15), zawody | wąska |
| Kondycja | +5 PZ, +1 energii, regeneracja, −3% Piętna | dobra, ale przy 25 poziomie 1 pkt to ok. 2% PZ | choroby od jedzenia | w porządku |
| Percepcja | +1 uniku, +1,5% trafień krytycznych, +0,5 wzroku | rozproszony | pułapki, kamuflaż, zioła, alchemia +3%, odkrycia w podróży | słaba w walce, przydatna poza nią |
| Siła Woli | +7% mocy zaklęć, +3 energii, −3% Piętna, +5% odporności umysłu, +3% szansy na runę | tylko magia | runy | dla magów obowiązkowa, dla innych prawie zbędna |
| Ogłada | −3% cen, perswazja +6–7 pkt, oswajanie | brak | 7 testów w dialogach, ceny, oswajanie | słaba, bo złoto szybko traci znaczenie |

Test na symulatorze (najemnik, 10 poziom, +5 punktów do jednego atrybutu, średnia z 5 walk): Siła +3,7 pkt wygranych, Zręczność +3,4, Kondycja +2,7, Percepcja +1,4, Wola 0. U strzelca z kuszą (wygrywa wszystkie walki) najwięcej zdrowia oszczędza Zręczność, a Siła i Wola nic nie zmieniają.

- W dialogach i zadaniach testy dotyczą wyłącznie Ogłady (7) i poziomu (3). Nie ma ani jednego testu Siły, Percepcji, Siły Woli ani żadnej umiejętności, choć silnik obsługuje je już w warunkach (`percepcja>=8`, `survival>=40` działają od ręki). To bardzo tani sposób, żeby atrybuty niebojowe nabrały znaczenia.

---

## 12. Plan poprawek

Kolejność to stosunek efektu do pracy. Każdy punkt ma cel, który da się sprawdzić symulatorem (rozdział „Jak sprawdzić zmiany”).

### Etap A – szybkie poprawki (dane i małe zmiany w rdzeniu)

**A1. Uniki od zaklęć (oba kierunki).** `GameCombat.SpellHit`
- *Dlaczego:* zaklęcia zawsze trafiają, co jest główną przyczyną przewagi maga na starcie. Wrogie czary to też jedyne, przed czym zręczna postać nie może uciec.
- *Jak:* tylko pociski jednoosobowe (`radius == 0`, `kind == "spell"`). Gracz trafia z szansą `clamp(85 + Magia × 0,15 − unik celu, 30, 97)`, istota trafia gracza z szansą `clamp(90 − unik gracza × 0,5, 30, 97)`. Zaklęcia obszarowe trafiają zawsze. Komentarz w kodzie już to zapowiada.

**A2. Słabsze pociski magów na starcie, z mocą rosnącą wraz z Magią.** `abilities.json` i `SpellPower`
- *Dlaczego:* na 1 poziomie mag zadaje ok. 2,3× więcej obrażeń na turę niż wojownik i nie chybia.
- *Jak:* obrażenia pięciu pocisków (Płomienny pocisk, Lodowy kolec, Piorun, Pęknięcie ziemi, Bicz wodny) ×0,7, koszt 6 → 8 energii. Żeby późny mag nie stracił, moc zaklęć dostaje z Magii 0,6% za punkt zamiast 0,4%, a z Woli 6% zamiast 7%.
- *Efekt w symulatorze (uniki z A1, obrażenia ×0,7 i koszt 8, bez zmiany skalowania z Magią):* kapłan na 1 poziomie przeciw 2 zbójom z łucznikiem wygrywa w 35% zamiast 100% (najemnik 43%, tropiciel 100%), z niedźwiedziem w 88% zamiast 100%. Na 5 poziomie przeciw hersztowi z 2 zbójami 45% zamiast 100%. Na 10 poziomie mag wciąż wygrywa w 90–100%. Mag przestaje dominować na starcie, a w środku gry zostaje bardzo silny.

**A3. Pancerz z jakości i ulepszeń procentowo oraz minimum obrażeń.** `Stats.Recalc`, `GameCombat.ApplyDamage`
- *Dlaczego:* +1 do każdej części za każde ★ i ulepszenie daje do +20 pancerza, przez co zwykłe ciosy smoków zadają pojedyncze punkty.
- *Jak:* (a) pancerz części = baza × (1 + 0,15 × (★ + ulepszenie)) zamiast baza + ★ + ulepszenie, a blok tarczy zostaje bez zmian; (b) przez pancerz zawsze przechodzi co najmniej 25% obrażeń fizycznych trafienia: `dmg = max(dmg × 0,25, dmg − pancerz)`.
- *Efekt:* kowal ★★ +3 ma 29 pancerza zamiast 39, a najemnik +2 – 23 zamiast 27. Przewaga ciężkiego pancerza zostaje, ale smok znów zadaje realne obrażenia (najemnik na 25 poziomie kończy walkę z czerwonym smokiem z 50% zdrowia zamiast 68%).

**A4. Miękki limit uniku.** `Stats.Evasion`
- *Dlaczego:* unik 71 na 25 poziomie oznacza ok. 15% trafień wroga.
- *Jak:* powyżej 30 każdy punkt uniku liczy się w połowie. Na 25 poziomie zręczna postać ma wtedy ok. 50 zamiast 71.

**A5. Testy atrybutów i umiejętności w dialogach** – tylko treść, kod już to obsługuje.
- *Dlaczego:* dziś testowana jest tylko Ogłada.
- *Jak:* 2–3 testy w każdym zadaniu pobocznym 4–15 poziomu, np. Percepcja (zauważyć ślad, fałszywą pieczęć), Siła (wyważyć, udźwignąć), Siła Woli (oprzeć się licze lub Kainerowi), Przetrwanie i Zielarstwo (wytropić, rozpoznać truciznę), Alchemia (zidentyfikować miksturę), Kowalstwo (ocenić broń). Każdy test powinien otwierać inny sposób rozwiązania, nie tylko premię.

**A6. Kontrakty dopasowane do postaci.** `GameContracts`
- *Dlaczego:* nagroda i PD nie rosną z poziomem postaci, a tablice na późnym etapie pokazują wilki i zbójów.
- *Jak:*
  - **Kontrakt elitarny:** od 10 poziomu postaci 1 na tablicę. Cel to elitarna odmiana istoty z okolicy (punkt C1) albo nazwany herszt. Nagroda: `(6 + 5 × poz. istoty) × 3` + 10–15% PD potrzebnych do awansu + przedmiot rzadki lub wzór runy.
  - PD wszystkich kontraktów liczone jako ułamek awansu, np. `max(dotychczasowe PD, 4% × PD na poziom postaci)` dla zwykłych.
  - Na tablicy nie pojawiają się kontrakty na istoty o 7+ poziomów słabsze od postaci (albo pojawiają się z dopiskiem „dla nowicjuszy”).
  - Do nagród dochodzi reputacja w królestwie (+1–3), bo złoto przestaje cieszyć.

### Etap B – progresja i tożsamość archetypów (średnia praca)

**B1. Drugi krąg talentów (10–20 poziom).**
- *Dlaczego:* po 8 poziomie nie przybywa nic nowego.
- *Jak:* każda profesja dostaje 3–4 talenty na poziomach 10, 13, 16 i 20, w tym jeden „szczytowy”. Przykłady:
  - najemnik: *Kontratak* (po bloku darmowy cios, poz. 13), *Niezłomny* (raz na walkę przeżyje śmiertelny cios z 1 PZ, poz. 20);
  - tropiciel: *Strzał przebijający* (trafia dwa cele w linii, poz. 13);
  - kapłan: *Gniew boga* (święty obszar, poz. 16);
  - guślarz: *Splot żywiołów* (drugi żywioł bez Rozchwiania, poz. 13), co rozwiązuje też problem odporności na jeden żywioł;
  - przemytnik: *Cień* (powrót do skradania po zabiciu, poz. 13);
  - alchemik: *Bomba kasetowa* (poz. 13), *Stały zapas* (1 darmowa fiolka kwasu dziennie, poz. 10);
  - kowal: *Kowal-wojownik* (wyroby ★★ dają +3% obrażeń lub pancerza, poz. 16).

**B2. Kamienie milowe umiejętności (25 / 50 / 75 / 100).**
- *Dlaczego:* nauka przez działanie prawie nie przekłada się na moc postaci.
- *Jak:* małe, odczuwalne premie na progach, np.:
  - Walka wręcz 50: riposta po bloku; 75: −1 tura odnowienia ciosów.
  - Strzelectwo 50: połowa kary za strzał z bliska; 75: brak kary za dystans do 8 pól.
  - Magia 50: −10% kosztu energii; 75: zaklęcie żywiołu zostawia 10% mniej Piętna.
  - Skradanie 50: cios z ukrycia ×3 zamiast ×2,5.
  - Handel 50: kupcy mają 50% więcej gotówki.
  - Przetrwanie 75: o połowę mniej zasadzek.
  Przy okazji ujednolicić przyrosty (broń 0,12 → 0,15, Magia 0,4 → 0,25), żeby magia nie rosła 3× szybciej.

**B3. Łuk kontra kusza.** `GameCombat.ShootAt`, `items.json`
- *Dlaczego:* kusze nie mają wady, więc łuk nie ma sensu.
- *Jak:*
  - Ciężka kusza i arkebuz muszą przeładować po strzale (tura) i dopiero wtedy strzelają znowu. Kusza przeładowuje się w pół tury, pistolet w turę.
  - Łuki: brak przeładowania i 50% szans na odzyskanie strzały przy trafieniu.
  - Kara pistoletu w zwarciu 5 → 15.
  - Premie elfa do Strzelectwa i trafień krytycznych tylko dla łuków (tak jak opisuje to lore „łuczników z Zielonej Grani”).
  - Kara za dystans liczona po ograniczeniu celności (najpierw celność do 97%, potem −3 pkt za pole), żeby wysoka celność nie kasowała dystansu.

**B4. Atrybuty.**
- *Siła:* +1% bloku za punkt powyżej 10 i −1 kary do uniku od pancerza za każde 4 punkty. Siła staje się atrybutem „ciężkiego wojownika”, nie tylko obrażeń.
- *Percepcja:* −0,5 kary za dystans na punkt i +2% szansy na zauważenie ukrytych przejść.
- *Siła Woli:* +2% odporności na strach, ogłuszenie i oślepienie na punkt dla wszystkich.
- *Ogłada:* +2% nagrody z kontraktów i zadań na punkt powyżej 5, plus wpływ na więź z towarzyszem.
- *Zręczność:* zostaje, ale z limitem z A4.

**B5. Przemytnik i alchemik.**
- *Przemytnik:* Cios w plecy ×2,5 także przeciw celom bezradnym (ogłuszonym, oślepionym, unieruchomionym), co daje synergię z Nieczystą sztuczką i Ciosem w ścięgno. Krytyki sztyletem ×2 zamiast ×1,75. Zniknięcie dostępne od 6 poziomu zamiast 8.
- *Alchemik:* Fiolka kwasu skaluje się z Alchemią (+0,5% obrażeń za punkt). Na start 2 fiolki ognia więcej.

**B6. Luki w przedmiotach.**
- *Mag:* Szata adepta (niepospolita, +8% zaklęć, +5 energii), Spodnie z lanarskiego płótna (rzadkie, +5% zaklęć, −5% Piętna), Kaptur skupienia (rzadki), dwa niepospolite kostury żywiołów (ogień i lód).
- *Lekki pancerz:* Kaftan z łusek wywerny (rzadki, pancerz 4, bez kary do uniku, łuska wywerny), Hełm z rogu rogodzioba (rzadki), legendarna **Smocza łuska** (kuźnia 80; pancerz 6, bez kary do uniku, +25% odporności na żywioł smoka; 3 smocze łuski). Smocza łuska wypełnia przy okazji pusty przedział 60–90 Kowalstwa.
- *Ciężki pancerz legendarny:* Pancerz Kolosa (łup z Kolosa Lanarów) i Płytowa zbroja Morvatha.
- *Drimhar:* receptura „Zbroja z Czerwonej Stali olbrzyma” u Brama, żeby kuźnia nie była dla niego ślepą uliczką.

**B7. Nowe runy i większe runy** – tabela w rozdziale 9.

### Etap C – późna gra (największa praca, największy zysk)

**C1. Odmiany elitarne istot.**
- *Dlaczego:* istoty 1–10 poziomu nie stanowią zagrożenia dla postaci 15+.
- *Jak:* gdy postać przewyższa istotę o 5+ poziomów, część istot w lokacji (np. 15–25%) pojawia się jako „Stary / Prastary / Naznaczony Wrotami”: PZ ×1,5–2, obrażenia ×1,25–1,5, celność +5–10, unik +3–5, jedna cecha z puli (szybki, regenerujący, odporny na żywioł, wzywający), lepszy łup (rzadki surowiec lub wzór) i PD ×2.
- *Efekt w symulatorze (A1–A4 + elity z +100% PZ, +50% obrażeń, +10 celności):* na 25 poziomie walki znów są wyzwaniem (najemnik z Mamucim Jeźdźcem 88%, z trzema wojownikami Drimharów 45%; strzelec z arkebuzem 80–100%). Elitarny paladyn i czerwony smok są wtedy za trudne, więc dla bossów i najsilniejszych istot mnożnik powinien być mniejszy (+50%).

**C2. Strojenie bossów końcowych.**
- *Dlaczego:* na 18 poziomie bot bez mikstur zabija smoki w 80–100% prób (wyjątki: przemytnik i mag ognia przeciw czerwonemu smokowi).
- *Jak:* smoki i Licz-Wódz: PZ +40–60%, celność +5, jedna nowa faza (np. smok wzbija się na 2 tury i atakuje oddechem obszar, którego trzeba uniknąć; licz przywołuje strażników przy 50% PZ).
- *Cel:* 60–85% wygranych bota bez mikstur na 18 poziomie (elity z +50% PZ, +25% obrażeń i +5 celności dały w symulatorze: najemnik 8–70%, ciężka kusza 30–100% – trochę za dużo, więc +40% PZ wystarczy).

**C3. Treść na poziomy 12–20.** Co najmniej 6–8 zadań pobocznych 12–18 poziomu (np. łańcuch po otwarciu Wrót, smocze leża jako zadania, wyprawy do Skrzydlatej Twierdzy i Rubieży) oraz 6–10 nowych istot 12–18 poziomu (np. sługi Wrót, smocze pomioty, Lanarscy żołnierze). Nowy Kontynent z notatek to naturalne miejsce na 20–30 poziom.

**C4. Krzywa PD i maksymalny poziom.** Sama krzywa (`80 × poziom^1,55`) pasuje do treści: finał wątku na 18 poziomie to ok. 46 tys. PD, czyli wszystkie zadania i mniej więcej co trzecia istota w świecie; po większości treści gracz ma ok. 20–21 poziom (61–69 tys. PD), a 25 dopiero po wybiciu prawie wszystkiego. Problemem jest `maxLevel = 30` przy braku treści ponad 20 poziom. Dwie drogi:
- **(a) bez nowej treści:** maksymalny poziom 30 → 22–25, krzywa bez zmian; 21–25 to wtedy post-game dla dokładnych graczy;
- **(b) z treścią z C1–C3:** zostawić 30 i wypełnić 18–30 elitami, nowymi zadaniami i Nowym Kontynentem.

Polecam (b), a jeśli Nowy Kontynent ma przyjść później, najpierw (a).

**C5. Wydatki złota na późnym etapie.** Usługa mistrza kowalskiego +3 dla postaci bez Kowalstwa (np. 2500–4000 + sztaba Czerwonej Stali), zlecenie u mistrza wyrobu z rzadkich materiałów (Smocza łuska), fundacje świątyń dające łaskę boga na 30 dni, najemny towarzysz, przebudowa domu (warsztat, ołtarz), wyższe limity gotówki u kupców w stolicach.

### Jak sprawdzić zmiany

Symulator jest w folderze **Claude outputs/balans_sim** w repozytorium. Uruchamianie:

```
dotnet build -c Release
dotnet bin/Release/net8.0/Sim.dll ../../Assets/Resources/Arthalion/Data 40 "" 1,5,10,18,25
```

Trzeci argument zawęża wyniki do postaci o podanej nazwie (np. `"Kapłan"`), czwarty to poziomy, a piąty pozwala zestawić postacie z wrogami z innego etapu. Tryb `census` liczy istoty w świecie, a `attrs` mierzy wartość punktu atrybutu.

Proponowane cele dla bota bez mikstur:

| Etap | Cel |
|---|---|
| Poziom 1, pojedyncza istota 1–3 poziomu | 90–100% dla każdej profesji |
| Poziom 1, 2 zbójów z łucznikiem | 40–80% dla każdej profesji (dziś od 3% do 100%) |
| Poziom 5, istoty z zadań 4–6 poziomu | 60–95%, zostaje 30–70% zdrowia |
| Poziom 10, istoty 8–10 poziomu | 80–100%, zostaje 40–80% zdrowia; żadna profesja nie kończy ze 100% zdrowia w większości walk |
| Poziom 18, bossy końcowe | 60–85%, zostaje 20–50% zdrowia |
| Poziom 25, elity | 70–90% |
| Różnica między najlepszą a najsłabszą profesją na danym etapie | najwyżej ok. 30 pkt wygranych (dziś do 97 pkt na 1 poziomie) |

### Proponowana kolejność

1. A1 + A2 (magowie) i A3 + A4 (pancerz i unik) – jedna seria, potem symulator.
2. A5 (testy w dialogach) i A6 (kontrakty) – można równolegle.
3. B3 (łuki i kusze) i B4 (atrybuty), potem B1 (drugi krąg talentów).
4. B5, B6 i B7 (przemytnik, alchemik, przedmioty, runy).
5. C2 (bossy), C1 (elity), a następnie decyzja C4 (a) lub (b) i C3 albo Nowy Kontynent.
