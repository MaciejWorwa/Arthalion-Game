// Arthalion RPG - Krąg ochronny kapłana: pole, którego nieumarli i demony nie przekroczą, a moc śmierci w nim słabnie.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class Ward
    {
        public P2 center;
        public int radius, turns;
        public float deathResist;
    }

    public partial class Game
    {
        /// <summary>Kręgi ochronne na bieżącym poziomie (krótkotrwałe – nie trafiają do zapisu, znikają przy zmianie miejsca).</summary>
        public readonly List<Ward> wards = new List<Ward>();

        void CreateWard(Actor caster, AbilityDef ab)
        {
            int turns = (int)U.GetOr(ab.passive, "ward_turns", 0);
            if (turns <= 0) return;
            wards.RemoveAll(w => w.center == caster.Pos);
            wards.Add(new Ward { center = caster.Pos, radius = Math.Max(1, ab.radius), turns = turns, deathResist = U.GetOr(ab.passive, "ward_death", 0f) });
            if (caster == player) Msg("Krąg ochronny lśni wokół ciebie (" + turns + " " + U.Plural(turns, "tura", "tury", "tur") + ").", MsgType.Magic);
        }

        public Ward WardAt(P2 p)
        {
            foreach (var w in wards) if (w.turns > 0 && P2.Cheb(w.center, p) <= w.radius) return w;
            return null;
        }

        /// <summary>Nieumarły albo demon nie wejdzie do kręgu (ten, który już w nim stoi, może z niego wyjść).</summary>
        internal bool WardBlocks(Actor a, P2 p) => a is MonsterActor m && IsUnholy(m) && WardAt(p) != null && WardAt(a.Pos) == null;

        void TickWards()
        {
            for (int i = wards.Count - 1; i >= 0; i--)
                if (--wards[i].turns <= 0) { wards.RemoveAt(i); Msg("Krąg ochronny gaśnie.", MsgType.Info); }
        }

        /// <summary>Pola kręgów (rysowane na mapie).</summary>
        public List<P2> WardTiles()
        {
            var res = new List<P2>();
            if (level == null) return res;
            foreach (var w in wards)
                for (int y = w.center.y - w.radius; y <= w.center.y + w.radius; y++)
                    for (int x = w.center.x - w.radius; x <= w.center.x + w.radius; x++)
                        if (level.map.In(new P2(x, y))) res.Add(new P2(x, y));
            return res;
        }
    }
}
