// Arthalion RPG - wspólny wygląd tras na obu mapach świata (planowanie pod M i podróż): kolory dróg, kolory planu wg sposobu podróży.
using UnityEngine;

namespace Arthalion.UnityGame
{
    public static class MapStyle
    {
        public static Color RouteColor(string type)
        {
            switch (type)
            {
                case "road": return new Color(0.45f, 0.3f, 0.15f, 0.8f);
                case "trail": return new Color(0.5f, 0.42f, 0.25f, 0.7f);
                case "river": return new Color(0.2f, 0.45f, 0.8f, 0.75f);
                case "sea": return new Color(0.9f, 0.95f, 1f, 0.55f);
                case "pass": return new Color(0.85f, 0.85f, 0.9f, 0.75f);
            }
            return new Color(0.35f, 0.25f, 0.15f, 0.55f);
        }

        /// <summary>Kolor odcinka zaplanowanej trasy: marsz i jazda – złoty, wóz – rdzawy, woda – niebieska.</summary>
        public static Color PlanColor(string mode)
        {
            switch (mode)
            {
                case "wagon": return new Color(0.95f, 0.55f, 0.25f, 0.95f);
                case "boat": return new Color(0.45f, 0.75f, 1f, 0.95f);
                case "ship": return new Color(0.55f, 0.85f, 1f, 0.95f);
            }
            return new Color(1f, 0.85f, 0.3f, 0.95f);
        }

        /// <summary>Odcinek, który postać już przebyła, jest przygaszony.</summary>
        public static Color Done(Color c) => new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, c.a * 0.4f);

        public static readonly Color PlanOutline = new Color(0, 0, 0, 0.7f);
    }
}
