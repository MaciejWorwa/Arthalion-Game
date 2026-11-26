// WYGENEROWANE przez make_stub.py – nie edytować ręcznie.
// Minimalny stub API UnityEngine – tylko do sprawdzania kompilacji warstwy Unity poza edytorem.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public int GetInstanceID() => 0;
        public static void Destroy(Object o) { }
        public static void Destroy(Object o, float t) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => null;
        public static T Instantiate<T>(T o) where T : Object => o;
        public static implicit operator bool(Object o) => o != null;
    }
    public enum FindObjectsSortMode { None, InstanceID }
    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform; public string tag;
        public T GetComponent<T>() => default; public T GetComponentInChildren<T>() => default;
        public T[] GetComponentsInChildren<T>() => null;
    }
    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled; }
    public class MonoBehaviour : Behaviour
    {
        public void Invoke(string m, float t) { }
        public Coroutine StartCoroutine(System.Collections.IEnumerator e) => null;
        public void StopAllCoroutines() { }
        public bool useGUILayout;
    }
    public class Coroutine { }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
    public class GameObject : Object
    {
        public GameObject() { transform = new Transform(); transform.gameObject = this; transform.transform = transform; } public GameObject(string n) : this() { name = n; } public GameObject(string n, params Type[] c) : this() { name = n; }
        public Transform transform; public int layer; public bool activeSelf = true; public bool activeInHierarchy = true; public string tag;
        public T AddComponent<T>() where T : Component, new() { var c = new T(); c.gameObject = this; c.transform = transform; return c; }
        public T GetComponent<T>() => default; public T GetComponentInChildren<T>() => default;
        public void SetActive(bool v) { activeSelf = v; }
        public static GameObject Find(string n) => null;
    }
    public class Transform : Component, System.Collections.IEnumerable
    {
        public Vector3 position, localPosition, localScale, eulerAngles, localEulerAngles, lossyScale;
        public Quaternion rotation, localRotation;
        public Transform parent; public int childCount;
        public void SetParent(Transform p) { } public void SetParent(Transform p, bool w) { }
        public Transform GetChild(int i) => null; public void SetAsLastSibling() { } public void SetAsFirstSibling() { }
        public System.Collections.IEnumerator GetEnumerator() => null;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { }
        public void Translate(Vector3 v) { }
    }
    public class Renderer : Component
    {
        public bool enabled; public Material material, sharedMaterial; public int sortingOrder, sortingLayerID; public string sortingLayerName; public Bounds bounds;
        public bool isVisible;
    }
    public enum SpriteDrawMode { Simple, Sliced, Tiled }
    public enum SpriteMaskInteraction { None, VisibleInsideMask, VisibleOutsideMask }
    public class SpriteRenderer : Renderer { public Sprite sprite; public Color color; public bool flipX, flipY; public SpriteDrawMode drawMode; public Vector2 size; public SpriteMaskInteraction maskInteraction; }
    public enum LineTextureMode { Stretch, Tile, DistributePerSegment, RepeatPerSegment }
    public enum LineAlignment { View, TransformZ }
    public class LineRenderer : Renderer
    {
        public int positionCount, numCapVertices, numCornerVertices; public float startWidth, endWidth, widthMultiplier; public Color startColor, endColor;
        public bool useWorldSpace, loop; public LineTextureMode textureMode; public LineAlignment alignment;
        public void SetPosition(int i, Vector3 p) { } public void SetPositions(Vector3[] p) { }
        public Gradient colorGradient; public AnimationCurve widthCurve;
    }
    public class Gradient { }
    public class AnimationCurve { }
    public enum CameraClearFlags { Skybox = 1, Color = 2, SolidColor = 2, Depth = 3, Nothing = 4 }
    public class Camera : Behaviour
    {
        public static Camera main; public static Camera[] allCameras = new Camera[0]; public static int allCamerasCount;
        public bool orthographic; public float orthographicSize, depth, nearClipPlane, farClipPlane, aspect; public Color backgroundColor; public CameraClearFlags clearFlags; public int cullingMask;
        public int pixelWidth, pixelHeight;
        public Vector3 ScreenToWorldPoint(Vector3 p) => p; public Vector3 WorldToScreenPoint(Vector3 p) => p; public Vector3 WorldToViewportPoint(Vector3 p) => p;
        public Ray ScreenPointToRay(Vector3 p) => default;
    }
    public struct Ray { public Vector3 origin, direction; }
    public class Grid : Behaviour { public Vector3 cellSize, cellGap; public Vector3 CellToWorld(Vector3Int c) => default; public Vector3Int WorldToCell(Vector3 p) => default; }
    public class GridLayout : Behaviour { }

    public enum SpriteMeshType { FullRect, Tight }
    public class Sprite : Object
    {
        public Texture2D texture; public Rect rect, textureRect; public Vector2 pivot; public Bounds bounds; public float pixelsPerUnit; public Vector4 border;
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m) => new Sprite();
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m, Vector4 border) => new Sprite();
    }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce }
    public enum TextureFormat { Alpha8 = 1, ARGB4444, RGB24, RGBA32, ARGB32, RGB565 = 7, R16 = 9, DXT1 = 10, DXT5 = 12, RGBA4444 = 13, BGRA32 = 14 }
    public class Texture : Object
    {
        public virtual int width { get; set; } public virtual int height { get; set; }
        public FilterMode filterMode; public TextureWrapMode wrapMode; public int anisoLevel; public float mipMapBias;
        public static Texture2D whiteTexture;
    }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h) { } public Texture2D(int w, int h, TextureFormat f, bool mip) { } public Texture2D(int w, int h, TextureFormat f, bool mip, bool linear) { }
        public bool isReadable; public TextureFormat format;
        public new static Texture2D whiteTexture, blackTexture;
        public void SetPixel(int x, int y, Color c) { } public Color GetPixel(int x, int y) => default; public Color GetPixelBilinear(float u, float v) => default;
        public void SetPixels(Color[] c) { } public void SetPixels(int x, int y, int w, int h, Color[] c) { }
        public void SetPixels32(Color32[] c) { } public void SetPixels32(int x, int y, int w, int h, Color32[] c) { }
        public Color[] GetPixels() => null; public Color[] GetPixels(int x, int y, int w, int h) => null; public Color32[] GetPixels32() => null;
        public void Apply() { } public void Apply(bool mips) { } public void Apply(bool mips, bool noLonger) { }
        public bool Reinitialize(int w, int h) => true;
        public byte[] EncodeToPNG() => null;
        public bool LoadImage(byte[] data) => true;
    }
    public class Shader : Object { public static Shader Find(string n) => null; }
    public class Material : Object
    {
        public Material(Shader s) { } public Material(Material m) { }
        public Color color; public Texture mainTexture; public Shader shader; public int renderQueue;
        public void SetColor(string n, Color c) { } public void SetFloat(string n, float v) { } public void SetTexture(string n, Texture t) { }
        public void SetInt(string n, int v) { } public bool SetPass(int pass) => true;
    }
    public static class GL
    {
        public const int LINES = 1, TRIANGLES = 4, QUADS = 7;
        public static void PushMatrix() { } public static void PopMatrix() { } public static void LoadPixelMatrix() { } public static void LoadOrtho() { }
        public static void Begin(int mode) { } public static void End() { } public static void Color(Color c) { } public static void Vertex3(float x, float y, float z) { } public static void Vertex(Vector3 v) { }
    }
    public class TextAsset : Object { public string text; public byte[] bytes; public TextAsset() { } public TextAsset(string t) { } }
    public class Font : Object { public Font() { } public Font(string n) { } public static Font CreateDynamicFontFromOSFont(string n, int s) => null; public static string[] GetOSInstalledFontNames() => null; }
    public class AudioClip : Object { public float length; }
    public class AudioSource : Behaviour { public AudioClip clip; public float volume, pitch, time; public bool loop, playOnAwake, isPlaying; public void Play() { } public void Stop() { } public void PlayOneShot(AudioClip c) { } public void PlayOneShot(AudioClip c, float v) { } }
    public class AudioListener : Behaviour { public static float volume; }
    public static class Resources
    {
        public static T Load<T>(string p) where T : Object => null; public static Object Load(string p) => null;
        public static T[] LoadAll<T>(string p) where T : Object => new T[0]; public static Object[] LoadAll(string p) => new Object[0];
        public static void UnloadUnusedAssets() { }
    }

    public struct Vector2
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
    }
    public struct Vector3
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
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Vector4 zero; }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } public static Vector2Int zero; }
    public struct Vector3Int
    {
        public int x, y, z; public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; } public Vector3Int(int x, int y) { this.x = x; this.y = y; z = 0; }
        public static Vector3Int zero, one;
        public static implicit operator Vector3(Vector3Int v) => default;
    }
    public struct BoundsInt { public BoundsInt(int x, int y, int z, int sx, int sy, int sz) { } public BoundsInt(Vector3Int p, Vector3Int s) { } public Vector3Int position, size; }
    public struct Bounds { public Vector3 center, size, extents, min, max; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; extents = min = max = default; } }
    public struct Quaternion
    {
        public float x, y, z, w; public static Quaternion identity; public static Quaternion Euler(float x, float y, float z) => default; public static Quaternion Euler(Vector3 v) => default;
        public static Quaternion AngleAxis(float a, Vector3 axis) => default; public Vector3 eulerAngles;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v; public static Quaternion operator *(Quaternion a, Quaternion b) => a;
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 identity; public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => default; public static Matrix4x4 Scale(Vector3 s) => default; public static Matrix4x4 Translate(Vector3 p) => default;
        public Matrix4x4 inverse => this; public Vector3 MultiplyPoint(Vector3 p) => p; public Vector3 MultiplyPoint3x4(Vector3 p) => p;
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => a;
    }
    public struct Rect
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
    }
    public class RectOffset { public RectOffset() { } public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } public int left, right, top, bottom; public int horizontal => left + right; public int vertical => top + bottom; public Rect Add(Rect r) => r; public Rect Remove(Rect r) => r; public RectOffset Copy() => new RectOffset(left, right, top, bottom); }
    public struct Color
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
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color32 Lerp(Color32 a, Color32 b, float t) => a;
    }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) => ""; public static string ToHtmlStringRGBA(Color c) => ""; public static bool TryParseHtmlString(string s, out Color c) { c = default; return true; } }
    public static class Mathf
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
    }
    public static class Random
    {
        public static float Range(float a, float b) => a; public static int Range(int a, int b) => a; public static float value; public static void InitState(int s) { }
        public static Vector2 insideUnitCircle; public static Vector3 insideUnitSphere;
    }
    public static class Time { public static float deltaTime, unscaledDeltaTime, time, unscaledTime, realtimeSinceStartup, timeScale, fixedDeltaTime; public static int frameCount; }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }
    public struct RefreshRate { public double value; }
    public static class Screen
    {
        public static int width, height; public static float dpi; public static bool fullScreen; public static FullScreenMode fullScreenMode; public static Resolution currentResolution; public static Resolution[] resolutions;
        public static void SetResolution(int w, int h, bool f) { } public static void SetResolution(int w, int h, FullScreenMode f) { }
    }
    public enum RuntimePlatform { WindowsPlayer, WindowsEditor, OSXPlayer, OSXEditor, LinuxPlayer, LinuxEditor, WebGLPlayer, Android, IPhonePlayer }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class Application
    {
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
        public static bool isFocused => true;
        public static string persistentDataPath, dataPath, version, productName, streamingAssetsPath; public static int targetFrameRate; public static bool isEditor, isPlaying, runInBackground; public static RuntimePlatform platform;
        public static void Quit() { } public static void OpenURL(string u) { }
    }
    public static class Input
    {
        public static bool GetKey(KeyCode key) => false;
    }
    public static class QualitySettings { public static int vSyncCount, antiAliasing; }
    public static class PlayerPrefs
    {
        public static void SetFloat(string k, float v) { } public static float GetFloat(string k) => 0; public static float GetFloat(string k, float d) => d;
        public static void SetInt(string k, int v) { } public static int GetInt(string k) => 0; public static int GetInt(string k, int d) => d;
        public static void SetString(string k, string v) { } public static string GetString(string k) => ""; public static string GetString(string k, string d) => d;
        public static bool HasKey(string k) => false; public static void DeleteKey(string k) { } public static void Save() { }
    }
    public static class Debug
    {
        public static void Log(object o) { } public static void LogWarning(object o) { } public static void LogError(object o) { System.Console.WriteLine("ERR: " + o); } public static void LogException(Exception e) { System.Console.WriteLine("EXC: " + e); }
        public static void Log(object o, Object c) { } public static void LogWarning(object o, Object c) { } public static void LogError(object o, Object c) { }
        public static void LogFormat(string f, params object[] a) { } public static void LogWarningFormat(string f, params object[] a) { } public static void LogErrorFormat(string f, params object[] a) { }
        public static void DrawLine(Vector3 a, Vector3 b, Color c) { }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static bool visible; public static CursorLockMode lockState; public static void SetCursor(Texture2D t, Vector2 h, CursorMode m) { } }
    public enum CursorMode { Auto, ForceSoftware }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute : Attribute { public TooltipAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.Class)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }

    // ------------------------------------------------------------- IMGUI
    public enum EventType { MouseDown = 0, MouseUp = 1, MouseMove = 2, MouseDrag = 3, KeyDown = 4, KeyUp = 5, ScrollWheel = 6, Repaint = 7, Layout = 8, DragUpdated = 9, DragPerform = 10, DragExited = 15, Ignore = 11, Used = 12, ValidateCommand = 13, ExecuteCommand = 14, ContextClick = 16, MouseEnterWindow = 20, MouseLeaveWindow = 21 }
    [Flags] public enum EventModifiers { None = 0, Shift = 1, Control = 2, Alt = 4, Command = 8, Numeric = 16, CapsLock = 32, FunctionKey = 64 }
    public class Event
    {
        public static Event current;
        public EventType type, rawType; public KeyCode keyCode; public Vector2 mousePosition, delta; public int button, clickCount; public bool shift, control, alt, command, capsLock, isKey, isMouse, isScrollWheel, functionKey, numeric;
        public char character; public EventModifiers modifiers; public string commandName;
        public void Use() { type = EventType.Used; }
        public static Event KeyboardEvent(string k) => null;
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextClipping { Overflow, Clip, Ellipsis }
    public enum ImagePosition { ImageLeft, ImageAbove, ImageOnly, TextOnly }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public enum FocusType { Passive = 2, Keyboard = 1 }

    public class GUIStyleState { public Texture2D background; public Color textColor; public Texture2D[] scaledBackgrounds; public GUIStyleState Copy() => new GUIStyleState { background = background, textColor = textColor }; }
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
        public float TextW(string t) { float m = 0; foreach (var line in Strip(t, richText).Split('\n')) m = System.Math.Max(m, Measure(line, Size, Bold || (richText && t.Contains("<b>")))); return m; }
        public int Lines(string t, float w)
        {
            bool bold = Bold || (richText && t != null && t.Contains("<b>"));
            int n = 0;
            foreach (var para in Strip(t, richText).Split('\n'))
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
        public Vector2 CalcSize(GUIContent c) => new Vector2(TextW(c?.text ?? "") + padding.horizontal, lineHeight * System.Math.Max(1, (c?.text ?? "").Split('\n').Length) + padding.vertical);
        public void CalcMinMaxWidth(GUIContent c, out float mn, out float mx) { mn = mx = CalcSize(c).x; }
        public void Draw(Rect r, GUIContent c, bool hover, bool active, bool on, bool focus) { }
        public void Draw(Rect r, bool hover, bool active, bool on, bool focus) { }
        public void Draw(Rect position, GUIContent content, int controlID) { }
        public static implicit operator GUIStyle(string s) => new GUIStyle();
    }
    public class GUIContent
    {
        public GUIContent() { } public GUIContent(string t) { text = t; } public GUIContent(string t, string tip) { text = t; tooltip = tip; } public GUIContent(Texture i) { image = i; } public GUIContent(string t, Texture i) { text = t; image = i; } public GUIContent(GUIContent o) { text = o.text; tooltip = o.tooltip; image = o.image; }
        public string text, tooltip; public Texture image; public static GUIContent none = new GUIContent();
    }
    public class GUISettings { public Color cursorColor, selectionColor; public float cursorFlashSpeed; public bool doubleClickSelectsWord, tripleClickSelectsLine; }
    public class GUISkin : ScriptableObject
    {
        public Font font; public GUIStyle box, button, toggle, label, textField, textArea, window, horizontalSlider, horizontalSliderThumb, verticalSlider, verticalSliderThumb, horizontalScrollbar, horizontalScrollbarThumb, horizontalScrollbarLeftButton, horizontalScrollbarRightButton, verticalScrollbar, verticalScrollbarThumb, verticalScrollbarUpButton, verticalScrollbarDownButton, scrollView;
        public GUISettings settings; public GUIStyle[] customStyles; public GUIStyle GetStyle(string n) => null; public GUIStyle FindStyle(string n) => null;
    }
    public static class GUIUtility { public static int hotControl, keyboardControl; public static Vector2 GUIToScreenPoint(Vector2 p) => p; public static Vector2 ScreenToGUIPoint(Vector2 p) => p; public static int GetControlID(FocusType f) => 0; public static void ExitGUI() { } public static string systemCopyBuffer; public static void ScaleAroundPivot(Vector2 s, Vector2 p) { } }
    public static class GUI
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
        public static void Box(Rect r, string t) => Rec_("box", r, t ?? "", skin?.box);
        public static void Box(Rect r, string t, GUIStyle s) => Rec_("box", r, t ?? "", s);
        public static void Box(Rect r, GUIContent c) => Box(r, c?.text);
        public static void Box(Rect r, GUIContent c, GUIStyle s) => Box(r, c?.text, s);
        public static void Box(Rect r, Texture t) { }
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
    }
    public static class GUILayout
    {
        public static void Label(string t, params GUILayoutOption[] o) { } public static bool Button(string t, params GUILayoutOption[] o) => false;
        public static GUILayoutOption Width(float w) => null; public static GUILayoutOption Height(float h) => null;
        public static void BeginArea(Rect r) { } public static void EndArea() { } public static void BeginHorizontal(params GUILayoutOption[] o) { } public static void EndHorizontal() { } public static void BeginVertical(params GUILayoutOption[] o) { } public static void EndVertical() { } public static void FlexibleSpace() { } public static void Space(float s) { }
    }
    public class GUILayoutOption { }

    public enum KeyCode
    {
        None = 0, Backspace = 8, Delete = 127, Tab = 9, Clear = 12, Return = 13, Pause = 19, Escape = 27, Space = 32,
        Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadPeriod, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus, KeypadEnter, KeypadEquals,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow, Insert, Home, End, PageUp, PageDown,
        F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        Exclaim = 33, DoubleQuote = 34, Hash = 35, Dollar = 36, Percent = 37, Ampersand = 38, Quote = 39, LeftParen = 40, RightParen = 41, Asterisk = 42, Plus = 43, Comma = 44, Minus = 45, Period = 46, Slash = 47,
        Colon = 58, Semicolon = 59, Less = 60, Equals = 61, Greater = 62, Question = 63, At = 64, LeftBracket = 91, Backslash = 92, RightBracket = 93, Caret = 94, Underscore = 95, BackQuote = 96,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Numlock = 300, CapsLock, ScrollLock, RightShift, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt,
        Mouse0 = 323, Mouse1, Mouse2
    }
}

namespace UnityEngine.Tilemaps
{
    [Flags] public enum TileFlags { None = 0, LockColor = 1, LockTransform = 2, InstantiateGameObjectRuntimeOnly = 4, KeepGameObjectRuntimeOnly = 8, LockAll = 3 }
    public abstract class TileBase : ScriptableObject
    {
        public virtual void RefreshTile(Vector3Int position, ITilemap tilemap) { }
        public virtual void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData) { }
        public virtual bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData) => false;
        public virtual bool StartUp(Vector3Int position, ITilemap tilemap, GameObject go) => true;
    }
    public class ITilemap { public Vector3Int origin, size; public void RefreshTile(Vector3Int p) { } }
    public struct TileData { public Sprite sprite { get; set; } public Color color { get; set; } public Matrix4x4 transform { get; set; } public GameObject gameObject { get; set; } public TileFlags flags { get; set; } public Tile.ColliderType colliderType { get; set; } }
    [Flags] public enum TileAnimationFlags { None = 0, LoopOnce = 1, PauseAnimation = 2, UpdatePhysics = 4, UnscaledTime = 8 }
    public struct TileAnimationData { public Sprite[] animatedSprites { get; set; } public float animationSpeed { get; set; } public float animationStartTime { get; set; } public TileAnimationFlags flags { get; set; } }
    public class Tile : TileBase
    {
        public enum ColliderType { None, Sprite, Grid }
        public Sprite sprite; public Color color; public TileFlags flags; public ColliderType colliderType; public Matrix4x4 transform; public GameObject gameObject;
    }
    public class Tilemap : GridLayout
    {
        public Color color; public float animationFrameRate; public Vector3 tileAnchor; public BoundsInt cellBounds; public Vector3Int size, origin;
        public void SetTile(Vector3Int p, TileBase t) { } public void SetTiles(Vector3Int[] p, TileBase[] t) { } public void SetTilesBlock(BoundsInt b, TileBase[] t) { }
        public TileBase GetTile(Vector3Int p) => null; public T GetTile<T>(Vector3Int p) where T : TileBase => null;
        public void ClearAllTiles() { } public void RefreshAllTiles() { } public void RefreshTile(Vector3Int p) { } public void CompressBounds() { }
        public void SetTileFlags(Vector3Int p, TileFlags f) { } public void SetColor(Vector3Int p, Color c) { } public Color GetColor(Vector3Int p) => default;
        public bool HasTile(Vector3Int p) => false;
    }
    public class TilemapRenderer : Renderer
    {
        public enum SortOrder { BottomLeft, BottomRight, TopLeft, TopRight }
        public enum Mode { Chunk, Individual, SRPBatch }
        public enum DetectChunkCullingBounds { Auto, Manual }
        public SortOrder sortOrder; public Mode mode; public DetectChunkCullingBounds detectChunkCullingBounds; public Vector3 chunkCullingBounds;
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name; public bool IsValid() => true; }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager { public static Scene GetActiveScene() => default; public static void LoadScene(string n) { } public static void LoadScene(int i) { } public static Scene CreateScene(string n) => default; }
}
namespace UnityEngine.Rendering
{
    public enum BlendMode { Zero = 0, One = 1, DstColor = 2, SrcColor = 3, OneMinusDstColor = 4, SrcAlpha = 5, OneMinusSrcColor = 6, DstAlpha = 7, OneMinusDstAlpha = 8, SrcAlphaSaturate = 9, OneMinusSrcAlpha = 10 }
    public enum CullMode { Off = 0, Front = 1, Back = 2 }
    public enum CompareFunction { Disabled = 0, Never = 1, Less = 2, Equal = 3, LessEqual = 4, Greater = 5, NotEqual = 6, GreaterEqual = 7, Always = 8 }
}
