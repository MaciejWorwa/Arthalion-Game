// Arthalion RPG - mapa lokalna: siatka kafli, obiekty interaktywne, istoty i przedmioty na ziemi.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class MapGrid
    {
        public readonly int w, h;
        public readonly ushort[] ground;
        public readonly ushort[] feature;
        public readonly byte[] variant;     // wariant graficzny
        public readonly bool[] explored;
        public readonly bool[] visible;
        public readonly byte[] zone;        // 0 = dzicz, 1 = osada (świadkowie herezji), 2 = wnętrze budynku
        public GameDB db;

        public MapGrid(GameDB db, int w, int h)
        {
            this.db = db; this.w = w; this.h = h;
            ground = new ushort[w * h]; feature = new ushort[w * h]; variant = new byte[w * h];
            explored = new bool[w * h]; visible = new bool[w * h]; zone = new byte[w * h];
        }
        public bool In(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;
        public bool In(P2 p) => In(p.x, p.y);
        public int I(int x, int y) => y * w + x;

        public TileDef G(int x, int y) => db.TileDefOf(ground[I(x, y)]);
        public TileDef F(int x, int y) => db.TileDefOf(feature[I(x, y)]);
        public void SetG(int x, int y, string t) { if (In(x, y)) ground[I(x, y)] = db.Tile(t); }
        public void SetF(int x, int y, string t) { if (In(x, y)) feature[I(x, y)] = t == null ? (ushort)0 : db.Tile(t); }
        public string GId(int x, int y) => In(x, y) ? db.TileDefOf(ground[I(x, y)]).id : null;
        public string FId(int x, int y) => In(x, y) ? db.TileDefOf(feature[I(x, y)]).id : null;
        public bool HasF(int x, int y) => In(x, y) && feature[I(x, y)] != 0;

        public bool TileWalkable(int x, int y) => TileWalkable(x, y, false);

        internal bool TileWalkable(int x, int y, bool besideDiagonalStep)
        {
            if (!In(x, y)) return false;
            var g = G(x, y);
            if (!g.walk || g.deep) return false;
            var f = F(x, y);
            return f.walk || (besideDiagonalStep && f.allowDiagonalPast);
        }
        public bool TileOpaque(int x, int y)
        {
            if (!In(x, y)) return true;
            if (G(x, y).opaque) return true;
            if (feature[I(x, y)] != 0 && F(x, y).opaque) return true;
            return false;
        }
        public float MoveCost(int x, int y)
        {
            float c = G(x, y).moveCost;
            if (feature[I(x, y)] != 0) c = Math.Max(c, F(x, y).moveCost);
            return c;
        }
    }

    public class MapObject
    {
        public int id;
        public string kind;      // door, chest, stairs_down, stairs_up, exit, plant, station, altar, notice, bed, sign, portal, corpse, well, lever, campfire
        public int x, y;
        public string sprite;
        public bool blocks, opaque;
        public bool open, used;
        public string data;      // np. id rośliny, id boga, cel wyjścia
        public string data2;
        public List<ItemStack> items = new List<ItemStack>();
        public int regrowDay = -1;
        public string name;
        public bool locked;
        public bool refillLock;
        public int lockLevel;
        public string script;
    }

    [Serializable]
    public class GroundItem
    {
        public int x, y;
        public ItemStack stack;
        public int day = -1;   // dzień upuszczenia (−1: położone przez generator mapy – nie znika)
    }

    public enum Faction { Player, Town, Beast, Monster, Undead, Bandit, Neutral, Critter }

    public abstract class Actor
    {
        public int uid;
        public string name;
        public int x, y;
        public int hp, maxHp;
        public long nextTime;
        public Faction faction;
        public List<StatusInstance> statuses = new List<StatusInstance>();
        public bool dead;
        public bool flipX;
        public P2 Pos => new P2(x, y);
        public abstract string Sprite { get; }
        public virtual int Speed => 100;
        public virtual int Level => 1;
        public bool Has(string status) { foreach (var s in statuses) if (s.id == status) return true; return false; }
        public StatusInstance GetStatus(string status) { foreach (var s in statuses) if (s.id == status) return s; return null; }
    }

    public class PlayerActor : Actor
    {
        public CharacterData data;
        public override string Sprite => "pc";
        public override int Level => data.level;
    }

    public class MonsterActor : Actor
    {
        public MonsterDef def;
        public int spawnId = -1;
        public bool aware;
        public int stealthPractice;          // ile kroków skradania przy tym wrogu już „policzono” do nauki (limit)
        public P2 home;
        public P2 lastSeen;
        public P2? roadPatrol;
        public bool patrolOutbound;
        public int lostTurns;
        public int abilityCd;
        public bool summoned;              // sojusznik gracza, w tym towarzysz i postacie ze scenariuszy
        public Actor summoner;              // tylko istoty przyzwane zdolnością lub przez AI
        public bool fleeing;
        public int fleeTurns;      // ile tur jeszcze ucieka
        public bool rallied;       // już raz uciekał – teraz walczy do końca
        public bool duelChampion;
        public bool provoked;   // neutralne istoty atakują dopiero sprowokowane
        public string pendingAb;   // zapowiedziany atak (windup): id zdolności
        public P2 pendingTarget;   // punkt, w który uderzy (linia przedłużona do zasięgu)
        public int pendingTurns;   // ile tur jeszcze zbiera moc
        public string role;        // rola w starciu z celem: runner, escort, guide, ritualist, raider, hunter
        public bool companion;     // oswojone zwierzę gracza (stan w GameState.companion)
        public bool raidAttacker;  // napastnik z napadu na osadę (Core/GameRaids.cs)
        public bool tameTried;     // była już próba oswojenia
        public bool tameBlocked;   // zaatakowane / zranione przez gracza lub towarzysza – nie da się oswoić
        public int levelOverride;  // towarzysz: poziom rośnie z postacią
        public int accBonus, evaBonus;
        public float dmgMult = 1f;
        // Amfiteatr (Core/GameArena.cs): istoty areny nie dają PD, łupów ani wpisu w bestiariuszu i nie są zapisywane
        public bool arena;
        public int arenaYield;              // człowiek poddaje się przy tylu % zdrowia (0 – walczy do końca)
        public string arenaRole;            // fighter, rival, target, boar, chochol
        public int arenaLane, arenaPoints, arenaDx;   // tor (0 = gracz), punkty za strącenie, kierunek ruchu dzika
        public bool ArenaScoringTarget => arena && arenaRole is ("target" or "boar" or "chochol");
        public bool arenaPhase2, arenaSecondWind, arenaNoted;
        public float abilityMult = 1f;      // wyrównanie mocy zdolności do skalowanego ataku
        public override string Sprite => def.sprite;
        public override int Speed => def.speed;
        public override int Level => levelOverride > 0 ? levelOverride : def.level;
    }

    public class NpcActor : Actor
    {
        public string npcId;      // definicja nazwana (opcjonalna)
        public NpcDef def;
        public string role;
        public string race;
        public string shop;
        public string dialogue;
        public string dialogueProfile;
        public string god;
        public bool hostile;
        public bool generic;
        public P2 home;
        public int wanderRadius = 4;
        public string outfit;
        public string gender = "m";
        public int level = 3;
        public int crimeCharged;      // pkt listu gończego już naliczone za tę ofiarę (napaść przed zabójstwem – różnicę dolicza Kill)
        public bool paladin;          // paladyn przy tronie: strażnik (role == guard) z silniejszymi statystykami i własną grafiką
        public MonsterDef combat;     // statystyki bojowe paladyna (ScaledDef); u zwykłych mieszkańców null
        /// <summary>Ciało do złożenia wyglądu (warstwy body_npc_*); sam wygląd – Looks.ForNpc.</summary>
        public override string Sprite => paladin ? "paladin" : "npc_" + (race ?? "human") + "_" + (Looks.NpcBodies.Contains(role ?? "") ? role : "villager") + "_" + gender;
        public override int Level => level;
        public string Title => def != null ? def.title : paladin ? (gender == "f" ? "Paladynka" : "Paladyn") : RoleName(role, gender);
        public static string RoleName(string role, string gender = "m")
        {
            if (gender == "f")
                switch (role)
                {
                    case "innkeeper": return "Karczmarka";
                    case "smith": return "Kowalka";
                    case "merchant": return "Kupcowa";
                    case "priest": return "Kapłanka";
                    case "alchemist": return "Alchemiczka";
                    case "guard": return "Strażniczka";
                    case "king": return "Władczyni";
                    case "stablemaster": return "Stajenna";
                    case "captain": return "Kapitan portu";
                    case "herbalist": return "Zielarka";
                    case "trainer": return "Nauczycielka";
                    case "noble": return "Szlachcianka";
                    case "refugee": return "Uchodźczyni";
                    case "hunter": return "Myśliwa";
                    case "druid": return "Druidka";
                    case "miner": return "Górniczka";
                    case "fisher": return "Rybaczka";
                    case "spectator": return "Widzka";
                    default: return "Mieszkanka";
                }
            switch (role)
            {
                case "innkeeper": return "Karczmarz";
                case "smith": return "Kowal";
                case "merchant": return "Kupiec";
                case "priest": return "Kapłan";
                case "alchemist": return "Alchemik";
                case "guard": return "Strażnik";
                case "king": return "Władca";
                case "stablemaster": return "Stajenny";
                case "captain": return "Kapitan portu";
                case "herbalist": return "Zielarka";
                case "trainer": return "Nauczyciel";
                case "noble": return "Szlachcic";
                case "refugee": return "Uchodźca";
                case "hunter": return "Myśliwy";
                case "druid": return "Druid";
                case "miner": return "Górnik";
                case "fisher": return "Rybak";
                case "spectator": return "Widz";
                default: return "Mieszkaniec";
            }
        }
    }

    public class Level
    {
        internal bool hasCustomSettlement;
        public string locationId;
        public int depth;
        public int floor;           // numer piętra wieży, 0 na powierzchni i w lochach
        public MapGrid map;
        public List<Actor> actors = new List<Actor>();
        public List<MapObject> objects = new List<MapObject>();
        public List<GroundItem> items = new List<GroundItem>();
        public List<SpawnPoint> spawns = new List<SpawnPoint>();
        public Dictionary<string, P2> entries = new Dictionary<string, P2>();   // punkty wejścia: "edge_n", "gate", "stairs_up"...
        public string biome;
        internal bool snowFree;
        public bool dark;           // loch – zawsze ciemno
        public bool settlement;     // osada – obowiązuje prawo
        public int jailX0 = -1, jailY0, jailX1, jailY1;   // cela aresztu (gdy jest)
        public string name;
        public bool isEncounter;
        public const int RoadExitHalfWidth = 2;
        public bool IsRoadEncounter => entries.ContainsKey("road_exit");
        public bool isDeathRealm;
        [NonSerialized] public List<LightSource> lights;   // źródła światła (liczone przy pierwszym użyciu)
        [NonSerialized] public bool[] litMask;              // pola widoczne z daleka nocą
        public List<LightSource> Lights() { if (lights == null) lights = Lighting.Collect(this); return lights; }
        public void InvalidateLights() { lights = null; litMask = null; }
        public string ambient;
        public int nextObjectId = 1;
        public readonly List<QuestTrail> questTrails = new List<QuestTrail>();
        public List<PendingNpc> pendingNpcs = new List<PendingNpc>();
        public List<MapLabel> labels = new List<MapLabel>();
        public List<RoofDef> roofs = new List<RoofDef>();      // dachy budynków (generowane z mapą, nie zapisywane)
        // dom na sprzedaż (Game.ApplyHouse): wnętrze, miejsca na wyposażenie, podpis na mapie
        public RectI houseRect;
        public Dictionary<string, P2> houseSpots = new Dictionary<string, P2>();
        public MapLabel houseLabel;
        // starcie z celem (Game.StartScenario): punkty sceny, trasa wozu, krąg rytuału
        public string scenario;
        public Dictionary<string, P2> marks = new Dictionary<string, P2>();
        public List<P2> route = new List<P2>();
        public List<P2> circle = new List<P2>();
        public RoofDef RoofAt(int x, int y) { foreach (var r in roofs) if (r.Covers(x, y)) return r; return null; }
        public MapLabel AddLabel(string text, int x, int y, string kind, int tx = -1, int ty = -1)
        {
            var label = new MapLabel { text = text, x = x, y = y, kind = kind, tx = tx < 0 ? x : tx, ty = ty < 0 ? y : ty };
            labels.Add(label);
            return label;
        }

        public string StairLabel(MapObject o)
        {
            if (!string.IsNullOrEmpty(o.name)) return o.name;
            if (o.kind == "stairs_up") return floor == 0 && depth == 1 ? "Wyjście na powierzchnię" : "Schody w górę";
            return floor == 1 ? "Zejście do podstawy wieży" : "Schody w dół";
        }

        public MapObject ObjectAt(int x, int y)
        {
            foreach (var o in objects) if (o.x == x && o.y == y) return o;
            return null;
        }
        public Actor ActorAt(int x, int y)
        {
            foreach (var a in actors) if (!a.dead && a.x == x && a.y == y) return a;
            return null;
        }
        public bool Blocked(int x, int y) => Blocked(x, y, false);

        bool Blocked(int x, int y, bool besideDiagonalStep)
        {
            if (!map.TileWalkable(x, y, besideDiagonalStep)) return true;
            var o = ObjectAt(x, y);
            if (o != null && o.blocks && !(o.kind == "door" && o.open)) return true;
            return false;
        }

        public bool BlocksDiagonalStep(int fromX, int fromY, int toX, int toY)
            => fromX != toX && fromY != toY
                && Blocked(toX, fromY, besideDiagonalStep: true)
                && Blocked(fromX, toY, besideDiagonalStep: true);

        public bool Opaque(int x, int y)
        {
            if (map.TileOpaque(x, y)) return true;
            var o = ObjectAt(x, y);
            if (o != null && o.opaque && !(o.kind == "door" && o.open)) return true;
            return false;
        }
        public MapObject AddObject(string kind, int x, int y, string sprite, bool blocks = false, bool opaque = false)
        {
            var o = new MapObject { id = nextObjectId++, kind = kind, x = x, y = y, sprite = sprite, blocks = blocks, opaque = opaque };
            objects.Add(o);
            return o;
        }
    }

    /// <summary>Podpis na mapie lokacji (M): budynek, plac, przystań, wejście do podziemi…</summary>
    public class MapLabel
    {
        public string text, kind;   // kind: inn, temple, smith, shop, alchemist, herbalist, stable, castle, guild, barracks, warehouse, plaza, dock, dungeon, gate, landmark
        public int x, y;
        public int tx = -1, ty = -1;   // pole, do którego prowadzi kliknięcie na mapie (np. przed drzwiami)
        public string cond, seen;      // podpis ukryty, dopóki warunek nie jest spełniony albo postać nie zobaczy pola (ox, oy)
        public bool showUnexplored;
        public int ox = -1, oy = -1;
    }

    public class PendingNpc
    {
        public string npc, role, race, shop, dialogue, god, name, outfit, reqVar;
        public int x, y;
    }

    public class SpawnPoint
    {
        public int id;
        public int x, y;
        public string monster;
        public bool restoreMissing;  // dodany punkt fabularny ma pojawić się również w starszym zapisie lokacji
        public bool night;
        public SpawnChanceDef chance;
    }
}
