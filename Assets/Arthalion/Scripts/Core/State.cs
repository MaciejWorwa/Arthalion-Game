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
        public ItemStack() { }
        public ItemStack(string id, int count = 1, int q = 0) { this.id = id; this.count = count; this.q = q; }
        public ItemStack Clone() => new ItemStack(id, count, q);
    }

    [Serializable]
    public class StatusInstance
    {
        public string id;
        public int turns;
        public int power = 1;
        public string source;
    }

    [Serializable]
    public class CharacterData
    {
        public string name = "Wędrowiec";
        public string race = "human", profession = "mercenary", god = "", homeland = "ligort", gender = "m";
        public int skin, hair;
        public int level = 1, xp, attrPoints, talentPoints;
        public Dictionary<string, int> attrs = new Dictionary<string, int>();
        public Dictionary<string, float> skills = new Dictionary<string, float>();
        public int hp = 30, energy = 20;
        public float food = 80, fatigue = 0;
        public Dictionary<string, float> strain = new Dictionary<string, float>();
        public List<string> scars = new List<string>();
        public List<string> abilities = new List<string>();
        public List<string> recipes = new List<string>();
        public List<string> licences = new List<string>();      // żywioły, na które gracz ma Znamię
        public float faith = 10;
        public List<ItemStack> inventory = new List<ItemStack>();
        public Dictionary<string, ItemStack> equip = new Dictionary<string, ItemStack>();
        public List<StatusInstance> statuses = new List<StatusInstance>();
        public Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        public int gold;
        public bool horse;
        public string horseName = "";
        public string horseCoat = "";       // maść konia (gniady, kary, siwy…)
        public int horsePrice;              // za ile kupiony (sprzedaż za część tej kwoty)
        public List<string> hotbar = new List<string>();        // "a:id" zdolność, "i:id" przedmiot
        public int kainerMarks;
        public float heresy;                                     // podejrzenie herezji 0-100
        public int kills;
        public Dictionary<string, int> killsByType = new Dictionary<string, int>();
    }

    [Serializable]
    public class SavedActor
    {
        public string kind;      // monster, npc
        public string def;       // id definicji
        public int x, y, hp;
        public int spawn;        // identyfikator punktu narodzin
        public bool hostile;
        public string role, npc, name, shop, dialogue, god, race;
        public int homeX, homeY;
        public bool generic;
        public string outfit;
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
        public List<SavedActor> actors = new List<SavedActor>();
        public bool actorsSaved;
        public Dictionary<int, SavedObject> objects = new Dictionary<int, SavedObject>();
        public List<int> groundX = new List<int>();
        public List<int> groundY = new List<int>();
        public List<ItemStack> groundItems = new List<ItemStack>();
        public string explored;   // bitmapa odkrytych pól (base64)
        public int lastVisitDay;
        public List<int> deadSpawns = new List<int>();
        public Dictionary<int, int> respawnDay = new Dictionary<int, int>();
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
        public bool cleared;
    }

    [Serializable]
    public class QuestState
    {
        public string id;
        public string stage;
        public bool done, failed;
        public Dictionary<string, int> progress = new Dictionary<string, int>();
        public int startDay;
        public List<string> log = new List<string>();
    }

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
        public string title, text;
        public bool accepted, done, abandoned;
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
        public Dictionary<string, int> vars = new Dictionary<string, int>();      // flagi i zmienne fabularne
        public Dictionary<string, int> reputation = new Dictionary<string, int>();
        public string lastShrine;          // miejsce wskrzeszenia
        public bool hardcore;
        public int deaths;
        public List<string> journal = new List<string>();
        public int contractCounter;
        public string encounterReturn;     // gdzie wraca gracz po walce w drodze
        public string travelDest;
        public string travelMode;
        public float travelKmLeft;
        public List<string> travelPath = new List<string>();
        public List<string> travelLegModes = new List<string>();   // środek transportu na każdym odcinku (wybrany w planie)
        public string pendingTravelRoute;
        public int playTimeSeconds;
    }
}
