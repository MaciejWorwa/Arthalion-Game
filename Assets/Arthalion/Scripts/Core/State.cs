// Arthalion RPG - stan gry zapisywany do pliku (postać, świat, zadania, czas).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count = 1;
        public int q;            // jakość (np. siła mikstury z alchemii)
        public int dur = -1;     // wytrzymałość (−1 = pełna)
        public int up;           // ulepszenie kowalskie +1..+3
        public List<string> runes;   // wyryte runy (null = brak)
        public int fuel = -1;    // źródło światła: tury palenia (−1 = pełne)
        public ItemStack() { }
        public ItemStack(string id, int count = 1, int q = 0) { this.id = id; this.count = count; this.q = q; }
        public ItemStack Clone() => new ItemStack(id, count, q) { dur = dur, up = up, runes = runes != null ? new List<string>(runes) : null, fuel = fuel };
        /// <summary>Zwykły egzemplarz (bez zużycia, ulepszeń, run i nadpalenia).</summary>
        public bool Plain => BasePlain && fuel < 0;
        /// <summary>Bez zużycia, ulepszeń i run (nadpalenie dozwolone – dotyczy tylko wierzchniej sztuki w stosie).</summary>
        public bool BasePlain => dur < 0 && up == 0 && (runes == null || runes.Count == 0);
        /// <summary>Czy dwa stosy można połączyć: ten sam przedmiot i jakość; nadpalona może być najwyżej jedna wierzchnia sztuka (np. pochodnia).</summary>
        public bool Stacks(ItemStack o) => o != null && o.id == id && o.q == q && BasePlain && o.BasePlain && (fuel < 0 || o.fuel < 0);
        /// <summary>Dołącza drugi stos do tego (paliwo nadpalonej sztuki przechodzi na wierzch).</summary>
        public void Absorb(ItemStack o) { count += o.count; if (fuel < 0) fuel = o.fuel; }
        public ItemStack One() { var c = Clone(); c.count = 1; return c; }
        /// <summary>Zdejmuje jedną sztukę ze stosu (wierzchnią – z jej paliwem); reszta stosu jest pełna.</summary>
        public ItemStack TakeOne() { var c = One(); count--; fuel = -1; return c; }
    }

    [Serializable]
    public class StatusInstance
    {
        public string id;
        public int turns;
        public int power = 1;
        public float strength = 1f;
        public string source;
        public bool elapseOnTravel;
    }

    [Serializable]
    public class TradePractice
    {
        public long balance, lowest, highest;
    }

    [Serializable]
    public class CharacterData
    {
        public const int HotbarSlots = 10;
        public string name = "Wędrowiec";
        public string race = "human", profession = "mercenary", god = "", homeland = "ligort", gender = "m";
        public int skin, hair;
        public string hairStyle, beard, eyes, mark;   // wygląd z kreatora (puste = domyślne dla rasy i płci, jak w dawnych zapisach)
        public string outfit;                         // ubiór (Looks.Outfits; puste = strój profesji); znaków (mark) kreator już nie oferuje – zostają z dawnych zapisów
        public int level = 1, xp, attrPoints, talentPoints;
        public Dictionary<string, int> attrs = new Dictionary<string, int>();
        public Dictionary<string, float> skills = new Dictionary<string, float>();
        public Dictionary<string, TradePractice> tradePractice = new Dictionary<string, TradePractice>();
        public int hp = 30, energy = 20;
        public float food = 80, fatigue = 0;
        public Dictionary<string, float> strain = new Dictionary<string, float>();
        public List<string> scars = new List<string>();
        public List<string> bonds = new List<string>();         // więzi z żywiołami po esencjach (Piętno tego żywiołu o połowę mniejsze)
        public List<string> abilities = new List<string>();
        public List<string> recipes = new List<string>();
        public List<string> licences = new List<string>();      // żywioły, na które gracz ma Znamię
        public float faith = 10;
        public List<ItemStack> inventory = new List<ItemStack>();
        public Dictionary<string, string> ammoPref = new Dictionary<string, string>();   // rodzina amunicji → wybrana odmiana (część 76)
        public Dictionary<string, ItemStack> equip = new Dictionary<string, ItemStack>();
        public Dictionary<string, ItemStack> altEquip = new Dictionary<string, ItemStack>();   // drugi zestaw broni (weapon, offhand) – zamiana klawiszem T
        public int weaponSet;                                                                   // który zestaw jest w rękach: 0 = I, 1 = II
        public List<StatusInstance> statuses = new List<StatusInstance>();
        public Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        public string lastOffensiveSpellElement;   // poprzedni żywioł w trwającym starciu, również po wczytaniu
        public int gold;
        public bool horse;
        public string horseName = "";
        public string horseCoat = "";       // maść konia (gniady, kary, siwy…)
        public HorseTraits horseTraits;
        public float horseFeedUsed;         // część porcji obroku od ostatniego karmienia
        public int horsePrice;              // za ile kupiony (sprzedaż za część tej kwoty)
        public bool mammoth;
        public string mammothName = "";
        public int mammothPrice;
        public float mammothFeedUsed;
        public List<string> hotbar = new List<string>();        // "a:id" zdolność, "i:id" przedmiot
        public List<string> altHotbar = new List<string>();
        public int hotbarPage;
        public List<string> ActiveHotbar => hotbarPage == 1 ? altHotbar : hotbar;
        public int kainerMarks;
        public List<string> kainerGifts = new List<string>();   // dary za Piętno przyjęte przy ołtarzu Kainera: drain, breath, shadow
        public float heresy;                                     // podejrzenie herezji 0-100
        public int kills;
        public Dictionary<string, int> killsByType = new Dictionary<string, int>();

        internal void NormalizeHotbars()
        {
            hotbar ??= new List<string>();
            altHotbar ??= new List<string>();
            if (hotbarPage != 1) hotbarPage = 0;
            foreach (var slots in new[] { hotbar, altHotbar })
            {
                if (slots.Count > HotbarSlots) slots.RemoveRange(HotbarSlots, slots.Count - HotbarSlots);
                while (slots.Count < HotbarSlots) slots.Add("");
                for (int i = 0; i < slots.Count; i++) slots[i] ??= "";
            }
        }
    }

    [Serializable]
    public class SavedActor
    {
        public string kind;      // monster, npc
        public string def;       // id definicji
        public int x, y, hp;
        public int maxHp;
        public int spawn;        // identyfikator punktu narodzin
        public int uid, summonerUid; // powiązanie aktorów w obrębie zapisu poziomu
        public bool hostile;
        public bool provoked, duelChampion;
        public int sleepTurns;
        public string role, npc, name, shop, dialogue, god, race, gender;
        public string dialogueProfile;
        public int homeX, homeY;
        public bool generic;
        public string outfit;
        public bool tameTried, tameBlocked;   // oswajanie: była już próba / zwierzę zaatakowane
        public bool raidAttacker;   // napastnik z trwającego napadu na osadę
        public int crimeCharged;    // pkt listu gończego naliczone za tę ofiarę (część 70)
        public bool paladin;        // paladyn przy tronie (część 70)
    }

    [Serializable]
    public class SavedObject
    {
        public int id;
        public bool open, used;
        public int regrowDay = -1;
        public List<ItemStack> items = new List<ItemStack>();
    }

    [Serializable]
    public class LevelState
    {
        public int depth;
        public int layoutVersion;
        public List<SavedActor> actors = new List<SavedActor>();
        public bool actorsSaved;
        public Dictionary<int, SavedObject> objects = new Dictionary<int, SavedObject>();
        public List<int> groundX = new List<int>();
        public List<int> groundY = new List<int>();
        public List<ItemStack> groundItems = new List<ItemStack>();
        public List<int> groundDay = new List<int>();   // dzień upuszczenia (dawne zapisy: brak – liczone od wczytania)
        public string explored;   // bitmapa odkrytych pól (base64)
        public int lastVisitDay;
        public List<int> deadSpawns = new List<int>();
        public Dictionary<int, int> respawnDay = new Dictionary<int, int>();
        public Dictionary<int, int> featureRegrow = new Dictionary<int, int>();   // pole (indeks mapy) → dzień odrośnięcia (np. nalot olbrzymiego grzyba)
    }

    [Serializable]
    public class TreasureVision
    {
        public string location;
        public int depth, chestId, x, y;
        public const int AreaSize = 12;
    }

    [Serializable]
    public class LocationState
    {
        public bool discovered, visited;
        public int visitCount;
        public Dictionary<string, LevelState> levels = new Dictionary<string, LevelState>();
        public Dictionary<string, List<ItemStack>> shopStock = new Dictionary<string, List<ItemStack>>();
        public Dictionary<string, int> shopRestockDay = new Dictionary<string, int>();
        public Dictionary<string, int> shopGold = new Dictionary<string, int>();
        public int horseSalesWeek = -1;
        public int horseSalesMask;
        public bool cleared;
    }

    [Serializable]
    public class QuestState
    {
        public string id;
        public string stage;
        public bool done, failed;
        public string resolution;
        public Dictionary<string, int> progress = new Dictionary<string, int>();
        public int startDay;
        public List<string> log = new List<string>();
    }

    public enum ContractOutcome { Unknown, Completed, Expired }

    [Serializable]
    public class ContractState
    {
        public string id;          // unikalne
        public string template;
        public string type;        // hunt, gather, deliver
        public string target;      // potwór / przedmiot / lokacja docelowa
        public int count, progress;
        public string giverLocation;
        public string destLocation;
        public int reward, xp;
        public int deadlineDay;
        public int endDay = -1;
        public int completionDays;
        public string title, text;
        public string hint;                                   // „Gdzie szukać: …” (miejsca w okolicy tablicy)
        public List<string> hintLocs = new List<string>();     // te miejsca – odkrywane na mapie po przyjęciu
        // dostawa do rąk własnych: adresat w miejscu doręczenia (postać nazwana albo mieszkaniec przy swoim fachu)
        public string recipientName, recipientTitle, recipientRole, recipientRace, recipientGender, recipientNpc;
        public bool accepted, done, abandoned;
        public ContractOutcome outcome;
        // kilka rodzajów celów w jednym kontrakcie (trudne kontrakty); puste – jeden cel: target/count/progress.
        // Przy kilku celach target to pierwszy z nich, a count/progress to sumy (postęp każdego celu najwyżej do jego liczby).
        public List<ContractGoal> goals = new List<ContractGoal>();
        public bool hard;   // trudny kontrakt od 10. poziomu – tylko do doboru tablicy, interfejs go nie wyróżnia

        public bool IsInHistory(int day) => done && endDay >= 0 && endDay >= day - Calendar.DaysPerYear;
    }

    /// <summary>Jeden z celów kontraktu wielocelowego: istota, ile sztuk i ile już ubito.</summary>
    [Serializable]
    public class ContractGoal
    {
        public string target;
        public int count, progress;
    }

    [Serializable]
    public class TimeState
    {
        public int day;            // dzień od początku gry (0..)
        public int minute;         // minuta doby 0..1439
        public int second;
        public int year = 1046;
        public int dayOfYearStart = 36;
    }

    [Serializable]
    public class GameState
    {
        public int version = 1;
        public long seed;
        public CharacterData pc = new CharacterData();
        public TimeState time = new TimeState();
        public string mode = "local";      // local, world
        public string location;            // bieżąca lokacja
        public int depth;                  // poziom lochu (0 = powierzchnia)
        public int px, py;
        public string worldNode;           // węzeł mapy świata, w którym stoi gracz
        public Dictionary<string, LocationState> locations = new Dictionary<string, LocationState>();
        public Dictionary<string, QuestState> quests = new Dictionary<string, QuestState>();
        public List<ContractState> contracts = new List<ContractState>();
        public int completedContracts = -1;   // -1 w zapisie bez licznika
        public List<string> unlockedAchievements = new List<string>();
        public List<string> legendaryFound = new List<string>();   // legendarne przedmioty zdobyte choć raz (Kolekcjoner)
        public Dictionary<string, int> vars = new Dictionary<string, int>();      // flagi i zmienne fabularne
        public Dictionary<string, int> reputation = new Dictionary<string, int>();
        public string roamingThoughtThiefLocation;   // las zamieszkany przez nocnego Złodzieja Myśli do jego śmierci
        public string lastShrine;          // miejsce wskrzeszenia
        public bool hardcore;
        public int deaths;
        public List<string> journal = new List<string>();
        public int contractCounter;
        public string encounterReturn;     // gdzie wraca gracz po walce w drodze
        public string travelDest;
        public string travelMode;
        public float travelKmLeft;
        public float travelCalmDays;       // ile standardowych dni drogi zostało do końca przerwy po zdarzeniu w podróży
        public float travelWeatherFatigue; // starsze zapisy: zmęczenie pogodowe zawarte już w pc.fatigue
        public float travelArrivalFatigue;  // doliczane do zwykłego zmęczenia przy końcu podróży
        public bool pendingWristInjury;
        public List<string> knownSeaPassages = new List<string>();
        public Dictionary<string, PortOrder> portOrders = new Dictionary<string, PortOrder>();
        public TravelMerchantVisit travelMerchant;
        public float travelFoodAcc;
        public List<string> travelPath = new List<string>();
        public List<string> travelLegModes = new List<string>();   // środek transportu na każdym odcinku (wybrany w planie)
        public List<string> travelLegTypes = new List<string>();   // rodzaj drogi na każdym odcinku, także przy równoległych trasach
        public string pendingTravelRoute;
        public int playTimeSeconds;
        public JailState jail;             // wyrok w areszcie (null = wolność)
        public Dictionary<string, int> robbed = new Dictionary<string, int>();   // dzień ostatniej próby kradzieży
        public Dictionary<string, PickpocketHistory> pickpocketHistory = new Dictionary<string, PickpocketHistory>();
        public Dictionary<string, int> waits = new Dictionary<string, int>();    // działania z odnowieniem (studnia) → minuta gry, od której znów można
        public Dictionary<string, List<ItemStack>> houseStorage = new Dictionary<string, List<ItemStack>>();   // skrzynie we własnych domach (lokacja → zawartość)
        public EncounterSave encounter;    // trwająca walka w drodze – po wczytaniu zaczyna się od nowa (bez ucieczki przez zapis)
        public TrailAttempt trailAttempt;
        public TreasureVision treasureVision;
        public CompanionState companion;   // oswojone zwierzę (null = brak)
        public RaidState raid;             // trwający napad na osadę (null = brak)
        public int lastRaidDay = -1000;    // dzień ostatniego napadu (dowolnej osady)
        public Dictionary<string, int> raidDays = new Dictionary<string, int>();   // osada → dzień ostatniego napadu
        public ArenaState arena;           // Amfiteatr w Kaldornie (null = jeszcze nie walczył)
    }

    [Serializable]
    public class PortOrder
    {
        public string item, secondItem;
        public int remaining, secondRemaining, heardDay;
        public int expiresAt = -1;  // pierwsze dopłynięcie uruchamia termin

        public bool HasRemaining => remaining > 0 || secondRemaining > 0;

        public int RemainingFor(string itemId)
            => itemId == item ? remaining : itemId == secondItem ? secondRemaining : 0;

        public void Fulfill(string itemId, int count)
        {
            if (itemId == item) remaining = Math.Max(0, remaining - count);
            else if (itemId == secondItem) secondRemaining = Math.Max(0, secondRemaining - count);
        }
    }

    [Serializable]
    public class TravelMerchantVisit
    {
        public string profile, text;
        public List<ItemStack> stock = new List<ItemStack>();
        public int gold = 250;
    }

    /// <summary>Amfiteatr w Kaldornie (Core/GameArena.cs): postęp w drabince walk, wygrane do odebrania, zawody festiwalowe.</summary>
    [Serializable]
    public class ArenaState
    {
        public int beaten;                 // ile kolejnych walk wygrano (0–10; 10 = Mistrz Areny)
        public int wins, defeats;
        public Dictionary<string, int> losses = new Dictionary<string, int>();   // walka (1–10) → porażki
        public ArenaBout bout;             // trwająca walka albo zawody (null = brak)
        public bool gateOpen;              // po walce krata stoi otwarta, dopóki gracz nie wróci do przedsionka
        public int pendingGold, pendingXp, pendingTier;   // wygrana do odebrania u Mistrza Igrzysk
        public string pendingPrize;        // trofeum zawodów do odebrania
        public int championDay = -1;       // dzień odebrania tytułu Mistrza Areny
        public Dictionary<string, int> festivalYear = new Dictionary<string, int>();     // zawody → rok ostatniego startu
        public Dictionary<string, int> festivalPlaces = new Dictionary<string, int>();   // "zawody_miejsce" → ile razy
        public List<string> trophies = new List<string>();   // zawody, za które dostał już trofeum
    }

    /// <summary>Trwająca walka na piasku Amfiteatru (kind: tier, tourney, archery, magic).</summary>
    [Serializable]
    public class ArenaBout
    {
        public string kind;
        public int tier;                   // walka 1–10
        public int level;                  // poziom przeciwników (w zawodach – poziom postaci przy zapisie)
        public int stake;
        public bool rematch;               // powtórka po zdobyciu tytułu (bez PD)
        public int startDay;
        public bool started;               // false – zapisany, czeka na przejście kraty na piasek; true – walka trwa
        public string result;              // null, "win", "lose", "done" – rozstrzygane, gdy przyjdzie kolej gracza
        public int companionStay = -1;     // tryb towarzysza przed walką (−1 – bez towarzysza)
        public int score, rounds, roundsMax, round, wave, spawnSeq;
        public int[] rivalScores;
        public List<ArenaSavedTarget> targets;
        public bool sharedTargets;
        public bool heresyNoted;           // trybuny już widziały czary bez Znamienia w tej walce
    }

    [Serializable]
    public class ArenaSavedTarget
    {
        public string id, role;
        public int x, y, hp, maxHp, lane, points, dx;
        public List<StatusInstance> statuses;
    }

    /// <summary>Trwający napad na osadę, w której jest gracz (Core/GameRaids.cs).</summary>
    [Serializable]
    public class RaidState
    {
        public string id, location;
        public int startMinute;            // minuta gry (dzień × 1440 + minuta doby) rozpoczęcia
        public int raiders, killedByPlayer, residentsLost, guardsLost;
        public int xp;                     // premia PD za obronę (¼ PD napastników)
        public float scale = 1f;
    }

    /// <summary>Oswojone zwierzę: gatunek, imię, więź, tryb i miejsce, gdy nie idzie z graczem.</summary>
    [Serializable]
    public class CompanionState
    {
        public string species;             // id potwora (wolf, wild_dog, bear, peszak, lisciopior, blyskolot)
        public string name;
        public int hp = -1;                // −1 = pełne
        public float bond = 20;            // więź 0–100
        public string combat = "offensive";   // offensive / defensive
        public bool stay;                  // stój (true) / podążaj (false)
        public bool away;                  // nie idzie z graczem – czeka w loc/depth/x/y
        public string loc;
        public int depth;
        public int x = -1, y = -1;         // −1 = legowisko (dom albo świątynia)
        public int postX = -1, postY = -1; // posterunek w trybie „stój”
        public bool wounded, bandaged, woundFed;
        public int lastTreatDay = -1;
        public int tamedDay;
        public int deaths;
        public string den;                 // wybrany dom-legowisko (puste = ostatnio kupiony)
        public int recallTurns;            // >0 – gwizd: tyle tur do przybycia
        public long seenAt;                // minuta gry, kiedy ostatnio był z graczem (leczenie z upływem czasu)
    }

    [Serializable]
    public class PickpocketHistory
    {
        public int refillDay;
        public int alertness;
    }

    /// <summary>Walka w drodze zapisana w trakcie: skład przeciwników, kraina i czy na pokładzie statku.</summary>
    [Serializable]
    public class EncounterSave
    {
        public string biome, name, kingdom;
        public List<string> monsters = new List<string>();
        public bool sea, alerted;
        public List<GroundItem> lootAfterVictory;   // null, dopóki trwa walka ze smokiem morskim
    }

    /// <summary>Pobyt w areszcie: kiedy koniec wyroku, co zabrano do depozytu, czy więzień uciekł.</summary>
    [Serializable]
    public class JailState
    {
        public string loc;                 // lokacja z aresztem
        public string kingdom;
        public int releaseAt;              // minuta gry (dzień × 1440 + minuta), kiedy kończy się wyrok
        public int hours;
        public bool served, escaped, wantedSet;
        public int tier;                   // stopień przestępstwa, za które wyrok (1–2; 0 w dawnych zapisach = 1) – ucieczka zachowuje go na liście gończym
        public int cellX0, cellY0, cellX1, cellY1;   // granice celi
        public List<ItemStack> deposit = new List<ItemStack>();
        public Dictionary<string, ItemStack> depositEquip = new Dictionary<string, ItemStack>();
        public int depositGold;
        public bool InCell(int x, int y) => x >= cellX0 && x <= cellX1 && y >= cellY0 && y <= cellY1;
    }
}
