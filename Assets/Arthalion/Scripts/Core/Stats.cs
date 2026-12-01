// Arthalion RPG - obliczanie statystyk pochodnych postaci gracza.
// Modyfikatory pochodzą z: rasy (cechy), ekwipunku, statusów, blizn żywiołów, poziomu Piętna, głodu/zmęczenia, talentów pasywnych.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class Stats
    {
        readonly GameDB db;
        readonly GameState gs;
        CharacterData c => gs.pc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        readonly Dictionary<string, float> permanentSkillMods = new Dictionary<string, float>();
        public List<string> activeConditions = new List<string>();   // cechy wynikające ze stanu (głód, piętno)
        readonly Dictionary<string, float> itemArmorVs = new Dictionary<string, float>();   // pancerz z ekwipunku już przeliczony na typ obrażeń
        float itemArmor;                                                                       // suma „gołego” pancerza z ekwipunku
        public readonly List<RuneDef> weaponRunes = new List<RuneDef>();                      // runy na trzymanej broni (efekty przy trafieniu)
        public float runePen;                                                                  // przebicie pancerza z run
        public float runeBoost;                                                                // talent Nasycenie magią: o tyle rosną efekty run (0,25 = +25%)
        public string companionSpecies;    // towarzysz blisko i zdrowy (ustawia Game co turę) – premie wg gatunku i więzi
        public int companionTier;
        public int companionLight;         // światło błyskolota (po zmroku i w podziemiach)
        public static readonly string[] PhysicalTypes = { "cut", "pierce", "blunt" };
        /// <summary>Typy obrażeń z dostępną dla gracza odpornością procentową, wyświetlane w panelu postaci.</summary>
        public static readonly string[] ResistTypes = { "fire", "ice", "water", "earth", "air", "poison", "acid", "death" };

        public const int LowNeed = 25;
        public static string HungerCondition(float food) => food <= 0 ? "starving" : food < LowNeed ? "hungry" : null;
        public static string FatigueCondition(float fatigue) => fatigue >= 100 ? "exhausted" : fatigue > 100 - LowNeed ? "tired" : null;

        public Stats(GameDB db, GameState gs) { this.db = db; this.gs = gs; Recalc(); }

        public void Recalc() => Recalc(c.food, c.fatigue);

        internal void Recalc(float food, float fatigue)
        {
            mods.Clear();
            permanentSkillMods.Clear();
            activeConditions.Clear();
            itemArmorVs.Clear(); itemArmor = 0;
            var race = Race;
            if (race != null) foreach (var t in race.traits) AddTrait(t);
            foreach (var s in c.scars) AddTrait(s);
            if (c.bonds != null) foreach (var b in c.bonds) AddTrait("bond_" + b);
            weaponRunes.Clear(); runePen = 0; runeBoost = 0;
            foreach (var a in c.abilities)   // przed pętlą po ekwipunku – talenty liczą się dopiero niżej
            {
                var ad0 = db.Ability(a);
                if (ad0 != null && ad0.kind == "passive") runeBoost += U.GetOr(ad0.passive, "rune_boost");
            }
            foreach (var kv in c.equip)
            {
                var st = kv.Value;
                var it = db.Item(st?.id);
                if (it == null) continue;
                foreach (var m in it.mods) U.Add(mods, m.Key, m.Value);
                int q = st.q;               // jakość (★) – wyroby dobrych kowali
                int up = st.up;             // ulepszenie kowalskie +1..+3
                float cond = Gear.Cond(db, st);
                if (it.weapon != null && kv.Key == "weapon")
                {
                    U.Add(mods, "dmg", 0.06f * q + 0.07f * up + Gear.WeaponPenalty(cond));
                    U.Add(mods, "acc", 2f * q + up - (cond <= 0 ? 10 : 0));
                }
                if (it.armor != null)
                {
                    float eff = Gear.ArmorEff(cond);
                    float arm = (it.armor.armor + (it.armor.armor > 0 ? q + up : 0)) * eff;
                    U.Add(mods, "armor", arm);
                    itemArmor += arm;
                    foreach (var t in PhysicalTypes) U.Add(itemArmorVs, t, arm * ArmorFactor(it.armor, t));
                    U.Add(mods, "block", (it.armor.block + (it.armor.block > 0 ? 3 * up : 0)) * eff);
                    U.Add(mods, "evasion", -it.armor.evasionPenalty);
                    foreach (var r in it.armor.resist) U.Add(mods, "resist_" + r.Key, r.Value * (cond <= 0 ? 0.5f : 1f));
                }
                foreach (var rn in Gear.Runes(db, st))
                {
                    float rb = RuneBoostFor(rn);
                    foreach (var m in rn.mods) U.Add(mods, m.Key, RuneModBoosted(m.Key, m.Value, rb));
                    if (kv.Key == "weapon") { weaponRunes.Add(rn); runePen += rn.pen * (1 + rb); }
                }
                if (it.light > 0 && Gear.Lit(db, st)) mods["light"] = Math.Max(U.GetOr(mods, "light"), it.light);
            }
            foreach (var s in c.statuses)
            {
                var sd = db.Status(s.id);
                if (sd == null) continue;
                foreach (var m in sd.mods) U.Add(mods, m.Key, sd.ScaledMod(m.Key, m.Value, s.power, s.strength));
            }
            foreach (var a in c.abilities)
            {
                var ad = db.Ability(a);
                if (ad != null && ad.kind == "passive") foreach (var m in ad.passive) AddMod(m.Key, m.Value, true);
            }
            if (companionSpecies != null) foreach (var m in Companions.AuraMods(companionSpecies, companionTier)) AddMod(m.Key, m.Value, false);
            // Piętno żywiołów
            foreach (var el in GameDB.Elements)
            {
                float v = U.GetOr(c.strain, el);
                if (v >= 70) Cond("strain_" + el + "_2");
                else if (v >= 40) Cond("strain_" + el + "_1");
            }
            if (StrainChaos) Cond("strain_chaos");
            // głód i zmęczenie
            string hunger = HungerCondition(food), tiredness = FatigueCondition(fatigue);
            if (hunger != null) Cond(hunger);
            if (tiredness != null) Cond(tiredness);
            // przeciążenie
            if (CarryWeight() > CarryCapacity()) Cond("overloaded");
            if (c.kainerMarks > 0) for (int i = 0; i < c.kainerMarks; i++) AddTrait("kainer_mark");
            if (c.kainerGifts != null) { if (c.kainerGifts.Contains("breath")) AddTrait("kainer_breath"); if (c.kainerGifts.Contains("shadow")) AddTrait("kainer_shadow"); }
        }

        /// <summary>O ile talent Nasycenie magią wzmacnia każdą runę: wszystkie o tyle samo (domyślnie +25%) – premie do statystyk, obrażenia,
        /// szanse na stany, przebicie pancerza, kradzież życia i zmniejszenie zużycia. Herezja za trafienie runą Kresu nie rośnie (to koszt, nie moc).
        /// Nie zmienia się tylko maksymalna wytrzymałość z Runy Trwałości: zależałaby od tego, kto przedmiot nosi, a liczy się też poza ekwipunkiem.</summary>
        public float RuneBoostFor(RuneDef r) => r == null ? 0f : Math.Max(0f, runeBoost);

        /// <summary>Premia z runy po wzmocnieniu. Stałe małe wartości (pancerz +1) zaokrąglane w górę do połówki punktu, żeby +25% było
        /// zauważalne (+1 → +1,5), a nie ginęło w zaokrągleniach; reszta rośnie proporcjonalnie (ogień/lód 12% → 15%, zdrowie +8 → +10).</summary>
        public static float RuneModBoosted(string key, float v, float boost)
        {
            if (boost <= 0) return v;
            float r = v * (1 + boost);
            return key == "armor" && v > 0 ? (float)Math.Ceiling(r * 2f - 1e-4f) / 2f : r;
        }

        /// <summary>Granica zakresu obrażeń runy po wzmocnieniu, zaokrąglona do całości (połówki w górę): Żar 2–5 → 3–6, Szron 1–3 → 1–4, Kres 9–15 → 11–19.
        /// Obrażenia są całkowite, więc nic nie ginie przy zaokrąglaniu pojedynczych trafień.</summary>
        public static int RuneDamageBoosted(int v, float boost) => boost <= 0 ? v : (int)Math.Round(v * (1 + boost), MidpointRounding.AwayFromZero);

        /// <summary>Zużycie przedmiotu z Runą Trwałości po wzmocnieniu: redukcja rośnie o ten sam ułamek (−60% → −75%), zużycie nie spada poniżej 10%.</summary>
        public static float RuneWearBoosted(float wear, float boost)
            => wear >= 1f || boost <= 0 ? wear : Math.Max(0.1f, 1f - (1f - wear) * (1 + boost));

        void Cond(string traitId) { activeConditions.Add(traitId); AddTrait(traitId, false); }

        void AddTrait(string id, bool permanent = true)
        {
            if (!db.traits.TryGetValue(id, out var t)) return;
            foreach (var m in t.mods)
            {
                if (m.Key == "energy_regen_pct") mods[m.Key] = (1 + Mod(m.Key)) * (1 + m.Value) - 1;
                else AddMod(m.Key, m.Value, permanent);
            }
        }

        void AddMod(string key, float value, bool permanent)
        {
            U.Add(mods, key, value);
            if (permanent && key.StartsWith("skill_", StringComparison.Ordinal)) U.Add(permanentSkillMods, key, value);
        }

        public RaceDef Race => db.races.TryGetValue(c.race, out var r) ? r : null;
        public ProfessionDef Prof => db.professions.TryGetValue(c.profession, out var p) ? p : null;
        public float Mod(string k) => U.GetOr(mods, k);

        public int Attr(string a) => U.GetOr(c.attrs, a) + (int)Math.Round(Mod(a));
        public float Skill(string s) => U.GetOr(c.skills, s) + Mod("skill_" + s);
        // Wartość zapisana w c.skills zawiera już poziom początkowy profesji.
        public float PermanentSkill(string s) => U.GetOr(c.skills, s) + U.GetOr(permanentSkillMods, "skill_" + s);

        public int MaxHp => Math.Max(5, (int)((20 + Attr("kondycja") * 5 + (c.level - 1) * 5 + (Race?.hpBonus ?? 0) + Mod("hp")) * (1 + Mod("hp_pct"))));
        public int MaxEnergy => Math.Max(5, (int)((15 + Attr("wola") * 3 + Attr("kondycja") + (c.level - 1) * 2 + Mod("energy")) * (1 + Mod("energy_pct"))));
        public int Armor => Math.Max(0, (int)Mod("armor"));

        /// <summary>Domyślna skuteczność pancerza wobec typu obrażeń (gdy przedmiot nie mówi inaczej). Pancerze istot liczą się tak samo.</summary>
        public static float DefaultArmorFactor(string type) => type == "pierce" ? 0.8f : type == "blunt" ? 0.7f : type == "cut" ? 1f : 0f;
        public static float ArmorFactor(ArmorStats a, string type) => a != null && a.vs != null && a.vs.TryGetValue(type, out var f) ? f : DefaultArmorFactor(type);
        /// <summary>Ile obrażeń odejmuje 1 punkt pancerza od każdego trafienia (×skuteczność wobec typu).</summary>
        public const float ArmorPerPoint = 1f;
        /// <summary>Pancerz zatrzymuje najwyżej 3/4 fizycznego ciosu – co najmniej ćwierć obrażeń zawsze przechodzi.</summary>
        public const float ArmorMaxAbsorb = 0.75f;
        /// <summary>Obrażenia łuku i broni rzucanej za punkt Siły powyżej 5 (naciąg cięciwy, siła rzutu).</summary>
        public const float RangedStrengthPerPoint = 0.05f;
        /// <summary>Kusza, arkebuz i pistolet (klasa „crossbow”) strzelają mechanizmem – obrażenia bierze sama broń, bez premii z atrybutu.</summary>
        public static bool MechanicalRanged(string cls) => cls == "crossbow";

        /// <summary>Pancerz przeciw danemu typowi obrażeń: ekwipunek wg skuteczności materiału + pozostałe źródła (talenty, zaklęcia) wg wartości domyślnej.</summary>
        public float ArmorVs(string type)
        {
            if (Array.IndexOf(PhysicalTypes, type) < 0) return 0;
            float other = Mod("armor") - itemArmor;
            return Math.Max(0, U.GetOr(itemArmorVs, type) + other * DefaultArmorFactor(type));
        }
        /// <summary>Redukcja obrażeń na jedno trafienie danym typem (przed przebiciem pancerza).</summary>
        public float ArmorReduction(string type) => ArmorVs(type) * ArmorPerPoint;
        public int Block => U.Clamp((int)Mod("block"), 0, 75);

        public ItemDef Weapon => db.Item(c.equip.TryGetValue("weapon", out var w) ? w?.id : null);
        public WeaponStats WeaponStats => Weapon?.weapon ?? Unarmed;
        static readonly WeaponStats Unarmed = new WeaponStats { min = 1, max = 3, type = "blunt", cls = "fist", range = 1 };
        public bool RangedWeapon => WeaponStats.range > 1;

        public int Accuracy(bool ranged)
        {
            float a = 68 + (Attr("zrecznosc") - 5) * 3 + Skill(ranged ? "ranged" : "melee") * 0.25f + WeaponStats.acc + Mod("acc");
            if (ranged) a += Mod("acc_ranged");
            return (int)a;
        }
        public int Evasion => Math.Max(0, (int)(5 + (Attr("zrecznosc") - 5) * 2 + Mod("evasion") + Skill("stealth") * 0.05f));
        public int Crit => U.Clamp((int)(3 + (Attr("percepcja") - 5) * 1.5f + WeaponStats.crit + Mod("crit")), 0, 60);
        public float MeleeMult => MeleeMultFor(Weapon?.weapon != null && !RangedWeapon);
        public float MeleeMultFor(bool armed) => Math.Max(0.3f, 1 + (Attr("sila") - 5) * 0.06f + Skill("melee") * 0.003f + Mod("dmg") + (armed ? Mod("dmg_melee") : 0f));
        /// <summary>Mnożnik obrażeń dystansowych bronią w ręku: łuk – Siła (napędza go ręka), kusza/arkebuz/pistolet – bez atrybutu.</summary>
        public float RangedMult => RangedMultFor(WeaponStats.cls);
        /// <summary>To samo dla broni danej klasy (porównania w dymkach przedmiotów).</summary>
        public float RangedMultFor(string cls) => Math.Max(0.3f, 1 + (MechanicalRanged(cls) ? 0f : (Attr("sila") - 5) * RangedStrengthPerPoint) + Skill("ranged") * 0.003f + Mod("dmg") + Mod("dmg_ranged"));
        public const float MagicPowerPerPoint = 0.003f;
        float SpellPowerBeforeElement => 1 + (Attr("wola") - 5) * 0.07f + Skill("magic") * MagicPowerPerPoint + Mod("spell");
        /// <summary>Moc zaklęć bez premii żywiołu i pory roku (do wyświetlania).</summary>
        public float SpellPowerBase => Math.Max(0.2f, SpellPowerBeforeElement);
        /// <summary>Wpływ wiary na modlitwy: (wiara − 50) / 200 – od −25% przy wierze 0 do +25% przy 100; kapłan zaczyna z 50 (bez zmian).</summary>
        public float FaithPowerBonus => (c.faith - 50f) / 200f;
        /// <summary>Moc modlitw kapłana (Modlitwa o zdrowie, Egzorcyzm…): przede wszystkim wiara (±25%), w małym stopniu Siła Woli
        /// (2% za punkt powyżej 5) i premie „do modlitw” (Gorliwość). Magia, kostury i pora roku nie mają wpływu – to łaska boga, nie czar.</summary>
        public const float PrayerWillPerPoint = 0.02f;
        public float PrayerPower => Math.Max(0.3f, 1 + FaithPowerBonus + (Attr("wola") - 5) * PrayerWillPerPoint + Mod("prayer"));
        public float SpellPower(string element)
        {
            float p = SpellPowerBeforeElement + Mod("spell_" + element);
            if (Calendar.SeasonGodId(gs.time) == GodOfElement(element)) p += 0.25f;
            if (element == "air" && Calendar.FullMoon(gs.time)) p += 0.15f;   // Księżyc to Wymiar Powietrza
            return Math.Max(0.2f, p);
        }
        public static string GodOfElement(string el)
        {
            switch (el) { case "fire": return "tigarus"; case "ice": return "orillan"; case "water": return "vinri"; case "earth": return "pansus"; case "air": return "buaan"; case "death": return "kainer"; }
            return "";
        }
        public static string ElementOfGod(string god)
        {
            switch (god) { case "tigarus": return "fire"; case "orillan": return "ice"; case "vinri": return "water"; case "pansus": return "earth"; case "buaan": return "air"; case "kainer": return "death"; }
            return "";
        }
        /// <summary>Mnożnik Piętna: atrybuty, talenty, przedmioty i pora roku zmniejszają je razem najwyżej o połowę;
        /// potem profesja (kapłan ×1, guślarz ×1,25, inni ze Znamieniem ×1,5) i Rozchwianie guślarza (×1,25).</summary>
        public float StrainMult(string element)
        {
            float m = 1 - (Attr("kondycja") - 5) * 0.03f - (Attr("wola") - 5) * 0.03f - Mod("strain_resist");
            if (Calendar.SeasonGodId(gs.time) == GodOfElement(element)) m *= 0.75f;
            m = Math.Max(StrainMultMin, m);
            m *= ProfessionStrainMult;
            if (StrainChaos) m *= StrainChaosMult;
            m *= Math.Max(0f, 1f - Mod("strain_bond_" + element));   // więź z żywiołem po esencji – ponad zwykłą granicę
            return m;
        }
        public const float StrainMultMin = 0.5f, StrainChaosSum = 120f, StrainChaosMult = 1.25f;

        /// <summary>Kapłan od młodości uczy się prowadzić moc żywiołu; guślarz ma dziki dar; inni ze Znamieniem są w magii nowicjuszami.</summary>
        public float ProfessionStrainMult
        {
            get
            {
                var pf = db.professions.TryGetValue(c.profession ?? "", out var p) ? p : null;
                if (pf != null && pf.wildMage) return 1.25f;
                if (pf != null && pf.needsGod) return 1f;
                return 1.5f;
            }
        }
        public bool WildMage => db.professions.TryGetValue(c.profession ?? "", out var p) && p.wildMage;
        public float StrainSum { get { float s = 0; foreach (var el in GameDB.Elements) s += Math.Max(0, U.GetOr(c.strain, el)); return s; } }
        /// <summary>Rozchwianie żywiołów (tylko guślarz): suma Piętna wszystkich żywiołów od 120 – zaklęcia kosztują i naznaczają o 25% więcej.</summary>
        public bool StrainChaos => WildMage && StrainSum >= StrainChaosSum;
        public float Resist(string type) => U.Clamp(Mod("resist_" + type), -1f, 0.8f);
        public int Speed => Math.Max(30, (int)((100 + Mod("speed")) * (1 + Mod("speed_pct"))));

        public int Sight(float daylight, bool dark)
        {
            int full = (int)(8 + (Attr("percepcja") - 5) / 2f + Mod("sight"));
            float amb = dark ? 0 : daylight;
            int nightSight = (int)(2 + Mod("darkvision"));
            int light = Math.Max((int)Mod("light"), companionLight);
            int s = (int)Math.Round(nightSight + (full - nightSight) * amb);
            s = Math.Max(s, light);
            return U.Clamp(s, 1, 14);
        }

        public float CarryCapacity() => 30 + Attr("sila") * 4 + Mod("carry");
        public float CarryWeight()
        {
            float w = 0;
            foreach (var s in c.inventory) { var d = db.Item(s.id); if (d != null) w += d.weight * s.count; }
            foreach (var kv in c.equip) { var d = db.Item(kv.Value?.id); if (d != null) w += d.weight * 0.5f; }
            if (c.altEquip != null) foreach (var kv in c.altEquip) { var d = db.Item(kv.Value?.id); if (d != null) w += d.weight * 0.5f; }   // drugi zestaw broni na plecach
            return w;
        }

        /// <summary>Mnożnik cen kupna (sprzedaż = odwrotność).</summary>
        public float PriceFactor()
        {
            float f = (Race?.priceMod ?? 1f) * (1.15f - (Attr("oglada") - 5) * 0.03f - Skill("trade") * 0.003f - Mod("trade"));
            return Math.Max(0.6f, f);
        }

        public float HpRegenPer100Turns => Math.Max(0, (int)((2 + Attr("kondycja") * 0.6f) * (1 + Mod("regen")))) * (1 + Mod("regen_pct"));
        public float EnergyRegenPer100Turns => Math.Max(1, (int)((8 + Attr("wola") * 1.5f) * (1 + Mod("energy_regen")))) * (1 + Mod("energy_regen_pct"));
    }
}
