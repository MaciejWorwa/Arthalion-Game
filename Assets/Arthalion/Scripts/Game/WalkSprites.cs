using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    static class WalkSprites
    {
        public const int FramesPerStep = 3;
        const int FrameCount = FramesPerStep * 2;
        static readonly Dictionary<Sprite, Sprite[]> cache = new Dictionary<Sprite, Sprite[]>();

        enum Motion { Feet, Hem, Crawl, Glide, Swarm, Wheels }

        // Współrzędne w oryginalnym PNG, od lewego górnego rogu.
        // Tylne lub prawe kończyny przejmują ciężar w fazie przeciwnej do przednich lub lewych.
        readonly struct Foot
        {
            public readonly int left, right, joint, sole, reach, lift;
            public readonly bool second;

            public Foot(int left, int right, int joint, int sole, bool second, int reach, int lift)
            {
                this.left = left;
                this.right = right;
                this.joint = joint;
                this.sole = sole;
                this.second = second;
                this.reach = reach;
                this.lift = lift;
            }
        }

        static Foot L(int left, int right, int joint, int sole, int reach = 3, int lift = 2) =>
            new Foot(left, right, joint, sole, false, reach, lift);

        static Foot R(int left, int right, int joint, int sole, int reach = 3, int lift = 2) =>
            new Foot(left, right, joint, sole, true, reach, lift);

        static Foot[] Pair(int lo, int midLeft, int midRight, int hi, int joint, int sole, int reach = 3, int lift = 2) =>
            new[] { L(lo, midLeft, joint, sole, reach, lift), R(midRight, hi, joint, sole, reach, lift) };

        static Foot[] Spider(int x, int y) => new[]
        {
            L(0 + x, 5 + x, 22 + y, 29 + y, 2), R(6 + x, 15 + x, 24 + y, 30 + y, 2),
            L(23 + x, 32 + x, 24 + y, 30 + y, 2), R(34 + x, 39 + x, 20 + y, 29 + y, 2)
        };

        static Foot[] Scorpion(int y) => new[]
        {
            L(6, 10, 28 + y, 33 + y, 2), R(11, 14, 28 + y, 33 + y, 2),
            L(15, 18, 28 + y, 33 + y, 2), R(19, 23, 28 + y, 33 + y, 2)
        };

        static Foot[] Wargul(int y) => new[]
        {
            L(10, 15, 25 + y, 32 + y, 2), R(16, 23, 25 + y, 33 + y),
            R(27, 32, 25 + y, 32 + y, 2), L(33, 39, 26 + y, 33 + y)
        };

        static Foot[] Feet(string name) => name switch
        {
            "wolf" => Pair(7, 14, 17, 25, 23, 30),
            "wild_dog" or "deer" => Pair(8, 14, 18, 24, 23, 30),
            "boar" => Pair(8, 15, 18, 25, 24, 30),
            "bear" => new[] { R(13, 16, 24, 29, 2), L(4, 12, 23, 30),
                L(25, 29, 24, 29, 2), R(17, 24, 23, 30) },
            "orox" => new[] { L(3, 8, 24, 30, 2), R(9, 12, 24, 30, 2),
                R(14, 18, 24, 30, 2), L(19, 22, 24, 29, 2) },
            "mammoth" => new[] { L(8, 13, 33, 41), R(14, 20, 33, 41),
                R(22, 26, 33, 41), L(27, 32, 33, 41) },
            "woolly_rhino" => Pair(4, 12, 15, 23, 24, 30),
            "bies" => Pair(8, 13, 14, 24, 34, 41),
            "peszak" => Pair(9, 15, 16, 21, 23, 27, 2, 1),
            "kurhaniec" => Pair(5, 14, 15, 28, 34, 43, 4),
            "krwawe_piora_rider" => Pair(5, 14, 15, 28, 38, 47, 4),
            "wargul" => Wargul(0),
            "morgras_rider" => Wargul(12),
            "wrzatnik" => Pair(8, 19, 23, 32, 26, 33),
            "tarczogrzbiet" => Pair(7, 15, 16, 24, 26, 33),
            "torfun" => Pair(5, 14, 15, 24, 33, 41),
            "cave_troll" => Pair(6, 14, 15, 25, 34, 43, 3, 3),
            "forest_troll" or "mountain_troll" or "plague_troll" =>
                Pair(6, 14, 15, 24, 34, 43, 3, 3),
            "plague_troll_boss" => Pair(8, 16, 17, 27, 36, 45, 3, 3),
            "giant_spider" => Spider(0, 0),
            "spider_rider" => Spider(1, 10),
            "biala_pani" => new[] { L(1, 7, 25, 32, 2), R(8, 16, 26, 33, 2),
                L(25, 35, 26, 33, 2), R(38, 43, 23, 32, 2) },
            "giant_scorpion" => Scorpion(0),
            "scorpion_rider" => Scorpion(12),
            "morgras" => Pair(9, 15, 16, 23, 26, 33, 2),
            "morgras_chieftain" => Pair(10, 16, 17, 24, 28, 35, 2),
            "lanar_colossus" => Pair(6, 15, 16, 27, 32, 38),
            "skamienialy_drwal" => new[] { L(2, 12, 33, 38),
                R(13, 19, 33, 39), L(20, 29, 33, 38, 2) },
            "pomiot_kainera" => new[] { L(5, 11, 30, 37), R(12, 18, 30, 37),
                R(26, 30, 31, 37), L(31, 37, 31, 37) },
            "rat" => Pair(6, 11, 12, 16, 12, 15, 1, 1),
            "bloodhound" => Pair(7, 15, 19, 27, 21, 27),
            "magma_golem" => Pair(7, 15, 17, 26, 33, 41, 3, 3),
            "zombie" => Pair(10, 15, 16, 22, 26, 33, 2),
            "merchant_wagon" => Pair(36, 44, 46, 54, 27, 31, 2, 1),
            _ => null
        };

        static Motion MotionFor(string name) => name switch
        {
            "rock_snail" or "hasai" or "bog_leech" => Motion.Crawl,
            "szronica" or "piaskun" => Motion.Glide,
            "czerwiec_swarm" => Motion.Swarm,
            "merchant_wagon" => Motion.Wheels,
            "shade_of_kainer" or "pozeracz_dusz" or "rowny_fire" or "rowny_ice" or "rowny_water"
                or "rowny_earth" or "rowny_air" => Motion.Hem,
            _ => Motion.Feet
        };

        internal static Sprite[] Get(Sprite still)
        {
            if (cache.TryGetValue(still, out var frames)) return frames;
            var texture = still.texture;
            if (!texture.isReadable) return cache[still] = null;
            int width = (int)still.rect.width, height = (int)still.rect.height;
            if (width != texture.width || height != texture.height || width < 24 || height < 16)
                return cache[still] = null;

            var strips = Render(still.name, width, height, texture.GetPixels32());
            var atlas = new Texture2D(width * FrameCount, height, TextureFormat.RGBA32, false);
            atlas.name = still.name + "_walk";
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.SetPixels32(strips);
            atlas.Apply(false, true);

            var pivot = new Vector2(still.pivot.x / width, still.pivot.y / height);
            frames = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++)
            {
                frames[i] = Sprite.Create(atlas, new Rect(i * width, 0, width, height), pivot, still.pixelsPerUnit);
                frames[i].name = atlas.name + (i + 1);
            }
            return cache[still] = frames;
        }

        // Wynik jest poziomym arkuszem w porządku tekstury Unity (wiersze od dołu).
        static Color32[] Render(string name, int width, int height, Color32[] pixels)
        {
            int Index(int x, int y) => (height - 1 - y) * width + x;
            var motion = MotionFor(name);
            var feet = Feet(name);
            bool front = motion == Motion.Feet && feet == null;
            if (front)
            {
                int center = width / 2;
                int sole = height - 1;
                while (sole > height / 2 && !HasPixels(pixels, Index(center - 7, sole), 15)) sole--;
                int joint = Mathf.Max(height / 2, sole - (height >= 38 ? 8 : 6));
                bool hem = pixels[Index(center, sole - 3)].a != 0
                    && pixels[Index(center - 5, sole - 3)].a != 0 && pixels[Index(center + 5, sole - 3)].a != 0;
                if (hem) motion = Motion.Hem;
                else
                {
                    int sideWidth = height >= 38 ? 9 : 8;
                    feet = Pair(center - sideWidth, center - 1, center, center + sideWidth, joint, sole, 2);
                }
            }

            var atlas = new Color32[width * height * FrameCount];
            var frame = new Color32[pixels.Length];
            for (int pose = 0; pose < FrameCount; pose++)
            {
                System.Array.Copy(pixels, frame, pixels.Length);
                if (feet != null) DrawFeet(frame, pixels, width, height, feet, pose, front);
                if (motion == Motion.Wheels)
                {
                    RotateHub(frame, pixels, width, height, 8, 25, pose);
                    RotateHub(frame, pixels, width, height, 24, 25, pose);
                }
                else if (motion != Motion.Feet)
                    DrawLoose(frame, pixels, width, height, pose, motion, name);
                for (int y = 0; y < height; y++)
                    System.Array.Copy(frame, y * width, atlas, (y * FrameCount + pose) * width, width);
            }
            return atlas;
        }

        static bool HasPixels(Color32[] pixels, int start, int count)
        {
            for (int i = start; i < start + count; i++)
                if (pixels[i].a != 0) return true;
            return false;
        }

        static void DrawFeet(Color32[] frame, Color32[] pixels, int width, int height, Foot[] feet, int pose, bool front)
        {
            int Index(int x, int y) => (height - 1 - y) * width + x;
            int step = pose % FramesPerStep;
            foreach (var foot in feet)
                for (int y = foot.joint + 1; y <= foot.sole; y++)
                    System.Array.Clear(frame, Index(foot.left, y), foot.right - foot.left + 1);

            foreach (var foot in feet)
            {
                bool swing = (pose < FramesPerStep) != foot.second;
                int lift = swing ? (step == 0 ? foot.lift : step == 1 ? 1 : 0) : 0;
                float reach = front
                    ? (swing ? (step - 0.6f) * (foot.second ? 1f : -1f) : (step == 0 ? (foot.second ? 1f : -1f) : 0f))
                    : (swing ? step * 0.85f - 0.7f : 0.8f - step * 0.8f);
                int extended = foot.sole - foot.joint;
                int shortened = extended - lift;

                // Stały punkt przy stawie, stopa odchyla się mocniej niż górna część nogi.
                for (int y = 1; y <= shortened; y++)
                {
                    float weight = y / (float)shortened;
                    int sy = foot.joint + Mathf.RoundToInt(extended * weight);
                    int dx = Mathf.RoundToInt(foot.reach * reach * weight * weight);
                    for (int x = foot.left; x <= foot.right; x++)
                        if (x + dx >= 0 && x + dx < width && pixels[Index(x, sy)].a != 0)
                            frame[Index(x + dx, foot.joint + y)] = pixels[Index(x, sy)];
                }
            }
        }

        static void DrawLoose(Color32[] frame, Color32[] pixels, int w, int h, int pose, Motion motion, string name)
        {
            int Index(int x, int y) => (h - 1 - y) * w + x;
            float phase = pose * Mathf.PI / FramesPerStep;
            if (name == "bog_leech")
            {
                for (int x = 0; x < w; x++)
                {
                    int shift = Mathf.RoundToInt(2f * Mathf.Sin(phase + x * 0.33f) * Mathf.Clamp01((26f - x) / 20f));
                    for (int y = 0; y < h; y++)
                    {
                        int sy = y - shift;
                        frame[Index(x, y)] = sy >= 0 && sy < h ? pixels[Index(x, sy)] : default;
                    }
                }
                return;
            }

            int hinge = motion switch
            {
                Motion.Hem => h - 7,
                Motion.Crawl => name == "rock_snail" ? h - 7 : h - 10,
                Motion.Swarm => 0,
                _ => h / 2
            };
            for (int y = hinge + 1; y < h; y++)
            {
                float falloff = Mathf.Clamp01((y - hinge) / (motion == Motion.Swarm ? 8f : 5f));
                int shift = Mathf.RoundToInt(2f * falloff * Mathf.Sin(phase - y * 0.28f));
                for (int x = 0; x < w; x++)
                {
                    int sx = x - shift;
                    frame[Index(x, y)] = sx >= 0 && sx < w ? pixels[Index(sx, y)] : default;
                }
            }
        }

        static void RotateHub(Color32[] frame, Color32[] pixels, int w, int h, int x0, int y0, int pose)
        {
            float angle = pose * Mathf.PI / FramesPerStep;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    if (x * x + y * y > 9) continue;
                    int sx = x0 + Mathf.RoundToInt(x * cos + y * sin);
                    int sy = y0 + Mathf.RoundToInt(-x * sin + y * cos);
                    frame[(h - 1 - y0 - y) * w + x0 + x] = pixels[(h - 1 - sy) * w + sx];
                }
        }
    }
}
