// Arthalion RPG - lokacje, poziomy lochów, zapis stanu poziomów, potwory, Ostatnia Podróż (śmierć).
using System;
using System.Collections.Generic;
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
            bool back = edgeReturning; edgeReturning = false; edgeReturn = null;
            state.mode = "local";
            state.location = locId;
            state.worldNode = locId;
            state.depth = 0;
            var ls = Loc(locId);
            bool first = !ls.visited;
            ls.discovered = true; ls.visited = true; if (!back) ls.visitCount++;
            if (Var("wanted_pass_" + locId) > 0) SetVar("wanted_pass_" + locId, 0);
            LoadLevel(locId, 0, entry);
            if (first)
            {
                int xp = 10 + ld.danger * 10;
                if (ld.type != "wild" || ld.danger > 0) GainXp(xp, "odkrycie: " + ld.name);
                if (!string.IsNullOrEmpty(ld.onEnter)) RunScript(ld.onEnter, null);
                if (!string.IsNullOrEmpty(ld.desc)) Msg(ld.desc, MsgType.Lore);
            }
            Msg(back ? "Zawracasz – " + ld.name + "." : "Przybywasz: " + ld.name + ".", MsgType.System);
            if (ld.kingdom != null && Var("wanted_" + ld.kingdom) > 0 && level.settlement)
                Msg("Jesteś tu {g:poszukiwany|poszukiwana}! Strażnik, który cię zobaczy, każe ci się zatrzymać – grzywna, areszt albo walka.", MsgType.Bad);
            OnReachHook(locId);
            OnLevelChanged?.Invoke();
            return true;
        }

        public void ChangeDepth(int newDepth, string entry)
        {
            var ld = db.Location(state.location);
            if (ld == null) return;
            if (newDepth > 0 && ld.dungeon == null) return;
            if (newDepth > 0 && ld.dungeon != null && !string.IsNullOrEmpty(ld.dungeon.reqFlag) && Var(ld.dungeon.reqFlag) == 0)
            { Msg(db.Text("locked_dungeon_" + ld.id, "Przejście jest zablokowane."), MsgType.Bad); return; }
            if (newDepth > (ld.dungeon?.levels ?? 0)) return;
            SaveLevelState();
            state.depth = newDepth;
            LoadLevel(state.location, newDepth, entry);
            if (newDepth > 0) Msg("Schodzisz głębiej: " + (ld.dungeon.name ?? ld.name) + " – poziom " + newDepth + ".", MsgType.System);
            else Msg("Wracasz na powierzchnię.", MsgType.System);
            OnLevelChanged?.Invoke();
        }

        long LevelSeed(string locId, int depth) => state.seed * 7919 + Rng.Hash(locId) * 31 + depth * 104729;

        public void LoadLevel(string locId, int depth, string entry)
        {
            var ld = db.Location(locId);
            tempLevelState = null;
            wards.Clear();
            level = Gen.Generate(ld, depth, LevelSeed(locId, depth), Calendar.IsWinter(state.time));
            var ls = CurrentLevelState();
            scen = null;
            ApplyLevelState(ls);
            ApplyHouse();
            if (locId == "las_ostatniej_piesni" && Var("arenda_tiara_decided") > 0)
                foreach (var o in level.objects)
                    if (o.kind == "chest" && o.items.RemoveAll(s => s.id == "stone_tiara") > 0) SaveObjectState(o);
            ApplyJailToLevel();
            PopulateLevel(ls, ld);
            ApplyFestival();
            ApplyArendaGrove();
            ApplyThadwenFields();
            PlacePlayer(entry);
            EnsureDuelChampion();
            ls.lastVisitDay = state.time.day;
            UpdateVisibility();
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

        public P2 FreeSpotNear(P2 p)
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
                        return new P2(x, y);
                    }
            return p;
        }

        void ApplyLevelState(LevelState ls)
        {
            foreach (var o in level.objects)
            {
                if (!ls.objects.TryGetValue(o.id, out var so)) continue;
                bool genLocked = o.locked;
                o.open = so.open; o.used = so.used; o.regrowDay = so.regrowDay;
                if (o.kind == "chest" || o.kind == "corpse") { o.items = new List<ItemStack>(); foreach (var it in so.items) o.items.Add(it.Clone()); }
                if (o.kind == "chest" && so.open) o.locked = false;
                if (o.kind == "chest" && o.data2 == "owned" && o.open && o.regrowDay >= 0 && state.time.day >= o.regrowDay) RestockContainer(o, genLocked);
                if ((o.kind == "plant" || o.kind == "mine") && o.used && o.regrowDay >= 0 && state.time.day >= o.regrowDay) { o.used = false; o.regrowDay = -1; }
                if (o.kind == "trap") RespawnOrHideTrap(o, ls);
            }
            level.items.Clear();
            for (int i = 0; i < ls.groundItems.Count && i < ls.groundX.Count; i++)
                level.items.Add(new GroundItem { x = ls.groundX[i], y = ls.groundY[i], stack = ls.groundItems[i].Clone(), day = i < ls.groundDay.Count ? ls.groundDay[i] : state.time.day });
            ExpireGroundItems();
            if (!string.IsNullOrEmpty(ls.explored)) DecodeExplored(ls.explored, level.map.explored);
        }

        public void SaveObjectState(MapObject o)
        {
            if (level == null) return;
            var ls = CurrentLevelState();
            var so = new SavedObject { id = o.id, open = o.open, used = o.used, regrowDay = o.regrowDay };
            foreach (var it in o.items) so.items.Add(it.Clone());
            ls.objects[o.id] = so;
        }

        public void SaveLevelState()
        {
            if (level == null || level.isEncounter || level.isDeathRealm) return;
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
                    if (m.summoned) continue;
                    ls.actors.Add(new SavedActor { kind = "monster", def = m.def.id, x = m.x, y = m.y, hp = m.hp, spawn = m.spawnId, homeX = m.home.x, homeY = m.home.y, provoked = m.provoked, duelChampion = m.duelChampion });
                }
                else if (a is NpcActor n)
                {
                    ls.actors.Add(new SavedActor { kind = "npc", def = n.npcId, x = n.x, y = n.y, hp = n.hp, hostile = n.hostile, role = n.role, npc = n.npcId, name = n.name, shop = n.shop, dialogue = n.dialogue, god = n.god, race = n.race, gender = n.gender, homeX = n.home.x, homeY = n.home.y, generic = n.generic, outfit = n.outfit });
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

        /// <summary>Śmierć nazwanej postaci z ręki gracza: dzień śmierci, przedmioty fabularne z ciała, wpis w dzienniku,
        /// porażka zadań, których była zleceniodawcą lub miejscem rozliczenia.</summary>
        void OnNamedNpcKilled(NpcActor n)
        {
            SetVar("dead_day_" + n.npcId, state.time.day + 1);
            var def = db.Npc(n.npcId);
            if (def != null)
            {
                foreach (var dd in def.deathDrops)
                    if (db.Item(dd.item) != null && CheckCond(dd.cond)) DropItem(n.x, n.y, new ItemStack(dd.item, 1));
                if (!string.IsNullOrEmpty(def.deathJournal)) { Journal(def.deathJournal); Msg(def.deathJournal, MsgType.Quest); }
            }
            foreach (var q in db.quests.Values)
            {
                if (q.npcs == null || !q.npcs.Contains(n.npcId)) continue;
                if (!state.quests.TryGetValue(q.id, out var qs) || qs.done || qs.failed) continue;
                FailQuest(q.id);
                Msg("Zadanie przepadło – " + n.name + " nie żyje.", MsgType.Bad);
                Journal("„" + q.name + "”: " + n.name + " nie żyje, więc zadanie przepadło.");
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

        void PopulateLevel(LevelState ls, LocationDef ld)
        {
            bool restore = ls.actorsSaved && state.time.day - ls.lastVisitDay < 3 && !level.isEncounter;
            var dyingNpcs = new HashSet<string>();
            if (restore)
            {
                foreach (var sa in ls.actors)
                {
                    if (sa.kind == "monster")
                    {
                        var m = SpawnMonster(sa.def, sa.x, sa.y, false);
                        if (m == null) continue;
                        m.hp = Math.Max(1, sa.hp); m.spawnId = sa.spawn; m.home = new P2(sa.homeX, sa.homeY);
                        m.provoked = sa.provoked; m.duelChampion = sa.duelChampion;
                        if (m.duelChampion) m.name = "Harek, czempion Skadry";
                    }
                    else if (sa.kind == "npc")
                    {
                        if (!sa.generic && !CanPlaceNamedNpc(sa.npc, ld)) continue;
                        var n = CreateNpc(sa.npc, sa.role, sa.race, sa.x, sa.y, sa.shop, sa.dialogue, sa.god, sa.name, sa.generic, sa.outfit, sa.gender);
                        n.hostile = sa.hostile; n.home = new P2(sa.homeX, sa.homeY); n.hp = Math.Max(1, sa.hp);
                    }
                }
                // postacie dopisane do osady po zapisie (nowe zadania) – w dawnych zapisach stan mieszkańców ich nie znał
                var present = new HashSet<string>();
                foreach (var a in level.actors) if (a is NpcActor pn && !string.IsNullOrEmpty(pn.npcId)) present.Add(pn.npcId);
                foreach (var np in level.pendingNpcs)
                {
                    if (string.IsNullOrEmpty(np.npc) || present.Contains(np.npc)) continue;
                    if (!string.IsNullOrEmpty(np.reqVar) && Var(np.reqVar) == 0) continue;
                    if (CanPlaceNamedNpc(np.npc, ld)) { CreateNpc(np.npc, np.role, np.race, np.x, np.y, np.shop, np.dialogue, np.god, np.name, false, np.outfit); present.Add(np.npc); }
                    else { var su = SuccessorFor(np.npc, ld); if (su != null && !present.Contains(su)) { CreateNpc(su, null, null, np.x, np.y, null, null, null, null, false, null); present.Add(su); } }
                }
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
            // potwory z punktów narodzin
            bool night = Calendar.IsNight(state.time);
            foreach (var sp in level.spawns)
            {
                if (ls.deadSpawns.Contains(sp.id))
                {
                    if (ls.respawnDay.TryGetValue(sp.id, out var rd) && state.time.day >= rd) { ls.deadSpawns.Remove(sp.id); ls.respawnDay.Remove(sp.id); }
                    else continue;
                }
                var md = db.Monster(sp.monster);
                if (md == null) continue;
                if (md.nightOnly && !night) continue;
                if (md.dayOnly && night) continue;
                if (md.fullMoonOnly && !(night && Calendar.FullMoon(state.time))) continue;
                var m = SpawnMonster(sp.monster, sp.x, sp.y, false);
                if (m != null) m.spawnId = sp.id;
            }
        }

        public NpcActor CreateNpc(string npcId, string role, string race, int x, int y, string shop, string dialogue, string god, string name, bool generic, string outfit, string gender = null)
        {
            var def = db.Npc(npcId);
            var n = new NpcActor
            {
                uid = NewUid(), npcId = npcId, def = def, role = role ?? def?.role ?? "villager", race = race ?? def?.race ?? "human",
                x = x, y = y, home = new P2(x, y), faction = Faction.Town, shop = shop ?? def?.shop, dialogue = dialogue ?? def?.dialogue,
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
            n.maxHp = n.hp = n.role == "guard" ? 70 : n.role == "king" ? 120 : 25;
            if (n.role == "guard" || n.role == "king") n.wanderRadius = 7;
            if (n.role == "bandit" || n.role == "cultist") { n.faction = Faction.Bandit; n.hostile = true; n.maxHp = n.hp = 30; }
            n.nextTime = now + rng.Next(100);
            level.actors.Add(n);
            return n;
        }

        public string RandomName(string race, string gender)
        {
            if (!db.races.TryGetValue(race ?? "human", out var rd)) rd = null;
            var list = rd == null ? null : (gender == "f" ? rd.femaleNames : rd.maleNames);
            if (list == null || list.Count == 0) return "Nieznajomy";
            string n = rng.Pick(list);
            if (rd.surnames.Count > 0 && rng.Chance(0.5)) n += " " + rng.Pick(rd.surnames);
            return n;
        }

        public MonsterActor SpawnMonster(string id, int x, int y, bool findFree)
        {
            var md = db.Monster(id);
            if (md == null || level == null) return null;
            var p = new P2(x, y);
            if (findFree || level.Blocked(x, y) || level.ActorAt(x, y) != null) p = FreeSpotNear(p);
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

        void SpawnNightCreatures()
        {
            if (!Calendar.IsNight(state.time)) return;
            int h = Calendar.Hour(state.time);
            if (h != 21 && h != 22) return;
            if (level.depth > 0 || level.dark) return;
            var ls = CurrentLevelState();
            foreach (var sp in level.spawns)
            {
                if (!sp.night) continue;
                if (ls.deadSpawns.Contains(sp.id)) continue;
                bool exists = false;
                foreach (var a in level.actors) if (a is MonsterActor m && m.spawnId == sp.id && !m.dead) exists = true;
                if (exists) continue;
                var md = db.Monster(sp.monster);
                if (md == null) continue;
                if (md.fullMoonOnly && !Calendar.FullMoon(state.time)) continue;
                if (P2.Cheb(new P2(sp.x, sp.y), player.Pos) < 8) continue;
                var mm = SpawnMonster(sp.monster, sp.x, sp.y, true);
                if (mm != null) mm.spawnId = sp.id;
            }
        }

        // -------------------------------------------------- wyjście na mapę świata
        public void LeaveToWorld()
        {
            if (level != null && level.isDeathRealm) return;
            if (LeaveScenario()) return;
            OnLeaveJailLocation();
            bool wasEncounter = level != null && level.isEncounter;
            SaveLevelState();
            state.mode = "world";
            level = null;
            if (!wasEncounter) state.worldNode = state.location;
            Msg(wasEncounter ? "Wracasz na szlak." : "Wychodzisz na trakt. Mapa świata przed tobą.", MsgType.System);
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
        public void StartEncounterBattle(string biome, Dictionary<string, float> monsters, int count, string name, string kingdom, Dictionary<string, int> must = null)
        {
            SaveLevelState();
            state.mode = "local";
            wards.Clear();
            level = Gen.GenerateEncounter(biome, state.seed + state.time.day * 13 + state.time.minute, Calendar.IsWinter(state.time));
            level.name = name;
            tempLevelState = new LevelState();
            PlacePlayer("start");
            var center = level.entries.TryGetValue("enemies", out var ec) ? ec : new P2(level.map.w / 2, level.map.h / 2);
            // skład: najpierw gwarantowani (np. łucznik bandy), potem losowani; strzelcy stają za walczącymi wręcz
            var ids = new List<string>();
            if (must != null) foreach (var kv in must) for (int i = 0; i < kv.Value; i++) ids.Add(kv.Key);
            while (ids.Count < count) { string mid = rng.Weighted(monsters); if (mid == null) break; ids.Add(mid); }
            int bx = Math.Sign(center.x - player.x), by = Math.Sign(center.y - player.y);
            foreach (var mid in ids)
            {
                var md = db.Monster(mid);
                int back = md != null && md.ranged > 1 ? 3 : 0;
                int sx = U.Clamp(center.x + bx * back + rng.Range(-3, 3), 1, level.map.w - 2), sy = U.Clamp(center.y + by * back + rng.Range(-3, 3), 1, level.map.h - 2);
                var m = SpawnMonster(mid, sx, sy, true);
                if (m != null) { m.aware = true; m.lastSeen = player.Pos; }
            }
            UpdateVisibility();
            Msg(name + "! Musisz walczyć albo uciec krawędzią mapy.", MsgType.Bad);
            OnLevelChanged?.Invoke();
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
