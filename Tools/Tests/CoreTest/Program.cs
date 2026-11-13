using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Arthalion;
class Program {
  static GameDB LoadDB() {
    var db = new GameDB();
    // szuka folderu z danymi w górę od miejsca uruchomienia
    string dir = null;
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
    {
      var cand = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Data");
      if (Directory.Exists(cand)) { dir = cand; break; }
    }
    if (dir == null) throw new Exception("Nie znaleziono Assets/Resources/Arthalion/Data");
    var files = Directory.GetFiles(dir, "*.json").Select(f => new KeyValuePair<string,string>(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f)));
    db.Load(files);
    return db;
  }
  static int fails = 0;
  static void Check(bool c, string msg) { if (!c) { fails++; Console.WriteLine("FAIL: " + msg); } }

  static bool Reachable(Level lv, P2 a, P2 b) {
    var m = lv.map; var seen = new bool[m.w*m.h]; var q = new Queue<P2>(); q.Enqueue(a); seen[m.I(a.x,a.y)] = true;
    while (q.Count>0) { var c=q.Dequeue(); if (P2.Cheb(c,b)<=1) return true;
      foreach (var d in P2.Dirs8) { var n=c+d; if(!m.In(n)||seen[m.I(n.x,n.y)]) continue; var o=lv.ObjectAt(n.x,n.y);
        bool door = o!=null && o.kind=="door"; if (lv.Blocked(n.x,n.y) && !door) continue; seen[m.I(n.x,n.y)]=true; q.Enqueue(n);} }
    return false;
  }

  static void Dump(Level lv, P2 c, int rad) {
    if (Environment.GetEnvironmentVariable("DEBUG_INTERIOR") == null) return;
    var m = lv.map;
    for (int y = c.y - rad; y <= c.y + rad; y++) { var sb = new System.Text.StringBuilder();
      for (int x = c.x - rad; x <= c.x + rad; x++) {
        if (!m.In(x,y)) { sb.Append(' '); continue; }
        var o = lv.ObjectAt(x,y); char ch;
        if (x==c.x && y==c.y) ch='@';
        else if (o != null) ch = o.kind=="door" ? 'D' : o.kind=="altar" ? 'A' : o.kind=="bed" ? 'B' : o.kind=="station" ? 'S' : o.kind=="chest" ? 'C' : 'o';
        else if (m.HasF(x,y)) { var f = m.FId(x,y); ch = f.StartsWith("wall") ? '#' : f=="bench" ? 'b' : !lv.Blocked(x,y) ? ',' : 'f'; }
        else ch = lv.Blocked(x,y) ? '~' : '.';
        sb.Append(ch); }
      Console.WriteLine("   " + sb); }
  }

  static void InteriorChecks(string id, Level lv, P2 start) {
    if (lv.entries.TryGetValue("temple", out var te)) { bool ok = !lv.Blocked(te.x, te.y) && Reachable(lv, te, start); Check(ok, $"{id}: ze świątyni (miejsce przebudzenia {te.x},{te.y}) nie da się wyjść"); if (!ok) { Dump(lv, te, int.TryParse(Environment.GetEnvironmentVariable("DUMP_RAD"), out var dr) ? dr : 8); if (Environment.GetEnvironmentVariable("DEBUG_INTERIOR") != null) { Console.WriteLine($"   start {start.x},{start.y} blocked={lv.Blocked(start.x,start.y)} te blocked={lv.Blocked(te.x,te.y)} f={lv.map.FId(te.x,te.y)} g={lv.map.GId(te.x,te.y)} obj={lv.ObjectAt(te.x,te.y)?.kind} rev={Reachable(lv,start,te)}"); Dump(lv, start, 6); } } }
    foreach (var o in lv.objects)
      if ((o.kind=="altar"||o.kind=="station"||o.kind=="bed") && !(lv.jailX0>=0 && o.x>=lv.jailX0 && o.x<=lv.jailX1 && o.y>=lv.jailY0 && o.y<=lv.jailY1))
        { bool ok = Reachable(lv, start, new P2(o.x,o.y)); Check(ok, $"{id}: {o.kind} {o.name} ({o.x},{o.y}) nieosiągalny"); if (!ok) Dump(lv, new P2(o.x,o.y), 6); }
  }

  static int Main(string[] args) {
    var db = LoadDB();
    Console.WriteLine("validate: " + db.Validate().Count);
    var gen = new MapGenerator(db);
    // 0. wnętrza osad przy wielu ziarnach (drzwi z różnych stron, przeniesione drzwi, ołtarz naprzeciw wejścia)
    { int n0 = fails, cnt = 0;
      foreach (var l in db.locations.Values.Where(x => x.type=="village"||x.type=="town"||x.type=="port"||x.type=="fort"||x.type=="city"||x.type=="capital"))
        for (int sd = 0; sd < (int.TryParse(Environment.GetEnvironmentVariable("INTERIOR_SEEDS"), out var ns) ? ns : 6); sd++) {
          Level lv; try { lv = gen.Generate(l, 0, 777 + sd * 1013, false); } catch (Exception e) { Check(false, $"gen {l.id} ziarno {sd}: {e.Message}"); continue; }
          cnt++;
          InteriorChecks(l.id + "#" + sd, lv, lv.entries.ContainsKey("start") ? lv.entries["start"] : new P2(1,1));
        }
      Console.WriteLine($"  wnętrza osad: {cnt} map, błędów {fails - n0}");
      if (Environment.GetEnvironmentVariable("ONLY_INTERIOR") != null) return fails == 0 ? 0 : 1; }
    // 1. generowanie wszystkich lokacji
    int lvls = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
    foreach (var l in db.locations.Values) {
      for (int depth = 0; depth <= (l.dungeon?.levels ?? 0); depth++) {
        Level lv = null;
        try { lv = gen.Generate(l, depth, 12345 + depth, false); lvls++; }
        catch (Exception e) { Check(false, $"gen {l.id}/{depth}: {e.Message}\n{e.StackTrace}"); continue; }
        P2 start = lv.entries.ContainsKey("start") ? lv.entries["start"] : (lv.entries.ContainsKey("stairs_up") ? lv.entries["stairs_up"] : new P2(1,1));
        // dojście do schodów w dół
        var down = lv.objects.FirstOrDefault(o => o.kind=="stairs_down");
        if (depth>0 && depth < l.dungeon.levels) Check(down!=null && Reachable(lv, start, new P2(down.x,down.y)), $"{l.id}/{depth}: schody w dół nieosiągalne");
        if (depth==0 && l.dungeon!=null) Check(down!=null, $"{l.id}: brak wejścia do lochu");
        if (depth==0 && down!=null) Check(Reachable(lv, start, new P2(down.x,down.y)), $"{l.id}: wejście do lochu nieosiągalne");
        // areszt w osadach z prawem: cela z kratą, skrzynia depozytu, cela osiągalna po otwarciu kraty
        if (depth==0 && (l.type=="town"||l.type=="port"||l.type=="fort"||l.type=="city"||l.type=="capital")) {
          bool cell = lv.objects.Any(o => o.data2=="cell"), dep = lv.objects.Any(o => o.data2=="deposit");
          Check(cell && dep && lv.entries.ContainsKey("jail"), $"{l.id}: areszt (krata {cell}, depozyt {dep})");
          if (cell && dep) Check(Reachable(lv, start, lv.entries["jail"]) && Reachable(lv, start, new P2(lv.objects.First(o=>o.data2=="deposit").x, lv.objects.First(o=>o.data2=="deposit").y)), $"{l.id}: cela/depozyt nieosiągalne");
        }
        // NPC osiągalni
        foreach (var n in lv.pendingNpcs) if (!string.IsNullOrEmpty(n.npc)) Check(Reachable(lv, start, new P2(n.x,n.y)), $"{l.id}: NPC {n.npc} nieosiągalny ({n.x},{n.y})");
        if (depth>0 && depth==l.dungeon.levels) { var sp = lv.spawns.FirstOrDefault(s=>s.id>=9000); if (l.dungeon.boss!=null) Check(sp!=null && Reachable(lv,start,new P2(sp.x,sp.y)), $"{l.id}/{depth}: boss nieosiągalny"); }
        // wnętrza: z miejsca przebudzenia w świątyni da się wyjść, do ołtarzy, stanowisk, łóżek i skrzyń da się podejść
        if (depth==0) InteriorChecks(l.id, lv, start);
        // krawędź osiągalna (wyjście)
        if (depth==0) { bool edge=false; var m=lv.map; for(int x=0;x<m.w&&!edge;x++) foreach(int y in new[]{0,m.h-1}) if(!lv.Blocked(x,y)&&Reachable(lv,start,new P2(x,y))){edge=true;break;}
          for(int y=0;y<m.h&&!edge;y++) foreach(int x in new[]{0,m.w-1}) if(!lv.Blocked(x,y)&&Reachable(lv,start,new P2(x,y))){edge=true;break;}
          Check(edge, $"{l.id}: brak wyjścia przez krawędź"); }
      }
    }
    Console.WriteLine($"wygenerowano {lvls} poziomów w {sw.ElapsedMilliseconds} ms");
    // 2. nowa gra dla każdej kombinacji
    var game = new Game(db);
    foreach (var h in db.homelands.Values) foreach (var p in db.professions.Values.Where(x=>x.id!="general")) foreach (var r in db.races.Values.Where(x=>x.playable)) {
      try {
        var o = new Game.NewGameOptions { name="Test", race=r.id, profession=p.id, homeland=h.id, god = p.needsGod ? "tigarus" : "", seed = 42, startElement = "fire" };
        game = new Game(db); game.NewGame(o);
        Check(game.level != null && game.player != null, "brak poziomu po NewGame");
        Check(game.state.quests.ContainsKey("main"), "brak głównego zadania");
      } catch (Exception e) { Check(false, $"NewGame {h.id}/{p.id}/{r.id}: {e}"); }
    }
    // 3. losowa rozgrywka
    var rnd = new Random(7);
    game = new Game(db);
    game.OnPlayerDied += () => { game.BeginLastJourney(); };
    game.NewGame(new Game.NewGameOptions { name="Bot", race="human", profession="mercenary", homeland="ligort", seed=99 });
    int actions = 0;
    try {
      foreach (var locId in new[]{"przylesie","hebanowe_moczary","kamienne_ostepy","kaldorn","martwe_kotliny","rubieze_umarlych","durvan","smocze_lasy"}) {
        game.EnterLocation(locId, "edge");
        for (int i=0;i<400;i++) {
          if (game.gameOver) break;
          if (game.state.mode!="local") { game.EnterLocation(locId,"edge"); }
          game.state.pc.hp = Math.Max(game.state.pc.hp, 10);
          int k = rnd.Next(10);
          if (k<6) game.TryMove(rnd.Next(3)-1, rnd.Next(3)-1);
          else if (k<7) game.Wait();
          else if (k<8) { var t = game.level.actors.FirstOrDefault(a=>a!=game.player && !a.dead && game.IsHostileToPlayer(a)); if (t!=null) game.UseAbility("power_strike", t.Pos); }
          else if (k<9) game.InteractHere();
          else game.PickUp();
          actions++;
        }
        if (game.dialogue != null) game.EndDialogue();
      }
      // loch
      game.EnterLocation("kamienne_ostepy","edge");
      game.ChangeDepth(1,"stairs_up"); Check(game.level.depth==1, "zejście do lochu");
      for (int i=0;i<200;i++){ game.state.pc.hp = Math.Max(game.state.pc.hp, 20); game.TryMove(rnd.Next(3)-1, rnd.Next(3)-1); }
      game.ChangeDepth(0,"stairs_down");
    } catch (Exception e) { Check(false, "rozgrywka: " + e); }
    Console.WriteLine($"akcje: {actions}, dzień {game.state.time.day}, poziom {game.state.pc.level}, zabite {game.state.pc.kills}, zgony {game.state.deaths}");
    // 3b. drzwi: wejście w drzwi otwiera je, kolejny krok przez nie przechodzi (błąd: drugi krok je zamykał)
    try {
      var gd = new Game(db);
      gd.NewGame(new Game.NewGameOptions { name="Drzwi", race="human", profession="mercenary", homeland="ligort", seed=3 });
      gd.EnterLocation("przylesie","edge");
      foreach (var a in gd.level.actors) if (a is MonsterActor) a.dead = true;   // dzika zwierzyna na skraju wsi zatrzymywałaby marsz
      int doorsOk = 0, doorsTried = 0;
      foreach (var door in gd.level.objects.Where(o => o.kind=="door" && !o.locked).ToList()) {
        foreach (var d in new[]{ new P2(1,0), new P2(-1,0), new P2(0,1), new P2(0,-1) }) {
          var outside = new P2(door.x - d.x, door.y - d.y); var inside = new P2(door.x + d.x, door.y + d.y);
          if (gd.level.Blocked(outside.x, outside.y) || gd.level.Blocked(inside.x, inside.y)) continue;
          if (gd.level.ActorAt(outside.x, outside.y) != null || gd.level.ActorAt(inside.x, inside.y) != null) continue;
          doorsTried++;
          door.open = false;
          gd.player.x = outside.x; gd.player.y = outside.y;
          foreach (var a in gd.level.actors) if (a != gd.player && P2.Cheb(a.Pos, gd.player.Pos) < 4) { a.x = 0; a.y = 0; }
          gd.TryMove(d.x, d.y); // otwiera
          bool opened = door.open;
          gd.TryMove(d.x, d.y); // wchodzi w próg
          bool onDoor = gd.player.x == door.x && gd.player.y == door.y;
          gd.TryMove(d.x, d.y); // wchodzi do środka
          bool inner = gd.player.x == inside.x && gd.player.y == inside.y;
          Check(opened && onDoor && inner && door.open, $"drzwi ({door.x},{door.y}): otwarte={opened} próg={onDoor} środek={inner}");
          if (opened && onDoor && inner) doorsOk++;
          // marsz kliknięciem przez zamknięte drzwi z powrotem na zewnątrz
          door.open = false;
          var far = new P2(outside.x - d.x, outside.y - d.y);
          if (!gd.level.Blocked(far.x, far.y) && gd.SetAutoPath(far)) {
            int guard = 0; while (gd.autoPath != null && gd.autoPath.Count > 0 && guard++ < 20) gd.StepAutoPath();
            Check(gd.player.x == far.x && gd.player.y == far.y, $"marsz przez drzwi ({door.x},{door.y}) nie dotarł: {gd.player.x},{gd.player.y} cel {far.x},{far.y} d={d.x},{d.y} log: " + (gd.log.Count > 0 ? gd.log[gd.log.Count-1].text : "") + " | obj@far=" + gd.level.ObjectAt(far.x, far.y)?.kind + " f@far=" + gd.level.map.FId(far.x, far.y) + " actor@far=" + gd.level.ActorAt(far.x, far.y)?.name);
          }
          break;
        }
      }
      Console.WriteLine($"drzwi: {doorsOk}/{doorsTried} przejść");
      Check(doorsTried > 0, "nie znaleziono drzwi do testu");
    } catch (Exception e) { Check(false, "drzwi: " + e); }
    // 3c. dialogi i kwestie mieszkańców: podstawienia bez pozostałości „{…}”, obie płcie, wszystkie węzły
    try {
      foreach (var gender in new[]{"m","f"}) {
        var gt = new Game(db);
        gt.NewGame(new Game.NewGameOptions { name="Tekst", race="dwarf", profession="priest", god="vinri", homeland="galithia", gender=gender, seed=11 });
        gt.EnterLocation("przylesie","edge");
        var npc = gt.level.actors.OfType<NpcActor>().FirstOrDefault(a => !a.hostile);
        int nodes = 0;
        foreach (var d in db.dialogues.Values) {
          if (npc != null) { npc.dialogue = d.id; gt.StartDialogue(npc); } else gt.StartScriptDialogue(d.id);
          foreach (var nd in d.nodes) {
            var texts = new List<string> { nd.text };
            if (nd.alts != null) texts.AddRange(nd.alts.Select(a => a.text));
            texts.AddRange(nd.options.Select(o => o.text));
            foreach (var t0 in texts) foreach (var t1 in (t0 ?? "").Split(new[]{"||"}, StringSplitOptions.None)) {
              string t = gt.Substitute(t1);
              Check(!t.Contains("{") && !t.Contains("}"), $"dialog {d.id}/{nd.id}: niepodstawiony znacznik w „{t}”");
            }
            nodes++;
          }
          gt.EndDialogue();
        }
        // kwestie w przelocie
        int barks = 0;
        foreach (var n in gt.level.actors.OfType<NpcActor>()) for (int i = 0; i < 20; i++) {
          var line = gt.BarkLine(n);
          if (line == null) continue;
          barks++;
          Check(!line.Contains("{") && !line.Contains("||"), $"kwestia {n.role}: „{line}”");
        }
        if (gender == "m") Console.WriteLine($"dialogi: {db.dialogues.Count} ({nodes} węzłów), kwestie w przelocie: {barks}");
        Check(barks > 0, "brak kwestii w przelocie");
      }
    } catch (Exception e) { Check(false, "dialogi: " + e); }
    // 4. zapis/odczyt
    try {
      string json = game.SaveToJson();
      var g2 = new Game(db); g2.LoadFromJson(json);
      Check(g2.state.pc.name == game.state.pc.name && g2.state.pc.level == game.state.pc.level, "zapis/odczyt postaci");
      Check(g2.level != null, "poziom po wczytaniu");
      Console.WriteLine("zapis: " + json.Length/1024 + " KB");
    } catch (Exception e) { Check(false, "zapis: " + e); }
    // 5. podróże
    try {
      game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Wędrowiec", race="elf", profession="hunter", homeland="ligort", seed=5 });
      game.AddItem("ration", 40, false); game.state.pc.gold = 2000;
      game.LeaveToWorld();
      foreach (var dest in new[]{"elonhall","durvan","kentrahs","kazalfell","martwe_kotliny","walenhall","przylesie"}) {
        var plan = game.PlanTravel(dest, "foot");
        Check(plan.error == null, $"plan do {dest}: {plan.error}");
        if (plan.error != null) continue;
        Console.WriteLine($"  {game.state.worldNode} -> {dest}: {plan.legs.Count} odc., {plan.km:F0} km, {plan.days:F1} dni, koszt {plan.cost}, " + string.Join(",", plan.legs.Select(l=>l.mode).Distinct()));
        foreach (var v in new[]{"land","safe"}) { var pv = game.PlanTravel(dest, "foot", v); Console.WriteLine($"     {v}: " + (pv.error ?? $"{pv.legs.Count} odc., {pv.days:F1} dni, koszt {pv.cost}, ryzyko {pv.risk:F2}, " + string.Join(",", pv.legs.Select(l=>l.mode).Distinct()))); if (v == "land") Check(pv.error != null || pv.legs.All(l => l.mode != "ship" && l.mode != "boat"), "wariant lądowy bez wody"); }
        game.StartTravel(plan);
        int guard = 0;
        while (game.Traveling && guard++ < 500) {
          var st = game.TravelStep();
          if (st == TravelStatus.Event) {
            var ev = game.pendingEvent;
            game.ResolveTravelEvent(0);
            if (game.state.mode == "local") { // walka – wygraj szybko
              foreach (var a in game.level.actors.ToArray()) if (a != game.player) a.dead = true;
              game.level.actors.RemoveAll(a=>a.dead && a!=game.player);
              game.LeaveToWorld();
            }
            if (game.dialogue != null) game.EndDialogue();
          }
          if (st == TravelStatus.Arrived) break;
          if (game.gameOver) break;
          game.state.pc.hp = Math.Max(game.state.pc.hp, 30);
        }
        Check(game.state.location == dest || game.state.worldNode == dest, $"nie dotarto do {dest} (jest {game.state.worldNode})");
        if (game.state.mode == "local") game.LeaveToWorld();
      }
      Console.WriteLine($"  podróże: dzień {game.state.time.day} ({Calendar.DateString(game.state.time)}), racje {game.CountItem("ration")}");
    } catch (Exception e) { Check(false, "podróż: " + e); }
    // 6. Ostatnia Podróż
    try {
      game = new Game(db);
      bool died = false; game.OnPlayerDied += () => died = true;
      game.NewGame(new Game.NewGameOptions { name="Duch", race="dwarf", profession="priest", god="pansus", homeland="galithia", seed=8 });
      game.DamagePlayerRaw(9999, "test");
      Check(died, "śmierć nie wywołała zdarzenia");
      game.BeginLastJourney();
      Check(game.level.isDeathRealm, "brak Wymiaru Umarłych");
      var portal = game.level.objects.First(o=>o.kind=="portal");
      var path = PathFinder.Find(game.level, game.player.Pos, new P2(portal.x, portal.y), 20000, true);
      Check(path != null, "brak drogi do światła");
      int steps=0; while (game.level != null && game.level.isDeathRealm && steps++ < 300) { var p = PathFinder.Find(game.level, game.player.Pos, new P2(portal.x,portal.y), 20000, true); if (p==null||p.Count==0) break; game.TryMove(p[0].x-game.player.x, p[0].y-game.player.y); }
      Console.WriteLine($"  Ostatnia Podróż: kroki {steps}, piętna {game.state.pc.kainerMarks}, lokacja {game.state.location}, poziom null? {game.level==null}");
      Check(game.level != null && !game.level.isDeathRealm, "nie wrócono z Wymiaru Umarłych");
    } catch (Exception e) { Check(false, "ostatnia podróż: " + e); }
    // 7. główny wątek przez skrypty
    try {
      game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Bohater", race="human", profession="wildmage", homeland="ligort", seed=3, startElement="air" });
      int idx0; var courier = game.level.actors.OfType<NpcActor>().FirstOrDefault(n=>n.npcId=="courier");
      Check(courier != null, "brak kuriera w Przylesiu");
      game.StartDialogue(courier);
      Check(game.dialogue != null, "dialog kuriera");
      // przejdź dialog: opcja 0 do końca
      int g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.CountItem("courier_letter")==1, "list kuriera");
      Check(game.state.quests["main"].stage=="capital", "etap capital, jest " + game.state.quests["main"].stage);
      game.EnterLocation("kaldorn","gate");
      var king = game.level.actors.OfType<NpcActor>().FirstOrDefault(n=>n.npcId=="ladrigal");
      Check(king != null, "brak króla w Kaldornie");
      game.StartDialogue(king); game.ChooseOption(0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="academy", "etap academy, jest " + game.state.quests["main"].stage);
      game.EnterLocation("elonhall","gate");
      var ilse = game.level.actors.OfType<NpcActor>().FirstOrDefault(n=>n.npcId=="magistra_ilse");
      Check(ilse != null, "brak Ilse w Elonhall");
      game.StartDialogue(ilse); idx0 = game.dialogue.options.FindIndex(o=>o.text.Contains("Przysłał mnie")); game.ChooseOption(idx0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="star_map", "etap star_map, jest " + game.state.quests["main"].stage);
      Check(game.Loc("martwe_kotliny").discovered, "odkrycie Martwych Kotlin");
      game.AddItem("lanar_star_map");
      Check(game.state.quests["main"].stage=="map_return", "etap map_return");
      game.StartDialogue(ilse); 
      int idx = game.dialogue.options.FindIndex(o=>o.text.Contains("gwiezdną mapę")); game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="fortress", "etap fortress, jest " + game.state.quests["main"].stage);
      game.RunScript("flag:white_lady_dead", null);
      Check(game.state.quests["main"].stage=="bormfar", "etap bormfar");
      game.EnterLocation("aethren","gate");
      var bf = game.level.actors.OfType<NpcActor>().FirstOrDefault(n=>n.npcId=="bormfar");
      Check(bf != null, "brak Bormfara");
      game.state.pc.gold += 100;
      game.StartDialogue(bf); idx = game.dialogue.options.FindIndex(o=>o.text.Contains("60 koron")); game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="dragon", "etap dragon, jest " + game.state.quests["main"].stage);
      Check(game.Var("know_lair")==1, "know_lair");
      // leże smoka
      game.EnterLocation("wichrowe_grzbiety","edge");
      game.ChangeDepth(1,"stairs_up"); game.ChangeDepth(2,"stairs_up"); game.ChangeDepth(3,"stairs_up");
      Check(game.level.depth==3, "leże poziom 3, jest " + game.level.depth);
      var dragon = game.level.actors.OfType<MonsterActor>().FirstOrDefault(m=>m.def.id=="blue_dragon");
      Check(dragon != null, "brak smoka");
      game.AddItem("lanar_eye");
      game.StartScriptDialogue("dlg_dragon"); game.ChooseOption(0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.CountItem("tigarus_key")==1, "klucz od smoka");
      Check(game.state.quests["main"].stage=="return_key", "etap return_key, jest " + game.state.quests["main"].stage);
      Check(dragon.dead, "smok odleciał");
      game.EnterLocation("elonhall","gate"); ilse = game.level.actors.OfType<NpcActor>().First(n=>n.npcId=="magistra_ilse");
      game.StartDialogue(ilse); idx = game.dialogue.options.FindIndex(o=>o.text.Contains("Klucz Tigarusa")); game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="gates", "etap gates");
      Check(game.EnterLocation("wrota_wymiarow","edge"), "wejście do Wrót");
      game.RunScript("flag:lich_lord_dead", null);
      game.StartScriptDialogue("dlg_gates"); game.ChooseOption(0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].done, "główny wątek ukończony");
      Console.WriteLine("  główny wątek: OK, poziom " + game.state.pc.level + ", PD " + game.state.pc.xp);
    } catch (Exception e) { Check(false, "wątek główny: " + e); }
    // 8. skradanie: chodzenie po mieście bez wrogów nie uczy; nieświadomy wróg w pobliżu – uczy (z limitem)
    try {
      var gs = new Game(db);
      gs.NewGame(new Game.NewGameOptions { name="Cień", race="human", profession="mercenary", homeland="ligort", seed=5 });
      gs.EnterLocation("marwen","edge");
      foreach (var a in gs.level.actors) if (a is MonsterActor) a.dead = true;
      gs.ToggleStealth();
      float s0 = gs.stats.Skill("stealth");
      var rs = new Random(3);
      for (int i = 0; i < 300; i++) { gs.state.pc.hp = Math.Max(gs.state.pc.hp, 10); if (!gs.player.Has("stealth")) gs.ToggleStealth(); gs.TryMove(rs.Next(3)-1, rs.Next(3)-1); if (gs.state.mode != "local") gs.EnterLocation("marwen","edge"); }
      Check(gs.stats.Skill("stealth") - s0 < 0.01f, "skradanie po mieście bez wrogów nie powinno uczyć (" + s0 + " -> " + gs.stats.Skill("stealth") + ")");
      // nieświadomy wilk w polu widzenia
      gs.EnterLocation("przylesie","edge");
      foreach (var a in gs.level.actors) if (a is MonsterActor) a.dead = true;
      var pp = gs.player.Pos; P2? spot = null;
      for (int dx = -6; dx <= 6 && spot == null; dx++) for (int dy = -6; dy <= 6; dy++) { var q = new P2(pp.x+dx, pp.y+dy); if (P2.Cheb(q,pp) >= 4 && gs.level.map.In(q) && !gs.level.Blocked(q.x,q.y) && gs.level.ActorAt(q.x,q.y)==null && Fov.LineOfSight(gs.level, q, pp)) { spot = q; break; } }
      if (spot != null) {
        var wolf = gs.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive"), spot.Value.x, spot.Value.y, true);
        wolf.aware = false;
        if (!gs.player.Has("stealth")) gs.ToggleStealth();
        float s1 = gs.stats.Skill("stealth");
        for (int i = 0; i < 6; i++) { wolf.aware = false; var back = gs.player.Pos; gs.TryMove(0, 0 == i % 2 ? 1 : -1); }
        Check(gs.stats.Skill("stealth") > s1, "skradanie przy nieświadomym wrogu powinno uczyć");
        Check(wolf.stealthPractice <= 12, "limit nauki na jednym wrogu");
      }
    } catch (Exception e) { Check(false, "skradanie: " + e); }
    // 9. klik-marsz: mieszkaniec na posterunku na drodze nie przerywa marszu (obejście albo czekanie)
    try {
      var gw = new Game(db);
      gw.NewGame(new Game.NewGameOptions { name="Marsz", race="human", profession="mercenary", homeland="ligort", seed=8 });
      gw.EnterLocation("marwen","edge");
      foreach (var a in gw.level.actors) if (a is MonsterActor) a.dead = true;
      var shopNpc = gw.level.actors.OfType<NpcActor>().FirstOrDefault(n => !string.IsNullOrEmpty(n.shop));
      int okRuns = 0, runs = 0;
      var rp = new Random(11);
      for (int t = 0; t < 40 && runs < 8 && shopNpc != null; t++) {
        var tgt = new P2(gw.player.x + rp.Next(-18, 19), gw.player.y + rp.Next(-18, 19));
        if (!gw.level.map.In(tgt) || gw.level.Blocked(tgt.x, tgt.y) || gw.level.ActorAt(tgt.x, tgt.y) != null) continue;
        if (!gw.SetAutoPath(tgt) || gw.autoPath.Count < 4) continue;
        var nxt = gw.autoPath[0];
        if (gw.level.ActorAt(nxt.x, nxt.y) != null || gw.level.ObjectAt(nxt.x, nxt.y) != null) continue;
        int ox = shopNpc.x, oy = shopNpc.y; shopNpc.x = nxt.x; shopNpc.y = nxt.y;
        runs++;
        bool r1 = gw.StepAutoPath();
        if (r1 && gw.autoPath != null) okRuns++;
        int guard = 0; while (gw.autoPath != null && gw.autoPath.Count > 0 && guard++ < 200) gw.StepAutoPath();
        shopNpc.x = ox; shopNpc.y = oy;
      }
      Check(runs == 0 || okRuns == runs, $"marsz omija/czeka na kupca na drodze ({okRuns}/{runs})");
      Console.WriteLine($"  marsz z przeszkodą: {okRuns}/{runs}");
    } catch (Exception e) { Check(false, "marsz: " + e); }
    // 11. sprzęt: zużycie, naprawa (kowadło / zestaw / kowal), ulepszenie, runy, światło
    try {
      var gg = new Game(db);
      gg.NewGame(new Game.NewGameOptions { name="Kowal", race="dwarf", profession="blacksmith", homeland="ligort", seed=12 });
      gg.EnterLocation("kaldorn","edge");
      foreach (var a in gg.level.actors) if (a is MonsterActor) a.dead = true;
      var c = gg.state.pc;
      var w = c.equip["weapon"];
      Check(w != null && Gear.MaxDur(db, w) > 0, "młot kowala ma wytrzymałość");
      float m0 = gg.stats.MeleeMult;
      gg.WearSlot("weapon", 10000);
      Check(Gear.Cond(db, w) == 0, "zniszczona broń");
      Check(gg.stats.MeleeMult < m0 - 0.4f, "zniszczona broń zadaje mniej (" + m0 + " -> " + gg.stats.MeleeMult + ")");
      // zestaw naprawczy w polu
      int kits = gg.CountItem("repair_kit");
      Check(gg.Repair(w, "kit") && gg.CountItem("repair_kit") == kits - 1 && Gear.Cond(db, w) > 0.3f, "naprawa zestawem");
      // kowadło: postaw gracza przy kuźni
      var anvil = gg.level.objects.FirstOrDefault(o => o.kind == "station" && o.data == "forge");
      Check(anvil != null, "kuźnia w Kaldornie");
      if (anvil != null) {
        var spot = gg.FreeSpotNear(new P2(anvil.x, anvil.y)); gg.player.x = spot.x; gg.player.y = spot.y;
        gg.AddItem("iron_ingot", 10, false);
        float before = Gear.Cond(db, w);
        var plan = gg.PlanRepair(w, "forge");
        Check(plan.can, "plan naprawy przy kowadle: " + plan.why);
        gg.Repair(w, "forge");
        Check(Gear.Cond(db, w) > before && Gear.Cond(db, w) <= gg.ForgeRepairCap + 0.01f, "naprawa przy kowadle do granicy Kowalstwa");
        // ulepszenie +1
        gg.AddItem("coal", 5, false);
        c.skills["smithing"] = 45;
        Check(!gg.PlanUpgrade(w, false).can || Gear.Cond(db, w) >= 0.75f, "ulepszenie wymaga sprawnego przedmiotu");
        Gear.SetCond(db, w, 1f);
        var up = gg.PlanUpgrade(w, false);
        Check(up.can, "plan ulepszenia: " + up.why);
        float mm = gg.stats.MeleeMult;
        Check(gg.Upgrade(w, false) && w.up == 1 && gg.stats.MeleeMult > mm, "ulepszenie +1 zwiększa obrażenia");
      }
      // kowal: naprawa za opłatą i runa bez ryzyka
      c.gold = 5000;
      gg.WearSlot("weapon", 30);
      Check(gg.Repair(w, "npc") && Gear.Cond(db, w) > 0.99f, "naprawa u kowala do pełna");
      gg.AddItem("rune_ember", 1, false);
      Check(gg.InscribeRune(w, "rune_ember", true) && w.runes != null && w.runes.Contains("rune_ember") && gg.stats.weaponRunes.Count == 1, "runa żaru na broni");
      Check(!gg.PlanRune(w, "rune_guard", true).can, "runa pancerza nie pasuje do broni");
      // zapis i odczyt zachowują stan egzemplarza
      string js = gg.SaveToJson(); var g3 = new Game(db); g3.LoadFromJson(js);
      var w3 = g3.state.pc.equip["weapon"];
      Check(w3.up == 1 && w3.runes != null && w3.runes.Count == 1, "zapis: ulepszenie i runy");
      // światło: pochodnia w lochu się wypala, następna zapala się sama
      gg.EnterLocation("kamienne_ostepy","edge"); gg.ChangeDepth(1, "stairs_up");
      foreach (var a in gg.level.actors) if (a is MonsterActor) a.dead = true;
      gg.AddItem("torch", 3, false);
      int ti = c.inventory.FindIndex(x => x.id == "torch"); gg.Equip(ti);
      int torches = gg.CountItem("torch") + 1;
      for (int i = 0; i < 260; i++) { c.hp = Math.Max(c.hp, 20); gg.Wait(); }
      Check(gg.CountItem("torch") + (c.equip.ContainsKey("offhand") && c.equip["offhand"]?.id == "torch" ? 1 : 0) == torches - 1, "pochodnia wypaliła się po ~2 h, zapalono kolejną");
      Check(gg.stats.Mod("light") > 0, "nadal jest światło");
      // latarnia + olej
      gg.AddItem("lantern", 1, false); gg.AddItem("lamp_oil", 2, false);
      gg.Equip(c.inventory.FindIndex(x => x.id == "lantern"));
      c.equip["offhand"].fuel = 1;
      gg.Wait(); gg.Wait();
      Check(gg.CountItem("lamp_oil") == 1 && Gear.Fuel(db, c.equip["offhand"]) > 900, "latarnia sama dolewa oleju");
      Console.WriteLine("  sprzęt: OK");
    } catch (Exception e) { Check(false, "sprzęt: " + e); }
    // 13. stosy po założeniu / zdjęciu i przestawianie w plecaku (przeciąganie)
    try {
      var gs = new Game(db);
      gs.NewGame(new Game.NewGameOptions { name="Porządnicki", race="human", profession="hunter", homeland="ligort", seed=5 });
      var c = gs.state.pc;
      c.equip.Remove("offhand");
      c.inventory.RemoveAll(x => x.id == "torch" || x.id == "bandage");
      gs.AddItem("torch", 5, false);
      gs.Equip(c.inventory.FindIndex(x => x.id == "torch"));
      Check(c.equip.TryGetValue("offhand", out var eq) && eq.id == "torch" && eq.count == 1 && gs.CountItem("torch") == 4, "założona jedna pochodnia, 4 w stosie");
      gs.Unequip("offhand", false);
      Check(c.inventory.Count(x => x.id == "torch") == 1 && gs.CountItem("torch") == 5, "zdjęta pochodnia wraca do stosu");
      gs.Equip(c.inventory.FindIndex(x => x.id == "torch"));
      c.equip["offhand"].fuel = 50;                       // nadpalona
      gs.Unequip("offhand", false);
      Check(c.inventory.Count(x => x.id == "torch") == 1 && gs.CountItem("torch") == 5, "nadpalona pochodnia też wraca do stosu");
      gs.Equip(c.inventory.FindIndex(x => x.id == "torch"));
      Check(c.equip["offhand"].fuel == 50 && c.inventory.First(x => x.id == "torch").fuel < 0, "najpierw zapala się ta nadpalona");
      gs.Unequip("offhand", false);
      // przestawianie: przed / za celem, na koniec, łączenie stosów (z limitem)
      gs.AddItem("bandage", 2, false);
      var torch = c.inventory.First(x => x.id == "torch"); var band = c.inventory.First(x => x.id == "bandage");
      gs.MoveInventoryItem(band, torch, false);
      Check(c.inventory.IndexOf(band) == c.inventory.IndexOf(torch) - 1, "bandaże przed pochodniami");
      gs.MoveInventoryItem(band, torch, true);
      Check(c.inventory.IndexOf(band) == c.inventory.IndexOf(torch) + 1, "bandaże za pochodniami");
      gs.MoveInventoryItem(band, null, false);
      Check(c.inventory[c.inventory.Count - 1] == band, "bandaże na końcu");
      int stackMax = db.Item("bandage").stack;
      var extra = new ItemStack("bandage", 3, 0); c.inventory.Insert(0, extra);   // drugi stos tego samego
      Check(gs.MoveInventoryItem(extra, band, false) && !c.inventory.Contains(extra) && band.count == 5, "upuszczenie na taki sam przedmiot łączy stosy");
      band.count = stackMax - 1; var extra2 = new ItemStack("bandage", 3, 0); c.inventory.Add(extra2);
      gs.MoveInventoryItem(extra2, band, false);
      Check(band.count == stackMax && extra2.count == 2 && c.inventory.Contains(extra2), "łączenie tylko do limitu stosu");
      // zdejmowanie na wskazane miejsce
      gs.AddItem("iron_dagger", 1, false);
      gs.Equip(c.inventory.FindIndex(x => x.id == "iron_dagger"));
      string wid = c.equip["weapon"].id;
      gs.Unequip("weapon", false, 0);
      Check(c.inventory[0].id == wid, "zdjęta broń trafia na wskazane miejsce");
      Console.WriteLine("  stosy i przestawianie: OK");
    } catch (Exception e) { Check(false, "stosy: " + e); }
    // 14. nauka umiejętności: im wyżej, tym wolniej; łatwizny prawie nie uczą; drobny handel nie wymaksuje Handlu
    try {
      Check(Game.LearnCurve(0) > Game.LearnCurve(25) && Game.LearnCurve(25) > Game.LearnCurve(50) && Game.LearnCurve(50) > Game.LearnCurve(75) && Game.LearnCurve(75) > Game.LearnCurve(95) && Game.LearnCurve(95) > 0, "krzywa nauki maleje");
      Check(Game.LearnCurve(90) < Game.LearnCurve(10) / 10, "przy 90 co najmniej 10× wolniej niż przy 10");
      Check(Game.Challenge(20, 60) <= 0.11f && Math.Abs(Game.Challenge(50, 50) - 1) < 0.01f && Game.Challenge(80, 50) > 1.4f, "mnożnik wyzwania");
      var gl = new Game(db);
      gl.NewGame(new Game.NewGameOptions { name="Uczeń", race="human", profession="hunter", homeland="ligort", seed=9 });
      var cs = gl.state.pc.skills;
      int Steps(string sk, float from, float to, float amount, Func<float, float> diff, int cap = 200000) {
        cs[sk] = from; int n = 0; while (U.GetOr(cs, sk) < to && n < cap) { gl.TrainSkill(sk, amount, diff(U.GetOr(cs, sk))); n++; } return n; }
      int rats = Steps("melee", 30, 50, 0.12f, v => 15);          // szczury (poz. 1)
      int fair = Steps("melee", 30, 50, 0.12f, v => v + 5);       // przeciwnicy na miarę
      Check(rats > 3 * fair, $"walka ze słabymi uczy dużo wolniej ({rats} vs {fair} ciosów)");
      int low = Steps("melee", 10, 20, 0.12f, v => v + 5), high = Steps("melee", 80, 90, 0.12f, v => v + 5);
      Check(high > 8 * low, $"10 pkt przy 80–90 trwa dłużej niż przy 10–20 ({high} vs {low})");
      // handel: sprzedaż/kupno drobiazgów za 1–3 tal. tysiące razy
      gl.EnterLocation("kaldorn","edge");
      var shopNpc = gl.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "merchant" && !string.IsNullOrEmpty(n.shop));
      if (shopNpc != null) {
        cs["trade"] = 0; gl.state.pc.gold = 100000;
        int done = 0;
        for (int i = 0; i < 1500; i++) {
          var st = gl.ShopStock(shopNpc.shop); int k = st.FindIndex(x => gl.BuyPriceOf(shopNpc.shop, x) <= 3);
          if (k < 0) break;
          done++;
          string id = st[k].id; gl.Buy(shopNpc.shop, k, 1);
          int inv = gl.state.pc.inventory.FindIndex(x => x.id == id); if (inv >= 0) gl.Sell(shopNpc.shop, inv, 1);
        }
        Check(done >= 1000 && U.GetOr(cs, "trade") < 15, $"{done}× kupno i sprzedaż drobiazgu nie wymaksuje Handlu (jest {U.GetOr(cs, "trade"):0.0})");
        Console.WriteLine($"  handel drobiazgami: {done} obrotów → Handel {U.GetOr(cs, "trade"):0.0}");
      } else Check(false, "brak kupca w Kaldornie do testu handlu");
      // wyrównanie: przy zadaniach na miarę (trudność = umiejętność + 5) czas do 50 dla głównych czynności w podobnym zakresie
      var rate = new Dictionary<string, (float amt, float perHour)> { {"melee",(0.12f,200)}, {"magic",(0.4f,60)}, {"alchemy",(0.6f,40)}, {"smithing",(1.0f,25)}, {"trade",(0.7f,30)}, {"herbalism",(0.9f,30)}, {"stealth",(0.4f,80)} };
      var hours = new Dictionary<string, float>();
      foreach (var kv in rate) hours[kv.Key] = Steps(kv.Key, 0, 50, kv.Value.amt, v => v + 5) / kv.Value.perHour;
      float hmin = hours.Values.Min(), hmax = hours.Values.Max();
      Console.WriteLine("  nauka 0→50 (h skupionej gry): " + string.Join(", ", hours.Select(kv => kv.Key + " " + kv.Value.ToString("0.0"))));
      Check(hmax < 1.6f * hmin, $"umiejętności rosną w podobnym tempie ({hmin:0.0}–{hmax:0.0} h)");
      Console.WriteLine("  nauka umiejętności: OK");
    } catch (Exception e) { Check(false, "nauka: " + e); }
    // 12. kradzież kieszonkowa, przyłapanie, areszt, odsiadka, depozyt
    try {
      var gc = new Game(db);
      gc.NewGame(new Game.NewGameOptions { name="Rzezimieszek", race="human", profession="smuggler", homeland="ligort", seed=21 });
      gc.EnterLocation("kaldorn","edge");
      foreach (var a in gc.level.actors) if (a is MonsterActor) a.dead = true;
      var c = gc.state.pc;
      c.attrs["zrecznosc"] = 2; c.skills["stealth"] = 0;   // niezdarny złodziej – szybko wpadnie
      int gold0 = c.gold;
      int tries = 0;
      foreach (var n in gc.level.actors.OfType<NpcActor>().Where(n => n.role == "villager" || n.role == "merchant").ToList()) {
        if (gc.arrest != null || tries > 40) break;
        var spot = gc.FreeSpotNear(n.Pos); gc.player.x = spot.x; gc.player.y = spot.y;
        if (P2.Cheb(spot, n.Pos) > 1) continue;
        if (!gc.player.Has("stealth")) gc.ToggleStealth();
        Check(gc.PickpocketBlocker(n) == null, "kradzież możliwa: " + gc.PickpocketBlocker(n));
        gc.Pickpocket(n); tries++;
        Check(gc.PickpocketBlocker(n) != null, "drugi raz tego samego dnia – nie");
      }
      Check(gc.arrest != null, "złodziej w końcu przyłapany (" + tries + " prób)");
      if (gc.arrest != null) {
        Check(gc.arrest.jailHere, "w Kaldornie jest areszt");
        int items = c.inventory.Count;
        gc.ArrestJail();
        var j = gc.state.jail;
        Check(j != null && j.InCell(gc.player.x, gc.player.y) && c.gold == 0, "w celi, sakiewka w depozycie");
        var door = gc.level.objects.First(o => o.data2 == "cell");
        Check(door.locked && !door.open, "krata zamknięta");
        // wróg kilka pól od celi (np. nocny potwór na zewnątrz) nie przeszkadza w spaniu za kratą
        var outside = gc.FreeSpotNear(new P2(gc.player.x, gc.player.y - 5));
        var lurker = gc.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive"), outside.x, outside.y, true);
        Check(gc.CanRest(out var whyRest) && gc.InJailCell, "w celi można spać mimo wroga w pobliżu: " + whyRest);
        lurker.dead = true;
        // odsiadka
        int left = j.releaseAt - gc.NowMinutes;
        gc.Rest(left + 2, false);
        Check(j.served && !door.locked, "po wyroku krata otwarta (" + gc.JailStatusText() + ")");
        var dep = gc.level.objects.First(o => o.data2 == "deposit");
        var sp = gc.FreeSpotNear(new P2(dep.x, dep.y)); gc.player.x = sp.x; gc.player.y = sp.y;
        Check(gc.ClaimDeposit(dep) && gc.state.jail == null && c.gold > 0 && c.inventory.Count >= items - 1, "depozyt odebrany");
      }
      // grzywna i wykręcanie się
      var v = gc.level.actors.OfType<NpcActor>().First(n => n.role == "villager" && !n.dead);
      c.gold = 1000;
      gc.Caught(v, "próba kradzieży", 0, null, v);
      Check(gc.ArrestPay() && gc.arrest == null && c.gold < 1000, "grzywna zapłacona");
      gc.Caught(v, "próba kradzieży", 0, null, v);
      gc.ArrestTalk(); if (gc.arrest != null) gc.ArrestFight();
      Check(gc.arrest == null, "wykręcenie się albo walka kończy zatrzymanie");
      Console.WriteLine("  kradzież i areszt: OK (" + tries + " prób)");
    } catch (Exception e) { Check(false, "kradzież/areszt: " + e); }
    // 10. odmiana imion bogów: „Ołtarz Pansusa”, nie „Ołtarz Pansus”
    foreach (var g in db.gods.Values) Check(db.GodGen(g.id) != g.name || g.id == "none", "brak dopełniacza dla boga " + g.id);
    Console.WriteLine(fails == 0 ? "WSZYSTKIE TESTY OK" : ("BŁĘDY: " + fails));
    return fails;
  }
}
