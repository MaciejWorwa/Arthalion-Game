// Arthalion RPG - lokacje, poziomy lochów, zapis stanu poziomów, potwory, Ostatnia Podróż (śmierć).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Arthalion
{
    public partial class Game
    {
        public MapGenerator gen;

        MapGenerator Gen { get { if (gen == null) gen = new MapGenerator(db); return gen; } }

        public string LevelKey => level == null ? null : level.depth.ToString();

        public LevelState CurrentLevelState()
        {
            if (level == null) return new LevelState();
            if (level.isEncounter || level.isDeathRealm) { if (tempLevelState == null) tempLevelState = new LevelState(); return tempLevelState; }
            var ls = Loc(level.locationId);
            string k = level.depth.ToString();
            if (!ls.levels.TryGetValue(k, out var s)) { s = new LevelState { depth = level.depth }; ls.levels[k] = s; }
            return s;
        }
        LevelState tempLevelState;

        bool DiscoverLocation(string id)
        {
            var location = Loc(id);
            if (location.discovered) return false;
            location.discovered = true;
            CheckAchievement(ExplorationAchievement);
            return true;
        }

        // -------------------------------------------------- wejście do lokacji
        public bool EnterLocation(string locId, string entry)
        {
            var ld = db.Location(locId);
            if (ld == null) { Msg("Nieznana lokacja: " + locId, MsgType.System); return false; }
            if (!string.IsNullOrEmpty(ld.reqFlag) && Var(ld.reqFlag) == 0)
            {
                Msg("Nie możesz tam jeszcze wejść. " + (db.Text("locked_" + locId, "")), MsgType.Bad);
                return false;
            }
            OnLeaveJailLocation();
            SaveLevelState();
            state.encounter = null;
            bool back = edgeReturning; edgeReturning = false; edgeReturn = null;
            state.mode = "local";
            state.location = locId;
            state.worldNode = ld.worldParent ?? locId;
            state.depth = 0;
            var ls = Loc(locId);
            bool first = !ls.visited;
            DiscoverLocation(locId);
            ls.visited = true; if (!back) ls.visitCount++;
            if (Var("wanted_pass_" + locId) > 0) SetVar("wanted_pass_" + locId, 0);
            LoadLevel(locId, 0, entry);
            ApplyPendingWristInjury();
            if (first)
            {
                int xp = 10 + ld.danger * 10;
                if (ld.type != "wild" || ld.danger > 0) GainXp(xp, "odkrycie: " + ld.name);
                if (!string.IsNullOrEmpty(ld.onEnter)) RunScript(ld.onEnter, null);
                if (!string.IsNullOrEmpty(ld.desc)) Msg(ld.desc, MsgType.Lore);
            }
            Msg(back ? "Zawracasz – " + ld.name + "." : "Przybywasz: " + ld.name + ".", MsgType.System);
            if (ld.kingdom != null && level.settlement && level.depth == 0)
            {
                int tier = CrimeTier(ld.kingdom);
                if (tier >= 3 && Regicide(ld.kingdom)) AnnounceRegicide(ld.kingdom);
                else if (tier >= 3) Msg("Jesteś tu {g:poszukiwany|poszukiwana} jako wróg korony! Straż rzuci się na ciebie bez pytań.", MsgType.Bad);
                else if (tier == 2) Msg("Jesteś tu {g:poszukiwany|poszukiwana} za zabójstwo! Strażnik, który cię zobaczy, zatrzyma cię – poddanie się, łaska albo walka.", MsgType.Bad);
                else if (tier == 1) Msg("Jesteś tu {g:poszukiwany|poszukiwana}! Strażnik, który cię zobaczy, każe ci się zatrzymać – grzywna, areszt albo walka.", MsgType.Bad);
            }
            OnReachHook(locId);
            if (!back) TryStartRaid(arrival: true);
            OnLevelChanged?.Invoke();
            return true;
        }

        void UseStairs(bool ascending)
        {
            if (ascending && level.scenario == "crypt")
            {
                LeaveScenario(byStairs: true);
                return;
            }
            var ld = db.Location(level.locationId);
            if (ld == null) return;
            int nextDepth = level.depth + (ascending ? 1 : -1);
            if (level.depth == 0 && ascending) nextDepth = ld.UndergroundLevels + 1;
            else if (level.floor == 1 && !ascending) nextDepth = 0;
            else if (level.floor == 0) nextDepth = level.depth + (ascending ? -1 : 1);
            if (!ascending && level.floor == 0 && nextDepth > ld.UndergroundLevels) return;
            ChangeDepth(nextDepth, ascending ? "stairs_down" : "stairs_up");
        }

        public void ChangeDepth(int newDepth, string entry)
        {
            var ld = db.Location(state.location);
            if (ld == null || newDepth < 0 || newDepth > ld.LevelCount) return;
            int floor = ld.TowerFloor(newDepth);
            var structure = floor > 0 ? ld.tower : ld.dungeon;
            if (newDepth > 0 && !string.IsNullOrEmpty(structure?.reqFlag) && Var(structure.reqFlag) == 0)
            { Msg(db.Text("locked_dungeon_" + ld.id, "Przejście jest zablokowane."), MsgType.Bad); return; }
            int previousFloor = level.floor;
            AbandonRaidIfLeaving(state.location, newDepth);
            SaveLevelState();
            state.depth = newDepth;
            LoadLevel(state.location, newDepth, entry);
            if (floor > 0) Msg((floor > previousFloor ? "Wchodzisz na piętro " : "Schodzisz na piętro ") + floor + ".", MsgType.System);
            else if (previousFloor > 0 && newDepth == 0) Msg("Schodzisz do podstawy wieży.", MsgType.System);
            else if (newDepth > 0) Msg((entry == "stairs_down" ? "Wracasz na poziom " : "Schodzisz na poziom ") + newDepth + ".", MsgType.System);
            else Msg("Wracasz na powierzchnię.", MsgType.System);
            OnLevelChanged?.Invoke();
        }

        long LevelSeed(string locId, int depth) => state.seed * 7919 + Rng.Hash(locId) * 31 + depth * 104729;

        public void LoadLevel(string locId, int depth, string entry)
            => LoadLevel(locId, depth, entry, out _);

        void LoadLevel(string locId, int depth, string entry, out bool layoutChanged)
        {
            AbandonRaidIfLeaving(locId, depth);
            AbandonArenaIfLeaving(locId);
            if (entry != null) state.trailAttempt = null;
            var ld = db.Location(locId);
            tempLevelState = null;
            wards.Clear();
            long seed = LevelSeed(locId, depth);
            bool winter = Calendar.IsWinter(state.time);
            level = Gen.Generate(ld, depth, seed, winter);
            var ls = CurrentLevelState();
            layoutChanged = false;
            List<SavedActor> previousActors = null;
            if (level.floor > 0 && ls.layoutVersion == 0)
            {
                if (ld.tower.id == "gravefell_tower")
                {
                    layoutChanged = ls.actorsSaved || ls.objects.Count > 0 || ls.groundItems.Count > 0 || !string.IsNullOrEmpty(ls.explored);
                    if (layoutChanged) MigrateGravefellTower(ls);
                }
                if (ld.tower.boss == "great_vulture" && level.floor == ld.tower.levels
                    && Loc(locId).levels.TryGetValue("0", out var ground)
                    && ground.deadSpawns.Contains(MapGenerator.VultureSpawnId))
                    ls.deadSpawns.Add(MapGenerator.VultureSpawnId);
                ls.layoutVersion = 1;
            }
            int settlementVersion = locId switch
            {
                "argent" or "elonhall" or "cienista_skala" or "kaldorn" or "durvan" or "veymark" => 2,
                _ => 1
            };
            if (level.hasCustomSettlement && ls.layoutVersion < settlementVersion)
            {
                layoutChanged = ls.actorsSaved || ls.objects.Count > 0 || ls.groundItems.Count > 0 || !string.IsNullOrEmpty(ls.explored);
                if (layoutChanged)
                {
                    if (state.time.day - ls.lastVisitDay < 3) previousActors = new List<SavedActor>(ls.actors);
                    MigrateSettlementLayout(ls, ld, seed);
                    var jail = state.jail;
                    if (jail != null && jail.loc == locId && level.entries.ContainsKey("jail"))
                    {
                        jail.cellX0 = level.jailX0; jail.cellX1 = level.jailX1;
                        jail.cellY0 = level.jailY0; jail.cellY1 = level.jailY1;
                        if (!jail.served && !jail.escaped) entry = "jail";
                    }
                }
                ls.layoutVersion = settlementVersion;
            }
            scen = null;
            ApplyLevelState(ls);
            if (VisionMatches(level) && !level.objects.Exists(o => !o.open && VisionChest(o)))
                state.treasureVision = null;
            UpdateDeathGate();
            ApplyHouse();
            if (locId == "las_ostatniej_piesni" && Var("arenda_tiara_decided") > 0)
                foreach (var o in level.objects)
                    if (o.kind == "chest" && o.items.RemoveAll(s => s.id == "stone_tiara") > 0) SaveObjectState(o);
            ApplyJailToLevel();
            PlacePlayer(entry);
            PopulateLevel(ls, ld, reloading: entry == null);
            if (previousActors != null)
                foreach (var actor in level.actors)
                    if (actor is NpcActor n && !n.generic && !string.IsNullOrEmpty(n.npcId))
                    {
                        var saved = previousActors.Find(a => a.kind == "npc" && !a.generic && a.npc == n.npcId);
                        if (saved == null) continue;
                        RestoreNpcHp(n, saved);
                        n.hostile = saved.hostile;
                        n.dialogueProfile = saved.dialogueProfile;
                    }
            if (level.depth == 0 && !level.isEncounter) SpawnRareMonsters(ld);
            SpawnMykariNearMushrooms(ld);
            UpdateGoblinTrader(ld);
            BindDeliveryRecipients();
            ApplyFestival();
            ApplyGreatHunt(ld);
            ApplyArena();
            ApplyArendaGrove();
            UpdateStoryObjectVisuals();
            ApplyThadwenFields();
            PlaceCompanion();
            EnsureDuelChampion();
            PlaceIslandBounty();
            ls.lastVisitDay = state.time.day;
            UpdateVisibility();
        }

        void MigrateGravefellTower(LevelState ls)
        {
            // Zachowaj stan licza i skarbca powiązanego z zadaniem. Pozostałe obiekty i wrogowie mają nowy układ.
            var treasure = level.objects.Find(o => o.data == "treasure");
            if (treasure != null && ls.objects.TryGetValue(treasure.id, out var saved))
                ls.objects = new Dictionary<int, SavedObject> { [treasure.id] = saved };
            else ls.objects.Clear();
            var boss = level.spawns.Find(sp => sp.monster == "lich");
            ls.deadSpawns.RemoveAll(id => boss == null || id != boss.id);
            foreach (int id in new List<int>(ls.respawnDay.Keys))
                if (boss == null || id != boss.id) ls.respawnDay.Remove(id);
            ls.actors.Clear();
            ls.actorsSaved = false;
            ls.explored = null;
            MoveDroppedItemsToStart(ls);
        }

        void UpdateDeathGate()
        {
            if (level?.locationId != "wrota_wymiarow" || Var("story_ending") != 1) return;
            var gate = level.objects.Find(o => o.sprite == "death_gate");
            if (gate == null) return;
            gate.sprite = "death_gate_sealed";
            level.InvalidateLights();
        }

        void UpdateStoryObjectVisuals()
        {
            if (level == null) return;
            switch (level.locationId)
            {
                case "zelazny_fort":
                    bool lit = Var("fort_signal_lit") > 0 || Var("fort_signal_done") > 0;
                    SetStorySprite("fort_lamps", lit ? "fort_signal_lamps_lit" : "fort_signal_lamps");
                    break;
                case "pola_popielne":
                    SetStorySprite("names_elf", Var("names_ribbon_taken") > 0 ? "banner_scorched_bare" : "banner_scorched");
                    break;
                case "grassdren":
                    SetStorySprite("wojslaw_family", Var("wojslaw_family_told") > 0 ? "forge_mug_inverted" : "forge_mug");
                    break;
                case "wiedzmie_torfowiska":
                    SetStorySprite("wiesna_rope", Var("wiesna_rope") > 0 ? "wiesna_reeds" : "wiesna_rope");
                    break;
                case "bezkresna_puszcza":
                    SetStorySprite("poacher_camp", Var("poachers_released") > 0 ? "poacher_cages_open" : "poacher_cages");
                    break;
                case "las_ostatniej_piesni":
                    string tiara = "tiara_roots";
                    if (Var("arenda_seal_done") > 0) tiara = "tiara_roots_sealed";
                    else if (Var("arenda_roots_stone") > 0) tiara = "tiara_roots_stone";
                    else if (Var("arenda_tiara_taken") > 0) tiara = "tiara_roots_empty";
                    else if (Var("arenda_tiara_left") > 0) tiara = "tiara_roots_hidden";
                    SetStorySprite("arenda_tiara", tiara);
                    break;
                case "krwawe_piora":
                    SetStorySprite("kurrak_skulls", Var("valoran_skulls_taken") > 0 ? "skull_rack_empty" : "skull_rack");
                    break;
                case "wzgorza_kurhanow":
                    SetStorySprite("kurrak_barrow", CheckCond("questdone:sq_kurrak") ? "barrow_restored" : "barrow_dug");
                    break;
                case "walenhall":
                    SetStorySprite("flour_shed", Var("flour_found") > 0 ? "trunk_open" : "trunk");
                    break;
                case MapGenerator.PowderGalleryId:
                    UpdatePowderGallery();
                    break;
            }
        }

        void SetStorySprite(string dialogue, string sprite)
        {
            string script = "dialogue:dlg_" + dialogue;
            var story = level.objects.Find(o => o.script == script);
            if (story == null || story.sprite == sprite) return;
            story.sprite = sprite;
            level.InvalidateLights();
        }

        void MoveDroppedItemsToStart(LevelState ls)
        {
            var start = level.entries["start"];
            for (int i = 0; i < ls.groundX.Count; i++) ls.groundX[i] = start.x;
            for (int i = 0; i < ls.groundY.Count; i++) ls.groundY[i] = start.y;
        }

        void MigrateSettlementLayout(LevelState ls, LocationDef ld, long seed)
        {
            // Porzucone rzeczy zachowują się również po przebudowie osady.
            MoveDroppedItemsToStart(ls);
            if (ls.objects.Count > 0)
            {
                // Numery obiektów zależą od kolejności generacji. Dopasuj typy obiektów z dawnego planu.
                (string, string, string, string, string) Key(MapObject o)
                {
                    string sprite = o.sprite switch
                    {
                        "door_rock" => "door_stone",
                        "door_rock_bars" => "door_bars",
                        _ => o.sprite
                    };
                    return (o.kind, sprite, o.data, o.data2, o.script);
                }
                var destinations = new Dictionary<(string, string, string, string, string), Queue<MapObject>>();
                foreach (var o in level.objects)
                {
                    var key = Key(o);
                    if (!destinations.TryGetValue(key, out var queue)) destinations[key] = queue = new Queue<MapObject>();
                    queue.Enqueue(o);
                }
                var lastVisit = new TimeState { day = ls.lastVisitDay, dayOfYearStart = state.time.dayOfYearStart };
                bool legacySettlement = ls.layoutVersion == 0;
                var layoutBefore = new MapGenerator(db).Generate(ld, 0, seed, Calendar.IsWinter(lastVisit),
                    legacySettlement, legacyArgentGuild: ld.id == "argent", legacyLandmarks: true);
                var migrated = new Dictionary<int, SavedObject>();
                foreach (var o in layoutBefore.objects)
                {
                    if (!destinations.TryGetValue(Key(o), out var queue) || queue.Count == 0)
                    {
                        // Zawartość otwartych schowków, które znikły z planu, trafia na plac.
                        if (o.kind == "chest" && ls.objects.TryGetValue(o.id, out var removed) && removed.open)
                        {
                            var start = level.entries["start"];
                            while (ls.groundDay.Count < ls.groundItems.Count) ls.groundDay.Add(ls.lastVisitDay);
                            foreach (var item in removed.items)
                            {
                                ls.groundItems.Add(item);
                                ls.groundX.Add(start.x);
                                ls.groundY.Add(start.y);
                                ls.groundDay.Add(state.time.day);
                            }
                        }
                        continue;
                    }
                    int id = queue.Dequeue().id;
                    if (!ls.objects.TryGetValue(o.id, out var saved)) continue;
                    saved.id = id;
                    migrated[id] = saved;
                }
                ls.objects = migrated;
            }
            ls.actors.Clear();
            ls.actorsSaved = false;
            ls.explored = null;
            ls.deadSpawns.Clear();
            ls.respawnDay.Clear();
        }

        // powrót z mapy świata na skraj lokacji (Esc zaraz po wyjściu krawędzią) – postać staje tam, skąd wyszła
        public class EdgeReturnInfo { public string loc; public P2 pos; }
        public EdgeReturnInfo edgeReturn;
        bool edgeReturning;
        P2? placeOverride;
        public bool CanReturnFromEdge => edgeReturn != null && state.mode == "world" && !Traveling && state.worldNode == edgeReturn.loc;
        public bool ReturnFromEdge()
        {
            if (!CanReturnFromEdge) return false;
            var er = edgeReturn;
            edgeReturning = true; placeOverride = er.pos;
            bool ok = EnterLocation(er.loc, "edge");
            edgeReturning = false; placeOverride = null;
            return ok;
        }

        void PlacePlayer(string entry)
        {
            if (entry != null) state.pc.lastOffensiveSpellElement = null;
            P2 p;
            if (placeOverride != null && level.map.In(placeOverride.Value)) { p = placeOverride.Value; placeOverride = null; }
            else if (entry == null || !level.entries.TryGetValue(entry, out p))
            {
                if (!level.entries.TryGetValue("start", out p) && !level.entries.TryGetValue("gate", out p))
                    p = new P2(level.map.w / 2, level.map.h / 2);
            }
            p = FreeSpotNear(p);
            player.x = p.x; player.y = p.y;
            player.dead = false;
            player.nextTime = now;
            if (!level.actors.Contains(player)) level.actors.Insert(0, player);
            autoPath = null;
        }

        P2? FreeWaterNear(MonsterDef def, P2 p, int maxDistance = int.MaxValue, bool shallowOnly = false)
        {
            if (SwimTile(def, p.x, p.y, shallowOnly) && level.ActorAt(p.x, p.y) == null) return p;

            P2? best = null;
            int bestDistance = int.MaxValue;
            for (int y = 0; y < level.map.h; y++)
                for (int x = 0; x < level.map.w; x++)
                {
                    var candidate = new P2(x, y);
                    int distance = P2.Cheb(candidate, p);
                    if (distance > maxDistance || distance >= bestDistance || !SwimTile(def, x, y, shallowOnly) || level.ActorAt(x, y) != null) continue;
                    best = candidate;
                    bestDistance = distance;
                }
            return best;
        }

        public P2 FreeSpotNear(P2 p)
            => FindFreeSpotNear(p) ?? throw new InvalidOperationException("Brak wolnego pola w pobliżu.");

        P2? FindFreeSpotNear(P2 p, Func<P2, bool> accepts = null)
        {
            for (int r = 0; r < 20; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = p.x + dx, y = p.y + dy;
                        if (!level.map.In(x, y) || level.Blocked(x, y) || level.ActorAt(x, y) != null) continue;
                        var o = level.ObjectAt(x, y);
                        if (o != null && (o.kind == "exit" && r > 0)) continue;
                        if (level.map.G(x, y).water && level.map.G(x, y).moveCost > 1.5f) continue;
                        var spot = new P2(x, y);
                        if (accepts == null || accepts(spot)) return spot;
                    }
            return null;
        }

        bool IsTreePlant(MapObject o) => o?.kind == "plant"
            && db.plants.TryGetValue(o.data ?? "", out var plant) && plant.tree != null;

        void ApplyLevelState(LevelState ls)
        {
            bool dragonLootArea = level.locationId == "dolina_kosci" || level.locationId == "smocze_lasy";
            foreach (var o in level.objects)
            {
                if (!ls.objects.TryGetValue(o.id, out var so)) continue;
                bool genLocked = o.locked;
                o.open = so.open; o.used = so.used; o.regrowDay = so.regrowDay;
                if (o.kind == "chest" || o.kind == "corpse") { o.items = new List<ItemStack>(); foreach (var it in so.items) o.items.Add(it.Clone()); }
                // W starszych zapisach losowe skrzynie mogły już mieć smocze serce.
                if (o.kind == "chest" && dragonLootArea && ChestRefills(o)
                    && o.items.RemoveAll(s => s.id is "ruby_heart" or "emerald_heart" or "sapphire_heart" or "diamond_heart" or "aquamarine_heart") > 0)
                    SaveObjectState(o);
                if (o.kind == "chest" && so.open) o.locked = false;
                if (o.kind == "chest" && o.data2 == "owned" && o.open && o.regrowDay >= 0 && state.time.day >= o.regrowDay) RestockContainer(o, genLocked);
                if (o.kind == "chest") RefillChest(o);
                if ((o.kind == "plant" || o.kind == "mine") && o.used && o.regrowDay >= 0 && state.time.day >= o.regrowDay) { o.used = false; o.regrowDay = -1; }
                if (o.kind == "trap") RespawnOrHideTrap(o, ls);
            }
            level.items.Clear();
            for (int i = 0; i < ls.groundItems.Count && i < ls.groundX.Count; i++)
            {
                var p = new P2(ls.groundX[i], ls.groundY[i]);
                if (level.Blocked(p.x, p.y) && IsTreePlant(level.ObjectAt(p.x, p.y)))
                    p = FindFreeSpotNear(p) ?? p;
                level.items.Add(new GroundItem { x = p.x, y = p.y, stack = ls.groundItems[i].Clone(), day = i < ls.groundDay.Count ? ls.groundDay[i] : state.time.day });
            }
            ExpireGroundItems();
            ExpireFeatureRegrow(ls);
            if (!string.IsNullOrEmpty(ls.explored)) DecodeExplored(ls.explored, level.map.explored);
        }

        public const int ChestRefillMin = 30, ChestRefillMax = 60;

        static bool ChestRefills(MapObject o)
            => o.data2 == null && string.IsNullOrEmpty(o.script) && (o.data == "loot" || o.data == "remains");

        void ScheduleChestRefill(MapObject o)
        {
            if (o.regrowDay < 0 && o.items.Count == 0 && ChestRefills(o))
                o.regrowDay = state.time.day + rng.Range(ChestRefillMin, ChestRefillMax);
        }

        void RefillChest(MapObject o)
        {
            if (!o.open || !ChestRefills(o)) return;
            if (o.items.Count > 0)
            {
                // Starsze zapisy mogły odliczać czas już od pierwszego otwarcia.
                if (o.regrowDay >= 0)
                {
                    o.regrowDay = -1;
                    SaveObjectState(o);
                }
                return;
            }
            if (o.regrowDay < 0)
            {
                ScheduleChestRefill(o);
                SaveObjectState(o);
                return;
            }
            if (state.time.day < o.regrowDay) return;
            var r = new Rng(state.seed + o.id * 7919L + o.regrowDay * 31L + level.depth * 104729L + Rng.Hash(level.locationId));
            o.items = o.data == "remains" ? MapGenerator.RemainsLoot(db, r, level.locationId) : MapGenerator.RefillLoot(db, r, o.lockLevel, level.locationId);
            MapGenerator.AddAlchemyBookToChest(db, o, r, level.locationId);
            o.open = false;
            o.locked = o.refillLock;
            o.regrowDay = -1;
            SaveObjectState(o);
        }

        public void SaveObjectState(MapObject o)
        {
            if (level == null) return;
            var ls = CurrentLevelState();
            var so = new SavedObject { id = o.id, open = o.open, used = o.used, regrowDay = o.regrowDay };
            foreach (var it in o.items) so.items.Add(it.Clone());
            ls.objects[o.id] = so;
            if (o.open && VisionMatches(level) && VisionChest(o)) state.treasureVision = null;
        }

        public void SaveLevelState()
        {
            SyncCompanionOnLeave();
            if (level == null || level.isEncounter || level.isDeathRealm) return;
            SaveArenaTargets();
            var ls = CurrentLevelState();
            foreach (var o in level.objects)
                if (o.kind == "door" || o.kind == "chest" || o.kind == "plant" || o.kind == "corpse" || o.kind == "lever" || o.kind == "special" || o.kind == "mine" || o.kind == "altar" || o.kind == "trap")
                    if (o.open || o.used || o.kind == "chest" || o.kind == "corpse") SaveObjectState(o);
            ls.groundItems.Clear(); ls.groundX.Clear(); ls.groundY.Clear(); ls.groundDay.Clear();
            foreach (var gi in level.items)
            {
                if (ls.groundItems.Count > 300) break;
                ls.groundItems.Add(gi.stack.Clone()); ls.groundX.Add(gi.x); ls.groundY.Add(gi.y); ls.groundDay.Add(gi.day);
            }
            ls.actors.Clear();
            foreach (var a in level.actors)
            {
                if (a == player || a.dead) continue;
                if (a is MonsterActor m)
                {
                    if (m.summoned || m.arena) continue;   // istoty areny wracają na piasek po wczytaniu (ApplyArena)
                    ls.actors.Add(new SavedActor { kind = "monster", def = m.def.id, uid = m.uid, summonerUid = m.summoner?.uid ?? 0, x = m.x, y = m.y, hp = m.hp, spawn = m.spawnId, homeX = m.home.x, homeY = m.home.y, provoked = m.provoked, duelChampion = m.duelChampion, tameTried = m.tameTried, tameBlocked = m.tameBlocked, raidAttacker = m.raidAttacker,
                        sleepTurns = m.def.id == "last_powdermaster" ? (m.GetStatus("sleep")?.turns ?? 0) : 0 });
                }
                else if (a is NpcActor n)
                {
                    ls.actors.Add(new SavedActor { kind = "npc", def = n.npcId, uid = n.uid, x = n.x, y = n.y, hp = n.hp, maxHp = n.maxHp, hostile = n.hostile, role = n.role, npc = n.npcId, name = n.name, shop = n.shop, dialogue = n.dialogue, dialogueProfile = n.dialogueProfile, god = n.god, race = n.race, gender = n.gender, homeX = n.home.x, homeY = n.home.y, generic = n.generic, outfit = n.outfit, crimeCharged = n.crimeCharged, paladin = n.paladin });
                }
            }
            ls.actorsSaved = true;
            ls.lastVisitDay = state.time.day;
            ls.explored = EncodeExplored(level.map.explored);
            state.px = player.x; state.py = player.y;
        }

        static string EncodeExplored(bool[] e)
        {
            var bytes = new byte[(e.Length + 7) / 8];
            for (int i = 0; i < e.Length; i++) if (e[i]) bytes[i >> 3] |= (byte)(1 << (i & 7));
            return Convert.ToBase64String(bytes);
        }
        static void DecodeExplored(string s, bool[] e)
        {
            try
            {
                var bytes = Convert.FromBase64String(s);
                for (int i = 0; i < e.Length && (i >> 3) < bytes.Length; i++) e[i] = (bytes[i >> 3] & (1 << (i & 7))) != 0;
            }
            catch { }
        }

        public bool VisionMatches(Level area) => area != null && !area.isEncounter && !area.isDeathRealm
            && state.treasureVision is TreasureVision vision && area.locationId == vision.location && area.depth == vision.depth;

        bool VisionChest(MapObject chest)
        {
            var vision = state.treasureVision;
            return chest.kind == "chest" && chest.id == vision.chestId
                && chest.x >= vision.x && chest.x < vision.x + TreasureVision.AreaSize
                && chest.y >= vision.y && chest.y < vision.y + TreasureVision.AreaSize;
        }

        long TreasureValue(List<ItemStack> items)
        {
            long value = 0;
            foreach (var stack in items)
            {
                var item = db.Item(stack.id);
                if (item?.type == "quest") return 0;
                value += (long)Gear.Value(db, stack) * stack.count;
            }
            return value;
        }

        MapObject FindUnseenTreasure(Level area, LevelState saved = null)
        {
            if (!string.IsNullOrEmpty(saved?.explored)) DecodeExplored(saved.explored, area.map.explored);
            MapObject best = null;
            const int minimumTreasureValue = 150;
            long bestValue = minimumTreasureValue - 1;
            foreach (var chest in area.objects)
            {
                if (chest.kind != "chest" || chest.data2 != null || !string.IsNullOrEmpty(chest.script)
                    || chest.open || area.map.explored[area.map.I(chest.x, chest.y)]) continue;
                SavedObject previous = null;
                saved?.objects.TryGetValue(chest.id, out previous);
                if (previous?.open == true || previous?.used == true) continue;
                long value = TreasureValue(previous?.items ?? chest.items);
                if (value <= bestValue) continue;
                best = chest;
                bestValue = value;
            }
            return best;
        }

        bool RevealTreasure()
        {
            if (state.treasureVision != null)
            {
                Msg("Wciąż pamiętasz poprzednią wizję. Zaznaczony obszar jest na mapie.", MsgType.Info);
                OnOpenScreen?.Invoke("prophecy");
                return false;
            }
            if (level != null && !level.isEncounter && !level.isDeathRealm && FindUnseenTreasure(level) is MapObject here)
                return MarkTreasure(level, here);

            var origin = db.Location(state.worldNode ?? state.location);
            var generator = new MapGenerator(db);
            bool winter = Calendar.IsWinter(state.time);
            foreach (var location in db.locations.Values.Where(d => state.locations.TryGetValue(d.id, out var known)
                         && known.discovered && (string.IsNullOrEmpty(d.reqFlag) || Var(d.reqFlag) > 0))
                     .OrderBy(d => origin == null ? 0 : (d.x - origin.x) * (d.x - origin.x) + (d.y - origin.y) * (d.y - origin.y))
                     .ThenBy(d => d.id, StringComparer.Ordinal))
            {
                var known = state.locations[location.id];
                for (int depth = 0; depth <= location.LevelCount; depth++)
                {
                    if (level != null && level.locationId == location.id && level.depth == depth) continue;
                    var structure = location.TowerFloor(depth) > 0 ? location.tower : location.dungeon;
                    if (depth > 0 && !string.IsNullOrEmpty(structure?.reqFlag) && Var(structure.reqFlag) == 0) continue;
                    known.levels.TryGetValue(depth.ToString(), out var saved);
                    if (depth > 0 && structure?.entrance == "story" && saved == null) continue;
                    long seed = LevelSeed(location.id, depth);
                    var area = generator.Generate(location, depth, seed, winter);
                    var chest = FindUnseenTreasure(area, saved);
                    if (chest == null) continue;
                    // Wizja na trasie musi pozostać aktualna po zmianie pory roku.
                    var otherSeason = generator.Generate(location, depth, seed, !winter);
                    if (!otherSeason.objects.Exists(o => o.kind == "chest" && o.id == chest.id && o.x == chest.x && o.y == chest.y)) continue;
                    return MarkTreasure(area, chest);
                }
            }
            Msg("Sen nie wskazuje tu żadnej nieodkrytej skrzyni. Zachowujesz eliksir.", MsgType.Info);
            return false;
        }

        bool MarkTreasure(Level area, MapObject chest)
        {
            int size = TreasureVision.AreaSize;
            state.treasureVision = new TreasureVision
            {
                location = area.locationId, depth = area.depth, chestId = chest.id,
                x = Math.Min(chest.x / size * size, Math.Max(0, area.map.w - size)),
                y = Math.Min(chest.y / size * size, Math.Max(0, area.map.h - size))
            };
            return true;
        }

        // -------------------------------------------------- zaludnianie poziomu
        /// <summary>Następca zabitej postaci (np. asystent Ilse): staje dzień po jej śmierci, jeśli sam żyje.</summary>
        string SuccessorFor(string npcId, LocationDef ld)
        {
            if (string.IsNullOrEmpty(npcId) || Var("dead_" + npcId) == 0) return null;
            var su = db.Npc(npcId)?.successor;
            if (string.IsNullOrEmpty(su) || !CanPlaceNamedNpc(su, ld)) return null;
            int died = Var("dead_day_" + npcId);
            return died > 0 && state.time.day + 1 - died >= 1 ? su : null;
        }

        /// <summary>Fabularna śmierć nazwanej postaci: dzień śmierci, przedmioty z ciała, wpis w dzienniku,
        /// porażka zadań, których była zleceniodawcą lub miejscem rozliczenia.</summary>
        void OnNamedNpcKilled(NpcActor n)
        {
            SetVar("dead_day_" + n.npcId, state.time.day + 1);
            var def = db.Npc(n.npcId);
            if (def != null)
            {
                foreach (var dd in def.deathDrops)
                    if (db.Item(dd.item) != null && CheckCond(dd.cond)) DropItem(n.x, n.y, new ItemStack(dd.item, 1));
                if (!string.IsNullOrEmpty(def.deathJournal)) Journal(def.deathJournal);
                if (!string.IsNullOrEmpty(def.deathScript)) RunScript(def.deathScript, null);
            }
            FailQuestsLinkedTo(n.npcId, n.name);
        }

        void FailQuestsLinkedTo(string id, string name)
        {
            foreach (var q in db.quests.Values)
            {
                if (q.npcs == null || !q.npcs.Contains(id)) continue;
                if (!state.quests.TryGetValue(q.id, out var qs) || qs.done || qs.failed) continue;
                FailQuest(q.id, "Śmierć postaci „" + name + "” uniemożliwiła dokończenie zadania.", name + " nie żyje");
                Journal("„" + q.name + "”: " + name + " nie żyje, więc zadanie przepadło.", false);
            }
        }

        bool CanPlaceNamedNpc(string npcId, LocationDef location)
        {
            if (string.IsNullOrEmpty(npcId)) return true;
            if (Var("dead_" + npcId) > 0 || Var("gone_" + npcId) > 0) return false;
            if (db.Npc(npcId)?.startLocationOnly != true) return true;
            db.homelands.TryGetValue(state.pc.homeland ?? "", out var homeland);
            return location.id == (homeland?.startLocation ?? "przylesie");
        }

        void PopulateLevel(LevelState ls, LocationDef ld, bool reloading)
        {
            bool restore = ls.actorsSaved && state.time.day - ls.lastVisitDay < 3 && !level.isEncounter;
            var dyingNpcs = new HashSet<string>();
            if (restore)
            {
                var points = new Dictionary<int, SpawnPoint>();
                foreach (var sp in level.spawns) points[sp.id] = sp;
                // Przyzwania są dopisywane do listy za przyzywaczem; zapis zachowuje tę kolejność.
                var restored = new Dictionary<int, Actor>();
                foreach (var sa in ls.actors)
                {
                    if (sa.kind == "monster")
                    {
                        var def = db.Monster(sa.def);
                        if (def == null) continue;
                        if (sa.raidAttacker && !(state.raid != null && state.raid.location == ld.id && level.depth == 0)) continue;   // napad się skończył
                        Actor summoner = null;
                        if (sa.summonerUid != 0 && !restored.TryGetValue(sa.summonerUid, out summoner)) continue;
                        SpawnPoint sp = null;
                        if (sa.spawn >= 0 && (!points.TryGetValue(sa.spawn, out sp) || sp.monster != sa.def || !SpawnWindowOpen(sp, def))) continue;
                        if (def.tags.Contains("wild_dragon") && !LandDragonWindow(sa.def)) continue;
                        var home = new P2(sa.homeX, sa.homeY);
                        var pos = new P2(sa.x, sa.y);
                        if (sp?.id == MapGenerator.JondurCookSpawn && sp.monster == "morgras_cook" && home != new P2(sp.x, sp.y))
                            pos = home = new P2(sp.x, sp.y);
                        var m = SpawnMonster(sa.def, pos.x, pos.y, false, seekWater: false);
                        if (m == null) continue;
                        m.hp = Math.Min(m.maxHp, Math.Max(1, sa.hp)); m.spawnId = sa.spawn;
                        m.summoner = summoner;
                        if (sa.uid != 0) restored[sa.uid] = m;
                        if (!Swimmer(m.def) || SwimTile(m.def, home.x, home.y)) m.home = home;
                        m.provoked = sa.provoked; m.duelChampion = sa.duelChampion;
                        m.tameTried = sa.tameTried; m.tameBlocked = sa.tameBlocked;
                        if (reloading && sa.sleepTurns > 0) AddStatus(m, "sleep", sa.sleepTurns);
                        if (m.duelChampion) m.name = "Harek, czempion Skadry";
                        if (sa.raidAttacker)
                        {
                            m.raidAttacker = true; m.aware = true; m.provoked = true; m.lastSeen = m.home;
                            if (m.faction == Faction.Beast || m.faction == Faction.Neutral || m.faction == Faction.Critter) m.faction = Faction.Monster;
                        }
                    }
                    else if (sa.kind == "npc")
                    {
                        if (!sa.generic && !CanPlaceNamedNpc(sa.npc, ld)) continue;
                        var pos = new P2(sa.x, sa.y);
                        var home = new P2(sa.homeX, sa.homeY);
                        if (!sa.generic && sa.npc == MapGenerator.ThrandurId
                            && level.entries.TryGetValue("npc:" + sa.npc, out var workshop) && home != workshop)
                        {
                            pos = home = workshop;
                        }
                        else if (!sa.generic && sa.npc != null && level.entries.TryGetValue("dock", out var dock)
                            && P2.Cheb(home, dock) < 6
                            && level.pendingNpcs.Find(p => p.npc == sa.npc) is PendingNpc shore && P2.Cheb(new P2(shore.x, shore.y), dock) >= 6)
                        {
                            home = new P2(shore.x, shore.y);
                            pos = home;
                        }
                        // postać nazwana handluje tym, co ma w definicji (dawne zapisy: Bram z Durvanu miał zwykłą kuźnię, teraz własną)
                        string shop = !sa.generic && db.Npc(sa.npc)?.shop is string defShop ? defShop : sa.shop;
                        // Ithrael ma nowe nazwisko również po wczytaniu dawnego zapisu.
                        string name = sa.npc == "smith_ithrael" ? db.Npc(sa.npc)?.name ?? sa.name : sa.name;
                        var n = CreateNpc(sa.npc, sa.role, sa.race, pos.x, pos.y, shop, sa.dialogue, sa.god, name, sa.generic, sa.outfit, sa.gender);
                        if (n == null) continue;
                        if (sa.paladin) MakePaladin(n);
                        n.hostile = sa.hostile; n.home = home; n.crimeCharged = sa.crimeCharged;
                        if (sa.uid != 0) restored[sa.uid] = n;
                        RestoreNpcHp(n, sa);
                        n.dialogueProfile = sa.dialogueProfile;
                    }
                }
                // postacie dopisane do osady po zapisie (nowe zadania) – w dawnych zapisach stan mieszkańców ich nie znał
                var present = new HashSet<string>();
                foreach (var a in level.actors) if (a is NpcActor pn && !string.IsNullOrEmpty(pn.npcId)) present.Add(pn.npcId);
                foreach (var np in level.pendingNpcs)
                {
                    if (string.IsNullOrEmpty(np.npc) || present.Contains(np.npc)) continue;
                    if (!string.IsNullOrEmpty(np.reqVar) && Var(np.reqVar) == 0) continue;
                    if (CanPlaceNamedNpc(np.npc, ld))
                    {
                        if (CreateNpc(np.npc, np.role, np.race, np.x, np.y, np.shop, np.dialogue, np.god, np.name, false, np.outfit) != null)
                            present.Add(np.npc);
                    }
                    else { var su = SuccessorFor(np.npc, ld); if (su != null && !present.Contains(su)) { CreateNpc(su, null, null, np.x, np.y, null, null, null, null, false, null); present.Add(su); } }
                }
                SpawnMapMonsters(ls, missingOnly: true);
                return;
            }
            // mieszkańcy z generatora
            foreach (var np in level.pendingNpcs)
            {
                if (!CanPlaceNamedNpc(np.npc, ld))
                {
                    var su = SuccessorFor(np.npc, ld);
                    if (su != null) CreateNpc(su, null, null, np.x, np.y, null, null, null, null, false, null);
                    continue;
                }
                if (!string.IsNullOrEmpty(np.reqVar) && Var(np.reqVar) == 0) continue;
                CreateNpc(np.npc, np.role, np.race, np.x, np.y, np.shop, np.dialogue, np.god, np.name, string.IsNullOrEmpty(np.npc), np.outfit);
            }
            SpawnThronePaladins();
            SpawnMapMonsters(ls);
        }

        static readonly string[] ThroneKings = { "ladrigal", "falham", "eldric", "keldaros" };

        /// <summary>Dwóch paladynów korony przy każdym tronie (stolice). Stoją na posterunku przy królu – strażnicy w rozumieniu prawa
        /// (reagują na przestępstwa, atakują królobójcę), ale z mocniejszymi statystykami i własną grafiką. Pojawiają się przy świeżym
        /// zaludnianiu osady (po zabiciu króla też, bo to oni strzegą tronu).</summary>
        void SpawnThronePaladins()
        {
            if (level == null || !level.settlement || level.depth != 0 || level.isEncounter) return;
            foreach (var np in level.pendingNpcs)
            {
                if (Array.IndexOf(ThroneKings, np.npc) < 0) continue;
                for (int i = 0; i < 2; i++)
                {
                    var n = CreateNpc(null, "guard", "human", np.x, np.y, null, null, null, null, true, null);
                    if (n == null) continue;
                    MakePaladin(n);
                    n.home = n.Pos;
                }
            }
        }

        /// <summary>Zamienia strażnika w paladyna: statystyki z ScaledDef(paladin), rola „guard” zostaje (cała logika straży działa), stoi przy swoim posterunku.</summary>
        void MakePaladin(NpcActor n)
        {
            var def = db.Monster("paladin");
            if (def == null) return;
            n.paladin = true; n.role = "guard"; n.generic = true; n.race = "human"; n.dialogue = null; n.outfit = null;
            n.combat = ScaledDef(def);
            n.level = n.combat.level; n.maxHp = n.combat.hp; n.hp = n.maxHp;
            n.wanderRadius = 1;
        }

        internal const string ThoughtThiefId = "thought_thief";
        const string ThoughtThiefKillNight = "thought_thief_last_kill_night";
        bool ThoughtThiefHuntsUnlocked => Var("thought_thief_slain") > 0;
        int NightStartDay => Calendar.AbsDay(state.time) - (Calendar.Hour(state.time) < 5 ? 1 : 0);

        // Przedziały odpowiadają szansom lasów w jednym wspólnym rzucie. Wynik nie zmienia się po wejściu ani wczytaniu gry.
        internal string ThoughtThiefForestForNight(int nightStart)
        {
            if (!ThoughtThiefHuntsUnlocked || (state.vars.TryGetValue(ThoughtThiefKillNight, out int killed) && killed == nightStart))
                return null;
            if (state.roamingThoughtThiefLocation != null) return state.roamingThoughtThiefLocation;

            double roll = new Rng(state.seed + Rng.Hash(ThoughtThiefId) + nightStart * 7919L).NextDouble();
            foreach (var forest in db.locations.Values.Where(l => l.moonSpawns.ContainsKey(ThoughtThiefId)).OrderBy(l => l.id, StringComparer.Ordinal))
            {
                roll -= forest.moonSpawns[ThoughtThiefId].chance;
                if (roll < 0) return forest.id;
            }
            return null;
        }

        bool SpawnWindowOpen(SpawnPoint sp, MonsterDef def)
        {
            // Po odejściu z leża ten sam niebieski smok może wrócić wyłącznie na powierzchni.
            if (def.id == "blue_dragon" && (Var("dragon_peace") > 0 || DragonDefeated("wild_blue_dragon"))) return false;
            // „Pokuta korzenia”: uwolniony Wiedosław nie stoi już w łańcuchach w Kamiennych Ostępach.
            if (def.id == "pokutnik_wiedoslaw" && Var("pokutnik_freed") > 0) return false;
            bool night = Calendar.IsNight(state.time);
            if (def.id == ThoughtThiefId)
                return sp.night ? night && ThoughtThiefForestForNight(NightStartDay) == level.locationId
                    : !ThoughtThiefHuntsUnlocked && Var("names_memory") == 0;
            if ((sp.night || (def.nightOnly && !(def.id == "bies" && level.depth > 0))) && !night) return false;
            if (def.dayOnly && night || def.fullMoonOnly && !(night && Calendar.FullMoon(state.time))) return false;
            // Zadanie „Śmiech nad rozlewiskiem”: dopóki trwa polowanie, topielica wychodzi z wody co noc, a nie tylko w jedną na cztery.
            if (sp.monster == "topielica" && level.locationId == "wiedzmie_torfowiska"
                && state.quests.TryGetValue("sq_topielica", out var huntQuest) && !huntQuest.done && !huntQuest.failed && huntQuest.stage == "hunt") return true;
            if (sp.chance == null) return true;

            // Ta sama noc ma jeden wynik, także po północy i przy kolejnym wejściu na mapę.
            int nightStart = NightStartDay;
            var moonTime = new TimeState { dayOfYearStart = nightStart };
            float chance = Calendar.FullMoon(moonTime) ? sp.chance.fullMoonChance : sp.chance.chance;
            var roll = new Rng(state.seed + Rng.Hash(level.locationId + "|" + sp.monster) + nightStart * 7919L);
            return roll.Chance(chance);
        }

        public const string RisenColossusId = "lanar_colossus_risen";
        public const float RisenColossusChance = 0.07f;   // na każdy punkt lanarskiego strażnika, raz na 10 dni
        public const int RisenColossusWindowDays = 10;

        /// <summary>Po śmierci pierwszego Kolosa Lanarów (flaga colossus_dead) magia ruin czasem budzi następnego:
        /// w miejscu lanarskiego strażnika staje Przebudzony Kolos – najwyżej jeden na poziom. Losowanie jest stałe
        /// w obrębie 10-dniowego okna, więc wychodzenie i wracanie niczego nie zmienia.</summary>
        public bool RisenColossusAt(SpawnPoint sp)
        {
            if (sp == null || sp.monster != "lanar_guardian" || Var("colossus_dead") == 0 || level == null) return false;
            int window = Calendar.AbsDay(state.time) / RisenColossusWindowDays;
            var r = new Rng(state.seed + Rng.Hash(level.locationId + "|" + level.depth + "|colossus|" + sp.id) + window * 7919L);
            return r.Chance(RisenColossusChance);
        }

        void SpawnMapMonsters(LevelState ls, bool missingOnly = false, bool hourly = false)
        {
            bool risenHere = false;
            foreach (var actor in level.actors)
                if (actor is MonsterActor rc && !rc.dead && rc.def.id == RisenColossusId) { risenHere = true; break; }
            var living = new HashSet<int>();
            if (missingOnly)
                foreach (var actor in level.actors)
                    if (actor is MonsterActor m && !m.dead && m.spawnId >= 0) living.Add(m.spawnId);
            foreach (var sp in level.spawns)
            {
                var md = db.Monster(sp.monster);
                if (md == null || !SpawnWindowOpen(sp, md)) continue;
                bool timed = sp.night || md.nightOnly || md.fullMoonOnly || md.dayOnly;
                if (missingOnly && (living.Contains(sp.id) || (!timed && sp.monster != "great_vulture" && !sp.restoreMissing))) continue;
                if (hourly && (!timed || P2.Cheb(new P2(sp.x, sp.y), player.Pos) < 8)) continue;
                if (ls.deadSpawns.Contains(sp.id))
                {
                    if (ls.respawnDay.TryGetValue(sp.id, out var rd) && state.time.day >= rd) { ls.deadSpawns.Remove(sp.id); ls.respawnDay.Remove(sp.id); }
                    else continue;
                }
                string monsterId = sp.monster;
                if (!risenHere && RisenColossusAt(sp)) { monsterId = RisenColossusId; risenHere = true; }
                var m = SpawnMonster(monsterId, sp.x, sp.y, false);
                if (m == null) continue;
                m.spawnId = sp.id;
                if (sp.monster == ThoughtThiefId && sp.night && state.roamingThoughtThiefLocation == null)
                {
                    state.roamingThoughtThiefLocation = level.locationId;
                    Msg("Między drzewami miga purpurowy cień. Gdzieś w lesie jest Złodziej Myśli.", MsgType.Info);
                }
            }
        }

        bool DragonStoryResolved => (Var("dragon_peace") > 0 || Var("dragon_slain") > 0)
            && state.quests.TryGetValue("main", out var main) && !main.failed
            && (main.done || main.stage == "return_key" || main.stage == "gates" || main.stage == "choice");
        static string DragonDefeatedKey(string id) => "dragon_defeated_" + id;

        bool DragonDefeated(string id) => Var(DragonDefeatedKey(id)) > 0
            || U.GetOr(state.pc.killsByType, id) > 0
            || (id == "wild_blue_dragon" && (Var("dragon_slain") > 0 || U.GetOr(state.pc.killsByType, "blue_dragon") > 0));

        bool LandDragonWindow(string id)
        {
            if (!DragonStoryResolved || DragonDefeated(id)) return false;
            if (Var("rare_dead_" + level.locationId + "_" + id) > 0) return false; // zapis sprzed zmiany limitu
            switch (id)
            {
                case "wild_blue_dragon": return Var("dragon_peace") > 0 && Calendar.FullMoon(state.time);
                case "green_dragon": return Calendar.NewMoon(state.time);
                case "white_dragon": return Calendar.IsWinter(state.time);
                case "red_dragon": return Calendar.SeasonGodId(state.time) == "tigarus";
                default: return false;
            }
        }

        bool SeaDragonAvailable => DragonStoryResolved && state.encounter == null && !DragonDefeated("sea_dragon");

        // Jedno losowanie na fazę księżyca lub tydzień sezonu. Odnaleziony smok wraca w następnym
        // odpowiednim oknie, jeśli przeżył spotkanie; jego gatunek nigdy nie odnawia się po śmierci.
        void SpawnRareMonsters(LocationDef ld)
        {
            if (ld?.rareMonsters == null) return;
            foreach (var kv in ld.rareMonsters)
            {
                if (!LandDragonWindow(kv.Key)) continue;
                string foundKey = "dragon_found_" + kv.Key;
                bool present = false;
                foreach (var actor in level.actors)
                    if (actor is MonsterActor m && m.def.id == kv.Key && !m.dead) { present = true; break; }
                if (present) { SetVar(foundKey, 1); continue; }

                int day = Calendar.AbsDay(state.time);
                int window = kv.Key == "green_dragon" ? (day + 1) / Calendar.MoonCycle
                    : kv.Key == "wild_blue_dragon" ? day / Calendar.MoonCycle : day / 7;
                var r = new Rng(state.seed + Rng.Hash(ld.id + "|" + kv.Key) + window * 7919L);
                if ((Var(foundKey) > 0 || r.Chance(kv.Value)) && SpawnRareMonster(kv.Key, r) != null)
                    SetVar(foundKey, 1);
            }
        }

        /// <summary>Stawia rzadką istotę na otwartym polu jak najdalej od wejść na mapę (najwyżej 40 pól).</summary>
        MonsterActor SpawnRareMonster(string id, Rng r)
        {
            var md = db.Monster(id);
            if (md == null || level == null) return null;
            var m = level.map;
            var reachable = MapGenerator.ReachableFrom(level, level.entries["start"]);
            var cands = new List<P2>();
            int best = 0;
            for (int y = 2; y < m.h - 2; y++)
                for (int x = 2; x < m.w - 2; x++)
                {
                    if (!reachable[m.I(x, y)] || level.Blocked(x, y) || level.ActorAt(x, y) != null || level.ObjectAt(x, y) != null || m.G(x, y).water) continue;
                    int d = 999;
                    foreach (var e in level.entries.Values) d = Math.Min(d, P2.Cheb(e, new P2(x, y)));
                    d = Math.Min(d, 40);
                    if (d > best) { best = d; cands.Clear(); }
                    if (d >= best - 4) cands.Add(new P2(x, y));
                }
            if (cands.Count == 0) return null;
            var p = cands[r.Next(cands.Count)];
            var mon = SpawnMonster(id, p.x, p.y, false);
            if (mon != null)
            {
                mon.home = mon.Pos;
                Msg(md.tags.Contains("flying") ? "Nad okolicą przesuwa się ogromny skrzydlaty cień. Gdzieś tu jest " + md.name.ToLower() + "." : "Gdzieś w okolicy jest " + md.name.ToLower() + ".", MsgType.Bad);
            }
            return mon;
        }

        static int BaseNpcHp(string role) => role switch
        {
            "guard" => 70,
            "king" => 120,
            "bandit" or "cultist" => 30,
            _ => 25
        };

        static void RestoreNpcHp(NpcActor npc, SavedActor saved)
        {
            // Dawne zapisy trzymały tylko bieżące PZ. Zachowaj część zdrowia przy zmianie maksimum.
            int savedMaxHp = saved.maxHp > 0 ? saved.maxHp : BaseNpcHp(saved.role ?? npc.role);
            npc.hp = U.Clamp((int)Math.Round(saved.hp * (double)npc.maxHp / savedMaxHp), 1, npc.maxHp);
        }

        public NpcActor CreateNpc(string npcId, string role, string race, int x, int y, string shop, string dialogue, string god, string name, bool generic, string outfit, string gender = null)
        {
            if (!(FindFreeSpotNear(new P2(x, y)) is P2 p)) return null;
            var def = db.Npc(npcId);
            var n = new NpcActor
            {
                uid = NewUid(), npcId = npcId, def = def, role = role ?? def?.role ?? "villager", race = race ?? def?.race ?? "human",
                x = p.x, y = p.y, home = p, faction = Faction.Town, shop = shop ?? def?.shop, dialogue = dialogue ?? def?.dialogue,
                god = god ?? def?.god, generic = generic, outfit = outfit ?? def?.outfit
            };
            // płeć: nazwany – z definicji; zapisany – z zapisu albo (dawne zapisy) z imienia; nowy – wg roli, a imię do płci
            db.races.TryGetValue(n.race, out var nrd);
            n.gender = def != null ? (def.gender == "f" ? "f" : "m")
                : gender == "f" || gender == "m" ? gender
                : !string.IsNullOrEmpty(name) ? Looks.GenderFromName(nrd, name)
                : (rng.Chance(Looks.FemaleChance(n.role)) ? "f" : "m");
            n.name = !string.IsNullOrEmpty(name) ? name : (def != null ? def.name : RandomName(n.race, n.gender));
            n.level = n.role == "guard" ? 6 : n.role == "king" ? 10 : 3;
            n.maxHp = BaseNpcHp(n.role);
            if (n.race == "drimhar")
            {
                n.level += 3;
                n.maxHp += n.role == "guard" ? 75 : 50;
            }
            if (def?.combatLevel > 0) n.level = def.combatLevel;
            if (def?.combatHp > 0) n.maxHp = def.combatHp;
            n.hp = n.maxHp;
            if (n.role == "guard" || n.role == "king") n.wanderRadius = 7;
            if (n.role == "bandit" || n.role == "cultist") { n.faction = Faction.Bandit; n.hostile = true; }
            n.nextTime = now + rng.Next(100);
            level.actors.Add(n);
            return n;
        }

        public string RandomName(string race, string gender)
            => RandomName(rng, race, gender, 0.5);

        internal string RandomName(Rng source, string race, string gender, double surnameChance)
        {
            db.races.TryGetValue(race ?? "human", out var rd);
            bool female = gender == "f";
            var names = female ? rd?.femaleNames : rd?.maleNames;
            if (names == null || names.Count == 0) return female ? "Nieznajoma" : "Nieznajomy";
            string name = source.Pick(names);
            int common = rd.surnames.Count;
            int total = common + rd.inflectedSurnames.Count;
            if (total == 0 || !source.Chance(surnameChance)) return name;
            int index = source.Next(total);
            if (index < common) return name + " " + rd.surnames[index];
            var forms = rd.inflectedSurnames[index - common];
            return name + " " + (female ? forms.female : forms.male);
        }

        public MonsterActor SpawnMonster(string id, int x, int y, bool findFree, bool seekWater = true)
        {
            var md = ScaledDef(db.Monster(id));   // ścigający (łowca, paladyn, inkwizytor) rosną z poziomem postaci
            if (md == null || level == null) return null;
            var p = new P2(x, y);
            if (Swimmer(md))
            {
                var water = FreeWaterNear(md, p);
                if (!water.HasValue) return null;
                p = water.Value;
            }
            else if (id == "topielica" && seekWater && FreeWaterNear(md, p, 8, shallowOnly: true) is P2 water) p = water;
            else if (findFree || level.Blocked(x, y) || level.ActorAt(x, y) != null)
            {
                if (!(FindFreeSpotNear(p) is P2 spot)) return null;
                p = spot;
            }
            var m = new MonsterActor
            {
                uid = NewUid(), def = md, name = md.name, x = p.x, y = p.y, home = p,
                maxHp = md.hp, hp = md.hp, nextTime = now + rng.Next(100),
                faction = md.tags.Contains("undead") ? Faction.Undead : md.ai == "critter" ? Faction.Critter : (md.ai == "neutral" || md.ai == "passive") ? Faction.Neutral : md.tags.Contains("bandit") ? Faction.Bandit : md.tags.Contains("beast") ? Faction.Beast : Faction.Monster
            };
            if (md.id == "drenir" && ArendaRootsAngry && level.locationId == "las_ostatniej_piesni") m.provoked = true;
            level.actors.Add(m);
            return m;
        }

        MonsterActor SpawnSummon(Actor summoner, string id, P2 at)
        {
            if (summoner.dead || level == null || !level.actors.Contains(summoner)) return null;
            var m = SpawnMonster(id, at.x, at.y, true);
            if (m == null) return null;
            m.summoner = summoner;
            if (summoner is MonsterActor arenaFoe && arenaFoe.arena) ArenaAdoptSummon(arenaFoe, m);
            if (summoner == player)
            {
                m.summoned = true;
                m.faction = Faction.Player;
                m.aware = true;
                AddStatus(m, "summoned", 25);
            }
            return m;
        }

        void UpdateTimedMonsters()
        {
            if (level.depth > 0 || level.dark) return;
            var points = new Dictionary<int, SpawnPoint>();
            foreach (var sp in level.spawns) points[sp.id] = sp;
            // Stworzenie widoczne lub bliskie gracza może dokończyć spotkanie.
            level.actors.RemoveAll(a => a is MonsterActor m && !m.dead && points.TryGetValue(m.spawnId, out var sp)
                && !SpawnWindowOpen(sp, m.def) && P2.Cheb(m.Pos, player.Pos) > 8 && !CanSee(m));
            SpawnMapMonsters(CurrentLevelState(), missingOnly: true, hourly: true);
        }

        // -------------------------------------------------- wyjście na mapę świata
        public void LeaveToWorld()
        {
            if (level != null && level.isDeathRealm) return;
            if (db.Location(state.location)?.worldParent != null)
            {
                Msg("Najpierw wróć na powierzchnię wskazanym wyjściem.", MsgType.Bad);
                return;
            }
            if (LeaveScenario()) return;
            OnLeaveJailLocation();
            AbandonRaidIfLeaving(null, -1);
            bool wasEncounter = level != null && level.isEncounter;
            bool wasSeaEncounter = wasEncounter && state.encounter?.sea == true;
            state.encounter = null;
            state.trailAttempt = null;
            state.pc.lastOffensiveSpellElement = null;
            SaveLevelState();
            state.mode = "world";
            level = null;
            if (!wasEncounter) state.worldNode = state.location;
            Msg(wasSeaEncounter ? "Wracasz do rejsu." : wasEncounter ? "Wracasz na szlak." : "Wychodzisz na trakt. Mapa świata przed tobą.", MsgType.System);
            OnLevelChanged?.Invoke();
        }

        // -------------------------------------------------- Ostatnia Podróż
        public void BeginLastJourney()
        {
            if (state.hardcore)
            {
                TriggerGameOver("Twoja wędrówka dobiegła końca. W trybie hardkorowym śmierć jest ostateczna.");
                return;
            }
            SaveLevelState();
            state.encounter = null;
            state.trailAttempt = null;
            var c = state.pc;
            state.mode = "local";
            wards.Clear();
            level = Gen.GenerateDeathRealm(state.seed + state.deaths * 977, c.faith, c.kainerMarks, string.IsNullOrEmpty(c.god) ? null : c.god);
            tempLevelState = new LevelState();
            player.dead = false;
            c.hp = stats.MaxHp;
            player.statuses.Clear();
            realmStart = now;
            PlacePlayer("start");
            foreach (var sp in level.spawns) { var m = SpawnMonster(sp.monster, sp.x, sp.y, true); if (m != null) { m.aware = false; } }
            Msg("Twoja dusza opuszcza ciało. Rozpoczyna się Ostatnia Podróż.", MsgType.Lore);
            var god = db.God(c.god);
            if (god != null) Msg("W oddali jaśnieje światło " + db.GodGen(god.id) + ". Biegnij do niego, zanim dosięgną cię cienie Kainera!", MsgType.Lore);
            else Msg("Nie masz boga, który by cię prowadził. Szukaj słabego światła w mroku – cienie Kainera już węszą.", MsgType.Lore);
            UpdateVisibility();
            OnLevelChanged?.Invoke();
        }

        void CheckDeathRealm()
        {
            var o = level.ObjectAt(player.x, player.y);
            if (o != null && o.kind == "portal") DeathRealmPortal(o);
        }

        void DeathRealmPortal(MapObject o)
        {
            if (!level.isDeathRealm) return;
            Msg("Światło obejmuje twoją duszę. Wracasz do świata żywych.", MsgType.Good);
            Revive(false);
        }

        /// <summary>Wywoływane, gdy cień Kainera dosięgnie duszy gracza.</summary>
        public void DeathRealmCaught()
        {
            var c = state.pc;
            c.kainerMarks++;
            Msg("Lodowate palce zaciskają się na twojej duszy. Kainer naznacza cię swoim Piętnem (" + c.kainerMarks + "/3).", MsgType.Bad);
            if (c.kainerMarks >= 3)
            {
                TriggerGameOver("Trzecie Piętno Kainera. Twoja dusza zostaje przeciągnięta do Wymiaru Umarłych i nigdy nie powróci. Być może pewnego dnia ktoś ujrzy cię znowu – jako cień bez imienia.");
                return;
            }
            Revive(true);
        }

        void Revive(bool marked)
        {
            var c = state.pc;
            string where = state.lastShrine ?? state.location ?? "przylesie";
            level = null;
            AdvanceTimeMinutes(60 * 20);
            int lost = c.gold / (marked ? 5 : 10);
            c.gold -= lost;
            EnterLocation(where, "temple");
            c.hp = Math.Max(1, stats.MaxHp / 2);
            c.energy = stats.MaxEnergy / 2;
            AddStatus(player, "weakened", 400);
            if (lost > 0) Msg("Kapłani, którzy odprawili obrzęd, przyjęli " + lost + " " + db.config.currencyShort + " ofiary.", MsgType.Info);
            Journal(marked ? "Wróciłem z Ostatniej Podróży, lecz Kainer zostawił na mojej duszy znak." : "Wróciłem z Ostatniej Podróży – światło mojego boga wskazało mi drogę.");
        }

        // -------------------------------------------------- walka w drodze
        public void StartEncounterBattle(string biome, Dictionary<string, float> monsters, int count, string name, string kingdom, Dictionary<string, int> must = null, bool sea = false, bool alerted = false)
        {
            // skład: najpierw gwarantowani (np. łucznik bandy), potem losowani; strzelcy stają za walczącymi wręcz
            var ids = new List<string>();
            if (must != null) foreach (var kv in must) for (int i = 0; i < kv.Value; i++) ids.Add(kv.Key);
            while (ids.Count < count) { string mid = rng.Weighted(monsters); if (mid == null) break; ids.Add(mid); }
            if (ids.Contains("sea_dragon") && (!sea || !SeaDragonAvailable)) return;
            BeginEncounter(new EncounterSave { biome = biome, name = name, kingdom = kingdom, sea = sea, alerted = alerted, monsters = ids });
        }

        /// <summary>Mapa walki w drodze (na morzu – pokład statku otoczony głęboką wodą) i przeciwnicy. Skład trafia do zapisu,
        /// więc wczytanie gry w trakcie walki zaczyna ją od nowa z tymi samymi przeciwnikami.</summary>
        void BeginEncounter(EncounterSave encounter, P2? savedPosition = null)
        {
            SaveLevelState();
            state.mode = "local";
            wards.Clear();
            long seed = state.seed + state.time.day * 13 + state.time.minute;
            bool winter = Calendar.IsWinter(state.time);
            var climateLocation = TravelClimateLocation();
            level = encounter.sea ? Gen.GenerateShipDeck(seed, winter, climateLocation)
                : Gen.GenerateEncounter(encounter.biome ?? "plains", seed, winter, climateLocation);
            level.name = encounter.name ?? "Walka w drodze";
            tempLevelState = new LevelState();
            state.encounter = encounter;
            PlacePlayer("start");
            if (!encounter.sea) ApplyPendingWristInjury();
            if (encounter.lootAfterVictory != null)
            {
                level.items.AddRange(encounter.lootAfterVictory);
                if (savedPosition is P2 p && level.map.In(p) && !level.Blocked(p.x, p.y))
                {
                    player.x = p.x;
                    player.y = p.y;
                }
            }
            else if (encounter.sea) PlaceDeckEnemies(encounter.monsters);
            else PlaceRoadEnemies(encounter.monsters, new Rng(seed + 2971), encounter.alerted);
            PlaceCompanion();
            UpdateVisibility();
            if (encounter.lootAfterVictory == null)
                Msg(level.name + (encounter.sea ? "! Użyj luku na rufie, by uciec ze starcia i wrócić do rejsu."
                    : "! Walcz albo spróbuj uciec drogą po przeciwnej stronie mapy."), MsgType.Bad);
            OnLevelChanged?.Invoke();
        }

        P2 SeaDragonLootPosition(P2 from)
        {
            var map = level.map;
            var reachable = MapGenerator.ReachableFrom(level, player.Pos);
            var closest = player.Pos;
            float distance = P2.Dist(from, closest);
            for (int y = 0; y < map.h; y++)
                for (int x = 0; x < map.w; x++)
                {
                    if (!reachable[map.I(x, y)] || map.GId(x, y) != "dock" || level.Blocked(x, y)) continue;
                    var p = new P2(x, y);
                    float d = P2.Dist(from, p);
                    if (d >= distance) continue;
                    closest = p;
                    distance = d;
                }
            return closest;
        }

        void PlaceDeckEnemies(List<string> ids)
        {
            var center = level.entries["enemies"];
            foreach (var id in ids)
            {
                var def = db.Monster(id);
                var p = Swimmer(def) ? level.entries["water"] : center;
                int back = def != null && def.ranged > 1 ? 3 : 0;
                var m = SpawnMonster(id, p.x + back + rng.Range(-3, 3), p.y + rng.Range(-3, 3), true);
                if (m != null) { m.aware = true; m.lastSeen = player.Pos; }
            }
        }

        void PlaceRoadEnemies(List<string> ids, Rng placement, bool alerted)
        {
            var map = level.map;
            var reachable = MapGenerator.ReachableFrom(level, player.Pos);
            int side = placement.Chance(0.5) ? -1 : 1;
            int centerY = level.entries["road_exit"].y;
            var stations = new[] {
                new P2(map.w / 3, centerY + 5 * side),          // zwiad od strony wejścia
                new P2(map.w - 7, centerY - side),              // osłona wyjścia
                new P2(map.w / 2, centerY - 8 * side),          // druga flanka
                new P2(map.w * 2 / 3, centerY + 7 * side),
                new P2(map.w / 2 - 3, centerY - 3 * side),
            };
            int meleeSlot = 0, rangedSlot = 0;
            foreach (var id in ids)
            {
                var def = db.Monster(id);
                bool guard = false;
                P2 station;
                if (ids.Count == 1) station = new P2(map.w * 2 / 3, centerY + 2 * side);
                else if (def != null && def.ranged > 1)
                {
                    int flank = rangedSlot % 2 == 0 ? side : -side;
                    station = new P2(map.w * 3 / 4, centerY + flank * (3 + rangedSlot / 2));
                    rangedSlot++;
                }
                else
                {
                    int slot = meleeSlot++ % stations.Length;
                    station = stations[slot];
                    guard = slot == 1;
                }
                station.x += guard ? placement.Range(-1, 1) : placement.Range(-2, 2);
                station.y += placement.Range(-1, 1);
                var spawn = RoadEnemySpot(station, reachable);
                if (!spawn.HasValue) continue;
                var m = SpawnMonster(id, spawn.Value.x, spawn.Value.y, false);
                if (m == null) continue;
                m.aware = alerted;
                m.lastSeen = alerted ? player.Pos : m.Pos;
                int patrolY = guard ? centerY + 4 * side : centerY - Math.Sign(station.y - centerY) * 3;
                m.roadPatrol = RoadEnemySpot(new P2(station.x + 2, patrolY), reachable);
                m.patrolOutbound = true;
            }
        }

        P2? RoadEnemySpot(P2 near, bool[] reachable)
        {
            var map = level.map;
            P2? best = null;
            float distance = float.MaxValue;
            for (int y = 2; y < map.h - 2; y++)
                for (int x = 10; x < map.w - 4; x++)
                {
                    var p = new P2(x, y);
                    float d = P2.Dist(p, near);
                    if (d >= distance || !reachable[map.I(x, y)] || level.Blocked(x, y) || level.ObjectAt(x, y) != null
                        || level.ActorAt(x, y) != null || map.G(x, y).water) continue;
                    best = p;
                    distance = d;
                }
            return best;
        }

        /// <summary>Gra zapisana w trakcie walki w drodze: walka zaczyna się od nowa z tym samym składem.</summary>
        void ResumeEncounter()
        {
            var e = state.encounter;
            if (e == null || e.monsters == null || e.monsters.Count == 0) { state.encounter = null; return; }
            if (e.monsters.Contains("sea_dragon"))
            {
                if (!DragonStoryResolved || (DragonDefeated("sea_dragon") && e.lootAfterVictory == null))
                {
                    state.encounter = null;
                    state.mode = "world";
                    level = null;
                    OnLevelChanged?.Invoke();
                    return;
                }
            }
            BeginEncounter(e, new P2(state.px, state.py));
        }

        /// <summary>Thadwen: dzień po odetkaniu kaskady suche tarasy po wschodniej stronie koryta zielenieją (zadanie „Kaskada Thadwen”).</summary>
        void ApplyThadwenFields()
        {
            UpdateCascadeVisuals();
            if (level == null || state.location != "wyspa_thadwen" || level.depth != 0 || Var("thadwen_irrigated") <= 0 || DaysSince("thadwen_irrigated") < 1) return;
            MapObject sl = null;
            foreach (var o in level.objects) if (o.data2 == "cas_gate_s") { sl = o; break; }
            if (sl == null) return;
            var m = level.map;
            for (int k = -3; k <= 6; k++)
                for (int t = 1; t <= 5; t++)
                {
                    int x = sl.x + t, y = sl.y + k;
                    if (!m.In(x, y) || m.GId(x, y) != "dry_grass" || !ThadwenDry(x, y)) continue;
                    m.SetG(x, y, t % 2 == 1 ? "farmland" : "grass_lush");
                }
        }

        /// <summary>Wygląd kaskady wg stanu zastawek: woda w korycie, zamulona środkowa, otwarte/zamknięte zastawki.</summary>
        public void UpdateCascadeVisuals()
        {
            if (level == null || state == null || state.location != "wyspa_thadwen" || level.depth != 0) return;
            bool done = Var("thadwen_irrigated") > 0;
            bool gOpen = done || Var("cas_g") != 1, sClean = done || Var("cas_s") == 1, dOpen = done || Var("cas_d") != 1;
            foreach (var o in level.objects)
            {
                if (o.data2 == null || !o.data2.StartsWith("cas_")) continue;
                switch (o.data2)
                {
                    case "cas_seg0": o.sprite = "channel_water"; break;
                    case "cas_seg1": o.sprite = gOpen ? "channel_water" : "channel_dry"; break;
                    case "cas_seg2": o.sprite = gOpen && sClean ? "channel_water" : "channel_dry"; break;
                    case "cas_seg3": o.sprite = gOpen && sClean && dOpen ? "channel_water" : "channel_dry"; break;
                    case "cas_gate_g": o.sprite = gOpen ? "sluice_open" : "sluice_closed"; break;
                    case "cas_gate_s": o.sprite = sClean ? "sluice_open" : "sluice_jam"; break;
                    case "cas_gate_d": o.sprite = dOpen ? "sluice_open" : "sluice_closed"; break;
                }
            }
        }

        bool ThadwenDry(int x, int y)
        {
            var m = level.map;
            string g = m.GId(x, y);
            if (g != "sand" && g != "grass" && g != "dry_grass" && g != "dirt" && g != "farmland" && g != "grass_lush") return false;
            if (m.HasF(x, y) || m.G(x, y).indoor || level.ObjectAt(x, y) != null || level.ActorAt(x, y) != null) return false;
            foreach (var e in level.entries.Values) if (e.x == x && e.y == y) return false;
            return true;
        }
    }
}
