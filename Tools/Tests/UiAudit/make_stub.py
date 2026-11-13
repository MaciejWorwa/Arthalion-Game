# Generuje funkcjonalny stub UnityEngine (geometria, Mathf, IMGUI z rejestracją wywołań) z kompilacyjnego stubu.
import re, sys, os
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, '../UnityCompileCheck/UnityStub/UnityEngine.cs'), encoding='utf-8').read()

def replace_block(s, header, new):
    i = s.index(header)
    # znajdź początek linii
    ls = s.rfind('\n', 0, i) + 1
    j = s.index('{', i)
    depth = 0; k = j
    while True:
        if s[k] == '{': depth += 1
        elif s[k] == '}':
            depth -= 1
            if depth == 0: break
        k += 1
    return s[:ls] + new + s[k+1:]

def replace_line(s, header, new):
    i = s.index(header); ls = s.rfind('\n', 0, i) + 1; le = s.index('\n', i)
    return s[:ls] + new + s[le:]

V2 = '''    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1); public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1); public static Vector2 left => new Vector2(-1, 0); public static Vector2 right => new Vector2(1, 0);
        public float magnitude => (float)System.Math.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y; public Vector2 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b); public static Vector2 operator *(float b, Vector2 a) => new Vector2(a.x * b, a.y * b); public static Vector2 operator /(Vector2 a, float b) => new Vector2(a.x / b, a.y / b);
        public static bool operator ==(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0); public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude; public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t); public static Vector2 MoveTowards(Vector2 a, Vector2 b, float d) => a;
        public float this[int i] { get => i == 0 ? x : y; set { if (i == 0) x = value; else y = value; } }
    }'''
V3 = '''    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => new Vector3(0, 0, 0); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 left => new Vector3(-1, 0, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float magnitude => (float)System.Math.Sqrt(x * x + y * y + z * z); public float sqrMagnitude => x * x + y * y + z * z; public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b); public static Vector3 operator *(float b, Vector3 a) => a * b; public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => a.x == b.x && a.y == b.y && a.z == b.z; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode();
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t); public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) => a;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
    }'''
RECT = '''    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public Rect(Vector2 p, Vector2 s) { x = p.x; y = p.y; width = s.x; height = s.y; }
        public Rect(Rect r) { this = r; }
        public float xMin { get => x; set { width += x - value; x = value; } } public float yMin { get => y; set { height += y - value; y = value; } } public float xMax { get => x + width; set { width = value - x; } } public float yMax { get => y + height; set { height = value - y; } }
        public Vector2 center { get => new Vector2(x + width / 2, y + height / 2); set { x = value.x - width / 2; y = value.y - height / 2; } } public Vector2 position { get => new Vector2(x, y); set { x = value.x; y = value.y; } } public Vector2 size { get => new Vector2(width, height); set { width = value.x; height = value.y; } }
        public Vector2 min => new Vector2(x, y); public Vector2 max => new Vector2(xMax, yMax);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax; public bool Contains(Vector3 p) => Contains(new Vector2(p.x, p.y)); public bool Overlaps(Rect r) => r.xMax > x && r.x < xMax && r.yMax > y && r.y < yMax;
        public static Rect zero => new Rect(0, 0, 0, 0);
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height; public static bool operator !=(Rect a, Rect b) => !(a == b);
        public override bool Equals(object o) => o is Rect r && r == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b);
        public override string ToString() => "(" + x.ToString("0") + "," + y.ToString("0") + " " + width.ToString("0") + "x" + height.ToString("0") + ")";
    }'''
ROFF = '''    public class RectOffset { public RectOffset() { } public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } public int left, right, top, bottom; public int horizontal => left + right; public int vertical => top + bottom; public Rect Add(Rect r) => r; public Rect Remove(Rect r) => r; public RectOffset Copy() => new RectOffset(left, right, top, bottom); }'''
COLOR = '''    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color red => new Color(1, 0, 0); public static Color green => new Color(0, 1, 0); public static Color blue => new Color(0, 0, 1); public static Color yellow => new Color(1, 0.92f, 0.016f); public static Color gray => new Color(0.5f, 0.5f, 0.5f); public static Color grey => gray; public static Color clear => new Color(0, 0, 0, 0); public static Color cyan => new Color(0, 1, 1); public static Color magenta => new Color(1, 0, 1);
        public static Color operator *(Color a, float k) => new Color(a.r * k, a.g * k, a.b * k, a.a * k); public static Color operator *(float k, Color a) => a * k; public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); public static Color operator -(Color a, Color b) => new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a); public static Color operator /(Color a, float k) => new Color(a.r / k, a.g / k, a.b / k, a.a / k);
        public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && c == this; public override int GetHashCode() => r.GetHashCode();
        public static Color Lerp(Color a, Color b, float t) => a + (b - a) * Mathf.Clamp01(t); public static Color LerpUnclamped(Color a, Color b, float t) => a + (b - a) * t; public static Color HSVToRGB(float h, float s, float v) => new Color(v, v, v); public static void RGBToHSV(Color c, out float h, out float s, out float v) { h = s = 0; v = c.r; }
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); public static implicit operator Color32(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255));
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a); public static implicit operator Color(Vector4 c) => new Color(c.x, c.y, c.z, c.w);
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b; public float maxColorComponent => System.Math.Max(r, System.Math.Max(g, b));
        public float this[int i] { get => i == 0 ? r : i == 1 ? g : i == 2 ? b : a; set { } }
    }'''
MATHF = '''    public static class Mathf
    {
        public const float PI = 3.14159265f, Infinity = float.PositiveInfinity, Deg2Rad = 0.0174533f, Rad2Deg = 57.29578f, Epsilon = 1e-45f;
        public static float Min(float a, float b) => a < b ? a : b; public static float Min(params float[] a) { float m = a[0]; foreach (var v in a) if (v < m) m = v; return m; } public static int Min(int a, int b) => a < b ? a : b; public static int Min(params int[] a) { int m = a[0]; foreach (var v in a) if (v < m) m = v; return m; }
        public static float Max(float a, float b) => a > b ? a : b; public static float Max(params float[] a) { float m = a[0]; foreach (var v in a) if (v > m) m = v; return m; } public static int Max(int a, int b) => a > b ? a : b; public static int Max(params int[] a) { int m = a[0]; foreach (var v in a) if (v > m) m = v; return m; }
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Abs(float v) => System.Math.Abs(v); public static int Abs(int v) => System.Math.Abs(v); public static float Sign(float v) => v >= 0 ? 1 : -1; public static float Sqrt(float v) => (float)System.Math.Sqrt(v); public static float Pow(float a, float b) => (float)System.Math.Pow(a, b);
        public static float Sin(float v) => (float)System.Math.Sin(v); public static float Cos(float v) => (float)System.Math.Cos(v); public static float Tan(float v) => (float)System.Math.Tan(v); public static float Atan2(float y, float x) => (float)System.Math.Atan2(y, x); public static float Atan(float v) => (float)System.Math.Atan(v); public static float Asin(float v) => (float)System.Math.Asin(v); public static float Acos(float v) => (float)System.Math.Acos(v);
        public static float Round(float v) => (float)System.Math.Round(v); public static int RoundToInt(float v) => (int)System.Math.Round(v); public static float Floor(float v) => (float)System.Math.Floor(v); public static int FloorToInt(float v) => (int)System.Math.Floor(v); public static float Ceil(float v) => (float)System.Math.Ceiling(v); public static int CeilToInt(float v) => (int)System.Math.Ceiling(v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t; public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a)); public static float MoveTowards(float a, float b, float d) => System.Math.Abs(b - a) <= d ? b : a + System.Math.Sign(b - a) * d;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; } public static float PingPong(float t, float l) => l - System.Math.Abs(Repeat(t, l * 2) - l); public static float Repeat(float t, float l) => t - Floor(t / l) * l; public static float PerlinNoise(float x, float y) => 0.5f; public static float Log(float v) => (float)System.Math.Log(v); public static float Exp(float v) => (float)System.Math.Exp(v); public static float Log10(float v) => (float)System.Math.Log10(v);
        public static bool Approximately(float a, float b) => System.Math.Abs(a - b) < 1e-5f; public static float SmoothDamp(float a, float b, ref float v, float t) => b; public static float DeltaAngle(float a, float b) => b - a;
    }'''
GUISTYLE = '''    public class GUIStyleState { public Texture2D background; public Color textColor; public Texture2D[] scaledBackgrounds; public GUIStyleState Copy() => new GUIStyleState { background = background, textColor = textColor }; }
    public class GUIStyle
    {
        public static System.Func<string, int, bool, float> Measure;   // szerokość tekstu (bez tagów), rozmiar, pogrubienie
        public static System.Func<int, float> LineH;
        public GUIStyle() { }
        public GUIStyle(GUIStyle o)
        {
            if (o == null) return;
            normal = o.normal.Copy(); hover = o.hover.Copy(); active = o.active.Copy(); focused = o.focused.Copy(); onNormal = o.onNormal.Copy(); onHover = o.onHover.Copy(); onActive = o.onActive.Copy(); onFocused = o.onFocused.Copy();
            border = o.border.Copy(); padding = o.padding.Copy(); margin = o.margin.Copy(); overflow = o.overflow.Copy();
            font = o.font; fontSize = o.fontSize; fontStyle = o.fontStyle; alignment = o.alignment; wordWrap = o.wordWrap; richText = o.richText; clipping = o.clipping; imagePosition = o.imagePosition;
            fixedWidth = o.fixedWidth; fixedHeight = o.fixedHeight; contentOffset = o.contentOffset; name = o.name; tag = o.tag;
        }
        public static GUIStyle none = new GUIStyle();
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState(), onNormal = new GUIStyleState(), onHover = new GUIStyleState(), onActive = new GUIStyleState(), onFocused = new GUIStyleState();
        public RectOffset border = new RectOffset(), padding = new RectOffset(), margin = new RectOffset(), overflow = new RectOffset();
        public Font font; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public bool wordWrap, richText, stretchWidth, stretchHeight; public TextClipping clipping; public ImagePosition imagePosition;
        public float fixedWidth, fixedHeight; public Vector2 contentOffset; public string name; public string tag;
        public int Size => fontSize > 0 ? fontSize : 13;
        public bool Bold => fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic;
        public float lineHeight => LineH != null ? LineH(Size) : Size * 1.15f;
        public static string Strip(string s, bool rich)
        {
            if (!rich || s == null || s.IndexOf('<') < 0) return s ?? "";
            var sb = new System.Text.StringBuilder(); int i = 0;
            while (i < s.Length)
            {
                if (s[i] == '<')
                {
                    int j = s.IndexOf('>', i);
                    if (j > i) { string tg = s.Substring(i + 1, j - i - 1).Trim('/'); if (tg == "b" || tg == "i" || tg.StartsWith("color") || tg.StartsWith("size") || tg == "color") { i = j + 1; continue; } }
                }
                sb.Append(s[i]); i++;
            }
            return sb.ToString();
        }
        public float TextW(string t) { float m = 0; foreach (var line in Strip(t, richText).Split('\\n')) m = System.Math.Max(m, Measure(line, Size, Bold || (richText && t.Contains("<b>")))); return m; }
        public int Lines(string t, float w)
        {
            bool bold = Bold || (richText && t != null && t.Contains("<b>"));
            int n = 0;
            foreach (var para in Strip(t, richText).Split('\\n'))
            {
                n++;
                if (!wordWrap) continue;
                string cur = "";
                foreach (var word in para.Split(' '))
                {
                    string test = cur.Length == 0 ? word : cur + " " + word;
                    if (Measure(test, Size, bold) > w && cur.Length > 0) { n++; cur = word; }
                    else cur = test;
                }
            }
            return n;
        }
        public float CalcHeight(GUIContent c, float w) => Lines(c?.text ?? "", w - padding.horizontal) * lineHeight + padding.vertical;
        public Vector2 CalcSize(GUIContent c) => new Vector2(TextW(c?.text ?? "") + padding.horizontal, lineHeight * System.Math.Max(1, (c?.text ?? "").Split('\\n').Length) + padding.vertical);
        public void CalcMinMaxWidth(GUIContent c, out float mn, out float mx) { mn = mx = CalcSize(c).x; }
        public void Draw(Rect r, GUIContent c, bool hover, bool active, bool on, bool focus) { }
        public void Draw(Rect r, bool hover, bool active, bool on, bool focus) { }
        public void Draw(Rect position, GUIContent content, int controlID) { }
        public static implicit operator GUIStyle(string s) => new GUIStyle();
    }'''
GUICONTENT = '''    public class GUIContent
    {
        public GUIContent() { } public GUIContent(string t) { text = t; } public GUIContent(string t, string tip) { text = t; tooltip = tip; } public GUIContent(Texture i) { image = i; } public GUIContent(string t, Texture i) { text = t; image = i; } public GUIContent(GUIContent o) { text = o.text; tooltip = o.tooltip; image = o.image; }
        public string text, tooltip; public Texture image; public static GUIContent none = new GUIContent();
    }'''
GUI = '''    public static class GUI
    {
        public class Rec { public string kind, text; public Rect rect, clip, content; public GUIStyle style; public string where; public bool enabled, inScroll; }
        public static System.Collections.Generic.List<Rec> Records = new System.Collections.Generic.List<Rec>();
        public static bool Capture;
        static readonly System.Collections.Generic.List<(Vector2 off, Rect clip, bool scroll, Rect content)> stack = new System.Collections.Generic.List<(Vector2, Rect, bool, Rect)>();
        public static void ResetFrame() { stack.Clear(); }
        static Vector2 Off => stack.Count > 0 ? stack[stack.Count - 1].off : Vector2.zero;
        static Rect Clip => stack.Count > 0 ? stack[stack.Count - 1].clip : new Rect(-100000, -100000, 200000, 200000);
        static bool InScroll => stack.Count > 0 && stack[stack.Count - 1].scroll;
        static Rect Content => stack.Count > 0 ? stack[stack.Count - 1].content : new Rect(-100000, -100000, 200000, 200000);
        static void Rec_(string kind, Rect r, string t, GUIStyle s)
        {
            if (!Capture || (string.IsNullOrEmpty(t) && kind != "box")) return;
            var o = Off;
            var st = new System.Diagnostics.StackTrace(2, true);
            string where = "";
            for (int i = 0; i < st.FrameCount && i < 6; i++)
            {
                var f = st.GetFrame(i); var fn = f.GetFileName();
                if (fn == null) continue;
                where = System.IO.Path.GetFileName(fn) + ":" + f.GetFileLineNumber() + " " + f.GetMethod()?.Name;
                if (!fn.EndsWith("UIStyle.cs")) break;
            }
            Records.Add(new Rec { kind = kind, text = t, rect = new Rect(r.x + o.x, r.y + o.y, r.width, r.height), clip = Clip, style = s, where = where, enabled = enabled, inScroll = InScroll, content = Content });
        }
        static void Push(Rect r, Vector2 scroll, bool isScroll = false, Rect view = default)
        {
            var o = Off; var c = Clip;
            var abs = new Rect(r.x + o.x, r.y + o.y, r.width, r.height);
            float x0 = System.Math.Max(abs.x, c.x), y0 = System.Math.Max(abs.y, c.y), x1 = System.Math.Min(abs.xMax, c.xMax), y1 = System.Math.Min(abs.yMax, c.yMax);
            // obszar treści: dla przewijanego – cały widok (view), który da się przewinąć; dla grupy – sama grupa
            var content = isScroll ? new Rect(abs.x - scroll.x, abs.y - scroll.y, System.Math.Max(view.width, abs.width), System.Math.Max(view.height, abs.height)) : abs;
            stack.Add((new Vector2(abs.x - scroll.x, abs.y - scroll.y), new Rect(x0, y0, x1 - x0, y1 - y0), isScroll, content));
        }
        static void Pop() { if (stack.Count > 0) stack.RemoveAt(stack.Count - 1); }
        public static Color color = Color.white, backgroundColor = Color.white, contentColor = Color.white; public static bool enabled = true, changed; public static GUISkin skin; public static Matrix4x4 matrix; public static int depth; public static string tooltip;
        public static void Label(Rect r, string t) => Rec_("label", r, t, skin?.label); public static void Label(Rect r, string t, GUIStyle s) => Rec_("label", r, t, s); public static void Label(Rect r, GUIContent c) => Rec_("label", r, c?.text, skin?.label); public static void Label(Rect r, GUIContent c, GUIStyle s) => Rec_("label", r, c?.text, s); public static void Label(Rect r, Texture t) { } public static void Label(Rect r, Texture t, GUIStyle s) { }
        public static bool Button(Rect r, string t) { Rec_("button", r, t, skin?.button); return false; } public static bool Button(Rect r, string t, GUIStyle s) { Rec_("button", r, t, s); return false; } public static bool Button(Rect r, GUIContent c) { Rec_("button", r, c?.text, skin?.button); return false; } public static bool Button(Rect r, GUIContent c, GUIStyle s) { Rec_("button", r, c?.text, s); return false; } public static bool Button(Rect r, Texture t) => false; public static bool Button(Rect r, Texture t, GUIStyle s) => false;
        public static bool RepeatButton(Rect r, string t) { Rec_("button", r, t, skin?.button); return false; } public static bool RepeatButton(Rect r, string t, GUIStyle s) { Rec_("button", r, t, s); return false; }
        public static void Box(Rect r, string t) => Rec_("box", r, t ?? "", skin?.box); public static void Box(Rect r, string t, GUIStyle s) => Rec_("box", r, t ?? "", s); public static void Box(Rect r, GUIContent c) => Rec_("box", r, "", skin?.box); public static void Box(Rect r, GUIContent c, GUIStyle s) => Rec_("box", r, "", s); public static void Box(Rect r, Texture t) { }
        public static bool Toggle(Rect r, bool v, string t) { Rec_("toggle", r, t, skin?.toggle); return v; } public static bool Toggle(Rect r, bool v, string t, GUIStyle s) { Rec_("toggle", r, t, s); return v; } public static bool Toggle(Rect r, bool v, GUIContent c) => v; public static bool Toggle(Rect r, bool v, GUIContent c, GUIStyle s) => v;
        public static float HorizontalSlider(Rect r, float v, float a, float b) => v; public static float HorizontalSlider(Rect r, float v, float a, float b, GUIStyle s, GUIStyle t) => v;
        public static float VerticalSlider(Rect r, float v, float a, float b) => v;
        public static string TextField(Rect r, string t) => t; public static string TextField(Rect r, string t, int max) => t; public static string TextField(Rect r, string t, GUIStyle s) => t; public static string TextField(Rect r, string t, int max, GUIStyle s) => t;
        public static string TextArea(Rect r, string t) => t; public static string TextArea(Rect r, string t, GUIStyle s) => t;
        public static int Toolbar(Rect r, int sel, string[] t) => sel; public static int SelectionGrid(Rect r, int sel, string[] t, int x) => sel;
        public static void DrawTexture(Rect r, Texture t) { } public static void DrawTexture(Rect r, Texture t, ScaleMode m) { } public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a) { } public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a, float aspect) { }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { } public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv, bool a) { }
        public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect v) { Push(new Rect(r.x, r.y, v.height > r.height ? r.width - 16 : r.width, r.height), p, true, v); return p; } public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect v, bool h, bool vv) => BeginScrollView(r, p, v); public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect v, GUIStyle h, GUIStyle vs) => BeginScrollView(r, p, v); public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect v, bool ah, bool av, GUIStyle h, GUIStyle vs) => BeginScrollView(r, p, v);
        public static void EndScrollView() => Pop(); public static void EndScrollView(bool b) => Pop();
        public static void BeginGroup(Rect r) => Push(r, Vector2.zero); public static void BeginGroup(Rect r, GUIStyle s) => Push(r, Vector2.zero); public static void EndGroup() => Pop();
        public static void BeginClip(Rect r) => Push(r, Vector2.zero); public static void EndClip() => Pop();
        public static void FocusControl(string n) { } public static void SetNextControlName(string n) { } public static string GetNameOfFocusedControl() => "";
        public delegate void WindowFunction(int id);
        public static Rect Window(int id, Rect r, WindowFunction f, string t) => r; public static void DragWindow() { } public static void DragWindow(Rect r) { }
        public static void UnfocusWindow() { }
    }'''
s = src
GO = """    public class GameObject : Object
    {
        public GameObject() { transform = new Transform(); transform.gameObject = this; transform.transform = transform; } public GameObject(string n) : this() { name = n; } public GameObject(string n, params Type[] c) : this() { name = n; }
        public Transform transform; public int layer; public bool activeSelf = true; public bool activeInHierarchy = true; public string tag;
        public T AddComponent<T>() where T : Component, new() { var c = new T(); c.gameObject = this; c.transform = transform; return c; }
        public T GetComponent<T>() => default; public T GetComponentInChildren<T>() => default;
        public void SetActive(bool v) { activeSelf = v; }
        public static GameObject Find(string n) => null;
    }"""
s = replace_block(s, 'public class GameObject : Object\n', GO)
s = replace_block(s, 'public struct Vector2\n', V2)
s = replace_block(s, 'public struct Vector3\n', V3)
s = replace_block(s, 'public struct Rect\n', RECT)
s = replace_line(s, 'public class RectOffset', ROFF)
s = replace_block(s, 'public struct Color\n', COLOR)
s = replace_block(s, 'public static class Mathf\n', MATHF)
s = replace_line(s, 'public class GUIStyleState', '')
s = replace_block(s, 'public class GUIStyle\n', GUISTYLE)
s = replace_block(s, 'public class GUIContent\n', GUICONTENT)
s = replace_block(s, 'public static class GUI\n', GUI)
s = s.replace('public static void LogException(Exception e) { }', 'public static void LogException(Exception e) { System.Console.WriteLine("EXC: " + e); }').replace('public static void LogError(object o) { }', 'public static void LogError(object o) { System.Console.WriteLine("ERR: " + o); }')
open(os.path.join(here, 'Stub', 'UnityFunctional.cs'), 'w', encoding='utf-8').write('// WYGENEROWANE przez make_stub.py – nie edytować ręcznie.\n' + s)
print('ok', len(s))
