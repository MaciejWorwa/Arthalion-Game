// Arthalion RPG - bestiariusz: lista pokonanych istot (sortowanie, wyszukiwanie), wiedza o nich i miejsca występowania.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        /// <summary>Łupy (co zostawia istota) poznajesz dopiero po kilku pokonanych egzemplarzach.</summary>
        public const int BestiaryLootKills = 3;

        /// <summary>Ilu pokonanych trzeba, by poznać łupy: bossowie, unikaty i istoty fabularne (śmierć ustawia flagę) – 1, reszta – 3.</summary>
        public static int LootKillsNeeded(MonsterDef m)
            => m.tags.Contains("boss") || m.tags.Contains("unique") || (m.deathScript ?? "").StartsWith("flag:") ? 1 : BestiaryLootKills;

        public int Kills(string monsterId) => U.GetOr(state.pc.killsByType, monsterId);

        /// <summary>Ścigający (łowca, paladyn, inkwizytor) trafia do bestiariusza po WALCE – pierwszej wymianie ciosów (zmienna fought_&lt;id&gt;), nie dopiero po zabiciu.</summary>
        void NoteFought(Actor a, Actor b)
        {
            if (a == null || b == null) return;
            Actor o = a == player ? b : b == player ? a : null;
            string id = o is MonsterActor m && IsPursuer(m.def) ? m.def.id : o is NpcActor n && n.paladin ? "paladin" : null;   // paladyn przy tronie to NPC
            if (id != null && Var("fought_" + id) == 0) SetVar("fought_" + id, 1);
        }

        /// <summary>Czy istota ma wpis w bestiariuszu: pokonana (zwykłe istoty) albo – dla ścigających – choć raz stoczyłeś z nią walkę.</summary>
        public bool BestiaryKnown(MonsterDef m) => Kills(m.id) > 0 || (IsPursuer(m) && Var("fought_" + m.id) > 0);

        /// <summary>Zdanie „gdzie i kiedy się pojawia” dla ścigających (zastępuje listę miejsc w bestiariuszu); null dla innych istot.</summary>
        public static string PursuerHabitat(MonsterDef m)
        {
            switch (m.id)
            {
                case "bounty_hunter": case "hunter_archer": return "Pojawia się w drodze, gdy ścigasz go listem gończym (od 100 pkt w którymkolwiek królestwie).";
                case "paladin": return "Stoi przy tronach czterech królów, a po królobójstwie ściga winnego na traktach królestwa.";
                case "inquisitor": return "Wyjeżdża na trakty, gdy podejrzewają cię o herezję (od 40 pkt).";
                case RisenColossusId: return "Budzi się w ruinach Lanarów po upadku pierwszego Kolosa – czasem staje tam, gdzie zwykle krążą lanarscy strażnicy.";
            }
            return null;
        }

        /// <summary>Dopisek przy poziomie: „rośnie z twoim (poz. min–max)”; null dla istot o stałych statystykach.</summary>
        public string PursuerLevelNote(MonsterDef m)
        {
            if (!IsPursuer(m)) return null;
            var (lo, hi) = PursuerLevelRange(m);
            return "rośnie z twoim (poz. " + lo + "–" + hi + ")";
        }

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
                if (!BestiaryKnown(m)) continue;
                if (!string.IsNullOrEmpty(search) && (m.name ?? m.id).IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                list.Add(m);
            }
            var pl = PolishCompare;
            int ByName(MonsterDef a, MonsterDef b) => pl.Compare(a.name ?? a.id, b.name ?? b.id, System.Globalization.CompareOptions.IgnoreCase);
            Comparison<MonsterDef> cmp;
            switch (sort)
            {
                case 1: cmp = (a, b) => { int la = ScaledDef(a).level, lb = ScaledDef(b).level; return la != lb ? la.CompareTo(lb) : ByName(a, b); }; break;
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
                if (l.moonSpawns.ContainsKey(id) && (id != ThoughtThiefId || ThoughtThiefHuntsUnlocked) && seen.Add(l.name))
                    places.Add(l.name + (id == ThoughtThiefId ? " (rzadko, nocą)" : " (nocą, częściej przy pełni)"));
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
            if (id == GreatHuntTroll) places.Add(db.Location(GreatHuntForest)?.name + " (tylko podczas zadania z Festiwalu Łowieckiego)");
            roads = false;
            foreach (var e in db.encounters.Values) if (e.monsters.ContainsKey(id) && !(e.routeTypes.Count == 1 && e.routeTypes[0] == "sea")) { roads = true; break; }
            foreach (var e in db.encounters.Values) if (e.monsters.ContainsKey(id) && e.routeTypes.Count == 1 && e.routeTypes[0] == "sea") { places.Add("na pełnym morzu" + (e.seasonMonths.Count > 0 ? ", w Czasie Burz" : "")); break; }
            // napady na osady (część 66)
            var raided = new List<string>();
            foreach (var r in db.raids.Values)
                if (r.monsters.ContainsKey(id))
                    foreach (var loc in r.locations) { var ln = db.Location(loc)?.name; if (ln != null && !raided.Contains(ln)) raided.Add(ln); }
            if (raided.Count > 0) places.Add("napada na osady: " + string.Join(", ", raided));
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
