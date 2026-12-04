from common import write, clean

# ---------------- statusy ----------------
S = []
def st(id, name, desc, color, good=False, dot=0, dotType=None, hot=0, stun=False, root=False, stealth=False, fear=False, mods=None, stack=False, travel=None, scaleModsWithPower=None):
    S.append(clean({"id":id,"name":name,"desc":desc,"color":color,"good":good,"dot":dot,"dotType":dotType,"hot":hot,"stun":stun,"root":root,"stealth":stealth,"fear":fear,"mods":mods or {},"stack":stack,"travel":travel,"scaleModsWithPower":scaleModsWithPower}))
st("bleed","Krwawienie","Rana broczy krwią, dopóki nie zakrzepnie – kolejne rany się sumują. Bandaż albo maść z szarzycy tamuje krwawienie od razu.","#c02020",dot=2,dotType="bleed",stack=True,travel="keep")
st("poison","Zatrucie","Trucizna długo sączy się w żyłach, a kolejne dawki się sumują. Napar z Szarzycy osłabia zatrucie, Odtrutka usuwa je całkiem.","#7ac040",dot=1,dotType="poison",stack=True,travel="keep")
st("burning","Podpalenie","Płonie!","#ff7a20",dot=3,dotType="fire")
st("chill","Szron","Ruchy spowalnia chłód.","#a0e0ff",mods={"speed":-20})
st("frozen","Wychłodzenie","Zesztywniałe od mrozu ciało.","#80d0ff",mods={"speed":-40,"evasion":-6})
st("stun","Ogłuszenie","Traci turę.","#ffff80",stun=True)
st("paralyze","Paraliż","Nie może się ruszać ani działać.","#e0e0ff",stun=True)
st("sleep","Sen","Śpi głęboko. Obrażenia budzą.","#9090ff",stun=True)
st("root","Unieruchomienie","Nie może się przemieszczać.","#a07040",root=True)
st("slow","Spowolnienie","Porusza się wolniej.","#a0a0c0",mods={"speed":-30})
st("wrist_injury","Uraz nadgarstka","Przygnieciony nadgarstek utrudnia celne ataki. Bandaż łagodzi uraz.","#c18d70",mods={"acc":-10},travel="keep")
st("weakened","Osłabienie","Dusza wróciła z Ostatniej Podróży, ale ciało jest słabe.","#a090b0",mods={"dmg":-0.25,"acc":-10,"evasion":-5},travel="keep")
st("fear","Strach","Drży ze strachu.","#c0a0ff",fear=True,mods={"acc":-15,"dmg":-0.15})
st("pack_call","Zew stada","Wycie wilka-towarzysza dodaje ci zapału.","#c8d0e0",good=True,mods={"dmg":0.1})
st("bear_roar","Ryk niedźwiedzia","Ogłuszający ryk wybija z rytmu.","#a07850",mods={"acc":-5})
st("bear_roar_2","Ryk niedźwiedzia","Ogłuszający ryk wybija z rytmu.","#a07850",mods={"acc":-10})
st("blind","Oślepienie","Prawie nic nie widzi.","#e0e0e0",mods={"acc":-30,"sight":-5})
st("drown","Topiel","Woda wypełnia płuca.","#3070e0",dot=3,dotType="water",mods={"speed":-10})
st("shocked","Porażenie","Mięśnie drgają od wyładowań.","#ffff40",dot=1,dotType="air",mods={"acc":-10,"evasion":-5},scaleModsWithPower=True)
st("corroded","Korozja","Pancerz przeżarty kwasem.","#a0a040",mods={"armor":-2},travel="keep",scaleModsWithPower=True)
st("confused","Dezorientacja","Świat wiruje.","#d080ff",mods={"acc":-12,"evasion":-10})
st("hallucination","Halucynacje","Widzi rzeczy, których nie ma.","#ff80ff",mods={"acc":-10,"sight":-2,"wola":-1})
st("spores","Zarodniki","Zarodniki Mykari kiełkują w ciele.","#80a060",dot=1,dotType="poison",stack=True,travel="keep")
st("cursed","Klątwa","Ciąży nad nim złe przeznaczenie.","#8040a0",mods={"dmg":-0.15,"resist_death":-0.2},travel="keep")
st("marked","Oznaczony","Łowca zna każdy jego krok.","#ff4040",mods={"evasion":-12,"armor":-1})
st("stealth","Skradanie","Poruszasz się w cieniu. Wrogowie widzą cię z mniejszej odległości.","#606080",good=True,stealth=True)
# dary i znaki ołtarzy Kainera (Game.KainerPray / KainerBlood) – działanie liczone w kodzie, mody tylko proste
st("grave_chill","Chłód grobu","Kainer przyjął modlitwę. Martwi nie czują od ciebie ciepła życia, a strach nie ma do ciebie dostępu.","#9a7cc8",good=True,mods={"resist_death":0.3},travel="elapse")
st("kainer_grace","Łaska Kainera","Krew przyjęta na ołtarzu wraca do ciebie z każdym ciosem. Kultyści biorą cię za swojego.","#8a3aa0",good=True,travel="elapse")
st("grave_scent","Woń grobu","Czuć od ciebie ołtarz Kainera – kapłani, strażnicy i inkwizytorzy to wyczują. Zmyje ją woda święcona albo czas spędzony z dala od ludzi.","#5a4a6a",travel="elapse")
st("blessing_vinri","Łaska Vinriego","Spokój głębin: szybsza regeneracja energii, odporność na wodę.","#4aa3ff",good=True,mods={"resist_water":0.2,"energy_regen":0.5,"spell_water":0.1})
st("blessing_tigarus","Łaska Tigarusa","Ogień walki: większe obrażenia, odporność na ogień.","#ff8a3d",good=True,mods={"dmg":0.1,"resist_fire":0.2,"spell_fire":0.1})
st("blessing_pansus","Łaska Pansusa","Upór ziemi: twardsza skóra, odporność na trucizny, spryt w handlu.","#c49a5a",good=True,mods={"armor":1,"resist_poison":0.2,"trade":0.05,"spell_earth":0.1})
st("blessing_buaan","Łaska Buaana","Lekkość wiatru: zwinność i szybkość.","#f4f4a0",good=True,mods={"evasion":6,"speed":10,"spell_air":0.1})
st("blessing_orillan","Łaska Orillana","Wytrwałość mrozu: odporność na zimno, więcej zdrowia.","#c8f0ff",good=True,mods={"resist_ice":0.3,"hp":10,"spell_ice":0.1})
st("stoneskin","Kamienna skóra","Skóra twarda jak skała.","#b8894a",good=True,mods={"armor":3,"speed":-5})
st("ice_armor","Lodowy pancerz","Warstwa lodu chroni ciało.","#aeeeff",good=True,mods={"armor":2,"resist_fire":0.2,"resist_ice":0.3})
st("haste","Wicher","Wiatr niesie twoje kroki.","#f4f4a0",good=True,mods={"speed":35,"evasion":5})
st("regeneration","Regeneracja","Rany zasklepiają się szybciej.","#7dff7d",good=True,hot=2,travel="keep")
st("healing_slow","Gojenie","Powolne leczenie.","#7dff7d",good=True,hot=1,travel="keep")
st("awareness","Uważność","Wyostrzone zmysły i pewniejsza ręka.","#ffffa0",good=True,mods={"percepcja":1,"sight":2,"crit":5,"acc":5},travel="keep")
st("night_vision","Esencja Nocy","Widzisz w niemal całkowitych ciemnościach.","#a0a0ff",good=True,mods={"darkvision":7},travel="keep")
st("battle_fury","Zapał bojowy","Krew wrze przed walką.","#ff6040",good=True,mods={"dmg":0.2,"acc":5})
st("camouflaged","Kamuflaż","Liście, błoto i bezruch – skradając się, jesteś niemal niewidoczny.","#5a7a3a",good=True)
st("vanished","Zniknięcie","Wrogowie zgubili twój ślad – widzą cię tylko tuż obok.","#404060",good=True)
st("sundered","Strzaskany pancerz","Pogięte blachy i rozerwane ogniwa przepuszczają ciosy.","#a08060",mods={"armor":-3},travel="keep")
st("blade_dance","Taniec ostrzy","Po uniku: następny atak sztyletem trafia na pewno i ma +50% szansy na trafienie krytyczne.","#c9d6ff",good=True)
st("defensive","Postawa obronna","Osłaniasz się przed ciosami.","#9fc5ff",good=True,mods={"block":25,"evasion":6,"armor":1,"speed":-15})
st("coat_burning","Płonąca broń","Ostrze trawi ogień Tigarusa.","#ff7a20",good=True)
st("coat_poison","Zatruta broń","Na ostrzu lśni trucizna.","#7ac040",good=True)
st("coat_bleed","Krwawa Maść","Rany od broni nie chcą krzepnąć.","#c02020",good=True)
st("coat_paralyze","Jad Hasai na ostrzu","Trafiony może zostać sparaliżowany.","#e0e0ff",good=True)
st("coat_shocked","Olej Gromowy","Broń trzeszczy od wyładowań.","#ffff40",good=True)
st("coat_corroded","Kwasowa powłoka","Ostrze pokrywa żrąca maź – przeżera pancerz trafionego i parzy go kwasem.","#c8d040",good=True)
st("smoke_cover","Zasłona dymna","Gęsty dym zasłania cię przed wzrokiem wrogów – możesz zacząć się skradać mimo walki.","#9a9aa8",good=True)
st("luck","Szczęście","Los sprzyja w walce i w alchemii.","#ffd700",good=True,mods={"crit":12,"acc":8,"evasion":6,"alchemy_luck":0.2},travel="keep")
st("warmth","Rozgrzanie","Ciepło rozlewa się po ciele.","#ffb070",good=True,mods={"resist_ice":0.25},travel="keep")
st("calm","Spokojna głowa","Strach nie ma do ciebie dostępu.","#c0e0c0",good=True,mods={"stun_resist":0.4,"wola":1},travel="keep")
st("stimulant","Pobudzenie","Serce bije szybciej, zmęczenie znika.","#ff5050",good=True,mods={"speed":10,"acc":5},travel="keep")
st("fireproof","Ognioodporność","Skóra wytrzymuje żar.","#ff9050",good=True,mods={"resist_fire":0.5},travel="keep")
st("acidproof","Kwasoodporność","Skóra chroniona przed kwasem.","#c0c040",good=True,mods={"resist_acid":0.6,"resist_poison":0.3},travel="keep")
st("venom_ward","Hemolimfa we krwi","Pajęcza hemolimfa krąży w żyłach i dławi każdą nową truciznę.","#9ac060",good=True,mods={"resist_poison":0.4},travel="keep")
st("deep_lungs","Płuca głębin","Woda nie dławi płuc, a jej napór słabnie.","#2f7fd0",good=True,mods={"resist_water":0.5},travel="keep")
st("masked_magic","Maskujący atrament","Iskry twoich zaklęć gasną w smugach atramentu – z daleka nikt ich nie dostrzeże.","#6a5a8a",good=True,mods={"witness_range":-4},travel="keep")
st("coldproof","Ochrona przed mrozem","Maść chroni przed odmrożeniami.","#c8f0ff",good=True,mods={"resist_ice":0.45},travel="keep")
st("insulated","Izolacja","Wyładowania spływają po skórze.","#ffff90",good=True,mods={"resist_air":0.5},travel="keep")
st("sun_ward","Ochrona przed słońcem","Chroni przed ogniem i jedną dobą żaru na szlaku, gdy zabraknie wody.","#fff0a0",good=True,mods={"resist_fire":0.25},travel="keep")
st("hydrated","Nawodnienie","Zastępuje wodę na jedną dobę drogi przez pustynię w porze Tigarusa.","#75d7e5",good=True,travel="keep")
st("stone_skin_salve","Maść Kamiennej Skóry","Skóra tymczasowo twardnieje.","#a09080",good=True,mods={"armor":3},travel="keep")
st("focused","Skupienie","Zaklęcia zyskują moc.","#c0a0ff",good=True,mods={"spell":0.25},travel="keep")
st("storm_focus","Skupienie Burzy","Zaklęcia powietrza są silniejsze, a energia wraca szybciej.","#a9caff",good=True,mods={"spell_air":0.2,"energy_regen":0.5},travel="keep")
for el, name, color in [("fire","Ochrona przed ogniem","#ff7a2a"),("earth","Ochrona przed ziemią","#a57855"),
                        ("air","Ochrona przed powietrzem","#ffff90"),("ice","Ochrona przed mrozem","#c8f0ff"),
                        ("water","Ochrona przed wodą","#2f7fd0")]:
    st("essence_ward_"+el,name,"Esencja smoczego serca osłania przed obrażeniami tego żywiołu.",color,good=True,mods={"resist_"+el:0.5},travel="keep")
st("surge","Dziki przypływ","Żywioł płynie przez ciebie bez kontroli.","#ff80ff",good=True,mods={"spell":0.35,"strain_resist":-0.2})
st("elemental_ward","Osłona żywiołów","Bariera przed żywiołami.","#80ffff",good=True,mods={"resist_fire":0.25,"resist_ice":0.25,"resist_water":0.25,"resist_earth":0.25,"resist_air":0.25})
st("drunk","Upojenie","Świat jest weselszy, ręka mniej pewna.","#e0a040",good=True,mods={"acc":-8,"stun_resist":0.2,"oglada":1})
st("mist_veil","Zasłona mgły","Mgła Vinriego otula cię.","#c0d0e0",good=True,stealth=True,mods={"evasion":15})
st("sanctified","Uświęcenie","Moc bogów chroni przed śmiercią.","#ffffc0",good=True,mods={"armor":2,"resist_death":0.4})
st("summoned","Przywołanie","Istota przywołana – zniknie po czasie.","#ffffff",good=True)
st("strength","Siła wargula","Kaloryczne mleko daje moc.","#e0c0a0",good=True,mods={"sila":1,"regen":0.5},travel="keep")
st("hibernation","Hibernacja","W lokacjach spowalnia utratę sytości. Na szlaku zastępuje prowiant na jedną dobę.","#b0e0ff",good=True,mods={"resist_ice":0.4,"hunger_saving":0.5,"speed":-10},travel="keep")
write("statuses", S)

# ---------------- cechy ----------------
TR = []
def tr(id, name, desc, mods): TR.append({"id":id,"name":name,"desc":desc,"mods":mods})
tr("human_versatile","Wszechstronność","Ludzie szybko się uczą i łatwo dogadują z obcymi.",{"xp":0.1,"skill_trade":5})
tr("elf_keen","Przenikliwe spojrzenie","Elfy patrzą jak łucznicy z Zielonej Grani – daleko i prosto w słabe punkty.",{"sight":1,"crit":4,"skill_ranged":5})
tr("elf_grace","Elfia gracja","Lekkość ruchów, której ludzie mogą tylko pozazdrościć.",{"evasion":3})
tr("halfelf_worlds","Dziecko dwóch światów","Rozumie różne perspektywy i unika skrajności – dogada się z każdym, a żywioły naznaczają je słabiej.",{"trade":0.05,"xp":0.05,"strain_resist":0.1})
tr("dwarf_dark","Widzenie w ciemności","Krasnoludy widzą w podziemiach i nocą.",{"darkvision":3})
tr("dwarf_tough","Krasnoludzka wytrwałość","Krasnoludzki organizm znosi trucizny i ciosy, a fach kowalski wynosi się z domu – kuźnie Durvanu słyną na cały kontynent.",{"resist_poison":0.25,"stun_resist":0.2,"skill_smithing":10})
tr("gnome_wit","Gnomia pomysłowość","Wrodzony talent do alchemii i targowania się.",{"skill_alchemy":10,"skill_trade":5})
tr("gnome_small","Drobna postura","Małego trudniej trafić, ale i mniej udźwignie.",{"evasion":4,"carry":-8})
tr("drimhar_giant","Olbrzym","Trzy, cztery metry wzrostu – siła i zdrowie olbrzyma, ale trudno się schować i łatwo trafić. Żaden koń cię nie uniesie.",{"carry":40,"hp":20,"evasion":-4,"skill_stealth":-25})
tr("drimhar_frost","Dziecko mrozu","Drimharowie znoszą lód Gór Północnych.",{"resist_ice":0.35})
for el, n1, d1, m1, n2, d2, m2 in [
  ("fire","Żar pod skórą","Ogień Tigarusa grzeje cię od środka – rany goją się wolniej.",{"regen":-0.5},"Płonąca skóra","Skóra pokrywa się bąblami i bliznami. Ból rozprasza.",{"regen":-1.0,"acc":-5,"oglada":-1}),
  ("ice","Zimne dłonie","Palce sztywnieją, ruchy zwalniają.",{"speed":-8,"zrecznosc":-1},"Lód w kościach","Przenikliwe zimno drętwi ciało.",{"speed":-20,"zrecznosc":-2,"evasion":-5}),
  ("earth","Ciężkie członki","Ciało staje się ociężałe, skóra twardnieje.",{"speed":-8,"armor":1},"Skamieniała skóra","Ciało zmienia się w skalną skorupę, a gdzieniegdzie obumiera.",{"speed":-20,"armor":2,"zrecznosc":-1}),
  ("water","Obrzęki","Płyny w ciele tracą równowagę.",{"energy_regen":-0.4},"Woda w płucach","Duszności jak u topielca, sine usta.",{"energy_regen":-0.8,"kondycja":-1,"energy_pct":-0.2}),
  ("air","Rozproszenie","Zawroty głowy, brakuje tchu.",{"acc":-5},"Rozwiany umysł","Bezsenność i chwile delirium.",{"acc":-12,"wola":-1,"evasion":-5})]:
    tr("strain_"+el+"_1", n1, d1, m1); tr("strain_"+el+"_2", n2, d2, m2)
tr("strain_chaos","Rozchwianie żywiołów","Dziki dar guślarza nie ma kanału: przy sumie Piętna 120+ zaklęcia kosztują o 25% więcej energii i naznaczają o 25% mocniej.",{})
for _el, _nm, _gen in [("fire","Więź z ogniem","ognia"),("ice","Więź z lodem","lodu"),("water","Więź z wodą","wody"),("earth","Więź z ziemią","ziemi"),("air","Więź z powietrzem","powietrza")]:
    tr("bond_"+_el,_nm,"Magia "+_gen+" kosztuje o 20% mniej energii i zostawia o połowę mniej Piętna.",{"strain_bond_"+_el:0.5})
tr("scar_fire","Blizny Tigarusa","Ciało jest trwale naznaczone ogniem. Lepiej znosisz żar, ale masz mniej zdrowia i budzisz odrazę.",{"resist_fire":0.25,"oglada":-1,"hp":-5})
tr("scar_ice","Lodowa krew","Ciało jest trwale wychłodzone. Lepiej znosisz mróz i poruszasz się wolniej.",{"resist_ice":0.3,"speed":-5})
tr("scar_earth","Skalna skóra","Fragmenty skóry zamieniły się w kamień.",{"armor":1,"speed":-8,"zrecznosc":-1})
tr("scar_water","Topielcze płuca","Oddychasz jakby przez wodę.",{"resist_water":0.3,"kondycja":-1})
tr("scar_air","Wiatr w głowie","Ciało jest nienaturalnie lekkie, umysł rozwiany.",{"evasion":4,"wola":-1})
tr("hungry","Głód","Burczy ci w brzuchu.",{"regen_pct":-0.5,"energy_regen_pct":-0.5,"acc":-5})
tr("starving","Wygłodzenie","Głód odbiera zdrowie, gdy nie śpisz.",{"regen_pct":-1.0,"energy_regen_pct":-0.5,"acc":-10})
tr("tired","Zmęczenie","Przydałby się sen.",{"energy_regen_pct":-0.5,"speed_pct":-0.1})
tr("exhausted","Wyczerpanie","Ledwo stoisz na nogach.",{"energy_regen_pct":-1.0,"speed_pct":-0.2,"sila":-1,"zrecznosc":-1,"kondycja":-1,"percepcja":-1,"wola":-1,"oglada":-1})
tr("overloaded","Przeciążenie","Niesiesz za dużo.",{"speed":-35,"evasion":-10})
tr("kainer_mark","Piętno Kainera","Bóg Śmierci naznaczył twoją duszę.",{"hp":-5,"resist_death":-0.1,"oglada":-1})
tr("kainer_breath","Nieumarły oddech","Dar Kainera za przyjęte Piętno: ciało leczy się jak umarli – w ciemności – a trucizna w nim gaśnie.",{"resist_poison":0.5})
tr("kainer_shadow","Cień Kainera","Dar Kainera za przyjęte Piętno: w Wymiarze Umarłych jego cienie przez chwilę biorą cię za swojego.",{})
write("traits", TR)

# ---------------- rasy ----------------
def surname_forms(*pairs):
    return [{"male": male, "female": female} for male, female in pairs]

R = [
 {"id":"human","name":"Człowiek","plural":"Ludzie","wiki":"Rasy rozumne","desc":"Najbardziej zróżnicowana rasa Arthalionu – zdolna do wielkich czynów i potwornych zbrodni. Kruchość ciała rekompensują wolą przetrwania i ambicją. To ludzie kształtują bieg historii kontynentu.",
  "attrs":{"oglada":1,"kondycja":1},"traits":["human_versatile"],"skinColors":["#f1c7a5","#d9a37c","#a87150","#6f4a33"],"hairColors":["#2a1d14","#5a3a22","#a07040","#d8c070","#8a2a1a","#cccccc"],
  "maleNames":["Aldric","Borys","Dobran","Ewald","Florian","Gerwald","Jarost","Kasper","Lorens","Marek","Mściwój","Osmund","Przemko","Radomir","Sambor","Tomir","Wit","Zbylut"],
  "femaleNames":["Alda","Bogna","Dobrawa","Gniewka","Hanna","Irma","Jagna","Klara","Ludmiła","Marta","Miłosta","Olga","Radka","Sława","Teodora","Wiesna","Zofia"],
  "surnames":["z Kaldornu","z Marwen","z Przylesia","z Evankan","Bór","Zwada","Wilk","Wrzos","Zaręba"],
  "inflectedSurnames":surname_forms(("Ostrowski","Ostrowska"),("Doliński","Dolińska"),("Nadbrzeżny","Nadbrzeżna"),("Cichy","Cicha"))},
 {"id":"elf","name":"Elf","plural":"Elfy","wiki":"Rasy rozumne","desc":"Smukłe, wysokie i pełne gracji. Starzeją się wolniej niż ludzie – nie garbią się ani nie marszczą, lecz z wiekiem stają się kruche i wyciszone.",
  "attrs":{"zrecznosc":2,"percepcja":1,"sila":-1,"kondycja":-1},"traits":["elf_keen","elf_grace"],"skinColors":["#f3dcc4","#e0c0a0","#c49a72","#8a6a4a"],"hairColors":["#f0e8d0","#d8c070","#3a2a1a","#a0a0b0","#6a3a1a"],
  "maleNames":["Aelrin","Caelith","Elandor","Erathen","Maelis","Naeron","Nareth","Sylvar","Thalion","Vaelan","Erevan","Zahir"],
  "femaleNames":["Caelyn","Elowen","Faeryn","Ilsera","Lirael","Maelith","Naeris","Selira","Sylwen","Thalia","Vaelis","Zahira"],
  "surnames":["z Niltharen","ze Smoczych Lasów","z Zielonej Grani","z Kentrahs","z Ashdath","Itharen","Velaren"],
  "inflectedSurnames":surname_forms(("Srebrnooki","Srebrnooka"),("Cienisty","Cienista"))},
 {"id":"halfelf","name":"Półelf","plural":"Półelfy","wiki":"Rasy rozumne","desc":"Dzieci dwóch światów – nigdzie nie czują się w pełni u siebie, ale potrafią dostrzegać niuanse i unikać skrajności. Często zostają wędrowcami, najemnikami, uczonymi lub dyplomatami.",
  "attrs":{"zrecznosc":1,"oglada":1},"traits":["halfelf_worlds"],"skinColors":["#f1d0b0","#d8ad86","#b07a55","#7a5038"],"hairColors":["#2a1d14","#a07040","#d8c070","#6a3a1a","#e0e0d0"],
  "maleNames":["Aren","Darian","Doran","Elric","Kael","Mirel","Seren","Tarian","Valen"],"femaleNames":["Ariel","Daelin","Elisa","Kaela","Lira","Mira","Selene","Tamsin","Vela"],
  "surnames":["z Mardanii","z Kentrahs","z Granndilu","z Xulvanu","Vande","Deren","Wrzos"],
  "inflectedSurnames":surname_forms(("Cichy","Cicha"),("Nadbrzeżny","Nadbrzeżna"))},
 {"id":"dwarf","name":"Krasnolud","plural":"Krasnoludy","wiki":"Rasy rozumne","desc":"Krępi, muskularni i niezwykle wytrzymali, przystosowani do życia w górach i pod ziemią. Słyną z kowalstwa, górnictwa, dumy i honoru. Czczą przodków i Kamienie Przodków.",
  "attrs":{"kondycja":2,"sila":1,"zrecznosc":-1},"traits":["dwarf_dark","dwarf_tough"],"skinColors":["#e8b896","#d09a76","#a8755a","#7a5040"],"hairColors":["#8a2a1a","#3a2a1a","#a07040","#d0d0d0","#d8a040"],
  "maleNames":["Borin","Dorgrim","Falgar","Grundar","Hrodvar","Kazrim","Morgrim","Ostil","Thordar","Ulfgar","Durgan","Branthor"],"femaleNames":["Bera","Dagna","Helga","Kathra","Runa","Sigrun","Thora","Vistra","Hilde","Hedda","Morna"],
  "surnames":["z Durvanu","z Jonduru","z Argent","z Kazallachu","z Walenhall"],
  "inflectedSurnames":surname_forms(("Żelazobrody","Żelazobroda"),("Kamiennoręki","Kamiennoręka"),("Głębinowy","Głębinowa"),("Ostrożny","Ostrożna"))},
 {"id":"gnome","name":"Gnom","plural":"Gnomy","wiki":"Rasy rozumne","desc":"Drobne, inteligentne i praktyczne. Bystry umysł i zdolność improwizacji czynią z nich wynalazców, alchemików i kupców tej ery. Ciekawość świata często pcha je w tarapaty.",
  "attrs":{"percepcja":2,"wola":1,"sila":-2},"traits":["gnome_wit","gnome_small"],"skinColors":["#f3cfae","#e0b48e","#c0906a","#906850"],"hairColors":["#d8d8d8","#a07040","#3a2a1a","#d06030","#f0e0a0"],
  "maleNames":["Fidrik","Fidran","Filian","Isven","Joren","Neral","Savin","Tavin","Veskar","Yoren"],"femaleNames":["Elda","Elvara","Ilvara","Melina","Mila","Nerissa","Nissa","Savia","Tavia","Vendra"],
  "legacyFemaleNames":["Fizzi","Vexi","Zuzi"],
  "surnames":["Grono","Varn","Ningal","Miodnik","z Ankandilu","z Kazalfell","z Thadwen"],
  "inflectedSurnames":surname_forms(("Rzeczny","Rzeczna"),("Miedziany","Miedziana"))},
 {"id":"drimhar","name":"Drimhar","plural":"Drimharowie","wiki":"Drimharowie","desc":"Potężni olbrzymi z Gór Północnych o bladoniebieskiej skórze, ozdobionej tatuażami i bliznami. Szacunek zdobywa się siłą, a śmierć w bitwie jest najwyższym zaszczytem. Wśród ludzi budzą strach – kupcy żądają od nich więcej.",
  "attrs":{"sila":4,"kondycja":3,"zrecznosc":-2,"oglada":-3},"traits":["drimhar_giant","drimhar_frost"],"skinColors":["#a8c0d8","#90b0cc","#b8cce0"],"hairColors":["#f0e8c8","#d8c070","#c8c8c8","#a07040"],
  "canRide":False,"priceMod":1.25,
  "maleNames":["Hrothgar","Skaldur","Brynjar","Gorm","Ragnvald","Thorulf","Ulfar","Hjalmar","Eirik","Vardek"],"femaleNames":["Brynhild","Gudrun","Ragna","Sigrid","Torvi","Eydis","Hervor","Yrsa","Thordis"],
  "surnames":["z Rogatych Czaszek","z Grodów Drimharów","z Gór Północnych","spod Orlich Gór"],
  "inflectedSurnames":surname_forms(("Milczący","Milcząca"),("Nieugięty","Nieugięta"),("Północny","Północna"))},
]
for r in R: r.setdefault("playable", True); r["sprite"] = "body_" + r["id"]
# NPC-owe rasy (do imion)
R.append({"id":"goblin","name":"Goblin","plural":"Gobliny","playable":False,"desc":"","attrs":{},"traits":[],"maleNames":["Ghar","Krunn","Skar","Varruk","Zarik"],"femaleNames":["Kraga","Morga","Tazra","Zarra"],"legacyFemaleNames":["Griz"],"surnames":[]})
import names_data  # rozszerzone pule imion i nazwisk losowych mieszkańców (część 69)
names_data.extend(R)
write("races", R)

# ---------------- bogowie ----------------
G = [
 {"id":"vinri","name":"Vinri","title":"Pan Głębin, bóg wody","element":"water","seasonMonths":[0,1],"color":"#4aa3ff","symbol":"sym_vinri","blessing":"blessing_vinri","wiki":"Vinri",
  "desc":"Bóg żywiołu wody, przedstawiany jako pół byk–pół ryba. Patron mądrości, prawa, oceanu i cierpliwej potęgi natury. Opiekun Galithii oraz wszystkich mórz, rzek i jezior. Jego pora to Czas Roztopów.",
  "tenets":["Cierpliwość jest silniejsza niż gniew.","Prawo jest jak rzeka – płynie dla wszystkich."],"spells":["water_whip","healing_stream","drown","mist","tidal_wave"]},
 {"id":"tigarus","name":"Tigarus","title":"Płonące Oko, bóg ognia","element":"fire","seasonMonths":[2,3],"color":"#ff7a2a","symbol":"sym_tigarus","blessing":"blessing_tigarus","wiki":"Tigarus",
  "desc":"Bóg żywiołu ognia, niegdyś opiekun Lanarów i smoków oraz Mardanii. Uosabia niszczycielską pasję i odnowę przez płomień. Patron tych, którzy walczą – z wrogami, z losem albo z samymi sobą. Jego pora to Czas Słońca.",
  "tenets":["Płomień oczyszcza.","Kto walczy, ten żyje naprawdę."],"spells":["fire_bolt","searing_blade","fire_ring","conflagration","sun_wrath"]},
 {"id":"pansus","name":"Pansus","title":"Strażnik Cieni, bóg ziemi","element":"earth","seasonMonths":[4,5],"color":"#c49a5a","symbol":"sym_pansus","blessing":"blessing_pansus","wiki":"Pansus",
  "desc":"Bóg ziemi, tajemnic, podziemi i przetrwania. Opiekun ludzi i Ligortu. W mitach bywa opiekunem i zdrajcą – bogiem, który zna każde kłamstwo, bo sam je wymyślił. Jego pora to Czas Zbiorów. Liściopiór jest jego świętym zwierzęciem.",
  "tenets":["Zabezpiecz się na gorsze czasy.","Ziemia oddaje to, co jej powierzono."],"spells":["earth_spike","stone_skin","entangle","boulder","quake"]},
 {"id":"buaan","name":"Buaan","title":"Pan Niebios, Duch Burzy","element":"air","seasonMonths":[6,7],"color":"#e8e8a0","symbol":"sym_buaan","blessing":"blessing_buaan","wiki":"Buaan",
  "desc":"Bóg powietrza o naturze zmiennej jak wiatr. Opiekun południowego Ant-Ryianu i zachodniej Mardanii. Po Wojnie Smoków zamieszkał na Księżycu – Wymiarze Powietrza, dlatego magia powietrza jest silniejsza przy pełni. Jego pora to Czas Burz.",
  "tenets":["Wszystko się zmienia.","Wiatr nie pyta o pozwolenie."],"spells":["lightning","gust","tailwind","storm","cyclone"]},
 {"id":"orillan","name":"Orillan","title":"Strażnik Natury, Pan Zwierząt, bóg lodu","element":"ice","seasonMonths":[8,9],"color":"#bfefff","symbol":"sym_orillan","blessing":"blessing_orillan","wiki":"Orillan",
  "desc":"Bóg lodu i mrozu w postaci lodowego orła. Uosobienie cyklu życia i równowagi, w której każdy gatunek ma swoje miejsce. Sprzyja tym, którzy żyją w zgodzie z naturą. Jego pora to Czas Mrozu. Drimharowie czczą go jako Hrothmira.",
  "tenets":["Przetrwanie to umiejętność wytrwania.","Każde stworzenie ma swoje miejsce."],"spells":["ice_shard","frost_armor","frost_nova","blizzard","orillan_breath"]},
 {"id":"kainer","name":"Kainer","title":"Władca Mroku, bóg śmierci","element":"death","seasonMonths":[],"color":"#9a5cff","symbol":"sym_kainer","forbidden":True,"wiki":"Kainer",
  "desc":"Bóg śmierci, który zabił Kirgona i nałożył na świat Piętno Śmierci. Jego magia jest zakazana we wszystkich krainach. W 989 roku III Ery otwarto Wrota Wymiarów i jego wpływ znów dosięga świata.","tenets":[],"spells":[]},
]
write("gods", G)

H = [
 {"id":"ligort","name":"Ligort","kingdom":"ligort","capital":"kaldorn","startLocation":"przylesie","suggestedGods":["pansus","orillan"],
  "desc":"Największe królestwo kontynentu: puszcze, mokradła i rzeki. Zaczynasz w Przylesiu, ruchliwej wsi na skraju lasu, na północny wschód od Hebanowych Moczarów."},
 {"id":"galithia","name":"Galithia","kingdom":"galithia","capital":"durvan","startLocation":"walenhall","suggestedGods":["vinri","orillan","tigarus"],
  "desc":"Krasnoludzkie królestwo gór i portów, spustoszone przez sługi Kainera. Zaczynasz w Walenhall, porcie na południowym krańcu kraju, pełnym uchodźców."},
 {"id":"antryian","name":"Ant-Ryian","kingdom":"antryian","capital":"elonhall","startLocation":"cienista_skala","suggestedGods":["buaan","orillan","vinri"],
  "desc":"Suche królestwo miast-państw, stepów i pustyń, gdzie podróż bez eskorty to ryzyko. Zaczynasz w Cienistej Skale – mieście karawan na Spękanych Równinach."},
 {"id":"mardania","name":"Mardania","kingdom":"mardania","capital":"kentrahs","startLocation":"granndil","suggestedGods":["tigarus","buaan"],
  "desc":"Kraj elfów i Mardanów, połączonych Przymierzem Świtu. Zaczynasz w Granndilu – osadzie na granicy Smoczych Lasów, nad dziką rzeką Tessel."},
]
write("homelands", H)
