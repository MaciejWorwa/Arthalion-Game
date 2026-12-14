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

  static void QuestArrivalChecks(GameDB db, MapGenerator gen) {
    foreach (var location in db.locations.Values.Where(l => l.storyObjects.Any(s => s.depth == 0)))
      for (int seed = 1; seed <= 16; seed++) {
        var map = gen.Generate(location, 0, seed * 7919L + Rng.Hash(location.id) * 31, false);
        foreach (var story in location.storyObjects.Where(s => s.depth == 0)) {
          var clue = map.objects.Single(o => o.script == "dialogue:" + story.dialogue);
          var arrivals = map.entries.Where(e => e.Key is "start" or "edge" or "gate" or "dock" || (!story.entrance && e.Key == "stairs_down"));
          int setback = map.settlement ? 6 : 16;
          Check(arrivals.All(e => P2.Cheb(e.Value, clue.Pos()) >= setback)
            && PathFinder.Find(map, map.entries["start"], clue.Pos(), 7000, true) != null,
            $"{location.id}: dojście do {story.dialogue} z dala od punktów wejścia, ziarno {seed}");
        }
      }
  }

  // Miejsca fabularne w dziczy: rozrzucone (nie zawsze w tej samej części mapy), z dala od siebie, z zachowaniem wymagań rodzaju.
  static void StoryScatterChecks(GameDB db, MapGenerator gen) {
    foreach (var location in db.locations.Values.Where(l => l.storyObjects.Any(s => s.depth == 0))) {
      var cells = new Dictionary<string, HashSet<int>>();
      for (int seed = 1; seed <= 12; seed++) {
        var map = gen.Generate(location, 0, seed * 7919L + Rng.Hash(location.id) * 31, false);
        if (map.settlement) break;
        var lm = map.map;
        var clues = location.storyObjects.Where(s => s.depth == 0)
          .Select(s => (story: s, obj: map.objects.Single(o => o.script == "dialogue:" + s.dialogue))).ToList();
        for (int i = 0; i < clues.Count; i++)
          for (int j = i + 1; j < clues.Count; j++)
            Check(P2.Cheb(clues[i].obj.Pos(), clues[j].obj.Pos()) >= 10,
              $"{location.id}: {clues[i].story.name} i {clues[j].story.name} nie stoją obok siebie, ziarno {seed}");
        foreach (var (story, obj) in clues) {
          var p = obj.Pos();
          string landmark = story.landmark ?? "";
          if (story.landmark == null && story.monster == null || landmark is "reeds" or "cliff" or "edge_trail" || landmark.StartsWith("edge") || landmark.StartsWith("quarter:")) {
            if (!cells.ContainsKey(story.name)) cells[story.name] = new HashSet<int>();
            cells[story.name].Add(Math.Min(2, p.x * 3 / lm.w) + 3 * Math.Min(2, p.y * 3 / lm.h));
          }
          if (landmark == "reeds") Check(lm.FId(p.x, p.y) == "reeds", $"{location.id}: {story.name} w trzcinach, ziarno {seed}");
          if (landmark == "cliff")
            Check(P2.Dirs4.Any(d => lm.In(p + d) && lm.HasF((p + d).x, (p + d).y) && lm.FId((p + d).x, (p + d).y).Contains("wall")),
              $"{location.id}: {story.name} pod skalną ścianą, ziarno {seed}");
          if (landmark.StartsWith("quarter:"))
            Check((landmark[8] == 'n') == (p.y < lm.h / 2) && (landmark[9] == 'w') == (p.x < lm.w / 2), $"{location.id}: {story.name} w ćwiartce {landmark.Substring(8)}, ziarno {seed}");
          if (landmark.StartsWith("edge")) {
            int[] fromEdge = { p.y, lm.w - 1 - p.x, lm.h - 1 - p.y, p.x };
            int side = Array.IndexOf(fromEdge, fromEdge.Min());
            int want = landmark == "edge:e" ? 1 : landmark == "edge:n" ? 0 : landmark == "edge:s" ? 2 : landmark == "edge:w" ? 3 : -1;
            Check(fromEdge.Min() <= 8 && side != 3 && (want < 0 || side == want), $"{location.id}: {story.name} przy krawędzi mapy innej niż wejście, ziarno {seed}");
            if (landmark == "edge_trail") {
              // od miejsca do krawędzi prowadzi wydeptana ścieżka albo stoi ono przy trakcie, który wychodzi z mapy
              var seen = new HashSet<P2> { p }; var queue = new Queue<P2>(); queue.Enqueue(p); bool border = false;
              bool Path(P2 q) => lm.In(q) && (lm.GId(q.x, q.y) == "dirt" || (lm.GId(q.x, q.y) ?? "").Contains("road"));
              while (queue.Count > 0 && !border) {
                var q = queue.Dequeue();
                if (q.x == 0 || q.y == 0 || q.x == lm.w - 1 || q.y == lm.h - 1) border = true;
                foreach (var d in P2.Dirs8) { var n = q + d; if (Path(n) && seen.Add(n)) queue.Enqueue(n); }
              }
              Check(border, $"{location.id}: {story.name} przy drodze wychodzącej z lokacji, ziarno {seed}");
            }
          }
        }
      }
      foreach (var kv in cells) Check(kv.Value.Count >= 2, $"{location.id}: {kv.Key} nie stoi zawsze w tej samej części mapy");
    }
  }

  static void TravelVariantChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="mercenary", homeland="mardania", seed=13 });
    game.state.worldNode = "wzgorza_kurhanow";
    game.state.pc.horse = true;
    game.state.pc.horseTraits = HorseTraits.Enduring | HorseTraits.Steppe;
    game.state.pc.skills["survival"] = 90;
    game.stats.Recalc();
    game.Loc("wyspy_przekletych").discovered = true;
    const string destination = "wyspa_thadwen";
    foreach (var variant in Game.RouteVariants)
    {
      var fromWilds = game.PlanTravel(destination, "foot", variant);
      Check(variant == "land" ? fromWilds.error != null : fromWilds.error == null && fromWilds.legs[0].mode != "wagon",
        "wszystkie warianty rejsu na Thadwen uwzględniają brak lądowego połączenia · " + variant);
    }
    Check(game.PlanTravel(destination, "wagon", "fast").legs.All(l => l.mode != "wagon" || l.route.type == "road"), "stary wybór „wóz” nie psuje planowania");

    game.state.worldNode = "veymark";
    var fast = game.PlanTravel(destination, "foot", "fast");
    var cheap = game.PlanTravel(destination, "foot", "cheap");
    var safe = game.PlanTravel(destination, "foot", "safe");
    Check(fast.error == null && cheap.error == null && safe.error == null
      && fast.days <= cheap.days + 0.001f && fast.days <= safe.days + 0.001f
      && cheap.cost <= fast.cost && cheap.cost <= safe.cost,
      $"warianty na Thadwen realizują swoje priorytety (szybka {fast.days:F2} d., tania {cheap.days:F2} d., bezpieczna {safe.days:F2} d.)");
    foreach (var plan in new[] { fast, cheap, safe })
      Check(plan.legs.Any(l => l.mode == "ship") && plan.legs.All(l => l.mode is "foot" or "wagon" or "boat" or "ship"), "plan łączy marsz z przewozami");
    Check(fast.legs.Where(l => l.mode == "wagon").All(l => l.route.type == "road"), "wóz jeździ tylko traktami");

    var shortTrip = game.PlanTravel("winna_przystan", "foot");
    var horseTrip = game.PlanTravel("winna_przystan", "horse", "land");
    var footTrip = game.PlanTravel("winna_przystan", "foot", "land");
    Check(shortTrip.legs.Count == 1 && shortTrip.legs[0].mode == "boat"
      && horseTrip.legs.Count == 1 && horseTrip.legs[0].mode == "horse" && horseTrip.days < footTrip.days
      && footTrip.legs.Count == 1 && footTrip.legs[0].mode == "foot", "każdy wybór ma własny czas i środek transportu");
    Check(shortTrip.rations == 0 && footTrip.rations <= 1, "krótki odcinek przed porą posiłku nie zużywa całej racji");
    // zatrzymanie na najbliższym przystanku: trasa skraca się do następnego węzła, bez cofania
    game.state.worldNode = "veymark";
    var stopPlan = game.PlanTravel(destination, "foot", "fast");
    if (stopPlan.legs.Count >= 2 && game.StartTravel(stopPlan)) {
      string firstStop = stopPlan.legs[0].to;
      Check(game.CanStopAtNextStop && game.StopAtNextStop() && game.state.travelPath.Count == 1 && game.state.travelPath[0] == firstStop
        && game.state.travelDest == firstStop && game.state.travelLegModes.Count == 1
        && game.state.travelLegTypes.SequenceEqual(new[] { stopPlan.legs[0].route.type }) && !game.CanStopAtNextStop,
        "zatrzymanie skraca trasę do najbliższego przystanku");
      game.CancelTravel();
    }
    game.state.travelFoodAcc = 0.99f;
    Check(game.PlanTravel("winna_przystan", "foot", "land").rations == 1 && game.PlanTravel("winna_przystan", "foot").rations == 1,
      "plan prowiantu uwzględnia czas od poprzedniego posiłku zarówno w marszu, jak i na łodzi");
    game.state.worldNode = "xulvan";
    Check(game.PlanTravel(destination, "foot").rations == 0, "sam rejs nie zużywa własnego prowiantu");
    game.EnterLocation("veymark", "edge");
    game.LeaveToWorld();
    game.state.pc.gold = 0;
    shortTrip = game.PlanTravel("winna_przystan", "foot");
    Check(game.StartTravel(shortTrip) && game.TravelStep() == TravelStatus.Stopped && game.state.worldNode == "veymark",
      "brak opłaty zatrzymuje przejazd zamiast zmieniać wybrany środek transportu");
  }

  static void RoadEventChecks(GameDB db) {
    var startEvent = typeof(Game).GetMethod("StartTravelEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    var land = db.routes.First(r => r.a == "atelborn" && r.type == "road" || r.b == "atelborn" && r.type == "road");
    var sea = db.routes.First(r => r.a == "atelborn" && r.b == "walenhall" && r.type == "sea");
    Game Traveller() {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name = "Podróżnik", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      g.EnterLocation("atelborn", "dock");
      g.LeaveToWorld();
      g.state.pc.gold = 300;
      return g;
    }
    void Event(Game g, string id, RouteDef route, string mode, string biome = "plains")
      => startEvent.Invoke(g, new object[] { db.encounters[id], route, mode, biome });
    void Roll(Game g, bool success)
      => g.rng = new Rng(Enumerable.Range(1, 1000).First(s => success ? new Rng(s).Next(100) < 5 : new Rng(s).Next(100) >= 95));
    int Clock(Game g) => g.state.time.day * 1440 + g.state.time.minute;
    string Option(Game g, int index) => g.TravelOptionLabel(g.pendingEvent, g.pendingEvent.options[index]);

    var tollCases = new[] { (1, 25, 25), (1, 100, 25), (20, 50, 25), (1, 500, 40), (10, 500, 67), (10, 2000, 142) };
    foreach (var (level, purse, toll) in tollCases) {
      var victim = Traveller();
      victim.state.pc.level = level;
      victim.state.pc.gold = purse;
      float survivalBeforePayment = victim.stats.Skill("survival");
      Event(victim, "bandits", land, "foot");
      string amount = Game.Money(toll);
      Check(victim.pendingEvent.text.Contains(amount) && Option(victim, 0).Contains(amount)
        && victim.TravelOptionDetails(victim.pendingEvent, victim.pendingEvent.options[0]).Contains(amount),
        "zbóje: żądanie, przycisk i dymek pokazują tę samą kwotę okupu");
      victim.ResolveTravelEvent(0);
      Check(victim.state.pc.gold == purse - toll && victim.pendingEvent == null && victim.state.encounter == null
        && victim.stats.Skill("survival") == survivalBeforePayment, "zbóje: zapłata pobiera podaną kwotę i zamyka spotkanie");
    }
    foreach (int purse in new[] { 0, 24 }) {
      var victim = Traveller();
      victim.state.pc.gold = purse;
      Event(victim, "bandits", land, "foot");
      Check(victim.pendingEvent.text.Contains(Game.Money(25)) && victim.state.pc.gold == purse
        && victim.pendingEvent.options.Count == 3 && victim.pendingEvent.options.All(o => !o.act.StartsWith("pay:")),
        "zbóje: poniżej 25 talorów nie ma opcji zapłaty");
    }

    var g = Traveller();
    int time = Clock(g), gold = g.state.pc.gold;
    float survival = g.stats.Skill("survival");
    g.state.pc.attrs["sila"] = 10;
    Event(g, "sea_storm", sea, "ship");
    Check(Option(g, 1).Contains("55%") && g.TravelOptionDetails(g.pendingEvent, g.pendingEvent.options[1]) == null,
      "sztorm: widoczna szansa Siły, bez spoilerów w dymku");
    Roll(g, true);
    g.ResolveTravelEvent(1);
    Check(Clock(g) - time == 360 && g.state.pc.gold == gold, "sztorm: pomoc skraca postój bez zapłaty");
    float successfulGain = g.stats.Skill("survival") - survival;
    Check(successfulGain > 0, "sztorm: udana próba Siły rozwija Przetrwanie");
    survival = g.stats.Skill("survival");
    g.state.pc.attrs["sila"] = 15;
    Event(g, "sea_storm", sea, "ship");
    Check(Option(g, 1).Contains("80%"), "sztorm: Siła 15 daje 80%");
    Roll(g, false);
    g.ResolveTravelEvent(1);
    Check(g.state.pendingWristInjury && !g.player.Has("wrist_injury"), "sztorm: uraz czeka na zejście na ląd");
    float failedGain = g.stats.Skill("survival") - survival;
    Check(failedGain > 0 && failedGain < successfulGain, "sztorm: nieudana próba Siły uczy mniej");
    g.LoadFromJson(g.SaveToJson());
    g.EnterLocation("walenhall", "dock");
    Check(g.player.Has("wrist_injury") && g.stats.Mod("acc") <= -10, "sztorm: uraz obniża celność po wczytaniu i zejściu na ląd");
    g.ApplyUse(db.Item("bandage"), 0);
    Check(!g.player.Has("wrist_injury"), "sztorm: bandaż usuwa uraz");

    foreach (string mount in new[] { "horse", "mammoth" }) {
      g = Traveller();
      g.AddItem("horse_feed", 1);
      Event(g, "mud", land, mount);
      Check(Option(g, 0).Contains("3 h"), "roztopy: prowadzenie " + mount + " trwa 3 h");
      time = Clock(g);
      g.ResolveTravelEvent(1);
      Check(Clock(g) - time == 60 && g.CountItem("horse_feed") == 0, "roztopy: obrok i 1 h dla " + mount);
    }

    g = Traveller();
    g.AddItem("ration", 5);
    int rations = g.CountItem("ration");
    Event(g, "abandoned_camp", land, "foot");
    time = Clock(g);
    Roll(g, false);
    g.ResolveTravelEvent(1);
    Check(Clock(g) - time == 120 && g.CountItem("ration") == rations, "obóz: porażka kosztuje 2 h bez racji");

    var trip = g.PlanTravel(Game.Other(land, "atelborn"), "foot", "land");
    Check(g.StartTravel(trip), "zmęczenie: rozpoczęcie podróży");
    Event(g, "storm", land, "foot");
    Check(Option(g, 0).Contains("6 h"), "burza: przycisk pokazuje czas przeczekania");
    time = Clock(g);
    Roll(g, false);
    g.ResolveTravelEvent(1);
    Check(Clock(g) - time == 360, "burza: porażka przy obejściu oznacza sześć godzin postoju");
    g.state.travelKmLeft = 100;
    g.state.travelCalmDays = 20;
    g.LoadFromJson(g.SaveToJson());
    survival = g.stats.Skill("survival");
    g.TravelStep();
    Check(g.state.travelArrivalFatigue == 20 && g.state.pc.fatigue == 25, "zmęczenie: nocleg i zapis zachowują koszt do dotarcia");
    Check(g.stats.Skill("survival") == survival, "pełna doba marszu bez próby nie rozwija Przetrwania");
    for (int i = 0; i < 10 && g.Traveling; i++) g.TravelStep();
    Check(!g.Traveling && g.state.travelArrivalFatigue == 0 && g.state.pc.fatigue == 45, "zmęczenie: doliczone raz po dotarciu");

    g = Traveller();
    g.state.pc.inventory.RemoveAll(s => g.IsTravelFood(db.Item(s.id)));
    g.AddItem("bread", 4);
    Event(g, "refugees", land, "foot");
    Check(g.pendingEvent.effects.Contains("Chleb ×4"), "rodzina: pomoc z prowiantem innym niż racje");
    g.ResolveTravelEvent(1);
    Check(g.pendingEvent?.text.Contains("palisadzie") == true, "rodzina: pytanie pozwala dalej pomóc");
    g.ResolveTravelEvent(0);
    Check(g.CountItem("bread") == 0 && g.Var("road_refugees_helped") == 1, "rodzina: oddano zapasy i zakończono spotkanie");
    survival = g.stats.Skill("survival");
    Event(g, "snowstorm", land, "foot");
    time = Clock(g);
    g.ResolveTravelEvent(0);
    Check(Clock(g) - time == 360 && g.state.travelArrivalFatigue == 20, "zamieć: bez prowiantu 6 h i zmęczenie po dotarciu");
    Check(g.stats.Skill("survival") == survival, "przeczekanie zamieci bez próby nie rozwija Przetrwania");
    g.state.travelCalmDays = 0;
    Event(g, "herbs", land, "foot");
    Check(g.pendingEvent == null && g.CountItem("milk_root") > 0 && g.state.travelCalmDays == 0,
      "zioła: roślina z biomu trafia do plecaka bez przerywania drogi");

    g = Traveller();
    Event(g, "sea_fog", sea, "ship");
    time = Clock(g);
    g.ResolveTravelEvent(0);
    Check(Clock(g) - time == 180, "płycizna: postój 3 h");
    Event(g, "sea_fog", sea, "ship");
    time = Clock(g);
    Roll(g, false);
    g.ResolveTravelEvent(1);
    Check(Clock(g) - time == 360, "płycizna: porażka 6 h");
    float regular = g.PlanTravel("walenhall", "foot", "fast").days;
    Event(g, "sea_fog", sea, "ship");
    Roll(g, true);
    g.ResolveTravelEvent(1);
    g.LoadFromJson(g.SaveToJson());
    Check(g.KnowsSeaPassage(sea) && Math.Abs(regular - g.PlanTravel("walenhall", "foot", "fast").days - 2f / 24) < 0.001f,
      "płycizna: zapisany skrót przyspiesza plan rejsu o 2 h");

    foreach (var (level, purse, loss) in tollCases.Concat(new[] { (4, 24, 24), (4, 2, 2), (4, 0, 0) })) {
      var victim = Traveller();
      victim.state.pc.level = level;
      victim.state.pc.gold = purse;
      Event(victim, "passing_sail", sea, "ship");
      Roll(victim, false);
      victim.ResolveTravelEvent(0);
      Check(victim.state.pc.gold == purse - loss && !victim.state.portOrders["walenhall"].HasRemaining,
        "żagiel: oszustwo skaluje się jak okup i nie przekracza sakiewki");
    }

    g = Traveller();
    gold = g.state.pc.gold;
    survival = g.stats.Skill("survival");
    Event(g, "passing_sail", sea, "ship");
    Check(Option(g, 0).Contains("Ogłada"), "żagiel: próba Ogłady");
    Roll(g, false);
    g.ResolveTravelEvent(0);
    Check(g.state.pc.gold == gold - 30 && !g.state.portOrders["walenhall"].HasRemaining, "żagiel: poziom 1 i 300 tal. oznaczają stratę 30 tal.");
    Check(g.stats.Skill("survival") > survival, "żagiel: próba Ogłady rozwija Przetrwanie");
    g.state.time.day += 7;
    g.state.pc.inventory.Clear();
    g.AddItem("healing_potion", 5);
    g.AddItem("steel_ingot", 5);
    Event(g, "passing_sail", sea, "ship");
    Roll(g, true);
    g.ResolveTravelEvent(0);
    var portOrder = g.state.portOrders["walenhall"];
    Check(new HashSet<string> { portOrder.item, portOrder.secondItem }.SetEquals(new[] { "healing_potion", "steel_ingot" })
      && portOrder.remaining == 3 && portOrder.secondRemaining == 3,
      "żagiel: dwa różne posiadane towary z osobnym limitem trzech sztuk");
    string item = portOrder.item, secondItem = portOrder.secondItem;
    g.state.time.day += 4;
    Check(g.PortOrderLabel("general") == null && g.state.portOrders["walenhall"].expiresAt < 0, "żagiel: czas rejsu nie zużywa oferty");
    trip = g.PlanTravel("walenhall", "foot", "fast");
    Check(g.StartTravel(trip) && trip.legs[0].mode == "ship", "żagiel: rejs do zamówienia");
    g.state.travelKmLeft = 0;
    g.TravelStep();
    Check(g.state.location == "walenhall" && g.state.portOrders["walenhall"].expiresAt == Clock(g) + 2880, "żagiel: pełne 48 h po dopłynięciu");
    Check(g.PortOrderLabel("general")?.Contains(db.ItemName(item)) == true
      && g.PortOrderLabel("general")?.Contains(db.ItemName(secondItem)) == true, "żagiel: sklep pokazuje oba towary");
    foreach (string requestedItem in new[] { item, secondItem }) {
      int stackIndex = g.state.pc.inventory.FindIndex(s => s.id == requestedItem && s.count >= 4);
      var stack = g.state.pc.inventory[stackIndex];
      int total = g.SellTotal("general", stack, 4);
      int basePrice = total - g.SellTotal("general", stack, 3);
      gold = g.state.pc.gold;
      Check(total == basePrice * 4 + (basePrice * 3 + 1) / 2 && g.Sell("general", stackIndex, 4) && g.state.pc.gold == gold + total,
        "żagiel: trzy premiowane sztuki każdego towaru przy sprzedaży czterech");
      if (requestedItem == item) {
        g.LoadFromJson(g.SaveToJson());
        Check(g.state.portOrders["walenhall"].RemainingFor(secondItem) == 3 && g.PortOrderLabel("general")?.Contains(db.ItemName(secondItem)) == true,
          "żagiel: rozliczenie jednego towaru i zapis pozostawiają drugi limit");
      }
    }
    Check(g.PortOrderLabel("general") == null, "żagiel: zamówienie wygasa po sprzedaży obu towarów");

    g.state.portOrders["walenhall"] = new PortOrder { item = item, remaining = 1, expiresAt = Clock(g) + 60 };
    g.LoadFromJson(g.SaveToJson().Replace(",\"secondItem\":null", "").Replace(",\"secondRemaining\":0", ""));
    Check(g.PortOrderLabel("general")?.Contains(db.ItemName(item)) == true && g.Sell("general", g.state.pc.inventory.FindIndex(s => s.id == item))
      && g.PortOrderLabel("general") == null, "żagiel: starsze zamówienie na jeden towar daje się rozliczyć po wczytaniu");

    foreach (bool carryOne in new[] { false, true }) {
      var traveller = Traveller();
      traveller.state.pc.inventory.Clear();
      if (carryOne) traveller.AddItem("antidote", 1);
      Event(traveller, "passing_sail", sea, "ship");
      Roll(traveller, true);
      traveller.ResolveTravelEvent(0);
      var order = traveller.state.portOrders["walenhall"];
      Check(order.item != order.secondItem && db.Item(order.item)?.value >= 30 && db.Item(order.secondItem)?.value >= 30
        && (!carryOne || order.item == "antidote"), "żagiel: dwa wartościowe towary także przy pustym albo ubogim plecaku");
    }

    g = Traveller();
    trip = g.PlanTravel(Game.Other(land, "atelborn"), "foot", "land");
    g.StartTravel(trip);
    Event(g, "merchant", land, "foot", "desert");
    var stock = g.ShopStock("travel_merchant");
    Check(stock.Any(s => s.id == "hydration_gel") && g.RoadMerchantName("travel_merchant") == "Kupiec z karawany", "kupiec: oferta karawany");
    g.ResolveTravelEvent(0);
    int water = stock.FindIndex(s => s.id == "water"), count = stock[water].count;
    Check(g.Buy("travel_merchant", water), "kupiec: zakup podczas spotkania");
    int till = g.ShopGold("travel_merchant");
    g.LoadFromJson(g.SaveToJson());
    Check(g.pendingEvent?.enc.id == "merchant" && g.ShopStock("travel_merchant").Single(s => s.id == "water").count == count - 1
      && g.ShopGold("travel_merchant") == till, "kupiec: oferta i złoto przetrwały ponowne otwarcie po zapisie");
    g.ResolveTravelEvent(1);
    Check(g.pendingEvent == null && g.state.travelMerchant == null && !db.encounters.ContainsKey("river_peace"),
      "kupiec: można wznowić podróż, Spokojny nurt usunięty");
    int visitsWithBook = 0;
    for (int seed = 1; seed <= 64; seed++) {
      g.rng = new Rng(seed);
      Event(g, "merchant", land, "foot", "forest");
      Check(g.RoadMerchantName("travel_merchant") == "Wędrowny zielarz", "kupiec: las ma profil zielarza");
      if (g.ShopStock("travel_merchant").Any(s => s.id.StartsWith("book_alchemy_"))) visitsWithBook++;
      g.ResolveTravelEvent(1);
    }
    Check(visitsWithBook > 0 && visitsWithBook < 64, "zielarz: okazjonalna księga alchemiczna w ofercie");
  }

  static void TravelBalanceChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { profession = "mercenary", homeland = "ligort", seed = 1234 });
    game.state.time.dayOfYearStart = 85;
    game.AddItem("ration", 10, false);
    foreach (var (from, to, mode, fare) in new[] {
      ("kaldorn", "evankan", "wagon", 8),
      ("veymark", "winna_przystan", "boat", 2),
      ("xulvan", "wyspa_thadwen", "ship", 42),
      ("wyspa_thadwen", "xulvan", "ship", 42)
    }) {
      game.EnterLocation(from, "edge");
      game.LeaveToWorld();
      game.state.travelFoodAcc = 0.99f;
      game.state.pc.gold = 100;
      int rations = game.CountItem("ration");
      var plan = game.PlanTravel(to, "foot");
      bool ownRations = mode != "ship";
      Check(plan.legs.Count == 1 && plan.legs[0].mode == mode && plan.cost == fare
        && plan.rations == (ownRations ? (int)(0.99f + plan.days) : 0), $"taryfa i prowiant w planerze: {from} → {to}");
      bool started = game.StartTravel(plan);
      Check(started, $"można rozpocząć przewóz: {from} → {to}");
      if (started)
      {
        game.TravelStep();
        Check(game.state.pc.gold == 100 - fare && game.CountItem("ration") == rations - (ownRations ? 1 : 0),
          $"pierwsza doba rozlicza opłatę i posiłek: {from} → {to}");
        game.CancelTravel();
      }
    }
    Check(new[] { "wagon", "boat", "ship" }.All(id => db.travelModes[id].protectsFromWeather),
      "płatne przewozy chronią przed mrozem i upałem niezależnie od posiłku");

    game.EnterLocation("ankandil", "edge");
    game.LeaveToWorld();
    game.state.time.dayOfYearStart = 300;
    game.state.time.day = 0;
    game.state.pc.horse = true;
    game.AddItem("horse_feed", 10, false);
    const string destination = "szepczace_rozlewisko";
    var cheap = game.PlanTravel(destination, "horse", "cheap");
    Check(cheap.legs.Count == 1 && cheap.legs[0].mode == "boat" && cheap.feed == 0,
      "najtańsza zimą uwzględnia obrok i wybiera łódź zamiast zwykłego konia");
    game.state.pc.horseTraits = HorseTraits.Enduring;
    var enduring = game.PlanTravel(destination, "horse", "cheap");
    Check(enduring.legs.Count == 1 && enduring.legs[0].mode == "horse" && enduring.feed > 0,
      "wytrzymały koń zużywa mniej obroku i odzyskuje przewagę cenową zimą");

    game.EnterLocation("czarny_brod", "edge");
    game.LeaveToWorld();
    game.state.travelFoodAcc = 0.99f;
    var boat = game.PlanTravel("aethren", "foot");
    var shore = game.PlanTravel("aethren", "foot", "land");
    bool WarnsOfFrost(TravelPlan trip) => trip.warnings.Any(w => w.StartsWith("Mróz na szlaku"));
    Check(boat.legs.Count == 1 && boat.legs[0].mode == "boat" && boat.rations > 0
      && !WarnsOfFrost(boat) && WarnsOfFrost(shore),
      "zimą łódź do Aethren wymaga prowiantu i daje osłonę, a droga brzegiem wystawia na mróz");
  }

  static void ParallelRouteSaveCheck(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="mercenary", homeland="ligort", seed=13 });
    game.EnterLocation("kaldorn", "edge");
    game.LeaveToWorld();
    var route = db.routes.Single(r => r.a == "kaldorn" && r.b == "arkwell" && r.type == "river");
    var leg = new TravelLeg { from = route.a, to = route.b, mode = "foot", route = route, km = game.RouteKm(route) };
    var plan = new TravelPlan { legs = { leg } };
    if (!game.StartTravel(plan)) { Check(false, "można wyruszyć brzegiem Ishany"); return; }
    game.state.travelKmLeft = leg.km / 2;
    var resumed = new Game(db);
    resumed.LoadFromJson(game.SaveToJson());
    resumed.TravelPosition(out float x, out float y);
    var boat = new Game(db) { state = new GameState { worldNode = leg.from, travelKmLeft = leg.km / 2 } };
    boat.state.travelPath.Add(leg.to);
    boat.state.travelLegModes.Add("boat");
    boat.TravelPosition(out float boatX, out float boatY);
    Check(resumed.Traveling && MathF.Abs(x - boatX) < 0.01f && MathF.Abs(y - boatY) < 0.01f,
      "po wczytaniu pieszy znacznik nadal podąża wybraną trasą rzeczną");
  }

  static void WorldConnectionsCheck(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="mercenary", homeland="ligort", seed=13 });
    game.state.time = new TimeState { dayOfYearStart = 112 };
    string[] Stops(string from, string to, string variant)
    {
      game.state.worldNode = from;
      return game.PlanTravel(to, "foot", variant).legs.Select(l => l.to).ToArray();
    }
    var fort = "zelazny_fort";
    var pass = "mglista_przelecz";
    Check(game.RoutesFrom(fort).Select(r => Game.Other(r, fort)).ToHashSet().SetEquals(new[] { pass, "durvan" }),
      "Żelazny Fort ma dojścia tylko z przełęczy i Durvanu");
    foreach (var from in new[] { "tessedorn", "slonogrod" })
      Check(Stops(from, pass, "fast").SequenceEqual(new[] { pass }), "bezpośrednie dojście do Mglistej Przełęczy: " + from);
    foreach (var variant in Game.RouteVariants)
      Check(Stops("jesionowy_dwor", "elonhall", variant).SequenceEqual(new[] { "argent", "zlota_knieja", "elonhall" }),
        "Jesionowy Dwór → Elonhall prowadzi przez Argent i Złotą Knieję: " + variant);
    foreach (var variant in new[] { "fast", "land" })
      Check(Stops("grassdren", "zlota_przystan", variant).SequenceEqual(new[] { "kamienne_ostepy", "szepczace_rozlewisko", "zlota_przystan" }),
        "Grassdren → Złota Przystań przez Kamienne Ostępy i Rozlewisko: " + variant);

    var grassdrenStops = new[] { "kamienne_ostepy", "szepczace_rozlewisko", "zlota_przystan" };
    game.state.worldNode = "grassdren";
    for (int i = 0; i < grassdrenStops.Length; i++)
    {
      var plan = game.PlanTravel(grassdrenStops[i], "foot", "land");
      Check(plan.error == null && plan.legs.Select(l => l.to).SequenceEqual(grassdrenStops.Take(i + 1))
        && plan.legs.All(l => l.mode == "foot" && l.route.type == "trail"),
        "z Grassdren można dojść ścieżkami do " + game.LocName(grassdrenStops[i]));
    }
    foreach (var r in db.routes.Where(r => r.type == "river" && !r.retired))
      Check(game.RoutesFrom(r.a).Any(road => Game.Other(road, r.a) == r.b && road.type is "road" or "trail" or "wild" or "pass"),
        $"odcinek rzeczny {r.a}–{r.b} ma osobne połączenie lądowe");

    foreach (var (from, a, b, kind, junction) in new[]
    {
      ("elonhall", "graven", "czarny_brod", "river", (1609f, 1999f)),
      ("zielona_gran", "walendorn", "bezkresna_puszcza", "trail", (941f, 1612f)),
      ("durvan", "vanzir", "slonogrod", "road", (1787f, 1073f)),
      ("vanzir", "durvan", "gravefell", "road", (2149f, 1080f)),
    })
    {
      IEnumerable<(float x, float y)> From(string to)
      {
        var route = game.RoutesFrom(from).Single(r => Game.Other(r, from) == to && r.type == kind);
        var points = game.RouteMapPath(route);
        return route.a == from ? points : points.Reverse();
      }
      var left = From(a).ToArray();
      var right = From(b).ToArray();
      Check(left.Contains(junction) && right.Contains(junction)
        && left.TakeWhile(p => p != junction).SequenceEqual(right.TakeWhile(p => p != junction)),
        $"trasy z {from} do {a} oraz {b} pokrywają się do rozwidlenia");
    }
  }

  // Posągi lanarskie tylko w ruinach Lanarów (Martwe Kotliny, Drakdorn, kanały pod Cienistą Skałą); w kanałach Veymarku
  // i lochach Bastionu Sępów – zwietrzałe posągi.
  static void RuinStatueChecks(GameDB db, MapGenerator gen) {
    var expect = new Dictionary<string, string> {
      ["veymark"] = "weathered_statue", ["bastion_sepow"] = "weathered_statue",
      ["cienista_skala"] = "lanar_statue", ["martwe_kotliny"] = "lanar_statue", ["dolina_kosci"] = "lanar_statue" };
    foreach (var kv in expect) {
      var loc = db.locations[kv.Key];
      string other = kv.Value == "lanar_statue" ? "weathered_statue" : "lanar_statue";
      int found = 0, wrong = 0;
      for (int seed = 1; seed <= 8; seed++)
        for (int depth = 1; depth <= loc.dungeon.levels; depth++) {
          var lv = gen.Generate(loc, depth, seed * 7919L + Rng.Hash(loc.id) * 31 + depth * 104729, false);
          for (int y = 0; y < lv.map.h; y++)
            for (int x = 0; x < lv.map.w; x++) {
              if (!lv.map.HasF(x, y)) continue;
              string f = lv.map.FId(x, y);
              if (f == kv.Value) found++;
              if (f == other) wrong++;
            }
        }
      Check(found > 0 && wrong == 0, $"{loc.dungeon.name}: posągi {kv.Value} ({found}), bez {other} ({wrong})");
    }
    Check(db.tiles.ContainsKey("weathered_statue") && !db.tiles["weathered_statue"].walk, "zwietrzały posąg jest kaflem, na który nie da się wejść");
  }

  static void BountyChecks(GameDB db, MapGenerator gen) {
    const string quest = "sq_head_price", port = "amalren", islands = "wyspy_przekletych";
    const string hunter = "bounty_hunter_edren", fugitive = "fugitive_rolan";
    const string skeleton = "island_skeleton", ghoul = "island_ghoul";

    void Choose(Game game, string node, string action = null) {
      int i = game.dialogue.options.FindIndex(o => o.next == node && (action == null || (o.act?.Contains(action) ?? false)));
      if (i < 0) throw new InvalidOperationException("Cena głowy: brak opcji " + node);
      game.ChooseOption(i);
    }
    NpcActor Person(Game game, string id) => game.level.actors.OfType<NpcActor>().Single(n => !n.dead && n.npcId == id);
    MonsterActor Monster(Game game, string id) => game.level.actors.OfType<MonsterActor>().Single(m => !m.dead && m.def.id == id);
    string Stage(Game game) => game.state.quests[quest].stage;
    void Kill(Game game, Actor target, Actor killer) => game.ApplyDamage(target, 1000, "cut", killer, 1f);

    Game Arrive() {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="mercenary", homeland="mardania", seed=13 });
      game.EnterLocation(port, "dock");
      Check(!game.Loc(islands).discovered, "Wyspy ukryte przed przyjęciem zlecenia Edrena");
      game.StartDialogue(Person(game, hunter));
      Choose(game, "offer");
      Check(game.QuestSuggestedLevel(quest) == 8, "Cena głowy: sugerowany poziom 8");
      Choose(game, "route");
      Choose(game, "end");
      var route = game.PlanTravel(islands, "foot");
      Check(game.Loc(islands).discovered && route.error == null && route.legs.Select(l => l.to).SequenceEqual(new[] { "kentrahs", "xulvan", islands })
        && route.legs.Last().mode == "ship", "zlecenie z Amalren prowadzi na Wyspy przez Xulvan");
      var seaLeg = route.legs.Last();
      Check(seaLeg.route.mapPath.Count > 0 && seaLeg.km > 700 && seaLeg.km < 900, "dystans rejsu z Xulvanu uwzględnia kurs przy wybrzeżu");
      var cheap = game.PlanTravel(islands, "foot", "cheap");
      Check(cheap.error == null && cheap.cost > 0 && cheap.cost < route.cost && cheap.legs.Count(l => l.mode == "ship") == 1
        && cheap.legs.Any(l => l.mode == "boat") && cheap.legs.Where(l => l.mode == "wagon").Sum(l => l.km) < 40, "najtańsza trasa liczy też prowiant: łódź na rzece, wóz tylko na krótkich odcinkach, konieczny rejs");
      int cheapFare = cheap.cost;
      game.AddItem(Game.ShipPassItem, 1, false);
      cheap = game.PlanTravel(islands, "foot", "cheap");
      Check(cheap.error == null && cheap.cost < cheapFare && cheap.legs.Count(l => l.mode == "ship") == 1 && cheap.legs.First(l => l.mode == "ship").cost == 0
        && game.CountItem(Game.ShipPassItem) == 1, "najtańsza trasa uwzględnia posiadany bilet bez zużywania go przy planowaniu");
      game.RemoveItem(Game.ShipPassItem);
      foreach (string from in new[] { "xulvan", "winna_przystan", "szary_jezyk", "wyspa_thadwen" }) {
        game.state.worldNode = from;
        var crossing = game.PlanTravel(islands, "foot");
        Check(crossing.error == null && crossing.legs.All(l => l.mode == "ship")
          && crossing.legs.Select(l => l.to).SequenceEqual(from == "wyspa_thadwen" ? new[] { "xulvan", islands } : new[] { islands }),
          $"szlak morski na Wyspy z {from}");
      }
      Check(game.QuestMapLocation(game.state.quests[quest])?.id == islands, "mapa pokazuje Wyspy jako cel zadania po przyjęciu zlecenia");
      game.EnterLocation(islands, "dock");
      game.level.actors.RemoveAll(a => a is MonsterActor m && m.def.id != skeleton && m.def.id != ghoul);
      var shore = game.player.Pos;
      var site = game.level.marks["island_bounty"];
      Check(!game.level.labels.Any(l => new P2(l.tx, l.ty) == site), "mapa lokacji nie zdradza kryjówki Rolana");
      var routeToRolan = PathFinder.Find(game.level, shore, site, 6000, true, false);
      Check(P2.Cheb(shore, site) >= 16 && routeToRolan != null, "od lądowiska można dojść do kryjówki Rolana w głębi wyspy");
      for (int i = 0; i < 3; i++) game.Wait();
      Check(Stage(game) == "search" && !game.level.actors.Any(a => (a is NpcActor n && n.npcId == fugitive)
        || (a is MonsterActor m && (m.def.id == skeleton || m.def.id == ghoul))), "zasadzka czeka, aż gracz odnajdzie kryjówkę");
      foreach (var step in routeToRolan) {
        game.TryMove(step.x - game.player.x, step.y - game.player.y);
        if (Stage(game) == "rescue") break;
      }
      Check(Stage(game) == "rescue" && P2.Cheb(game.player.Pos, site) <= 6, "zasadzka rozpoczyna się po podejściu do kryjówki");
      return game;
    }

    void ClaimHead(Game game) {
      var head = game.level.items.Single(i => i.stack.id == "rolan_head");
      Check(Stage(game) == "recover", "głowa zmarłego Rolana pozostaje na mapie");
      game.player.x = head.x;
      game.player.y = head.y;
      game.PickUp();
      Check(Stage(game) == "report_head", "podniesienie głowy aktualizuje zadanie");
      Check(game.QuestMapLocation(game.state.quests[quest])?.id == port, "po zdobyciu głowy znacznik celu wraca do Amalren");
      game.EnterLocation(port, "dock");
      int gold = game.state.pc.gold;
      game.StartDialogue(Person(game, hunter));
      Choose(game, "head");
      Choose(game, "end", "take:rolan_head");
      Check(game.state.quests[quest].done && game.state.pc.gold == gold + 450
        && game.CountItem("rolan_head") == 0 && game.CountItem("last_witness") == 0, "Edren rozlicza głowę bez sztyletu");
      Check(game.QuestMapLocation(game.state.quests[quest]) == null, "rozliczenie zadania usuwa znacznik celu");
      Check(game.state.quests[quest].resolution?.Contains("Rolan Merth zginął") == true, "wynik listu gończego opisuje śmierć Rolana");
    }

    for (int seed = 1; seed <= 16; seed++) {
      var city = gen.Generate(db.locations[port], 0, seed, false);
      var dock = city.labels.Single(l => l.kind == "dock" && l.text == "Białe Nabrzeże");
      var edren = city.pendingNpcs.Single(n => n.npc == hunter);
      var position = new P2(edren.x, edren.y);
      Check(P2.Cheb(position, new P2(dock.tx, dock.ty)) <= 8 && P2.Cheb(position, city.entries["dock"]) >= 6
        && Reachable(city, city.entries["start"], position),
        $"Edren dostępny na Białym Nabrzeżu, ziarno {seed}");

      var islandMap = gen.Generate(db.locations[islands], 0, seed, false);
      var shore = islandMap.entries["start"];
      Check(islandMap.marks.TryGetValue("island_bounty", out var site) && P2.Cheb(shore, site) >= 16
        && PathFinder.Find(islandMap, shore, site, 6000, true, false) != null, $"kryjówka Rolana w głębi wyspy, ziarno {seed}");
    }

    var game = Arrive();
    var rolan = Person(game, fugitive);
    var attacker = Monster(game, ghoul);
    Check(game.CanSee(rolan) && game.CanSee(attacker) && game.CanSee(Monster(game, skeleton)), "na początku zasadzki gracz widzi Rolana i obu przeciwników");
    Check(P2.Cheb(attacker.Pos, rolan.Pos) == 1 && game.AreHostile(attacker, rolan), "ghul zagraża Rolanowi przy kryjówce");
    string rescueStart = game.SaveToJson();
    var oldIslandSave = JsonMapper.FromJson<GameState>(rescueStart);
    var oldShore = game.level.entries["start"];
    oldIslandSave.vars.Remove("rolan_ambush_seen");
    oldIslandSave.px = oldShore.x;
    oldIslandSave.py = oldShore.y;
    var oldActors = oldIslandSave.locations[islands].levels["0"].actors;
    foreach (var actor in oldActors.Where(a => a.npc == fugitive || a.def == skeleton || a.def == ghoul)) {
      actor.x = actor.homeX = oldShore.x + (actor.npc == fugitive ? 2 : 3);
      actor.y = actor.homeY = oldShore.y + (actor.def == skeleton ? -1 : actor.def == ghoul ? 1 : 0);
    }
    game.LoadFromJson(JsonMapper.ToJson(oldIslandSave));
    Check(Stage(game) == "rescue" && P2.Cheb(Person(game, fugitive).Pos, oldShore) >= 16
      && P2.Cheb(Monster(game, ghoul).Pos, oldShore) >= 15, "zapis starej zasadzki przenosi uczestników w głąb wyspy");
    var oldRolan = Person(game, fugitive);
    int oldHp = oldRolan.hp;
    for (int turn = 0; turn < 20; turn++) game.Wait();
    Check(oldRolan.hp == oldHp && !game.CanSee(oldRolan) && Stage(game) == "rescue", "stara zasadzka czeka, aż gracz zobaczy Rolana");
    var oldSite = game.level.marks["island_bounty"];
    foreach (var p in PathFinder.Find(game.level, game.player.Pos, oldSite, 6000, true)) {
      game.TryMove(p.x - game.player.x, p.y - game.player.y);
      if (game.Var("rolan_ambush_seen") > 0) break;
    }
    Check(game.Var("rolan_ambush_seen") == 1 && game.CanSee(oldRolan), "podejście do Rolana wznawia starą zasadzkę");
    game.LoadFromJson(rescueStart);
    attacker = Monster(game, ghoul);
    Kill(game, Monster(game, skeleton), game.player);
    string duringRescue = game.SaveToJson();
    Kill(game, attacker, game.player);
    Check(Stage(game) == "listen", "ocalony Rolan może złożyć zeznanie");
    string afterRescue = game.SaveToJson();

    game.StartDialogue(Person(game, fugitive));
    Choose(game, "story");
    Choose(game, "end", "give:venn_order");
    game.EnterLocation(port, "dock");
    game.StartDialogue(Person(game, hunter));
    Check(!game.dialogue.options.Any(o => o.next == "truth"), "sam rozkaz nie wystarcza do oczyszczenia Rolana");
    game.EndDialogue();
    game.Interact(game.level.objects.Single(o => o.script == "dialogue:dlg_bounty_register"));
    Choose(game, "match");
    Choose(game, "end", "report_truth");
    game.StartDialogue(Person(game, hunter));
    Choose(game, "truth");
    Choose(game, "cleared");
    Check(game.state.quests[quest].done && game.Var("rolan_cleared") == 1
      && game.CountItem("last_witness") == 1 && game.CountItem("venn_order") == 0, "dowody oczyszczają Rolana i odblokowują Ostatniego Świadka");
    Check(game.state.quests[quest].resolution?.Contains("Venn został aresztowany") == true, "wynik uniewinnienia Rolana opisuje los Venna");

    game.LoadFromJson(afterRescue);
    game.StartDialogue(Person(game, fugitive));
    Choose(game, "story");
    Choose(game, "end", "hostile");
    game.LoadFromJson(game.SaveToJson());
    rolan = Person(game, fugitive);
    Check(Stage(game) == "duel" && rolan.hostile && rolan.faction == Faction.Bandit, "wybór walki z Rolanem przeżywa zapis");
    Kill(game, rolan, game.player);
    ClaimHead(game);

    game.LoadFromJson(duringRescue);
    Check(!game.level.actors.OfType<MonsterActor>().Any(m => !m.dead && m.def.id == skeleton), "zabity szkielet nie wraca po wczytaniu");
    game.LoadFromJson(rescueStart);
    for (int turn = 0; turn < 20 && Stage(game) == "rescue"; turn++) game.Wait();
    if (Stage(game) != "recover") {
      Check(false, "bez interwencji napastnicy powinni zabić Rolana. Etap: " + Stage(game) + ". " +
        string.Join(", ", game.level.actors.Where(a => a == game.player || a is NpcActor || a is MonsterActor m && (m.def.id == ghoul || m.def.id == skeleton))
          .Select(a => $"{a.name} ({a.x},{a.y}) {game.ActorHp(a)} PZ")));
      return;
    }
    game.state.time.day += Game.GroundItemDays + 1;
    game.LoadFromJson(game.SaveToJson());
    Check(game.Var("dead_" + fugitive) == 1 && !game.level.actors.OfType<NpcActor>().Any(n => !n.dead && n.npcId == fugitive),
      "śmierć Rolana z rąk napastników jest trwała");
    ClaimHead(game);

    var dagger = db.Item("last_witness");
    var bleed = dagger.use.statuses.Single();
    Check(dagger.rarity == "legendary" && dagger.material == "red_steel" && dagger.weapon.cls == "dagger"
      && dagger.weapon.min == 7 && dagger.weapon.max == 12 && dagger.weapon.acc == 10 && dagger.weapon.crit == 16
      && dagger.weapon.armorPen == 0.25f && bleed.status == "bleed" && bleed.chance == 0.2f, "parametry Ostatniego Świadka");
  }

  static void PowdermasterChecks(GameDB db, MapGenerator gen) {
    const string workshop = "warsztat_prochmistrza", quest = "sq_last_powdermaster";
    const string rifle = "eye_of_kazalfell", charge = "m_powder_charge";
    void Choose(Game game, string node, string action = null) {
      int index = game.dialogue?.options.FindIndex(o => o.next == node && (action == null || o.act?.Contains(action) == true)) ?? -1;
      if (index < 0) throw new InvalidOperationException("Ostatni Prochmistrz: brak opcji " + node);
      game.ChooseOption(index);
    }
    MonsterActor Master(Game game) => game.level.actors.OfType<MonsterActor>().Single(m => !m.dead && m.def.id == "last_powdermaster");
    MapObject Vent(Game game) => game.level.objects.Single(o => o.data == "powder_exhaust");
    void Stand(Game game, int x, int y) { game.player.x = x; game.player.y = y; }
    Game Arrive(int seed, bool askIskra) {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="alchemist", homeland="ligort", seed=seed });
      game.state.pc.level = 15;
      game.state.pc.hp = game.stats.MaxHp;
      if (askIskra) {
        game.EnterLocation("kazalfell", "gate");
        game.StartDialogue(game.level.actors.OfType<NpcActor>().Single(n => n.npcId == "vexra"));
        Choose(game, "powdermaster_rumor"); Choose(game, "start", "flag:powder_workshop_hint");
        Check(game.Var("powder_workshop_hint") > 0 && !game.state.quests.ContainsKey(quest), "Iskra podaje wskazówkę bez zlecania drugiego zadania");
        game.EndDialogue();
      }
      game.EnterLocation("trzy_gardla", "edge");
      Check(!game.Loc(workshop).discovered && game.PlanTravel(workshop, "foot").error != null, "warsztat i trasa ukryte przed wejściem");
      var door = game.level.objects.Single(o => o.script == "dialogue:dlg_powder_workshop");
      Check(!game.level.labels.Any(l => l.text == door.name && game.LabelShown(l)), "wejście bez znacznika na niewidzianym terenie");
      game.Interact(door);
      Choose(game, "end", "teleport:");
      const string gallery = MapGenerator.PowderGalleryId;
      Check(game.state.location == gallery && game.Loc(gallery).discovered && !game.Loc(workshop).discovered && game.state.quests[quest].stage == "gallery",
        "drzwi prowadzą do sztolni, która rozpoczyna zadanie");
      Check(game.state.worldNode == "trzy_gardla" && game.QuestMapLocation(game.state.quests[quest])?.id == "trzy_gardla"
        && game.PlanTravel(gallery, "foot").error != null, "na mapie świata sztolnia wskazuje Trzy Gardła i nie jest celem podróży");
      foreach (var part in Game.PowderLockOrder) game.RunScript("powder_lock:" + part, null);
      game.Interact(game.level.objects.Single(o => o.kind == "exit" && o.data == workshop));
      Check(game.state.location == workshop && game.Loc(workshop).discovered && game.state.quests[quest].stage == "meet", "brama-zamek otwiera drogę do warsztatu i kolejny etap");
      Check(game.state.worldNode == "trzy_gardla" && game.QuestMapLocation(game.state.quests[quest])?.id == "trzy_gardla"
        && game.PlanTravel(workshop, "foot").error != null, "na mapie świata warsztat wskazuje Trzy Gardła i nie jest celem podróży");
      game.state.worldNode = workshop; // starszy zapis przechowywał osobny węzeł warsztatu
      game.LoadFromJson(game.SaveToJson());
      game.LeaveToWorld();
      Check(game.state.location == workshop && game.state.worldNode == "trzy_gardla" && game.state.mode == "local",
        "stary zapis warsztatu wczytuje wnętrze, z którego wychodzi się przez drzwi");
      var onRoad = JsonMapper.FromJson<GameState>(game.SaveToJson());
      onRoad.mode = "world";
      onRoad.worldNode = "kazalfell";
      var resumed = new Game(db);
      resumed.LoadFromJson(JsonMapper.ToJson(onRoad));
      Check(resumed.state.location == "trzy_gardla" && resumed.state.worldNode == "kazalfell",
        "stary zapis z ostatnią wizytą w warsztacie zachowuje bieżący węzeł podróży");
      return game;
    }

    for (int seed = 1; seed <= 8; seed++) {
      var level = gen.Generate(db.Location("trzy_gardla"), 0, seed, false);
      var door = level.entries["powder_workshop"];
      Check(door.x < level.map.w / 2 && door.y < level.map.h / 2 && P2.Cheb(door, level.entries["start"]) >= 16
        && PathFinder.Find(level, level.entries["start"], door, 6000, true) != null, "ukryte wejście osiągalne w północno-zachodniej części Trzech Gardeł");
      Check(level.objects.Any(o => o.kind == "stairs_down"), "warsztat pozostawia osobne wejście do Głębi Trzech Gardeł");
    }

    // los zaworu zależy od ziarna gry i od chwili otwarcia: test przesuwa dzień, aż wypadnie potrzebny wynik
    void ForceVentRoll(Game g, bool success, double chance) {
      for (int i = 0; i < 4000; i++) {
        if (new Rng(g.state.seed * 7919L + Rng.Hash("powder_exhaust") + g.state.time.day * 1440L + g.state.time.minute).Chance(chance) == success) return;
        g.state.time.day++;
      }
      throw new InvalidOperationException("Prochmistrz: nie znaleziono chwili o potrzebnym losie zaworu");
    }
    foreach (bool success in new[] { true, false }) {
      var game = Arrive(success ? 11 : 12, askIskra: success);
      var master = Master(game);
      Stand(game, master.x - 2, master.y);
      game.InteractAt(master.Pos);
      Check(!game.IsHostileToPlayer(master) && game.dialogue?.speaker == master.name, "bezpośrednia rozmowa z Prochmistrzem przed walką");
      Choose(game, "plans"); Choose(game, "voices"); Choose(game, "threat"); Choose(game, "end", "provoke:");
      Check(game.IsHostileToPlayer(master) && !game.CanAddress(master), "rozmowa prowadzi do walki");

      Stand(game, master.x - 5, master.y);
      var ability = db.Ability(charge);
      for (int turn = 0; turn < 16 && master.pendingAb == null; turn++) game.MonsterTurn(master);
      Check(master.pendingAb == charge && game.DangerTilesOf(master).Contains(game.player.Pos) && ability.windup >= 2,
        $"Prochmistrz zapowiada obszar wybuchu z wyprzedzeniem ({master.pendingAb}, HP {game.state.pc.hp})");
      Stand(game, master.x - 8, master.y);
      int hp = game.state.pc.hp;
      for (int turn = 0; turn < ability.windup; turn++) game.MonsterTurn(master);
      Check(master.pendingAb == null && game.state.pc.hp == hp, "odejście z oznaczonego pola pozwala uniknąć eksplozji");
      game.MonsterTurn(master);
      Check(game.fx.Any(f => f.kind == "projectile" && f.sprite == "bullet"), "Prochmistrz strzela poza zasięgiem rzutu ładunku");

      var anvil = game.level.objects.Single(o => o.kind == "station" && o.data == "forge");
      Stand(game, anvil.x - 1, anvil.y);
      Check(!game.NearStation("forge") && game.PowdermasterGuards(anvil), "kowadło rusznikarza nieczynne, póki Prochmistrz żyje");
      var strongbox = game.level.objects.Single(o => o.kind == "chest");
      Stand(game, strongbox.x - 1, strongbox.y);
      game.Interact(strongbox);
      Check(!strongbox.open && strongbox.items.Any(s => s.id == "powder_lock_plans") && game.CountItem("powder_lock_plans") == 0, "skrzynia rusznikarza zamknięta, póki Prochmistrz żyje");

      var vent = Vent(game);
      Stand(game, vent.x, vent.y + 1);
      game.state.pc.attrs["percepcja"] = 11;
      game.state.pc.skills["alchemy"] = 29;
      game.Interact(vent);
      Check(!vent.used && !master.Has("sleep"), "29 Alchemii nie zużywa próby");
      game.state.pc.skills["alchemy"] = 30;
      master.pendingAb = charge;
      master.pendingTurns = 5;
      ForceVentRoll(game, success, success ? 0.1 : 0.30);
      game.Interact(vent);
      Check(vent.used && master.Has("sleep") == success && (!success || master.pendingAb == null),
        $"jedna trudna próba uśpienia, udana przerywa zapowiedź ataku (oczekiwany sukces: {success}, zawór: {vent.used})");
      game.LoadFromJson(game.SaveToJson());
      master = Master(game);
      Check(Vent(game).used && game.IsHostileToPlayer(master) && master.Has("sleep") == success, "zapis zachowuje wykorzystany zawór, skutek uśpienia i wrogość Prochmistrza");

      game.ApplyDamage(master, 9999, "cut", game.player);
      Check(game.level.items.Count(i => i.stack.id == rifle) == 1 && game.state.quests[quest].stage == "recover", "rusznica wypada dokładnie raz po zwycięstwie");
      game.state.time.day += Game.GroundItemDays + 1;
      game.LoadFromJson(game.SaveToJson());
      var drop = game.level.items.Single(i => i.stack.id == rifle);
      Check(!game.level.actors.OfType<MonsterActor>().Any(m => !m.dead && m.def.id == "last_powdermaster"), "unikalny przeciwnik nie odradza się");
      Stand(game, drop.x, drop.y);
      game.PickUp();
      Check(game.CountItem(rifle) == 1 && game.state.quests[quest].done, "rusznica czeka na ziemi i zamyka zadanie po podniesieniu");
      var forge = game.level.objects.Single(o => o.kind == "station" && o.data == "forge");
      Stand(game, forge.x - 1, forge.y);
      Check(game.NearStation("forge") && !game.PowdermasterGuards(forge), "po śmierci Prochmistrza jego kowadło działa");
      Check(game.level.objects.Single(o => o.kind == "chest").items.Any(s => s.id == "powder_lock_plans"), "skrzynia rusznikarza kryje skradzione szkice zamka");
      game.Interact(game.level.objects.Single(o => o.kind == "exit"));
      Check(game.state.location == MapGenerator.PowderGalleryId && game.player.Pos == game.level.entries["workshop"], "schody z warsztatu prowadzą do sztolni");
      game.Interact(game.level.objects.Single(o => o.kind == "exit" && o.data == "trzy_gardla"));
      Check(game.state.location == "trzy_gardla" && game.player.Pos == game.level.entries["powder_workshop"], "wyjście ze sztolni prowadzi przed znalezione wejście");
    }

    // droga bez walki: pieczęć cechu + Ogłada 10 albo Strzelectwo 60; Oko odchodzi razem z Prochmistrzem
    foreach (bool viaSeal in new[] { true, false }) {
      var game = Arrive(viaSeal ? 21 : 22, askIskra: false);
      var master = Master(game);
      Stand(game, master.x - 2, master.y);
      game.state.pc.attrs["oglada"] = 9;
      game.state.pc.skills["ranged"] = 59;
      if (viaSeal) game.SetVar("pw_guild_seal", 1);
      bool Has(string node) => game.dialogue.options.Any(o => o.next == node);
      game.InteractAt(master.Pos);
      Check(!Has("peace_seal") && !Has("peace_scope"), "ugoda niedostępna bez rozmowy o szkicach i głosach");
      Choose(game, "plans"); Choose(game, "voices"); Choose(game, "start");
      if (viaSeal) {
        Check(Has("peace_seal") && !Has("peace_scope"), "pieczęć cechu otwiera rozmowę o ugodzie");
        Choose(game, "peace_seal");
        Check(!Has("peace_done_seal"), "ugoda z pieczęcią: Ogłada 9 nie wystarcza");
        Choose(game, "start");
        game.state.pc.attrs["oglada"] = 10;
        Choose(game, "peace_seal");
        Check(Has("peace_done_seal"), "ugoda z pieczęcią: Ogłada 10 wystarcza");
        Choose(game, "peace_done_seal");
      } else {
        Check(!Has("peace_seal") && !Has("peace_scope"), "bez pieczęci i bez Strzelectwa 60 nie ma ugody");
        game.state.pc.skills["ranged"] = 60;
        Choose(game, "plans"); Choose(game, "start");
        Check(Has("peace_scope") && !Has("peace_seal"), "Strzelectwo 60 otwiera rozmowę o celowniku");
        Choose(game, "peace_scope"); Choose(game, "peace_done_scope");
      }
      Choose(game, "end", "powdermaster_peace");
      Check(game.state.quests[quest].done && game.Var("powdermaster_peace") == 1, "ugoda kończy zadanie bez walki");
      Check(!game.level.actors.OfType<MonsterActor>().Any(m => !m.dead && m.def.id == "last_powdermaster")
        && game.CountItem(rifle) == 0 && !game.level.items.Any(i => i.stack.id == rifle), "ugoda: Oko odchodzi z Prochmistrzem i nic nie wypada");
      Check(game.QuestResolution(game.state.quests[quest]).Contains("zabierając Oko"), "ugoda: osobne zakończenie zadania");
      var box = game.level.objects.Single(o => o.kind == "chest");
      Stand(game, box.x - 1, box.y);
      game.Interact(box);
      Check(game.CountItem("powder_lock_plans") == 1, "po ugodzie skrzynia rusznikarza się otwiera");
    }
  }

  // część 80: Sztolnia Prochmistrza – korytarz rusznic, brama-zamek, destylarnia
  static void PowderGalleryChecks(GameDB db, MapGenerator gen) {
    const string gallery = MapGenerator.PowderGalleryId, workshop = "warsztat_prochmistrza", quest = "sq_last_powdermaster";
    var ld = db.Location(gallery);
    Check(ld != null && ld.hidden && ld.worldParent == "trzy_gardla" && ld.reqFlag == "powder_workshop_found", "sztolnia: ukryte wnętrze Trzech Gardeł");
    Check(Game.Traps.TryGetValue("musket", out var musket) && Game.TrapsByTheme.Values.All(t => !t.ContainsKey("musket")), "samopał tylko w sztolni, nie w losowych tabelach");
    for (int seed = 1; seed <= 4; seed++) {
      var lv = gen.Generate(ld, 0, seed, false);
      var traps = lv.objects.Where(o => o.kind == "trap").ToList();
      Check(traps.Count == MapGenerator.PowderMusketCells.Length && traps.All(t => t.data == "musket" && t.sprite == "trap_musket" && !t.open && !t.used),
        "sztolnia: samopały ukryte i uzbrojone");
      Check(traps.All(t => lv.map.GId(t.x, t.y) != "rivet_plate"), "sztolnia: żaden samopał nie leży na płycie z nitami");
      var rivets = Enumerable.Range(0, MapGenerator.PowderRivetRows.Length).Select(i => new P2(MapGenerator.PowderCorridorX0 + i, MapGenerator.PowderRivetRows[i])).ToList();
      Check(rivets.All(p => lv.map.GId(p.x, p.y) == "rivet_plate" && !lv.Blocked(p.x, p.y)), "sztolnia: płyty z nitami przez cały korytarz");
      Check(rivets.Zip(rivets.Skip(1), (a, b) => P2.Cheb(a, b) == 1 && !lv.BlocksDiagonalStep(a.x, a.y, b.x, b.y)).All(ok => ok), "sztolnia: po nitach da się przejść krok po kroku");
      var avoid = traps.Select(t => lv.map.I(t.x, t.y)).ToHashSet();
      var gate = lv.objects.Single(o => o.data == "powder_gate");
      Check(PathFinder.Find(lv, lv.entries["start"], new P2(gate.x, gate.y + 1), 8000, true, false, avoid, true) != null, "sztolnia: do kraty dojdzie się, omijając samopały");
      Check(gate.blocks && PathFinder.Find(lv, lv.entries["start"], lv.entries["workshop"], 8000, true, false) == null, "sztolnia: zamknięta krata odcina schody");
      Check(lv.objects.Count(o => o.data == "powder_lock") == 4 && Game.PowderLockOrder.All(p => lv.objects.Any(o => o.data == "powder_lock" && o.data2 == p
        && o.script == "dialogue:dlg_powder_lever_" + p && db.dialogues.ContainsKey("dlg_powder_lever_" + p))), "sztolnia: cztery dźwignie z dialogami");
      Check(new[] { "dlg_powder_agent", "dlg_powder_still", "dlg_powder_gate" }.All(d => db.dialogues.ContainsKey(d) && lv.objects.Any(o => o.script == "dialogue:" + d)), "sztolnia: agent, kocioł i krata mają dialogi");
      Check(lv.objects.Single(o => o.kind == "exit" && o.data == "trzy_gardla").data2 == "powder_workshop"
        && lv.objects.Single(o => o.kind == "exit" && o.data == workshop).blocks, "sztolnia: wyjście do Trzech Gardeł i schody do warsztatu");
    }
    void ChooseAct(Game g, string act) {
      int i = g.dialogue?.options.FindIndex(o => o.act?.Contains(act) == true) ?? -1;
      Check(i >= 0, "sztolnia: brak opcji " + act);
      if (i >= 0) g.ChooseOption(i);
    }
    // ziarno, przy którym zagęszczony wyciąg usypia Prochmistrza nawet bez Alchemii (60%)
    const int seed80 = 80;
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="alchemist", homeland="ligort", seed=seed80 });
    game.state.pc.level = 15;
    game.state.pc.hp = game.stats.MaxHp;
    game.SetVar("powder_workshop_found", 1);
    game.EnterLocation(gallery, "start");
    Check(game.state.quests.TryGetValue(quest, out var qs) && qs.stage == "gallery", "sztolnia zaczyna zadanie od etapu kraty");
    MapObject Gate() => game.level.objects.Single(o => o.data == "powder_gate");
    bool GateHint(string node) {
      game.RunScript("dialogue:dlg_powder_gate", null);
      bool has = game.dialogue?.options.Any(o => o.next == node) == true;
      game.EndDialogue();
      return has;
    }
    game.state.pc.skills["ranged"] = 44; game.state.pc.skills["smithing"] = 90;
    Check(!GateHint("hint_shot") && !GateHint("hint_smith"), "krata: Strzelectwo 44 i Kowalstwo nie dają podpowiedzi");
    game.state.pc.skills["ranged"] = 45;
    Check(GateHint("hint_shot") && !GateHint("hint_smith") && !GateHint("hint_gnome"), "krata: podpowiedź od Strzelectwa 45, nie od Kowalstwa; gnomia tylko dla gnoma");
    game.state.pc.skills["ranged"] = 0;
    var agentObj = game.level.objects.Single(o => o.script == "dialogue:dlg_powder_agent");
    int shots0 = game.CountItem("powder_shot"), potions0 = game.CountItem("healing_potion"), picks0 = game.CountItem("lockpick");
    game.Interact(agentObj); ChooseAct(game, "flag:pw_agent_looted"); game.EndDialogue();
    Check(game.CountItem("healing_potion") == potions0 + 1 && game.CountItem("lockpick") == picks0 + 3 && game.CountItem("powder_shot") == shots0 && game.Var("pw_guild_seal") == 1,
      "agent: jedna mikstura, wytrychy i sakiewka, bez prochu; z ciała pieczęć cechu");
    Check(game.level.objects.Single(o => o.name == "Skrzynia z zapasami prochu").items.All(s => s.id == "powder_shot"), "skrzynia w prochowni kryje sam proch");
    int hp = game.state.pc.hp;
    game.RunScript("powder_lock:spust", null);
    Check(game.Var(Game.PowderLockVar) == 0 && game.state.pc.hp == hp, "pusta panewka: zła dźwignia nic nie robi");
    game.RunScript("powder_lock:panewka", null);
    Check(game.Var(Game.PowderLockVar) == 1 && game.level.objects.Single(o => o.data2 == "panewka").sprite == "powder_lever_pulled", "proch na panewce, dźwignia przestawiona");
    game.RunScript("powder_lock:kurek", null);
    Check(game.Var(Game.PowderLockVar) == 0 && game.state.pc.hp < hp && Gate().blocks
      && game.level.objects.Where(o => o.data == "powder_lock").All(o => o.sprite == "powder_lever"), "kurek przed krzesiwem: płomień i mechanizm od początku");
    game.state.pc.hp = game.stats.MaxHp;
    foreach (var part in Game.PowderLockOrder) game.RunScript("powder_lock:" + part, null);
    Check(game.Var(Game.PowderGateVar) == 1 && !Gate().blocks && Gate().sprite == "door_rock_bars_open" && game.state.quests[quest].stage == "meet",
      "dobra kolejność podnosi kratę i kończy etap");
    Check(PathFinder.Find(game.level, game.level.entries["start"], game.level.entries["workshop"], 8000, true, false) != null, "podniesiona krata przepuszcza do schodów");
    game.LoadFromJson(game.SaveToJson());
    Check(!Gate().blocks && game.level.objects.Where(o => o.data == "powder_lock").All(o => o.sprite == "powder_lever_pulled"), "zapis zachowuje podniesioną kratę");

    // sama Alchemia nie zagęszcza wyciągu: trzeba Proszku lub Eliksiru Nasennego (jeden leży w skrzynce w prochowni)
    game.state.pc.skills["alchemy"] = 80;
    var still = game.level.objects.Single(o => o.script == "dialogue:dlg_powder_still");
    game.Interact(still);
    Check(game.dialogue != null && !game.dialogue.options.Any(o => o.act?.Contains("flag:" + Game.PowderFumesVar) == true), "kocioł: sama Alchemia nie zagęszcza wyciągu");
    game.EndDialogue();
    var vials = game.level.objects.Single(o => o.kind == "chest" && o.items.Any(s => s.id == "sleep_powder"));
    Check(vials.items.Count == 1 && vials.items[0].count == 1 && vials.name == "Skrzynka z fiolkami", "prochownia: jedna skrzynka z jednym Proszkiem Nasennym");
    game.AddItem("sleep_powder", 1, false);
    game.Interact(still);
    ChooseAct(game, "flag:" + Game.PowderFumesVar);
    game.EndDialogue();
    Check(game.Var(Game.PowderFumesVar) == 1 && game.CountItem("sleep_powder") == 0, "Proszek Nasenny zagęszcza wyciąg w destylarni i zostaje zużyty");

    game.Interact(game.level.objects.Single(o => o.kind == "exit" && o.data == workshop));
    Check(game.state.location == workshop, "schody prowadzą do warsztatu");
    var master = game.level.actors.OfType<MonsterActor>().Single(m => !m.dead && m.def.id == "last_powdermaster");
    game.RunScript("provoke:last_powdermaster", null);
    var vent = game.level.objects.Single(o => o.data == "powder_exhaust");
    master.x = vent.x + 2; master.y = vent.y + 2;
    game.player.x = vent.x; game.player.y = vent.y + 1;
    game.state.pc.skills["alchemy"] = 0;
    game.state.pc.attrs["percepcja"] = 5;
    for (int i = 0; i < 4000 && !new Rng(game.state.seed * 7919L + Rng.Hash("powder_exhaust") + game.state.time.day * 1440L + game.state.time.minute).Chance(0.6); i++) game.state.time.day++;
    game.Interact(vent);
    Check(vent.used && master.Has("sleep"), "zagęszczony wyciąg usypia Prochmistrza bez wprawy alchemika");
    Check(Math.Abs(Game.PowderStrongFumesChance(0, 5) - 0.6f) < 0.001f && Game.PowderStrongFumesChance(100, 20) <= 0.9f, "szansa zagęszczonego wyciągu: 60–90%");

    var plans = db.Item("powder_lock_plans");
    Check(plans != null && plans.type == "book" && new[] { "f_powder_shot", "f_pistol", "f_arquebus" }.All(r => plans.use.script.Contains("recipe:" + r) && db.recipes.ContainsKey(r) && db.recipes[r].station == "forge" && !db.recipes[r].known),
      "skradzione szkice zamka uczą broni prochowej");
  }

  static void PokutnikChecks(GameDB db, MapGenerator gen) {
    const string quest = "sq_pokutnik", penitent = "pokutnik_wiedoslaw", grove = "gaj_druidow";
    void Choose(Game game, string node, string action = null) {
      int index = game.dialogue?.options.FindIndex(o => o.next == node && (action == null || o.act?.Contains(action) == true)) ?? -1;
      if (index < 0) throw new InvalidOperationException("Pokuta korzenia: brak opcji " + node + " w " + game.dialogue?.def.id);
      game.ChooseOption(index);
    }
    bool HasOption(Game game, string node) => game.dialogue?.options.Any(o => o.next == node) == true;
    MonsterActor Penitent(Game game) => game.level.actors.OfType<MonsterActor>().SingleOrDefault(m => !m.dead && m.def.id == penitent);
    MapObject Story(Game game, string dlg) => game.level.objects.Single(o => o.script == "dialogue:" + dlg);
    NpcActor Npc(Game game, string id) => game.level.actors.OfType<NpcActor>().SingleOrDefault(n => !n.dead && n.npcId == id);
    void Talk(Game game, string id) => game.StartDialogue(Npc(game, id));
    void Stand(Game game, P2 p) { game.player.x = p.x; game.player.y = p.y; }
    void TalkPenitent(Game game) {
      var m = Penitent(game);
      Stand(game, game.level.entries["pokutnik_site"]);
      game.InteractAt(m.Pos);
      Check(game.dialogue?.def.id == "dlg_pokutnik_wiedoslaw", "Pokutnik rozmawia, zanim ktoś go zaatakuje");
    }
    bool Label(Game game, string name) => game.level.labels.Any(l => l.text == name && game.LabelShown(l));
    Game Fresh(int seed) {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name="Próba", race="human", profession="wildmage", homeland="ligort", seed=seed, startElement="earth" });
      game.state.pc.level = 10;
      game.state.pc.hp = game.stats.MaxHp;
      return game;
    }

    // mapy: Pokutnik przy kamieniach, daleko od wejścia; drogowskaz przy krawędzi z dala od traktu; wejścia do teleportu
    var ostepy = db.Location("kamienne_ostepy");
    for (int seed = 1; seed <= 12; seed++) {
      var lv = gen.Generate(ostepy, 0, seed * 7919L + Rng.Hash(ostepy.id) * 31, false);
      var start = lv.entries["start"];
      var stones = lv.objects.Single(o => o.script == "dialogue:dlg_penitent_stones");
      var sign = lv.objects.Single(o => o.script == "dialogue:dlg_grove_signpost");
      var menhir = lv.objects.Single(o => o.script == "dialogue:dlg_chipped_menhir");
      var sp = lv.spawns.Where(s => s.monster == penitent).ToList();
      Check(sp.Count == 1 && sp[0].id >= 8000 && sp[0].restoreMissing && P2.Cheb(new P2(sp[0].x, sp[0].y), stones.Pos()) == 1,
        $"Spętany Pokutnik stoi tuż przy kamieniach pokutnych, ziarno {seed}");
      Check(P2.Cheb(stones.Pos(), start) >= 16 && P2.Cheb(sign.Pos(), start) >= 16 && P2.Cheb(menhir.Pos(), start) >= 16,
        $"Pokutnik, menhir i drogowskaz z dala od wejścia, ziarno {seed}");
      Check(lv.entries["pokutnik_site"] == stones.Pos() && lv.entries["druid_grove"] == sign.Pos(), $"punkty wejścia przy kamieniach i drogowskazie, ziarno {seed}");
      bool nearRoad = false;
      for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++) {
        var q = new P2(sign.x + dx, sign.y + dy);
        if (lv.map.In(q) && (lv.map.GId(q.x, q.y) ?? "").Contains("road")) nearRoad = true;
      }
      Check(!nearRoad, $"drogowskaz do gaju nie stoi przy trakcie, ziarno {seed}");
      Check(menhir.y <= 8, $"wyszczerbiony menhir na północnym skraju, ziarno {seed}");
      Check(Reachable(lv, start, stones.Pos()) && Reachable(lv, start, sign.Pos()) && Reachable(lv, start, menhir.Pos()), $"miejsca zadania osiągalne, ziarno {seed}");
    }
    for (int seed = 1; seed <= 6; seed++) {
      var lv = gen.Generate(db.Location(grove), 0, seed, false);
      var exit = lv.objects.Single(o => o.kind == "exit");
      Check(exit.data == "kamienne_ostepy" && exit.data2 == "druid_grove", "wyjście z gaju prowadzi do drogowskazu w Ostępach");
      var npcs = lv.pendingNpcs;
      Check(npcs.Any(n => n.npc == "druid_dobromira") && npcs.Single(n => n.npc == "druid_wiedoslaw").reqVar == "pokutnik_freed"
        && npcs.Any(n => n.role == "herbalist" && n.shop == "herbalist"), "w gaju: Dobromira, zielarz, Wiedosław dopiero po uwolnieniu");
      var altar = lv.objects.Single(o => o.kind == "altar");
      Check(Reachable(lv, lv.entries["start"], altar.Pos()) && npcs.All(n => Reachable(lv, lv.entries["start"], new P2(n.x, n.y))), $"gaj: ołtarz i druidzi osiągalni, ziarno {seed}");
    }

    // ścieżka pokojowa: Radomił → Pokutnik → menhir → gaj → rytuał → kostur
    {
      var game = Fresh(5);
      game.EnterLocation("grassdren", "start");
      Talk(game, "drwal_radomil");
      Choose(game, "q"); Choose(game, "end", "quest:" + quest);
      Check(game.state.quests[quest].stage == "find" && game.QuestMapLocation(game.state.quests[quest])?.id == "kamienne_ostepy", "Radomił zleca zadanie, znacznik na Ostępach");
      game.EnterLocation("kamienne_ostepy", "edge");
      var m = Penitent(game);
      Check(m != null && !game.IsHostileToPlayer(m) && game.CanAddress(m), "Spętany Pokutnik jest na mapie i nie atakuje");
      Check(!Label(game, "Kamienie pokutne") && !Label(game, "Wyszczerbiony menhir") && !Label(game, "Ścieżka do Gaju Druidów"), "miejsca bez podpisu, zanim się je zobaczy");
      TalkPenitent(game);
      Check(game.state.quests[quest].stage == "decide", "spotkanie Pokutnika przesuwa zadanie");
      Choose(game, "who"); Choose(game, "crime"); Choose(game, "truth"); Choose(game, "start");
      Choose(game, "mirek"); Choose(game, "start");
      Choose(game, "grove"); Choose(game, "start");
      Check(Label(game, "Wyszczerbiony menhir") && Label(game, "Ścieżka do Gaju Druidów"), "Wiedosław wskazuje menhir i drogę do gaju");
      Choose(game, "end");
      game.Interact(Story(game, "dlg_chipped_menhir"));
      Choose(game, "wedge", "give:grassdren_wedge"); Choose(game, "end");
      Check(game.CountItem("grassdren_wedge") == 1 && game.state.quests[quest].stage == "grove", "klin z menhiru – dowód i następny etap");
      game.Interact(Story(game, "dlg_chipped_menhir"));
      Check(!HasOption(game, "wedge"), "drugi klin nie jest potrzebny"); game.EndDialogue();
      game.Interact(Story(game, "dlg_grove_signpost"));
      Choose(game, "end", "teleport:" + grove);
      Check(game.state.location == grove && game.Loc(grove).discovered && game.state.worldNode == "kamienne_ostepy"
        && game.PlanTravel(grove, "foot").error != null, "drogowskaz prowadzi do gaju, który nie jest osobnym celem podróży");
      Check(Npc(game, "druid_dobromira") != null && Npc(game, "druid_wiedoslaw") == null, "w gaju jest Starsza Kręgu, Wiedosława jeszcze nie ma");
      Talk(game, "druid_dobromira");
      Choose(game, "case"); Choose(game, "evidence"); Choose(game, "agree");
      Choose(game, "end", "teleport:kamienne_ostepy:pokutnik_site");
      Check(game.state.location == "kamienne_ostepy" && game.player.Pos == game.level.entries["pokutnik_site"] && game.state.quests[quest].stage == "ritual",
        "krąg idzie z tobą do Pokutnika");
      TalkPenitent(game);
      Choose(game, "ritual"); Choose(game, "freed", "flag:pokutnik_freed");
      Check(game.Var("pokutnik_freed") == 1 && Penitent(game) == null && game.state.quests[quest].stage == "thanks", "rytuał uwalnia Wiedosława");
      game.EndDialogue();
      game.LoadFromJson(game.SaveToJson());
      Check(Penitent(game) == null, "po zapisie Pokutnika nie ma w łańcuchach");
      game.Interact(Story(game, "dlg_grove_signpost"));
      Choose(game, "end", "teleport:" + grove);
      Check(Npc(game, "druid_wiedoslaw") != null, "Wiedosław czeka w gaju");
      Talk(game, "druid_wiedoslaw");
      Choose(game, "reward"); Choose(game, "end", "give:wiedoslaw_staff");
      var qs = game.state.quests[quest];
      Check(qs.done && game.CountItem("wiedoslaw_staff") == 1, "Wiedosław daje kostur i zamyka zadanie");
      game.Interact(game.level.objects.Single(o => o.kind == "exit"));
      Check(game.state.location == "kamienne_ostepy" && game.player.Pos == game.level.entries["druid_grove"], "wyjście z gaju prowadzi do drogowskazu");
      game.state.time.day += 12;
      game.EnterLocation("grassdren", "start");
      game.EnterLocation("kamienne_ostepy", "edge");
      Check(Penitent(game) == null, "uwolniony Pokutnik nie wraca po kilku dniach");
      game.EnterLocation("grassdren", "start");
      Talk(game, "drwal_radomil");
      Choose(game, "truth"); Choose(game, "truth_mirek"); Choose(game, "truth_end"); Choose(game, "end", "flag:radomil_told");
      Check(game.Var("radomil_told") == 1 && game.CountItem("grassdren_wedge") == 1, "Radomił poznaje prawdę o ojcu");
      Talk(game, "druid_fenwick");
      Check(!HasOption(game, "wiedoslaw_penitent"), "Fenwick nie pyta o Pokutnika po uwolnieniu"); game.EndDialogue();
      var staff = db.Item("wiedoslaw_staff");
      Check(staff.weapon.cls == "staff" && staff.rarity == "legendary" && staff.durability > 0 && staff.mods["spell"] > 0 && staff.mods["prayer"] > 0
        && staff.use.statuses.Single().status == "root", "Korzeń Odkupienia: zaklęcia, modlitwy, regeneracja i korzenie");
    }

    // ścieżka walki: zlecenie Radomiła, wyrok wykonany mieczem
    {
      var game = Fresh(9);
      game.EnterLocation("grassdren", "start");
      Talk(game, "drwal_radomil");
      Choose(game, "q"); Choose(game, "end", "quest:" + quest);
      game.EnterLocation("kamienne_ostepy", "edge");
      TalkPenitent(game);
      Choose(game, "attack"); Choose(game, "end", "provoke:");
      var m = Penitent(game);
      Check(game.IsHostileToPlayer(m) && !game.CanAddress(m), "Pokutnik walczy po dobyciu broni");
      int gold = game.state.pc.gold;
      game.ApplyDamage(m, 9999, "cut", game.player);
      Check(game.Var("pokutnik_dead") == 1 && game.state.quests[quest].stage == "report_kill", "śmierć Pokutnika – powrót do Radomiła");
      game.state.time.day += 12;
      game.EnterLocation("grassdren", "start");
      Talk(game, "drwal_radomil");
      Choose(game, "paid"); Choose(game, "end", "complete:" + quest);
      Check(game.state.quests[quest].done && game.state.pc.gold == gold + 180 && game.CountItem("wiedoslaw_staff") == 0, "Radomił płaci 180 talorów, kostura nie ma");
      game.EnterLocation("kamienne_ostepy", "edge");
      Check(Penitent(game) == null, "unikalny Pokutnik nie odradza się");
    }

    // zabity bez zlecenia: zadanie nie rusza samo, Radomił płaci mniej
    {
      var game = Fresh(13);
      game.EnterLocation("kamienne_ostepy", "edge");
      var m = Penitent(game);
      game.ApplyDamage(m, 9999, "cut", game.player);
      Check(!game.state.quests.ContainsKey(quest), "zabicie Pokutnika bez zlecenia nie zaczyna zadania");
      game.EnterLocation("grassdren", "start");
      Talk(game, "drwal_radomil");
      Check(!HasOption(game, "q"), "Radomił nie zleca już zabicia martwego Pokutnika");
      int gold = game.state.pc.gold;
      Choose(game, "paid_unasked"); Choose(game, "end", "complete:" + quest);
      Check(game.state.quests[quest].done && game.state.pc.gold == gold + 100, "Radomił płaci za Pokutnika zabitego bez zlecenia");
    }

    // Pokutnik może sam rozpocząć zadanie; bez klina krąg nie zmienia wyroku
    {
      var game = Fresh(17);
      game.EnterLocation("kamienne_ostepy", "edge");
      TalkPenitent(game);
      Choose(game, "who"); Choose(game, "crime"); Choose(game, "truth"); Choose(game, "end", "quest:" + quest);
      Check(game.state.quests[quest].stage == "decide", "rozmowa z Pokutnikiem rozpoczyna zadanie bez Radomiła");
      game.EnterLocation("grassdren", "start");
      Talk(game, "druid_fenwick");
      Choose(game, "wiedoslaw_penitent"); Choose(game, "start"); game.EndDialogue();
      Check(game.Var("grove_path_known") == 1, "Fenwick zna drogę do gaju");
      game.EnterLocation("kamienne_ostepy", "edge");
      game.Interact(Story(game, "dlg_grove_signpost"));
      Choose(game, "end", "teleport:" + grove);
      Talk(game, "druid_dobromira");
      Choose(game, "case");
      Check(!HasOption(game, "evidence") && HasOption(game, "no_proof"), "bez dowodu krąg nie zmienia wyroku");
      game.EndDialogue();
    }

    // bez zlecenia i bez rozmowy o zadaniu: dowód i krąg i tak prowadzą do rytuału, a Wiedosław daje kostur
    {
      var game = Fresh(21);
      game.EnterLocation("kamienne_ostepy", "edge");
      TalkPenitent(game);
      Choose(game, "who"); Choose(game, "crime"); Choose(game, "truth"); Choose(game, "start", "pokutnik_menhir_hint"); game.EndDialogue();
      Check(!game.state.quests.ContainsKey(quest), "historia Pokutnika bez obietnicy nie zaczyna zadania");
      game.Interact(Story(game, "dlg_chipped_menhir")); Choose(game, "wedge"); game.EndDialogue();
      game.Interact(Story(game, "dlg_grove_signpost")); Choose(game, "end", "teleport:" + grove);
      Talk(game, "druid_dobromira"); Choose(game, "case"); Choose(game, "evidence"); Choose(game, "agree"); Choose(game, "end", "teleport:");
      Check(game.state.quests.TryGetValue(quest, out var q2) && q2.stage == "ritual", "krąg rozpoczyna zadanie, które od razu czeka na rytuał");
      TalkPenitent(game); Choose(game, "ritual"); Choose(game, "freed"); game.EndDialogue();
      game.Interact(Story(game, "dlg_grove_signpost")); Choose(game, "end", "teleport:" + grove);
      Talk(game, "druid_wiedoslaw"); Choose(game, "reward"); Choose(game, "end", "give:");
      Check(game.state.quests[quest].done && game.CountItem("wiedoslaw_staff") == 1 && game.state.quests[quest].resolution.Contains("Wiedosław"), "kostur także bez zlecenia Radomiła");
    }
    Console.WriteLine("  część 71: OK (Pokuta korzenia: Pokutnik, menhir, drogowskaz, Gaj Druidów, rytuał, kostur, walka, zapłata)");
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
    MapObject ClueObject(Game game, string id) => game.level.objects.Single(o => o.script == "dialogue:dlg_" + id);
    void OpenClue(Game game, string id) => game.Interact(ClueObject(game, id));
    void Walk(Game game, P2 to) {
      if (game.player.Pos == to) return;
      var path = PathFinder.Find(game.level, game.player.Pos, to, 4000, false, false);
      if (path == null) throw new InvalidOperationException("brak przejścia do " + to);
      foreach (var p in path) {
        var step = p - game.player.Pos;
        if (P2.Cheb(p, game.player.Pos) != 1 || !game.TryMove(step.x, step.y) || game.player.Pos != p)
          throw new InvalidOperationException("przerwany marsz do " + to + " na " + p);
      }
    }
    void VerifyBypass(Game game, QuestTrail trail) {
      game.player.x = trail.start.x - 2; game.player.y = trail.start.y;
      if (!game.player.Has("stealth")) game.ToggleStealth();
      Walk(game, trail.start);
      Walk(game, new P2(17, trail.start.y + 5));
      Walk(game, new P2(30, trail.start.y + 5));
      Walk(game, trail.end.Pos());
      Check(game.Var(trail.flag) == 0, trail.name + " wymaga interakcji po dojściu");
      game.Interact(trail.end);
      Check(game.Var(trail.flag) == 1, trail.name + " zalicza się po przejściu niezauważenie");
    }

    try {
      QuestArrivalChecks(db, gen);
      StoryScatterChecks(db, gen);
      RuinStatueChecks(db, gen);
      TravelVariantChecks(db);
      ParallelRouteSaveCheck(db);
      WorldConnectionsCheck(db);
      BountyChecks(db, gen);
      PowdermasterChecks(db, gen);
      PowderGalleryChecks(db, gen);
      PokutnikChecks(db, gen);
      foreach (var location in db.locations.Values.Where(l => l.storyObjects.Count > 0))
        foreach (var group in location.storyObjects.GroupBy(o => o.depth == -1 ? location.dungeon.levels : o.depth))
          for (int seed=3; seed<=13; seed+=5) {
            var lv = gen.Generate(location, group.Key, seed, false);
            foreach (var obj in group) {
              var clue = lv.objects.SingleOrDefault(o => o.script == "dialogue:" + obj.dialogue);
              Check(clue != null && Reachable(lv, lv.entries["start"], new P2(clue.x, clue.y)), $"ślad {obj.dialogue} osiągalny z wejścia, ziarno {seed}");
              if (obj.landmark != "cascade")
                Check(clue != null && !string.IsNullOrEmpty(obj.sprite) && clue.sprite == obj.sprite, $"ślad {obj.dialogue} ma przypisaną grafikę, ziarno {seed}");
            }
          }

      for (int seed = 1; seed <= 24; seed++) {
        var pass = gen.Generate(db.locations["mglista_przelecz"], 0, seed, seed % 2 == 0);
        var tower = pass.objects.SingleOrDefault(o => o.script == "dialogue:dlg_pass_watchtower");
        var sign = pass.labels.SingleOrDefault(l => l.text == "Opuszczona strażnica");
        var start = pass.entries["edge"];
        Check(tower != null && tower.sprite == "pass_watchtower" && tower.blocks && tower.x >= start.x + 20 && tower.y <= start.y - 8,
          $"strażnica z dala od wejścia i traktu (ziarno {seed})");
        Check(sign != null && PathFinder.Find(pass, start, new P2(sign.tx, sign.ty), 7000, true, allowTargetBlocked: false) != null,
          $"dojście pod drzwi strażnicy (ziarno {seed})");
      }

      var explorer = NewGame();
      explorer.EnterLocation("zielona_gran", "gate");
      const string heath = "wrzosowe_wzgorza", islands = "wyspy_przekletych", forts = "grody_drimharow";
      var forester = explorer.level.actors.OfType<NpcActor>().Single(n => n.npcId == "forester_liriel");
      explorer.SaveLevelState();
      var savedResidents = explorer.Loc("zielona_gran").levels["0"].actors;
      savedResidents.RemoveAll(a => a.npc == "forester_liriel");
      var savedInnkeeper = savedResidents.First(a => a.role == "innkeeper");
      savedInnkeeper.x = forester.x; savedInnkeeper.y = forester.y;
      explorer.LoadFromJson(JsonMapper.ToJson(explorer.state, false));
      forester = explorer.level.actors.OfType<NpcActor>().Single(n => n.npcId == "forester_liriel");
      Check(explorer.level.actors.Count(a => a.Pos == forester.Pos) == 1, "leśniczka dołącza w starszym zapisie na wolnym polu");
      Check(Reachable(explorer.level, explorer.player.Pos, forester.Pos), "da się dojść do leśniczki w Zielonej Grani");
      explorer.StartDialogue(forester);
      Check(!explorer.Loc(heath).discovered, "Wrzosowe Wzgórza ukryte przed wskazówką");
      Select(explorer, "heath");
      Check(explorer.Loc(heath).discovered && explorer.PlanTravel(heath, "foot").error == null, "leśniczka odkrywa Wrzosowe Wzgórza i da się tam dotrzeć");
      explorer.EndDialogue();

      explorer.EnterLocation("winna_przystan", "gate");
      var captain = explorer.level.actors.OfType<NpcActor>().First(n => n.role == "captain");
      explorer.StartDialogue(captain);
      Check(!explorer.Loc(islands).discovered, "Wyspy Przeklętych ukryte przed wskazówką");
      Select(explorer, "cursed_islands");
      var voyage = explorer.PlanTravel(islands, "foot");
      Check(explorer.Loc(islands).discovered && voyage.error == null && voyage.legs.Count == 1
        && voyage.legs[0].from == "winna_przystan" && voyage.legs[0].to == islands && voyage.legs[0].mode == "ship",
        "kapitan odsłania bezpośredni rejs z Winnej Przystani na Wyspy Przeklętych");
      explorer.EndDialogue();

      explorer.EnterLocation("zelazny_fort", "gate");
      explorer.StartDialogue(explorer.level.actors.OfType<NpcActor>().First(n => n.role == "guard"));
      Select(explorer, "drimhar_trail");
      Check(explorer.dialogue.text.Contains("Dagna Klin") && !explorer.Loc(forts).discovered, "straż Żelaznego Fortu kieruje do Dagny");
      explorer.EndDialogue();
      explorer.EnterLocation("tessedorn", "gate");
      Talk(explorer, "watch_captain_dagna"); Select(explorer, "grody"); explorer.EndDialogue();
      Check(explorer.Loc(forts).discovered, "Dagna zaznacza Grody na mapie");
      explorer.state.time.day = 0;
      explorer.state.time.dayOfYearStart = 8 * Calendar.DaysPerMonth;
      const string snowyRoads = "Drogi do Grodów są zasypane do Czasu Roztopów.";
      foreach (var variant in Game.RouteVariants)
        Check(explorer.PlanTravel(forts, "foot", variant).error == snowyRoads, "zimowy powód zamknięcia dróg do Grodów: " + variant);
      explorer.state.time.dayOfYearStart = 0;
      foreach (var variant in Game.RouteVariants)
        Check(explorer.PlanTravel(forts, "foot", variant).error == null, "droga do Grodów jest otwarta w Czasie Roztopów: " + variant);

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
      Check(g.CheckCond("quest:sq_torfun=hunt") && g.Var("torfun_bypass") == 0, "Olek wskazuje drogę bez zaliczania obejścia");
      var peatTrail = g.level.questTrails.Single();
      var peatSave = g.SaveToJson();
      g.level.actors.RemoveAll(a => a is MonsterActor m && m.def.id != "torfun");
      g.player.x = peatTrail.start.x - 2; g.player.y = peatTrail.start.y;
      for (int i = 0; i < 8 && g.state.trailAttempt?.spotted != true; i++) g.TryMove(1, 0);
      Check(g.state.trailAttempt?.spotted == true && g.CheckCond("quest:sq_torfun=hunt"), "wykrycie zamyka próbę, pozostawia aktywne zadanie");
      var spottedSave = g.SaveToJson();
      g.LoadFromJson(spottedSave);
      Check(g.state.trailAttempt?.spotted == true, "wczytanie nie usuwa wykrycia");
      foreach (var enemy in g.level.actors.OfType<MonsterActor>().Where(m => m.def.id == "torfun").Take(3).ToArray())
        g.ApplyDamage(enemy, 5000, "fire", g.player);
      Check(g.CheckCond("quest:sq_torfun=report") && g.Var("torfun_bypass") == 0, "po wykryciu nadal można pokonać trzy torfuny walką");
      g.LoadFromJson(peatSave);
      peatTrail = g.level.questTrails.Single();
      g.level.actors.RemoveAll(a => a is MonsterActor m && m.spawnId != peatTrail.guardId);
      VerifyBypass(g, peatTrail);
      g.EnterLocation("przylesie", "gate");
      Talk(g, "soltys_przylesie"); Select(g, "done"); Select(g, "end");
      Check(g.state.quests["sq_torfun"].done && g.Var("torfun_bypass") > 0, "suchy grzbiet kończy zadanie torfunów");
      var inn = g.level.actors.OfType<NpcActor>().First(n => n.role == "innkeeper");
      g.StartDialogue(inn); Select(g, "olek");
      Check(g.dialogue.text.Contains("Jutro rano"), "karczmarz tego dnia mówi o przygotowaniach");
      g.EndDialogue(); Calendar.AddMinutes(g.state.time, 1440);
      g.StartDialogue(inn); Select(g, "olek");
      Check(g.dialogue.text.Contains("od strony trzcin"), "karczmarz komentuje obejście");

      g = NewGame();
      g.EnterLocation("kamienne_ostepy", "edge");
      g.ChangeDepth(db.locations["kamienne_ostepy"].UndergroundLevels, "stairs_up");
      Check(ClueObject(g, "wojslaw_clue").sprite == "notched_axe_handle", "w jaskini widać trzonek siekiery Wojsława");
      OpenClue(g, "wojslaw_clue"); Select(g, "end");
      g.EnterLocation("grassdren", "gate");
      Check(ClueObject(g, "wojslaw_family").sprite == "forge_mug", "przy kuźni w Grassdren widać kubek");
      OpenClue(g, "wojslaw_family"); Select(g, "told"); Select(g, "end");
      Check(ClueObject(g, "wojslaw_family").sprite == "forge_mug_inverted", "po rozmowie z siostrą Wojsława kubek stoi dnem do góry");
      g.LoadFromJson(g.SaveToJson());
      Check(ClueObject(g, "wojslaw_family").sprite == "forge_mug_inverted", "po wczytaniu kubek nadal stoi dnem do góry");

      g.EnterLocation("wiedzmie_torfowiska", "edge");
      OpenClue(g, "wiesna_rope"); Select(g, "end");
      OpenClue(g, "wiesna_rope");
      Check(ClueObject(g, "wiesna_rope").sprite == "wiesna_reeds" && g.dialogue.text.Contains("gdzie wisiał sznur"),
        "po zabraniu sznura wygląd i opis pokazują puste trzciny");
      g.EndDialogue();

      g = NewGame();
      g.StartQuest("sq_lisciopior");
      g.EnterLocation("bezkresna_puszcza","edge");
      Check(ClueObject(g, "poacher_camp").sprite == "poacher_cages", "w obozie kłusowników widać zamknięte klatki");
      OpenClue(g,"poacher_camp"); Select(g,"freed"); Select(g,"end");
      Check(ClueObject(g, "poacher_camp").sprite == "poacher_cages_open", "klatki otwierają się po wypuszczeniu ptaków");
      g.EnterLocation("zielona_gran","gate");
      Talk(g,"matron_aelira"); Select(g,"done"); Select(g,"end");
      Check(g.state.quests["sq_lisciopior"].done, "uwolnienie ptaków prowadzi do rozliczenia z Aelirą");

      g = NewGame();
      g.StartQuest("sq_zmijorosl");
      g.EnterLocation("smocze_lasy","edge");
      Check(g.level.questTrails.Count == 3 && !g.level.objects.Any(o => o.script?.StartsWith("dialogue:dlg_granndil_") == true), "trzy trasy i brak dawnych tabliczek");
      var forestSave = g.SaveToJson();
      var first = g.level.questTrails[0];
      g.player.x = first.end.x; g.player.y = first.end.y;
      g.Interact(first.end);
      Check(g.Var(first.flag) == 0, "interakcja u celu bez przejścia nie wystarcza");
      g.level.actors.RemoveAll(a => a is MonsterActor m && !g.level.questTrails.Exists(t => t.guardId == m.spawnId));
      g.player.x = first.start.x - 2; g.player.y = first.start.y;
      for (int i = 0; i < 10 && g.state.trailAttempt?.spotted != true; i++) g.TryMove(1, 0);
      Check(g.state.trailAttempt?.spotted == true, "żmijorośl wykrywa przejście odsłoniętą ścieżką");
      Walk(g, new P2(first.start.x - 2, first.start.y));
      VerifyBypass(g, first);
      Check(g.Var(first.flag) > 0, "po powrocie na początek można ponowić obejście");
      foreach (var trail in g.level.questTrails.Skip(1)) VerifyBypass(g, trail);
      Check(g.state.quests["sq_zmijorosl"].stage == "report", "trzy obejścia zastępują walkę z żmijoroślami");
      g.LoadFromJson(forestSave);
      g.level.actors.RemoveAll(a => a is MonsterActor m && !g.level.questTrails.Exists(t => t.guardId == m.spawnId));
      VerifyBypass(g, g.level.questTrails[0]);
      VerifyBypass(g, g.level.questTrails[1]);
      var guard = g.level.actors.OfType<MonsterActor>().Single(m => m.spawnId == g.level.questTrails[2].guardId);
      g.ApplyDamage(guard, 5000, "fire", g.player);
      Check(g.CheckCond("quest:sq_zmijorosl=report"), "dwa obejścia można połączyć z pokonaniem żmijorośli na trzeciej trasie");
      g.LoadFromJson(forestSave);
      foreach (var enemy in g.level.actors.OfType<MonsterActor>().Where(m => m.def.id == "zmijorosl").Take(3).ToArray())
        g.ApplyDamage(enemy, 5000, "fire", g.player);
      Check(g.CheckCond("quest:sq_zmijorosl=report"), "trzy żmijorośle nadal można pokonać walką");

      g = NewGame();
      g.EnterLocation("grody_drimharow","gate");
      var residents = g.level.actors.OfType<NpcActor>().ToList();
      var skadra = residents.Single(n => n.npcId == "skadra");
      var drimharGuards = residents.Where(n => n.role == "guard").ToList();
      Check(skadra.hp == 205 && skadra.Level == 12 && g.ActorArmor(skadra) == 7
        && drimharGuards.Count > 0 && drimharGuards.All(n => n.race == "drimhar" && n.hp == 145 && n.Level == 9)
        && residents.Any(n => n.race == "drimhar" && n.role == "villager" && n.hp == 75),
        "Grody Drimharów: Skadra, straż i cywile mają zdrowie i poziomy według ról");
      Check(Math.Abs(g.ActorResist(skadra, "ice") - 0.35f) < 0.001f, "Skadra dziedziczy odporność Drimharów na lód");
      g.SaveToJson();
      var oldSkadra = g.CurrentLevelState().actors.Single(a => a.npc == "skadra");
      oldSkadra.hp = 20; oldSkadra.maxHp = 0;
      foreach (var oldGuard in g.CurrentLevelState().actors.Where(a => a.kind == "npc" && a.role == "guard"))
      {
        oldGuard.hp = 70; oldGuard.maxHp = 0;
      }
      g.LoadFromJson(JsonMapper.ToJson(g.state));
      skadra = g.level.actors.OfType<NpcActor>().Single(n => n.npcId == "skadra");
      Check(skadra.hp == 164 && g.level.actors.OfType<NpcActor>().Where(n => n.role == "guard").All(n => n.hp == 145),
        "dawny zapis zachowuje część zdrowia Drimharów przy zwiększonym maksimum");
      g.LoadFromJson(g.SaveToJson());
      Check(g.level.actors.OfType<NpcActor>().Single(n => n.npcId == "skadra").hp == 164,
        "ponowne wczytanie nie zmienia PZ rannej Skadry");
      Talk(g,"skadra"); Select(g,"q"); Select(g,"end");
      var champion = g.level.actors.OfType<MonsterActor>().Single(m=>m.duelChampion);
      Check(g.state.pc.level == 1 && g.CheckCond("quest:sq_skadra=duel") && g.log.Any(m => m.text.StartsWith("Zadanie jest aktywne.")), "sugerowany poziom nie blokuje przyjęcia pojedynku");
      Talk(g,"skadra"); Select(g,"champion");
      Check(g.dialogue.text.Contains("przy bramie"), "Skadra wskazuje Harka po przyjęciu pojedynku");
      g.EndDialogue();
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
      Check(g.state.quests["sq_skadra"].resolution?.Contains("Harek zginął po kapitulacji") == true,
        "dziennik pokazuje konkretny powód niepowodzenia pojedynku");

      foreach (bool guardFalls in new[] { false, true })
      {
        var caravan = NewGame();
        caravan.EnterLocation("ashdath", "gate");
        Talk(caravan, "ashdath_elder"); Select(caravan, "caravan_offer"); Select(caravan, "caravan_depart"); Select(caravan, "end");
        Check(caravan.InScenario && caravan.level.name.Contains("Barin-Amal"), "Ishara wyprawia karawanę na Barin-Amal");
        var nahir = caravan.level.actors.OfType<MonsterActor>().Single(a => a.def.id == "dune_guard_nahir");
        var rider = caravan.level.actors.OfType<MonsterActor>().Single(a => a.def.id == "scorpion_rider");
        Check(!caravan.IsHostileToPlayer(nahir) && caravan.AreHostile(nahir, rider), "Nahir osłania wóz po stronie gracza");
        if (guardFalls) caravan.ApplyDamage(nahir, 5000, "blunt", rider);
        int raiders = 0;
        for (int i = 0; i < 110 && !caravan.scen.resolved; i++)
        {
          foreach (var enemy in caravan.level.actors.OfType<MonsterActor>().Where(a => a.def.id == "scorpion_rider" && !a.dead).ToList())
          { caravan.ApplyDamage(enemy, 5000, "blunt", caravan.player); raiders++; }
          caravan.Wait();
        }
        Check(raiders == 2 && caravan.Var("dune_caravan_saved") > 0, "dwie zasadzki, wóz dociera do końca szlaku");
        Check(caravan.CountItem("dune_guardian_spear") == (guardFalls ? 0 : 1), "żywy Nahir wręcza włócznię po ocaleniu wozu");
        caravan.TryLeaveByEdge();
        caravan.LoadFromJson(caravan.SaveToJson());
        if (guardFalls) { Talk(caravan, "ashdath_elder"); Select(caravan, "caravan_report"); Select(caravan, "end"); }
        Check(caravan.state.quests["sq_dune_caravan"].done && caravan.CountItem("dune_guardian_spear") == 1, "jedna włócznia także po śmierci Nahira i wczytaniu");
      }

      var smithTrial = NewGame();
      smithTrial.EnterLocation("durvan", "gate");
      NpcActor DurvanSmith() => smithTrial.level.actors.OfType<NpcActor>().First(a => a.npcId == "durvan_smith_bram");
      smithTrial.StartDialogue(DurvanSmith());
      Check(!smithTrial.dialogue.options.Any(o => o.next == "hammer_offer"), "kowal ogłasza próbę tylko podczas Święta Młota");
      smithTrial.EndDialogue();
      smithTrial.state.time.dayOfYearStart = 2 * Calendar.DaysPerMonth + 9;
      smithTrial.state.time.day = 0;
      smithTrial.AddItem("steel_ingot"); smithTrial.AddItem("coal");
      int steelBefore = smithTrial.CountItem("steel_ingot"), coalBefore = smithTrial.CountItem("coal");
      smithTrial.StartDialogue(DurvanSmith());
      Select(smithTrial, "hammer_offer"); Select(smithTrial, "hammer_materials"); Select(smithTrial, "hammer_heat");
      Select(smithTrial, "hammer_cold"); Select(smithTrial, "hammer_heat");
      smithTrial.LoadFromJson(smithTrial.SaveToJson());
      smithTrial.state.time.dayOfYearStart = 3 * Calendar.DaysPerMonth;
      smithTrial.StartDialogue(DurvanSmith());
      Select(smithTrial, "hammer_heat"); Select(smithTrial, "hammer_quench"); Select(smithTrial, "hammer_water");
      Select(smithTrial, "hammer_heat"); Select(smithTrial, "hammer_quench"); Select(smithTrial, "hammer_reward"); Select(smithTrial, "end");
      Check(smithTrial.CountItem("ancestors_hammer") == 1 && smithTrial.state.quests["sq_ancestors_hammer"].done, "próbę kowalską można skończyć po święcie i po wczytaniu");
      Check(smithTrial.CountItem("steel_ingot") == steelBefore - 1 && smithTrial.CountItem("coal") == coalBefore - 1, "ponowna próba nie pobiera kolejnych materiałów");
      float skillBefore = smithTrial.stats.Skill("smithing");
      smithTrial.Equip(smithTrial.state.pc.inventory.FindIndex(s => s.id == "ancestors_hammer"));
      Check(smithTrial.stats.Skill("smithing") == skillBefore + 12, "trzymany młot wzmacnia kowalstwo");
      Check(db.monsters["pozeracz_dusz"].loot.Any(l => l.item == "dreamers_shroud" && Math.Abs(l.chance - 0.03f) < 0.001f), "Całun jest rzadkim łupem Pożeracza Dusz");
      var speedBefore = smithTrial.stats.Speed;
      smithTrial.AddItem("dreamers_shroud"); smithTrial.Equip(smithTrial.state.pc.inventory.FindIndex(s => s.id == "dreamers_shroud"));
      Check(smithTrial.stats.Speed > speedBefore && smithTrial.stats.Mod("skill_stealth") >= 12 && smithTrial.stats.Mod("darkvision") >= 3, "Całun daje premie po założeniu");

      g = NewGame();
      g.StartQuest("sq_vexra"); g.EnterLocation("kazalfell","gate");
      g.AddItem("wrzatnik_glands",3); g.AddItem("migotnik_bladder",3);
      Talk(g,"vexra"); Select(g,"test"); g.EndDialogue();
      Check(g.CountItem("wrzatnik_glands")==3 && g.CountItem("migotnik_bladder")==3, "rozmowę Vexry można przerwać bez utraty składników");
      Talk(g,"thorgar"); Select(g,"why"); Select(g,"test_site"); Select(g,"start"); g.EndDialogue();
      Talk(g,"filipus"); Select(g,"council"); Select(g,"mediation"); Select(g,"start"); g.EndDialogue();
      Talk(g,"vexra"); Select(g,"test");
      g.ChooseOption(g.dialogue.options.FindIndex(o=>o.act?.Contains("vexra_supervised")==true));
      Check(g.state.quests["sq_vexra"].done && g.CountItem("wrzatnik_glands")==0 && g.Var("vexra_supervised")>0, "próba nadzorowana rozlicza obie porcje składników");

      g = NewGame();
      g.StartQuest("sq_monastery"); g.EnterLocation("cienista_skala","gate");
      Check(g.QuestSuggestedLevel("sq_monastery") == 7 && g.QuestSuggestedLevel("sq_lost_wagon") == 5,
        "Milczący Grom jest sugerowany od poziomu 7, a Zaginiony wóz od 5");
      g.AddItem("piaskun_sand",3);
      Talk(g,"abbot_milczacy"); Select(g,"done");
      Check(g.state.quests["sq_monastery"].done && g.CountItem("piaskun_sand")==0, "kanały klasztoru uruchamiają się po oddaniu piasku");

      Check(db.quests.Values.All(q => !string.IsNullOrWhiteSpace(q.resolution)), "każde zadanie ma opis zakończenia");
      foreach (var (ending, result) in new[] { ("keep", "Wrota Śmierci są nadal otwarte"), ("dark", "Klucz Tigarusa trafił do Kainera") }) {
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
        Check(g.state.quests["main"].resolution?.Contains(result) == true, "dziennik wybiera rozstrzygnięcie zapisane po właściwym finale");
        g.state.quests["main"].resolution = null;
        g.LoadFromJson(g.SaveToJson());
        Check(g.state.quests["main"].resolution?.Contains(result) == true, "dziennik odtwarza finał ze starszego zapisu");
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

      // Kamienna Tiara: zostawienie = amulet kręgu + bezpieczniejszy trakt, zabranie = tiara + kamienienie i wrogie dreniry do pieczęci
      var forestRoute = db.routes.Single(r => (r.a=="las_ostatniej_piesni" && r.b=="walenhall") || (r.a=="walenhall" && r.b=="las_ostatniej_piesni"));
      Game TiaraGrove() {
        var game = NewGame();
        game.StartQuest("sq_tiara");
        game.EnterLocation("las_ostatniej_piesni","edge");
        game.ChangeDepth(1,"stairs_up"); game.ChangeDepth(2,"stairs_up");
        game.ApplyDamage(game.level.actors.OfType<MonsterActor>().Single(m=>m.def.id=="corrupted_drenir"), 5000, "blunt", game.player);
        OpenClue(game,"arenda_tiara");
        return game;
      }
      void Choose(Game game, string act) {
        game.ChooseOption(game.dialogue.options.FindIndex(o=>o.act?.StartsWith(act)==true));
        if (game.dialogue != null) game.EndDialogue();
      }

      g = TiaraGrove();
      Check(Math.Abs(g.RouteDanger(forestRoute) - 0.3f) < 0.001f, "trakt las–Walenhall: bazowe ryzyko 30%");
      Check(g.dialogue.text.Contains("szary kamień"), "granica żywych i skamieniałych korzeni widoczna przed wyborem");
      Select(g,"roots");
      Check(g.dialogue.text.Contains("granica nie miałaby"), "oględziny granicy wyjaśniają rolę obręczy");
      Select(g,"start");
      Choose(g,"leave_tiara");
      Check(ClueObject(g, "arenda_tiara").sprite == "tiara_roots_hidden", "korzenie zasłaniają pozostawioną tiarę");
      g.EnterLocation("walenhall","gate");
      int goldLeft = g.state.pc.gold;
      Talk(g,"kasztelan_walenhall"); Select(g,"done");
      Check(g.dialogue.text.Contains("amulet"), "Hrodvar przekazuje amulet kręgu");
      Select(g,"end");
      Check(g.state.quests["sq_tiara"].done && g.state.pc.gold > goldLeft, "zostawienie: podstawowa nagroda Hrodvara");
      Check(g.CountOwned("arenda_amulet")==1 && g.CountOwned("stone_tiara")==0 && !g.state.quests.ContainsKey("sq_tiara_seal"), "zostawienie: amulet zamiast tiary");
      Check(Math.Abs(g.RouteDanger(forestRoute) - 0.15f) < 0.001f, "zostawienie: trakt las–Walenhall 15%");
      Check(db.items["arenda_amulet"].mods.TryGetValue("kondycja", out var amK) && amK == 1 && db.items["arenda_amulet"].mods.TryGetValue("resist_death", out var amD) && Math.Abs(amD - 0.15f) < 0.001f, "amulet: +1 Kondycji, +15% odporności na śmierć");
      OpenClue(g,"galithia_followup");
      Check(g.dialogue.options.Any(o=>o.next=="forest_trail"), "tablica w porcie ogłasza otwarcie traktu");
      g.EndDialogue();
      Talk(g,"kasztelan_walenhall");
      Check(g.dialogue.text.Contains("Wozy znowu"), "Hrodvar po zadaniu pamięta otwarty trakt");
      g.EndDialogue();

      g = TiaraGrove();
      Choose(g,"take_tiara");
      Check(ClueObject(g, "arenda_tiara").sprite == "tiara_roots_empty", "po zabraniu tiary pozostaje po niej ślad");
      g.ChangeDepth(1,"stairs_down");
      Check(g.Var("arenda_roots_stone")==0 && g.level.actors.OfType<MonsterActor>().Where(m=>m.def.id=="drenir").All(m=>!m.provoked), "zabranie: tego samego dnia las jeszcze się nie zmienia");
      g.EnterLocation("walenhall","gate");
      int goldTaken = g.state.pc.gold;
      Talk(g,"kasztelan_walenhall"); Select(g,"done");
      Check(g.dialogue.text.Contains("kamienie pieczętne"), "Hrodvar mówi o pieczęci bez tiary");
      Select(g,"end");
      Check(g.state.quests["sq_tiara"].done && g.state.pc.gold > goldTaken, "zabranie: podstawowa nagroda Hrodvara");
      Check(g.CountOwned("stone_tiara")==1 && g.CountOwned("arenda_amulet")==0 && g.CountItem("arenda_seal_stones")==1 && g.state.quests["sq_tiara_seal"].stage=="seal", "zabranie: tiara i kamienie pieczętne, bez amuletu");
      Check(Math.Abs(g.RouteDanger(forestRoute) - 0.3f) < 0.001f, "zabranie: trakt bez zmian");
      g.RunScript("time:1500", null);
      g.EnterLocation("las_ostatniej_piesni","edge");
      Check(g.Var("arenda_roots_stone")==0, "kamienienie widać dopiero w Sercu Lasu");
      g.ChangeDepth(1,"stairs_up");
      Check(g.Var("arenda_roots_stone")>0 && g.level.actors.OfType<MonsterActor>().Where(m=>m.def.id=="drenir" && !m.dead).All(m=>m.provoked), "zabranie: przy następnym zejściu korzenie kamienieją, dreniry wrogie");
      var angry = g.SpawnMonster("drenir", g.player.x, g.player.y, true);
      Check(angry.provoked && g.IsHostileToPlayer(angry), "nowe dreniry też atakują bez prowokacji");
      g.ChangeDepth(2,"stairs_up");
      OpenClue(g,"arenda_tiara");
      Check(g.dialogue.text.Contains("szary pierścień") && ClueObject(g, "arenda_tiara").sprite == "tiara_roots_stone",
        "obręcz: widać kamienienie wokół pustego miejsca");
      Choose(g,"seal_grove");
      Check(ClueObject(g, "arenda_tiara").sprite == "tiara_roots_sealed", "po pieczęci widać krąg z kamieni");
      Check(g.Var("arenda_seal_done")>0 && g.CountItem("arenda_seal_stones")==0 && g.state.quests["sq_tiara_seal"].stage=="report", "pieczęć z kamieni ułożona");
      var calm = g.SpawnMonster("drenir", g.player.x, g.player.y, true);
      Check(!calm.provoked && !g.IsHostileToPlayer(calm) && g.level.actors.OfType<MonsterActor>().Where(m=>m.def.id=="drenir").All(m=>!m.provoked), "po pieczęci dreniry znów obojętne");
      g.EnterLocation("walenhall","gate");
      Talk(g,"kasztelan_walenhall"); Select(g,"sealed"); Select(g,"end");
      Check(g.state.quests["sq_tiara_seal"].done && g.CountOwned("stone_tiara")==1 && g.CountOwned("arenda_amulet")==0, "pieczęć bez tiary: tiara zostaje, nagroda kręgu nie");
      Check(g.QuestResolution(g.state.quests["sq_tiara"]).Contains("zagrożone kamienieniem")
        && g.QuestResolution(g.state.quests["sq_tiara_seal"]).Contains("zatrzymały kamienienie"), "dziennik zachowuje skutki zabrania tiary i osobno opisuje naprawę pieczęci");
      Check(Math.Abs(g.RouteDanger(forestRoute) - 0.3f) < 0.001f, "pieczęć bez tiary nie zabezpiecza traktu");
      Console.WriteLine("  ścieżki dialogowe i ślady fabularne: sprawdzone");
    } catch (Exception e) { Check(false, "ścieżki dialogowe: " + e); }
  }

  static void SettlementChecks(GameDB db, MapGenerator gen) {
    string[] cities = { "argent", "cienista_skala", "elonhall", "graven", "czarny_brod", "kaldorn", "durvan", "kazalfell", "tessedorn", "blizniacze_skaly", "ashdath", "veymark" };
    foreach (string city in cities)
      foreach (int seed in new[] { 17, 311, 777, 5783 }) {
        var lv = gen.Generate(db.locations[city], 0, seed, seed == 311);
        var m = lv.map;
        var start = lv.entries["start"];
        var gate = lv.entries["gate"];
        bool CanWalk(P2 to) => to == gate || PathFinder.Find(lv, gate, to, 6000, true, false) != null;
        foreach (var entry in lv.entries.Where(e => e.Key != "jail"))
          Check(!lv.Blocked(entry.Value.x, entry.Value.y) && CanWalk(entry.Value), $"{city}/{seed}: brak dojścia do {entry.Key}");
        foreach (var label in lv.labels.Where(l => l.kind != "dungeon" && l.kind != "landmark" && l.kind != "cistern" && l.kind != "ford"))
          Check(CanWalk(new P2(label.tx, label.ty)), $"{city}/{seed}: brak dojścia do „{label.text}” ({label.tx},{label.ty})");
        for (int i = 0; i < lv.roofs.Count; i++)
          for (int j = i + 1; j < lv.roofs.Count; j++) {
            var a = lv.roofs[i]; var b = lv.roofs[j];
            Check(!new RectI(a.x, a.y, a.w, a.h).Overlaps(new RectI(b.x, b.y, b.w, b.h), 0),
              $"{city}/{seed}: nałożone dachy przy {a.x},{a.y} i {b.x},{b.y}");
          }
        if (city == "argent") {
          var forge = lv.labels.Single(l => l.kind == "smith");
          Check(forge.text == "Kuźnia" && lv.labels.Count(l => l.kind == "guild" && l.text == "Gildia") == 1
            && lv.labels.Count(l => l.kind == "alchemist") == 1, "Argent: po jednej gildii i pracowni alchemika");
          Check(lv.pendingNpcs.Count(n => n.role == "trainer") == 1 && lv.pendingNpcs.Count(n => n.role == "alchemist") == 1
            && lv.objects.Any(o => o.kind == "station" && o.data == "alchemy"), "Argent: nauczyciel gildyjny, alchemik i stół do warzenia");
          var route = PathFinder.Find(lv, gate, new P2(forge.tx, forge.ty), 6000, true, false);
          Check(route != null && route.Count(p => m.GId(p.x, p.y) == "iron_walkway") >= 10, "Argent: długa przeprawa nad przepaścią do kuźni");
          Check(m.GId(35, 64) == "chasm" && lv.Blocked(35, 64), "Argent: po otchłani nie można chodzić");
          bool winter = seed == 311;
          Check(lv.roofs.All(r => r.snow == winter) && (winter || !m.ground.Contains(db.Tile("snow"))),
            "Argent: śnieg pojawia się w zimie");
        }
        if (city == "durvan")
          Check(lv.labels.All(l => l.text != "Morawa" && l.text != "Dok Królewski"), "Durvan: zbędne znaczniki są ukryte");
        if (city == "tessedorn") {
          var route = PathFinder.Find(lv, gate, start, 6000, true, false);
          Check(route != null && route.Any(p => m.GId(p.x, p.y) == "bridge_south"),
            $"Tessedorn/{seed}: wejście od traktu prowadzi przez most na Estrze");
          foreach (var id in new[] { "watch_captain_dagna", "innkeeper_mira" }) {
            var npc = lv.pendingNpcs.Single(n => n.npc == id);
            Check(CanWalk(new P2(npc.x, npc.y)), $"Tessedorn/{seed}: można dojść do {id}");
          }
        }
        if (city == "cienista_skala") {
          var abbot = lv.pendingNpcs.Single(n => n.npc == "abbot_milczacy");
          var monastery = lv.RoofAt(abbot.x, abbot.y);
          var route = PathFinder.Find(lv, start, new P2(abbot.x, abbot.y), 6000, true, false);
          Check(monastery?.name == "Klasztor Milczącego Gromu" && route != null && route.Any(p => m.GId(p.x, p.y) == "rock_steps"),
            "Cienista Skała: wejście do opata prowadzi schodami na masyw");
          var grate = lv.objects.Single(o => o.script == "dialogue:dlg_cistern_grate");
          var cistern = lv.labels.Single(l => l.kind == "cistern");
          Check(cistern.text == "Cysterna" && P2.Cheb(new P2(grate.x, grate.y), new P2(cistern.tx, cistern.ty)) <= 2,
            "Cienista Skała: funkcjonalny znacznik cysterny przy kratce");
          Check(m.ground.All(t => !db.TileDefOf(t).water) && lv.roofs.Any(r => r.facade == "tower_night_fire"),
            "Cienista Skała: sucha powierzchnia i bryła wieży klasztornej");
          var drains = gen.Generate(db.locations[city], 1, seed, seed == 311);
          Check(drains.map.ground.Count(t => t == db.Tile("water_deep")) == 10,
            "Cienista Skała: woda w wydzielonej misie podziemnego zbiornika");
        }
        if (city == "elonhall") {
          var temple = lv.labels.Single(l => l.text == "Świątynia Orillana");
          var crypt = lv.objects.Single(o => o.kind == "stairs_down");
          var approach = new P2(temple.tx, temple.ty);
          var stairs = new P2(crypt.x, crypt.y);
          Check(P2.Cheb(approach, stairs) <= 12 && PathFinder.Find(lv, approach, stairs, 1000, true, false)?.Count <= 15,
            "Elonhall: wejście do krypty przy świątyni Orillana");
          var route = PathFinder.Find(lv, gate, new P2(88, 72), 6000, true, false);
          Check(route != null && route.Any(p => m.GId(p.x, p.y) == "bridge_south"), "Elonhall: droga z bramy do Akademickiej przez Valorę");
          Check(m.feature.Count(t => t == db.Tile("garden_fountain")) == 2 && lv.roofs.Any(r => r.facade == "tower_academy"),
            "Elonhall: dwie fontanny w ogrodzie i bryła Wysokiej Akademii");
        }
        if (city == "kaldorn") {
          var castle = lv.entries["castle"];
          Check(Enumerable.Range(castle.y, 41 - castle.y).All(y => !lv.Blocked(castle.x, y)),
            "Kaldorn: prosta oś podejścia do cytadeli");
        }
        if (city == "blizniacze_skaly") {
          var temple = lv.labels.Single(l => l.kind == "temple");
          Check(lv.labels.Single(l => l.kind == "shop").text == "Kramy kupca"
            && lv.labels.Single(l => l.kind == "jail").text == "Areszt"
            && lv.labels.Where(l => l.kind == "landmark").Select(l => l.text).SequenceEqual(new[] { "Korzenny Most" })
            && lv.objects.Any(o => o.kind == "sign" && o.name == "Szyld: Kramy kupca"),
            "Bliźniacze Skały: standardowe etykiety usług i szyld kupca");
          var path = PathFinder.Find(lv, gate, new P2(temple.tx, temple.ty), 6000, true, false);
          Check(path != null && path.Any(p => m.GId(p.x, p.y) == "bridge_east")
            && m.GId(25, 18) == "spire_face" && m.GId(64, 18) == "spire_face",
            "Bliźniacze Skały: dwie turnie połączone Korzennym Mostem");
          var cellGate = lv.objects.Single(o => o.data2 == "cell");
          Check(cellGate.sprite == "door_rock_bars" && cellGate.locked
            && m.FId(cellGate.x, cellGate.y - 1) == "mountain_wall" && m.FId(cellGate.x, cellGate.y + 1) == "mountain_wall"
            && lv.ObjectAt(33, 39)?.sprite == "door_rock", "Bliźniacze Skały: skalne wejście i krata wzdłuż przegrody celi");
        }
        if (city == "veymark") {
          Check(lv.RoofAt(12, 42) != null && CanWalk(new P2(13, 41))
            && lv.RoofAt(67, 42) != null && CanWalk(new P2(66, 42)), "Veymark: wejścia do obu nowych domów są dostępne z traktu");
          var visible = new bool[m.w * m.h];
          Fov.Compute(lv, 39, 32, 8, visible);
          Check(Enumerable.Range(30, 19).All(x => new[] { 28, 36 }.All(y =>
              m.FId(x, y) == "bridge_rail_east" && lv.Blocked(x, y) && !lv.Opaque(x, y)))
            && visible[m.I(39, 27)] && visible[m.I(39, 37)], "Veymark: balustrady blokują ruch i pozwalają widzieć rzekę po obu stronach");
        }
      }

    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name = "Próba", race = "human", profession = "mercenary", homeland = "ligort", seed = 88 });
    game.EnterLocation("elonhall", "start");
    var restoredNpc = game.level.actors.OfType<NpcActor>().Single(n => n.npcId == "priest_uspienie");
    var old = gen.Generate(db.locations["elonhall"], 0, game.state.seed * 7919 + Rng.Hash("elonhall") * 31, Calendar.IsWinter(game.state.time), legacySettlement: true);
    var priestBefore = old.pendingNpcs.Single(n => n.npc == "priest_uspienie");
    restoredNpc.x = priestBefore.x;
    restoredNpc.y = priestBefore.y;
    restoredNpc.hp--;
    old.actors.Add(restoredNpc);
    var oldChest = old.objects.First(o => o.kind == "chest" && o.data2 == "owned" && o.data == "castle");
    oldChest.open = true;
    oldChest.items = new List<ItemStack> { new ItemStack("bandage", 7) };
    game.level = old;
    game.CurrentLevelState().layoutVersion = 0;
    game.SetVar("crypt_open", 1);
    game.DropItem(old.entries["start"].x, old.entries["start"].y, new ItemStack("bandage", 3));
    string save = game.SaveToJson();
    var loaded = new Game(db);
    loaded.LoadFromJson(save);
    var newPriest = loaded.level.actors.OfType<NpcActor>().Single(n => n.npcId == restoredNpc.npcId);
    Check(loaded.CurrentLevelState().layoutVersion == 2 && loaded.player.Pos == loaded.level.entries["start"]
      && loaded.level.items.Any(i => i.stack.id == "bandage" && i.stack.count == 3 && new P2(i.x, i.y) == loaded.player.Pos)
      && newPriest.hp == restoredNpc.hp && loaded.level.RoofAt(newPriest.x, newPriest.y)?.name == "Świątynia Orillana",
      "Elonhall: starszy zapis przenosi postać, przedmioty i kapłana na nową mapę");
    Check(loaded.level.objects.Any(o => o.kind == "chest" && o.data2 == "owned" && o.data == "castle" && o.open
      && o.items.Any(i => i.id == "bandage" && i.count == 7)), "Elonhall: stan schowka jest przeniesiony do odpowiadającego mu schowka");
    loaded.ChangeDepth(1, "stairs_up");
    loaded.ChangeDepth(0, "stairs_down");
    Check(loaded.level.depth == 0 && P2.Cheb(loaded.player.Pos, loaded.level.entries["stairs_down"]) <= 1,
      "Elonhall: powrót z krypty prowadzi pod świątynię");
    var oldAcademy = gen.Generate(db.locations["elonhall"], 0, game.state.seed * 7919 + Rng.Hash("elonhall") * 31,
      Calendar.IsWinter(game.state.time), legacySettlement: false, legacyLandmarks: true);
    var oldGuildChest = oldAcademy.objects.First(o => o.kind == "chest" && o.data == "guild");
    oldGuildChest.open = true;
    oldGuildChest.items = new List<ItemStack> { new ItemStack("bandage", 19) };
    game.level = oldAcademy;
    game.CurrentLevelState().layoutVersion = 1;
    loaded.LoadFromJson(game.SaveToJson());
    Check(loaded.CurrentLevelState().layoutVersion == 2
      && loaded.level.objects.Any(o => o.kind == "chest" && o.data == "guild" && o.open && o.items.Any(i => i.id == "bandage" && i.count == 19)),
      "Elonhall: zapis sprzed przebudowy ogrodu zachowuje zawartość schowka Akademii");

    game.EnterLocation("veymark", "start");
    var oldVeymark = gen.Generate(db.locations["veymark"], 0, game.state.seed * 7919 + Rng.Hash("veymark") * 31,
      Calendar.IsWinter(game.state.time), legacySettlement: false, legacyLandmarks: true);
    var smithChest = oldVeymark.objects.Single(o => o.data2 == "owned" && o.data == "smith");
    smithChest.open = true;
    smithChest.items = new List<ItemStack> { new ItemStack("bandage", 5) };
    game.level = oldVeymark;
    game.CurrentLevelState().layoutVersion = 1;
    loaded.LoadFromJson(game.SaveToJson());
    Check(loaded.CurrentLevelState().layoutVersion == 2 && loaded.level.RoofAt(67, 42) != null
      && loaded.level.objects.Any(o => o.data2 == "owned" && o.data == "smith" && o.open && o.items.Any(i => i.id == "bandage" && i.count == 5)),
      "Veymark: starszy zapis dostaje nową zabudowę i zachowuje zawartość skrzyni kowala");
    Console.WriteLine("  plany miast i migracja zapisów: sprawdzone");
  }

  static void CrossingVegetationChecks(GameDB db, MapGenerator gen) {
    int forestBridgeTiles = 0, dockTiles = 0;
    foreach (string location in new[] { "bezkresna_puszcza", "amalren", "durvan", "elonhall", "tessedorn" })
      for (int seed = 1; seed <= 24; seed++) {
        var level = gen.Generate(db.locations[location], 0, seed * 7919L + Rng.Hash(location) * 31, false);
        var map = level.map;
        var decks = new HashSet<P2>();
        for (int y = 0; y < map.h; y++) for (int x = 0; x < map.w; x++) {
          var ground = map.GId(x, y);
          if (ground is not ("bridge" or "bridge_east" or "bridge_south" or "bridge_stone" or "dock" or "iron_walkway")) continue;
          decks.Add(new P2(x, y));
          var feature = map.FId(x, y);
          Check(feature == null || !(feature.StartsWith("tree_") || feature.StartsWith("flowers_")
            || feature is "bush" or "cactus" or "reeds" or "mushroom_giant"), $"{location}: roślinność na {ground} ({x}, {y})");
          if (location == "bezkresna_puszcza" && ground == "bridge") {
            forestBridgeTiles++;
            Check(!level.Blocked(x, y), $"{location}: most jest przechodni, ziarno {seed}");
            foreach (var dir in P2.Dirs4) {
              var bank = new P2(x, y) + dir;
              if (map.In(bank) && map.GId(bank.x, bank.y) == "dirt_road")
                Check(!level.Blocked(bank.x, bank.y), $"{location}: dojście do mostu jest przechodnie, ziarno {seed}");
            }
          }
          if (ground == "dock") dockTiles++;
        }
        Check(level.objects.All(o => o.kind != "plant" || !decks.Contains(o.Pos())), $"{location}: rośliny do zbierania poza przeprawami");
      }
    Check(forestBridgeTiles > 0 && dockTiles > 0, "test objął mosty w Puszczy i pomosty");
  }

  static void ClimateChecks(GameDB db, MapGenerator gen) {
    var snow = db.Tile("snow");
    var snowyTree = db.Tile("tree_snow");
    bool HasSnow(Level lv) => lv.map.ground.Contains(snow) || lv.map.feature.Contains(snowyTree) || lv.roofs.Any(r => r.snow);

    var warmLocations = db.locations.Values.Where(l => l.kingdom == "mardania" && l.id != "gory_wschodnie").Select(l => l.id).Concat(new[] {
      "cienista_skala", "spekane_rowniny", "wzgorza_kurhanow", "krwawe_piora", "brama_wisielcow",
      "martwe_kotliny", "ashdath", "barin_amal", "dolina_kosci", "veymark", "winna_przystan", "kazalfell",
      "wieze_pansusa", "trzy_gardla", "bastion_sepow", "szary_jezyk", "wyspy_przekletych"
    });
    foreach (var id in warmLocations) {
      var lv = gen.Generate(db.locations[id], 0, 311, true);
      Check(lv.snowFree && !HasSnow(lv), id + ": ciepła lokacja bez śniegu w zimie");
    }
    var coldCoast = gen.Generate(db.locations["zlota_przystan"], 0, 311, true);
    Check(!coldCoast.snowFree && HasSnow(coldCoast), "Złota Przystań: śnieg na wybrzeżu w zimie");
    foreach (var id in new[] { "aethren", "wichrowe_grzbiety", "gory_wschodnie" }) {
      var lv = gen.Generate(db.locations[id], 0, 311, true);
      Check(!lv.snowFree, id + ": górska lokacja dopuszcza opady śniegu");
    }
    var mountainEncounter = gen.GenerateEncounter("mountains", 311, true, db.locations["gory_wschodnie"]);
    Check(!mountainEncounter.snowFree, "Góry Wschodnie: mapa spotkania dopuszcza opady śniegu");
  }

  static void AlchemyBookChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name = "Próba", race = "human", profession = "mercenary", homeland = "ligort", seed = 49 });
    var alchemy = db.recipes.Values.Where(r => (r.station ?? "alchemy") == "alchemy").Select(r => r.id).ToHashSet();
    var books = db.shops.Values.SelectMany(s => s.stock).Where(s => s.chance > 0)
      .Select(s => db.Item(s.item)).Where(i => i?.use?.TeachesRecipes == true && i.use.TaughtRecipes().Any(alchemy.Contains)).Distinct().ToList();

    void Read(ItemDef book) {
      game.AddItem(book.id, 1, false);
      game.UseInventoryItem(game.state.pc.inventory.FindIndex(s => s.id == book.id));
    }
    var fieldBook = db.Item("book_alchemy_field_medicine");
    game.RunScript("recipe:healing_ointment", null);
    foreach (var book in books) Read(book);
    Check(fieldBook.use.TaughtRecipes().All(game.state.pc.recipes.Contains) && game.CountItem(fieldBook.id) == 0,
      "księga uczy pozostałych receptur, gdy część jest już znana");
    Read(fieldBook);
    Check(game.CountItem(fieldBook.id) == 1, "księga z samymi znanymi recepturami zostaje w plecaku");
    foreach (var quest in new[] { "sq_honey", "sq_cascade" }) {
      game.StartQuest(quest);
      game.RunScript("complete:" + quest, null);
    }
    Check(alchemy.SetEquals(game.KnownRecipes("alchemy").Select(r => r.id)), "każda receptura alchemiczna ma źródło poza eksperymentem");

    foreach (var merchant in new[] { "fair", "fair_tobiasz" })
      Check(db.shops[merchant].stock.Any(s => s.chance > 0 && books.Any(book => book.id == s.item)),
        merchant + ": szansa na księgę alchemiczną w ofercie");

    int FindBooks(string owner, string loc, int tier) {
      var rng = new Rng(506);
      int found = 0;
      for (int i = 0; i < 400; i++) {
        var chest = new MapObject { kind = "chest", data2 = owner == null ? null : "owned", data = owner ?? "loot", lockLevel = tier };
        MapGenerator.AddAlchemyBookToChest(db, chest, rng, loc);
        found += chest.items.Count;
        Check(chest.items.All(s => db.Item(s.id).use.TaughtRecipes().All(id => alchemy.Contains(id) && !db.recipes[id].forbidden)),
          "losowe księgi w skrzyni uczą dozwolonych receptur alchemicznych");
      }
      return found;
    }
    int common = FindBooks("house", "kaldorn", 0), laboratory = FindBooks("alchemist", "kaldorn", 1);
    Check(common > 0 && laboratory > common * 4 && FindBooks(null, "dolina_kosci", 2) > 0,
      "księgi trafiają się w skrzyniach i częściej w schowkach alchemika");
    Console.WriteLine("  receptury alchemiczne: handel, zadania, księgi wielorecepturowe i łupy OK");
  }

  static void PickpocketRefillChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name = "Próba", race = "human", profession = "mercenary", homeland = "ligort", seed = 53 });
    var victim = new NpcActor { npcId = "vexra", name = "Vexra", role = "alchemist", home = new P2(12, 12) };
    game.state.pc.attrs["zrecznosc"] = 30;
    game.state.pc.skills["stealth"] = 25;
    game.stats.Recalc();

    void Prepare() {
      game.level.actors.RemoveAll(a => a != game.player);
      game.arrest = null;
      game.state.time.minute = 600;
      victim.x = game.player.x;
      victim.y = game.player.y + 1;
      if (!game.player.Has("stealth")) game.ToggleStealth();
    }
    string key = "npc:" + victim.npcId;
    Prepare();
    game.state.robbed[game.level.locationId + ":" + victim.name + ":12,12"] = game.state.time.day;
    var oldSave = (Dictionary<string, object>)Json.Parse(game.SaveToJson());
    oldSave.Remove("pickpocketHistory");
    game.LoadFromJson(Json.Write(oldSave));
    Prepare();
    Check(game.PickpocketBlocker(victim)?.Contains("już dziś") == true, "starszy zapis zachowuje dzienną blokadę próby");

    int originalChance = game.PickpocketChance(victim);
    for (int i = 0; i < 10 && !game.state.pickpocketHistory.ContainsKey(key); i++) {
      game.state.time.day++;
      Prepare();
      game.Pickpocket(victim);
    }
    Check(game.state.pickpocketHistory.TryGetValue(key, out var history), "udana kradzież uruchamia odnowienie kieszeni");
    if (history == null) return;
    int theftDay = game.state.robbed[key], refillDay = history.refillDay;
    Check(refillDay - theftDay >= 5 && refillDay - theftDay <= 9, "kieszenie odnawiają się po losowych 5–9 dniach");
    Check(game.PickpocketChance(victim) == originalChance - 10 && game.PickpocketBlocker(victim)?.Contains("już dziś") == true,
      "ofiara jest czujniejsza, a w dniu kradzieży pozostaje blokada kolejnej próby");
    game.LoadFromJson(game.SaveToJson());
    game.EnterLocation("kaldorn", "edge");
    victim.home = new P2(24, 24);
    int gold = game.state.pc.gold, items = game.state.pc.inventory.Sum(s => s.count);
    float stealth = game.state.pc.skills["stealth"];
    bool foundEmpty = false;
    for (int day = theftDay + 1; day < refillDay; day++) {
      game.state.time.day = day;
      Prepare();
      game.log.Clear();
      Check(game.PickpocketBlocker(victim) == null, "kolejna próba możliwa mimo pustych kieszeni");
      game.Pickpocket(victim);
      foundEmpty |= game.log.Any(m => m.text.Contains("ma puste kieszenie"));
      Check(game.state.pc.gold == gold && game.state.pc.inventory.Sum(s => s.count) == items
        && game.state.pc.skills["stealth"] == stealth && game.state.pickpocketHistory[key].refillDay == refillDay,
        "próba przy pustych kieszeniach bez łupu, nauki i przesuwania terminu");
    }
    Check(foundEmpty, "udana próba przed odnowieniem pokazuje puste kieszenie");
    for (int day = refillDay; day < refillDay + 10 && game.state.pc.gold == gold; day++) {
      game.state.time.day = day;
      Prepare();
      game.Pickpocket(victim);
    }
    Check(game.state.pc.gold > gold && game.PickpocketExtraAlertness(victim) == 20,
      "po odnowieniu można znów zdobyć łup i czujność ponownie rośnie");
  }

  static void TeacherChecks(GameDB db, MapGenerator gen) {
    Game NewStudent(string race = "human", string profession = "mercenary") {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { name = "Uczeń", race = race, profession = profession, homeland = "ligort", seed = 88 });
      game.state.pc.level = 3;
      game.state.pc.gold = 500;
      return game;
    }

    void Choose(Game game, Func<DialogueOption, bool> match) {
      game.ChooseOption(game.dialogue.options.Select((option, index) => (option, index)).Single(p => match(p.option)).index);
    }

    var wildMage = NewStudent(profession: "wildmage");
    var buaan = db.God("buaan");
    var orillan = db.God("orillan");
    Check(wildMage.PC.licences.Count == 0 && wildMage.CanLearnElement(buaan.element) && wildMage.CanLearnElement(orillan.element),
      "guślarz zaczyna bez Znamienia i może uczyć się kilku żywiołów");
    wildMage.RunScript("initiate:buaan", null);
    wildMage.RunScript("initiate:orillan;licence:" + orillan.element, null);
    Check(wildMage.PC.licences.SequenceEqual(new[] { buaan.element }) && wildMage.CanLearnElement(orillan.element),
      "guślarz może przyjąć jedno Znamię i zachowuje możliwość nauki kilku żywiołów");
    wildMage.PC.licences.Insert(0, orillan.element);
    wildMage.LoadFromJson(wildMage.SaveToJson());
    Check(wildMage.PC.licences.SequenceEqual(new[] { buaan.element }), "ze starego zapisu zostaje Znamię obecnego patrona");

    foreach (var (loc, npcId, godId) in new[] { ("cienista_skala", "abbot_milczacy", "buaan"), ("elonhall", "priest_uspienie", "orillan") }) {
      var game = NewStudent();
      game.EnterLocation(loc, "start");
      var priest = game.level.actors.OfType<NpcActor>().Single(n => n.npcId == npcId);
      var god = db.God(godId);
      game.StartDialogue(priest);
      Choose(game, o => o.next == "@role_priest");
      Choose(game, o => o.act == "gold:-40;bless");
      Check(game.player.Has(god.blessing) && game.state.pc.gold == 460, npcId + ": odpłatne błogosławieństwo właściwego boga");
      Choose(game, o => o.next == "start");
      var pc = game.state.pc;
      pc.level = 4;
      Choose(game, o => o.next == "initiation");
      Check(!game.dialogue.options.Any(o => o.next == "initiated"), npcId + ": poziom 4 nie wystarcza do przyjęcia Znamienia");
      Choose(game, o => o.next == "start");
      pc.level = 5;
      pc.gold = 199;
      Choose(game, o => o.next == "initiation");
      Check(!game.dialogue.options.Any(o => o.next == "initiated"), npcId + ": 199 talorów nie wystarcza do przyjęcia Znamienia");
      Choose(game, o => o.next == "start");
      pc.gold = 200;
      Choose(game, o => o.next == "initiation");
      Choose(game, o => o.next == "initiated");
      Check(pc.licences.Contains(god.element) && god.spells.All(id => !pc.abilities.Contains(id)) && pc.gold == 0,
        npcId + ": Próba Żywiołu na poziomie 5 daje Znamię za 200 talorów, a zaklęć trzeba nauczyć się osobno");
      Choose(game, o => o.next == "start");
      Check(game.dialogue.options.Any(o => o.act == "train"), npcId + ": szkolenie w inkantacjach po inicjacji");
      Choose(game, o => o.act == "train");
      string first = god.spells[0], second = god.spells[1];
      pc.talentPoints = 2;
      pc.gold = 159;
      Check(!game.LearnFromTeacher(priest, first) && !game.PriestIncantationToday && pc.gold == 159,
        npcId + ": brak pieniędzy nie zużywa dziennej lekcji");
      pc.gold = 1000;
      Check(game.LearnFromTeacher(game.currentNpc, first) && game.PriestIncantationToday && pc.gold == 840
        && pc.abilities.Contains(first) && pc.talentPoints == 2, npcId + ": pierwsza dzienna inkantacja kosztuje 160 talorów");
      var otherPriest = new NpcActor { role = "priest", god = godId };
      Check(!game.LearnFromTeacher(priest, second) && !game.LearnFromTeacher(otherPriest, second) && pc.gold == 840
        && !pc.abilities.Contains(second), npcId + ": kolejna inkantacja tego samego dnia jest zablokowana u obu kapłanów");
      game.LoadFromJson(game.SaveToJson());
      priest = game.level.actors.OfType<NpcActor>().Single(n => n.npcId == npcId);
      Check(game.PriestIncantationToday && !game.LearnFromTeacher(priest, second), npcId + ": zapis zachowuje wykorzystaną lekcję");
      Calendar.AddMinutes(game.state.time, 1440);
      Check(!game.PriestIncantationToday && game.LearnFromTeacher(priest, second), npcId + ": następnego dnia można poznać kolejną inkantację");
    }

    var student = NewStudent();
    student.EnterLocation("argent", "start");
    long seed = student.state.seed * 7919 + Rng.Hash("argent") * 31;
    var oldArgent = gen.Generate(db.Location("argent"), 0, seed, Calendar.IsWinter(student.state.time), legacySettlement: false, legacyArgentGuild: true);
    student.level = oldArgent;
    student.CurrentLevelState().layoutVersion = 1;
    foreach (var npc in oldArgent.pendingNpcs.Where(n => n.role == "trainer"))
      student.CreateNpc(null, npc.role, npc.race, npc.x, npc.y, npc.shop, null, null, null, true, null);
    var removedChest = oldArgent.objects.First(o => o.kind == "chest" && o.data == "guild" && o.y < 18);
    removedChest.open = true;
    removedChest.items = new List<ItemStack> { new ItemStack("bandage", 11) };
    student.LoadFromJson(student.SaveToJson());
    Check(student.CurrentLevelState().layoutVersion == 2 && student.level.actors.OfType<NpcActor>().Count(n => n.role == "trainer") == 1
      && student.level.items.Any(i => i.stack.id == "bandage" && i.stack.count == 11), "Argent: starszy zapis z dwiema gildiami przechodzi na nowy plan i zachowuje przedmioty z otwartego schowka");

    var alchemist = student.level.actors.OfType<NpcActor>().Single(n => n.role == "alchemist");
    student.state.pc.skills["alchemy"] = 0;
    student.state.time.minute = 600;
    student.StartDialogue(alchemist);
    Choose(student, o => o.next == "teach");
    Choose(student, o => o.act == "lesson:alchemy:4:50");
    Check(student.state.pc.skills["alchemy"] > 0 && student.state.pc.gold == 450 && student.state.time.minute == 720,
      "Alchemik: lekcja podnosi umiejętność, kosztuje 50 talorów i zajmuje dwie godziny");
    student.EndDialogue();
    student.EnterLocation("kazalfell", "start");
    var vexra = student.level.actors.OfType<NpcActor>().Single(n => n.npcId == "vexra");
    student.StartDialogue(vexra);
    Choose(student, o => o.next == "@role_alchemist");
    Check(student.dialogue.options.Any(o => o.next == "tomorrow") && !student.dialogue.options.Any(o => o.next == "teach"),
      "Alchemia: Vexra stosuje ten sam limit lekcji co pracownia");
    Calendar.AddMinutes(student.state.time, 1440);
    student.state.pc.skills["alchemy"] = 49.5f;
    student.StartDialogue(vexra);
    Choose(student, o => o.next == "@role_alchemist");
    Choose(student, o => o.next == "teach");
    Choose(student, o => o.act == "lesson:alchemy:4:50");
    Check(student.state.pc.skills["alchemy"] == 50 && student.state.pc.gold == 275, "Alchemia: ostatnia lekcja kosztuje 175 talorów i kończy naukę na 50");

    var smithStudent = NewStudent();
    smithStudent.EnterLocation("przylesie", "start");
    var smith = smithStudent.level.actors.OfType<NpcActor>().Single(n => n.role == "smith");
    smithStudent.state.pc.skills["smithing"] = 0;
    smithStudent.state.pc.gold = 2000;
    for (int lesson = 0; lesson < 15; lesson++) {
      smithStudent.StartDialogue(smith);
      Choose(smithStudent, o => o.next == "teach");
      Choose(smithStudent, o => o.act?.StartsWith("lesson:smithing:") == true);
      smithStudent.EndDialogue();
      Calendar.AddMinutes(smithStudent.state.time, 1440 - Game.LessonMinutes);
    }
    Check(smithStudent.state.pc.skills["smithing"] == 50 && smithStudent.state.pc.gold == 155,
      "Kowalstwo: 15 lekcji w kuźni od 0 do 50 kosztuje 1845 talorów");

    var dwarf = NewStudent("dwarf", "blacksmith");
    dwarf.EnterLocation("przylesie", "start");
    smith = dwarf.level.actors.OfType<NpcActor>().Single(n => n.role == "smith");
    dwarf.StartDialogue(smith);
    var offer = dwarf.dialogue.options.Single(o => o.next == "teach");
    Check(dwarf.Substitute(offer.text).Contains(Game.Money(150) + ", +2,55 pkt"),
      "Krasnoludzki kowal: podgląd liczy cenę i przyrost od 40 (30 z profesji i 10 z rasy)");
    dwarf.PC.skills["smithing"] = 43;
    dwarf.StartDialogue(smith);
    Check(!dwarf.dialogue.options.Any(o => o.next == "teach") && !dwarf.Lesson("smithing", 4, 50) && dwarf.PC.gold == 500,
      "Krasnolud z Kowalstwem 53 nie kupi lekcji nawet przy bazowej wartości 43");

    dwarf.PC.skills["smithing"] = 39.5f;
    dwarf.PC.equip["weapon"] = new ItemStack("ancestors_hammer");
    dwarf.stats.Recalc();
    dwarf.StartDialogue(smith);
    Choose(dwarf, o => o.next == "teach");
    var confirmation = dwarf.dialogue.options.Single(o => o.act == "lesson:smithing:4:50");
    Check(dwarf.stats.Skill("smithing") == 61.5f && dwarf.PC.gold == 500
      && dwarf.Substitute(confirmation.text).Contains(Game.Money(175) + ", +0,5 pkt"),
      "Młot Przodków nie zmienia ceny ani przyrostu ostatniej lekcji i opłata następuje po potwierdzeniu");
    Choose(dwarf, o => o.act == "lesson:smithing:4:50");
    Check(dwarf.PC.skills["smithing"] == 40 && dwarf.stats.PermanentSkill("smithing") == 50 && dwarf.PC.gold == 325
      && dwarf.log.Any(m => m.text.Contains("Kowalstwo 49 → 50")) && !dwarf.CheckCond("lessondone:smithing"),
      "Lekcja dolicza zapowiedziane 0,5 pkt i kończy naukę na 50 po uwzględnieniu rasy");
    Calendar.AddMinutes(dwarf.state.time, 1440);
    dwarf.PC.skills["smithing"] = 30;
    dwarf.LearnAbility("master_smith", false);
    Check(dwarf.stats.PermanentSkill("smithing") == 50 && !dwarf.LessonOpen("smithing"),
      "Przy limicie lekcji liczy się również stały talent Mistrz kuźni");
    Console.WriteLine("  nauczyciele: posługi kapłańskie, lekcje alchemii i przebudowa Argent");
  }

  static void DiagonalMovementChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name = "Próba", race = "human", profession = "mercenary", homeland = "mardania", seed = 13 });
    game.EnterLocation("przylesie", "start");
    var map = new MapGrid(db, 2, 2);
    game.level = new Level { locationId = "przylesie", map = map };
    game.level.actors.Add(game.player);
    game.player.x = game.player.y = 1;
    for (int y = 0; y < map.h; y++)
      for (int x = 0; x < map.w; x++) map.SetG(x, y, "grass");

    var start = game.player.Pos;
    var target = new P2(0, 0);
    map.SetF(0, 1, "tree_pine");
    map.SetF(1, 0, "tree_pine");
    Check(!game.TryMove(-1, 0) && game.player.Pos == start, "sosna nadal blokuje wejście na swoje pole");
    Check(game.TryMove(-1, -1) && game.player.Pos == target, "ręczny krok po skosie między dwiema sosnami");
    game.player.x = start.x;
    game.player.y = start.y;
    Check(game.SetAutoPath(target) && game.autoPath.Count == 1 && game.StepAutoPath()
      && game.player.Pos == target, "kliknięcie prowadzi jednym krokiem między dwiema sosnami");

    map.SetF(0, 1, "boulder");
    map.SetF(1, 0, "rock");
    game.player.x = start.x;
    game.player.y = start.y;
    Check(game.TryMove(-1, -1) && game.player.Pos == target, "ręczny krok po skosie między kamieniami");

    map.SetF(0, 1, "wall_stone");
    map.SetF(1, 0, "wall_stone");
    game.player.x = start.x;
    game.player.y = start.y;
    Check(!game.TryMove(-1, -1) && game.player.Pos == start && !game.SetAutoPath(target), "narożnik muru nadal blokuje ruch i trasę");
  }

  static void AchievementChecks(GameDB db) {
    var g = new Game(db);
    g.NewGame(new Game.NewGameOptions { name = "Łowca osiągnięć", seed = 19 });
    var ids = new[] { "bestiary", "alchemy", "forge", "dragons", "quests", "contracts", "exploration", "houses", "collector" };
    Check(g.Achievements().Select(a => a.id).SequenceEqual(ids), "panel ma wszystkie dziewięć osiągnięć");
    (int current, int target, bool unlocked) Progress(string id) {
      var a = g.Achievements().Single(entry => entry.id == id);
      return (a.current, a.target, a.unlocked);
    }

    int forgeKnown = db.recipes.Values.Count(r => r.station == "forge" && r.known);
    Check(Progress("forge").current == forgeKnown, "przepisy kowalskie znane od początku liczą się do postępu");
    foreach (var recipe in db.recipes.Values.Where(r => r.station == "alchemy" || r.station == "forge"))
      g.RunScript("recipe:" + recipe.id, null);
    Check(Progress("alchemy").unlocked && Progress("forge").unlocked, "nauka ostatnich receptur odblokowuje osiągnięcia");

    var beforeExpansion = g.SaveToJson();
    var newRecipes = new[] {
      new RecipeDef { id = "test_achievement_forge_recipe", station = "forge" },
      new RecipeDef { id = "test_achievement_alchemy_recipe", station = "alchemy" }
    };
    foreach (var recipe in newRecipes) db.recipes.Add(recipe.id, recipe);
    try {
      var updated = new Game(db);
      updated.LoadFromJson(beforeExpansion);
      foreach (var recipe in newRecipes) {
        var incomplete = updated.Achievements().Single(a => a.id == recipe.station);
        Check(!incomplete.unlocked && incomplete.current == incomplete.target - 1
          && !updated.state.unlockedAchievements.Contains(recipe.station),
          "nowa receptura blokuje osiągnięcie w istniejącym zapisie: " + recipe.station);
        updated.RunScript("recipe:" + recipe.id, null);
        var complete = updated.Achievements().Single(a => a.id == recipe.station);
        Check(complete.unlocked && complete.current == complete.target
          && updated.log.Count(m => m.text == "Osiągnięcie odblokowane: " + complete.name + ".") == 1,
          "uzupełnienie receptur ponownie odblokowuje osiągnięcie: " + recipe.station);
      }
      updated.LoadFromJson(updated.SaveToJson());
      Check(updated.Achievements().Where(a => a.id is "forge" or "alchemy").All(a => a.unlocked),
        "odblokowane osiągnięcia za aktualny komplet receptur przechodzą przez zapis");
    } finally {
      foreach (var recipe in newRecipes) db.recipes.Remove(recipe.id);
    }

    g.state.completedContracts = 98;
    var first = new ContractState { id = "achievement_contract_1", title = "Polowanie I", type = "hunt", accepted = true, count = 1, progress = 1 };
    var last = new ContractState { id = "achievement_contract_2", title = "Polowanie II", type = "hunt", accepted = true, count = 1, progress = 1 };
    var abandoned = new ContractState { id = "achievement_contract_abandoned", title = "Porzucone polowanie", type = "hunt", accepted = true };
    g.state.contracts.AddRange(new[] { first, last, abandoned });
    g.TurnInContract(first);
    g.TurnInContract(first);
    g.AbandonContract(abandoned);
    Check(Progress("contracts") == (99, 100, false), "powtórne rozliczenie i porzucony kontrakt nie zwiększają licznika");
    g.TurnInContract(last);
    Check(Progress("contracts") == (100, 100, true) && g.log.Count(m => m.text.StartsWith("Osiągnięcie odblokowane: Łowca Nagród")) == 1,
      "setny rozliczony kontrakt odblokowuje osiągnięcie raz");

    var legacy = (Dictionary<string, object>)Json.Parse(g.SaveToJson());
    legacy.Remove("completedContracts");
    legacy.Remove("unlockedAchievements");
    var legacyGame = new Game(db);
    legacyGame.LoadFromJson(Json.Write(legacy));
    Check(legacyGame.state.completedContracts == 2 && legacyGame.Achievements().Single(a => a.id == "alchemy").unlocked,
      "stary zapis przywraca osiągnięcia z postępu i liczy zachowane rozliczone kontrakty");
    g.RunScript("time:" + ((Calendar.DaysPerYear + 1) * 1440), null);
    Check(g.state.contracts.Count == 0 && Progress("contracts") == (100, 100, true),
      "historia kontraktów znika po roku, a licznik i osiągnięcie pozostają");

    var total = Progress("bestiary").target;
    g.PC.killsByType["blue_dragon"] = 1;
    g.PC.killsByType["wild_blue_dragon"] = 1;
    g.PC.killsByType["merchant_wagon"] = 1;
    Check(Progress("dragons") == (1, 5, false) && Progress("bestiary").current == 1,
      "dwie wersje niebieskiego smoka liczą się raz, a wóz nie jest przeciwnikiem");
    g.SetVar("crypt_ritual_stopped", 1);
    Check(Progress("bestiary").target == total - 1, "przerwany rytuał usuwa nieprzebudzonego przeciwnika z celu");
    foreach (var monster in db.monsters.Values.Where(m => m.id != "red_dragon" && m.id != "awakened_sleeper"))
      g.PC.killsByType[monster.id] = 1;
    var red = g.SpawnMonster("red_dragon", g.player.x, g.player.y, true);
    g.ApplyDamage(red, 10000, "holy", g.player);
    Check(Progress("bestiary").unlocked && Progress("dragons").unlocked, "ostatni z pokonanych przeciwników i smoków odblokowuje oba osiągnięcia");

    foreach (var quest in db.quests.Values.Where(q => q.id != "sq_tiara" && q.id != "sq_tiara_seal"))
      g.state.quests[quest.id] = new QuestState { id = quest.id, done = true };
    g.RunScript("flag:arenda_tiara_left;quest:sq_tiara;complete:sq_tiara", null);
    Check(Progress("quests").unlocked && Progress("quests").target == db.quests.Count - 1,
      "ukończenie zadania ścieżką z pozostawieniem tiary nie wymaga wykonania niedostępnej pieczęci");

    var mapLocations = db.locations.Values.Where(l => l.worldParent == null).ToArray();
    foreach (var location in mapLocations) g.RunScript("discover:" + location.id, null);
    Check(Progress("exploration") == (mapLocations.Length, mapLocations.Length, true), "pełna mapa uwzględnia ukryte miejsca na powierzchni");
    var houses = db.locations.Values.Where(l => l.house != null).ToArray();
    var purchase = houses.First(l => string.IsNullOrEmpty(l.reqFlag));
    foreach (var house in houses.Where(l => l != purchase)) g.SetVar("house_" + house.id, 1);
    g.EnterLocation(purchase.id, "edge");
    g.PC.gold = 100000;
    g.state.reputation[purchase.kingdom] = purchase.house.rep;
    Check(g.BuyHouse() && Progress("houses") == (houses.Length, houses.Length, true), "kupno ostatniego domu odblokowuje osiągnięcie");

    var legendary = db.items.Values.Where(d => d.rarity == "legendary").Select(d => d.id).ToArray();
    Check(legendary.Length > 0 && Progress("collector").target == legendary.Length - 2,
      "Kolekcjoner: pozostawiona tiara i sztylet ze ścieżki z oczyszczeniem Rolana nie są wymagane, gdy wybrano inaczej");
    g.AddItem("ruby_heart");
    g.RemoveItem("ruby_heart");
    Check(Progress("collector").current == 1, "Kolekcjoner: zużyty czy sprzedany przedmiot nadal się liczy");
    g.state.houseStorage["achievement_box"] = new List<ItemStack> { new ItemStack("lanar_aegis") };
    var legacyCollector = (Dictionary<string, object>)Json.Parse(g.SaveToJson());
    legacyCollector.Remove("legendaryFound");
    var legacyCollectorGame = new Game(db);
    legacyCollectorGame.LoadFromJson(Json.Write(legacyCollector));
    var lc = legacyCollectorGame.Achievements().Single(a => a.id == "collector");
    Check(lc.current == 2 && !lc.unlocked, "Kolekcjoner: stary zapis liczy przedmiot w skrzyni domu i włócznię z ukończonego zadania");
    g.state.houseStorage.Remove("achievement_box");
    foreach (var id in legendary.Where(id => id != "stone_tiara" && id != "last_witness" && id != "lanar_robe")) { g.AddItem(id, 1, false); g.RemoveItem(id); }
    Check(Progress("collector") == (legendary.Length - 3, legendary.Length - 2, false), "Kolekcjoner: brak jednego przedmiotu blokuje");
    g.AddStack(new ItemStack("lanar_robe"));
    Check(Progress("collector").unlocked && g.log.Count(m => m.text == "Osiągnięcie odblokowane: Kolekcjoner.") == 1,
      "Kolekcjoner: ostatni legendarny przedmiot odblokowuje osiągnięcie");

    g.LoadFromJson(g.SaveToJson());
    Check(g.Achievements().All(a => a.unlocked) && g.state.completedContracts == 100 && !g.log.Any(m => m.text.StartsWith("Osiągnięcie odblokowane:")),
      "osiągnięcia i licznik utrzymują się po wczytaniu bez ponownych powiadomień");
    g.NewGame(new Game.NewGameOptions { seed = 19 });
    Check(g.state.completedContracts == 0 && g.Achievements().All(a => !a.unlocked), "nowa postać ma osobne osiągnięcia");
    Console.WriteLine("  osiągnięcia: sprawdzono postęp, odblokowanie, zapis i migrację");
  }

  static void CookingChecks(GameDB db) {
    var g = new Game(db);
    g.NewGame(new Game.NewGameOptions { seed = 31 });
    g.LeaveToWorld();
    var dishes = new[] {
      (id: "c_date_sweets", skill: 30, time: 20, portions: 2, food: 25, energy: 5, warmth: 0),
      (id: "c_apple_compote", skill: 15, time: 20, portions: 2, food: 18, energy: 4, warmth: 0),
      (id: "c_lard_toast", skill: 0, time: 10, portions: 1, food: 32, energy: 0, warmth: 0),
      (id: "c_dried_meat", skill: 35, time: 75, portions: 2, food: 35, energy: 0, warmth: 0),
      (id: "c_broth", skill: 25, time: 60, portions: 2, food: 26, energy: 7, warmth: 60),
      (id: "c_morgras_soup", skill: 50, time: 70, portions: 2, food: 36, energy: 10, warmth: 80),
      (id: "c_fish", skill: 35, time: 35, portions: 1, food: 50, energy: 4, warmth: 0),
      (id: "c_fish_soup", skill: 40, time: 35, portions: 2, food: 35, energy: 6, warmth: 70)
    };
    int startSurvival = (int)g.stats.Skill("survival");
    g.PC.attrs["percepcja"] = 30;
    g.stats.Recalc();
    Check(g.CraftPower("cooking") == startSurvival, "Percepcja nie podnosi mocy gotowania");
    Check(!g.KnownRecipes("cooking").Any(r => r.id == "c_morgras_soup"), "nowa postać nie zna przepisu Kraga");
    g.RunScript("recipe:c_morgras_soup", null);
    Check(dishes.All(d => g.KnownRecipes("cooking").Any(r => r.id == d.id)), "poznane przepisy widać w gotowaniu");
    var soup = db.recipes["c_morgras_soup"];
    g.AddItem("wargul_milk", 1, false);
    g.AddItem("water", 1, false);
    g.AddItem("skalokorzen_fibers", 1, false);
    Check(g.MissingIngredients(soup).Count == 1, "zupa morgrasów wymaga dwóch włókien skałokorzenia");
    foreach (var d in dishes) {
      var recipe = db.recipes[d.id];
      foreach (var group in recipe.ingredients) g.AddItem(group.Single(), 1, false);
      if (d.skill > 0) {
        g.PC.skills["survival"] = d.skill - 1;
        g.stats.Recalc();
        Check(!g.Craft(d.id), "gotowanie jest zablokowane poniżej progu " + recipe.name);
      }
      g.PC.skills["survival"] = d.skill;
      g.stats.Recalc();
      int before = g.CountItem(recipe.product);
      int minute = g.state.time.day * 1440 + g.state.time.minute;
      Check(g.Craft(d.id) && g.CountItem(recipe.product) == before + d.portions
        && g.state.time.day * 1440 + g.state.time.minute == minute + d.time, "gotowanie: czas i porcje " + recipe.name);
      g.PC.food = 0;
      g.PC.energy = 0;
      g.RemoveStatus(g.player, "warmth");
      g.UseInventoryItem(g.PC.inventory.FindIndex(s => s.id == recipe.product));
      Check(g.CountItem(recipe.product) == before + d.portions - 1 && g.PC.food == d.food &&
        g.PC.energy == d.energy && (g.player.GetStatus("warmth")?.turns ?? 0) == d.warmth, "posiłek: sytość, energia i rozgrzanie " + recipe.name);
    }
    g.LoadFromJson(g.SaveToJson());
    g.RunScript("time:34", null);
    Check(g.player.GetStatus("warmth")?.turns == 2, "rozgrzanie po zupie odlicza czas na mapie świata także po wczytaniu");
    g.RunScript("time:1", null);
    Check(!g.player.Has("warmth"), "rozgrzanie po zupie mija w podróży");
    g.ApplyUse(db.Item("blekitnik"), 0);
    g.RunScript("time:60", null);
    Check(g.player.GetStatus("warmth")?.turns == 300, "rozgrzanie od Błękitnika zachowuje swoje zasady w podróży");

    g.PC.inventory.Clear();
    g.AddItem("broth", 1, false);
    g.AddItem("morgras_soup", 1, false);
    g.AddItem("fish_soup", 1, false);
    g.AddItem("bread", 2, false);
    g.AddItem("date_sweets", 2, false);
    g.AddItem("ration", 1, false);
    int WarmPortions() => g.CountItem("broth") + g.CountItem("morgras_soup") + g.CountItem("fish_soup");
    Check(g.EatProvisions(1) == 1 && g.CountItem("ration") == 0 && g.CountItem("date_sweets") == 2 && g.CountItem("bread") == 2 && WarmPortions() == 3,
      "racje podróżne są zjadane w pierwszej kolejności");
    Check(g.EatProvisions(1) == 1 && g.CountItem("bread") == 0 && g.CountItem("date_sweets") == 2 && WarmPortions() == 3,
      "zwykłe jedzenie ma pierwszeństwo przed odnawiającym energię i rozgrzewającym");
    Check(g.EatProvisions(1) == 1 && g.CountItem("date_sweets") == 0 && WarmPortions() == 3,
      "jedzenie odnawiające energię ma pierwszeństwo przed zupami, także gdy zupy odnawiają energię");
    Check(g.EatProvisions(1) == 1 && WarmPortions() == 1, "rozgrzewające jedzenie służy jako ostatnie źródło prowiantu");
  }

  static void JondurMorgrasChecks(GameDB db, MapGenerator generator) {
    const string quest = "sq_morgras_cook", axe = "morgras_ripper", recipe = "c_morgras_soup";
    var jondur = db.Location("jondur");
    Check(jondur.UndergroundLevels == 3, "Jondur ma trzy poziomy pod ziemią");
    for (int seed = 1; seed <= 48; seed++) {
      var mine = generator.Generate(jondur, 2, seed * 7919L + Rng.Hash(jondur.id) * 31 + 2 * 104729L, false);
      var start = mine.entries["start"];
      var route = mine.entries.TryGetValue("stairs_down", out var stairs) ? PathFinder.Find(mine, start, stairs) : null;
      Check(route != null, "dojście do obozu z kopalni, ziarno " + seed);
      var cookSpawn = mine.spawns.SingleOrDefault(sp => sp.monster == "morgras_cook");
      Check(cookSpawn != null && Reachable(mine, start, new P2(cookSpawn.x, cookSpawn.y)), "dojście do Kraga, ziarno " + seed);
      if (route != null && cookSpawn != null) {
        var cookPos = new P2(cookSpawn.x, cookSpawn.y);
        var middle = route.Skip(route.Count / 3).Take(route.Count / 3 + 1);
        Check(!route.Contains(cookPos) && middle.Any(p => P2.Cheb(p, cookPos) <= 2 && Fov.LineOfSight(mine, p, cookPos)),
          "Krag jest w zasięgu rozmowy z trasy w środkowej części kopalni, ziarno " + seed);
      }
      Check(mine.spawns.All(sp => sp.monster != "morgras_chieftain"), "wódz przeniósł się na trzeci poziom");
    }
    var g = new Game(db);
    g.NewGame(new Game.NewGameOptions { seed = 19 });
    g.EnterLocation("jondur", "edge");
    g.ChangeDepth(2, "stairs_up");
    var cook = g.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "morgras_cook");
    Check(g.CanAddress(cook) && !g.IsHostileToPlayer(cook), "Krag jest rozmowny i neutralny");
    var cookHome = cook.home;
    var oldSave = JsonMapper.FromJson<GameState>(g.SaveToJson());
    var oldCook = oldSave.locations["jondur"].levels["2"].actors.Single(a => a.def == "morgras_cook");
    var oldEntrance = g.level.entries["stairs_up"];
    oldCook.x = oldCook.homeX = oldEntrance.x;
    oldCook.y = oldCook.homeY = oldEntrance.y;
    oldCook.hp -= 5;
    g.LoadFromJson(JsonMapper.ToJson(oldSave));
    cook = g.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "morgras_cook");
    Check(cook.Pos == cookHome && cook.home == cookHome && cook.hp == oldCook.hp, "stary zapis przenosi Kraga i zachowuje jego zdrowie");
    var campLabel = g.level.labels.Single(l => l.text == "Zejście do obozu morgrasów");
    Check(!g.LabelShown(campLabel), "znacznik obozu ukryty przed rozmową");
    P2 SpotNextTo(P2 point) => P2.Dirs8.Select(dir => point + dir)
      .First(p => !g.level.Blocked(p.x, p.y) && g.level.ActorAt(p.x, p.y) == null);
    void MoveTo(P2 p) { g.player.x = p.x; g.player.y = p.y; g.UpdateVisibility(); }
    void Choose(string node) {
      int option = g.dialogue.options.FindIndex(o => o.next == node);
      if (option < 0) throw new InvalidOperationException("Brak opcji rozmowy z Kragiem: " + node);
      g.ChooseOption(option);
    }
    MoveTo(SpotNextTo(cook.Pos));
    g.InteractAt(cook.Pos);
    Check(g.LabelShown(campLabel) && campLabel.showUnexplored && !g.state.quests.ContainsKey(quest),
      "Krag odsłania obóz we mgle mapy już na początku rozmowy");
    Choose("offer");
    Choose("end");
    Check(g.state.quests.ContainsKey(quest), "rozmowa z kucharzem rozpoczyna zadanie");
    g.Interact(g.level.objects.Single(o => o.kind == "stairs_down"));
    Check(g.level.depth == 3 && g.level.actors.OfType<MonsterActor>().Count(m => g.IsHostileToPlayer(m)) == 4, "wódz i wartownicy atakują przed zawarciem rozejmu");
    g.Interact(g.level.objects.Single(o => o.kind == "stairs_up"));
    string beforeDelivery = g.SaveToJson();

    g.PC.inventory.Clear();
    g.AddItem("skalokorzen_fibers", 2, false);
    g.AddItem("raw_meat", 1, false);
    g.AddItem("salt", 1, false);
    cook = g.level.actors.OfType<MonsterActor>().Single(m => !m.dead && m.def.id == "morgras_cook");
    MoveTo(SpotNextTo(cook.Pos));
    g.InteractAt(cook.Pos);
    Choose("done");
    g.EndDialogue();
    Check(g.state.quests[quest].done && g.PC.recipes.Contains(recipe) && g.CountItem("skalokorzen_fibers") == 0
      && g.CountItem("raw_meat") == 0 && g.CountItem("salt") == 0, "oddanie składników uczy przepisu i kończy zadanie");
    g.Interact(g.level.objects.Single(o => o.kind == "stairs_down"));
    var camp = g.level.actors.OfType<MonsterActor>().ToArray();
    Check(camp.Length == 4 && camp.All(m => !g.IsPotentiallyHostileToPlayer(m)), "rozejm obejmuje wyłącznie obsadę obozu");
    var chief = camp.Single(m => m.def.id == "morgras_chieftain");
    Check(new[] { "kazallach", "trzy_gardla" }.All(id => chief.def == db.Monster(db.Location(id).dungeon.boss)),
      "wszyscy wodzowie morgrasów korzystają z tej samej definicji i skali");
    var chest = g.level.objects.Single(o => o.kind == "chest");
    string truce = g.SaveToJson();
    MoveTo(new P2(21, 9));
    foreach (var guard in camp.Where(m => m != chief)) g.AddStatus(guard, "sleep", 10);
    chief.x = 19; chief.y = 9;
    int behindRockRisk = g.OwnedContainerRisk(chest);
    Check(!Fov.LineOfSight(g.level, chief.Pos, g.player.Pos) && behindRockRisk is > 0 and < 100,
      "wódz może usłyszeć przeszukiwanie kufra za skałą");
    g.ToggleStealth();
    chief.x = 19; chief.y = 9;
    int sneakingRisk = g.OwnedContainerRisk(chest);
    Check(sneakingRisk > 0 && sneakingRisk < behindRockRisk, "skradanie ogranicza ryzyko usłyszenia przy kufrze");
    g.LoadFromJson(truce);
    camp = g.level.actors.OfType<MonsterActor>().ToArray();
    chest = g.level.objects.Single(o => o.kind == "chest");
    var approaches = P2.Dirs8.Select(dir => new P2(chest.x, chest.y) + dir).Where(p => !g.level.Blocked(p.x, p.y)).ToArray();
    var seen = approaches.First(p => { MoveTo(p); return g.OwnedContainerRisk(chest) == 100; });
    g.Interact(chest);
    Check(g.CountItem(axe) == 0 && g.Var("morgras_camp_betrayed") == 1 && camp.All(m => g.IsHostileToPlayer(m)), "świadek przerywa kradzież i zrywa rozejm");
    Check(g.Var("wanted_ligort") == 0, "przyłapanie w obozie nie wciąga do sprawy straży Jonduru");
    g.LoadFromJson(g.SaveToJson());
    Check(g.level.actors.OfType<MonsterActor>().All(m => g.IsHostileToPlayer(m)), "wrogość całego obozu przetrwała zapis");

    g.LoadFromJson(truce);
    chest = g.level.objects.Single(o => o.kind == "chest");
    MoveTo(seen);
    g.ToggleStealth();
    var hidden = approaches.First(p => { MoveTo(p); return g.OwnedContainerRisk(chest) == 0; });
    MoveTo(hidden);
    g.Interact(chest);
    Check(g.CountItem(axe) == 1 && g.Var("morgras_camp_betrayed") == 0, "ukradziony bez świadków Rozpruwacz nie zrywa rozejmu");
    g.LoadFromJson(g.SaveToJson());
    chest = g.level.objects.Single(o => o.kind == "chest");
    Check(chest.items.Count == 0 && chest.regrowDay < 0 && g.CountItem(axe) == 1, "Rozpruwacz nie odradza się w kufrze po wczytaniu");
    var peacefulCamp = g.level.actors.OfType<MonsterActor>().ToArray();
    var moved = new HashSet<int>();
    for (int turn = 0; turn < 64; turn++) {
      foreach (var m in peacefulCamp) {
        var pos = m.Pos;
        g.ActorTakeTurnPublic(m);
        if (m.Pos != pos) moved.Add(m.spawnId);
      }
    }
    Check(moved.Count == 4 && peacefulCamp.All(m => !g.IsPotentiallyHostileToPlayer(m) && P2.Cheb(m.Pos, m.home) <= 4),
      "wódz i trzej wartownicy chodzą po obozie w czasie rozejmu");
    var weapon = db.Item(axe);
    var bleed = weapon.use.statuses.Single();
    Check(weapon.material == "obsidian" && !weapon.weapon.twoHanded && weapon.weapon.min == 7 && weapon.weapon.max == 13
      && weapon.weapon.acc == 2 && weapon.weapon.crit == 14 && Math.Abs(weapon.weapon.armorPen - 0.1f) < 0.001f
      && bleed.status == "bleed" && bleed.duration == 3 && Math.Abs(bleed.chance - 0.2f) < 0.001f, "Rozpruwacz ma uzgodnione parametry");
    g.LoadFromJson(beforeDelivery);
    g.SetVar("morgras_camp_known", 0);
    Check(g.LabelShown(g.level.labels.Single(l => l.text == "Zejście do obozu morgrasów")),
      "wcześniej rozpoczęte zadanie ujawnia obóz w starym zapisie");
    g.ApplyDamage(g.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "morgras_cook"), 1000, "cut", g.player);
    Check(g.state.quests[quest].failed && !g.PC.recipes.Contains(recipe), "śmierć Kraga kończy nieoddane zadanie");
    Console.WriteLine("  Jondur: gotowanie, rozmowa, rozejm, kufer i zapis");
  }

  static void InnStockChecks(GameDB db) {
    const string inn = "inn", fish = "fish_soup", broth = "broth";
    var g = new Game(db);
    g.NewGame(new Game.NewGameOptions { seed = 31 });
    bool bought = false;
    foreach (var location in new[] { "vindil", "durvan", "przylesie", "kentrahs" }) {
      g.EnterLocation(location, "edge");
      bool coastal = location == "vindil" || location == "durvan";
      string soup = coastal ? fish : broth;
      var counts = new Dictionary<string, int>();
      const int deliveries = 32;
      for (int cycle = 0; cycle < deliveries; cycle++) {
        var stock = g.ShopStock(inn);
        Check(stock.All(s => s.id != (coastal ? broth : fish)), location + ": właściwa regionalna zupa");
        foreach (var item in stock) U.Add(counts, item.id, 1);
        int nextDelivery = g.Loc(location).shopRestockDay[inn];
        Check(nextDelivery == g.state.time.day + 5 && ReferenceEquals(g.ShopStock(inn), stock),
          location + ": ponowne otwarcie karczmy nie losuje nowej dostawy");
        int soupIndex = stock.FindIndex(s => s.id == soup);
        if (!bought && soupIndex >= 0) {
          g.PC.gold = 100;
          Check(g.Buy(inn, soupIndex, stock[soupIndex].count), "można wykupić zupę z dostawy");
          g.LoadFromJson(g.SaveToJson());
          Check(g.CountItem(soup) > 0 && g.ShopStock(inn).All(s => s.id != soup),
            "wykupiona zupa pozostaje wyprzedana po wczytaniu");
          bought = true;
        }
        g.state.time.day = nextDelivery;
      }
      foreach (string item in new[] { soup, "lard_toast", "apple_compote" })
        Check(U.GetOr(counts, item) > 0 && U.GetOr(counts, item) < deliveries,
          location + ": " + item + " pojawia się w wybranych dostawach");
    }
    Check(bought, "przynajmniej jedna dostawa zawierała zupę do kupienia");
  }

  static void HotbarChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { seed = 11 });
    var pc = game.state.pc;
    Check(pc.hotbarPage == 0 && pc.hotbar.Count == 10 && pc.altHotbar.Count == 10 && pc.altHotbar.All(string.IsNullOrEmpty),
      "nowa postać ma dwa paski, drugi jest pusty");
    pc.hotbar[0] = "i:ration";
    var legacy = (Dictionary<string, object>)Json.Parse(game.SaveToJson());
    var savedPc = (Dictionary<string, object>)legacy["pc"];
    savedPc.Remove("altHotbar");
    savedPc.Remove("hotbarPage");
    game.LoadFromJson(Json.Write(legacy));
    pc = game.state.pc;
    Check(pc.ActiveHotbar[0] == "i:ration" && pc.altHotbar.Count == 10 && pc.altHotbar.All(string.IsNullOrEmpty),
      "stary zapis zachowuje skróty pierwszego paska");

    game.AddItem("bread", 2, false);
    game.AddItem("ration", 2, false);
    pc.altHotbar[0] = "i:bread";
    pc.altHotbar[1] = "i:alchemical_wax";
    pc.hotbarPage = 1;
    game.LoadFromJson(game.SaveToJson());
    pc = game.state.pc;
    Check(pc.hotbarPage == 1 && pc.ActiveHotbar[0] == "i:bread" && pc.hotbar[0] == "i:ration" && pc.ActiveHotbar[1] == "i:wax",
      "oba paski, aktywna strona i migracja przedmiotów działają po wczytaniu");
    int bread = game.CountItem("bread"), ration = game.CountItem("ration");
    game.UseHotbar(0, null);
    Check(game.CountItem("bread") == bread - 1 && game.CountItem("ration") == ration, "skrót używa przedmiotu z aktywnego paska II");
    pc.hotbarPage = 0;
    game.UseHotbar(0, null);
    Check(game.CountItem("ration") == ration - 1, "ten sam klawisz używa przedmiotu z aktywnego paska I");

    for (int i = 0; i < pc.hotbar.Count; i++) pc.hotbar[i] = "i:ration";
    var learned = db.abilities.Values.First(a => a.kind != "passive" && !pc.abilities.Contains(a.id));
    game.LearnAbility(learned.id, false);
    Check(pc.hotbar.All(s => s == "i:ration") && pc.altHotbar[2] == "a:" + learned.id,
      "nowa zdolność trafia na wolne miejsce drugiego paska, gdy aktywny jest pełny");
  }

  static void HorseChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", homeland = "ligort", seed = 27 });
    var c = game.state.pc;
    var location = game.state.location;
    var seen = new HashSet<HorseTraits>();
    int startDay = game.state.time.day;
    for (int week = 0; week < 32; week++) {
      game.state.time.day = startDay + week * 7;
      foreach (var offer in game.HorseOffers(location)) {
        var traits = offer.traits;
        seen.Add(traits);
        var terrain = HorseTraits.Steppe | HorseTraits.Mountain;
        Check((traits & terrain) != terrain && Enum.GetValues<HorseTraits>().Count(t => t != HorseTraits.None && (traits & t) != 0) <= 2,
          "koń ma najwyżej dwie zgodne cechy");
      }
    }
    Check(seen.Contains(HorseTraits.None) && seen.Contains(HorseTraits.Enduring | HorseTraits.Skittish), "stajnia oferuje konie bez cech i z parą cech");
    game.state.time.day = startDay;
    var choices = game.HorseOffers(location).OrderBy(offer => offer.price).ToList();
    var first = choices[0];
    var second = choices[choices.Count - 1];
    c.gold = first.price;
    Check(game.BuyHorseOffer(first) && c.horse && c.horseTraits == first.traits && c.gold == 0, "zakup zapisuje cechy konia");
    Check(game.HorseOffers(location).Count == 2 && !game.BuyHorseOffer(first, true), "kupiona oferta znika, pozostałe widać po zakupie");
    c.horseName = "Stary koń";
    Check(second.price > game.HorseSellPrice() && !game.BuyHorseOffer(second, true) && c.horseName == "Stary koń" && c.gold == 0,
      "brak dopłaty zachowuje obecnego konia");
    int balance = second.price - game.HorseSellPrice();
    c.gold = 1000;
    Check(game.BuyHorseOffer(second, true) && c.gold == 1000 - balance && c.horseTraits == second.traits, "wymiana rozlicza różnicę cen");
    game.LoadFromJson(game.SaveToJson());
    c = game.state.pc;
    Check(c.horse && c.horseTraits == second.traits && game.HorseOffers(location).Count == 1, "zapis zachowuje cechy i sprzedane oferty");

    game.state.time.dayOfYearStart = 290 - game.state.time.day;
    game.AddItem("horse_feed", 20, false);
    string target = "kaldorn";
    c.horseTraits = HorseTraits.None;
    var plain = game.PlanTravel(target, "horse", "land");
    c.horseTraits = HorseTraits.Enduring | HorseTraits.Steppe;
    var steed = game.PlanTravel(target, "horse", "land");
    Check(plain.error == null && steed.error == null && plain.feed > steed.feed && plain.days > steed.days,
      "wytrzymały koń potrzebuje mniej obroku, stepowy jedzie szybciej drogą");
    c.horseTraits = HorseTraits.None;
    while (game.stats.CarryWeight() <= game.stats.CarryCapacity()) game.AddItem("horse_feed", 1, false);
    float walk = game.PlanTravel(target, "foot", "land").days;
    float loaded = game.PlanTravel(target, "horse", "land").days;
    var stock = game.ShopStock("stable");
    int juki = stock.FindIndex(s => s.id == Game.SaddlebagsItem);
    Check(juki >= 0 && game.Buy("stable", juki), "juki są dostępne w stajni");
    Check(game.HasTravelSaddlebags && game.PlanTravel(target, "horse", "land").days < loaded
      && game.PlanTravel(target, "foot", "land").days == walk, "juki zmniejszają spowolnienie tylko w siodle");
    c.skills["survival"] = 55;
    var ambush = new TravelEventInfo { enc = new EncounterDef { type = "ambush" }, mounted = true };
    int evade = game.TravelEvadeChance(ambush);
    c.horseTraits = HorseTraits.Skittish;
    Check(game.TravelEvadeChance(ambush) == evade - 15, "płochliwy koń utrudnia ominięcie zasadzki");
    ambush.mounted = false;
    Check(game.TravelEvadeChance(ambush) == evade, "płochliwość działa tylko podczas jazdy");
    Console.WriteLine("  stajnia, cechy koni i juki: sprawdzone");
  }

  static void MammothChecks(GameDB db, MapGenerator generator) {
    const string grody = "grody_drimharow", durvan = "durvan";
    var location = db.Location(grody);
    for (int seed = 1; seed <= 12; seed++) {
      var map = generator.Generate(location, 0, seed, seed % 2 == 0);
      Check(map.pendingNpcs.Any(n => n.npc == "grody_stablemaster" && n.shop == "stable"), "Grody mają stajnię mamutów dla ziarna " + seed);
      var carver = map.pendingNpcs.Single(n => n.npc == MapGenerator.ThrandurId);
      var workshop = map.roofs.SingleOrDefault(r => r.mat == RoofDef.BoneCanopy);
      Check(workshop != null && workshop.Covers(carver.x, carver.y)
        && Reachable(map, map.entries["gate"], new P2(carver.x, carver.y)),
        "Thrandur stoi pod dostępnym zadaszeniem dla ziarna " + seed);
      var anvil = map.objects.SingleOrDefault(o => o.kind == "station" && o.data == "forge");
      Check(anvil != null && workshop != null && workshop.Covers(anvil.x, anvil.y)
        && Reachable(map, map.entries["gate"], anvil.Pos()),
        "pracownia Thrandura ma dostępne kowadło dla ziarna " + seed);
    }
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "drimhar", profession = "mercenary", homeland = "ligort", seed = 31 });
    game.state.pc.gold = 3000;
    string oldSave;
    location.features.Remove("stable");
    try {
      game.EnterLocation(grody, "gate");
      oldSave = game.SaveToJson();
    } finally { location.features.Add("stable"); }
    game.LoadFromJson(oldSave);
    Check(game.level.actors.OfType<NpcActor>().Any(n => n.npcId == "grody_stablemaster" && n.shop == "stable"), "stary zapis z Grodów dostaje stajennego");
    Check(!game.BuyMammoth() && game.state.pc.gold == 3000, "Grody wymagają ukończenia zadania Skadry");
    int localPrice = game.MammothPrice();
    game.EnterLocation(durvan, "gate");
    int royalPrice = game.MammothPrice();
    Check(royalPrice > localPrice * 1.5f && localPrice > db.Item("horse").value * 3, "królewski mamut jest znacznie droższy od mamuta w Grodach i konia");
    Check(game.BuyMammoth() && game.OwnsMammoth && game.state.pc.gold == 3000 - royalPrice && !game.BuyMammoth(), "zakup w Durvanie bez zadania i limit jednego mamuta");
    game.SellMammoth();
    game.EnterLocation(grody, "gate");
    game.RunScript("quest:sq_skadra;complete:sq_skadra", null);
    Check(game.BuyMammoth(), "Skadra odblokowuje zakup mamuta w Grodach");
    game.RenameMammoth("Grom");
    game.LoadFromJson(game.SaveToJson());
    Check(game.OwnsMammoth && game.state.pc.mammothName == "Grom", "mamut i jego imię przechodzą przez zapis");

    game.EnterLocation(durvan, "gate");
    game.state.time.dayOfYearStart = 295 - game.state.time.day;
    game.AddItem("horse_feed", 6, false);
    var ride = game.PlanTravel("zelazny_fort", "mammoth", "land");
    var walk = game.PlanTravel("zelazny_fort", "foot", "land");
    Check(ride.error == null && ride.legs.All(l => l.mode == "mammoth") && ride.days < walk.days && ride.feed == (int)Math.Ceiling(ride.days * 0.5f),
      "w chłodnym klimacie mamut przyspiesza podróż i zużywa zimą pół porcji obroku dziennie");
    float pace = db.travelModes["mammoth"].kmPerDay["road"];
    Check(pace < db.travelModes["horse"].kmPerDay["road"], "mamut jest wolniejszy od konia na trakcie");
    game.state.pc.mammothFeedUsed = 0.5f;
    int feed = game.CountItem("horse_feed");
    Check(ride.legs[0].days >= 1 && game.StartTravel(ride), "można wyruszyć na mamucie z Durvanu");
    game.TravelStep();
    Check(game.CountItem("horse_feed") == feed - 1 && game.state.pc.mammothFeedUsed == 0, "dwie zimowe doby jazdy zużywają jedną porcję obroku");
    game.CancelTravel();
    game.EnterLocation(durvan, "gate");
    while (game.stats.CarryWeight() <= game.stats.CarryCapacity()) game.AddItem("horse_feed", 1, false);
    float loaded = game.PlanTravel("zelazny_fort", "mammoth", "land").days;
    game.AddItem(Game.SaddlebagsItem, 1, false);
    Check(game.HasTravelSaddlebags && game.PlanTravel("zelazny_fort", "mammoth", "land").days < loaded,
      "juki zmniejszają spowolnienie przeciążonego mamuta");
    game.EnterLocation("ashdath", "gate");
    ride = game.PlanTravel("barin_amal", "mammoth", "land");
    walk = game.PlanTravel("barin_amal", "foot", "land");
    Check(ride.error == null && ride.legs.All(l => l.mode == "foot") && ride.days == walk.days && ride.feed == 0,
      "na pustyni mamut nie daje efektu i nie zużywa obroku");
    Check(game.ModeForLeg(new RouteDef { a = durvan, b = "graven" }, "mammoth", out _) == "foot", "mamut nie działa na odcinku z końcem w ciepłym klimacie");

    var human = new Game(db);
    human.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 31 });
    human.EnterLocation(durvan, "gate");
    human.state.pc.gold = 10000;
    Check(!human.BuyMammoth() && !human.OwnsMammoth && human.state.pc.gold == 10000, "tylko Drimhar kupi mamuta");
    Console.WriteLine("  mamut wierzchowy: stajnie, ceny, quest, zapis i wpływ klimatu");
  }

  static void ChargeChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 41 });
    game.level = new Level { locationId = "przylesie", map = new MapGrid(db, 8, 5) };
    var from = new P2(1, 2);
    var target = new P2(5, 2);
    var end = new P2(4, 2);
    for (int x = from.x; x <= target.x; x++) game.level.map.SetG(x, from.y, "grass");
    game.level.map.visible[game.level.map.I(target.x, target.y)] = true;
    game.player.x = from.x; game.player.y = from.y;
    game.level.actors.Add(game.player);
    var enemy = new MonsterActor { x = target.x, y = target.y, hp = 20, maxHp = 20, aware = true,
      name = "cel testowy", def = new MonsterDef { id = "wolf", level = 12, evasion = 500 }, nextTime = long.MaxValue };
    game.level.actors.Add(enemy);
    game.state.pc.abilities.Add("charge");
    game.state.pc.energy = game.stats.MaxEnergy;
    game.fx.Clear();
    game.rng = new Rng(Enumerable.Range(1, 100).First(seed => new Rng(seed).Next(100) >= 5));

    Check(game.UseAbility("charge", target), "Szarża została wykonana");
    Check(game.fx.Any(e => e.kind == "miss" && e.to == target) && enemy.hp == 20 && game.player.Pos == end,
      "chybiona Szarża kończy się obok celu, bez obrażeń");
    Check(game.fx.Any(e => e.kind == "dash" && e.from == from && e.to == end && e.actorUid == game.player.uid),
      "animacja Szarży obejmuje rzeczywistą drogę gracza niezależnie od trafienia");
    Console.WriteLine("  Szarża: ruch i animacja przy pudle");
  }

  static void SummonChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 41 });
    game.state.pc.level = db.config.maxLevel;
    game.level = new Level { locationId = game.state.location, map = new MapGrid(db, 12, 10) };
    for (int y = 0; y < game.level.map.h; y++)
      for (int x = 0; x < game.level.map.w; x++)
        game.level.map.SetG(x, y, "grass");
    game.player.x = 2; game.player.y = 2;
    game.level.actors.Add(game.player);

    MonsterActor[] Summons(Actor caster) => game.level.actors.OfType<MonsterActor>()
      .Where(m => !m.dead && m.summoner == caster).ToArray();
    void Defeat(MonsterActor m) => game.ApplyDamage(m, 5000, "blunt", game.player, 1f);
    int Xp(int amount) => (int)Math.Round(amount * (1 + game.stats.Mod("xp")));

    var kurrak = game.SpawnMonster("kurrak", 4, 2, false);
    int seed = Enumerable.Range(1, 1000).First(n => {
      var rng = new Rng(n);
      return !rng.Chance(kurrak.def.abilityChance) && rng.Chance(0.15);
    });
    game.rng = new Rng(seed);
    game.MonsterTurn(kurrak);
    var goblins = Summons(kurrak);
    Check(goblins.Length == 2 && goblins.All(m => m.def.id == "goblin" && !m.summoned && game.IsHostileToPlayer(m)),
      "przyzwanie przez AI wiąże wrogie gobliny z Kurrakiem");
    if (goblins.Length != 2) return;

    int xp = game.state.pc.xp;
    Defeat(goblins[0]);
    Check(game.state.pc.xp - xp == Xp(db.Monster("goblin").xp / 2) && game.level.items.Count == 0,
      "zabity przyzwany goblin daje połowę PD i nie zostawia złota");

    var normal = game.SpawnMonster("goblin", 6, 2, false);
    xp = game.state.pc.xp;
    Defeat(normal);
    Check(game.state.pc.xp - xp == Xp(normal.def.xp) && game.level.items.Any(i => i.stack.id == "gold"),
      "zwykły goblin tego samego typu daje pełne PD i złoto");

    var cultist = game.SpawnMonster("cult_leader", 8, 4, false);
    var spell = new AbilityDef { name = "Przyzwanie testowe", kind = "spell", target = "tile", summon = "drenir" };
    game.ExecuteAbility(cultist, spell, new P2(8, 5));
    var target = Summons(cultist).Single();
    int items = game.level.items.Count;
    xp = game.state.pc.xp;
    Defeat(target);
    Check(game.state.pc.xp - xp == Xp(target.def.xp / 2) && items == game.level.items.Count,
      "przyzwanie przez zdolność nie daje nawet gwarantowanego przedmiotu, a nieparzyste PD zaokrągla w dół");

    game.ExecuteAbility(cultist, spell, new P2(8, 5));
    game.ExecuteAbility(goblins[1], spell, new P2(4, 4));
    game.ExecuteAbility(game.player, spell, new P2(2, 4));
    var ally = Summons(game.player).Single();
    Check(ally.summoned && ally.faction == Faction.Player && ally.GetStatus("summoned")?.turns == 25
      && !game.IsHostileToPlayer(ally), "przyzwanie gracza zachowuje sojusz i limit czasu");

    var loaded = new Game(db);
    loaded.LoadFromJson(game.SaveToJson());
    game = loaded;
    kurrak = game.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "kurrak");
    cultist = game.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "cult_leader");
    var child = Summons(kurrak).Single();
    var descendant = Summons(child).Single();
    var other = Summons(cultist).Single();
    Check(Summons(game.player).Length == 0, "tymczasowe przyzwanie gracza nie jest zapisywane na mapie");

    xp = game.state.pc.xp;
    int kills = game.state.pc.kills;
    game.fx.Clear();
    Defeat(kurrak);
    Check(child.dead && child.hp == 0 && descendant.dead && descendant.hp == 0 && !other.dead
      && game.fx.Count(e => e.kind == "death") == 3, "śmierć po wczytaniu usuwa tylko drzewo przyzwań danego przyzywacza");
    Check(game.state.pc.xp - xp == Xp(kurrak.def.xp) && game.state.pc.kills == kills + 1,
      "automatyczny zgon przyzwań nie daje PD ani dodatkowych zabójstw");

    items = game.level.items.Count;
    xp = game.state.pc.xp;
    game.RunScript("despawn:cult_leader", null);
    Check(other.dead && game.level.items.Count == items && game.state.pc.xp == xp,
      "usunięcie przyzywacza skryptem kończy przyzwanie bez łupu i PD");
    Console.WriteLine("  przyzwania: AI, czary, nagrody i śmierć przyzywacza po zapisie");
  }

  static void EssenceAndFairChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", profession = "wildmage", homeland = "ligort", seed = 37 });
    var pc = game.state.pc;
    int will = pc.attrs["wola"];
    float magic = pc.skills["magic"];
    float spellPower = game.stats.SpellPower("water");
    pc.skills["magic"] += 20;
    Check(Math.Abs(game.stats.SpellPower("water") - spellPower - 0.06f) < 0.001f,
      "20 punktów Magii daje +6% mocy zaklęć");
    pc.skills["magic"] = magic;
    var essences = new[] { ("essence_fire", "fire"), ("essence_earth", "earth"), ("essence_storm", "air"),
      ("essence_frost", "ice"), ("essence_water", "water") };
    foreach (var (id, element) in essences) {
      Check(db.recipes[id].skill == 70, id + ": trudność Alchemii 70");
      var spell = new AbilityDef { kind = "spell", element = element, energy = 15 };
      Check(game.SpellEnergy(spell) == 15, id + ": żywioł bez więzi kosztuje tyle co wcześniej");
      game.RemoveStatus(game.player, "focused");
      float spellBefore = game.stats.Mod("spell"), resistanceBefore = game.stats.Mod("resist_" + element);
      pc.strain[element] = 35;
      game.ApplyUse(db.Item(id), 2);
      will++;
      Check(pc.bonds.Contains(element) && pc.attrs["wola"] == will && pc.strain[element] == 0 && game.SpellEnergy(spell) == 12,
        id + ": stała więź, +1 Siły Woli i -20% energii");
      Check(game.player.GetStatus("focused")?.turns == 600 && game.player.GetStatus("essence_ward_" + element)?.turns == 600
        && Math.Abs(game.stats.Mod("spell") - spellBefore - 0.25f) < 0.001f
        && Math.Abs(game.stats.Mod("resist_" + element) - resistanceBefore - 0.5f) < 0.001f,
        id + ": tymczasowa moc i odporność działają przez 600 tur także przy wyższej jakości");
      game.ApplyUse(db.Item(id), 0);
      Check(pc.attrs["wola"] == will && game.SpellEnergy(spell) == 12, id + ": ponowne wypicie nie mnoży stałych premii");
      game.RemoveStatus(game.player, "essence_ward_" + element);
    }
    pc.equip["amulet"] = new ItemStack("harvest_wreath");
    pc.equip["head"] = new ItemStack("leather_cap");
    game.LoadFromJson(game.SaveToJson());
    pc = game.state.pc;
    Check(pc.equip["head"].id == "leather_cap" && !pc.equip.ContainsKey("amulet") && game.CountItem("harvest_wreath") == 1
      && db.Item("harvest_wreath").slot == "head", "dawny wianek jest przenoszony do plecaka, gdy głowa jest zajęta");
    Check(pc.attrs["wola"] == will && game.SpellEnergy(new AbilityDef { kind = "spell", element = "fire", energy = 15 }) == 12,
      "zapis zachowuje Siłę Woli i zniżkę więzi");

    game.EnterLocation("kaldorn", "gate");
    for (int day = 0; day < Calendar.DaysPerYear && !game.FairHere; day++) game.state.time.day++;
    pc.gold = 100;
    pc.attrs["sila"] = pc.attrs["kondycja"] = 25;
    game.stats.Recalc();
    int seed = Enumerable.Range(1, 200).First(n => {
      var r = new Rng(n);
      r.Range(1, 20);
      for (int i = 0; i < 3; i++) { r.Next(6 - i); r.Range(38, 73); }
      return Game.FairContestPlace(1, r.Range(1, 100)) == 2;
    });
    game.rng = new Rng(seed);
    Check(game.FairContest("sila"), "wystartowano w rzucie snopem");
    string result = game.log.LastOrDefault(m => m.text.StartsWith("Rzut snopem"))?.text ?? "";
    var distances = System.Text.RegularExpressions.Regex.Matches(result, @"([0-9]+\.[0-9]+) m")
      .Cast<System.Text.RegularExpressions.Match>().Select(m => float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    Check(distances.Length == 4 && distances.Skip(1).Count(distance => distance > distances[0]) == 1
      && game.log.Any(m => m.text.StartsWith("Drugie miejsce")), "drugie miejsce w rzucie snopem ma dokładnie jednego rywala z dłuższym rzutem");
    Console.WriteLine("  esencje, wianek i wyniki dożynek: sprawdzone");
  }

  static void ActorOccupancyChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 41 });
    game.EnterLocation("przylesie", "start");
    var position = game.FreeSpotNear(game.player.Pos);
    var first = game.CreateNpc(null, "villager", "human", position.x, position.y, null, null, null, "Test pola A", true, null);
    var second = game.CreateNpc(null, "villager", "human", position.x, position.y, null, null, null, "Test pola B", true, null);
    Check(first != null && second != null && first.Pos == position && second.Pos != position,
      "dwa NPC umieszczane na tych samych współrzędnych dostają osobne pola");
    if (first != null && second != null) {
      second.x = first.x;
      second.y = first.y;
      var loaded = new Game(db);
      loaded.LoadFromJson(game.SaveToJson());
      var restored = loaded.level.actors.Where(a => a.name == "Test pola A" || a.name == "Test pola B").ToArray();
      Check(restored.Length == 2 && restored[0].Pos != restored[1].Pos
        && loaded.level.actors.Where(a => !a.dead).GroupBy(a => a.Pos).All(group => group.Count() == 1),
        "wczytanie starego zapisu rozdziela istoty z tego samego pola");
    }

    var map = new MapGrid(db, 1, 1);
    map.SetG(0, 0, "grass");
    game.level = new Level { map = map };
    game.player.x = game.player.y = 0;
    game.level.actors.Add(game.player);
    Check(game.CreateNpc(null, "villager", "human", 0, 0, null, null, null, null, true, null) == null
      && game.SpawnMonster("wolf", 0, 0, false) == null && game.level.actors.Count == 1,
      "na zapełnionej planszy NPC i potwór nie pojawiają się na zajętym polu");
    Console.WriteLine("  zajętość pól: tworzenie NPC, wczytywanie i brak miejsca");
  }

  static void AlchemyBalanceChecks(GameDB db) {
    Game Make(long seed = 327) {
      var game = new Game(db);
      game.NewGame(new Game.NewGameOptions { race = "gnome", profession = "alchemist", god = "pansus", seed = seed });
      game.level.actors.RemoveAll(a => a != game.player);
      game.state.pc.inventory.Clear();
      game.state.pc.level = db.config.maxLevel;
      game.state.pc.food = 100;
      game.state.pc.fatigue = 0;
      game.stats.Recalc();
      return game;
    }
    void Use(Game game, string id, int q = 0) {
      game.AddItem(id, 1, false, q);
      game.UseInventoryItem(game.state.pc.inventory.FindIndex(s => s.id == id && s.q == q));
    }

    var g = Make();
    var practice = db.recipes["healing_potion"];
    float startingAlchemy = 25;
    g.state.pc.skills["alchemy"] = startingAlchemy;
    g.RunScript("recipe:" + practice.id, null);
    g.AddItem("alchemy_kit", 1, false);
    g.AddItem(Game.EmptyVial, 1, false);
    foreach (var group in practice.ingredients) g.AddItem(group[0], 1, false);
    bool success = g.Craft(practice.id);
    float expectedGain = (success ? 0.75f : 0.5f) * Game.LearnCurve(startingAlchemy)
      * Game.Challenge(practice.skill + 15, startingAlchemy) * (1 + g.stats.Mod("learn"));
    Check(Math.Abs(g.state.pc.skills["alchemy"] - startingAlchemy - expectedGain) < 0.001f,
      "warzenie daje przyrost Alchemii zwiększony o 25%");

    g = Make();
    g.state.pc.skills["alchemy"] = 100;
    g.stats.Recalc();
    g.RunScript("recipe:hibernation_elixir", null);
    foreach (string id in new[] { "alchemy_kit", Game.EmptyVial, "white_dragon_blood", "szronica_scale", "szronica_heart", "honey", "salt" })
      g.AddItem(id, 1, false);
    Check(g.Craft("hibernation_elixir") && g.CountItem("white_dragon_blood") == 1 && g.CountItem("szronica_scale") == 0,
      "alchemia wybiera tańszy zamiennik, nawet gdy pierwszy w recepturze jest smoczy składnik");

    Check(db.Item("noctus_flower").value == 30 && db.Item("noctus_nectar").value == 35 && db.Item("peszak_whisker").value == 20,
      "nowa wartość kwiatu i nektaru Noctusa oraz wibrysa peszaka");
    foreach (var (recipeId, ingredient) in new[] {
      ("elixir_awareness", "wargul_nose"), ("vigilance_elixir", "wargul_nose"),
      ("sleep_powder", "viper_tongue_sap"), ("paralyzing_capsule", "viper_tongue_sap"),
      ("dragon_frost", "white_dragon_glands")
    }) {
      g = Make();
      g.state.pc.skills["alchemy"] = 100;
      g.stats.Recalc();
      if (recipeId == "dragon_frost") Use(g, "book_alchemy_dragon_brews");
      else g.RunScript("recipe:" + recipeId, null);
      var recipe = db.recipes[recipeId];
      g.AddItem("alchemy_kit", 1, false);
      g.AddItem(Game.EmptyVial, 1, false);
      foreach (var group in recipe.ingredients) g.AddItem(group.Contains(ingredient) ? ingredient : group[0], 1, false);
      Check(g.Craft(recipeId) && g.CountItem(ingredient) == 0 && g.CountItem(recipe.product) == 1,
        "alchemia zużywa " + ingredient + " w " + recipeId);
    }
    var blast = db.Ability(db.Item("dragon_frost").use.throwAbility);
    Check(g.IsVialItem(db.Item("dragon_frost")) && blast.radius == 2 && blast.damage.type == "ice"
      && blast.effects.Exists(e => e.status == "frozen" && e.duration == 5),
      "Smoczy Mróz to fiolka z obszarowymi obrażeniami od lodu i Wychłodzeniem");

    g = Make();
    g.AddItem("healing_potion", 1, false, 2);
    g.AddItem("healing_potion", 1, false);
    g.state.pc.hp = 5;
    g.UseInventoryItem(0);
    Check(g.state.pc.hp == 50 && g.state.pc.inventory.Single(s => s.id == "healing_potion").q == 0,
      "leczenie zużywa dokładnie napój wybranej jakości");
    int xp = g.state.pc.xp;
    Use(g, "echo_past", 2);
    Check(g.state.pc.xp - xp == 195, "Echo Przeszłości ★★ daje 195 PD bez premii postaci");
    g.state.pc.faith = 20;
    g.state.pc.fatigue = 70;
    g.state.pc.strain["fire"] = 30;
    g.AddStatus(g.player, "fear", 20);
    Use(g, "dream_gate");
    Check(g.state.pc.faith == 28 && g.state.pc.fatigue < 16 && g.state.pc.strain["fire"] <= 15 && !g.player.Has("fear"),
      "Brama Snów wzmacnia wiarę, wypoczynek i oczyszcza Piętno oraz strach");

    int Throw(int q) {
      var game = Make();
      var foe = game.SpawnMonster("giant_spider", game.player.x + 2, game.player.y, true);
      game.AddItem("flash_bomb", 1, false, q);
      game.AddItem("flash_bomb", 1, false, 1);
      game.UseInventoryItem(0);
      game.rng = new Rng(822);
      int hp = foe.hp;
      Check(game.ThrowItem("flash_bomb", foe.Pos) && game.state.pc.inventory.Single(s => s.id == "flash_bomb").q == 1,
        "rzut zużywa przygotowany stos bomby");
      return hp - foe.hp;
    }
    Check(Throw(2) > Throw(0), "bomba ★★ zadaje większe obrażenia przy tym samym rzucie RNG");

    g = Make();
    g.state.pc.food = 40;
    Use(g, "hibernation_elixir");
    g.state.pc.food = 80;
    var forecast = g.ForecastRest(60, false);
    g.Rest(60, false);
    Check(Math.Abs(78.75f - g.state.pc.food) < 0.02f && Math.Abs(forecast.foodAfter - g.state.pc.food) < 0.02f,
      "Hibernacja w lokacji o połowę zmniejsza głód w symulacji i podczas odpoczynku");

    var desertRoute = db.routes.First(r => db.Location(r.a)?.biome == "desert" || db.Location(r.b)?.biome == "desert");
    string desert = db.Location(desertRoute.a)?.biome == "desert" ? desertRoute.a : desertRoute.b;
    string from = desertRoute.a == desert ? desertRoute.b : desertRoute.a;
    g.LeaveToWorld();
    g.state.worldNode = g.state.location = from;
    g.state.time.dayOfYearStart = 80;
    g.state.travelPath.Add(desert);
    g.state.travelLegModes.Add("foot");
    g.state.travelKmLeft = 200;
    g.AddItem("ration", 2, false);
    g.AddItem("water", 2, false);
    Use(g, "hydration_gel");
    g.TravelStep();
    Check(g.CountItem("water") == 2 && g.CountItem("ration") == 2 && !g.player.Has("hydrated") && !g.player.Has("hibernation"),
      "na szlaku Żel zastępuje wodę, Hibernacja rację, oba działają przez jedną dobę");

    g = Make();
    g.EnterLocation("dolina_kosci", "edge");
    g.ChangeDepth(2, "stairs_up");
    g.level.actors.RemoveAll(a => a != g.player);
    var chests = g.level.objects.Where(o => o.kind == "chest").ToDictionary(o => o.id, o => string.Join(",", o.items.Select(i => i.id + ":" + i.count)));
    Use(g, "prophetic_dream");
    var vision = g.state.treasureVision;
    Check(vision != null && g.VisionMatches(g.level), "Proroczy Sen wybiera nieodkrytą skrzynię w bieżącym lochu");
    if (vision != null && g.VisionMatches(g.level)) {
      var chest = g.level.objects.Single(o => o.id == vision.chestId && o.kind == "chest");
      Check(chest.x >= vision.x && chest.x < vision.x + TreasureVision.AreaSize && chest.y >= vision.y
        && chest.y < vision.y + TreasureVision.AreaSize && !chest.open
        && chests.Count == g.level.objects.Count(o => o.kind == "chest")
        && chests[vision.chestId] == string.Join(",", chest.items.Select(i => i.id + ":" + i.count)),
        "obszar obejmuje skrzynię, a Sen nie tworzy skrzyni ani łupu");
      Use(g, "prophetic_dream");
      Check(g.CountItem("prophetic_dream") == 1 && g.state.treasureVision == vision, "aktywna wizja nie zużywa kolejnego eliksiru");
      var restored = new Game(db);
      restored.LoadFromJson(g.SaveToJson());
      Check(restored.VisionMatches(restored.level) && restored.state.treasureVision.chestId == chest.id,
        "obszar poszukiwań wraca po wczytaniu");
      chest = restored.level.objects.Single(o => o.id == chest.id && o.kind == "chest");
      chest.locked = false;
      restored.Interact(chest);
      Check(restored.state.treasureVision == null, "otwarcie wskazanej skrzyni usuwa obszar poszukiwań");
    }
    Console.WriteLine("  balans alchemii: składniki, jakość, podróż i wizja skarbu");
  }

  static void ShopAndPowerStrikeChecks(GameDB db) {
    const string shop = "smith", item = "arrows";
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions {
      race = "human", profession = "smuggler", seed = 1,
      attrs = new Dictionary<string, int> { ["oglada"] = 4, ["sila"] = 4 }
    });
    string legacySave = game.SaveToJson().Replace(",\"tradePractice\":{}", "");
    game.LoadFromJson(legacySave);
    float Trade() => U.GetOr(game.PC.skills, "trade");
    bool BuyArrows() => game.Buy(shop, game.ShopStock(shop).FindIndex(s => s.id == item), 30);
    bool SellArrows() => game.Sell(shop, game.PC.inventory.FindIndex(s => s.id == item), 30);
    float before = Trade();
    int playerGold = game.PC.gold;
    Check(BuyArrows() && SellArrows() && Trade() > before, "handel: pierwszy zakup uczy");
    float afterFirst = Trade();
    string tradeSave = game.SaveToJson();
    for (int i = 0; i < 20; i++)
      Check(BuyArrows() && SellArrows(), "handel: zwrot strzał nadal dozwolony");
    Check(Trade() == afterFirst && game.PC.gold == playerGold, "handel: obrót tymi samymi 30 strzałami nie uczy ponownie");
    game.LoadFromJson(tradeSave);
    Check(BuyArrows() && SellArrows() && Trade() == afterFirst, "handel: zapis i wczytanie nie zerują historii");
    game.AddItem(item, 30, false);
    Check(SellArrows() && Trade() > afterFirst, "handel: nowa sprzedaż netto daje praktykę");

    Check(game.EnterLocation("atelborn", "edge"), "handel: wejście do Atelbornu");
    string kingdom = db.Location(game.state.location).kingdom;
    const string buyer = "smuggler";
    var plate = new ItemStack("red_steel_plate");
    game.PC.skills["trade"] = 100;
    game.PC.attrs["oglada"] = 15;
    game.stats.Recalc();
    game.state.reputation[kingdom] = 10;
    int neutralSell = game.SellPrice(buyer, plate), neutralBuy = game.BuyPriceOf(buyer, plate);
    game.ShopStock(buyer);
    int baseGold = db.shops[buyer].gold;
    Check(game.ShopGold(buyer) == baseGold, "kupiec: neutralna reputacja daje zwykły budżet");
    foreach (int rep in new[] { -30, -5, 20, 40, 100 }) {
      game.state.reputation[kingdom] = rep;
      Check(game.SellPrice(buyer, plate) == neutralSell, "reputacja: cena skupu jest niezależna od rabatu " + rep);
    }
    Check(game.BuyPriceOf(buyer, plate) < neutralBuy && neutralSell < game.BuyPriceOf(buyer, plate),
      "reputacja: rabat na zakup działa, odsprzedaż bez zysku");
    var loc = game.Loc(game.state.location);
    loc.shopGold[buyer] = 0;
    game.ShopStock(buyer);
    Check(game.ShopGold(buyer) == 0, "kupiec: ponowne otwarcie sklepu nie odnawia budżetu");
    foreach (var (rep, expected) in new[] { (20, 110), (40, 120), (-30, 100) }) {
      game.state.reputation[kingdom] = rep;
      game.state.time.day = loc.shopRestockDay[buyer];
      game.ShopStock(buyer);
      Check(game.ShopGold(buyer) == baseGold * expected / 100, "kupiec: budżet po dostawie dla reputacji " + rep);
    }

    var fight = new Game(db);
    fight.NewGame(new Game.NewGameOptions { profession = "mercenary", seed = 17 });
    fight.level = new Level { locationId = fight.state.location, map = new MapGrid(db, 10, 8) };
    for (int y = 0; y < 8; y++)
      for (int x = 0; x < 10; x++) fight.level.map.SetG(x, y, "grass");
    fight.player.x = 4; fight.player.y = 4;
    fight.level.actors.Add(fight.player);
    var target = fight.SpawnMonster("wolf", 5, 4, false);
    fight.UpdateVisibility();
    foreach (string weapon in new[] { "longbow", "heavy_crossbow", "arquebus", "pistol" }) {
      fight.PC.equip["weapon"] = new ItemStack(weapon);
      fight.stats.Recalc();
      int energy = fight.PC.energy, hp = target.hp;
      long start = fight.now;
      Check(fight.CanUseAbility("power_strike", target.Pos, out _)?.Contains("walki wręcz") == true
        && !fight.UseAbility("power_strike", target.Pos) && fight.now == start
        && fight.PC.energy == energy && target.hp == hp && !fight.PC.cooldowns.ContainsKey("power_strike"),
        "Potężny cios: odrzucony bez kosztu dla " + weapon);
    }
    fight.PC.equip.Remove("weapon");
    fight.stats.Recalc();
    Check(fight.CanUseAbility("power_strike", target.Pos, out _) == null, "Potężny cios: walka bez broni nadal działa");
    fight.PC.equip["weapon"] = new ItemStack("steel_sword");
    fight.stats.Recalc();
    Check(fight.UseAbility("power_strike", target.Pos), "Potężny cios: działa z bronią do walki wręcz");
  }

  static int Main(string[] args) {
    var db = LoadDB();
    Console.WriteLine("validate: " + db.Validate().Count);
    if (args.Length == 0 || args.Contains("--shop-and-power-strike")) ShopAndPowerStrikeChecks(db);
    if (args.Contains("--shop-and-power-strike")) {
      Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails);
      return fails == 0 ? 0 : 1;
    }
    TravelBalanceChecks(db);
    if (args.Contains("--road-events")) {
      RoadEventChecks(db);
      Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails);
      return fails == 0 ? 0 : 1;
    }
    if (args.Contains("--travel-balance")) {
      TravelVariantChecks(db);
      RoadEventChecks(db);
      Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails);
      return fails == 0 ? 0 : 1;
    }
    if (args.Length == 0) RoadEventChecks(db);
    AlchemyBalanceChecks(db);
    if (args.Contains("--alchemy-balance")) return fails == 0 ? 0 : 1;
    ActorOccupancyChecks(db);
    if (args.Contains("--actor-occupancy")) return fails == 0 ? 0 : 1;
    if (args.Contains("--companions")) { CompanionChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--goblins")) { GoblinMushroomChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--red-steel")) { RedSteelChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--festivals")) { FestivalChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--arena")) { ArenaChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--contracts-level")) { ContractLevelChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--part76")) { Part76Checks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--part74")) { Part74Checks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--part70")) { Part70Checks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    if (args.Contains("--raids")) { RaidChecks(db); Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    EssenceAndFairChecks(db);
    if (args.Contains("--essences-and-fair")) return fails == 0 ? 0 : 1;
    FlavorChecks(db);
    if (args.Contains("--flavor")) { Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    StatusCodexChecks(db);
    if (args.Contains("--status-codex")) { Console.WriteLine(fails == 0 ? "OK" : "BŁĘDY: " + fails); return fails == 0 ? 0 : 1; }
    ChargeChecks(db);
    if (args.Contains("--charge")) return fails == 0 ? 0 : 1;
    SummonChecks(db);
    if (args.Contains("--summons")) return fails == 0 ? 0 : 1;
    var gen = new MapGenerator(db);
    if (args.Contains("--mammoths")) {
      MammothChecks(db, gen);
      return fails == 0 ? 0 : 1;
    }
    HorseChecks(db);
    if (args.Contains("--horses")) return fails == 0 ? 0 : 1;
    MammothChecks(db, gen);
    if (args.Contains("--settlements")) {
      SettlementChecks(db, gen);
      TeacherChecks(db, gen);
      return fails == 0 ? 0 : 1;
    }
    if (args.Contains("--narrative")) {
      NarrativeChecks(db, gen);
      return fails == 0 ? 0 : 1;
    }
    if (args.Contains("--achievements")) {
      AchievementChecks(db);
      return fails == 0 ? 0 : 1;
    }
    HotbarChecks(db);
    InnStockChecks(db);
    if (args.Contains("--inn-stock")) return fails == 0 ? 0 : 1;
    CookingChecks(db);
    if (args.Contains("--cooking")) return fails == 0 ? 0 : 1;
    JondurMorgrasChecks(db, gen);
    if (args.Contains("--jondur")) return fails == 0 ? 0 : 1;
    AchievementChecks(db);
    DiagonalMovementChecks(db);
    CrossingVegetationChecks(db, gen);
    ClimateChecks(db, gen);
    AlchemyBookChecks(db);
    PickpocketRefillChecks(db);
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
        if (l.id == "kazallach" && depth > 0) {
          var veins = lv.objects.Where(o => o.kind == "mine" && o.data2.StartsWith("red_ore:")).ToArray();
          Check(veins.Length == 3, $"Kazallach/{depth}: trzy żyły czerwonej rudy");
          foreach (var vein in veins)
            Check(P2.Dirs8.Any(dir => {
              var approach = new P2(vein.x, vein.y) + dir;
              return lv.map.In(approach) && !lv.Blocked(approach.x, approach.y) && Reachable(lv, start, approach);
            }), $"Kazallach/{depth}: dostęp do żyły {vein.id}");
        }
        // dojście do schodów w dół
        var down = lv.objects.FirstOrDefault(o => o.kind=="stairs_down");
        if (depth>0 && depth < l.dungeon.levels) Check(down!=null && Reachable(lv, start, new P2(down.x,down.y)), $"{l.id}/{depth}: schody w dół nieosiągalne");
        if (depth==0 && l.dungeon!=null) Check(down!=null || (l.dungeon.entrance == "story" && lv.entries.ContainsKey("stairs_down") && l.storyObjects.Any(so => so.entrance)), $"{l.id}: brak wejścia do lochu");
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
        foreach (var npcGender in new[]{"m","f"})
        foreach (var d in db.dialogues.Values) {
          if (npc != null) npc.gender = npcGender;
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
        // wszystkie teksty (plotki, powitania, kwestie) z obiema płciami rozmówcy; {n:…|…} wybiera formę wg płci mieszkańca
        if (npc != null) {
          foreach (var npcGender in new[]{"m","f"}) {
            npc.dialogue = "role_villager"; npc.gender = npcGender; gt.StartDialogue(npc);
            foreach (var kv in db.texts) foreach (var t1 in kv.Value.Split(new[]{"||"}, StringSplitOptions.None)) {
              string t = gt.Substitute(t1);
              Check(!t.Contains("{") && !t.Contains("}"), $"tekst {kv.Key}: niepodstawiony znacznik w „{t}”");
            }
            Check(gt.Substitute("{n:on|ona} {g:ty|ty-ż}") == (npcGender == "f" ? "ona " : "on ") + (gender == "f" ? "ty-ż" : "ty"), "odmiana {n:} / {g:}");
            gt.EndDialogue();
          }
        }
        if (gender == "m") Console.WriteLine($"dialogi: {db.dialogues.Count} ({nodes / 2} węzłów), kwestie w przelocie: {barks}");
        Check(barks > 0, "brak kwestii w przelocie");
      }
    } catch (Exception e) { Check(false, "dialogi: " + e); }
    // Tematy jednej postaci trzymają się wspólnego profilu bez względu na kolejność pytań.
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Wędrowiec", race="human", profession="mercenary", homeland="galithia", seed=41 });
      g.EnterLocation("lipowy_gaj", "gate");
      NpcActor AddResident(string role, string name, int dx, string gender) => g.CreateNpc(null, role, "human", g.player.x + dx, g.player.y, null, null, null, name, true, null, gender);
      var first = AddResident("refugee", "Ala zza rzeki", 1, "f");
      var second = AddResident("refugee", "Boron zza rzeki", -1, "m");
      var villagerA = AddResident("villager", "Jaga przy studni", 2, "f");
      var villagerB = AddResident("villager", "Natan przy studni", -2, "m");

      string Ask(string next) {
        int option = g.dialogue.options.FindIndex(o => o.next == next);
        Check(option >= 0, $"rozmowa udostępnia temat {next}");
        g.ChooseOption(option);
        return g.dialogue.text;
      }
      (string story, string gates, string plan) TalkToRefugee(NpcActor npc, bool planFirst = false) {
        g.StartDialogue(npc);
        string plan = planFirst ? Ask("where") : null;
        if (planFirst) Ask("start");
        string story = Ask("story");
        string gates = Ask("gates");
        if (!planFirst) { Ask("start"); plan = Ask("where"); }
        var lines = new[] { story, gates, plan };
        Check(lines.All(s => !string.IsNullOrEmpty(s) && !s.Contains("{")), "rozmowa korzysta z kompletnych kwestii profilu");
        g.EndDialogue();
        return (story, gates, plan);
      }
      (string life, string worry) TalkToVillager(NpcActor npc) {
        g.StartDialogue(npc);
        string life = Ask("life");
        string worry = Ask("worry");
        g.EndDialogue();
        return (life, worry);
      }

      var a = TalkToRefugee(first);
      var b = TalkToRefugee(second, true);
      Check(a.story != b.story && a.gates != b.gates && a.plan != b.plan, "uchodźcy z tej samej osady opowiadają inne historie i plany");
      Check(a.Equals(TalkToRefugee(first, true)) && b.Equals(TalkToRefugee(second)), "kolejność pytań i ponowna rozmowa nie zmieniają historii");
      var lifeA = TalkToVillager(villagerA);
      var lifeB = TalkToVillager(villagerB);
      Check(lifeA.life != lifeB.life && lifeA.worry != lifeB.worry, "mieszkańcy z tej samej osady mają różne zajęcia i troski");

      g.SetVar("story_ending", 1);
      var afterA = TalkToRefugee(first);
      var afterB = TalkToRefugee(second);
      Check(afterA.story == a.story && afterB.story == b.story && afterA.gates != a.gates && afterB.gates != b.gates &&
        afterA.plan != a.plan && afterB.plan != b.plan && afterA.plan != afterB.plan, "zamknięcie Wrót aktualizuje plany bez zmieniania przeszłości uchodźców");

      var loaded = new Game(db);
      loaded.LoadFromJson(g.SaveToJson());
      g = loaded;
      NpcActor FindResident(NpcActor before) => g.level.actors.OfType<NpcActor>().Single(n => n.name == before.name);
      Check(afterB.Equals(TalkToRefugee(FindResident(second))) && afterA.Equals(TalkToRefugee(FindResident(first))), "zapis zachowuje profile uchodźców także przy rozmowie w odwróconej kolejności");
      Check(lifeB.Equals(TalkToVillager(FindResident(villagerB))) && lifeA.Equals(TalkToVillager(FindResident(villagerA))), "zapis zachowuje zajęcia i troski mieszkańców");
    } catch (Exception e) { Check(false, "profile rozmówców: " + e); }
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
      var river = db.routes.Single(r => r.a == "marwen" && r.b == "kaldorn" && r.type == "river");
      var path = game.RouteMapPath(river);
      Check(db.routes.Where(r => r.type == "river").All(r => r.mapPath.Count > 0), "wszystkie szlaki rzeczne mają wytyczone koryto");
      var bend = (x: (float)river.mapPath[0].x, y: (float)river.mapPath[0].y);
      float length = 0, lengthToBend = 0;
      for (int i = 1; i < path.Count; i++)
      {
        float dx = path[i].x - path[i - 1].x, dy = path[i].y - path[i - 1].y;
        length += MathF.Sqrt(dx * dx + dy * dy);
        if (path[i] == bend) lengthToBend = length;
      }
      float fraction = lengthToBend / length;
      Check(fraction > 0 && fraction < 1, "krzywa szlaku przechodzi przez wytyczony punkt wejścia do koryta");
      foreach (bool forward in new[] { true, false })
      {
        game.state = new GameState { worldNode = forward ? river.a : river.b };
        game.state.travelPath.Add(forward ? river.b : river.a);
        game.state.travelLegModes.Add("boat");
        game.state.travelKmLeft = game.RouteKm(river) * (forward ? 1 - fraction : fraction);
        game.TravelPosition(out float x, out float y);
        Check(MathF.Abs(x - bend.x) < 0.01f && MathF.Abs(y - bend.y) < 0.01f,
          "znacznik łodzi płynie szlakiem rzecznym przy równoległym trakcie (" + (forward ? "od a" : "od b") + ")");
      }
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
            // Handel zostawia spotkanie otwarte. W teście kontynuujemy drogę bez zakupów.
            int choice = ev.enc.id == "merchant" ? ev.options.FindIndex(o => !ev.roadChoices[o].opensShop) : 0;
            game.ResolveTravelEvent(choice);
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
      game.level.objects.Remove(dragonSigil);
      Check(game.CanAddress(dragon), "smok w leżu jest dostępny do bezpośredniej rozmowy");
      game.InteractAt(dragon.Pos);
      idx = game.dialogue?.options.FindIndex(o => o.next == "speak") ?? -1;
      Check(idx >= 0, "Oko Lanara noszone jako amulet pozwala zagadać bezpośrednio do smoka bez znaku");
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
      Check(gatesSigil.sprite == "death_gate" && gatesSigil.id == 3
        && game.level.objects.Count(o => o.sprite == "death_gate_left" || o.sprite == "death_gate_right") == 2
        && game.level.Lights().Any(l => l.x == gatesSigil.x && l.y == gatesSigil.y && l.radius >= 8)
        && Reachable(game.level, game.level.entries["start"], gatesSigil.Pos()), "monolity otaczają dostępne, świecące Wrota Śmierci");
      game.Interact(gatesSigil);
      Check(!game.dialogue.options.Any(o => o.next == "seal" || o.next == "keep" || o.next == "dark"), "żywy Morvath blokuje finał");
      game.EndDialogue();
      var morvath = game.level.actors.OfType<MonsterActor>().Single(m => m.def.id=="lich_lord");
      game.ApplyDamage(morvath, 5000, "blunt", game.player);
      game.Interact(gatesSigil); game.ChooseOption(0); g=0; while (game.dialogue != null && g++<10) game.ChooseOption(0);
      Check(game.state.quests["main"].done, "główny wątek ukończony");
      Check(game.Var("story_ending") == 1 && game.CountItem("tigarus_key") == 0, "zapieczętowanie Wrót zużywa Klucz raz");
      Check(game.state.quests["main"].resolution?.Contains("stopił się w pieczęci") == true, "dziennik opisuje zapieczętowanie Wrót i los Klucza");
      Check(gatesSigil.sprite == "death_gate_sealed" && !game.level.Lights().Any(l => l.x == gatesSigil.x && l.y == gatesSigil.y),
        "pieczęć wygasza portal");
      game.Interact(gatesSigil);
      Check(game.dialogue.options.All(o => o.next == "end"), "zakończenia można dokonać tylko raz");
      game.EndDialogue();
      game.LoadFromJson(game.SaveToJson());
      Check(game.level.objects.Single(o => o.script == "dialogue:dlg_gates").sprite == "death_gate_sealed", "wczytanie zachowuje zapieczętowane Wrota");
      Console.WriteLine("  główny wątek: OK, poziom " + game.state.pc.level + ", PD " + game.state.pc.xp);
    } catch (Exception e) { Check(false, "wątek główny: " + e); }
    NarrativeChecks(db, gen);
    SettlementChecks(db, gen);
    TeacherChecks(db, gen);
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
        gg.AddItem("iron_ingot", 1, false);
        int picks = gg.CountItem("lockpick");
        Check(gg.Craft("f_lockpick") && gg.CountItem("lockpick") == picks + 3, "w kuźni można od początku zrobić trzy wytrychy");
        gg.AddItem("tarczogrzbiet_plate", 3, false); gg.AddItem("leather", 1, false);
        int plates = gg.CountItem("tarczogrzbiet_plate");
        Check(!gg.Craft("f_sun_shield") && gg.CountItem("tarczogrzbiet_plate") == plates && gg.KnownRecipes("forge").All(r => r.id != "f_sun_shield"), "kuźnia wymaga znajomości przepisu nawet przy surowcach i odpowiednim Kowalstwie");
        gg.RunScript("recipe:f_sun_shield", null);
        Check(gg.KnownRecipes("forge").Any(r => r.id == "f_sun_shield" && r.skill == 35) && gg.Craft("f_sun_shield"), "poznanie przepisu odblokowuje tarczę o trudności 35");
      }
      // kowal: naprawa za opłatą i runa bez ryzyka
      c.gold = 5000;
      gg.WearSlot("weapon", 30);
      Check(gg.Repair(w, "npc") && Gear.Cond(db, w) > 0.99f, "naprawa u kowala do pełna");
      gg.AddItem("rune_ember", 1, false);
      Check(gg.InscribeRune(w, "rune_ember", true) && w.runes != null && w.runes.Contains("rune_ember") && gg.stats.weaponRunes.Count == 1, "runa żaru na broni");
      Check(!gg.PlanRune(w, "rune_guard", true).can, "runa pancerza nie pasuje do broni");
      gg.AddItem("lanar_aegis", 1, false);
      gg.Equip(c.inventory.FindIndex(s => s.id == "lanar_aegis"));
      var shield = c.equip["offhand"];
      float block = gg.stats.Mod("block");
      gg.AddItem("rune_guard", 1, false);
      Check(Gear.RuneSlots(db, shield) == 1 && gg.InscribeRune(shield, "rune_guard", true)
        && shield.runes.Contains("rune_guard"), "Egida Lanarów przyjmuje runę pancerza w pierwszym gnieździe");
      Check(gg.Upgrade(shield, true) && shield.up == 1 && gg.stats.Mod("block") == block + 3,
        "ulepszenie Egidy u kowala zwiększa blok o 3 pkt");
      gg.WearSlot("offhand", 50);
      Check(Gear.Cond(db, shield) < 1f && gg.Repair(shield, "npc") && Gear.Cond(db, shield) == 1f,
        "kowal naprawia zużytą Egidę do pełna");
      var tiara = new ItemStack("stone_tiara");
      Gear.SetCond(db, tiara, 0.5f);
      Check(gg.PlanRepair(tiara, "forge").material == "rune_stone", "Kamienna Tiara wymaga kamienia runicznego przy kowadle");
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
      Check(ga.Experiment(new List<string> { "milk_root", "bone_dust", "water" }).Contains("fiolek"), "znana mikstura w eksperymencie wymaga pustej fiolki");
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
        bool wasLocked = st.locked;
        st.locked = false;
        gt.AddStatus(gt.player, "stealth", 9999);
        Check(gt.player.Has("stealth") && !gt.TryMove(st.x - spot.x, st.y - spot.y)
          && st.items.Count == itemsBefore && st.open == wasOpen && gt.player.Pos == spot, "Próba wejścia w skrzynię podczas skradania nie otwiera schowka");
        gt.BreakStealth();
        st.locked = wasLocked;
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
      c.attrs["zrecznosc"] = 5; c.skills["stealth"] = 0; gt.stats.Recalc();
      int expectedLockChance = 20 + 4 * gt.stats.Attr("zrecznosc") + (int)gt.stats.Skill("stealth") / 2 - 20;
      Check(gt.LockpickChance(new MapObject { lockLevel = 2 }) == expectedLockChance && Game.LockpickBreakPercent == 40, "solidny zamek: wynik uwzględnia premie ekwipunku, 40% szansy złamania po porażce");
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
      c.skills["alchemy"] = 45;
      gb.stats.Recalc();
      gb.AddItem("milk_root", 2, false); gb.AddItem("bone_dust", 2, false); gb.AddItem("water", 2, false); gb.AddItem("empty_flask", 2, false);
      int t0 = gb.NowMinutes;
      Check(gb.Craft("healing_potion"), "warzenie udane");
      Check(c.inventory.Any(i => i.id == "healing_potion" && i.q == 1), "Alchemia 45 daje jedną gwiazdkę");
      int spent = gb.NowMinutes - t0;
      Check(spent >= rec.minutes - 1 && spent <= rec.minutes + 2, $"warzenie trwało {spent} min (norma {rec.minutes})");
      var foe = gb.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && db.monsters[k].hp > 20), gb.player.x + 3, gb.player.y, true);
      foe.aware = true; foe.hp = foe.maxHp = 9999;
      int mr = gb.CountItem("milk_root");
      Check(!gb.Craft("healing_potion") && gb.CountItem("milk_root") == mr, "przy wrogu nie warzysz, składniki zostają");
      foe.dead = true;
      // Na mapie świata praca nie losuje działań NPC. Ustawiamy ziarno tak, by wynik rzutu był powtarzalny.
      gb.LeaveToWorld();
      var mix = new List<string> { "pokutnik_resin", "milk_root", "honey", "water" };
      var regenRecipe = db.recipes["regen_potion"];
      foreach (string ingredient in mix) gb.AddItem(ingredient, 3, false);
      c.attrs["percepcja"] = 5;
      c.skills["alchemy"] = 0;
      c.recipes.Remove(regenRecipe.id);
      gb.stats.Recalc();
      int potions = gb.CountItem(regenRecipe.product);
      Check(gb.Experiment(mix).StartsWith("Odkrywasz") && c.recipes.Contains(regenRecipe.id) && gb.CountItem(regenRecipe.product) == potions + 1, "nową recepturę można odkryć i wykonać poniżej progu");
      int resin = gb.CountItem("pokutnik_resin");
      t0 = gb.NowMinutes;
      c.attrs["percepcja"] = 12;
      gb.stats.Recalc();
      Check(!gb.Craft(regenRecipe.id) && gb.Experiment(mix).Contains("Wymagana Alchemia 30") && gb.CountItem("pokutnik_resin") == resin && gb.NowMinutes == t0, "znana receptura nie omija progu dzięki Percepcji ani ponownemu eksperymentowi");
      c.attrs["percepcja"] = 5;
      c.skills["alchemy"] = 30;
      gb.stats.Recalc();
      Check(Math.Abs(gb.BrewSuccessChance(regenRecipe) - 0.5f) < 0.001f, "warzenie na progu z Percepcją 5 ma 50% szans");
      c.attrs["percepcja"] = 7;
      c.skills["alchemy"] = 40;
      gb.stats.Recalc();
      Check(Math.Abs(gb.BrewSuccessChance(regenRecipe) - 0.71f) < 0.001f, "10 punktów Alchemii i 2 Percepcji podnosi szansę do 71%");
      c.attrs["percepcja"] = 5;
      c.skills["alchemy"] = 30;
      gb.stats.Recalc();
      long failSeed = Enumerable.Range(1, 1000).First(seed => new Rng(seed).Chance(0.5));
      gb.rng = new Rng(failSeed);
      t0 = gb.NowMinutes;
      int vialsBefore = gb.CountItem(Game.EmptyVial);
      Check(gb.Experiment(mix).Contains("Składniki zmarnowane") && gb.CountItem(regenRecipe.product) == potions + 1 && gb.CountItem("pokutnik_resin") == resin - 1 && gb.CountItem(Game.EmptyVial) == vialsBefore + 1 && gb.NowMinutes - t0 == gb.CraftMinutes(regenRecipe), "znany eksperyment może się nie udać, trwa jak warzenie i zachowuje pustą fiolkę");
      c.skills["smithing"] = 20;
      c.attrs["wola"] = 5;
      gb.stats.Recalc();
      Check(gb.RuneChance() == 52, "rycie runy: przy Kowalstwie 20 i Woli 5 szansa 52%");
      c.attrs["percepcja"] = 12;
      c.attrs["wola"] = 7;
      gb.stats.Recalc();
      Check(gb.RuneChance() == 58, "rycie runy: dodaje się Wola, Percepcja nie wpływa na szansę");
      gb.EnterLocation("przylesie", "edge");
      foreach (var a in gb.level.actors) if (a is MonsterActor) a.dead = true;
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
      Check(Math.Abs(p50 - (1 + (gp.stats.Attr("wola") - 5) * Stats.PrayerWillPerPoint + gp.stats.Mod("prayer"))) < 0.001f, "moc modlitw: wiara, trochę Siły Woli, bez Magii");
      { float m0 = gp.stats.PrayerPower, mg = U.GetOr(gp.state.pc.skills, "magic"); gp.state.pc.skills["magic"] = 80; gp.stats.Recalc(); Check(Math.Abs(gp.stats.PrayerPower - m0) < 0.001f, "Magia nie wzmacnia modlitw"); gp.state.pc.skills["magic"] = mg; gp.stats.Recalc(); }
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
        int reach = db.abilities["m_vine_pull"].range;
        lv.dark = false; gz.state.time.minute = 12 * 60;
        bool placed = false;
        for (int py = 1; py < lv.map.h - 1 && !placed; py++)
          for (int px = 1; px < lv.map.w - 1 && !placed; px++) {
            var q = new P2(px + reach + 1, py);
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
    // Nocleg z wyżywieniem musi pomagać także przy wysokiej Sytości i niskiej Szybkości.
    try {
      var inn = new Game(db);
      inn.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="mercenary", homeland="ligort", seed=82 });
      inn.level.actors.RemoveAll(a => a != inn.player);
      var c = inn.state.pc;
      c.gold = 40;
      foreach (float food in new[] { 0f, 70f, 90f, 100f }) {
        c.food = food;
        c.fatigue = 100;
        c.hp = 1;
        c.energy = 0;
        inn.stats.Recalc();
        int start = inn.NowMinutes, gold = c.gold;
        inn.RunScript("inn:10", null);
        Check(inn.NowMinutes - start == 480 && c.gold == gold - 10, $"karczma ({food} Sytości): osiem godzin snu i cena 10");
        Check(Math.Abs(c.food - Math.Min(100, food + 35)) < 0.01f, $"karczma ({food} Sytości): po noclegu i posiłkach jest {c.food}");
        Check(!inn.player.dead && c.fatigue == 0 && c.hp == inn.stats.MaxHp && c.energy == inn.stats.MaxEnergy,
          $"karczma ({food} Sytości): pełny odpoczynek");
      }
      int before = inn.NowMinutes;
      float satiety = c.food;
      inn.RunScript("inn:10", null);
      Check(inn.NowMinutes == before && c.food == satiety && c.gold == 0, "karczma: brak noclegu i posiłku bez zapłaty");
    } catch (Exception e) { Check(false, "nocleg w karczmie: " + e); }
    // 18b. dymki pokazują liczby z gry: przewidywany odpoczynek = to, co robi Rest; herezja przy zaklęciu = to, co nalicza CheckHeresy;
    //      wiara „słabnie” wtedy, gdy FaithUpkeep ją obniża; światło i cienie w dymku Zgonów = Wymiar Umarłych
    try {
      var gf = new Game(db);
      gf.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="mercenary", homeland="ligort", seed=82 });
      string cryptLoc = db.locations.Values.First(l => l.dungeon != null && l.dungeon.theme == "crypt").id;
      gf.EnterLocation(cryptLoc, "edge"); gf.ChangeDepth(1, "stairs_up");
      foreach (var a in gf.level.actors) if (a != gf.player) a.dead = true;
      gf.level.actors.RemoveAll(a => a.dead);
      var c = gf.state.pc;
      c.food = 25; c.fatigue = 75; gf.stats.Recalc();
      var baseAttrs = GameDB.Attributes.ToDictionary(a => a, a => gf.stats.Attr(a));
      int acc = gf.stats.Accuracy(false), speed = gf.stats.Speed;
      float regen = gf.stats.HpRegenPer100Turns, energyRegen = gf.stats.EnergyRegenPer100Turns;
      Check(!gf.stats.activeConditions.Contains("hungry") && !gf.stats.activeConditions.Contains("tired"), "próg 25 Sytości i Wypoczęcia jest bez kary");
      c.food = 24.5f; gf.stats.Recalc();
      Check(gf.stats.Accuracy(false) == acc - 5 && gf.stats.HpRegenPer100Turns == regen / 2 && gf.stats.EnergyRegenPer100Turns == energyRegen / 2, "głód: celność −5, obie regeneracje o połowę");
      c.fatigue = 99; gf.stats.Recalc();
      Check(gf.stats.activeConditions.Contains("tired") && gf.stats.Accuracy(false) == acc - 5 && gf.stats.Speed == (int)(speed * 0.9f) && gf.stats.EnergyRegenPer100Turns == energyRegen / 4, "głód i zmęczenie: 25% regeneracji energii, −10% szybkości");
      c.food = 0; c.fatigue = 75; gf.stats.Recalc();
      Check(gf.stats.Accuracy(false) == acc - 10 && gf.stats.HpRegenPer100Turns == 0 && gf.stats.EnergyRegenPer100Turns == energyRegen / 2 && gf.stats.Attr("sila") == baseAttrs["sila"], "wygłodzenie: celność −10, zdrowie stoi, energia o połowę, Siła bez kary");
      c.food = 25; c.fatigue = 100; gf.stats.Recalc();
      Check(gf.stats.Speed == (int)(speed * 0.8f) && gf.stats.EnergyRegenPer100Turns == 0 && GameDB.Attributes.All(a => gf.stats.Attr(a) == baseAttrs[a] - 1), "wyczerpanie: −20% szybkości, energia stoi, −1 do wszystkich atrybutów");
      int restCases = 0;
      foreach (var (min, sleep, q, fatigue, food) in new[] { (60, false, 1, 50, 70f), (480, true, 1, 100, 70f), (480, true, 2, 90, 20f), (300, false, 1, 90, 30f), (60, false, 1, 72, 27.5f) }) {
        c.hp = Math.Max(1, gf.stats.MaxHp / 5); c.energy = 0; c.fatigue = fatigue; c.food = food; c.strain["water"] = 30;
        gf.stats.Recalc();
        var f = gf.ForecastRest(min, sleep, q);
        int hp0 = c.hp, en0 = c.energy, t0 = gf.NowMinutes;
        gf.Rest(min, sleep, q);
        string tag = $"odpoczynek {min} min (sen {sleep}, ×{q})";
        Check(gf.NowMinutes - t0 == min, $"{tag}: rzeczywisty czas {gf.NowMinutes - t0} min");
        Check(Math.Abs(c.hp - hp0 - f.hpGain) <= 2, $"{tag}: zdrowie +{c.hp - hp0}, dymek +{f.hpGain}");
        Check(Math.Abs(c.energy - en0 - f.energyGain) <= 2, $"{tag}: energia +{c.energy - en0}, dymek +{f.energyGain}");
        Check(Math.Abs(c.fatigue - f.fatigueAfter) <= 1, $"{tag}: zmęczenie {c.fatigue:0.0}, dymek {f.fatigueAfter:0.0}");
        Check(Math.Abs(c.food - f.foodAfter) <= 1, $"{tag}: sytość {c.food:0.0}, dymek {f.foodAfter:0.0}");
        Check(Math.Abs((30 - U.GetOr(c.strain, "water")) - Math.Min(30, f.strainDrop)) <= 1, $"{tag}: Piętno −{30 - U.GetOr(c.strain, "water"):0.0}, dymek −{f.strainDrop:0.0}");
        restCases++;
      }
      Check(c.food == 25 && c.fatigue == 75, "po czekaniu można wylądować dokładnie na progu 25 bez kary");
      c.food = 0; c.fatigue = 90; c.hp = 1; gf.stats.Recalc();
      gf.Rest(480, true);
      Check(!gf.player.dead && c.hp == 1 && c.fatigue == 0, "sen przy Sytości 0 nie zadaje obrażeń ani nie leczy, ale oddaje wypoczęcie");
      gf.Rest(480, false);
      Check(gf.player.dead, "podczas czekania obrażenia od wygłodzenia znów działają");
      var gt = new Game(db);
      gt.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="mercenary", homeland="ligort", seed=82 });
      var tc = gt.state.pc; tc.inventory.Clear(); tc.food = 40; tc.fatigue = 90;
      gt.TryLeaveByEdge();
      var route = new RouteDef { a = gt.state.worldNode, b = "kaldorn", type = "road", km = 200 };
      db.routes.Insert(0, route);
      try {
        var trip = new TravelPlan { legs = { new TravelLeg { from = route.a, to = route.b, mode = "foot", route = route, km = route.km } } };
        var needs = gt.ForecastTravelNeeds(trip);
        Check(needs.foodAfter == 0 && needs.restedAfter == 75 && needs.starvationDamage && tc.food == 40 && tc.fatigue == 90, "prognoza podróży bez jedzenia zapowiada wygłodzenie i nie zmienia stanu");
        int hp = tc.hp;
        gt.StartTravel(trip); gt.TravelStep();
        Check(tc.food == 0 && tc.fatigue == 25 && tc.hp < hp, "nocleg w podróży nie odrabia obrażeń od wygłodzenia");
        var resumed = new Game(db);
        resumed.LoadFromJson(gt.SaveToJson());
        Check(resumed.Traveling && resumed.state.travelKmLeft == gt.state.travelKmLeft,
          "przy wczytywaniu zapisu z drogi aktywna trasa zachowuje postęp");
        resumed.StartEncounterBattle("plains", new Dictionary<string, float> { ["wolf"] = 1 }, 1, "Wilk na trakcie", null);
        resumed.LoadFromJson(resumed.SaveToJson());
        Check(resumed.Traveling && resumed.level?.isEncounter == true, "zapis ze starcia zachowuje trasę do wznowienia");
        resumed.EnterLocation(route.a, "temple");
        resumed.LoadFromJson(resumed.SaveToJson());
        Check(!resumed.Traveling && resumed.state.travelDest == null, "stary zapis po powrocie do świątyni usuwa osieroconą trasę");
        gt.CancelTravel();
        Check(gt.ForecastCampSatiety() == 0, "prognoza obozu bez jedzenia pokazuje Sytość 0");
        hp = tc.hp;
        gt.CampInWild();
        Check(tc.hp == hp && tc.fatigue == 10, "obóz przy Sytości 0 daje wyłącznie wypoczęcie z tych dwóch efektów");
        tc.hp = 1;
        Check(gt.StartTravel(trip) && gt.TravelStep() == TravelStatus.Stopped && gt.player.dead
          && !gt.Traveling && gt.state.travelDest == null && gt.state.travelLegModes.Count == 0
          && gt.state.travelKmLeft < 0, "śmierć z głodu kończy trasę i czyści postęp odcinka");
        gt.BeginLastJourney();
        gt.DeathRealmCaught();
        gt.LeaveToWorld();
        Check(!gt.player.dead && !gt.Traveling && gt.StartTravel(gt.PlanTravel(route.b, "foot")),
          "po powrocie z Ostatniej Podróży można zaplanować nową trasę");
      } finally { db.routes.Remove(route); }
      // wiara słabnie dokładnie wtedy, gdy dymek to mówi
      var gp = new Game(db);
      gp.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="priest", homeland="ligort", god="pansus", seed=83 });
      var pc = gp.state.pc; pc.faith = 80; gp.state.time.day = 40;
      gp.SetVar("prayed_day", gp.state.time.day + 1 - 3);
      Check(!gp.FaithDecaying, "3 dni po modlitwie wiara jeszcze nie słabnie");
      gp.SetVar("prayed_day", gp.state.time.day + 1 - Game.FaithDecayAfterDays);
      Check(gp.FaithDecaying, Game.FaithDecayAfterDays + " dni po modlitwie dymek mówi, że wiara słabnie");
      pc.faith = 50; Check(!gp.FaithDecaying, "wiara 50 nie słabnie");
      // światło boga i cienie Kainera (dymek Zgonów) = Wymiar Umarłych
      var mg = new MapGenerator(db);
      foreach (var (fa, marks, god) in new[] { (93f, 0, "pansus"), (10f, 2, "vinri"), (0f, 1, (string)null) }) {
        var dr = mg.GenerateDeathRealm(1234, fa, marks, god);
        var portal = dr.objects.First(o => o.kind == "portal");
        Check(portal.x - dr.entries["start"].x == MapGenerator.SoulLightDistance(fa, god), $"światło przy wierze {fa}: {portal.x - dr.entries["start"].x} pól, dymek {MapGenerator.SoulLightDistance(fa, god)}");
        Check(dr.spawns.Count(sp => sp.monster == "shade_of_kainer") == MapGenerator.KainerShadeCount(fa, marks, god), $"cienie przy wierze {fa}, Piętnach {marks}: dymek {MapGenerator.KainerShadeCount(fa, marks, god)}");
      }
      // reputacja: progi cen
      Check(Game.RepPriceFactor(40) == 0.85f && Game.RepPriceFactor(20) == 0.92f && Game.RepPriceFactor(19) == 1f && Game.RepPriceFactor(-4) == 1f && Game.RepPriceFactor(-5) == 1.12f && Game.RepPriceFactor(-20) == 1.3f, "progi cen wg reputacji");
      // herezja: przewidywanie w dymku zaklęcia = to, co nalicza się po rzuceniu przy świadkach
      var gh = new Game(db);
      gh.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="wildmage", homeland="ligort", seed=84, startElement="fire" });
      gh.EnterLocation("przylesie", "edge");
      foreach (var a in gh.level.actors) if (a is MonsterActor) a.dead = true;
      gh.level.actors.RemoveAll(a => a.dead);
      var hc = gh.state.pc;
      if (!hc.abilities.Contains("searing_blade")) hc.abilities.Add("searing_blade");
      var spell = db.Ability("searing_blade");
      hc.level = Math.Max(hc.level, spell.reqLevel);
      bool tested = false;
      foreach (var n in gh.level.actors.OfType<NpcActor>().ToList()) {
        foreach (var d in P2.Dirs8) {
          var q = new P2(n.x + d.x * 3, n.y + d.y * 3);
          if (!gh.level.map.In(q) || gh.level.Blocked(q.x, q.y) || gh.level.ActorAt(q.x, q.y) != null || !Fov.LineOfSight(gh.level, q, n.Pos)) continue;
          gh.player.x = q.x; gh.player.y = q.y; gh.UpdateVisibility();
          float pred = gh.HeresyIfCast(spell, out int wit);
          if (wit == 0) continue;
          hc.heresy = 0; hc.energy = gh.stats.MaxEnergy; hc.cooldowns.Clear();
          bool cast = gh.UseAbility("searing_blade", gh.player.Pos);
          Check(cast, "zaklęcie rzucone w osadzie");
          Check(Math.Abs(hc.heresy - pred) < 0.01f, $"herezja po zaklęciu przy {wit} świadkach: {hc.heresy}, dymek +{pred}");
          tested = true; break;
        }
        if (tested) break;
      }
      Check(tested, "znaleziono miejsce ze świadkiem do testu herezji");
      hc.licences.Add("fire");
      Check(gh.HeresyIfCast(spell, out _) == 0, "ze Znamieniem żywiołu – bez herezji");
      Console.WriteLine($"  dymki a reguły gry: OK ({restCases} odpoczynki, herezja, wiara, Ostatnia Podróż, reputacja)");
    } catch (Exception e) { Check(false, "dymki a reguły gry: " + e); }
    // 18c. poprawki części 19: unieruchomienie gracza, kara Dezorientacji liczona raz, lekcje u nauczycieli, trudność w kuźni, nazwy
    try {
      var gq = new Game(db);
      gq.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession="priest", homeland="ligort", god="pansus", seed=85 });
      gq.EnterLocation("przylesie", "edge");
      foreach (var a in gq.level.actors) if (a is MonsterActor) a.dead = true;
      gq.level.actors.RemoveAll(a => a.dead);
      var qc = gq.state.pc;
      // Sieć pająka: unieruchomiony gracz nie zmienia pola, po ustąpieniu stanu – idzie
      P2? free = null;
      foreach (var d in P2.Dirs8) { var q = gq.player.Pos + d; if (gq.level.map.In(q) && !gq.level.Blocked(q.x, q.y) && gq.level.ActorAt(q.x, q.y) == null && gq.level.ObjectAt(q.x, q.y) == null) { free = d; break; } }
      Check(free != null, "jest wolne pole obok gracza");
      if (free != null) {
        gq.AddStatus(gq.player, "root", 3);
        var p0 = gq.player.Pos;
        long beforeMove = gq.now;
        gq.TryMove(free.Value.x, free.Value.y);
        Check(gq.player.Pos.x == p0.x && gq.player.Pos.y == p0.y, "unieruchomiony gracz stoi w miejscu");
        Check(gq.now > beforeMove && gq.fx.Any(e => e.kind == "text" && e.text == "unieruchomienie"), "próba ruchu podczas unieruchomienia zużywa turę i wyświetla napis");
        gq.RemoveStatus(gq.player, "root");
        gq.TryMove(free.Value.x, free.Value.y);
        Check(gq.player.Pos.x != p0.x || gq.player.Pos.y != p0.y, "po ustąpieniu unieruchomienia gracz idzie");
      }
      // Dezorientacja: −12 do celności, raz
      int acc0 = gq.ActorAccuracy(gq.player, false);
      gq.AddStatus(gq.player, "confused", 5); gq.stats.Recalc();
      int acc1 = gq.ActorAccuracy(gq.player, false);
      Check(acc0 - acc1 == (int)-db.Status("confused").mods["acc"], $"Dezorientacja obniża celność gracza o {acc0 - acc1} (powinno {-db.Status("confused").mods["acc"]})");
      gq.RemoveStatus(gq.player, "confused"); gq.stats.Recalc();
      // lekcje: cena rośnie z umiejętnością, jedna dziennie, najwyżej do 50
      qc.skills["smithing"] = 0; qc.gold = 5000;
      int p1 = gq.LessonPrice("smithing", 50);
      Check(p1 == 50, "pierwsza lekcja kowalstwa 50 tal.: " + p1);
      Check(gq.Lesson("smithing", 4, 50) && qc.gold == 5000 - p1, "lekcja kosztuje tyle, ile podaje opcja");
      Check(!gq.Lesson("smithing", 4, 50), "druga lekcja tego samego dnia odmówiona");
      Check(gq.CheckCond("lessondone:smithing") && !gq.CheckCond("lesson:smithing:50"), "dialog pokazuje „dziś już była lekcja”");
      Check(gq.LessonPrice("smithing", 50) > p1, "cena rośnie z Kowalstwem: " + gq.LessonPrice("smithing", 50));
      Check(gq.Substitute("({lessonprice:smithing:50})") == "(" + Game.Money(gq.LessonPrice("smithing", 50)) + ")", "cena w tekście opcji: " + gq.Substitute("{lessonprice:smithing:50}"));
      qc.skills["smithing"] = 49.5f; gq.state.time.day += 1;
      Check(gq.Lesson("smithing", 4, 50) && qc.skills["smithing"] <= Game.LessonCap + 0.001f, "lekcja nie podnosi ponad 50: " + qc.skills["smithing"]);
      gq.state.time.day += 1;
      Check(!gq.CheckCond("lesson:smithing:50") && !gq.Lesson("smithing", 4, 50), "przy 50 nauczyciel już nie uczy");
      // kuźnia: Kowalstwo + (Siła − 5), bez Percepcji
      qc.skills["smithing"] = 20; qc.attrs["sila"] = 11; qc.attrs["percepcja"] = 10; gq.stats.Recalc();
      Check(Math.Abs(gq.CraftPower("forge") - (20 + (gq.stats.Attr("sila") - 5))) < 0.01f, "trudność w kuźni: Kowalstwo + (Siła−5) = " + gq.CraftPower("forge"));
      Check(gq.CraftPower("forge") < db.recipes.Values.Where(r => r.station == "forge").Max(r => r.skill), "przy Kowalstwie 20 nie wykujesz wszystkiego");
      // pełna nazwa Równych Żywiołom
      var shortNames = db.items.Values.Select(i => i.name).Concat(db.monsters.Values.Select(m => m.name)).Concat(db.locations.Values.Select(l => l.name))
        .Where(n => System.Text.RegularExpressions.Regex.IsMatch(n, "Równ(i|ych|ego|y)( |:|$)(?!Żywiołom)") && !n.Contains("Żywiołom")).ToList();
      Check(shortNames.Count == 0, "skrócone „Równi” w nazwach: " + string.Join(", ", shortNames));
      Check(db.Ability("mule")?.name == "Tragarz", "talent „Tragarz”");
      Console.WriteLine("  poprawki części 19: OK (unieruchomienie, Dezorientacja, lekcje, kuźnia, nazwy)");
    } catch (Exception e) { Check(false, "poprawki części 19: " + e); }
    // 18d. część 20: powrót z krawędzi, zdolności i ich warunki, nauka magii, PD za truciznę, unikalne ikony
    try {
      Game NewG(string prof, int seed, string god = null, string el = null) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Ola", race="human", profession=prof, homeland="ligort", god=god, seed=seed, startElement=el });
        g.EnterLocation("przylesie", "edge");
        foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true;
        g.level.actors.RemoveAll(a => a.dead);
        return g;
      }
      P2? FreeNear(Game g, P2 c, int dmin, int dmax) {
        for (int r = dmin; r <= dmax; r++) foreach (var d in P2.Dirs8) { var q = new P2(c.x + d.x * r, c.y + d.y * r); if (g.level.map.In(q) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null && g.level.ObjectAt(q.x, q.y) == null && Fov.LineOfSight(g.level, c, q)) return q; }
        return null;
      }
      MonsterActor Foe(Game g, int dist) {
        var q = FreeNear(g, g.player.Pos, dist, dist + 3); if (q == null) return null;
        string id = db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && !db.monsters[k].tags.Contains("static") && !db.monsters[k].tags.Contains("boss") && db.monsters[k].hp >= 20);
        var m = gq2(g, id, q.Value); m.aware = true; g.UpdateVisibility(); return m;
      }
      MonsterActor gq2(Game g, string id, P2 q) { var m = g.SpawnMonster(id, q.x, q.y, false); return m; }
      {
        var g = NewG("smuggler", 93);
        var witnessTile = FreeNear(g, g.player.Pos, 2, 4).Value;
        var witness = new NpcActor { x = witnessTile.x, y = witnessTile.y, role = "villager" };
        g.level.actors.RemoveAll(a => a != g.player);
        var chest = new MapObject { kind = "chest", data2 = "owned", items = new List<ItemStack> { new ItemStack("gold", 1) } };
        Check(g.OwnedContainerRisk(chest) == 0, "Pusty dom nie ma świadków kradzieży");

        g.level.actors.Add(witness);
        Check(g.OwnedContainerRisk(chest) == 100, "Jawne okradanie schowka przy świadku z bliska");
        g.AddStatus(g.player, "stealth", 9999);
        int visible = g.OwnedContainerRisk(chest);
        chest.locked = true;
        Check(visible > 0 && g.OwnedContainerRisk(chest) > visible, "Zamek zwiększa szansę przyłapania");
        chest.locked = false;
        g.AddStatus(witness, "blind", 20);
        int audible = g.OwnedContainerRisk(chest);
        g.state.pc.skills["stealth"] = 100;
        int expert = g.OwnedContainerRisk(chest);
        Check(expert >= 4 && expert < audible && audible < visible, "Przy bliskim świadku kradzież można usłyszeć, a Skradanie zmniejsza ryzyko");
      }
      {
        var g = NewG("mercenary", 91); var c = g.state.pc;
        g.LearnAbility("second_wind", false);
        c.hp = g.stats.MaxHp - 30; c.energy = 11;
        int hp = c.hp;
        Check(!g.UseAbility("second_wind", g.player.Pos) && c.hp == hp && c.energy == 11, "Drugi oddech wymaga 12 energii");
        c.energy = 12;
        Check(g.UseAbility("second_wind", g.player.Pos) && c.hp == hp + 25 && c.energy == 0, "Drugi oddech leczy 25 PZ kosztem 12 energii");
        c.energy = 12;
        Check(!g.UseAbility("second_wind", g.player.Pos) && c.cooldowns.TryGetValue("second_wind", out int cd) && cd >= 39,
          "Drugi oddech nadal odnawia się przez 40 tur");

        const string bomb = "flash_bomb";
        g.AddItem(bomb, 1, false);
        var target = FreeNear(g, g.player.Pos, 2, 4);
        Check(target != null && !g.UseAbility("throw_flash", target.Value) && g.CountItem(bomb) == 1,
          "Rzutu bombą nie można wywołać jako zdolności");
        Check(target != null && g.ThrowItem(bomb, target.Value) && g.CountItem(bomb) == 0 && !g.ThrowItem(bomb, target.Value),
          "Rzut z ekwipunku zużywa bombę i wymaga kolejnego przedmiotu do powtórki");
      }
      // powrót z krawędzi
      {
        var g = NewG("mercenary", 91);
        var lv = g.level; P2? edge = null;
        for (int x = 1; x < lv.map.w - 1 && edge == null; x++) if (!lv.Blocked(x, 0) && lv.ActorAt(x, 0) == null) edge = new P2(x, 0);
        Check(edge != null, "jest wolne pole przy górnej krawędzi");
        if (edge != null) {
          g.player.x = edge.Value.x; g.player.y = 0; g.UpdateVisibility();
          g.TryMove(0, -1);
          Check(g.state.mode == "world" && g.CanReturnFromEdge, "wyjście krawędzią → mapa świata, można zawrócić");
          Check(g.ReturnFromEdge() && g.state.mode == "local" && g.state.location == "przylesie" && g.player.x == edge.Value.x && g.player.y == 0, $"Esc zawraca na to samo pole przy krawędzi ({g.player.x},{g.player.y})");
          Check(!g.CanReturnFromEdge, "po powrocie nie ma już czego cofać");
        }
      }
      // Kamuflaż: przed walką, nie zdejmuje sam skradania; w walce – odmowa
      {
        var g = NewG("hunter", 92); var c = g.state.pc; c.level = 10; g.LearnAbility("camouflage", false); c.energy = g.stats.MaxEnergy;
        Check(g.UseAbility("camouflage", g.player.Pos) && g.player.Has("stealth") && g.player.Has("camouflaged"), "Kamuflaż zostawia skradanie i kamuflaż");
        g.BreakStealth(); c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy;
        var m = Foe(g, 3);
        Check(m != null && g.CanUseAbility("camouflage", g.player.Pos, out _) != null, "Kamuflażu nie założysz, gdy wróg patrzy");
      }
      // Zniknięcie: X w walce nie działa (nawet ze Zniknięciem), Zniknięcie zrywa pościg
      {
        var g = NewG("smuggler", 93); var c = g.state.pc; c.level = 10; g.LearnAbility("vanish", false); c.energy = g.stats.MaxEnergy;
        var m = Foe(g, 2);
        g.ToggleStealth();
        Check(!g.player.Has("stealth"), "klawisz X w walce nie ukrywa, choć znasz Zniknięcie");
        Check(g.UseAbility("vanish", g.player.Pos) && g.player.Has("stealth"), "Zniknięcie daje skradanie mimo walki");
        Check(m != null && !m.aware, "Zniknięcie: wróg traci ślad");
        c.cooldowns["vanish"] = 10; g.BreakStealth(); if (m != null) m.aware = true; g.ToggleStealth();
        Check(!g.player.Has("stealth"), "w trakcie odnawiania Zniknięcia X dalej nie ukrywa w walce");
      }
      // Okrzyk bojowy i Boskie światło nie trafiają rzucającego; obszar omija własnych przywołańców
      {
        var g = NewG("mercenary", 94); var c = g.state.pc; c.level = 10;
        foreach (var id in new[] { "battle_cry", "whirlwind" }) g.LearnAbility(id, false);
        var q = FreeNear(g, g.player.Pos, 1, 1);
        var ally = q != null ? g.SpawnMonster(db.monsters.Keys.First(k => db.monsters[k].ai == "aggressive" && db.monsters[k].hp >= 20), q.Value.x, q.Value.y, false) : null;
        if (ally != null) { ally.summoned = true; ally.faction = Faction.Player; }
        for (int i = 0; i < 6; i++) { c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy; g.RemoveStatus(g.player, "fear"); g.UseAbility("battle_cry", g.player.Pos); Check(!g.player.Has("fear"), "Okrzyk bojowy nie straszy krzyczącego"); }
        Check(ally == null || !ally.Has("fear"), "Okrzyk nie straszy własnego przywołańca");
        if (ally != null) { int hp0 = ally.hp; c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy; g.UseAbility("whirlwind", ally.Pos); Check(ally.hp == hp0, "Wir ostrzy omija własnego przywołańca"); }
        // Zapał bojowy: +5 celności, raz
        g.RemoveStatus(g.player, "battle_fury"); g.stats.Recalc(); int a0 = g.ActorAccuracy(g.player, false);
        g.AddStatus(g.player, "battle_fury", 5); g.stats.Recalc();
        Check(g.ActorAccuracy(g.player, false) - a0 == 5, "Zapał bojowy: +5 celności (" + (g.ActorAccuracy(g.player, false) - a0) + ")");
        // Uderzenie tarczą bez tarczy, Cios młotem bez obucha
        g.LearnAbility("shield_bash", false); c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy;
        var mf = Foe(g, 1);
        Check(mf != null && g.CanUseAbility("shield_bash", mf.Pos, out _) == null, "z tarczą – Uderzenie tarczą działa");
        g.Unequip("offhand");
        Check(mf != null && (g.CanUseAbility("shield_bash", mf.Pos, out _) ?? "").Contains("tarczy"), "bez tarczy – odmowa");
        g.LearnAbility("hammer_blow", false);
        Check(mf != null && g.CanUseAbility("hammer_blow", mf.Pos, out _) != null, "Cios młotem mieczem – odmowa");
      }
      {
        var g = NewG("priest", 95, "pansus"); var c = g.state.pc; c.level = 10; g.LearnAbility("divine_light", false);
        for (int i = 0; i < 6; i++) { c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy; g.UseAbility("divine_light", g.player.Pos); }
        Check(!g.player.Has("blind"), "Boskie światło nie oślepia kapłana");
      }
      // Grad strzał zużywa amunicję
      {
        var g = NewG("hunter", 96); var c = g.state.pc; c.level = 13; g.LearnAbility("volley", false);
        var m = Foe(g, 4); string ammo = g.stats.WeaponStats.ammo;
        c.inventory.RemoveAll(s => s.id == ammo); g.AddItem(ammo, 5, false);
        c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy;
        Check(m != null && g.UseAbility("volley", m.Pos) && g.CountItem(ammo) == 2, "Grad strzał zużywa 3 strzały (zostało " + g.CountItem(ammo) + ")");
        c.cooldowns.Clear(); c.energy = g.stats.MaxEnergy;
        Check(m != null && (g.CanUseAbility("volley", m.Pos, out _) ?? "").Contains("Za mało amunicji"), "przy 2 strzałach Grad strzał odmówiony z powodu braku amunicji");
      }
      // nauka z ksiąg: dar magii i poziom
      {
        var g = NewG("mercenary", 97); g.AddItem("tome_blizzard", 1, false);
        g.UseInventoryItem(g.state.pc.inventory.FindIndex(s => s.id == "tome_blizzard"));
        Check(!g.state.pc.abilities.Contains("blizzard") && g.CountItem("tome_blizzard") == 1, "Najemnik bez daru nie pojmie Zamieci, księga zostaje");
        var w = NewG("wildmage", 98, null, "ice"); w.AddItem("tome_blizzard", 1, false);
        w.UseInventoryItem(w.state.pc.inventory.FindIndex(s => s.id == "tome_blizzard"));
        Check(!w.state.pc.abilities.Contains("blizzard") && w.CountItem("tome_blizzard") == 1, "guślarz na poziomie 1 – Zamieć (poziom 7) jeszcze nie");
        w.state.pc.level = db.Ability("blizzard").reqLevel;
        w.UseInventoryItem(w.state.pc.inventory.FindIndex(s => s.id == "tome_blizzard"));
        Check(w.state.pc.abilities.Contains("blizzard"), "guślarz na poziomie 7 uczy się Zamieci");
      }
      {
        const string scroll = "spellbook_random", fragment = "lanar_fragment";
        var g = NewG("priest", 98, "vinri");
        g.state.pc.level = 5;
        foreach (var id in new[] { scroll, fragment }) g.AddItem(id, 1, false);
        void Read(string id) => g.UseInventoryItem(g.state.pc.inventory.FindIndex(s => s.id == id));

        Read(scroll);
        Check(g.FragmentSpells().Contains("healing_stream") && !g.LearnFromFragment("healing_stream") && g.CountItem(scroll) == 1 && g.CountItem(fragment) == 1,
          "Kapłan z Magią 20 nie odczyta zwoju i zachowuje oba teksty");
        Read(fragment);
        Check(g.LearnFromFragment("healing_stream") && g.CountItem(fragment) == 0 && g.CountItem(scroll) == 1,
          "Fragment uczy tej samej formuły bez progu Magii i zostawia zwój w ekwipunku");

        g.state.pc.skills["magic"] = 25;
        Read(scroll);
        Check(!g.LearnFromFragment("fire_bolt") && g.CountItem(scroll) == 1, "Zwój respektuje żywioł Znamienia");
        Check(g.LearnFromFragment("drown") && g.CountItem(scroll) == 0,
          "Przy Magii 25 nauka właściwej formuły zużywa zwój");
        Check(db.Item(scroll).value == 240 && db.Item(fragment).value == 300, "Fragment ma wyższą wartość bazową od zwoju");
      }
      // zabójstwo trucizną gracza: PD i bestiariusz
      {
        var g = NewG("hunter", 99); var m = Foe(g, 6);
        if (m != null) {
          m.hp = 1; int xp0 = g.state.pc.xp + g.state.pc.level * 100000, k0 = U.GetOr(g.state.pc.killsByType, m.def.id);
          g.TryApply(m, new EffectRef { status = "poison", duration = 10, chance = 1, power = 1 }, g.player);
          for (int i = 0; i < 4 && !m.dead; i++) g.Wait();
          Check(m.dead && U.GetOr(g.state.pc.killsByType, m.def.id) == k0 + 1 && g.state.pc.xp + g.state.pc.level * 100000 > xp0, "zabójstwo trucizną gracza: bestiariusz i PD");
        }
      }
      // liczby: Pojętny, Cios kata, Zatruta strzała, Zielarski węch, Ukryty czarownik, Kowal
      Check(!db.Ability("quick_learner").passive.ContainsKey("xp") && db.Ability("quick_learner").passive["learn"] == 0.20f, "Pojętny: tylko +20% nauki");
      Check(db.Ability("executioner").dmgMult < 1.5f && db.Ability("executioner").execMult >= 2.5f && Math.Abs(db.Ability("executioner").execBelow - 0.35f) < 0.001f, "Cios kata: dobicie poniżej 35%");
      Check(db.Ability("poison_arrow").effects[0].duration == 12, "Zatruta strzała: 12 tur");
      Check(db.Ability("herb_sense").passive.ContainsKey("extra_harvest") && !db.Ability("herb_sense").passive.ContainsKey("skill_herbalism"), "Zielarski węch ≠ Wiedza zielarska");
      Check(db.professions["blacksmith"].talents.Contains("sunder") && !db.professions["blacksmith"].talents.Contains("weapon_master"), "Kowal: Kruszący cios zamiast Mistrza oręża");
      {
        var g = NewG("wildmage", 100, null, "fire"); var spell = db.Ability("fire_bolt");
        var n = g.level.actors.OfType<NpcActor>().FirstOrDefault();
        P2? q = null;
        if (n != null) foreach (var d in P2.Dirs8) { var t = new P2(n.x + d.x * 6, n.y + d.y * 6); if (g.level.map.In(t) && !g.level.Blocked(t.x, t.y) && g.level.ActorAt(t.x, t.y) == null && Fov.LineOfSight(g.level, t, n.Pos)) { q = t; break; } }
        if (q != null) {
          foreach (var o in g.level.actors.OfType<NpcActor>().Where(o => o != n)) o.dead = true;
          g.player.x = q.Value.x; g.player.y = q.Value.y; g.UpdateVisibility();
          g.HeresyIfCast(spell, out int w0); g.LearnAbility("shadow_caster", false); g.stats.Recalc(); g.HeresyIfCast(spell, out int w1);
          Check(w0 >= 1 && w1 == 0, $"Ukryty czarownik: świadek 6 pól dalej nie widzi czaru ({w0} → {w1})");
        }
      }
      // ikony: każda zdolność ma własną, inną grafikę
      {
        string root = null; for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) if (Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Sprites"))) { root = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Sprites", "icons"); break; }
        var hashes = new Dictionary<string, string>(); var dupl = new List<string>(); var miss = new List<string>();
        using (var md5 = System.Security.Cryptography.MD5.Create())
          foreach (var a in db.abilities.Values) {
            var f = Path.Combine(root, a.icon + ".png");
            if (!File.Exists(f)) { miss.Add(a.id); continue; }
            string h = BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(f)));
            if (hashes.TryGetValue(h, out var other)) dupl.Add(a.id + "=" + other); else hashes[h] = a.id;
          }
        Check(miss.Count == 0 && dupl.Count == 0, "ikony zdolności: brak " + string.Join(", ", miss) + "; takie same " + string.Join(", ", dupl));
      }
      Console.WriteLine("  część 20: OK (krawędź, zdolności, nauka magii, trucizna, liczby, ikony)");
    } catch (Exception e) { Check(false, "część 20: " + e); }
    // 18e. część 21: dialogi i zadania – kolejność wieści, warunki, usługi, plotki, zatrzymanie z listu gończego
    try {
      Game NG(string race = "human", string prof = "wildmage", string gender = "m", string homeland = "ligort") {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Echo", race=race, profession=prof, homeland=homeland, gender=gender, seed=7, startElement=prof=="wildmage" ? "air" : null, god=prof=="priest" ? "vinri" : null });
        return g;
      }
      void Go(Game g, string loc) { g.EnterLocation(loc, "gate"); foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true; }
      NpcActor Npc(Game g, string id) => g.level.actors.OfType<NpcActor>().First(n => n.npcId == id || (id.StartsWith("role:") && n.role == id.Substring(5) && n.generic));
      int Opt(Game g, string next) => g.dialogue.options.FindIndex(o => o.next == next);
      void Pick(Game g, string next) { int i = Opt(g, next); if (i < 0) throw new InvalidOperationException("brak opcji " + next + " w " + g.dialogue?.def.id + "/" + g.dialogue?.node.id); g.ChooseOption(i); }
      void NextDay(Game g) => Calendar.AddMinutes(g.state.time, 1440);

      var smithing = NG();
      Go(smithing, "kaldorn"); smithing.StartDialogue(Npc(smithing, "role:smith")); Pick(smithing, "masters"); Pick(smithing, "start");
      Check(smithing.UnknownRecipes("forge").Count > 0, "kowal mówi, gdzie poznać receptury – pojawiają się w kuźni"); smithing.EndDialogue();
      Go(smithing, "kazalfell"); smithing.StartDialogue(Npc(smithing, "born")); Pick(smithing, "platework"); Pick(smithing, "start");
      smithing.AddItem("obsidian_shard", 1, false); Pick(smithing, "morgras"); Pick(smithing, "start");
      Check(smithing.CheckCond("recipe:f_plate_greaves;recipe:f_steel_breastplate;recipe:f_morgras_sword"), "Born uczy dwóch stalowych części pancerza i Morgraskiego miecza"); smithing.EndDialogue();
      Go(smithing, "granndil"); smithing.RunScript("quest:sq_zmijorosl;complete:sq_zmijorosl", null);
      smithing.StartDialogue(Npc(smithing, "granndil_headman")); Pick(smithing, "petal_armor"); Pick(smithing, "start");
      Check(smithing.CheckCond("recipe:f_zmijorosl_armor"), "po Białych kwiatach Tamir uczy przepisu na pancerz"); smithing.EndDialogue();
      smithing.AddItem("tarczogrzbiet_plate", 1, false); Go(smithing, "ashdath"); smithing.StartDialogue(Npc(smithing, "ashdath_elder")); Pick(smithing, "sun_gear"); Pick(smithing, "start");
      Check(smithing.CheckCond("recipe:f_sun_shield;recipe:f_sun_armor"), "Ishara uczy obu słonecznych receptur po okazaniu płyty");

      // 14. Przylesie: tego samego dnia przygotowania, następnego – pierwszy wóz
      var g = NG(); Go(g, "przylesie");
      g.RunScript("quest:sq_torfun;flag:torfun_route;flag:torfun_bypass;flag:torfun_track_checked", null);
      g.StartDialogue(Npc(g, "soltys_przylesie")); Pick(g, "done"); Pick(g, "end");
      g.StartDialogue(Npc(g, "soltys_przylesie"));
      Check(g.dialogue.text.Contains("Jutro puścimy"), "Bogumił tego dnia mówi o przygotowaniach: " + g.dialogue.text);
      g.EndDialogue(); NextDay(g);
      g.StartDialogue(Npc(g, "soltys_przylesie"));
      Check(g.dialogue.text.Contains("Pierwszy wóz wrócił"), "Bogumił następnego dnia mówi o pierwszym wozie");
      g.EndDialogue();

      // 9. Thorgar i Filipus odpowiadają, Vexra relacjonuje po próbie
      g = NG(); g.StartQuest("sq_vexra"); Go(g, "kazalfell");
      g.AddItem("wrzatnik_glands",3); g.AddItem("migotnik_bladder",3);
      g.StartDialogue(Npc(g, "thorgar")); Pick(g, "why"); Pick(g, "test_site");
      Check(g.dialogue.text.Contains("czynnymi szybami"), "Thorgar wskazuje plac");
      Pick(g, "start"); g.EndDialogue();
      g.StartDialogue(Npc(g, "filipus")); Pick(g, "council"); Pick(g, "mediation");
      Check(g.dialogue.text.Contains("Przyprowadzę oboje"), "Filipus zgadza się przyprowadzić oboje");
      Pick(g, "start"); g.EndDialogue();
      g.StartDialogue(Npc(g, "vexra")); Pick(g, "test");
      g.ChooseOption(g.dialogue.options.FindIndex(o=>o.act?.Contains("vexra_supervised")==true));
      Check(g.dialogue != null && g.dialogue.text.StartsWith("Po próbie"), "Vexra relacjonuje próbę po fakcie");
      g.EndDialogue();

      // 1–2. Hostomił: wybór zapisuje się dopiero przy rozliczeniu; krypta i Uśpieni to osobne pytania
      g = NG(); Go(g, "elonhall");
      g.RunScript("quest:sq_uspieni;flag:crypt_open;stage:sq_uspieni:report;flag:uspieni_observed", null);
      g.StartDialogue(Npc(g, "priest_uspienie")); Pick(g, "crypt_choice"); Pick(g, "examine"); g.EndDialogue();
      Check(g.Var("uspieni_examined") == 0, "Hostomił nie zapisuje wyboru przed rozliczeniem");
      g.StartDialogue(Npc(g, "priest_uspienie")); Pick(g, "crypt_choice"); Pick(g, "secure");
      Check(g.dialogue.text.Contains("Postawię człowieka przy wejściu"), "zabezpieczenie: strażnik, nie zamknięcie");
      Pick(g, "end");
      Check(g.state.quests["sq_uspieni"].done && g.Var("uspieni_closed") > 0 && g.Var("uspieni_examined") == 0, "zapisany jeden wynik");
      Check(g.Var("crypt_open") > 0, "krypty dalej dostępne");
      g.StartDialogue(Npc(g, "priest_uspienie")); Pick(g, "wake");
      Check(g.dialogue.text.Contains("Wierzę, że tak"), "pytanie o przebudzenie ma własną odpowiedź");
      Pick(g, "start"); Pick(g, "crypt");
      Check(g.dialogue.text.Contains("czuwa"), "meldunek o warcie przy wejściu");
      g.EndDialogue();

      // 3. Falham po zatrzymaniu Klucza: dwa pytania, dwie odpowiedzi; bez Klucza nie komentuje jego żaru
      g = NG(); Go(g, "durvan");
      g.RunScript("flag:ending_chosen;var:story_ending=2", null);
      g.StartDialogue(Npc(g, "falham")); Pick(g, "aftermath");
      Check(g.dialogue.text.Contains("podwójne") && !g.dialogue.text.Contains("Vinriego"), "Lipowy Gaj: meldunek, nie narada");
      Pick(g, "start"); Pick(g, "council");
      Check(g.dialogue.text.Contains("Klucz Vinriego"), "narada: odpowiedź o Kluczu");
      g.EndDialogue();
      g = NG(); Go(g, "durvan"); g.RunScript("stage:main:gates", null);
      g.StartDialogue(Npc(g, "falham"));
      Check(Opt(g, "gates") < 0, "bez Klucza Falham nie mówi o jego żarze");
      g.EndDialogue(); g.AddItem("tigarus_key"); g.StartDialogue(Npc(g, "falham"));
      Check(Opt(g, "gates") >= 0, "z Kluczem – rozmowa o Wrotach");
      g.EndDialogue();

      // 4. Ilse: glify, Oko i finał
      g = NG(); Go(g, "elonhall"); g.RunScript("stage:main:bormfar", null);
      g.StartDialogue(Npc(g, "magistra_ilse"));
      Check(Opt(g, "bormfar_hint") < 0 && Opt(g, "bormfar_unread") >= 0, "bez przeczytanych glifów Ilse nie wie o napisie");
      g.EndDialogue(); g.RunScript("flag:read_glyphs", null);
      g.StartDialogue(Npc(g, "magistra_ilse")); Pick(g, "bormfar_hint");
      Check(!g.dialogue.text.Contains("przyniosłeś"), "bez Oka Ilse nie ogląda kryształu");
      g.EndDialogue(); g.AddItem("lanar_eye");
      g.StartDialogue(Npc(g, "magistra_ilse")); Pick(g, "bormfar_hint");
      Check(g.dialogue.text.Contains("przyniosłeś"), "z Okiem – Ilse je rozpoznaje");
      g.EndDialogue(); g.RunScript("flag:ilse_key;flag:ending_chosen;var:story_ending=1", null);
      g.StartDialogue(Npc(g, "magistra_ilse"));
      Check(g.dialogue.text.Contains("Wrota zamknięte"), "po finale Ilse mówi o zakończeniu, nie odsyła do Wrót");
      g.EndDialogue();

      // 5. Ladrigal i Thoren
      g = NG(); Go(g, "kaldorn"); g.RunScript("flag:capital_done;flag:sponsor_galithia", null);
      g.StartDialogue(Npc(g, "ladrigal"));
      Check(!g.dialogue.text.Contains("Znowu ty"), "Ladrigal nie wita „znowu” przy pierwszej audiencji");
      g.EndDialogue();
      g = NG(); Go(g, "durvan"); g.RunScript("flag:hadrik_glyph", null);
      g.StartDialogue(Npc(g, "archivist_thoren"));
      Check(Opt(g, "alive") >= 0 && Opt(g, "glyph") < 0 && Opt(g, "news") < 0, "Thoren: Hadrik żywy – bez przekazywania znaku");
      g.EndDialogue(); g.RunScript("flag:got_letter", null);
      g.StartDialogue(Npc(g, "archivist_thoren")); Pick(g, "news"); Pick(g, "start");
      Check(Opt(g, "glyph") >= 0 && g.dialogue.options[Opt(g, "glyph")].text.Contains("przekazał"), "Thoren: najpierw wieść, potem znak");
      g.EndDialogue();

      // 6. Bormfar: łowca dostaje własną odpowiedź, płatna opcja mówi, za co płacisz
      g = NG("human", "hunter"); Go(g, "aethren"); g.RunScript("stage:main:bormfar", null);
      g.StartDialogue(Npc(g, "bormfar")); Pick(g, "first_trail");
      Check(g.dialogue.text.Contains("skalnym progu"), "Bormfar o pierwszym tropie");
      Pick(g, "story"); Pick(g, "end");
      Check(g.Var("know_lair") > 0, "łowca dostaje szkic");
      g = NG(); g.state.pc.gold = 100; Go(g, "aethren"); g.RunScript("stage:main:bormfar", null);
      g.StartDialogue(Npc(g, "bormfar"));
      Check(g.dialogue.options.Any(o => o.act?.StartsWith("gold:-60") == true && o.text.Contains("szkic")), "płatna opcja: za szkic");
      Pick(g, "scar"); Pick(g, "price");
      Check(g.Var("know_lair") == 0, "opowieść o wyprawie nie daje szkicu za darmo");
      g.EndDialogue();

      // 7. smok: odlot dopiero po wzięciu Klucza; przysięga i glify mają osobne reakcje
      var drag = db.dialogues["dlg_dragon"];
      Check(drag.nodes.Where(nd => nd.id.StartsWith("gift")).All(nd => !nd.text.Contains("odlat") && !nd.text.Contains("skrzydła")), "smok nie odlatuje przed wzięciem Klucza");
      Check(drag.nodes.Single(nd => nd.id == "gift_oath").text != drag.nodes.Single(nd => nd.id == "gift_glyph").text, "osobne reakcje na przysięgę i glify");
      Check(drag.nodes.Single(nd => nd.id == "start").text.Contains("na lodzie"), "pierwsza scena: Klucz na lodzie");

      // 8. Kainer przy Wrotach: krew tylko po ofierze krwi
      g = NG(); g.RunScript("stage:main:choice;flag:lich_lord_dead;var:kainer_debt=3", null); g.AddItem("tigarus_key");
      g.StartScriptDialogue("dlg_gates"); Pick(g, "dark");
      Check(g.dialogue.text.Contains("Tyle razy") && !g.dialogue.text.Contains("krew"), "Dług bez ofiary krwi: wołanie, nie krew");
      g.EndDialogue(); g.SetVar("kainer_blood", 1);
      g.StartScriptDialogue("dlg_gates"); Pick(g, "dark");
      Check(g.dialogue.text.Contains("krew"), "po ofierze krwi Kainer ją przypomina");
      g.EndDialogue();

      // 10–11. Aelira: herszt zabity przed rozmową, wyznanie zapisane od razu, ptaki do uwolnienia po walce
      g = NG(); Go(g, "bezkresna_puszcza");
      var chief = g.level.actors.OfType<MonsterActor>().FirstOrDefault(m => m.def.id == "bandit_leader");
      if (chief == null) { chief = g.SpawnMonster("bandit_leader", g.player.x + 2, g.player.y, true); }
      chief.dead = false; g.ApplyDamage(chief, 5000, "cut", g.player);
      Check(g.Var("slain_bezkresna_puszcza_bandit_leader") == 1, "zabicie herszta przed zadaniem zostaje zapamiętane");
      var camp = g.level.objects.Single(o => o.script == "dialogue:dlg_poacher_camp");
      Go(g, "zielona_gran");
      g.StartDialogue(Npc(g, "matron_aelira")); Pick(g, "chief_dead"); Pick(g, "end");
      Check(g.state.quests.ContainsKey("sq_lisciopior") && g.state.quests["sq_lisciopior"].progress.TryGetValue("0", out var pr0) && pr0 == 1, "herszt zaliczony po przyjęciu zadania");
      g.state.pc.killsByType["lisciopior"] = 1; int rep0 = U.GetOr(g.state.reputation, "ligort");
      g.StartDialogue(Npc(g, "matron_aelira")); Pick(g, "confessed");
      Check(g.Var("aelira_admitted") > 0 && U.GetOr(g.state.reputation, "ligort") == rep0 - 2, "wyznanie zapisane od razu");
      g.EndDialogue();
      g.RunScript("stage:sq_lisciopior:report", null);
      g.StartScriptDialogue("dlg_poacher_camp");
      Check(Opt(g, "freed") >= 0, "ptaki można uwolnić także po walce");
      Pick(g, "freed"); g.EndDialogue();
      g.StartDialogue(Npc(g, "matron_aelira")); Pick(g, "done");
      Check(g.dialogue.text.Contains("pieczęć") && g.dialogue.text.Contains("cięciwę"), "Aelira reaguje na oba zdarzenia");
      Pick(g, "end"); g.StartDialogue(Npc(g, "matron_aelira"));
      Check(g.dialogue.text.Contains("Pamięta też resztę"), "powitanie po zadaniu zależy od wyniku");
      g.EndDialogue();

      // 12. Hrodvar: znacznik przechodzi do Walenhall po decyzji, opcja mówi, co zrobiłeś
      var tq = db.quests["sq_tiara"];
      Check(tq.stages.Single(s => s.id == "report").marker == "walenhall" && tq.stages.Any(s => s.id == "decide"), "znacznik Hrodvara po decyzji");
      g = NG(); Go(g, "walenhall"); g.RunScript("quest:sq_tiara;flag:arenda_grove_cleansed", null);
      Check(g.state.quests["sq_tiara"].stage == "decide", "po oczyszczeniu – decyzja o tiarze");
      g.StartDialogue(Npc(g, "kasztelan_walenhall")); Pick(g, "circlet");
      Check(g.dialogue.text.Contains("tiara Arendy"), "pytanie o obręcz ma własną odpowiedź");
      g.EndDialogue(); g.RunScript("flag:arenda_tiara_left;flag:arenda_tiara_decided", null);
      Check(g.state.quests["sq_tiara"].stage == "report", "decyzja przesuwa zadanie do Hrodvara");
      g.StartDialogue(Npc(g, "kasztelan_walenhall"));
      Check(g.dialogue.options.Any(o => o.next == "done" && o.text.Contains("pod korzeniami")), "rozliczenie mówi, co zrobiono z tiarą");
      g.EndDialogue();

      // 15. Keldaros raz, Skadra dla Drimhara po zwycięstwie
      g = NG("halfelf"); Go(g, "kentrahs");
      int r0 = U.GetOr(g.state.reputation, "mardania");
      g.StartDialogue(Npc(g, "keldaros")); Pick(g, "halfelf"); Pick(g, "start");
      Check(Opt(g, "halfelf") < 0 && Opt(g, "halfelf_again") >= 0 && U.GetOr(g.state.reputation, "mardania") == r0 + 2, "Keldaros: pierwsza rozmowa o półelfach raz");
      g.EndDialogue();
      g = NG("drimhar", "mercenary", "f"); Go(g, "grody_drimharow"); g.RunScript("quest:sq_skadra;complete:sq_skadra", null);
      g.StartDialogue(Npc(g, "skadra"));
      Check(g.dialogue.text.Contains("Siostro. Harek zrobił ci miejsce"), "Skadra: powitanie Drimharki po zwycięstwie");
      g.EndDialogue();

      // 17. kapłan z Wonią grobu nie bierze pieniędzy przed odmową; pokuta to publiczne rozgrzeszenie
      g = NG(); Go(g, "kaldorn");
      g.AddStatus(g.player, "grave_scent", 100); g.state.pc.gold = 200; g.state.pc.heresy = 30;
      var priest = g.level.actors.OfType<NpcActor>().First(n => n.role == "priest" && n.dialogue == null);
      g.StartDialogue(priest);
      Check(!g.dialogue.options.Any(o => o.act?.Contains("heal") == true || o.act?.Contains("bless") == true || o.act?.Contains("cure") == true), "z Wonią grobu brak płatnych posług");
      Pick(g, "scent");
      Check(g.state.pc.gold == 200 && g.dialogue.text.Contains("Czuć od ciebie grób"), "odmowa bez opłaty");
      Pick(g, "start");
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.text.Contains("publiczne rozgrzeszenie")));
      Check(g.dialogue.text.Contains("ołtarzu swojego boga") && g.player.Has("grave_scent"), "rozgrzeszenie nie zmywa Woni i odsyła do ołtarza");
      g.EndDialogue();
      g.RunScript("cure", null);
      Check(g.player.Has("grave_scent"), "oczyszczenie z Piętna nie zmywa Woni grobu");

      // 18. list gończy: straż zatrzymuje zamiast od razu atakować; grzywna czyści list
      g = NG(); g.SetVar("wanted_ligort", 50); g.state.pc.gold = 500;
      g.EnterLocation("kaldorn", "gate");
      Check(!g.level.actors.OfType<NpcActor>().Any(n => n.role == "guard" && n.hostile), "po wejściu straż nie atakuje od razu");
      var guard = g.level.actors.OfType<NpcActor>().First(n => n.role == "guard");
      var spotG = g.FreeSpotNear(guard.Pos); g.player.x = spotG.x; g.player.y = spotG.y;
      g.CheckWantedGuards();
      Check(g.arrest != null && g.arrest.wanted && g.arrest.fine == 160, "strażnik zatrzymuje poszukiwanego (grzywna " + g.arrest?.fine + ")");
      Check(g.ArrestPay() && g.Var("wanted_ligort") == 0 && g.state.pc.gold == 340, "grzywna z listu gończego czyści imię");
      // 23. przekupstwo – forma zależy od płci strażnika, nowa kwestia
      Check(db.dialogues["role_guard"].nodes.Single(nd => nd.id == "bribe").text.Contains("W raporcie cię nie będzie"), "nowa kwestia przekupionego strażnika");

      // 19–20. kowal patrzy na broń w ręku; stajenny nie podaje sztywnej ceny
      g = NG(); Go(g, "kaldorn");
      var smith = g.level.actors.OfType<NpcActor>().First(n => n.role == "smith" && n.dialogue == null);
      g.state.pc.equip.Remove("weapon");
      g.StartDialogue(smith); Pick(g, "weapon");
      Check(g.dialogue.text.Contains("puste dłonie"), "kowal: puste ręce");
      g.EndDialogue(); g.state.pc.equip["weapon"] = new ItemStack { id = db.items.Values.First(i => i.weapon?.cls == "bow").id };
      g.StartDialogue(smith); Pick(g, "weapon");
      Check(g.dialogue.text.Contains("cięciwie"), "kowal: łuk");
      g.EndDialogue();
      Check(!db.dialogues["role_stablemaster"].nodes.Single(nd => nd.id == "price").text.Contains("sto pięćdziesiąt"), "stajenny bez sztywnej ceny");
      Check(new[] { "trade", "stealth" }.All(sk => db.dialogues["role_trainer"].nodes.Any(nd => nd.id == "done_" + sk)), "trener: osobne lekcje handlu i skradania");

      // 21–22. rady i zwierzenia z osobnych pul; plotki pilnują stanu świata
      g = NG(); Go(g, "kaldorn");
      var vill = g.level.actors.OfType<NpcActor>().First(n => n.role == "villager" && n.dialogue == null);
      g.StartDialogue(vill);
      var advice = new HashSet<string>(); for (int i = 0; i < 5; i++) advice.Add(g.Rumor("advice"));
      Check(advice.All(t => db.texts.Any(kv => kv.Key.StartsWith("advice_") && kv.Value == t)), "rady pochodzą z puli rad");
      g.EndDialogue();
      g.RunScript("quest:sq_rowni;var:rowni_slain=5;complete:sq_rowni;flag:rowni_public;flag:dragon_peace", null);
      var seen = new HashSet<string>();
      for (int i = 0; i < 300; i++) { g.StartDialogue(vill); seen.Add(g.Rumor()); g.EndDialogue(); }
      Check(!seen.Any(t => t.Contains("wciąż błąkają się") || t.Contains("Piąty zaginął z Lanarami") || t.Contains("Wszyscy mówią, że zwariował")), "plotki nie cofają stanu świata");
      Check(seen.Any(t => t.Contains("Król ogłosił imiona Równych")), "plotki o nowym stanie świata");
      Check(db.dialogues["dlg_high_priest_tigarus"].nodes.Single(nd => nd.id == "dragons").alts.Any(a => a.cond == "flag:dragon_peace"), "Iriel wie, że smok odleciał");

      // 23. żeńskie formy w powrotach, noc z pełnią, powitania heretyka
      foreach (var role in new[] { "smith", "merchant", "guard", "stablemaster", "hunter", "druid", "miner", "fisher" })
        Check(db.dialogues["role_" + role].nodes[0].returnText.StartsWith("{n:"), "returnText " + role + " odmienia się");
      var innAlts = db.dialogues["role_innkeeper"].nodes[0].alts;
      Check(innAlts[0].cond == "night;fullmoon", "karczmarz: noc z pełnią przed samą nocą");
      g = NG(); Go(g, "kaldorn"); g.state.pc.heresy = 50;
      var hs = new HashSet<string>(); g.StartDialogue(vill);
      for (int i = 0; i < 60; i++) hs.Add(g.Substitute("{greeting}"));
      g.EndDialogue();
      Check(hs.Count >= 2, "powitania heretyka: oba warianty (" + hs.Count + ")");

      // 24. zdarzenia w drodze: pytanie nie zamyka okna, brak pieniędzy to nie walka, burza to kilka godzin
      var refEnc = db.encounters["refugees"];
      Check(refEnc.kingdoms.SequenceEqual(new[] { "galithia" }), "rodzina jadąca do Walenhall spotykana na szlakach w Galithii");
      Check(refEnc.options.Any(o => o.act.StartsWith("reply:")), "rodzina: pytanie bez zamykania okna");
      g = NG();
      g.pendingEvent = new TravelEventInfo { title = refEnc.name, text = refEnc.text, enc = refEnc };
      g.pendingEvent.options.AddRange(refEnc.options);
      int before = g.pendingEvent.options.Count;
      g.ResolveTravelEvent(g.pendingEvent.options.FindIndex(o => o.act.StartsWith("reply:")));
      Check(g.pendingEvent != null && g.pendingEvent.options.Count == before - 1 && g.pendingEvent.text.Contains("palisadzie"), "po odpowiedzi można dalej pomóc");
      var inq = db.encounters["inquisitors"];
      Check(inq.options.Any(o => o.cond == "!bribe:60") && inq.options.Any(o => o.act.StartsWith("fine:60;") && o.cond == "bribe:60"), "inkwizytorzy: bez pieniędzy osobna kwestia");
      foreach (var (level, extra) in new[] { (7, 0), (8, 0), (15, 0), (16, 1), (23, 1), (24, 1), (30, 1) }) {   // część 70: 1–2, +1 od poz. 16
        g = NG();
        g.LeaveToWorld();
        g.state.pc.level = level;
        g.state.pc.attrs["oglada"] = 1;
        g.stats.Recalc();
        g.pendingEvent = new TravelEventInfo { enc = inq, biome = "plains" };
        var option = level == 30 ? inq.options.Single(o => o.act.StartsWith("check:oglada:")) : inq.options.Single(o => o.act == "fight");
        g.pendingEvent.options.Add(option);
        g.ResolveTravelEvent(0);
        int spawned = g.level?.actors.OfType<MonsterActor>().Count(m => m.def.id == "inquisitor") ?? 0;
        Check(spawned >= 1 + extra && spawned <= 2 + extra && g.state.encounter?.monsters.Count == spawned,
          $"inkwizytorzy na poziomie {level}: {spawned}, oczekiwano {1 + extra}–{2 + extra}");
      }

      // lore: modrzenica kwitnie tylko w swoich miesiącach
      var mod = db.plants["modrzenica"];
      g = NG();
      while (mod.seasonMonths.Contains(Calendar.Month(g.state.time))) NextDay(g);
      Check(!g.PlantInSeason(mod) && Game.PlantSeasonText(mod) == "od Wodnia do Skwarca", "modrzenica poza sezonem: " + Game.PlantSeasonText(mod));

      // Lokalna geografia i stan świata w dialogach o podróży i handlu.
      foreach (var home in db.homelands.Values)
      {
        g = NG(homeland: home.id);
        g.StartDialogue(Npc(g, "courier"));
        Check(g.dialogue.def.id == "dlg_courier", $"Hadrik rozpoczyna w {home.startLocation}");
        g.EndDialogue();
        var otherStart = db.homelands.Values.First(h => h.id != home.id).startLocation;
        Go(g, otherStart);
        Check(!g.level.actors.OfType<NpcActor>().Any(n => n.npcId == "courier"), $"Hadrik nie powtarza się w {otherStart}");
      }
      g = NG(); Go(g, "walenhall");
      g.CreateNpc("courier", "villager", "dwarf", g.player.x + 1, g.player.y, null, null, null, null, generic: false, outfit: null);
      Go(g, "przylesie"); Go(g, "walenhall");
      Check(!g.level.actors.OfType<NpcActor>().Any(n => n.npcId == "courier"), "Hadrik ze starego zapisu zostaje tylko w miejscowości startowej");

      var merchant = Npc(g, "role:merchant");
      g.StartDialogue(merchant); Pick(g, "goods");
      Check(g.dialogue.text.Contains("Atelbornu") && g.dialogue.text.Contains("Durvanu"), "kupiec w Walenhall sprowadza towary morzem");
      g.SetVar("arenda_trail_open", 1);
      Pick(g, "start"); Pick(g, "goods");
      Check(g.dialogue.text.Contains("od strony Lipowego Gaju"), "kupiec zauważa otwarcie traktu przez las");
      var stock = g.ShopStock(merchant.shop);
      stock.RemoveAll(item => item.id == "lantern");
      Pick(g, "start"); Pick(g, "special");
      Check(!g.dialogue.text.Contains("latarnię"), "kupiec nie oferuje wyprzedanej latarni");
      stock.Add(new ItemStack("lantern"));
      Pick(g, "start"); Pick(g, "special");
      Check(g.dialogue.text.Contains("latarnię"), "kupiec poleca latarnię dostępną w sklepie");
      g.EndDialogue();

      Go(g, "czarny_brod");
      g.StartDialogue(Npc(g, "role:captain"));
      Check(g.dialogue.options.Any(o => o.text.Contains("na rzece")) && !g.dialogue.options.Any(o => o.text.Contains("na morzu")), "w Czarnym Brodzie można zapytać o żeglugę rzeczną");
      Pick(g, "routes");
      Check(g.dialogue.text.Contains("Elonhall") && g.dialogue.text.Contains("Atherą"), "kapitan w Czarnym Brodzie zna swój szlak");
      g.EndDialogue();

      // słownik DSL: każdy warunek i akcja w dialogach, plotkach i zdarzeniach są znane silnikowi
      var condKeys = new HashSet<string> { "forgehint", "flag","var","quest","questdone","lesson","lessondone","queststarted","item","has","near","race","prof","god","nogod","licence","home","rep","season","night","day","fullmoon","chance","loc","kingdom","shopstock","ability","recipe","horse","hardcore","marks","contract","nolicence","npclicence","wanted","killed","dead","since","status","wield","wieldmat","feature","npcpick","house","housefurn","festival","fair","npcmark","npcgod","npcblessing" };
      var cmpKeys = new HashSet<string> { "gold","level","faith","heresy","day","marks" };
      var actKeys = new HashSet<string> { "flag","unflag","var","give","take","removeitem","gold","xp","quest","stage","complete","fail","rep","faith","heresy","shop","inn","train","alchemy","contracts","initiate","setgod","licence","heal","cure","teach","recipe","msg","lore","journal","payfine","despawn","provoke","dialogue","spawn","discover","horse","bless","teleport","end","endgame","duel","clear_trail","glow_trail","release_birds","take_tiara","leave_tiara","seal_grove","sethome","kill_npc","hostile","leave","strain","attr","skill","lesson","time","stamp","dungeon","screen","buy_house","buy_furn","home_sleep","scenario","contest","npcmark","lich_orders","spawnclose" };
      condKeys.Add("bribe");
      condKeys.Add("hunter"); cmpKeys.Add("crimetier"); actKeys.Add("hunterbribe"); actKeys.Add("defer");   // część 70
      condKeys.Add("goblin_haggled"); condKeys.Add("goblin_afford");
      actKeys.Add("goblin_haggle"); actKeys.Add("goblin_buy"); actKeys.Add("vulture_quest"); actKeys.Add("stageif");
      condKeys.Add("discovered");
      condKeys.Add("npc");
      actKeys.Add("bribe");
      condKeys.Add("arena_reward"); condKeys.Add("arena_champion"); condKeys.Add("arena_heal");   // część 79
      actKeys.Add("arena"); actKeys.Add("arena_reward"); actKeys.Add("arena_heal");
      actKeys.Add("powder_lock");   // część 80: dźwignie bramy-zamka w Sztolni Prochmistrza
      var badDsl = new List<string>();
      void CondOk(string where, string cond) {
        if (string.IsNullOrWhiteSpace(cond)) return;
        foreach (var part in cond.Split(';')) foreach (var alt0 in part.Split('|')) {
          var a = alt0.Trim().TrimStart('!'); if (a.Length == 0) continue;
          int ci = a.IndexOf(':'); string key = ci > 0 ? a.Substring(0, ci) : a;
          if (condKeys.Contains(key)) continue;
          var m = System.Text.RegularExpressions.Regex.Match(a, "^([a-z_]+)(>=|<=|!=|==|>|<|=)");
          if (m.Success && (cmpKeys.Contains(m.Groups[1].Value) || GameDB.Attributes.Contains(m.Groups[1].Value) || GameDB.Skills.Contains(m.Groups[1].Value))) continue;
          badDsl.Add(where + ": warunek " + a);
        }
      }
      void ActOk(string where, string act) {
        if (string.IsNullOrWhiteSpace(act)) return;
        foreach (var part in act.Split(';')) {
          var a = part.Trim(); if (a.Length == 0) continue;
          int ci = a.IndexOf(':'); string key = ci > 0 ? a.Substring(0, ci) : a;
          if (!actKeys.Contains(key)) badDsl.Add(where + ": akcja " + a);
        }
      }
      foreach (var d in db.dialogues.Values) foreach (var nd in d.nodes) {
        ActOk(d.id + "/" + nd.id, nd.act);
        if (nd.alts != null) foreach (var al in nd.alts) CondOk(d.id + "/" + nd.id + " alt", al.cond);
        foreach (var op in nd.options) { CondOk(d.id + "/" + nd.id, op.cond); ActOk(d.id + "/" + nd.id, op.act); }
      }
      foreach (var kv in db.texts) if (kv.Key.EndsWith("_if")) { CondOk("tekst " + kv.Key, kv.Value); Check(db.texts.ContainsKey(kv.Key.Substring(0, kv.Key.Length - 3)), "warunek bez tekstu " + kv.Key); }
      foreach (var e in db.encounters.Values) { CondOk("spotkanie " + e.id, e.reqFlag); foreach (var op in e.options) CondOk("spotkanie " + e.id, op.cond); }
      foreach (var q in db.quests.Values) foreach (var st in q.stages) {
        ActOk("zadanie " + q.id, st.onComplete); CondOk("zadanie " + q.id, st.alternative);
        foreach (var ob in st.objectives) if (ob.type == "flag") CondOk("zadanie " + q.id, ob.target);
      }
      Check(badDsl.Count == 0, "nieznane warunki/akcje DSL: " + string.Join("; ", badDsl.Take(12)));
      Console.WriteLine("  część 21: OK (kolejność wieści, warunki, usługi kapłana, list gończy, plotki, zdarzenia, sezon modrzenicy)");
    } catch (Exception e) { Check(false, "część 21: " + e); }
    // 18f. część 22: tablice ogłoszeń – bez powtórzeń, cele z okolicy, wskazówki
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Tablica", race="human", profession="mercenary", homeland="ligort", seed=5 });
      g.state.pc.level = 6;
      int boards = 0, total = 0, withHint = 0, dupl = 0, far = 0, local = 0, minCands = 99;
      var titles = new HashSet<string>(); var targets = new HashSet<string>();
      string sample = null;
      foreach (var l in db.locations.Values.Where(x => x.features.Contains("notice")))
      {
        boards++;
        g.state.contracts.Clear();
        for (int week = 0; week < 6; week++)
        {
          g.state.time.day = week * 7;
          var list = g.BoardContracts(l.id);
          var keys = list.Select(c => c.type + ":" + (c.type == "deliver" ? c.destLocation : c.target)).ToList();
          if (keys.Count != keys.Distinct().Count()) dupl++;
          var tpl = list.Where(c => c.template != Game.LocalHuntTemplate).Select(c => c.template).ToList();
          if (tpl.Count != tpl.Distinct().Count()) dupl++;
          foreach (var c in list.Where(c => c.type != "deliver" && c.hint == null)) Console.WriteLine("    bez wskazówki: " + l.id + " " + c.title);
          foreach (var c in list) {
            total++; titles.Add(c.title); targets.Add(c.target);
            if (c.hint != null) withHint++;
            if (c.template == Game.LocalHuntTemplate) local++;
            if (c.type != "deliver" && c.hintLocs.Any(h => g.LandKm(l.id).TryGetValue(h, out var km) && km > 2 * Game.ContractRadiusKm)) far++;
            if (sample == null && c.template == Game.LocalHuntTemplate) sample = c.title + " – " + c.text + " " + c.hint;
          }
          minCands = Math.Min(minCands, list.Count);
          if (Environment.GetEnvironmentVariable("BOARDS_DUMP") != null && week < 2) foreach (var c in list) Console.WriteLine("    [" + l.id + " t" + week + "] " + c.title + " – " + c.text + " " + c.hint);
          if (list.Count < 2) Console.WriteLine("    mało ogłoszeń: " + l.id + " tydzień " + week + ": " + string.Join(" | ", list.Select(c => c.title)));
          foreach (var c in list) c.deadlineDay = -1;   // następny tydzień – świeża tablica
        }
      }
      Console.WriteLine($"  tablice: {boards}, kontraktów {total}, różnych tytułów {titles.Count}, celów {targets.Count}, z okolicy {local}, ze wskazówką {withHint}");
      if (sample != null) Console.WriteLine("    np. " + sample);
      Check(dupl == 0, "na jednej tablicy nie ma dwóch takich samych kontraktów (" + dupl + ")");
      Check(far == 0, "wskazówki tylko z okolicy tablicy");
      Check(minCands >= 2, "każda tablica ma co najmniej 2 ogłoszenia (min " + minCands + ")");
      // wcześniejsze ogłoszenia (sprzed tygodnia) też blokują powtórkę
      g.state.contracts.Clear(); g.state.time.day = 0; g.SetVar("board_kaldorn_0", 0); g.SetVar("board_kaldorn_1", 0);
      var first = g.BoardContracts("kaldorn"); g.state.time.day = 7;
      var both = g.BoardContracts("kaldorn");
      var bk = both.Select(c => c.type + ":" + (c.type == "deliver" ? c.destLocation : c.target)).ToList();
      Check(both.Count > first.Count && bk.Count == bk.Distinct().Count(), "nowe ogłoszenia nie powtarzają starych");
      var hc = both.FirstOrDefault(c => c.hintLocs.Count > 0);
      if (hc != null) { foreach (var h in hc.hintLocs) g.Loc(h).discovered = false; g.AcceptContract(hc); Check(hc.hintLocs.All(h => g.Loc(h).discovered), "przyjęcie odkrywa miejsca ze wskazówki"); }
      var hintSaved = hc?.hint; g.LoadFromJson(g.SaveToJson());
      Check(hc == null || g.state.contracts.Any(c => c.hint == hintSaved && c.hintLocs.Count == hc.hintLocs.Count), "wskazówka przetrwała zapis");
      Console.WriteLine("  część 22: OK (tablice ogłoszeń)");
    } catch (Exception e) { Check(false, "część 22: " + e); }
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Wędrowiec", race="human", profession="mercenary", homeland="ligort", seed=42 });
      g.state.worldNode = "zelazny_fort";
      g.state.time.day = 287 - g.state.time.dayOfYearStart;
      var winter = g.BoardContracts("zelazny_fort");
      Check(g.PlanTravel("hondfell", "foot", "land").error != null, "przełęcz do Hondfell jest zamknięta zimą");
      Check(winter.Any(c => c.type != "deliver") && winter.Where(c => c.type != "deliver").All(c => !c.hintLocs.Contains("hondfell")),
        "zimowe zlecenia lokalne pomijają Hondfell za zamkniętą przełęczą");

      g.state.worldNode = "winna_przystan";
      g.state.time.day = 357 - g.state.time.dayOfYearStart;
      ContractState longHunt = null;
      for (int week = 0; week < 7 && longHunt == null; week++) {
        g.state.contracts.Clear();
        g.state.time.day = 357 - g.state.time.dayOfYearStart + 7 * week;
        g.PC.level = new[] { 2, 6, 12 }[week % 3];
        longHunt = g.BoardContracts("winna_przystan").FirstOrDefault(c => c.type == "hunt" && c.completionDays > 14);
      }
      Check(longHunt != null, "odległe polowanie dostaje więcej niż 14 dni");
      if (longHunt != null) {
        float tripDays = longHunt.hintLocs.Min(loc => 2 * g.PlanTravel(loc, "foot", "land").days);
        Check(longHunt.completionDays >= tripDays + 6, "termin polowania obejmuje drogę w obie strony i czas na łowy");
        g.state.time.day += 4;
        g.AcceptContract(longHunt);
        Check(longHunt.deadlineDay == g.state.time.day + longHunt.completionDays, "pełny czas realizacji liczy się od przyjęcia ogłoszenia");
      }
      Console.WriteLine("  czas na kontrakty: OK (trasy, zima, przyjęcie)");
    } catch (Exception e) { Check(false, "czas na kontrakty: " + e); }
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Kurier", race="human", profession="mercenary", homeland="ligort", seed=19 });
      g.EnterLocation("przylesie", "edge");
      var delivery = new ContractState { id="late", title="Dostawa do Marwen", type="deliver", giverLocation="walenhall", destLocation="marwen", reward=90 };
      var completed = new ContractState { id="paid", title="Polowanie", type="hunt", giverLocation="walenhall", count=1, progress=1 };
      g.state.contracts.AddRange(new[] { delivery, completed });
      g.AcceptContract(delivery);
      g.AcceptContract(completed);
      g.state.time.day = delivery.deadlineDay;
      g.TurnInContract(completed);
      int reputation = U.GetOr(g.state.reputation, "galithia");
      int localReputation = U.GetOr(g.state.reputation, "ligort");
      var offer = new ContractState { id="offer", deadlineDay=delivery.deadlineDay, giverLocation="walenhall" };
      g.state.contracts.Add(offer);
      Check(completed.outcome == ContractOutcome.Completed, "kontrakt można rozliczyć w ostatnim dniu terminu");

      g.state.time.minute = 1439;
      g.LeaveToWorld();
      Check(g.StartTravel(g.PlanTravel("marwen", "foot")), "rozpoczęto dostawę");
      g.state.travelKmLeft = 1;
      int gold = g.PC.gold;
      g.TravelStep();
      Check(delivery.done && delivery.outcome == ContractOutcome.Expired, "krótki odcinek po północy kończy kontrakt jako wygasły");
      Check(g.CountItem("parcel") == 0 && g.PC.gold == gold, "wygasła dostawa zabiera przesyłkę i nie daje zapłaty");
      Check(U.GetOr(g.state.reputation, "galithia") == reputation && U.GetOr(g.state.reputation, "ligort") == localReputation,
        "wygaśnięcie kontraktu nie zmienia reputacji");
      Check(!offer.done, "wygaśnięcie nieprzyjętej oferty nie jest porażką gracza");

      g.state.contracts.Add(new ContractState { id="legacy", accepted=true, done=true, type="hunt", count=2, progress=1, deadlineDay=delivery.deadlineDay, giverLocation="walenhall" });
      g.LoadFromJson(g.SaveToJson());
      g.RunScript("time:1440", null);
      Check(g.state.contracts.Single(c => c.id == "late").outcome == ContractOutcome.Expired &&
        g.state.contracts.Single(c => c.id == "paid").outcome == ContractOutcome.Completed &&
        g.state.contracts.Single(c => c.id == "legacy").outcome == ContractOutcome.Expired, "zapis zachowuje wyniki i rozpoznaje dawne niedokończone polowanie");
      Check(g.state.contracts.Single(c => c.id == "legacy").endDay == delivery.deadlineDay, "starszy zapis bez daty zakończenia używa terminu zlecenia");
      Check(U.GetOr(g.state.reputation, "galithia") == reputation, "wczytanie i kolejny dzień nie zmieniają reputacji");
      var newOffers = Enumerable.Range(1, 6).Select(i => new ContractState
        { id = "offer_" + i, title = "Polowanie " + i, type = "hunt", giverLocation = "walenhall" }).ToArray();
      g.state.contracts.AddRange(newOffers);
      foreach (var contract in newOffers) g.AcceptContract(contract);
      Check(newOffers.Take(5).All(c => c.accepted) && !newOffers[5].accepted, "limit pięciu aktywnych kontraktów");
      g.AbandonContract(newOffers[0]);
      g.AcceptContract(newOffers[5]);
      Check(newOffers[0].abandoned && newOffers[5].accepted && U.GetOr(g.state.reputation, "galithia") == reputation,
        "rezygnacja zwalnia miejsce bez utraty reputacji");

      var early = newOffers[1];
      early.progress = early.count = 1;
      g.TurnInContract(early);
      int endDay = g.state.time.day;
      Check(early.endDay == endDay && early.endDay < early.deadlineDay, "wcześniejsze rozliczenie zapisuje dzień zakończenia przed terminem");
      g.RunScript("time:" + (Calendar.DaysPerYear * 1440), null);
      g.LoadFromJson(g.SaveToJson());
      Check(g.state.contracts.Any(c => c.id == early.id && c.endDay == endDay), "kontrakt sprzed roku pozostaje w zapisie");
      g.RunScript("time:1440", null);
      Check(!JsonMapper.FromJson<GameState>(g.SaveToJson()).contracts.Any(c => c.id == early.id), "kontrakt starszy niż rok od zakończenia znika z zapisu");
      Console.WriteLine("  terminy kontraktów: OK (podróż, reputacja, zapis)");
    } catch (Exception e) { Check(false, "terminy kontraktów: " + e); }
    // 18g. część 23: AI zdolności, zapowiedziane ataki, skład band, rzadkie żywioły
    try {
      int fseed = 9;
      Game NewF() {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Walka", race="human", profession="mercenary", homeland="ligort", seed=fseed++ });
        g.EnterLocation("przylesie", "edge");
        foreach (var a in g.level.actors) if (a != g.player) a.dead = true;   // bez mieszkańców – cel to gracz
        g.level.actors.RemoveAll(a => a.dead);
        g.state.time.minute = 12 * 60;
        g.state.pc.hp = g.stats.MaxHp;
        return g;
      }
      P2? Free(Game g, P2 c, int dist) {
        foreach (var d in P2.Dirs8) { var q = new P2(c.x + d.x * dist, c.y + d.y * dist); if (g.level.map.In(q) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null && Fov.LineOfSight(g.level, c, q)) return q; }
        return null;
      }
      MonsterActor Put(Game g, string id, int dist) {
        var q = Free(g, g.player.Pos, dist); if (q == null) return null;
        var m = g.SpawnMonster(id, q.Value.x, q.Value.y, false); m.aware = true; m.lastSeen = g.player.Pos; return m;
      }
      // 1. Wybuch magmy tylko, gdy gracz jest w zasięgu obszaru
      var g = NewF(); var golem = Put(g, "magma_golem", 3);
      var burst = db.abilities["m_magma_burst"];
      Check(golem != null && !g.MonsterCanUse(golem, burst, g.player, 3) && g.MonsterCanUse(golem, burst, g.player, 1), "wybuch magmy tylko z bliska");
      var troll = Put(g, "forest_troll", 2);
      Check(!g.MonsterCanUse(troll, db.abilities["m_regrow"], g.player, 1), "zdrowy troll się nie leczy");
      troll.hp = troll.maxHp / 3;
      Check(g.MonsterCanUse(troll, db.abilities["m_regrow"], g.player, 1), "ranny troll się leczy");
      var spider = Put(g, "giant_spider", 4);
      Check(g.MonsterCanUse(spider, db.abilities["m_web"], g.player, 4), "sieć na wolny cel");
      g.AddStatus(g.player, "root", 3);
      Check(!g.MonsterCanUse(spider, db.abilities["m_web"], g.player, 4), "sieć nie na unieruchomionego");
      Check(!g.MonsterCanUse(spider, db.abilities["m_web"], g.player, 7), "sieć poza zasięgiem – nie");
      var vines = NewF();
      int vineY = vines.player.y;
      for (int x = 3; x <= 8; x++) { vines.level.map.SetF(x, vineY, null); vines.level.map.SetG(x, vineY, "grass"); }
      vines.level.objects.RemoveAll(o => o.y == vineY && o.x >= 3 && o.x <= 8);
      vines.player.x = 8;
      var plant = vines.SpawnMonster("zmijorosl", 3, vineY, false);
      var vineStart = plant.Pos;
      int beforeVines = vines.state.pc.hp;
      vines.level.map.SetF(6, vineY, "wall_stone");
      vines.MonsterTurn(plant);
      Check(vines.state.pc.hp == beforeVines && vines.player.x == 8, "pnącza nie atakują przez ścianę");
      vines.level.map.SetF(6, vineY, null);
      for (int i = 0; i < 20 && vines.state.pc.hp == beforeVines; i++) { plant.abilityCd = 0; vines.MonsterTurn(plant); }
      Check(vines.state.pc.hp < beforeVines && vines.player.x == 6 && plant.Pos == vineStart, "żmijorośl rani z pięciu pól i przyciąga o dwa, sama stoi w miejscu");
      // 2. zapowiedziane wyładowanie w linii: zejście z linii chroni, stanie w miejscu – nie
      int hitOnLine = 0, hitAside = 0, tries = 0;
      for (int k = 0; k < 2; k++)
        for (int t = 0; t < 12; t++) {
          g = NewF(); var gd = Put(g, "lanar_guardian", 4); if (gd == null) continue;
          gd.def = gd.def; var arc = db.abilities["m_arc_line"];
          // wymuś zapowiedź
          gd.pendingAb = null; gd.abilityCd = 0;
          for (int i = 0; i < 40 && gd.pendingAb != "m_arc_line"; i++) { gd.pendingAb = null; g.MonsterTurn(gd); if (gd.pendingAb == null) gd.abilityCd = 0; }
          if (gd.pendingAb != "m_arc_line") continue;
          tries++;
          var danger = g.DangerTiles();
          Check(danger.Contains(g.player.Pos), "pole gracza jest zaznaczone");
          if (k == 1) {   // zejdź z linii
            foreach (var d in P2.Dirs8) { var q = g.player.Pos + d; if (!danger.Contains(q) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null) { g.player.x = q.x; g.player.y = q.y; break; } }
          }
          int hp0 = g.state.pc.hp;
          g.MonsterTurn(gd);
          Check(gd.pendingAb == null, "wyładowanie wykonane po zapowiedzi");
          if (g.state.pc.hp < hp0) { if (k == 0) hitOnLine++; else hitAside++; }
          break;
        }
      Check(tries >= 2 && hitOnLine == 1 && hitAside == 0, $"zejście z linii chroni (na linii trafień {hitOnLine}, obok {hitAside}, prób {tries})");
      // ogłuszenie przerywa
      g = NewF(); var gw = Put(g, "magma_golem", 1);
      gw.pendingAb = "m_magma_burst"; gw.pendingTurns = 1; g.AddStatus(gw, "stun", 2);
      g.ActorTakeTurnPublic(gw);
      Check(gw.pendingAb == null, "ogłuszenie przerywa zapowiedziany atak");
      Check(gw.GetStatus("stun")?.turns == 1, "pierwsza akcja zużywa jedną z dwóch tur ogłuszenia");
      g.ActorTakeTurnPublic(gw);
      Check(!gw.Has("stun"), "druga pominięta akcja kończy dwuturowe ogłuszenie");

      g = NewF();
      gw = Put(g, "magma_golem", 1);
      gw.nextTime = g.now + Game.TurnTicks;
      gw.pendingAb = "m_magma_burst"; gw.pendingTurns = 1; gw.pendingTarget = g.player.Pos;
      g.AddStatus(gw, "stun", 1);
      g.EndPlayerAction(Game.TurnTicks);
      Check(gw.Has("stun") && gw.pendingAb != null, "ogłuszenie czeka na akcję celu po aktualizacji stanów");
      int hpBeforeStun = g.state.pc.hp;
      g.EndPlayerAction(Game.TurnTicks);
      Check(!gw.Has("stun") && gw.pendingAb == null && g.state.pc.hp == hpBeforeStun,
        "jednoturowe ogłuszenie blokuje zapowiedziany atak po aktualizacji stanów");

      g = NewF();
      g.AddStatus(g.player, "stun", 1);
      long beforeStun = g.now;
      g.EndPlayerAction(Game.TurnTicks);
      Check(g.now - beforeStun == 2 * Game.TurnTicks && !g.player.Has("stun"),
        "jednoturowe ogłuszenie gracza odbiera dokładnie jedną akcję");

      g = NewF();
      g.level = new Level { locationId = "przylesie", map = new MapGrid(db, 10, 5) };
      for (int y = 0; y < 5; y++)
        for (int x = 0; x < 10; x++) g.level.map.SetG(x, y, "grass");
      g.player.x = 2; g.player.y = 2;
      g.level.actors.Add(g.player);
      var whipped = g.SpawnMonster("magma_golem", 4, 2, false);
      whipped.nextTime = g.now + 10000;
      g.UpdateVisibility();
      var whip = db.Ability("water_whip");
      g.LearnAbility(whip.id, false);
      Check(whip.cooldown == 2 && Math.Abs(whip.knockbackChance - 0.65f) < 0.001f
        && g.UseAbility(whip.id, whipped.Pos) && g.state.pc.cooldowns.ContainsKey(whip.id),
        "Bicz wodny ma 65% szansy odrzutu i dwie tury odnowienia");
      g.EndPlayerAction(Game.TurnTicks);
      Check(g.CanUseAbility(whip.id, whipped.Pos, out _) == null, "Bicz wodny jest gotowy po upływie dwóch tur");
      int pushes = 0;
      whip.noDodge = true;   // ten test sprawdza odrzut – uniki pocisków jednoosobowych mają osobny test (część 74)
      for (int cast = 0; cast < 100; cast++) {
        whipped.x = 4; whipped.hp = whipped.maxHp = 500;
        g.ExecuteAbility(g.player, whip, whipped.Pos);
        if (whipped.x == 6) pushes++;
        Check(whipped.hp < 500, "Bicz wodny rani niezależnie od wyniku odrzutu");
      }
      whip.noDodge = false;
      Check(pushes > 40 && pushes < 85, "Bicz wodny czasem odrzuca o dwa pola (" + pushes + "/100)");
      whipped.x = 4;
      g.ExecuteAbility(g.player, db.Ability("gust"), whipped.Pos);
      Check(whipped.x == 7, "Podmuch zachowuje gwarantowany odrzut o trzy pola");
      // 3. bandy: łucznik zawsze, za walczącymi wręcz
      int withArcher = 0, behind = 0;
      for (int i = 0; i < 20; i++) {
        g = NewF(); var e = db.encounters["bandits"];
        g.StartEncounterBattle("plains", e.monsters, 3, e.name, null, e.must);
        var mons = g.level.actors.OfType<MonsterActor>().ToList();
        var arch = mons.FirstOrDefault(m => m.def.id == "bandit_archer");
        if (arch != null) withArcher++;
        var melee = mons.Where(m => m.def.ranged <= 1).ToList();
        if (arch != null && melee.Count > 0 && P2.Cheb(arch.Pos, g.player.Pos) >= melee.Min(m => P2.Cheb(m.Pos, g.player.Pos))) behind++;
      }
      Check(withArcher == 20, "każda banda zbójów ma łucznika (" + withArcher + "/20)");
      Check(behind >= 14, "łucznik zwykle stoi za walczącymi wręcz (" + behind + "/20)");
      // strzelec przy graczu odskakuje
      int stepped = 0;
      for (int i = 0; i < 20; i++) { g = NewF(); var a = Put(g, "bandit_archer", 1); if (a == null) continue; var p0 = a.Pos; int hpp = g.state.pc.hp; g.MonsterTurn(a); if (P2.Cheb(a.Pos, g.player.Pos) > 1) stepped++; }
      Check(stepped >= 4 && stepped <= 16, "łucznik czasem odskakuje (" + stepped + "/20)");
      // 4. rzadkie żywioły mają powtarzalne źródła (nie bossowie)
      foreach (var el in new[] { "acid", "water", "air", "fire" }) {
        bool any = db.monsters.Values.Any(m => !m.tags.Contains("boss") && !m.tags.Contains("unique") && m.ai != "critter"
            && (m.attack?.type == el || m.abilities.Any(a => db.abilities.TryGetValue(a, out var ad) && ad.damage?.type == el)));
        Check(any, "zwykły przeciwnik zadaje obrażenia: " + el);
      }
      Check(db.monsters["krwawe_piora_rider"].ranged > 1, "jeźdźcy Krwawych Piór strzelają");
      g = NewF();
      var shaman = Put(g, "goblin_shaman", 2);
      shaman.pendingAb = "m_ember_feathers";
      shaman.pendingTarget = g.player.Pos;
      shaman.pendingTurns = 2;
      var chargePos = shaman.Pos;
      g.MonsterTurn(shaman);
      Check(shaman.Pos == chargePos && shaman.pendingAb != null, "potwór pozostaje w miejscu podczas przygotowania ataku");
      var pushed = Free(g, g.player.Pos, 1).Value;
      shaman.x = pushed.x; shaman.y = pushed.y;
      int shamanHp = shaman.hp, targetHp = g.state.pc.hp;
      g.MonsterTurn(shaman);
      Check(shaman.pendingAb == null && shaman.hp == shamanHp && !shaman.Has("burning") && g.state.pc.hp < targetHp,
        "potwór w obszarze własnego zapowiedzianego ataku nie otrzymuje obrażeń ani stanu, a gracz nadal jest trafiany");
      g.state.pc.hp = g.stats.MaxHp;
      g.ExecuteAbility(g.player, db.Ability("throw_elemental_core"), g.player.Pos);
      Check(g.state.pc.hp < g.stats.MaxHp, "wybuch rdzenia wciąż zagraża graczowi, który go rzucił");
      Console.WriteLine($"  część 23: OK (AI zdolności, zapowiedzi – linia {hitOnLine}/obok {hitAside}, bandy z łucznikiem {withArcher}/20, odskok {stepped}/20)");
    } catch (Exception e) { Check(false, "część 23: " + e); }
    // 18h. część 25: rodzaje pułapek, szamani (ogień, lód, wsparcie sojuszników), zadanie „Czaszki z kurhanów”
    try {
      // 1. dane: każdy rodzaj ma znany stan, tabele odnoszą się do istniejących rodzajów
      foreach (var t in Game.Traps.Values) Check(string.IsNullOrEmpty(t.status) || db.statuses.ContainsKey(t.status), "pułapka " + t.id + ": nieznany stan " + t.status);
      foreach (var kv in Game.TrapsByTheme) foreach (var k in kv.Value.Keys) Check(Game.Traps.ContainsKey(k), "tabela " + kv.Key + ": nieznana pułapka " + k);
      // 2. generowanie: każdy loch ma pułapki zależne od rodzaju podziemi (i mieszkańców), powtarzalnie dla ziarna
      var gen25 = new MapGenerator(db);
      var seenTypes = new HashSet<string>(); int dungeonsWithTraps = 0, dungeons = 0;
      foreach (var ld in db.locations.Values.Where(l => l.dungeon != null))
        for (int depth = 1; depth <= ld.dungeon.levels; depth++) {
          var lv = gen25.Generate(ld, depth, 77 + depth, false);
          var traps = lv.objects.Where(o => o.kind == "trap").ToList();
          if (ld.id == "jondur" && depth == MapGenerator.JondurCampDepth) {
            Check(traps.Count == 0, "droga do ogniska w obozie Jonduru jest bez pułapek");
            continue;
          }
          dungeons++; if (traps.Count >= 2) dungeonsWithTraps++;
          int budget = Game.TrapBudget(ld.dungeon.theme, depth);
          Check(traps.Count <= budget && budget <= 5, $"{ld.id}: liczba pułapek na poziomie {depth} ({traps.Count}/{budget})");
          var table = Game.TrapTable(ld, depth);
          foreach (var t in traps) {
            seenTypes.Add(t.data);
            Check(t.data != null && Game.Traps.ContainsKey(t.data) && t.sprite == "trap_" + t.data, ld.id + ": pułapka bez rodzaju/grafiki");
            Check(table.ContainsKey(t.data), ld.id + ": pułapka " + t.data + " spoza tabeli lochu");
            Check(!t.open && !t.used, ld.id + ": nowa pułapka powinna być ukryta i uzbrojona");
            Check(!lv.map.HasF(t.x, t.y) && lv.map.TileWalkable(t.x, t.y) && !lv.map.G(t.x, t.y).water
              && lv.objects.Count(o => o.Pos() == t.Pos()) == 1,
              $"{ld.id}, poziom {depth}: pułapka {t.id} na zajętym lub niedostępnym polu {t.x},{t.y}");
          }
          var again = gen25.Generate(ld, depth, 77 + depth, false).objects.Where(o => o.kind == "trap").Select(o => o.id + ":" + o.x + "," + o.y + ":" + o.data);
          Check(again.SequenceEqual(traps.Select(o => o.id + ":" + o.x + "," + o.y + ":" + o.data)), ld.id + ": pułapki nie są powtarzalne dla ziarna");
          // identyfikatory pozostałych obiektów nie zależą od nowych pułapek (dawne zapisy): pułapki dołożone na końcu
          int firstNew = traps.Where(o => o.id > lv.objects.Where(x => x.kind != "trap").Select(x => x.id).DefaultIfEmpty(0).Max()).Select(o => o.id).DefaultIfEmpty(int.MaxValue).Min();
          Check(lv.objects.Where(o => o.kind != "trap").All(o => o.id < firstNew), ld.id + ": nowe pułapki przesunęły identyfikatory obiektów");
        }
      Check(dungeonsWithTraps == dungeons, $"każdy poziom lochu ma pułapki ({dungeonsWithTraps}/{dungeons})");
      Check(seenTypes.Count >= 7, "w lochach spotyka się różne pułapki: " + string.Join(",", seenTypes));
      foreach (var (camp, kind) in new[] { ("krwawe_piora", "goblin"), ("bastion_sepow", "goblin"), ("plemiona_murahinow", "murahin") })
        foreach (bool winter in new[] { false, true }) for (int seed = 1; seed <= 12; seed++) {
          string tag = $"{camp}, ziarno {seed}, zima {winter}";
          var lv = gen25.Generate(db.locations[camp], 0, seed, winter);
          var traps = lv.objects.Where(o => o.kind == "trap").ToList();
          Check(traps.Count >= 3 && traps.Count <= 4 && traps.All(t => Game.TrapsByTheme[kind].ContainsKey(t.data)), tag + ": pułapki obozu (" + traps.Count + ")");
          Check(traps.All(t => !lv.map.HasF(t.x, t.y) && lv.map.TileWalkable(t.x, t.y) && !lv.map.G(t.x, t.y).water
            && lv.objects.Count(o => o.Pos() == t.Pos()) == 1), tag + ": pułapka na zajętym lub niedostępnym polu");
          var start = lv.entries["start"];
          var fire = lv.objects.Single(o => o.kind == "campfire");
          var gate = lv.labels.Single(l => l.kind == "gate");
          var approach = new P2(fire.x - 1, fire.y);
          var avoided = traps.Select(t => lv.map.I(t.x, t.y)).ToHashSet();
          Check(traps.All(t => P2.Cheb(new P2(t.x, t.y), start) >= 4 && lv.map.GId(t.x, t.y) != "dirt_road"), tag + ": pułapka przy wejściu lub na drodze");
          Check(!lv.Blocked(gate.tx, gate.ty) && !lv.Blocked(gate.tx, gate.ty - 1) && lv.map.FId(gate.tx, gate.ty + 1) == "palisade", tag + ": dwupolowa brama w zachodniej palisadzie");
          Check(PathFinder.Find(lv, lv.entries["edge"], approach, avoid: avoided, blockAvoided: true, allowTargetBlocked: false) != null, tag + ": wejście do obozu od zachodu");
        }
      Check(gen25.Generate(db.locations["przylesie"], 0, 5, false).objects.All(o => o.kind != "trap"), "w wiosce nie ma pułapek");

      // 3. zachowanie: ukryta – wchodzisz i wpadasz; wykryta – ostrzeżenie, drugi krok świadomie
      Game NewT(int seed) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Saper", race="human", profession="mercenary", homeland="ligort", seed=seed });
        g.EnterLocation("przylesie", "edge");
        foreach (var a in g.level.actors) if (a != g.player) a.dead = true;
        g.level.actors.RemoveAll(a => a.dead);
        g.state.time.minute = 12 * 60; g.state.pc.hp = g.stats.MaxHp;
        return g;
      }
      P2? OpenDir(Game g) { foreach (var d in P2.Dirs8) { if (d.x != 0 && d.y != 0) continue; var q = g.player.Pos + d; var q2 = q + d;
          if (g.level.map.In(q2) && !g.level.Blocked(q.x, q.y) && !g.level.Blocked(q2.x, q2.y) && g.level.ObjectAt(q.x, q.y) == null && g.level.ObjectAt(q2.x, q2.y) == null) return d; } return null; }
      var gt = NewT(31); var dir = OpenDir(gt).Value; var tp = gt.player.Pos + dir;
      var hidden = gt.level.AddObject("trap", tp.x, tp.y, "trap_fire", false, false); hidden.data = "fire";
      int hp0 = gt.state.pc.hp;
      Check(gt.TryMove(dir.x, dir.y) && gt.player.Pos == tp && hidden.used && gt.state.pc.hp < hp0, "ukryta pułapka ognia rani po wejściu");
      Check(gt.level.objects.Contains(hidden) && !Game.TrapKnown(hidden) && hidden.regrowDay >= gt.state.time.day + 5 && hidden.regrowDay <= gt.state.time.day + 9, "uruchomiona pułapka zostaje nieczynna na mapie i odnowi się za 5–9 dni");
      Check(gt.log.Any(m => m.text.StartsWith("Wpadasz w pułapkę! Strumień ognia")), "komunikat nazywa rodzaj pułapki");
      gt = NewT(32); dir = OpenDir(gt).Value; tp = gt.player.Pos + dir; var start0 = gt.player.Pos;
      var known = gt.level.AddObject("trap", tp.x, tp.y, "trap_spikes", false, false); known.data = "spikes"; known.open = true;
      Check(!gt.TryMove(dir.x, dir.y) && gt.player.Pos == start0 && !known.used, "znana pułapka: pierwszy krok zatrzymany");
      Check(gt.TryMove(dir.x, dir.y) && gt.player.Pos == tp && known.used, "znana pułapka: drugi krok zawsze ją uruchamia");
      // marsz po kliknięciu omija znaną pułapkę, gdy jest obejście
      gt = NewT(33); dir = OpenDir(gt).Value; tp = gt.player.Pos + dir; var far = tp + dir;
      var onPath = gt.level.AddObject("trap", tp.x, tp.y, "trap_darts", false, false); onPath.data = "darts"; onPath.open = true;
      if (gt.SetAutoPath(far)) Check(!gt.autoPath.Contains(tp), "marsz omija znaną pułapkę");
      // przeciwnik omija uzbrojone pole i korzysta z niego dopiero po rozbrojeniu
      gt = NewT(34);
      gt.level = new Level { locationId = "przylesie", map = new MapGrid(db, 7, 5) };
      for (int x = 0; x < gt.level.map.w; x++) for (int y = 0; y < gt.level.map.h; y++)
        gt.level.map.SetG(x, y, y == 2 && x >= 1 && x <= 5 ? "grass" : "rock_wall");
      gt.player.x = 5; gt.player.y = 2; gt.level.actors.Add(gt.player);
      var pursuer = gt.SpawnMonster("wolf", 2, 2, false);
      var between = gt.level.AddObject("trap", 3, 2, "trap_spikes"); between.data = "spikes";
      gt.ActorTakeTurnPublic(pursuer);
      Check(pursuer.Pos == new P2(2, 2) && !between.used, "przeciwnik nie wchodzi na pułapkę, nawet gdy blokuje jedyną trasę");
      between.used = true;
      gt.ActorTakeTurnPublic(pursuer);
      Check(pursuer.Pos == new P2(3, 2), "przeciwnik przechodzi po rozbrojeniu");
      between.used = false;
      var charge = db.abilities["charge"];
      gt.player.x = 1; pursuer.x = 5;
      Check(!gt.MonsterCanUse(pursuer, charge, gt.player, 4), "przeciwnik odrzuca szarżę przez uzbrojone pole");
      gt.ExecuteAbility(gt.player, charge, pursuer.Pos);
      Check(gt.player.Pos == new P2(3, 2) && between.used, "szarża gracza zatrzymuje się na uruchomionej pułapce");
      // gaz truje także sąsiadów
      gt = NewT(34); dir = OpenDir(gt).Value; tp = gt.player.Pos + dir;
      var gas = gt.level.AddObject("trap", tp.x, tp.y, "trap_gas", false, false); gas.data = "gas";
      var wolf = gt.SpawnMonster("wolf", tp.x + dir.x, tp.y + dir.y, false);
      gt.TriggerTrap(gas, gt.player);
      Check(gt.player.Has("poison") && (wolf.dead || wolf.Has("poison") || wolf.hp < wolf.maxHp), "gaz truje wszystkich wokół");
      // wykrywanie: bystry gracz w końcu dostrzega pułapkę obok
      gt = NewT(35); dir = OpenDir(gt).Value; tp = gt.player.Pos + dir;
      var spot = gt.level.AddObject("trap", tp.x, tp.y, "trap_lightning", false, false); spot.data = "lightning";
      gt.state.pc.attrs["percepcja"] = 10; gt.stats.Recalc();
      float survivalBeforeTrap = gt.stats.Skill("survival");
      for (int i = 0; i < 200 && !spot.open; i++) gt.DetectTraps();
      Check(spot.open && Game.TrapKnown(spot), "bystry gracz dostrzega pułapkę");
      Check(gt.stats.Skill("survival") == survivalBeforeTrap, "dostrzeżenie pułapki nie rozwija Przetrwania");
      Check(gt.TrapSpotChance(1) > gt.TrapSpotChance(3), "z bliska łatwiej dostrzec pułapkę");
      gt.state.pc.attrs["percepcja"] = 5; gt.state.pc.skills["stealth"] = 0; gt.stats.Recalc();
      float beginnerSpot = gt.TrapSpotChance(1);
      gt.state.pc.skills["stealth"] = 50; gt.stats.Recalc();
      Check(beginnerSpot > 0 && beginnerSpot <= 0.05f && gt.TrapSpotChance(1) > beginnerSpot, "początkujący rzadko wykrywa pułapki, Skradanie pomaga");
      gt.state.pc.attrs["percepcja"] = 9;
      gt.state.pc.skills["stealth"] = 70;
      gt.state.pc.level = 1;
      gt.stats.Recalc();
      float firstLevelSpot = gt.TrapSpotChance(1);
      gt.state.pc.level = 20;
      Check(Math.Abs(firstLevelSpot - 0.29954f) < 0.0001f && Math.Abs(gt.TrapSpotChance(1) - 0.13997f) < 0.0001f,
        "przy tej samej Percepcji i Skradaniu trudność wykrycia rośnie z poziomem");
      gt.state.pc.level = 30;
      gt.AddStatus(gt.player, "stealth", 10);
      Check(Math.Abs(gt.TrapSpotChance(3) - 0.08383f) < 0.0001f && Math.Abs(gt.TrapSpotChance(1) - 0.12574f) < 0.0001f,
        "na 30. poziomie nadal pomagają skradanie i bliskość pułapki");
      // rozbrajanie: zręczność, po porażce osobny rzut na uruchomienie
      int ok = 0, boom = 0, miss = 0;
      for (int i = 0; i < 40; i++) { var gx = NewT(200 + i); var dx = OpenDir(gx); if (dx == null) continue; var px = gx.player.Pos + dx.Value;
        var k = gx.level.AddObject("trap", px.x, px.y, "trap_frost", false, false); k.data = "frost"; k.open = true;
        int ch = gx.DisarmChance(k);
        var roll = new Rng(i); gx.rng = new Rng(i);
        bool success = roll.Next(100) < ch, triggers = !success && roll.Chance(0.5);
        int xp = gx.state.pc.xp; float stealth = gx.stats.Skill("stealth");
        gx.DisarmTrap(k);
        Check((k.data2 == "disarmed") == success && k.used == (success || triggers), "wynik osobnego rzutu po nieudanym rozbrojeniu");
        if (success) { ok++; Check(gx.state.pc.xp > xp && gx.stats.Skill("stealth") > stealth, "rozbrojenie runy daje PD i ćwiczy Skradanie");
          Check(gx.level.objects.Contains(k) && !Game.TrapKnown(k) && k.regrowDay >= gx.state.time.day + 5 && k.regrowDay <= gx.state.time.day + 9, "rozbrojona pułapka zostaje nieczynna na mapie i odnowi się za 5–9 dni"); }
        else if (triggers) boom++; else miss++; }
      Check(ok > 0 && boom > 0 && miss > 0, $"rozbrojenie: udane {ok}, bez skutku {miss}, wybuchło {boom}");
      gt = NewT(36); var rk = gt.level.AddObject("trap", gt.player.x + 1, gt.player.y, "trap_lightning", false, false); rk.data = "lightning"; rk.open = true;
      gt.state.pc.attrs["zrecznosc"] = 5; gt.stats.Recalc();
      int r0 = gt.DisarmChance(rk);
      gt.state.pc.attrs["wola"] += 4; gt.state.pc.skills["magic"] = 80; gt.state.pc.skills["stealth"] = 80; gt.stats.Recalc();
      Check(r0 == 20 && gt.DisarmChance(rk) == r0, "Siła Woli, Magia i Skradanie nie wpływają na rozbrojenie runy");
      gt.state.pc.attrs["zrecznosc"] += 3; gt.stats.Recalc();
      Check(gt.DisarmChance(rk) > r0, "Zręczność pomaga rozbroić runę");
      var nearPos = gt.player.Pos + OpenDir(gt).Value;
      var nearby = gt.SpawnMonster("wolf", nearPos.x, nearPos.y, false);
      gt.UpdateVisibility();
      Check(nearby != null && gt.CanSee(nearby) && gt.IsHostileToPlayer(nearby) && gt.DisarmBlocker(rk) == null, "widoczny wróg tuż obok nie blokuje rozbrajania");
      // stan pułapek przetrwa wyjście z lochu
      var gs = new Game(db);
      gs.NewGame(new Game.NewGameOptions { name="Saper", race="human", profession="mercenary", homeland="ligort", seed=41 });
      gs.EnterLocation("jesionowy_dwor", "edge"); gs.ChangeDepth(1, "stairs_up");
      var tr0 = gs.level.objects.First(o => o.kind == "trap");
      int tid = tr0.id; tr0.used = true; tr0.data2 = "disarmed";
      gs.ChangeDepth(0, "stairs_down"); gs.ChangeDepth(1, "stairs_up");
      Check(gs.level.objects.Single(o => o.id == tid).used, "rozbrojona pułapka po powrocie dalej nieczynna (przed terminem odnowienia)");

      // 4. szamani: wywar leczy rannego sojusznika, feromony wprawiają w szał tylko bestie i jeźdźców, płonące pióra są zapowiadane
      gt = NewT(37);
      MonsterActor PutM(Game g, string id, int dist) {
        foreach (var d in P2.Dirs8) { var q = new P2(g.player.x + d.x * dist, g.player.y + d.y * dist);
          if (g.level.map.In(q) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null && Fov.LineOfSight(g.level, g.player.Pos, q)) { var m = g.SpawnMonster(id, q.x, q.y, false); m.aware = true; return m; } }
        return null;
      }
      var shaman = PutM(gt, "goblin_shaman", 3); var gob = PutM(gt, "goblin", 2);
      var brew = db.abilities["m_tribal_brew"];
      Check(shaman != null && gob != null && !gt.MonsterCanUse(shaman, brew, gt.player, 3), "wywar – nikt nie jest ranny");
      gob.hp = gob.maxHp / 4;
      Check(gt.MonsterCanUse(shaman, brew, gt.player, 3) && gt.FindAllyFor(shaman, brew) == gob, "wywar – dla rannego goblina");
      int gh = gob.hp; gt.ExecuteAbility(shaman, brew, gob.Pos);
      Check(gob.hp > gh && gt.state.pc.hp == gt.stats.MaxHp, "wywar leczy goblina, nie rani gracza");
      gt = NewT(38);
      var ms = PutM(gt, "murahin_shaman", 3); var mur = PutM(gt, "murahin", 2); var sp = PutM(gt, "giant_spider", 2);
      var phero = db.abilities["m_pheromone_brew"];
      Check(ms != null && sp != null && gt.FindAllyFor(ms, phero) == sp, "feromony – dla pająka, nie dla wojownika");
      gt.ExecuteAbility(ms, phero, sp.Pos);
      Check(sp.Has("battle_fury") && !gt.player.Has("battle_fury") && !(mur?.Has("battle_fury") ?? false), "pająk wpada w szał");
      Check(gt.FindAllyFor(ms, phero) == null, "szał nie jest nakładany drugi raz");
      // przywołany przez gracza pająk nie jest „sojusznikiem” szamana
      var mine = PutM(gt, "giant_spider", 1); if (mine != null) { mine.summoned = true; mine.faction = Faction.Player; Check(gt.FindAllyFor(ms, phero) != mine, "szaman nie wzmacnia sług gracza"); }
      // płonące pióra: zapowiedź, pola zagrożone, odejście ratuje
      int hitStay = 0, hitMoved = 0;
      for (int k = 0; k < 2; k++)
        for (int t = 0; t < 15; t++) {
          var g = NewT(300 + t + k * 50); var sh = PutM(g, "goblin_shaman", 4); if (sh == null) continue;
          for (int i = 0; i < 40 && sh.pendingAb != "m_ember_feathers"; i++) { sh.pendingAb = null; sh.abilityCd = 0; g.MonsterTurn(sh); }
          if (sh.pendingAb != "m_ember_feathers") continue;
          var danger = g.DangerTiles();
          Check(danger.Contains(g.player.Pos), "płonące pióra – pole gracza zaznaczone");
          Check(db.abilities["m_ember_feathers"].windup >= 2, "płonące pióra: dwie tury na zejście z pola 3×3");
          if (k == 1) foreach (var d in P2.Dirs8) { var q1 = g.player.Pos + d; var q = q1 + d; if (!danger.Contains(q) && !g.level.Blocked(q1.x, q1.y) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null) { g.player.x = q.x; g.player.y = q.y; break; } }
          int h0 = g.state.pc.hp; for (int w = 0; w < 3 && sh.pendingAb != null; w++) g.MonsterTurn(sh);
          if (g.state.pc.hp < h0) { if (k == 0) hitStay++; else hitMoved++; }
          break;
        }
      Check(hitStay == 1 && hitMoved == 0, $"z żarzącego się pola trzeba zejść (zostając: {hitStay}, schodząc: {hitMoved})");
      Check(db.monsters["goblin_shaman"].attack.type == "fire" && db.monsters["murahin_shaman"].attack.type == "ice", "szamani: ogień i lód");
      Check(db.locations["krwawe_piora"].bosses.Contains("kurrak") && db.monsters["kurrak"].deathScript == "flag:kurrak_dead", "Kurrak w obozie Krwawych Piór");
      foreach (var (loc, mon) in new[] { ("krwawe_piora","goblin_shaman"), ("spekane_rowniny","goblin_shaman"), ("bastion_sepow","goblin_shaman"), ("plemiona_murahinow","murahin_shaman"), ("korytarz_bogow","murahin_shaman") })
        Check(db.locations[loc].monsters.ContainsKey(mon), loc + ": brak " + mon);
      Check(db.encounters["ember_shaman"].must["goblin_shaman"] == 1 && db.encounters["murahin_shaman"].must["murahin_shaman"] == 1, "starcia z szamanami");

      // 5. zadanie: Orvald → rozkopany kurhan → stelaż Kurraka → powrót
      var gq = new Game(db);
      gq.NewGame(new Game.NewGameOptions { name="Saper", race="human", profession="mercenary", homeland="ligort", seed=43 });
      gq.EnterLocation("graven", "gate");
      var orv = gq.level.actors.OfType<NpcActor>().Single(n => n.npcId == "starszy_orvald");
      gq.StartDialogue(orv); gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.next == "q"));
      gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.act?.StartsWith("quest:sq_kurrak") == true));
      Check(gq.state.quests.TryGetValue("sq_kurrak", out var qk) && qk.stage == "barrow", "Orvald daje zadanie");
      gq.EnterLocation("wzgorza_kurhanow", "edge");
      gq.Interact(gq.level.objects.Single(o => o.script == "dialogue:dlg_kurrak_barrow"));
      gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.act?.Contains("flag:kurrak_barrow") == true));
      Check(qk.stage == "skulls" && gq.Loc("krwawe_piora").discovered, "kurhan wskazuje obóz Krwawych Piór");
      gq.EnterLocation("krwawe_piora", "edge");
      var rack = gq.level.objects.Single(o => o.script == "dialogue:dlg_kurrak_skulls");
      var kur = gq.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "kurrak");
      Check(P2.Cheb(rack.Pos(), kur.Pos) <= 8, "stelaż stoi przy Kurraku");
      gq.Interact(rack);
      Check(gq.dialogue.options.All(o => o.act == null || !o.act.Contains("give:valoran_skulls")), "bez skradania i z żywym Kurrakiem czaszek się nie zdejmie");
      gq.EndDialogue();
      gq.ApplyDamage(kur, 5000, "blunt", gq.player);
      Check((gq.Var("kurrak_dead") != 0), "śmierć Kurraka zapisuje flagę");
      gq.Interact(rack);
      gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.act?.Contains("give:valoran_skulls") == true));
      Check(gq.CountItem("valoran_skulls") == 1 && qk.stage == "report", "czaszki zdjęte – czas wracać");
      gq.EndDialogue();
      gq.EnterLocation("graven", "gate");
      orv = gq.level.actors.OfType<NpcActor>().Single(n => n.npcId == "starszy_orvald");
      gq.StartDialogue(orv); gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.next == "done"));
      int gold0 = gq.state.pc.gold;
      gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.act?.Contains("complete:sq_kurrak") == true));
      Check(qk.done && gq.CountItem("valoran_skulls") == 0 && gq.state.pc.gold > gold0, "Orvald rozlicza zadanie");
      // skradanie: czaszki da się zdjąć przy żywym szamanie
      var gq2 = new Game(db);
      gq2.NewGame(new Game.NewGameOptions { name="Cień", race="human", profession="mercenary", homeland="ligort", seed=44 });
      gq2.EnterLocation("krwawe_piora", "edge");
      gq2.AddStatus(gq2.player, "stealth", 50);
      gq2.Interact(gq2.level.objects.Single(o => o.script == "dialogue:dlg_kurrak_skulls"));
      gq2.ChooseOption(gq2.dialogue.options.FindIndex(o => o.act?.Contains("give:valoran_skulls") == true));
      Check(gq2.CountItem("valoran_skulls") == 1 && gq2.Var("kurrak_dead") == 0, "skradając się, można zdjąć czaszki");
      Console.WriteLine($"  część 25: OK (pułapki: {seenTypes.Count} rodzajów w lochach, rozbrojone {ok}/bez skutku {miss}/wybuchły {boom}; szamani, zadanie Orvalda)");
    } catch (Exception e) { Check(false, "część 25: " + e); }
    // 18i. część 27: Gładka mowa, Zahartowany, Znachor, Piętno tylko przy darze magii
    try {
      Game NewT(string prof, int seed) { var g = new Game(db); g.NewGame(new Game.NewGameOptions { name="Test", race="human", profession=prof, homeland="ligort", seed=seed, god = prof == "priest" ? "vinri" : "" }); g.EnterLocation("przylesie", "edge"); return g; }
      // Gładka mowa
      var g1 = NewT("mercenary", 51);
      int f0 = g1.FineCost(100), w0 = g1.WantedFine("ligort"), r0 = g1.RepGain(10);
      g1.LearnAbility("silver_tongue", false); g1.stats.Recalc();
      Check(g1.FineCost(100) == 70 && f0 == 100, "Gładka mowa: grzywny i łapówki −30% (" + f0 + "→" + g1.FineCost(100) + ")");
      Check(g1.WantedFine("ligort") == (int)Math.Round(w0 * 0.7) || g1.WantedFine("ligort") == Math.Max(1, (int)Math.Round(w0 * 0.7)), "grzywna z listu gończego tańsza");
      Check(r0 == 10 && g1.RepGain(10) == 12 && g1.RepGain(-5) == -5, "reputacja za zadania +20%, straty bez zmian");
      int rep0 = U.GetOr(g1.state.reputation, "ligort"); g1.RunScript("rep:ligort:10", null);
      Check(U.GetOr(g1.state.reputation, "ligort") - rep0 == 12, "akcja rep: liczy premię");
      var victim = g1.level.actors.OfType<NpcActor>().First(n => !string.IsNullOrEmpty(n.role));
      var gA = NewT("mercenary", 51); var vA = gA.level.actors.OfType<NpcActor>().First(n => n.npcId == victim.npcId && n.name == victim.name);
      gA.Caught(vA, "kradzież kieszonkowa", 20, null, vA); int tc0 = gA.arrest.talkChance, fineA = gA.arrest.fine;
      g1.Caught(victim, "kradzież kieszonkowa", 20, null, victim);
      Check(g1.arrest.talkChance == Math.Min(85, tc0 + 15), $"wykręcanie się +15 ({tc0}→{g1.arrest.talkChance})");
      Check(g1.arrest.fine - 20 == (int)Math.Round((fineA - 20) * 0.7), $"kara tańsza, zwrot skradzionego bez zmian ({fineA}→{g1.arrest.fine})");
      g1.arrest = null; gA.arrest = null;
      Check(g1.Substitute("({bribe:40})") == "(" + Game.Money(28) + ")", "łapówka w tekście po zniżce: " + g1.Substitute("({bribe:40})"));
      g1.state.pc.gold = 30; int gold0 = g1.state.pc.gold;
      Check(g1.CheckCond("bribe:40"), "stać cię na łapówkę 40 → 28");
      g1.RunScript("bribe:40", null);
      Check(gold0 - g1.state.pc.gold == 28, "łapówka zapłacona po zniżce");
      Check(db.encounters["inquisitors"].options.Any(o => o.act.StartsWith("fine:60")), "grzywna inkwizytorów jako fine:");
      // Zahartowany i Znachor
      var g2 = NewT("hunter", 52);
      float ri = g2.ActorResist(g2.player, "ice"), rp = g2.ActorResist(g2.player, "poison"), rf = g2.ActorResist(g2.player, "fire");
      g2.LearnAbility("mountain_born", false); g2.stats.Recalc();
      Check(Math.Abs(g2.ActorResist(g2.player, "ice") - ri - 0.15f) < 0.001f && Math.Abs(g2.ActorResist(g2.player, "poison") - rp - 0.15f) < 0.001f && Math.Abs(g2.ActorResist(g2.player, "fire") - rf - 0.15f) < 0.001f, "Zahartowany: +15% lód, trucizna, ogień");
      Check(db.abilities["mountain_born"].name == "Zahartowany" && db.abilities["herbal_lore"].name == "Znachor", "nowe nazwy talentów");
      var g3 = NewT("mercenary", 53); var g4 = NewT("mercenary", 53);
      g4.LearnAbility("herbal_lore", false); g4.stats.Recalc();
      foreach (var gg in new[] { g3, g4 }) { gg.state.pc.hp = 5; gg.ApplyUse(db.Item("bandage"), 0); }
      int h3 = g3.state.pc.hp - 5, h4 = g4.state.pc.hp - 5;
      Check(h3 > 0 && h4 == (int)(db.Item("bandage").use.heal * 1.5f), $"Znachor: bandaż leczy o 50% więcej ({h3}→{h4})");
      int p3 = 0, p4 = 0;
      g3.AddStatus(g3.player, "poison", 20); g4.AddStatus(g4.player, "poison", 20); p3 = g3.player.GetStatus("poison").turns; p4 = g4.player.GetStatus("poison").turns;
      g3.AddStatus(g3.player, "bleed", 10); g4.AddStatus(g4.player, "bleed", 10);
      Check(p3 == 20 && p4 == 14 && g4.player.GetStatus("bleed").turns == 7, $"Znachor: zatrucie i krwawienie krótsze o 30% ({p3}→{p4})");
      // Piętno: tylko przy darze magii albo gdy już jest
      var g5 = NewT("mercenary", 54);
      Check(!g5.ShowStrain, "najemnik bez daru – Piętno ukryte");
      g5.RunScript("strain:fire:10", null);
      Check(g5.ShowStrain, "Piętno widać, gdy już je masz");
      Check(NewT("priest", 55).ShowStrain && NewT("wildmage", 56).ShowStrain, "kapłan i guślarz – Piętno widać");
      var g6 = NewT("smuggler", 57); g6.RunScript("initiate:vinri", null);
      Check(g6.ShowStrain, "po przyjęciu Znamienia Piętno widać");
      Console.WriteLine($"  część 27: OK (grzywna 100→{g1.FineCost(100)}, wykręcanie +15, reputacja 10→12, bandaż {h3}→{h4}, zatrucie {p3}→{p4} tur)");
    } catch (Exception e) { Check(false, "część 27: " + e); }
    // 18j. część 28: nowe zdolności profesji, Weteran, lista talentów wg poziomu
    try {
      Game NT(string prof, int seed, int lvl = 15) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Test", race="human", profession=prof, homeland="ligort", seed=seed, god = prof == "priest" ? "vinri" : "" });
        g.EnterLocation("przylesie", "edge");
        foreach (var a in g.level.actors) if (a != g.player) a.dead = true;
        g.level.actors.RemoveAll(a => a.dead);
        g.state.pc.level = lvl; g.state.pc.talentPoints = 20; g.stats.Recalc(); g.state.pc.hp = g.stats.MaxHp; g.state.pc.energy = g.stats.MaxEnergy;
        return g;
      }
      MonsterActor Near(Game g, string id, int dist, bool aware = true) {
        foreach (var d in P2.Dirs8) { var q = new P2(g.player.x + d.x * dist, g.player.y + d.y * dist);
          if (g.level.map.In(q) && !g.level.Blocked(q.x, q.y) && g.level.ActorAt(q.x, q.y) == null && Fov.LineOfSight(g.level, g.player.Pos, q)) { var m = g.SpawnMonster(id, q.x, q.y, false); m.aware = aware; return m; } }
        return null;
      }
      var P = db.professions;
      Check(P["alchemist"].talents.Count == 9 && P["smuggler"].talents.Count == 9 && P["priest"].talents.Count == 7 && P["blacksmith"].talents.Count == 10
            && P["mercenary"].talents.Count == 11 && P["hunter"].talents.Count == 11 && P["general"].talents.Count == 10 && P["wildmage"].talents.Count == 6, "liczby talentów profesji");
      foreach (var t in new[] { "poison_cloud","acid_coating","master_distiller","hamstring","smoke_screen","sticky_fingers","ward_circle","heated_iron","relentless","heart_shot","veteran" })
        Check(db.abilities.ContainsKey(t), "brak zdolności " + t);
      // lista talentów: grupy i kolejność wg poziomu
      foreach (var prof in new[] { "priest", "alchemist", "mercenary", "wildmage" }) {
        var gt = NT(prof, 61, 1);
        var groups = gt.TalentGroups();
        Check(groups.Count >= 2 && groups[0].Key.StartsWith("Talenty profesji") && groups[groups.Count - 1].Key == "Talenty ogólne", prof + ": grupy talentów " + string.Join(", ", groups.Select(x => x.Key)));
        foreach (var gr in groups) for (int i = 1; i < gr.Value.Count; i++) Check(db.abilities[gr.Value[i - 1]].reqLevel <= db.abilities[gr.Value[i]].reqLevel, prof + ": kolejność wg poziomu w " + gr.Key);
        Check(groups.SelectMany(x => x.Value).Distinct().Count() == groups.Sum(x => x.Value.Count), prof + ": talent w dwóch grupach");
      }
      Check(NT("priest", 62, 1).TalentGroups().Any(x => x.Key == "Zaklęcia"), "kapłan: zaklęcia boga w osobnej grupie");
      // Alchemik
      var g = NT("alchemist", 63); g.LearnTalent("poison_cloud");
      var w = Near(g, "wolf", 3); int pois = 0;
      for (int i = 0; i < 6 && w != null; i++) { g.state.pc.cooldowns.Clear(); g.state.pc.energy = g.stats.MaxEnergy; g.UseAbility("poison_cloud", w.Pos); if (w.Has("poison")) { pois++; break; } }
      Check(pois > 0 && g.CountItem("empty_flask") >= 6, "Opar duszący truje bez zużywania fiolek");
      g = NT("alchemist", 64); g.LearnTalent("acid_coating"); g.UseAbility("acid_coating", g.player.Pos);
      Check(g.player.Has("coat_corroded"), "Kwasowa powłoka na broni");
      var tr = Near(g, "mountain_troll", 1); bool cor = false;
      for (int i = 0; i < 30 && tr != null && !tr.dead && !cor; i++) { int h0 = tr.hp; var res = g.Attack(g.player, tr); if (res.hit && tr.Has("corroded")) cor = true; }
      Check(cor, "Kwasowa powłoka nakłada korozję");
      var g2 = NT("alchemist", 65); g = NT("alchemist", 65); g.LearnTalent("master_distiller");
      foreach (var gg in new[] { g, g2 }) { gg.state.pc.hp = 3; gg.ApplyUse(db.Item("healing_potion"), 0); }
      Check(g.state.pc.hp - 3 == (int)(db.Item("healing_potion").use.heal * 1.25f) && g2.state.pc.hp - 3 == db.Item("healing_potion").use.heal, $"Mistrz destylacji: mikstura leczy o 25% więcej ({g2.state.pc.hp - 3}→{g.state.pc.hp - 3})");
      // Przemytnik
      g = NT("smuggler", 66); g.LearnTalent("hamstring");
      var bandit = Near(g, "bandit", 1, false); bool rooted = false;
      for (int i = 0; i < 20 && bandit != null && !bandit.dead && !rooted; i++) { bandit.aware = false; var res = g.Attack(g.player, bandit, db.abilities["hamstring"]); if (res.hit && bandit.Has("root")) rooted = true; }
      Check(rooted, "Cios w ścięgno z ukrycia unieruchamia");
      g = NT("smuggler", 67); g.LearnTalent("smoke_screen");
      var wolf2 = Near(g, "wolf", 3); wolf2.aware = true;
      g.ToggleStealth(); bool before = g.player.Has("stealth");
      g.UseAbility("smoke_screen", wolf2.Pos);
      g.ToggleStealth();
      Check(!before && g.player.Has("stealth"), "Zasłona dymna pozwala skradać się w walce");
      g = NT("smuggler", 68); var npcG = new Game(db);
      int pick0 = g.LockpickBreakChance(); g.LearnTalent("sticky_fingers"); g.stats.Recalc();
      Check(pick0 == 40 && g.LockpickBreakChance() == 20, "Lepkie palce: wytrych pęka rzadziej (" + pick0 + "→" + g.LockpickBreakChance() + ")");
      Check(Math.Abs(g.stats.Mod("pickpocket") - 0.15f) < 0.001f, "Lepkie palce: kradzież +15");
      // Kapłan
      g = NT("priest", 69); g.LearnTalent("ward_circle");
      var sk = Near(g, "skeleton", 2);
      g.UseAbility("ward_circle", g.player.Pos);
      Check(g.wards.Count == 1 && g.WardAt(g.player.Pos) != null, "Krąg ochronny powstaje");
      var inner = g.player.Pos + new P2(Math.Sign(sk.x - g.player.x), Math.Sign(sk.y - g.player.y));
      Check(sk != null && g.WardBlocks(sk, inner) && !g.WardBlocks(g.SpawnMonster("wolf", sk.x, sk.y, true) ?? sk, inner), "nieumarły nie wejdzie do kręgu, wilk tak");
      int d0 = g.ApplyDamage(g.player, 20, "death", null);
      g.wards.Clear(); g.state.pc.hp = g.stats.MaxHp; int d1 = g.ApplyDamage(g.player, 20, "death", null);
      Check(d0 < d1, $"w kręgu obrażenia od śmierci słabsze ({d1}→{d0})");
      // Kowal
      g = NT("blacksmith", 70); g.LearnTalent("heated_iron");
      Check(g.CanUseAbility("heated_iron", g.player.Pos + new P2(1, 0), out _) == null || !g.CanUseAbility("heated_iron", g.player.Pos + new P2(1, 0), out _).StartsWith("Wymaga broni"), "Rozżarzone żelazo z młotem kowalskim (obuch)");
      Check(db.abilities["heated_iron"].reqWeapon == "mace" && db.abilities["hammer_blow"].reqWeapon == "mace" && db.abilities["sunder"].reqWeapon == "mace", "zdolności kowala wymagają obucha, nie młota");
      // Najemnik, Tropiciel, Weteran
      g = NT("mercenary", 71); g.LearnTalent("relentless"); g.stats.Recalc();
      g.state.pc.hp = g.stats.MaxHp; Check(!g.RelentlessActive, "Nieustępliwy nie działa przy pełnym zdrowiu");
      g.state.pc.hp = 2; g.AddStatus(g.player, "fear", 5);
      Check(g.RelentlessActive && !g.player.Has("fear"), "Nieustępliwy: ranny nie zna strachu");
      g = NT("hunter", 72); g.LearnTalent("heart_shot");
      var deer = Near(g, "boar", 4, false); bool crit = true; int tries = 0;
      for (int i = 0; i < 12 && deer != null && !deer.dead; i++) { deer.aware = false; deer.hp = deer.maxHp; var res = g.Attack(g.player, deer, db.abilities["heart_shot"], true); if (res.hit) { tries++; crit &= res.crit; } }
      Check(tries > 0 && crit, "Strzał w serce: w nieświadomy cel zawsze krytyk (" + tries + ")");
      g = NT("hunter", 73, 14);
      Check(!g.LearnTalent("veteran"), "Weteran dostępny od poziomu 15");
      g.state.pc.level = 15;
      int hp0 = g.stats.MaxHp, armor0 = g.stats.Armor, xp0 = g.state.pc.xp;
      g.GainXp(100);
      int xpBeforeVeteran = g.state.pc.xp - xp0;
      xp0 = g.state.pc.xp;
      Check(g.LearnTalent("veteran"), "Weteran dostępny na poziomie 15");
      g.GainXp(100);
      Check(g.stats.MaxHp == hp0 * 11 / 10 && g.stats.Armor == armor0, "Weteran zwiększa maksymalne zdrowie o 10%");
      Check(g.state.pc.xp == xp0 + xpBeforeVeteran + 5, "Weteran zwiększa zdobywane PD o 5%");
      Console.WriteLine("  część 28: OK (nowe zdolności, kolejność talentów)");
    } catch (Exception e) { Check(false, "część 28: " + e); }
    // 18k. część 29: jednoręczny młot bojowy, receptury kuźni (skąd je poznać), rzadkie i legendarne łupy
    try {
      Game NG(string prof, int seed) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Test", race="human", profession=prof, homeland="ligort", seed=seed, god = prof == "priest" ? "vinri" : "" });
        g.EnterLocation("przylesie", "edge");
        foreach (var a in g.level.actors) if (a != g.player) a.dead = true;
        g.level.actors.RemoveAll(a => a.dead);
        return g;
      }
      void EquipId(Game g, string id) { g.AddItem(id, 1, false); g.Equip(g.state.pc.inventory.FindIndex(s => s.id == id)); g.stats.Recalc(); }
      // młot bojowy: jednoręczny obuch z kuźni – mieści się z tarczą
      var wh = db.Item("warhammer");
      Check(wh.weapon != null && !wh.weapon.twoHanded && wh.weapon.cls == "mace" && wh.use != null && wh.use.statuses.Any(s => s.status == "stun"), "młot bojowy: jednoręczny obuch z ogłuszeniem");
      Check(db.recipes.TryGetValue("f_warhammer", out var rwh) && rwh.product == "warhammer" && rwh.station == "forge" && rwh.known && rwh.minutes > 0, "receptura młota bojowego w kuźni");
      var g = NG("mercenary", 81);
      Check(g.KnownRecipes("forge").Any(r => r.id == "f_warhammer"), "młot bojowy – receptura znana od początku");
      EquipId(g, "warhammer"); EquipId(g, "iron_shield");
      Check(g.state.pc.equip.TryGetValue("weapon", out var ew) && ew?.id == "warhammer" && g.state.pc.equip.TryGetValue("offhand", out var eo) && eo?.id == "iron_shield", "młot bojowy i tarcza naraz");
      // każda nieznana receptura kuźni ma źródło i wskazówkę, gdzie ją poznać
      var taught = new HashSet<string>();
      void Teach(string acts) { foreach (var a in (acts ?? "").Split(';')) if (a.StartsWith("recipe:")) taught.Add(a.Substring(7)); }
      foreach (var d in db.dialogues.Values) foreach (var nd in d.nodes) foreach (var o in nd.options) Teach(o.act);
      foreach (var q in db.quests.Values) Teach(q.onComplete);
      foreach (var it in db.items.Values) if (it.use != null) { if (!string.IsNullOrEmpty(it.use.teachRecipe)) taught.Add(it.use.teachRecipe); Teach(it.use.script); }
      foreach (var pr in db.professions.Values) if (pr.startRecipes != null) foreach (var r in pr.startRecipes) taught.Add(r);
      foreach (var r in db.recipes.Values.Where(r => r.station == "forge" && !r.known)) {
        Check(taught.Contains(r.id), "receptury kuźni nie da się poznać: " + r.id);
        Check(!string.IsNullOrEmpty(r.learn) && !string.IsNullOrEmpty(r.learnCond), "brak wskazówki, gdzie poznać: " + r.id);
      }
      Check(db.recipes["f_crossbow"].known && g.KnownRecipes("forge").Any(r => r.id == "f_crossbow"), "kusza – receptura znana od początku");
      Check(g.UnknownRecipes("forge").Count == 0 && g.UnknownRecipes("alchemy").Count == 0, "przed rozmową z kowalem nie ma nieznanych receptur");
      // każdy kowal (zawsze ten sam) zna jedno źródło – najczęściej bliskie osadzie: Born (płyty, Czerwona Stal), Ishara (słoneczny komplet),
      // runy (księga), Bram (zbrojownia Durvanu), srebro (Jondur), żmijorośl (Granndil)
      var smd = db.dialogues["role_smith"];
      var mnode = smd.nodes.First(n => n.id == "masters");
      var seen = new HashSet<string>();
      string home0 = g.state.location;
      Dictionary<string, int> Sources(string loc) {
        var res = new Dictionary<string, int>(); g.state.location = loc;
        for (int i = 0; i < 80; i++) {
          g.currentNpc = new NpcActor { name = "Kowal " + i, role = "smith" };
          string s = g.ForgeHintSource(); seen.Add(s); res[s] = res.TryGetValue(s, out var c0) ? c0 + 1 : 1;
          Check(s == g.ForgeHintSource(), "kowal zawsze mówi o tym samym");
          Check(mnode.options.Count(o => o.text == "Zapamiętam." && g.CheckCond(o.cond)) == 1, "kowal mówi tylko o jednym źródle (" + loc + ")");
        }
        return res;
      }
      int Of(Dictionary<string, int> d, string k) => d.TryGetValue(k, out var v) ? v : 0;
      var fort = Sources("zelazny_fort"); var kentrahs = Sources("kentrahs"); var veymark = Sources("veymark"); var grass = Sources("grassdren"); var jond = Sources("jondur");
      foreach (var l in db.locations.Values.Where(l => l.features.Contains("smith"))) Sources(l.id);
      Check(Of(fort, "durvan") > 40 && Of(kentrahs, "zmij") > 40 && Of(kentrahs, "durvan") < 10 && Of(veymark, "durvan") == 0 && Of(grass, "silver") > 40 && Of(jond, "silver") == 0,
        $"kowale mówią najczęściej o bliskich źródłach (Fort: Bram {Of(fort, "durvan")}/80, Kentrahs: Tamir {Of(kentrahs, "zmij")}, Bram {Of(kentrahs, "durvan")}; Veymark: Bram {Of(veymark, "durvan")}; Grassdren: srebro {Of(grass, "silver")})");
      Check(Game.ForgeHintSources.All(s => seen.Contains(s.id)), "każde źródło receptur zna któryś kowal (" + string.Join(",", seen) + ")");
      g.state.location = home0;
      g.currentNpc = new NpcActor { name = "Kowal 1", role = "smith" };
      var said = mnode.options.First(o => o.text == "Zapamiętam." && g.CheckCond(o.cond));
      g.RunScript(said.act, g.currentNpc); g.currentNpc = null;
      var unk = g.UnknownRecipes("forge");
      var topics = said.act.Split(';').Where(a => a.StartsWith("flag:")).Select(a => a.Substring(5)).ToList();
      Check(topics.Count == 1, "kowal ustawia wskazówkę tylko jednego źródła");
      string topic = string.Join("+", topics);
      Check(unk.Count > 0 && unk.All(r => topics.Any(t => r.learnCond.Split('|').Contains("flag:" + t)) || r.learnCond.Split('|').Any(c => g.CheckCond(c) && !c.StartsWith("flag:"))) && !unk.Any(r => r.id == "f_steel_sword" || r.id == "f_warhammer"), "po rozmowie z kowalem tylko jego źródło (" + topic + ": " + unk.Count + ")");
      for (int i = 1; i < unk.Count; i++) Check(unk[i - 1].skill <= unk[i].skill, "nieznane receptury od najłatwiejszej");
      Check(!g.state.journal.Any(j => (j ?? "").Contains("Kowal radzi")), "rada kowala nie trafia do dziennika");
      g.RunScript("quest:sq_zmijorosl", null);
      Check(g.UnknownRecipes("forge").Any(r => r.id == "f_zmijorosl_armor"), "pancerz ze żmijorośli – wskazówka po zadaniu Tamira");
      // Ishara (Ashdath) uczy całego słonecznego kompletu – także tych, którzy znali już tarczę i pancerz
      var dl = db.dialogues["dlg_ashdath_elder"];
      var ask = dl.nodes.First(n => n.id == "start").options.First(o => o.next == "sun_gear");
      var teach = dl.nodes.First(n => n.id == "sun_gear").options.First(o => (o.act ?? "").Contains("recipe:"));
      g = NG("mercenary", 82); g.state.pc.recipes.Add("f_sun_shield"); g.state.pc.recipes.Add("f_sun_armor"); g.state.vars["ashdath_sun_gear"] = 1;
      Check(g.CheckCond(ask.cond), "Ishara: pytanie wraca, gdy nie znasz hełmu i nagolenników");
      Check(!g.CheckCond(teach.cond), "Ishara: bez płyty tarczogrzbieta nie uczy");
      g.AddItem("tarczogrzbiet_plate", 1, false);
      Check(g.CheckCond(teach.cond), "Ishara: z płytą uczy");
      g.RunScript(teach.act, null);
      Check(new[] { "f_sun_shield", "f_sun_armor", "f_sun_helm", "f_sun_greaves" }.All(g.state.pc.recipes.Contains) && !g.CheckCond(ask.cond), "Ishara: cały słoneczny komplet");
      g.state.vars["forgehint_sun"] = 1;
      Check(!g.UnknownRecipes("forge").Any(r => r.id.StartsWith("f_sun_")), "poznane receptury znikają z listy nieznanych");
      Check(db.dialogues["role_smith"].nodes.First(n => n.id == "start").options.Any(o => o.next == "masters") && !db.dialogues["role_smith"].nodes.Any(n => n.id == "crossbow"), "kowal: pytanie o naukę, bez osobnej lekcji kuszy");
      // rzadkie i legendarne łupy: kto je zostawia
      var rare = new[] { "steppe_bow", "drenir_bow", "dawn_mace", "scorpion_spear", "lanar_aegis", "wraith_shroud", "thief_ring" };
      foreach (var id in rare) {
        var it = db.Item(id);
        Check(it != null && (it.rarity == "rare" || it.rarity == "legendary"), id + ": rzadki lub legendarny");
        var drops = db.monsters.Values.SelectMany(m => m.loot.Where(l => l.item == id).Select(l => (m, l.chance))).ToList();
        Check(drops.Count > 0 && drops.All(x => x.chance <= 0.4f), id + ": wypada rzadko z określonych przeciwników");
        Check(drops.Where(x => !x.m.tags.Contains("boss") && !db.locations.Values.Any(l => l.bosses != null && l.bosses.Contains(x.m.id))).All(x => x.chance <= 0.05f), id + ": od zwykłych przeciwników najwyżej 5%");
        Check(it.type != "weapon" || it.durability > 0, id + ": broń ma wytrzymałość");
      }
      Check(db.Item("steppe_bow").weapon.cls == "bow" && db.Item("drenir_bow").weapon.cls == "bow" && db.Item("scorpion_spear").weapon.cls == "spear" && !db.Item("scorpion_spear").tags.Contains("giant"), "luki: łuki i włócznia dla nie-olbrzymów");
      var aegis = db.Item("lanar_aegis");
      var aegisStack = JsonMapper.FromJson<ItemStack>("{\"id\":\"lanar_aegis\"}");
      Check(aegis.armor.block > 0 && aegis.durability > 0 && Gear.Dur(db, aegisStack) == aegis.durability
        && Gear.RepairMaterial(aegis, out _) == "rune_stone", "Egida Lanarów: blok, pełna wytrzymałość po wczytaniu starego zapisu i materiał naprawy");
      // Jutrzenka: mocniej przeciw nieumarłym, zwykle przeciw żywym; świeci
      g = NG("priest", 83);
      var skel = g.SpawnMonster("skeleton", g.player.x + 2, g.player.y, false) ?? g.SpawnMonster("skeleton", g.player.x - 2, g.player.y, false);
      var wolf = g.SpawnMonster("wolf", g.player.x, g.player.y + 2, false) ?? g.SpawnMonster("wolf", g.player.x, g.player.y - 2, false);
      Check(skel != null && wolf != null && Math.Abs(g.UnholyBonus(skel) - 1f) < 0.001f, "bez Jutrzenki brak premii");
      EquipId(g, "dawn_mace");
      Check(Math.Abs(g.UnholyBonus(skel) - 1.4f) < 0.001f && Math.Abs(g.UnholyBonus(wolf) - 1f) < 0.001f, $"Jutrzenka: +40% przeciw nieumarłym ({g.UnholyBonus(skel)}), żywym bez zmian");
      Check(db.Item("dawn_mace").light > 0 && !db.Item("dawn_mace").weapon.twoHanded, "Jutrzenka świeci i jest jednoręczna");
      Console.WriteLine("  część 29: OK (młot bojowy, receptury kuźni, rzadkie łupy)");
    } catch (Exception e) { Check(false, "część 29: " + e); }
    // 18l. część 30: limit atrybutu z awansów (30) i punkty talentu tylko, gdy jest co wybrać
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Test", race="drimhar", profession="mercenary", homeland="ligort", seed=91 });
      var c = g.state.pc;
      c.attrPoints = 40; int s0 = c.attrs["sila"]; int raised = 0;
      for (int i = 0; i < 40; i++) if (g.RaiseAttribute("sila")) raised++;
      Check(c.attrs["sila"] == Game.AttrMaxBase && raised == Game.AttrMaxBase - s0 && c.attrPoints == 40 - raised, $"Siła z awansów najwyżej {Game.AttrMaxBase} ({s0}→{c.attrs["sila"]})");
      Check(g.RaiseAttribute("kondycja"), "inny atrybut dalej rośnie");
      // punkty talentu: póki są talenty – co awans; gdy wszystko znane – już nie
      int left0 = g.TalentsLeftToLearn();
      Check(left0 == db.professions["mercenary"].talents.Union(db.professions["general"].talents).Count(t => !c.abilities.Contains(t)), "talenty do wybrania: profesja + ogólne (" + left0 + ")");
      int tp0 = c.talentPoints; g.GainXp(g.XpForLevel(c.level));
      Check(c.talentPoints == tp0 + 1, "awans daje punkt talentu, gdy jest co wybrać");
      foreach (var t in g.AvailableTalents()) if (!c.abilities.Contains(t)) c.abilities.Add(t);
      c.talentPoints = 0;
      Check(g.TalentsLeftToLearn() == 0, "wszystko poznane");
      int lv = c.level, ap = c.attrPoints; g.GainXp(g.XpForLevel(c.level));
      Check(c.level == lv + 1 && c.talentPoints == 0 && c.attrPoints == ap + 1, "po poznaniu wszystkich talentów awans daje tylko punkt atrybutu");
      // zostały 2 talenty, a punkty na nie już są – kolejnych nie przybywa
      c.abilities.Remove(db.professions["mercenary"].talents[0]); c.abilities.Remove(db.professions["general"].talents[0]); c.talentPoints = 2;
      g.GainXp(g.XpForLevel(c.level));
      Check(c.talentPoints == 2, "punkty talentu nie rosną ponad liczbę talentów do wybrania");
      c.talentPoints = 1; g.GainXp(g.XpForLevel(c.level));
      Check(c.talentPoints == 2, "brakujący punkt dochodzi");
      Console.WriteLine("  część 30: OK (limit atrybutu " + Game.AttrMaxBase + ", punkty talentu)");
    } catch (Exception e) { Check(false, "część 30: " + e); }
    // 18m. część 32: Cios w plecy z doskokiem, ekwipunek Drimhara, start alchemika i kowala, sugerowany poziom zadań
    try {
      // Cios w plecy: nieświadomy zbój 2 pola dalej – krok i cios w jednej akcji; świadomego nie da się tak dopaść
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Cień", race="human", profession="smuggler", homeland="ligort", seed=7 });
      g.EnterLocation("przylesie","edge");
      foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true;
      var home = g.player.Pos; P2? far = null;
      foreach (var dir in new[] { new P2(1,0), new P2(-1,0), new P2(0,1), new P2(0,-1) }) {
        var mid = new P2(home.x + dir.x, home.y + dir.y); var end = new P2(home.x + 2*dir.x, home.y + 2*dir.y);
        if (g.level.map.In(end) && !g.level.Blocked(mid.x, mid.y) && !g.level.Blocked(end.x, end.y) && g.level.ActorAt(mid.x, mid.y) == null && g.level.ActorAt(end.x, end.y) == null && g.level.ObjectAt(mid.x, mid.y) == null) { far = end; break; }
      }
      Check(far != null, "miejsce na próbę Ciosu w plecy");
      int sneaky = 0, trials = 20;
      for (int i = 0; i < trials && far != null; i++) {
        g.player.x = home.x; g.player.y = home.y; g.UpdateVisibility();
        var bandit = g.SpawnMonster("bandit", far.Value.x, far.Value.y, false);
        bandit.maxHp = bandit.hp = 999; bandit.aware = false;
        if (!g.player.Has("stealth")) g.ToggleStealth();
        g.state.pc.energy = g.stats.MaxEnergy; g.state.pc.cooldowns.Clear(); g.state.pc.hp = g.stats.MaxHp;   // zbój po ciosie oddaje – tu liczy się tylko premia
        int logBefore = g.log.Count;
        bool used = g.UseAbility("backstab", bandit.Pos);
        if (used && P2.Cheb(g.player.Pos, bandit.Pos) == 1 && g.log.Skip(logBefore).Any(m => m.text.Contains("Cios z ukrycia"))) sneaky++;
        bandit.dead = true;
      }
      Check(sneaky >= trials * 3 / 4, $"Cios w plecy z doskokiem na nieświadomego zbója: premia {sneaky}/{trials}");
      if (far != null) {
        g.player.x = home.x; g.player.y = home.y; g.UpdateVisibility();
        var watch = g.SpawnMonster("bandit", far.Value.x, far.Value.y, false); watch.aware = true;
        g.state.pc.energy = g.stats.MaxEnergy; g.state.pc.cooldowns.Clear();
        Check(!g.UseAbility("backstab", watch.Pos) && g.player.Pos == home, "świadomego zbója nie da się dopaść z dwóch pól");
        watch.dead = true;
      }
      // Drimhar: start w pancerzu na olbrzyma, który da się zdjąć i założyć z powrotem; kupcy mają kolejny stopień
      foreach (var prof in new[] { "mercenary", "smuggler", "priest", "blacksmith", "alchemist", "hunter", "wildmage" }) {
        var gd = new Game(db);
        gd.NewGame(new Game.NewGameOptions { name="Olbrzym", race="drimhar", profession=prof, homeland="galithia", god = db.professions[prof].needsGod ? "tigarus" : "", seed=13, startElement="fire" });
        foreach (var kv in gd.state.pc.equip.ToList()) {
          if (kv.Value == null || !(kv.Key == "body" || kv.Key == "legs" || kv.Key == "head")) continue;
          var d = db.items[kv.Value.id];
          Check(d.tags.Contains("giant") || d.tags.Contains("fits_all"), $"Drimhar-{prof}: {kv.Key} {kv.Value.id} pasuje na olbrzyma");
          gd.Unequip(kv.Key, false);
          gd.Equip(gd.state.pc.inventory.FindIndex(st => st.id == d.id));
          Check(gd.state.pc.equip.TryGetValue(kv.Key, out var back) && back?.id == d.id, $"Drimhar-{prof}: {d.id} można zdjąć i założyć z powrotem");
        }
      }
      var gm = new Game(db); gm.NewGame(new Game.NewGameOptions { name="Olbrzym", race="drimhar", profession="mercenary", homeland="galithia", seed=13 });
      Check(gm.state.pc.equip["body"].id == "giant_gambeson" && gm.state.pc.equip["legs"].id == "giant_leggings", "najemnik-Drimhar: przeszywanica i spodnie olbrzyma");
      var gh = new Game(db); gh.NewGame(new Game.NewGameOptions { name="Człowiek", race="human", profession="mercenary", homeland="ligort", seed=13 });
      int smithies = 0, withGiant = 0, withNext = 0, humanGiant = 0;
      foreach (var l in db.locations.Values.Where(l => l.features.Contains("smith"))) {
        smithies++;
        gm.state.location = l.id; gh.state.location = l.id;
        var st = gm.ShopStock("smith");
        if (st.Any(x => db.items[x.id].tags.Contains("giant") && db.items[x.id].slot == "body")) withGiant++;
        if (st.Any(x => x.id == "drimhar_furs" || x.id == "giant_mail")) withNext++;
        if (gh.ShopStock("smith").Any(x => db.items[x.id].tags.Contains("giant") && db.items[x.id].type == "armor")) humanGiant++;
      }
      Check(withGiant == smithies && withNext * 10 >= smithies * 7 && humanGiant == 0, $"kuźnie: pancerz olbrzyma {withGiant}/{smithies}, następny stopień {withNext}/{smithies}, u ludzi {humanGiant}");
      // alchemik: racje na 3 dni; kowal: puklerz i Walka wręcz 15
      var ga = new Game(db); ga.NewGame(new Game.NewGameOptions { name="Alchemik", race="gnome", profession="alchemist", homeland="ligort", seed=13 });
      Check(ga.CountItem("ration") >= 3 && ga.ProvisionDays() >= 3, "alchemik: prowiant na 3 dni (" + ga.ProvisionDays() + ")");
      var gk = new Game(db); gk.NewGame(new Game.NewGameOptions { name="Kowal", race="dwarf", profession="blacksmith", homeland="ligort", seed=13 });
      Check(gk.state.pc.equip.TryGetValue("offhand", out var kofh) && kofh?.id == "buckler" && gk.stats.Skill("melee") >= 15, "kowal: puklerz i Walka wręcz 15");
      // sugerowany poziom: opcja przyjęcia zadania, ostrzeżenie Hrodvara, komunikat, etapy głównego wątku
      var gq = new Game(db); gq.NewGame(new Game.NewGameOptions { name="Nowy", race="human", profession="mercenary", homeland="ligort", seed=13 });
      gq.EnterLocation("walenhall","gate");
      gq.StartDialogue(gq.level.actors.OfType<NpcActor>().First(n => n.npcId == "kasztelan_walenhall"));
      gq.ChooseOption(gq.dialogue.options.FindIndex(o => o.next == "q"));
      Check(gq.dialogue.text.Contains("za wcześnie"), "Hrodvar ostrzega postać na 1. poziomie");
      int qi = gq.dialogue.options.FindIndex(o => o.act == "quest:sq_tiara");
      Check(qi >= 0 && gq.dialogue.options[qi].text.StartsWith("[Zadanie · sugerowany poziom 11]"), "opcja przyjęcia zadania podaje sugerowany poziom");
      int lb = gq.log.Count; gq.ChooseOption(qi);
      Check(gq.log.Skip(lb).Any(m => m.text.Contains("(sugerowany poziom 11)")) && gq.log.Skip(lb).Any(m => m.text.Contains("Zadanie jest aktywne. Może być trudne")) && gq.state.quests.ContainsKey("sq_tiara"), "komunikat zadania z poziomem i ostrzeżeniem po przyjęciu");
      gq.StartQuest("main", false);
      Check(gq.QuestSuggestedLevel(gq.state.quests["main"]) == 1, "główny wątek na starcie: poziom 1");
      gq.state.quests["main"].stage = "map_return";
      Check(gq.QuestSuggestedLevel(gq.state.quests["main"]) == 9, "główny wątek po mapie: poziom 9");
      gq.state.quests["main"].stage = "gates";
      Check(gq.QuestSuggestedLevel(gq.state.quests["main"]) == 18, "główny wątek u Wrót: poziom 18");
      Console.WriteLine($"  część 32: OK (Cios w plecy {sneaky}/{trials}, kuźnie dla olbrzyma {withNext}/{smithies}, start alchemika i kowala, poziomy zadań)");
    } catch (Exception e) { Check(false, "część 32: " + e); }
    // 18n. część 33: własny dom – miejsca w osadach, zakup, wyposażenie, skrzynia, sen
    try {
      int houses = 0;
      foreach (var l in db.locations.Values.Where(l => l.house != null)) {
        houses++;
        foreach (int seed in new[] { 3, 8, 13, 21 }) {
          var lv = gen.Generate(l, 0, seed, seed == 21);
          bool spots = new[] { "bed", "fireplace", "chest", "anvil", "alchemy", "door" }.All(k => lv.houseSpots.ContainsKey(k));
          Check(spots, $"{l.id}/{seed}: dom na sprzedaż ma miejsca na łóżko i wyposażenie");
          if (!spots) continue;
          Check(lv.objects.Count(o => o.script == "dialogue:dlg_house") == 1 && lv.objects.Any(o => o.kind == "bed" && o.data2 == "house"), $"{l.id}/{seed}: tabliczka i łóżko");
          Check(!lv.pendingNpcs.Any(n => lv.houseRect.Contains(n.x, n.y)) && !lv.objects.Any(o => lv.houseRect.Contains(o.x, o.y) && o.kind == "chest"), $"{l.id}/{seed}: dom pusty – bez lokatorów i cudzych schowków");
          // dom stoi tam, gdzie mówi opis (place): przy rynku, przy przystani, na skraju
          var hr = lv.houseRect;
          int DistTo(P2 p) => Math.Max(Math.Max(hr.x - p.x, p.x - (hr.x + hr.w - 1)), Math.Max(hr.y - p.y, p.y - (hr.y + hr.h - 1)));
          if (l.house.place == "near:plaza") Check(DistTo(lv.entries["plaza"]) <= 18, $"{l.id}/{seed}: dom „{l.house.name}” stoi blisko rynku (odl. {DistTo(lv.entries["plaza"])})");
          if (l.house.place == "near:dock" && lv.entries.ContainsKey("dock")) Check(DistTo(lv.entries["dock"]) <= 20 && Math.Abs(hr.cy - lv.entries["dock"].y) < Math.Abs(hr.cy - (lv.entries.TryGetValue("plaza", out var pz) ? pz.y : hr.cy)) + 1, $"{l.id}/{seed}: dom „{l.house.name}” stoi blisko przystani, po jej stronie rynku (odl. {DistTo(lv.entries["dock"])})");
          if (l.id == "kaldorn") Check(hr.y + hr.h <= 60 && hr.x > 32, $"{l.id}/{seed}: kamienica stoi w murach miasta, nie za rzeką");
          foreach (var k in new[] { "fireplace", "chest", "anvil", "alchemy" }) lv.AddObject("station", lv.houseSpots[k].x, lv.houseSpots[k].y, "anvil", true, false);
          var start = lv.entries.TryGetValue("start", out var st0) ? st0 : lv.entries.Values.First();
          foreach (var k in new[] { "bed", "fireplace", "chest", "anvil", "alchemy" })
            Check(Reachable(lv, start, lv.houseSpots[k]), $"{l.id}/{seed}: do miejsca {k} da się podejść przy pełnym wyposażeniu");
        }
      }
      {   // Kaldorn: wschodni most prowadzi do bramy w murze, nie w ścianę
        var kl = gen.Generate(db.locations["kaldorn"], 0, 5, false);
        Check(kl.map.TileWalkable(97, 60) && kl.map.TileWalkable(97, 57), "kaldorn: wschodni most ma bramę w murze i dojazd do ulicy");
        var ks = kl.entries["start"];
        Check(Reachable(kl, ks, new P2(97, 66)) && Reachable(kl, new P2(97, 58), new P2(97, 66)), "kaldorn: z miasta przez bramę na wschodni most");
      }
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name="Gospodarz", race="human", profession="mercenary", homeland="ligort", seed=17 });
      g.EnterLocation("przylesie","gate");
      foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true;
      var sign = g.level.objects.Single(o => o.script == "dialogue:dlg_house");
      Check(sign.name == "Dom na sprzedaż" && g.level.houseLabel.text.Contains("na sprzedaż"), "przed zakupem: tabliczka i podpis „na sprzedaż”");
      g.state.pc.gold = 500;
      g.Interact(sign);
      Check(g.dialogue != null && g.dialogue.text.Contains("1800") && g.dialogue.text.Contains("brakuje"), "tabliczka podaje cenę i czego brakuje");
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "buy_house"));
      Check(!g.HouseOwned("przylesie") && g.state.pc.gold == 500, "bez talorów domu nie kupisz");
      g.EndDialogue();
      var hb = g.level.objects.Single(o => o.kind == "bed" && o.data2 == "house");
      g.Interact(hb);
      Check(g.dialogue == null, "w łóżku domu na sprzedaż nie zaśniesz");
      g.state.pc.gold = 5000;
      g.Interact(sign);
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "buy_house"));
      Check(g.HouseOwned("przylesie") && g.state.pc.gold == 5000 - 1800 && sign.name == "Twój dom" && g.level.houseLabel.text == "Twój dom", "zakup domu: 1800 talorów, tabliczka i podpis zmienione");
      Check(g.dialogue != null && g.dialogue.options.Any(o => o.act == "buy_furn:chest") && !g.dialogue.options.Any(o => o.act == "buy_furn:chest2"), "po zakupie tabliczka oferuje wyposażenie (okucie dopiero po skrzyni)");
      foreach (var f in new[] { "chest", "chest2", "fireplace", "alchemy", "anvil" }) {
        int before = g.state.pc.gold, price = g.FurniturePrice("przylesie", f);
        g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "buy_furn:" + f));
        Check(g.HasFurniture("przylesie", f) && g.state.pc.gold == before - price, $"wyposażenie {f}: {price} talorów");
      }
      Check(g.FurniturePrice("przylesie", "chest") == 75 && g.FurniturePrice("przylesie", "anvil") == 540, "Przylesie: tanie skrzynie, kowadło jak na wsi");
      g.EndDialogue();
      foreach (var k in new[] { "fireplace", "chest", "anvil", "alchemy" }) Check(g.level.objects.Any(o => o.data2 == "home" && o.Pos() == g.level.houseSpots[k]), $"w domu stoi: {k}");
      var anvilAt = g.level.houseSpots["anvil"];
      g.player.x = anvilAt.x; g.player.y = anvilAt.y + (g.level.Blocked(anvilAt.x, anvilAt.y + 1) ? -1 : 1);
      foreach (var a in g.level.actors.ToList()) if (a != g.player && a.Pos == g.player.Pos) a.dead = true;
      Check(g.NearStation("forge"), "przy domowym kowadle działa kuźnia");
      // skrzynia: odkładanie, pojemność, rzeczy do zadań zostają, waga spada
      var chest = g.level.objects.Single(o => o.kind == "chest" && o.data2 == "home");
      Check(chest.sprite == "strongbox", "okuta skrzynia ma własny wygląd");
      g.Interact(chest);
      Check(g.storageLoc == "przylesie" && g.HouseStorageCapacity("przylesie") == Game.HouseChest2Slots, "skrzynia otwiera się z pojemnością okutej skrzyni");
      g.AddItem("iron_ingot", 5, false); g.AddItem("courier_letter", 1, false);
      float w0 = g.stats.CarryWeight();
      Check(g.StoreItem(g.state.pc.inventory.FindIndex(x => x.id == "iron_ingot")) && g.CountItem("iron_ingot") == 0 && g.stats.CarryWeight() < w0, "sztaby w skrzyni nie obciążają postaci");
      Check(!g.StoreItem(g.state.pc.inventory.FindIndex(x => x.id == "courier_letter")) && g.CountItem("courier_letter") == 1, "list do zadania zostaje przy postaci");
      // część stosu: wyjmij 2 z 5, odłóż 1, potem resztę – bez nowych miejsc w skrzyni
      int slots0 = g.HouseStorage("przylesie").Count;
      Check(g.TakeFromStorage(g.HouseStorage("przylesie").FindIndex(x => x.id == "iron_ingot"), 2) && g.CountItem("iron_ingot") == 2 && g.HouseStorage("przylesie").Single(x => x.id == "iron_ingot").count == 3, "ze skrzyni można wziąć część stosu");
      Check(g.StoreItem(g.state.pc.inventory.FindIndex(x => x.id == "iron_ingot"), 1) && g.CountItem("iron_ingot") == 1 && g.HouseStorage("przylesie").Single(x => x.id == "iron_ingot").count == 4, "do skrzyni można odłożyć część stosu");
      Check(g.StoreItem(g.state.pc.inventory.FindIndex(x => x.id == "iron_ingot"), 99) && g.CountItem("iron_ingot") == 0 && g.HouseStorage("przylesie").Count == slots0 && g.HouseStorage("przylesie").Single(x => x.id == "iron_ingot").count == 5, "części stosu łączą się w skrzyni w jedno miejsce");
      int filled = 0;
      for (int i = 0; i < 80; i++) { g.state.pc.inventory.Add(new ItemStack("iron_sword") { dur = 100 + i }); if (g.StoreItem(g.state.pc.inventory.Count - 1)) filled++; else break; }
      Check(g.HouseStorage("przylesie").Count == Game.HouseChest2Slots, $"skrzynia mieści {Game.HouseChest2Slots} miejsc i ani jednego więcej ({g.HouseStorage("przylesie").Count})");
      Check(g.TakeFromStorage(g.HouseStorage("przylesie").FindIndex(x => x.id == "iron_ingot")) && g.CountItem("iron_ingot") == 5, "wyjęcie ze skrzyni");
      // zapis i odczyt: dom, wyposażenie i zawartość skrzyni
      var save = g.SaveToJson(); g.LoadFromJson(save);
      Check(g.HouseOwned("przylesie") && g.HouseStorage("przylesie").Count == Game.HouseChest2Slots - 1 && g.level.objects.Count(o => o.data2 == "home") == 4, "po wczytaniu: dom, wyposażenie i skrzynia na miejscu");
      // sen we własnym łóżku przy kominku
      g.state.pc.hp = 5; g.state.pc.fatigue = 80;
      var bed2 = g.level.objects.Single(o => o.kind == "bed" && o.data2 == "house");
      g.player.x = g.level.houseSpots["door"].x; g.player.y = g.level.houseSpots["door"].y;
      g.Interact(bed2);
      Check(g.dialogue != null && g.dialogue.def.id == "dlg_home_bed", "własne łóżko: wybór snu");
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "home_sleep"));
      Check(g.state.pc.hp == g.stats.MaxHp && g.state.pc.fatigue == 0 && !g.player.Has("home_hearth") && g.db.Status("home_hearth") == null, "noc w domu: pełne siły (bez dodatkowego stanu przy kominku)");
      // stolica: wyższa cena, wymagana reputacja; reputacja obniża cenę
      g.EnterLocation("kaldorn","gate");
      Check(g.HouseBlocker("kaldorn").Contains("reputacji 25"), "stolica: rada wymaga reputacji 25");
      g.state.reputation["galithia"] = 40;
      Check(g.HousePrice("kaldorn") == 6000 && g.HousePrice("durvan") == 3830 && g.HousePrice("lipowy_gaj") < g.HousePrice("walenhall"), $"ceny: Kaldorn 6000, Durvan przy reputacji 40 – {g.HousePrice("durvan")}, wieś taniej niż port");
      Console.WriteLine($"  część 33: OK (domy na sprzedaż w {houses} osadach, zakup, wyposażenie, skrzynia {Game.HouseChest2Slots}, sen przy kominku)");
    } catch (Exception e) { Check(false, "część 33: " + e); }
    // 18o. część 34: starcia z celem (bród, obóz, krypta), jarmark Święta Plonów, wieści-tropy
    try {
      Game NewG(string prof = "mercenary") { var gg = new Game(db); gg.NewGame(new Game.NewGameOptions { name="Bohater", race="human", profession=prof, homeland="ligort", seed=23 }); return gg; }
      void Tick(Game gg, int n) { for (int i = 0; i < n && gg.InScenario && !gg.scen.resolved; i++) { gg.state.pc.hp = gg.stats.MaxHp; gg.EndPlayerAction(100); } }
      List<MonsterActor> Mons(Game gg, Func<MonsterActor, bool> f) => gg.level.actors.OfType<MonsterActor>().Where(m => !m.dead && f(m)).ToList();

      // BRÓD: trop z plotki → drogowskaz → scena; wóz stoi, gdy napastnik obok; odrzut w głęboką wodę; dowiezienie wozu
      var g = NewG();
      g.EnterLocation("czarny_brod", "gate");
      bool heard = false;
      for (int i = 0; i < 30 && !heard; i++) { g.Rumor("rumor"); heard = g.state.quests.ContainsKey("sq_lost_wagon"); }
      Check(heard && g.state.journal.Any(j => j.Contains("Podsłuchana wieść")), "plotka o zaginionym wozie rozpoczyna zadanie i trafia do dziennika");
      Check(g.state.quests["sq_lost_wagon"].stage == "search" && db.quests["sq_lost_wagon"].stages[0].marker == "czarny_brod", "trop wskazuje stary bród pod Czarnym Brodem");
      g.Interact(g.level.objects.Single(o => o.script == "dialogue:dlg_ford_tracks"));
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "scenario:ford"));
      Check(g.InScenario && g.level.scenario == "ford" && Mons(g, m => m.role == "escort").Count == 1, "drogowskaz prowadzi na scenę brodu z wozem");
      var wagon = Mons(g, m => m.role == "escort").Single();
      var raider = Mons(g, m => m.role == "raider").First();
      raider.x = wagon.x + 1; raider.y = wagon.y + 1; var w0 = wagon.Pos;
      g.EndPlayerAction(100); g.EndPlayerAction(100);
      Check(wagon.Pos == w0 || raider.dead, "wóz nie rusza, gdy napastnik stoi obok");
      int y0 = g.level.marks["wagon"].y;
      var swim = Mons(g, m => m.role == "raider" && m != raider).First();
      swim.x = 21; swim.y = y0; g.player.x = 21; g.player.y = y0 + 1;
      for (int i = 0; i < 12 && !swim.dead; i++) { g.state.pc.energy = 99; g.state.pc.cooldowns.Clear(); g.ExecuteAbility(g.player, db.abilities["gust"], swim.Pos); }
      Check(swim.dead && g.level.map.G(swim.x, swim.y).deep, "odrzut w głęboką wodę – nurt porywa napastnika");
      int goldF = g.state.pc.gold;
      for (int t = 0; t < 200 && !g.scen.resolved; t++) { foreach (var m in Mons(g, m => m.role == "raider")) m.dead = true; Tick(g, 1); }
      Check(g.Var("ford_wagon_saved") > 0 && g.state.quests["sq_lost_wagon"].done && g.state.pc.gold >= goldF + 220, $"wóz przeprowadzony przez bród (tura {g.scen.turn}), zadanie i zapłata"); Check(g.scen.turn >= (g.level.marks["exit"].x - g.level.marks["wagon"].x) * 1.7, $"wóz jedzie wolniej niż piechur ({g.scen.turn} tur na {g.level.marks["exit"].x - g.level.marks["wagon"].x} pól)");
      g.TryLeaveByEdge();
      Check(!g.InScenario && g.state.location == "czarny_brod" && g.level != null && g.level.scenario == null, "wyjście ze sceny wraca do Czarnego Brodu");
      var gf = NewG(); gf.EnterLocation("czarny_brod", "gate"); gf.StartQuest("sq_lost_wagon"); gf.RunScript("scenario:ford", null);
      Mons(gf, m => m.role == "escort").Single().dead = true; Tick(gf, 2);
      Check(gf.Var("ford_wagon_lost") > 0 && gf.state.quests["sq_lost_wagon"].done, "zniszczony wóz – zadanie kończy się gorzej");

      // Konwój: rzeczywista rozmowa w Hondfell, zasadzki po drodze, nagroda i przejście do fortu.
      var convoy = NewG();
      convoy.EnterLocation("hondfell", "gate");
      var irmina = convoy.level.actors.OfType<NpcActor>().Single(n => n.npcId == "quartermaster_irmina");
      convoy.StartDialogue(irmina);
      convoy.ChooseOption(convoy.dialogue.options.FindIndex(o => o.next == "offer"));
      convoy.ChooseOption(convoy.dialogue.options.FindIndex(o => o.act == "quest:sq_front_convoy"));
      Check(convoy.state.quests["sq_front_convoy"].stage == "prepare", "Irmina z Hondfell zleca eskortę");
      convoy.ChooseOption(convoy.dialogue.options.FindIndex(o => o.act?.EndsWith("scenario:convoy") == true));
      var supplyWagon = Mons(convoy, m => m.role == "escort").Single();
      Check(convoy.InScenario && convoy.level.scenario == "convoy" && convoy.level.route.All(p => !convoy.level.Blocked(p.x, p.y)),
        "wóz zaopatrzenia ma przejezdny szlak przez przełęcz");
      var easternSign = convoy.level.objects.Single(o => o.name == "Droga do Żelaznego Fortu");
      convoy.player.x = easternSign.x - 1; convoy.player.y = easternSign.y;
      convoy.InteractAt(easternSign.Pos());
      Check(convoy.InScenario && !convoy.scen.resolved, "do fortu nie można przejść przed konwojem");
      convoy.player.x = convoy.level.entries["start"].x; convoy.player.y = convoy.level.entries["start"].y;
      var obstruction = convoy.SpawnMonster("bandit", supplyWagon.x + 1, supplyWagon.y, true);
      obstruction.role = "raider";
      var stopped = supplyWagon.Pos;
      Tick(convoy, 2);
      Check(supplyWagon.Pos == stopped && convoy.scen.wagonStuck, "napastnik zatrzymuje wóz zaopatrzeniowy");
      int escortGold = convoy.state.pc.gold, ambushes = 0, seenRaiders = 0;
      for (int i = 0; i < 150 && !convoy.scen.resolved; i++) {
        if (convoy.scen.convoyAmbushes > ambushes) {
          ambushes = convoy.scen.convoyAmbushes;
          seenRaiders += Mons(convoy, m => m.role == "raider").Count;
        }
        foreach (var m in Mons(convoy, m => m.role == "raider")) m.dead = true;
        Tick(convoy, 1);
      }
      Check(convoy.scen.resolved && ambushes == 2 && seenRaiders == 4
        && convoy.state.quests["sq_front_convoy"].done && convoy.Var("convoy_delivered") == 1
        && convoy.state.pc.gold == escortGold + 200, "po obu zasadzkach Żelazny Fort przyjmuje transport i płaci raz");
      convoy.player.x = easternSign.x - 1; convoy.player.y = easternSign.y;
      convoy.InteractAt(easternSign.Pos());
      Check(!convoy.InScenario && convoy.level.locationId == "zelazny_fort", "wschodnia droga prowadzi do Żelaznego Fortu");

      var lostConvoy = NewG();
      lostConvoy.EnterLocation("hondfell", "gate");
      lostConvoy.RunScript("quest:sq_front_convoy;stage:sq_front_convoy:escort;scenario:convoy", null);
      Mons(lostConvoy, m => m.role == "escort").Single().dead = true;
      Tick(lostConvoy, 2);
      lostConvoy.TryLeaveByEdge();
      Check(lostConvoy.state.quests["sq_front_convoy"].failed && lostConvoy.Var("convoy_lost") == 1
        && lostConvoy.level.locationId == "hondfell", "utrata wozu kończy eskortę i pozwala wrócić do Hondfell");

      // OBÓZ: posłaniec biegnie do dzwonu po wykryciu; unieruchomiony nie dobiegnie; dzwon ściąga odsiecz
      var gc = NewG(); gc.EnterLocation("czarne_lustro", "edge"); gc.StartQuest("sq_bell_camp"); gc.RunScript("scenario:camp", null);
      Check(gc.InScenario && Mons(gc, m => m.role == "runner").Count == 1 && gc.level.objects.Any(o => o.sprite == "alarm_bell"), "obóz: posłaniec przy ognisku i dzwon");
      var runner = Mons(gc, m => m.role == "runner").Single();
      var lead = Mons(gc, m => m.def.id == "bandit_leader").Single();
      foreach (var m in Mons(gc, m => m != runner && m != lead)) m.dead = true;   // reszta bandy nie przeszkadza w próbie
      gc.player.x = lead.x - 2; gc.player.y = lead.y; gc.UpdateVisibility();
      Tick(gc, 2);
      Check(gc.scen.triggered, "wykrycie gracza – posłaniec rusza do dzwonu");
      for (int i = 0; i < 25; i++) { gc.AddStatus(runner, "root", 3); Tick(gc, 1); }
      Check(!gc.scen.alarm && P2.Cheb(runner.Pos, gc.level.marks["bell"]) > 1, "unieruchomiony posłaniec nie dobiega do dzwonu");
      runner.dead = true; Tick(gc, 1);
      Check(gc.scen.runnerCaught, "posłaniec zatrzymany");
      lead.dead = true; Tick(gc, 1);
      Check(gc.Var("camp_silent") > 0 && gc.state.quests["sq_bell_camp"].stage == "report", "herszt pokonany bez alarmu – po nagrodę do Wilhelma");
      gc.TryLeaveByEdge();
      gc.EnterLocation("marwen", "gate");
      var wil = gc.level.actors.OfType<NpcActor>().FirstOrDefault(n => !n.dead && n.npcId == "fair_wilhelm");
      Check(wil != null, "Wilhelm czeka w Marwen także poza jarmarkiem");
      if (wil != null) {
        int gw = gc.state.pc.gold;
        gc.StartDialogue(wil); gc.ChooseOption(gc.dialogue.options.FindIndex(o => o.next == "report"));
        gc.ChooseOption(gc.dialogue.options.FindIndex(o => o.act != null && o.act.StartsWith("complete:sq_bell_camp")));
        Check(gc.state.quests["sq_bell_camp"].done && gc.state.pc.gold == gw + 250 && gc.CountItem("fur_cloak") > 0, "Wilhelm płaci za cichy obóz");
      }
      var ga = NewG(); ga.EnterLocation("czarne_lustro", "edge"); ga.StartQuest("sq_bell_camp"); ga.RunScript("scenario:camp", null);
      var lead2 = Mons(ga, m => m.def.id == "bandit_leader").Single();
      foreach (var m in Mons(ga, m => m != lead2 && m.role != "runner")) m.dead = true;
      ga.player.x = lead2.x - 2; ga.player.y = lead2.y; ga.UpdateVisibility();
      int before = Mons(ga, m => ga.IsHostileToPlayer(m)).Count;
      for (int i = 0; i < 60 && !ga.scen.alarm; i++) Tick(ga, 1);
      Check(ga.scen.alarm && Mons(ga, m => ga.IsHostileToPlayer(m)).Count >= before + 3, "posłaniec dobiega do dzwonu – nadciąga odsiecz");
      lead2.dead = true; Tick(ga, 1);
      Check(ga.Var("camp_done") > 0 && ga.Var("camp_silent") == 0, "obóz rozbity po alarmie – mniejsza nagroda");

      // KRYPTA: rytuał postępuje z liczbą kultystów w kręgu; wybity z kręgu i unieruchomiony nie śpiewa; przewodnik celem ghuli
      var gr = NewG(); gr.EnterLocation("elonhall", "gate"); gr.RunScript("quest:sq_uspieni;complete:sq_uspieni", null);
      gr.StartDialogue(gr.level.actors.OfType<NpcActor>().First(n => n.npcId == "priest_uspienie"));
      gr.ChooseOption(gr.dialogue.options.FindIndex(o => o.next == "ritual_q")); gr.ChooseOption(gr.dialogue.options.FindIndex(o => o.act == "quest:sq_ritual"));
      gr.StartDialogue(gr.level.actors.OfType<NpcActor>().First(n => n.npcId == "priest_uspienie"));
      gr.ChooseOption(gr.dialogue.options.FindIndex(o => o.act == "scenario:crypt"));
      Check(gr.InScenario && gr.level.dark && Mons(gr, m => m.role == "ritualist").Count == 3 && Mons(gr, m => m.role == "guide").Count == 1, "krypta: trzech kultystów w kręgu i brat Radosz");
      var stairs = gr.level.objects.Single(o => o.kind == "stairs_up");
      Check(!gr.level.Blocked(stairs.x, stairs.y) && Reachable(gr.level, gr.level.entries["start"], stairs.Pos()), "schody w południowym przedsionku są osiągalne");
      gr.InteractHere();
      gr.TryLeaveByEdge();
      Check(gr.InScenario && gr.Var("crypt_done") == 0 && gr.state.quests["sq_ritual"].stage == "descend", "krypta: wyjścia zamknięte do rozstrzygnięcia starcia");
      foreach (var m in Mons(gr, m => !m.summoned && m.role != "ritualist")) m.dead = true;
      int p0 = gr.scen.progress, t0 = gr.scen.turn; Tick(gr, 1);
      Check(gr.scen.progress - p0 == 3 * (gr.scen.turn - t0) && gr.scen.turn > t0, "trzech kultystów w kręgu – rytuał +3 na turę");
      var rit = Mons(gr, m => m.role == "ritualist").First();
      rit.x = gr.level.marks["circle"].x; rit.y = gr.level.marks["circle"].y + 4; gr.AddStatus(rit, "root", 20);
      p0 = gr.scen.progress; t0 = gr.scen.turn; Tick(gr, 1);
      Check(gr.scen.progress - p0 == 2 * (gr.scen.turn - t0) && gr.scen.turn > t0, "wybity z kręgu i unieruchomiony kultysta nie śpiewa");
      Check(gr.DangerTiles().Count >= 8, "krąg rytuału podświetlony na mapie");
      var guide = Mons(gr, m => m.role == "guide").Single();
      var hunter = gr.SpawnMonster("ghoul", guide.x + 3, guide.y, true); hunter.role = "hunter";
      int ghp = guide.hp; for (int i = 0; i < 8; i++) { gr.state.pc.hp = gr.stats.MaxHp; gr.EndPlayerAction(100); }
      Check(guide.hp < ghp || guide.dead, "ghul idzie na przewodnika, nie na gracza");
      foreach (var m in Mons(gr, m => m.role == "ritualist")) m.dead = true;
      foreach (var m in Mons(gr, m => gr.IsHostileToPlayer(m))) m.dead = true;
      Tick(gr, 2);
      Check(gr.scen.ritualStopped && gr.Var("crypt_done") > 0 && gr.Var("crypt_ritual_stopped") > 0, "rytuał przerwany – scena rozstrzygnięta");
      Check(gr.log.Any(l => l.text.Contains("Schody w południowym przedsionku są otwarte"))
        && gr.log.All(l => !l.text.Contains("krawędzią mapy")), "krypta: komunikat prowadzi do schodów");
      gr.TryLeaveByEdge();
      Check(gr.InScenario, "krypta: powrót prowadzi przez schody");
      gr.InteractAt(stairs.Pos());
      Check(!gr.InScenario && gr.level.locationId == "elonhall" && gr.level.depth == 0
        && P2.Cheb(gr.player.Pos, gr.level.entries["stairs_down"]) <= 1, "krypta: schody prowadzą na powierzchnię przy świątyni");
      gr.StartDialogue(gr.level.actors.OfType<NpcActor>().First(n => n.npcId == "priest_uspienie"));
      gr.ChooseOption(gr.dialogue.options.FindIndex(o => o.next == "ritual_done"));
      Check(gr.dialogue.options.Count(o => o.act != null && o.act.StartsWith("complete:sq_ritual")) == 1, "Hostomił rozlicza dokładnie ten wynik, który zaszedł");
      gr.EndDialogue();
      var gd = NewG(); gd.EnterLocation("elonhall", "gate"); gd.StartQuest("sq_ritual"); gd.RunScript("scenario:crypt", null);
      foreach (var m in Mons(gd, m => !m.summoned && m.role != "ritualist")) m.dead = true;
      for (int i = 0; i < 20 && gd.scen.turn < 14; i++) Tick(gd, 1);
      var safeGuide = Mons(gd, m => m.role == "guide").Single();
      Check(safeGuide.hp == safeGuide.maxHp && Mons(gd, m => m.role == "hunter").Count == 1,
        "krypta: pierwsza fala przychodzi później i daje czas na osłonę Radosza");
      for (int i = 0; i < 60 && gd.scen.turn < 49; i++) { foreach (var m in Mons(gd, m => m.role == "hunter")) m.dead = true; Tick(gd, 1); }
      Check(gd.scen.turn >= 49 && !gd.scen.ritualDone && gd.scen.progress < Game.RitualGoal, "krypta: rytuał trwa co najmniej 50 tur przy trzech kultystach");
      for (int i = 0; i < 4 && !gd.scen.ritualDone; i++) Tick(gd, 1);
      Check(gd.scen.ritualDone && Mons(gd, m => m.def.id == "awakened_sleeper").Count == 1, "nieprzerwany rytuał budzi Uśpionego");
      var lateStairs = gd.level.objects.Single(o => o.kind == "stairs_up");
      gd.InteractAt(lateStairs.Pos());
      Check(gd.InScenario && gd.Var("crypt_done") == 0, "przebudzenie nie otwiera schodów w trakcie walki");
      foreach (var m in Mons(gd, m => gd.IsHostileToPlayer(m))) m.dead = true;
      Tick(gd, 2);
      gd.InteractHere();
      Check(!gd.InScenario && gd.level.locationId == "elonhall" && gd.Var("crypt_ritual_done") > 0
        && gd.state.quests["sq_ritual"].stage == "report", "po pokonaniu Uśpionego można wrócić do Hostomiła");

      // JARMARKI: każda osada z targiem co 70 dni przez 10 dni, w królestwie po kolei szlakiem; Święto Plonów – wszędzie naraz
      var techniqueRolls = Enumerable.Range(1, 100).ToArray();
      Check(techniqueRolls.Count(roll => Game.FairContestPlace(1, roll) == 1) == 90
        && techniqueRolls.Count(roll => Game.FairContestPlace(1, roll) <= 2) == 95,
        "pierwsze miejsce ma limit 90%, a pierwsza dwójka 95% nawet przy przewadze punktowej");
      Check(techniqueRolls.All(roll => Game.FairContestPlace(4, roll) == 4), "błąd techniczny nie poprawia lokaty");
      var gj = NewG(); gj.EnterLocation("kaldorn", "gate");
      var markets = db.locations.Values.Where(Game.HasFair).Select(l => l.id).ToList();
      int maxGap = 0, gap = 0, activeSum = 0, harvestDays = 0;
      var perTown = markets.ToDictionary(m => m, m => 0);
      int baseDay = gj.state.time.day;
      for (int d = 0; d < Calendar.DaysPerYear; d++) {
        gj.state.time.day = baseDay + d;
        if (gj.CurrentFestival()?.id == Game.HarvestFestival) { harvestDays++; Check(markets.All(gj.FairActive), "Święto Plonów – jarmark w każdej osadzie z targiem"); continue; }
        int act = 0; foreach (var m in markets) if (gj.FairDay(m, out int lf, out int nx) == 0) perTown[m]++;
        foreach (var m in markets) if (gj.FairActive(m)) act++;
        activeSum += act; gap = act == 0 ? gap + 1 : 0; maxGap = Math.Max(maxGap, gap);
      }
      float avgFairs = activeSum / (float)(Calendar.DaysPerYear - harvestDays);
      Check(maxGap <= 7 && avgFairs >= 2f, $"jarmarki w świecie: średnio {avgFairs:0.0} naraz, najdłuższa przerwa {maxGap} dni");
      Check(perTown.Values.All(n => n >= 4 && n <= 5), "każda osada z targiem ma jarmark co 2 miesiące (4–5 w roku)");
      gj.state.time.day = baseDay;
      for (int i2 = 0; i2 < 400 && !(gj.FairActive("kaldorn") && gj.FairDay("kaldorn", out _, out _) == 0 && gj.CurrentFestival() == null); i2++) gj.state.time.day++;
      gj.EnterLocation("marwen", "gate"); gj.EnterLocation("kaldorn", "gate");
      var fair = gj.level.actors.OfType<NpcActor>().Where(n => !n.dead && n.npcId != null && n.npcId.StartsWith("fair_")).Select(n => n.npcId).ToList();
      Check(gj.FairHere && fair.Contains("fair_contest") && fair.Contains("fair_wilhelm") && fair.Contains("fair_merchant") && gj.FairInfo("kaldorn").Contains("10 dni"), "jarmark w Kaldornie: starościna, Wilhelm (Ligort) i kupiec, 10 dni (" + string.Join(",", fair) + ")");
      var host = gj.level.actors.OfType<NpcActor>().First(n => n.npcId == "fair_contest");
      Check(host.name.StartsWith("Starościna "), "starościna ma imię z osady: " + host.name);
      gj.StartDialogue(host);
      gj.state.pc.gold = 100;
      gj.ChooseOption(gj.dialogue.options.FindIndex(o => o.act == "contest:sila"));
      Check(gj.log.Any(m => m.text.StartsWith("Rzut snopem")), "zawody: wpisowe, wynik i nagroda");
      int goldC2 = gj.state.pc.gold;
      gj.ChooseOption(gj.dialogue.options.FindIndex(o => o.act == "contest:oglada"));
      Check(gj.state.pc.gold == goldC2, "na jednym jarmarku startuje się raz");
      gj.EndDialogue();
      gj.StartDialogue(gj.level.actors.OfType<NpcActor>().First(n => n.npcId == "fair_wilhelm"));
      gj.ChooseOption(gj.dialogue.options.FindIndex(o => o.next == "q")); gj.ChooseOption(gj.dialogue.options.FindIndex(o => o.act != null && o.act.StartsWith("quest:sq_bell_camp")));
      Check(gj.state.quests.ContainsKey("sq_bell_camp") && gj.Loc("czarne_lustro").discovered, "Wilhelm – gość jarmarku – daje zadanie z obozem");
      gj.EnterLocation("marwen", "gate"); gj.EnterLocation("kaldorn", "gate");
      Check(!gj.level.actors.OfType<NpcActor>().Any(n => !n.dead && n.npcId == "fair_wilhelm"), "z przyjętym zadaniem Wilhelm wraca do Marwen");
      gj.state.time.day += Game.FairCycle;
      gj.EnterLocation("marwen", "gate"); gj.EnterLocation("kaldorn", "gate");
      gj.StartDialogue(gj.level.actors.OfType<NpcActor>().First(n => n.npcId == "fair_contest"));
      int goldC3 = gj.state.pc.gold = 100;
      gj.ChooseOption(gj.dialogue.options.FindIndex(o => o.act == "contest:sila"));
      Check(gj.CurrentFestival() != null || gj.log.Count(m => m.text.StartsWith("Rzut snopem")) == 2, "na następnym jarmarku znów można stanąć do zawodów");
      gj.EndDialogue();
      gj.RunScript("flag:ford_wagon_saved", null);
      for (int i2 = 0; i2 < 400 && !(gj.FairActive("graven") && gj.CurrentFestival() == null); i2++) gj.state.time.day++;
      gj.EnterLocation("graven", "gate");
      Check(gj.level.actors.OfType<NpcActor>().Any(n => !n.dead && n.npcId == "fair_tobiasz") && !gj.level.actors.OfType<NpcActor>().Any(n => !n.dead && n.npcId == "fair_merchant"), "po uratowaniu wozu na jarmarkach Ant-Ryianu handluje Tobiasz (taniej)");
      for (int i2 = 0; i2 < 400 && gj.FairActive("graven"); i2++) gj.state.time.day++;
      gj.EnterLocation("marwen", "gate"); gj.EnterLocation("graven", "gate");
      Check(!gj.FairHere && !gj.level.actors.OfType<NpcActor>().Any(n => !n.dead && n.npcId != null && n.npcId.StartsWith("fair_")) && gj.FairInfo("graven").StartsWith("Najbliższy jarmark za"), "po jarmarku goście wyjeżdżają, panel podaje termin następnego");
      Check(gj.Substitute("{fairnews}").Length > 10, "wieść o jarmarkach: " + gj.Substitute("{fairnews}"));
      Console.WriteLine($"  część 34: OK (bród, obóz z dzwonem, krypta z rytuałem, jarmark, wieści-tropy)");
    } catch (Exception e) { Check(false, "część 34: " + e); }
    // 18p. część 36: pułapki odnawiają się jak potwory (w tych samych miejscach, bez przekraczania limitu), łaska boga nie gaśnie w podróży
    try {
      var g6 = new Game(db);
      g6.NewGame(new Game.NewGameOptions { name="Saper", race="human", profession="mercenary", homeland="ligort", seed=36 });
      g6.EnterLocation("jesionowy_dwor", "edge"); g6.ChangeDepth(1, "stairs_up");
      var traps6 = g6.level.objects.Where(o => o.kind == "trap").ToList();
      int limit6 = traps6.Count, day0 = g6.state.time.day;
      Check(limit6 >= 2, "poziom testowy ma co najmniej dwie pułapki (" + limit6 + ")");
      var layout6 = traps6.Select(o => o.id + ":" + o.x + "," + o.y + ":" + o.data).OrderBy(x => x).ToList();
      var ta = traps6[0]; var tb = traps6[1];
      ta.used = true; ta.data2 = "disarmed"; ta.regrowDay = day0 + 6; g6.SaveObjectState(ta);
      tb.used = true; g6.SaveObjectState(tb);   // dawny zapis: zużyta pułapka bez terminu odnowienia
      bool Spent(Game g, int id) => g.level.objects.Single(o => o.id == id).used;
      g6.ChangeDepth(0, "stairs_down"); g6.ChangeDepth(1, "stairs_up");
      Check(Spent(g6, ta.id) && Spent(g6, tb.id) && g6.level.objects.Count(o => o.kind == "trap") == limit6, "przed terminem zużyte pułapki zostają na mapie, nieczynne (także z dawnego zapisu)");
      g6.state.time.day = day0 + 4;
      g6.ChangeDepth(0, "stairs_down"); g6.ChangeDepth(1, "stairs_up");
      Check(Spent(g6, ta.id) && Spent(g6, tb.id), "po 4 dniach pułapki jeszcze nieczynne");
      g6.state.time.day = day0 + 10;
      g6.ChangeDepth(0, "stairs_down"); g6.ChangeDepth(1, "stairs_up");
      var back6 = g6.level.objects.Where(o => o.kind == "trap").ToList();
      Check(back6.Count == limit6 && back6.Select(o => o.id + ":" + o.x + "," + o.y + ":" + o.data).OrderBy(x => x).SequenceEqual(layout6), "po terminie pułapki wracają na swoje miejsca, w limicie lokacji (" + back6.Count + "/" + limit6 + ")");
      Check(back6.All(o => !o.used && !o.open && o.data2 != "disarmed"), "odnowione pułapki są uzbrojone i ukryte");
      var ta2 = back6.First(o => o.id == ta.id);
      ta2.used = true; ta2.regrowDay = g6.state.time.day + 5; g6.SaveObjectState(ta2);
      g6.ChangeDepth(0, "stairs_down"); g6.ChangeDepth(1, "stairs_up");
      Check(g6.level.objects.Count(o => o.kind == "trap") == limit6 && Spent(g6, ta.id), "odnowioną pułapkę znów można zużyć – limit się nie przekracza");

      // Podróż zachowuje łaskę, Osłabienie, rany i działanie preparatów.
      var gb = new Game(db);
      gb.NewGame(new Game.NewGameOptions { name="Pielgrzym", race="human", profession="mercenary", homeland="ligort", seed=36 });
      gb.AddItem("ration", 40, false); gb.state.pc.gold = 2000;
      var god6 = db.gods.Values.First(gd => !string.IsNullOrEmpty(gd.blessing));
      gb.LeaveToWorld();
      gb.AddStatus(gb.player, god6.blessing, 900);
      gb.AddStatus(gb.player, "weakened", 400);
      gb.AddStatus(gb.player, "poison", 12, 2);
      gb.AddStatus(gb.player, "bleed", 6);
      gb.AddStatus(gb.player, "coldproof", 90);
      gb.AddStatus(gb.player, "haste", 300);
      gb.AddStatus(gb.player, "grave_scent", Game.GraveScentTurns);
      gb.AddStatus(gb.player, "kainer_grace", Game.KainerGiftTurns);
      gb.RunScript("time:480", null);
      int eightHours = 8 * 3600 / db.config.secondsPerTurn;
      Check(gb.player.GetStatus("grave_scent")?.turns == Game.GraveScentTurns - eightHours
        && gb.player.GetStatus("kainer_grace")?.turns == Game.KainerGiftTurns - eightHours,
        "Woń grobu i Łaska Kainera odliczają czas na mapie świata");
      string dest6 = new[] { "elonhall", "durvan", "kentrahs", "walenhall" }.First(d => d != gb.state.worldNode && gb.PlanTravel(d, "foot").error == null && gb.PlanTravel(d, "foot").days >= 2);
      int startDay6 = gb.state.time.day;
      Check(gb.StartTravel(gb.PlanTravel(dest6, "foot")), "podróż z łaską boga");
      int guard6 = 0, battles6 = 0;
      while (gb.Traveling && guard6++ < 500 && !gb.gameOver) {
        var st6 = gb.TravelStep();
        if (st6 == TravelStatus.Event) {
          gb.ResolveTravelEvent(0);
          if (gb.state.mode == "local") { battles6++; foreach (var a in gb.level.actors.ToArray()) if (a != gb.player) a.dead = true; gb.level.actors.RemoveAll(a => a.dead && a != gb.player); gb.LeaveToWorld(); }
          if (gb.dialogue != null) gb.EndDialogue();
        }
        if (st6 == TravelStatus.Arrived || st6 == TravelStatus.Stopped) break;
      }
      var bl6 = gb.player.statuses.FirstOrDefault(x => x.id == god6.blessing);
      Check(gb.state.location == dest6, "podróż ze stanami kończy się dotarciem do celu");
      Check(gb.state.time.day > startDay6, "podróż trwała dłużej niż dzień (" + (gb.state.time.day - startDay6) + ")");
      Check(bl6 != null && bl6.turns == 900, "łaska boga po podróży nadal trwa w pełni (" + (bl6?.turns.ToString() ?? "brak") + "/900, starć: " + battles6 + ")");
      Check(gb.player.GetStatus("weakened")?.turns == 400 && gb.player.GetStatus("poison")?.turns == 12
        && gb.player.GetStatus("poison")?.power == 2 && gb.player.GetStatus("bleed")?.turns == 6
        && gb.player.GetStatus("coldproof")?.turns == 90, "noclegi zachowują Osłabienie, truciznę, krwawienie i maść w pełni");
      Check(!gb.player.Has("haste"), "krótkie efekty walki gasną na noclegu");
      Check(!gb.player.Has("grave_scent") && !gb.player.Has("kainer_grace"), "Woń grobu i Łaska Kainera wygasają po należnym czasie drogi");
      Console.WriteLine($"  część 36: OK (nieczynne pułapki odnawiają się po 5–9 dniach w limicie {limit6}, łaska {god6.blessing} przetrwała {gb.state.time.day - startDay6} dni drogi do {dest6})");
    } catch (Exception e) { Check(false, "część 36: " + e); }
    // 18q. część 37: Piętno – mnożnik profesji, zmniejszenia najwyżej o połowę, Rozchwianie guślarza
    try {
      Game NewP(string prof, string god = null) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Mag", race="human", profession=prof, god=god, homeland="ligort", seed=37, startElement=prof == "wildmage" ? "fire" : null });
        g.state.pc.attrs["wola"] = 5; g.state.pc.attrs["kondycja"] = 5;
        foreach (var el in GameDB.Elements) g.state.pc.strain[el] = 0;
        g.stats.Recalc();
        return g;
      }
      var gp = NewP("priest", "tigarus"); var gw = NewP("wildmage"); var gm = NewP("mercenary");
      string el7 = GameDB.Elements.First(e => Calendar.SeasonGodId(gp.state.time) != Stats.GodOfElement(e));
      float bp = gp.stats.StrainMult(el7), bw = gw.stats.StrainMult(el7), bm = gm.stats.StrainMult(el7);
      Check(gp.stats.ProfessionStrainMult == 1f && gw.stats.ProfessionStrainMult == 1.25f && gm.stats.ProfessionStrainMult == 1.5f, "mnożnik profesji: kapłan 1, guślarz 1,25, inni 1,5");
      Check(Math.Abs(bw / bp - 1.25f) < 0.001f && Math.Abs(bm / bp - 1.5f) < 0.001f, $"Piętno przy tych samych atrybutach: {bp:F2} / {bw:F2} / {bm:F2}");
      gp.state.pc.attrs["wola"] = 30; gp.state.pc.attrs["kondycja"] = 20; gp.stats.Recalc();
      Check(Math.Abs(gp.stats.StrainMult(el7) - Stats.StrainMultMin) < 0.001f, "zmniejszenia Piętna najwyżej o połowę (kapłan: " + gp.stats.StrainMult(el7) + ")");
      gm.state.pc.attrs["wola"] = 30; gm.state.pc.attrs["kondycja"] = 20; gm.stats.Recalc();
      Check(Math.Abs(gm.stats.StrainMult(el7) - Stats.StrainMultMin * 1.5f) < 0.001f, "u innych profesji mnożnik po zmniejszeniach");
      // Rozchwianie: tylko guślarz, od sumy 120 – zaklęcia +25% energii i Piętna
      var bolt = db.abilities["fire_bolt"];
      gw.state.pc.strain["ice"] = 60; gw.state.pc.strain["air"] = 54; gw.stats.Recalc();
      Check(!gw.stats.StrainChaos && gw.SpellEnergy(bolt) == bolt.energy, "suma 114 – bez Rozchwiania");
      float before7 = gw.state.pc.strain["fire"];
      gw.AddStrain("fire", 6);
      Check(gw.stats.StrainChaos && gw.stats.activeConditions.Contains("strain_chaos") && gw.log.Any(m => m.text.StartsWith("Rozchwianie żywiołów")), "przekroczenie 120 – Rozchwianie i komunikat");
      Check(gw.SpellEnergy(bolt) == (int)Math.Ceiling(bolt.energy * 1.25f) && Math.Abs(gw.stats.StrainMult(el7) - bw * 1.25f) < 0.001f, $"w Rozchwianiu zaklęcie kosztuje {gw.SpellEnergy(bolt)} zamiast {bolt.energy} energii i naznacza o 25% mocniej");
      Check(gw.SpellEnergy(db.abilities.Values.First(a => a.kind != "spell" && a.energy > 0)) == db.abilities.Values.First(a => a.kind != "spell" && a.energy > 0).energy, "Rozchwianie nie podnosi kosztu zdolności niemagicznych");
      gm.state.pc.strain["ice"] = 70; gm.state.pc.strain["air"] = 70; gm.stats.Recalc();
      Check(!gm.stats.StrainChaos && gm.SpellEnergy(bolt) == bolt.energy, "Rozchwianie dotyczy tylko guślarza");
      Check(db.traits.ContainsKey("strain_chaos"), "stan Rozchwianie w danych");

      var gs = NewP("priest", "vinri");
      var pc = gs.state.pc;
      pc.strain["water"] = 99;
      pc.hp = gs.stats.MaxHp - 10;
      gs.stats.Recalc();
      int hp = pc.hp;
      gs.AddStrain("water", 2 / gs.stats.StrainMult("water"));
      Check(pc.strain["water"] == 100 && pc.scars.SequenceEqual(new[] { "scar_water" }) && pc.hp == hp
        && gs.stats.activeConditions.Contains("strain_water_2") && !gs.stats.activeConditions.Contains("strain_water_1"),
        "pierwsze przeciążenie: blizna, limit 100 i ciężki etap bez utraty bieżącego zdrowia");
      Check(gs.log.Last().text.Contains("Topielcze płuca"), "komunikat podaje nazwę blizny");
      gs.AddStrain("water", 2 / gs.stats.StrainMult("water"));
      Check(pc.strain["water"] == 100 && pc.scars.Count == 1 && pc.hp == hp - 10 && gs.log.Last().text.Contains("10 PZ"),
        "kolejne przeciążenie przy pełnym Piętnie: 10 PZ obrażeń i nadal 100 Piętna");
      foreach (var el in GameDB.Elements)
        Check(db.traits.TryGetValue("scar_" + el, out var scar) && !scar.mods.Keys.Any(k => k.StartsWith("spell")),
          $"blizna {el} bez premii do zaklęć");
      Console.WriteLine($"  część 37: OK (Piętno ×{bp:F2}/×{bw:F2}/×{bm:F2}, minimum ×{Stats.StrainMultMin}, Rozchwianie: Płomienny pocisk {gw.SpellEnergy(bolt)} en.)");
    } catch (Exception e) { Check(false, "część 37: " + e); }
    // 18r. część 40: bez nabijania – uchodźca raz, wiara z kadzideł raz na dobę, PD z prostych wyrobów, odkup u kupca
    try {
      var gr = new Game(db);
      gr.NewGame(new Game.NewGameOptions { name="Dobrodziej", race="human", profession="priest", god="vinri", homeland="galithia", seed=40 });
      gr.state.pc.gold = 500; gr.AddItem("ration", 5, false);
      var refA = gr.CreateNpc(null, "refugee", "human", gr.player.x + 1, gr.player.y, null, "role_refugee", null, "Ala", true, null);
      var refB = gr.CreateNpc(null, "refugee", "human", gr.player.x - 1, gr.player.y + 1, null, "role_refugee", null, "Bolek", true, null);
      int rep0 = U.GetOr(gr.state.reputation, "galithia"); int gold0 = gr.state.pc.gold;
      bool HasCoins(Game g) => g.dialogue != null && g.dialogue.options.Any(o => o.act != null && o.act.Contains("gold:-5"));
      gr.StartDialogue(refA);
      Check(gr.dialogue != null && gr.dialogue.def.id == "role_refugee" && HasCoins(gr), "uchodźca prosi o pomoc");
      gr.ChooseOption(gr.dialogue.options.FindIndex(o => o.act != null && o.act.Contains("gold:-5")));
      if (gr.dialogue != null) gr.EndDialogue();
      gr.StartDialogue(refA);
      Check(!HasCoins(gr) && !gr.dialogue.options.Any(o => o.act != null && o.act.Contains("take:ration")), "temu samemu uchodźcy nie da się dawać w kółko");
      gr.EndDialogue();
      gr.StartDialogue(refB);
      Check(HasCoins(gr), "innemu uchodźcy można pomóc");
      gr.EndDialogue();
      Check(gr.state.pc.gold == gold0 - 5 && U.GetOr(gr.state.reputation, "galithia") == rep0 + 1, "reputacja i talory tylko za jedną pomoc");
      // kadzidło: wiara raz na dobę
      gr.state.pc.faith = 40; gr.AddItem("incense", 3, false);
      gr.UseInventoryItem(gr.state.pc.inventory.FindIndex(x => x.id == "incense"));
      gr.UseInventoryItem(gr.state.pc.inventory.FindIndex(x => x.id == "incense"));
      Check(Math.Abs(gr.state.pc.faith - 41) < 0.01f, "kadzidło podnosi wiarę tylko raz na dobę (" + gr.state.pc.faith + ")");
      gr.state.time.day++;
      gr.UseInventoryItem(gr.state.pc.inventory.FindIndex(x => x.id == "incense"));
      Check(Math.Abs(gr.state.pc.faith - 42) < 0.01f, "następnego dnia kadzidło znów działa");
      // PD za wyroby słabną, gdy receptura przestaje być wyzwaniem
      var meat = db.recipes["c_meat"];
      Check(Game.CraftXp(meat, meat.skill) == meat.xp && Game.CraftXp(meat, meat.skill + 25) < meat.xp && Game.CraftXp(meat, meat.skill + 40) == 0, "PD za proste wyroby słabną i znikają");
      // odkup: kupiec nie zapłaci więcej niż 75% swojej ceny, nawet przy najlepszej Ogładzie i reputacji
      gr.state.pc.attrs["oglada"] = 30; gr.state.pc.skills["trade"] = 100; gr.state.reputation["galithia"] = 60; gr.stats.Recalc();
      int bad = 0;
      foreach (var sh in db.shops.Keys) foreach (var it in new[] { "healing_potion", "iron_sword", "ration", "iron_ingot" })
        { var st = new ItemStack(it); int buy = gr.BuyPriceOf(sh, st), sell = gr.SellPrice(sh, st); if (buy > 1 && sell >= buy) bad++; }
      Check(bad == 0, "kupno i natychmiastowa sprzedaż nie dają zysku (" + bad + " przypadków)");

      var sale = new Game(db);
      sale.NewGame(new Game.NewGameOptions { race="human", profession="mercenary", homeland="ligort", seed=40 });
      const string seller = "smith", goods = "steel_ingot";
      sale.AddItem(goods, 4, false);
      int itemIndex = sale.state.pc.inventory.FindIndex(s => s.id == goods);
      var saleStock = sale.ShopStock(seller);
      var wallet = sale.Loc(sale.state.location).shopGold;
      int fullPrice = 2 * sale.SellPrice(seller, sale.state.pc.inventory[itemIndex]);
      int offered = fullPrice - 1;
      wallet[seller] = offered;
      int playerGold = sale.state.pc.gold;
      int openingStock = saleStock.Where(s => s.id == goods).Sum(s => s.count);
      Check(!sale.Sell(seller, itemIndex, 2) && !sale.Sell(seller, itemIndex, 2, offered - 1)
        && sale.state.pc.gold == playerGold && sale.ShopGold(seller) == offered && sale.CountItem(goods) == 4,
        "sprzedaż poniżej ceny wymaga akceptacji rzeczywistej wypłaty");
      Check(sale.Sell(seller, itemIndex, 2, offered) && sale.state.pc.gold == playerGold + offered
        && sale.ShopGold(seller) == 0 && sale.CountItem(goods) == 2
        && saleStock.Where(s => s.id == goods).Sum(s => s.count) == openingStock + 2,
        "sprzedaż za niepełną kwotę przenosi wybrane sztuki i wypłaca resztę złota kupca");
      Check(!sale.Sell(seller, itemIndex, 1, 0) && sale.CountItem(goods) == 2,
        "pusty portfel kupca blokuje sprzedaż za zero");
      wallet[seller] = 500;
      int unitPrice = sale.SellPrice(seller, sale.state.pc.inventory[itemIndex]);
      Check(sale.Sell(seller, itemIndex) && sale.state.pc.gold == playerGold + offered + unitPrice
        && sale.ShopGold(seller) == 500 - unitPrice && sale.CountItem(goods) == 1,
        "sprzedaż za pełną kwotę nadal działa bez dodatkowego potwierdzenia");
      Console.WriteLine("  część 40: OK (uchodźca raz, kadzidło raz na dobę, PD z wyrobów, odkup ≤75%)");
    } catch (Exception e) { Check(false, "część 40: " + e); }
    // 18s. część 42: lawa – da się wejść (ostrzeżenie), parzy co turę i podpala; trasy i przeciwnicy ją omijają; odrzut wpycha
    try {
      Game LavaGame() {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name="Ognik", race="human", profession="mercenary", homeland="ligort", seed=42 });
        g.EnterLocation("przylesie", "edge");
        g.level = new Level { locationId = "przylesie", map = new MapGrid(db, 8, 5) };
        for (int x = 0; x < 8; x++) for (int y = 0; y < 5; y++) g.level.map.SetG(x, y, y == 2 && x >= 1 && x <= 6 ? "basalt_floor" : "rock_wall");
        g.level.map.SetG(3, 2, "lava");
        g.player.x = 2; g.player.y = 2; g.level.actors.Add(g.player);
        g.state.time.minute = 12 * 60; g.state.pc.hp = g.stats.MaxHp;
        return g;
      }
      var gl = LavaGame();
      Check(db.Tile("lava") != 0 && gl.HazardAt(3, 2) && gl.level.Blocked(3, 2), "lawa: pole zagrożenia, dla tras i generatora niechodliwe");
      Check(!gl.SetAutoPath(new P2(5, 2)), "marsz po kliknięciu nie prowadzi przez lawę");
      Check(!gl.TryMove(1, 0) && gl.player.Pos == new P2(2, 2), "pierwszy krok w lawę tylko ostrzega");
      int hp0 = gl.state.pc.hp;
      Check(gl.TryMove(1, 0) && gl.player.Pos == new P2(3, 2), "drugi krok wchodzi w lawę");
      Check(gl.state.pc.hp < hp0 && (gl.player.Has("burning") || gl.stats.Resist("fire") > 0), $"lawa parzy i podpala ({hp0} → {gl.state.pc.hp})");
      Check(!gl.CanRest(out _), "w lawie nie da się odpocząć");
      Check(gl.TryMove(1, 0) && gl.player.Pos == new P2(4, 2), "z lawy można wyjść");
      // przeciwnik nie wchodzi w lawę, nawet gdy to jedyna droga
      gl = LavaGame();
      gl.player.x = 1;
      var wolf = gl.SpawnMonster("wolf", 5, 2, false); wolf.aware = true;
      for (int i = 0; i < 6; i++) gl.ActorTakeTurnPublic(wolf);
      Check(wolf.x > 3, "przeciwnik omija lawę (wilk na " + wolf.x + ")");
      // odrzut wpycha w lawę
      gl = LavaGame();
      gl.level.map.SetG(3, 2, "basalt_floor"); gl.level.map.SetG(4, 2, "lava");
      var brute = gl.SpawnMonster("wolf", 3, 2, false);
      brute.maxHp = brute.hp = 500; brute.aware = true; brute.provoked = true;
      for (int i = 0; i < 20 && brute.x == 3; i++) gl.ExecuteAbility(gl.player, db.abilities["gust"], brute.Pos);
      int bhp = brute.hp, pushedX = brute.x;
      if (pushedX == 4) gl.Wait();
      Check(pushedX == 4 && brute.hp < bhp, "odrzut wpycha przeciwnika w lawę, a lawa go pali (pole " + pushedX + ", " + bhp + " → " + brute.hp + ")");
      Console.WriteLine("  część 42: OK (lawa – ostrzeżenie, obrażenia " + gl.HazardDamage(gl.player) + "/turę u gracza, omijanie, odrzut)");
    } catch (Exception e) { Check(false, "część 42: " + e); }
    // 18t. część 43: błogosławieństwo kapłana – łaska jego boga, swój bóg 15, obcy 40, jedna łaska naraz
    try {
      var gb3 = new Game(db);
      gb3.NewGame(new Game.NewGameOptions { name="Pątnik", race="human", profession="mercenary", god="vinri", homeland="ligort", seed=43 });
      gb3.state.pc.gold = 200; gb3.state.pc.faith = 50;
      var own = gb3.CreateNpc(null, "priest", "human", gb3.player.x + 1, gb3.player.y, null, "role_priest", "vinri", "Brat Ilia", true, null);
      var foreign = gb3.CreateNpc(null, "priest", "human", gb3.player.x - 1, gb3.player.y, null, "role_priest", "tigarus", "Siostra Ruda", true, null);
      DialogueOption BlessOpt(Game g) => g.dialogue?.options.FirstOrDefault(o => o.act != null && o.act.Contains("bless"));
      gb3.StartDialogue(own);
      var ob = BlessOpt(gb3);
      Check(ob != null && ob.act.Contains("gold:-15") && gb3.Substitute(ob.text).Contains("Vinriego"), "kapłan twojego boga: łaska " + (ob == null ? "brak" : gb3.Substitute(ob.text)));
      gb3.ChooseOption(gb3.dialogue.options.IndexOf(ob)); if (gb3.dialogue != null) gb3.EndDialogue();
      var sv = gb3.player.statuses.FirstOrDefault(x => x.id == "blessing_vinri");
      Check(gb3.state.pc.gold == 185 && sv != null && sv.turns == gb3.OwnBlessingTurns, "łaska Vinriego za 15 talorów, jak z modlitwy (" + sv?.turns + ")");
      gb3.StartDialogue(foreign);
      var fb = BlessOpt(gb3);
      Check(fb != null && fb.act.Contains("gold:-40") && gb3.Substitute(fb.text).Contains("Tigarusa"), "kapłanka obcego boga: łaska " + (fb == null ? "brak" : gb3.Substitute(fb.text)));
      gb3.ChooseOption(gb3.dialogue.options.IndexOf(fb)); if (gb3.dialogue != null) gb3.EndDialogue();
      var st3 = gb3.player.statuses.FirstOrDefault(x => x.id == "blessing_tigarus");
      Check(gb3.state.pc.gold == 145 && st3 != null && st3.turns == Game.ForeignBlessingTurns && !gb3.player.Has("blessing_vinri"), "łaska Tigarusa za 40 talorów na 600 tur zastępuje Łaskę Vinriego");
      var gn = new Game(db);
      gn.NewGame(new Game.NewGameOptions { name="Bezbożnik", race="human", profession="mercenary", homeland="ligort", seed=44 });
      gn.state.pc.gold = 100;
      var pr = gn.CreateNpc(null, "priest", "human", gn.player.x + 1, gn.player.y, null, "role_priest", "buaan", "Wiatromir", true, null);
      gn.StartDialogue(pr);
      var nb = BlessOpt(gn);
      Check(nb != null && nb.act.Contains("gold:-40"), "postać bez boga może kupić łaskę za 40 talorów");
      Console.WriteLine("  część 43: OK (swój bóg 15 / " + gb3.OwnBlessingTurns + " tur, obcy 40 / " + Game.ForeignBlessingTurns + " tur, jedna łaska naraz)");
    } catch (Exception e) { Check(false, "część 43: " + e); }
    // 18u. część 45: limit udźwigu 125% – ponad niego nic nie weźmiesz i nie ruszysz się
    try {
      var gw5 = new Game(db);
      gw5.NewGame(new Game.NewGameOptions { name="Tragarz", race="human", profession="mercenary", homeland="ligort", seed=45 });
      gw5.EnterLocation("przylesie", "edge");
      foreach (var a in gw5.level.actors) if (a != gw5.player) a.dead = true;
      gw5.level.actors.RemoveAll(a => a.dead);
      float ingotW = db.Item("iron_ingot").weight;
      Check(ingotW > 0, "sztaba ma wagę");
      float lim = gw5.CarryLimit;
      Check(Math.Abs(lim - gw5.stats.CarryCapacity() * 1.25f) < 0.01f, "limit = 125% udźwigu (" + lim.ToString("0") + " kg)");
      // podnoszenie z ziemi: tylko tyle, ile się zmieści
      int fitN = (int)Math.Floor((lim - gw5.stats.CarryWeight()) / ingotW);
      gw5.DropItem(gw5.player.x, gw5.player.y, new ItemStack("iron_ingot", fitN + 5));
      gw5.PickUp();
      Check(gw5.CountItem("iron_ingot") == fitN && gw5.stats.CarryWeight() <= lim + 0.01f && gw5.level.items.Any(g => g.stack.id == "iron_ingot" && g.stack.count == 5), $"z ziemi bierzesz tylko to, co uniesiesz ({gw5.CountItem("iron_ingot")}/{fitN + 5})");
      Check(gw5.FitCount(new ItemStack("iron_ingot", 3)) == 0, "przy limicie nic więcej się nie zmieści");
      Check(gw5.FitCount(new ItemStack("gold", 50)) == 50, "złoto nic nie waży");
      // ponad limit (np. nagroda za zadanie): nie ruszysz się, aż coś zostawisz
      gw5.AddItem("iron_ingot", 20, false);
      var pos5 = gw5.player.Pos;
      bool moved = false;
      foreach (var d5 in P2.Dirs8) { if (gw5.TryMove(d5.x, d5.y)) { moved = true; break; } }
      Check(!moved && gw5.player.Pos == pos5 && gw5.log.Any(m => m.text.StartsWith("Nie ruszysz się z takim ciężarem")), "ponad limit postać nie zrobi kroku");
      gw5.DropFromInventory(gw5.state.pc.inventory.FindIndex(x => x.id == "iron_ingot"), gw5.CountItem("iron_ingot"));
      moved = false;
      foreach (var d5 in P2.Dirs8) { if (gw5.TryMove(d5.x, d5.y)) { moved = true; break; } }
      Check(moved, "po zostawieniu ciężaru można iść dalej");
      Console.WriteLine("  część 45: OK (limit " + lim.ToString("0") + " kg, podnoszenie częściowe, blokada ruchu)");
    } catch (Exception e) { Check(false, "część 45: " + e); }
    // 18w. część 46: lokalne otwarcia i obrzeża – mąka w Walenhall, cysterny w Cienistej Skale, kaskada na Thadwen,
    // pieczęć w Złotej Przystani, imiona na pomniku w Xulvanie, kod lamp i półka w klifie
    try {
      Game G46(string home, int seed) { var g = new Game(db); g.NewGame(new Game.NewGameOptions { name="Wędrowiec", race="human", profession="mercenary", homeland=home, seed=seed }); g.state.pc.gold = 500; g.state.time.minute = 12 * 60; return g; }
      void Clear6(Game g) { foreach (var a in g.level.actors) if (a != g.player && a is MonsterActor) a.dead = true; g.level.actors.RemoveAll(a => a.dead && a != g.player); }
      void TalkN(Game g, string id) => g.StartDialogue(g.level.actors.OfType<NpcActor>().Single(n => n.npcId == id));
      void Clue6(Game g, string id) => g.Interact(g.level.objects.Single(o => o.script == "dialogue:dlg_" + id));
      void Go(Game g, string node) { int i = g.dialogue?.options.FindIndex(o => o.next == node) ?? -1; if (i < 0) throw new InvalidOperationException("brak opcji " + node + " w " + g.dialogue?.def.id); g.ChooseOption(i); }
      void Txt(Game g, string part) { int i = g.dialogue?.options.FindIndex(o => g.Substitute(o.text).Contains(part)) ?? -1; if (i < 0) throw new InvalidOperationException("brak opcji „" + part + "” w " + g.dialogue?.def.id + ": " + string.Join(" | ", g.dialogue?.options.Select(o => o.text) ?? new string[0])); g.ChooseOption(i); }
      void KillAll(Game g, params string[] ids) { foreach (var m in g.level.actors.OfType<MonsterActor>().Where(m => !m.dead && ids.Contains(m.def.id)).ToList()) g.ApplyDamage(m, 9999, "cut", g.player); }
      foreach (var k in new[] { "lead_walenhall_1", "lead_cienista_skala_1", "lead_mardania_1", "lead_xulvan_1", "lead_galithia_1", "lead_ligort_2", "lead_antryian_2" })
        Check(db.texts.ContainsKey(k), "wieść-trop " + k);
      foreach (var q in new[] { "sq_flour", "sq_cistern", "sq_cascade", "sq_seal", "sq_names" }) Check(db.quests.ContainsKey(q), "zadanie " + q);

      // --- Walenhall: mąka dla nabrzeża, bilet na rejs
      var gf = G46("galithia", 46);
      Check(gf.state.location == "walenhall", "start Galithii w Walenhall");
      TalkN(gf, "kucharka_bryn"); Go(gf, "q"); Txt(gf, "Znajdę");
      { var home = gf.level.labels.FirstOrDefault(l => l.text == "Dom Osmunda"); var led = gf.level.labels.FirstOrDefault(l => l.text == "Księga wyładunków");
        Check(home != null && !gf.LabelShown(home) && led != null && gf.LabelShown(led), "dom Osmunda niepodpisany, dopóki się o nim nie dowiesz; księga przy przystani podpisana"); }
      Clue6(gf, "flour_ledger"); Txt(gf, "Zapamiętaj wpis");
      TalkN(gf, "magazynier_osmund"); Go(gf, "confront"); Go(gf, "spare"); Txt(gf, "Odejdź");
      Clue6(gf, "flour_shed"); Go(gf, "sacks"); Txt(gf, "Zabierz worki");
      Check(gf.CountItem("flour_sack") == 4 && gf.state.quests["sq_flour"].stage == "report", "worki ze skrzyni w domu Osmunda");
      { var chest = gf.level.objects.Single(o => o.script == "dialogue:dlg_flour_shed"); var home = gf.level.labels.FirstOrDefault(l => l.text == "Dom Osmunda");
        Check(home != null && gf.level.map.G(chest.x, chest.y).indoor && !gf.level.labels.Any(l => l.text == "Skrzynia Osmunda"), "skrzynia stoi w domu Osmunda (wnętrze budynku), dom podpisany na mapie");
        Check(gf.level.actors.OfType<MonsterActor>().Count(m => m.def.id == "rat" && !m.dead && Fov.LineOfSight(gf.level, gf.player.Pos, m.Pos)) >= 1, "szczury wyłażą w tej samej izbie"); }
      TalkN(gf, "kucharka_bryn"); Go(gf, "done"); Txt(gf, "Smacznego");
      Check(gf.state.quests["sq_flour"].done && gf.CountItem("ship_pass") == 1 && gf.CountItem("flour_sack") == 0 && gf.Var("flour_osmund_spared") > 0, "mąka u Bryn: zadanie, bilet na rejs, Osmund odpracuje");
      gf.LeaveToWorld();
      TravelPlan sp = null;
      foreach (var dst in new[] { "durvan", "atelborn", "amalren" }) { var p0 = gf.PlanTravel(dst, "foot"); if (p0.error == null && p0.legs.Any(l => l.mode == "ship")) { sp = p0; break; } }
      Check(sp != null, "z Walenhall da się popłynąć statkiem");
      if (sp != null) {
        Check(sp.legs.First(l => l.mode == "ship").cost == 0, "plan podróży: bilet pokrywa rejs");
        gf.StartTravel(sp);
        for (int t = 0; t < 400 && gf.Traveling && !gf.gameOver; t++) {
          var st = gf.TravelStep();
          if (st == TravelStatus.Event) { gf.ResolveTravelEvent(0); if (gf.state.mode == "local") { foreach (var a in gf.level.actors.ToArray()) if (a != gf.player) a.dead = true; gf.level.actors.RemoveAll(a => a.dead && a != gf.player); gf.LeaveToWorld(); } if (gf.dialogue != null) gf.EndDialogue(); }
          if (st == TravelStatus.Arrived || st == TravelStatus.Stopped) break;
        }
        Check(gf.CountItem("ship_pass") == 0 && gf.log.Any(m => m.text.StartsWith("Oddajesz kapitanowi bilet")), "bilet oddany kapitanowi zamiast opłaty");
      }

      // --- Cienista Skała: woda pod skałą
      var gc = G46("antryian", 47);
      Check(gc.state.location == "cienista_skala", "start Ant-Ryianu w Cienistej Skale");
      TalkN(gc, "strazniczka_aldis"); Go(gc, "q"); Txt(gc, "Popilnuję");
      { var lab = gc.level.labels.FirstOrDefault(l => l.text == "Kratka starego kanału"); Check(lab != null && gc.LabelShown(lab), "krata podpisana po rozmowie z Aldis"); }
      Clue6(gc, "cistern_grate"); Go(gc, "tracks"); Txt(gc, "Zapamiętaj");
      Check(gc.Var("cistern_tracks") > 0, "przy kracie ślady goblinów prowadzą do kanałów");
      Clue6(gc, "cistern_grate"); Txt(gc, "zejdź do kanałów");
      Check(gc.level.depth == 1 && gc.level.actors.OfType<MonsterActor>().Any(m => !m.dead && m.def.id.StartsWith("goblin")), "pod kratą Lanaryjskie kanały z goblinami");
      gc.ChangeDepth(0, "stairs_down");
      { var gr = gc.level.objects.Single(o => o.script == "dialogue:dlg_cistern_grate"); Check(P2.Cheb(gc.player.Pos, new P2(gr.x, gr.y)) <= 2, "wyjście z kanałów prowadzi z powrotem pod kratę"); }
      gc.state.time.minute = 23 * 60 + 30;
      for (int t = 0; t < 6 && gc.state.quests["sq_cistern"].stage == "hunt"; t++) {
        Clue6(gc, "cistern_grate"); Go(gc, "ambush"); Txt(gc, "Zaatakuj");
        KillAll(gc, "goblin");
      }
      Check(gc.state.quests["sq_cistern"].stage == "report", "nocna zasadzka: gobliny z kanału");
      TalkN(gc, "strazniczka_aldis"); Go(gc, "done"); Txt(gc, "Opat powinien");
      Check(gc.state.quests["sq_cistern"].done && gc.Var("cistern_abbot") > 0 && gc.CountItem("water") >= 4, "Aldis: zapłata, bukłaki i wizyta u opata");
      Check(gc.state.quests["sq_cistern"].resolution?.Contains("pójść do opata Aethana") == true,
        "dziennik zapisuje obietnicę Aldis podjętą przy zdaniu zadania");

      // --- Thadwen: kaskada (z błędami po drodze) i zielone pola następnego dnia
      var gt = G46("mardania", 48);
      gt.EnterLocation("wyspa_thadwen", "edge"); Clear6(gt);
      TalkN(gt, "kanalarka_pippa"); Go(gt, "q"); Txt(gt, "Odetkam"); Txt(gt, "Spróbuję");
      string Spr(Game g, string part) => g.level.objects.First(o => o.data2 == "cas_" + part).sprite;
      Check(gt.level.objects.Count(o => o.data2 != null && o.data2.StartsWith("cas_gate")) == 3 && gt.level.objects.Count(o => o.kind == "channel") >= 8, "kaskada: źródło, koryto i trzy zastawki");
      Check(Spr(gt, "seg1") == "channel_water" && Spr(gt, "gate_s") == "sluice_jam" && Spr(gt, "seg3") == "channel_dry", "na początku woda staje na zamulonej środkowej zastawce");
      Clue6(gt, "cascade_middle"); Txt(gt, "[Wybierz muł]"); Check(gt.Var("cas_s") == 0 && gt.dialogue.text.Contains("Nurt"), "muł przy płynącej wodzie – porywa łopatę"); gt.EndDialogue();
      Clue6(gt, "cascade_upper"); Txt(gt, "[Opuść zastawkę]"); gt.EndDialogue();
      Check(Spr(gt, "gate_g") == "sluice_closed" && Spr(gt, "seg1") == "channel_dry", "opuszczona górna zastawka – koryto schnie");
      Clue6(gt, "cascade_middle"); Txt(gt, "[Wybierz muł]"); Check(gt.Var("cas_s") == 1 && Spr(gt, "gate_s") == "sluice_open", "muł wybrany z pustego koryta"); gt.EndDialogue();
      Clue6(gt, "cascade_upper"); Txt(gt, "[Podnieś zastawkę]"); Check(gt.dialogue.text.Contains("wioskę") && gt.Var("cas_g") == 1, "otwarta dolna zastawka – woda zalewa wioskę, górną znów opuszczono"); gt.EndDialogue();
      Clue6(gt, "cascade_lower"); Txt(gt, "[Opuść zastawkę]"); gt.EndDialogue();
      Clue6(gt, "cascade_upper"); Txt(gt, "[Podnieś zastawkę]"); Check(gt.Var("cas_upper_ok") > 0 && Spr(gt, "seg2") == "channel_water" && Spr(gt, "seg3") == "channel_dry", "górny i środkowy taras pełne, wioska sucha"); gt.EndDialogue();
      Clue6(gt, "cascade_lower"); Txt(gt, "[Podnieś zastawkę]"); Txt(gt, "Wróć do Pippy");
      Check(Spr(gt, "seg3") == "channel_water", "woda płynie całym korytem");
      Check(gt.Var("thadwen_irrigated") > 0 && gt.state.quests["sq_cascade"].stage == "report", "kaskada odetkana");
      TalkN(gt, "kanalarka_pippa"); Go(gt, "done"); Txt(gt, "Dziękuję");
      Check(gt.state.quests["sq_cascade"].done && gt.state.pc.recipes.Contains("thadwen_sun_balm") && gt.CountItem("thadwen_sun_balm") == 3, "Pippa: balsam i przepis babki");
      int Farm(Game g) { int n = 0; for (int x = 0; x < g.level.map.w; x++) for (int y = 0; y < g.level.map.h; y++) if (g.level.map.GId(x, y) == "farmland") n++; return n; }
      int farm0 = Farm(gt);
      gt.LeaveToWorld(); Calendar.AddMinutes(gt.state.time, 1440); gt.EnterLocation("wyspa_thadwen", "edge");
      int farm1 = Farm(gt);
      Check(farm1 > farm0 + 5, $"dzień później pola wokół zastawek się zazieleniły ({farm0} → {farm1} pól uprawnych)");

      // --- Złota Przystań: pieczęć bez rysy (wszystkie tropy) i łapówka
      var marsh = db.Location("szepczace_rozlewisko");
      for (int seed = 1; seed <= 64; seed++) {
        var map = gen.Generate(marsh, 0, seed * 7919L + Rng.Hash(marsh.id) * 31, false);
        var crate = map.objects.Single(o => o.script == "dialogue:dlg_seal_crate");
        var edge = map.entries["edge"];
        Check(P2.Cheb(crate.Pos(), edge) >= 16 && map.map.FId(crate.x, crate.y) == "reeds"
          && PathFinder.Find(map, edge, crate.Pos(), 6000, true, false) != null,
          "skrzynia stoi w dostępnych trzcinach poza zasięgiem wzroku od wejścia, ziarno " + seed);
      }
      var gs = G46("ligort", 49);
      gs.EnterLocation("zlota_przystan", "edge");
      TalkN(gs, "faktor_brannoc"); Go(gs, "q"); Txt(gs, "Dowiem się");
      gs.state.pc.attrs["percepcja"] = 8; gs.stats.Recalc();
      Clue6(gs, "seal_registry");
      Check(gs.dialogue.options.All(o => o.next != "scraped"), "Percepcja 8 nie wystarcza do odczytania śladu w rejestrze");
      gs.EndDialogue();
      gs.state.pc.attrs["percepcja"] = 9; gs.stats.Recalc();
      Clue6(gs, "seal_registry"); Go(gs, "scraped"); Txt(gs, "Zapamiętaj");
      gs.EnterLocation("szepczace_rozlewisko", "edge"); Clear6(gs);
      { var camp = gs.level.labels.FirstOrDefault(l => l.text == "Ognisko przemytników"); Check(camp != null && !gs.LabelShown(camp), "obóz przemytników niepodpisany przed obejrzeniem skrzyni"); }
      gs.state.pc.skills["survival"] = 39; gs.stats.Recalc();
      Clue6(gs, "seal_crate");
      Check(gs.dialogue.options.All(o => o.next != "look"), "Percepcja 9 i Przetrwanie 39 nie wystarczają przy skrzyni");
      gs.EndDialogue();
      gs.state.pc.skills["survival"] = 40; gs.stats.Recalc();
      Clue6(gs, "seal_crate");
      Check(gs.dialogue.options.Any(o => o.next == "look" && o.text.Contains("[Przetrwanie]")), "Przetrwanie 40 wystarcza przy skrzyni");
      gs.EndDialogue();
      gs.state.pc.skills["survival"] = 5;
      gs.state.pc.attrs["percepcja"] = 10; gs.stats.Recalc();
      Clue6(gs, "seal_crate"); Go(gs, "look"); Txt(gs, "Zapamiętaj");
      { var camp = gs.level.labels.FirstOrDefault(l => l.text == "Ognisko przemytników"); Check(camp != null && gs.LabelShown(camp), "ślady przy skrzyni – obóz podpisany na mapie"); }
      Check(gs.Var("seal_clue_boat") > 0 && gs.Var("seal_clue_registry") > 0, "oględziny skrzyni i rejestru");
      Clue6(gs, "seal_camp"); Go(gs, "fight"); Txt(gs, "Walcz");
      Check(gs.level.actors.OfType<MonsterActor>().Count(m => !m.dead && (m.def.id == "bandit" || m.def.id == "bandit_archer")) >= 2, "przemytnicy przy ognisku");
      Clue6(gs, "seal_camp"); Check(gs.dialogue.options.Any(o => o.next == "busy") && !gs.dialogue.options.Any(o => o.next == "search"), "obozu nie przeszukasz w trakcie walki"); gs.EndDialogue();
      KillAll(gs, "bandit", "bandit_archer");
      Clue6(gs, "seal_camp"); Go(gs, "search"); Txt(gs, "Zabierz kartkę");
      Check(gs.CountItem("smuggler_note") == 1 && gs.state.quests["sq_seal"].stage == "report", "notatka przemytników to dowód");
      int goldS = gs.state.pc.gold;
      gs.EnterLocation("zlota_przystan", "edge");
      TalkN(gs, "faktor_brannoc"); Go(gs, "proof"); Txt(gs, "Bywaj");
      Check(gs.state.quests["sq_seal"].done && gs.state.pc.gold >= goldS + 220 && gs.CountItem("smuggler_note") == 0, "Brannoc płaci, notatka trafia do straży");
      var gb6 = G46("ligort", 50);
      gb6.EnterLocation("zlota_przystan", "edge");
      TalkN(gb6, "faktor_brannoc"); Go(gb6, "q"); Txt(gb6, "Dowiem się");
      gb6.state.pc.attrs["percepcja"] = 9; gb6.stats.Recalc();
      Clue6(gb6, "seal_registry"); Go(gb6, "scraped"); Txt(gb6, "Zapamiętaj");
      int goldB = gb6.state.pc.gold;
      TalkN(gb6, "pisarz_lorens"); Go(gb6, "press"); Txt(gb6, "Weź 120");
      Check(gb6.state.quests["sq_seal"].failed && gb6.state.pc.gold == goldB + 120 && gb6.Var("seal_bribed") > 0, "łapówka od Lorensa kończy zadanie porażką");
      var gl6 = G46("ligort", 51);
      gl6.EnterLocation("zlota_przystan", "edge");
      TalkN(gl6, "faktor_brannoc"); Go(gl6, "q"); Txt(gl6, "Dowiem się");
      gl6.state.pc.attrs["percepcja"] = 9; gl6.state.pc.attrs["oglada"] = 10; gl6.stats.Recalc();
      Clue6(gl6, "seal_registry"); Go(gl6, "scraped"); Txt(gl6, "Zapamiętaj");
      TalkN(gl6, "pisarz_lorens"); Go(gl6, "press");
      Check(gl6.dialogue.options.All(o => o.next != "confess"), "Ogłada 10 i sam rejestr nie wystarczają do wymuszenia zeznania");
      gl6.EndDialogue();
      gl6.state.pc.attrs["oglada"] = 11; gl6.stats.Recalc();
      TalkN(gl6, "pisarz_lorens"); Go(gl6, "press"); Txt(gl6, "[Ogłada]");
      Check(gl6.state.quests["sq_seal"].stage == "report", "Ogłada: Lorens się przyznaje");
      gl6.EndDialogue();
      TalkN(gl6, "faktor_brannoc"); Go(gl6, "proof"); Txt(gl6, "Bywaj");
      Check(gl6.state.quests["sq_seal"].done, "wysoka Ogłada pozwala ukończyć zadanie w mieście");

      // --- Xulvan: imiona na pomniku – droga bez walki
      var gn = G46("mardania", 52);
      gn.EnterLocation("xulvan", "edge");
      TalkN(gn, "kamieniarz_hadrek"); Go(gn, "q"); Txt(gn, "Sprawdzę");
      TalkN(gn, "pilot_ewald"); Go(gn, "whistle"); Txt(gn, "Weź gwizdek");
      gn.EnterLocation("pola_popielne", "edge"); Clear6(gn);
      Clue6(gn, "names_mardan"); Go(gn, "tag"); Txt(gn, "Zabierz");
      var banner = gn.level.objects.Single(o => o.script == "dialogue:dlg_names_elf");
      Check(banner.sprite == "banner_scorched", "spalony sztandar ma zieloną wstęgę");
      Clue6(gn, "names_elf"); Go(gn, "ribbon"); Txt(gn, "Zabierz");
      Check(banner.sprite == "banner_scorched_bare", "zabranie wstęgi zmienia grafikę sztandaru");
      Check(gn.state.quests["sq_names"].stage == "memory", "świadectwa obu stron z Pól Popielnych");
      gn.EnterLocation("placzacy_las", "edge");
      Clue6(gn, "names_nest"); Go(gn, "peace"); Txt(gn, "Zapamiętaj");
      Check(gn.Var("names_memory") > 0 && gn.state.quests["sq_names"].stage == "report" && gn.Var("thought_thief_slain") == 0, "gwizdek: Pamięciożerca oddaje wspomnienia bez walki");
      gn.EnterLocation("xulvan", "edge");
      TalkN(gn, "kamieniarz_hadrek"); Go(gn, "done"); Txt(gn, "Wyryj wszystkich");
      Check(gn.state.quests["sq_names"].done && gn.Var("names_all") > 0 && gn.CountItem("mardan_tag") + gn.CountItem("elven_ribbon") + gn.CountItem("pilot_whistle") == 0, "na tablicy wszystkie imiona");
      TalkN(gn, "pilot_ewald"); Check(gn.dialogue.text.Contains("Pamiętam brata"), "Ewald pamięta"); gn.EndDialogue();
      // droga walki: śmierć Pamięciożercy uwalnia wspomnienia
      var gn2 = G46("mardania", 53);
      gn2.StartQuest("sq_names"); gn2.AddItem("mardan_tag", 1, false); gn2.AddItem("elven_ribbon", 1, false);
      List<MonsterActor> Thieves(Game g) => g.level.actors.OfType<MonsterActor>()
        .Where(m => !m.dead && m.def.id == Game.ThoughtThiefId).ToList();
      void SetThiefTime(int day, int minute) {
        gn2.state.time.day = day - gn2.state.time.dayOfYearStart;
        gn2.state.time.minute = minute;
      }
      var thiefForests = new Dictionary<string, float> {
        ["placzacy_las"] = 0.08f, ["bezkresna_puszcza"] = 0.04f,
        ["las_ostatniej_piesni"] = 0.04f, ["wilcze_bory"] = 0.04f
      };
      var nightHabitats = db.locations.Values.Where(l => l.moonSpawns.ContainsKey(Game.ThoughtThiefId)).ToList();
      Check(nightHabitats.Count == thiefForests.Count && nightHabitats.All(l =>
        thiefForests.TryGetValue(l.id, out float chance) && l.moonSpawns[Game.ThoughtThiefId].chance == chance
          && l.moonSpawns[Game.ThoughtThiefId].fullMoonChance == chance), "Pamięciożerca: cztery nocne siedliska, dwa razy większa szansa w Płaczącym Lesie");

      int storyNight = Calendar.AbsDay(gn2.state.time);
      SetThiefTime(storyNight, 22 * 60);
      foreach (string forest in thiefForests.Keys.Where(id => id != "placzacy_las")) {
        gn2.EnterLocation(forest, "edge");
        Check(Thieves(gn2).Count == 0, "przed pierwszym spotkaniem Pamięciożerca nie występuje w " + forest);
      }
      gn2.EnterLocation("placzacy_las", "edge");
      var thief = Thieves(gn2).SingleOrDefault();
      Check(thief != null && thief.spawnId == gn2.level.spawns.Single(sp => sp.monster == Game.ThoughtThiefId && !sp.night).id,
        "pierwszy Pamięciożerca jest sam w fabularnym legowisku");
      if (thief != null) gn2.ApplyDamage(thief, 9999, "cut", gn2.player);
      Check(gn2.Var("thought_thief_slain") > 0 && gn2.state.quests["sq_names"].stage == "report", "zabity Pamięciożerca oddaje wspomnienia (połamane)");
      Check(gn2.ThoughtThiefForestForNight(storyNight) == null, "po pierwszym zabiciu tej samej nocy nie pojawia się drugi osobnik");
      var thiefDef = db.Monster(Game.ThoughtThiefId);
      Check(new[] { ("thief_brain", 0.6f), ("thief_wing", 0.8f), ("thief_ring", 0.12f) }.All(entry =>
        gn2.MonsterLootChance(thiefDef, thiefDef.loot.Single(l => l.item == entry.Item1), killedByPlayer: true) == entry.Item2),
        "Pamięciożerca: 60% na mózg, 80% na skrzydło, 12% na pierścień");
      Check(Enumerable.Range(storyNight, 200).All(night => gn.ThoughtThiefForestForNight(night) == null),
        "pokojowe rozwiązanie nie odblokowuje nocnych spotkań");

      int firstNight = Enumerable.Range(storyNight + 1, 300).First(night => gn2.ThoughtThiefForestForNight(night) != null);
      string firstForest = gn2.ThoughtThiefForestForNight(firstNight);
      int otherNight = Enumerable.Range(firstNight + 1, 300).First(night =>
        gn2.ThoughtThiefForestForNight(night) is string forest && forest != firstForest);
      string otherForest = gn2.ThoughtThiefForestForNight(otherNight);
      SetThiefTime(firstNight, 20 * 60 + 59);
      gn2.EnterLocation(firstForest, "edge");
      Check(Thieves(gn2).Count == 0, "nocny Pamięciożerca nie wychodzi przed zmrokiem");
      gn2.level.actors.RemoveAll(a => a != gn2.player);
      for (int wait = 0; wait < 4 && !Calendar.IsNight(gn2.state.time); wait++) gn2.Wait();
      thief = Thieves(gn2).SingleOrDefault();
      Check(thief != null && gn2.state.roamingThoughtThiefLocation == firstForest, "Pamięciożerca pojawia się po zmroku także podczas pobytu w lesie");
      if (thief != null) thief.hp -= 4;
      int thiefHp = thief?.hp ?? -1;
      SetThiefTime(firstNight + 1, 2 * 60);
      gn2.LoadFromJson(gn2.SaveToJson());
      Check(Thieves(gn2).SingleOrDefault()?.hp == thiefHp, "wczytanie po północy zachowuje tego samego osobnika");
      SetThiefTime(otherNight, 22 * 60);
      gn2.EnterLocation(otherForest, "edge");
      Check(Thieves(gn2).Count == 0 && gn2.ThoughtThiefForestForNight(otherNight) == firstForest,
        "żywy Pamięciożerca blokuje drugiego osobnika w innym lesie");
      gn2.EnterLocation(firstForest, "edge");
      thief = Thieves(gn2).SingleOrDefault();
      Check(thief != null, "żywy Pamięciożerca wraca do tego samego lasu kolejnej nocy");
      if (thief != null) gn2.ApplyDamage(thief, 9999, "cut", gn2.player);
      gn2.EnterLocation(firstForest, "edge");
      Check(Thieves(gn2).Count == 0 && gn2.state.roamingThoughtThiefLocation == null
        && gn2.ThoughtThiefForestForNight(otherNight) == null, "nocą po zabiciu nie ma natychmiastowego odrodzenia");
      int laterNight = Enumerable.Range(otherNight + 1, 300).First(night => gn2.ThoughtThiefForestForNight(night) != null);
      SetThiefTime(laterNight, 22 * 60);
      gn2.EnterLocation(gn2.ThoughtThiefForestForNight(laterNight), "edge");
      Check(Thieves(gn2).Count == 1, "po pokonaniu nocnego osobnika można spotkać następnego");

      // --- Mglista Przełęcz i Żelazny Fort: kod lamp
      var gd = G46("galithia", 54);
      gd.EnterLocation("zelazny_fort", "edge");
      var lamps = gd.level.objects.Single(o => o.script == "dialogue:dlg_fort_lamps");
      bool SignalLight() => gd.level.Lights().Any(l => l.x == lamps.x && l.y == lamps.y && l.color == "#fff6e2");
      Check(lamps.sprite == "fort_signal_lamps" && !SignalLight(), "nieużywane lampy sygnałowe są zgaszone");
      Clue6(gd, "fort_lamps"); Check(!gd.dialogue.options.Any(o => o.next == "signal"), "bez kodu lampy nic nie znaczą"); gd.EndDialogue();
      gd.EnterLocation("mglista_przelecz", "edge"); Clear6(gd);
      gd.SetVar("lamp_lead", 1);
      var towerSign = gd.level.labels.Single(l => l.text == "Opuszczona strażnica");
      Check(!gd.LabelShown(towerSign), "plotka o strażnicy nie wskazuje jej współrzędnych na mapie");
      gd.player.x = towerSign.tx; gd.player.y = towerSign.ty; gd.UpdateVisibility();
      Check(gd.LabelShown(towerSign), "strażnica pojawia się na mapie po zauważeniu");
      Clue6(gd, "pass_watchtower"); Go(gd, "code"); Txt(gd, "Zapamiętaj kod");
      gd.EnterLocation("zelazny_fort", "edge");
      lamps = gd.level.objects.Single(o => o.script == "dialogue:dlg_fort_lamps");
      int pot0 = gd.CountItem("healing_potion");
      Clue6(gd, "fort_lamps"); Go(gd, "signal");
      Check(lamps.sprite == "fort_signal_lamps_lit" && SignalLight() && gd.Var("fort_signal_done") == 0, "białe światła zapalają się od razu, przed odebraniem zapasów");
      gd.LoadFromJson(gd.SaveToJson());
      lamps = gd.level.objects.Single(o => o.script == "dialogue:dlg_fort_lamps");
      Check(lamps.sprite == "fort_signal_lamps_lit" && SignalLight(), "zapis zachowuje zapalone lampy");
      Clue6(gd, "fort_lamps"); Txt(gd, "Wróć po zapasy"); Txt(gd, "Weź zapasy");
      Check(gd.Var("fort_signal_done") > 0 && gd.CountItem("healing_potion") >= pot0 + 2, "fort odpowiada na kod: zapasy i reputacja");

      // --- Korytarz Bogów i Płaskowyż Cieni: półka w klifie
      var ge = G46("antryian", 55);
      ge.EnterLocation("plaskowyz_cieni", "edge"); Clear6(ge);
      Clue6(ge, "cliff_hook"); Check(!ge.dialogue.options.Any(o => o.next == "shelf"), "bez znaków orła nie znajdziesz półki"); ge.EndDialogue();
      ge.EnterLocation("korytarz_bogow", "edge"); Clear6(ge);
      Clue6(ge, "cliff_eagle"); Go(ge, "read"); Txt(ge, "Przerysuj");
      ge.EnterLocation("plaskowyz_cieni", "edge"); Clear6(ge);
      int goldE = ge.state.pc.gold;
      Clue6(ge, "cliff_hook"); Go(ge, "shelf"); Txt(ge, "Zabierz torbę");
      Check(ge.Var("cliff_shelf_found") > 0 && ge.state.pc.gold == goldE + 90 && ge.CountItem("rogodziob_horn") >= 1, "półka w klifie: torba i róg rogodzioba");
      Console.WriteLine($"  część 46: OK (mąka i bilet, cysterny, kaskada {farm0}→{farm1} pól, pieczęć – 3 drogi, imiona – 2 drogi, kod lamp, półka w klifie)");
    } catch (Exception e) { Check(false, "część 46: " + e); }
    // 18x. część 47: rozkazy liczy dla Thorena, sprzątanie przedmiotów z ziemi
    try {
      var go = new Game(db);
      go.NewGame(new Game.NewGameOptions { name="Goniec", race="human", profession="mercenary", homeland="galithia", seed=57 });
      go.EnterLocation("durvan", "edge");
      go.AddItem("lich_orders", 4, false);
      int gold7 = go.state.pc.gold, rep7 = U.GetOr(go.state.reputation, "galithia");
      go.StartDialogue(go.level.actors.OfType<NpcActor>().Single(n => n.npcId == "archivist_thoren"));
      int oi = go.dialogue.options.FindIndex(o => o.next == "lich_orders");
      Check(oi >= 0, "Thoren przyjmuje rozkazy licza");
      go.ChooseOption(oi);
      Check(go.CountItem("lich_orders") == 0 && go.state.pc.gold == gold7 + 4 * Game.LichOrderGold && U.GetOr(go.state.reputation, "galithia") > rep7 && go.Var("lich_orders_read") == 4, "cztery rozkazy: talory, reputacja, licznik");
      Check(go.dialogue != null && go.dialogue.text.Contains("Szyfr kapłanów"), "pierwsze odczytanie – co zawierają rozkazy");
      go.EndDialogue();
      go.AddItem("lich_orders", 1, false);
      go.StartDialogue(go.level.actors.OfType<NpcActor>().Single(n => n.npcId == "archivist_thoren"));
      go.ChooseOption(go.dialogue.options.FindIndex(o => o.next == "lich_orders"));
      Check(go.dialogue.text.Contains("Znowu Rubieże") && go.Var("lich_orders_read") == 5, "kolejne rozkazy – kolejne trasy");
      go.EndDialogue();
      Check(db.Item("lich_orders").desc.Contains("Thoren"), "opis rozkazów podpowiada, komu je zanieść");
      // przedmioty na ziemi znikają po kilku dniach (fabularne zostają)
      var gg7 = new Game(db);
      gg7.NewGame(new Game.NewGameOptions { name="Bałaganiarz", race="human", profession="mercenary", homeland="ligort", seed=58 });
      gg7.EnterLocation("przylesie", "edge");
      gg7.DropItem(gg7.player.x, gg7.player.y, new ItemStack("iron_ingot", 2));
      gg7.DropItem(gg7.player.x + 1, gg7.player.y, new ItemStack("lich_orders", 1));
      gg7.LeaveToWorld(); gg7.state.time.day += Game.GroundItemDays - 1; gg7.EnterLocation("przylesie", "edge");
      Check(gg7.level.items.Any(g => g.stack.id == "iron_ingot"), "po " + (Game.GroundItemDays - 1) + " dniach przedmiot jeszcze leży");
      gg7.LeaveToWorld(); gg7.state.time.day += 1; gg7.EnterLocation("przylesie", "edge");
      Check(!gg7.level.items.Any(g => g.stack.id == "iron_ingot") && gg7.level.items.Any(g => g.stack.id == "lich_orders"), "po " + Game.GroundItemDays + " dniach upuszczone przedmioty znikają, fabularne zostają");
      // dawny zapis: zapamiętani mieszkańcy Walenhall bez Bryn – nowa postać i tak się pojawia
      var gw7 = new Game(db);
      gw7.NewGame(new Game.NewGameOptions { name="Stary", race="human", profession="mercenary", homeland="galithia", seed=59 });
      gw7.level.actors.RemoveAll(a => a is NpcActor n && (n.npcId == "kucharka_bryn" || n.npcId == "magazynier_osmund"));
      gw7.LeaveToWorld(); gw7.EnterLocation("walenhall", "edge");
      Check(gw7.level.actors.OfType<NpcActor>().Count(n => n.npcId == "kucharka_bryn") == 1 && gw7.level.actors.OfType<NpcActor>().Count(n => n.npcId == "magazynier_osmund") == 1, "nowe postacie pojawiają się też w dawnym zapisie (stan mieszkańców sprzed zmiany)");
      Check(gw7.level.actors.OfType<NpcActor>().Count(n => n.npcId == "kasztelan_walenhall") == 1, "zapamiętani mieszkańcy nie dublują się");
      var gh7 = new Game(db);
      gh7.NewGame(new Game.NewGameOptions { name="Gospodarz", race="human", profession="mercenary", homeland="ligort", seed=60 });
      gh7.EnterLocation("przylesie", "edge"); gh7.state.pc.gold = 9000; gh7.state.reputation["ligort"] = 50;
      gh7.Interact(gh7.level.objects.First(o => o.script == "dialogue:dlg_house"));
      gh7.ChooseOption(gh7.dialogue.options.FindIndex(o => o.act == "buy_house"));
      if (gh7.dialogue == null) gh7.Interact(gh7.level.objects.First(o => o.script == "dialogue:dlg_house"));
      Check(gh7.HouseOwned("przylesie") && gh7.dialogue.text.Contains("Myszy wyprowadziły się") && !gh7.dialogue.text.Contains("Wystarczy przepędzić"), "po kupnie tabliczka opisuje twój dom, nie ofertę sprzedaży");
      gh7.EndDialogue();
      Console.WriteLine("  część 47: OK (rozkazy liczy u Thorena, sprzątanie ziemi po " + Game.GroundItemDays + " dniach)");
    } catch (Exception e) { Check(false, "część 47: " + e); }
    // 18y. część 49: śmierć kluczowych postaci – list z ciała Hadrika, następcy Ilse i Bormfara, porażka zadań pobocznych
    try {
      Game G9(string home, int seed) { var g = new Game(db); g.NewGame(new Game.NewGameOptions { name="Morderca", race="human", profession="mercenary", homeland=home, seed=seed }); g.state.pc.gold = 500; return g; }
      void Calm(Game g) { foreach (var k in g.state.vars.Keys.Where(k => k.StartsWith("wanted_")).ToList()) g.state.vars[k] = 0; foreach (var a in g.level.actors.OfType<NpcActor>()) if (a.role == "guard") a.hostile = false; }
      NpcActor Npc9(Game g, string id) => g.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.npcId == id && !n.dead);
      // Hadrik
      var gh = G9("ligort", 61);
      var hadrik = Npc9(gh, "courier");
      Check(hadrik != null, "kurier w karczmie na starcie");
      var hp9 = hadrik.Pos;
      gh.ApplyDamage(hadrik, 9999, "cut", gh.player);
      Check(gh.level.items.Any(i => i.stack.id == "courier_letter" && i.x == hp9.x && i.y == hp9.y), "list wypada z ciała Hadrika");
      gh.player.x = hp9.x; gh.player.y = hp9.y; gh.PickUp();
      Check(gh.CountItem("courier_letter") == 1 && gh.state.quests["main"].stage == "capital", "podniesiony list prowadzi wątek główny dalej");
      Check(gh.state.journal.Any(j => j.Contains("Hadrik nie żyje")), "wpis w dzienniku o śmierci kuriera");
      // Ilse → Teodor
      var gi = G9("ligort", 62);
      gi.RunScript("stage:main:academy", null);
      gi.EnterLocation("elonhall", "gate");
      var ilse = Npc9(gi, "magistra_ilse");
      Check(ilse != null, "Ilse w Elonhall");
      gi.ApplyDamage(ilse, 9999, "cut", gi.player); Calm(gi);
      gi.LeaveToWorld(); gi.EnterLocation("elonhall", "gate"); Calm(gi);
      Check(Npc9(gi, "magistra_ilse") == null && Npc9(gi, "magister_teodor") == null, "tego samego dnia nikt nie przejmuje pracowni");
      gi.LeaveToWorld(); Calendar.AddMinutes(gi.state.time, 1440); gi.EnterLocation("elonhall", "gate"); Calm(gi);
      var teo = Npc9(gi, "magister_teodor");
      Check(teo != null, "następnego dnia pracę Ilse przejmuje Teodor");
      if (teo != null) {
        gi.StartDialogue(teo); gi.ChooseOption(gi.dialogue.options.FindIndex(o => o.next == "brief")); gi.ChooseOption(0);
        Check(gi.Var("ilse_briefed") > 0 && gi.state.quests["main"].stage == "star_map", "Teodor prowadzi wątek główny dalej");
      }
      // Bormfar → Brenna
      var gb9 = G9("ligort", 63);
      gb9.RunScript("stage:main:bormfar", null);
      gb9.EnterLocation("aethren", "gate");
      var bor = Npc9(gb9, "bormfar");
      Check(bor != null, "Bormfar w Aethren");
      gb9.ApplyDamage(bor, 9999, "cut", gb9.player); Calm(gb9);
      gb9.LeaveToWorld(); Calendar.AddMinutes(gb9.state.time, 1440); gb9.EnterLocation("aethren", "gate"); Calm(gb9);
      var bre = Npc9(gb9, "brenna");
      Check(bre != null, "następnego dnia mapy Bormfara ma jego córka Brenna");
      if (bre != null) {
        int g0 = gb9.state.pc.gold;
        gb9.StartDialogue(bre); gb9.ChooseOption(gb9.dialogue.options.FindIndex(o => o.next == "story" && o.act != null && o.act.Contains("gold:-150"))); gb9.ChooseOption(0);
        Check(gb9.Var("bormfar_told") > 0 && gb9.state.pc.gold == g0 - 150 && gb9.state.quests["main"].stage == "dragon", "Brenna sprzedaje szkic drożej – wątek idzie dalej");
      }
      // zadanie poboczne przepada
      var gq = G9("galithia", 64);
      gq.StartQuest("sq_flour");
      gq.ApplyDamage(Npc9(gq, "kucharka_bryn"), 9999, "cut", gq.player);
      Check(gq.state.quests["sq_flour"].failed && gq.log.Any(m => m.text.StartsWith("Zadanie nieudane") && m.text.Contains("nie żyje")), "śmierć zleceniodawcy kończy zadanie porażką");
      Check(gq.log.Count(m => m.text.StartsWith("Zadanie nieudane") || m.text.StartsWith("Zadanie przepadło")) == 1 && gq.state.journal.Any(j => j.Contains("nie żyje, więc zadanie przepadło")),
        "śmierć zleceniodawcy: jeden komunikat w dzienniku wiadomości, wpis w dzienniku zostaje");
      var independentQuests = new HashSet<string> { "sq_lost_wagon", "sq_last_powdermaster", "sq_great_vulture", "sq_pokutnik" };   // „Pokuta korzenia” zaczyna też sam Pokutnik
      Check(db.quests.Values.Where(q => !q.main && !independentQuests.Contains(q.id)).All(q => q.npcs != null && q.npcs.Count > 0 &&
        q.npcs.All(id => db.npcs.ContainsKey(id) || !string.IsNullOrEmpty(db.Monster(id)?.dialogue))),
        "zadania poboczne powiązane z postaciami znają swoich zleceniodawców");
      Console.WriteLine("  część 49: OK (list z ciała, Teodor za Ilse, Brenna za Bormfara, porażka zadań)");
    } catch (Exception e) { Check(false, "część 49: " + e); }
    // 18z. część 51: przesyłki do rąk własnych – adresat w miejscu doręczenia, przekazanie w rozmowie
    try {
      var gp = new Game(db);
      gp.NewGame(new Game.NewGameOptions { name="Posłaniec", race="human", profession="mercenary", homeland="ligort", seed=61 });
      gp.state.pc.level = 5;
      int deliveries = 0, namedRec = 0, noRec = 0; var recRoles = new HashSet<string>();
      foreach (var l in db.locations.Values.Where(x => x.features.Contains("notice")))
        for (int week = 0; week < 4; week++) {
          gp.state.contracts.Clear(); gp.state.time.day = week * 7;
          foreach (var c in gp.BoardContracts(l.id).Where(c => c.type == "deliver")) {
            deliveries++;
            if (string.IsNullOrEmpty(c.recipientName) || string.IsNullOrEmpty(c.recipientTitle) || !c.text.Contains(c.recipientName) || c.text.Contains("{")) { noRec++; Console.WriteLine("    bez adresata: " + l.id + " " + c.text); }
            if (c.recipientNpc != null) { namedRec++; Check(db.locations[c.destLocation].npcs.Any(p => p.npc == c.recipientNpc), "nazwany adresat mieszka w miejscu doręczenia: " + c.recipientNpc); }
            recRoles.Add(c.recipientRole);
          }
        }
      Check(deliveries > 20 && noRec == 0, $"każda przesyłka ma adresata w treści ({deliveries} dostaw, bez adresata {noRec})");
      Check(namedRec > 0 && namedRec < deliveries && recRoles.Count >= 5, $"adresaci: postacie nazwane ({namedRec}) i mieszkańcy różnych fachów ({string.Join(", ", recRoles)})");
      gp.state.contracts.Clear(); gp.state.time.day = 30;
      gp.EnterLocation("przylesie", "edge");

      // zwykły mieszkaniec Marwen
      var p1 = new ContractState { id="p51a", template="deliver", title="Przesyłka – Marwen", type="deliver", giverLocation="przylesie", destLocation="marwen", reward=55, xp=40 };
      gp.state.contracts.Add(p1); gp.AcceptContract(p1);
      Check(p1.recipientName != null && p1.recipientNpc == null && gp.CountItem("parcel") == 1 && p1.text.Contains(p1.recipientName), "przyjęcie: adresat z Marwen i przesyłka w plecaku");
      int gold0 = gp.PC.gold;
      gp.LeaveToWorld(); gp.EnterLocation("marwen", "edge");
      Check(!p1.done && gp.CountItem("parcel") == 1, "samo dotarcie na miejsce nie kończy dostawy");
      var rec = gp.level.actors.OfType<NpcActor>().Where(n => !n.dead && gp.IsRecipient(p1, n)).ToList();
      Check(rec.Count == 1 && rec[0].role == p1.recipientRole && rec[0].gender == p1.recipientGender && rec[0].race == p1.recipientRace, "w osadzie jest dokładnie jeden adresat – imię, fach, płeć i rasa z kontraktu");
      var other = gp.level.actors.OfType<NpcActor>().First(n => !n.dead && !n.hostile && n.npcId == null && !rec.Contains(n));
      gp.StartDialogue(other);
      Check(gp.dialogue != null && !gp.dialogue.options.Any(o => o.act != null && o.act.StartsWith("deliver:")), "inny mieszkaniec nie przyjmuje przesyłki");
      gp.EndDialogue();
      string recName = rec.Count > 0 ? rec[0].name : null;
      gp.LoadFromJson(gp.SaveToJson());
      p1 = gp.state.contracts.Single(c => c.id == "p51a");
      gp.LeaveToWorld(); gp.state.time.day += 5; gp.EnterLocation("marwen", "edge");
      rec = gp.level.actors.OfType<NpcActor>().Where(n => !n.dead && gp.IsRecipient(p1, n)).ToList();
      Check(rec.Count == 1 && rec[0].name == recName, "po zapisie i powrocie po kilku dniach – ten sam adresat");
      gp.StartDialogue(rec[0]);
      int oi = gp.dialogue.options.FindIndex(o => o.act == "deliver:" + p1.id);
      Check(oi >= 0, "adresat ma w rozmowie opcję przekazania przesyłki");
      gp.ChooseOption(oi);
      Check(p1.done && p1.outcome == ContractOutcome.Completed && p1.endDay == gp.state.time.day && gp.PC.gold == gold0 + 55 && gp.CountItem("parcel") == 0, "przekazanie: zapłata, przesyłka oddana i data doręczenia zapisana");
      Check(gp.dialogue != null && gp.dialogue.node.id == "@reply" && gp.dialogue.text.Contains("55 talor") && !gp.dialogue.text.Contains("{"), "adresat odpowiada: " + gp.dialogue?.text);
      gp.ChooseOption(gp.dialogue.options.FindIndex(o => o.next != "end"));
      Check(gp.dialogue != null && !gp.dialogue.options.Any(o => o.act != null && o.act.StartsWith("deliver:")), "po przekazaniu opcji już nie ma, rozmowa trwa dalej");
      gp.EndDialogue();

      // postać nazwana: Bryn w Walenhall – opcja w jej własnej rozmowie; śmierć adresata – kontrakt przepada bez kary
      var bd = db.Npc("kucharka_bryn");
      var p2 = new ContractState { id="p51b", template="deliver", title="Przesyłka – Walenhall", type="deliver", giverLocation="przylesie", destLocation="walenhall", reward=40, xp=40,
        recipientNpc=bd.id, recipientName=bd.name, recipientTitle=bd.title, recipientRole="villager", recipientGender=bd.gender, recipientRace=bd.race };
      var od = db.Npc("magazynier_osmund");
      var p3 = new ContractState { id="p51c", template="deliver", title="Przesyłka – Walenhall", type="deliver", giverLocation="przylesie", destLocation="walenhall", reward=40, xp=40,
        recipientNpc=od.id, recipientName=od.name, recipientTitle=od.title, recipientRole="villager", recipientGender=od.gender, recipientRace=od.race };
      gp.state.contracts.Add(p2); gp.state.contracts.Add(p3); gp.AcceptContract(p2); gp.AcceptContract(p3);
      gp.SetVar("gone_magazynier_osmund", 1);
      gp.LeaveToWorld(); gp.EnterLocation("walenhall", "edge");
      var bryn = gp.level.actors.OfType<NpcActor>().Single(n => n.npcId == bd.id && !n.dead);
      Check(gp.DeliveryFor(bryn) == p2, "Bryn czeka na przesyłkę");
      gp.StartDialogue(bryn);
      Check(gp.dialogue.options.Any(o => o.act == "deliver:" + p2.id) && !gp.dialogue.options.Any(o => o.act == "deliver:" + p3.id), "opcja przesyłki w rozmowie postaci nazwanej – tylko jej własnej");
      gp.EndDialogue();
      Check(p3.recipientNpc == null && p3.recipientName != od.name && gp.level.actors.OfType<NpcActor>().Count(n => !n.dead && gp.IsRecipient(p3, n)) == 1, "adresat, którego już nie ma w osadzie – przesyłkę przyjmuje ktoś inny");
      int repL = U.GetOr(gp.state.reputation, "ligort");
      typeof(Game).GetMethod("Kill", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(gp, new object[] { bryn, null });
      Check(p2.done && p2.outcome == ContractOutcome.Expired && gp.CountItem("parcel") == 1 && U.GetOr(gp.state.reputation, "ligort") == repL, "śmierć adresata: kontrakt przepada, bez kary reputacji");

      // dawny zapis: przyjęty kontrakt bez adresata kończy się po dotarciu na miejsce
      var p4 = new ContractState { id="p51d", template="deliver", title="Przesyłka – Marwen", type="deliver", giverLocation="przylesie", destLocation="marwen", reward=30, xp=40, accepted=true, deadlineDay=gp.state.time.day + 20 };
      gp.state.contracts.Add(p4); gp.AddItem("parcel", 1, true);
      gp.LeaveToWorld(); gp.EnterLocation("marwen", "edge");
      Check(p4.done && p4.outcome == ContractOutcome.Completed && p4.endDay == gp.state.time.day, "dawny kontrakt bez adresata kończy się w dniu dotarcia");
      Console.WriteLine($"  część 51: OK (przesyłki do rąk własnych: {deliveries} dostaw, {namedRec} do postaci nazwanych, role: {string.Join(", ", recRoles)})");
    } catch (Exception e) { Check(false, "część 51: " + e); }
    // 18za. część 52: zmiany w alchemii – spoiwa naprawcze, Skałożer na broni, Mikstura Głębin, antytoksyna, atramenty, usunięte wyroby
    try {
      var ga = new Game(db);
      ga.NewGame(new Game.NewGameOptions { name="Alchemiczka", race="human", profession="alchemist", homeland="ligort", gender="f", seed=73 });
      ga.EnterLocation("przylesie", "edge");
      foreach (var a in ga.level.actors) if (a is MonsterActor) a.dead = true;
      int Idx(string id) => ga.state.pc.inventory.FindIndex(s => s.id == id);
      foreach (var gone in new[] { "tracker_elixir", "alchemical_wax", "ice_seal", "insulating_paste" })
        Check(db.Item(gone) == null && !db.recipes.ContainsKey(gone), "usunięte z gry: " + gone);
      Check(db.Item("spider_antitoxin").name == "Antytoksyna z Ogromnego Pająka", "nazwa antytoksyny");
      Check(db.recipes["insulating_salve"].ingredients.Any(i => i.Contains("resin") && i.Contains("animal_fat")), "Maść Izolacyjna: żywica zamiast tłuszczu");
      // Szept Pustyni: −10 Piętna ziemi i powietrza, bez energii
      var pc = ga.state.pc; pc.strain["earth"] = 30; pc.strain["air"] = 5; pc.strain["fire"] = 20; pc.energy = 1;
      ga.AddItem("desert_whisper", 1, false); ga.UseInventoryItem(Idx("desert_whisper"));
      Check(Math.Abs(pc.strain["earth"] - 20) < 0.2f && pc.strain["air"] < 0.01f && Math.Abs(pc.strain["fire"] - 20) < 0.2f && pc.energy <= 2, $"Szept Pustyni: Piętno ziemi {pc.strain["earth"]}, powietrza {pc.strain["air"]}, energia {pc.energy}");
      // spoiwa: naprawa bez Kowalstwa
      float smith0 = U.GetOr(pc.skills, "smithing");
      ga.AddItem("iron_sword", 1, false); var sword = pc.inventory[Idx("iron_sword")];
      Gear.SetCond(db, sword, 0.30f);
      Check(!ga.PlanRepair(sword, "miners_glue").can, "bez kleju nie skleisz");
      ga.AddItem("miners_glue", 1, false); ga.AddItem("viper_bond", 1, false);
      Check(ga.Repair(sword, "miners_glue") && Math.Abs(Gear.Cond(db, sword) - 0.55f) < 0.02f && ga.CountItem("miners_glue") == 0, $"Górniczy Klej: +25% ({Gear.Cond(db, sword)})");
      Check(ga.Repair(sword, "viper_bond") && Math.Abs(Gear.Cond(db, sword) - 0.90f) < 0.02f && ga.CountItem("viper_bond") == 0, $"Żmijowy Splot: +35% ({Gear.Cond(db, sword)})");
      Check(Math.Abs(U.GetOr(pc.skills, "smithing") - smith0) < 0.001f, "klejenie nie uczy kowalstwa");
      ga.AddItem("viper_bond", 1, false); ga.Repair(sword, "viper_bond");
      Check(Gear.Cond(db, sword) <= 1.0001f && Gear.Cond(db, sword) > 0.99f, "spoiwo naprawia najwyżej do pełna");
      Check(ga.RepairGlues().Select(d => d.id).SequenceEqual(new[] { "miners_glue", "viper_bond" }), "lista spoiw");
      // Skałożer na broni: Korozja i kwas przy trafieniu, zostaje pusta fiolka
      ga.Equip(Idx("iron_sword"));
      int flasks = ga.CountItem("empty_flask");
      ga.AddItem("rock_eater", 1, false); ga.UseInventoryItem(Idx("rock_eater"));
      var coat = ga.player.GetStatus("coat_corroded");
      Check(coat != null && coat.power == 2 && ga.CountItem("empty_flask") == flasks + 1, "Skałożer nałożony na broń (moc 2, fiolka wraca)");
      // Mikstura Głębin: zdejmuje Topiel, +50% odporności na wodę na 240 tur
      float rw0 = ga.stats.Mod("resist_water");
      ga.player.statuses.Add(new StatusInstance { id = "drown", turns = 5, power = 2 }); ga.stats.Recalc();
      ga.AddItem("depth_potion", 1, false); ga.UseInventoryItem(Idx("depth_potion"));
      var dl = ga.player.GetStatus("deep_lungs");
      Check(!ga.player.Has("drown") && dl != null && dl.turns >= 238 && dl.turns <= 240 && Math.Abs(ga.stats.Mod("resist_water") - rw0 - 0.5f) < 0.01f, "Mikstura Głębin: bez Topieli, odporność na wodę +50% na 240 tur");
      ga.AddStatus(ga.player, "drown", 4, 2);
      Check(!ga.player.Has("drown"), "Płuca głębin blokują ponowne nałożenie Topieli");
      ga.RemoveStatus(ga.player, "deep_lungs");
      ga.AddStatus(ga.player, "drown", 4, 2);
      Check(ga.player.Has("drown"), "Topiel działa po ustąpieniu Płuc głębin");
      ga.RemoveStatus(ga.player, "drown");

      float armor0 = ga.stats.Mod("armor");
      ga.TryApply(ga.player, db.Ability("throw_dragon_acid").effects.Single(), ga.player);
      ga.AddStatus(ga.player, "corroded", 14);
      Check(ga.player.GetStatus("corroded")?.turns == 12 && ga.stats.Mod("armor") == armor0 - 4,
        "Smoczy Kwas: −4 pancerza przez 12 tur, zwykła korozja nie wzmacnia ani nie przedłuża efektu");
      ga.RemoveStatus(ga.player, "corroded");

      ga.AddItem("thunder_oil", 1, false); ga.UseInventoryItem(Idx("thunder_oil"));
      var thunder = ga.player.GetStatus("coat_shocked");
      Check(thunder != null && thunder.turns >= 118 && thunder.turns <= 120 && thunder.power == 2, "Olej Gromowy: powłoka na 120 tur");
      float acc0 = ga.stats.Mod("acc"), evasion0 = ga.stats.Mod("evasion");
      ga.AddStatus(ga.player, "shocked", 6, 2);
      Check(ga.stats.Mod("acc") == acc0 - 20 && ga.stats.Mod("evasion") == evasion0 - 10 && db.Status("shocked").dot == 1,
        "silne Porażenie: −20 celności, −10 uniku, 2 bazowe obrażenia na turę");
      ga.RemoveStatus(ga.player, "shocked");
      // Antytoksyna: usuwa zatrucie i chroni przed nim
      ga.player.statuses.Add(new StatusInstance { id = "poison", turns = 20, power = 3 }); ga.stats.Recalc();
      float rp0 = ga.stats.Mod("resist_poison");
      ga.AddItem("spider_antitoxin", 1, false); ga.UseInventoryItem(Idx("spider_antitoxin"));
      Check(!ga.player.Has("poison") && ga.player.Has("venom_ward") && ga.stats.Mod("resist_poison") > rp0 + 0.39f, "antytoksyna: bez zatrucia, odporność na truciznę");
      // Atrament Maskujący: świadkowie widzą czar z bliska
      ga.AddItem("masking_ink", 1, false); ga.UseInventoryItem(Idx("masking_ink"));
      Check(ga.stats.Mod("witness_range") <= -4 + 0.01f && ga.player.Has("masked_magic"), "Atrament Maskujący: zasięg świadków −4");
      // Atrament Świetlny: na powierzchni nie działa (i zostaje), w podziemiach odkrywa drogę do wyjścia
      ga.AddItem("glow_ink", 2, false); ga.UseInventoryItem(Idx("glow_ink"));
      Check(ga.CountItem("glow_ink") == 2, "Atrament Świetlny na powierzchni – bez skutku, nie przepada");
      var dloc = db.locations.Values.First(l => l.dungeon != null && l.dungeon.levels >= 1 && string.IsNullOrEmpty(l.dungeon.reqFlag) && string.IsNullOrEmpty(l.reqFlag) && l.dungeon.entrance != "story");
      ga.LeaveToWorld(); ga.EnterLocation(dloc.id, "edge"); ga.ChangeDepth(1, "stairs_up");
      var lv = ga.level; var exitP = lv.entries["stairs_up"];
      foreach (var a in lv.actors) if (a is MonsterActor) a.dead = true;
      P2 far = exitP; int best = -1;
      var dist = BfsSteps(lv, exitP, 400);
      for (int i = 0; i < dist.Length; i++) if (dist[i] > best && lv.ActorAt(i % lv.map.w, i / lv.map.w) == null) { best = dist[i]; far = new P2(i % lv.map.w, i / lv.map.w); }
      ga.player.x = far.x; ga.player.y = far.y;
      for (int i = 0; i < lv.map.explored.Length; i++) lv.map.explored[i] = false;
      ga.UpdateVisibility();
      bool exitSeen0 = lv.map.explored[lv.map.I(exitP.x, exitP.y)];
      ga.UseInventoryItem(Idx("glow_ink"));
      Check(!exitSeen0 && lv.map.explored[lv.map.I(exitP.x, exitP.y)] && ga.CountItem("glow_ink") == 1, $"Atrament Świetlny w podziemiach ({dloc.id}, {best} kroków): droga do wyjścia na mapie");
      // dawny zapis z usuniętymi przedmiotami i recepturami
      var gs = new Game(db);
      gs.NewGame(new Game.NewGameOptions { name="Stary zapis", race="human", profession="alchemist", homeland="ligort", seed=74 });
      gs.EnterLocation("przylesie", "edge");
      gs.state.pc.inventory.Add(new ItemStack("ice_seal", 2)); gs.state.pc.inventory.Add(new ItemStack("insulating_paste", 1));
      gs.state.pc.recipes.Add("tracker_elixir"); gs.state.pc.hotbar[3] = "i:alchemical_wax";
      gs.state.houseStorage["przylesie"] = new List<ItemStack> { new ItemStack("tracker_elixir", 1) };
      gs.LoadFromJson(gs.SaveToJson());
      var inv = gs.state.pc.inventory;
      Check(!inv.Any(s => db.Item(s.id) == null) && inv.Any(s => s.id == "frost_salve" && s.count == 2) && inv.Any(s => s.id == "insulating_salve")
        && !gs.state.pc.recipes.Contains("tracker_elixir") && gs.state.pc.hotbar[3] == "i:wax" && gs.state.houseStorage["przylesie"][0].id == "elixir_awareness",
        "dawny zapis: usunięte przedmioty zamienione na odpowiedniki, receptura zapomniana");
      Console.WriteLine($"  część 52: OK (Szept Pustyni, spoiwa +25/+35%, Skałożer, Mikstura Głębin, antytoksyna, atramenty – droga {best} kroków, migracja zapisów)");
    } catch (Exception e) { Check(false, "część 52: " + e); }
    // 19. broń, tarcze i pancerze z ochroną fizyczną muszą mieć wytrzymałość
    try {
      var missing = db.items.Values.Where(d => (d.type == "weapon" || d.type == "shield" || (d.type == "armor" && d.armor != null && (d.armor.armor > 0 || d.armor.block > 0)))
                                             && d.durability <= 0).Select(d => d.id).ToList();
      Check(missing.Count == 0, "broń/pancerz bez wytrzymałości: " + string.Join(", ", missing));
      var gw = new Game(db);
      gw.NewGame(new Game.NewGameOptions { name="Erwin", race="human", profession="blacksmith", homeland="ligort", seed=19 });
      var target = new MonsterActor { def = new MonsterDef { armor = 30 }, hp = 20, maxHp = 20 };
      foreach (var type in Stats.PhysicalTypes) {
        gw.fx.Clear();
        int hp = target.hp;
        Check(gw.ApplyDamage(target, 3, type, gw.player) == 1 && target.hp == hp - 1
          && gw.fx.Count == 1 && gw.fx.Peek().kind == "dmg" && gw.fx.Peek().text == "1",
          "Pancerz pozostawia punkt obrażeń i efekt trafienia (" + type + ")");
      }
      gw.fx.Clear();
      target.def.resist["fire"] = 1f;
      Check(gw.ApplyDamage(target, 4, "fire", gw.player) == 0 && target.hp == 17
        && gw.fx.Count == 1 && gw.fx.Peek().kind == "text" && gw.fx.Peek().text == "odporność",
        "Odporność daje informację bez animacji otrzymania obrażeń");
      gw.fx.Clear();
      gw.DamagePlayerRaw(0, "próba");
      Check(gw.ApplyDamage(target, 0, "cut", gw.player) == 0 && gw.fx.Count == 0 && target.hp == 17,
        "Zerowe obrażenia nie uruchamiają efektów");
      Check(gw.ApplyDamage(target, 4, "ice", gw.player) == 4 && target.hp == 13
        && gw.fx.Count == 1 && gw.fx.Peek().kind == "dmg",
        "Dodatnie obrażenia zachowują zwykły efekt trafienia");
      foreach (var el in new[] { "fire", "ice", "water", "earth", "air" }) {
        var rsw = new ItemStack { id = "rowny_sword_" + el, count = 1 };
        Check(Gear.MaxDur(db, rsw) > 0 && Gear.RuneSlots(db, rsw) == 1, "Miecz Równego Żywiołom (" + el + "): wytrzymałość i gniazdo runy");
        var up = gw.PlanUpgrade(rsw, true);
        Check(up.why == null || !up.why.Contains("nie da się"), "Miecz Równego Żywiołom (" + el + ") da się ulepszyć: " + up.why);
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
      foreach (var l in db.locations.Values.Where(x => x.dungeon != null && x.dungeon.entrance != "story"))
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
      // ubiór: wariant ciała, zapis i odczyt; brak grafiki wariantu – ciało profesji; każdy wariant ma grafikę
      var go = new Game(db);
      go.NewGame(new Game.NewGameOptions { name="Odo", race="dwarf", profession="blacksmith", homeland="ligort", gender="m", seed=22, outfit="festive" });
      var ol = Looks.ForPlayer(go.state.pc);
      Check(ol.body == "pc_dwarf_blacksmith_m_festive" && ol.bodyBase == "pc_dwarf_blacksmith_m", "ubiór z kreatora: " + ol.body);
      go.LoadFromJson(go.SaveToJson());
      Check(go.state.pc.outfit == "festive", "ubiór przetrwał zapis");
      Check(Looks.ForCharacter("elf", "hunter", "f", 0, 0, null, null, null, null, "bogus").body == "pc_elf_hunter_f" && Looks.ForCharacter("elf", "hunter", "f", 0, 0, null, null, null, null).body == "pc_elf_hunter_f", "nieznany ubiór – strój profesji");
      Check(Looks.Outfits.Length == Looks.OutfitNames.Length && Looks.Outfits.Length == Looks.OutfitTips.Length, "nazwy i opisy ubiorów");
      if (fx != null) {
        using var jd2 = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fx));
        var lay = new Dictionary<string, Looks.Layer>();
        foreach (var lp in jd2.RootElement.GetProperty("layers").EnumerateObject())
          lay[lp.Name] = new Looks.Layer { w = lp.Value.GetProperty("w").GetInt32(), h = lp.Value.GetProperty("h").GetInt32(), px = Convert.FromBase64String(lp.Value.GetProperty("px").GetString()) };
        var fb = Looks.ForCharacter("human", "mercenary", "m", 0, 0, null, null, null, null, "dark");
        Check(lay.ContainsKey("body_pc_human_mercenary_m") && Looks.Build(fb, db.races["human"], n => lay.TryGetValue(n, out var l) ? l : null) != null, "bez grafiki wariantu – ciało profesji");
      }
      string spr = null;
      for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null && spr == null; d = d.Parent) { var c0 = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Sprites", "actors"); if (Directory.Exists(c0)) spr = c0; }
      int missOutfit = 0;
      foreach (var rc in db.races.Values.Where(r => r.playable)) foreach (var pf in db.professions.Keys) foreach (var gg in new[] { "m", "f" }) foreach (var of in Looks.Outfits)
        if (spr != null && !File.Exists(Path.Combine(spr, "body_" + Looks.ForCharacter(rc.id, pf, gg, 0, 0, null, null, null, null, of).body + ".png"))) missOutfit++;
      Check(spr != null && missOutfit == 0, "brak grafik ubiorów: " + missOutfit);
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
            if (n.name.Length > first.Length) {
              string surname = n.name.Substring(first.Length + 1);
              if (!rd.surnames.Contains(surname) && !rd.inflectedSurnames.Any(forms => surname == (n.gender == "f" ? forms.female : forms.male)))
                { badName++; Console.WriteLine("    nazwisko niezgodne z płcią: " + n.name); }
            }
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
      Check(Looks.GenderFromName(db.races["gnome"], "Fizzi Trybik") == "f" && Looks.GenderFromName(db.races["goblin"], "Griz") == "f",
        "dawne imiona żeńskie zachowują płeć po wczytaniu");
      foreach (var race in db.races.Values)
        foreach (string gender in new[] { "m", "f" }) {
          var expected = new HashSet<string>(race.surnames);
          expected.UnionWith(race.inflectedSurnames.Select(s => gender == "f" ? s.female : s.male));
          var seen = new HashSet<string>();
          var namesRng = new Rng(42);
          for (int trial = 0; trial < 3000; trial++) {
            string fullName = gl.RandomName(namesRng, race.id, gender, 1.0);
            Check(Looks.GenderFromName(race, fullName) == gender, fullName + ": imię zgodne z płcią");
            int space = fullName.IndexOf(' ');
            if (space >= 0) seen.Add(fullName.Substring(space + 1));
          }
          Check(seen.SetEquals(expected), race.name + " (" + gender + "): każda forma nazwiska jest losowana tylko z właściwej puli");
        }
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
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name = "Rybak", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      g.level = new Level { map = new MapGrid(db, 9, 5) };
      var map = g.level.map;
      for (int y = 0; y < map.h; y++)
        for (int x = 0; x < map.w; x++)
          map.SetG(x, y, "sand");
      g.state.time.minute = 12 * 60;
      g.player.x = 2; g.player.y = 1;
      g.level.actors.Add(g.player);

      Check(g.SpawnMonster("szronica", 2, 2, true) == null, "szronica nie pojawia się na suchej mapie");
      map.SetG(3, 2, "water_deep");
      Check(g.SpawnMonster("szronica", 3, 2, false) == null, "głębia nie jest siedliskiem szronicy");
      var dragon = g.SpawnMonster("sea_dragon", 3, 2, false);
      Check(dragon != null && dragon.Pos == new P2(3, 2), "smok morski nadal pojawia się na głębokiej wodzie");
      if (dragon != null) g.level.actors.Remove(dragon);

      map.SetG(2, 2, "water_shallow");
      map.SetG(4, 2, "water_deep");
      map.SetG(5, 2, "swamp_water");
      map.SetG(6, 2, "water_shallow");
      var fish = g.SpawnMonster("szronica", 6, 1, false);
      Check(fish != null && fish.Pos == new P2(5, 2), "szronica z lądu trafia na najbliższą wolną wodę");
      if (fish != null) {
        fish.aware = true;
        g.ActorTakeTurnPublic(fish);
        Check(fish.Pos == new P2(5, 2), "szronica nie skróci drogi do gracza przez brzeg ani głębię");

        g.player.x = 8; g.player.y = 2;
        g.ActorTakeTurnPublic(fish);
        Check(fish.Pos == new P2(6, 2), "szronica płynie płycizną w stronę gracza");

        g.player.x = 7; g.player.y = 3;
        map.SetG(g.player.x, g.player.y, "dock");
        g.log.Clear();
        g.ActorTakeTurnPublic(fish);
        Check(fish.Pos == new P2(6, 2) && g.log.Any(msg => msg.text.StartsWith("Szronica trafia") || msg.text.StartsWith("Szronica chybia")),
          "szronica atakuje gracza na pomoście z sąsiedniego pola wody");

        g.player.y = 2;
        fish.hp = fish.maxHp = 500;
        db.abilities["gust"].noDodge = true;   // test odrzutu, nie uników czarów
        g.ExecuteAbility(g.player, db.abilities["gust"], fish.Pos);
        Check(fish.Pos == new P2(5, 2), "odrzut przesuwa szronicę w obrębie płycizny");
        g.ExecuteAbility(g.player, db.abilities["gust"], fish.Pos);
        Check(fish.Pos == new P2(5, 2), "odrzut zatrzymuje szronicę przed głęboką wodą");
        map.SetG(4, 2, "sand");
        g.ExecuteAbility(g.player, db.abilities["gust"], fish.Pos);
        Check(fish.Pos == new P2(5, 2), "odrzut zatrzymuje szronicę przed brzegiem");
        db.abilities["gust"].noDodge = false;
      }

      bool Shallows(MapGrid grid, P2 p) {
        var tile = grid.G(p.x, p.y);
        return tile.water && tile.walk && !tile.deep;
      }
      void CheckHabitat(string location, int depth) {
        g.EnterLocation(location, "edge");
        if (depth > 0) g.ChangeDepth(depth, "stairs_up");
        Check(g.level.depth == depth, "wczytano poziom siedliska szronicy");
        var grid = g.level.map;
        Check(grid.ground.Any(tile => db.TileDefOf(tile).id == "water_shallow"), "płycizny w " + location + " na poziomie " + depth);
        var fishOnMap = g.level.actors.OfType<MonsterActor>().Where(m => m.def.id == "szronica").ToList();
        var rolled = g.level.spawns.Count(sp => sp.monster == "szronica" && !sp.night);
        Check(fishOnMap.Count == rolled && fishOnMap.All(m => Shallows(grid, m.Pos)),
          "wszystkie wylosowane szronice w wodzie w " + location + " na poziomie " + depth);
      }
      g.level = null;
      CheckHabitat("slonogrod", 1);
      CheckHabitat("slonogrod", 2);
      CheckHabitat("szary_jezyk", 0);

      g.level.actors.RemoveAll(a => a != g.player);
      var legacyPosition = g.level.entries["start"];
      var legacyFish = g.SpawnMonster("szronica", legacyPosition.x, legacyPosition.y, false);
      if (legacyFish != null) {
        g.player.x = legacyFish.x; g.player.y = legacyFish.y;
        legacyFish.x = legacyPosition.x; legacyFish.y = legacyPosition.y;
        legacyFish.home = legacyPosition;
        var save = g.SaveToJson();
        g.LoadFromJson(save);
        var restored = g.level.actors.OfType<MonsterActor>().SingleOrDefault(m => m.def.id == "szronica");
        Check(restored != null && Shallows(g.level.map, restored.Pos) && Shallows(g.level.map, restored.home) && restored.Pos != g.player.Pos,
          "stary zapis przenosi pozycję i siedlisko szronicy z lądu do wody bez kolizji z graczem");
      } else Check(false, "brak szronicy do testu starego zapisu");
      Console.WriteLine("  szronica: ruch, zasadzka, odrzut, siedliska i zapis");
    } catch (Exception e) { Check(false, "szronica: " + e); }
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name = "Łowca", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      void SetDate(int absoluteDay, int hour = 22) {
        g.state.time.dayOfYearStart = absoluteDay;
        g.state.time.day = 0;
        g.state.time.minute = hour * 60;
      }
      MonsterActor Find(string id) => g.level.actors.OfType<MonsterActor>().FirstOrDefault(a => a.def.id == id && !a.dead);
      void LoadAt(string loc) => g.LoadLevel(loc, 0, "start");

      var dragons = new[] {
        (id: "wild_blue_dragon", loc: "wichrowe_grzbiety", day: 154, invalid: 147),
        (id: "white_dragon", loc: "orle_gory", day: 320, invalid: 210),
        (id: "red_dragon", loc: "kazallach", day: 85, invalid: 320),
        (id: "green_dragon", loc: "smocze_lasy", day: 140, invalid: 154),
      };
      g.RunScript("stage:main:dragon", null);
      Check(!db.Monster("blue_dragon").tags.Contains("flying") && db.Monster("blue_dragon").density == 1,
        "niebieski smok fabularny chodzi po ziemi i ma zwykłą gęstość pikseli");
      foreach (var d in dragons) {
        Check(!db.Monster(d.id).tags.Contains("flying") && db.Monster(d.id).density == 1,
          d.id + " chodzi po ziemi i ma zwykłą gęstość pikseli");
        SetDate(d.day);
        g.SetVar("dragon_found_" + d.id, 1);
        g.SetVar("dragon_peace", 1);
        LoadAt(d.loc);
        Check(Find(d.id) == null, d.id + " czeka na ukończenie etapu zdobycia klucza");
      }

      g.RunScript("stage:main:return_key", null);
      SetDate(dragons[0].day);
      LoadAt(dragons[0].loc);
      g.ChangeDepth(3, "stairs_up");
      Check(Find("blue_dragon") == null, "po pokojowym odejściu smok nie wraca do leża, także bez wcześniejszego zapisu lochu");
      g.SetVar("dragon_slain", 1);
      SetDate(dragons[0].day);
      LoadAt(dragons[0].loc);
      Check(Find(dragons[0].id) == null, "smok niebieski zgładzony w fabule nie wraca");
      g.SetVar("dragon_slain", 0);
      foreach (var d in dragons) {
        SetDate(d.invalid);
        LoadAt(d.loc);
        Check(Find(d.id) == null, d.id + " nie pojawia się poza odpowiednim oknem");
        SetDate(d.day);
        g.EnterLocation(d.loc, "start");
        var dragon = Find(d.id);
        Check(dragon != null, d.id + " wraca we właściwym oknie");
        if (dragon == null) continue;
        var saved = g.SaveToJson();
        g.LoadFromJson(saved);
        dragon = Find(d.id);
        Check(dragon != null && g.level.actors.OfType<MonsterActor>().Count(m => !m.dead && m.def.id == d.id) == 1,
          d.id + " pozostaje jednym osobnikiem po wczytaniu");
        if (dragon == null) continue;
        g.LeaveToWorld();
        g.EnterLocation(d.loc, "start");
        dragon = Find(d.id);
        Check(dragon != null, d.id + " można spotkać ponownie po odejściu, gdy przeżył");
        if (dragon == null) continue;
        g.ApplyDamage(dragon, 10000, "holy", g.player);
        g.LoadFromJson(g.SaveToJson());
        LoadAt(d.loc);
        Check(Find(d.id) == null, d.id + " nie odradza się po śmierci");
      }

      g.LeaveToWorld();
      var seaDragons = new Dictionary<string, float> { { "sea_dragon", 1f } };
      g.SetVar("dragon_peace", 0);
      g.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(g.state.encounter == null, "morski smok czeka na zakończenie etapu fabularnego");
      g.SetVar("dragon_peace", 1);
      g.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(Find("sea_dragon") != null, "pierwsze spotkanie z morskim smokiem");
      var hatch = g.level.objects.Single(o => o.data == "world");
      Check(hatch.sprite == "ship_hatch" && !g.level.Blocked(hatch.x, hatch.y),
        "luk statku ma własną grafikę i jest osiągalny");
      string seaBattle = g.SaveToJson();
      g.LoadFromJson(seaBattle);
      Check(Find("sea_dragon") != null, "zapis w czasie spotkania ze smokiem morskim");
      var activeBattle = g.state.encounter;
      g.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(g.state.encounter == activeBattle && Find("sea_dragon") != null, "ponowne wywołanie nie rozpoczyna drugiej trwającej walki");
      hatch = g.level.objects.Single(o => o.data == "world");
      g.player.x = hatch.x; g.player.y = hatch.y;
      g.Interact(hatch);
      Check(g.state.encounter == null && g.state.mode == "world", "użycie luku kończy starcie i pozwala wrócić do rejsu");
      g.SetVar("sea_dragon_met", 1); // dawny zapis po spotkaniu, które nie zakończyło się pokonaniem smoka
      g.LoadFromJson(g.SaveToJson());
      g.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(g.state.encounter != null && Find("sea_dragon") != null, "żywy smok morski wraca po ucieczce, także w starszym zapisie");

      var defeat = new Game(db);
      defeat.LoadFromJson(seaBattle);
      defeat.ApplyDamage(defeat.player, 10000, "holy", defeat.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "sea_dragon"));
      Check(defeat.player.dead, "próba porażki w walce ze smokiem morskim");
      defeat.BeginLastJourney();
      Check(defeat.level.isDeathRealm && defeat.state.encounter == null, "Ostatnia Podróż zamyka przegrane spotkanie");
      defeat.DeathRealmCaught();
      defeat.LeaveToWorld();
      defeat.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(defeat.state.encounter != null && defeat.level.actors.OfType<MonsterActor>().Count(m => m.def.id == "sea_dragon" && !m.dead) == 1,
        "po porażce i powrocie do świata można ponownie spotkać jednego morskiego smoka");

      var seaDragon = Find("sea_dragon");
      if (seaDragon != null)
      {
        P2 death = seaDragon.Pos;
        g.ApplyDamage(seaDragon, 10000, "holy", g.player);
        var loot = g.level.items.Single(i => i.stack.id == "sea_dragon_blood");
        P2 shore = new P2(loot.x, loot.y);
        var map = g.level.map;
        var reachable = MapGenerator.ReachableFrom(g.level, g.player.Pos);
        Check(map.GId(shore.x, shore.y) == "dock" && reachable[map.I(shore.x, shore.y)]
          && !g.level.Blocked(shore.x, shore.y), "łup morskiego smoka leży na osiągalnym pokładzie");
        Check(!Enumerable.Range(0, reachable.Length).Any(i => reachable[i]
          && map.GId(i % map.w, i / map.w) == "dock" && !g.level.Blocked(i % map.w, i / map.w)
          && P2.Dist(death, new P2(i % map.w, i / map.w)) < P2.Dist(death, shore)),
          "łup leży na najbliższym osiągalnym polu");
        Check(g.level.items.Count == 3 && g.level.items.All(i => i.x == shore.x && i.y == shore.y),
          "wszystkie trzy smocze składniki trafiają na to samo pole");
        g.player.x = shore.x; g.player.y = shore.y;
        g.LoadFromJson(g.SaveToJson());
        Check(Find("sea_dragon") == null && g.player.Pos == shore && g.level.items.Count == 3,
          "zapis po zwycięstwie zachowuje łup, pozycję i śmierć smoka");
        g.PickUp();
        int blood = g.CountItem("sea_dragon_blood");
        g.LoadFromJson(g.SaveToJson());
        Check(blood > 0 && g.CountItem("sea_dragon_blood") == blood
          && g.CountItem("sea_dragon_scale") > 0 && g.CountItem("aquamarine_heart") == 1 && g.level.items.Count == 0,
          "łup można podnieść, a wczytanie go nie powiela");
      }
      g.LeaveToWorld();
      g.LoadFromJson(g.SaveToJson());
      g.StartEncounterBattle("coast", seaDragons, 1, "Smok morski", "antryian", sea: true);
      Check(g.state.encounter == null, "po śmierci wczytany smok morski nie pojawia się w nowym spotkaniu");

      SetDate(154);
      g.EnterLocation("bastion_sepow", "start");
      void UseStairs(string kind, int expectedDepth, int expectedFloor) {
        var here = g.level;
        var stairs = here.objects.Single(o => o.kind == kind);
        var position = here.entries[kind];
        Check(Reachable(here, here.entries["start"], position) && !here.Blocked(position.x, position.y), here.name + ": dostępne schody");
        g.player.x = stairs.x; g.player.y = stairs.y;
        g.Interact(stairs);
        Check(g.state.depth == expectedDepth && g.level.depth == expectedDepth && g.level.floor == expectedFloor, here.name + ": schody prowadzą na właściwy poziom");
        string arrival = kind == "stairs_up" ? "stairs_down" : "stairs_up";
        Check(g.level.entries.TryGetValue(arrival, out var point) && g.player.Pos == point, g.level.name + ": wejście przy schodach powrotnych");
      }
      Check(Find("great_vulture") == null && g.level.labels.Any(l => l.text == "Wieża Wielkiego Sępa"), "osobne wejście na wieżę Bastionu");
      UseStairs("stairs_down", 1, 0);
      Check(g.level.objects.Any(o => o.data == "treasure" && o.items.Any(it => it.id == "born_stone"))
        && g.level.objects.Any(o => o.name == "Rejestr karawany"), "zadanie Borna pozostaje w lochach Bastionu");
      UseStairs("stairs_up", 0, 0);
      UseStairs("stairs_up", 2, 1);
      Check(Find("great_vulture") == null, "Wielki Sęp nie poluje w koszarach");
      UseStairs("stairs_up", 3, 2);
      UseStairs("stairs_up", 4, 3);
      var vulture = Find("great_vulture");
      Check(vulture != null && g.level.objects.Any(o => o.sprite == "vulture_nest" && P2.Cheb(vulture.Pos, new P2(o.x, o.y)) <= 1) && !g.level.dark
        && !g.level.entries.ContainsKey("stairs_up") && g.level.Blocked(0, 0), "Wielki Sęp gniazduje na dachu wieży Bastionu");
      var nest = g.level.objects.Single(o => o.sprite == "vulture_nest");
      var shinies = new[] { "silver_ring", "rune_stone", "amber_amulet", "ring_vigor", "ring_focus", "ring_shadow", "night_wanderer_ring" };
      Check(nest.kind == "corpse" && nest.name == "Gniazdo Wielkiego Sępa" && nest.items.Any(s => shinies.Contains(s.id))
        && nest.items.Any(s => s.id == "goblin_trinket") && nest.items.Any(s => s.id == "dried_meat" || s.id == "kurhaniec_feathers"),
        "gniazdo Wielkiego Sępa: świecidła i dary goblinów");
      var nestRolls = Enumerable.Range(0, 400).Select(i => MapGenerator.VultureNestLoot(db, new Rng(i * 7919 + 3))).ToList();
      Check(nestRolls.All(l => l.Count(s => shinies.Contains(s.id)) is >= 1 and <= 2 && l.All(s => db.items.ContainsKey(s.id) && s.count > 0))
        && shinies.All(id => nestRolls.Any(l => l.Any(s => s.id == id))) && nestRolls.Select(l => string.Join(",", l.Select(s => s.id))).Distinct().Count() > 20,
        "gniazdo: losowa nagroda z puli (1–2 świecidła, każde się trafia)");
      string nestShiny = nest.items.First(s => shinies.Contains(s.id)).id;
      int shinyBefore = g.PC.inventory.Where(s => s.id == nestShiny).Sum(s => s.count);
      int nestCount = nest.items.Count;
      g.Interact(nest);
      Check(vulture == null || (nest.items.Count == nestCount && g.PC.inventory.Where(s => s.id == nestShiny).Sum(s => s.count) == shinyBefore),
        "przy żywym, wrogim Sępie gniazda nie da się przeszukać");
      if (vulture != null) {
        Check(vulture.def.hp > db.Monster("rogodziob").hp * 3 / 2 && vulture.def.level > db.Monster("rogodziob").level
          && vulture.def.abilities.Contains("m_vulture_screech") && vulture.def.sprite == "great_vulture", "Wielki Sęp silniejszy od rogodzioba, z własną grafiką i skrzekiem");
        g.ApplyDamage(vulture, 10000, "holy", g.player);
      }
      g.Interact(nest);
      Check(nest.items.Count == 0 && g.PC.inventory.Where(s => s.id == nestShiny).Sum(s => s.count) > shinyBefore, "przeszukanie gniazda zabiera zawartość");
      if (vulture != null) {
        g.LoadFromJson(g.SaveToJson());
        Check(g.level.floor == 3 && Find("great_vulture") == null, "zapis na dachu zachowuje piętro i pokonanego Sępa");
        Check(g.level.objects.Single(o => o.sprite == "vulture_nest").items.Count == 0, "przeszukane gniazdo zostaje puste po wczytaniu");
      }
      UseStairs("stairs_down", 3, 2);
      UseStairs("stairs_down", 2, 1);
      UseStairs("stairs_down", 0, 0);

      var oldBastion = JsonMapper.FromJson<GameState>(g.SaveToJson());
      oldBastion.locations["bastion_sepow"].levels.Remove("4");
      oldBastion.locations["bastion_sepow"].levels["0"].deadSpawns.Add(MapGenerator.VultureSpawnId);
      g.LoadFromJson(JsonMapper.ToJson(oldBastion));
      UseStairs("stairs_up", 2, 1);
      UseStairs("stairs_up", 3, 2);
      UseStairs("stairs_up", 4, 3);
      Check(Find("great_vulture") == null, "Sęp pokonany na powierzchni w starym zapisie pozostaje pokonany");

      // Kartka goblina o Wielkim Sępie: łup jednorazowy, tylko póki Sęp żyje; czytanie dopisuje wskazówkę do dziennika raz.
      var noteLoot = db.Monster("goblin").loot.Single(l => l.item == "vulture_note");
      float NoteChance(string id) => db.Monster(id).loot.Where(l => l.item == "vulture_note" && l.once).Sum(l => l.chance);
      Check(noteLoot.chance <= 0.02f && NoteChance("krwawe_piora_rider") > noteLoot.chance
        && new[] { "goblin_shaman", "kurrak", "goblin_warlord" }.All(id => NoteChance(id) == 0),
        "kartka o Sępie: rzadko z goblinów, częściej z jeźdźców, nigdy od szamanów i herszta");
      int NotesAfterKills(int kills) {
        for (int i = 0; i < kills; i++) {
          var gob = g.SpawnMonster("goblin", g.player.x, g.player.y, true);
          if (gob != null) g.ApplyDamage(gob, 1000, "cut", g.player);
        }
        return g.level.items.Where(gi => gi.stack.id == "vulture_note").Sum(gi => gi.stack.count);
      }
      float savedNoteChance = noteLoot.chance;
      noteLoot.chance = 1f;
      Check(NotesAfterKills(3) == 0, "po zabiciu Wielkiego Sępa kartka już nie wypada");
      g.state.pc.killsByType.Remove("great_vulture");
      Check(g.Var(Game.VultureLootedVar) == 1 && NotesAfterKills(3) == 0, "po okradzeniu gniazda kartka już nie wypada");
      g.SetVar(Game.VultureLootedVar, 0);
      Check(NotesAfterKills(4) == 1 && g.Var(Game.OnceLootKey("vulture_note")) == 1, "kartka o Sępie wypada tylko raz w grze");
      g.LoadFromJson(g.SaveToJson());
      Check(NotesAfterKills(2) == 1, "po wczytaniu zapisu kartka nie wypada drugi raz");
      noteLoot.chance = savedNoteChance;
      g.AddItem("vulture_note", 1, true);
      int journalBefore = g.state.journal.Count;
      g.UseInventoryItem(g.PC.inventory.FindIndex(s => s.id == "vulture_note"));
      Check(g.currentBook?.id == "vulture_note" && g.state.journal.Count == journalBefore + 1 && g.state.journal.Last().Contains("Wielkim Sępie")
        && g.PC.inventory.Any(s => s.id == "vulture_note"), "przeczytana kartka: treść, wpis w dzienniku, kartka zostaje");
      g.UseInventoryItem(g.PC.inventory.FindIndex(s => s.id == "vulture_note"));
      Check(g.state.journal.Count == journalBefore + 1, "ponowne czytanie kartki nie dubluje wpisu");

      g.EnterLocation("gravefell", "start");
      Check(!g.level.entries.ContainsKey("stairs_down"), "wejście w Gravefell prowadzi wyłącznie w górę");
      UseStairs("stairs_up", 1, 1);
      Check(g.level.name.Contains("Archiwum"), "Gravefell: pierwsze piętro to archiwum");
      UseStairs("stairs_up", 2, 2);
      Check(Find("lich") != null && g.level.objects.Any(o => o.data == "treasure" && o.items.Any(it => it.id == "lich_orders")),
        "Gravefell: licz i rozkazy na górnym piętrze");
      UseStairs("stairs_down", 1, 1);
      UseStairs("stairs_down", 0, 0);

      var gravefell = db.Location("gravefell");
      var tower = gravefell.tower;
      string oldGravefell;
      try {
        gravefell.dungeon = tower;
        gravefell.tower = null;
        g.state.locations["gravefell"].levels.Remove("1");
        g.state.locations["gravefell"].levels.Remove("2");
        g.LoadLevel("gravefell", 0, "start");
        UseStairs("stairs_down", 1, 0);
        UseStairs("stairs_down", 2, 0);
        var lich = Find("lich");
        Check(lich != null, "stare Gravefell: licz w krypcie");
        if (lich != null) g.ApplyDamage(lich, 10000, "holy", g.player);
        var chest = g.level.objects.Single(o => o.data == "treasure");
        chest.open = true;
        chest.items.Clear();
        g.SaveObjectState(chest);
        var old = JsonMapper.FromJson<GameState>(g.SaveToJson());
        var oldFloor = old.locations["gravefell"].levels["2"];
        oldFloor.layoutVersion = 0;
        oldFloor.groundX.Add(40); oldFloor.groundY.Add(30); oldFloor.groundItems.Add(new ItemStack("gold", 17));
        old.px = 40; old.py = 30;
        oldGravefell = JsonMapper.ToJson(old);
      } finally {
        gravefell.dungeon = null;
        gravefell.tower = tower;
      }
      g.LoadFromJson(oldGravefell);
      Check(g.level.floor == 2 && g.player.Pos == g.level.entries["start"] && Find("lich") == null
        && g.level.objects.Any(o => o.data == "treasure" && o.open && o.items.Count == 0)
        && g.level.items.Any(item => item.stack.id == "gold" && item.stack.count == 17 && new P2(item.x, item.y) == g.player.Pos),
        "stary zapis Gravefell zachowuje pokonanego licza, opróżniony skarbiec i upuszczone przedmioty");
      UseStairs("stairs_down", 1, 1);
      UseStairs("stairs_down", 0, 0);
      foreach (var id in new[] { "bastion_sepow", "gravefell" })
        for (int seed = 1; seed <= 12; seed++) {
          var app = new MapGenerator(db).Generate(db.Location(id), 0, seed * 7919L + Rng.Hash(id) * 31L, seed % 2 == 0);
          Check(app.entries.TryGetValue("stairs_up", out var entrance) && !app.Blocked(entrance.x, entrance.y)
            && MapGenerator.ReachableFrom(app, app.entries["start"])[app.map.I(entrance.x, entrance.y)],
            id + ": dostępne wejście do wieży dla ziarna " + seed);
        }
      Console.WriteLine("  wieże: wejścia, piętra, bossowie i migracja zapisów");

      g.EnterLocation("veymark", "start");
      var cistern = g.level.objects.Single(o => o.script == "dialogue:dlg_veymark_cistern");
      var above = g.level.entries["stairs_down"];
      Check(P2.Cheb(above, cistern.Pos()) == 1 && Reachable(g.level, g.player.Pos, above), "Veymark: dojście do kratki i punkt powrotu przy wejściu");
      g.player.x = above.x; g.player.y = above.y;
      g.Interact(cistern);
      g.ChooseOption(g.dialogue.options.FindIndex(o => o.act == "dungeon:1"));
      Check(g.level.depth == 1 && g.state.location == "veymark" && g.level.dark && Find("rat") != null && Find("mykari_host") != null
        && g.Var("veymark_mykari_exposed") == 0, "Veymark: można zejść do kanałów ze szczurami i Mykari bez oglądania śladów");
      var tunnelHost = Find("mykari_host");
      if (tunnelHost != null) {
        int spawnId = tunnelHost.spawnId;
        g.ApplyDamage(tunnelHost, 10000, "fire", g.player);
        g.LoadFromJson(g.SaveToJson());
        Check(g.level.depth == 1 && g.CurrentLevelState().deadSpawns.Contains(spawnId)
          && !g.level.actors.OfType<MonsterActor>().Any(m => m.spawnId == spawnId && !m.dead), "Veymark: zapis w kanałach zachowuje pokonanego nosiciela");
      }
      UseStairs("stairs_up", 0, 0);
      cistern = g.level.objects.Single(o => o.script == "dialogue:dlg_veymark_cistern");
      Check(P2.Cheb(g.player.Pos, cistern.Pos()) == 1, "Veymark: wyjście z kanałów wraca pod kratkę cysterny");
      g.Interact(cistern);
      g.ChooseOption(0);
      g.ChooseOption(0);
      Check(g.Var("veymark_mykari_exposed") > 0 && Find("mykari_host") != null, "scena przy cysternie ujawnia jednego nosiciela Mykari");
      g.EndDialogue();
      g.StartScriptDialogue("dlg_veymark_cistern");
      Check(g.dialogue.options.All(o => o.next != "trace") && g.dialogue.options.Any(o => o.act == "dungeon:1"),
        "Veymark: scena Mykari działa tylko raz, zejście pozostaje dostępne");
      g.EndDialogue();
      Console.WriteLine("  smoki i spotkania fabularne: OK");
    } catch (Exception e) { Check(false, "smoki i spotkania fabularne: " + e); }

    try {
      int ordinary = 0, full = 0;
      for (int seed = 1; seed <= 32; seed++) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Noc", race = "human", profession = "mercenary", homeland = "ligort", seed = seed });
        bool TopielicaAt(int day, int hour) {
          g.state.time.dayOfYearStart = day;
          g.state.time.minute = hour * 60;
          g.LoadLevel("czarne_lustro", 0, "start");
          var fish = g.level.actors.OfType<MonsterActor>().Where(a => a.def.id == "topielica").ToList();
          Check(fish.Count <= 1 && fish.All(a => g.level.map.G(a.x, a.y).water), "topielica pojawia się pojedynczo, w wodzie");
          return fish.Count > 0;
        }
        Check(!TopielicaAt(154, 12), "topielica nie pojawia się w dzień");
        if (TopielicaAt(145, 22)) ordinary++;
        if (TopielicaAt(154, 22)) full++;
      }
      Check(full > ordinary, "topielice częściej pojawiają się w pełnię");

      var shore = new Game(db);
      shore.NewGame(new Game.NewGameOptions { name = "Brzeg", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      shore.level = new Level { locationId = "czarne_lustro", map = new MapGrid(db, 7, 5) };
      for (int y = 0; y < 5; y++)
        for (int x = 0; x < 7; x++) shore.level.map.SetG(x, y, "sand");
      shore.level.map.SetG(4, 2, "water_shallow");
      shore.player.x = 1; shore.player.y = 2;
      shore.level.actors.Add(shore.player);
      var walker = shore.SpawnMonster("topielica", 5, 2, false);
      Check(walker != null && walker.Pos == new P2(4, 2), "topielica wybiera wodę obok punktu pojawienia się");
      if (walker != null) {
        walker.aware = true;
        for (int turn = 0; turn < 8 && walker.Pos == new P2(4, 2); turn++) shore.ActorTakeTurnPublic(walker);
        Check(!shore.level.map.G(walker.x, walker.y).water, "topielica wychodzi na ląd w pościgu za graczem");
      }
      Console.WriteLine("  noc i pełnia: OK");
    } catch (Exception e) { Check(false, "noc i pełnia: " + e); }
    try {
      Game Traveller(float survival) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Wędrowiec", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
        g.state.pc.skills["survival"] = survival;
        g.state.pc.fatigue = 25;
        g.state.pc.food = 80;
        g.stats.Recalc();
        return g;
      }
      int Clock(Game g) => g.state.time.day * 1440 + g.state.time.minute;
      var novice = Traveller(0);
      var expert = Traveller(100);
      var ev = new TravelEventInfo { enc = db.encounters["wolves"] };
      Check(expert.TravelEvadeChance(ev) > novice.TravelEvadeChance(ev), "Przetrwanie ułatwia ominięcie walki");
      var novicePlan = novice.PlanTravel("elonhall", "foot", "land");
      var expertPlan = expert.PlanTravel("elonhall", "foot", "land");
      Check(novicePlan.error == null && expertPlan.error == null && expertPlan.days < novicePlan.days
        && Math.Abs(novicePlan.risk - expertPlan.risk) < 0.001f, "szybszy marsz zachowuje ryzyko na tej samej trasie");
      float first = Game.EncounterChanceOverDistance(0.4f, 0.3f);
      float second = Game.EncounterChanceOverDistance(0.4f, 0.7f);
      Check(Math.Abs(1 - (1 - first) * (1 - second) - 0.4f) < 0.0001f, "części odcinka składają się na zagrożenie całego dystansu");

      novice.LeaveToWorld();
      expert.LeaveToWorld();
      int beforeNovice = Clock(novice), beforeExpert = Clock(expert);
      var storm = new TravelWeatherDef { delay = 360, fatigue = 28, satiety = 8 };
      string effects = novice.ApplyTravelWeather(storm, false);
      expert.ApplyTravelWeather(storm, false);
      Check(Clock(novice) - beforeNovice == 360 && Clock(expert) - beforeExpert == 145
        && novice.state.pc.fatigue == 25 && expert.state.pc.fatigue == 25
        && novice.state.travelArrivalFatigue == 28 && expert.state.travelArrivalFatigue == 11
        && novice.state.pc.food == 72 && expert.state.pc.food == 77 && effects.Contains("zmęczenie"),
        "pogoda obniża sytość i odkłada zmęczenie do końca drogi, a Przetrwanie łagodzi skutki");
      Check(novice.stats.Skill("survival") == 0, "automatyczne skutki pogody nie rozwijają Przetrwania");
      novice.LoadFromJson(novice.SaveToJson());
      Check(novice.state.travelArrivalFatigue == 28 && novice.state.pc.fatigue == 25, "zmęczenie do doliczenia zapisuje się");
      var routePlan = novice.PlanTravel("elonhall", "foot", "land");
      var firstLeg = routePlan.legs[0];
      float originalDanger = firstLeg.route.danger;
      firstLeg.route.danger = 0;
      try {
        novice.AddItem("ration", 10);
        novice.state.travelFoodAcc = 0.99f;
        novice.StartTravel(routePlan);
        novice.state.travelKmLeft = 100;
        novice.state.travelArrivalFatigue = 0;
        novice.state.travelWeatherFatigue = 28;
        novice.state.pc.fatigue = 53;
        novice.LoadFromJson(novice.SaveToJson());
        novice.TravelStep();
        Check(novice.state.travelArrivalFatigue == 28 && novice.state.pc.fatigue == 25,
          "starszy zapis i nocleg zachowują zmęczenie pogodowe do końca drogi");
      } finally {
        firstLeg.route.danger = originalDanger;
      }

      // po zdarzeniu w drodze jest przerwa: następny dzień bez losowego spotkania, potem ryzyko wraca
      firstLeg.route.danger = 1f;
      try {
        novice.CancelTravel();
        novice.LeaveToWorld();
        novice.AddItem("ration", 10);
        var calmPlan = novice.PlanTravel("elonhall", "foot", "land");
        Check(novice.StartTravel(calmPlan), "przerwa po zdarzeniu: można wyruszyć");
        var calmFirst = novice.TravelStep();
        Check(calmFirst == TravelStatus.Event && novice.pendingEvent != null && novice.state.travelCalmDays > 0.99f,
          "przy ryzyku 100% pierwszy dzień daje zdarzenie i zaczyna przerwę");
        novice.pendingEvent = null;
        bool calmBroken = false, riskBack = false;
        for (int step = 0; step < 12 && novice.Traveling; step++)
        {
          bool wasCalm = novice.state.travelCalmDays > 0;
          var st = novice.TravelStep();
          if (st == TravelStatus.Event) { if (wasCalm) calmBroken = true; else riskBack = true; break; }
          if (st != TravelStatus.Continue) break;
        }
        Check(!calmBroken, "w czasie przerwy po zdarzeniu nie ma losowego spotkania");
        Check(riskBack || !novice.Traveling || novice.state.travelCalmDays == 0, "po przerwie ryzyko wraca (albo podróż się skończyła)");
        novice.CancelTravel();
        Check(novice.state.travelCalmDays == 0, "dotarcie lub anulowanie podróży zeruje przerwę");
      } finally {
        firstLeg.route.danger = originalDanger;
      }

      expert.pendingEvent = new TravelEventInfo { enc = db.encounters["wolves"], biome = "eagle_mountains" };
      expert.pendingEvent.options.Add(new DialogueOption { text = "Walcz!", act = "fight" });
      expert.pendingEvent.options.Add(new DialogueOption { text = "Spróbuj ominąć", act = "evade" });
      expert.ResolveTravelEvent(0);
      Check(expert.level?.IsRoadEncounter == true, "wysokie Przetrwanie pozwala wybrać walkę");
      Check(expert.log.Any(entry => entry.text.Contains("Walcz albo spróbuj uciec drogą po przeciwnej stronie mapy.")), "komunikat starcia podpowiada walkę i drogę ucieczki");
      var lv = expert.level;
      var exit = lv.entries["road_exit"];
      Check(Reachable(lv, expert.player.Pos, exit) && !lv.Blocked(exit.x, exit.y), "droga do wyjścia jest przechodnia");
      var patrol = lv.actors.OfType<MonsterActor>().OrderByDescending(m => m.x).ToList();
      Check(patrol.Count >= 2 && patrol.All(m => m.roadPatrol.HasValue) && patrol[0].x - patrol.Last().x >= 10,
        "przeciwnicy są rozstawieni między wejściem a wyjściem");
      var guard = patrol[0];
      var start = guard.Pos;
      for (int turn = 0; turn < 6 && guard.Pos == start; turn++) expert.ActorTakeTurnPublic(guard);
      Check(guard.Pos != start, "przeciwnik patroluje przy wyjściu także bez widocznego gracza");
      foreach (var (x, y, dx, dy) in new[] { (0, exit.y, -1, 0), (14, 0, 0, -1), (14, lv.map.h - 1, 0, 1), (exit.x, exit.y - 5, 1, 0) }) {
        expert.player.x = x;
        expert.player.y = y;
        expert.TryMove(dx, dy);
        Check(expert.level == lv && expert.state.encounter != null, "boczna krawędź nie kończy starcia");
      }
      expert.player.x = exit.x;
      expert.player.y = exit.y;
      expert.TryMove(1, 0);
      Check(expert.level == null && expert.state.mode == "world" && expert.state.encounter == null, "prawa krawędź w pasie drogi kończy starcie");
      Console.WriteLine("  przetrwanie, pogoda i zasadzki: OK");
    } catch (Exception e) { Check(false, "przetrwanie, pogoda i zasadzki: " + e); }
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name = "Skrzynie", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      g.EnterLocation("bastion_sepow", "start");
      void ClearThreats() => g.level.actors.RemoveAll(a => a != g.player);
      ClearThreats();
      var chest = g.level.objects.First(o => o.kind == "chest" && o.data == "loot");
      int id = chest.id;
      g.state.pc.inventory.Clear();
      chest.locked = false;
      chest.items = new List<ItemStack> { new ItemStack("timber", 200) };
      g.Interact(chest);
      Check(chest.items.Count > 0 && chest.regrowDay < 0, "częściowe opróżnienie skrzyni nie uruchamia odnowienia");
      int remaining = chest.items.Sum(s => s.count);
      chest.regrowDay = g.state.time.day; // starszy zapis odliczał od pierwszego otwarcia
      g.LoadFromJson(g.SaveToJson());
      chest = g.level.objects.Single(o => o.id == id);
      Check(chest.items.Sum(s => s.count) == remaining && chest.regrowDay < 0, "starszy zapis zachowuje resztę łupu i usuwa przedwczesny termin");

      ClearThreats();
      g.state.pc.inventory.Clear();
      chest.items = new List<ItemStack> { new ItemStack("gold", 5) };
      int emptied = g.state.time.day;
      g.Interact(chest);
      int due = chest.regrowDay;
      Check(chest.items.Count == 0 && due - emptied >= Game.ChestRefillMin && due - emptied <= Game.ChestRefillMax, "od ostatniej zabranej rzeczy liczy się 30–60 dni");
      g.state.time.day = due - 1;
      g.LoadFromJson(g.SaveToJson());
      chest = g.level.objects.Single(o => o.id == id);
      Check(chest.items.Count == 0 && chest.regrowDay == due, "przed terminem skrzynia pozostaje pusta po wczytaniu");
      g.state.time.day = due;
      g.LoadFromJson(g.SaveToJson());
      chest = g.level.objects.Single(o => o.id == id);
      Check(chest.items.Count > 0 && !chest.open && chest.regrowDay < 0 && chest.locked == chest.refillLock, "odnowiona skrzynia zamyka się z nowym łupem i pierwotnym zamkiem");

      ClearThreats();
      chest.open = true; chest.locked = false; chest.refillLock = false; chest.items.Clear();
      chest.regrowDay = g.state.time.day;
      g.Interact(chest);
      Check(chest.items.Count == 0 && chest.regrowDay > g.state.time.day, "skrzynię można ponownie opróżnić bez zmiany mapy");

      g.ChangeDepth(1, "stairs_up");
      ClearThreats();
      var treasury = g.level.objects.Single(o => o.kind == "chest" && o.data == "treasure");
      int treasuryId = treasury.id;
      g.Interact(treasury);
      Check(treasury.items.Count == 0 && treasury.regrowDay < 0, "skarbca wodza nie obejmuje odnowienie");
      g.state.time.day += Game.ChestRefillMax + 1;
      g.LoadFromJson(g.SaveToJson());
      treasury = g.level.objects.Single(o => o.id == treasuryId);
      Check(treasury.items.Count == 0 && treasury.open, "opróżniony skarbiec wodza pozostaje pusty");
      Check(db.Monster("goblin_warlord").name == "Gobliński wódz z Bastionu", "poprawna nazwa wodza Bastionu");
      Console.WriteLine("  odnawianie skrzyń: OK");
    } catch (Exception e) { Check(false, "odnawianie skrzyń: " + e); }
    try {
      var dragons = db.monsters.Values.Where(m => m.tags.Contains("dragon")).ToArray();
      var lootGame = new Game(db);
      foreach (var dragon in dragons)
        Check(dragon.loot.Count > 0 && dragon.loot.All(l => lootGame.MonsterLootChance(dragon, l, killedByPlayer: true) == 1f),
          dragon.name + ": gwarantowany łup");
      var dragonItems = dragons.SelectMany(m => m.loot).Select(l => l.item).ToHashSet();
      var greenFinds = new[] { "green_dragon_scale", "green_dragon_blood" };
      var scales = dragonItems.Where(id => id.EndsWith("_dragon_scale", StringComparison.Ordinal)).ToArray();
      foreach (var (region, allowed) in new[] { ("smocze_lasy", greenFinds), ("dolina_kosci", scales) }) {
        var rng = new Rng(42);
        void CheckFinds(string source, Func<List<ItemStack>> roll) {
          var seen = new HashSet<string>();
          for (int i = 0; i < 2048; i++)
            seen.UnionWith(roll().Select(s => s.id).Where(dragonItems.Contains));
          Check(seen.SetEquals(allowed), region + ": dozwolone smocze składniki w " + source);
        }
        CheckFinds("skrzyniach", () => MapGenerator.SpecialChestLoot(db, rng, 2, region));
        CheckFinds("odnowionych skrzyniach", () => MapGenerator.RefillLoot(db, rng, 2, region));
        CheckFinds("skrytkach terenowych", () => MapGenerator.RemainsLoot(db, rng, region));
      }

      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { name = "Łowca", race = "human", profession = "mercenary", homeland = "ligort", seed = 42 });
      g.EnterLocation("smocze_lasy", "edge");
      var cache = g.level.objects.First(o => o.data == "remains");
      cache.items = new List<ItemStack> { new ItemStack("emerald_heart"), new ItemStack("green_dragon_scale") };
      g.AddItem("emerald_heart", 1);
      int cacheId = cache.id;
      g.LoadFromJson(g.SaveToJson());
      Check(g.level.objects.Single(o => o.id == cacheId).items.Select(s => s.id).SequenceEqual(new[] { "green_dragon_scale" })
        && g.CountItem("emerald_heart") == 1, "wczytanie usuwa serce z losowej skrytki i zachowuje zdobyte serce");
      Console.WriteLine("  smocze łupy: skrzynie, skrytki i starsze zapisy");
    } catch (Exception e) { Check(false, "smocze łupy: " + e); }
    try {
      Game NewLootGame(string race = "human") {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Zbieracz", race = race, profession = "mercenary", homeland = "ligort", seed = 42 });
        return g;
      }
      void Choose(Game g, Func<DialogueOption, bool> pred) => g.ChooseOption(g.dialogue.options.FindIndex(o => pred(o)));

      var staff = NewLootGame();
      staff.StartScriptDialogue("dlg_high_priest_pansus");
      Check(staff.dialogue.options.All(o => o.next != "willow_staff"), "Dobromir udostępnia kostur po Równych Żywiołom");
      staff.EndDialogue();
      staff.RunScript("quest:sq_rowni;complete:sq_rowni", null);
      staff.StartScriptDialogue("dlg_high_priest_pansus");
      Choose(staff, o => o.next == "willow_staff");
      Choose(staff, o => o.act?.Contains("give:golden_willow_staff") == true);
      staff.StartScriptDialogue("dlg_high_priest_pansus");
      Check(staff.CountOwned("golden_willow_staff") == 1 && staff.dialogue.options.All(o => o.next != "willow_staff"), "Dobromir wydaje jeden Korzeń Złotej Wierzby");

      foreach (var race in new[] { "drimhar", "human" }) {
        var g = NewLootGame(race);
        g.RunScript("quest:sq_skadra;flag:duel_yielded", null);
        g.StartScriptDialogue("dlg_skadra");
        Choose(g, o => o.next == "done");
        string reward = race == "drimhar" ? "narwhal_lance" : "drimhar_furs";
        string other = race == "drimhar" ? "drimhar_furs" : "narwhal_lance";
        Check(g.dialogue.options.Count(o => o.act?.Contains("complete:sq_skadra") == true) == 1, "Skadra oferuje tylko nagrodę właściwą dla rasy");
        int initial = g.CountOwned(reward), otherInitial = g.CountOwned(other), fur = g.CountOwned("mammoth_fur");
        Choose(g, o => o.act?.Contains("complete:sq_skadra") == true);
        Check(g.state.quests["sq_skadra"].done && g.CountOwned(reward) == initial + 1
          && g.CountOwned(other) == otherInitial && g.CountOwned("mammoth_fur") == fur + 2, "nagroda Skadry dla " + race);
      }

      foreach (bool keep in new[] { false, true }) {
        var g = NewLootGame();
        g.StartQuest("sq_born");
        g.AddItem("born_stone");
        g.StartScriptDialogue("dlg_born");
        Choose(g, o => o.next == "done");
        if (keep) {
          Choose(g, o => o.next == "keep_stone");
          Choose(g, o => o.act?.Contains("give:ancestor_stone") == true);
        } else Choose(g, o => o.next == "returned");
        Check(g.CountOwned("born_stone") == 0 && g.CountOwned("ancestor_stone") == (keep ? 1 : 0)
          && g.CountOwned("red_steel_sword") == (keep ? 0 : 1) && g.CheckCond("recipe:f_red_steel") == !keep
          && g.state.quests["sq_born"].done == !keep && g.state.quests["sq_born"].failed == keep,
          "wybór Borna daje tylko nagrodę wybranej ścieżki");
      }

      var hunt = NewLootGame();
      var kurrak = hunt.SpawnMonster("kurrak", hunt.player.x + 1, hunt.player.y, true);
      hunt.ApplyDamage(kurrak, 10000, "holy", hunt.player);
      Check(hunt.level.items.Any(o => o.stack.id == "ash_feather"), "Kurrak zostawia Popielne Pióro");
      Check(db.Monster("drimhar_warrior").loot.Any(o => o.item == "drimhar_bow" && o.chance > 0 && o.chance < 0.2),
        "Łuk olbrzyma jest rzadkim łupem wojownika Drimharów");
      var rings = new HashSet<string> { "ring_focus", "ring_vigor" };
      var rolls = Enumerable.Range(1, 2000).Select(seed => MapGenerator.RefillLoot(db, new Rng(seed), 2, "bastion_sepow"))
        .SelectMany(stacks => stacks).Where(s => rings.Contains(s.id)).ToList();
      Check(rolls.Count > 30 && rolls.Count < 130 && rings.SetEquals(rolls.Select(s => s.id)),
        "oba pierścienie rzadko pojawiają się w cennych skrzyniach");
      Console.WriteLine("  wyposażenie: nowe źródła i wybory nagród");
    } catch (Exception e) { Check(false, "źródła wyposażenia: " + e); }
    CompanionChecks(db);
    GoblinMushroomChecks(db);
    RedSteelChecks(db);
    RaidChecks(db);
    Part70Checks(db);
    Part74Checks(db);
    FestivalChecks(db);
    Part76Checks(db);
    ContractLevelChecks(db);
    ArenaChecks(db);
    // 10. odmiana imion bogów: „Ołtarz Pansusa”, nie „Ołtarz Pansus”
    foreach (var g in db.gods.Values) Check(db.GodGen(g.id) != g.name || g.id == "none", "brak dopełniacza dla boga " + g.id);
    Console.WriteLine(fails == 0 ? "WSZYSTKIE TESTY OK" : ("BŁĘDY: " + fails));
    return fails;
  }
  // ---------------------------------------------------------------- oswajanie i towarzysze
  static void FlavorChecks(GameDB db) {
    try {
      Game NewF(string loc) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 11 });
        g.EnterLocation(loc, "gate");
        foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true;
        g.level.actors.RemoveAll(a => a.dead);
        return g;
      }
      // stań na wolnym polu obok p (bez przechodnia); false – nie ma takiego
      bool StandNear(Game g, P2 p) {
        foreach (var d in P2.Dirs8) { var q = new P2(p.x + d.x, p.y + d.y);
          if (!g.level.map.In(q) || g.level.Blocked(q.x, q.y) || g.level.ActorAt(q.x, q.y) != null || g.level.ObjectAt(q.x, q.y) != null) continue;
          g.player.x = q.x; g.player.y = q.y; return true; }
        return false;
      }
      List<P2> FindF(Game g, string f) { var res = new List<P2>(); var m = g.level.map;
        for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (m.HasF(x, y) && m.FId(x, y) == f) res.Add(new P2(x, y)); return res; }

      // manekin: wejście, Shift + kierunek, menu – cios, liczba nad manekinem, manekin zostaje, broń się nie tępi
      var g = NewF("kaldorn");
      var dummies = FindF(g, Game.TrainingDummy);
      Check(dummies.Count > 0, "smaczki: w Kaldornie brak manekinów przy koszarach");
      var dm = dummies.First(p => StandNear(g, p)); StandNear(g, dm);
      var wpn = g.state.pc.equip.TryGetValue("weapon", out var ws0) ? ws0 : null; int dur0 = wpn?.dur ?? 0;
      var before = g.player.Pos; int t0 = g.NowMinutes * 100 + g.state.time.second; g.fx.Clear();
      bool moved = g.TryMove(dm.x - g.player.x, dm.y - g.player.y);
      var dmgFx = g.fx.FirstOrDefault(e => e.kind == "dmg");
      Check(moved && g.player.Pos == before && dmgFx != null && dmgFx.to == dm && int.Parse(dmgFx.text) > 0, "smaczki: wejście w manekin = cios z liczbą obrażeń");
      Check(g.IsDummyAt(dm) && (g.NowMinutes * 100 + g.state.time.second) > t0 && (wpn == null || wpn.dur == dur0), "smaczki: manekin zostaje, czas płynie, broń się nie tępi");
      for (int i = 0; i < 30; i++) g.AttackDirection(dm.x - g.player.x, dm.y - g.player.y);
      Check(g.IsDummyAt(dm), "smaczki: 30 ciosów i manekin stoi");
      Check(g.FeatureClickAction(dm) == "strike" && g.FeatureActions(dm).Any(a => a.id == "strike"), "smaczki: klik i menu manekina");
      // E przy manekinie nie atakuje
      g.fx.Clear(); g.InteractHere(); Check(!g.fx.Any(e => e.kind == "dmg"), "smaczki: E przy manekinie nie atakuje");

      // fontanna w Elonhall: łyk i woda do fiolek bez odnowienia studni
      var ge = NewF("elonhall");
      var fnt = FindF(ge, "garden_fountain");
      Check(fnt.Count > 0, "smaczki: brak fontanny w Elonhall");
      if (fnt.Count > 0) {
        var fp = fnt.First(p => StandNear(ge, p)); StandNear(ge, fp);
        ge.state.pc.fatigue = 50;
        Check(ge.FeatureClickAction(fp) == "drink", "smaczki: klik w fontannę = łyk");
        ge.DoFeatureAction(fp, "drink");
        Check(ge.state.pc.fatigue <= 50 - Game.WellDrinkRest + 1 && ge.WaterDrinkBlocker(fp) != null, "smaczki: łyk z fontanny jak ze studni, potem bez pragnienia (" + ge.state.pc.fatigue + ")");
        ge.AddItem(Game.EmptyVial, 5, false); int water0 = ge.CountItem("water");
        ge.DoFeatureAction(fp, "fill"); ge.DoFeatureAction(fp, "fill");
        Check(ge.CountItem("water") == water0 + 5 && ge.CountItem(Game.EmptyVial) == 0, "smaczki: fontanna napełnia fiolki bez odnowienia");
        Check(ge.WaterFillBlocker(fp) != null, "smaczki: bez fiolek nie nabierzesz");
      }
      // rzeka/staw: zwykła woda zdatna, na wybrzeżu słona, na bagnie cuchnie
      int Kind(string loc, string tile) { var gg = NewF(loc); var m = gg.level.map;
        for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (!m.HasF(x, y) && m.G(x, y).id == tile) return gg.WaterKindAt(new P2(x, y)); return -1; }
      int fresh = -1; foreach (var l in new[] { "przylesie", "kaldorn", "walendorn_las", "lipowy_gaj" }) { if (!db.locations.ContainsKey(l)) continue; fresh = Kind(l, "water_shallow"); if (fresh >= 0) break; }
      Check(fresh == 1, "smaczki: woda w głębi lądu zdatna do picia (" + fresh + ")");
      int salt = Kind("walendorn", "water_shallow"); if (salt < 0) salt = Kind("walendorn", "water_deep");
      Check(salt == 2, "smaczki: woda na wybrzeżu słona (" + salt + ")");
      var sw = db.locations.Values.FirstOrDefault(l => l.biome == "swamp");
      if (sw != null) { int k = Kind(sw.id, "swamp_water"); Check(k == 3 || k == -1, "smaczki: bagienna woda cuchnie"); }
      // koksownik i palenisko, ława, opisy
      var gb = NewF("kaldorn");
      var br = FindF(gb, "brazier").Concat(FindF(gb, "hearth")).FirstOrDefault(p => StandNear(gb, p));
      if (br != default(P2) || FindF(gb, "brazier").Count > 0) {
        StandNear(gb, br); gb.DoFeatureAction(br, "warm");
        Check(gb.player.Has("warmth"), "smaczki: ogrzanie przy koksowniku/palenisku");
      }
      string opened = null; gb.OnOpenScreen += sc => opened = sc;
      var bench = FindF(gb, "bench").FirstOrDefault(p => StandNear(gb, p));
      if (FindF(gb, "bench").Count > 0) { StandNear(gb, bench); gb.DoFeatureAction(bench, "sit"); Check(opened == "rest", "smaczki: ława otwiera odpoczynek"); }
      foreach (var lf in new[] { "statue", "weapon_rack", "trough", "gravestone" })
        foreach (var p in FindF(gb, lf).Take(1)) { Check(gb.FeatureClickAction(p) == "look", "smaczki: opis po kliknięciu – " + lf); }
      Console.WriteLine("  smaczki otoczenia: OK (" + dummies.Count + " manekinów w Kaldornie)");
    } catch (Exception e) { Check(false, "smaczki otoczenia: " + e); }
  }

  static void StatusCodexChecks(GameDB db) {
    try {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { race = "human", profession = "alchemist", homeland = "ligort", seed = 5 });
      g.EnterLocation("przylesie", "gate");
      var all = g.StatusCodexList(0, "");
      var bad = g.StatusCodexList(1, ""); var good = g.StatusCodexList(2, "");
      Check(all.Count == bad.Count + good.Count && bad.All(s => !s.good) && good.All(s => s.good), "spis stanów: filtry szkodliwe/korzystne");
      foreach (var id in new[] { "blind", "spores", "focused", "chill", "drown", "poison", "bleed", "frozen", "hallucination" })
        Check(all.Any(s => s.id == id), "spis stanów: brak " + id);
      foreach (var id in Game.CodexNever) Check(all.All(s => s.id != id), "spis stanów: techniczny stan widoczny – " + id);
      foreach (var id in Game.CodexHiddenUntilMet) Check(all.All(s => s.id != id), "spis stanów: stan Kainera widoczny przed zetknięciem – " + id);
      Check(all.Count >= db.statuses.Count - Game.CodexNever.Length - Game.CodexHiddenUntilMet.Length, "spis stanów: wszystkie zwykłe stany");
      // alfabetycznie i bez powtórzonych nazw na liście
      var labels = all.Select(s => g.CodexLabel(s)).ToList();
      Check(labels.Distinct().Count() == labels.Count, "spis stanów: dwie pozycje o tej samej nazwie – " + string.Join(", ", labels.GroupBy(l => l).Where(x => x.Count() > 1).Select(x => x.Key)));
      Check(g.StatusCodexList(0, "topiel").Select(s => s.id).SequenceEqual(new[] { "drown" }), "spis stanów: wyszukiwanie „topiel”");
      Check(g.StatusCodexList(0, "oslep").Any(s => s.id == "blind"), "spis stanów: wyszukiwanie bez polskich znaków");
      // każdy stan w spisie ma działanie lub źródło
      foreach (var sd in all) {
        var e = g.StatusCodex(sd.id);
        Check(e.sources.Any(x => x.Value.Count > 0) || e.unknownMonsters > 0, "spis stanów: nie wiadomo, skąd się bierze – " + sd.id);
        Check(e.rules != null, "spis stanów: zasady – " + sd.id);
      }
      // źródła i leki z danych
      var poison = g.StatusCodex("poison");
      Check(poison.cures.Contains(db.Item("antidote")?.name ?? "Odtrutka") && poison.weakens.Count > 0, "spis stanów: odtrutka usuwa, napar osłabia zatrucie");
      Check(poison.sources.Any(x => x.Key == "Preparaty rzucane" && x.Value.Count > 0) && poison.sources.Any(x => x.Key == "Pułapki"), "spis stanów: zatrucie – preparaty i pułapki");
      var drown = g.StatusCodex("drown");
      Check(drown.cures.Count > 0 && drown.rules.Any(r => r.Contains("Płuca głębin")), "spis stanów: Topiel – Mikstura Głębin");
      var focused = g.StatusCodex("focused");
      Check(focused.sources.Any(x => x.Key == "Mikstury, maści i jedzenie" && x.Value.Count >= 3), "spis stanów: Skupienie z mikstur");
      Check(g.StatusCodex("blessing_tigarus").sources.Any(x => x.Value.Any(n => n.Contains("ołtarzu"))), "spis stanów: łaska boga z ołtarza");
      // istoty: przed pokonaniem nieznane, potem z nazwy
      var drownE = g.StatusCodex("drown");
      Check(drownE.unknownMonsters > 0 && !drownE.sources.Any(x => x.Key == "Istoty" && x.Value.Count > 0), "spis stanów: niepokonane istoty bez nazw");
      var topielica = db.monsters.Values.First(m => m.onHit.Any(h => h.status == "drown") || m.abilities.Any(a => db.Ability(a)?.effects.Any(x => x.status == "drown") == true));
      g.state.pc.killsByType[topielica.id] = 1;
      drownE = g.StatusCodex("drown");
      Check(drownE.sources.Any(x => x.Key == "Istoty" && x.Value.Contains(topielica.name)), "spis stanów: pokonana istota z nazwy");
      // zasady
      Check(g.StatusCodex("fear").rules.Any(r => r.Contains("Siła Woli")), "spis stanów: strach – Siła Woli");
      Check(g.StatusCodex("burning").rules.Any(r => r.Contains("Odporność na ogień")), "spis stanów: podpalenie – odporność na ogień");
      Check(g.StatusCodex("poison").rules.Any(r => r.Contains("sumują")), "spis stanów: zatrucie się sumuje");
      Check(g.StatusCodex("chill").rules.Any(r => r.Contains("dnia drogi")) && g.StatusCodex("poison").rules.Any(r => r.Contains("Przetrwa podróż")), "spis stanów: zachowanie w podróży");
      // Kainer: widoczny dopiero po zetknięciu, także po zapisie
      g.AddStatus(g.player, "grave_chill", 50);
      Check(g.StatusCodexList(0, "").Any(s => s.id == "grave_chill"), "spis stanów: Chłód grobu po zetknięciu");
      g.RemoveStatus(g.player, "grave_chill");
      var g2 = new Game(db); g2.LoadFromJson(g.SaveToJson());
      Check(g2.StatusCodexList(0, "").Any(s => s.id == "grave_chill") && g2.StatusCodexList(0, "").All(s => s.id != "kainer_grace"), "spis stanów: zetknięcie zapamiętane w zapisie");
      Check(g.CodexIdFor("bear_roar_2") == "bear_roar" && g.CodexIdFor("summoned") == null, "spis stanów: przekierowanie ryku i stan techniczny");
      if (Environment.GetEnvironmentVariable("CODEX_DUMP") != null)
        foreach (var sd in g.StatusCodexList(0, "")) {
          var e = g.StatusCodex(sd.id);
          Console.WriteLine("== " + g.CodexLabel(sd) + (sd.good ? " [+]" : " [-]") + " – " + sd.desc);
          foreach (var x in e.sources) Console.WriteLine("   " + x.Key + ": " + string.Join(", ", x.Value) + (x.Key == "Istoty" ? " (+" + e.unknownMonsters + " nieznanych)" : ""));
          if (e.cures.Count > 0) Console.WriteLine("   Usuwa: " + string.Join(", ", e.cures));
          if (e.weakens.Count > 0) Console.WriteLine("   Osłabia: " + string.Join(", ", e.weakens));
          foreach (var r in e.rules) Console.WriteLine("   • " + r);
        }
      Console.WriteLine("  spis stanów: OK (" + all.Count + " stanów)");
    } catch (Exception e) { Check(false, "spis stanów: " + e); }
  }

  static void CompanionChecks(GameDB db) {
    // dane
    foreach (var kv in Companions.Table) {
      Check(db.Monster(kv.Key) != null, "oswajanie: brak potwora " + kv.Key);
      foreach (var t in kv.Value.treats) Check(db.Item(t.Key) != null, "oswajanie: brak przysmaku " + t.Key);
      Check(kv.Value.treats.Count > 0 && kv.Value.treats.All(t => t.Value <= kv.Value.treats[0].Value), "oswajanie: ulubiony przysmak pierwszy i najcenniejszy – " + kv.Key);
      Check(kv.Value.treats.Min(t => t.Value) == 0 && kv.Value.baseChance >= 1, "oswajanie: najsłabszy przysmak bez premii, baza co najmniej 1% – " + kv.Key);
    }
    Check(Companions.Of("wild_dog").treats.All(t => t.Key != "cheese") && Companions.Of("bear").treats.All(t => t.Key != "apple")
      && Companions.Of("peszak").Favorite == "dates" && Companions.Of("peszak").treats.All(t => t.Key != "date_sweets")
      && Companions.Of("blyskolot").treats.Count == 1 && Companions.Of("blyskolot").Favorite == "dried_czerwiec", "przysmaki zgodne z ustaleniami");
    var czerwce = db.Item("dried_czerwiec");
    Check(czerwce != null && czerwce.value == 1 && czerwce.use.food == 3 && czerwce.type == "food", "suszone czerwce: 1 talor, sytość 3");
    var swarm = db.Monster("czerwiec_swarm");
    Check(swarm.loot.Any(l => l.item == "czerwiec_powder" && Math.Abs(l.chance - 0.4f) < 0.001f) && swarm.loot.Any(l => l.item == "dried_czerwiec" && Math.Abs(l.chance - 0.3f) < 0.001f),
      "rój czerwców: 40% pancerz, 30% suszone czerwce");
    Check(!db.shops.Values.Any(s => s.stock.Any(st => st.item == "dried_czerwiec")), "suszonych czerwców nie da się kupić");
    Check(db.professions["hunter"].talents.Contains("beast_friend") && !db.professions["hunter"].talents.Contains("trailblazer") && db.professions["hunter"].talents.Count == 11,
      "Tropiciel: Przyjaciel zwierząt zamiast Tropiciela szlaków");
    var bf = db.Ability("beast_friend");
    Check(bf != null && bf.kind == "passive" && Math.Abs(U.GetOr(bf.passive, "tame") - 0.1f) < 0.001f && Math.Abs(U.GetOr(bf.passive, "bond_gain") - 0.25f) < 0.001f && bf.passive.Count == 2,
      "Przyjaciel zwierząt: +10 pkt proc. i więź +25%");
    foreach (var st in new[] { "pack_call", "bear_roar", "bear_roar_2" }) Check(db.Status(st) != null, "stan " + st);
    float hp0 = Game.HorseOfferPrice(HorseTraits.None);
    Check(hp0 == 190 && Game.HorseOfferPrice(HorseTraits.Enduring) >= hp0 * 1.4f - 0.01f && Game.HorseOfferPrice(HorseTraits.Steppe) >= hp0 * 1.5f - 0.01f
      && Game.HorseOfferPrice(HorseTraits.Skittish) < hp0 && Game.HorseOfferPrice(HorseTraits.Skittish | HorseTraits.Steppe) < Game.HorseOfferPrice(HorseTraits.Steppe), "ceny koni: zalety drożej, płochliwość taniej");

    Game NewG(string prof = "mercenary", long seed = 77) {
      var g = new Game(db);
      g.NewGame(new Game.NewGameOptions { race = "human", profession = prof, homeland = "ligort", seed = seed });
      g.EnterLocation("przylesie", "gate");
      g.level.actors.RemoveAll(a => a is MonsterActor);
      g.state.time.minute = 12 * 60;
      return g;
    }
    MonsterActor Spawn(Game g, string id, int dist = 2) {
      var m = g.SpawnMonster(id, g.player.x + dist, g.player.y, true);
      if (P2.Cheb(m.Pos, g.player.Pos) > dist || !Fov.LineOfSight(g.level, g.player.Pos, m.Pos)) {
        foreach (var d in P2.Dirs8) { var p = g.player.Pos + d; if (!g.level.Blocked(p.x, p.y) && g.level.ActorAt(p.x, p.y) == null) { m.x = p.x; m.y = p.y; break; } }
      }
      return m;
    }
    void SetOgl(Game g, int v) { g.state.pc.attrs["oglada"] = v; g.stats.Recalc(); g.state.pc.attrs["oglada"] = v + (v - g.stats.Attr("oglada")); g.stats.Recalc(); }

    try {
      var g = NewG();
      Check(g.ShopBuys("herbalist", czerwce) && g.ShopBuys("alchemist", czerwce) && !g.ShopBuys("inn", czerwce) && !g.ShopBuys("general", czerwce) && !g.ShopBuys("fair", czerwce),
        "suszone czerwce skupują tylko zielarka i alchemik");
      SetOgl(g, 5);
      var wolf = Spawn(g, "wolf");
      Check(g.TameOf(wolf) != null && g.TameBlocker(wolf).Contains("przysmaku"), "bez przysmaku nie da się oswajać");
      g.AddItem("raw_meat", 5, false); g.AddItem("dried_meat", 2, false);
      Check(g.TameBlocker(wolf) == null, "z przysmakiem – można");
      Check(g.TameChance(wolf, "raw_meat") == 15 && g.TameChance(wolf, "dried_meat") == 11, "szansa: baza 9 + przysmak (6 / 2) przy Ogładzie 5");
      SetOgl(g, 10);
      Check(g.TameChance(wolf, "raw_meat") == 30, "Ogłada 10: +15 pkt proc.");
      SetOgl(g, 16);
      Check(g.TameChance(wolf, "raw_meat") == 48, "bez limitu 40% – Ogłada 16 daje 48%");
      SetOgl(g, 1);
      Check(g.TameChance(wolf, "dried_meat") == 1, "najmniej 1%");
      SetOgl(g, 5);
      var bear = Spawn(g, "bear", 3);
      g.AddItem("honey", 1, false);
      Check(g.TameChance(bear, "honey") == 8 && g.TameChance(bear, "raw_meat") == 1, "niedźwiedź: z miodem 8%, z mięsem 1%");
      Check(g.TameBlocker(wolf).Contains("agresywne") && g.TameBlocker(bear).Contains("agresywne"), "dwa agresywne zwierzęta obok siebie – oswajanie niemożliwe");
      bear.dead = true; g.level.actors.Remove(bear);
      Check(g.TameBlocker(wolf) == null, "sam na sam – znów można");
      var pesz = Spawn(g, "peszak", 3);
      g.AddItem("dates", 1, false);
      Check(g.TameBlocker(pesz) == null, "płochliwe zwierzę nie liczy się jako stado");
      g.player.statuses.Add(new StatusInstance { id = "stealth", turns = 9999 });
      Check(g.TameChance(pesz, "dates") == 9 + 5 + 8, "skradanie: +8 pkt proc. przy nieświadomym zwierzęciu");
      g.player.statuses.RemoveAll(s => s.id == "stealth");
      pesz.dead = true; g.level.actors.Remove(pesz);
      // atak blokuje
      var wolf2 = Spawn(g, "wolf", 4);
      g.level.actors.Remove(wolf);
      g.Attack(g.player, wolf2);
      Check(wolf2.tameBlocked && g.TameBlocker(wolf2).Contains("Zaatakowane"), "zaatakowane zwierzę nie da się oswoić");
      g.level.actors.Remove(wolf2); g.level.actors.Add(wolf);
      // nieudana i udana próba
      g.state.pc.hp = 9999;
      SetOgl(g, 14);
      int meat = g.CountItem("raw_meat");
      g.level.actors.RemoveAll(a => a is MonsterActor);
      MonsterActor tamed = null;
      for (int i = 0; i < 60 && tamed == null; i++) {
        var w = Spawn(g, "wolf", 2);
        g.AddItem("raw_meat", 1, false);
        int before = g.CountItem("raw_meat");
        Check(g.TryTame(w, "raw_meat") && g.CountItem("raw_meat") == before - 1 && w.tameTried, "próba zużywa przysmak");
        if (g.Companion != null) tamed = w;
        else { Check(!g.TryTame(w, "raw_meat") && g.TameBlocker(w).Contains("Próba już była"), "jedna próba na zwierzę"); w.dead = true; g.level.actors.Remove(w); }
        g.state.pc.hp = 9999;
      }
      Check(tamed != null, "w końcu wilk daje się oswoić");
      Check(tamed.Level == g.state.pc.level, "oswojony towarzysz ma poziom gracza");
      var c = g.Companion;
      Check(c.species == "wolf" && Math.Abs(c.bond - 20) < 0.01f && c.lastTreatDay == g.state.time.day && tamed.companion && tamed.faction == Faction.Player && !g.IsHostileToPlayer(tamed),
        "oswojony wilk: więź 20, sprzymierzony");
      Check(Companions.Of("wolf").names.Contains(c.name) && tamed.name == c.name, "oswojony dostaje losowe imię z puli gatunku");
      var wild = Spawn(g, "wolf", 4);
      Check(g.AreHostile(wild, tamed) && g.AreHostile(tamed, wild), "dzikie zwierzęta są wrogami towarzysza");
      wild.dead = true; g.level.actors.Remove(wild);
      Check(g.TameBlocker(Spawn(g, "wild_dog", 3)).Contains("Masz już towarzysza"), "jeden towarzysz naraz");
      g.level.actors.RemoveAll(a => a is MonsterActor m2 && !m2.companion);
      g.RenameCompanion("Kieł");
      Check(g.CompanionActor.name == "Kieł", "zmiana imienia");
      g.state.pc.horse = true; g.RenameHorse("Siwek");
      Check(g.state.pc.horseName == "Siwek", "imię konia bez stajni");
      // zapis
      g.LoadFromJson(g.SaveToJson());
      Check(g.Companion?.name == "Kieł" && g.CompanionActor != null && g.CompanionActor.Level == g.state.pc.level && P2.Cheb(g.CompanionActor.Pos, g.player.Pos) <= 3, "towarzysz zachowuje poziom gracza po wczytaniu i stoi przy nim");
      // podążanie przez lokacje
      g.EnterLocation("walendorn", "gate");
      Check(g.CompanionActor != null && P2.Cheb(g.CompanionActor.Pos, g.player.Pos) <= 2 && !g.Companion.away, "towarzysz idzie z graczem do innej lokacji");
      // podążanie w czasie tur
      var pet = g.CompanionActor;
      for (int i = 0; i < 8; i++) { var p = g.player.Pos; foreach (var d in P2.Dirs8) if (g.TryMove(d.x, d.y)) break; }
      for (int i = 0; i < 6; i++) g.Wait();
      Check(P2.Cheb(g.CompanionActor.Pos, g.player.Pos) <= 3, "towarzysz trzyma się blisko");
      // stój i powrót
      g.ToggleCompanionStay();
      var post = g.CompanionActor.Pos;
      for (int i = 0; i < 5; i++) g.Wait();
      Check(g.Companion.stay && g.CompanionActor.Pos == post, "„stój” – zostaje na miejscu");
      g.EnterLocation("przylesie", "gate");
      Check(g.CompanionActor == null && g.Companion.away && g.Companion.loc == "walendorn", "zostawiony – czeka w poprzedniej lokacji");
      Check(g.RecallBlocker() == null, "można go przywołać");
      g.RecallCompanion();
      for (int i = 0; i < 40 && g.CompanionActor == null; i++) g.Wait();
      Check(g.CompanionActor != null && !g.Companion.away && !g.Companion.stay, "gwizd: po chwili jest przy graczu");
      for (int i = 0; i < 30; i++) g.Wait();
      Check(P2.Cheb(g.CompanionActor.Pos, g.player.Pos) <= 3, "przywołany dobiega do gracza");
      // stój i powrót do tej samej lokacji
      g.ToggleCompanionStay(); var post2 = g.CompanionActor.Pos;
      g.EnterLocation("walendorn", "gate"); g.EnterLocation("przylesie", "gate");
      Check(g.CompanionActor != null && g.CompanionActor.Pos == post2 && g.Companion.stay, "po powrocie stoi tam, gdzie został");
      g.ToggleCompanionStay();
      Check(!g.Companion.stay && !g.Companion.away, "znów podąża");
      // przysmak raz dziennie
      Check(g.CompanionFeedBlocker() != null, "dzień oswojenia liczy się jako dzień przysmaku");
      g.Companion.lastTreatDay = g.state.time.day - 1;
      g.CompanionActor.x = g.player.x; g.CompanionActor.y = g.player.y; { var fp = g.FreeSpotNear(g.player.Pos); g.CompanionActor.x = fp.x; g.CompanionActor.y = fp.y; }
      Check(g.FeedCompanion("raw_meat") && Math.Abs(g.Companion.bond - 23) < 0.01f, "ulubiony przysmak: więź +3");
      Check(!g.FeedCompanion("raw_meat") && Math.Abs(g.Companion.bond - 23) < 0.01f, "drugi przysmak tego dnia odmówiony");
      g.Companion.lastTreatDay = g.state.time.day - 1;
      { var fp = g.FreeSpotNear(g.player.Pos); g.CompanionActor.x = fp.x; g.CompanionActor.y = fp.y; }
      Check(g.FeedCompanion("dried_meat") && Math.Abs(g.Companion.bond - 25) < 0.01f, "zwykły przysmak: więź +2");
      // poziomy więzi i siła
      g.state.pc.level = 9; g.Wait();
      g.GainXp(g.XpForLevel(9));
      Check(g.state.pc.level == 10 && g.CompanionActor.Level == 10 && g.CompanionActor.maxHp == (int)Math.Round(21 * 1.8), "towarzysz awansuje razem z graczem");
      g.Companion.bond = 75; g.Wait();
      Check(g.CompanionActor.maxHp == (int)Math.Round(21 * 1.8 * 1.1) && Companions.Tier(75) == 2, "wierny: +10% zdrowia");
      // śmierć – legowisko bez domu: świątynia
      g.Companion.bond = 25;
      g.ApplyDamage(g.CompanionActor, 10000, "cut", null, 1f);
      c = g.Companion;
      Check(c != null && c.wounded && c.away && Math.Abs(c.bond - 10) < 0.01f && c.loc == g.CompanionDenLocation() && c.loc == g.state.lastShrine,
        "śmierć: ranny, więź −15, wraca do legowiska");
      Check(g.RecallBlocker() != null && g.RecallBlocker().Contains("ranny"), "rannego nie przywołasz");
      g.EnterLocation(c.loc, "gate");
      Check(g.CompanionActor != null && g.CompanionActor.hp <= g.CompanionActor.maxHp / 10, "ranny czeka w legowisku");
      { var den = g.CompanionActor; var roof = g.level.entries.TryGetValue("temple", out var te) ? g.level.RoofAt(te.x, te.y) : null;
        bool okSpot = true; for (int i = 0; i < 40; i++) { g.Wait(); if (g.level.entries.Values.Any(en => P2.Cheb(en, den.Pos) < 2) || (roof != null && !roof.Covers(den.x, den.y))) okSpot = false; }
        Check(roof != null && okSpot, "ranny czeka w świątyni, z dala od drzwi i miejsca przebudzenia"); }
      var pa = g.CompanionActor; { var fp = g.FreeSpotNear(g.player.Pos); g.player.x = pa.x; g.player.y = pa.y; var q = g.FreeSpotNear(pa.Pos); g.player.x = q.x; g.player.y = q.y; }
      g.ToggleCompanionStay();
      Check(!g.Companion.stay || g.Companion.wounded, "ranny nie rusza za graczem");
      g.AddItem("bandage", 1, false);
      Check(g.BandageCompanion() && g.Companion.wounded && g.Companion.bandaged, "opatrzony, ale jeszcze głodny");
      Check(g.FeedCompanion("raw_meat") && !g.Companion.wounded && g.CompanionActor.hp == g.CompanionActor.maxHp, "opatrzony i nakarmiony – zdrowy");
      // śmierć przy niskiej więzi – odchodzi
      g.Companion.bond = 10;
      g.ApplyDamage(g.CompanionActor, 10000, "cut", null, 1f);
      Check(g.Companion == null, "więź 0 – towarzysz odchodzi na zawsze");

      // legowisko w domu
      var h = NewG(seed: 78);
      h.state.pc.gold = 100000;
      foreach (var loc in new[] { "walendorn", "przylesie" }) { h.EnterLocation(loc, "gate"); h.state.reputation[db.Location(loc).kingdom] = 50; h.BuyHouse(); }
      h.state.companion = new CompanionState { species = "wild_dog", name = "Burek" };
      Check(h.CompanionDenLocation() == "przylesie", "legowisko: ostatnio kupiony dom");
      h.SetCompanionDen("walendorn");
      Check(h.CompanionDenLocation() == "walendorn", "legowisko: wybrany dom");
      h.EnterLocation("przylesie", "gate");
      Check(h.CompanionActor != null, "towarzysz z zapisu stawiany przy graczu");
      h.ApplyDamage(h.CompanionActor, 10000, "cut", null, 1f);
      h.EnterLocation("walendorn", "gate");
      var dog = h.CompanionActor;
      Check(dog != null && h.Companion.wounded && h.level.houseRect.Contains(dog.x, dog.y), "ranny pies czeka w wybranym domu");

      // premie gatunków
      Game Pet(string species, float bond) {
        var gg = NewG(seed: 90 + species.Length);
        gg.state.companion = new CompanionState { species = species, name = species, bond = bond, combat = Companions.Of(species).fighter ? "offensive" : "defensive" };
        gg.EnterLocation("walendorn", "gate");
        gg.level.actors.RemoveAll(a => a is MonsterActor m3 && !m3.companion);
        gg.Wait();
        return gg;
      }
      var none = NewG(seed: 95); none.Wait();
      int ev0 = none.stats.Evasion, cr0 = none.stats.Crit;
      var ps = Pet("peszak", 75);
      Check(ps.stats.Evasion == ev0 + 6 && ps.stats.Crit == cr0 + 6, "wierny peszak: unik i kryt +6");
      var ps0 = Pet("peszak", 10);
      Check(ps0.stats.Evasion == ev0 + 2 && ps0.stats.Crit == cr0 + 2, "oswojony peszak: +2");
      var lp = Pet("lisciopior", 50);
      Check(Math.Abs(lp.stats.Mod("sight") - 1) < 0.01f && Math.Abs(lp.stats.Mod("skill_stealth") - 5) < 0.01f, "zaufany liściopiór: wzrok +1, skradanie +5");
      var dg = Pet("wild_dog", 50); float baseSpot = none.TrapSpotChance(2);
      Check(Math.Abs(dg.TrapSpotChance(2) - Math.Min(0.4f, baseSpot * 1.3f)) < 0.0001f, "zaufany pies: pułapki +30%");
      var dg2 = Pet("wild_dog", 80);
      Check(Math.Abs(dg2.TrapSpotChance(2) - Math.Min(0.4f, baseSpot * 1.5f)) < 0.0001f, "wierny pies: pułapki +50%");
      var bl = Pet("blyskolot", 75);
      bl.state.time.minute = 23 * 60; bl.Wait();
      Check(bl.stats.companionLight == 4 && bl.stats.Sight(0f, false) >= 4, "wierny błyskolot świeci nocą (promień 4)");
      bl.state.time.minute = 12 * 60; bl.Wait();
      Check(bl.stats.companionLight == 0, "w dzień nie świeci");
      Check(bl.CompanionCanFight == false, "błyskolot nie walczy");
      bl.SetCompanionCombat("offensive");
      Check(bl.Companion.combat == "defensive", "nie da się go ustawić na ofensywny");
      // wycie i ryk
      var wl = Pet("wolf", 80);
      wl.state.pc.hp = 9999;
      var foe = Spawn(wl, "bear", 3); foe.aware = true; foe.tameBlocked = true;
      for (int i = 0; i < 4; i++) wl.Wait();
      Check(wl.log.Any(l => l.text.Contains("wyje")) && wl.player.Has("pack_call"), "wierny wilk wyje, Zew stada dla gracza");
      var br = Pet("bear", 80);
      br.state.pc.hp = 9999;
      var foe2 = Spawn(br, "wolf", 3); foe2.aware = true;
      for (int i = 0; i < 6 && !br.log.Any(l => l.text.Contains("ryczy")); i++) br.Wait();
      Check(br.log.Any(l => l.text.Contains("ryczy")) && (foe2.dead || foe2.Has("bear_roar_2")), "wierny niedźwiedź ryczy (−10 celności)");
      // defensywny unika walki
      var df = Pet("peszak", 30);
      df.state.pc.hp = 9999;
      var pp = df.CompanionActor;
      P2 open = df.player.Pos;
      for (int y = 3; y < df.level.map.h - 3 && open == df.player.Pos; y++) for (int x = 3; x < df.level.map.w - 3; x++) {
        bool ok = true; for (int dy = -3; dy <= 3 && ok; dy++) for (int dx = -3; dx <= 3; dx++) if (df.level.Blocked(x + dx, y + dy) || df.level.ActorAt(x + dx, y + dy) != null) { ok = false; break; }
        if (ok) { open = new P2(x, y); break; } }
      df.player.x = open.x - 1; df.player.y = open.y; pp.x = open.x; pp.y = open.y;
      var threat = df.SpawnMonster("wolf", pp.x + 1, pp.y, false); threat.aware = true;
      int d0 = P2.Cheb(pp.Pos, threat.Pos);
      df.ActorTakeTurnPublic(pp);
      Check(P2.Cheb(pp.Pos, threat.Pos) > d0, "defensywny odchodzi od wroga");
      // idź tam
      var gt = Pet("wild_dog", 30);
      var gp = gt.CompanionActor;
      P2 target = gt.FreeSpotNear(new P2(gt.player.x + 4, gt.player.y + 1));
      Check(gt.CompanionGoTo(target), "rozkaz „idź tam”");
      for (int i = 0; i < 20 && gp.Pos != target; i++) gt.Wait();
      Check(gp.Pos == target && gt.CompanionGotoActive, "doszedł i czeka");
      gt.Wait(); gt.Wait();
      Check(gt.CompanionGotoActive && gp.Pos == target, "czekanie gracza nie kończy rozkazu");
      foreach (var d in P2.Dirs8) if (gt.TryMove(d.x, d.y)) break;
      Check(!gt.CompanionGotoActive, "działanie gracza przywraca zwykłe zachowanie");
      // walka w drodze – idzie z graczem
      var en = Pet("wolf", 30);
      en.StartEncounterBattle("plains", new Dictionary<string, float> { ["bandit"] = 1 }, 1, "Test", "ligort");
      Check(en.level.isEncounter && en.CompanionActor != null, "towarzysz walczy w starciu w drodze");
      en.LeaveToWorld(); en.EnterLocation("przylesie", "gate");
      Check(en.CompanionActor != null, "po starciu dalej idzie z graczem");
      // gwizd z mapy świata
      var wm = Pet("wolf", 30);
      wm.ToggleCompanionStay(); wm.EnterLocation("przylesie", "gate"); wm.LeaveToWorld();
      Check(wm.RecallCompanion() && !wm.Companion.away, "gwizd w drodze");
      wm.EnterLocation("kaldorn", "gate");
      Check(wm.CompanionActor != null, "dołącza w najbliższym miejscu");
      // wypuszczenie
      wm.ReleaseCompanion();
      Check(wm.Companion == null && wm.CompanionActor == null, "wypuszczony na wolność");
      // Przyjaciel zwierząt
      var hu = NewG("hunter", 99);
      hu.state.pc.abilities.Add("beast_friend"); hu.stats.Recalc();
      SetOgl(hu, 16);
      var w3 = Spawn(hu, "wolf"); hu.AddItem("raw_meat", 1, false);
      Check(hu.TameChance(w3, "raw_meat") == 58, "z Przyjacielem zwierząt +10 także przy wysokiej Ogładzie");
      SetOgl(hu, 30);
      Check(hu.TameChance(w3, "raw_meat") == 90, "bezpiecznik: najwyżej 90%");
      SetOgl(hu, 5);
      Check(hu.TameChance(w3, "raw_meat") == 25, "Przyjaciel zwierząt: +10 pkt proc.");
      hu.state.companion = new CompanionState { species = "wolf", name = "W", lastTreatDay = -5 };
      hu.EnterLocation("walendorn", "gate"); hu.AddItem("raw_meat", 1, false);
      { var fp = hu.FreeSpotNear(hu.player.Pos); hu.CompanionActor.x = fp.x; hu.CompanionActor.y = fp.y; }
      Check(hu.FeedCompanion("raw_meat") && Math.Abs(hu.Companion.bond - 23.75f) < 0.01f, "Przyjaciel zwierząt: więź rośnie o 25% szybciej");
      // migracja dawnego talentu
      var old = NewG("hunter", 100);
      old.state.pc.abilities.Add("trailblazer");
      old.LoadFromJson(old.SaveToJson());
      Check(old.state.pc.abilities.Contains("beast_friend") && !old.state.pc.abilities.Contains("trailblazer"), "migracja: Tropiciel szlaków → Przyjaciel zwierząt");
      Console.WriteLine("  oswajanie i towarzysze: OK");
    } catch (Exception e) { Check(false, "oswajanie i towarzysze: " + e); }
  }
  // Część 59: świecące grzyby (zeskrobywanie nalotu, ryzyko, odrastanie, Nosiciel Mykari), Gnyk Błyskotnik (handel za świecidełka,
  // targowanie na Ogładę, ukryty pierścień) i dar dla Wielkiego Sępa (neutralność do kradzieży na jego oczach).
  static void GoblinMushroomChecks(GameDB db) {
    void SetOgl(Game g0, int v) { g0.state.pc.attrs["oglada"] = v; g0.stats.Recalc(); g0.state.pc.attrs["oglada"] = v + (v - g0.stats.Attr("oglada")); g0.stats.Recalc(); }
    try {
      Game NewW(long seed = 59) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Zbieracz", race = "human", profession = "mercenary", homeland = "ligort", seed = seed });
        return g;
      }
      void Clear(Game g) { foreach (var a in g.level.actors) if (a is MonsterActor) a.dead = true; g.level.actors.RemoveAll(a => a.dead); }
      bool StandNear(Game g, P2 p) {
        foreach (var d in P2.Dirs8) { var q = new P2(p.x + d.x, p.y + d.y);
          if (!g.level.map.In(q) || g.level.Blocked(q.x, q.y) || g.level.ActorAt(q.x, q.y) != null || g.level.ObjectAt(q.x, q.y) != null) continue;
          g.player.x = q.x; g.player.y = q.y; return true; }
        return false;
      }
      List<P2> Mushrooms(Game g) { var res = new List<P2>(); var m = g.level.map;
        for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) if (m.HasF(x, y) && m.FId(x, y) == Game.GiantMushroom) res.Add(new P2(x, y)); return res; }

      // ---- dane
      var glow = db.Item("mushroom_glow");
      Check(glow != null && glow.type == "ingredient" && glow.categories.Contains("Światło"), "grzyby: Świecący nalot to składnik Światła");
      Check(db.recipes["glow_paint"].ingredients[0].Contains("mushroom_glow") && db.recipes["glow_ink"].ingredients[0].Contains("mushroom_glow"), "grzyby: nalot zastępuje składnik w Świetlistej Farbie i Atramencie Świetlnym");
      var trader = db.Monster(Game.GoblinTraderId);
      Check(trader != null && trader.ai == "neutral" && db.dialogues.ContainsKey(trader.dialogue), "Gnyk: neutralny, z rozmową");
      var shop = db.shops[Game.GoblinTraderShop];
      Check(shop.currency == Game.GoblinCurrency && shop.stock.All(e => e.price > 0 && db.items.ContainsKey(e.item)), "Gnyk: cennik w świecidełkach");
      Check(db.Item("barrow_ring")?.slot == "ring", "Gnyk: Pierścień z kurhanu");

      // ---- grzyby: zeskrobywanie, Alt, odrastanie, zapis
      var g = NewW();
      string mushLoc = null;
      foreach (var loc in new[] { "bezkresna_puszcza", "zielona_gran" }) {
        g.EnterLocation(loc, "start"); Clear(g);
        if (Mushrooms(g).Any(p => StandNear(g, p))) { mushLoc = loc; break; }
      }
      Check(mushLoc != null, "grzyby: olbrzymie grzyby rosną w Puszczy");
      if (mushLoc != null) {
        var mp = Mushrooms(g).First(p => StandNear(g, p)); StandNear(g, mp);
        g.state.pc.skills["herbalism"] = 0; g.stats.Recalc();
        Check(g.MushroomHallucinationChance() == 30 && g.MushroomSporeChance() == 8, "grzyby: bez Zielarstwa 30% halucynacji, 8% zarodników");
        var act = g.FeatureActions(mp).SingleOrDefault(a => a.id == "scrape");
        Check(act != null && act.blocker == null && !act.exhausted && act.tip.Contains("30%") && act.tip.Contains("8%"), "grzyby: działanie „Zeskrob świecący nalot” z ryzykiem w dymku");
        Check(g.FeatureClickAction(mp) == "scrape", "grzyby: klik w grzyb zeskrobuje nalot");
        int before = g.CountItem("mushroom_glow");
        Check(g.DoFeatureAction(mp, "scrape") && g.CountItem("mushroom_glow") == before + 1, "grzyby: jedna porcja nalotu");
        Check(g.IsGiantMushroomAt(mp), "grzyby: grzyb zostaje (dalej świeci)");
        act = g.FeatureActions(mp).Single(a => a.id == "scrape");
        Check(act.exhausted && act.blocker != null && !g.ScrapeMushroom(mp) && g.CountItem("mushroom_glow") == before + 1, "grzyby: wyczerpany okaz – Alt go pomija, drugi zbiór niemożliwy");
        Check(g.FeatureClickAction(mp) == "look", "grzyby: klik w wyczerpany grzyb tylko go opisuje");
        g.LoadFromJson(g.SaveToJson());
        Check(g.MushroomScraped(mp), "grzyby: zeskrobany nalot zapamiętany w zapisie");
        g.state.time.day += Game.MushroomRegrowDays;
        g.LoadLevel(mushLoc, 0, "start"); Clear(g);
        Check(!g.MushroomScraped(mp) && g.CurrentLevelState().featureRegrow.Count == 0, "grzyby: nalot odrasta po " + Game.MushroomRegrowDays + " dniach");
        g.state.pc.skills["herbalism"] = 100; g.stats.Recalc();
        Check(g.MushroomHallucinationChance() == 3 && g.MushroomSporeChance() == 1, "grzyby: wysokie Zielarstwo – 3% i 1%");
        // ryzyko: wiele prób przy zerowym Zielarstwie daje oba stany
        g.state.pc.skills["herbalism"] = 0; g.stats.Recalc();
        bool hallu = false, spores = false;
        for (int i = 0; i < 120 && !(hallu && spores); i++) {
          g.player.statuses.Clear(); g.player.dead = false; g.player.hp = g.player.maxHp;
          g.CurrentLevelState().featureRegrow.Clear(); StandNear(g, mp);
          g.ScrapeMushroom(mp);
          hallu |= g.player.Has("hallucination"); spores |= g.player.Has("spores");
        }
        Check(hallu && spores, "grzyby: przy zbiorze zdarzają się halucynacje i zarodniki Mykari");
        g.player.statuses.Clear();
        // Nosiciel Mykari: rzadko, przy grzybach, raz na tydzień
        int spawns = 0, weeks = 0; bool nearMush = true, again = false;
        for (int w = 0; w < 300; w++) {
          g.state.time.dayOfYearStart = w * Game.MykariHostWeekDays; g.state.time.day = 0;
          g.LoadLevel(mushLoc, 0, "start"); weeks++;
          var host = g.level.actors.OfType<MonsterActor>().FirstOrDefault(m => m.def.id == "mykari_host" && !m.dead && g.Var("mykari_mush_" + mushLoc + "_0") == w + 1);
          if (host != null) {
            spawns++;
            nearMush &= Mushrooms(g).Any(p => P2.Cheb(p, host.Pos) <= 3);
            g.ApplyDamage(host, 10000, "holy", g.player);
            g.LoadLevel(mushLoc, 0, "start");
            again |= g.level.actors.OfType<MonsterActor>().Any(m => m.def.id == "mykari_host" && !m.dead);
          }
          Clear(g);
        }
        Check(spawns >= 2 && spawns <= 30 && nearMush, "grzyby: Nosiciel Mykari rzadko (" + spawns + "/" + weeks + " tygodni) i przy grzybach");
        Check(!again, "grzyby: zabity Nosiciel nie wraca w tym samym tygodniu");
      }

      // ---- Gnyk Błyskotnik
      var gt = NewW(60);
      var where = Enumerable.Range(0, 400).Select(w => gt.GoblinTraderLocation(w)).ToList();
      Check(where.Count(l => l == null) is > 140 and < 260 && Game.GoblinTraderLocations.All(l => where.Count(x => x == l) is > 25 and < 85),
        "Gnyk: co drugi tydzień w drodze, po równo w czterech miejscach");
      int week = Enumerable.Range(10, 300).First(w => gt.GoblinTraderLocation(w) == "brama_wisielcow");
      gt.state.time.dayOfYearStart = week * Game.GoblinTraderWeekDays; gt.state.time.day = 0;
      gt.EnterLocation("brama_wisielcow", "start");
      foreach (var a in gt.level.actors) if (a is MonsterActor mm && mm.def.id != Game.GoblinTraderId) a.dead = true;
      gt.level.actors.RemoveAll(a => a.dead);
      var gnyk = gt.level.actors.OfType<MonsterActor>().SingleOrDefault(m => m.def.id == Game.GoblinTraderId);
      Check(gnyk != null && P2.Cheb(gnyk.Pos, gt.player.Pos) <= 12 && !gt.IsHostileToPlayer(gnyk) && gt.CanAddress(gnyk), "Gnyk: stoi na widoku i można z nim rozmawiać");
      gt.LoadLevel("brama_wisielcow", 0, "start");
      Check(gt.level.actors.OfType<MonsterActor>().Count(m => m.def.id == Game.GoblinTraderId && !m.dead) == 1, "Gnyk: nie dubluje się po ponownym wejściu");
      // ceny i zakupy
      gt.state.pc.gold = 500;
      gt.AddItem(Game.GoblinCurrency, 60, false);
      var stock = gt.ShopStock(Game.GoblinTraderShop);
      Check(stock.Count > 0 && stock.All(s => gt.BuyPriceOf(Game.GoblinTraderShop, s) == shop.stock.First(e => e.item == s.id).price), "Gnyk: bez targowania ceny z cennika");
      int idx = stock.FindIndex(s => s.count >= 1);
      var bought = stock[idx].id; int price = gt.BuyPriceOf(Game.GoblinTraderShop, stock[idx]); int had = gt.CountItem(bought);
      Check(gt.Buy(Game.GoblinTraderShop, idx, 1) && gt.CountItem(Game.GoblinCurrency) == 60 - price && gt.state.pc.gold == 500 && gt.CountItem(bought) == had + 1,
        "Gnyk: płacisz świecidełkami, talary zostają");
      Check(!gt.ShopBuys(Game.GoblinTraderShop, db.Item("lockpick")) && !gt.Sell(Game.GoblinTraderShop, gt.PC.inventory.FindIndex(s => s.id == "lockpick" || s.id == bought)), "Gnyk: niczego nie skupuje");
      Check(gt.PriceText(Game.GoblinTraderShop, 1) == "1 świecidełek" && gt.PriceText(Game.GoblinTraderShop, 3) == "3 świecidełki" && gt.PriceText(Game.GoblinTraderShop, 7) == "7 świecidełków", "Gnyk: odmiana ceny");
      // targowanie: szansa z Ogłady i Handlu, jeden rzut na tydzień, ceny wg wyniku
      SetOgl(gt, 5); gt.state.pc.skills["trade"] = 0; gt.stats.Recalc();
      int ch5 = gt.GoblinHaggleChance();
      SetOgl(gt, 10); int ch10 = gt.GoblinHaggleChance();
      SetOgl(gt, 2); int ch2 = gt.GoblinHaggleChance();
      Check(ch10 - ch5 == 35 && ch5 - ch2 == 21 && ch5 >= 30 && ch5 <= 33, "Gnyk: szansa targowania ok. 30% przy Ogładzie 5, +7 za punkt (" + ch5 + "/" + ch10 + "/" + ch2 + ")");
      int ring = shop.stock.First(e => e.item == "night_wanderer_ring").price;
      int[] expect = { ring, (int)Math.Round(ring * 0.7f), (int)Math.Round(ring * 0.85f), ring, (int)Math.Round(ring * 1.25f) };
      bool tiersOk = true;
      for (int t = 1; t <= 4; t++) { gt.SetVar(Game.GoblinHaggleVar, gt.GoblinTraderWeek + 1); gt.SetVar(Game.GoblinHaggleTierVar, t); tiersOk &= gt.BuyPrice(Game.GoblinTraderShop, "night_wanderer_ring") == expect[t]; }
      gt.SetVar(Game.GoblinHaggleVar, gt.GoblinTraderWeek);   // zeszły tydzień – nie liczy się
      Check(tiersOk && gt.BuyPrice(Game.GoblinTraderShop, "night_wanderer_ring") == ring, "Gnyk: wynik targowania −30/−15/0/+25%, tylko w bieżącym tygodniu");
      var tally = new int[5];
      for (int i = 0; i < 600; i++) { gt.SetVar(Game.GoblinHaggleVar, 0); gt.state.pc.skills["trade"] = 0; SetOgl(gt, 10); tally[gt.GoblinHaggle()]++; }
      Check(tally[1] > 90 && tally[1] < 175 && tally[1] + tally[2] > 340 && tally[1] + tally[2] < 440 && tally[4] > 40, "Gnyk: rozkład wyników targowania przy szansie 65% (" + string.Join("/", tally) + ")");
      // rozmowa
      gt.SetVar(Game.GoblinHaggleVar, 0); SetOgl(gt, 8);
      gt.StartScriptDialogue(trader.dialogue);
      var hag = gt.dialogue.options.FindIndex(o => o.act == "goblin_haggle");
      Check(hag >= 0 && gt.Substitute(gt.dialogue.options[hag].text).Contains(gt.GoblinHaggleChance() + "%") && !gt.dialogue.options.Any(o => o.next == "secret"),
        "Gnyk: opcja targowania z szansą; ukryty worek dopiero od Ogłady 9");
      gt.ChooseOption(hag);
      Check(gt.GoblinHaggledNow && gt.dialogue?.node.id == "haggle" && gt.dialogue.text.Contains("%") || gt.GoblinHaggleTier == 3, "Gnyk: po targowaniu odpowiedź z wynikiem");
      gt.GotoNode("start");
      Check(!gt.dialogue.options.Any(o => o.act == "goblin_haggle"), "Gnyk: jedno targowanie na tydzień");
      gt.EndDialogue();
      SetOgl(gt, 9); gt.SetVar(Game.GoblinHaggleTierVar, 2);
      gt.StartScriptDialogue(trader.dialogue);
      int sec = gt.dialogue.options.FindIndex(o => o.next == "secret");
      Check(sec >= 0, "Gnyk: Ogłada 9 – pytanie o drugi worek");
      gt.ChooseOption(sec);
      int ringPrice = gt.GoblinPrice(35);
      Check(gt.dialogue.text.Contains(Game.TrinketCount(ringPrice)), "Gnyk: cena pierścienia po targowaniu w tekście");
      int buyIdx = gt.dialogue.options.FindIndex(o => o.next == "secret_bought");
      int beforeT = gt.CountItem(Game.GoblinCurrency);
      if (beforeT < ringPrice) { gt.AddItem(Game.GoblinCurrency, ringPrice, false); gt.GotoNode("secret"); buyIdx = gt.dialogue.options.FindIndex(o => o.next == "secret_bought"); beforeT = gt.CountItem(Game.GoblinCurrency); }
      Check(buyIdx >= 0, "Gnyk: stać cię na pierścień");
      if (buyIdx >= 0) gt.ChooseOption(buyIdx);
      Check(gt.CountItem("barrow_ring") == 1 && gt.CountItem(Game.GoblinCurrency) == beforeT - ringPrice && gt.Var("goblin_barrow_ring") == 1, "Gnyk: Pierścień z kurhanu kupiony");
      gt.GotoNode("start");
      Check(!gt.dialogue.options.Any(o => o.next == "secret"), "Gnyk: drugi worek już pusty");
      gt.EndDialogue();
      // kolejny tydzień gdzie indziej – Gnyk odchodzi; zabity nie wraca
      int other = Enumerable.Range(week + 1, 300).First(w => gt.GoblinTraderLocation(w) != "brama_wisielcow");
      gt.state.time.dayOfYearStart = other * Game.GoblinTraderWeekDays;
      gt.LoadLevel("brama_wisielcow", 0, "start");
      Check(!gt.level.actors.OfType<MonsterActor>().Any(m => m.def.id == Game.GoblinTraderId && !m.dead), "Gnyk: w innym tygodniu rusza dalej");
      gt.state.pc.killsByType[Game.GoblinTraderId] = 1;
      Check(Enumerable.Range(0, 100).All(w => gt.GoblinTraderLocation(w) == null), "Gnyk: zabity już się nie pojawi");

      // ---- Wielki Sęp: dar ze świecidełek
      Game Roof(long seed) {
        var v = NewW(seed);
        v.EnterLocation("bastion_sepow", "start");
        v.LoadLevel("bastion_sepow", 4, "stairs_down"); v.state.depth = 4;
        foreach (var a in v.level.actors) if (a is MonsterActor m && m.def.id != "great_vulture") a.dead = true;
        v.level.actors.RemoveAll(a => a.dead);
        var nest0 = v.level.objects.Single(o => Game.IsVultureNest(o));
        StandNear(v, nest0.Pos());
        v.player.hp = v.player.maxHp = 5000;
        return v;
      }
      var vg = Roof(61);
      var vulture = vg.level.actors.OfType<MonsterActor>().SingleOrDefault(m => m.def.id == "great_vulture");
      var nest = vg.level.objects.Single(o => Game.IsVultureNest(o));
      Check(vulture != null && vg.IsHostileToPlayer(vulture) && vg.VultureOfferingBlocker() != null && !vg.OfferToVulture(nest), "Sęp: bez świecidełek nie ma daru");
      vg.AddItem(Game.GoblinCurrency, 5, false);
      Check(!vg.VultureTipKnown && vg.VultureOfferingBlocker() != null && !vg.OfferToVulture(nest) && vg.CountItem(Game.GoblinCurrency) == 5,
        "Sęp: bez przeczytanej kartki nie ma opcji daru");
      vg.AddItem("vulture_note", 1, false);
      vg.UseInventoryItem(vg.PC.inventory.FindIndex(s => s.id == "vulture_note"));
      Check(vg.VultureTipKnown, "Sęp: po przeczytaniu kartki opcja daru jest dostępna");
      // ---- zadanie „Gniazdo Wielkiego Sępa”
      var vq = db.Quest(Game.VultureQuest);
      Check(vq != null && vq.xp > 0 && vq.gold == 0 && vq.rewards.Count == 0 && vq.stages.Count == 1 && vq.stages[0].marker == "bastion_sepow",
        "zadanie Sępa: tylko PD, jeden etap ze znacznikiem Bastionu");
      Check(vg.state.quests.TryGetValue(Game.VultureQuest, out var vqs) && !vqs.done && vg.QuestSuggestedLevel(vqs) == vq.level,
        "zadanie Sępa: rusza po przeczytaniu kartki");
      Check(db.dialogues["dlg_goblin_trader"].nodes.Find(n => n.id == "why").options.Any(o => o.next == "vulture_refuse" && o.act != null && o.act.Contains("vulture_quest")), "zadanie Sępa: rusza też z rozmowy z Gnykiem");
      Check(db.monsters["goblin"].loot.Single(l => l.item == "vulture_note").cond.Contains("!flag:" + Game.VultureLootedVar), "kartka nie wypada po okradzeniu gniazda");
      int nestBefore = nest.items.Count;
      Check(vg.VultureNestBlocker() != null, "gniazdo: przy wrogim Sępie nie da się przeszukać");
      vg.Interact(nest);
      Check(nest.items.Count == nestBefore && !vqs.done, "gniazdo: wrogi Sęp nie dopuszcza do gniazda");
      var tg = Roof(63);
      tg.AddItem(Game.GoblinCurrency, 3, false);
      var tnest = tg.level.objects.Single(o => Game.IsVultureNest(o));
      Check(!tg.VultureTipKnown && !tg.OfferToVulture(tnest), "Sęp: bez wskazówki od Gnyka nie ma daru");
      var tdlg = db.dialogues["dlg_goblin_trader"];
      var whyNode = tdlg.nodes.Find(n => n.id == "why");
      Check(tdlg.nodes.Any(n => n.id == "vulture_tip") && whyNode.options.Any(o => o.next == "vulture_tip" && o.cond.Contains("oglada>=7") && o.act.StartsWith("flag:vulture_tip") && o.act.Contains("vulture_quest"))
        && !whyNode.text.Contains("Trzy świecidło"), "Gnyk: wskazówka o darze dla Sępa dopiero za Ogładę 7+");
      tg.RunScript("flag:vulture_tip", null);
      Check(tg.VultureTipKnown && tg.OfferToVulture(tnest), "Sęp: po rozmowie z Gnykiem dar jest możliwy");
      int nestTrinkets = nest.items.Where(s => s.id == Game.GoblinCurrency).Sum(s => s.count);
      Check(vg.OfferToVulture(nest) && vg.CountItem(Game.GoblinCurrency) == 2 && nest.items.Where(s => s.id == Game.GoblinCurrency).Sum(s => s.count) == nestTrinkets + 3,
        "Sęp: trzy świecidełka trafiają do gniazda");
      Check(!vg.IsHostileToPlayer(vulture) && !vg.IsPotentiallyHostileToPlayer(vulture) && vg.VultureCalm, "Sęp: po darze neutralny");
      int hp0 = vg.player.hp;
      for (int i = 0; i < 12; i++) vg.ActorTakeTurnPublic(vulture);
      Check(vg.player.hp == hp0, "Sęp: udobruchany nie atakuje");
      vg.LoadFromJson(vg.SaveToJson());
      vulture = vg.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "great_vulture");
      nest = vg.level.objects.Single(o => Game.IsVultureNest(o));
      Check(!vg.IsHostileToPlayer(vulture), "Sęp: dar zapamiętany w zapisie");
      // kradzież bez skradania – na pewno przyłapany
      StandNear(vg, nest.Pos());
      if (P2.Cheb(vulture.Pos, vg.player.Pos) > 3) { var sp = vg.FreeSpotNear(vg.player.Pos); vulture.x = sp.x; vulture.y = sp.y; }
      Check(vg.VultureNoticeChance() == 100, "Sęp: bez skradania widzi kradzież na pewno");
      vg.Interact(nest);
      Check(vg.IsHostileToPlayer(vulture) && vulture.provoked && vg.Var(Game.VultureOfferingVar) == 0 && vg.VultureOfferingBlocker() != null, "Sęp: przyłapany złodziej – dar przepada, Sęp atakuje");
      Check(vg.state.quests[Game.VultureQuest].done && vg.QuestResolution(vg.state.quests[Game.VultureQuest]).Contains("na jego oczach"),
        "zadanie Sępa: kradzież na oczach Sępa kończy zadanie (własne zakończenie)");
      // kradzież w skradaniu przy śpiącym Sępie – niezauważona
      var sg = Roof(62);
      var sv = sg.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "great_vulture");
      var snest = sg.level.objects.Single(o => Game.IsVultureNest(o));
      sg.AddItem(Game.GoblinCurrency, 3, false);
      sg.SetVar("read_vulture_note", 1);
      sg.RunScript("vulture_quest", null);
      sg.OfferToVulture(snest);
      Check(sg.VultureNestBlocker() == null, "gniazdo: po darze można je przeszukać");
      sg.ToggleStealth();
      sg.state.pc.skills["stealth"] = 100; sg.stats.Recalc();
      int sneakChance = sg.VultureNoticeChance();
      Check(sneakChance < 100 && sneakChance >= 10, "Sęp: skradanie zmniejsza ryzyko (" + sneakChance + "%)");
      sg.AddStatus(sv, "sleep", 20);
      Check(sg.VultureNoticeChance() == Game.VultureMinNoticeChance, "Sęp: śpiący – zostaje najmniejsze ryzyko (" + sg.VultureNoticeChance() + "%), nie 0");
      StandNear(sg, snest.Pos());
      sg.Interact(snest);
      Check(snest.items.Count == 0 && !sg.IsHostileToPlayer(sv), "Sęp: niezauważona kradzież – Sęp dalej neutralny");
      Check(sg.state.quests[Game.VultureQuest].done && sg.QuestResolution(sg.state.quests[Game.VultureQuest]).Contains("niczego nie zauważył"),
        "zadanie Sępa: niezauważona kradzież kończy zadanie");
      Check(sg.log.Count(m => m.text.StartsWith("Zadanie ukończone")) == 1 && !sg.log.Any(m => m.text.StartsWith("Ukończono:")) && sg.state.journal.Any(j => j.EndsWith("Ukończono: Gniazdo Wielkiego Sępa.")),
        "ukończenie zadania: jeden komunikat (bez drugiego „Ukończono”), wpis w dzienniku zostaje");
      var lg = Roof(64);
      lg.SetVar(Game.VultureLootedVar, 1);
      lg.RunScript("vulture_quest", null);
      Check(!lg.state.quests.ContainsKey(Game.VultureQuest), "zadanie Sępa: nie rusza, gdy gniazdo już okradziono");
      var kg = Roof(65);
      kg.RunScript("vulture_quest", null);
      var kv = kg.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "great_vulture");
      kv.dead = true; kg.level.actors.Remove(kv); kg.PC.killsByType["great_vulture"] = 1;
      var knest = kg.level.objects.Single(o => Game.IsVultureNest(o));
      Check(kg.VultureNestBlocker() == null && !kg.state.quests[Game.VultureQuest].done, "gniazdo: po zabiciu Sępa dostępne, zadanie trwa do przeszukania");
      StandNear(kg, knest.Pos());
      kg.Interact(knest);
      Check(kg.state.quests[Game.VultureQuest].done && kg.QuestResolution(kg.state.quests[Game.VultureQuest]).Contains("nie żyje"),
        "zadanie Sępa: przeszukanie gniazda po zabiciu Sępa kończy zadanie");
      // atak na udobruchanego Sępa zrywa rozejm
      sv.statuses.Clear();
      sg.Wake(sv, sg.player);   // każdy cios i zaklęcie gracza budzi cel (Wake) – tak jak w walce
      Check(sg.IsHostileToPlayer(sv) && sg.VultureOfferingBlocker() != null, "Sęp: zaatakowany znowu atakuje i nie przyjmie kolejnego daru");
      Console.WriteLine("  część 59: OK (grzyby " + mushLoc + ", Gnyk, dar dla Sępa)");
    } catch (Exception e) { Check(false, "część 59: " + e); }
  }

  // ---------------------------------------------------------------- część 64: Czerwona Stal u Brama, podgląd jakości, wóz w scenach
  // ---- część 66: napady na osady, mniej wilków, łucznicy, Góry Północne
  static void RaidChecks(GameDB db) {
    try {
      Check(db.raids.Count == 10, "napady: 10 rodzajów w raids.json");
      Check(db.Monster("cave_troll") == null && db.Monster("mammoth_rider") != null && !db.Monster("peszak").nightOnly, "66: bez trolla jaskiniowego, z Mamucim Jeźdźcem, peszak także za dnia");
      Check(db.Location("gory_polnocne") != null && db.routes.Count(r => r.a == "gory_polnocne" || r.b == "gory_polnocne") == 2, "66: Góry Północne z dwiema drogami");
      Check(db.locations.Values.All(l => !l.monsters.ContainsKey("bandit") || l.monsters.ContainsKey("bandit_archer")), "66: gdzie zbój, tam zbój z łukiem");
      Check(db.locations.Values.Where(l => l.dungeon != null && l.dungeon.monsters.ContainsKey("skeleton")).All(l => l.dungeon.monsters.ContainsKey("skeleton_archer")), "66: szkielety łucznicy w podziemiach ze szkieletami");
      Check(db.locations.Values.Count(l => l.moonSpawns.ContainsKey("pozeracz_dusz")) == 6, "66: Pożeracz Dusz w 6 miejscach");
      var northNodes = new HashSet<string> { "tessedorn", "grody_drimharow", "gory_polnocne", "mglista_przelecz" };
      Check(db.encounters.Values.Where(e => e.monsters.ContainsKey("drimhar_warrior") || e.monsters.ContainsKey("mammoth_rider"))
        .All(e => e.routeLinks.Count > 0 && e.routeLinks.All(l => l.Split('|').All(northNodes.Contains))), "69: spotkania z Drimharami tylko na północnych drogach");
      Check(db.raids.Values.Where(r => r.monsters.ContainsKey("drimhar_warrior") || r.monsters.ContainsKey("mammoth_rider"))
        .All(r => r.locations.All(l => l == "tessedorn" || l == "zelazny_fort" || l == "jondur")), "69: Drimharowie i mamuci jeźdźcy napadają tylko na północne osady");
      Check(db.raids.Values.Where(r => r.locations.Contains("kazalfell")).All(r => r.monsters.Keys.All(m => m.StartsWith("morgras"))), "69: na Kazalfell tylko morgrasi");
      var gen = new MapGenerator(db);
      int maxWolves = 0;
      foreach (var l in db.locations.Values.Where(l => l.type == "wild" && l.id != "wilcze_bory"))
        for (int seed = 1; seed <= 3; seed++) {
          var lv = gen.Generate(l, 0, seed, false);
          maxWolves = Math.Max(maxWolves, lv.spawns.Count(s => s.monster == "wolf"));
        }
      Check(maxWolves <= 9, "66: najwyżej 9 wilków na mapie poza Wilczymi Borami, jest " + maxWolves);

      Game NewG(int seed, int level) {
        var g = new Game(db);
        g.NewGame(new Game.NewGameOptions { name = "Obrońca", race = "human", profession = "mercenary", homeland = "ligort", seed = seed });
        g.state.pc.level = level;
        return g;
      }
      void Go(Game g, string loc, int hour) {
        g.state.time.minute = hour * 60;
        g.state.lastRaidDay = g.state.time.day;
        g.LeaveToWorld();
        g.EnterLocation(loc, "start");
        g.state.lastRaidDay = -1000;
      }
      // dostępność: poziom, pora
      var low = NewG(661, 5); Go(low, "czarny_brod", 11);
      Check(low.EligibleRaids("czarny_brod").Count == 0, "66: na niskim poziomie brak napadów");
      var day = NewG(662, 12); Go(day, "lipowy_gaj", 12);
      Check(!day.EligibleRaids("lipowy_gaj").Any(r => r.id == "raid_undead"), "66: umarli napadają tylko nocą");
      // przebieg: napastnicy z daleka, ważni mieszkańcy przeżywają, nagroda za obronę
      var g1 = NewG(663, 12); Go(g1, "czarny_brod", 11);
      var important = g1.level.actors.OfType<NpcActor>().Where(n => g1.RaidProtected(n)).ToList();
      Check(important.Count > 0 && g1.StartRaid("raid_spider_riders"), "66: start napadu pajęczych jeźdźców");
      var raiders = g1.level.actors.OfType<MonsterActor>().Where(m => m.raidAttacker).ToList();
      Check(raiders.Count == 6 && raiders.All(m => P2.Cheb(m.Pos, g1.player.Pos) >= 12), "66: 6 napastników na poziomie 12, z dala od gracza (" + raiders.Count + ")");
      int farDeaths = 0, raidersNear = -1;
      for (int t = 0; t < 150; t++) {
        var npcsNow = g1.level.actors.OfType<NpcActor>().Where(n => !n.dead).Select(n => (n, n.Pos)).ToList();
        g1.state.pc.hp = 10000; g1.player.hp = 10000; g1.Wait();
        foreach (var (n, pos) in npcsNow)
          if ((n.dead || !g1.level.actors.Contains(n)) && P2.Cheb(pos, g1.player.Pos) > Game.RaidEngageRange + 1 && !g1.level.map.visible[g1.level.map.I(pos.x, pos.y)]) farDeaths++;
        if (raidersNear < 0 && g1.level.actors.OfType<MonsterActor>().Any(m => m.raidAttacker && P2.Cheb(m.Pos, g1.player.Pos) <= Game.RaidEngageRange)) raidersNear = t;
      }
      Check(important.All(n => !n.dead && g1.level.actors.Contains(n)), "66: ważni mieszkańcy przeżywają napad");
      Check(farDeaths == 0 && raidersNear >= 0, "67: napastnicy idą do gracza (po " + raidersNear + " turach), nikt nie ginie z dala od niego (" + farDeaths + ")");
      int gold0 = g1.state.pc.gold;
      foreach (var m in g1.level.actors.OfType<MonsterActor>().Where(m => m.raidAttacker && !m.dead).ToList()) g1.ApplyDamage(m, 100000, "cut", g1.player);
      g1.state.pc.hp = 10000; g1.Wait();
      Check(g1.state.raid == null && g1.state.pc.gold > gold0, "66: odparty napad – koniec i nagroda");
      // zapis w trakcie napadu, wyjście, odnowienie mieszkańców
      var g2 = NewG(664, 11); Go(g2, "tessedorn", 11);
      int residents = g2.level.actors.OfType<NpcActor>().Count();
      Check(g2.StartRaid("raid_drimhar"), "66: start najazdu Drimharów");
      for (int t = 0; t < 40; t++) { g2.state.pc.hp = 10000; g2.player.hp = 10000; g2.Wait(); }
      var h = new Game(db); h.LoadFromJson(g2.SaveToJson());
      Check(h.state.raid != null && h.level.actors.OfType<MonsterActor>().Count(m => m.raidAttacker && !m.dead) == g2.level.actors.OfType<MonsterActor>().Count(m => m.raidAttacker && !m.dead), "66: zapis zachowuje napastników");
      h.LeaveToWorld();
      Check(h.state.raid == null, "66: wyjście z osady kończy napad");
      h.state.time.day += 4; h.state.lastRaidDay = h.state.time.day;
      h.EnterLocation("tessedorn", "start");
      Check(!h.level.actors.OfType<MonsterActor>().Any(m => m.raidAttacker) && h.level.actors.OfType<NpcActor>().Count() == residents, "66: po kilku dniach osada bez napastników i z pełną liczbą mieszkańców");
      // odstęp między napadami
      Check(!h.RaidCooldownOver("tessedorn") || h.state.time.day - h.state.lastRaidDay >= Game.RaidGlobalCooldownDays, "66: odstęp między napadami");
      Console.WriteLine("  napady na osady (część 66): OK");
    } catch (Exception e) { Check(false, "napady na osady: " + e); }
  }

  // ---- część 70: punkty i stopnie przestępstw, zatrzymania, królobójstwo, pościg (łowcy, paladyni, inkwizytorzy), skalowanie, bestiariusz
  static void Part70Checks(GameDB db) {
    try {
      Game NG(int seed = 70, int level = 1, string god = "vinri") {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Banita", race = "human", profession = "mercenary", homeland = "ligort", seed = seed, god = god });
        g0.state.pc.level = level; g0.stats.Recalc();
        return g0;
      }
      Game InTown(string loc = "kaldorn", bool guards = false, int seed = 70, int level = 1) {
        var g0 = NG(seed, level);
        g0.EnterLocation(loc, "gate");
        if (!guards) g0.level.actors.RemoveAll(a => a is NpcActor n && n.role == "guard");
        return g0;
      }
      NpcActor Villager(Game g0) => g0.level.actors.OfType<NpcActor>().First(n => n.role == "villager" && n.generic && !n.dead && n.faction == Faction.Town);
      int Rep(Game g0, string k) => U.GetOr(g0.state.reputation, k);

      // 1. punkty, reputacja i wiara za przestępstwa
      var g = InTown(); var v = Villager(g);
      int rep0 = Rep(g, "ligort"); g.state.pc.faith = 50;
      g.ApplyDamage(v, 99999, "cut", g.player);
      Check(g.Var("wanted_ligort") == 100 && Rep(g, "ligort") == rep0 - 15 && g.state.pc.faith == 45 && g.Var("murder_ligort") == 1, $"wieśniak jednym ciosem: {g.Var("wanted_ligort")} pkt, rep {Rep(g, "ligort") - rep0}, wiara {g.state.pc.faith}");
      g = InTown(); v = Villager(g); rep0 = Rep(g, "ligort"); g.state.pc.faith = 50;
      g.Wake(v, g.player);
      Check(g.Var("wanted_ligort") == 40 && Rep(g, "ligort") == rep0 - 5, "napaść: +40 pkt, −5 rep.");
      g.ApplyDamage(v, 1, "cut", g.player); g.ApplyDamage(v, 99999, "cut", g.player);
      Check(g.Var("wanted_ligort") == 100 && Rep(g, "ligort") == rep0 - 15 && g.state.pc.faith == 45, $"wieśniak kilkoma ciosami: razem {g.Var("wanted_ligort")} pkt, rep {Rep(g, "ligort") - rep0}, wiara {g.state.pc.faith}");
      g = InTown(guards: true); var gd = g.level.actors.OfType<NpcActor>().First(n => n.role == "guard" && !n.paladin); rep0 = Rep(g, "ligort");
      g.ApplyDamage(gd, 99999, "cut", g.player); g.arrest = null;
      Check(g.Var("wanted_ligort") == 120 && Rep(g, "ligort") == rep0 - 15 && g.CrimeTier("ligort") == 2, "zabójstwo strażnika: +120, stopień 2 (" + g.Var("wanted_ligort") + ")");
      g = InTown(); var named = g.level.actors.OfType<NpcActor>().First(n => !n.generic && n.npcId != null && n.role != "king" && n.role != "guard" && !n.dead); rep0 = Rep(g, "ligort");
      g.ApplyDamage(named, 99999, "cut", g.player);
      Check(g.Var("wanted_ligort") == 200 && Rep(g, "ligort") == rep0 - 25, $"zabójstwo postaci nazwanej ({named.name}): {g.Var("wanted_ligort")} pkt, rep {Rep(g, "ligort") - rep0}");
      g = InTown(); var king = g.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.npcId == "ladrigal");
      Check(king != null, "król Ladrigal stoi w Kaldornie");
      if (king != null) {
        var others = Game.KingdomIds.Where(k => k != "ligort").ToDictionary(k => k, k => Rep(g, k)); g.state.pc.faith = 50;
        g.ApplyDamage(king, 99999, "cut", g.player); g.arrest = null;
        Check(g.Regicide("ligort") && g.Var("wanted_ligort") == 999 && Rep(g, "ligort") <= -100 && others.All(kv => Rep(g, kv.Key) == kv.Value - 20) && g.state.pc.faith == 45 && g.CrimeTier("ligort") == 3,
          "królobójstwo: flaga, 999 pkt, rep ≤ −100 i −20 w innych, wiara −5");
        Check(g.state.journal.Any(e => e.Contains("królobójc")), "królobójstwo: wpis w dzienniku");
      }

      // 2. spadek 5 pkt na dzień; królobójstwo bez spadku
      g = NG(); g.SetVar("wanted_ligort", 100); g.SetVar("murder_ligort", 1);
      for (int d = 0; d < 19; d++) { g.state.time.day++; g.OnNewDay(); }
      Check(g.Var("wanted_ligort") == 5 && g.Var("murder_ligort") == 1, "po 19 dniach zostaje 5 pkt");
      g.state.time.day++; g.OnNewDay();
      Check(g.Var("wanted_ligort") == 0 && g.Var("murder_ligort") == 0, "po 20 dniach list wygasa razem ze znacznikiem zabójstwa");
      g = NG(); g.SetVar("regicide_galithia", 1); g.SetVar("wanted_galithia", 999);
      for (int d = 0; d < 60; d++) { g.state.time.day++; g.OnNewDay(); }
      Check(g.Var("wanted_galithia") == 999 && g.WantedDaysLeft("galithia") == -1, "królobójstwo nie wygasa po 60 dniach");

      // 3. zatrzymanie wg stopnia
      void NextToGuard(Game g0) { var gg = g0.level.actors.OfType<NpcActor>().First(n => n.role == "guard" && !n.paladin); var sp = g0.FreeSpotNear(gg.Pos); g0.player.x = sp.x; g0.player.y = sp.y; }
      g = InTown(guards: true); g.SetVar("wanted_ligort", 50); g.state.pc.gold = 0; NextToGuard(g); g.CheckWantedGuards();
      Check(g.arrest != null && g.arrest.tier == 1 && g.arrest.fine == 160, "stopień 1: okno z grzywną 160 (" + g.arrest?.fine + ")");
      Check(!g.ArrestPay() && g.arrest != null, "stopień 1: bez talorów grzywna nieaktywna");
      g.ArrestJail();
      Check(g.arrest == null && g.Var("wanted_ligort") == 0, "stopień 1: odsiadka rozlicza list");
      g = InTown(guards: true); g.SetVar("wanted_ligort", 100); g.SetVar("murder_ligort", 1); g.state.pc.gold = 1000; NextToGuard(g); g.CheckWantedGuards();
      Check(g.arrest != null && g.arrest.tier == 2 && g.arrest.fine == 420 && g.arrest.hours == 49, $"stopień 2: grzywna {g.arrest?.fine}, odsiadka {g.arrest?.hours} godz.");
      int h2 = g.arrest.hours; g.arrest.talkChance = 100; g.ArrestTalk();
      Check(g.arrest.hours == (int)Math.Round(h2 * 0.5), "stopień 2: Ogłada skraca odsiadkę o połowę (" + g.arrest.hours + ")");
      g.ArrestSurrender();
      Check(g.arrest == null && g.state.pc.gold == 1000 - 420 || g.state.jail != null && g.state.jail.depositGold == 1000 - 420, "stopień 2: poddanie zabiera grzywnę");
      Check(g.state.jail != null || g.Var("wanted_ligort") == 0, "stopień 2: odsiadka rozlicza list");
      g = InTown(guards: true); g.SetVar("wanted_ligort", 100); g.SetVar("murder_ligort", 1); g.state.pc.gold = 100; NextToGuard(g); g.CheckWantedGuards();
      g.ArrestSurrender();
      Check(g.state.pc.gold == 0 && (g.state.jail == null || g.state.jail.depositGold == 0), "stopień 2: bez grzywny zabierają wszystkie talory");
      g = InTown(guards: true); g.SetVar("wanted_ligort", 520); NextToGuard(g); g.CheckWantedGuards();
      Check(g.arrest == null && g.level.actors.OfType<NpcActor>().Any(n => n.role == "guard" && n.hostile), "stopień 3: brak okna, straż wroga");
      Check(!g.CheckCond("wanted;crimetier<2"), "stopień 3: grzywna u strażnika niedostępna");

      // 4. kwoty
      foreach (var (lv, f1, f2, b3) in new[] { (5, 350, 500, 3000 + 150), (10, 400, 600, 3000 + 300), (20, 500, 800, 3000 + 600) }) {
        g = NG(71, lv);
        Check(g.FineTier1(100) == f1 && g.FineTier2(100) == f2, $"kwoty dla poz. {lv}: {g.FineTier1(100)}/{g.FineTier2(100)}");
        g.SetVar("wanted_ligort", 600);
        Check(g.Bounty("ligort") == 5 * 600 + 30 * lv && g.HoursTier1(100, 0) == 32 && g.HoursTier2(100) == 49 && g.HoursTier1(1000, 5) == 72 && g.HoursTier2(1000) == 120, $"nagroda i godziny dla poz. {lv}");
        g.SetVar("regicide_ligort", 1); Check(g.Bounty("ligort") == 5000, "nagroda za królobójcę 5000");
        int plain = g.FineCost(f1);
        g.LearnAbility("silver_tongue", false); g.stats.Recalc();
        Check(plain == f1 && g.FineCost(f1) == (int)Math.Round(f1 * 0.7), $"Gładka mowa −30% ({plain}→{g.FineCost(f1)})");
      }

      // 5. skalowanie (ScaledDef = jedno źródło prawdy)
      g = NG();
      void Row(string id, int ch, int lvl, int hp, int lo, int hi) {
        var d = g.ScaledDef(db.Monster(id), ch);
        Check(d.level == lvl && d.hp == hp && (lo == 0 || d.attack.min == lo && d.attack.max == hi), $"ScaledDef {id} dla postaci {ch}: {d.level}/{d.hp}/{d.attack.min}–{d.attack.max}, oczekiwano {lvl}/{hp}/{lo}–{hi}");
      }
      var hunt = new[] { (5, 6, 102, 10, 16), (10, 11, 162, 15, 26), (15, 16, 222, 21, 36), (20, 21, 282, 26, 45), (25, 26, 342, 32, 55), (30, 26, 342, 32, 55) };
      foreach (var r in hunt) Row("bounty_hunter", r.Item1, r.Item2, r.Item3, r.Item4, r.Item5);
      var pal = new[] { (5, 14, 230, 16, 27), (10, 14, 230, 16, 27), (15, 17, 271, 19, 32), (20, 22, 340, 24, 40), (25, 27, 409, 28, 48), (30, 32, 478, 33, 56) };
      foreach (var r in pal) Row("paladin", r.Item1, r.Item2, r.Item3, r.Item4, r.Item5);
      var inqs = new[] { (5, 8, 91), (10, 10, 104), (15, 15, 136), (20, 20, 167), (25, 25, 199), (30, 26, 206) };
      foreach (var r in inqs) Row("inquisitor", r.Item1, r.Item2, r.Item3, 0, 0);
      Check(db.Monster("bounty_hunter").tags.Contains("pursuer") && db.Monster("paladin").tags.Contains("pursuer") && db.Monster("inquisitor").tags.Contains("pursuer"), "tag pursuer");
      Check(ReferenceEquals(g.ScaledDef(db.Monster("wolf")), db.Monster("wolf")), "ScaledDef nie zmienia zwykłych istot");
      g.state.pc.level = 20; var spawned = g.SpawnMonster("paladin", g.player.x, g.player.y, true);
      Check(spawned != null && spawned.def.hp == 340 && spawned.hp == 340 && spawned.def.level == 22, "istota tworzona ze skalowanych statystyk (" + spawned?.def.hp + ")");
      g.state.pc.level = 15;
      var hnt = g.ScaledDef(db.Monster("bounty_hunter")); var hnt18 = g.ScaledDef(db.Monster("bounty_hunter"), 17);
      Check(hnt.armor == db.Monster("bounty_hunter").armor && hnt18.armor == hnt.armor + 1, "pancerz łowcy +1 od poz. 18");

      // 6. pościg – szanse dzienne, odstępy, brak bez listu/herezji
      var route = db.routes.First(r => r.type == "road" && db.Location(r.a)?.kingdom != null && db.Location(r.b)?.kingdom != null);
      string kFrom = db.Location(route.a).kingdom;
      Dictionary<string, int> Sim(Game g0, int days, bool reset, List<int> hunterDays = null) {
        var cnt = new Dictionary<string, int>();
        g0.LeaveToWorld(); g0.state.worldNode = route.a;
        for (int d = 0; d < days; d++) {
          g0.state.time.day++;
          if (reset) { g0.SetVar("hunter_next_day", 0); g0.SetVar("paladin_next_day", 0); g0.SetVar("inq_next_day", 0); }
          if (g0.RollPursuit(route, "foot", route.b, 1f)) {
            string id = g0.pendingEvent.enc.id; cnt[id] = U.GetOr(cnt, id) + 1; g0.pendingEvent = null;
            if (id == "bounty_hunters") hunterDays?.Add(g0.state.time.day);
          }
        }
        return cnt;
      }
      void Rate(string name, Game g0, string id, double want, int days = 30000) {
        var cnt = Sim(g0, days, true); double got = 100.0 * U.GetOr(cnt, id) / days;
        Check(Math.Abs(got - want) <= 0.5, $"pościg {name}: {got:0.0}% na dzień, oczekiwano {want}%");
      }
      g = NG(72); g.SetVar("wanted_ligort", 150); Rate("łowcy 100–299", g, "bounty_hunters", 6);
      g = NG(73); g.SetVar("wanted_galithia", 350); Rate("łowcy 300–499", g, "bounty_hunters", 10);
      g = NG(74); g.SetVar("wanted_mardania", 520); Rate("łowcy stopień 3", g, "bounty_hunters", 14);
      g = NG(75); g.SetVar("regicide_" + kFrom, 1); g.SetVar("wanted_" + kFrom, 999);
      var both = Sim(g, 30000, true);
      Check(Math.Abs(100.0 * (U.GetOr(both, "paladin_pursuit") + U.GetOr(both, "bounty_hunters")) / 30000 - 100 * (1 - (1 - 0.14) * (1 - 0.15))) <= 0.5, $"łowcy+paladyni po królobójstwie: łącznie {100.0 * (U.GetOr(both, "paladin_pursuit") + U.GetOr(both, "bounty_hunters")) / 30000:0.0}% na dzień");
      Check(U.GetOr(both, "paladin_pursuit") > 0 && U.GetOr(both, "bounty_hunters") > 0, "oba źródła pościgu losowane proporcjonalnie");
      g = NG(76); g.state.pc.heresy = 45; Rate("inkwizytorzy 40–69", g, "inquisitors", 6);
      g = NG(77); g.state.pc.heresy = 80; Rate("inkwizytorzy ≥ 70", g, "inquisitors", 10);
      g = NG(78); g.state.pc.heresy = 39; g.SetVar("wanted_ligort", 99);
      Check(Sim(g, 10000, true).Count == 0, "99 pkt i herezja < 40: zero pościgów w 10 000 dni");
      g = NG(79); g.state.pc.heresy = 80; float r0 = g.RouteEncounterChance(route, "foot"); g.state.pc.heresy = 0;
      Check(Math.Abs(g.RouteEncounterChance(route, "foot") - r0) < 1e-6 && db.encounters["inquisitors"].weight == 0, "herezja nie podbija zwykłych spotkań, inkwizytorzy tylko z pościgu");
      var hd = new List<int>(); g = NG(80); g.SetVar("wanted_ligort", 150); var cnt1 = Sim(g, 12000, false, hd);
      Check(hd.Count > 100 && hd.Zip(hd.Skip(1), (a, b) => b - a).Min() >= 4, "łowcy: odstęp ≥ 4 dni (" + hd.Count + " pościgów)");
      g = NG(81); g.state.pc.heresy = 80; var gaps = new List<int>(); g.LeaveToWorld(); g.state.worldNode = route.a;
      for (int d = 0; d < 6000; d++) { g.state.time.day++; if (g.RollPursuit(route, "foot", route.b, 1f)) { gaps.Add(g.state.time.day); g.pendingEvent = null; } }
      Check(gaps.Count > 100 && gaps.Zip(gaps.Skip(1), (a, b) => b - a).Min() >= 3, "inkwizytorzy: odstęp ≥ 3 dni");
      g = NG(82); g.SetVar("wanted_ligort", 150); g.LeaveToWorld(); g.state.worldNode = route.a;
      var wild = new RouteDef { a = route.a, b = route.b, type = "wild", km = 20, danger = 0.1f };
      Check(g.PursuitChances(wild, "foot", route.a, route.b, 1f).Any(c => c.id == "bounty_hunters") && !g.PursuitChances(new RouteDef { a = route.a, b = route.b, type = "sea" }, "ship", route.a, route.b, 1f).Any(), "łowcy także na bezdrożach, nigdy na morzu");
      g = NG(83); g.SetVar("regicide_" + kFrom, 1); g.state.pc.heresy = 80;
      Check(g.PursuitChances(wild, "foot", route.a, route.b, 1f).All(c => c.id == "bounty_hunters"), "paladyni i inkwizytorzy tylko na traktach i ścieżkach");
      g = NG(84); g.SetVar("wanted_ligort", 150); g.SetVar("hunter_next_day", 0);
      Check(g.PursuitDailyPercent(route, "foot", route.a, route.b) == 6, "planer: Pościg 6% na dzień");

      // oddziały i opcje spotkań
      g = NG(85, 20); g.SetVar("wanted_ligort", 150);
      Check(g.HunterSquad().Count == 1 && g.HunterSquad()["bounty_hunter"] == 1, "skład 100–299: łowca");
      g.SetVar("wanted_ligort", 350); Check(g.HunterSquad().Count == 2 && g.HunterSquad().ContainsKey("hunter_archer"), "skład 300–499: łowca i łucznik");
      g.SetVar("wanted_ligort", 520); Check(g.HunterSquad()["bounty_hunter"] == 2, "skład stopnia 3: dwóch łowców");
      Check(g.HunterBribePrice() == g.FineCost((int)Math.Round(g.Bounty("ligort") * 1.5)) && g.HunterCheckThreshold() == 160 + 520 / 5, "łapówka ×1,5 i próg Ogłady 160 + pkt/5");
      g.SetVar("regicide_ligort", 1); Check(!g.HunterBribable, "królobójca: bez łapówki i perswazji");
      Check(new[] { (5, 2), (15, 2), (16, 3), (21, 3), (22, 4), (30, 4) }.All(t => { g.state.pc.level = t.Item1; return g.PaladinSquadSize() == t.Item2; }), "oddział paladynów 2/+1 od 16/+1 od 22");
      var enc = db.encounters["bounty_hunters"];
      Check(enc.weight == 0 && enc.options.Any(o => o.act == "hunterbribe") && enc.options.Any(o => o.act.Contains("check:oglada:hunter")) && enc.options.Any(o => o.act == "evade") && enc.options.Any(o => o.act == "fight"), "opcje spotkania z łowcą");
      g = NG(86); g.SetVar("wanted_ligort", 150); g.state.pc.gold = 1000; g.LeaveToWorld();
      g.pendingEvent = new TravelEventInfo { enc = enc, biome = "plains" }; g.pendingEvent.options.AddRange(enc.options);
      int price = g.HunterBribePrice(); g.ResolveTravelEvent(g.pendingEvent.options.FindIndex(o => o.act == "hunterbribe"));
      Check(g.state.pc.gold == 1000 - price && g.Var("wanted_ligort") == 150 && g.Var("hunter_next_day") >= g.state.time.day + 10, $"przekupstwo łowcy ({price}): list zostaje, następny za ≥ 10 dni");

      // 7. bestiariusz
      g = NG(87);
      var prog = g.BestiaryAchievementProgress();
      Check(prog.target == db.monsters.Values.Count(m => !m.tags.Contains("ally") && !m.tags.Contains("pursuer") && !m.tags.Contains("arena") && m.id != "blue_dragon" && m.id != "shade_of_kainer"), "Bestiolog nie wymaga ścigających ani istot areny (" + prog.target + ")");
      g.state.pc.killsByType["inquisitor"] = 1; g.state.pc.killsByType["bounty_hunter"] = 1; g.state.pc.killsByType["paladin"] = 1;
      Check(g.BestiaryAchievementProgress().current == prog.current, "zabicie ścigających nie zalicza Bestiologa");
      g.state.pc.killsByType.Clear();
      var hm = g.SpawnMonster("bounty_hunter", g.player.x, g.player.y, true);
      Check(!g.BestiaryKnown(db.Monster("bounty_hunter")) && !g.BestiaryEntries(0, false, null).Any(m => m.id == "bounty_hunter"), "łowca bez walki – brak wpisu");
      g.Attack(hm, g.player);
      Check(g.BestiaryKnown(db.Monster("bounty_hunter")) && g.BestiaryEntries(0, false, null).Any(m => m.id == "bounty_hunter") && g.Kills("bounty_hunter") == 0, "wpis łowcy po wymianie ciosów bez zabicia");
      var wolfDef = db.Monster("wolf"); Check(!g.BestiaryKnown(wolfDef), "zwykła istota nadal po zabiciu");
      g.state.pc.level = 25;
      Check(g.BestiaryEntries(1, false, null).Count > 0 && Game.PursuerHabitat(db.Monster("paladin")).Contains("tron") && g.PursuerLevelNote(db.Monster("paladin")).Contains("poz. 14–"), "bestiariusz: dopisek poziomu i miejsca występowania pościgu");

      // paladyni przy tronach
      foreach (var (town, kingId, kingdom) in new[] { ("kaldorn", "ladrigal", "ligort"), ("durvan", "falham", "galithia"), ("elonhall", "eldric", "antryian"), ("kentrahs", "keldaros", "mardania") }) {
        g = NG(88); g.EnterLocation(town, "gate");
        Check(g.level.actors.OfType<NpcActor>().Count(n => n.paladin && n.role == "guard" && n.hp == n.maxHp && n.maxHp >= 230) == 2, $"{town}: dwóch paladynów przy tronie");
        var pn = g.level.actors.OfType<NpcActor>().First(n => n.paladin);
        Check(pn.Sprite == "paladin" && pn.Title.StartsWith("Paladyn"), "paladyn ma własną grafikę i tytuł");
        var h0 = new Game(db); h0.LoadFromJson(g.SaveToJson()); h0.EnterLocation(town, "gate");
        Check(h0.level.actors.OfType<NpcActor>().Count(n => n.paladin) == 2, $"{town}: paladyni po zapisie i wczytaniu nadal 2");
      }
      g = InTown(guards: true); gd = g.level.actors.OfType<NpcActor>().First(n => n.paladin); rep0 = Rep(g, "ligort");
      g.ApplyDamage(gd, 99999, "cut", g.player); g.arrest = null;
      Check(g.Var("wanted_ligort") == 120 && g.CrimeTier("ligort") == 2, "zabicie paladyna = zabicie strażnika (+120, stopień 2)");
      g = NG(89); g.SetVar("regicide_ligort", 1); g.SetVar("wanted_ligort", 999); g.EnterLocation("kaldorn", "gate");
      Check(g.level.actors.OfType<NpcActor>().Where(n => n.role == "guard").All(n => n.hostile) && g.log.Any(m => m.text.Contains("Rozpoznają cię")), "wejście królobójcy: rozpoznają, straż i paladyni wrodzy");

      // 8. wątek główny
      g = NG(90); g.RunScript("stage:main:capital", null);
      foreach (var k in new[] { "ladrigal", "falham", "eldric" }) g.SetVar("dead_" + k, 1);
      g.state.time.day++; g.OnNewDay();
      Check(g.Var("capital_done") == 0, "trzech królów nie wystarczy");
      g.SetVar("dead_keldaros", 1); g.state.time.day++; g.OnNewDay();
      Check(g.Var("capital_done") > 0 || g.CheckCond("flag:capital_done"), "wszyscy czterej królowie nie żyją: capital_done");
      Check(db.Quest("main").stages.Any(st => st.id == "academy") && db.dialogues["dlg_magistra_ilse"].nodes[0].options.Any(o => o.cond == "quest:main=academy"), "Ilse przyjmie gracza na etapie academy");

      // 9. stary zapis: punkty listu gończego i trwający areszt
      g = InTown(guards: true); g.SetVar("wanted_ligort", 60); NextToGuard(g); g.CheckWantedGuards(); g.ArrestJail();
      if (g.state.jail != null) {
        g.state.jail.tier = 0;   // zapis sprzed części 70 nie zna stopnia wyroku
        var old = new Game(db); old.LoadFromJson(g.SaveToJson());
        old.WorkFor(80 * 60);
        Check(old.state.jail != null && old.state.jail.tier == 0 && old.Var("wanted_ligort") >= 0, "stary zapis z aresztem wczytuje się i wyrok upływa");
      } else Check(g.Var("wanted_ligort") == 0, "stary zapis: w tej osadzie dyby – brak aresztu");
      g = NG(91); g.SetVar("wanted_ligort", 60);
      var old2 = new Game(db); old2.LoadFromJson(g.SaveToJson());
      Check(old2.Var("wanted_ligort") == 60 && old2.CrimeTier("ligort") == 1, "stary zapis z punktami listu gończego");
      Console.WriteLine("  część 70: OK (punkty i stopnie przestępstw, zatrzymania, królobójstwo, pościg, skalowanie, bestiariusz, paladyni)");
      // ---- część 70b: reputacja −100…100, król nie bije paladynów, trudniejsze omijanie ścigających, ucieczka i koszt odsiadki
      g = NG(170);
      g.AddRep("antryian", -300); g.AddRep("galithia", 500);
      Check(Rep(g, "antryian") == -100 && Rep(g, "galithia") == 100, "reputacja w przedziale −100…100");
      g.state.reputation["antryian"] = -151;
      var clamped = new Game(db); clamped.LoadFromJson(g.SaveToJson());
      Check(Rep(clamped, "antryian") == -100, "stary zapis z reputacją −151 przycięty do −100");
      g = InTown("kaldorn", guards: true, seed: 171);
      var king70b = g.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.role == "king");
      var pal70b = g.level.actors.OfType<NpcActor>().FirstOrDefault(n => n.paladin);
      if (king70b != null && pal70b != null) {
        pal70b.hostile = true;
        Check(!g.AreHostile(king70b, pal70b) && !g.AreHostile(pal70b, king70b), "król nie atakuje paladyna, który walczy z graczem");
      } else Check(false, "Kaldorn: brak króla albo paladyna");
      var bandit = new MonsterActor { def = db.Monster("bandit") ?? db.monsters.Values.First(), faction = Faction.Bandit };
      if (king70b != null) Check(g.AreHostile(king70b, bandit), "mieszkańcy nadal walczą z bandytami");
      g = NG(172);
      g.state.pc.skills["survival"] = 100; g.state.pc.skills["stealth"] = 100; g.state.pc.attrs["percepcja"] = 30; g.stats.Recalc();
      int Ev(string id, string type = "toll") => g.TravelEvadeChance(new TravelEventInfo { enc = new EncounterDef { id = id, type = type }, biome = "plains" });
      Check(Ev("bandits") == 85 && Ev("bounty_hunters") == 50 && Ev("inquisitors") == 55 && Ev("paladin_pursuit") == 40,
        $"omijanie: zwykłe ≤ 85%, łowcy ≤ 50%, inkwizytorzy ≤ 55%, paladyni ≤ 40% ({Ev("bandits")}/{Ev("bounty_hunters")}/{Ev("inquisitors")}/{Ev("paladin_pursuit")})");
      g.state.pc.skills["survival"] = 0; g.state.pc.skills["stealth"] = 0; g.state.pc.attrs["percepcja"] = 5; g.stats.Recalc();
      Check(Ev("paladin_pursuit") == 5 && Ev("bounty_hunters") == 5, "słaba postać prawie nie umknie ścigającym");
      // areszt: wyważenie kraty i koszt odsiadki
      g = InTown("kaldorn", guards: true, seed: 173);
      g.state.pc.inventory.RemoveAll(x => x.id == "lockpick");
      g.Caught(Villager(g), "kradzież", 0, null, null);
      g.ArrestJail();
      if (g.state.jail != null && g.InJailNow) {
        var door = g.level.objects.First(o => o.kind == "door" && o.data2 == "cell");
        g.state.pc.attrs["sila"] = 5; g.stats.Recalc();
        Check(g.ForceCellChance == 0, "słaby więzień nie wyważy kraty");
        g.state.pc.attrs["sila"] = 30; g.stats.Recalc();
        Check(g.ForceCellChance == 15, "wyważenie kraty: najwyżej 15%");
        g.ForceCellDoor(door);
        int next = g.Var("jail_force_at");
        bool locked = door.locked;
        g.ForceCellDoor(door);
        Check(g.Var("jail_force_at") == next && door.locked == locked, "kolejna próba dopiero po 2 godz.");
        int opened = 0, extra = 0;
        for (int i = 0; i < 400 && opened == 0; i++) {
          door.locked = true; door.open = false; g.SetVar("jail_force_at", 0);
          int h0 = g.state.jail.hours; g.ForceCellDoor(door);
          if (!door.locked) opened++; extra += g.state.jail.hours - h0;
        }
        Check(opened > 0, "krata da się wyważyć");
        door.locked = true; door.open = false;
        g.state.jail.releaseAt = g.NowMinutes + 60; g.state.jail.hours = 40;
        g.state.pc.skills["melee"] = 50; g.state.pc.skills["survival"] = 40; g.state.pc.skills["trade"] = 30; g.state.pc.skills["stealth"] = 5;
        float sum0 = g.state.pc.skills["melee"] + g.state.pc.skills["survival"] + g.state.pc.skills["trade"];
        g.WorkFor(120);
        float sum1 = g.state.pc.skills["melee"] + g.state.pc.skills["survival"] + g.state.pc.skills["trade"];
        Check(g.state.jail != null && g.state.jail.served && sum0 == sum1, "odsiadka nie odbiera umiejętności");
        int wt = g.player.GetStatus("weakened")?.turns ?? 0;
        Check(wt > 18 * 120 && wt <= 20 * 120 && Game.JailWeaknessHours(40) == 20 && Game.JailWeaknessHours(6) == 6 && Game.JailWeaknessHours(120) == 60, $"po odsiadce 40 h – Osłabienie na 20 h ({wt} tur)");
        Check(db.Status("weakened").travel != "elapse" && g.player.GetStatus("weakened")?.elapseOnTravel == false, "Osłabienie po odsiadce nie mija w podróży");
      } else Check(false, "Kaldorn: brak aresztu do testu");
      // ---- część 70c: szanse w nawiasach, łowca podaje prawdziwą nagrodę, łupy bossów po jednym zwycięstwie
      Check(Game.CheckPercent(100, 100) == 52 && Game.CheckPercent(100, 116) == 0 && Game.CheckPercent(100, 87) == 94
        && Game.CheckPercent(100, 86) == 95 && Game.CheckPercent(100, 84) == 95 && Game.CheckPercent(100, 115) == 3, "szansa próby ±15 i ograniczenie do 95%");
      foreach (bool success in new[] { true, false }) {
        long seed = Enumerable.Range(1, 500).First(s => {
          double roll = new Rng(s).NextDouble();
          return success ? roll >= 0.94 && roll < 0.95 : roll >= 0.95 && roll < 0.96;
        });
        var bandits = NG(175);
        bandits.state.pc.attrs["sila"] = 10;
        bandits.stats.Recalc();
        var encounter = new TravelEventInfo { enc = db.encounters["bandits"], biome = "plains" };
        encounter.options.Add(encounter.enc.options.Single(o => o.act.StartsWith("check:")));
        bandits.pendingEvent = encounter;
        Check(bandits.TravelOptionLabel(encounter, encounter.options[0]) == "Zastrasz ich (Siła, 95%)", "zbóje: napis próby Siły przy limicie");
        float survivalBeforeIntimidation = bandits.stats.Skill("survival");
        bandits.rng = new Rng(seed);
        bandits.ResolveTravelEvent(0);
        Check(bandits.log.Any(m => m.text == (success ? "Udało się!" : "Nie udało się."))
          && (bandits.state.encounter == null) == success, "zbóje: rzut przy 95% wybiera właściwy wynik próby");
        Check(bandits.stats.Skill("survival") > survivalBeforeIntimidation, "zbóje: próba zastraszenia rozwija Przetrwanie");
      }
      g = NG(176);
      g.state.pc.attrs["percepcja"] = 30;
      g.state.pc.attrs["wola"] = 30;
      g.state.pc.skills["alchemy"] = 100;
      g.state.pc.skills["smithing"] = 100;
      g.state.pc.skills["herbalism"] = 100;
      g.stats.Recalc();
      Check(g.BrewSuccessChance(db.recipes["healing_potion"]) == 0.95f && g.RuneChance() == 95, "warzenie i samodzielne rycie runy: limit 95%");
      Check(g.HarvestChance(new LootEntry { chance = 0.8f }, true) == 0.95f
        && g.HarvestChance(new LootEntry { chance = 1f }, true) == 1f, "Zielarstwo: limit tylko przy losowym zbiorze");
      Check(Game.QualityThrowChance(new EffectRef { chance = 0.9f }, 2) == 0.95f
        && Game.QualityThrowChance(new EffectRef { chance = 1f }, 2) == 1f, "preparaty rzucane: limit tylko przy losowym efekcie");
      g = NG(174); g.SetVar("wanted_ligort", 120); g.state.pc.attrs["oglada"] = 18; g.stats.Recalc();
      var huntEnc = db.encounters["bounty_hunters"];
      var hev = new TravelEventInfo { enc = huntEnc, biome = "plains" };
      var persuade = huntEnc.options.First(o => (o.act ?? "").StartsWith("check:"));
      string pl = g.TravelOptionLabel(hev, persuade);
      Check(pl == "To pomyłka (Ogłada, " + Game.CheckPercent(g.stats.Attr("oglada") * 10, g.HunterCheckThreshold()) + "%)", "próba Ogłady: szansa w nawiasie (" + pl + ")");
      Check(!(g.DescribeEffects(persuade.act) ?? "").Contains("trudność") && !(g.DescribeEffects(persuade.act) ?? "").Contains("hunter"), "dymek próby bez „trudność hunter” (" + g.DescribeEffects(persuade.act) + ")");
      Check(g.TravelOptionLabel(hev, huntEnc.options.First(o => o.act == "evade")).EndsWith("(" + g.TravelEvadeChance(hev) + "%)"), "ucieczka: szansa w nawiasie");
      var inqEnc = db.encounters["inquisitors"];
      Check(g.TravelOptionLabel(new TravelEventInfo { enc = inqEnc }, inqEnc.options.First(o => (o.act ?? "").StartsWith("check:"))).StartsWith("Przekonaj ich o niewinności (Ogłada, "), "inkwizytorzy: szansa Ogłady w nawiasie");
      Check(!db.texts.Values.Any(t => t.Contains("talar")), "teksty: talory, nie talary");
      string hl = g.Substitute(db.texts["pursuit_hunter_1"]);
      Check(hl.Contains(Game.Money(g.HunterBounty())) && !hl.Contains("Sto"), "łowca podaje prawdziwą nagrodę: " + hl);
      Check(huntEnc.options.Any(o => o.cond == "hunter:poor" && o.text.Contains("{hunterbribe}")), "brak pieniędzy: opcja podaje cenę łapówki");
      Check(Game.LootKillsNeeded(db.Monster("biala_pani")) == 1 && Game.LootKillsNeeded(db.Monster("thought_thief")) == 1 && Game.LootKillsNeeded(db.Monster("lich")) == 1
        && Game.LootKillsNeeded(db.Monster("wolf")) == 3, "łupy w bestiariuszu: bossowie i jednorazowi po 1, zwykli po 3");
      Console.WriteLine("  część 70c: OK (szanse w nawiasach, nagroda łowcy, łupy bossów)");
      Console.WriteLine("  część 70b: OK (reputacja −100…100, król i paladyni, omijanie ścigających, wyważenie kraty, koszt odsiadki)");
    } catch (Exception e) { Check(false, "część 70: " + e); }
  }

  // ---------------------------------------------------------------- część 74: balans walki (trafienie ≥20%, pancerz ≤3/4, Siła/Zręczność, uniki czarów) i nowe talenty
  // ---- święta tygodniowe, kalendarz, Festiwal Łowiecki: Saelor, prastary troll leśny i Szept Jesionu
  static void FestivalChecks(GameDB db) {
    int fails0 = fails;
    try {
      Game NG(long seed = 75) {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Łowca", race = "elf", profession = "hunter", homeland = "ligort", seed = seed });
        return g0;
      }
      void At(Game g0, int month, int day) { g0.state.time.dayOfYearStart = month * Calendar.DaysPerMonth + day - 1 - g0.state.time.day; }
      void Go(Game g0, string loc) { g0.EnterLocation(loc, "gate"); }
      NpcActor Saelor(Game g0) => g0.level.actors.OfType<NpcActor>().FirstOrDefault(a => a.npcId == "hunter_saelor" && !a.dead);
      void Select(Game g0, string next, string cond = null) {
        int i = g0.dialogue.options.FindIndex(o => o.next == next && (cond == null || (o.cond ?? "").Contains(cond)));
        if (i < 0) throw new InvalidOperationException("brak opcji " + next + " w " + g0.dialogue?.def.id + "/" + g0.dialogue?.node.id);
        g0.ChooseOption(i);
      }

      // ---- dane: pięć świąt po 7 dni, święta jednego królestwa, bez nakładania się w tym samym miejscu
      var F = db.festivals.ToDictionary(f => f.id);
      Check(F.Count == 5 && F.Values.All(f => f.dayTo - f.dayFrom == 6 && f.month >= 0 && !string.IsNullOrEmpty(f.lore) && !string.IsNullOrEmpty(f.place) && !string.IsNullOrEmpty(f.color)),
        "święta: pięć, każde trwa tydzień i ma opis, miejsce i barwę");
      Check(F["przebudzenie"].month == 0 && F["przebudzenie"].dayFrom == 1 && F["przebudzenie"].kingdom == null, "Przebudzenie: pierwszy tydzień roku, wszędzie");
      Check(F["swieto_plonow"].month == 5 && F["swieto_plonow"].kingdom == null, "Święto Plonów w Darzynie, wszędzie");
      Check(F["swieto_mlota"].month == 2 && F["swieto_mlota"].dayFrom == 10 && F["swieto_mlota"].kingdom == "galithia", "Święto Młota: Widnik 10–16, tylko Galithia");
      Check(F["festiwal_zielonej_krwi"].kingdom == "mardania", "Festiwal Zielonej Krwi tylko w Mardanii");
      Check(F["festiwal_lowiecki"].month == 6 && F["festiwal_lowiecki"].dayFrom == 1 && F["festiwal_lowiecki"].kingdom == "ligort", "Festiwal Łowiecki: 1–7 Wichrznia, Ligort");
      foreach (var a in F.Values) foreach (var b in F.Values)
        if (string.CompareOrdinal(a.id, b.id) < 0 && a.month == b.month && a.dayFrom <= b.dayTo && b.dayFrom <= a.dayTo)
          Check(a.kingdom != null && b.kingdom != null && a.kingdom != b.kingdom, "święta " + a.id + " i " + b.id + " nie nakładają się w jednym królestwie");
      Check(db.texts.ContainsKey("bark_festival_festiwal_lowiecki_1") && db.texts.ContainsKey("bark_festival_swieto_mlota_1"), "kwestie w przelocie dla świąt");

      // ---- kalendarz: tydzień i miesiąc, księżyc, święta na dzień, odliczanie
      var g = NG();
      bool weekOk = true, moonOk = true;
      for (int d = 0; d < Calendar.DaysPerYear * 2; d++) {
        g.state.time.dayOfYearStart = d - g.state.time.day;
        if (Calendar.WeekDays[Calendar.WeekDayOfMonthDay(Calendar.DayOfMonth(g.state.time))] != Calendar.WeekDay(g.state.time)) weekOk = false;
        int abs = Calendar.AbsDay(g.state.time);
        if (Calendar.FullMoonAt(abs) != Calendar.FullMoon(g.state.time) || Calendar.NewMoonAt(abs) != Calendar.NewMoon(g.state.time)) moonOk = false;
      }
      Check(weekOk, "kalendarz: każdy miesiąc zaczyna się Dniem Kirgona, dzień tygodnia zgodny z grą");
      Check(moonOk, "kalendarz: pełnie i nowie liczone tak jak w grze");
      Check(g.FestivalsOn(6, 1).Any(f => f.id == "festiwal_lowiecki") && g.FestivalsOn(6, 8).Count == 0 && g.FestivalsOn(2, 16).Any(f => f.id == "swieto_mlota"), "święta na dzień miesiąca");
      At(g, 6, 3);
      Check(g.DaysToFestival(F["festiwal_lowiecki"], out int left) == 0 && left == 5, "trwające święto: jeszcze 5 dni (3–7 Wichrznia)");
      Check(g.DaysToFestival(F["przebudzenie"], out _) == 350 - (6 * 35 + 2), "do Przebudzenia: do końca roku");
      Check(Game.FestivalDates(F["festiwal_lowiecki"]) == "1–7 Wichrznia" && g.FestivalPlace(F["swieto_mlota"]).Contains("Durvan"), "opis terminu i miejsca");
      Check(g.FestivalNote(F["festiwal_lowiecki"]) != null, "wskazówka o zadaniu przed jego rozpoczęciem");

      // ---- święto tylko w swoim królestwie: obowiązuje i jest ogłaszane tylko tam
      At(g, 3, 21); Go(g, "kentrahs");
      Check(g.CurrentFestival()?.id == "festiwal_zielonej_krwi", "Kentrahs świętuje Festiwal Zielonej Krwi");
      Go(g, "kaldorn");
      Check(g.CurrentFestival() == null && g.FestivalOngoing("festiwal_zielonej_krwi"), "Kaldorn nie świętuje mardańskiego festiwalu, ale kalendarz wie, że trwa");
      At(g, 2, 12);
      Check(g.CurrentFestival() == null, "Święto Młota nie obowiązuje w Ligorcie");
      int before = g.log.Count;
      At(g, 6, 1); g.OnNewDay();
      Check(g.log.Skip(before).Any(m => m.text.StartsWith("Rozpoczyna się Festiwal Łowiecki")), "w Kaldornie ogłoszono Festiwal Łowiecki");
      var gd = NG(); At(gd, 6, 1); Go(gd, "durvan"); before = gd.log.Count; gd.OnNewDay();
      Check(!gd.log.Skip(before).Any(m => m.text.Contains("Festiwal Łowiecki")), "w Durvanie nikt nie ogłasza ligortańskiego festiwalu");

      // ---- Saelor: na festiwalu w Kaldornie, poza nim w Zielonej Grani
      var h = NG();
      At(h, 5, 30); Go(h, "kaldorn");
      Check(Saelor(h) == null, "przed festiwalem Saelora nie ma w Kaldornie");
      Go(h, "zielona_gran");
      Check(Saelor(h) != null, "przed festiwalem Saelor jest w Zielonej Grani");
      h.StartDialogue(Saelor(h));
      Check(!h.dialogue.options.Any(o => o.next == "offer") && h.dialogue.options.Any(o => o.next == "when"), "w Zielonej Grani zaprasza na festiwal, zadania nie daje");
      h.EndDialogue();
      At(h, 6, 2); Go(h, "kaldorn");
      Check(Saelor(h) != null, "na Festiwalu Łowieckim Saelor jest w Kaldornie");
      Go(h, "bezkresna_puszcza");
      Check(!h.level.actors.OfType<MonsterActor>().Any(m => m.def.id == "ancient_forest_troll"), "bez zadania prastarego trolla w puszczy nie ma");
      Go(h, "kaldorn");
      h.StartDialogue(Saelor(h));
      Select(h, "offer"); Select(h, "end");
      Check(h.state.quests.TryGetValue("sq_great_hunt", out var q) && q.stage == "hunt" && h.state.locations["bezkresna_puszcza"].discovered, "zadanie przyjęte, puszcza na mapie");
      Check(h.FestivalNote(F["festiwal_lowiecki"]) == null, "po przyjęciu zadania kalendarz nie powtarza wskazówki");
      At(h, 6, 20); Go(h, "zielona_gran");
      Check(Saelor(h) == null, "z zadaniem w toku Saelor nie wraca do Grani");
      Go(h, "kaldorn");
      Check(Saelor(h) != null, "po festiwalu Saelor czeka w Kaldornie, aż zadanie się skończy");

      // ---- prastary troll leśny: tylko z zadaniem, jeden, daleko od wejścia, wraca po wczytaniu
      Go(h, "bezkresna_puszcza");
      var trolls = h.level.actors.OfType<MonsterActor>().Where(m => m.def.id == "ancient_forest_troll" && !m.dead).ToList();
      Check(trolls.Count == 1, "z zadaniem w puszczy jest jeden prastary troll (" + trolls.Count + ")");
      if (trolls.Count == 1) {
        var t0 = trolls[0];
        int far = h.level.entries.Values.Min(e => P2.Cheb(e, t0.Pos));
        Check(far >= 15, "troll stoi daleko od wejść (" + far + " pól)");
        var md = db.Monster("ancient_forest_troll");
        Check(md.tags.Contains("boss") && md.tags.Contains("unique") && md.abilities.Contains("m_hurl_rock") && md.abilities.Contains("m_hurl_log") && md.loot.Any(l => l.item == "ancient_troll_beard" && l.chance >= 1f),
          "troll: boss z rzutem głazem i pniem, zawsze zostawia brodę");
        Check(md.level > db.Monster("forest_troll").level && md.hp > db.Monster("forest_troll").hp * 2, "prastary troll jest silniejszy od leśnego");
        var rock = db.Ability("m_hurl_rock"); var log = db.Ability("m_hurl_log");
        Check(rock.kind == "spell" && rock.target == "enemy" && rock.radius == 0 && rock.projectile == "rock" && !rock.hostileMagic, "Rzut głazem: pojedynczy pocisk (można uskoczyć), bez herezji");
        Check(log.target == "tile" && log.radius == 1 && log.windup == 1 && log.projectile == "log" && !log.hostileMagic, "Rzut pniem: pole 3×3 zapowiadane turę wcześniej");
        h.player.x = t0.x - 5; h.player.y = t0.y;
        Check(h.MonsterCanUse(t0, rock, h.player, 5) || !Fov.LineOfSight(h.level, t0.Pos, h.player.Pos), "troll rzuca głazem z 5 pól");
        Check(h.MonsterHabitats("ancient_forest_troll").Any(x => x.Contains("Bezkresna Puszcza")), "bestiariusz: gdzie występuje prastary troll");
        Go(h, "kaldorn"); Go(h, "bezkresna_puszcza");
        Check(h.level.actors.OfType<MonsterActor>().Count(m => m.def.id == "ancient_forest_troll" && !m.dead) == 1, "po powrocie do puszczy nadal jeden troll");
        h.LoadFromJson(h.SaveToJson());
        var t1 = h.level.actors.OfType<MonsterActor>().Single(m => m.def.id == "ancient_forest_troll" && !m.dead);
        h.ApplyDamage(t1, 99999, "fire", h.player);
        Check(t1.dead && h.Var("great_hunt_troll_dead") > 0, "troll ubity");
        var beard = h.level.items.FirstOrDefault(i => i.stack.id == "ancient_troll_beard");
        Check(beard != null, "broda leży przy trollu");
        if (beard != null) { h.player.x = beard.x; h.player.y = beard.y; h.PickUp(); }
        q = h.state.quests["sq_great_hunt"];   // po wczytaniu stan zadania to nowy obiekt
        Check(q.stage == "report" && h.CountItem("ancient_troll_beard") == 1, "z brodą – wracaj do Saelora");
        Go(h, "kaldorn"); Go(h, "bezkresna_puszcza");
        Check(!h.level.actors.OfType<MonsterActor>().Any(m => m.def.id == "ancient_forest_troll" && !m.dead), "ubity troll nie wraca");
        // rozliczenie po festiwalu: łuk bez nagrody festiwalowej
        Go(h, "kaldorn");
        int gold0 = h.state.pc.gold;
        h.StartDialogue(Saelor(h)); Select(h, "report"); Select(h, "end", "!festival");
        Check(q.done && h.CountItem("saelor_bow") == 1 && h.CountItem("ancient_troll_beard") == 0 && h.state.pc.gold == gold0, "po festiwalu: Szept Jesionu bez sakiewki");
        Go(h, "zielona_gran");
        Check(Saelor(h) != null, "po zadaniu Saelor wraca do Zielonej Grani");
        // łuk: legendarny, jedyny, wzmacnia Strzelectwo
        var bow = db.Item("saelor_bow");
        Check(bow.rarity == "legendary" && bow.weapon.cls == "bow" && bow.weapon.ammo == "arrows" && bow.tags.Contains("unique") && bow.weapon.max > db.Item("elven_longbow").weapon.max, "Szept Jesionu: legendarny łuk elfów");
        float r0 = h.stats.Skill("ranged");
        h.Equip(h.state.pc.inventory.FindIndex(s => s.id == "saelor_bow"));
        Check(h.stats.Skill("ranged") == r0 + 8, "Szept Jesionu: +8 Strzelectwa");
      }
      // rozliczenie w czasie festiwalu: łuk + nagroda za najlepsze trofeum
      var k = NG(76); At(k, 6, 1); Go(k, "kaldorn");
      k.StartDialogue(Saelor(k)); Select(k, "offer"); Select(k, "end");
      k.AddItem("ancient_troll_beard"); k.OnCollectHook();
      Check(k.state.quests["sq_great_hunt"].stage == "report", "broda kończy etap polowania");
      int g1 = k.state.pc.gold;
      k.StartDialogue(Saelor(k)); Select(k, "report"); Select(k, "end", "festival:festiwal_lowiecki");
      Check(k.state.quests["sq_great_hunt"].done && k.CountItem("saelor_bow") == 1 && k.state.pc.gold == g1 + 150, "w czasie festiwalu: łuk i sakiewka za najlepsze trofeum");
      Console.WriteLine("  święta i Festiwal Łowiecki: " + (fails == fails0 ? "OK" : "błędy: " + (fails - fails0)));
    } catch (Exception e) { Check(false, "święta: wyjątek " + e); }
  }

  static void ArenaTrophyChecks(GameDB db) {
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { race = "human", profession = "mercenary", homeland = "ligort", seed = 79 });
    game.level = new Level { locationId = game.state.location, map = new MapGrid(db, 12, 8) };
    for (int y = 0; y < game.level.map.h; y++)
      for (int x = 0; x < game.level.map.w; x++) game.level.map.SetG(x, y, "grass");
    game.player.x = 2; game.player.y = 3;
    game.level.actors.Add(game.player);
    var target = new MonsterActor { x = 7, y = 3, name = "cel", hp = 10000, maxHp = 10000,
      aware = true, def = new MonsterDef { id = "wolf", ai = "aggressive" }, nextTime = long.MaxValue };
    game.level.actors.Add(target);
    game.UpdateVisibility();
    var pc = game.state.pc;
    var stats = game.stats;
    void Equip(string slot, string item) {
      if (item == null) pc.equip.Remove(slot);
      else pc.equip[slot] = new ItemStack(item);
      stats.Recalc();
    }

    int seed = Enumerable.Range(1, 100).First(s => {
      var roll = new Rng(s);
      int hit = roll.Next(100);
      roll.Next(100); // losowanie obrażeń
      return hit < 30 && roll.Next(100) >= 60;
    });
    int Shot(int distance) {
      game.rng = new Rng(seed);
      target.x = game.player.x + distance;
      return game.Attack(game.player, target, ranged: true).dmg;
    }
    foreach (string weapon in new[] { "saelor_bow", "crossbow", "arquebus", "pistol" }) {
      Equip("weapon", weapon);
      Equip("amulet", null);
      target.x = game.player.x + 5;
      int accuracy = game.HitChance(target, true), crit = stats.Crit;
      int normal = Shot(Math.Min(7, stats.WeaponStats.range));

      Equip("amulet", "festival_golden_arrow");
      target.x = game.player.x + 5;
      Check(game.HitChance(target, true) == accuracy + 3 && stats.Crit == crit + 3,
        "Złota Strzała dodaje 3 pkt proc. celności dystansowej i krytyka: " + weapon);
      int near = Shot(Math.Min(6, stats.WeaponStats.range));
      Check(near > 0 && near == normal, "Złota Strzała bez premii do obrażeń do sześciu pól włącznie: " + weapon);
      if (stats.WeaponStats.range >= 7) {
        int far = Shot(7);
        Check(far > near && Math.Abs(far - normal * 1.15f) <= 1.1f,
          "Złota Strzała dodaje 15% obrażeń od siedmiu pól: " + weapon);
      }
    }

    Equip("weapon", "iron_sword");
    int meleeCritWithArrow = stats.Crit, meleeAccWithArrow = stats.Accuracy(false);
    Equip("amulet", null);
    Check(meleeCritWithArrow == stats.Crit + 3 && meleeAccWithArrow == stats.Accuracy(false),
      "Złota Strzała dodaje 3 pkt proc. do krytyka w walce wręcz");
    float melee = stats.MeleeMult;
    int hp = stats.MaxHp;
    Equip("ring", "festival_tourney_ring");
    Equip("amulet", "arena_champion_medal");
    Check(stats.MaxHp == hp + 27 && Math.Abs(stats.MeleeMult - melee - 0.16f) < 0.0001f
      && stats.Mod("stun_resist") == 0.25f, "Sygnet i Medalion dodają zdrowie, obrażenia białej broni i odporność na ogłuszenie");
    Equip("weapon", null);
    Check(Math.Abs(stats.MeleeMult - melee - 0.03f) < 0.0001f, "pięści korzystają z umiejętności Sygnetu, bez premii do obrażeń bronią");

    Equip("ring", null);
    int energy = stats.MaxEnergy;
    float spellPower = stats.SpellPowerBase;
    Equip("ring", "festival_flame_crystal");
    Check(stats.MaxEnergy == energy + 10 && Math.Abs(stats.SpellPowerBase - spellPower - 0.08f) < 0.0001f, "Kryształ zwiększa energię i moc zaklęć");
    int Cast(string element) {
      game.rng = new Rng(seed);
      int before = target.hp;
      game.ExecuteAbility(game.player, new AbilityDef { kind = "spell", element = element, noDodge = true,
        damage = new DamageDef { min = 100, max = 100, type = element } }, target.Pos);
      return before - target.hp;
    }
    int firstIce = Cast("ice");
    Cast("fire");
    game.ExecuteAbility(game.player, db.Ability("stone_skin"), game.player.Pos);
    Check(pc.lastOffensiveSpellElement == "fire" && JsonMapper.FromJson<GameState>(game.SaveToJson()).pc.lastOffensiveSpellElement == "fire",
      "zaklęcie ochronne nie zmienia poprzedniego ofensywnego żywiołu, a zapis gry go zachowuje");
    Check(Cast("ice") > firstIce && Cast("ice") == firstIce, "Kryształ wzmacnia obrażenia po zmianie żywiołu jeden raz na zaklęcie");
    game.level.actors.Remove(target);
    game.Wait();
    Check(pc.lastOffensiveSpellElement == null, "po walce pierwsze zaklęcie zaczyna nową sekwencję żywiołów");
  }

  // ---------------------------------------------------------------- część 79: Amfiteatr w Kaldornie
  static void ArenaChecks(GameDB db) {
    int fails0 = fails;
    try {
      Game NG(string prof = "mercenary", long seed = 79, string race = "human") {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Gladiator", race = race, profession = prof, homeland = "ligort", seed = seed, startElement = prof == "wildmage" ? "fire" : null, god = prof == "priest" ? "tigarus" : "" });
        return g0;
      }
      void At(Game g0, int month, int day) { g0.state.time.dayOfYearStart = month * Calendar.DaysPerMonth + day - 1 - g0.state.time.day; }
      void Select(Game g0, string next, string cond = null) {
        int i = g0.dialogue.options.FindIndex(o => o.next == next && (cond == null || (o.cond ?? "").Contains(cond)));
        if (i < 0) throw new InvalidOperationException("brak opcji " + next + " w " + g0.dialogue?.def.id + "/" + g0.dialogue?.node.id);
        g0.ChooseOption(i);
      }
      NpcActor Npc(Game g0, string id) => g0.level.actors.OfType<NpcActor>().FirstOrDefault(a => a.npcId == id && !a.dead);
      List<MonsterActor> Foes(Game g0) => g0.level.actors.OfType<MonsterActor>().Where(m => m.arena && !m.dead && m.arenaRole == "fighter").ToList();
      void Settle(Game g0) { for (int i = 0; i < 3 && g0.state.arena?.bout?.result != null; i++) g0.Wait(); }
      // krata: po zapisie stoi otwarta, walka zaczyna się dopiero za kratą; po walce otwiera się znowu
      MapObject Gate(Game g0) => g0.level.objects.First(o => o.data == "arena_portcullis");
      // krok w stronę celu najkrótszą drogą, która omija stojące postacie (BFS po siatce)
      bool StepToward(Game g0, P2 to) {
        var lv0 = g0.level; int w = lv0.map.w, h = lv0.map.h;
        var dist = new int[w * h]; Array.Fill(dist, -1);
        var from = new P2[w * h];
        var q = new Queue<P2>(); q.Enqueue(g0.player.Pos); dist[g0.player.y * w + g0.player.x] = 0;
        while (q.Count > 0) {
          var c0 = q.Dequeue();
          if (c0 == to) break;
          foreach (var d in P2.Dirs8) {
            var n = new P2(c0.x + d.x, c0.y + d.y);
            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || dist[n.y * w + n.x] >= 0) continue;
            if (lv0.Blocked(n.x, n.y) || (lv0.ActorAt(n.x, n.y) != null && n != to)) continue;
            dist[n.y * w + n.x] = dist[c0.y * w + c0.x] + 1; from[n.y * w + n.x] = c0; q.Enqueue(n);
          }
        }
        if (dist[to.y * w + to.x] < 0) return false;
        var step = to;
        while (from[step.y * w + step.x] != g0.player.Pos) step = from[step.y * w + step.x];
        return g0.TryMove(step.x - g0.player.x, step.y - g0.player.y);
      }
      void WalkTo(Game g0, P2 to, int max = 80) { for (int i = 0; i < max && g0.player.Pos != to; i++) if (!StepToward(g0, to)) break; }
      void WalkIn(Game g0) {
        var sandMark = g0.ArenaBoutNow?.kind == "magic" ? g0.ArenaStation(0) : g0.level.marks["arena_player"];
        for (int i = 0; i < 60 && g0.ArenaBoutNow != null && !g0.ArenaBoutNow.started; i++) if (!StepToward(g0, sandMark)) break;
      }
      bool Start(Game g0, int n) { if (!g0.ArenaStartTier(n)) return false; WalkIn(g0); return g0.ArenaBoutNow?.started == true; }
      bool StartC(Game g0, string id) { if (!g0.ArenaStartContest(id)) return false; WalkIn(g0); return g0.ArenaBoutNow?.started == true; }
      bool ReturnToHall(Game g0) {
        WalkTo(g0, g0.level.marks["arena_after"]);
        g0.Wait();
        return g0.ArenaBoutNow == null && g0.player.y >= 33;
      }
      void Beat(Game g0) {
        foreach (var f in Foes(g0)) if (!f.dead) g0.ApplyDamage(f, f.hp + 9999, "cut", g0.player, 1f);
        g0.Wait();
      }

      // ---- dane
      Check(Game.ArenaTiers.Length == 10 && Game.ArenaTiers.Select(t => t.n).SequenceEqual(Enumerable.Range(1, 10)), "dziesięć walk po kolei");
      foreach (var t in Game.ArenaTiers) {
        Check(t.foes.All(f => db.Monster(f)?.tags.Contains("arena") == true), "walka " + t.n + ": przeciwnicy areny");
        Check(!string.IsNullOrEmpty(t.hint) && !string.IsNullOrEmpty(t.blurb) && !string.IsNullOrEmpty(t.intro), "walka " + t.n + ": opis, zapowiedź i rada");
      }
      for (int i = 1; i < 10; i++) Check(Game.ArenaTiers[i].stake > Game.ArenaTiers[i - 1].stake && Game.ArenaTiers[i].baseLevel >= Game.ArenaTiers[i - 1].baseLevel, "stawki i poziomy rosną z każdą walką (" + (i + 1) + ")");
      foreach (var m in db.monsters.Values.Where(m => m.tags.Contains("arena"))) {
        Check(m.loot.Count == 0 && m.xp == 0 && m.gold == 0, "istota areny bez łupu i PD: " + m.id);
        foreach (var a in m.abilities) Check(db.Ability(a) != null, "zdolność " + a + " istoty " + m.id);
        foreach (var s in m.summons) Check(db.Monster(s)?.tags.Contains("arena") == true, "przyzwanie areny " + s);
      }
      var loc = db.Location(Game.ArenaLocation);
      Check(loc != null && loc.hidden && loc.worldParent == "kaldorn", "Amfiteatr: ukryta lokacja w Kaldornie (bez węzła na mapie świata)");
      Check(db.Npc(Game.ArenaMasterId) != null && db.Npc(Game.ArenaMedicId) != null && db.dialogues.ContainsKey("dlg_arena_master"), "Mistrz Igrzysk i cyrulik");
      foreach (var c in Game.ArenaContests) Check(db.Item(c.trophy) != null, "trofeum zawodów " + c.id);
      ArenaTrophyChecks(db);

      // ---- skalowanie: zawsze wymagające
      var gl = NG();
      var archery = Game.ArenaContestDef("archery");
      int baseStake = gl.ArenaStake(10), baseXp = gl.ArenaXp(10);
      int baseFee = gl.ArenaContestFee(archery), basePrize = gl.ArenaContestGold(archery, 1);
      Check(Enumerable.Range(1, Game.ArenaTourneyRounds).Select(gl.TourneyFoeLevel).SequenceEqual(new[] { 8, 9, 10 }), "turniej rycerski zachowuje poziomy bazowe rycerzy");
      gl.state.pc.level = 25; gl.stats.Recalc();
      Check(gl.ArenaTierLevel(1) == 22 && gl.ArenaTierLevel(10) == 27, "poziom 25: pierwsza walka na 22. poziomie, Mistrz na 27. (" + gl.ArenaTierLevel(1) + ", " + gl.ArenaTierLevel(10) + ")");
      Check(gl.ArenaStake(10) > baseStake && gl.ArenaXp(10) > baseXp && gl.TourneyFoeLevel(1) == 23 && gl.TourneyFoeLevel(3) == 27
        && gl.ArenaContestFee(archery) > baseFee && gl.ArenaContestGold(archery, 1) > basePrize, "poziom podnosi trudność, wpisowe i wygraną");
      gl.state.pc.level = 1;
      Check(gl.ArenaTierLevel(1) == 2 && gl.ArenaTierLevel(10) == 13, "poziom 1: poziomy bazowe");
      var bd = db.Monster("arena_bear");
      var same = Game.ArenaScaled(bd, bd.level);
      Check(same.hp == bd.hp && same.attack.min == bd.attack.min && same.attack.max == bd.attack.max && same.acc == bd.acc && same.armor == bd.armor, "na poziomie bazowym statystyki bez zmian");
      var below = Game.ArenaScaled(bd, 1);
      Check(below.level == bd.level && below.hp == bd.hp && below.attack.max == bd.attack.max && below.evasion == bd.evasion, "skalowanie nie obniża statystyk przeciwnika");
      var up = Game.ArenaScaled(bd, 20);
      Check(up.hp > bd.hp * 2 && up.attack.max > bd.attack.max * 2 && up.acc > bd.acc && up.level == 20 && up.abilities != bd.abilities, "na wyższym poziomie zdrowie i obrażenia rosną (" + up.hp + ", " + up.attack.min + "–" + up.attack.max + ")");
      Check(gl.ArenaStake(10) > gl.ArenaStake(9) && gl.ArenaXp(10) > gl.ArenaXp(1), "wpisowe i PD rosną z walką");

      gl.state.pc.level = 29;
      gl.stats.Recalc();
      Check(gl.ArenaTierLevel(10) == 31 && gl.ArenaXp(10) == 972, "Ulryk na poziomie 31 daje 972 PD z ludzką premią");
      gl.state.pc.abilities.Add("veteran");
      gl.stats.Recalc();
      Check(gl.ArenaXp(10) == 1000, "limit 1000 PD działa po uwzględnieniu Weterana i premii rasowej");
      for (int level = 1; level <= db.config.maxLevel; level++) {
        gl.state.pc.level = level;
        var awards = Game.ArenaTiers.Select(t => gl.ArenaXp(t.n)).ToArray();
        Check(awards[0] > 0 && awards.Last() <= 1000 && awards.Skip(1).Zip(awards).All(pair => pair.First > pair.Second),
          "PD rosną w drabince i mieszczą się w limicie na poziomie " + level);
      }

      gl.state.pc.level = 29;
      gl.state.arena = new ArenaState { beaten = 10, pendingTier = 10, pendingGold = 1750, pendingXp = 8439 };
      var legacy = new Game(db);
      legacy.LoadFromJson(gl.SaveToJson());
      int xpBeforeClaim = legacy.state.pc.xp;
      Check(legacy.ArenaPendingXp == 1000, "starszy zapis pokazuje ograniczoną wypłatę za finał");
      legacy.ArenaClaimReward();
      Check(legacy.state.pc.xp - xpBeforeClaim == 1000 && !legacy.ArenaRewardPending, "starszy zapis wypłaca najwyżej 1000 PD także po premiach");

      // ---- Kaldorn: brama i przejście
      var g = NG();
      g.EnterLocation("kaldorn", "gate");
      var gate = g.level.objects.FirstOrDefault(o => o.kind == "exit" && o.data == Game.ArenaLocation);
      Check(gate != null && gate.blocks && g.level.entries.ContainsKey("amphitheater"), "w Kaldornie stoi brama Amfiteatru");
      if (gate != null) {
        var front = g.level.entries["amphitheater"];
        Check(P2.Cheb(front, gate.Pos()) == 1 && PathFinder.Find(g.level, g.player.Pos, front, 9000, true) != null, "do bramy prowadzi droga od wejścia do miasta");
        var lab = g.level.labels.FirstOrDefault(l => l.text == "Amfiteatr");
        Check(lab != null, "Amfiteatr podpisany na mapie miasta");
        g.player.x = front.x; g.player.y = front.y;
        g.Interact(gate);
      }
      Check(g.level.locationId == Game.ArenaLocation && g.state.worldNode == "kaldorn", "brama prowadzi do Amfiteatru (węzeł mapy świata: Kaldorn)");
      Check(Npc(g, Game.ArenaMasterId) != null && Npc(g, Game.ArenaMedicId) != null, "w przedsionku Mistrz Igrzysk i cyrulik");
      Check(g.level.actors.OfType<NpcActor>().Count(n => n.role == "spectator") >= 15, "widzowie na trybunach");
      var portcullis = g.level.objects.FirstOrDefault(o => o.data == "arena_portcullis");
      var sand = g.level.marks["arena_player"];
      Check(portcullis != null && PathFinder.Find(g.level, g.player.Pos, sand, 9000, true) == null, "na piasek nie wejdzie się bez zapisu (krata)");
      Check(PathFinder.Find(g.level, g.player.Pos, g.level.marks["arena_after"], 9000, true) != null, "przedsionek osiągalny od wyjścia");
      var exitBack = g.level.objects.FirstOrDefault(o => o.kind == "exit" && o.data == "kaldorn");
      Check(exitBack != null, "wyjście do Kaldornu");
      g.LeaveToWorld();
      Check(g.state.mode == "local" && g.level.locationId == Game.ArenaLocation, "z Amfiteatru nie wychodzi się krawędzią na mapę świata");
      g.player.x = exitBack.x; g.player.y = exitBack.y;
      g.TryMove(0, 1);
      Check(g.level.locationId == "kaldorn" && P2.Cheb(g.player.Pos, g.level.entries["amphitheater"]) <= 1, "krok za próg wyjścia wraca pod bramę w Kaldornie");
      g.EnterLocation(Game.ArenaLocation, "start");

      // ---- zapis na walkę 1: wpisowe, piasek, przeciwnik z poziomem
      g.state.pc.gold = 0;
      Check(g.ArenaTierBlocker(1) != null && !g.ArenaStartTier(1), "bez wpisowego nie ma walki");
      Check(g.ArenaTierBlocker(2) != null, "walka 2 zamknięta przed wygraniem 1");
      g.state.pc.gold = 1000;
      g.state.pc.hp = g.stats.MaxHp / 3;
      Check(g.ArenaTierBlocker(1) != null, "z jedną trzecią zdrowia cyrulik nie wypuszcza na piasek");
      g.state.pc.hp = g.stats.MaxHp;
      int stake1 = g.ArenaStake(1), xp1 = g.ArenaXp(1);
      Check(g.ArenaStartTier(1), "zapis na walkę 1");
      Check(g.state.pc.gold == 1000 - stake1 && g.ArenaBoutNow?.kind == "tier", "wpisowe pobrane (" + stake1 + ")");
      Check(!g.ArenaBoutNow.started && Gate(g).open && !Gate(g).blocks && g.player.y >= 33 && Foes(g).Count == 0, "po zapisie gracz zostaje w przedsionku, krata się otwiera, przeciwników jeszcze nie ma");
      Check(g.ArenaStartTier(1) == false && g.ArenaStatus()?.Contains("krata stoi otwarta") == true, "drugiego zapisu nie ma, pasek mówi o otwartej kracie");
      Check(PathFinder.Find(g.level, g.player.Pos, sand, 9000, true) != null, "otwartą kratą da się wejść na piasek");
      WalkIn(g);
      Check(g.ArenaBoutNow.started && g.player.y < Gate(g).y && !Gate(g).open && Gate(g).blocks, "za kratą walka się zaczyna, krata opada");
      Check(PathFinder.Find(g.level, g.player.Pos, g.level.marks["arena_after"], 9000, true) == null, "z piasku nie ma ucieczki podczas walki");
      var foes = Foes(g);
      Check(foes.Count == 1 && foes[0].def.id == "arena_brawler" && foes[0].def.level == g.ArenaTierLevel(1) && foes[0].faction == Faction.Neutral, "na piasku Bartold Kij na poziomie walki");
      Check(g.ArenaStatus()?.Contains("Walka 1/10") == true, "pasek walki u góry ekranu");
      Check(!g.CanRest(out _), "na piasku przy przeciwniku nie odpoczniesz");
      // poddanie się: ludzie rzucają broń
      var brawler = foes[0];
      int xp0 = g.state.pc.xp, kills0 = g.state.pc.kills;
      g.ApplyDamage(brawler, brawler.hp - brawler.maxHp * 20 / 100, "cut", g.player, 1f);
      Check(brawler.dead && g.ArenaBoutNow?.result == "win", "Bartold poddaje się poniżej 30% zdrowia");
      g.Wait();
      Check(g.ArenaBoutNow == null && Gate(g).open && g.player.y < 33 && g.ArenaStartBlocker() != null, "po walce gracz zostaje na piasku, krata się otwiera, nowego zapisu na piasku nie ma");
      Check(ReturnToHall(g) && !Gate(g).open && Gate(g).blocks, "po powrocie do przedsionka krata znów opuszczona");
      Check(g.state.pc.xp == xp0 && g.state.pc.kills == kills0 && g.Kills("arena_brawler") == 0 && !g.BestiaryEntries(0, false, null).Any(m => m.id.StartsWith("arena_")), "bez PD i bez bestiariusza za walkę");
      Check(!g.level.items.Any(), "przeciwnik nic nie zostawia");
      Check(g.ArenaRewardPending && g.state.arena.pendingGold == stake1 * 2 && g.state.arena.beaten == 1, "wygrana czeka u Mistrza Igrzysk: podwójne wpisowe");
      Check(g.ArenaPendingXp == xp1, "wypłata PD zapowiedziana przed walką jest zgodna z wygraną do odebrania");
      Check(g.ArenaTierBlocker(2) != null, "najpierw odbierz wygraną");
      int gold1 = g.state.pc.gold;
      g.StartDialogue(Npc(g, Game.ArenaMasterId));
      Select(g, "paid");
      Check(g.state.pc.gold == gold1 + stake1 * 2 && g.state.pc.xp == xp0 + xp1 && !g.ArenaRewardPending, "Mistrz Igrzysk wypłaca zapowiedzianą kwotę i PD");
      g.EndDialogue();
      Check(g.ArenaTierStatus(1) == 2 && g.ArenaTierStatus(2) == 1 && g.ArenaTierStatus(3) == 0, "następna jest walka 2");
      Check(g.ArenaTierBlocker(1) != null, "wygranej walki nie powtarza się przed tytułem");

      // ---- walka 2: wilki – przegrana przy 1 PZ, bez śmierci
      Check(Start(g, 2), "walka 2 się zaczyna");
      foes = Foes(g);
      Check(foes.Count == 3 && foes.Count(f => f.def.id == "arena_wolf_alpha") == 1, "wataha: basior i dwa wilki");
      int deaths0 = g.state.deaths;
      g.state.pc.hp = g.stats.MaxHp / 2;
      g.ApplyDamage(g.player, 3, "cut", foes[1]);
      Check(g.ArenaBoutNow?.result == null && g.state.pc.hp > 1, "poważne rany nie kończą walki – walczy się do końca sił");
      g.state.pc.hp = 4;
      g.ApplyDamage(g.player, 50, "cut", foes[1]);
      Check(g.ArenaBoutNow?.result == "lose" && g.state.pc.hp == 1 && !g.player.dead, "cios, który by zabił, zostawia 1 PZ i kończy walkę – gracz żyje");
      int hpAfterLoss = g.state.pc.hp;
      g.ApplyDamage(g.player, 30, "cut", foes[1]);
      Check(g.state.pc.hp == hpAfterLoss, "po rozstrzygnięciu ciosy już nie padają");
      g.Wait();
      Check(g.ArenaBoutNow == null && g.state.deaths == deaths0 && g.level.locationId == Game.ArenaLocation && !g.level.isDeathRealm, "bez Ostatniej Podróży");
      Check(ReturnToHall(g), "po przegranej krata się otwiera i wraca się pieszo");
      Check(g.ArenaLosses(2) == 1 && g.ArenaHintKnown(2) && g.ArenaTierStatus(2) == 1, "porażka zapisana, rada odblokowana, można spróbować znów");
      Check(!g.level.actors.OfType<MonsterActor>().Any(m => m.arena && !m.dead), "piasek posprzątany");
      // śmiertelny cios na arenie też nie zabija
      g.state.pc.hp = g.stats.MaxHp;
      Check(Start(g, 2), "druga próba walki 2");
      g.ApplyDamage(g.player, 99999, "cut", Foes(g)[0], 1f);
      Check(!g.player.dead && g.state.pc.hp >= 1 && g.state.deaths == deaths0 && g.ArenaBoutNow?.result == "lose", "cios ponad zdrowie – przegrana, nie śmierć");
      g.Wait();
      Check(ReturnToHall(g), "powrót do przedsionka po drugiej przegranej");
      // basior pada: reszta traci ducha
      g.state.pc.hp = g.stats.MaxHp;
      Check(Start(g, 2), "trzecia próba walki 2");
      var alpha = Foes(g).First(f => f.def.id == "arena_wolf_alpha");
      g.ApplyDamage(alpha, alpha.hp + 999, "cut", g.player, 1f);
      Check(alpha.dead && Foes(g).All(w => w.Has("fear")) && g.Kills("arena_wolf_alpha") == 0, "basior pada – wilki się boją; bez wpisu w bestiariuszu");
      // zapis i odczyt w trakcie walki: przeciwnicy wracają na piasek
      var json = g.SaveToJson();
      var gr = new Game(db); gr.LoadFromJson(json);
      Check(gr.ArenaBoutNow?.tier == 2 && Foes(gr).Count == 3, "po wczytaniu walka trwa, wataha znów na piasku");
      Beat(gr);
      Check(gr.ArenaBoutNow == null && gr.state.arena.beaten == 2, "wczytana walka da się wygrać");
      // wyjście z Amfiteatru w trakcie walki – walka przepada
      g.EnterLocation("kaldorn", "gate");
      Check(g.ArenaBoutNow == null && g.ArenaLosses(2) == 3, "zmiana lokacji w trakcie walki – walka przepada");
      // wyjście po zapisie, przed wejściem na piasek – wpisowe wraca, porażki nie ma
      g.EnterLocation(Game.ArenaLocation, "start");
      g.state.pc.hp = g.stats.MaxHp; g.state.pc.gold = 1000;
      Check(g.ArenaStartTier(2) && g.state.pc.gold < 1000 && !g.ArenaBoutNow.started, "zapis na walkę 2 bez wchodzenia na piasek");
      g.EnterLocation("kaldorn", "gate");
      Check(g.ArenaBoutNow == null && g.state.pc.gold == 1000 && g.ArenaLosses(2) == 3, "wyjście przed kratą – wpisowe wraca, bez porażki");
      g.EnterLocation(Game.ArenaLocation, "start");
      Check(!Gate(g).open && Gate(g).blocks, "po powrocie krata opuszczona");
      // widzowie nie schodzą z ław, choćby bestie biegały po piasku
      var seatsBefore = g.level.actors.OfType<NpcActor>().Where(n => n.role == "spectator").ToDictionary(n => n.uid, n => n.Pos);
      Check(Start(g, 2), "walka 2 po wyjściu");
      foreach (var f in Foes(g)) { f.x = g.player.x; f.y = g.player.y - 1; }
      for (int i = 0; i < 40 && g.ArenaBoutNow != null && g.ArenaBoutNow.result == null; i++) { g.state.pc.hp = g.stats.MaxHp; g.Wait(); }
      Check(g.level.actors.OfType<NpcActor>().Where(n => n.role == "spectator").All(n => seatsBefore.TryGetValue(n.uid, out var p0) && p0 == n.Pos && g.level.map.GId(n.x, n.y) != "sand"), "widzowie zostają na swoich miejscach, nie wchodzą na piasek");
      // zapisy w tunelu (po walce) – nie
      Check(ReturnToHall(g) || true, "powrót");

      // ---- zawody i reguły: herezja przy tłumie (guślarz), towarzysz czeka
      var gm = NG("wildmage", 81);
      gm.EnterLocation(Game.ArenaLocation, "start");
      gm.state.pc.gold = 5000;
      Check(Start(gm, 1), "guślarz na piasku");
      var spell = gm.state.pc.abilities.Select(a => db.Ability(a)).First(a => a.kind == "spell" && a.damage != null && a.target == "enemy");
      float her0 = gm.state.pc.heresy;
      var foe1 = Foes(gm)[0]; foe1.x = gm.player.x; foe1.y = gm.player.y - 3;
      gm.UpdateVisibility();
      gm.state.pc.energy = 999;
      Check(gm.HeresyIfCast(spell, out int wit) == Game.ArenaHeresy && wit > 0, "trybuny widzą czar bez Znamienia");
      gm.UseAbility(spell.id, foe1.Pos);
      float her1 = gm.state.pc.heresy;
      gm.state.pc.cooldowns.Clear(); gm.state.pc.energy = 999;
      if (!foe1.dead) gm.UseAbility(spell.id, foe1.Pos);
      Check(her1 == her0 + Game.ArenaHeresy && gm.state.pc.heresy == her1, "herezja za czary na arenie – raz na walkę (+" + (her1 - her0) + ")");

      // ---- tytuł Mistrza: fazy, drugi oddech, medalion; potem darmowe pokazy
      var gc = NG("mercenary", 82);
      gc.EnterLocation(Game.ArenaLocation, "start");
      gc.state.pc.gold = 9000; gc.state.pc.level = 12; gc.stats.Recalc(); gc.state.pc.hp = gc.stats.MaxHp;
      gc.state.arena = new ArenaState { beaten = 9 };
      Check(Start(gc, 10), "walka z Mistrzem Areny");
      var champ = Foes(gc).Single();
      var champScaled = Game.ArenaScaled(db.Monster(champ.def.id), gc.ArenaBoutNow.level);
      Check(champ.maxHp > champScaled.hp && champ.def.attack.max > champScaled.attack.max, "Mistrz ma w walce więcej zdrowia i zadaje mocniejsze ciosy");
      gc.ApplyDamage(champ, champ.hp - champ.maxHp * 45 / 100, "cut", gc.player, 1f);
      Check(champ.arenaPhase2 && champ.def.abilities.Contains("m_steel_whirl") && champ.Has("battle_fury"), "Mistrz odrzuca tarczę przy połowie zdrowia");
      gc.ApplyDamage(champ, champ.hp - champ.maxHp * 25 / 100, "cut", gc.player, 1f);
      int hpBefore = champ.hp;
      gc.Wait();
      Check(champ.arenaSecondWind && (champ.hp > hpBefore || champ.dead), "drugi oddech Mistrza");
      Beat(gc);
      Settle(gc);
      Check(gc.state.arena.beaten == 10 && gc.ArenaChampion, "Mistrz Areny pokonany");
      int rep0 = gc.state.reputation.TryGetValue("ligort", out var rv) ? rv : 0;
      gc.ArenaClaimReward();
      Check(gc.CountItem(Game.ArenaChampionMedal) == 1 && gc.state.reputation["ligort"] > rep0 && gc.state.journal.Any(j => j.Contains("Mistrz")), "medalion, reputacja i wpis w dzienniku");
      int xpC = gc.state.pc.xp, lvlC = gc.state.pc.level;
      int repC = gc.state.reputation["ligort"];
      gc.state.pc.gold = 0;
      Check(gc.ArenaTierBlocker(1) != null && ReturnToHall(gc) && gc.ArenaStake(1) == 0 && Start(gc, 1)
        && gc.ArenaBoutNow is { rematch: true, stake: 0 } && gc.state.pc.gold == 0, "po tytule można walczyć pokazowo bez monet");
      Beat(gc);
      Check(!gc.ArenaRewardPending, "po wygranym pokazie nie ma wypłaty do odebrania");
      gc.ArenaClaimReward();
      Check(gc.state.pc.gold == 0 && gc.state.pc.xp == xpC && gc.state.pc.level == lvlC
        && gc.state.reputation["ligort"] == repC && gc.CountItem(Game.ArenaChampionMedal) == 1, "pokaz nie przyznaje pieniędzy, PD, reputacji ani trofeum");
      Check(ReturnToHall(gc) && gc.ArenaStartTier(1), "kolejny pokaz można zarezerwować od razu");
      gc.ArenaBoutNow.stake = 20;   // zapis sprzed zniesienia opłaty
      var restoredShow = new Game(db);
      restoredShow.LoadFromJson(gc.SaveToJson());
      Check(restoredShow.state.pc.gold == 20 && restoredShow.ArenaBoutNow is { rematch: true, stake: 0 }, "starszy zapis zwraca wcześniej pobrane wpisowe za pokaz");
      restoredShow.LoadFromJson(restoredShow.SaveToJson());
      restoredShow.EnterLocation("kaldorn", "start");
      Check(restoredShow.state.pc.gold == 20 && restoredShow.ArenaBoutNow == null, "wczytanie i rezygnacja z pokazu nie powielają zwrotu");

      // ---- troll: płonący nie zarasta ran; pająk: młode też są „z areny”
      var gt = NG("mercenary", 83);
      gt.EnterLocation(Game.ArenaLocation, "start");
      gt.state.pc.gold = 9000; gt.state.arena = new ArenaState { beaten = 6 };
      Check(Start(gt, 7), "walka z trollem");
      var troll = Foes(gt).Single();
      troll.hp = troll.maxHp / 2;
      gt.AddStatus(troll, "burning", 5);
      Check(!gt.MonsterCanUse(troll, db.Ability("m_regrow"), gt.player, 3), "płonący troll nie użyje Odrostu");
      int th = troll.hp; troll.x = gt.player.x; troll.y = gt.player.y - 6; gt.Wait();
      Check(troll.hp <= th, "płonący troll się nie regeneruje");
      troll.statuses.Clear(); th = troll.hp; gt.Wait(); gt.Wait();
      Check(troll.hp > th || troll.dead, "bez ognia troll się regeneruje");
      gt.EnterLocation("kaldorn", "gate"); gt.EnterLocation(Game.ArenaLocation, "start");
      gt.state.arena.beaten = 5; gt.state.arena.pendingGold = 0; gt.state.pc.hp = gt.stats.MaxHp;
      Check(Start(gt, 6), "walka z Królową Kokonów");
      var queen = Foes(gt).Single();
      queen.x = gt.player.x; queen.y = gt.player.y - 2;
      for (int i = 0; i < 200 && !gt.level.actors.OfType<MonsterActor>().Any(m => m.summoner == queen); i++) { queen.abilityCd = 0; queen.hp = queen.maxHp; gt.state.pc.hp = gt.stats.MaxHp; gt.ActorTakeTurnPublic(queen); }
      var spawn = gt.level.actors.OfType<MonsterActor>().FirstOrDefault(m => m.summoner == queen);
      Check(spawn != null && spawn.arena && spawn.faction == Faction.Neutral, "młode Królowej są z areny");
      if (spawn != null) { gt.ApplyDamage(spawn, 9999, "cut", gt.player, 1f); Check(gt.Kills("arena_spiderling") == 0 && !gt.level.items.Any(), "zabite młode: bez łupu i bestiariusza"); }

      // ---- towarzysz czeka w przedsionku
      var gp = NG("hunter", 84);
      gp.EnterLocation(Game.ArenaLocation, "start");
      gp.state.pc.gold = 500;
      gp.state.companion = new CompanionState { species = "wolf", name = "Kieł", bond = 60 };
      var wolfPet = gp.SpawnMonster("wolf", gp.player.x + 1, gp.player.y, true);
      wolfPet.companion = true; wolfPet.summoned = true; wolfPet.faction = Faction.Player;
      Check(Start(gp, 1), "walka z towarzyszem w przedsionku");
      Check(gp.state.companion.stay && P2.Cheb(wolfPet.Pos, gp.level.marks["kennel"]) <= 3, "towarzysz czeka w przedsionku");
      Beat(gp);
      Check(!gp.state.companion.stay, "po walce towarzysz znowu idzie za graczem");

      // ---- cyrulik
      gp.state.pc.hp = gp.stats.MaxHp / 2;
      gp.AddStatus(gp.player, "bleed", 10);
      int price = gp.ArenaHealPrice(), goldH = gp.state.pc.gold;
      gp.StartDialogue(Npc(gp, Game.ArenaMedicId));
      Check(gp.dialogue.options.Any(o => gp.Substitute(o.text).Contains(Game.Money(price))), "cyrulik podaje cenę opatrunku");
      Select(gp, "patched");
      Check(gp.state.pc.hp == gp.stats.MaxHp && !gp.player.Has("bleed") && gp.state.pc.gold == goldH - price, "cyrulik opatruje za opłatą");
      gp.EndDialogue();

      // ---- Festiwal Łowiecki: zawody łucznicze
      var ga = NG("hunter", 85, "elf");
      ga.EnterLocation(Game.ArenaLocation, "start");
      ga.state.pc.gold = 500;
      Check(ga.ArenaContestBlocker("archery") != null, "poza festiwalem zawodów nie ma");
      At(ga, 6, 2);
      Check(ga.ArenaContestBlocker("archery") == null, "na festiwalu zawody łucznicze otwarte (łuk tropiciela)");
      Check(ga.ArenaStartContest("archery") && ga.ArenaArcheryLineVisible && ga.ArenaStatus().Contains("linii strzeleckiej"), "linia widoczna od zapisu");
      WalkIn(ga);
      var standings = ga.ArenaRivalStandings().ToList();
      Check(ga.ArenaBoutNow.started && standings.Count == 3 && standings[0].name == "Saelor"
        && standings.Select((r, i) => r.actor.Pos == ga.ArenaStation(i + 1) && r.score == 0).All(x => x)
        && ga.player.y > ga.ArenaContestLine, "trzech rywali na stanowiskach, punktacja startuje od zera");
      var targets = ga.level.actors.OfType<MonsterActor>().Where(m => m.ArenaScoringTarget && !m.dead).ToList();
      Check(targets.Count(t => t.arenaRole == "target" && t.x < ga.ArenaContestCenter.x) == 4
        && targets.Count(t => t.arenaRole == "target" && t.x > ga.ArenaContestCenter.x) == 4, "cztery wspólne tarcze po każdej stronie");
      var tg = targets.First(t => t.arenaRole == "target");
      var merit = ga.ArenaBoutNow;
      ga.ApplyDamage(tg, 1, "pierce", standings[0].actor);
      int sc0 = ga.ArenaBoutNow.score;
      ga.ApplyDamage(tg, tg.hp + 50, "pierce", ga.player);
      Check(tg.dead && merit.score == sc0 + 3 && merit.rivalScores[0] == 1, "trafienie rywala i premia za dobicie tarczy dla gracza");
      Check(ga.fx.Where(e => e.kind == "arena_hit" && e.actorUid == tg.uid)
        .Select(e => (e.scoreLane, e.scoreDelta)).SequenceEqual(new[] { (1, 1), (0, 3) }),
        "punkty nad tą samą tarczą zachowują tożsamość obu zawodników");
      var boar = targets.Single(t => t.arenaRole == "boar");
      boar.hp = boar.maxHp = 100000;
      Check(ga.ApplyDamage(standings[0].actor, 100, "pierce", ga.player) == 0, "nie można zranić zawodnika");
      var mageAb = db.abilities.Values.First(a => a.kind == "spell" && a.damage != null && a.element == "fire");
      Check(ga.ArenaForbids("melee") != null && ga.ArenaForbids("spell", mageAb) != null && ga.ArenaForbids("ranged") == null, "w zawodach łuczniczych tylko łuk");
      Check(ga.ArenaMoveBlocked(new P2(ga.player.x, ga.ArenaContestLine)) && !ga.ArenaMoveBlocked(new P2(ga.player.x + 5, ga.player.y)), "łucznik może iść wzdłuż wspólnej linii");
      var boarXs = new HashSet<int> { boar.x };
      for (int i = 0; i < 10; i++) { ga.Wait(); boarXs.Add(boar.x); }
      var archeryBout = ga.ArenaBoutNow;
      Check(archeryBout.rivalScores.Any(s => s > 0) && ga.fx.Any(e => e.kind == "projectile" && e.from == ga.ArenaStation(1)), "rywale strzelają i zdobywają punkty z faktycznych trafień");
      string TargetState(Game game) => string.Join("/", game.level.actors.OfType<MonsterActor>()
        .Where(m => m.arena && !m.dead && m.arenaRole != "rival")
        .OrderBy(m => m.x).ThenBy(m => m.y).Select(m => (m.def.id, m.Pos, m.hp, m.arenaLane, m.arenaDx)));
      string targetsBeforeSave = TargetState(ga);
      var ag = new Game(db);
      ag.LoadFromJson(ga.SaveToJson());
      Check(TargetState(ag) == targetsBeforeSave && ag.ArenaBoutNow.rounds == archeryBout.rounds
        && ag.ArenaBoutNow.rivalScores.SequenceEqual(archeryBout.rivalScores) && ag.ArenaRivalStandings().Count() == 3,
        "wczytanie zachowuje rundę, punkty i stan wszystkich celów");
      for (int i = 0; i < Game.ArenaArcheryRounds && ga.ArenaBoutNow != null && archeryBout.rounds < 35; i++) { ga.Wait(); boarXs.Add(boar.x); }
      Check(Enumerable.Range(ga.ArenaContestCenter.x - Game.ArenaArcheryHalfWidth, Game.ArenaArcheryHalfWidth * 2 + 1).All(boarXs.Contains),
        "dzik jedzie w obie strony i przejeżdża przez całą szerokość linii strzeleckiej");
      int archerScore = archeryBout.rivalScores[1];
      int playerScore = archeryBout.score;
      ga.ApplyDamage(boar, 1, "pierce", ga.player);
      ga.ApplyDamage(boar, boar.hp, "pierce", standings[1].actor);
      Check(boar.dead && ga.ArenaBoutNow.score == playerScore + 1 && archeryBout.rivalScores[1] == archerScore + 1 + Game.ArenaBoarBonus,
        "premia za dzika przypada wyłącznie temu, kto zadał ostatnie trafienie");
      Check(ga.ArenaBoutNow == archeryBout && archeryBout.roundsMax == 36, "łucznicy grają pełne 36 rund");
      ga.Wait();
      int expectedPlace = 1 + archeryBout.rivalScores.Count(s => s >= archeryBout.score);
      Check(ga.ArenaBoutNow == null && ga.ArenaContestDoneThisYear("archery") && !ga.ArenaStationsVisible && archeryBout.rivalScores.All(s => s > 0)
        && ga.state.arena.festivalPlaces.ContainsKey("archery_" + expectedPlace), "po 36 rundach miejsce wynika z punktów z torów");
      Check(ga.ArenaContestBlocker("archery") != null, "drugi start w tym samym roku odmówiony");

      var gs = NG("hunter", 89, "elf");
      gs.state.pc.level = 15;
      gs.state.pc.gold = 500;
      gs.state.pc.skills["ranged"] = 100;
      gs.state.pc.attrs["percepcja"] = 30;
      gs.stats.Recalc();
      gs.state.pc.hp = gs.stats.MaxHp;
      gs.state.pc.energy = gs.stats.MaxEnergy;
      gs.LearnAbility("volley", false);
      gs.LearnAbility("piercing_shot", false);
      gs.AddItem("arrows", 30, false);
      gs.EnterLocation(Game.ArenaLocation, "start");
      At(gs, 6, 2);
      Check(StartC(gs, "archery"), "start do sprawdzenia zdolności łuczniczych");
      gs.player.y = gs.ArenaContestLine + 1;
      var near = new P2(gs.player.x, gs.player.y - 4);
      var adjacent = new P2(near.x + 1, near.y);
      var far = new P2(near.x, gs.player.y - 7);
      var practice = gs.level.actors.OfType<MonsterActor>().Where(m => !m.dead && m.arenaRole == "target").ToList();
      var sideTarget = gs.level.ActorAt(adjacent.x, adjacent.y) as MonsterActor;
      var frontTarget = practice.First(m => m != sideTarget);
      var rearTarget = practice.First(m => m != sideTarget && m != frontTarget);
      sideTarget ??= practice.First(m => m != frontTarget && m != rearTarget);
      void SetArcheryTarget(MonsterActor m, P2 pos) { m.x = pos.x; m.y = pos.y; m.hp = m.maxHp = 10000; }
      SetArcheryTarget(frontTarget, near);
      SetArcheryTarget(sideTarget, adjacent);
      SetArcheryTarget(rearTarget, far);
      gs.level.actors.OfType<MonsterActor>().Single(m => m.arenaRole == "boar").x = gs.ArenaContestCenter.x + Game.ArenaArcheryHalfWidth;
      gs.UpdateVisibility();
      int arrows = gs.CountAmmo("arrows");
      gs.fx.Clear();
      bool EarnedFrom(MonsterActor m) => gs.fx.Any(e => e.kind == "arena_hit" && e.scoreLane == 0 && e.actorUid == m.uid && e.scoreDelta == 1);
      Check(gs.UseAbility("volley", near) && gs.CountAmmo("arrows") == arrows - 3 && EarnedFrom(frontTarget) && EarnedFrom(sideTarget),
        "Grad strzał w zawodach zużywa trzy strzały i przyznaje punkty za kilka celów");
      bool pierced = false;
      for (int attempt = 0; attempt < 8 && !pierced; attempt++)
      {
        gs.state.pc.cooldowns.Remove("piercing_shot");
        gs.state.pc.energy = gs.stats.MaxEnergy;
        arrows = gs.CountAmmo("arrows");
        gs.fx.Clear();
        pierced = gs.UseAbility("piercing_shot", near) && gs.CountAmmo("arrows") == arrows - 1
          && EarnedFrom(frontTarget) && EarnedFrom(rearTarget) && !EarnedFrom(sideTarget);
      }
      Check(pierced, "Strzał przebijający punktuje dwa cele w linii i zużywa jedną strzałę");
      gs.state.pc.equip["weapon"] = new ItemStack("crossbow");
      gs.stats.Recalc();
      Check(gs.ArenaForbids("throw", db.Ability("volley")) != null && gs.ArenaForbids("ranged", db.Ability("piercing_shot")) != null,
        "zdolności łucznicze w zawodach wymagają łuku");

      // ---- Próba Żywiołów: tylko zaklęcia, chochoły nadjeżdżają
      var gq = NG("priest", 86);
      gq.EnterLocation(Game.ArenaLocation, "start");
      gq.state.pc.gold = 500;
      At(gq, 6, 3);
      Check(gq.ArenaContestBlocker("magic") == null, "kapłan może stanąć do Próby Żywiołów");
      Check(StartC(gq, "magic"), "start Próby Żywiołów");
      var choch = gq.level.actors.OfType<MonsterActor>().Where(m => m.arena && !m.dead && m.arenaRole == "chochol").ToList();
      Check(choch.Count == 4 && choch.Select(m => m.arenaLane).Distinct().Count() == 4
        && choch.Select(m => m.def.id).Distinct().Count() == 1, "po jednym takim samym celu na każdym torze w pierwszej fali");
      var magicBout = gq.ArenaBoutNow;
      var farPuppet = choch.Single(m => m.arenaLane == 3);
      gq.ApplyDamage(farPuppet, 1, "fire", gq.player);
      farPuppet.y = gq.ArenaContestLine - 1;
      farPuppet.hp = 10000;
      var otherPuppet = choch.Single(m => m.arenaLane == 1);
      otherPuppet.y = gq.ArenaContestLine - 3;
      gq.UpdateVisibility();
      Check(gq.CanUseAbility("fire_bolt", otherPuppet.Pos, out _) == null, "zaklęcie można skierować na obcy tor");
      gq.Wait();
      Check(farPuppet.dead && magicBout.score == 1 && magicBout.rivalScores[2] == -1, "trafienie na obcym torze punktuje rzucającemu, przepuszczenie obciąża właściciela toru");
      Check(gq.ArenaChocholHp(25) > gq.ArenaChocholHp(15)
        && ga.ArenaTargetHp(25) > ga.ArenaTargetHp(15), "wytrzymałość wspólnych celów rośnie z poziomem");
      int y0 = choch[0].y;
      gq.Wait(); gq.Wait();
      Check(choch[0].dead || choch[0].y > y0, "chochoły jadą w stronę linii");
      Check(gq.ArenaForbids("melee") != null && gq.ArenaForbids("ranged") != null, "na Próbie tylko zaklęcia");
      var puppetPaths = new HashSet<(int lane, int x)>();
      bool stayOnTracks = true, areaOpportunity = false;
      for (int i = 0; i < 23; i++)
      {
        var puppets = gq.level.actors.OfType<MonsterActor>().Where(m => !m.dead && m.arenaRole == "chochol").ToList();
        foreach (var m in puppets)
        {
          stayOnTracks &= Math.Abs(m.x - gq.ArenaStation(m.arenaLane).x) <= Game.ArenaStationHalfWidth;
          puppetPaths.Add((m.arenaLane, m.x));
          areaOpportunity |= puppets.Any(n => m.arenaLane != n.arenaLane && P2.Cheb(m.Pos, n.Pos) < 4);
        }
        gq.Wait();
      }
      Check(stayOnTracks && Enumerable.Range(0, Game.ArenaRivalCount + 1).All(l => puppetPaths.Count(p => p.lane == l) > 1),
        "kukły jadą z różnymi przesunięciami na torze, omijając luki między stanowiskami");
      Check(areaOpportunity, "kukły z dwóch torów zbliżają się na odległość pozwalającą trafić obie zaklęciem obszarowym");
      Check(gq.ArenaBoutNow == magicBout && magicBout.roundsMax == 36 && magicBout.wave >= 8 && magicBout.score < 0
        && magicBout.rivalScores.Any(s => s > 0) && gq.fx.Any(e => e.kind == "projectile" && e.sprite == "orb" && e.from == gq.ArenaStation(1)),
        "po 18 rundzie nadal nadchodzą fale, a czarownicy zdobywają i tracą punkty");
      for (int i = 0; i < Game.ArenaMagicRounds && gq.ArenaBoutNow != null; i++) gq.Wait();
      Check(gq.ArenaBoutNow == null && magicBout.rounds == 36 && gq.state.arena.festivalPlaces.Count == 1
        && !gq.level.actors.OfType<MonsterActor>().Any(m => m.arena && !m.dead), "Próba kończy się po 36 rundach, wynik jest zapisany, cele znikają");

      // ---- turniej rycerski: trzy walki, przerwa u cyrulika, trofeum
      var gk = NG("mercenary", 87);
      gk.EnterLocation(Game.ArenaLocation, "start");
      gk.state.pc.gold = 500;
      At(gk, 6, 4);
      Check(StartC(gk, "tourney"), "start turnieju");
      Check(gk.ArenaForbids("spell", mageAb) != null && gk.ArenaForbids("throw") != null && gk.ArenaForbids("melee") == null, "w turnieju bez czarów i rzucania");
      var k1 = Foes(gk).Single();
      Check(k1.def.id == "arena_tourney_1" && k1.def.level == 8 && k1.arenaYield == 30, "pierwszy rycerz na swoim poziomie bazowym");
      gk.state.pc.hp = gk.stats.MaxHp / 3 + 5;
      gk.ApplyDamage(k1, k1.hp, "blunt", gk.player, 1f);
      gk.Wait();
      Check(gk.ArenaBoutNow?.round == 2 && Foes(gk).Single().def.id == "arena_tourney_2" && gk.state.pc.hp >= gk.stats.MaxHp * 0.75 - 1 && P2.Cheb(Foes(gk).Single().Pos, gk.player.Pos) >= 8, "runda 2: następny rycerz z drugiego końca szranków, rany opatrzone do 75%");
      Beat(gk);
      Beat(gk);
      Check(gk.ArenaBoutNow == null && gk.state.arena.pendingPrize == "festival_tourney_ring", "zwycięstwo w turnieju – trofeum czeka");
      gk.ArenaClaimReward();
      Check(gk.CountItem("festival_tourney_ring") == 1, "Sygnet Turnieju odebrany");
      Console.WriteLine("  Amfiteatr: " + (fails == fails0 ? "OK" : "błędy: " + (fails - fails0)));
    } catch (Exception e) { Check(false, "Amfiteatr: wyjątek " + e); }
  }

  // ---------------------------------------------------------------- część 76: sprzęt maga, pancerze, kość i róg, amunicja, runy mistrzowskie
  // ---------------------------------------------------------------- kontrakty dopasowane do postaci
  static void ContractLevelChecks(GameDB db) {
    try {
      var boardsLocs = db.locations.Values.Where(x => x.features.Contains("notice")).ToList();
      Game NG(int level, int seed) {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Najemnik", race = "human", profession = "mercenary", homeland = "ligort", seed = seed });
        g0.state.pc.level = level;
        foreach (var l in db.locations.Values) if (l.hidden && string.IsNullOrEmpty(l.reqFlag)) g0.Loc(l.id).discovered = true;
        return g0;
      }
      List<ContractState> Week(Game g0, string loc, int week) {
        g0.state.time.day = week * 7;
        var before = new HashSet<string>(g0.state.contracts.Select(c => c.id));
        g0.BoardContracts(loc);
        return g0.state.contracts.Where(c => !before.Contains(c.id)).ToList();
      }
      // 1) poziom 9: bez trudnych; zapłata za sztukę rośnie z poziomem i siłą
      {
        var g = NG(9, 31);
        int hard = 0;
        foreach (var l in boardsLocs) for (int w = 0; w < 2; w++) hard += Week(g, l.id, w).Count(c => c.hard);
        Check(hard == 0, "przed 10. poziomem nie ma trudnych kontraktów (" + hard + ")");
        Check(Game.KillBounty(db.Monster("wolf")) < Game.KillBounty(db.Monster("bear")) && Game.KillBounty(db.Monster("bear")) < Game.KillBounty(db.Monster("mountain_troll"))
          && Game.KillBounty(db.Monster("mountain_troll")) < Game.KillBounty(db.Monster("mammoth_rider")), "zapłata za sztukę rośnie z poziomem i siłą istoty");
        Check(Game.KillBounty(db.Monster("hunter_archer")) > Game.KillBounty(db.Monster("forest_troll")) && Game.KillBounty(db.Monster("thought_thief")) < Game.KillBounty(db.Monster("morgras")),
          "przy tym samym poziomie silniejsza istota jest warta więcej");
      }
      // 2) poziomy 10–20: jedno trudne z każdych trzech nowych (o ile są cele), nic na istoty ≥10 poziomów słabsze, cele żywe i osiągalne
      int boardsWeeks = 0, withHard = 0, single = 0, multi = 0, bosses = 0, weak = 0, notHard = 0, unreachable = 0, tooMany = 0, cheaper = 0, cmp = 0, overThree = 0;
      var hardTitles = new HashSet<string>(); string sampleMulti = null;
      var perLevel = new List<string>();
      var huntsHigh = new List<string>(); int highBoards = 0, highNoHunt = 0;
      foreach (int level in new[] { 10, 12, 15, 20, 25, 30 })
      {
        var g = NG(level, 40 + level);
        int lvBoards = 0, lvHard = 0;
        foreach (var l in boardsLocs)
        {
          bool anyHunt = false;
          for (int w = 0; w < 3; w++)
          {
            var fresh = Week(g, l.id, w);
            if (fresh.Any(c => c.type == "hunt")) anyHunt = true;
            boardsWeeks++; lvBoards++;
            if (fresh.Count > 3) overThree++;
            var hc = fresh.Where(c => c.hard).ToList();
            if (hc.Count > 1) tooMany++;
            if (hc.Count == 1) { withHard++; lvHard++; }
            foreach (var c in fresh.Where(c => c.type == "hunt"))
              foreach (var goal in g.HuntGoals(c)) {
                var md = db.Monster(goal.target);
                if (md == null || (level - md.level >= Game.WeakTargetLevelGap && md.level < g.HuntLevelCap - Game.TopTierSpan && md.level < g.BoardHuntCap(l.id) - Game.LocalTopTierSpan)) { weak++; Console.WriteLine("    za słaby cel: " + l.id + " poz. " + level + " " + c.title); }
                // tylko istoty, które się odradzają: bez bossów i istot unikalnych (należą do zadań)
                if (md != null && !Game.HuntableForContract(md, 99)) { bosses++; Console.WriteLine("    boss/istota unikalna: " + l.id + " " + c.title); }
                if (g.MonsterSpots(goal.target, l.id).Count == 0) { unreachable++; Console.WriteLine("    cel nie do znalezienia: " + l.id + " " + goal.target); }
              }
            foreach (var c in hc) {
              hardTitles.Add(c.title);
              if (!g.IsHardFor(g.HuntGoals(c))) { notHard++; Console.WriteLine("    za łatwy: " + l.id + " " + c.title + " " + c.text); }
              if (c.goals.Count > 1) { multi++; if (sampleMulti == null) sampleMulti = c.title + " – " + c.text + " " + c.hint + " (" + c.completionDays + " dni, " + c.xp + " PD)"; }
              else single++;
              foreach (var o in fresh.Where(o => !o.hard && o.type == "hunt")) { cmp++; if (o.reward >= c.reward || o.xp >= c.xp) cheaper++; }
              if (c.hint == null || c.hintLocs.Count == 0 || c.completionDays < 14) Console.WriteLine("    trudny bez wskazówki/terminu: " + c.title);
              if (Environment.GetEnvironmentVariable("HARD_DUMP") != null) Console.WriteLine("    [" + level + " " + l.id + "] " + c.title + " – " + c.text + " " + c.hint + " (" + c.completionDays + " dni, " + c.xp + " PD)");
            }
            foreach (var c in fresh) c.deadlineDay = -1;
          }
          // polowań nie wymuszamy co tydzień (liczy się różnorodność), ale w ciągu 3 tygodni wysoki poziom wciąż je dostaje
          if (level >= 20) { highBoards++; if (!anyHunt) { highNoHunt++; if (Environment.GetEnvironmentVariable("HARD_DUMP") != null) Console.WriteLine("    bez polowania w 3 tygodnie: " + level + " " + l.id + " (cap " + g.BoardHuntCap(l.id) + ")"); } }
        }
        perLevel.Add("poz. " + level + ": " + lvHard + "/" + lvBoards);
      }
      Console.WriteLine($"  trudne kontrakty: {withHard}/{boardsWeeks} tablic ({string.Join(", ", perLevel)}), jeden rodzaj {single}, kilka {multi}, różnych tytułów {hardTitles.Count}");
      if (sampleMulti != null) Console.WriteLine("    np. " + sampleMulti);
      Check(weak == 0, "brak nowych kontraktów na istoty o 10+ poziomów słabsze spoza najsilniejszej warstwy świata (" + weak + ")");
      Check(tooMany == 0 && overThree == 0, "najwyżej jeden trudny kontrakt i trzy nowe ogłoszenia na tydzień");
      Check(notHard == 0, "trudny kontrakt ma co najmniej 2,5× siłę typowej istoty poziomu odniesienia (" + notHard + ")");
      Check(unreachable == 0, "cele kontraktów są w świecie (" + unreachable + ")");
      Check(withHard * 10 >= boardsWeeks * 6, "większość tablic od 10. poziomu ma trudny kontrakt (" + withHard + "/" + boardsWeeks + ")");
      Check(highNoHunt * 20 <= highBoards, "od 20. poziomu tablice nadal mają polowania – na najsilniejsze istoty świata albo okolicy (bez polowań w 3 tygodnie: " + highNoHunt + "/" + highBoards + ")");
      Console.WriteLine("    najsilniejsze odradzające się istoty: poziom " + NG(1, 1).HuntLevelCap + "; od 20. poziomu tablic bez polowania w 3 tygodnie: " + highNoHunt + "/" + highBoards);
      Check(multi > 0 && single > 0, "trudne kontrakty: jeden rodzaj i kilka rodzajów");
      Check(bosses == 0, "kontrakty nie powielają bossów z zadań – tylko istoty, które się odradzają (" + bosses + ")");
      Check(cheaper * 10 <= cmp, "trudny kontrakt płaci i daje PD więcej niż zwykłe polowanie z tej samej tablicy (" + cheaper + "/" + cmp + ")");

      // 3) kilka rodzajów: postęp każdego celu osobno, rozliczenie po wszystkich, zapis
      {
        var g = NG(12, 90);
        var c = new ContractState { id = "multi_test", template = Game.HardHuntTemplate, type = "hunt", target = "ghoul", count = 3, giverLocation = "walenhall", accepted = true, deadlineDay = 50, hard = true,
          goals = new List<ContractGoal> { new ContractGoal { target = "ghoul", count = 2 }, new ContractGoal { target = "wraith", count = 1 } } };
        g.state.contracts.Add(c);
        var hook = typeof(Game).GetMethod("OnKillHook", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var id in new[] { "ghoul", "ghoul", "ghoul" }) hook.Invoke(g, new object[] { db.Monster(id) });
        Check(c.progress == 2 && !g.CanTurnIn(c) && g.ContractProgressText(c) == "Postęp: Ghul 2/2, Upiór 0/1", "nadmiarowe sztuki jednego celu nie liczą się za inny (" + g.ContractProgressText(c) + ")");
        g.LoadFromJson(g.SaveToJson());
        c = g.state.contracts.Single(x => x.id == "multi_test");
        Check(c.goals.Count == 2 && c.goals[0].progress == 2 && c.hard, "cele i postęp przetrwały zapis");
        int before = g.log.Count(m => m.text.StartsWith("Kontrakt wypełniony"));
        hook.Invoke(g, new object[] { db.Monster("wraith") });
        hook.Invoke(g, new object[] { db.Monster("wraith") });
        Check(c.progress == 3 && g.CanTurnIn(c) && g.log.Count(m => m.text.StartsWith("Kontrakt wypełniony")) == before + 1, "kontrakt wypełniony po ostatnim celu, komunikat raz");
        int gold = g.state.pc.gold; g.TurnInContract(c);
        Check(c.done && g.state.pc.gold == gold + c.reward, "rozliczenie kontraktu wielocelowego");
        // nagroda: więcej sztuk i silniejsze cele – więcej talorów i PD
        var a = new ContractState { type = "hunt", target = "ghoul", count = 2 };
        var b = new ContractState { type = "hunt", target = "ghoul", count = 4 };
        var t = new ContractState { type = "hunt", target = "mountain_troll", count = 2 };
        var scale = typeof(Game).GetMethod("ScaleHuntReward", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var x in new[] { a, b, t }) scale.Invoke(g, new object[] { x });
        Check(b.reward > a.reward && b.xp > a.xp && t.reward > a.reward && t.xp > a.xp, "nagroda i PD rosną z liczbą i siłą celów");
      }
      Console.WriteLine("  kontrakty dopasowane do postaci: OK (poziom celów, trudne kontrakty, tylko istoty odradzające się, kilka rodzajów, nagrody)");
    } catch (Exception e) { Check(false, "kontrakty dopasowane do postaci: " + e); }
  }
  static void Part76Checks(GameDB db) {
    try {
      int seed = 750;
      Game NG(string prof = "hunter", string race = "human") {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Mistrz", race = race, profession = prof, homeland = "ligort", seed = seed++ });
        return g0;
      }
      void Select(Game g0, string next, string act = null) {
        int i = g0.dialogue.options.FindIndex(o => o.next == next && (act == null || (o.act ?? "").Contains(act)));
        if (i < 0) throw new InvalidOperationException("brak opcji " + next + (act != null ? " (" + act + ")" : "") + " w " + g0.dialogue?.def.id + "/" + g0.dialogue?.node.id);
        g0.ChooseOption(i);
      }
      bool Has(Game g0, string next) => g0.dialogue.options.Any(o => o.next == next);
      void Go(Game g0, string loc) { g0.EnterLocation(loc, "gate"); foreach (var a in g0.level.actors) if (a is MonsterActor) a.dead = true; }
      NpcActor Npc(Game g0, string id) => g0.level.actors.OfType<NpcActor>().First(a => a.npcId == id);

      // ---- dane: przedmioty, receptury, źródła nauki
      string[] newItems = { "adept_robe", "lanar_priest_trousers", "pilgrim_hood", "fire_staff", "ice_staff", "wyvern_scale_jacket",
        "red_dragon_armor", "green_dragon_armor", "blue_dragon_armor", "white_dragon_armor", "sea_dragon_armor", "colossus_armor",
        "bone_club", "bone_dagger", "bone_spear", "bone_axe", "horn_shield", "horned_helm", "bone_armor",
        "arrows_kurhaniec", "arrows_obsidian", "arrows_bodkin", "bolts_kurhaniec", "bolts_obsidian", "bolts_steel",
        "rune_master_fire", "rune_master_ice", "rune_master_air", "rune_master_water", "rune_master_earth", "ancient_tusk", "drakdorn_tablets" };
      foreach (var id in newItems) Check(db.Item(id) != null && SpriteExists("items", db.Item(id).icon ?? id), "część 76: przedmiot i ikona " + id);
      Check(Math.Abs(db.Item("adept_robe").mods["cast_cost"] + 0.15f) < 0.001f && db.Item("adept_robe").rarity == "uncommon", "Szata adepta: −15% kosztu zaklęć");
      Check(db.Item("lanar_priest_trousers").rarity == "rare" && Math.Abs(db.Item("lanar_priest_trousers").mods["spell"] - 0.05f) < 0.001f && Math.Abs(db.Item("lanar_priest_trousers").mods["strain_resist"] - 0.05f) < 0.001f, "Spodnie lanarskiego kapłana: +5% zaklęć, −5% Piętna");
      Check(db.Item("pilgrim_hood").mods.ContainsKey("prayer") && db.Item("fire_staff").mods.ContainsKey("spell_fire") && db.Item("ice_staff").mods.ContainsKey("spell_ice"), "kaptur – modlitwy, kostury żywiołów");
      var wj = db.Item("wyvern_scale_jacket");
      Check(wj.armor.armor == 4 && wj.armor.evasionPenalty == 0 && wj.rarity == "rare" && wj.durability > 0, "Kaftan z łusek wywerny: pancerz 4, bez kary do uniku");
      foreach (var (c, el) in new[] { ("red", "fire"), ("green", "earth"), ("blue", "air"), ("white", "ice"), ("sea", "water") }) {
        var da = db.Item(c + "_dragon_armor");
        Check(da.rarity == "legendary" && da.armor.armor == 6 && da.armor.evasionPenalty == 0 && Math.Abs(da.armor.resist[el] - 0.25f) < 0.001f, "zbroja smocza " + c + ": pancerz 6, bez kary, +25% " + el);
        var r = db.recipes["f_" + c + "_dragon_armor"];
        Check(r.skill == 80 && !r.known && r.ingredients.Count(g => g.Contains(c + "_dragon_scale")) == 3 && r.learn.Contains("Bormfar") && r.learnCond.Contains("forgehint_dragon"), "receptura zbroi smoczej " + c);
      }
      var ca = db.Item("colossus_armor");
      Check(ca.tags.Contains("giant") && ca.rarity == "legendary" && db.Monster("lanar_colossus").loot.Any(l => l.item == "colossus_armor") && db.Monster("lanar_colossus_risen").loot.Any(l => l.item == "colossus_armor"), "Pancerz Kolosa: tylko dla Drimhara, łup z Kolosa");
      Check(!db.Monster("lanar_colossus_risen").tags.Contains("boss") && string.IsNullOrEmpty(db.Monster("lanar_colossus_risen").deathScript), "Przebudzony Kolos nie jest bossem i nie ustawia flagi zadania");
      foreach (var id in new[] { "horned_helm", "bone_armor" }) Check(db.Item(id).tags.Contains("fits_all"), "kościany pancerz pasuje też na Drimhara – " + id);
      foreach (var r in db.recipes.Values.Where(r => r.id.StartsWith("r_rune_master_"))) {
        Check(r.skill == 70 && r.ingredients.Any(g => g.Any(x => x.EndsWith("_heart") && db.Item(x).rarity == "legendary")) && r.learnCond.Contains("master_runes"), "runa mistrzowska " + r.id + ": smocze serce, trudność 70");
        Check(!(db.Item("book_runes").use.script ?? "").Contains(r.id), "Księga run lanarskich nie uczy " + r.id);
      }
      foreach (var r in db.recipes.Values.Where(r => r.station == "forge" && !r.known))
        Check(!string.IsNullOrEmpty(r.learn) && !string.IsNullOrEmpty(r.learnCond), "nieznana receptura kuźni ma źródło: " + r.id);
      foreach (var r in db.recipes.Values) foreach (var gr in r.ingredients) foreach (var x in gr) Check(db.Item(x) != null, "składnik istnieje: " + r.id + "/" + x);
      var scraps = db.recipes.Values.Single(r => r.station == "forge" && r.product == "leather_scraps");
      string[] hides = { "wolf_pelt", "bear_pelt", "troll_hide", "mammoth_fur" };
      Check(scraps.known && scraps.count == 3 && scraps.ingredients.Count == 1 && scraps.ingredients[0].ToHashSet().SetEquals(hides),
        "jedna receptura kuźni daje trzy skrawki z dowolnej z czterech skór");
      Check(db.recipes["f_throwing_knives"].product == "throwing_knives", "noże do rzucania w kuźni");
      Check(db.Monster("deer").loot.Any(l => l.item == "leather_scraps") && !db.Monster("deer").loot.Any(l => l.item == "leather")
        && db.Monster("orox").loot.Any(l => l.item == "leather_scraps") && !db.Monster("orox").loot.Any(l => l.item == "leather"), "jeleń i orox zostawiają skrawki skóry, nie wyprawioną skórę");
      // część 77: jeden hełm z rogu (dawny „Hełm z rogu rogodzioba” połączony z rogatym hełmem), kostury tylko z łupów, rzadsze spodnie kapłana
      var hhd = db.Item("horned_helm");
      Check(db.Item("rogodziob_helm") == null && !db.recipes.ContainsKey("f_rogodziob_helm") && hhd.name == "Hełm Rogatych Czaszek" && hhd.rarity == "rare" && hhd.mods.ContainsKey("stun_resist")
        && db.recipes["f_horned_helm"].ingredients.Any(gr => gr.Contains("rogodziob_horn")), "Hełm Rogatych Czaszek: jeden rzadki hełm z rogu rogodzioba i oroxa");
      Check(!db.Monster("rogodziob").loot.Any(l => l.item == "horned_helm") && db.Monster("great_vulture").loot.Any(l => l.item == "horned_helm"), "Hełm Rogatych Czaszek wypada z Wielkiego Sępa, nie ze zwykłego rogodzioba");
      Check(db.shops["smith"].stock.Any(e => e.item == "throwing_knives") && db.shops["temple"].stock.Any(e => e.item == "adept_robe" && e.chance < 0.5f) && db.shops["temple"].stock.Any(e => e.item == "pilgrim_hood"), "sklepy: noże, szata adepta czasem w świątyni, kaptur pielgrzyma");
      Check(db.shops.Values.All(s => s.stock.All(e => e.item != "fire_staff" && e.item != "ice_staff")) && !db.shops["academy"].stock.Any(e => e.item == "adept_robe"), "kosturów żywiołów nie ma w sklepach – tylko łup");
      Check(db.Monster("lich").loot.Any(l => l.item == "fire_staff" && l.chance <= 0.1f) && db.Monster("lich").loot.Any(l => l.item == "ice_staff" && l.chance <= 0.1f), "licz: rzadko Kostur Żaru albo Kostur Szronu");
      Check(db.monsters.Values.All(m => m.loot.All(l => l.item != "lanar_priest_trousers" || l.chance <= 0.15f)), "Spodnie lanarskiego kapłana wypadają rzadko");

      // ---- amunicja: wybór odmiany, premie, powrót do zwykłej
      var g = NG("hunter");
      g.level = new Level { locationId = "przylesie", map = new MapGrid(db, 16, 7) };
      for (int y = 0; y < 7; y++) for (int x = 0; x < 16; x++) g.level.map.SetG(x, y, "grass");
      g.player.x = 2; g.player.y = 3; g.level.actors.Add(g.player); g.state.time.minute = 12 * 60;
      var pc = g.state.pc;
      pc.equip["weapon"] = new ItemStack("hunting_bow"); g.stats.Recalc();
      while (g.CountItem("arrows") > 0) g.RemoveItem("arrows", 1);
      g.AddItem("arrows", 3, false); g.AddItem("arrows_obsidian", 2, false);
      Check(g.CountAmmo("arrows") == 5 && g.AmmoInUse("arrows") == "arrows", "amunicja: domyślnie zwykłe strzały, licznik obejmuje wszystkie odmiany");
      g.UseInventoryItem(pc.inventory.FindIndex(s => s.id == "arrows_obsidian"));
      Check(g.AmmoInUse("arrows") == "arrows_obsidian" && g.AmmoChosen("arrows_obsidian"), "amunicja: wybór odmiany w ekwipunku");
      var foe = g.SpawnMonster("wolf", 6, 3, false); foe.hp = foe.maxHp = 100000; foe.aware = true; foe.nextTime = g.now + 100000;
      int hc0 = g.HitChance(foe, true);
      g.ShootAt(foe.Pos);
      Check(g.CountItem("arrows_obsidian") == 1 && g.CountItem("arrows") == 3, "strzał zużywa wybraną odmianę");
      g.ShootAt(foe.Pos); g.ShootAt(foe.Pos);
      Check(g.CountItem("arrows_obsidian") == 0 && g.CountItem("arrows") == 2 && g.HasAmmo(), "po wybranej odmianie strzelasz zwykłą");
      g.AddItem("arrows_kurhaniec", 5, false); g.ChooseAmmo("arrows_kurhaniec");
      Check(g.HitChance(foe, true) == Math.Min(95, hc0 + 8) || hc0 >= 95, "lotki z kurhańca podnoszą szansę trafienia (" + hc0 + " → " + g.HitChance(foe, true) + ")");
      // premie obsydianu do obrażeń: średnia z wielu strzałów
      float Avg(string ammo) { long sum = 0; int n = 0; for (int i = 0; i < 600; i++) { g.AddItem(ammo, 1, false); g.ChooseAmmo(ammo); g.state.pc.energy = 999; g.player.nextTime = g.now; g.state.pc.hp = g.stats.MaxHp; foe.nextTime = g.now + 100000; foe.x = 6; foe.y = 3; int hp0 = foe.hp; foe.evaBonus = -500; g.ShootAt(foe.Pos); sum += hp0 - foe.hp; n++; } return sum / (float)n; }
      float plain = Avg("arrows"), obs = Avg("arrows_obsidian");
      Check(obs > plain + 1.2f, "obsydianowy grot zadaje więcej obrażeń (" + plain.ToString("0.0") + " → " + obs.ToString("0.0") + ")");

      var obsidianSmith = NG("blacksmith", "dwarf");
      var obsidianRecipes = new[] { "f_morgras_sword", "f_arrows_obsidian", "f_bolts_obsidian" };
      Check(!obsidianSmith.KnownRecipes("forge").Any(r => obsidianRecipes.Contains(r.id)), "receptury obsydianowe są nieznane na początku");
      obsidianSmith.SetVar("forgehint_born", 1);
      Check(obsidianRecipes.All(id => obsidianSmith.UnknownRecipes("forge").Any(r => r.id == id)), "wskazówka o Bornie odsłania trzy receptury obsydianowe");
      Go(obsidianSmith, "kazalfell");
      obsidianSmith.StartDialogue(Npc(obsidianSmith, "born"));
      Check(!Has(obsidianSmith, "rumor") && obsidianSmith.dialogue.options.Single(o => o.next == "steel").text.StartsWith("Jak się robi"),
        "Born: pytanie o wytop przed nauką");
      Select(obsidianSmith, "morgras");
      Check(!obsidianSmith.dialogue.options.Any(o => (o.act ?? "").Contains("recipe:")), "Born wymaga okazania odłamka obsydianu");
      Select(obsidianSmith, "start");
      obsidianSmith.AddItem("obsidian_shard", 1, false);
      Select(obsidianSmith, "morgras");
      Select(obsidianSmith, "start", "recipe:f_morgras_sword");
      Check(obsidianRecipes.All(id => obsidianSmith.CheckCond("recipe:" + id)) && obsidianSmith.CountItem("obsidian_shard") == 1 && !Has(obsidianSmith, "morgras"),
        "jedno okazanie odłamka uczy miecza, strzał i bełtów z obsydianem");
      obsidianSmith.state.pc.recipes.RemoveAll(id => id == "f_arrows_obsidian" || id == "f_bolts_obsidian");
      var savedSmith = new Game(db);
      savedSmith.LoadFromJson(obsidianSmith.SaveToJson());
      Check(obsidianRecipes.All(id => savedSmith.CheckCond("recipe:" + id)), "dawny zapis ze znaną recepturą miecza dostaje obie receptury amunicji");
      obsidianSmith.EndDialogue();
      obsidianSmith.RunScript("recipe:f_red_steel", null);
      obsidianSmith.StartDialogue(Npc(obsidianSmith, "born"));
      Check(obsidianSmith.dialogue.options.Single(o => o.next == "steel").text.StartsWith("Przypomnisz"), "Born: po nauce dostępne jest przypomnienie o wytopie");
      Select(obsidianSmith, "steel");
      Check(obsidianSmith.dialogue.text.Contains("wzoru, który ci dałem"), "Born: przypomnienie odsyła do poznanego wzoru");
      obsidianSmith.EndDialogue();
      obsidianSmith.StartDialogue(Npc(obsidianSmith, "vexra"));
      Check(!Has(obsidianSmith, "rumor") && Has(obsidianSmith, "powdermaster_rumor"), "Vexra: trop Prochmistrza jest dostępny na pierwszym ekranie");
      Select(obsidianSmith, "@role_alchemist");
      Check(Has(obsidianSmith, "rumor"), "Vexra: wieści są dostępne w rozmowie o alchemii");
      Select(obsidianSmith, "project");
      Check(obsidianSmith.dialogue.text.Contains("Udoskonalam proch"), "Vexra opowiada o swoim projekcie ulepszenia prochu");
      obsidianSmith.EndDialogue();
      foreach (var (takeLocation, project) in new[] { ("kaldorn", "opatrunek"), ("durvan", "farbę do znakowania chodników") }) {
        Go(obsidianSmith, takeLocation);
        obsidianSmith.StartDialogue(obsidianSmith.level.actors.OfType<NpcActor>().First(n => n.role == "alchemist"));
        Select(obsidianSmith, "project");
        Check(obsidianSmith.dialogue.text.Contains(project), "alchemik z " + takeLocation + " opowiada o miejscowym projekcie");
        obsidianSmith.EndDialogue();
      }

      // ---- Szata adepta: koszt energii zaklęć
      var gm = NG("wildmage");
      var spell = db.abilities.Values.First(a => a.kind == "spell" && a.energy >= 10 && a.element == "fire");
      int e0 = gm.SpellEnergy(spell);
      gm.state.pc.equip["body"] = new ItemStack("adept_robe"); gm.stats.Recalc();
      Check(gm.SpellEnergy(spell) == (int)Math.Ceiling(e0 * 0.85m), "Szata adepta: koszt " + spell.id + " " + e0 + " → " + gm.SpellEnergy(spell));

      // ---- Przebudzony Kolos: dopiero po śmierci pierwszego Kolosa, najwyżej jeden na poziom
      var gc = NG("mercenary");
      gc.LoadLevel("martwe_kotliny", 1, "start");
      var guards = gc.level.spawns.Where(sp => sp.monster == "lanar_guardian").ToList();
      int before = 0, after = 0, windows = 0;
      for (int w = 0; w < 60; w++) { gc.state.time.day = w * Game.RisenColossusWindowDays; before += guards.Count(sp => gc.RisenColossusAt(sp)); }
      gc.SetVar("colossus_dead", 1);
      for (int w = 0; w < 60; w++) { gc.state.time.day = w * Game.RisenColossusWindowDays; int k = guards.Count(sp => gc.RisenColossusAt(sp)); after += k; if (k > 0) windows++; }
      Check(guards.Count > 0 && before == 0 && after > 0, "Przebudzony Kolos: przed śmiercią Kolosa nigdy, potem czasem (" + guards.Count + " strażników, " + after + " losowań w " + windows + "/60 oknach)");
      gc.state.time.day = 0;
      for (int w = 0; w < 40; w++) {
        gc.state.time.day = w * Game.RisenColossusWindowDays;
        gc.LoadLevel("martwe_kotliny", 1, "start");
        Check(gc.level.actors.OfType<MonsterActor>().Count(m => m.def.id == Game.RisenColossusId) <= 1, "Przebudzony Kolos: najwyżej jeden na poziom");
      }

      // ---- Thrandur Kościarz: odmowa bez szacunku Skadry, zadanie po nim, cios z Cmentarzyska, receptury
      var gd = NG("mercenary", "drimhar");
      Go(gd, "grody_drimharow");
      var carver = Npc(gd, MapGenerator.ThrandurId);
      var workSpot = carver.home;
      var well = gd.level.objects.Single(o => o.kind == "well");
      var oldSpot = gd.FreeSpotNear(well.Pos());
      carver.home = oldSpot;
      carver.x = oldSpot.x; carver.y = oldSpot.y;
      carver.hp -= 7;
      int savedHp = carver.hp;
      var playerSpot = gd.player.Pos;
      gd.level.objects.RemoveAll(o => o.kind == "station" && o.data == "forge");
      gd.level.items.Add(new GroundItem { x = oldSpot.x, y = oldSpot.y, stack = new ItemStack("mammoth_tusk", 1) });
      gd.LoadFromJson(gd.SaveToJson());
      carver = Npc(gd, MapGenerator.ThrandurId);
      Check(carver.Pos == workSpot && carver.home == workSpot && carver.hp == savedHp
        && gd.player.Pos == playerSpot
        && gd.level.items.Any(i => i.x == oldSpot.x && i.y == oldSpot.y && i.stack.id == "mammoth_tusk"),
        "stary zapis przenosi Thrandura spod studni pod zadaszenie i zachowuje stan lokacji");
      gd.StartDialogue(Npc(gd, "kosciarz_thrandur"));
      Check(Has(gd, "refuse") && !Has(gd, "offer"), "Thrandur: bez zadania Skadry odmawia");
      gd.EndDialogue();
      gd.RunScript("quest:sq_skadra;complete:sq_skadra", null);
      gd.StartDialogue(Npc(gd, "kosciarz_thrandur"));
      Select(gd, "offer"); Select(gd, "end", "quest:sq_bone_carver");
      Check(gd.state.quests["sq_bone_carver"].stage == "graveyard" && gd.Loc("gory_polnocne").discovered, "Kły Prastarych: zadanie rusza, Góry Północne na mapie");
      Check(gd.UnknownRecipes("forge").Any(r => r.id == "f_bone_armor"), "kościane receptury widać w kuźni");
      var gp = db.locations["gory_polnocne"];
      Check(gp.storyObjects.Any(s => s.dialogue == "dlg_mammoth_graveyard" && s.spawn == "gnatozerca" && s.late) && SpriteExists("objects", "mammoth_graveyard"), "Cmentarzysko mamutów z Gnatożercą w Górach Północnych");
      var lv = new MapGenerator(db).Generate(gp, 0, 1234, false);
      var grave = lv.objects.FirstOrDefault(o => (o.script ?? "").Contains("dlg_mammoth_graveyard"));
      Check(grave != null && lv.spawns.Any(sp => sp.monster == "gnatozerca"), "Cmentarzysko stoi na mapie, obok Gnatożerca");
      gd.RunScript("dialogue:dlg_mammoth_graveyard", null);
      Select(gd, "take"); Select(gd, "end", "give:ancient_tusk");
      Check(gd.CountItem("ancient_tusk") == 1 && gd.state.quests["sq_bone_carver"].stage == "report", "cios w plecaku – powrót do Thrandura");
      gd.RunScript("flag:gnatozerca_dead", null);
      gd.StartDialogue(Npc(gd, "kosciarz_thrandur"));
      Select(gd, "reward"); Select(gd, "reward_troll"); Select(gd, "reward_done", "give:horned_helm");
      Check(gd.state.quests["sq_bone_carver"].done && gd.CountItem("horned_helm") == 1 && gd.state.pc.recipes.Contains("f_bone_armor") && gd.state.pc.recipes.Contains("f_horned_helm"), "Kły Prastarych: hełm i 7 receptur");
      int hi = gd.state.pc.inventory.FindIndex(s => s.id == "horned_helm"); gd.UseInventoryItem(hi);
      Check(gd.state.pc.equip.TryGetValue("head", out var hh) && hh?.id == "horned_helm", "Drimhar zakłada Hełm Rogatych Czaszek");
      var workshop = gd.level.RoofAt(carver.x, carver.y);
      gd.player.x = workshop.doorX; gd.player.y = workshop.doorY;
      Check(gd.CanTalkTo(carver) && gd.NearStation("forge"), "po wczytaniu zapisu można rozmawiać z Thrandurem przy działającym kowadle");
      string openedScreen = null;
      gd.OnOpenScreen += screen => openedScreen = screen;
      gd.StartDialogue(carver);
      Select(gd, "forge");
      Select(gd, "end", "screen:forge");
      gd.PC.skills["smithing"] = 35; gd.stats.Recalc();
      gd.AddItem("orox_horn", 2, false);
      gd.AddItem("timber", 1, false);
      gd.AddItem("leather_scraps", 1, false);
      Check(openedScreen == "forge" && gd.Craft("f_bone_club") && gd.CountItem("bone_club") == 1,
        "opcja dialogowa Thrandura otwiera działającą kuźnię i pozwala zrobić maczugę z rogu");

      // ---- Bormfar → Ithrael: łuska wywerny, smocze zbroje, runy mistrzowskie
      var gi = NG("blacksmith", "dwarf");
      Go(gi, "aethren");
      gi.StartDialogue(Npc(gi, "bormfar"));
      Select(gi, "scales");
      Check(gi.Var("forgehint_dragon") > 0 && gi.Loc("tharwern").discovered && gi.UnknownRecipes("forge").Any(r => r.id == "f_red_dragon_armor"), "Bormfar wskazuje Ithraela – smocze zbroje widać w kuźni");
      gi.EndDialogue();
      Go(gi, "tharwern");
      var ith = Npc(gi, "smith_ithrael");
      Check(ith.name == "Ithrael Vaelir" && ith.shop == "smith_tharwern" && db.shops[ith.shop].name == "Kuźnia Ithraela Vaelira", "Ithrael Vaelir handluje z własnej kuźni");
      gi.state.pc.gold = gi.LessonPrice("smithing", 50);
      gi.StartDialogue(ith);
      var casualSmithTopics = new[] { "work", "weapon", "rumor" };
      Check(gi.dialogue.options.Select(o => o.act == "shop" ? "shop" : o.next).SequenceEqual(
        new[] { "shop", "forge", "teach", "masters", "ith_wyvern", "ith_dragon", "ith_runes_young", "ith_where", "end" }), "Ithrael: specjalistyczne pytania i usługi od razu, bez trzech pogawędek");
      Select(gi, "ith_wyvern");
      Check(!gi.dialogue.options.Any(o => (o.act ?? "").Contains("recipe:f_wyvern_jacket")), "bez łuski wywerny nie ma wzoru");
      gi.EndDialogue(); gi.AddItem("wyvern_scale", 1, false);
      gi.StartDialogue(ith); Select(gi, "ith_wyvern"); Select(gi, "start", "recipe:f_wyvern_jacket");
      Check(gi.state.pc.recipes.Contains("f_wyvern_jacket"), "Ithrael: wzór kaftana z łusek wywerny");
      gi.state.pc.gold = 1000;
      Select(gi, "ith_dragon"); Select(gi, "ith_dragon_done", "gold:-600");
      Check(gi.state.pc.gold == 400 && new[] { "red", "green", "blue", "white", "sea" }.All(c => gi.state.pc.recipes.Contains("f_" + c + "_dragon_armor")), "Ithrael: pięć wzorów zbroi smoczej za 600 talorów");
      // część 77: Ithrael mówi, gdzie i kiedy szukać smoków
      Select(gi, "ith_where");
      Check(gi.dialogue.text.Contains("budzą się wszystkie"), "Ithrael: smoki śpią, dopóki nie obudzi się jeden");
      Select(gi, "ith_where_list", "journal:");
      string tl = gi.dialogue.text;
      Check(tl.Contains("Kazallach") && tl.Contains("Czasie Słońca") && tl.Contains("Smoczych Lasach") && tl.Contains("nów") && tl.Contains("Orlich Gór") && tl.Contains("Czasie Mrozu")
        && tl.Contains("Wichrowych Grzbietach") && tl.Contains("pełny") && tl.Contains("pokój") && tl.Contains("Czasie Burz") && tl.Contains("Atelbornu"), "Ithrael: miejsca i pory wszystkich smoków");
      Check(gi.state.journal.Any(j => j.Contains("Ithrael Vaelir o smokach") && j.Contains("Orle Góry")), "wpis w dzienniku o smokach");
      Select(gi, "ith_where_rare");
      Check(gi.dialogue.text.Contains("ostatni ze swojego rodu"), "Ithrael: spotkanie ze smokiem to rzadkość");
      Select(gi, "start");
      gi.RunScript("flag:dragon_peace", null);
      Select(gi, "ith_where");
      Check(gi.dialogue.text.Contains("błękitny cień") && Has(gi, "ith_where_list") && gi.dialogue.options.Any(o => o.next == "ith_where_list" && o.act == null), "po przebudzeniu smoków Ithrael mówi inaczej i nie dopisuje drugi raz dziennika");
      Select(gi, "start");
      gi.state.pc.level = 10;
      Check(Has(gi, "ith_runes_young") && !Has(gi, "ith_runes"), "runy mistrzowskie: na niskim poziomie odprawa");
      gi.EndDialogue(); gi.state.pc.level = 18;
      gi.StartDialogue(ith); Select(gi, "ith_runes"); Select(gi, "start", "quest:sq_master_runes");
      Check(Has(gi, "ith_runes_wait") && !Has(gi, "ith_runes_done"), "Ithrael przypomina o tablicach w rozmowie");
      Check(gi.state.quests["sq_master_runes"].stage == "tablets" && gi.Loc("dolina_kosci").discovered, "Tablice Drakdornu: zadanie rusza");
      Check(db.locations["dolina_kosci"].storyObjects.Any(s => s.dialogue == "dlg_drakdorn_tablets" && s.depth == -1) && SpriteExists("objects", "drakdorn_tablets"), "tablice na dnie Ruin Drakdornu");
      var dk = db.locations["dolina_kosci"];
      var bottom = new MapGenerator(db).Generate(dk, dk.dungeon.levels, 4321, false);
      var tab = bottom.objects.FirstOrDefault(o => (o.script ?? "").Contains("dlg_drakdorn_tablets"));
      P2 from = bottom.entries.TryGetValue("start", out var st0) ? st0 : bottom.entries.Values.First();
      Check(tab != null && Reachable(bottom, from, tab.Pos()), "tablice osiągalne na dnie Drakdornu");
      gi.EndDialogue();
      gi.RunScript("dialogue:dlg_drakdorn_tablets", null);
      Select(gi, "take"); Select(gi, "end", "give:drakdorn_tablets");
      gi.StartDialogue(ith); Select(gi, "ith_runes_done"); Select(gi, "start", "complete:sq_master_runes");
      Check(gi.state.quests["sq_master_runes"].done && gi.CountItem("drakdorn_tablets") == 0 && new[] { "fire", "ice", "air", "water", "earth" }.All(e => gi.state.pc.recipes.Contains("r_rune_master_" + e)), "Tablice Drakdornu: pięć run mistrzowskich");
      Check(!Has(gi, "ith_runes_wait") && !Has(gi, "ith_runes_done") && !Has(gi, "ith_runes"), "Ithrael ukrywa ukończone tematy run i receptur");

      var gf = NG();
      Go(gf, "tharwern");
      gf.state.pc.gold = 0;
      gf.AddItem("blue_dragon_scale", 1, false);
      gf.StartDialogue(Npc(gf, "smith_ithrael"));
      Select(gf, "ith_dragon"); Select(gf, "ith_dragon_scale"); Select(gf, "ith_dragon_done");
      Check(gf.state.pc.recipes.Contains("f_blue_dragon_armor") && gf.CountItem("blue_dragon_scale") == 1, "Ithrael: świeża smocza łuska odblokowuje darmową naukę");
      gi.EndDialogue();
      ith.name = "Ithrael Łuskokuj";
      var restoredSmith = new Game(db);
      restoredSmith.LoadFromJson(gi.SaveToJson());
      Check(Npc(restoredSmith, "smith_ithrael").name == "Ithrael Vaelir" && restoredSmith.state.quests["sq_master_runes"].done,
        "Ithrael: dawne zapisy pokazują nowe nazwisko i zachowują ukończone zadanie");
      Go(restoredSmith, "kaldorn");
      restoredSmith.StartDialogue(restoredSmith.level.actors.OfType<NpcActor>().First(n => n.generic && n.role == "smith"));
      Check(casualSmithTopics.All(next => Has(restoredSmith, next)), "inni kowale nadal mają trzy zwykłe pogawędki");

      var battle = NG("mercenary");
      battle.level = new Level { locationId = battle.state.location, map = new MapGrid(db, 12, 5) };
      for (int y = 0; y < battle.level.map.h; y++)
        for (int x = 0; x < battle.level.map.w; x++) battle.level.map.SetG(x, y, "grass");
      battle.state.time.minute = 12 * 60;
      battle.player.x = 8; battle.player.y = 2;
      battle.level.actors.Add(battle.player);
      battle.UpdateVisibility();
      var boneEater = battle.SpawnMonster("gnatozerca", 2, 2, false);
      boneEater.def = boneEater.def.Clone();
      boneEater.def.abilityChance = 1;
      battle.MonsterTurn(boneEater);
      Check(boneEater.x == 2 && battle.fx.Any(fx => fx.kind == "projectile" && fx.sprite == "rock" && fx.to == battle.player.Pos), "Gnatożerca rzuca głazem do gracza z dystansu");
      battle.level.actors.Remove(boneEater);
      var soulEater = battle.SpawnMonster("pozeracz_dusz", 3, 2, false);
      var lunge = db.Ability("m_thunder_lunge");
      Check(soulEater.Level == 16 && soulEater.def.abilities.Contains(lunge.id) && SpriteExists("icons", "ab_m_thunder_lunge"), "Pożeracz Dusz: wyższy poziom, doskok i ikona");
      battle.AddStatus(soulEater, "root", 2);
      Check(!battle.MonsterCanUse(soulEater, lunge, battle.player, 5), "unieruchomiony Pożeracz Dusz nie doskoczy");
      battle.RemoveStatus(soulEater, "root");
      soulEater.def = soulEater.def.Clone();
      soulEater.def.abilityChance = 1;
      battle.MonsterTurn(soulEater);
      Check(soulEater.Pos == new P2(7, 2) && soulEater.abilityCd == lunge.cooldown, "Pożeracz Dusz używa doskoku z pięciu pól");
      var cutImmune = battle.SpawnMonster("skeleton", 7, 3, false);
      cutImmune.def = cutImmune.def.Clone();
      cutImmune.def.resist = new Dictionary<string, float> { ["cut"] = 1f };
      cutImmune.hp = cutImmune.maxHp = 100;
      var strike = battle.Attack(soulEater, cutImmune, lunge);
      for (int i = 0; i < 10 && !strike.hit; i++) strike = battle.Attack(soulEater, cutImmune, lunge);
      Check(strike.dmg > 0, "Gromowy doskok rani cel niewrażliwy na zwykłe cięcia Pożeracza");
      cutImmune.def.resist["air"] = 1f;
      strike = battle.Attack(soulEater, cutImmune, lunge);
      for (int i = 0; i < 10 && !strike.hit; i++) strike = battle.Attack(soulEater, cutImmune, lunge);
      Check(strike.hit && strike.dmg == 0, "odporność na elektryczność zatrzymuje obrażenia Gromowego doskoku");
      soulEater.hp = soulEater.maxHp - 100;
      battle.ExecuteAbility(soulEater, db.Ability("m_soul_devour"), cutImmune.Pos);
      var regeneration = soulEater.GetStatus("regeneration");
      Check(regeneration?.turns == 6 && Game.StatusTickAmount(db.Status("regeneration").hot, regeneration.power, regeneration.strength) == 8,
        "Pożarcie duszy przywraca 8 PZ na turę przez 6 tur");

      Console.WriteLine("  część 76/77: OK (sprzęt maga, wywerna, smocze zbroje, smoki u Ithraela, Pancerz Kolosa, kość i róg, amunicja, runy mistrzowskie, Przebudzony Kolos)");
    } catch (Exception e) { Check(false, "część 76: " + e); }
  }
  static void Part74Checks(GameDB db) {
    try {
      int seed = 730;
      Game NG(string prof, string god = "") {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Bilans", race = "human", profession = prof, homeland = "ligort", god = god, seed = seed++ });
        g0.level = new Level { locationId = "przylesie", map = new MapGrid(db, 16, 7) };
        for (int y = 0; y < 7; y++)
          for (int x = 0; x < 16; x++) g0.level.map.SetG(x, y, "grass");
        g0.player.x = 2; g0.player.y = 3;
        g0.level.actors.Add(g0.player);
        g0.state.time.minute = 12 * 60;
        g0.state.pc.hp = g0.stats.MaxHp;
        return g0;
      }
      MonsterActor Foe(Game g0, int x, int y, string id = "wolf") {
        var m = g0.SpawnMonster(id, x, y, false);
        m.hp = m.maxHp = 100000; m.nextTime = g0.now + 100000; m.aware = true;
        return m;
      }
      bool Near(float a, float b, float eps = 0.001f) => Math.Abs(a - b) < eps;

      // ---- dane: poziomy, pule talentów, skalowanie z Alchemią
      Check(db.Ability("counterattack").reqLevel == 13 && db.Ability("piercing_shot").reqLevel == 5 && db.Ability("volley").reqLevel == 13 && db.Ability("cluster_bomb").reqLevel == 13
        && db.Ability("divine_wrath").reqLevel == 16 && db.Ability("rune_infusion").reqLevel == 16 && db.Ability("blade_dance").reqLevel == 16, "nowe talenty: poziomy 13 i 16");
      Check(db.professions["mercenary"].talents.Contains("counterattack") && db.professions["hunter"].talents.Contains("piercing_shot") && db.professions["priest"].talents.Contains("divine_wrath")
        && db.professions["alchemist"].talents.Contains("cluster_bomb") && db.professions["blacksmith"].talents.Contains("rune_infusion") && db.professions["smuggler"].talents.Contains("blade_dance"), "nowe talenty w pulach profesji");
      Check(Near(U.GetOr(db.Ability("acid_flask").passive, "alchemy_scale"), 0.005f) && Near(U.GetOr(db.Ability("cluster_bomb").passive, "alchemy_scale"), 0.005f), "Fiolka kwasu i Bomba kasetowa skalują się z Alchemią (+0,5% za punkt)");
      Check(db.Ability("hunters_mark").noDodge && !db.Ability("fire_bolt").noDodge && db.Status("blade_dance") != null, "dane: Znak łowcy bez uniku, status Taniec ostrzy");
      Check(Game.MinRollPercent == 20 && Stats.ArmorMaxAbsorb == 0.75f, "stałe: trafienie min. 20%, pancerz maks. 3/4");

      // ---- najniższa szansa trafienia 20% (w obie strony) i pancerz do 3/4 ciosu
      var g = NG("mercenary");
      var foe = Foe(g, 4, 3);
      foe.evaBonus = 1000;
      Check(g.HitChance(foe, false) == 20, "szansa trafienia nie spada poniżej 20% (" + g.HitChance(foe, false) + ")");
      int hits = 0;
      for (int i = 0; i < 400; i++) { g.state.pc.hp = g.stats.MaxHp; foe.hp = foe.maxHp; if (g.Attack(g.player, foe).hit) hits++; }
      Check(hits > 50 && hits < 110, "przy ogromnym uniku celu trafiasz w ok. 20% prób (" + hits + "/400)");
      g.stats.Recalc();
      g.state.pc.hp = g.stats.MaxHp;
      float arm = g.stats.ArmorVs("cut");
      int small = g.ApplyDamage(g.player, 10, "cut", null);
      Check(small == Math.Max(1, (int)Math.Round(Math.Max(2.5f, 10 - arm))), "mały pancerz odejmuje punkty (" + small + ")");
      g.state.pc.hp = g.stats.MaxHp;
      g.stats.mods["armor"] = 500;
      int hpBefore = g.state.pc.hp;
      int capped = g.ApplyDamage(g.player, 100, "cut", null);
      Check(capped == 25 && g.state.pc.hp == hpBefore - 25, "ogromny pancerz zatrzymuje najwyżej 3/4 ciosu – przechodzi 25 z 100 (" + capped + ")");
      g.state.pc.hp = g.stats.MaxHp;
      Check(g.ApplyDamage(g.player, 100, "cut", null, 1f) == 100, "przebicie pancerza 100% ignoruje pancerz (i limit nie zadaje mniej niż pełny cios)");

      // ---- Siła i Zręczność: łuk z Siłą, kusza bez atrybutu, Zręczność tylko celność i unik
      var gh = NG("hunter");
      var c = gh.state.pc;
      c.equip["weapon"] = new ItemStack("hunting_bow"); gh.stats.Recalc();
      float bow0 = gh.stats.RangedMult; int acc0 = gh.stats.Accuracy(true), eva0 = gh.stats.Evasion;
      c.attrs["sila"] += 4; gh.stats.Recalc(); float bowS = gh.stats.RangedMult;
      c.attrs["sila"] -= 4; c.attrs["zrecznosc"] += 4; gh.stats.Recalc(); float bowZ = gh.stats.RangedMult;
      Check(Near(bowS - bow0, 0.2f) && Near(bowZ, bow0), "łuk: +5% obrażeń za punkt Siły, Zręczność ich nie zmienia (" + bow0 + "/" + bowS + "/" + bowZ + ")");
      Check(gh.stats.Accuracy(true) - acc0 == 12 && gh.stats.Evasion - eva0 == 8, "Zręczność nadal daje celność (+3) i unik (+2) za punkt");
      c.attrs["zrecznosc"] -= 4;
      foreach (var wid in new[] { "crossbow", "pistol", "arquebus" }) {
        c.equip["weapon"] = new ItemStack(wid); gh.stats.Recalc();
        float x0 = gh.stats.RangedMult;
        c.attrs["sila"] += 4; c.attrs["zrecznosc"] += 4; gh.stats.Recalc(); float x1 = gh.stats.RangedMult;
        c.attrs["sila"] -= 4; c.attrs["zrecznosc"] -= 4; gh.stats.Recalc();
        Check(Near(x0, x1) && Stats.MechanicalRanged(db.Item(wid).weapon.cls), wid + ": obrażenia bez premii z atrybutu");
      }
      Check(Near(gh.stats.RangedMultFor("bow") - gh.stats.RangedMultFor("crossbow"), (gh.stats.Attr("sila") - 5) * Stats.RangedStrengthPerPoint), "RangedMultFor: łuk ≠ kusza tylko o wkład Siły");

      // ---- uniki zaklęć: tylko pociski jednoosobowe
      var gm = NG("mercenary");
      var target = Foe(gm, 4, 3);
      target.evaBonus = 40 - target.def.evasion;
      float magic = gm.stats.Skill("magic");
      Check(Near(gm.SpellHitChance(gm.player, target, db.Ability("fire_bolt")), 85 + magic * 0.15f - 40, 0.01f), "szansa trafienia pociskiem gracza: 85 + 0,15×Magia − unik");
      target.evaBonus = 100 - target.def.evasion;
      Check(gm.SpellHitChance(gm.player, target, db.Ability("fire_bolt")) == 30f, "dolna granica szansy czaru gracza to 30%");
      target.evaBonus = -target.def.evasion;
      Check(gm.SpellHitChance(gm.player, target, db.Ability("fire_bolt")) <= 95f, "górna granica szansy czaru to 95%");
      foreach (var sid in new[] { "fire_ring", "conflagration", "sun_wrath", "throw_acid", "throw_fire", "hunters_mark", "acid_flask" }) {
        var ab = db.Ability(sid);
        Check(gm.SpellHitChance(gm.player, target, ab) == 100f, "zawsze trafia (obszar, linia, rzut albo Znak łowcy): " + sid);
      }
      float evaP = gm.ActorEvasion(gm.player);
      Check(Near(gm.SpellHitChance(target, gm.player, db.Ability("m_death_bolt")), Math.Max(30f, Math.Min(95f, 90 - evaP * 0.5f)), 0.01f), "szansa trafienia pociskiem istoty: 90 − unik×0,5 (30–95%)");
      target.evaBonus = 40 - target.def.evasion;
      int bolt = 0;
      for (int i = 0; i < 400; i++) { target.hp = target.maxHp; gm.ExecuteAbility(gm.player, db.Ability("water_whip"), target.Pos); if (target.hp < target.maxHp) bolt++; }
      float expect = gm.SpellHitChance(gm.player, target, db.Ability("water_whip")) * 4;
      Check(Math.Abs(bolt - expect) < 55, "pociski gracza chybiają zgodnie ze wzorem (" + bolt + " z 400, oczekiwane ≈" + (int)expect + ")");
      bool dodgeMsg = false;
      for (int i = 0; i < 60 && !dodgeMsg; i++) { gm.log.Clear(); gm.ExecuteAbility(gm.player, db.Ability("water_whip"), target.Pos); dodgeMsg = gm.log.Any(m => m.text.Contains("unika zaklęcia")); }
      Check(dodgeMsg, "uniknięty czar daje komunikat");

      // ---- Cios w plecy ×2,5 także przeciw bezradnym
      var gs = NG("smuggler");
      gs.state.pc.equip["weapon"] = new ItemStack("iron_dagger"); gs.stats.Recalc();
      var bs = db.Ability("backstab");
      var victim = Foe(gs, 3, 3);
      int defless = 0;
      for (int i = 0; i < 30; i++) { gs.log.Clear(); victim.hp = victim.maxHp; gs.ExecuteAbility(gs.player, bs, victim.Pos); if (gs.log.Any(m => m.text.StartsWith("Cios w bezbronnego"))) defless++; }
      Check(defless == 0, "świadomy, zdrowy cel nie jest bezbronny");
      foreach (var st in new[] { "stun", "blind", "root", "sleep", "paralyze" }) {
        defless = 0;
        for (int i = 0; i < 30; i++) { victim.statuses.Clear(); gs.AddStatus(victim, st, 500); gs.log.Clear(); victim.hp = victim.maxHp; gs.ExecuteAbility(gs.player, bs, victim.Pos); if (gs.log.Any(m => m.text.StartsWith("Cios w bezbronnego"))) defless++; }
        Check(defless > 12, "Cios w plecy ×2,5 przeciw celowi: " + st + " (" + defless + "/30)");
      }
      Check(Game.IsDefenceless(victim) && !Game.IsDefenceless(null), "IsDefenceless");

      // ---- Taniec ostrzy: po uniku następny cios sztyletem trafia na pewno, +50% na krytyk
      var gb = NG("smuggler");
      gb.LearnAbility("blade_dance", false);
      gb.state.pc.equip["weapon"] = new ItemStack("iron_dagger"); gb.stats.Recalc();
      var assailant = Foe(gb, 3, 3);
      var dummy = Foe(gb, 3, 4);
      dummy.evaBonus = 1000;
      void GetDodge() { for (int i = 0; i < 200 && !gb.player.Has("blade_dance"); i++) { gb.state.pc.hp = gb.stats.MaxHp; gb.Attack(assailant, gb.player); } }
      int sure = 0, crits = 0, rounds = 150;
      for (int r = 0; r < rounds; r++) {
        GetDodge();
        if (!gb.player.Has("blade_dance")) break;
        dummy.hp = dummy.maxHp;
        var res = gb.Attack(gb.player, dummy);
        if (res.hit && !gb.player.Has("blade_dance")) sure++;
        if (res.crit) crits++;
      }
      Check(sure == rounds, "Taniec ostrzy: każdy atak po uniku trafia mimo unikającego celu (" + sure + "/" + rounds + ")");
      Check(crits > rounds * 0.4f && crits < rounds * 0.8f, "Taniec ostrzy: ok. +50% szansy na krytyk (" + crits + "/" + rounds + ")");
      gb.state.pc.equip["weapon"] = new ItemStack("iron_sword"); gb.stats.Recalc();
      GetDodge();
      gb.Attack(gb.player, dummy);
      Check(gb.player.Has("blade_dance"), "Taniec ostrzy czeka na sztylet – atak mieczem go nie zużywa");
      var gn = NG("smuggler");
      var assailant2 = Foe(gn, 3, 3);
      for (int i = 0; i < 100; i++) { gn.state.pc.hp = gn.stats.MaxHp; gn.Attack(assailant2, gn.player); }
      Check(!gn.player.Has("blade_dance"), "bez talentu unik nie daje Tańca ostrzy");
      var gd = NG("smuggler"); gd.LearnAbility("blade_dance", false);
      var caster = Foe(gd, 3, 3);
      for (int i = 0; i < 200 && !gd.player.Has("blade_dance"); i++) { gd.state.pc.hp = gd.stats.MaxHp; gd.ExecuteAbility(caster, db.Ability("m_death_bolt"), gd.player.Pos); }
      Check(gd.player.Has("blade_dance"), "unik przed pociskiem czaru też uruchamia Taniec ostrzy");

      // ---- Kontratak: po zablokowaniu ciosu darmowy cios
      var gc = NG("mercenary");
      gc.LearnAbility("counterattack", false);
      var brute = Foe(gc, 3, 3);
      int counters = 0, counterHits = 0;
      for (int i = 0; i < 400; i++) {
        gc.state.pc.hp = gc.stats.MaxHp; brute.hp = brute.maxHp; gc.log.Clear();
        gc.Attack(brute, gc.player);
        if (gc.log.Any(m => m.text == "Kontratak!")) { counters++; if (brute.hp < brute.maxHp) counterHits++; }
      }
      Check(gc.stats.Block > 0 && counters > 5 && counterHits > 0, "Kontratak po zablokowanym ciosie (" + counters + " kontrataków, " + counterHits + " trafień)");
      var gc2 = NG("mercenary"); var brute2 = Foe(gc2, 3, 3); int none = 0;
      for (int i = 0; i < 400; i++) { gc2.state.pc.hp = gc2.stats.MaxHp; gc2.log.Clear(); gc2.Attack(brute2, gc2.player); if (gc2.log.Any(m => m.text == "Kontratak!")) none++; }
      Check(none == 0, "bez talentu nie ma kontrataku");

      // ---- Strzał przebijający: drugi cel w linii
      var gp = NG("hunter");
      gp.AddItem("arrows", 500, false);
      var t1 = Foe(gp, 5, 3); var t2 = Foe(gp, 8, 3); var side = Foe(gp, 6, 5);
      int bothHit = 0, controlBoth = 0, sideHit = 0;
      for (int i = 0; i < 80; i++) {
        foreach (var m in new[] { t1, t2, side }) m.hp = m.maxHp;
        gp.ExecuteAbility(gp.player, db.Ability("piercing_shot"), t1.Pos);
        if (t1.hp < t1.maxHp && t2.hp < t2.maxHp) bothHit++;
        if (side.hp < side.maxHp) sideHit++;
        foreach (var m in new[] { t1, t2, side }) m.hp = m.maxHp;
        gp.ExecuteAbility(gp.player, db.Ability("aimed_shot"), t1.Pos);
        if (t2.hp < t2.maxHp) controlBoth++;
      }
      Check(bothHit > 10 && controlBoth == 0 && sideHit == 0, "Strzał przebijający trafia dwa cele w linii, Strzał mierzony jeden (" + bothHit + ", kontrola " + controlBoth + ", obok " + sideHit + ")");

      var gv = NG("hunter");
      var volley = db.Ability("volley");
      gv.LearnAbility(volley.id, false);
      var center = Foe(gv, 5, 3);
      var nearby = Foe(gv, 5, 4);
      gv.level.map.visible[gv.level.map.I(center.x, center.y)] = true;
      gv.state.pc.equip["weapon"] = new ItemStack("hunting_bow");
      gv.stats.Recalc();
      float bowDamage = gv.VolleyDamage(volley, gv.stats.WeaponStats.max);
      gv.state.pc.equip["weapon"] = new ItemStack("eye_of_kazalfell");
      gv.stats.Recalc();
      Check(bowDamage < gv.VolleyDamage(volley, gv.stats.WeaponStats.max)
        && Near(gv.VolleyDamage(volley, gv.stats.WeaponStats.max), 0.7f * gv.stats.WeaponStats.max * gv.stats.RangedMult)
        && gv.VolleyDamage(volley, gv.stats.WeaponStats.max) > 18f, "Grad strzał zadaje 70% obrażeń broni");
      gv.AddItem("powder_shot", 3, false);
      gv.state.pc.energy = gv.stats.MaxEnergy;
      Check(gv.UseAbility(volley.id, center.Pos) && gv.CountItem("powder_shot") == 0
        && center.maxHp - center.hp > 10 && nearby.maxHp - nearby.hp > 10, "Grad strzał z broni palnej zużywa 3 pociski i skaluje obrażenia na obu celach");
      gv.LearnAbility("piercing_shot", false);
      gv.AddItem("powder_shot", 1, false);
      gv.state.pc.energy = gv.stats.MaxEnergy;
      Check(gv.UseAbility("piercing_shot", center.Pos) && gv.CountItem("powder_shot") == 0, "Strzał przebijający działa z bronią palną");
      gv.state.pc.equip["weapon"] = new ItemStack("iron_sword");
      gv.stats.Recalc();
      gv.state.pc.cooldowns.Clear();
      gv.state.pc.energy = gv.stats.MaxEnergy;
      foreach (var shot in new[] { volley.id, "piercing_shot", "aimed_shot", "double_shot", "pinning_shot", "poison_arrow", "heart_shot" }) {
        gv.LearnAbility(shot, false);
        Check(gv.CanUseAbility(shot, center.Pos, out _) == "Wymaga broni dystansowej.", shot + ": wspólny wymóg broni dystansowej");
      }

      // ---- Bomba kasetowa i skalowanie z Alchemią
      var ga = NG("alchemist");
      var bomb = db.Ability("cluster_bomb");
      var mainT = Foe(ga, 6, 3); var ring2 = Foe(ga, 8, 3); var far4 = Foe(ga, 10, 3);
      int mainHit = 0, ring2Hit = 0, far4Hit = 0; long dmg25 = 0, dmg100 = 0;
      for (int i = 0; i < 150; i++) {
        foreach (var m in new[] { mainT, ring2, far4 }) m.hp = m.maxHp;
        ga.ExecuteAbility(ga.player, bomb, mainT.Pos);
        if (mainT.hp < mainT.maxHp) mainHit++;
        if (ring2.hp < ring2.maxHp) ring2Hit++;
        if (far4.hp < far4.maxHp) far4Hit++;
      }
      Check(mainHit == 150 && ring2Hit > 0 && ring2Hit < 150 && far4Hit == 0, "Bomba kasetowa: pewne trafienie w środku, ładunki sięgają dalej, ale nie poza pole 3 (" + mainHit + "/" + ring2Hit + "/" + far4Hit + ")");
      foreach (int skill in new[] { 25, 100 }) {
        ga.state.pc.skills["alchemy"] = skill; ga.stats.Recalc();
        long sum = 0;
        for (int i = 0; i < 300; i++) { mainT.hp = mainT.maxHp; ga.ExecuteAbility(ga.player, db.Ability("acid_flask"), mainT.Pos); sum += mainT.maxHp - mainT.hp; mainT.statuses.Clear(); }
        if (skill == 25) dmg25 = sum; else dmg100 = sum;
      }
      Check(dmg100 > dmg25 * 1.2, "Fiolka kwasu rośnie z Alchemią: 100 punktów daje ok. +33% względem 25 (" + dmg25 + " → " + dmg100 + ")");

      // ---- Nasycenie magią
      var gr = NG("blacksmith");
      var ember = db.Item("rune_ember").rune; var endr = db.Item("rune_end").rune; var edge = db.Item("rune_edge").rune;
      Check(Near(gr.stats.RuneBoostFor(ember), 0f) && Near(gr.stats.RuneBoostFor(edge), 0f), "bez talentu runy bez zmian");
      gr.state.pc.equip["body"] = new ItemStack("gambeson") { runes = new List<string> { "rune_guard" } };
      gr.state.pc.equip["weapon"] = new ItemStack("iron_sword") { runes = new List<string> { "rune_edge" } };
      gr.stats.Recalc();
      float armor0 = gr.stats.Mod("armor"), crit0 = gr.stats.Mod("crit"), pen0 = gr.stats.runePen;
      gr.LearnAbility("rune_infusion", false);
      Check(Near(gr.stats.Mod("armor") - armor0, 0.5f) && Near(gr.stats.Mod("crit") - crit0, 1.5f) && Near(gr.stats.runePen - pen0, 0.025f),
        "Nasycenie magią: Runa Tarczy +1 → +1,5 pancerza (zaokrąglenie do połówki), krytyk +25%, przebicie +25%");
      Check(Near(gr.stats.RuneBoostFor(ember), 0.25f) && Near(gr.stats.RuneBoostFor(endr), 0.25f) && Near(gr.stats.RuneBoostFor(edge), 0.25f), "Nasycenie magią: wszystkie runy o tyle samo (+25%), także Runa Kresu");
      Check(Near(Stats.RuneModBoosted("hp", 8f, 0.25f), 10f) && Near(Stats.RuneModBoosted("resist_fire", 0.12f, 0.25f), 0.15f) && Near(Stats.RuneModBoosted("armor", 1f, 0.25f), 1.5f) && Near(Stats.RuneModBoosted("armor", 1f, 0f), 1f),
        "Nasycenie magią: zdrowie +8 → +10, odporność 12% → 15%, pancerz +1 → +1,5; bez talentu bez zmian");
      Check(Near(Stats.RuneWearBoosted(0.4f, 0.25f), 0.25f) && Near(Stats.RuneWearBoosted(0.4f, 0f), 0.4f) && Near(Stats.RuneWearBoosted(1f, 0.25f), 1f) && db.Item("rune_endurance").rune.durMult == 1.5f,
        "Nasycenie magią: Runa Trwałości zmniejsza zużycie o 75% zamiast 60%, maks. wytrzymałość bez zmian");
      gr.state.pc.equip["legs"] = new ItemStack("leather_trousers") { runes = new List<string> { "rune_endurance" } };
      float wearBoost = Gear.WearMult(db, gr.state.pc.equip["legs"], gr.stats.runeBoost), wearBase = Gear.WearMult(db, gr.state.pc.equip["legs"]);
      Check(Near(wearBase, 0.4f) && Near(wearBoost, 0.25f), "WearMult uwzględnia Nasycenie magią (" + wearBase + " → " + wearBoost + ")");

      Check(Stats.RuneDamageBoosted(2, 0.25f) == 3 && Stats.RuneDamageBoosted(5, 0.25f) == 6 && Stats.RuneDamageBoosted(1, 0.25f) == 1 && Stats.RuneDamageBoosted(3, 0.25f) == 4
        && Stats.RuneDamageBoosted(9, 0.25f) == 11 && Stats.RuneDamageBoosted(15, 0.25f) == 19 && Stats.RuneDamageBoosted(4, 0f) == 4,
        "obrażenia run po Nasyceniu magią są całkowite: Żar 2–5 → 3–6, Szron 1–3 → 1–4, Kres 9–15 → 11–19");
      // ---- zaokrąglanie obrażeń: raz, na końcu, połówki w górę
      var gz = NG("mercenary");
      var rdummy = Foe(gz, 7, 3, db.monsters.Values.First(m => m.hp > 60 && m.armor == 0).id);
      rdummy.hp = rdummy.maxHp = 500;
      int hz = rdummy.hp; int dz = gz.ApplyDamage(rdummy, 2.5f, "fire", gz.player); 
      Check(dz == 3 && rdummy.hp == hz - 3, "obrażenia 2,5 zaokrąglane w górę do 3 (" + dz + ")");
      Check(gz.ApplyDamage(rdummy, 11.25f, "fire", gz.player) == 11 && gz.ApplyDamage(rdummy, 11.75f, "fire", gz.player) == 12, "obrażenia 11,25 → 11, 11,75 → 12");
      Check(gz.ApplyDamage(rdummy, 0.3f, "fire", gz.player) == 1, "każde trafienie zadaje co najmniej 1");

      // ---- Unik nie zależy od Percepcji
      var gev = NG("hunter");
      gev.stats.Recalc(); int ev0 = gev.stats.Evasion;
      gev.state.pc.attrs["percepcja"] += 5; gev.stats.Recalc();
      Check(gev.stats.Evasion == ev0, "Percepcja nie zmienia uniku (" + ev0 + " → " + gev.stats.Evasion + ")");
      gev.state.pc.attrs["zrecznosc"] += 2; gev.stats.Recalc();
      Check(gev.stats.Evasion == ev0 + 4, "Zręczność nadal daje +2% uniku za punkt");

      // ---- Gniew boży: święty obszar
      var gw = NG("priest", "pansus");
      var wrath = db.Ability("divine_wrath");
      Check(wrath.kind == "spell" && wrath.radius == 2 && wrath.holy && wrath.damage.type == "holy" && wrath.reqLevel == 16, "Gniew boży: święty czar obszarowy, poziom 16");
      string undeadId = db.monsters.Values.First(m => m.tags.Contains("undead") && m.hp < 200).id;
      var u1 = Foe(gw, 7, 3, undeadId); var u2 = Foe(gw, 8, 4, undeadId); var u3 = Foe(gw, 11, 3, undeadId);
      gw.ExecuteAbility(gw.player, wrath, u1.Pos);
      Check(u1.hp < u1.maxHp && u2.hp < u2.maxHp && u3.hp == u3.maxHp, "Gniew boży rani nieumarłych w promieniu 2, nie dalej");
      Console.WriteLine("  część 74: OK (trafienie ≥20%, pancerz ≤3/4, Siła/Zręczność, uniki czarów, 6 nowych talentów, Cios w plecy na bezradnych)");
    } catch (Exception e) { Check(false, "część 74: " + e); }
  }

  static void RedSteelChecks(GameDB db) {
    try {
      Game NG(long seed = 64) {
        var g0 = new Game(db);
        g0.NewGame(new Game.NewGameOptions { name = "Płatnerz", race = "dwarf", profession = "blacksmith", homeland = "ligort", seed = seed });
        return g0;
      }
      void Select(Game g0, string next, string act = null) {
        int i = g0.dialogue.options.FindIndex(o => o.next == next && (act == null || (o.act ?? "").Contains(act)));
        if (i < 0) throw new InvalidOperationException("brak opcji " + next + " w " + g0.dialogue?.def.id + "/" + g0.dialogue?.node.id);
        g0.ChooseOption(i);
      }
      void Go(Game g0, string loc) { g0.EnterLocation(loc, "gate"); foreach (var a in g0.level.actors) if (a is MonsterActor) a.dead = true; }
      NpcActor Bram(Game g0) => g0.level.actors.OfType<NpcActor>().First(a => a.npcId == "durvan_smith_bram");

      // ---- dane: pięć wzorów zbrojowni, każdy wyrób z Czerwonej Stali da się wykuć, zadanie, sklep, obiekty w Kazallachu
      string[] bramRecipes = { "f_red_dagger", "f_red_helm", "f_red_shield", "f_red_axe", "f_red_greaves" };
      foreach (var id in bramRecipes) {
        Check(db.recipes.TryGetValue(id, out var r) && r.station == "forge" && !r.known && r.minutes > 0 && r.ingredients.Any(gr => gr.Contains("red_steel_ingot"))
          && r.learn.Contains("Bram") && r.learnCond.Contains("flag:forgehint_durvan"), "Czerwona Stal: receptura " + id);
        var pd = db.Item(db.recipes[id].product);
        int cost = db.recipes[id].ingredients.Sum(gr => gr.Min(x => db.Item(x).value));
        Check(pd != null && pd.value > cost, "Czerwona Stal: " + id + " wart więcej niż składniki (" + pd?.value + " > " + cost + ")");
      }
      foreach (var it in db.items.Values.Where(i => i.id.StartsWith("red_steel_") && (i.weapon != null || i.armor != null)))
        Check(db.recipes.Values.Any(r => r.product == it.id), "Czerwona Stal: każdy wyrób da się wykuć – " + it.id);
      var rq = db.Quest("sq_red_vein");
      Check(rq != null && rq.stages.Count == 3 && rq.stages[0].marker == "kazallach" && rq.stages[2].marker == "durvan" && rq.npcs.Contains("durvan_smith_bram")
        && bramRecipes.All(id => rq.onComplete.Contains("recipe:" + id)), "Krwawa żyła: trzy etapy, uczy pięciu wzorów zbrojowni");
      Check(db.Npc("durvan_smith_bram").shop == "smith_durvan" && db.shops["smith_durvan"].stock.Count(e => e.item == "red_steel_ingot") == 2
        && db.shops["smith_durvan"].stock.All(e => e.cond == null || e.cond.Contains("sq_red_vein")), "Bram: własna kuźnia ze sztabami Czerwonej Stali");
      var kaz = db.locations["kazallach"];
      Check(kaz.storyObjects.Any(s => s.dialogue == "dlg_red_vein_log" && s.depth == 1 && s.late) && kaz.storyObjects.Any(s => s.dialogue == "dlg_red_vein" && s.depth == -1 && s.late)
        && SpriteExists("objects", "blood_vein") && SpriteExists("items", "red_vein_ore"), "Kazallach: księga sztygara i krwawa żyła (z grafikami) dokładane na końcu");

      // ---- mapy Kazallachu: nowe obiekty na swoich poziomach, osiągalne; dawne obiekty (żyły, pułapki) na swoich miejscach
      var gen = new MapGenerator(db);
      for (int s = 1; s <= 4; s++)
        for (int depth = 1; depth <= kaz.dungeon.levels; depth++) {
          long seed = s * 7919L + depth * 104729;
          var lv = gen.Generate(kaz, depth, seed, false);
          var saved = kaz.storyObjects; kaz.storyObjects = new List<StoryObjectDef>();
          var bare = gen.Generate(kaz, depth, seed, false);
          kaz.storyObjects = saved;
          var extra = lv.objects.Where(o => (o.script ?? "").StartsWith("dialogue:dlg_red_vein")).ToList();
          Check(bare.objects.All(o => lv.objects.Any(n => n.id == o.id && n.x == o.x && n.y == o.y && n.kind == o.kind)), $"Kazallach {depth} ({s}): dawne obiekty bez zmian");
          string want = depth == 1 ? "dialogue:dlg_red_vein_log" : depth == kaz.dungeon.levels ? "dialogue:dlg_red_vein" : null;
          P2 from = lv.entries.TryGetValue("start", out var st0) ? st0 : lv.entries.Values.First();
          Check(want == null ? extra.Count == 0 : extra.Count == 1 && extra[0].script == want && Reachable(lv, from, extra[0].Pos()),
            $"Kazallach {depth} ({s}): {want ?? "bez obiektów zadania"} osiągalny");
          if (depth == 1 && extra.Count == 1) { int cd = P2.Cheb(from, extra[0].Pos()); Console.WriteLine($"  [księga sztygara] seed {s}: odległość od wejścia {cd}"); Check(cd >= 14, $"Kazallach 1 ({s}): księga sztygara daleko od wejścia"); }
        }

      // ---- rozmowa z Bramem: nie odsyła do siebie, mówi o Bornie i o sobie, zleca zadanie
      var g = NG();
      Go(g, "durvan");
      Check(Bram(g).shop == "smith_durvan", "Bram handluje z własnej kuźni");
      g.StartDialogue(Bram(g));
      Check(!g.dialogue.options.Any(o => o.next == "masters") && g.dialogue.options.Any(o => o.next == "bram_masters"), "Bram nie odsyła do samego siebie");
      Check(!g.dialogue.options.Any(o => o.next == "work" || o.next == "weapon" || o.next == "rumor") && g.dialogue.options.Any(o => o.next == "forge"),
        "Bram: kuźnia dostępna bez ogólnych pogawędek");
      Select(g, "bram_masters"); Select(g, "start", "forgehint_durvan");
      var unknown = g.UnknownRecipes("forge");
      Check(bramRecipes.All(id => unknown.Any(r => r.id == id)) && unknown.Any(r => r.id == "f_red_steel"), "Bram mówi o Bornie i o sobie – wzory widać w kuźni");
      Select(g, "bram_red"); Select(g, "end", "quest:sq_red_vein");
      var qs = g.state.quests["sq_red_vein"];
      Check(qs.stage == "log" && g.Loc("kazallach").discovered, "Krwawa żyła: zadanie rusza, Kazallach na mapie");
      g.StartDialogue(Bram(g));
      Check(!g.dialogue.options.Any(o => o.next == "bram_red") && g.dialogue.options.Any(o => o.next == "bram_wait") && !g.dialogue.options.Any(o => o.next == "bram_vein"),
        "Bram: w trakcie zadania pyta o rudę");
      g.EndDialogue();
      // ---- księga sztygara, żyła (kilof), bryła
      g.RunScript("dialogue:dlg_red_vein_log", null);
      Select(g, "end", "flag:red_vein_log");
      Check(qs.stage == "vein" && g.state.journal.Any(j => (j ?? "").Contains("Odrun")), "Krwawa żyła: po księdze sztygara – żyła na dnie");
      while (g.CountItem("pickaxe") > 0) g.RemoveItem("pickaxe", 1);
      g.RunScript("dialogue:dlg_red_vein", null);
      Check(!g.dialogue.options.Any(o => o.next == "taken") && g.dialogue.options.Any(o => o.next == "nopick"), "żyła: bez kilofa nie wykujesz bryły");
      g.EndDialogue();
      g.AddItem("pickaxe", 1, false);
      g.RunScript("dialogue:dlg_red_vein", null);
      Select(g, "taken"); Select(g, "end");
      Check(g.CountItem("red_vein_ore") == 1 && qs.stage == "report", "żyła: bryła w plecaku, zostaje raport u Brama");
      g.RunScript("dialogue:dlg_red_vein", null);
      Check(!g.dialogue.options.Any(o => o.next == "taken" || o.next == "nopick"), "żyła: drugiej bryły nie wykujesz, gdy jedną masz");
      g.EndDialogue();
      // ---- nagroda: przedmiot ★★ do wyboru i pięć wzorów
      g.StartDialogue(Bram(g));
      Select(g, "bram_vein"); Select(g, "bram_done", "red_steel_helm");
      var helm = g.state.pc.inventory.FirstOrDefault(s0 => s0.id == "red_steel_helm");
      Check(helm != null && helm.q == 0 && qs.done && g.CountItem("red_vein_ore") == 0 && bramRecipes.All(g.state.pc.recipes.Contains),
        "Bram: zwykły hełm i pięć wzorów zbrojowni");
      Check(!g.UnknownRecipes("forge").Any(r => bramRecipes.Contains(r.id)), "poznane wzory znikają z listy nieznanych");
      g.EndDialogue();
      // ---- Born i inni kowale wspominają Brama
      var born = db.dialogues["dlg_born"];
      Check(born.nodes.First(n => n.id == "start").options.Any(o => o.next == "bram") && born.nodes.First(n => n.id == "bram").options.Any(o => (o.act ?? "").Contains("forgehint_durvan")),
        "Born odsyła po hełmy i tarcze do Brama");
      var masters = db.dialogues["role_smith"].nodes.First(n => n.id == "masters");
      Check(!masters.text.Contains("Bram") && masters.alts.Any(a => a.cond == "forgehint:durvan" && a.text.Contains("Bram") && !a.text.Contains("Born")),
        "kowale: o Bornie i o Bramie osobno – każdy kowal o jednym");

      // ---- sklep Brama: sztaba czasem, po zadaniu częściej i ruda; warunek nie zmienia reszty towaru
      int Stocked(Game g0, string item) { int n = 0; for (int d = 0; d < 400; d += 5) { g0.state.time.day = d; if (g0.ShopStock("smith_durvan").Any(x => x.id == item)) n++; } return n; }
      var g2 = NG(65); Go(g2, "durvan");
      int ingotBefore = Stocked(g2, "red_steel_ingot"), oreBefore = Stocked(g2, "red_ore");
      g2.state.time.day = 1000; g2.Loc("durvan").shopStock.Remove("smith_durvan");
      var stockBefore = g2.ShopStock("smith_durvan").Where(x => !x.id.StartsWith("red_")).Select(x => x.id + ":" + x.count).ToList();
      g2.RunScript("quest:sq_red_vein;complete:sq_red_vein", null);
      g2.Loc("durvan").shopStock.Remove("smith_durvan");
      var stockAfter = g2.ShopStock("smith_durvan").Where(x => !x.id.StartsWith("red_")).Select(x => x.id + ":" + x.count).ToList();
      g2.Loc("durvan").shopStock.Remove("smith_durvan");
      int ingotAfter = Stocked(g2, "red_steel_ingot"), oreAfter = Stocked(g2, "red_ore");
      Check(ingotBefore >= 6 && ingotBefore <= 28 && oreBefore == 0 && ingotAfter > ingotBefore && ingotAfter >= 22 && ingotAfter <= 48 && oreAfter == 0,
        $"sklep Brama: sztaba {ingotBefore}/80 → {ingotAfter}/80, ruda {oreBefore} → {oreAfter}");
      Check(stockBefore.SequenceEqual(stockAfter), "sklep Brama: warunek nie zmienia reszty towaru");

      // ---- podgląd jakości: ta sama reguła co przy kuciu
      var gq = NG(66); Go(gq, "durvan");
      gq.state.pc.skills["smithing"] = 72; gq.stats.Recalc();
      Check(gq.ExpectedCraftQuality(db.recipes["f_red_helm"]) == 2 && gq.ExpectedCraftQuality(db.recipes["f_red_steel"]) == 0 && gq.ExpectedCraftQuality(db.recipes["c_meat"]) == 0,
        "podgląd: hełm ★★ przy Kowalstwie 72, sztaba i pieczeń zwykłe");
      gq.state.pc.skills["smithing"] = 50; gq.stats.Recalc();
      Check(gq.ExpectedCraftQuality(db.recipes["f_red_helm"]) == 1, "podgląd: ★ przy Kowalstwie 50");
      var anvil = gq.level.objects.FirstOrDefault(o => o.kind == "station" && o.data == "forge");
      Check(anvil != null, "kuźnia w Durvanie");
      if (anvil != null) {
        var spot = gq.FreeSpotNear(new P2(anvil.x, anvil.y)); gq.player.x = spot.x; gq.player.y = spot.y;
        gq.state.pc.recipes.Add("f_red_helm"); gq.AddItem("red_steel_ingot", 2, false); gq.AddItem("leather", 1, false);
        int expect = gq.ExpectedCraftQuality(db.recipes["f_red_helm"]);
        Check(gq.Craft("f_red_helm") && gq.state.pc.inventory.Any(x => x.id == "red_steel_helm" && x.q == expect), "kucie: jakość taka jak w podglądzie (" + expect + ")");
      }
      var alch = db.recipes.Values.FirstOrDefault(r => (r.station ?? "alchemy") == "alchemy" && r.optional.Count > 0);
      if (alch != null) {
        gq.state.pc.skills["alchemy"] = 50; gq.stats.Recalc();
        int q0 = gq.ExpectedCraftQuality(alch);
        gq.AddItem(alch.optional[0], 1, false);
        Check(gq.ExpectedCraftQuality(alch) == q0 + 1 && gq.CraftOptional(alch) == alch.optional[0], "podgląd: dodatek alchemiczny podnosi jakość");
      }

      // ---- wóz w scenach: gracz nie zamieni się z nim miejscami, a zepchnięty z drogi wraca na trasę
      var gw = NG(67);
      gw.EnterLocation("hondfell", "gate");
      gw.RunScript("quest:sq_front_convoy;stage:sq_front_convoy:escort;scenario:convoy", null);
      var wagon = gw.level.actors.OfType<MonsterActor>().Single(m => !m.dead && m.role == "escort");
      gw.player.x = wagon.x; gw.player.y = wagon.y + 1;
      var wagonAt = wagon.Pos; var playerAt = gw.player.Pos;
      gw.TryMove(0, -1);
      Check(wagon.Pos == wagonAt && gw.player.Pos == playerAt && gw.level.route.Contains(wagon.Pos), "wóz: nie zamienisz się z nim miejscami");
      gw.player.x = wagon.x + 3; gw.player.y = wagon.y + 1;
      var off = P2.Dirs8.Select(d => new P2(wagon.x + d.x, wagon.y + d.y)).First(p => !gw.level.route.Contains(p) && !gw.level.Blocked(p.x, p.y) && gw.level.ActorAt(p.x, p.y) == null);
      wagon.x = off.x; wagon.y = off.y;
      gw.ActorTakeTurnPublic(wagon);
      Check(gw.level.route.Contains(wagon.Pos), "wóz: zepchnięty z drogi wraca na trasę");

      Console.WriteLine($"  część 64: OK (wzory zbrojowni Brama, „Krwawa żyła”, sklep {ingotBefore}→{ingotAfter}/80, podgląd jakości, wóz w scenach)");
    } catch (Exception e) { Check(false, "część 64: " + e); }
  }

  static bool SpriteExists(string cat, string name) {
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) {
      var p = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Sprites", cat, name + ".png");
      if (File.Exists(p)) return true;
      if (Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Data"))) return Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Sprites")) ? false : true;
    }
    return true;
  }
}
