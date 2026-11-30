using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Odmiany amunicji (część 76): strzały i bełty z lepszymi grotami lub lotkami.
    /// Broń wskazuje rodzinę (WeaponStats.ammo = „arrows” / „bolts”); pasuje każda amunicja tej rodziny.
    /// Strzelec używa odmiany wybranej w ekwipunku, a gdy jej zabraknie – zwykłej, potem dowolnej pasującej.</summary>
    public partial class Game
    {
        public static bool AmmoFits(ItemDef d, string family)
            => d != null && !string.IsNullOrEmpty(family) && (d.id == family || d.ammoDef?.family == family);

        /// <summary>Rodzina amunicji, do której należy przedmiot (null, gdy to nie amunicja).</summary>
        public static string AmmoFamily(ItemDef d) => d == null || d.type != "ammo" ? null : d.ammoDef?.family ?? d.id;

        /// <summary>Ile amunicji danej rodziny ma postać (wszystkie odmiany razem).</summary>
        public int CountAmmo(string family)
        {
            if (string.IsNullOrEmpty(family)) return 0;
            int n = 0;
            foreach (var s in state.pc.inventory) if (AmmoFits(db.Item(s.id), family)) n += s.count;
            return n;
        }

        /// <summary>Odmiana, którą pójdzie następny strzał: wybrana, zwykła albo pierwsza pasująca z plecaka.</summary>
        public string AmmoInUse(string family)
        {
            if (string.IsNullOrEmpty(family)) return null;
            if (state.pc.ammoPref != null && state.pc.ammoPref.TryGetValue(family, out var pref) && CountItem(pref) > 0) return pref;
            if (CountItem(family) > 0) return family;
            foreach (var s in state.pc.inventory) if (s.count > 0 && AmmoFits(db.Item(s.id), family)) return s.id;
            return null;
        }

        public bool AmmoChosen(string itemId)
        {
            var fam = AmmoFamily(db.Item(itemId));
            return fam != null && state.pc.ammoPref != null && state.pc.ammoPref.TryGetValue(fam, out var p) && p == itemId;
        }

        /// <summary>Wybór odmiany amunicji do strzelania (menu przedmiotu w ekwipunku).</summary>
        public void ChooseAmmo(string itemId)
        {
            var d = db.Item(itemId); var fam = AmmoFamily(d);
            if (fam == null) return;
            if (state.pc.ammoPref == null) state.pc.ammoPref = new Dictionary<string, string>();
            state.pc.ammoPref[fam] = itemId;
            Msg("Strzelasz teraz: " + d.name + ".", MsgType.Info);
        }

        ItemDef shotAmmo;   // odmiana zużyta przez ostatni ConsumeAmmo – Attack dolicza jej premie do tego jednego strzału
        AmmoDef TakeShotAmmo() { var a = shotAmmo?.ammoDef; shotAmmo = null; return a; }

        /// <summary>Zdejmuje n sztuk amunicji rodziny (najpierw odmianę w użyciu). Zwraca, ile zdjęto.</summary>
        int RemoveAmmo(string family, int n)
        {
            int removed = 0;
            while (removed < n)
            {
                var id = AmmoInUse(family);
                if (id == null || !RemoveItem(id, 1)) break;
                removed++;
            }
            return removed;
        }

        /// <summary>Opis premii odmiany amunicji (dymek przedmiotu).</summary>
        public static string AmmoBonusText(AmmoDef a)
        {
            if (a == null) return "";
            var parts = new List<string>();
            if (a.dmg != 0) parts.Add((a.dmg > 0 ? "+" : "") + a.dmg + " obrażeń");
            if (a.acc != 0) parts.Add((a.acc > 0 ? "+" : "") + a.acc + "% celności");
            if (a.crit != 0) parts.Add((a.crit > 0 ? "+" : "") + a.crit + "% trafień krytycznych");
            if (a.pen > 0) parts.Add("przebicie pancerza +" + (int)Math.Round(a.pen * 100) + "%");
            return string.Join(", ", parts);
        }
    }
}
