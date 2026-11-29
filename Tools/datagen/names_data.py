# -*- coding: utf-8 -*-
"""Rozszerzone pule imion i nazwisk losowych mieszkańców (część 69).

Dopisywane na końcu list z gen_chars.py (kolejność dawnych imion bez zmian – testy i wygląd opierają się na pierwszych pozycjach).
Postacie nazwane (npcs.json) mają imiona z definicji – te pule dotyczą tylko mieszkańców generowanych losowo.
Nazwiska: place = „z <osada>” (jedna forma dla obu płci), fixed = niezmienne, inflected = pary (męska, żeńska).
"""

EXTRA = {
 "human": {
  "male": ["Anselm","Bartold","Bertram","Bogdan","Bolesz","Czcibor","Dargomir","Dietmar","Edgar","Gerhard","Gniewomir","Godzimir",
           "Gotfryd","Hartwin","Hubert","Jarogniew","Jaromir","Konrad","Lubomir","Ludwik","Mikołaj","Nawoj","Ostromir","Otmar",
           "Racibor","Rainer","Roderyk","Sieciech","Sigmund","Stanimir","Świętomir","Teobald","Ulryk","Waldemar","Wawrzyniec",
           "Werner","Wojsław","Wolfram","Wszebor","Baldwin"],
  "female": ["Adelajda","Agnieszka","Berta","Bogusława","Bronisława","Brygida","Cecylia","Dobrosława","Edyta","Eleonora","Eufemia",
             "Gertruda","Gizela","Halszka","Helena","Hildegarda","Izolda","Jadwiga","Jarosława","Judyta","Katarzyna","Kunegunda",
             "Lubomira","Małgorzata","Mechtylda","Mirosława","Nawojka","Odila","Otylia","Radzimira","Regina","Salomea","Stanisława",
             "Świętosława","Wanda","Weronika"],
  "place": ["z Gravenu","z Atelbornu","z Arkwell","z Hondfell","z Elonhall","z Walendornu","z Jesionowego Dworu","z Lipowego Gaju",
            "ze Złotej Przystani","z Winnej Przystani","z Veymarku","z Czarnego Brodu","z Cienistej Skały","z Modrych Wzgórz"],
  "fixed": ["Jastrząb","Kruk","Sokół","Rys","Dąb","Głóg","Orlik","Gawron","Sowa","Czarnota"],
  "inflected": [("Białogórski","Białogórska"),("Brzeziński","Brzezińska"),("Czarnecki","Czarnecka"),("Dębowski","Dębowska"),
                ("Górecki","Górecka"),("Jaworski","Jaworska"),("Lipiński","Lipińska"),("Rudnicki","Rudnicka"),("Skalski","Skalska"),
                ("Sosnowski","Sosnowska"),("Wierzbicki","Wierzbicka"),("Zarzecki","Zarzecka"),("Zawadzki","Zawadzka"),
                ("Śmiały","Śmiała"),("Hardy","Harda"),("Szary","Szara"),("Mroczny","Mroczna")],
 },
 "elf": {
  "male": ["Aeldrin","Aerendil","Alvaren","Amarith","Belanor","Caladrin","Daelor","Eldrith","Faelar","Ithilan","Kelvaren","Laerion",
           "Lorathen","Merethil","Orivane","Rhaelan","Sildaran","Taeril","Valerith","Vendrel","Yaeren"],
  "female": ["Aelwyn","Aithne","Amaelis","Anwyra","Belaria","Caelwen","Eilith","Elariel","Faelith","Iselwyn","Kaelira","Laeris",
             "Lothwen","Mirien","Naelwen","Rhiwen","Sefira","Taelis","Valaryn","Yseria"],
  "place": ["z Vindilu","z Aethren","z Tharwern","z Amalren","ze Złotej Kniei","z Lasu Ostatniej Pieśni"],
  "fixed": ["Aelindor","Dorathil","Lorandil","Nymeris","Sildorin","Thaerenil"],
  "inflected": [("Jasnowłosy","Jasnowłosa"),("Cichostopy","Cichostopa"),("Zielonooki","Zielonooka"),("Szarooki","Szarooka")],
 },
 "halfelf": {
  "male": ["Corvin","Dorian","Evander","Garen","Ilian","Kellan","Lucan","Merrick","Roderan","Soren","Taelan","Theron","Varic","Wystan"],
  "female": ["Alisande","Annelise","Briala","Corinne","Elara","Isolde","Liora","Maren","Neriel","Odalys","Raelle","Sabine","Verene","Yselle"],
  "place": ["z Amalren","ze Wzgórz Uciekinierów","z Atelbornu"],
  "fixed": ["Calder","Harrow","Lorne","Dunmere"],
  "inflected": [("Rozdrożny","Rozdrożna"),("Pograniczny","Pograniczna"),("Zmierzchowy","Zmierzchowa")],
 },
 "dwarf": {
  "male": ["Aldgrim","Baldrek","Brandar","Dolgar","Eldrek","Garnok","Grimbold","Halvar","Hargrim","Holgrim","Jorund","Ketil","Korrin",
           "Magnar","Odrin","Skorin","Storvin","Torvald","Valdrik"],
  "female": ["Brunhild","Dorna","Edda","Falda","Gerda","Greta","Ingrid","Jorunn","Kolga","Magda","Runhild","Solveig","Tilda","Ulla","Vigdis"],
  "place": ["z Vanziru","z Tessedornu","z Bliźniaczych Skał","z Żelaznego Fortu","z Grassdren","z Walendornu"],
  "fixed": [],
  "inflected": [("Rudobrody","Rudobroda"),("Czarnobrody","Czarnobroda"),("Twardogłowy","Twardogłowa"),("Wytrwały","Wytrwała"),
                ("Ciężkoręki","Ciężkoręka"),("Dumny","Dumna")],
 },
 "gnome": {
  "male": ["Alvik","Bastin","Brindel","Corvan","Dellan","Dovrin","Evrin","Garnik","Kelwin","Lorrin","Merrik","Nimrik","Orlin","Pellan",
           "Rendik","Sorvin","Tolwin","Ulvik","Wendrik","Zerran"],
  "female": ["Belisse","Delwyn","Fenna","Ilsabet","Kalvira","Mirelle","Neska","Orella","Pelira","Quenna","Selvara","Ulwen","Vesna",
             "Wendra","Yselda"],
  "place": ["z Xulvanu","z Veymarku","z Evankan","z Argent"],
  "fixed": ["Kalibr","Mosiądz","Tygiel","Alembik"],
  "inflected": [("Bystry","Bystra"),("Zwinny","Zwinna"),("Obrotny","Obrotna"),("Cynowy","Cynowa")],
 },
 "drimhar": {
  "male": ["Arnulf","Bjarni","Dagfinn","Einar","Geirmund","Grimulf","Haldor","Hallgrim","Harek","Ivar","Kolbjorn","Leif","Orm","Ragnar",
           "Skarphedin","Steinar","Sveinn","Torgeir","Ulfrik","Vigfus"],
  "female": ["Alfhild","Aslaug","Astrid","Bergdis","Freydis","Gunnhild","Gyda","Halldora","Ingvild","Kolfinna","Ragnhild","Solrun",
             "Svanhild","Thorgerd","Unn"],
  "place": ["z Wichrowych Grzbietów","spod Mglistej Przełęczy"],
  "fixed": [],
  "inflected": [("Surowy","Surowa"),("Lodowłosy","Lodowłosa"),("Burzowy","Burzowa"),("Wilczy","Wilcza")],
 },
 "goblin": {
  "male": ["Gruk","Hakar","Karrg","Mokor","Rukh","Skrag","Throk","Urgat","Vrak","Zugor"],
  "female": ["Brakka","Dragha","Grasha","Hurga","Kazra","Murga","Nagra","Ushra","Vorka"],
  "place": [], "fixed": [], "inflected": [],
 },
}


def extend(races):
    """Dopisuje nowe imiona i nazwiska do ras z gen_chars.py (bez duplikatów, stare na początku)."""
    def add(target, items):
        for it in items:
            if it not in target:
                target.append(it)
    for r in races:
        ex = EXTRA.get(r["id"])
        if not ex:
            continue
        add(r["maleNames"], ex["male"])
        add(r["femaleNames"], ex["female"])
        add(r["surnames"], ex["place"] + ex["fixed"])
        forms = r.setdefault("inflectedSurnames", [])
        have = {(f["male"], f["female"]) for f in forms}
        for m, f in ex["inflected"]:
            if (m, f) not in have:
                forms.append({"male": m, "female": f})
