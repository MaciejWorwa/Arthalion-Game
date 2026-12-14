using System.Globalization;
using System.IO.Compression;
using System.Diagnostics;
using System.Security.Cryptography;
using Arthalion;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root != null && !File.Exists(Path.Combine(root.FullName, "Balance.csproj"))) root = root.Parent;
Directory.SetCurrentDirectory(root.FullName);
var watch = Stopwatch.StartNew();
var db = new GameDB();
string data = "../../../Assets/Resources/Arthalion/Data";
var files = Directory.GetFiles(data, "*.json").Order(StringComparer.Ordinal).ToArray();
db.Load(files.Select(f => KeyValuePair.Create(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f))));
var problems = db.Validate();
if (problems.Count != 0 || db.loadErrors.Count > 0) throw new Exception(string.Join("\n", db.loadErrors.Concat(problems)));
if (args.FirstOrDefault() == "arena-balance")
{
    ArenaBalance.Run(db, args.Skip(1).ToArray());
    return;
}
var plan = Design.Plan(db).ToList();
// Isolated counterfactual. No writes to game assets or shared definitions.
var lower = new GameDB();
lower.Load(files.Select(f => KeyValuePair.Create(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f))));
var alt = lower.Item("arquebus").weapon;
alt.min = 11; alt.max = 21; alt.armorPen = .4f;
GameDB Rules(Cell cell) => cell.Policy == "lower" ? lower : db;
string mode = args.FirstOrDefault() ?? "test";
if (mode == "economy") { Economy.Audit(db, "results"); return; }
if (mode == "trace")
{
    var t = plan[int.Parse(args[1])];
    var c = Design.Prepare(db, t.Build).PC;
    Console.WriteLine(t);
    Console.WriteLine(Fight.Run(Rules(t), t, Fight.Freeze(c), t.Seed + int.Parse(args[2]), true));
    return;
}
if (mode != "test" && mode != "run") throw new ArgumentException("Expected test, run, economy or trace <cell> <replicate>");
bool test = mode == "test";
string dir = test ? "obj/test" : "results";
Directory.CreateDirectory(dir);
var inputs = files.Concat(Directory.GetFiles("../../../Assets/Arthalion/Scripts/Core", "*.cs")).Concat(Directory.GetFiles(".", "*.cs"));
File.WriteAllLines(dir + "/inputs.sha256", inputs.Order(StringComparer.Ordinal).Select(f =>
    Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))) + "  " + f.Replace('\\','/')));
var builds = plan.Select(t => t.Build).Distinct().ToList();
var snapshots = new Dictionary<Build, byte[]>();
using (var wr = File.CreateText(dir + "/builds.csv"))
{
    wr.WriteLine("id,job,level,focus,kit,race,element,sila,zrecznosc,kondycja,percepcja,wola,oglada,hp,energy,armor,block,evasion,accuracy,crit,melee,ranged,magic,alchemy,gearValue,equip,talents,unspent");
    foreach (var b in builds)
    {
        var g = Design.Prepare(db, b);
        var c = g.PC;
        var s = g.stats;
        snapshots[b] = Fight.Freeze(c);
        wr.WriteLine(string.Join(",", snapshots.Count - 1, b.Job, b.Level, b.Focus, b.Kit, b.Race, b.Element,
            string.Join(",", GameDB.Attributes.Select(s.Attr)), c.hp, c.energy, s.Armor, s.Block, s.Evasion, s.Accuracy(s.RangedWeapon), s.Crit,
            s.Skill("melee"), s.Skill("ranged"), s.Skill("magic"), s.Skill("alchemy"),
            c.equip.Values.Sum(item => Gear.Value(db,item)), string.Join(" ", c.equip.Values.Select(item => item.id)),
            string.Join(" ", c.abilities), c.talentPoints));
    }
}
Console.WriteLine($"{snapshots.Count} builds, {plan.Count} cells at {watch.Elapsed}");
var outcomes = new Trial[plan.Count][];
int done = 0;
var parallel = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(6, Environment.ProcessorCount) };
Parallel.For(0, plan.Count, parallel, i =>
{
    var t = plan[i];
    var snap = snapshots[t.Build];
    try
    {
        var rows = new Trial[test ? 2 : t.Repeats];
        for (int j = 0; j < rows.Length; j++) rows[j] = Fight.Run(Rules(t), t, snap, t.Seed + j);
        if (test && rows[0] != Fight.Run(Rules(t), t, snap, t.Seed)) throw new Exception("Replay mismatch");
        if (rows.Any(r => r.Actions < 1 || r.Hp < 0 || r.Ammo < 0 || r.Energy < 0)) throw new Exception("Invalid outcome");
        outcomes[i] = rows;
        if (System.Threading.Interlocked.Increment(ref done) % 400 == 0) Console.WriteLine($"{done} cells at {watch.Elapsed}");
    }
    catch (Exception e) { throw new Exception($"Cell {i}: {t}", e); }
});
using var summary = File.CreateText(dir + "/cells.csv");
using var raw = new StreamWriter(new GZipStream(File.Create(dir + "/trials.csv.gz"), CompressionLevel.Optimal));
summary.WriteLine("cell,build,study,foe,distance,policy,seed,n,wins,losses,timeouts,actions,ticks,hp,energy,strain,ammo,potions,wear,loot,xp,specials");
raw.WriteLine("cell,rep,result,actions,ticks,hp,energy,strain,ammo,potions,wear,loot,xp,specials");
for (int i = 0; i < plan.Count; i++)
{
    var t = plan[i];
    var rows = outcomes[i];
    summary.WriteLine(string.Join(",", i, builds.IndexOf(t.Build), t.Study, t.Foe, t.Distance, t.Policy, t.Seed, rows.Length,
        rows.Count(r => r.Result == "W"), rows.Count(r => r.Result == "L"), rows.Count(r => r.Result == "T"),
        rows.Sum(r => r.Actions), rows.Sum(r => r.Ticks), rows.Sum(r => r.Hp), rows.Sum(r => r.Energy),
        rows.Sum(r => (double)r.Strain), rows.Sum(r => r.Ammo), rows.Sum(r => r.Potions), rows.Sum(r => r.Wear),
        rows.Sum(r => r.Loot), rows.Sum(r => r.Xp), rows.Sum(r => r.Specials)));
    int j = 0;
    foreach (var r in rows) raw.WriteLine($"{i},{j++},{r.Result},{r.Actions},{r.Ticks},{r.Hp},{r.Energy},{r.Strain},{r.Ammo},{r.Potions},{r.Wear},{r.Loot},{r.Xp},{r.Specials}");
}
foreach (var grp in plan.Select((t,i) => (t,i)).GroupBy(x => x.t.Study))
{
    var rows = grp.SelectMany(x => outcomes[x.i]).ToArray();
    Console.WriteLine($"{grp.Key}: {rows.Length} trials, {rows.Count(x => x.Result == "W")} wins, {rows.Count(x => x.Result == "T")} timeouts");
}
Console.WriteLine($"Total {outcomes.Sum(a => a.Length)} at {watch.Elapsed}");
