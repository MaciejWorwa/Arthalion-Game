// Arthalion RPG - definicje danych wczytywane z plików JSON (Resources/Arthalion/Data).
// Każde pole publiczne odpowiada kluczowi w JSON. Aby dodać treść, wystarczy dopisać wpis w JSON.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    // ---------- wspólne ----------
    [Serializable] public class LootEntry
    {
        public string item; public float chance = 1f; public int min = 1; public int max = 1;
        public bool once;      // wypada najwyżej raz w całej grze (np. notatka goblina o Wielkim Sępie)
        public string cond;    // warunek DSL, np. „!killed:great_vulture”
        public int quality;    // jakość ★ upuszczanego przedmiotu (np. broń łowcy nagród +1)
    }
    [Serializable] public class DamageDef { public int min = 1; public int max = 2; public string type = "cut"; }
    [Serializable] public class EffectRef { public string status; public int duration = 3; public float chance = 1f; public int power = 1; }

    [Serializable]
    public class GameConfig
    {
        public string currency = "talorów";
        public string currencyShort = "tal.";
        public int startYear = 1046;
        public int startDayOfYear = 36;          // 1 Wodzień
        public int startMinute = 8 * 60;
        public float kmPerPixel = 0.4f;
        public int minutesPerTurn = 1;            // ile minut gry trwa jedna tura w lokacji (ułamki przez secondsPerTurn)
        public int secondsPerTurn = 30;
        public int maxLevel = 30;
        public float travelCalmDays = 1f;         // po zdarzeniu w drodze tyle standardowych dni bez losowych spotkań
        public int startAttributePoints = 8;
        public int maxStartAttribute = 10;
        public string worldMapTexture = "WorldMap";
        public int worldMapWidth = 3456;
        public int worldMapHeight = 2784;
        public List<string> credits = new List<string>();
    }

    // ---------- rasy, profesje, bogowie ----------
    [Serializable]
    public class RaceDef
    {
        public string id, name, plural, desc, wiki;
        public bool playable = true;
        public Dictionary<string, int> attrs = new Dictionary<string, int>();
        public List<string> traits = new List<string>();
        public List<string> skinColors = new List<string>();
        public List<string> hairColors = new List<string>();
        public string sprite;           // bazowy sprite ciała
        public bool canRide = true;
        public float priceMod = 1f;
        public int hpBonus;
        public List<string> maleNames = new List<string>();
        public List<string> femaleNames = new List<string>();
        public List<string> legacyFemaleNames = new List<string>();
        public List<string> surnames = new List<string>();
        public List<SurnameForms> inflectedSurnames = new List<SurnameForms>();
    }

    [Serializable]
    public class SurnameForms
    {
        public string male, female;
    }

    [Serializable]
    public class TraitDef
    {
        public string id, name, desc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();   // np. "sight":2, "resist_cold":0.25
    }

    [Serializable]
    public class ProfessionDef
    {
        public string id, name, desc;
        public Dictionary<string, int> attrs = new Dictionary<string, int>();
        public Dictionary<string, int> skills = new Dictionary<string, int>();
        public List<LootEntry> startItems = new List<LootEntry>();
        public Dictionary<string, string> startEquip = new Dictionary<string, string>();
        public List<string> startAbilities = new List<string>();
        public List<string> startRecipes = new List<string>();
        public List<string> talents = new List<string>();   // pula talentów profesji
        public int startGold = 30;
        public bool needsGod;           // kapłan musi wybrać boga (otrzymuje Znamię)
        public bool wildMage;           // guślarz: wiele żywiołów, bez Znamienia
        public string outfitColor = "#6b4f2a";
        public string sprite;
    }

    [Serializable]
    public class GodDef
    {
        public string id, name, title, element, desc, wiki;
        public List<int> seasonMonths = new List<int>();   // indeksy miesięcy (0-9)
        public string color = "#ffffff";
        public string symbol;      // nazwa sprite'a symbolu
        public string blessing;    // status błogosławieństwa
        public List<string> tenets = new List<string>();
        public bool forbidden;
        public List<string> spells = new List<string>();   // zaklęcia nauczane w świątyni
    }

    [Serializable]
    public class HomelandDef
    {
        public string id, name, desc, kingdom, startLocation;
        public string capital;
        public List<string> suggestedGods = new List<string>();
    }

    // ---------- zdolności i statusy ----------
    [Serializable]
    public class AbilityDef
    {
        public string id, name, desc, icon;
        public string kind = "melee";      // melee, ranged, spell, self, passive, throw
        public string element;             // fire, ice, water, earth, air, death
        public string target = "enemy";    // enemy, tile, self, line, cone
        public int range = 1;
        public int radius = 0;
        public int energy = 0;
        public float strain = 0;
        public int cooldown = 0;
        public int reqLevel = 1;
        public string reqWeapon;           // np. "bow", "dagger"
        public float dmgMult = 1f;         // mnożnik obrażeń broni (dla umiejętności bojowych)
        public DamageDef damage;           // obrażenia określone przez zdolność (np. zaklęcie lub specjalny cios potwora)
        public List<string> damageTypes = new List<string>(); // losowany raz na użycie typ obrażeń
        public string scale = "wola";      // atrybut skalujący
        public int heal;
        public List<EffectRef> effects = new List<EffectRef>();
        public List<EffectRef> selfEffects = new List<EffectRef>();
        public Dictionary<string, float> passive = new Dictionary<string, float>();
        public int knockback;
        public float knockbackChance = 1f;
        public int pull;                   // maks. liczba pól przyciągnięcia po trafieniu atakiem
        public int moveTo;                 // szarża: maks. dystans doskoku
        public int sneakStep;              // doskok tylko do nieświadomego celu: podejście i cios w jednej akcji (Cios w plecy)
        public bool sneakBonus;
        public string summon;
        public string sound;
        public int price = 0;              // cena nauki w świątyni / u nauczyciela
        public string projectile;          // kolor/rodzaj pocisku
        public bool hostileMagic = true;   // czy wywołuje podejrzenie herezji
        public bool holy;                  // modlitwa kapłana (bez żywiołu) – siła wg mocy modlitw (Wola, Magia, wiara)
        public bool unholyOnly;            // rani tylko nieumarłych, demony i sługi Kainera – żywym nie szkodzi (woda święcona)
        public bool reqShield;             // wymaga tarczy w drugiej ręce (Uderzenie tarczą)
        public int ammo;                   // ile amunicji broni zużywa (Grad strzał)
        public bool noCombat;              // tylko gdy żaden wróg cię nie widzi (Kamuflaż – przed walką)
        public bool noDodge;               // pojedynczy czar, od którego nie ma uniku (Znak łowcy) – patrz Game.DodgesSpell
        public bool breakPursuit;          // zrywa pościg: wrogowie tracą twój ślad (Zniknięcie)
        public float execMult, execBelow;  // dobicie: mnożnik execMult zamiast dmgMult, gdy cel ma mniej niż execBelow zdrowia (Cios kata)
        public int windup;                 // istoty: tyle tur zbiera moc przed uderzeniem (pola trafienia są widoczne – można zejść)
        public List<string> allyTags = new List<string>();
        public List<EffectRef> sneakEffects = new List<EffectRef>();   // dodatkowe skutki ciosu zadanego z ukrycia (Cios w ścięgno)   // target "ally": komu istota pomaga (znacznik albo fragment id); pusto – własnej frakcji
    }

    [Serializable]
    public class StatusDef
    {
        public string id, name, desc, icon;
        public string color = "#ffffff";
        public int dot;                     // obrażenia na turę
        public string dotType = "poison";
        public int hot;                     // leczenie na turę
        public bool stun;                   // traci turę
        public bool root;                   // nie może się ruszać
        public bool stealth;
        public bool fear;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public bool good;
        public bool stack;
        public bool scaleModsWithPower;
        public string travel;              // keep = zachowaj licznik, elapse = odliczaj czas na mapie świata

        public int ModMultiplier(int power) => stack || scaleModsWithPower ? Math.Max(1, power) : 1;
        public float ScaledMod(string key, float value, int power, float strength)
            => value * ModMultiplier(power) * (good && key == "speed" && value < 0 ? 1f : strength);
    }

    // ---------- przedmioty ----------
    [Serializable]
    public class WeaponStats
    {
        public int min = 1, max = 3;
        public string type = "cut";        // cut, pierce, blunt, fire, ice, ...
        public string cls = "sword";       // sword, axe, mace, dagger, spear, staff, bow, crossbow, fist
        public int range = 1;
        public bool twoHanded;
        public int acc = 0;
        public int crit = 0;
        public string ammo;                // id amunicji
        public float armorPen = 0;
    }

    [Serializable]
    public class ArmorStats
    {
        public int armor;
        public int block;                  // tarcze: szansa bloku %
        public int evasionPenalty;
        public Dictionary<string, float> resist = new Dictionary<string, float>();
        /// <summary>Skuteczność pancerza wobec obrażeń fizycznych: cut / pierce / blunt (1 = 100%). Brak wpisu = wartość domyślna (Stats.DefaultArmorFactor).</summary>
        public Dictionary<string, float> vs = new Dictionary<string, float>();
    }

    [Serializable]
    public class UseEffect
    {
        public int heal;
        public int energy;
        public int food;
        public int fatigue;
        public int xp;
        public float faith;
        public List<EffectRef> statuses = new List<EffectRef>();
        public List<string> cure = new List<string>();
        public Dictionary<string, int> weaken = new Dictionary<string, int>();   // osłabia stan o tyle stopni mocy (np. napar na zatrucie)
        public Dictionary<string, float> strain = new Dictionary<string, float>(); // ujemne = leczy piętno
        public string teachRecipe;
        public List<string> teachRecipes = new List<string>();
        internal bool TeachesRecipes => !string.IsNullOrEmpty(teachRecipe) || teachRecipes?.Count > 0;
        internal IEnumerable<string> TaughtRecipes()
        {
            if (!string.IsNullOrEmpty(teachRecipe)) yield return teachRecipe;
            if (teachRecipes != null) foreach (var id in teachRecipes) yield return id;
        }
        public string teachAbility;
        public int learnMagicMin;
        public string throwAbility;        // przedmiot rzucany (bomby, gazy)
        public string script;              // akcje DSL po użyciu
        public bool consumed = true;
        public string light;               // pochodnia itp.
        public float repair;               // spoiwo naprawcze (Górniczy Klej, Żmijowy Splot): przywraca tyle wytrzymałości (0–1) bez kowadła i Kowalstwa
    }

    [Serializable]
    public class ItemDef
    {
        public string id, name, desc, icon;
        public string type = "misc";       // weapon, armor, shield, consumable, ingredient, food, ammo, material, quest, book, tool, trinket, mount
        public string slot;                // weapon, offhand, head, body, legs, amulet, ring
        public string giantFit;            // odpowiednik dla Drimhara (pancerz na olbrzyma)
        public int value = 1;
        public float weight = 0.1f;
        public int stack = 1;
        public string rarity = "common";   // common, uncommon, rare, legendary
        public WeaponStats weapon;
        public ArmorStats armor;
        public UseEffect use;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public List<string> categories = new List<string>();   // kategorie alchemiczne
        public List<string> tags = new List<string>();
        public string wiki;
        public int light;                  // promień światła gdy wyposażony
        public string set;                 // nazwa zestawu
        public int durability;             // maks. wytrzymałość (0 = nie zużywa się)
        public string material;            // iron, steel, red_steel, wood, leather, cloth, bone, plate, obsidian – czym się naprawia
        public int burn;                   // źródło światła: ile tur się pali (0 = nie gaśnie)
        public string fuelItem;            // czym się je uzupełnia (latarnia – olej)
        public RuneDef rune;               // przedmiot jest runą do wyrycia na broni/pancerzu
        public AmmoDef ammoDef;            // lepsza amunicja: rodzina (arrows, bolts) i premie do strzału
    }

    /// <summary>Odmiana amunicji (część 76): pasuje do broni, której WeaponStats.ammo = family; premie dodawane do strzału.</summary>
    [Serializable]
    public class AmmoDef
    {
        public string family;              // id zwykłej amunicji tej rodziny (arrows, bolts)
        public int dmg;                    // + obrażenia (min i max)
        public int acc;                    // + celność (pkt proc.)
        public int crit;                   // + szansa na krytyk (pkt proc.)
        public float pen;                  // + przebicie pancerza
        public List<EffectRef> onHit = new List<EffectRef>();
    }

    /// <summary>Runa wyryta na broni lub pancerzu: stałe modyfikatory i/lub efekty przy trafieniu.</summary>
    [Serializable]
    public class RuneDef
    {
        public string target = "any";      // weapon, armor, any
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public DamageDef dmg;              // dodatkowe obrażenia przy trafieniu
        public float heresyOnHit;           // podejrzenie herezji za obrażenia zadane runą
        public List<EffectRef> onHit = new List<EffectRef>();
        public float lifesteal;            // ułamek zadanych obrażeń wracający jako zdrowie
        public float pen;                  // przebicie pancerza
        public float wear = 1f;            // mnożnik zużycia przedmiotu
        public float durMult = 1f;         // mnożnik maks. wytrzymałości
    }

    // ---------- istoty ----------
    [Serializable]
    public class MonsterDef
    {
        public string id, name, desc, sprite, wiki, dialogue;
        public int level = 1;
        public int hp = 10;
        public DamageDef attack = new DamageDef();
        public int acc = 70;
        public int evasion = 5;
        public int armor = 0;
        public Dictionary<string, float> resist = new Dictionary<string, float>();
        public int speed = 100;            // 100 = normalna, 200 = dwa razy szybszy
        public int sight = 7;
        public string ai = "aggressive";   // aggressive, passive, coward, ambush, neutral, guard, critter
        public string faction = "beasts";
        public List<string> abilities = new List<string>();
        public float abilityChance = 0.25f;
        public List<EffectRef> onHit = new List<EffectRef>();
        public List<LootEntry> loot = new List<LootEntry>();
        public int xp = 10;
        public int gold;
        public List<string> tags = new List<string>();   // undead, beast, humanoid, elemental, boss, sacred, plant, flying
        public bool nightOnly, fullMoonOnly, dayOnly;
        public string color;               // tint
        public float scale = 1f;
        public int density = 1;            // gęstość grafiki: 2 = dwa piksele tekstury na piksel gry (smoki w wyższej rozdzielczości)
        public int light;
        public bool camouflage;            // niewidoczny dopóki nie podejdziesz blisko
        public int ranged;                 // zasięg ataku dystansowego (0 = brak)
        public string projectile;
        public List<string> summons = new List<string>();
        public string deathScript;         // akcje DSL po śmierci
        public string onDeathSpawn;
        /// <summary>Płytka kopia do skalowania statystyk (atak jest kopiowany głęboko; listy i słowniki współdzielone, bo nie są zmieniane).</summary>
        public MonsterDef Clone() { var c = (MonsterDef)MemberwiseClone(); c.attack = new DamageDef { min = attack.min, max = attack.max, type = attack.type }; return c; }
    }

    [Serializable]
    public class PlantDef
    {
        public string id, name, desc, sprite, wiki;
        public string tree;               // kafel drzewa, na którym zbiera się ten surowiec
        public List<string> biomes = new List<string>();
        public List<string> locations = new List<string>();   // jeśli niepuste – rośnie tylko tam
        public List<int> seasonMonths = new List<int>();       // puste = cały rok
        public List<LootEntry> yields = new List<LootEntry>();
        public float rarity = 1f;          // waga przy losowaniu
        public float spawnKeep = 1f;       // ułamek sztuk, który zostaje po przerzedzeniu mapy (1 = bez zmian; rzadsze i cenniejsze – mniej)
        public int skill = 0;              // wymagane zielarstwo
        public int regrowDays = 7;
        public string dangerStatus;        // np. trujący dotyk
        public bool underground;
    }

    [Serializable]
    public class RecipeDef
    {
        public string id, name, desc;
        public string product;
        public int count = 1;
        public List<List<string>> ingredients = new List<List<string>>();   // każda pozycja to lista zamienników
        public List<string> optional = new List<string>();
        public int skill = 0;
        public bool known;                 // ★ znane od początku alchemikom
        public bool forbidden;
        public string station = "alchemy"; // alchemy, cooking, forge
        public int xp = 10;
        public int minutes;                // norma czasu pracy w minutach gry (0 = domyślna wg stanowiska)
        public string learn;               // kuźnia: gdzie poznać nieznaną recepturę (wskazówka w oknie Rzemiosło)
        public string learnCond;           // kiedy wskazówka się pojawia (DSL, np. flag:forgehint_sun – po rozmowie z kowalem)
    }

    // ---------- świat ----------
    [Serializable]
    public class TileDef
    {
        public string id, name, sprite;
        public bool walk = true;
        public bool allowDiagonalPast;     // można przejść po skosie obok tej przeszkody
        public bool opaque;
        public bool water;                 // płytka/głęboka woda
        public bool deep;
        public string hazard;              // lawa: "fire" – da się wejść celowo, trasy i przeciwnicy omijają
        public float moveCost = 1f;
        public bool feature;               // warstwa obiektów (drzewa, ściany, meble)
        public string color = "#808080";   // kolor zastępczy minimapy
        public List<string> variants = new List<string>();
        public bool indoor;
        public bool seasonal;              // trawa zmienia kolor wraz z porą roku
    }

    [Serializable]
    public class BiomeDef
    {
        public string id, name;
        public Dictionary<string, float> ground = new Dictionary<string, float>();
        public Dictionary<string, float> features = new Dictionary<string, float>();
        public float featureDensity = 0.15f;
        public Dictionary<string, float> monsters = new Dictionary<string, float>();
        public Dictionary<string, float> nightMonsters = new Dictionary<string, float>();
        public string water = "water_shallow";
        public string deepWater = "water_deep";
        public string road = "dirt_road";
        public string wall = "rock_wall";
        public string ambient = "#ffffff";
        public float plantDensity = 0.012f;
        public bool snowInWinter = true;
        public bool hot;
        public bool cold;
        public int danger = 1;
    }

    [Serializable]
    public class NpcPlacement
    {
        public string npc;                 // id NpcDef (postać nazwana) lub pusty
        public string role;                // innkeeper, smith, merchant, priest, alchemist, guard, villager, king, trainer, quest
        public string building;            // w jakim budynku umieścić
        public int count = 1;
        public string race;
        public string god;                 // dla kapłanów
        public string shop;
        public string dialogue;
    }

    [Serializable]
    public class DungeonDef
    {
        public string id, name, theme = "cave";      // cave, crypt, ruins, mine, lanar, ice, volcano
        public int levels = 2;
        public Dictionary<string, float> monsters = new Dictionary<string, float>();
        public string boss;
        public int danger = 2;
        public List<LootEntry> treasure = new List<LootEntry>();
        public string bossScript;
        public string reqFlag;             // wejście zablokowane bez flagi
        public string entrance;            // "story" – wejściem jest obiekt fabularny (np. kratka kanału), bez osobnego wejścia na mapie
        public List<string> floorNames = new List<string>();
        public bool openRoof;
        public string statue;              // posąg w motywie ruin; puste: „lanar” – posąg lanarski, „ruins” – zwietrzały posąg
    }

    [Serializable]
    public class LocationDef
    {
        public string id, name, type = "village";   // capital, city, town, village, fort, port, wild, ruin, dungeon, camp, pass, special
        public string kingdom;
        public string biome = "plains";
        public bool warmClimate;
        internal bool SnowFree => biome != "mountains" && biome != "eagle_mountains" && (warmClimate || kingdom == "mardania");
        public float x, y;                 // pozycja na mapie świata (piksele tekstury)
        public string desc, wiki;
        public int size = 1;               // 0 mała, 1 średnia, 2 duża, 3 ogromna
        public int danger = 0;
        public List<string> features = new List<string>();     // temple:vinri, smith, alchemist, inn, stable, port, market, notice, guild, walls, castle, mine, menhirs
        public List<NpcPlacement> npcs = new List<NpcPlacement>();
        public Dictionary<string, float> monsters = new Dictionary<string, float>();
        public List<string> plants = new List<string>();       // dodatkowe rośliny
        public DungeonDef dungeon;
        public DungeonDef tower;
        public int UndergroundLevels => dungeon?.levels ?? 0;
        // Klucze zapisu lochów pozostają bez zmian. Piętra wieży dostają kolejne klucze.
        public int LevelCount => UndergroundLevels + (tower?.levels ?? 0);
        public int TowerFloor(int depth) => depth > UndergroundLevels && depth <= LevelCount ? depth - UndergroundLevels : 0;
        public bool hidden;                // nieznana dopóki nie odkryta
        public string worldParent;         // lokacja powierzchniowa dla wnętrza bez własnego węzła
        public string reqFlag;             // dostępna dopiero po fladze
        public string ground;              // nadpisanie podłoża
        public List<string> races = new List<string>();        // rasy mieszkańców (losowanie NPC)
        public string god;                 // dominujący kult
        public bool port;
        public string onEnter;             // akcje DSL przy pierwszym wejściu
        public string label;               // krótki podpis
        public int seasonClosed = -1;
        public List<StoryObjectDef> storyObjects = new List<StoryObjectDef>();
        public HouseDef house;             // dom na sprzedaż (null = w tej osadzie nie kupisz domu)
        public List<string> bosses = new List<string>();      // unikalne potwory zawsze obecne w lokacji
        public Dictionary<string, float> rareMonsters = new Dictionary<string, float>();   // szansa na jedno okno księżycowe lub tydzień sezonu
        public Dictionary<string, SpawnChanceDef> moonSpawns = new Dictionary<string, SpawnChanceDef>();
    }

    [Serializable]
    public class SpawnChanceDef
    {
        public float chance, fullMoonChance;
    }

    [Serializable]
    public class HouseDef
    {
        public string name, desc, tier;    // tier: village, town, city, capital
        public int price;                  // cena bazowa (przed reputacją)
        public int rep;                    // wymagana reputacja w królestwie
        public Dictionary<string, int> furniture = new Dictionary<string, int>();   // id wyposażenia → cena bazowa
        public string note;                // czym ta osada wyróżnia się przy urządzaniu domu
        public string ownedDesc;           // opis na tabliczce po kupnie
        public string place;               // gdzie w osadzie stoi: near:plaza, near:dock, near:wall, near:<rodzaj budynku>, edge, inside (domyślnie)
    }

    [Serializable]
    public class StoryObjectDef
    {
        public string name, dialogue, landmark, monster, sprite;
        public int depth;  // −1: ostatni poziom lochu
        public string labelIf;   // podpis na mapie dopiero, gdy warunek spełniony (albo gdy postać zobaczy obiekt)
        public bool entrance;    // obiekt jest wejściem do podziemi lokacji (zamiast osobnego wejścia na mapie)
        public bool late;        // po stałych obiektach i pułapkach, dla zgodności starszych zapisów
        public string spawn;     // istota fabularna stojąca tuż przy obiekcie (np. Spętany Pokutnik przy kamieniach pokutnych)
        public string entry;     // punkt wejścia na mapie w miejscu obiektu (teleport:lokacja:punkt, wyjście z ukrytej lokacji)
    }

    [Serializable]
    public class RouteDef
    {
        public string a, b;
        public string type = "road";       // road, trail, wild, river, sea, pass
        public float km;                   // 0 = liczone z mapy
        public int fare;                   // cena bazowa za płatny przewóz; 0 = stawka za km
        public float danger = 0.1f;
        public List<P2> path = new List<P2>();   // opcjonalne punkty pośrednie
        public List<P2> mapPath = new List<P2>(); // przebieg rysowany na mapie, w kolejności od a do b
        public List<P2> mapJunctions = new List<P2>(); // punkty rozgałęzienia wspólnych odcinków
        public bool retired;               // odcinek zachowany dla podróży rozpoczętych w starszych zapisach
        public bool winterClosed;
        public string reqFlag;
        public string safeFlag;            // po tej fladze odcinek jest bezpieczniejszy (zob. Game.RouteDanger)
        public float safeDanger;
    }

    [Serializable]
    public class TravelModeDef
    {
        public string id, name, desc, icon;
        public Dictionary<string, float> kmPerDay = new Dictionary<string, float>();   // per typ trasy
        public float costPerKm;
        public float encounterMult = 1f;
        public bool needsMount;
        public bool needsSettlements;      // tylko między osadami (wóz, statek)
        public bool rationsIncluded;
        public bool protectsFromWeather;   // ochrona przed nocnym mrozem i pustynnym upałem
        public float feedPerDay;           // obrok dla konia
    }

    /// <summary>Napad na osadę (część 66, raids.json). Liczebność rośnie z poziomem postaci powyżej <c>minLevel</c>.</summary>
    [Serializable]
    public class RaidDef
    {
        public string id, name;
        public List<string> locations = new List<string>();
        public Dictionary<string, int> monsters = new Dictionary<string, int>();   // skład przy minLevel
        public int minLevel = 1;
        public float weight = 1f;
        public bool night;                   // tylko nocą
        public List<int> months = new List<int>();   // puste = cały rok
        public string origin = "edge";       // edge – krawędź mapy, dock – nabrzeże, residents – zarażeni mieszkańcy
        public string announce, victory, retreat;
        public int gold, rep;
    }

    [Serializable]
    public class EncounterDef
    {
        public string id, name, text;
        public string type = "fight";      // fight, merchant, rumor, find, weather, toll, event, ambush
        public List<string> biomes = new List<string>();
        public List<string> routeTypes = new List<string>();
        public List<string> routeLinks = new List<string>();   // pary węzłów a|b, w obu kierunkach
        public List<string> kingdoms = new List<string>();
        public Dictionary<string, float> monsters = new Dictionary<string, float>();
        public Dictionary<string, int> must = new Dictionary<string, int>();   // skład gwarantowany (reszta losowana z monsters)
        public int minCount = 1, maxCount = 3;
        public float weight = 1f;
        public bool night;
        public TravelWeatherDef weather;
        public List<int> seasonMonths = new List<int>();
        public List<LootEntry> loot = new List<LootEntry>();
        public string script;
        public int minDanger = 0;
        public string reqFlag;
        public List<DialogueOption> options = new List<DialogueOption>();
    }

    [Serializable]
    public class TravelWeatherDef
    {
        public int delay, fatigue, satiety, energy, coldDamage, difficulty;
    }

    // ---------- NPC, sklepy, dialogi ----------
    [Serializable]
    public class NpcDef
    {
        public string id, name, title, race, gender = "m", role, desc, wiki;
        public int combatLevel, combatHp;
        public int combatArmor = -1;
        public string dialogue;
        public string shop;
        public string sprite;
        public string outfit;
        public string god;
        public string successor;           // po śmierci (z ręki gracza) następnego dnia w tym samym miejscu staje następca
        public List<DeathDrop> deathDrops = new List<DeathDrop>();   // przedmioty fabularne wypadające z ciała (gdy warunek spełniony)
        public string deathJournal;
        public string deathScript;        // zapisuje śmierć nazwanej postaci także wtedy, gdy zabił ją ktoś inny
        public List<string> teaches = new List<string>();
        public string location;
        public bool startLocationOnly;
    }

    [Serializable]
    public class DeathDrop { public string item, cond; }

    public enum ShopStockRegion { Any, Coastal, Inland }

    [Serializable]
    public class ShopStockEntry : LootEntry
    {
        public ShopStockRegion region;
        public int price;                  // cena w walucie sklepu (np. świecidełkach); 0 – liczona z wartości
    }

    [Serializable]
    public class ShopDef
    {
        public string id, name;
        public List<ShopStockEntry> stock = new List<ShopStockEntry>();
        public List<string> buysTypes = new List<string>();   // jakie typy skupuje (puste = wszystko)
        public float priceMod = 1f;
        public float buyMod = 0.4f;        // ile płaci za towar
        public int restockDays = 5;
        public int gold = 300;
        public string currency;            // przedmiot-waluta (np. goblin_trinket); null – talary. Taki kupiec niczego nie skupuje
    }

    [Serializable]
    public class DialogueOption
    {
        public string text;
        public string next;                // id węzła lub "end"
        public string cond;                // warunki DSL
        public string act;                 // akcje DSL
        public bool once;
    }

    [Serializable]
    public class DialogueAlt
    {
        public string cond;                // warunki DSL
        public string text;                // tekst zastępujący (może mieć warianty „A||B”)
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public string text;                // „A||B||C” – losowany jeden wariant
        public string returnText;
        public List<DialogueAlt> alts;     // pierwszy pasujący zastępuje tekst (np. nocą, po zadaniu)
        public string speaker;
        public string act;                 // akcje przy wejściu w węzeł
        public List<DialogueOption> options = new List<DialogueOption>();
    }

    [Serializable]
    public class DialogueProfile
    {
        public string id;
        public Dictionary<string, string> lines = new Dictionary<string, string>();
    }

    [Serializable]
    public class DialogueDef
    {
        public string id;
        public string start = "start";
        public List<DialogueNode> nodes = new List<DialogueNode>();
        public List<DialogueProfile> profiles = new List<DialogueProfile>();
    }

    // ---------- zadania ----------
    [Serializable]
    public class QuestObjective
    {
        public string type = "talk";       // talk, kill, collect, reach, flag, deliver
        public string target;              // npc id / monster id / item id / location id / flag
        public int count = 1;
        public string location;            // opcjonalne zawężenie
        public string text;
        public string tag;                 // kill: tag potwora zamiast id
        public bool prior;                 // kill z lokacją: liczą się też zabici przed przyjęciem zadania
    }

    [Serializable]
    public class QuestStage
    {
        public string id;
        public string text;                // opis w dzienniku
        public List<QuestObjective> objectives = new List<QuestObjective>();
        public string alternative;         // warunek ukończenia etapu inną drogą
        public string onComplete;          // akcje DSL
        public string next;                // następny etap (pusty = zakończ zadanie)
        public string marker;              // lokacja do zaznaczenia na mapie
        public int level;                  // sugerowany poziom od tego etapu (0 = jak całe zadanie)
    }

    [Serializable]
    public class QuestDef
    {
        public string id, name, desc;
        public string resolution;
        public List<DialogueAlt> resolutionVariants = new List<DialogueAlt>();
        public bool main;
        public string giver;
        public List<string> npcs = new List<string>();   // zleceniodawca i miejsce rozliczenia – ich śmierć z ręki gracza kończy zadanie porażką
        public int level = 1;
        public List<QuestStage> stages = new List<QuestStage>();
        public int xp, gold;
        public List<LootEntry> rewards = new List<LootEntry>();
        public string onComplete;
        public string region;
    }

    [Serializable]
    public class ContractTemplate
    {
        public string id, type, title, text;   // type: hunt, gather, deliver
        public List<string> kingdoms = new List<string>();
        public List<string> targets = new List<string>();
        public int minCount = 3, maxCount = 6;
        public int rewardPer = 10;
        public int xp = 40;
        public int minLevel = 1;
    }

    [Serializable]
    public class BookDef
    {
        public string id, title, text, wiki;
    }

    [Serializable]
    public class FestivalDef
    {
        public string id, name, desc;      // desc – krótki komunikat na początku święta
        public string lore, place;         // opis i miejsce obchodów (okno kalendarza)
        public string note, noteCond;      // co czeka na postać (zadanie, jarmark) – pokazywane, gdy warunek DSL spełniony
        public string color;               // barwa święta w kalendarzu
        public int month = -1;             // -1 = dowolny
        public int dayFrom = 1, dayTo = 1; // dni miesiąca 1-35
        public string kingdom;             // null = cały Stary Kontynent
        public float priceMod = 1f;
        public string script;
    }
}
