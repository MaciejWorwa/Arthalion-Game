// Arthalion RPG - główny kontroler rozgrywki (rdzeń niezależny od Unity).
// Podzielony na pliki częściowe: Game.cs (pętla tur), GameCombat.cs, GameActions.cs, GameWorld.cs,
// GameScript.cs (warunki/akcje/zadania/dialogi), GameEconomy.cs (handel, alchemia), GameAI.cs.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public enum MsgType { Info, Good, Bad, Combat, Loot, Quest, System, Lore, Magic, Damage }

    public class LogMsg { public string text; public MsgType type; public int day, minute; }

    public class VisualEvent
    {
        public string kind;         // dmg, heal, miss, projectile, spell, death, text, levelup, block
        public P2 from, to;
        public string text;
        public string color = "#ffffff";
        public int radius;
        public string sprite;
        public int actorUid;
        public int scoreLane, scoreDelta;
    }

    public partial class Game
    {
        public const int MaxRollPercent = 95;
        /// <summary>Najniższa szansa trafienia ciosem lub strzałem (gracza i istot): nawet najzwinniejszy cel nie jest nietykalny.</summary>
        public const int MinRollPercent = 20;
        internal const float MaxRollChance = MaxRollPercent / 100f;

        public GameDB db;
        public GameState state;
        public Level level;
        public PlayerActor player;
        public Stats stats;
        public Rng rng;
        public List<LogMsg> log = new List<LogMsg>();
        public Queue<VisualEvent> fx = new Queue<VisualEvent>();
        public long now;                 // licznik ticków w bieżącej lokacji (100 = 1 tura)
        int uidCounter = 1;
        public bool gameOver;
        public string gameOverText;
        public string victoryText;

        // zdarzenia dla interfejsu
        public event Action<LogMsg> OnMessage;
        public event Action OnLevelChanged;
        public event Action<DialogueSession> OnDialogue;
        public event Action<string, NpcActor> OnOpenShop;      // id sklepu, sprzedawca
        public event Action<string> OnOpenScreen;               // "alchemy", "train", "contracts", "inn", "stable", "world", "levelup"
        public event Action OnPlayerDied;
        public event Action<TravelEventInfo> OnTravelEvent;
        public event Action<string> OnGameOver;

        public bool InWorldMap => state != null && state.mode == "world";

        public Game(GameDB db) { this.db = db; rng = new Rng(Environment.TickCount); }

        // -------------------------------------------------- komunikaty
        public void Msg(string text, MsgType type = MsgType.Info)
        {
            if (text != null && text.Contains("{g:") && state?.pc != null) text = GenderForms(text, state.pc.gender == "f", "{g:");
            var m = new LogMsg { text = text, type = type, day = state?.time.day ?? 0, minute = state?.time.minute ?? 0 };
            log.Add(m);
            if (log.Count > 400) log.RemoveRange(0, 100);
            OnMessage?.Invoke(m);
        }
        public void Fx(string kind, P2 from, P2 to, string text = null, string color = "#ffffff", int radius = 0, string sprite = null,
            int actorUid = 0, int scoreLane = 0, int scoreDelta = 0)
        {
            fx.Enqueue(new VisualEvent { kind = kind, from = from, to = to, text = text, color = color, radius = radius, sprite = sprite,
                actorUid = actorUid, scoreLane = scoreLane, scoreDelta = scoreDelta });
            while (fx.Count > 200) fx.Dequeue();
        }
        /// <summary>Wpis do dziennika. Domyślnie dodatkowo pokazuje go w komunikatach; <c>announce: false</c> – tylko wpis (gdy gracz dostał już komunikat o tym samym).</summary>
        public void Journal(string text, bool announce = true)
        {
            if (text != null && text.Contains("{g:") && state?.pc != null) text = GenderForms(text, state.pc.gender == "f", "{g:");
            state.journal.Add(Calendar.DateString(state.time) + ": " + text);
            if (announce) Msg(text, MsgType.Quest);
        }

        public int NewUid() => uidCounter++;

        // -------------------------------------------------- nowa gra
        public class NewGameOptions
        {
            public string name = "Wędrowiec", race = "human", profession = "mercenary", god = "", homeland = "ligort", gender = "m";
            public Dictionary<string, int> attrs = new Dictionary<string, int>();
            public int skin, hair;
            public string hairStyle, beard, eyes, mark, outfit;
            public bool hardcore;
            public long seed;
            public string startElement;  // guślarz – pierwszy żywioł
        }

        public void NewGame(NewGameOptions o)
        {
            state = new GameState { completedContracts = 0 };
            state.seed = o.seed != 0 ? o.seed : Environment.TickCount;
            rng = new Rng(state.seed * 31 + 7);
            state.hardcore = o.hardcore;
            state.time.year = db.config.startYear;
            state.time.dayOfYearStart = db.config.startDayOfYear;
            state.time.minute = db.config.startMinute;
            var c = state.pc;
            c.NormalizeHotbars();
            c.name = string.IsNullOrWhiteSpace(o.name) ? "Wędrowiec" : o.name.Trim();
            c.race = o.race; c.profession = o.profession; c.god = o.god ?? ""; c.homeland = o.homeland; c.gender = o.gender;
            c.skin = o.skin; c.hair = o.hair; c.hairStyle = o.hairStyle; c.beard = o.gender == "f" ? null : o.beard; c.eyes = o.eyes; c.mark = o.mark; c.outfit = o.outfit;
            var race = db.races[o.race];
            var prof = db.professions[o.profession];
            foreach (var a in GameDB.Attributes)
            {
                int v = 5 + U.GetOr(o.attrs, a) + U.GetOr(race.attrs, a) + U.GetOr(prof.attrs, a);
                c.attrs[a] = Math.Max(1, v);
            }
            foreach (var s in GameDB.Skills) c.skills[s] = U.GetOr(prof.skills, s);
            foreach (var el in GameDB.Elements) c.strain[el] = 0;
            c.gold = prof.startGold;
            foreach (var li in prof.startItems) AddItem(li.item, Math.Max(1, li.min), false);
            foreach (var kv in prof.startEquip) c.equip[kv.Key] = new ItemStack(FitForRace(kv.Value));
            foreach (var a in prof.startAbilities) LearnAbility(a, false);
            foreach (var r in prof.startRecipes) if (!c.recipes.Contains(r)) c.recipes.Add(r);
            c.faith = string.IsNullOrEmpty(c.god) ? 0 : 20;
            if (prof.needsGod && !string.IsNullOrEmpty(c.god))
            {
                var g = db.God(c.god);
                if (g != null)
                {
                    TryGrantPriestMark(g.element);
                    c.faith = 50;
                    // kapłan zna pierwsze zaklęcie swojego boga
                    if (g.spells.Count > 0) LearnAbility(g.spells[0], false);
                }
            }
            if (prof.wildMage && !string.IsNullOrEmpty(o.startElement))
            {
                foreach (var g in db.gods.Values)
                    if (g.element == o.startElement && g.spells.Count > 0) { LearnAbility(g.spells[0], false); break; }
            }
            // kapłan ma tatuaż – reszta wie o tym od razu
            var home = db.homelands.TryGetValue(o.homeland, out var hd) ? hd : null;
            if (home != null) state.reputation[home.kingdom] = 10;
            foreach (var k in new[] { "ligort", "galithia", "antryian", "mardania" }) if (!state.reputation.ContainsKey(k)) state.reputation[k] = 0;
            player = new PlayerActor { uid = NewUid(), name = c.name, faction = Faction.Player, data = c };
            player.statuses = c.statuses;
            stats = new Stats(db, state);
            SetupStartingWeaponSets();   // tropiciel: łuk w rękach, sztylet w drugim zestawie (T)
            stats.Recalc();
            c.hp = stats.MaxHp; c.energy = stats.MaxEnergy;
            c.food = 80; c.fatigue = 10;
            // pasek szybkiego dostępu
            foreach (var s in c.inventory)
            {
                int slot = c.hotbar.IndexOf("");
                if (slot < 0) break;
                var d = db.Item(s.id);
                if (d?.use != null && d.type == "consumable") c.hotbar[slot] = "i:" + s.id;
            }
            string start = home?.startLocation ?? "przylesie";
            state.lastShrine = start;
            foreach (var l in db.locations.Values)
                if (!l.hidden && (l.type == "capital" || l.type == "city")) Loc(l.id).discovered = true;
            Loc(start).discovered = true;
            state.worldNode = start;
            Msg("Witaj w Arthalionie, " + c.name + ". " + Calendar.DateString(state.time) + ", " + Calendar.Season(state.time) + ".", MsgType.System);
            StartQuest("main", false);
            EnterLocation(start, "start");
            RunScript("journal:{g:Wyruszyłeś|Wyruszyłaś} w drogę z miejsca, które zwiesz domem – " + db.locations[start].name + ".", null);
            RestoreAchievements();
        }

        // -------------------------------------------------- pomocnicze dostępy
        public LocationState Loc(string id)
        {
            if (!state.locations.TryGetValue(id, out var s)) { s = new LocationState(); state.locations[id] = s; }
            return s;
        }
        public int Var(string k) => U.GetOr(state.vars, k);
        public void SetVar(string k, int v) { state.vars[k] = v; }
        public CharacterData PC => state.pc;

        // -------------------------------------------------- pętla tur
        public const int TurnTicks = 100;
        public const int StarvationDamagePercent = 5;
        long lastTurnTick;

        public bool PlayerCanAct => !gameOver && level != null && !player.dead && state.mode == "local";

        /// <summary>Kończy akcję gracza kosztującą 'cost' (100 = jedna tura przy normalnej szybkości).</summary>
        public void EndPlayerAction(int cost = 100)
        {
            if (gameOver) return;
            CompanionPlayerActed();
            int spd = stats.Speed;
            player.nextTime = now + Math.Max(10, cost * 100 / spd);
            RunUntilPlayer();
            MaybeBark();
        }

        void RunUntilPlayer(RestProgress rest = null)
        {
            int guard = 0;
            while (!gameOver && level != null && !player.dead && guard++ < 5000)
            {
                Actor next = null;
                foreach (var a in level.actors)
                    if (!a.dead && (next == null || a.nextTime < next.nextTime || (a.nextTime == next.nextTime && a == player))) next = a;
                if (next == null) break;
                AdvanceTo(next.nextTime, rest);
                if (gameOver || player.dead) break;
                if (next == player)
                {
                    bool stunned = ConsumeStunTurn(player);
                    if (rest == null && (stunned || player.Has("paralyze") || player.Has("sleep")))
                    {
                        Msg("Nie możesz się ruszyć!", MsgType.Bad);
                        player.nextTime = now + 100;
                        continue;
                    }
                    break;
                }
                if (next.dead) continue;
                int cost = ActorTakeTurn(next);
                next.nextTime = now + Math.Max(10, cost * 100 / Math.Max(20, ActorSpeed(next)));
            }
            if (state.arena?.bout?.result != null) ArenaResolvePending();   // arena: wynik walki, gdy przyszła kolej gracza
            level?.actors.RemoveAll(a => a.dead && a != player);
            UpdateVisibility();
            if (state.pc.lastOffensiveSpellElement != null && !EnemyInView
                && !(InArenaLevel && ArenaBoutNow is { started: true, result: null }))
                state.pc.lastOffensiveSpellElement = null;
        }

        void AdvanceTo(long t, RestProgress rest)
        {
            if (t <= now) return;
            now = t;
            while (now - lastTurnTick >= TurnTicks)
            {
                lastTurnTick += TurnTicks;
                TurnTick(rest);
                if (gameOver || player.dead) return;
            }
        }

        /// <summary>Raz na turę: czas, statusy, regeneracja, głód.</summary>
        void TurnTick(RestProgress rest)
        {
            float hungerSaving = stats.Mod("hunger_saving");
            int prevDay = state.time.day;
            int prevHour = Calendar.Hour(state.time);
            Calendar.AddSeconds(state.time, db.config.secondsPerTurn);
            if (state.time.day > prevDay) CheckContractsDeadline();
            if (scen != null) ScenarioTick();
            if (state.arena != null && (state.arena.bout != null || state.arena.gateOpen)) ArenaTick();
            var c = state.pc;
            // statusy wszystkich istot
            foreach (var a in level.actors.ToArray())
            {
                if (a.dead) continue;
                TickStatuses(a);
                if (!a.dead) HazardTick(a);
            }
            if (player.dead) return;
            // cooldowny
            var keys = new List<string>(c.cooldowns.Keys);
            foreach (var k in keys) { c.cooldowns[k]--; if (c.cooldowns[k] <= 0) c.cooldowns.Remove(k); }
            // regeneracja (co turę ułamek)
            float hpRate = stats.HpRegenPer100Turns * (InCombat ? 0.25f : 1f) * (KainerBreathActive ? 1.5f : 1f);
            RestoreOverTime(ref c.hp, ref regenAcc, hpRate / 100f, stats.MaxHp);
            RestoreOverTime(ref c.energy, ref energyAcc, stats.EnergyRegenPer100Turns / 100f, stats.MaxEnergy);
            double hours = db.config.secondsPerTurn / 3600.0;
            c.food = rest == null ? (float)FoodAfterTurn(c.food, hours, hungerSaving) : rest.AdvanceFood(c.food, hours, hungerSaving);
            TickLight();
            TickJail();
            CheckGraveScent();
            CheckWantedGuards();
            DetectTraps();
            TickWards();
            c.fatigue = rest == null ? (float)FatigueAfterTurn(c.fatigue, hours, 0) : rest.AdvanceFatigue(c.fatigue, hours);
            if (c.food <= 0 && rest?.Sleep != true && rng.Chance(StarvationDamagePercent / 100.0)) { DamagePlayerRaw(1, "głód"); }
            // piętno żywiołów słabnie z czasem
            foreach (var el in GameDB.Elements)
            {
                float v = U.GetOr(c.strain, el);
                if (v > 0) c.strain[el] = Math.Max(0, v - 0.04f);
            }
            // efekty ciężkiego piętna ognia
            if (U.GetOr(c.strain, "fire") >= 70 && rng.Chance(0.05)) { DamagePlayerRaw(1, "wewnętrzny żar"); Msg("Żar Tigarusa pali cię od środka.", MsgType.Bad); }
            if (U.GetOr(c.strain, "air") >= 70 && rng.Chance(0.03)) { Msg("Kręci ci się w głowie – brakuje tchu.", MsgType.Bad); }
            CompanionTick();
            TickRaid();
            stats.Recalc();
            if (c.hp > stats.MaxHp) c.hp = stats.MaxHp;
            if (c.energy > stats.MaxEnergy) c.energy = stats.MaxEnergy;
            if (state.time.day != prevDay) OnNewDay();
            if (Calendar.Hour(state.time) != prevHour) OnNewHour();
        }
        float regenAcc, energyAcc;

        static void RestoreOverTime(ref int current, ref float accumulated, float perTurn, int maximum)
        {
            accumulated += perTurn;
            int recovered = (int)accumulated;
            if (recovered == 0) return;
            accumulated -= recovered;
            current = Math.Min(maximum, current + recovered);
        }

        public bool InCombat
        {
            get
            {
                if (level == null) return false;
                foreach (var a in level.actors)
                    if (!a.dead && a != player && IsHostileToPlayer(a) && P2.Cheb(a.Pos, player.Pos) <= 8 && level.map.visible[level.map.I(a.x, a.y)]) return true;
                return false;
            }
        }

        void OnNewHour()
        {
            // noc – pojawiają się nocne stworzenia
            if (level != null && !level.isEncounter && !level.isDeathRealm) UpdateTimedMonsters();
            if (state.mode == "local") TryStartRaid(arrival: false);   // napady na osady – rzadkie losowanie co godzinę pobytu
        }

        void AdvanceTimeMinutes(int minutes)
        {
            int previousDay = state.time.day;
            Calendar.AddMinutes(state.time, minutes);
            if (state.mode == "world" && minutes > 0) ElapseTravelStatuses(minutes);
            if (state.time.day > previousDay) CheckContractsDeadline();
        }

        internal void OnNewDay()
        {
            var c = state.pc;
            c.heresy = Math.Max(0, c.heresy - 2f);
            foreach (var k in new List<string>(state.vars.Keys))
                if (k.StartsWith("wanted_pass_")) state.vars[k] = Math.Max(0, state.vars[k] - 20);   // „wykręcił się” – do następnej wizyty
            foreach (var k in KingdomIds)
            {
                // list gończy wygasa o 5 pkt na dzień; królobójstwo – nigdy; przy 0 pkt znika też znacznik zabójstwa
                if (Regicide(k) || WantedPoints(k) <= 0) continue;
                SetVar("wanted_" + k, Math.Max(0, WantedPoints(k) - 5));
                if (WantedPoints(k) == 0) SetVar("murder_" + k, 0);
            }
            CheckKingsDead();
            CheckFestival();
            FaithUpkeep();
            if (state.mode == "local") ExpireGroundItems();
        }

        void CheckFestival()
        {
            var here = db.Location(state.location)?.kingdom;
            foreach (var f in db.festivals)
            {
                if (f.month >= 0 && Calendar.Month(state.time) != f.month) continue;
                if (f.kingdom != null && here != f.kingdom) continue;   // święto jednego królestwa – ogłaszane tylko tam
                int d = Calendar.DayOfMonth(state.time);
                if (d == f.dayFrom) Msg("Rozpoczyna się " + f.name + ". " + f.desc, MsgType.Lore);
            }
        }

        public FestivalDef CurrentFestival()
        {
            foreach (var f in db.festivals)
            {
                if (f.month >= 0 && Calendar.Month(state.time) != f.month) continue;
                if (f.kingdom != null && db.Location(state.location)?.kingdom != f.kingdom) continue;   // święto jednego królestwa
                int d = Calendar.DayOfMonth(state.time);
                if (d >= f.dayFrom && d <= f.dayTo) return f;
            }
            return null;
        }

        public int ActorSpeed(Actor a)
        {
            if (a == player) return stats.Speed;
            int s = ShadeSpeed(a, a.Speed);
            foreach (var st in a.statuses)
            {
                var sd = db.Status(st.id);
                if (sd != null) s += (int)U.GetOr(sd.mods, "speed");
            }
            return Math.Max(20, s);
        }

        // -------------------------------------------------- widoczność
        public int CurrentSight()
        {
            float day = Calendar.Daylight(state.time);
            int s = stats.Sight(day, level != null && level.dark);
            // w osadach nocą palą się latarnie i okna – widać dalej niż w dziczy
            if (level != null && level.settlement && !level.dark) s = Math.Max(s, 5);
            return s;
        }

        bool[] farSight;
        public void UpdateVisibility()
        {
            if (level == null) return;
            var m = level.map;
            int r = CurrentSight();
            Fov.Compute(level, player.x, player.y, r + 1, m.visible);
            // nocą i w lochach oświetlone miejsca (ogniska, paleniska, okna) widać z daleka
            if (r < 12 && level.Lights().Count > 0)
            {
                if (level.litMask == null) level.litMask = Lighting.LitMask(level, level.lights);
                if (farSight == null || farSight.Length != m.visible.Length) farSight = new bool[m.visible.Length];
                Fov.Compute(level, player.x, player.y, 16, farSight);
                for (int i = 0; i < m.visible.Length; i++) if (farSight[i] && level.litMask[i]) m.visible[i] = true;
            }
            for (int i = 0; i < m.visible.Length; i++) if (m.visible[i]) m.explored[i] = true;
            // podpisy obiektów fabularnych: zobaczony obiekt zostaje podpisany na stałe
            foreach (var lb in level.labels)
                if (lb.seen != null && m.In(lb.ox, lb.oy) && m.visible[m.I(lb.ox, lb.oy)] && Var(lb.seen) == 0) SetVar(lb.seen, 1);
            // monstra z kamuflażem widoczne tylko z bliska
            foreach (var a in level.actors)
            {
                if (a is MonsterActor ma && ma.def.camouflage && !ma.aware && P2.Cheb(a.Pos, player.Pos) > 2 + (int)(stats.Attr("percepcja") / 4) + CompanionRevealBonus)
                    m.visible[m.I(a.x, a.y)] = m.visible[m.I(a.x, a.y)] && false;
            }
            DiscoverIslandBounty();
        }

        public bool CanSee(Actor a) => level != null && level.map.In(a.x, a.y) && level.map.visible[level.map.I(a.x, a.y)] && !(a is MonsterActor ma && ma.def.camouflage && !ma.aware && P2.Cheb(a.Pos, player.Pos) > 2 + stats.Attr("percepcja") / 4 + CompanionRevealBonus);

        // -------------------------------------------------- doświadczenie
        public int XpForLevel(int lvl) => (int)(80 * Math.Pow(lvl, 1.55));

        int XpWithBonuses(int amount) => (int)Math.Round(amount * (1 + stats.Mod("xp")));

        public void GainXp(int amount, string reason = null)
        {
            if (amount <= 0) return;
            AwardXp(XpWithBonuses(amount), reason);
        }

        void AwardXp(int amount, string reason)
        {
            var c = state.pc;
            c.xp += amount;
            if (reason != null) Msg("+" + amount + " PD (" + reason + ")", MsgType.Good);
            while (c.level < db.config.maxLevel && c.xp >= XpForLevel(c.level))
            {
                c.xp -= XpForLevel(c.level);
                c.level++;
                if (CompanionActor is MonsterActor companion) ApplyCompanionStats(companion, true);
                c.attrPoints += 1;
                // punkt talentu tylko wtedy, gdy jest jeszcze na co go wydać (talenty, które postać kiedyś może poznać)
                bool talent = TalentsLeftToLearn() > c.talentPoints;
                if (talent) c.talentPoints += 1;
                stats.Recalc();
                c.hp = stats.MaxHp; c.energy = stats.MaxEnergy;
                Msg("Awans! Osiągasz poziom " + c.level + ". Otrzymujesz punkt atrybutu" + (talent ? " i punkt talentu." : ". Znasz już wszystkie dostępne talenty, więc punktu talentu nie ma."), MsgType.Good);
                Fx("levelup", player.Pos, player.Pos, "POZIOM " + c.level, "#ffd700");
                OnOpenScreen?.Invoke("levelup");
            }
        }

        /// <summary>Nauka przez praktykę – umiejętności rosną z użyciem.</summary>
        // -------------------------------------------------- nauka umiejętności
        /// <summary>Krzywa nauki: im wyższa umiejętność, tym wolniej rośnie
        /// (×1,5 przy 0, ×1,0 przy 21, ×0,48 przy 50, ×0,18 przy 75, ×0,07 przy 90, ×0,03 przy 99).</summary>
        public static float LearnCurve(float v) { float t = Math.Max(0, 1 - v / 115f); return 1.5f * t * t; }

        /// <summary>Mnożnik wyzwania: zadanie na miarę umiejętności uczy ×1, trudniejsze – do ×1,5,
        /// dużo łatwiejsze prawie wcale (o 20 pkt łatwiejsze ×0,5, o 36 i więcej – ×0,1).</summary>
        public static float Challenge(float difficulty, float skill) => U.Clamp(1 + (difficulty - skill) / 40f, 0.1f, 1.5f);

        /// <summary>Trudność przeciwnika w skali umiejętności 0–100+ (poziom 1 → 15, 6 → 40, 12 → 70, 20 → 110).</summary>
        public static float FoeDifficulty(Actor a) => a == null ? 20 : 10 + 5 * Math.Max(1, a.Level);

        /// <summary>Trudność handlu wg wartości transakcji: 1 tal. → 10, 10 → 35, 50 → 57, 100 → 67, 500 → 90.</summary>
        public static float TradeDifficulty(int price) => 10f * (float)Math.Log(Math.Max(0, price) + 1, 2);

        float SkillGain(float current, float amount, float difficulty = -1) =>
            amount * LearnCurve(current) * (difficulty < 0 ? 1f : Challenge(difficulty, current)) * (1 + stats.Mod("learn"));

        /// <summary>Ćwiczenie umiejętności. amount – bazowy przyrost za czynność, difficulty – trudność zadania w skali 0–100
        /// (ujemna = bez mnożnika wyzwania, np. lekcja u nauczyciela). Zwraca faktyczny przyrost.</summary>
        public float TrainSkill(string skill, float amount, float difficulty = -1)
        {
            var c = state.pc;
            float v = U.GetOr(c.skills, skill);
            if (v >= 100) return 0;
            float nv = Math.Min(100, v + SkillGain(v, amount, difficulty));
            c.skills[skill] = nv;
            if ((int)nv / 10 > (int)v / 10) Msg("Twoja umiejętność „" + GameDB.SkillName(skill) + "” wzrasta do " + (int)nv + ".", MsgType.Good);
            return nv - v;
        }

        // -------------------------------------------------- zapis/odczyt
        public string SaveToJson()
        {
            SaveLevelState();
            if (level?.isEncounter == true && state.encounter?.sea == true
                && state.encounter.monsters.Contains("sea_dragon") && DragonDefeated("sea_dragon"))
            {
                state.encounter.lootAfterVictory = level.items;
                state.px = player.x;
                state.py = player.y;
            }
            return JsonMapper.ToJson(state, false);
        }

        /// <summary>Przedmioty usunięte z gry (część 52) → najbliższy odpowiednik w dawnych zapisach; ich receptury znikają z notatek.</summary>
        static readonly Dictionary<string, string> RemovedItems = new Dictionary<string, string>
        {
            { "insulating_paste", "insulating_salve" }, { "tracker_elixir", "elixir_awareness" },
            { "alchemical_wax", "wax" }, { "ice_seal", "frost_salve" },
        };

        void MigrateRemovedItems()
        {
            if (state?.pc == null) return;
            void Fix(List<ItemStack> list)
            {
                if (list == null) return;
                foreach (var s in list) if (s?.id != null && RemovedItems.TryGetValue(s.id, out var n)) s.id = n;
            }
            var pc = state.pc;
            Fix(pc.inventory);
            foreach (var slots in new[] { pc.hotbar, pc.altHotbar })
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].StartsWith("i:") && RemovedItems.TryGetValue(slots[i].Substring(2), out var hn)) slots[i] = "i:" + hn;
            pc.recipes?.RemoveAll(r => RemovedItems.ContainsKey(r));
            if (state.locations != null)
                foreach (var ls in state.locations.Values)
                {
                    if (ls?.levels != null)
                        foreach (var lv in ls.levels.Values)
                        {
                            if (lv == null) continue;
                            Fix(lv.groundItems);
                            if (lv.objects != null) foreach (var o in lv.objects.Values) Fix(o?.items);
                        }
                    if (ls?.shopStock != null) foreach (var st in ls.shopStock.Values) Fix(st);
                }
            if (state.houseStorage != null) foreach (var hs in state.houseStorage.Values) Fix(hs);
            if (state.jail != null) Fix(state.jail.deposit);
        }

        public void LoadFromJson(string json)
        {
            state = JsonMapper.FromJson<GameState>(json);
            // Starsze zapisy mogły pobrać wpisowe przy zapisie na pokaz.
            if (state.arena?.bout is { rematch: true, stake: > 0 } exhibition)
            {
                state.pc.gold += exhibition.stake;
                exhibition.stake = 0;
            }
            var locationParent = db.Location(state.location)?.worldParent;
            var nodeParent = db.Location(state.worldNode)?.worldParent;
            if (state.mode == "world")
            {
                state.worldNode = nodeParent ?? state.worldNode;
                state.location = locationParent ?? state.location;
            }
            else if (locationParent != null) state.worldNode = locationParent;
            state.pc.NormalizeHotbars();
            MigrateRemovedItems();
            ClampReputation();
            var pc = state.pc;
            // Dawniej obsydianowa amunicja była znana z definicji, więc nie trafiała do zapisu.
            if (pc.recipes.Contains("f_morgras_sword"))
            {
                foreach (var recipe in new[] { "f_arrows_obsidian", "f_bolts_obsidian" })
                    if (!pc.recipes.Contains(recipe)) pc.recipes.Add(recipe);
            }
            pc.licences ??= new List<string>();
            if (pc.licences.Count > 1)
            {
                string patronElement = db.God(pc.god)?.element;
                string mark = !string.IsNullOrEmpty(patronElement) && pc.licences.Contains(patronElement)
                    ? patronElement : pc.licences.Find(element => !string.IsNullOrEmpty(element));
                pc.licences.Clear();
                if (!string.IsNullOrEmpty(mark)) pc.licences.Add(mark);
            }
            if (pc.licences.Count > 0 && Var("mark_lost") > 0) SetVar("mark_lost", 0);
            // Tropiciel szlaków zastąpiony talentem Przyjaciel zwierząt
            if (pc.profession == "hunter" && pc.abilities.Remove("trailblazer") && !pc.abilities.Contains("beast_friend")) pc.abilities.Add("beast_friend");
            if (pc.equip.TryGetValue("amulet", out var wreath) && wreath?.id == "harvest_wreath")
            {
                pc.equip.Remove("amulet");
                if (pc.equip.TryGetValue("head", out var head) && head != null) pc.inventory.Add(wreath);
                else pc.equip["head"] = wreath;
            }
            level = null;
            currentNpc = null;
            dialogue = null;
            pendingEvent = null;
            if (Traveling && (state.pc.hp <= 0 || (state.mode != "world" && state.encounter == null) || CurrentRoute(out _) == null))
                ClearTravelRoute();
            MigrateTravelWeatherFatigue();
            if (CheckSavedQuestStage("sq_skadra", "duel")) SetVar("duel_started", 1);
            if (CheckSavedQuestStage("sq_skadra", "report") && Var("duel_started") == 0) SetVar("duel_yielded", 1);
            gameOver = false;
            rng = new Rng(state.seed + state.time.day * 1000 + state.time.minute);
            player = new PlayerActor { uid = NewUid(), name = state.pc.name, faction = Faction.Player, data = state.pc };
            foreach (var st in state.pc.statuses) { if (st.id == "venom") { st.id = "poison"; st.power *= 2; } else if (st.id == "coat_venom") { st.id = "coat_poison"; st.power *= 2; } }
            player.statuses = state.pc.statuses;
            stats = new Stats(db, state);
            log.Clear();
            RestoreContracts();
            RestoreStoryEnding();
            RestoreAchievements();
            foreach (var quest in state.quests.Values)
                if (quest.done && string.IsNullOrEmpty(quest.resolution)) quest.resolution = QuestResolution(quest);
            if (state.mode == "world")
            {
                level = null;
                OnLevelChanged?.Invoke();
                Msg("Wczytano grę. Jesteś w drodze – " + LocName(state.worldNode) + ".", MsgType.System);
                RestoreRoadMerchant();
            }
            else
            {
                int px = state.px, py = state.py;
                LoadLevel(state.location, state.depth, null, out bool layoutChanged);
                bool blocked = level.Blocked(px, py);
                if (!layoutChanged && level.map.In(px, py) && (!blocked || IsTreePlant(level.ObjectAt(px, py)))
                    && (!ArenaStationsVisible || !ArenaBoutNow.started || AtArenaPlayerStation(new P2(px, py))))
                {
                    var savedPosition = new P2(px, py);
                    var occupant = level.ActorAt(px, py);
                    var position = !blocked && (occupant == null || occupant == player) ? savedPosition : FindFreeSpotNear(savedPosition);
                    if (position is P2 spot)
                    {
                        player.x = spot.x;
                        player.y = spot.y;
                    }
                }
                CompanionToPlayerAfterLoad();
                UpdateVisibility();
                OnLevelChanged?.Invoke();
                Msg("Wczytano grę: " + LocName(state.location) + ".", MsgType.System);
            }
            if (state.encounter != null) ResumeEncounter();
        }

        void RestoreStoryEnding()
        {
            if (Var("ending_chosen") == 0 || Var("story_ending") > 0) return;
            for (int i = state.journal.Count - 1; i >= 0; i--)
            {
                string entry = state.journal[i];
                int ending = entry.EndsWith("Zakończenie: seal", StringComparison.Ordinal) ? 1
                    : entry.EndsWith("Zakończenie: keep", StringComparison.Ordinal) ? 2
                    : entry.EndsWith("Zakończenie: dark", StringComparison.Ordinal) ? 3 : 0;
                if (ending == 0) continue;
                SetVar("story_ending", ending);
                if (CheckSavedQuestStage("main", "gates")) CompleteQuest("main");
                break;
            }
        }

        bool CheckSavedQuestStage(string id, string stage) =>
            state.quests.TryGetValue(id, out var quest) && !quest.done && !quest.failed && quest.stage == stage;

        public string LocName(string id) => db.Location(id)?.name ?? id;

        public void TriggerGameOver(string text)
        {
            gameOver = true;
            gameOverText = text;
            OnGameOver?.Invoke(text);
        }
    }
}
