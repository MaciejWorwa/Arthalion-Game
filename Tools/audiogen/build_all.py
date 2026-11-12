# Arthalion – generuje całą ścieżkę dźwiękową: muzykę (pętle), efekty i tła otoczenia.
# Wymaga numpy i scipy; z ffmpeg zapisuje OGG (małe pliki), bez – WAV.  Użycie: python build_all.py
import music, sfx

if __name__ == '__main__':
    music.build()
    sfx.build_sfx()
    sfx.build_amb()
