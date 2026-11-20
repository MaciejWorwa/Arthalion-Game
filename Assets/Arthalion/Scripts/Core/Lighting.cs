// Arthalion RPG - źródła światła na mapie lokalnej (paleniska, ogniska, okna, lawa, magiczne obiekty).
// Rdzeń używa ich do widoczności nocą (oświetlone miejsca widać z daleka), a warstwa Unity – do rysowania światła.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class LightSource
    {
        public int x, y;
        public float radius = 4f;
        public float intensity = 1f;
        public string color = "#ffb060";
        public bool flicker = true;
        public bool fire = true;          // iskry nad płomieniem
    }

    public static class Lighting
    {
        struct LDef { public float r, i; public string c; public bool f, fire; public LDef(float r, float i, string c, bool f, bool fire) { this.r = r; this.i = i; this.c = c; this.f = f; this.fire = fire; } }

        static readonly Dictionary<string, LDef> FeatureLights = new Dictionary<string, LDef>
        {
            { "brazier", new LDef(5.5f, 1f, "#ffaa48", true, true) },
            { "hearth", new LDef(4.5f, 0.95f, "#ff9a40", true, true) },
            { "forge", new LDef(5f, 1f, "#ff7a30", true, true) },
            { "candles", new LDef(3f, 0.7f, "#ffd27a", true, false) },
            { "lamp_post", new LDef(4.5f, 0.85f, "#ffd890", true, false) },
            { "garden_lamp", new LDef(4.5f, 0.85f, "#bceede", false, false) },
            { "storm_beacon", new LDef(8f, 0.95f, "#ffba68", true, false) },
            { "mushroom_giant", new LDef(2.6f, 0.5f, "#b48cff", false, false) },
            { "lanar_statue", new LDef(3f, 0.6f, "#78d4ff", false, false) },
            { "ice_spike", new LDef(1.8f, 0.3f, "#bfe8ff", false, false) },
        };

        static LDef? ObjectLight(MapObject o)
        {
            switch (o.kind)
            {
                case "campfire": return new LDef(6f, 1f, "#ffa040", true, true);
                case "portal": return new LDef(4f, 0.9f, "#c07aff", false, false);
                case "altar": return new LDef(2.5f, 0.45f, "#fff0c0", false, false);
            }
            if (o.sprite != null && o.sprite.StartsWith("soul_light")) return new LDef(4.5f, 1f, "#fff2c8", false, false);
            if (o.sprite == "lanar_sigil" || o.sprite == "black_altar") return new LDef(2.5f, 0.6f, "#78d4ff", false, false);
            if (o.sprite == "death_gate") return new LDef(9f, 1.1f, "#b07cff", true, false);
            if (o.sprite == "fort_signal_lamps_lit") return new LDef(5f, 0.88f, "#fff6e2", true, false);
            if (o.sprite == "fireplace") return new LDef(4.5f, 0.95f, "#ff9a40", true, true);
            return null;
        }

        /// <summary>Wszystkie statyczne źródła światła poziomu.</summary>
        public static List<LightSource> Collect(Level lv)
        {
            var res = new List<LightSource>();
            if (lv == null) return res;
            var m = lv.map;
            for (int y = 0; y < m.h; y++)
                for (int x = 0; x < m.w; x++)
                {
                    int i = m.I(x, y);
                    if (m.feature[i] != 0)
                    {
                        var f = m.F(x, y);
                        if (FeatureLights.TryGetValue(f.id, out var d)) res.Add(Make(x, y, d));
                        else if (f.id.EndsWith("_window")) res.Add(new LightSource { x = x, y = y, radius = 2.6f, intensity = 0.55f, color = "#ffd890", flicker = true, fire = false });
                    }
                    var g = m.G(x, y);
                    // lawa świeci (co drugie pole w siatce – wystarczy do równej poświaty)
                    if (g.id == "lava" && (x % 2 == 0) && (y % 2 == 0)) res.Add(new LightSource { x = x, y = y, radius = 2.8f, intensity = 0.75f, color = "#ff6020", flicker = true, fire = false });
                }
            foreach (var o in lv.objects)
            {
                var d = ObjectLight(o);
                if (d != null && !(o.kind == "altar" && o.used)) res.Add(Make(o.x, o.y, d.Value));
            }
            return res;
        }

        static LightSource Make(int x, int y, LDef d) => new LightSource { x = x, y = y, radius = d.r, intensity = d.i, color = d.c, flicker = d.f, fire = d.fire };

        /// <summary>Pola oświetlone tak mocno, że widać je z daleka w ciemności (dla widoczności nocą).</summary>
        public static bool[] LitMask(Level lv, List<LightSource> lights)
        {
            var m = lv.map;
            var lit = new bool[m.w * m.h];
            var tmp = new bool[m.w * m.h];
            foreach (var l in lights)
            {
                if (l.intensity < 0.5f) continue;
                int r = (int)Math.Ceiling(l.radius);
                Fov.Compute(lv, l.x, l.y, r, tmp);
                float lim = l.radius * 0.75f;
                for (int y = Math.Max(0, l.y - r); y <= Math.Min(m.h - 1, l.y + r); y++)
                    for (int x = Math.Max(0, l.x - r); x <= Math.Min(m.w - 1, l.x + r); x++)
                    {
                        int i = m.I(x, y);
                        if (!tmp[i]) continue;
                        float dx = x - l.x, dy = y - l.y;
                        if (dx * dx + dy * dy <= lim * lim) lit[i] = true;
                    }
            }
            return lit;
        }
    }
}
