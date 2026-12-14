"""Publish the dated review. Numbers in analytical prose refer to the 6c0cc33 snapshot."""
import json
from html import escape
from verify import HERE, combined, read, group, select, total, data

rows = combined()
jobs = {x['id']: x['name'] for x in data('professions') if x['id'] != 'general'}
names = {x['id']: x['name'] for src in ('items', 'monsters', 'encounters', 'races') for x in data(src)}
focus = {'sila': 'Siła', 'zrecznosc': 'Zręczność', 'kondycja': 'Kondycja', 'wola': 'Siła Woli'}
elements = dict(fire='Ogień', ice='Lód', water='Woda', earth='Ziemia', air='Powietrze')
study = dict(field='Teren', arena='Arena', race='Rasy', opening='Otwarcie', weapon='Dystans', forge='Kuźnia',
             magic='Żywioły', tuning='Skalowanie areny', road='Droga', patrol='Zmiana patrolu', ranged='Zmiana arkebuza')


def fmt(x, digits=1):
    return f'{x:,.{digits}f}'.replace(',', '\u202f').replace('.', ',')


def mean(cells, key):
    return total(cells, key) / total(cells, 'n')


def rate(cells):
    return 100 * mean(cells, 'wins')


def table(head, body):
    th = ''.join(f'<th>{x}</th>' for x in head)
    tr = ''.join('<tr>' + ''.join(f'<td>{x}</td>' for x in row) + '</tr>' for row in body)
    return '<div class="scroll"><table><thead><tr>' + th + '</tr></thead><tbody>' + tr + '</tbody></table></div>'


def pct(v):
    color = '#b54834' if v < 35 else '#93671d' if v < 65 else '#136658'
    return f'<span class="meter" style="--v:{v:.3f}%;--color:{color}">{fmt(v)}%</span>'


def heat(cells, y, x, labels, cols, corner='Profesja'):
    return table([corner, *cols.values()], [
        [label] + [pct(rate(select(cells, **{y: k, x: j}))) for j in cols] for k, label in labels.items()])


def linechart(labels, series, label, ceiling=100):
    svg = [f'<svg viewBox="0 0 820 295" role="img" aria-label="{escape(label)}">']
    for i in range(5):
        h = 244 - i*52
        svg.append(f'<path d="M66 {h} H770" stroke="#d7dddb"/><text x="54" y="{h+5}" text-anchor="end">{fmt(ceiling*i/4,0)}</text>')
    width = 676/(len(labels)-1)
    for i, t in enumerate(labels):
        svg.append(f'<text x="{80+width*i}" y="276" text-anchor="middle">{t}</text>')
    legend = ''
    for k, (title, values) in enumerate(series):
        color = ['#12675e', '#b3432a', '#46588d'][k]
        legend += f'<b style="color:{color}">● {title}</b>'
        coords = [(80+width*i, 244-208*v/ceiling) for i, v in enumerate(values)]
        path = ' '.join(f'{x:.2f},{y:.2f}' for x,y in coords)
        svg.append(f'<polyline points="{path}" fill="none" stroke="{color}" stroke-width="3.3" stroke-linejoin="round"/>')
        for (x,y), v in zip(coords, values):
            svg.append(f'<circle cx="{x}" cy="{y}" r="5" fill="{color}" stroke="white" stroke-width="1.6"><title>{title} · {fmt(v)}</title></circle>')
    return '<figure><figcaption>'+label+'</figcaption><div class="legend">'+legend+'</div>'+''.join(svg)+'</svg></figure>'


def bars(pairs, label, maximum=100, unit='%'):
    body = ''
    for name, value in pairs:
        body += f'<div class="bar"><span>{name}</span><div><i style="width:{100*value/maximum:.2f}%"></i></div><b>{fmt(value)}{unit}</b></div>'
    return '<figure><figcaption>'+label+'</figcaption>'+body+'</figure>'


def cells(study, **kw):
    return select(rows, study=study, **kw)


def ab(labels):
    contrasts = read('contrasts')
    result = []
    for title, test, after in labels:
        r, = [v for v in contrasts if v['test'] == test and v['to'] == after]
        nums = [fmt(float(r[k]), 2) for k in ('before', 'after', 'delta_pp', 'low95', 'high95')]
        result.append([title, fmt(int(r['pairs']), 0), nums[0]+'%', nums[1]+'%', nums[2], f'{nums[3]} do {nums[4]}'])
    return table(['Porównanie', 'Pary', 'Przed', 'Po', 'Δ p.p.', '95% CI · p.p.'], result)


levels = [5, 10, 15, 20, 30]
arena = cells('arena')
tiers = [str(n) for n in range(1,11)]
arena_plot = linechart(tiers, [(f'Poziom {lv}', [rate(select(arena, level=lv, foe=t)) for t in tiers])
                               for lv in [15,30]], 'Wygrane na kolejnych stopniach areny · %')
weapons = 'longbow steppe_bow heavy_crossbow pistol arquebus'.split()
loadouts = cells('field', kit='class')
probes = read('probes')
trade = read('trade')
gear = dict(broken='Zniszczony', worn='Stan 20%', plain='Nowy', quality='Jakość ★★', upgrade='Ulepszenie +3',
            rune='Runa Żaru', forged='★★, +3, Żar i Krew')
roads = ['wolves', 'bandits', 'goblins', 'ember_shaman', 'undead_patrol', 'swamp_terror']
magic_foes = ['biala_pani', 'red_dragon', 'white_dragon']
power_table = table(['Broń bez amunicji', 'Zwykły atak', 'Potężny cios', 'Trafienia ciosu'], [
    [names[w], *[fmt(int(t['damageSum'])/int(t['n']),2) for t in parts], f"{parts[1]['hit']} / 1000"]
    for w, parts in group(probes, 'weapon').items()])
xp = read('levels')
xp_plot = linechart(list(range(1,31)), [('Suma PD do poziomu', [int(x['xpToReach'])/1000 for x in xp]),
                    ('Suma pól PD zadań', [20.98]*30)], 'Koszt osiągnięcia poziomu · tysiące PD przed premiami', 180)
ammunition = []
for k in weapons:
    d = cells('weapon', kit=k, focus='zrecznosc')
    value = next(x['value'] for x in data('items') if x['id'] == k)
    price = 3 if k in ['pistol','arquebus'] else 2 if k == 'heavy_crossbow' else 1
    ammunition.append([names[k], value, pct(rate(cells('weapon', kit=k, focus='sila'))), pct(rate(d)),
                       fmt(mean(d, 'ammo'), 2), fmt(mean(d, 'ammo') * price, 2), fmt(mean(d, 'actions'), 2)])
details = [[study[r['study']], r['cells'], *[fmt(int(r[k]),0) for k in ['n','wins','losses','timeouts']]]
           for r in read('summary')]
# Embedded observations contain no player data and need no web requests.
payload = [[r[k] for k in ['study','job','level','focus','race','kit','element','foe','distance','policy']]
           + [int(r[k]) for k in ['n','wins','actions','ammo','wear','cell']] for r in rows]

html = """<!doctype html>
<html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Arthalion · Balans rozgrywki</title>
<style>
*{box-sizing:border-box}html{scroll-padding-top:20px}body{margin:0;color:#1b303a;background:#faf9f5;font:16px/1.6 "Segoe UI",sans-serif;font-variant-numeric:tabular-nums}
main,header>div,nav>div,footer{max-width:1070px;margin:auto;padding:0 36px}
header{background:#102e36;color:#fffdf1;border-top:6px solid #d5a35b}
header>div{padding-block:46px 39px}
header p{max-width:780px;color:#d4e5e2;font-size:18px}
h1,h2{font-family:Georgia,serif;line-height:1.13;font-weight:normal;letter-spacing:-.025em}
h1{font-size:clamp(35px,5vw,62px);margin:14px 0}
h2{font-size:clamp(28px,3.8vw,40px);margin:9px 0 20px}
h3{margin:29px 0 8px;font-size:21px;line-height:1.35}p{margin:8px 0 16px;max-width:925px}li{margin:7px 0}
header small,.index{text-transform:uppercase;letter-spacing:.14em;font-size:12px;font-weight:700;color:#e9bb78}.index{color:#8f432a}
.meta{display:flex;flex-wrap:wrap;gap:16px 48px;margin:26px 0 0}.meta div{font-size:14px;color:#c5dcd9}.meta strong{display:block;color:white;font-size:27px}
nav{border-bottom:1px solid #cdd9d7;background:#f0f3f0}nav>div{display:flex;flex-wrap:wrap;gap:8px 25px;padding-block:13px;font-size:14px;font-weight:600}
a{color:#0a6057;text-underline-offset:3px}nav a{text-decoration:none}a:hover{text-decoration:underline}
section{padding:42px 0 28px;border-bottom:1px solid #ccd7d2}aside{background:#e8f1eb;border-left:4px solid #187569;padding:15px 20px;margin:21px 0}
.warn{background:#f8eae1;border-color:#ad442b}.warn b{color:#923723}
figure{margin:18px 0 12px;padding:22px;background:white;border:1px solid #d9e1dd;border-radius:8px}
figcaption{font-weight:650;font-size:17px;margin-bottom:12px}.legend{display:flex;gap:24px;flex-wrap:wrap;font-size:14px}
svg{display:block;width:100%;max-height:305px}svg text{fill:#4a6269;font-size:14px}
.bar{display:grid;grid-template-columns: minmax(155px,25%) 1fr 76px;align-items:center;font-size:14px;gap:14px;margin:9px 0}
.bar div{background:#edf1ef;height:14px}.bar i{display:block;height:100%;background:#197569}.bar b{text-align:right}
.scroll{overflow:auto;margin:17px 0 10px;border:1px solid #dce1dc;border-radius:6px;background:white}
table{width:100%;border-spacing:0;font-size:14px;line-height:1.4;text-align:right}td,th{padding:10px 12px;white-space:nowrap}th{font-size:13px;background:#1f4147;color:white;font-weight:600}tr:nth-child(even){background:#f3f6f3}
td:first-child,th:first-child{text-align:left;font-weight:600}td:first-child{color:#203b3d}
.meter{display:block;min-width:54px;padding-bottom:5px;color:var(--color);font-weight:650;background:linear-gradient(to right,var(--color) var(--v),#e2e8e5 var(--v)) bottom/100% 3px no-repeat}
.note,footer{color:#52666c;font-size:14px}.note{margin:9px 0 20px}code{color:#853622;font-family:Consolas,monospace;font-size:.95em;overflow-wrap:anywhere}
details{margin:16px 0}summary{cursor:pointer;color:#115e55;font-weight:650}
footer{padding-block:25px 55px}.filters{display:flex;flex-wrap:wrap;gap:14px;margin:14px 0}label{font-weight:600;font-size:14px}select{font:inherit;color:#134449;border:1px solid #91aaa7;border-radius:5px;padding:6px;display:block;margin-top:3px;max-width:240px;background:#fff}
#output{font-weight:650}.controls{display:flex;align-items:center;gap:12px;flex-wrap:wrap;font-size:14px}.controls button{border:1px solid #8aadaa;border-radius:5px;font:inherit;color:#134449;background:#fff;padding:6px 12px;cursor:pointer}.controls button:disabled{opacity:.5;cursor:default}#grid td:last-child{white-space:normal;text-align:left;min-width:132px}#grid th:last-child{text-align:left}#grid{max-height:540px}#grid th{position:sticky;top:0}#grid td{padding:7px 10px}#grid table{font-size:13px}
@media(max-width:680px){main,header>div,nav>div,footer{padding-left:17px;padding-right:17px}section{padding-top:29px}figure{padding:12px}.bar{grid-template-columns:119px 1fr 59px;gap:7px;font-size:12px}td,th{padding:8px}header>div{padding-block:28px}.meta{gap:12px 25px}}
@media print{body{background:white;color:#162727;font-size:10pt}nav,#explore{display:none}header{background:#153942}main,header>div{padding-inline:0}header>div{padding:20px}*{print-color-adjust:exact}h2,h3,figcaption,.index{break-after:avoid}figure,table,aside,tr{break-inside:avoid}td,th{padding:5px;font-size:8pt}.meter{min-width:31px}.scroll{overflow:visible}section{padding-block:16px}svg{max-height:220px}.note{font-size:9pt}details:not([open]){display:none}}
</style></head><body>
<header><div><small>Arthalion &nbsp; / &nbsp; analiza balansu &nbsp; · &nbsp; 14 XII 2026 &nbsp; · &nbsp; 6c0cc33</small>
<h1>Walka, rozwój i gospodarka</h1>
<p>Najpierw warto zamknąć darmowy trening Handlu i poprawić Potężny cios. Na arenie duża część trudności zależy od tego, czy gracz ulepszył sprzęt. Jedna obniżka dla wszystkich stopni byłaby zbyt duża.</p>
<div class="meta"><div><strong>373 200</strong>rozstrzygniętych walk</div><div><strong>3 772</strong>scenariusze</div><div><strong>550</strong>konfiguracji postaci</div><div><strong>0</strong>przekroczeń limitu</div></div></div></header>
<nav><div><a href="#priority">Priorytety</a><a href="#arena">Arena</a><a href="#road">Podróże</a><a href="#jobs">Profesje</a><a href="#gear">Sprzęt</a><a href="#economy">Handel</a><a href="#xp">Rozwój</a><a href="#method">Metoda</a><a href="#explore">Przeglądarka wyników</a></div></nav>
<main>
""" + f"""
<section id="priority"><div class="index">01 · Kolejność poprawek</div>
<h2>Dwie reguły można obejść już teraz</h2>
<p><strong>Handel.</strong> Przemytnik może bez upływu czasu wielokrotnie kupować i oddawać ten sam stos. Po 20 cyklach Handel z premią rasową przekracza pułap płatnych lekcji. Po 2485 cyklach sama umiejętność osiąga limit 100 punktów. <a href="#economy">Próba i propozycja poprawki</a>.</p>
<p><strong>Walka wręcz.</strong> Bez amunicji zwykły atak bronią dystansową używa słabego uderzenia zastępczego. Potężny cios omija tę regułę, bierze pełny zakres obrażeń i przebicie przedmiotu, a następnie dolicza Siłę oraz premię zdolności.</p>
{power_table}
<p class="note">Średnia utrata PZ celu na próbę, łącznie z pudłami. Najemnik 12, Siła, świadomy Wojownik Drimharów na sąsiednim polu. Po 1000 prób na komórkę, poza liczbą walk. Potężny cios zużywał 6 punktów energii i nie wymagał amunicji. <a href="results/probes.csv">Rejestr prób</a>.</p>
<aside class="warn"><b>Poprawka o wysokim priorytecie.</b> W <code>CanUseAbility</code> odrzuć ofensywne zdolności typu <code>melee</code> przy broni dystansowej, chyba że dana zdolność jawnie obsługuje uderzenie zastępcze. Sprawdź również Szarżę, Cios kata i zdolności przemytnika. Test regresji powinien potwierdzić odmowę bez straty energii i tury oraz zachować zwykły atak bez amunicji.</aside>
<p class="note">Ścieżka w kodzie · <code>GameCombat.cs</code> 145–152, 187–205, 786–837, 1069–1085. Interfejs <code>UIContext.cs</code> 452–454 sprawdza tę samą funkcję.</p>
<p><strong>Następne w kolejce</strong> są Patrol umarłych na początku gry, skalowanie grup w amfiteatrze i przewaga arkebuza w rękach zręcznego tropiciela. Poniżej podaję wyniki testów alternatywnych parametrów. Żaden wariant nie został zapisany w danych gry.</p></section>

<section id="arena"><div class="index">02 · Amfiteatr w Kaldornie</div><h2>Poziom 30 utrudnia powrót na arenę</h2>
{arena_plot}
{heat(arena, 'level','foe', {i:'Poz. '+str(i) for i in levels},{i:i for i in tiers},'Stopień →')}
<p class="note">Po 1120 walk na komórkę. Każdy stopień badano niezależnie, przy pełnych zasobach i zestawie profesji. Kolory odróżniają wyniki poniżej 35%, od 35 do poniżej 65% i od 65%. Są to progi wizualne.</p>
<p>Na poziomie 15 najostrzejszy spadek następuje między Płomieniem Tigarusa a Mistrzem Areny, z 80,4% do 17,9%. Na poziomie 30 już wataha na stopniu 2 wygrywa niemal wszystkie starcia. Od poziomu 15 zestaw sprzętu w tym badaniu pozostaje taki sam.</p>
<p>Wataha ma łącznie <strong>250 → 591 PZ</strong> między poziomami gracza 15 i 30. Suma zakresów trzech podstawowych ataków rośnie z 28–68 do 68–152 przed celnością i ochroną. Wpisowe rośnie z 50 do 80 talorów. Przy 2,8% zwycięstw oczekiwany bilans próby na poziomie 30 wynosi około <strong>−75,5 tal.</strong> przed leczeniem i naprawami. Wzór to wpisowe × (2 × szansa wygranej − 1).</p>
<h3>Co zmienia wyposażenie, a co poziom przeciwników</h3>
{table(['Poz. 30','Wataha · 2','Królowa · 6','Mchobrody · 7','Kapłan · 9','Mistrz · 10'],[[label]+[pct(rate(cells('tuning',level=30,foe=t,kit=k,policy=p))) for t in [2,6,7,9,10]] for k,p,label in [('class','live','Zestaw profesji'),('plus','live','Ulepszenia i runy'),('class','soft','Wolniejsze skalowanie'),('plus','soft','Obie zmiany')]])}
<p class="note">Druga, niezależna seria. W obrębie niej warianty korzystają z tych samych ziaren. Zestaw ulepszony ma +3 na wszystkich częściach, Żar i Krew na broni, Życie na każdej części obronnej. Zmienione skalowanie odejmuje 3 poziomy przeciwników dla gracza na 20 i 9 dla gracza na 30. Wpisowe w eksperymencie nie ulega zmianie.</p>
{ab([('Wataha · 30 · sprzęt','arena 30/2 gear','plus'),('Wataha · 30 · poziom wrogów','arena 30/2 class','soft'),('Mistrz · 30 · poziom wrogów','arena 30/10 class','soft')])}
<aside><b>Proponowany kolejny test.</b> Powyżej 15 poziomu sprawdź przyrost 0,7 poziomu wroga na awans dla stopni 2 i 6 oraz 0,8 dla 7 i 10. Utrzymaj obecny stopień 9 jako kontrolę. Przy przyroście 0,4 ulepszony ekwipunek dawał 100% na watasze i 73,5% w finale. Na tak duże ułatwienie wskazują tylko słabsze zestawy. Przed zmianą cen warto sprawdzić, z jakim sprzętem gracze faktycznie zapisują się do walki.</aside>
<p class="note"><code>GameArena.cs</code> 49–174, 316–380, 511–638 · <a href="results/arena.csv">Poziomy wrogów, stawki i nagrody</a></p></section>

<section id="road"><div class="index">03 · Spotkania w drodze</div><h2>Na początku gry liczy się skład grupy</h2>
{heat(cells('road'),'foe','level',{k:names[k] for k in roads},{k:'Poz. '+str(k) for k in [1,3,5]},'Spotkanie')}
<p class="note">700 walk na komórkę. Wygenerowane mapy i losowane składy z pierwszego biomu na liście spotkania. Poziomy 1 i 3 mają sprzęt startowy, poziom 5 zestaw profesji. Wynik warunkowy po rozpoczęciu walki. Wybór trasy i unik nie są losowane.</p>
<p>W Galithii Patrol umarłych ma minimalne zagrożenie 0, wagę 4, gwarantowanego łucznika i łącznie 3–5 wrogów. W pierwszej serii na poziomie 1 kapłan wygrywał 68%, guślarz 65%, pozostałe profesje 1–6%. Na otwartym polu cztery proste próby pierwszego poziomu dały razem 99,5%. Sam test słabych pojedynczych wrogów ukryłby ten problem.</p>
{ab([('Patrol · poziom 1','patrol 1','small'),('Patrol · poziom 3','patrol 3','small')])}
<p>W osobnej próbie <strong>2–3 zamiast 3–5</strong> z tym samym gwarantowanym łucznikiem przemytnik na poziomie 1 uzyskał 21,3%, alchemik 28,7%, a guślarz 92,7%. Proponuję wariant 2–3 do poziomu 3 na trasach o zagrożeniu poniżej 0,2. Na trudniejszych trasach można zostawić obecny skład i wcześniej zapowiedzieć patrol. Podział według trasy wymaga jeszcze testu.</p>
<p class="note"><code>GameTravel.cs</code> 893–920 i 1168–1183 · <code>GameWorld.cs</code> 1246–1289 i 1324–1388 · <code>encounters.json</code></p></section>
<section id="jobs"><div class="index">04 · Rozwój postaci</div><h2>Najemnik wygrywa siłą, mag zyskuje na Woli</h2>
{heat(loadouts,'job','focus',jobs,focus)}
<p class="note">Po 2000 walk na komórkę. Człowiek, teren, sprzęt profesji, poziomy 5, 10, 15, 20 i 30 z równą wagą. Profil obejmuje też drugą cechę startową. Wybór przeciwników jest wspólny dla profesji na danym poziomie.</p>
<p>Najemnik z priorytetem Siły osiągnął 97,9%. Przemytnik zachowuje ponad 87% na trzech profilach fizycznych. Kapłan i guślarz z priorytetem Woli osiągają około 89%, ale tracą dużo skuteczności przy innych przydziałach. Wola zasila jednocześnie moc, pojemność energii, regenerację i ochronę przed Piętnem. Przed osłabieniem którejkolwiek profesji warto rozdzielić jej premie od wpływu broni i wybranych akcji.</p>
<h3>Te same postacie w trzech zestawach</h3>
{heat(cells('field',level='5 10 15 20 30'),'job','kit',jobs,dict(start='Początkowy',**{'class':'Profesji'},common='Wspólny młot'))}
<p class="note">8000 prób na komórkę. Ekwipunek wspólny to młot dwuręczny oraz taka sama jak w zestawie profesji ochrona tułowia, głowy i nóg. Nie wyrównano cen. Część zdolności z wymogiem broni przestaje działać.</p>
<p>Wymiana startowego zestawu na sprzęt profesji daje najemnikowi +56,15 p.p., kowalowi +55,62, a kapłanowi +12,19. Młot podnosi średni wynik kapłana z 53,6 do 73,4%. Ma znaczenie po wyczerpaniu energii i przy odporności na ogień. W próbie magów zabrakło oszczędzania energii i zmiany żywiołu, a słabe profile Woli ważą tu aż ¾. Wynik nie dowodzi ogólnej przewagi młota nad kosturem.</p>
<h3>Wrażliwość na zestaw wrogów</h3>
{heat(loadouts,'job','level',jobs,{l:'Poz. '+str(l) for l in levels})}
<p class="note">1600 prób na komórkę. W każdej kolumnie jest inna czwórka spotkań. Nie można czytać tego wykresu jako efektu samego awansu.</p>
<p>Na poziomie 10 postacie testowe pokonują górskiego trolla w 96,0% prób, a plugawego w 44,6%. Ten drugi ma 156 PZ, obuchowe obrażenia 16–28 i Odrost za bazowe 15 PZ. Na poziomie 15 Licz daje 97,1% zwycięstw, Pożeracz Dusz 54,6%, Biała Pani 22,0%. Dla Białej Pani odsetek rośnie do 40,4% na 20. poziomie. Wskazówka o podatności na ogień przed spotkaniem może być skuteczniejsza niż zmiana PZ wszystkich bossów.</p>
<h3>Pierwsze decyzje i przewaga dystansu</h3>
{table(['Profesja','Podst. · 7 pól','Aktywne · 1 pole','Aktywne · 7 pól','Wróg czujny · 7','Mikstury · 7'],[[name]+[pct(rate(cells('opening',job=j,policy=p,distance=d))) for p,d in [('basic',7),('active',1),('active',7),('alert',7),('supplies',7)]] for j,name in jobs.items()])}
<p class="note">Poziom 10, Zręczność, 400 prób na komórkę. Tryb podstawowy używa ruchu i zwykłych ataków. Aktywny dodaje rotację oraz zejście z sygnalizowanego pola. Czujność i mikstury są osobnymi zmianami w stosunku do aktywnego trybu.</p>
<p>Tropiciel zyskuje 17,5 p.p. przy otwarciu z siedmiu pól zamiast jednego. Dwie dostępne mikstury leczące, używane przy ≤45% PZ, pomagają szczególnie alchemikowi (+22,75 p.p., 95% CI od +18,92 do +26,58). Zużywa średnio 1,28 sztuki o wartości bazowej 38,4 tal. na walkę. Brak mikstur, bomb z plecaka i przygotowania przed walką w próbie głównej zaniża przydatność tej profesji.</p>
<details><summary>Rasy i żywioły · rozkład wyników</summary>
{heat(cells('race'),'job','race',jobs,{k:names[k] for k in ['human','elf','halfelf','dwarf','gnome','drimhar']})}
<p class="note">Poziom 1, profil Zręczności, start w odległości 4 pól, 300 prób na komórkę. Bandyta, dwa wilki i niedźwiedź. Drimhar ma średnio 89,9%, człowiek 82,1%, gnom 81,3%. Różnice zawierają też dopasowanie startowych ubrań. Późniejszych ograniczeń podróży i ekwipunku tutaj nie ma.</p>
{table(['Mag · cel',*elements.values()],[[jobs[j]+' · '+names[m]]+[pct(rate(cells('magic',job=j,foe=m,element=e))) for e in elements] for j in ['priest','wildmage'] for m in magic_foes])}
<p>Po 150 prób na komórkę, poziom 15, Wola, Czas Roztopów sprzyjający wodzie. Czerwony smok ma 90% odporności na ogień, biały 100% na lód w danych i podatność 35% na ogień. Oba progi odporności zerują właściwy typ obrażeń. Automat ponawia nieefektywne ataki. Trzy łatwiejsze cele z tej samej serii są dostępne w przeglądarce.</p>
<p>Guślarz lodu kończył sześć rodzajów walk ze średnią sumą Piętna 79,2, guślarz ognia 55,4. To łączy koszt zaklęć i czas walki. Piętno oraz herezja resetują się między próbami, więc koszt długiej wyprawy pozostaje poza estymacją.</p></details>
</section>
<section id="gear"><div class="index">05 · Broń i wyposażenie</div><h2>Największa przewaga dystansowa zależy od Zręczności</h2>
{table(['Tropiciel · 12','Wartość','Siła','Zręczność','Szt. amunicji','Tal. amunicji','Akcje'],ammunition)}
<p class="note">1200 walk na broń i profil. Ostatnie trzy kolumny dotyczą Zręczności i obejmują też porażki. Cena amunicji to zużycie × wartość bazowa 1/2/3 tal., bez marży i dostępności. Pistolet w badaniu nie ma tarczy.</p>
<p>Przy Zręczności arkebuz uzyskał o 47,33 p.p. więcej wygranych od łuku stepowego (95% CI od +46,11 do +48,55). Na 1200 par było 568 dodatkowych zwycięstw i ani jednej utraconej wygranej. Przy Sile różnica spada do 17,7 p.p. Broń mechaniczna dostaje wyższą bazę i przebicie oraz zachowuje koszt zwykłego strzału 100. W kodzie nie ma odrębnej akcji przeładowania. Łuki rosną z Siłą, a ich kara w zwarciu jest o 10 pkt proc. wyższa. Cena i dostępność pozostają istotną przeciwwagą.</p>
{ab([('Arkebuz · cały panel','ranged overall','lower'),('Arkebuz · Biała Pani','ranged biala_pani','lower')])}
<p><strong>Wariant testowy</strong> zmienia obrażenia z 13–24 na 11–21 i przebicie z 50% na 40%. Zwiększa zużycie amunicji z 7,48 do 9,07 na walkę. Aż 67 z 77 utraconych wygranych przypada na Białą Panią. Proponuję najpierw sprawdzić samą zmianę przebicia lub 115 taktów za strzał, w tym koszt zdolności wielostrzałowych. Nie łączyłbym tych zmian w pierwszej iteracji.</p>
<h3>Stan miecza, ulepszenia i runy</h3>
{bars([(name,rate(cells('forge',kit=k))) for k,name in gear.items()], 'Najemnik 12 · zwycięstwa z mieczem z Czerwonej Stali')}
<p class="note">Po 2400 walk na wariant, bez tarczy, stała zbroja, dwa profile i sześciu wrogów. Warianty inne niż ostatni zmieniają po jednej właściwości nowego miecza. Zakres wrogów jak w próbie tropiciela.</p>
<p>Runa Żaru daje +9,00 p.p., samo +3 daje +7,96 p.p., a jakość ★★ +5,83 p.p. Różnica między pierwszymi dwiema premiami jest zbyt mała, by polecać jedną bez porównania kosztów. Przeciw Białej Pani pełen zestaw podnosi wynik z 4,75 do 56,75%. Na zniszczonej broni wynik całego panelu nadal wynosi 44,0%. Warto pokazać w interfejsie dokładny ubytek mocy przy 25% i 0% trwałości.</p>
<aside><b>Daleki rzut działa tylko na część rzutów.</b> Alchemik po wybraniu talentu przy awansie dostaje +2 pola. Na 6 polach Ogień Alchemiczny z plecaka działa, a zdolność Fiolka kwasu zgłasza zasięg 5. Wspólny sposób wyliczania zasięgu dla gracza w <code>ThrowItem</code>, <code>CanUseAbility</code> i podglądzie celowania albo dopisek „tylko przedmioty z plecaka” rozwiązałby rozbieżność. Nie rozszerzać przy tym automatycznie zasięgu Salwy.</aside>
<p class="note"><code>Stats.cs</code> 44–91 i 193–208 · <code>GameCombat.cs</code> 786–837, 1085–1109, 1308–1329 · <code>GameActions.cs</code> 1024–1041 · <code>GameRoot.cs</code> 385–386</p></section>

<section id="economy"><div class="index">06 · Gospodarka</div><h2>Darmowa praktyka handlowa jest powtarzalna</h2>
<p>Przylesie, ziarno 1, człowiek przemytnik z +4 do Ogłady i +4 do Siły. Kowal miał 35 strzał, gracz 60 talorów. Kupno 30 sztuk po 1 talorze i natychmiastowy zwrot całego stosu odbudowują obie kasy i oba stany magazynowe. Po każdym obrocie sprawdziłem saldo, liczbę strzał i zegar. <b>Do limitu 100 wystarczyło 2485 cykli. Zegar pozostał na 08:00.</b></p>
{bars([(f'{i} cykli',float(trade[i]['trade'])) for i in [0,10,20,50,100,500,2485]],'Zapisana wartość Handlu · bez pięciu punktów premii człowieka',100,'')}
<p>Próg treningu wynosi 2 + Handel/4, więc nawet przy 100 pkt próg to 27 talorów. Każda strona obrotu za 30 spełnia warunek. Ceny jednostkowe mają minimum 1, a ograniczenie skupu do 75% omija surowy skup ≤1. Po 20 obrotach z premią rasową postać ma 50,38 i przekracza pułap płatnych lekcji.</p>
<aside class="warn"><b>Najpierw poprawić przyznawanie praktyki.</b> Zliczać raz na dostawę i sprzedawcę przepływ netto danego towaru. Odkup lub zwrot tej samej partii powinien zużywać zapisany limit bez nowej praktyki. Po pierwszej parze kolejne 99 identycznych obrotów ma dawać 0 przyrostu, a sprzedaż 30 świeżo wykonanych strzał nowemu kupcowi powinna nadal uczyć. Samo podniesienie progu do 31 nie wystarczy przy większych stosach.</aside>
<h3>Zamówienia portowe i różnice cen</h3>
<p>W przygotowanym aktywnym zamówieniu na trzy srebrne pierścienie wystarczył jeden. Przy mnożniku 0,6 kupiec na targu w Atelbornie płacił 41 i odsprzedawał pierścień za 36. Trzy cykle dały <b>+15 tal.</b> oraz wyczerpały zamówienie. Czwarty przyniósł −9. Premia jest ograniczona liczbą sztuk i czasem. Propozycja do sprawdzenia to usuwanie z półki towaru przekazanego w ramach zlecenia. Zwykła nadwyżka nadal powinna trafić na półkę.</p>
<p>U tego samego kupca w skanie zwykłych pozycji nie ma dodatniej marży przy niezmienionym profilu. W 550 ofertach bez waluty specjalnej znalazło się 14 zwrotów bez straty przy profilu podstawowym i 43 przy eksperckim. Handel między sklepami w Atelbornie rzeczywiście dał +1 na pawęży (105 → 106). Próba zakładała osobny portfel 300 tal. i wyczerpywała zapas. To ograniczona okazja.</p>
<p>Największa teoretyczna różnica w profilu eksperckim to liść wierzby za 288 u Tobiasza i skup za 364 u Rena. Oferta ma 6% szansy, wymaga odpowiedniego jarmarku i historii wozu. Porównanie cenników przy wspólnych warunkach pomija koszt podróży, sezon, faktyczną reputację obu krain i dostęp do towaru. Nie zaliczam tej różnicy do potwierdzonego zysku.</p>
<p class="note"><a href="results/trade.csv">Historia 2485 cykli</a> · <a href="results/port.csv">Zamówienie</a> · <a href="results/market.csv">Cenniki</a> · <code>GameEconomy.cs</code> 102–170, 336–417 · <code>GameRoadEvents.cs</code> 341–405</p>
<h3>Co opłaca się wytwarzać na sprzedaż</h3>
{table(['Wyrób · profil ekspercki','Minuty','Szansa','Skup/szt.','Względem bazy','Zamiast sprzedaży składników'], [[names[r['product']],r['minutes'],fmt(100*float(r['success']))+'%',r['unitSell'],fmt(float(r['netExpected']),2),fmt(float(r['netVsResale']),2)] for r in read('recipes') if r['profile']=='expert' and r['id'] in ['healing_potion','f_crossbow','f_steel_sword','f_red_plate','thunder_oil','luck_elixir','f_wyvern_jacket']])}
<p>Ostatnia kolumna to oczekiwany zysk przy najlepszej dostępnej <em>w cennikach</em> cenie skupu produktu względem sprzedaży jego składników. Uwzględnia zużyte i zwrócone fiolki oraz prawdopodobieństwo porażki. Przedostatnia wycenia materiały według wartości bazowej. Różnica jest istotna dla stalowego miecza. Przerobienie posiadanych materiałów daje +9, wycena po wartości bazowej daje −23.</p>
<p>Na progu 70 umiejętności eksperta 12 z 79 wyrobów alchemicznych przegrywa finansowo ze sprzedażą składników. Olej Gromowy ma tylko 57,5% szansy udania, próba trwa 95 minut. Jego zastosowanie bojowe może uzasadniać koszt. Dla gospodarki nastawionej na produkcję proponuję próbę z premią +10 p.p. dla drogich receptur przy umiejętności ≥ próg + 5. Przy tej samej wycenie zmniejszy stratę oleju o ok. 33 tal., ale jej nie zlikwiduje.</p>
<p><strong>Paradoks reputacji.</strong> Zmiana reputacji z 10 do 40 obniża maksymalny skup zbroi z Czerwonej Stali z 577 do 490. Spada lokalna cena zakupu, od której obliczany jest limit skupu. Z 74 opłacalnych receptur względem cen bazowych zostaje 48. Warto rozdzielić upust od wyceny łupu i po zmianie ponownie sprawdzić wszystkie pętle odsprzedaży.</p>
<p class="note">Przeskanowano 161 receptur w trzech profilach. Przy umiejętności 70 dostępnych według trudności jest 156. Znajomość przepisu, pozyskanie rzadkich składników, wypłacalność wielu kupców, jedzenie i realny koszt czasu są poza modelem marży. <a href="results/recipes.csv">Wszystkie wyceny</a></p></section>

<section id="xp"><div class="index">07 · Krzywa doświadczenia</div><h2>Ostatnie dziesięć poziomów kosztuje 114 503 PD</h2>
{xp_plot}
{table(['Poziom','Łącznie PD','Do kolejnego','Wpisowe za 10 walk','PD areny · człowiek'],[[r['level']]+[fmt(int(r[k]),0) if r[k]!='0' or k!='xpNext' else 'limit' for k in ['xpToReach','xpNext','entryFees','humanArenaXp']] for r in xp if int(r['level']) in [1,5,10,15,20,25,30]])}
<p>Pola <code>xp</code> w 37 definicjach zadań sumują się do 20 980 PD, a <code>gold</code> do 4565 talorów. Sama taka pula bez premii wystarcza do poziomu 13. Poziom 20 wymaga 61 076, a 30 aż 175 579 PD. Ostatnie dziesięć poziomów to 65,2% całego kosztu. Tabela areny zakłada komplet pierwszych zwycięstw przy stałym poziomie, z premią rasową człowieka i bez Weterana.</p>
<p>Nie jest to prognoza końca fabuły. Skrypty, odkrycia, walki, aktywności dodatkowe i kontrakty dają kolejne PD. Część nagród może się wykluczać. W istniejących testach kontraktów najwyższy poziom odnawialnych celów wyniósł 13. Jeśli poziomy 21–30 mają być częścią głównej ścieżki, warto zmierzyć medianę PD na godzinę po poziomie 20. Test obniżki kosztów samych przejść 20→30 o 15% ograniczyłby brakującą pulę do około 97 328 PD. Bez danych z kampanii zostawiłbym obecną krzywą.</p>
<p class="note"><code>Game.cs</code> 435–497 · <code>GameScript.cs</code> 706–722 · <code>GameContracts.cs</code> 390–490 · <a href="results/levels.csv">Pełna krzywa</a></p></section>
<section id="method"><div class="index">08 · Metoda i ograniczenia</div><h2>Jak odtworzyć wynik i czego z niego nie wnioskować</h2>
<p>Samodzielny projekt .NET 8 kompiluje wszystkie 54 pliki rdzenia Arthalion bez zmian. Ładuje 27 JSON-ów przez GameDB. Wywołuje m.in. NewGame, GainXp, RaiseAttribute, Equip, TrainSkill, TryMove, UseAbility, ShootAt, StartEncounterBattle i ArenaStartTier. Silnik rozstrzyga akcje, zachowanie wrogów, stany, regenerację, łupy i śmierć. Warianty eksperymentalne zmieniają tylko obiekty w pamięci symulatora.</p>
{table(['Seria','Scenariusze','Próby','Wygrane','Porażki','Limit'],details)}
<p>346 900 walk korzystało z bieżących parametrów, w tym grupy kontrolne. 26 300 miało testowe skalowanie, liczebność lub statystyki. Łącznie 234 289 wygranych i 138 911 porażek w 6 900 002 decyzjach. Zbiorczy udział wygranych zależy od arbitralnych wag i nie opisuje szans typowego gracza.</p>
<ol>
<li><strong>Konfiguracja.</strong> Poziomy 1, 3, 5, 10, 12, 15, 20 i 30 w różnych seriach. Człowiek z Ligortu poza próbą rasową, podstawowy żywioł ogień poza próbą żywiołów. W kreatorze po +4 na dwie cechy. Pary w kolejności priorytetu to Siła i Zręczność, Zręczność i Kondycja, Kondycja i Siła, Wola i Zręczność. Awanse do pierwszej cechy aż do limitu 30, dalej do drugiej. Pełny stan zasobów, bez Piętna. Rotacja i kolejność talentów są jawne w kodzie.</li>
<li><strong>Praktyka.</strong> Na każdy przebyty poziom 30 ćwiczeń broni, 9 magii lub 5 alchemii ze zmienną trudnością i oryginalnym TrainSkill. To założony budżet. Niektórzy bohaterowie mają niewydane punkty talentów. Standardowe zestawy nie mają biżuterii, gwiazdek, run ani ulepszeń. Nie symulowano zdobywania i kupowania zestawów, więc nie są równoważne cenowo.</li>
<li><strong>Pole.</strong> Płaska mapa 27 × 21, południe dnia startowego. Dystans sześciu pól w głównej serii. Gracz wykonuje pierwszą akcję. Świadomość przeciwnika, odległość i dostępność mikstur zmieniano oddzielnie. Wyprawy używają generatora spotkań, arena własnej mapy i przeciwników. Ustawiono dostęp do badanego stopnia i wpisowe. Nie symulowano dojścia do niego po poprzednich porażkach.</li>
<li><strong>Automat.</strong> Zna pozycję najbliższego wroga podczas marszu, strzela po uzyskaniu widoczności. Używa stałej listy zdolności, może ominąć zapowiedziane zagrożenie. Nie optymalizuje oporu żywiołów, celu strategicznego, skradania, zmiany wyposażenia, ucieczki, pułapek, towarzyszy, zaklęć wsparcia i zapasów. Część efektów może działać lepiej w rękach człowieka. Nie testowano wszystkich 134 definicji istot ani wszystkich 173 zdolności.</li>
<li><strong>Koniec próby.</strong> Śmierć gracza, brak żywych wrogów lub wynik przyznany przez arenę. Limit 150 decyzji gracza. Brak kontynuacji po zwycięstwie, więc późniejsza śmierć od zatrucia nie zmienia wyniku. Nie ma strat kolejnej wyprawy, powrotów ze świata umarłych ani kumulacji długu i herezji. Testy gospodarki są wydzielone.</li>
<li><strong>Niepewność.</strong> Losowania w obrębie porównania startują od tych samych ziaren. Po różnych decyzjach kolejność losowań może się rozejść. Dla każdej pary liczono różnicę wskaźników zwycięstwa, łącząc powtórzenia współdzielące ziarno przed estymacją wariancji w blokach. Przedziały 95% to przybliżenie normalne ±1,96 błędu standardowego, bez poprawki na wiele porównań. Opisują wyłącznie losowość dla ustalonego panelu. Przy 100 próbach na pojedynczą konfigurację i wyniku blisko 50% typowy margines to ok. 10 p.p. Zera i 100% są obserwacjami, nie gwarancjami.</li>
</ol>
<p class="note"><a href="README.md">Instrukcja uruchomienia</a> · <a href="Mechaniki.md">Mapa mechanik</a> · <a href="results/contrasts.csv">Przedziały i różnice</a> · <a href="results/builds.csv">Konfiguracje</a> · <a href="results/cells.csv">Scenariusze</a> · <a href="results/trials.csv.gz">Wszystkie walki</a></p></section>
""" + """
<section id="explore"><div class="index">09 · Dane szczegółowe</div><h2>Sprawdź wybraną konfigurację</h2>
<p class="note">Zmiana serii zeruje filtry. Na stronie mieści się 100 wierszy. Podsumowanie obejmuje cały wybór. Numer w pierwszej kolumnie służy do odtworzenia walki w trybie <code>trace</code>.</p>
<div class="filters" id="filters"></div><p id="output" aria-live="polite"></p>
<div class="controls"><button id="clear">Wyczyść filtry</button><button id="prev">← Wstecz</button><span id="page"></span><button id="next">Dalej →</button></div>
<div class="scroll" id="grid"><table><thead><tr><th>Nr</th><th>Profesja</th><th>Poz.</th><th>Profil</th><th>Zestaw</th><th>Wróg</th><th>Próby</th><th>Wygrane</th><th>Akcje</th><th>Wariant</th></tr></thead><tbody></tbody></table></div></section>
</main><footer>Arthalion · przegląd 6c0cc33 · Dane i wykresy działają lokalnie. Odsyłacze do plików wymagają folderu projektu Balance.</footer>
<script>
const [records,studies,jobs,focuses,enemy,elements] = EMBED;
const kits = {start:'Start',class:'Profesji',common:'Młot',plus:'Ulepszony',plain:'Nowy',worn:'Stan 20%',broken:'Zniszczony',quality:'Jakość ★★',upgrade:'+3',rune:'Żar',forged:'Pełny'};
const rules = {active:'Aktywne',basic:'Podstawowe',alert:'Czujność',supplies:'Mikstury',live:'Kontrola',small:'Mniejszy patrol',lower:'Słabszy arkebuz',soft:'Łagodniejsze skalowanie'};
const names=['Seria','Profesja','Poziom','Profil','Rasa','Sprzęt','Żywioł','Przeciwnik','Dystans','Wariant'];
const dictionaries=[studies,jobs,{},focuses,enemy,{...enemy,...kits},elements,{}, {},rules];
function label(i,k){
 if(i===7) return k.split('+').map(v=>enemy[v]||v).join(' + ');
 if(i===8 && k==='0') return 'Z mapy';
 return dictionaries[i][k] || k;
}
const filters = document.getElementById('filters');
const selects=names.map((n,i)=>{
 const l=document.createElement('label'), s=document.createElement('select');
 l.textContent=n;l.append(s);filters.append(l);
 s.onchange=()=>{if(!i) reset(); draw()}; return s;
});
for(const k of Object.keys(studies)) selects[0].add(new Option(studies[k],k));
selects[0].value='arena';
function reset(){
 const base=records.filter(r=>r[0]===selects[0].value);
 for(let i=1;i<names.length;i++){
  const s=selects[i];s.replaceChildren(new Option('Wszystkie',''));
  const opts=[...new Set(base.map(r=>r[i]))];
  for(const k of opts) s.add(new Option(label(i,k),k));
  if(opts.length===1) s.value=opts[0];
 }
}
let offset=0;
const prevBtn=document.getElementById('prev'),nextBtn=document.getElementById('next');
document.getElementById('clear').onclick=()=>{reset(); draw()};
prevBtn.onclick=()=>draw(offset-100);
nextBtn.onclick=()=>draw(offset+100);
function draw(start=0){
 offset=start;
 const d=records.filter(r=>selects.every((s,i)=>!s.value || s.value===r[i]));
 const sum=i=>d.reduce((acc,r)=>acc+r[i],0), n=sum(10), w=sum(11);
 const f=v=>v.toLocaleString('pl-PL',{maximumFractionDigits:2});
 document.getElementById('output').textContent=n ? d.length+' scen. · '+f(w)+' / '+f(n)+' wygranych ('+f(w/n*100)+'%) · średnio '+f(sum(12)/n)+' akcji i '+f(sum(13)/n)+' szt. amunicji' : 'Brak takiego połączenia. Zmień filtr.';
 const tbody=document.querySelector('#grid tbody');tbody.replaceChildren();
 prevBtn.disabled=offset===0;nextBtn.disabled=offset+100>=d.length;
 document.getElementById('page').textContent=d.length ? (offset+1)+'–'+Math.min(offset+100,d.length)+' z '+d.length : '0 wyników';
 document.getElementById('grid').scrollTop=0;
 for(const r of d.slice(offset,offset+100)){
  const tr=tbody.insertRow();
  for(const v of [r[15],label(1,r[1]),r[2],label(3,r[3]),label(5,r[5]),label(7,r[7]),r[10],f(100*r[11]/r[10])+'%',f(r[12]/r[10]),[label(9,r[9]),label(4,r[4]),...(['priest','wildmage'].includes(r[1])?[label(6,r[6])]:[]),label(8,r[8])].join(' · ')]) tr.insertCell().textContent=v;
 }
}
reset();draw();
</script></body></html>"""
labels = {k: v for k,v in names.items() if any(k in r['foe'].split('+') or k in (r['race'], r['kit']) for r in rows)}
embedded = json.dumps([payload, study, jobs, focus, labels, elements], ensure_ascii=False, separators=(',',':')).replace('<', r'\u003c')
if total(rows, 'n') != 373200 or total(rows, 'wins') != 234289:
    raise ValueError('This is a dated report. Revise the interpretation before publishing new results.')
(HERE / 'Raport.html').write_text(html.replace('EMBED', embedded), encoding='utf-8')
