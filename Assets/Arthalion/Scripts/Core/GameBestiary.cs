// Arthalion RPG - bestiariusz: lista pokonanych istot (sortowanie, wyszukiwanie), wiedza o nich i miejsca występowania.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        /// <summary>Łupy (co zostawia istota) poznajesz dopiero po kilku pokonanych egzemplarzach.</summary>
        public const int BestiaryLootKills = 3;

        public int Kills(string monsterId) => U.GetOr(state.pc.killsByType, monsterId);

        public static readonly string[] BestiarySorts = { "Nazwa", "Poziom", "Pokonane", "Rodzaj" };

        static System.Globalization.CompareInfo polishCompare;
        /// <summary>Porównanie po polsku (Ł po L, Ż na końcu); gdy system nie zna polskiej kultury – bieżąca.</summary>
        internal static System.Globalization.CompareInfo PolishCompare
        {
            get
            {
                if (polishCompare != null) return polishCompare;
                try { polishCompare = System.Globalization.CultureInfo.GetCultureInfo("pl-PL").CompareInfo; }
                catch (Exception) { polishCompare = System.Globalization.CultureInfo.CurrentCulture.CompareInfo; }
                return polishCompare;
            }
        }

        /// <summary>Pokonane istoty: sort 0 – nazwa, 1 – poziom, 2 – liczba pokonanych, 3 – rodzaj (potem nazwa); search – fragment nazwy.</summary>
        public List<MonsterDef> BestiaryEntries(int sort, bool descending, string search)
        {
            var list = new List<MonsterDef>();
            foreach (var m in db.monsters.Values)
            {
                if (Kills(m.id) <= 0) continue;
                if (!string.IsNullOrEmpty(search) && (m.name ?? m.id).IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                list.Add(m);
            }
            var pl = PolishCompare;
            int ByName(MonsterDef a, MonsterDef b) => pl.Compare(a.name ?? a.id, b.name ?? b.id, System.Globalization.CompareOptions.IgnoreCase);
            Comparison<MonsterDef> cmp;
            switch (sort)
            {
                case 1: cmp = (a, b) => a.level != b.level ? a.level.CompareTo(b.level) : ByName(a, b); break;
                case 2: cmp = (a, b) => Kills(a.id) != Kills(b.id) ? Kills(a.id).CompareTo(Kills(b.id)) : ByName(a, b); break;
                case 3: cmp = (a, b) => { int c = string.CompareOrdinal(MonsterKind(a), MonsterKind(b)); return c != 0 ? pl.Compare(MonsterKind(a), MonsterKind(b)) : ByName(a, b); }; break;
                default: cmp = ByName; break;
            }
            list.Sort(cmp);
            if (descending) list.Reverse();
            return list;
        }

        /// <summary>Rodzaj istoty z jej znaczników: zwierzę, nieumarły, potwór, żywiołak…</summary>
        public static string MonsterKind(MonsterDef m)
        {
            var t = m.tags;
            if (t.Contains("dragon")) return "smok";
            if (t.Contains("undead")) return "nieumarły";
            if (t.Contains("demonic")) return "demon";
            if (t.Contains("elemental")) return "żywiołak";
            if (t.Contains("construct")) return "konstrukt";
            if (t.Contains("plant")) return "roślina";
            if (t.Contains("cultist")) return "kultysta";
            if (t.Contains("bandit")) return "rozbójnik";
            if (t.Contains("humanoid")) return "istota rozumna";
            if (t.Contains("beast") || t.Contains("critter")) return "zwierzę";
            return "potwór";
        }

        /// <summary>Jak się zachowuje na widok wędrowca.</summary>
        public static string MonsterBehavior(MonsterDef m)
        {
            switch (m.ai)
            {
                case "aggressive": return "atakuje od razu";
                case "ambush": return "czai się w zasadzce";
                case "passive": return "spokojny, dopóki go nie zaczepisz";
                case "neutral": return "obojętny, broni się";
                case "coward": return "tchórzliwy – ucieka";
                case "critter": return "płochliwy";
                default: return m.ai;
            }
        }

        /// <summary>Szybkość w słowach (100 = jak człowiek).</summary>
        public static string SpeedName(int speed) => speed >= 135 ? "bardzo szybki" : speed >= 112 ? "szybki" : speed > 92 ? "jak człowiek" : speed >= 78 ? "wolny" : "bardzo wolny";

        /// <summary>Gdzie spotkasz istotę: konkretne miejsca i podziemia, krainy (biomy, z dopiskiem „nocą”) i czy napada w drodze.
        /// Bez powtórzeń – kraina o tej samej nazwie co miejsce (np. Spękane Równiny) pojawia się raz.</summary>
        public void MonsterHabitats(string id, out List<string> places, out List<string> lands, out bool roads)
        {
            places = new List<string>(); lands = new List<string>();
            var seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var l in db.locations.Values)
            {
                if (l.hidden && (!state.locations.TryGetValue(l.id, out var known) || !known.discovered)) continue;
                if (l.moonSpawns.ContainsKey(id) && seen.Add(l.name)) places.Add(l.name + " (nocą, częściej przy pełni)");
                if ((l.bosses.Contains(id) || (!MapGenerator.UsesMoonSpawns(id) && l.monsters.ContainsKey(id))) && seen.Add(l.name))
                    places.Add(l.name + (db.Monster(id)?.nightOnly == true ? " (nocą)" : ""));
                if (l.rareMonsters != null && l.rareMonsters.ContainsKey(id) && seen.Add(l.name))
                {
                    string season = id == "wild_blue_dragon" ? "pełnia" : id == "green_dragon" ? "nów"
                        : id == "white_dragon" ? "Czas Mrozu" : "Czas Słońca";
                    places.Add(l.name + " (" + season + ", po zdobyciu Klucza Tigarusa)");
                }
                if (l.dungeon != null && (l.dungeon.boss == id || (MapGenerator.SpawnLimit(l.id, 1, id) > 0 && l.dungeon.monsters.ContainsKey(id))))
                {
                    string dn = l.dungeon.name ?? l.name;
                    if (seen.Add(dn)) places.Add(dn + (l.dungeon.boss == id ? " (najgłębiej)" : ""));
                }
            }
            foreach (var b in db.biomes.Values)
            {
                if (b.id != null && b.id.StartsWith("dungeon")) continue;
                bool day = b.monsters.ContainsKey(id), night = b.nightMonsters.ContainsKey(id);
                if ((!day && !night) || MapGenerator.UsesMoonSpawns(id)) continue;
                string n = b.name ?? b.id;
                if (seen.Add(n)) lands.Add(n + (!day || db.Monster(id)?.nightOnly == true ? " (nocą)" : ""));
            }
            roads = false;
            foreach (var e in db.encounters.Values) if (e.monsters.ContainsKey(id) && !(e.routeTypes.Count == 1 && e.routeTypes[0] == "sea")) { roads = true; break; }
            foreach (var e in db.encounters.Values) if (e.monsters.ContainsKey(id) && e.routeTypes.Count == 1 && e.routeTypes[0] == "sea") { places.Add("na pełnym morzu" + (e.seasonMonths.Count > 0 ? ", w Czasie Burz" : "")); break; }
        }

        /// <summary>Jedna lista do testów i podpowiedzi: miejsca, krainy, „napaść w drodze”.</summary>
        public List<string> MonsterHabitats(string id)
        {
            MonsterHabitats(id, out var p, out var l, out bool r);
            var res = new List<string>(p); res.AddRange(l);
            if (r) res.Add("napaść w drodze");
            return res;
        }
    }
}
