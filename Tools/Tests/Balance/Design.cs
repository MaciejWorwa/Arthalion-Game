using Arthalion;

record Build(string Job, int Level, string Focus, string Kit, string Race = "human", string Element = "fire");
record Cell(string Study, Build Build, string Foe, int Distance, string Policy, int Repeats, long Seed);

static class Design
{
    // Match random streams within a comparison, never across replicates.
    public static IEnumerable<Cell> Plan(GameDB db)
    {
        long block = 104600000;
        string[] jobs = db.professions.Keys.Where(x => x != "general").Order(StringComparer.Ordinal).ToArray();
        string[] focuses = { "sila", "zrecznosc", "kondycja", "wola" };
        var ladder = new Dictionary<int, string> {
            [1] = "wolf bandit giant_spider wolf+wolf",
            [5] = "bear bandit_leader bandit+bandit_archer forest_troll",
            [10] = "mountain_troll drimhar_warrior plague_troll morgras_chieftain",
            [15] = "lich gnatozerca pozeracz_dusz biala_pani",
            [20] = "biala_pani white_dragon red_dragon lich_lord",
            [30] = "white_dragon red_dragon lich_lord wild_blue_dragon"
        };
        foreach (var (lv, panel) in ladder)
        foreach (var job in jobs)
        foreach (var foe in panel.Split(' '))
        {
            block += 10000;
            foreach (var f in focuses)
            foreach (var kit in lv == 1 ? new[] { "start" } : new[] { "start", "class", "common" })
                yield return new("field", new(job, lv, f, kit), foe, 6, "active", 100, block);
        }
        foreach (int lv in new[] { 5, 10, 15, 20, 30 })
        foreach (var job in jobs)
        foreach (var tier in Game.ArenaTiers)
        {
            block += 10000;
            foreach (var f in new[] { "zrecznosc", job is "priest" or "wildmage" ? "wola" : "sila" })
                yield return new("arena", new(job, lv, f, "class"), tier.n.ToString(), 13, "active", 80, block);
        }
        foreach (var job in jobs)
        foreach (var foe in new[] { "bandit", "wolf+wolf", "bear" })
        {
            block += 10000;
            foreach (var race in db.races.Values.Where(r => r.playable).OrderBy(r => r.id, StringComparer.Ordinal))
                yield return new("race", new(job, 1, "zrecznosc", "start", race.id), foe, 4, "active", 100, block);
        }
        foreach (var job in jobs)
        foreach (var foe in ladder[10].Split(' '))
        {
            block += 10000;
            foreach (int range in new[] { 1, 7 })
            foreach (var policy in new[] { "basic", "active", "alert", "supplies" })
                yield return new("opening", new(job, 10, "zrecznosc", "class"), foe, range, policy, 100, block);
        }
        foreach (var foe in new[] { "plague_troll", "morgras_chieftain", "gnatozerca", "lich", "pozeracz_dusz", "biala_pani" })
        foreach (var f in new[] { "sila", "zrecznosc" })
        {
            block += 10000;
            foreach (var kit in "longbow steppe_bow heavy_crossbow arquebus pistol".Split(' '))
                yield return new("weapon", new("hunter", 12, f, kit), foe, 6, "active", 200, block);
            block += 10000;
            foreach (var kit in "plain worn broken quality upgrade rune forged".Split(' '))
                yield return new("forge", new("mercenary", 12, f, kit), foe, 6, "active", 200, block);
        }
        foreach (var job in new[] { "priest", "wildmage" })
        foreach (var foe in new[] { "drimhar_warrior", "plague_troll", "lich", "biala_pani", "red_dragon", "white_dragon" })
        {
            block += 10000;
            foreach (var el in GameDB.Elements)
                yield return new("magic", new(job, 15, "wola", "class", Element: el), foe, 6, "active", 150, block);
        }
        foreach (var t in PlanForArenaVariants(jobs))
            yield return t;
        foreach (int lv in new[] { 1, 3, 5 })
        foreach (var encounter in "wolves bandits goblins ember_shaman undead_patrol swamp_terror".Split(' '))
        foreach (var job in jobs)
        {
            block += 10000;
            yield return new("road", new(job, lv, "zrecznosc", lv < 5 ? "start" : "class"), encounter, 0, "active", 100, block);
        }
        foreach (int lv in new[] { 1, 3 })
        foreach (var job in jobs)
        {
            block += 10000;
            foreach (string rule in new[] { "live", "small" })
                yield return new("patrol", new(job, lv, "zrecznosc", "start"), "undead_patrol", 0, rule, 150, block);
        }
        foreach (string foe in "plague_troll morgras_chieftain gnatozerca lich pozeracz_dusz biala_pani".Split(' '))
        {
            block += 10000;
            foreach (string rule in new[] { "live", "lower" })
                yield return new("ranged", new("hunter", 12, "zrecznosc", "arquebus"), foe, 6, rule, 300, block);
        }
    }

    static IEnumerable<Cell> PlanForArenaVariants(string[] jobs)
    {
        long seed = 204600000;
        foreach (int lv in new[] { 20, 30 })
        foreach (string job in jobs)
        foreach (int tier in new[] { 2, 6, 7, 9, 10 })
        foreach (var f in new[] { "zrecznosc", job is "priest" or "wildmage" ? "wola" : "sila" })
        {
            seed += 10000;
            foreach (var gear in new[] { "class", "plus" })
            foreach (var rule in new[] { "live", "soft" })
                yield return new("tuning", new(job, lv, f, gear), tier.ToString(), 13, rule, 80, seed);
        }
    }

    static readonly Dictionary<string, string> TalentOrder = new() {
        ["mercenary"] = "tough iron_skin weapon_master charge relentless executioner second_wind counterattack",
        ["hunter"] = "tough double_shot eagle_eye poison_arrow heart_shot pinning_shot",
        ["priest"] = "tough devotion exorcism divine_wrath",
        ["wildmage"] = "tough strain_mastery focus_mind",
        ["smuggler"] = "tough dirty_trick evasion_master poisoned_blade hamstring blade_dance",
        ["alchemist"] = "tough potent_brews acid_coating cluster_bomb master_distiller",
        ["blacksmith"] = "tough iron_skin forge_born sunder heated_iron rune_infusion"
    };

    public static Game Prepare(GameDB db, Build b)
    {
        var g = new Game(db);
        string second = b.Focus switch { "zrecznosc" => "kondycja", "kondycja" => "sila", _ => "zrecznosc" };
        g.NewGame(new Game.NewGameOptions {
            race = b.Race, profession = b.Job, seed = 1046, homeland = "ligort",
            god = b.Job == "priest" ? Stats.GodOfElement(b.Element) : "", startElement = b.Element,
            attrs = new() { [b.Focus] = 4, [second] = 4 }
        });
        var c = g.PC;
        g.state.mode = "world"; // change equipment without spending turns in town
        var spells = b.Job is "priest" or "wildmage" ? db.God(Stats.GodOfElement(b.Element)).spells : new();
        var priority = new[] { "veteran" }.Concat(spells.AsEnumerable().Reverse())
            .Concat(TalentOrder[b.Job].Split(' ')).Concat("keen_eye mountain_born iron_will herbal_lore quick_learner".Split(' ')).ToArray();
        while (c.level < b.Level)
        {
            g.GainXp(g.XpForLevel(c.level) - c.xp);
            if (!g.RaiseAttribute(b.Focus) && !g.RaiseAttribute(second)) throw new Exception("Attribute budget");
            while (c.talentPoints > 0)
            {
                var pool = g.AvailableTalents();
                var pick = priority.FirstOrDefault(id => pool.Contains(id) && g.CanLearnTalent(id) == null);
                if (pick == null) break;
                if (!g.LearnTalent(pick)) throw new Exception(pick);
            }
        }
        c.xp = 0;
        // A controlled practice budget. No inference that a level implies a given skill.
        var skill = b.Job switch { "hunter" => "ranged", "priest" or "wildmage" => "magic", "alchemist" => "alchemy", _ => "melee" };
        float amount = skill switch { "magic" => .4f, "alchemy" => .75f, _ => .12f };
        for (int l = 1; l < b.Level; l++)
            for (int i = 0; i < (skill == "magic" ? 9 : skill == "alchemy" ? 5 : 30); i++)
                g.TrainSkill(skill, amount, 10 + 5 * l);

        if (b.Kit != "start")
        {
            c.equip.Clear();
            c.altEquip.Clear();
            c.inventory.RemoveAll(s => db.Item(s.id).type == "ammo");
            g.stats.Recalc();
            bool late = b.Level >= 15;
            string weapon = b.Kit switch {
                "class" or "plus" => b.Job switch {
                    "hunter" => late ? "steppe_bow" : "longbow",
                    "priest" or "wildmage" => late ? "lanar_staff" : "temple_staff",
                    "smuggler" => late ? "red_steel_dagger" : "steel_dagger",
                    "blacksmith" => late ? "ancestors_hammer" : "warhammer",
                    _ => late ? "red_steel_sword" : "steel_sword" },
                "common" => "great_maul",
                _ when b.Job == "hunter" => b.Kit,
                _ => "red_steel_sword"
            };
            var gear = new List<string> { weapon, late ? "red_steel_plate" : "chainmail",
                late ? "red_steel_helm" : "iron_helm", late ? "red_steel_greaves" : "chain_leggings" };
            var ws = db.Item(weapon).weapon;
            if (!ws.twoHanded && b.Kit is "class" or "plus" or "common") gear.Add(late ? "red_steel_shield" : "iron_shield");
            if (ws.ammo != null && ws.ammo.Length > 0) g.AddItem(ws.ammo, 50, false);
            foreach (string id in gear)
            {
                g.AddItem(id, 1, false);
                g.Equip(c.inventory.FindIndex(s => s.id == id));
                if (c.equip[db.Item(id).slot].id != id) throw new Exception(id);
            }
            var w = c.equip["weapon"];
            if (b.Kit == "plus")
            {
                foreach (var item in c.equip.Values)
                {
                    if (Gear.MaxDur(db, item) <= 0) throw new Exception(item.id);
                    item.up = 3;
                    if (item != w)
                    {
                        if (!Gear.RuneFits(db.Item(item.id), db.Item("rune_life").rune)) throw new Exception(item.id);
                        item.runes = new() { "rune_life" };
                    }
                }
            }
            if (b.Kit == "broken") Gear.SetCond(db, w, 0);
            if (b.Kit == "worn") Gear.SetCond(db, w, .20f);
            if (b.Kit is "quality" or "forged") w.q = 2;
            if (b.Kit is "upgrade" or "forged") w.up = 3;
            if (b.Kit is "rune" or "forged" or "plus")
            {
                w.runes = b.Kit == "rune" ? new() { "rune_ember" } : new() { "rune_ember", "rune_blood" };
                if (w.runes.Count > Gear.RuneSlots(db, w) || w.runes.Any(r => !Gear.RuneFits(db.Item(w.id), db.Item(r).rune)))
                    throw new Exception("Illegal rune");
            }
        }
        g.stats.Recalc();
        c.hp = g.stats.MaxHp;
        c.energy = g.stats.MaxEnergy;
        if (c.level != b.Level || c.attrPoints != 0 || g.stats.CarryWeight() > g.CarryLimit)
            throw new Exception(b.ToString());
        g.state.mode = "local";
        return g;
    }
}
