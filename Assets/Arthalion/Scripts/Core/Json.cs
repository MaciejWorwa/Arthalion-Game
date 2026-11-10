// Arthalion RPG - lekki parser i serializer JSON (bez zależności od Unity).
// Obsługuje: obiekty, tablice, liczby, napisy, bool, null, komentarze // i /* */.
// JsonMapper mapuje JSON na publiczne pola klas (List<T>, T[], Dictionary<string,T>, enumy).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Arthalion
{
    [AttributeUsage(AttributeTargets.Field)]
    public class JsonIgnoreAttribute : Attribute { }

    public static class Json
    {
        public static object Parse(string text)
        {
            var p = new Parser(text);
            p.SkipWs();
            var v = p.ParseValue();
            p.SkipWs();
            if (!p.End) throw new FormatException("JSON: nadmiarowe znaki na pozycji " + p.Pos);
            return v;
        }

        class Parser
        {
            readonly string s; int i;
            public Parser(string s) { this.s = s ?? ""; i = 0; }
            public bool End => i >= s.Length;
            public int Pos => i;

            public void SkipWs()
            {
                while (i < s.Length)
                {
                    char c = s[i];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '﻿') { i++; continue; }
                    if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; continue; }
                    if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
                    {
                        i += 2; while (i + 1 < s.Length && !(s[i] == '*' && s[i + 1] == '/')) i++; i += 2; continue;
                    }
                    break;
                }
            }

            Exception Err(string m) { return new FormatException("JSON: " + m + " (pozycja " + i + ")"); }

            public object ParseValue()
            {
                SkipWs();
                if (i >= s.Length) throw Err("nieoczekiwany koniec");
                char c = s[i];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == 't' && Match("true")) return true;
                if (c == 'f' && Match("false")) return false;
                if (c == 'n' && Match("null")) return null;
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                throw Err("nieoczekiwany znak '" + c + "'");
            }

            bool Match(string w)
            {
                if (string.CompareOrdinal(s, i, w, 0, w.Length) == 0) { i += w.Length; return true; }
                return false;
            }

            Dictionary<string, object> ParseObject()
            {
                var d = new Dictionary<string, object>();
                i++; SkipWs();
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    SkipWs();
                    if (i < s.Length && s[i] == '}') { i++; return d; } // przecinek końcowy
                    if (i >= s.Length || s[i] != '"') throw Err("oczekiwano klucza");
                    string k = ParseString();
                    SkipWs();
                    if (i >= s.Length || s[i] != ':') throw Err("oczekiwano ':'");
                    i++;
                    d[k] = ParseValue();
                    SkipWs();
                    if (i >= s.Length) throw Err("niezamknięty obiekt");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw Err("oczekiwano ',' lub '}'");
                }
            }

            List<object> ParseArray()
            {
                var l = new List<object>();
                i++; SkipWs();
                if (i < s.Length && s[i] == ']') { i++; return l; }
                while (true)
                {
                    SkipWs();
                    if (i < s.Length && s[i] == ']') { i++; return l; }
                    l.Add(ParseValue());
                    SkipWs();
                    if (i >= s.Length) throw Err("niezamknięta tablica");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw Err("oczekiwano ',' lub ']'");
                }
            }

            string ParseString()
            {
                i++;
                var sb = new StringBuilder();
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (i >= s.Length) break;
                        char e = s[i++];
                        switch (e)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (i + 4 > s.Length) throw Err("zły escape \\u");
                                sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                                i += 4; break;
                            default: sb.Append(e); break;
                        }
                    }
                    else sb.Append(c);
                }
                throw Err("niezamknięty napis");
            }

            object ParseNumber()
            {
                int st = i;
                if (s[i] == '-') i++;
                while (i < s.Length && ((s[i] >= '0' && s[i] <= '9') || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+' || s[i] == '-')) i++;
                string num = s.Substring(st, i - st);
                return double.Parse(num, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        // ---------------- zapis ----------------
        public static string Write(object o, bool pretty = false)
        {
            var sb = new StringBuilder();
            WriteValue(sb, o, pretty, 0);
            return sb.ToString();
        }

        static void Indent(StringBuilder sb, bool pretty, int lvl)
        {
            if (!pretty) return;
            sb.Append('\n');
            sb.Append(' ', lvl * 2);
        }

        public static void WriteString(StringBuilder sb, string str)
        {
            sb.Append('"');
            foreach (char c in str)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        static void WriteValue(StringBuilder sb, object o, bool pretty, int lvl)
        {
            if (o == null) { sb.Append("null"); return; }
            if (o is string str) { WriteString(sb, str); return; }
            if (o is bool b) { sb.Append(b ? "true" : "false"); return; }
            if (o is double d) { sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); return; }
            if (o is float f) { sb.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); return; }
            if (o is int || o is long || o is short || o is byte || o is uint || o is ulong || o is ushort)
            { sb.Append(Convert.ToString(o, CultureInfo.InvariantCulture)); return; }
            if (o is IDictionary dict)
            {
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Indent(sb, pretty, lvl + 1);
                    WriteString(sb, kv.Key.ToString());
                    sb.Append(pretty ? ": " : ":");
                    WriteValue(sb, kv.Value, pretty, lvl + 1);
                }
                if (!first) Indent(sb, pretty, lvl);
                sb.Append('}');
                return;
            }
            if (o is IList list)
            {
                sb.Append('[');
                for (int k = 0; k < list.Count; k++)
                {
                    if (k > 0) sb.Append(',');
                    Indent(sb, pretty, lvl + 1);
                    WriteValue(sb, list[k], pretty, lvl + 1);
                }
                if (list.Count > 0) Indent(sb, pretty, lvl);
                sb.Append(']');
                return;
            }
            WriteString(sb, o.ToString());
        }
    }

    /// <summary>Mapowanie obiektów JSON na klasy C# (publiczne pola) i z powrotem.</summary>
    public static class JsonMapper
    {
        static readonly Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();

        static FieldInfo[] Fields(Type t)
        {
            lock (fieldCache)
            {
                if (!fieldCache.TryGetValue(t, out var f))
                {
                    var all = t.GetFields(BindingFlags.Public | BindingFlags.Instance);
                    var lst = new List<FieldInfo>();
                    foreach (var fi in all)
                    {
                        if (fi.IsInitOnly || fi.IsLiteral) continue;
                        if (fi.IsDefined(typeof(JsonIgnoreAttribute), true)) continue;
                        if (fi.IsDefined(typeof(NonSerializedAttribute), true)) continue;
                        lst.Add(fi);
                    }
                    f = lst.ToArray();
                    fieldCache[t] = f;
                }
                return f;
            }
        }

        public static T FromJson<T>(string json) { return (T)Convert(Json.Parse(json), typeof(T)); }

        public static object Convert(object v, Type t)
        {
            if (v == null)
            {
                if (t.IsValueType) return Activator.CreateInstance(t);
                return null;
            }
            if (t == typeof(object)) return v;
            if (t == typeof(string)) return v is string s ? s : System.Convert.ToString(v, CultureInfo.InvariantCulture);
            if (t == typeof(int)) return ToNum(v, x => (int)Math.Round(x));
            if (t == typeof(long)) return ToNum(v, x => (long)Math.Round(x));
            if (t == typeof(float)) return ToNum(v, x => (float)x);
            if (t == typeof(double)) return ToNum(v, x => x);
            if (t == typeof(bool))
            {
                if (v is bool bb) return bb;
                if (v is double dd) return dd != 0;
                if (v is string ss) return ss == "true" || ss == "1";
                return false;
            }
            if (t.IsEnum)
            {
                if (v is string es)
                {
                    try { return Enum.Parse(t, es, true); } catch { return Activator.CreateInstance(t); }
                }
                if (v is double ed) return Enum.ToObject(t, (int)ed);
                return Activator.CreateInstance(t);
            }
            if (t.IsArray)
            {
                var et = t.GetElementType();
                var src = v as IList ?? new List<object> { v };
                var arr = Array.CreateInstance(et, src.Count);
                for (int k = 0; k < src.Count; k++) arr.SetValue(Convert(src[k], et), k);
                return arr;
            }
            if (t.IsGenericType)
            {
                var gt = t.GetGenericTypeDefinition();
                if (gt == typeof(List<>))
                {
                    var et = t.GetGenericArguments()[0];
                    var list = (IList)Activator.CreateInstance(t);
                    if (v is IList src) { foreach (var x in src) list.Add(Convert(x, et)); }
                    else list.Add(Convert(v, et));
                    return list;
                }
                if (gt == typeof(Dictionary<,>))
                {
                    var args = t.GetGenericArguments();
                    var dict = (IDictionary)Activator.CreateInstance(t);
                    if (v is IDictionary src)
                    {
                        foreach (DictionaryEntry kv in src)
                        {
                            object key = args[0] == typeof(string) ? kv.Key.ToString() : Convert(kv.Key.ToString(), args[0]);
                            if (args[0] == typeof(int)) key = int.Parse(kv.Key.ToString(), CultureInfo.InvariantCulture);
                            dict[key] = Convert(kv.Value, args[1]);
                        }
                    }
                    return dict;
                }
            }
            if (v is IDictionary obj)
            {
                object inst = Activator.CreateInstance(t);
                foreach (var fi in Fields(t))
                {
                    if (obj.Contains(fi.Name))
                    {
                        try { fi.SetValue(inst, Convert(obj[fi.Name], fi.FieldType)); }
                        catch (Exception e) { throw new FormatException("Błąd pola '" + fi.Name + "' w " + t.Name + ": " + e.Message); }
                    }
                }
                return inst;
            }
            // pojedyncza wartość dla typu złożonego – brak mapowania
            return t.IsValueType ? Activator.CreateInstance(t) : null;
        }

        static object ToNum(object v, Func<double, object> f)
        {
            if (v is double d) return f(d);
            if (v is bool b) return f(b ? 1 : 0);
            if (v is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var r)) return f(r);
            return f(0);
        }

        /// <summary>Zamienia obiekt na drzewo słowników/list gotowe do zapisu przez Json.Write.</summary>
        public static object ToTree(object o)
        {
            if (o == null) return null;
            var t = o.GetType();
            if (o is string || o is bool) return o;
            if (o is int || o is long || o is short || o is byte) return System.Convert.ToDouble(o, CultureInfo.InvariantCulture);
            if (o is float f) return (double)f;
            if (o is double) return o;
            if (t.IsEnum) return o.ToString();
            if (o is IDictionary d)
            {
                var res = new Dictionary<string, object>();
                foreach (DictionaryEntry kv in d) res[System.Convert.ToString(kv.Key, CultureInfo.InvariantCulture)] = ToTree(kv.Value);
                return res;
            }
            if (o is IList l)
            {
                var res = new List<object>();
                foreach (var x in l) res.Add(ToTree(x));
                return res;
            }
            var objd = new Dictionary<string, object>();
            foreach (var fi in Fields(t)) objd[fi.Name] = ToTree(fi.GetValue(o));
            return objd;
        }

        public static string ToJson(object o, bool pretty = false) { return Json.Write(ToTree(o), pretty); }
    }
}
