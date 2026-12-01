// Losowa rozgrywka (fuzz) – tysiące losowych akcji w wielu lokacjach; wypisuje każdy wyjątek ze stosem.
// Użycie: dotnet run -- [liczba_ziaren] [akcji_na_lokację]
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Arthalion;
class Program {
  static int Main(string[] args) {
    string dir = null;
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) { var c = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Data"); if (Directory.Exists(c)) { dir = c; break; } }
    var db = new GameDB(); db.Load(Directory.GetFiles(dir, "*.json").OrderBy(f => f).Select(f => new KeyValuePair<string,string>(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f))));
    int seeds = args.Length > 0 ? int.Parse(args[0]) : 6, per = args.Length > 1 ? int.Parse(args[1]) : 250;
    var errors = new Dictionary<string,int>(); int total = 0, arenaStarts = 0, arenaClaims = 0;
    var locs = db.locations.Values.Where(l => string.IsNullOrEmpty(l.reqFlag)).Select(l => l.id).ToList();
    var races = db.races.Values.Where(r => r.playable).Select(r => r.id).ToList();
    var profs = db.professions.Values.Where(p => p.id != "general").Select(p => p.id).ToList();
    for (int s = 0; s < seeds; s++) {
      var rnd = new Random(1000 + s);
      var g = new Game(db);
      var prof = profs[s % profs.Count];
      g.NewGame(new Game.NewGameOptions { name="Fuzz", race=races[s % races.Count], profession=prof, homeland="ligort", seed=500+s, god = db.professions[prof].needsGod ? "pansus" : "", startElement="fire", gender = s%2==0?"m":"f" });
      g.OnPlayerDied += () => { if (!g.gameOver) g.BeginLastJourney(); };
      g.AddItem("ration", 30, false); g.state.pc.gold = 5000;
      var species = Companions.Table.Keys.ToList();
      g.state.companion = new CompanionState { species = species[s % species.Count], name = "Fuzz", bond = 40 };
      var order = locs.OrderBy(x => rnd.Next()).Take(18).ToList();
      if (s % 2 == 0 && !order.Contains(Game.ArenaLocation)) order[0] = Game.ArenaLocation;   // część 79: Amfiteatr w co drugim przebiegu
      foreach (var loc in order) {
        string lastWhat = null;
        void Try(string what, Action a) { lastWhat = what; try { a(); total++; } catch (Exception e) { var key = what + ": " + e.GetType().Name + " " + e.Message + "\n" + string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(4)); errors[key] = errors.TryGetValue(key, out var c) ? c + 1 : 1; } }
        Try("enter " + loc, () => g.EnterLocation(loc, "edge"));
        for (int i = 0; i < per; i++) {
          if (g.gameOver) break;
          if (g.state.mode != "local" || g.level == null) { Try("reenter", () => g.EnterLocation(loc, "edge")); continue; }
          g.state.pc.hp = Math.Max(g.state.pc.hp, 15);
          int k = rnd.Next(loc == Game.ArenaLocation ? 36 : 33);
          var lv = g.level; var p = g.player.Pos;
          P2 near = new P2(p.x + rnd.Next(7) - 3, p.y + rnd.Next(7) - 3);
          if (g.dialogue != null) { var dl = g.dialogue; Try("dialog " + dl.def.id + "/" + dl.node?.id, () => { if (dl.options.Count > 0) g.ChooseOption(rnd.Next(dl.options.Count)); else g.EndDialogue(); }); continue; }
          if (g.pendingEvent != null) { Try("event", () => g.ResolveTravelEvent(rnd.Next(Math.Max(1, g.pendingEvent.options.Count)))); continue; }
          if (g.arrest != null) { Try("arrest", () => { int o = rnd.Next(4); if (o == 0) g.ArrestPay(); else if (o == 1) g.ArrestJail(); else if (o == 2) g.ArrestTalk(); else g.ArrestFight(); if (g.arrest != null && rnd.Next(2) == 0) g.ArrestFight(); }); continue; }
          switch (k) {
            case 0: case 1: case 2: case 3: case 4: Try("move", () => g.TryMove(rnd.Next(3)-1, rnd.Next(3)-1)); break;
            case 5: Try("wait", () => g.Wait()); break;
            case 6: Try("interactHere", () => g.InteractHere()); break;
            case 7: Try("interactAt", () => g.InteractAt(near)); break;
            case 8: Try("autopath", () => { if (g.SetAutoPath(near)) for (int j = 0; j < 12 && g.autoPath != null && g.autoPath.Count > 0; j++) g.StepAutoPath(); }); break;
            case 9: Try("ability", () => { var ab = g.state.pc.abilities.Count > 0 ? g.state.pc.abilities[rnd.Next(g.state.pc.abilities.Count)] : null; if (ab != null) g.UseAbility(ab, near); }); break;
            case 10: Try("pickup", () => g.PickUp()); break;
            case 11: Try("useitem", () => { if (g.state.pc.inventory.Count > 0) g.UseInventoryItem(rnd.Next(g.state.pc.inventory.Count)); }); break;
            case 12: Try("equip", () => { if (g.state.pc.inventory.Count > 0) g.Equip(rnd.Next(g.state.pc.inventory.Count)); }); break;
            case 13: Try("attackdir", () => g.AttackDirection(rnd.Next(3)-1, rnd.Next(3)-1)); break;
            case 14: Try("talk", () => { var n = lv.actors.OfType<NpcActor>().Where(a => !a.hostile && !a.dead).OrderBy(a => P2.Cheb(a.Pos, p)).FirstOrDefault(); if (n != null) g.StartDialogue(n); }); break;
            case 15: Try("stealth", () => g.ToggleStealth()); break;
            case 16: Try("rest", () => { if (g.CanRest(out _)) g.Rest(60, rnd.Next(2) == 0); }); break;
            case 17: Try("throw", () => { var it = g.state.pc.inventory.FirstOrDefault(x => db.Item(x.id)?.use?.throwAbility != null); if (it != null) g.ThrowItem(it.id, near); }); break;
            case 18: Try("shop", () => { var sh = db.shops.Keys.ElementAt(rnd.Next(db.shops.Count)); var st = g.ShopStock(sh); if (st.Count > 0) g.Buy(sh, rnd.Next(st.Count)); if (g.state.pc.inventory.Count > 0) g.Sell(sh, rnd.Next(g.state.pc.inventory.Count)); }); break;
            case 19: Try("drop", () => { if (g.state.pc.inventory.Count > 0) g.DropFromInventory(rnd.Next(g.state.pc.inventory.Count), 1); }); break;
            case 20: Try("stairs", () => { var st = lv.objects.FirstOrDefault(o => o.kind == "stairs_down" || o.kind == "stairs_up"); if (st != null && rnd.Next(4) == 0) g.Interact(st); }); break;
            case 22: Try("pickpocket", () => { var n = lv.actors.OfType<NpcActor>().Where(a => !a.hostile && !a.dead).OrderBy(a => P2.Cheb(a.Pos, p)).FirstOrDefault(); if (n != null) { if (!g.player.Has("stealth")) g.ToggleStealth(); var sp = g.FreeSpotNear(n.Pos); if (P2.Cheb(sp, n.Pos) <= 1) { g.player.x = sp.x; g.player.y = sp.y; } g.Pickpocket(n); } }); break;
            case 23: Try("gear", () => { var c = g.state.pc; var items = c.inventory.Concat(c.equip.Values).Where(x => x != null && Gear.MaxDur(db, x) > 0).ToList(); if (items.Count == 0) return; var it = items[rnd.Next(items.Count)];
                       int o = rnd.Next(6); if (o == 0) g.WearSlot("weapon", rnd.Next(60)); else if (o == 1) g.Repair(it, rnd.Next(2) == 0 ? "npc" : rnd.Next(2) == 0 ? "kit" : "forge"); else if (o == 2) g.Upgrade(it, rnd.Next(2) == 0);
                       else if (o == 3) { var rn = db.items.Values.Where(d => d.rune != null).ToList(); var r = rn[rnd.Next(rn.Count)]; g.AddItem(r.id, 1, false); g.InscribeRune(it, r.id, rnd.Next(2) == 0); } else if (o == 4) g.AddItem("repair_kit", 1, false); else c.gold += 200; }); break;
            case 25: Try("drag", () => { var inv = g.state.pc.inventory; if (inv.Count == 0) return; var a = inv[rnd.Next(inv.Count)]; var t = rnd.Next(4) == 0 ? null : inv[rnd.Next(inv.Count)]; g.MoveInventoryItem(a, t, rnd.Next(2) == 0);
                                    var eqs = g.state.pc.equip.Keys.ToList(); if (eqs.Count > 0 && rnd.Next(3) == 0) g.Unequip(eqs[rnd.Next(eqs.Count)], true, rnd.Next(inv.Count + 2) - 1);
                                    var ei = inv.FindIndex(x => !string.IsNullOrEmpty(db.Item(x.id)?.slot)); if (ei >= 0 && rnd.Next(2) == 0) g.Equip(ei);
                                    foreach (var st in inv) if (st.count <= 0 || st.count > Math.Max(1, db.Item(st.id)?.stack ?? 1) && st.BasePlain) throw new Exception("zły stos " + st.id + " ×" + st.count); }); break;
            case 24: Try("light", () => { if (rnd.Next(2) == 0) g.AddItem(rnd.Next(2) == 0 ? "torch" : "lantern", 1, false); else g.AddItem("lamp_oil", 1, false); var li = g.state.pc.inventory.FindIndex(x => db.Item(x.id)?.light > 0); if (li >= 0) g.Equip(li); var oil = g.state.pc.inventory.FindIndex(x => x.id == "lamp_oil"); if (oil >= 0 && rnd.Next(3) == 0) g.UseInventoryItem(oil); }); break;
            case 26: Try("swapsets", () => { g.SwapWeaponSets(); var ei = g.state.pc.inventory.FindIndex(x => db.Item(x.id)?.slot == "weapon" || db.Item(x.id)?.slot == "offhand"); if (ei >= 0 && rnd.Next(2) == 0) g.Equip(ei); }); break;
            case 27: Try("well", () => { var w = lv.objects.FirstOrDefault(o => o.kind == "well"); if (w == null) return; var sp = g.FreeSpotNear(new P2(w.x, w.y + 1)); g.player.x = sp.x; g.player.y = sp.y; if (rnd.Next(3) == 0) g.AddItem("empty_flask", rnd.Next(1, 5), false); if (rnd.Next(2) == 0) g.DrinkFromWell(w); else g.FillAtWell(w); }); break;
            case 28: Try("stash", () => { var cs = lv.objects.Where(o => g.IsOwnedContainer(o)).ToList(); if (cs.Count == 0) return; var o = cs[rnd.Next(cs.Count)]; var sp = g.FreeSpotNear(new P2(o.x, o.y + 1)); if (P2.Cheb(sp, new P2(o.x, o.y)) <= 1) { g.player.x = sp.x; g.player.y = sp.y; } if (rnd.Next(3) == 0) g.AddItem("lockpick", 2, false); if (rnd.Next(2) == 0) g.ToggleStealth(); g.Interact(o); }); break;
            case 29: Try("brew/shoot", () => { if (rnd.Next(2) == 0) { g.AddItem("empty_flask", 1, false); var rs = db.recipes.Values.Where(r => (r.station ?? "alchemy") == "alchemy").ToList(); var r0 = rs[rnd.Next(rs.Count)]; foreach (var grp in r0.ingredients) g.AddItem(grp[0], 1, false); if (!g.state.pc.recipes.Contains(r0.id)) g.state.pc.recipes.Add(r0.id); g.AddItem("alchemy_kit", 1, false); g.Craft(r0.id); }
                                         else { var bow = rnd.Next(2) == 0 ? "crossbow" : "hunting_bow"; g.AddItem(bow, 1, false); g.AddItem(bow == "crossbow" ? "bolts" : "arrows", rnd.Next(0, 3), false); var bi = g.state.pc.inventory.FindIndex(x => x.id == bow); if (bi >= 0) g.Equip(bi); g.AttackDirection(rnd.Next(3)-1, rnd.Next(3)-1); g.TryMove(rnd.Next(3)-1, rnd.Next(3)-1); } }); break;
            case 30: Try("kainer", () => { var sp = g.FreeSpotNear(new P2(g.player.x + 1, g.player.y)); var o = lv.AddObject("altar", sp.x, sp.y, "altar_kainer", true, false); o.data = "kainer"; o.name = "Ołtarz Kainera"; int r = rnd.Next(5); if (r == 0) g.KainerPray(o); else if (r == 1) g.KainerBlood(o); else if (r == 2) g.KainerMark(o, Game.KainerGifts[rnd.Next(3)]); else if (r == 3) g.DesecrateKainerAltar(o); else { g.AddItem("holy_water", 1, false); g.UseInventoryItem(g.state.pc.inventory.FindIndex(x => x.id == "holy_water")); } if (rnd.Next(4) == 0) { var alt = lv.objects.FirstOrDefault(a => a.kind == "altar" && a.data == g.state.pc.god); if (alt != null) { g.state.pc.gold += 500; g.Penance(alt); } } }); break;
            case 31: case 32: Try("companion", () => {
                       var pet = g.CompanionActor; int o = rnd.Next(12);
                       if (g.Companion == null && rnd.Next(3) == 0) g.state.companion = new CompanionState { species = species[rnd.Next(species.Count)], name = "Fuzz2", bond = 25 };
                       if (o == 0) { var sp = species[rnd.Next(species.Count)]; var m = g.SpawnMonster(sp, p.x + 2, p.y, true); var td = Companions.Of(sp); if (m != null) { g.AddItem(td.treats[rnd.Next(td.treats.Count)].Key, 1, false); foreach (var t in td.treats) if (g.CountItem(t.Key) > 0) { g.TryTame(m, t.Key); break; } } }
                       else if (o == 1) g.ToggleCompanionStay();
                       else if (o == 2) g.CompanionGoTo(near);
                       else if (o == 3) g.RecallCompanion();
                       else if (o == 4 && g.Companion != null) { var td = Companions.Of(g.Companion.species); g.AddItem(td.Favorite, 1, false); if (rnd.Next(2) == 0) g.Companion.lastTreatDay = -1; g.FeedCompanion(td.Favorite); }
                       else if (o == 5) { g.AddItem("bandage", 1, false); g.BandageCompanion(); }
                       else if (o == 6) g.SetCompanionCombat(rnd.Next(2) == 0 ? "offensive" : "defensive");
                       else if (o == 7 && pet != null) g.ApplyDamage(pet, rnd.Next(3) == 0 ? 9999 : 5, "cut", null, 0);
                       else if (o == 8 && rnd.Next(8) == 0) g.ReleaseCompanion();
                       else if (o == 9 && pet != null) { var e = g.SpawnMonster("wolf", pet.x + 2, pet.y, true); if (e != null) e.aware = true; }
                       else if (o == 10) { var hs = g.OwnedHouses(); if (hs.Count > 0) g.SetCompanionDen(hs[rnd.Next(hs.Count)]); g.RenameCompanion("Burek" + rnd.Next(9)); }
                       else if (o == 11) { g.LeaveToWorld(); if (rnd.Next(2) == 0) g.RecallCompanion(); g.EnterLocation(loc, "edge"); }
                       if (g.Companion != null && g.CompanionActor != null && g.Companion.wounded && g.CompanionActor.hp > g.CompanionActor.maxHp) throw new Exception("zdrowie towarzysza");
                     }); break;
            case 21: Try("save/load", () => { if (rnd.Next(10) == 0) { var js = g.SaveToJson(); var g2 = new Game(db); g2.LoadFromJson(js); } }); break;
            case 33: case 34: case 35: Try("arena", () => {
                       int o = rnd.Next(8);
                       if (g.ArenaRewardPending && rnd.Next(2) == 0) { g.ArenaClaimReward(); arenaClaims++; return; }
                       if (o == 0) g.state.time.dayOfYearStart = 6 * Calendar.DaysPerMonth + rnd.Next(7) - g.state.time.day;   // Festiwal Łowiecki
                       if (g.ArenaBoutNow == null && g.player.y < 33 && rnd.Next(2) == 0) { g.player.x = 24; g.player.y = 34; }   // przedsionek – tam przyjmuje zapisy Mistrz Igrzysk
                       else if (g.ArenaBoutNow != null && !g.ArenaBoutNow.started && rnd.Next(2) == 0) { g.player.x = 24; g.player.y = 24; g.Wait(); return; }   // przejście przez kratę
                       if (g.ArenaBoutNow == null)
                       {
                         g.state.pc.hp = g.stats.MaxHp; g.state.pc.gold = Math.Max(g.state.pc.gold, 3000);
                         arenaStarts++;
                         if (o <= 1) g.ArenaStartContest(Game.ArenaContests[rnd.Next(Game.ArenaContests.Length)].id);
                         else g.ArenaStartTier(Math.Min(Game.ArenaTiers.Length, 1 + rnd.Next(g.ArenaBeaten + 1)));
                         if (o == 7 && g.state.arena != null) g.state.arena.beaten = Math.Min(10, g.state.arena.beaten + 3);
                       }
                       else if (o == 2) { foreach (var f in lv.actors.OfType<MonsterActor>().Where(m => m.arena && !m.dead).ToList()) g.ApplyDamage(f, rnd.Next(3) == 0 ? 9999 : 20, "fire", g.player); g.Wait(); }
                       else if (o == 3) { g.ApplyDamage(g.player, rnd.Next(2) == 0 ? 9999 : 25, "cut", null); g.Wait(); }
                       else if (o == 4) { var t = lv.actors.OfType<MonsterActor>().FirstOrDefault(m => m.arena && !m.dead); if (t != null) g.ShootAt(t.Pos); }
                       else g.Wait();
                     }); break;
          }
          // stosy w plecaku po każdej akcji: nie więcej niż limit (zwykłe egzemplarze)
          foreach (var st in g.state.pc.inventory)
            if (st.count <= 0 || st.count > Math.Max(1, db.Item(st.id)?.stack ?? 1) && st.BasePlain) {
              string key = "stos po akcji " + lastWhat + ": " + st.id + " ×" + st.count + " fuel=" + st.fuel;
              errors[key] = errors.TryGetValue(key, out var ce) ? ce + 1 : 1; st.count = Math.Max(1, Math.Min(st.count, Math.Max(1, db.Item(st.id)?.stack ?? 1))); }
        }
        if (g.dialogue != null) g.EndDialogue();
      }
    }
    Console.WriteLine($"akcji: {total}, różnych błędów: {errors.Count}" + (arenaStarts > 0 ? $" (Amfiteatr: {arenaStarts} prób wejścia na piasek, {arenaClaims} odebranych nagród)" : ""));
    foreach (var kv in errors.OrderByDescending(x => x.Value)) Console.WriteLine($"[{kv.Value}x] {kv.Key}\n");
    return errors.Count == 0 ? 0 : 1;
  }
}
