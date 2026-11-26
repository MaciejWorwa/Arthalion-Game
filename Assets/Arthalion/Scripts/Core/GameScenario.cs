// Arthalion RPG - starcia z celem: bród (przeprowadź wóz), obóz (zatrzymaj posłańca przed dzwonem),
// krypta (przerwij rytuał albo chroń przewodnika). Sens mają ustawienie, odrzut i unieruchomienie.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public class ScenarioRun
        {
            public string id, returnLoc;
            public int turn, progress, runnerDelay, convoyAmbushes;
            public bool resolved, triggered, alarm, ritualStopped, ritualDone, guideDead, runnerCaught, wagonStuck;
        }
        public ScenarioRun scen;
        public const int RitualGoal = 150;   // każdy śpiewający kultysta dodaje 1 na turę (trzech – 50 tur)

        public bool InScenario => scen != null && level != null && level.scenario == scen.id;

        /// <summary>Wejście na mapę sceny (akcja DSL scenario:id). Po wyjściu gracz wraca do osady.</summary>
        public void StartScenario(string id)
        {
            if (level == null || state.mode != "local") return;
            string ret = level.scenario != null ? scen?.returnLoc : state.location;
            if (dialogue != null) EndDialogue();
            SaveLevelState();
            state.mode = "local";
            wards.Clear();
            level = Gen.GenerateScenario(id, state.seed + state.time.day * 31 + Rng.Hash(id), Calendar.IsWinter(state.time), db.Location(ret)?.biome);
            tempLevelState = new LevelState();
            PlacePlayer("start");
            scen = new ScenarioRun { id = id, returnLoc = ret };
            SetupScenario();
            PlaceCompanion();
            UpdateVisibility();
            OnLevelChanged?.Invoke();
        }

        MonsterActor SpawnRole(string monster, P2 at, string role, bool aware = true)
        {
            var m = SpawnMonster(monster, at.x, at.y, true);
            if (m == null) return null;
            m.role = role; m.aware = aware;
            if (aware) m.lastSeen = player.Pos;
            if (role == "escort" || role == "guide" || role == "dune_guard") { m.summoned = true; m.faction = Faction.Player; }
            return m;
        }

        void SpawnGroup(string monster, int n, P2 at, string role)
        {
            for (int i = 0; i < n; i++) SpawnRole(monster, new P2(at.x + rng.Range(-1, 1), at.y + rng.Range(-1, 1)), role);
        }

        void SetupScenario()
        {
            var mk = level.marks;
            switch (scen.id)
            {
                case "ford":
                    SpawnRole("merchant_wagon", mk["wagon"], "escort");
                    SpawnGroup("bandit", 2, mk["east"], "raider");
                    Msg("Wóz Tobiasza stoi przed brodem, woły parskają. Na drugim brzegu w trzcinach coś się rusza. Przeprowadź wóz na wschodni brzeg – woły nie ruszą, gdy obok jest napastnik.", MsgType.Quest);
                    break;
                case "convoy":
                    var wagon = SpawnRole("merchant_wagon", mk["wagon"], "escort");
                    wagon.name = "Wóz zaopatrzeniowy";
                    Msg("Pod płótnem leżą worki mąki, beczki solonego mięsa i skrzynie grotów. Osłoń wóz aż do Żelaznego Fortu. Woźnica zatrzyma woły, gdy napastnik podejdzie zbyt blisko.", MsgType.Quest);
                    break;
                case "dune_caravan":
                    SpawnRole("merchant_wagon", mk["wagon"], "escort").name = "Wóz z wodą";
                    SpawnRole("dune_guard_nahir", mk["dune_guard"], "dune_guard");
                    SpawnRole("scorpion_rider", mk["north"], "raider");
                    Msg("Nahir wskazuje włócznią północną wydmę. Zza grzbietu wychodzi skorpioni jeździec. Broń wozu z wodą i przeprowadź go na drugi koniec szlaku.", MsgType.Quest);
                    break;
                case "camp":
                    {
                        SpawnRole("bandit_runner", mk["runner"], "runner", false);
                        var leader = SpawnRole("bandit_leader", mk["leader"], null, false);
                        var c = mk["center"];
                        foreach (var off in new[] { new P2(4, 3), new P2(-2, 6), new P2(6, -4) }) SpawnRole("bandit", new P2(c.x + off.x, c.y + off.y), null, false);
                        SpawnRole("bandit_archer", new P2(c.x + 8, c.y + 1), null, false);
                        Msg("Obóz rozbójników. Przy ognisku siedzi chłopak z rogiem – posłaniec. Jeśli dobiegnie do dzwonu, z lasu zleci się reszta bandy.", MsgType.Quest);
                        break;
                    }
                default:
                    {
                        SpawnRole("guide_radosz", mk["guide"], "guide");
                        var cc = mk["circle"];
                        foreach (var p in new[] { new P2(cc.x, cc.y - 1), new P2(cc.x - 1, cc.y + 1), new P2(cc.x + 1, cc.y + 1) }) SpawnRole("ritualist", p, "ritualist", false);
                        SpawnRole("skeleton", new P2(cc.x - 4, cc.y + 3), null, false);
                        SpawnRole("skeleton", new P2(cc.x + 4, cc.y + 3), null, false);
                        Msg("Brat Radosz klęka w przedsionku i zaczyna modlitwę. Z północy dobiega śpiew – rytuał już trwa. Z bocznych nisz słychać skrobanie. Przerwij rytuał albo chroń przewodnika.", MsgType.Quest);
                        break;
                    }
            }
        }

        MonsterActor RoleActor(string role)
        {
            foreach (var a in level.actors) if (a is MonsterActor m && !m.dead && m.role == role) return m;
            return null;
        }

        bool AnyHostileAlive()
        {
            foreach (var a in level.actors) if (!a.dead && a != player && IsHostileToPlayer(a)) return true;
            return false;
        }

        /// <summary>Raz na turę świata – fale napastników, postęp rytuału, wynik sceny.</summary>
        void ScenarioTick()
        {
            if (!InScenario || scen.resolved) return;
            scen.turn++;
            var mk = level.marks;
            switch (scen.id)
            {
                case "ford":
                    {
                        if (scen.turn == 14) { SpawnRole("bandit", mk["north"], "raider"); SpawnRole("bandit_archer", new P2(mk["north"].x + 2, mk["north"].y), "raider"); Msg("Z północnego brzegu wybiegają kolejni – biegną prosto do wozu!", MsgType.Bad); }
                        if (scen.turn == 26) { SpawnRole("bandit", mk["west"], "raider"); SpawnRole("bandit", mk["south"], "raider"); Msg("Ktoś zachodzi wóz od tyłu!", MsgType.Bad); }
                        var w = RoleActor("escort");
                        if (w == null) { ResolveScenario(false); break; }
                        if (w.x >= mk["exit"].x) ResolveScenario(true);
                        break;
                    }
                case "convoy":
                    {
                        var wagon = RoleActor("escort");
                        if (wagon == null) { ResolveScenario(false); break; }
                        if (wagon.Pos == mk["exit"]) { ResolveScenario(true); break; }
                        if (scen.convoyAmbushes == 0 && wagon.x >= mk["first_ambush"].x - 6)
                        {
                            scen.convoyAmbushes++;
                            SpawnRole("bandit", mk["first_ambush"], "raider");
                            SpawnRole("bandit_archer", mk["first_ambush"] + new P2(1, 0), "raider");
                            Msg("We mgle widać łucznika i zbrojnego schodzących z północnego zbocza na trakt.", MsgType.Bad);
                        }
                        if (scen.convoyAmbushes == 1 && wagon.x >= mk["second_ambush"].x - 6)
                        {
                            scen.convoyAmbushes++;
                            SpawnRole("bandit", mk["second_ambush"], "raider");
                            SpawnRole("bandit", mk["second_ambush"] + new P2(1, 0), "raider");
                            Msg("Za zakrętem dezerterzy wychodzą zza skał i ruszają na wóz!", MsgType.Bad);
                        }
                        break;
                    }
                case "dune_caravan":
                    {
                        var wagon = RoleActor("escort");
                        if (wagon == null) { ResolveScenario(false); break; }
                        if (scen.convoyAmbushes == 0 && wagon.x >= mk["south"].x - 8)
                        {
                            scen.convoyAmbushes = 1;
                            SpawnRole("scorpion_rider", mk["south"], "raider");
                            Msg("Drugi skorpioni jeździec zachodzi wóz od południa!", MsgType.Bad);
                        }
                        if (wagon.Pos == mk["exit"] && !AnyHostileAlive()) ResolveScenario(true);
                        break;
                    }
                case "camp":
                    {
                        if (!scen.triggered)
                        {
                            foreach (var a in level.actors)
                                if (a is MonsterActor m && !m.dead && m.aware && IsHostileToPlayer(m) && ActorSees(m, player, m.def.sight)) { scen.triggered = true; break; }
                            var rn = RoleActor("runner");
                            if (rn != null && ActorSees(rn, player, rn.def.sight)) scen.triggered = true;
                            if (scen.triggered && rn != null) { rn.aware = true; scen.runnerDelay = 2; Msg("Posłaniec zrywa się od ogniska i sięga po róg – zaraz pobiegnie do dzwonu!", MsgType.Bad); }
                        }
                        if (!scen.alarm && !scen.runnerCaught && RoleActor("runner") == null && scen.turn > 0)
                        {
                            scen.runnerCaught = true;
                            Msg("Posłaniec nie dobiegł do dzwonu. Reszta bandy nie wie, co się dzieje w obozie.", MsgType.Good);
                        }
                        bool leaderAlive = false;
                        foreach (var a in level.actors) if (a is MonsterActor m && !m.dead && m.def.id == "bandit_leader") leaderAlive = true;
                        if (!leaderAlive) ResolveScenario(true);
                        break;
                    }
                default:
                    {
                        bool chanting = !scen.ritualStopped && !scen.ritualDone;   // umarli wstają, dopóki trwa śpiew
                        if (chanting && scen.turn == 14) { SpawnRole("skeleton", mk["westdoor"], "hunter"); Msg("Z zachodniej niszy wychodzi szkielet. Idzie na Radosza!", MsgType.Bad); }
                        if (chanting && scen.turn == 28) { SpawnRole("zombie", mk["eastdoor"], "hunter"); Msg("Wieko wschodniej trumny pęka. Umarły rusza na przewodnika.", MsgType.Bad); }
                        if (chanting && scen.turn == 42) { SpawnRole("ghoul", mk["westdoor"], "hunter"); Msg("Z zachodniej niszy wypełza ghul.", MsgType.Bad); }
                        if (!scen.guideDead && RoleActor("guide") == null) { scen.guideDead = true; Msg("Brat Radosz pada. Modlitwa milknie.", MsgType.Bad); }
                        if (!scen.ritualStopped && !scen.ritualDone)
                        {
                            int alive = 0, chant = 0;
                            foreach (var a in level.actors)
                            {
                                if (!(a is MonsterActor m) || m.dead || m.role != "ritualist") continue;
                                alive++;
                                if (Chanting(m)) chant++;
                            }
                            if (alive == 0)
                            {
                                scen.ritualStopped = true;
                                int fell = 0;
                                foreach (var a in level.actors)
                                    if (a is MonsterActor h && !h.dead && h.role == "hunter" && h.def.tags.Contains("undead") && rng.Chance(0.5)) { MarkDead(h, "#9a5cff"); fell++; }
                                Msg("Ostatni kultysta pada. Czarne świece gasną jedna po drugiej – rytuał przerwany." + (fell > 0 ? " Część umarłych rozsypuje się w proch." : ""), MsgType.Good);
                            }
                            else
                            {
                                scen.progress += chant;
                                if (scen.progress >= RitualGoal)
                                {
                                    scen.ritualDone = true;
                                    foreach (var a in level.actors) if (a is MonsterActor m && m.role == "ritualist") { m.role = null; m.aware = true; }
                                    var cc = mk["circle"];
                                    var aw = SpawnRole("awakened_sleeper", new P2(cc.x, cc.y - 2), null);
                                    Fx("spell", cc, cc, null, "#9a5cff", 2);
                                    Msg("Śpiew urywa się. Z ołtarza unosi się Uśpiony – oczy ma otwarte i puste. Rytuał się dopełnił.", MsgType.Bad);
                                }
                            }
                        }
                        if ((scen.ritualStopped || scen.ritualDone) && !AnyHostileAlive()) ResolveScenario(true);
                        break;
                    }
            }
        }

        public const int WagonStepBase = 180;
        int WagonStepCost(P2 p) => (int)(WagonStepBase * Math.Max(1f, level.map.MoveCost(p.x, p.y)));

        bool Chanting(MonsterActor m) => level.circle.Contains(m.Pos) && !m.Has("stun") && !m.Has("paralyze") && !m.Has("sleep") && !m.Has("fear");

        /// <summary>Tura istoty z rolą w scenie. −1 = zwykła tura (atak, ruch jak zawsze).</summary>
        int ScenarioMonsterTurn(MonsterActor m)
        {
            if (!InScenario) { m.role = null; return -1; }
            switch (m.role)
            {
                case "escort":
                    {
                        if (scen.resolved) return 100;
                        foreach (var a in level.actors)
                            if (!a.dead && a != m && P2.Cheb(a.Pos, m.Pos) <= 1 && AreHostile(a, m))
                            {
                                if (!scen.wagonStuck && CanSee(m)) Msg("Woły stają dęba – napastnik przy wozie!", MsgType.Bad);
                                scen.wagonStuck = true;
                                return 100;
                            }
                        scen.wagonStuck = false;
                        int i = level.route.IndexOf(m.Pos);
                        if (i < 0)
                        {
                            // wóz zszedł z trasy (np. odrzut) – wraca na najbliższe wolne pole drogi i jedzie dalej
                            int bi = -1, bd = int.MaxValue;
                            for (int k = 0; k < level.route.Count; k++)
                            {
                                var rp = level.route[k];
                                if (level.ActorAt(rp.x, rp.y) != null || level.Blocked(rp.x, rp.y)) continue;
                                int dd = P2.Cheb(rp, m.Pos);
                                if (dd <= bd) { bd = dd; bi = k; }
                            }
                            if (bi >= 0) StepActor(m, level.route[bi]);
                            return 100;
                        }
                        if (i + 1 >= level.route.Count) return 100;
                        var next = level.route[i + 1];
                        // ciężki wóz z wołami: pole na ~1,8 tury, w wodzie brodu wolniej (koszt terenu) – gracz zdąży go dogonić i osłonić
                        if (level.ActorAt(next.x, next.y) == null && !level.Blocked(next.x, next.y)) { StepActor(m, next); return WagonStepCost(next); }
                        return 100;
                    }
                case "guide":
                    {
                        Actor foe = null;
                        foreach (var a in level.actors) if (!a.dead && P2.Cheb(a.Pos, m.Pos) <= 1 && AreHostile(a, m)) { foe = a; break; }
                        if (foe != null) { m.flipX = foe.x < m.x; Attack(m, foe); }
                        return 100;
                    }
                case "dune_guard":
                    {
                        var wagon = RoleActor("escort");
                        if (scen.resolved || wagon == null) return 100;
                        Actor threat = null;
                        int nearest = 8;
                        foreach (var a in level.actors)
                        {
                            if (a.dead || !AreHostile(m, a)) continue;
                            int distance = P2.Cheb(m.Pos, a.Pos);
                            if (distance < nearest) { nearest = distance; threat = a; }
                        }
                        if (nearest == 1) Attack(m, threat);
                        else if (threat != null) MoveToward(m, threat.Pos);
                        else if (m.y == wagon.y || P2.Cheb(m.Pos, wagon.Pos) > 2)
                            MoveToward(m, wagon.Pos + new P2(0, -1));
                        return 100;
                    }
                case "runner":
                    {
                        if (!scen.triggered || scen.alarm) return scen.alarm ? -1 : 100;
                        if (scen.runnerDelay > 0) { scen.runnerDelay--; return 100; }   // chwyta róg, zrywa się od ogniska
                        var bell = level.marks["bell"];
                        if (P2.Cheb(m.Pos, bell) <= 1) { RingAlarm(m); return 100; }
                        if (m.Has("root")) return 100;
                        MoveToward(m, bell);
                        return 100;
                    }
                case "ritualist":
                    {
                        if (Chanting(m))
                        {
                            if (rng.Chance(0.15) && CanSee(m)) Fx("warn", m.Pos, m.Pos, null, "#9a5cff");
                            return 100;
                        }
                        if (m.Has("root") || m.Has("stun")) return 100;
                        P2? best = null;
                        foreach (var p in level.circle) if (level.ActorAt(p.x, p.y) == null && (best == null || P2.Cheb(m.Pos, p) < P2.Cheb(m.Pos, best.Value))) best = p;
                        if (best != null) MoveToward(m, best.Value);
                        return 100;
                    }
            }
            return -1;
        }

        /// <summary>Napastnicy w scenie wolą cel sceny (wóz, przewodnika) – chyba że stoisz tuż obok i zajmujesz ich sobą.</summary>
        Actor ScenarioRetarget(MonsterActor m, Actor target)
        {
            if (!InScenario || (m.role != "raider" && m.role != "hunter")) return target;
            var prey = RoleActor(m.role == "raider" ? "escort" : "guide");
            if (prey == null) return target;
            if (target == player && P2.Cheb(m.Pos, player.Pos) <= 1 && P2.Cheb(m.Pos, prey.Pos) > 1 && rng.Chance(0.75)) return player;   // zastąp im drogę – zajmą się tobą
            if (scen.id == "dune_caravan" && P2.Cheb(m.Pos, prey.Pos) > 1)
            {
                var guard = RoleActor("dune_guard");
                if (guard != null && P2.Cheb(m.Pos, guard.Pos) <= 1) return guard;
            }
            m.aware = true;
            return prey;
        }

        void RingAlarm(MonsterActor runner)
        {
            scen.alarm = true;
            runner.role = null;
            Fx("spell", level.marks["bell"], level.marks["bell"], null, "#ffd27a", 3);
            Msg("BIM! BIM! Posłaniec dopada dzwonu. Z lasu odpowiadają gwizdy – nadciąga reszta bandy!", MsgType.Bad);
            var r = level.marks["reinf"];
            for (int i = 0; i < 4; i++) SpawnRole(i == 3 ? "bandit_archer" : "bandit", new P2(r.x + i - 2, r.y), null);
            foreach (var a in level.actors)
                if (a is MonsterActor m && !m.dead && IsHostileToPlayer(m)) { m.aware = true; m.lastSeen = player.Pos; AddStatus(m, "battle_fury", 20); }
        }

        void ResolveScenario(bool good)
        {
            scen.resolved = true;
            switch (scen.id)
            {
                case "ford":
                    if (good)
                    {
                        RunScript("flag:ford_wagon_saved;flag:ford_done;gold:220;rep:antryian:5", null);
                        Msg("Wóz wjeżdża na wschodni brzeg. Tobiasz ociera czoło: „Bez ciebie leżałbym w trzcinach razem z towarem. Na Święto Plonów rozkładam się z kramem – dla ciebie zawsze taniej.”", MsgType.Good);
                    }
                    else
                    {
                        RunScript("flag:ford_wagon_lost;flag:ford_done;gold:40", null);
                        Msg("Wóz przewraca się do wody, beczki płyną z nurtem. Tobiasz ratuje tylko sakiewkę i wciska ci kilka monet: „Za fatygę. Żyję – to też coś.”", MsgType.Bad);
                    }
                    RetreatRaiders();
                    break;
                case "convoy":
                    if (good)
                    {
                        RunScript("flag:convoy_delivered;discover:zelazny_fort;complete:sq_front_convoy", null);
                        Msg("Straż Żelaznego Fortu przejmuje wóz i zapasy dla wojsk na Rubieżach. Idź drogą do fortu.", MsgType.Good);
                    }
                    else
                    {
                        RunScript("flag:convoy_lost", null);
                        FailQuest("sq_front_convoy", "Wóz został stracony na Mglistej Przełęczy. Żywność i wyposażenie nie dotarły do Żelaznego Fortu.");
                        Msg("Transport przepadł. Wróć do Hondfell.", MsgType.Bad);
                    }
                    RetreatRaiders();
                    return;
                case "dune_caravan":
                    if (!good)
                    {
                        FailQuest("sq_dune_caravan", "Karawana przepadła na pustynnym szlaku. Ludzie na skraju Barin-Amal nie dostali wody.");
                        Msg("Karawana z wodą przepadła. Wróć do Ashdath.", MsgType.Bad);
                    }
                    else
                    {
                        RunScript("flag:dune_caravan_saved", null);
                        if (RoleActor("dune_guard") != null)
                        {
                            RunScript("give:dune_guardian_spear:1;complete:sq_dune_caravan", null);
                            Msg("Nahir wyciąga ku tobie włócznię. „Nie raz odganiała skorpiony. Dziś wóz dojechał dzięki tobie. Weź ją i niech dalej strzeże ludzi na szlaku.”", MsgType.Quest);
                        }
                        else
                        {
                            SetVar("dune_guide_dead", 1);
                            Msg("Wóz dotarł bezpiecznie, ale Nahir poległ. Wróć do Ishary w Ashdath.", MsgType.Quest);
                        }
                    }
                    RetreatRaiders();
                    break;
                case "camp":
                    if (!scen.alarm)
                    {
                        RunScript("flag:camp_silent;flag:camp_done;gold:120;give:healing_potion:2", null);
                        Msg("Herszt pada, a dzwon nawet nie drgnął. W jego namiocie leżą nietknięte beczki i bele sukna z wozów Wilhelma – i sakiewka z łupem. Wilhelm czeka na wieści w Marwen.", MsgType.Good);
                    }
                    else
                    {
                        RunScript("flag:camp_done;gold:40", null);
                        Msg("Herszt pada. Zanim odsiecz dobiegła, zbóje podpalili namiot z łupem – z towarów Wilhelma zostało niewiele. Wilhelm czeka na wieści w Marwen.", MsgType.Info);
                    }
                    foreach (var a in level.actors) if (a is MonsterActor m && !m.dead && IsHostileToPlayer(m)) { m.fleeing = true; m.fleeTurns = 20; }
                    break;
                default:
                    RunScript("flag:crypt_done" + (scen.ritualStopped ? ";flag:crypt_ritual_stopped" : ";flag:crypt_ritual_done") + (scen.guideDead ? ";flag:crypt_guide_dead" : ";flag:crypt_guide_alive"), null);
                    CheckAchievement(BestiaryAchievement);
                    Msg(scen.guideDead ? "W krypcie zapada cisza. Ciało brata Radosza trzeba będzie wynieść na górę." : "Radosz podnosi się z kolan, blady, ale żywy. „Wracajmy do Hostomiła.”", scen.guideDead ? MsgType.Bad : MsgType.Good);
                    Msg("Schody w południowym przedsionku są otwarte. Wróć nimi do świątyni Orillana.", MsgType.System);
                    return;
            }
            Msg("Możesz opuścić to miejsce krawędzią mapy.", MsgType.System);
        }

        void RetreatRaiders()
        {
            foreach (var a in level.actors)
                if (a is MonsterActor m && !m.dead && m.role == "raider")
                { m.fleeing = true; m.fleeTurns = 20; m.role = null; }
        }

        /// <summary>Ucieczka przed rozstrzygnięciem: wóz przepada, do obozu można wrócić.</summary>
        void FleeScenario()
        {
            if (scen == null || scen.resolved) return;
            switch (scen.id)
            {
                case "ford": case "convoy": case "dune_caravan": ResolveScenario(false); break;
                default: Msg("Wycofujesz się z obozu. Rozbójnicy zostali na miejscu – możesz spróbować jeszcze raz.", MsgType.Info); break;
            }
        }

        /// <summary>Wyjście ze sceny: wynik (także ucieczka) i powrót do osady, z której przyszedłeś.</summary>
        bool LeaveScenario(bool byStairs = false)
        {
            if (level == null || level.scenario == null) return false;
            bool crypt = level.scenario == "crypt";
            if (crypt)
            {
                if (scen?.resolved != true) { Msg("Przejście jest zablokowane, dopóki trwa walka o kryptę.", MsgType.Info); return true; }
                if (!byStairs) { Msg("Wróć do świątyni schodami w południowym przedsionku.", MsgType.Info); return true; }
            }
            else
            {
                if (level.scenario == "convoy" && scen?.resolved == false && player.x >= level.marks["exit"].x)
                { Msg("Poczekaj, aż wóz dotrze do Żelaznego Fortu.", MsgType.Info); return true; }
                FleeScenario();
            }
            string ret = scen?.returnLoc;
            if (level.scenario == "convoy" && Var("convoy_delivered") > 0 && player.x >= level.marks["exit"].x)
                ret = "zelazny_fort";
            SyncCompanionOnLeave();
            scen = null;
            level = null;
            if (!string.IsNullOrEmpty(ret)) EnterLocation(ret, crypt ? "stairs_down" : "edge");
            else { state.mode = "world"; OnLevelChanged?.Invoke(); }
            return true;
        }

        /// <summary>Wiersz stanu sceny w HUD.</summary>
        public string ScenarioStatus()
        {
            if (!InScenario) return null;
            var mk = level.marks;
            switch (scen.id)
            {
                case "dune_caravan":
                    if (scen.resolved) return Var("dune_caravan_saved") > 0 ? "Karawana bezpieczna. Powrót do Ashdath." : "Karawana przepadła. Powrót do Ashdath.";
                    var caravan = RoleActor("escort");
                    var defender = RoleActor("dune_guard");
                    return (caravan == null ? "Wóz zniszczony" : $"Wóz z wodą: {caravan.hp}/{caravan.maxHp} PZ")
                        + (defender == null ? " · Nahir poległ" : $" · Nahir: {defender.hp}/{defender.maxHp} PZ");
                case "ford": case "convoy":
                    {
                        bool convoy = scen.id == "convoy";
                        if (scen.resolved) return convoy
                            ? (Var("convoy_delivered") > 0 ? "Zapasy dostarczone. Idź do Żelaznego Fortu." : "Transport przepadł. Wróć do Hondfell.")
                            : (Var("ford_wagon_saved") > 0 ? "Wóz bezpieczny na wschodnim brzegu." : "Wóz przepadł w nurcie.");
                        var w = RoleActor("escort");
                        if (w == null) return null;
                        return "Wóz: " + w.hp + "/" + w.maxHp + " PZ · " + (convoy ? "do fortu " : "do brzegu ")
                            + Math.Max(0, mk["exit"].x - w.x) + " pól" + (scen.wagonStuck ? " · STOI – napastnik przy wozie!" : "");
                    }
                case "camp":
                    {
                        if (scen.resolved) return "Herszt nie żyje – obóz rozbity.";
                        if (scen.alarm) return "Dzwon zabił – nadciąga odsiecz! Zabij herszta.";
                        var rn = RoleActor("runner");
                        if (rn == null) return "Posłaniec zatrzymany. Zabij herszta.";
                        return scen.triggered ? "Posłaniec biegnie do dzwonu: " + P2.Cheb(rn.Pos, mk["bell"]) + " pól!" : "Posłaniec siedzi przy ognisku – nie daj mu dobiec do dzwonu.";
                    }
                default:
                    {
                        if (scen.resolved) return "Wróć do Hostomiła schodami w południowym przedsionku.";
                        string rit = scen.ritualStopped ? "Rytuał przerwany" : scen.ritualDone ? "Uśpiony przebudzony!" : "Rytuał: " + Math.Min(scen.progress, RitualGoal) + "/" + RitualGoal;
                        var g = RoleActor("guide");
                        return rit + " · " + (g != null ? "Brat Radosz: " + g.hp + "/" + g.maxHp + " PZ" : "Brat Radosz nie żyje");
                    }
            }
        }

        /// <summary>Pola sceny podświetlane na mapie: krąg rytuału, dzwon w czasie biegu posłańca.</summary>
        List<P2> ScenarioDangerTiles()
        {
            var res = new List<P2>();
            if (!InScenario || scen.resolved) return res;
            if (scen.id == "crypt" && !scen.ritualStopped && !scen.ritualDone) res.AddRange(level.circle);
            if (scen.id == "camp" && scen.triggered && !scen.alarm && level.marks.TryGetValue("bell", out var b))
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) res.Add(new P2(b.x + dx, b.y + dy));
            return res;
        }
    }
}
