using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Arthalion;

// Symulator walk na prawdziwym rdzeniu gry: postać (build) kontra skład przeciwników na mapie starcia w drodze.
// Bot gracza: zdolności z listy (gdy można), inaczej strzał / cios / krok w stronę najbliższego wroga. Bez mikstur.
class Program
{
    static GameDB db;
    static GameDB LoadDB(string dir)
    {
        var d = new GameDB();
        var files = Directory.GetFiles(dir, "*.json").Select(f => new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f)));
        d.Load(files);
        return d;
    }

    public class Eq { public string id; public int q, up; public string[] runes; public Eq(string id, int q = 0, int up = 0, params string[] runes) { this.id = id; this.q = q; this.up = up; this.runes = runes; } }
    public class Build
    {
        public string name, race = "human", prof = "mercenary", god = "", element;
        public int level = 1;
        public Dictionary<string, int> attrs = new Dictionary<string, int>();
        public Dictionary<string, float> skills = new Dictionary<string, float>();
        public Dictionary<string, Eq> equip;   // null = start profesji
        public string[] abilities = new string[0];   // używane w walce (kolejność = priorytet)
        public string[] passives = new string[0];
        public int potions = 0;
        public Dictionary<string,int> throwables = new Dictionary<string,int>();
    }

    class Result { public int wins, losses, timeouts; public double hpLeftSum, turnsSum, strainSum; public int n; }

    static Game Setup(Build b, int seed)
    {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Sim", race = b.race, profession = b.prof, god = b.god, homeland = "ligort", seed = seed, startElement = b.element });
        var c = g.state.pc;
        c.level = b.level;
        foreach (var kv in b.attrs) c.attrs[kv.Key] = kv.Value;
        foreach (var kv in b.skills) c.skills[kv.Key] = kv.Value;
        if (b.equip != null)
        {
            c.equip.Clear();
            foreach (var kv in b.equip)
                c.equip[kv.Key] = new ItemStack(kv.Value.id, 1, kv.Value.q) { up = kv.Value.up, runes = kv.Value.runes != null && kv.Value.runes.Length > 0 ? kv.Value.runes.ToList() : null };
        }
        foreach (var a in b.abilities.Concat(b.passives)) if (!c.abilities.Contains(a)) c.abilities.Add(a);
        c.inventory.RemoveAll(s => db.Item(s.id)?.type == "consumable");
        foreach (var am in new[] { "arrows", "bolts", "powder_shot" }) g.AddItem(am, 200, false);
        if (b.potions > 0) g.AddItem("healing_potion", b.potions, false);
        foreach (var kv in b.throwables) g.AddItem(kv.Key, kv.Value, false, 1);
        c.food = 80; c.fatigue = 0; c.xp = -100000000;
        c.altEquip = null;
        g.stats.Recalc();
        c.hp = g.stats.MaxHp; c.energy = g.stats.MaxEnergy;
        return g;
    }

    static bool Hostile(Game g, Actor a) => !a.dead && g.IsHostileToPlayer(a);

    static Result Fight(Build b, Dictionary<string, int> foes, int trials, string biome = "plains")
    {
        var r = new Result();
        for (int t = 0; t < trials; t++)
        {
            var g = Setup(b, 1000 + t * 7919);
            var ids = new Dictionary<string, float>();
            foreach (var kv in foes) ids[kv.Key] = 1;
            g.StartEncounterBattle(biome, ids, foes.Values.Sum(), "Symulacja", "ligort", foes, false, true);
            int turns = 0; bool done = false;
            var c = g.state.pc;
            while (turns < 400)
            {
                if (g.player.dead || g.gameOver || g.level == null || g.level.isDeathRealm || g.state.deaths > 0 || g.state.encounter == null) { r.losses++; done = true; break; }
                var foesAlive = g.level.actors.Where(a => a is MonsterActor && Hostile(g, a)).ToList();
                if (foesAlive.Count == 0) { r.wins++; r.hpLeftSum += c.hp / (double)g.stats.MaxHp; r.turnsSum += turns; r.strainSum += g.stats.StrainSum; done = true; break; }
                var tgt = foesAlive.OrderBy(a => P2.Cheb(a.Pos, g.player.Pos)).First();
                int dist = P2.Cheb(tgt.Pos, g.player.Pos);
                bool acted = false;
                // mikstura przy niskim zdrowiu
                if (b.potions > 0 && c.hp < g.stats.MaxHp * 0.35 && g.CountItem("healing_potion") > 0)
                {
                    int idx = c.inventory.FindIndex(s => s.id == "healing_potion");
                    int before = g.CountItem("healing_potion");
                    g.UseInventoryItem(idx);
                    acted = g.CountItem("healing_potion") < before;
                }
                if (!acted)
                    foreach (var ti in b.throwables.Keys)
                        if (g.CountItem(ti) > 0 && dist >= 2 && Fov.LineOfSight(g.level, g.player.Pos, tgt.Pos) && g.ThrowItem(ti, tgt.Pos)) { acted = true; break; }
                if (!acted)
                    foreach (var ab in b.abilities)
                    {
                        var ad = db.Ability(ab);
                        if (ad == null) continue;
                        P2 target = ad.target == "self" ? g.player.Pos : tgt.Pos;
                        if (ad.target == "self" && dist > 2) continue;   // wzmocnienia dopiero przy wrogu
                        if (ad.heal > 0 && c.hp > g.stats.MaxHp * 0.5) continue;
                        if (g.CanUseAbility(ab, target, out _) != null) continue;
                        if (ad.kind == "melee" && dist > Math.Max(1, ad.range) && ad.moveTo <= 0) continue;
                        if (g.UseAbility(ab, target)) { acted = true; break; }
                    }
                if (!acted)
                {
                    var ws = g.stats.WeaponStats;
                    if (ws.range > 1 && dist > 1 && dist <= ws.range && g.HasAmmo() && Fov.LineOfSight(g.level, g.player.Pos, tgt.Pos)) acted = g.ShootAt(tgt.Pos);
                    else if (dist <= 1) { g.AttackDirection(tgt.x - g.player.x, tgt.y - g.player.y); acted = true; }
                    else
                    {
                        var path = PathFinder.Find(g.level, g.player.Pos, tgt.Pos, 4000);
                        if (path != null && path.Count > 0) acted = g.TryMove(path[0].x - g.player.x, path[0].y - g.player.y);
                        if (!acted) { g.Wait(); acted = true; }
                    }
                }
                turns++;
            }
            if (!done) r.timeouts++;
            r.n++;
        }
        return r;
    }

    static Dictionary<string, int> A(string s) => s.Split(',').Select(p => p.Split('*')).ToDictionary(p => p[0].Trim(), p => p.Length > 1 ? int.Parse(p[1]) : 1);
    static Dictionary<string, int> At(int sila, int zr, int kond, int per, int wola, int ogl) => new Dictionary<string, int> { ["sila"] = sila, ["zrecznosc"] = zr, ["kondycja"] = kond, ["percepcja"] = per, ["wola"] = wola, ["oglada"] = ogl };


    static void Census()
    {
        var gen = new MapGenerator(db);
        var byLevel = new SortedDictionary<int, (int n, long xp)>();
        long total = 0, totalWild = 0; int locs = 0;
        var rows = new List<(string, int, int, long)>();
        foreach (var l in db.locations.Values)
        {
            int depths = 1 + (l.dungeon != null ? l.dungeon.levels : 0);
            for (int d = 0; d < depths; d++)
            {
                Level lv;
                try { lv = gen.Generate(l, d, 12345 + Rng.Hash(l.id), false); } catch { continue; }
                long xp = 0; int n = 0;
                foreach (var sp in lv.spawns)
                {
                    var md = db.Monster(sp.monster);
                    if (md == null || md.xp <= 0 || md.ai == "critter" || md.tags.Contains("ally")) continue;
                    float ch = sp.night ? 0.5f : 1f;
                    xp += (long)(md.xp * ch); n++;
                    var cur = byLevel.TryGetValue(md.level, out var v) ? v : (0, 0L);
                    byLevel[md.level] = (cur.Item1 + 1, cur.Item2 + (long)(md.xp * ch));
                }
                total += xp; locs++;
                rows.Add((l.id + (d > 0 ? "/" + d : ""), l.danger, n, xp));
            }
        }
        Console.WriteLine("Lokacji/poziomów: " + locs + ", PD za jednokrotne wybicie wszystkich istot: " + total);
        foreach (var kv in byLevel) Console.WriteLine($"  istoty poz. {kv.Key,2}: {kv.Value.n,4} szt., {kv.Value.xp,6} PD");
        foreach (var r in rows.OrderByDescending(x => x.Item4).Take(15)) Console.WriteLine($"  {r.Item1,-28} danger {r.Item2} n={r.Item3} xp={r.Item4}");
    }
    // ---------------- Amfiteatr (część 79): walki drabinki i zawody Festiwalu Łowieckiego
    class ArenaRes { public int wins, n, timeouts; public double hpSum, turnsSum, scoreSum; public int firstPlaces; }

    static ArenaRes ArenaRun(Build b, int tier, string contest, int trials)
    {
        var r = new ArenaRes();
        for (int t = 0; t < trials; t++)
        {
            var g = Setup(b, 2000 + t * 7919);
            var c = g.state.pc;
            c.gold = 1000000;
            if (ArenaPotions > 0) g.AddItem("healing_potion", ArenaPotions, false);
            g.state.time.dayOfYearStart = 6 * Calendar.DaysPerMonth + 2 - g.state.time.day;   // Festiwal Łowiecki (zawody)
            g.EnterLocation(Game.ArenaLocation, "start");
            g.state.arena = new ArenaState { beaten = Math.Max(0, tier - 1) };
            c.hp = g.stats.MaxHp; c.energy = g.stats.MaxEnergy;
            g.player.x = 24; g.player.y = 34;   // przedsionek – tam przyjmuje zapisy Mistrz Igrzysk
            bool ok = contest == null ? g.ArenaStartTier(tier) : g.ArenaStartContest(contest);
            if (!ok) { r.n++; continue; }
            g.player.x = 24; g.player.y = 24; g.Wait();   // przejście przez kratę – walka się zaczyna
            var bout = g.state.arena.bout;
            int turns = 0;
            while (g.state.arena.bout != null && turns < 600 && !g.gameOver)
            {
                var foes = g.level.actors.OfType<MonsterActor>().Where(m => m.arena && !m.dead && m.arenaRole != "spectator").ToList();
                if (foes.Count == 0) { g.Wait(); turns++; continue; }
                var tgt = foes.OrderBy(a => P2.Cheb(a.Pos, g.player.Pos)).First();
                if (contest == "archery" && SmartContest)   // najwięcej punktów: dzik, potem najdalsze tarcze w zasięgu
                    tgt = foes.Where(a => Fov.LineOfSight(g.level, g.player.Pos, a.Pos) && P2.Cheb(a.Pos, g.player.Pos) <= g.stats.WeaponStats.range)
                              .OrderByDescending(a => (a.arenaPoints + 1.0) / Math.Max(1, (a.hp + 9) / 10)).FirstOrDefault() ?? tgt;
                if (contest == "magic" && SmartContest)     // najbliżej linii
                    tgt = foes.OrderByDescending(a => a.y).First();
                int dist = P2.Cheb(tgt.Pos, g.player.Pos);
                bool acted = false;
                if (ArenaPotions > 0 && c.hp < g.stats.MaxHp * 0.45 && g.CountItem("healing_potion") > 0)
                {
                    int before = g.CountItem("healing_potion");
                    g.UseInventoryItem(c.inventory.FindIndex(s => s.id == "healing_potion"));
                    acted = g.CountItem("healing_potion") < before;
                }
                if (!acted)
                foreach (var ab in b.abilities)
                {
                    var ad = db.Ability(ab);
                    if (ad == null) continue;
                    P2 target = ad.target == "self" ? g.player.Pos : tgt.Pos;
                    // obszarowe: w środek największej grupy w zasięgu
                    if (ad.radius > 0 && ad.target != "self")
                    {
                        var best = foes.Where(f => P2.Cheb(f.Pos, g.player.Pos) <= Math.Max(1, ad.range) && Fov.LineOfSight(g.level, g.player.Pos, f.Pos))
                                       .OrderByDescending(f => foes.Count(o => P2.Cheb(o.Pos, f.Pos) <= ad.radius)).FirstOrDefault();
                        if (best != null) target = best.Pos;
                        if (P2.Cheb(target, g.player.Pos) <= ad.radius) continue;   // nie w siebie
                    }
                    if (ad.target == "self" && dist > 2 && ad.heal <= 0) continue;
                    if (ad.heal > 0 && c.hp > g.stats.MaxHp * 0.6) continue;
                    if (g.CanUseAbility(ab, target, out _) != null) continue;
                    if (ad.kind == "melee" && dist > Math.Max(1, ad.range) && ad.moveTo <= 0) continue;
                    if (g.UseAbility(ab, target)) { acted = true; break; }
                }
                if (!acted)
                {
                    var ws = g.stats.WeaponStats;
                    if (ws.range > 1 && dist > 1 && dist <= ws.range && g.HasAmmo() && Fov.LineOfSight(g.level, g.player.Pos, tgt.Pos)) acted = g.ShootAt(tgt.Pos);
                    else if (dist <= 1 && g.ArenaForbids("melee") == null) { g.AttackDirection(tgt.x - g.player.x, tgt.y - g.player.y); acted = true; }
                    else if (contest == null || contest == "tourney")
                    {
                        var path = PathFinder.Find(g.level, g.player.Pos, tgt.Pos, 4000);
                        if (path != null && path.Count > 0) acted = g.TryMove(path[0].x - g.player.x, path[0].y - g.player.y);
                    }
                    if (!acted) g.Wait();
                }
                turns++;
            }
            r.n++;
            if (Environment.GetEnvironmentVariable("ARENA_TRACE") == "1" && t == 0) foreach (var mm in g.log.Skip(Math.Max(0, g.log.Count - 40))) Console.WriteLine("   | " + mm.text);
            if (g.state.arena.bout != null) { r.timeouts++; continue; }
            r.turnsSum += turns;
            if (contest == null || contest == "tourney")
            {
                bool won = contest == null ? g.state.arena.beaten >= tier : bout.result == "win" && bout.round >= Game.ArenaTourneyRounds;
                if (won) { r.wins++; r.hpSum += c.hp / (double)g.stats.MaxHp; }
            }
            else
            {
                r.scoreSum += bout.score;
                var rivals = g.ArenaRivals(contest);
                if (rivals.All(x => x.score < bout.score)) r.firstPlaces++;
            }
        }
        return r;
    }

    static int ArenaPotions = int.TryParse(Environment.GetEnvironmentVariable("ARENA_POTIONS"), out var ap) ? ap : 0;
    static bool SmartContest = Environment.GetEnvironmentVariable("ARENA_SMART") == "1";
    static void ArenaMain(string[] args)
    {
        int trials = args.Length > 2 ? int.Parse(args[2]) : 20;
        var levels = args.Length > 3 ? args[3].Split(',').Select(int.Parse).ToArray() : new[] { 5, 10, 18, 25 };
        string only = args.Length > 4 ? args[4] : null;
        foreach (var lvl in levels)
        {
            Console.WriteLine($"\n=== AMFITEATR, postacie poz. {lvl} === (komórka: % wygranych / % zdrowia po wygranej)");
            Console.Write("build".PadRight(30));
            for (int i = 1; i <= Game.ArenaTiers.Length; i++) Console.Write(("W" + i).PadRight(10));
            Console.WriteLine("turniej   łuk(pkt/1.m.)  magia(pkt/1.m.)");
            foreach (var b in Builds.All().Where(x => x.level == lvl && (only == null || x.name.Contains(only))))
            {
                Console.Write($"{b.name,-30}");
                for (int i = 1; i <= Game.ArenaTiers.Length; i++)
                {
                    if (Environment.GetEnvironmentVariable("ARENA_ONLY_CONTEST") == "1") { Console.Write("".PadRight(10)); continue; }
                    if (Environment.GetEnvironmentVariable("ARENA_TIER") is string tt && tt != i.ToString()) { Console.Write("".PadRight(10)); continue; }
                    var res = ArenaRun(b, i, null, trials);
                    double win = 100.0 * res.wins / Math.Max(1, res.n), hp = res.wins > 0 ? 100.0 * res.hpSum / res.wins : 0;
                    Console.Write(($"{win,3:0}/{hp,2:0}" + (res.timeouts > 0 ? "T" : "")).PadRight(10));
                }
                var tr = Environment.GetEnvironmentVariable("ARENA_CT") is string ctt && ctt != "tourney" ? new ArenaRes() : ArenaRun(b, 0, "tourney", trials);
                Console.Write($"{100.0 * tr.wins / Math.Max(1, tr.n),3:0}%      ");
                foreach (var ct in new[] { "archery", "magic" })
                {
                    if (Environment.GetEnvironmentVariable("ARENA_CT") is string only1 && only1 != ct) { Console.Write("   .           "); continue; }
                    var res = ArenaRun(b, 0, ct, Math.Max(4, trials / 2));
                    Console.Write(res.n > 0 && res.scoreSum > 0 ? $"{res.scoreSum / res.n,5:0.0}/{100.0 * res.firstPlaces / res.n,3:0}%     " : "   -           ");
                }
                Console.WriteLine();
            }
        }
    }

    static void Main(string[] args)
    {
        db = LoadDB(args[0]);
        if (args.Length > 1 && args[1] == "census") { Census(); return; }
        if (args.Length > 1 && args[1] == "arena") { ArenaMain(args); return; }
        if (args.Length > 1 && args[1] == "attrs")
        {
            int tr = 60;
            var foes = new[] { "drimhar_warrior", "wywerna", "lanar_guardian", "bandit_leader,bandit*3", "mountain_troll" };
            var baseB = Builds.All().First(x => x.level == 10 && x.name == "Najemnik czł. 1H");
            var hunt = Builds.All().First(x => x.level == 10 && x.name == "Tropiciel czł. kusza");
            foreach (var bb in new[] { baseB, hunt })
            foreach (var at in new[] { "", "sila", "zrecznosc", "kondycja", "percepcja", "wola" })
            {
                var b = new Build { name = bb.name + (at == "" ? " (baza)" : " +5 " + at), level = 10, race = bb.race, prof = bb.prof, attrs = new Dictionary<string,int>(bb.attrs), skills = bb.skills, equip = bb.equip, abilities = bb.abilities, passives = bb.passives };
                if (at != "") b.attrs[at] += 5;
                Console.Write($"{b.name,-34}");
                double totWin = 0, totHp = 0;
                foreach (var f in foes)
                {
                    var res = Fight(b, A(f), tr);
                    double win = 100.0 * res.wins / res.n, hp = res.wins > 0 ? 100.0 * res.hpLeftSum / res.wins : 0;
                    totWin += win; totHp += hp * win / 100;
                    Console.Write($"{win,4:0}%/{hp,3:0}%  ");
                }
                Console.WriteLine($"| śr. wygrane {totWin / foes.Length,5:0.0}%  śr. 'zachowane HP×wygrana' {totHp / foes.Length,5:0.0}");
            }
            return;
        }

        int trials = args.Length > 1 ? int.Parse(args[1]) : 60;
        string only = args.Length > 2 ? args[2] : null;
        var builds = Builds.All();
        var scen = Builds.Scenarios();
        foreach (var stage in (args.Length > 3 ? args[3].Split(',').Select(int.Parse).ToArray() : new[] { 1, 10, 18, 25 }))
        {
            Console.WriteLine($"\n=== POZIOM {stage} ===");
            var bs = builds.Where(x => x.level == stage && (only == null || x.name.Contains(only))).ToList();
            var foesList = args.Length > 4 ? scen[int.Parse(args[4])] : scen[stage];
            Console.Write("build".PadRight(30));
            foreach (var f in foesList) Console.Write(f.PadRight(26));
            Console.WriteLine();
            foreach (var b in bs)
            {
                var g0 = Setup(b, 1);
                Console.Write($"{b.name,-30}");
                foreach (var f in foesList)
                {
                    var res = Fight(b, A(f), trials);
                    double win = 100.0 * res.wins / res.n;
                    double hp = res.wins > 0 ? 100.0 * res.hpLeftSum / res.wins : 0;
                    double tr = res.wins > 0 ? res.turnsSum / res.wins : 0;
                    double stv = res.wins > 0 ? res.strainSum / res.wins : 0;
                    Console.Write(($"{win,3:0}% hp{hp,3:0}% t{tr,3:0}" + (stv > 0.5 ? $" P{stv:0}" : "") + (res.timeouts > 0 ? " TO" + res.timeouts : "")).PadRight(26));
                }
                Console.WriteLine($"  [HP {g0.stats.MaxHp} arm {g0.stats.Armor} eva {g0.stats.Evasion} accM {g0.stats.Accuracy(false)} accR {g0.stats.Accuracy(true)} mM {g0.stats.MeleeMult:0.00} rM {g0.stats.RangedMult:0.00} sp {g0.stats.SpellPowerBase:0.00} blk {g0.stats.Block} crit {g0.stats.Crit}]");
            }
        }
    }
}

static class Builds
{
    static Dictionary<string, int> At(int sila, int zr, int kond, int per, int wola, int ogl) => new Dictionary<string, int> { ["sila"] = sila, ["zrecznosc"] = zr, ["kondycja"] = kond, ["percepcja"] = per, ["wola"] = wola, ["oglada"] = ogl };
    static Program.Eq Q(string id, int q = 0, int up = 0, params string[] runes) => new Program.Eq(id, q, up, runes);

    public static Dictionary<int, string[]> Scenarios() => new Dictionary<int, string[]>
    {
        [5] = new[] { "bear", "murahin*2", "torfun", "topielica", "kainer_cultist*2", "bandit_leader,bandit*2", "forest_troll" },
        [1] = new[] { "wolf", "bandit", "skeleton", "wolf*3", "bandit*2,bandit_archer", "bear" },
        [10] = new[] { "ghoul*2", "forest_troll", "morgras*2", "wywerna", "drimhar_warrior", "bandit_leader,bandit*3", "lanar_guardian" },
        [18] = new[] { "white_dragon", "green_dragon", "red_dragon", "lich_lord", "biala_pani", "lanar_colossus", "paladin" },
        [25] = new[] { "mammoth_rider", "paladin", "pozeracz_dusz", "lich", "drimhar_warrior*3", "red_dragon", "lich_lord", "morgras_rider*3" },
    };

    public static List<Program.Build> All()
    {
        var L = new List<Program.Build>();
        Program.Build B(string name, int lvl, string race, string prof, Dictionary<string,int> at, Dictionary<string,float> sk, Dictionary<string, Program.Eq> eq, string[] abil, string[] pas = null, string god = "", string el = null)
            { var b = new Program.Build { name = name, level = lvl, race = race, prof = prof, attrs = at, skills = sk, equip = eq, abilities = abil, passives = pas ?? new string[0], god = god, element = el }; L.Add(b); return b; }
        Dictionary<string,float> S(params object[] kv) { var d = new Dictionary<string,float>(); for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = Convert.ToSingle(kv[i+1]); return d; }
        Dictionary<string, Program.Eq> EQ(params object[] kv) { var d = new Dictionary<string, Program.Eq>(); for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = (Program.Eq)kv[i+1]; return d; }

        // ---------------- poziom 1: start profesji + 8 punktów
        B("Najemnik czł. 1H", 1, "human", "mercenary", At(10,7,10,5,5,6), S("melee",20), null, new[]{"power_strike"});
        B("Kowal krasn. młot", 1, "dwarf", "blacksmith", At(10,8,10,5,5,5), S("melee",15,"smithing",40), null, new[]{"hammer_blow"});
        B("Drimhar najemnik", 1, "drimhar", "mercenary", At(11,7,10,8,5,2), S("melee",20), null, new[]{"power_strike"});
        B("Tropiciel elf łuk", 1, "elf", "hunter", At(4,10,8,10,5,5), S("ranged",20), null, new[]{"aimed_shot"});
        B("Przemytnik półelf", 1, "halfelf", "smuggler", At(5,10,9,7,5,7), S("melee",10,"stealth",20), null, new[]{"backstab"});
        B("Kapłan Tigarusa", 1, "human", "priest", At(5,6,10,5,10,7), S("magic",20), null, new[]{"prayer_heal","fire_bolt"}, null, "tigarus");
        B("Guślarz ogień", 1, "human", "wildmage", At(5,6,10,6,10,6), S("magic",25), null, new[]{"fire_bolt"}, null, "", "fire");
        B("Alchemik gnom", 1, "gnome", "alchemist", At(3,7,10,10,7,5), S("alchemy",35), null, new[]{"acid_flask"});
        B("Alchemik gnom +bomby", 1, "gnome", "alchemist", At(3,7,10,10,7,5), S("alchemy",35), null, new[]{"acid_flask"}).throwables = new Dictionary<string,int>{["paralyzing_gas"]=2,["alchemical_fire"]=3};


        // ---------------- poziom 5: +4 punkty, sprzęt startowy, umiejętność +10, 2 talenty
        B("Najemnik czł. 1H", 5, "human", "mercenary", At(13,7,11,5,5,6), S("melee",30), null, new[]{"power_strike","shield_bash"}, new[]{"iron_skin"});
        B("Kowal krasn. młot", 5, "dwarf", "blacksmith", At(12,8,12,5,5,5), S("melee",25,"smithing",50), null, new[]{"hammer_blow","sunder"}, new[]{"iron_skin"});
        B("Tropiciel elf łuk", 5, "elf", "hunter", At(4,14,8,10,5,5), S("ranged",30), null, new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye"});
        B("Przemytnik półelf", 5, "halfelf", "smuggler", At(5,13,10,7,5,7), S("melee",25,"stealth",30), null, new[]{"backstab","hamstring"}, new[]{"evasion_master"});
        B("Kapłan Tigarusa", 5, "human", "priest", At(5,6,11,5,13,7), S("magic",30), null, new[]{"prayer_heal","fire_ring","fire_bolt"}, new[]{"devotion"}, "tigarus");
        B("Alchemik gnom", 5, "gnome", "alchemist", At(3,9,11,10,7,5), S("alchemy",45), null, new[]{"acid_flask"}, new[]{"venom_tolerance"});
        B("Alchemik gnom +bomby", 5, "gnome", "alchemist", At(3,9,11,10,7,5), S("alchemy",45), null, new[]{"acid_flask"}, new[]{"venom_tolerance"}).throwables = new Dictionary<string,int>{["paralyzing_gas"]=3,["alchemical_fire"]=6};
        // ---------------- poziom 10: +9 punktów, sprzęt średni (+1), umiejętność główna ~45
        var mid1H = EQ("weapon", Q("steel_sword",0,1), "offhand", Q("iron_shield",0,1), "body", Q("chainmail",0,1), "head", Q("iron_helm",0,1), "legs", Q("chain_leggings",0,1));
        B("Najemnik czł. 1H", 10, "human", "mercenary", At(15,8,13,5,5,6), S("melee",45), mid1H, new[]{"power_strike","shield_bash"}, new[]{"iron_skin","weapon_master"});
        B("Najemnik czł. 2H", 10, "human", "mercenary", At(15,8,13,5,5,6), S("melee",45), EQ("weapon", Q("greatsword",0,1), "body", Q("chainmail",0,1), "head", Q("iron_helm",0,1), "legs", Q("chain_leggings",0,1)), new[]{"executioner","power_strike"}, new[]{"iron_skin","weapon_master"});
        B("Kowal krasn. młot q1", 10, "dwarf", "blacksmith", At(15,8,13,5,5,5), S("melee",40,"smithing",60), EQ("weapon", Q("warhammer",1,2), "offhand", Q("iron_shield",1,2), "body", Q("scale_armor",1,2), "head", Q("iron_helm",1,2), "legs", Q("chain_leggings",1,2)), new[]{"heated_iron","hammer_blow","sunder"}, new[]{"iron_skin"});
        B("Tropiciel elf długi łuk", 10, "elf", "hunter", At(4,18,9,11,5,5), S("ranged",45), EQ("weapon", Q("longbow",0,1), "body", Q("studded_leather",0,1), "head", Q("leather_cap"), "legs", Q("leather_trousers"), "cloak", Q("travel_cloak")), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye"});
        B("Tropiciel czł. kusza", 10, "human", "hunter", At(5,18,9,9,5,6), S("ranged",45), EQ("weapon", Q("crossbow",0,1), "body", Q("studded_leather",0,1), "head", Q("leather_cap"), "legs", Q("leather_trousers"), "cloak", Q("travel_cloak")), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye"});
        B("Przemytnik półelf", 10, "halfelf", "smuggler", At(5,17,11,7,5,7), S("melee",45,"stealth",45), EQ("weapon", Q("steel_dagger",0,1), "body", Q("studded_leather",0,1), "head", Q("leather_cap"), "legs", Q("leather_trousers"), "cloak", Q("dark_cloak")), new[]{"backstab","hamstring"}, new[]{"evasion_master"});
        B("Kapłan Tigarusa", 10, "human", "priest", At(5,6,12,5,17,7), S("magic",45), EQ("weapon", Q("temple_staff"), "body", Q("priest_robe"), "head", Q("priest_circlet"), "legs", Q("linen_trousers")), new[]{"prayer_heal","conflagration","fire_bolt"}, new[]{"devotion"}, "tigarus");
        B("Guślarz ogień", 10, "human", "wildmage", At(5,6,12,6,17,6), S("magic",50), EQ("weapon", Q("temple_staff"), "body", Q("hooded_robe"), "cloak", Q("dark_cloak"), "ring", Q("ring_focus")), new[]{"conflagration","fire_bolt"}, new[]{"focus_mind","strain_mastery"}, "", "fire");


        // ---------------- poziom 18 (koniec głównego wątku): +17 punktów, sprzęt wysoki (+2, 1 runa), umiejętność ~70
        var hiMelee = EQ("weapon", Q("red_steel_sword",0,2,"rune_ember"), "offhand", Q("red_steel_shield",0,2), "body", Q("red_steel_plate",0,2,"rune_guard"), "head", Q("red_steel_helm",0,2), "legs", Q("red_steel_greaves",0,2), "ring", Q("ring_vigor"));
        B("Najemnik czł. 1H", 18, "human", "mercenary", At(22,9,14,5,5,6), S("melee",70), hiMelee, new[]{"executioner","power_strike","shield_bash"}, new[]{"iron_skin","weapon_master","relentless","tough","veteran"});
        B("Tropiciel elf łuk stepowy", 18, "elf", "hunter", At(4,27,9,12,5,5), S("ranged",70), EQ("weapon", Q("steppe_bow",0,2,"rune_ember"), "body", Q("zmijorosl_armor",0,2), "head", Q("red_steel_helm",0,2), "legs", Q("red_steel_greaves",0,2), "cloak", Q("elven_cloak"), "ring", Q("ring_shadow")), new[]{"heart_shot","aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        B("Tropiciel czł. ciężka kusza", 18, "human", "hunter", At(5,27,9,10,5,6), S("ranged",70), EQ("weapon", Q("heavy_crossbow",0,2,"rune_ember"), "body", Q("zmijorosl_armor",0,2), "head", Q("red_steel_helm",0,2), "legs", Q("red_steel_greaves",0,2), "cloak", Q("elven_cloak"), "ring", Q("ring_shadow")), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        B("Przemytnik półelf", 18, "halfelf", "smuggler", At(5,26,11,7,5,7), S("melee",70,"stealth",70), EQ("weapon", Q("red_steel_dagger",0,2,"rune_ember"), "body", Q("zmijorosl_armor",0,2), "head", Q("red_steel_helm",0,2), "legs", Q("red_steel_greaves",0,2), "cloak", Q("elven_cloak"), "ring", Q("ring_shadow")), new[]{"backstab","hamstring"}, new[]{"evasion_master","tough","veteran"});
        B("Drimhar najemnik", 18, "drimhar", "mercenary", At(28,7,14,8,5,2), S("melee",70), EQ("weapon", Q("narwhal_lance",0,2,"rune_ember"), "body", Q("giant_mail",0,2,"rune_guard"), "head", Q("drimhar_helm",0,2), "legs", Q("giant_leggings",0,2), "ring", Q("ring_vigor")), new[]{"executioner","power_strike"}, new[]{"iron_skin","weapon_master","relentless","tough","veteran"});
        B("Tropiciel czł. pistolet+tarcza", 18, "human", "hunter", At(5,27,9,10,5,6), S("ranged",70), EQ("weapon", Q("pistol",0,2,"rune_ember"), "offhand", Q("red_steel_shield",0,2), "body", Q("zmijorosl_armor",0,2), "head", Q("red_steel_helm",0,2), "legs", Q("red_steel_greaves",0,2), "cloak", Q("elven_cloak"), "ring", Q("ring_shadow")), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        B("Guślarz ogień", 18, "human", "wildmage", At(5,6,13,6,26,6), S("magic",70), EQ("weapon", Q("lanar_staff"), "body", Q("hooded_robe"), "head", Q("priest_circlet"), "ring", Q("ring_focus"), "cloak", Q("fur_cloak")), new[]{"sun_wrath","conflagration","fire_bolt"}, new[]{"focus_mind","strain_mastery","tough","veteran"}, "", "fire");

        // ---------------- poziom 25: +24 punkty, sprzęt końcowy (+3, runy), umiejętność główna ~80
        var rsRun = new[]{"rune_guard"};
        var topMelee = EQ("weapon", Q("red_steel_sword",0,2,"rune_ember"), "offhand", Q("red_steel_shield",0,2,"rune_guard"), "body", Q("red_steel_plate",0,2,"rune_guard"), "head", Q("red_steel_helm",0,2,"rune_guard"), "legs", Q("red_steel_greaves",0,2,"rune_guard"), "amulet", Q("arenda_amulet"), "ring", Q("ring_vigor"), "cloak", Q("fur_cloak"));
        B("Najemnik czł. 1H", 25, "human", "mercenary", At(25,10,16,5,5,6), S("melee",80), topMelee, new[]{"executioner","power_strike","shield_bash"}, new[]{"iron_skin","weapon_master","relentless","tough","veteran"});
        B("Najemnik czł. 2H", 25, "human", "mercenary", At(25,10,16,5,5,6), S("melee",80), EQ("weapon", Q("red_steel_axe",0,2,"rune_ember"), "body", Q("red_steel_plate",0,2,"rune_guard"), "head", Q("red_steel_helm",0,2,"rune_guard"), "legs", Q("red_steel_greaves",0,2,"rune_guard"), "amulet", Q("arenda_amulet"), "ring", Q("ring_vigor"), "cloak", Q("fur_cloak")), new[]{"executioner","power_strike"}, new[]{"iron_skin","weapon_master","relentless","tough","veteran"});
        B("Drimhar najemnik", 25, "drimhar", "mercenary", At(30,7,20,8,5,2), S("melee",80), EQ("weapon", Q("narwhal_lance",0,2,"rune_ember"), "body", Q("giant_mail",0,2,"rune_guard"), "head", Q("drimhar_helm",0,2,"rune_guard"), "legs", Q("giant_leggings",0,2,"rune_guard"), "amulet", Q("arenda_amulet"), "ring", Q("ring_vigor"), "cloak", Q("fur_cloak")), new[]{"executioner","power_strike"}, new[]{"iron_skin","weapon_master","relentless","tough","veteran"});
        B("Kowal krasn. q2 +3", 25, "dwarf", "blacksmith", At(25,8,19,5,5,5), S("melee",70,"smithing",90), EQ("weapon", Q("warhammer",2,3,"rune_ember","rune_edge"), "offhand", Q("red_steel_shield",2,3,"rune_guard"), "body", Q("red_steel_plate",2,3,"rune_guard","rune_life"), "head", Q("red_steel_helm",2,3,"rune_guard"), "legs", Q("red_steel_greaves",2,3,"rune_guard"), "amulet", Q("arenda_amulet"), "ring", Q("ring_vigor"), "cloak", Q("fur_cloak")), new[]{"heated_iron","hammer_blow","sunder"}, new[]{"iron_skin","forge_born","tough","veteran"});
        var rangedArmor = new object[]{ "body", Q("zmijorosl_armor",0,2,"rune_guard"), "head", Q("red_steel_helm",0,2,"rune_guard"), "legs", Q("red_steel_greaves",0,2,"rune_guard"), "cloak", Q("elven_cloak"), "ring", Q("ring_shadow"), "amulet", Q("arenda_amulet") };
        Dictionary<string, Program.Eq> RA(string w, params string[] runes) { var d = EQ(rangedArmor); d["weapon"] = Q(w,0,2,runes.Take(1).ToArray()); return d; }
        B("Tropiciel elf łuk Cierń", 25, "elf", "hunter", At(4,30,10,14,5,5), S("ranged",80), RA("drenir_bow","rune_ember","rune_edge"), new[]{"heart_shot","aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        B("Tropiciel elf łuk stepowy", 25, "elf", "hunter", At(4,30,10,14,5,5), S("ranged",80), RA("steppe_bow","rune_ember","rune_edge"), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        B("Tropiciel czł. arkebuz", 25, "human", "hunter", At(5,30,9,12,5,6), S("ranged",80), RA("arquebus","rune_ember","rune_edge"), new[]{"aimed_shot","double_shot"}, new[]{"eagle_eye","tough","veteran"});
        var rogue = EQ(rangedArmor); rogue["weapon"] = Q("last_witness",0,2,"rune_ember");
        B("Przemytnik półelf", 25, "halfelf", "smuggler", At(5,30,13,7,5,7), S("melee",80,"stealth",80), rogue, new[]{"backstab","hamstring"}, new[]{"evasion_master","tough","veteran"});
        var mage = EQ("weapon", Q("lanar_staff"), "body", Q("lanar_robe",0,2,"rune_guard"), "head", Q("priest_circlet"), "legs", Q("red_steel_greaves",0,2,"rune_guard"), "ring", Q("ring_focus"), "amulet", Q("lanar_eye"), "cloak", Q("fur_cloak"));
        B("Kapłan Tigarusa", 25, "human", "priest", At(5,6,14,5,30,7), S("magic",80), mage, new[]{"prayer_heal","sun_wrath","conflagration","fire_bolt"}, new[]{"devotion","tough","veteran"}, "tigarus");
        B("Guślarz ogień", 25, "human", "wildmage", At(5,6,14,6,30,6), S("magic",80), mage, new[]{"sun_wrath","conflagration","fire_bolt"}, new[]{"focus_mind","strain_mastery","tough","veteran"}, "", "fire");
        return L;
    }
}
