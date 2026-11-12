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
    var errors = new Dictionary<string,int>(); int total = 0;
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
      foreach (var loc in locs.OrderBy(x => rnd.Next()).Take(18)) {
        void Try(string what, Action a) { try { a(); total++; } catch (Exception e) { var key = what + ": " + e.GetType().Name + " " + e.Message + "\n" + string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(4)); errors[key] = errors.TryGetValue(key, out var c) ? c + 1 : 1; } }
        Try("enter " + loc, () => g.EnterLocation(loc, "edge"));
        for (int i = 0; i < per; i++) {
          if (g.gameOver) break;
          if (g.state.mode != "local" || g.level == null) { Try("reenter", () => g.EnterLocation(loc, "edge")); continue; }
          g.state.pc.hp = Math.Max(g.state.pc.hp, 15);
          int k = rnd.Next(22);
          var lv = g.level; var p = g.player.Pos;
          P2 near = new P2(p.x + rnd.Next(7) - 3, p.y + rnd.Next(7) - 3);
          if (g.dialogue != null) { var dl = g.dialogue; Try("dialog " + dl.def.id + "/" + dl.node?.id, () => { if (dl.options.Count > 0) g.ChooseOption(rnd.Next(dl.options.Count)); else g.EndDialogue(); }); continue; }
          if (g.pendingEvent != null) { Try("event", () => g.ResolveTravelEvent(rnd.Next(Math.Max(1, g.pendingEvent.options.Count)))); continue; }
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
            case 21: Try("save/load", () => { if (rnd.Next(10) == 0) { var js = g.SaveToJson(); var g2 = new Game(db); g2.LoadFromJson(js); } }); break;
          }
        }
        if (g.dialogue != null) g.EndDialogue();
      }
    }
    Console.WriteLine($"akcji: {total}, różnych błędów: {errors.Count}");
    foreach (var kv in errors.OrderByDescending(x => x.Value)) Console.WriteLine($"[{kv.Value}x] {kv.Key}\n");
    return errors.Count == 0 ? 0 : 1;
  }
}
