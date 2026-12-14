// Arthalion RPG - akcje gracza: ruch, interakcje, ekwipunek, odpoczynek, modlitwa, rozwój postaci.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public List<P2> autoPath;
        public P2? lastExitDir;      // kierunek wyjścia krawędzią – mapa świata podpowiada miejsce w tę stronę

        // -------------------------------------------------- ruch
        public bool TryMove(int dx, int dy)
        {
            if (!PlayerCanAct) return false;
            var np = new P2(player.x + dx, player.y + dy);
            if (ArenaMoveBlocked(np)) return false;
            if (dx != 0) player.flipX = dx < 0;
            var a = level.ActorAt(np.x, np.y);
            if (a == null && IsDummyAt(np)) return StrikeDummy(np);   // wejście w manekin = cios (jak we wroga)
            if (a != null && IsPotentiallyHostileToPlayer(a))
            {
                if (ArenaForbids(stats.RangedWeapon ? "ranged" : "melee") is string arenaRule) { Msg(arenaRule, MsgType.Bad); return false; }
                if (stats.RangedWeapon) { RangedCloseAttack(a); return true; }
                Attack(player, a);
                BreakStealth();
                EndPlayerAction(100);
                return true;
            }
            if (SpendRootedMove()) return false;
            if (!level.map.In(np) && TooHeavyToMove()) return false;
            if (!level.map.In(np)) { lastExitDir = new P2(dx, dy); TryLeaveByEdge(); if (state.mode != "world") lastExitDir = null; return false; }
            if (a != null)
            {
                if (a is NpcActor n)
                {
                    // wejście na mieszkańca nie zaczyna rozmowy (to robi kliknięcie) – zwykli przechodnie ustępują miejsca
                    if (CanSwapWith(n, dx, dy))
                    {
                        if (WarnKnownTrap(np) || TooHeavyToMove()) return false;
                        if (rng.Chance(0.25)) Msg(n.name + " ustępuje ci drogi.", MsgType.Info);
                        return SwapWithActor(n, np);
                    }
                    Msg(n.name + " stoi ci na drodze. Kliknij, aby porozmawiać.", MsgType.Info);
                    return false;
                }
                if (a is MonsterActor m2)
                {
                    if (m2.role == "escort") { Msg(m2.name + " zajmuje drogę – nie przejdziesz przez wóz, obejdź go.", MsgType.Info); return false; }
                    if (m2.summoned) return !level.BlocksDiagonalStep(player.x, player.y, np.x, np.y)
                        && !WarnKnownTrap(np) && !TooHeavyToMove() && SwapWithActor(m2, np);
                    Msg(m2.def.name + (CanAddress(m2) ? " stoi ci na drodze. Kliknij, aby porozmawiać." : " stoi ci na drodze. (Shift + kierunek, aby zaatakować)"), MsgType.Info);
                    return false;
                }
                return false;
            }
            var o = level.ObjectAt(np.x, np.y);
            if (o != null)
            {
                if (o.kind == "door" && !o.open)
                {
                    if (o.locked)
                    {
                        if (CountItem("lockpick") > 0 && TryLockpick(o)) { }
                        else if (o.data2 == "cell" && InJailNow) { ForceCellDoor(o); return false; }   // bez wytrycha: wyważenie kraty (Siła)
                        else { Msg("Drzwi są zamknięte na klucz.", MsgType.Info); return false; }
                    }
                    o.open = true; Msg("Otwierasz drzwi.", MsgType.Info);
                    EndPlayerAction(100);
                    return true;
                }
                // otwarte drzwi są przejściem – wcześniej wejście w nie ponownie je zamykało (nie dało się przejść)
                if (IsOwnedContainer(o) && !player.Has("stealth"))
                {
                    Msg(o.name + " – cudza własność. Przeszukasz ją, skradając się (X), albo z menu pod PPM (to kradzież).", MsgType.Info);
                    return false;
                }
                if (o.blocks && !(o.kind == "door" && o.open))
                {
                    if (o.kind != "chest") Interact(o);
                    return false;
                }
            }
            bool lava = level.Blocked(np.x, np.y) && HazardEnterable(np.x, np.y);
            if (level.Blocked(np.x, np.y) && !lava)
            {
                return false;
            }
            if (level.BlocksDiagonalStep(player.x, player.y, np.x, np.y)) return false;
            if (WarnKnownTrap(np)) return false;
            if (lava && WarnHazard(np)) return false;
            if (TooHeavyToMove()) return false;
            var from = player.Pos;
            player.x = np.x; player.y = np.y;
            if (lava) HazardEnter(player);
            float cost = level.map.MoveCost(np.x, np.y);
            if (player.Has("stealth")) { cost *= 1.3f; PracticeStealth(); }
            FinishPlayerStep((int)(100 * cost), from);
            return true;
        }

        bool SwapWithActor(Actor actor, P2 destination)
        {
            var from = player.Pos;
            actor.x = player.x; actor.y = player.y;
            player.x = destination.x; player.y = destination.y;
            TriggerTrap(level.ObjectAt(actor.x, actor.y), actor);
            FinishPlayerStep(100, from);
            return true;
        }

        void FinishPlayerStep(int cost, P2 from)
        {
            if (player.dead) return;
            TriggerTrap(level.ObjectAt(player.x, player.y), player);
            if (player.dead) return;
            RecordTrailStep(from);
            EndPlayerAction(cost);
            AfterStep();
        }

        bool SpendRootedMove()
        {
            if (!player.Has("root")) return false;
            Fx("text", player.Pos, player.Pos, "unieruchomienie", "#c8dba4");
            EndPlayerAction(100);
            return true;
        }

        public void AttackDirection(int dx, int dy)
        {
            if (!PlayerCanAct) return;
            var a = level.ActorAt(player.x + dx, player.y + dy);
            if (a == null) { StrikeDummy(new P2(player.x + dx, player.y + dy)); return; }
            if (ArenaForbids(stats.RangedWeapon ? "ranged" : "melee") is string arenaRule) { Msg(arenaRule, MsgType.Bad); return; }
            if (stats.RangedWeapon) { RangedCloseAttack(a); return; }
            if (a is NpcActor n && !n.hostile)
            {
                Attack(player, a);
                EndPlayerAction(100);
                return;
            }
            Attack(player, a);
            BreakStealth();
            EndPlayerAction(100);
        }

        void AfterStep()
        {
            if (player.dead) return;
            var o = level.ObjectAt(player.x, player.y);
            if (o != null)
            {
                switch (o.kind)
                {
                    case "exit": Msg("Wyjście: " + (o.name ?? "na mapę świata") + ". Naciśnij E lub kliknij, aby wyjść.", MsgType.Info); break;
                    case "stairs_down": Msg(level.StairLabel(o) + ". (E – zejdź)", MsgType.Info); break;
                    case "stairs_up": Msg(level.StairLabel(o) + ". (E – wejdź)", MsgType.Info); break;
                    case "portal": Interact(o); break;
                }
            }
            foreach (var gi in level.items)
                if (gi.x == player.x && gi.y == player.y) { Msg("Leży tu: " + StackName(gi.stack) + ". (G – podnieś)", MsgType.Loot); break; }
            // automatyczne podnoszenie złota
            foreach (var gi in level.items.ToArray())
                if (gi.x == player.x && gi.y == player.y && gi.stack.id == "gold") { state.pc.gold += gi.stack.count; Msg("Zbierasz " + gi.stack.count + " " + db.config.currencyShort + ".", MsgType.Loot); level.items.Remove(gi); }
            if (level.isDeathRealm) CheckDeathRealm();
        }

        public void TryLeaveByEdge()
        {
            if (level == null || level.isDeathRealm || level.depth > 0) return;
            if (level.entries.TryGetValue("road_exit", out var exit)
                && (player.x != exit.x || Math.Abs(player.y - exit.y) > Level.RoadExitHalfWidth))
            {
                Msg("Wyjście prowadzi drogą przy prawej krawędzi, na środku mapy.", MsgType.Bad);
                return;
            }
            if (InCombat && !level.isEncounter) { Msg("Nie uciekniesz w trakcie walki – wrogowie są zbyt blisko.", MsgType.Bad); return; }
            // wnętrze bez węzła na mapie świata (Amfiteatr, Gaj Druidów): krok za krawędź z pola wyjścia prowadzi tym wyjściem
            if (db.Location(state.location)?.worldParent != null && level.ObjectAt(player.x, player.y) is MapObject way && way.kind == "exit" && !string.IsNullOrEmpty(way.data))
            {
                Interact(way);
                return;
            }
            var er = level.isEncounter ? null : new EdgeReturnInfo { loc = state.location, pos = player.Pos };
            LeaveToWorld();
            if (er != null && state.mode == "world") { edgeReturn = er; Msg("Esc – wracasz na skraj: " + LocName(er.loc) + ".", MsgType.Info); }
        }

        public string StackName(ItemStack s)
        {
            var d = db.Item(s.id);
            string n = d != null ? d.name : s.id;
            if (s.id == "gold") return Money(s.count);
            return s.count > 1 ? n + " ×" + s.count : n;
        }

        public void Wait()
        {
            if (!PlayerCanAct) return;
            playerWaiting = true;
            try { EndPlayerAction(100); } finally { playerWaiting = false; }
        }

        /// <summary>Automatyczny ruch do celu (klik myszą). Zwraca false gdy brak drogi.</summary>
        public bool SetAutoPath(P2 target)
        {
            if (!PlayerCanAct) return false;
            var path = PathFinder.Find(level, player.Pos, target, 6000, true, true, KnownTrapCells());
            if (path == null || path.Count == 0) { autoPath = null; return false; }
            autoPath = path;
            return true;
        }

        /// <summary>Nauka skradania tylko przy realnym ryzyku: nieświadomy wróg blisko, z linią wzroku.
        /// Każdy wróg daje ograniczoną liczbę „lekcji”, więc krążenie wokół jednego potwora też się nie opłaca.</summary>
        void PracticeStealth()
        {
            if (level == null) return;
            MonsterActor best = null; int bd = 99;
            foreach (var a in level.actors)
            {
                if (!(a is MonsterActor m) || m.dead || m.aware || m.summoned) continue;
                if (!IsPotentiallyHostileToPlayer(m)) continue;
                if (m.stealthPractice >= 12) continue;
                int d = P2.Cheb(m.Pos, player.Pos);
                if (d > 8 || d >= bd) continue;
                if (!Fov.LineOfSight(level, m.Pos, player.Pos)) continue;
                best = m; bd = d;
            }
            if (best == null) return;
            best.stealthPractice++;
            TrainSkill("stealth", bd <= 3 ? 0.3f : 0.18f, FoeDifficulty(best));
        }

        /// <summary>Czy zwykły mieszkaniec ustąpi miejsca (zamiana pól). Kupcy, kapłani, trenerzy i król stoją na posterunku.</summary>
        public bool CanSwapWith(NpcActor n, int dx, int dy)
        {
            if (n == null || n.hostile) return false;
            bool atPost = !string.IsNullOrEmpty(n.shop) || n.role == "king" || n.role == "priest" || n.role == "trainer";
            return !atPost && !level.BlocksDiagonalStep(player.x, player.y, player.x + dx, player.y + dy);
        }

        int autoWait;

        public bool StepAutoPath()
        {
            if (autoPath == null || autoPath.Count == 0 || !PlayerCanAct) { autoPath = null; return false; }
            if (SpendRootedMove()) { autoPath = null; return false; }
            if (InCombatVisibleEnemy()) { autoPath = null; Msg("Wróg w polu widzenia – zatrzymujesz się.", MsgType.Bad); return false; }
            var next = autoPath[0];
            autoPath.RemoveAt(0);
            int dx = next.x - player.x, dy = next.y - player.y;
            if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1) { autoPath = null; return false; }
            var a = level.ActorAt(next.x, next.y);
            if (a != null && a != player && autoPath.Count > 0)
            {
                bool hostile = IsPotentiallyHostileToPlayer(a);
                if (hostile) { autoPath = null; return false; }
                bool swap = (a is NpcActor ns && CanSwapWith(ns, dx, dy)) || (a is MonsterActor msu && msu.summoned && msu.role != "escort");
                if (!swap)
                {
                    // ktoś stoi na drodze i nie ustąpi – obejdź go (nowa ścieżka omija istoty w pobliżu) albo chwilę zaczekaj
                    var target = autoPath[autoPath.Count - 1];
                    var np = PathFinder.Find(level, player.Pos, target, 6000, false);
                    if (np != null && np.Count > 0 && level.ActorAt(np[0].x, np[0].y) == null && np.Count <= autoPath.Count + 12)
                    {
                        autoPath = np;
                        next = autoPath[0]; autoPath.RemoveAt(0);
                        dx = next.x - player.x; dy = next.y - player.y;
                    }
                    else
                    {
                        if (++autoWait > 4) { autoWait = 0; autoPath = null; Msg((a is NpcActor nb ? nb.name : "Ktoś") + " zagradza drogę.", MsgType.Info); return false; }
                        autoPath.Insert(0, next);
                        EndPlayerAction(100);
                        return true;
                    }
                }
            }
            var before = player.Pos;
            bool ok = TryMove(dx, dy);
            if (!ok) { autoPath = null; return false; }
            autoWait = 0;
            // otwarcie drzwi zużywa turę, ale gracz zostaje w miejscu – w następnym kroku przechodzi przez nie
            if (player.Pos == before && autoPath != null)
            {
                var od = level.ObjectAt(next.x, next.y);
                if (od != null && od.kind == "door" && od.open) autoPath.Insert(0, next);
            }
            return ok;
        }

        /// <summary>Widać wroga – marsz po kliknięciu jest wstrzymany, myszą chodzi się po jednym polu.</summary>
        public bool EnemyInView => level != null && InCombatVisibleEnemy();

        bool InCombatVisibleEnemy()
        {
            foreach (var a in level.actors)
                if (!a.dead && a != player && IsPotentiallyHostileToPlayer(a, includeAmbush: false) && CanSee(a)) return true;
            return false;
        }

        // -------------------------------------------------- interakcje
        public void InteractHere()
        {
            if (!PlayerCanAct) return;
            var o = level.ObjectAt(player.x, player.y);
            if (o != null && o.kind != "trap") { Interact(o); return; }
            foreach (var d in P2.Dirs8)
            {
                var oo = level.ObjectAt(player.x + d.x, player.y + d.y);
                // cudzą szafę czy kufer E przeszukuje tylko przy skradaniu – żeby rozmowa z karczmarzem nie kończyła się kradzieżą
                if (oo != null && oo.kind != "door" && oo.kind != "trap" && (!IsOwnedContainer(oo) || player.Has("stealth"))) { Interact(oo); return; }
                var n = level.ActorAt(player.x + d.x, player.y + d.y) as NpcActor;
                if (n != null && !n.hostile) { StartDialogue(n); return; }
            }
            // rozmówca dwa pola dalej (np. za ladą)
            NpcActor best = null;
            foreach (var a in level.actors) if (a is NpcActor nn && !nn.dead && !nn.hostile && CanTalkTo(nn) && (best == null || P2.Cheb(nn.Pos, player.Pos) < P2.Cheb(best.Pos, player.Pos))) best = nn;
            if (best != null) { StartDialogue(best); return; }
            foreach (var a in level.actors) if (a is MonsterActor m && TryTalkTo(m)) return;
            // nic do podniesienia – fontanna, palenisko, koksownik, pomnik obok
            if (!level.items.Exists(gi => gi.x == player.x && gi.y == player.y) && InteractNearbyFeature()) return;
            PickUp();
        }

        /// <summary>Zasięg rozmowy: można zagadnąć kogoś przez ladę albo stół.</summary>
        public const int TalkRange = 2;
        public bool CanTalkTo(NpcActor n) => n != null && !n.dead && P2.Cheb(n.Pos, player.Pos) <= TalkRange && Fov.LineOfSight(level, player.Pos, n.Pos);

        public bool CanAddress(MonsterActor m) => !m.dead && !string.IsNullOrEmpty(m.def.dialogue) && !IsHostileToPlayer(m);

        bool TryTalkTo(MonsterActor m)
        {
            if (!CanAddress(m) || P2.Cheb(m.Pos, player.Pos) > TalkRange || !Fov.LineOfSight(level, player.Pos, m.Pos)) return false;
            StartScriptDialogue(m.def.dialogue);
            return true;
        }

        /// <summary>Ścieżka do celu, a gdy nie da się do niego dojść – do najbliższego pola w zasięgu.</summary>
        public bool SetAutoPathNear(P2 t, int range)
        {
            if (SetAutoPath(t)) return true;
            P2? best = null; int bd = int.MaxValue;
            for (int y = t.y - range; y <= t.y + range; y++)
                for (int x = t.x - range; x <= t.x + range; x++)
                {
                    if (!level.map.In(x, y) || level.Blocked(x, y)) continue;
                    var p = new P2(x, y);
                    if (!Fov.LineOfSight(level, p, t)) continue;
                    int d = P2.Cheb(p, player.Pos);
                    if (d < bd) { bd = d; best = p; }
                }
            return best != null && SetAutoPath(best.Value);
        }

        public void InteractAt(P2 p)
        {
            if (!PlayerCanAct) return;
            var a = level.ActorAt(p.x, p.y);
            if (a is NpcActor n && !n.hostile) { if (CanTalkTo(n)) StartDialogue(n); return; }
            if (a is MonsterActor m && TryTalkTo(m)) return;
            if (P2.Cheb(p, player.Pos) > 1) return;
            var o = level.ObjectAt(p.x, p.y);
            if (o != null) Interact(o);
        }

        /// <summary>Czy obiekt ma zastosowanie, które warto oznaczyć na mapie lokalnej.</summary>
        public bool HasHighlightAction(MapObject o) => o.kind switch
        {
            "chest" when o.data2 == "deposit" => state.jail?.loc == level.locationId,
            "chest" => o.data2 == "home" || !o.open || o.items.Count > 0,
            "corpse" => o.items.Count > 0,
            "plant" => !o.used && db.plants.TryGetValue(o.data ?? "", out var plant) && PlantInSeason(plant),
            "mine" => !o.used,
            "trap" => TrapKnown(o),
            "station" => o.data is "alchemy" or "forge" or "cooking",
            "altar" => db.God(o.data) != null,
            "book" => !string.IsNullOrEmpty(o.data) && db.books.ContainsKey(o.data),
            "special" => (!o.used && o.data == "powder_exhaust")
                || (!string.IsNullOrEmpty(o.script) && (!o.used || o.script.StartsWith("dialogue:"))),
            "door" or "exit" or "stairs_down" or "stairs_up" or "notice" or
                "bed" or "campfire" or "well" or "portal" or "lever" or "trail_end" => true,
            _ => false
        };

        public void Interact(MapObject o)
        {
            if (!PlayerCanAct) return;
            switch (o.kind)
            {
                case "trail_end": ConfirmTrail(o); return;
                case "channel": Msg(o.name == "Źródło kaskady" ? "Ze skały bije źródło – stąd woda spływa korytem przez trzy zastawki." : "Kamienne koryto kaskady. Zastawki otwiera się i zamyka przy samych zastawkach.", MsgType.Info); return;
                case "trap":
                    if (TrapKnown(o)) DisarmTrap(o);
                    else if (o.used) Msg(o.data2 == "disarmed" ? "Rozbrojona pułapka – już nikomu nie zaszkodzi." : "Pułapka już zadziałała.", MsgType.Info);
                    return;
                case "door":
                    if (o.locked && o.data2 == "cell" && InJailNow && CountItem("lockpick") <= 0) { ForceCellDoor(o); return; }   // wyważenie kraty (Siła)
                    if (o.locked && !TryLockpick(o)) { Msg("Zamknięte.", MsgType.Info); return; }
                    o.open = !o.open;
                    if (!o.open && level.ActorAt(o.x, o.y) != null) { o.open = true; return; }
                    EndPlayerAction(100);
                    return;
                case "chest":
                    if (PowdermasterGuards(o)) { Msg("Prochmistrz stoi nad skrzynią z rusznicą w ręku. Póki żyje, nie tkniesz jej zawartości.", MsgType.Bad); return; }
                    if (o.data2 == "deposit") { ClaimDeposit(o); SaveObjectState(o); return; }
                    if (o.data2 == "home") { OpenHomeStorage(); return; }
                    if (IsOwnedContainer(o)) { LootOwnedContainer(o); return; }
                    RefillChest(o);
                    if (o.locked && !TryLockpick(o)) { if (CountItem("lockpick") <= 0) Msg("Skrzynia jest zamknięta. Potrzebujesz wytrycha.", MsgType.Info); return; }
                    if (o.open && o.items.Count == 0) { Msg("Pusta skrzynia.", MsgType.Info); return; }
                    o.open = true;
                    if (o.items.Count == 0) Msg("Skrzynia jest pusta.", MsgType.Info);
                    o.items = TakeAllFitting(o.items);
                    ScheduleChestRefill(o);
                    SaveObjectState(o);
                    EndPlayerAction(100);
                    return;
                case "plant": Harvest(o); return;
                case "exit":
                    if (!string.IsNullOrEmpty(o.data) && o.data != "world") { EnterLocation(o.data, o.data2 ?? "gate"); return; }
                    if (InCombat && !level.isEncounter) { Msg("Wrogowie są zbyt blisko, by odejść.", MsgType.Bad); return; }
                    LeaveToWorld(); return;
                case "stairs_down":
                    UseStairs(false); return;
                case "stairs_up":
                    UseStairs(true); return;
                case "altar": Pray(o); return;
                case "notice": OnOpenScreen?.Invoke("contracts"); return;
                case "station":
                    if (PowdermasterGuards(o)) { Msg("Prochmistrz nie spuszcza cię z oka. Póki żyje, nie tkniesz jego narzędzi.", MsgType.Bad); return; }
                    if (o.data == "alchemy") OnOpenScreen?.Invoke("alchemy");
                    else if (o.data == "forge") OnOpenScreen?.Invoke("forge");
                    else if (o.data == "cooking") OnOpenScreen?.Invoke("cooking");
                    return;
                case "bed":
                    if (o.data2 == "house") { UseHouseBed(); return; }
                    OnOpenScreen?.Invoke("rest"); return;
                case "campfire": OnOpenScreen?.Invoke("rest"); return;
                case "well": DrinkFromWell(o); return;
                case "sign": case "book":
                    Msg(o.name ?? "", MsgType.Lore);
                    if (!string.IsNullOrEmpty(o.data) && db.books.TryGetValue(o.data, out var b)) { currentBook = b; OnOpenScreen?.Invoke("book"); }
                    else if (!string.IsNullOrEmpty(o.data)) Msg(db.Text(o.data, o.data), MsgType.Lore);
                    return;
                case "portal": DeathRealmPortal(o); return;
                case "corpse":
                    if (o.items.Count > 0 && IsVultureNest(o)) { SearchVultureNest(o); return; }
                    if (o.items.Count > 0) { o.items = TakeAllFitting(o.items); SaveObjectState(o); EndPlayerAction(100); }
                    else Msg("Nic tu już nie ma.", MsgType.Info);
                    return;
                case "lever":
                    o.used = !o.used;
                    if (!string.IsNullOrEmpty(o.script)) RunScript(o.script, null);
                    SaveObjectState(o);
                    EndPlayerAction(100); return;
                case "special":
                    if (o.data == "powder_exhaust") { UsePowderExhaust(o); return; }
                    if (o.data != null && o.data.StartsWith("arena_")) { ArenaObject(o); return; }   // krata Bramy Żywota, Brama Bestii, księga zwycięzców
                    if (!string.IsNullOrEmpty(o.script) && o.script.StartsWith("dialogue:")) { RunScript(o.script, null); return; }
                    if (!string.IsNullOrEmpty(o.script) && !o.used) { o.used = true; SaveObjectState(o); RunScript(o.script, null); EndPlayerAction(100); }
                    else if (!string.IsNullOrEmpty(o.name)) Msg(o.name, MsgType.Lore);
                    return;
                case "mine":
                    MineOre(o); return;
            }
        }
        public BookDef currentBook;

        void UsePowderExhaust(MapObject vent)
        {
            if (P2.Cheb(vent.Pos(), player.Pos) > 1) return;
            if (vent.used) { Msg("W wyciągu nie zostało już oparów.", MsgType.Info); return; }
            var master = level.actors.Find(a => a is MonsterActor m && !m.dead && m.def.id == "last_powdermaster") as MonsterActor;
            if (master == null || !IsHostileToPlayer(master))
            {
                Msg("Zawór odwraca ciąg wyciągu. W przewodach wciąż osiadają opary wyciągu nasennego.", MsgType.Lore);
                return;
            }
            if (P2.Cheb(vent.Pos(), master.Pos) > 4 || !Fov.LineOfSight(level, vent.Pos(), master.Pos))
            {
                Msg("Zawór można otworzyć, gdy Prochmistrz jest w zasięgu wylotu oparów (do 4 pól, bez przeszkód).", MsgType.Info);
                return;
            }
            const int requiredAlchemy = 30;
            float alchemy = stats.Skill("alchemy");
            int perception = stats.Attr("percepcja");
            // część 80: wyciąg zagęszczony w destylarni sztolni działa bez wprawy i znacznie pewniej
            bool strong = Var(PowderFumesVar) > 0;
            if (!strong && (alchemy < requiredAlchemy || perception < 10))
            {
                Msg($"Bez rozeznania łatwo wypuścić opary w swoją stronę. Potrzebujesz {requiredAlchemy} Alchemii i 10 Percepcji – albo mocniejszego wyciągu z destylarni w sztolni.", MsgType.Info);
                return;
            }

            vent.used = true;
            SaveObjectState(vent);
            float chance = strong
                ? PowderStrongFumesChance(alchemy, perception)
                : Math.Min(0.30f, 0.10f + (alchemy - requiredAlchemy) * 0.004f + (perception - 10) * 0.015f);
            // los zależy od chwili otwarcia zaworu (nie tylko od ziarna gry), żeby ta sama próba nie kończyła się za każdym razem tak samo
            var roll = new Rng(state.seed * 7919L + Rng.Hash("powder_exhaust") + state.time.day * 1440L + state.time.minute);
            if (roll.Chance(chance))
            {
                master.pendingAb = null;
                AddStatus(master, "sleep", strong ? 12 : 8);
                Fx("spell", vent.Pos(), master.Pos, null, "#8ac599", 1);
                Msg(strong ? "Gęste, słodkie opary spowijają Prochmistrza. Rusznica wysuwa mu się z rąk, a rusznikarz osuwa się na stół i chrapie."
                    : "Opary otaczają Prochmistrza. Rusznikarz opiera się o stół i zasypia.", MsgType.Good);
            }
            else Msg("Prochmistrz zakrywa usta rękawem. Opary uchodzą przez szczeliny w stropie.", MsgType.Bad);
            EndPlayerAction(100);
        }

        /// <summary>Szansa uśpienia Prochmistrza wyciągiem zagęszczonym w destylarni: 60% + 0,3% za punkt Alchemii + 2% za punkt Percepcji powyżej 5, najwyżej 90%.</summary>
        public static float PowderStrongFumesChance(float alchemy, int perception)
            => Math.Min(0.9f, 0.6f + alchemy * 0.003f + Math.Max(0, perception - 5) * 0.02f);

        /// <summary>Warsztat Prochmistrza: póki rusznikarz żyje (i nie odszedł po ugodzie), jego kowadło, stół i skrzynia są zamknięte.</summary>
        public bool PowdermasterGuards(MapObject o)
            => o != null && (o.kind == "station" || (o.kind == "chest" && o.data == "powder_chest")) && level != null && level.locationId == "warsztat_prochmistrza"
               && level.actors.Exists(a => a is MonsterActor m && !m.dead && m.def.id == "last_powdermaster");

        // ------------------------------------------------ Sztolnia Prochmistrza: brama-zamek (część 80)
        /// <summary>Kolejność wystrzału zamka skałkowego: proch na panewkę, pokrywa z krzesiwem, napięty kurek, spust.</summary>
        public static readonly string[] PowderLockOrder = { "panewka", "krzesiwo", "kurek", "spust" };
        public const string PowderGateVar = "pw_gate_open", PowderLockVar = "pw_lock_step", PowderFumesVar = "pw_fumes_strong";

        /// <summary>Krata otwarta: mechanizm wystrzelił albo gracz był już w warsztacie (zapisy sprzed sztolni).</summary>
        public bool PowderGateOpen => Var(PowderGateVar) > 0 || (state.locations.TryGetValue("warsztat_prochmistrza", out var ws) && ws.visited);

        /// <summary>Dźwignia bramy-zamka (akcja dialogu powder_lock:część). Dobra kolejność przesuwa mechanizm, spust na końcu podnosi kratę.
        /// Zła kolejność przy pustej panewce nic nie robi; gdy na panewce jest już proch – bucha płomieniem i mechanizm wraca do początku.</summary>
        void UsePowderLock(string part)
        {
            if (level == null || player == null || level.locationId != MapGenerator.PowderGalleryId) return;
            if (PowderGateOpen) { Msg("Mechanizm już wystrzelił – krata jest podniesiona.", MsgType.Info); return; }
            int index = Array.IndexOf(PowderLockOrder, part);
            if (index < 0) return;
            int step = Var(PowderLockVar);
            var gate = level.objects.Find(o => o.data == "powder_gate");
            var gatePos = gate != null ? gate.Pos() : player.Pos;
            if (index < step) { Msg("Ta dźwignia jest już przestawiona. Mechanizm czeka na następny ruch.", MsgType.Info); return; }
            if (index == step)
            {
                SetVar(PowderLockVar, step + 1);
                switch (part)
                {
                    case "panewka": Msg("Pociągasz dźwignię panewki. Z leja nad kratą sypie się proch i wypełnia mosiężną misę.", MsgType.Info); break;
                    case "krzesiwo": Msg("Stalowa pokrywa z krzesiwem opada na panewkę i zamyka ją jak szczęka.", MsgType.Info); break;
                    case "kurek": Msg("Wielki kurek odchyla się do tyłu i zaskakuje na zaczepie. Skałka w jego szczękach celuje w krzesiwo.", MsgType.Info); break;
                    default:
                        SetVar(PowderGateVar, 1);
                        Fx("spell", gatePos, gatePos, null, "#ffb040", 1);
                        Msg("Kurek spada, skałka krzesze snop iskier i proch na panewce zajmuje się z hukiem. Rygiel wylatuje z gniazda, a krata podnosi się ze zgrzytem łańcuchów.", MsgType.Good);
                        GainXp(200, "brama-zamek");
                        OnFlagHook();
                        break;
                }
                UpdatePowderGallery();
                return;
            }
            if (step == 0)
            {
                Msg(part switch
                {
                    "krzesiwo" => "Pokrywa z krzesiwem zatrzaskuje się nad pustą panewką, a sprężyna zaraz odrzuca ją z powrotem.",
                    "kurek" => "Kurek odchyla się, ale nic go nie trzyma i z brzękiem wraca na miejsce.",
                    _ => "Spust klika na próżno. Kurek nie jest napięty, a panewka stoi pusta."
                }, MsgType.Info);
                return;
            }
            SetVar(PowderLockVar, 0);
            UpdatePowderGallery();
            Fx("spell", gatePos, gatePos, null, "#ff7a2a", 1);
            Msg("Mechanizm zgrzyta i dźwignie wracają na miejsce. Iskra z krzesiwa pada na odsłonięty proch – płomień bucha ci prosto w twarz!", MsgType.Bad);
            ApplyDamage(player, PowderFlashDamage, "fire", null, 1f);
            if (player.dead) return;
            TryApply(player, new EffectRef { status = "burning", duration = 3, chance = 0.9f }, null);
            Msg("Panewka znów jest pusta. Trzeba zacząć od nowa.", MsgType.Info);
        }

        /// <summary>Obrażenia od ognia przy złej kolejności dźwigni (przed odpornością): 10 + 3 × poziom postaci, żeby pomyłka bolała.</summary>
        public int PowderFlashDamage => 10 + 3 * state.pc.level;

        /// <summary>Krata i dźwignie w sztolni wg stanu mechanizmu (po wczytaniu poziomu i każdej zmianie flag).</summary>
        void UpdatePowderGallery()
        {
            if (level == null || state == null || level.locationId != MapGenerator.PowderGalleryId) return;
            bool open = PowderGateOpen;
            if (open && Var(PowderGateVar) == 0) SetVar(PowderGateVar, 1);   // zapis sprzed sztolni: gracz był już w warsztacie
            int step = open ? PowderLockOrder.Length : Var(PowderLockVar);
            bool changed = false;
            foreach (var o in level.objects)
            {
                if (o.data == "powder_gate")
                {
                    if (!open && level.ActorAt(o.x, o.y) != null) continue;   // ktoś stoi w przejściu
                    string sprite = open ? "door_rock_bars_open" : "door_rock_bars";
                    if (o.blocks != !open || o.sprite != sprite) { o.blocks = !open; o.open = open; o.sprite = sprite; changed = true; }
                }
                else if (o.data == "powder_lock")
                {
                    string sprite = Array.IndexOf(PowderLockOrder, o.data2) < step ? "powder_lever_pulled" : "powder_lever";
                    if (o.sprite != sprite) { o.sprite = sprite; changed = true; }
                }
            }
            if (changed) level.InvalidateLights();
        }

        /// <summary>Szansa otwarcia zamka wytrychem (%): Zręczność, Skradanie, trudność zamka.</summary>
        public int LockpickChance(MapObject o) => Math.Max(5, Math.Min(95, 20 + stats.Attr("zrecznosc") * 4 + (int)stats.Skill("stealth") / 2 - o.lockLevel * 10));

        public const int LockpickBreakPercent = 40; // po nieudanej próbie
        /// <summary>Szansa pęknięcia wytrycha po nieudanej próbie (Lepkie palce: o połowę mniej).</summary>
        public int LockpickBreakChance() => (int)Math.Round(LockpickBreakPercent * U.Clamp(1 + stats.Mod("lockpick_break"), 0f, 1f));

        bool TryLockpick(MapObject o)
        {
            if (CountItem("lockpick") <= 0) return false;
            if (rng.Next(100) < LockpickChance(o))
            {
                var witness = IsOwnedContainer(o) ? ContainerWitness(OpenLockNotice) : null;
                o.locked = false; Msg("Udało ci się otworzyć zamek wytrychem.", MsgType.Good); TrainSkill("stealth", 0.8f, 15 + o.lockLevel * 20);
                if (witness != null) ReportLockpick(witness);
                return true;
            }
            if (rng.Chance(LockpickBreakChance() / 100.0)) { RemoveItem("lockpick", 1); Msg("Wytrych pęka.", MsgType.Bad); }
            else Msg("Zamek nie ustępuje.", MsgType.Info);
            var observer = IsOwnedContainer(o) && arrest == null ? ContainerWitness(FailedLockNotice) : null;
            EndPlayerAction(100);
            if (observer != null && arrest == null && PlayerCanAct) ReportLockpick(observer);
            return false;
        }

        void ReportLockpick(NpcActor witness)
        {
            Msg(witness.name + " przyłapuje cię przy cudzym zamku!", MsgType.Bad);
            Caught(witness, "włamanie", 0, null, witness);
        }

        /// <summary>Roślina z porą kwitnienia daje plony tylko w swoich miesiącach.</summary>
        public bool PlantInSeason(PlantDef pd) => pd.seasonMonths.Count == 0 || pd.seasonMonths.Contains(Calendar.Month(state.time));

        /// <summary>„od Wodnia do Skwarca” – kiedy roślina kwitnie (miesiące po kolei).</summary>
        public static string PlantSeasonText(PlantDef pd)
        {
            if (pd.seasonMonths.Count == 0) return "przez cały rok";
            var m = new List<int>(pd.seasonMonths); m.Sort();
            if (m.Count == 1) return "w miesiącu " + Calendar.Months[m[0]];
            return "od " + Calendar.MonthsGen[m[0]] + " do " + Calendar.MonthsGen[m[m.Count - 1]];
        }

        void Harvest(MapObject o)
        {
            var pd = db.plants.TryGetValue(o.data ?? "", out var p) ? p : null;
            if (pd == null) return;
            if (o.used) { Msg(pd.name + " – zebrano już, odrośnie za kilka dni.", MsgType.Info); return; }
            if (!PlantInSeason(pd)) { Msg(pd.name + " teraz nie kwitnie. Zbierzesz ją " + PlantSeasonText(pd) + ".", MsgType.Info); return; }
            if (stats.Skill("herbalism") + stats.Attr("percepcja") * 2 < pd.skill)
            {
                Msg("Nie potrafisz bezpiecznie zebrać: " + pd.name + " (wymagane zielarstwo).", MsgType.Bad);
                return;
            }
            if (!string.IsNullOrEmpty(pd.dangerStatus) && rng.Chance(0.3 - stats.Skill("herbalism") / 400f))
            {
                int turns = pd.dangerStatus switch
                {
                    "poison" => 12,
                    "bleed" => 6,
                    "slow" or "hallucination" => 20,
                    _ => 5
                };
                AddStatus(player, pd.dangerStatus, turns);
                Msg(pd.name + " okazuje się zdradliwa!", MsgType.Bad);
            }
            int got = 0;
            var main = HarvestMainYield(pd);
            foreach (var y in pd.yields)
            {
                if (rng.Chance(HarvestChance(y, y == main)))
                {
                    int n = rng.Range(y.min, y.max);
                    if (y == main)
                    {
                        // dodatkowa porcja tylko z głównej części rośliny (liść, płatki, zarodniki…)
                        if (rng.Chance(stats.Skill("herbalism") / 200f)) n++;
                        if (rng.Chance(stats.Mod("extra_harvest"))) n++;   // Zielarski węch (Alchemik)
                    }
                    AddItem(y.item, n, true); got++;
                }
            }
            if (got == 0) Msg("Nie udało się zebrać nic wartościowego.", MsgType.Info);
            TrainSkill("herbalism", 0.9f, 30 + pd.skill * 2);   // pospolite rośliny uczą tylko na początku
            GainXp(2);
            o.used = true;
            o.regrowDay = state.time.day + pd.regrowDays;
            SaveObjectState(o);
            OnCollectHook();
            EndPlayerAction(150);
        }

        /// <summary>Główna część rośliny – ta z najwyższą szansą (pierwsza przy remisie).</summary>
        internal static LootEntry HarvestMainYield(PlantDef pd)
        {
            LootEntry main = null;
            foreach (var y in pd.yields) if (main == null || y.chance > main.chance) main = y;
            return main;
        }

        /// <summary>Szansa zebrania części rośliny. Gwarantowane części wypadają zawsze. Główna losowa: bazowa + Zielarstwo/300, do 95%. Pozostałe (korzeń, sok, pyłek, ekstrakt):
        /// bazowa × (1 + Zielarstwo/150), najwyżej dwukrotność bazowej i nie ponad 85% (część 67 – wcześniej +Zielarstwo/300 do każdej części
        /// i dodatkowe porcje każdej, więc przy wysokim Zielarstwie wypadało prawie wszystko, po kilka sztuk).</summary>
        internal float HarvestChance(LootEntry y, bool main)
        {
            float skill = stats.Skill("herbalism");
            if (y.chance >= 1f) return 1f;
            if (main) return Math.Min(MaxRollChance, y.chance + skill / 300f);
            float cap = Math.Max(y.chance, Math.Min(0.85f, y.chance * 2f));
            return Math.Min(y.chance * (1f + skill / 150f), Math.Min(cap, MaxRollChance));
        }

        void MineOre(MapObject o)
        {
            if (o.used) { Msg("Żyła jest wyczerpana.", MsgType.Info); return; }
            if (CountItem("pickaxe") <= 0) { Msg("Potrzebujesz kilofa.", MsgType.Info); return; }
            foreach (var y in SplitLoot(o.data2)) if (rng.Chance(y.chance)) AddItem(y.item, rng.Range(y.min, y.max), true);
            o.used = true; o.regrowDay = state.time.day + 10;
            SaveObjectState(o);
            OnCollectHook();
            EndPlayerAction(300);
        }

        List<LootEntry> SplitLoot(string s)
        {
            var res = new List<LootEntry>();
            if (string.IsNullOrEmpty(s)) return res;
            foreach (var part in s.Split(','))
            {
                var p = part.Split(':');
                var le = new LootEntry { item = p[0] };
                if (p.Length > 1) float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out le.chance);
                if (p.Length > 2) int.TryParse(p[2], out le.max);
                res.Add(le);
            }
            return res;
        }

        // -------------------------------------------------- przedmioty
        public int CountItem(string id)
        {
            if (id == "gold") return state.pc.gold;
            int n = 0;
            foreach (var s in state.pc.inventory) if (s.id == id) n += s.count;
            return n;
        }

        /// <summary>Ile sztuk masz przy sobie: plecak + założone + drugi zestaw broni.</summary>
        public int CountOwned(string id)
        {
            int n = CountItem(id);
            if (id == "gold") return n;
            var c = state.pc;
            foreach (var kv in c.equip) if (kv.Value != null && kv.Value.id == id) n += Math.Max(1, kv.Value.count);
            if (c.altEquip != null) foreach (var kv in c.altEquip) if (kv.Value != null && kv.Value.id == id) n += Math.Max(1, kv.Value.count);
            return n;
        }

        public void AddItem(string id, int count = 1, bool announce = true, int q = 0)
        {
            if (string.IsNullOrEmpty(id) || count <= 0) return;
            if (id == "gold") { state.pc.gold += count; if (announce) Msg("Otrzymujesz " + Money(count) + ".", MsgType.Loot); return; }
            var d = db.Item(id);
            if (d == null) { Msg("(nieznany przedmiot: " + id + ")", MsgType.System); return; }
            int left = count;
            if (d.stack > 1)
            {
                foreach (var s in state.pc.inventory)
                {
                    if (s.id == id && s.q == q && s.BasePlain && s.count < d.stack)
                    {
                        int add = Math.Min(left, d.stack - s.count);
                        s.count += add; left -= add;
                        if (left <= 0) break;
                    }
                }
            }
            while (left > 0)
            {
                int add = Math.Min(left, Math.Max(1, d.stack));
                state.pc.inventory.Add(new ItemStack(id, add, q));
                left -= add;
            }
            if (announce) Msg("Otrzymujesz: " + d.name + (q > 0 ? " (" + new string('★', q) + ")" : "") + (count > 1 ? " ×" + count : "") + ".", MsgType.Loot);
            if (stats != null) stats.Recalc();
            OnCollectHook();
        }

        /// <summary>Odkłada egzemplarz do plecaka – dołącza do pasującego stosu (np. zdjęta pochodnia do pozostałych), inaczej nowe miejsce.</summary>
        public void ReturnToInventory(ItemStack s, int insertAt = -1)
        {
            var c = state.pc;
            var d = db.Item(s.id);
            // za duży stos (np. dwie nadpalone latarnie podniesione z ziemi) – rozdziel na stosy w limicie
            int lim = Math.Max(1, d?.stack ?? 1);
            while (s.count > lim && s.BasePlain)
            {
                var part = s.Clone(); part.count = lim; part.fuel = -1;
                s.count -= lim;
                ReturnToInventory(part, insertAt);
            }
            if (d != null && d.stack > 1)
                foreach (var t in c.inventory)
                    if (t != s && t.Stacks(s) && t.count + s.count <= d.stack) { t.Absorb(s); return; }
            if (insertAt >= 0 && insertAt <= c.inventory.Count) c.inventory.Insert(insertAt, s); else c.inventory.Add(s);
        }

        /// <summary>Przestawia stos w plecaku (przeciąganie w ekwipunku): staje przed celem albo za nim, a bez celu – na końcu.
        /// Upuszczony na taki sam przedmiot (np. pochodnie na pochodnie) dokłada się do jego stosu, ile się zmieści. Zwraca true, gdy połączył.</summary>
        public bool MoveInventoryItem(ItemStack s, ItemStack target, bool after)
        {
            var inv = state.pc.inventory;
            if (s == null || s == target || !inv.Contains(s)) return false;
            if (target != null && inv.Contains(target) && target.Stacks(s))
            {
                int room = (db.Item(s.id)?.stack ?? 1) - target.count;
                if (room >= s.count) { target.Absorb(s); inv.Remove(s); return true; }
                if (room > 0) { target.count += room; s.count -= room; return true; }
            }
            inv.Remove(s);
            int at = target != null ? inv.IndexOf(target) : -1;
            if (at < 0) inv.Add(s); else inv.Insert(after ? at + 1 : at, s);
            return false;
        }

        /// <summary>Dodaje konkretny egzemplarz (z zużyciem, ulepszeniem, runami, paliwem) – zwykłe łączy w stosy.</summary>
        public void AddStack(ItemStack st, bool announce = true)
        {
            if (st == null || st.count <= 0) return;
            if (st.Plain || st.id == "gold") { AddItem(st.id, st.count, announce, st.q); return; }
            var d = db.Item(st.id);
            ReturnToInventory(st.Clone());
            if (announce) Msg("Otrzymujesz: " + Gear.DisplayName(db, st) + (st.count > 1 ? " ×" + st.count : "") + ".", MsgType.Loot);
            stats?.Recalc();
            OnCollectHook();
        }

        public bool RemoveItem(string id, int count = 1)
        {
            if (id == "gold") { if (state.pc.gold < count) return false; state.pc.gold -= count; return true; }
            if (CountItem(id) < count) return false;
            for (int i = state.pc.inventory.Count - 1; i >= 0 && count > 0; i--)
            {
                var s = state.pc.inventory[i];
                if (s.id != id) continue;
                int take = Math.Min(count, s.count);
                s.count -= take; count -= take;
                if (s.count <= 0) state.pc.inventory.RemoveAt(i);
            }
            stats?.Recalc();
            return true;
        }

        bool ConsumeOne(ItemStack stack)
        {
            var inventory = state.pc.inventory;
            if (stack == null || stack.count <= 0 || !inventory.Contains(stack)) return false;
            stack.TakeOne();
            if (stack.count == 0) inventory.Remove(stack);
            stats.Recalc();
            return true;
        }

        // ------------------------------------------------------------------ udźwig: ponad limit (125%) nic już nie weźmiesz
        public const float CarryLimitMult = 1.25f;
        /// <summary>Najwięcej, ile postać może nieść: 125% udźwigu. Między 100% a 125% – Przeciążenie.</summary>
        public float CarryLimit => stats.CarryCapacity() * CarryLimitMult;

        /// <summary>Ile sztuk tego stosu jeszcze się zmieści (złoto i przedmioty fabularne zawsze).</summary>
        public int FitCount(ItemStack s)
        {
            if (s == null || s.id == "gold") return s?.count ?? 0;
            var d = db.Item(s.id);
            if (d == null || d.weight <= 0 || d.type == "quest") return s.count;
            float free = CarryLimit - stats.CarryWeight();
            return Math.Max(0, Math.Min(s.count, (int)Math.Floor((free + 0.0001f) / d.weight)));
        }

        /// <summary>Bierze ze stosu tyle, ile się zmieści; zwraca resztę (null – wziął wszystko).</summary>
        ItemStack TakeFitting(ItemStack s, bool announce = true)
        {
            int n = FitCount(s);
            if (n <= 0) return s;
            if (n >= s.count) { AddStack(s, announce); return null; }
            var part = s.Clone(); part.count = n;
            AddStack(part, announce);
            var rest = s.Clone(); rest.count = s.count - n;
            return rest;
        }

        /// <summary>Przenosi zawartość pojemnika (skrzynia, zwłoki) do plecaka w granicach limitu; reszta zostaje w środku.</summary>
        List<ItemStack> TakeAllFitting(List<ItemStack> items)
        {
            var left = new List<ItemStack>();
            foreach (var it in items) { var r = TakeFitting(it); if (r != null) left.Add(r); }
            if (left.Count > 0) Msg("Więcej nie uniesiesz (limit " + CarryLimit.ToString("0") + " kg) – reszta zostaje.", MsgType.Bad);
            return left;
        }

        /// <summary>Ponad limit nie zrobisz kroku – trzeba coś zostawić.</summary>
        bool TooHeavyToMove()
        {
            if (stats.CarryWeight() <= CarryLimit) return false;
            autoPath = null;
            Msg("Nie ruszysz się z takim ciężarem (" + stats.CarryWeight().ToString("0") + " / " + CarryLimit.ToString("0") + " kg) – zostaw część rzeczy.", MsgType.Bad);
            return true;
        }

        public void PickUp()
        {
            if (!PlayerCanAct) return;
            bool any = false, full = false;
            foreach (var gi in level.items.ToArray())
            {
                if (gi.x != player.x || gi.y != player.y) continue;
                var rest = TakeFitting(gi.stack);
                if (rest == gi.stack) { full = true; continue; }
                any = true;
                if (rest == null) level.items.Remove(gi); else { gi.stack = rest; full = true; }
            }
            if (full) Msg("Więcej nie uniesiesz (limit " + CarryLimit.ToString("0") + " kg).", MsgType.Bad);
            if (!any) { if (!full) Msg("Nic tu nie ma.", MsgType.Info); return; }
            EndPlayerAction(50);
        }

        public void DropItem(int x, int y, ItemStack s)
        {
            int lim = Math.Max(1, db.Item(s.id)?.stack ?? 1);
            foreach (var gi in level.items)
                if (gi.x == x && gi.y == y && gi.stack.Stacks(s) && gi.stack.count + s.count <= lim) { gi.stack.Absorb(s); gi.day = state.time.day; return; }
            level.items.Add(new GroundItem { x = x, y = y, stack = s, day = state.time.day });
        }

        /// <summary>Upuszczone przedmioty (też łupy z pokonanych) leżą na ziemi najwyżej tyle dni – potem ktoś je zabiera.</summary>
        public const int GroundItemDays = 3;

        /// <summary>Sprząta przedmioty leżące na ziemi dłużej niż <see cref="GroundItemDays"/> dni (przy wejściu na poziom i co dobę).
        /// Zostają przedmioty fabularne, unikatowe oraz te położone przez generator mapy.</summary>
        internal void ExpireGroundItems()
        {
            if (level == null) return;
            level.items.RemoveAll(gi =>
            {
                if (gi.day < 0 || state.time.day - gi.day < GroundItemDays) return false;
                var item = db.Item(gi.stack.id);
                return item?.type != "quest" && item?.tags.Contains("unique") != true;
            });
        }

        public void DropFromInventory(int index, int count)
        {
            if (!PlayerCanAct) return;
            if (index < 0 || index >= state.pc.inventory.Count) return;
            var s = state.pc.inventory[index];
            var d = db.Item(s.id);
            if (d != null && d.type == "quest") { Msg("Tego nie wyrzucisz – to przedmiot fabularny.", MsgType.Bad); return; }
            count = Math.Min(count, s.count);
            var dropped = s.Clone(); dropped.count = count;
            DropItem(player.x, player.y, dropped);
            s.count -= count;
            if (s.count <= 0) state.pc.inventory.RemoveAt(index);
            Msg("Upuszczasz: " + (d?.name ?? s.id) + (count > 1 ? " ×" + count : "") + ".", MsgType.Info);
            stats.Recalc();
        }

        /// <summary>Kwota z poprawną odmianą: 1 talor, 2–4 talory, 5+ talorów (12–14 talorów, 22 talory…).</summary>
        public static string Money(int n)
        {
            int a = Math.Abs(n), d = a % 10, t = a % 100;
            string w = a == 1 ? "talor" : (d >= 2 && d <= 4 && !(t >= 12 && t <= 14)) ? "talory" : "talorów";
            return n + " " + w;
        }

        public static string SlotName(string slot)
        {
            switch (slot)
            {
                case "weapon": return "Broń"; case "offhand": return "Druga ręka"; case "head": return "Głowa"; case "body": return "Tułów";
                case "legs": return "Nogi"; case "amulet": return "Amulet"; case "ring": return "Pierścień"; case "cloak": return "Płaszcz";
                default: return slot;
            }
        }
        public static readonly string[] EquipSlots = { "weapon", "offhand", "head", "body", "cloak", "legs", "amulet", "ring" };

        /// <summary>Atrament Świetlny w podziemiach: kropla dryfuje z przeciągiem ku wyjściu na wyższy poziom,
        /// a droga (z otoczeniem) zostaje odkryta na mapie. Na powierzchni nie działa.</summary>
        public bool GlowTrail()
        {
            if (level == null || state.mode != "local" || player == null) { Msg("Atrament świeci tylko w ciemnych korytarzach.", MsgType.Info); return false; }
            if (level.depth == 0 || level.floor > 0 || !level.entries.TryGetValue("stairs_up", out var exit))
            { Msg("Tu nie ma przeciągu, który poniósłby kroplę – Atrament Świetlny wskazuje drogę tylko w podziemiach.", MsgType.Info); return false; }
            var m = level.map;
            var from = player.Pos;
            var prev = new int[m.w * m.h];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var q = new Queue<P2>();
            prev[m.I(from.x, from.y)] = -1; q.Enqueue(from);
            int goal = -1;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (P2.Cheb(c, exit) <= 0) { goal = m.I(c.x, c.y); break; }
                foreach (var d in P2.Dirs8)
                {
                    var n = new P2(c.x + d.x, c.y + d.y);
                    if (!m.In(n) || prev[m.I(n.x, n.y)] != -2) continue;
                    var o = level.ObjectAt(n.x, n.y);
                    if (level.Blocked(n.x, n.y) && !(o != null && o.kind == "door")) continue;   // przeciąg przechodzi przez szpary w drzwiach
                    prev[m.I(n.x, n.y)] = m.I(c.x, c.y);
                    q.Enqueue(n);
                }
            }
            if (goal < 0) { Msg("Kropla krąży w miejscu – stąd przeciąg nie prowadzi do wyjścia.", MsgType.Info); return false; }
            int steps = 0;
            for (int i = goal; i >= 0; i = prev[i])
            {
                int x = i % m.w, y = i / m.w;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (m.In(x + dx, y + dy)) m.explored[m.I(x + dx, y + dy)] = true;
                if (prev[i] >= 0) steps++;
            }
            UpdateVisibility();
            Msg("Kropla atramentu dryfuje z przeciągiem i zostawia świetlistą smugę – do wyjścia " + steps + " " + U.Plural(steps, "krok", "kroki", "kroków") + ". Droga jest teraz na mapie.", MsgType.Good);
            return true;
        }

        public void UseInventoryItem(int index)
        {
            if (state.mode == "local" && !PlayerCanAct) return;
            if (index < 0 || index >= state.pc.inventory.Count) return;
            var s = state.pc.inventory[index];
            var d = db.Item(s.id);
            if (d == null) return;
            if (!string.IsNullOrEmpty(d.slot)) { Equip(index); return; }
            if (d.type == "ammo") { ChooseAmmo(d.id); return; }   // wybór odmiany amunicji – bez straty tury
            if (state.mode == "local" && WashGraveScent(s)) return;
            if (d.type == "book" && d.use != null)
            {
                if (d.use.TeachesRecipes)
                {
                    bool learned = false;
                    foreach (var id in d.use.TaughtRecipes())
                    {
                        if (string.IsNullOrEmpty(id) || !db.recipes.TryGetValue(id, out var recipe) || KnowsRecipe(recipe)) continue;
                        LearnRecipe(id);
                        Msg("Uczysz się receptury: " + recipe.name + ".", MsgType.Good);
                        learned = true;
                    }
                    if (learned) RemoveItem(s.id, 1);
                    else Msg(d.use.teachRecipes?.Count > 0 ? "Znasz już wszystkie receptury z tej księgi." : "Znasz już tę recepturę.", MsgType.Info);
                    return;
                }
                if (!string.IsNullOrEmpty(d.use.teachAbility))
                {
                    var ab = db.Ability(d.use.teachAbility);
                    if (state.pc.abilities.Contains(d.use.teachAbility)) { Msg("Znasz już: " + ab?.name + ".", MsgType.Info); return; }
                    string why = SpellLearnBlocker(ab);
                    if (why != null) { Msg(why, MsgType.Bad); return; }
                    LearnAbility(d.use.teachAbility, true);
                    RemoveItem(s.id, 1); return;
                }
                if (!string.IsNullOrEmpty(d.use.script) && db.books.TryGetValue(s.id, out var note))
                {
                    // Kartki z treścią (np. notatka goblina o Wielkim Sępie): skutki – wpis w dzienniku, miejsce na mapie – tylko za pierwszym razem.
                    if (Var("read_" + s.id) == 0) { SetVar("read_" + s.id, 1); RunScript(d.use.script, null); }
                    currentBook = note; OnOpenScreen?.Invoke("book");
                    return;
                }
                if (!string.IsNullOrEmpty(d.use.script))
                {
                    // zwoje i fragmenty grimuaru: wybór zaklęcia w osobnym oknie (wcześniej „Czytaj” nic nie robiło)
                    if (d.use.script == "screen:learn_fragment") fragmentItem = s.id;
                    RunScript(d.use.script, null);
                    if (d.use.script.StartsWith("recipe:")) { RemoveItem(s.id, 1); Msg("Przepisujesz wszystkie znaki do swoich notatek – samej księgi już nie potrzebujesz.", MsgType.Info); }
                    return;
                }
                if (db.books.TryGetValue(s.id, out var bk)) { currentBook = bk; OnOpenScreen?.Invoke("book"); }
                else Msg("To tylko zapiski bez wartości.", MsgType.Info);
                return;
            }
            if (d.tags.Contains("lamp_fuel")) { if (Refuel(s.id) && state.mode == "local") EndPlayerAction(100); return; }
            if (d.tags.Contains("repair_kit")) { OnOpenScreen?.Invoke("repair_kit"); return; }
            if (d.use != null && d.use.repair > 0) { selectedRepairGlue = s; OnOpenScreen?.Invoke("repair:" + d.id); return; }
            if (d.use == null) { Msg("Nie można tego użyć.", MsgType.Info); return; }
            if (d.use.script == "glow_trail")
            {
                // Atrament Świetlny: zużywany tylko wtedy, gdy wskazał drogę
                if (GlowTrail()) { ConsumeOne(s); if (state.mode == "local") EndPlayerAction(100); }
                return;
            }
            if (!string.IsNullOrEmpty(d.use.throwAbility))
            {
                Msg("Wybierz cel rzutu (kliknij pole).", MsgType.Info);
                pendingThrow = s.id;
                pendingThrowStack = s;
                OnOpenScreen?.Invoke("target");
                return;
            }
            if (d.use.script == "screen:prophecy" && !RevealTreasure()) return;
            bool wasDrunk = player.Has("drunk");
            if (d.use.consumed && !ConsumeOne(s)) return;
            ApplyUse(d, s.q);
            if (d.use.consumed) ReturnVialAfterUse(d);
            AfterAlcohol(d, wasDrunk);
            if (state.mode == "local") EndPlayerAction(100);
        }
        public string pendingThrow;
        ItemStack pendingThrowStack;

        public void CancelItemThrow()
        {
            pendingThrow = null;
            pendingThrowStack = null;
        }

        public bool ThrowItem(string itemId, P2 target)
        {
            if (!PlayerCanAct || !level.map.In(target)) return false;
            var d = db.Item(itemId);
            if (d == null || d.use == null || string.IsNullOrEmpty(d.use.throwAbility)) return false;
            var ab = db.Ability(d.use.throwAbility);
            if (ab == null) return false;
            if (ArenaForbids("throw") is string arenaRule) { Msg(arenaRule, MsgType.Bad); return false; }
            int range = ab.range + (int)stats.Mod("throw_range");
            if (P2.Cheb(player.Pos, target) > range) { Msg("Za daleko (zasięg " + range + ").", MsgType.Bad); return false; }
            if (!Fov.LineOfSight(level, player.Pos, target)) { Msg("Brak linii rzutu.", MsgType.Bad); return false; }
            var stack = pendingThrow == itemId ? pendingThrowStack : state.pc.inventory.FindLast(s => s.id == itemId);
            if (!ConsumeOne(stack)) { CancelItemThrow(); return false; }
            ExecuteAbility(player, ab, target, stack.q);
            if (d.type != "material") TrainSkill("alchemy", 0.15f, FoeDifficulty(level?.ActorAt(target.x, target.y)));
            CancelItemThrow();
            EndPlayerAction(100);
            return true;
        }

        public static float QualityMultiplier(int q) => 1f + Math.Max(0, q) * 0.15f;
        public static int QualityAmount(int amount, int q) => (int)(amount * QualityMultiplier(q));

        float DrinkPower(ItemDef d) => IsDrink(d) && !d.tags.Contains("alcohol") ? 1 + Math.Max(0f, stats.Mod("brew_power")) : 1f;
        public int UseHealing(ItemDef d, int q)
        {
            float dressing = d.tags.Contains("dressing") ? 1 + Math.Max(0f, stats.Mod("dressing_heal")) : 1f;
            return (int)(d.use.heal * QualityMultiplier(q) * dressing * DrinkPower(d));
        }

        public float UseStatusStrength(ItemDef d, EffectRef e, int q)
            => db.Status(e.status)?.good == true && !d.tags.Contains("fixed_status_duration") ? QualityMultiplier(q) : 1f;

        public int UseStatusDuration(ItemDef d, EffectRef e, int q)
            => d.tags.Contains("fixed_status_duration") || db.Status(e.status)?.good != true
                ? e.duration : (int)(e.duration * QualityMultiplier(q) * DrinkPower(d));

        public void ApplyUse(ItemDef d, int q)
        {
            var u = d.use;
            var c = state.pc;
            if (u.heal > 0) Heal(player, UseHealing(d, q));
            if (u.energy > 0) c.energy = Math.Min(stats.MaxEnergy, c.energy + QualityAmount(u.energy, q));
            if (u.food != 0) c.food = U.Clamp(c.food + (u.food > 0 ? QualityAmount(u.food, q) : u.food), 0, 100);
            if (u.fatigue != 0) c.fatigue = U.Clamp(c.fatigue + (u.fatigue < 0 ? QualityAmount(u.fatigue, q) : u.fatigue), 0, 100);
            if (u.xp > 0) GainXp(QualityAmount(u.xp, q), d.name);
            // wiara z kadzideł i wywarów rośnie najwyżej raz na dobę (wcześniej dało się ją po prostu kupić)
            if (u.faith > 0 && !string.IsNullOrEmpty(c.god))
            {
                if (Var("item_faith_day") == state.time.day + 1) Msg("Wiara nie rośnie od kadzideł i wywarów częściej niż raz na dobę.", MsgType.Info);
                else { SetVar("item_faith_day", state.time.day + 1); ChangeFaith(u.faith); }
            }
            else if (u.faith < 0) ChangeFaith(u.faith);
            foreach (var e in u.statuses)
                AddStatus(player, e.status, UseStatusDuration(d, e, q), e.power,
                    elapseOnTravel: e.status == "warmth" && d.type == "food" && !d.tags.Contains("alcohol"),
                    strength: UseStatusStrength(d, e, q));
            foreach (var cu in u.cure) RemoveStatus(player, cu);
            if (u.cure.Contains("wrist_injury")) state.pendingWristInjury = false;
            foreach (var kv in u.weaken)
            {
                var st = player.GetStatus(kv.Key);
                if (st == null) continue;
                st.power -= QualityAmount(kv.Value, q);
                if (st.power <= 0) { RemoveStatus(player, kv.Key); Msg((db.Status(kv.Key)?.name ?? kv.Key) + " mija.", MsgType.Good); }
                else Msg((db.Status(kv.Key)?.name ?? kv.Key) + " słabnie (moc " + st.power + ").", MsgType.Good);
            }
            foreach (var kv in u.strain)
                c.strain[kv.Key] = Math.Max(0, U.GetOr(c.strain, kv.Key) + kv.Value * (kv.Value < 0 ? QualityMultiplier(q) : 1f));
            if (!string.IsNullOrEmpty(u.script)) RunScript(u.script, null);
            bool coat = false; foreach (var e in u.statuses) if (e.status.StartsWith("coat_")) coat = true;
            bool vial = IsVialItem(d) && u.consumed;
            string left = vial ? " Zostaje pusta fiolka." : "";
            if (IsDrink(d)) Msg("Pijesz: " + d.name + "." + left, MsgType.Info);
            else if (coat) Msg("Nakładasz na broń: " + d.name + "." + left, MsgType.Info);
            else Msg("Używasz: " + d.name + "." + left, MsgType.Info);
            stats.Recalc();
        }

        /// <summary>Wspólne zasady nauki zaklęcia żywiołu (księgi, inkantacje, fragmenty grimuaru): dar magii – Znamię kapłana
        /// albo dar guślarza (bez nich lanarskie słowa są martwe), żywioł zgodny ze Znamieniem i wymagany poziom. null = można.</summary>
        public string SpellLearnBlocker(AbilityDef ab)
        {
            if (ab == null) return "Nieznana formuła.";
            var c = state.pc;
            bool elemental = ab.kind == "spell" && !string.IsNullOrEmpty(ab.element) && ab.element != "death";
            if (elemental)
            {
                var prof = db.professions.TryGetValue(c.profession, out var p) ? p : null;
                if (c.licences.Count == 0 && (prof == null || !prof.wildMage))
                    return "Nie masz daru magii – bez Znamienia kapłana ani daru guślarza lanarskie słowa pozostają martwe.";
                if (!CanLearnElement(ab.element)) return "Twoje Znamię wiąże cię z innym żywiołem – kapłan włada tylko żywiołem swojego boga.";
            }
            if (c.level < ab.reqLevel) return ab.name + ": wymagany poziom " + ab.reqLevel + " (masz " + c.level + "). Wróć do tej formuły później.";
            return null;
        }

        public bool CanLearnElement(string element)
        {
            var c = state.pc;
            var prof = db.professions.TryGetValue(c.profession, out var p) ? p : null;
            if (prof != null && prof.wildMage) return true;
            if (c.licences.Count > 0) return c.licences.Contains(element);
            return true;
        }

        public void Equip(int index)
        {
            if (index < 0 || index >= state.pc.inventory.Count) return;
            var s = state.pc.inventory[index];
            var d = db.Item(s.id);
            if (d == null || string.IsNullOrEmpty(d.slot)) return;
            string slot = d.slot;
            var c = state.pc;
            if (InCombat && (slot == "body" || slot == "legs")) { Msg("Nie przebierzesz zbroi w trakcie walki.", MsgType.Bad); return; }
            if (d.tags.Contains("giant") && c.race != "drimhar") { Msg("To zbyt wielkie dla ciebie – wykonane dla olbrzyma.", MsgType.Bad); return; }
            if (c.race == "drimhar" && (slot == "body" || slot == "legs" || slot == "head") && !d.tags.Contains("giant") && !d.tags.Contains("fits_all"))
            { Msg("Olbrzym nie zmieści się w zbroi dla zwykłych ludzi. Szukaj pancerzy drimharskich.", MsgType.Bad); return; }
            // dwuręczna broń zwalnia drugą rękę
            if (slot == "weapon" && d.weapon != null && d.weapon.twoHanded && c.equip.ContainsKey("offhand") && c.equip["offhand"] != null) Unequip("offhand", false);
            if (slot == "offhand")
            {
                var w = stats.Weapon;
                if (w != null && w.weapon != null && w.weapon.twoHanded) Unequip("weapon", false);
            }
            int at = c.inventory.IndexOf(s);
            ItemStack one;
            if (s.count > 1) one = s.TakeOne();                 // reszta stosu zostaje na swoim miejscu
            else { one = s; c.inventory.RemoveAt(at); }
            if (c.equip.TryGetValue(slot, out var old) && old != null) ReturnToInventory(old, Math.Min(at, c.inventory.Count));
            c.equip[slot] = one;
            Msg("Zakładasz: " + d.name + ".", MsgType.Info);
            stats.Recalc();
            if (state.mode == "local" && PlayerCanAct) EndPlayerAction(100);
        }

        public void Unequip(string slot, bool takeTurn = true, int insertAt = -1)
        {
            var c = state.pc;
            if (!c.equip.TryGetValue(slot, out var s) || s == null) return;
            c.equip.Remove(slot);
            ReturnToInventory(s, insertAt);
            stats.Recalc();
            Msg("Zdejmujesz: " + db.ItemName(s.id) + ".", MsgType.Info);
            if (takeTurn && state.mode == "local" && PlayerCanAct) EndPlayerAction(50);
        }

        public void UseHotbar(int slot, P2? target)
        {
            var c = state.pc;
            var slots = c.ActiveHotbar;
            if (slot < 0 || slot >= slots.Count) return;
            string h = slots[slot];
            if (string.IsNullOrEmpty(h)) return;
            if (h.StartsWith("i:"))
            {
                string id = h.Substring(2);
                int idx = c.inventory.FindIndex(x => x.id == id);
                if (idx < 0) { Msg("Brak przedmiotu: " + db.ItemName(id) + ".", MsgType.Bad); return; }
                UseInventoryItem(idx);
            }
        }

        // -------------------------------------------------- odpoczynek
        /// <summary>Niewidoczny wróg blokuje odpoczynek, gdy dojdzie do ciebie w tylu krokach: polujący (świadomy) – 16,
        /// nieświadomy (śpi, krąży po swoim kącie) – 6, przyczajony w zasadzce – tylko tuż obok (2 pola).
        /// Liczy się droga, nie odległość w linii prostej – szkielet za ścianą w sąsiedniej sali nie przeszkadza.
        /// Pułapki, rośliny i inne obiekty nie blokują odpoczynku.</summary>
        public const int RestHuntSteps = 16, RestLurkSteps = 6, RestSeenRange = 12;

        /// <summary>Kroki od gracza do każdego pola (BFS w 8 kierunkach, zamknięte, niezamknięte na klucz drzwi przechodnie); −1 = dalej niż limit.</summary>
        int[] StepsFromPlayer(int limit)
        {
            var m = level.map;
            var dist = new int[m.w * m.h];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<P2>();
            dist[m.I(player.x, player.y)] = 0; q.Enqueue(player.Pos);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                int dp = dist[m.I(p.x, p.y)];
                if (dp >= limit) continue;
                foreach (var d in P2.Dirs8)
                {
                    var n = p + d;
                    if (!m.In(n)) continue;
                    int ni = m.I(n.x, n.y);
                    if (dist[ni] >= 0) continue;
                    if (!m.TileWalkable(n.x, n.y)) continue;
                    var o = level.ObjectAt(n.x, n.y);
                    if (o != null && o.blocks && !(o.kind == "door" && !o.locked)) continue;
                    dist[ni] = dp + 1;
                    q.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>Nieruchome istoty (np. żmijorośl) groźne tylko we własnym zasięgu.</summary>
        bool StaticOutOfReach(Actor a)
        {
            if (!(a is MonsterActor m) || !m.def.tags.Contains("static")) return false;
            int d = P2.Cheb(a.Pos, player.Pos), reach = StaticAttackRange(m.def);
            return d > reach || (d > 1 && !Fov.LineOfSight(level, a.Pos, player.Pos));
        }

        /// <summary>Co nie pozwala odpocząć: widoczny wróg do 12 pól albo niewidoczny, który dojdzie do ciebie
        /// (świadomy – 16 kroków, nieświadomy – 6, w zasadzce – 2 pola). Null = można odpoczywać.</summary>
        public string RestThreat(out Actor who)
        {
            who = null;
            if (level == null) return null;
            int[] steps = null;
            string lurk = null; int lurkSteps = int.MaxValue;
            foreach (var a in level.actors)
            {
                if (a.dead || a == player || !IsHostileToPlayer(a)) continue;
                int cheb = P2.Cheb(a.Pos, player.Pos);
                if (cheb > RestHuntSteps) continue;
                if (StaticOutOfReach(a)) continue;
                var m = a as MonsterActor;
                if (CanSee(a))
                {
                    if (cheb > RestSeenRange) continue;
                    who = a;
                    return "Nie odpoczniesz – w pobliżu jest wróg (" + (m != null ? m.def.name : a.name) + ").";
                }
                bool ambush = m != null && m.def.ai == "ambush" && !m.aware;
                if (ambush) { if (cheb <= 2 && cheb < lurkSteps) { lurkSteps = cheb; who = a; } continue; }
                if (steps == null) steps = StepsFromPlayer(RestHuntSteps);
                int s = steps[level.map.I(a.x, a.y)];
                if (s < 0) continue;
                bool hunting = m == null || m.aware;
                if (s <= (hunting ? RestHuntSteps : RestLurkSteps) && s < lurkSteps) { lurkSteps = s; who = a; }
            }
            if (who != null) lurk = "Czujesz, że coś czai się w pobliżu (" + lurkSteps + " " + U.Plural(lurkSteps, "krok", "kroki", "kroków") + " stąd).";
            return lurk;
        }

        public bool CanRest(out string reason)
        {
            reason = null;
            // w zamkniętej celi nic cię nie dosięgnie – liczy się tylko ktoś tuż przy kracie
            if (InJailCell)
            {
                foreach (var a in level.actors) if (!a.dead && IsHostileToPlayer(a) && P2.Cheb(a.Pos, player.Pos) <= 1) { reason = "Ktoś stoi tuż przy kracie – nie zaśniesz."; return false; }
                return true;
            }
            if (HazardAt(player.x, player.y)) { reason = "Nie odpoczniesz, stojąc w lawie."; return false; }
            reason = RestThreat(out _);
            return reason == null;
        }

        /// <summary>Co przerywa trwający odpoczynek: wróg, którego widzisz (poza nieruchomymi poza zasięgiem), albo ktoś tuż obok.</summary>
        bool RestInterrupted()
        {
            if (InJailCell) return HostileAdjacent();
            foreach (var a in level.actors)
            {
                if (a.dead || a == player) continue;
                bool hostile = IsPotentiallyHostileToPlayer(a, includeAmbush: false);
                if (!hostile || StaticOutOfReach(a)) continue;
                if (CanSee(a) || P2.Cheb(a.Pos, player.Pos) <= 1) return true;
            }
            return false;
        }

        static double FoodAfterTurn(double food, double hours, float hungerSaving)
        {
            double remaining = food - 2.5 * hours * (1 - U.Clamp(hungerSaving, 0, 0.8f));
            return remaining > 1e-9 ? remaining : 0;
        }
        static double FatigueAfterTurn(double fatigue, double hours, int sleepQuality) => Math.Max(0, Math.Min(100, fatigue + 3 * hours) - 0.25 * sleepQuality);

        // Podczas odpoczynku trzymamy pełną precyzję do końca akcji, aby np. 20 Sytości po 8 h dawało dokładnie 0.
        sealed class RestProgress
        {
            double food, fatigue;
            readonly int sleepQuality;
            public bool Sleep => sleepQuality > 0;

            public RestProgress(CharacterData c, bool sleep, int quality)
            { food = c.food; fatigue = c.fatigue; sleepQuality = sleep ? quality : 0; }

            public float AdvanceFood(float current, double hours, float hungerSaving)
            {
                if ((float)food != current) food = current; // np. posiłek od klucznika
                food = FoodAfterTurn(food, hours, hungerSaving);
                return (float)food;
            }

            public float AdvanceFatigue(float current, double hours)
            {
                if ((float)fatigue != current) fatigue = current;
                fatigue = FatigueAfterTurn(fatigue, hours, sleepQuality);
                return (float)fatigue;
            }
        }

        /// <summary>Czekanie lub sen przez określoną liczbę minut gry, niezależnie od Szybkości.</summary>
        public void Rest(int minutes, bool sleep, int qualityMult = 1)
        {
            if (!PlayerCanAct) return;
            if (!CanRest(out var why)) { Msg(why, MsgType.Bad); return; }
            int turns = minutes * 60 / db.config.secondsPerTurn;
            var c = state.pc;
            var rest = new RestProgress(c, sleep, qualityMult);
            bool raidBefore = state.raid != null;
            int done = 0;
            for (int i = 0; i < turns; i++)
            {
                player.nextTime = now + TurnTicks;
                RunUntilPlayer(rest);
                MaybeBark();
                done++;
                if (player.dead || gameOver) return;
                if (sleep && c.food > 0 && i % 4 == 0) Heal(player, qualityMult, false);
                if (!raidBefore && state.raid != null) { Msg(sleep ? "Budzą cię rogi alarmowe!" : "Słychać rogi alarmowe!", MsgType.Bad); break; }   // napad przerywa sen i czekanie
                if (RestInterrupted()) { Msg("Odpoczynek przerwany – zbliża się wróg!", MsgType.Bad); break; }
            }
            int elapsedMinutes = done * db.config.secondsPerTurn / 60;
            if (sleep)
            {
                int hours = elapsedMinutes / 60;
                foreach (var el in GameDB.Elements) c.strain[el] = Math.Max(0, U.GetOr(c.strain, el) - hours * 1.5f * qualityMult);
                Msg("Śpisz " + DurEnd(elapsedMinutes) + (qualityMult > 1 ? " Wygodne łóżko dobrze ci robi." : ""), MsgType.Info);
                if (c.food <= 0) Msg("Budzisz się z pustym żołądkiem. Głód zacznie odbierać ci zdrowie.", MsgType.Bad);
            }
            else Msg("Czekasz " + DurEnd(elapsedMinutes), MsgType.Info);
            stats.Recalc();
        }

        /// <summary>Prognoza spokojnego odpoczynku, z uwzględnieniem zmian głodu i zmęczenia.</summary>
        public struct RestForecast { public int hpGain, energyGain; public float fatigueAfter, foodAfter, strainDrop; }
        public RestForecast ForecastRest(int minutes, bool sleep, int qualityMult = 1)
        {
            var c = state.pc;
            int secondsPerTurn = db.config.secondsPerTurn;
            int turns = minutes * 60 / secondsPerTurn;
            double hours = secondsPerTurn / 3600.0;
            var rest = new RestProgress(c, sleep, qualityMult);
            float food = c.food, fatigue = c.fatigue;
            int hp = c.hp, energy = c.energy;
            float hpAcc = regenAcc, enAcc = energyAcc;
            var projected = new Stats(db, state);
            int hibernationTurns = player.GetStatus("hibernation")?.turns ?? 0;
            float hungerSaving = projected.Mod("hunger_saving");
            long nowSeconds = (long)NowMinutes * 60 + state.time.second;
            var time = new TimeState { minute = state.time.minute, second = state.time.second };
            bool hasBreath = level != null && c.kainerGifts.Contains("breath");
            var j = state.jail;
            bool fedInJail = InJailCell;
            for (int i = 0; i < turns; i++)
            {
                Calendar.AddSeconds(time, secondsPerTurn);
                float hpRate = projected.HpRegenPer100Turns * (hasBreath && (level.dark || Calendar.IsNight(time)) ? 1.5f : 1f);
                RestoreOverTime(ref hp, ref hpAcc, hpRate / 100f, projected.MaxHp);
                RestoreOverTime(ref energy, ref enAcc, projected.EnergyRegenPer100Turns / 100f, projected.MaxEnergy);
                float nextFood = rest.AdvanceFood(food, hours, i < hibernationTurns ? hungerSaving : 0);
                if (fedInJail && nowSeconds + (i + 1L) * secondsPerTurn < j.releaseAt * 60L) nextFood = Math.Max(35, nextFood);
                float nextFatigue = rest.AdvanceFatigue(fatigue, hours);
                if (Stats.HungerCondition(nextFood) != Stats.HungerCondition(food) || Stats.FatigueCondition(nextFatigue) != Stats.FatigueCondition(fatigue))
                    projected.Recalc(nextFood, nextFatigue);
                food = nextFood;
                fatigue = nextFatigue;
                if (sleep && food > 0 && i % 4 == 0) hp += qualityMult;
                hp = Math.Min(projected.MaxHp, hp);
                energy = Math.Min(projected.MaxEnergy, energy);
            }
            return new RestForecast
            {
                hpGain = Math.Max(0, hp - c.hp),
                energyGain = Math.Max(0, energy - c.energy),
                fatigueAfter = fatigue,
                foodAfter = food,
                strainDrop = 0.04f * turns + (sleep ? turns * secondsPerTurn / 3600 * 1.5f * qualityMult : 0),
            };
        }

        // -------------------------------------------------- religia
        /// <summary>Łaska własnego boga (modlitwa, kapłan tego boga): 600 + 10 × Wiara tur.</summary>
        public int OwnBlessingTurns => 600 + (int)state.pc.faith * 10;
        public const int ForeignBlessingTurns = 600, OwnBlessingPrice = 15, ForeignBlessingPrice = 40;

        /// <summary>Jedna łaska naraz: nowa zastępuje łaskę innego boga (inaczej dało się zebrać pięć łask, objeżdżając świątynie).</summary>
        public void GiveBlessing(GodDef g, int turns)
        {
            if (g == null || string.IsNullOrEmpty(g.blessing)) return;
            var old = player.statuses.Find(s => s.id != g.blessing && IsBlessing(s.id));
            if (old != null)
            {
                player.statuses.RemoveAll(s => s.id != g.blessing && IsBlessing(s.id));
                Msg((db.Status(old.id)?.name ?? "Dawna łaska") + " gaśnie – nowa łaska zajmuje jej miejsce.", MsgType.Info);
            }
            AddStatus(player, g.blessing, turns);
            stats.Recalc();
        }

        public void ChangeFaith(float delta)
        {
            var c = state.pc;
            if (string.IsNullOrEmpty(c.god)) return;
            float before = c.faith;
            c.faith = U.Clamp(c.faith + delta, 0, 100);
            if (Math.Abs(c.faith - before) >= 1) Msg("Wiara w " + db.GodGen(c.god) + (delta > 0 ? " rośnie" : " słabnie") + " (" + (int)c.faith + ").", delta > 0 ? MsgType.Good : MsgType.Bad);
            CheckPriestMark();
        }

        void Pray(MapObject altar)
        {
            var c = state.pc;
            var g = db.God(altar.data);
            if (g == null) return;
            if (g.forbidden)
            {
                Msg("Ołtarz Kainera. Czujesz chłód, który wysysa ciepło z kości. Lepiej go zniszczyć.", MsgType.Bad);
                pendingAltar = altar;
                OnOpenScreen?.Invoke("kainer_altar");
                return;
            }
            pendingAltar = altar;
            OnOpenScreen?.Invoke("altar");
        }
        public MapObject pendingAltar;

        public const int FaithPrayerGain = 3, FaithOfferingMax = 5, FaithDecayAfterDays = 5;
        /// <summary>Wiara za modlitwę przy ołtarzu swojego boga: +3, ofiara dodaje do +5 (1 za każde 10 talorów).</summary>
        public float PrayerFaithGain(int offering) => FaithPrayerGain + Math.Min(FaithOfferingMax, Math.Max(0, offering) / 10f);
        /// <summary>Ile dni temu modliłeś się przy ołtarzu swojego boga (−1 = nigdy).</summary>
        public int DaysSincePrayer => Var("prayed_day") > 0 ? state.time.day + 1 - Var("prayed_day") : -1;
        /// <summary>Czy wiara właśnie słabnie (powyżej 50 i co najmniej 5 dni bez modlitwy) – to samo, co sprawdza <see cref="FaithUpkeep"/>.</summary>
        public bool FaithDecaying
        {
            get
            {
                var c = state.pc;
                if (string.IsNullOrEmpty(c.god) || c.faith <= 50) return false;
                int since = DaysSincePrayer;
                if (since >= 0) return since >= FaithDecayAfterDays;
                return Var("faith_grace") > 0 && state.time.day + 1 - Var("faith_grace") >= FaithDecayAfterDays;
            }
        }

        /// <summary>Raz na dobę: żarliwość powyżej 50 gaśnie bez praktyki – po 5 dniach bez modlitwy wiara spada o 1 dziennie (do 50).</summary>
        void FaithUpkeep()
        {
            var c = state.pc;
            if (string.IsNullOrEmpty(c.god) || c.faith <= 50) return;
            int since = DaysSincePrayer;
            if (since >= 0 && since < FaithDecayAfterDays) return;
            if (since < 0 && Var("faith_grace") == 0) { SetVar("faith_grace", state.time.day + 1); return; }   // nowa gra / stary zapis – liczymy od dziś
            if (since < 0 && state.time.day + 1 - Var("faith_grace") < FaithDecayAfterDays) return;
            c.faith = Math.Max(50, c.faith - 1);
            if ((int)c.faith % 5 == 0) Msg("Dawno nie {g:modliłeś|modliłaś} się przy ołtarzu " + db.GodGen(c.god) + " – twoja wiara słabnie (" + (int)c.faith + ").", MsgType.Info);
        }

        /// <summary>Modlitwa przy ołtarzu – raz na dobę błogosławieństwo, wzrost wiary, odpuszczenie piętna.</summary>
        public void PrayAt(MapObject altar, int offering)
        {
            var c = state.pc;
            var g = db.God(altar.data);
            if (g == null) return;
            if (offering > 0)
            {
                if (c.gold < offering) { Msg("Nie masz tylu monet.", MsgType.Bad); return; }
                c.gold -= offering;
            }
            if (string.IsNullOrEmpty(c.god))
            {
                Msg("Modlisz się do " + db.GodGen(g.id) + ". " + g.title + ".", MsgType.Lore);
                if (offering > 0) Msg("Składasz ofiarę.", MsgType.Info);
            }
            else if (c.god == g.id)
            {
                string key = "prayed_day";
                // raz na dobę – także z ofiarą (wcześniej każda ofiara pozwalała modlić się znowu: wiarę dało się kupić)
                if (Var(key) == state.time.day + 1)
                {
                    Msg("{g:Modliłeś|Modliłaś} się już dziś. " + g.name + " nie lubi natręctwa." + (offering > 0 ? " Ofiarę zachowaj na jutro." : ""), MsgType.Info);
                    if (offering > 0) c.gold += offering;
                    return;
                }
                SetVar(key, state.time.day + 1);
                ChangeFaith(PrayerFaithGain(offering));
                if (!string.IsNullOrEmpty(g.blessing)) GiveBlessing(g, OwnBlessingTurns);
                string el = g.element;
                if (!string.IsNullOrEmpty(el)) c.strain[el] = Math.Max(0, U.GetOr(c.strain, el) - 25);
                Msg(g.name + " wysłuchuje twojej modlitwy. Piętno " + GameDB.ElementName(el) + " słabnie.", MsgType.Good);
            }
            else
            {
                Msg("Oddajesz cześć " + db.GodDat(g.id) + ", choć twoim patronem jest " + (db.God(c.god)?.name ?? c.god) + ".", MsgType.Info);
                if (offering > 0 && !string.IsNullOrEmpty(g.element)) c.strain[g.element] = Math.Max(0, U.GetOr(c.strain, g.element) - offering / 2f);
            }
            if (level != null && level.settlement) state.lastShrine = level.locationId;
            Msg("Twoja dusza będzie tu wracać, jeśli polegniesz.", MsgType.Info);
            stats.Recalc();
            EndPlayerAction(300);
        }

        public void DesecrateKainerAltar(MapObject altar)
        {
            if (altar.used) return;
            altar.used = true;
            SaveObjectState(altar);
            Msg("Rozbijasz ołtarz Kainera. Coś w ciemności wyje z gniewu.", MsgType.Good);
            if (altar.open && KainerDebt > 0) { SetVar("kainer_debt", KainerDebt - 1); Msg(Substitute("Rozbijasz kamień, przy którym {g:klękałeś|klękałaś} – część Długu wobec Kainera gaśnie."), MsgType.Good); }
            ChangeFaith(5);
            GainXp(40, "zniszczenie ołtarza");
            SetVar("kainer_altars", Var("kainer_altars") + 1);
            OnFlagHook();
            EndPlayerAction(200);
        }

        // -------------------------------------------------- rozwój postaci
        /// <summary>Najwyższa wartość bazowa atrybutu, do której podnoszą go punkty z awansów (premie z przedmiotów, run i stanów mogą ją przekroczyć).</summary>
        public const int AttrMaxBase = 30;

        public bool RaiseAttribute(string attr)
        {
            var c = state.pc;
            if (c.attrPoints <= 0) return false;
            if (U.GetOr(c.attrs, attr) >= AttrMaxBase) { Msg(GameDB.AttrName(attr) + " osiągnęła maksimum z awansów (" + AttrMaxBase + ").", MsgType.Info); return false; }
            c.attrs[attr] = U.GetOr(c.attrs, attr) + 1;
            c.attrPoints--;
            stats.Recalc();
            Msg(GameDB.AttrName(attr) + " wzrasta do " + c.attrs[attr] + ".", MsgType.Good);
            return true;
        }

        /// <summary>Cofnięcie punktu rozdanego przed chwilą (panel postaci pilnuje, by cofać tylko świeżo dodane).</summary>
        public bool LowerAttribute(string attr)
        {
            var c = state.pc;
            if (U.GetOr(c.attrs, attr) <= 1) return false;
            c.attrs[attr] = U.GetOr(c.attrs, attr) - 1;
            c.attrPoints++;
            stats.Recalc();
            return true;
        }

        public string CanLearnTalent(string id)
        {
            var c = state.pc;
            var ab = db.Ability(id);
            if (ab == null) return "Brak zdolności.";
            if (c.abilities.Contains(id)) return "Już znasz.";
            if (c.level < ab.reqLevel) return "Wymagany poziom " + ab.reqLevel + ".";
            if (c.talentPoints <= 0) return "Brak punktów talentu.";
            if (ab.kind == "spell" && !string.IsNullOrEmpty(ab.element) && !CanLearnElement(ab.element)) return "Twoje Znamię wiąże cię z innym żywiołem.";
            return null;
        }

        /// <summary>Ile talentów postać może jeszcze kiedyś wybrać za punkty (bez znanych i bez zaklęć niezgodnych ze Znamieniem; wymagany poziom nie gra roli).</summary>
        public int TalentsLeftToLearn()
        {
            int n = 0;
            foreach (var id in AvailableTalents())
            {
                var ab = db.Ability(id);
                if (ab == null || state.pc.abilities.Contains(id)) continue;
                if (ab.kind == "spell" && !string.IsNullOrEmpty(ab.element) && !CanLearnElement(ab.element)) continue;
                n++;
            }
            return n;
        }

        public List<string> AvailableTalents()
        {
            var res = new List<string>();
            var c = state.pc;
            var prof = db.professions.TryGetValue(c.profession, out var p) ? p : null;
            if (prof != null) foreach (var t in prof.talents) if (!res.Contains(t)) res.Add(t);
            if (db.professions.TryGetValue("general", out var gen)) foreach (var t in gen.talents) if (!res.Contains(t)) res.Add(t);
            // kapłani i guślarze – zaklęcia znanych żywiołów
            bool wild = prof != null && prof.wildMage;
            foreach (var g in db.gods.Values)
            {
                if (g.forbidden) continue;
                bool known = c.licences.Contains(g.element);
                bool hasSpell = false;
                foreach (var s in g.spells) if (c.abilities.Contains(s)) hasSpell = true;
                if (known || (wild && hasSpell)) foreach (var s in g.spells) if (!res.Contains(s)) res.Add(s);
            }
            return res;
        }

        /// <summary>Talenty do nauki w grupach (profesji, zaklęcia, ogólne), w każdej od najniższego wymaganego poziomu. Bez już znanych.</summary>
        public List<KeyValuePair<string, List<string>>> TalentGroups()
        {
            var c = state.pc;
            var avail = AvailableTalents();
            var prof = db.professions.TryGetValue(c.profession, out var p) ? p : null;
            var gen = db.professions.TryGetValue("general", out var g0) ? g0 : null;
            var own = new List<string>(); var spells = new List<string>(); var general = new List<string>();
            foreach (var id in avail)
            {
                if (c.abilities.Contains(id) || db.Ability(id) == null) continue;
                if (prof != null && prof.talents.Contains(id)) own.Add(id);
                else if (gen != null && gen.talents.Contains(id)) general.Add(id);
                else spells.Add(id);
            }
            var pl = PolishCompare;
            Comparison<string> byLevel = (a, b) =>
            {
                var da = db.Ability(a); var dbb = db.Ability(b);
                int cmp = da.reqLevel.CompareTo(dbb.reqLevel);
                return cmp != 0 ? cmp : pl.Compare(da.name ?? a, dbb.name ?? b, System.Globalization.CompareOptions.IgnoreCase);
            };
            own.Sort(byLevel); spells.Sort(byLevel); general.Sort(byLevel);
            var res = new List<KeyValuePair<string, List<string>>>();
            if (own.Count > 0) res.Add(new KeyValuePair<string, List<string>>("Talenty profesji" + (prof != null ? " – " + prof.name : ""), own));
            if (spells.Count > 0) res.Add(new KeyValuePair<string, List<string>>("Zaklęcia", spells));
            if (general.Count > 0) res.Add(new KeyValuePair<string, List<string>>("Talenty ogólne", general));
            return res;
        }

        public bool LearnTalent(string id)
        {
            string err = CanLearnTalent(id);
            if (err != null) { Msg(err, MsgType.Bad); return false; }
            state.pc.talentPoints--;
            LearnAbility(id, true);
            return true;
        }

        public void LearnAbility(string id, bool announce)
        {
            var c = state.pc;
            if (c.abilities.Contains(id)) return;
            var ab = db.Ability(id);
            if (ab == null) return;
            c.abilities.Add(id);
            if (ab.kind != "passive")
            {
                var slots = c.ActiveHotbar;
                int free = slots.IndexOf("");
                if (free < 0)
                {
                    slots = c.hotbarPage == 0 ? c.altHotbar : c.hotbar;
                    free = slots.IndexOf("");
                }
                if (free >= 0) slots[free] = "a:" + id;
            }
            if (announce) Msg("Nowa zdolność: " + ab.name + "!", MsgType.Good);
            stats?.Recalc();
        }

        public string fragmentItem { get; private set; }

        /// <summary>Dlaczego z fragmentu nie da się niczego nauczyć (null = można).</summary>
        public string FragmentBlocker()
        {
            if (fragmentItem == null || CountItem(fragmentItem) == 0) return "Brakuje tekstu do odczytania.";
            var prof = db.professions.TryGetValue(state.pc.profession, out var p) ? p : null;
            if (state.pc.licences.Count == 0 && (prof == null || !prof.wildMage))
                return "Do odczytania formuły potrzebujesz Znamienia kapłana albo daru guślarza.";
            int min = db.Item(fragmentItem).use.learnMagicMin;
            if (min > 0 && stats.Skill("magic") < min) return "Odczytanie tego tekstu wymaga Magii " + min + ".";
            return null;
        }

        public List<string> FragmentSpells()
        {
            var res = new List<string>();
            foreach (var g in db.gods.Values)
            {
                if (g.forbidden) continue;
                for (int i = 0; i < g.spells.Count && i < 3; i++)
                {
                    var ab = db.Ability(g.spells[i]);
                    if (ab == null || state.pc.abilities.Contains(ab.id)) continue;
                    if (!CanLearnElement(ab.element)) continue;
                    res.Add(ab.id);
                }
            }
            return res;
        }

        public bool LearnFromFragment(string spellId)
        {
            string why = FragmentBlocker();
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            if (!FragmentSpells().Contains(spellId)) return false;
            why = SpellLearnBlocker(db.Ability(spellId));
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            if (!RemoveItem(fragmentItem, 1)) return false;
            fragmentItem = null;
            LearnAbility(spellId, true);
            Msg("Odczytujesz lanarską formułę.", MsgType.Magic);
            GainXp(30, "lanarska inkantacja");
            return true;
        }

        public void ToggleStealth()
        {
            if (!PlayerCanAct) return;
            if (player.Has("stealth")) { BreakStealth(); Msg("Przestajesz się skradać.", MsgType.Info); return; }
            // w walce do cienia prowadzi tylko Zniknięcie (płatne, z odnowieniem) – samo jego poznanie nie otwiera skradania klawiszem X
            if (InCombatVisibleEnemy() && !player.Has("smoke_cover")) { Msg("Nie ukryjesz się, gdy wróg patrzy." + (state.pc.abilities.Contains("vanish") ? " Użyj Zniknięcia." : ""), MsgType.Bad); return; }
            AddStatus(player, "stealth", 9999);
            EndPlayerAction(100);
        }
    }
}
