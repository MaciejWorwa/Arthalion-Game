// Arthalion RPG - kradzież kieszonkowa, przyłapanie na gorącym uczynku (grzywna / areszt / wykręcenie się / walka)
// i pobyt w areszcie: depozyt rzeczy, odsiadka, ucieczka z celi i list gończy.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        // ================================================================= kradzież kieszonkowa
        public static int RoleAlertness(string role)
        {
            switch (role)
            {
                case "guard": return 30; case "king": return 45; case "noble": return 20; case "captain": return 15; case "trainer": return 15;
                case "merchant": return 15; case "innkeeper": return 10; case "priest": return 10; case "alchemist": return 8; case "smith": return 5;
                default: return 0;
            }
        }

        static int[] PocketRange(string role)
        {
            switch (role)
            {
                case "refugee": return new[] { 0, 4 };
                case "guard": return new[] { 4, 20 };
                case "merchant": return new[] { 15, 70 };
                case "innkeeper": case "alchemist": return new[] { 10, 40 };
                case "smith": case "stablemaster": case "trainer": return new[] { 8, 30 };
                case "priest": return new[] { 5, 25 };
                case "captain": return new[] { 15, 60 };
                case "noble": return new[] { 30, 140 };
                case "king": return new[] { 80, 250 };
                default: return new[] { 1, 12 };
            }
        }

        string LocalRobKey(NpcActor n) => (level?.locationId ?? "?") + ":" + n.name + ":" + n.home.x + "," + n.home.y;
        string RobKey(NpcActor n) => string.IsNullOrEmpty(n.npcId) ? LocalRobKey(n) : "npc:" + n.npcId;
        bool TriedToRobToday(string key) => state.robbed.TryGetValue(key, out int day) && day == state.time.day;
        bool Robbed(NpcActor n) => TriedToRobToday(RobKey(n))
            || (!string.IsNullOrEmpty(n.npcId) && TriedToRobToday(LocalRobKey(n)));

        public int PickpocketExtraAlertness(NpcActor n)
            => state.pickpocketHistory.TryGetValue(RobKey(n), out var history) ? history.alertness : 0;

        public string PickpocketBlocker(NpcActor n)
        {
            if (n == null || n.dead || level == null) return "Nie ma kogo okraść.";
            if (n.hostile) return "Ta osoba jest do ciebie wrogo nastawiona.";
            if (!player.Has("stealth")) return "Musisz się skradać (X) – inaczej od razu cię zauważy.";
            if (P2.Cheb(n.Pos, player.Pos) > 1) return "Podejdź tuż obok (sąsiednie pole).";
            if (Robbed(n)) return Substitute("Tę osobę już dziś {g:próbowałeś|próbowałaś} okraść – pilnuje sakiewki.");
            return null;
        }

        public int PickpocketChance(NpcActor n)
        {
            float ch = 25 + (stats.Attr("zrecznosc") - 5) * 5 + stats.Skill("stealth") * 0.5f - RoleAlertness(n.role) + stats.Mod("pickpocket") * 100;   // Lepkie palce
            if (Calendar.IsNight(state.time) || level.dark) ch += 8;
            if (n.Has("sleep") || n.Has("stun") || n.Has("paralyze")) ch += 40;
            return Math.Max(5, U.Clamp((int)ch, 5, 95) - PickpocketExtraAlertness(n));
        }

        public void Pickpocket(NpcActor n)
        {
            if (!PlayerCanAct) return;
            string why = PickpocketBlocker(n);
            if (why != null) { Msg(why, MsgType.Info); return; }
            string key = RobKey(n);
            int day = state.time.day;
            state.robbed[key] = day;
            state.pickpocketHistory.TryGetValue(key, out var history);
            bool pocketsEmpty = history != null && day < history.refillDay;
            int chance = PickpocketChance(n);
            bool ok = rng.Next(100) < chance;
            EndPlayerAction(100);
            if (!PlayerCanAct) return;
            if (ok)
            {
                int gold = 0;
                var loot = new List<ItemStack>();
                if (!pocketsEmpty)
                {
                    var range = PocketRange(n.role);
                    gold = rng.Range(range[0], range[1]);
                    ItemStack book = n.role == "alchemist" || n.shop == "alchemist" || n.shop == "alchemist_guild"
                        ? db.RollAlchemyBook(rng, 0.35, 60)
                        : n.role == "herbalist" ? db.RollAlchemyBook(rng, 0.12, 30) : null;
                    if (book != null) loot.Add(book);
                    else if (rng.Chance(0.2))
                    {
                        string[] pool = n.role == "guard" ? new[] { "bread", "bandage", "lockpick" } : n.role == "noble" || n.role == "king" ? new[] { "silver_ring", "wine", "golden_ring_council" }
                            : n.role == "merchant" ? new[] { "silver_ring", "lockpick", "candle" } : new[] { "bread", "candle", "knife", "cheese" };
                        string it = rng.Pick(pool);
                        if (it == "golden_ring_council" && !rng.Chance(0.1)) it = "silver_ring";
                        if (db.items.ContainsKey(it)) loot.Add(new ItemStack(it, 1));
                    }
                }
                if (gold > 0 || loot.Count > 0)
                {
                    history ??= new PickpocketHistory();
                    history.refillDay = day + rng.Range(5, 9);
                    history.alertness = Math.Min(30, history.alertness + 10);
                    state.pickpocketHistory[key] = history;
                    if (gold > 0) state.pc.gold += gold;
                    foreach (var l in loot) AddStack(l, false);
                    Msg("Zręcznie sięgasz do sakiewki: " + n.name + " traci " + (gold > 0 ? Money(gold) : "") + (gold > 0 && loot.Count > 0 ? " i " : "") + (loot.Count > 0 ? db.ItemName(loot[0].id) : "") + ".", MsgType.Good);
                }
                else Msg(n.name + " ma puste kieszenie.", MsgType.Info);
                if (!pocketsEmpty) TrainSkill("stealth", 1.2f, 25 + RoleAlertness(n.role) * 1.5f);
                // świadkowie mogą coś zauważyć
                foreach (var a in level.actors)
                {
                    if (!(a is NpcActor w) || w == n || w.dead || w.hostile) continue;
                    if (P2.Cheb(w.Pos, player.Pos) > 6 || !Fov.LineOfSight(level, w.Pos, player.Pos)) continue;
                    float p = Math.Max(0.04f, 0.3f - stats.Skill("stealth") / 300f - (Calendar.IsNight(state.time) ? 0.08f : 0)) * (w.role == "guard" ? 1.5f : 1f);
                    if (rng.Chance(p)) { Msg(w.name + " " + (w.gender == "f" ? "widziała" : "widział") + ", co {g:zrobiłeś|zrobiłaś}!", MsgType.Bad); Caught(n, "kradzież kieszonkowa", gold, loot, w); return; }
                }
                return;
            }
            // nieudana próba – ofiara może poczuć rękę w sakiewce
            float notice = 0.55f + (100 - stats.Skill("stealth")) / 400f;
            if (rng.Chance(notice)) { Msg(n.name + " chwyta cię za rękę: „Złodziej!”", MsgType.Bad); Caught(n, "próba kradzieży", 0, null, n); }
            else Msg("Sakiewka jest za mocno przywiązana – wycofujesz rękę. " + n.name + " niczego nie zauważył.", MsgType.Info);
            if (!pocketsEmpty) TrainSkill("stealth", 0.3f, 25 + RoleAlertness(n.role) * 1.5f);
        }

        // ================================================================= cudze schowki (szafy, komody, kufry, skrzynie kupieckie)
        public bool IsOwnedContainer(MapObject o) => o != null && o.kind == "chest" && level != null
            && ((o.data2 == "owned" && level.settlement) || IsJondurCampChest(o));

        const float SearchNotice = 0.42f;
        const float OpenLockNotice = 0.48f;
        const float FailedLockNotice = 0.34f;

        float ContainerNoticeChance(NpcActor n, float baseChance)
        {
            if (n.dead || n.hostile || n.Has("sleep") || n.Has("stun") || n.Has("paralyze")) return 0;
            int distance = P2.Cheb(n.Pos, player.Pos);
            if (distance > 9) return 0;
            bool sees = !n.Has("blind") && Fov.LineOfSight(level, n.Pos, player.Pos);
            if (!sees && distance > 5) return 0;
            bool sneak = player.Has("stealth");
            if (!sneak && sees) return distance <= 5 ? 1f : 0.7f;
            float alertness = RoleAlertness(n.role) / 100f;
            float chance = baseChance + alertness - Math.Max(0, distance - 1) * 0.025f;
            if (sneak) chance -= Math.Max(0, stats.Skill("stealth")) / 250f;
            if (!sees) return U.Clamp(chance * 0.55f, 0.04f, 0.85f);
            if (level.dark || Calendar.IsNight(state.time)) chance -= 0.10f;
            return U.Clamp(chance, 0.08f, 1f);
        }

        NpcActor ContainerWitness(float baseChance)
        {
            foreach (var a in level.actors)
            {
                if (!(a is NpcActor n)) continue;
                float chance = ContainerNoticeChance(n, baseChance);
                if (chance > 0 && rng.Chance(chance)) return n;
            }
            return null;
        }

        double ContainerUnnoticedChance(float baseChance)
        {
            double safe = 1;
            foreach (var a in level.actors)
                if (a is NpcActor n) safe *= 1 - ContainerNoticeChance(n, baseChance);
            return safe;
        }

        public int OwnedContainerRisk(MapObject o)
        {
            if (!IsOwnedContainer(o)) return 0;
            if (IsJondurCampChest(o)) return o.items.Count > 0 ? JondurCampContainerRisk() : 0;
            double safe = o.items.Count > 0 ? ContainerUnnoticedChance(SearchNotice) : 1;
            if (o.locked)
            {
                double opens = LockpickChance(o) / 100.0;
                safe = opens * ContainerUnnoticedChance(OpenLockNotice) * safe + (1 - opens) * ContainerUnnoticedChance(FailedLockNotice);
            }
            return (int)Math.Round((1 - safe) * 100);
        }

        /// <summary>Otwarcie cudzego schowka: wytrych (gdy zamknięty), świadkowie, zabranie zawartości. Opróżniony uzupełnia się po kilkunastu dniach.</summary>
        public void LootOwnedContainer(MapObject o)
        {
            if (!PlayerCanAct) return;
            if (o.locked)
            {
                if (CountItem("lockpick") <= 0) { Msg(o.name + " jest zamknięta na zamek. Potrzebujesz wytrycha.", MsgType.Info); return; }
                if (!TryLockpick(o)) return;
                if (arrest != null) { SaveObjectState(o); return; }   // przyłapany przy zamku – zawartość zostaje
            }
            if (o.items.Count == 0)
            {
                o.open = true; SaveObjectState(o);
                Msg(o.name + " – nic tu nie ma.", MsgType.Info);
                EndPlayerAction(100);
                return;
            }
            bool campChest = IsJondurCampChest(o);
            if (campChest && JondurCampWitness() is MonsterActor witness)
            {
                BreakJondurCampTruce(witness.name + " przyłapuje cię przy kufrze. Obóz zrywa rozejm!");
                EndPlayerAction(100);
                return;
            }
            var w = campChest ? null : ContainerWitness(SearchNotice);
            if (w != null)
            {
                EndPlayerAction(100);
                Msg(w.name + " przyłapuje cię, gdy przetrząsasz cudze rzeczy (" + o.name.ToLowerInvariant() + ")!", MsgType.Bad);
                SaveObjectState(o);
                Caught(w, "kradzież", 0, null, w);
                return;
            }
            int value = 0;
            var before = new List<ItemStack>(); foreach (var it in o.items) before.Add(it.Clone());
            o.items = TakeAllFitting(o.items);
            foreach (var it in before) { int kept = 0; foreach (var l in o.items) if (l.id == it.id && l.q == it.q) kept += l.count; int took = Math.Max(0, it.count - kept); value += it.id == "gold" ? took : (db.Item(it.id)?.value ?? 0) * took; }
            o.open = true;
            if (!campChest) o.regrowDay = state.time.day + rng.Range(10, 20);
            SaveObjectState(o);
            TrainSkill("stealth", 0.6f, 20 + o.lockLevel * 15);
            Msg("Nikt nie widział, jak opróżniasz: " + o.name.ToLowerInvariant() + ".", MsgType.Good);
            EndPlayerAction(150);
        }

        /// <summary>Po kilkunastu dniach mieszkańcy znów chowają coś do szaf i kufrów – zamek jest jak dawniej.</summary>
        void RestockContainer(MapObject o, bool wasLocked)
        {
            var r = new Rng(o.id * 7919L + o.regrowDay * 31L + Rng.Hash(level?.locationId ?? "?"));
            o.items = MapGenerator.OwnedLoot(db, r, o.data, o.lockLevel);
            MapGenerator.AddAlchemyBookToChest(db, o, r, level.locationId);
            o.open = false; o.locked = wasLocked; o.regrowDay = -1;
            SaveObjectState(o);
        }

        // ================================================================= przyłapanie
        public class ArrestInfo
        {
            public NpcActor victim, officer;
            public string crime, kingdom;
            public int stolen, fine, hours, talkChance, offences;
            public List<ItemStack> stolenItems = new List<ItemStack>();
            public bool jailHere, talkTried;
            public bool wanted;            // zatrzymanie z listu gończego (nie przyłapanie na gorącym uczynku)
            public int tier = 1;           // stopień przestępstwa (część 70): 1 – grzywna/odsiadka/wykręcenie się/walka, 2 – poddanie się/łaska/walka
            public int points;             // punkty listu gończego w chwili zatrzymania
        }
        public ArrestInfo arrest;

        int Offences(string kingdom) => Var("offences_" + (kingdom ?? "none"));

        /// <summary>Gracz przyłapany na przestępstwie – straż (albo sam poszkodowany) daje wybór, jak w BG3.</summary>
        public void Caught(NpcActor victim, string crime, int stolenGold, List<ItemStack> items, NpcActor witness)
        {
            BreakStealth();
            autoPath = null;
            var loc = db.Location(level.locationId);
            NpcActor officer = null; int best = int.MaxValue;
            foreach (var a in level.actors)
                if (a is NpcActor g && g.role == "guard" && !g.dead && !g.hostile) { int d = P2.Cheb(g.Pos, player.Pos); if (d < best) { best = d; officer = g; } }
            var ar = new ArrestInfo { victim = victim, officer = officer ?? witness ?? victim, crime = crime, kingdom = loc?.kingdom, stolen = stolenGold };
            if (items != null) ar.stolenItems.AddRange(items);
            ar.offences = Offences(ar.kingdom);
            int itemsValue = 0; foreach (var it in ar.stolenItems) itemsValue += db.Item(it.id)?.value ?? 0;
            int loot = stolenGold + itemsValue;
            ar.fine = stolenGold + FineCost(50 + 2 * loot + 40 * ar.offences + 8 * state.pc.level);   // zwrot łupu + kara (tylko kara tańsza z talentem)
            ar.hours = Math.Min(72, 12 + 12 * ar.offences + loot / 15);
            ar.jailHere = officer != null && level.entries.ContainsKey("jail") && level.jailX0 >= 0;
            ar.talkChance = Math.Max(5, Math.Min(85, (int)(20 + (stats.Attr("oglada") - 5) * 7 + stats.Skill("trade") * 0.25f + stats.Mod("persuade") * 100 - ar.offences * 10 - (stolenGold + itemsValue > 50 ? 10 : 0))));
            // ofiara i straż zatrzymują się przy złodzieju
            if (officer != null && best > 2 && FindFreeSpotNear(player.Pos) is P2 spot && P2.Cheb(spot, player.Pos) <= 2)
            {
                officer.x = spot.x; officer.y = spot.y;
            }
            arrest = ar;
            Msg((ar.officer?.name ?? "Ktoś") + (officer != null ? " (straż): „Stój! W imieniu prawa!”" : ": „Oddawaj, co {g:ukradłeś|ukradłaś}!”"), MsgType.Bad);
            OnOpenScreen?.Invoke("arrest");
        }

        void ReturnStolen(ArrestInfo ar)
        {
            if (ar.stolen > 0) state.pc.gold = Math.Max(0, state.pc.gold - ar.stolen);
            foreach (var it in ar.stolenItems) RemoveItem(it.id, it.count);
        }

        void AddOffence(string kingdom, int rep)
        {
            SetVar("offences_" + (kingdom ?? "none"), Offences(kingdom) + 1);
            if (!string.IsNullOrEmpty(kingdom)) AddRep(kingdom, -rep);
        }

        /// <summary>Zysk reputacji z zadań i rozmów (Gładka mowa: +20%); straty bez zmian.</summary>
        public int RepGain(int amount) => amount > 0 ? (int)Math.Round(amount * (1 + Math.Max(0f, stats.Mod("rep_gain")))) : amount;

        /// <summary>Grzywna albo łapówka po zniżce z talentów (Gładka mowa: −30%).</summary>
        public int FineCost(int amount) => Math.Max(1, (int)Math.Round(amount * (1 - U.Clamp(stats.Mod("fine_discount"), 0f, 0.9f))));

        /// <summary>Strażnik, który zobaczy poszukiwanego, zatrzymuje go (stopień 1–2: okno zatrzymania). Stopień 3 – bez okna: straż i paladyni od razu wrodzy.</summary>
        internal void CheckWantedGuards()
        {
            if (arrest != null || dialogue != null || level == null || !level.settlement || level.depth != 0 || player.dead) return;
            var loc = db.Location(level.locationId);
            if (loc?.kingdom == null) return;
            int tier = CrimeTier(loc.kingdom);
            if (tier == 0) return;
            if (state.jail != null && !state.jail.served && !state.jail.escaped && state.jail.loc == level.locationId) return;
            if (tier < 3 && Var("wanted_pass_" + level.locationId) > 0) return;   // wykręcił się – do następnej wizyty
            if (GuardsFighting()) return;                                          // straż już walczy – nikt nie zatrzymuje
            int reach = player.Has("stealth") ? 2 : 5;
            foreach (var a in level.actors)
            {
                if (!(a is NpcActor g) || g.dead || g.hostile || g.role != "guard" || g.Has("sleep") || g.Has("stun")) continue;
                if (P2.Cheb(g.Pos, player.Pos) > reach || !Fov.LineOfSight(level, g.Pos, player.Pos)) continue;
                if (tier >= 3)
                {
                    BreakStealth(); autoPath = null;
                    Msg(g.name + " (straż): „To " + (Regicide(loc.kingdom) ? "królobójca" : "wróg korony") + "! Brać " + (state.pc.gender == "f" ? "ją" : "go") + "!”", MsgType.Bad);
                    HostileGuards();
                    return;
                }
                WantedStop(g, loc.kingdom, "list gończy", null);
                return;
            }
        }

        /// <summary>Uzupełnia zatrzymanie (stopień, grzywna, odsiadka, szansa wykręcenia się) wg bieżących punktów listu gończego.</summary>
        void FillWantedArrest(ArrestInfo ar)
        {
            int pts = WantedPoints(ar.kingdom);
            ar.points = pts;
            ar.tier = Math.Max(1, Math.Min(2, CrimeTier(ar.kingdom)));
            ar.offences = Offences(ar.kingdom);
            ar.jailHere = level.entries.ContainsKey("jail") && level.jailX0 >= 0;
            if (ar.tier == 1)
            {
                ar.fine = FineCost(FineTier1(pts));
                ar.hours = HoursTier1(pts, ar.offences);
                ar.talkChance = Math.Max(5, Math.Min(60, (int)(10 + (stats.Attr("oglada") - 5) * 6 + stats.Skill("trade") * 0.2f + stats.Mod("persuade") * 100 - ar.offences * 10)));
            }
            else
            {
                ar.fine = FineCost(FineTier2(pts));
                ar.hours = HoursTier2(pts);
                ar.talkChance = PleaChance(ar.offences);
            }
        }

        /// <summary>Szansa wymodlenia łaski przy stopniu 2: clamp(5 + (Ogłada − 5)×4 + handel×0,2 + perswazja×100 − wykroczenia×10, 5, 60).</summary>
        int PleaChance(int offences)
            => Math.Max(5, Math.Min(60, (int)(5 + (stats.Attr("oglada") - 5) * 4 + stats.Skill("trade") * 0.2f + stats.Mod("persuade") * 100 - offences * 10)));

        void WantedStop(NpcActor guard, string kingdom, string crime, NpcActor victim)
        {
            BreakStealth();
            autoPath = null;
            var ar = new ArrestInfo { victim = victim, officer = guard, crime = crime, kingdom = kingdom, wanted = true };
            FillWantedArrest(ar);
            arrest = ar;
            Msg(guard.name + (crime == "list gończy" ? " (straż): „Stój! Twoja twarz wisi na liście gończym.”" : " (straż): „Stój! W imieniu prawa!”"), MsgType.Bad);
            OnOpenScreen?.Invoke("arrest");
        }

        /// <summary>Po rozliczeniu listu gończego straż w osadzie znów jest spokojna.</summary>
        void ClearWanted(string kingdom)
        {
            ResetWanted(kingdom);
            foreach (var a in level.actors) if (a is NpcActor n && n.role == "guard" && !n.dead) n.hostile = false;
        }

        // ================================================================= przestępstwa (część 70)
        /// <summary>Przestępstwo gracza w osadzie: punkty i reputacja w królestwie, potem reakcja – straż, która widzi, zatrzymuje (stopień ≤ 2),
        /// bez świadka ze straży ofiara się broni, a zatrzyma pierwszy strażnik, który zobaczy. Stopień 3 – straż od razu wroga.</summary>
        public void Crime(NpcActor victim, string what, int points = 40, int rep = 5, bool murder = false)
        {
            var loc = db.Location(level.locationId);
            string kingdom = loc?.kingdom ?? "";
            if (!string.IsNullOrEmpty(kingdom))
            {
                AddWanted(kingdom, points);
                if (rep > 0) AddRep(kingdom, -rep);
                if (murder) SetVar("murder_" + kingdom, 1);
            }
            if (victim != null) victim.crimeCharged += points;
            CrimeReaction(victim, what, kingdom);
        }

        void CrimeReaction(NpcActor victim, string what, string kingdom)
        {
            int tier = string.IsNullOrEmpty(kingdom) ? 3 : CrimeTier(kingdom);   // osada bez królestwa: dawne zasady – od razu walka
            if (tier >= 3)
            {
                if (arrest != null) { arrest = null; OnOpenScreen?.Invoke("arrest_end"); }
                Msg("Popełniasz przestępstwo (" + what + ")! Straż " + LocName(level.locationId) + " rusza na ciebie.", MsgType.Bad);
                HostileGuards();
                if (victim != null && !victim.dead) victim.hostile = true;
                return;
            }
            if (arrest != null) { FillWantedArrest(arrest); return; }   // okno już otwarte (np. cios zabija ofiarę w tej samej akcji)
            var witness = GuardsFighting() ? null : GuardWitness();
            if (witness != null)
            {
                Msg("Popełniasz przestępstwo (" + what + ")! " + witness.name + " to widzi.", MsgType.Bad);
                WantedStop(witness, kingdom, what, victim);
                return;
            }
            Msg("Popełniasz przestępstwo (" + what + ")!" + (GuardsFighting() ? "" : " Nikt ze straży tego nie widział – ale list gończy rośnie, a pierwszy strażnik, który cię zobaczy, zatrzyma cię."), MsgType.Bad);
            if (victim != null && !victim.dead) victim.hostile = true;
        }

        /// <summary>Zabójstwo mieszkańca przez gracza: stawka wg ofiary (mieszkaniec 100 pkt/−15, strażnik 120/−15, nazwany, szlachcic lub kapłan 200/−25,
        /// król – królobójstwo). Naliczone już za tę ofiarę punkty (napaść) są odejmowane, żeby suma wyszła równa stawce.</summary>
        void MurderCrime(NpcActor n)
        {
            string kingdom = db.Location(level.locationId)?.kingdom ?? "";
            if (n.role == "king")
            {
                if (arrest != null) { arrest = null; OnOpenScreen?.Invoke("arrest_end"); }
                RegicideDeed(n, kingdom);
                return;
            }
            int pts = 100, rep = 15; string what = "morderstwo";
            if (n.role == "guard") { pts = 120; what = "zabójstwo strażnika"; }
            else if ((!n.generic && n.npcId != null) || n.role == "noble" || n.role == "priest") { pts = 200; rep = 25; what = "zabójstwo"; }
            int already = n.crimeCharged;
            Crime(n, what, Math.Max(0, pts - already), Math.Max(0, rep - (already > 0 ? 5 : 0)), murder: true);
        }

        public bool ArrestPay()
        {
            var ar = arrest; if (ar == null || ar.tier >= 2) return false;
            if (ar.wanted)
            {
                if (state.pc.gold < ar.fine) { Msg("Nie masz tylu pieniędzy.", MsgType.Bad); return false; }
                state.pc.gold -= ar.fine;
                ClearWanted(ar.kingdom);
                Msg("Płacisz grzywnę (" + Money(ar.fine) + "). " + (ar.officer?.name ?? "Strażnik") + " zdziera twój list gończy z deski: „Twoje imię jest czyste. Następnym razem nie skończy się na pieniądzach.”", MsgType.Info);
                arrest = null;
                OnOpenScreen?.Invoke("arrest_end");
                return true;
            }
            int afterReturn = state.pc.gold - ar.stolen;
            int fine = ar.fine - ar.stolen;   // skradzione oddajesz, reszta to kara
            if (afterReturn < fine) { Msg("Nie masz tylu pieniędzy.", MsgType.Bad); return false; }
            ReturnStolen(ar);
            state.pc.gold -= fine;
            AddOffence(ar.kingdom, 2);
            Msg("Oddajesz łup i płacisz " + Money(fine) + " grzywny. " + (ar.officer?.name ?? "Strażnik") + ": „Żebym cię więcej na tym nie " + (ar.officer?.gender == "f" ? "złapała" : "złapał") + ".”", MsgType.Info);
            arrest = null;
            OnOpenScreen?.Invoke("arrest_end");
            return true;
        }

        /// <summary>Stopień 1: wykręcenie się (porażka – grzywna ×1,5, +12 h). Stopień 2: prośba o łaskę (jedna próba – sukces: odsiadka ×0,5, porażka: +12 h, maks. 120).</summary>
        public void ArrestTalk()
        {
            var ar = arrest; if (ar == null || ar.talkTried) return;
            ar.talkTried = true;
            if (ar.tier >= 2)
            {
                if (rng.Next(100) < ar.talkChance)
                {
                    ar.hours = Math.Max(1, (int)Math.Round(ar.hours * 0.5));
                    Msg((ar.officer?.name ?? "Strażnik") + " długo milczy. „Dobra. Powiem w sądzie, że {g:okazałeś|okazałaś} skruchę.” Odsiadka skrócona do " + ar.hours + " godz.", MsgType.Good);
                    TrainSkill("trade", 0.8f, 50);
                }
                else
                {
                    ar.hours = Math.Min(120, ar.hours + 12);
                    Msg((ar.officer?.name ?? "Strażnik") + ": „Łaski? Za krew się płaci.” Wyrok rośnie do " + ar.hours + " godz.", MsgType.Bad);
                }
                return;
            }
            if (ar.wanted && rng.Next(100) < ar.talkChance)
            {
                Msg((ar.officer?.name ?? "Strażnik") + " jeszcze raz patrzy na list i na ciebie. „Rysownik się postarał… Idź. Ale przy bramie spytają cię znowu.”", MsgType.Good);
                TrainSkill("trade", 0.8f, 50);
                SetVar("wanted_" + ar.kingdom, Math.Max(1, Var("wanted_" + ar.kingdom) / 2));
                arrest = null;
                SetVar("wanted_pass_" + level.locationId, 1);
                OnOpenScreen?.Invoke("arrest_end");
                return;
            }
            if (!ar.wanted && rng.Next(100) < ar.talkChance)
            {
                ReturnStolen(ar);
                Msg("Tłumaczysz, że to nieporozumienie – oddajesz „znalezioną” sakiewkę. " + (ar.officer?.name ?? "Strażnik") + " macha ręką: „Tym razem ci się upiekło.”", MsgType.Good);
                TrainSkill("trade", 0.8f, 50);
                arrest = null;
                OnOpenScreen?.Invoke("arrest_end");
                return;
            }
            ar.fine = (int)Math.Round(ar.fine * 1.5f);
            ar.hours = Math.Min(96, ar.hours + 12);
            Msg((ar.officer?.name ?? "Strażnik") + ": „Za głupca mnie masz? Kara rośnie.”", MsgType.Bad);
        }

        /// <summary>Opór przy zatrzymaniu: +40 pkt, reputacja −5, straż (i poszkodowany) rzuca się na gracza.</summary>
        public void ArrestFight()
        {
            var ar = arrest; if (ar == null) return;
            arrest = null;
            OnOpenScreen?.Invoke("arrest_end");
            if (!string.IsNullOrEmpty(ar.kingdom))
            {
                AddWanted(ar.kingdom, 40);
                AddRep(ar.kingdom, -5);
            }
            Msg("Stawiasz opór. Straż " + LocName(level.locationId) + " rusza na ciebie.", MsgType.Bad);
            HostileGuards();
            if (ar.victim != null && !ar.victim.dead) ar.victim.hostile = true;
            if (ar.officer != null && !ar.officer.dead) ar.officer.hostile = true;
        }

        /// <summary>Stopień 1: odsiadka (areszt w osadzie albo dyby, połowa czasu).</summary>
        public void ArrestJail()
        {
            var ar = arrest; if (ar == null || ar.tier >= 2) return;
            arrest = null;
            OnOpenScreen?.Invoke("arrest_end");
            ReturnStolen(ar);
            AddOffence(ar.kingdom, 3);
            if (!ar.jailHere) { Stocks(ar); if (ar.wanted) ClearWanted(ar.kingdom); return; }
            Imprison(ar);
        }

        /// <summary>Stopień 2: „Poddaj się” – grzywna i odsiadka razem; gdy brak talorów, zabierają wszystkie.</summary>
        public void ArrestSurrender()
        {
            var ar = arrest; if (ar == null || ar.tier < 2) return;
            arrest = null;
            OnOpenScreen?.Invoke("arrest_end");
            var c = state.pc;
            int pay = Math.Min(c.gold, ar.fine);
            c.gold -= pay;
            Msg(pay >= ar.fine ? "Płacisz grzywnę (" + Money(pay) + ") i oddajesz się w ręce straży."
                : "Za mało na grzywnę (" + Money(ar.fine) + ") – strażnicy zabierają wszystko, co masz: " + Money(pay) + ".", MsgType.Bad);
            AddOffence(ar.kingdom, 3);
            if (!ar.jailHere) { Stocks(ar); ClearWanted(ar.kingdom); return; }
            Imprison(ar);
        }

        /// <summary>Bez aresztu w osadzie – dyby na placu (czas mija, wstyd, bez konfiskaty): stopień 1 połowa wyroku, stopień 2 pełny.</summary>
        void Stocks(ArrestInfo ar)
        {
            int h = ar.tier >= 2 ? ar.hours : Math.Max(4, ar.hours / 2);
            Msg("Zakuwają cię w dyby na placu na " + h + " godz. Dzieci rzucają w ciebie zgniłymi jabłkami.", MsgType.Bad);
            WorkFor(h * 60);
            Msg("Sołtys każe cię wypuścić. {g:Wolny|Wolna} – ale ludzie długo będą pamiętać.", MsgType.Info);
        }

        public int NowMinutes => state.time.day * 1440 + state.time.minute;

        /// <summary>Gracz siedzi w zamkniętej celi (wyrok trwa).</summary>
        public bool InJailCell
        {
            get
            {
                var j = state.jail;
                return j != null && !j.served && !j.escaped && level != null && level.locationId == j.loc && level.depth == 0 && j.InCell(player.x, player.y);
            }
        }

        bool HostileAdjacent()
        {
            foreach (var a in level.actors) if (!a.dead && a != player && IsHostileToPlayer(a) && P2.Cheb(a.Pos, player.Pos) <= 1) return true;
            return false;
        }

        void Imprison(ArrestInfo ar)
        {
            var c = state.pc;
            var j = new JailState
            {
                loc = level.locationId, kingdom = ar.kingdom, hours = ar.hours, releaseAt = NowMinutes + ar.hours * 60, tier = Math.Max(1, ar.tier),
                cellX0 = level.jailX0, cellY0 = level.jailY0, cellX1 = level.jailX1, cellY1 = level.jailY1
            };
            // areszt mógł zostać na mapie bez celi (np. zmiana lokacji przy otwartym oknie aresztu) – wtedy dyby
            if (!level.entries.TryGetValue("jail", out var jailEntry) || level.jailX0 < 0
                || !(FindFreeSpotNear(jailEntry, p => j.InCell(p.x, p.y)) is P2 cell))
            {
                Stocks(ar);
                if (ar.wanted) ClearWanted(ar.kingdom);
                return;
            }
            // konfiskata: sakiewka, broń i plecak (przedmioty fabularne zostają); czasem wytrych w cholewie buta umyka uwadze
            bool hidLockpick = CountItem("lockpick") > 0 && rng.Chance(0.2f + stats.Skill("stealth") / 250f);
            j.depositGold = c.gold; c.gold = 0;
            foreach (var sl in new[] { "weapon", "offhand" }) if (c.equip.TryGetValue(sl, out var e) && e != null) { j.depositEquip[sl] = e; c.equip.Remove(sl); }
            foreach (var sl in new[] { "weapon", "offhand" }) if (c.altEquip.TryGetValue(sl, out var e2) && e2 != null) { j.depositEquip["alt_" + sl] = e2; c.altEquip.Remove(sl); }
            for (int i = c.inventory.Count - 1; i >= 0; i--)
            {
                var s = c.inventory[i];
                if (db.Item(s.id)?.type == "quest") continue;
                j.deposit.Add(s); c.inventory.RemoveAt(i);
            }
            if (hidLockpick) { int k = j.deposit.FindIndex(x => x.id == "lockpick"); if (k >= 0) { var lp = j.deposit[k]; if (--lp.count <= 0) j.deposit.RemoveAt(k); AddItem("lockpick", 1, false); } }
            state.jail = j;
            BreakStealth();
            foreach (var a in level.actors) if (a is NpcActor n && (n.role == "guard" || n == ar.victim)) n.hostile = false;
            ResetWanted(ar.kingdom);
            player.x = cell.x; player.y = cell.y;
            CompanionOnImprison();
            ApplyJailToLevel();
            stats.Recalc();
            UpdateVisibility();
            Msg("Strażnicy odbierają ci sakiewkę, broń i plecak (trafią do depozytu) i zatrzaskują kratę celi. Wyrok: " + ar.hours + " godz.", MsgType.Bad);
            Msg("Możesz odsiedzieć wyrok (R – odpoczynek/sen) albo spróbować ucieczki" + (hidLockpick ? " – strażnicy przeoczyli wytrych w cholewie twojego buta…" : "."), MsgType.Info);
            Journal("{g:Trafiłem|Trafiłam} do aresztu w " + LocName(j.loc) + " (" + ar.crime + ").");
            OnLevelChanged?.Invoke();
        }

        /// <summary>Gracz siedzi teraz w celi (wyrok trwa, jest na tym poziomie).</summary>
        internal bool InJailNow => state.jail is JailState j && !j.served && !j.escaped && level != null && level.locationId == j.loc && level.depth == 0 && j.InCell(player.x, player.y);

        /// <summary>Szansa wyważenia kraty bez wytrycha: (Siła − 15) × 1,5%, najwyżej 15% – ostateczność dla bardzo silnych.</summary>
        public int ForceCellChance => U.Clamp((int)((stats.Attr("sila") - 15) * 1.5f), 0, 15);
        public const int ForceCellCooldownMinutes = 120, ForceCellPenaltyHours = 12;

        /// <summary>Wyważenie kraty celi (bez wytrycha): Siła, raz na 2 godz. Porażka hałasuje – strażnik w pobliżu słyszy (50%) i dokłada 12 godz. wyroku.</summary>
        internal void ForceCellDoor(MapObject o)
        {
            var j = state.jail;
            if (j == null) return;
            if (NowMinutes < Var("jail_force_at")) { Msg("Ręce jeszcze drżą po ostatniej próbie. Krata poczeka – spróbuj za jakiś czas.", MsgType.Info); return; }
            SetVar("jail_force_at", NowMinutes + ForceCellCooldownMinutes);
            if (rng.Next(100) < ForceCellChance)
            {
                o.locked = false; o.open = true;
                Msg("Zapierasz się o pręty. Zawias kraty puszcza z jękiem – droga wolna. Teraz po cichu…", MsgType.Good);
                SaveObjectState(o);
            }
            else
            {
                bool heard = false;
                foreach (var a in level.actors)
                    if (a is NpcActor g && g.role == "guard" && !g.dead && !g.hostile && !g.Has("sleep") && P2.Cheb(g.Pos, player.Pos) <= 12) { heard = rng.Chance(0.5); break; }
                if (heard)
                {
                    j.hours += ForceCellPenaltyHours; j.releaseAt += ForceCellPenaltyHours * 60;
                    Msg("Klucznik wali pałką w kratę: „Jeszcze raz, a posiedzisz dłużej!” Wyrok +" + ForceCellPenaltyHours + " godz.", MsgType.Bad);
                }
                else Msg("Krata trzeszczy, ale trzyma.", MsgType.Info);
            }
            EndPlayerAction(100);
        }

        /// <summary>Koszt odsiadki (po pełnym wyroku): Osłabienie na połowę czasu wyroku (co najmniej 6 godz.). Nie mija w podróży – trzeba je przeczekać.</summary>
        void JailToll(JailState j)
        {
            int hours = JailWeaknessHours(j.hours);
            AddStatus(player, "weakened", hours * 3600 / Math.Max(1, db.config.secondsPerTurn));
            Msg("Dni w celi zrobiły swoje – przez " + hours + " godz. jesteś {g:osłabiony|osłabiona}.", MsgType.Bad);
        }

        public static int JailWeaknessHours(int sentenceHours) => Math.Max(6, (sentenceHours + 1) / 2);

        /// <summary>Stan kraty celi i skrzyni z depozytem wg wyroku (po wczytaniu poziomu albo zmianie stanu).</summary>
        public void ApplyJailToLevel()
        {
            var j = state.jail;
            if (level == null) return;
            foreach (var o in level.objects)
            {
                if (o.data2 == "cell" && o.kind == "door")
                {
                    bool lockedNow = j != null && j.loc == level.locationId && !j.served && !j.escaped;
                    if (j == null || j.loc != level.locationId) { o.locked = true; o.open = false; continue; }
                    if (lockedNow) { o.locked = true; o.open = false; }
                    else if (j.served) { o.locked = false; o.open = true; }
                }
                if (o.data2 == "deposit" && o.kind == "chest")
                {
                    o.items.Clear();
                    if (j != null && j.loc == level.locationId)
                    {
                        foreach (var it in j.deposit) o.items.Add(it.Clone());
                        foreach (var kv in j.depositEquip) if (kv.Value != null) o.items.Add(kv.Value.Clone());
                        if (j.depositGold > 0) o.items.Add(new ItemStack("gold", j.depositGold));
                        if (j.served) o.locked = false;
                    }
                }
            }
        }

        /// <summary>Odbiór rzeczy z depozytu (po odsiadce – otwarta skrzynia; po ucieczce – trzeba ją otworzyć wytrychem).</summary>
        public bool ClaimDeposit(MapObject o)
        {
            var j = state.jail;
            if (j == null || j.loc != level.locationId) { Msg("Skrzynia z depozytem jest pusta.", MsgType.Info); return false; }
            if (o.locked)
            {
                if (CountItem("lockpick") > 0 && TryLockpick(o)) { }
                else { Msg("Skrzynia z depozytem jest zamknięta. Klucz ma klucznik.", MsgType.Info); return false; }
            }
            var c = state.pc;
            c.gold += j.depositGold;
            foreach (var it in j.deposit) AddStack(it, false);
            foreach (var kv in j.depositEquip)
            {
                if (kv.Value == null) continue;
                if (kv.Key.StartsWith("alt_"))
                {
                    string sl = kv.Key.Substring(4);
                    if (!c.altEquip.ContainsKey(sl) || c.altEquip[sl] == null) c.altEquip[sl] = kv.Value; else c.inventory.Add(kv.Value);
                    continue;
                }
                if (!c.equip.ContainsKey(kv.Key) || c.equip[kv.Key] == null) c.equip[kv.Key] = kv.Value; else c.inventory.Add(kv.Value);
            }
            Msg("Odbierasz swoje rzeczy z depozytu" + (j.depositGold > 0 ? " i sakiewkę (" + Money(j.depositGold) + ")" : "") + ".", MsgType.Good);
            j.deposit.Clear(); j.depositEquip.Clear(); j.depositGold = 0;
            o.items.Clear();
            if (j.served || j.escaped) state.jail = null;
            stats.Recalc();
            EndPlayerAction(100);
            return true;
        }

        /// <summary>Co turę na poziomie z aresztem: koniec wyroku, ucieczka z celi, alarm straży.</summary>
        void TickJail()
        {
            var j = state.jail;
            if (j == null || level == null || level.locationId != j.loc || level.depth != 0) return;
            if (!j.served && !j.escaped)
            {
                if (NowMinutes >= j.releaseAt)
                {
                    j.served = true;
                    ApplyJailToLevel();
                    ResetWanted(j.kingdom);
                    Msg("Zgrzyt klucza w zamku. Klucznik: „{g:Odsiedziałeś|Odsiedziałaś} swoje. Rzeczy odbierz z depozytu – skrzynia przy kracie.”", MsgType.Good);
                    JailToll(j);
                    Journal("{g:Odsiedziałem|Odsiedziałam} wyrok w " + LocName(j.loc) + ".");
                    return;
                }
                if (state.pc.food < 35) state.pc.food = 35;   // miska kaszy i woda od klucznika
                if (!j.InCell(player.x, player.y))
                {
                    j.escaped = true;
                    Msg("Wymykasz się z celi. Jeśli straż cię zobaczy – podniesie alarm. Depozyt wciąż w skrzyni przy kracie.", MsgType.Info);
                }
            }
            if (j.escaped && !j.wantedSet)
            {
                foreach (var a in level.actors)
                {
                    if (!(a is NpcActor g) || g.role != "guard" || g.dead || g.hostile) continue;
                    if (P2.Cheb(g.Pos, player.Pos) <= 7 && Fov.LineOfSight(level, g.Pos, player.Pos))
                    {
                        RaiseEscapeAlarm(j);
                        Msg(g.name + ": „Więzień ucieka! Łapać go!”", MsgType.Bad);
                        break;
                    }
                }
            }
        }

        void RaiseEscapeAlarm(JailState j)
        {
            if (j.wantedSet) return;
            j.wantedSet = true;
            if (level != null && level.locationId == j.loc) foreach (var a in level.actors) if (a is NpcActor n && n.role == "guard") n.hostile = true;
            if (!string.IsNullOrEmpty(j.kingdom))
            {
                AddWanted(j.kingdom, 80);
                AddRep(j.kingdom, -5);
                if (j.tier >= 2) SetVar("murder_" + j.kingdom, 1);   // ucieczka zachowuje stopień wyroku
            }
            Journal("{g:Uciekłem|Uciekłam} z aresztu w " + LocName(j.loc) + " – wystawiono list gończy.");
        }

        /// <summary>Opuszczenie lokacji z aresztem przed końcem wyroku = ucieczka.</summary>
        void OnLeaveJailLocation()
        {
            var j = state.jail;
            if (j == null || level == null || level.locationId != j.loc) return;
            if (!j.served) { j.escaped = true; if (!j.wantedSet) { RaiseEscapeAlarm(j); Msg("{g:Uciekłeś|Uciekłaś} z aresztu – w okolicy rozwieszają listy gończe.", MsgType.Bad); } }
            if (j.deposit.Count == 0 && j.depositEquip.Count == 0 && j.depositGold == 0) state.jail = null;
        }

        public string JailStatusText()
        {
            var j = state.jail;
            if (j == null) return null;
            if (j.served) return "Wyrok odsiedziany – odbierz rzeczy z depozytu w " + LocName(j.loc) + ".";
            if (j.escaped) return "Uciekinier z aresztu w " + LocName(j.loc) + (j.wantedSet ? " – list gończy." : ".");
            int left = Math.Max(0, j.releaseAt - NowMinutes);
            return "W areszcie: zostało " + (left / 60) + " h " + (left % 60) + " min.";
        }
    }
}
