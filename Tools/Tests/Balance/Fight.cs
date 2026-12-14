using Arthalion;
using System.Text.Json;

record Trial(string Result, int Actions, long Ticks, int Hp, int Energy, float Strain, int Ammo, int Potions, int Wear, int Loot, int Xp, int Specials);

static class Fight
{
    static readonly JsonSerializerOptions Options = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    public static byte[] Freeze(CharacterData c) => JsonSerializer.SerializeToUtf8Bytes(c, Options);

    public static Game Setup(GameDB db, Cell test, byte[] snapshot, long seed, float? arenaCalibration = null)
    {
        bool arena = test.Study is "arena" or "tuning";
        var c = JsonSerializer.Deserialize<CharacterData>(snapshot, Options);
        var g = new Game(db) {
            rng = new Rng(seed),
            state = new GameState { seed = seed, pc = c, location = arena ? Game.ArenaLocation : "wilcze_bory",
                time = new TimeState { year = db.config.startYear, dayOfYearStart = db.config.startDayOfYear, minute = 720 } }
        };
        g.player = new PlayerActor { uid = g.NewUid(), faction = Faction.Player, data = c, name = c.name, statuses = c.statuses };
        if (test.Policy == "supplies")
        {
            c.inventory.RemoveAll(s => s.id == "healing_potion");
            g.AddItem("healing_potion", 2, false);
        }
        g.stats = new Stats(db, g.state);
        if (g.stats.MaxHp != c.hp || g.stats.MaxEnergy != c.energy) throw new Exception("Snapshot mismatch");
        if (arena)
        {
            int tier = int.Parse(test.Foe);
            g.level = new MapGenerator(db).Generate(db.Location(Game.ArenaLocation), 0, seed, false);
            var gate = g.level.objects.Single(o => o.data == "arena_portcullis");
            var lobby = g.level.marks["arena_after"];
            g.player.x = lobby.x; g.player.y = lobby.y;
            g.level.actors.Add(g.player);
            g.state.arena = new ArenaState { beaten = tier - 1 };
            c.gold = g.ArenaStake(tier);
            var master = g.CreateNpc(Game.ArenaMasterId, null, null, lobby.x + 1, lobby.y, null, null, null, null, false, null);
            if (!g.ArenaStartTier(tier)) throw new Exception(g.ArenaTierBlocker(tier));
            // Counterfactual only. Keep the actual entry cost and change just the level before ArenaLaunch.
            if (test.Policy == "soft") g.ArenaBoutNow.level -= (c.level - 15) * 3 / 5;
            g.level.actors.Remove(master); // no town NPC turns
            g.player.x = gate.x; g.player.y = gate.y;
            if (!g.TryMove(0, -1) || g.ArenaBoutNow?.started != true || g.level.actors.Count != 1 + Game.ArenaTierDef(tier).foes.Length)
                throw new Exception("Arena launch " + tier);
            if (arenaCalibration.HasValue)
                foreach (var fighter in g.level.actors.OfType<MonsterActor>())
                    Game.ApplyArenaTierStrength(fighter, arenaCalibration.Value);
        }
        else if (test.Study is "road" or "patrol")
        {
            var enc = db.encounters[test.Foe];
            int count = test.Policy == "small" ? g.rng.Range(2, 3) : g.rng.Range(enc.minCount, enc.maxCount);
            g.state.mode = "world";
            g.StartEncounterBattle(enc.biomes[0], enc.monsters, count, enc.name, null, enc.must, false, enc.type is "ambush" or "toll");
            if (g.level.actors.OfType<MonsterActor>().Count() != count) throw new Exception("Road spawn");
        }
        else
        {
            g.level = new Level { locationId = g.state.location, map = new MapGrid(db, 27, 21), biome = db.Location(g.state.location).biome };
            Array.Fill(g.level.map.ground, db.Tile("grass"));
            g.player.x = 9; g.player.y = 10;
            g.level.actors.Add(g.player);
            int i = 0;
            foreach (var id in test.Foe.Split('+'))
            {
                var m = g.SpawnMonster(id, g.player.x + test.Distance, g.player.y + i++, false);
                if (m == null || P2.Cheb(m.Pos, g.player.Pos) != test.Distance) throw new Exception(id);
                if (m.def.ai == "neutral") m.provoked = true;
                if (test.Policy == "alert") { m.aware = true; m.lastSeen = g.player.Pos; }
            }
        }
        g.UpdateVisibility();
        return g;
    }

    static readonly string[] Rotation = ("second_wind prayer_heal heart_shot double_shot poison_arrow aimed_shot " +
        "charge executioner power_strike heated_iron hammer_blow sunder poisoned_blade dirty_trick backstab hamstring " +
        "acid_coating cluster_bomb acid_flask divine_wrath exorcism sun_wrath conflagration fire_bolt fire_ring " +
        "orillan_breath blizzard frost_nova ice_shard tidal_wave water_whip quake boulder earth_spike entangle " +
        "storm lightning gust cyclone").Split(' ');

    static bool Use(Game g, MonsterActor target, int d, string id)
    {
        var ab = g.db.Ability(id);
        if (ab.target == "self" && ab.radius > 0 && d > ab.radius) return false;
        if (ab.target == "tile" && d <= ab.radius) return false;
        if (ab.heal > 0 && g.PC.hp > g.stats.MaxHp * .50f) return false;
        if (id == "charge" && d == 1 || id == "executioner" && target.hp >= target.maxHp * ab.execBelow) return false;
        if (id is "divine_wrath" or "exorcism" && !Game.IsUnholy(target)) return false;
        if (id == "dirty_trick" && (Game.IsDefenceless(target) || !target.aware)) return false;
        if (id is "poisoned_blade" or "acid_coating" && d <= 1) return false;
        if (g.CanUseAbility(id, target.Pos, out _) != null) return false;
        return g.UseAbility(id, target.Pos);
    }

    // One decision only. Every action pays its original cost and runs the game's AI and status scheduler.
    static bool Act(Game g, MonsterActor target, Cell test, string[] rotation)
    {
        var p = g.player.Pos;
        int d = P2.Cheb(p, target.Pos);
        if (test.Policy == "supplies" && g.PC.hp <= g.stats.MaxHp * .45)
        {
            int index = g.PC.inventory.FindIndex(s => s.id == "healing_potion");
            if (index >= 0) { g.UseInventoryItem(index); return false; }
        }
        if (test.Policy != "basic")
        {
            var danger = g.DangerTiles();
            if (danger.Contains(p) && !g.player.Has("root"))
            {
                foreach (var step in P2.Dirs8.OrderBy(s => P2.Cheb(p + s, target.Pos)))
                {
                    var q = p + step;
                    if (g.level.Blocked(q.x, q.y) || danger.Contains(q) || g.level.ActorAt(q.x, q.y) != null) continue;
                    if (g.TryMove(step.x, step.y)) return false;
                }
            }
        }
        if (g.CanSee(target))
        {
            if (test.Policy != "basic")
                foreach (var id in rotation) if (Use(g, target, d, id)) return true;
            if (g.stats.RangedWeapon && d <= g.stats.WeaponStats.range && g.HasAmmo() && g.ShootAt(target.Pos)) return false;
        }
        var dir = target.Pos - p;
        int dx = Math.Sign(dir.x), dy = Math.Sign(dir.y);
        long prev = g.now;
        if (d == 1 || (!g.level.Blocked(p.x + dx, p.y + dy) && g.level.ActorAt(p.x + dx, p.y + dy) == null))
        {
            g.TryMove(dx, dy);
            if (g.now > prev || g.player.dead || !g.PlayerCanAct) return false;
        }
        var route = PathFinder.Find(g.level, p, target.Pos);
        if (route?.Count > 0) g.TryMove(route[0].x - p.x, route[0].y - p.y);
        if (g.now == prev && g.PlayerCanAct) g.Wait();
        return false;
    }

    public static Trial Run(GameDB db, Cell test, byte[] snapshot, long seed, bool trace = false, float? arenaCalibration = null)
    {
        var g = Setup(db, test, snapshot, seed, arenaCalibration);
        if (trace) g.OnMessage += m => Console.WriteLine($"{g.now} {m.text}");
        var c = g.PC;
        var rotation = Rotation.Where(c.abilities.Contains).ToArray();
        var ammo = g.stats.WeaponStats.ammo;
        int bullets = g.CountAmmo(ammo), bottles = g.CountItem("healing_potion");
        int Durability() => c.equip.Values.Sum(s => Gear.Dur(db, s));
        int dur = Durability(), actions = 0, specials = 0;
        long start = g.now;
        string result;
        while (true)
        {
            if ((test.Study is "arena" or "tuning") && g.ArenaBoutNow == null)
            {
                result = g.state.arena.wins == 1 ? "W" : "L";
                if (g.state.arena.wins + g.state.arena.defeats != 1) throw new Exception("Unresolved tier");
                break;
            }
            if (g.player.dead) { result = "L"; break; }
            var target = g.level.actors.OfType<MonsterActor>().Where(m => !m.dead && g.IsHostileToPlayer(m))
                .MinBy(m => P2.Cheb(m.Pos, g.player.Pos));
            if (target == null)
            {
                if (test.Study is "arena" or "tuning" || g.level.actors.OfType<MonsterActor>().Any(m => !m.dead && !m.summoned))
                    throw new Exception("Invalid win " + test);
                result = "W"; break;
            }
            if (actions >= 150) { result = "T"; break; }
            long prev = g.now;
            if (Act(g, target, test, rotation)) specials++;
            if (g.now <= prev && !g.player.dead && !target.dead && g.ArenaBoutNow?.result == null)
                throw new Exception("Stalled action " + test);
            actions++;
        }
        int loot = g.level.items.Sum(i => i.stack.id == "gold" ? i.stack.count : Gear.Value(db, i.stack) * i.stack.count);
        return new Trial(result, actions, g.now - start, c.hp, c.energy, g.stats.StrainSum,
            bullets - g.CountAmmo(ammo), bottles - g.CountItem("healing_potion"), dur - Durability(), loot, c.xp, specials);
    }
}
