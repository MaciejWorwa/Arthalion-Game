using Arthalion;

static class Economy
{
    static Game Trader(GameDB db, long seed)
    {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { seed = seed, profession = "smuggler", attrs = new() { ["oglada"] = 4, ["sila"] = 4 } });
        return g;
    }

    static void Check(bool ok, string why)
    {
        if (!ok) throw new Exception(why);
    }

    static void RoundTrips(GameDB db, string dir)
    {
        using var log = File.CreateText(dir + "/trade.csv");
        log.WriteLine("seed,location,cycle,qty,stock,wallet,shopCash,arrows,trade,skill,priceFactor,ticks,minute");
        // First natural seed with at least 30 arrows. No added cash or goods.
        Game g;
        int seed = 0;
        do { g = Trader(db, ++seed); } while (g.ShopStock("smith").Find(s => s.id == "arrows")?.count < 30 && seed < 100);
        var stock = g.ShopStock("smith");
        Check(g.level.actors.OfType<NpcActor>().Any(n => n.shop == "smith"), "No smith");
        int Arrows() => stock.Where(s => s.id == "arrows").Sum(s => s.count);
        var invariant = (g.PC.gold, g.ShopGold("smith"), g.CountItem("arrows"), Arrows(), g.now, g.state.time.minute);
        const int qty = 30;
        void Record(int i) => log.WriteLine(string.Join(",", seed, g.state.location, i, qty, Arrows(), g.PC.gold, g.ShopGold("smith"),
            g.CountItem("arrows"), g.PC.skills["trade"], g.stats.Skill("trade"), g.stats.PriceFactor(), g.now, g.state.time.minute));
        Record(0);
        for (int i = 1; i <= 5000 && g.PC.skills["trade"] < 100; i++)
        {
            Check(g.Buy("smith", stock.FindIndex(s => s.id == "arrows"), qty), "Round-trip purchase");
            Check(g.Sell("smith", g.PC.inventory.FindIndex(s => s.id == "arrows"), qty), "Round-trip return");
            Check(invariant == (g.PC.gold, g.ShopGold("smith"), g.CountItem("arrows"), Arrows(), g.now, g.state.time.minute), "Resources changed");
            Record(i);
        }
        Console.WriteLine($"Seed {seed}, trade after loops {g.PC.skills["trade"]}, money {g.PC.gold}");
        g.GainXp(g.XpForLevel(1));
        Check(g.LearnTalent("haggler") && g.RaiseAttribute("oglada"), "Talent");
        Check(g.EnterLocation("atelborn", "edge"), "Atelborn");
        var vendors = g.level.actors.OfType<NpcActor>().Select(n => n.shop).ToHashSet();
        Check(vendors.Contains("smuggler") && vendors.Contains("smith"), "Vendors missing");
        using var sale = File.CreateText(dir + "/resale.csv");
        sale.WriteLine("location,seller,buyer,item,cost,revenue,wallet,buyerCash,priceFactor");
        var shelf = g.ShopStock("smith");
        g.PC.gold = 300; // Separate liquidity scenario after the free training test
        int initial = g.PC.gold;
        // A single finite delivery from the local smith, no restocking or teleportation between towns.
        foreach (var stack in shelf.ToList().OrderBy(s => g.BuyPriceOf("smith", s)))
        {
            var id = stack.id;
            int units = stack.count;
            for (int i = 0; i < units; i++)
            {
                int buy = g.BuyPriceOf("smith", stack), sell = g.SellPrice("smuggler", stack);
                if (sell <= buy || buy > g.PC.gold || sell > g.ShopGold("smuggler") || !g.ShopBuys("smuggler", db.Item(id))) break;
                int before = g.PC.gold, items = g.CountItem(id);
                Check(g.Buy("smith", shelf.IndexOf(stack)), "Buy " + id);
                Check(g.Sell("smuggler", g.PC.inventory.FindIndex(s => s.id == id && s.Plain && s.q == 0)), "Sell " + id);
                Check(g.PC.gold - before == sell - buy && items == g.CountItem(id), "Invalid net");
                sale.WriteLine($"{g.state.location},smith,smuggler,{id},{buy},{sell},{g.PC.gold},{g.ShopGold("smuggler")},{g.stats.PriceFactor()}");
            }
        }
        Console.WriteLine($"Atelborn: {initial} -> {g.PC.gold}, factor {g.stats.PriceFactor()}");
        // Conditional setup: a live order and one ring already acquired. Run real payment and fulfillment.
        const string ring = "silver_ring";
        g.state.portOrders["atelborn"] = new PortOrder { item = ring, remaining = 3, expiresAt = int.MaxValue };
        g.AddItem(ring, 1, false);
        using var order = File.CreateText(dir + "/port.csv");
        order.WriteLine("cycle,sale,buyBack,profit,remaining,wallet");
        for (int i = 1; i <= 4; i++)
        {
            int before = g.PC.gold;
            Check(g.Sell("general", g.PC.inventory.FindIndex(s => s.id == ring)), "Order sale");
            int after = g.PC.gold;
            Check(g.Buy("general", g.ShopStock("general").FindLastIndex(s => s.id == ring)), "Order repurchase");
            order.WriteLine($"{i},{after-before},{after-g.PC.gold},{g.PC.gold-before},{g.state.portOrders["atelborn"].remaining},{g.PC.gold}");
        }
    }

    static void PriceGrid(GameDB db, string dir)
    {
        var g = Trader(db, 1046);
        g.EnterLocation("atelborn", "edge");
        var vendors = db.shops.Values.Where(s => string.IsNullOrEmpty(s.currency)).ToList();
        using var rows = File.CreateText(dir + "/market.csv");
        rows.WriteLine("profile,seller,item,stockChance,min,max,buy,resale,bestBuyer,bestSell,spread");
        using var recipes = File.CreateText(dir + "/recipes.csv");
        recipes.WriteLine("profile,id,station,product,count,skillRequired,craftPower,eligible,known,quality,success,minutes,xpBeforePractice,inputs,vials,returned,baseCost,baseOutput,bestBuyer,unitSell,netExpected,allInputsListed,netVsResale");
        var stocked = vendors.SelectMany(s => s.stock).Select(s => s.item).ToHashSet();
        foreach (string profile in new[] { "neutral", "expert", "renown" })
        {
            var c = g.PC;
            c.inventory.Clear();
            c.attrs["oglada"] = profile == "neutral" ? 5 : 15;
            c.skills["trade"] = profile == "neutral" ? 0 : 100;
            c.skills["alchemy"] = c.skills["smithing"] = c.skills["survival"] = profile == "neutral" ? 30 : 70;
            c.attrs["percepcja"] = c.attrs["sila"] = 5;
            g.state.reputation["ligort"] = profile == "renown" ? 40 : 10;
            g.stats.Recalc();
            (string shop, int price) Best(ItemStack s) => vendors.Where(shop => g.ShopBuys(shop.id, db.Item(s.id)))
                .Select(shop => (shop.id, g.SellPrice(shop.id, s))).DefaultIfEmpty(("", 0)).MaxBy(p => p.Item2);
            foreach (var shop in vendors)
            foreach (var entry in shop.stock)
            {
                var s = new ItemStack(entry.item);
                var (buyer, sell) = Best(s);
                int price = g.BuyPriceOf(shop.id, s);
                int same = g.ShopBuys(shop.id, db.Item(s.id)) ? g.SellPrice(shop.id, s) : -1;
                rows.WriteLine(string.Join(",", profile, shop.id, s.id, entry.chance, entry.min, entry.max, price, same, buyer, sell, sell - price));
            }
            foreach (var r in db.recipes.Values)
            {
                var ingredients = r.ingredients.Select(group => group.MinBy(id => db.Item(id).value)).ToList();
                int vials = g.VialsNeeded(r), returned = ingredients.Count(id => g.IsVialItem(db.Item(id)));
                int cost = ingredients.Sum(id => db.Item(id).value) - returned * db.Item(Game.EmptyVial).value;
                float p = g.CraftPower(r.station);
                bool eligible = p >= r.skill;
                double prob = !eligible ? 0 : r.station == "alchemy" ? g.BrewSuccessChance(r) : 1;
                int q = g.ExpectedCraftQuality(r);
                var (buyer, sell) = Best(new ItemStack(r.product, 1, q));
                // Ingredient vials return on failure too. Product vials are used only on success.
                int bottles = vials * db.Item(Game.EmptyVial).value;
                double net = (sell * r.count - bottles) * prob - cost;
                int vialSell = Best(new ItemStack(Game.EmptyVial)).price;
                double extra = (sell * r.count - vials * vialSell) * prob + returned * vialSell
                    - ingredients.Sum(id => Best(new ItemStack(id)).price);
                recipes.WriteLine(string.Join(",", profile, r.id, r.station, r.product, r.count, r.skill, p, eligible, g.KnowsRecipe(r), q,
                    prob, g.CraftMinutes(r), Game.CraftXp(r, g.CraftSkill(r.station)), string.Join(" ", ingredients), vials, returned, cost + bottles,
                    db.Item(r.product).value * r.count, buyer, sell, eligible ? net.ToString("F3") : "", ingredients.All(stocked.Contains),
                    eligible ? extra.ToString("F3") : ""));
            }
        }
    }

    public static void Audit(GameDB db, string dir)
    {
        Directory.CreateDirectory(dir);
        RoundTrips(db, dir);
        PriceGrid(db, dir);
        Probes(db, dir);
        var g = Trader(db, 1046);
        using var curve = File.CreateText(dir + "/levels.csv");
        using var tiers = File.CreateText(dir + "/arena.csv");
        curve.WriteLine("level,xpToReach,xpNext,humanArenaXp,entryFees");
        tiers.WriteLine("level,tier,enemyLevel,stake,xp,partyHp,attackMin,attackMax");
        int running = 0;
        for (int lv = 1; lv <= db.config.maxLevel; lv++)
        {
            g.PC.level = lv;
            g.stats.Recalc();
            g.PC.hp = g.stats.MaxHp;
            g.PC.energy = g.stats.MaxEnergy;
            int totalXp = 0, fees = 0;
            foreach (var t in Game.ArenaTiers)
            {
                var b = new Build("smuggler", lv, "oglada", "start");
                var setup = Fight.Setup(db, new Cell("arena", b, t.n.ToString(), 13, "active", 1, 1), Fight.Freeze(g.PC), 1);
                var party = setup.level.actors.OfType<MonsterActor>().ToArray();
                totalXp += g.ArenaXp(t.n);
                fees += g.ArenaStake(t.n);
                tiers.WriteLine(string.Join(",", lv, t.n, g.ArenaTierLevel(t.n), g.ArenaStake(t.n), g.ArenaXp(t.n), party.Sum(m => m.hp),
                    party.Sum(m => m.def.attack.min), party.Sum(m => m.def.attack.max)));
            }
            curve.WriteLine($"{lv},{running},{(lv == db.config.maxLevel ? 0 : g.XpForLevel(lv))},{totalXp},{fees}");
            running += g.XpForLevel(lv);
        }
    }

    static void Probes(GameDB db, string dir)
    {
        var b = new Build("mercenary", 12, "sila", "plain");
        var cell = new Cell("probe", b, "drimhar_warrior", 1, "alert", 1000, 904600000);
        using var wr = File.CreateText(dir + "/probes.csv");
        wr.WriteLine("weapon,action,n,hit,damageSum,energySpent,ammoSpent");
        foreach (var weapon in new[] { "red_steel_sword", "heavy_crossbow", "arquebus", "eye_of_kazalfell" })
        foreach (var action in new[] { "basic", "power_strike" })
        {
            var g = Design.Prepare(db, b);
            g.state.mode = "world";
            g.AddItem(weapon, 1, false);
            g.Equip(g.PC.inventory.FindIndex(s => s.id == weapon));
            Check(g.stats.Weapon.id == weapon && g.CountAmmo(g.stats.WeaponStats.ammo) == 0, "Dry weapon");
            var snap = Fight.Freeze(g.PC);
            int hits = 0, damage = 0, cost = 0;
            for (int i = 0; i < cell.Repeats; i++)
            {
                var test = Fight.Setup(db, cell, snap, cell.Seed + i);
                var t = test.level.actors.OfType<MonsterActor>().Single();
                int hp = t.hp;
                if (action == "basic") Check(test.TryMove(1, 0), "Basic attack");
                else Check(test.UseAbility(action, t.Pos), "Power strike");
                if (hp > t.hp) hits++;
                damage += hp - t.hp;
                cost += g.PC.energy - test.PC.energy;
                Check(test.CountAmmo(test.stats.WeaponStats.ammo) == 0, "Ammo");
            }
            wr.WriteLine($"{weapon},{action},{cell.Repeats},{hits},{damage},{cost},0");
        }
        var thrower = Design.Prepare(db, new Build("alchemist", 1, "sila", "start"));
        thrower.GainXp(thrower.XpForLevel(1));
        Check(thrower.AvailableTalents().Contains("long_throw") && thrower.LearnTalent("long_throw"), "Missing talent");
        var a = Fight.Setup(db, cell with { Distance = 6 }, Fight.Freeze(thrower.PC), 42);
        var target = a.level.actors.OfType<MonsterActor>().Single();
        var why = a.CanUseAbility("acid_flask", target.Pos, out _);
        bool item = a.ThrowItem("alchemical_fire", target.Pos);
        File.WriteAllText(dir + "/throw.txt", $"long_throw +{a.stats.Mod("throw_range")}, acid_flask @6: {why}, alchemical_fire @6: {item}\n");
    }
}
