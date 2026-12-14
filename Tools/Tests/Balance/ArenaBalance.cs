using Arthalion;

static class ArenaBalance
{
    public static void Run(GameDB db, string[] args)
    {
        int repeats = int.Parse(args[0]);
        int[] levels = args[1].Split(',').Select(int.Parse).ToArray();
        bool sweep = args[2] == "sweep";
        long seed = args.Length > 3 ? long.Parse(args[3]) : 510000000;
        string policy = args.Length > 5 ? args[5] : "active";
        var strengths = args[2] == "refine"
            ? new float?[] { .5f, .65f, .78f, .9f, 1, 1.12f, 1.27f, 1.5f, 1.8f }
            : sweep
                ? new float?[] { .25f, .35f, .45f, .55f, .65f, .8f, 1, 1.2f, 1.4f, 1.65f, 2, 2.4f, 3, 3.8f, 5 }
                : new float?[] { null };
        var builds = (from level in levels
            from job in db.professions.Keys.Where(j => j != "general").Order()
            from focus in new[] { "zrecznosc", job is "priest" or "wildmage" ? "wola" : "sila" }
            let kit = args.Length > 4 ? args[4] : level < 5 ? "start" : level < 25 ? "class" : "plus"
            select new Build(job, level, focus, kit)).ToArray();
        var snapshots = builds.ToDictionary(b => b, b => Fight.Freeze(Design.Prepare(db, b).PC));
        var cells = (from build in builds
            from tier in Game.ArenaTiers
            from strength in strengths
            let cell = new Cell("arena", build, tier.n.ToString(), 13, policy, repeats, seed + Array.IndexOf(builds, build) * 10000L)
            select (cell, strength)).ToArray();
        var results = new (int wins, int timeouts, int actions)[cells.Length];
        Parallel.For(0, cells.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Environment.ProcessorCount) }, i =>
        {
            var (cell, strength) = cells[i];
            var snapshot = snapshots[cell.Build];
            for (int j = 0; j < repeats; j++)
            {
                var trial = Fight.Run(db, cell, snapshot, cell.Seed + j, arenaCalibration: strength);
                if (trial.Result == "W") results[i].wins++;
                if (trial.Result == "T") results[i].timeouts++;
                results[i].actions += trial.Actions;
            }
        });
        Console.WriteLine("level,tier,job,focus,kit,strength,n,wins,timeouts,actions");
        for (int i = 0; i < cells.Length; i++)
        {
            var (cell, strength) = cells[i];
            var b = cell.Build;
            var result = results[i];
            Console.WriteLine($"{b.Level},{cell.Foe},{b.Job},{b.Focus},{b.Kit},{strength?.ToString() ?? "live"},{repeats},{result.wins},{result.timeouts},{result.actions}");
        }
    }
}
