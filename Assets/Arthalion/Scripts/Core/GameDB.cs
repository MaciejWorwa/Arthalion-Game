// Arthalion RPG - baza definicji. Wczytuje wszystkie pliki JSON z folderu danych.
// Kategoria pliku = część nazwy przed pierwszym '_' (np. items_weapons.json -> items).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    public class GameDB
    {
        public GameConfig config = new GameConfig();
        public Dictionary<string, RaceDef> races = new Dictionary<string, RaceDef>();
        public Dictionary<string, TraitDef> traits = new Dictionary<string, TraitDef>();
        public Dictionary<string, ProfessionDef> professions = new Dictionary<string, ProfessionDef>();
        public Dictionary<string, GodDef> gods = new Dictionary<string, GodDef>();
        public Dictionary<string, HomelandDef> homelands = new Dictionary<string, HomelandDef>();
        public Dictionary<string, AbilityDef> abilities = new Dictionary<string, AbilityDef>();
        public Dictionary<string, StatusDef> statuses = new Dictionary<string, StatusDef>();
        public Dictionary<string, ItemDef> items = new Dictionary<string, ItemDef>();
        public Dictionary<string, MonsterDef> monsters = new Dictionary<string, MonsterDef>();
        public Dictionary<string, PlantDef> plants = new Dictionary<string, PlantDef>();
        public Dictionary<string, RecipeDef> recipes = new Dictionary<string, RecipeDef>();
        public Dictionary<string, TileDef> tiles = new Dictionary<string, TileDef>();
        public Dictionary<string, BiomeDef> biomes = new Dictionary<string, BiomeDef>();
        public Dictionary<string, LocationDef> locations = new Dictionary<string, LocationDef>();
        public List<RouteDef> routes = new List<RouteDef>();
        public Dictionary<string, TravelModeDef> travelModes = new Dictionary<string, TravelModeDef>();
        public Dictionary<string, EncounterDef> encounters = new Dictionary<string, EncounterDef>();
        public Dictionary<string, NpcDef> npcs = new Dictionary<string, NpcDef>();
        public Dictionary<string, ShopDef> shops = new Dictionary<string, ShopDef>();
        public Dictionary<string, DialogueDef> dialogues = new Dictionary<string, DialogueDef>();
        public Dictionary<string, QuestDef> quests = new Dictionary<string, QuestDef>();
        public Dictionary<string, ContractTemplate> contracts = new Dictionary<string, ContractTemplate>();
        public Dictionary<string, BookDef> books = new Dictionary<string, BookDef>();
        public List<FestivalDef> festivals = new List<FestivalDef>();
        public Dictionary<string, RaidDef> raids = new Dictionary<string, RaidDef>();
        public Dictionary<string, string> texts = new Dictionary<string, string>();

        // indeksy kafelków
        public List<TileDef> tileList = new List<TileDef>();
        public Dictionary<string, ushort> tileIndex = new Dictionary<string, ushort>();
        public List<string> loadErrors = new List<string>();

        public static readonly string[] Attributes = { "sila", "zrecznosc", "kondycja", "percepcja", "wola", "oglada" };
        public static readonly string[] AttributeNames = { "Siła", "Zręczność", "Kondycja", "Percepcja", "Siła Woli", "Ogłada" };
        public static readonly string[] AttributeDesc = {
            "Obrażenia w zwarciu, łukach i broni rzucanej, udźwig, kowalstwo.",
            "Celność, unik, zamki, pułapki, kradzież.",
            "Zdrowie, regeneracja, odporność na Piętno.",
            "Pole widzenia, trafienia krytyczne, zielarstwo.",
            "Energia, moc zaklęć, odporność umysłu.",
            "Ceny u kupców, perswazja w rozmowach." };
        /// <summary>Pełne opisy atrybutów (dymki) – co dokładnie daje każdy punkt powyżej/poniżej 5.</summary>
        public static readonly string[] AttributeTips = {
            "<b>Siła</b>\nKażdy punkt powyżej 5: +6% obrażeń w zwarciu oraz +5% obrażeń łuków i broni rzucanej (np. noży do rzucania). Kusze i broń palna nie zależą od Siły.\nUdźwig: 30 kg + 4 kg za punkt.\nW kuźni liczy się Kowalstwo + (Siła − 5). Siła przydaje się też w próbach w rozmowach.",
            "<b>Zręczność</b>\nKażdy punkt powyżej 5: +3% celności (wręcz i dystans) i +2% uniku.\nUłatwia otwieranie zamków, rozbrajanie pułapek i kradzież kieszonkową.",
            "<b>Kondycja</b>\nZdrowie: +5 za punkt. Szybsza regeneracja zdrowia, +1 energii za punkt.\nKażdy punkt powyżej 5 zmniejsza narastanie Piętna żywiołów o 3%.",
            "<b>Percepcja</b>\nPole widzenia: +1 za każde 2 punkty powyżej 5. Trafienia krytyczne: +1,5% za punkt.\nPomaga rozpoznawać rośliny (liczy się podwójnie przy zbieraniu) i dostrzegać rzeczy w podróży.",
            "<b>Siła Woli</b>\nEnergia: +3 za punkt, szybsza regeneracja energii.\nKażdy punkt powyżej 5: +7% mocy zaklęć, 3% mniej Piętna żywiołów i 5% szansy na oparcie się strachowi, dezorientacji, halucynacjom i uśpieniu (maks. 40%).",
            "<b>Ogłada</b>\nKażdy punkt powyżej 5: ceny u kupców korzystniejsze o 3%.\nOtwiera opcje perswazji w rozmowach (np. przekonanie rozmówcy albo zbójów na trakcie)." };
        public static readonly string[] Skills = { "melee", "ranged", "magic", "herbalism", "alchemy", "smithing", "survival", "trade", "stealth" };
        public static readonly string[] SkillNames = { "Walka wręcz", "Strzelectwo", "Magia", "Zielarstwo", "Alchemia", "Kowalstwo", "Przetrwanie", "Handel", "Skradanie" };
        /// <summary>Opisy umiejętności (dymki): na co wpływają i jak rosną.</summary>
        public static readonly string[] SkillTips = {
            "<b>Walka wręcz</b> (0–100)\nKażdy punkt: +0,25% celności w zwarciu i +0,3% obrażeń w zwarciu.\nRośnie, gdy walczysz w zwarciu.",
            "<b>Strzelectwo</b> (0–100)\nKażdy punkt: +0,25% celności i +0,3% obrażeń broni dystansowej (łuki, kusze i broń palna).\nRośnie, gdy strzelasz do wrogów.",
            "<b>Magia</b> (0–100)\nKażdy punkt daje +0,3% mocy zaklęć, wzmacniając ich obrażenia i leczenie.\nRośnie, gdy rzucasz zaklęcia w walce. Kapłan włada tylko żywiołem swojego boga. Guślarz może władać wieloma żywiołami i zaczyna bez Znamienia. Może przyjąć w świątyni jedno Znamię, które legalizuje czary jego żywiołu.",
            "<b>Zielarstwo</b> (0–100)\nRośliny można zebrać, gdy Zielarstwo + 2 × Percepcja ≥ trudność rośliny.\nWiększa szansa na dodatkowe porcje i rzadsze zatrucia przy zbieraniu.\nRośnie przy zbieraniu roślin.",
            "<b>Alchemia</b> (0–100)\nWyższa umiejętność zwiększa szansę warzenia. Jakość wyrobów rośnie od " + Game.CraftQualityOne + " (★) i " + Game.CraftQualityTwo + " (★★). Gwiazdki wzmacniają m.in. leczenie, obrażenia rzutów i efekty.\nRośnie przy warzeniu mikstur i odkrywaniu nowych receptur.",
            "<b>Kowalstwo</b> (0–100)\nWytapianie, kucie broni i zbroi, wyprawianie skór przy kowadle i palenisku. Receptura się uda, gdy Kowalstwo + (Siła − 5) ≥ jej trudność.\nOd " + Game.CraftQualityOne + " punktów wyroby są dobrej jakości (★), od " + Game.CraftQualityTwo + " – mistrzowskiej (★★): broń +6% obrażeń i +2% celności, zbroja +1 pancerza za każdą gwiazdkę.\nRośnie przy kuciu, naprawach, ulepszaniu i ryciu run.",
            "<b>Przetrwanie</b> (0–100)\nSzybsze podróże pieszo, konno i na mamucie (+0,25% za punkt), łatwiejsze odkrywanie ukrytych miejsc i omijanie walk. Łagodzi skutki pogody na szlaku do 60%.\nPomaga przy gotowaniu.\nRozwijają je próby podczas zdarzeń na szlaku, w tym omijanie spotkań. Nieudana próba uczy mniej. Poza podróżą rozwijają je gotowanie i lekcje.",
            "<b>Handel</b> (0–100)\nKażdy punkt: ceny korzystniejsze o 0,3%.\nUczą transakcje, które ustanawiają nowe saldo zakupów lub sprzedaży danego towaru. Odkupy i zwroty nie uczą ponownie.",
            "<b>Skradanie</b> (0–100)\nPodczas skradania (X) wrogowie dostrzegają cię z mniejszej odległości. Ułatwia otwieranie zamków i wymykanie się z zasadzek, każdy punkt to +0,05% uniku.\nRośnie, gdy skradasz się w pobliżu wroga, który cię jeszcze nie zauważył, przy ciosie z ukrycia, otwieraniu zamków i kradzieży kieszonkowej." };
        public static readonly string[] Elements = { "fire", "ice", "water", "earth", "air" };
        public static readonly string[] ElementNames = { "Ogień", "Lód", "Woda", "Ziemia", "Powietrze" };

        // odmiana imion bogów (dopełniacz: „ołtarz Pansusa”, celownik: „oddajesz cześć Pansusowi”)
        static readonly Dictionary<string, string[]> GodForms = new Dictionary<string, string[]>
        {
            { "vinri", new[] { "Vinriego", "Vinriemu" } }, { "tigarus", new[] { "Tigarusa", "Tigarusowi" } }, { "pansus", new[] { "Pansusa", "Pansusowi" } },
            { "buaan", new[] { "Buaana", "Buaanowi" } }, { "orillan", new[] { "Orillana", "Orillanowi" } }, { "kainer", new[] { "Kainera", "Kainerowi" } },
        };
        public string GodGen(string id) => id != null && GodForms.TryGetValue(id, out var f) ? f[0] : God(id)?.name ?? id;
        public string GodDat(string id) => id != null && GodForms.TryGetValue(id, out var f) ? f[1] : God(id)?.name ?? id;

        public static string AttrName(string id) { int i = Array.IndexOf(Attributes, id); return i >= 0 ? AttributeNames[i] : id; }
        public static string SkillName(string id) { int i = Array.IndexOf(Skills, id); return i >= 0 ? SkillNames[i] : id; }
        public static string ElementName(string id) { int i = Array.IndexOf(Elements, id); return i >= 0 ? ElementNames[i] : (id == "death" ? "Śmierć" : id); }

        public static string DamageTypeName(string t)
        {
            switch (t)
            {
                case "cut": return "cięte"; case "pierce": return "kłute"; case "blunt": return "obuchowe";
                case "fire": return "ogień"; case "ice": return "lód"; case "water": return "woda"; case "earth": return "ziemia";
                case "air": return "elektryczność"; case "poison": return "trucizna"; case "death": return "śmierć"; case "acid": return "kwas";
                case "bleed": return "krwawienie"; case "holy": return "święte";
                default: return t;
            }
        }

        public void Load(IEnumerable<KeyValuePair<string, string>> files)
        {
            foreach (var f in files)
            {
                string name = f.Key;
                string cat = name;
                int us = name.IndexOf('_');
                if (us > 0) cat = name.Substring(0, us);
                try { LoadFile(cat, f.Value); }
                catch (Exception e) { loadErrors.Add(name + ": " + e.Message); }
            }
            BuildIndices();
        }

        void Add<T>(Dictionary<string, T> dict, string json, Func<T, string> key)
        {
            var list = JsonMapper.FromJson<List<T>>(json);
            foreach (var d in list)
            {
                if (d == null) continue;
                string k = key(d);
                if (string.IsNullOrEmpty(k)) { loadErrors.Add(typeof(T).Name + ": wpis bez id"); continue; }
                dict[k] = d;
            }
        }

        void LoadFile(string cat, string json)
        {
            switch (cat)
            {
                case "config": config = JsonMapper.FromJson<GameConfig>(json); break;
                case "races": Add(races, json, d => d.id); break;
                case "traits": Add(traits, json, d => d.id); break;
                case "professions": Add(professions, json, d => d.id); break;
                case "gods": Add(gods, json, d => d.id); break;
                case "homelands": Add(homelands, json, d => d.id); break;
                case "abilities": Add(abilities, json, d => d.id); break;
                case "statuses": Add(statuses, json, d => d.id); break;
                case "items": Add(items, json, d => d.id); break;
                case "monsters": Add(monsters, json, d => d.id); break;
                case "plants": Add(plants, json, d => d.id); break;
                case "recipes": Add(recipes, json, d => d.id); break;
                case "tiles": Add(tiles, json, d => d.id); break;
                case "biomes": Add(biomes, json, d => d.id); break;
                case "locations": Add(locations, json, d => d.id); break;
                case "routes": routes.AddRange(JsonMapper.FromJson<List<RouteDef>>(json)); break;
                case "travel": Add(travelModes, json, d => d.id); break;
                case "encounters": Add(encounters, json, d => d.id); break;
                case "npcs": Add(npcs, json, d => d.id); break;
                case "shops": Add(shops, json, d => d.id); break;
                case "dialogues": Add(dialogues, json, d => d.id); break;
                case "quests": Add(quests, json, d => d.id); break;
                case "contracts": Add(contracts, json, d => d.id); break;
                case "books": Add(books, json, d => d.id); break;
                case "raids": Add(raids, json, d => d.id); break;
                case "festivals": festivals.AddRange(JsonMapper.FromJson<List<FestivalDef>>(json)); break;
                case "texts":
                    var t = JsonMapper.FromJson<Dictionary<string, string>>(json);
                    foreach (var kv in t) texts[kv.Key] = kv.Value;
                    break;
                default: loadErrors.Add("Nieznana kategoria pliku: " + cat); break;
            }
        }

        void BuildIndices()
        {
            tileList.Clear(); tileIndex.Clear();
            tileList.Add(new TileDef { id = "none", walk = true, sprite = null });
            tileIndex["none"] = 0;
            foreach (var kv in tiles)
            {
                tileIndex[kv.Key] = (ushort)tileList.Count;
                tileList.Add(kv.Value);
                if (string.IsNullOrEmpty(kv.Value.sprite)) kv.Value.sprite = kv.Key;
            }
            foreach (var kv in items) if (string.IsNullOrEmpty(kv.Value.icon)) kv.Value.icon = kv.Key;
            foreach (var kv in monsters) if (string.IsNullOrEmpty(kv.Value.sprite)) kv.Value.sprite = kv.Key;
            foreach (var kv in plants) if (string.IsNullOrEmpty(kv.Value.sprite)) kv.Value.sprite = "plant_" + kv.Key;
            foreach (var kv in abilities) if (string.IsNullOrEmpty(kv.Value.icon)) kv.Value.icon = "ab_" + kv.Key;
        }

        public ushort Tile(string id)
        {
            if (id != null && tileIndex.TryGetValue(id, out var t)) return t;
            return 0;
        }
        public TileDef TileDefOf(ushort t) => t < tileList.Count ? tileList[t] : tileList[0];

        public ItemDef Item(string id) { if (id != null && items.TryGetValue(id, out var d)) return d; return null; }
        public MonsterDef Monster(string id) { if (id != null && monsters.TryGetValue(id, out var d)) return d; return null; }
        public AbilityDef Ability(string id) { if (id != null && abilities.TryGetValue(id, out var d)) return d; return null; }
        public StatusDef Status(string id) { if (id != null && statuses.TryGetValue(id, out var d)) return d; return null; }
        public LocationDef Location(string id) { if (id != null && locations.TryGetValue(id, out var d)) return d; return null; }
        public NpcDef Npc(string id) { if (id != null && npcs.TryGetValue(id, out var d)) return d; return null; }
        public GodDef God(string id) { if (id != null && gods.TryGetValue(id, out var d)) return d; return null; }
        public QuestDef Quest(string id) { if (id != null && quests.TryGetValue(id, out var d)) return d; return null; }
        public string Text(string key, string def = "") { return texts.TryGetValue(key, out var t) ? t : def; }

        public string ItemName(string id) { var d = Item(id); return d != null ? d.name : id; }

        internal ItemStack RollAlchemyBook(Rng rng, double chance, int maxSkill)
        {
            if (!rng.Chance(chance)) return null;
            var books = items.Values.Where(item => item.type == "book" && item.use?.TeachesRecipes == true
                && item.use.TaughtRecipes().All(id => !string.IsNullOrEmpty(id) && recipes.TryGetValue(id, out var recipe)
                    && (recipe.station ?? "alchemy") == "alchemy" && !recipe.forbidden && recipe.skill <= maxSkill)).ToList();
            var book = rng.Pick(books);
            return book != null ? new ItemStack(book.id) : null;
        }

        /// <summary>Sprawdza spójność odwołań między plikami danych (raport dla twórcy).</summary>
        public List<string> Validate()
        {
            var w = new List<string>(loadErrors);
            void CheckItem(string ctx, string id) { if (!string.IsNullOrEmpty(id) && !items.ContainsKey(id)) w.Add(ctx + ": brak przedmiotu '" + id + "'"); }
            void CheckMon(string ctx, string id) { if (!string.IsNullOrEmpty(id) && !monsters.ContainsKey(id)) w.Add(ctx + ": brak potwora '" + id + "'"); }
            void CheckAb(string ctx, string id) { if (!string.IsNullOrEmpty(id) && !abilities.ContainsKey(id)) w.Add(ctx + ": brak zdolności '" + id + "'"); }
            void CheckSt(string ctx, string id) { if (!string.IsNullOrEmpty(id) && !statuses.ContainsKey(id)) w.Add(ctx + ": brak statusu '" + id + "'"); }
            foreach (var p in professions.Values)
            {
                foreach (var it in p.startItems) CheckItem("profesja " + p.id, it.item);
                foreach (var it in p.startEquip.Values) CheckItem("profesja " + p.id, it);
                foreach (var a in p.startAbilities) CheckAb("profesja " + p.id, a);
                foreach (var a in p.talents) CheckAb("profesja " + p.id, a);
                foreach (var r in p.startRecipes) if (!recipes.ContainsKey(r)) w.Add("profesja " + p.id + ": brak receptury " + r);
            }
            foreach (var r in races.Values) foreach (var t in r.traits) if (!traits.ContainsKey(t)) w.Add("rasa " + r.id + ": brak cechy " + t);
            foreach (var g in gods.Values) { foreach (var s in g.spells) CheckAb("bóg " + g.id, s); CheckSt("bóg " + g.id, g.blessing); }
            foreach (var m in monsters.Values)
            {
                if (!string.IsNullOrEmpty(m.dialogue) && !dialogues.ContainsKey(m.dialogue)) w.Add("potwór " + m.id + ": brak dialogu " + m.dialogue);
                foreach (var l in m.loot) CheckItem("potwór " + m.id, l.item);
                foreach (var a in m.abilities) CheckAb("potwór " + m.id, a);
                foreach (var e in m.onHit) CheckSt("potwór " + m.id, e.status);
                foreach (var s in m.summons) CheckMon("potwór " + m.id, s);
            }
            foreach (var a in abilities.Values) { foreach (var e in a.effects) CheckSt("zdolność " + a.id, e.status); foreach (var e in a.selfEffects) CheckSt("zdolność " + a.id, e.status); }
            foreach (var p in plants.Values) foreach (var l in p.yields) CheckItem("roślina " + p.id, l.item);
            foreach (var r in recipes.Values)
            {
                CheckItem("receptura " + r.id, r.product);
                foreach (var grp in r.ingredients) foreach (var i in grp) CheckItem("receptura " + r.id, i);
                foreach (var i in r.optional) CheckItem("receptura " + r.id, i);
            }
            foreach (var it in items.Values)
            {
                if (it.use != null)
                {
                    foreach (var e in it.use.statuses) CheckSt("przedmiot " + it.id, e.status);
                    CheckAb("przedmiot " + it.id, it.use.throwAbility);
                    CheckAb("przedmiot " + it.id, it.use.teachAbility);
                    foreach (var recipe in it.use.TaughtRecipes())
                        if (string.IsNullOrEmpty(recipe) || !recipes.ContainsKey(recipe)) w.Add("przedmiot " + it.id + ": brak receptury " + recipe);
                }
                if (it.weapon != null) CheckItem("przedmiot " + it.id + " (amunicja)", it.weapon.ammo);
            }
            foreach (var b in biomes.Values)
            {
                foreach (var k in b.monsters.Keys) CheckMon("biom " + b.id, k);
                foreach (var k in b.nightMonsters.Keys) CheckMon("biom " + b.id, k);
                foreach (var k in b.ground.Keys) if (!tiles.ContainsKey(k)) w.Add("biom " + b.id + ": brak kafla " + k);
                foreach (var k in b.features.Keys) if (!tiles.ContainsKey(k)) w.Add("biom " + b.id + ": brak kafla " + k);
            }
            foreach (var r in raids.Values)
            {
                foreach (var k in r.monsters.Keys) CheckMon("napad " + r.id, k);
                foreach (var k in r.locations) if (!locations.ContainsKey(k)) w.Add("napad " + r.id + ": brak lokacji " + k);
            }
            foreach (var l in locations.Values)
            {
                if (!biomes.ContainsKey(l.biome)) w.Add("lokacja " + l.id + ": brak biomu " + l.biome);
                foreach (var k in l.monsters.Keys) CheckMon("lokacja " + l.id, k);
                foreach (var k in l.moonSpawns.Keys) CheckMon("nocne siedlisko " + l.id, k);
                foreach (var story in l.storyObjects)
                {
                    if (string.IsNullOrEmpty(story.dialogue) || !dialogues.ContainsKey(story.dialogue)) w.Add("lokacja " + l.id + ": brak dialogu obiektu " + story.name);
                    if (string.IsNullOrEmpty(story.sprite)) w.Add("lokacja " + l.id + ": brak grafiki obiektu " + story.name);
                    if (story.depth < -1 || (story.depth == -1 && l.UndergroundLevels == 0) || story.depth > l.LevelCount) w.Add("lokacja " + l.id + ": zły poziom obiektu " + story.name);
                }
                foreach (var n in l.npcs) { if (!string.IsNullOrEmpty(n.npc) && !npcs.ContainsKey(n.npc)) w.Add("lokacja " + l.id + ": brak NPC " + n.npc); if (!string.IsNullOrEmpty(n.shop) && !shops.ContainsKey(n.shop)) w.Add("lokacja " + l.id + ": brak sklepu " + n.shop); if (!string.IsNullOrEmpty(n.dialogue) && !dialogues.ContainsKey(n.dialogue)) w.Add("lokacja " + l.id + ": brak dialogu " + n.dialogue); }
                foreach (var p in l.plants) if (!plants.ContainsKey(p)) w.Add("lokacja " + l.id + ": brak rośliny " + p);
                if (l.dungeon != null) { foreach (var k in l.dungeon.monsters.Keys) CheckMon("loch " + l.id, k); CheckMon("loch " + l.id, l.dungeon.boss); foreach (var t in l.dungeon.treasure) CheckItem("loch " + l.id, t.item); }
                if (l.tower != null) { foreach (var k in l.tower.monsters.Keys) CheckMon("wieża " + l.id, k); CheckMon("wieża " + l.id, l.tower.boss); foreach (var t in l.tower.treasure) CheckItem("wieża " + l.id, t.item); }
            }
            foreach (var r in routes) { if (!locations.ContainsKey(r.a)) w.Add("trasa: brak lokacji " + r.a); if (!locations.ContainsKey(r.b)) w.Add("trasa: brak lokacji " + r.b); }
            foreach (var n in npcs.Values)
            {
                if (!string.IsNullOrEmpty(n.dialogue) && !dialogues.ContainsKey(n.dialogue)) w.Add("NPC " + n.id + ": brak dialogu " + n.dialogue);
                if (!string.IsNullOrEmpty(n.shop) && !shops.ContainsKey(n.shop)) w.Add("NPC " + n.id + ": brak sklepu " + n.shop);
                if (!string.IsNullOrEmpty(n.location) && !locations.ContainsKey(n.location)) w.Add("NPC " + n.id + ": brak lokacji " + n.location);
                foreach (var t in n.teaches) CheckAb("NPC " + n.id, t);
            }
            foreach (var s in shops.Values) foreach (var l in s.stock) CheckItem("sklep " + s.id, l.item);
            foreach (var d in dialogues.Values)
            {
                var ids = new HashSet<string>();
                foreach (var n in d.nodes) ids.Add(n.id);
                foreach (var n in d.nodes) foreach (var o in n.options)
                        if (!string.IsNullOrEmpty(o.next) && o.next != "end" && !ids.Contains(o.next) && !o.next.StartsWith("@")) w.Add("dialog " + d.id + "/" + n.id + ": brak węzła " + o.next);
                if (!ids.Contains(d.start)) w.Add("dialog " + d.id + ": brak węzła startowego " + d.start);
            }
            foreach (var q in quests.Values)
            {
                var ids = new HashSet<string>();
                foreach (var s in q.stages) ids.Add(s.id);
                foreach (var s in q.stages)
                {
                    if (!string.IsNullOrEmpty(s.next) && !ids.Contains(s.next)) w.Add("zadanie " + q.id + ": brak etapu " + s.next);
                    foreach (var o in s.objectives)
                    {
                        if (o.type == "kill" && string.IsNullOrEmpty(o.tag)) CheckMon("zadanie " + q.id, o.target);
                        if (o.type == "collect" || o.type == "deliver") CheckItem("zadanie " + q.id, o.target);
                        if (o.type == "talk" && !npcs.ContainsKey(o.target)) w.Add("zadanie " + q.id + ": brak NPC " + o.target);
                        if (o.type == "reach" && !locations.ContainsKey(o.target)) w.Add("zadanie " + q.id + ": brak lokacji " + o.target);
                    }
                }
                foreach (var r in q.rewards) CheckItem("zadanie " + q.id, r.item);
            }
            foreach (var e in encounters.Values)
            {
                foreach (var k in e.monsters.Keys) CheckMon("spotkanie " + e.id, k);
                foreach (var item in e.loot) CheckItem("spotkanie " + e.id, item.item);
                foreach (var link in e.routeLinks)
                    if (!routes.Exists(r => link == r.a + "|" + r.b || link == r.b + "|" + r.a))
                        w.Add("spotkanie " + e.id + ": brak trasy " + link);
            }
            foreach (var h in homelands.Values) if (!locations.ContainsKey(h.startLocation)) w.Add("ojczyzna " + h.id + ": brak lokacji " + h.startLocation);
            return w;
        }
    }
}
