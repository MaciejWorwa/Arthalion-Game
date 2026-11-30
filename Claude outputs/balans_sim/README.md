# Symulator balansu walk (Arthalion RPG)

Bot gra starcia w drodze na prawdziwym rdzeniu gry (`Assets/Arthalion/Scripts/Core`): zdolności, strzały, czary, podchodzenie do wroga. Bez mikstur, bez skradania, wrogowie zaalarmowani. Wynik w komórce: `% wygranych / % zdrowia po wygranej / średnia liczba tur` (u magów także `P` = Piętno po walce).

## Uruchomienie (z tego folderu, .NET 8)

    dotnet build -c Release
    dotnet bin/Release/net8.0/Sim.dll ../../Assets/Resources/Arthalion/Data 40 "" 1,5,10,18,25

Argumenty: folder danych, liczba prób na komórkę, filtr nazwy postaci (np. "Kapłan", pusty = wszystkie), poziomy postaci, opcjonalnie poziom zestawu przeciwników (np. `10 18` = postacie z 10 poziomu kontra bossy z 18).

Tryby specjalne:

    dotnet bin/Release/net8.0/Sim.dll ../../Assets/Resources/Arthalion/Data census   # istoty w świecie wg poziomu i PD
    dotnet bin/Release/net8.0/Sim.dll ../../Assets/Resources/Arthalion/Data attrs    # wartość +5 punktów atrybutu (poz. 10)

Postacie i zestawy przeciwników są na końcu `Program.cs` (klasa `Builds`). Symulator niczego w grze nie zmienia – czyta te same pliki co CoreTest.
