from common import write
import re, glob, os
T = {}
G = ["{name}? Nie znam cię, ale witaj.","Witaj, wędrowcze.","Niech bogowie mają cię w opiece.","Dzień dobry. Czego szukasz?","Hm? Mów, tylko szybko.","Nowa twarz! Rzadko kto tu zagląda."]
for i,g in enumerate(G): T["greet_%d"%(i+1)] = g
T["greet_night"] = "O tej porze? Uważaj na drogach po zmroku – noc należy do umarłych."
for race, lines in {
 "dwarf":["Na brodę Ostilgara, kolejny przybysz.","Krasnoludzka gościnność ma swoją cenę. Ale piwo jest dobre.","Hrm. Czego?"],
 "elf":["Niech wiatr niesie twoje kroki.","Witaj pod naszymi drzewami.","Rzadko widuję tu kogoś z twojego ludu."],
 "gnome":["Oho! Klient? Gość? Szpieg? Żartuję!","Witaj, witaj! Uważaj na ten słoik – wybucha.","Wiesz, że miód z modrzenicy świeci w ciemności? No, prawie."],
 "human":["Witaj. Ciężkie czasy, co?","Bogowie, kolejny wędrowiec.","Słyszałeś nowiny z Galithii?"],
 "halfelf":["Witaj. Ty też nigdzie nie pasujesz? Ja też."],
 "drimhar":["Mały człowiek. Mów głośno, bo nie słyszę z tej wysokości."]}.items():
    for i,l in enumerate(lines): T["greet_%s_%d"%(race,i+1)] = l
RUM = {
 "any":["Mówią, że od otwarcia Wrót Wymiarów w osiemdziesiątym dziewiątym umarli nie zaznają spoczynku w całej Galithii.",
        "Kapłani powtarzają: magia ma swoją cenę. Mag ognia pokrywa się bliznami, mag lodu marznie od środka, a mag ziemi sztywnieje jak skała.",
        "Słyszałem, że kto nie ma boga, po śmierci błąka się sam – a Kainer tylko na to czeka.",
        "Cztery Klucze do Twierdzy Arthal noszą królowie. Piąty zaginął z Lanarami. Dziadek mawiał, że ktoś go jeszcze znajdzie.",
        "Gnomy z Kazalfell potrafią zrobić kwas, który przeżre stal w kilka uderzeń serca. Kwas Wszechtrawiący – tak go nazywają.",
        "Liściopióra nie wolno zabijać. Wyznawcy Pansusa karzą kłusowników surowiej niż złodziei.",
        "Podobno w ruinach Lanarów wciąż świecą ich magiczne lampy. Piaskuny krążą tam, gdzie pod piaskiem śpią ich miasta.",
        "Duchy to dusze, które zbłądziły w Ostatniej Podróży. Albo sługi Kainera, co udają zmarłych. Nie ma sposobu, by to rozróżnić.",
        "Dzicy magowie ukrywają się w lasach. Inkwizytorzy palą każdego, kto czaruje bez Znamienia na przedramieniu.",
        "Czerwona Stal z Durvanu nie tępi się i nie kruszy. Ale sekretu jej wytopu krasnoludy strzegą jak oka w głowie."],
 "ligort":["Król Ladrigal lawiruje między rodami, gildiami i kapłanami. Erwin Żelaznoręki na pewno by tak nie robił.",
           "W Hebanowych Moczarach torfuny polują na bagniarzy. Wyglądają jak pnie oblepione mchem – dopóki nie otworzą oczu.",
           "W Kamiennych Ostępach nie wolno przekraczać menhirów. Kto przekroczy, zamienia się w Skamielca.",
           "Mówią, że Równi Żywiołom wciąż błąkają się po Ligorcie. Pięciu upiorów z mieczami żywiołów.",
           "Złota Wierzba rosła tam, gdzie dziś stoi Kaldorn. Jej złoto wciąż krąży w monetach – i podobno ciąży nad nimi klątwa.",
           "Błękitnik z Ankandilu to najlepszy miód pitny na kontynencie. Pszczoły zbierają nektar z modrzenicy na Modrych Wzgórzach.",
           "Bezkresna Puszcza jest tak wielka, że nawet elfy z Zielonej Grani nie znają wszystkich jej ścieżek.",
           "Leśne krasnoludy mają gdzieś w Wilczych Borach ukryte miasto w dwóch skałach. Bliźniacze Skały – ale nikt nie wie, gdzie dokładnie."],
 "galithia":["Słonogród upadł w trzydziestym trzecim. Nikt, kto tam został, nie wrócił.",
             "Durvan nie upadnie, póki król Falham trzyma Klucz Vinriego i stoi przy Młocie Ostilgara.",
             "Na Rubieżach Umarłych licze prowadzą armie szkieletów. Plugawe trolle karmią się tam trupami.",
             "W Lesie Ostatniej Pieśni drzewa śpiewają nocą. Ci, którzy idą słuchać, nie wracają tacy sami.",
             "Na Wiedźmich Torfowiskach przy pełni wychodzi topielica. Kto spojrzy jej w oczy, zapomina, kim jest.",
             "Żelazny Fort trzyma Mglistą Przełęcz. Bez niego umarli zeszliby do Ligortu w tydzień."],
 "antryian":["Armia Ant-Ryianu nie wychodzi za mury. Poza miastami rządzą gobliny i Murahini – bez eskorty nie podróżuj.",
             "Gobliny z Krwawych Piór ujeżdżają kurhańce. Jedyne plemię, które potrafi oswoić te ptaszyska.",
             "Pod Pustynią Barin-Amal ma leżeć pogrzebana Twierdza Arthal. Tak mówią uczeni z Akademii. I szaleńcy.",
             "Pajęczy Jeźdźcy Murahinów potrafią przejechać przez ścianę kanionu. Lepiej ich nie spotkać na stepie.",
             "W Dolinie Kości leżą szczątki setek smoków. Łowcy Smoków wywożą stamtąd kości i łuski.",
             "Rada Złotych Pierścieni rządzi Elonhall. Król Eldric XIX nosi koronę, ale złoto mają oni.",
             "Pod Orlimi Górami mieszka podobno Biała Pani – matka pająków. Morgrasy składają jej ofiary."],
 "mardania":["Król Keldaros to półelf – syn elfickiej królowej i mardańskiego króla. Ani elfy, ani Mardanie nie ufają mu do końca.",
             "Przymierze Świtu skończyło wojny, ale Mardanie pamiętają czasy, gdy elfy Etherlina paliły ich osady.",
             "Bormfar Szalony przeżył spotkanie ze smokiem w Wichrowych Grzbietach. Wszyscy mówią, że zwariował.",
             "W Smoczych Lasach rośnie żmijorośl – kwiat wielki jak wóz, który pożera kozy. Biały, gdy głodny. Czerwony, gdy syty.",
             "Peszak to dobre zwierzątko. Albo złe. Jego spojrzenie wykrzywia los – nigdy nie wiadomo, w którą stronę.",
             "Na Polach Popielnych ziemia jest szara od dawnych bitew elfów z Mardanami. Nocą chodzą tam biesy."],
 "kazalfell":["Vexra Ningal straciła dłoń w eksperymencie i zrobiła sobie mosiężną. Teraz rządzi Gildią Alchemików.",
              "Thorgar Pamiętliwy zna każdy tunel pod Kazalfell. I blokuje każdy nowy wykop alchemików.",
              "Wino z Winnych Stopni zagłusza nawet zapach siarki. Filipus Grono leje je posłom do kielichów."],
 "season_vinri":["Roztopy. Drogi to błoto po kolana – podróż potrwa dłużej.","Rzeki wylewają. Łodzią płynie się szybciej niż kiedykolwiek."],
 "season_tigarus":["Upał. Na pustynię bez wody nawet nie wychodź.","Przełęcze są otwarte – najlepsza pora na wyprawy i wojny."],
 "season_pansus":["Żniwa. Jadło tanieje, a w Darzynie Święto Plonów.","Pansus nagradza tych, co zabezpieczą się na gorsze czasy. Kupuj zapasy na zimę."],
 "season_buaan":["Pora burz. Kapitanowie nie chcą wypływać, a jak już płyną – liczą na łaskę Buaana.","Wichury łamią stare drzewa. Lepiej nie nocować w lesie."],
 "season_orillan":["Mróz. Przełęcze zasypane, handel zamiera. Bez ciepłego płaszcza w góry nie idź.","Pora Orillana – świat zwalnia i zamyka się w sobie."]}
for k, lines in RUM.items():
    for i,l in enumerate(lines): T["rumor_%s_%d"%(k,i+1)] = l
T["ending_seal"] = "Wrota Wymiarów zamknęły się z hukiem, który słyszano aż w Durvanie. Ogień Tigarusa stopił Klucz w pieczęci i przez wiele lat umarli na Rubieżach słabli, a licze tracili moc.\n\nPiąty Klucz znów zaginął – tym razem na zawsze, wtopiony w kamień bogów. Twierdza Arthal pozostanie zamknięta, a cztery klucze królów będą jedynie insygniami.\n\nCzy Kainer znajdzie inną drogę? Kapłani mówią, że bogowie nie przegrywają raz na zawsze. Ale dziś w Galithii po raz pierwszy od pół wieku zakwitły lipy.\n\n— KONIEC (Zapieczętowanie Wrót) —\nMożesz kontynuować wędrówkę po świecie."
T["ending_keep"] = "Odszedłeś od Wrót z Kluczem w dłoni. Pustka za tobą szeptała twoje imię jeszcze przez wiele nocy.\n\nCztery klucze królów i piąty – twój. Pierwszy raz od końca I Ery wszystkie znane są żywym. Królowie zwołują radę, uczeni z Akademii wertują lanarskie zwoje, a kapłani spierają się, czy otwarcie Twierdzy Arthal przyniesie powrót bogów, czy zagładę.\n\n«Gdy bóg śmierci znów postawi stopę na ziemi, serce świata zostanie otwarte. A ci, którzy odeszli, powrócą, by dopełnić tego, czego nie zdołali dokończyć.»\n\n— KONIEC AKTU I (Strażnik Klucza) —\nHistoria toczy się dalej…"
T["ending_dark"] = "Klucz Tigarusa przechodzi przez Wrota do zimnej dłoni, której nie widać. Czujesz, jak czas przestaje cię dotykać. Starość, strach, Ostatnia Podróż – wszystko odchodzi.\n\nA potem odchodzi też ciepło. I pamięć imion. I powód, dla którego kiedykolwiek wędrowałeś.\n\nW Galithii mówią dziś o nowym liczu, który prowadzi umarłych na zachód.\n\n— KONIEC (Sługa Kainera) —"
T["locked_wrota_wymiarow"] = "Nikt żywy nie zna drogi do Wrót – musisz najpierw zdobyć to, czego szukają licze."
T["locked_skrzydlata_twierdza"] = "Wejście do Twierdzy jest nieznane. Gwiezdna mapa Lanarów mogłaby je wskazać."
T["locked_dungeon_wichrowe_grzbiety"] = "Zawieje zasypują każde przejście. Bez wskazówek Bormfara nie znajdziesz leża."
T["locked_dungeon_bezkresna_puszcza"] = "Gąszcz jest nieprzebyty. Może ktoś w Kaldornie wie, gdzie szukać jaskini."
T["locked_dungeon_elonhall"] = "Kapłani Kultu Wstrzymanego Oddechu strzegą wejścia do krypt."
T["statue_kaldorn"] = "Pomnik Erwina Żelaznorękiego – surowego króla, który wygnał Równych Żywiołom."
T["statue_durvan"] = "Pomnik Ostilgara z młotem wzniesionym nad kowadłem."
T["statue_elonhall"] = "Posąg bohaterów Powstania Czarnej Gwiazdy, którzy w 613 roku wygnali Murahinów z Elonhall."
T["statue_kentrahs"] = "Pomnik Etherlina, założyciela Kentrahs."
write("texts", T)

# ---------------- księgi (Literatura z wiki)
B = []
def clean_md(t):
    t=re.sub(r'<[^>]+>','',t); t=re.sub(r'!\[\[[^\]]*\]\]','',t); t=re.sub(r'\[\[([^\]|]*\|)?([^\]]*)\]\]',r'\2',t)
    t=re.sub(r'^---.*?---','',t,flags=re.S); t=re.sub(r'\*\*|__','',t)
    return "\n\n".join(l.strip() for l in t.splitlines() if l.strip() and not l.strip().startswith('#'))
ids = {"Legenda o Równych Żywiołom":"lit_rowni","Legenda o Szarym Języku":"lit_szary","Legenda o Złotej Wierzbie":"lit_wierzba","Mit o Rozdarciu Kamiennego Grzbietu":"lit_grzbiet","Próba":"lit_proba","Uśmiech w lustrze wody":"lit_usmiech","Za Kurtyną Burzy":"lit_burza"}
for p in sorted(glob.glob("/mnt/user-data/uploads/Arthalion wiki Claude/Literatura/*.md")):
    title = os.path.basename(p)[:-3]
    B.append({"id":ids[title],"title":title,"text":clean_md(open(p,encoding="utf-8").read()),"wiki":title})
write("books", B)
