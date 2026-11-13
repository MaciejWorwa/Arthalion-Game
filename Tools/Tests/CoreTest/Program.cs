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

  static int[] BfsSteps(Level lv, P2 from, int limit) {
    var m = lv.map; var dist = new int[m.w * m.h]; for (int i = 0; i < dist.Length; i++) dist[i] = -1;
    var q = new Queue<P2>(); dist[m.I(from.x, from.y)] = 0; q.Enqueue(from);
    while (q.Count > 0) { var p = q.Dequeue(); int dp = dist[m.I(p.x, p.y)]; if (dp >= limit) continue;
      foreach (var d in P2.Dirs8) { var n = new P2(p.x + d.x, p.y + d.y); if (!m.In(n) || dist[m.I(n.x, n.y)] >= 0 || !m.TileWalkable(n.x, n.y)) continue;
        var o = lv.ObjectAt(n.x, n.y); if (o != null && o.blocks && !(o.kind == "door" && !o.locked)) continue; dist[m.I(n.x, n.y)] = dp + 1; q.Enqueue(n); } }
    return dist;
  }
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
      if ((o.kind=="altar"||o.kind=="station"||o.kind=="bed"||(o.kind=="chest"&&o.data2=="owned")) && !(lv.jailX0>=0 && o.x>=lv.jailX0 && o.x<=lv.jailX1 && o.y>=lv.jailY0 && o.y<=lv.jailY1))
        { bool ok = Reachable(lv, start, new P2(o.x,o.y)); Check(ok, $"{id}: {o.kind} {o.name} ({o.x},{o.y}) nieosiągalny"); if (!ok) Dump(lv, new P2(o.x,o.y), 6); }
  }

  static void NarrativeChecks(GameDB db, MapGenerator gen) {
    Game NewGame() {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="wildmage", homeland="ligort", seed=3, startElement="air" });
      return game;
    }
    void Select(Game game, string node) {
      int index = game.dialogue?.options.FindIndex(o => o.next == node) ?? -1;
      if (index < 0) throw new InvalidOperationException("brak opcji " + node + " w " + game.dialogue?.def.id);
      game.ChooseOption(index);
    }
    void Talk(Game game, string id) => game.StartDialogue(game.level.actors.OfType<NpcActor>().Single(n => n.npcId == id));
    void OpenClue(Game game, string id) => game.Interact(game.level.objects.Single(o => o.script == "dialogue:dlg_" + id));

    try {
      foreach (var location in db.locations.Values.Where(l => l.storyObjects.Count > 0))
        foreach (var group in location.storyObjects.GroupBy(o => o.depth == -1 ? location.dungeon.levels : o.depth))
          for (int seed=3; seed<=13; seed+=5) {
            var lv = gen.Generate(location, group.Key, seed, false);
            foreach (var obj in group) {
              var clue = lv.objects.SingleOrDefault(o => o.script == "dialogue:" + obj.dialogue);
              Check(clue != null && Reachable(lv, lv.entries["start"], new P2(clue.x, clue.y)), $"ślad {obj.dialogue} osiągalny z wejścia, ziarno {seed}");
            }
          }

      var g = NewGame();
      g.EnterLocation("ankandil", "gate");
      g.AddItem("modrzenica_petals", 6);
      int gold = g.state.pc.gold;
      Talk(g, "beekeeper_pim"); Select(g, "q"); Select(g, "done");
      Check(g.state.quests["sq_honey"].stage == "report" && !g.state.quests["sq_honey"].done && g.state.pc.gold == gold, "Pim nie rozlicza płatków przed oddaniem");
      g.EndDialogue();
      g.LoadFromJson(g.SaveToJson());
      Talk(g, "beekeeper_pim"); Select(g, "done"); Select(g, "end");
      Check(g.state.quests["sq_honey"].done && g.CountItem("modrzenica_petals") == 0 && g.state.pc.gold == gold+60, "Pim oddaje zapłatę dopiero po przekazaniu płatków");

      g = NewGame();
      Talk(g, "soltys_przylesie"); Select(g, "torfun"); Select(g, "hint"); g.EndDialogue();
      g.EnterLocation("hebanowe_moczary", "edge");
      Talk(g, "bagniarz_olek"); Select(g, "route"); Select(g, "end");
      g.EnterLocation("przylesie", "gate");
      Talk(g, "soltys_przylesie"); Select(g, "bypass"); Select(g, "done"); Select(g, "end");
      Check(g.state.quests["sq_torfun"].done && g.Var("torfun_bypass") > 0, "suchy grzbiet kończy zadanie torfunów");
      var inn = g.level.actors.OfType<NpcActor>().First(n => n.role == "innkeeper");
      g.StartDialogue(inn); Select(g, "olek");
      Check(g.dialogue.text.Contains("od strony trzcin"), "karczmarz komentuje obejście");

      g = NewGame();
      g.StartQuest("sq_lisciopior");
      g.EnterLocation("bezkresna_puszcza","edge");
      OpenClue(g,"poacher_camp"); Select(g,"freed"); Select(g,"end");
      g.EnterLocation("zielona_gran","gate");
      Talk(g,"matron_aelira"); Select(g,"done"); Select(g,"end");
      Check(g.state.quests["sq_lisciopior"].done, "uwolnienie ptaków prowadzi do rozliczenia z Aelirą");

      g = NewGame();
      g.StartQuest("sq_zmijorosl");
      g.EnterLocation("smocze_lasy","edge");
      foreach (string trail in new[] { "creek", "ridge", "berries" }) {
        OpenClue(g, "granndil_"+trail);
        g.ChooseOption(0);
      }
      Check(g.state.quests["sq_zmijorosl"].stage == "report", "trzy obejścia zastępują walkę z żmijoroślami");

      g = NewGame();
      g.EnterLocation("grody_drimharow","gate");
      Talk(g,"skadra"); Select(g,"q"); Select(g,"end");
      var champion = g.level.actors.OfType<MonsterActor>().Single(m=>m.duelChampion);
      g.ApplyDamage(champion, 5000, "blunt", g.player);
      Check(!champion.dead && !g.IsHostileToPlayer(champion) && g.Var("duel_yielded") > 0, "Harek poddaje się także przy ciosie śmiertelnym");
      var duelSave = g.SaveToJson();
      g.LoadFromJson(duelSave);
      champion = g.level.actors.OfType<MonsterActor>().Single(m=>m.duelChampion);
      Check(!g.IsHostileToPlayer(champion), "kapitulacja przetrwała zapis");
      Talk(g,"skadra"); Select(g,"done"); Select(g,"end");
      Check(g.state.quests["sq_skadra"].done, "Skadra uznaje wynik pojedynku");
      g.LoadFromJson(duelSave);
      champion = g.level.actors.OfType<MonsterActor>().Single(m=>m.duelChampion);
      g.ApplyDamage(champion, 5000, "blunt", g.player);
      Talk(g,"skadra"); Select(g,"done"); Select(g,"end");
      Check(g.state.quests["sq_skadra"].failed, "atak po kapitulacji łamie umowę");

      g = NewGame();
      g.StartQuest("sq_vexra"); g.EnterLocation("kazalfell","gate");
      g.AddItem("wrzatnik_glands",3); g.AddItem("migotnik_bladder",3);
      Talk(g,"vexra"); Select(g,"test"); g.EndDialogue();
      Check(g.CountItem("wrzatnik_glands")==3 && g.CountItem("migotnik_bladder")==3, "rozmowę Vexry można przerwać bez utraty składników");
      Talk(g,"thorgar"); Select(g,"why"); Select(g,"start"); g.EndDialogue();
      Talk(g,"filipus"); Select(g,"council"); Select(g,"start"); g.EndDialogue();
      Talk(g,"vexra"); Select(g,"test");
      g.ChooseOption(g.dialogue.options.FindIndex(o=>o.act?.Contains("vexra_supervised")==true));
      Check(g.state.quests["sq_vexra"].done && g.CountItem("wrzatnik_glands")==0 && g.Var("vexra_supervised")>0, "próba nadzorowana rozlicza obie porcje składników");

      g = NewGame();
      g.StartQuest("sq_monastery"); g.EnterLocation("cienista_skala","gate");
      g.AddItem("piaskun_sand",3);
      Talk(g,"abbot_milczacy"); Select(g,"done");
      Check(g.state.quests["sq_monastery"].done && g.CountItem("piaskun_sand")==0, "kanały klasztoru uruchamiają się po oddaniu piasku");

      foreach (string ending in new[] {"keep", "dark"}) {
        g = NewGame();
        g.RunScript("flag:know_gates;stage:main:gates", null);
        g.AddItem("tigarus_key"); g.AddItem("wrota_seal");
        g.RunScript("flag:lich_lord_dead", null);
        g.EnterLocation("wrota_wymiarow","edge");
        for (int depth=1;depth<=3;depth++) g.ChangeDepth(depth,"stairs_up");
        g.Interact(g.level.objects.Single(o=>o.script=="dialogue:dlg_gates"));
        Select(g,ending); Select(g,"end");
        Check(g.state.quests["main"].done && g.Var("story_ending")== (ending=="keep" ? 2 : 3)
              && g.CountItem("tigarus_key")== (ending=="keep" ? 1 : 0), "finał "+ending+" rozlicza Klucz i zapisuje skutek");
      }

      foreach (string action in new[] { "take_tiara", "leave_tiara" }) {
        g = NewGame();
        g.StartQuest("sq_tiara");
        g.EnterLocation("las_ostatniej_piesni","edge");
        g.ChangeDepth(1,"stairs_up"); g.ChangeDepth(2,"stairs_up");
        var guardian = g.level.actors.OfType<MonsterActor>().Single(m=>m.def.id=="corrupted_drenir");
        g.ApplyDamage(guardian, 5000, "blunt", g.player);
        OpenClue(g,"arenda_tiara");
        g.ChooseOption(g.dialogue.options.FindIndex(o=>o.act?.StartsWith(action)==true));
        Check(g.CountItem("stone_tiara") == (action == "take_tiara" ? 1 : 0), "wybór losu tiary");
        OpenClue(g,"arenda_tiara");
        Check(g.dialogue.options.All(o=>o.act == null), "los tiary można rozstrzygnąć raz");
        g.EndDialogue();
        g.EnterLocation("walenhall","gate");
        Talk(g,"kasztelan_walenhall"); Select(g,"done"); Select(g,"end");
        Check(g.state.quests["sq_tiara"].done, "Hrodvar rozlicza decyzję o tiarze");
      }
      Console.WriteLine("  ścieżki dialogowe i ślady fabularne: sprawdzone");
    } catch (Exception e) { Check(false, "ścieżki dialogowe: " + e); }
  }

  static int Main(string[] args) {
    var db = LoadDB();
    Console.WriteLine("validate: " + db.Validate().Count);
    var gen = new MapGenerator(db);
    if (args.Contains("--narrative")) {
      NarrativeChecks(db, gen);
      return fails == 0 ? 0 : 1;
    }
    // 0. wnętrza osad przy wielu ziarnach (drzwi z różnych stron, przeniesione drzwi, ołtarz naprzeciw wejścia)
    { int n0 = fails, cnt = 0, stashes = 0, stashLocked = 0;
      foreach (var l in db.locations.Values.Where(x => x.type=="village"||x.type=="town"||x.type=="port"||x.type=="fort"||x.type=="city"||x.type=="capital"))
        for (int sd = 0; sd < (int.TryParse(Environment.GetEnvironmentVariable("INTERIOR_SEEDS"), out var ns) ? ns : 6); sd++) {
          Level lv; try { lv = gen.Generate(l, 0, 777 + sd * 1013, false); } catch (Exception e) { Check(false, $"gen {l.id} ziarno {sd}: {e.Message}"); continue; }
          cnt++;
          InteriorChecks(l.id + "#" + sd, lv, lv.entries.ContainsKey("start") ? lv.entries["start"] : new P2(1,1));
          stashes += lv.objects.Count(o => o.kind=="chest" && o.data2=="owned");
          stashLocked += lv.objects.Count(o => o.kind=="chest" && o.data2=="owned" && o.locked);
        }
      Console.WriteLine($"  wnętrza osad: {cnt} map, błędów {fails - n0}; cudzych schowków {stashes} (zamkniętych {stashLocked}), średnio {stashes / Math.Max(1, cnt)} na osadę");
      Check(stashes > cnt * 3 && stashLocked * 2 > stashes, "osady mają cudze schowki, w większości zamknięte");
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
      game.StartDialogue(bf); idx = game.dialogue.options.FindIndex(o=>o.act?.StartsWith("gold:-60") == true); game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="dragon", "etap dragon, jest " + game.state.quests["main"].stage);
      Check(game.Var("know_lair")==1, "know_lair");
      // leże smoka
      game.EnterLocation("wichrowe_grzbiety","edge");
      game.ChangeDepth(1,"stairs_up"); game.ChangeDepth(2,"stairs_up"); game.ChangeDepth(3,"stairs_up");
      Check(game.level.depth==3, "leże poziom 3, jest " + game.level.depth);
      var dragon = game.level.actors.OfType<MonsterActor>().FirstOrDefault(m=>m.def.id=="blue_dragon");
      Check(dragon != null, "brak smoka");
      var dragonSigil = game.level.objects.Single(o => o.script == "dialogue:dlg_dragon");
      game.player.x = dragonSigil.x; game.player.y = dragonSigil.y;
      game.InteractAt(new P2(dragonSigil.x, dragonSigil.y));
      Check(game.dialogue != null && !game.dialogue.options.Any(o => o.next == "speak"), "bez Oka Lanara smok nie słucha");
      game.EndDialogue();
      game.AddItem("lanar_eye"); game.Equip(game.state.pc.inventory.FindIndex(s => s.id == "lanar_eye"));
      Check(game.CountItem("lanar_eye") == 0 && game.CountOwned("lanar_eye") == 1 && game.state.pc.equip.TryGetValue("amulet", out var eyeWorn) && eyeWorn?.id == "lanar_eye", "Oko Lanara założone jako amulet");
      game.InteractAt(new P2(dragonSigil.x, dragonSigil.y));
      idx = game.dialogue?.options.FindIndex(o => o.next == "speak") ?? -1;
      Check(idx >= 0, "Oko Lanara noszone jako amulet pozwala przemówić do smoka");
      game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.CountItem("tigarus_key")==1, "klucz od smoka");
      Check(game.state.quests["main"].stage=="return_key", "etap return_key, jest " + game.state.quests["main"].stage);
      Check(dragon.dead, "smok odleciał");
      game.Interact(dragonSigil);
      Check(!game.dialogue.options.Any(o => o.next == "speak"), "opuszczone leże nie otwiera rozmowy ze smokiem");
      game.EndDialogue();
      Check(game.CountItem("tigarus_key")==1, "klucz smoka nie powiela się");
      game.EnterLocation("elonhall","gate"); ilse = game.level.actors.OfType<NpcActor>().First(n=>n.npcId=="magistra_ilse");
      game.StartDialogue(ilse); idx = game.dialogue.options.FindIndex(o=>o.text.Contains("Klucz Tigarusa")); game.ChooseOption(idx); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].stage=="gates", "etap gates");
      Check(game.EnterLocation("wrota_wymiarow","edge"), "wejście do Wrót");
      for (int depth=1; depth<=3; depth++) game.ChangeDepth(depth, "stairs_up");
      var gatesSigil = game.level.objects.Single(o => o.script == "dialogue:dlg_gates");
      game.Interact(gatesSigil);
      Check(!game.dialogue.options.Any(o => o.next == "seal" || o.next == "keep" || o.next == "dark"), "żywy Morvath blokuje finał");
      game.EndDialogue();
      var morvath = game.level.actors.OfType<MonsterActor>().Single(m => m.def.id=="lich_lord");
      game.ApplyDamage(morvath, 5000, "blunt", game.player);
      game.Interact(gatesSigil); game.ChooseOption(0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].done, "główny wątek ukończony");
      Check(game.Var("story_ending") == 1 && game.CountItem("tigarus_key") == 0, "zapieczętowanie Wrót zużywa Klucz raz");
      game.Interact(gatesSigil);
      Check(game.dialogue.options.All(o => o.next == "end"), "zakończenia można dokonać tylko raz");
      game.EndDialogue();
      Console.WriteLine("  główny wątek: OK, poziom " + game.state.pc.level + ", PD " + game.state.pc.xp);
    } catch (Exception e) { Check(false, "wątek główny: " + e); }
    NarrativeChecks(db, gen);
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
    // 13. fiolki, studnie, alkohol i warzenie
    try {
      var ga = new Game(db);
      ga.NewGame(new Game.NewGameOptions { name="Warzycha", race="gnome", profession="alchemist", homeland="ligort", seed=31 });
      var c = ga.state.pc;
      Check(ga.CountItem("empty_flask") >= 5, "alchemik zaczyna z pustymi fiolkami");
      ga.EnterLocation("kaldorn","edge");
      foreach (var a in ga.level.actors) if (a is MonsterActor) a.dead = true;
      // mikstura → pusta fiolka
      int v0 = ga.CountItem("empty_flask"), hp0 = ga.CountItem("healing_potion");
      ga.UseInventoryItem(c.inventory.FindIndex(x => x.id == "healing_potion"));
      Check(ga.CountItem("healing_potion") == hp0 - 1 && ga.CountItem("empty_flask") == v0 + 1, "po miksturze zostaje pusta fiolka");
      // rzucona – nie
      v0 = ga.CountItem("empty_flask");
      var foe = ga.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive"), ga.player.x + 3, ga.player.y, true);
      ga.ThrowItem("alchemical_fire", foe.Pos);
      Check(ga.CountItem("empty_flask") == v0, "rzucona fiolka pęka (bez pustej)");
      foe.dead = true;
      // warzenie wymaga fiolki, woda oddaje swoją
      var rec = db.recipes["healing_potion"];
      Check(ga.VialsNeeded(rec) == 1 && ga.VialsNeeded(db.recipes["healing_ointment"]) == 0, "mikstura potrzebuje fiolki, maść nie");
      ga.AddItem("milk_root", 3, false); ga.AddItem("bone_dust", 3, false); ga.AddItem("water", 3, false);
      int keepV = ga.CountItem("empty_flask"); ga.RemoveItem("empty_flask", keepV);
      Check(ga.MissingIngredients(rec).Any(m => m.Contains("fiolka")), "bez fiolki brakuje „Pusta fiolka”");
      Check(!ga.Craft("healing_potion"), "bez fiolki nie da się warzyć");
      Check(ga.Experiment(new List<string> { "milk_root", "bone_dust", "water" }).Contains("fiolk"), "eksperyment bez fiolki – odmowa");
      ga.AddItem("empty_flask", 1, false);
      c.skills["alchemy"] = 90;
      int p0 = ga.CountItem("healing_potion");
      bool brewed = ga.Craft("healing_potion");
      Check(brewed && ga.CountItem("healing_potion") == p0 + 1 && ga.CountItem("empty_flask") == 1, $"warzenie: fiolka zużyta, woda oddała swoją (fiolki {ga.CountItem("empty_flask")})");
      // studnia: picie z odnowieniem, nabieranie osobno
      MapObject well = null;
      foreach (var ln in new[] { "kaldorn", "przylesie", "marwen" }) { ga.EnterLocation(ln, "edge"); well = ga.level.objects.FirstOrDefault(o => o.kind == "well"); if (well != null) break; }
      Check(well != null, "jest studnia");
      if (well != null) {
        foreach (var a in ga.level.actors) if (a is MonsterActor) a.dead = true;
        var sp = ga.FreeSpotNear(new P2(well.x, well.y + 1)); ga.player.x = sp.x; ga.player.y = sp.y;
        c.fatigue = 50; ga.state.waits.Clear();
        Check(ga.WellDrinkBlocker() == null, "można się napić");
        ga.DrinkFromWell(well);
        Check(c.fatigue < 50 && ga.WellDrinkBlocker() != null, "po wypiciu – odnowienie");
        float f1 = c.fatigue; ga.DrinkFromWell(well); Check(c.fatigue == f1, "drugi łyk od razu nic nie daje");
        ga.RemoveItem("empty_flask", ga.CountItem("empty_flask"));
        Check(ga.WellFillBlocker(well) != null, "bez fiolki nie nabierzesz wody");
        ga.AddItem("empty_flask", 5, false); int w0 = ga.CountItem("water");
        ga.FillAtWell(well);
        Check(ga.CountItem("water") == w0 + Game.WellFillMax && ga.CountItem("empty_flask") == 5 - Game.WellFillMax, "nabrano wody do 3 fiolek");
        Check(ga.WellFillBlocker(well) != null, "studnia potrzebuje czasu");
        ga.Rest(Game.WellFillCooldown + 5, false);
        Check(ga.WellFillBlocker(well) == null && ga.WellDrinkBlocker() != null || ga.WellDrinkBlocker() == null, "po godzinie znów można nabrać wody");
        int wv = ga.CountItem("water"), ev = ga.CountItem("empty_flask");
        ga.UseInventoryItem(c.inventory.FindIndex(x => x.id == "water"));
        Check(ga.CountItem("water") == wv - 1 && ga.CountItem("empty_flask") == ev + 1, "po wypiciu wody zostaje fiolka");
      }
      // alkohol: rozgrzanie, upojenie, odwaga
      ga.AddItem("alcohol", 4, false);
      ga.AddStatus(ga.player, "fear", 5);
      ga.UseInventoryItem(c.inventory.FindIndex(x => x.id == "alcohol"));
      Check(ga.player.Has("drunk") && ga.player.Has("warmth") && !ga.player.Has("fear"), "alkohol: upojenie, rozgrzanie, bez strachu");
      Console.WriteLine("  fiolki, studnia, alkohol: OK");
    } catch (Exception e) { Check(false, "fiolki/studnia: " + e); }
    // 14. cudze schowki: zamek, świadkowie, kradzież, uzupełnienie
    try {
      var gt = new Game(db);
      gt.NewGame(new Game.NewGameOptions { name="Włamywacz", race="human", profession="smuggler", homeland="ligort", seed=41 });
      gt.EnterLocation("kaldorn","edge");
      foreach (var a in gt.level.actors) if (a is MonsterActor) a.dead = true;
      var c = gt.state.pc;
      var stashes = gt.level.objects.Where(o => gt.IsOwnedContainer(o)).ToList();
      Check(stashes.Count >= 5, "w Kaldornie są cudze schowki: " + stashes.Count);
      Check(stashes.Any(o => o.sprite == "wardrobe" || o.sprite == "dresser" || o.sprite == "trunk") && stashes.Any(o => o.sprite == "strongbox"), "różne schowki (szafy/komody/kufry i skrzynie kupieckie)");
      // E obok cudzej szafy bez skradania – nie kradnie
      var st = stashes.First(o => !o.locked && o.items.Count > 0 || o.locked);
      var spot = gt.FreeSpotNear(new P2(st.x, st.y + 1)); gt.player.x = spot.x; gt.player.y = spot.y;
      if (P2.Cheb(spot, new P2(st.x, st.y)) <= 1) {
        int itemsBefore = st.items.Count; bool wasOpen = st.open;
        if (gt.player.Has("stealth")) gt.ToggleStealth();
        foreach (var n in gt.level.actors.OfType<NpcActor>()) n.dead = true;   // nikt nie przeszkadza w teście E
        gt.InteractHere();
        Check(st.items.Count == itemsBefore && st.open == wasOpen, "E przy cudzym schowku (bez skradania) nic nie zabiera");
        foreach (var n in gt.level.actors.OfType<NpcActor>()) n.dead = false;
      }
      // świadek przy schowku – zatrzymanie, zawartość zostaje
      var witnessStash = stashes.FirstOrDefault(o => !o.locked && o.items.Count > 0) ?? stashes.First();
      witnessStash.locked = false; if (witnessStash.items.Count == 0) witnessStash.items.Add(new ItemStack("bread", 1));
      var ws = gt.FreeSpotNear(new P2(witnessStash.x, witnessStash.y + 1)); gt.player.x = ws.x; gt.player.y = ws.y;
      var wnpc = gt.level.actors.OfType<NpcActor>().First(n => n.role == "villager" || n.role == "merchant");
      var wsp = gt.FreeSpotNear(new P2(ws.x + 1, ws.y)); wnpc.x = wsp.x; wnpc.y = wsp.y;
      if (gt.player.Has("stealth")) gt.ToggleStealth();
      int cnt0 = witnessStash.items.Count;
      gt.Interact(witnessStash);
      Check(gt.arrest != null && witnessStash.items.Count == cnt0, "jawna kradzież przy świadku – zatrzymanie, nic nie zabrano");
      if (gt.arrest != null) { c.gold += 2000; gt.ArrestPay(); }
      // bez świadków: wytrych, łup, uzupełnienie po kilkunastu dniach
      foreach (var n in gt.level.actors.OfType<NpcActor>()) n.dead = true;
      var locked = stashes.First(o => o != witnessStash);
      locked.locked = true; locked.lockLevel = 0; if (locked.items.Count == 0) locked.items.Add(new ItemStack("gold", 10));
      var ls2 = gt.FreeSpotNear(new P2(locked.x, locked.y + 1)); gt.player.x = ls2.x; gt.player.y = ls2.y;
      c.attrs["zrecznosc"] = 10; c.skills["stealth"] = 80; gt.AddItem("lockpick", 10, false);
      Check(gt.LockpickChance(locked) >= 90, "szansa wytrycha: " + gt.LockpickChance(locked));
      int g0 = c.gold, tries = 0;
      while (locked.items.Count > 0 && tries++ < 10) gt.Interact(locked);
      Check(locked.items.Count == 0 && locked.open && !locked.locked && locked.regrowDay > gt.state.time.day, "schowek otwarty wytrychem i opróżniony");
      int regrow = locked.regrowDay;
      gt.state.time.day = regrow + 1;
      gt.EnterLocation("przylesie", "edge"); gt.EnterLocation("kaldorn", "edge");
      var again = gt.level.objects.First(o => o.id == locked.id);
      Check(!again.open && again.items.Count > 0, "po kilkunastu dniach schowek znów pełny");
      Console.WriteLine($"  cudze schowki: OK ({stashes.Count} w Kaldornie)");
    } catch (Exception e) { Check(false, "schowki: " + e); }
    // 15. strzał w zwarciu (amunicja, kara do celności), cios kolbą, dwa zestawy broni
    try {
      var gr = new Game(db);
      gr.NewGame(new Game.NewGameOptions { name="Łuczniczka", race="elf", profession="hunter", homeland="ligort", seed=51, gender="f" });
      var c = gr.state.pc;
      Check(gr.stats.RangedWeapon && c.altEquip.TryGetValue("weapon", out var alt0) && alt0 != null && alt0.id == "iron_dagger", "tropiciel: łuk w rękach, sztylet w drugim zestawie");
      gr.EnterLocation("przylesie","edge");
      foreach (var a in gr.level.actors) if (a is MonsterActor) a.dead = true;
      string foeId = db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && db.monsters[k].hp >= 30);
      var spot = gr.FreeSpotNear(gr.player.Pos);
      var foe = gr.SpawnMonster(foeId, gr.player.x + 1, gr.player.y, true);
      foe.x = gr.player.x + 1; foe.y = gr.player.y;
      if (gr.level.Blocked(foe.x, foe.y) || P2.Cheb(foe.Pos, gr.player.Pos) > 1) { var fs = gr.FreeSpotNear(new P2(gr.player.x + 1, gr.player.y)); foe.x = fs.x; foe.y = fs.y; }
      foe.hp = foe.maxHp = 9999; foe.aware = true;
      string ammo = gr.stats.WeaponStats.ammo;
      int a0 = gr.CountItem(ammo);
      Check(gr.CloseShotPenalty(gr.player) == 25 || P2.Cheb(foe.Pos, gr.player.Pos) > 1, "łuk z wrogiem obok: −25");
      int hitFar = gr.HitChance(foe, true);
      gr.TryMove(foe.x - gr.player.x, foe.y - gr.player.y);
      Check(gr.CountItem(ammo) == a0 - 1, $"strzał w zwarciu zużywa amunicję ({a0} → {gr.CountItem(ammo)})");
      // bez amunicji – cios łęczyskiem, nic nie ubywa
      gr.RemoveItem(ammo, gr.CountItem(ammo));
      int hpb = foe.hp;
      for (int i = 0; i < 6 && foe.hp == hpb; i++) gr.AttackDirection(foe.x - gr.player.x, foe.y - gr.player.y);
      Check(foe.hp < hpb && hpb - foe.hp <= 8, $"cios łęczyskiem – słaby ({hpb - foe.hp})");
      // zamiana zestawów
      gr.SwapWeaponSets();
      Check(gr.stats.Weapon?.id == "iron_dagger" && c.altEquip["weapon"].id == "hunting_bow" && c.weaponSet == 1, "T: sztylet w rękach, łuk na plecach");
      Check(!gr.stats.RangedWeapon, "sztylet – to walka wręcz");
      float w1 = gr.stats.CarryWeight();
      gr.SwapWeaponSets();
      Check(gr.stats.Weapon?.id == "hunting_bow" && c.weaponSet == 0 && Math.Abs(gr.stats.CarryWeight() - w1) < 0.01f, "z powrotem łuk; waga bez zmian");
      // zapis i odczyt drugiego zestawu
      var json = gr.SaveToJson();
      var g2 = new Game(db); g2.LoadFromJson(json);
      Check(g2.state.pc.altEquip.TryGetValue("weapon", out var a2) && a2 != null && a2.id == "iron_dagger", "drugi zestaw w zapisie");
      // areszt zabiera oba zestawy, depozyt oddaje je na miejsce
      foe.dead = true;
      gr.EnterLocation("kaldorn", "edge");
      foreach (var a in gr.level.actors) if (a is MonsterActor) a.dead = true;
      var v = gr.level.actors.OfType<NpcActor>().First(n => !n.dead && n.role == "villager");
      gr.Caught(v, "próba kradzieży", 0, null, v);
      gr.ArrestJail();
      var j = gr.state.jail;
      Check(j != null && j.depositEquip.ContainsKey("alt_weapon") && j.depositEquip.ContainsKey("weapon") && (c.altEquip.Count == 0 || c.altEquip.Values.All(x => x == null)), "areszt zabiera oba zestawy broni");
      if (j != null) {
        gr.Rest(j.releaseAt - gr.NowMinutes + 2, false);
        var dep = gr.level.objects.First(o => o.data2 == "deposit");
        var sp = gr.FreeSpotNear(new P2(dep.x, dep.y)); gr.player.x = sp.x; gr.player.y = sp.y;
        gr.ClaimDeposit(dep);
        Check(c.altEquip.TryGetValue("weapon", out var a3) && a3 != null && a3.id == "iron_dagger" && gr.stats.Weapon?.id == "hunting_bow", "depozyt oddaje zestawy na miejsce");
      }
      Console.WriteLine($"  strzał w zwarciu i zestawy broni: OK (szansa z bliska {hitFar}%)");
    } catch (Exception e) { Check(false, "strzał/zestawy: " + e); }
    // 16. bestiariusz, czas pracy w rzemiośle, trucizna i krwawienie
    try {
      var gb = new Game(db);
      gb.NewGame(new Game.NewGameOptions { name="Badaczka", race="human", profession="alchemist", homeland="ligort", seed=61, gender="f" });
      var c = gb.state.pc;
      foreach (var id in new[] { "wolf", "piaskun", "giant_spider", "bandit_leader", "deer" }) if (db.monsters.ContainsKey(id)) c.killsByType[id] = id == "wolf" ? 7 : id == "deer" ? 3 : 1;
      var byName = gb.BestiaryEntries(0, false, null);
      Check(byName.Count == c.killsByType.Count, "bestiariusz: tylko pokonane");
      for (int i = 1; i < byName.Count; i++) Check(string.Compare(byName[i - 1].name, byName[i].name, StringComparison.CurrentCultureIgnoreCase) <= 0 || byName[i-1].name.StartsWith("Ł") == false, "sortowanie po nazwie");
      var byLvl = gb.BestiaryEntries(1, true, null);
      for (int i = 1; i < byLvl.Count; i++) Check(byLvl[i - 1].level >= byLvl[i].level, "sortowanie po poziomie malejąco");
      var byKills = gb.BestiaryEntries(2, true, null);
      Check(byKills[0].id == "wolf", "najczęściej pokonany na górze");
      Check(gb.BestiaryEntries(0, false, "piask").Count == 1 && gb.BestiaryEntries(0, false, "zzz").Count == 0, "wyszukiwarka");
      foreach (var m in db.monsters.Values) Check(!string.IsNullOrEmpty(m.desc), "opis istoty " + m.id);
      Check(gb.MonsterHabitats("wolf").Count > 0 && gb.MonsterHabitats("piaskun").Count > 0, "miejsca występowania");
      foreach (var m in db.monsters.Values) {
        var hb = gb.MonsterHabitats(m.id).Select(h => h.Replace(" (nocą)", "").Replace(" (najgłębiej)", "").ToLowerInvariant()).ToList();
        Check(hb.Distinct().Count() == hb.Count, "miejsca występowania bez powtórzeń: " + m.id + " – " + string.Join(", ", hb));
      }
      // czas pracy: alchemia i gotowanie zajmują czas, przerwanie przez wroga – składniki zostają
      gb.EnterLocation("przylesie", "edge");
      foreach (var a in gb.level.actors) if (a is MonsterActor) a.dead = true;
      var rec = db.recipes["healing_potion"];
      Check(gb.CraftMinutes(rec) == rec.minutes && rec.minutes >= 30, "norma czasu mikstury: " + rec.minutes);
      Check(gb.CraftMinutes(db.recipes["szarzyca_tea"]) < gb.CraftMinutes(rec) && gb.CraftMinutes(db.recipes["f_chainmail"]) >= 240, "napar krótszy od mikstury, kolczuga – godziny");
      gb.AddItem("milk_root", 2, false); gb.AddItem("bone_dust", 2, false); gb.AddItem("water", 2, false); gb.AddItem("empty_flask", 2, false);
      int t0 = gb.NowMinutes;
      Check(gb.Craft("healing_potion"), "warzenie udane");
      int spent = gb.NowMinutes - t0;
      Check(spent >= rec.minutes - 1 && spent <= rec.minutes + 2, $"warzenie trwało {spent} min (norma {rec.minutes})");
      var foe = gb.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && db.monsters[k].hp > 20), gb.player.x + 3, gb.player.y, true);
      foe.aware = true; foe.hp = foe.maxHp = 9999;
      int mr = gb.CountItem("milk_root");
      Check(!gb.Craft("healing_potion") && gb.CountItem("milk_root") == mr, "przy wrogu nie warzysz, składniki zostają");
      foe.dead = true;
      // trucizna trwa długo i słabnie po naparze; krwawienie gwałtowniejsze
      var sd = db.Status("poison"); var bd = db.Status("bleed");
      Check(sd.dot == 1 && bd.dot == 2, "zatrucie 1/turę za stopień, krwawienie 2");
      Check(db.monsters["giant_spider"].onHit.Any(e => e.status == "poison" && e.duration >= 10), "jad pająka trwa co najmniej 10 tur");
      gb.AddStatus(gb.player, "poison", 12, 2);
      int hp0 = c.hp = gb.stats.MaxHp;
      for (int i = 0; i < 5; i++) gb.Wait();
      Check(gb.player.Has("poison") && c.hp < hp0, "po 5 turach zatrucie trwa dalej i rani");
      gb.AddItem("antidote", 1, false); gb.UseInventoryItem(c.inventory.FindIndex(x => x.id == "antidote"));
      Check(!gb.player.Has("poison"), "odtrutka usuwa zatrucie");
      Console.WriteLine($"  bestiariusz, czas pracy, trucizna: OK (mikstura {spent} min)");
    } catch (Exception e) { Check(false, "bestiariusz/czas/trucizna: " + e); }
    // 17. moc modlitw kapłana, wiara (ofiary raz na dobę, słabnięcie bez modlitwy, grzechy), egzorcyzm a żywi
    try {
      var gp = new Game(db);
      gp.NewGame(new Game.NewGameOptions { name="Brat Ignacy", race="human", profession="priest", homeland="ligort", god="pansus", seed=71 });
      var c = gp.state.pc;
      foreach (var id in new[] { "prayer_heal", "exorcism", "sanctify", "divine_light" }) Check(db.Ability(id).holy, "modlitwa " + id);
      Check(Math.Abs(c.faith - 50) < 0.01f && Math.Abs(gp.stats.FaithPowerBonus) < 0.001f, "kapłan zaczyna z wiarą 50 – bez wpływu na moc");
      float p50 = gp.stats.PrayerPower;
      Check(Math.Abs(p50 - (1 + (gp.stats.Attr("wola") - 5) * 0.07f + gp.stats.Skill("magic") * 0.004f + gp.stats.Mod("spell"))) < 0.001f, "moc modlitw jak baza zaklęć (bez pory roku)");
      c.faith = 100; Check(Math.Abs(gp.stats.PrayerPower - p50 - 0.25f) < 0.001f, "wiara 100: +25%");
      c.faith = 0; Check(Math.Abs(gp.stats.PrayerPower - p50 + 0.25f) < 0.001f, "wiara 0: −25%");
      c.faith = 100;
      gp.EnterLocation("kaldorn", "edge");
      foreach (var a in gp.level.actors) if (a is MonsterActor) a.dead = true;
      if (!c.abilities.Contains("exorcism")) c.abilities.Add("exorcism");
      // leczenie modlitwą rośnie z mocą
      c.hp = 1; c.energy = gp.stats.MaxEnergy; c.cooldowns.Clear();
      gp.UseAbility("prayer_heal", gp.player.Pos);
      int healed = c.hp - 1;
      Check(healed >= (int)(16 * gp.stats.PrayerPower) - 1 && healed > 16, $"Modlitwa o zdrowie z mocą ×{gp.stats.PrayerPower:F2} leczy {healed}");
      // egzorcyzm: żywy cel – połowa obrażeń, nieumarły – pełne (i podatność)
      var wolfId = "wolf"; var skelId = db.monsters.ContainsKey("skeleton") ? "skeleton" : db.monsters.Values.First(m => m.tags.Contains("undead")).id;
      Check(!Game.IsUnholy(new MonsterActor { def = db.monsters[wolfId] }) && Game.IsUnholy(new MonsterActor { def = db.monsters[skelId] }), "wilk żywy, szkielet nieumarły");
      int TotalHoly(string mid) {
        var sp = gp.FreeSpotNear(new P2(gp.player.x + 3, gp.player.y));
        var m = gp.SpawnMonster(mid, sp.x, sp.y, true); m.hp = m.maxHp = 100000; int sum = 0;
        for (int i = 0; i < 40; i++) { int before = m.hp; gp.ApplyDamage(m, 20, "holy", gp.player); sum += before - m.hp; }
        m.dead = true; return sum;
      }
      int wolfHoly = TotalHoly(wolfId), skelHoly = TotalHoly(skelId);
      Check(wolfHoly <= 40 * 10 + 1 && skelHoly > wolfHoly * 2, $"święte obrażenia: wilk {wolfHoly}, szkielet {skelHoly}");
      // woda święcona: żywym nie szkodzi wcale, nieumarłym – tak
      {
        Check(db.Ability("throw_holy").unholyOnly, "woda święcona: tylko nieumarli");
        int phx = gp.player.x, phy = gp.player.y;
        var sp1 = gp.FreeSpotNear(new P2(phx + 3, phy)); var wolf = gp.SpawnMonster(wolfId, sp1.x, sp1.y, true);
        var sp2 = gp.FreeSpotNear(new P2(sp1.x, sp1.y + 1)); var skel = gp.SpawnMonster(skelId, sp2.x, sp2.y, true);
        wolf.hp = wolf.maxHp = 500; skel.hp = skel.maxHp = 500;
        if (P2.Cheb(wolf.Pos, skel.Pos) <= 1 && P2.Cheb(gp.player.Pos, wolf.Pos) >= 2 && Fov.LineOfSight(gp.level, gp.player.Pos, wolf.Pos)) {
          int php = c.hp; gp.AddItem("holy_water");
          bool thrown = gp.ThrowItem("holy_water", wolf.Pos);
          Check(thrown, "rzut wodą święconą");
          Check(wolf.hp == 500, "woda święcona nie rani wilka (" + (500 - wolf.hp) + ")");
          Check(skel.hp < 500, "woda święcona rani szkieleta (" + (500 - skel.hp) + ")");
        } else Console.WriteLine("  (pominięto rzut wodą święconą – brak miejsca)");
        wolf.dead = true; skel.dead = true;
      }
      // ofiary raz na dobę, bonus maks. +5
      Check(Math.Abs(gp.PrayerFaithGain(0) - 3) < 0.01f && Math.Abs(gp.PrayerFaithGain(50) - 8) < 0.01f && Math.Abs(gp.PrayerFaithGain(500) - 8) < 0.01f, "wiara z modlitwy: +3, ofiara do +5");
      var altar = gp.level.objects.FirstOrDefault(o => o.kind == "altar" && o.data == "pansus") ?? gp.level.objects.FirstOrDefault(o => o.kind == "altar");
      if (altar != null && altar.data == "pansus") {
        c.faith = 60; c.gold = 1000; gp.SetVar("prayed_day", 0);
        gp.PrayAt(altar, 50); float f1 = c.faith;
        gp.PrayAt(altar, 150); gp.PrayAt(altar, 150);
        Check(Math.Abs(f1 - 68) < 0.01f && Math.Abs(c.faith - f1) < 0.01f && c.gold == 950, $"druga modlitwa tego dnia nic nie daje (wiara {c.faith}, talory {c.gold})");
      } else Console.WriteLine("  (brak ołtarza Pansusa w Kaldornie – pomijam test ofiar)");
      // słabnięcie wiary bez modlitwy (tylko powyżej 50)
      c.faith = 70; gp.SetVar("prayed_day", gp.state.time.day + 1);
      var newDay = typeof(Game).GetMethod("OnNewDay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
      void PassDays(int n) { for (int d = 0; d < n; d++) { gp.state.time.day++; newDay.Invoke(gp, null); } }
      PassDays(4);
      Check(Math.Abs(c.faith - 70) < 0.01f, "przez 4 dni bez modlitwy wiara trzyma się: " + c.faith);
      PassDays(5);
      Check(c.faith < 70 && c.faith >= 64, $"potem słabnie o 1 dziennie: {c.faith}");
      c.faith = 45; PassDays(10);
      Check(Math.Abs(c.faith - 45) < 0.01f, "poniżej 50 wiara nie słabnie");
      Console.WriteLine($"  moc modlitw i wiara: OK (leczenie {healed}, wilk {wolfHoly} / szkielet {skelHoly})");
    } catch (Exception e) { Check(false, "modlitwy/wiara: " + e); }
    // 18. odpoczynek: pułapki nie przeszkadzają, liczy się droga do wroga, a nie odległość przez ściany
    try {
      var gz = new Game(db);
      gz.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="mercenary", homeland="ligort", seed=81 });
      string cryptLoc = db.locations.Values.First(l => l.dungeon != null && l.dungeon.theme == "crypt").id;
      gz.EnterLocation(cryptLoc, "edge"); gz.ChangeDepth(1, "stairs_up");
      var lv = gz.level;
      foreach (var a in lv.actors) if (a != gz.player) a.dead = true;
      lv.actors.RemoveAll(a => a.dead);
      int traps = 0, trapOk = 0;
      foreach (var tr in lv.objects.Where(o => o.kind == "trap").ToList())
        foreach (var d in P2.Dirs8) { var q = new P2(tr.x + d.x, tr.y + d.y); if (lv.Blocked(q.x, q.y)) continue; gz.player.x = q.x; gz.player.y = q.y; gz.UpdateVisibility(); traps++; if (gz.CanRest(out _)) trapOk++; }
      Check(traps > 0 && trapOk == traps, $"odpoczynek obok pułapki ({trapOk}/{traps})");
      string foeId = db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && !db.monsters[k].tags.Contains("static"));
      // szukamy miejsca: wróg za ścianą (blisko w linii prostej, daleko drogą) i wróg tuż za rogiem (niewidoczny, blisko drogą)
      bool wallDone = false, cornerDone = false;
      for (int py = 1; py < lv.map.h - 1 && !(wallDone && cornerDone); py += 2)
        for (int px = 1; px < lv.map.w - 1 && !(wallDone && cornerDone); px += 2) {
          if (lv.Blocked(px, py) || lv.ObjectAt(px, py) != null) continue;
          gz.player.x = px; gz.player.y = py; gz.UpdateVisibility();
          var steps = BfsSteps(lv, gz.player.Pos, 40);
          for (int dy = -5; dy <= 5 && !(wallDone && cornerDone); dy++) for (int dx = -5; dx <= 5; dx++) {
            var q = new P2(px + dx, py + dy);
            if (!lv.map.In(q) || lv.Blocked(q.x, q.y) || lv.ObjectAt(q.x, q.y) != null || lv.ActorAt(q.x, q.y) != null || lv.map.visible[lv.map.I(q.x, q.y)]) continue;
            int st = steps[lv.map.I(q.x, q.y)];
            if (!wallDone && (st < 0 || st > Game.RestHuntSteps)) {
              var m = gz.SpawnMonster(foeId, q.x, q.y, true); m.aware = false;
              Check(gz.CanRest(out var w1), "nieświadomy wróg za ścianą (" + P2.Cheb(q, gz.player.Pos) + " pól, droga " + st + ") nie blokuje: " + w1);
              m.aware = true;
              Check(gz.CanRest(out var w2), "nawet świadomy, gdy nie ma do ciebie drogi w " + Game.RestHuntSteps + " krokach: " + w2);
              m.dead = true; lv.actors.Remove(m); wallDone = true;
            } else if (!cornerDone && st >= 2 && st <= Game.RestLurkSteps) {
              var m = gz.SpawnMonster(foeId, q.x, q.y, true); m.aware = false;
              Check(!gz.CanRest(out var w3) && w3.Contains("czai"), "niewidoczny wróg " + st + " kroki stąd blokuje: " + w3);
              m.dead = true; lv.actors.Remove(m); cornerDone = true;
            }
          }
        }
      Check(wallDone && cornerDone, $"znaleziono układy do testu odpoczynku (za ścianą {wallDone}, za rogiem {cornerDone})");
      // nieruchoma żmijorośl: widoczna, ale poza zasięgiem – można odpocząć i odpoczynek trwa; tuż obok – nie
      var plantDef = db.monsters.Values.FirstOrDefault(m => m.tags.Contains("static"));
      if (plantDef != null) {
        int reach = Math.Max(1, plantDef.ranged);
        bool placed = false;
        for (int py = 1; py < lv.map.h - 1 && !placed; py++)
          for (int px = 1; px < lv.map.w - 1 && !placed; px++) {
            var q = new P2(px + reach + 2, py);
            if (lv.Blocked(px, py) || !lv.map.In(q) || lv.Blocked(q.x, q.y) || lv.ObjectAt(px, py) != null || lv.ObjectAt(q.x, q.y) != null) continue;
            gz.player.x = px; gz.player.y = py; gz.UpdateVisibility();
            if (!lv.map.visible[lv.map.I(q.x, q.y)]) continue;
            var plant = gz.SpawnMonster(plantDef.id, q.x, q.y, true);
            Check(gz.CanRest(out var w4), "nieruchoma " + plantDef.name + " poza zasięgiem nie blokuje: " + w4);
            int t0 = gz.NowMinutes; gz.Rest(60, false);
            Check(gz.NowMinutes - t0 >= 59, "odpoczynek przy widocznej, nieruchomej istocie trwa (" + (gz.NowMinutes - t0) + " min)");
            plant.x = px + 1; plant.y = py; gz.UpdateVisibility();
            Check(!gz.CanRest(out _), "nieruchoma istota tuż obok blokuje odpoczynek");
            plant.dead = true; lv.actors.Remove(plant); placed = true;
          }
        Check(placed, "test nieruchomej istoty");
      }
      Check(U.Plural(1, "krok", "kroki", "kroków") == "krok" && U.Plural(3, "krok", "kroki", "kroków") == "kroki" && U.Plural(12, "krok", "kroki", "kroków") == "kroków" && U.Plural(22, "krok", "kroki", "kroków") == "kroki", "odmiana: krok/kroki/kroków");
      Console.WriteLine("  odpoczynek: OK (" + traps + " miejsc przy pułapkach)");
    } catch (Exception e) { Check(false, "odpoczynek: " + e); }
    // 19. broń i pancerze: wytrzymałość (bez niej nie ma ulepszeń, run ani naprawy) – wyjątki tylko celowe
    try {
      var noWear = new HashSet<string> { "lanar_staff", "golden_willow_staff", "lanar_robe", "stone_tiara" };
      var missing = db.items.Values.Where(d => (d.type == "weapon" || ((d.type == "armor" || d.type == "shield") && d.armor != null && (d.armor.armor > 0 || d.armor.block > 0)))
                                             && d.durability <= 0 && !noWear.Contains(d.id)).Select(d => d.id).ToList();
      Check(missing.Count == 0, "broń/pancerz bez wytrzymałości: " + string.Join(", ", missing));
      var gw = new Game(db);
      gw.NewGame(new Game.NewGameOptions { name="Erwin", race="human", profession="blacksmith", homeland="ligort", seed=19 });
      foreach (var el in new[] { "fire", "ice", "water", "earth", "air" }) {
        var rsw = new ItemStack { id = "rowny_sword_" + el, count = 1 };
        Check(Gear.MaxDur(db, rsw) > 0 && Gear.RuneSlots(db, rsw) == 1, "Miecz Równego (" + el + "): wytrzymałość i gniazdo runy");
        var up = gw.PlanUpgrade(rsw, true);
        Check(up.why == null || !up.why.Contains("nie da się"), "Miecz Równego (" + el + ") da się ulepszyć: " + up.why);
      }
      // preparaty rzucane: każdy ma własny rzut (nazwa w komunikacie walki = nazwa przedmiotu), kwasy rosną z ceną
      foreach (var d in db.items.Values.Where(x => x.use != null && !string.IsNullOrEmpty(x.use.throwAbility))) {
        var ab = db.Ability(d.use.throwAbility);
        Check(ab != null && ab.kind == "throw", "rzut dla " + d.id);
        if (ab != null && ab.name.StartsWith("Rzut: ")) Check(string.Equals(ab.name.Substring(6), d.name, StringComparison.OrdinalIgnoreCase), "rzut " + ab.id + " („" + ab.name + "”) to nie " + d.name);
      }
      float Avg(string id) { var a = db.Ability(db.Item(id).use.throwAbility); return (a.damage.min + a.damage.max) / 2f * (2 * a.radius + 1); }
      Check(Avg("rust_ointment") < Avg("corroding_paste") && Avg("corroding_paste") < Avg("acid_all") && Avg("acid_all") < Avg("dragon_acid"), "kwasy: Maść z Rdzawnika < Pasta Korodująca < Kwas Wszechtrawiący < Smoczy Kwas");
      Console.WriteLine("  wytrzymałość broni i pancerzy, preparaty rzucane: OK");
    } catch (Exception e) { Check(false, "wytrzymałość: " + e); }
    // 20. wejścia do podziemi: osiągalne i na otwartym terenie (Krypty Uśpionych w Elonhall chowały się pod okapem domu)
    { int n0 = fails, cnt = 0;
      foreach (var l in db.locations.Values.Where(x => x.dungeon != null))
        for (int sd = 0; sd < 8; sd++) {
          var lv = gen.Generate(l, 0, (1000L + sd * 7777) * 7919 + Rng.Hash(l.id) * 31, false); cnt++;
          var st = lv.objects.FirstOrDefault(o => o.kind == "stairs_down");
          if (st == null) { Check(false, $"{l.id}#{sd}: brak wejścia do podziemi"); continue; }
          var start = lv.entries.ContainsKey("start") ? lv.entries["start"] : lv.entries["edge"];
          Check(Reachable(lv, start, new P2(st.x, st.y)), $"{l.id}#{sd}: wejście do podziemi ({st.x},{st.y}) nieosiągalne");
          int gap = lv.roofs.Count == 0 ? 99 : lv.roofs.Min(r => r.Dist(st.x, st.y));
          Check(gap >= MapGenerator.EntranceRoofGap, $"{l.id}#{sd}: wejście do podziemi ({st.x},{st.y}) tuż przy budynku (odstęp {gap})");
          var lab = lv.labels.FirstOrDefault(x => x.kind == "dungeon");
          Check(lab != null && lab.text == l.dungeon.name && Math.Abs(lab.x - st.x) <= 1 && Math.Abs(lab.y - st.y) <= 1, $"{l.id}#{sd}: podpis wejścia nie przy wejściu");
        }
      Console.WriteLine($"  wejścia do podziemi: {cnt} map, błędów {fails - n0}"); }
    // 21. wygląd: składanie warstw jak w artgen, płeć mieszkańców zgodna z imieniem i wyglądem, opcje z kreatora
    try {
      string fx = null;
      for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null && fx == null; d = d.Parent) { var c0 = Path.Combine(d.FullName, "Tools", "Tests", "CoreTest", "looks_fixture.json"); if (File.Exists(c0)) fx = c0; }
      Check(fx != null, "brak looks_fixture.json");
      if (fx != null) {
        using var jd = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fx));
        var layers = new Dictionary<string, Looks.Layer>();
        foreach (var lp in jd.RootElement.GetProperty("layers").EnumerateObject())
          layers[lp.Name] = new Looks.Layer { w = lp.Value.GetProperty("w").GetInt32(), h = lp.Value.GetProperty("h").GetInt32(), px = Convert.FromBase64String(lp.Value.GetProperty("px").GetString()) };
        int okCases = 0, nCases = 0;
        foreach (var cs in jd.RootElement.GetProperty("cases").EnumerateArray()) {
          var lj = cs.GetProperty("look"); nCases++;
          var lk = new Look { race = lj.GetProperty("race").GetString(), body = lj.GetProperty("body").GetString(), skin = lj.GetProperty("skin").GetInt32(), hair = lj.GetProperty("hair").GetInt32(),
            hairStyle = lj.GetProperty("style").GetString(), beard = lj.GetProperty("beard").GetString(), eyes = lj.GetProperty("eyes").GetString(), mark = lj.GetProperty("mark").GetString(), hideHair = lj.GetProperty("hide").GetBoolean() };
          var res = Looks.Build(lk, db.races[lk.race], n => layers.TryGetValue(n, out var l) ? l : null);
          var exp = Convert.FromBase64String(cs.GetProperty("expected").GetString());
          bool same = res != null && res.px.Length == exp.Length && res.px.SequenceEqual(exp);
          if (same) okCases++; else Check(false, "złożony wygląd różni się od artgen: " + lk.body + " (" + lk.hairStyle + ", " + lk.beard + ")");
        }
        Check(okCases == nCases && nCases > 0, $"wygląd z warstw zgodny z artgen ({okCases}/{nCases})");
      }
      // gracz: domyślny wygląd jak dawne gotowe obrazki, opcje z kreatora trafiają do postaci, kobieta bez zarostu
      var dl = Looks.ForCharacter("dwarf", "mercenary", "m", 0, 0, null, null, null, null);
      Check(dl.hairStyle == "short" && dl.beard == "full" && dl.eyes == "brown" && dl.mark == "none", "domyślny wygląd krasnoluda");
      Check(Looks.ForCharacter("dwarf", "mercenary", "f", 0, 0, null, "full", null, null).beard == "none" && Looks.ForCharacter("dwarf", "mercenary", "f", 0, 0, null, null, null, null).hairStyle == "braids", "krasnoludka: warkocze, bez brody");
      var gl = new Game(db);
      gl.NewGame(new Game.NewGameOptions { name="Wanda", race="human", profession="hunter", homeland="ligort", gender="f", seed=21, hairStyle="bun", beard="full", eyes="green", mark="freckles" });
      var pl = Looks.ForPlayer(gl.state.pc);
      Check(pl.hairStyle == "bun" && pl.beard == "none" && pl.eyes == "green" && pl.mark == "freckles" && pl.body == "pc_human_hunter_f", "wygląd z kreatora: " + pl.Key);
      // mieszkańcy: płeć zgodna z imieniem, wyglądem i tytułem; kobiety bez zarostu; ten sam wygląd przy każdej wizycie
      int npcs = 0, fem = 0, badName = 0, badLook = 0;
      var looks1 = new Dictionary<string, string>();
      foreach (var loc in new[] { "kaldorn", "elonhall", "durvan", "przylesie", "marwen" }) {
        if (!db.locations.ContainsKey(loc)) continue;
        gl.EnterLocation(loc, "edge");
        foreach (var n in gl.level.actors.OfType<NpcActor>()) {
          npcs++; if (n.gender == "f") fem++;
          var rd = db.races[n.race];
          var lk = Looks.ForNpc(n.npcId, n.name, n.race, n.role, n.gender, rd);
          if (lk.gender != n.gender || (n.gender == "f" && lk.beard != "none") || !lk.body.EndsWith("_" + n.gender)) badLook++;
          if (n.def == null) {
            string first = n.name.Split(' ')[0];
            var list = n.gender == "f" ? rd.femaleNames : rd.maleNames;
            if (list.Count > 0 && !list.Contains(first)) { badName++; Console.WriteLine("    imię niezgodne z płcią: " + n.name + " (" + n.gender + ", " + n.race + ", " + n.role + ")"); }
            if (n.gender == "f" && !(NpcActor.RoleName(n.role, "f").EndsWith("a") || NpcActor.RoleName(n.role, "f").EndsWith("i")) && n.role != "captain") { badName++; Console.WriteLine("    tytuł: " + n.role + " → " + NpcActor.RoleName(n.role, "f")); }
          } else Check(n.gender == (n.def.gender == "f" ? "f" : "m"), "płeć postaci nazwanej " + n.npcId);
          looks1[loc + "|" + n.name + "|" + n.role] = lk.Key;
        }
        gl.SaveLevelState();
      }
      Check(npcs > 20 && fem > 3 && fem < npcs, $"mieszkańcy obu płci ({fem} kobiet z {npcs})");
      Check(badName == 0, $"imię lub tytuł niezgodne z płcią: {badName}");
      Check(badLook == 0, $"wygląd niezgodny z płcią: {badLook}");
      // powrót (stan z zapisu) – te same osoby wyglądają tak samo
      int same2 = 0, tot2 = 0;
      foreach (var loc in new[] { "kaldorn", "elonhall" }) {
        gl.EnterLocation(loc, "edge");
        foreach (var n in gl.level.actors.OfType<NpcActor>()) { var k = loc + "|" + n.name + "|" + n.role; if (!looks1.TryGetValue(k, out var lk0)) continue; tot2++; if (Looks.ForNpc(n.npcId, n.name, n.race, n.role, n.gender, db.races[n.race]).Key == lk0) same2++; }
      }
      Check(tot2 > 5 && same2 == tot2, $"wygląd mieszkańców po powrocie ({same2}/{tot2})");
      // dawny zapis bez płci: płeć z imienia
      var hr = db.races["human"];
      Check(Looks.GenderFromName(hr, hr.femaleNames[0]) == "f" && Looks.GenderFromName(hr, hr.maleNames[0] + " " + (hr.surnames.Count > 0 ? hr.surnames[0] : "")) == "m", "płeć z imienia (dawne zapisy)");
      var ilse = db.npcs.ContainsKey("magistra_ilse") ? db.npcs["magistra_ilse"] : null;
      if (ilse != null) Check(Looks.ForNpc(ilse.id, ilse.name, ilse.race, ilse.role, ilse.gender, db.races[ilse.race]).body.EndsWith("_f"), "Magistra Ilse wygląda jak kobieta");
      Console.WriteLine($"  wygląd postaci: OK ({npcs} mieszkańców, {fem} kobiet)");
    } catch (Exception e) { Check(false, "wygląd: " + e); }
    // 22. ołtarze Kainera: modlitwa, ofiara krwi, Piętno i dary; Woń grobu, Dług, pokuta, Znamię kapłana, kwestia przy Wrotach
    try {
      var gk = new Game(db);
      gk.OnPlayerDied += () => { };
      gk.NewGame(new Game.NewGameOptions { name="Brat Wit", race="human", profession="priest", homeland="ligort", god="pansus", seed=22 });
      var c = gk.state.pc;
      string el = db.God("pansus").element;
      Check(c.licences.Contains(el) && Math.Abs(c.faith - 50) < 0.01f, "kapłan zaczyna ze Znamieniem i wiarą 50");
      gk.EnterLocation("przylesie", "edge");
      foreach (var a in gk.level.actors) if (a is MonsterActor) a.dead = true;
      MapObject Altar() { var p0 = gk.FreeSpotNear(new P2(gk.player.x + 2, gk.player.y)); var o = gk.level.AddObject("altar", p0.x, p0.y, "altar_kainer", true, false); o.data = "kainer"; o.name = "Ołtarz Kainera"; return o; }
      // modlitwa
      var a1 = Altar();
      gk.KainerPray(a1);
      Check(Math.Abs(c.faith - 40) < 0.01f && gk.player.Has("grave_chill") && gk.player.Has("grave_scent") && gk.KainerDebt == 1 && a1.open, $"modlitwa do Kainera (wiara {c.faith}, Dług {gk.KainerDebt})");
      Check(gk.KainerRiteBlocker(a1, "blood") != null, "ołtarz przyjmuje jeden dar");
      gk.AddStatus(gk.player, "fear", 5);
      Check(!gk.player.Has("fear"), "Chłód grobu: strach nie działa");
      // ofiara krwi
      var a2 = Altar();
      int hp0 = c.hp, cost = gk.BloodCost();
      gk.KainerBlood(a2);
      Check(c.hp <= hp0 - cost + 2 && gk.player.Has("kainer_grace") && gk.KainerDebt == 3 && Math.Abs(c.faith - 20) < 0.01f, $"ofiara krwi (−{hp0 - c.hp} PZ, wiara {c.faith}, Dług {gk.KainerDebt})");
      var cult = gk.SpawnMonster("kainer_cultist", gk.player.x + 4, gk.player.y, true);
      Check(cult != null && !gk.IsHostileToPlayer(cult), "Łaska Kainera: kultysta nie atakuje pierwszy");
      gk.Wake(cult, gk.player);
      Check(gk.IsHostileToPlayer(cult), "sprowokowany kultysta znów wrogi");
      cult.dead = true;
      var wolf = gk.SpawnMonster("wolf", gk.player.x + 3, gk.player.y, true);
      c.hp = 5;
      gk.ApplyDamage(gk.player, 500, "cut", wolf);
      Check(!gk.player.dead && c.hp == 1 && gk.Var("kainer_ward") == 0, "Łaska Kainera: śmiertelny cios zostawia 1 PZ (raz)");
      wolf.dead = true; c.hp = gk.stats.MaxHp;
      // Piętno: dar, utrata Znamienia przy wierze 0, limit dwóch Piętn
      var a3 = Altar();
      gk.KainerMark(a3, "drain");
      Check(c.kainerMarks == 1 && c.abilities.Contains("kainer_drain") && c.faith <= 0.01f, $"Piętno i dar Wyssania życia (Piętno {c.kainerMarks}, wiara {c.faith})");
      Check(!c.licences.Contains(el) && gk.Var("mark_lost") == 1, "kapłan przy wierze 0 traci Znamię");
      var a4 = Altar();
      gk.KainerMark(a4, "breath");
      gk.stats.Recalc();
      Check(c.kainerMarks == 2 && c.kainerGifts.Contains("breath") && gk.stats.Mod("resist_poison") >= 0.49f, "dar Nieumarły oddech (odporność na truciznę)");
      var a5 = Altar();
      Check(gk.KainerRiteBlocker(a5, "mark") != null, "trzecie Piętno ołtarz odmawia");
      // zniszczenie ołtarza, przy którym się modliłeś, zmniejsza Dług
      int dBefore = gk.KainerDebt;
      gk.DesecrateKainerAltar(a1);
      Check(gk.KainerDebt == dBefore - 1, "zniszczenie ołtarza, przy którym się modliłeś: Dług −1");
      // Woń grobu: strażnik widzi – herezja +10, raz na osadę; kapłan odmawia; woda święcona zmywa
      gk.EnterLocation("kaldorn", "edge");
      gk.AddStatus(gk.player, "grave_scent", Game.GraveScentTurns);
      var guard = gk.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "guard" && !n.hostile);
      Check(guard != null, "strażnik w Kaldorn");
      if (guard != null) {
        var gp = gk.FreeSpotNear(new P2(guard.x + 1, guard.y));
        gk.player.x = gp.x; gk.player.y = gp.y; gk.UpdateVisibility();
        float h0 = c.heresy;
        gk.Wait(); gk.Wait();
        Check(Math.Abs(c.heresy - h0 - Game.ScentHeresy) < 0.5f, $"Woń grobu: strażnik podnosi herezję ({h0} → {c.heresy})");
      }
      var priestN = gk.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "priest");
      if (priestN != null) Check(gk.ScentRefused(priestN), "kapłan odmawia, gdy czuć Woń grobu");
      gk.AddItem("holy_water", 1);
      int hw0 = gk.CountItem("holy_water");
      gk.UseInventoryItem(c.inventory.FindIndex(s0 => s0.id == "holy_water"));
      Check(!gk.player.Has("grave_scent") && gk.CountItem("holy_water") == hw0 - 1, "woda święcona zmywa Woń grobu (zużywa jedną fiolkę)");
      // pokuta w świątyni Pansusa: wiara do 50, Dług −2, Znamię wraca
      var temple = gk.level.objects.FirstOrDefault(o => o.kind == "altar" && o.data == "pansus");
      Check(temple != null, "ołtarz Pansusa w Kaldorn");
      if (temple != null) {
        foreach (var a in gk.level.actors) if (a is MonsterActor) a.dead = true;
        c.gold = 10000; int dPen = gk.KainerDebt;
        gk.Penance(temple);
        Check(c.faith >= 49.9f && gk.KainerDebt == Math.Max(0, dPen - 2) && c.licences.Contains(el) && gk.Var("mark_lost") == 0, $"pokuta (wiara {c.faith}, Dług {dPen} → {gk.KainerDebt}, Znamię {c.licences.Contains(el)})");
      }
      // Wrota: przy Długu 3+ Kainer zwraca się do ciebie inaczej
      gk.SetVar("kainer_debt", 3); gk.AddItem("tigarus_key");
      gk.RunScript("stage:main:gates;flag:lich_lord_dead", null);
      gk.StartScriptDialogue("dlg_gates");
      int di = gk.dialogue.options.FindIndex(o => o.next == "dark");
      gk.ChooseOption(di);
      Check(gk.dialogue != null && gk.dialogue.text.Contains("Znam cię"), "kwestia Kainera przy Wrotach przy wysokim Długu");
      gk.EndDialogue();
      // Ostatnia Podróż: cienie szybsze o 5% za punkt Długu; z darem „Cień Kainera” stoją przez pierwsze tury
      c.kainerGifts.Add("shadow");
      gk.BeginLastJourney();
      var shades = gk.level.actors.OfType<MonsterActor>().Where(m => m.def.id == "shade_of_kainer").ToList();
      Check(shades.Count > 0 && gk.ActorSpeed(shades[0]) == (int)Math.Round(shades[0].def.speed * (1 + 3 * Game.KainerDebtShadeSpeed)), "cienie szybsze przy Długu");
      var pos0 = shades.Select(m => m.Pos).ToList();
      for (int i = 0; i < 10; i++) gk.Wait();
      Check(shades.Select(m => m.Pos).SequenceEqual(pos0), "Cień Kainera: cienie stoją przez pierwsze tury");
      Console.WriteLine("  ołtarze Kainera: OK");
    } catch (Exception e) { Check(false, "ołtarze Kainera: " + e); }
    // 10. odmiana imion bogów: „Ołtarz Pansusa”, nie „Ołtarz Pansus”
    foreach (var g in db.gods.Values) Check(db.GodGen(g.id) != g.name || g.id == "none", "brak dopełniacza dla boga " + g.id);
    Console.WriteLine(fails == 0 ? "WSZYSTKIE TESTY OK" : ("BŁĘDY: " + fails));
    return fails;
  }
}
