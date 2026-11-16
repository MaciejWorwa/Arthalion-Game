// Arthalion RPG - wygląd postaci składany z warstw: ciało (spód + wierzch: nakrycie głowy, broń) oraz nakładki
// (fryzura, zarost, znak na twarzy; ubiór gracza – wariant ciała). Grafiki warstw generuje Tools/artgen/actors.py; tutaj – katalog opcji,
// wygląd mieszkańców (zależny od płci i losowany z imienia) i samo składanie (czysty C#, testowane w CoreTest).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Opis wyglądu do złożenia sprite'a.</summary>
    public class Look
    {
        public string race = "human", gender = "m";
        public string body;                 // np. "pc_human_mercenary_m", "pc_elf_hunter_f_dark", "npc_elf_guard_f" (plik body_<body>)
        public string bodyBase;             // ciało bez wariantu ubioru – gdy grafiki wariantu brak
        public int skin, hair;              // indeksy kolorów rasy
        public string hairStyle, beard = "none", eyes = "brown", mark = "none";
        public bool hideHair;               // kaptur/hełm zakrywa włosy (kultyści)
        public string Key => body + "|" + skin + "|" + hair + "|" + hairStyle + "|" + beard + "|" + eyes + "|" + mark + "|" + (hideHair ? 1 : 0);
    }

    public static class Looks
    {
        public static readonly string[] HairStyles = { "short", "bald", "long", "braids", "ponytail", "bun", "bob", "mohawk", "wild" };
        public static readonly string[] HairNames = { "Krótkie", "Łysina", "Długie", "Warkocze", "Kucyk", "Kok", "Do ramion", "Irokez", "Rozczochrane" };
        public static readonly string[] Beards = { "none", "stubble", "mustache", "short", "full", "long", "braided" };
        public static readonly string[] BeardNames = { "Gładko ogolony", "Zarost", "Wąsy", "Krótka broda", "Pełna broda", "Długa broda", "Zaplatana broda" };
        public static readonly string[] Eyes = { "brown", "blue", "green", "grey", "amber", "violet" };
        public static readonly string[] EyeNames = { "Piwne", "Niebieskie", "Zielone", "Szare", "Bursztynowe", "Fiołkowe" };
        public static readonly string[] EyeColors = { "#281e1e", "#3a64b4", "#2e8040", "#7a828c", "#b47a1e", "#7a3aa0" };
        public static readonly string[] Marks = { "none", "scar", "warpaint", "tattoo", "freckles" };
        public static readonly string[] MarkNames = { "Brak", "Blizna", "Malunek wojenny", "Tatuaż", "Piegi" };
        /// <summary>Ubiór postaci gracza (kreator): barwy i dodatki stroju profesji, krój i broń zostają. Tools/artgen/actors.py: OUTFITS.</summary>
        public static readonly string[] Outfits = { "prof", "travel", "dark", "festive", "fur" };
        public static readonly string[] OutfitNames = { "Strój profesji", "Podróżny", "Ciemny", "Odświętny", "Futra" };
        public static readonly string[] OutfitTips = {
            "Strój typowy dla twojej profesji.",
            "Barwy ziemi i wełniany płaszcz – strój na długie trakty.",
            "Czerń i grafit, ciemny płaszcz – nie rzuca się w oczy.",
            "Głęboka barwa i złote obszycia – strój na dwór i święta.",
            "Ciepłe skóry i futrzany płaszcz – strój z północy." };

        /// <summary>Role mieszkańców, dla których są osobne ciała (pozostałe – jak wieśniak).</summary>
        public static readonly HashSet<string> NpcBodies = new HashSet<string> { "villager", "refugee", "guard", "captain", "innkeeper", "smith", "merchant", "alchemist", "herbalist", "priest", "stablemaster", "trainer", "noble", "king", "hunter", "druid", "bandit", "cultist" };
        /// <summary>Role z nakryciem głowy, które zasłania włosy i brodę.</summary>
        public static readonly HashSet<string> HairHiddenRoles = new HashSet<string> { "cultist" };
        public const int EyeBase = 0x281e1e;     // kolor oczu narysowany w grafice (piwne)

        public static string DefaultHair(string race, string gender) => gender == "f" ? (race == "dwarf" ? "braids" : "long") : "short";
        public static string DefaultBeard(string race, string gender)
        {
            if (gender == "f") return "none";
            switch (race) { case "dwarf": return "full"; case "drimhar": return "braided"; case "gnome": return "short"; default: return "none"; }
        }
        public static string Valid(string v, string[] list, string def) => !string.IsNullOrEmpty(v) && Array.IndexOf(list, v) >= 0 ? v : def;
        public static string Name(string v, string[] ids, string[] names) { int i = Array.IndexOf(ids, v); return i >= 0 ? names[i] : v; }

        public static Look ForCharacter(string race, string profession, string gender, int skin, int hair, string hairStyle, string beard, string eyes, string mark, string outfit = null)
        {
            string body = "pc_" + race + "_" + profession + "_" + gender;
            string of = Valid(outfit, Outfits, "prof");
            return new Look
            {
                race = race, gender = gender, body = of == "prof" ? body : body + "_" + of, bodyBase = body, skin = skin, hair = hair,
                hairStyle = Valid(hairStyle, HairStyles, DefaultHair(race, gender)),
                beard = gender == "f" ? "none" : Valid(beard, Beards, DefaultBeard(race, gender)),
                eyes = Valid(eyes, Eyes, "brown"), mark = Valid(mark, Marks, "none")
            };
        }
        public static Look ForPlayer(CharacterData c) => ForCharacter(c.race, c.profession, c.gender, c.skin, c.hair, c.hairStyle, c.beard, c.eyes, c.mark, c.outfit);

        // ------------------------------------------------------------------ mieszkańcy
        /// <summary>Szansa, że przypadkowy mieszkaniec w tej roli jest kobietą.</summary>
        public static double FemaleChance(string role)
        {
            switch (role)
            {
                case "herbalist": return 0.75;
                case "villager": case "innkeeper": case "refugee": case "noble": return 0.5;
                case "merchant": case "alchemist": case "priest": case "druid": return 0.4;
                case "stablemaster": case "trainer": case "hunter": case "cultist": return 0.3;
                case "guard": case "captain": case "bandit": return 0.2;
                case "smith": case "miner": return 0.15;
                default: return 0.45;
            }
        }

        /// <summary>Płeć po imieniu (lista imion żeńskich rasy) – dla mieszkańców z dawnych zapisów, które jej nie pamiętały.</summary>
        public static string GenderFromName(RaceDef rd, string name)
        {
            if (rd == null || string.IsNullOrEmpty(name)) return "m";
            string first = name.Split(' ')[0];
            if (rd.femaleNames.Contains(first) || rd.legacyFemaleNames.Contains(first)) return "f";
            if (rd.maleNames.Contains(first)) return "m";
            return first.EndsWith("a") ? "f" : "m";
        }

        static T W<T>(Rng r, T[] items, int[] weights)
        {
            int tot = 0; foreach (var w in weights) tot += w;
            int k = r.Next(Math.Max(1, tot));
            for (int i = 0; i < items.Length; i++) { k -= weights[i]; if (k < 0) return items[i]; }
            return items[0];
        }

        /// <summary>Wygląd mieszkańca – zawsze ten sam dla tej samej osoby (losowany z imienia, rasy i roli).</summary>
        public static Look ForNpc(string npcId, string name, string race, string role, string gender, RaceDef rd)
        {
            race = string.IsNullOrEmpty(race) ? "human" : race;
            string g = gender == "f" ? "f" : "m";
            string bodyRole = NpcBodies.Contains(role ?? "") ? role : "villager";
            var r = new Rng(Rng.Hash((npcId ?? "") + "|" + name + "|" + race + "|" + role));
            var lk = new Look { race = race, gender = g, body = "npc_" + race + "_" + bodyRole + "_" + g, hideHair = HairHiddenRoles.Contains(bodyRole) };
            lk.skin = rd != null && rd.skinColors.Count > 0 ? r.Next(rd.skinColors.Count) : 0;
            lk.hair = rd != null && rd.hairColors.Count > 0 ? r.Next(rd.hairColors.Count) : 0;
            if (g == "f")
            {
                lk.hairStyle = race == "dwarf" ? W(r, new[] { "braids", "bun", "long", "ponytail" }, new[] { 5, 2, 2, 1 })
                    : role == "guard" || role == "captain" || role == "hunter" || role == "bandit" ? W(r, new[] { "ponytail", "braids", "bun", "bob" }, new[] { 3, 3, 2, 2 })
                    : W(r, new[] { "long", "braids", "ponytail", "bun", "bob" }, new[] { 4, 2, 2, 2, 1 });
                lk.beard = "none";
            }
            else
            {
                lk.hairStyle = race == "elf" ? W(r, new[] { "short", "ponytail", "wild" }, new[] { 6, 3, 1 })
                    : role == "bandit" ? W(r, new[] { "short", "bald", "mohawk", "wild" }, new[] { 4, 2, 2, 2 })
                    : W(r, new[] { "short", "bald", "wild", "ponytail", "mohawk" }, new[] { 12, 3, 2, 2, 1 });
                switch (race)
                {
                    case "dwarf": lk.beard = W(r, new[] { "full", "long", "braided" }, new[] { 2, 1, 1 }); break;
                    case "gnome": lk.beard = W(r, new[] { "short", "mustache", "full" }, new[] { 3, 2, 1 }); break;
                    case "drimhar": lk.beard = W(r, new[] { "braided", "full" }, new[] { 3, 2 }); break;
                    case "elf": lk.beard = "none"; break;
                    default: lk.beard = W(r, new[] { "none", "stubble", "mustache", "short", "full" }, new[] { 9, 4, 2, 3, 2 }); break;
                }
            }
            lk.eyes = race == "elf" ? W(r, new[] { "blue", "green", "grey", "violet", "amber" }, new[] { 3, 3, 2, 1, 1 })
                : race == "drimhar" ? W(r, new[] { "blue", "grey", "violet" }, new[] { 3, 3, 1 })
                : W(r, new[] { "brown", "blue", "green", "grey", "amber" }, new[] { 9, 4, 3, 3, 1 });
            double scar = role == "bandit" ? 0.25 : role == "guard" || role == "captain" ? 0.12 : 0.02;
            if (r.Chance(scar)) lk.mark = "scar";
            else if ((role == "druid" || race == "drimhar") && r.Chance(0.35)) lk.mark = r.Chance(0.5) ? "warpaint" : "tattoo";
            else if (role == "cultist" && r.Chance(0.25)) lk.mark = "tattoo";
            else if ((race == "gnome" || race == "human" || race == "halfelf") && r.Chance(race == "gnome" ? 0.25 : 0.08)) lk.mark = "freckles";
            return lk;
        }

        // ------------------------------------------------------------------ kolory
        public static int Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return 0xffffff;
            if (hex[0] == '#') hex = hex.Substring(1);
            return hex.Length < 6 ? 0xffffff : Convert.ToInt32(hex.Substring(0, 6), 16);
        }
        /// <summary>Cień jak SpriteLib.Shade / unity_shade w artgen: float32 i zaokrąglanie bankierskie.</summary>
        public static int Shade(int rgb, float k = 0.78f)
        {
            int Ch(int v) { float f = v * k; int r = (int)Math.Round((double)f, MidpointRounding.ToEven); return Math.Max(0, Math.Min(255, r)); }
            return (Ch((rgb >> 16) & 255) << 16) | (Ch((rgb >> 8) & 255) << 8) | Ch(rgb & 255);
        }
        /// <summary>Mapa przemalowania koloru bazowego (pierwszego z listy rasy) i jego cienia na wybrany.</summary>
        public static Dictionary<int, int> ColorMap(List<string> colors, int index)
        {
            var map = new Dictionary<int, int>();
            if (colors == null || colors.Count == 0) return map;
            int i = Math.Max(0, Math.Min(colors.Count - 1, index));
            if (i == 0) return map;
            int a = Hex(colors[0]), b = Hex(colors[i]);
            map[a] = b; map[Shade(a)] = Shade(b);
            return map;
        }
        public static Dictionary<int, int> EyeMap(string eyes)
        {
            var map = new Dictionary<int, int>();
            int i = Array.IndexOf(Eyes, eyes);
            if (i > 0) map[EyeBase] = Hex(EyeColors[i]);
            return map;
        }

        /// <summary>Warstwa graficzna: piksele RGBA wierszami od góry.</summary>
        public class Layer { public byte[] px; public int w, h; }

        /// <summary>Cały wygląd: ciało (spód | wierzch) przemalowane na skórę i oczy, znak, fryzura i zarost w kolorze włosów, kontur.
        /// load(nazwa) zwraca warstwę z actors/ albo null. Null, gdy brak ciała.</summary>
        public static Layer Build(Look lk, RaceDef rd, Func<string, Layer> load)
        {
            var strip = load("body_" + lk.body);
            if ((strip == null || strip.px == null) && lk.bodyBase != null && lk.bodyBase != lk.body) strip = load("body_" + lk.bodyBase);
            if (strip == null || strip.px == null) return null;
            int w = strip.w / 2, h = strip.h;
            byte[] Cut(int x0)
            {
                var o = new byte[w * h * 4];
                for (int y = 0; y < h; y++) Array.Copy(strip.px, (y * strip.w + x0) * 4, o, y * w * 4, w * 4);
                return o;
            }
            var under = Cut(0); var over = Cut(w);
            Recolor(under, ColorMap(rd?.skinColors, lk.skin));
            Recolor(under, EyeMap(lk.eyes));
            var hairMap = ColorMap(rd?.hairColors, lk.hair);
            byte[] Ov(string name, Dictionary<int, int> map)
            {
                var l = load(name);
                if (l == null || l.px == null || l.w != w || l.h != h) return null;
                var o = (byte[])l.px.Clone();
                Recolor(o, map);
                return o;
            }
            var ovs = new List<byte[]>();
            if (lk.mark != "none") ovs.Add(Ov("mark_" + lk.race + "_" + lk.mark, null));
            if (!lk.hideHair)
            {
                if (lk.hairStyle != "bald") ovs.Add(Ov("hair_" + lk.race + "_" + lk.hairStyle, hairMap));
                if (lk.beard != "none") ovs.Add(Ov("beard_" + lk.race + "_" + lk.beard, hairMap));
            }
            return new Layer { px = Compose(w, h, under, over, ovs), w = w, h = h };
        }

        // ------------------------------------------------------------------ składanie (RGBA, wiersze od góry)
        public static void Recolor(byte[] px, Dictionary<int, int> map)
        {
            if (px == null || map == null || map.Count == 0) return;
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] == 0) continue;
                int k = (px[i] << 16) | (px[i + 1] << 8) | px[i + 2];
                if (map.TryGetValue(k, out var v)) { px[i] = (byte)(v >> 16); px[i + 1] = (byte)(v >> 8); px[i + 2] = (byte)v; }
            }
        }

        static void Put(byte[] dst, byte[] src)
        {
            for (int i = 0; i < dst.Length && i < src.Length; i += 4)
            {
                byte a = src[i + 3];
                if (a == 0) continue;
                if (a < 255 && dst[i + 3] > 0)
                {
                    double al = a / 255.0;
                    for (int c = 0; c < 3; c++) dst[i + c] = (byte)(dst[i + c] * (1 - al) + src[i + c] * al);
                    dst[i + 3] = Math.Max(dst[i + 3], a);
                }
                else { dst[i] = src[i]; dst[i + 1] = src[i + 1]; dst[i + 2] = src[i + 2]; dst[i + 3] = a; }
            }
        }

        /// <summary>Spód → nakładki (znak, fryzura, zarost) → wierzch → ciemny kontur (jak Canvas.outline w artgen, k = 0,28).</summary>
        public static byte[] Compose(int w, int h, byte[] under, byte[] over, IList<byte[]> overlays, double k = 0.28)
        {
            var o = (byte[])under.Clone();
            if (overlays != null) foreach (var ov in overlays) if (ov != null) Put(o, ov);
            if (over != null) Put(o, over);
            var res = (byte[])o.Clone();
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    if (o[i + 3] > 0) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int xx = x + dx[d], yy = y + dy[d];
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        int j = (yy * w + xx) * 4;
                        if (o[j + 3] == 0) continue;
                        res[i] = (byte)(int)(o[j] * k + 8); res[i + 1] = (byte)(int)(o[j + 1] * k + 6); res[i + 2] = (byte)(int)(o[j + 2] * k + 10); res[i + 3] = 255;
                        break;
                    }
                }
            return res;
        }
    }
}
