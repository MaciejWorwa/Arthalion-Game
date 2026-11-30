// Arthalion RPG - zużycie i naprawa sprzętu, ulepszenia kowalskie, runy, wypalanie się pochodni i latarni.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arthalion
{
    public partial class Game
    {
        // ================================================================= zużycie
        /// <summary>Zużywa egzemplarz w danym miejscu ekwipunku i ostrzega przy progach uszkodzenia.</summary>
        public void WearSlot(string slot, int amount)
        {
            var c = state.pc;
            if (amount <= 0 || !c.equip.TryGetValue(slot, out var s) || s == null) return;
            int mx = Gear.MaxDur(db, s);
            if (mx <= 0) return;
            float before = Gear.Cond(db, s);
            if (before <= 0) return;
            s.dur = Math.Max(0, Gear.Dur(db, s) - amount);
            float after = Gear.Cond(db, s);
            var d = db.Item(s.id);
            string n = Gear.DisplayName(db, s);
            if (after <= 0) Msg(n + " – " + (d.type == "weapon" ? "zniszczona broń ledwie się do czegoś nadaje" : "zniszczony, nie chroni") + "! Napraw u kowala, przy kowadle albo zestawem naprawczym.", MsgType.Bad);
            else if (after <= 0.25f && before > 0.25f) Msg(n + " jest uszkodzony" + (d.type == "weapon" ? " (−15% obrażeń)." : " (−25% ochrony)."), MsgType.Bad);
            if ((after <= 0.25f) != (before <= 0.25f) || after <= 0) stats.Recalc();
        }

        float WearChance(string slot)
        {
            var c = state.pc;
            if (!c.equip.TryGetValue(slot, out var s) || s == null) return 0;
            return Math.Max(0, (1 + stats.Mod("wear")) * Gear.WearMult(db, s, stats.runeBoost));
        }

        /// <summary>Gracz trafił bronią.</summary>
        void WearWeaponOnHit(bool ranged, bool crit, Actor target)
        {
            float ch = (ranged ? 0.3f : 0.5f) + (crit ? 0.25f : 0) + (ActorArmor(target) >= 4 ? 0.25f : 0);
            ch *= WearChance("weapon");
            if (rng.Chance(Math.Min(1, ch))) WearSlot("weapon", 1);
        }

        // Zużycie pancerza – stałe do strojenia (wyrównane do tempa zużycia broni: broń traci 1 pkt z szansą 50% za trafienie, łuk 30%).
        /// <summary>Szansa, że trafienie w dany element pancerza go zużywa (wcześniej 85%).</summary>
        const float ArmorWearChance = 0.7f;
        /// <summary>Szansa, że zablokowany cios zużywa tarczę (wcześniej 90%).</summary>
        const float ShieldWearChance = 0.7f;
        /// <summary>Od tylu obrażeń przed pancerzem cios zużywa element o 1 pkt więcej (wcześniej 12 – od 4. poziomu prawie każdy cios).</summary>
        const float HeavyHitDamage = 18f;
        /// <summary>Miejsca trafienia: korpus dwa razy częściej niż nogi, głowa i płaszcz (losowane spośród założonych elementów).</summary>
        static readonly string[] ArmorHitLocations = { "body", "body", "legs", "head", "cloak" };

        /// <summary>Gracz oberwał fizycznie – zużywa się tarcza (przy bloku) albo jedna część pancerza.</summary>
        void WearArmorOnHit(float rawDmg, string type, bool blocked)
        {
            var c = state.pc;
            int amount = 1 + (rawDmg >= HeavyHitDamage ? 1 : 0) + (type == "acid" ? 1 : 0);
            if (blocked && c.equip.ContainsKey("offhand"))
            {
                if (rng.Chance(Math.Min(1, ShieldWearChance * WearChance("offhand")))) WearSlot("offhand", amount);
                return;
            }
            // trafienie w jedną z założonych części pancerza – tylko części, które w ogóle się zużywają
            var cand = new List<string>();
            foreach (var sl in ArmorHitLocations) if (c.equip.TryGetValue(sl, out var st) && st != null && Gear.MaxDur(db, st) > 0) cand.Add(sl);
            if (cand.Count == 0) return;
            string pick = rng.Pick(cand);
            if (rng.Chance(Math.Min(1, ArmorWearChance * WearChance(pick)))) WearSlot(pick, amount);
        }

        // ================================================================= praca przez czas (naprawa, ulepszenie, runy)
        /// <summary>Upływ czasu przy pracy; przerywa ją wróg w polu widzenia. Zwraca ukończoną część (0–1).</summary>
        public float WorkFor(int minutes)
        {
            if (minutes <= 0) return 1f;
            if (level == null)
            {
                AdvanceTimeMinutes(minutes);
                var c = state.pc;
                c.food = Math.Max(0, c.food - 2.5f * minutes / 60f);
                c.fatigue = Math.Min(100, c.fatigue + 3f * minutes / 60f);
                return 1f;
            }
            int turns = Math.Max(1, minutes * 60 / db.config.secondsPerTurn);
            for (int i = 0; i < turns; i++)
            {
                EndPlayerAction(100);
                if (player.dead || gameOver) return i / (float)turns;
                if (InCombatVisibleEnemy()) { Msg("Przerywasz pracę – zbliża się wróg!", MsgType.Bad); return (i + 1) / (float)turns; }
            }
            return 1f;
        }

        int WorkMinutes(float baseMinutes) => Math.Max(10, (int)Math.Round(baseMinutes * Math.Max(0.3f, 1 - stats.Mod("craft_speed"))));

        // ================================================================= naprawa
        public class RepairPlan
        {
            public bool can; public string why;
            public float from, to;            // stan przed i po
            public string material; public int units;
            public ItemStack glue;
            public int minutes, price;
        }

        public const int GlueRepairMinutes = 20;
        ItemStack selectedRepairGlue;

        public ItemStack RepairGlueStack(string id)
        {
            if (selectedRepairGlue?.id == id && state.pc.inventory.Contains(selectedRepairGlue)) return selectedRepairGlue;
            return state.pc.inventory.FindLast(s => s.id == id);
        }
        /// <summary>Spoiwa alchemiczne do naprawy (przedmioty z <c>use.repair</c>), od najsłabszego.</summary>
        public List<ItemDef> RepairGlues() => db.items.Values.Where(d => d.use != null && d.use.repair > 0).OrderBy(d => d.use.repair).ToList();

        public float ForgeRepairCap => Math.Min(1f, 0.5f + stats.Skill("smithing") / 200f);
        public float KitRepairCap => Math.Min(0.95f, 0.4f + stats.Skill("smithing") / 200f + stats.Mod("field_repair") * 0.75f);

        /// <summary>Plan naprawy: mode = forge (kowadło + materiał), kit (zestaw naprawczy), npc (kowal za opłatą).</summary>
        public RepairPlan PlanRepair(ItemStack s, string mode)
        {
            var p = new RepairPlan();
            var d = db.Item(s?.id);
            if (d == null || Gear.MaxDur(db, s) <= 0) { p.why = "Ten przedmiot się nie zużywa."; return p; }
            p.from = Gear.Cond(db, s);
            if (p.from >= 0.995f) { p.to = 1; p.why = "Przedmiot jest w pełni sprawny."; return p; }
            if (mode == "npc")
            {
                p.to = 1f;
                p.price = Math.Max(2, (int)Math.Ceiling(d.value * (1 - p.from) * 0.4f * (1 + 0.3f * s.up) * stats.PriceFactor()) + 2);
                p.minutes = 60;
                if (state.pc.gold < p.price) { p.why = "Kowal chce " + p.price + " " + db.config.currencyShort + " – nie stać cię."; return p; }
                p.can = true; return p;
            }
            var glue = db.Item(mode);
            if (glue?.use != null && glue.use.repair > 0)
            {
                // spoiwo alchemiczne: stała część wytrzymałości, do pełna, bez kowadła i bez Kowalstwa
                p.glue = RepairGlueStack(mode);
                p.to = Math.Min(1f, p.from + glue.use.repair * QualityMultiplier(p.glue?.q ?? 0));
                p.material = glue.id; p.units = 1;
                p.minutes = GlueRepairMinutes;
                if (p.glue == null) { p.why = "Brakuje: " + glue.name + " (uwarzysz w alchemii)."; return p; }
                p.can = true; return p;
            }
            if (mode == "kit")
            {
                float cap = KitRepairCap;
                p.to = Math.Min(cap, p.from + 0.35f * (1 + stats.Mod("field_repair")));
                p.material = "repair_kit"; p.units = 1;
                p.minutes = WorkMinutes(30);
                if (p.to <= p.from + 0.005f) { p.why = "W polu naprawisz najwyżej do " + Pct(cap) + " (Kowalstwo " + (int)stats.Skill("smithing") + "). Resztę zrobisz przy kowadle albo u kowala."; return p; }
                if (CountItem("repair_kit") < 1) { p.why = "Brakuje zestawu naprawczego (kupisz u kowala)."; return p; }
                p.can = true; return p;
            }
            // kuźnia
            float fcap = ForgeRepairCap;
            p.to = Math.Max(p.from, fcap);
            p.material = Gear.RepairMaterial(d, out float per);
            float restore = p.to - p.from;
            p.units = Math.Max(1, (int)Math.Ceiling(restore / per - 0.001f));
            p.minutes = WorkMinutes(restore * 240f);
            if (!NearStation("forge")) { p.why = "Potrzebne kowadło w kuźni."; return p; }
            if (restore <= 0.005f) { p.why = "Twoje Kowalstwo (" + (int)stats.Skill("smithing") + ") pozwala naprawić najwyżej do " + Pct(fcap) + ". Resztę zrobi kowal za opłatą."; return p; }
            if (CountItem(p.material) < p.units) { p.why = "Brakuje: " + db.ItemName(p.material) + " (" + CountItem(p.material) + "/" + p.units + ")."; return p; }
            p.can = true; return p;
        }

        static string Pct(float v) => (int)Math.Round(v * 100) + "%";

        /// <summary>Trudność pracy kowalskiej przy przedmiocie (nauka Kowalstwa): pospolity 20, niepospolity 40, rzadki 60, legendarny 85; Czerwona Stal +10.</summary>
        public static float GearDifficulty(ItemDef d)
        {
            if (d == null) return 20;
            float v = d.rarity == "legendary" ? 85 : d.rarity == "rare" ? 60 : d.rarity == "uncommon" ? 40 : 20;
            if (d.material == "red_steel" || d.material == "plate") v += 10;
            return v;
        }

        public bool Repair(ItemStack s, string mode)
        {
            var p = PlanRepair(s, mode);
            if (!p.can) { Msg(p.why, MsgType.Bad); return false; }
            string n = Gear.DisplayName(db, s);
            if (mode == "npc")
            {
                state.pc.gold -= p.price;
                Msg("Kowal zabiera się do pracy: " + n + ". Czekasz godzinę.", MsgType.Info);
                WorkFor(p.minutes);
                Gear.SetCond(db, s, 1f);
                Msg(n + " jak nowy (zapłacono " + Money(p.price) + ").", MsgType.Good);
                stats.Recalc();
                return true;
            }
            if (p.glue != null) { if (!ConsumeOne(p.glue)) return false; selectedRepairGlue = null; }
            else if (!RemoveItem(p.material, p.units)) return false;
            float done = WorkFor(p.minutes);
            float to = p.from + (p.to - p.from) * done;
            Gear.SetCond(db, s, to);
            bool glued = mode != "forge" && mode != "kit";
            if (!glued) TrainSkill("smithing", 0.3f + (to - p.from) * 2.5f, GearDifficulty(db.Item(s.id)));   // klej nie uczy kowalstwa
            Msg((done < 0.999f ? "Naprawa przerwana: " : glued ? "Sklejasz: " : "Naprawiasz: ") + n + " – stan " + Pct(to) + ".", done < 0.999f ? MsgType.Info : MsgType.Good);
            stats.Recalc();
            return true;
        }

        // ================================================================= ulepszenia
        public class UpgradePlan
        {
            public bool can; public string why;
            public int toLevel, skillReq, minutes, price;
            public List<KeyValuePair<string, int>> mats = new List<KeyValuePair<string, int>>();
        }

        static readonly int[] UpSkill = { 15, 40, 65 };
        static readonly int[] UpBaseUnits = { 2, 3, 3 };
        static readonly int[] UpMinutes = { 120, 180, 240 };

        public static string UpgradeEffects(ItemDef item)
        {
            var effects = new List<string>();
            if (item.weapon != null) effects.Add("+7% obrażeń i +1 celności");
            if (item.armor?.armor > 0) effects.Add("+1 pancerza");
            if (item.armor?.block > 0) effects.Add("+3 pkt bloku");
            effects.Add("+10% maks. wytrzymałości");
            return string.Join(", ", effects);
        }

        public UpgradePlan PlanUpgrade(ItemStack s, bool npc)
        {
            var p = new UpgradePlan();
            var d = db.Item(s?.id);
            if (d == null || Gear.MaxDur(db, s) <= 0 || (d.weapon == null && d.armor == null)) { p.why = "Tego przedmiotu nie da się ulepszyć."; return p; }
            if (s.up >= Gear.MaxUpgrade) { p.toLevel = s.up; p.why = "Osiągnięto najwyższy poziom ulepszenia (+" + Gear.MaxUpgrade + ")."; return p; }
            int n = s.up;
            p.toLevel = n + 1;
            p.skillReq = UpSkill[n];
            if (npc)
            {
                if (p.toLevel > 2) { p.why = "Zwykły kowal ulepszy najwyżej do +2. Poziom +3 wymaga mistrzowskich rąk (Kowalstwo " + UpSkill[2] + ")."; return p; }
                p.price = (int)Math.Round((d.value * (n == 0 ? 0.5f : 1.0f) + (n == 0 ? 25 : 60)) * stats.PriceFactor());
                p.minutes = UpMinutes[n];
                if (Gear.Cond(db, s) < 0.75f) { p.why = "Najpierw trzeba go naprawić (stan co najmniej 75%)."; return p; }
                if (state.pc.gold < p.price) { p.why = "Kowal chce " + p.price + " " + db.config.currencyShort + " – nie stać cię."; return p; }
                p.can = true; return p;
            }
            string mat = Gear.RepairMaterial(d, out _);
            p.mats.Add(new KeyValuePair<string, int>(mat, UpBaseUnits[n]));
            if (n == 1) p.mats.Add(new KeyValuePair<string, int>("steel_ingot", 1));
            if (n == 2) p.mats.Add(new KeyValuePair<string, int>("red_steel_ingot", 1));
            if (d.material == "iron" || d.material == "steel" || d.material == "red_steel") p.mats.Add(new KeyValuePair<string, int>("coal", n + 1));
            // ta sama sztaba w dwóch wpisach – zsumuj
            var merged = new Dictionary<string, int>();
            foreach (var kv in p.mats) U.Add(merged, kv.Key, kv.Value);
            p.mats.Clear(); foreach (var kv in merged) p.mats.Add(kv);
            p.minutes = WorkMinutes(UpMinutes[n]);
            if (!NearStation("forge")) { p.why = "Potrzebne kowadło w kuźni."; return p; }
            if (stats.Skill("smithing") < p.skillReq) { p.why = "Wymaga Kowalstwa " + p.skillReq + " (masz " + (int)stats.Skill("smithing") + ")."; return p; }
            if (Gear.Cond(db, s) < 0.75f) { p.why = "Najpierw napraw przedmiot (stan co najmniej 75%)."; return p; }
            foreach (var kv in p.mats) if (CountItem(kv.Key) < kv.Value) { p.why = "Brakuje: " + db.ItemName(kv.Key) + " (" + CountItem(kv.Key) + "/" + kv.Value + ")."; return p; }
            p.can = true; return p;
        }

        public bool Upgrade(ItemStack s, bool npc)
        {
            var p = PlanUpgrade(s, npc);
            if (!p.can) { Msg(p.why, MsgType.Bad); return false; }
            float cond = Gear.Cond(db, s);
            if (npc)
            {
                state.pc.gold -= p.price;
                Msg("Kowal rozpala palenisko i bierze się za ulepszenie. Czekasz " + p.minutes / 60 + " h.", MsgType.Info);
                WorkFor(p.minutes);
            }
            else
            {
                float done = WorkFor(p.minutes);
                if (done < 0.999f) { Msg("Praca przerwana – ulepszenie niedokończone (materiały zostają).", MsgType.Info); return false; }
                foreach (var kv in p.mats) RemoveItem(kv.Key, kv.Value);
                TrainSkill("smithing", 1.2f * p.toLevel, new[] { 35f, 60f, 85f }[Math.Max(1, Math.Min(3, p.toLevel)) - 1]);
                GainXp(8 * p.toLevel, "ulepszenie");
            }
            s.up = p.toLevel;
            Gear.SetCond(db, s, cond);
            var d = db.Item(s.id);
            Msg("Ulepszono: " + Gear.DisplayName(db, s) + " (" + UpgradeEffects(d) + ")" + (s.up >= Gear.MaxUpgrade ? " – zyskuje drugie gniazdo na runę!" : "."), MsgType.Good);
            stats.Recalc();
            return true;
        }

        // ================================================================= runy
        public class RunePlan { public bool can; public string why; public int chance, minutes, price; }

        public int RuneChance() => Math.Max(5, Math.Min(MaxRollPercent, (int)(40 + stats.Skill("smithing") * 0.6f + (stats.Attr("wola") - 5) * 3 + stats.Mod("rune_luck") * 100)));

        public RunePlan PlanRune(ItemStack target, string runeId, bool npc)
        {
            var p = new RunePlan();
            var d = db.Item(target?.id); var rd = db.Item(runeId);
            if (d == null || rd?.rune == null) { p.why = "Wybierz przedmiot i runę."; return p; }
            if (npc && rd.rune.heresyOnHit > 0) { p.why = "Kowal nie wyryje zakazanego znaku. Możesz wyryć go samodzielnie."; return p; }
            if (!Gear.RuneFits(d, rd.rune)) { p.why = rd.name + " pasuje tylko do " + (rd.rune.target == "weapon" ? "broni." : "pancerza i tarcz."); return p; }
            int slots = Gear.RuneSlots(db, target), used = target.runes?.Count ?? 0;
            if (used >= slots) { p.why = "Brak wolnego gniazda (" + used + "/" + slots + ")." + (target.up < Gear.MaxUpgrade ? " Ulepszenie do +3 daje drugie gniazdo." : ""); return p; }
            if (target.runes != null && target.runes.Contains(runeId)) { p.why = "Ta runa jest już wyryta na tym przedmiocie."; return p; }
            if (CountItem(runeId) < 1) { p.why = "Nie masz runy: " + rd.name + "."; return p; }
            if (npc)
            {
                p.chance = 100; p.minutes = 60;
                p.price = (int)Math.Round((40 + rd.value * 0.25f) * stats.PriceFactor());
                if (state.pc.gold < p.price) { p.why = "Kowal chce " + p.price + " " + db.config.currencyShort + " – nie stać cię."; return p; }
                p.can = true; return p;
            }
            p.chance = RuneChance(); p.minutes = WorkMinutes(60);
            if (!NearStation("forge")) { p.why = "Potrzebne kowadło w kuźni."; return p; }
            if (stats.Skill("smithing") < 20) { p.why = "Rycie run wymaga Kowalstwa 20 (masz " + (int)stats.Skill("smithing") + ")."; return p; }
            p.can = true; return p;
        }

        public bool InscribeRune(ItemStack target, string runeId, bool npc)
        {
            var p = PlanRune(target, runeId, npc);
            if (!p.can) { Msg(p.why, MsgType.Bad); return false; }
            var rd = db.Item(runeId);
            if (npc) state.pc.gold -= p.price;
            float done = WorkFor(p.minutes);
            if (!npc && done < 0.999f) { Msg("Praca przerwana – runa nietknięta.", MsgType.Info); return false; }
            RemoveItem(runeId, 1);
            float cond = Gear.Cond(db, target);
            if (npc || rng.Next(100) < p.chance)
            {
                if (target.runes == null) target.runes = new List<string>();
                target.runes.Add(runeId);
                Gear.SetCond(db, target, cond);
                Msg(rd.name + " wyryta na: " + Gear.DisplayName(db, target) + ". Znak rozjarza się na chwilę i gaśnie.", MsgType.Good);
                if (!npc) { TrainSkill("smithing", 1.2f, GearDifficulty(rd) + 15); GainXp(10, "runa"); }
            }
            else
            {
                Msg("Rylec ześlizguje się – " + rd.name + " pęka i traci moc.", MsgType.Bad);
                TrainSkill("smithing", 0.5f, GearDifficulty(rd) + 15);
            }
            stats.Recalc();
            return true;
        }

        /// <summary>Efekty run na broni po trafieniu (dodatkowe obrażenia, statusy, kradzież życia).</summary>
        void ApplyWeaponRunes(Actor def, int dealt)
        {
            if (stats.weaponRunes.Count == 0) return;
            // kopia listy: zabójstwo runą (PD, awans) przelicza statystyki i podmienia listę run w trakcie pętli
            foreach (var r in stats.weaponRunes.ToArray())
            {
                float boost = 1 + stats.RuneBoostFor(r);   // Nasycenie magią
                if (r.dmg != null && !def.dead)
                {
                    int extra = ApplyDamage(def, rng.Range(Stats.RuneDamageBoosted(r.dmg.min, boost - 1f), Stats.RuneDamageBoosted(r.dmg.max, boost - 1f)), r.dmg.type, player);   // zakres po wzmocnieniu jest całkowity: Żar 2–5 → 3–6
                    if (extra > 0 && r.heresyOnHit > 0 && state.pc.heresy < 100f)
                    {
                        float before = state.pc.heresy;
                        state.pc.heresy = Math.Min(100f, before + r.heresyOnHit);
                        if (before < InquisitionHeresy && state.pc.heresy >= InquisitionHeresy)
                            Msg("Ślad magii śmierci przyciąga uwagę inkwizytorów. Możesz ich teraz spotkać na szlaku.", MsgType.Bad);
                    }
                }
                if (!def.dead) foreach (var e in r.onHit) TryApply(def, boost > 1f ? new EffectRef { status = e.status, duration = e.duration, power = e.power, chance = Math.Min(MaxRollChance, e.chance * boost) } : e, player);
                if (r.lifesteal > 0 && dealt > 0)
                {
                    int h = Math.Max(1, (int)Math.Round(dealt * r.lifesteal * boost));
                    state.pc.hp = Math.Min(stats.MaxHp, state.pc.hp + h);
                    Fx("heal", player.Pos, player.Pos, "+" + h, "#7fe07f");
                }
            }
        }

        // ================================================================= światło: pochodnie, świece, latarnie
        public bool NeedsLight => level != null && (level.dark || Calendar.Daylight(state.time) < 0.35f);

        /// <summary>Co turę: źródło światła w drugiej ręce pali się, gdy jest ciemno.</summary>
        void TickLight()
        {
            var c = state.pc;
            if (!NeedsLight || !c.equip.TryGetValue("offhand", out var s) || s == null) return;
            var d = db.Item(s.id);
            if (d == null || d.burn <= 0 || d.light <= 0) return;
            int f = Gear.Fuel(db, s);
            if (f <= 0) return;
            f--;
            s.fuel = f;
            if (f == d.burn / 10) Msg(d.name + " dogasa – zostało ok. " + Math.Max(1, f * db.config.secondsPerTurn / 60) + " min światła.", MsgType.Info);
            if (f > 0) return;
            if (!string.IsNullOrEmpty(d.fuelItem))
            {
                if (RemoveItem(d.fuelItem, 1)) { s.fuel = -1; Msg("Latarnia przygasa – dolewasz oleju (" + db.ItemName(d.fuelItem) + ").", MsgType.Info); }
                else Msg(d.name + " gaśnie – skończył się olej. Napełnisz ją olejem do latarni.", MsgType.Bad);
            }
            else
            {
                c.equip.Remove("offhand");
                int idx = c.inventory.FindIndex(x => x.id == s.id);
                if (idx >= 0)
                {
                    var src = c.inventory[idx];
                    ItemStack one;
                    if (src.count > 1) one = src.TakeOne(); else { one = src; c.inventory.RemoveAt(idx); }
                    c.equip["offhand"] = one;
                    Msg(d.name + " się wypaliła – zapalasz kolejną (zostało " + CountItem(s.id) + ").", MsgType.Info);
                }
                else Msg(d.name + " się wypaliła. Robi się ciemno…", MsgType.Bad);
            }
            stats.Recalc();
        }

        /// <summary>Napełnia latarnię (z ekwipunku lub plecaka) olejem.</summary>
        public bool Refuel(string fuelItemId)
        {
            var c = state.pc;
            ItemStack lamp = null;
            if (c.equip.TryGetValue("offhand", out var eq) && eq != null && db.Item(eq.id)?.fuelItem == fuelItemId) lamp = eq;
            if (lamp == null) foreach (var s in c.inventory) if (db.Item(s.id)?.fuelItem == fuelItemId && Gear.Fuel(db, s) < Gear.MaxFuel(db, s)) { lamp = s; break; }
            if (lamp == null) { Msg("Nie masz czego napełnić – potrzebna latarnia.", MsgType.Info); return false; }
            if (Gear.Fuel(db, lamp) >= Gear.MaxFuel(db, lamp)) { Msg("Latarnia jest pełna.", MsgType.Info); return false; }
            if (!RemoveItem(fuelItemId, 1)) return false;
            lamp.fuel = -1;
            Msg("Napełniasz latarnię olejem – wystarczy na ok. " + Gear.MaxFuel(db, lamp) * db.config.secondsPerTurn / 3600 + " godzin.", MsgType.Good);
            stats.Recalc();
            return true;
        }
    
        // ================================================================= dwa zestawy broni (jak w Titan Quest)
        public static readonly string[] WeaponSetSlots = { "weapon", "offhand" };

        /// <summary>Opis zestawu: „Kusza” albo „Żelazny miecz + Drewniana tarcza”, pusty – „pięści”.</summary>
        public string WeaponSetDesc(Dictionary<string, ItemStack> set)
        {
            var parts = new List<string>();
            foreach (var sl in WeaponSetSlots) if (set != null && set.TryGetValue(sl, out var st) && st != null) parts.Add(db.ItemName(st.id));
            return parts.Count == 0 ? "gołe pięści" : string.Join(" + ", parts);
        }
        public string ActiveSetDesc() => WeaponSetDesc(state.pc.equip);
        public string OtherSetDesc() => WeaponSetDesc(state.pc.altEquip);

        /// <summary>Zamiana zestawów broni (klawisz T): broń i druga ręka z rąk trafiają na plecy, a drugi zestaw – do rąk.
        /// W walce kosztuje pół tury.</summary>
        public void SwapWeaponSets()
        {
            if (state.mode == "local" && !PlayerCanAct) return;
            var c = state.pc;
            foreach (var sl in WeaponSetSlots)
            {
                c.equip.TryGetValue(sl, out var cur);
                c.altEquip.TryGetValue(sl, out var alt);
                if (cur != null) c.altEquip[sl] = cur; else c.altEquip.Remove(sl);
                if (alt != null) c.equip[sl] = alt; else c.equip.Remove(sl);
            }
            c.weaponSet = 1 - c.weaponSet;
            stats.Recalc();
            Msg("Zestaw " + (c.weaponSet == 0 ? "I" : "II") + " w rękach: " + ActiveSetDesc() + ".", MsgType.Info);
            if (state.mode == "local" && level != null) EndPlayerAction(50);
        }

        /// <summary>Nowa postać z bronią dystansową w rękach dostaje broń do walki wręcz z plecaka do drugiego zestawu.</summary>
        void SetupStartingWeaponSets()
        {
            var c = state.pc;
            var w = stats.Weapon;
            if (w?.weapon == null || w.weapon.range <= 1 || (c.altEquip.TryGetValue("weapon", out var a) && a != null)) return;
            int k = c.inventory.FindIndex(s => { var d = db.Item(s.id); return d?.weapon != null && d.slot == "weapon" && d.weapon.range <= 1; });
            if (k < 0) return;
            var st = c.inventory[k];
            ItemStack one;
            if (st.count > 1) one = st.TakeOne(); else { one = st; c.inventory.RemoveAt(k); }
            c.altEquip["weapon"] = one;
        }
    }
}
