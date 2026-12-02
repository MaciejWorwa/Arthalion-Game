@echo off
rem Usuwa zapamietany przez Unity rozmiar/tryb okna gry (zostawia glosnosc itp.)
powershell -NoProfile -Command "$k='HKCU:\Software\DefaultCompany\Arthalion-Game'; if(Test-Path $k){ (Get-Item $k).Property | Where-Object { $_ -like 'Screenmanager*' } | ForEach-Object { Remove-ItemProperty -Path $k -Name $_; Write-Host ('Usunieto: ' + $_) } } else { Write-Host 'Brak zapisanych ustawien.' }"
echo Gotowe. Ustawienia okna gry zresetowane.
pause
