from common import write, clean
A = []
def ab(id, name, desc, kind="melee", element=None, target="enemy", range=1, radius=0, energy=0, strain=0, cooldown=0, reqLevel=1, reqWeapon=None, dmgMult=1.0, damage=None, heal=0, effects=None, selfEffects=None, passive=None, knockback=0, moveTo=0, sneakBonus=False, summon=None, price=0, projectile=None, hostileMagic=True, holy=False, icon=None, unholyOnly=False, **extra):
    # extra: reqShield, ammo (ile amunicji zużywa), noCombat (tylko poza walką), breakPursuit, execMult/execBelow (dobicie rannych)
    A.append(clean({**{k: v for k, v in extra.items() if v}, "id":id,"icon":icon,"unholyOnly":unholyOnly or None,"name":name,"desc":desc,"kind":kind,"element":element,"target":target,"range":range,"radius":radius,"energy":energy,"strain":strain,"cooldown":cooldown,"reqLevel":reqLevel,"reqWeapon":reqWeapon,"dmgMult":dmgMult,"damage":damage,"heal":heal,"effects":effects or [],"selfEffects":selfEffects or [],"passive":passive or {},"knockback":knockback,"moveTo":moveTo,"sneakBonus":sneakBonus,"summon":summon,"price":price,"projectile":projectile,"hostileMagic":hostileMagic,"holy":holy or None}))
def d(mn, mx, t): return {"min":mn,"max":mx,"type":t}
def e(s, dur=3, ch=1.0, p=1): return {"status":s,"duration":dur,"chance":ch,"power":p}

# ===== Najemnik
ab("power_strike","Potężny cios","Cios z całej siły, prosto w głowę.",energy=6,cooldown=3,dmgMult=1.6,effects=[e("stun",1,0.25)])
ab("shield_bash","Uderzenie tarczą","Słabszy cios, który niemal zawsze ogłusza i odpycha wroga o krok.",energy=5,cooldown=5,dmgMult=0.6,effects=[e("stun",2,0.7)],reqLevel=2,reqShield=True,knockback=1)
ab("charge","Szarża","Pędzisz na wroga i uderzasz z impetem.",energy=8,cooldown=8,dmgMult=1.3,moveTo=4,effects=[e("stun",1,0.3)],reqLevel=3)
ab("battle_cry","Okrzyk bojowy","Zastrasza pobliskich wrogów i dodaje ci zapału.",kind="spell",target="self",radius=3,energy=8,cooldown=15,effects=[e("fear",4,0.5)],selfEffects=[e("battle_fury",8)],reqLevel=4,hostileMagic=False)
ab("defensive_stance","Postawa obronna","Osłaniasz się: blok, unik i pancerz rosną, ruch zwalnia.",kind="self",target="self",energy=4,cooldown=6,selfEffects=[e("defensive",8)],reqLevel=3)
ab("whirlwind","Wir ostrzy","Uderzasz wszystkich wokół siebie.",energy=12,cooldown=6,radius=1,dmgMult=0.9,reqLevel=7,reqWeapon="sword|axe|mace|spear|staff")
ab("second_wind","Drugi oddech","Zbierasz siły i leczysz rany.",kind="self",target="self",energy=12,cooldown=40,heal=25,reqLevel=5)
ab("executioner","Cios kata","Morderczy cios – dobija rannych.",energy=15,cooldown=10,dmgMult=1.4,execMult=2.5,execBelow=0.35,effects=[e("bleed",4,0.6,2)],reqLevel=8)
ab("iron_skin","Żelazna skóra","Ciało zahartowane w niezliczonych potyczkach.",kind="passive",passive={"armor":1,"hp":10},reqLevel=3)
ab("weapon_master","Mistrz oręża","Lata ćwiczeń z każdym rodzajem oręża.",kind="passive",passive={"acc":5,"crit":3},reqLevel=4)
# ===== Tropiciel
ab("aimed_shot","Strzał mierzony","Starannie wymierzony strzał.",kind="ranged",range=0,energy=5,cooldown=2,dmgMult=1.5)
ab("double_shot","Podwójny strzał","Dwie strzały jedna po drugiej.",kind="ranged",energy=7,cooldown=4,dmgMult=0.85,passive={"shots":2},reqLevel=3)
ab("pinning_shot","Przyszpilenie","Strzała przygważdża cel do ziemi.",kind="ranged",energy=6,cooldown=6,dmgMult=0.7,effects=[e("root",3,0.85)],reqLevel=2)
ab("poison_arrow","Zatruta strzała","Strzała nasączona trucizną.",kind="ranged",energy=5,cooldown=4,effects=[e("poison",4,0.9,2)],reqLevel=6)
ab("hunters_mark","Znak łowcy","Oznaczasz cel – łatwiej go trafić i zranić.",kind="spell",range=8,energy=4,cooldown=10,effects=[e("marked",20)],hostileMagic=False,reqLevel=2)
ab("volley","Grad strzał","Zasypujesz obszar strzałami.",kind="throw",target="tile",range=8,radius=1,energy=12,cooldown=10,damage=d(5,10,"pierce"),reqWeapon="bow|crossbow",reqLevel=5,hostileMagic=False,projectile="arrow",ammo=3)
ab("camouflage","Kamuflaż","Wtapiasz się w otoczenie, zanim wróg cię dostrzeże – podejście do zwierzyny albo zasadzki.",kind="self",target="self",energy=5,cooldown=12,selfEffects=[e("stealth",9999),e("camouflaged",40)],reqLevel=3,noCombat=True)
ab("trailblazer","Tropiciel szlaków","Szybciej poruszasz się w drodze i zyskujesz 20 punktów procentowych do próby ominięcia walki.",kind="passive",passive={"travel_speed":0.15,"ambush_avoid":0.2,"skill_survival":10})
ab("beast_friend","Przyjaciel zwierząt","Doświadczenie w obchodzeniu się z dzikimi zwierzętami – łatwiej je oswoić, a więź rośnie szybciej.",kind="passive",passive={"tame":0.1,"bond_gain":0.25})
ab("skinner","Myśliwy","Oprawiasz zwierzynę tak, że nic się nie marnuje.",kind="passive",passive={"skinning":1})
ab("eagle_eye","Sokole oko","Wypatrujesz wroga z daleka i dostrzegasz luki w jego obronie.",kind="passive",passive={"sight":2,"crit":4},reqLevel=4)
# ===== Kapłan
ab("prayer_heal","Modlitwa o zdrowie","Prosisz boga o uleczenie ran.",kind="spell",target="self",energy=8,cooldown=6,heal=16,hostileMagic=False,holy=True)
ab("exorcism","Egzorcyzm","Święte słowa palą nieumarłych i sługi Kainera; żywym szkodzą słabiej.",kind="spell",range=6,energy=10,cooldown=4,damage=d(9,16,"holy"),effects=[e("fear",3,0.4)],hostileMagic=False,reqLevel=2,projectile="holy",holy=True)
ab("sanctify","Uświęcenie","Moc bogów chroni przed śmiercią i ciosami.",kind="spell",target="self",energy=10,cooldown=20,selfEffects=[e("sanctified",20)],hostileMagic=False,reqLevel=4,holy=True)
ab("divine_light","Boskie światło","Rozbłysk oślepia wrogów wokół ciebie.",kind="spell",target="self",radius=3,energy=12,cooldown=12,effects=[e("blind",3,0.6)],hostileMagic=False,reqLevel=6,holy=True)
ab("devotion","Gorliwość","Żarliwa wiara wzmacnia modlitwy i zaklęcia, daje oparcie w chwili próby.",kind="passive",passive={"spell":0.1,"prayer":0.1,"stun_resist":0.15},reqLevel=3)
# ===== Guślarz
ab("wild_surge","Dziki przypływ","Uwalniasz moc bez hamulców: zaklęcia silniejsze, Piętno groźniejsze.",kind="self",target="self",energy=6,cooldown=20,selfEffects=[e("surge",12)],reqLevel=7)
ab("elemental_ward","Osłona żywiołów","Bariera chroni przed wszystkimi żywiołami.",kind="self",target="self",energy=10,cooldown=20,selfEffects=[e("elemental_ward",20)],reqLevel=4)
ab("strain_mastery","Panowanie nad Piętnem","Przepuszczasz moc żywiołów przez ciało, nie pozwalając jej w nim osiadać.",kind="passive",passive={"strain_resist":0.2},reqLevel=2)
ab("focus_mind","Skupiony umysł","Wyćwiczona koncentracja – zaklęcia płyną pewniej, a sił starcza na dłużej.",kind="passive",passive={"spell":0.1,"energy":10},reqLevel=5)
ab("shadow_caster","Ukryty czarownik","Czarujesz tak, by nikt nie widział – mniej świadków, mniej oskarżeń o herezję.",kind="passive",passive={"skill_stealth":20,"witness_range":-5},reqLevel=3)
# ===== Alchemik
ab("acid_flask","Fiolka kwasu","Rzucasz żrącym kwasem. Zdolność zużywa energię i nie wymaga ani nie zużywa fiolek.",kind="throw",target="tile",range=5,radius=0,energy=6,cooldown=5,damage=d(6,11,"acid"),effects=[e("corroded",6,0.9)],hostileMagic=False,projectile="flask")
ab("long_throw","Daleki rzut","Pewna ręka – fiolki i bomby lecą dalej.",kind="passive",passive={"throw_range":2})
ab("potent_brews","Mocne wywary","Twoje wywary są mocniejsze i rzadziej psują się w kotle.",kind="passive",passive={"skill_alchemy":10,"alchemy_luck":0.05},reqLevel=3)
ab("venom_tolerance","Odporność na jady","Lata pracy z truciznami uodporniły twoje ciało.",kind="passive",passive={"resist_poison":0.4},reqLevel=3)
ab("field_medic","Polowy medyk","Wiesz, jak opatrzyć ranę, by szybciej się goiła.",kind="passive",passive={"regen":0.4},reqLevel=2)
ab("herb_sense","Zielarski węch","Wiesz, które łodygi ściąć, a które zostawić – z jednej rośliny bierzesz więcej.",kind="passive",passive={"extra_harvest":0.3})
# ===== Przemytnik
ab("backstab","Cios w plecy","Atak z ukrycia sztyletem zadaje ogromne obrażenia. Wroga, który cię nie zauważył, dopadasz z dwóch pól – ostatni krok i cios to jedna akcja.",energy=4,cooldown=2,dmgMult=1.3,sneakBonus=True,reqWeapon="dagger",effects=[e("bleed",3,0.5)],sneakStep=1)
ab("throw_knife","Rzut nożem","Ciskasz nożem do rzucania.",kind="throw",range=5,energy=4,cooldown=2,damage=d(4,9,"pierce"),hostileMagic=False,projectile="knife")
ab("vanish","Zniknięcie","Dym, skok w cień i już cię nie ma – zrywasz pościg nawet w środku walki.",kind="self",target="self",energy=12,cooldown=20,selfEffects=[e("stealth",9999),e("vanished",3)],reqLevel=8,breakPursuit=True)
ab("poisoned_blade","Zatrute ostrze","Pokrywasz broń trucizną na jakiś czas.",kind="self",target="self",energy=6,cooldown=15,selfEffects=[e("coat_poison",30,1,2)],reqLevel=5)
ab("dirty_trick","Nieczysta sztuczka","Sypiesz piaskiem w oczy – cel jest oślepiony.",energy=4,cooldown=6,dmgMult=0.3,effects=[e("blind",3,0.85)],reqLevel=2)
ab("evasion_master","Nieuchwytny","Zawsze o krok z boku – trudno cię dosięgnąć.",kind="passive",passive={"evasion":8},reqLevel=4)
ab("haggler","Targowanie","Kupcy wiedzą, że z tobą nie pójdzie im łatwo.",kind="passive",passive={"trade":0.08})
# ===== ogólne
ab("tough","Twardziel","Wytrzymasz więcej niż inni.",kind="passive",passive={"hp":12})
ab("quick_learner","Pojętny","Szybko chwytasz nowe rzeczy.",kind="passive",passive={"learn":0.20})
ab("survivalist","Obieżyświat","Szybciej poruszasz się w drodze i zyskujesz 10 punktów procentowych do próby ominięcia walki.",kind="passive",passive={"travel_speed":0.1,"ambush_avoid":0.1,"skill_survival":10})
# identyfikatory talentów zostają (zapisy): herbal_lore = Znachor, mountain_born = Zahartowany (część 27)
ab("herbal_lore","Znachor","Wiesz, jak opatrzyć ranę i wyciągnąć z niej jad – czysty opatrunek i stara maść robią w twoich rękach więcej.",kind="passive",passive={"dressing_heal":0.5,"dot_short":0.3},reqLevel=3)
ab("iron_will","Żelazna wola","Niełatwo cię złamać – ani żywiołom, ani ciosom.",kind="passive",passive={"strain_resist":0.1,"stun_resist":0.2},reqLevel=3)
ab("mule","Tragarz","Dźwigasz więcej niż inni i nie narzekasz.",kind="passive",passive={"carry":25})
# --- Kowal (część 7)
ab("hammer_blow","Cios młotem","Uderzenie z całym ciężarem ramienia kowala – odrzuca trafionego.",energy=6,cooldown=4,dmgMult=1.4,effects=[e("stun",1,0.35)],reqWeapon="mace",knockback=1)
ab("sunder","Kruszący cios","Obuch miażdży blachy i ogniwa kolczugi – pancerz celu na kilka tur słabnie.",energy=7,cooldown=6,dmgMult=1.0,effects=[e("sundered",5,0.85)],reqLevel=3,reqWeapon="mace")
ab("master_smith","Mistrz kuźni","Mistrzostwo przy kowadle – lepsze naprawy, ulepszenia, runy i wyroby.",kind="passive",passive={"skill_smithing":10},reqLevel=4)
ab("quick_hands","Sprawne ręce","Naprawiasz, ulepszasz, kujesz i ryjesz runy sprawniej niż inni kowale.",kind="passive",passive={"craft_speed":0.4})
ab("tough_gear","Dbały o sprzęt","Ostrzysz, oliwisz i łatasz sprzęt na każdym postoju.",kind="passive",passive={"wear":-0.4})
ab("runesmith","Runmistrz","Znasz stare znaki lepiej niż większość kowali.",kind="passive",passive={"rune_luck":0.2},reqLevel=7)
ab("forge_born","Dziecię kuźni","Wyrosłeś przy palenisku – żar ci niestraszny.",kind="passive",passive={"resist_fire":0.25,"hp":10},reqLevel=3)
ab("field_smith","Kowal polowy","Zestawem naprawczym łatasz sprzęt w polu prawie jak przy kowadle.",kind="passive",passive={"field_repair":0.2},reqLevel=2)
ab("keen_eye","Bystre oko","Dostrzegasz więcej i trafiasz w czułe miejsca.",kind="passive",passive={"sight":1,"crit":3})
ab("silver_tongue","Gładka mowa","Wiesz, co powiedzieć i jak to powiedzieć – strażnik słucha, sędzia mięknie, a o twoich czynach mówi się głośniej.",kind="passive",passive={"persuade":0.15,"fine_discount":0.3,"rep_gain":0.2},reqLevel=4)
ab("mountain_born","Zahartowany","Mróz, żar i zepsute jedzenie – twoje ciało przeszło już wszystko i niewiele je rusza.",kind="passive",passive={"resist_ice":0.15,"resist_poison":0.15,"resist_fire":0.15},reqLevel=3)

# ===== Zaklęcia żywiołów (świątynie uczą, kapłani i guślarze znają)
# Tigarus – ogień
ab("fire_bolt","Płomienny pocisk","Kula ognia Tigarusa. Może podpalić.",kind="spell",element="fire",range=7,energy=6,strain=6,damage=d(6,11,"fire"),effects=[e("burning",3,0.35)],price=60,projectile="fire")
ab("searing_blade","Płonące ostrze","Twoja broń płonie ogniem Tigarusa.",kind="spell",element="fire",target="self",energy=8,strain=7,cooldown=10,selfEffects=[e("coat_burning",25)],price=90,reqLevel=2)
ab("fire_ring","Ognisty krąg","Pierścień płomieni rani wszystkich wokół.",kind="spell",element="fire",target="self",radius=2,energy=11,strain=11,cooldown=4,damage=d(5,10,"fire"),effects=[e("burning",3,0.5)],price=140,reqLevel=4)
ab("conflagration","Pożoga","Wybuch płomieni w obszarze.",kind="spell",element="fire",target="tile",range=7,radius=2,energy=16,strain=16,cooldown=6,damage=d(9,15,"fire"),effects=[e("burning",4,0.6)],price=260,reqLevel=6,projectile="fire")
ab("sun_wrath","Gniew Słońca","Promień żaru Wymiaru Ognia przebija wszystko na linii.",kind="spell",element="fire",target="line",range=9,energy=24,strain=24,cooldown=8,damage=d(15,24,"fire"),effects=[e("burning",4,0.8)],price=450,reqLevel=8)
# Orillan – lód
ab("ice_shard","Lodowy kolec","Odłamek lodu spowalnia cel.",kind="spell",element="ice",range=7,energy=6,strain=6,damage=d(5,10,"ice"),effects=[e("chill",3,0.6)],price=60,projectile="ice")
ab("frost_armor","Lodowy pancerz","Pokrywasz się warstwą lodu.",kind="spell",element="ice",target="self",energy=9,strain=8,cooldown=12,selfEffects=[e("ice_armor",30)],price=90,reqLevel=2)
ab("frost_nova","Szron","Fala mrozu zamraża wszystkich wokół.",kind="spell",element="ice",target="self",radius=2,energy=11,strain=11,cooldown=6,damage=d(3,7,"ice"),effects=[e("frozen",3,0.8)],price=140,reqLevel=4)
ab("blizzard","Zamieć","Burza śnieżna w obszarze.",kind="spell",element="ice",target="tile",range=7,radius=3,energy=17,strain=17,cooldown=8,damage=d(6,11,"ice"),effects=[e("frozen",3,0.6)],price=260,reqLevel=7,projectile="ice")
ab("orillan_breath","Tchnienie Orillana","Oddech lodowego orła mrozi wszystko na linii.",kind="spell",element="ice",target="line",range=8,energy=22,strain=22,cooldown=8,damage=d(12,20,"ice"),effects=[e("frozen",4,0.9)],price=450,reqLevel=8)
# Vinri – woda
ab("water_whip","Bicz wodny","Smagnięcie wody może odepchnąć wroga.",kind="spell",element="water",range=4,energy=5,strain=5,cooldown=2,damage=d(5,9,"water"),knockback=2,knockbackChance=0.65,price=60,projectile="water")
ab("healing_stream","Uzdrawiający strumień","Czysta woda Vinriego obmywa rany.",kind="spell",element="water",target="self",energy=10,strain=8,cooldown=5,heal=22,price=110,reqLevel=2,hostileMagic=True)
ab("drown","Topiel","Wypełniasz płuca wroga wodą.",kind="spell",element="water",range=5,energy=10,strain=10,cooldown=5,effects=[e("drown",4,0.95,2)],price=150,reqLevel=5,projectile="water")
ab("mist","Mgła Vinriego","Otula cię gęsta mgła.",kind="spell",element="water",target="self",energy=8,strain=6,cooldown=15,selfEffects=[e("mist_veil",10)],price=120,reqLevel=3)
ab("tidal_wave","Fala Vinriego","Ściana wody miażdży wszystko na linii i odrzuca.",kind="spell",element="water",target="line",range=7,energy=20,strain=20,cooldown=8,damage=d(11,18,"water"),knockback=2,price=420,reqLevel=8)
# Pansus – ziemia
ab("earth_spike","Pęknięcie ziemi","Ziemia rozstępuje się pod wrogami w linii.",kind="spell",element="earth",target="line",range=6,energy=7,strain=7,damage=d(6,11,"earth"),effects=[e("stun",1,0.2)],price=60)
ab("stone_skin","Kamienna skóra","Skóra twardnieje jak skała.",kind="spell",element="earth",target="self",energy=9,strain=9,cooldown=12,selfEffects=[e("stoneskin",30)],price=90,reqLevel=2)
ab("entangle","Splątanie korzeniami","Korzenie oplatają wroga.",kind="spell",element="earth",range=7,energy=7,strain=6,cooldown=5,effects=[e("root",4,0.9)],damage=d(2,4,"earth"),price=110,reqLevel=4)
ab("boulder","Głaz","Ciskasz odłamem skały.",kind="spell",element="earth",target="tile",range=7,radius=1,energy=15,strain=15,cooldown=6,damage=d(10,16,"earth"),effects=[e("stun",1,0.35)],price=260,reqLevel=6,projectile="rock")
ab("quake","Gniew ziemi","Ziemia trzęsie się wokół ciebie.",kind="spell",element="earth",target="self",radius=3,energy=22,strain=22,cooldown=10,damage=d(9,15,"earth"),effects=[e("stun",2,0.45)],price=450,reqLevel=8)
# Buaan – powietrze
ab("lightning","Piorun","Wyładowanie Buaana razi cel.",kind="spell",element="air",range=8,energy=6,strain=6,damage=d(5,12,"air"),effects=[e("shocked",3,0.4)],price=60,projectile="lightning")
ab("gust","Podmuch","Gwałtowny wiatr odrzuca wroga.",kind="spell",element="air",range=4,energy=5,strain=4,cooldown=5,damage=d(2,4,"air"),knockback=3,price=80,reqLevel=2,projectile="air")
ab("tailwind","Wicher","Wiatr niesie twoje kroki.",kind="spell",element="air",target="self",energy=8,strain=7,cooldown=20,selfEffects=[e("haste",15)],price=110,reqLevel=4)
ab("storm","Burza","Pioruny biją w obszarze.",kind="spell",element="air",target="tile",range=8,radius=2,energy=17,strain=17,cooldown=7,damage=d(9,15,"air"),effects=[e("shocked",3,0.6)],price=260,reqLevel=6,projectile="lightning")
ab("cyclone","Oko cyklonu","Wirujący wiatr rani i odrzuca wszystkich wokół.",kind="spell",element="air",target="self",radius=2,energy=20,strain=20,cooldown=9,damage=d(8,14,"air"),knockback=2,price=420,reqLevel=8)

# ===== Rzuty (mikstury bojowe z wiki)
ab("throw_fire","Rzut: Ogień Alchemiczny","Butelka łatwopalnej cieczy.",kind="throw",target="tile",range=5,radius=1,damage=d(6,11,"fire"),effects=[e("burning",4,0.8)],hostileMagic=False,projectile="flask")
ab("throw_elemental_core","Wybuch rdzenia żywiołaka","Eksplozja rani wszystkich w promieniu jednego pola. Żywioł jest losowany przy każdym rzucie.",kind="throw",target="tile",range=5,radius=1,damage=d(16,24,"fire"),damageTypes=["fire","ice","water","earth","air"],hostileMagic=False,projectile="orb")
ab("throw_flash","Rzut: Bomba Błyskowa","Eksplozja i oślepiający błysk.",kind="throw",target="tile",range=5,radius=1,damage=d(5,9,"fire"),effects=[e("blind",3,0.8),e("stun",1,0.4)],hostileMagic=False,projectile="flask")
ab("throw_paralyze","Rzut: Gaz Paraliżujący","Ciężkie zarodniki zastojnicy spowalniają i obezwładniają.",kind="throw",target="tile",range=5,radius=2,effects=[e("slow",5,0.9),e("paralyze",2,0.45)],hostileMagic=False,projectile="flask")
ab("throw_capsule","Rzut: Kapsułka Paraliżująca","Pęka z opóźnieniem, uwalniając gaz.",kind="throw",target="tile",range=6,radius=2,effects=[e("paralyze",3,0.7)],hostileMagic=False,projectile="flask")
ab("throw_acid","Rzut: Kwas Wszechtrawiący","Najsilniejszy znany rozpuszczalnik.",kind="throw",target="tile",range=5,radius=0,damage=d(16,26,"acid"),effects=[e("corroded",10,1)],hostileMagic=False,projectile="flask")
ab("throw_sleep","Rzut: Proszek Nasenny","Wziewny środek usypiający.",kind="throw",target="tile",range=5,radius=1,effects=[e("sleep",8,0.75)],hostileMagic=False,projectile="flask")
ab("throw_foam","Rzut: Piana Wrzątnika","Rozlewa się szeroko, parzy i spowalnia.",kind="throw",target="tile",range=5,radius=2,damage=d(4,7,"fire"),effects=[e("slow",5,0.85),e("blind",2,0.6)],hostileMagic=False,projectile="flask")
ab("throw_illusion","Rzut: Dym Złudzeń","Halucynogenny dym.",kind="throw",target="tile",range=5,radius=2,effects=[e("confused",5,0.8),e("hallucination",5,0.6)],hostileMagic=False,projectile="flask")
ab("throw_dragonfire","Rzut: Smoczy Ogień","Wielokrotnie silniejszy od ognia alchemicznego.",kind="throw",target="tile",range=5,radius=2,damage=d(18,30,"fire"),effects=[e("burning",5,1)],hostileMagic=False,projectile="flask")
ab("throw_dragonfrost","Rzut: Smoczy Mróz","Obłok mrozu rani i wychładza.",kind="throw",target="tile",range=5,radius=2,damage=d(18,28,"ice"),effects=[e("frozen",5,0.9)],hostileMagic=False,projectile="flask")
ab("throw_poison_gas","Rzut: Dotyk Grzybni","Zaburza pracę układu nerwowego.",kind="throw",target="tile",range=5,radius=1,effects=[e("paralyze",2,0.5),e("poison",5,0.9,2)],hostileMagic=False,projectile="flask")
# kwasy różnej siły – każdy preparat ma własny rzut (wcześniej tania Maść z Rdzawnika raniła jak Smoczy Kwas)
ab("throw_rust","Rzut: Maść z Rdzawnika","Zarodniki rdzawnika wżerają się w metal – pancerz kruszeje, ciało ledwie piecze.",kind="throw",target="tile",range=5,radius=0,damage=d(2,5,"acid"),effects=[e("corroded",14,1)],hostileMagic=False,projectile="flask")
ab("throw_corrode","Rzut: Pasta Korodująca","Lepka pasta przywiera do metalu i go przeżera.",kind="throw",target="tile",range=5,radius=0,damage=d(5,9,"acid"),effects=[e("corroded",12,1)],hostileMagic=False,projectile="flask")
ab("throw_dragon_acid","Rzut: Smoczy Kwas","Wydzielina gruczołów zielonego smoka rozbryzguje się i przeżera stal i kość.",kind="throw",target="tile",range=5,radius=1,damage=d(22,34,"acid"),effects=[e("corroded",12,1,2)],hostileMagic=False,projectile="flask")
ab("throw_holy","Rzut: Woda Święcona","Rani nieumarłych.",kind="throw",target="tile",range=5,radius=1,damage=d(8,14,"holy"),hostileMagic=False,projectile="flask",unholyOnly=True)

# ---- część 28: nowe zdolności profesji i talent ogólny
ab("poison_cloud","Opar duszący","Rozgniatasz w dłoni kulkę z siarki i zarodników i ciskasz ją przed siebie – nad wskazanym miejscem wykwita duszący, zielony obłok. Nie zużywa fiolki.",kind="throw",target="tile",range=5,radius=1,energy=8,cooldown=12,reqLevel=5,effects=[e("poison",4,0.9),e("confused",2,0.6)],hostileMagic=False,projectile="flask")
ab("acid_coating","Kwasowa powłoka","Smarujesz ostrze żrącą mazią z własnych zapasów – na jakiś czas każde trafienie przeżera pancerz i parzy kwasem.",kind="self",target="self",energy=6,cooldown=15,reqLevel=6,selfEffects=[e("coat_corroded",20)])
ab("master_distiller","Mistrz destylacji","Twoje mikstury i eliksiry są czystsze niż u innych alchemików – leczą mocniej i działają dłużej.",kind="passive",passive={"brew_power":0.25},reqLevel=8)
ab("hamstring","Cios w ścięgno","Celujesz w ścięgno – słabszy cios, który spowalnia i otwiera ranę. Zadany z ukrycia przygważdża ofiarę do ziemi.",kind="melee",energy=6,cooldown=8,reqLevel=3,dmgMult=0.8,effects=[e("slow",4,1.0),e("bleed",3,0.7)],sneakEffects=[e("root",2,1.0)])
ab("smoke_screen","Zasłona dymna","Rzucasz bombę dymną – wrogowie w chmurze nic nie widzą, a ty przez chwilę możesz zniknąć w dymie i zacząć się skradać mimo walki.",kind="throw",target="tile",range=4,radius=1,energy=10,cooldown=18,reqLevel=6,effects=[e("blind",2,0.85)],selfEffects=[e("smoke_cover",3)],hostileMagic=False,projectile="flask")
ab("sticky_fingers","Lepkie palce","Sakiewki same wpadają ci w dłoń, a wytrych w twoich palcach rzadko pęka.",kind="passive",passive={"pickpocket":0.15,"lockpick_break":-0.5},reqLevel=3)
ab("ward_circle","Krąg ochronny","Kreślisz wokół siebie święty krąg. Nieumarli i demony nie przekroczą go, a w jego wnętrzu moc śmierci słabnie.",kind="spell",target="self",radius=1,energy=12,cooldown=25,reqLevel=7,hostileMagic=False,holy=True,passive={"ward_turns":8,"ward_death":0.2})
ab("heated_iron","Rozżarzone żelazo","Rozgrzany obuch spada z sykiem – parzy, podpala i bywa, że ogłusza.",kind="melee",energy=8,cooldown=10,reqLevel=5,dmgMult=1.1,effects=[e("burning",3,0.9),e("stun",1,0.4)],reqWeapon="mace")
ab("relentless","Nieustępliwy","Ranny najemnik walczy najzacieklej – gdy krew zalewa oczy, nie ma już miejsca na strach.",kind="passive",passive={"relentless":0.15},reqLevel=6)
ab("heart_shot","Strzał w serce","Długie mierzenie i jedna strzała – podwójne obrażenia, a w nieświadomy cel zawsze trafienie krytyczne.",kind="ranged",range=0,energy=10,cooldown=10,reqLevel=8,dmgMult=2.0,passive={"crit_unaware":1})
ab("veteran","Weteran","Setki potyczek zahartowały twoje ciało i nauczyły cię wyciągać więcej z każdego doświadczenia.",kind="passive",passive={"hp_pct":0.1,"xp":0.05},reqLevel=15)

# ===== Zdolności potworów
ab("m_howl","Wycie","Mrożące krew w żyłach wycie.",kind="spell",target="self",radius=4,cooldown=8,effects=[e("fear",3,0.5)],hostileMagic=False)
ab("m_charge","Taranowanie","Rozpędzona bestia taranuje cel.",kind="melee",range=5,moveTo=4,cooldown=6,dmgMult=1.6,knockback=1,effects=[e("stun",1,0.4)])
ab("m_web","Sieć","Lepka pajęczyna unieruchamia.",kind="spell",range=5,cooldown=6,effects=[e("root",3,0.85)],hostileMagic=False,projectile="web")
ab("m_acid_spit","Kwasowa plwocina","Żrąca wydzielina z gruczołów pod pyskiem – przeżera pancerz.",kind="spell",range=4,cooldown=5,damage=d(4,8,"acid"),effects=[e("corroded",5,0.8)],hostileMagic=False,projectile="acid")
ab("m_scald","Parząca piana","Wrzątnik tryska gorącą pianą.",kind="spell",range=4,cooldown=6,damage=d(6,12,"fire"),effects=[e("blind",2,0.5),e("burning",2,0.4)],hostileMagic=False,projectile="foam")
ab("m_sandstorm","Wir piasku","Piasek wdziera się w oczy.",kind="spell",target="self",radius=2,cooldown=6,damage=d(3,6,"earth"),effects=[e("blind",2,0.6)],hostileMagic=False)
ab("m_spores","Chmura zarodników","Zarodniki Mykari.",kind="spell",target="self",radius=2,cooldown=7,effects=[e("spores",8,0.7,1),e("confused",2,0.4)],hostileMagic=False)
ab("m_death_bolt","Pocisk śmierci","Zakazana magia Kainera.",kind="spell",element="death",range=7,cooldown=3,damage=d(9,16,"death"),effects=[e("cursed",5,0.3)],projectile="death")
ab("kainer_drain","Wyssanie życia","Dar Kainera: zimny dotyk wysysa życie z wroga i wlewa je w ciebie.",kind="spell",element="death",range=3,energy=8,cooldown=5,damage=d(7,13,"death"),effects=[e("weakened",4,0.4)],passive={"drain":0.5},projectile="death")
ab("m_drain_life","Wyssanie życia","Zimny dotyk śmierci.",kind="spell",element="death",range=3,cooldown=5,damage=d(6,12,"death"),effects=[e("weakened",4,0.4)],projectile="death")
# windup – zapowiedziany atak: istota przez turę zbiera moc, a pola, w które uderzy, świecą na czerwono (można zejść z linii)
ab("m_frost_breath","Mroźny oddech","Upiór nabiera powietrza, a szron pokrywa ziemię przed nim – po chwili wydmuchuje lodowy podmuch.",kind="spell",element="ice",target="line",range=6,cooldown=6,damage=d(8,14,"ice"),effects=[e("frozen",3,0.7)],windup=1)
ab("m_fire_breath","Smoczy ogień","Rzeka ognia.",kind="spell",element="fire",target="line",range=8,cooldown=5,damage=d(18,32,"fire"),effects=[e("burning",4,0.9)],windup=1)
ab("m_arc_line","Lanarskie wyładowanie","Runy na piersi strażnika rozjarzają się błękitem, a po chwili wzdłuż linii przeskakuje łuk wyładowania.",kind="spell",element="air",target="line",range=6,cooldown=7,damage=d(11,18,"air"),effects=[e("shocked",3,0.7)],windup=1)
ab("m_acid_breath","Kwasowy oddech","Smok nabiera powietrza, a z kącików paszczy kapie zielona piana – po chwili bucha strugą kwasu, która przeżera pancerze.",kind="spell",element="earth",target="line",range=7,cooldown=5,damage=d(15,26,"acid"),effects=[e("corroded",6,0.9),e("poison",8,0.5,2)],hostileMagic=False,windup=1)
ab("m_poison_mist","Trujące opary","Smok wypluwa w górę żółtozieloną mgłę – opada na wskazane miejsce i zatruwa każdego, kto w niej stoi.",kind="spell",element="earth",target="tile",range=6,radius=1,cooldown=7,damage=d(5,9,"poison"),effects=[e("poison",10,0.9,3),e("weakened",4,0.5)],hostileMagic=False,projectile="acid",windup=2)
ab("m_storm_breath","Gromowy oddech","Łuski smoka jeżą się od ładunku, powietrze trzeszczy – po chwili przez paszczę przechodzi łuk wyładowania.",kind="spell",element="air",target="line",range=9,cooldown=5,damage=d(16,28,"air"),effects=[e("shocked",3,0.8)],hostileMagic=False,windup=1)
ab("m_ice_breath","Lodowy oddech","Wokół paszczy smoka gęstnieje szron – po chwili wydmuchuje strugę, która w mgnieniu oka odbiera ciepło wszystkiemu na swojej drodze.",kind="spell",element="ice",target="line",range=8,cooldown=5,damage=d(16,28,"ice"),effects=[e("frozen",4,0.9)],hostileMagic=False,windup=1)
ab("m_wing_buffet","Uderzenie skrzydeł","Bestia bije skrzydłami – podmuch zbija z nóg wszystkich wokół.",kind="spell",target="self",radius=2,cooldown=7,damage=d(6,11,"blunt"),effects=[e("stun",1,0.35)],knockback=1,hostileMagic=False)
ab("m_vulture_screech","Skrzek Sępa","Przeraźliwy skrzek z rogowej krtani. Kto usłyszy go z bliska, kuli się ze strachu.",kind="spell",target="self",radius=4,cooldown=9,effects=[e("fear",3,0.45)],hostileMagic=False)
ab("m_dragon_roar","Smoczy ryk","Ryk, od którego drżą kamienie. Siła Woli pomaga mu się oprzeć.",kind="spell",target="self",radius=4,cooldown=10,effects=[e("fear",3,0.55)],hostileMagic=False)
ab("m_cavitation","Kawitacja","Woda przy burcie zaczyna wrzeć pęcherzami – po chwili zapadają się z hukiem, który łamie deski i kości.",kind="spell",element="water",target="tile",range=7,radius=1,cooldown=4,damage=d(14,24,"water"),effects=[e("stun",1,0.5)],hostileMagic=False,windup=1)
ab("m_tide_slam","Uderzenie fali","Smok wali ogonem w wodę – fala przelewa się przez pokład i zbija z nóg.",kind="spell",element="water",range=6,cooldown=5,damage=d(10,16,"water"),knockback=1,hostileMagic=False,projectile="water")
ab("m_tail_sweep","Zamach ogonem","Ogon zmiata wszystkich wokół.",kind="melee",radius=1,cooldown=5,dmgMult=1.1,knockback=1)
ab("m_stomp","Tąpnięcie","Ziemia drży pod ciężarem bestii.",kind="spell",target="self",radius=2,cooldown=6,damage=d(5,10,"blunt"),effects=[e("stun",1,0.5)],hostileMagic=False)
ab("m_gaze","Spojrzenie topielicy","Kto spojrzy jej w oczy, zapomina, kim jest.",kind="spell",range=5,cooldown=6,effects=[e("confused",4,0.7),e("slow",3,0.6)],hostileMagic=False)
ab("m_paralyze_bite","Paraliżujące ukąszenie","Jad wywołuje natychmiastowy paraliż.",kind="melee",cooldown=6,dmgMult=1.0,effects=[e("paralyze",3,0.6),e("poison",4,0.8,2)])
ab("m_thought_steal","Kradzież myśli","Twoje wspomnienia się rozmywają.",kind="spell",range=5,cooldown=6,effects=[e("confused",5,0.8),e("hallucination",5,0.6)],hostileMagic=False)
ab("m_shell","Skorupa","Zwija się w pancerz.",kind="self",target="self",cooldown=10,selfEffects=[e("stoneskin",6)])
ab("m_regrow","Odrost","Ciało odrasta.",kind="self",target="self",cooldown=8,heal=15)
ab("m_root_grasp","Uchwyt korzeni","Korzenie wyrastają spod ziemi.",kind="spell",range=5,cooldown=6,effects=[e("root",3,0.8)],damage=d(3,6,"earth"),hostileMagic=False)
ab("m_vine_pull","Chwyt pnączy","Kolczaste pnącza ranią trafionego i przyciągają go do rośliny o maksymalnie dwa pola.",kind="ranged",range=5,cooldown=3,dmgMult=0.65,pull=2,projectile="vine",hostileMagic=False)
ab("m_bleed_claws","Rozszarpanie","Szpony rozrywają ciało.",kind="melee",cooldown=4,dmgMult=1.3,effects=[e("bleed",4,0.8,2)])
ab("m_lightning","Wyładowanie","Elektryczny łuk.",kind="spell",element="air",range=7,cooldown=4,damage=d(10,18,"air"),effects=[e("shocked",3,0.6)],projectile="lightning")
ab("m_water_burst","Fala","Topielica wyrzuca przed siebie ścianę mętnej wody, która zbija z nóg.",kind="spell",element="water",range=6,cooldown=4,damage=d(8,14,"water"),knockback=1,projectile="water")
ab("m_earth_burst","Kamienny pocisk","Odłam skały.",kind="spell",element="earth",range=6,cooldown=4,damage=d(9,15,"earth"),effects=[e("stun",1,0.3)],projectile="rock")
ab("m_poison_spit","Plucie jadem","Wywerna pluje gęstym, zielonkawym jadem.",kind="spell",range=5,cooldown=5,damage=d(4,8,"poison"),effects=[e("poison",5,0.9,2)],hostileMagic=False,projectile="acid")
ab("m_soul_devour","Pożarcie duszy","Pożeracz wyrywa z ofiary strzęp duszy, by na chwilę uciszyć swój głód.",kind="melee",cooldown=6,dmgMult=1.4,effects=[e("weakened",4,0.6)],selfEffects=[e("regeneration",5,1,2)])
ab("m_storm_blade","Ostrze Burzy","Błękitny łuk wyładowania przeskakuje po metalu.",kind="melee",cooldown=4,dmgMult=1.2,effects=[e("shocked",2,0.7)])
ab("m_blood_suck","Wysysanie krwi","Ryjek wbija się w skórę.",kind="melee",cooldown=3,dmgMult=1.0,effects=[e("bleed",3,0.7,1)],selfEffects=[e("regeneration",2,1,1)])
ab("m_terror","Groza","Szept bez słów, od którego cierpnie skóra.",kind="spell",target="self",radius=3,cooldown=8,effects=[e("fear",3,0.6)],hostileMagic=False)
# szamani (część 25): ogień Krwawych Piór i lód stepu; wsparcie sojuszników (target "ally").
# Obszar 3×3 wokół celu (albo krąg o promieniu 2) – zapowiedź na dwie tury, bo z takiego pola trzeba zrobić dwa kroki
ab("m_ember_feathers","Płonące pióra","Szaman ciska garść piór nasączonych olejem – ziemia we wskazanym miejscu żarzy się na czerwono, a po chwili spada na nią płonący deszcz.",kind="spell",element="fire",target="tile",range=6,radius=1,cooldown=5,damage=d(6,11,"fire"),effects=[e("burning",3,0.7)],hostileMagic=False,projectile="fire",windup=2)
ab("m_flame_ring","Krąg popiołu","Kurrak wbija kij w ziemię i zaczyna zawodzić – popiół wokół niego żarzy się, zanim wybuchnie pierścieniem ognia.",kind="spell",element="fire",target="self",radius=2,cooldown=7,damage=d(8,14,"fire"),effects=[e("burning",3,0.6)],hostileMagic=False,windup=2)
ab("m_tribal_brew","Wywar z krwi kurhańca","Szaman chlusta na rannego towarzysza gorzkim wywarem z krwi kurhańca i popiołu – rany zasklepiają się na oczach.",kind="spell",target="ally",range=5,cooldown=6,heal=14,hostileMagic=False,projectile="flask")
ab("m_frost_claw","Lodowy szpon","Szaman Murahinów woła ducha mrozu z Orlich Gór – szpon ze szronu rozdziera cel i skuwa mu nogi.",kind="spell",element="ice",range=6,cooldown=4,damage=d(7,12,"ice"),effects=[e("frozen",3,0.6)],hostileMagic=False,projectile="ice")
ab("m_pheromone_brew","Feromonowy napar","Flakon z wydzieliną pajęczycy rozbity na grzbiecie wierzchowca – bestia wpada w szał i rusza szybciej.",kind="spell",target="ally",range=5,cooldown=7,effects=[e("battle_fury",6),e("haste",4)],hostileMagic=False,projectile="flask",allyTags=["beast","rider"])
ab("m_magma_burst","Wybuch magmy","Pęknięcia golema rozjarzają się, a po chwili tryska z nich żar na wszystko wokół.",kind="spell",target="self",radius=1,cooldown=6,damage=d(6,11,"fire"),effects=[e("burning",3,0.5)],hostileMagic=False,windup=1)
ab("m_powder_charge","Ładunek z zapalonym lontem","Prochmistrz podpala lont i ciska ładunek. Pole wybuchu można opuścić, zanim lont się dopali.",kind="throw",target="tile",element="fire",range=7,radius=2,cooldown=5,damage=d(9,14,"fire"),effects=[e("burning",3,0.6)],hostileMagic=False,windup=2,projectile="flask")

# ---- trucizna i krwawienie: zatrucie trwa długo (1 obrażenie na turę za każdy stopień mocy – bez odtrutki
#      potrafi zabrać sporo zdrowia), krwawienie jest gwałtowniejsze (2 na turę za stopień), ale krótsze – do opatrzenia ran
def _dot_turns(e):
    if e.get("status") == "poison": e["duration"] = max(10, e["duration"] * 3)
    elif e.get("status") == "bleed": e["duration"] = max(5, int(round(e["duration"] * 1.6)))
for a in A:
    for key in ("effects", "selfEffects"):
        for e in a.get(key) or []: _dot_turns(e)
write("abilities", A)

# ---------------- profesje ----------------
P = []
def prof(id, name, desc, attrs, skills, equip, items, abilities, talents, gold, color, recipes=None, needsGod=False, wildMage=False):
    P.append(clean({"id":id,"name":name,"desc":desc,"attrs":attrs,"skills":skills,"startEquip":equip,"startItems":[{"item":i,"min":n} for i,n in items],"startAbilities":abilities,"talents":talents,"startGold":gold,"outfitColor":color,"startRecipes":recipes or [],"needsGod":needsGod,"wildMage":wildMage}))
prof("mercenary","Najemnik","Miecz do wynajęcia. W czasach, gdy armie Ant-Ryianu nie wychodzą zza murów, a Galithia płonie, dobry wojownik nigdy nie zostaje bez pracy. Ciężkie pancerze, tarcze i siła ramienia.",
 {"sila":2,"kondycja":1},{"melee":20,"survival":5},{"weapon":"iron_sword","offhand":"wooden_shield","body":"gambeson","legs":"leather_trousers"},
 [("ration",5),("bandage",3),("healing_potion",1),("torch",2)],["power_strike"],
 ["shield_bash","defensive_stance","charge","battle_cry","second_wind","whirlwind","executioner","iron_skin","weapon_master","relentless"],35,"#7a3a2a")
prof("hunter","Tropiciel","Łowca i przewodnik, który zna szlaki Bezkresnej Puszczy i stepów Ant-Ryianu. Łuk, kamuflaż i wiedza o bestiach – oraz o tym, które z nich są święte.",
 {"zrecznosc":2,"percepcja":1},{"ranged":20,"survival":15,"herbalism":10,"stealth":5},{"weapon":"hunting_bow","body":"leather_jacket","legs":"leather_trousers","cloak":"travel_cloak"},
 [("arrows",50),("iron_dagger",1),("ration",6),("bandage",2),("healing_potion",1)],["aimed_shot"],
 ["pinning_shot","hunters_mark","double_shot","camouflage","poison_arrow","volley","beast_friend","skinner","eagle_eye","heart_shot"],25,"#3a5a2a")
prof("priest","Kapłan","Wyświęcony sługa jednego z pięciu bogów, noszący Znamię na lewym przedramieniu. Jako jedyny może legalnie władać magią – ale tylko żywiołem swojego boga. Każde zaklęcie zostawia Piętno na ciele.",
 {"wola":2,"oglada":1},{"magic":20,"herbalism":5},{"weapon":"oak_staff","body":"priest_robe","legs":"linen_trousers"},
 [("healing_potion",2),("ration",4),("candle",2),("holy_water",2)],["prayer_heal"],
 ["exorcism","sanctify","divine_light","devotion","iron_will","ward_circle"],30,"#c0b080",needsGod=True)
prof("wildmage","Guślarz","Dar objawił się poza świątynią. Bez Znamienia każde publiczne czarowanie to herezja, za którą grozi stos – ale guślarz może sięgnąć po więcej niż jeden żywioł. Zaklęć uczy się z lanarskich fragmentów.",
 {"wola":2,"percepcja":1},{"magic":25,"stealth":10},{"weapon":"ash_staff","body":"hooded_robe","cloak":"dark_cloak"},
 [("ration",4),("healing_potion",1),("lanar_fragment",1)],[],
 ["wild_surge","elemental_ward","strain_mastery","focus_mind","shadow_caster","iron_will"],20,"#3a3050",wildMage=True)
prof("alchemist","Alchemik","Uczeń gnomich mistrzów z Kazalfell. Zna składniki z całego kontynentu i receptury – od mikstur leczniczych po Ogień Alchemiczny. W walce rzuca fiolkami.",
 {"percepcja":2,"wola":1},{"alchemy":25,"herbalism":20,"trade":5},{"weapon":"iron_dagger","body":"leather_jacket","legs":"leather_trousers"},
 [("alchemy_kit",1),("ration",3),("alchemical_fire",3),("paralyzing_gas",2),("healing_potion",2),("antidote",1),("milk_root",3),("bone_dust",2),("water",3),("animal_fat",2),("alcohol",2),("honey",1),("resin",1),("empty_flask",6)],["acid_flask"],
 ["long_throw","potent_brews","venom_tolerance","field_medic","herb_sense","poison_cloud","acid_coating","master_distiller"],40,"#5a6a3a",
 recipes=["healing_potion","healing_ointment","szarzyca_tea","szarzyca_ointment","zimnica_tea","zmijorosl_ointment","antidote","sleep_elixir","sleep_tea","elixir_awareness","night_essence","szelma_draught","paralyzing_gas","spider_venom","hasai_venom","scorpion_venom","last_breath","blood_salve","acid_all","rust_ointment","alchemical_fire","blessed_elixir"])
prof("smuggler","Przemytnik","Ktoś musi przewozić towary, których nie lubią celnicy – i fałszywe Znamiona, których nie lubią kapłani. Zwinny, wygadany, groźny z ukrycia.",
 {"zrecznosc":2,"oglada":1},{"stealth":20,"trade":15,"melee":10},{"weapon":"iron_dagger","body":"leather_jacket","legs":"leather_trousers","cloak":"dark_cloak"},
 [("lockpick",5),("wolf_poison",1),("ration",3),("throwing_knives",6),("healing_potion",1)],["backstab"],
 ["dirty_trick","poisoned_blade","vanish","evasion_master","haggler","hamstring","smoke_screen","sticky_fingers"],60,"#2a2a3a")
prof("blacksmith","Kowal","Syn kuźni – zna żar, młot i kowadło. Naprawi każdy pancerz, ulepszy ostrze i wyryje na nim runę, a w walce jego młot kruszy hełmy. Bez dobrego sprzętu nie da się przeżyć na traktach Arthalionu, a kowal ma go zawsze w najlepszym stanie.",
 {"sila":2,"kondycja":1},{"smithing":30,"melee":15,"trade":5},{"weapon":"smith_hammer","offhand":"buckler","body":"smith_apron","legs":"leather_trousers"},
 [("repair_kit",3),("iron_ingot",4),("coal",4),("timber",2),("rune_stone",1),("ration",4),("bandage",2),("torch",2)],["hammer_blow"],
 ["sunder","master_smith","quick_hands","tough_gear","runesmith","forge_born","field_smith","iron_skin","heated_iron"],30,"#6a4a30",
 recipes=["r_rune_guard","r_rune_endurance","r_rune_ember"])
prof("general","(ogólne)","Talenty dostępne dla każdego.",{},{},{},[],[],["tough","quick_learner","survivalist","herbal_lore","iron_will","mule","keen_eye","silver_tongue","mountain_born","veteran"],0,"#000000")
write("professions", P)
