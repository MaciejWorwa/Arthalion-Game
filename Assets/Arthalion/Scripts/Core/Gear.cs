// Arthalion RPG - stan sprzętu: wytrzymałość, ulepszenia kowalskie, runy i paliwo źródeł światła.
// Funkcje statyczne (bez stanu gry), żeby korzystały z nich i statystyki postaci, i logika gry, i interfejs.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public static class Gear
    {
        public const int MaxUpgrade = 3;

        // ------------------------------------------------------------ runy
        public static IEnumerable<RuneDef> Runes(GameDB db, ItemStack s)
        {
            if (s?.runes == null) yield break;
            foreach (var r in s.runes) { var d = db.Item(r); if (d?.rune != null) yield return d.rune; }
        }

        public static int RuneSlots(GameDB db, ItemStack s)
        {
            var d = db.Item(s?.id);
            if (d == null || d.durability <= 0) return 0;
            return 1 + (s.up >= MaxUpgrade ? 1 : 0);
        }

        public static bool RuneFits(ItemDef item, RuneDef rune)
        {
            if (item == null || rune == null || item.durability <= 0) return false;
            if (rune.target == "weapon") return item.type == "weapon";
            if (rune.target == "armor") return item.type == "armor" || item.type == "shield";
            return true;
        }

        // ------------------------------------------------------------ wytrzymałość
        /// <summary>Maksymalna wytrzymałość egzemplarza: baza przedmiotu × jakość (★ +20%) × ulepszenie (+10%/poziom) × runy.</summary>
        public static int MaxDur(GameDB db, ItemStack s)
        {
            var d = db.Item(s?.id);
            if (d == null || d.durability <= 0) return 0;
            float m = d.durability * (1 + 0.2f * s.q) * (1 + 0.1f * s.up);
            foreach (var r in Runes(db, s)) m *= r.durMult;
            return Math.Max(1, (int)Math.Round(m));
        }

        public static int Dur(GameDB db, ItemStack s)
        {
            int mx = MaxDur(db, s);
            if (mx <= 0) return 0;
            return s.dur < 0 ? mx : Math.Min(s.dur, mx);
        }

        /// <summary>Stan 0–1 (1 = nowy). Przedmioty, które się nie zużywają, zawsze 1.</summary>
        public static float Cond(GameDB db, ItemStack s)
        {
            int mx = MaxDur(db, s);
            return mx <= 0 ? 1f : Dur(db, s) / (float)mx;
        }

        public static void SetCond(GameDB db, ItemStack s, float c)
        {
            int mx = MaxDur(db, s);
            if (mx <= 0) return;
            int v = (int)Math.Round(Math.Max(0, Math.Min(1, c)) * mx);
            s.dur = v >= mx ? -1 : v;
        }

        public static string CondName(float c) => c <= 0 ? "zniszczony" : c <= 0.25f ? "uszkodzony" : c <= 0.5f ? "zużyty" : c < 0.995f ? "dobry" : "nowy";

        /// <summary>Skuteczność pancerza / tarczy w danym stanie (uszkodzony 75%, zniszczony 0%).</summary>
        public static float ArmorEff(float c) => c <= 0 ? 0f : c <= 0.25f ? 0.75f : 1f;
        /// <summary>Kara do obrażeń broni w danym stanie (uszkodzona −15%, zniszczona −50%).</summary>
        public static float WeaponPenalty(float c) => c <= 0 ? -0.5f : c <= 0.25f ? -0.15f : 0f;

        /// <summary>Mnożnik zużycia egzemplarza (runy trwałości).</summary>
        public static float WearMult(GameDB db, ItemStack s, float runeBoost = 0f)
        {
            float m = 1f;
            foreach (var r in Runes(db, s)) m *= Stats.RuneWearBoosted(r.wear, runeBoost);
            return m;
        }

        /// <summary>Czym się naprawia materiał przedmiotu i ile ułamka wytrzymałości przywraca jedna jednostka.</summary>
        public static string RepairMaterial(ItemDef d, out float perUnit)
        {
            perUnit = 0.25f;
            switch (d?.material)
            {
                case "steel": return "steel_ingot";
                case "red_steel": perUnit = 0.5f; return "red_steel_ingot";
                case "wood": return "timber";
                case "leather": return "leather";
                case "cloth": return "cloth";
                case "bone": return "bone_shards";
                case "plate": perUnit = 0.5f; return "tarczogrzbiet_plate";
                case "obsidian": return "obsidian_shard";
                case "stone": return "rune_stone";
                default: return "iron_ingot";
            }
        }

        public static string MaterialName(string m)
        {
            switch (m)
            {
                case "steel": return "stal"; case "red_steel": return "Czerwona Stal"; case "wood": return "drewno"; case "leather": return "skóra";
                case "cloth": return "płótno"; case "bone": return "kość"; case "plate": return "pancerz tarczogrzbieta"; case "obsidian": return "obsydian";
                case "stone": return "kamień";
                default: return "żelazo";
            }
        }

        // ------------------------------------------------------------ światło
        public static int MaxFuel(GameDB db, ItemStack s) => db.Item(s?.id)?.burn ?? 0;
        public static int Fuel(GameDB db, ItemStack s) { int mx = MaxFuel(db, s); return mx <= 0 ? 0 : s.fuel < 0 ? mx : Math.Min(s.fuel, mx); }
        /// <summary>Czy źródło światła świeci (nie wymaga paliwa albo jeszcze je ma).</summary>
        public static bool Lit(GameDB db, ItemStack s) { var d = db.Item(s?.id); return d != null && d.light > 0 && (d.burn <= 0 || Fuel(db, s) > 0); }

        // ------------------------------------------------------------ opis egzemplarza
        public static string DisplayName(GameDB db, ItemStack s)
        {
            var d = db.Item(s?.id);
            string n = d?.name ?? s?.id ?? "?";
            if (s != null && s.up > 0) n += " +" + s.up;
            return n;
        }

        /// <summary>Wartość egzemplarza (stan, ulepszenia, runy) – podstawa cen w handlu.</summary>
        public static int Value(GameDB db, ItemStack s)
        {
            var d = db.Item(s?.id);
            if (d == null) return 0;
            float v = d.value * (1 + 0.5f * s.up);
            if (d.durability > 0) v *= 0.3f + 0.7f * Cond(db, s);
            if (s.runes != null) foreach (var r in s.runes) v += (db.Item(r)?.value ?? 0) * 0.6f;
            if (d.burn > 0 && s.fuel >= 0) v *= 0.3f + 0.7f * Fuel(db, s) / (float)Math.Max(1, d.burn);
            return Math.Max(d.value > 0 ? 1 : 0, (int)Math.Round(v));
        }
    }
}
